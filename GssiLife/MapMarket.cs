using System;
using System.Collections.Generic;
using System.Linq;
using GTA.Math;

namespace GssiLife;

public static class MapMarket
{
	public sealed class Item
	{
		public string Category;
		public int Location;
		public string Name;
		public long Price;
		public bool Owned;
		public Vector3 Pos;
	}

	internal static PlayerState State;
	internal static Action<PropertyOffer, PurchaseOptions> BuySite;
	internal static Action SaveState;
	internal static Func<PropertyOffer, PurchaseOptions, PurchaseQuote> QuoteSite;

	private static IEnumerable<(string cat, int count)> Catalogs()
	{
		yield return ("ceo_office", OfficeCatalog.Names.Length);
		yield return ("bunker", BunkerCatalog.Sites.Length);
		yield return ("hangar", HangarCatalog.Sites.Length);
		yield return ("nightclub", NightclubCatalog.Sites.Length);
		yield return ("mc_clubhouse", ClubhouseCatalog.Addresses.Length);
		yield return ("auto_shop", AutoShopCatalog.Offers.Length);
		foreach (McFactoryCatalog.Factory f in McFactoryCatalog.Factories) yield return (f.Category, f.Sites.Length);
		foreach (PropertyDef d in PropertyRegistry.All) yield return (d.Category, d.Sites.Length);
	}

	internal static PropertyOffer Offer(string cat, int loc)
	{
		switch (cat)
		{
			case "ceo_office": return OfficeCatalog.Offer(loc);
			case "bunker": return BunkerCatalog.Offer(loc);
			case "hangar": return HangarCatalog.Offer(loc);
			case "nightclub": return NightclubCatalog.Offer(loc);
			case "mc_clubhouse": return ClubhouseCatalog.Offer(loc);
			case "auto_shop": return AutoShopCatalog.Offers[loc];
			case "mansion": return MansionCatalog.Offer(loc);
			case "acid_lab": return AcidCore.Offer();
		}
		McFactoryCatalog.Factory f = McFactoryCatalog.Factories.FirstOrDefault(x => x.Category == cat);
		if (f != null) return f.Offer(loc);
		PropertyDef d = PropertyRegistry.Find(cat);
		return d?.Offer(loc);
	}

	public static List<Item> Items()
	{
		var list = new List<Item>();
		if (State == null) return list;
		foreach (var c in Catalogs())
		{
			for (int i = 0; i < c.count; i++)
			{
				if (!OwnerPicks.Listed(c.cat, i)) continue;
				if (StoryBiz.StoryOwned(c.cat)) continue;
				if (!GangLink.PositionOf(c.cat, i, out Vector3 pos)) continue;
				PropertyOffer o;
				try { o = Offer(c.cat, i); } catch { continue; }
				if (o == null) continue;
				bool owned = State.Businesses.TryGetValue(o.Id, out BusinessState b) && b.Owned;
				list.Add(new Item { Category = c.cat, Location = i, Name = o.Name, Price = Price(c.cat, i, o), Owned = owned, Pos = pos });
			}
		}
		return list;
	}

	private static long Price(string cat, int loc, PropertyOffer o)
	{
		try
		{
			McFactoryCatalog.Factory f = McFactoryCatalog.Factories.FirstOrDefault(x => x.Category == cat);
			if (f != null) return McPurchases.Price(State, f, loc);
			var opts = new PurchaseOptions();
			OwnerPicks.ApplyTo(cat, opts);
			PurchaseQuote q = Market.Quote(State, o, opts, null);
			return q.Total;
		}
		catch { return o.BasePrice; }
	}

	public static string Buy(Item it)
	{
		if (State == null) return "Бизнесы ещё загружаются";
		if (it.Owned) return "Уже ваш";
		if (StoryBiz.StoryOwned(it.Category)) return "Это ваш дом по сюжету (Ваш (сюжет))";
		McFactoryCatalog.Factory f = McFactoryCatalog.Factories.FirstOrDefault(x => x.Category == it.Category);
		if (f != null)
		{
			if (McPurchases.Owned(State, "mc_clubhouse") == null) return "Сначала купите байкерский клуб";
			bool ok = McPurchases.TryBuy(State, f, it.Location, () => SaveState?.Invoke());
			if (ok) GssiEconomyHooks.Bought(it.Category);
			return ok ? it.Name + " куплен" : "Не удалось купить (деньги, территория банды или идёт продажа)";
		}
		PropertyOffer o = Offer(it.Category, it.Location);
		if (o == null) return "Нет такого предложения";
		var opts = new PurchaseOptions();
		OwnerPicks.ApplyTo(it.Category, opts);
		if (QuoteSite != null) QuoteSite(o, opts);
		BuySite?.Invoke(o, opts);
		return null;
	}
}

internal static class GssiEconomyHooks
{
	internal static void Bought(string category) => GssiLog.Write("map market: bought " + category);
}
