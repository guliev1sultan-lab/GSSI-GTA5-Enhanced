using System;
using System.Collections.Generic;
using System.Linq;
using GSSI.Core;
using GSSI.Gangs;
using GSSI.Guards;

namespace GSSI.Ui;

public partial class Menu
{
	public Guards.Guards GuardsFeature;

	private int guardTab;
	private string guardQuery = "";
	private string guardLastQuery = "";
	private int guardListScroll;
	private string guardHover;
	private float guardHoverSince;

	private static readonly Col GuardCol = new Col(70, 140, 255);

	private static string GL(string ru, string en) => GSSI.Guards.Guards.L(ru, en);

	private void GuardToast(string msg)
	{
		if (!string.IsNullOrEmpty(msg)) Toast.Show(GL("Охрана", "Guards"), msg, GuardCol);
	}

	private void DrawGuards(float slide)
	{
		Guards.Guards G = GuardsFeature;
		float x0 = (Gfx.VW - 1400f) / 2f;
		float y0 = 90f + slide;
		Panel(x0, y0, 1400f, 900f);
		if (BackButton(x0 + 34f, y0 + 28f)) return;
		Header(x0 + 94f, y0 + 28f, 1272f, GL("Охрана", "Bodyguards"), GL("Наём, машины, внешний вид и команды", "Hire, cars, looks and orders"), Loc.T("hint.back"));
		if (G == null) return;
		float top = y0 + 130f;
		float h = y0 + 900f - 34f - top;
		GuardsLeft(G, x0 + 34f, top, 520f, h);
		GuardsRight(G, x0 + 34f + 540f, top, 792f, h);
	}

	private bool GuardSlider(string id, string label, string value, float x, ref float cy, float w, ref int v, int min, int max)
	{
		Label(label, x, cy);
		Gfx.Text(value, x + w, cy - 4f, 0.32f, Theme.Text, Align.Right);
		cy += 28f;
		bool ch = Ui.Slider(id, x, cy, w, 26f, ref v, min, max, GuardCol);
		cy += 40f;
		return ch;
	}

