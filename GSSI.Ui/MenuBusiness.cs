using System;
using System.Collections.Generic;
using System.Linq;
using GssiLife;
using GSSI.Core;

namespace GSSI.Ui;

public partial class Menu
{
	private static readonly Col BizCol = new Col(242, 197, 17);

	private string bizSellConfirm;

	private float bizSellUntil;

	public static string BizName(string category)
	{
		switch (category)
		{
			case "ceo_office": return "Офис CEO";
			case "cargo_wh": return "Склад спецгруза";
			case "vehicle_wh": return "Склад машин (экспорт)";
			case "bunker": return "Бункер";
			case "hangar": return "Ангар";
			case "nightclub": return "Ночной клуб";
			case "vehicles": return "Покупка транспорта";
			case "mc_clubhouse": return "Байкерский клуб";
			case "auto_shop": return "Автомастерская";
			case "agency": return "Агентство";
			case "arcade": return "Аркада";
			case "mansion": return "Особняк";
			case "acid_lab": return "Кислотная лаборатория";
			case "salvage_yard": return "Свалка";
			case "bail_office": return "Офис поручителя";
			case "garment_factory": return "Швейная фабрика";
			case "carwash": return "Автомойка";
			case "smoke_on_the_water": return "Smoke on the Water";
			case "higgins_helitours": return "Вертолётные туры";
			default:
				if (GssiLife.StoryBiz.Is(category)) return GssiLife.StoryBiz.Name(category);
				if (category != null && category.StartsWith("mc_")) return "Цех байкеров (" + category.Substring(3) + ")";
				return string.IsNullOrEmpty(category) ? "Бизнес" : category;
		}
	}

	private List<MapMarket.Item> bizItems = new List<MapMarket.Item>();

	private List<BusinessState> bizStates = new List<BusinessState>();
	private List<bool> bizHasPos = new List<bool>();
	private string bizSelId;
	private int bizListScroll;
	private float bizItemsAt = -10f;
	private int bizSel = -1;
	private float bizFitW;
	private int mapOwner;

	private static string BizAbbr(string c)
	{
		switch (c)
		{
			case "ceo_office": return "CEO";
			case "cargo_wh": return "СК";
			case "vehicle_wh": return "АВ";
			case "bunker": return "БН";
			case "hangar": return "АН";
			case "nightclub": return "НК";
			case "mc_clubhouse": return "МК";
			case "auto_shop": return "АМ";
			case "agency": return "АГ";
			case "arcade": return "АР";
			case "mansion": return "ОС";
			case "acid_lab": return "ЛБ";
			case "salvage_yard": return "СВ";
			case "bail_office": return "ПЗ";
			case "garment_factory": return "ШФ";
			case "carwash": return "МЙ";
			default: return c != null && c.StartsWith("mc_") ? "Ц" : "Б";
		}
	}

	private static Col BizColor(string c)
	{
		switch (c)
		{
			case "ceo_office": return new Col(242, 197, 17);
			case "cargo_wh": return new Col(196, 140, 80);
			case "vehicle_wh": return new Col(90, 150, 240);
			case "bunker": return new Col(140, 160, 80);
			case "hangar": return new Col(110, 200, 230);
			case "nightclub": return new Col(190, 110, 240);
			case "mc_clubhouse": return new Col(220, 70, 60);
			case "auto_shop": return new Col(250, 140, 40);
			case "agency": return new Col(60, 200, 170);
			case "arcade": return new Col(240, 100, 170);
			case "mansion": return new Col(235, 225, 200);
			case "acid_lab": return new Col(120, 230, 80);
			case "salvage_yard": return new Col(160, 160, 160);
			case "bail_office": return new Col(120, 140, 220);
			case "garment_factory": return new Col(230, 150, 200);
			case "carwash": return new Col(80, 220, 240);
			default: return c != null && c.StartsWith("mc_") ? new Col(200, 90, 70) : BizCol;
		}
	}

	private void RefreshBizList(GssiLifeScript az)
	{
		bizItems = new List<MapMarket.Item>();
		bizStates = new List<BusinessState>();
		bizHasPos = new List<bool>();
		PlayerState st = az.StateForMenu;
		if (st == null) return;
		foreach (BusinessState b in st.Businesses.Values.Where(x => x.Owned).OrderBy(x => BizName(x.Category)))
		{
			string name = null;
			try { name = MapMarket.Offer(b.Category, b.Location)?.Name; } catch { }
			if (string.IsNullOrEmpty(name))
			{
				try
				{
					PropertyDef d = PropertyRegistry.Find(b.Category);
					if (d != null && b.Location >= 0 && b.Location < d.Sites.Length) name = d.Sites[b.Location].Name;
				}
				catch { }
			}
			bool has = false;
			GTA.Math.Vector3 pos = GTA.Math.Vector3.Zero;
			try
			{
				if (b.Category == "cargo_wh" && b.Location >= 0 && b.Location < CargoWorld.Entrances.Length) { pos = CargoWorld.Entrances[b.Location]; has = true; }
				else has = GangLink.PositionOf(b.Category, b.Location, out pos);
			}
			catch { }
			bizItems.Add(new MapMarket.Item { Category = b.Category, Location = b.Location, Name = string.IsNullOrEmpty(name) ? BizName(b.Category) : name, Owned = true, Price = 0, Pos = pos });
			bizStates.Add(b);
			bizHasPos.Add(has);
		}

		try
		{
			if (GssiLife.SmokeStory.Owned)
			{
				var sp = GssiLife.StoryBiz.Find("story_smoke");
				bizItems.Add(new MapMarket.Item { Category = GssiLife.SmokeStory.Category, Location = 0, Name = "Веспуччи (сюжетный, GSSI)", Owned = true, Price = 0, Pos = sp != null ? sp.Pos : GTA.Math.Vector3.Zero });
				bizStates.Add(null);
				bizHasPos.Add(sp != null);
			}
		}
		catch { }
		bizSel = -1;
		if (bizSelId != null) for (int bi = 0; bi < bizStates.Count; bi++) if (BizKey(bi) == bizSelId) { bizSel = bi; break; }
	}

