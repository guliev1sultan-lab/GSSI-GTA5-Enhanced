using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal static class AssistantsMenu
{
	private static readonly ObjectPool pool = new ObjectPool();
	private static readonly NativeMenu main = new NativeMenu("GSSI", "GSSI · Помощники");
	private static readonly NativeMenu one = new NativeMenu("GSSI", "GSSI · Помощник");
	private static readonly NativeMenu more = new NativeMenu("GSSI", "GSSI · Ещё");
	private static readonly NativeMenu goals = new NativeMenu("GSSI", "GSSI · Цели заполнения");
	private static readonly NativeMenu route = new NativeMenu("GSSI", "GSSI · В пути");
	private static bool built;
	private static PlayerState st;
	private static Action save;
	private static Vector3 openedAt;
	private static bool openedAtDesk;
	private static int curWho;

	internal static bool Visible => pool.AreAnyVisible;

	private static void Build()
	{
		if (built) return;
		built = true;
		pool.Add(main);
		pool.Add(one);
		pool.Add(more);
		pool.Add(goals);
		pool.Add(route);
		HelperStyle.Apply(main, "GSSI · Помощники");
		HelperStyle.Apply(one, "GSSI · Помощник");
		HelperStyle.Apply(more, "GSSI · Ещё");
		HelperStyle.Apply(goals, "GSSI · Цели заполнения");
		HelperStyle.Apply(route, "GSSI · В пути");
	}

	internal static void Close()
	{
		main.Visible = false;
		one.Visible = false;
		more.Visible = false;
		goals.Visible = false;
		route.Visible = false;
	}

	private static void Go(NativeMenu m)
	{
		Close();
		m.Visible = true;
	}

	private static NativeItem Info(string text, string desc = "") => new NativeItem(text, desc) { Enabled = false };

	internal static void Tick(PlayerState s, Action sv)
	{
		st = s;
		save = sv;
		Ped me = Game.Player.Character;
		if (Visible)
		{
			if (openedAtDesk && (me == null || !me.Exists() || me.IsDead || me.Position.DistanceTo(openedAt) > 4f)) Close();
			pool.Process();
			MenuWheel.Tick(pool);
			return;
		}
		if (me == null || !me.Exists() || me.IsDead || me.IsInVehicle()) return;
		if (!InteriorLife.PlayerIn("office")) return;

		foreach (Vector3 p in InteriorLife.DispatchDesks("office", onlyTaken: true))
		{
			if (me.Position.DistanceTo2D(p) > 1.3f || Math.Abs(me.Position.Z - p.Z) > 2f) continue;
			GssiHint.Frame("~INPUT_CONTEXT~ Помощники");
			if (Game.IsControlJustPressed(Control.Context))
			{
				openedAt = me.Position;
				openedAtDesk = true;
				OpenMain();
			}
			return;
		}
	}

	internal static void Open(PlayerState s, Action sv)
	{
		st = s;
		save = sv;
		openedAtDesk = false;
		OpenMain();
	}

	internal static void OpenOne(PlayerState s, Action sv, int who)
	{
		st = s;
		save = sv;
		openedAtDesk = false;
		Build();
		OpenHelper(who);
	}

	internal static string Phase(Assistants.Helper a)
	{
		if (!a.Hired) return "не нанят";
		if (a.Paused) return "пауза";
		if (a.Idx == Assistants.Prod) return "цель " + Assistants.GlobalFill(st) + "%";
		if (a.Idx == Assistants.Wh)
		{
			if (a.Phase == Assistants.Selling) return "продаёт всё";
			if (a.Phase == Assistants.Asking) return "ждёт ответа";
			if (a.Phase == Assistants.Holding) return "держит товар";
			return Assistants.ModeName[Assistants.SellMode(st)];
		}
		return "работает";
	}

	private static List<BusinessState> AllBiz() =>
		Assistants.Of(st, Assistants.Prod).Concat(Assistants.Of(st, Assistants.Wh)).GroupBy(b => b.Id).Select(g => g.First()).OrderBy(b => b.Category).ThenBy(b => b.Location).ToList();

	private static void OpenMain()
	{
		if (st == null) return;
		Build();
		main.Clear();
		bool office = Assistants.OwnsOffice(st);
		main.Add(Info(office ? "Сами нанимают людей и возят" : "Нужен офис CEO", office ? "Купили бизнес — управляющий сам нанимает людей (по 2 снабженца и 2 продавца), всё идёт круглосуточно и параллельно. Деньги — из сейфа бизнеса. Зарплата рабочим $" + Assistants.WagePerHour + " в игровой час + премия $" + Assistants.BonusMin + "–" + Assistants.BonusMax + " за поездку." : "Управляющие сидят в офисе CEO — сначала купите его."));
		for (int k = 0; k < Assistants.H.Length; k++)
		{
			int who = k;
			Assistants.Helper a = Assistants.H[k];
			var it = new NativeItem(a.Name + " · " + a.Role, Blurb(k) + (a.Hired && !string.IsNullOrEmpty(a.Note) ? " Сейчас: " + a.Note + "." : ""));
			it.AltTitle = Phase(a);
			it.Activated += (o, e) => OpenHelper(who);
			main.Add(it);
		}
		var biz = AllBiz();
		if (biz.Count > 0)
		{
			main.Add(new NativeSeparatorItem("Бизнесы"));
			foreach (BusinessState b in biz)
			{
				string line = Assistants.StaffLine(st, b);
				NativeItem bi = Info(Assistants.BizName(b), line);
				int fly = Assistants.InFlightAll(b);
				bi.AltTitle = b.Category == "salvage_yard" ? "" : "склад " + Assistants.FillPct(st, b) + "%" + (fly > 0 ? " · в пути " + fly : "");
				main.Add(bi);
			}
		}
		var trips = Assistants.TripLines(st);
		var ti = new NativeItem("В пути", trips.Count == 0 ? "Сейчас никто не едет." : string.Join("; ", trips));
		ti.AltTitle = trips.Count.ToString();
		ti.Activated += (o, e) => OpenRoute();
		main.Add(ti);
		var close = new NativeItem("Закрыть", "");
		close.Activated += (o, e) => Close();
		main.Add(close);
		GssiLog.Write("assistant: окно открыто");
		Go(main);
	}

	private static string Blurb(int k) =>
		k == Assistants.Prod ? "Снабженцы всех бизнесов: сырьё, груз, машины, держат склады на выбранном уровне (50 / 70 / 100%). Ещё отмывает грязные деньги."
		: k == Assistants.Sup ? "Ткань, моющие средства, запчасти: когда запас кончился, заказывает до 70%."
		: "Продавцы всех бизнесов: «Продать всё» или «По чуть-чуть», или пауза. Ответ владельца не нужен.";

	private static void OpenRoute()
	{
		route.Clear();
		var l = Assistants.TripLines(st);
		if (l.Count == 0) route.Add(Info("Сейчас никто не едет"));
		foreach (string line in l) route.Add(Info(line));
		var back = new NativeItem("Назад", "");
		back.Activated += (o, e) => OpenMain();
		route.Add(back);
		Go(route);
	}

	private static void OpenGoals()
	{
		goals.Clear();
		goals.Add(Info("Общая цель: " + Assistants.GlobalFill(st) + "%", "Если у бизнеса своей цели нет — работает общая."));
		var list = Assistants.Of(st, Assistants.Prod);
		if (list.Count == 0) goals.Add(Info("Нет бизнесов с закупкой"));
		foreach (BusinessState b in list)
		{
			BusinessState bb = b;
			int own = Assistants.OwnFill(st, bb);
			var gi = new NativeItem(Assistants.BizName(bb), "Нажмите — сменить цель: как у всех, 50, 70, 100%. Сейчас склад " + Assistants.FillPct(st, bb) + "%.");
			gi.AltTitle = own > 0 ? own + "%" : "как у всех (" + Assistants.GlobalFill(st) + "%)";
			gi.Activated += (o, e) =>
			{
				int cur = Assistants.OwnFill(st, bb);
				Assistants.SetOwnFill(st, bb, cur <= 0 ? 50 : cur == 50 ? 70 : cur == 70 ? 100 : 0);
				Assistants.Save();
				OpenGoals();
			};
			goals.Add(gi);
		}
		var back = new NativeItem("Назад", "");
		back.Activated += (o, e) => OpenHelper(Assistants.Prod);
		goals.Add(back);
		Go(goals);
	}

	private static void Done(string r)
	{
		if (!string.IsNullOrEmpty(r)) Notification.PostTicker(r.StartsWith("~") ? r : "~r~" + r, isImportant: true);
		Assistants.Save();
	}

	private static void OpenHelper(int who)
	{
		curWho = who;
		Assistants.Helper a = Assistants.H[who];
		one.Clear();
		one.Name = "GSSI · " + a.Name;
		one.Add(Info(a.Name + " · " + Phase(a), string.IsNullOrEmpty(a.Note) ? a.Title : "Последнее: " + a.Note + "."));
		if (!a.Hired)
		{
			bool office = Assistants.OwnsOffice(st);
			var hire = new NativeItem("Нанять", office ? "Сядет за ноутбук у переговорного стола офиса CEO. $" + Assistants.WagePerHour + " в игровой час." : "Сначала купите офис CEO.") { Enabled = office };
			hire.AltTitle = "$" + Assistants.WagePerHour + "/час";
			hire.Activated += (o, e) => { if (!ClickGuard.Allow("assistant.hire|" + who)) return; Done(Assistants.Hire(st, who, save)); OpenHelper(who); };
			one.Add(hire);
		}
		else
		{
			if (who == Assistants.Prod)
			{
				var fill = new NativeItem("Цель заполнения", "Снабженцы везут сырьё и груз, пока склады не дойдут до цели (общая). Нажмите — 50 → 70 → 100%. Перерывы между поездками — как у игрока.");
				fill.AltTitle = Assistants.GlobalFill(st) + "%";
				fill.Activated += (o, e) => { Assistants.SetGlobalFill(st, Assistants.NextFill(Assistants.GlobalFill(st))); Done(null); OpenHelper(who); };
				one.Add(fill);
				var gm = new NativeItem("Цели по бизнесам", "Своя цель для отдельного бизнеса.");
				gm.Activated += (o, e) => OpenGoals();
				one.Add(gm);
			}
			if (who == Assistants.Wh)
			{
				int mode = Assistants.SellMode(st);
				var mi0 = new NativeItem("Режим продаж", "«Продать всё» — продавцы везут весь склад, когда он накопил 50%+; «По чуть-чуть» — небольшими партиями постоянно ради оборота (закупки держат склад полным); «Пауза» — не продают. Нажмите — сменить.");
				mi0.AltTitle = Assistants.ModeName[mode];
				mi0.Activated += (o, e) => { Assistants.SetSellMode(st, Assistants.SellMode(st) % 3 + 1); Done(null); OpenHelper(who); };
				one.Add(mi0);
				bool goods = Assistants.HasGoods(st, who);
				var sell = new NativeItem("Продать всё сейчас", goods ? "Рабочие по очереди везут весь накопленный товар со всех бизнесов. В конце — итог и прибыль." : "Продавать пока нечего.") { Enabled = goods && a.Phase != Assistants.Selling };
				sell.AltTitle = a.Phase == Assistants.Selling ? "идёт" : goods ? "есть товар" : "пусто";
				sell.Activated += (o, e) => { if (!ClickGuard.Allow("assistant.sell|" + who)) return; Done(Assistants.SellAll(st, who, save)); OpenHelper(who); };
				one.Add(sell);
				if (a.Phase == Assistants.Asking)
				{
					var hold = new NativeItem("Пока оставить", "Держит товар и напомнит через игровой день.");
					hold.Activated += (o, e) => { Done(Assistants.Hold(st, who, save)); OpenHelper(who); };
					one.Add(hold);
				}
			}
			var rep = new NativeItem("Отчёт", Assistants.CheckText(a.Cur));
			rep.AltTitle = "$" + (a.Cur.Spent + a.Cur.Crew + a.Cur.Own + a.Cur.Bonus).ToString("N0");
			rep.Activated += (o, e) => { if (!ClickGuard.Allow("assistant.rep|" + who)) return; Assistants.Report(st, who); };
			one.Add(rep);
			if (who != Assistants.Wh)
			{
				var pause = new NativeItem(a.Paused ? "Работать" : "Пауза", a.Paused ? "Снова отправлять рабочих." : "Новых поездок не будет (зарплата идёт).");
				pause.Activated += (o, e) => { Done(Assistants.TogglePause(st, who, save)); OpenHelper(who); };
				one.Add(pause);
			}
			one.Add(new NativeSeparatorItem("Бизнесы"));
			List<BusinessState> list = Assistants.Of(st, who);
				if (who == Assistants.Wh && Assistants.SellMode(st) == Assistants.ModeAsk) one.Add(Info("Режим продаж не выбран", "Выберите «Продать всё» или «По чуть-чуть», иначе управляющий только спросит, когда всё заполнится."));
			if (list.Count == 0) one.Add(Info("Нет подходящих бизнесов"));
			foreach (BusinessState b in list)
			{
				string bst = who == Assistants.Sup ? Assistants.SupState(b) : Assistants.StaffLine(st, b);
				NativeItem bi = Info(Assistants.BizName(b), bst);
				bi.AltTitle = who == Assistants.Sup ? bst : "склад " + Assistants.FillPct(st, b) + "%";
				one.Add(bi);
			}
			var mi = new NativeItem("Ещё", "Чек, прошлый итог, отмывание, увольнение");
			mi.Activated += (o, e) => OpenMore(who);
			one.Add(mi);
		}
		var back = new NativeItem("Назад", "");
		back.Activated += (o, e) => OpenMain();
		one.Add(back);
		Go(one);
	}

	private static void OpenMore(int who)
	{
		Assistants.Helper a = Assistants.H[who];
		more.Clear();
		more.Name = "GSSI · " + a.Name + " · ещё";
		more.Add(Info("Чек цикла", Assistants.CheckText(a.Cur)));
		if (!string.IsNullOrEmpty(a.Last)) more.Add(Info("Прошлый итог", a.Last));
		if (who == Assistants.Prod)
		{
			var wi = Info("Отмывание", "Нужны бизнес-прикрытие и грязные деньги: до $" + DirtyMoney.WashCap.ToString("N0") + " за раз, " + DirtyMoney.WashMinutes + " мин, комиссия как у вас. Сумма и комиссия идут в чек.");
			wi.AltTitle = Assistants.WashLine(st).Replace("Отмывание: ", "");
			more.Add(wi);
			var wp = new NativeItem(a.WashPaused ? "Продолжить отмывание" : "Пауза отмывания", a.WashPaused ? "Снова отмывать грязные деньги." : "Новое отмывание не запускать (идущее доработает).");
			wp.Activated += (o, e) => { Done(Assistants.ToggleWashPause(st, save)); OpenMore(who); };
			more.Add(wp);
		}
		var fire = new NativeItem("Уволить", "Рабочие, которые уже в пути, доедут сами.");
		fire.Activated += (o, e) => { if (!ClickGuard.Allow("assistant.fire|" + who)) return; Done(Assistants.Fire(st, who, save)); OpenHelper(who); };
		more.Add(fire);
		var back = new NativeItem("Назад", "");
		back.Activated += (o, e) => OpenHelper(who);
		more.Add(back);
		Go(more);
	}
}
