using System;
using System.Collections.Generic;
using System.Globalization;
using GTA;

namespace GssiLife;

internal static class KosatkaCore
{
	internal const long BasePrice = 2200000L;
	internal const long ColorPrice = 75000L;
	internal const long FlagPrice = 25000L;

	internal const int AddMissiles = 0;
	internal const int AddSonar = 1;
	internal const int AddWorkshop = 2;
	internal const int AddSparrow = 3;
	internal const int AddAvisa = 4;

	internal static readonly long[] AddOnPrices = new long[5] { 1900000L, 1200000L, 350000L, 1815000L, 1545000L };

	internal static readonly string[] AddOnNames = new string[5] { "Управляемые ракеты", "Сонар", "Мастерская оружия", "Вертолёт Sparrow", "Мини-подлодка Kraken Avisa" };

	internal static readonly string[] AddOnInfo = new string[5]
	{
		"Пульт ракет у штурвала (с рубки лодки)",
		"Сонар: сокровища и обломки на карте рядом с лодкой",
		"Мастерская оружия в нижнем отсеке (вместо гауптвахты)",
		"Вертолёт Sparrow на площадке над рубкой",
		"Мини-подлодка Avisa в Moon Pool"
	};

	internal static readonly int[,] Paint = new int[16, 2]
	{
		{ 21, 46 }, { 13, 25 }, { 59, 46 }, { 86, 46 }, { 87, 84 }, { 86, 60 }, { 113, 46 }, { 24, 46 },
		{ 84, 84 }, { 24, 124 }, { 60, 60 }, { 126, 46 }, { 12, 12 }, { 87, 87 }, { 39, 39 }, { 121, 121 }
	};

	internal static readonly string[] Flags = new string[46]
	{
		"Шотландия", "США", "Франция", "Италия", "Швеция", "Аргентина", "Евросоюз", "Финляндия", "Нидерланды", "Португалия",
		"Южная Корея", "Австралия", "Германия", "Швейцария", "Бельгия", "Турция", "Китай", "Венгрия", "Новая Зеландия", "Пуэрто-Рико",
		"Бразилия", "Япония", "Ямайка", "Мексика", "Ирландия", "Хорватия", "Израиль", "Нигерия", "Словакия", "Испания",
		"Колумбия", "Австрия", "Уэльс", "Чехия", "Лихтенштейн", "Палестина", "ЮАР", "Канада", "Великобритания", "Норвегия",
		"Россия", "Англия", "Дания", "Мальта", "Польша", "Словения"
	};

	internal static string ColorName(int i)
	{
		return i == 0 ? "Окраска 1 (стандарт)" : "Окраска " + (i + 1);
	}

