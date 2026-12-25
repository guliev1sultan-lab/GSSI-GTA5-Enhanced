using System;
using GTA;
using GTA.Math;

namespace GssiLife;

internal static class OnlineBuildings
{
	private sealed class Building
	{
		public string Category;
		public int Location;
		public Vector3 At;
		public string[] Ipls;

		public Building(string category, int location, float x, float y, float z, params string[] ipls)
		{
			Category = category;
			Location = location;
			At = new Vector3(x, y, z);
			Ipls = ipls;
		}
	}

	private static readonly string[] SalvageReds = { "m23_2_sp1_03_Reds", "m23_2_sc1_03_Reds", "m23_2_id2_04_Reds", "m23_2_cs4_11_Reds", "m23_2_cs1_05_Reds" };

	private static readonly Building[] Buildings =
	{

		new Building("salvage_yard", 0, -193.6194f, 6267.33f, 31.47225f, SalvageReds),
		new Building("salvage_yard", 1, 2512.824f, 4108.924f, 38.59916f, SalvageReds),
		new Building("salvage_yard", 2, 1191.466f, -1261.536f, 35.15042f, SalvageReds),
		new Building("salvage_yard", 3, -15.02527f, -1310.4f, 29.24864f, SalvageReds),
		new Building("salvage_yard", 4, -512.0999f, -1738.441f, 19.27324f, SalvageReds),

		new Building("bail_office", 0, -63.5f, 6522.4f, 31f, "m24_1_bailoffice_paletobay"),
		new Building("bail_office", 1, 129.1f, -1718.1f, 29f, "m24_1_bailoffice_davis"),
		new Building("bail_office", 2, -1409.6f, -658.1f, 28f, "m24_1_bailoffice_delperro"),
		new Building("bail_office", 3, 487.3f, -947.6f, 27f, "m24_1_bailoffice_missionrow"),
		new Building("bail_office", 4, 123.3f, 9.7f, 68f, "m24_1_bailoffice_vinewood"),

		new Building("carwash", -1, 26.3f, -1409.75f, 29.33f, "m25_1_carwash"),
		new Building("smoke_on_the_water", -1, -1163.74f, -1565.76f, 4.42f, "m25_1_smokeonthewater"),
		new Building("higgins_helitours", -1, -753.638f, -1512.132f, 5.02f, "m25_1_helitours")
	};

	private static int nextCheck;

	internal static void Tick(PlayerState s)
	{
		if (s == null || Game.GameTime < nextCheck)
		{
			return;
		}
		nextCheck = Game.GameTime + 2000;
		try
		{
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists())
			{
				return;
			}
			Vector3 pos = me.Position;
			for (int i = 0; i < Buildings.Length; i++)
			{
				Building b = Buildings[i];
				string key = "bldg_" + b.Category + "_" + i;
				if (SimpleBiz.Is(b.Category) || !Owns(s, b))
				{
					BusinessKit.ForgetIpls(key, true);
					continue;
				}
				BusinessKit.NearIpls(key, b.Ipls, b.At, pos.DistanceTo(b.At));
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("buildings: " + ex.Message);
		}
	}

	private static bool Owns(PlayerState s, Building b)
	{
		foreach (BusinessState x in s.Businesses.Values)
		{
			if (x.Owned && x.Category == b.Category && (b.Location < 0 || x.Location == b.Location))
			{
				return true;
			}
		}
		return false;
	}
}