	private void GuardsLeft(Guards.Guards G, float x, float y, float w, float h)
	{
		GuardsFile S = G.S;
		Gfx.Rect(x, y, w, h, Theme.Surface);
		Gfx.Rect(x, y, w, 4f, GuardCol);
		float cy = y + 22f;
		float lx = x + 22f, lw = w - 44f;
		int v = S.Count;
		if (GuardSlider("gd.count", GL("Личная охрана (пешком рядом)", "Personal guards (on foot)"), $"{G.PersonalAlive} / {S.Count}", lx, ref cy, lw, ref v, 0, 6)) { S.Count = v; G.Save(); }
		v = S.ConvoyCars;
		if (GuardSlider("gd.cars", GL("Машин в колонне", "Convoy cars"), $"{G.CarCount} / {S.ConvoyCars}", lx, ref cy, lw, ref v, 0, 6)) { S.ConvoyCars = v; G.Save(); }
		v = S.PerCar;
		if (GuardSlider("gd.percar", GL("Охранников в каждой машине (с водителем)", "Guards per car (incl. driver)"), $"{S.PerCar}", lx, ref cy, lw, ref v, 1, 4)) { S.PerCar = v; G.Save(); }
		int cost = G.MissingCost();
		string hireLabel = cost > 0 ? GL($"Нанять / вызвать колонну  —  ${cost}", $"Hire / call convoy  —  ${cost}") : GL("Нанять / вызвать колонну", "Hire / call convoy");
		if (Ui.Button("gd.hire", lx, cy, lw, 44f, hireLabel, BtnStyle.Primary, true, 0.32f)) GuardToast(G.Hire());
		cy += 52f;
		float bw = (lw - 10f) / 2f;
		if (Ui.Button("gd.dismiss", lx, cy, bw, 38f, GL("Отпустить всех", "Dismiss all"), BtnStyle.Danger, G.Alive > 0 || G.CarCount > 0, 0.28f)) GuardToast(G.DismissAll());
		if (Ui.Button("gd.convoyaway", lx + bw + 10f, cy, bw, 38f, GL("Отпустить колонну", "Dismiss convoy"), BtnStyle.Normal, G.CarCount > 0, 0.28f)) GuardToast(G.DismissConvoy());
		cy += 46f;
		if (Ui.Button("gd.reset", lx, cy, lw, 38f, GL("Сброс — охрана и машины ко мне", "Reset — everyone to me"), BtnStyle.Normal, G.Alive > 0 || G.CarCount > 0, 0.28f)) GuardToast(G.Reset());
		cy += 52f;

		Label(GL("Тип охраны", "Guard type"), lx, cy);
		cy += 28f;
		var pr = G.CurPreset;
		int d = Ui.Selector("gd.preset", lx, cy, lw, 40f, Loc.IsRussian ? pr.Ru : pr.En);
		if (d != 0) { S.Preset = (S.Preset + d + Guards.Guards.Presets.Length) % Guards.Guards.Presets.Length; G.Save(); }
		cy += 46f;
		pr = G.CurPreset;
		Gfx.TextFit(GL($"Здоровье {pr.Health + S.HealthBonus}  ·  ${(S.Paid ? pr.Price : 0)} за человека", $"Health {pr.Health + S.HealthBonus}  ·  ${(S.Paid ? pr.Price : 0)} each"), lx, cy, lw, 0.28f, Theme.Muted);
		cy += 34f;

		Label(GL("Состав", "Roster"), lx, cy);
		cy += 26f;
		var roster = G.Roster();
		if (roster.Count == 0) Gfx.TextFit(GL("Охрана не нанята", "No guards hired"), lx, cy, lw, 0.28f, Theme.Dim);
		int rows = Math.Max(1, (int)((y + h - 12f - cy) / 28f));
		for (int i = 0; i < roster.Count && i < rows; i++)
		{
			var r = roster[i];
			float ry = cy + i * 28f;
			Gfx.Rect(lx, ry, lw, 24f, Theme.Panel.WithAlpha(120));
			Gfx.TextMid(r.name, lx + 12f, ry + 12f, 0.28f, Theme.Text);
			Col hc = r.hp > 60 ? new Col(90, 200, 110) : r.hp > 30 ? new Col(242, 197, 17) : Theme.Accent;
			Gfx.TextMid(r.hp + "%", lx + 170f, ry + 12f, 0.28f, hc);
			Gfx.TextMid(r.state, lx + lw - 12f, ry + 12f, 0.28f, Theme.Muted, Align.Right);
		}
		if (roster.Count > rows) Gfx.TextFit(GL($"и ещё {roster.Count - rows}", $"+{roster.Count - rows} more"), lx, cy + rows * 28f, lw, 0.28f, Theme.Dim);
	}

	private void GuardsRight(Guards.Guards G, float x, float y, float w, float h)
	{
		Gfx.Rect(x, y, w, h, Theme.Surface);
		Gfx.Rect(x, y, w, 4f, GuardCol);
		string[] tabs = { GL("Внешний вид", "Looks"), GL("Оружие и навыки", "Weapons"), GL("Колонна", "Convoy"), GL("Команды", "Orders") };
		float tw = (w - 52f - 30f) / 4f;
		for (int i = 0; i < 4; i++)
		{
			if (Ui.Button("gd.tab" + i, x + 26f + i * (tw + 10f), y + 22f, tw, 40f, tabs[i], guardTab == i ? BtnStyle.Primary : BtnStyle.Ghost, true, 0.28f)) guardTab = i;
		}
		float top = y + 80f;
		float hh = y + h - top - 20f;
		if (guardTab == 0) GuardsLooks(G, x, top, w, hh);
		else if (guardTab == 1) GuardsSkills(G, x, top, w, hh);
		else if (guardTab == 2) GuardsConvoy(G, x, top, w, hh);
		else GuardsOrders(G, x, top, w, hh);
	}

