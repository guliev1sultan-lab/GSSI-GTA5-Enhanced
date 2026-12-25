using System;
using System.Collections.Generic;
using System.Text;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GSSI.Ui;

namespace GssiLife;

internal static class SiteCarsWindow
{
	private sealed class Item
	{
		internal int Idx;
		internal string Model;
		internal string Name;
		internal int Class;
		internal int Price;
		internal string Dict;
		internal string Pic;
		internal float Aspect;
	}

	private sealed class Dest
	{
		internal string Name;
		internal int Free = -1;
		internal int Cap;
		internal bool Street;
		internal Func<Model, bool> Accepts;
		internal Func<Vehicle, string> Park;
	}

	private static readonly string[] ClassNames =
	{
		"Компакты", "Седаны", "Внедорожники SUV", "Купе", "Маслкары", "Спорт-классика", "Спорткары", "Суперкары",
		"Мотоциклы", "Внедорожники", "Промышленные", "Коммунальные", "Фургоны", "Велосипеды", "Лодки", "Вертолёты",
		"Самолёты", "Служебные", "Экстренные", "Военные", "Коммерческие", "Поезда", "Открытые колёса"
	};

	private static readonly Col Dark = new Col(12, 12, 14);
	private static readonly Col Txt = new Col(238, 236, 230);
	private static readonly Col Mut = new Col(160, 160, 166);
	private static readonly Col Red = new Col(222, 66, 52);
	private static readonly Col Green = new Col(112, 192, 92);

	private static Col Bg, HeadBg, Accent, AccentHi, Card, CardHi, Line;

	private static bool open;
	private static int site;
	private static PlayerState state;
	private static int openedAt;
	private static int pauseBlockUntil;
	private static bool errorLogged;
	private static readonly List<Item> all = new List<Item>();
	private static readonly List<Item> shown = new List<Item>();
	private static readonly SortedSet<int> classes = new SortedSet<int>();
	private static int cat = -1;
	private static string search = "";
	private static float scroll;
	private static int confirmIdx = -1;
	private static int confirmUntil;
	private static string msg;
	private static Col msgCol;
	private static int msgUntil;
	private static bool dirty;
	private static Item pickItem;
	private static readonly List<Dest> dests = new List<Dest>();
	private static float pickScroll;
	private static int pickOpenedAt;
	private static bool arrowHeld;
	private static int arrowNext;
	private static float viewTop = 200f, viewBottom = 1026f, rowH = 286f;
	private static int lastVisible;

	private const int MaxDicts = 14;
	private static readonly Dictionary<string, int> dictReq = new Dictionary<string, int>();
	private static readonly Dictionary<string, int> dictSince = new Dictionary<string, int>();
	private static readonly HashSet<string> dictFailed = new HashSet<string>();
	private static readonly HashSet<string> dictLogged = new HashSet<string>();
	private static readonly HashSet<string> needNow = new HashSet<string>();

	private static float mx, my;
	private static bool click, rmb;
	private static int wheel;
	private static int arrow;

	internal static bool Visible => open;

	internal static void OpenFromSite(int siteId, PlayerState s)
	{
		if (s == null)
		{
			GssiLog.Write("site cars window: no state");
			return;
		}
		if (!WarstockWindow.CloseBrowser())
		{
			GssiLog.Write("site cars window: cannot close browser");
			return;
		}
		Open(siteId, s);
	}

	internal static void Open(int siteId, PlayerState s)
	{
		site = siteId;
		state = s;
		Palette();
		Build();
		cat = -1;
		search = "";
		scroll = 0f;
		confirmIdx = -1;
		msg = null;
		errorLogged = false;
		pickItem = null;
		ReleaseDicts();
		dictFailed.Clear();
		dictLogged.Clear();
		open = true;
		openedAt = Game.GameTime;
		Gfx.Sound("SELECT");
		GssiLog.Write("site cars window: open site " + site + " cars " + all.Count);
	}

	private static void Palette()
	{
		if (site == 10)
		{
			Bg = new Col(14, 14, 16, 252); HeadBg = new Col(26, 26, 30); Accent = new Col(214, 40, 48); AccentHi = new Col(240, 80, 84);
			Card = new Col(26, 26, 30); CardHi = new Col(40, 40, 46); Line = new Col(62, 62, 70);
		}
		else
		{
			Bg = new Col(12, 16, 24, 252); HeadBg = new Col(20, 30, 46); Accent = new Col(46, 140, 220); AccentHi = new Col(90, 176, 244);
			Card = new Col(22, 30, 44); CardHi = new Col(34, 46, 66); Line = new Col(52, 68, 96);
		}
	}

