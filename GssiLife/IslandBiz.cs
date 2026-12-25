using System;
using System.Collections.Generic;
using System.Reflection;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class IslandBiz
{

	internal const int BunkerLoc = 11;
	internal const int ClubLoc = 12;
	internal const int McLoc = 4;

	internal static readonly Vector2 Center = new Vector2(4950f, -5150f);
	internal const float Radius = 2400f;

	internal static readonly Vector3 BunkerDoor = new Vector3(4527.6f, -4526.6f, 4.2f);
	internal static readonly Vector3 BunkerCar = new Vector3(4534.7f, -4543.4f, 5.3f);
	internal const float BunkerCarHeading = 180f;
	internal static readonly Vector3 BunkerGate = new Vector3(4527.6f, -4528.5f, 4.7f);

	internal static readonly Vector3 ClubDoor = new Vector3(4917.6f, -4913.7f, 3.4f);

	internal static readonly Vector3 WeedDoor = new Vector3(5328.5f, -5275.6f, 34.0f);
	internal static readonly Vector3 WeedVan = new Vector3(5340.5f, -5280.0f, 34.0f);
	internal static readonly Vector3 MethDoor = new Vector3(5100.3f, -4612.4f, 2.2f);
	internal static readonly Vector3 MethVan = new Vector3(5092.6f, -4680.1f, 3.4f);
	internal static readonly Vector3 CocaineDoor = new Vector3(5193.1f, -5134.4f, 3.3f);
	internal static readonly Vector3 CocaineVan = new Vector3(5216.7f, -5132.3f, 6.3f);
	internal static readonly Vector3 CashDoor = new Vector3(4996.0f, -5166.6f, 2.8f);
	internal static readonly Vector3 CashVan = new Vector3(4967.8f, -5203.4f, 2.5f);
	internal static readonly Vector3 DocsDoor = new Vector3(4923.4f, -5242.5f, 2.8f);
	internal static readonly Vector3 DocsVan = new Vector3(4924.8f, -5273.3f, 5.6f);

	private static readonly Vector2[] Ports = { new Vector2(1150f, -3520f), new Vector2(380f, -3400f), new Vector2(-250f, -3300f) };
	internal const float SeaSpeed = 26f;

	internal static Vector2 SeaPort(Random r) => Ports[r.Next(Ports.Length)];

	internal static float ExitHeading(string category, int loc)
	{
		if (!IsIsland(category, loc)) return -1f;
		return category == "bunker" ? BunkerCarHeading : 0f;
	}

	internal static bool OnIsland(Vector3 p) => OnIsland(new Vector2(p.X, p.Y));

	internal static bool OnIsland(Vector2 p)
	{
		float dx = p.X - Center.X, dy = p.Y - Center.Y;
		return dx * dx + dy * dy < Radius * Radius;
	}

	internal static bool IsIsland(string category, int loc)
	{
		if (loc < 0 || string.IsNullOrEmpty(category)) return false;
		if (category == "bunker") return loc >= BunkerLoc;
		if (category == "mc_clubhouse") return loc == ClubLoc;
		return loc == McLoc && McExtras.TypeOf(category) >= 0;
	}

	internal static bool Hidden(string category, int loc) => (category == "mc_clubhouse" && loc == ClubLoc) || (category == "bunker" && loc >= BunkerLoc);

	internal static bool IsIsland(BusinessState b) => b != null && IsIsland(b.Category, b.Location);

	private static int lastRefuse;

	internal static void Say(string text)
	{
		int now = Game.GameTime;
		if (now - lastRefuse < 4000 && lastRefuse != 0) return;
		lastRefuse = now;
		GssiLog.Write("island biz: " + text);
		try { Notification.PostTicker("~b~Кайо-Перико:~s~ " + text, isImportant: false); } catch { }
	}

	private sealed class Spot
	{
		public string Cat;
		public int Loc;
		public object Site;
		public bool Done;
		public int NextAt;
		public int Tries;
	}

	private static List<Spot> spots;
	private static int nextTick;

	private static void Build()
	{
		spots = new List<Spot>();
		if (BunkerCatalog.Sites.Length > BunkerLoc && !Hidden("bunker", BunkerLoc)) spots.Add(new Spot { Cat = "bunker", Loc = BunkerLoc, Site = BunkerCatalog.Sites[BunkerLoc] });
		if (ClubhouseCatalog.Addresses.Length > ClubLoc && !Hidden("mc_clubhouse", ClubLoc)) spots.Add(new Spot { Cat = "mc_clubhouse", Loc = ClubLoc, Site = ClubhouseCatalog.Addresses[ClubLoc] });
		foreach (McFactoryCatalog.Factory f in McFactoryCatalog.Factories)
			if (f.Sites.Length > McLoc) spots.Add(new Spot { Cat = f.Category, Loc = McLoc, Site = f.Sites[McLoc] });
		GssiLog.Write("island biz: адресов острова " + spots.Count + " (бункер " + BunkerLoc + ", клуб " + ClubLoc + ", цеха " + McLoc + ")");

		LogDoor("mc_weed:4", WeedDoor, "амбар плантации crop_barn_001");
		LogDoor("mc_meth:4", MethDoor, "строение северного дока docksa_04");
		LogDoor("mc_cocaine:4", CocaineDoor, "запертый склад druglockup_02");
		LogDoor("mc_cash:4", CashDoor, "склад южного дока warehousec_02");
		LogDoor("mc_documents:4", DocsDoor, "склад причала warehousec_07");
	}

	private static void LogDoor(string key, Vector3 p, string building) =>
		GssiLog.Write("island biz: вход " + key + " -> " + p.X.ToString("0.0") + "," + p.Y.ToString("0.0") + "," + p.Z.ToString("0.0") + " (здание: " + building + ")");

	private static FieldInfo EntranceField(object site) => site.GetType().GetField("Entrance", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

	internal static void Tick()
	{
		int now = Game.GameTime;
		if (now < nextTick) return;
		nextTick = now + 700;
		try
		{
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || !OnIsland(me.Position)) return;
			if (spots == null) Build();
			Vector3 p = me.Position;
			foreach (Spot s in spots)
			{
				if (s.Done || now < s.NextAt) continue;
				FieldInfo fi = EntranceField(s.Site);
				if (fi == null) { s.Done = true; continue; }
				Vector3 e = (Vector3)fi.GetValue(s.Site);
				float dx = p.X - e.X, dy = p.Y - e.Y;
				float d2 = dx * dx + dy * dy;
				if (d2 > 120f * 120f) continue;
				s.NextAt = now + (s.Tries < 8 ? 1500 : 5000);
				s.Tries++;
				float probe = (d2 < 25f * 25f ? p.Z : e.Z) + 1.5f;
				OutputArgument gz = new OutputArgument();
				if (!Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, e.X, e.Y, probe, gz, false, false)) continue;
				float z = gz.GetResult<float>();
				if (Math.Abs(z - probe) > 8f) continue;
				if (z < 0.9f)
				{
					s.Done = true;
					GssiLog.Write("island biz: " + s.Cat + ":" + s.Loc + " похоже на воду (земля z=" + z.ToString("0.0") + ") — перенесите вход: F3 → Бизнесы → «Входы: правка»");
					continue;
				}
				float nz = z + 1.0f;
				s.Done = true;
				if (Math.Abs(nz - e.Z) < 0.25f) { GssiLog.Write("island biz: " + s.Cat + ":" + s.Loc + " высота входа верна z=" + e.Z.ToString("0.0")); continue; }
				fi.SetValue(s.Site, new Vector3(e.X, e.Y, nz));
				if (s.Cat == "bunker") BunkerWorld.IslandShift(nz - e.Z);
				EntranceBook.Entry en = EntranceBook.Find(s.Cat, s.Loc);
				if (en != null && !en.Edited) { en.Pos = new Vector3(e.X, e.Y, nz); en.Default = en.Pos; en.GroundZ = float.NaN; }
				GssiLog.Write("island biz: " + s.Cat + ":" + s.Loc + " высота входа " + e.Z.ToString("0.0") + " -> " + nz.ToString("0.0") + " (земля " + z.ToString("0.0") + ")");
			}
		}
		catch (Exception ex) { GssiLog.Write("island biz tick: " + ex.Message); nextTick = now + 10000; }
	}
}
