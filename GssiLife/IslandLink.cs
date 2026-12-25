using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal static class IslandLink
{
	private static readonly Vector3 Center = new Vector3(4950f, -5150f, 0f);
	private const float NearAt = 3000f;
	private const float FarAt = 3600f;

	private static readonly string[] Ipls =
	{
		"h4_islandairstrip", "h4_islandairstrip_props", "h4_islandx_mansion", "h4_islandx_mansion_props", "h4_islandx_props", "h4_islandxdock",
		"h4_islandxdock_props", "h4_islandxdock_props_2", "h4_islandxtower", "h4_islandx_maindock", "h4_islandx_maindock_props", "h4_islandx_maindock_props_2",
		"h4_IslandX_Mansion_Vault", "h4_islandairstrip_propsb", "h4_beach", "h4_beach_props", "h4_beach_bar_props", "h4_islandx_barrack_props",
		"h4_islandx_checkpoint", "h4_islandx_checkpoint_props", "h4_islandx_Mansion_Office", "h4_islandx_Mansion_LockUp_01", "h4_islandx_Mansion_LockUp_02", "h4_islandx_Mansion_LockUp_03",
		"h4_islandairstrip_hangar_props", "h4_IslandX_Mansion_B", "h4_aa_guns",
		"h4_IslandX_Mansion_GuardFence", "h4_IslandX_Mansion_Entrance_Fence", "h4_IslandX_Mansion_B_Side_Fence", "h4_IslandX_Mansion_Lights", "h4_islandxcanal_props", "h4_beach_props_party",
		"h4_islandX_Terrain_props_06_a", "h4_islandX_Terrain_props_06_b", "h4_islandX_Terrain_props_06_c", "h4_islandX_Terrain_props_05_a", "h4_islandX_Terrain_props_05_b", "h4_islandX_Terrain_props_05_c",
		"h4_islandX_Terrain_props_05_d", "h4_islandX_Terrain_props_05_e", "h4_islandX_Terrain_props_05_f", "H4_islandx_terrain_01", "H4_islandx_terrain_02", "H4_islandx_terrain_03",
		"H4_islandx_terrain_04", "H4_islandx_terrain_05", "H4_islandx_terrain_06", "h4_ne_ipl_00", "h4_ne_ipl_01", "h4_ne_ipl_02",
		"h4_ne_ipl_03", "h4_ne_ipl_04", "h4_ne_ipl_05", "h4_ne_ipl_06", "h4_ne_ipl_07", "h4_ne_ipl_08",
		"h4_ne_ipl_09", "h4_nw_ipl_00", "h4_nw_ipl_01", "h4_nw_ipl_02", "h4_nw_ipl_03", "h4_nw_ipl_04",
		"h4_nw_ipl_05", "h4_nw_ipl_06", "h4_nw_ipl_07", "h4_nw_ipl_08", "h4_nw_ipl_09", "h4_se_ipl_00",
		"h4_se_ipl_01", "h4_se_ipl_02", "h4_se_ipl_03", "h4_se_ipl_04", "h4_se_ipl_05", "h4_se_ipl_06",
		"h4_se_ipl_07", "h4_se_ipl_08", "h4_se_ipl_09", "h4_sw_ipl_00", "h4_sw_ipl_01", "h4_sw_ipl_02",
		"h4_sw_ipl_03", "h4_sw_ipl_04", "h4_sw_ipl_05", "h4_sw_ipl_06", "h4_sw_ipl_07", "h4_sw_ipl_08",
		"h4_sw_ipl_09", "h4_islandxtower_veg", "h4_islandx_sea_mines", "h4_islandx", "h4_islandx_barrack_hatch", "h4_islandxdock_water_hatch",
		"h4_beach_party"
	};

	private static readonly string[] ClosedIpls = { "h4_mansion_gate_closed", "h4_Underwater_Gate_Closed", "h4_islandairstrip_doorsclosed" };

	private static bool near, heist, failed, landAsked, landOk, hopper;
	private static int nextCheck, landTries;
	private static Blip blip;
	private static readonly int FakeIsland = Game.GenerateHash("h4_fake_islandx");

	internal static bool IsOn => near;

	internal static void Heist(bool want)
	{
		heist = want;
		SetNear(want || Near(FarAt));
	}

	internal static void Tick()
	{
		if (failed) return;
		try
		{
			DrawIslandOnMap();
			if (Game.GameTime < nextCheck) return;
			nextCheck = Game.GameTime + 1000;
			EnsureBlip();
			EnsureLand();
			SaleBlips();

			if (hopper && near) Function.Call((Hash)0xAF12610C644A35C9UL, "HeistIsland", false);
			if (hopper) Function.Call((Hash)0x5E1460624D194A38UL, false);
			if (near) NoPolice(true);
			if (heist) { SetNear(true); return; }
			if (!near && Near(NearAt)) SetNear(true);
			else if (near && !Near(FarAt)) SetNear(false);
		}
		catch (Exception ex) { failed = true; GssiLog.Write("island link: " + ex.Message + " — выключено до перезапуска"); }
	}

	internal static void Cleanup()
	{
		try
		{
			if (blip != null && blip.Exists()) blip.Delete();
			blip = null;
			foreach (Blip b in sale.Values) if (b != null && b.Exists()) b.Delete();
			sale.Clear();
			foreach (Blip b in edge) if (b != null && b.Exists()) b.Delete();
			edge.Clear();
			heist = false;
			SetNear(false);
			Function.Call((Hash)0x9A9D1BA639675CF1UL, "HeistIsland", false); hopper = false;
			if (landAsked) foreach (string i in Ipls) Function.Call(Hash.REMOVE_IPL, i);
			landAsked = landOk = false; landTries = 0;
		}
		catch { }
	}

	private static bool Near(float r)
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return false;
		Vector3 p = me.Position;
		float dx = p.X - Center.X, dy = p.Y - Center.Y;
		return dx * dx + dy * dy < r * r;
	}

	private static void DrawIslandOnMap()
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;

		if (Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me) != 0) return;

		Function.Call(Hash.SET_RADAR_AS_EXTERIOR_THIS_FRAME);
		Function.Call(Hash.SET_RADAR_AS_INTERIOR_THIS_FRAME, FakeIsland, 4700f, -5145f, 0f, 0);
	}

	private static int ActiveIpls()
	{
		int n = 0;
		foreach (string i in Ipls) if (Function.Call<bool>(Hash.IS_IPL_ACTIVE, i)) n++;
		return n;
	}

	private static void EnsureLand()
	{
		foreach (string c in ClosedIpls) if (Function.Call<bool>(Hash.IS_IPL_ACTIVE, c)) Function.Call(Hash.REMOVE_IPL, c);
		if (landOk || hopper) return;
		if (!landAsked) { landAsked = true; landTries = 0; }
		int act = ActiveIpls();
		if (act >= Ipls.Length - 5) { landOk = true; GssiLog.Write("island link: земля острова стоит (" + act + "/" + Ipls.Length + " IPL), город не прячется"); return; }
		landTries++;
		if (landTries == 1 || landTries % 5 == 0)
		{
			foreach (string i in Ipls) if (!Function.Call<bool>(Hash.IS_IPL_ACTIVE, i)) Function.Call(Hash.REQUEST_IPL, i);
			GssiLog.Write("island link: земля острова — запрос IPL, активны " + act + "/" + Ipls.Length);
		}
		if (landTries >= 12)
		{
			hopper = true;
			if (near) Function.Call((Hash)0x9A9D1BA639675CF1UL, "HeistIsland", true);
			GssiLog.Write("island link: IPL не встали (" + act + "/" + Ipls.Length + ") — запасной путь SET_ISLAND_ENABLED + снятие скрытия города каждую секунду");
		}
	}

	private static bool copsOff;

	private static void NoPolice(bool on)
	{
		if (on)
		{
			if (Game.Player.WantedLevel > 0) { Game.Player.WantedLevel = 0; Function.Call(Hash.SET_PLAYER_WANTED_LEVEL_NOW, Game.Player.Handle, false); }
			Function.Call(Hash.SET_MAX_WANTED_LEVEL, 0);
			Function.Call(Hash.SET_CREATE_RANDOM_COPS, false);
			Function.Call(Hash.SET_CREATE_RANDOM_COPS_NOT_ON_SCENARIOS, false);
			Function.Call(Hash.SET_CREATE_RANDOM_COPS_ON_SCENARIOS, false);
			for (int d = 1; d <= 15; d++) Function.Call(Hash.ENABLE_DISPATCH_SERVICE, d, false);
			if (!copsOff) { copsOff = true; GssiLog.Write("island link: полиция на острове выключена"); }
		}
		else if (copsOff)
		{
			copsOff = false;
			Function.Call(Hash.SET_MAX_WANTED_LEVEL, 5);
			Function.Call(Hash.SET_CREATE_RANDOM_COPS, true);
			Function.Call(Hash.SET_CREATE_RANDOM_COPS_NOT_ON_SCENARIOS, true);
			Function.Call(Hash.SET_CREATE_RANDOM_COPS_ON_SCENARIOS, true);
			for (int d = 1; d <= 15; d++) Function.Call(Hash.ENABLE_DISPATCH_SERVICE, d, true);
			GssiLog.Write("island link: полиция снова включена (ушли с острова)");
		}
	}

	private static bool hangarHopper;

	internal static void UseHopper(string why)
	{
		if (hopper) return;
		hopper = true;
		hangarHopper = true;
		if (near) Function.Call((Hash)0x9A9D1BA639675CF1UL, "HeistIsland", true);
		GssiLog.Write("island link: остров включён через SET_ISLAND_ENABLED (" + why + "), рядом=" + near);
	}

	internal static void ReleaseHopper(string why)
	{
		if (!hopper || !hangarHopper) return;
		hopper = false; hangarHopper = false;
		Function.Call((Hash)0x9A9D1BA639675CF1UL, "HeistIsland", false);
		GssiLog.Write("island link: остров выключен через SET_ISLAND_ENABLED (" + why + ") — город и карта возвращаются");
	}

	private static void SetNear(bool want)
	{
		if (near == want) return;
		near = want;
		if (!want) NoPolice(false);
		if (hopper) Function.Call((Hash)0x9A9D1BA639675CF1UL, "HeistIsland", want);
		Function.Call((Hash)0xF74B1FFA4A15FBEAUL, want);
		Function.Call((Hash)0xDD3D5F9CA0C715D0UL, want);
		try
		{
			int water = Function.Call<int>(Hash.GET_GLOBAL_WATER_FILE);
			if (want && water != 1) Function.Call(Hash.LOAD_GLOBAL_WATER_FILE, 1);
			else if (!want && water != 0) Function.Call(Hash.LOAD_GLOBAL_WATER_FILE, 0);
		}
		catch (Exception ex) { GssiLog.Write("island link water: " + ex.Message); }
		Function.Call(Hash.SET_SCENARIO_GROUP_ENABLED, "Heist_Island_Peds", want);
		Function.Call(Hash.SET_AUDIO_FLAG, "PlayerOnDLCHeist4Island", want);
		Function.Call(Hash.SET_AMBIENT_ZONE_LIST_STATE_PERSISTENT, "AZL_DLC_Hei4_Island_Zones", want, true);
		Function.Call(Hash.SET_AMBIENT_ZONE_LIST_STATE_PERSISTENT, "AZL_DLC_Hei4_Island_Disabled_Zones", !want, true);
		Function.Call((Hash)0x399D2D3B33F1B8EBUL, "se_dlc_hei4_island_beach_party_music_new_01_left", false);
		Function.Call((Hash)0x399D2D3B33F1B8EBUL, "se_dlc_hei4_island_beach_party_music_new_02_right", false);
		GssiLog.Write("island link: рядом с островом " + (want ? "да" : "нет") + (heist ? " (ограбление)" : ""));
	}

	internal static readonly Dictionary<string, Blip> sale = new Dictionary<string, Blip>();
	private static readonly List<Blip> edge = new List<Blip>();
	private static int saleAt;

	private static void SaleBlips()
	{
		if (Game.GameTime < saleAt) return;
		saleAt = Game.GameTime + 8000;

		if (edge.Count == 0)
			foreach (Vector3 c in new[] { new Vector3(6400f, -6700f, 0f), new Vector3(3600f, -6700f, 0f), new Vector3(6400f, -4000f, 0f) })
			{
				Blip e = BlipReg.Make(c);
				e.Sprite = BlipSprite.Standard; e.Scale = 0.01f; e.Alpha = 0; e.IsShortRange = false;
				Function.Call(Hash.SET_BLIP_DISPLAY, e.Handle, 3);
				edge.Add(e);
			}
		var want = new Dictionary<string, KeyValuePair<Vector3, string>>();
		try
		{
			foreach (MapMarket.Item it in MapMarket.Items())
				if (!it.Owned && IslandBiz.IsIsland(it.Category, it.Location))
					want[it.Category + ":" + it.Location] = new KeyValuePair<Vector3, string>(it.Pos, "Продаётся: " + it.Name + " — $" + it.Price.ToString("N0"));
		}
		catch (Exception ex) { GssiLog.Write("island link sale: " + ex.Message); }
		if (!IslandMansion.Owned)
			want["mansion"] = new KeyValuePair<Vector3, string>(IslandMansion.Gate, "Продаётся: особняк Эль Рубио — $" + IslandMansion.Price.ToString("N0"));
		foreach (string k in new List<string>(sale.Keys))
			if (!want.ContainsKey(k)) { if (sale[k] != null && sale[k].Exists()) sale[k].Delete(); sale.Remove(k); }
		foreach (var w in want)
		{
			if (sale.TryGetValue(w.Key, out Blip b) && b != null && b.Exists()) continue;
			b = BlipReg.Make(w.Value.Key);
			b.Sprite = w.Key == "mansion" ? BlipSprite.SafehouseForSale : BlipSprite.BusinessForSale;
			b.Color = BlipColor.White;
			b.Scale = 0.8f;
			b.IsShortRange = false;
			b.Name = w.Value.Value;
			sale[w.Key] = b;
		}
	}

	private static void EnsureBlip()
	{
		if (blip != null && blip.Exists()) return;
		blip = BlipReg.Make(new Vector3(4475f, -4510f, 4f));
		blip.Sprite = BlipSprite.Airport;
		blip.Color = BlipColor.White;
		blip.Scale = 0.9f;
		blip.IsShortRange = false;
		blip.Name = "Кайо-Перико";
	}
}
