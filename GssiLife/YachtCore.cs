using System;
using System.Globalization;
using GTA;
using GTA.Math;
using GTA.UI;

namespace GssiLife;

internal sealed class YachtConfig
{
	internal int Model;
	internal int Fitting;
	internal int Light = YachtData.FreeLight;
	internal int Colour;
	internal int Flag = 1;
	internal string Name = "Galaxy Super Yacht";

	internal YachtConfig Copy() => (YachtConfig)MemberwiseClone();

	internal bool Valid()
	{
		return Colour >= 0 && Colour <= 15 && Light >= 0 && Light <= 7 && Flag >= 0 && Flag <= 45 && Model >= 0 && Model <= 2 && Fitting >= 0 && Fitting <= 1;
	}

	public override string ToString() => YachtData.ModelNames[Model] + ", " + YachtData.FittingNames[Fitting] + ", " + YachtData.LightNames[Light] + ", " + YachtData.ColourNames[Colour] + ", флаг " + Flag + ", «" + Name + "»";
}

internal static class YachtCore
{

	internal static int Version;

	internal static bool Owned(PlayerState s) => s != null && Get(s, "yacht.owned", 0) == 1;

	internal static int Location(PlayerState s) => YachtData.Clamp(Get(s, "yacht.loc", 0), 0, YachtData.Count - 1);

	internal static YachtConfig Config(PlayerState s)
	{
		YachtConfig c = new YachtConfig
		{
			Model = YachtData.Clamp(Get(s, "yacht.model", 0), 0, 2),
			Fitting = YachtData.Clamp(Get(s, "yacht.fit", 0), 0, 1),
			Light = YachtData.Clamp(Get(s, "yacht.light", YachtData.FreeLight), 0, 7),
			Colour = YachtData.Clamp(Get(s, "yacht.color", 0), 0, 15),
			Flag = YachtData.Clamp(Get(s, "yacht.flag", 1), 0, 45)
		};
		if (s.Data.TryGetValue("yacht.name", out string n) && !string.IsNullOrWhiteSpace(n)) c.Name = n;
		return c;
	}

	internal static string Summary(PlayerState s)
	{
		if (!Owned(s)) return "Яхты нет. Купить — сайт Docktease (интернет игры).";
		int loc = Location(s);
		return "«" + Config(s).Name + "» (" + YachtData.ModelNames[Config(s).Model] + "), стоит: " + YachtData.ZoneNames[YachtData.ZoneOf(loc)] + " (место " + loc + ")";
	}

	internal static int Price(PlayerState s, YachtConfig n)
	{
		if (!Owned(s))
		{
			int p = YachtData.ModelPrice[n.Model];
			if (n.Fitting == 1) p += YachtData.FittingPrice[1];
			if (n.Light != YachtData.FreeLight) p += YachtData.LightPrice[n.Light];
			if (n.Colour != 0) p += YachtData.ColourPrice[n.Colour];
			return p;
		}
		YachtConfig o = Config(s);
		int sum = 0;
		if (n.Model != o.Model) sum += YachtData.ModelModPrice[n.Model];
		if (n.Fitting != o.Fitting) sum += YachtData.FittingPrice[n.Fitting];
		if (n.Light != o.Light) sum += YachtData.LightPrice[n.Light];
		if (n.Colour != o.Colour) sum += YachtData.ColourPrice[n.Colour];
		if (n.Flag != o.Flag) sum += YachtData.FlagPrice;
		if (!string.IsNullOrWhiteSpace(n.Name) && n.Name != o.Name) sum += YachtData.NamePrice;
		return sum;
	}

	internal static string Buy(PlayerState s, YachtConfig n, Action save)
	{
		if (s == null) return "Нет сохранения игры.";
		if (!n.Valid()) return "Неверный выбор на сайте.";
		bool had = Owned(s);
		int price = Price(s, n);
		if (had && price == 0 && n.Name == Config(s).Name) return "Ничего не изменилось — это и есть ваша яхта.";
		long money = GssiEconomy.Money;
		if (money < price) return "Не хватает денег: нужно $" + price.ToString("N0") + ", есть $" + money.ToString("N0") + ".";
		GssiEconomy.Money = money - price;
		if (!had)
		{

			int zone = YachtData.NearestZone(Game.Player.Character.Position);
			Set(s, "yacht.loc", YachtData.ZoneLocations(zone)[0]);
			Set(s, "yacht.owned", 1);
		}
		Set(s, "yacht.model", n.Model);
		Set(s, "yacht.fit", n.Fitting);
		Set(s, "yacht.light", n.Light);
		Set(s, "yacht.color", n.Colour);
		Set(s, "yacht.flag", n.Flag);
		if (!string.IsNullOrWhiteSpace(n.Name)) s.Data["yacht.name"] = n.Name.Trim();
		Set(s, "yacht.paid", Get(s, "yacht.paid", 0) + price);
		Version++;
		try { save?.Invoke(); } catch (Exception ex) { GssiLog.Write("yacht: save " + ex.Message); }
		GssiLog.Write("yacht: " + (had ? "renovated" : "bought") + " for " + price + " -> " + Config(s) + " loc " + Location(s));
		int loc = Location(s);
		if (!had)
		{

			Notification.PostTicker("~b~Капитан Брендан Дарси:~s~ Поздравляю с покупкой супер-яхты «" + Config(s).Name + "»! Она стоит на якоре: " + YachtData.ZoneNames[YachtData.ZoneOf(loc)] + ". Ждём вас на борту.", isImportant: true);
		}
		else
		{
			Notification.PostTicker("~g~Яхта «" + Config(s).Name + "» переделана~s~ за $" + price.ToString("N0") + ".", isImportant: true);
		}
		return null;
	}

	internal static string Move(PlayerState s, int loc, Action save)
	{
		if (!Owned(s)) return "Яхты нет.";
		if (loc < 0 || loc >= YachtData.Count) return "Нет такого места.";
		if (loc == Location(s)) return "Яхта уже здесь.";
		long money = GssiEconomy.Money;
		if (money < YachtData.MovePrice) return "Не хватает денег на перегон ($" + YachtData.MovePrice.ToString("N0") + ").";
		GssiEconomy.Money = money - YachtData.MovePrice;
		Set(s, "yacht.loc", loc);
		Version++;
		try { save?.Invoke(); } catch (Exception ex) { GssiLog.Write("yacht: save " + ex.Message); }
		GssiLog.Write("yacht: moved to " + loc + " (" + YachtData.ZoneNames[YachtData.ZoneOf(loc)] + ")");
		return null;
	}

	internal static int Get(PlayerState s, string key, int def)
	{
		return s != null && s.Data.TryGetValue(key, out string v) && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? n : def;
	}

	internal static void Set(PlayerState s, string key, long v) => s.Data[key] = v.ToString(CultureInfo.InvariantCulture);
}
