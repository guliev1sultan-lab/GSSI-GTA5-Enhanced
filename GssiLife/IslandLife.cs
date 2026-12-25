using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal static class IslandLife
{
	private const int MaxPeds = 35, MaxMoving = 6, MaxParked = 4, MaxBoats = 3;
	private const float SpawnR = 220f, SpawnMin = 30f, DespawnR = 400f;

	private enum K { Beach, Bar, Dock, Air, Fish, Local }

	private sealed class Anchor
	{
		public float X, Y, R;
		public K Kind;
		public int Slots;
	}

	private sealed class Slot
	{
		public Anchor A;
		public Ped P;
		public int NextAt;
		public bool Fled;
		public int FledAt;
	}

	private sealed class Car
	{
		public Vehicle V;
		public Ped D;
		public bool Parked, Boat;
		public int StuckN, TaskAt, CheckAt, Fails;
		public Vector3 Dest;
		public int Leg;
		public Anchor A;
	}

	private static readonly Anchor[] Anchors =
	{

		new Anchor { X = 4893f, Y = -4962f, R = 22f, Kind = K.Beach, Slots = 3 },
		new Anchor { X = 4948f, Y = -4955f, R = 22f, Kind = K.Beach, Slots = 3 },
		new Anchor { X = 4862f, Y = -4925f, R = 20f, Kind = K.Beach, Slots = 2 },
		new Anchor { X = 4990f, Y = -4930f, R = 20f, Kind = K.Beach, Slots = 2 },
		new Anchor { X = 5150f, Y = -4660f, R = 25f, Kind = K.Beach, Slots = 2 },
		new Anchor { X = 4915f, Y = -4930f, R = 12f, Kind = K.Bar, Slots = 5 },
		new Anchor { X = 4890f, Y = -4945f, R = 10f, Kind = K.Bar, Slots = 3 },

		new Anchor { X = 5064f, Y = -4589f, R = 12f, Kind = K.Dock, Slots = 3 },
		new Anchor { X = 5092f, Y = -4680f, R = 12f, Kind = K.Dock, Slots = 3 },
		new Anchor { X = 5134f, Y = -4613f, R = 10f, Kind = K.Dock, Slots = 2 },
		new Anchor { X = 5196f, Y = -5134f, R = 12f, Kind = K.Dock, Slots = 3 },
		new Anchor { X = 5000f, Y = -5163f, R = 12f, Kind = K.Dock, Slots = 3 },
		new Anchor { X = 4961f, Y = -5107f, R = 10f, Kind = K.Dock, Slots = 2 },
		new Anchor { X = 4926f, Y = -5244f, R = 10f, Kind = K.Dock, Slots = 2 },
		new Anchor { X = 5329f, Y = -5271f, R = 10f, Kind = K.Dock, Slots = 2 },

		new Anchor { X = 4447f, Y = -4442f, R = 14f, Kind = K.Air, Slots = 2 },
		new Anchor { X = 4506f, Y = -4555f, R = 14f, Kind = K.Air, Slots = 3 },
		new Anchor { X = 4436f, Y = -4446f, R = 10f, Kind = K.Air, Slots = 2 },

		new Anchor { X = 4926f, Y = -5262f, R = 6f, Kind = K.Fish, Slots = 2 },
		new Anchor { X = 5100f, Y = -4600f, R = 8f, Kind = K.Fish, Slots = 1 },
		new Anchor { X = 5010f, Y = -5190f, R = 8f, Kind = K.Fish, Slots = 1 },

		new Anchor { X = 5050f, Y = -5300f, R = 40f, Kind = K.Local, Slots = 2 },
		new Anchor { X = 5150f, Y = -5000f, R = 40f, Kind = K.Local, Slots = 2 },
		new Anchor { X = 4800f, Y = -4800f, R = 40f, Kind = K.Local, Slots = 2 },
		new Anchor { X = 5200f, Y = -5400f, R = 40f, Kind = K.Local, Slots = 2 },
		new Anchor { X = 4700f, Y = -5000f, R = 40f, Kind = K.Local, Slots = 2 },
	};

	private static readonly Anchor[] ParkSpots =
	{
		new Anchor { X = 4500f, Y = -4535f, R = 40f }, new Anchor { X = 4455f, Y = -4470f, R = 40f },
		new Anchor { X = 5190f, Y = -5120f, R = 40f }, new Anchor { X = 4985f, Y = -5150f, R = 40f },
		new Anchor { X = 4905f, Y = -4935f, R = 40f }, new Anchor { X = 5085f, Y = -4625f, R = 40f },
	};

	private static readonly Vector2[] WaterAnchors =
	{
		new Vector2(5220f, -5200f), new Vector2(4930f, -5330f), new Vector2(5130f, -4540f), new Vector2(4560f, -4440f), new Vector2(5020f, -5260f),
	};

	private static readonly string[] BeachScen = { "WORLD_HUMAN_SUNBATHE", "WORLD_HUMAN_SUNBATHE_BACK", "WORLD_HUMAN_PARTYING", "WORLD_HUMAN_SMOKING", "WORLD_HUMAN_DRINKING", "WORLD_HUMAN_TOURIST_MOBILE", "WORLD_HUMAN_STAND_MOBILE" };
	private static readonly string[] BarScen = { "WORLD_HUMAN_DRINKING", "WORLD_HUMAN_PARTYING", "WORLD_HUMAN_SMOKING", "WORLD_HUMAN_PARTYING", "WORLD_HUMAN_STAND_MOBILE", "WORLD_HUMAN_HANG_OUT_STREET" };
	private static readonly string[] WorkScen = { "WORLD_HUMAN_CLIPBOARD", "WORLD_HUMAN_HAMMERING", "WORLD_HUMAN_WELDING", "WORLD_HUMAN_JANITOR", "WORLD_HUMAN_CONST_DRILL", "WORLD_HUMAN_AA_COFFEE", "WORLD_HUMAN_STAND_IMPATIENT" };
	private static readonly string[] AirScen = { "WORLD_HUMAN_CLIPBOARD", "WORLD_HUMAN_JANITOR", "WORLD_HUMAN_AA_COFFEE", "WORLD_HUMAN_STAND_IMPATIENT", "WORLD_HUMAN_HAMMERING" };

	private static readonly string[] BeachModels = { "a_f_y_beach_01", "a_m_y_beach_01", "a_m_y_beach_02", "a_m_y_beach_03", "a_f_y_beach_02", "a_m_m_beach_01", "a_f_m_beach_01", "a_m_y_beachvesp_01", "a_f_y_beachvesp_01", "a_m_y_musclbeac_01", "a_f_y_tourist_01", "a_m_y_surfer_01" };
	private static readonly string[] BarModels = { "a_m_y_beach_01", "a_f_y_beach_01", "a_m_y_beachvesp_01", "a_f_y_beachvesp_01", "a_m_y_hipster_01", "a_f_y_hipster_01", "a_m_y_vinewood_01", "a_f_y_vinewood_01", "a_f_y_clubcust_01", "a_m_y_clubcust_01", "a_m_y_clubcust_02" };
	private static readonly string[] WorkModels = { "s_m_y_dockwork_01", "s_m_m_dockwork_01", "s_m_y_construct_01", "s_m_y_construct_02", "s_m_y_airworker", "s_m_y_winclean_01", "s_m_m_gardener_01", "s_m_y_garbage" };
	private static readonly string[] FishModels = { "a_m_m_hillbilly_01", "a_m_m_farmer_01", "a_m_m_salton_01", "a_m_o_beach_01", "a_m_m_beach_02", "a_m_y_beach_03" };
	private static readonly string[] LocalModels = { "a_m_m_mexlabor_01", "a_m_y_mexthug_01", "a_f_m_trampbeac_01", "a_m_m_trampbeac_01", "a_f_y_beach_01", "a_m_y_beach_01", "a_m_m_tourist_01", "a_f_y_tourist_02", "a_m_m_hillbilly_02", "a_f_m_beach_01" };
	private static readonly string[] CarModels = { "winky", "verus", "manchez2", "vetir", "squaddie" };
	private static readonly string[] CarSpare = { "mesa", "bison", "sandking", "rebel", "kamacho", "bifta", "dune", "sadler", "bobcatxl", "bodhi2" };
	private static readonly string[] BoatModels = { "dinghy", "dinghy2", "jetmax", "squalo", "suntrap", "seashark", "tropic", "marquis", "toro" };

	private static readonly Random rnd = new Random();
	private static readonly List<Slot> slots = new List<Slot>();
	private static readonly List<Car> cars = new List<Car>();
	private static readonly Dictionary<string, List<Model>> modelCache = new Dictionary<string, List<Model>>();
	private static bool built, active, failed;
	private static int tickAt, logAt, carAt, boatAt, parkAt, alarmFleeAt;
	private static int fModel, fGround, fWater, fRoad, fNear, fHint;
	private static int made, removed;
	private static Vehicle sampleLast;

	internal static void Tick()
	{
		if (failed) return;
		try
		{
			if (!IslandLink.IsOn)
			{
				if (active) { Release("игрок далеко от острова"); }
				return;
			}
			int now = Game.GameTime;
			if (now < tickAt) return;
			tickAt = now + 600;
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || me.IsDead) return;
			if (!built) Build();
			active = true;
			bool inInterior = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me) != 0;
			Vector3 pp = me.Position;

			Sweep(pp);
			if (IslandFreeRoam.AlarmOn) Flee(me, now);
			if (!inInterior)
			{
				SpawnPeds(pp);
				if (now >= carAt) { carAt = now + 2500; SpawnMoving(pp); }
				if (now >= parkAt) { parkAt = now + 4000; SpawnParked(pp); }
				if (now >= boatAt) { boatAt = now + 5000; SpawnBoat(pp); }
			}
			DriveCars(now);
			if (now >= logAt) { logAt = now + 60000; Report(); }
		}
		catch (Exception ex) { failed = true; GssiLog.Write("island life: ошибка " + ex.Message + " — выключено до перезапуска"); try { Release("ошибка"); } catch { } }
	}

	internal static void Cleanup()
	{
		try { Release("выгрузка"); } catch { }
	}

	private static void Release(string why)
	{
		int n = 0;
		foreach (Slot s in slots) { if (s.P != null && s.P.Exists()) { s.P.Delete(); n++; } s.P = null; s.NextAt = 0; s.Fled = false; }
		foreach (Car c in cars)
		{
			if (c.D != null && c.D.Exists()) c.D.Delete();
			if (c.V != null && c.V.Exists()) c.V.Delete();
			n++;
		}
		cars.Clear();
		if (active || n > 0) GssiLog.Write("island life: убрано " + n + " (" + why + ")");
		active = false;
	}

	private static void Build()
	{
		built = true;
		foreach (Anchor a in Anchors) for (int i = 0; i < a.Slots; i++) slots.Add(new Slot { A = a });
		GssiLog.Write("island life: точек " + Anchors.Length + ", мест для людей " + slots.Count);
	}

	private static void Sweep(Vector3 pp)
	{
		foreach (Slot s in slots)
		{
			if (s.P == null) continue;
			if (!s.P.Exists()) { s.P = null; s.NextAt = Game.GameTime + 60000; removed++; continue; }
			float d = s.P.Position.DistanceTo(pp);
			if (s.P.IsDead || d > DespawnR) { Drop(s, s.P.IsDead ? 90000 : 20000); }
		}
		for (int i = cars.Count - 1; i >= 0; i--)
		{
			Car c = cars[i];
			bool gone = c.V == null || !c.V.Exists() || c.V.IsDead || (c.D != null && c.D.Exists() && c.D.IsDead && !c.Parked);
			if (gone || c.V.Position.DistanceTo(pp) > DespawnR)
			{
				if (gone && c.V != null && c.V.Exists()) { c.V.IsPersistent = false; c.V.MarkAsNoLongerNeeded(); if (c.D != null && c.D.Exists()) { c.D.IsPersistent = false; c.D.MarkAsNoLongerNeeded(); } }
				else { if (c.D != null && c.D.Exists()) c.D.Delete(); if (c.V != null && c.V.Exists()) c.V.Delete(); }
				cars.RemoveAt(i); removed++;
			}
		}
	}

	private static void Drop(Slot s, int cool)
	{
		if (s.P != null && s.P.Exists())
		{
			if (s.P.IsDead) { s.P.IsPersistent = false; s.P.MarkAsNoLongerNeeded(); }
			else s.P.Delete();
		}
		s.P = null; s.Fled = false; s.NextAt = Game.GameTime + cool; removed++;
	}

	private static void Flee(Ped me, int now)
	{
		if (now < alarmFleeAt) return;
		alarmFleeAt = now + 1500;
		foreach (Slot s in slots)
		{
			if (s.P == null || !s.P.Exists() || s.P.IsDead || s.Fled) continue;
			Function.Call(Hash.CLEAR_PED_TASKS, s.P.Handle);
			Function.Call(Hash.TASK_SMART_FLEE_PED, s.P.Handle, me.Handle, 200f, 45000, false, false);
			s.Fled = true; s.FledAt = now;
		}
		foreach (Car c in cars)
			if (!c.Parked && !c.Boat && c.D != null && c.D.Exists() && !c.D.IsDead && c.TaskAt < now)
			{
				Function.Call(Hash.TASK_SMART_FLEE_PED, c.D.Handle, me.Handle, 200f, 45000, false, false);
				c.TaskAt = now + 45000;
			}
	}

	private static List<Model> Models(string[] names, string key)
	{
		if (modelCache.TryGetValue(key, out List<Model> l)) return l;
		l = new List<Model>();
		foreach (string n in names)
		{
			Model m = new Model(n);
			if (m.IsValid && m.IsInCdImage) l.Add(m);
		}
		modelCache[key] = l;
		GssiLog.Write("island life: модели " + key + " — доступно " + l.Count + "/" + names.Length);
		return l;
	}

	private static bool Ready(Model m)
	{
		if (m.IsLoaded) return true;
		m.Request();
		return false;
	}

	private static float Ground(float x, float y, float from)
	{
		OutputArgument gz = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x, y, from, gz, false, false)) return float.NaN;
		return gz.GetResult<float>();
	}

	private static bool IsWater(float x, float y, out float wz)
	{
		OutputArgument w = new OutputArgument();
		if (Function.Call<bool>(Hash.GET_WATER_HEIGHT, x, y, 30f, w)) { wz = w.GetResult<float>(); return true; }
		wz = float.NaN;
		return false;
	}

	private static bool Reserved(float x, float y)
	{
		float dx = x - IslandMansion.Centre.X, dy = y - IslandMansion.Centre.Y;
		if (dx * dx + dy * dy < 130f * 130f) return true;
		Vector3[] doors = { IslandBiz.BunkerDoor, IslandBiz.ClubDoor, IslandBiz.WeedDoor, IslandBiz.MethDoor, IslandBiz.CocaineDoor, IslandBiz.CashDoor, IslandBiz.DocsDoor, IslandBiz.BunkerCar, IslandBiz.WeedVan, IslandBiz.MethVan, IslandBiz.CocaineVan, IslandBiz.CashVan, IslandBiz.DocsVan };
		foreach (Vector3 d in doors)
		{
			float ex = x - d.X, ey = y - d.Y;
			if (ex * ex + ey * ey < 12f * 12f) return true;
		}
		return false;
	}

	private static int PedCount()
	{
		int n = 0;
		foreach (Slot s in slots) if (s.P != null) n++;
		return n;
	}

	private static void SpawnPeds(Vector3 pp)
	{
		if (PedCount() >= MaxPeds) return;
		int made1 = 0, now = Game.GameTime;

		int start = rnd.Next(slots.Count);
		for (int k = 0; k < slots.Count && made1 < 2 && PedCount() < MaxPeds; k++)
		{
			Slot s = slots[(start + k) % slots.Count];
			if (s.P != null || now < s.NextAt) continue;
			float dist = Dist2(pp.X, pp.Y, s.A.X, s.A.Y);
			if (dist > SpawnR + s.A.R || dist < SpawnMin - s.A.R) { continue; }
			if (IslandFreeRoam.AlarmOn) continue;
			if (TrySpawnPed(s, pp)) made1++;
			else s.NextAt = now + 8000;
		}
	}

	private static float Dist2(float ax, float ay, float bx, float by)
	{
		float dx = ax - bx, dy = ay - by;
		return (float)Math.Sqrt(dx * dx + dy * dy);
	}

	private static bool TrySpawnPed(Slot s, Vector3 pp)
	{
		Anchor a = s.A;
		string[] names, scen;
		string key;
		switch (a.Kind)
		{
			case K.Beach: names = BeachModels; scen = BeachScen; key = "пляж"; break;
			case K.Bar: names = BarModels; scen = BarScen; key = "бар"; break;
			case K.Dock: names = WorkModels; scen = WorkScen; key = "рабочие"; break;
			case K.Air: names = WorkModels; scen = AirScen; key = "рабочие"; break;
			case K.Fish: names = FishModels; scen = new[] { "WORLD_HUMAN_STAND_FISHING" }; key = "рыбаки"; break;
			default: names = LocalModels; scen = null; key = "местные"; break;
		}
		List<Model> list = Models(names, key);
		if (list.Count == 0) { fModel++; return false; }
		Model model = list[rnd.Next(list.Count)];
		if (!Ready(model)) return false;

		for (int tr = 0; tr < 6; tr++)
		{
			double ang = rnd.NextDouble() * Math.PI * 2.0;
			float r = (float)Math.Sqrt(rnd.NextDouble()) * a.R;
			float x = a.X + (float)Math.Cos(ang) * r, y = a.Y + (float)Math.Sin(ang) * r;
			if (Reserved(x, y)) { fNear++; continue; }
			if (Dist2(pp.X, pp.Y, x, y) < SpawnMin) continue;
			float from = a.Kind == K.Local ? 150f : (a.Kind == K.Beach || a.Kind == K.Bar || a.Kind == K.Fish ? 12f : 14f);
			float gz = Ground(x, y, from);
			if (float.IsNaN(gz)) { fGround++; continue; }
			float lo = a.Kind == K.Local ? 0.8f : 0.5f, hi = a.Kind == K.Local ? 140f : 13f;
			if (gz < lo || gz > hi) { fGround++; continue; }
			if (IsWater(x, y, out float wz) && wz > gz - 0.3f) { fWater++; continue; }

			if (a.Kind != K.Dock && a.Kind != K.Air && Function.Call<bool>(Hash.IS_POINT_ON_ROAD, x, y, gz, 0)) { fRoad++; continue; }
			Ped p = World.CreatePed(model, new Vector3(x, y, gz), (float)(rnd.NextDouble() * 360.0));
			if (p == null || !p.Exists()) return false;
			p.IsPersistent = true;
			p.BlockPermanentEvents = false;
			Function.Call(Hash.SET_PED_KEEP_TASK, p.Handle, true);
			if (scen == null)
			{
				Function.Call(Hash.TASK_WANDER_STANDARD, p.Handle, 10f, 10);
			}
			else
			{
				string sc = scen[rnd.Next(scen.Length)];
				bool lie = sc.StartsWith("WORLD_HUMAN_SUNBATHE");
				Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, p.Handle, sc, 0, !lie);
			}
			model.MarkAsNoLongerNeeded();
			s.P = p; s.Fled = false; made++;
			return true;
		}
		return false;
	}

	private static int Count(bool parked, bool boat)
	{
		int n = 0;
		foreach (Car c in cars) if (c.Parked == parked && c.Boat == boat) n++;
		return n;
	}

	private static Model PickCar(out string src)
	{
		List<Model> a = Models(CarModels, "машины острова");
		List<Model> b = Models(CarSpare, "машины запас");
		src = "";

		if (a.Count > 0 && (b.Count == 0 || rnd.Next(4) != 0)) return a[rnd.Next(a.Count)];
		if (b.Count > 0) return b[rnd.Next(b.Count)];
		return default;
	}

	private static bool NodeNear(Vector3 at, float minR, float maxR, out Vector3 pos, out float heading)
	{
		pos = Vector3.Zero; heading = 0f;
		for (int i = 0; i < 12; i++)
		{
			double ang = rnd.NextDouble() * Math.PI * 2.0;
			float d = minR + (float)rnd.NextDouble() * (maxR - minR);
			Vector3 v = at + new Vector3((float)Math.Cos(ang) * d, (float)Math.Sin(ang) * d, 0f);
			OutputArgument op = new OutputArgument(), oh = new OutputArgument();
			if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, v.X, v.Y, 60f, op, oh, 1, 3f, 0f)) continue;
			Vector3 c = op.GetResult<Vector3>();
			if (Dist2(c.X, c.Y, 4950f, -5150f) > 1500f) continue;
			if (Reserved(c.X, c.Y)) { fNear++; continue; }
			if (c.Z < 0.8f) { fRoad++; continue; }
			if (IsWater(c.X, c.Y, out float wz) && wz > c.Z - 0.3f) { fWater++; continue; }
			if (Dist2(c.X, c.Y, at.X, at.Y) < minR * 0.6f) continue;
			if (World.GetNearbyVehicles(c, 8f).Length > 0) continue;
			pos = c; heading = oh.GetResult<float>();
			return true;
		}
		return false;
	}

	private static Ped MakeDriver(Vehicle v)
	{
		List<Model> list = Models(rnd.Next(2) == 0 ? LocalModels : WorkModels, "водители");
		if (list.Count == 0) { fModel++; return null; }
		Model m = list[rnd.Next(list.Count)];
		if (!m.IsLoaded) { m.Request(); return null; }
		Ped d = World.CreatePed(m, v.Position + new Vector3(0f, 0f, 1f), v.Heading);
		m.MarkAsNoLongerNeeded();
		if (d == null || !d.Exists()) return null;
		d.IsPersistent = true;
		d.SetIntoVehicle(v, VehicleSeat.Driver);
		d.BlockPermanentEvents = false;
		return d;
	}

	private static void SpawnMoving(Vector3 pp)
	{
		if (Count(false, false) >= MaxMoving) return;
		if (IslandFreeRoam.AlarmOn) return;
		Model m = PickCar(out _);
		if (m.Hash == 0) { fModel++; return; }
		if (!m.IsLoaded) { m.Request(); return; }
		if (!NodeNear(pp, 90f, 220f, out Vector3 pos, out float hd)) { fRoad++; return; }
		Vehicle v = World.CreateVehicle(m, pos + new Vector3(0f, 0f, 0.5f), hd);
		m.MarkAsNoLongerNeeded();
		if (v == null || !v.Exists()) return;
		v.IsPersistent = true;
		Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v.Handle, 5f);
		Ped d = MakeDriver(v);
		if (d == null) { v.Delete(); return; }
		Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, d.Handle, v.Handle, 11f, 786603);
		Function.Call(Hash.SET_PED_KEEP_TASK, d.Handle, true);
		cars.Add(new Car { V = v, D = d, CheckAt = Game.GameTime + 15000 });
		made++;
	}

	private static void SpawnParked(Vector3 pp)
	{
		if (Count(true, false) >= MaxParked) return;
		foreach (Anchor a in ParkSpots)
		{
			float d = Dist2(pp.X, pp.Y, a.X, a.Y);
			if (d > SpawnR || d < SpawnMin) continue;
			bool taken = false;
			foreach (Car c in cars) if (c.Parked && c.A == a) { taken = true; break; }
			if (taken) continue;
			Model m = PickCar(out _);
			if (m.Hash == 0) { fModel++; return; }
			if (!m.IsLoaded) { m.Request(); return; }
			OutputArgument op = new OutputArgument(), oh = new OutputArgument();
			if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, a.X, a.Y, 40f, op, oh, 1, 3f, 0f)) { fRoad++; return; }
			Vector3 n = op.GetResult<Vector3>();
			float h = oh.GetResult<float>();
			if (Dist2(n.X, n.Y, a.X, a.Y) > a.R || Reserved(n.X, n.Y) || n.Z < 0.8f) { fNear++; continue; }

			double rad = (h + 90f) * Math.PI / 180.0;
			Vector3 side = new Vector3((float)Math.Cos(rad), (float)Math.Sin(rad), 0f) * 4.2f;
			Vector3 at = n + (rnd.Next(2) == 0 ? side : -side);
			if (IsWater(at.X, at.Y, out float wz) && wz > at.Z - 0.3f) { fWater++; continue; }
			if (World.GetNearbyVehicles(at, 5f).Length > 0) continue;
			Vehicle v = World.CreateVehicle(m, at + new Vector3(0f, 0f, 0.5f), h);
			m.MarkAsNoLongerNeeded();
			if (v == null || !v.Exists()) return;
			v.IsPersistent = true;
			Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v.Handle, 5f);
			v.IsEngineRunning = false;
			Function.Call(Hash.SET_VEHICLE_DOORS_LOCKED, v.Handle, 2);
			cars.Add(new Car { V = v, Parked = true, A = a });
			made++;
			return;
		}
	}

	private static bool WaterPoint(Vector2 near, float minR, float maxR, out Vector3 pos)
	{
		pos = Vector3.Zero;
		for (int i = 0; i < 14; i++)
		{
			double ang = rnd.NextDouble() * Math.PI * 2.0;
			float d = minR + (float)rnd.NextDouble() * (maxR - minR);
			float x = near.X + (float)Math.Cos(ang) * d, y = near.Y + (float)Math.Sin(ang) * d;
			if (!IsWater(x, y, out float wz)) continue;
			float gz = Ground(x, y, wz + 2f);
			if (!float.IsNaN(gz) && gz > wz - 4f) continue;
			pos = new Vector3(x, y, wz);
			return true;
		}
		return false;
	}

	private static void SpawnBoat(Vector3 pp)
	{
		if (Count(false, true) >= MaxBoats || IslandFreeRoam.AlarmOn) return;
		Vector2 anc = default; bool ok = false;
		int st = rnd.Next(WaterAnchors.Length);
		for (int i = 0; i < WaterAnchors.Length; i++)
		{
			Vector2 w = WaterAnchors[(st + i) % WaterAnchors.Length];
			float wd = Dist2(pp.X, pp.Y, w.X, w.Y);
			if (wd < SpawnR + 150f && wd > 60f) { anc = w; ok = true; break; }
		}
		if (!ok) return;
		List<Model> list = Models(BoatModels, "лодки");
		if (list.Count == 0) { fModel++; return; }
		Model m = list[rnd.Next(list.Count)];
		if (!m.IsLoaded) { m.Request(); return; }
		if (!WaterPoint(anc, 30f, 220f, out Vector3 pos) || Dist2(pp.X, pp.Y, pos.X, pos.Y) < SpawnMin) { fWater++; return; }
		Vehicle v = World.CreateVehicle(m, pos + new Vector3(0f, 0f, 0.6f), (float)(rnd.NextDouble() * 360.0));
		m.MarkAsNoLongerNeeded();
		if (v == null || !v.Exists()) return;
		v.IsPersistent = true;
		Ped d = MakeDriver(v);
		if (d == null) { v.Delete(); return; }
		Car c = new Car { V = v, D = d, Boat = true, A = new Anchor { X = anc.X, Y = anc.Y } };
		cars.Add(c);
		GoBoat(c);
		made++;
	}

	private static void GoBoat(Car c)
	{
		if (WaterPoint(new Vector2(c.A.X, c.A.Y), 40f, 260f, out Vector3 to))
		{
			c.Dest = to;
			Function.Call(Hash.TASK_BOAT_MISSION, c.D.Handle, c.V.Handle, 0, 0, to.X, to.Y, to.Z, 4, 9f, 786469, -1f, 7);
			c.TaskAt = Game.GameTime + 90000;
		}
		else c.TaskAt = Game.GameTime + 10000;
	}

	private static void DriveCars(int now)
	{
		foreach (Car c in cars)
		{
			if (c.Parked || c.V == null || !c.V.Exists() || c.D == null || !c.D.Exists() || c.D.IsDead) continue;
			if (c.Boat)
			{
				if (now >= c.TaskAt || Dist2(c.V.Position.X, c.V.Position.Y, c.Dest.X, c.Dest.Y) < 35f) GoBoat(c);
				continue;
			}
			if (now < c.CheckAt) continue;
			c.CheckAt = now + 12000;
			if (c.TaskAt > now) continue;
			if (c.V.Speed > 1.0f || c.V.IsOnFire) { c.StuckN = 0; continue; }
			c.StuckN++;
			if (c.StuckN == 2 || c.StuckN == 4)
			{

				if (NodeNear(c.V.Position, 150f, 450f, out Vector3 to, out _))
				{
					c.Dest = to;
					Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD, c.D.Handle, c.V.Handle, to.X, to.Y, to.Z, 12f, 0, c.V.Model.Hash, 786603, 8f, 1f);
					c.Fails++;
					if (fHint < 3) { fHint++; GssiLog.Write("island life: машина стоит — wander не едет, отправил к точке дороги"); }
				}
			}
			else if (c.StuckN >= 6)
			{
				c.D.IsPersistent = false; c.V.IsPersistent = false;
				if (c.D.Exists()) c.D.Delete();
				if (c.V.Exists()) c.V.Delete();
				c.V = null;
			}
		}
	}

	private static void Report()
	{
		int[] by = new int[6];
		foreach (Slot s in slots) if (s.P != null) by[(int)s.A.Kind]++;
		GssiLog.Write("island life: людей " + PedCount() + "/" + MaxPeds + " (пляж " + by[0] + ", бар " + by[1] + ", доки " + by[2] + ", аэродром " + by[3] + ", рыбаки " + by[4] + ", местные " + by[5] + "); машин едет "
			+ Count(false, false) + "/" + MaxMoving + ", стоит " + Count(true, false) + "/" + MaxParked + "; лодок " + Count(false, true) + "/" + MaxBoats
			+ "; создано " + made + ", убрано " + removed + "; неудачи: модель " + fModel + ", земля " + fGround + ", вода " + fWater + ", дорога " + fRoad + ", занято чужим " + fNear + (IslandFreeRoam.AlarmOn ? "; ТРЕВОГА — разбегаются" : ""));
	}
}