	private string BizKey(int i) => i < 0 || i >= bizStates.Count ? null : bizStates[i] != null ? bizStates[i].Id : "story:" + bizItems[i].Category;

	private static string BizStockLine(PlayerState s, BusinessState b)
	{
		string line = "";
		try
		{
			string c = b.Category;
			if (GssiLife.SimpleBiz.Is(c)) line = "доход " + MoneyShort(GssiLife.SimpleBiz.Daily(s, b)) + " в сутки";
			else if (c == "hangar") line = "груз " + HangarCore.Total(HangarCore.Cargo(s, b)) + " ящ.";
			else if (c == "nightclub") line = "товар " + NightclubCore.Stock(s, b).Sum() + " ед.";
			else if (c == "cargo_wh") line = "ящиков " + b.Stock;
			else if (c == "bunker" || c == "acid_lab" || c == "garment_factory" || McExtras.TypeOf(c) >= 0) line = "товар " + b.Stock + " · сырьё " + b.Supplies;
			else if (c == "carwash" || c == "auto_shop") line = "запасы " + b.Supplies + "/100";
		}
		catch { }
		if (GssiLife.BusinessBank.SafeOf(b.Id) > 0 && !GssiLife.SimpleBiz.Is(b.Category)) line += (line.Length > 0 ? " · " : "") + "сейф " + MoneyShort(GssiLife.BusinessBank.SafeOf(b.Id));
		return line;
	}

	private void SelectBiz(int i)
	{
		bizSel = i;
		bizSelId = BizKey(i);
		Gfx.Sound("SELECT");
	}

	private static string MoneyShort(long v) => v >= 1000000 ? "$" + (v / 1000000.0).ToString("0.##") + " млн" : "$" + v.ToString("N0");

	private float bizOptAt;

