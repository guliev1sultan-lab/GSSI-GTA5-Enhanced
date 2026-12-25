using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using GTA;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class Assistants
{
	internal const int WagePerHour = NpcDelivery.WagePerHour;
	internal const int BonusMin = NpcDelivery.BonusMin, BonusMax = NpcDelivery.BonusMax;
	internal const int MaxAssistJobs = 8;
	private const int DefaultStaff = 2;
	private const int ReplaceMs = 45000;
	private const int StallMs = 15 * 60 * 1000;
	private const int RemindHours = 24;

	internal const int Prod = 0, Wh = 1, Sup = 2;
	internal static readonly string[] Key = { "prod", "wh", "sup" };
	internal static readonly string[] Title = { "Управляющий закупок", "Управляющий продаж", "Помощник по расходникам" };
	internal static readonly string[] Roles = { "закупки", "продажи", "расходники" };
	private static readonly string[] Names = { "Марат", "Денис", "Ильхам" };
	private static readonly string[] Models = { "A_M_Y_Business_02,A_M_Y_Business_01", "A_M_Y_Business_03,A_M_Y_Business_02", "A_M_Y_Business_01,A_M_Y_Business_03" };
	internal static readonly string[] FullWord = { "Все склады на уровне", "Все склады полные", "Все расходники в запасе" };

	internal const int ModeAsk = 0, ModeAll = 1, ModeTrickle = 2, ModePause = 3;
	internal static readonly string[] ModeName = { "не выбран", "продать всё", "по чуть-чуть", "пауза" };

	internal const int Working = 0, Asking = 1, Holding = 2, Selling = 3;

	internal sealed class Check
	{
		public long Spent, Crew, Own, Bonus, Sold, SaleCrew, Washed, WashFee;
		public int Trips, Done, Lost;
	}

	internal sealed class Helper
	{
		public int Idx;
		public bool Hired, Paused, WashPaused;
		public int Phase;
		public Check Cur = new Check();
		public string Last = "";
		public string Note = "";
		public int HoursSinceAsk;
		public int CheckHours;
		public bool Asked;
		public int Resume = Asking;
		public readonly List<string> SaleQueue = new List<string>();
		public string Name => Names[Idx];
		public string Title => Assistants.Title[Idx];
		public string Role => Assistants.Roles[Idx];
		public string Tag => Name + " · " + Role;
	}

	private sealed class Trip
	{
		public int Who;
		public bool Sale;
		public string BizId, Label, Effect;
		public long Cost;
	}

	private static readonly Dictionary<string, int> hireDue = new Dictionary<string, int>();
	private static readonly Dictionary<string, int> noticeAt = new Dictionary<string, int>();
	private static int supRr, sellRr;
	internal static readonly Helper[] H = { new Helper { Idx = 0 }, new Helper { Idx = 1 }, new Helper { Idx = 2 } };
	private static readonly List<Trip> trips = new List<Trip>();
	private static readonly Dictionary<string, int> stockSeen = new Dictionary<string, int>();
	private static readonly Dictionary<string, int> stockAt = new Dictionary<string, int>();
	private static readonly Dictionary<string, int> quietUntil = new Dictionary<string, int>();
	private static readonly Random rnd = new Random();
	private static PlayerState state;
	private static Action saveFn;
	private static bool loaded, hooked;
	private static int lastHour = -1;

	private static string washCat = "";
	private static long washAmt, washClean;
	private static int nextClock, nextWork, nextCheck, nextSale;

	private static int askWho = -1, askUntil;
	internal static bool AskOpen => askWho >= 0 && Game.GameTime <= askUntil;
	private static bool yWas, nWas;

	internal static bool OwnsOffice(PlayerState s) => s != null && s.Businesses.Values.Any(b => b.Owned && b.Category == "ceo_office");

	private static List<Helper> HiredList() => H.Where(h => h.Hired).ToList();

	internal static int SeatsWanted()
	{
		EnsureLoaded(GssiLedger.State);
		return HiredList().Count;
	}

	internal static bool OnDuty(string place, int seat)
	{
		if (place != "office" || !OwnsOffice(GssiLedger.State)) return false;
		return seat >= 0 && seat < HiredList().Count;
	}

	internal static void LookOf(string place, int seat, out string[] models, out bool female)
	{
		female = false;
		var l = HiredList();
		models = seat >= 0 && seat < l.Count ? Models[l[seat].Idx].Split(',') : new[] { "A_M_Y_Business_02" };
	}

	internal static bool HasSupply(BusinessState b)
	{
		if (b == null || !b.Owned) return false;
		string c = b.Category;
		if (McExtras.TypeOf(c) >= 0) return true;
		switch (c)
		{
			case "bunker": case "acid_lab": case "hangar": case "cargo_wh": case "vehicle_wh": case "nightclub": case "salvage_yard": return true;
			case "garment_factory": return OwnerPicks.Mech("garment_factory", "supply");
			case "carwash": return OwnerPicks.Mech("carwash", "supply") && !SimpleBiz.Is(c);
		}
		return false;
	}

	internal static bool HasSale(BusinessState b)
	{
		if (b == null || !b.Owned) return false;
		string c = b.Category;
		if (McExtras.TypeOf(c) >= 0) return true;
		switch (c)
		{
			case "bunker": case "acid_lab": case "hangar": case "cargo_wh": case "vehicle_wh": case "nightclub": case "garment_factory": return true;
		}
		return false;
	}

	internal static bool Mine(int who, BusinessState b)
	{
		if (b == null || !b.Owned) return false;
		if (who == Sup) return Consumable(b, out _, out _, out _);
		return who == Wh ? HasSale(b) : HasSupply(b);
	}

	internal static bool Consumable(BusinessState b, out string what, out int unitPrice, out int minUse)
	{
		what = null; unitPrice = 0; minUse = 0;
		if (b == null || !b.Owned) return false;
		if (SimpleBiz.Is(b.Category)) return false;
		switch (b.Category)
		{
			case "garment_factory": if (!OwnerPicks.Mech("garment_factory", "supply")) return false; what = "ткань"; unitPrice = 150; minUse = 2; return true;
			case "carwash": if (!OwnerPicks.Mech("carwash", "supply")) return false; what = "моющие средства"; unitPrice = 100; minUse = 1; return true;
			case "auto_shop": if (!OwnerPicks.Mech("auto_shop", "supply")) return false; what = "запчасти"; unitPrice = 500; minUse = 10; return true;
		}
		return false;
	}

	private static bool SupOwns(BusinessState b) => H[Sup].Hired && Consumable(b, out _, out _, out _);

	internal static string SupState(BusinessState b)
	{
		return Consumable(b, out string what, out _, out _) ? what + " " + Math.Max(0, b.Supplies) + "%" : "";
	}

	private static void SupplyStep(PlayerState s, Action save)
	{
		Helper a = H[Sup];
		if (!a.Hired || a.Paused) return;
		foreach (BusinessState b in Of(s, Sup))
		{
			if (!Consumable(b, out string what, out int unit, out int minUse) || b.Supplies >= minUse) continue;
			int before = Math.Max(0, b.Supplies);
			long cost = (long)(70 - before) * unit;
			if (!BusinessBank.CanSpend(GssiLedger.KeyOf(b), cost)) { a.Note = "не хватает денег на " + what + " $" + cost.ToString("N0"); Quiet(a, b, a.Note); continue; }
			GssiLedger.Expense(b, cost, "Закупка: " + what + " (помощник)");
			b.Supplies = 70;
			a.Cur.Spent += cost;
			a.Note = "заказал " + what + " (" + BizName(b) + ") до 70%";
			GssiNotify.Job(a.Tag, "заказал " + what + ", " + BizName(b) + " до 70% — $" + cost.ToString("N0"));
			GssiLog.Write("assistant supplies: " + BizName(b) + " " + what + " " + before + " -> 70%, $" + cost);
			SaveAll(s);
			try { save(); } catch { }
		}
	}

	internal static List<BusinessState> Of(PlayerState s, int who) =>
		s == null ? new List<BusinessState>() : s.Businesses.Values.Where(b => Mine(who, b)).OrderBy(b => b.Category).ThenBy(b => b.Location).ToList();

	internal static string BizName(BusinessState b)
	{
		int mc = McExtras.TypeOf(b.Category);
		if (mc >= 0) return McFactoryCatalog.Factories[mc].Name;
		switch (b.Category)
		{
			case "cargo_wh": return "склад спецгруза" + (b.Location >= 0 && b.Location < CargoCore.Names.Length ? " (" + CargoCore.Names[b.Location] + ")" : "");
			case "vehicle_wh": return "автосклад";
			case "nightclub": return "склад ночного клуба";
			case "bunker": return "бункер";
			case "hangar": return "ангар";
			case "garment_factory": return "швейная фабрика";
			case "carwash": return "автомойка";
			case "salvage_yard": return "свалка";
			case "acid_lab": return "кислотная лаборатория";
			case "auto_shop": return "автомастерская";
		}
		return b.Category;
	}

	private static int ProductCap(BusinessState b)
	{
		string c = b.Category;
		int mc = McExtras.TypeOf(c);
		if (mc >= 0) return McProduction.Table[mc].Capacity;
		switch (c)
		{
			case "bunker": return 100;
			case "acid_lab": return AcidCore.ProductCap;
			case "garment_factory": return 100;
		}
		return -1;
	}

	private static int VCars(PlayerState s) => s.Data.TryGetValue("vcargo.cars", out string cars) && cars.Length > 0 ? cars.Split(',').Length : 0;

	private static bool CanAdd(PlayerState s, BusinessState b)
	{
		if (SupOwns(b)) return false;
		if (!LaptopExtras.FetchInfo(s, b, out string fx, out _, out _)) return false;
		string[] p = fx.Split(':');
		if (p[0] == "sup" && p.Length >= 3 && int.TryParse(p[2], out int n) && b.Supplies > 100 - n) return false;
		return true;
	}

	internal static bool Full(PlayerState s, BusinessState b)
	{
		try
		{
			if (b.Category == "nightclub") return ClubFull(s, b);
			if (CanAdd(s, b)) return false;
			int cap = ProductCap(b);
			if (cap <= 0) return true;
			if (b.Stock >= cap) return true;

			int now = Game.GameTime;
			if (!stockSeen.TryGetValue(b.Id, out int seen) || b.Stock > seen || !stockAt.ContainsKey(b.Id))
			{
				stockSeen[b.Id] = b.Stock;
				stockAt[b.Id] = now;
				return false;
			}
			if (b.Stock < seen) { stockSeen[b.Id] = b.Stock; stockAt[b.Id] = now; return false; }
			return now - stockAt[b.Id] > StallMs;
		}
		catch (Exception ex) { GssiLog.Write("assistant: full " + b.Id + " " + ex.Message); return true; }
	}

	private static bool ClubFull(PlayerState s, BusinessState b)
	{
		int[] st = NightclubCore.Stock(s, b);
		for (int g = 0; g < st.Length && g < 7; g++)
		{
			if (!NightclubCore.SourceOwned(s, g)) continue;
			if (st[g] < NightclubCore.Capacity(b, g)) return false;
		}
		return true;
	}

	internal static string State(PlayerState s, BusinessState b)
	{
		try
		{
			string c = b.Category;
			int cap = ProductCap(b);
			string r;
			if (c == "nightclub")
			{
				int sum = NightclubCore.Stock(s, b).Sum(), tot = Math.Max(1, NightclubCore.TotalCapacity(b));
				r = "товар " + sum * 100 / tot + "%";
			}
			else if (c == "cargo_wh") r = "груз " + b.Stock + "/" + CargoCore.Capacity[CargoCore.SizeOf(b.Location)] + " ящ.";
			else if (c == "vehicle_wh") r = "машин " + VCars(s) + "/" + VehicleCargoCore.Capacity;
			else if (c == "hangar") r = "груз " + HangarCore.Total(HangarCore.Cargo(s, b)) + "/50 ящ.";
			else if (c == "salvage_yard") r = SalvageTow.FreeLift(s, b) >= 0 ? "есть свободный подъёмник" : "подъёмники заняты";
			else r = "сырьё " + Math.Max(0, b.Supplies) + "%" + (cap > 0 ? ", товар " + Math.Min(100, b.Stock * 100 / cap) + "%" : "");
			return r + (Full(s, b) ? " — полон" : "");
		}
		catch { return ""; }
	}

	internal static bool HasGoods(PlayerState s, int who) => who != Sup && Of(s, who).Any(b => Saleable(s, b));

	private static bool Saleable(PlayerState s, BusinessState b)
	{
		if (b.Category == "vehicle_wh") return VCars(s) > 0;
		return LaptopExtras.CourierInfo(s, b, out _, out _, out _, out _);
	}

	internal static void Tick(PlayerState s, Action save)
	{
		if (s == null) return;
		state = s;
		saveFn = save;
		EnsureLoaded(s);
		Hook();
		try { AssistantsMenu.Tick(s, save); } catch (Exception ex) { GssiLog.Write("assistant: menu " + ex.Message); }
		int now = Game.GameTime;
		if (now < 20000) return;
		try { AskTick(s, save); } catch (Exception ex) { GssiLog.Write("assistant: ask " + ex.Message); }
		if (now >= nextClock)
		{
			nextClock = now + 1000;
			try { Clock(s, save); } catch (Exception ex) { GssiLog.Write("assistant: clock " + ex.Message); }
		}
		if (now >= nextCheck)
		{
			nextCheck = now + 2000;
			try { CheckTrips(s, save); } catch (Exception ex) { GssiLog.Write("assistant: check " + ex.Message); }
		}
		Ped me = Game.Player.Character;
		bool alive = me != null && me.Exists() && !me.IsDead && !Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS);
		if (!alive || !OwnsOffice(s)) return;
		if (now >= nextSale)
		{
			nextSale = now + 4000;
			try { SaleWork(s, save); } catch (Exception ex) { GssiLog.Write("assistant: sale " + ex.Message); }
		}
		if (now >= nextWork)
		{
			nextWork = now + 8000;
			try { Work(s, save); } catch (Exception ex) { GssiLog.Write("assistant: work " + ex.Message); }
		}
	}

	internal static void Cleanup()
	{
		try { AssistantsMenu.Close(); } catch { }
	}

	private static void Clock(PlayerState s, Action save)
	{
		int h = Function.Call<int>(Hash.GET_CLOCK_HOURS);
		if (lastHour < 0) { lastHour = h; return; }
		if (h == lastHour) return;
		int delta = (h - lastHour + 24) % 24;
		lastHour = h;
		if (delta > 12)
		{
			GssiLog.Write("assistant: часы прыгнули на " + delta + " ч, без списаний");
			return;
		}
		bool office = OwnsOffice(s);
		foreach (Helper a in H)
		{
			if (!a.Hired || !office) continue;
			long pay = (long)WagePerHour * delta;
			a.Cur.Own += pay;
			GssiLedger.Expense("ceo_office", pay, a.Title + " " + a.Name + ": зарплата за игровой час");
				if (a.Idx != Sup && a.Phase != Selling && !trips.Any(x => x.Who == a.Idx))
				{
					a.CheckHours += delta;
					if (a.CheckHours >= 24 && (a.Cur.Trips > 0 || a.Cur.Sold > 0))
					{
						a.CheckHours = 0;
						a.Last = DateTime.Now.ToString("dd.MM HH:mm", CultureInfo.InvariantCulture) + " — за игровой день: " + CheckText(a.Cur) + (a.Cur.Sold > 0 ? " Продано на $" + a.Cur.Sold.ToString("N0") + "." : "");
						a.Cur = new Check();
					}
				}
			if (a.Phase == Asking || a.Phase == Holding)
			{
				a.HoursSinceAsk += delta;
				if (a.HoursSinceAsk >= RemindHours)
				{
					a.HoursSinceAsk = 0;
					Say(a, FullWord[a.Idx] + ". " + CheckShort(a.Cur) + " Продать? (Y — да, N — нет)", true);
					Popup(a);
				}
			}
		}
		GssiLog.Write("assistant: час прошёл (" + h + ":00), зарплата помощникам");
		SaveAll(s);
		try { save(); } catch { }
	}

	internal static int GlobalFill(PlayerState s) => s != null && s.Data.TryGetValue("assistant.fill", out string v) && I(v) >= 10 ? Math.Min(100, I(v)) : 70;
	internal static void SetGlobalFill(PlayerState s, int pct) { if (s != null) s.Data["assistant.fill"] = pct.ToString(CultureInfo.InvariantCulture); }

	internal static int OwnFill(PlayerState s, BusinessState b) => s != null && s.Data.TryGetValue("assistant.fill." + b.Id, out string v) ? I(v) : 0;
	internal static void SetOwnFill(PlayerState s, BusinessState b, int pct) { if (pct <= 0) s.Data.Remove("assistant.fill." + b.Id); else s.Data["assistant.fill." + b.Id] = pct.ToString(CultureInfo.InvariantCulture); }
	internal static int TargetFor(PlayerState s, BusinessState b) { int o = OwnFill(s, b); return o > 0 ? o : GlobalFill(s); }
	internal static int NextFill(int pct) => pct == 50 ? 70 : pct == 70 ? 100 : 50;
	internal static int SellMode(PlayerState s) => s != null && s.Data.TryGetValue("assistant.sellmode", out string v) ? Math.Max(0, Math.Min(3, I(v))) : ModeAsk;

	internal static void SetSellMode(PlayerState s, int mode)
	{
		s.Data["assistant.sellmode"] = mode.ToString(CultureInfo.InvariantCulture);
		Helper a = H[Wh];
		if (a.Phase == Asking || a.Phase == Holding) { a.Phase = Working; if (askWho == Wh) askWho = -1; }
		a.Note = "режим продаж: " + ModeName[mode];
		GssiLog.Write("assistant: wh режим продаж " + ModeName[mode]);
	}

	internal static int[] Staff(PlayerState s, BusinessState b)
	{
		if (s != null && b != null && s.Data.TryGetValue("assistant.staff." + b.Id, out string v) && !string.IsNullOrEmpty(v))
		{
			string[] p = v.Split('|');
			return new[] { Math.Max(0, I(p[0])), p.Length > 1 ? Math.Max(0, I(p[1])) : 0 };
		}
		return new[] { 0, 0 };
	}

	private static void SetStaff(PlayerState s, BusinessState b, int sup, int sell) =>
		s.Data["assistant.staff." + b.Id] = sup.ToString(CultureInfo.InvariantCulture) + "|" + sell.ToString(CultureInfo.InvariantCulture);

	private static void StaffPass(PlayerState s, Action save)
	{
		int now = Game.GameTime;
		bool changed = false;
		var newS = new List<string>(); var newL = new List<string>(); var replS = new List<string>(); var replL = new List<string>();
		foreach (BusinessState b in s.Businesses.Values.Where(x => x.Owned).ToList())
		{
			int[] st = Staff(s, b);
			int[] w = { st[0], st[1] };
			for (int r = 0; r < 2; r++)
			{
				bool want = r == 0 ? H[Prod].Hired && HasSupply(b) : H[Wh].Hired && HasSale(b);
				if (!want || w[r] >= DefaultStaff) continue;
				string hk = b.Id + "|" + r;
				if (hireDue.TryGetValue(hk, out int due))
				{
					if (now < due) continue;
					hireDue.Remove(hk);
					w[r]++;
					(r == 0 ? replS : replL).Add(BizName(b));
				}
				else
				{
					w[r] = DefaultStaff;
					(r == 0 ? newS : newL).Add(BizName(b));
				}
			}
			if (w[0] != st[0] || w[1] != st[1]) { SetStaff(s, b, w[0], w[1]); changed = true; }
		}
		if (!changed) return;
		if (newS.Count > 0) GssiNotify.Job(H[Prod].Tag, "нанял снабженцев: " + JoinShort(newS));
		if (newL.Count > 0) GssiNotify.Job(H[Wh].Tag, "нанял продавцов: " + JoinShort(newL));
		if (replS.Count > 0) GssiNotify.Job(H[Prod].Tag, "нанял замену снабженцу: " + JoinShort(replS));
		if (replL.Count > 0) GssiNotify.Job(H[Wh].Tag, "нанял замену продавцу: " + JoinShort(replL));
		GssiLog.Write("assistant: найм — снабженцы [" + string.Join(",", newS) + "] продавцы [" + string.Join(",", newL) + "] замены [" + string.Join(",", replS.Concat(replL)) + "]");
		SaveAll(s);
		try { save(); } catch { }
	}

	private static string JoinShort(List<string> l) => l.Count <= 3 ? string.Join(", ", l) : string.Join(", ", l.Take(3)) + " и ещё " + (l.Count - 3);

	private static void StaffLost(Trip t)
	{
		if (state == null || t == null || !state.Businesses.TryGetValue(t.BizId, out BusinessState b)) return;
		int[] st = Staff(state, b);
		int r = t.Sale ? 1 : 0;
		if (st[r] <= 0) return;
		st[r]--;
		SetStaff(state, b, st[0], st[1]);
		hireDue[b.Id + "|" + r] = Game.GameTime + ReplaceMs;
	}

	internal static int InFlight(BusinessState b, bool sale) => trips.Count(t => t.BizId == b.Id && t.Sale == sale);
	internal static int InFlightAll(BusinessState b) => trips.Count(t => t.BizId == b.Id);

	internal static List<string> TripLines(PlayerState s)
	{
		var l = new List<string>();
		foreach (Trip t in trips)
		{
			string biz = s != null && s.Businesses.TryGetValue(t.BizId, out BusinessState b) ? BizName(b) : t.BizId;
			int pct = NpcDelivery.Instance != null ? NpcDelivery.Instance.ProgressPct(t.Label, t.Effect) : -1;
			l.Add(H[t.Who].Name + ": " + t.Label + " — " + biz + (pct >= 0 ? ", " + pct + "%" : ""));
		}
		return l;
	}

	private static int FillUnits(PlayerState s, BusinessState b, out int cap)
	{
		cap = 100;
		switch (b.Category)
		{
			case "cargo_wh": cap = CargoCore.Capacity[CargoCore.SizeOf(b.Location)]; return b.Stock;
			case "vehicle_wh": cap = VehicleCargoCore.Capacity; return VCars(s);
			case "hangar": cap = 50; return HangarCore.Total(HangarCore.Cargo(s, b));
			case "salvage_yard": return SalvageTow.FreeLift(s, b) >= 0 ? 0 : 100;
			case "nightclub":
			{
				int[] st = NightclubCore.Stock(s, b);
				int m = 100;
				for (int g = 0; g < st.Length && g < 7; g++)
				{
					if (!NightclubCore.SourceOwned(s, g)) continue;
					m = Math.Min(m, st[g] * 100 / Math.Max(1, NightclubCore.Capacity(b, g)));
				}
				return m;
			}
		}
		return Math.Max(0, b.Supplies);
	}

	internal static int FillPct(PlayerState s, BusinessState b)
	{
		try { int u = FillUnits(s, b, out int cap); return cap <= 0 ? 0 : Math.Min(100, u * 100 / cap); }
		catch { return 0; }
	}

	internal static int StockPct(PlayerState s, BusinessState b)
	{
		try
		{
			switch (b.Category)
			{
				case "cargo_wh": return b.Stock * 100 / Math.Max(1, CargoCore.Capacity[CargoCore.SizeOf(b.Location)]);
				case "vehicle_wh": return VCars(s) * 100 / Math.Max(1, VehicleCargoCore.Capacity);
				case "hangar": return HangarCore.Total(HangarCore.Cargo(s, b)) * 100 / 50;
				case "nightclub": return NightclubCore.Stock(s, b).Sum() * 100 / Math.Max(1, NightclubCore.TotalCapacity(b));
			}
			int cap = ProductCap(b);
			return cap > 0 ? Math.Min(100, b.Stock * 100 / cap) : 0;
		}
		catch { return 0; }
	}

	internal static string StaffLine(PlayerState s, BusinessState b)
	{
		var p = new List<string>();
		int[] st = Staff(s, b);
		if (HasSupply(b) && H[Prod].Hired) p.Add(st[0] + " снабж.");
		if (HasSale(b) && H[Wh].Hired) p.Add(st[1] + " прод.");
		if (p.Count == 0) p.Add("нет управляющего");
		p.Add(b.Category == "salvage_yard" ? (SalvageTow.FreeLift(s, b) >= 0 ? "подъёмник свободен" : "подъёмники заняты") : "склад " + FillPct(s, b) + "%");
		if (HasSale(b) && ProductCap(b) > 0 && b.Category != "nightclub") p.Add("товар " + StockPct(s, b) + "%");
		int fly = InFlightAll(b);
		if (fly > 0) p.Add("в пути " + fly);
		return string.Join(" · ", p);
	}

	private static int Amount(string fx)
	{
		if (string.IsNullOrEmpty(fx)) return 0;
		string[] p = fx.Split(':');
		if (p[0] == "vcar") return 1;
		if (p[0] == "lift" || p[0] == "club") return 0;
		return p.Length > 2 && int.TryParse(p[2], out int n) ? n : 0;
	}

	private static bool BelowTarget(PlayerState s, BusinessState b, string fx, int target)
	{
		int cur = FillUnits(s, b, out int cap);
		if (cap <= 0) return true;
		int inflight = trips.Where(t => t.BizId == b.Id && !t.Sale).Sum(t => Amount(t.Effect));
		int proj = cur + inflight, n = Amount(fx);
		if (proj + n > cap) return false;
		return proj * 100 < cap * target;
	}

	private static void Work(PlayerState s, Action save)
	{
		try { WashStep(s, save); } catch (Exception ex) { GssiLog.Write("assistant: wash " + ex.Message); }
		try { SupplyStep(s, save); } catch (Exception ex) { GssiLog.Write("assistant: supplies " + ex.Message); }
		try { StaffPass(s, save); } catch (Exception ex) { GssiLog.Write("assistant: staff " + ex.Message); }
		try { SupplyWork(s, save); } catch (Exception ex) { GssiLog.Write("assistant: supply work " + ex.Message); }
		try { AskCheck(s, save); } catch (Exception ex) { GssiLog.Write("assistant: ask check " + ex.Message); }
	}

	private static void SupplyWork(PlayerState s, Action save)
	{
		Helper a = H[Prod];
		if (!a.Hired || a.Paused) return;
		var list = Of(s, Prod);
		if (list.Count == 0) { a.Note = "нет бизнесов"; return; }
		if (NpcJobs(s) >= MaxAssistJobs) { a.Note = "все грузовики заняты — жду"; return; }
		int n = list.Count;
		for (int i = 0; i < n; i++)
		{
			if (TryFetch(s, a, list[(supRr + i) % n], save)) { supRr = (supRr + i + 1) % n; return; }
		}
		if (InFlight(list[0], false) == 0 && trips.All(t => t.Sale)) a.Note = "держу склады на " + GlobalFill(s) + "%";
	}

	private static bool TryFetch(PlayerState s, Helper a, BusinessState b, Action save)
	{
		int sup = Staff(s, b)[0];
		if (sup <= 0) return false;
		int fly = InFlight(b, false);
		if (fly >= sup) return false;
		if (!CanAdd(s, b)) return false;
		if (!LaptopExtras.FetchInfo(s, b, out string fx, out string label, out int cost)) return false;

		if ((b.Category == "nightclub" || b.Category == "salvage_yard") && fly > 0) return false;
		if (!BelowTarget(s, b, fx, TargetFor(s, b))) return false;
		int wait = DispatchCooldown.WaitMs(s, b);
		if (wait > 0) { a.Note = "перерыв у бизнеса: ещё " + (wait / 60000 + 1) + " мин (" + BizName(b) + ")"; return false; }
		if (NpcJobs(s) >= MaxAssistJobs) { a.Note = "все грузовики заняты — жду"; return false; }
		if (!BusinessBank.CanSpend(b.Category == "cargo_wh" ? "ceo_office" : GssiLedger.KeyOf(b), cost))
		{
			a.Note = "не хватает денег на закупку $" + cost.ToString("N0") + " (" + BizName(b) + ")";
			Notice(a, "money|" + b.Id, "нет денег на закупку — " + BizName(b) + " ($" + cost.ToString("N0") + ")");
			return false;
		}
		var before = Snapshot(s);
		string err = LaptopExtras.DoFetch(s, b, save);
		if (err != null) { Quiet(a, b, "не отправлено: " + err); return false; }
		string[] job = NewJob(s, before);
		trips.Add(new Trip { Who = a.Idx, Sale = false, BizId = b.Id, Label = job != null ? job[0] : label, Effect = job != null ? job[1] : fx, Cost = cost });
		a.Cur.Spent += cost;
		a.Cur.Trips++;
		a.Note = "рабочие выехали — " + label + " (" + BizName(b) + ")";
		GssiLog.Write("assistant: prod fetch " + b.Id + " " + label + " $" + cost + " цель " + TargetFor(s, b) + "%");
		SaveAll(s);
		try { save(); } catch { }
		return true;
	}

	private static void Notice(Helper a, string key, string text)
	{
		int now = Game.GameTime;
		string k = a.Idx + "|" + key;
		if (noticeAt.TryGetValue(k, out int t) && now < t) return;
		noticeAt[k] = now + 180000;
		GssiNotify.Job(a.Tag, text);
	}

	private static void AskCheck(PlayerState s, Action save)
	{
		Helper a = H[Wh];
		if (!a.Hired || a.Paused || a.Phase == Selling) return;
		if (SellMode(s) != ModeAsk)
		{
			if (a.Phase == Asking || a.Phase == Holding) { a.Phase = Working; if (askWho == Wh) askWho = -1; }
			return;
		}
		var list = Of(s, Wh);
		if (list.Count == 0) { a.Note = "нет бизнесов"; return; }
		if (list.All(b => Full(s, b)))
		{
			if (a.Phase == Working) ReportFull(s, a, save);
			return;
		}

		if (a.Phase != Working)
		{
			a.Resume = a.Phase;
			a.Phase = Working;
			a.HoursSinceAsk = 0;
			if (askWho == a.Idx) askWho = -1;
		}
		a.Note = "режим продаж не выбран — выберите в окне управляющего";
	}

	private static void ReportFull(PlayerState s, Helper a, Action save)
	{
		if (trips.Any(t => t.Who == a.Idx)) return;
		if (a.Asked)
		{

			a.Phase = a.Resume == Holding ? Holding : Asking;
			a.Note = FullWord[a.Idx].ToLower() + " — жду решения";
			GssiLog.Write("assistant: " + Key[a.Idx] + " снова полно, вопрос уже задан");
			SaveAll(s);
			return;
		}
		a.Asked = true;
		if (a.Cur.Done > 0 && a.Cur.Lost == 0)
		{
			long bonus = rnd.Next(BonusMin, BonusMax + 1);
			a.Cur.Bonus += bonus;
			GssiLedger.Expense("ceo_office", bonus, a.Title + " " + a.Name + ": премия за заполненный цикл");
		}
		a.Phase = Asking;
		a.HoursSinceAsk = 0;
		a.Note = FullWord[a.Idx].ToLower() + " — жду решения";
		Say(a, FullWord[a.Idx] + ". " + CheckShort(Combined()) + " Продать? (Y — да, N — нет)", true);
		Popup(a);
		GssiLog.Write("assistant: " + Key[a.Idx] + " FULL — " + CheckText(a.Cur));
		SaveAll(s);
		try { save(); } catch { }
	}

	internal static Check Combined()
	{
		Check a = H[Prod].Cur, b = H[Wh].Cur;
		return new Check { Spent = a.Spent + b.Spent, Crew = a.Crew + b.Crew, Own = a.Own + b.Own, Bonus = a.Bonus + b.Bonus, Sold = a.Sold + b.Sold, SaleCrew = a.SaleCrew + b.SaleCrew, Trips = a.Trips + b.Trips, Done = a.Done + b.Done, Lost = a.Lost + b.Lost, Washed = a.Washed + b.Washed, WashFee = a.WashFee + b.WashFee };
	}

	internal static string CheckShort(Check c) => "Расходы $" + (c.Spent + c.Crew + c.Own + c.Bonus).ToString("N0") + ".";

	internal static string CheckText(Check c)
	{
		long total = c.Spent + c.Crew + c.Own + c.Bonus;
		return "Чек: закупки $" + c.Spent.ToString("N0") + ", рабочим $" + c.Crew.ToString("N0") + ", помощнику $" + c.Own.ToString("N0") +
			(c.Bonus > 0 ? " + премия $" + c.Bonus.ToString("N0") : "") + " — итого $" + total.ToString("N0") +
			" (поездок " + c.Trips + (c.Lost > 0 ? ", сорвано " + c.Lost : "") + ")." +
			(c.Washed > 0 || c.WashFee > 0 ? " Отмыто $" + c.Washed.ToString("N0") + ", комиссия $" + c.WashFee.ToString("N0") + "." : "");
	}

	private static void Say(Helper a, string text, bool important)
	{

		if (important) GssiNotify.Ask(a.Tag, text);
		else GssiNotify.Job(a.Tag, text);
	}

	internal static string SellAll(PlayerState s, int who, Action save)
	{
		Helper a = H[who];
		if (!a.Hired) return "Помощник не нанят";
		if (who != Wh) return "Продаёт управляющий продаж";
		if (a.Phase == Selling) return "Уже продаём";
		var list = Of(s, Wh).Where(b => Saleable(s, b)).Select(b => b.Id).ToList();
		if (list.Count == 0) return "Продавать нечего";
		a.SaleQueue.Clear();
		a.SaleQueue.AddRange(list);
		a.Phase = Selling;
		a.Paused = false;
		if (askWho == who) askWho = -1;
		a.Note = "продаём: в очереди " + list.Count;
		Say(a, "продаём всё сейчас. Рабочие повезут по очереди.", true);
		GssiLog.Write("assistant: " + Key[who] + " SELL ALL " + string.Join(",", list));
		nextSale = 0;
		SaveAll(s);
		try { save(); } catch { }
		return null;
	}

	internal static string Hold(PlayerState s, int who, Action save)
	{
		Helper a = H[who];
		if (!a.Hired) return "Помощник не нанят";
		if (a.Phase == Selling) return "Уже продаём";
		if (who != Wh) return "Оставить можно только товар (управляющий продаж)";
		a.Phase = Holding;
		a.HoursSinceAsk = 0;
		if (askWho == who) askWho = -1;
		a.Note = "держу товар, напомню через игровой день";
		Say(a, "оставляю. Напомню через игровой день.", false);
		GssiLog.Write("assistant: " + Key[who] + " HOLD");
		SaveAll(s);
		try { save(); } catch { }
		return null;
	}

	internal static string Report(PlayerState s, int who)
	{
		Helper a = H[who];
		string lines = string.Join("; ", Of(s, who).Select(b => BizName(b) + ": " + State(s, b)));
		Say(a, CheckShort(a.Cur) + " Поездок: " + a.Cur.Trips + (a.Cur.Lost > 0 ? ", сорвано " + a.Cur.Lost : "") + ". Подробно — в окне помощника.", true);
		return "";
	}

	internal static string TogglePause(PlayerState s, int who, Action save)
	{
		Helper a = H[who];
		if (!a.Hired) return "Помощник не нанят";
		a.Paused = !a.Paused;
		a.Note = a.Paused ? "пауза" : "работаю";
		Say(a, a.Paused ? "пауза: новых поездок нет (зарплата идёт)." : "снова работаю.", false);
		GssiLog.Write("assistant: " + Key[who] + (a.Paused ? " PAUSE" : " RESUME"));
		SaveAll(s);
		try { save(); } catch { }
		return null;
	}

	internal static string Hire(PlayerState s, int who, Action save)
	{
		if (!OwnsOffice(s)) return "Сначала купите офис CEO — помощники сидят там";
		Helper a = H[who];
		if (a.Hired) return "Уже нанят";
		a.Hired = true;
		a.Paused = false;
		a.Phase = Working;
		a.Cur = new Check();
		a.Asked = false;
		a.Resume = Asking;
		a.Note = who == Wh ? "приступил — выберите режим продаж" : "приступил";
		a.CheckHours = 0;
		GssiLog.Write("assistant: " + Key[who] + " нанят");
		SaveAll(s);
		try { save(); } catch { }
		return "~g~" + a.Title + " " + a.Name + " нанят~s~. Зарплата $" + WagePerHour + "/игр. час." + (who == Sup ? "" : " Сам наймёт людей для ваших бизнесов (по 2 на дело).") + " Сядет за ноутбук у переговорного стола офиса (при следующем входе).";
	}

	internal static string Fire(PlayerState s, int who, Action save)
	{
		Helper a = H[who];
		if (!a.Hired) return "Не нанят";
		a.Hired = false;
		a.Paused = false;
		a.Phase = Working;
		a.SaleQueue.Clear();
		trips.RemoveAll(t => t.Who == who);
		if (who == Prod || who == Wh)
		{

			foreach (BusinessState sb in s.Businesses.Values.Where(x => x.Owned))
			{
				int[] st = Staff(s, sb);
				if (st[0] + st[1] == 0) continue;
				SetStaff(s, sb, who == Prod ? 0 : st[0], who == Wh ? 0 : st[1]);
			}
			foreach (string k in hireDue.Keys.Where(k => k.EndsWith(who == Prod ? "|0" : "|1")).ToList()) hireDue.Remove(k);
		}
		if (who == Prod) washCat = "";
		if (askWho == who) askWho = -1;
		GssiLog.Write("assistant: " + Key[who] + " уволен");
		SaveAll(s);
		try { save(); } catch { }
		return "~b~" + a.Title + " " + a.Name + " уволен.~s~ Его люди уходят, рабочие в пути доедут сами.";
	}

	private static BusinessState WashFront(PlayerState s) =>
		s.Businesses.Values.Where(b => b.Owned && OwnerPicks.Mech(b.Category, "launder") && DirtyMoney.Status(s, b.Category) == null).OrderBy(b => b.Category).ThenBy(b => b.Location).FirstOrDefault();

	private static bool AnyWashing(PlayerState s) =>
		s.Businesses.Values.Any(b => b.Owned && OwnerPicks.Mech(b.Category, "launder") && DirtyMoney.Status(s, b.Category) != null) || SmokeStory.Status(s) != null;

	internal static string WashLine(PlayerState s)
	{
		if (s == null || !DirtyMoney.HasFront(s)) return "Отмывание: нет прикрытия";
		if (H[Prod].WashPaused) return "Отмывание: пауза";
		if (!string.IsNullOrEmpty(washCat) || AnyWashing(s)) return "Отмывание: идёт";
		if (DirtyMoney.Balance(s) <= 0) return "Отмывание: нет грязных денег";
		return "Отмывание: ждёт очереди";
	}

	private static void WashStep(PlayerState s, Action save)
	{
		Helper a = H[Prod];

		if (!string.IsNullOrEmpty(washCat) && !s.Data.ContainsKey(washCat + ".wash"))
		{
			long fee = Math.Max(0, washAmt - washClean);
			if (a.Hired)
			{
				a.Cur.Washed += washClean;
				a.Cur.WashFee += fee;
				GssiNotify.Auto(a.Title + " " + a.Name + ": отмыл $" + washAmt + " -> $" + washClean + ", комиссия $" + fee);
			}
			GssiLog.Write("assistant: prod WASH DONE " + washCat + " $" + washAmt + " -> $" + washClean);
			washCat = "";
			SaveAll(s);
			try { save(); } catch { }
		}
		if (!a.Hired || a.WashPaused || !string.IsNullOrEmpty(washCat)) return;
		if (DirtyMoney.Balance(s) <= 0) return;
		BusinessState b = WashFront(s);
		if (b == null && SmokeStory.CanWash(s))
		{
			long amtS = Math.Min(DirtyMoney.Balance(s), DirtyMoney.WashCap);
			long cleanS = amtS * SmokeStory.Rate / 100;
			string resS = SmokeStory.StartWash(s);
			if (resS == null || !resS.StartsWith("Отмывание началось")) { a.Note = "отмывание: " + resS; return; }
			washCat = SmokeStory.Category;
			washAmt = amtS;
			washClean = cleanS;
			a.Note = "отмываю $" + amtS.ToString("N0") + " (Smoke on the Water)";
			GssiNotify.Auto(a.Title + " " + a.Name + ": запустил отмывание $" + amtS + " -> $" + cleanS);
			GssiLog.Write("assistant: prod WASH START smoke_on_the_water $" + amtS + " -> $" + cleanS);
			SaveAll(s);
			try { save(); } catch { }
			return;
		}
		if (b == null) { a.Note = "отмывание: нет свободного бизнеса-прикрытия"; return; }
		long amt = Math.Min(DirtyMoney.Balance(s), DirtyMoney.WashCap);
		long clean = amt * DirtyMoney.Rate(b) / 100;
		string res = DirtyMoney.StartWash(s, b);
		if (res == null || !res.StartsWith("Отмывание началось")) { Quiet(a, b, "отмывание: " + res); return; }
		washCat = b.Category;
		washAmt = amt;
		washClean = clean;
		a.Note = "отмываю $" + amt.ToString("N0") + " (" + b.Category + ")";
		GssiNotify.Auto(a.Title + " " + a.Name + ": запустил отмывание $" + amt + " -> $" + clean);
		GssiLog.Write("assistant: prod WASH START " + b.Category + " $" + amt + " -> $" + clean);
		SaveAll(s);
		try { save(); } catch { }
	}

	internal static string ToggleWashPause(PlayerState s, Action save)
	{
		Helper a = H[Prod];
		if (!a.Hired) return "Помощник не нанят";
		a.WashPaused = !a.WashPaused;
		Say(a, a.WashPaused ? "отмывание на паузе (идущее доработает)." : "снова отмываю грязные деньги.", false);
		GssiLog.Write("assistant: prod WASH " + (a.WashPaused ? "PAUSE" : "RESUME"));
		SaveAll(s);
		try { save(); } catch { }
		return null;
	}

	private static string SendSale(PlayerState s, Helper a, BusinessState b, float share, Action save, out string label, out long pay)
	{
		var before = Snapshot(s);
		string err;
		pay = 0;
		if (b.Category == "vehicle_wh")
		{
			label = "экспорт машины";
			err = VehicleCargoWorld.Instance != null ? VehicleCargoWorld.Instance.PhoneStaffExport(s) : "склад машин не готов";
		}
		else
		{
			LaptopExtras.CourierInfo(s, b, out pay, out label, out _, out _, share);
			err = LaptopExtras.DoCourier(s, b, save, share);
		}
		if (err != null) return err;
		string[] job = NewJob(s, before);
		if (job != null) label = job[0];
		trips.Add(new Trip { Who = a.Idx, Sale = true, BizId = b.Id, Label = label, Effect = job != null ? job[1] : "" });
		return null;
	}

	private static void SaleWork(PlayerState s, Action save)
	{
		Helper a = H[Wh];
		if (!a.Hired || a.Paused) return;
		if (a.Phase == Selling) { SweepStep(s, a, save); return; }
		int mode = SellMode(s);
		if (mode == ModePause) { a.Note = "пауза продаж"; return; }
		if (mode == ModeAsk) return;
		var list = Of(s, Wh);
		if (list.Count == 0) { a.Note = "нет бизнесов"; return; }
		if (NpcJobs(s) >= MaxAssistJobs) { a.Note = "все грузовики заняты — жду"; return; }
		int n = list.Count;
		for (int i = 0; i < n; i++)
		{
			if (TrySell(s, a, list[(sellRr + i) % n], mode, save)) { sellRr = (sellRr + i + 1) % n; return; }
		}
		if (!trips.Any(t => t.Sale)) a.Note = mode == ModeTrickle ? "продаю понемногу, склады держат закупки" : "жду, пока склады накопят 50%";
	}

	private static bool TrySell(PlayerState s, Helper a, BusinessState b, int mode, Action save)
	{
		int sellers = Staff(s, b)[1];
		if (sellers <= 0 || InFlight(b, true) >= sellers) return false;
		if (!Saleable(s, b)) return false;
		bool trickle = mode == ModeTrickle;
		int pct = StockPct(s, b);
		if (b.Category == "vehicle_wh") { if (trickle ? VCars(s) <= 0 : pct < 50) return false; }
		else if (pct < (trickle ? 10 : 50)) return false;
		if (DispatchCooldown.SellWaitMs(s, b) > 0) return false;
		float share = trickle && b.Category != "vehicle_wh" ? 0.3f : 1f;
		string err = SendSale(s, a, b, share, save, out string label, out long pay);
		if (err != null) { Quiet(a, b, "продажа не ушла: " + err); return false; }
		DispatchCooldown.MarkSold(s, b, (trickle ? 3 : 2) * 60000);
		a.Note = "везут на продажу: " + label + " (" + BizName(b) + ")";
		GssiLog.Write("assistant: wh sale " + b.Id + " " + label + (pay > 0 ? " $" + pay : "") + " режим " + ModeName[mode]);
		SaveAll(s);
		try { save(); } catch { }
		return true;
	}

	private static void SweepStep(PlayerState s, Helper a, Action save)
	{
		if (a.SaleQueue.Count == 0)
		{
			if (!trips.Any(t => t.Who == a.Idx && t.Sale)) FinishSale(s, a, save);
			return;
		}
		if (NpcJobs(s) >= MaxAssistJobs) { a.Note = "продаём: все грузовики в пути — жду"; return; }
		string id = a.SaleQueue[0];
		if (!s.Businesses.TryGetValue(id, out BusinessState b) || !b.Owned || !Saleable(s, b)) { a.SaleQueue.RemoveAt(0); return; }
		if (trips.Any(t => t.BizId == id && t.Sale && b.Category != "vehicle_wh")) { a.SaleQueue.RemoveAt(0); return; }
		string err = SendSale(s, a, b, 1f, save, out string label, out long pay);
		if (err != null)
		{
			bool busy = err.Contains("заняты");
			if (!busy) { a.SaleQueue.RemoveAt(0); Say(a, BizName(b) + " — не отправили: " + err + ". Пропускаю.", false); }
			GssiLog.Write("assistant: wh sweep " + id + " — " + err);
			return;
		}
		DispatchCooldown.MarkSold(s, b, 2 * 60000);
		if (b.Category != "vehicle_wh" || VCars(s) <= 0) a.SaleQueue.RemoveAt(0);
		a.Note = "продаём: " + label + " (" + BizName(b) + ")";
		GssiLog.Write("assistant: wh sweep sent " + id + " " + label + (pay > 0 ? " $" + pay : ""));
		SaveAll(s);
		try { save(); } catch { }
	}

	private static void FinishSale(PlayerState s, Helper a, Action save)
	{
		Check c = Combined();
		long costs = c.Spent + c.Crew + c.Own + c.Bonus + c.SaleCrew;
		long net = c.Sold - costs;
		GssiLog.Write("assistant: " + Key[a.Idx] + " sale costs: закупки $" + c.Spent + ", рабочим $" + (c.Crew + c.SaleCrew) + ", помощнику $" + (c.Own + c.Bonus));
		Say(a, "продано на $" + c.Sold.ToString("N0") + ", чистыми " + (net < 0 ? "−$" : "$") + Math.Abs(net).ToString("N0") + ".", true);
		string text = "Продали всё: на $" + c.Sold.ToString("N0") + ". Расходы цикла $" + costs.ToString("N0") +
			" (закупки $" + c.Spent.ToString("N0") + ", рабочим $" + (c.Crew + c.SaleCrew).ToString("N0") + ", помощнику $" + (c.Own + c.Bonus).ToString("N0") + "). " +
			"Чистая прибыль " + (net < 0 ? "−$" : "$") + Math.Abs(net).ToString("N0") + "." +
			(c.Washed > 0 || c.WashFee > 0 ? " Отмыто $" + c.Washed.ToString("N0") + " (комиссия $" + c.WashFee.ToString("N0") + ")." : "");
		a.Last = DateTime.Now.ToString("dd.MM HH:mm", CultureInfo.InvariantCulture) + " — " + text;
		GssiLog.Write("assistant: " + Key[a.Idx] + " SALE DONE — " + text);
		H[Prod].Cur = new Check();
		a.Cur = new Check();
		a.Phase = Working;
		a.HoursSinceAsk = 0;
		a.Asked = false;
		a.Resume = Asking;
		a.Note = "новый цикл";
		SaveAll(s);
		try { save(); } catch { }
	}

	private static void Popup(Helper a)
	{
		askWho = a.Idx;
		askUntil = Game.GameTime + 25000;
	}

	private static void AskTick(PlayerState s, Action save)
	{
		bool y = Game.IsKeyPressed(Keys.Y), n = Game.IsKeyPressed(Keys.N);
		bool yEdge = y && !yWas, nEdge = n && !nWas;
		yWas = y; nWas = n;
		if (askWho < 0) return;
		if (Game.GameTime > askUntil) { askWho = -1; return; }
		Helper a = H[askWho];
		if (!a.Hired || (a.Phase != Asking && a.Phase != Holding)) { askWho = -1; return; }
		if (AssistantsMenu.Visible || PhoneBusiness.Visible || Game.IsPaused) return;
		GssiHint.Menu("~y~GSSI · " + a.Tag + "~s~~n~" + FullWord[a.Idx] + ". " + CheckShort(a.Cur) + "~n~~g~Y~s~ — продать всё   ~r~N~s~ — оставить");
		if (yEdge)
		{
			int who = askWho;
			askWho = -1;
			string r = SellAll(s, who, save);
			if (r != null) Notification.PostTicker("~r~" + r, isImportant: true);
		}
		else if (nEdge)
		{
			int who = askWho;
			askWho = -1;
			Hold(s, who, save);
		}
	}

	private static void Hook()
	{
		if (hooked) return;
		hooked = true;
		NpcDelivery.CrewPaid += OnCrewPaid;
		NpcDelivery.SaleDone += OnSaleDone;
	}

	private static Trip Find(string label, string effect, bool? sale) =>
		trips.FirstOrDefault(t => t.Label == label && (t.Effect ?? "") == (effect ?? "") && (sale == null || t.Sale == sale.Value));

	private static void OnCrewPaid(string label, string effect, long amount, bool ok)
	{
		try
		{
			Trip t = Find(label, effect, null);
			if (t == null) return;
			Helper a = H[t.Who];
			if (t.Sale) { a.Cur.SaleCrew += amount; return; }
			a.Cur.Crew += amount;
			trips.Remove(t);
			if (ok) a.Cur.Done++; else { a.Cur.Lost++; StaffLost(t); }
			a.Note = (ok ? "привезли: " : "сорвано: ") + t.Label;
			GssiLog.Write("assistant: " + Key[t.Who] + (ok ? " fetch done " : " fetch lost ") + t.BizId + " crew $" + amount);
			SaveAll(state);
		}
		catch (Exception ex) { GssiLog.Write("assistant: crew hook " + ex.Message); }
	}

	private static void OnSaleDone(string label, long pay, bool ok)
	{
		try
		{
			Trip t = Find(label, "", true);
			if (t == null) return;
			Helper a = H[t.Who];
			trips.Remove(t);
			if (ok) a.Cur.Sold += pay;
			else { Say(a, "продажа сорвана — " + label + ".", false); StaffLost(t); }
			GssiLog.Write("assistant: " + Key[t.Who] + (ok ? " sale done " : " sale lost ") + label + " $" + pay);
			SaveAll(state);
		}
		catch (Exception ex) { GssiLog.Write("assistant: sale hook " + ex.Message); }
	}

	private static void CheckTrips(PlayerState s, Action save)
	{
		if (trips.Count == 0) return;
		var live = Snapshot(s);
		bool changed = false;
		foreach (Trip t in trips.ToList())
		{
			string k = t.Label + "|" + (t.Effect ?? "");
			if (live.Contains(k)) continue;
			trips.Remove(t);
			changed = true;
			GssiLog.Write("assistant: " + Key[t.Who] + " поездка закрыта без отчёта: " + t.Label);
		}
		if (changed) { SaveAll(s); try { save(); } catch { } }
	}

	private static IEnumerable<string[]> CourierJobs(PlayerState s)
	{
		if (!s.Data.TryGetValue("npcdel.list", out string v) || string.IsNullOrEmpty(v)) yield break;
		foreach (string e in v.Split(';'))
		{
			if (e.Length == 0) continue;
			yield return e.Split('|');
		}
	}

	private static int NpcJobs(PlayerState s) => CourierJobs(s).Count();

	private static List<string> Snapshot(PlayerState s) =>
		CourierJobs(s).Where(p => p.Length >= 2).Select(p => p[1] + "|" + (p.Length >= 12 ? p[11] : "")).ToList();

	private static string[] NewJob(PlayerState s, List<string> before)
	{
		var left = new List<string>(before);
		foreach (string k in Snapshot(s))
		{
			if (left.Remove(k)) continue;
			int i = k.IndexOf('|');
			return new[] { k.Substring(0, i), k.Substring(i + 1) };
		}
		return null;
	}

	private static bool Busy(PlayerState s, BusinessState b)
	{
		if (trips.Any(t => t.BizId == b.Id)) return true;
		foreach (string[] p in CourierJobs(s))
		{
			if (p.Length < 12 || string.IsNullOrEmpty(p[11])) continue;
			string[] fx = p[11].Split(':');
			if (fx.Length >= 2 && fx[1] == b.Id) return true;
		}
		return false;
	}

	private static void Quiet(Helper a, BusinessState b, string why)
	{
		string k = a.Idx + "|" + b.Id + "|" + why;
		int now = Game.GameTime;
		if (quietUntil.TryGetValue(k, out int t) && now < t) return;
		quietUntil[k] = now + 120000;
		GssiLog.Write("assistant: " + Key[a.Idx] + " " + b.Id + " — " + why);
	}

	private static void EnsureLoaded(PlayerState s)
	{
		if (loaded || s == null) return;
		loaded = true;
		try
		{
			trips.Clear();
			foreach (Helper a in H)
			{
				string k = "assistant." + Key[a.Idx];
				if (s.Data.TryGetValue(k + ".state", out string v) && !string.IsNullOrEmpty(v))
				{
					string[] p = v.Split('|');
					a.Hired = p.Length > 0 && p[0] == "1";
					a.Paused = p.Length > 1 && p[1] == "1";
					a.Phase = p.Length > 2 ? Math.Max(0, Math.Min(3, I(p[2]))) : 0;
					a.HoursSinceAsk = p.Length > 3 ? I(p[3]) : 0;
					a.Asked = p.Length > 4 && p[4] == "1";
					a.Resume = p.Length > 5 && I(p[5]) == Holding ? Holding : Asking;
						a.WashPaused = p.Length > 6 && p[6] == "1";
				}
				if (a.Idx != Wh) a.Phase = Working;
				a.Cur = new Check();
				if (s.Data.TryGetValue(k + ".check", out string c) && !string.IsNullOrEmpty(c))
				{
					string[] p = c.Split('|');
					if (p.Length >= 9)
					{
						if (p.Length >= 11) { a.Cur.Washed = Lg(p[9]); a.Cur.WashFee = Lg(p[10]); }
						a.Cur.Spent = Lg(p[0]); a.Cur.Crew = Lg(p[1]); a.Cur.Own = Lg(p[2]); a.Cur.Bonus = Lg(p[3]); a.Cur.Sold = Lg(p[4]); a.Cur.SaleCrew = Lg(p[5]);
						a.Cur.Trips = I(p[6]); a.Cur.Done = I(p[7]); a.Cur.Lost = I(p[8]);
					}
				}
				if (s.Data.TryGetValue(k + ".last", out string la)) a.Last = la;
				a.SaleQueue.Clear();
				if (s.Data.TryGetValue(k + ".queue", out string q) && !string.IsNullOrEmpty(q)) a.SaleQueue.AddRange(q.Split(','));
			}
			washCat = ""; washAmt = 0; washClean = 0;
			if (s.Data.TryGetValue("assistant.wash", out string wv) && !string.IsNullOrEmpty(wv))
			{
				string[] wp = wv.Split('|');
				if (wp.Length >= 3) { washCat = wp[0]; washAmt = Lg(wp[1]); washClean = Lg(wp[2]); }
			}
			if (s.Data.TryGetValue("assistant.pend", out string pv) && !string.IsNullOrEmpty(pv))
			{
				foreach (string e in pv.Split(';'))
				{
					string[] p = e.Split('|');
					if (p.Length < 6) continue;
					trips.Add(new Trip { Who = I(p[0]) == 1 ? 1 : 0, Sale = p[1] == "1", BizId = p[2], Label = p[3], Effect = p[4], Cost = Lg(p[5]) });
				}
			}
			GssiLog.Write("assistant: загружено — производства " + (H[0].Hired ? "нанят" : "нет") + ", склады " + (H[1].Hired ? "нанят" : "нет") + ", расходники " + (H[2].Hired ? "нанят" : "нет") + ", поездок в пути " + trips.Count);
		}
		catch (Exception ex) { GssiLog.Write("assistant: load " + ex.Message); }
	}

	internal static void SaveAll(PlayerState s)
	{
		if (s == null) return;
		try
		{
			foreach (Helper a in H)
			{
				string k = "assistant." + Key[a.Idx];
				s.Data[k + ".state"] = (a.Hired ? "1" : "0") + "|" + (a.Paused ? "1" : "0") + "|" + a.Phase.ToString(CultureInfo.InvariantCulture) + "|" + a.HoursSinceAsk.ToString(CultureInfo.InvariantCulture) + "|" + (a.Asked ? "1" : "0") + "|" + a.Resume.ToString(CultureInfo.InvariantCulture) + "|" + (a.WashPaused ? "1" : "0");
				Check c = a.Cur;
				s.Data[k + ".check"] = string.Join("|", new[] { c.Spent, c.Crew, c.Own, c.Bonus, c.Sold, c.SaleCrew, c.Trips, c.Done, c.Lost, c.Washed, c.WashFee }.Select(x => x.ToString(CultureInfo.InvariantCulture)));
				if (!string.IsNullOrEmpty(a.Last)) s.Data[k + ".last"] = a.Last;
				if (a.SaleQueue.Count == 0) s.Data.Remove(k + ".queue");
				else s.Data[k + ".queue"] = string.Join(",", a.SaleQueue);
			}
			if (string.IsNullOrEmpty(washCat)) s.Data.Remove("assistant.wash");
			else s.Data["assistant.wash"] = washCat + "|" + washAmt.ToString(CultureInfo.InvariantCulture) + "|" + washClean.ToString(CultureInfo.InvariantCulture);
			if (trips.Count == 0) s.Data.Remove("assistant.pend");
			else s.Data["assistant.pend"] = string.Join(";", trips.Select(t => string.Join("|", t.Who.ToString(CultureInfo.InvariantCulture), t.Sale ? "1" : "0", t.BizId,
				Clean(t.Label), Clean(t.Effect), t.Cost.ToString(CultureInfo.InvariantCulture))));
		}
		catch (Exception ex) { GssiLog.Write("assistant: save " + ex.Message); }
	}

	internal static void Save()
	{
		SaveAll(state);
		try { saveFn?.Invoke(); } catch { }
	}

	private static string Clean(string x) => (x ?? "").Replace("|", "/").Replace(";", ",");
	private static int I(string x) { int.TryParse(x, NumberStyles.Integer, CultureInfo.InvariantCulture, out int r); return r; }
	private static long Lg(string x) { long.TryParse(x, NumberStyles.Integer, CultureInfo.InvariantCulture, out long r); return r; }
}