	private static void Build()
	{
		all.Clear();
		classes.Clear();
		int pages = 0, noPrice = 0, noModel = 0, zeroPrice = 0, noPic = 0;
		HashSet<int> seen = new HashSet<int>();
		if (OnlineShopCatalog.Pages.TryGetValue(site, out Dictionary<int, int> map))
		{

			Dictionary<int, string[]> picByIdx = new Dictionary<int, string[]>();
			if (SiteCarsPics.Table.TryGetValue(site, out Dictionary<int, string[]> pt))
			{
				foreach (KeyValuePair<int, int> kv in map)
				{
					if (pt.TryGetValue(kv.Key, out string[] pic) && !picByIdx.ContainsKey(kv.Value)) picByIdx[kv.Value] = pic;
				}
			}
			foreach (KeyValuePair<int, int> kv in map)
			{
				pages++;
				int idx = kv.Value;
				if (!seen.Add(idx)) continue;
				int price = OnlineShopSites.PriceOf(idx);
				if (price < 0 || !OnlineShopCatalog.Models.TryGetValue(idx, out string model)) { noPrice++; continue; }
				Model m = new Model(model);
				if (!m.IsInCdImage || !m.IsVehicle) { noModel++; continue; }
				string name = OnlineShopSites.ModelDisplay(model);
				if (string.IsNullOrEmpty(name) || name == "NULL") name = model;
				int cls = Function.Call<int>(Hash.GET_VEHICLE_CLASS_FROM_NAME, m.Hash);
				if (cls < 0 || cls >= ClassNames.Length) cls = 11;
				if (price == 0) zeroPrice++;
				Item item = new Item { Idx = idx, Model = model, Name = name, Class = cls, Price = price };
				if (picByIdx.TryGetValue(idx, out string[] pp)) { item.Dict = pp[0]; item.Pic = pp[1]; }
				else { item.Aspect = -1f; noPic++; }
				all.Add(item);
				classes.Add(cls);
			}
		}
		all.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
		dirty = true;
		GssiLog.Write("site cars window: site " + site + " pages " + pages + " cars " + all.Count + " (not sold " + noPrice + ", not in game files " + noModel + ", zero price " + zeroPrice + ", no picture in table " + noPic + ")");
	}

