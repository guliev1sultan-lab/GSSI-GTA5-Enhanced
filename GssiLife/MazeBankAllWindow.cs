using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Property;
using GSSI.Ui;

namespace GssiLife;

internal static class MazeBankAllWindow
{
	internal const int GroupOnline = 0, GroupStory = 1, GroupEstate = 2;

	private sealed class Cat
	{
		internal string Key, Title, Glyph;
		internal Col Color;
	}

	private sealed class It
	{
		internal string Id, Name, District, Cat, Via;
		internal long Price;
		internal long Daily;
		internal Vector3 Pos;
		internal bool HasPos;
		internal Func<bool> Owned;
		internal Func<bool> StoryOwn;
		internal Func<string> Buy;
		internal string Pic;
		internal List<(string, string)> Pics;
	}

	private static readonly Cat[] StoryCats =
	{
		new Cat { Key = "shops", Title = "МАГАЗИНЫ", Glyph = "24", Color = new Col(70, 170, 90) },
		new Cat { Key = "salons", Title = "САЛОНЫ", Glyph = "SL", Color = new Col(200, 110, 170) },
		new Cat { Key = "lsc", Title = "LS CUSTOMS", Glyph = "LSC", Color = new Col(240, 140, 40) },
		new Cat { Key = "cinema", Title = "КИНОТЕАТРЫ", Glyph = "KN", Color = new Col(120, 130, 230) },
		new Cat { Key = "bars", Title = "БАРЫ И КЛУБЫ", Glyph = "BR", Color = new Col(190, 90, 220) },
		new Cat { Key = "taxi", Title = "ТАКСИ", Glyph = "TX", Color = new Col(240, 200, 40) },
		new Cat { Key = "other", Title = "ПРОЧЕЕ", Glyph = "...", Color = new Col(150, 160, 170) },
	};

	private static readonly Cat[] EstateCats =
	{
		new Cat { Key = "apt", Title = "КВАРТИРЫ", Glyph = "KV", Color = new Col(90, 160, 230) },
		new Cat { Key = "garage", Title = "ГАРАЖИ", Glyph = "GR", Color = new Col(180, 140, 90) },
		new Cat { Key = "homes", Title = "ДОМА ГЕРОЕВ", Glyph = "DG", Color = new Col(210, 120, 90) },
	};

	private static readonly string[] GroupTitles = { "Онлайн-бизнесы", "Сюжетные бизнесы", "Недвижимость (сюжет)" };
	private static readonly string[] SortTitles = { "По названию", "Цена: сначала дешёвые", "Цена: сначала дорогие" };

	private static readonly Col Dark = new Col(12, 12, 14);
	private static readonly Col Bg = new Col(20, 20, 24, 252);
	private static readonly Col HeadBg = new Col(214, 40, 48);
	private static readonly Col HeadDark = new Col(150, 24, 32);
	private static readonly Col Card = new Col(32, 32, 38);
	private static readonly Col CardHi = new Col(46, 46, 54);
	private static readonly Col Line = new Col(70, 70, 80);
	private static readonly Col Txt = new Col(238, 236, 230);
	private static readonly Col Mut = new Col(165, 165, 172);
	private static readonly Col Red = new Col(222, 66, 52);
	private static readonly Col Green = new Col(112, 192, 92);
	private static readonly Col RedBtn = new Col(196, 34, 44);
	private static readonly Col RedBtnHi = new Col(232, 70, 78);

	private static bool open;
	private static int group = GroupStory;
	private static string catKey;
	private static int sort;
	private static PlayerState state;
	private static int openedAt;
	private static int pauseBlockUntil;
	private static bool errorLogged;
	private static readonly List<It> all = new List<It>();
	private static readonly List<It> shown = new List<It>();
	private static bool dirty;
	private static float scroll;
	private static string confirmId;
	private static int confirmUntil;
	private static string msg;
	private static Col msgCol;
	private static int msgUntil;
	private static float mx, my;
	private static bool click, rmb;
	private static int wheel, arrow;
	private static bool arrowHeld;
	private static int arrowNext;
	private static float contentH, viewTop = 190f, viewBottom = 1030f;

	internal static bool Visible => open;

	internal static int Requested;