	private void GuardsConvoy(Guards.Guards G, float x, float y, float w, float h)
	{
		GuardsFile S = G.S;
		float lx = x + 26f, lw = w - 52f;
		float cy = y;
		Label(GL("Машина колонны", "Convoy car"), lx, cy);
		cy += 28f;
		int d = Ui.Selector("gd.car", lx, cy, lw, 40f, G.CurCar.Name);
		if (d != 0) { S.Car = (S.Car + d + Guards.Guards.Cars.Length) % Guards.Guards.Cars.Length; G.Save(); }
		cy += 44f;
		Gfx.TextFit(GL($"${G.CarPrice} за машину  ·  " + (G.CurCar.Siren ? "настоящие мигалки и сирена" : "мигалки: фары и аварийка (сирены у этой модели нет)"), $"${G.CarPrice} per car"), lx, cy, lw, 0.28f, Theme.Muted);
		cy += 32f;
		bool vip = S.Vip;
		Label(GL("Ваша машина (жёлтая метка)", "Your car (yellow blip)"), lx, cy);
		if (Ui.Toggle("gd.vip", lx + lw - 60f, cy - 6f, 60f, 26f, ref vip)) { S.Vip = vip; G.Save(); }
		cy += 28f;
		d = Ui.Selector("gd.vipcar", lx, cy, lw, 40f, G.CurVip.Name + (S.Vip ? "" : GL("  (выключено)", "  (off)")));
		if (d != 0) { S.VipCar = (S.VipCar + d + Guards.Guards.Cars.Length) % Guards.Guards.Cars.Length; G.Save(); }
		cy += 50f;
		float half = (lw - 20f) / 2f;
		Label(GL("Сирены", "Sirens"), lx, cy);
		Label(GL("Стиль езды", "Driving style"), lx + half + 20f, cy);
		cy += 28f;
		d = Ui.Selector("gd.siren", lx, cy, half, 40f, Guards.Guards.SirenRu[S.Sirens]);
		if (d != 0) { S.Sirens = (S.Sirens + d + 3) % 3; G.SirensChanged(); }
		d = Ui.Selector("gd.style", lx + half + 20f, cy, half, 40f, Guards.Guards.StyleRu[S.DriveStyle]);
		if (d != 0) { S.DriveStyle = (S.DriveStyle + d + 3) % 3; G.ModeChanged(); }
		cy += 46f;
		Label(GL("Строй", "Formation"), lx, cy);
		cy += 28f;
		d = Ui.Selector("gd.form", lx, cy, lw, 40f, Guards.Guards.FormationRu[S.Formation]);
		if (d != 0) { S.Formation = (S.Formation + d + 2) % 2; G.ModeChanged(); }
		cy += 46f;
		int v = S.Spacing;
		if (GuardSlider("gd.spacing", GL("Дистанция между машинами", "Spacing"), S.Spacing + GL(" м", " m"), lx, ref cy, lw, ref v, 5, 40)) { S.Spacing = v; G.ModeChanged(); }
		v = S.MaxSpeed / 10;
		if (GuardSlider("gd.speed", GL("Макс. скорость колонны", "Max speed"), S.MaxSpeed + GL(" км/ч", " km/h"), lx, ref cy, lw, ref v, 6, 22)) { S.MaxSpeed = v * 10; G.ModeChanged(); }
		bool armor = S.CarArmor, god = S.CarGod, ggod = S.GuardGod, dis = S.Dismount, black = S.BlackCars;
		bool changed = false;
		string[] labels = {
			GL("Бронирование: броня, шины не пробиваются, мотор", "Armour, bulletproof tyres, engine"),
			GL("Чёрные машины, тонировка как у лимузина", "Black paint, limo tint"),
			GL("Вы на улице — охрана выходит (водители за рулём)", "You get out — convoy guards form a perimeter"),
			GL("Неуязвимые машины колонны", "Invincible convoy cars"),
			GL("Неуязвимая охрана", "Invincible guards"),
		};
		for (int i = 0; i < labels.Length; i++)
		{
			Gfx.TextMid(labels[i], lx, cy + 14f, 0.28f, Theme.Text);
			string id = "gd.cv" + i;
			float tx = lx + lw - 60f;
			switch (i)
			{
				case 0: if (Ui.Toggle(id, tx, cy, 60f, 28f, ref armor)) { S.CarArmor = armor; changed = true; } break;
				case 1: if (Ui.Toggle(id, tx, cy, 60f, 28f, ref black)) { S.BlackCars = black; changed = true; } break;
				case 2: if (Ui.Toggle(id, tx, cy, 60f, 28f, ref dis)) { S.Dismount = dis; G.ModeChanged(); } break;
				case 3: if (Ui.Toggle(id, tx, cy, 60f, 28f, ref god)) { S.CarGod = god; changed = true; } break;
				case 4: if (Ui.Toggle(id, tx, cy, 60f, 28f, ref ggod)) { S.GuardGod = ggod; changed = true; } break;
			}
			cy += 31f;
		}
		if (changed) G.ApplyLive();
	}

