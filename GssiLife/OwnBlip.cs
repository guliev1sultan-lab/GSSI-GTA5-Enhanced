using GTA;
using GTA.Native;

namespace GssiLife;

internal static class OwnBlip
{
	internal const int Black = 40;

	internal const int Gold = 46;

	internal static void Style(Blip blip)
	{
		if (blip == null || !blip.Exists()) return;
		Function.Call(Hash.SET_BLIP_COLOUR, blip.Handle, Black);
	}

	internal static void People(Blip blip)
	{
		if (blip == null || !blip.Exists()) return;
		Function.Call(Hash.SET_BLIP_COLOUR, blip.Handle, Gold);
	}

	internal static void Small(Blip blip, int sprite, string name, float scale = 0.65f)
	{
		if (blip == null || !blip.Exists()) return;
		Function.Call(Hash.SET_BLIP_SPRITE, blip.Handle, sprite);
		Function.Call(Hash.SET_BLIP_COLOUR, blip.Handle, Gold);
		Function.Call(Hash.SET_BLIP_SCALE, blip.Handle, scale);
		Function.Call(Hash.SET_BLIP_AS_SHORT_RANGE, blip.Handle, false);
		if (!string.IsNullOrEmpty(name)) blip.Name = name;
	}

	internal const int SpriteWeapon = 110, SpriteCar = 225, SpriteTruck = 477, SpriteCrate = 478, SpriteMoney = 500;

	internal static string BizShort(string owner, string label)
	{
		string o = (owner ?? "").ToLowerInvariant();
		string l = (label ?? "").ToLowerInvariant();
		if (o.Contains("bunker") || l.Contains("бункер")) return "Бункер";
		if (o.Contains("hangar") || l.Contains("ангар")) return "Ангар";
		if (o.Contains("nightclub") || l.Contains("клуб")) return "Клуб";
		if (o.Contains("vehicle_wh") || l.Contains("экспорт")) return "Автосклад";
		if (o.Contains("auto_shop") || l.Contains("машина клиента")) return "Мастерская";
		if (o.Contains("acid") || l.Contains("кислот")) return "Лаборатория";
		if (o.Contains("ceo") || o.Contains("cargo") || l.Contains("спецгруз")) return "Склад";
		if (o.Contains("clubhouse") || o.Contains("mc_") || l.Contains("цех")) return "Цех";
		return "Бизнес";
	}

	internal static void Trip(Blip blip, string owner, string label, string effect)
	{
		if (blip == null || !blip.Exists()) return;
		string l = (label ?? "").ToLowerInvariant();
		bool supply = !string.IsNullOrEmpty(effect);
		int sprite;
		string what;
		if (supply && effect.StartsWith("vcar:")) { sprite = SpriteCar; what = "машина"; }
		else if (supply) { sprite = SpriteTruck; what = "сырьё"; }
		else if (l.Contains("оружи") || l.Contains("боеприп")) { sprite = SpriteWeapon; what = "продажа"; }
		else if (l.Contains("машин") || l.Contains("экспорт")) { sprite = SpriteCar; what = "продажа"; }
		else if (l.Contains("деньг")) { sprite = SpriteMoney; what = "деньги"; }
		else { sprite = SpriteCrate; what = "продажа"; }
		Small(blip, sprite, BizShort(owner, label) + " · " + what, 0.65f);
	}
}
