using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;

namespace GssiLife;

internal static class SitePictures
{
	private sealed class Tex
	{
		internal int Since;
		internal float Aspect;
	}

	private static readonly Dictionary<string, Tex> cache = new Dictionary<string, Tex>();
	private static readonly HashSet<string> dicts = new HashSet<string>();

	internal static readonly string[] OfficeStyles = { "EXEC_RICH", "EXEC_COOL", "EXEC_CONTRAST", "OLDSPICE_CLASSICAL", "OLDSPICE_VINTAGE", "OLDSPICE_WARM", "POWER_CONSERVATIVE", "POWER_POLISHED", "POWER_ICE" };
	private static readonly int[] HangarLight = { 0, 2, 4, 6, 8, 10, 12, 16, 20 };

	internal static bool Draw(List<(string dict, string tex)> list, float x, float y, float w, float h)
	{
		if (list == null) return false;
		foreach (var c in list)
		{
			Tex t = Get(c.dict, c.tex);
			if (t.Aspect <= 0f) continue;
			float a = t.Aspect / Math.Max(1f, Function.Call<float>(Hash.GET_ASPECT_RATIO, false));
			float dw = Math.Min(w, h * a);
			float dh = dw / a;
			Function.Call(Hash.DRAW_SPRITE, c.dict, c.tex, x + w / 2f, y + h / 2f, dw, dh, 0f, 255, 255, 255, 255);
			return true;
		}
		return false;
	}

	private static Tex Get(string dict, string tex)
	{
		string key = dict + "/" + tex;
		if (!cache.TryGetValue(key, out Tex t))
		{
			t = new Tex { Since = Game.GameTime };
			cache[key] = t;
			if (dicts.Add(dict)) Function.Call(Hash.REQUEST_STREAMED_TEXTURE_DICT, dict, false);
		}
		if (t.Aspect == 0f)
		{
			if (Function.Call<bool>(Hash.HAS_STREAMED_TEXTURE_DICT_LOADED, dict))
			{
				GTA.Math.Vector3 r = Function.Call<GTA.Math.Vector3>(Hash.GET_TEXTURE_RESOLUTION, dict, tex);
				if (r.X > 4f && r.Y > 4f) t.Aspect = r.X / r.Y;
				else t.Aspect = -1f;
			}
			else if (Game.GameTime - t.Since > 6000)
			{
				t.Aspect = -1f;
				GssiLog.Write("site picture missing: " + key);
			}
		}
		return t;
	}

	internal static void Release()
	{
		foreach (string d in dicts) Function.Call(Hash.SET_STREAMED_TEXTURE_DICT_AS_NO_LONGER_NEEDED, d);
		dicts.Clear();
		cache.Clear();
	}

	private static List<(string, string)> L(params (string, string)[] a) => new List<(string, string)>(a);

	private static List<(string, string)> Ext(string d, bool inside) =>
		inside ? L((d, d + "_INT")) : L((d, d + "_EXT"), (d, d));

	internal static List<(string, string)> Listing(string category, int location, string bunkerDict, string clubImage, bool inside)
	{
		switch (category)
		{
			case "bunker": return Ext(bunkerDict, inside);
			case "hangar": return Ext("MP_HNGR" + (location + 1), inside);
			case "ceo_office": return inside ? L(("DYN8_EXEC_DEFAULT", "DECOR_EXEC_RICH_" + (87 + location)), ("DYN8_EXEC_DEFAULT", "DECOR_EXEC_RICH_1")) : L(("DYN_OFFICE_" + (location + 1), "DYN_OFFICE_" + (location + 1)));
			case "mansion": return inside ? L(("PRIX_LUXURY_MANSION_INTERNAL", "decor0")) : L(("PRIX_LUXURY_MANSION", "MANSION" + location));
			case "nightclub":
			{
				var l = new List<(string, string)>();
				if (!inside && clubImage != null) l.Add((clubImage, "CLUB_EXT"));
				l.AddRange(Ext("MP_CLUB" + location, inside));
				if (inside) l.Add(("FORECLOSURES_CLUB", "style1_1"));
				return l;
			}
			case "mc_clubhouse": return Ext("MP_CLUBH" + (location + 1), inside);
			case "auto_shop": return inside ? L(("FORECLOSURES_AUTO", "style_1")) : Ext("MP_AUTOSHOP" + location, false);
			case "arcade": return inside ? L(("FORECLOSURES_ARC", "style_1")) : Ext("MP_ARC" + location, false);
			case "salvage_yard": return inside ? L(("FORECLOSURES_SALVAGE", "repair_bay")) : Ext("MP_SALVAGEYARD" + location, false);
			case "bail_office": return inside ? L(("FORECLOSURES_BAIL", "style_1")) : Ext("MP_BAILOFFICE" + location, false);
			case "agency": return inside ? L(("DYN8_EXEC_AGENCY", "WALLPAPER0")) : L(("MP_AGENCY" + location, "MP_AGENCY" + location), ("MP_AGENCY" + location, "MP_AGENCY" + location + "_EXT"));
			case "garment_factory": return Ext("MP_GARMENTFAC", inside);
			case "carwash": return inside ? L(("FORECLOSURES_CARWASH", "tint_1")) : Ext("MP_CARWASH", false);
			case "higgins_helitours": return inside ? L(("FORECLOSURES_HELITOURS", "tint_1")) : Ext("MP_HELITOURS", false);
			case "smoke_on_the_water": return inside ? L(("FORECLOSURES_WEEDSHOP", "tint_1")) : Ext("MP_WEEDSHOP", false);
		}
		return null;
	}