	private void GuardsLooks(Guards.Guards G, float x, float y, float w, float h)
	{
		GuardsFile S = G.S;
		float pic = 150f;
		float lw = w - 52f - pic - 20f;
		string cur = S.Skin == "" ? GL("Как у типа охраны", "By guard type") : S.Skin == "gang" ? GL("Скины моей банды", "My gang's skins") : Lore.LabelOf(S.Skin);
		Label(GL("Сейчас", "Current"), x + 26f, y);
		Gfx.Text(Gfx.Fit(cur, lw, 0.4f), x + 26f, y + 26f, 0.4f, GuardCol);
		float by = y + 76f;
		float bw = (lw - 10f) / 2f;
		if (Ui.Button("gd.skin.type", x + 26f, by, bw, 40f, GL("Как у типа", "By type"), S.Skin == "" ? BtnStyle.Primary : BtnStyle.Normal, true, 0.28f)) { S.Skin = ""; G.Save(); }
		if (Ui.Button("gd.skin.gang", x + 36f + bw, by, bw, 40f, GL("Скины моей банды", "My gang's skins"), S.Skin == "gang" ? BtnStyle.Primary : BtnStyle.Normal, true, 0.28f)) { S.Skin = "gang"; G.Save(); }
		float sy = y + pic + 20f;
		bool wasEditing = Ui.EditingId == "gd.search";
		string q = guardQuery;
		Ui.TextField("gd.search", x + 26f, sy, w - 52f - 56f, 44f, ref q, Loc.T("gw.search.ped"), true);
		if (Ui.EditingId == "gd.search") guardQuery = Ui.EditBuffer.ToString();
		else if (wasEditing) guardQuery = Ui.EditBuffer.ToString().Trim();
		else guardQuery = q;
		if (Ui.Button("gd.search.x", x + w - 26f - 46f, sy, 46f, 44f, "X", BtnStyle.Ghost, guardQuery.Length > 0, 0.32f))
		{
			guardQuery = "";
			if (Ui.EditingId == "gd.search") Ui.EditBuffer.Clear();
		}
		string t = guardQuery.Trim();
		if (t != guardLastQuery) { guardLastQuery = t; guardListScroll = 0; }
		List<string> models = t.Length == 0
			? Lore.PedCatalog.Select(e => e.model).ToList()
			: ModelCatalog.Search(t, vehicle: false).Select(e => e.Model).ToList();
		float ly = sy + 58f;
		float bottom = y + h - 70f;
		int vis = Math.Max(1, (int)((bottom - ly) / 36f));
		float cw = (w - 52f - 12f) / 2f;
		int rowsCount = (models.Count + 1) / 2;
		Ui.Scroll(ref guardListScroll, rowsCount, vis, i => "gd.m." + models[i * 2], x + 26f, ly, w - 52f, vis * 36f);
		string hover = null;
		if (models.Count == 0) Gfx.Text(Loc.T("gw.nothing"), x + 26f, ly, 0.28f, Theme.Accent);
		for (int k = 0; k < models.Count; k++)
		{
			string m = models[k];
			string id = "gd.m." + m;
			int row = k / 2, col = k % 2;
			if (row < guardListScroll || row >= guardListScroll + vis) { Ui.Ghost(id); continue; }
			float mx = x + 26f + col * (cw + 12f);
			float my = ly + (row - guardListScroll) * 36f;
			bool on = S.Skin == m;
			bool hov = Ui.Reg(id, mx, my, cw, 32f);
			float a = Ui.Anim(id, (Ui.Focused(id) || hov) ? 1f : 0f);
			if (hov || Ui.Focused(id)) hover = m;
			Gfx.Rect(mx, my, cw, 32f, Col.Lerp(Theme.Panel.WithAlpha(140), Theme.SurfaceHi, a));
			if (on) Gfx.Rect(mx, my, 4f, 32f, GuardCol);
			string label = Lore.LabelOf(m);
			Gfx.TextMid(Gfx.Fit(label, cw * 0.58f, 0.28f), mx + 14f, my + 16f, 0.28f, on ? Theme.Text : Theme.Muted);
			if (label != m) Gfx.TextMid(Gfx.Fit(m, cw * 0.36f, 0.28f), mx + cw - 10f, my + 16f, 0.28f, Theme.Dim, Align.Right);
			if (Ui.Activated(id, hov)) { S.Skin = m; G.Save(); Gfx.Sound("SELECT"); }
		}
		if (hover != guardHover) { guardHover = hover; guardHoverSince = Ui.Time; }
		string show = hover != null && Ui.Time - guardHoverSince > 0.35f ? hover
			: (S.Skin != "" && S.Skin != "gang" ? S.Skin : G.CurPreset.Models[0]);
		float px = x + w - 26f - pic;
		Gfx.Rect(px, y, pic, pic, Theme.Panel);
		string key = "guard." + show;
		string tex = Portraits.Get(key, show);
		if (tex != null) Gfx.Sprite(tex, tex, px, y, pic, pic);
		else Gfx.TextMid(Portraits.Failed(key) ? Loc.T("skin.nopreview") : "...", px + pic / 2f, y + pic / 2f, 0.32f, Theme.Dim, Align.Center);
		if (Ui.Button("gd.refresh", x + 26f, y + h - 50f, 360f, 44f, GL("Переодеть нанятую охрану", "Re-dress hired guards"), BtnStyle.Primary, G.Alive > 0, 0.32f)) GuardToast(G.Refresh());
		Gfx.Paragraph(GL("Новый вид получат и новые охранники.", "New hires get it too."), x + 400f, y + h - 44f, w - 430f, 0.28f, Theme.Muted);
	}

