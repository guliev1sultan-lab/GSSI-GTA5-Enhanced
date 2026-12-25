using System;
using System.Collections.Generic;
using System.Reflection;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GSSI.Ui;

namespace GssiLife;

internal static class WarstockWindow
{
	internal enum Page
	{
		Home = -1,
		Kosatka = 0,
		Terrorbyte = 1,
		Moc = 2,
		Avenger = 3
	}

	private static readonly string[] Names = { "Kosatka", "Terrorbyte", "MOC", "Avenger" };
	private static readonly string[] FullNames = { "Kosatka", "Benefactor Terrorbyte", "Мобильный командный центр", "Mammoth Avenger" };
	private static readonly string[] Tags = { "Подводная лодка", "Грузовик с Nerve Center", "Кабина и прицеп с модулями", "Летающая крепость VTOL" };
	private static readonly string[] Descs =
	{
		"Подводная лодка Kosatka — ваш штаб для ограбления Кайо-Перико: стол планирования, Moon Pool, штурвал. Всплывает у ближайшего берега по вызову. Владеть можно одной.",
		"Benefactor Terrorbyte — грузовик с Nerve Center внутри: заказы клиентов и управление бизнесами с любого места. Хранится в гараже ночного клуба, этаж B5.",
		"Mobile Operations Center — кабина и прицеп с отсеками: командный центр, жилой модуль, мастерские, хранилище личного транспорта. Стоит в вашем бункере.",
		"Mammoth Avenger — огромный самолёт с вертикальным взлётом (VTOL). Хранится в ангаре Объекта Судного дня."
	};

	private static readonly string[][] ImgCandidates =
	{
		new[] { "candc_heist4", "kosatka", "candc_heist4", "sub", "candc_casinoheist", "kosatka", "candc_xmas2020", "kosatka" },
		new[] { "candc_battle", "terbyte", "candc_hacker", "terbyte", "candc_battle", "terrorbyte" },
		new[] { "candc_gunrunning", "trailerlarge", "candc_gunrunning", "phantom3", "candc_gunrunning", "hauler2", "candc_gunrunning", "moc" },
		new[] { "candc_chopper", "avenger", "candc_xmas2017", "avenger", "candc_smuggler", "avenger", "candc_doomsday", "avenger" }
	};

	private static readonly string[] imgDict = new string[4];
	private static readonly string[] imgName = new string[4];
	private static readonly float[] imgAspect = new float[4];
	private static readonly int[] imgTry = new int[4];
	private static readonly int[] imgTryAt = new int[4];
	private static bool imgRequested;

	private static readonly Col Bg = new Col(19, 20, 17, 252);
	private static readonly Col HeadBg = new Col(36, 39, 29);
	private static readonly Col Accent = new Col(206, 168, 74);
	private static readonly Col AccentHi = new Col(236, 196, 96);
	private static readonly Col Card = new Col(31, 33, 27);
	private static readonly Col CardHi = new Col(45, 48, 38);
	private static readonly Col Line = new Col(62, 66, 50);
	private static readonly Col Txt = new Col(236, 232, 218);
	private static readonly Col Mut = new Col(160, 156, 138);
	private static readonly Col Red = new Col(222, 66, 52);
	private static readonly Col Green = new Col(112, 192, 92);
	private static readonly Col Dark = new Col(16, 16, 12);

	internal static Page Pending = Page.Terrorbyte;
	private static bool open;
	private static Page page = Page.Home;
	private static bool fromBrowser;
	private static bool withService = true;
	private static PlayerState state;
	private static Action save;
	private static int openedAt;
	private static int pauseBlockUntil;
	private static float scroll;
	private static string msg;
	private static Col msgCol;
	private static int msgUntil;
	private static string confirmKey;
	private static int confirmUntil;
	private static bool errorLogged;

	private static float mx;
	private static float my;
	private static bool click;
	private static bool rmb;
	private static int wheel;

	private static int tbTint;
	private static int tbDecal;
	private static int tbAddOns;
	private static int tbLivery = -1;
	private static bool tbPreview;
	private static string tbConfirmRemove;

	private static int kColor;
	private static int kFlag;
	private static readonly bool[] kAdd = new bool[5];

	private static MocCore.Configuration moc = new MocCore.Configuration();

	private static int homeSuppress;
	private static int homeSuppressAt;
	private static int lastHomeTick;

	internal static bool Visible => open;

	internal static void Open(Page p, PlayerState s, Action saveState, bool browser, bool service = true)
	{
		if (s == null)
		{
			GssiLog.Write("warstock window: no state");
			return;
		}
		state = s;
		save = saveState;
		fromBrowser = browser;
		withService = service;
		open = true;
		openedAt = Game.GameTime;
		msg = null;
		errorLogged = false;
		RequestImages();
		GoPage(p);
		Gfx.Sound("SELECT");
		GssiLog.Write("warstock window: open " + p + (browser ? " (from browser)" : ""));
	}

	internal static void OpenFromSite(Page p, PlayerState s)
	{
		if (CloseBrowser())
		{
			Open(p, s, OnlineShopSites.Save, true);
			return;
		}
		if (OnlineShopSites.OpenTerrorbyte != null)
		{
			Pending = p;
			OnlineShopSites.OpenTerrorbyte();
			return;
		}
		GssiLog.Write("warstock window: cannot close browser");
	}

	internal static void OpenFromBrowser(Page p, PlayerState s, Action saveState)
	{
		Pending = Page.Terrorbyte;
		Open(p, s, saveState, true);
	}

