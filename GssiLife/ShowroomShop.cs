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

public static class Showroom
{
	public const string Pfx = "showroom.";
	public const string Name = "Автосалон Пиллбокс-Хилл";
	public const string BizId = "Автосалон Пиллбокс-Хилл";
	public const long Price = 2500000L;
	public const long Daily = 11000L;
	public const int DiscountPct = 25;
	public const string Desc = "Автосалон на Пиллбокс-Хилл: зал с пятью подиумами, продавцы, машины всех классов. После покупки: доход 8–14 тысяч за игровой день в банк бизнеса, скидка 25% владельцу на любую машину салона, посетители и механик в зале, стол управляющего.";

	public const string CatLabel = "Автосалон";
	public const string Glyph = "А";
	public const int Kind = 1;
	public const int ColR = 60, ColG = 110, ColB = 170;

	public static readonly Vector3 Anchor = new Vector3(-45.67f, -1098.34f, 26.42f);
	internal static readonly Vector3 Desk = new Vector3(-29.53f, -1103.67f, 26.42f);
	internal static readonly float[] Delivery = { -56.79f, -1109.85f, 26.43f, 71.5f };

	internal sealed class Car
	{
		public string Model, Name, Class;
		public long Price;
		public bool Heavy;
		public Car(string m, string n, string c, long p, bool heavy = false) { Model = m; Name = n; Class = c; Price = p; Heavy = heavy; }
	}

	internal static readonly Car[] Catalog =
	{
		new Car("schafter3", "Benefactor Schafter V12", "Седан", 116000), new Car("cognoscenti", "Enus Cognoscenti", "Седан", 254000),
		new Car("baller4", "Gallivanter Baller LE LWB", "Внедорожник", 149000), new Car("oracle2", "Ubermacht Oracle XS", "Седан", 82000),
		new Car("felon", "Lampadati Felon", "Купе", 90000), new Car("sultanrs", "Karin Sultan RS", "Спорткар", 795000),
		new Car("jester", "Dinka Jester", "Спорткар", 240000), new Car("comet2", "Pfister Comet", "Спорткар", 100000),
		new Car("banshee", "Bravado Banshee", "Спорткар", 105000), new Car("buffalo2", "Bravado Buffalo S", "Седан", 96000),
		new Car("dominator", "Vapid Dominator", "Маслкар", 35000), new Car("gauntlet", "Bravado Gauntlet", "Маслкар", 32000),
		new Car("rapidgt", "Dewbauchee Rapid GT", "Спорткар", 140000), new Car("carbonizzare", "Grotti Carbonizzare", "Спорткар", 195000),
		new Car("massacro", "Dewbauchee Massacro", "Спорткар", 275000), new Car("elegy2", "Annis Elegy RH8", "Спорткар", 95000),
		new Car("exemplar", "Dewbauchee Exemplar", "Купе", 205000), new Car("windsor", "Enus Windsor", "Купе", 845000),
		new Car("turismor", "Grotti Turismo R", "Суперкар", 500000), new Car("infernus", "Pegassi Infernus", "Суперкар", 440000),
		new Car("adder", "Truffade Adder", "Суперкар", 1000000), new Car("zentorno", "Pegassi Zentorno", "Суперкар", 725000),
		new Car("entityxf", "Overflod Entity XF", "Суперкар", 795000), new Car("cheetah", "Grotti Cheetah", "Суперкар", 650000),
		new Car("vacca", "Pegassi Vacca", "Суперкар", 240000), new Car("bestiagts", "Grotti Bestia GTS", "Спорткар", 610000),
		new Car("sentinel", "Ubermacht Sentinel XS", "Купе", 90000), new Car("kuruma", "Karin Kuruma", "Седан", 95000),
		new Car("surano", "Benefactor Surano", "Спорткар", 110000), new Car("feltzer2", "Benefactor Feltzer", "Спорткар", 145000),
		new Car("alpha", "Albany Alpha", "Спорткар", 150000), new Car("zion", "Ubermacht Zion", "Купе", 60000),
		new Car("huntley", "Enus Huntley S", "Внедорожник", 195000), new Car("baller2", "Gallivanter Baller", "Внедорожник", 90000),

		new Car("mmsc", "Mercedes-Maybach S-Class", "Люкс-седан", 220000, true), new Car("mrrc", "Rolls-Royce Cullinan", "Люкс-внедорожник", 420000, true),
		new Car("luse", "Lamborghini Urus SE", "Суперкар-внедорожник", 260000, true), new Car("m5g90", "BMW M5", "Спорт-седан", 130000, true),
		new Car("bentgt", "Bentley Continental GT", "Гран-турисмо", 300000, true), new Car("abtrs7", "Audi RS7-R", "Спорт-лифтбек", 170000, true),
		new Car("mgls600", "Mercedes-Maybach GLS 600", "Люкс-внедорожник", 190000, true), new Car("24x6m", "BMW X6 M", "Спорт-внедорожник", 140000, true),
		new Car("amg63s", "Mercedes-AMG E 63 S", "Спорт-седан", 120000, true), new Car("recoil", "Chevrolet Chevelle Recoil", "Маслкар", 350000, true),
		new Car("300vxr", "Toyota Land Cruiser 300 VX.R", "Внедорожник", 140000, true),
		new Car("avent", "Lamborghini Aventador LP700-4", "Суперкар", 450000, true),
		new Car("strade", "Ferrari SF90 XX Stradale", "Суперкар", 600000, true),
	};

	internal static readonly int[] ColorIds = { 0, 111, 4, 27, 64, 49, 88, 38 };
	internal static readonly string[] ColorNames = { "Чёрный", "Белый", "Серебристый", "Красный", "Синий", "Зелёный", "Жёлтый", "Оранжевый" };

	internal static string KeyOwned => Pfx + "owned";
	internal static string KeyDay => Pfx + "day";

	public static bool Owned()
	{
		try
		{
			PlayerState s = GssiLifeScript.Instance?.StateForMenu;
			return s != null && s.Data.TryGetValue(KeyOwned, out string v) && v == "1";
		}
		catch { return false; }
	}

	internal static string Money(long v) => "$" + v.ToString("N0", CultureInfo.InvariantCulture);

	internal static long PriceFor(Car c) => Owned() ? c.Price * (100 - DiscountPct) / 100 : c.Price;

