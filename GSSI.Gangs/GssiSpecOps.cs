using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Gangs;

public class GssiSpecOps
{
	public const int MaxSize = 20;
	private const float Speed = 22f;

	private readonly GangWar gw;
	private readonly Random rnd = new Random();
	private int target = int.MinValue;
	private Vector2 pos, to;
	private Blip blip;
	private WarState war;
	private readonly List<Ride> rides = new List<Ride>();
	private readonly Dictionary<Ride, Ped> gunners = new Dictionary<Ride, Ped>();

	private static int TurretSeat(Vehicle v)
	{
		int n = Function.Call<int>(Hash.GET_VEHICLE_MODEL_NUMBER_OF_SEATS, v.Model.Hash);
		for (int i = 0; i < n - 1; i++)
		{
			if (Function.Call<bool>((Hash)0xE33FFA906CE74880UL, v.Handle, i)) return i;
		}
		return int.MinValue;
	}

	private static void LockGunner(Ped p)
	{
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, p, 3, false);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, p, 1, true);
		Function.Call(Hash.SET_PED_CONFIG_FLAG, p, 184, true);
		Function.Call(Hash.SET_PED_CAN_BE_DRAGGED_OUT, p, false);
		Function.Call(Hash.SET_PED_KEEP_TASK, p, true);
		Function.Call(Hash.TASK_COMBAT_HATED_TARGETS_AROUND_PED, p, 150f, 0);
	}
	private float nextCheck;
	private float last = -1f;

	public GssiSpecOps(GangWar gw)
	{
		this.gw = gw;
	}

	public int Size => Math.Max(0, Math.Min(MaxSize, gw.S.SpecSize));
	public bool Busy => target != int.MinValue;
	public int Target => target;

	public bool IsSpec(WarState w) => w != null && war == w;

	public float OddsBonus(WarState w) => IsSpec(w) ? 0.15f + Size * 0.015f : 0f;

	public string Recruit()
	{
		int need = MaxSize - Size;
		if (need <= 0) return "Спецгруппа уже полная";
		if (Busy) return "Спецгруппа на задании";
		int got = 0;
		foreach (int d in gw.Map.DistrictsOf(gw.S.MyGangId, gw.S).Where(x => gw.Wars.WarIn(x) == null).OrderByDescending(x => gw.Map.Fighters(x)))
		{
			if (got >= need) break;
			int max = Math.Max(1, gw.Map.MaxFightersOf(d));
			int take = Math.Min(need - got, gw.Map.Fighters(d) - 3);
			if (take <= 0) continue;
			int res = (int)Math.Ceiling(take * 100f / max);
			gw.Map.AdjustResources(d, -res, save: false);
			got += take;
		}
		if (got == 0) return "В районах не хватает бойцов (нужно больше 3 в районе)";
		gw.Map.Save();
		gw.S.SpecSize = Size + got;
		gw.SaveSettings();
		return null;
	}

	public string Disband()
	{
		if (Busy) return "Спецгруппа на задании";
		int left = Size;
		if (left == 0) return "Спецгруппа пустая";
		foreach (int d in gw.Map.DistrictsOf(gw.S.MyGangId, gw.S).OrderBy(x => gw.Map.Resources(x)))
		{
			if (left <= 0) break;
			int max = Math.Max(1, gw.Map.MaxFightersOf(d));
			int room = (int)((100 - gw.Map.Resources(d)) * max / 100f);
			int put = Math.Min(left, room);
			if (put <= 0) continue;
			gw.Map.AdjustResources(d, (int)Math.Ceiling(put * 100f / max), save: false);
			left -= put;
		}
		gw.Map.Save();
		gw.S.SpecSize = left;
		gw.SaveSettings();
		return null;
	}

	public string CantSend(int d)
	{
		string me = gw.S.MyGangId;
		if (string.IsNullOrEmpty(me)) return "Нет своей банды";
		if (Busy) return "Спецгруппа уже на задании";
		if (Size < 6) return "Мало бойцов — пополните группу";
		string o = gw.Map.DistrictOwner(d);
		if (o == "" || o == me) return "Только район другой банды";
		if (gw.Ai.FriendlyToPlayer(o)) return "Это союзник";
		if (gw.Wars.WarIn(d) != null) return "Там уже идёт война";
		if (gw.Map.DistrictsOf(me, gw.S).Count == 0) return "Нет своих районов";
		return null;
	}

	public string Send(int d)
	{
		string err = CantSend(d);
		if (err != null) return err;
		string me = gw.S.MyGangId;
		Vector2 dest = gw.Map.DistrictCenter(d);
		int home = gw.Map.DistrictsOf(me, gw.S).OrderBy(x => gw.Map.DistrictCenter(x).DistanceTo(dest)).First();
		target = d;
		pos = gw.Map.DistrictCenter(home);
		to = dest;
		war = null;
		blip = BlipReg.Make(new Vector3(pos.X, pos.Y, 0f));
		Function.Call(Hash.SET_BLIP_SPRITE, blip.Handle, 426);
		GssiLife.OwnBlip.People(blip);
		blip.Name = "Спецгруппа (" + Size + " бойцов)";
		Function.Call(Hash.SET_BLIP_AS_SHORT_RANGE, blip.Handle, false);
		Log.Write($"Spec ops: {Size} to district {d}");
		return null;
	}

	public void Tick(Ped player)
	{
		float now = GSSI.Ui.Ui.Time;
		float dt = last < 0f ? 0f : Math.Min(1f, now - last);
		last = now;
		if (!Busy) return;
		try { Step(player, dt, now); }
		catch (Exception ex) { Log.Write("Spec ops error: " + ex.Message); End(false, 0); }
	}

	private void Step(Ped player, float dt, float now)
	{
		Vector2 pp = new Vector2(player.Position.X, player.Position.Y);
		if (war == null)
		{

			if (rides.Count > 0)
			{
				Ride lead = rides.FirstOrDefault(r => r.Vehicle != null && r.Vehicle.Exists() && !r.Vehicle.IsDead);
				if (lead == null) { End(false, Size); return; }
				pos = new Vector2(lead.Vehicle.Position.X, lead.Vehicle.Position.Y);
				if (now >= nextCheck)
				{
					nextCheck = now + 6f;
					foreach (Ride r in rides) if (r.Driver != null && r.Driver.Ped.Exists() && r.Vehicle.Exists() && r.Vehicle.Speed < 0.5f) DriveTo(r);
				}
			}
			else
			{
				Vector2 dir = to - pos;
				float left = dir.Length();
				if (left > 1f) { dir.Normalize(); pos += dir * Math.Min(left, Speed * dt); }
				if (pp.DistanceTo(pos) < 350f && pp.DistanceTo(pos) > 100f) SpawnConvoy(player);
			}
			if (blip != null && blip.Exists() && rides.Count == 0) blip.Position = new Vector3(pos.X, pos.Y, 0f);
			if (pos.DistanceTo(to) < 150f) Arrive();
			return;
		}

		if (!gw.Map.Wars.Contains(war))
		{
			bool won = gw.Map.DistrictOwner(target) == gw.S.MyGangId;
			int lost = won ? rnd.Next(1, 5) : Math.Max(3, Size / 2);
			if (rides.Count > 0)
			{
				int dead = rides.SelectMany(r => r.Crew).Count(m => m.Ped == null || !m.Ped.Exists() || m.Ped.IsDead);
				lost = Math.Max(lost / 2, dead);
			}
			End(won, lost);
		}
	}

	private void Arrive()
	{
		war = gw.Wars.StartWarOn(gw.S.MyGangId, target, 2f);
		if (war == null) { End(false, 0); return; }
		if (blip != null && blip.Exists()) blip.Delete();
		blip = null;
		foreach (Ride r in rides)
		{
			foreach (Member m in r.Crew)
			{
				if (m.Ped == null || !m.Ped.Exists()) continue;
				if (gunners.TryGetValue(r, out Ped g) && g == m.Ped) { LockGunner(m.Ped); continue; }
				Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, m.Ped, 3, true);
				Function.Call(Hash.TASK_LEAVE_VEHICLE, m.Ped, r.Vehicle, 0);
				Function.Call(Hash.TASK_COMBAT_HATED_TARGETS_AROUND_PED, m.Ped, 120f, 0);
			}
		}
		Toast.Show("Спецгруппа", "Спецгруппа на месте — захват начался: " + gw.Map.AreaName(target), new Col(90, 200, 120));
	}

	private void SpawnConvoy(Ped player)
	{
		Gang me = gw.S.Find(gw.S.MyGangId);
		if (me == null) return;
		int cars = Math.Min(4, (Size + 2) / 3);
		Vector3 at = new Vector3(pos.X, pos.Y, player.Position.Z);
		for (int i = 0; i < cars; i++)
		{
			OutputArgument op = new OutputArgument(), oh = new OutputArgument(), ol = new OutputArgument();
			if (!Function.Call<bool>(Hash.GET_NTH_CLOSEST_VEHICLE_NODE_WITH_HEADING, at.X, at.Y, at.Z, 1 + i * 3, op, oh, ol, 1, 3f, 0f)) continue;

			Ride r = gw.Ai.SpawnRide(me, op.GetResult<Vector3>() + new Vector3(0f, 0f, 0.5f), oh.GetResult<float>(), 3);
			if (r == null) continue;

			int ts = TurretSeat(r.Vehicle);
			if (ts != int.MinValue && r.Crew.Count > 1)
			{
				Ped occ = r.Vehicle.GetPedOnSeat((VehicleSeat)ts);
				Ped gun = (occ != null && occ.Exists()) ? occ : r.Crew[r.Crew.Count - 1].Ped;
				if (occ == null || !occ.Exists()) Function.Call(Hash.SET_PED_INTO_VEHICLE, gun, r.Vehicle, ts);
				gunners[r] = gun;
				LockGunner(gun);
			}
			foreach (Member m in r.Crew)
			{
				m.Ped.Weapons.Give(WeaponHash.CombatMG, 600, true, true);
				m.Ped.Armor = 100;
				m.Ped.MaxHealth = 300;
				m.Ped.Health = 300;
				Function.Call(Hash.SET_PED_COMBAT_ABILITY, m.Ped, 2);
			}
			Blip b = r.Vehicle.AddBlip();
			Function.Call(Hash.SET_BLIP_SPRITE, b.Handle, 426);
			GssiLife.OwnBlip.People(b);
			b.Name = "Спецгруппа";
			rides.Add(r);
			DriveTo(r);
		}
		if (rides.Count > 0 && blip != null && blip.Exists()) { blip.Delete(); blip = null; }
	}

	private void DriveTo(Ride r)
	{
		if (r.Driver == null || !r.Driver.Ped.Exists()) return;
		Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE, r.Driver.Ped, r.Vehicle, to.X, to.Y, r.Vehicle.Position.Z, 24f, 786603, 40f);
	}

	private void End(bool won, int lost)
	{
		int before = Size;
		gw.S.SpecSize = Math.Max(0, Size - lost);
		gw.SaveSettings();
		if (target != int.MinValue)
		{
			string area = gw.Map.AreaName(target);
			Toast.Show(won ? "Спецгруппа: район захвачен" : "Спецгруппа: захват не удался",
				area + string.Format(" — потери {0}, в группе {1}/{2}", before - Size, Size, MaxSize),
				won ? new Col(90, 200, 120) : Theme.Accent);
			Log.Write($"Spec ops done: won={won}, lost {before - Size}");
		}
		Cleanup();
	}

	public void Cleanup()
	{
		if (blip != null && blip.Exists()) blip.Delete();
		blip = null;
		foreach (Ride r in rides)
		{
			foreach (Member m in r.Crew)
			{
				if (m.Ped == null || !m.Ped.Exists()) continue;
				if (m.Ped.AttachedBlip != null && m.Ped.AttachedBlip.Exists()) m.Ped.AttachedBlip.Delete();
				m.Ped.MarkAsNoLongerNeeded();
			}
			if (r.Vehicle != null && r.Vehicle.Exists())
			{
				if (r.Vehicle.AttachedBlip != null && r.Vehicle.AttachedBlip.Exists()) r.Vehicle.AttachedBlip.Delete();
				r.Vehicle.MarkAsNoLongerNeeded();
			}
		}
		rides.Clear();
		gunners.Clear();
		target = int.MinValue;
		war = null;
	}
}