	private static void Refilter()
	{
		shown.Clear();
		string q = (search ?? "").Trim().ToLowerInvariant();
		foreach (Item it in all)
		{
			if (cat >= 0 && it.Class != cat) continue;
			if (q.Length > 0 && it.Name.ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) < 0 && it.Model.ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) < 0) continue;
			shown.Add(it);
		}
		dirty = false;
		scroll = 0f;
	}

	internal static void Cleanup()
	{
		if (open) Close();
	}

	private static void Close()
	{
		open = false;
		pickItem = null;
		ReleaseDicts();
		pauseBlockUntil = Game.GameTime + 600;
		GssiLog.Write("site cars window: close site " + site);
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
			Close();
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
				GssiLog.Write("site cars window: error " + ex);
			}
			Close();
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
		bool modal = pickItem != null;
		float pmx = mx, pmy = my;
		bool pclick = click, prmb = rmb;
		int pwheel = wheel;
		int parrow = arrow;
		if (modal)
		{
			mx = my = -10000f;
			click = false;
			rmb = false;
			wheel = 0;
			arrow = 0;
		}
		if (dirty) Refilter();
		float W = Gfx.VW;
		Gfx.Rect(0f, 0f, W, 1080f, Bg);
		DrawCards(W);

		Gfx.Rect(0f, 0f, W, viewTop, Bg);
		Gfx.Rect(0f, viewBottom, W, 1080f - viewBottom, Bg);
		DrawHeader(W);
		DrawSidebar(W);
		DrawSearch(W);
		DrawFooter(W);
		PhotoUpdate();
		if (modal)
		{
			DrawPicker(W, pmx, pmy, pclick, pwheel, parrow);
			if (open && prmb)
			{
				Gfx.Sound("BACK");
				pickItem = null;
				GssiLog.Write("site cars window: garage choice cancelled");
			}
			return;
		}
		if (open && rmb)
		{
			Gfx.Sound("BACK");
			Close();
		}
	}

	private static void ReadInput()
	{
		mx = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 239) * Gfx.VW;
		my = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 240) * 1080f;
		bool live = Game.GameTime - openedAt > 250 && !TextInput.Active;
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
		msgUntil = Game.GameTime + 7000;
		Notification.PostTicker(text, isImportant: true);
	}

	private static string Money(long v) => "$" + v.ToString("N0");
	private static float Margin(float W) => Math.Max(40f, (W - 1680f) / 2f);

	private static void DrawHeader(float W)
	{
		float m = Margin(W);
		Gfx.Rect(0f, 0f, W, 118f, HeadBg);
		Gfx.Rect(0f, 118f, W, 4f, Accent);
		string title = site == 10 ? "LEGENDARY MOTORSPORT" : "SOUTHERN SAN ANDREAS SUPER AUTOS";
		string sub = site == 10 ? "Суперкары, спорткары, классика — весь каталог" : "Машины, мотоциклы, лодки и самолёты — весь каталог";
		Gfx.Rect(m, 26f, 66f, 66f, Accent);
		Gfx.Rect(m + 6f, 32f, 54f, 54f, HeadBg);
		Gfx.Text(site == 10 ? "L" : "S", m + 33f, 30f, 0.95f, Accent, Align.Center, Gfx.FontTitle);
		Gfx.Text(title, m + 86f, 18f, 0.8f, Txt, Align.Left, Gfx.FontTitle);
		Gfx.Text(sub, m + 90f, 74f, 0.34f, Accent, Align.Left);
		float rx = W - m;
		Gfx.Text("Машин в каталоге: " + all.Count, rx, 24f, 0.34f, Mut, Align.Right);
		Gfx.Text("Ваш счёт: " + Money(GssiEconomy.Money), rx, 56f, 0.46f, Txt, Align.Right, Gfx.FontTitle);
	}

	private static void DrawFooter(float W)
	{
		float m = Margin(W);
		Gfx.Rect(0f, 1036f, W, 44f, HeadBg);
		Gfx.Text("Мышь — выбор - колесо и стрелки — прокрутка - «Купить» нажать два раза, затем выбрать гараж - ПКМ — закрыть", m, 1046f, 0.3f, Mut);
		Gfx.Text(OnlineShopSites.SiteTitle(site) + " - GSSI", W - m, 1046f, 0.3f, Line, Align.Right);
		if (msg != null && Game.GameTime < msgUntil)
		{
			Gfx.Rect(0f, 1036f, W, 44f, Dark);
			Gfx.Rect(0f, 1036f, 8f, 44f, msgCol);
			Gfx.Text(Gfx.Fit(msg, W - 2f * m, 0.34f), m, 1044f, 0.34f, Txt);
		}
	}

	private static void DrawSidebar(float W)
	{
		float m = Margin(W);
		float x = m, y = 146f, w = 300f;
		Gfx.Text("КАТЕГОРИИ", x, y, 0.4f, Accent, Align.Left, Gfx.FontTitle);
		y += 46f;
		CatRow(x, ref y, w, -1, "Все машины", all.Count);
		foreach (int c in classes)
		{
			int n = 0;
			foreach (Item it in all) if (it.Class == c) n++;
			CatRow(x, ref y, w, c, ClassNames[c], n);
		}
	}

	private static void CatRow(float x, ref float y, float w, int c, string label, int n)
	{
		float h = 42f;
		bool sel = cat == c;
		bool hov = Hover(x, y, w, h);
		Gfx.Rect(x, y, w, h, sel ? Accent : (hov ? CardHi : Card));
		Gfx.Text(Gfx.Fit(label, w - 90f, 0.32f), x + 14f, y + 8f, 0.32f, sel ? Dark : Txt);
		Gfx.Text(n.ToString(), x + w - 14f, y + 8f, 0.32f, sel ? Dark : Mut, Align.Right);
		if (Clicked(x, y, w, h))
		{
			cat = c;
			dirty = true;
			Gfx.Sound("SELECT");
		}
		y += h + 4f;
	}

	private static float GridX0(float W) => Margin(W) + 324f;

	private static void DrawSearch(float W)
	{
		float m = Margin(W);
		float x0 = GridX0(W);
		float cw = W - m - x0;
		float sy = 138f, sh = 46f;
		float sw = Math.Min(560f, cw - 230f);
		bool shov = Hover(x0, sy, sw, sh);
		Gfx.Rect(x0, sy, sw, sh, shov ? CardHi : Card);
		Gfx.Frame(x0, sy, sw, sh, 2f, Line);
		Gfx.Text(search.Length > 0 ? Gfx.Fit(search, sw - 28f, 0.36f) : "Поиск: нажмите и введите название", x0 + 14f, sy + 9f, 0.36f, search.Length > 0 ? Txt : Mut);
		if (Clicked(x0, sy, sw, sh))
		{
			Gfx.Sound("SELECT");
			TextInput.Ask(search, 30, s => { search = s ?? ""; dirty = true; });
		}
		if (search.Length > 0)
		{
			float bx = x0 + sw + 12f, bw = 150f;
			bool bh = Hover(bx, sy, bw, sh);
			Gfx.Rect(bx, sy, bw, sh, bh ? AccentHi : Accent);
			Gfx.TextMid("Сбросить", bx + bw / 2f, sy + sh / 2f, 0.34f, Dark, Align.Center, Gfx.FontTitle);
			if (Clicked(bx, sy, bw, sh)) { search = ""; dirty = true; Gfx.Sound("SELECT"); }
		}
		Gfx.Text(lastVisible + " / " + shown.Count, x0 + cw, sy + 6f, 0.44f, Txt, Align.Right, Gfx.FontTitle);
	}

	private static void DrawCards(float W)
	{
		float m = Margin(W);
		float x0 = GridX0(W);
		float cw = W - m - x0;
		float top = viewTop, bottom = viewBottom;
		int cols = 4;
		float gap = 16f;
		float w = (cw - (cols - 1) * gap) / cols;
		float h = 270f;
		rowH = h + gap;
		int rows = (shown.Count + cols - 1) / cols;
		float total = rows * rowH;
		float view = bottom - top;
		float maxScroll = Math.Max(0f, total - view);
		if (wheel != 0) scroll -= wheel * rowH * 0.5f;
		if (arrow != 0) scroll += arrow * rowH * 0.5f;
		scroll = Math.Max(0f, Math.Min(maxScroll, scroll));
		Gfx.SetMask(x0, top, cw, view);
		for (int i = 0; i < shown.Count; i++)
		{
			float x = x0 + (i % cols) * (w + gap);
			float y = top + (i / cols) * rowH - scroll;
			if (y + h < top || y > bottom) continue;
			DrawCard(shown[i], x, y, w, h, top, bottom);
		}
		Gfx.ClearMask();
		if (shown.Count == 0)
		{
			Gfx.Text("Ничего не найдено", x0 + 10f, top + 20f, 0.46f, Mut, Align.Left, Gfx.FontTitle);
		}

		int lastRow = Math.Min(rows, (int)Math.Floor((scroll + view + gap) / rowH));
		lastVisible = shown.Count == 0 ? 0 : Math.Min(shown.Count, Math.Max(1, lastRow) * cols);
		if (maxScroll > 0f)
		{
			float bh2 = Math.Max(40f, view * view / total);
			float by = top + (view - bh2) * (scroll / maxScroll);
			Gfx.Rect(x0 + cw + 6f, top, 4f, view, Card);
			Gfx.Rect(x0 + cw + 6f, by, 4f, bh2, Accent);
		}
	}

	private static void DrawCard(Item it, float x, float y, float w, float h, float top, float bottom)
	{
		bool inView = my >= top && my <= bottom;
		bool hov = inView && Hover(x, y, w, h);
		Gfx.Rect(x, y, w, h, hov ? CardHi : Card);
		Gfx.Rect(x, y, w, 3f, hov ? AccentHi : Accent);

		float px = x + 10f, py = y + 12f, pw = w - 20f, ph = 140f;
		Gfx.Rect(px, py, pw, ph, Dark);
		bool visible = y + h > top && y < bottom;
		if (!(visible && DrawPhoto(it, px, py, pw, ph)))
		{
			Gfx.Text(Gfx.Fit(it.Name.ToUpper(), pw - 20f, 0.5f, Gfx.FontTitle), x + w / 2f, py + 38f, 0.5f, Txt, Align.Center, Gfx.FontTitle);
			Gfx.Text(Gfx.Fit(ClassNames[it.Class] + " - " + it.Model, pw - 20f, 0.26f), x + w / 2f, py + 86f, 0.26f, Mut, Align.Center);
		}
		Gfx.Text(Gfx.Fit(it.Name.ToUpper(), w - 24f, 0.34f, Gfx.FontTitle), x + 12f, y + 160f, 0.34f, Txt, Align.Left, Gfx.FontTitle);
		bool afford = GssiEconomy.Money >= it.Price;
		Gfx.Text(Money(it.Price), x + 12f, y + 184f, 0.56f, afford ? Txt : Red, Align.Left, Gfx.FontTitle);
		Gfx.Text(ClassNames[it.Class], x + w - 12f, y + 192f, 0.26f, Mut, Align.Right);
		bool arm = confirmIdx == it.Idx && Game.GameTime < confirmUntil;
		float bx = x + 10f, by = y + h - 52f, bw = w - 20f, bh = 42f;
		bool bhov = inView && Hover(bx, by, bw, bh);
		Col bc = !afford ? new Col(70, 70, 76) : arm ? (bhov ? new Col(120, 200, 100) : Green) : (bhov ? AccentHi : Accent);
		Gfx.Rect(bx, by, bw, bh, bc);
		Gfx.TextMid(arm ? "ПОДТВЕРДИТЬ" : (afford ? "КУПИТЬ" : "НЕ ХВАТАЕТ ДЕНЕГ"), bx + bw / 2f, by + bh / 2f, 0.36f, Dark, Align.Center, Gfx.FontTitle);
		if (inView && Clicked(bx, by, bw, bh)) OnBuyClick(it, arm);
	}

	private static bool DictLoaded(string d) => Function.Call<bool>(Hash.HAS_STREAMED_TEXTURE_DICT_LOADED, d);

	private static bool DrawPhoto(Item it, float x, float y, float w, float h)
	{
		if (it.Dict == null || it.Aspect < 0f || dictFailed.Contains(it.Dict)) return false;
		needNow.Add(it.Dict);
		if (!DictLoaded(it.Dict)) return false;
		if (it.Aspect == 0f)
		{
			Vector3 res = Function.Call<Vector3>(Hash.GET_TEXTURE_RESOLUTION, it.Dict, it.Pic);
			it.Aspect = res.X > 4f && res.Y > 4f ? res.X / res.Y : -1f;
			if (it.Aspect < 0f) return false;
		}
		float iw = w, ih = w / it.Aspect;
		if (ih > h) { ih = h; iw = h * it.Aspect; }
		Gfx.Sprite(it.Dict, it.Pic, x + (w - iw) / 2f, y + (h - ih) / 2f, iw, ih);
		return true;
	}

	private static void PhotoUpdate()
	{
		int now = Game.GameTime;
		foreach (string d in needNow)
		{
			if (dictFailed.Contains(d)) continue;
			if (!dictReq.ContainsKey(d))
			{
				if (dictReq.Count >= MaxDicts) continue;
				Function.Call(Hash.REQUEST_STREAMED_TEXTURE_DICT, d, false);
				dictSince[d] = now;
			}
			dictReq[d] = now;
			if (dictLogged.Contains(d)) continue;
			if (DictLoaded(d)) LogDict(d);
			else if (now - dictSince[d] > 8000)
			{
				dictFailed.Add(d);
				dictLogged.Add(d);
				int n = 0;
				foreach (Item it in all) if (it.Dict == d) { it.Aspect = -1f; n++; }
				GssiLog.Write("site cars window: photos dict " + d + " loaded 0, missing " + n + " (dict not found in game)");
			}
		}
		needNow.Clear();
		List<string> drop = null;
		foreach (KeyValuePair<string, int> kv in dictReq)
		{
			if (now - kv.Value > 1500) (drop ?? (drop = new List<string>())).Add(kv.Key);
		}
		if (drop != null)
		{
			foreach (string d in drop)
			{
				Function.Call(Hash.SET_STREAMED_TEXTURE_DICT_AS_NO_LONGER_NEEDED, d);
				dictReq.Remove(d);
			}
		}
	}

	private static void LogDict(string d)
	{
		dictLogged.Add(d);
		int ok = 0, miss = 0;
		foreach (Item it in all)
		{
			if (it.Dict != d) continue;
			Vector3 res = Function.Call<Vector3>(Hash.GET_TEXTURE_RESOLUTION, d, it.Pic);
			if (res.X > 4f && res.Y > 4f) ok++; else miss++;
		}
		GssiLog.Write("site cars window: photos dict " + d + " loaded " + ok + ", missing " + miss);
	}

	private static void ReleaseDicts()
	{
		foreach (string d in dictReq.Keys) Function.Call(Hash.SET_STREAMED_TEXTURE_DICT_AS_NO_LONGER_NEEDED, d);
		dictReq.Clear();
		dictSince.Clear();
		needNow.Clear();
	}

	private static void OnBuyClick(Item it, bool armed)
	{
		if (!armed)
		{
			confirmIdx = it.Idx;
			confirmUntil = Game.GameTime + 5000;
			Gfx.Sound("SELECT");
			return;
		}
		confirmIdx = -1;
		if (GssiEconomy.Money < it.Price)
		{
			Gfx.Sound("Click_Fail", "WEB_NAVIGATION_SOUNDS_PHONE");
			Say("Не хватает денег: нужно " + Money(it.Price) + ", есть " + Money(GssiEconomy.Money), Red);
			return;
		}

		BuildDests(it);
		pickItem = it;
		pickScroll = 0f;
		pickOpenedAt = Game.GameTime;
		Gfx.Sound("SELECT");
	}

	private static bool RoadModel(Model m) => m.IsCar || m.IsBike || m.IsQuadBike;
	private static bool AirModel(Model m) => m.IsPlane || m.IsHelicopter;

	private static string BusinessSite(string category, int loc)
	{
		try
		{
			PropertyDef def = PropertyRegistry.Find(category);
			if (def != null && def.Sites != null && loc >= 0 && loc < def.Sites.Length) return def.Sites[loc].Name;
		}
		catch { }
		return "№" + (loc + 1);
	}

	private static void BuildDests(Item it)
	{
		dests.Clear();
		PlayerState s = state;
		Model model = new Model(it.Model);
		if (s != null)
		{
			foreach (BusinessState b0 in new List<BusinessState>(s.Businesses.Values))
			{
				BusinessState b = b0;
				if (!b.Owned || b.Location < 0) continue;
				if (b.Category == "ceo_office" && b.Location < 4)
				{
					int loc = b.Location;
					OfficeGarageState g = new OfficeGarageState(s, loc);
					int free = 0, cap = 0;
					for (int mod = 0; mod < 3; mod++)
					{
						if (!g.OwnsModule(mod)) continue;
						cap += 20;
						free += 20 - g.CountOccupied(mod);
					}
					if (cap == 0) continue;
					dests.Add(new Dest
					{
						Name = "Офис: " + OfficeCatalog.Names[loc] + " (гараж)", Free = free, Cap = cap, Accepts = RoadModel,
						Park = v =>
						{
							OfficeGarageState gg = new OfficeGarageState(s, loc);
							for (int mod = 0; mod < 3; mod++)
							{
								int slot = gg.FirstFreeSlot(mod);
								if (slot >= 0 && gg.TryPark(mod, slot, VehicleSnapshot.Capture(v))) return "Машина в гараже офиса " + OfficeCatalog.Names[loc] + " (этаж " + (mod + 1) + ", место " + (slot + 1) + ").";
							}
							return null;
						}
					});
				}
				else if (b.Category == "arcade")
				{
					PropertyDef def = PropertyRegistry.Find("arcade");
					if (def == null || b.Location >= def.Sites.Length || def.Choice(b, 6) != 1 || !ArcadeBridge.HasBasement(s, b)) continue;
					dests.Add(KeyedGarage("Аркада: " + BusinessSite("arcade", b.Location) + " (подвал)", s, 10, i => b.Id + ".garage" + i, null, RoadModel));
				}
				else if (b.Category == "agency" && b.Location < 4)
				{
					dests.Add(KeyedGarage("Агентство: " + BusinessSite("agency", b.Location) + " (гараж)", s, 20, i => b.Id + ".agarage" + i, null, RoadModel));
				}
				else if (b.Category == "auto_shop" && b.Location < 5)
				{
					s.Data.TryGetValue("autoshop.primary", out string prim);
					bool first = string.IsNullOrEmpty(prim) || prim == b.Id;
					string bid = b.Id;
					dests.Add(KeyedGarage("Автомастерская: " + AutoShopWorld.NameFor(b.Location) + " (гараж)", s, 10,
						i => first ? "autoshop.garage" + i : "autoshop." + bid + ".garage" + i,
						() => { if (first && (!s.Data.TryGetValue("autoshop.primary", out string pr) || string.IsNullOrEmpty(pr))) s.Data["autoshop.primary"] = bid; }, RoadModel));
				}
				else if (b.Category == "mc_clubhouse")
				{
					dests.Add(KeyedGarage("Клубхаус байкеров (гараж мотоциклов)", s, 10, i => "clubhouse.bike" + i, null, m => m.IsBike || m.IsQuadBike));
				}
				else if (b.Category == FacilityCatalog.Category)
				{
					dests.Add(KeyedGarage("Объект Судного дня (гараж)", s, 10, i => "facility.garage." + i, null, RoadModel));
				}
				else if (b.Category == "hangar")
				{
					dests.Add(HangarDest(s));
				}
			}
			AddDynasty(dests);
		}

		dests.RemoveAll(d => !d.Street && d.Accepts != null && !d.Accepts(model));

		HashSet<string> names = new HashSet<string>();
		dests.RemoveAll(d => !names.Add(d.Name));

		int hi = dests.FindIndex(d => d.Name.StartsWith("Ангар"));
		if (hi > 0) { Dest hd = dests[hi]; dests.RemoveAt(hi); dests.Insert(0, hd); }
		string road = model.IsHelicopter || model.IsBlimp ? "Вертодром Веспуччи (без гаража)" : model.IsPlane ? "Аэропорт LSIA (без гаража)" : model.IsBoat ? "Марина Пуэрто-дель-Сол (у воды)" : "Рядом на дороге (метка на карте)";
		dests.Add(new Dest { Name = road, Street = true, Free = -1 });
	}

	private static Dest KeyedGarage(string name, PlayerState s, int cap, Func<int, string> key, Action beforeStore, Func<Model, bool> accepts)
	{
		int used = 0;
		for (int i = 0; i < cap; i++) if (s.Data.ContainsKey(key(i))) used++;
		return new Dest
		{
			Name = name, Cap = cap, Free = cap - used, Accepts = accepts,
			Park = v =>
			{
				for (int i = 0; i < cap; i++)
				{
					string k = key(i);
					if (s.Data.ContainsKey(k)) continue;
					beforeStore?.Invoke();
					s.Data[k] = VehicleSnapshot.Capture(v).Serialize();
					return "Машина в гараже: " + name + ", место " + (i + 1) + ".";
				}
				return null;
			}
		};
	}

	private static Dest HangarDest(PlayerState s)
	{
		const int cap = 20;
		List<string> list = ReadAircraft(s);
		return new Dest
		{
			Name = "Ангар (самолёты и вертолёты)", Cap = cap, Free = cap - list.Count, Accepts = AirModel,
			Park = v => ParkInHangar(s, v)
		};
	}

	private const int HangarCap = 20;

	internal static bool HasHangar(PlayerState s)
	{
		if (s == null) return false;
		foreach (BusinessState b in new List<BusinessState>(s.Businesses.Values))
		{
			if (b.Owned && b.Category == "hangar" && b.Location >= 0) return true;
		}
		return false;
	}

	internal static string ParkInHangar(PlayerState s, Vehicle v)
	{
		List<string> l = ReadAircraft(s);
		if (l.Count >= HangarCap) return null;
		l.Add(VehicleSnapshot.Capture(v).Serialize());
		List<string> enc = new List<string>();
		foreach (string item in l) enc.Add(Convert.ToBase64String(Encoding.UTF8.GetBytes(item)));
		s.Data["hangar.aircraft"] = string.Join(",", enc.ToArray());
		return "Самолёт/вертолёт в ангаре, место " + l.Count + ".";
	}

	private static List<string> ReadAircraft(PlayerState s)
	{
		List<string> list = new List<string>();
		try
		{
			if (s.Data.TryGetValue("hangar.aircraft", out string value) && value.Length > 0)
			{
				foreach (string part in value.Split(',')) list.Add(Encoding.UTF8.GetString(Convert.FromBase64String(part)));
			}
		}
		catch { }
		return list;
	}

	private static void AddDynasty(List<Dest> into)
	{
		GSSI.Property.RealEstate re = GSSI.Property.RealEstate.Current;
		if (re == null || !re.Enabled) return;
		foreach (GSSI.Property.OwnedProperty op0 in re.Mine().ToArray())
		{
			GSSI.Property.OwnedProperty op = op0;
			GSSI.Property.PropertyDef pd = GSSI.Property.Catalog.Get(op.Id);
			if (pd == null || pd.GarageSize <= 0) continue;
			int cap = GSSI.Property.Catalog.Garage(pd.GarageSize).Slots.Length;
			HashSet<int> used = new HashSet<int>();
			foreach (GSSI.Property.StoredCar c in op.Cars) if (c.Car != null) used.Add(c.Slot);
			into.Add(new Dest
			{
				Name = "Dynasty 8: " + pd.Name + " (гараж)", Cap = cap, Free = Math.Max(0, cap - used.Count), Accepts = m => m.IsCar || m.IsBike,
				Park = v =>
				{
					HashSet<int> u = new HashSet<int>();
					foreach (GSSI.Property.StoredCar c in op.Cars) if (c.Car != null) u.Add(c.Slot);
					for (int i = 0; i < cap; i++)
					{
						if (u.Contains(i)) continue;
						op.Cars.Add(new GSSI.Property.StoredCar { Slot = i, Car = GSSI.Property.VehicleData.From(v), Out = false });
						re.Save();
						return "Машина в гараже Dynasty 8: " + pd.Name + ", место " + (i + 1) + ".";
					}
					return null;
				}
			});
		}
	}

	private static void DrawPicker(float W, float pmx, float pmy, bool pclick, int pwheel, int parrow)
	{
		Item it = pickItem;
		if (it == null) return;
		Gfx.Rect(0f, 0f, W, 1080f, new Col(0, 0, 0, 190));
		float pw = 920f, rh = 62f;
		float px = (W - pw) / 2f;
		int maxRows = 9;
		int n = dests.Count;
		int vis = Math.Min(n, maxRows);
		float ph = 150f + vis * (rh + 6f) + 56f;
		float py = Math.Max(30f, (1080f - ph) / 2f);
		Gfx.Rect(px, py, pw, ph, Bg);
		Gfx.Frame(px, py, pw, ph, 3f, Accent);
		Gfx.Text("Куда доставить?", px + 26f, py + 16f, 0.6f, Txt, Align.Left, Gfx.FontTitle);
		Gfx.Text(Gfx.Fit(it.Name + " - " + Money(it.Price) + " (деньги спишутся после выбора)", pw - 52f, 0.34f), px + 26f, py + 70f, 0.34f, Mut, Align.Left);
		Gfx.Text(n > maxRows ? ((int)pickScroll + vis) + " / " + n : n + " / " + n, px + pw - 26f, py + 22f, 0.4f, Mut, Align.Right, Gfx.FontTitle);
		int maxStart = Math.Max(0, n - maxRows);
		if (pwheel != 0) pickScroll -= pwheel;
		if (parrow != 0) pickScroll += parrow;
		pickScroll = Math.Max(0f, Math.Min(maxStart, pickScroll));
		int start = (int)pickScroll;
		bool live = Game.GameTime - pickOpenedAt > 250;
		float y = py + 112f;
		for (int i = start; i < start + vis && i < n; i++)
		{
			Dest d = dests[i];
			bool full = !d.Street && d.Free <= 0;
			bool hov = !full && pmx >= px + 20f && pmx <= px + pw - 20f && pmy >= y && pmy <= y + rh;
			Gfx.Rect(px + 20f, y, pw - 40f, rh, full ? new Col(34, 34, 38) : (hov ? CardHi : Card));
			if (!full) Gfx.Rect(px + 20f, y, 5f, rh, hov ? AccentHi : Accent);
			Col nc = full ? new Col(110, 110, 116) : Txt;
			Gfx.Text(Gfx.Fit(d.Name, pw - 330f, 0.38f), px + 40f, y + 8f, 0.38f, nc);
			string info = d.Street ? "без ограничений" : d.Free <= 0 ? "нет мест" : "свободно " + d.Free + " из " + d.Cap;
			Gfx.Text(info, px + pw - 40f, y + 10f, 0.34f, full ? Red : (d.Street ? Mut : Green), Align.Right);
			if (hov && pclick && live)
			{
				pickItem = null;
				Gfx.Sound("SELECT");
				DoBuy(it, d);
				return;
			}
			y += rh + 6f;
		}
		Gfx.Text("Мышь - выбор гаража - колесо и стрелки - прокрутка - ПКМ - отмена (ничего не списывается)", px + 26f, py + ph - 38f, 0.28f, Mut, Align.Left);
	}

	private static void DoBuy(Item it, Dest d)
	{
		if (!ClickGuard.Allow("sitecar:" + site + ":" + it.Idx, 1500)) return;
		if (d.Street)
		{

			string e = OnlineShopSites.TryPurchase(site, it.Idx, null, out string w, out int p);
			if (e != null)
			{
				Gfx.Sound("Click_Fail", "WEB_NAVIGATION_SOUNDS_PHONE");
				Say(StripTags(e), Red);
				GssiLog.Write("site cars window: buy failed " + it.Model + " -> " + d.Name + ": " + StripTags(e));
				return;
			}
			Gfx.Sound("Click_Special", "WEB_NAVIGATION_SOUNDS_PHONE");
			Say("Куплено: " + it.Name + " за " + Money(p) + ". " + StripTags(w), Green);
			GssiLog.Write("site cars window: buy " + it.Model + " -> " + d.Name);
			return;
		}
		int price = it.Price;
		long money = GssiEconomy.Money;
		if (money < price)
		{
			Gfx.Sound("Click_Fail", "WEB_NAVIGATION_SOUNDS_PHONE");
			Say("Не хватает денег: нужно " + Money(price) + ", есть " + Money(money), Red);
			return;
		}
		Model model = new Model(it.Model);
		if (!model.IsInCdImage || !model.IsVehicle || !model.Request(5000))
		{
			Gfx.Sound("Click_Fail", "WEB_NAVIGATION_SOUNDS_PHONE");
			Say("Не удалось загрузить машину, деньги не списаны.", Red);
			GssiLog.Write("site cars window: buy failed " + it.Model + " -> " + d.Name + ": model not loaded");
			return;
		}
		string where = null;
		Vehicle v = null;
		try
		{
			Ped me = Game.Player.Character;
			v = World.CreateVehicle(model, me.Position + me.ForwardVector * 8f + new Vector3(0f, 0f, 1.5f), me.Heading);
			if (v != null && v.Exists())
			{
				v.IsPositionFrozen = true;
				v.Mods.LicensePlate = "GSSI" + new Random().Next(1000, 9999);
				where = d.Park(v);
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("site cars window: park error " + ex);
			where = null;
		}
		finally
		{
			if (v != null && v.Exists()) v.Delete();
			model.MarkAsNoLongerNeeded();
		}
		if (where == null)
		{
			Gfx.Sound("Click_Fail", "WEB_NAVIGATION_SOUNDS_PHONE");
			Say("Не удалось поставить машину в гараж, деньги не списаны.", Red);
			GssiLog.Write("site cars window: buy failed " + it.Model + " -> " + d.Name + ": park failed");
			return;
		}
		GssiEconomy.Money = money - price;
		GssiLedger.Expense("vehicles", price, OnlineShopSites.SiteTitle(site) + ": " + it.Name);
		OnlineShopSites.Save?.Invoke();
		Gfx.Sound("Click_Special", "WEB_NAVIGATION_SOUNDS_PHONE");
		Say("Куплено: " + it.Name + " за " + Money(price) + ". " + where, Green);
		GssiLog.Write("site cars window: buy " + it.Model + " -> " + d.Name + " ($" + price + ")");
	}

	private static string StripTags(string s)
	{
		System.Text.StringBuilder b = new System.Text.StringBuilder();
		for (int i = 0; i < s.Length; i++)
		{
			if (s[i] == '~' && i + 2 < s.Length && s[i + 2] == '~') { i += 2; continue; }
			b.Append(s[i]);
		}
		return b.ToString();
	}
}