	internal static string Buy(PlayerState st)
	{
		if (st == null) return "Мод ещё загружается";
		if (Owned()) return "Уже ваше";
		if (st.Bank < Price) return "Не хватает денег: нужно " + Money(Price) + ", на личном счёте " + Money(st.Bank);
		st.Bank -= Price;
		st.Data[KeyOwned] = "1";
		st.Data[KeyDay] = BusinessBank.DayNo.ToString(CultureInfo.InvariantCulture);
		GssiLog.Write("showroom: салон куплен за " + Price.ToString(CultureInfo.InvariantCulture));
		try { Reputation.Add(40, "купил: " + Name); } catch { }
		Persist();
		GssiLog.Write("showroom: сохранено");
		return null;
	}

	public static string BuyFromMap() => Buy(GssiLifeScript.Instance?.StateForMenu);

	internal static void Persist()
	{
		try { GssiLifeScript.Instance?.SaveNow(); } catch { }
		try { File.WriteAllText(Path.Combine(Path.GetDirectoryName(typeof(Showroom).Assembly.Location), "GssiLife", "do_save.txt"), "1"); } catch { }
	}
}

public sealed class ShowroomShopScript : Script
{
	private static readonly float[][] Spots =
	{
		new[] { -45.65f, -1093.66f, 25.44f, 69.5f }, new[] { -48.27f, -1101.86f, 25.44f, 294.5f },
		new[] { -39.60f, -1096.01f, 25.44f, 66.5f }, new[] { -51.21f, -1096.77f, 25.44f, 254.5f },
		new[] { -40.18f, -1104.13f, 25.44f, 338.5f }
	};
	private const int Slots = 5, MaxHeavy = 2;
	private static readonly string[] VisitorModels = { "a_m_y_business_01", "a_f_y_tourist_01", "a_m_y_hipster_01", "a_f_y_business_02" };
	private static readonly string[] VisitorScen = { "WORLD_HUMAN_TOURIST_MOBILE", "WORLD_HUMAN_STAND_IMPATIENT", "WORLD_HUMAN_STAND_MOBILE" };

	private sealed class Own
	{
		public string Snap;
		public string Plate, Label;
		public Vector3 Pos;
		public float Head;
		public int DeadDay;
		public int RetryAt;
		public bool Queued;
		public Vehicle Veh;
		public Blip Blip, SpotBlip;
		public int NextPos;
		public int StoredAt, ModelHash;
		public bool StoredNow;
	}

	private sealed class Job
	{
		public int Kind;
		public int Idx;
		public string Name, Scen;
		public int Hash;
		public Vector3 Pos;
		public float Head;
		public Model M;
		public bool Started;
		public int Start, Limit;
		public Own Own;
	}

	private readonly Random rnd = new Random();
	private readonly Vehicle[] pod = new Vehicle[Slots];
	private readonly string[] slotModel = new string[Slots];
	private readonly int[] soldDay = new int[Slots];
	private readonly int[] colorIdx = new int[Slots];
	private readonly bool[] slotQueued = new bool[Slots];
	private readonly List<Own> mine = new List<Own>();
	private readonly List<Ped> extras = new List<Ped>();
	private readonly List<Job> jobs = new List<Job>();
	private readonly Dictionary<string, bool> have = new Dictionary<string, bool>();
	private readonly HashSet<string> bad = new HashSet<string>();
	private bool loaded, extrasMade, extrasQueued, haveLogged, wasOwned, ownedKnown;
	private int errAt, nextSlow, nextBlip, nextIncome, nextSave;
	private Blip blip;
	private bool blipOwned;
	private Vector3 deskFloor;
	private bool deskOk;

	private int mode, sel, menuSlot = -1, menuAt, coolUntil, noteUntil;
	private string note = "";
	private bool cancelPrev;

	private int lookSlot = -1, lookAt;

	private static ShowroomShopScript inst;

	internal static bool AddPersonal(Vehicle v, string label)
	{
		ShowroomShopScript s = inst;
		PlayerState st = GssiLifeScript.Instance?.StateForMenu;
		if (s == null || st == null || !s.loaded || v == null || !v.Exists()) return false;
		VehicleSnapshot snap = VehicleSnapshot.Capture(v);
		string plate = "GSSI" + s.rnd.Next(1000, 9999).ToString(CultureInfo.InvariantCulture);
		snap.Plate = plate;
		Own o = new Own { Snap = snap.Serialize(), Plate = plate, Label = label, Head = Showroom.Delivery[3], Pos = new Vector3(Showroom.Delivery[0], Showroom.Delivery[1], Showroom.Delivery[2]) };
		o.Pos = s.FreeSpot(o.Pos, ref o.Head);
		s.mine.Add(o);
		o.Queued = true;
		s.jobs.Add(new Job { Kind = 1, Name = label, Hash = snap.ModelHash, Own = o, Limit = 12000 });
		s.SaveCars(st);
		GssiLog.Write("showroom: личной стала машина с автослёта " + label);
		Showroom.Persist();
		return true;
	}

	public ShowroomShopScript()
	{
		inst = this;
		Interval = 0;
		Tick += OnTick;
		Aborted += (o, e) => Cleanup();
	}