	internal static void BrowserHome(PlayerState s)
	{
		int now = Game.GameTime;
		if (homeSuppress == 1)
		{
			if (now - homeSuppressAt > 30000)
			{
				homeSuppress = 0;
			}
			else
			{
				homeSuppress = 2;
				lastHomeTick = now;
				GssiLog.Write("warstock window: browser back on Warstock home (window waits)");
			}
		}
		else if (homeSuppress == 2)
		{
			if (now - lastHomeTick > 500)
			{
				homeSuppress = 0;
			}
			else
			{
				lastHomeTick = now;
			}
		}
		if (homeSuppress == 2)
		{
			BlockPause();
			if (now - homeSuppressAt < 5000)
			{
				GssiHint.Menu("~y~Warstock~s~ — каталог сайта.~n~Правая кнопка мыши — выйти из браузера.");
			}
			if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, 25) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, 238))
			{
				homeSuppress = 0;
				GssiLog.Write("warstock window: RMB on Warstock home -> close browser");
				CloseBrowser();
				pauseBlockUntil = now + 600;
			}
			return;
		}
		GssiLog.Write("warstock window: Warstock home -> window");
		OpenFromSite(Page.Home, s);
	}

	private static MazeBankSite Browser()
	{
		try
		{
			GssiLifeScript az = GssiLifeScript.Instance;
			FieldInfo f = typeof(GssiLifeScript).GetField("mazeBank", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
			return az == null || f == null ? null : f.GetValue(az) as MazeBankSite;
		}
		catch (Exception ex)
		{
			GssiLog.Write("warstock window: browser lookup " + ex.Message);
			return null;
		}
	}

	internal static bool CloseBrowser()
	{
		MazeBankSite mb = Browser();
		if (mb == null) return false;
		if (mb.Active) mb.Close();
		return true;
	}

	private static void ReopenBrowser()
	{
		GssiLifeScript az = GssiLifeScript.Instance;
		if (az == null) return;
		try
		{
			az.OpenInternet();
			MazeBankSite mb = Browser();
			FieldInfo url = typeof(MazeBankSite).GetField("startUrl", BindingFlags.Instance | BindingFlags.NonPublic);
			FieldInfo exp = typeof(MazeBankSite).GetField("expectedSite", BindingFlags.Instance | BindingFlags.NonPublic);
			if (mb != null && url != null && exp != null)
			{
				url.SetValue(mb, "WWW_WARSTOCK_D_CACHE_D_AND_D_CARRY_COM");
				exp.SetValue(mb, 12);
				homeSuppress = 1;
				homeSuppressAt = Game.GameTime;
				GssiLog.Write("warstock window: back to browser (Warstock)");
			}
			else
			{
				GssiLog.Write("warstock window: back to browser (Eyefind — no Warstock url field)");
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("warstock window: reopen browser " + ex.Message);
		}
	}

	internal static void Cleanup()
	{
		if (open) Close(false);
		ReleaseImages();
	}

	private static void Close(bool toBrowser)
	{
		RevertTb();
		open = false;
		pauseBlockUntil = Game.GameTime + 600;
		ReleaseImages();
		GssiLog.Write("warstock window: close" + (toBrowser ? " -> browser" : ""));
		if (toBrowser) ReopenBrowser();
	}

	private static void BlockPause()
	{
		Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 199, true);
		Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 200, true);
		Function.Call(Hash.DISABLE_CONTROL_ACTION, 2, 199, true);
		Function.Call(Hash.DISABLE_CONTROL_ACTION, 2, 200, true);
		Function.Call((Hash)0x6D3465A73092F0E6UL);
	}

	internal static void Tick()
	{
		if (!open)
		{
			if (Game.GameTime < pauseBlockUntil) BlockPause();
			return;
		}
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists() || me.IsDead)
		{
			Close(false);
			return;
		}
		float opacity = Gfx.Opacity;
		try
		{
			Frame();
		}
		catch (Exception ex)
		{
			if (!errorLogged)
			{
				errorLogged = true;
				GssiLog.Write("warstock window: error " + ex);
			}
			Close(false);
		}
		finally
		{
			Gfx.Opacity = opacity;
		}
	}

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
		ResolveImages();

		float W = Gfx.VW;
		Gfx.Rect(0f, 0f, W, 1080f, Bg);
		DrawHeader(W);
		if (page == Page.Home) DrawHome(W); else DrawDetail(W);
		DrawFooter(W);
		if (!open) return;
		if (rmb)
		{
			Gfx.Sound("BACK");
			if (page != Page.Home)
			{
				RevertTb();
				GoPage(Page.Home);
			}
			else
			{
				Close(fromBrowser);
			}
		}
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
	}

	private static bool Hover(float x, float y, float w, float h) => mx >= x && mx <= x + w && my >= y && my <= y + h;

	private static bool Clicked(float x, float y, float w, float h)
	{
		if (!click || !Hover(x, y, w, h)) return false;
		click = false;
		return true;
	}

	private static void Say(string text, Col c, bool ticker = true)
	{
		msg = text;
		msgCol = c;
		msgUntil = Game.GameTime + 7000;
		if (ticker) Notification.PostTicker(text, isImportant: true);
	}

	private static string Money(long v) => "$" + v.ToString("N0");

	private static void DrawHeader(float W)
	{
		Gfx.Rect(0f, 0f, W, 118f, HeadBg);
		Gfx.Rect(0f, 118f, W, 4f, Accent);

		float lx = Margin(W);
		Gfx.Rect(lx, 26f, 66f, 66f, Accent);
		Gfx.Rect(lx + 6f, 32f, 54f, 54f, HeadBg);
		Gfx.Text("W", lx + 33f, 30f, 0.95f, Accent, Align.Center, Gfx.FontTitle);
		Gfx.Text("WARSTOCK", lx + 86f, 18f, 1.05f, Txt, Align.Left, Gfx.FontTitle);
		Gfx.Text("CACHE & CARRY", lx + 90f, 74f, 0.42f, Accent, Align.Left, Gfx.FontTitle);
		float rx = W - Margin(W);
		Gfx.Text("Особая техника - военное снаряжение для гражданских", rx, 30f, 0.34f, Mut, Align.Right);
		Gfx.Text("Ваш счёт: " + Money(Game.Player.Money), rx, 62f, 0.46f, Txt, Align.Right, Gfx.FontTitle);

		string crumb = page == Page.Home ? "Главная  /  Особая техника" : "Главная  /  Особая техника  /  " + FullNames[(int)page];
		Gfx.Text(crumb, lx, 134f, 0.3f, Mut);
	}

	private static void DrawFooter(float W)
	{
		Gfx.Rect(0f, 1036f, W, 44f, HeadBg);
		string hint = page == Page.Home
			? (fromBrowser ? "Мышь — выбрать технику - ПКМ — назад в браузер" : "Мышь — выбрать технику - ПКМ — закрыть")
			: "Мышь — выбор - колесо — прокрутка - ПКМ — к карточкам";
		Gfx.Text(hint, Margin(W), 1046f, 0.3f, Mut);
		Gfx.Text("Warstock Cache & Carry - GSSI", W - Margin(W), 1046f, 0.3f, Line, Align.Right);
		if (msg != null && Game.GameTime < msgUntil)
		{

			Gfx.Rect(0f, 1036f, W, 44f, Dark);
			Gfx.Rect(0f, 1036f, 8f, 44f, msgCol);
			Gfx.Text(Gfx.Fit(msg, W - 2f * Margin(W), 0.34f), Margin(W), 1044f, 0.34f, msgCol.R == Red.R && msgCol.G == Red.G ? Red : Txt);
		}
	}

	private static float Margin(float W) => Math.Max(40f, (W - 1680f) / 2f);

	private static void DrawHome(float W)
	{
		float m = Margin(W);
		float cw = W - 2f * m;
		Gfx.Text("ОСОБАЯ ТЕХНИКА", m, 172f, 0.9f, Txt, Align.Left, Gfx.FontTitle);
		Gfx.Text("Kosatka, Terrorbyte, MOC и Avenger — с выбором комплектации, как на сайте в онлайне.", m, 236f, 0.36f, Mut);
		float gap = 26f;
		float w = (cw - 3f * gap) / 4f;
		float top = 290f;
		float h = 660f;
		for (int i = 0; i < 4; i++)
		{
			float x = m + i * (w + gap);
			bool hov = Hover(x, top, w, h);
			Gfx.Rect(x, top, w, h, hov ? CardHi : Card);
			Gfx.Rect(x, top, w, 4f, hov ? AccentHi : Accent);
			float ih = w * 0.62f;
			DrawImage(i, x + 14f, top + 18f, w - 28f, ih);
			float ty = top + 18f + ih + 20f;
			Gfx.Text(Gfx.Fit(Names[i].ToUpper(), w - 28f, 0.7f, Gfx.FontTitle), x + 16f, ty, 0.7f, Txt, Align.Left, Gfx.FontTitle);
			ty += 52f;
			Gfx.Text(Gfx.Fit(Tags[i], w - 32f, 0.32f), x + 16f, ty, 0.32f, Accent);
			ty += 38f;
			string req = Requirement(i);
			if (req != null)
			{
				ty += Gfx.Paragraph(req, x + 16f, ty, w - 32f, 0.28f, Red) + 6f;
			}
			bool owned = Owned(i);
			Gfx.Text(owned ? "У вас есть" : "от " + Money(BasePrice(i)), x + 16f, top + h - 118f, 0.5f, owned ? Green : Txt, Align.Left, Gfx.FontTitle);
			float by = top + h - 64f;
			Col bc = owned ? (hov ? new Col(70, 110, 60) : new Col(52, 84, 46)) : (hov ? AccentHi : Accent);
			Gfx.Rect(x + 16f, by, w - 32f, 46f, bc);
			Gfx.TextMid(owned ? "ЕСТЬ — УЛУЧШЕНИЯ" : "КУПИТЬ", x + w / 2f, by + 23f, 0.42f, owned ? Txt : Dark, Align.Center, Gfx.FontTitle);
			if (Clicked(x, top, w, h))
			{
				Gfx.Sound("SELECT");
				GoPage((Page)i);
				return;
			}
		}
	}

	private static void GoPage(Page p)
	{
		page = p;
		scroll = 0f;
		confirmKey = null;
		tbConfirmRemove = null;
		LoadSelections();
		GssiLog.Write("warstock window: page " + p);
	}

	private static void LoadSelections()
	{
		PlayerState s = state;
		switch (page)
		{
		case Page.Terrorbyte:
		{
			bool owned = TerrorbyteCore.Owned(s);
			tbTint = owned ? TerrorbyteCore.Tint(s) : 0;
			tbDecal = owned ? TerrorbyteCore.Decal(s) : 0;
			tbAddOns = owned ? TerrorbyteCore.AddOns(s) : 0;
			tbLivery = owned ? TerrorbyteCore.Livery(s) : -1;
			break;
		}
		case Page.Kosatka:
		{
			bool owned = KosatkaCore.Owned(s);
			kColor = owned ? KosatkaCore.Color(s) : 0;
			kFlag = owned ? KosatkaCore.Flag(s) : 0;
			for (int i = 0; i < kAdd.Length; i++) kAdd[i] = owned && KosatkaCore.Has(s, i);
			break;
		}
		case Page.Moc:
			moc = new MocCore.Configuration();
			break;
		}
	}

	private static float rx, ry, rw, rh, oy;

	private static bool RowVisible(float y, float h) => y >= ry - 1f && y + h <= ry + rh + 1f;

	private static void Section(string title)
	{
		float h = 50f;
		if (RowVisible(oy, h))
		{
			Gfx.Text(title.ToUpper(), rx + 4f, oy + 12f, 0.46f, Accent, Align.Left, Gfx.FontTitle);
			Gfx.Rect(rx, oy + h - 4f, rw, 2f, Line);
		}
		oy += h + 6f;
	}

	private static void Info(string text, Col c)
	{
		List<string> lines = Gfx.Wrap(text, rw - 24f, 0.3f);
		float adv = Gfx.LineAdvance(0.3f);
		float h = lines.Count * adv + 16f;
		if (RowVisible(oy, h))
		{
			for (int i = 0; i < lines.Count; i++) Gfx.Text(lines[i], rx + 12f, oy + 8f + i * adv, 0.3f, c);
		}
		oy += h + 4f;
	}

	private static void Selector(string label, string note, string value, int cur, int count, Action<int> set, bool enabled = true)
	{
		float h = 84f;
		if (RowVisible(oy, h))
		{
			bool hov = enabled && Hover(rx, oy, rw, h);
			Gfx.Rect(rx, oy, rw, h, hov ? CardHi : Card);
			Gfx.Text(label, rx + 18f, oy + 10f, 0.4f, enabled ? Txt : Mut, Align.Left, Gfx.FontTitle);
			if (!string.IsNullOrEmpty(note)) Gfx.Text(Gfx.Fit(note, rw * 0.42f, 0.26f), rx + 18f, oy + 50f, 0.26f, Mut);
			float bw = 44f;
			float vx = rx + rw * 0.46f;
			float vw = rw - (vx - rx) - 18f;
			Gfx.Rect(vx, oy + 18f, vw, 48f, Dark);
			bool l = enabled && Hover(vx, oy + 18f, bw, 48f);
			bool r = enabled && Hover(vx + vw - bw, oy + 18f, bw, 48f);
			Gfx.Rect(vx, oy + 18f, bw, 48f, l ? AccentHi : (enabled ? Accent : Line));
			Gfx.Rect(vx + vw - bw, oy + 18f, bw, 48f, r ? AccentHi : (enabled ? Accent : Line));
			Gfx.TextMid("<", vx + bw / 2f, oy + 42f, 0.5f, Dark, Align.Center, Gfx.FontTitle);
			Gfx.TextMid(">", vx + vw - bw / 2f, oy + 42f, 0.5f, Dark, Align.Center, Gfx.FontTitle);
			Gfx.TextMid(Gfx.Fit(value, vw - 2f * bw - 16f, 0.32f), vx + vw / 2f, oy + 42f, 0.32f, enabled ? Txt : Mut, Align.Center);
			if (enabled && count > 1)
			{
				if (Clicked(vx, oy + 18f, bw, 48f)) { set((cur - 1 + count) % count); Gfx.Sound("NAV_LEFT_RIGHT"); }
				else if (Clicked(vx + vw - bw, oy + 18f, bw, 48f) || Clicked(vx + bw, oy + 18f, vw - 2f * bw, 48f)) { set((cur + 1) % count); Gfx.Sound("NAV_LEFT_RIGHT"); }
			}
		}
		oy += h + 8f;
	}

	private static void Check(string label, string note, bool on, bool locked, Action<bool> set)
	{
		float h = 76f;
		if (RowVisible(oy, h))
		{
			bool hov = !locked && Hover(rx, oy, rw, h);
			Gfx.Rect(rx, oy, rw, h, hov ? CardHi : Card);
			Gfx.Text(Gfx.Fit(label, rw - 110f, 0.38f, Gfx.FontTitle), rx + 18f, oy + 8f, 0.38f, Txt, Align.Left, Gfx.FontTitle);
			if (!string.IsNullOrEmpty(note)) Gfx.Text(Gfx.Fit(note, rw - 110f, 0.26f), rx + 18f, oy + 44f, 0.26f, locked ? Green : Mut);
			float bx = rx + rw - 62f;
			Gfx.Rect(bx, oy + 18f, 40f, 40f, locked ? Line : (hov ? AccentHi : Accent));
			Gfx.Rect(bx + 4f, oy + 22f, 32f, 32f, Dark);
			if (on) Gfx.Rect(bx + 10f, oy + 28f, 20f, 20f, locked ? Green : Accent);
			if (!locked && Clicked(rx, oy, rw, h))
			{
				set(!on);
				Gfx.Sound("SELECT");
			}
		}
		oy += h + 8f;
	}

	private static bool ActionRow(string label, string note)
	{
		float h = 70f;
		bool hit = false;
		if (RowVisible(oy, h))
		{
			bool hov = Hover(rx, oy, rw, h);
			Gfx.Rect(rx, oy, rw, h, hov ? CardHi : Card);
			Gfx.Rect(rx, oy, 5f, h, Accent);
			Gfx.Text(label, rx + 22f, oy + 8f, 0.38f, Txt, Align.Left, Gfx.FontTitle);
			if (!string.IsNullOrEmpty(note)) Gfx.Text(Gfx.Fit(note, rw - 60f, 0.26f), rx + 22f, oy + 42f, 0.26f, Mut);
			Gfx.Text(">", rx + rw - 30f, oy + 12f, 0.6f, Accent, Align.Left, Gfx.FontTitle);
			hit = Clicked(rx, oy, rw, h);
			if (hit) Gfx.Sound("SELECT");
		}
		oy += h + 8f;
		return hit;
	}

	private static void DrawDetail(float W)
	{
		int i = (int)page;
		float m = Margin(W);
		float cw = W - 2f * m;
		float lw = cw * 0.42f;
		float top = 176f;

		float ih = Math.Min(lw * 0.6f, 360f);
		Gfx.Rect(m, top, lw, 840f, Card);
		DrawImage(i, m + 16f, top + 16f, lw - 32f, ih);
		float ty = top + 16f + ih + 18f;
		Gfx.Text(FullNames[i].ToUpper(), m + 18f, ty, 0.72f, Txt, Align.Left, Gfx.FontTitle);
		ty += 54f;
		Gfx.Text(Tags[i], m + 18f, ty, 0.34f, Accent);
		ty += 40f;
		bool owned = Owned(i);
		Gfx.Text(owned ? "У вас есть — можно улучшить" : "Цена: от " + Money(BasePrice(i)), m + 18f, ty, 0.46f, owned ? Green : Txt, Align.Left, Gfx.FontTitle);
		ty += 46f;
		string req = Requirement(i);
		if (req != null)
		{
			ty += Gfx.Paragraph(req, m + 18f, ty, lw - 36f, 0.32f, Red) + 10f;
		}
		Gfx.Paragraph(Descs[i], m + 18f, ty, lw - 36f, 0.3f, Mut);

		rx = m + lw + 30f;
		rw = cw - lw - 30f;
		ry = top;
		rh = 660f;
		float listTop = ry;
		oy = ry - scroll;
		long total;
		string error;
		string okLabel;
		switch (page)
		{
		case Page.Terrorbyte: Terrorbyte(out total, out error, out okLabel); break;
		case Page.Kosatka: Kosatka(out total, out error, out okLabel); break;
		case Page.Moc: Moc(out total, out error, out okLabel); break;
		default: Avenger(out total, out error, out okLabel); break;
		}
		if (!open || page == Page.Home) return;
		float contentH = oy + scroll - listTop;
		float maxScroll = Math.Max(0f, contentH - rh);
		if (wheel != 0 && Hover(rx, ry, rw, rh)) scroll -= wheel * 80f;
		scroll = Math.Max(0f, Math.Min(maxScroll, scroll));
		if (maxScroll > 0f)
		{

			float bh = rh * rh / contentH;
			float by = ry + (rh - bh) * (scroll / maxScroll);
			Gfx.Rect(rx + rw + 8f, ry, 4f, rh, Line);
			Gfx.Rect(rx + rw + 8f, by, 4f, bh, Accent);
		}

		float py = ry + rh + 20f;
		Gfx.Rect(rx, py, rw, 160f, HeadBg);
		if (error != null)
		{
			Gfx.Paragraph(error, rx + 20f, py + 16f, rw - 40f, 0.32f, Red);
		}
		else if (okLabel != null)
		{
			Gfx.Text("ИТОГО", rx + 20f, py + 16f, 0.4f, Mut, Align.Left, Gfx.FontTitle);
			Gfx.Text(Money(total), rx + rw - 20f, py + 8f, 0.7f, Txt, Align.Right, Gfx.FontTitle);
		}
		float bw = (rw - 60f) / 2f;
		float by2 = py + 86f;

		bool hb = Hover(rx + 20f, by2, bw, 56f);
		Gfx.Rect(rx + 20f, by2, bw, 56f, hb ? CardHi : Card);
		Gfx.TextMid("НАЗАД", rx + 20f + bw / 2f, by2 + 28f, 0.44f, Txt, Align.Center, Gfx.FontTitle);
		if (Clicked(rx + 20f, by2, bw, 56f))
		{
			Gfx.Sound("BACK");
			RevertTb();
			GoPage(Page.Home);
			return;
		}
		if (okLabel == null) return;
		bool can = error == null;
		string key = page + ":" + total + ":" + okLabel;
		bool confirming = confirmKey == key && Game.GameTime < confirmUntil;
		float ox = rx + 40f + bw;
		bool ho = can && Hover(ox, by2, bw, 56f);
		Gfx.Rect(ox, by2, bw, 56f, !can ? Line : (confirming ? (ho ? new Col(240, 120, 80) : new Col(214, 98, 62)) : (ho ? AccentHi : Accent)));
		string lbl = confirming ? "ТОЧНО? " + Money(total) : okLabel.ToUpper();
		Gfx.TextMid(Gfx.Fit(lbl, bw - 20f, 0.44f, Gfx.FontTitle), ox + bw / 2f, by2 + 28f, 0.44f, can ? Dark : Mut, Align.Center, Gfx.FontTitle);
		if (can && Clicked(ox, by2, bw, 56f))
		{
			if (total > 0 && !confirming)
			{
				confirmKey = key;
				confirmUntil = Game.GameTime + 6000;
				Gfx.Sound("SELECT");
				return;
			}
			confirmKey = null;
			Commit();
		}
	}

	private static string TbTag(long price, bool current, bool included)
	{
		if (current) return " (сейчас)";
		if (included) return " (входит)";
		return " — " + Money(price);
	}

	private static void Terrorbyte(out long total, out string error, out string okLabel)
	{
		PlayerState s = state;
		bool owned = TerrorbyteCore.Owned(s);
		bool noClub = !owned && TerrorbyteCore.ClubId(s) == null;
		Section("Nerve Center — салон");
		Selector("Оттенок салона", "9 вариантов, как в онлайне", TerrorbyteCore.TintNames[tbTint] + TbTag(TerrorbyteCore.TintShown(s, tbTint), owned && tbTint == TerrorbyteCore.Tint(s), !owned && tbTint == 0), tbTint, 9, v => { tbTint = v; tbConfirmRemove = null; });
		Selector("Дизайн салона", "25 узоров стен", TerrorbyteCore.DecalNames[tbDecal] + TbTag(TerrorbyteCore.DecalShown(s, tbDecal), owned && tbDecal == TerrorbyteCore.Decal(s), !owned && tbDecal == 0), tbDecal, 25, v => { tbDecal = v; tbConfirmRemove = null; });
		Section("Улучшения");
		for (int i = 0; i < 4; i++)
		{
			int k = i;
			bool has = owned && TerrorbyteCore.Has(s, i);
			string note = has ? "Установлено. Снять — бесплатно, с подтверждением (деньги не возвращаются)" : "Цена " + Money(TerrorbyteCore.AddOnPrices[i]);
			Check(TerrorbyteCore.AddOnNames[i] + (has ? "" : " — " + Money(TerrorbyteCore.AddOnPrices[i])), note, (tbAddOns & (1 << i)) != 0, false, on =>
			{
				if (on) tbAddOns |= 1 << k; else tbAddOns &= ~(1 << k);
				tbConfirmRemove = null;
			});
		}
		Section("Кузов");
		int lv = tbLivery + 1;
		long lp = TerrorbyteCore.LiveryCost(s, tbLivery);
		string lval = TerrorbyteCore.LiveryNames[lv] + (owned && tbLivery == TerrorbyteCore.Livery(s) ? " (сейчас)" : lp > 0 ? " — " + Money(lp) : "");
		Selector("Ливрея", "Новый — без ливреи; FIB — бесплатно. Видно сразу на Терробайте рядом", lval, lv, TerrorbyteCore.LiveryNames.Length, v =>
		{
			tbLivery = v - 1;
			tbConfirmRemove = null;
			PreviewTb();
		});
		if (owned && withService)
		{
			Section("Терробайт");
			if (ActionRow("Вызвать Терробайт", "Грузовик подъедет к вам, вы будете за рулём"))
			{
				PlayerState st = state;
				Action sv = save;
				Close(false);
				TerrorbyteWorld.Instance?.Deliver(st, Game.Player.Character.Position, sv);
				total = 0; error = null; okLabel = null;
				return;
			}
			if (TerrorbyteCore.Out(s) && ActionRow("Вернуть Терробайт в клуб", "Грузовик уберут с карты"))
			{
				TerrorbyteWorld.Instance?.Store(state, save);
				Say("Терробайт возвращён в клуб.", Green);
			}
		}
		total = TerrorbyteCore.QuoteAll(s, tbTint, tbDecal, tbAddOns, tbLivery);
		error = noClub ? "Нужен ночной клуб: Терробайт хранится на этаже B5 склада клуба. Купите клуб (F3 → Недвижимость / Maze Bank)." : null;
		okLabel = owned ? "Сохранить" : "Купить";
	}

	private static void PreviewTb()
	{
		TerrorbyteWorld w = TerrorbyteWorld.Instance;
		if (w == null || !w.Visible) return;
		w.ShowLook(tbLivery);
		tbPreview = true;
		GssiLog.Write("warstock window: terrorbyte preview livery " + tbLivery);
	}

	private static void RevertTb()
	{
		if (!tbPreview) return;
		tbPreview = false;
		try
		{
			int saved = state != null && TerrorbyteCore.Owned(state) ? TerrorbyteCore.Livery(state) : -1;
			TerrorbyteWorld.Instance?.ShowLook(saved);
		}
		catch (Exception ex) { GssiLog.Write("warstock window: terrorbyte revert " + ex.Message); }
	}

	private static void CommitTerrorbyte()
	{
		bool had = TerrorbyteCore.Owned(state);
		if (had)
		{
			string removed = "";
			for (int i = 0; i < 4; i++)
			{
				if (TerrorbyteCore.Has(state, i) && (tbAddOns & (1 << i)) == 0) removed += (removed.Length > 0 ? ", " : "") + TerrorbyteCore.AddOnNames[i];
			}
			if (removed.Length > 0 && tbConfirmRemove != removed)
			{
				tbConfirmRemove = removed;
				Say("Будет снято: " + removed + ". Деньги не возвращаются. Нажмите «Сохранить» ещё раз.", Accent);
				return;
			}
		}
		long price = TerrorbyteCore.QuoteAll(state, tbTint, tbDecal, tbAddOns, tbLivery);
		long money = Game.Player.Money;
		string err;
		if (money < price)
		{
			err = "Не хватает денег: нужно " + Money(price) + ", есть " + Money(money) + ".";
		}
		else
		{
			state.Bank = money;
			err = TerrorbyteCore.ConfigureAll(state, tbTint, tbDecal, tbAddOns, tbLivery, save);
			Game.Player.Money = (int)Math.Min(int.MaxValue, Math.Max(0L, state.Bank));
		}
		if (err != null)
		{
			Fail("Терробайт: " + err);
			return;
		}
		if (price > 0) GssiLedger.Expense("nightclub", price, had ? "Warstock: переделка Терробайта" : "Warstock: Benefactor Terrorbyte");
		tbPreview = false;
		TerrorbyteWorld.Instance?.ShowLook(TerrorbyteCore.Livery(state));
		if (!had)
		{
			BusinessState club = TerrorbyteCore.Club(state);
			string where = club != null && club.Location >= 0 && club.Location < NightclubCatalog.Sites.Length ? NightclubCatalog.Sites[club.Location].Name : "ваш клуб";
			Done("Терробайт куплен за " + Money(price) + ". Он в гараже клуба «" + where + "» — этаж B5.");
		}
		else
		{
			Done("Терробайт переделан за " + Money(price) + ". Отделка — при следующем входе в Nerve Center.");
		}
	}

	private static void Kosatka(out long total, out string error, out string okLabel)
	{
		PlayerState s = state;
		bool owned = KosatkaCore.Owned(s);
		Section("Внешний вид");
		string cNote = owned ? "Смена окраски — " + Money(KosatkaCore.ColorPrice) : "Первая — бесплатно, другие — " + Money(KosatkaCore.ColorPrice);
		string cVal = KosatkaCore.ColorName(kColor) + (owned && kColor == KosatkaCore.Color(s) ? " (сейчас)" : (!owned && kColor == 0 ? " (входит)" : " — " + Money(KosatkaCore.ColorPrice)));
		Selector("Окраска", cNote, cVal, kColor, 16, v => kColor = v);
		string fNote = owned ? "Смена флага — " + Money(KosatkaCore.FlagPrice) : "При покупке — бесплатно";
		string fVal = KosatkaCore.Flags[kFlag] + (owned && kFlag == KosatkaCore.Flag(s) ? " (сейчас)" : (owned ? " — " + Money(KosatkaCore.FlagPrice) : ""));
		Selector("Флаг", fNote, fVal, kFlag, KosatkaCore.Flags.Length, v => kFlag = v);
		Section("Улучшения");
		for (int i = 0; i < KosatkaCore.AddOnNames.Length; i++)
		{
			int k = i;
			bool has = owned && KosatkaCore.Has(s, i);
			Check(KosatkaCore.AddOnNames[i] + (has ? "" : " — " + Money(KosatkaCore.AddOnPrices[i])), has ? "Установлено" : KosatkaCore.AddOnInfo[i], kAdd[i], has, on => kAdd[k] = on);
		}
		if (owned)
		{
			Section("Лодка");
			if (ActionRow("Вызвать Kosatka", "Всплывёт у ближайшего из 12 мест у берега"))
			{
				PlayerState st = state;
				Action sv = save;
				Close(false);
				KosatkaWorld.Request(st, sv);
				total = 0; error = null; okLabel = null;
				return;
			}
			if (ActionRow("Перегнать, метка, отправить на базу", "Меню управления лодкой"))
			{
				PlayerState st = state;
				Action sv = save;
				Close(false);
				KosatkaShop.OpenManage(st, sv);
				total = 0; error = null; okLabel = null;
				return;
			}
			total = 0;
			if (kColor != KosatkaCore.Color(s)) total += KosatkaCore.ColorPrice;
			if (kFlag != KosatkaCore.Flag(s)) total += KosatkaCore.FlagPrice;
			for (int i = 0; i < kAdd.Length; i++)
			{
				if (kAdd[i] && !KosatkaCore.Has(s, i)) total += KosatkaCore.AddOnPrices[i];
			}
			error = null;
			okLabel = "Сохранить";
			return;
		}
		total = KosatkaCore.PurchasePrice(kColor, kAdd);
		error = null;
		okLabel = "Купить";
	}

	private static void CommitKosatka()
	{
		try
		{
			if (!KosatkaCore.Owned(state))
			{
				long price = KosatkaCore.PurchasePrice(kColor, kAdd);
				KosatkaCore.Purchase(state, kColor, kFlag, kAdd, save);
				Done("Kosatka куплена за " + Money(price) + "! Вызов — кнопка «Вызвать Kosatka» ниже.");
				return;
			}
			long spent = 0;
			if (kColor != KosatkaCore.Color(state)) { KosatkaCore.BuyColor(state, kColor, save); spent += KosatkaCore.ColorPrice; }
			if (kFlag != KosatkaCore.Flag(state)) { KosatkaCore.BuyFlag(state, kFlag, save); spent += KosatkaCore.FlagPrice; }
			for (int i = 0; i < kAdd.Length; i++)
			{
				if (kAdd[i] && !KosatkaCore.Has(state, i)) { KosatkaCore.BuyAddOn(state, i, save); spent += KosatkaCore.AddOnPrices[i]; }
			}
			KosatkaWorld.Refresh(state);
			Done(spent > 0 ? "Kosatka улучшена за " + Money(spent) + "." : "Ничего не изменено.");
		}
		catch (Exception ex)
		{
			LoadSelections();
			Fail("Kosatka: " + ex.Message);
		}
	}

	private static readonly int[] Bay2Values = { MocCore.BayEmpty, MocCore.BayLiving, MocCore.BayWeapon, MocCore.BayWeaponVehicle };
	private static readonly string[] Bay2Names = { "Пусто", "Жилой модуль +$145,000", "Оружейная мастерская +$245,000", "Оружейно-транспортная мастерская +$955,000" };
	private static readonly int[] Bay3Values = { MocCore.BayEmpty, MocCore.BayLiving, MocCore.BayStorage };
	private static readonly string[] Bay3Names = { "Пусто", "Жилой модуль +$145,000", "Хранилище транспорта +$195,000" };

	private static string BayName(int v)
	{
		switch (v)
		{
		case MocCore.BayLiving: return "жилой модуль";
		case MocCore.BayCommand: return "командный центр";
		case MocCore.BayWeapon: return "оружейная мастерская";
		case MocCore.BayWeaponVehicle: return "оружейно-транспортная мастерская";
		case MocCore.BayStorage: return "хранилище транспорта";
		default: return "пусто";
		}
	}

	private static void Moc(out long total, out string error, out string okLabel)
	{
		PlayerState s = state;
		if (MocCore.Owned(s))
		{
			Section("Ваш MOC");
			Info("Кабина: " + (MocCore.Hauler(s) ? "Hauler Custom" : "Phantom Custom"), Txt);
			Info("Отсек 1: " + BayName(MocCore.Bay1(s)) + "; отсек 2: " + BayName(MocCore.Bay2(s)) + "; отсек 3: " + BayName(MocCore.Bay3(s)), Txt);
			Info(MocCore.HasRearTurrets(s) ? "Турели прицепа установлены." : "Турели прицепа ($210,000) — в меню MOC (F3 → бункер).", Mut);
			Info(MocCore.Deployed(s) ? "MOC сейчас на улице." : "MOC стоит в бункере: сядьте в кабину и нажмите Q, чтобы выехать.", Mut);
			total = 0;
			error = null;
			okLabel = null;
			return;
		}
		Section("Кабина");
		Selector("Кабина", "Базовая цена включает MOC", moc.Hauler ? "Hauler Custom — $1,400,000" : "Phantom Custom — $1,225,000", moc.Hauler ? 1 : 0, 2, v => moc.Hauler = v == 1);
		Section("Отсеки прицепа");
		Selector("Отсек 1", "Командный центр — Mobile Operations", moc.Bay1 == MocCore.BayCommand ? "Командный центр +$320,000" : "Жилой модуль (входит)", moc.Bay1 == MocCore.BayCommand ? 1 : 0, 2, v => moc.Bay1 = v == 1 ? MocCore.BayCommand : MocCore.BayLiving);
		int b2 = Math.Max(0, Array.IndexOf(Bay2Values, moc.Bay2));
		Selector("Отсек 2", "Объединённая мастерская занимает и отсек 3", Bay2Names[b2], b2, Bay2Values.Length, v =>
		{
			moc.Bay2 = Bay2Values[v];
			if (moc.Bay2 == MocCore.BayWeaponVehicle) moc.Bay3 = MocCore.BayEmpty;
		});
		bool bay3Free = moc.Bay2 != MocCore.BayWeaponVehicle;
		int b3 = Math.Max(0, Array.IndexOf(Bay3Values, moc.Bay3));
		Selector("Отсек 3", bay3Free ? "Хранилище личного транспорта или жильё" : "Занят объединённой мастерской", Bay3Names[b3], b3, Bay3Values.Length, v => moc.Bay3 = Bay3Values[v], bay3Free);
		Section("Отделка");
		Selector("Цветовая схема", "Первая схема входит в цену", moc.Color > 0 ? "Дополнительная +$115,000" : "Стандартная", moc.Color > 0 ? 1 : 0, 2, v => moc.Color = v);
		Info("Турели прицепа и смена отсеков после покупки — в меню MOC (F3 → бункер).", Mut);
		error = MocCore.Validate(moc);
		total = error == null ? MocCore.Price(moc) : 0;
		if (error == null && BunkerCore.Owned(s) == null) error = Requirement((int)Page.Moc);
		okLabel = "Купить";
	}

	private static void CommitMoc()
	{
		string err = OnlineShopSites.BuyMoc(state, moc, save, out long price);
		if (err != null)
		{
			Fail(err);
			return;
		}
		Done("MOC куплен за " + Money(price) + ". Кабина и прицеп ждут в бункере.");
	}

	private static void Avenger(out long total, out string error, out string okLabel)
	{
		bool owned = OnlineShopSites.AvengerOwned(state);
		Section(owned ? "Ваш Avenger" : "Комплектация");
		Info(owned ? "Avenger куплен и стоит в ангаре Объекта Судного дня." : "Avenger приходит в базовой комплектации: кабина, грузовой отсек, VTOL.", Txt);
		Info("Модули Avenger (турели, автопилот, мастерская техники) в этой версии мода не продаются.", Mut);
		total = owned ? 0 : OnlineShopSites.AvengerPrice;
		error = owned ? null : (FacilityOwned(state) ? null : Requirement((int)Page.Avenger));
		okLabel = owned ? null : "Купить";
	}

	private static void CommitAvenger()
	{
		string err = OnlineShopSites.BuyAvenger(state, save, out string where);
		if (err != null)
		{
			Fail(err);
			return;
		}
		Done("Avenger куплен за " + Money(OnlineShopSites.AvengerPrice) + ". " + where);
	}

	private static void Commit()
	{
		if (!ClickGuard.Allow("warstock window")) return;
		GssiLog.Write("warstock window: commit " + page);
		switch (page)
		{
		case Page.Terrorbyte: CommitTerrorbyte(); break;
		case Page.Kosatka: CommitKosatka(); break;
		case Page.Moc: CommitMoc(); break;
		case Page.Avenger: CommitAvenger(); break;
		}
	}

	private static void Done(string text)
	{
		Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "PURCHASE", "HUD_LIQUOR_STORE_SOUNDSET", true);
		Say(text, Green);
		GssiLog.Write("warstock window: done " + text);
		LoadSelections();
	}

	private static void Fail(string text)
	{
		Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "ERROR", "HUD_FRONTEND_DEFAULT_SOUNDSET", true);
		Say(text, Red);
		GssiLog.Write("warstock window: fail " + text);
	}

	private static bool FacilityOwned(PlayerState s)
	{
		if (s == null) return false;
		foreach (BusinessState b in s.Businesses.Values)
		{
			if (b.Owned && b.Category == FacilityCatalog.Category) return true;
		}
		return false;
	}

	private static bool Owned(int i)
	{
		PlayerState s = state;
		switch ((Page)i)
		{
		case Page.Kosatka: return KosatkaCore.Owned(s);
		case Page.Terrorbyte: return TerrorbyteCore.Owned(s);
		case Page.Moc: return MocCore.Owned(s);
		default: return OnlineShopSites.AvengerOwned(s);
		}
	}

	private static long BasePrice(int i)
	{
		switch ((Page)i)
		{
		case Page.Kosatka: return KosatkaCore.BasePrice;
		case Page.Terrorbyte: return TerrorbyteCore.Price;
		case Page.Moc: return MocCore.PhantomPrice;
		default: return OnlineShopSites.AvengerPrice;
		}
	}

	private static string Requirement(int i)
	{
		PlayerState s = state;
		if (Owned(i)) return null;
		switch ((Page)i)
		{
		case Page.Terrorbyte: return TerrorbyteCore.ClubId(s) == null ? "Нужен ночной клуб (Терробайт стоит на этаже B5)" : null;
		case Page.Moc: return BunkerCore.Owned(s) == null ? "Нужен бункер (MOC стоит в бункере)" : null;
		case Page.Avenger: return FacilityOwned(s) ? null : "Нужен Объект Судного дня (Avenger стоит в его ангаре)";
		default: return null;
		}
	}

	private static void RequestImages()
	{
		if (imgRequested) return;
		imgRequested = true;
		for (int i = 0; i < 4; i++)
		{
			if (imgDict[i] == null && imgTry[i] >= 0) imgTry[i] = 0;
			imgTryAt[i] = Game.GameTime;
			string[] c = ImgCandidates[i];
			for (int k = 0; k < c.Length; k += 2) Function.Call(Hash.REQUEST_STREAMED_TEXTURE_DICT, c[k], false);
		}
	}

	private static void ResolveImages()
	{
		for (int i = 0; i < 4; i++)
		{
			if (imgDict[i] != null || imgTry[i] < 0) continue;
			string[] c = ImgCandidates[i];
			int k = imgTry[i] * 2;
			if (k >= c.Length)
			{
				imgTry[i] = -1;
				GssiLog.Write("warstock window: no picture for " + Names[i] + " (plaque)");
				continue;
			}
			if (Function.Call<bool>(Hash.HAS_STREAMED_TEXTURE_DICT_LOADED, c[k]))
			{
				Vector3 res = Function.Call<Vector3>(Hash.GET_TEXTURE_RESOLUTION, c[k], c[k + 1]);
				if (res.X > 4f && res.Y > 4f)
				{
					imgDict[i] = c[k];
					imgName[i] = c[k + 1];
					imgAspect[i] = res.X / res.Y;
					GssiLog.Write("warstock window: picture " + Names[i] + " = " + c[k] + "/" + c[k + 1] + " " + res.X + "x" + res.Y);
					continue;
				}
				imgTry[i]++;
				imgTryAt[i] = Game.GameTime;
			}
			else if (Game.GameTime - imgTryAt[i] > 3000)
			{
				imgTry[i]++;
				imgTryAt[i] = Game.GameTime;
			}
		}
	}

	private static void ReleaseImages()
	{
		if (!imgRequested) return;
		imgRequested = false;
		for (int i = 0; i < 4; i++)
		{
			string[] c = ImgCandidates[i];
			for (int k = 0; k < c.Length; k += 2) Function.Call(Hash.SET_STREAMED_TEXTURE_DICT_AS_NO_LONGER_NEEDED, c[k]);
			if (imgDict[i] == null && imgTry[i] >= 0) imgTry[i] = 0;
		}
	}

	private static void DrawImage(int i, float x, float y, float w, float h)
	{
		Gfx.Rect(x, y, w, h, Dark);
		if (imgDict[i] != null && Function.Call<bool>(Hash.HAS_STREAMED_TEXTURE_DICT_LOADED, imgDict[i]))
		{
			float a = imgAspect[i] > 0.1f ? imgAspect[i] : 2f;
			float iw = w;
			float ih = w / a;
			if (ih > h)
			{
				ih = h;
				iw = h * a;
			}
			Gfx.Sprite(imgDict[i], imgName[i], x + (w - iw) / 2f, y + (h - ih) / 2f, iw, ih);
			return;
		}

		Gfx.Frame(x + 10f, y + 10f, w - 20f, h - 20f, 2f, Line);
		Gfx.Text("WARSTOCK", x + w / 2f, y + h * 0.18f, 0.34f, Line, Align.Center, Gfx.FontTitle);
		Gfx.Text(Names[i].ToUpper(), x + w / 2f, y + h * 0.36f, Math.Min(1.1f, w / 300f), Accent, Align.Center, Gfx.FontTitle);
		float sy = y + h - 34f;
		float step = 28f;
		for (float sx = x + 14f; sx + 14f < x + w - 14f; sx += step)
		{
			Gfx.Rect(sx, sy, 14f, 14f, Accent);
		}
	}
}