	private void DrawBusiness(float slide)
	{

		float PW = Math.Min(Gfx.VW - 80f, 1720f), PH = 960f;
		float x0 = (Gfx.VW - PW) / 2f;
		float y0 = (1080f - PH) / 2f + slide;
		Panel(x0, y0, PW, PH);
		if (BackButton(x0 + 34f, y0 + 28f)) return;
		Header(x0 + 94f, y0 + 28f, PW - 128f, "Бизнесы", "Ваши предприятия: список слева, значки на карте · колесо — приближение · тянуть — двигать", Loc.T("hint.back"));

		if (Ui.Button("biz.entedit", x0 + PW - 32f - 476f, y0 + 84f, 230f, 38f, GssiLife.EntranceBook.EditMode ? "Входы: правка ВКЛ" : "Входы: правка", GssiLife.EntranceBook.EditMode ? BtnStyle.Primary : BtnStyle.Normal, true, 0.28f)) GssiLife.EntranceBook.ToggleEdit();
		if (Ui.Button("biz.entall", x0 + PW - 32f - 230f, y0 + 84f, 230f, 38f, GssiLife.EntranceBook.ShowAll ? "Убрать входы с карты" : "Показать все входы", BtnStyle.Normal, true, 0.28f)) GssiLife.EntranceBook.ToggleShowAll();
		GssiLifeScript az = GssiLifeScript.Instance;
		float top = y0 + 130f;
		float h = y0 + PH - 32f - top;

		float lx = x0 + 32f, lw = 300f;
		float mx = lx + lw + 18f, mw = PW - 64f - 460f - 24f - lw - 18f;
		if (az == null)
		{
			Gfx.Paragraph("Бизнесы ещё загружаются. Откройте окно через несколько секунд.", mx + 22f, top + 60f, mw - 44f, 0.32f, Theme.Muted);
			return;
		}
		if (Ui.Time - bizItemsAt > 1f) { RefreshBizList(az); bizItemsAt = Ui.Time; }

		if (Ui.Button("biz.dispatch", x0 + PW - 32f - 476f - 340f, y0 + 84f, 330f, 38f, "Помощники", BtnStyle.Primary, true, 0.28f))
			OpenAfterClose("dispatch", () => AssistantsMenu.Open(az.StateForMenu, az.SaveNow));

		Gfx.Rect(lx, top, lw, h, Theme.Surface);
		Gfx.Rect(lx, top, lw, 4f, BizCol);
		Label("Ваши предприятия: " + bizItems.Count, lx + 18f, top + 16f);
		float rowH = 62f, listTop = top + 48f;
		int vis = Math.Max(1, (int)((h - 56f) / rowH));
		if (bizItems.Count == 0)
		{
			Gfx.Paragraph("Предприятий пока нет. Купить — F3 → «Интернет» (сайты Maze Bank, Dynasty 8, Prix).", lx + 18f, listTop + 8f, lw - 36f, 0.28f, Theme.Muted);
		}
		Ui.Scroll(ref bizListScroll, bizItems.Count, vis, (int r) => "biz.row." + r, lx + 8f, listTop, lw - 22f, vis * rowH);
		for (int r = bizListScroll; r < bizItems.Count && r < bizListScroll + vis; r++)
		{
			float ry = listTop + (r - bizListScroll) * rowH;
			string rid = "biz.row." + r;
			bool rh = Ui.Reg(rid, lx + 8f, ry, lw - 22f, rowH - 6f);
			bool rs = r == bizSel;
			Gfx.Rect(lx + 8f, ry, lw - 22f, rowH - 6f, rs ? Theme.SurfaceHi : (rh || Ui.Focused(rid) ? new Col(40, 44, 52) : new Col(24, 27, 33)));
			Gfx.Rect(lx + 8f, ry, 5f, rowH - 6f, BizColor(bizItems[r].Category));
			Gfx.Text(Gfx.Fit(BizName(bizItems[r].Category) + " · " + bizItems[r].Name, lw - 52f, 0.28f), lx + 22f, ry + 6f, 0.28f, Theme.Text);
			if (bizStates[r] != null) Gfx.Text(Gfx.Fit(BizStockLine(az.StateForMenu, bizStates[r]), lw - 52f, 0.28f), lx + 22f, ry + 32f, 0.28f, GssiLife.BusinessBank.SafeOf(bizStates[r].Id) > 0 ? new Col(63, 209, 122) : Theme.Muted);
			else Gfx.Text(Gfx.Fit("отмывание · бонус к траве МК", lw - 52f, 0.28f), lx + 22f, ry + 32f, 0.28f, Theme.Muted);
			if (Ui.Activated(rid, rh))
			{
				SelectBiz(r);
				if (bizHasPos[r]) { camX = bizItems[r].Pos.X; camY = bizItems[r].Pos.Y; }
			}
		}

		if (gw.Map.Loaded) RebuildMapCache();
		else if (boundsX2 <= boundsX1) { boundsX1 = -3800f; boundsX2 = 4300f; boundsY1 = -4000f; boundsY2 = 7800f; }
		if (mapOwner != 2) { mapOwner = 2; bizFitW = -1f; }
		if (bizFitW != mw) { FitMap(mw, h, all: true); bizFitW = mw; }
		MapInput(mx, top, mw, h);
		cleanMap = true;
		DrawMap(mx, top, mw, h);
		MapControls(mx, top, mw, h);
		cleanMap = false;
		float cx = mx + mw / 2f, cyy = top + h / 2f;
		for (int i = 0; i < bizItems.Count; i++)
		{
			var it = bizItems[i];
			string id = "biz.mk." + i;
			if (!bizHasPos[i]) { Ui.Ghost(id); continue; }
			float sx = cx + (it.Pos.X - camX) * mapScale;
			float sy = cyy - (it.Pos.Y - camY) * mapScale;
			if (sx < mx + 10f || sx > mx + mw - 10f || sy < top + 10f || sy > top + h - 10f) { Ui.Ghost(id); continue; }
			bool hov = Ui.Reg(id, sx - 16f, sy - 16f, 32f, 32f);
			bool sel = i == bizSel;
			Col fill = BizColor(it.Category);
			if (sel || hov) Gfx.Rect(sx - 20f, sy - 20f, 40f, 40f, Theme.Text);
			Gfx.Rect(sx - 16f, sy - 16f, 32f, 32f, new Col(10, 12, 16, 235));
			Gfx.Rect(sx - 13f, sy - 13f, 26f, 26f, fill);
			Gfx.TextMid(BizAbbr(it.Category), sx, sy, 0.28f, new Col(10, 12, 16), Align.Center, 4);
			if (mapScale > 0.12f || sel) Gfx.Text(Gfx.Fit(BizName(it.Category), 150f, 0.22f), sx, sy + 18f, 0.22f, new Col(235, 238, 242, 220), Align.Center);
			if (hov || Ui.Focused(id)) Ui.Tooltip = BizName(it.Category) + " · " + it.Name;
			if (Ui.Activated(id, hov))
			{
				SelectBiz(i);

				if (i < bizListScroll) bizListScroll = i;
				if (i >= bizListScroll + vis) bizListScroll = i - vis + 1;
			}
		}

		float rx = mx + mw + 24f, rw = 460f;
		Gfx.Rect(rx, top, rw, h, Theme.Surface);
		Gfx.Rect(rx, top, rw, 4f, BizCol);
		float by = top + 22f;
		if (bizSel >= 0 && bizSel < bizItems.Count)
		{
			var it = bizItems[bizSel];
			Label(BizName(it.Category), rx + 22f, by);
			by += 26f;
			by += Gfx.Paragraph(it.Name, rx + 22f, by, rw - 44f, 0.44f, Theme.Text, 4) + 8f;
			BusinessState bs = bizSel < bizStates.Count ? bizStates[bizSel] : null;
			if (!it.Owned)
			{
				Gfx.TextFit("Цена с вашей отделкой", rx + 22f, by, rw - 44f, 0.28f, Theme.Muted);
				Gfx.Text(MoneyShort(it.Price), rx + 22f, by + 24f, 0.6f, BizCol, Align.Left, 4);
				by += 80f;
				if (Ui.Button("biz.buy", rx + 22f, by, rw - 44f, 52f, "Купить", BtnStyle.Primary, true, 0.32f))
				{
					string msg = MapMarket.Buy(it);
					if (msg != null) Toast.Show("Бизнесы", msg, BizCol);
					bizItemsAt = -10f;
				}
				by += 62f;
				Gfx.Paragraph("Отделка — как в вашем конфигураторе. Без банды — покупка где угодно; когда вы в банде — только в её районах.", rx + 22f, by, rw - 44f, 0.28f, Theme.Muted);
				by += 46f;
			}
			else
			{
				long earned = GssiLedger.TotalIn(bs != null && McExtras.TypeOf(it.Category) >= 0 ? bs.Id : it.Category);
				Gfx.TextFit(GssiLife.SimpleBiz.Is(it.Category) ? "Ваш бизнес · накоплено за всё время" : "Ваш бизнес · заработал", rx + 22f, by, rw - 44f, 0.28f, Theme.Muted);
				Gfx.Text(earned > 0 ? "+" + MoneyShort(earned) : "пока без дохода", rx + 22f, by + 24f, 0.5f, new Col(63, 209, 122), Align.Left, 4);
				by += 76f;

				if (bs != null && GssiLife.SimpleBiz.Is(it.Category))
				{

					by += Math.Max(30f, Gfx.ParagraphMax("Доход: " + MoneyShort(GssiLife.SimpleBiz.Daily(az.StateForMenu, bs)) + " в игровые сутки (48 мин) — сам на счёт бизнесов", rx + 22f, by, rw - 44f, 0.28f, new Col(63, 209, 122), 3) + 6f);
				}
				else if (bs != null)
				{
					by += Math.Max(30f, Gfx.ParagraphMax(GssiLife.BusinessBank.SafeOf(bs.Id) > 0 ? "В сейфе " + MoneyShort(GssiLife.BusinessBank.SafeOf(bs.Id)) + " — заберите на месте («Поставить метку»)" : "Сейф пуст", rx + 22f, by, rw - 44f, 0.28f, GssiLife.BusinessBank.SafeOf(bs.Id) > 0 ? new Col(63, 209, 122) : Theme.Muted, 3) + 6f);
				}
				if (bs != null && OwnerPicks.Mech(it.Category, "resale"))
				{
					long val = GssiEconomy.Value(az.StateForMenu, bs);
					bool confirm = bizSellConfirm == bs.Id && Ui.Time < bizSellUntil;
					if (Ui.Button("biz.sell", rx + 22f, by, rw - 44f, 40f, confirm ? "Точно продать?" : "Продать за " + MoneyShort(val), confirm ? BtnStyle.Danger : BtnStyle.Normal, true, 0.28f))
					{
						if (confirm) { Toast.Show("Бизнесы", GssiEconomy.Sell(az.StateForMenu, bs), BizCol); az.SaveNow(); bizSellConfirm = null; bizItemsAt = -10f; }
						else { bizSellConfirm = bs.Id; bizSellUntil = Ui.Time + 3f; }
					}
					by += 46f;
				}
				int mcType = bs != null ? McExtras.TypeOf(it.Category) : -1;
				bool acid = bs != null && it.Category == "acid_lab";
				if (mcType >= 0 || acid)
				{
					var stt = az.StateForMenu;
					string cat = it.Category;
					int cap = acid ? 160 : McProduction.Table[mcType].Capacity;
					int mk = (int)Math.Round((WarehouseHeat.Market(stt, acid ? cat : bs.Id, cat) - 1f) * 100f);
					string line = string.Format("Товар {0}/{1} · сырьё {2}/100 · покупатели {3}{4}%", bs.Stock, cap, bs.Supplies, mk >= 0 ? "+" : "", mk);
					if (OwnerPicks.Mech(cat, "quality")) line += " · качество " + McExtras.Quality(stt, bs) + "%";
					if (OwnerPicks.Mech(cat, "grow")) line += " · уход " + McExtras.Care(stt, bs) + "%";
					by += Math.Max(28f, Gfx.ParagraphMax(Gfx.Fit(line, rw - 44f, 0.28f), rx + 22f, by, rw - 44f, 0.28f, Theme.Muted, 3) + 6f);
					float hw2 = (rw - 52f) / 2f;
					if (OwnerPicks.Mech(cat, "grow"))
					{
						if (Ui.Button("biz.tend", rx + 22f, by, hw2, 38f, "Полить и удобрить ($5 000)", BtnStyle.Normal, McExtras.Care(stt, bs) < 100, 0.28f))
						{ Toast.Show("Бизнесы", McExtras.Tend(stt, bs), BizCol); az.SaveNow(); }
					}
					if (OwnerPicks.Mech(cat, "chain"))
					{
						bool pk = McExtras.Packed(stt, bs);
						if (Ui.Button("biz.pack", rx + 30f + hw2, by, hw2, 38f, pk ? "Упаковка: вкл (+15%)" : "Упаковка: выкл", BtnStyle.Normal, true, 0.28f))
						{ Toast.Show("Бизнесы", McExtras.TogglePack(stt, bs), BizCol); az.SaveNow(); }
					}
					if (OwnerPicks.Mech(cat, "grow") || OwnerPicks.Mech(cat, "chain")) by += 46f;
					long mpay = (long)((acid ? AcidCore.SaleValue(bs) : McSales.Quote(mcType, bs, false)) * McExtras.PriceMul(stt, bs));
					long mnet = mpay * (100 - NpcDelivery.FeePercent) / 100;
					bool busy = stt.Data.ContainsKey("mc.mission");
					if (Ui.Button("biz.npcdel", rx + 22f, by, rw - 44f, 40f, "Доставить курьером весь товар  (+" + MoneyShort(mnet) + ")", BtnStyle.Primary, bs.Stock > 0 && !busy, 0.28f))
					{
						string err = NpcDelivery.Instance.Start(stt, cat, BizName(cat) + " — " + bs.Stock + " ед.", acid ? it.Pos : McFactoryCatalog.Factories[mcType].Sites[it.Location].Entrance, mpay, "speedo");
						if (err == null) { bs.Stock = 0; az.SaveNow(); }
						GssiLife.GssiNotify.Result(null, err, null);
					}
					by += 46f;
				}
				if (bs != null && it.Category == "bunker")
				{
					int mk = (int)Math.Round((WarehouseHeat.Market(az.StateForMenu, "bunker", "bunker") - 1f) * 100f);
					by += Math.Max(28f, Gfx.ParagraphMax(string.Format("Товар {0}/100 · сырьё {1}/100 · покупатели {2}{3}% · охрана {4}", bs.Stock, bs.Supplies, mk >= 0 ? "+" : "", mk, bs.SecurityLevel > 0 ? "есть" : "нет"), rx + 22f, by, rw - 44f, 0.28f, Theme.Muted, 3) + 6f);
					long bpay = (long)(BunkerCore.SalePrice(bs, false) * WarehouseHeat.Market(az.StateForMenu, "bunker", "bunker"));
					long bnet = bpay * (100 - NpcDelivery.FeePercent) / 100;
					if (Ui.Button("biz.npcdel", rx + 22f, by, rw - 44f, 40f, "Доставить курьером весь товар  (+" + MoneyShort(bnet) + ")", BtnStyle.Primary, bs.Stock > 0 && !BunkerCore.RaidActive(az.StateForMenu, null), 0.28f))
					{
						string err = NpcDelivery.Instance.Start(az.StateForMenu, "bunker", "оружие из бункера (" + bs.Stock + "%)", BunkerCatalog.Sites[it.Location].Entrance, bpay, "mule3");
						if (err == null) { bs.Stock = 0; az.SaveNow(); }
						GssiLife.GssiNotify.Result(null, err, null);
					}
					by += 46f;
				}
				if (bs != null && !GssiLife.SimpleBiz.Is(it.Category) && Ui.Button("biz.apps", rx + 22f, by, rw - 44f, 40f, "Приложения: угон, даркнет, Benny's, сотрудники", BtnStyle.Normal, true, 0.28f))
				{
					BusinessState appsBiz = bs;
					OpenAfterClose("apps " + appsBiz.Category, () => LaptopApps.Open(az.StateForMenu, appsBiz, az.SaveNow));
				}
				if (bs != null && !GssiLife.SimpleBiz.Is(it.Category)) by += 46f;

				if (bs != null && it.Category == "arcade" && ArcadeBridge.Active)
				{
					if (Ui.Button("biz.arcbase", rx + 22f, by, rw - 44f, 40f, "Спуститься в командный пункт (подвал аркады)", BtnStyle.Normal, true, 0.28f))
					{
						OpenAfterClose("arcade basement", ArcadeBridge.GoBasement);
					}
					by += 46f;
				}

				bool courierBelow = McExtras.TypeOf(it.Category) >= 0 || it.Category == "acid_lab" || it.Category == "bunker" || it.Category == "garment_factory" || it.Category == "nightclub" || it.Category == "hangar";
				if (bs != null && !courierBelow)
				{
					bool cok = LaptopExtras.CourierInfo(az.StateForMenu, bs, out long cpay, out _, out _, out _);
					if (cok || it.Category == "cargo_wh")
					{
						if (Ui.Button("biz.npcdel", rx + 22f, by, rw - 44f, 40f, cok ? "Доставить курьером  (+" + MoneyShort(cpay * (100 - NpcDelivery.FeePercent) / 100) + ")" : "Доставить курьером: нечего везти", BtnStyle.Primary, cok, 0.28f))
						{
							string err = LaptopExtras.DoCourier(az.StateForMenu, bs, az.SaveNow);
							GssiLog.Write("f3 biz: courier " + it.Category + " -> " + (err ?? "ok"));
							GssiLife.GssiNotify.Result(null, err, null);
						}
						by += 46f;
					}
				}

				PropertyDef pdef = bs != null ? PropertyRegistry.Find(it.Category) : null;
				if (pdef != null && pdef.Options.Length > 0 && !GssiLife.SimpleBiz.Is(it.Category))
				{
					Label("Улучшения", rx + 22f, by);
					by += 24f;
					for (int oi = 0; oi < pdef.Options.Length && oi < 8; oi++)
					{
						var opt = pdef.Options[oi];
						if (opt.Hidden || opt.Names.Length < 2) continue;
						int cur = pdef.Choice(bs, oi);
						int next = Math.Min(opt.Names.Length - 1, cur + 1);
						bool atMax = cur >= opt.Names.Length - 1;
						long diff = Math.Max(0L, (next < opt.Prices.Length ? opt.Prices[next] : 0) - (cur < opt.Prices.Length ? opt.Prices[cur] : 0));
						Gfx.TextMid(Gfx.Fit(opt.Label + ": " + (cur < opt.Names.Length ? opt.Names[cur] : "?"), rw - 220f, 0.28f), rx + 22f, by + 15f, 0.28f, Theme.Text);
						if (Ui.Button("biz.opt." + oi, rx + rw - 196f, by, 174f, 32f, atMax ? "максимум" : ("→ " + Gfx.Fit(opt.Names[next], 100f, 0.28f) + (diff > 0 ? " " + MoneyShort(diff) : "")), BtnStyle.Normal, !atMax && Ui.Time > bizOptAt, 0.28f))
						{
							bizOptAt = Ui.Time + 1f;
							if (!GssiLife.BusinessBank.Need(it.Category, diff)) Toast.Show("Бизнесы", "Нужно " + MoneyShort(diff), BizCol);
							else
							{
								if (diff > 0) { GssiLedger.Expense(it.Category, diff, "Улучшение: " + opt.Label); }
								int shift = oi * 4;
								bs.Decor = (bs.Decor & ~(15 << shift)) | ((next & 0xF) << shift);
								az.SaveNow();
								GssiLife.GssiLog.Write("upgrade " + it.Category + " " + opt.Label + " " + cur + "->" + next + " decor=" + bs.Decor + " now=" + pdef.Choice(bs, oi));
								Toast.Show("Бизнесы", opt.Label + ": " + opt.Names[next] + " (обновится, когда зайдёте внутрь)", BizCol);
							}
						}
						by += 36f;
					}
					by += 8f;
				}

				if (bs != null)
				{
					bool fok = LaptopExtras.FetchInfo(az.StateForMenu, bs, out string fx, out string flabel, out int fcost);
					if (fx != null)
					{
						if (Ui.Button("biz.fetch", rx + 22f, by, rw - 44f, 40f, "Отправить рабочих за грузом  ($" + fcost.ToString("N0") + ", водитель + охранник)", BtnStyle.Normal, fok, 0.28f))
						{

							string err = LaptopExtras.DoFetch(az.StateForMenu, bs, az.SaveNow);
							GssiLog.Write("f3 biz: fetch " + it.Category + " -> " + (err ?? "ok"));
							GssiLife.GssiNotify.Result(null, err, null);
						}
						by += 46f;
					}
				}

				if (bs != null && OwnerPicks.Mech(it.Category, "launder"))
				{
					var stw = az.StateForMenu;
					long dm = DirtyMoney.Balance(stw);
					string ws = DirtyMoney.Status(stw, it.Category);
					by += Math.Max(28f, Gfx.ParagraphMax("Грязные деньги: " + MoneyShort(dm) + (ws != null ? "  ·  " + ws : ""), rx + 22f, by, rw - 44f, 0.28f, dm > 0 ? new Col(242, 197, 17) : Theme.Muted, 3) + 6f);
					if (Ui.Button("biz.wash", rx + 22f, by, rw - 44f, 40f, "Отмыть до $250 000  (вернётся " + DirtyMoney.Rate(bs) + "%, 10 мин)", BtnStyle.Normal, dm > 0 && ws == null, 0.28f))
					{
						Toast.Show("Отмывание", DirtyMoney.StartWash(stw, bs), BizCol);
						az.SaveNow();
					}
					by += 46f;
				}
				if (bs == null && it.Category == GssiLife.SmokeStory.Category)
				{
					var sts = az.StateForMenu;
					long dms = DirtyMoney.Balance(sts);
					string wss = GssiLife.SmokeStory.Status(sts);
					Gfx.Paragraph("Доход, уровни и работники — в GSSI (у метки здания). Здесь: +35% к продаже травы МК и отмывание денег.", rx + 22f, by, rw - 44f, 0.28f, Theme.Muted);
					by += 48f;
					by += Math.Max(28f, Gfx.ParagraphMax("Грязные деньги: " + MoneyShort(dms) + (wss != null ? "  ·  " + wss : ""), rx + 22f, by, rw - 44f, 0.28f, dms > 0 ? new Col(242, 197, 17) : Theme.Muted, 3) + 6f);
					if (Ui.Button("biz.smokewash", rx + 22f, by, rw - 44f, 40f, "Отмыть до $250 000  (вернётся " + GssiLife.SmokeStory.Rate + "%, 10 мин)", BtnStyle.Normal, dms > 0 && wss == null, 0.28f))
					{
						Toast.Show("Отмывание", GssiLife.SmokeStory.StartWash(sts), BizCol);
						az.SaveNow();
					}
					by += 46f;
				}
				if (bs != null && GssiLife.StoryBiz.Is(it.Category))
				{
					for (int sk = 0; sk < 3; sk++)
					{
						int skk = sk;
						if (Ui.Button("biz.story" + sk, rx + 22f, by, rw - 44f, 38f, Gfx.Fit(GssiLife.StoryBiz.Label(bs, sk), rw - 64f, 0.28f), BtnStyle.Normal, GssiLife.StoryBiz.Level(bs, sk) < GssiLife.StoryBiz.MaxLevel && Ui.Time > bizOptAt, 0.28f))
						{
							bizOptAt = Ui.Time + 1f;
							string serr = GssiLife.StoryBiz.Upgrade(az.StateForMenu, bs, skk, null);
							Toast.Show("Бизнесы", serr ?? (GssiLife.StoryBiz.KindTitle(skk) + ": улучшено"), BizCol);
							az.SaveNow();
						}
						by += 44f;
					}
				}
				if (bs != null && SiteGuards.Supported(it.Category))
				{
					var stc = az.StateForMenu;

					if (Ui.Button("biz.siteguard", rx + 22f, by, rw - 44f, 40f, SiteGuards.Label(stc, bs), BtnStyle.Normal, bs.Owned, 0.28f))
					{ Toast.Show("Бизнесы", SiteGuards.Toggle(stc, bs, it.Name), BizCol); az.SaveNow(); }
					by += 46f;
				}
				if (bs != null && it.Category == "garment_factory")
				{
					var stg = az.StateForMenu;
					by += Math.Max(26f, Gfx.ParagraphMax("Ткань " + bs.Supplies + "/100 · одежда " + bs.Stock + "/100 партий · оптовик раз в 48 мин", rx + 22f, by, rw - 44f, 0.28f, Theme.Muted, 3) + 6f);
					float hwg = (rw - 52f) / 2f;
					if (Ui.Button("biz.fabric", rx + 22f, by, hwg, 38f, "Закупить ткань +40 ($6 000)", BtnStyle.Normal, bs.Supplies < 100, 0.28f))
					{ Toast.Show("Фабрика", GarmentExtras.BuyFabric(bs), BizCol); az.SaveNow(); }
					bool gc = LaptopExtras.CourierInfo(stg, bs, out long gpay, out _, out _, out _);
					if (Ui.Button("biz.npcdel", rx + 30f + hwg, by, hwg, 38f, "Курьером всю одежду (+" + MoneyShort(gpay * (100 - NpcDelivery.FeePercent) / 100) + ")", BtnStyle.Primary, gc, 0.28f))
					{ GssiLife.GssiNotify.Result(null, LaptopExtras.DoCourier(stg, bs, az.SaveNow), null); }
					by += 46f;
				}
				if (bs != null && it.Category == "carwash" && !GssiLife.SimpleBiz.Is(it.Category))
				{
					by += Math.Max(26f, Gfx.ParagraphMax("Моющие средства: " + bs.Supplies + "/100" + (bs.Supplies <= 0 ? "  — доход вдвое меньше!" : "") + "  ·  свои машины — мойка бесплатно (E на мойке)", rx + 22f, by, rw - 44f, 0.28f, bs.Supplies <= 0 ? Theme.Accent : Theme.Muted, 3) + 6f);
					if (Ui.Button("biz.cwsup", rx + 22f, by, rw - 44f, 38f, "Закупить моющие средства +50  ($5 000)", BtnStyle.Normal, bs.Supplies < 100, 0.28f))
					{ Toast.Show("Автомойка", CarwashExtras.BuySupplies(bs), BizCol); az.SaveNow(); }
					by += 46f;
				}
				if (bs != null && it.Category == "bail_office" && OwnerPicks.Mech("bail_office", "bounty"))
				{
					if (Ui.Button("biz.bounty", rx + 22f, by, rw - 44f, 40f, "Доска розыска: беглецы под залог", BtnStyle.Primary, true, 0.28f))
					{
						Close();
						BountyBoard.Open();
					}
					by += 46f;
				}
				if (bs != null && it.Category == "arcade" && OwnerPicks.Mech("arcade", "games"))
				{
					if (Ui.Button("biz.games", rx + 22f, by, rw - 44f, 40f, "Игровые автоматы: краш, выше/ниже, мины", BtnStyle.Primary, true, 0.28f))
					{
						Close();
						ArcadeGames.Open();
					}
					by += 46f;
				}
				if (bs != null && it.Category == "salvage_yard" && OwnerPicks.Mech("salvage_yard", "dismantle"))
				{
					var sty = az.StateForMenu;
					by += Math.Max(24f, Gfx.ParagraphMax("Заказы на разборку (×2): " + string.Join(", ", SalvageChop.ChopList(sty).Select(SalvageChop.Nice)), rx + 22f, by, rw - 44f, 0.28f, new Col(242, 197, 17), 3) + 6f);
					by += Math.Max(28f, Gfx.ParagraphMax("Пригоните любую машину на свалку — «E — сдать на разборку».", rx + 22f, by, rw - 44f, 0.28f, Theme.Muted, 3) + 6f);
				}
				if (bs != null && it.Category == "auto_shop")
				{
					var sts = az.StateForMenu;
					GTA.Ped mePed = GTA.Game.Player.Character;
					GTA.Vehicle myCar = mePed.IsInVehicle() ? mePed.CurrentVehicle : null;
					by += Math.Max(26f, Gfx.ParagraphMax("Склад запчастей: " + bs.Supplies + "/100" + (bs.Supplies >= 10 ? "  ·  клиентам +10%, обслуживание −50%" : ""), rx + 22f, by, rw - 44f, 0.28f, Theme.Muted, 3) + 6f);
					if (myCar != null && OwnerPicks.Mech("auto_shop", "wear"))
					{
						float[] w = VehicleWear.Km(sts, myCar);
						string wl = "Ваша машина: ";
						for (int i = 0; i < 4; i++) wl += VehicleWear.Parts[i] + " " + VehicleWear.Percent(w, i) + "%" + (i < 3 ? " · " : "");
						by += Math.Max(26f, Gfx.ParagraphMax(Gfx.Fit(wl, rw - 44f, 0.28f), rx + 22f, by, rw - 44f, 0.28f, Theme.Muted, 3) + 6f);
					}
					float hw3 = (rw - 52f) / 2f;
					bool near = myCar != null && mePed.Position.DistanceTo(it.Pos) < 80f;
					long sc = myCar != null ? VehicleWear.ServiceCost(sts, myCar, bs) : 0;
					if (Ui.Button("biz.service", rx + 22f, by, hw3, 38f, near ? ("Обслужить машину ($" + sc.ToString("N0") + ")") : "Обслужить: подъезжайте к мастерской", BtnStyle.Normal, near && sc > 0, 0.28f))
					{ Toast.Show("Автомастерская", VehicleWear.Service(sts, myCar, bs), BizCol); az.SaveNow(); }
					if (Ui.Button("biz.parts", rx + 30f + hw3, by, hw3, 38f, "Закупить запчасти +50 ($25 000)", BtnStyle.Normal, bs.Supplies < 100, 0.28f))
					{ Toast.Show("Автомастерская", VehicleWear.BuyParts(sts, bs), BizCol); az.SaveNow(); }
					by += 46f;
				}
				if (bs != null && it.Category == "nightclub")
				{
					var stn = az.StateForMenu;
					int[] goods = NightclubCore.Stock(stn, bs);
					long gross = NightclubCore.GoodsValue(goods, -1);
					long npay = gross - NightclubCore.TonyCut(gross);
					long nnet = npay * (100 - NpcDelivery.FeePercent) / 100;
					if (Ui.Button("biz.npcdel", rx + 22f, by, rw - 44f, 40f, "Доставить курьером товар склада  (+" + MoneyShort(nnet) + ")", BtnStyle.Primary, gross > 0 && !stn.Data.ContainsKey("club.mission"), 0.28f))
					{
						string err = NpcDelivery.Instance.Start(stn, "nightclub", "товар клуба (" + goods.Sum() + " ед.)", it.Pos, npay, "mule4");
						if (err == null) { NightclubCore.ClearGoods(stn, bs); az.SaveNow(); }
						GssiLife.GssiNotify.Result(null, err, null);
					}
					by += 46f;
				}
				if (bs != null && it.Category == "acid_lab")
				{
					var sta = az.StateForMenu;
					int heatA = WarehouseHeat.Heat(sta, "acid", it.Location);
					by += Math.Max(28f, Gfx.ParagraphMax(string.Format("Жара лаборатории: {0}/100{1}", heatA, heatA >= 60 ? " (опасно)" : ""), rx + 22f, by, rw - 44f, 0.28f, heatA >= 60 ? Theme.Accent : Theme.Muted, 3) + 6f);
					bool ga = WarehouseHeat.Guarded(sta, "acid", it.Location);
					if (WarehouseHeat.GuardsEnabled) {
					if (Ui.Button("biz.guard", rx + 22f, by, rw - 44f, 40f, ga ? "Охрана лаборатории: нанята (уволить)" : "Нанять охрану лаборатории  ($50 000 + $5 000 / 48 мин)", BtnStyle.Normal, true, 0.28f))
					{
						Toast.Show("Бизнесы", WarehouseHeat.ToggleGuard(sta, "acid", "acid_lab", it.Location, it.Name), BizCol);
						az.SaveNow();
					}
					by += 46f;
					}
				}
				if (bs != null && it.Category == "hangar")
				{
					var stt = az.StateForMenu;
					int heat = WarehouseHeat.Heat(stt, "hangar", it.Location);
					int mk = (int)Math.Round((WarehouseHeat.Market(stt, "hangar", "hangar") - 1f) * 100f);
					by += Math.Max(28f, Gfx.ParagraphMax(string.Format("Жара: {0}/100{1}   ·   Покупатели: {2}{3}%", heat, heat >= 60 ? " (опасно)" : "", mk >= 0 ? "+" : "", mk), rx + 22f, by, rw - 44f, 0.28f, heat >= 60 ? Theme.Accent : Theme.Muted, 3) + 6f);
					int[] hc = HangarCore.Cargo(stt, bs);
					long hpay = (long)(HangarCore.SaleValue(hc, -1) * WarehouseHeat.Market(stt, "hangar", "hangar"));
					long hnet = hpay * (100 - NpcDelivery.FeePercent) / 100;
					if (Ui.Button("biz.npcdel", rx + 22f, by, rw - 44f, 40f, "Доставить курьером весь груз  (+" + MoneyShort(hnet) + ")", BtnStyle.Primary, HangarCore.Total(hc) > 0, 0.28f))
					{
						string err = NpcDelivery.Instance.Start(stt, "hangar", "груз ангара (" + HangarCore.Total(hc) + " ящ.)", HangarCatalog.Sites[it.Location].Entrance, hpay, "pounder");
						if (err == null) { HangarCore.RemoveShare(stt, bs, 1f); az.SaveNow(); }
						GssiLife.GssiNotify.Result(null, err, null);
					}
					by += 46f;
					bool g = WarehouseHeat.Guarded(stt, "hangar", it.Location);
					if (WarehouseHeat.GuardsEnabled) {
					if (Ui.Button("biz.guard", rx + 22f, by, rw - 44f, 40f, g ? "Охрана ангара: нанята (уволить)" : "Нанять охрану ангара  ($50 000 + $5 000 / 48 мин)", BtnStyle.Normal, true, 0.28f))
					{
						Toast.Show("Бизнесы", WarehouseHeat.ToggleGuard(stt, "hangar", "hangar", it.Location, it.Name), BizCol);
						az.SaveNow();
					}
					by += 46f;
					}
				}
				if (Ui.Button("biz.route", rx + 22f, by, rw - 44f, 40f, "Поставить метку", BtnStyle.Normal, true, 0.28f))
				{
					GTA.World.WaypointPosition = bizHasPos[bizSel] ? it.Pos : LaptopExtras.PosOf(bs);
					Toast.Show("Бизнесы", "Метка поставлена: " + it.Name, BizCol);
				}
				by += 56f;
			}
		}
		else
		{

			if (az.StateForMenu != null)
			{
				Label("Название организации", rx + 22f, by);
				by += 26f;
				string cur = az.StateForMenu.Data.TryGetValue("office.orgname", out string on) ? on : "";
				string edit = cur;
				if (Ui.TextField("biz.orgname", rx + 22f, by, rw - 44f, 40f, ref edit, "Нажмите и впишите название"))
				{
					edit = (edit ?? "").Trim();
					if (edit.Length > 15) edit = edit.Substring(0, 15);
					if (edit.Length > 0)
					{
						az.StateForMenu.Data["office.orgname"] = edit;
						az.SaveNow();
						Toast.Show("Организация", "Теперь называется: " + edit, BizCol);
					}
				}
				by += 54f;
			}
			Label("Ваша империя", rx + 22f, by);
			by += 30f;
			Gfx.Text(bizItems.Count + " предпр.", rx + 22f, by, 0.6f, BizCol, Align.Left, 4);
			by += 50f;
			Gfx.Paragraph("Выберите бизнес в списке слева или значок на карте. Купить новые — F3 → «Интернет».", rx + 22f, by, rw - 44f, 0.28f, Theme.Muted);
			by += 70f;
		}

		long debt = az.StateForMenu != null ? GssiEconomy.Debt(az.StateForMenu) : 0;
		float blockH = 46f + 62f + (debt > 0 ? 44f : 0f);
		float blockY = top + h - blockH - 10f;
		float upperEnd = by;
		Gfx.Rect(rx, blockY - 6f, rw, blockH + 16f, Theme.Surface);
		Gfx.Rect(rx + 22f, blockY - 6f, rw - 44f, 1f, Theme.Border);
		float bw = (rw - 44f - 16f) / 3f;
		float by2 = blockY;
		if (Ui.Button("biz.manager", rx + 22f, by2, bw, 38f, "Предприятия", BtnStyle.Ghost, true, 0.28f)) { OpenAfterClose("manager", az.OpenManagerMenu); }
		if (Ui.Button("biz.mct", rx + 30f + bw, by2, bw, 38f, "Терминал", BtnStyle.Ghost, true, 0.28f)) { OpenAfterClose("terminal", az.OpenTerminal); }

		if (Ui.Button("biz.ceo", rx + 38f + bw * 2f, by2, bw, 38f, "Помощник CEO", BtnStyle.Ghost, true, 0.28f)) { OpenAfterClose("ceo", az.OpenCeoServices); }
		by2 += 46f;
		long day = GssiLedger.Since(TimeSpan.FromHours(24), true);
		long dayOut = GssiLedger.Since(TimeSpan.FromHours(24), false);
		Label("Счёт империи — за сутки", rx + 22f, by2);
		Gfx.Text("+" + MoneyShort(day), rx + 22f, by2 + 24f, 0.44f, new Col(63, 209, 122), Align.Left, 4);
		Gfx.Text(dayOut > 0 ? "−" + MoneyShort(dayOut) : "без расходов", rx + rw - 22f, by2 + 32f, 0.28f, Theme.Muted, Align.Right);
		by2 += 62f;
		if (debt > 0)
		{
			if (Ui.Button("biz.debt", rx + 22f, by2, rw - 44f, 34f, "Долг " + MoneyShort(debt) + " — погасить", BtnStyle.Danger, true, 0.28f)) { Toast.Show("Бизнесы", GssiEconomy.PayDebt(az.StateForMenu), BizCol); az.SaveNow(); }
		}
		var ops = GssiLedger.Recent(Math.Max(0, (int)((blockY - 12f - upperEnd) / 28f)));
		by = upperEnd;
		foreach (var e in ops)
		{
			Gfx.TextFit(Gfx.Fit(BizName(e.Category) + " · " + e.Text, rw - 170f, 0.28f), rx + 22f, by, rw - 44f, 0.28f, Theme.Text);
			Gfx.Text((e.Amount >= 0 ? "+" : "−") + MoneyShort(Math.Abs(e.Amount)), rx + rw - 22f, by, 0.28f, e.Amount >= 0 ? new Col(63, 209, 122) : Theme.Accent, Align.Right);
			by += 28f;
		}
	}

}
