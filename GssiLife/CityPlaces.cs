using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Control = GTA.Control;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public static class CityPlaces
{
	public const string Pfx = "cityplaces.";
	public const string RanchBizId = "Ранчо Ла-Фуэнте-Бланка";
	public const string BahamaBizId = "Bahama Mamas";

	public sealed class Spot
	{
		public string Id, Name, CatLabel, Desc, Glyph, BlipName;
		public int Kind;
		public int Sprite;
		public int ColR, ColG, ColB;
		public long Price;
		public bool NeedsPack = true;
		public long Daily;
		public Vector3 Anchor;
		public float SearchMin, SearchMax;
		internal Vector3 Circle;
		internal bool Grounded;
		internal int Tries, NextTry;
		internal Prop Sign;
		internal Blip Blip;
	}

	public static bool InSaleCircle(Vector3 pos, float extra)
	{
		foreach (Spot sp in Spots)
		{
			if (!sp.Grounded || Owned(sp.Id) || IsOff(sp.Id)) continue;
			float dx = pos.X - sp.Circle.X, dy = pos.Y - sp.Circle.Y;
			float r = 2.6f + extra;
			if (dx * dx + dy * dy <= r * r && Math.Abs(pos.Z - sp.Circle.Z) <= 3f) return true;
		}
		return false;
	}

	public static readonly Spot[] Spots =
	{
		new Spot
		{
			Id = "bahama", Name = "Bahama Mamas (ночной клуб, Дель-Перро)", CatLabel = "Ночной клуб", Glyph = "Б", Kind = 1, Sprite = 93,
			BlipName = "Bahama Mamas (ваш клуб)", ColR = 120, ColG = 90, ColB = 200,
			Price = 1250000L, Daily = 6500L,
			Desc = "Ночной клуб на пляже: пассивный доход каждый игровой день идёт в банк бизнеса. Район под крышей вашей банды — выручка +15 процентов; район чужой банды — она берёт 25 процентов за крышу.",
			Anchor = new Vector3(-1385.5f, -587.5f, 30.1f), SearchMin = 0f, SearchMax = 6f
		},
		new Spot
		{
			Id = "motel", Name = "Мотель The Motor Motel (комната)", CatLabel = "Жильё", Glyph = "М", Kind = 3, Sprite = 40,
			BlipName = "Мотель (ваша комната)", ColR = 150, ColG = 120, ColB = 80,
			Price = 95000L, Daily = -1L,
			Desc = "Недорогая комната в мотеле у шоссе 68: сон на 8 часов с сохранением, тихое место, чтобы переждать розыск.",
			Anchor = new Vector3(1120.548f, 2637.229f, 37.15f), SearchMin = 6f, SearchMax = 22f
		},
		new Spot
		{
			Id = "highlife", Name = "Гараж High Life (Рокфорд-Хиллз)", CatLabel = "Гараж", Glyph = "Г", Kind = 3, Sprite = 357,
			BlipName = "Гараж High Life (ваш)", ColR = 90, ColG = 130, ColB = 170,
			Price = 325000L, Daily = -1L,
			Desc = "Подземный гараж башни на 10 машин. После покупки: E у ворот (на машине или пешком) и у лифта — вход, внутри E — выезд на то же место. Оставленные машины стоят там и после перезапуска игры. Без покупки вход закрыт.",
			Anchor = new Vector3(-794.23f, 352.0f, 87.0f), SearchMin = 2.2f, SearchMax = 8f
		},
		new Spot
		{
			Id = "ranch", Name = "Ранчо Ла-Фуэнте-Бланка", CatLabel = "Ранчо", Glyph = "Р", Kind = 1, Sprite = 40, NeedsPack = false,
			BlipName = "Ранчо Ла-Фуэнте-Бланка (ваше)", ColR = 150, ColG = 110, ColB = 70,
			Price = 3200000L, Daily = 10500L,
			Desc = "Большое ранчо в холмах: дом, двор, загоны. После покупки здесь работают люди и пасутся коровы, свиньи, куры и собака, стоят трактор и пикап, у дома своя охрана. Доход идёт в банк бизнеса каждый игровой день, в доме можно спать, есть сейф и гардероб. Район не важен.",
			Anchor = new Vector3(1391f, 1163f, 114f), SearchMin = 3.5f, SearchMax = 16f
		},
		new Spot
		{
			Id = "solomon", Name = "Офис на киностудии (Соломон Ричардс)", CatLabel = "Офис", Glyph = "О", Kind = 3, Sprite = 40,
			BlipName = "Офис на киностудии (ваш)", ColR = 170, ColG = 140, ColB = 90,
			Price = 2400000L, Daily = -1L,
			Desc = "Просторный офис продюсера на киностудии: стол, сейф для денег, гардероб и сон с сохранением. Смотреть можно и до покупки, меню — только у владельца.",
			Anchor = new Vector3(-1011.42f, -480.01f, 38.98f), SearchMin = 4.6f, SearchMax = 12f
		},
	};

	public static Spot Find(string id)
	{
		foreach (Spot s in Spots) if (s.Id == id) return s;
		return null;
	}

	public sealed class Post
	{
		public string Id, Name, Kind;
		public Vector3 Pos;
	}

	public static readonly Post[] Posts =
	{
		new Post { Id = "lamesa", Name = "Участок полиции La Mesa", Kind = "police", Pos = new Vector3(831.12f, -1289.15f, 27.25f) },
		new Post { Id = "rancho", Name = "Участок шерифа Rancho", Kind = "sheriff", Pos = new Vector3(364.57f, -1586.43f, 28.30f) },
		new Post { Id = "fib", Name = "Штаб FIB (новый офис)", Kind = "fib", Pos = new Vector3(137.63f, -751.12f, 58.79f) },
		new Post { Id = "lost", Name = "Гараж Lost MC (Восточный Вайнвуд)", Kind = "gang", Pos = new Vector3(965.88f, -109.47f, 73.35f) }
	};

	public static int StatePostsNear(Vector3 p, float r)
	{
		int n = 0;
		foreach (Post q in Posts) if (q.Kind != "gang" && q.Pos.DistanceTo2D(p) <= r) n++;
		return n;
	}

	private static int availAt;
	private static bool avail;

	public static bool Available
	{
		get
		{
			int now = Game.GameTime;
			if (now >= availAt)
			{
				availAt = now + 5000;
				try
				{
					avail = Function.Call<bool>(Hash.IS_DLC_PRESENT, Game.GenerateHash("spmapupdates_gen9"))
						|| Function.Call<bool>(Hash.IS_DLC_PRESENT, Game.GenerateHash("spmapupdates"));
				}
				catch { avail = false; }
			}
			return avail;
		}
	}

	private static int scriptChecked;

	internal static bool ForeignScript
	{
		get
		{
			if (scriptChecked == 0)
			{
				try
				{
					string dir = Path.GetDirectoryName(typeof(CityPlaces).Assembly.Location);
					scriptChecked = File.Exists(Path.Combine(dir, "MapUpdates.3.cs")) ? 1 : 2;
				}
				catch { scriptChecked = 2; }
			}
			return scriptChecked == 1;
		}
	}

	private static int garageChecked;
	internal static bool ForeignGarage
	{
		get
		{
			if (garageChecked == 0)
			{
				garageChecked = 2;
				try
				{
					string dir = Path.GetDirectoryName(typeof(CityPlaces).Assembly.Location);
					string f = Path.Combine(dir, "MapUpdates.3.cs");
					if (File.Exists(f))
					{
						string t = File.ReadAllText(f);
						garageChecked = t.Contains("GarVehEntrance") && !t.Contains("GSSI_GARAGE_PATCH") ? 1 : 2;
						GssiLog.Write("city places: garage portals " + (garageChecked == 1 ? "owned by foreign script (patch not applied)" : "ours"));
					}
				}
				catch { }
			}
			return garageChecked == 1;
		}
	}

	public static bool IsOff(string id) => id == "ranch";

	public static IEnumerable<Spot> ForSale()
	{
		var list = new List<Spot>();
		foreach (Spot sp in Spots) if (!IsOff(sp.Id) && (!sp.NeedsPack || Available)) list.Add(sp);
		return list;
	}

	internal static string KeyOf(string id) => Pfx + id + ".owned";

	public static bool Owned(string id)
	{
		try
		{
			if (IsOff(id)) return false;
			PlayerState s = GssiLifeScript.Instance?.StateForMenu;
			return s != null && s.Data.TryGetValue(KeyOf(id), out string v) && v == "1";
		}
		catch { return false; }
	}

	internal static string Money(long v) => "$" + v.ToString("N0", CultureInfo.InvariantCulture);

	internal static string DistrictOwner(Vector3 pos)
	{
		try { return GangLink.Active() ? (GangLink.OwnerAt(pos) ?? "") : null; }
		catch { return null; }
	}

	internal static string GangRule(Vector3 pos)
	{
		try
		{
			if (!GangLink.Active()) return null;
			string mine = GangLink.MyGang();
			if (string.IsNullOrEmpty(mine)) return null;
			string owner = GangLink.OwnerAt(pos) ?? "";
			if (owner == mine) return null;
			return owner == "" ? "Этот район ничей. Захватите его своей бандой, тогда сможете открыть здесь бизнес."
				: "Это район банды «" + GangLink.GangName(owner) + "». Захватите его, чтобы открыть здесь бизнес.";
		}
		catch { return null; }
	}

	internal static string Buy(PlayerState st, Spot sp)
	{
		if (st == null) return "Мод ещё загружается";
		if (sp == null) return "Нет такого места";
		if (sp.NeedsPack && !Available) return "Пакет карты не загружен — место закрыто";
		if (Owned(sp.Id)) return "Уже ваше";
		if (sp.Id == "bahama")
		{
			string rule = GangRule(sp.Anchor);
			if (rule != null) return rule;
		}
		if (st.Bank < sp.Price) return "Не хватает денег: нужно " + Money(sp.Price) + ", на личном счёте " + Money(st.Bank);
		st.Bank -= sp.Price;
		st.Data[KeyOf(sp.Id)] = "1";
		if (sp.Id == "bahama" || sp.Id == "ranch") st.Data[Pfx + sp.Id + ".day"] = BusinessBank.DayNo.ToString(CultureInfo.InvariantCulture);
		GssiLog.Write("city places: bought " + sp.Id + " for " + sp.Price.ToString(CultureInfo.InvariantCulture));
		try { Reputation.Add(sp.Id == "bahama" || sp.Id == "ranch" ? 40 : 10, "купил: " + sp.Name); } catch { }
		Persist();
		GssiLog.Write("city places: saved " + sp.Id);
		return null;
	}

	public static string BuyFromMap(string id) => Buy(GssiLifeScript.Instance?.StateForMenu, Find(id));

	internal static void Persist()
	{
		try { GssiLifeScript.Instance?.SaveNow(); } catch { }
		try { File.WriteAllText(Path.Combine(Path.GetDirectoryName(typeof(CityPlaces).Assembly.Location), "GssiLife", "do_save.txt"), "1"); } catch { }
	}

	internal static readonly Vector3 RanchCentre = new Vector3(1400f, 1150f, 114f);

	public static bool IsRanch(Vector3 p) => p.DistanceTo2D(RanchCentre) <= 160f;

	public static bool NotRobbable(string heistId)
	{
		if (string.IsNullOrEmpty(heistId)) return false;
		string t = heistId.ToLowerInvariant();
		return t.Contains("ranch") || t.Contains("fuente") || t.Contains("madrazo") || t.Contains("ранч") || t.Contains("фуэнте") || t.Contains("мадрацо");
	}

	internal static bool SoftDoor(int hash, int model, Vector3 pos, float radius, bool locked)
	{
		if (hash != 0 && Function.Call<bool>(Hash.IS_DOOR_REGISTERED_WITH_SYSTEM, hash))
		{
			int st = Function.Call<int>(Hash.DOOR_SYSTEM_GET_DOOR_STATE, hash);
			bool isLocked = st == 1 || st == 2 || st == 4;
			if (!locked && isLocked) Function.Call(Hash.DOOR_SYSTEM_SET_DOOR_STATE, hash, 0, false, false);
			else if (locked && !isLocked && st == 0)
			{
				float ratio = Function.Call<float>(Hash.DOOR_SYSTEM_GET_OPEN_RATIO, hash);
				if (Math.Abs(ratio) < 0.02f) Function.Call(Hash.DOOR_SYSTEM_SET_DOOR_STATE, hash, 1, false, false);
			}
			return true;
		}
		float r = radius > 0f ? radius : 3f;
		int h = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, pos.X, pos.Y, pos.Z, r, model, false, false, false);
		if (h == 0) return false;
		Vector3 p = Function.Call<Vector3>(Hash.GET_ENTITY_COORDS, h, true);
		OutputArgument lk = new OutputArgument(), hd = new OutputArgument();
		Function.Call(Hash.GET_STATE_OF_CLOSEST_DOOR_OF_TYPE, model, p.X, p.Y, p.Z, lk, hd);
		bool cur = lk.GetResult<bool>();
		if (cur != locked) Function.Call(Hash.SET_STATE_OF_CLOSEST_DOOR_OF_TYPE, model, p.X, p.Y, p.Z, locked, hd.GetResult<float>(), false);
		return true;
	}

	internal static readonly Vector3 FibProbe = new Vector3(161.5953f, -744.3226f, 57.78547f);
	internal static readonly Vector3 FibArrive = new Vector3(137.63f, -751.12f, 58.79f);
	internal static readonly Vector3 FibExit = new Vector3(136.38f, -750.51f, 57.79f);
	internal static readonly Vector3 FibForeignMarker = new Vector3(131.03f, -762.35f, 44.75f);
	internal const float FibArriveHeading = 247f;

	public static bool FibOfficeAvailable => Available;

	public static bool NearForeignFibMarker(Vector3 p)
	{
		if (!ForeignScript) return false;
		float dx = p.X - FibForeignMarker.X, dy = p.Y - FibForeignMarker.Y;
		return dx * dx + dy * dy <= 4.2f * 4.2f && Math.Abs(p.Z - FibForeignMarker.Z) < 3f;
	}

	public static void FibOfficeEnter(Ped me)
	{
		try
		{
			if (!Available) { GTA.UI.Screen.ShowSubtitle("Лифт не отвечает.", 2200); return; }
			if (Function.Call<bool>(Hash.GET_MISSION_FLAG) || Heists.HeistRun.Active) return;
			if (Game.Player.WantedLevel > 0) { GTA.UI.Screen.ShowSubtitle("С розыском в офис FIB не пускают.", 2200); return; }
			if (CityPlacesScript.EnterInterior(me, "FIB office", FibProbe, new[] { FibArrive, FibArrive + new Vector3(1.2f, 0f, 0f), FibArrive + new Vector3(0f, 1.2f, 0f) }, FibArriveHeading, out Vector3 placed))
				GssiLog.Write("city places: FIB office entered via our lift at " + placed);
			else GTA.UI.Screen.ShowSubtitle("Лифт не отвечает.", 2200);
		}
		catch (Exception ex) { GssiLog.Write("city places: fib enter " + ex.Message); }
	}
}

