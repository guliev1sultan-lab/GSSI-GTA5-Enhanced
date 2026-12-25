using System;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal static class SalvageComputer
{
	internal static readonly Vector3 Desk = new Vector3(1074.3f, -2275.5f, -49f);
	private static readonly ObjectPool pool = new ObjectPool();
	private static readonly NativeMenu menu = new NativeMenu("Свалка", "Компьютер");
	private static bool built;

	internal static void Tick() { pool.Process(); MenuWheel.Tick(pool); }

	internal static bool Visible => pool.AreAnyVisible;

	internal static bool Inside(PlayerState s, BusinessState b, Ped me, Action save)
	{
		if (Visible) return true;
		if (me.Position.DistanceTo(Desk) > 1.8f) return false;
		GssiHint.Frame("~INPUT_CONTEXT~ Компьютер свалки");
		if (Game.IsControlJustPressed(Control.Context)) Open(s, b, save);
		return true;
	}

	private static void Open(PlayerState s, BusinessState b, Action save)
	{
		if (!built) { built = true; pool.Add(menu); }
		menu.Clear();
		bool staff = PropertyRegistry.Find("salvage_yard")?.Choice(b, 4) == 1;
		for (int i = 0; i < 2; i++)
		{
			string txt = "свободен";
			if (s.Data.TryGetValue(b.Id + ".lift" + i, out string v))
			{
				string[] p = v.Split(':');
				if (p.Length >= 2 && int.TryParse(p[0], out int left) && int.TryParse(p[1], out int pay))
				{
					int total = staff ? 1440000 : 2880000;
					int pct = (int)(100f * (1f - left / (float)total));
					txt = "разборка " + Math.Max(0, pct) + "%, ещё " + (left / 60000) + " мин, выручка $" + pay.ToString("N0");
				}
			}
			menu.Add(new NativeItem("Подъёмник " + (i + 1) + ": " + txt, "") { Enabled = false });
		}
		if (OwnerPicks.Mech("salvage_yard", "dismantle"))
			menu.Add(new NativeItem("Заказы (платят вдвое): " + string.Join(", ", SalvageChop.ChopList(s).Select(SalvageChop.Nice)), "Пригоните такую машину к воротам свалки — «E — сдать на разборку».") { Enabled = false });
		menu.Add(new NativeItem("Эвакуатор: работа выдаётся у ворот", "Подойдите к своему эвакуатору у свалки — появится брошенная машина, отвезите её на свалку.") { Enabled = false });
		bool fr = LaptopExtras.FetchInfo(s, b, out _, out _, out int fcost);
		var fetch = new NativeItem("Отправить рабочих за машиной на разборку", fr ? "$" + fcost.ToString("N0") + ". Привезут на эвакуаторе брошенную машину, она встанет на свободный подъёмник." : "Оба подъёмника заняты") { Enabled = fr };
		fetch.Activated += (o, e) => { GssiNotify.Result(null, LaptopExtras.DoFetch(s, b, save), null); menu.Visible = false; };
		menu.Add(fetch);
		var safe = new NativeItem("Сейф: $" + BusinessBank.SafeOf(b.Id).ToString("N0"), "Деньги свалки лежат в сейфе.") { Enabled = BusinessBank.SafeOf(b.Id) > 0 };
		safe.Activated += (o, e) =>
		{
			menu.Visible = false;
			VaultMenu.Open(b.Id, "Свалка", save);
		};
		menu.Add(safe);
		var apps = new NativeItem("Приложения: угон, даркнет, Benny's, сотрудники", "");
		apps.Activated += (o, e) => { menu.Visible = false; LaptopApps.Open(s, b, save, menu); };
		menu.Add(apps);
		var close = new NativeItem("Закрыть", "");
		close.Activated += (o, e) => menu.Visible = false;
		menu.Add(close);
		menu.Visible = true;
	}
}
