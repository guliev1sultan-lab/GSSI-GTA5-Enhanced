using System;
using System.Collections.Generic;
using GTA.Math;

namespace GssiLife;

internal static class ClubMissionData
{
	internal sealed class Ped
	{
		internal string Model;

		internal string Weapon;

		internal Vector3 Pos;

		internal float Heading;

		internal bool InVehicle;
	}

	internal sealed class Veh
	{
		internal string Model;

		internal Vector3 Pos;

		internal float Heading;
	}

	internal sealed class Prop
	{
		internal string Model;

		internal Vector3 Pos;

		internal float Heading;
	}

	internal sealed class Entry
	{
		internal int Variant;

		internal int Location;

		internal string PlayerVehicle;

		internal Vector3[] Drops;

		internal Ped[] Peds;

		internal Veh[] Vehicles;

		internal Prop[] Props;
	}

	internal static readonly Dictionary<int, Entry[]> ByVariant;

	static ClubMissionData()
	{
		ByVariant = new Dictionary<int, Entry[]>();
		foreach (Entry item in new List<Entry>
		{
			new Entry
			{
				Variant = 6,
				Location = 60,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[1]
				{
					new Vector3(2503.839f, 4194.739f, 38.94f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 6,
				Location = 61,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[1]
				{
					new Vector3(376.4933f, 2964.435f, 40.2721f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 6,
				Location = 62,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[1]
				{
					new Vector3(-224.574f, 6348.508f, 31.205f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 6,
				Location = 63,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[1]
				{
					new Vector3(2612.356f, 3266.918f, 54.213f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 6,
				Location = 64,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[1]
				{
					new Vector3(2412.4495f, 4989.678f, 45.2433f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 7,
				Location = 65,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[5]
				{
					new Vector3(979.542f, -2435.252f, 27.622f),
					new Vector3(835.2808f, -914.342f, 24.7035f),
					new Vector3(-975.03f, -1103.839f, 1.138f),
					new Vector3(-35.673f, -70.507f, 58.144f),
					new Vector3(-42.508f, -1678.189f, 28.43f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 7,
				Location = 66,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[5]
				{
					new Vector3(-1354.94f, -146.518f, 47.556f),
					new Vector3(-3182.638f, 1273.0726f, 11.53f),
					new Vector3(-413.3363f, 869.2361f, 231.731f),
					new Vector3(1014.0396f, -694.314f, 55.9243f),
					new Vector3(-104.792f, 2796.106f, 52.33f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 7,
				Location = 67,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[5]
				{
					new Vector3(2687.797f, 3455.442f, 54.776f),
					new Vector3(1520.1738f, 1726.0955f, 109.0082f),
					new Vector3(1694.6039f, 4940.7114f, 41.2138f),
					new Vector3(1912.6696f, 3886.164f, 31.2114f),
					new Vector3(165.9025f, 3084.3997f, 42.1881f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 8,
				Location = 68,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[3]
				{
					new Vector3(-1942.2904f, 583.1562f, 117.9048f),
					new Vector3(739.4896f, 2574.564f, 74.4682f),
					new Vector3(2022.6547f, 4973.7896f, 40.2462f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 8,
				Location = 69,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[3]
				{
					new Vector3(-360.4691f, -225.2483f, 36.2047f),
					new Vector3(814.1248f, 2180.9846f, 51.2682f),
					new Vector3(1333.2238f, 4328.627f, 36.905f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 8,
				Location = 70,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[3]
				{
					new Vector3(946.3093f, -254.5572f, 66.5376f),
					new Vector3(182.8655f, 2225.2688f, 89.0457f),
					new Vector3(-570.7504f, 5253.9126f, 69.4678f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 9,
				Location = 71,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[3]
				{
					new Vector3(78.2739f, 108.7916f, 78.1547f),
					new Vector3(401.3451f, 2960.9324f, 39.985f),
					new Vector3(-204.459f, 6534.788f, 10.098f)
				},
				Peds = new Ped[9]
				{
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-253.6976f, 6481.6675f, 10.3806f),
						Heading = 118.7997f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-256.5499f, 6488.5903f, 10.5612f),
						Heading = 140.5995f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-255.3678f, 6494.9155f, 10.43f),
						Heading = 143.5994f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-249.8232f, 6488.0303f, 10.3591f),
						Heading = 125.3993f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-261.2525f, 6493.056f, 10.0709f),
						Heading = 149.3992f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-246.8141f, 6482.183f, 10.4148f),
						Heading = 109.799f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-255.5302f, 6476.581f, 10.4861f),
						Heading = 107.1987f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-252.8314f, 6492.959f, 10.5207f),
						Heading = 128.7985f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-253.2473f, 6486.5312f, 10.3549f),
						Heading = 119.7984f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[3]
				{
					new Veh
					{
						Model = "gburrito",
						Pos = new Vector3(-249.4805f, 6484.9893f, 10.2887f),
						Heading = 257.9998f
					},
					new Veh
					{
						Model = "gburrito",
						Pos = new Vector3(-259.6397f, 6494.89f, 10.1407f),
						Heading = 59.1995f
					},
					new Veh
					{
						Model = "slamvan2",
						Pos = new Vector3(-253.7026f, 6490.204f, 10.4352f),
						Heading = 36.9995f
					}
				},
				Props = new Prop[3]
				{
					new Prop
					{
						Model = "prop_skip_06a",
						Pos = new Vector3(-252.7959f, 6478.9062f, 10.4354f),
						Heading = 130.1992f
					},
					new Prop
					{
						Model = "prop_boxpile_02b",
						Pos = new Vector3(-258.2581f, 6490.3496f, 10.7331f),
						Heading = 257.9998f
					},
					new Prop
					{
						Model = "prop_boxpile_02b",
						Pos = new Vector3(-254.3027f, 6484.8857f, 10.5324f),
						Heading = 131.9998f
					}
				}
			},
			new Entry
			{
				Variant = 9,
				Location = 72,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[3]
				{
					new Vector3(-941.7141f, 299.7435f, 69.7683f),
					new Vector3(1139.6355f, -871.3715f, 52.8759f),
					new Vector3(-383.506f, -2500.2478f, 5.0008f)
				},
				Peds = new Ped[9]
				{
					new Ped
					{
						Model = "G_M_Y_Korean_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-326.5845f, -2547.8499f, 5.0006f),
						Heading = 235f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Korean_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-319.808f, -2542.22f, 5.0006f),
						Heading = 201.4f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Korean_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-328.4217f, -2542.7156f, 5.0006f),
						Heading = 220.2f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Korean_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-334.6011f, -2550.5698f, 5.0006f),
						Heading = 228f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Korean_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-323.4081f, -2542.0752f, 5.0006f),
						Heading = 226.6f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Korean_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-331.026f, -2547.9722f, 5.0006f),
						Heading = 229.6f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Korean_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-334.4609f, -2545.2422f, 5.0007f),
						Heading = 227.4f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Korean_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-326.1193f, -2538.343f, 5.0006f),
						Heading = 214.1999f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Korean_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-331.2742f, -2541.8801f, 5.0006f),
						Heading = 216.5998f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[3]
				{
					new Veh
					{
						Model = "kuruma",
						Pos = new Vector3(-325.2544f, -2540.5938f, 5.0006f),
						Heading = 309.4f
					},
					new Veh
					{
						Model = "kuruma",
						Pos = new Vector3(-333.2641f, -2547.669f, 5.0006f),
						Heading = 156.4f
					},
					new Veh
					{
						Model = "kuruma",
						Pos = new Vector3(-327.7825f, -2546.2695f, 5.0006f),
						Heading = 109.999f
					}
				},
				Props = new Prop[3]
				{
					new Prop
					{
						Model = "prop_pipes_02b",
						Pos = new Vector3(-313.558f, -2540.5342f, 5.0008f),
						Heading = 139.5999f
					},
					new Prop
					{
						Model = "prop_boxpile_02b",
						Pos = new Vector3(-330.0609f, -2550.8308f, 5.1252f),
						Heading = 251.9987f
					},
					new Prop
					{
						Model = "prop_boxpile_02b",
						Pos = new Vector3(-323.0106f, -2544.8145f, 5.1252f),
						Heading = 40.1984f
					}
				}
			},
			new Entry
			{
				Variant = 9,
				Location = 73,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[3]
				{
					new Vector3(-1223.1747f, -265.3303f, 37.3923f),
					new Vector3(278.7097f, 2842.942f, 42.6308f),
					new Vector3(2710.1223f, 4155.643f, 41.5f)
				},
				Peds = new Ped[9]
				{
					new Ped
					{
						Model = "A_M_M_Hillbilly_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(2710.5747f, 4193.949f, 42.7753f),
						Heading = 4.9992f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Hillbilly_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(2704.04f, 4195.8164f, 42.8875f),
						Heading = 12.799f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Hillbilly_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(2704.4983f, 4189.8774f, 42.7691f),
						Heading = 355.9991f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Hillbilly_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(2711.227f, 4189.3716f, 42.6762f),
						Heading = 11.5989f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Hillbilly_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(2715.475f, 4193.9907f, 42.6546f),
						Heading = 19.9989f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Hillbilly_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(2700.382f, 4191.9956f, 42.9431f),
						Heading = 345.7988f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Hillbilly_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(2708.751f, 4186.515f, 42.6663f),
						Heading = 0.199f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Hillbilly_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(2701.233f, 4187.968f, 42.8911f),
						Heading = 0.199f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Hillbilly_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(2716.3127f, 4189.121f, 42.5431f),
						Heading = 0.199f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[3]
				{
					new Veh
					{
						Model = "bodhi2",
						Pos = new Vector3(2714.6946f, 4191.172f, 42.5929f),
						Heading = 302.3999f
					},
					new Veh
					{
						Model = "rebel",
						Pos = new Vector3(2707.848f, 4191.9307f, 42.7334f),
						Heading = 275.1998f
					},
					new Veh
					{
						Model = "rebel",
						Pos = new Vector3(2700.8657f, 4190.42f, 42.9373f),
						Heading = 118.5996f
					}
				},
				Props = new Prop[3]
				{
					new Prop
					{
						Model = "prop_boxpile_02b",
						Pos = new Vector3(2712.467f, 4193.379f, 42.833f),
						Heading = 71.599f
					},
					new Prop
					{
						Model = "prop_boxpile_02b",
						Pos = new Vector3(2703.872f, 4194.1665f, 42.9641f),
						Heading = 187.3995f
					},
					new Prop
					{
						Model = "prop_boxpile_02b",
						Pos = new Vector3(2706.9075f, 4187.2295f, 42.8795f),
						Heading = 239.5989f
					}
				}
			},
			new Entry
			{
				Variant = 10,
				Location = 74,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[3]
				{
					new Vector3(260.2387f, -1769.4193f, 27.5191f),
					new Vector3(115.181f, 98.052f, 79.762f),
					new Vector3(-696.108f, -979.76f, 19.39f)
				},
				Peds = new Ped[17]
				{
					new Ped
					{
						Model = "A_F_Y_FemaleAgent",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-695.1247f, -988.6584f, 19.3898f),
						Heading = 3f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_M_HighSec_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-693.3476f, -990.0684f, 19.39f),
						Heading = 24f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_M_HighSec_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-696.6201f, -990.117f, 19.3896f),
						Heading = 357.7995f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-690.849f, -977.285f, 19.391f),
						Heading = 155.2f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[8]
				{
					new Veh
					{
						Model = "nightshark",
						Pos = new Vector3(-699.099f, -988.335f, 19.389f),
						Heading = 298.2f
					},
					new Veh
					{
						Model = "mesa3",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					},
					new Veh
					{
						Model = "mesa3",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					},
					new Veh
					{
						Model = "mesa3",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					},
					new Veh
					{
						Model = "mesa3",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					},
					new Veh
					{
						Model = "mesa3",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					},
					new Veh
					{
						Model = "mesa3",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					},
					new Veh
					{
						Model = "mesa3",
						Pos = new Vector3(-688.791f, -981.056f, 19.39f),
						Heading = 205.2f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 10,
				Location = 75,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[3]
				{
					new Vector3(535.1695f, 2659.9463f, 41.3928f),
					new Vector3(2428.8044f, 4982.5425f, 44.8998f),
					new Vector3(-761.4f, 5539.962f, 32.486f)
				},
				Peds = new Ped[17]
				{
					new Ped
					{
						Model = "A_F_Y_FemaleAgent",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-753.2964f, 5535.0713f, 32.4857f),
						Heading = 91.1999f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_M_HighSec_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-751.9077f, 5536.291f, 32.4857f),
						Heading = 91.1999f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_M_HighSec_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-752.1079f, 5533.8633f, 32.4857f),
						Heading = 75.5999f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-768.944f, 5532.949f, 32.48f),
						Heading = 265.599f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[8]
				{
					new Veh
					{
						Model = "nightshark",
						Pos = new Vector3(-753.118f, 5531.254f, 32.486f),
						Heading = 30.8f
					},
					new Veh
					{
						Model = "mesa3",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					},
					new Veh
					{
						Model = "mesa3",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					},
					new Veh
					{
						Model = "mesa3",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					},
					new Veh
					{
						Model = "mesa3",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					},
					new Veh
					{
						Model = "mesa3",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					},
					new Veh
					{
						Model = "mesa3",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					},
					new Veh
					{
						Model = "mesa3",
						Pos = new Vector3(-770.402f, 5536.521f, 32.485f),
						Heading = 228.8f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 10,
				Location = 76,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[3]
				{
					new Vector3(534.436f, -1806.247f, 27.516f),
					new Vector3(-1081.7937f, 675.675f, 141.5189f),
					new Vector3(187.478f, 2708.928f, 41.399f)
				},
				Peds = new Ped[17]
				{
					new Ped
					{
						Model = "A_F_Y_FemaleAgent",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(179.9991f, 2711.1865f, 41.3048f),
						Heading = 268.7995f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_M_HighSec_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(178.8075f, 2710.1357f, 41.242f),
						Heading = 274.1995f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_M_HighSec_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(179.635f, 2715.7349f, 41.1498f),
						Heading = 239.9994f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_BlackOps_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(187.444f, 2699.3f, 41.799f),
						Heading = 38.6f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[8]
				{
					new Veh
					{
						Model = "nightshark",
						Pos = new Vector3(177.046f, 2714.577f, 41.212f),
						Heading = 61.2f
					},
					new Veh
					{
						Model = "mesa3",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					},
					new Veh
					{
						Model = "mesa3",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					},
					new Veh
					{
						Model = "mesa3",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					},
					new Veh
					{
						Model = "mesa3",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					},
					new Veh
					{
						Model = "mesa3",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					},
					new Veh
					{
						Model = "mesa3",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					},
					new Veh
					{
						Model = "mesa3",
						Pos = new Vector3(191.675f, 2701.026f, 41.588f),
						Heading = 99f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 11,
				Location = 77,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[1]
				{
					new Vector3(-64.442f, -2448.48f, 5.004f)
				},
				Peds = new Ped[2]
				{
					new Ped
					{
						Model = "S_M_M_CIASec_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-742.4603f, -1311.6948f, 5.372f),
						Heading = 123.96f,
						InVehicle = true
					},
					new Ped
					{
						Model = "S_M_M_CIASec_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-778.9803f, -1326.4216f, 5.0472f),
						Heading = 350f,
						InVehicle = true
					}
				},
				Vehicles = new Veh[2]
				{
					new Veh
					{
						Model = "police4",
						Pos = new Vector3(-743.6788f, -1311.017f, 4.0004f),
						Heading = 49.5993f
					},
					new Veh
					{
						Model = "police4",
						Pos = new Vector3(-777.8008f, -1326.3387f, 4.0004f),
						Heading = 49f
					}
				},
				Props = new Prop[2]
				{
					new Prop
					{
						Model = "prop_air_cargo_04c",
						Pos = new Vector3(-773.0311f, -1460.0161f, 3.9802f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_air_cargo_04c",
						Pos = new Vector3(-775.4875f, -1456.9723f, 3.9802f),
						Heading = 0f
					}
				}
			},
			new Entry
			{
				Variant = 11,
				Location = 78,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[1]
				{
					new Vector3(758.862f, 1285.216f, 359.297f)
				},
				Peds = new Ped[2]
				{
					new Ped
					{
						Model = "S_M_M_CIASec_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(1020.779f, 2653.809f, 40.018f),
						Heading = 0f,
						InVehicle = true
					},
					new Ped
					{
						Model = "S_M_M_CIASec_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(1055.407f, 2658.265f, 39.901f),
						Heading = 0f,
						InVehicle = true
					}
				},
				Vehicles = new Veh[2]
				{
					new Veh
					{
						Model = "police4",
						Pos = new Vector3(1020.679f, 2653.537f, 38.557f),
						Heading = 331f
					},
					new Veh
					{
						Model = "police4",
						Pos = new Vector3(1055.388f, 2657.644f, 38.552f),
						Heading = 360.2f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 11,
				Location = 79,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[1]
				{
					new Vector3(-126.88f, 2799.864f, 52.108f)
				},
				Peds = new Ped[2]
				{
					new Ped
					{
						Model = "S_M_M_CIASec_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(2506.521f, 4077.922f, 39.057f),
						Heading = 63.6f,
						InVehicle = true
					},
					new Ped
					{
						Model = "S_M_M_CIASec_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(2517.8186f, 4114.758f, 38.8289f),
						Heading = 63.6f,
						InVehicle = true
					}
				},
				Vehicles = new Veh[2]
				{
					new Veh
					{
						Model = "police4",
						Pos = new Vector3(2506.923f, 4077.902f, 37.631f),
						Heading = 65.4f
					},
					new Veh
					{
						Model = "police4",
						Pos = new Vector3(2518.6182f, 4114.5156f, 37.6307f),
						Heading = 63.6f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 12,
				Location = 80,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[1]
				{
					new Vector3(3211.087f, 1452.783f, 0.4543f)
				},
				Peds = new Ped[3]
				{
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(3218.791f, 1459.082f, 0.4543f),
						Heading = 125.199f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(3218.636f, 1450.751f, 0.4543f),
						Heading = 91.199f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_M_ArmBoss_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(3246.8765f, 1457.9807f, 5.7267f),
						Heading = 207.7988f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[1]
				{
					new Veh
					{
						Model = "cargobob2",
						Pos = new Vector3(2755.482f, 1345.014f, 23.524f),
						Heading = 358.8f
					}
				},
				Props = new Prop[3]
				{
					new Prop
					{
						Model = "xm_prop_x17_barge_01",
						Pos = new Vector3(3227.174f, 1456.311f, -1.5f),
						Heading = -167.401f
					},
					new Prop
					{
						Model = "xm_prop_x17_barge_col_01",
						Pos = new Vector3(3227.174f, 1456.311f, -1.5f),
						Heading = -167.401f
					},
					new Prop
					{
						Model = "xm_prop_x17_barge_col_02",
						Pos = new Vector3(3227.174f, 1456.311f, -1.5f),
						Heading = -167.401f
					}
				}
			},
			new Entry
			{
				Variant = 12,
				Location = 81,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[1]
				{
					new Vector3(-160.079f, 7380.792f, 0.4543f)
				},
				Peds = new Ped[3]
				{
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-166.594f, 7389.195f, 0.4543f),
						Heading = 211.2f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-157.359f, 7387.641f, 0.4543f),
						Heading = 169.2f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_M_ArmBoss_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-170.211f, 7416.21f, 5.7267f),
						Heading = 82.999f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[1]
				{
					new Veh
					{
						Model = "cargobob2",
						Pos = new Vector3(63.899f, 6542.757f, 30.4528f),
						Heading = 134.5987f
					}
				},
				Props = new Prop[3]
				{
					new Prop
					{
						Model = "xm_prop_x17_barge_01",
						Pos = new Vector3(-163.528f, 7397.362f, -1.5f),
						Heading = 281.8f
					},
					new Prop
					{
						Model = "xm_prop_x17_barge_col_01",
						Pos = new Vector3(-163.528f, 7397.362f, -1.5f),
						Heading = 281.8f
					},
					new Prop
					{
						Model = "xm_prop_x17_barge_col_02",
						Pos = new Vector3(-163.528f, 7397.362f, -1.5f),
						Heading = 281.8f
					}
				}
			},
			new Entry
			{
				Variant = 12,
				Location = 82,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[1]
				{
					new Vector3(-2496.882f, 5048.478f, 0.4543f)
				},
				Peds = new Ped[3]
				{
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-2496.779f, 5058.658f, 0.4543f),
						Heading = 175.2f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-2490.782f, 5050.8f, 0.4543f),
						Heading = 137.799f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_M_ArmBoss_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-2481.807f, 5079.953f, 5.7267f),
						Heading = 42.199f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[1]
				{
					new Veh
					{
						Model = "cargobob2",
						Pos = new Vector3(-2367.5f, 4341.537f, 3.499f),
						Heading = 43.2f
					}
				},
				Props = new Prop[3]
				{
					new Prop
					{
						Model = "xm_prop_x17_barge_01",
						Pos = new Vector3(-2489.402f, 5061.458f, -1.5f),
						Heading = 240f
					},
					new Prop
					{
						Model = "xm_prop_x17_barge_col_01",
						Pos = new Vector3(-2489.402f, 5061.458f, -1.5f),
						Heading = 240f
					},
					new Prop
					{
						Model = "xm_prop_x17_barge_col_02",
						Pos = new Vector3(-2489.402f, 5061.458f, -1.5f),
						Heading = 240f
					}
				}
			},
			new Entry
			{
				Variant = 13,
				Location = 83,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[3]
				{
					new Vector3(448.298f, -12.479f, 80.792f),
					new Vector3(556.022f, 2596.706f, 41.814f),
					new Vector3(2438.746f, 5015.363f, 45.934f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 13,
				Location = 84,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[3]
				{
					new Vector3(-1859.134f, 331.162f, 87.613f),
					new Vector3(25.721f, -2640.864f, 5.025f),
					new Vector3(700.679f, -1107.398f, 21.466f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 13,
				Location = 85,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[3]
				{
					new Vector3(-762.589f, 43.831f, 47.768f),
					new Vector3(-252.119f, 2187.533f, 129.175f),
					new Vector3(2577.453f, 4279.99f, 40.878f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 14,
				Location = 86,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[1]
				{
					new Vector3(660.075f, 3503.608f, 33.024f)
				},
				Peds = new Ped[1]
				{
					new Ped
					{
						Model = "S_M_M_HighSec_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					}
				},
				Vehicles = new Veh[1]
				{
					new Veh
					{
						Model = "frogger",
						Pos = new Vector3(-1682.0421f, 63.9532f, 117.0128f),
						Heading = 50.3999f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 14,
				Location = 87,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[1]
				{
					new Vector3(2291.828f, 4964.578f, 40.476f)
				},
				Peds = new Ped[1]
				{
					new Ped
					{
						Model = "S_M_M_HighSec_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					}
				},
				Vehicles = new Veh[1]
				{
					new Veh
					{
						Model = "frogger",
						Pos = new Vector3(1813.9673f, -1281.6213f, 147.0125f),
						Heading = 339f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 14,
				Location = 88,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[1]
				{
					new Vector3(-21.823f, -2688.116f, 5.004f)
				},
				Peds = new Ped[1]
				{
					new Ped
					{
						Model = "S_M_M_HighSec_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					}
				},
				Vehicles = new Veh[1]
				{
					new Veh
					{
						Model = "frogger",
						Pos = new Vector3(904.7272f, -49.9625f, 132.5364f),
						Heading = 147.7997f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 15,
				Location = 89,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[1]
				{
					new Vector3(1264.922f, -376.628f, 68.016f)
				},
				Peds = new Ped[1]
				{
					new Ped
					{
						Model = "G_M_Y_PoloGoon_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(1270.766f, -372.455f, 68.026f),
						Heading = 123.398f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[1]
				{
					new Veh
					{
						Model = "kamacho",
						Pos = new Vector3(1271.448f, -370.513f, 68.036f),
						Heading = 53.598f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 15,
				Location = 90,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[1]
				{
					new Vector3(1843.826f, 3892.731f, 32f)
				},
				Peds = new Ped[1]
				{
					new Ped
					{
						Model = "G_M_Y_PoloGoon_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(1840.813f, 3902.574f, 32.261f),
						Heading = 199.649f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[1]
				{
					new Veh
					{
						Model = "kamacho",
						Pos = new Vector3(1837.211f, 3903.757f, 32.186f),
						Heading = 15f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 15,
				Location = 91,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[1]
				{
					new Vector3(-363.685f, 6163.248f, 30f)
				},
				Peds = new Ped[1]
				{
					new Ped
					{
						Model = "G_M_Y_PoloGoon_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-358.474f, 6154.974f, 30.469f),
						Heading = 49.6f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[1]
				{
					new Veh
					{
						Model = "kamacho",
						Pos = new Vector3(-354.975f, 6153.438f, 30.481f),
						Heading = 29.6f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 16,
				Location = 92,
				PlayerVehicle = "mule",
				Drops = new Vector3[1]
				{
					new Vector3(729.8204f, -1291.1603f, 25.2842f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 16,
				Location = 93,
				PlayerVehicle = "mule",
				Drops = new Vector3[1]
				{
					new Vector3(729.8204f, -1291.1603f, 25.2842f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 16,
				Location = 94,
				PlayerVehicle = "mule",
				Drops = new Vector3[1]
				{
					new Vector3(729.8204f, -1291.1603f, 25.2842f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 16,
				Location = 95,
				PlayerVehicle = "mule",
				Drops = new Vector3[1]
				{
					new Vector3(729.8204f, -1291.1603f, 25.2842f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 16,
				Location = 96,
				PlayerVehicle = "mule",
				Drops = new Vector3[1]
				{
					new Vector3(729.8204f, -1291.1603f, 25.2842f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 16,
				Location = 97,
				PlayerVehicle = "mule",
				Drops = new Vector3[1]
				{
					new Vector3(729.8204f, -1291.1603f, 25.2842f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 16,
				Location = 98,
				PlayerVehicle = "mule",
				Drops = new Vector3[1]
				{
					new Vector3(729.8204f, -1291.1603f, 25.2842f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 16,
				Location = 99,
				PlayerVehicle = "mule",
				Drops = new Vector3[1]
				{
					new Vector3(729.8204f, -1291.1603f, 25.2842f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 16,
				Location = 100,
				PlayerVehicle = "mule",
				Drops = new Vector3[1]
				{
					new Vector3(729.8204f, -1291.1603f, 25.2842f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 16,
				Location = 101,
				PlayerVehicle = "mule",
				Drops = new Vector3[1]
				{
					new Vector3(729.8204f, -1291.1603f, 25.2842f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 17,
				Location = 102,
				PlayerVehicle = "mule",
				Drops = new Vector3[1]
				{
					new Vector3(729.8204f, -1291.1603f, 25.2842f)
				},
				Peds = new Ped[9]
				{
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_ASSAULTRIFLE",
						Pos = new Vector3(33.721f, 3661.942f, 38.742f),
						Heading = 273.8f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_PISTOL",
						Pos = new Vector3(35.989f, 3665.173f, 38.728f),
						Heading = 35.799f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_ASSAULTRIFLE",
						Pos = new Vector3(35.392f, 3666.227f, 38.723f),
						Heading = 213.999f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_PISTOL",
						Pos = new Vector3(40.277f, 3656.787f, 38.8f),
						Heading = 297.999f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_PISTOL",
						Pos = new Vector3(33.264f, 3652.785f, 38.755f),
						Heading = 344.198f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_PISTOL",
						Pos = new Vector3(48.033f, 3672.626f, 38.743f),
						Heading = 0.998f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_PISTOL",
						Pos = new Vector3(46.176f, 3680.676f, 38.792f),
						Heading = 131.398f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_ASSAULTRIFLE",
						Pos = new Vector3(44.939f, 3679.813f, 38.82f),
						Heading = 298.198f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_ASSAULTRIFLE",
						Pos = new Vector3(56.145f, 3671.855f, 38.726f),
						Heading = 178.998f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[1]
				{
					new Veh
					{
						Model = "gburrito",
						Pos = new Vector3(47.73f, 3676.175f, 38.81f),
						Heading = 5.199f
					}
				},
				Props = new Prop[4]
				{
					new Prop
					{
						Model = "v_ret_ml_beerpat1",
						Pos = new Vector3(37.73f, 3666.51f, 39.879f),
						Heading = 227.8f
					},
					new Prop
					{
						Model = "ba_prop_battle_crate_beer_04",
						Pos = new Vector3(31.2082f, 3664.8835f, 38.7497f),
						Heading = 243.3996f
					},
					new Prop
					{
						Model = "prop_crate_11e",
						Pos = new Vector3(41.2852f, 3657.861f, 39.777f),
						Heading = 140.5995f
					},
					new Prop
					{
						Model = "v_ret_ml_beerpat1",
						Pos = new Vector3(33.9509f, 3653.9194f, 40.0126f),
						Heading = 165.1993f
					}
				}
			},
			new Entry
			{
				Variant = 17,
				Location = 103,
				PlayerVehicle = "mule",
				Drops = new Vector3[1]
				{
					new Vector3(729.8204f, -1291.1603f, 25.2842f)
				},
				Peds = new Ped[9]
				{
					new Ped
					{
						Model = "G_M_Y_Korean_01",
						Weapon = "WEAPON_PISTOL",
						Pos = new Vector3(-604.777f, -1058.103f, 20.788f),
						Heading = 197.999f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Korean_01",
						Weapon = "WEAPON_SMG",
						Pos = new Vector3(-608.604f, -1059.475f, 20.788f),
						Heading = 64.799f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Korean_01",
						Weapon = "WEAPON_PISTOL",
						Pos = new Vector3(-613.675f, -1061.703f, 20.788f),
						Heading = 242.399f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Korean_01",
						Weapon = "WEAPON_PISTOL",
						Pos = new Vector3(-612.355f, -1062.175f, 20.788f),
						Heading = 57.199f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Korean_01",
						Weapon = "WEAPON_SMG",
						Pos = new Vector3(-614.521f, -1055.249f, 20.788f),
						Heading = 46.199f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Korean_01",
						Weapon = "WEAPON_SMG",
						Pos = new Vector3(-618.207f, -1056.835f, 20.788f),
						Heading = 154.199f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Korean_01",
						Weapon = "WEAPON_PISTOL",
						Pos = new Vector3(-618.59f, -1057.848f, 20.788f),
						Heading = 335.998f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Korean_01",
						Weapon = "WEAPON_SMG",
						Pos = new Vector3(-621.598f, -1059.304f, 20.788f),
						Heading = 220.397f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_Korean_01",
						Weapon = "WEAPON_PISTOL",
						Pos = new Vector3(-615.487f, -1052.418f, 20.788f),
						Heading = 202.197f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[1]
				{
					new Veh
					{
						Model = "kuruma",
						Pos = new Vector3(-619.838f, -1061.679f, 20.788f),
						Heading = 213.4f
					}
				},
				Props = new Prop[4]
				{
					new Prop
					{
						Model = "ba_prop_battle_crate_beer_02",
						Pos = new Vector3(-603.778f, -1059.6294f, 20.7833f),
						Heading = 0.3998f
					},
					new Prop
					{
						Model = "ba_prop_battle_crate_beer_03",
						Pos = new Vector3(-615.0275f, -1053.8634f, 20.79f),
						Heading = -0.4008f
					},
					new Prop
					{
						Model = "v_ret_ml_beerpis2",
						Pos = new Vector3(-612.9201f, -1063.3949f, 20.9506f),
						Heading = 26.7991f
					},
					new Prop
					{
						Model = "prop_crate_11e",
						Pos = new Vector3(-613.7741f, -1062.9604f, 20.7875f),
						Heading = 239.7989f
					}
				}
			},
			new Entry
			{
				Variant = 17,
				Location = 104,
				PlayerVehicle = "mule",
				Drops = new Vector3[1]
				{
					new Vector3(729.8204f, -1291.1603f, 25.2842f)
				},
				Peds = new Ped[9]
				{
					new Ped
					{
						Model = "G_M_Y_MexGoon_02",
						Weapon = "WEAPON_ASSAULTRIFLE",
						Pos = new Vector3(210.8655f, -2007.3256f, 17.8615f),
						Heading = 189.5998f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_MexGoon_02",
						Weapon = "WEAPON_PISTOL",
						Pos = new Vector3(208.455f, -2015.494f, 17.584f),
						Heading = 290.599f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_MexGoon_02",
						Weapon = "WEAPON_ASSAULTRIFLE",
						Pos = new Vector3(209.732f, -2015.179f, 17.601f),
						Heading = 110.799f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_MexGoon_02",
						Weapon = "WEAPON_PISTOL",
						Pos = new Vector3(206.7269f, -2006.411f, 17.8615f),
						Heading = 150.7988f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_MexGoon_02",
						Weapon = "WEAPON_PISTOL",
						Pos = new Vector3(215.7208f, -2013.7445f, 17.8587f),
						Heading = 222.8f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_MexGoon_02",
						Weapon = "WEAPON_ASSAULTRIFLE",
						Pos = new Vector3(203.39f, -2016.403f, 17.574f),
						Heading = 238.598f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_MexGoon_02",
						Weapon = "WEAPON_PISTOL",
						Pos = new Vector3(214.292f, -2017.779f, 17.655f),
						Heading = 196.598f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_MexGoon_02",
						Weapon = "WEAPON_PISTOL",
						Pos = new Vector3(214.496f, -2019.364f, 17.636f),
						Heading = 22.598f,
						InVehicle = false
					},
					new Ped
					{
						Model = "G_M_Y_MexGoon_02",
						Weapon = "WEAPON_ASSAULTRIFLE",
						Pos = new Vector3(219.028f, -2016.6f, 17.85f),
						Heading = 225.598f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[1]
				{
					new Veh
					{
						Model = "manana",
						Pos = new Vector3(207.5303f, -2019.788f, 17.524f),
						Heading = 65.797f
					}
				},
				Props = new Prop[4]
				{
					new Prop
					{
						Model = "ba_prop_battle_crate_beer_01",
						Pos = new Vector3(209.32f, -2016.888f, 17.54f),
						Heading = 278.999f
					},
					new Prop
					{
						Model = "ba_prop_battle_crate_beer_04",
						Pos = new Vector3(205.9739f, -2007.4692f, 17.867f),
						Heading = 322.199f
					},
					new Prop
					{
						Model = "prop_crate_11e",
						Pos = new Vector3(216.5003f, -2014.2993f, 17.852f),
						Heading = 322.199f
					},
					new Prop
					{
						Model = "v_ret_ml_beerpat1",
						Pos = new Vector3(215.8638f, -2014.7032f, 17.9796f),
						Heading = 4.199f
					}
				}
			},
			new Entry
			{
				Variant = 18,
				Location = 105,
				PlayerVehicle = "cognoscenti",
				Drops = new Vector3[0],
				Peds = new Ped[20]
				{
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_HAMMER",
						Pos = new Vector3(461.205f, -1678.6f, 28.291f),
						Heading = 350.596f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(469.685f, -1681.316f, 28.291f),
						Heading = 54.396f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(461.452f, -1677.536f, 28.291f),
						Heading = 155.596f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(460.792f, -1673.705f, 28.295f),
						Heading = 277.794f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(464.203f, -1679.442f, 29.338f),
						Heading = 250.794f,
						InVehicle = true
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(803.2545f, -758.0833f, 25.7871f),
						Heading = 16.5992f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(812.6336f, -750.6476f, 25.7278f),
						Heading = 67.1992f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(817.7614f, -754.9615f, 25.7277f),
						Heading = 122.399f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_HAMMER",
						Pos = new Vector3(816.8469f, -755.6562f, 25.728f),
						Heading = 310.1987f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(814.4457f, -760.9552f, 25.7278f),
						Heading = 310.1987f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(724.4889f, -2097.6055f, 28.274f),
						Heading = 109.3981f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(726.412f, -2094.0012f, 28.2898f),
						Heading = 203.3979f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(723.5543f, -2097.9622f, 28.2694f),
						Heading = 289.9974f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(720.5225f, -2103.4028f, 28.2449f),
						Heading = 64.3973f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(732.8106f, -2095.891f, 28.2916f),
						Heading = 260.3966f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(1161.4125f, -1324.0576f, 33.7427f),
						Heading = 33.2f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(1164.4922f, -1320.9836f, 33.7427f),
						Heading = 332.9998f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(1165.2279f, -1319.7627f, 33.7428f),
						Heading = 148.3992f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(1159.1001f, -1314.4896f, 33.7427f),
						Heading = 3.5988f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(1162.4241f, -1313.4474f, 33.7427f),
						Heading = 341.7989f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[4]
				{
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(469.745f, -1683.583f, 28.291f),
						Heading = 141.195f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(817.0272f, -758.7137f, 25.7274f),
						Heading = 310.3995f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(727.4249f, -2097.3281f, 28.2866f),
						Heading = 198.9984f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(1159.4985f, -1321.1633f, 33.7428f),
						Heading = 32.6f
					}
				},
				Props = new Prop[3]
				{
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(469.745f, -1683.583f, 28.291f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(817.0272f, -758.7137f, 25.7274f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(727.4249f, -2097.3281f, 28.2866f),
						Heading = 0f
					}
				}
			},
			new Entry
			{
				Variant = 18,
				Location = 106,
				PlayerVehicle = "cognoscenti",
				Drops = new Vector3[0],
				Peds = new Ped[20]
				{
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(466.796f, -577.996f, 27.5f),
						Heading = 339.2f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_HAMMER",
						Pos = new Vector3(455.185f, -575.576f, 27.5f),
						Heading = 13.399f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(465.792f, -578.183f, 27.5f),
						Heading = 334.198f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(460.097f, -575.555f, 27.5f),
						Heading = 293.599f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(461.111f, -575.208f, 27.5f),
						Heading = 111.399f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(432.3498f, -1506.4327f, 28.2916f),
						Heading = 53.3969f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(430.8685f, -1519.4246f, 28.2829f),
						Heading = 344.1969f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(431.2669f, -1518.4004f, 28.2838f),
						Heading = 159.7969f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_HAMMER",
						Pos = new Vector3(427.3735f, -1515.6904f, 28.2898f),
						Heading = 31.996f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(440.4802f, -1520.1023f, 28.2752f),
						Heading = 133.9959f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(714.487f, -904.373f, 22.894f),
						Heading = 272.395f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(717.651f, -908.199f, 23.008f),
						Heading = 211.595f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(718.315f, -909.201f, 23.035f),
						Heading = 36.594f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(717.701f, -919.21f, 22.941f),
						Heading = 249.794f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(713.884f, -913.051f, 22.806f),
						Heading = 214.594f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(32.1993f, -902.8693f, 28.9644f),
						Heading = 161.0001f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(39.3274f, -898.26f, 28.9778f),
						Heading = 229.4f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(38.8128f, -907.3989f, 29.7014f),
						Heading = 182.5996f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(31.9348f, -898.082f, 29.0039f),
						Heading = 297.5995f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(33.1034f, -897.5202f, 28.9979f),
						Heading = 114.999f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[4]
				{
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(454.321f, -572.23f, 27.5f),
						Heading = 13.2f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(440.1198f, -1517.9878f, 28.278f),
						Heading = 45.5979f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(717.74f, -904.42f, 23.052f),
						Heading = 268.796f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(42.1645f, -900.7593f, 28.9807f),
						Heading = 228.8003f
					}
				},
				Props = new Prop[3]
				{
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(454.321f, -572.23f, 27.5f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(334.758f, -1281.323f, 30.881f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(717.74f, -904.42f, 23.052f),
						Heading = 0f
					}
				}
			},
			new Entry
			{
				Variant = 18,
				Location = 107,
				PlayerVehicle = "cognoscenti",
				Drops = new Vector3[0],
				Peds = new Ped[20]
				{
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_HAMMER",
						Pos = new Vector3(-321.973f, -1546.307f, 30.025f),
						Heading = 88.599f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-320.7279f, -1529.1217f, 26.5495f),
						Heading = 296.3979f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-318.274f, -1535.916f, 26.612f),
						Heading = 24.798f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-318.929f, -1535.038f, 26.595f),
						Heading = 212.598f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-333.0749f, -1529.3372f, 26.5389f),
						Heading = 121.3979f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(154.0475f, -1648.2014f, 28.2917f),
						Heading = 362.9968f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(153.8193f, -1646.763f, 28.2917f),
						Heading = 182.9959f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(152.5139f, -1640.63f, 28.2917f),
						Heading = 226.796f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(166.4466f, -1649.5715f, 28.2917f),
						Heading = 328.7954f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(159.5389f, -1645.0374f, 28.2917f),
						Heading = 314.3957f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-585.867f, -869.005f, 24.693f),
						Heading = 183.995f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-593.419f, -881.371f, 24.91f),
						Heading = 156.795f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-598.049f, -876.126f, 25.254f),
						Heading = 156.795f,
						InVehicle = true
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_HAMMER",
						Pos = new Vector3(-594.023f, -882.414f, 24.898f),
						Heading = 327.995f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-586.598f, -868.194f, 24.713f),
						Heading = 200.794f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(393.4899f, -902.3287f, 28.4185f),
						Heading = 120.5998f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(384.4513f, -906.701f, 28.4424f),
						Heading = 78.9996f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(383.0696f, -906.5172f, 28.437f),
						Heading = 259.1993f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(387.6588f, -900.842f, 28.4556f),
						Heading = 22.3989f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(391.4316f, -908.0316f, 28.4187f),
						Heading = 134.5988f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[4]
				{
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(-323.6898f, -1530.5094f, 26.5426f),
						Heading = 115.1989f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(155.2826f, -1642.9125f, 28.2917f),
						Heading = 230.7972f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(-597.05f, -885.92f, 24.513f),
						Heading = 90.195f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(390.3208f, -904.3383f, 28.4187f),
						Heading = 120.5998f
					}
				},
				Props = new Prop[3]
				{
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(-322.545f, -1531.352f, 26.553f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(129.275f, -1486.794f, 28.139f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(-597.05f, -885.92f, 24.513f),
						Heading = 0f
					}
				}
			},
			new Entry
			{
				Variant = 18,
				Location = 108,
				PlayerVehicle = "cognoscenti",
				Drops = new Vector3[0],
				Peds = new Ped[20]
				{
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-44.492f, -220.774f, 44.445f),
						Heading = 116.199f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-43.032f, -228.334f, 44.8f),
						Heading = 268.599f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-39.331f, -218.82f, 44.799f),
						Heading = 234.399f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_HAMMER",
						Pos = new Vector3(-45.522f, -221.31f, 44.445f),
						Heading = 297.999f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-47.866f, -217.383f, 44.445f),
						Heading = 159.598f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_HAMMER",
						Pos = new Vector3(-483.586f, 270.471f, 82.193f),
						Heading = 350.997f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-487.827f, 273.47f, 82.236f),
						Heading = 124.396f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-488.572f, 272.863f, 82.224f),
						Heading = 301.996f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-495.288f, 276.509f, 82.292f),
						Heading = 337.196f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-492.758f, 272.616f, 83.136f),
						Heading = 337.196f,
						InVehicle = true
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(285.844f, 313.234f, 104.545f),
						Heading = 228.795f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(274.546f, 310.145f, 104.543f),
						Heading = 179.595f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(277.91f, 312.424f, 104.468f),
						Heading = 26.794f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(277.074f, 313.588f, 104.53f),
						Heading = 211.594f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(274.47f, 317.501f, 104.486f),
						Heading = 136.394f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(906.7725f, -177.7884f, 73.135f),
						Heading = 167.3996f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(902.279f, -183.5272f, 72.9013f),
						Heading = 136.5994f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(901.2993f, -184.6903f, 72.853f),
						Heading = 316.7989f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(895.9459f, -178.8585f, 73.7053f),
						Heading = 78.5986f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(889.4717f, -183.7448f, 72.5973f),
						Heading = -2.6014f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[4]
				{
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(-48.996f, -220.575f, 44.445f),
						Heading = 159.4f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(-484.358f, 269.188f, 82.17f),
						Heading = 263.398f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(272.331f, 315.102f, 104.529f),
						Heading = 137.595f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(906.052f, -181.3754f, 73.1346f),
						Heading = 167.3996f
					}
				},
				Props = new Prop[3]
				{
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(-48.996f, -220.575f, 44.445f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(-484.358f, 269.188f, 82.17f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(272.331f, 315.102f, 104.529f),
						Heading = 0f
					}
				}
			},
			new Entry
			{
				Variant = 18,
				Location = 109,
				PlayerVehicle = "cognoscenti",
				Drops = new Vector3[0],
				Peds = new Ped[20]
				{
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_HAMMER",
						Pos = new Vector3(1089.647f, -2392.977f, 29.516f),
						Heading = 175.799f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(1092.776f, -2399.578f, 29.649f),
						Heading = 131.799f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(1091.756f, -2400.594f, 29.623f),
						Heading = 309.398f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(1087.923f, -2405.254f, 29.497f),
						Heading = 49.398f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(1082.311f, -2386.719f, 29.38f),
						Heading = 132.198f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(183.849f, -2029.537f, 17.251f),
						Heading = 5.597f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(192.472f, -2031.042f, 17.261f),
						Heading = 231.996f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(196.945f, -2028.746f, 18.562f),
						Heading = 231.996f,
						InVehicle = true
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_HAMMER",
						Pos = new Vector3(193.545f, -2031.919f, 17.253f),
						Heading = 46.196f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(201.367f, -2030.124f, 17.295f),
						Heading = 67.196f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(1144.773f, -1402.581f, 33.799f),
						Heading = 2.396f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(1146.782f, -1408.547f, 33.607f),
						Heading = 263.595f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(1147.738f, -1408.656f, 33.636f),
						Heading = 81.795f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(1148.968f, -1404.703f, 33.822f),
						Heading = 344.595f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(1148.739f, -1412.352f, 35.043f),
						Heading = 344.595f,
						InVehicle = true
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(332.8968f, -1283.8556f, 30.8638f),
						Heading = 327.5995f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(321.7992f, -1284.7815f, 29.5671f),
						Heading = 52.3993f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(325.9501f, -1287.2992f, 30.7033f),
						Heading = 191.599f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(326.0643f, -1288.5577f, 30.7224f),
						Heading = -0.0012f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(316.6205f, -1291.8586f, 30.1717f),
						Heading = 14.3985f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[4]
				{
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(1089.371f, -2396.45f, 29.637f),
						Heading = 175.799f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(202.911f, -2029.617f, 17.295f),
						Heading = 340.197f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(1143.725f, -1405.727f, 33.58f),
						Heading = 45.396f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(335.3341f, -1280.8303f, 30.8931f),
						Heading = 320.2f
					}
				},
				Props = new Prop[3]
				{
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(1089.371f, -2396.45f, 29.637f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(202.911f, -2029.617f, 17.295f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(1143.725f, -1405.727f, 33.58f),
						Heading = 0f
					}
				}
			},
			new Entry
			{
				Variant = 18,
				Location = 110,
				PlayerVehicle = "cognoscenti",
				Drops = new Vector3[0],
				Peds = new Ped[20]
				{
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_HAMMER",
						Pos = new Vector3(-1652.325f, -974.582f, 6.557f),
						Heading = 216.597f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-1657.757f, -977.206f, 6.368f),
						Heading = 122.596f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-1658.636f, -977.921f, 6.363f),
						Heading = 309.996f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-1668.026f, -976.1f, 6.443f),
						Heading = 199.595f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-1669.105f, -976.28f, 6.424f),
						Heading = 230.195f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-698.791f, -874.56f, 22.743f),
						Heading = 238.195f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-704.598f, -873.911f, 24.03f),
						Heading = 238.195f,
						InVehicle = true
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-703.548f, -880.608f, 22.612f),
						Heading = 60.995f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_HAMMER",
						Pos = new Vector3(-704.6f, -880.023f, 22.604f),
						Heading = 235.395f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-707.3458f, -877.1424f, 22.5544f),
						Heading = 10.9939f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-501.4088f, -54.6948f, 39.0549f),
						Heading = 242.7989f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-512.5459f, -48.8825f, 39.9111f),
						Heading = 122.5989f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-500.379f, -55.1191f, 39.0385f),
						Heading = 68.798f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-496.5539f, -54.9949f, 38.9849f),
						Heading = 22.7978f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-510.1058f, -53.0148f, 41.1174f),
						Heading = 156.1977f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-2971.662f, 69.1195f, 10.6085f),
						Heading = 230.9997f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-2968.4077f, 70.614f, 10.557f),
						Heading = 268.9996f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-2967.1948f, 70.6424f, 10.5326f),
						Heading = 87.799f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-2964.67f, 64.8283f, 10.6085f),
						Heading = 303.9986f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-2957.5696f, 61.7802f, 10.6085f),
						Heading = 275.3983f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[4]
				{
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(-1650.253f, -977.342f, 6.483f),
						Heading = 216.597f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(-706.6551f, -880.2819f, 22.6065f),
						Heading = 192.195f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(-497.6812f, -51.7973f, 38.9601f),
						Heading = 18.9996f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(-2968.967f, 66.9994f, 10.6085f),
						Heading = 230.9997f
					}
				},
				Props = new Prop[3]
				{
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(-1650.253f, -977.342f, 6.483f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(-708.696f, -879.856f, 22.593f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(-1326.7898f, -228.6329f, 41.8643f),
						Heading = 0f
					}
				}
			},
			new Entry
			{
				Variant = 18,
				Location = 111,
				PlayerVehicle = "cognoscenti",
				Drops = new Vector3[0],
				Peds = new Ped[20]
				{
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-914.806f, -2041.563f, 8.405f),
						Heading = 21.8f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-913.648f, -2041.805f, 8.405f),
						Heading = 27.8f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-908.415f, -2043.687f, 8.299f),
						Heading = 276.799f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_HAMMER",
						Pos = new Vector3(-907.292f, -2043.486f, 8.299f),
						Heading = 92.399f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-903.162f, -2046.016f, 8.299f),
						Heading = 23.398f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_HAMMER",
						Pos = new Vector3(226.9219f, -1994.1321f, 18.5411f),
						Heading = 200.1971f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(209.6287f, -1989.6005f, 18.7165f),
						Heading = 329.7963f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(221.202f, -1996.7643f, 18.5865f),
						Heading = 315.5965f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(221.9354f, -1995.7008f, 18.59f),
						Heading = 147.1963f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(223.7177f, -1986.5846f, 18.7077f),
						Heading = 12.5969f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-1775.189f, -2792.181f, 12.945f),
						Heading = 68.396f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-1779.876f, -2776.923f, 12.945f),
						Heading = 158.996f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-1771.292f, -2774.826f, 12.945f),
						Heading = 71.596f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-1772.365f, -2774.594f, 12.945f),
						Heading = 262.595f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-1775.226f, -2769.304f, 12.945f),
						Heading = 311.395f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-245.4949f, -2568.1023f, 5.0014f),
						Heading = 200.7998f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-239.407f, -2564.7039f, 5.0014f),
						Heading = 240.3995f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-238.3637f, -2565.5554f, 5.0014f),
						Heading = 43.5994f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-234.7951f, -2573.4348f, 4.2618f),
						Heading = 166.7991f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-240.4159f, -2571.2964f, 5.0014f),
						Heading = 171.599f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[4]
				{
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(-904.673f, -2043.066f, 8.299f),
						Heading = 27.2f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(219.6904f, -1993.9274f, 18.6654f),
						Heading = 350.3979f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(-1775.76f, -2770.805f, 12.945f),
						Heading = 48.396f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(-244.2923f, -2571.5f, 5.0014f),
						Heading = 198.4002f
					}
				},
				Props = new Prop[3]
				{
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(-904.673f, -2043.066f, 8.299f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(219.6904f, -1993.9274f, 18.6654f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(-1775.76f, -2770.805f, 12.945f),
						Heading = 0f
					}
				}
			},
			new Entry
			{
				Variant = 18,
				Location = 112,
				PlayerVehicle = "cognoscenti",
				Drops = new Vector3[0],
				Peds = new Ped[20]
				{
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(1104.8069f, -327.5913f, 66.1531f),
						Heading = 347.1987f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(1105.008f, -326.5695f, 66.1437f),
						Heading = 154.5977f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(1115.8748f, -321.0512f, 66.1471f),
						Heading = 262.1974f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_HAMMER",
						Pos = new Vector3(1112.8717f, -325.6644f, 66.0854f),
						Heading = 186.3977f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(1111.7f, -335.1138f, 66.1006f),
						Heading = 58.7969f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-242.806f, 277.761f, 91.034f),
						Heading = 339.997f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-251.095f, 283.568f, 92.317f),
						Heading = 339.997f,
						InVehicle = true
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-253.944f, 285.706f, 90.649f),
						Heading = 349.596f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_HAMMER",
						Pos = new Vector3(-253.839f, 286.862f, 90.68f),
						Heading = 172.596f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-248.475f, 291.145f, 90.942f),
						Heading = 143.795f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(107.628f, -153.81f, 53.781f),
						Heading = 289.194f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(105.248f, -148.075f, 53.749f),
						Heading = 137.194f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(104.52f, -148.864f, 53.749f),
						Heading = 311.994f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(106.88f, -154.904f, 53.825f),
						Heading = 300.194f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(100.443f, -150.408f, 53.801f),
						Heading = 0.994f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(454.151f, -947.8701f, 27.3998f),
						Heading = 322.5999f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(452.7656f, -940.3359f, 27.4364f),
						Heading = 318.7993f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(453.7471f, -939.1234f, 27.4608f),
						Heading = 131.9991f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(449.0954f, -934.515f, 27.5981f),
						Heading = 45.1989f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(445.7341f, -944.0082f, 27.7135f),
						Heading = 17.9988f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[4]
				{
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(1108.9271f, -332.8348f, 66.1295f),
						Heading = 49.7986f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(-250.452f, 292.773f, 90.78f),
						Heading = 88.396f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(100.196f, -146.932f, 53.782f),
						Heading = 4.195f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(456.7384f, -945.0308f, 27.281f),
						Heading = 319.4f
					}
				},
				Props = new Prop[3]
				{
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(-37.584f, -2517.533f, 5.01f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(424.202f, -2032.085f, 22.147f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(817.7145f, -2404.01f, 22.6573f),
						Heading = 0f
					}
				}
			},
			new Entry
			{
				Variant = 18,
				Location = 113,
				PlayerVehicle = "cognoscenti",
				Drops = new Vector3[0],
				Peds = new Ped[20]
				{
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-40.953f, -2521.888f, 5.01f),
						Heading = 301.399f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-49.928f, -2530.565f, 5.161f),
						Heading = 34.399f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-40.921f, -2511.923f, 5.161f),
						Heading = 85.598f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_HAMMER",
						Pos = new Vector3(-39.869f, -2521.222f, 5.01f),
						Heading = 117.398f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-43.555f, -2519.467f, 6.399f),
						Heading = 55.798f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_HAMMER",
						Pos = new Vector3(737.1168f, -1917.2592f, 28.292f),
						Heading = 19.7967f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(736.2333f, -1908.9756f, 28.292f),
						Heading = 327.5966f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(736.8429f, -1908.0886f, 28.292f),
						Heading = 143.9968f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(742.0927f, -1899.8699f, 28.2119f),
						Heading = 251.7952f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(742.0724f, -1910.9559f, 28.292f),
						Heading = 285.5959f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(820.57f, -2401.148f, 22.658f),
						Heading = 4.599f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(811.736f, -2405.353f, 22.657f),
						Heading = 245.599f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(812.869f, -2405.856f, 22.657f),
						Heading = 60.599f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(818.081f, -2407.192f, 22.657f),
						Heading = 9.999f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(812.698f, -2398.999f, 22.658f),
						Heading = 353.799f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(1203.354f, -3197.428f, 5.028f),
						Heading = 311f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(1200.568f, -3193.279f, 5.028f),
						Heading = 17.199f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(1200.236f, -3192.125f, 5.028f),
						Heading = 195.199f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(1200.869f, -3179.85f, 4.627f),
						Heading = 342.199f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(1213.381f, -3203.336f, 5.028f),
						Heading = 305.599f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[4]
				{
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(-37.584f, -2517.533f, 5.01f),
						Heading = 325.399f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(735.886f, -1913.9359f, 28.292f),
						Heading = 20.1967f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(817.715f, -2404.01f, 22.657f),
						Heading = 5.2f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(1206.183f, -3194.917f, 5.028f),
						Heading = 311f
					}
				},
				Props = new Prop[3]
				{
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(767.702f, -3176.99f, 4.901f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(677.091f, -2731.019f, 5.01f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(973.828f, -2208.485f, 29.552f),
						Heading = 0f
					}
				}
			},
			new Entry
			{
				Variant = 18,
				Location = 114,
				PlayerVehicle = "cognoscenti",
				Drops = new Vector3[0],
				Peds = new Ped[20]
				{
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-1452.257f, -690.597f, 25.313f),
						Heading = 158.399f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-1457.718f, -682.082f, 25.467f),
						Heading = 71.599f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-1452.297f, -689.62f, 25.313f),
						Heading = 129.399f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_HAMMER",
						Pos = new Vector3(-1458.868f, -681.661f, 25.467f),
						Heading = 245.799f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-1466.774f, -680.53f, 25.516f),
						Heading = 285.398f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_HAMMER",
						Pos = new Vector3(-335.4424f, -1298.5128f, 30.3979f),
						Heading = 233.3976f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-328.0673f, -1296.7026f, 30.3879f),
						Heading = 287.9968f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-334.2825f, -1299.2632f, 30.3736f),
						Heading = 54.9965f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-327.4905f, -1295.8391f, 30.3817f),
						Heading = 269.9958f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-332.425f, -1296.256f, 31.8307f),
						Heading = 329.798f,
						InVehicle = true
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-1015.8249f, -1514.7062f, 5.5174f),
						Heading = 287.1987f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-1020.2206f, -1519.4963f, 4.5923f),
						Heading = 91.1985f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-1020.9905f, -1522.8564f, 5.9137f),
						Heading = 91.1985f,
						InVehicle = true
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-1021.4694f, -1519.465f, 4.5923f),
						Heading = 261.9982f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-1026.7477f, -1521.2545f, 4.5966f),
						Heading = 321.9979f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-436.7471f, -454.3198f, 31.5494f),
						Heading = 192.9997f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Construct_01",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-432.6787f, -461.4581f, 31.3464f),
						Heading = 246.9995f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-431.625f, -461.843f, 31.2991f),
						Heading = 71.5993f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-428.5065f, -455.5374f, 31.5264f),
						Heading = 337.399f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-425.0201f, -460.8574f, 31.0079f),
						Heading = 266.7986f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[4]
				{
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(-1463.272f, -679.914f, 25.467f),
						Heading = 277.4f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(-337.2616f, -1295.658f, 30.3991f),
						Heading = 341.598f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(-1024.7257f, -1518.727f, 4.5942f),
						Heading = 320.799f
					},
					new Veh
					{
						Model = "burrito",
						Pos = new Vector3(-435.8633f, -457.8559f, 31.4974f),
						Heading = 192.9997f
					}
				},
				Props = new Prop[3]
				{
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(-1463.272f, -679.914f, 25.467f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(-672.66f, -1200.929f, 9.613f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_tool_box_01",
						Pos = new Vector3(-1024.7257f, -1518.727f, 4.5942f),
						Heading = 0f
					}
				}
			},
			new Entry
			{
				Variant = 19,
				Location = 115,
				PlayerVehicle = "patriot2",
				Drops = new Vector3[4]
				{
					new Vector3(-1599.534f, -1041.347f, 12.018f),
					new Vector3(-1599.534f, -1041.347f, 12.018f),
					new Vector3(-1599.534f, -1041.347f, 12.018f),
					new Vector3(771.9007f, -1336.0919f, 25.2463f)
				},
				Peds = new Ped[1]
				{
					new Ped
					{
						Model = "IG_KerryMcIntosh_02",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-1601.8597f, -1050.1019f, 12.0174f),
						Heading = 319.599f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[1]
				{
					new Veh
					{
						Model = "huntley",
						Pos = new Vector3(-1597.3221f, -1049.9279f, 12.0176f),
						Heading = 139.9997f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 19,
				Location = 116,
				PlayerVehicle = "patriot2",
				Drops = new Vector3[4]
				{
					new Vector3(-1331.154f, -1094.87f, 5.848f),
					new Vector3(-1331.154f, -1094.87f, 5.848f),
					new Vector3(-1331.154f, -1094.87f, 5.848f),
					new Vector3(771.9007f, -1336.0919f, 25.2463f)
				},
				Peds = new Ped[1]
				{
					new Ped
					{
						Model = "U_F_Y_PoppyMich_02",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-1334.909f, -1086.681f, 5.931f),
						Heading = 231f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[1]
				{
					new Veh
					{
						Model = "cogcabrio",
						Pos = new Vector3(-1336.5739f, -1095.2684f, 5.95f),
						Heading = 172.9998f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 19,
				Location = 117,
				PlayerVehicle = "patriot2",
				Drops = new Vector3[4]
				{
					new Vector3(-879.0549f, -835.2903f, 18.0411f),
					new Vector3(-879.0549f, -835.2903f, 18.0411f),
					new Vector3(-879.0549f, -835.2903f, 18.0411f),
					new Vector3(771.9007f, -1336.0919f, 25.2463f)
				},
				Peds = new Ped[1]
				{
					new Ped
					{
						Model = "IG_KerryMcIntosh_02",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-877.0343f, -843.8042f, 18.23f),
						Heading = 328.5976f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[1]
				{
					new Veh
					{
						Model = "huntley",
						Pos = new Vector3(-880.1486f, -837.3857f, 18.0595f),
						Heading = 270.9995f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 19,
				Location = 118,
				PlayerVehicle = "patriot2",
				Drops = new Vector3[4]
				{
					new Vector3(-237.189f, -1860.206f, 27.902f),
					new Vector3(-237.189f, -1860.206f, 27.902f),
					new Vector3(-237.189f, -1860.206f, 27.902f),
					new Vector3(771.9007f, -1336.0919f, 25.2463f)
				},
				Peds = new Ped[1]
				{
					new Ped
					{
						Model = "U_F_Y_PoppyMich_02",
						Weapon = "WEAPON_UNARMED",
						Pos = new Vector3(-243.804f, -1867.788f, 27.694f),
						Heading = 319f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[1]
				{
					new Veh
					{
						Model = "cogcabrio",
						Pos = new Vector3(-234.312f, -1867.0841f, 27.8307f),
						Heading = 233.5997f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 20,
				Location = 119,
				PlayerVehicle = "schafter3",
				Drops = new Vector3[1]
				{
					new Vector3(771.9007f, -1336.0919f, 25.2463f)
				},
				Peds = new Ped[2]
				{
					new Ped
					{
						Model = "A_F_Y_SouCent_03",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-377.8543f, 220.3137f, 82.988f),
						Heading = 33.3988f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_ClubCust_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(128.39f, -1303.754f, 28.233f),
						Heading = 211.399f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 20,
				Location = 120,
				PlayerVehicle = "schafter3",
				Drops = new Vector3[1]
				{
					new Vector3(771.9007f, -1336.0919f, 25.2463f)
				},
				Peds = new Ped[2]
				{
					new Ped
					{
						Model = "A_M_Y_ClubCust_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-428.555f, -26.291f, 45.228f),
						Heading = 267.599f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_F_Y_SouCent_03",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(230.68f, -1096.561f, 28.294f),
						Heading = 67.8f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 20,
				Location = 121,
				PlayerVehicle = "patriot2",
				Drops = new Vector3[1]
				{
					new Vector3(771.9007f, -1336.0919f, 25.2463f)
				},
				Peds = new Ped[2]
				{
					new Ped
					{
						Model = "A_M_Y_SouCent_04",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-2977.638f, 600.7917f, 19.0554f),
						Heading = 74.1997f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_F_M_BevHills_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-1063.8602f, -501.4426f, 35.0386f),
						Heading = 24.1987f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 20,
				Location = 122,
				PlayerVehicle = "patriot2",
				Drops = new Vector3[1]
				{
					new Vector3(771.9007f, -1336.0919f, 25.2463f)
				},
				Peds = new Ped[2]
				{
					new Ped
					{
						Model = "A_M_Y_Vinewood_04",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-1366.5199f, 58.5907f, 53.1035f),
						Heading = 88.5979f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_F_Y_Vinewood_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-883.3578f, -2180.8435f, 7.9374f),
						Heading = 148.9987f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 20,
				Location = 123,
				PlayerVehicle = "patriot2",
				Drops = new Vector3[1]
				{
					new Vector3(771.9007f, -1336.0919f, 25.2463f)
				},
				Peds = new Ped[12]
				{
					new Ped
					{
						Model = "IG_TylerDix_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-1024.631f, 360.1824f, 70.3614f),
						Heading = 283.5984f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_ClubCust_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-604.405f, -947.359f, 21.118f),
						Heading = 58.999f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Paparazzi_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-1009.2708f, 348.2982f, 69.685f),
						Heading = 77.9977f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Paparazzi_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-1010.9621f, 372.8206f, 71.009f),
						Heading = 170.1972f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Paparazzi_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-1019.0314f, 345.5998f, 68.9121f),
						Heading = 309.1982f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Paparazzi_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-1011.0087f, 371.8035f, 71.0568f),
						Heading = 340.7977f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_M_HighSec_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-1020.1595f, 356.3672f, 69.6348f),
						Heading = 254.398f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_M_HighSec_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-1023.086f, 360.7421f, 70.3615f),
						Heading = 112.5968f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Paparazzi_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-605.25f, -946.869f, 21.107f),
						Heading = 237.598f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-611.681f, -945.547f, 20.947f),
						Heading = 179.997f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-601.969f, -939.091f, 22.862f),
						Heading = 285.597f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-600.827f, -938.549f, 22.863f),
						Heading = 103.397f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[4]
				{
					new Veh
					{
						Model = "pcj",
						Pos = new Vector3(-1020.6304f, 343.7216f, 68.5287f),
						Heading = 105.5991f
					},
					new Veh
					{
						Model = "pcj",
						Pos = new Vector3(-1012.988f, 373.261f, 70.999f),
						Heading = 296.397f
					},
					new Veh
					{
						Model = "pcj",
						Pos = new Vector3(-1007.4553f, 348.8657f, 69.7952f),
						Heading = 254.3986f
					},
					new Veh
					{
						Model = "pcj",
						Pos = new Vector3(-1014.7319f, 374.7997f, 70.8704f),
						Heading = 265.7985f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 20,
				Location = 124,
				PlayerVehicle = "patriot2",
				Drops = new Vector3[1]
				{
					new Vector3(771.9007f, -1336.0919f, 25.2463f)
				},
				Peds = new Ped[12]
				{
					new Ped
					{
						Model = "IG_TylerDix_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-120.2677f, 374.6528f, 111.8858f),
						Heading = 302.1421f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_ClubCust_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-290.127f, -611.7f, 32.568f),
						Heading = 334f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Paparazzi_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-123.3278f, 379.0442f, 111.6436f),
						Heading = 214.1999f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Paparazzi_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-124.3013f, 380.3278f, 111.7395f),
						Heading = 194.4f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Paparazzi_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-124.9365f, 375.2323f, 111.6156f),
						Heading = 257.3997f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Paparazzi_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-126.1577f, 374.2529f, 111.6433f),
						Heading = 282.9996f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_M_HighSec_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-122.4865f, 377.2514f, 111.8858f),
						Heading = 72.7988f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Paparazzi_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-289.539f, -610.519f, 32.566f),
						Heading = 154.599f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_M_Security_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-293.794f, -600.518f, 32.558f),
						Heading = 181.599f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Paparazzi_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-294.934f, -606.011f, 32.56f),
						Heading = 78.599f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-296.197f, -605.769f, 32.56f),
						Heading = 257.398f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Business_03",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-296.585f, -614.445f, 32.562f),
						Heading = 272.398f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[4]
				{
					new Veh
					{
						Model = "pcj",
						Pos = new Vector3(-124.9867f, 387.6605f, 111.8218f),
						Heading = 334.7986f
					},
					new Veh
					{
						Model = "pcj",
						Pos = new Vector3(-123.3431f, 390.4512f, 111.7459f),
						Heading = 329.7975f
					},
					new Veh
					{
						Model = "pcj",
						Pos = new Vector3(-131.0407f, 373.2224f, 111.6236f),
						Heading = 158.998f
					},
					new Veh
					{
						Model = "pcj",
						Pos = new Vector3(-132.2866f, 370.3068f, 111.5484f),
						Heading = 161.9981f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 20,
				Location = 125,
				PlayerVehicle = "patriot2",
				Drops = new Vector3[1]
				{
					new Vector3(771.9007f, -1336.0919f, 25.2463f)
				},
				Peds = new Ped[12]
				{
					new Ped
					{
						Model = "U_F_M_Miranda_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-166.708f, 268.609f, 92.332f),
						Heading = 361.199f,
						InVehicle = false
					},
					new Ped
					{
						Model = "U_F_Y_Mistress",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(266.2798f, -834.6835f, 28.3774f),
						Heading = 343.3993f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Paparazzi_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-167.413f, 270.904f, 92.292f),
						Heading = 188.998f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Paparazzi_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-165.976f, 270.54f, 92.369f),
						Heading = 161.798f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Paparazzi_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-168.753f, 269.466f, 92.223f),
						Heading = 242.998f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Paparazzi_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-164.555f, 268.956f, 92.447f),
						Heading = 115.597f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Hipster_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-164.097f, 269.667f, 92.471f),
						Heading = 124.397f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Hipster_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-168.612f, 272.081f, 92.227f),
						Heading = 196.597f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_F_Y_Hipster_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(265.982f, -833.684f, 28.391f),
						Heading = 281.398f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Hipster_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(267.019f, -833.863f, 28.366f),
						Heading = 97.598f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_F_Y_Hipster_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(259.4851f, -831.1522f, 28.5559f),
						Heading = 27.7978f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Hipster_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(259.3217f, -830.0856f, 28.5681f),
						Heading = 189.1978f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[4]
				{
					new Veh
					{
						Model = "pcj",
						Pos = new Vector3(-164.7272f, 273.5452f, 92.4017f),
						Heading = 107.5996f
					},
					new Veh
					{
						Model = "pcj",
						Pos = new Vector3(-166.8107f, 273.8469f, 92.306f),
						Heading = 143.7993f
					},
					new Veh
					{
						Model = "pcj",
						Pos = new Vector3(-160.7095f, 265.9451f, 92.5231f),
						Heading = 263.1992f
					},
					new Veh
					{
						Model = "pcj",
						Pos = new Vector3(-157.3334f, 265.6603f, 92.7294f),
						Heading = 265.5992f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 20,
				Location = 126,
				PlayerVehicle = "patriot2",
				Drops = new Vector3[1]
				{
					new Vector3(771.9007f, -1336.0919f, 25.2463f)
				},
				Peds = new Ped[12]
				{
					new Ped
					{
						Model = "U_F_M_Miranda_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-733.3334f, -132.6494f, 36.4412f),
						Heading = 313.5988f,
						InVehicle = false
					},
					new Ped
					{
						Model = "U_F_Y_Mistress",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(943.662f, -653.37f, 57.434f),
						Heading = 293.8f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Paparazzi_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-732.1006f, -130.8399f, 36.4002f),
						Heading = 131.9982f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Paparazzi_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-731.3292f, -132.6422f, 36.4137f),
						Heading = 105.1979f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Paparazzi_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-734.3561f, -130.318f, 36.443f),
						Heading = 189.1976f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_M_Paparazzi_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-733.6005f, -129.5448f, 36.3992f),
						Heading = 168.1976f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Hipster_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-731.2173f, -134.3122f, 36.422f),
						Heading = 61.9972f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Hipster_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-728.7539f, -135.1498f, 36.4039f),
						Heading = 39.3968f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_F_M_Maid_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(945.02f, -646.0478f, 57.0311f),
						Heading = 127.1964f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_M_Gardener_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(951.7865f, -657.0081f, 57.0206f),
						Heading = 163.7961f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_M_Y_Hipster_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(954.1982f, -644.5851f, 56.4371f),
						Heading = 62.3956f,
						InVehicle = false
					},
					new Ped
					{
						Model = "A_F_Y_Hipster_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(953.3594f, -644.1643f, 56.4415f),
						Heading = 254.3953f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[4]
				{
					new Veh
					{
						Model = "pcj",
						Pos = new Vector3(-739.8737f, -125.3638f, 36.7048f),
						Heading = 355.9992f
					},
					new Veh
					{
						Model = "pcj",
						Pos = new Vector3(-738.5381f, -126.6788f, 36.6286f),
						Heading = 340.3992f
					},
					new Veh
					{
						Model = "pcj",
						Pos = new Vector3(-731.2865f, -140.0159f, 36.2787f),
						Heading = 28.5991f
					},
					new Veh
					{
						Model = "pcj",
						Pos = new Vector3(-729.4428f, -142.9517f, 36.2278f),
						Heading = 28.5991f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 21,
				Location = 127,
				PlayerVehicle = "buzzard2",
				Drops = new Vector3[8]
				{
					new Vector3(-558.099f, 284.416f, 140.346f),
					new Vector3(137.9193f, -1308.5304f, 78.4889f),
					new Vector3(-555.811f, -646.319f, 92.08f),
					new Vector3(1225.349f, -432.454f, 112.423f),
					new Vector3(-3152.828f, 1067.192f, 64.576f),
					new Vector3(-1644.267f, -997.526f, 59.215f),
					new Vector3(-1033.986f, -8581f / (float)Math.PI, 61.757f),
					new Vector3(-417.449f, 1153.323f, 353.956f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[2]
				{
					new Prop
					{
						Model = "prop_cs_cardbox_01",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_cs_cardbox_01",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					}
				}
			},
			new Entry
			{
				Variant = 21,
				Location = 128,
				PlayerVehicle = "buzzard2",
				Drops = new Vector3[8]
				{
					new Vector3(208.619f, 311.387f, 157.366f),
					new Vector3(-1131.22f, -519.487f, 80.163f),
					new Vector3(194.465f, -932.537f, 77.087f),
					new Vector3(1275.969f, -1659.211f, 128.046f),
					new Vector3(-1045.071f, 785.295f, 217.137f),
					new Vector3(-1034.489f, -2728.922f, 74.824f),
					new Vector3(-3035.436f, 41.722f, 57.934f),
					new Vector3(-264.918f, -1897.596f, 76.499f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[2]
				{
					new Prop
					{
						Model = "prop_cs_cardbox_01",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_cs_cardbox_01",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					}
				}
			},
			new Entry
			{
				Variant = 21,
				Location = 129,
				PlayerVehicle = "buzzard2",
				Drops = new Vector3[8]
				{
					new Vector3(-379.326f, 219.707f, 125.99f),
					new Vector3(-1271.259f, -1533.895f, 51.048f),
					new Vector3(2567.05f, 369.57f, 153.567f),
					new Vector3(-3076.774f, 556.3354f, 50.2612f),
					new Vector3(248.108f, -1511.661f, 76.299f),
					new Vector3(-1623.449f, 205.772f, 101.614f),
					new Vector3(389.7494f, -356.1924f, 107.0805f),
					new Vector3(196.1209f, 1164.8256f, 259.123f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[2]
				{
					new Prop
					{
						Model = "prop_cs_cardbox_01",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_cs_cardbox_01",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f
					}
				}
			},
			new Entry
			{
				Variant = 22,
				Location = 130,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[1]
				{
					new Vector3(0f, 0f, 0f)
				},
				Peds = new Ped[8]
				{
					new Ped
					{
						Model = "G_M_Y_MexGoon_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					},
					new Ped
					{
						Model = "G_M_Y_MexGoon_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					},
					new Ped
					{
						Model = "G_M_Y_MexGoon_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					},
					new Ped
					{
						Model = "G_M_Y_MexGoon_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					},
					new Ped
					{
						Model = "G_M_Y_MexGoon_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(1214.0983f, -1071.4622f, 38.6097f),
						Heading = 101.0021f,
						InVehicle = true
					},
					new Ped
					{
						Model = "G_M_Y_MexGoon_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(1211.6757f, -1071.6223f, 38.8522f),
						Heading = 287.4905f,
						InVehicle = true
					},
					new Ped
					{
						Model = "G_M_Y_MexGoon_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					},
					new Ped
					{
						Model = "G_M_Y_MexGoon_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					}
				},
				Vehicles = new Veh[4]
				{
					new Veh
					{
						Model = "benson",
						Pos = new Vector3(488.586f, -1685.345f, 28.187f),
						Heading = 320.2f
					},
					new Veh
					{
						Model = "benson",
						Pos = new Vector3(2606.3909f, 2506.8591f, 28.1067f),
						Heading = 186.0002f
					},
					new Veh
					{
						Model = "benson",
						Pos = new Vector3(-1474.9543f, 2020.8325f, 64.3418f),
						Heading = 210.2f
					},
					new Veh
					{
						Model = "benson",
						Pos = new Vector3(-1768.242f, -645.3874f, 9.6474f),
						Heading = 231.3997f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 22,
				Location = 131,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[1]
				{
					new Vector3(0f, 0f, 0f)
				},
				Peds = new Ped[8]
				{
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					},
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					},
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					},
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					},
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(1214.0983f, -1071.4622f, 38.6097f),
						Heading = 101.0021f,
						InVehicle = true
					},
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(1211.6757f, -1071.6223f, 38.8522f),
						Heading = 287.4905f,
						InVehicle = true
					},
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					},
					new Ped
					{
						Model = "G_M_Y_Lost_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					}
				},
				Vehicles = new Veh[4]
				{
					new Veh
					{
						Model = "benson",
						Pos = new Vector3(94.3984f, 3492.9204f, 38.7962f),
						Heading = 162.3999f
					},
					new Veh
					{
						Model = "benson",
						Pos = new Vector3(684.2642f, 224.0924f, 92.1373f),
						Heading = 155.7983f
					},
					new Veh
					{
						Model = "benson",
						Pos = new Vector3(-2048.9934f, 1963.2402f, 188.0604f),
						Heading = 335.999f
					},
					new Veh
					{
						Model = "benson",
						Pos = new Vector3(-862.634f, -2607.499f, 12.801f),
						Heading = 329.2f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 22,
				Location = 132,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[1]
				{
					new Vector3(0f, 0f, 0f)
				},
				Peds = new Ped[8]
				{
					new Ped
					{
						Model = "G_M_M_ChiGoon_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					},
					new Ped
					{
						Model = "G_M_M_ChiGoon_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					},
					new Ped
					{
						Model = "G_M_M_ChiGoon_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					},
					new Ped
					{
						Model = "G_M_M_ChiGoon_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					},
					new Ped
					{
						Model = "G_M_M_ChiGoon_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(1214.0983f, -1071.4622f, 38.6097f),
						Heading = 101.0021f,
						InVehicle = true
					},
					new Ped
					{
						Model = "G_M_M_ChiGoon_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(1211.6757f, -1071.6223f, 38.8522f),
						Heading = 287.4905f,
						InVehicle = true
					},
					new Ped
					{
						Model = "G_M_M_ChiGoon_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					},
					new Ped
					{
						Model = "G_M_M_ChiGoon_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					}
				},
				Vehicles = new Veh[4]
				{
					new Veh
					{
						Model = "benson",
						Pos = new Vector3(-711.597f, -854.114f, 22.083f),
						Heading = 2.4f
					},
					new Veh
					{
						Model = "benson",
						Pos = new Vector3(1491.998f, 2151.773f, 86.429f),
						Heading = 187f
					},
					new Veh
					{
						Model = "benson",
						Pos = new Vector3(-2628.67f, 2836.943f, 15.6817f),
						Heading = 171.8001f
					},
					new Veh
					{
						Model = "benson",
						Pos = new Vector3(2279.2246f, -420.7068f, 87.4597f),
						Heading = 140.1995f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 23,
				Location = 133,
				PlayerVehicle = "policet",
				Drops = new Vector3[1]
				{
					new Vector3(771.9007f, -1336.0919f, 25.2463f)
				},
				Peds = new Ped[3]
				{
					new Ped
					{
						Model = "IG_JimmyBoston_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					},
					new Ped
					{
						Model = "S_M_Y_Cop_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-3013.7551f, 356.7191f, 13.6864f),
						Heading = 102.1993f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Cop_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-3015.2349f, 359.3406f, 13.6786f),
						Heading = 177.7985f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[1]
				{
					new Veh
					{
						Model = "f620",
						Pos = new Vector3(-3015.3699f, 356.5794f, 13.6063f),
						Heading = 168.9998f
					}
				},
				Props = new Prop[1]
				{
					new Prop
					{
						Model = "xm_prop_x17_bag_01a",
						Pos = new Vector3(-1420.551f, 1829.858f, 81.093f),
						Heading = 0f
					}
				}
			},
			new Entry
			{
				Variant = 23,
				Location = 134,
				PlayerVehicle = "policet",
				Drops = new Vector3[1]
				{
					new Vector3(771.9007f, -1336.0919f, 25.2463f)
				},
				Peds = new Ped[3]
				{
					new Ped
					{
						Model = "IG_Lacey_Jones_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					},
					new Ped
					{
						Model = "S_M_Y_Cop_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-1237.8479f, 489.4335f, 92.359f),
						Heading = 253.9974f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Cop_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(-1238.0995f, 477.5735f, 91.7374f),
						Heading = 12.9967f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[1]
				{
					new Veh
					{
						Model = "surano",
						Pos = new Vector3(-1236.2244f, 488.4323f, 92.2327f),
						Heading = 306.3977f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 23,
				Location = 135,
				PlayerVehicle = "policet",
				Drops = new Vector3[1]
				{
					new Vector3(771.9007f, -1336.0919f, 25.2463f)
				},
				Peds = new Ped[3]
				{
					new Ped
					{
						Model = "IG_JimmyBoston_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					},
					new Ped
					{
						Model = "S_M_Y_Cop_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(361.1592f, -1965.0297f, 23.5014f),
						Heading = 244.5966f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Cop_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(365.9861f, -1968.1619f, 23.3829f),
						Heading = 25.3964f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[1]
				{
					new Veh
					{
						Model = "f620",
						Pos = new Vector3(364.0974f, -1966.1995f, 23.4325f),
						Heading = 251.1969f
					}
				},
				Props = new Prop[1]
				{
					new Prop
					{
						Model = "xm_prop_x17_bag_01a",
						Pos = new Vector3(2580.5312f, 2202.6123f, 20.1033f),
						Heading = 0f
					}
				}
			},
			new Entry
			{
				Variant = 23,
				Location = 136,
				PlayerVehicle = "policet",
				Drops = new Vector3[1]
				{
					new Vector3(771.9007f, -1336.0919f, 25.2463f)
				},
				Peds = new Ped[3]
				{
					new Ped
					{
						Model = "IG_Lacey_Jones_02",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(0f, 0f, 0f),
						Heading = 0f,
						InVehicle = true
					},
					new Ped
					{
						Model = "S_M_Y_Cop_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(699.534f, -299.403f, 58.182f),
						Heading = 8.798f,
						InVehicle = false
					},
					new Ped
					{
						Model = "S_M_Y_Cop_01",
						Weapon = "WEAPON_MICROSMG",
						Pos = new Vector3(708.152f, -290.318f, 58.188f),
						Heading = 123.997f,
						InVehicle = false
					}
				},
				Vehicles = new Veh[1]
				{
					new Veh
					{
						Model = "surano",
						Pos = new Vector3(699.028f, -296.572f, 58.185f),
						Heading = 11.8f
					}
				},
				Props = new Prop[2]
				{
					new Prop
					{
						Model = "prop_drug_package_02",
						Pos = new Vector3(680.028f, -296.572f, 65.185f),
						Heading = 0f
					},
					new Prop
					{
						Model = "prop_drug_package_02",
						Pos = new Vector3(720.028f, -296.572f, 65.185f),
						Heading = 0f
					}
				}
			},
			new Entry
			{
				Variant = 24,
				Location = 137,
				PlayerVehicle = "blimp3",
				Drops = new Vector3[4]
				{
					new Vector3(-1251.3876f, -1475.1517f, 74.3795f),
					new Vector3(197.516f, -921.0228f, 117.0628f),
					new Vector3(-231.0539f, -240.5919f, 114.4816f),
					new Vector3(-448.9042f, 468.7674f, 203.2207f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[1]
				{
					new Veh
					{
						Model = "buzzard",
						Pos = new Vector3(-1303.739f, -2274.059f, 12.9473f),
						Heading = 357.2f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 24,
				Location = 138,
				PlayerVehicle = "blimp3",
				Drops = new Vector3[4]
				{
					new Vector3(-323.9857f, -1966.8563f, 132.8385f),
					new Vector3(-1026.7035f, -1083.9276f, 135.4187f),
					new Vector3(-1628.2648f, 220.577f, 137.9983f),
					new Vector3(-3014.7969f, 57.4226f, 92.3079f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[1]
				{
					new Veh
					{
						Model = "buzzard",
						Pos = new Vector3(-1541.521f, -2682.9333f, 12.9445f),
						Heading = 351f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 24,
				Location = 139,
				PlayerVehicle = "blimp3",
				Drops = new Vector3[4]
				{
					new Vector3(-1659.7405f, -1067.7772f, 101.7889f),
					new Vector3(-530.0678f, -237.1869f, 136.7569f),
					new Vector3(297.3971f, 195.0267f, 170.0827f),
					new Vector3(1088.2119f, -645.2997f, 147.2619f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[1]
				{
					new Veh
					{
						Model = "buzzard",
						Pos = new Vector3(-1123.2104f, -3009.3625f, 12.9451f),
						Heading = 219.5998f
					}
				},
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 25,
				Location = 140,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[1]
				{
					new Vector3(0f, 0f, 0f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 25,
				Location = 141,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[1]
				{
					new Vector3(0f, 0f, 0f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			},
			new Entry
			{
				Variant = 25,
				Location = 142,
				PlayerVehicle = "speedo4",
				Drops = new Vector3[1]
				{
					new Vector3(0f, 0f, 0f)
				},
				Peds = new Ped[0],
				Vehicles = new Veh[0],
				Props = new Prop[0]
			}
		})
		{
			ByVariant.TryGetValue(item.Variant, out var value);
			List<Entry> list = new List<Entry>(value ?? new Entry[0]) { item };
			ByVariant[item.Variant] = list.ToArray();
		}
	}
}