	private string WeaponName(int idx, bool primary, Guards.Guards G)
	{
		if (idx < 0)
		{
			var hash = primary ? G.CurPreset.Primary : G.CurPreset.Secondary;
			var def = Guards.Guards.Weapons.FirstOrDefault(wd => wd.Hash == hash);
			string n = def == null ? "?" : (Loc.IsRussian ? def.Ru : def.En);
			return GL("Как у типа: ", "By type: ") + n;
		}
		var w = Guards.Guards.Weapons[Math.Min(idx, Guards.Guards.Weapons.Length - 1)];
		return Loc.IsRussian ? w.Ru : w.En;
	}

	private void GuardsSkills(Guards.Guards G, float x, float y, float w, float h)
	{
		GuardsFile S = G.S;
		int n = Guards.Guards.Weapons.Length;
		float cy = y;
		float lw = w - 52f;
		bool changed = false;

		Label(GL("Основное оружие", "Main weapon"), x + 26f, cy);
		cy += 28f;
		int d = Ui.Selector("gd.w1", x + 26f, cy, lw, 40f, WeaponName(S.Primary, true, G));
		if (d != 0) { S.Primary = (S.Primary + 1 + d + (n + 1)) % (n + 1) - 1; changed = true; }
		cy += 54f;
		Label(GL("Запасное оружие", "Sidearm"), x + 26f, cy);
		cy += 28f;
		d = Ui.Selector("gd.w2", x + 26f, cy, lw, 40f, WeaponName(S.Secondary, false, G));
		if (d != 0) { S.Secondary = (S.Secondary + 1 + d + (n + 1)) % (n + 1) - 1; changed = true; }
		cy += 54f;

		Label(GL("Меткость", "Accuracy"), x + 26f, cy);
		Gfx.Text(S.Accuracy + "%", x + w - 26f, cy, 0.32f, Theme.Text, Align.Right);
		cy += 30f;
		int acc = S.Accuracy;
		if (Ui.Slider("gd.acc", x + 26f, cy, lw, 28f, ref acc, 10, 100, GuardCol)) { S.Accuracy = acc; changed = true; }
		cy += 44f;
		Label(GL("Дополнительное здоровье", "Extra health"), x + 26f, cy);
		Gfx.Text("+" + S.HealthBonus, x + w - 26f, cy, 0.32f, Theme.Text, Align.Right);
		cy += 30f;
		int hb = S.HealthBonus / 25;
		if (Ui.Slider("gd.hp", x + 26f, cy, lw, 28f, ref hb, 0, 12, GuardCol)) { S.HealthBonus = hb * 25; changed = true; }
		cy += 48f;

		Label(GL("Правила боя", "Rules of engagement"), x + 26f, cy);
		cy += 28f;
		d = Ui.Selector("gd.roe", x + 26f, cy, lw, 40f, Loc.IsRussian ? Guards.Guards.RoeRu[S.Roe] : Guards.Guards.RoeEn[S.Roe]);
		if (d != 0) { S.Roe = (S.Roe + d + 4) % 4; changed = true; }
		cy += 56f;

		bool armor = S.Armor, head = S.NoHeadshot, paid = S.Paid;
		Gfx.TextMid(GL("Бронежилеты", "Body armour"), x + 26f, cy + 14f, 0.32f, Theme.Text);
		if (Ui.Toggle("gd.armor", x + w - 26f - 60f, cy, 60f, 28f, ref armor)) { S.Armor = armor; changed = true; }
		cy += 40f;
		Gfx.TextMid(GL("Не погибают от одного выстрела в голову", "Survive a single headshot"), x + 26f, cy + 14f, 0.32f, Theme.Text);
		if (Ui.Toggle("gd.head", x + w - 26f - 60f, cy, 60f, 28f, ref head)) { S.NoHeadshot = head; changed = true; }
		cy += 40f;
		Gfx.TextMid(GL("Платить за охрану и услуги", "Pay for guards and services"), x + 26f, cy + 14f, 0.32f, Theme.Text);
		if (Ui.Toggle("gd.paid", x + w - 26f - 60f, cy, 60f, 28f, ref paid)) { S.Paid = paid; G.Save(); }
		if (changed) G.ApplyLive();
		Gfx.Paragraph(GL("Изменения сразу применяются к нанятой охране.", "Changes apply to hired guards at once."), x + 26f, y + h - 30f, lw, 0.28f, Theme.Muted);
	}