public sealed class CityPlacesScript : Script
{
	private static readonly string[] SignModels = { "prop_forsale_lrg_01", "prop_forsale_lrg_02", "prop_forsale_sign_01", "prop_forsale_dyn_02" };
	private static readonly Vector3 GarageProbe = new Vector3(242.152603f, -1053.24597f, -100f);
	private static readonly Vector3 GarageCentre = new Vector3(242f, -1060f, -100f);
	private const float GarageRadius = 75f;
	private const int GarageMax = 10;
	private static readonly Vector3 MotelProbe = new Vector3(1120.548f, 2637.229f, 37.15f);

	private int nextSlow, nextBlips, nextIncome, nextPosts, nextFib, nextGarage;
	private int menu;
	private CityPlaces.Spot menuSpot;
	private int menuAt;
	private bool cancelPrev;
	private readonly bool[] keyPrev = new bool[8];
	private bool fadeBusy;
	private int coolUntil;
	private Model signModel;
	private bool modelChosen;
	private readonly HashSet<string> logged = new HashSet<string>();
	private int errAt;

	private static readonly Vector3 SolProbe = new Vector3(-1005.6632f, -478.3461f, 49.0265f);
	private static readonly Vector3 SolEntrance = new Vector3(-1011.42f, -480.01f, 38.98f);
	private static readonly Vector3 SolEntrance2 = new Vector3(-1007.58f, -486.9f, 38.97f);
	private static readonly Vector3 SolDesk = new Vector3(-1006.9864f, -477.78665f, 49.02f);
	private static readonly Vector3 SolDoor = new Vector3(-1002.147f, -478.064f, 50.117f);
	private bool solInside;
	private int solLastInside, solDoorNext, solReturnNext;
	private Wardrobe solWard;

	private static readonly Vector3 GarCarIn = new Vector3(-803.0739f, 356.5794f, 86.8744f);
	private static readonly Vector3 GarFootIn = new Vector3(-794.2261f, 352.0028f, 87.009f);
	private static readonly Vector3 GarCarOut = new Vector3(193.305f, -1063.488f, -100.0009f);
	private static readonly Vector3 GarFootOut = new Vector3(242.1821f, -1055.828f, -99.99638f);
	private bool garageInside;
	private int spawnTries, nextSpawn;

	private Vector3 motelBack;
	private float motelBackHeading;
	private bool motelBackSet;
	private bool inMotel;
	private Vector3 motelPlaced;

	private readonly List<Ped> fibPeds = new List<Ped>();
	private bool fibUp;
	private int fibLeftAt;
	private bool fibNoSpots;

	private sealed class Live
	{
		public CityPlaces.Post P;
		public readonly List<Ped> Peds = new List<Ped>();
		public readonly List<Vehicle> Cars = new List<Vehicle>();
		public bool Up;
		public int Next;
		public string Owner;
		public int OwnerCheck;
	}
	private readonly Dictionary<string, Live> lives = new Dictionary<string, Live>();
	private RelationshipGroup neutralGroup;
	private bool neutralSet;
	private RelationshipGroup copGroup;
	private bool copSet;

	private sealed class Stored
	{
		public float X, Y, Z, H;
		public string Ser;
		public Vehicle Live;
	}
	private readonly List<Stored> store = new List<Stored>();
	private bool storeLoaded, garageWas;
	private string storeSaved = "";
	private int nextCapture;

	private static CityPlacesScript Inst;
	internal static void ReloadGarageFromState() { CityPlacesScript g = Inst; if (g != null && !g.garageWas) { g.store.Clear(); g.storeLoaded = false; g.storeSaved = ""; } }

