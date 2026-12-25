using System;
using GssiLife;
using GSSI.Core;
using GSSI.Property;

namespace GSSI.Ui;

public partial class Menu
{
	private static readonly Col NetCol = new Col(90, 170, 255);

	private Action pendingOpen;

	private string pendingWhat;

	private void OpenAfterClose(string what, Action act)
	{
		GssiLog.Write("f3 biz: open " + what);
		Close();
		pendingOpen = act;
		pendingWhat = what;
	}

	private void RunPendingOpen()
	{
		if (pendingOpen == null) return;
		Action a = pendingOpen;
		string what = pendingWhat;
		pendingOpen = null;
		pendingWhat = null;
		try { a(); }
		catch (Exception ex) { GssiLog.Write("f3 biz: open " + what + " failed: " + ex.Message); }
	}

	private void DrawInternet(float slide)
	{
		GssiLifeScript azNow = GssiLifeScript.Instance;
		bool liveOk = azNow != null && azNow.StateForMenu != null;
		Action openBrowser = () =>
		{

			MazeBankSite.OpenDynasty8 = () =>
			{
				if (Estate == null || !Estate.Enabled || Estate.Inside) return false;
				Dynasty8Site.Open(Estate);
				return true;
			};
			azNow.OpenInternet();
		};
		Action openMc = () =>
		{
			string err = McFactoryWorld.OpenRoadFromInternet();
			if (err != null) Toast.Show("Бизнесы МК", err, NetCol);
		};
		float PW = Math.Min(Gfx.VW - 80f, 1400f), PH = 980f;
		float x0 = (Gfx.VW - PW) / 2f;
		float y0 = (1080f - PH) / 2f + slide;
		Panel(x0, y0, PW, PH);
		if (BackButton(x0 + 34f, y0 + 28f)) return;
		Header(x0 + 94f, y0 + 28f, PW - 128f, "Интернет", "Все сайты: недвижимость, бизнесы, машины, спецтранспорт", Loc.T("hint.back"));
		GssiLifeScript az = GssiLifeScript.Instance;
		bool azOk = az != null && az.StateForMenu != null;
		bool d8Ok = Estate != null && Estate.Enabled && !Estate.Inside;

		var cards = new (string id, string title, string desc, string btn, bool ok, string why, Action act)[]
		{
			("browser", "Браузер — как в онлайне", "Eyefind, закладки, Мэйз Банк, Dynasty 8 Executive, магазины — всё как в игре", "Открыть браузер", liveOk, "Бизнесы ещё загружаются", openBrowser),
			("mcbiz", "Бизнесы МК (Open Road)", "Как компьютер клубхауса: 20 цехов (мет, трава, кокаин, деньги, документы) — покупка и управление. Нужен клубхаус", "Открыть", liveOk, "Бизнесы ещё загружаются", openMc),
			("mazebank", "Maze Bank Foreclosures", "Настоящий сайт как в онлайне: бункеры, ангары, ночные клубы, клубхаусы, аркады и др.", "Открыть сайт", azOk, "Бизнесы ещё загружаются", () => az.OpenMazeBankSite()),
			("property", "Недвижимость GSSI", "Наша страница с фото: Мэйз Банк, Династия 8 (офисы, склады) и Прикс Люкс (особняки)", "Открыть сайт", azOk, "Бизнесы ещё загружаются", () => az.OpenSite()),
			("dynasty8", "Dynasty 8 — жильё", "Настоящий сайт Dynasty 8: квартиры, дома и гаражи из онлайна", "Открыть сайт", d8Ok, Estate == null || !Estate.Enabled ? "Включите «Недвижимость» в «Дополнительно»" : "Выйдите из дома", () => Dynasty8Site.Open(Estate)),
			("game", "Интернет игры", "Как в телефоне: Legendary Motorsport, Southern SA Super Autos, Elitás, Docktease, Warstock, Ammu-Nation и др.", "Открыть браузер", true, null, () => { string e = GameInternet.Open(); if (e != null) Toast.Show("Интернет", e, NetCol); }),
			("warstock", "Warstock — спецтранспорт", "Спецмашины с доставкой на ваш склад автомобилей", "Открыть", azOk, "Бизнесы ещё загружаются", () => az.OpenWarstock()),
			("moc", "Warstock — MOC", "Мобильный командный центр для бункера: кабина, отсеки, покраска", "Открыть", azOk, "Бизнесы ещё загружаются", () => { if (az.StateForMenu != null) GssiLife.WarstockWindow.Open(GssiLife.WarstockWindow.Page.Moc, az.StateForMenu, az.SaveNow, false); }),
			("terrorbyte", "Warstock — Терробайт", "Терробайт для ночного клуба: покупка и отделка", "Открыть", azOk, "Бизнесы ещё загружаются", () => az.OpenTerrorbyteShop()),
			("kosatka", "Warstock — Kosatka", "Подводная лодка: покупка, вызов, улучшения", "Открыть", azOk, "Бизнесы ещё загружаются", () => az.OpenKosatka()),
			("yacht", "Яхта — на борт", "Катер до своей супер-яхты (покупка — Docktease)", "Открыть", azOk, "Бизнесы ещё загружаются", () => az.GoYacht()),
			("catalog", "Все покупки списком", "Каталог недвижимости и бизнесов меню: офисы, склады, особняки, другие", "Открыть", azOk, "Бизнесы ещё загружаются", () => az.OpenMarketMenu()),
		};

		float top = y0 + 140f;
		float gap = 20f;
		float cw = (PW - 68f - 3f * gap) / 4f;
		int rows = (cards.Length + 3) / 4;
		float ch = (PH - 140f - 70f - gap * (rows - 1)) / rows;
		for (int i = 0; i < cards.Length; i++)
		{
			var c = cards[i];
			float cx = x0 + 34f + (i % 4) * (cw + gap);
			float cy = top + (i / 4) * (ch + gap);
			Gfx.Rect(cx, cy, cw, ch, Theme.Surface);
			Gfx.Rect(cx, cy, cw, 4f, c.ok ? NetCol : Theme.Off);
			float ty = cy + 22f;
			ty += Gfx.ParagraphMax(c.title, cx + 20f, ty, cw - 40f, 0.44f, Theme.Text, 2, 4) + 10f;
			Gfx.ParagraphMax(c.desc, cx + 20f, ty, cw - 40f, 0.28f, Theme.Muted, Math.Max(1, (int)((cy + ch - 100f - ty) / Gfx.LineAdvance(0.28f))));
			if (!c.ok && c.why != null)
			{
				Gfx.Text(Gfx.Fit(c.why, cw - 40f, 0.28f), cx + 20f, cy + ch - 94f, 0.28f, Theme.Accent);
			}
			if (Ui.Button("net." + c.id, cx + 20f, cy + ch - 62f, cw - 40f, 44f, c.btn, BtnStyle.Primary, c.ok, 0.32f))
			{
				Action act = c.act;
				OpenAfterClose("net " + c.id, act);
			}
		}
		Gfx.TextFit("Перед открытием сайта окно F3 закрывается. Выйти с сайта — Backspace / ПКМ.", x0 + PW / 2f, y0 + PH - 46f, PW - 68f, 0.28f, Theme.Dim, Align.Center);
	}
}
