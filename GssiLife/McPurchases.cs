using System;

namespace GssiLife;

internal static class McPurchases
{
	internal enum Upgrade
	{
		Equipment,
		Staff,
		Security
	}

	public static BusinessState Owned(PlayerState state, string category)
	{
		McFactoryCatalog.Factory f = Factory(category);
		if (f != null)
		{
			return BusinessKit.Owned(state, category, f.Sites.Length, (int i) => f.Sites[i].Entrance);
		}
		foreach (BusinessState value in state.Businesses.Values)
		{
			if (value.Owned && value.Category == category)
			{
				return value;
			}
		}
		return null;
	}

	private static readonly System.Collections.Generic.Dictionary<string, string> remotePick = new System.Collections.Generic.Dictionary<string, string>();

	internal static BusinessState Remote(PlayerState state, string category)
	{
		McFactoryCatalog.Factory f = Factory(category);
		if (f == null) return Owned(state, category);
		var list = BusinessKit.All(state, category, f.Sites.Length);
		if (list.Count == 0) return null;
		if (remotePick.TryGetValue(category, out string id))
		{
			BusinessState c = list.Find(x => x.Id == id);
			if (c != null) return c;
		}
		return list[0];
	}

	internal static void NextRemote(PlayerState state, string category)
	{
		McFactoryCatalog.Factory f = Factory(category);
		if (f == null) return;
		var list = BusinessKit.All(state, category, f.Sites.Length);
		if (list.Count < 2) return;
		BusinessState cur = Remote(state, category);
		int i = list.IndexOf(cur);
		remotePick[category] = list[(i + 1) % list.Count].Id;
	}

	internal static McFactoryCatalog.Factory Factory(string category)
	{
		foreach (McFactoryCatalog.Factory f in McFactoryCatalog.Factories)
		{
			if (f.Category == category)
			{
				return f;
			}
		}
		return null;
	}

	internal static bool Mine(PlayerState state, BusinessState b)
	{
		if (b == null || !b.Owned || state == null || !state.Businesses.TryGetValue(b.Id, out var v) || v != b)
		{
			return false;
		}
		McFactoryCatalog.Factory f = Factory(b.Category);
		return f == null || (b.Location >= 0 && b.Location < f.Sites.Length);
	}

	private static BusinessState OwnedAt(PlayerState state, string category, int location)
	{
		foreach (BusinessState v in state.Businesses.Values)
		{
			if (v.Owned && v.Category == category && v.Location == location)
			{
				return v;
			}
		}
		return null;
	}

	public static long Price(PlayerState state, McFactoryCatalog.Factory factory, int location)
	{
		PropertyOffer propertyOffer = factory.Offer(location);
		if (!PropertyRegistry.SingleOwner(factory.Category))
		{

			return (OwnedAt(state, factory.Category, location) != null) ? 0L : propertyOffer.BasePrice;
		}
		BusinessState businessState = Owned(state, factory.Category);
		if (businessState == null || businessState.Location < 0 || businessState.Location >= factory.Sites.Length)
		{
			return propertyOffer.BasePrice;
		}
		if (businessState.Location == location)
		{
			return 0L;
		}
		return Math.Max(0L, propertyOffer.BasePrice - (long)factory.Sites[businessState.Location].Price / 2L);
	}

	public static bool TryBuy(PlayerState state, McFactoryCatalog.Factory factory, int location, Action save)
	{
		if (Owned(state, "mc_clubhouse") == null)
		{
			return false;
		}
		if (!GangLink.CanBuy(factory.Category, location))
		{
			return false;
		}
		PropertyOffer propertyOffer = factory.Offer(location);

		bool single = PropertyRegistry.SingleOwner(factory.Category);
		if (!single && OwnedAt(state, factory.Category, location) != null)
		{
			return false;
		}
		BusinessState businessState = single ? Owned(state, factory.Category) : null;
		McSales.Job job = McSales.Read(state);
		if (businessState != null && (businessState.Location == location || McSupplies.Remaining(state, businessState) > 0 || (job != null && job.BusinessId == businessState.Id) || McRaids.Active(state, businessState.Id)))
		{
			return false;
		}
		long num = Price(state, factory, location);
		long bank = state.Bank;
		if (bank < num)
		{
			return false;
		}
		state.Businesses.TryGetValue(propertyOffer.Id, out var value);
		BusinessState businessState2 = new BusinessState();
		businessState2.Id = propertyOffer.Id;
		businessState2.Category = propertyOffer.Category;
		businessState2.Owned = true;
		businessState2.Active = true;
		businessState2.Location = location;
		businessState2.PaidPrice = propertyOffer.BasePrice;
		BusinessState businessState3 = businessState2;
		string key = McProduction.ProgressKey(businessState3);
		state.Data.TryGetValue(key, out var value2);
		state.Data.Remove(key);
		state.Businesses[propertyOffer.Id] = businessState3;
		if (value == null || !value.Owned) McExtras.Seed(state, businessState3);
		if (businessState != null)
		{
			businessState.Owned = false;
		}
		state.Bank = bank - num;
		try
		{
			save();
		}
		catch
		{
			state.Bank = bank;
			if (businessState != null)
			{
				businessState.Owned = true;
			}
			if (value == null)
			{
				state.Businesses.Remove(propertyOffer.Id);
			}
			else
			{
				state.Businesses[propertyOffer.Id] = value;
			}
			if (value2 != null)
			{
				state.Data[key] = value2;
			}
			throw;
		}
		return true;
	}

	internal static bool TryBuyUpgrade(PlayerState state, McFactoryCatalog.Factory factory, BusinessState business, Upgrade upgrade, Action save)
	{
		if (business == null || business.Category != factory.Category || !Mine(state, business))
		{
			return false;
		}
		int num;
		int num2;
		Action<int> action;
		switch (upgrade)
		{
		case Upgrade.Equipment:
			num = business.EquipmentLevel;
			num2 = factory.EquipmentPrice;
			action = delegate(int value)
			{
				business.EquipmentLevel = value;
			};
			break;
		case Upgrade.Staff:
			num = business.Staff;
			num2 = factory.StaffPrice;
			action = delegate(int value)
			{
				business.Staff = value;
			};
			break;
		case Upgrade.Security:
			num = business.SecurityLevel;
			num2 = factory.SecurityPrice;
			action = delegate(int value)
			{
				business.SecurityLevel = value;
			};
			break;
		default:
			throw new ArgumentOutOfRangeException("upgrade");
		}
		if (num > 0 || !BusinessBank.CanSpend(GssiLedger.KeyOf(business), num2))
		{
			return false;
		}
		long bank = state.Bank;
		action(1);
		try
		{
			save();
		}
		catch
		{
			state.Bank = bank;
			action(num);
			throw;
		}
		GssiLedger.Expense(business, num2, "Улучшение цеха");
		return true;
	}
}
