using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace GssiLife;

internal static class OwnerPicks
{
	[DataContract]
	private sealed class Pick
	{
		[DataMember(Name = "on")] public bool On;
		[DataMember(Name = "site")] public int Site;
		[DataMember(Name = "opts")] public Dictionary<string, int> Opts;
		[DataMember(Name = "mech")] public List<string> Mech;
	}

	[DataContract]
	private sealed class File_
	{
		[DataMember(Name = "groups")] public Dictionary<string, Pick> Groups;
	}

	private static Dictionary<string, Pick> picks;

	internal static bool Loaded => picks != null && picks.Count > 0;

	internal static void Load(string dir)
	{
		picks = null;
		try
		{
			string path = Path.Combine(dir, "picks.json");
			if (!File.Exists(path)) { GssiLog.Write("owner picks: no picks.json — all businesses shown"); return; }
			var ser = new DataContractJsonSerializer(typeof(File_), new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true });
			using (var fs = new MemoryStream(File.ReadAllBytes(path)))
			{
				var f = (File_)ser.ReadObject(fs);
				picks = f?.Groups ?? new Dictionary<string, Pick>();
			}
			int on = 0;
			foreach (var p in picks.Values) if (p.On) on++;
			GssiLog.Write("owner picks: " + on + " businesses chosen");
		}
		catch (Exception ex)
		{
			GssiLog.Write("owner picks: " + ex.Message);
			picks = null;
		}
	}

	internal static bool Chosen(string category)
	{
		if (!SmokeOnlineRemoved.Enabled && category == SmokeOnlineRemoved.Category) return false;
		if (!Loaded) return true;
		return picks.TryGetValue(category, out Pick p) && p.On;
	}

	internal static bool Allows(string category, int location)
	{
		if (!SmokeOnlineRemoved.Enabled && category == SmokeOnlineRemoved.Category) return false;
		if (!Loaded) return true;
		if (!picks.TryGetValue(category, out Pick p) || !p.On) return false;
		return p.Site == location;
	}

	private static readonly HashSet<string> OnlineSold = new HashSet<string>
	{
		"mc_clubhouse", "bunker", "hangar", "nightclub", "arcade", "auto_shop", "salvage_yard", "bail_office",
		"garment_factory", "carwash", "higgins_helitours", "smoke_on_the_water", "ceo_office", "agency", "facility",
		"field_hangar"
	};

	internal static bool Listed(string category, int location)
	{
		if (IslandBiz.Hidden(category, location)) return false;
		if (!SmokeOnlineRemoved.Enabled && category == SmokeOnlineRemoved.Category) return false;
		return OnlineSold.Contains(category ?? "") || StoryBiz.Is(category) || IslandBiz.IsIsland(category, location) || WeedFields.Listed(category, location) || Allows(category, location);
	}

	internal static int Choice(string category, string rowTitle)
	{
		if (!Loaded || rowTitle == null) return -1;
		if (!picks.TryGetValue(category, out Pick p) || !p.On) return -1;

		if (ClassicRows.Contains(rowTitle)) return 0;

		return p.Opts != null && p.Opts.TryGetValue(rowTitle, out int v) ? v : 0;
	}

	private static readonly HashSet<string> ClassicRows = new HashSet<string> { "Стиль", "Интерьер", "Стиль клуба", "Оформление", "Мебель", "Обои" };

	internal static bool Mech(string category, string mech)
	{

		if (SimpleBiz.Is(category)) return mech == "resale";
		if (category == "field_hangar") return mech == "resale";
		if (!Loaded) return true;
		return picks.TryGetValue(category, out Pick p) && p.On && p.Mech != null && p.Mech.Contains(mech);
	}

	internal static PropertyPurchaseOption[] Rows(string category)
	{
		switch (category)
		{
			case "bunker": return BunkerCatalog.PurchaseOptionsList;
			case "hangar": return HangarCatalog.PurchaseOptionsList;
			case "ceo_office": return OfficeCatalog.PurchaseOptionsList;
			case "mansion": return MansionCatalog.PurchaseOptionsList;
			case "nightclub": return NightclubCatalog.PurchaseOptionsList;
			case "mc_clubhouse": return ClubhouseCatalog.PurchaseOptionsList;
			case "auto_shop": return AutoShopCatalog.PurchaseOptionsList;
		}
		PropertyDef d = PropertyRegistry.Find(category);
		return d == null ? new PropertyPurchaseOption[0] : d.PurchaseOptionsList();
	}

	internal static void ApplyTo(string category, PurchaseOptions options)
	{
		foreach (PropertyPurchaseOption row in Rows(category))
		{
			int c = Choice(category, row.Title);
			if (c >= 0 && c < row.Names.Length) row.Apply(options, c);
		}
	}

	internal static bool ApplyFixed(BusinessState b)
	{
		if (!Loaded || b == null) return false;
		var o = new PurchaseOptions
		{
			InteriorStyle = b.InteriorStyle, Decor = b.Decor, GarageLevel = b.GarageLevel, Staff = b.Staff,
			EquipmentLevel = b.EquipmentLevel, SecurityLevel = b.SecurityLevel, PersonalQuarters = b.PersonalQuarters
		};
		bool any = false;
		foreach (PropertyPurchaseOption row in Rows(b.Category))
		{
			if (!row.Hidden) continue;
			int c = Choice(b.Category, row.Title);
			if (c < 0 || c >= row.Names.Length) continue;
			row.Apply(o, c);
			any = true;
		}

		var all = new PurchaseOptions();
		foreach (PropertyPurchaseOption row in Rows(b.Category))
		{
			int c = Choice(b.Category, row.Title);
			if (c >= 0 && c < row.Names.Length) row.Apply(all, c);
		}
		bool quartersAdded = all.PersonalQuarters && !b.PersonalQuarters;
		if (quartersAdded) b.PersonalQuarters = true;
		if (!any) return quartersAdded;
		bool changed = quartersAdded || b.InteriorStyle != o.InteriorStyle || b.Decor != o.Decor || b.GarageLevel != o.GarageLevel;
		b.InteriorStyle = o.InteriorStyle;
		b.Decor = o.Decor;
		b.GarageLevel = o.GarageLevel;
		return changed;
	}
}
