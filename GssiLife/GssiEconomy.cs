using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTA;
using GTA.UI;

namespace GssiLife;

public static class GssiEconomy
{
	public const long DayMs = 2880000L;
	private static int lastTick = -1;
	private static readonly Random rnd = new Random();

	private static string D(PlayerState s, string k) => s.Data.TryGetValue(k, out string v) ? v : null;
	private static long L(PlayerState s, string k) { long.TryParse(D(s, k), NumberStyles.Integer, CultureInfo.InvariantCulture, out long r); return r; }
	private static void SetL(PlayerState s, string k, long v) => s.Data[k] = v.ToString(CultureInfo.InvariantCulture);

	public static long Money
	{
		get => Game.Player.Money;
		set
		{
			long before = Game.Player.Money;
			Game.Player.Money = (int)Math.Max(0, Math.Min(int.MaxValue, value));

		}
	}

	public static long DailyTax(BusinessState b) => Math.Max(500L, (long)(Math.Max(0, b.PaidPrice) * 0.0008));

	public static long Value(PlayerState s, BusinessState b)
	{
		long pct = L(s, "econ.value." + b.Id);
		if (pct <= 0) pct = 90;
		return Math.Max(0, b.PaidPrice) * pct / 100;
	}

	public static long Debt(PlayerState s) => L(s, "econ.debt");

	public static IEnumerable<BusinessState> Owned(PlayerState s) =>
		s.Businesses.Values.Where(b => b.Owned && b.Category != "cargo_wh" && b.Category != "vehicle_wh");

	private static bool Has(BusinessState b, string mech) => OwnerPicks.Mech(b.Category, mech);

	internal static bool Tick(PlayerState s)
	{
		if (s == null) return false;
		int now = Game.GameTime;
		if (lastTick < 0) { lastTick = now; return false; }
		int dt = now - lastTick;
		lastTick = now;
		if (dt <= 0 || dt > 60000 || Game.IsLoading) return false;
		long acc = L(s, "econ.ms") + dt;
		bool changed = false;
		while (acc >= DayMs)
		{
			acc -= DayMs;
			BusinessBank.OnNewDay(s);
			NewDay(s);
			changed = true;
		}
		SetL(s, "econ.ms", acc);

		if (changed) return true;
		return false;
	}

	private static void NewDay(PlayerState s)
	{
		var list = Owned(s).ToList();
		if (list.Count == 0) return;
		long taxTotal = 0;
		long shortTotal = 0;
		foreach (BusinessState b in list)
		{

			if (Has(b, "resale"))
			{
				long pct = L(s, "econ.value." + b.Id);
				if (pct <= 0) pct = 90;
				pct = Math.Max(70, Math.Min(130, pct + rnd.Next(-5, 6)));
				SetL(s, "econ.value." + b.Id, pct);
			}
			if (Has(b, "tax"))
			{
				long tax = DailyTax(b);
				taxTotal += tax;
				GssiLedger.Expense(b, tax, "Налог и содержание за день");
				shortTotal += BusinessBank.LastShortfall;
			}
			if (Has(b, "events") && rnd.NextDouble() < 0.18) shortTotal += RandomEvent(s, b);
		}
		if (taxTotal > 0) GssiNotify.Auto("Империя: налоги и содержание $" + taxTotal.ToString("N0") + " (из сейфов бизнесов)");
		if (shortTotal > 0)
		{
			SetL(s, "econ.debt", Debt(s) + shortTotal);
			GssiNotify.Job("Империя", "не хватило денег в сейфах, долг $" + Debt(s).ToString("N0"));
		}

		long debt = Debt(s);
		if (debt > 0)
		{
			long pay = BusinessBank.SpendAnyUpTo(debt, "Погашение долга империи");
			if (pay > 0) SetL(s, "econ.debt", debt - pay);
		}
	}

	private static long RandomEvent(PlayerState s, BusinessState b)
	{
		string name = Name(b.Category);
		int kind = rnd.Next(5);
		switch (kind)
		{
			case 0:
			{
				long fine = 2000 + rnd.Next(0, 9) * 1000;
				GssiLedger.Expense(b, fine, "Проверка: штраф");
				return BusinessBank.LastShortfall;
			}
			case 1:
			{
				long fix = 5000 + rnd.Next(0, 16) * 1000;
				GssiLedger.Expense(b, fix, "Поломка оборудования: ремонт");
				return BusinessBank.LastShortfall;
			}
			case 2:
			{
				long theft = BusinessBank.Loss(GssiLedger.KeyOf(b), Math.Min(25000L, Math.Max(1000, BusinessBank.SafeOf(GssiLedger.KeyOf(b)) * rnd.Next(10, 31) / 100)), "Кража из сейфа");
				if (theft > 0)
				{
					GssiLedger.Expense(b, theft, "Кража из сейфа");
					GssiNotify.Job(name, "кража — из сейфа пропало $" + theft.ToString("N0"));
				}
				break;
			}
			default:
			{
				long bonus = 3000 + rnd.Next(0, 13) * 1000;
				GssiLedger.Income(b, bonus, "Удачный день");
				GssiNotify.Auto(name + ": удачный день +$" + bonus.ToString("N0"));
				break;
			}
		}
		return 0;
	}

	public static string Sell(PlayerState s, BusinessState b)
	{
		if (b == null || !b.Owned) return "Бизнес уже не ваш";
		long price = Value(s, b);
		b.Owned = false;
		b.Active = false;
		Money += price;
		GssiLedger.Income(b, price, "Бизнес продан");
		BusinessBank.OnBusinessSold(b);
		GssiLog.Write("economy: sold " + b.Id + " for " + price);
		return Name(b.Category) + " продан за $" + price.ToString("N0");
	}

	public static string PayDebt(PlayerState s)
	{
		long debt = Debt(s);
		if (debt <= 0) return "Долгов нет";
		long pay = BusinessBank.SpendAnyUpTo(debt, "Погашение долга империи");
		if (pay <= 0) return "В сейфах нет денег";
		SetL(s, "econ.debt", debt - pay);
		return "Погашено $" + pay.ToString("N0") + (debt - pay > 0 ? ", осталось $" + (debt - pay).ToString("N0") : "");
	}

	public static Func<string, string> NameOf = c => c;
	private static string Name(string c) => NameOf(c);

	public static Action<string, string> Notify = (t, m) => Notification.PostTicker(t + ": " + m, isImportant: false);
}
