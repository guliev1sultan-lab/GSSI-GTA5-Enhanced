using System;
using System.Linq;
using GTA;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class GarmentExtras
{
	internal const int UnitPrice = 1500;
	private static int nextMake;
	private static long nextWholesale;

	private static bool wired;

	internal static void Tick(PlayerState s, Action save)
	{
		if (s == null) return;

		try
		{
			if (!wired)
			{
				PropertyDef d = PropertyRegistry.Find("garment_factory");
				if (d != null)
				{
					wired = true;
					if (d.Inside == null) d.Inside = GarmentComputer.Inside;
					if (d.Sets == null) d.Sets = GarmentFiles.Sets;
					GssiLog.Write("garment: computer and sets wired");
				}
			}
			GarmentComputer.Tick();
			GarmentFiles.Tick(s, save);
			GarmentMission.Tick(s, save);
		}
		catch (Exception ex) { GssiLog.Write("garment: tick " + ex.Message); }
		BusinessState g = s.Businesses.Values.FirstOrDefault(b => b.Owned && b.Category == "garment_factory");
		Exterior(g != null);
		if (g == null || !OwnerPicks.Mech("garment_factory", "chain")) return;
		ProductionLog.Note("швейная фабрика", g, 100, g.Staff > 0 ? 1 : 0);
		if (Game.GameTime >= nextMake)
		{
			bool staff = g.Staff > 0 || LaptopApps.StaffBonus(s, g) > 0;
			nextMake = Game.GameTime + (staff ? 60000 : 120000);
			if (g.Supplies >= 2 && g.Stock < 100)
			{
				g.Supplies -= 2;
				g.Stock++;
				if (g.Supplies < 2) GssiNotify.Job("Швейная фабрика", "ткань закончилась");
			}
		}
		long now = DateTime.UtcNow.Ticks / TimeSpan.TicksPerMinute;
		if (nextWholesale == 0) nextWholesale = now + 48;
		if (now >= nextWholesale)
		{
			nextWholesale = now + 48;
			int n = Math.Min(10, g.Stock);
			if (n > 0)
			{
				g.Stock -= n;
				long pay = n * 1000L;
				GssiLedger.Income("garment_factory", pay, "Оптовик забрал одежду");
				GssiNotify.Auto("Швейная фабрика: оптовик забрал " + n + " партий, +$" + pay.ToString("N0"));
				try { save(); } catch { }
			}
		}
	}

	private static readonly string[] ExteriorIpls = { "m24_2_garment_factory_door", "m24_2_garment_factory", "m24_2_legacy_fixes" };
	private static int nextExterior;
	private static bool exteriorLogged;

	private static void Exterior(bool owned)
	{
		if (owned) ScanDoor();
		if (!owned || Game.GameTime < nextExterior) return;
		nextExterior = Game.GameTime + 5000;
		try
		{
			foreach (string ipl in ExteriorIpls)
			{
				if (Function.Call<bool>(Hash.IS_IPL_ACTIVE, ipl)) continue;
				Function.Call(Hash.REQUEST_IPL, ipl);
				GssiLog.Write("garment: exterior ipl " + ipl + " requested");
			}
			if (!exteriorLogged)
			{
				exteriorLogged = true;
				GssiLog.Write("garment: exterior door=" + Function.Call<bool>(Hash.IS_IPL_ACTIVE, ExteriorIpls[0]) + " factory=" + Function.Call<bool>(Hash.IS_IPL_ACTIVE, ExteriorIpls[1]));
			}
		}
		catch (Exception ex) { GssiLog.Write("garment: exterior " + ex.Message); }
	}

	private static bool doorScanned;
	internal static void ScanDoor()
	{
		if (doorScanned) return;
		GTA.Math.Vector3 door = new GTA.Math.Vector3(718.12f, -975.91f, 24.91f);
		Ped me = Game.Player.Character;
		if (me == null || me.Position.DistanceTo(door) > 12f) return;
		doorScanned = true;
		try
		{
			foreach (Prop pr in World.GetNearbyProps(door, 6f))
			{
				GssiLog.Write("garment door prop: hash " + pr.Model.Hash + " (0x" + ((uint)pr.Model.Hash).ToString("X8") + ") at " + pr.Position + " dist " + pr.Position.DistanceTo(door).ToString("0.0"));
			}
			GssiLog.Write("garment door scan done");
		}
		catch (Exception ex) { GssiLog.Write("garment door scan: " + ex.Message); }
	}

	internal static string BuyFabric(BusinessState g)
	{
		if (g.Supplies >= 100) return "Склад ткани полон";
		if (!BusinessBank.Need("garment_factory", 6000)) return "Нужно $6 000";
		GssiLedger.Expense("garment_factory", 6000, "Закупка ткани");
		g.Supplies = Math.Min(100, g.Supplies + 40);
		return "Ткань: " + g.Supplies + "/100";
	}
}