	internal static void Open(int grp, PlayerState s)
	{
		if (s == null) { GssiLog.Write("mazebank all: no state"); return; }
		if (grp == GroupOnline) { OpenOnline(); return; }
		state = s;
		group = grp;
		catKey = null;
		sort = 0;
		scroll = 0f;
		confirmId = null;
		msg = null;
		errorLogged = false;
		open = true;
		openedAt = Game.GameTime;
		Build();
		Gfx.Sound("SELECT");
	}

	private static void OpenOnline()
	{
		Close();
		try { GssiLifeScript.Instance?.OpenMazeBankSite(); }
		catch (Exception ex) { GssiLog.Write("mazebank all: open online failed " + ex.Message); }
	}

	private static void Close()
	{
		if (open) GssiLog.Write("mazebank all: close");
		open = false;
		pauseBlockUntil = Game.GameTime + 600;
	}

	private static string StoryCatOf(string id, string bvCategory)
	{
		if (id.StartsWith("story_"))
		{
			switch (id)
			{
				case "story_pitchers": return "bars";
				default: return "other";
			}
		}
		if (id.Contains("lsc") || id == "paleto_beekers" || bvCategory == "Automotive") return "lsc";
		if (id.Contains("doppler") || id.Contains("ten_cent") || id.Contains("tivoli")) return "cinema";
		if (id.Contains("tequila") || id.Contains("hen_house") || id.Contains("hookies") || id.Contains("unicorn")) return "bars";
		if (id.Contains("cab") && !id.Contains("scab") || id.Contains("taxi")) return "taxi";
		if (id.Contains("barber") || id.Contains("beachcombover") || id.Contains("herr_kutz") || id.Contains("tattoo") || id.Contains("bob_mullet")) return "salons";
		if (bvCategory == "Retail") return "shops";
		return "other";
	}

	private static string ZoneOf(Vector3 p)
	{
		try
		{
			string z = World.GetZoneLocalizedName(p);
			return string.IsNullOrEmpty(z) || z == "NULL" ? "" : z;
		}
		catch { return ""; }
	}

	private static void Build()
	{
		all.Clear();
		if (group == GroupStory) BuildStory();
		else if (group == GroupEstate) BuildEstate();
		dirty = true;
		GssiLog.Write("mazebank all: tab " + GroupTitles[group] + " items " + all.Count);
	}

	private static void BuildStory()
	{

		try
		{
			foreach (GssiBiz.Core.GssiBizShop.Info b in GssiBiz.Core.GssiBizShop.List())
			{
				string id = b.Id;
				var pos = new Vector3(b.X, b.Y, b.Z);
				all.Add(new It
				{
					Id = id, Name = b.Name, Cat = StoryCatOf(id, b.Category), Price = b.Price, Daily = b.Daily, Pos = pos, HasPos = true,
					District = ZoneOf(pos), Via = "GssiBiz",
					Owned = () => GssiBiz.Core.GssiBizShop.IsOwned(id),
					Buy = () => { return GssiBiz.Core.GssiBizShop.Buy(id, out string err) ? null : (err ?? "не удалось"); }
				});
			}
		}
		catch (Exception ex) { GssiLog.Write("mazebank all: story list failed " + ex.Message); }

		foreach (StoryBiz.Item si in StoryBiz.Items)
		{
			if (!StoryBiz.Is(si.Cat) || si.House) continue;
			AddStoryItem(si, StoryCatOf(si.Cat, ""));
		}
	}

	private static void AddStoryItem(StoryBiz.Item si, string catKey)
	{
		StoryBiz.Item cur = si;
		PropertyOffer o = null;
		try { o = MapMarket.Offer(cur.Cat, 0); } catch { }
		if (o == null) return;
		long price = cur.Price;
		try
		{
			var opts = new PurchaseOptions();
			OwnerPicks.ApplyTo(cur.Cat, opts);
			price = Market.Quote(state, o, opts, null).Total;
		}
		catch { }
		string offerId = o.Id;
		all.Add(new It
		{
			Id = cur.Cat, Name = cur.Name, Cat = catKey, Price = price, Daily = cur.House ? -1 : cur.Weekly / 7, Pos = cur.Pos, HasPos = true,
			District = cur.District, Via = "MapMarket.Buy",
			Owned = () => state != null && state.Businesses.TryGetValue(offerId, out BusinessState bs) && bs.Owned,
			StoryOwn = () => StoryBiz.StoryOwned(cur.Cat),
			Buy = () =>
			{
				var item = new MapMarket.Item { Category = cur.Cat, Location = 0, Name = cur.Name, Price = price, Owned = false, Pos = cur.Pos };
				string m = MapMarket.Buy(item);
				if (m != null) return m;
				bool ok = state != null && state.Businesses.TryGetValue(offerId, out BusinessState bs2) && bs2.Owned;
				return ok ? null : "Не куплено (деньги или условия) — см. сообщение игры";
			}
		});
	}

