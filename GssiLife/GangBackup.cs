using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Gangs;
using GssiLife.Heists;

namespace GssiLife;

public sealed class GangBackupScript : Script
{
	private const int SimpleCount = 8;
	private const int CaptureMin = 20, CaptureMax = 30;
	private const int WaveMin = 6, WaveMax = 8;
	private const int AliveCap = 16;
	private const int PedHeadroomMax = 150;

	private const int DelayMin = 6000, DelayMax = 12000;
	private const int WaveGapMin = 20000, WaveGapMax = 30000;
	private const float SpawnMin = 120f, SpawnMax = 200f;
	private const float FarDrop = 350f;
	private const int QuietMs = 60000;
	private const int HardCapMs = 12 * 60 * 1000;
	private const int CaptureMinKills = 3;
	private const float CooldownGameMinutes = 180f;
	private const float RearmAway = 300f;
	private const int RearmMinMs = 90000;

	private sealed class Cool
	{
		public double UntilGameMin;
		public int CalledAt;
		public Vector3 Origin;
		public bool Away;
	}

	private sealed class Fight
	{
		public string GangId;
		public Gang Gang;
		public bool Capture;
		public int District = -2;
		public int Total, Sent, Waves, Killed;
		public Vector3 Origin;
		public int CallAt, NextWaveAt, LastAggAt, NextCarAt;
		public string Why;
		public readonly List<Member> Members = new List<Member>();
		public readonly List<Ride> Rides = new List<Ride>();

		public int WavePeople, WaveDone, WaveCars, WaveFail, WaveNo, SpotTries;
		public Vector3 WavePos;
		public float WaveHeading;
		public bool WaveHasPos;
		public int NoSpotFails;
		public bool Ended;
		public int Alive => Members.Count(m => !m.Dead && m.Ped != null && m.Ped.Exists() && !m.Ped.IsDead);
	}

	private sealed class Leaving
	{
		public Ped Ped;
		public Vehicle Veh;
		public int Until;
	}

	private static GangBackupScript inst;
	private static readonly Random rnd = new Random();
	private readonly Dictionary<string, Fight> fights = new Dictionary<string, Fight>();
	private readonly Dictionary<string, Cool> cool = new Dictionary<string, Cool>();
	private readonly List<Leaving> leaving = new List<Leaving>();
	private readonly Dictionary<int, string> gangByGroup = new Dictionary<int, string>();
	private readonly Dictionary<int, int> hpSeen = new Dictionary<int, int>();
	private int nextGroups, nextMem, lastClock = -1;
	private double gameMin;
	private bool wasBlocked;

	public GangBackupScript()
	{
		inst = this;
		Interval = 250;
		Tick += OnTick;
		Aborted += (o, e) => Abort();
	}

	internal static int AliveNow => inst == null ? 0 : inst.fights.Values.Sum(f => f.Alive);

	private static GangWar GW
	{
		get { try { GangWar g = GangWar.Current; return g != null && g.S != null ? g : null; } catch { return null; } }
	}

	private static float T => Game.GameTime / 1000f;

	private void OnTick(object sender, EventArgs e)
	{
		try { Step(); }
		catch (Exception ex) { GssiLog.Write("gang backup: error " + ex.Message); }
	}

	private void Step()
	{
		int now = Game.GameTime;
		UpdateClock();
		UpdateLeaving(now);
		GangWar gw = GW;
		Ped me = Game.Player.Character;
		if (gw == null || me == null || !me.Exists() || !GangLink.Active() || !gw.Enabled)
		{
			if (fights.Count > 0) EndAll("мод банд выключен", now, true);
			return;
		}
		if (me.IsDead)
		{
			if (fights.Count > 0) EndAll("игрок погиб", now, false);
			return;
		}
		bool hard = HardBlocked(gw);
		if (hard && fights.Count > 0) EndAll("миссия/ограбление", now, false);

		foreach (Cool c in cool.Values)
			if (!c.Away && me.Position.DistanceTo(c.Origin) > RearmAway) c.Away = true;

		bool inside = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me) != 0;