	public CityPlacesScript()
	{
		Interval = 0;
		Inst = this;
		Tick += OnTick;
		Aborted += (o, e) => Cleanup();
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			if (Game.IsLoading) return;
			PlayerState st = GssiLifeScript.Instance?.StateForMenu;
			if (st == null) return;
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || me.IsDead) { menu = 0; return; }
			if (!CityPlaces.Available && (lives.Count > 0 || fibUp)) { foreach (Live l0 in lives.Values) Despawn(l0); lives.Clear(); DespawnFib(); }
			int now = Game.GameTime;
			if (fadeBusy) return;
			if (menu != 0) { MenuTick(st, me, now); return; }
			if (now >= nextSlow) { nextSlow = now + 700; Slow(st, me, now); }
			Fast(st, me, now);
		}
		catch (Exception ex) { Err("tick", ex); }
	}

	private void Err(string where, Exception ex)
	{
		if (Game.GameTime < errAt) return;
		errAt = Game.GameTime + 10000;
		GssiLog.Write("city places: " + where + " " + ex.GetType().Name + ": " + ex.Message);
	}

	private void LogOnce(string key, string msg)
	{
		if (logged.Add(key)) GssiLog.Write("city places: " + msg);
	}

	private void Cleanup()
	{
		try { foreach (CityPlaces.Spot sp in CityPlaces.Spots) { DeleteSign(sp); DeleteBlip(sp); sp.Grounded = false; sp.Tries = 0; } } catch { }
		try { foreach (Live l in lives.Values) Despawn(l); lives.Clear(); } catch { }
		try { RanchDespawn("мод остановлен"); } catch { }
		try { DespawnFib(); } catch { }
		try { GarageLeave(false); } catch { }
		menu = 0;
	}

	private void Slow(PlayerState st, Ped me, int now)
	{
		Vector3 pos = me.Position;
		int myInt = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle);

		bool pack = CityPlaces.Available;
		foreach (CityPlaces.Spot sp in CityPlaces.Spots)
		{
			if (CityPlaces.IsOff(sp.Id)) { DeleteSign(sp); DeleteBlip(sp); continue; }
			if (sp.NeedsPack && !pack) continue;
			bool owned = CityPlaces.Owned(sp.Id);
			float d = pos.DistanceTo2D(sp.Anchor);
			if (myInt == 0 && d < 90f && Math.Abs(pos.Z - sp.Anchor.Z) < 60f)
			{
				if (!sp.Grounded && now >= sp.NextTry) FindCircle(sp, now);
				if (sp.Grounded && !owned && sp.Sign == null && d < 60f) CreateSign(sp);
			}
			if (owned || d > 130f || myInt != 0) DeleteSign(sp);
		}

		if (now >= nextBlips) { nextBlips = now + 3000; Blips(); }
		if (now >= nextIncome) { nextIncome = now + 5000; IncomeTick(st); }
		if (pack && now >= nextPosts) { nextPosts = now + 2000; PostsTick(me, pos, myInt, now); }
		RanchTick(me, pos, myInt, now);

		inMotel = false;
		if (myInt != 0 && !CityPlaces.IsOff("motel") && CityPlaces.Owned("motel") && pos.DistanceTo(MotelProbe) < 40f)
		{
			int mid = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, MotelProbe.X, MotelProbe.Y, MotelProbe.Z);
			inMotel = mid != 0 && mid == myInt;
		}

		SolomonTick(me, pos, myInt, now);
		if (pack) FibTick(me, pos, myInt, now);
		GarageTick(st, me, pos, myInt, now);
	}

	private void FindCircle(CityPlaces.Spot sp, int now)
	{
		sp.Tries++;
		sp.NextTry = now + 1500;
		Vector3 a = sp.Anchor;
		for (float r = sp.SearchMin; r <= sp.SearchMax + 0.01f; r += 2f)
		{
			int steps = r < 0.5f ? 1 : 12;
			for (int k = 0; k < steps; k++)
			{
				double ang = k * Math.PI * 2.0 / steps;
				float x = a.X + (float)Math.Cos(ang) * r, y = a.Y + (float)Math.Sin(ang) * r;
				if (!Ground(x, y, a.Z + 4f, out float gz)) continue;
				if (Math.Abs(gz - a.Z) > 2.2f) continue;
				if (Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, x, y, gz + 1f) != 0) continue;
				sp.Circle = new Vector3(x, y, gz);
				sp.Grounded = true;
				GssiLog.Write("city places: " + sp.Id + " круг продажи на земле z=" + gz.ToString("0.0", CultureInfo.InvariantCulture) + " у " + x.ToString("0.0", CultureInfo.InvariantCulture) + ", " + y.ToString("0.0", CultureInfo.InvariantCulture) + " (проба " + sp.Tries + ")");
				return;
			}
		}
		if (sp.Tries >= 8)
		{

			if (Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, a.X, a.Y, a.Z) == 0)
			{
				sp.Circle = new Vector3(a.X, a.Y, a.Z - 0.2f);
				sp.Grounded = true;
				GssiLog.Write("city places: " + sp.Id + " круг: земля не найдена за " + sp.Tries + " проб, ставлю на номинальную точку");
			}
			else { sp.NextTry = now + 20000; LogOnce(sp.Id + ".nocircle", sp.Id + ": нет внешней точки для круга — покупка только через F3"); }
		}
	}

	private static bool Ground(float x, float y, float from, out float gz)
	{
		OutputArgument o = new OutputArgument();
		bool ok = Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x, y, from, o, false, false);
		gz = ok ? o.GetResult<float>() : 0f;
		return ok;
	}

	private void CreateSign(CityPlaces.Spot sp)
	{
		if (!modelChosen)
		{
			foreach (string name in SignModels)
			{
				Model m = new Model(name);
				if (m.IsInCdImage && m.IsValid) { signModel = m; GssiLog.Write("city places: sign model " + name); break; }
			}
			modelChosen = true;
		}
		if (!signModel.IsValid) return;
		if (!signModel.IsLoaded) { signModel.Request(); return; }

		float sx = sp.Circle.X, sy = sp.Circle.Y - 1.8f, sz = sp.Circle.Z;
		if (Ground(sx, sy, sp.Circle.Z + 3f, out float g) && Math.Abs(g - sp.Circle.Z) < 1.0f) sz = g;
		Prop p = World.CreateProp(signModel, new Vector3(sx, sy, sz), new Vector3(0f, 0f, 0f), false, true);
		if (p == null || !p.Exists()) return;
		p.IsPositionFrozen = true;
		p.IsPersistent = true;
		sp.Sign = p;
	}

	private static void DeleteSign(CityPlaces.Spot sp)
	{
		try { if (sp.Sign != null && sp.Sign.Exists()) { sp.Sign.IsPersistent = false; sp.Sign.Delete(); } } catch { }
		sp.Sign = null;
	}

	private static void DeleteBlip(CityPlaces.Spot sp)
	{
		try { if (sp.Blip != null && sp.Blip.Exists()) sp.Blip.Delete(); } catch { }
		sp.Blip = null;
	}

	private void Blips()
	{
		foreach (CityPlaces.Spot sp in CityPlaces.Spots)
		{
			if (CityPlaces.IsOff(sp.Id)) { DeleteSign(sp); DeleteBlip(sp); continue; }
			bool owned = CityPlaces.Owned(sp.Id);
			if (!owned) { DeleteBlip(sp); continue; }
			if (sp.Blip != null && sp.Blip.Exists()) continue;
			Blip b = BlipReg.Make(sp.Anchor);
			b.Sprite = (BlipSprite)sp.Sprite;
			b.Scale = 0.85f;
			b.IsShortRange = false;
			b.Name = sp.BlipName;
			OwnBlip.Style(b);
			sp.Blip = b;
		}
	}

	private void IncomeTick(PlayerState st)
	{

		try
		{
			foreach (CityPlaces.Spot off in CityPlaces.Spots)
			{
				if (!CityPlaces.IsOff(off.Id)) continue;
				string k = CityPlaces.KeyOf(off.Id);
				if (st.Data.TryGetValue(k, out string v) && v == "1")
				{
					st.Data[k] = "0"; st.Bank += off.Price;
					GssiLog.Write("city places: " + off.Id + " убрано из мода — возвращено " + off.Price);
					try { GTA.UI.Notification.PostTicker("Место «" + off.Name + "» убрано. Деньги возвращены: $" + off.Price.ToString("N0"), false); } catch { }
					CityPlaces.Persist();
				}
			}
		}
		catch (Exception ex) { GssiLog.Write("city places: возврат " + ex.Message); }
		IncomeOne(st, "bahama", CityPlaces.BahamaBizId, "Bahama Mamas", 5500, 2001);
		IncomeOne(st, "ranch", CityPlaces.RanchBizId, "Ранчо Ла-Фуэнте-Бланка", 9000, 3001);
	}

	private void IncomeOne(PlayerState st, string id, string bizId, string title, int baseGross, int spread)
	{
		if (!CityPlaces.Owned(id)) return;
		CityPlaces.Spot sp = CityPlaces.Find(id);
		int day = BusinessBank.DayNo;
		string key = CityPlaces.Pfx + id + ".day";
		if (!st.Data.TryGetValue(key, out string v) || !int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int last))
		{
			st.Data[key] = day.ToString(CultureInfo.InvariantCulture);
			return;
		}
		if (day <= last) return;
		int days = Math.Min(day - last, 7);
		Random rnd = new Random(unchecked(day * 7919 + id.Length));
		long gross = 0;
		string herdNote = "";
		if (id == "ranch")
		{
			long perDay = CityPlacesScript.RanchBasePay;
			for (int t = 0; t < 3; t++) perDay += CityPlacesScript.HerdNow(st, t) * CityPlacesScript.HerdPay[t];
			for (int i = 0; i < days; i++) gross += perDay * (92 + rnd.Next(0, 21)) / 100;
			herdNote = " (коровы " + CityPlacesScript.HerdNow(st, 0) + ", свиньи " + CityPlacesScript.HerdNow(st, 1) + ", куры " + CityPlacesScript.HerdNow(st, 2) + ")";
			CityPlacesScript.LostCount(st, "cow", true);
		}
		else for (int i = 0; i < days; i++) gross += baseGross + rnd.Next(0, spread);
		string note = "";
		long cut = 0;
		if (id == "bahama")
		{
			string owner = CityPlaces.DistrictOwner(sp.Anchor);
			string mine = null;
			try { mine = GangLink.MyGang(); } catch { }
			if (owner != null)
			{
				if (!string.IsNullOrEmpty(mine) && owner == mine) { gross = gross * 115 / 100; note = " (район вашей банды: охрана и крыша свои, +15%)"; }
				else if (owner != "" && owner != mine)
				{
					cut = gross * 25 / 100;
					string nm = owner; try { nm = GangLink.GangName(owner); } catch { }
					note = " (крыша банды «" + nm + "»: −25%, " + CityPlaces.Money(cut) + ")";
				}
			}
		}
		long net = gross - cut;
		st.Data[key] = day.ToString(CultureInfo.InvariantCulture);
		GssiLedger.Income(bizId, net, title + ": выручка за " + days + " дн." + note + herdNote);
		GssiLog.Write("city places: " + id + " income " + net.ToString(CultureInfo.InvariantCulture) + " (gross " + gross.ToString(CultureInfo.InvariantCulture) + ", cut " + cut.ToString(CultureInfo.InvariantCulture) + ", day " + day + ")");
		try { GssiLifeScript.Instance?.SaveNow(); } catch { }
	}

	private void Fast(PlayerState st, Ped me, int now)
	{
		Vector3 pos = me.Position;
		bool blocked = me.IsInVehicle() || me.IsInCombat || me.IsRagdoll || me.IsFalling || now < coolUntil || GssiHint.ModWindowOpen;
		bool packF = CityPlaces.Available;
		foreach (CityPlaces.Spot sp in CityPlaces.Spots)
		{
			if (CityPlaces.IsOff(sp.Id)) { DeleteSign(sp); DeleteBlip(sp); continue; }
			if (!sp.Grounded || (sp.NeedsPack && !packF)) continue;
			float dx = pos.X - sp.Circle.X, dy = pos.Y - sp.Circle.Y;
			float d2 = dx * dx + dy * dy;
			if (d2 > 40f * 40f) continue;
			bool owned = CityPlaces.Owned(sp.Id);
			if (!owned)
			{
				World.DrawMarker(MarkerType.Cylinder, new Vector3(sp.Circle.X, sp.Circle.Y, sp.Circle.Z - 0.05f), Vector3.Zero, Vector3.Zero, new Vector3(1.5f, 1.5f, 0.6f), System.Drawing.Color.FromArgb(110, 240, 200, 80));
				if (d2 > 2.6f * 2.6f || Math.Abs(pos.Z - sp.Circle.Z) > 3f) continue;
				if (me.IsInVehicle()) { GssiHint.Frame("Продаётся: " + sp.Name + " — " + CityPlaces.Money(sp.Price) + ". Выйдите из машины и нажмите E."); continue; }
				if (blocked) continue;
				GssiHint.Frame("~INPUT_CONTEXT~ Продаётся: " + sp.Name + " — " + CityPlaces.Money(sp.Price) + (sp.Id == "highlife" ? " (вход только владельцу)" : ""));
				if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("city-open-" + sp.Id, 800)) OpenMenu(1, sp, now);
				continue;
			}
			if (sp.Id == "bahama")
			{
				if (blocked || d2 > 1.9f * 1.9f || Math.Abs(pos.Z - sp.Circle.Z) > 3f) continue;
				GssiHint.Frame("~INPUT_CONTEXT~ Bahama Mamas: отчёт клуба");
				if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("city-open-bahama", 800)) OpenMenu(2, sp, now);
			}
			else if (sp.Id == "motel")
			{
				World.DrawMarker(MarkerType.Cylinder, new Vector3(sp.Circle.X, sp.Circle.Y, sp.Circle.Z - 0.05f), Vector3.Zero, Vector3.Zero, new Vector3(1.4f, 1.4f, 0.6f), System.Drawing.Color.FromArgb(110, 90, 150, 240));
				if (blocked || d2 > 1.9f * 1.9f || Math.Abs(pos.Z - sp.Circle.Z) > 3f) continue;
				if (Game.Player.WantedLevel > 0) { GssiHint.Frame("Мотель: с розыском не пускают."); continue; }
				GssiHint.Frame("~INPUT_CONTEXT~ Войти в свою комнату (мотель)");
				if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("city-motel-in", 1500)) MotelEnter(me, sp);
			}
		}

		GarageFast(me, pos, now);
		SolomonFast(st, me, pos, now, blocked);
		RanchFast(st, me, pos, now, blocked);

		if (inMotel && !blocked && motelPlaced != Vector3.Zero)
		{
			float ex = pos.X - motelPlaced.X, ey = pos.Y - motelPlaced.Y;
			if (ex * ex + ey * ey <= 2.2f * 2.2f && Math.Abs(pos.Z - motelPlaced.Z) < 2.5f)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Моя комната: сон, выход");
				if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("city-motel-menu", 700)) OpenMenu(3, CityPlaces.Find("motel"), now);
			}
		}

		if (!CityPlaces.ForeignScript && fibUp && !blocked)
		{
			float ex = pos.X - CityPlaces.FibExit.X, ey = pos.Y - CityPlaces.FibExit.Y;
			if (ex * ex + ey * ey <= 1.6f * 1.6f && Math.Abs(pos.Z - CityPlaces.FibExit.Z) < 2.5f)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Выйти из офиса FIB");
				if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("city-fib-out", 1500)) FibLeave(me);
			}
		}
	}

	private void OpenMenu(int kind, CityPlaces.Spot sp, int now)
	{
		menu = kind;
		menuSpot = sp;
		menuAt = now;
		cancelPrev = true;
		for (int i = 0; i < keyPrev.Length; i++) keyPrev[i] = true;
	}

	private bool Edge(Keys a, Keys b, int i)
	{
		bool down = Game.IsKeyPressed(a) || Game.IsKeyPressed(b);
		bool fresh = down && !keyPrev[i];
		keyPrev[i] = down;
		return fresh;
	}

	private void MenuTick(PlayerState st, Ped me, int now)
	{
		Game.DisableControlThisFrame(Control.Phone);
		Game.DisableControlThisFrame(Control.Attack);
		Game.DisableControlThisFrame(Control.Aim);
		Game.DisableControlThisFrame(Control.Context);
		Game.DisableControlThisFrame(Control.FrontendPause);
		Game.DisableControlThisFrame(Control.FrontendPauseAlternate);
		if (now - menuAt > 90000 || me.IsInVehicle()) { menu = 0; return; }
		bool cancel = Game.IsKeyPressed(Keys.RButton) || Game.IsKeyPressed(Keys.Back) || Game.IsControlJustPressed(Control.FrontendCancel);
		bool cancelFresh = cancel && !cancelPrev;
		cancelPrev = cancel;
		if (cancelFresh) { menu = 0; return; }
		CityPlaces.Spot sp = menuSpot;
		if (sp == null) { menu = 0; return; }

		if (menu == 1)
		{
			if (CityPlaces.Owned(sp.Id)) { menu = 0; return; }
			float dx = me.Position.X - sp.Circle.X, dy = me.Position.Y - sp.Circle.Y;
			if (dx * dx + dy * dy > 3.5f * 3.5f) { menu = 0; return; }
			long bank = st.Bank;
			string rule = sp.Id == "bahama" ? CityPlaces.GangRule(sp.Anchor) : null;
			GssiHint.Menu("ПРОДАЁТСЯ~n~" + sp.Name + "~n~" + sp.Desc.Replace("~", "") + "~n~Цена: " + CityPlaces.Money(sp.Price) + "~n~Ваши деньги: " + CityPlaces.Money(bank)
				+ (bank < sp.Price ? " ~r~(не хватает)~s~" : "") + (rule != null ? "~n~~r~" + rule.Replace("~", "") + "~s~" : "") + "~n~Enter — купить, Backspace — отмена");
			if (!Game.IsControlJustPressed(Control.FrontendAccept) || !ClickGuard.Allow("city-buy-" + sp.Id, 2000)) return;
			string err = CityPlaces.Buy(st, sp);
			if (err == null)
			{
				menu = 0;
				GssiNotify.Purchase("~g~Куплено: " + sp.Name + "~s~. Списано " + CityPlaces.Money(sp.Price));
				nextBlips = 0;
			}
			else GssiNotify.Purchase("~r~" + err);
			return;
		}

		if (menu == 2)
		{
			long safe = BusinessBank.SafeOf(CityPlaces.BahamaBizId);
			string owner = CityPlaces.DistrictOwner(sp.Anchor);
			string roof;
			if (owner == null) roof = "банды выключены — крыша своя";
			else
			{
				string mine = null; try { mine = GangLink.MyGang(); } catch { }
				if (owner == "") roof = "район ничей — крыши нет";
				else if (!string.IsNullOrEmpty(mine) && owner == mine) roof = "район вашей банды: +15% к выручке";
				else { string nm = owner; try { nm = GangLink.GangName(owner); } catch { } roof = "крыша банды «" + nm + "»: −25% выручки"; }
			}
			GssiHint.Menu("BAHAMA MAMAS — ВАШ КЛУБ~n~Выручка: около " + CityPlaces.Money(sp.Daily) + " в игровой день, идёт в банк бизнеса~n~В сейфе клуба сейчас: " + CityPlaces.Money(safe)
				+ "~n~Крыша: " + roof + "~n~~c~ПКМ / Backspace — закрыть");
			return;
		}

		if (menu == 5 || menu == 6)
		{
			if (!(menuSpot != null && menuSpot.Id == "ranch" ? ranchInside : solInside)) { menu = 0; return; }
			SolomonMenu(st, me);
			return;
		}

		if (menu == 3)
		{
			if (!inMotel) { menu = 0; return; }
			GssiHint.Menu("МОЯ КОМНАТА (МОТЕЛЬ)~n~1 — Лечь спать (8 часов, здоровье, сохранение)~n~2 — Выйти наружу~n~~c~ПКМ / Backspace — закрыть");
			if (Edge(Keys.D1, Keys.NumPad1, 0)) { menu = 0; Sleep(me); return; }
			if (Edge(Keys.D2, Keys.NumPad2, 1)) { menu = 0; MotelLeave(me); return; }
		}
	}

	private void MotelEnter(Ped me, CityPlaces.Spot sp)
	{
		fadeBusy = true;
		try
		{
			Vector3 back = me.Position;
			float hdg = me.Heading;
			Vector3[] arrive =
			{
				MotelProbe, MotelProbe + new Vector3(1.2f, 0f, 0f), MotelProbe + new Vector3(-1.2f, 0f, 0f), MotelProbe + new Vector3(0f, 1.2f, 0f), MotelProbe + new Vector3(0f, -1.2f, 0f)
			};
			if (EnterInterior(me, "motel room", MotelProbe, arrive, -1f, out Vector3 placed))
			{
				motelBack = back; motelBackHeading = (hdg + 180f) % 360f; motelBackSet = true; motelPlaced = placed;
				GssiLog.Write("city places: motel room entered at " + placed);
			}
			else GTA.UI.Screen.ShowSubtitle("Не удалось войти.", 2200);
		}
		catch (Exception ex) { Err("motel enter", ex); }
		finally { fadeBusy = false; coolUntil = Game.GameTime + 1500; }
	}

	private void MotelLeave(Ped me)
	{
		fadeBusy = true;
		bool faded = false, ok = false;
		Vector3 here = me.Position;
		try
		{
			CityPlaces.Spot sp = CityPlaces.Find("motel");
			Vector3 to = motelBackSet ? motelBack : (sp != null && sp.Grounded ? sp.Circle + new Vector3(0f, 0f, 0.2f) : Vector3.Zero);
			if (to == Vector3.Zero) { GTA.UI.Screen.ShowSubtitle("Выход не удался.", 2200); return; }
			GTA.UI.Screen.FadeOut(450);
			faded = true;
			Script.Wait(500);
			me.IsPositionFrozen = true;
			if (!BusinessKit.MoveSafe(me, to, motelBackSet ? motelBackHeading : -1f, false))
			{
				GssiLog.Write("city places: motel exit failed (player stays inside)");
				me.PositionNoOffset = here;
				return;
			}
			ok = true;
			motelPlaced = Vector3.Zero;
			GssiLog.Write("city places: motel room exited to " + to);
		}
		catch (Exception ex) { Err("motel leave", ex); }
		finally
		{
			me.IsPositionFrozen = false;
			if (faded) { Script.Wait(250); GTA.UI.Screen.FadeIn(500); }
			if (!ok) GTA.UI.Screen.ShowSubtitle("Выход не удался.", 2200);
			fadeBusy = false;
			coolUntil = Game.GameTime + 1500;
		}
	}

	private void Sleep(Ped me)
	{
		fadeBusy = true;
		try
		{
			Game.Player.CanControlCharacter = false;
			Function.Call(Hash.DO_SCREEN_FADE_OUT, 800);
			int t = Game.GameTime;
			while (!Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT) && Game.GameTime - t < 3000) Script.Wait(50);
			PropActions.SleepCore(me);
			Script.Wait(1500);
			Function.Call(Hash.DO_SCREEN_FADE_IN, 800);
			t = Game.GameTime;
			while (!Function.Call<bool>(Hash.IS_SCREEN_FADED_IN) && Game.GameTime - t < 3000) Script.Wait(50);
			GTA.UI.Notification.PostTicker("~g~Мотель:~s~ выспались, прошло 8 часов, мод сохранён", false);
			GssiLog.Write("city places: motel sleep");
		}
		finally
		{
			Game.Player.CanControlCharacter = true;
			fadeBusy = false;
			coolUntil = Game.GameTime + 1000;
		}
	}

	internal static bool EnterInterior(Ped me, string name, Vector3 probe, Vector3[] arrive, float heading, out Vector3 placed)
	{
		placed = Vector3.Zero;
		Vector3 here = me.Position;
		float hdg = me.Heading;
		bool faded = false, focused = false;
		try
		{
			BusinessKit.LastAction = "city places in " + name;
			BusinessKit.LastActionAt = Game.GameTime;
			GTA.UI.Screen.FadeOut(450);
			faded = true;
			Script.Wait(500);
			me.IsPositionFrozen = true;
			int id = InteriorAt(probe);
			if (id == 0)
			{
				Function.Call(Hash.SET_FOCUS_POS_AND_VEL, probe.X, probe.Y, probe.Z, 0f, 0f, 0f);
				focused = true;
				int until = Game.GameTime + 5000;
				while (id == 0 && Game.GameTime < until) { Script.Wait(120); id = InteriorAt(probe); }
			}
			if (id == 0) { GssiLog.Write("city places: " + name + " - interior not found, player stays"); return false; }
			BusinessKit.EnableOnce(id, probe);
			if (!focused) { Function.Call(Hash.SET_FOCUS_POS_AND_VEL, probe.X, probe.Y, probe.Z, 0f, 0f, 0f); focused = true; }
			int until2 = Game.GameTime + 8000;
			while (!Function.Call<bool>(Hash.IS_INTERIOR_READY, id) && Game.GameTime < until2) { Script.Wait(120); BusinessKit.EnableOnce(id, probe); }
			if (!Function.Call<bool>(Hash.IS_INTERIOR_READY, id)) { GssiLog.Write("city places: " + name + " - interior " + id + " not ready, player stays"); return false; }

			bool moved = false;
			Vector3 floor = Vector3.Zero;
			foreach (Vector3 c in arrive)
			{
				if (!moved)
				{
					if (!BusinessKit.MoveSafe(me, c, heading, false)) { GssiLog.Write("city places: " + name + " - move failed (player returned)"); return false; }
					moved = true;
				}
				else me.PositionNoOffset = c;
				floor = FloorAt(c, id);
				if (floor != Vector3.Zero) break;
			}
			if (floor == Vector3.Zero)
			{
				me.PositionNoOffset = here;
				me.Heading = hdg;
				GssiLog.Write("city places: " + name + " - no floor found inside, player returned");
				return false;
			}
			me.PositionNoOffset = floor;
			placed = floor;
			GssiLog.Write("city places: " + name + " entered (interior " + id + ", at " + floor + ")");
			return true;
		}
		catch (Exception ex) { GssiLog.Write("city places: enter " + name + " " + ex.Message); return false; }
		finally
		{
			me.IsPositionFrozen = false;
			if (focused) Function.Call(Hash.CLEAR_FOCUS);
			if (faded) { Script.Wait(250); GTA.UI.Screen.FadeIn(500); }
		}
	}

	private static int InteriorAt(Vector3 p)
	{
		int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, p.X, p.Y, p.Z);
		if (id != 0 && !Function.Call<bool>(Hash.IS_VALID_INTERIOR, id)) id = 0;
		return id;
	}

	private static Vector3 FloorAt(Vector3 c, int id)
	{
		int until = Game.GameTime + 1500;
		while (Game.GameTime < until)
		{
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, c.X, c.Y, c.Z);
			if (Ground(c.X, c.Y, c.Z + 1.0f, out float gz))
			{
				if (Math.Abs(gz - c.Z) <= 4.0f && Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, c.X, c.Y, gz + 0.8f) == id)
					return new Vector3(c.X, c.Y, gz + 0.15f);
				return Vector3.Zero;
			}
			Script.Wait(100);
		}
		return Vector3.Zero;
	}

	private void FibTick(Ped me, Vector3 pos, int myInt, int now)
	{
		bool near = pos.DistanceTo2D(CityPlaces.FibArrive) < 70f && Math.Abs(pos.Z - 58f) < 14f;
		int id = near && myInt != 0 ? InteriorAt(CityPlaces.FibProbe) : 0;
		bool inside = id != 0 && id == myInt;
		if (inside)
		{
			fibLeftAt = 0;
			if (!fibUp && !fibNoSpots && now >= nextFib && Function.Call<bool>(Hash.IS_INTERIOR_READY, id) && Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me.Handle))
			{
				nextFib = now + 20000;
				SpawnFib(id, pos);
			}
			return;
		}
		if (fibUp)
		{
			if (fibLeftAt == 0) fibLeftAt = now;
			else if (now - fibLeftAt > 15000) DespawnFib();
		}
		else fibNoSpots = false;
	}

	private void SpawnFib(int id, Vector3 playerPos)
	{
		Vector3 hall = CityPlaces.FibExit;
		string[] models = { "s_m_m_fibsec_01", "s_m_m_fibsec_01", "s_m_m_ciasec_01" };
		var spots = new List<Vector3>();

		for (float x = 138.5f; x <= 158f; x += 3f)
		{
			for (float y = -757.5f; y <= -748.5f; y += 3f)
			{
				if (spots.Count >= models.Length) break;
				if (!Ground(x, y, 60.8f, out float gz)) continue;
				if (Math.Abs(gz - hall.Z) > 0.7f) continue;
				if (Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, x, y, gz + 0.8f) != id) continue;
				Vector3 eyeA = new Vector3(hall.X, hall.Y, hall.Z + 1.3f), eyeB = new Vector3(x, y, gz + 1.3f);
				Vector3 dir = eyeB - eyeA;
				float len = dir.Length();
				if (len < 3f || len > 22f) continue;
				dir.Normalize();
				if (World.Raycast(eyeA, dir, len - 0.3f, IntersectFlags.Map).DidHit) continue;
				if (World.Raycast(new Vector3(x, y, gz + 0.5f), new Vector3(0f, 0f, 1f), 1.8f, IntersectFlags.Map).DidHit) continue;
				if (spots.Any(s => s.DistanceTo2D(new Vector3(x, y, gz)) < 4.5f)) continue;
				spots.Add(new Vector3(x, y, gz));
			}
		}
		if (spots.Count == 0)
		{
			fibNoSpots = true;
			LogOnce("fib.nospots", "офис FIB: подходящих точек для агентов не нашли — агентов нет");
			return;
		}
		for (int i = 0; i < spots.Count; i++)
		{
			float h = (float)(Math.Atan2(-(hall.X - spots[i].X), hall.Y - spots[i].Y) * 180.0 / Math.PI);
			Ped p = MakePed(models[i], new Vector3(spots[i].X, spots[i].Y, spots[i].Z + 1.0f), h, "cop", WeaponHash.CombatPistol);
			if (p == null) continue;
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, p, "WORLD_HUMAN_GUARD_STAND", 0, true);
			fibPeds.Add(p);
		}
		fibUp = fibPeds.Count > 0;
		GssiLog.Write("city places: штаб FIB — агентов в офисе " + fibPeds.Count + " (пост государства «" + CityPlaces.Posts[2].Name + "»)");
	}

	private void DespawnFib()
	{
		foreach (Ped p in fibPeds) { try { if (p != null && p.Exists()) { p.IsPersistent = false; p.Delete(); } } catch { } }
		fibPeds.Clear();
		fibUp = false;
		fibLeftAt = 0;
	}

	private void FibLeave(Ped me)
	{
		fadeBusy = true;
		try
		{
			GTA.UI.Screen.FadeOut(450);
			Script.Wait(500);
			me.IsPositionFrozen = true;
			Vector3 to = new Vector3(129.47f, -762.82f, 45.75f);
			if (!BusinessKit.MoveSafe(me, to, 81f, false)) GssiLog.Write("city places: fib exit failed (player stays)");
			else GssiLog.Write("city places: fib office exited");
		}
		catch (Exception ex) { Err("fib leave", ex); }
		finally
		{
			me.IsPositionFrozen = false;
			Script.Wait(250);
			GTA.UI.Screen.FadeIn(500);
			fadeBusy = false;
			coolUntil = Game.GameTime + 1500;
		}
	}

	private void PostsTick(Ped me, Vector3 pos, int myInt, int now)
	{
		foreach (CityPlaces.Post p in CityPlaces.Posts)
		{
			if (p.Kind == "fib") continue;
			if (!lives.TryGetValue(p.Id, out Live l)) { l = new Live { P = p }; lives[p.Id] = l; }
			float d = pos.DistanceTo2D(p.Pos);
			if (!l.Up)
			{
				if (d <= 110f && myInt == 0 && Math.Abs(pos.Z - p.Pos.Z) < 40f && now >= l.Next) Spawn(l, now);
				continue;
			}
			if (d > 190f) { Despawn(l); l.Next = now + 5000; continue; }

			if (p.Kind == "gang" && now >= l.OwnerCheck)
			{
				l.OwnerCheck = now + 15000;
				if (GangOwner(p) != l.Owner) { Despawn(l); l.Next = now + 1000; }
			}
		}
	}

	private static string GangOwner(CityPlaces.Post p)
	{
		string o = CityPlaces.DistrictOwner(p.Pos);
		return o ?? "lost";
	}

	private void Spawn(Live l, int now)
	{
		l.Next = now + 15000;
		try
		{
			CityPlaces.Post p = l.P;
			if (p.Kind == "police" || p.Kind == "sheriff") SpawnState(l);
			else if (p.Kind == "gang") SpawnGang(l);
		}
		catch (Exception ex) { Err("spawn " + l.P.Id, ex); }
	}

	private void Despawn(Live l)
	{
		foreach (Ped p in l.Peds)
		{
			try { if (p != null && p.Exists()) { Blip b = p.AttachedBlip; if (b != null && b.Exists()) b.Delete(); p.IsPersistent = false; p.Delete(); } } catch { }
		}
		foreach (Vehicle v in l.Cars) { try { if (v != null && v.Exists() && !Occupied(v)) { v.IsPersistent = false; v.Delete(); } } catch { } }
		l.Peds.Clear();
		l.Cars.Clear();
		l.Up = false;
		l.Owner = null;
	}

	private static Vector3 Outward(Vector3 door)
	{
		Vector3 street = World.GetNextPositionOnStreet(door);
		Vector3 o = street - door; o.Z = 0f;
		if (o.Length() < 0.5f) o = new Vector3(0f, 1f, 0f);
		o.Normalize();
		return o;
	}

	private static Vector3 StandPoint(Vector3 want, float refZ)
	{
		if (!Ground(want.X, want.Y, refZ + 2.0f, out float gz)) return Vector3.Zero;
		if (gz < refZ - 2.5f || gz > refZ + 1.5f) return Vector3.Zero;
		if (Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, want.X, want.Y, gz + 1f) != 0) return Vector3.Zero;
		return new Vector3(want.X, want.Y, gz);
	}

	private void SpawnState(Live l)
	{
		CityPlaces.Post p = l.P;
		bool sheriff = p.Kind == "sheriff";
		string model = sheriff ? "s_m_y_sheriff_01" : "s_m_y_cop_01";
		Vector3 outw = Outward(p.Pos);
		Vector3 side = new Vector3(-outw.Y, outw.X, 0f);
		float heading = (float)(Math.Atan2(-outw.X, outw.Y) * 180.0 / Math.PI);
		float[] ks = { -1.8f, 1.8f };
		foreach (float k in ks)
		{
			Vector3 sp = StandPoint(p.Pos + outw * 1.8f + side * k, p.Pos.Z);
			if (sp == Vector3.Zero) sp = StandPoint(p.Pos + outw * 3.2f + side * k, p.Pos.Z);
			if (sp == Vector3.Zero) continue;
			Ped g = MakePed(model, new Vector3(sp.X, sp.Y, sp.Z + 1.0f), heading, "cop", WeaponHash.CombatPistol);
			if (g == null) continue;
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, g, "WORLD_HUMAN_GUARD_STAND", 0, true);
			l.Peds.Add(g);
		}

		Vector3 pp = StandPoint(p.Pos + outw * 5.0f, p.Pos.Z);
		if (pp != Vector3.Zero)
		{
			Ped w = MakePed(model, new Vector3(pp.X, pp.Y, pp.Z + 1.0f), heading, "cop", WeaponHash.CombatPistol);
			if (w != null)
			{
				Function.Call(Hash.TASK_WANDER_IN_AREA, w, p.Pos.X, p.Pos.Y, p.Pos.Z, 16f, 3f, 8f);
				l.Peds.Add(w);
			}
		}
		l.Up = l.Peds.Count > 0;
		string zone = "";
		try { zone = World.GetZoneLocalizedName(p.Pos); } catch { }
		string own = CityPlaces.DistrictOwner(p.Pos);
		GssiLog.Write("city places: пост государства «" + p.Name + "» — людей " + l.Peds.Count + ", район " + zone + ", банда района " + (own == null ? "(банды выключены)" : own == "" ? "(ничей — государство)" : own));
	}

	private void SpawnGang(Live l)
	{
		CityPlaces.Post p = l.P;
		string owner = GangOwner(p);
		l.Owner = owner;
		if (owner == "") { LogOnce("gang.none." + p.Id, "база «" + p.Name + "»: район ничей — бойцов нет"); l.Up = true; return; }
		string mine = null; try { mine = GangLink.MyGang(); } catch { }
		bool isMine = !string.IsNullOrEmpty(mine) && owner == mine;
		GSSI.Gangs.Gang g = null;
		try { g = GSSI.Gangs.GangWar.Current?.S?.Find(owner); } catch { }
		var skins = new List<string>();
		if (g != null && g.Skins != null) skins.AddRange(g.Skins);
		if (skins.Count == 0 && owner == "lost") skins.AddRange(new[] { "g_m_y_lost_01", "g_m_y_lost_02", "g_m_y_lost_03" });
		skins = skins.Where(s => new Model(s).IsInCdImage).ToList();
		if (skins.Count == 0) { LogOnce("gang.noskins." + owner, "база «" + p.Name + "»: у банды " + owner + " нет моделей — бойцов нет"); l.Up = true; return; }

		Vector3 outw = Outward(p.Pos);
		Vector3 side = new Vector3(-outw.Y, outw.X, 0f);
		float heading = (float)(Math.Atan2(-outw.X, outw.Y) * 180.0 / Math.PI);
		var rnd = new Random();
		float[] ks = { -2.6f, 0.4f, 3.0f };
		for (int i = 0; i < ks.Length; i++)
		{
			Vector3 sp = StandPoint(p.Pos + outw * 2.6f + side * ks[i], p.Pos.Z);
			if (sp == Vector3.Zero) sp = StandPoint(p.Pos + outw * 4.0f + side * ks[i], p.Pos.Z);
			if (sp == Vector3.Zero) continue;
			Ped f = MakePed(skins[rnd.Next(skins.Count)], new Vector3(sp.X, sp.Y, sp.Z + 1.0f), heading + 180f, isMine ? "mine" : "gang", WeaponHash.MicroSMG);
			if (f == null) continue;
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, f, i == 1 ? "WORLD_HUMAN_SMOKING" : "WORLD_HUMAN_STAND_IMPATIENT", 0, true);
			if (isMine)
			{
				try { Blip b = f.AddBlip(); b.Sprite = BlipSprite.Standard; b.Scale = 0.6f; b.Name = "Моя банда"; OwnBlip.People(b); } catch { }
			}
			l.Peds.Add(f);
		}

		if (owner == "lost")
		{
			string[] bikes = { "daemon", "hexer" };
			float[] bk = { -4.2f, 4.6f };
			for (int i = 0; i < bikes.Length; i++)
			{
				Vector3 sp = StandPoint(p.Pos + outw * 3.6f + side * bk[i], p.Pos.Z);
				if (sp == Vector3.Zero) continue;
				Model m = new Model(bikes[i]);
				if (!m.IsInCdImage || !m.Request(3000)) continue;
				Vehicle v = World.CreateVehicle(m, new Vector3(sp.X, sp.Y, sp.Z + 0.4f), heading + 90f);
				m.MarkAsNoLongerNeeded();
				if (v == null || !v.Exists()) continue;
				v.IsPersistent = true;
				Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v, 5.0f);
				v.LockStatus = VehicleLockStatus.Locked;
				l.Cars.Add(v);
			}
		}
		l.Up = true;
		GssiLog.Write("city places: база «" + p.Name + "» — хозяин района " + owner + (isMine ? " (ваша банда)" : "") + ", бойцов " + l.Peds.Count + ", мотоциклов " + l.Cars.Count);
	}

	private Ped MakePed(string modelName, Vector3 pos, float heading, string kind, WeaponHash weapon)
	{
		Model m = new Model(modelName);
		if (!m.IsInCdImage || !m.Request(2500)) return null;
		Ped ped = World.CreatePed(m, pos, heading);
		m.MarkAsNoLongerNeeded();
		if (ped == null || !ped.Exists()) return null;
		ped.IsPersistent = true;
		ped.Weapons.Give(weapon, 150, true, true);
		if (kind == "cop")
		{

			if (!copSet)
			{
				copGroup = World.AddRelationshipGroup("GSSI_STATECOP");
				copGroup.SetRelationshipBetweenGroups(Game.Player.Character.RelationshipGroup, Relationship.Respect, true);
				try { copGroup.SetRelationshipBetweenGroups(new RelationshipGroup(Game.GenerateHash("COP")), Relationship.Companion, true); } catch { }
				copSet = true;
			}
			ped.RelationshipGroup = copGroup;
			ped.BlockPermanentEvents = true;
			Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 0, false);
			ped.Armor = 50;
		}
		else if (kind == "mine")
		{
			ped.RelationshipGroup = Game.Player.Character.RelationshipGroup;
			ped.Armor = 50;
		}
		else
		{
			if (!neutralSet)
			{
				neutralGroup = World.AddRelationshipGroup("GSSI_CITYGANG");
				neutralGroup.SetRelationshipBetweenGroups(Game.Player.Character.RelationshipGroup, Relationship.Neutral, true);
				neutralSet = true;
			}
			ped.RelationshipGroup = neutralGroup;
			ped.Armor = 25;
		}
		Function.Call(Hash.SET_PED_COMBAT_ABILITY, ped, 1);
		return ped;
	}

	private void GarageFast(Ped me, Vector3 pos, int now)
	{
		if (CityPlaces.ForeignGarage || !CityPlaces.Owned("highlife")) return;
		if (me.IsInCombat || me.IsRagdoll || me.IsFalling || now < coolUntil || GssiHint.ModWindowOpen) return;
		Vehicle veh = null;
		if (me.IsInVehicle()) { veh = me.CurrentVehicle; if (veh == null || !veh.Exists() || veh.Driver != me) return; }
		bool near = pos.DistanceTo2D(GarCarIn) < 12f && Math.Abs(pos.Z - GarCarIn.Z) < 6f;
		bool nearFoot = pos.DistanceTo2D(GarFootIn) < 3f && Math.Abs(pos.Z - GarFootIn.Z) < 3f;
		if (!garageInside && (near || nearFoot))
		{
			if (pos.DistanceTo2D(GarCarIn) < 4.5f)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Гараж High Life: " + (veh != null ? "въехать" : "войти"));
				if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("city-gar-in", 1500)) GarageGo(me, veh, new Vector3(288.10f, -1063.03f, -99.36f), 75f, true);
			}
			else if (nearFoot)
			{
				if (veh != null) { GssiHint.Frame("Гараж High Life: на машине — через ворота."); return; }
				GssiHint.Frame("~INPUT_CONTEXT~ Гараж High Life: войти (лифт)");
				if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("city-gar-in", 1500)) GarageGo(me, null, new Vector3(242f, -1052.66f, -99f), 355f, true);
			}
			return;
		}
		if (garageInside)
		{
			if (pos.DistanceTo2D(GarCarOut) < 4.5f && Math.Abs(pos.Z - GarCarOut.Z) < 3f)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Выехать из гаража High Life");
				if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("city-gar-out", 1500)) GarageGo(me, veh, new Vector3(-803.44f, 360.3f, 87.67f), 0f, false);
			}
			else if (pos.DistanceTo2D(GarFootOut) < 1.4f && Math.Abs(pos.Z - GarFootOut.Z) < 3f)
			{
				if (veh != null) { GssiHint.Frame("Лифт: на машине — через ворота."); return; }
				GssiHint.Frame("~INPUT_CONTEXT~ Подняться наверх (лифт)");
				if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("city-gar-out", 1500)) GarageGo(me, null, new Vector3(-794.51f, 354.37f, 87.88f), 1.3f, false);
			}
		}
	}

	private void GarageGo(Ped me, Vehicle veh, Vector3 dest, float heading, bool into)
	{
		fadeBusy = true;
		bool faded = false, focused = false, ok = false;
		Entity mover = veh != null ? (Entity)veh : me;
		try
		{
			BusinessKit.LastAction = "city places garage " + (into ? "in" : "out");
			BusinessKit.LastActionAt = Game.GameTime;
			GTA.UI.Screen.FadeOut(450);
			faded = true;
			Script.Wait(500);
			mover.IsPositionFrozen = true;
			Function.Call(Hash.SET_FOCUS_POS_AND_VEL, dest.X, dest.Y, dest.Z, 0f, 0f, 0f);
			focused = true;
			if (into)
			{
				int id = InteriorAt(GarageProbe);
				int until = Game.GameTime + 5000;
				while (id == 0 && Game.GameTime < until) { Script.Wait(120); id = InteriorAt(GarageProbe); }
				if (id == 0) { GssiLog.Write("city places: garage interior not found, player stays"); return; }
				BusinessKit.EnableOnce(id, GarageProbe);
				int until2 = Game.GameTime + 8000;
				while (!Function.Call<bool>(Hash.IS_INTERIOR_READY, id) && Game.GameTime < until2) { Script.Wait(120); BusinessKit.EnableOnce(id, GarageProbe); }
				if (!Function.Call<bool>(Hash.IS_INTERIOR_READY, id)) { GssiLog.Write("city places: garage interior " + id + " not ready, player stays"); return; }
			}
			float gz = 0f;
			bool col = false;
			int until3 = Game.GameTime + 5000;
			while (Game.GameTime < until3)
			{
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, dest.X, dest.Y, dest.Z);
				if (Ground(dest.X, dest.Y, dest.Z + 1.5f, out gz) && Math.Abs(gz - dest.Z) < 4f) { col = true; break; }
				Script.Wait(100);
			}
			if (!col) { GssiLog.Write("city places: garage " + (into ? "in" : "out") + " no floor, player stays"); return; }
			if (veh != null)
			{
				veh.PositionNoOffset = new Vector3(dest.X, dest.Y, gz + 0.5f);
				veh.Heading = heading;
				veh.PlaceOnGround();
			}
			else
			{
				me.PositionNoOffset = new Vector3(dest.X, dest.Y, gz + 0.15f);
				me.Heading = heading;
			}
			GameplayCamera.RelativeHeading = 0f;
			ok = true;
			GssiLog.Write("city places: garage " + (into ? "entered" : "left") + (veh != null ? " by car" : " on foot") + " at " + dest);
		}
		catch (Exception ex) { Err("garage go", ex); }
		finally
		{
			mover.IsPositionFrozen = false;
			if (focused) Function.Call(Hash.CLEAR_FOCUS);
			if (faded) { Script.Wait(250); GTA.UI.Screen.FadeIn(500); }
			if (!ok) GTA.UI.Screen.ShowSubtitle("Не удалось.", 2200);
			fadeBusy = false;
			coolUntil = Game.GameTime + 1500;
		}
	}

	private static readonly Vector3 RanchHouse = new Vector3(1399.973f, 1148.7559f, 113.3336f);
	private bool ranchInside, ranchUp, ranchQueued;
	private int ranchTickNext, ranchHomeNext, ranchPreNext;
	private readonly List<Ped> ranchWorkers = new List<Ped>(), ranchGuards = new List<Ped>(), ranchAnimals = new List<Ped>(), ranchPre = new List<Ped>();
	private readonly List<Vehicle> ranchCars = new List<Vehicle>();
	private readonly Dictionary<int, Vector3> ranchHome = new Dictionary<int, Vector3>();
	private readonly List<RanchItem> ranchQueue = new List<RanchItem>();
	private readonly List<Vector3> ranchTaken = new List<Vector3>();
	private int ranchPens;
	private readonly Dictionary<int, string> ranchKind = new Dictionary<int, string>();
	private const string RanchLostKey = CityPlaces.Pfx + "ranch.lost";

	internal static readonly string[] HerdTypes = { "cow", "pig", "hen" };
	internal static readonly int[] HerdFull = { 18, 24, 7 };
	internal static readonly long[] HerdPay = { 300L, 150L, 60L };
	internal const long RanchBasePay = 1000L;

	internal static int LostCount(PlayerState st, string type, bool purge)
	{
		int n = 0;
		try
		{
			if (!st.Data.TryGetValue(RanchLostKey, out string raw) || string.IsNullOrEmpty(raw)) return 0;
			int today = BusinessBank.DayNo;
			var keep = new List<string>();
			foreach (string e in raw.Split(','))
			{
				string[] f = e.Split(':');
				if (f.Length != 2 || !int.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int day)) continue;
				if (today - day >= 2) continue;
				keep.Add(e);
				if (f[0] == type) n++;
			}
			if (purge) { string nr = string.Join(",", keep); if (nr != raw) { if (nr.Length == 0) st.Data.Remove(RanchLostKey); else st.Data[RanchLostKey] = nr; } }
		}
		catch { }
		return n;
	}

	internal static int HerdNow(PlayerState st, int i) => Math.Max(0, HerdFull[i] - LostCount(st, HerdTypes[i], false));
	internal static string HerdReport(PlayerState st)
	{
		string[] ru = { "Коровы", "Свиньи", "Куры" };
		string t = "";
		for (int i = 0; i < 3; i++) { int n = HerdNow(st, i); t += ru[i] + " " + n + "/" + HerdFull[i] + " — " + CityPlaces.Money(n * HerdPay[i]) + "/день~n~"; }
		return t;
	}
	private readonly Dictionary<int, float> ranchHomeR = new Dictionary<int, float>();

	private sealed class RanchItem
	{
		public string Kind, Model, Scenario, Pen;
		public float X, Y, Z, H, PenX, PenY, Radius;
		public int Tries;
	}

	private static readonly float[][] PigPoints =
	{
		new[] { 1405.6f, 1093.3f, -1.67f }, new[] { 1399.3f, 1095.2f, -0.18f }, new[] { 1403.0f, 1100.1f, -0.18f }, new[] { 1402.9f, 1089.6f, 3.02f },
		new[] { 1396.0f, 1099.6f, -0.18f }, new[] { 1419.4f, 1094.0f, 0.89f }, new[] { 1412.9f, 1094.2f, 1.20f }, new[] { 1423.1f, 1100.8f, -1.51f },
		new[] { 1422.7f, 1090.5f, 2.42f }, new[] { 1395.9f, 1089.3f, 2.48f }, new[] { 1416.4f, 1102.9f, -0.36f }, new[] { 1415.9f, 1092.6f, -0.36f }
	};
	private static readonly object[][] WorkerPoints =
	{

		new object[] { "s_m_m_gardener_01", "WORLD_HUMAN_GARDENER_PLANT", 1383.4f, 1127.8f, 113.3f, -2.39f },
		new object[] { "a_m_m_farmer_01", "WORLD_HUMAN_GARDENER_PLANT", 1388.6f, 1123.2f, 113.8f, 0.04f },
		new object[] { "a_m_m_farmer_01", "WORLD_HUMAN_CLIPBOARD", 1426.2f, 1092.9f, 113.3f, 1.28f },
		new object[] { "a_m_m_hillbilly_01", "WORLD_HUMAN_HAMMERING", 1458.1f, 1088.3f, 113.3f, -1.54f },
		new object[] { "a_m_m_hillbilly_02", "WORLD_HUMAN_HAMMERING", 1465.8f, 1159.6f, 113.3f, 3.12f },
		new object[] { "s_m_m_gardener_01", "WORLD_HUMAN_GARDENER_LEAF_BLOWER", 1369.0f, 1162.0f, 112.8f, 1.64f },
		new object[] { "s_m_m_gardener_01", "WORLD_HUMAN_GARDENER_LEAF_BLOWER", 1398.3f, 1181.8f, 113.3f, -1.37f },
		new object[] { "a_m_m_hillbilly_01", "WORLD_HUMAN_SMOKING", 1447.6f, 1159.8f, 113.3f, 0.73f }
	};
	private static readonly float[][] GuardPoints =
	{
		new[] { 1382.7f, 1146.7f, 113.3f, 1.55f },
		new[] { 1392.5f, 1154.7f, 113.4f, 1.27f },
		new[] { 1415.3f, 1164.0f, 113.3f, -2.06f }
	};

	private static string RanchFile => Path.Combine(Path.GetDirectoryName(typeof(CityPlaces).Assembly.Location), "GssiLife", "ranch-spots.txt");

	private bool Img(string m) { try { return new Model(m).IsInCdImage; } catch { return false; } }

	private void RanchTick(Ped me, Vector3 pos, int myInt, int now)
	{

		if (CityPlaces.IsOff("ranch")) { if (ranchUp || ranchPre.Count > 0 || ranchQueued) RanchDespawn("ранчо выключено"); return; }
		Vector3 hc = CityPlaces.RanchCentre;
		float d = pos.DistanceTo2D(hc);
		ranchInside = false;
		if (d < 90f && myInt != 0)
		{
			int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS_WITH_TYPE, RanchHouse.X, RanchHouse.Y, RanchHouse.Z, "v_ranch");
			ranchInside = id != 0 && id == myInt;
		}
		bool owned = CityPlaces.Owned("ranch");
		if (d > 260f) { if (ranchUp || ranchPre.Count > 0 || ranchQueued) RanchDespawn("игрок ушёл"); return; }
		if (!owned)
		{
			if (ranchUp) RanchDespawn("не куплено");
			CityPlaces.Spot sp = CityPlaces.Find("ranch");
			if (sp.Grounded && d < 140f && myInt == 0 && ranchPre.Count == 0 && now >= ranchPreNext) { ranchPreNext = now + 20000; SpawnRanchPre(sp); }
			else if (ranchPre.Count > 0 && d > 200f) DespawnPre();
			return;
		}
		if (ranchPre.Count > 0) DespawnPre();
		if (d > 200f || myInt != 0) return;
		if (now < ranchTickNext) return;
		ranchTickNext = now + 700;
		if (now >= ranchFileNext)
		{
			ranchFileNext = now + 5000;
			DateTime st2 = File.Exists(RanchFile) ? File.GetLastWriteTimeUtc(RanchFile) : DateTime.MinValue;
			if (st2 != ranchFileStamp)
			{
				bool first = ranchFileStamp == default(DateTime) && !ranchQueued;
				ranchFileStamp = st2;
				if (!first) { RanchDespawn("ranch-spots.txt изменён — переставляю"); GssiLog.Write("city places: ранчо — ranch-spots.txt перечитан"); }
			}
		}
		Function.Call(Hash.REQUEST_COLLISION_AT_COORD, hc.X, hc.Y, hc.Z);
		if (!ranchQueued) { BuildRanchQueue(); ranchQueued = true; }
		int made = 0;
		for (int i = 0; i < ranchQueue.Count && made < 4; )
		{
			RanchItem it = ranchQueue[i];
			if (RanchSpawnOne(it)) { ranchQueue.RemoveAt(i); made++; }
			else if (++it.Tries > 40) { GssiLog.Write("city places: ранчо — не удалось поставить " + it.Kind + " у " + it.X.ToString("0.0", CultureInfo.InvariantCulture) + "," + it.Y.ToString("0.0", CultureInfo.InvariantCulture) + " (земля не загрузилась)"); ranchQueue.RemoveAt(i); }
			else i++;
		}
		if (ranchQueue.Count == 0 && !ranchUp)
		{
			ranchUp = true;
			GssiLog.Write("city places: ранчо — поставлено: рабочих " + ranchWorkers.Count + ", охраны " + ranchGuards.Count + ", животных " + ranchAnimals.Count + ", машин " + ranchCars.Count);
		}
		if (ranchUp) RanchKeep(now);
	}

	private void BuildRanchQueue()
	{
		ranchTaken.Clear(); ranchPens = 0;
		var fileItems = ReadRanchFile();
		bool fPig = fileItems.Exists(i => i.Kind == "pig" || i.Kind == "cow"), fWork = fileItems.Exists(i => i.Kind == "worker");

		var pts = new List<float[]>(PigPoints);
		pts.Sort((p1, p2) => p1[0].CompareTo(p2[0]));
		if (!fPig)
			for (int i = 0; i < pts.Count; i++)
			{
				float[] p = pts[i];
				if (i % 2 == 0 && Img("a_c_pig")) ranchQueue.AddRange(PenItems("pig", "a_c_pig", "секция под навесом", p[0], p[1], 113.3f, 2.2f, 4));
				else if (i % 2 == 1 && Img("a_c_cow")) ranchQueue.AddRange(PenItems("cow", "a_c_cow", "секция под навесом", p[0], p[1], 113.3f, 2.2f, 3));
			}

		if (!fileItems.Exists(i => i.Kind == "hen") && Img("a_c_hen")) ranchQueue.AddRange(PenItems("hen", "a_c_hen", "сарай кур", 1461.5f, 1137.5f, 113.3f, 3.2f, 7));
		foreach (object[] w in WorkerPoints)
			if (!fWork && Img((string)w[0])) ranchQueue.Add(new RanchItem { Kind = "worker", Model = (string)w[0], Scenario = (string)w[1], X = (float)w[2], Y = (float)w[3], Z = (float)w[4], H = (float)w[5] * 57.2958f });
		string gm = GuardModel();
		foreach (float[] g in GuardPoints)
			if (gm != null) ranchQueue.Add(new RanchItem { Kind = "guard", Model = gm, Scenario = "WORLD_HUMAN_GUARD_STAND", X = g[0], Y = g[1], Z = g[2], H = g[3] * 57.2958f });
		int fileN = fileItems.Count;
		ranchQueue.AddRange(fileItems);
		try
		{
			PlayerState st0 = GssiLifeScript.Instance?.StateForMenu;
			if (st0 != null)
				for (int t = 0; t < 3; t++)
				{
					int lost = LostCount(st0, HerdTypes[t], true);
					for (int k = ranchQueue.Count - 1; k >= 0 && lost > 0; k--)
						if (ranchQueue[k].Kind == HerdTypes[t]) { ranchQueue.RemoveAt(k); lost--; }
				}
		}
		catch { }
		GssiLog.Write("city places: ранчо — данные игры (scenario/stables.ymt): свинарник " + PigPoints.Length + " точек, рабочих мест " + WorkerPoints.Length + ", охраны " + GuardPoints.Length + "; из ranch-spots.txt " + fileN + (fileN == 0 ? " (файла нет или пуст: коров, кур и техники нет — в данных игры для них точек нет)" : "") + "; a_c_horse в игре: " + (Img("a_c_horse") ? "есть, но точек для лошадей нет" : "нет"));
	}

	private List<RanchItem> ReadRanchFile()
	{
		var res = new List<RanchItem>();
		try
		{
			if (!File.Exists(RanchFile)) return res;
			string[] ws = { "WORLD_HUMAN_JANITOR", "WORLD_HUMAN_CLIPBOARD", "WORLD_HUMAN_GARDENER_PLANT", "WORLD_HUMAN_HAMMERING", "WORLD_HUMAN_SMOKING" };
			string[] wm = { "a_m_m_farmer_01", "s_m_m_gardener_01", "a_m_m_hillbilly_01", "a_m_m_hillbilly_02" };
			int wi = 0;
			foreach (string line0 in File.ReadAllLines(RanchFile))
			{
				string line = line0.Trim();
				if (line.Length == 0 || line[0] == '#') continue;
				string[] f = line.Split(new[] { ' ', '\t', ';' }, StringSplitOptions.RemoveEmptyEntries);
				if (f.Length < 4) continue;
				if (!float.TryParse(f[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) || !float.TryParse(f[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float y) || !float.TryParse(f[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float z)) continue;
				float h = f.Length > 4 && float.TryParse(f[4], NumberStyles.Float, CultureInfo.InvariantCulture, out float hh) ? hh : 0f;
				string k = f[0].ToLowerInvariant();
				RanchItem it = new RanchItem { Kind = k, X = x, Y = y, Z = z, H = h, Pen = "стойло" };
				if (k == "cow") it.Model = "a_c_cow";
				else if (k == "pig" && f.Length >= 6 && float.TryParse(f[4], NumberStyles.Float, CultureInfo.InvariantCulture, out float pr) && int.TryParse(f[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out int pc))
				{

					pr = Math.Max(3f, Math.Min(60f, pr)); pc = Math.Max(1, Math.Min(25, pc));
					for (int q = 0; q < pc; q++)
					{
						double ang = q * 2.399963, rad = pr * 0.8 * Math.Sqrt((q + 0.5) / pc);
						res.Add(new RanchItem { Kind = "pig", Model = "a_c_pig", Pen = "круглый загон", X = x + (float)(Math.Cos(ang) * rad), Y = y + (float)(Math.Sin(ang) * rad), Z = z, H = (float)((q * 61) % 360), PenX = x, PenY = y, Radius = pr });
					}
					continue;
				}
				else if (k == "pig") { it.Model = "a_c_pig"; it.Scenario = "WORLD_PIG_GRAZING"; }
				else if (k == "hen")
				{

					int cnt = 7;
					if (f.Length > 5 && int.TryParse(f[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out int c0)) cnt = Math.Max(5, Math.Min(10, c0));
					for (int q = 0; q < cnt; q++)
					{
						double ang = q * 2.399963, rad = 0.6 + 0.22 * q;
						res.Add(new RanchItem { Kind = "hen", Model = "a_c_hen", Pen = "сарай кур", X = x + (float)(Math.Cos(ang) * rad), Y = y + (float)(Math.Sin(ang) * rad), Z = z, H = (float)((q * 47) % 360) });
					}
					continue;
				}
				else if (k == "worker") { it.Model = wm[wi % wm.Length]; it.Scenario = ws[wi % ws.Length]; wi++; }
				else if (k == "guard") { it.Model = GuardModel() ?? "a_m_m_farmer_01"; it.Scenario = "WORLD_HUMAN_GUARD_STAND"; }
				else if (k == "tractor") { it.Kind = "veh"; it.Model = "tractor2"; }
				else if (k == "pickup") { it.Kind = "veh"; it.Model = "sadler"; }
				else continue;
				if (!Img(it.Model)) continue;
				res.Add(it);
			}
		}
		catch (Exception ex) { Err("ranch file", ex); }
		return res;
	}

	private IEnumerable<RanchItem> PenItems(string kind, string model, string pen, float x, float y, float z, float r, int cnt)
	{
		for (int q = 0; q < cnt; q++)
		{
			double ang = q * 2.399963, rad = r * 0.8 * Math.Sqrt((q + 0.5) / cnt);
			yield return new RanchItem { Kind = kind, Model = model, Pen = pen, X = x + (float)(Math.Cos(ang) * rad), Y = y + (float)(Math.Sin(ang) * rad), Z = z, H = (float)((q * 61) % 360), PenX = x, PenY = y, Radius = r };
		}
	}

	private static string GuardModel()
	{
		foreach (string n in new[] { "g_m_m_cartelguards_01", "g_m_m_cartelguards_02", "g_m_m_mexboss_01", "g_m_m_mexboss_02", "s_m_m_highsec_01", "s_m_m_highsec_02", "a_m_m_farmer_01" })
			if (new Model(n).IsInCdImage) return n;
		return null;
	}

	private DateTime ranchFileStamp;
	private int ranchFileNext;

	private bool RanchSpawnOne(RanchItem it)
	{
		try
		{

			if (it.Kind != "hen" && it.Radius <= 0f) foreach (Vector3 t in ranchTaken) if (Math.Abs(t.X - it.X) < 2f && Math.Abs(t.Y - it.Y) < 2f && new Vector2(t.X - it.X, t.Y - it.Y).Length() < 2f) return true;
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, it.X, it.Y, it.Z);

			float gz;
			if (!Ground(it.X, it.Y, it.Z + 1.0f, out gz)) gz = it.Z;
			else if (gz - it.Z > 1.2f || Math.Abs(gz - it.Z) > 4f) gz = it.Z;
			Model m = new Model(it.Model);
			if (!m.IsInCdImage) return true;
			if (!m.IsLoaded) { m.Request(); return false; }
			if (it.Kind == "veh")
			{
				Vehicle v = World.CreateVehicle(m, new Vector3(it.X, it.Y, gz + 0.5f), it.H);
				m.MarkAsNoLongerNeeded();
				if (v == null || !v.Exists()) return false;
				v.IsPersistent = true;
				Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v, 5.0f);
				ranchCars.Add(v);
				GssiLog.Write("city places: ранчо — " + it.Model + " у " + v.Position);
				return true;
			}
			Ped ped = World.CreatePed(m, new Vector3(it.X, it.Y, gz + 0.3f), it.H);
			m.MarkAsNoLongerNeeded();
			if (ped == null || !ped.Exists()) return false;
			ped.IsPersistent = true;
			if (it.Kind != "veh" && ped.Position.Z > gz + 1.5f) ped.Position = new Vector3(it.X, it.Y, gz + 0.3f);
			if (it.Kind != "hen" && it.Radius <= 0f) ranchTaken.Add(new Vector3(it.X, it.Y, gz));
			Vector3 home = new Vector3(it.X, it.Y, gz);
			if (it.Kind == "pig" || it.Kind == "cow" || it.Kind == "hen")
			{
				if (it.Radius > 0f) { Function.Call(Hash.TASK_WANDER_IN_AREA, ped, it.PenX, it.PenY, gz, it.Radius * 0.9f, 2f, 8f); home = new Vector3(it.PenX, it.PenY, gz); ranchHomeR[ped.Handle] = it.Radius + 1.5f; }
				else if (it.Scenario != null) Function.Call(Hash.TASK_START_SCENARIO_AT_POSITION, ped, it.Scenario, it.X, it.Y, gz, it.H, 0, false, true);
				else Function.Call(Hash.TASK_WANDER_IN_AREA, ped, it.X, it.Y, gz, it.Kind == "hen" ? 3f : it.Kind == "cow" ? 2.5f : 4f, 2f, 10f);
				ranchHome[ped.Handle] = home;
				ranchKind[ped.Handle] = it.Kind;
				ped.BlockPermanentEvents = true;
				ranchAnimals.Add(ped);
				GssiLog.Write("city places: ранчо — " + (it.Pen ?? "загон") + ": " + it.Kind + " у " + it.X.ToString("0.0", CultureInfo.InvariantCulture) + ", " + it.Y.ToString("0.0", CultureInfo.InvariantCulture) + ", " + gz.ToString("0.0", CultureInfo.InvariantCulture));
			}
			else if (it.Kind == "worker")
			{
				Function.Call(Hash.TASK_START_SCENARIO_AT_POSITION, ped, it.Scenario, it.X, it.Y, gz, it.H, 0, false, true);
				ranchHome[ped.Handle] = home;
				ranchWorkers.Add(ped);
				GssiLog.Write("city places: ранчо — рабочий " + it.Model + " (" + it.Scenario + ") у " + it.X.ToString("0.0", CultureInfo.InvariantCulture) + ", " + it.Y.ToString("0.0", CultureInfo.InvariantCulture) + ", " + gz.ToString("0.0", CultureInfo.InvariantCulture));
			}
			else
			{
				ped.RelationshipGroup = Game.Player.Character.RelationshipGroup;
				ped.Weapons.Give(WeaponHash.CarbineRifle, 200, true, true);
				ped.Armor = 60;
				Function.Call(Hash.SET_PED_COMBAT_ABILITY, ped, 1);
				Function.Call(Hash.TASK_START_SCENARIO_AT_POSITION, ped, it.Scenario, it.X, it.Y, gz, it.H, 0, false, true);
				try { Blip b = ped.AddBlip(); b.Sprite = BlipSprite.Standard; b.Scale = 0.6f; b.Name = "Охрана ранчо"; OwnBlip.People(b); } catch { }
				ranchHome[ped.Handle] = home;
				ranchGuards.Add(ped);
				GssiLog.Write("city places: ранчо — охранник у " + it.X.ToString("0.0", CultureInfo.InvariantCulture) + ", " + it.Y.ToString("0.0", CultureInfo.InvariantCulture) + ", " + gz.ToString("0.0", CultureInfo.InvariantCulture));
			}
			return true;
		}
		catch (Exception ex) { Err("ranch spawn", ex); return true; }
	}

	private void RanchKeep(int now)
	{
		if (now < ranchHomeNext) return;
		ranchHomeNext = now + 3000;
		for (int i = ranchAnimals.Count - 1; i >= 0; i--)
		{
			Ped a = ranchAnimals[i];
			if (a == null || !a.Exists() || a.IsDead)
			{
				if (a != null && a.Exists() && ranchKind.TryGetValue(a.Handle, out string kd))
				{
					PlayerState st1 = GssiLifeScript.Instance?.StateForMenu;
					if (st1 != null)
					{
						st1.Data.TryGetValue(RanchLostKey, out string raw0);
						st1.Data[RanchLostKey] = (string.IsNullOrEmpty(raw0) ? "" : raw0 + ",") + kd + ":" + BusinessBank.DayNo.ToString(CultureInfo.InvariantCulture);
						GssiLog.Write("city places: ранчо — убито животное (" + kd + "), доход упадёт на 2 игровых дня");
						CityPlaces.Persist();
					}
				}
				ranchAnimals.RemoveAt(i); continue;
			}
			if (ranchHome.TryGetValue(a.Handle, out Vector3 h))
			{
				float lim = ranchHomeR.TryGetValue(a.Handle, out float rr) ? rr : 7f;
				if (a.Position.DistanceTo2D(h) > lim)
				{
					a.Position = new Vector3(h.X, h.Y, h.Z + 0.3f);
					Function.Call(Hash.TASK_WANDER_IN_AREA, a, h.X, h.Y, h.Z, lim > 8f ? lim * 0.6f : 4f, 2f, 10f);
				}
			}
		}
		foreach (List<Ped> l in new[] { ranchWorkers, ranchGuards })
		{
			l.RemoveAll(w => w == null || !w.Exists() || w.IsDead);
			foreach (Ped w in l)
				if (ranchHome.TryGetValue(w.Handle, out Vector3 h) && w.Position.DistanceTo2D(h) > 12f && !w.IsInCombat && !w.IsFleeing)
				{ w.Position = new Vector3(h.X, h.Y, h.Z + 0.3f); }
		}
	}

	private void SpawnRanchPre(CityPlaces.Spot sp)
	{
		try
		{
			string[] models = { "g_m_y_mexgoon_01", "g_m_y_mexgoon_02", "g_m_y_mexgoon_03" };
			Vector3[] offs = { new Vector3(3.5f, 2.5f, 0f), new Vector3(-3.5f, 2.5f, 0f), new Vector3(0f, 5f, 0f), new Vector3(3.5f, -2.5f, 0f), new Vector3(-3.5f, -2.5f, 0f) };
			if (!neutralSet)
			{
				neutralGroup = World.AddRelationshipGroup("GSSI_CITYGANG");
				neutralGroup.SetRelationshipBetweenGroups(Game.Player.Character.RelationshipGroup, Relationship.Neutral, true);
				neutralSet = true;
			}
			int mi = 0;
			foreach (Vector3 o in offs)
			{
				if (mi >= models.Length) break;
				Vector3 sp2 = StandPoint(sp.Circle + o, sp.Circle.Z);
				if (sp2 == Vector3.Zero) continue;
				Model m = new Model(models[mi]);
				if (!m.IsInCdImage || !m.Request(2500)) { mi++; continue; }
				Ped g = World.CreatePed(m, new Vector3(sp2.X, sp2.Y, sp2.Z + 1.0f), (float)new Random().Next(0, 360));
				m.MarkAsNoLongerNeeded();
				mi++;
				if (g == null || !g.Exists()) continue;
				g.IsPersistent = true;
				g.RelationshipGroup = neutralGroup;
				g.Weapons.Give(WeaponHash.MicroSMG, 150, true, true);
				Function.Call(Hash.SET_PED_COMBAT_ABILITY, g, 1);
				Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, g, "WORLD_HUMAN_GUARD_STAND", 0, true);
				ranchPre.Add(g);
			}
			GssiLog.Write("city places: ранчо (не куплено) — охраны у входа " + ranchPre.Count);
		}
		catch (Exception ex) { Err("ranch pre", ex); }
	}

	private void DespawnPre()
	{
		foreach (Ped p in ranchPre) { try { if (p != null && p.Exists()) { p.IsPersistent = false; p.Delete(); } } catch { } }
		ranchPre.Clear();
	}

	private void RanchDespawn(string why)
	{
		DespawnPre();
		foreach (List<Ped> l in new[] { ranchWorkers, ranchGuards, ranchAnimals })
		{
			foreach (Ped p in l) { try { if (p != null && p.Exists()) { Blip b = p.AttachedBlip; if (b != null && b.Exists()) b.Delete(); p.IsPersistent = false; p.Delete(); } } catch { } }
			l.Clear();
		}
		foreach (Vehicle v in ranchCars)
		{
			try { if (v != null && v.Exists() && !Occupied(v) && v.Position.DistanceTo2D(CityPlaces.RanchCentre) < 160f) { v.IsPersistent = false; v.Delete(); } } catch { }
		}
		ranchCars.Clear();
		ranchQueue.Clear();
		ranchHome.Clear();
		ranchHomeR.Clear();
		ranchKind.Clear();
		ranchTaken.Clear();
		ranchQueued = false;
		if (ranchUp) GssiLog.Write("city places: ранчо — убрано (" + why + ")");
		ranchUp = false;
	}

	private void RanchFast(PlayerState st, Ped me, Vector3 pos, int now, bool blocked)
	{
		if (!ranchInside || blocked || !CityPlaces.Owned("ranch")) return;
		float dx = pos.X - RanchHouse.X, dy = pos.Y - RanchHouse.Y;
		if (dx * dx + dy * dy > 2.3f * 2.3f || Math.Abs(pos.Z - RanchHouse.Z) > 2.5f) return;
		GssiHint.Frame("~INPUT_CONTEXT~ Мой дом на ранчо: сон, сейф, гардероб");
		if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("city-ranch-menu", 700)) OpenMenu(5, CityPlaces.Find("ranch"), now);
	}

	private void SolomonTick(Ped me, Vector3 pos, int myInt, int now)
	{
		solInside = false;
		if (pos.DistanceTo2D(SolEntrance) > 90f) { solLastInside = 0; return; }
		int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS_WITH_TYPE, SolProbe.X, SolProbe.Y, SolProbe.Z, "v_58_sol_office");
		if (id != 0 && !Function.Call<bool>(Hash.IS_VALID_INTERIOR, id)) id = 0;
		solInside = id != 0 && id == myInt;
		if (solInside)
		{
			solLastInside = now;
			if (now >= solDoorNext)
			{
				solDoorNext = now + 1500;
				LockSolDoor();
			}
			float cd = pos.DistanceTo2D(SolProbe);
			if (pos.Z < 45f || cd > 30f) SolReturn(me, "вышел за пределы офиса");
			return;
		}

		if (solLastInside != 0 && now - solLastInside < 6000 && myInt != id)
		{
			if (pos.DistanceTo(SolEntrance) > 8f && pos.DistanceTo(SolEntrance2) > 8f) SolReturn(me, "оказался вне офиса");
		}
	}

	private void LockSolDoor()
	{
		try
		{
			int model = Game.GenerateHash("v_ilev_sol_off_door01");
			if (CityPlaces.SoftDoor(0, model, SolDoor, 3f, true)) LogOnce("sol.door", "офис Соломона: внутренняя дверь заперта");
		}
		catch { }
	}

	private void SolReturn(Ped me, string why)
	{
		if (Game.GameTime < solReturnNext || fadeBusy) return;
		solReturnNext = Game.GameTime + 5000;
		fadeBusy = true;
		bool faded = false;
		try
		{
			GssiLog.Write("city places: офис Соломона — " + why + " (" + me.Position + "), возвращаю ко входу");
			GTA.UI.Screen.FadeOut(450);
			faded = true;
			Script.Wait(500);
			me.IsPositionFrozen = true;
			BusinessKit.MoveSafe(me, SolEntrance, 314.38f, false);
			solLastInside = 0;
		}
		catch (Exception ex) { Err("sol return", ex); }
		finally
		{
			me.IsPositionFrozen = false;
			if (faded) { Script.Wait(250); GTA.UI.Screen.FadeIn(500); }
			fadeBusy = false;
			coolUntil = Game.GameTime + 1500;
		}
	}

	private void SolomonFast(PlayerState st, Ped me, Vector3 pos, int now, bool blocked)
	{
		if (!solInside || blocked || !CityPlaces.Owned("solomon")) return;
		float dx = pos.X - SolDesk.X, dy = pos.Y - SolDesk.Y;
		if (dx * dx + dy * dy > 1.9f * 1.9f || Math.Abs(pos.Z - SolDesk.Z) > 2.5f) return;
		GssiHint.Frame("~INPUT_CONTEXT~ Мой офис: сон, сейф, гардероб");
		if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("city-sol-menu", 700)) OpenMenu(5, CityPlaces.Find("solomon"), now);
	}

	private const string SolSafeKey = CityPlaces.Pfx + "solomon.safe";

	private static long SolSafe(PlayerState st, string key)
	{
		try { return st.Data.TryGetValue(key, out string v) && long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out long n) && n > 0 ? n : 0; }
		catch { return 0; }
	}

	private void SolomonMenu(PlayerState st, Ped me)
	{
		bool ranch = menuSpot != null && menuSpot.Id == "ranch";
		string safeKey = ranch ? CityPlaces.Pfx + "ranch.safe" : SolSafeKey;
		if (menu == 5)
		{
			GssiHint.Menu((ranch ? "ДОМ НА РАНЧО~n~" + CityPlacesScript.HerdReport(st) + "Земля и работники — " + CityPlaces.Money(CityPlacesScript.RanchBasePay) + "/день" : "МОЙ ОФИС (КИНОСТУДИЯ)") + "~n~1 — Лечь спать (8 часов, здоровье, сохранение)~n~2 — Сейф (в нём " + CityPlaces.Money(SolSafe(st, safeKey)) + ")~n~3 — Гардероб~n~~c~ПКМ / Backspace — закрыть");
			if (Edge(Keys.D1, Keys.NumPad1, 0)) { menu = 0; SleepAt(me, ranch ? "Ранчо" : "Офис"); return; }
			if (Edge(Keys.D2, Keys.NumPad2, 1)) { menu = 6; for (int i = 0; i < keyPrev.Length; i++) keyPrev[i] = true; return; }
			if (Edge(Keys.D3, Keys.NumPad3, 2))
			{
				menu = 0;
				if (solWard == null) solWard = new Wardrobe(InteriorProps.pool);
				solWard.Open(st, () => { try { GssiLifeScript.Instance?.SaveNow(); } catch { } });
			}
			return;
		}
		long inSafe = SolSafe(st, safeKey);
		GssiHint.Menu((ranch ? "СЕЙФ РАНЧО" : "СЕЙФ ОФИСА") + "~n~В сейфе: " + CityPlaces.Money(inSafe) + "   Ваши деньги: " + CityPlaces.Money(st.Bank)
			+ "~n~1 — положить $100 000~n~2 — положить $1 000 000~n~3 — положить $10 000 000~n~4 — взять $100 000~n~5 — взять $1 000 000~n~6 — взять всё~n~~c~ПКМ / Backspace — закрыть");
		long[] amounts = { 100000L, 1000000L, 10000000L };
		for (int i = 0; i < 6; i++)
		{
			if (!Edge((Keys)((int)Keys.D1 + i), (Keys)((int)Keys.NumPad1 + i), i)) continue;
			if (!ClickGuard.Allow("city-sol-safe-" + i, 500)) return;
			if (i < 3)
			{
				long put = Math.Min(amounts[i], Math.Max(0L, st.Bank));
				if (put <= 0) { GssiNotify.Purchase("~r~Нет денег на личном счёте"); continue; }
				st.Bank -= put;
				st.Data[safeKey] = (inSafe + put).ToString(CultureInfo.InvariantCulture);
				GssiLog.Write("city places: solomon safe put " + put);
				CityPlaces.Persist();
				GssiNotify.Purchase("~g~Сейф:~s~ положили " + CityPlaces.Money(put));
			}
			else
			{
				long want = i == 3 ? 100000L : i == 4 ? 1000000L : inSafe;
				want = Math.Min(want, inSafe);
				want = Math.Min(want, Math.Max(0L, (long)int.MaxValue - Math.Max(0L, st.Bank)));
				if (want <= 0) { GssiNotify.Purchase("~r~В сейфе нет столько денег"); continue; }
				st.Data[safeKey] = (inSafe - want).ToString(CultureInfo.InvariantCulture);
				st.Bank += want;
				GssiLog.Write("city places: solomon safe take " + want);
				CityPlaces.Persist();
				GssiNotify.Purchase("~g~Сейф:~s~ взяли " + CityPlaces.Money(want));
			}
		}
	}

	private void SleepAt(Ped me, string where)
	{
		fadeBusy = true;
		try
		{
			Game.Player.CanControlCharacter = false;
			Function.Call(Hash.DO_SCREEN_FADE_OUT, 800);
			int t = Game.GameTime;
			while (!Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT) && Game.GameTime - t < 3000) Script.Wait(50);
			PropActions.SleepCore(me);
			Script.Wait(1500);
			Function.Call(Hash.DO_SCREEN_FADE_IN, 800);
			t = Game.GameTime;
			while (!Function.Call<bool>(Hash.IS_SCREEN_FADED_IN) && Game.GameTime - t < 3000) Script.Wait(50);
			GTA.UI.Notification.PostTicker("~g~" + where + ":~s~ выспались, прошло 8 часов, мод сохранён", false);
			GssiLog.Write("city places: sleep " + where);
		}
		finally
		{
			Game.Player.CanControlCharacter = true;
			fadeBusy = false;
			coolUntil = Game.GameTime + 1000;
		}
	}

	private const string StoreKey = CityPlaces.Pfx + "highlife.cars";

	private void GarageTick(PlayerState st, Ped me, Vector3 pos, int myInt, int now)
	{
		bool owned = CityPlaces.Owned("highlife");
		garageInside = false;
		if (!owned) { if (garageWas) GarageLeave(false); if (storeLoaded) { store.Clear(); storeLoaded = false; storeSaved = ""; } return; }
		bool near = pos.DistanceTo(GarageCentre) < 130f && pos.Z < -80f;
		int gid = near && myInt != 0 ? InteriorAt(GarageProbe) : 0;
		bool inside = gid != 0 && gid == myInt;
		garageInside = inside;
		if (inside)
		{
			if (!storeLoaded) LoadStore(st);
			if (!garageWas)
			{
				if (!Function.Call<bool>(Hash.IS_INTERIOR_READY, gid) || !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me.Handle)) return;
				garageWas = true;
				spawnTries = 1; nextSpawn = now + 3000;
				nextCapture = now + 4000;
				SpawnStored(me);
				return;
			}
			if (spawnTries < 4 && now >= nextSpawn) { spawnTries++; nextSpawn = now + 3000; SpawnStored(me); }
			if (now >= nextCapture) { nextCapture = now + 2500; Capture(st, me, false); }
		}
		else if (garageWas)
		{
			GarageLeave(true);
		}
	}

	private void LoadStore(PlayerState st)
	{
		storeLoaded = true;
		store.Clear();
		if (!st.Data.TryGetValue(StoreKey, out string raw) || string.IsNullOrEmpty(raw)) { storeSaved = ""; return; }
		storeSaved = raw;
		foreach (string line in raw.Split('\n'))
		{
			string[] f = line.Split('|');
			if (f.Length < 5) continue;
			try
			{
				store.Add(new Stored
				{
					X = float.Parse(f[0], CultureInfo.InvariantCulture), Y = float.Parse(f[1], CultureInfo.InvariantCulture),
					Z = float.Parse(f[2], CultureInfo.InvariantCulture), H = float.Parse(f[3], CultureInfo.InvariantCulture), Ser = f[4]
				});
			}
			catch { }
		}
		GssiLog.Write("city places: гараж High Life — в памяти машин " + store.Count);
	}

	private static bool Occupied(Vehicle v)
	{
		try { return v.PassengerCount > 0 || (v.Driver != null && v.Driver.Exists()); }
		catch { return false; }
	}

	private static bool InGarageArea(Vector3 p) => p.Z < -88f && p.DistanceTo2D(GarageCentre) <= GarageRadius;

	private void SpawnStored(Ped me)
	{
		int n = 0;
		Vehicle mine = me.CurrentVehicle;
		foreach (Stored s in store)
		{
			if (s.Live != null && s.Live.Exists()) continue;
			Vector3 at = new Vector3(s.X, s.Y, s.Z);

			bool busy = false;
			foreach (Vehicle v in World.GetNearbyVehicles(at, 3.2f)) { if (v != null && v.Exists()) { busy = true; break; } }
			if (busy) continue;
			VehicleSnapshot snap;
			try { snap = VehicleSnapshot.Deserialize(s.Ser); } catch { continue; }
			Vehicle car = snap.Spawn(at, s.H);
			if (car == null || !car.Exists()) continue;
			car.IsPersistent = true;
			car.IsEngineRunning = false;
			Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, car, 5.0f);
			s.Live = car;
			n++;
		}
		_ = mine;
		GssiLog.Write("city places: гараж High Life — поставлено машин " + n + " из " + store.Count);
	}

	private void Capture(PlayerState st, Ped me, bool final)
	{
		Vehicle drive = null;
		try { drive = me.CurrentVehicle; } catch { }
		int driveH = drive != null && drive.Exists() ? drive.Handle : 0;
		var seen = new HashSet<int>();

		for (int i = store.Count - 1; i >= 0; i--)
		{
			Stored s = store[i];
			if (s.Live == null) continue;
			if (!s.Live.Exists() || s.Live.IsDead) { store.RemoveAt(i); continue; }
			if (s.Live.Handle == driveH) { seen.Add(s.Live.Handle); if (final) store.RemoveAt(i); continue; }
			Vector3 p = s.Live.Position;
			if (!InGarageArea(p)) { store.RemoveAt(i); continue; }
			seen.Add(s.Live.Handle);
			s.X = p.X; s.Y = p.Y; s.Z = p.Z; s.H = s.Live.Heading;
			try { s.Ser = VehicleSnapshot.Capture(s.Live).Serialize(); } catch { }
		}

		foreach (Vehicle v in World.GetNearbyVehicles(GarageCentre, GarageRadius))
		{
			if (store.Count >= GarageMax) break;
			if (v == null || !v.Exists() || v.IsDead || seen.Contains(v.Handle) || v.Handle == driveH) continue;
			Vector3 p = v.Position;
			if (!InGarageArea(p) || Occupied(v)) continue;
			try
			{
				store.Add(new Stored { X = p.X, Y = p.Y, Z = p.Z, H = v.Heading, Ser = VehicleSnapshot.Capture(v).Serialize(), Live = v });
				v.IsPersistent = true;
			}
			catch { }
		}
		SaveStore(st);
	}

	private void SaveStore(PlayerState st)
	{
		string raw = string.Join("\n", store.Select(s => s.X.ToString("0.###", CultureInfo.InvariantCulture) + "|" + s.Y.ToString("0.###", CultureInfo.InvariantCulture) + "|"
			+ s.Z.ToString("0.###", CultureInfo.InvariantCulture) + "|" + s.H.ToString("0.#", CultureInfo.InvariantCulture) + "|" + s.Ser));
		if (raw == storeSaved) return;
		storeSaved = raw;
		if (raw.Length == 0) st.Data.Remove(StoreKey); else st.Data[StoreKey] = raw;
		GssiLog.Write("city places: гараж High Life — запомнено машин " + store.Count);
		CityPlaces.Persist();
	}

	private void GarageLeave(bool capture)
	{
		try
		{
			PlayerState st = GssiLifeScript.Instance?.StateForMenu;
			Ped me = Game.Player.Character;
			if (capture && st != null && me != null && me.Exists()) Capture(st, me, true);
			foreach (Stored s in store)
			{
				try { if (s.Live != null && s.Live.Exists() && !Occupied(s.Live) && InGarageArea(s.Live.Position)) { s.Live.IsPersistent = false; s.Live.Delete(); } } catch { }
				s.Live = null;
			}
		}
		catch (Exception ex) { Err("garage leave", ex); }
		garageWas = false;
	}
}
