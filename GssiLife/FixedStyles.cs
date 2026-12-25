namespace GssiLife;

internal static class FixedStyles
{
	internal const int AgencyTint = 3;

	private static bool hidden;

	internal static void HideChoices()
	{
		if (!hidden)
		{
			hidden = true;
			OfficeCatalog.PurchaseOptionsList[0].Hidden = true;
			NightclubCatalog.PurchaseOptionsList[0].Hidden = true;
			NightclubCatalog.PurchaseOptionsList[1].Hidden = true;
			AutoShopCatalog.PurchaseOptionsList[0].Hidden = true;
			HangarCatalog.PurchaseOptionsList[0].Hidden = true;
			HangarCatalog.PurchaseOptionsList[3].Hidden = true;
			BunkerCatalog.PurchaseOptionsList[0].Hidden = true;
			Hide("arcade", 0);
			Hide("agency", 3);
			Hide("salvage_yard", 0);
			Hide("bail_office", 0);
		}
	}

	private static void Hide(string category, int option)
	{
		PropertyDef propertyDef = PropertyRegistry.Find(category);
		if (propertyDef != null && option < propertyDef.Options.Length)
		{
			propertyDef.Options[option].Hidden = true;
		}
	}

	private static int SetNibble(int decor, int option, int value)
	{
		int num = option * 4;
		return (decor & ~(15 << num)) | ((value & 0xF) << num);
	}

	internal static bool Apply(BusinessState b)
	{
		if (b == null)
		{
			return false;
		}

		if (OwnerPicks.Loaded && OwnerPicks.Chosen(b.Category))
		{
			return OwnerPicks.ApplyFixed(b);
		}
		int interiorStyle = b.InteriorStyle;
		int decor = b.Decor;
		int garageLevel = b.GarageLevel;
		switch (b.Category)
		{
		case "ceo_office":
			b.InteriorStyle = 7;
			break;
		case "nightclub":
			b.InteriorStyle = 2;
			b.Decor = (b.Decor & -4) | 3;
			break;
		case "auto_shop":
			b.InteriorStyle = 2;
			break;
		case "hangar":
			b.InteriorStyle = 8;
			b.GarageLevel = (b.GarageLevel & -4) | 2;
			break;
		case "bunker":
			b.InteriorStyle = 2;
			break;
		case "arcade":
			b.Decor = SetNibble(b.Decor, 0, 2);
			break;
		case "agency":
			b.Decor = SetNibble(b.Decor, 3, 4);
			break;
		case "salvage_yard":
			b.Decor = SetNibble(b.Decor, 0, 8);
			break;
		case "bail_office":
			b.Decor = SetNibble(b.Decor, 0, 2);
			break;
		default:
			return false;
		}
		return interiorStyle != b.InteriorStyle || decor != b.Decor || garageLevel != b.GarageLevel;
	}

	internal static bool ApplyAll(PlayerState s)
	{
		bool result = false;
		foreach (BusinessState value in s.Businesses.Values)
		{

			if (value.Owned && !s.Data.ContainsKey(MazeBankSite.RenovatedKey(value.Id)) && Apply(value))
			{
				result = true;
			}
		}
		return result;
	}
}