	internal static List<(string, string)> Option(string category, int location, string rowTitle, int choice, Func<string, int> choiceOf)
	{
		string t = (rowTitle ?? "").ToLowerInvariant();
		int c = Math.Max(0, choice);
		int c1 = c + 1;
		int atLeast1 = Math.Max(1, c);
		switch (category)
		{
			case "bunker":
			{
				const string d = "FORECLOSURES_BUNKER";
				if (t.Contains("стиль")) return L((d, "STYLE_" + c1 + "B"), (d, "STYLE_" + c1));
				if (t.Contains("комнат")) return L((d, "QUARTERS"));
				if (t.Contains("тир")) return L((d, "SHOOTINGB_" + atLeast1), (d, "SHOOTING_" + atLeast1));
				if (t.Contains("шкаф")) return L((d, "GUN_LOCKER"));
				if (t.Contains("транспорт")) return L((d, "TRANSPORTATIONB_" + atLeast1), (d, "TRANSPORTATION_" + atLeast1));
				break;
			}
			case "hangar":
			{
				const string d = "FORECLOSURES_HANGAR";
				int style = t.Contains("стиль") ? c : Math.Max(0, choiceOf("стиль"));
				int light = t.Contains("освещ") ? c : Math.Max(0, choiceOf("освещ"));
				if (t.Contains("стиль") || t.Contains("освещ"))
				{
					int n = HangarLight[Math.Min(style, HangarLight.Length - 1)] + light + 1;
					return L((d, "style" + n), (d, "light" + (light + 1)));
				}
				if (t.Contains("пол")) return L((d, "decal" + c1));
				if (t.Contains("офис")) return L((d, "furniture" + c1));
				if (t.Contains("жил")) return L((d, "quarters" + atLeast1));
				if (t.Contains("мастерск")) return L((d, "workshop"));
				break;
			}
			case "nightclub":
			{
				const string d = "FORECLOSURES_CLUB";
				if (t.Contains("стиль")) return L((d, "style" + c1 + "_1"));
				if (t.Contains("свет")) return L((d, "lighting" + c1));
				if (t.Contains("назван")) return L((d, "name" + c1));
				if (t.Contains("склад")) return L((d, "storage"));
				if (t.Contains("гараж")) return L((d, "garage" + atLeast1));
				if (t.Contains("танц")) return L((d, "dancers" + atLeast1));
				if (t.Contains("лёд") || t.Contains("лед")) return L((d, "dry_ice"));
				break;
			}
			case "ceo_office":
			{
				const string d = "DYN8_EXEC_DEFAULT";
				int s = t.Contains("интерьер") ? c : Math.Max(0, choiceOf("интерьер"));
				string st = OfficeStyles[Math.Min(s, OfficeStyles.Length - 1)];
				if (t.Contains("интерьер")) return L((d, "DECOR_" + st + "_" + (87 + location)), (d, "DECOR_" + st + "_1"), (d, "DECOR_" + st + "_2"));
				if (t.Contains("помощ")) return L((d, c == 1 ? "PERSONNEL_MALE" : "PERSONNEL_FEMALE"), (d, "PERSONNEL_FEMALE_WIDE"));
				if (t.Contains("сейф")) return L((d, "VAULT_" + st));
				if (t.Contains("шкаф")) return L((d, "GUNLOCKER_" + st));
				if (t.Contains("жил")) return L((d, "BED_" + st + "_1"), (d, "BED_" + st + "_2"));
				if (t.Contains("вывеск")) return L((d, "SIGNAGE_" + st));
				if (t.Contains("гараж") && t.Contains("оформ")) return L(("DYN_GARAGE", "INTERIOR_" + c1));
				if (t.Contains("гараж") && t.Contains("освещ")) return L(("DYN_GARAGE", "LIGHTING_" + c1));
				if (t.Contains("гараж") && t.Contains("нумер")) return L(("DYN_GARAGE", "SIGNAGE_1_" + c1), ("DYN_GARAGE", "SIGNAGE_" + c1 + "_1"));
				if (t.Contains("гараж")) return L(("DYN_GARAGE", "INTERIOR_1"));
				if (t.Contains("мастерск")) return L(("DYN_GARAGE", "MODSHOP_1"), ("DYN_GARAGE", "MODSHOP_" + c1));
				break;
			}
			case "mc_clubhouse":
			{
				int type = location % 2;
				int mural = t.Contains("роспис") ? c : Math.Max(0, choiceOf("роспис"));
				if (t.Contains("роспис")) return L(("FORECLOSURES_MURAL", "MURAL_" + type + "_" + c), ("FORECLOSURES_MURAL", "MURAL_" + (1 - type) + "_" + c));
				if (t.Contains("мебел")) return L(("FORECLOSURES_STYLE", "STYLE_" + type + "_" + mural + "_0_0_" + Math.Min(c, 1)), ("FORECLOSURES_STYLE", "STYLE_" + (1 - type) + "_" + mural + "_0_0_" + Math.Min(c, 1)));
				if (t.Contains("шкаф")) return L(("FORECLOSURES_GUN_LOCKER", "GUN_LOCKER_" + type + "_" + mural), ("FORECLOSURES_GUN_LOCKER", "GUN_LOCKER_" + (1 - type) + "_" + mural));
				if (t.Contains("мастерск")) return L(("FORECLOSURES_BIKE_SHOP", "BIKE_SHOP_" + type + "_" + mural), ("FORECLOSURES_BIKE_SHOP", "BIKE_SHOP_" + (1 - type) + "_" + mural));
				if (t.Contains("назван") || t.Contains("эмблем") || t.Contains("шрифт")) return L(("FORECLOSURES_SIGNAGE", "SIGNAGE_BG_" + type + "_" + mural), ("FORECLOSURES_SIGNAGE", "EMBLEM_BG_"));
				break;
			}
			case "auto_shop":
			{
				const string d = "FORECLOSURES_AUTO";
				if (t.Contains("стиль")) return L((d, "style_" + c1));
				if (t.Contains("оттен")) return L((d, "tint_" + c1));
				if (t.Contains("эмблем")) return L((d, "emblem_" + c1));
				if (t.Contains("сотрудник 1")) return L((d, "staff_1"));
				if (t.Contains("сотрудник 2")) return L((d, "staff_2"), (d, "staff_1_2"));
				if (t.Contains("жил")) return L((d, "quarters"));
				if (t.Contains("подъём") || t.Contains("подъем")) return L((d, "carlift"));
				break;
			}
			case "mansion":
			{
				const string d = "PRIX_LUXURY_MANSION_INTERNAL";
				if (t.Contains("оформ")) return L((d, "decor" + c));
				if (t.Contains("цвет")) return L((d, "tint" + c));
				if (t.Contains("узор")) return L((d, "pattern" + c));
				if (t.Contains("консьерж")) return L((d, "ai"));
				break;
			}
			case "arcade": return Generic("FORECLOSURES_ARC", t, c1, "_");
			case "salvage_yard": return Generic("FORECLOSURES_SALVAGE", t, c1, "_");
			case "bail_office": return Generic("FORECLOSURES_BAIL", t, c1, "_");
			case "carwash": return L(("FORECLOSURES_CARWASH", "tint_" + c1));
			case "higgins_helitours": return L(("FORECLOSURES_HELITOURS", "tint_" + c1));
			case "smoke_on_the_water": return L(("FORECLOSURES_WEEDSHOP", "tint_" + c1));
			case "agency":
			{
				const string d = "DYN8_EXEC_AGENCY";
				if (t.Contains("обо") || t.Contains("стиль") || t.Contains("интерьер")) return L((d, "WALLPAPER" + c));
				if (t.Contains("подсвет") || t.Contains("акцент") || t.Contains("цвет")) return L((d, "HIGHLIGHT" + c));
				if (t.Contains("карт") || t.Contains("искус")) return L((d, "ART" + Math.Min(c, 2) + "_0"));
				if (t.Contains("оруж")) return L((d, "ARMORY"));
				if (t.Contains("жил")) return L((d, "QUARTERS"));
				if (t.Contains("мастерск")) return L((d, "WORKSHOP"));
				break;
			}
		}
		return null;
	}

	private static List<(string, string)> Generic(string d, string t, int c1, string sep)
	{
		if (t.Contains("стиль") || t.Contains("интерьер")) return L((d, "style" + sep + c1));
		if (t.Contains("пол")) return L((d, "floor" + sep + c1));
		if (t.Contains("роспис") || t.Contains("мурал")) return L((d, "mural" + sep + c1));
		if (t.Contains("неон")) return L((d, "neon" + sep + c1));
		if (t.Contains("гараж")) return L((d, "garage"));
		if (t.Contains("цвет") || t.Contains("оттен")) return L((d, "tint" + sep + c1));
		if (t.Contains("сотрудник") || t.Contains("персонал")) return L((d, "staff" + sep + "1"));
		if (t.Contains("жил")) return L((d, "quarters"));
		if (t.Contains("шкаф") || t.Contains("оруж")) return L((d, "gun_locker"));
		if (t.Contains("эвакуатор") || t.Contains("тягач")) return L((d, "tow_truck"));
		if (t.Contains("сейф")) return L((d, "wall_safe"));
		if (t.Contains("ремонт")) return L((d, "repair_bay"));
		return L((d, "style" + sep + c1), (d, "extras" + sep + "1"));
	}
}
