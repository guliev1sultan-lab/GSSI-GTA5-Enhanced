using System;
using System.Collections.Generic;
using GTA.Math;
using GSSI.Core;
using GSSI.Guards;

namespace GSSI.Ui;

public partial class Menu
{
	public PlayerTools Tools;
	private int placeScroll;
	private static readonly Col ToolCol = new Col(120, 200, 255);

	private void DrawPlayer(float slide)
	{
		float x0 = (Gfx.VW - 1400f) / 2f;
		float y0 = 90f + slide;
		Panel(x0, y0, 1400f, 900f);
		if (BackButton(x0 + 34f, y0 + 28f)) return;
		Header(x0 + 94f, y0 + 28f, 1272f, "Игрок", "Телепорт, бессмертие, патроны", Loc.T("hint.back"));
		if (Tools == null) return;
		float top = y0 + 130f, h = y0 + 900f - 34f - top;
		float lx = x0 + 34f, lw = 560f;
		Gfx.Rect(lx, top, lw, h, Theme.Surface);
		Gfx.Rect(lx, top, lw, 4f, ToolCol);
		float cy = top + 26f;
		if (Ui.Button("pl.tp", lx + 22f, cy, lw - 44f, 56f, "Телепорт на метку", BtnStyle.Primary, true, 0.32f))
		{
			Close();
			string msg = Tools.ToWaypoint();
			Toast.Show("Игрок", msg, ToolCol);
		}
		cy += 66f;
		cy += Gfx.ParagraphMax("Быстрая клавиша: Ctrl + Num0 (ноль на цифровом блоке справа) — телепорт на метку в любой момент. Если вы за рулём — вместе с машиной.", lx + 22f, cy, lw - 44f, 0.28f, Theme.Muted, 4) + 24f;
		bool god = Tools.S.God, ammo = Tools.S.Ammo;
		Gfx.TextMid(Gfx.Fit("Бесконечное здоровье", lw - 22f - 64f - 40f, 0.32f), lx + 22f, cy + 15f, 0.32f, Theme.Text);
		if (Ui.Toggle("pl.god", lx + lw - 22f - 64f, cy, 64f, 30f, ref god)) { Tools.S.God = god; Tools.Save(); Toast.Show("Игрок", god ? "Бессмертие включено" : "Бессмертие выключено", ToolCol); }
		cy += 50f;
		Gfx.TextMid(Gfx.Fit("Бесконечные патроны", lw - 22f - 64f - 40f, 0.32f), lx + 22f, cy + 15f, 0.32f, Theme.Text);
		if (Ui.Toggle("pl.ammo", lx + lw - 22f - 64f, cy, 64f, 30f, ref ammo)) { Tools.S.Ammo = ammo; Tools.Save(); Toast.Show("Игрок", ammo ? "Бесконечные патроны включены" : "Патроны как обычно", ToolCol); }
		cy += 50f;
		cy += Gfx.ParagraphMax("Патроны: без перезарядки, обойма не кончается. Переключатели сохраняются между запусками игры.", lx + 22f, cy, lw - 44f, 0.28f, Theme.Muted, 3) + 24f;
		Gfx.ParagraphMax("Душ и умывальник: встаньте в душе и нажмите Ctrl + Num7, у раковины/туалета — Ctrl + Num9. Мод запомнит место, дальше там будет «E — Принять душ / Умыться». Повторное нажатие рядом убирает отметку.", lx + 22f, cy, lw - 44f, 0.28f, Theme.Muted, Math.Max(2, (int)((top + h - 16f - cy) / Gfx.LineAdvance(0.28f))));

		float rx = lx + lw + 20f, rw = 1400f - 68f - lw - 20f;
		Gfx.Rect(rx, top, rw, h, Theme.Surface);
		Gfx.Rect(rx, top, rw, 4f, ToolCol);
		Label("Телепорт к месту", rx + 26f, top + 22f);
		var places = new List<(string name, Vector3 pos)>();
		var az = GssiLife.GssiLifeScript.Instance;
		if (az != null)
		{
			foreach (var b in az.OwnedBusinesses())
			{
				if (GssiLife.GangLink.PositionOf(b.category, b.location, out Vector3 p)) places.Add(("Мой бизнес: " + BizName(b.category), p));
			}
		}
		places.AddRange(PlayerTools.Places);
		float ly = top + 56f;
		int vis = Math.Max(1, (int)((top + h - 20f - ly) / 44f));
		Ui.Scroll(ref placeScroll, places.Count, vis, i => "pl.place." + i, rx + 26f, ly, rw - 52f, vis * 44f);
		for (int i = 0; i < places.Count; i++)
		{
			string id = "pl.place." + i;
			if (i < placeScroll || i >= placeScroll + vis) { Ui.Ghost(id); continue; }
			float py = ly + (i - placeScroll) * 44f;
			var pl = places[i];
			if (Ui.Button(id, rx + 26f, py, rw - 52f, 38f, pl.name, i < places.Count - PlayerTools.Places.Length ? BtnStyle.Primary : BtnStyle.Normal, true, 0.32f))
			{
				Close();
				Tools.Teleport(pl.pos, findGround: true);
				Toast.Show("Игрок", pl.name, ToolCol);
			}
		}
	}
}
