using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal static class PhoneBusiness
{
	private static readonly ObjectPool pool = new ObjectPool();
	private static readonly NativeMenu main = new NativeMenu("GSSI", "GSSI · Помощник");
	private static readonly NativeMenu bizMenu = new NativeMenu("GSSI", "GSSI · Бизнес");
	private static readonly NativeMenu bizMore = new NativeMenu("GSSI", "GSSI · Ещё");
	private static readonly NativeMenu fleet = new NativeMenu("GSSI", "GSSI · Транспорт");
	private static readonly NativeMenu more = new NativeMenu("GSSI", "GSSI · Ещё");
	private static readonly NativeMenu choice = new NativeMenu("GSSI", "GSSI · Как сделать?");
	private static bool built;
	private static PlayerState st;
	private static Action save;
	private static int lastVisible = -10000;
	private static int openedAt;
	private static bool phoneOff;
	private static BusinessState cur;

	internal static Action OpenRealEstate, OpenAllBusinesses, OpenCeo, OpenConcierge;

	internal static bool Visible => pool.AreAnyVisible;

	private static void Build()
	{
		if (built) return;
		built = true;
		pool.Add(main);
		pool.Add(bizMenu);
		pool.Add(choice);
		pool.Add(bizMore);
		pool.Add(fleet);
		pool.Add(more);
		HelperStyle.Apply(main, "GSSI · Помощник");
		HelperStyle.Apply(bizMenu, "GSSI · Бизнес");
		HelperStyle.Apply(bizMore, "GSSI · Ещё");
		HelperStyle.Apply(fleet, "GSSI · Транспорт");
		HelperStyle.Apply(more, "GSSI · Ещё");
		HelperStyle.Apply(choice, "GSSI · Как сделать?");
		bizMenu.Parent = main;
		bizMore.Parent = bizMenu;
		fleet.Parent = main;
		more.Parent = main;
	}

	internal static void Open(PlayerState s, Action sv)
	{
		st = s; save = sv;
		Build();
		openedAt = Game.GameTime;
		phoneOff = false;
		FillMain();
		bizMenu.Visible = false;
		bizMore.Visible = false;
		fleet.Visible = false;
		more.Visible = false;
		choice.Visible = false;
		main.Visible = true;
		GssiLog.Write("phone helper: opened");
	}

	private static void FillMain()
	{
		main.Clear();
		List<BusinessState> owned = st.Businesses.Values.Where(b => b.Owned).OrderBy(b => GSSI.Ui.Menu.BizName(b.Category)).ToList();
		if (owned.Count == 0)
		{
			main.Add(new NativeItem("Бизнесов пока нет", "Купите бизнес — он появится здесь") { Enabled = false });
		}
		foreach (BusinessState b in owned)
		{
			BusinessState bb = b;
			string status = Status(st, bb);
			var it = new NativeItem(Title(bb), (string.IsNullOrEmpty(status) ? "" : status + ". ") + "Нажмите — действия бизнеса.");
			it.AltTitle = Short(st, bb);
			it.Activated += (o, e) => OpenBusiness(bb);
			main.Add(it);
		}

		if (Assistants.OwnsOffice(st))
		{
			main.Add(new NativeSeparatorItem("Помощники"));
			for (int k = 0; k < Assistants.H.Length; k++)
			{
				int who = k;
				Assistants.Helper a = Assistants.H[k];
				var hi = new NativeItem(a.Name + " · " + a.Role, a.Hired ? (string.IsNullOrEmpty(a.Note) ? a.Title : a.Note) + ". " + (k == Assistants.Prod ? "Цель " + Assistants.GlobalFill(st) + "%. " + Assistants.WashLine(st) + ". " : k == Assistants.Wh ? "Режим: " + Assistants.ModeName[Assistants.SellMode(st)] + ". " : "") + Assistants.CheckText(a.Cur) : "Не нанят — откройте, чтобы нанять");
				hi.AltTitle = AssistantsMenu.Phase(a);
				hi.Activated += (o, e) => { CloseAll(); AssistantsMenu.OpenOne(st, save, who); };
				main.Add(hi);
			}
		}
		bool hasFleet = TerrorbyteCore.Owned(st) || MocCore.Owned(st) || KosatkaCore.Owned(st) || YachtCore.Owned(st);
		if (hasFleet || OpenRealEstate != null || OpenAllBusinesses != null || OpenCeo != null || OpenConcierge != null) main.Add(new NativeSeparatorItem("Ещё"));
		if (hasFleet)
		{
			var fi = new NativeItem("Транспорт", "Терробайт, MOC, Kosatka, яхта: вызвать и вернуть");
			fi.Activated += (o, e) => { FillFleet(); main.Visible = false; fleet.Visible = true; };
			main.Add(fi);
		}
		var mi = new NativeItem("Услуги", "Недвижимость, все предприятия подробно, помощник CEO, консьерж");
		mi.Activated += (o, e) => { FillMore(); main.Visible = false; more.Visible = true; };
		if (OpenRealEstate != null || OpenAllBusinesses != null || OpenCeo != null || OpenConcierge != null) main.Add(mi);
	}

	private static void FillFleet()
	{
		fleet.Clear();
		if (TerrorbyteCore.Owned(st))
		{
			Act(fleet, TerrorbyteCore.Out(st) ? "Терробайт · вызвать снова" : "Терробайт · вызвать", "Грузовик подъедет к вам", () => { if (TerrorbyteWorld.Instance == null) return "Не готово"; TerrorbyteWorld.Instance.Deliver(st, Game.Player.Character.Position, save); return null; }, close: true);
			if (TerrorbyteCore.Out(st)) Act(fleet, "Терробайт · вернуть в клуб", "Грузовик уберут с карты", () => { TerrorbyteWorld.Instance?.Store(st, save); return null; });
			Extra(fleet, "Терробайт · переделать", "Окно Warstock: оттенок и дизайн салона, улучшения, ливрея — платится только разница", () => TerrorbyteShop.Open(st, save, false));
		}
		if (MocCore.Owned(st))
		{
			Act(fleet, "MOC · вызвать", "Тягач с прицепом встанет на ближайшей дороге", () => BunkerWorld.Instance?.PhoneCallMoc(st, save) ?? "Не готово", close: true);
			if (MocCore.Deployed(st)) Act(fleet, "MOC · вернуть в бункер", "Тягач уберут с карты", () => BunkerWorld.Instance?.PhoneReturnMoc(st, save) ?? "Не готово");
		}
		if (KosatkaCore.Owned(st))
		{
			Act(fleet, "Kosatka · вызвать", "Бесплатно: подлодка всплывёт у ближайшей из 12 точек", () => KosatkaWorld.Request(st, save) ? null : "Не получилось", close: true);
			if (KosatkaCore.Out(st)) Act(fleet, "Kosatka · вернуть", "Лодку уберут с карты", () => { KosatkaWorld.Return(st, save); return null; });
		}
		if (YachtCore.Owned(st))
		{
			Act(fleet, "Яхта · на борт", "Переход на палубу вашей яхты", () => YachtWorld.GoAboard(st) ? null : "Не получилось", close: true);
		}
	}

	private static void FillMore()
	{
		more.Clear();
		Extra(more, "Купить недвижимость", "Сайт недвижимости: офисы, склады, клубы и др.", OpenRealEstate);
		Extra(more, "Все предприятия", "Доходы, склады и настройки всех бизнесов подробно", OpenAllBusinesses);
		Extra(more, "Помощник CEO", "Услуги CEO: машины, работы VIP", OpenCeo);
		Extra(more, "ИИ-консьерж", "Услуги особняка", OpenConcierge);
	}

	private static void Extra(NativeMenu m, string title, string desc, Action act)
	{
		if (act == null) return;
		var it = new NativeItem(title, desc);
		it.Activated += (o, e) => { CloseAll(); try { act(); } catch (Exception ex) { GssiLog.Write("phone extra: " + ex.Message); } };
		m.Add(it);
	}

	private static string Title(BusinessState b)
	{
		string name = GSSI.Ui.Menu.BizName(b.Category);
		try
		{
			PropertyDef d = PropertyRegistry.Find(b.Category);
			if (d != null && b.Location >= 0 && b.Location < d.Sites.Length && !string.IsNullOrEmpty(d.Sites[b.Location].Name))
			{
				name += " · " + d.Sites[b.Location].Name;
			}
		}
		catch { }
		return name;
	}

	private static int Pct(long v, long cap) => cap <= 0 ? 0 : (int)Math.Max(0, Math.Min(100, v * 100 / cap));

	private static string Short(PlayerState s, BusinessState b)
	{
		try
		{
			string c = b.Category;
			int mc = McExtras.TypeOf(c);
			if (c == "bunker" || c == "garment_factory") return "товар " + Pct(b.Stock, 100) + "% · сырьё " + Pct(b.Supplies, 100) + "%";
			if (mc >= 0) return "товар " + Pct(b.Stock, McProduction.Table[mc].Capacity) + "% · сырьё " + Pct(b.Supplies, 100) + "%";
			if (c == "acid_lab") return "товар " + Pct(b.Stock, 160) + "% · сырьё " + Pct(b.Supplies, 100) + "%";
			if (c == "hangar") return "груз " + Pct(HangarCore.Total(HangarCore.Cargo(s, b)), 50) + "%";
			if (c == "nightclub") return "товар " + Pct(NightclubCore.Stock(s, b).Sum(), Math.Max(1, NightclubCore.TotalCapacity(b))) + "%";
			if (c == "cargo_wh") return "груз " + Pct(b.Stock, CargoCore.Capacity[CargoCore.SizeOf(b.Location)]) + "%";
			if (c == "vehicle_wh") return "машин " + VCars(s) + "/" + VehicleCargoCore.Capacity;
			if (SimpleBiz.Is(c)) return "$" + SimpleBiz.Daily(s, b).ToString("N0") + "/сутки";
			if (c == "carwash" || c == "auto_shop") return "запасы " + Pct(b.Supplies, 100) + "%";
		}
		catch { }
		long vault = BusinessBank.SafeOf(b.Id);
		return vault > 0 ? "$" + vault.ToString("N0") : "";
	}

	private static string Status(PlayerState s, BusinessState b)
	{
		string line = "";
		try
		{
			string c = b.Category;
			int mc = McExtras.TypeOf(c);
			if (c == "bunker") line = "Товар " + Pct(b.Stock, 100) + "% · сырьё " + Pct(b.Supplies, 100) + "% · исследование " + BunkerCore.ResearchPercent(s, b) + "%";
			else if (mc >= 0) line = "Товар " + Pct(b.Stock, McProduction.Table[mc].Capacity) + "% · сырьё " + Pct(b.Supplies, 100) + "%";
			else if (c == "acid_lab") line = "Товар " + Pct(b.Stock, 160) + "% · сырьё " + Pct(b.Supplies, 100) + "%";
			else if (c == "garment_factory") line = "Одежда " + Pct(b.Stock, 100) + "% · ткань " + Pct(b.Supplies, 100) + "%";
			else if (c == "hangar") line = "Груз " + Pct(HangarCore.Total(HangarCore.Cargo(s, b)), 50) + "% (" + HangarCore.Total(HangarCore.Cargo(s, b)) + "/50 ящ.)";
			else if (c == "nightclub") line = "Товар склада " + Pct(NightclubCore.Stock(s, b).Sum(), Math.Max(1, NightclubCore.TotalCapacity(b))) + "% · популярность " + NightclubCore.Popularity(s, b) / 10 + "%";
			else if (c == "cargo_wh") line = "Груз " + Pct(b.Stock, CargoCore.Capacity[CargoCore.SizeOf(b.Location)]) + "% (" + b.Stock + "/" + CargoCore.Capacity[CargoCore.SizeOf(b.Location)] + " ящ.)";
			else if (c == "vehicle_wh") line = "Машин на складе " + VCars(s) + "/" + VehicleCargoCore.Capacity;
			else if (SimpleBiz.Is(c)) line = "Доход $" + SimpleBiz.Daily(s, b).ToString("N0") + " в игровые сутки — сам на счёт бизнесов";
			else if (c == "carwash") line = "Моющие средства " + Pct(b.Supplies, 100) + "%";
			else if (c == "auto_shop") line = "Запчасти " + Pct(b.Supplies, 100) + "%";
		}
		catch { }
		if (BusinessBank.SafeOf(b.Id) > 0 && !SimpleBiz.Is(b.Category)) line += (line.Length > 0 ? " · " : "") + "сейф $" + BusinessBank.SafeOf(b.Id).ToString("N0");
		return line;
	}

	private static int VCars(PlayerState s) => s.Data.TryGetValue("vcargo.cars", out string cars) && cars.Length > 0 ? cars.Split(',').Length : 0;

	private static void OpenBusiness(BusinessState b)
	{
		cur = b;
		bizMenu.Clear();
		bizMore.Clear();
		bizMenu.Name = "GSSI · " + Title(b);
		bizMore.Name = "GSSI · Ещё";
		string status = Status(st, b);
		if (status.Length > 0) bizMenu.Add(new NativeItem(HelperStyle.Cut(Short(st, b), 30), status) { Enabled = false });
		try { FillBusiness(b); }
		catch (Exception ex) { GssiLog.Write("phone helper: fill " + b.Category + ": " + ex.Message); }

		if (SiteGuards.Supported(b.Category))
		{
			Act(bizMore, "Охрана здания · " + (SiteGuards.Hired(st, b) ? "уволить" : "нанять"), SiteGuards.Label(st, b), () => { Notification.PostTicker(SiteGuards.Toggle(st, b, Title(b)), isImportant: true); return ""; });
		}
		if (!SimpleBiz.Is(b.Category))
		{
			var apps = new NativeItem("Приложения", "Угон под заказ, даркнет, Benny's, сотрудники");
			apps.Activated += (o, e) => { bizMore.Visible = false; LaptopApps.Open(st, b, save, bizMenu); };
			bizMore.Add(apps);
		}
		Act(bizMore, "Поставить метку", "Маршрут к бизнесу", () => { World.WaypointPosition = LaptopExtras.PosOf(b); return null; });
		var moreItem = new NativeItem("Ещё", "Охрана, приложения, метка на карте");
		moreItem.Activated += (o, e) => { bizMenu.Visible = false; bizMore.Visible = true; };
		bizMenu.Add(moreItem);
		main.Visible = false;
		choice.Visible = false;
		bizMenu.Visible = true;
	}

	private static void FillBusiness(BusinessState b)
	{
		string c = b.Category;
		int mc = McExtras.TypeOf(c);
		bool fetchOk = LaptopExtras.FetchInfo(st, b, out string fx, out string flabel, out int fcost);
		bool courierOk = LaptopExtras.CourierInfo(st, b, out long cpay, out string clabel, out _, out _);
		long cnet = cpay * (100 - NpcDelivery.FeePercent) / 100;
		string fetchDesc = fetchOk ? "Водитель и охранник привезут: " + flabel + (fcost > 0 ? ", $" + fcost.ToString("N0") : "") + ". Рабочим — зарплата и премия." : "Сейчас не нужно (склад полон)";
		string courierDesc = courierOk ? "Курьер и 2 машины охраны: " + clabel + ", +$" + cnet.ToString("N0") + " по прибытии" : "Нечего везти";
		Func<string> crewFetch = () => LaptopExtras.DoFetch(st, b, save);
		Func<string> crewCourier = () => LaptopExtras.DoCourier(st, b, save);

		switch (c)
		{
		case "bunker":
		{
			Header("Сырьё");
			Act(bizMenu, "Сырьё · сам (угон)", "Миссия кражи сырья, как в онлайне", () => BunkerWorld.Instance?.PhoneSteal(st, save) ?? "Не готово", close: true, enabled: b.Supplies < 100);
			int price = McSupplies.Price(b);
			Act(bizMenu, "Купить сырьё", "Оплаченное сырьё привезут в бункер через 10 мин", () => BuySupplies(b, price), enabled: b.Supplies < 100, alt: "$" + price.ToString("N0"));
			Act(bizMenu, "Сырьё · сотрудники", fetchDesc, crewFetch, enabled: fetchOk);
			Header("Продажа оружия");
			long ls = (long)(BunkerCore.SalePrice(b, true) * WarehouseHeat.Market(st, "bunker", "bunker"));
			long bc = (long)(BunkerCore.SalePrice(b, false) * WarehouseHeat.Market(st, "bunker", "bunker"));
			Act(bizMenu, "Продать · сам, Блэйн", "Миссия продажи, до $" + bc.ToString("N0"), () => BunkerWorld.Instance?.PhoneSale(st, true, false, save) ?? "Не готово", close: true, enabled: b.Stock > 0);
			Act(bizMenu, "Продать · сам, город", "Миссия продажи в Лос-Сантосе, дороже: до $" + ls.ToString("N0"), () => BunkerWorld.Instance?.PhoneSale(st, true, true, save) ?? "Не готово", close: true, enabled: b.Stock > 0);
			Act(bizMenu, "Продать · сотрудники", "Рабочие везут товар с охраной, +$" + bc.ToString("N0") + " по прибытии", () => BunkerWorld.Instance?.PhoneSale(st, false, false, save) ?? "Не готово", enabled: b.Stock > 0);
			Header("Исследования");
			int a = BunkerCore.Assignment(st, b);
			string[] an = { "производство", "исследования", "производство и исследования" };
			for (int i = 0; i < 3; i++)
			{
				int ai = i;
				Act(bizMenu, "Рабочие: " + an[i].Replace("производство и исследования", "оба дела") + (a == i ? " ✓" : ""), "Чем заняты рабочие бункера", () => { BunkerCore.SaveAssignment(st, b, ai, save); return ""; }, enabled: a != i && !(ai > 0 && BunkerCore.AllUnlocked(st)));
			}
			long ft = BunkerCore.FastTrackPrice(BunkerCore.ResearchPercent(st, b));
			Act(bizMenu, "Ускорить исследование", "Сам оплачиваете — текущее исследование завершится", () => FastTrack(b), enabled: !BunkerCore.AllUnlocked(st), alt: "$" + ft.ToString("N0"));
			Computer("бункера", () => BunkerWorld.Instance != null && BunkerWorld.Instance.OpenRemote(st, save, () => { }));
			break;
		}
		case "hangar":
		{
			Header("Груз");
			Act(bizMenu, "Груз · сам", "Миссия угона груза, как в онлайне", () => HangarWorld.Instance?.PhoneSource(st, save) ?? "Не готово", close: true, enabled: fetchOk);
			Act(bizMenu, "Груз · сотрудники", fetchDesc, crewFetch, enabled: fetchOk);
			Header("Продажа");
			Act(bizMenu, "Продать · сам, воздух", "Миссия продажи всего груза", () => HangarWorld.Instance?.PhoneSale(st, true, save) ?? "Не готово", close: true, enabled: courierOk);
			Act(bizMenu, "Продать · сам, земля", "Миссия продажи всего груза", () => HangarWorld.Instance?.PhoneSale(st, false, save) ?? "Не готово", close: true, enabled: courierOk);
			Act(bizMenu, "Продать · сотрудники", courierDesc, crewCourier, enabled: courierOk);
			HeatGuard("hangar", "hangar", "ангара", b);
			Computer("ангара", () => HangarWorld.Instance != null && HangarWorld.Instance.OpenRemote(st, save, () => { }));
			break;
		}
		case "nightclub":
		{
			Header("Реклама клуба");
			Act(bizMenu, "Реклама · сам", "Миссия рекламы, популярность до 100%", () => NightclubWorld.Instance?.PhonePromotion(st, save) ?? "Не готово", close: true);
			Act(bizMenu, "Реклама · сотрудники", "Промоутеры клуба раздают флаеры (~10 мин, удача 90%) — популярность до 100%. Зарплата и премия.", () => CrewPromotion(b));
			Header("Груз для склада");
			Act(bizMenu, "Груз · сам", "Заберите фургон с грузом в городе и привезите к клубу — в самый пустой товар.", () => NightclubWorld.Instance?.PhoneSource(st, -1, save) ?? "Не готово", close: true, enabled: fetchOk);
			Act(bizMenu, "Груз · сотрудники", fetchDesc, crewFetch, enabled: fetchOk);
			for (int cg = 0; cg < 7; cg++)
			{
				if (!NightclubCore.SourceOwned(st, cg)) continue;
				int gi = cg;
				bool gOk = LaptopExtras.FetchInfo(st, b, out _, out string glabel, out _, gi);
				string gname = NightclubCatalog.GoodsRu[gi] + " " + NightclubCore.Stock(st, b)[gi] + "/" + NightclubCore.Capacity(b, gi);
				Act(bizMenu, "«" + NightclubCatalog.GoodsRu[gi] + "» · сам", "Миссия-доставка именно этого товара. Сейчас на складе: " + gname, () => NightclubWorld.Instance?.PhoneSource(st, gi, save) ?? "Не готово", close: true, enabled: gOk);
				Act(bizMenu, "«" + NightclubCatalog.GoodsRu[gi] + "» · рабочие", gOk ? "Водитель и охранник привезут: " + glabel + ". Рабочим — зарплата и премия." : "Сейчас не нужно (склад этого товара полон)", () => LaptopExtras.DoFetch(st, b, save, gi), enabled: gOk);
			}
			Header("Товар склада");
			Act(bizMenu, "Продать · сам", "Миссия продажи всего товара склада", () => NightclubWorld.Instance?.PhoneSale(st, save) ?? "Не готово", close: true, enabled: courierOk);
			Act(bizMenu, "Продать · сотрудники", courierDesc, crewCourier, enabled: courierOk);
			Computer("клуба", () => NightclubWorld.Instance != null && NightclubWorld.Instance.OpenRemote(st, save, () => { }));
			break;
		}
		case "cargo_wh":
		{
			Header("Спецгруз");
			int idx = b.Location;
			Act(bizMenu, "Закупить груз · сам", "Миссия закупки 3 ящиков, как в онлайне", () => CargoSelfSource(b), close: true, enabled: fetchOk, alt: "$" + CargoCore.SourceCost[2].ToString("N0"));
			Act(bizMenu, "Закупить груз · рабочие", fetchDesc, crewFetch, enabled: fetchOk);
			Act(bizMenu, "Продать · сам", "Откроется экран продажи склада: выберите покупателя", () => CargoWorld.Instance != null && CargoWorld.Instance.OpenRemote(idx, sell: true) ? null : "Сейчас нельзя", close: true, enabled: courierOk);
			Act(bizMenu, "Продать · сотрудники", courierDesc, crewCourier, enabled: courierOk);
			HeatGuard("cargo", "ceo_office", "склада", b);
			break;
		}
		case "vehicle_wh":
		{
			Header("Машины");
			string why = VehicleCargoWorld.Instance?.CannotSource(st);
			Act(bizMenu, "Угнать машину · сам", why ?? "СекьюроСерв укажет машину; угоните и доставьте на склад", () => { if (VehicleCargoWorld.Instance == null) return "Не готово"; string w = VehicleCargoWorld.Instance.CannotSource(st); if (w != null) return w; VehicleCargoWorld.Instance.StartSourcePublic(st); return null; }, close: true, enabled: why == null);
			Act(bizMenu, "Угнать машину · рабочие", fetchDesc, crewFetch, enabled: fetchOk);
			Header("Экспорт");
			Act(bizMenu, "Экспорт · сам", "Откроется экран экспорта склада", () => VehicleCargoWorld.Instance != null && VehicleCargoWorld.Instance.OpenRemote(() => { }) ? null : "Сейчас нельзя", close: true, enabled: VCars(st) > 0);
			Act(bizMenu, "Экспорт · рабочие", "Рабочие с охраной отвезут самую дорогую машину. Зарплата и премия.", () => VehicleCargoWorld.Instance?.PhoneStaffExport(st) ?? "Не готово", enabled: VCars(st) > 0);
			break;
		}
		case "acid_lab":
		{
			Header("Сырьё");
			int need = 100 - b.Supplies;
			Act(bizMenu, "Купить сырьё", "$600 за единицу, минимум 20", () => AcidBuy(b), enabled: need >= 20, alt: need >= 20 ? "$" + AcidCore.SupplyPrice(need).ToString("N0") : null);
			Act(bizMenu, "Сырьё · сотрудники", fetchDesc, crewFetch, enabled: fetchOk);
			Header("Продажа");
			Act(bizMenu, "Продать · сам", "На мотоцикле Manchez, 5 точек", () => AcidLabWorld.Instance?.PhoneSale(st) ?? "Не готово", close: true, enabled: b.Stock > 0);
			Act(bizMenu, "Продать · сотрудники", courierDesc, crewCourier, enabled: courierOk);
			HeatGuard("acid", "acid_lab", "лаборатории", b);
			break;
		}
		case "garment_factory":
		{
			Header("Ткань");
			Act(bizMenu, "Купить ткань", "+40 ткани, сразу на складе", () => { string r = GarmentExtras.BuyFabric(b); Notification.PostTicker("~y~Фабрика:~s~ " + r, isImportant: true); return ""; }, enabled: b.Supplies < 100, alt: "$6 000");
			Act(bizMenu, "Ткань · сотрудники", fetchDesc, crewFetch, enabled: fetchOk);
			Header("Одежда");
			bizMenu.Add(new NativeItem("Продать · оптовик", "Оптовик Darnell сам забирает до 10 партий раз в 48 мин") { Enabled = false });
			Act(bizMenu, "Продать · сотрудники", courierDesc, crewCourier, enabled: courierOk);
			GarmentJobs();
			break;
		}
		case "carwash":
		{
			if (SimpleBiz.Is(c)) break;
			Header("Моющие средства");
			Act(bizMenu, "Купить средства", "+50 сразу на складе", () => { Notification.PostTicker("~y~Автомойка:~s~ " + CarwashExtras.BuySupplies(b), isImportant: true); return ""; }, enabled: b.Supplies < 100, alt: "$5 000");
			Act(bizMenu, "Средства · сотрудники", fetchDesc, crewFetch, enabled: fetchOk);
			break;
		}
		case "salvage_yard":
		{
			Header("Машины на разборку");
			Act(bizMenu, "Эвакуатор · сам", "Метка на свалку: у ворот ваш эвакуатор — брошенная машина появится, отвезите её на свалку", () => { World.WaypointPosition = LaptopExtras.PosOf(b); return "~y~Свалка:~s~ метка поставлена — подойдите к эвакуатору у ворот."; }, close: true);
			Act(bizMenu, "Эвакуатор · рабочие", fetchDesc, crewFetch, enabled: fetchOk);
			if (OwnerPicks.Mech("salvage_yard", "dismantle"))
				bizMenu.Add(new NativeItem("Заказы (×2): " + string.Join(", ", SalvageChop.ChopList(st).Select(SalvageChop.Nice)), "Пригоните такую машину к воротам — «E — сдать на разборку»") { Enabled = false });
			break;
		}
		case "auto_shop":
		{
			Header("Заказы клиентов");
			AutoShopWorld w = AutoShopWorld.Instance;
			string lbl = w?.PhoneReadyLabel();
			bool ready = lbl != null;
			Act(bizMenu, "Доставить · сам", ready ? lbl + " — машина ждёт в мастерской" : "Нет готовых заказов", () => { string r = w?.PhoneDeliver(0) ?? "Не готово"; if (r != null && r.StartsWith("Машина клиента")) World.WaypointPosition = LaptopExtras.PosOf(b); return r; }, close: true, enabled: ready);
			Act(bizMenu, "Доставить · механик", ready ? lbl + " — везёт долго, может повредить" : "Нет готовых заказов", () => w?.PhoneDeliver(1) ?? "Не готово", enabled: ready);
			Act(bizMenu, "Доставить · курьер", ready ? lbl + " — эвакуатор с охраной" : "Нет готовых заказов", () => w?.PhoneDeliver(2) ?? "Не готово", enabled: ready);
			Header("Запчасти");
			Act(bizMenu, "Купить запчасти", "+50 запчастей", () => { Notification.PostTicker("~y~Автомастерская:~s~ " + VehicleWear.BuyParts(st, b), isImportant: true); return ""; }, enabled: b.Supplies < 100, alt: "$25 000");
			break;
		}
		case "agency":
		{
			Header("Контракты");
			Act(bizMenu, "Контракт · сам", "Первый из предложенных контрактов агентства", () => !PayphoneHits.Running && AgencyCore.TryStart(st, b, 0, new Random(), save) ? null : "Сейчас нельзя (уже идёт контракт или перерыв)", close: true);
			break;
		}
		case "ceo_office":
		{
			Header("Офис CEO");
			Act(bizMenu, "Помощники", "Управляющие закупок и продаж: люди, цели заполнения, режим продаж", () => { AssistantsMenu.Open(st, save); return null; }, close: true);
			Extra2("Помощник CEO", OpenCeo);
			break;
		}
		case "bail_office":
		{
			var bb = new NativeItem("Доска розыска", "Каждого беглеца — сами или сотрудники");
			bb.Activated += (o, e) => { bizMenu.Visible = false; BountyBoard.Open(bizMenu); };
			bizMenu.Add(bb);
			break;
		}
		case "arcade":
		{
			if (ArcadeBridge.Active)
				Act(bizMenu, "В командный пункт", "Подвал аркады: главный пульт, ноутбук, гараж", () => { ArcadeBridge.GoBasement(); return null; }, close: true);
			break;
		}
		case "mansion":
			Extra2("ИИ-консьерж", OpenConcierge);
			break;
		default:
			if (mc >= 0)
			{
				Header("Сырьё");
				Act(bizMenu, "Сырьё · сам (угон)", "Миссия кражи сырья, как в онлайне", () => McFactoryWorld.Instance?.PhoneResupply(st, b, save) ?? "Не готово", close: true, enabled: b.Supplies < 100);
				int price = McSupplies.Price(b);
				Act(bizMenu, "Купить сырьё", "Оплаченное сырьё привезут через 10 мин", () => BuySupplies(b, price), enabled: b.Supplies < 100, alt: "$" + price.ToString("N0"));
				Act(bizMenu, "Сырьё · сотрудники", fetchDesc, crewFetch, enabled: fetchOk);
				Header("Продажа");
				Act(bizMenu, "Продать · сам", "Миссия продажи товара", () => McFactoryWorld.Instance?.PhoneSale(st, b, save) ?? "Не готово", close: true, enabled: b.Stock > 0);
				Act(bizMenu, "Продать · сотрудники", courierDesc, crewCourier, enabled: courierOk);
			}
			else
			{

				if (fx != null) Act(bizMenu, "Груз · сотрудники", fetchDesc, crewFetch, enabled: fetchOk);
				if (courierOk) Act(bizMenu, "Курьер · сотрудники", courierDesc, crewCourier);
			}
			break;
		}
	}

	private static void GarmentJobs()
	{
		Header("Darnell Inc.");
		int f = GarmentFiles.Active(st);
		bool busy = GarmentMission.Running || GarmentFiles.CrewBusy(st, out _, out _, out _);
		if (f < 0)
		{
			int p = GarmentFiles.Priority();
			int cool = GarmentFiles.CooldownLeft(st);
			Act(bizMenu, "Открыть файл: " + GarmentFiles.FileName[p] + " (★ ×2)", cool > 0 ? "Следующий файл через " + cool + " с" : "Подготовка $" + GarmentFiles.SetupCost.ToString("N0") + ", награда $" + GarmentFiles.Pay(p).ToString("N0"), () => GarmentFiles.Open(st, p, save) ?? "", enabled: cool <= 0);
			return;
		}
		int op = -1;
		for (int k = 0; k < 3 && op < 0; k++) if (!GarmentFiles.PrepDone(st, k)) op = k;
		if (op < 0) op = 3;
		int fop = op;
		string what = GarmentFiles.OpName[f, op];
		Act(bizMenu, what + ": сам", "Цели и метки — как в онлайн-миссии", () => { GarmentMission.Start(f, fop); return null; }, close: true, enabled: !busy);
		Act(bizMenu, what + ": сотрудники", "~" + (op == 3 ? GarmentFiles.CrewFinaleMin : GarmentFiles.CrewPrepMin) + " мин, удача " + (op == 3 ? GarmentFiles.CrewFinaleChance : GarmentFiles.CrewPrepChance) + "%. Зарплата и премия.", () => GarmentFiles.SendCrew(st, f, fop, save) ?? "", enabled: !busy);
	}

	private static string BuySupplies(BusinessState b, int price)
	{
		if (!BusinessBank.CanSpend(GssiLedger.KeyOf(b), price)) return "Нужно $" + price.ToString("N0");
		bool ok = McSupplies.TryOrder(st, b, price, save);
		Game.Player.Money = (int)Math.Min(int.MaxValue, Math.Max(0L, st.Bank));
		if (!ok) return "Сейчас нельзя купить (сырьё уже едет или идёт задание)";

		return "~g~Сырьё оплачено~s~ — привезут через 10 мин.";
	}

	private static string AcidBuy(BusinessState b)
	{
		st.Bank = Game.Player.Money;
		bool ok = AcidCore.TryBuySupplies(st, b, save);
		Game.Player.Money = (int)Math.Min(int.MaxValue, Math.Max(0L, st.Bank));
		return ok ? "~g~Сырьё куплено." : "Не хватает денег или сырьё уже есть";
	}

	private static string FastTrack(BusinessState b)
	{
		st.Bank = Game.Player.Money;
		bool ok = BunkerCore.TryFastTrack(st, b, new Random(), out int project, save);
		Game.Player.Money = (int)Math.Min(int.MaxValue, Math.Max(0L, st.Bank));
		return ok && project >= 0 ? "~g~Исследование ускорено." : "Сейчас нельзя ускорить (нет денег или проекта)";
	}

	private static string CargoSelfSource(BusinessState b)
	{
		if (CargoWorld.Instance == null) return "Не готово";
		string cd = DispatchCooldown.Wait(st, b);
		if (cd != null) return cd;
		CargoWorld.Instance.StartSourceFromPc(b.Location, 3);
		return null;
	}

	private const string PromoLabel = "реклама клуба";

	private static string CrewPromotion(BusinessState b)
	{
		if (CrewJobs.Busy(PromoLabel)) return "Промоутеры уже работают";
		if (NightclubCore.ReadJob(st) != null) return "Уже идёт задание клуба";
		int cd = NightclubCore.ManagementCooldownLeft(st, b);
		if (cd > 0) return "Перерыв: следующая реклама через " + (cd / 60000 + 1) + " мин";
		if (!ClickGuard.Allow("promo|" + b.Id)) return "Уже отправлены";
		PlayerState s = st;
		Action sv = save;
		CrewJobs.Send("nightclub", PromoLabel, 0, 90, 10, McMissionKit.Street(LaptopExtras.PosOf(b) + new GTA.Math.Vector3(250f, 150f, 0f)), () =>
		{
			NightclubCore.SetPopularity(s, b, 1000);
			try { sv(); } catch { }
			Notification.PostTicker("~g~Клуб:~s~ промоутеры справились — популярность 100%.", isImportant: true);
		});
		return "";
	}

	private static void HeatGuard(string kind, string owner, string what, BusinessState b)
	{
		if (!WarehouseHeat.GuardsEnabled) return;
		bool g = WarehouseHeat.Guarded(st, kind, b.Location);
		Act(bizMore, g ? "Охрана склада · уволить" : "Охрана склада · нанять", (g ? "Охрана " + what + " сейчас нанята" : "Охрана " + what + ": $50 000 и $5 000 за 48 мин"), () => { Notification.PostTicker(WarehouseHeat.ToggleGuard(st, kind, owner, b.Location, Title(b)), isImportant: true); return ""; });
	}

	private static void Computer(string title, Func<bool> open)
	{
		Act(bizMenu, "Компьютер бизнеса", "Экран бизнеса, как на месте: все кнопки.", () => open() ? null : "Сейчас нельзя (вы внутри или экран уже открыт)", close: true);
	}

	private static void Extra2(string title, Action act)
	{
		if (act == null) return;
		Act(bizMenu, title, title == "Помощник CEO" ? "Машины и работы VIP" : "", () => { act(); return null; }, close: true);
	}

	private static void Header(string text)
	{
		bizMenu.Add(new NativeSeparatorItem(text));
	}

	private static void Act(NativeMenu m, string title, string desc, Func<string> act, bool close = false, bool enabled = true, string alt = null)
	{
		var it = new NativeItem(title, desc ?? "") { Enabled = enabled };
		if (!string.IsNullOrEmpty(alt)) it.AltTitle = alt;
		it.Activated += (o, e) =>
		{
			if (!ClickGuard.Allow("phone|" + title)) return;
			string r;
			try { r = act(); }
			catch (Exception ex) { GssiLog.Write("phone helper: " + title + ": " + ex.Message); r = "Не получилось"; }
			GssiLog.Write("phone helper: " + title + " -> " + (r == null ? "ok" : r.Length == 0 ? "ok (msg)" : r));
			if (r == null)
			{
				Notification.PostTicker("~g~Готово:~s~ " + title, isImportant: true);
				if (close) { CloseAll(); return; }
			}
			else if (r.Length > 0)
			{
				Notification.PostTicker(r.StartsWith("~") ? r : "~r~" + r, isImportant: true);
			}

			if (m == bizMenu && cur != null && bizMenu.Visible) { int i = bizMenu.SelectedIndex; OpenBusiness(cur); if (i >= 0 && i < bizMenu.Items.Count) bizMenu.SelectedIndex = i; }
			else if (m == bizMore && cur != null && bizMore.Visible) { int i = bizMore.SelectedIndex; OpenBusiness(cur); bizMenu.Visible = false; bizMore.Visible = true; if (i >= 0 && i < bizMore.Items.Count) bizMore.SelectedIndex = i; }
			else if (m == fleet && fleet.Visible) { int i = fleet.SelectedIndex; FillFleet(); if (i >= 0 && i < fleet.Items.Count) fleet.SelectedIndex = i; }
			else if (m == main && main.Visible) { int i = main.SelectedIndex; FillMain(); if (i >= 0 && i < main.Items.Count) main.SelectedIndex = i; }
		};
		m.Add(it);
	}

	internal static void Choose(string title, string subtitle, string selfTitle, string selfDesc, Func<string> self, string crewTitle, string crewDesc, Func<string> crew)
	{
		Build();
		choice.Clear();
		choice.Name = title + " · " + subtitle;
		openedAt = Game.GameTime;
		Add(choice, selfTitle, selfDesc, self);
		Add(choice, crewTitle, crewDesc, crew);
		var cancel = new NativeItem("Отмена", "");
		cancel.Activated += (o, e) => choice.Visible = false;
		choice.Add(cancel);
		main.Visible = false;
		bizMenu.Visible = false;
		choice.Visible = true;
	}

	private static void Add(NativeMenu m, string t, string d, Func<string> act)
	{
		var it = new NativeItem(t, d ?? "");
		it.Activated += (o, e) =>
		{
			if (!ClickGuard.Allow("choice|" + t)) return;
			m.Visible = false;
			string r;
			try { r = act(); }
			catch (Exception ex) { GssiLog.Write("choice: " + t + ": " + ex.Message); r = "Не получилось"; }
			GssiLog.Write("choice: " + t + " -> " + (r ?? "ok"));
			if (!string.IsNullOrEmpty(r)) Notification.PostTicker("~r~" + r, isImportant: true);
		};
		m.Add(it);
	}

	private static void CloseAll()
	{
		main.Visible = false;
		bizMenu.Visible = false;
		bizMore.Visible = false;
		fleet.Visible = false;
		more.Visible = false;
		choice.Visible = false;
	}

	internal static void Tick()
	{

		if (!pool.AreAnyVisible) phoneOff = false;
		else if (Game.GameTime - openedAt > 300)
		{
			Ped me = Game.Player.Character;
			bool phoneUp = me != null && me.Exists() && Function.Call<bool>(Hash.IS_PED_RUNNING_MOBILE_PHONE_TASK, me);
			if (!phoneUp) phoneOff = true;
			if (me == null || !me.Exists() || me.IsDead || (phoneOff && phoneUp))
			{
				CloseAll();
				GssiLog.Write("phone helper: closed (phone/death)");
			}
		}
		pool.Process();
		MenuWheel.Tick(pool);

		if (pool.AreAnyVisible || LaptopApps.Visible || ArcadeGames.Visible || InteriorProps.Visible)
		{
			lastVisible = Game.GameTime;
		}
		if (Game.GameTime - lastVisible < 500)
		{
			Game.DisableControlThisFrame(Control.FrontendPause);
			Game.DisableControlThisFrame(Control.FrontendPauseAlternate);
		}
	}
}