		string turf = null;
		try { turf = GangLink.OwnerAt(me.Position) ?? ""; } catch { turf = ""; }
		foreach (Fight f in fights.Values.ToList())
		{
			if (turf != "" && turf != f.GangId && !f.Capture) { EndFight(f, "игрок на территории банды " + turf, now, false); continue; }
			TickFight(f, gw, me, now, inside);
		}

		if (now >= nextMem && fights.Count > 0)
		{
			nextMem = now + 60000;
			GssiLog.Write("gang backup: mem alive=" + AliveNow + " cars=" + fights.Values.Sum(f => f.Rides.Count(r => r.Vehicle != null && r.Vehicle.Exists())) + " fights=" + fights.Count + " leaving=" + leaving.Count);
		}

		bool blocked = hard || inside;
		if (blocked) { wasBlocked = true; return; }
		if (wasBlocked) { wasBlocked = false; hpSeen.Clear(); }

		string gangId = Scan(gw, me, out string how, out Vector3 at);
		if (gangId != null) Aggression(gw, me, gangId, how, at, now);
	}

	private static bool HardBlocked(GangWar gw)
	{
		try
		{
			if (HeistRun.Active) return true;
			if (gw.Missions.Active.HasValue) return true;
			if (gw.Possession.Active) return true;
			if (Function.Call<bool>(Hash.GET_MISSION_FLAG)) return true;
		}
		catch { }
		return false;
	}

	private static bool IslandNoTerritory(Vector3 p)
	{
		try { return IslandLink.IsOn && string.IsNullOrEmpty(GangLink.OwnerAt(p)); }
		catch { return false; }
	}

	private void UpdateClock()
	{
		int cur = Function.Call<int>(Hash.GET_CLOCK_HOURS) * 60 + Function.Call<int>(Hash.GET_CLOCK_MINUTES);
		if (lastClock >= 0)
		{
			int d = (cur - lastClock + 1440) % 1440;
			if (d < 300) gameMin += d;
		}
		lastClock = cur;
	}

	private void RebuildGroups(GangWar gw)
	{
		gangByGroup.Clear();
		foreach (Gang g in gw.S.Gangs)
		{
			if (g == null || g.Eliminated || g.Id == gw.S.MyGangId) continue;
			try { gangByGroup[gw.Ai.Group(g.Id).Hash] = g.Id; } catch { }
		}
	}

	private string Scan(GangWar gw, Ped me, out string how, out Vector3 at)
	{
		how = null; at = Vector3.Zero;
		int now = Game.GameTime;
		if (now >= nextGroups) { nextGroups = now + 5000; RebuildGroups(gw); }
		if (gangByGroup.Count == 0) return null;
		Ped[] near = World.GetNearbyPeds(me, 80f);
		string found = null;
		bool shooting = me.IsShooting;
		Vehicle myCar = me.IsInVehicle() ? me.CurrentVehicle : null;
		var present = new HashSet<int>();
		foreach (Ped p in near)
		{
			if (p == null || !p.Exists() || p.Handle == me.Handle) continue;
			present.Add(p.Handle);
			if (!gangByGroup.TryGetValue(p.RelationshipGroup.Hash, out string id)) continue;
			int hp = p.Health;
			if (!hpSeen.TryGetValue(p.Handle, out int old)) { hpSeen[p.Handle] = p.IsDead ? 0 : hp; continue; }
			if (found != null) { hpSeen[p.Handle] = p.IsDead ? 0 : hp; continue; }
			if (p.IsDead)
			{
				if (old > 0 && GangAi.KilledBy(p, me)) { found = id; how = "убит"; at = p.Position; }
				hpSeen[p.Handle] = 0;
				continue;
			}
			if (hp < old)
			{
				if (p.HasBeenDamagedBy(me) || (myCar != null && p.HasBeenDamagedBy(myCar))) { found = id; how = "ранен"; at = p.Position; }
				hpSeen[p.Handle] = hp;
			}
			else if (shooting && p.Position.DistanceTo(me.Position) < 45f
				&& (Function.Call<bool>(Hash.IS_PLAYER_FREE_AIMING_AT_ENTITY, Game.Player, p) || Function.Call<bool>(Hash.IS_PLAYER_TARGETTING_ENTITY, Game.Player, p)))
			{
				found = id; how = "обстрел"; at = p.Position;
			}
		}
		if (hpSeen.Count > 300)
		{
			foreach (int h in hpSeen.Keys.Where(h => !present.Contains(h)).ToList()) hpSeen.Remove(h);
		}
		return found;
	}

	private void Aggression(GangWar gw, Ped me, string gangId, string how, Vector3 at, int now)
	{
		if (fights.TryGetValue(gangId, out Fight cur)) { cur.LastAggAt = now; return; }
		Gang g = gw.S.Find(gangId);
		if (g == null || g.Eliminated || gangId == gw.S.MyGangId) return;
		if (IslandNoTerritory(me.Position)) return;
		if (cool.TryGetValue(gangId, out Cool c))
		{
			bool timeOk = gameMin >= c.UntilGameMin;
			bool rearmed = c.Away && now - c.CalledAt >= RearmMinMs;
			if (!timeOk && !rearmed) return;
		}
		int mode = Classify(gw, gangId, out int district);
		if (mode < 0) return;
		bool capture = mode == 1;
		int total = capture ? CaptureTotal(gw, gangId) : SimpleCount;
		var f = new Fight
		{
			GangId = gangId, Gang = g, Capture = capture, District = district, Total = total, Origin = at == Vector3.Zero ? me.Position : at,
			CallAt = now, LastAggAt = now, Why = how
		};
		f.NextWaveAt = now + rnd.Next(DelayMin, DelayMax + 1);
		fights[gangId] = f;
		cool[gangId] = new Cool { UntilGameMin = gameMin + CooldownGameMinutes, CalledAt = now, Origin = me.Position };
		gw.Ai.SetAttitude(gangId, Relationship.Hate);
		GssiLog.Write("gang backup: " + (capture ? "захват" : "драка") + " причина=" + how + " банда=" + gangId + " район=" + district + " всего=" + total
			+ " выезд через " + ((f.NextWaveAt - now) / 1000) + " с; игрок (" + (int)me.Position.X + "," + (int)me.Position.Y + ")");
		try { GSSI.Ui.Toast.Show("Подкрепление", "Банда «" + g.Name + "» вызвала подкрепление", GSSI.Ui.Col.Rgb(g.Color)); } catch { }
	}

	private static int Classify(GangWar gw, string gangId, out int district)
	{
		district = -2;
		string mine = gw.S.MyGangId;
		try
		{
			WarState war = gw.Wars.Engaged;
			if (war != null)
			{
				if (!string.IsNullOrEmpty(mine) && war.Attacker == mine && war.Defender == gangId) { district = war.District; return 1; }
				if (war.Attacker == gangId || war.Defender == gangId) return -1;
			}
			Session s = gw.Ai.Active;
			if (s != null && s.GangId == gangId && s.Alert == Alert.Hostile && !string.IsNullOrEmpty(mine)
				&& gw.Map.DistrictOwner(s.District) == gangId && s.KilledByPlayer >= CaptureMinKills)
			{
				district = s.District;
				return 1;
			}
			if (s != null && s.GangId == gangId) district = s.District;
		}
		catch { }
		return 0;
	}

	private static int CaptureTotal(GangWar gw, string gangId)
	{
		int zones = 0;
		try { zones = gw.Map.CountFor(gangId, gw.S); } catch { }
		return Math.Max(CaptureMin, Math.Min(CaptureMax, CaptureMin + zones));
	}

	private void TickFight(Fight f, GangWar gw, Ped me, int now, bool inside)
	{

		foreach (Member m in f.Members)
		{
			if (m.Dead) continue;
			if (m.Ped == null || !m.Ped.Exists() || m.Ped.IsDead)
			{
				m.Dead = true;
				m.Blip?.Delete();
				m.Blip = null;
				if (m.Ped != null && m.Ped.Exists())
				{
					if (GangAi.KilledBy(m.Ped, me)) f.Killed++;
					m.Ped.MarkAsNoLongerNeeded();
				}
			}
		}

		int alive = f.Alive;

		if (!f.Capture && !f.Ended)
		{
			int mode = Classify(gw, f.GangId, out int d);
			if (mode == 1)
			{
				f.Capture = true;
				f.District = d;
				f.Total = Math.Max(f.Total, CaptureTotal(gw, f.GangId));
				f.NextWaveAt = Math.Max(f.NextWaveAt, now + 8000);
				GssiLog.Write("gang backup: драка стала захватом банда=" + f.GangId + " район=" + d + " всего=" + f.Total + " уже=" + f.Sent);
			}
		}
		if (f.Capture && f.District != -2 && !f.Ended)
		{
			string owner = null;
			try { owner = gw.Map.DistrictOwner(f.District); } catch { }
			if (owner != f.GangId)
			{
				f.Total = f.Sent;
				f.WavePeople = f.WaveDone;
				GssiLog.Write("gang backup: район " + f.District + " сменил хозяина (" + owner + ") — волны прекращены банда=" + f.GangId);
			}
		}

		foreach (Member m in f.Members)
		{
			if (m.Dead) continue;
			Ped p = m.Ped;
			if (p.Position.DistanceTo(me.Position) < 45f && Function.Call<bool>(Hash.IS_PED_IN_COMBAT, p.Handle, 0)) { f.LastAggAt = now; break; }
		}

		float nearest = NearestDistance(f, me);
		string endWhy = null;
		bool immediate = false;
		if (nearest > FarDrop) { endWhy = "игрок дальше " + (int)FarDrop + " м"; immediate = true; }
		else if (now - f.CallAt > HardCapMs) endWhy = "слишком долго";
		else if (now - f.LastAggAt >= QuietMs && f.Sent > 0 && (now >= f.NextWaveAt || !f.Capture)) endWhy = "бой закончился, прошло " + (now - f.LastAggAt) / 1000 + " с";
		else if (now - f.LastAggAt >= QuietMs * 2) endWhy = "драка не началась";
		else if (f.Sent >= f.Total && alive == 0 && f.WavePeople == f.WaveDone && now - f.LastAggAt >= QuietMs) endWhy = "все побеждены";
		if (endWhy != null) { EndFight(f, endWhy, now, immediate); return; }

		if (!inside)
		{
			TickRides(f, me);
			TickWalkers(f, me);
			TickSpawn(f, gw, me, now);
		}
	}

	private static float NearestDistance(Fight f, Ped me)
	{
		float best = float.MaxValue;
		foreach (Member m in f.Members)
		{
			if (m.Dead || m.Ped == null || !m.Ped.Exists()) continue;
			best = Math.Min(best, m.Ped.Position.DistanceTo(me.Position));
		}
		foreach (Ride r in f.Rides)
		{
			if (r.Vehicle != null && r.Vehicle.Exists()) best = Math.Min(best, r.Vehicle.Position.DistanceTo(me.Position));
		}
		if (best == float.MaxValue) best = f.Origin.DistanceTo(me.Position);
		return best;
	}

	private void TickRides(Fight f, Ped me)
	{
		float t = T;
		foreach (Ride r in f.Rides)
		{
			if (r.Unloaded)
			{
				if (t >= r.FightAt)
				{
					r.FightAt = float.MaxValue;
					foreach (Member m in r.Crew.Where(x => !x.Dead && x.Ped.Exists())) GangAi.FightHated(m.Ped);
				}
				continue;
			}
			Member driver = r.Driver;
			bool carBad = r.Vehicle == null || !r.Vehicle.Exists() || r.Vehicle.IsDead;
			bool driverBad = driver == null || driver.Dead || !driver.Ped.Exists() || driver.Ped.IsDead || !driver.Ped.IsInVehicle();
			float dist = carBad ? 0f : r.Vehicle.Position.DistanceTo(me.Position);
			if (!carBad)
			{
				if (r.Vehicle.Speed < 0.5f) { if (r.StillSince < 0f) r.StillSince = t; } else r.StillSince = -1f;

				if (t - r.Since < 8f && Function.Call<float>(Hash.GET_ENTITY_HEIGHT_ABOVE_GROUND, r.Vehicle) > 2.5f && r.Vehicle.Velocity.Z > -1.5f)
					Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, r.Vehicle, 5f);
			}
			bool stuck = r.StillSince >= 0f && t - r.StillSince > 8f && t - r.Since > 12f;
			string why = null;
			if (carBad) why = "машина уничтожена";
			else if (driverBad) why = "водитель выбыл";
			else if (dist < 38f) why = "доехали";
			else if (stuck) why = "застряли";
			else if (t - r.Since > 75f) why = "долго едут";
			if (why != null)
			{
				r.Unloaded = true;
				r.FightAt = t + 1.5f;
				foreach (Member m in r.Crew.Where(x => !x.Dead && x.Ped.Exists() && x.Ped.IsInVehicle())) GangAi.LeaveCar(m.Ped, m.Ped.CurrentVehicle);
				GssiLog.Write("gang backup: прибыли банда=" + f.GangId + " (" + why + ") до игрока " + (int)dist + " м, людей " + r.Crew.Count(x => !x.Dead));
			}
			else if (t >= r.NextOrder)
			{
				GangAi.DriveTo(driver.Ped, r.Vehicle, me.Position, 25f, 1074528293, 18f);
				r.NextOrder = t + 3f;
			}
		}
	}

	private void TickWalkers(Fight f, Ped me)
	{
		float t = T;
		foreach (Member m in f.Members)
		{
			if (m.Dead) continue;
			Ped ped = m.Ped;
			if (m.Ride != null && !m.Ride.Unloaded) continue;
			if (t < m.RouseAt) continue;
			m.RouseAt = t + 4f;
			if (ped.IsInVehicle() || ped.IsRagdoll || ped.IsGettingUp || Function.Call<bool>(Hash.IS_PED_IN_COMBAT, ped.Handle, 0) || ped.Velocity.Length() > 0.6f) continue;
			if (ped.Position.DistanceTo(me.Position) < 90f) GangAi.FightHated(ped);
			else Function.Call(Hash.TASK_GO_TO_ENTITY, ped, me, -1, 30f, 3f, 1073741824, 0);
		}
	}

	private void TickSpawn(Fight f, GangWar gw, Ped me, int now)
	{
		if (f.Ended) return;
		if (f.WavePeople <= f.WaveDone)
		{

			if (f.Sent >= f.Total || now < f.NextWaveAt) return;
			int want = f.Capture ? rnd.Next(WaveMin, WaveMax + 1) : SimpleCount;
			want = Math.Min(want, f.Total - f.Sent);
			if (want <= 0) return;
			if (AliveNow + want > AliveCap)
			{
				if (now - f.NextWaveAt > 40000) { f.NextWaveAt = now + 5000; }
				return;
			}

			try { if (World.GetAllPeds().Length + want > PedHeadroomMax) { f.NextWaveAt = now + 4000; return; } } catch { }
			f.WavePeople = want; f.WaveDone = 0; f.WaveCars = 0; f.WaveFail = 0; f.WaveHasPos = false; f.SpotTries = 0; f.WaveNo++;
			f.NextCarAt = now;
		}
		if (now < f.NextCarAt) return;
		f.NextCarAt = now + 450;
		int left = f.WavePeople - f.WaveDone;
		if (!f.WaveHasPos)
		{
			if (!FindSpot(me, out Vector3 pos, out float hdg))
			{
				if (++f.SpotTries >= 24)
				{

					f.WavePeople = f.WaveDone;
					f.NoSpotFails++;
					f.NextWaveAt = now + 8000;
					GssiLog.Write("gang backup: нет подходящей дороги вне экрана банда=" + f.GangId + " (попытка " + f.NoSpotFails + ")");
					if (f.NoSpotFails >= 4) { f.Total = f.Sent; GssiLog.Write("gang backup: отмена — дорога не найдена банда=" + f.GangId); }
				}
				return;
			}
			f.WavePos = pos; f.WaveHeading = hdg; f.WaveHasPos = true;
		}

		GangAi ai = gw.Ai;
		int carsLeft = Math.Max(1, 2 - f.WaveCars);
		int per = f.WaveCars >= 2 ? Math.Min(4, left) : Math.Min(4, (left + carsLeft - 1) / carsLeft);
		Ride ride = null;
		if (f.WaveFail < 3 && per > 0) ride = ai.SpawnRide(f.Gang, f.WavePos, f.WaveHeading, per);
		if (ride != null && ride.Vehicle != null && ride.Vehicle.Exists())
		{
			f.WaveCars++;
			ride.Since = T;
			ride.NextOrder = T + 2f;
			ride.StillSince = -1f;
			f.Rides.Add(ride);
			foreach (Member m in ride.Crew) { f.Members.Add(m); GangAi.EnemyBlip(m, f.Gang); }
			f.WaveDone += ride.Crew.Count;
			f.Sent += ride.Crew.Count;
			if (ride.Driver != null) GangAi.DriveTo(ride.Driver.Ped, ride.Vehicle, me.Position, 25f, 1074528293, 18f);
			if (f.WaveCars == 1 || f.WaveDone >= f.WavePeople)
				GssiLog.Write("gang backup: волна " + f.WaveNo + " банда=" + f.GangId + " машина " + f.WaveCars + " людей " + ride.Crew.Count + " выехали из (" + (int)f.WavePos.X + "," + (int)f.WavePos.Y + "," + (int)f.WavePos.Z + ") до игрока " + (int)f.WavePos.DistanceTo(me.Position) + " м; живых " + f.Alive + ", отправлено " + f.Sent + "/" + f.Total);
		}
		else
		{
			f.WaveFail++;
		}

		bool carsDone = f.WaveCars >= 3 || (f.WaveFail >= 3);
		if (f.WaveDone >= f.WavePeople) carsDone = true;
		if (!carsDone) return;

		int rest = f.WavePeople - f.WaveDone;
		if (rest > 0 && f.WaveFail >= 3)
		{
			int made = 0;
			for (int i = 0; i < rest; i++)
			{
				Vector3 g = GangAi.FindGround(new Vector2(f.WavePos.X + (float)(rnd.NextDouble() * 10 - 5), f.WavePos.Y + (float)(rnd.NextDouble() * 10 - 5)), f.WavePos.Z);
				if (g == Vector3.Zero) continue;
				Ped ped = ai.SpawnGangPed(f.Gang, g);
				if (ped == null) continue;
				var m = new Member { Ped = ped };
				f.Members.Add(m);
				GangAi.EnemyBlip(m, f.Gang);
				GangAi.FightHated(ped);
				made++;
			}
			f.WaveDone += made;
			f.Sent += made;
			GssiLog.Write("gang backup: волна " + f.WaveNo + " банда=" + f.GangId + " без машин, пешком " + made + " из (" + (int)f.WavePos.X + "," + (int)f.WavePos.Y + ") до игрока " + (int)f.WavePos.DistanceTo(me.Position) + " м");
		}
		f.WavePeople = f.WaveDone;
		f.NoSpotFails = 0;
		f.NextWaveAt = now + (f.Capture ? rnd.Next(WaveGapMin, WaveGapMax + 1) : 1000000000);
		if (f.WaveDone == 0 && f.Sent == 0 && f.WaveNo >= 3) { f.Total = 0; GssiLog.Write("gang backup: отмена — не удалось создать людей банда=" + f.GangId); }
	}

	private static bool FindSpot(Ped me, out Vector3 pos, out float heading)
	{
		pos = Vector3.Zero; heading = 0f;
		Vector3 c = me.Position;
		for (int i = 0; i < 6; i++)
		{
			double a = rnd.NextDouble() * Math.PI * 2.0;
			float d = SpawnMin + (float)rnd.NextDouble() * (SpawnMax - SpawnMin);
			Vector3 v = c + new Vector3((float)Math.Cos(a) * d, (float)Math.Sin(a) * d, 0f);
			var op = new OutputArgument();
			var oh = new OutputArgument();
			if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, v.X, v.Y, c.Z, op, oh, 1, 3f, 0f)) continue;
			Vector3 n = op.GetResult<Vector3>();
			float dist = n.DistanceTo(c);
			if (dist < SpawnMin - 15f || dist > SpawnMax + 30f) continue;
			if (Math.Abs(n.Z - c.Z) > 45f) continue;
			if (Function.Call<bool>(Hash.IS_SPHERE_VISIBLE, n.X, n.Y, n.Z, 5f)) continue;
			if (Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, n.X, n.Y, n.Z) != 0) continue;
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, n.X, n.Y, n.Z);
			var gz = new OutputArgument();
			if (!Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, n.X, n.Y, n.Z + 2f, gz, false, false)) continue;
			if (Math.Abs(gz.GetResult<float>() - n.Z) > 3f) continue;
			if (World.GetNearbyVehicles(n, 8f).Length != 0) continue;
			pos = n + new Vector3(0f, 0f, 0.5f);
			heading = oh.GetResult<float>();
			return true;
		}
		return false;
	}

	private void EndAll(string why, int now, bool instant)
	{
		foreach (Fight f in fights.Values.ToList()) EndFight(f, why, now, instant);
	}

	private void EndFight(Fight f, string why, int now, bool immediate)
	{
		if (f.Ended) return;
		f.Ended = true;
		fights.Remove(f.GangId);
		int removed = 0;
		foreach (Member m in f.Members)
		{
			m.Blip?.Delete();
			m.Blip = null;
			if (m.Ped == null || !m.Ped.Exists()) continue;
			m.Ped.IsPersistent = false;
			if (m.Dead || m.Ped.IsDead) { m.Ped.MarkAsNoLongerNeeded(); continue; }
			removed++;
			leaving.Add(new Leaving { Ped = m.Ped, Until = now + 25000 });
		}
		foreach (Ride r in f.Rides)
		{
			if (r.Vehicle == null || !r.Vehicle.Exists()) continue;
			r.Vehicle.IsPersistent = false;
			leaving.Add(new Leaving { Veh = r.Vehicle, Until = now + 25000 });
		}
		GssiLog.Write("gang backup: конец банда=" + f.GangId + " причина=" + why + " отправлено " + f.Sent + "/" + f.Total + ", убито игроком " + f.Killed + ", к уборке " + removed + " чел. и " + f.Rides.Count + " маш.");

		try
		{
			GangWar gw = GW;
			Session s = gw?.Ai.Active;
			bool otherWar = s != null && s.GangId == f.GangId && s.Alert == Alert.Hostile;
			if (gw != null && !otherWar && !fights.ContainsKey(f.GangId)) gw.Ai.SetAttitude(f.GangId, Relationship.Neutral);
		}
		catch { }
		UpdateLeaving(now);
	}

	private void UpdateLeaving(int now)
	{
		if (leaving.Count == 0) return;
		Ped me = Game.Player.Character;
		bool meOk = me != null && me.Exists();
		for (int i = leaving.Count - 1; i >= 0; i--)
		{
			Leaving l = leaving[i];
			Entity e = l.Ped != null ? (Entity)l.Ped : l.Veh;
			if (e == null || !e.Exists()) { leaving.RemoveAt(i); continue; }
			bool far = !meOk || e.Position.DistanceTo(me.Position) > 90f;
			if (!e.IsOnScreen && (far || now >= l.Until))
			{
				if (l.Ped != null) { Blip b = l.Ped.AttachedBlip; if (b != null && b.Exists()) b.Delete(); }
				e.Delete();
				leaving.RemoveAt(i);
			}
			else if (now >= l.Until + 20000)
			{
				e.MarkAsNoLongerNeeded();
				leaving.RemoveAt(i);
			}
		}
	}

	private void Abort()
	{
		try
		{
			foreach (Fight f in fights.Values.ToList())
			{
				foreach (Member m in f.Members)
				{
					m.Blip?.Delete();
					if (m.Ped != null && m.Ped.Exists()) { m.Ped.IsPersistent = false; m.Ped.Delete(); }
				}
				foreach (Ride r in f.Rides)
					if (r.Vehicle != null && r.Vehicle.Exists()) { r.Vehicle.IsPersistent = false; r.Vehicle.Delete(); }
				GssiLog.Write("gang backup: убрано при выгрузке банда=" + f.GangId + " людей " + f.Members.Count + " машин " + f.Rides.Count);
			}
			fights.Clear();
			foreach (Leaving l in leaving)
			{
				try { if (l.Ped != null && l.Ped.Exists()) l.Ped.Delete(); if (l.Veh != null && l.Veh.Exists()) l.Veh.Delete(); } catch { }
			}
			leaving.Clear();
		}
		catch { }
	}
}
