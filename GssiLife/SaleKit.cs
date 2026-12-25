using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GTA;
using GTA.Native;
using GSSI.Property;

namespace GssiLife;

internal static class SaleKit
{
	internal const int Pct = 70;

	internal static long Share(long price) => Math.Max(0L, price) * Pct / 100;

	internal static string Money(long v) => "$" + v.ToString("N0", CultureInfo.InvariantCulture);

	private static PlayerState St => GssiLifeScript.Instance?.StateForMenu;

	internal static string Outside()
	{
		try
		{
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists()) return "Подождите, игра загружается";
			if (Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle) != 0) return "Сначала выйдите из помещения на улицу";
		}
		catch { }
		return null;
	}

	internal static string CanReceive(PlayerState st, long v)
	{
		if (st == null) return "Мод ещё загружается";
		if (st.Bank + v > int.MaxValue) return "Ваш баланс не может принять всю сумму продажи";
		return null;
	}

	internal static void Persist()
	{
		try { GssiLifeScript.Instance?.SaveNow(); } catch { }
		try { File.WriteAllText(Path.Combine(Path.GetDirectoryName(typeof(SaleKit).Assembly.Location), "GssiLife", "do_save.txt"), "1"); } catch { }
	}

	private static long ReadLong(PlayerState st, string key)
	{
		try { return st.Data.TryGetValue(key, out string v) && long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out long n) && n > 0 ? n : 0; }
		catch { return 0; }
	}

	internal static string SnapOf(VehicleData d)
	{
		if (d == null) return null;
		var s = new VehicleSnapshot();
		s.ModelHash = d.Model;
		s.Plate = d.Plate ?? "";
		s.Primary = d.Primary; s.Secondary = d.Secondary; s.Pearl = d.Pearl; s.WheelColor = d.WheelColor;
		s.WheelType = d.WheelType; s.WindowTint = d.WindowTint; s.Livery = d.Livery;
		if (d.Toggles != null)
		{
			if (d.Toggles.Length > 1) s.Turbo = d.Toggles[1];
			if (d.Toggles.Length > 5) s.Xenon = d.Toggles[5];
		}
		if (d.Neon != null && d.Neon.Length >= 4) { s.NeonL = d.Neon[0]; s.NeonR = d.Neon[1]; s.NeonF = d.Neon[2]; s.NeonB = d.Neon[3]; }
		if (d.NeonRgb != null && d.NeonRgb.Length >= 3) { s.NeonR8 = d.NeonRgb[0]; s.NeonG8 = d.NeonRgb[1]; s.NeonB8 = d.NeonRgb[2]; }
		if (d.Mods != null)
			for (int i = 0; i < d.Mods.Length; i++)
				if (d.Mods[i] >= 0 && (i < 17 || i > 22)) s.Mods[i] = d.Mods[i];
		return s.Serialize();
	}

	private static string GarageToImpound(PlayerState st, string key, string what, bool apply, out int count)
	{
		count = 0;
		string raw;
		if (!st.Data.TryGetValue(key, out raw) || string.IsNullOrEmpty(raw)) return null;
		var cars = new List<string[]>();
		foreach (string line in raw.Split('\n'))
		{
			string[] f = line.Split('|');
			if (f.Length < 5 || string.IsNullOrWhiteSpace(f[4])) continue;
			string label = "Машина из гаража";
			try
			{
				VehicleSnapshot sn = VehicleSnapshot.Deserialize(f[4]);
				string nm = Function.Call<string>(Hash.GET_DISPLAY_NAME_FROM_VEHICLE_MODEL, sn.ModelHash);
				if (!string.IsNullOrEmpty(nm) && nm != "NULL") { string loc = Game.GetLocalizedString(nm); label = string.IsNullOrEmpty(loc) || loc == "NULL" ? nm : loc; }
			}
			catch { }
			cars.Add(new[] { f[4], label });
		}
		count = cars.Count;
		if (cars.Count == 0) { if (apply) st.Data.Remove(key); return null; }
		int free = ImpoundScript.LotFree;
		if (free < 0) return "Штрафплощадка ещё загружается — попробуйте через пару секунд";
		if (free < cars.Count) return what + ": машин " + cars.Count + ", а на штрафплощадке места " + free + ". Сначала заберите машины из гаража";
		if (!apply) return null;
		if (!ImpoundScript.Deposit(cars)) return "Не вышло перевезти машины на штрафплощадку — продажа отменена";
		st.Data.Remove(key);
		return null;
	}

	internal static long IslandValue() => IslandMansion.Owned ? Share(IslandMansion.Price) : -1L;

	internal static string IslandSell()
	{
		PlayerState st = St;
		if (st == null) return "Мод ещё загружается";
		if (!IslandMansion.Owned) return "Особняк уже не ваш";
		string r = Outside();
		if (r != null) return r;
		long inSafe = IslandMansion.SafeBalance(st);
		long v = Share(IslandMansion.Price) + inSafe;
		if ((r = CanReceive(st, v)) != null) return r;
		st.Data.Remove(IslandMansion.Key);
		st.Data.Remove(IslandMansion.SafeKey);
		st.Bank += v;
		GssiLog.Write("map sell: особняк Эль Рубио продан за " + Share(IslandMansion.Price) + " (+ сейф " + inSafe + ")");
		Persist();
		return "Особняк Эль Рубио продан за " + Money(Share(IslandMansion.Price)) + (inSafe > 0 ? " (+ " + Money(inSafe) + " из сейфа)" : "");
	}

	internal static long CityValue(string id)
	{
		CityPlaces.Spot sp = CityPlaces.Find(id);
		return sp != null && CityPlaces.Owned(id) ? Share(sp.Price) : -1L;
	}

	internal static string CitySell(string id)
	{
		PlayerState st = St;
		CityPlaces.Spot sp = CityPlaces.Find(id);
		if (st == null || sp == null) return "Мод ещё загружается";
		if (!CityPlaces.Owned(id)) return "Это место уже не ваше";
		string r = Outside();
		if (r != null) return r;
		long safeBack = 0;
		string safeKey = id == "solomon" ? CityPlaces.Pfx + "solomon.safe" : id == "penthouse" ? CityPlaces.Pfx + "casinopent.safe" : null;
		if (safeKey != null) safeBack = ReadLong(st, safeKey);
		long v = Share(sp.Price) + safeBack;
		if ((r = CanReceive(st, v)) != null) return r;
		int cars = 0;

		string carKey = id == "highlife" ? CityPlaces.Pfx + "highlife.cars" : id == "penthouse" ? "casinogarage.cars" : null;
		if (carKey != null && (r = GarageToImpound(st, carKey, sp.Name, false, out cars)) != null) return r;
		if (carKey != null && (r = GarageToImpound(st, carKey, sp.Name, true, out cars)) != null) return r;
		st.Data.Remove(CityPlaces.KeyOf(id));
		st.Data.Remove(CityPlaces.Pfx + id + ".day");
		if (safeKey != null) st.Data.Remove(safeKey);
		long toCeo = id == "bahama" ? BusinessBank.MoveSafeToCeo(CityPlaces.BahamaBizId, "Продан клуб: деньги из его сейфа перенесены в сейф CEO") : 0;
		st.Bank += v;
		GssiLog.Write("map sell: " + id + " продано за " + Share(sp.Price) + (safeBack > 0 ? " (+ сейф " + safeBack + ")" : "") + ", машин на штрафплощадку " + cars + (toCeo > 0 ? ", из сейфа клуба в сейф CEO " + toCeo : ""));
		Persist();
		return sp.Name + " продано за " + Money(Share(sp.Price)) + (safeBack > 0 ? " (+ " + Money(safeBack) + " из сейфа)" : "") + (cars > 0 ? ". Машин на штрафплощадке (Дэвис): " + cars : "");
	}

	internal static long SawmillValue() => Sawmill.Owned() ? Share(Sawmill.Price) : -1L;

	internal static string SawmillSell()
	{
		PlayerState st = St;
		if (st == null) return "Мод ещё загружается";
		if (!Sawmill.Owned()) return "Лесопилка уже не ваша";
		string r = Outside();
		if (r != null) return r;
		long v = Share(Sawmill.Price);
		if ((r = CanReceive(st, v)) != null) return r;
		st.Data.Remove(Sawmill.Pfx + "owned");
		st.Data.Remove(Sawmill.KeyDay);
		long toCeo = BusinessBank.MoveSafeToCeo(Sawmill.BizId, "Продана лесопилка: деньги из её сейфа перенесены в сейф CEO");
		st.Bank += v;
		GssiLog.Write("map sell: лесопилка продана за " + v + (toCeo > 0 ? ", из сейфа в сейф CEO " + toCeo : ""));
		Persist();
		return Sawmill.Name + " продана за " + Money(v);
	}

	internal static long ShowroomValue() => Showroom.Owned() ? Share(Showroom.Price) : -1L;

	internal static string ShowroomSell()
	{
		PlayerState st = St;
		if (st == null) return "Мод ещё загружается";
		if (!Showroom.Owned()) return "Автосалон уже не ваш";
		string r = Outside();
		if (r != null) return r;
		long v = Share(Showroom.Price);
		if ((r = CanReceive(st, v)) != null) return r;
		st.Data.Remove(Showroom.KeyOwned);
		st.Data.Remove(Showroom.KeyDay);
		long toCeo = BusinessBank.MoveSafeToCeo(Showroom.BizId, "Продан автосалон: деньги из его сейфа перенесены в сейф CEO");
		st.Bank += v;
		GssiLog.Write("map sell: автосалон продан за " + v + (toCeo > 0 ? ", из сейфа в сейф CEO " + toCeo : "") + " (личные машины, купленные в салоне, остаются у владельца)");
		Persist();
		return Showroom.Name + " продан за " + Money(v);
	}

	internal static long HomeValue(PlayerState st, string cat, string offerId, long listPrice)
	{
		if (st == null || StoryBiz.StoryOwned(cat)) return -1L;
		if (!st.Businesses.TryGetValue(offerId, out BusinessState b) || !b.Owned) return -1L;
		return Share(b.PaidPrice > 0 ? b.PaidPrice : listPrice);
	}

	internal static string HomeSell(PlayerState st, string cat, string offerId, long listPrice)
	{
		if (st == null) return "Мод ещё загружается";
		if (StoryBiz.StoryOwned(cat)) return "Это ваш дом по сюжету — он не продаётся";
		if (!st.Businesses.TryGetValue(offerId, out BusinessState b) || !b.Owned) return "Дом уже не ваш";
		string r = Outside();
		if (r != null) return r;
		long v = Share(b.PaidPrice > 0 ? b.PaidPrice : listPrice);
		if ((r = CanReceive(st, v)) != null) return r;
		b.Owned = false;
		b.Active = false;
		try { HeroHomes.SetRespawn(st, cat, false); } catch { }
		try { BusinessBank.OnBusinessSold(b); } catch { }
		st.Bank += v;
		GssiLog.Write("map sell: дом героя " + cat + " продан за " + v);
		Persist();
		return StoryBiz.Name(cat) + " продан за " + Money(v);
	}
}