	private static void BuildEstate()
	{

		foreach (StoryBiz.Item si in StoryBiz.Items)
		{
			if (StoryBiz.Is(si.Cat) && si.House) AddStoryItem(si, "homes");
		}
		RealEstate re = RealEstate.Current;
		if (re == null) return;
		foreach (GSSI.Property.PropertyDef p in GSSI.Property.Catalog.All)
		{
			GSSI.Property.PropertyDef cur = p;
			string name;
			try { name = cur.Name; } catch { name = cur.Label; }
			all.Add(new It
			{
				Pic = cur.Picture, Id = "d8_" + cur.Id, Name = name, Cat = cur.GarageOnly ? "garage" : "apt", Price = re.PriceOf(cur), Daily = -1, Pos = cur.Door, HasPos = true,
				District = ZoneOf(cur.Door), Via = "RealEstate.Buy",
				Owned = () => RealEstate.Current != null && RealEstate.Current.Owns(cur.Id),
				Buy = () =>
				{
					RealEstate r = RealEstate.Current;
					if (r == null) return "Недвижимость ещё загружается";
					if (!r.Enabled) return "Включите «Недвижимость» в F3 → «Дополнительно»";
					return r.Buy(cur, out string reason) ? null : (reason ?? "не удалось");
				}
			});
		}
	}

	private static Cat[] CurCats() => group == GroupEstate ? EstateCats : StoryCats;

	private static Cat CatOf(string key)
	{
		foreach (Cat c in CurCats()) if (c.Key == key) return c;
		return CurCats()[0];
	}

	private static int CountIn(string key)
	{
		int n = 0;
		foreach (It i in all) if (key == null || i.Cat == key) n++;
		return n;
	}

	private static void Refilter()
	{
		shown.Clear();
		foreach (It i in all) if (catKey == null || i.Cat == catKey) shown.Add(i);
		if (sort == 0) shown.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
		else if (sort == 1) shown.Sort((a, b) => a.Price.CompareTo(b.Price));
		else shown.Sort((a, b) => b.Price.CompareTo(a.Price));
		dirty = false;
		scroll = 0f;
		GssiLog.Write("mazebank all: tab " + GroupTitles[group] + (catKey != null ? "/" + catKey : "") + " items " + shown.Count);
	}

