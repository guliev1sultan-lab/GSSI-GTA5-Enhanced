using System;
using GTA.Math;

namespace GssiLife;

public static class OfficeGarageCatalog
{
	public const int Modules = 3;

	public const int VehiclesPerModule = 20;

	public const int LevelsPerModule = 3;

	public const long WorkshopPrice = 900000L;

	private static readonly int[] ModulePrices = new int[3] { 1150000, 855000, 745000 };

	private static readonly string[] OfficeCodes = new string[4] { "sm_15", "dt1_02", "sm_13", "dt1_11" };

	private static readonly Vector3[] StreetMarkers = new Vector3[4]
	{
		new Vector3(-1363.9f, -472.358f, 31f),
		new Vector3(-144.336f, -577.952f, 31f),
		new Vector3(-1536.83f, -578.003f, 24f),
		new Vector3(-83.41f, -816.838f, 35f)
	};

	private static readonly Vector3[] StreetExits = new Vector3[4]
	{
		new Vector3(-1372.57f, -473.9286f, 30.8f),
		new Vector3(-148.28f, -591.094f, 31.77f),
		new Vector3(-1547.49f, -566.3286f, 25f),
		new Vector3(-81.31041f, -805.5f, 35.9f)
	};

	private static readonly float[] ExitHeadings = new float[4] { 103f, 154f, 35f, -13f };

	private static readonly Vector3[,] LiftAnchors = new Vector3[4, 3]
	{
		{
			new Vector3(-1379.593f, -480.74f, 54.92f),
			new Vector3(-1379.442f, -480.8f, 46.92f),
			new Vector3(-1384.057f, -472.39f, 54.92f)
		},
		{
			new Vector3(-181.83f, -581.63f, 133.82f),
			new Vector3(-107.92f, -568.04f, 133.82f),
			new Vector3(-140.79f, -638.41f, 133.82f)
		},
		{
			new Vector3(-1578.624f, -576.4f, 84.32f),
			new Vector3(-1577.924f, -564.58f, 84.32f),
			new Vector3(-1566.114f, -565.18f, 84.32f)
		},
		{
			new Vector3(-76.96f, -829.3f, 219.82f),
			new Vector3(-63.63f, -817.52f, 219.82f),
			new Vector3(-86.65f, -820.49f, 219.82f)
		}
	};

	private static readonly Vector3[,] InteriorMarkers = new Vector3[4, 3]
	{
		{
			new Vector3(-1375f, -487f, 56f),
			new Vector3(-1375f, -487f, 41f),
			new Vector3(-1388f, -465f, 57f)
		},
		{
			new Vector3(-177f, -588f, 135f),
			new Vector3(-102f, -573f, 135f),
			new Vector3(-148f, -640f, 135f)
		},
		{
			new Vector3(-1582f, -583f, 85f),
			new Vector3(-1584f, -560f, 85f),
			new Vector3(-1561f, -559f, 85f)
		},
		{
			new Vector3(-76f, -836f, 221f),
			new Vector3(-55f, -817f, 221f),
			new Vector3(-94f, -820f, 221f)
		}
	};

	private static readonly Vector3[] WorkshopProbes = new Vector3[4]
	{
		new Vector3(-1391.245f, -473.9638f, 77.2f),
		new Vector3(-146.6166f, -596.6301f, 166f),
		new Vector3(-1578.023f, -576.4251f, 104.2f),
		new Vector3(-73.9039f, -821.6204f, 284f)
	};

	private static readonly Vector3[] WorkshopStations = new Vector3[4]
	{
		new Vector3(-1393f, -476f, 77f),
		new Vector3(-142f, -598f, 166f),
		new Vector3(-1573f, -578f, 104f),
		new Vector3(-69f, -821f, 284f)
	};

	private static readonly Vector3[,] GarageProbes = new Vector3[4, 3]
	{
		{
			new Vector3(-1388.84f, -478.7402f, 56.1f),
			new Vector3(-1388.86f, -478.7574f, 48.1f),
			new Vector3(-1374.682f, -474.3586f, 56.1f)
		},
		{
			new Vector3(-191.0133f, -579.1428f, 135f),
			new Vector3(-117.4989f, -568.1132f, 135f),
			new Vector3(-136.078f, -630.1852f, 135f)
		},
		{
			new Vector3(-1581.112f, -567.245f, 85.5f),
			new Vector3(-1568.739f, -562.0455f, 85.5f),
			new Vector3(-1563.557f, -574.4314f, 85.5f)
		},
		{
			new Vector3(-84.2193f, -823.0851f, 221f),
			new Vector3(-69.8627f, -824.7498f, 221f),
			new Vector3(-80.4318f, -813.2536f, 221f)
		}
	};

	public static int ModulePrice(int module)
	{
		Validate(0, module);
		return ModulePrices[module];
	}

	public static Vector3 StreetMarker(int office)
	{
		Validate(office, 0);
		return StreetMarkers[office];
	}

	public static Vector3 StreetExit(int office, out float heading)
	{
		Validate(office, 0);
		heading = ExitHeadings[office];
		return StreetExits[office];
	}

	public static Vector3 InteriorMarker(int office, int module)
	{
		Validate(office, module);
		return InteriorMarkers[office, module];
	}

	public static Vector3 LiftAnchor(int office, int module)
	{
		Validate(office, module);
		return LiftAnchors[office, module];
	}

	public static Vector3 WorkshopStation(int office)
	{
		Validate(office, 0);
		return WorkshopStations[office];
	}

	public static string GarageIpl(int office, int module)
	{
		Validate(office, module);
		return "imp_" + OfficeCodes[office] + "_cargarage_" + "abc"[module];
	}

	public static Vector3 GarageProbe(int office, int module)
	{
		Validate(office, module);
		return GarageProbes[office, module];
	}

	public static string WorkshopIpl(int office)
	{
		Validate(office, 0);
		return "imp_" + OfficeCodes[office] + "_modgarage";
	}

	public static Vector3 WorkshopProbe(int office)
	{
		Validate(office, 0);
		return WorkshopProbes[office];
	}

	public static int SlotIndex(int level, int bay)
	{
		if (level < 0 || level >= 3)
		{
			throw new ArgumentOutOfRangeException("level");
		}
		int num = ((level == 0) ? 6 : 7);
		if (bay < 0 || bay >= num)
		{
			throw new ArgumentOutOfRangeException("bay");
		}
		return (level == 0) ? bay : (6 + (level - 1) * 7 + bay);
	}

	private static void Validate(int office, int module)
	{
		if (office < 0 || office >= OfficeCodes.Length)
		{
			throw new ArgumentOutOfRangeException("office");
		}
		if (module < 0 || module >= 3)
		{
			throw new ArgumentOutOfRangeException("module");
		}
	}
}