	private void GuardsOrders(Guards.Guards G, float x, float y, float w, float h)
	{
		float bw = (w - 52f - 12f) / 2f;
		float cy = y;
		float c2 = x + 38f + bw;
		Label(GL("Охрана", "Guards"), x + 26f, cy);
		cy += 28f;
		if (Ui.Button("gd.hold", x + 26f, cy, bw, 44f, G.HoldPosition ? GL("Снова за мной", "Follow me again") : GL("Стоять на месте", "Hold position"), G.HoldPosition ? BtnStyle.Primary : BtnStyle.Normal, G.Alive > 0, 0.32f)) GuardToast(G.ToggleHold());
		if (Ui.Button("gd.regroup", c2, cy, bw, 44f, GL("Собраться ко мне", "Regroup"), BtnStyle.Normal, G.Alive > 0, 0.32f)) GuardToast(G.Regroup());
		cy += 48f;
		if (Ui.Button("gd.out", x + 26f, cy, bw, 44f, G.GuardsOut ? GL("Охрана — в машины", "Mount up") : GL("Охрана — выйти из машин", "Get out"), G.GuardsOut ? BtnStyle.Primary : BtnStyle.Normal, G.ConvoyAlive > 0, 0.32f)) GuardToast(G.ConvoyOut());
		if (Ui.Button("gd.halt", c2, cy, bw, 44f, G.ConvoyHalt ? GL("Колонна — ехать", "Convoy go") : GL("Колонна — стоп", "Convoy stop"), G.ConvoyHalt ? BtnStyle.Primary : BtnStyle.Normal, G.CarCount > 0, 0.32f)) GuardToast(G.ToggleConvoyHalt());
		cy += 48f;
		if (Ui.Button("gd.attack", x + 26f, cy, bw, 44f, G.AttackAll ? GL("Только защищать", "Defend only") : GL("Атаковать всех врагов", "Attack all enemies"), G.AttackAll ? BtnStyle.Danger : BtnStyle.Normal, G.Alive > 0, 0.32f)) GuardToast(G.ToggleAttackAll());
		if (Ui.Button("gd.reset2", c2, cy, bw, 44f, GL("Сброс — все ко мне", "Reset"), BtnStyle.Normal, G.Alive > 0 || G.CarCount > 0, 0.32f)) GuardToast(G.Reset());
		cy += 48f;
		Gfx.TextFit(GL("Нажатая (подсвеченная) кнопка — приказ действует, пока не нажмёте снова или «Сброс».", "A lit button means the order holds until you press it again."), x + 26f, cy, w - 52f, 0.28f, Theme.Muted);
		cy += 34f;

		Label(GL("Водитель", "Driver"), x + 26f, cy);
		cy += 28f;
		if (!G.Driving)
		{
			if (Ui.Button("gd.drive", x + 26f, cy, w - 52f, 44f, GL("Отвезти меня к метке на карте", "Drive me to the waypoint"), BtnStyle.Primary, G.Alive > 0, 0.32f))
			{
				string msg = G.DriveToWaypoint();
				GuardToast(msg);
				if (G.Driving) Close();
			}
		}
		else
		{
			int d = Ui.Selector("gd.drivemode", x + 26f, cy, bw, 44f, GL("Скорость: ", "Speed: ") + Guards.Guards.DriveRu[G.DriveMode]);
			if (d != 0) G.SetDriveMode((G.DriveMode + d + 3) % 3);
			if (Ui.Button("gd.drivecancel", c2, cy, bw, 44f, GL("Отменить поездку", "Cancel ride"), BtnStyle.Danger, true, 0.32f)) GuardToast(G.CancelDrive());
		}
		cy += 56f;

		Label(GL("Услуги", "Services"), x + 26f, cy);
		cy += 28f;
		string med = G.MedicComing ? GL("Медики в пути", "Medics on the way") : GL($"Вызвать медиков (от ${(G.S.Paid ? 2500 : 0)})", "Call medics");
		if (Ui.Button("gd.medic", x + 26f, cy, bw, 44f, med, BtnStyle.Normal, !G.MedicComing, 0.28f)) { GuardToast(G.CallMedic()); Close(); }
		if (Ui.Button("gd.bribe", c2, cy, bw, 44f, GL("Подкупить полицию", "Bribe the police"), BtnStyle.Normal, true, 0.28f)) GuardToast(G.Bribe());
		cy += 48f;
		string imm = G.ImmunityLeft > 0 ? GL($"Неприкосновенность: {G.ImmunityLeft} сек", $"Immunity: {G.ImmunityLeft}s") : GL($"Неприкосновенность на 5 минут (${(G.S.Paid ? 15000 : 0)})", "Immunity for 5 minutes");
		if (Ui.Button("gd.imm", x + 26f, cy, w - 52f, 44f, imm, BtnStyle.Normal, G.ImmunityLeft == 0, 0.28f)) GuardToast(G.Immunize());
		cy += 60f;

		Label(GL("Клавиши", "Keys"), x + 26f, cy);
		cy += 30f;
		string help = GL(
			"Shift+V — шофёр за руль вашей машины, вы назад. E — ехать к метке. Shift+Num8 ехать, Num2 стоп, Num4/6 скорость, Num5 строй. Shift+V снова — вы за рулём.\nC — прицельтесь в человека и нажмите C: охрана атакует его.\nF возле машины колонны — сесть пассажиром.\nE у задней двери машины медиков — лечение вас и всей охраны.",
			"C — aim at someone and press C: guards attack.\nPress F next to a guard car to board as a passenger.\nE at the back of the medics' car heals you and your guards.");
		foreach (string line in help.Split('\n'))
		{
			if (cy > y + h - 24f) break;
			cy += Gfx.ParagraphMax(line, x + 26f, cy, w - 52f, 0.28f, Theme.Muted, 3) + 6f;
		}
	}
}
