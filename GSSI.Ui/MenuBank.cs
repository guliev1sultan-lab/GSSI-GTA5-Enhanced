using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GssiLife;
using GSSI.Core;

namespace GSSI.Ui;

public partial class Menu
{
	private static readonly Col BankGold = new Col(242, 179, 76);
	private static readonly Col BankGoldDim = new Col(120, 86, 34);
	private static readonly Col BankIn = new Col(86, 214, 128);
	private static readonly Col BankOut = new Col(235, 86, 86);
	private static readonly Col BankNote = new Col(240, 150, 60);

	private int bankTab;
	private int bankFeedFirst;
	private int bankBizFirst;
	private string bankAmount = "";
	private float bankCacheAt = -10f;
	private List<BusinessBank.Op> bankOps = new List<BusinessBank.Op>();

	private static string BankMoney(long v) => "$" + Math.Abs(v).ToString("N0", CultureInfo.InvariantCulture).Replace(',', ' ');

	private static string BankSigned(long v) => (v >= 0 ? "+" : "-") + BankMoney(v);

	private string BankTileDesc()
	{
		try
		{
			if (GssiLifeScript.Instance == null || GssiLifeScript.Instance.StateForMenu == null) return "Счёт империи";
			return "В сейфах: " + BankMoney(BusinessBank.Balance);
		}
		catch { return "Счёт империи"; }
	}

	private static string BankBizName(string key)
	{
		switch (key)
		{
			case "transfer": return "Перевод";
			case "note": return "Банк бизнеса";
			case "mafia": return "Семья (мафия)";
			case "gang": return "Банда";
			case "heists": return "Ограбления";
			case "other": return "Прочее";
		}
		try
		{
			PlayerState st = GssiLifeScript.Instance?.StateForMenu;
			if (st != null && key != null && st.Businesses.TryGetValue(key, out BusinessState b) && !string.IsNullOrEmpty(b.Category) && b.Category != key)
			{
				return BizName(b.Category) + " #" + (b.Location + 1);
			}
		}
		catch { }
		return BizName(key);
	}

	private static Col BankBizColor(string key)
	{
		if (key == "transfer") return BankGold;
		if (key == "note") return BankNote;
		try
		{
			PlayerState st = GssiLifeScript.Instance?.StateForMenu;
			if (st != null && key != null && st.Businesses.TryGetValue(key, out BusinessState b) && !string.IsNullOrEmpty(b.Category)) return BizColor(b.Category);
		}
		catch { }
		return BizColor(key);
	}