	internal static void Tick()
	{
		if (!open)
		{
			if (Game.GameTime < pauseBlockUntil) BlockPause();
			return;
		}
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists() || me.IsDead) { Close(); return; }
		float opacity = Gfx.Opacity;
		try { Frame(); }
		catch (Exception ex)
		{
			if (!errorLogged) { errorLogged = true; GssiLog.Write("mazebank all: error " + ex); }
			Close();
		}
		finally { Gfx.Opacity = opacity; }
	}

	private static void BlockPause()
	{
		Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 199, true);
		Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 200, true);
		Function.Call(Hash.DISABLE_CONTROL_ACTION, 2, 199, true);
		Function.Call(Hash.DISABLE_CONTROL_ACTION, 2, 200, true);
		Function.Call((Hash)0x6D3465A73092F0E6UL);
	}

	private static void ReadInput()
	{
		mx = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 239) * Gfx.VW;
		my = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 240) * 1080f;
		bool live = Game.GameTime - openedAt > 250;
		click = live && Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 237);
		rmb = live && (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 25) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 238));
		wheel = 0;
		if (live && Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 241)) wheel++;
		if (live && Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 242)) wheel--;
		arrow = 0;
		bool up = live && (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, 172) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, 188));
		bool down = live && (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, 173) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, 187));
		if (up != down)
		{
			int now = Game.GameTime;
			if (!arrowHeld || now >= arrowNext)
			{
				arrow = down ? 1 : -1;
				arrowNext = now + (arrowHeld ? 70 : 320);
			}
			arrowHeld = true;
		}
		else arrowHeld = false;
	}

	private static bool Hover(float x, float y, float w, float h) => mx >= x && mx <= x + w && my >= y && my <= y + h;

	private static bool Clicked(float x, float y, float w, float h)
	{
		if (!click || !Hover(x, y, w, h)) return false;
		click = false;
		return true;
	}

	private static void Say(string text, Col c)
	{
		msg = text;
		msgCol = c;
		msgUntil = Game.GameTime + 6000;
	}

	private static string Money(long v) => "$" + v.ToString("N0");
	private static float sy;
	private static float sx;

	private static List<(string, string)> PicsFor(It it)
	{
		var l = new List<(string, string)>();
		string id = it.Id;
		int h = 0;
		foreach (char ch in id) h = h * 31 + ch;
		h = Math.Abs(h);
		void Add(params string[] names) { foreach (string n in names) l.Add((n, n)); }
		switch (it.Cat)
		{
			case "shops":
				if (id.Contains("liquor")) Add(new[] { "shopui_title_liqourstore", "shopui_title_liqourstore2", "shopui_title_liqourstore3" }[h % 3], "shopui_title_liqourstore");
				else if (id.Contains("ltd")) Add("shopui_title_gasstation", "shopui_title_conveniencestore");
				else Add("shopui_title_conveniencestore");
				break;
			case "salons":
				if (id.Contains("tattoo")) Add(new[] { "shopui_title_tattoos", "shopui_title_tattoos2", "shopui_title_tattoos3", "shopui_title_tattoos4", "shopui_title_tattoos5" }[h % 5], "shopui_title_tattoos");
				else Add(new[] { "shopui_title_barber", "shopui_title_barber2", "shopui_title_barber3", "shopui_title_barber4" }[h % 4], "shopui_title_barber");
				break;
			case "lsc":
				Add("shopui_title_carmod", "shopui_title_ie_modgarage");
				break;
			case "cinema": Add("shopui_title_movie", "shopui_title_cinema"); break;
			case "bars": Add("shopui_title_nightclub", "shopui_title_stripclub", "shopui_title_bar"); break;
			case "taxi": Add("shopui_title_taxi", "shopui_title_cab"); break;
			case "other":
				if (id.Contains("golf")) Add("shopui_title_golf", "shopui_title_golfshop");
				else if (id.Contains("scrap")) Add("shopui_title_ie_modgarage");
				break;
			case "apt":
			case "garage":
				if (it.Pic != null) { l.Add((it.Pic, it.Pic)); l.Add((it.Pic, it.Pic + "_EXT")); }
				break;
		}
		return l;
	}

	private static void Layout(float W)
	{
		float safe = 1f;
		try { safe = Function.Call<float>(Hash.GET_SAFE_ZONE_SIZE); } catch { }
		if (safe < 0.8f || safe > 1f) safe = 1f;
		sx = W * (1f - safe) / 2f;
		sy = 1080f * (1f - safe) / 2f;
		viewTop = 196f + sy;
		viewBottom = 1030f - sy;
	}

	private static float Margin(float W) => Math.Max(Math.Max(40f, (W - 1700f) / 2f), sx + 24f);

	private static void Frame()
	{
		BlockPause();
		Game.DisableAllControlsThisFrame();
		Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
		Function.Call(Hash.SET_MOUSE_CURSOR_THIS_FRAME);
		Function.Call(Hash.SET_MOUSE_CURSOR_STYLE, 1);
		Gfx.BeginFrame();
		Gfx.Opacity = 1f;
		Gfx.ClearMask();
		ReadInput();
		if (dirty) Refilter();
		float W = Gfx.VW;
		Layout(W);
		float m = Margin(W);
		Gfx.Rect(0f, 0f, W, 1080f, Bg);

		DrawHeader(W, m);
		DrawSwitcher(W, m);
		if (!open) return;
		DrawCats(W, m);
		DrawCards(W, m);
		DrawFooter(W, m);
		if (open && rmb)
		{
			Gfx.Sound("BACK");
			Close();
		}
	}

	private static void DrawHeader(float W, float m)
	{
		Gfx.Rect(0f, 0f, W, 110f + sy, HeadBg);
		Gfx.Rect(0f, 106f + sy, W, 4f, HeadDark);
		Gfx.Text("MAZE BANK FORECLOSURES", m, 14f + sy, 0.8f, Txt, Align.Left, Gfx.FontTitle);
		Gfx.Text(GroupTitles[group] + " — покупка прямо с сайта", m + 4f, 70f + sy, 0.36f, new Col(255, 220, 220));
		Gfx.Text("Ваш счёт: " + Money(GssiEconomy.Money), W - m, 36f + sy, 0.5f, Txt, Align.Right, Gfx.FontTitle);
	}

	private static void DrawSwitcher(float W, float m)
	{
		float sw = 280f;
		float w = Math.Min(330f, (W - 2f * m - sw - 36f) / 3f);
		float x = m, y = 126f + sy, h = 52f;
		for (int g = 0; g < 3; g++)
		{
			bool act = g == group;
			bool hov = Hover(x, y, w, h);
			Gfx.Rect(x, y, w, h, act ? RedBtn : hov ? CardHi : Card);
			if (act) Gfx.Rect(x, y + h - 4f, w, 4f, Txt);
			Gfx.Text(Gfx.Fit(GroupTitles[g], w - 12f, 0.36f, Gfx.FontTitle), x + w / 2f, y + 10f, 0.36f, Txt, Align.Center, Gfx.FontTitle);
			if (!act && Clicked(x, y, w, h))
			{
				Gfx.Sound("SELECT");
				if (g == GroupOnline) { OpenOnline(); return; }
				group = g;
				catKey = null;
				confirmId = null;
				Build();
				return;
			}
			x += w + 12f;
		}
		float sx2 = W - m - sw;
		bool sh = Hover(sx2, y, sw, h);
		Gfx.Rect(sx2, y, sw, h, sh ? CardHi : Card);
		Gfx.Text(Gfx.Fit(SortTitles[sort], sw - 12f, 0.32f), sx2 + sw / 2f, y + 12f, 0.32f, Txt, Align.Center);
		if (Clicked(sx2, y, sw, h))
		{
			Gfx.Sound("SELECT");
			sort = (sort + 1) % 3;
			dirty = true;
		}
	}

	private static void DrawCats(float W, float m)
	{
		float w = 280f, x = W - m - w, y = viewTop + 10f;
		float h = Math.Min(56f, (viewBottom - y - 8f * 8f) / 9f);
		CatBtn(x, ref y, w, h, null, "ВСЕ", CountIn(null));
		foreach (Cat c in CurCats()) CatBtn(x, ref y, w, h, c.Key, c.Title, CountIn(c.Key));
	}

	private static void CatBtn(float x, ref float y, float w, float h, string key, string title, int count)
	{
		bool act = catKey == key;
		bool hov = Hover(x, y, w, h);
		Gfx.Rect(x, y, w, h, act || hov ? RedBtnHi : RedBtn);
		if (act) Gfx.Rect(x, y, 8f, h, Txt);
		Gfx.Text(Gfx.Fit(title, w - 90f, 0.36f, Gfx.FontTitle), x + 22f, y + h / 2f - 14f, 0.36f, Txt, Align.Left, Gfx.FontTitle);
		Gfx.Text(count.ToString(), x + w - 18f, y + h / 2f - 14f, 0.36f, Txt, Align.Right);
		if (Clicked(x, y, w, h))
		{
			Gfx.Sound("SELECT");
			catKey = key;
			dirty = true;
		}
		y += h + 8f;
	}

	private static void DrawFooter(float W, float m)
	{
		float fy = 1036f - sy;
		Gfx.Rect(0f, fy, W, 1080f - fy, HeadBg);
		Gfx.Text("Мышь — выбор · колесо и стрелки — прокрутка · «Купить» нажать два раза · ПКМ — закрыть", m, fy + 10f, 0.3f, Txt);
		if (shown.Count > 0) Gfx.Text(shownInfo, W - m, fy + 10f, 0.3f, Txt, Align.Right);
		if (msg != null && Game.GameTime < msgUntil)
		{
			Gfx.Rect(0f, fy, W, 1080f - fy, Dark);
			Gfx.Rect(0f, fy, 8f, 1080f - fy, msgCol);
			Gfx.Text(Gfx.Fit(msg, W - 2f * m, 0.34f), m, fy + 8f, 0.34f, Txt);
		}
	}

	private static string shownInfo = "";

	private static void DrawCards(float W, float m)
	{
		float areaX = m, areaW = W - 2f * m - 300f;
		float gap = 20f;
		int cols = (areaW - gap * 2f) / 3f >= 330f ? 3 : 2;
		float cw = (areaW - gap * (cols - 1)) / cols, ch = 270f;
		float rowH = ch + gap;
		int rows = (shown.Count + cols - 1) / cols;
		int vis = Math.Max(1, (int)Math.Floor((viewBottom - viewTop - 10f + gap) / rowH));
		int maxRow = Math.Max(0, rows - vis);
		if (wheel != 0) scroll -= wheel;
		if (arrow != 0) scroll += arrow;
		if (scroll > maxRow) scroll = maxRow;
		if (scroll < 0f) scroll = 0f;
		int first = (int)scroll;
		if (shown.Count == 0)
		{
			shownInfo = "";
			Gfx.Text(group == GroupEstate && RealEstate.Current == null ? "Недвижимость ещё загружается" : "В этой категории пока ничего нет", areaX + areaW / 2f, 400f, 0.5f, Mut, Align.Center);
			return;
		}
		int from = first * cols + 1, to = Math.Min(shown.Count, (first + vis) * cols);
		shownInfo = "Показано " + from + "–" + to + " из " + shown.Count;
		for (int r = first; r < first + vis && r < rows; r++)
		{
			float y = viewTop + 10f + (r - first) * rowH;
			for (int c = 0; c < cols; c++)
			{
				int i = r * cols + c;
				if (i >= shown.Count) break;
				DrawCard(shown[i], areaX + c * (cw + gap), y, cw, ch);
			}
		}
	}

	private static void DrawCard(It it, float x, float y, float w, float h)
	{
		bool owned = false;
		try { owned = it.Owned(); } catch { }
		bool storyOwn = false;
		if (!owned && it.StoryOwn != null) { try { storyOwn = it.StoryOwn(); } catch { } }
		owned |= storyOwn;
		string ownTxt = storyOwn ? "Ваш (сюжет)" : "Ваш";
		Gfx.Rect(x, y, w, h, Hover(x, y, w, h) ? CardHi : Card);
		Cat cat = CatOf(it.Cat);

		float px = x + 14f, py = y + 12f, pw = w - 28f, ph = 96f;
		Gfx.Rect(px, py, pw, ph, Dark);
		if (it.Pics == null) it.Pics = PicsFor(it);
		bool drawn = it.Pics.Count > 0 && SitePictures.Draw(it.Pics, px / Gfx.VW, py / 1080f, pw / Gfx.VW, ph / 1080f);
		if (!drawn)
		{
			Gfx.Rect(px, py, pw, ph, cat.Color);
			Gfx.Text(cat.Glyph, px + pw / 2f, py + 22f, 0.9f, Dark, Align.Center, Gfx.FontTitle);
		}
		Gfx.Text(Gfx.Fit(it.Name, w - 28f, 0.34f, Gfx.FontTitle), x + 14f, y + 114f, 0.34f, Txt, Align.Left, Gfx.FontTitle);
		Gfx.Text(Gfx.Fit(string.IsNullOrEmpty(it.District) ? cat.Title : it.District, w - 28f, 0.28f), x + 14f, y + 146f, 0.28f, Mut);
		Gfx.Text(owned ? ownTxt : Money(it.Price), x + 14f, y + 168f, 0.44f, owned ? Green : Txt, Align.Left, Gfx.FontTitle);
		if (it.Daily >= 0) Gfx.Text("в сутки " + Money(it.Daily), x + w - 14f, y + 176f, 0.28f, Green, Align.Right);
		float by = y + h - 56f, bh = 44f;
		float bw1 = (w - 40f) * 0.55f, bw2 = (w - 40f) - bw1;
		float bx1 = x + 14f, bx2 = x + 26f + bw1;
		if (owned)
		{
			Gfx.Rect(bx1, by, bw1, bh, new Col(40, 70, 40));
			Gfx.Text(ownTxt, bx1 + bw1 / 2f, by + 9f, 0.36f, Green, Align.Center, Gfx.FontTitle);
		}
		else
		{
			bool conf = confirmId == it.Id && Game.GameTime < confirmUntil;
			bool hov = Hover(bx1, by, bw1, bh);
			Gfx.Rect(bx1, by, bw1, bh, conf ? Red : hov ? RedBtnHi : RedBtn);
			Gfx.Text(conf ? "Точно купить?" : "Купить", bx1 + bw1 / 2f, by + 9f, 0.36f, Txt, Align.Center, Gfx.FontTitle);
			if (Clicked(bx1, by, bw1, bh)) { TryBuy(it, conf); return; }
		}
		bool hm = Hover(bx2, by, bw2, bh);
		Gfx.Rect(bx2, by, bw2, bh, hm ? CardHi : new Col(52, 52, 60));
		Gfx.Text("На карте", bx2 + bw2 / 2f, by + 10f, 0.32f, Txt, Align.Center);
		if (it.HasPos && Clicked(bx2, by, bw2, bh))
		{
			ShowOnMap(it);
		}
	}

	private static void ShowOnMap(It it)
	{
		Function.Call(Hash.SET_NEW_WAYPOINT, it.Pos.X, it.Pos.Y);
		GTA.UI.Notification.PostTicker("Точка поставлена: " + it.Name, isImportant: false);
		GssiLog.Write("mazebank all: waypoint " + it.Id + " " + it.Pos.X.ToString("F0") + "," + it.Pos.Y.ToString("F0"));
		open = false;
		pauseBlockUntil = 0;
		try { Function.Call(Hash.ACTIVATE_FRONTEND_MENU, (int)StringHash.AtStringHash("FE_MENU_VERSION_SP_PAUSE"), false, -1); }
		catch (Exception ex) { GssiLog.Write("mazebank all: map open failed " + ex.Message); }
	}

	private static void TryBuy(It it, bool confirmed)
	{
		if (!confirmed)
		{
			confirmId = it.Id;
			confirmUntil = Game.GameTime + 3000;
			Gfx.Sound("SELECT");
			return;
		}
		confirmId = null;
		if (!ClickGuard.Allow("mazebank_all:" + it.Id, 1500)) return;
		string err;
		try { err = it.Buy(); }
		catch (Exception ex) { err = "ошибка: " + ex.Message; }
		if (err == null)
		{
			GssiLog.Write("mazebank all: buy " + it.Id + " via " + it.Via + " ok");
			Say("Куплено: " + it.Name, Green);
			Gfx.Sound("PURCHASE", "HUD_LIQUOR_STORE_SOUNDSET");
		}
		else
		{
			GssiLog.Write("mazebank all: buy " + it.Id + " via " + it.Via + " fail: " + err);
			Say(err, Red);
			Gfx.Sound("ERROR");
		}
	}

	internal static int SiteBar()
	{
		Gfx.BeginFrame();
		float W = Gfx.VW;
		float h = 40f, bw = 250f, gap = 6f;
		float total = bw * 3 + gap * 2;
		float x0 = (W - total) / 2f, y = 8f;
		float smx = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 2, 239) * W;
		float smy = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 2, 240) * 1080f;
		bool clickNow = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, 237);
		int result = -1;
		Gfx.Rect(x0 - 8f, y - 6f, total + 16f, h + 12f, new Col(12, 12, 14, 215));
		for (int g = 0; g < 3; g++)
		{
			float x = x0 + g * (bw + gap);
			bool act = g == 0;
			bool hov = smx >= x && smx <= x + bw && smy >= y && smy <= y + h;
			Gfx.Rect(x, y, bw, h, act ? RedBtn : hov ? RedBtnHi : new Col(52, 52, 60));
			Gfx.Text(GroupTitles[g], x + bw / 2f, y + 8f, 0.32f, Txt, Align.Center, Gfx.FontTitle);
			if (hov)
			{
				result = 0;
				if (clickNow && g > 0) { Requested = g; result = g; }
			}
		}
		return result;
	}

	internal static void OpenFromEstatePage(int grp, PlayerState s) => Open(grp, s);
}

public sealed class MazeBankAllScript : Script
{
	public MazeBankAllScript()
	{
		Interval = 0;
		Tick += (o, e) =>
		{
			try { MazeBankAllWindow.Tick(); }
			catch (Exception ex) { GssiLog.Write("mazebank all: tick " + ex.Message); }
		};
	}
}
