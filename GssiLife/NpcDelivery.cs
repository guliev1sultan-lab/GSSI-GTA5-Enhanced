using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class NpcDelivery
{

	internal const int FeePercent = 0;
	internal const int WagePerHour = 50;
	internal const int BonusMin = 300, BonusMax = 1000;
	private const float Speed = 17f;
	private const string SaveKey = "npcdel.list";
	private static readonly string[] EscortModels = { "technical", "insurgent3", "technical3", "insurgent", "fbi2" };
	private static readonly string[] RobberModels = { "g_m_y_mexgoon_02", "g_m_y_ballaorig_01", "g_m_y_lost_01", "g_m_y_salvagoon_01" };

	private sealed class Job
	{
		public string Owner;
		public string Label;
		public long Pay;
		public Vector2 From, Pos, To;
		public string Truck;
		public string Effect;
		public bool Ambush;
		public bool Sea;
		public bool AmbushDone;
		public Blip Blip;
		public Vehicle Cargo, Lead, Rear;
		public readonly List<Ped> Peds = new List<Ped>();
		public readonly List<Ped> Gunners = new List<Ped>();
		public readonly List<Ped> Robbers = new List<Ped>();
		public readonly List<Vehicle> RobberCars = new List<Vehicle>();
		public bool Fighting;
		public int CalmSince;
		public int SpawnedAt;
		public Vector3 LastPos;
		public int LastMoveAt;
		public int NextOrder;
		public Vector2 Wp;
		public bool HasWp;
		public float Z = 30f;
		public int WaitNodesUntil;
		public double ActiveMs;
		public int NextSpawnTry;
		public int StuckNearSince;
		public int CreatedAt;
	}

	internal static NpcDelivery Instance;

	internal const int MaxJobs = 12;
	private const int MaxRealJobs = 2;
	internal int JobCount => jobs.Count;

	internal int ProgressPct(string label, string effect)
	{
		foreach (Job j in jobs)
			if (j.Label == label && (j.Effect ?? "") == (effect ?? "")) return (int)Math.Round(Math.Max(0f, Math.Min(1f, Progress(j))) * 100f);
		return -1;
	}

	internal static event Action<string, string, long, bool> CrewPaid;
	internal static event Action<string, long, bool> SaleDone;
	private readonly List<Job> jobs = new List<Job>();
	private bool loaded;
	private int lastTick;
	private readonly Random rnd = new Random();

	internal NpcDelivery()
	{
		Instance = this;
	}

	internal string Start(PlayerState s, string owner, string label, Vector3 from, long pay, string truck = "mule")
	{
		if (jobs.Count >= MaxJobs) return "Все курьеры заняты — дождитесь доставки";
		if (Duplicate(owner, label, null)) return "Такая поездка уже отправлена";
		bool sea = IslandBiz.OnIsland(from);
		Vector2 to = sea ? IslandBiz.SeaPort(rnd) : DropPoint(from);
		var j = new Job
		{
			Owner = owner, Label = label, Pay = pay * (100 - FeePercent) / 100,
			From = new Vector2(from.X, from.Y), Pos = new Vector2(from.X, from.Y), To = to, Truck = truck,
			Ambush = !sea && rnd.Next(100) < 30, CreatedAt = Game.GameTime, Sea = sea
		};
		jobs.Add(j);
		MakeBlip(j);
		SaveList(s);
		GssiNotify.Job("Курьер", (sea ? "плывёт морем — " : "выехал — ") + label + " (по прибытии $" + j.Pay.ToString("N0") + ")");
		GssiLog.Write("npc delivery: " + owner + " " + label + " $" + j.Pay + " ambush=" + j.Ambush);
		return null;
	}

	internal string Fetch(PlayerState s, string owner, string label, Vector3 business, string effect, string truck = "speedo")
	{
		if (jobs.Count >= MaxJobs) return "Все рабочие заняты — дождитесь возвращения";
		if (Duplicate(owner, label, effect)) return "Такая поездка уже отправлена";
		bool sea = IslandBiz.OnIsland(business);
		Vector2 from = sea ? IslandBiz.SeaPort(rnd) : DropPoint(business);
		var j = new Job
		{
			Owner = owner, Label = label, Pay = 0, Effect = effect,
			From = from, Pos = from, To = new Vector2(business.X, business.Y), Truck = truck,
			Ambush = !sea && rnd.Next(100) < 10, CreatedAt = Game.GameTime, Sea = sea
		};
		jobs.Add(j);
		MakeBlip(j);
		SaveList(s);
		GssiNotify.Job("Рабочие", (sea ? "плывут на материк — " : "выехали — ") + label);
		GssiLog.Write("npc fetch: " + owner + " " + label + " " + effect);
		return null;
	}

	private bool Duplicate(string owner, string label, string effect)
	{
		int now = Game.GameTime;
		foreach (Job x in jobs)
		{
			if (x.Owner == owner && x.Label == label && (x.Effect ?? "") == (effect ?? "") && now - x.CreatedAt >= 0 && now - x.CreatedAt < 8000)
			{
				GssiLog.Write("npc delivery: повтор отброшен: " + owner + " " + label + " " + effect);
				return true;
			}
		}
		return false;
	}

	private Vector2 DropPoint(Vector3 from)
	{
		for (int i = 0; i < 15; i++)
		{
			double a = rnd.NextDouble() * Math.PI * 2;
			float d = 1500f + (float)rnd.NextDouble() * 1500f;
			Vector3 p = new Vector3(from.X + (float)Math.Cos(a) * d, from.Y + (float)Math.Sin(a) * d, from.Z);
			if (p.X < -3300 || p.X > 3800 || p.Y < -3500 || p.Y > 7500) continue;
			OutputArgument op = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE, p.X, p.Y, p.Z, op, 1, 3f, 0f))
			{
				Vector3 n = op.GetResult<Vector3>();
				if (n.DistanceTo(from) > 1000f) return new Vector2(n.X, n.Y);
			}
		}
		return new Vector2(from.X + 1500f, from.Y);
	}

	private void MakeBlip(Job j)
	{
		if (j.Blip != null && j.Blip.Exists()) j.Blip.Delete();
		j.Blip = BlipReg.Make(new Vector3(j.Pos.X, j.Pos.Y, 0f));

		Function.Call(Hash.SHOW_HEADING_INDICATOR_ON_BLIP, j.Blip.Handle, true);
		OwnBlip.Trip(j.Blip, j.Owner, j.Label, j.Effect);
		Function.Call(Hash.SET_BLIP_PRIORITY, j.Blip.Handle, 12);
	}

	internal void Tick(PlayerState s, Action save)
	{
		if (s == null) return;
		if (!loaded) { loaded = true; LoadList(s); }
		lastSave = save;
		float dt = lastTick == 0 ? 0f : Math.Min(1f, (Game.GameTime - lastTick) / 1000f);
		lastTick = Game.GameTime;
		if (jobs.Count == 0) return;
		Ped me = Game.Player.Character;
		Vector2 pp = new Vector2(me.Position.X, me.Position.Y);
		foreach (Job j in jobs.ToList())
		{
			j.ActiveMs += dt * 1000.0;
			try
			{
				if (j.Cargo != null) RealTick(j, s, save, pp);
				else VirtualTick(j, s, save, pp, dt);
			}
			catch (Exception ex)
			{
				GssiLog.Write("npc delivery: " + ex.Message);
				Despawn(j);
			}
		}
	}

	private float Progress(Job j)
	{
		float all = j.From.DistanceTo(j.To);
		return all < 1f ? 1f : 1f - j.Pos.DistanceTo(j.To) / all;
	}

	private void VirtualTick(Job j, PlayerState s, Action save, Vector2 pp, float dt)
	{

		if (j.Sea)
		{
			Vector2 sd = j.To - j.Pos;
			float sl = sd.Length();
			if (sl < (string.IsNullOrEmpty(j.Effect) ? 40f : 70f)) { Arrive(j, s, save); return; }
			sd.Normalize();
			j.Pos += sd * Math.Min(sl, IslandBiz.SeaSpeed * dt);
			if (j.Blip != null && j.Blip.Exists())
			{
				j.Blip.Position = new Vector3(j.Pos.X, j.Pos.Y, 0f);
				Function.Call(Hash.SET_BLIP_ROTATION, j.Blip.Handle, (int)(Math.Atan2(-sd.X, sd.Y) * 180.0 / Math.PI));
			}
			return;
		}
		Vector2 dir = j.To - j.Pos;
		float left = dir.Length();
		if (left < (string.IsNullOrEmpty(j.Effect) ? 40f : 70f)) { Arrive(j, s, save); return; }

		if (!j.HasWp || j.Pos.DistanceTo(j.Wp) < 8f) NextWaypoint(j, left);
		Vector2 aim = j.HasWp ? j.Wp : j.To;
		dir = aim - j.Pos;
		float seg = dir.Length();
		if (seg > 0.01f)
		{
			dir.Normalize();
			j.Pos += dir * Math.Min(seg, Speed * dt);
		}
		if (j.Blip != null && j.Blip.Exists())
		{
			j.Blip.Position = new Vector3(j.Pos.X, j.Pos.Y, 0f);
			Function.Call(Hash.SET_BLIP_ROTATION, j.Blip.Handle, (int)(Math.Atan2(-dir.X, dir.Y) * 180.0 / Math.PI));
		}

		if (j.Ambush && !j.AmbushDone && Progress(j) > 0.4f)
		{
			j.AmbushDone = true;
			if (rnd.Next(100) < (string.IsNullOrEmpty(j.Effect) ? 75 : 50))
				GssiNotify.Job("Курьер", "напали, охрана отбилась — " + j.Label);
			else { Lost(j, s, "на колонну напали — груз отбили"); return; }
		}
		float d = pp.DistanceTo(j.Pos);
		if (Game.GameTime < j.NextSpawnTry) return;
		if (d < 300f) j.NextSpawnTry = Game.GameTime + 2000;
		if (d < 300f && (d > 90f || !j.HasWp)) SpawnReal(j);

		else if (d <= 90f && d > 35f) SpawnReal(j);
	}

	private void NextWaypoint(Job j, float left)
	{
		if (left < 120f) { j.Wp = j.To; j.HasWp = true; return; }
		Vector2 d = j.To - j.Pos; d.Normalize();
		Vector2 probe = j.Pos + d * 80f;
		Function.Call(Hash.REQUEST_PATH_NODES_IN_AREA_THIS_FRAME, Math.Min(j.Pos.X, probe.X) - 150f, Math.Min(j.Pos.Y, probe.Y) - 150f, Math.Max(j.Pos.X, probe.X) + 150f, Math.Max(j.Pos.Y, probe.Y) + 150f);
		if (!Function.Call<bool>(Hash.ARE_NODES_LOADED_FOR_AREA, Math.Min(j.Pos.X, probe.X) - 150f, Math.Min(j.Pos.Y, probe.Y) - 150f, Math.Max(j.Pos.X, probe.X) + 150f, Math.Max(j.Pos.Y, probe.Y) + 150f))
		{

			if (j.WaitNodesUntil == 0) j.WaitNodesUntil = Game.GameTime + 4000;
			if (Game.GameTime < j.WaitNodesUntil) { j.Wp = j.Pos; j.HasWp = true; return; }
		}
		j.WaitNodesUntil = 0;
		for (int nth = 1; nth <= 6; nth++)
		{
			OutputArgument op = new OutputArgument();
			if (!Function.Call<bool>(Hash.GET_NTH_CLOSEST_VEHICLE_NODE, probe.X, probe.Y, j.Z, nth, op, 0, 0f, 0f)) break;
			Vector3 n = op.GetResult<Vector3>();
			Vector2 n2 = new Vector2(n.X, n.Y);
			if (n2.DistanceTo(j.To) < left - 10f && n2.DistanceTo(j.Pos) < 160f)
			{
				j.Wp = n2; j.HasWp = true; j.Z = n.Z;
				return;
			}
		}

		j.Wp = probe; j.HasWp = true;
	}

	private static Vector3 Fwd(float h) => new Vector3(-(float)Math.Sin(h * Math.PI / 180), (float)Math.Cos(h * Math.PI / 180), 0f);

	private void SpawnReal(Job j)
	{
		if (jobs.Count(x => x.Cargo != null) >= MaxRealJobs) return;
		Ped me = Game.Player.Character;
		OutputArgument op = new OutputArgument(), oh = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, j.Pos.X, j.Pos.Y, me.Position.Z, op, oh, 1, 3f, 0f)) return;
		Vector3 at = op.GetResult<Vector3>() + new Vector3(0f, 0f, 0.5f);
		float h = oh.GetResult<float>();
		Vector3 fwd = Fwd(h);
		if (Vector3.Dot(fwd, new Vector3(j.To.X - at.X, j.To.Y - at.Y, 0f)) < 0f) { h += 180f; fwd = -fwd; }
		j.Cargo = Car(new Model(j.Truck).IsInCdImage ? j.Truck : "mule", at, h);
		if (j.Cargo == null) return;
		Crew(j, j.Cargo, -1, "a_m_y_business_02", false);
		if (!string.IsNullOrEmpty(j.Effect))
		{
			Crew(j, j.Cargo, 0, "s_m_m_highsec_01", true);
		}

		{
			string esc = EscortModels.First(m => new Model(m).IsInCdImage);
			j.Lead = Car(esc, at + fwd * 16f, h);
			j.Rear = Car(esc, at - fwd * 16f, h);
		}
		foreach (Vehicle v in new[] { j.Lead, j.Rear })
		{
			if (v == null) continue;
			Function.Call(Hash.SET_VEHICLE_COLOURS, v, 0, 0);
			v.CanTiresBurst = false;
			Crew(j, v, -1, "s_m_m_highsec_01", true);
			Crew(j, v, 0, "s_m_m_highsec_01", true);
			int ts = TurretSeat(v);
			if (ts != int.MinValue)
			{
				Ped g = Crew(j, v, ts, "s_m_m_highsec_01", true);
				if (g != null) { j.Gunners.Add(g); LockGunner(g); }
			}
		}
		if (j.Blip != null && j.Blip.Exists()) j.Blip.Delete();
		j.Blip = j.Cargo.AddBlip();
		OwnBlip.Trip(j.Blip, j.Owner, j.Label, j.Effect);
		j.LastPos = j.Cargo.Position;
		j.LastMoveAt = j.SpawnedAt = Game.GameTime;
		Orders(j);
	}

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
	}

	private static Vehicle Car(string model, Vector3 at, float h)
	{
		Model m = new Model(model);
		if (!m.IsInCdImage || !m.Request(3000)) return null;
		Vehicle v = GSSI.Core.Spawn.Vehicle(m, at, h, "npc delivery");
		m.MarkAsNoLongerNeeded();
		if (v == null) return null;
		v.IsPersistent = true;
		Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v, 5f);
		v.IsEngineRunning = true;
		return v;
	}

	private static Ped Crew(Job j, Vehicle v, int seat, string model, bool guard)
	{
		Model m = new Model(model);
		if (!m.Request(3000)) return null;
		Ped p = Function.Call<Ped>(Hash.CREATE_PED_INSIDE_VEHICLE, v, 26, m.Hash, seat, false, false);
		m.MarkAsNoLongerNeeded();
		if (p == null || !p.Exists()) return null;
		p.IsPersistent = true;
		Function.Call(Hash.SET_PED_RELATIONSHIP_GROUP_HASH, p, Game.Player.Character.RelationshipGroup.Hash);
		if (guard)
		{
			p.Weapons.Give(WeaponHash.CarbineRifle, 600, true, true);
			p.Armor = 100;
			p.MaxHealth = 300;
			p.Health = 300;
			Function.Call(Hash.SET_PED_COMBAT_ABILITY, p, 2);
		}
		else
		{
			p.BlockPermanentEvents = true;
			Function.Call(Hash.SET_PED_CAN_BE_DRAGGED_OUT, p, false);
		}
		j.Peds.Add(p);
		return p;
	}

	private static Ped Driver(Vehicle v) => v != null && v.Exists() ? v.GetPedOnSeat(VehicleSeat.Driver) : null;

	private void Orders(Job j)
	{
		Ped l = Driver(j.Lead);
		Ped c = Driver(j.Cargo);
		Ped r = Driver(j.Rear);
		bool leadOk = l != null && l.Exists() && !l.IsDead && j.Lead.Exists() && !j.Lead.IsDead;
		if (leadOk)
		{
			Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE, l, j.Lead, j.To.X, j.To.Y, j.Lead.Position.Z, 18f, 786603, 25f);
			if (c != null && c.Exists()) Function.Call(Hash.TASK_VEHICLE_ESCORT, c, j.Cargo, j.Lead, -1, 22f, 786603, 9f, 0, 20f);
		}
		else if (c != null && c.Exists())
		{
			Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE, c, j.Cargo, j.To.X, j.To.Y, j.Cargo.Position.Z, 18f, 786603, 25f);
		}
		if (r != null && r.Exists() && !r.IsDead && j.Rear.Exists()) Function.Call(Hash.TASK_VEHICLE_ESCORT, r, j.Rear, j.Cargo, -1, 22f, 786603, 9f, 0, 20f);
		foreach (Ped g in j.Gunners) if (g.Exists() && !g.IsDead) Function.Call(Hash.TASK_COMBAT_HATED_TARGETS_AROUND_PED, g, 150f, 0);
		j.NextOrder = Game.GameTime + 8000;
	}

	private void RealTick(Job j, PlayerState s, Action save, Vector2 pp)
	{
		Ped courier = Driver(j.Cargo) ?? j.Peds.FirstOrDefault();
		if (j.Cargo == null || !j.Cargo.Exists() || j.Cargo.IsDead || courier == null || !courier.Exists() || courier.IsDead)
		{
			Lost(j, s, "курьер погиб — груз потерян");
			return;
		}
		Vector3 cp = j.Cargo.Position;
		j.Pos = new Vector2(cp.X, cp.Y);
		float arriveR = string.IsNullOrEmpty(j.Effect) ? 40f : 70f;
		if (j.Pos.DistanceTo(j.To) < arriveR) { Arrive(j, s, save); return; }

		if (j.Pos.DistanceTo(j.To) < 120f && j.Cargo.Speed < 1f)
		{
			if (j.StuckNearSince == 0) j.StuckNearSince = Game.GameTime;
			else if (Game.GameTime - j.StuckNearSince > 20000) { Arrive(j, s, save); return; }
		}
		else j.StuckNearSince = 0;

		if (j.Ambush && !j.AmbushDone && Game.GameTime - j.SpawnedAt > 15000) { j.AmbushDone = true; SpawnRobbers(j); }
		bool danger = j.Robbers.Any(p => p.Exists() && !p.IsDead && p.Position.DistanceTo(cp) < 150f) || Shot(j);
		if (danger)
		{
			j.CalmSince = 0;
			if (!j.Fighting) StartFight(j);
			return;
		}
		if (j.Fighting)
		{
			if (j.CalmSince == 0) j.CalmSince = Game.GameTime;
			if (Game.GameTime - j.CalmSince > 6000) EndFight(j);
			return;
		}
		if (cp.DistanceTo(j.LastPos) > 6f) { j.LastPos = cp; j.LastMoveAt = Game.GameTime; }
		else if (Game.GameTime - j.LastMoveAt > 25000)
		{
			if (!j.Cargo.IsOnScreen) Push(j); else Orders(j);
			j.LastMoveAt = Game.GameTime;
		}
		if (Game.GameTime > j.NextOrder && j.Cargo.Speed < 1f) Orders(j);
		if (pp.DistanceTo(j.Pos) > 450f && !j.Cargo.IsOnScreen) Despawn(j);
	}

	private static bool Shot(Job j)
	{
		bool hit = false;
		foreach (Entity e in j.Peds.Cast<Entity>().Concat(new Entity[] { j.Cargo, j.Lead, j.Rear }))
		{
			if (e == null || !e.Exists()) continue;
			if (Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ANY_PED, e.Handle))
			{
				hit = true;
				Function.Call(Hash.CLEAR_ENTITY_LAST_DAMAGE_ENTITY, e.Handle);
			}
		}
		return hit;
	}

	private void StartFight(Job j)
	{
		j.Fighting = true;
		foreach (Vehicle v in new[] { j.Lead, j.Cargo, j.Rear }) if (v != null && v.Exists()) Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, Driver(v), v, 1, 3000);
		Ped courier = Driver(j.Cargo);
		if (courier != null && courier.Exists())
		{
			Function.Call(Hash.CLEAR_PED_TASKS, courier);
			Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, courier, j.Cargo, 1, 600000);
			Function.Call(Hash.REQUEST_ANIM_DICT, "veh@low@front_ds@idle_duck");
			Function.Call(Hash.TASK_PLAY_ANIM, courier, "veh@low@front_ds@idle_duck", "sit", 8f, -8f, -1, 1, 0f, false, false, false);
		}
		foreach (Ped p in j.Peds)
		{
			if (!p.Exists() || p.IsDead || p == courier || j.Gunners.Contains(p)) continue;
			Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, p, 3, true);
			if (p.IsInVehicle()) Function.Call(Hash.TASK_LEAVE_VEHICLE, p, p.CurrentVehicle, 256);
			Function.Call(Hash.TASK_COMBAT_HATED_TARGETS_AROUND_PED, p, 120f, 0);
		}
		foreach (Ped g in j.Gunners) if (g.Exists() && !g.IsDead) Function.Call(Hash.TASK_COMBAT_HATED_TARGETS_AROUND_PED, g, 150f, 0);
		GssiNotify.Job("Курьер", "нападение! охрана отбивается — " + j.Label);
	}

	private void EndFight(Job j)
	{
		j.Fighting = false;
		Ped courier = Driver(j.Cargo);
		if (courier != null && courier.Exists()) Function.Call(Hash.CLEAR_PED_TASKS, courier);
		foreach (Vehicle v in new[] { j.Lead, j.Rear, j.Cargo })
		{
			if (v == null || !v.Exists() || v.IsDead) continue;
			var crew = j.Peds.Where(p => p.Exists() && !p.IsDead && !j.Gunners.Contains(p) && !p.IsInVehicle() && p.Position.DistanceTo(v.Position) < 60f).ToList();
			int seat = -1;
			foreach (Ped p in crew)
			{
				while (seat < 2 && !v.IsSeatFree((VehicleSeat)seat)) seat++;
				if (seat >= 2) break;
				if (p.Position.DistanceTo(v.Position) > 40f) Function.Call(Hash.SET_PED_INTO_VEHICLE, p, v, seat);
				else Function.Call(Hash.TASK_ENTER_VEHICLE, p, v, 15000, seat, 2f, 1, 0);
				seat++;
			}
		}
		CleanRobbers(j);
		j.NextOrder = Game.GameTime + 12000;
		j.LastMoveAt = Game.GameTime;
		GssiNotify.Job("Курьер", "охрана отбилась, едем дальше");
	}

	private void SpawnRobbers(Job j)
	{
		Vector3 cp = j.Cargo.Position;
		Vector3 fwd = j.Cargo.ForwardVector;
		foreach (float dist in new[] { 90f, -80f })
		{
			Vector3 p = cp + fwd * dist;
			OutputArgument op = new OutputArgument(), oh = new OutputArgument();
			if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, p.X, p.Y, p.Z, op, oh, 1, 3f, 0f)) continue;
			Vehicle v = Car("baller", op.GetResult<Vector3>() + new Vector3(0f, 0f, 0.5f), oh.GetResult<float>());
			if (v == null) continue;
			j.RobberCars.Add(v);
			string model = RobberModels[rnd.Next(RobberModels.Length)];
			for (int seat = -1; seat < 3; seat++)
			{
				Model m = new Model(model);
				if (!m.Request(3000)) continue;
				Ped r = Function.Call<Ped>(Hash.CREATE_PED_INSIDE_VEHICLE, v, 26, m.Hash, seat, false, false);
				m.MarkAsNoLongerNeeded();
				if (r == null || !r.Exists()) continue;
				r.IsPersistent = true;
				r.Weapons.Give(rnd.Next(2) == 0 ? WeaponHash.MicroSMG : WeaponHash.AssaultRifle, 400, true, true);
				Function.Call(Hash.SET_PED_RELATIONSHIP_GROUP_HASH, r, Game.GenerateHash("HATES_PLAYER"));
				Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, r, 46, true);
				Function.Call(Hash.TASK_COMBAT_PED, r, Driver(j.Cargo) ?? Game.Player.Character, 0, 16);
				r.AddBlip().Color = BlipColor.Red;
				j.Robbers.Add(r);
			}
		}
		GssiLog.Write("npc delivery: ambush " + j.Robbers.Count);
	}

	private static void CleanRobbers(Job j)
	{
		foreach (Ped r in j.Robbers)
		{
			if (!r.Exists()) continue;
			if (r.AttachedBlip != null && r.AttachedBlip.Exists()) r.AttachedBlip.Delete();
			r.MarkAsNoLongerNeeded();
		}
		j.Robbers.Clear();
		foreach (Vehicle v in j.RobberCars) if (v.Exists()) v.MarkAsNoLongerNeeded();
		j.RobberCars.Clear();
	}

	private void Push(Job j)
	{
		Vector3 cp = j.Cargo.Position;
		Vector2 dir = j.To - new Vector2(cp.X, cp.Y);
		dir.Normalize();
		Vector3 ahead = cp + new Vector3(dir.X, dir.Y, 0f) * 60f;
		OutputArgument op = new OutputArgument(), oh = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, ahead.X, ahead.Y, ahead.Z, op, oh, 1, 3f, 0f)) return;
		Vector3 at = op.GetResult<Vector3>() + new Vector3(0f, 0f, 0.5f);
		float h = oh.GetResult<float>();
		Vector3 fwd = Fwd(h);
		if (Vector3.Dot(fwd, new Vector3(dir.X, dir.Y, 0f)) < 0f) { h += 180f; fwd = -fwd; }
		Place(j.Lead, at + fwd * 16f, h);
		Place(j.Cargo, at, h);
		Place(j.Rear, at - fwd * 16f, h);
		Orders(j);
	}

	private static void Place(Vehicle v, Vector3 at, float h)
	{
		if (v == null || !v.Exists()) return;
		v.Position = at;
		v.Heading = h;
		Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v, 5f);
	}

	private void Despawn(Job j)
	{

		j.HasWp = false;
		if (j.Cargo != null && j.Cargo.Exists()) j.Z = j.Cargo.Position.Z;
		foreach (Ped p in j.Peds) if (p != null && p.Exists()) p.Delete();
		j.Peds.Clear();
		j.Gunners.Clear();
		foreach (Vehicle v in new[] { j.Cargo, j.Lead, j.Rear }) if (v != null && v.Exists()) v.Delete();
		j.Cargo = j.Lead = j.Rear = null;
		j.Fighting = false;
		CleanRobbers(j);
		MakeBlip(j);
	}

	private void Release(Job j)
	{
		if (j.Blip != null && j.Blip.Exists()) j.Blip.Delete();
		foreach (Ped p in j.Peds) if (p != null && p.Exists()) p.MarkAsNoLongerNeeded();
		foreach (Vehicle v in new[] { j.Cargo, j.Lead, j.Rear }) if (v != null && v.Exists()) v.MarkAsNoLongerNeeded();
		CleanRobbers(j);
		jobs.Remove(j);
	}

	private void Arrive(Job j, PlayerState s, Action save)
	{

		Release(j);
		SaveList(s);
		PayCrew(j, true);
		if (!string.IsNullOrEmpty(j.Effect))
		{
			string res;
			try { res = ApplyEffect(s, j.Effect, save); } catch (Exception ex) { res = "ошибка"; GssiLog.Write("npc fetch effect: " + ex.Message); }
			GssiNotify.Job("Рабочие", "привезли " + j.Label + " — " + res);
			GssiLog.Write("npc fetch done: " + j.Label);
			try { save(); } catch { }
			return;
		}
		s.Bank = Game.Player.Money;
		GssiLedger.Income(j.Owner, j.Pay, "Доставка курьером: " + j.Label);
		GssiNotify.Job("Курьер", "продал — " + j.Label + ", +$" + j.Pay.ToString("N0"));
		GssiLog.Write("npc delivery done: " + j.Label + " $" + j.Pay);
		try { SaleDone?.Invoke(j.Label, j.Pay, true); } catch (Exception ex) { GssiLog.Write("sale hook: " + ex.Message); }
		try { save(); } catch { }
	}

	private static string ApplyEffect(PlayerState s, string effect, Action save)
	{
		string[] p = effect.Split(':');
		if (p.Length < 3 || !s.Businesses.TryGetValue(p[1], out BusinessState b) || !b.Owned || !int.TryParse(p[2], out int n)) return "бизнес не найден";
		switch (p[0])
		{
			case "sup":
				b.Supplies = Math.Min(100, Math.Max(0, b.Supplies) + n);
				return "сырьё " + b.Supplies + "/100";
			case "cargo":
				int added = CargoCore.CommitStockChange(b, n, save);
				return "+" + added + " ящ. на склад";
			case "hangar":
				int h = HangarCore.AddCrates(s, b, new Random().Next(8), n);
				return "+" + h + " ящ. в ангар";
			case "club":
			{

				int cg = p.Length > 3 && int.TryParse(p[3], out int cgi) ? cgi : -1;
				int ca = NightclubCore.AddGoods(s, b, cg, n);
				try { save(); } catch { }
				return cg >= 0 && cg < 7 ? "+" + ca + " ед. (" + NightclubCatalog.GoodsRu[cg] + ") на склад клуба, " + NightclubCore.Stock(s, b)[cg] + "/" + NightclubCore.Capacity(b, cg) : "товар не найден";
			}
			case "lift":
				return SalvageChop.Delivered(s, b, save);
			case "vcar":
			{
				var list = new List<string>();
				if (s.Data.TryGetValue("vcargo.cars", out string cars) && cars.Length > 0) list.AddRange(cars.Split(','));
				if (list.Count >= VehicleCargoCore.Capacity) return "склад полон";
				var stored = new HashSet<int>();
				foreach (string e in list) { VehicleCargoCore.Decode(e, out int m, out _); stored.Add(m); }
				var r = new Random();
				int model = (n >= 0 && n < VehicleCargoCore.Models.Length) ? n : VehicleCargoCore.PickModel(stored, r);
				list.Add(VehicleCargoCore.Encode(model, r.Next(3)));
				s.Data["vcargo.cars"] = string.Join(",", list.ToArray());
				int steals = SpecialVehicleCatalog.Steals(s) + 1;
				s.Data["vcargo.stat.steals"] = steals.ToString();
				try { save(); } catch { }
				GssiLog.Write("vcargo: staff stored " + VehicleCargoCore.Models[model]);
				return VehicleCargoCore.Models[model] + " на складе (всего " + list.Count + ")";
			}
		}
		return "";
	}

	private void PayCrew(Job j, bool ok)
	{
		double realMin = j.ActiveMs / 60000.0;
		int hours = Math.Max(1, (int)Math.Ceiling(realMin / 2.0));
		long wage = (long)WagePerHour * hours;
		long bonus = ok ? rnd.Next(BonusMin, BonusMax + 1) : 0;
		long all = wage + bonus;
		GssiLedger.Expense(j.Owner, all, "Рабочим: зарплата " + hours + " ч" + (bonus > 0 ? " + премия" : "") + " (" + j.Label + ")");
		GssiNotify.Auto("Рабочим: зарплата $" + wage + " (" + hours + " ч)" + (bonus > 0 ? ", премия $" + bonus : "") + " — " + j.Label);
		GssiLog.Write("crew pay: " + j.Label + " wage " + wage + " bonus " + bonus);
		try { CrewPaid?.Invoke(j.Label, j.Effect ?? "", all, ok); } catch (Exception ex) { GssiLog.Write("crew pay hook: " + ex.Message); }
	}

	private Action lastSave;
	private void Lost(Job j, PlayerState s, string why)
	{
		Release(j);
		SaveList(s);
		PayCrew(j, false);
		if (string.IsNullOrEmpty(j.Effect)) { try { SaleDone?.Invoke(j.Label, 0, false); } catch (Exception ex) { GssiLog.Write("sale hook: " + ex.Message); } }
		GssiNotify.Job(string.IsNullOrEmpty(j.Effect) ? "Курьер" : "Рабочие", "сорвано — " + why + " (" + j.Label + ")");
		GssiLog.Write("npc delivery lost: " + j.Label + " — " + why);
		try { lastSave?.Invoke(); } catch { }
	}

	private void SaveList(PlayerState s)
	{
		if (jobs.Count == 0) { s.Data.Remove(SaveKey); return; }
		s.Data[SaveKey] = string.Join(";", jobs.Select(j => string.Join("|", j.Owner, j.Label.Replace("|", "/").Replace(";", ","), j.Pay.ToString(CultureInfo.InvariantCulture),
			F(j.Pos.X), F(j.Pos.Y), F(j.To.X), F(j.To.Y), j.Truck, F(j.From.X), F(j.From.Y), (j.Ambush && !j.AmbushDone) ? "1" : "0", j.Effect ?? "", ((long)j.ActiveMs).ToString(CultureInfo.InvariantCulture))));
	}

	private void LoadList(PlayerState s)
	{
		if (!s.Data.TryGetValue(SaveKey, out string v) || string.IsNullOrEmpty(v)) return;
		foreach (string e in v.Split(';'))
		{
			string[] p = e.Split('|');
			if (p.Length < 8) continue;
			var j = new Job
			{
				Owner = p[0], Label = p[1], Pay = long.Parse(p[2], CultureInfo.InvariantCulture),
				Pos = new Vector2(P(p[3]), P(p[4])), To = new Vector2(P(p[5]), P(p[6])), Truck = p[7]
			};
			j.From = p.Length >= 10 ? new Vector2(P(p[8]), P(p[9])) : j.Pos;
			j.Ambush = p.Length >= 11 && p[10] == "1";
			j.Effect = p.Length >= 12 ? p[11] : null;
			j.Sea = IslandBiz.OnIsland(j.From) || IslandBiz.OnIsland(j.To);
			if (p.Length >= 13 && long.TryParse(p[12], NumberStyles.Integer, CultureInfo.InvariantCulture, out long st) && st < 100000000L) j.ActiveMs = st;
			jobs.Add(j);
			MakeBlip(j);
		}
		GssiLog.Write("npc delivery: resumed " + jobs.Count);
	}

	private static string F(float x) => x.ToString("0.0", CultureInfo.InvariantCulture);
	private static float P(string x) => float.Parse(x, CultureInfo.InvariantCulture);

	internal void Cleanup()
	{
		foreach (Job j in jobs)
		{
			if (j.Blip != null && j.Blip.Exists()) j.Blip.Delete();
			foreach (Ped p in j.Peds) if (p != null && p.Exists()) p.Delete();
			foreach (Vehicle v in new[] { j.Cargo, j.Lead, j.Rear }) if (v != null && v.Exists()) v.Delete();
			foreach (Ped r in j.Robbers) if (r.Exists()) r.Delete();
			foreach (Vehicle v in j.RobberCars) if (v.Exists()) v.Delete();
		}
	}
}
