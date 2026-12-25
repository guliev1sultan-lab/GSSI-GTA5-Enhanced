using System;
using System.Globalization;
using System.Linq;
using GTA;
using GTA.UI;

namespace GssiLife;

internal static class DirtyMoney
{
	internal const int DirtyShare = 40;
	internal const long WashCap = 250000;
	internal const int WashMinutes = 10;
	private static int nextAt;

	private static readonly string[] Illegal = { "mc_meth", "mc_cocaine", "mc_weed", "mc_cash", "mc_documents", "acid_lab", "hangar", "bunker", "ceo_office" };

	internal static long Balance(PlayerState s) => s != null && s.Data.TryGetValue("dirty.money", out string v) && long.TryParse(v, out long n) ? n : 0;

	private static void SetBalance(PlayerState s, long v) => s.Data["dirty.money"] = Math.Max(0, v).ToString(CultureInfo.InvariantCulture);

	internal static bool HasFront(PlayerState s) => s != null && (s.Businesses.Values.Any(b => b.Owned && OwnerPicks.Mech(b.Category, "launder")) || SmokeStory.Owned);

	internal static void Take(PlayerState s, long amount) => SetBalance(s, Balance(s) - amount);

	internal static long OnIncome(PlayerState s, string category, long amount, string text)
	{
		if (s == null || amount <= 0 || text == null) return 0;
		if (!Illegal.Contains(category)) return 0;
		if (!(text.StartsWith("Продажа") || text.StartsWith("Доставка курьером"))) return 0;
		if (!HasFront(s)) return 0;
		long part = amount * DirtyShare / 100;

		SetBalance(s, Balance(s) + part);
		GssiNotify.Auto("Грязные деньги: +$" + part.ToString("N0") + " к отмыванию");
		return part;
	}

	internal static void Tick(PlayerState s, Action save)
	{
		if (s == null || Game.GameTime < nextAt) return;
		nextAt = Game.GameTime + 1000;
		bool dirty = false;
		long now = DateTime.UtcNow.Ticks / TimeSpan.TicksPerMinute;
		foreach (BusinessState b in s.Businesses.Values.Where(x => x.Owned && OwnerPicks.Mech(x.Category, "launder")))
		{
			if (!s.Data.TryGetValue(b.Category + ".wash", out string w)) continue;
			string[] p = w.Split('|');
			if (p.Length < 2 || !long.TryParse(p[0], out long amt) || !long.TryParse(p[1], out long ready)) { s.Data.Remove(b.Category + ".wash"); continue; }
			if (now < ready) continue;
			long clean = amt * Rate(b) / 100;
			GssiLedger.Income(b.Category, clean, "Отмывание денег");
			s.Data.Remove(b.Category + ".wash");
			GssiNotify.Auto("Отмыто: +$" + clean.ToString("N0") + " (" + b.Category + ")");
			dirty = true;
		}

		foreach (string key in s.Data.Keys.Where(k => k.EndsWith(".wash", StringComparison.Ordinal) && k != SmokeStory.Category + ".wash").ToList())
		{
			string cat = key.Substring(0, key.Length - 5);
			if (s.Businesses.Values.Any(x => x.Owned && x.Category == cat && OwnerPicks.Mech(x.Category, "launder"))) continue;
			string[] p = s.Data[key].Split('|');
			if (p.Length < 2 || !long.TryParse(p[0], out long amt) || !long.TryParse(p[1], out long ready)) { s.Data.Remove(key); continue; }
			if (now < ready) continue;
			long clean = amt * 85 / 100;
			GssiLedger.Income(cat, clean, "Отмывание денег (прикрытие продано)");
			s.Data.Remove(key);
			GssiNotify.Auto("Отмыто: +$" + clean.ToString("N0") + " (" + cat + ")");
			dirty = true;
		}
		if (dirty) { try { save(); } catch { } }
	}

	internal static int Rate(BusinessState b) => Math.Min(95, (b.Staff > 0 ? 90 : 85) + LaptopApps.StaffBonus(GssiLedger.State, b) / 4);

	internal static string Status(PlayerState s, string cat)
	{
		if (!s.Data.TryGetValue(cat + ".wash", out string w)) return null;
		string[] p = w.Split('|');
		if (p.Length < 2 || !long.TryParse(p[0], out long amt) || !long.TryParse(p[1], out long ready)) return null;
		long left = Math.Max(0, ready - DateTime.UtcNow.Ticks / TimeSpan.TicksPerMinute);
		return "Отмывается $" + amt.ToString("N0") + ", ещё " + left + " мин";
	}

	internal static string StartWash(PlayerState s, BusinessState b)
	{
		if (Status(s, b.Category) != null) return "Это прикрытие уже отмывает деньги";
		long amt = Math.Min(Balance(s), WashCap);
		if (amt <= 0) return "Грязных денег нет";
		SetBalance(s, Balance(s) - amt);
		long ready = DateTime.UtcNow.Ticks / TimeSpan.TicksPerMinute + WashMinutes;
		s.Data[b.Category + ".wash"] = amt.ToString(CultureInfo.InvariantCulture) + "|" + ready.ToString(CultureInfo.InvariantCulture);
		return "Отмывание началось: $" + amt.ToString("N0") + " → $" + (amt * Rate(b) / 100).ToString("N0") + " через " + WashMinutes + " мин";
	}
}
