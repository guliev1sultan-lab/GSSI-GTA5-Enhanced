using System;
using System.Collections.Generic;

namespace GssiLife;

public static class Market
{
	public static long OptionsPrice(string category, PurchaseOptions options)
	{
		switch (category)
		{
		case "auto_shop":
			return AutoShopCatalog.OptionsPrice(options);
		case "ceo_office":
			return OfficeCatalog.OptionsPrice(options);
		case "mc_clubhouse":
			return ClubhouseCatalog.OptionsPrice(options);
		case "bunker":
			return BunkerCatalog.OptionsPrice(options);
		case "hangar":
			return HangarCatalog.OptionsPrice(options);
		case "nightclub":
			return NightclubCatalog.OptionsPrice(options);
		case "mansion":
			return MansionCatalog.OptionsPrice(options);
		default:
		{
			long num = PropertyRegistry.OptionsPrice(category, options);
			if (num >= 0)
			{
				return num;
			}
			return OptionsPrice(options);
		}
		}
	}

	public static long OptionsPrice(PurchaseOptions options)
	{
		return (long)options.InteriorStyle * 75000L + (long)options.Decor * 50000L + (long)options.GarageLevel * 250000L + (long)options.Staff * 150000L + (long)options.EquipmentLevel * 500000L + (long)options.SecurityLevel * 350000L + (options.PersonalQuarters ? 220000 : 0);
	}

	public static PurchaseQuote Quote(PlayerState state, PropertyOffer offer, PurchaseOptions options, IDictionary<string, long> paidPrices)
	{
		PurchaseQuote purchaseQuote = new PurchaseQuote();
		purchaseQuote.BasePrice = offer.BasePrice;
		purchaseQuote.OptionsPrice = OptionsPrice(offer.Category, options);

		if (IsExclusive(offer))
		{
			foreach (BusinessState value2 in state.Businesses.Values)
			{
				if (!value2.Owned || !string.Equals(value2.Category, offer.Category, StringComparison.OrdinalIgnoreCase) || value2.Id == offer.Id)
				{
					continue;
				}
				purchaseQuote.ReplacedBusinessId = value2.Id;
				if (paidPrices != null && paidPrices.TryGetValue(value2.Id, out var value))
				{
					purchaseQuote.TradeInCredit = value / 2;
				}
				else
				{
					purchaseQuote.TradeInCredit = value2.PaidPrice / 2;
				}
				break;
			}
		}
		purchaseQuote.Total = Math.Max(0L, purchaseQuote.BasePrice + purchaseQuote.OptionsPrice - purchaseQuote.TradeInCredit);
		return purchaseQuote;
	}

	internal static bool IsExclusive(PropertyOffer offer)
	{
		return offer.Exclusive && PropertyRegistry.SingleOwner(offer.Category);
	}

	public static BusinessState Buy(PlayerState state, PropertyOffer offer, PurchaseOptions options, PurchaseQuote quote)
	{
		if (!GangLink.Quiet(offer.Category, offer.Location))
		{
			throw new InvalidOperationException("Район не вашей банды");
		}
		if (state.Bank < quote.Total)
		{
			throw new InvalidOperationException("Не хватает денег");
		}
		state.Bank -= quote.Total;
		BusinessState businessState = (IsExclusive(offer) ? state.BuyExclusive(offer.Id, offer.Category, offer.Location) : state.Business(offer.Id));
		businessState.Id = offer.Id;
		businessState.Category = offer.Category;
		businessState.Location = offer.Location;
		businessState.Owned = true;
		businessState.Active = true;
		businessState.InteriorStyle = options.InteriorStyle;
		businessState.Decor = options.Decor;
		businessState.GarageLevel = options.GarageLevel;
		businessState.Staff = options.Staff;
		businessState.EquipmentLevel = options.EquipmentLevel;
		businessState.SecurityLevel = options.SecurityLevel;
		businessState.PersonalQuarters = options.PersonalQuarters;
		businessState.PaidPrice = quote.BasePrice + quote.OptionsPrice;
		foreach (KeyValuePair<string, string> datum in options.Data)
		{
			state.Data[datum.Key] = datum.Value;
		}
		if (offer.Category == "ceo_office")
		{
			OfficeCatalog.ApplyGarageChoices(state, offer.Location);
		}
		return businessState;
	}

	internal static BusinessState CommitPurchase(PlayerState state, PropertyOffer offer, PurchaseOptions options, PurchaseQuote quote, Action<BusinessState> prepare, Action save)
	{
		if (!GangLink.CanBuy(offer.Category, offer.Location))
		{
			return null;
		}
		if (state.Businesses.TryGetValue(offer.Id, out var value) && value.Owned)
		{
			return null;
		}
		long bank = state.Bank;
		Dictionary<string, BusinessState> dictionary = new Dictionary<string, BusinessState>(state.Businesses.Comparer);
		foreach (KeyValuePair<string, BusinessState> business in state.Businesses)
		{
			dictionary.Add(business.Key, business.Value.Copy());
		}
		Dictionary<string, string> dictionary2 = new Dictionary<string, string>(state.Data, state.Data.Comparer);
		try
		{
			BusinessState businessState = Buy(state, offer, options, quote);
			prepare?.Invoke(businessState);
			save();
			return businessState;
		}
		catch
		{
			state.Bank = bank;
			state.Businesses.Clear();
			foreach (KeyValuePair<string, BusinessState> item in dictionary)
			{
				state.Businesses.Add(item.Key, item.Value);
			}
			state.Data.Clear();
			foreach (KeyValuePair<string, string> item2 in dictionary2)
			{
				state.Data.Add(item2.Key, item2.Value);
			}
			throw;
		}
	}
}