	private void Err(string where, Exception ex)
	{
		if (Game.GameTime < errAt) return;
		errAt = Game.GameTime + 10000;
		GssiLog.Write("showroom: " + where + " " + ex.GetType().Name + ": " + ex.Message);
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			if (Game.IsLoading) return;
			PlayerState st = GssiLifeScript.Instance?.StateForMenu;
			if (st == null) return;
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || me.IsDead) { mode = 0; if (lookSlot >= 0) EndLook(me, false); return; }
			int now = Game.GameTime;
			if (!loaded) { LoadState(st); loaded = true; }
			if (lookSlot >= 0) LookTick(me, now);
			if (mode != 0) MenuTick(st, me, now);
			if (now >= nextSlow) { nextSlow = now + 700; Slow(st, me, now); }
			Loader(now);
			if (mode == 0 && lookSlot < 0) Fast(st, me, now);
		}
		catch (Exception ex) { Err("tick", ex); }
	}

	private void Cleanup()
	{
		try { ClearHall(); } catch { }
		try { if (blip != null && blip.Exists()) blip.Delete(); } catch { }
		blip = null;
		foreach (Own o in mine)
		{
			try { if (o.Blip != null && o.Blip.Exists()) o.Blip.Delete(); } catch { }
			try { if (o.SpotBlip != null && o.SpotBlip.Exists()) o.SpotBlip.Delete(); } catch { }
			try
			{
				if (o.Veh != null && o.Veh.Exists())
				{
					SavePos(o);
					if (!o.Veh.Occupants.Any()) o.Veh.MarkAsNoLongerNeeded();
				}
			}
			catch { }
			o.Blip = null; o.SpotBlip = null; o.Veh = null;
		}
		mode = 0;
	}

	private static string Inv(float f) => f.ToString("0.##", CultureInfo.InvariantCulture);
	private static float F(string s) { float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float r); return r; }
	private static int I(string s) { int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int r); return r; }

	private void LoadState(PlayerState st)
	{
		for (int i = 0; i < Slots; i++) { slotModel[i] = ""; soldDay[i] = 0; colorIdx[i] = -1; }
		if (st.Data.TryGetValue(Showroom.Pfx + "slots", out string sl))
		{
			string[] a = sl.Split(',');
			for (int i = 0; i < Slots && i < a.Length; i++) slotModel[i] = a[i] == "-" ? "" : a[i];
		}
		if (st.Data.TryGetValue(Showroom.Pfx + "sold", out string sd))
		{
			string[] a = sd.Split(',');
			for (int i = 0; i < Slots && i < a.Length; i++) soldDay[i] = I(a[i]);
		}
		mine.Clear();
		int n = st.Data.TryGetValue(Showroom.Pfx + "cars", out string cs) ? I(cs) : 0;
		for (int k = 0; k < n; k++)
		{
			if (!st.Data.TryGetValue(Showroom.Pfx + "car." + k, out string line)) continue;
			string[] p = line.Split('|');
			if (p.Length < 6) continue;
			try
			{
				VehicleSnapshot snap = VehicleSnapshot.Deserialize(p[0]);
				mine.Add(new Own { Snap = p[0], Plate = snap.Plate, Label = p.Length > 6 ? p[6] : "Машина из автосалона", Pos = new Vector3(F(p[1]), F(p[2]), F(p[3])), Head = F(p[4]), DeadDay = I(p[5]) });
			}
			catch (Exception ex) { GssiLog.Write("showroom: запись машины " + k + " не прочитана: " + ex.Message); }
		}
		GssiLog.Write("showroom: загружено своих машин " + mine.Count + ", подиумы " + string.Join(",", slotModel));
	}

	private void SaveSlots(PlayerState st)
	{
		st.Data[Showroom.Pfx + "slots"] = string.Join(",", slotModel.Select(s => string.IsNullOrEmpty(s) ? "-" : s));
		st.Data[Showroom.Pfx + "sold"] = string.Join(",", soldDay.Select(d => d.ToString(CultureInfo.InvariantCulture)));
	}

	private void SaveCars(PlayerState st)
	{
		st.Data[Showroom.Pfx + "cars"] = mine.Count.ToString(CultureInfo.InvariantCulture);
		for (int k = 0; k < mine.Count; k++) st.Data[Showroom.Pfx + "car." + k] = Line(mine[k]);
	}

	private static string Line(Own o) => o.Snap + "|" + Inv(o.Pos.X) + "|" + Inv(o.Pos.Y) + "|" + Inv(o.Pos.Z) + "|" + Inv(o.Head) + "|" + o.DeadDay.ToString(CultureInfo.InvariantCulture) + "|" + (o.Label ?? "").Replace("|", "/");

	private void SavePos(Own o)
	{
		try
		{
			PlayerState st = GssiLifeScript.Instance?.StateForMenu;
			if (st == null) return;
			if (o.Veh != null && o.Veh.Exists()) { o.Pos = o.Veh.Position; o.Head = o.Veh.Heading; }
			int k = mine.IndexOf(o);
			if (k >= 0) st.Data[Showroom.Pfx + "car." + k] = Line(o);
		}
		catch { }
	}

	private long Stat(PlayerState st, string k) { long.TryParse(st.Data.TryGetValue(Showroom.Pfx + k, out string v) ? v : "0", NumberStyles.Integer, CultureInfo.InvariantCulture, out long r); return r; }
	private void AddStat(PlayerState st, string k, long d) => st.Data[Showroom.Pfx + k] = (Stat(st, k) + d).ToString(CultureInfo.InvariantCulture);

	private bool Have(Showroom.Car c)
	{
		if (have.TryGetValue(c.Model, out bool ok)) return ok;
		try { Model m = new Model(c.Model); ok = m.IsInCdImage && m.IsVehicle; } catch { ok = false; }
		have[c.Model] = ok;
		return ok;
	}

	private Showroom.Car Def(string model) => Showroom.Catalog.FirstOrDefault(c => c.Model == model);

	private Showroom.Car Pick(int slot)
	{
		int heavy = 0;
		for (int i = 0; i < Slots; i++) if (i != slot && !string.IsNullOrEmpty(slotModel[i]) && (Def(slotModel[i])?.Heavy ?? false)) heavy++;
		var free = Showroom.Catalog.Where(c => !bad.Contains(c.Model) && Have(c) && !slotModel.Contains(c.Model) && (!c.Heavy || heavy < MaxHeavy)).ToList();
		if (free.Count == 0) return null;
		var hv = free.Where(c => c.Heavy).ToList();
		if (hv.Count > 0 && rnd.Next(100) < 45) return hv[rnd.Next(hv.Count)];
		var van = free.Where(c => !c.Heavy).ToList();
		var pool = van.Count > 0 ? van : free;
		return pool[rnd.Next(pool.Count)];
	}

	private void LogCatalog()
	{
		if (haveLogged) return;
		haveLogged = true;
		var missing = Showroom.Catalog.Where(c => !Have(c)).Select(c => c.Model).ToList();
		GssiLog.Write("showroom: каталог " + Showroom.Catalog.Length + ", в игре " + (Showroom.Catalog.Length - missing.Count) + (missing.Count > 0 ? "; нет в игре (пропущены): " + string.Join(",", missing) : ""));
	}

	private void Slow(PlayerState st, Ped me, int now)
	{
		bool owned = Showroom.Owned();
		if (!ownedKnown || owned != wasOwned)
		{
			ownedKnown = true; wasOwned = owned; nextBlip = 0;
			if (extrasMade || extrasQueued) ClearExtras();
		}
		if (now >= nextBlip) { nextBlip = now + 3000; Blips(owned); }
		if (now >= nextIncome) { nextIncome = now + 5000; Income(st); }
		if (SimeonShowroomScript.HallUp && !Game.IsLoading && !Function.Call<bool>(Hash.GET_MISSION_FLAG))
		{
			LogCatalog();
			EnsurePodium(st, now);
			if (owned) EnsureExtras();
			if (!deskOk) FindDeskFloor();
		}
		else { if (pod.Any(v => v != null) || extras.Count > 0 || jobs.Any(j => j.Kind != 1)) ClearHall(); deskOk = false; }
		TrackOwn(st, me, now);
	}

	private void Blips(bool owned)
	{
		if (blip != null && blip.Exists() && blipOwned == owned) return;
		try { if (blip != null && blip.Exists()) blip.Delete(); } catch { }
		Blip b = BlipReg.Make(Showroom.Anchor);
		b.Sprite = (BlipSprite)326;
		b.Scale = 0.85f;
		b.IsShortRange = true;
		if (owned) { b.Name = Showroom.Name + " (ваш)"; OwnBlip.Style(b); }
		else { b.Name = Showroom.Name + " (продаётся)"; Function.Call(Hash.SET_BLIP_COLOUR, b.Handle, 5); }
		blip = b;
		blipOwned = owned;
	}

	private void Income(PlayerState st)
	{
		if (!Showroom.Owned()) return;
		int day = BusinessBank.DayNo;
		if (!st.Data.TryGetValue(Showroom.KeyDay, out string v) || !int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int last))
		{
			st.Data[Showroom.KeyDay] = day.ToString(CultureInfo.InvariantCulture);
			return;
		}
		if (day <= last) return;
		int days = Math.Min(day - last, 7);
		Random r = new Random(unchecked(day * 6151 + 29));
		long gross = 0;
		int cars = 0;
		for (int i = 0; i < days; i++) { long g = 8000 + r.Next(0, 6001); gross += g; cars += 1 + (int)(g / 6000); }
		st.Data[Showroom.KeyDay] = day.ToString(CultureInfo.InvariantCulture);
		AddStat(st, "dsales", cars);
		AddStat(st, "drev", gross);
		GssiLedger.Income(Showroom.BizId, gross, "Автосалон Пиллбокс-Хилл: выручка за " + days + " дн.");
		GssiLog.Write("showroom: income " + gross.ToString(CultureInfo.InvariantCulture) + " (day " + day + ", days " + days + ", продаж " + cars + ")");
		try { GssiLifeScript.Instance?.SaveNow(); } catch { }
	}

	private void EnsurePodium(PlayerState st, int now)
	{
		int day = BusinessBank.DayNo;
		bool changed = false;
		for (int i = 0; i < Slots; i++)
		{
			if (pod[i] != null && !pod[i].Exists()) pod[i] = null;
			if (string.IsNullOrEmpty(slotModel[i]))
			{
				if (soldDay[i] > 0 && day <= soldDay[i]) continue;
				Showroom.Car c = Pick(i);
				if (c == null) continue;
				slotModel[i] = c.Model; soldDay[i] = 0; colorIdx[i] = -1; changed = true;
				GssiLog.Write("showroom: подиум " + (i + 1) + " ← " + c.Model);
			}
			if (pod[i] != null || slotQueued[i]) continue;
			Showroom.Car d = Def(slotModel[i]);
			if (d == null || !Have(d)) { slotModel[i] = ""; changed = true; continue; }
			slotQueued[i] = true;
			jobs.Add(new Job { Kind = 0, Idx = i, Name = d.Model, Limit = d.Heavy ? 14000 : 6000 });
		}
		if (changed) SaveSlots(st);
	}

	private void ClearHall()
	{
		for (int i = 0; i < Slots; i++)
		{
			try { if (pod[i] != null && pod[i].Exists()) pod[i].Delete(); } catch { }
			pod[i] = null; slotQueued[i] = false;
		}
		jobs.RemoveAll(j => j.Kind != 1);
		ClearExtras();
		if (lookSlot >= 0) { lookSlot = -1; }
		if (mode == 3) mode = 0;
	}

	private void ClearExtras()
	{
		foreach (Ped p in extras) { try { if (p != null && p.Exists()) p.Delete(); } catch { } }
		extras.Clear();
		jobs.RemoveAll(j => j.Kind == 2);
		extrasMade = false; extrasQueued = false;
	}

	private void EnsureExtras()
	{
		if (extrasMade || extrasQueued) return;
		extrasQueued = true;
		int[] near = { 0, 2, 3 };
		int vis = 2 + rnd.Next(2);
		for (int k = 0; k < vis; k++)
		{
			float[] s = Spots[near[k]];
			Vector3 at = TowardCentre(s, 3.2f);
			jobs.Add(new Job { Kind = 2, Name = VisitorModels[rnd.Next(VisitorModels.Length)], Pos = at, Head = s[3] + 180f, Scen = VisitorScen[k % VisitorScen.Length], Limit = 5000 });
		}
		float[] ms = Spots[4];
		jobs.Add(new Job { Kind = 2, Name = "s_m_y_xmech_01", Pos = TowardCentre(ms, 2.7f), Head = ms[3] + 90f, Scen = "WORLD_HUMAN_VEHICLE_MECHANIC", Limit = 5000 });
		Vector3 dk = Showroom.Desk;
		Vector3 dir = Showroom.Anchor - dk; dir.Z = 0f; dir.Normalize();
		jobs.Add(new Job { Kind = 2, Name = "a_m_m_business_01", Pos = new Vector3(dk.X + dir.X * 1.6f, dk.Y + dir.Y * 1.6f, dk.Z), Head = (float)(Math.Atan2(-dir.X, dir.Y) * 180.0 / Math.PI) + 180f, Scen = "WORLD_HUMAN_CLIPBOARD", Limit = 5000 });
	}

	private static Vector3 TowardCentre(float[] s, float dist)
	{
		Vector3 c = Showroom.Anchor;
		float dx = c.X - s[0], dy = c.Y - s[1];
		float len = (float)Math.Sqrt(dx * dx + dy * dy);
		if (len < 0.1f) len = 1f;
		return new Vector3(s[0] + dx / len * dist, s[1] + dy / len * dist, 26.42f);
	}

	private void FindDeskFloor()
	{
		Vector3 d = Showroom.Desk;
		OutputArgument o = new OutputArgument();
		float z = d.Z - 0.9f;
		if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, d.X, d.Y, d.Z + 1.0f, o, false, false))
		{
			float g = o.GetResult<float>();
			if (g < d.Z + 0.2f && g > d.Z - 2.5f) z = g;
		}
		deskFloor = new Vector3(d.X, d.Y, z);
		deskOk = true;
	}

	private void Loader(int now)
	{
		if (jobs.Count == 0) return;
		Job j = jobs[0];
		if (!j.Started)
		{
			j.Started = true; j.Start = now;
			try { j.M = j.Hash != 0 ? new Model(j.Hash) : new Model(j.Name); } catch { Fail(j, "модель не создана"); return; }
			if (!j.M.IsInCdImage || (j.Kind != 2 && !j.M.IsVehicle)) { Fail(j, "нет в игре"); return; }
		}
		if (!j.M.IsLoaded)
		{
			j.M.Request();
			if (now - j.Start > j.Limit) Fail(j, "не загрузилась за " + (j.Limit / 1000) + " с");
			return;
		}
		jobs.RemoveAt(0);
		try { Finish(j); }
		catch (Exception ex) { Err("создание " + j.Name, ex); }
		try { j.M.MarkAsNoLongerNeeded(); } catch { }
	}

	private void Fail(Job j, string why)
	{
		if (jobs.Count > 0 && jobs[0] == j) jobs.RemoveAt(0);
		GssiLog.Write("showroom: пропуск " + j.Name + " — " + why);
		try { if (j.M.IsValid) j.M.MarkAsNoLongerNeeded(); } catch { }
		if (j.Kind == 0)
		{
			slotQueued[j.Idx] = false;
			bad.Add(j.Name);
			slotModel[j.Idx] = ""; soldDay[j.Idx] = 0;
			try { PlayerState st = GssiLifeScript.Instance?.StateForMenu; if (st != null) SaveSlots(st); } catch { }
		}
		else if (j.Kind == 1 && j.Own != null) { j.Own.Queued = false; j.Own.RetryAt = Game.GameTime + 30000; }
	}

	private void Finish(Job j)
	{
		if (j.Kind == 0)
		{
			slotQueued[j.Idx] = false;
			int i = j.Idx;
			if (!SimeonShowroomScript.HallUp || slotModel[i] != j.Name || pod[i] != null) return;
			float[] c = Spots[i];
			Vehicle v = World.CreateVehicle(j.M, new Vector3(c[0], c[1], c[2]), c[3]);
			if (v == null || !v.Exists()) return;
			v.PlaceOnGround();
			Lock(v, true);
			v.DirtLevel = 0f;
			if (colorIdx[i] >= 0) ApplyColor(v, colorIdx[i]);
			pod[i] = v;
			GssiLog.Write("showroom: подиум " + (i + 1) + ": " + j.Name);
		}
		else if (j.Kind == 1)
		{
			Own o = j.Own;
			o.Queued = false;
			if (o == null || !mine.Contains(o) || (o.Veh != null && o.Veh.Exists())) return;
			Vehicle v = World.CreateVehicle(j.M, o.Pos, o.Head);
			if (v == null || !v.Exists()) { o.RetryAt = Game.GameTime + 30000; return; }
			try { VehicleSnapshot.Deserialize(o.Snap).Apply(v); } catch { }
			v.PlaceOnGround();
			v.IsPersistent = true;
			Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v.Handle, 5.0f);
			AttachBlip(o, v);
			o.Veh = v;
			try { MemoryGuard.TrackBought(v); } catch { }
			GssiLog.Write("showroom: своя машина " + o.Label + " на месте " + Inv(o.Pos.X) + "," + Inv(o.Pos.Y));
		}
		else
		{
			Ped p = World.CreatePed(j.M, j.Pos, j.Head);
			if (p == null || !p.Exists()) return;
			p.BlockPermanentEvents = true;
			p.IsPersistent = true;
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, p.Handle, j.Scen, 0, true);
			extras.Add(p);
			if (jobs.All(x => x.Kind != 2) && !extrasMade) { extrasMade = true; GssiLog.Write("showroom: в зале владельца людей " + extras.Count); }
		}
	}

	private static void Lock(Vehicle v, bool on)
	{
		v.LockStatus = on ? VehicleLockStatus.CannotEnter : VehicleLockStatus.Unlocked;
		v.IsInvincible = on;
		v.IsPositionFrozen = true;
		Function.Call(Hash.SET_VEHICLE_UNDRIVEABLE, v.Handle, true);
		Function.Call(Hash.SET_VEHICLE_ENGINE_ON, v.Handle, false, true, true);
	}

	private static void ApplyColor(Vehicle v, int idx)
	{
		int id = Showroom.ColorIds[idx];
		v.Mods.PrimaryColor = (VehicleColor)id;
		v.Mods.SecondaryColor = (VehicleColor)id;
		v.Mods.PearlescentColor = (VehicleColor)0;
	}

	private void AttachBlip(Own o, Vehicle v)
	{
		try
		{
			if (o.Blip != null && o.Blip.Exists()) o.Blip.Delete();
			try { Blip other = v.AttachedBlip; if (other != null && other.Exists()) other.Delete(); } catch { }
			Blip b = v.AddBlip();
			BlipReg.Add(b.Handle);
			b.Sprite = BlipSprite.PersonalVehicleCar;
			b.Name = o.Label;
			b.IsShortRange = false;
			OwnBlip.Style(b);
			o.Blip = b;
			if (o.SpotBlip != null && o.SpotBlip.Exists()) o.SpotBlip.Delete();
			o.SpotBlip = null;
		}
		catch { }
	}

	private void TrackOwn(PlayerState st, Ped me, int now)
	{
		int day = BusinessBank.DayNo;
		foreach (Own o in mine)
		{
			if (o.Veh != null)
			{
				if (!o.Veh.Exists()) { o.Veh = null; DropBlip(o); }
				else if (o.Veh.IsDead)
				{
					GssiLog.Write("showroom: машина разбита — " + o.Label + ", вернётся к салону на следующий день");
					o.DeadDay = day;
					o.Pos = new Vector3(Showroom.Delivery[0], Showroom.Delivery[1], Showroom.Delivery[2]); o.Head = Showroom.Delivery[3];
					o.Veh = null; DropBlip(o);
					st.Data[Showroom.Pfx + "car." + mine.IndexOf(o)] = Line(o);
				}
				else if (Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, o.Veh.Handle) != 0)
				{

					DropBlip(o);
				}
				else if (now >= o.NextPos)
				{
					o.NextPos = now + 4000;
					Vector3 p = o.Veh.Position;
					if (p.DistanceTo(o.Pos) > 3f) { o.Pos = p; o.Head = o.Veh.Heading; st.Data[Showroom.Pfx + "car." + mine.IndexOf(o)] = Line(o); }
					if (o.Blip == null || !o.Blip.Exists()) AttachBlip(o, o.Veh);
				}
				continue;
			}
			if (o.Queued) continue;
			if (o.DeadDay > 0 && day <= o.DeadDay) continue;

			if (now >= o.StoredAt)
			{
				o.StoredAt = now + 3000;
				if (o.ModelHash == 0) { try { o.ModelHash = VehicleSnapshot.Deserialize(o.Snap).ModelHash; } catch { } }
				o.StoredNow = OwnerGarages.IsStored(st, o.Plate, o.ModelHash);
			}
			Vehicle onStreet = LiveByPlate(now, o);
			if (onStreet != null)
			{
				onStreet.IsPersistent = true; o.Veh = onStreet; o.Pos = onStreet.Position; o.Head = onStreet.Heading;
				st.Data[Showroom.Pfx + "car." + mine.IndexOf(o)] = Line(o);
				try { if (o.SpotBlip != null && o.SpotBlip.Exists()) o.SpotBlip.Delete(); } catch { }
				o.SpotBlip = null;
				AttachBlip(o, onStreet);
				GssiLog.Write("showroom: своя машина " + o.Label + " найдена на улице");
				continue;
			}
			if (o.StoredNow)
			{
				try { if (o.SpotBlip != null && o.SpotBlip.Exists()) o.SpotBlip.Delete(); } catch { }
				o.SpotBlip = null;
				o.RetryAt = now + 5000;
				if (now >= garageNoteAt) { garageNoteAt = now + 120000; GssiLog.Write("showroom: " + o.Label + " стоит в гараже — значка и места у салона нет"); }
				continue;
			}
			float d = me.Position.DistanceTo(o.Pos);
			if (d > 320f)
			{
				if (o.SpotBlip == null || !o.SpotBlip.Exists())
				{
					Blip b = BlipReg.Make(o.Pos);
					b.Sprite = BlipSprite.PersonalVehicleCar; b.Scale = 0.8f; b.IsShortRange = false; b.Name = o.Label + " (стоит здесь)";
					OwnBlip.Style(b);
					o.SpotBlip = b;
				}
				continue;
			}
			if (d > 200f || now < o.RetryAt) continue;

			Vehicle found = null;
			try { found = World.GetNearbyVehicles(o.Pos, 14f).FirstOrDefault(v => v != null && v.Exists() && v.Mods.LicensePlate == o.Plate && v != me.CurrentVehicle && !pod.Contains(v) && Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, v.Handle) == 0); } catch { }

			if (found == null && !string.IsNullOrEmpty(o.Plate) && o.Plate.Trim().Length >= 4)
			{
				try { found = World.GetAllVehicles().FirstOrDefault(v => v != null && v.Exists() && !v.IsDead && v.Mods.LicensePlate == o.Plate && !pod.Contains(v) && Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, v.Handle) == 0); } catch { }
			}
			if (found != null)
			{
				found.IsPersistent = true; o.Veh = found; AttachBlip(o, found);
				GssiLog.Write("showroom: нашёл свою машину " + o.Label + " на месте");
				continue;
			}
			if (!string.IsNullOrEmpty(o.Plate) && o.Plate.Trim().Length >= 4)
			{
				bool stored = false;
				string own = Showroom.Pfx + "car."; string b64 = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(o.Plate));
				try
				{
					foreach (KeyValuePair<string, string> kv in st.Data)
					{
						if (kv.Key.StartsWith(own) || string.IsNullOrEmpty(kv.Value) || kv.Value.IndexOf(b64, StringComparison.Ordinal) < 0) continue;
						stored = true; break;
					}
				}
				catch { }
				if (stored)
				{
					o.RetryAt = now + 5000;
					if (now >= garageNoteAt) { garageNoteAt = now + 120000; GssiLog.Write("showroom: " + o.Label + " стоит в гараже бизнеса — у входа не создаю"); }
					continue;
				}
			}
			if (o.DeadDay > 0) { o.DeadDay = 0; st.Data[Showroom.Pfx + "car." + mine.IndexOf(o)] = Line(o); }
			o.Queued = true;
			o.Pos = FreeSpot(o.Pos, ref o.Head);
			jobs.Add(new Job { Kind = 1, Name = o.Label, Hash = VehicleSnapshot.Deserialize(o.Snap).ModelHash, Own = o, Limit = 12000 });
		}
		if (now >= nextSave) { nextSave = now + 20000; }
	}

	private int garageNoteAt;

	private readonly Dictionary<string, Vehicle> plateCache = new Dictionary<string, Vehicle>();
	private int plateCacheAt;

	private Vehicle LiveByPlate(int now, Own o)
	{
		if (string.IsNullOrEmpty(o.Plate) || o.Plate.Trim().Length < 4) return null;
		if (now >= plateCacheAt)
		{
			plateCacheAt = now + 2000;
			plateCache.Clear();
			try
			{
				foreach (Vehicle v in World.GetAllVehicles())
				{
					if (v == null || !v.Exists() || v.IsDead || pod.Contains(v)) continue;
					if (Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, v.Handle) != 0) continue;
					string p = (v.Mods.LicensePlate ?? "").Trim().ToUpperInvariant();
					if (p.Length >= 4 && !plateCache.ContainsKey(p)) plateCache[p] = v;
				}
			}
			catch { }
		}
		return plateCache.TryGetValue(o.Plate.Trim().ToUpperInvariant(), out Vehicle f) && f != null && f.Exists() ? f : null;
	}

	internal static List<KeyValuePair<Vehicle, string>> StreetCars()
	{
		var res = new List<KeyValuePair<Vehicle, string>>();
		ShowroomShopScript s = inst;
		if (s == null) return res;
		foreach (Own o in s.mine)
		{
			try
			{
				if (o.Veh != null && o.Veh.Exists() && !o.Veh.IsDead && Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, o.Veh.Handle) == 0) res.Add(new KeyValuePair<Vehicle, string>(o.Veh, o.Label));
			}
			catch { }
		}
		return res;
	}

	private void DropBlip(Own o)
	{
		try { if (o.Blip != null && o.Blip.Exists()) o.Blip.Delete(); } catch { }
		o.Blip = null;
	}

	private Vector3 FreeSpot(Vector3 want, ref float head)
	{
		Vector3[] offs = { Vector3.Zero, new Vector3(-7f, -3f, 0f), new Vector3(7f, 3f, 0f), new Vector3(-14f, -6f, 0f), new Vector3(14f, 6f, 0f), new Vector3(0f, 8f, 0f), new Vector3(0f, -8f, 0f) };
		foreach (Vector3 off in offs)
		{
			Vector3 p = want + off;
			try { if (World.GetNearbyVehicles(p, 3.6f).Length == 0) return p; } catch { return want; }
		}
		return want;
	}

	private int NearSlot(Ped me)
	{
		Vector3 p = me.Position;
		int best = -1; float bd = 3f;
		for (int i = 0; i < Slots; i++)
		{
			if (pod[i] == null || !pod[i].Exists()) continue;
			float dx = p.X - pod[i].Position.X, dy = p.Y - pod[i].Position.Y;
			float d = (float)Math.Sqrt(dx * dx + dy * dy);
			if (d < bd && Math.Abs(p.Z - pod[i].Position.Z) < 3.2f) { bd = d; best = i; }
		}
		return best;
	}

	private void Fast(PlayerState st, Ped me, int now)
	{
		if (!SimeonShowroomScript.HallUp) return;
		Vector3 pos = me.Position;
		bool blocked = me.IsInVehicle() || me.IsInCombat || me.IsRagdoll || me.IsFalling || now < coolUntil || GssiHint.ModWindowOpen;
		bool owned = Showroom.Owned();

		if (deskOk)
		{
			float dx = pos.X - deskFloor.X, dy = pos.Y - deskFloor.Y;
			float d2 = dx * dx + dy * dy;
			if (d2 < 30f * 30f)
			{
				World.DrawMarker(MarkerType.Cylinder, new Vector3(deskFloor.X, deskFloor.Y, deskFloor.Z - 0.05f), Vector3.Zero, Vector3.Zero, new Vector3(1.4f, 1.4f, 0.6f),
					owned ? System.Drawing.Color.FromArgb(110, 90, 150, 240) : System.Drawing.Color.FromArgb(110, 240, 200, 80));
				if (!blocked && d2 <= 2.0f * 2.0f && Math.Abs(pos.Z - deskFloor.Z) < 3f)
				{
					GssiHint.Frame(owned ? "~INPUT_CONTEXT~ Автосалон: управляющий" : "~INPUT_CONTEXT~ Продаётся: " + Showroom.Name + " — " + Showroom.Money(Showroom.Price));
					if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("showroom-open", 800)) Open(owned ? 2 : 1, -1, now);
					return;
				}
			}
		}
		if (blocked) return;
		int s = NearSlot(me);
		if (s < 0) return;
		Showroom.Car c = Def(slotModel[s]);
		if (c == null) return;
		long pr = Showroom.PriceFor(c);
		GssiHint.Frame("~INPUT_CONTEXT~ " + c.Name + ", " + Showroom.Money(pr) + (owned ? " (−" + Showroom.DiscountPct + "%)" : ""));
		if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("showroom-car", 800)) Open(3, s, now);
	}

	private void Open(int m, int slot, int now)
	{
		mode = m; menuSlot = slot; sel = 0; menuAt = now; cancelPrev = true; note = "";
	}

	private void MenuTick(PlayerState st, Ped me, int now)
	{
		Game.DisableControlThisFrame(Control.Phone);
		Game.DisableControlThisFrame(Control.Attack);
		Game.DisableControlThisFrame(Control.Aim);
		Game.DisableControlThisFrame(Control.Context);
		Game.DisableControlThisFrame(Control.FrontendPause);
		Game.DisableControlThisFrame(Control.FrontendPauseAlternate);
		if (now - menuAt > 90000 || me.IsInVehicle() || !SimeonShowroomScript.HallUp) { mode = 0; return; }
		bool cancel = Game.IsKeyPressed(Keys.RButton) || Game.IsKeyPressed(Keys.Back) || Game.IsControlJustPressed(Control.FrontendCancel);
		bool cancelFresh = cancel && !cancelPrev;
		cancelPrev = cancel;
		if (cancelFresh) { mode = 0; coolUntil = now + 600; return; }
		Vector3 at = mode == 3 && menuSlot >= 0 && pod[menuSlot] != null && pod[menuSlot].Exists() ? pod[menuSlot].Position : deskFloor;
		float dx = me.Position.X - at.X, dy = me.Position.Y - at.Y;
		if (dx * dx + dy * dy > 4.5f * 4.5f) { mode = 0; return; }
		bool up = Game.IsControlJustPressed(Control.FrontendUp), down = Game.IsControlJustPressed(Control.FrontendDown);
		bool ok = Game.IsControlJustPressed(Control.FrontendAccept) && ClickGuard.Allow("showroom-pick", 500);
		string noteLine = now < noteUntil && note.Length > 0 ? "~n~" + note : "";

		if (mode == 1)
		{
			if (Showroom.Owned()) { mode = 0; return; }
			long bank = st.Bank;
			GssiHint.Menu("ПРОДАЁТСЯ~n~" + Showroom.Name + "~n~" + Showroom.Desc + "~n~Цена: " + Showroom.Money(Showroom.Price) + "~n~Ваши деньги: " + Showroom.Money(bank)
				+ (bank < Showroom.Price ? " ~r~(не хватает)~s~" : "") + noteLine + "~n~Enter — купить, Backspace — отмена");
			if (!ok) return;
			string err = Showroom.Buy(st);
			if (err == null)
			{
				mode = 0;
				GssiNotify.Purchase("~g~Куплено: " + Showroom.Name + "~s~. Списано " + Showroom.Money(Showroom.Price));
				nextBlip = 0;
			}
			else GssiNotify.Purchase("~r~" + err);
			return;
		}
		if (mode == 2)
		{
			if (up || down) sel = 1 - sel;
			long safe = BusinessBank.SafeOf(Showroom.BizId);
			string l0 = (sel == 0 ? "~y~> " : "  ") + "Забрать из сейфа салона: " + Showroom.Money(safe) + "~s~";
			string l1 = (sel == 1 ? "~y~> " : "  ") + "Закрыть~s~";
			GssiHint.Menu("АВТОСАЛОН ПИЛЛБОКС-ХИЛЛ — ВАШ~n~Доход: 8 000–14 000 за игровой день, идёт в банк бизнеса~n~В сейфе салона: " + Showroom.Money(safe)
				+ "~n~Продаж клиентам: " + Stat(st, "dsales") + " на " + Showroom.Money(Stat(st, "drev")) + "~n~Ваших покупок: " + Stat(st, "mybuys") + " на " + Showroom.Money(Stat(st, "myspent"))
				+ " (скидка " + Showroom.DiscountPct + "% сберегла " + Showroom.Money(Stat(st, "saved")) + ")~n~Своих машин из салона: " + mine.Count + noteLine + "~n~" + l0 + "~n~" + l1 + "~n~~c~↑↓ — выбор, Enter — выполнить, ПКМ — закрыть");
			if (!ok) return;
			if (sel == 1) { mode = 0; coolUntil = now + 600; return; }
			long got = BusinessBank.Withdraw(Showroom.BizId, 0);
			note = got > 0 ? "Забрано на личный счёт: " + Showroom.Money(got) : "В сейфе пока пусто";
			noteUntil = now + 4000;
			return;
		}
		if (mode == 3) CarMenu(st, me, now, up, down, ok, noteLine);
		else mode = 0;
	}

	private void CarMenu(PlayerState st, Ped me, int now, bool up, bool down, bool ok, string noteLine)
	{
		int s = menuSlot;
		if (s < 0 || pod[s] == null || !pod[s].Exists()) { mode = 0; return; }
		Showroom.Car c = Def(slotModel[s]);
		if (c == null) { mode = 0; return; }
		if (up) sel = (sel + 4) % 5;
		if (down) sel = (sel + 1) % 5;
		bool owned = Showroom.Owned();
		long pr = Showroom.PriceFor(c);
		long bank = st.Bank;
		string col = colorIdx[s] < 0 ? "заводской" : Showroom.ColorNames[colorIdx[s]];
		string[] rows =
		{
			"Купить за " + Showroom.Money(pr) + (bank < pr ? " (не хватает)" : ""),
			"Посмотреть внутри",
			"Тест-драйв (2 минуты, бесплатно)",
			"Цвет: " + col + " (Enter — следующий)",
			"Назад"
		};
		string body = "";
		for (int i = 0; i < rows.Length; i++) body += "~n~" + (i == sel ? "~y~> " : "  ") + rows[i] + "~s~";
		GssiHint.Menu("АВТОСАЛОН · " + c.Class + "~n~" + c.Name + "~n~Цена: " + Showroom.Money(c.Price) + (owned ? "; вам со скидкой " + Showroom.DiscountPct + "%: " + Showroom.Money(pr) : "")
			+ "~n~Ваши деньги: " + Showroom.Money(bank) + noteLine + body + "~n~~c~↑↓ — выбор, Enter — выполнить, ПКМ — назад");
		if (!ok) return;
		switch (sel)
		{
		case 0: BuyCar(st, s, c, pr, now); break;
		case 1: StartLook(me, s, now); break;
		case 2:
			{ string terr = TestDriveScript.Start(c.Model, colorIdx[s] >= 0 ? Showroom.ColorIds[colorIdx[s]] : -1); if (terr != null) { note = terr; noteUntil = now + 3000; } else { mode = 0; coolUntil = now + 1500; } }
			break;
		case 3:
			colorIdx[s] = colorIdx[s] + 1 >= Showroom.ColorIds.Length ? -1 : colorIdx[s] + 1;
			if (colorIdx[s] >= 0) ApplyColor(pod[s], colorIdx[s]);
			else Function.Call(Hash.SET_VEHICLE_COLOUR_COMBINATION, pod[s].Handle, 0);
			break;
		default: mode = 0; coolUntil = now + 600; break;
		}
	}

	private void BuyCar(PlayerState st, int s, Showroom.Car c, long price, int now)
	{
		if (st.Bank < price) { GssiNotify.Purchase("~r~Не хватает денег: нужно " + Showroom.Money(price) + ", на личном счёте " + Showroom.Money(st.Bank)); return; }
		Vehicle pv = pod[s];
		VehicleSnapshot snap = VehicleSnapshot.Capture(pv);
		string plate = "GSSI" + rnd.Next(1000, 9999).ToString(CultureInfo.InvariantCulture);
		snap.Plate = plate;
		Own o = new Own { Snap = snap.Serialize(), Plate = plate, Label = c.Name, Head = Showroom.Delivery[3], Pos = new Vector3(Showroom.Delivery[0], Showroom.Delivery[1], Showroom.Delivery[2]) };
		o.Pos = FreeSpot(o.Pos, ref o.Head);
		st.Bank -= price;
		mine.Add(o);
		o.Queued = true;
		jobs.Add(new Job { Kind = 1, Name = c.Model, Own = o, Limit = c.Heavy ? 16000 : 10000 });
		try { pv.Delete(); } catch { }
		pod[s] = null; slotModel[s] = ""; soldDay[s] = BusinessBank.DayNo; colorIdx[s] = -1;
		AddStat(st, "mybuys", 1); AddStat(st, "myspent", price); AddStat(st, "saved", c.Price - price);
		SaveSlots(st); SaveCars(st);
		GssiLog.Write("showroom: куплена " + c.Model + " за " + price.ToString(CultureInfo.InvariantCulture) + " (цена " + c.Price.ToString(CultureInfo.InvariantCulture) + ", скидка владельца " + (c.Price - price).ToString(CultureInfo.InvariantCulture) + ")");
		Showroom.Persist();
		GssiNotify.Purchase("~g~Куплено: " + c.Name + "~s~. Списано " + Showroom.Money(price) + ". Машина ждёт у входа в салон (метка на карте).");
		mode = 0; coolUntil = now + 600;
	}

	private void StartLook(Ped me, int s, int now)
	{
		Vehicle v = pod[s];
		v.LockStatus = VehicleLockStatus.Unlocked;
		v.IsPositionFrozen = true;
		Function.Call(Hash.SET_VEHICLE_UNDRIVEABLE, v.Handle, true);
		me.SetIntoVehicle(v, VehicleSeat.Driver);
		lookSlot = s; lookAt = now;
		mode = 0;
	}

	private void LookTick(Ped me, int now)
	{
		Vehicle v = pod[lookSlot];
		if (v == null || !v.Exists()) { lookSlot = -1; return; }
		Function.Call(Hash.SET_VEHICLE_ENGINE_ON, v.Handle, false, true, true);
		v.IsEngineRunning = false;
		if (me.CurrentVehicle == v)
		{
			GssiHint.Frame("~INPUT_VEH_EXIT~ — выйти. Двигатель в салоне не заводится", false);
			return;
		}
		if (now - lookAt < 1500) return;
		EndLook(me, true);
	}

	private void EndLook(Ped me, bool reopen)
	{
		int s = lookSlot;
		lookSlot = -1;
		if (s < 0) return;
		Vehicle v = pod[s];
		if (v != null && v.Exists())
		{
			float[] c = Spots[s];
			v.IsPositionFrozen = false;
			v.Position = new Vector3(c[0], c[1], c[2]);
			v.Heading = c[3];
			v.PlaceOnGround();
			Lock(v, true);
		}
		if (reopen && me != null && me.Exists()) Open(3, s, Game.GameTime);
	}
}