	private static long BankParse(string s)
	{
		if (string.IsNullOrWhiteSpace(s)) return 0;
		string t = s.Trim().ToLowerInvariant().Replace("$", "").Replace(" ", "").Replace(" ", "");
		if (t == "всё" || t == "все" || t == "all" || t == "max") return -1;
		double mul = 1;
		if (t.EndsWith("кк") || t.EndsWith("м") || t.EndsWith("m")) { mul = 1000000; t = t.TrimEnd('к', 'м', 'm'); }
		else if (t.EndsWith("к") || t.EndsWith("k")) { mul = 1000; t = t.TrimEnd('к', 'k'); }
		t = t.Replace(',', '.');
		if (mul == 1) t = t.Replace(".", "");
		if (!double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) || v <= 0) return 0;
		return (long)Math.Min(2000000000d, Math.Round(v * mul));
	}

	private bool BankButton(string id, float x, float y, float w, float h, string label, bool gold, bool enabled = true, float scale = 0.32f)
	{
		bool hov = enabled && Ui.Reg(id, x, y, w, h);
		float t = Ui.Anim(id, (enabled && (Ui.Focused(id) || hov)) ? 1f : 0f);
		if (gold)
		{
			Gfx.Rect(x, y, w, h, enabled ? Col.Lerp(BankGoldDim, BankGold, 0.55f + 0.45f * t) : Theme.Off);
			Gfx.TextMid(Gfx.Fit(label, w - 14f, scale), x + w / 2f, y + h / 2f, scale, enabled ? new Col(20, 16, 8) : Theme.Dim, Align.Center, 4);
		}
		else
		{
			Gfx.Rect(x, y, w, h, Col.Lerp(Theme.Surface, Theme.SurfaceHi, t));
			Gfx.Frame(x, y, w, h, 1f, Col.Lerp(Theme.Border, BankGold, t));
			Gfx.TextMid(Gfx.Fit(label, w - 14f, scale), x + w / 2f, y + h / 2f, scale, enabled ? Theme.Text : Theme.Dim, Align.Center);
		}
		if (enabled && Ui.Activated(id, hov))
		{
			Gfx.Sound("SELECT");
			return true;
		}
		return false;
	}

	private static void BankCard(float x, float y, float w, float h, Col accent)
	{
		Gfx.Rect(x, y, w, h, Theme.Surface);
		Gfx.Rect(x, y, 4f, h, accent);
	}

	private void DrawBank(float slide)
	{
		GssiLifeScript az = GssiLifeScript.Instance;
		float PW = Math.Min(Gfx.VW - 80f, 1600f), PH = 980f;
		float x0 = (Gfx.VW - PW) / 2f;
		float y0 = (1080f - PH) / 2f + slide;
		Panel(x0, y0, PW, PH);
		Gfx.Rect(x0, y0, PW, 3f, BankGold);
		if (BackButton(x0 + 34f, y0 + 28f)) return;

		float hx = x0 + 94f, hy = y0 + 28f;
		Gfx.Rect(hx, hy, 4f, 84f, BankGold);
		Gfx.Text("Банк бизнеса", hx + 22f, hy - 6f, 0.82f, Theme.Text, Align.Left, 4);
		Gfx.Text("ЖУРНАЛ СЕЙФОВ: 70% В СЕЙФ БИЗНЕСА, 30% В СЕЙФ CEO · ДИВИДЕНДЫ РАЗ В 7 ДНЕЙ", hx + 24f, hy + 58f, 0.28f, Theme.Muted);
		PadHint(Loc.T("hint.back"), x0 + PW - 34f, hy + 12f);
		if (az == null || az.StateForMenu == null)
		{
			Gfx.Text("Бизнесы ещё загружаются...", x0 + PW / 2f, y0 + PH / 2f, 0.5f, Theme.Muted, Align.Center);
			return;
		}
		if (Ui.Time - bankCacheAt > 0.5f || Ui.Time < bankCacheAt)
		{
			bankCacheAt = Ui.Time;
			try { bankOps = BusinessBank.Ops(); } catch { bankOps = new List<BusinessBank.Op>(); }
		}
		int day = BusinessBank.DayNo;
		long bal = BusinessBank.Balance;
		long personal = GTA.Game.Player.Money;
		var today = bankOps.Where(o => o.Day == day).ToList();
		long tIn = today.Where(o => o.To == 'B' && o.Amount > 0).Sum(o => o.Amount);
		long tOut = today.Where(o => o.To == 'B' && o.Amount < 0).Sum(o => -o.Amount);
		long tCash = today.Where(o => o.To == 'P' && o.Amount > 0).Sum(o => o.Amount);

		float top = y0 + 140f;
		float LW = 520f;
		float lx = x0 + 34f;

		BankCard(lx, top, LW, 156f, BankGold);
		Gfx.Text("ВСЕГО В СЕЙФАХ", lx + 24f, top + 16f, 0.28f, BankGold);
		Gfx.Text(BankMoney(bal), lx + 24f, top + 40f, 1.05f, Theme.Text, Align.Left, 4);
		Gfx.Text("Сегодня: ", lx + 24f, top + 118f, 0.28f, Theme.Muted);
		float sx = lx + 24f + Gfx.TextWidth("Сегодня: ", 0.28f);
		Gfx.Text("+" + BankMoney(tIn), sx, top + 118f, 0.28f, BankIn);
		sx += Gfx.TextWidth("+" + BankMoney(tIn), 0.28f) + 14f;
		Gfx.Text("-" + BankMoney(tOut), sx, top + 118f, 0.28f, BankOut);

		float py = top + 170f;
		BankCard(lx, py, LW, 126f, Theme.Muted);
		Gfx.Text("ЛИЧНЫЕ ДЕНЬГИ · ФРАНКЛИН", lx + 24f, py + 16f, 0.28f, Theme.Muted);
		Gfx.Text(BankMoney(personal), lx + 24f, py + 40f, 0.86f, Theme.Text, Align.Left, 4);
		Gfx.Text("В сейфе CEO: " + BankMoney(BusinessBank.CeoSafe) + " · дивиденды через " + BusinessBank.DividendIn + " дн.", lx + 24f, py + 98f, 0.28f, Theme.Dim);

		float ty = py + 140f;
		BankCard(lx, ty, LW, 318f, BankGoldDim);
		Gfx.Text("ПЕРЕВОД", lx + 24f, ty + 14f, 0.28f, BankGold);
		string amt = bankAmount;
		Ui.TextField("bank.amount", lx + 24f, ty + 44f, LW - 48f, 50f, ref amt, "Сумма: 250000, 250к, 1,5м или «всё»", true);
		bankAmount = amt;
		string[] quick = { "10к", "100к", "1М", "Всё" };
		float qw = (LW - 48f - 3f * 10f) / 4f;
		for (int i = 0; i < quick.Length; i++)
		{
			if (BankButton("bank.q" + i, lx + 24f + i * (qw + 10f), ty + 106f, qw, 42f, quick[i], gold: false))
			{
				bankAmount = i == 0 ? "10 000" : i == 1 ? "100 000" : i == 2 ? "1 000 000" : "всё";
				Ui.EditingId = null;
			}
		}
		long want = BankParse(bankAmount);
		bool okOut = want != 0 && bal > 0;
		bool okIn = want != 0 && personal > 0;
		if (BankButton("bank.out", lx + 24f, ty + 162f, LW - 48f, 50f, "Снять на личный (сначала сейф CEO)", gold: true, okOut, 0.42f))
		{
			if (ClickGuard.Allow("bank|out"))
			{
				long moved = BusinessBank.ToPersonal(want < 0 ? bal : want);
				Toast.Show("Банк бизнеса", moved > 0 ? "На личный: " + BankMoney(moved) : "Нечего переводить", BankGold);
				bankCacheAt = -10f;
			}
		}
		if (BankButton("bank.in", lx + 24f, ty + 222f, LW - 48f, 50f, "Вложить с личного в сейф CEO", gold: false, okIn, 0.32f))
		{
			if (ClickGuard.Allow("bank|in"))
			{
				long moved = BusinessBank.ToBusiness(want < 0 ? personal : want);
				Toast.Show("Банк бизнеса", moved > 0 ? "В сейф CEO: " + BankMoney(moved) : "Нет личных денег", BankGold);
				bankCacheAt = -10f;
			}
		}
		Gfx.Text("«Всё» — все сейфы (или все личные при вложении).", lx + 24f, ty + 284f, 0.28f, Theme.Dim);

		float sy = ty + 332f;
		float sh = y0 + PH - 34f - sy;
		BankCard(lx, sy, LW, sh, Theme.Border);
		var sess = bankOps.Where(o => o.To == 'B' && o.Time >= BusinessBank.SessionStart).ToList();
		long sIn = sess.Where(o => o.Amount > 0).Sum(o => o.Amount), sOut = sess.Where(o => o.Amount < 0).Sum(o => -o.Amount);
		Gfx.Text("ЭТОТ СЕАНС ИГРЫ · С " + BusinessBank.SessionStart.ToString("HH:mm", CultureInfo.InvariantCulture), lx + 24f, sy + 14f, 0.28f, Theme.Muted);
		Gfx.Text("+" + BankMoney(sIn), lx + 24f, sy + 42f, 0.42f, BankIn, Align.Left, 4);
		Gfx.Text("-" + BankMoney(sOut), lx + 24f + (LW - 48f) / 3f, sy + 42f, 0.42f, BankOut, Align.Left, 4);
		Gfx.Text("= " + BankSigned(sIn - sOut), lx + LW - 24f, sy + 42f, 0.42f, sIn - sOut >= 0 ? BankGold : BankOut, Align.Right, 4);

		float rx = lx + LW + 24f;
		float rw = x0 + PW - 34f - rx;
		string[] tabs = { "Сегодня", "7 дней", "По бизнесам" };
		for (int i = 0; i < tabs.Length; i++)
		{
			float bx = rx + i * 186f;
			bool on = bankTab == i;
			if (BankButton("bank.tab" + i, bx, top, 176f, 44f, tabs[i], gold: on, true, 0.32f) && !on)
			{
				bankTab = i;
				bankFeedFirst = 0;
				bankBizFirst = 0;
			}
		}
		string dayLabel = "ИГРОВОЙ ДЕНЬ #" + day + " · день = 48 мин";
		if (3f * 186f - 10f + Gfx.TextWidth(dayLabel, 0.28f) + 16f <= rw)
			Gfx.Text(dayLabel, rx + rw, top + 12f, 0.28f, Theme.Dim, Align.Right);
		else
			Gfx.TextFit(dayLabel, rx, top + 46f, rw, 0.28f, Theme.Dim);
		float cy = top + 60f;
		float ch = y0 + PH - 34f - cy;
		if (bankTab == 0) DrawBankToday(rx, cy, rw, ch, today, tIn, tOut);
		else if (bankTab == 1) DrawBankWeek(rx, cy, rw, ch);
		else DrawBankByBiz(rx, cy, rw, ch, today);
	}

	private void DrawBankToday(float x, float y, float w, float h, List<BusinessBank.Op> today, long tIn, long tOut)
	{

		float bw = (w - 2f * 16f) / 3f;
		(string l, long v, Col c)[] boxes = { ("ДОХОДЫ ЗА ДЕНЬ", tIn, BankIn), ("РАСХОДЫ ЗА ДЕНЬ", -tOut, BankOut), ("ИТОГ ДНЯ", tIn - tOut, tIn - tOut >= 0 ? BankGold : BankOut) };
		for (int i = 0; i < 3; i++)
		{
			float bx = x + i * (bw + 16f);
			BankCard(bx, y, bw, 104f, boxes[i].c);
			Gfx.Text(boxes[i].l, bx + 20f, y + 14f, 0.28f, Theme.Muted);
			string big = i == 2 ? BankSigned(boxes[i].v) : (i == 0 ? "+" : "-") + BankMoney(boxes[i].v);
			float bigScale = 0.72f;
			while (bigScale > 0.36f && Gfx.TextWidth(big, bigScale, 4) > bw - 40f) bigScale -= 0.04f;
			Gfx.Text(Gfx.Fit(big, bw - 40f, bigScale, 4), bx + 20f, y + 40f + (0.72f - bigScale) * 20f, bigScale, boxes[i].c, Align.Left, 4);
		}
		float fy = y + 120f;
		float fh = h - 120f;
		float aw = 330f;
		float fw = w - aw - 36f;

		Gfx.Rect(x, fy, fw, fh, Theme.Surface.WithAlpha(150));
		Gfx.Text("ЛЕНТА ОПЕРАЦИЙ · КОЛЕСО — ПРОКРУТКА", x + 16f, fy + 10f, 0.28f, Theme.Muted);
		float rowsY = fy + 40f;
		float rowH = 44f;
		int visible = Math.Max(1, (int)((fh - 48f) / rowH));
		Ui.Scroll(ref bankFeedFirst, today.Count, visible, i => "bank.feed." + i, x, rowsY, fw - 8f, visible * rowH);
		if (today.Count == 0)
		{
			Gfx.Text("Сегодня операций ещё не было.", x + fw / 2f, rowsY + 60f, 0.32f, Theme.Dim, Align.Center);
		}
		for (int k = 0; k < visible && bankFeedFirst + k < today.Count; k++)
		{
			BusinessBank.Op o = today[bankFeedFirst + k];
			float ry = rowsY + k * rowH;
			if (k % 2 == 0) Gfx.Rect(x + 6f, ry, fw - 20f, rowH - 4f, Theme.SurfaceHi.WithAlpha(90));
			Gfx.TextMid(o.Clock, x + 16f, ry + rowH / 2f - 2f, 0.28f, Theme.Dim);
			Col bc = BankBizColor(o.Biz);
			Gfx.Rect(x + 82f, ry + 12f, 6f, rowH - 28f, bc);
			Gfx.TextMid(Gfx.Fit(BankBizName(o.Biz), 190f, 0.28f), x + 96f, ry + 13f, 0.28f, Theme.Text);
			string art = BusinessBank.Article(o.Text, o.Amount, o.To);
			Gfx.TextMid(Gfx.Fit(art, 190f, 0.28f), x + 96f, ry + 30f, 0.28f, Theme.Muted);
			string tag = o.To == 'P' ? (o.Amount >= 0 ? "  [на личный счёт]" : "  [с личного]") : "";
			Gfx.TextMid(Gfx.Fit(StripId(o.Text) + tag, fw - 300f - 190f, 0.28f), x + 300f, ry + rowH / 2f - 2f, 0.28f, o.To == 'P' ? Theme.Muted : Theme.Text);
			Col ac = o.To == 'N' ? BankNote : o.To == 'T' ? BankGold : o.Amount >= 0 ? BankIn : BankOut;
			if (o.To == 'P') ac = ac.WithAlpha(150);
			Gfx.TextMid(BankSigned(o.Amount), x + fw - 22f, ry + rowH / 2f - 2f, 0.32f, ac, Align.Right, 4);
		}

		float axp = x + fw + 36f;
		Gfx.Rect(axp, fy, aw, fh, Theme.Surface.WithAlpha(150));
		Gfx.Text("ПО СТАТЬЯМ ЗА ДЕНЬ", axp + 16f, fy + 10f, 0.28f, Theme.Muted);
		var arts = today.Where(o => o.To == 'B' || o.To == 'P').GroupBy(o => BusinessBank.Article(o.Text, o.Amount, o.To) + (o.To == 'P' ? " ·лично" : ""))
			.Select(g => (name: g.Key, sum: g.Sum(o => o.Amount))).OrderByDescending(a => Math.Abs(a.sum)).ToList();
		float ay = fy + 44f;
		long maxA = Math.Max(1, arts.Count == 0 ? 1 : arts.Max(a => Math.Abs(a.sum)));
		foreach (var a in arts)
		{
			if (ay > fy + fh - 52f) break;
			Gfx.Text(Gfx.Fit(a.name, aw - 32f, 0.28f), axp + 16f, ay, 0.28f, Theme.Text);
			Gfx.Text(BankSigned(a.sum), axp + aw - 16f, ay, 0.28f, a.sum >= 0 ? BankIn : BankOut, Align.Right);
			float bwid = (aw - 32f) * (float)Math.Abs(a.sum) / maxA;
			Gfx.Rect(axp + 16f, ay + 30f, aw - 32f, 6f, Theme.SurfaceHi);
			Gfx.Rect(axp + 16f, ay + 30f, Math.Max(2f, bwid), 6f, a.sum >= 0 ? BankIn : BankOut);
			ay += 52f;
		}
		if (arts.Count == 0) Gfx.Text("—", axp + 16f, ay, 0.32f, Theme.Dim);
	}

	private static string StripId(string t)
	{
		if (t != null && t.StartsWith("[") && t.IndexOf("] ", StringComparison.Ordinal) > 0) return t.Substring(t.IndexOf("] ", StringComparison.Ordinal) + 2);
		return t ?? "";
	}

	private void DrawBankWeek(float x, float y, float w, float h)
	{
		var days = BusinessBank.Days(7);
		Gfx.Rect(x, y, w, h, Theme.Surface.WithAlpha(150));
		Gfx.Text("7 ИГРОВЫХ ДНЕЙ · ЗЕЛЁНЫЙ — ДОХОДЫ, КРАСНЫЙ — РАСХОДЫ (СЧЁТ БИЗНЕСА)", x + 20f, y + 12f, 0.28f, Theme.Muted);
		float gy = y + 60f, gh = 380f;
		long max = 1;
		foreach (var d in days) max = Math.Max(max, Math.Max(d.inc, d.outc));

		for (int i = 0; i <= 4; i++)
		{
			float ly = gy + gh - gh * i / 4f;
			Gfx.Rect(x + 90f, ly, w - 120f, 1f, Theme.Border.WithAlpha(120));
			Gfx.Text(BankMoney(max * i / 4), x + 80f, ly - 12f, 0.28f, Theme.Dim, Align.Right);
		}
		int n = Math.Max(1, days.Count);
		float gw = (w - 130f) / 7f;
		for (int i = 0; i < days.Count; i++)
		{
			var d = days[i];
			float gx = x + 100f + i * gw;
			float bwid = Math.Min(44f, (gw - 30f) / 2f);
			float hi = gh * d.inc / max, ho = gh * d.outc / max;
			Gfx.Rect(gx + gw / 2f - bwid - 3f, gy + gh - hi, bwid, Math.Max(1f, hi), BankIn);
			Gfx.Rect(gx + gw / 2f + 3f, gy + gh - ho, bwid, Math.Max(1f, ho), BankOut);
			long net = d.inc - d.outc;
			Gfx.Text(BankSigned(net), gx + gw / 2f, gy + gh - Math.Max(hi, ho) - 30f, 0.28f, net >= 0 ? BankGold : BankOut, Align.Center);
			bool isToday = d.day == BusinessBank.DayNo;
			Gfx.Text(isToday ? "сегодня" : "день " + d.day, gx + gw / 2f, gy + gh + 10f, 0.28f, isToday ? BankGold : Theme.Muted, Align.Center);
		}

		float ty = gy + gh + 60f;
		Gfx.Text("ДЕНЬ", x + 24f, ty, 0.28f, Theme.Muted);
		Gfx.Text("ДОХОДЫ", x + w * 0.45f, ty, 0.28f, Theme.Muted, Align.Right);
		Gfx.Text("РАСХОДЫ", x + w * 0.70f, ty, 0.28f, Theme.Muted, Align.Right);
		Gfx.Text("ИТОГ", x + w - 24f, ty, 0.28f, Theme.Muted, Align.Right);
		float row = ty + 32f;
		float rh = Math.Min(36f, (y + h - row - 10f) / 7f);
		long sumIn = 0, sumOut = 0;
		for (int i = days.Count - 1; i >= 0; i--)
		{
			var d = days[i];
			sumIn += d.inc; sumOut += d.outc;
			bool isToday = d.day == BusinessBank.DayNo;
			Gfx.Text(isToday ? "Сегодня (#" + d.day + ")" : "День #" + d.day, x + 24f, row, 0.28f, isToday ? BankGold : Theme.Text);
			Gfx.Text("+" + BankMoney(d.inc), x + w * 0.45f, row, 0.28f, BankIn, Align.Right);
			Gfx.Text("-" + BankMoney(d.outc), x + w * 0.70f, row, 0.28f, BankOut, Align.Right);
			Gfx.Text(BankSigned(d.inc - d.outc), x + w - 24f, row, 0.28f, d.inc - d.outc >= 0 ? BankGold : BankOut, Align.Right);
			row += rh;
		}
		if (row < y + h - 30f)
		{
			Gfx.Rect(x + 20f, row + 2f, w - 40f, 1f, Theme.Border);
			Gfx.Text("За 7 дней", x + 24f, row + 8f, 0.32f, Theme.Text, Align.Left, 4);
			Gfx.Text(BankSigned(sumIn - sumOut), x + w - 24f, row + 8f, 0.32f, sumIn - sumOut >= 0 ? BankGold : BankOut, Align.Right, 4);
		}
	}

	private void DrawBankByBiz(float x, float y, float w, float h, List<BusinessBank.Op> today)
	{
		Gfx.Rect(x, y, w, h, Theme.Surface.WithAlpha(150));
		PlayerState st = GssiLifeScript.Instance?.StateForMenu;
		var keys = new List<string>();
		if (st != null)
		{
			foreach (BusinessState b in st.Businesses.Values.Where(b => b.Owned).OrderBy(b => BizName(b.Category)))
			{
				string k = GssiLedger.KeyOf(b);
				if (k != null && !keys.Contains(k)) keys.Add(k);
			}
		}
		foreach (var sf in BusinessBank.Safes(true))
		{
			if (!keys.Contains(sf.Key)) keys.Add(sf.Key);
		}
		foreach (var o in today)
		{
			if (o.Biz == "transfer" || o.Biz == "note" || keys.Contains(o.Biz)) continue;
			keys.Add(o.Biz);
		}
		var rows = keys.Select(k =>
		{
			var ops = today.Where(o => o.Biz == k && (o.To == 'B' || o.To == 'P')).ToList();
			long inc = ops.Where(o => o.Amount > 0).Sum(o => o.Amount);
			long outc = ops.Where(o => o.Amount < 0).Sum(o => -o.Amount);
			return (key: k, inc, outc, allIn: GssiLedger.TotalIn(k), allOut: GssiLedger.TotalOut(k));
		}).OrderByDescending(r => r.inc - r.outc).ToList();
		float c1 = x + 24f, c2 = x + w * 0.46f, c3 = x + w * 0.60f, c4 = x + w * 0.74f, c5 = x + w - 24f;
		Gfx.Text("БИЗНЕС", c1, y + 14f, 0.28f, Theme.Muted);
		Gfx.Text("ДОХОД ДНЯ", c2, y + 14f, 0.28f, Theme.Muted, Align.Right);
		Gfx.Text("РАСХОД ДНЯ", c3, y + 14f, 0.28f, Theme.Muted, Align.Right);
		Gfx.Text("ИТОГ ДНЯ", c4, y + 14f, 0.28f, Theme.Muted, Align.Right);
		Gfx.Text("В СЕЙФЕ · ВСЕГО ДОХОДА", c5, y + 14f, 0.28f, Theme.Muted, Align.Right);
		float ry0 = y + 46f, rh = 52f;
		int visible = Math.Max(1, (int)((h - 56f) / rh));
		Ui.Scroll(ref bankBizFirst, rows.Count, visible, i => "bank.biz." + i, x, ry0, w - 8f, visible * rh);
		if (rows.Count == 0) Gfx.Text("Бизнесов пока нет.", x + w / 2f, ry0 + 60f, 0.32f, Theme.Dim, Align.Center);
		long maxAbs = Math.Max(1, rows.Count == 0 ? 1 : rows.Max(r => Math.Max(r.inc, r.outc)));
		for (int k = 0; k < visible && bankBizFirst + k < rows.Count; k++)
		{
			var r = rows[bankBizFirst + k];
			float ry = ry0 + k * rh;
			if (k % 2 == 0) Gfx.Rect(x + 6f, ry, w - 20f, rh - 4f, Theme.SurfaceHi.WithAlpha(90));
			Gfx.Rect(c1, ry + 10f, 6f, rh - 24f, BankBizColor(r.key));
			Gfx.Text(Gfx.Fit(BankBizName(r.key), c2 - c1 - 180f, 0.32f), c1 + 16f, ry + 6f, 0.32f, Theme.Text);

			float bw = c2 - c1 - 200f;
			Gfx.Rect(c1 + 16f, ry + 36f, Math.Max(1f, bw * r.inc / maxAbs), 4f, BankIn);
			Gfx.Rect(c1 + 16f, ry + 41f, Math.Max(1f, bw * r.outc / maxAbs), 4f, BankOut);
			Gfx.Text("+" + BankMoney(r.inc), c2, ry + 12f, 0.28f, BankIn, Align.Right);
			Gfx.Text("-" + BankMoney(r.outc), c3, ry + 12f, 0.28f, BankOut, Align.Right);
			Gfx.Text(BankSigned(r.inc - r.outc), c4, ry + 10f, 0.32f, r.inc - r.outc >= 0 ? BankGold : BankOut, Align.Right, 4);
			Gfx.Text(BankMoney(BusinessBank.SafeOf(r.key)) + " · +" + BankMoney(r.allIn), c5, ry + 12f, 0.28f, Theme.Muted, Align.Right);
		}
	}
}
