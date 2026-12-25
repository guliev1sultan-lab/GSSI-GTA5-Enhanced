using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public sealed class CarMeetScript : Script
{
	private const int MaxCars = 8, MaxPeds = 8;
	private const float NearDist = 140f, FarDist = 200f;

	private sealed class Lot
	{
		public readonly string Name; public readonly float[][] Spots; public readonly Vector3 Centre;
		public Blip Blip; public bool Active; public int Seed;
		public Lot(string name, float[][] spots)
		{
			Name = name; Spots = spots;
			float x = 0, y = 0, z = 0;
			foreach (float[] s in spots) { x += s[0]; y += s[1]; z += s[2]; }
			Centre = new Vector3(x / spots.Length, y / spots.Length, z / spots.Length);
		}
	}

	private static readonly Lot[] Lots =
	{
		new Lot("Davis", new[]
		{
			new[] { 396.811f, -1643.665f, 28.293f, 140.013f }, new[] { 401.241f, -1648.081f, 28.293f, 139.344f }, new[] { 411.125f, -1655.997f, 28.293f, 139.906f },
			new[] { 418.377f, -1646.284f, 28.294f, 229.683f }, new[] { 419.971f, -1641.743f, 28.290f, 266.189f }, new[] { 421.055f, -1635.949f, 28.293f, 269.421f },
			new[] { 419.623f, -1629.658f, 28.293f, 319.614f }, new[] { 410.851f, -1636.768f, 28.293f, 231.399f }, new[] { 373.395f, -1623.899f, 28.293f, 138.386f },
			new[] { 393.529f, -1608.745f, 28.293f, 230.870f }, new[] { 389.338f, -1613.097f, 28.293f, 228.068f }, new[] { 402.642f, -1615.902f, 28.293f, 228.370f },
			new[] { 398.339f, -1620.899f, 28.293f, 231.908f }, new[] { 394.659f, -1625.956f, 28.293f, 231.194f }, new[] { 385.636f, -1634.180f, 28.293f, 140.753f }
		}),
		new Lot("Strawberry", new[]
		{
			new[] { -219.198f, -1491.977f, 30.916f, 317.422f }, new[] { -222.382f, -1489.847f, 30.941f, 323.101f }, new[] { -224.450f, -1487.730f, 30.958f, 318.455f },
			new[] { -226.920f, -1485.809f, 30.978f, 316.895f }, new[] { -229.794f, -1483.485f, 31.006f, 318.195f }, new[] { -232.465f, -1480.106f, 31.034f, 342.843f },
			new[] { -236.432f, -1476.953f, 31.069f, 131.000f }, new[] { -240.015f, -1474.885f, 31.111f, 139.145f }, new[] { -216.654f, -1484.104f, 30.899f, 49.481f },
			new[] { -223.442f, -1478.288f, 31.017f, 49.815f }, new[] { -231.708f, -1471.463f, 31.168f, 50.697f }
		})
	};

	private static readonly object[][] Models =
	{
		new object[] { "sultan", "Karin Sultan", 12000 }, new object[] { "elegy2", "Annis Elegy RH8", 95000 }, new object[] { "jester", "Dinka Jester", 240000 },
		new object[] { "futo", "Karin Futo", 9000 }, new object[] { "kuruma", "Karin Kuruma", 95000 }, new object[] { "comet2", "Pfister Comet", 100000 },
		new object[] { "banshee", "Bravado Banshee", 105000 }, new object[] { "penumbra", "Maibatsu Penumbra", 24000 }, new object[] { "zion", "Ubermacht Zion", 60000 },
		new object[] { "feltzer2", "Benefactor Feltzer", 130000 }, new object[] { "carbonizzare", "Grotti Carbonzzare", 195000 }, new object[] { "ninef", "Obey 9F", 120000 },
		new object[] { "buffalo2", "Bravado Buffalo S", 35000 }, new object[] { "blista2", "Dinka Blista Compact", 15000 }, new object[] { "rapidgt", "Dewbauchee Rapid GT", 140000 },
		new object[] { "coquette", "Invetero Coquette", 138000 }, new object[] { "dominator", "Vapid Dominator", 35000 }, new object[] { "schafter3", "Benefactor Schafter V12", 116000 },
		new object[] { "sentinel", "Ubermacht Sentinel", 60000 }, new object[] { "ruston", "Hijak Ruston", 220000 }
	};

	private static readonly string[] OwnerModels = { "a_m_y_hipster_01", "a_m_y_vinewood_01", "a_m_y_stwhi_01", "a_f_y_hipster_01", "a_m_y_skater_01", "a_m_y_soucent_02", "a_f_y_soucent_01", "a_m_y_beachvesp_01", "a_f_y_vinewood_01" };
	private static readonly string[] Scen = { "WORLD_HUMAN_STAND_MOBILE", "WORLD_HUMAN_SMOKING", "WORLD_HUMAN_STAND_IMPATIENT", "WORLD_HUMAN_VEHICLE_MECHANIC" };
	private static readonly string[] Radio = { "RADIO_03_HIPHOP_NEW", "RADIO_07_DANCE_01", "RADIO_02_POP", "RADIO_09_HIPHOP_OLD" };

	private sealed class MeetCar
	{
		public Vehicle Veh; public Ped Owner; public Lot Lot; public int Spot; public string Model, Name; public long Price; public int Mods; public bool Hood;
	}

	private readonly Random rnd = new Random();
	private readonly List<MeetCar> cars = new List<MeetCar>();
	private readonly Dictionary<string, bool> have = new Dictionary<string, bool>();
	private readonly RpLoot.DigitKeys keys = new RpLoot.DigitKeys();
	private int offAt, slowAt, spawnAt, errAt, pedCountAt, pedCount, vehCount, music;
	private bool off, wasNight;
	private MeetCar menuCar;
	private int menuAt, coolUntil;

	private Model loadM; private bool loading; private int loadAt; private Lot loadLot; private int loadSpot; private int loadIdx;

	public CarMeetScript()
	{
		Interval = 0;
		Tick += OnTick;
		Aborted += (o, e) => { try { Wipe("Aborted"); DropBlips(); } catch { } };
	}

	private void Err(string where, Exception ex)
	{
		int now = Game.GameTime;
		if (errAt != 0 && now - errAt < 20000) return;
		errAt = now;
		GssiLog.Write("car meet: " + where + " " + ex.GetType().Name + ": " + ex.Message);
	}

	private static bool IsNight()
	{
		int h = Function.Call<int>(Hash.GET_CLOCK_HOURS);
		return h >= 22 || h < 4;
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			int now = Game.GameTime;
			if (now >= offAt)
			{
				offAt = now + 5000;
				bool o = false;
				try { o = GssiLog.Dir != null && File.Exists(Path.Combine(GssiLog.Dir, "carmeet-off.txt")); } catch { }
				if (o != off) { off = o; GssiLog.Write("car meet: " + (o ? "выключено файлом carmeet-off.txt" : "включено")); }
				if (off) { Wipe("выключатель"); DropBlips(); wasNight = false; }
			}
			if (off || Game.IsLoading) return;
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists()) return;
			if (menuCar != null) MenuTick(me, now);
			if (now >= slowAt) { slowAt = now + 500; Slow(me, now); }
			if (menuCar == null) Fast(me, now);
		}
		catch (Exception ex) { Err("tick", ex); }
	}

	private void Slow(Ped me, int now)
	{
		bool night = IsNight();
		if (night != wasNight)
		{
			wasNight = night;
			GssiLog.Write("car meet: " + (night ? "ночь — автослёт открыт" : "утро — автослёт убран"));
			if (!night) { Wipe("утро"); DropBlips(); }
			else MakeBlips();
		}
		if (!night) return;
		if (me.IsDead || Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS) || !Function.Call<bool>(Hash.IS_SCREEN_FADED_IN)) return;

		foreach (Lot lot in Lots)
		{
			float d = me.Position.DistanceTo2D(lot.Centre);
			if (lot.Active && d > FarDist) { RemoveLot(lot, "игрок далеко " + (int)d + " м"); }
		}

		for (int i = cars.Count - 1; i >= 0; i--)
		{
			MeetCar c = cars[i];
			if (c.Veh == null || !c.Veh.Exists()) { DropCar(c, false); cars.RemoveAt(i); }
		}
		if (now >= pedCountAt)
		{
			pedCountAt = now + 2500;
			try { pedCount = World.GetAllPeds().Length; vehCount = World.GetAllVehicles().Length; } catch { pedCount = 0; vehCount = 0; }
		}
		if (loading) { LoadStep(me, now); return; }
		if (now < spawnAt) return;
		if (RpLoot.Indoors(me)) return;
		if (pedCount > 140 || vehCount > 110) return;
		foreach (Lot lot in Lots)
		{
			if (me.Position.DistanceTo2D(lot.Centre) > NearDist) continue;
			if (!lot.Active) { lot.Active = true; lot.Seed = rnd.Next(6, 9); GssiLog.Write("car meet: парковка " + lot.Name + " открыта, целей " + lot.Seed); }
			if (CarsOf(lot) >= lot.Seed || cars.Count >= MaxCars) continue;
			StartSpawn(lot, now);
			break;
		}
	}

	private int CarsOf(Lot lot) { int n = 0; foreach (MeetCar c in cars) if (c.Lot == lot) n++; return n; }
	private int PedsAll() { int n = 0; foreach (MeetCar c in cars) if (c.Owner != null) n++; return n; }

	private bool Have(string m)
	{
		if (have.TryGetValue(m, out bool ok)) return ok;
		try { Model mm = new Model(m); ok = mm.IsInCdImage && mm.IsVehicle; } catch { ok = false; }
		have[m] = ok;
		return ok;
	}

	private void StartSpawn(Lot lot, int now)
	{

		int spot = -1;
		for (int t = 0; t < 12 && spot < 0; t++)
		{
			int s = rnd.Next(lot.Spots.Length);
			bool ok = true;
			foreach (MeetCar c in cars)
			{
				if (c.Lot != lot) continue;
				float[] a = lot.Spots[c.Spot], b = lot.Spots[s];
				if (c.Spot == s || Math.Abs(a[0] - b[0]) + Math.Abs(a[1] - b[1]) < 5.5f) { ok = false; break; }
			}
			if (ok) spot = s;
		}
		if (spot < 0) { spawnAt = now + 3000; return; }
		int idx = -1;
		for (int t = 0; t < 12; t++)
		{
			int i = rnd.Next(Models.Length);
			if (Have((string)Models[i][0])) { idx = i; break; }
		}
		if (idx < 0) { spawnAt = now + 30000; return; }
		loadM = new Model((string)Models[idx][0]);
		loadM.Request();
		loading = true; loadAt = now; loadLot = lot; loadSpot = spot; loadIdx = idx;
	}

	private void LoadStep(Ped me, int now)
	{
		if (!loading) return;
		if (now - loadAt > 8000) { loading = false; spawnAt = now + 10000; GssiLog.Write("car meet: модель не загрузилась: " + Models[loadIdx][0]); have[(string)Models[loadIdx][0]] = false; return; }
		if (!loadM.IsLoaded) return;
		loading = false;
		spawnAt = now + 1300;
		if (me.Position.DistanceTo2D(loadLot.Centre) > NearDist || cars.Count >= MaxCars) { try { loadM.MarkAsNoLongerNeeded(); } catch { } return; }
		float[] s = loadLot.Spots[loadSpot];
		Vehicle v = World.CreateVehicle(loadM, new Vector3(s[0], s[1], s[2]), s[3]);
		try { loadM.MarkAsNoLongerNeeded(); } catch { }
		if (v == null || !v.Exists()) return;
		Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v.Handle, 5.0f);
		v.IsPersistent = true;
		int mods = Tune(v);
		v.LockStatus = VehicleLockStatus.CannotEnter;
		Function.Call(Hash.SET_VEHICLE_DOORS_LOCKED, v.Handle, 4);
		MeetCar mc = new MeetCar { Veh = v, Lot = loadLot, Spot = loadSpot, Model = (string)Models[loadIdx][0], Name = (string)Models[loadIdx][1], Mods = mods };
		mc.Price = (long)Math.Round((int)Models[loadIdx][2] * (1.2 + (1.6 - 1.2) * Math.Min(1.0, mods / 12.0)) / 100.0) * 100;
		if (PedsAll() < MaxPeds) MakeOwner(mc, s);

		if (music < 2 && mc.Owner != null && rnd.Next(3) == 0)
		{
			music++;
			Function.Call(Hash.SET_VEHICLE_ENGINE_ON, v.Handle, true, true, true);
			Function.Call(Hash.SET_VEHICLE_RADIO_ENABLED, v.Handle, true);
			Function.Call(Hash.SET_VEH_RADIO_STATION, v.Handle, Radio[rnd.Next(Radio.Length)]);
			Function.Call(Hash.SET_VEHICLE_DOOR_OPEN, v.Handle, 0, false, false);
		}
		cars.Add(mc);
		GssiLog.Write("car meet: " + loadLot.Name + " место " + loadSpot + " — " + mc.Name + " $" + mc.Price + ", тюнинга " + mods + (mc.Owner != null ? "" : ", без владельца"));
	}

	private int Tune(Vehicle v)
	{
		int n = 0;
		try
		{
			int h = v.Handle;
			Function.Call(Hash.SET_VEHICLE_MOD_KIT, h, 0);
			int paint = rnd.Next(0, 160);
			Function.Call(Hash.SET_VEHICLE_COLOURS, h, paint, paint);
			Function.Call(Hash.SET_VEHICLE_WINDOW_TINT, h, rnd.Next(1, 4));
			n += 1;
			foreach (int slot in new[] { 0, 1, 2, 3, 4, 6, 7, 8, 10, 11, 12, 13, 15 })
			{
				int cnt = Function.Call<int>(Hash.GET_NUM_VEHICLE_MODS, h, slot);
				if (cnt <= 0 || rnd.Next(10) < 3) continue;
				Function.Call(Hash.SET_VEHICLE_MOD, h, slot, rnd.Next(0, cnt), false);
				n++;
			}
			if (rnd.Next(2) == 0) { Function.Call(Hash.TOGGLE_VEHICLE_MOD, h, 18, true); n++; }
			if (rnd.Next(2) == 0) { Function.Call(Hash.SET_VEHICLE_WHEEL_TYPE, h, rnd.Next(0, 7)); int w = Function.Call<int>(Hash.GET_NUM_VEHICLE_MODS, h, 23); if (w > 0) Function.Call(Hash.SET_VEHICLE_MOD, h, 23, rnd.Next(0, w), false); n++; }
			if (rnd.Next(3) > 0)
			{
				for (int side = 0; side < 4; side++) Function.Call(Hash.SET_VEHICLE_NEON_ENABLED, h, side, true);
				Function.Call(Hash.SET_VEHICLE_NEON_COLOUR, h, rnd.Next(0, 256), rnd.Next(0, 256), rnd.Next(0, 256));
				n += 2;
			}
			if (rnd.Next(3) == 0) { Function.Call(Hash.TOGGLE_VEHICLE_MOD, h, 22, true); n++; }
		}
		catch (Exception ex) { Err("tune", ex); }
		return n;
	}

	private void MakeOwner(MeetCar mc, float[] s)
	{
		Model pm = new Model(OwnerModels[rnd.Next(OwnerModels.Length)]);
		if (!pm.IsInCdImage) return;
		pm.Request();
		int t0 = Game.GameTime;

		while (!pm.IsLoaded && Game.GameTime - t0 < 600) Script.Wait(0);
		if (!pm.IsLoaded) return;
		string sc = Scen[rnd.Next(Scen.Length)];
		bool hood = sc == "WORLD_HUMAN_VEHICLE_MECHANIC";
		Vector3 at;
		if (hood)
		{
			Function.Call(Hash.SET_VEHICLE_DOOR_OPEN, mc.Veh.Handle, 4, false, false);
			at = mc.Veh.GetOffsetPosition(new Vector3(0f, 2.9f, 0f));
			mc.Hood = true;
		}
		else at = mc.Veh.GetOffsetPosition(new Vector3(rnd.Next(2) == 0 ? 2.4f : -2.4f, rnd.Next(-1, 2) * 0.8f, 0f));
		OutputArgument g = new OutputArgument();
		if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, at.X, at.Y, at.Z + 1.5f, g, false, false)) at.Z = g.GetResult<float>();
		Ped p = World.CreatePed(pm, at);
		try { pm.MarkAsNoLongerNeeded(); } catch { }
		if (p == null || !p.Exists()) return;
		p.IsPersistent = true;
		p.BlockPermanentEvents = true;
		Function.Call(Hash.SET_PED_CAN_RAGDOLL_FROM_PLAYER_IMPACT, p.Handle, false);
		if (hood) p.Heading = mc.Veh.Heading + 180f;
		else p.Heading = Heading(p.Position, mc.Veh.Position);
		Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, p.Handle, sc, 0, true);
		mc.Owner = p;
	}

	private static float Heading(Vector3 from, Vector3 to)
	{
		return (float)(Math.Atan2(to.X - from.X, to.Y - from.Y) * -180.0 / Math.PI);
	}

	private void MakeBlips()
	{
		foreach (Lot lot in Lots)
		{
			if (lot.Blip != null && lot.Blip.Exists()) continue;
			try
			{
				Blip b = BlipReg.Make(lot.Centre);
				if (b == null) continue;
				b.Sprite = BlipSprite.PersonalVehicleCar;
				b.Color = BlipColor.Yellow;
				b.Scale = 0.8f;
				b.IsShortRange = true;
				b.Name = "Ночной автослёт";
				lot.Blip = b;
			}
			catch (Exception ex) { Err("blip", ex); }
		}
	}

	private void DropBlips()
	{
		foreach (Lot lot in Lots)
		{
			try { if (lot.Blip != null && lot.Blip.Exists()) lot.Blip.Delete(); } catch { }
			lot.Blip = null;
		}
	}

	private void DropCar(MeetCar c, bool log)
	{
		try { if (c.Owner != null && c.Owner.Exists()) c.Owner.Delete(); } catch { }
		try { if (c.Veh != null && c.Veh.Exists()) c.Veh.Delete(); } catch { }
		c.Owner = null; c.Veh = null;
	}

	private void RemoveLot(Lot lot, string why)
	{
		int n = 0;
		for (int i = cars.Count - 1; i >= 0; i--)
			if (cars[i].Lot == lot) { DropCar(cars[i], false); cars.RemoveAt(i); n++; }
		lot.Active = false;
		if (menuCar != null && menuCar.Lot == lot) CloseMenu();
		RecountMusic();
		GssiLog.Write("car meet: парковка " + lot.Name + " убрана (" + why + "), машин " + n);
	}

	private void Wipe(string why)
	{
		int n = cars.Count;
		foreach (MeetCar c in cars) DropCar(c, false);
		cars.Clear();
		foreach (Lot lot in Lots) lot.Active = false;
		music = 0; menuCar = null; loading = false;
		try { if (loadM.IsValid) loadM.MarkAsNoLongerNeeded(); } catch { }
		if (n > 0) GssiLog.Write("car meet: всё убрано (" + why + "), машин " + n);
	}

	private void RecountMusic()
	{
		int m = 0;
		foreach (MeetCar c in cars) if (c.Veh != null && c.Veh.Exists() && c.Owner != null && c.Veh.IsEngineRunning) m++;
		music = Math.Min(2, m);
	}

	private MeetCar Nearest(Ped me)
	{
		MeetCar best = null; float bd = 3.6f;
		foreach (MeetCar c in cars)
		{
			if (c.Veh == null || !c.Veh.Exists()) continue;
			float d = c.Veh.Position.DistanceTo(me.Position);
			if (d < bd) { bd = d; best = c; }
		}
		return best;
	}

	private void Fast(Ped me, int now)
	{
		if (cars.Count == 0 || now < coolUntil) return;
		if (me.IsDead || me.IsInVehicle() || me.IsRagdoll || GssiHint.ModWindowOpen) return;
		MeetCar c = Nearest(me);
		if (c == null) return;
		GssiHint.Frame("~INPUT_CONTEXT~ Машина на автослёте: " + c.Name);
		if (Game.IsControlJustPressed(Control.Context))
		{
			menuCar = c; menuAt = now; keys.Reset();
		}
	}

	private void CloseMenu() { menuCar = null; coolUntil = Game.GameTime + 600; }

	private void MenuTick(Ped me, int now)
	{
		MeetCar c = menuCar;
		if (c == null || c.Veh == null || !c.Veh.Exists() || me.IsDead || c.Veh.Position.DistanceTo(me.Position) > 6f) { CloseMenu(); return; }
		GssiHint.Menu(c.Name + "~n~Цена с тюнингом: " + Money(c.Price) + " (деталей: " + c.Mods + ")~n~1 — Купить (машина станет вашей, приедет к автосалону)~n~2 — Осмотреть (капот)~n~ПКМ / Backspace — закрыть");
		if (keys.Cancel()) { CloseMenu(); return; }
		int k = keys.Poll();
		if (k == 2)
		{
			bool open = Function.Call<int>(Hash.GET_VEHICLE_DOOR_ANGLE_RATIO, c.Veh.Handle, 4) > 0.1f;
			if (open) Function.Call(Hash.SET_VEHICLE_DOOR_SHUT, c.Veh.Handle, 4, false);
			else Function.Call(Hash.SET_VEHICLE_DOOR_OPEN, c.Veh.Handle, 4, false, false);
		}
		else if (k == 1) Buy(c, now);
	}

	private void Buy(MeetCar c, int now)
	{
		if (GssiEconomy.Money < c.Price) { GssiNotify.Purchase("~r~Не хватает денег: нужно " + Money(c.Price)); return; }
		if (!ShowroomShopScript.AddPersonal(c.Veh, c.Name))
		{
			GssiNotify.Purchase("~r~Сейчас оформить нельзя, попробуйте через минуту.");
			return;
		}
		GssiEconomy.Money -= c.Price;
		GssiLog.Write("car meet: куплена " + c.Name + " за " + c.Price);
		GssiNotify.Purchase("~g~Куплено: " + c.Name + "~s~. Списано " + Money(c.Price) + ". Машина будет ждать у входа в автосалон (метка на карте).");
		DropCar(c, true);
		cars.Remove(c);
		RecountMusic();
		spawnAt = now + 6000;
		CloseMenu();
		try { GssiLifeScript.Instance?.SaveNow(); } catch { }
	}

	private static string Money(long v) { return "$" + v.ToString("N0", CultureInfo.InvariantCulture); }
}
