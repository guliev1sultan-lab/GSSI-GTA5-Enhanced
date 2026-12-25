using System;
using System.Globalization;
using System.Linq;
using GTA;
using GTA.UI;

namespace GssiLife;

internal static class McExtras
{
	private static int nextAt;

	internal static int TypeOf(string category) => Array.FindIndex(McFactoryCatalog.Factories, f => f.Category == category);

	internal static bool IsProduct(string category) => TypeOf(category) >= 0 || category == "acid_lab";

	private static string K(BusinessState b, string what) => b.Id + "." + what;
	private static int GetB(PlayerState s, BusinessState b, string what, int def)
	{
		if (s.Data.ContainsKey(K(b, what))) return Get(s, K(b, what), def);
		return Get(s, b.Category + "." + what, def);
	}
	internal static int Quality(PlayerState s, BusinessState b) => GetB(s, b, "quality", 60);
	internal static int Care(PlayerState s, BusinessState b) => GetB(s, b, "care", 70);
	internal static bool Packed(PlayerState s, BusinessState b) => s.Data.TryGetValue(K(b, "pack"), out string v) ? v == "1" : s.Data.ContainsKey(b.Category + ".pack");

	internal static float PriceMul(PlayerState s, BusinessState b)
	{
		if (b == null) return 1f;
		string cat = b.Category;
		float m = 1f;
		if (OwnerPicks.Mech(cat, "quality")) m *= 0.8f + Quality(s, b) * 0.004f;
		if (OwnerPicks.Mech(cat, "chain") && Packed(s, b)) m *= 1.15f * 0.95f;
		m *= WarehouseHeat.Market(s, b.Id, cat);
		return m;
	}

	internal static void Tick(PlayerState s)
	{
		if (s == null || Game.GameTime < nextAt) return;
		nextAt = Game.GameTime + 60000;
		var rnd = new Random();
		foreach (BusinessState b in s.Businesses.Values.Where(x => x.Owned && IsProduct(x.Category)))
		{
			string cat = b.Category;
			if (OwnerPicks.Mech(cat, "grow"))
			{
				int care = Care(s, b) - 1;
				Set(s, K(b, "care"), care);
				if (care == 25) Notification.PostTicker("~y~Ферма:~s~ растениям нужен уход (полив и удобрения) — F3 → Бизнесы.", isImportant: true);
			}
			if (!OwnerPicks.Mech(cat, "quality")) continue;
			int target = 45 + (b.EquipmentLevel > 0 ? 25 : 0) + (b.Staff > 0 ? 15 : 0) + (b.Supplies < 10 ? -20 : 0) + LaptopApps.StaffBonus(s, b) / 2;
			if (OwnerPicks.Mech(cat, "grow")) target += (Care(s, b) - 50) / 2;
			target = Math.Max(10, Math.Min(100, target + rnd.Next(-3, 4)));
			int q = Quality(s, b);
			if (q != target) Set(s, K(b, "quality"), q + Math.Sign(target - q));
		}
	}

	internal static string Tend(PlayerState s, BusinessState b)
	{
		string cat = b.Category;
		if (!BusinessBank.Need(GssiLedger.KeyOf(b), 5000)) return "Нужно $5 000";
		s.Bank = Game.Player.Money;
		Set(s, K(b, "care"), 100);
		GssiLedger.Expense(b, 5000, "Уход за растениями");
		return "Полито и удобрено — растения в порядке";
	}

	internal static string TogglePack(PlayerState s, BusinessState b)
	{
		if (Packed(s, b)) { s.Data[K(b, "pack")] = "0"; return "Упаковка выключена"; }
		s.Data[K(b, "pack")] = "1";
		return "Упаковка включена: +15% к цене, 5% на упаковку";
	}

	internal static void Seed(PlayerState s, BusinessState b)
	{
		if (s == null || b == null) return;
		if (!s.Data.ContainsKey(K(b, "quality"))) s.Data[K(b, "quality")] = "60";
		if (!s.Data.ContainsKey(K(b, "care"))) s.Data[K(b, "care")] = "70";
		if (!s.Data.ContainsKey(K(b, "pack"))) s.Data[K(b, "pack")] = "0";
	}

	private static int Get(PlayerState s, string key, int def) => s.Data.TryGetValue(key, out string v) && int.TryParse(v, out int n) ? n : def;

	private static void Set(PlayerState s, string key, int v) => s.Data[key] = Math.Max(0, Math.Min(100, v)).ToString(CultureInfo.InvariantCulture);
}
