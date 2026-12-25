using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public static class CityInteriors
{

	public enum PlaceKind { Bank, Shop, Office, Station, Lab, Club, Other }

	public sealed class Place
	{
		public string Id;
		public string Name;
		public Vector3 Entrance;
		public PlaceKind Kind;
		public bool Walkable;
		public string Source;
		public string Note;
		internal bool OpenNow;
		public bool Open { get { return Source == "city" ? OpenNow : Walkable; } }
		public string KindRu
		{
			get
			{
				switch (Kind)
				{
					case PlaceKind.Bank: return "банк";
					case PlaceKind.Shop: return "магазин";
					case PlaceKind.Office: return "офис";
					case PlaceKind.Station: return "участок";
					case PlaceKind.Lab: return "лаборатория";
					case PlaceKind.Club: return "клуб";
					default: return "другое";
				}
			}
		}
	}

	private static Place P(string id, string name, float x, float y, float z, PlaceKind kind, bool walk, string src, string note = null)
	{
		return new Place { Id = id, Name = name, Entrance = new Vector3(x, y, z), Kind = kind, Walkable = walk, Source = src, Note = note };
	}

	public static readonly Place[] Places =
	{

		P("vangelico", "Ювелирный Vangelico", -631.2f, -237.4f, 38.2f, PlaceKind.Shop, true, "city"),
		P("pacific_office", "Pacific Standard — кабинет", 266.36f, 217.57f, 110.43f, PlaceKind.Bank, true, "city"),
		P("fleeca_grapeseed", "Fleeca (Грейпсид)", 1656.57f, 4849.66f, 42.35f, PlaceKind.Bank, true, "city"),
		P("vanilla_unicorn", "Vanilla Unicorn", 127.96f, -1298.5f, 29.4f, PlaceKind.Club, true, "city"),
		P("stab_city", "Трейлеры Стэб-Сити (Lost)", 32f, 3667f, 41f, PlaceKind.Other, true, "city"),
		P("fib_lobby", "FIB — вестибюль и этажи (лифт)", 136.1f, -761.8f, 45.75f, PlaceKind.Office, true, "city"),
		P("solomon", "Офис Соломона Ричардса", -1011.42f, -480.01f, 38.98f, PlaceKind.Office, true, "city"),
		P("pillbox", "Больница Pillbox Hill", 279.41f, -585.88f, 43.25f, PlaceKind.Other, true, "city", "13.12: возвращена — BuildingLoader включает IPL RC12B_HospitalInterior (аудит 13.12 17:21 ок)"),

		P("fleeca_hawick", "Fleeca Хоторн (Hawick Ave)", 316.39f, -276.49f, 54.52f, PlaceKind.Bank, true, "story"),
		P("fleeca_burton", "Fleeca Хоук (Burton)", -348.81f, -47.26f, 49.39f, PlaceKind.Bank, true, "story"),
		P("fleeca_greatocean", "Fleeca Грейт-Оушен", -2965.71f, 484.22f, 16.05f, PlaceKind.Bank, true, "story"),
		P("fleeca_legion", "Fleeca Легион-сквер", 152.41f, -1032.34f, 28.33f, PlaceKind.Bank, true, "story"),
		P("fleeca_rockford", "Fleeca Рокфорд-Хиллз", -1217.54f, -321.25f, 36.67f, PlaceKind.Bank, true, "story"),
		P("fleeca_harmony", "Fleeca Гранд-Сенора (Route 68)", 1175.38f, 2693.28f, 36.91f, PlaceKind.Bank, true, "story"),
		P("bank_paleto", "Банк Блейн-Каунти (Палето)", -111f, 6464f, 32f, PlaceKind.Bank, true, "story"),
		P("pacific", "Pacific Standard (Алта)", 231.62f, 216.23f, 106.4f, PlaceKind.Bank, true, "story"),
		P("lifeinvader", "Lifeinvader", -1042.57f, -240.6f, 38.11f, PlaceKind.Office, true, "story"),
		P("simeon", "Simeon Premium Deluxe Motorsport", -39.13f, -1108.22f, 26.72f, PlaceKind.Shop, true, "story"),
		P("sheriff_sandy", "Участок шерифа Сэнди-Шорс", 1855.68f, 3683.93f, 34.59f, PlaceKind.Station, true, "story"),
		P("sheriff_paleto", "Участок шерифа Палето", -442.66f, 6015.22f, 31.87f, PlaceKind.Station, true, "story"),
		P("psych", "Офис доктора Фридлендера", -1910.58f, -576.01f, 19.25f, PlaceKind.Office, true, "story"),

		P("union", "Union Depository", -13.71f, -687.81f, 32f, PlaceKind.Bank, false, "heist"),
		P("humane", "Humane Labs", 3525f, 3711f, 20f, PlaceKind.Lab, false, "heist", "интерьер v_lab есть, но это запретная зона: розыск; вход только сценарием ограбления"),

		P("morgue", "Морг (Coroner)", 235.59f, -1354.16f, 29.55f, PlaceKind.Other, true, "city", "13.12: вход через портал (точки fbi1.c: улица 235.59,-1354.16,29.55; внутри 239.49,-1360.43,38.53); BuildingLoader включает Coroner_Int_on"),
		P("bahama", "Bahama Mamas", -1388f, -618.42f, 30.82f, PlaceKind.Club, false, "none", "12.12: дверь клуба даёт пакет карты; покупка и доход — CityPlaces.cs"),
		P("comedy", "Comedy Club", -447.48f, 280.32f, 77.52f, PlaceKind.Club, false, "none", "интерьер v_comedy есть, но в скриптах нет ни двери, ни точки входа"),
		P("farmhouse", "Ферма О'Нилов", 2449.79f, 4983.82f, 45.81f, PlaceKind.Other, false, "none", "интерьер v_farmhouse есть, но в скриптах нет ни двери, ни точки входа"),
		P("lester_factory", "Фабрика Лестера (швейная)", 717f, -975f, 25f, PlaceKind.Other, false, "none", "это швейная фабрика владельца: вход ведёт GarmentExtras (бизнес), здесь не трогаем"),
	};

	public static Place Find(string id)
	{
		foreach (Place p in Places) if (p.Id == id) return p;
		return null;
	}

	private struct Door
	{
		public int Hash;
		public string Model;
		public Vector3 Pos;
	}

	private static Door D(int hash, string model, float x, float y, float z)
	{
		return new Door { Hash = hash, Model = model, Pos = new Vector3(x, y, z) };
	}

	private sealed class Entry
	{
		public string Key;
		public string Name;
		public Vector3 Pos;
		public Door[] Doors;
		public string IntName;
		public Vector3 IntPos;
		public string[] WatchIpls;
		public bool Active;
		public bool Done;
		public int Probes;
		public int NextHold;
		public int Interior;
		public Entry(string key, string name, Vector3 pos, Door[] doors, string intName, Vector3 intPos, string[] watch)
		{
			Key = key; Name = name; Pos = pos; Doors = doors; IntName = intName; IntPos = intPos; WatchIpls = watch;
		}
	}

	private const float OpenDist = 150f;
	private const float ReleaseDist = 250f;
	private const int HoldEveryMs = 3000;
	private const int MaxProbes = 20;

	private static readonly Entry[] Entries =
	{
		new Entry("vangelico", "Vangelico", new Vector3(-631.2f, -237.4f, 38.2f),
			new[] {
				D(1874948872, "p_jewel_door_l", -631.96f, -236.33f, 38.21f),
				D(-1965020851, "p_jewel_door_r1", -630.43f, -238.44f, 38.21f) },
			"V_JEWEL2", new Vector3(-630.4205f, -236.7843f, 37.057f), new[] { "jewel2fake", "post_hiest_unload" }),
		new Entry("pacific_office", "Pacific Standard (кабинет)", new Vector3(266.36f, 217.57f, 110.43f),
			new[] { D(440819155, "v_ilev_bk_door", 266.36f, 217.57f, 110.43f) },
			null, Vector3.Zero, null),
		new Entry("fleeca_grapeseed", "Fleeca Грейпсид", new Vector3(1656.57f, 4849.66f, 42.35f),
			new[] {
				D(243782214, "v_ilev_genbankdoor2", 1656.57f, 4849.66f, 42.35f),
				D(714115627, "v_ilev_genbankdoor1", 1656.25f, 4852.24f, 42.35f) },
			null, Vector3.Zero, null),
		new Entry("vanilla_unicorn", "Vanilla Unicorn", new Vector3(127.96f, -1298.5f, 29.4f),
			new[] {
				D(1840510598, "prop_strip_door_01", 128f, -1299f, 29f),
				D(1382825971, "prop_magenta_door", 96f, -1285f, 29f) },
			"v_strip3", new Vector3(96.4811f, -1291.2944f, 28.2688f), null),
		new Entry("stab_city", "Стэб-Сити (трейлеры Lost)", new Vector3(30.5f, 3664f, 41f),
			new[] {
				D(-46374650, "prop_magenta_door", 29f, 3661f, 41f),
				D(-358302761, "prop_cs4_05_tdoor", 32f, 3667f, 41f) },
			null, Vector3.Zero, null),
	};

	private sealed class Floor
	{
		public string Label;
		public string Type;
		public Vector3 Origin;
		public Vector3[] Guess;
		public Vector3 Arrive;
		public int Id;
	}

	private static readonly Floor[] Floors =
	{
		new Floor { Label = "вестибюль", Type = "v_office_lobby", Origin = new Vector3(108.2572f, -753.5342f, 44.7548f),
			Guess = new[] { new Vector3(136.1f, -761.8f, 45.75f) } },
		new Floor { Label = "офисный этаж", Type = "v_fib01", Origin = new Vector3(108.2369f, -753.5364f, 233.1523f),
			Guess = new[] { new Vector3(136.1f, -761.8f, 234.15f), new Vector3(136.1f, -761.8f, 242.15f) } },
		new Floor { Label = "верхний этаж", Type = "v_fib03", Origin = new Vector3(135.3226f, -746.3677f, 253.1523f),
			Guess = new[] { new Vector3(136.1f, -761.8f, 254.15f), new Vector3(136.1f, -761.8f, 258.15f) } },
	};

	private static bool busy;
	private static int next;
	private static int liftBlockUntil;
	private static int resolveNext;
	private static readonly HashSet<string> logged = new HashSet<string>();

	private static void LogOnce(string key, string msg)
	{
		if (logged.Add(key)) GssiLog.Write("city interiors: " + msg);
	}

	public static void Tick()
	{
		try
		{
			if (Game.IsLoading) return;
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || me.IsDead) return;
			if (Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT) || Function.Call<bool>(Hash.IS_SCREEN_FADING_OUT)) return;
			Vector3 pos = me.Position;

			if (!busy) { LiftFrame(me, pos); PortalFrame(me, pos); }

			int now = Game.GameTime;
			if (now < next) return;
			next = now + 1500;
			bool paused = Function.Call<bool>(Hash.GET_MISSION_FLAG) || Heists.HeistRun.Active;
			if (!paused) PortalPreload(pos);
			foreach (Entry en in Entries)
			{
				float d = pos.DistanceTo(en.Pos);
				if (!en.Active)
				{
					if (d <= OpenDist && !paused) Open(en, now);
				}
				else if (d > ReleaseDist)
				{
					Release(en);
				}
				else if (now >= en.NextHold && !paused)
				{
					en.NextHold = now + HoldEveryMs;
					Hold(en, d);
				}
			}
		}
		catch (Exception ex) { GssiLog.Write("city interiors: tick " + ex.Message); }
	}

	public static void Cleanup()
	{

		try
		{
			foreach (Entry en in Entries) { en.Active = false; en.Done = false; en.Interior = 0; SetOpen(en.Key, false); }
			busy = false;
			Function.Call(Hash.CLEAR_FOCUS);
		}
		catch { }
	}

	private static void SetOpen(string key, bool on)
	{
		Place pl = Find(key);
		if (pl != null) pl.OpenNow = on;
	}

	private static void Open(Entry en, int now)
	{
		en.Active = true;
		en.Probes = 0;
		en.Done = false;
		en.Interior = 0;
		en.NextHold = now + HoldEveryMs;
		if (en.WatchIpls != null)
		{
			string st = "";
			foreach (string ipl in en.WatchIpls) st += ipl + "=" + (Function.Call<bool>(Hash.IS_IPL_ACTIVE, ipl) ? "on" : "off") + " ";
			LogOnce(en.Key + ".ipl", en.Name + " ipl (read only): " + st.Trim());
		}
		FindInterior(en);
		ApplyIfReady(en);
	}

	private static void Hold(Entry en, float dist)
	{
		if (!en.Done)
		{
			if (en.Probes < MaxProbes && dist < 100f) { FindInterior(en); ApplyIfReady(en); }
			else if (en.Probes >= MaxProbes) LogOnce(en.Key + ".nf", en.Name + ": interior not found - doors left locked");
			return;
		}
		BusinessKit.EnableOnce(en.Interior, en.Pos);
		ApplyDoors(en);
	}

	private static void Release(Entry en)
	{
		en.Active = false;
		en.Done = false;
		en.Interior = 0;
		SetOpen(en.Key, false);
		GssiLog.Write("city interiors: " + en.Name + " released (doors stay unlocked, interior is released by MemoryGuard)");
	}

	private static void ApplyIfReady(Entry en)
	{
		if (!en.Done) return;
		int ok = ApplyDoors(en);
		SetOpen(en.Key, ok > 0);
		LogOnce(en.Key + ".open", en.Name + " opened (interior " + en.Interior + ", doors " + ok + "/" + en.Doors.Length + ")");
	}

	private static void FindInterior(Entry en)
	{
		en.Probes++;
		int id = 0;
		if (en.IntName != null)
		{
			id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS_WITH_TYPE, en.IntPos.X, en.IntPos.Y, en.IntPos.Z, en.IntName);
			if (id != 0 && !Function.Call<bool>(Hash.IS_VALID_INTERIOR, id)) id = 0;
		}
		if (id == 0)
		{
			foreach (Door d in en.Doors)
			{
				id = Probe(d.Pos);
				if (id != 0) break;
			}
		}
		if (id == 0) return;
		en.Interior = id;
		BusinessKit.EnableOnce(id, en.Pos);
		en.Done = true;
		LogOnce(en.Key + ".int", en.Name + ": interior " + id + " found and enabled (probe " + en.Probes + ")");
	}

	private static int Probe(Vector3 b)
	{
		for (int ring = 0; ring < 2; ring++)
		{
			float r = ring == 0 ? 1.5f : 3.5f;
			for (int a = 0; a < 8; a++)
			{
				double ang = a * Math.PI / 4.0;
				float x = b.X + (float)Math.Cos(ang) * r;
				float y = b.Y + (float)Math.Sin(ang) * r;
				for (int dz = -1; dz <= 0; dz++)
				{
					int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, x, y, b.Z + dz * 0.8f);
					if (id != 0 && Function.Call<bool>(Hash.IS_VALID_INTERIOR, id)) return id;
				}
			}
		}
		return 0;
	}

	private static int ApplyDoors(Entry en)
	{
		int ok = 0;
		foreach (Door d in en.Doors)
		{
			try { if (Unlock(en, d)) ok++; }
			catch (Exception ex) { GssiLog.Write("city interiors: door " + en.Name + " " + ex.Message); }
		}
		return ok;
	}

	private static bool Unlock(Entry en, Door d)
	{
		int model = Game.GenerateHash(d.Model);
		if (!Function.Call<bool>(Hash.IS_MODEL_IN_CDIMAGE, model))
		{
			LogOnce(en.Key + ".m." + d.Model, en.Name + ": door model " + d.Model + " not in game - skipped");
			return false;
		}

		if (CityPlaces.SoftDoor(d.Hash, model, d.Pos, 3f, false)) return true;
		LogOnce(en.Key + ".o." + d.Model, en.Name + ": door " + d.Model + " is neither in door system nor streamed in yet");
		return false;
	}

	private static void LiftFrame(Ped me, Vector3 pos)
	{
		if (Game.GameTime < liftBlockUntil) return;
		if (me.IsInVehicle() || me.IsInCombat || me.IsRagdoll || me.IsFalling) return;

		float dx = pos.X - 125f, dy = pos.Y + 755f;
		if (dx * dx + dy * dy > 60f * 60f) return;
		int myInt = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle);
		if (myInt == 0) return;

		int at = -1;
		for (int i = 0; i < Floors.Length; i++)
		{
			Floor f = Floors[i];
			int id = FloorId(f);
			if (id == 0 || id != myInt) continue;
			Vector3 car = Car(f);
			if (car == Vector3.Zero)
			{
				if (i > 0 && Game.GameTime >= resolveNext) { resolveNext = Game.GameTime + 2000; car = ResolveArrive(f, pos); }
				if (car == Vector3.Zero) continue;
			}
			float hx = pos.X - car.X, hy = pos.Y - car.Y;
			if (hx * hx + hy * hy <= 1.7f * 1.7f && Math.Abs(pos.Z - car.Z) < 2.2f) { at = i; break; }
			LogOnce("fib.in." + i, "FIB " + f.Label + ": player inside interior " + id + ", pos " + pos + ", lift point " + car);
		}
		if (at < 0) return;
		if (Function.Call<bool>(Hash.GET_MISSION_FLAG)) return;

		if (CityPlaces.NearForeignFibMarker(pos)) return;
		bool up = at + 1 < Floors.Length;
		bool down = at > 0;

		bool office = at == 0 && CityPlaces.FibOfficeAvailable;
		string txt = "Лифт FIB — " + Floors[at].Label + ".";
		if (up) txt += "~n~~INPUT_CONTEXT~ Подняться: " + Floors[at + 1].Label;
		if (down) txt += "~n~~INPUT_RELOAD~ Спуститься: " + Floors[at - 1].Label;
		if (office) txt += "~n~~INPUT_RELOAD~ Офис FIB (новый этаж)";
		GssiHint.Frame(txt);
		if (up && Game.IsControlJustPressed(Control.Context)) Travel(me, at, at + 1);
		else if (down && Game.IsControlJustPressed(Control.Reload)) Travel(me, at, at - 1);
		else if (office && Game.IsControlJustPressed(Control.Reload))
		{
			busy = true;
			try { CityPlaces.FibOfficeEnter(me); }
			finally { liftBlockUntil = Game.GameTime + 1500; busy = false; }
		}
	}

	private static int FloorId(Floor f)
	{
		int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS_WITH_TYPE, f.Origin.X, f.Origin.Y, f.Origin.Z, f.Type);
		if (id != 0 && !Function.Call<bool>(Hash.IS_VALID_INTERIOR, id)) id = 0;
		if (id != 0) f.Id = id;
		return id;
	}

	private static Vector3 Car(Floor f)
	{
		if (f == Floors[0]) return f.Guess[0];
		return f.Arrive;
	}

	private static void Travel(Ped me, int from, int to)
	{
		busy = true;
		Floor src = Floors[from], dst = Floors[to];
		Vector3 here = me.Position;
		float hdg = me.Heading;
		bool faded = false, focused = false, ok = false;
		try
		{
			BusinessKit.LastAction = "FIB lift " + src.Label + " -> " + dst.Label;
			BusinessKit.LastActionAt = Game.GameTime;
			GTA.UI.Screen.FadeOut(450);
			faded = true;
			Script.Wait(500);
			me.IsPositionFrozen = true;

			int id = FloorId(dst);
			if (id == 0)
			{
				Function.Call(Hash.SET_FOCUS_POS_AND_VEL, dst.Origin.X, dst.Origin.Y, dst.Origin.Z, 0f, 0f, 0f);
				focused = true;
				int until = Game.GameTime + 5000;
				while (id == 0 && Game.GameTime < until) { Script.Wait(120); id = FloorId(dst); }
			}
			if (id == 0) { GssiLog.Write("city interiors: FIB lift - " + dst.Label + " interior not found, player stays"); return; }
			BusinessKit.EnableOnce(id, dst.Origin);
			if (!focused) { Function.Call(Hash.SET_FOCUS_POS_AND_VEL, dst.Origin.X, dst.Origin.Y, dst.Origin.Z, 0f, 0f, 0f); focused = true; }
			int until2 = Game.GameTime + 8000;
			while (!Function.Call<bool>(Hash.IS_INTERIOR_READY, id) && Game.GameTime < until2) { Script.Wait(120); BusinessKit.EnableOnce(id, dst.Origin); }
			if (!Function.Call<bool>(Hash.IS_INTERIOR_READY, id)) { GssiLog.Write("city interiors: FIB lift - " + dst.Label + " interior " + id + " not ready, player stays"); return; }

			Vector3[] cands = to == 0 ? dst.Guess : (dst.Arrive != Vector3.Zero ? new[] { dst.Arrive } : Candidates(dst));
			bool moved = false;
			Vector3 placed = Vector3.Zero;
			foreach (Vector3 c in cands)
			{
				if (!moved)
				{

					if (!BusinessKit.MoveSafe(me, c, hdg, false)) { GssiLog.Write("city interiors: FIB lift - move to " + dst.Label + " failed (player returned)"); return; }
					moved = true;
				}
				else
				{
					me.PositionNoOffset = c;
				}
				Vector3 floor = FloorAt(me, c, id);
				if (floor != Vector3.Zero) { placed = floor; break; }
			}
			if (placed == Vector3.Zero)
			{

				me.PositionNoOffset = here;
				me.Heading = hdg;
				GssiLog.Write("city interiors: FIB lift - no floor found on " + dst.Label + ", player returned");
				return;
			}
			me.PositionNoOffset = placed;
			dst.Arrive = to == 0 ? Vector3.Zero : placed;
			ok = true;
			GssiLog.Write("city interiors: FIB lift " + src.Label + " -> " + dst.Label + " (interior " + id + ", at " + placed + ")");
		}
		catch (Exception ex) { GssiLog.Write("city interiors: lift " + ex.Message); }
		finally
		{
			me.IsPositionFrozen = false;
			if (focused) Function.Call(Hash.CLEAR_FOCUS);
			if (faded) { Script.Wait(250); GTA.UI.Screen.FadeIn(500); }
			if (!ok) GTA.UI.Screen.ShowSubtitle("Лифт не отвечает.", 2200);
			liftBlockUntil = Game.GameTime + 1500;
			busy = false;
		}
	}

	private static Vector3[] Candidates(Floor f)
	{
		List<Vector3> list = new List<Vector3>(f.Guess);
		List<Vector3> grid = new List<Vector3>();
		for (int x = -12; x <= 12; x += 3)
			for (int y = -12; y <= 12; y += 3)
				grid.Add(new Vector3(f.Origin.X + x, f.Origin.Y + y, f.Origin.Z + 2f));
		Vector3 shaft = f.Guess[0];
		grid.Sort((a, b) => ((a.X - shaft.X) * (a.X - shaft.X) + (a.Y - shaft.Y) * (a.Y - shaft.Y)).CompareTo((b.X - shaft.X) * (b.X - shaft.X) + (b.Y - shaft.Y) * (b.Y - shaft.Y)));
		list.AddRange(grid);
		return list.ToArray();
	}

	private static Vector3 FloorAt(Ped me, Vector3 c, int id)
	{
		int until = Game.GameTime + 1500;
		while (Game.GameTime < until)
		{
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, c.X, c.Y, c.Z);
			OutputArgument oz = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, c.X, c.Y, c.Z + 1.0f, oz, false, false))
			{
				float gz = oz.GetResult<float>();

				if (Math.Abs(gz - c.Z) <= 4.0f && Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, c.X, c.Y, gz + 0.8f) == id)
					return new Vector3(c.X, c.Y, gz + 0.15f);
				return Vector3.Zero;
			}
			Script.Wait(100);
		}
		return Vector3.Zero;
	}

	private static Vector3 ResolveArrive(Floor f, Vector3 playerPos)
	{
		int id = f.Id;
		if (id == 0) return Vector3.Zero;
		foreach (Vector3 c in Candidates(f))
		{
			OutputArgument oz = new OutputArgument();
			if (!Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, c.X, c.Y, c.Z + 1.0f, oz, false, false)) continue;
			float gz = oz.GetResult<float>();
			if (Math.Abs(gz - c.Z) <= 4.0f && Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, c.X, c.Y, gz + 0.8f) == id)
			{
				f.Arrive = new Vector3(c.X, c.Y, gz + 0.15f);
				return f.Arrive;
			}
		}
		return Vector3.Zero;
	}

	private sealed class Portal
	{
		public string Key, Name, Type;
		public Vector3[] Outside;
		public float OutHeading;
		public Vector3 TypeOrigin;
		public Vector3[] Arrive;
		public Vector3 ExitAt;
		public int Id;
		public Vector3 Back;
	}

	private static readonly Portal[] Portals =
	{
		new Portal { Key = "solomon", Name = "Офис Соломона Ричардса", Type = "v_58_sol_office",
			Outside = new[] { new Vector3(-1011.42f, -480.01f, 38.98f), new Vector3(-1007.58f, -486.9f, 38.97f) }, OutHeading = 314.38f,
			TypeOrigin = new Vector3(-1005.6632f, -478.3461f, 49.0265f),
			Arrive = new[] { new Vector3(-1006.9864f, -477.78665f, 49.02f), new Vector3(-1005.4f, -480.3f, 49.03f) },
			ExitAt = new Vector3(-1003.3f, -478.06f, 49.03f) },

		new Portal { Key = "psych", Name = "Офис доктора Фридлендера", Type = "v_psycheoffice",
			Outside = new[] { new Vector3(-1910.58f, -576.01f, 19.25f) }, OutHeading = 230f,
			TypeOrigin = new Vector3(-1906.7858f, -573.7576f, 19.0773f),
			Arrive = new[] { new Vector3(-1906.7858f, -573.7576f, 19.0773f), new Vector3(-1908.2f, -574.8f, 19.1f), new Vector3(-1905.5f, -572.5f, 19.1f) },
			ExitAt = new Vector3(-1906.7858f, -573.7576f, 19.0773f) },
		new Portal { Key = "pillbox", Name = "Больница Pillbox Hill", Type = "v_hospital",
			Outside = new[] { new Vector3(279.4137f, -585.8815f, 43.2502f), new Vector3(298.9f, -584.7f, 43.3f) }, OutHeading = 48.8f,
			TypeOrigin = new Vector3(300.9423f, -586.1784f, 42.2919f),
			Arrive = new[] { new Vector3(305.5f, -588.5f, 43.3f), new Vector3(307.3065f, -589.9595f, 43.302f), new Vector3(303f, -587.5f, 43.3f) },
			ExitAt = new Vector3(300.9423f, -586.1784f, 43.3f) },

		new Portal { Key = "morgue", Name = "Морг (Coroner)", Type = "v_coroner",
			Outside = new[] { new Vector3(235.5931f, -1354.1631f, 29.5508f) }, OutHeading = 34.39f,
			TypeOrigin = new Vector3(279.9322f, -1337.4902f, 23.7419f),

			Arrive = new[] { new Vector3(247.7852f, -1366.4725f, 28.648f), new Vector3(279.0734f, -1337.0759f, 23.5545f) },
			ExitAt = new Vector3(247.7852f, -1366.4725f, 28.648f) },
	};

	private static int portalPreloadNext;
	private static int portalLockUntil;
	private static string portalRearm;

	private static void PortalFrame(Ped me, Vector3 pos)
	{
		if (Game.GameTime < liftBlockUntil) return;
		if (me.IsInVehicle() || me.IsInCombat || me.IsRagdoll || me.IsFalling) return;
		if (Function.Call<bool>(Hash.GET_MISSION_FLAG) || Heists.HeistRun.Active) return;
		int myInt = 0, myIntSet = 0;
		foreach (Portal pt in Portals)
		{

			float ex = pos.X - pt.ExitAt.X, ey = pos.Y - pt.ExitAt.Y;
			if (ex * ex + ey * ey <= 1.7f * 1.7f && Math.Abs(pos.Z - pt.ExitAt.Z) < 3f)
			{
				if (myIntSet == 0) { myInt = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle); myIntSet = 1; }
				int id = PortalId(pt);
				if (id != 0 && id == myInt)
				{
					GssiHint.Frame("~INPUT_CONTEXT~ Выйти: " + pt.Name);
					if (Game.IsControlJustPressed(Control.Context)) PortalExit(me, pt);
					return;
				}
			}

			foreach (Vector3 o in pt.Outside)
			{
				float dx = pos.X - o.X, dy = pos.Y - o.Y;
				if (dx * dx + dy * dy > 1.8f * 1.8f || Math.Abs(pos.Z - o.Z) > 2.5f) continue;
				if (Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle) != 0) continue;
				if (Game.Player.WantedLevel > 0) { GssiHint.Frame(pt.Name + ": с розыском не пускают."); return; }

				if (portalRearm == pt.Key || Game.GameTime < portalLockUntil || CityPlaces.InSaleCircle(pos, 0.6f)) return;
				GssiHint.Frame("Входим: " + pt.Name);
				PortalEnter(me, pt, o);
				return;
			}
			if (portalRearm == pt.Key && Game.GameTime >= portalLockUntil)
			{
				float rx = pos.X - pt.Outside[0].X, ry = pos.Y - pt.Outside[0].Y;
				if (rx * rx + ry * ry > 3.5f * 3.5f) portalRearm = null;
			}
		}
	}

	private static void PortalPreload(Vector3 pos)
	{
		foreach (Portal pt in Portals)
		{
			if (pos.DistanceTo(pt.Outside[0]) > 120f) continue;
			int id = PortalId(pt);
			if (id != 0) BusinessKit.EnableOnce(id, pt.Outside[0]);
			else LogOnce("portal." + pt.Key + ".nf", pt.Name + ": interior " + pt.Type + " not found near entrance (not streamed or absent)");
		}
	}

	private static int PortalId(Portal pt)
	{
		int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS_WITH_TYPE, pt.TypeOrigin.X, pt.TypeOrigin.Y, pt.TypeOrigin.Z, pt.Type);
		if (id != 0 && !Function.Call<bool>(Hash.IS_VALID_INTERIOR, id)) id = 0;
		if (id != 0) pt.Id = id;
		return id;
	}

	private static void PortalEnter(Ped me, Portal pt, Vector3 from)
	{
		busy = true;
		Vector3 here = me.Position;
		float hdg = me.Heading;
		bool faded = false, focused = false, ok = false;
		try
		{
			BusinessKit.LastAction = "city portal in " + pt.Key;
			BusinessKit.LastActionAt = Game.GameTime;
			GTA.UI.Screen.FadeOut(450);
			faded = true;
			Script.Wait(500);
			me.IsPositionFrozen = true;
			int id = PortalId(pt);
			if (id == 0)
			{
				Function.Call(Hash.SET_FOCUS_POS_AND_VEL, pt.TypeOrigin.X, pt.TypeOrigin.Y, pt.TypeOrigin.Z, 0f, 0f, 0f);
				focused = true;
				int until = Game.GameTime + 5000;
				while (id == 0 && Game.GameTime < until) { Script.Wait(120); id = PortalId(pt); }
			}
			if (id == 0) { GssiLog.Write("city interiors: " + pt.Name + " - interior " + pt.Type + " not found, player stays"); return; }
			BusinessKit.EnableOnce(id, pt.TypeOrigin);
			if (!focused) { Function.Call(Hash.SET_FOCUS_POS_AND_VEL, pt.TypeOrigin.X, pt.TypeOrigin.Y, pt.TypeOrigin.Z, 0f, 0f, 0f); focused = true; }
			int until2 = Game.GameTime + 8000;
			while (!Function.Call<bool>(Hash.IS_INTERIOR_READY, id) && Game.GameTime < until2) { Script.Wait(120); BusinessKit.EnableOnce(id, pt.TypeOrigin); }
			if (!Function.Call<bool>(Hash.IS_INTERIOR_READY, id)) { GssiLog.Write("city interiors: " + pt.Name + " - interior " + id + " not ready, player stays"); return; }

			bool moved = false;
			Vector3 placed = Vector3.Zero;
			foreach (Vector3 c in pt.Arrive)
			{
				if (!moved)
				{
					if (!BusinessKit.MoveSafe(me, c, -1f, false)) { GssiLog.Write("city interiors: " + pt.Name + " - move failed (player returned)"); return; }
					moved = true;
				}
				else me.PositionNoOffset = c;
				Vector3 floor = FloorAt(me, c, id);
				if (floor != Vector3.Zero) { placed = floor; break; }
			}
			if (placed == Vector3.Zero)
			{
				me.PositionNoOffset = here;
				me.Heading = hdg;
				GssiLog.Write("city interiors: " + pt.Name + " - no floor found inside, player returned");
				return;
			}
			me.PositionNoOffset = placed;
			pt.Back = from;
			ok = true;
			GssiLog.Write("city interiors: " + pt.Name + " entered (interior " + id + ", at " + placed + ")");
		}
		catch (Exception ex) { GssiLog.Write("city interiors: portal " + ex.Message); }
		finally
		{
			me.IsPositionFrozen = false;
			if (focused) Function.Call(Hash.CLEAR_FOCUS);
			if (faded) { Script.Wait(250); GTA.UI.Screen.FadeIn(500); }
			if (!ok) { GTA.UI.Screen.ShowSubtitle("Не удалось войти.", 2200); portalLockUntil = Game.GameTime + 4000; portalRearm = pt.Key; }
			liftBlockUntil = Game.GameTime + 1500;
			busy = false;
		}
	}

	private static void PortalExit(Ped me, Portal pt)
	{
		busy = true;
		Vector3 here = me.Position;
		bool faded = false, ok = false;
		try
		{
			BusinessKit.LastAction = "city portal out " + pt.Key;
			BusinessKit.LastActionAt = Game.GameTime;
			Vector3 to = pt.Back != Vector3.Zero ? pt.Back : pt.Outside[0];
			GTA.UI.Screen.FadeOut(450);
			faded = true;
			Script.Wait(500);
			me.IsPositionFrozen = true;
			if (!BusinessKit.MoveSafe(me, to, pt.OutHeading, false))
			{
				GssiLog.Write("city interiors: " + pt.Name + " - exit failed (player stays inside)");
				me.PositionNoOffset = here;
				return;
			}
			ok = true;
			GssiLog.Write("city interiors: " + pt.Name + " exited to " + to);
		}
		catch (Exception ex) { GssiLog.Write("city interiors: portal exit " + ex.Message); }
		finally
		{
			me.IsPositionFrozen = false;
			if (faded) { Script.Wait(250); GTA.UI.Screen.FadeIn(500); }
			if (!ok) GTA.UI.Screen.ShowSubtitle("Выход не удался.", 2200);
			if (ok) { portalLockUntil = Game.GameTime + 4000; portalRearm = pt.Key; }
			liftBlockUntil = Game.GameTime + 1500;
			busy = false;
		}
	}
}