	private static int I(PlayerState s, string k, int d)
	{
		string v;
		int r;
		return (s != null && s.Data.TryGetValue(k, out v) && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out r)) ? r : d;
	}

	private static float F(PlayerState s, string k)
	{
		string v;
		float r;
		return (s != null && s.Data.TryGetValue(k, out v) && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out r)) ? r : 0f;
	}

	private static void Set(PlayerState s, string k, int v)
	{
		s.Data[k] = v.ToString(CultureInfo.InvariantCulture);
	}

	internal static bool Owned(PlayerState s) => I(s, "kosatka.owned", 0) != 0;

	internal static int Color(PlayerState s) => Math.Max(0, Math.Min(15, I(s, "kosatka.color", 0)));

	internal static int Flag(PlayerState s) => Math.Max(0, Math.Min(45, I(s, "kosatka.flag", 0)));

	internal static bool Has(PlayerState s, int addOn) => (I(s, "kosatka.addons", 0) & (1 << addOn)) != 0;

	internal static bool Out(PlayerState s) => I(s, "kosatka.out", 0) != 0;

	internal static GTA.Math.Vector3 Position(PlayerState s) => new GTA.Math.Vector3(F(s, "kosatka.x"), F(s, "kosatka.y"), F(s, "kosatka.z"));

	internal static float Heading(PlayerState s) => F(s, "kosatka.h");

	internal static void SetOut(PlayerState s, bool on, GTA.Math.Vector3 at, float heading)
	{
		Set(s, "kosatka.out", on ? 1 : 0);
		s.Data["kosatka.x"] = at.X.ToString(CultureInfo.InvariantCulture);
		s.Data["kosatka.y"] = at.Y.ToString(CultureInfo.InvariantCulture);
		s.Data["kosatka.z"] = at.Z.ToString(CultureInfo.InvariantCulture);
		s.Data["kosatka.h"] = heading.ToString(CultureInfo.InvariantCulture);
	}

	internal static long PurchasePrice(int color, bool[] addOns)
	{
		long sum = BasePrice + (color > 0 ? ColorPrice : 0);
		for (int i = 0; i < AddOnPrices.Length; i++)
		{
			if (addOns != null && i < addOns.Length && addOns[i])
			{
				sum += AddOnPrices[i];
			}
		}
		return sum;
	}

	private static void Pay(PlayerState s, long price, Action change, Action save)
	{
		if (s == null) throw new ArgumentNullException("s");
		s.Bank = Game.Player.Money;
		if (s.Bank < price)
		{
			throw new InvalidOperationException("Не хватает денег: нужно $" + price.ToString("N0") + ", есть $" + s.Bank.ToString("N0") + ".");
		}
		Dictionary<string, string> before = new Dictionary<string, string>(s.Data);
		long bank = s.Bank;
		s.Bank -= price;
		change();
		try
		{
			save?.Invoke();
		}
		catch
		{
			s.Bank = bank;
			s.Data.Clear();
			foreach (KeyValuePair<string, string> kv in before) s.Data[kv.Key] = kv.Value;
			throw;
		}
		Game.Player.Money = (int)Math.Min(int.MaxValue, Math.Max(0L, s.Bank));
		GssiLog.Write("kosatka: paid " + price + ", bank " + s.Bank);
	}

	internal static void Purchase(PlayerState s, int color, int flag, bool[] addOns, Action save)
	{
		if (Owned(s))
		{
			throw new InvalidOperationException("Kosatka уже куплена — владеть можно только одной.");
		}
		if (color < 0 || color > 15) throw new ArgumentOutOfRangeException("color");
		if (flag < 0 || flag > 45) throw new ArgumentOutOfRangeException("flag");
		long price = PurchasePrice(color, addOns);
		Pay(s, price, delegate
		{
			Set(s, "kosatka.owned", 1);
			Set(s, "kosatka.color", color);
			Set(s, "kosatka.flag", flag);
			int bits = 0;
			for (int i = 0; i < AddOnPrices.Length; i++)
			{
				if (addOns != null && i < addOns.Length && addOns[i]) bits |= 1 << i;
			}
			Set(s, "kosatka.addons", bits);
			Set(s, "kosatka.out", 0);
			s.Data["kosatka.paid"] = price.ToString(CultureInfo.InvariantCulture);
		}, save);
		GssiLog.Write("kosatka: bought color " + color + " flag " + flag + " addons " + I(s, "kosatka.addons", 0) + " for " + price);
	}

	internal static void BuyAddOn(PlayerState s, int addOn, Action save)
	{
		if (!Owned(s)) throw new InvalidOperationException("Сначала купите Kosatka.");
		if (addOn < 0 || addOn >= AddOnPrices.Length) throw new ArgumentOutOfRangeException("addOn");
		if (Has(s, addOn)) throw new InvalidOperationException("Уже установлено.");
		Pay(s, AddOnPrices[addOn], delegate
		{
			Set(s, "kosatka.addons", I(s, "kosatka.addons", 0) | (1 << addOn));
		}, save);
		GssiLog.Write("kosatka: add-on " + addOn + " bought");
	}

	internal static void BuyColor(PlayerState s, int color, Action save)
	{
		if (!Owned(s)) throw new InvalidOperationException("Сначала купите Kosatka.");
		if (color < 0 || color > 15) throw new ArgumentOutOfRangeException("color");
		if (color == Color(s)) return;
		Pay(s, ColorPrice, delegate { Set(s, "kosatka.color", color); }, save);
	}

	internal static void BuyFlag(PlayerState s, int flag, Action save)
	{
		if (!Owned(s)) throw new InvalidOperationException("Сначала купите Kosatka.");
		if (flag < 0 || flag > 45) throw new ArgumentOutOfRangeException("flag");
		if (flag == Flag(s)) return;
		Pay(s, FlagPrice, delegate { Set(s, "kosatka.flag", flag); }, save);
	}
}
