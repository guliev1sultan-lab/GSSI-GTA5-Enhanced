using System;
using GTA;
using GTA.Math;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal static class GarmentComputer
{
	internal static readonly Vector3 Seat = new Vector3(749.4505f, -994.9108f, -46.7767f);
	private static readonly ObjectPool pool = new ObjectPool();
	private static readonly NativeMenu main = new NativeMenu("Darnell Bros", "Компьютер фабрики");
	private static readonly NativeMenu online = new NativeMenu("Darnell Inc.", "Онлайн-миссии (как в GTA Online)");
	private static readonly NativeMenu work = new NativeMenu("Наша работа", "Ткань → одежда → деньги");
	private static readonly NativeMenu how = new NativeMenu("Darnell Inc.", "Как выполнить?");
	private static bool built;

	internal static void Tick()
	{

		if (pool.AreAnyVisible)
		{
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || me.IsDead || me.IsInVehicle() || me.Position.DistanceTo(Seat) > 4f) HideAll();
		}
		pool.Process();
		MenuWheel.Tick(pool);
	}

	internal static bool Visible => pool.AreAnyVisible;

	internal static bool Inside(PlayerState s, BusinessState b, Ped me, Action save)
	{
		if (Visible)
		{
			if (me.Position.DistanceTo(Seat) > 4f) HideAll();
			return true;
		}
		if (me.Position.DistanceTo2D(Seat) > 1.6f || Math.Abs(me.Position.Z - Seat.Z) > 2f || me.IsInVehicle()) return false;
		GssiHint.Frame("~INPUT_CONTEXT~ Компьютер фабрики");
		if (Game.IsControlJustPressed(Control.Context)) OpenMain(s, b, save);
		return true;
	}

	private static void Build()
	{
		if (built) return;
		built = true;
		pool.Add(main); pool.Add(online); pool.Add(work); pool.Add(how);
	}

	private static void HideAll() { main.Visible = false; online.Visible = false; work.Visible = false; how.Visible = false; }

	private static NativeItem Info(string text, string desc = "") => new NativeItem(text, desc) { Enabled = false };

	private static void Go(NativeMenu to) { HideAll(); to.Visible = true; }

	private static void OpenMain(PlayerState s, BusinessState b, Action save)
	{
		Build();
		main.Clear();
		var o = new NativeItem("Онлайн-миссии Darnell Inc.", "Файлы Джоди как в GTA Online: подготовки и финал, награда $150–158 тыс. Каждую миссию — сами или рабочими.");
		o.Activated += (x, e) => OpenOnline(s, b, save);
		main.Add(o);
		var w = new NativeItem("Наша работа: ткань и одежда", "Наше производство: ткань (" + b.Supplies + "/100) → одежда (" + b.Stock + "/100 партий), оптовик, рабочие, курьер.");
		w.Activated += (x, e) => OpenWork(s, b, save);
		main.Add(w);
		var c = new NativeItem("Закрыть", "");
		c.Activated += (x, e) => HideAll();
		main.Add(c);
		GssiLog.Write("garment: computer open");
		Go(main);
	}

	private static void OpenOnline(PlayerState s, BusinessState b, Action save)
	{
		online.Clear();
		int f = GarmentFiles.Active(s);
		bool crew = GarmentFiles.CrewBusy(s, out int cf, out int cop, out int cmin);
		if (GarmentMission.Running)
		{
			online.Add(Info("Идёт ваша миссия: " + GarmentMission.Title));
			var stop = new NativeItem("Прервать миссию", "Подготовку можно будет начать заново.");
			stop.Activated += (x, e) => { GarmentMission.Cancel("прервано"); OpenOnline(s, b, save); };
			online.Add(stop);
		}
		if (crew) online.Add(Info("Рабочие на задании: " + GarmentFiles.OpName[cf, cop] + ", ещё ~" + cmin + " мин"));
		if (f < 0)
		{
			int cool = GarmentFiles.CooldownLeft(s);
			online.Add(Info(cool > 0 ? "Следующий файл — через " + cool + " с" : "Выберите файл. Подготовка файла — $" + GarmentFiles.SetupCost.ToString("N0")));
			for (int i = 0; i < 4; i++)
			{
				int fi = i;
				bool prio = i == GarmentFiles.Priority();
				int recent = GarmentFiles.RecentLeft(s, i);
				string tail = (prio ? "  ★ приоритет ×2" : "") + (recent > 0 ? "  (снова через " + recent + " мин)" : "");
				var it = new NativeItem(GarmentFiles.FileName[i] + tail,
					GarmentFiles.FileWhat[i] + " Награда $" + GarmentFiles.Pay(i).ToString("N0") + (GarmentFiles.Times(s, i) == 0 ? " + $50 000 за первый раз" : "") + ". Выполнено раз: " + GarmentFiles.Times(s, i) + ".");
				it.Activated += (x, e) =>
				{
					string err = GarmentFiles.Open(s, fi, save);
					Notification.PostTicker(err ?? "~g~Darnell Inc.:~s~ открыт " + GarmentFiles.FileName[fi] + ". Добудьте 3 вещи снаряжения.", isImportant: true);
					OpenOnline(s, b, save);
				};
				online.Add(it);
			}
		}
		else
		{
			online.Add(Info(GarmentFiles.FileName[f] + " — снаряжение " + GarmentFiles.Count(s) + "/3, награда $" + GarmentFiles.Pay(f).ToString("N0")));
			for (int k = 0; k < 3; k++)
			{
				int kk = k;
				bool done = GarmentFiles.PrepDone(s, k);
				var it = new NativeItem((done ? "✓ " : "• ") + GarmentFiles.OpName[f, k], done ? "Уже добыто." : "Подготовка. Сами или рабочие (~" + GarmentFiles.CrewPrepMin + " мин, удача " + GarmentFiles.CrewPrepChance + "%).") { Enabled = !done };
				it.Activated += (x, e) => OpenHow(s, b, save, f, kk);
				online.Add(it);
			}
			bool ready = GarmentFiles.Count(s) == 3;
			var fin = new NativeItem("► " + GarmentFiles.OpName[f, 3], ready ? GarmentFiles.FileWhat[f] + " Сами или рабочие (~" + GarmentFiles.CrewFinaleMin + " мин, удача " + GarmentFiles.CrewFinaleChance + "%)." : "Сначала добудьте всё снаряжение.") { Enabled = ready };
			fin.Activated += (x, e) => OpenHow(s, b, save, f, 3);
			online.Add(fin);
		}
		online.Add(Info("Сюжетные задания Агентов саботажа грузятся с серверов Rockstar — в одиночной игре их нет."));
		var back = new NativeItem("Назад", "");
		back.Activated += (x, e) => OpenMain(s, b, save);
		online.Add(back);
		Go(online);
	}

	private static void OpenHow(PlayerState s, BusinessState b, Action save, int f, int op)
	{
		how.Clear();
		how.Add(Info(GarmentFiles.OpName[f, op]));
		bool busy = GarmentMission.Running || GarmentFiles.CrewBusy(s, out _, out _, out _);
		var self = new NativeItem("Сделать самому", "Цели и метки — как в онлайн-миссии. Провал — можно начать заново.") { Enabled = !busy };
		self.Activated += (x, e) => { HideAll(); GarmentMission.Start(f, op); };
		how.Add(self);
		bool fin = op == 3;
		var crew = new NativeItem("Отправить рабочих", "Работают бесплатно: зарплата $" + NpcDelivery.WagePerHour + " за игровой час + премия $" + NpcDelivery.BonusMin + "–" + NpcDelivery.BonusMax + " за удачу. ~" + (fin ? GarmentFiles.CrewFinaleMin : GarmentFiles.CrewPrepMin) + " мин, удача " + (fin ? GarmentFiles.CrewFinaleChance : GarmentFiles.CrewPrepChance) + "%.") { Enabled = !busy };
		crew.Activated += (x, e) =>
		{
			string err = GarmentFiles.SendCrew(s, f, op, save);
			if (err != null) Notification.PostTicker(err, isImportant: true);
			OpenOnline(s, b, save);
		};
		how.Add(crew);
		var back = new NativeItem("Назад", "");
		back.Activated += (x, e) => OpenOnline(s, b, save);
		how.Add(back);
		Go(how);
	}

	private static void OpenWork(PlayerState s, BusinessState b, Action save)
	{
		work.Clear();
		bool staff = b.Staff > 0 || LaptopApps.StaffBonus(s, b) > 0;
		work.Add(Info("Ткань " + b.Supplies + "/100 · одежда " + b.Stock + "/100 партий"));
		work.Add(Info("Швеи: 1 партия из 2 ед. ткани каждые " + (staff ? "1 мин" : "2 мин") + "; оптовик раз в 48 мин — до 10 партий по $1 000"));
		var buy = new NativeItem("Закупить ткань +40 ($6 000)", "") { Enabled = b.Supplies < 100 };
		buy.Activated += (x, e) => { Notification.PostTicker("~y~Фабрика:~s~ " + GarmentExtras.BuyFabric(b), isImportant: true); try { save(); } catch { } OpenWork(s, b, save); };
		work.Add(buy);
		bool fr = LaptopExtras.FetchInfo(s, b, out _, out string flabel, out int fcost);
		var fetch = new NativeItem("Отправить рабочих за тканью", fr ? flabel + ", $" + fcost.ToString("N0") + " за ткань. Рабочим — зарплата и премия." : "Склад ткани полон") { Enabled = fr };
		fetch.Activated += (x, e) => { GssiNotify.Result(null, LaptopExtras.DoFetch(s, b, save), null); HideAll(); };
		work.Add(fetch);
		bool gc = LaptopExtras.CourierInfo(s, b, out long gpay, out _, out _, out _);
		var courier = new NativeItem("Доставить курьером всю одежду", gc ? "≈ $" + gpay.ToString("N0") + ". Курьер с двумя машинами охраны." : "Нет готовой одежды") { Enabled = gc };
		courier.Activated += (x, e) => { GssiNotify.Result(null, LaptopExtras.DoCourier(s, b, save), null); HideAll(); };
		work.Add(courier);
		var back = new NativeItem("Назад", "");
		back.Activated += (x, e) => OpenMain(s, b, save);
		work.Add(back);
		Go(work);
	}
}
