using System;
using System.Globalization;
using GTA;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal static class VaultMenu
{
	private static readonly ObjectPool pool = new ObjectPool();
	private static readonly NativeMenu menu = new NativeMenu("Сейф", "Деньги бизнеса");
	private static bool built;
	private static string bizId;
	private static string bizName;
	private static Action saveRef;

	internal static bool Visible => pool.AreAnyVisible;

	internal static void Tick()
	{
		pool.Process();
		MenuWheel.Tick(pool);
	}

	private static string Money(long v) => "$" + v.ToString("N0", CultureInfo.InvariantCulture);

	internal static void Open(string id, string name, Action save)
	{
		bizId = id;
		bizName = string.IsNullOrEmpty(name) ? "Сейф" : name;
		saveRef = save;
		if (!built) { built = true; pool.Add(menu); }
		Rebuild();
		menu.Visible = true;
	}

	private static void Rebuild()
	{
		long have = BusinessBank.SafeOf(bizId);
		menu.Clear();
		menu.Name = bizName;
		var info = new NativeItem("В сейфе: " + Money(have), bizId == BusinessBank.CeoId ? "Сейф главного офиса: сюда идёт 30% дохода всех бизнесов." : "70% дохода этого бизнеса. Остальные 30% ушли в сейф офиса CEO.") { Enabled = false };
		menu.Add(info);
		Add("Забрать всё", have, have > 0);
		Add("Забрать 25%", have / 4, have >= 4);
		Add("Забрать 50%", have / 2, have >= 2);
		Add("Забрать $10 000", 10000, have >= 10000);
		Add("Забрать $100 000", 100000, have >= 100000);
		Add("Забрать $1 000 000", 1000000, have >= 1000000);
		var close = new NativeItem("Закрыть", "");
		close.Activated += (o, e) => menu.Visible = false;
		menu.Add(close);
	}

	private static void Add(string label, long amount, bool enabled)
	{
		var it = new NativeItem(label + (amount > 0 ? "  (" + Money(amount) + ")" : ""), "На личный счёт") { Enabled = enabled && amount > 0 };
		it.Activated += (o, e) =>
		{
			if (!ClickGuard.Allow("vault|" + bizId + "|" + label)) return;
			long moved = BusinessBank.Withdraw(bizId, amount);
			if (moved > 0) Notification.PostTicker("~g~Сейф:~s~ на личный счёт $" + moved.ToString("N0", CultureInfo.InvariantCulture), isImportant: true);
			else Notification.PostTicker("~r~Нельзя забрать: сейф пуст или личный счёт полон.", isImportant: true);
			try { saveRef?.Invoke(); } catch { }
			Rebuild();
			menu.Visible = true;
		};
		menu.Add(it);
	}
}
