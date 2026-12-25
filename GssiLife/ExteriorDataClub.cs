using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal static class ExteriorDataClub
{
	private static ExteriorData1.DoorScene D(string name, float px, float py, float pz, float inH, float cx, float cy, float cz, float rx, float ry, float rz, float fov)
	{
		return new ExteriorData1.DoorScene { Name = name, Point = new Vector3(px, py, pz), ExitHeading = (inH + 180f) % 360f, CamP = new Vector3(cx, cy, cz), CamR = new Vector3(rx, ry, rz), CamF = fov };
	}

	private static ExteriorData2.ExitScene X(float inH, float cx, float cy, float cz, float rx, float ry, float rz, float fov)
	{
		return new ExteriorData2.ExitScene { Heading = (inH + 180f) % 360f, Cam = new Vector3(cx, cy, cz), CamRot = new Vector3(rx, ry, rz), Fov = fov };
	}

	internal static readonly ExteriorData1.DoorScene[] Doors = new ExteriorData1.DoorScene[10]
	{
		D("club Elysian Island", 195.534f, -3168.88f, 4.7903f, 270f, 195.7928f, -3162.765f, 6.3781f, -3.3617f, -0.0138f, 175.6586f, 24.903f),
		D("club LSIA", -675.225f, -2459.15f, 12.8444f, 332f, -681.7309f, -2455.3752f, 15.1347f, -8.855f, 0.0247f, -119.3388f, 22.2466f),
		D("club Vespucci Canals", -1174.85f, -1152.3f, 4.56128f, 105.5f, -1175.3407f, -1151.5372f, 6.3319f, -6.364f, -0.0184f, -147.2254f, 30.4384f),
		D("club Cypress Flats", 871.47f, -2099.57f, 29.3768f, 271.9949f, 870.874f, -2104.2908f, 31.1287f, -4.503f, -0.0326f, 1.4382f, 30.5624f),
		D("club Mission Row", 345.7519f, -978.8848f, 28.2681f, 90f, 345.7383f, -972.8771f, 29.8109f, -0.3374f, -0.0272f, -173.5036f, 21.8576f),
		D("club La Mesa", 757.009f, -1332.32f, 26.1802f, 354.7854f, 766.9297f, -1332.1254f, 26.405f, 5.1238f, -0.0324f, 101.1261f, 20.0722f),
		D("club Strawberry", -120.906f, -1260.49f, 28.2088f, 90f, -120.2416f, -1252.5824f, 29.5363f, 0.4478f, -0.0047f, 178.3607f, 23.1452f),
		D("club Del Perro", -1283.38f, -649.916f, 25.5198f, 212.1381f, -1281.8516f, -648.2418f, 28.0509f, -15.1256f, -0.0016f, 144.3962f, 31.5705f),
		D("club Downtown Vinewood", 373.05f, 252.13f, 101.9097f, 160f, 365.8969f, 254.6099f, 104.4705f, -10.1362f, -0.0298f, -104.906f, 17.3858f),
		D("club West Vinewood", 5.53709f, 221.35f, 106.6566f, 70f, 2.6233f, 214.96f, 108.2002f, -3.6361f, -0.021f, -16.8917f, 22.6597f)
	};

	internal static readonly ExteriorData2.ExitScene[] Exits = new ExteriorData2.ExitScene[10]
	{
		X(270f, 165.8182f, -3111.9749f, 9.2922f, -1.4158f, 0f, -154.7472f, 23.9466f),
		X(332f, -710.5236f, -2466.343f, 16.6375f, 0.8154f, -0.0557f, -73.0783f, 32.7225f),
		X(105.5f, -1165.6947f, -1132.5479f, 7.01f, 2.4561f, -0.1432f, 159.1615f, 44.3756f),
		X(271.9949f, 859.2952f, -2077.384f, 32f, 6.983f, -0.0846f, -141.1513f, 41.6961f),
		X(90f, 353.0908f, -944.127f, 36.5719f, -9.5129f, 0.055f, 169.6899f, 26.5215f),
		X(354.7854f, 774.9752f, -1346.5548f, 28.0999f, 5.7589f, 0.0026f, 43.047f, 47.2371f),
		X(90f, -83.4536f, -1300.0598f, 34.355f, 6.6798f, 0.1368f, 52.8183f, 39.7724f),
		X(212.1381f, -1283.1177f, -626.3682f, 28.5328f, 9.9341f, -0.1005f, -175.6886f, 52.5911f),
		X(160f, 405.0143f, 277.6437f, 106.8855f, 10.0144f, 0.1097f, 130.9049f, 41.9232f),
		X(70f, 25.287f, 227.52f, 109.8637f, 7.0436f, 0.1001f, 104.4277f, 42.5363f)
	};

	internal static readonly string[] ScenarioGroups = new string[10]
	{
		"CLUB_ELYSIAN_ISLAND_WAREHOUSE", "CLUB_LSIA_WAREHOUSE", "CLUB_VESPUCCI_CANALS_BUILDING", "CLUB_CYPRESS_FLATS_WAREHOUSE", "CLUB_MISSION_ROW_BUILDING",
		"CLUB_LA_MESA_WAREHOUSE", "CLUB_STRAWBERRY_WAREHOUSE", "CLUB_DEL_PERRO_BUILDING", "CLUB_VINEWOOD_DT", "CLUB_WEST_VINEWOOD_BUILDING"
	};

	internal static bool WalkIn(int loc, Ped me)
	{
		return loc >= 0 && loc < Doors.Length && ExteriorData1.DoorIn(Doors[loc], me);
	}

	internal static bool WalkOut(int loc, Ped me, Vector3 to)
	{
		return loc >= 0 && loc < Exits.Length && ExteriorExit.Out(me, to, Exits[loc], -1f, "club " + loc);
	}

	private static int groupOn = -1;

	private static int nextCheck;

	private static readonly bool[] logged = new bool[10];

	internal static void Tick(int loc, Vector3 entrance, Ped me)
	{
		if (Game.GameTime < nextCheck) return;
		nextCheck = Game.GameTime + 1000;
		try
		{
			int want = -1;
			if (loc >= 0 && loc < ScenarioGroups.Length && me != null && me.Exists())
			{
				float d = me.Position.DistanceTo(entrance);
				if (d <= 150f || (groupOn == loc && d <= 170f)) want = loc;
			}
			if (want == groupOn) return;
			if (groupOn >= 0) Set(groupOn, false);
			groupOn = want;
			if (want >= 0) Set(want, true);
		}
		catch (Exception ex)
		{
			GssiLog.Write("club exterior: " + ex.Message);
		}
	}

	private static void Set(int loc, bool on)
	{
		string g = ScenarioGroups[loc];
		bool exists = Function.Call<bool>(Hash.DOES_SCENARIO_GROUP_EXIST, g);
		if (!logged[loc] || !on)
		{
			logged[loc] = true;
			GssiLog.Write("club exterior: queue group " + g + (exists ? (on ? " ON" : " off") : " NOT FOUND in this game"));
		}
		if (exists && Function.Call<bool>(Hash.IS_SCENARIO_GROUP_ENABLED, g) != on)
		{
			Function.Call(Hash.SET_SCENARIO_GROUP_ENABLED, g, on);
		}
	}

	internal static void Cleanup()
	{
		try
		{
			if (groupOn >= 0) Set(groupOn, false);
		}
		catch { }
		groupOn = -1;
	}
}
