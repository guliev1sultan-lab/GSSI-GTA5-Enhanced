using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

public static class GangLink
{

	public static Func<bool> Active = () => false;
	public static Func<Vector3, string> OwnerAt = p => null;
	public static Func<string> MyGang = () => null;
	public static Func<string, string> GangName = id => id;
	public static Action<string, string> Notify = (title, text) => Notification.PostTicker(title + ": " + text, isImportant: true);

	private static int nextCheck;

	public static bool PositionOf(string category, int loc, out Vector3 pos)
	{
		pos = Vector3.Zero;
		try
		{
			switch (category)
			{
				case "auto_shop": pos = AutoShopWorld.Entrances[loc]; return true;
				case "ceo_office": pos = OfficeWorld.Street[loc]; return true;
				case "cargo_wh": pos = CargoWorld.Entrances[loc]; return true;
				case "vehicle_wh": pos = VehicleCargoWorld.Entrances[loc]; return true;
				case "bunker": pos = BunkerCatalog.Sites[loc].Entrance; return true;
				case "hangar": pos = HangarCatalog.Sites[loc].Entrance; return true;
				case "nightclub": pos = NightclubCatalog.Sites[loc].Entrance; return true;
				case "mc_clubhouse": pos = ClubhouseCatalog.Addresses[loc].Entrance; return true;
			}
			McFactoryCatalog.Factory f = McFactoryCatalog.Factories.FirstOrDefault(x => x.Category == category);
			if (f != null) { pos = f.Sites[loc].Entrance; return true; }
			PropertyDef d = PropertyRegistry.Find(category);
			if (d != null && d.Sites != null && loc >= 0 && loc < d.Sites.Length) { pos = d.Sites[loc].Entrance; return true; }
		}
		catch
		{
		}
		return false;
	}

	public static bool CanBuy(string category, int loc)
	{
		if (!Active() || !PositionOf(category, loc, out Vector3 pos)) return true;
		if (WeedFields.TerritoryFree(category, loc)) return true;
		if (IslandBiz.OnIsland(pos)) return true;
		string mine = MyGang();
		string owner = OwnerAt(pos) ?? "";

		if (string.IsNullOrEmpty(mine)) return true;
		if (owner == mine) return true;
		Notify("Бизнесы", owner == "" ? "Этот район ничей. Захватите его своей бандой, тогда сможете открыть здесь бизнес."
			: "Это район банды «" + GangName(owner) + "». Захватите его, чтобы открыть здесь бизнес.");
		return false;
	}

	public static bool Quiet(string category, int loc)
	{
		if (!Active() || !PositionOf(category, loc, out Vector3 pos)) return true;
		if (WeedFields.TerritoryFree(category, loc)) return true;
		if (IslandBiz.OnIsland(pos)) return true;
		string mine = MyGang();
		if (string.IsNullOrEmpty(mine)) return true;
		return (OwnerAt(pos) ?? "") == mine;
	}

	internal static bool Tick(PlayerState state)
	{
		int now = Game.GameTime;
		if (now < nextCheck) return false;
		nextCheck = now + 5000;
		if (!Active()) return false;
		string mine = MyGang();
		if (string.IsNullOrEmpty(mine)) return false;
		Ped me = Game.Player.Character;
		bool changed = false;
		foreach (BusinessState b in state.Businesses.Values.ToList())
		{
			if (!b.Owned || !PositionOf(b.Category, b.Location, out Vector3 pos)) continue;
			if (IslandBiz.OnIsland(pos)) continue;
			if (WeedFields.IsField(b.Category, b.Location)) continue;
			string owner = OwnerAt(pos) ?? "";
			if (owner == "" || owner == mine) continue;

			if (me != null && me.Exists() && Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me) != 0 && me.Position.DistanceTo(pos) < 400f) continue;
			b.Owned = false;
			b.Active = false;
			Reputation.OnBusinessLost(GssiName(b.Category));
			changed = true;
			GssiLog.Write("gang link: lost " + b.Id + " (" + b.Category + ") to " + owner);
			Notify("Бизнес потерян", "Банда «" + GangName(owner) + "» захватила район — " + GssiName(b.Category) + " больше не ваш");
		}
		return changed;
	}

	public static string GssiName(string category) => GSSI.Ui.Menu.BizName(category).ToLowerInvariant();
}
