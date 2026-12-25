using GTA.Math;

namespace GssiLife;

internal static class GunrunData
{
	internal sealed class Ent
	{
		public string Model;

		public string Weapon;

		public Vector3 Pos;

		public Vector3 Rot;

		public float H;

		public int Veh = -1;

		public int Seat = -3;

		public Ent(string m, Vector3 p, float h, string w = null, int veh = -1, int seat = -3)
		{
			Model = m;
			Pos = p;
			H = h;
			Weapon = w;
			Veh = veh;
			Seat = seat;
		}

		public Ent(string m, Vector3 p, Vector3 r)
		{
			Model = m;
			Pos = p;
			Rot = r;
			H = r.Z;
		}
	}

	internal sealed class Place
	{
		public int Variant;

		public int Loc;

		public Ent[] Vehicles;

		public Ent[] Peds;

		public Ent[] Props;

		public Vector3[] Supplies;
	}

	internal static readonly Place[] Places = new Place[30]
	{
		new Place
		{
			Variant = 1,
			Loc = 0,
			Vehicles = new Ent[3]
			{
				new Ent("ratloader", new Vector3(-1094.078f, 4944.893f, 217.344f), 174.799f),
				new Ent("ratloader", new Vector3(-1098.073f, 4905.966f, 214.421f), 303.398f),
				new Ent("ratloader", new Vector3(-1137.968f, 4927.597f, 219.163f), 273.997f)
			},
			Peds = new Ent[18]
			{
				new Ent("a_m_o_acult_02", new Vector3(-1148.104f, 4939.083f, 221.274f), 96.395f, "weapon_battleaxe"),
				new Ent("a_m_o_acult_02", new Vector3(-1141.7f, 4937.641f, 221.274f), 232.995f, "weapon_pistol"),
				new Ent("a_m_o_acult_02", new Vector3(-1142.855f, 4927.798f, 219.602f), 202.794f, "weapon_pistol"),
				new Ent("a_m_o_acult_02", new Vector3(-1142.289f, 4926.488f, 219.489f), 28.794f, "weapon_pumpshotgun"),
				new Ent("a_m_o_acult_02", new Vector3(-1144.456f, 4908.698f, 219.974f), 31.194f, "weapon_pumpshotgun"),
				new Ent("a_m_o_acult_02", new Vector3(-1124.164f, 4894.606f, 217.478f), 315.594f, "weapon_battleaxe"),
				new Ent("a_m_o_acult_02", new Vector3(-1111.886f, 4936.185f, 217.385f), 158.393f, "weapon_pumpshotgun"),
				new Ent("a_m_o_acult_02", new Vector3(-1095.184f, 4949.849f, 217.354f), 278.593f, "weapon_pistol"),
				new Ent("a_m_o_acult_02", new Vector3(-1093.911f, 4949.996f, 217.354f), 98.993f, "weapon_pumpshotgun"),
				new Ent("a_m_o_acult_02", new Vector3(-1096.932f, 4898.726f, 214.157f), 34.592f, "weapon_flaregun"),
				new Ent("a_m_o_acult_02", new Vector3(-1097.805f, 4899.826f, 214.243f), 229.592f, "weapon_pumpshotgun"),
				new Ent("a_m_o_acult_02", new Vector3(-1083.791f, 4933.727f, 228.225f), 156.192f, "weapon_pistol"),
				new Ent("a_m_o_acult_02", new Vector3(-1097.555f, 4925.752f, 215.198f), 126.792f, "weapon_flaregun"),
				new Ent("a_m_o_acult_02", new Vector3(-1098.916f, 4925.15f, 215.213f), 292.391f, "weapon_pumpshotgun"),
				new Ent("a_m_o_acult_02", new Vector3(-1119.502f, 4913.331f, 216.936f), 18.791f, "weapon_pumpshotgun"),
				new Ent("a_m_o_acult_02", new Vector3(-1053.8278f, 4915.9175f, 210.8238f), 256.5997f, "weapon_pumpshotgun"),
				new Ent("a_m_o_acult_02", new Vector3(-1059.752f, 4902.5376f, 210.5768f), 286.5995f, "weapon_pistol"),
				new Ent("a_m_o_acult_02", new Vector3(-1064.2511f, 4894.81f, 219.3603f), 313.7993f, "weapon_pistol")
			},
			Props = new Ent[3]
			{
				new Ent("prop_box_wood04a", new Vector3(-1058.478f, 4902.921f, 210.397f), new Vector3(-8.02f, -1.351f, -66.495f)),
				new Ent("prop_box_wood04a", new Vector3(-1139.918f, 4937.634f, 221.277f), new Vector3(0f, 0f, -109.004f)),
				new Ent("prop_box_wood04a", new Vector3(-1096.096f, 4923.369f, 214.893f), new Vector3(6.222f, -0.238f, 45.204f))
			},
			Supplies = new Vector3[8]
			{
				new Vector3(-1149.507f, 4939.153f, 221.569f),
				new Vector3(-1090.828f, 4948.927f, 217.638f),
				new Vector3(-1116.393f, 4895.296f, 215.727f),
				new Vector3(-1142.511f, 4909.731f, 220.268f),
				new Vector3(-1142.11f, 4939.189f, 221.569f),
				new Vector3(-1122.388f, 4892.593f, 217.772f),
				new Vector3(-1082.8799f, 4936.5024f, 228.5212f),
				new Vector3(-1137.561f, 4910.705f, 219.121f)
			}
		},
		new Place
		{
			Variant = 1,
			Loc = 1,
			Vehicles = new Ent[3]
			{
				new Ent("ratloader", new Vector3(132.812f, -1194.467f, 28.501f), 312.6f),
				new Ent("ratloader", new Vector3(147.4224f, -1215.6897f, 28.2951f), 311.799f),
				new Ent("ratloader", new Vector3(189.0263f, -1202.9822f, 28.2951f), 69.1995f)
			},
			Peds = new Ent[18]
			{
				new Ent("a_m_o_acult_02", new Vector3(160.079f, -1222.261f, 28.541f), 292.998f, "weapon_battleaxe"),
				new Ent("a_m_o_acult_02", new Vector3(160.23f, -1215.242f, 28.295f), 209.597f, "weapon_pistol"),
				new Ent("a_m_o_acult_02", new Vector3(160.691f, -1216.46f, 28.295f), 28.397f, "weapon_flaregun"),
				new Ent("a_m_o_acult_02", new Vector3(140.093f, -1210.251f, 28.295f), 303.797f, "weapon_pumpshotgun"),
				new Ent("a_m_o_acult_02", new Vector3(145.6f, -1200.781f, 28.299f), 122.794f, "weapon_pumpshotgun"),
				new Ent("a_m_o_acult_02", new Vector3(159.262f, -1193.09f, 28.364f), 65.196f, "weapon_battleaxe"),
				new Ent("a_m_o_acult_02", new Vector3(158.254f, -1192.735f, 28.361f), 248.995f, "weapon_pumpshotgun"),
				new Ent("a_m_o_acult_02", new Vector3(130.497f, -1183.033f, 28.502f), 136.795f, "weapon_pistol"),
				new Ent("a_m_o_acult_02", new Vector3(129.422f, -1184.083f, 28.503f), 309.995f, "weapon_flaregun"),
				new Ent("a_m_o_acult_02", new Vector3(126.475f, -1192.602f, 28.496f), 189.195f, "weapon_pumpshotgun"),
				new Ent("a_m_o_acult_02", new Vector3(157.495f, -1203.79f, 28.318f), 264.794f, "weapon_pumpshotgun"),
				new Ent("a_m_o_acult_02", new Vector3(139.713f, -1196.055f, 28.459f), 298.994f, "weapon_pistol"),
				new Ent("a_m_o_acult_02", new Vector3(140.535f, -1204.677f, 28.372f), 257.594f, "weapon_pumpshotgun"),
				new Ent("a_m_o_acult_02", new Vector3(141.573f, -1204.946f, 28.295f), 65.394f, "weapon_pistol"),
				new Ent("a_m_o_acult_02", new Vector3(122.972f, -1207.812f, 28.301f), 87.393f, "weapon_pumpshotgun"),
				new Ent("a_m_o_acult_02", new Vector3(173.7066f, -1202.4303f, 28.2951f), 352.7999f, "weapon_pumpshotgun"),
				new Ent("a_m_o_acult_02", new Vector3(174.4476f, -1196.5555f, 28.4204f), 154.7995f, "weapon_pumpshotgun"),
				new Ent("a_m_o_acult_02", new Vector3(167.4254f, -1202.0161f, 28.2951f), 334.1993f, "weapon_pistol")
			},
			Props = new Ent[6]
			{
				new Ent("prop_box_wood04a", new Vector3(131.385f, -1185.497f, 28.505f), new Vector3(0f, 0f, 125.799f)),
				new Ent("prop_box_wood04a", new Vector3(125.962f, -1191.6f, 28.504f), new Vector3(0f, 0f, -179.001f)),
				new Ent("prop_box_wood04a", new Vector3(158.752f, -1202.685f, 28.311f), new Vector3(0f, 0f, -84.601f)),
				new Ent("prop_box_wood04a", new Vector3(161.4673f, -1199.5477f, 28.3001f), new Vector3(0f, 0f, -72.0009f)),
				new Ent("prop_box_wood04a", new Vector3(157.4887f, -1224.9033f, 28.3392f), new Vector3(0f, 0f, -84.2011f)),
				new Ent("prop_box_wood04a", new Vector3(142.1469f, -1209.7451f, 28.2978f), new Vector3(0f, 0f, -97.4011f))
			},
			Supplies = new Vector3[8]
			{
				new Vector3(131.9665f, -1184.4225f, 28.7965f),
				new Vector3(143.6531f, -1208.8427f, 28.5895f),
				new Vector3(156.9406f, -1202.2551f, 28.5964f),
				new Vector3(158.7941f, -1215.907f, 28.5935f),
				new Vector3(125.5203f, -1190.5873f, 28.7974f),
				new Vector3(141.5219f, -1203.268f, 28.5895f),
				new Vector3(155.8413f, -1223.8591f, 28.6504f),
				new Vector3(160.2431f, -1199.9602f, 28.5895f)
			}
		},
		new Place
		{
			Variant = 1,
			Loc = 2,
			Vehicles = new Ent[3]
			{
				new Ent("ratloader", new Vector3(-1490.051f, 4408.038f, 21.454f), 224.799f),
				new Ent("ratloader", new Vector3(-1510.543f, 4433.425f, 12.438f), 178.799f),
				new Ent("ratloader", new Vector3(-1485.9696f, 4427.771f, 20.7884f), 147.198f)
			},
			Peds = new Ent[18]
			{
				new Ent("a_m_o_acult_02", new Vector3(-1511.6157f, 4426.609f, 12.4113f), 312.3997f, "weapon_battleaxe"),
				new Ent("a_m_o_acult_02", new Vector3(-1510.422f, 4425.358f, 12.559f), 13.599f, "weapon_pumpshotgun"),
				new Ent("a_m_o_acult_02", new Vector3(-1519.763f, 4424.773f, 11.458f), 44.799f, "weapon_pistol"),
				new Ent("a_m_o_acult_02", new Vector3(-1520.762f, 4425.846f, 11.366f), 228.398f, "weapon_flaregun"),
				new Ent("a_m_o_acult_02", new Vector3(-1527.767f, 4419.657f, 10.575f), 102.398f, "weapon_pistol"),
				new Ent("a_m_o_acult_02", new Vector3(-1512.246f, 4434.095f, 11.975f), 281.198f, "weapon_pistol"),
				new Ent("a_m_o_acult_02", new Vector3(-1490.822f, 4406.756f, 21.481f), 135.797f, "weapon_pumpshotgun"),
				new Ent("a_m_o_acult_02", new Vector3(-1479.145f, 4404.766f, 22.556f), 70.797f, "weapon_pumpshotgun"),
				new Ent("a_m_o_acult_02", new Vector3(-1498.554f, 4400.667f, 20.694f), 65.197f, "weapon_pistol"),
				new Ent("a_m_o_acult_02", new Vector3(-1499.721f, 4401.258f, 20.569f), 235.997f, "weapon_pumpshotgun"),
				new Ent("a_m_o_acult_02", new Vector3(-1486.39f, 4399.95f, 21.813f), 334.796f, "weapon_pistol"),
				new Ent("a_m_o_acult_02", new Vector3(-1485.714f, 4401.016f, 21.947f), 154.196f, "weapon_battleaxe"),
				new Ent("a_m_o_acult_02", new Vector3(-1522.861f, 4416.78f, 11.384f), 103.595f, "weapon_pumpshotgun"),
				new Ent("a_m_o_acult_02", new Vector3(-1524.045f, 4416.624f, 11.1f), 273.995f, "weapon_pistol"),
				new Ent("a_m_o_acult_02", new Vector3(-1499.287f, 4409.409f, 19.695f), 39.995f, "weapon_flaregun"),
				new Ent("a_m_o_acult_02", new Vector3(-1499.64f, 4411.301f, 19.1417f), 170.7996f, "weapon_pistol"),
				new Ent("a_m_o_acult_02", new Vector3(-1500.6313f, 4410.107f, 19.2368f), 277.1995f, "weapon_pumpshotgun"),
				new Ent("a_m_o_acult_02", new Vector3(-1514.0266f, 4429.222f, 12.0713f), 70.9991f, "weapon_pumpshotgun")
			},
			Props = new Ent[8]
			{
				new Ent("prop_rub_cont_01b", new Vector3(-1516.7452f, 4421.945f, 11.4373f), new Vector3(-2.6829f, 0f, 125.7995f)),
				new Ent("prop_box_wood04a", new Vector3(-1526.544f, 4419.813f, 10.73f), new Vector3(-5.958f, 0.9f, 77.646f)),
				new Ent("prop_box_wood04a", new Vector3(-1499.755f, 4404.708f, 20.398f), new Vector3(-11.064f, -1.344f, 46.869f)),
				new Ent("prop_box_wood04a", new Vector3(-1481.044f, 4405.922f, 22.376f), new Vector3(0f, 0f, 152.599f)),
				new Ent("prop_homeles_shelter_02", new Vector3(-1515.8973f, 4429.1313f, 11.7848f), new Vector3(0f, 0f, 0f)),
				new Ent("prop_skid_tent_01", new Vector3(-1510.7262f, 4402.934f, 18.8835f), new Vector3(0f, 0f, 0f)),
				new Ent("prop_skid_tent_01", new Vector3(-1490.3124f, 4397.5884f, 21.5748f), new Vector3(0f, 0f, 0f)),
				new Ent("gr_prop_gr_hobo_stove_01", new Vector3(-1499.8011f, 4410.2993f, 19.5685f), new Vector3(0f, 0f, 0f))
			},
			Supplies = new Vector3[8]
			{
				new Vector3(-1521.0742f, 4418.4917f, 11.7269f),
				new Vector3(-1480.024f, 4406.634f, 22.703f),
				new Vector3(-1525.389f, 4419.939f, 11.14f),
				new Vector3(-1498.701f, 4404.338f, 20.887f),
				new Vector3(-1513.9718f, 4426.326f, 12.2644f),
				new Vector3(-1491.915f, 4407.532f, 21.559f),
				new Vector3(-1509.066f, 4432.933f, 13.257f),
				new Vector3(-1489.251f, 4401.331f, 22.017f)
			}
		},
		new Place
		{
			Variant = 3,
			Loc = 9,
			Vehicles = new Ent[3]
			{
				new Ent("ruiner2", new Vector3(2343.368f, 953.263f, 96.74f), 218.997f),
				new Ent("polmav", new Vector3(2566.165f, -431.204f, 91.993f), 347.798f),
				new Ent("fbi2", new Vector3(2552.544f, -431.03f, 91.993f), 180.594f)
			},
			Peds = new Ent[4]
			{
				new Ent("s_m_y_swat_01", new Vector3(2566.727f, -428.458f, 93.842f), 9.998f, "weapon_specialcarbine", 1),
				new Ent("s_m_y_swat_01", new Vector3(2545.396f, -412.455f, 91.993f), 22.196f, "weapon_specialcarbine", 1),
				new Ent("s_m_y_swat_01", new Vector3(2544.308f, -411.102f, 91.993f), 263.196f, "weapon_specialcarbine", 1),
				new Ent("s_m_y_swat_01", new Vector3(2545.453f, -415.419f, 91.993f), 313.395f, "weapon_specialcarbine", 1)
			},
			Props = new Ent[0],
			Supplies = new Vector3[2]
			{
				new Vector3(2541.71f, -413.317f, 91.993f),
				new Vector3(2549.634f, -421.263f, 91.993f)
			}
		},
		new Place
		{
			Variant = 3,
			Loc = 10,
			Vehicles = new Ent[3]
			{
				new Ent("ruiner2", new Vector3(2407.801f, 3139.816f, 47.183f), 174.6f),
				new Ent("polmav", new Vector3(1896.229f, 2695.272f, 44.516f), 140.396f),
				new Ent("fbi2", new Vector3(1861.3348f, 2712.5063f, 44.9232f), 203.7484f)
			},
			Peds = new Ent[4]
			{
				new Ent("s_m_y_swat_01", new Vector3(1895.7904f, 2693.55f, 46.7285f), 181.799f, "weapon_specialcarbine", 1),
				new Ent("s_m_y_swat_01", new Vector3(1869.0771f, 2699.6606f, 44.8096f), 191.5478f, "weapon_specialcarbine", 1),
				new Ent("s_m_y_swat_01", new Vector3(1869.7296f, 2698.2776f, 44.8135f), 61.3475f, "weapon_specialcarbine", 1),
				new Ent("s_m_y_swat_01", new Vector3(1861.3307f, 2716.9788f, 44.9072f), 129.1473f, "weapon_specialcarbine", 1)
			},
			Props = new Ent[0],
			Supplies = new Vector3[2]
			{
				new Vector3(1865.9974f, 2701.3147f, 44.9127f),
				new Vector3(1856.9861f, 2720.122f, 44.9212f)
			}
		},
		new Place
		{
			Variant = 3,
			Loc = 11,
			Vehicles = new Ent[2]
			{
				new Ent("ruiner2", new Vector3(-1881.9f, -303.64f, 48.239f), 50.199f),
				new Ent("fbi2", new Vector3(-1135.392f, -851.081f, 12.705f), 62.597f)
			},
			Peds = new Ent[4]
			{
				new Ent("s_m_y_swat_01", new Vector3(-1134.742f, -850.238f, 12.71f), 62.597f, "weapon_specialcarbine", 1),
				new Ent("s_m_y_swat_01", new Vector3(-1127.4f, -858.96f, 12.576f), 126.597f, "weapon_specialcarbine", 1),
				new Ent("s_m_y_swat_01", new Vector3(-1127.826f, -860.43f, 12.57f), -0.804f, "weapon_specialcarbine", 1),
				new Ent("s_m_y_swat_01", new Vector3(-1137.375f, -852.712f, 12.683f), 350.6f, "weapon_specialcarbine", 1)
			},
			Props = new Ent[0],
			Supplies = new Vector3[2]
			{
				new Vector3(-1123.38f, -862.129f, 12.564f),
				new Vector3(-1126.533f, -864.918f, 12.556f)
			}
		},
		new Place
		{
			Variant = 3,
			Loc = 12,
			Vehicles = new Ent[2]
			{
				new Ent("ruiner2", new Vector3(324.4515f, -1245.1881f, 29.4371f), 269.4001f),
				new Ent("fbi2", new Vector3(370.458f, -1576.864f, 28.292f), 230.196f)
			},
			Peds = new Ent[4]
			{
				new Ent("s_m_y_swat_01", new Vector3(370.804f, -1576.484f, 30.091f), 216.395f, "weapon_specialcarbine", 1),
				new Ent("s_m_y_swat_01", new Vector3(386.079f, -1590.928f, 28.292f), 20.599f, "weapon_specialcarbine", 1),
				new Ent("s_m_y_swat_01", new Vector3(384.814f, -1589.82f, 28.292f), 252.998f, "weapon_specialcarbine", 1),
				new Ent("s_m_y_swat_01", new Vector3(372.73f, -1576.247f, 28.292f), 117.195f, "weapon_specialcarbine", 1)
			},
			Props = new Ent[0],
			Supplies = new Vector3[2]
			{
				new Vector3(390.953f, -1591.878f, 28.292f),
				new Vector3(382.648f, -1584.768f, 28.292f)
			}
		},
		new Place
		{
			Variant = 4,
			Loc = 13,
			Vehicles = new Ent[2]
			{
				new Ent("slamvan2", new Vector3(-610.399f, -1605.349f, 25.751f), 214.2f),
				new Ent("slamvan2", new Vector3(-616.174f, -1604.859f, 25.751f), 174.6f)
			},
			Peds = new Ent[20]
			{
				new Ent("g_m_y_lost_01", new Vector3(-608.7815f, -1628.2073f, 32.0323f), 85.9998f, "weapon_pistol"),
				new Ent("g_m_y_lost_01", new Vector3(-607.1673f, -1633.7373f, 32.0567f), 85.9998f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(-613.199f, -1624.909f, 32.011f), 171.999f, "weapon_pistol"),
				new Ent("g_m_y_lost_01", new Vector3(-596.1564f, -1616.6638f, 32.0106f), 51.7996f, "weapon_pumpshotgun"),
				new Ent("g_m_y_lost_01", new Vector3(-617.669f, -1622.914f, 32.011f), 330.999f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(-589.929f, -1621.047f, 32.011f), 6.4f, "weapon_pistol"),
				new Ent("g_m_y_lost_01", new Vector3(-577.18f, -1623.2925f, 32.0106f), 82.3996f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(-583.5251f, -1627.6765f, 32.0106f), 44.3995f, "weapon_pumpshotgun"),
				new Ent("g_m_y_lost_01", new Vector3(-573.4462f, -1627.9534f, 32.0258f), 44.3995f, "weapon_pistol"),
				new Ent("g_m_y_lost_01", new Vector3(-563.2979f, -1602.6099f, 26.0108f), 211.199f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(-560.082f, -1608.79f, 26.011f), 178.596f, "weapon_pistol"),
				new Ent("g_m_y_lost_01", new Vector3(-583.9528f, -1602.2777f, 26.0108f), 268.7985f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(-584.8161f, -1608.5681f, 26.0108f), 275.9985f, "weapon_pistol"),
				new Ent("g_m_y_lost_01", new Vector3(-599.551f, -1611.131f, 26.04f), 253f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(-591.2123f, -1610.4102f, 26.0209f), 268.7985f, "weapon_pumpshotgun"),
				new Ent("g_m_y_lost_01", new Vector3(-578.2823f, -1605.089f, 26.0108f), 280.1986f, "weapon_pistol"),
				new Ent("g_m_y_lost_01", new Vector3(-578.1156f, -1611.98f, 26.0108f), 295.7989f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(-573.9357f, -1601.4246f, 26.098f), 295.7989f, "weapon_pistol"),
				new Ent("g_m_y_lost_01", new Vector3(-613.864f, -1605.313f, 25.751f), 216.6f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(-612.881f, -1606.564f, 25.767f), 37f, "weapon_pistol")
			},
			Props = new Ent[2]
			{
				new Ent("prop_boxpile_07a", new Vector3(-604.039f, -1611.444f, 26.012f), new Vector3(0f, 0f, -3.8f)),
				new Ent("prop_box_wood04a", new Vector3(-604.87f, -1611.458f, 27.913f), new Vector3(0f, 0f, -3.8f))
			},
			Supplies = new Vector3[8]
			{
				new Vector3(-583.2097f, -1599.3019f, 26.3052f),
				new Vector3(-603.83f, -1597.942f, 29.705f),
				new Vector3(-581.8934f, -1610.9263f, 26.3052f),
				new Vector3(-594.372f, -1597.603f, 26.305f),
				new Vector3(-564.965f, -1623.771f, 26.305f),
				new Vector3(-580.239f, -1626.574f, 32.37f),
				new Vector3(-587.9487f, -1610.3876f, 26.3052f),
				new Vector3(-612.5042f, -1623.4886f, 32.3049f)
			}
		},
		new Place
		{
			Variant = 4,
			Loc = 14,
			Vehicles = new Ent[2]
			{
				new Ent("slamvan2", new Vector3(-607.1329f, 2100.746f, 127.3357f), 170.3987f),
				new Ent("slamvan2", new Vector3(-600.0353f, 2102.7576f, 128.2935f), 227.5986f)
			},
			Peds = new Ent[20]
			{
				new Ent("g_m_y_lost_01", new Vector3(-561.661f, 1887.952f, 122.035f), 108.796f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(-546.909f, 1898.463f, 122.035f), 308.396f, "weapon_pistol"),
				new Ent("g_m_y_lost_01", new Vector3(-533.498f, 1902.244f, 122.072f), 64.796f, "weapon_pumpshotgun"),
				new Ent("g_m_y_lost_01", new Vector3(-486.1675f, 1894.7109f, 119.007f), 88.7984f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(-503.242f, 1893.5256f, 120.1522f), 119.3983f, "weapon_pistol"),
				new Ent("g_m_y_lost_01", new Vector3(-534.887f, 1922.01f, 123.186f), 279.195f, "weapon_pumpshotgun"),
				new Ent("g_m_y_lost_01", new Vector3(-541.111f, 1957.026f, 125.531f), 126.598f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(-518.456f, 1979.221f, 125.552f), 86.994f, "weapon_pistol"),
				new Ent("g_m_y_lost_01", new Vector3(-459.2771f, 2000.1128f, 122.5454f), 134.9986f, "weapon_pumpshotgun"),
				new Ent("g_m_y_lost_01", new Vector3(-477.8641f, 1988.5458f, 122.9235f), 76.9988f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(-445.87f, 2013.62f, 122.523f), 316.393f, "weapon_pumpshotgun"),
				new Ent("g_m_y_lost_01", new Vector3(-450.975f, 2030.234f, 122.343f), 190.393f, "weapon_pistol"),
				new Ent("g_m_y_lost_01", new Vector3(-450.769f, 2056.87f, 121.127f), 127.992f, "weapon_pumpshotgun"),
				new Ent("g_m_y_lost_01", new Vector3(-471.992f, 2086.57f, 119.094f), 10.592f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(-457.429f, 2047.449f, 121.634f), 135.592f, "weapon_pumpshotgun"),
				new Ent("g_m_y_lost_01", new Vector3(-599.83f, 2092.28f, 130.381f), 76.598f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(-601.318f, 2092.564f, 130.274f), 256.598f, "weapon_pistol"),
				new Ent("g_m_y_lost_01", new Vector3(-544.078f, 1982.014f, 126.058f), 298.798f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(-586.2632f, 2045.869f, 128.5894f), 109.799f, "weapon_pumpshotgun"),
				new Ent("g_m_y_lost_01", new Vector3(-574.2156f, 2026.5819f, 126.975f), 49.7989f, "weapon_pumpshotgun")
			},
			Props = new Ent[10]
			{
				new Ent("prop_cratepile_07a", new Vector3(-536.173f, 1903.831f, 122.118f), new Vector3(0f, 0f, 147.998f)),
				new Ent("prop_cratepile_07a", new Vector3(-520.317f, 1979.25f, 125.917f), new Vector3(0f, 0f, -3.203f)),
				new Ent("prop_cratepile_07a", new Vector3(-450.637f, 2028.566f, 122.755f), new Vector3(0f, 0f, -80.603f)),
				new Ent("prop_cratepile_07a", new Vector3(-550.6516f, 1995.7328f, 126.3657f), new Vector3(0f, 0f, -59.6004f)),
				new Ent("prop_generator_03b", new Vector3(-597.864f, 2094.1982f, 130.2723f), new Vector3(8.6367f, 2.0294f, -164.5546f)),
				new Ent("prop_gascyl_04a", new Vector3(-476.837f, 1987.658f, 123.694f), new Vector3(0f, 0f, 0f)),
				new Ent("prop_gascyl_04a", new Vector3(-456.358f, 2047.997f, 122.434f), new Vector3(0f, 0f, -103.402f)),
				new Ent("prop_gascyl_04a", new Vector3(-536.148f, 1923.352f, 124.076f), new Vector3(-0.684f, 4.295f, -103.376f)),
				new Ent("prop_gascyl_04a", new Vector3(-503.972f, 1892.959f, 121.01f), new Vector3(-4.47f, -1.033f, -103.442f)),
				new Ent("prop_gascyl_04a", new Vector3(-575.251f, 2027.169f, 127.833f), new Vector3(0f, 0f, -103.402f))
			},
			Supplies = new Vector3[8]
			{
				new Vector3(-423.135f, 2064.911f, 119.226f),
				new Vector3(-481.5f, 1894.906f, 118.967f),
				new Vector3(-443.199f, 2015.247f, 122.871f),
				new Vector3(-563.532f, 1887.049f, 122.329f),
				new Vector3(-472.564f, 2089.065f, 119.395f),
				new Vector3(-534.651f, 1902.711f, 122.388f),
				new Vector3(-452.643f, 2055.93f, 121.49f),
				new Vector3(-526.826f, 1899.938f, 122.07f)
			}
		},
		new Place
		{
			Variant = 4,
			Loc = 15,
			Vehicles = new Ent[4]
			{
				new Ent("slamvan2", new Vector3(1030.443f, -268.757f, 49.853f), 65.4f),
				new Ent("slamvan2", new Vector3(1016.268f, -176.736f, 39.575f), 82.398f),
				new Ent("slamvan2", new Vector3(978.821f, -139.913f, 33.315f), 10.797f),
				new Ent("slamvan2", new Vector3(1004.1809f, -160.3535f, 33.6096f), 82.5978f)
			},
			Peds = new Ent[20]
			{
				new Ent("g_m_y_lost_01", new Vector3(985.401f, -139.935f, 33.597f), 350.593f, "weapon_pumpshotgun"),
				new Ent("g_m_y_lost_01", new Vector3(985.346f, -138.777f, 33.703f), 181.792f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(984.468f, -147.099f, 33.974f), 334.392f, "weapon_pistol"),
				new Ent("g_m_y_lost_01", new Vector3(994.2573f, -153.4946f, 33.8583f), 194.9983f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(1000.145f, -149.066f, 33.802f), 201.192f, "weapon_pistol"),
				new Ent("g_m_y_lost_01", new Vector3(1005.4001f, -154.3015f, 33.8555f), 243.7993f, "weapon_pistol"),
				new Ent("g_m_y_lost_01", new Vector3(1015.766f, -179.026f, 39.665f), 154.999f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(1015.042f, -180.041f, 39.731f), 325.8f, "weapon_pistol"),
				new Ent("g_m_y_lost_01", new Vector3(1004.981f, -164.227f, 33.672f), 196.39f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(996.967f, -148.151f, 33.62f), 151.988f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(996.525f, -149.16f, 33.598f), 334.788f, "weapon_pistol"),
				new Ent("g_m_y_lost_01", new Vector3(977.0477f, -142.0649f, 33.5241f), 247.9993f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(1003.235f, -158.446f, 33.609f), 48.589f, "weapon_pumpshotgun"),
				new Ent("g_m_y_lost_01", new Vector3(1002.22f, -157.599f, 33.608f), 234.989f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(990.3737f, -147.9122f, 33.6699f), 194.7976f, "weapon_pistol"),
				new Ent("g_m_y_lost_01", new Vector3(1033.093f, -267.589f, 49.867f), 333.6f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(1033.877f, -266.361f, 49.993f), 152.999f, "weapon_pistol"),
				new Ent("g_m_y_lost_01", new Vector3(1021.257f, -231.422f, 42.83f), 320.999f, "weapon_microsmg"),
				new Ent("g_m_y_lost_01", new Vector3(1022.276f, -230.329f, 42.672f), 119.999f, "weapon_pistol"),
				new Ent("g_m_y_lost_01", new Vector3(1025.6843f, -209.6014f, 42.0893f), 293.7982f, "weapon_pumpshotgun")
			},
			Props = new Ent[12]
			{
				new Ent("prop_box_wood04a", new Vector3(1001.128f, -150.107f, 33.801f), new Vector3(2.791f, -5.801f, 19.139f)),
				new Ent("prop_box_wood04a", new Vector3(1005.54f, -165.889f, 33.73f), new Vector3(0.128f, 6.44f, 37.99f)),
				new Ent("prop_box_wood04a", new Vector3(990.685f, -149.771f, 33.815f), new Vector3(0.893f, 6.428f, 58.949f)),
				new Ent("prop_box_wood04a", new Vector3(987.623f, -140.292f, 33.704f), new Vector3(-1.671f, -6.168f, 72.508f)),
				new Ent("prop_generator_03b", new Vector3(1015.265f, -187.794f, 40.111f), new Vector3(0f, 0f, -151.001f)),
				new Ent("prop_boxpile_07a", new Vector3(1007.952f, -156.103f, 33.969f), new Vector3(6.481f, -0.122f, -55.993f)),
				new Ent("prop_boxpile_07a", new Vector3(995.28f, -155.897f, 33.973f), new Vector3(-6.486f, -0.182f, -46.012f)),
				new Ent("prop_boxpile_07a", new Vector3(1027.118f, -209.244f, 42.256f), new Vector3(6.436f, -0.081f, -81.797f)),
				new Ent("prop_box_wood04a", new Vector3(996.94f, -150.532f, 33.602f), new Vector3(0f, 0f, -172.602f)),
				new Ent("prop_const_fence03a_cr", new Vector3(975.54f, -137.574f, 33.201f), new Vector3(3.557f, 0.1f, 71.411f)),
				new Ent("prop_const_fence03a_cr", new Vector3(1027.494f, -228.404f, 42.655f), new Vector3(0f, 0f, 13.198f)),
				new Ent("prop_box_wood04a", new Vector3(1020.255f, -232.828f, 43.001f), new Vector3(-2.561f, 6.229f, -1.663f))
			},
			Supplies = new Vector3[8]
			{
				new Vector3(993.823f, -141.184f, 34.087f),
				new Vector3(997.1308f, -158.3691f, 34.2991f),
				new Vector3(989.472f, -149.569f, 34.175f),
				new Vector3(1006.6383f, -156.6219f, 34.1056f),
				new Vector3(1004.465f, -165.351f, 34.084f),
				new Vector3(987.581f, -137.254f, 34.282f),
				new Vector3(999.686f, -150.673f, 33.932f),
				new Vector3(985.781f, -147.921f, 34.267f)
			}
		},
		new Place
		{
			Variant = 6,
			Loc = 19,
			Vehicles = new Ent[5]
			{
				new Ent("buzzard", new Vector3(712.463f, 144.679f, 79.755f), 205.399f),
				new Ent("insurgent", new Vector3(742.938f, 133.961f, 79.263f), 236.2f),
				new Ent("mule2", new Vector3(742.848f, 127.63f, 78.814f), 246.299f),
				new Ent("buzzard", new Vector3(599.4939f, 208.398f, 136.2072f), 228.5989f),
				new Ent("buzzard", new Vector3(404.1765f, -24.2451f, 159.3951f), 292.3984f)
			},
			Peds = new Ent[18]
			{
				new Ent("g_m_y_korlieut_01", new Vector3(710.819f, 158.5028f, 79.7545f), 294.3979f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(711.8257f, 158.8678f, 79.7545f), 109.7985f, "weapon_pistol"),
				new Ent("g_m_y_korlieut_01", new Vector3(702.49f, 142.384f, 79.755f), 74.597f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(711.446f, 142.998f, 79.755f), 143.797f, "weapon_pumpshotgun"),
				new Ent("g_m_y_korlieut_01", new Vector3(709.438f, 100.2671f, 79.7545f), 22.7986f, "weapon_pistol"),
				new Ent("g_m_y_korlieut_01", new Vector3(689.769f, 110.277f, 79.755f), 254.587f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(685.508f, 92.816f, 79.755f), 179.196f, "weapon_pistol"),
				new Ent("g_m_y_korlieut_01", new Vector3(653.892f, 111.728f, 79.755f), 68.395f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(662.9579f, 107.6383f, 79.7545f), 304.1996f, "weapon_pistol"),
				new Ent("g_m_y_korlieut_01", new Vector3(664.1409f, 108.6722f, 79.7545f), 124.999f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(708.9079f, 101.4605f, 79.7545f), 200.5987f, "weapon_pistol"),
				new Ent("g_m_y_korlieut_01", new Vector3(725.311f, 134.275f, 79.956f), 314.591f, "weapon_pumpshotgun"),
				new Ent("g_m_y_korlieut_01", new Vector3(678.279f, 135.764f, 79.755f), 237.588f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(698.859f, 128.144f, 79.755f), 260.987f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(700.107f, 127.672f, 79.755f), 66.187f, "weapon_pistol"),
				new Ent("g_m_y_korlieut_01", new Vector3(737.007f, 133.43f, 79.719f), 237.987f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(735.73f, 131.406f, 79.713f), 237.987f, "weapon_pumpshotgun"),
				new Ent("g_m_y_korlieut_01", new Vector3(745.7325f, 133.696f, 81.3562f), 198.5998f, "weapon_pistol", 1, 7)
			},
			Props = new Ent[15]
			{
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(700.9448f, 142.7621f, 79.7545f), new Vector3(0f, 0f, 161.9999f)),
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(712.5613f, 162.3301f, 79.7545f), new Vector3(0f, 0f, -134.2001f)),
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(727.766f, 124.2382f, 79.7545f), new Vector3(0f, 0f, 9.5999f)),
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(711.0844f, 119.6187f, 79.7545f), new Vector3(0f, 0f, -110.8003f)),
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(714.5353f, 104.3618f, 79.7545f), new Vector3(0f, 0f, 146.7994f)),
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(684.9202f, 91.3789f, 79.7545f), new Vector3(0f, 0f, 91.5993f)),
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(656.155f, 101.2019f, 79.7502f), new Vector3(0f, 0f, 88.9489f)),
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(652.7936f, 112.6526f, 79.7545f), new Vector3(0f, 0f, -21.4512f)),
				new Ent("prop_box_wood02a_mws", new Vector3(722.2067f, 152.4068f, 79.7544f), new Vector3(0f, 0f, 60.5976f)),
				new Ent("prop_box_wood04a", new Vector3(713.231f, 140.439f, 79.757f), new Vector3(0f, 0f, -121.208f)),
				new Ent("prop_box_wood04a", new Vector3(711.491f, 156.242f, 79.757f), new Vector3(0f, 0f, -148.408f)),
				new Ent("prop_box_wood04a", new Vector3(701.168f, 129.253f, 79.757f), new Vector3(0f, 0f, 147.392f)),
				new Ent("prop_box_wood04a", new Vector3(699.114f, 130.098f, 79.757f), new Vector3(0f, 0f, 165.592f)),
				new Ent("prop_box_wood04a", new Vector3(691.604f, 113.139f, 79.757f), new Vector3(0f, 0f, 160.792f)),
				new Ent("prop_box_wood04a", new Vector3(666.379f, 108.889f, 79.757f), new Vector3(0f, 0f, -85.813f))
			},
			Supplies = new Vector3[0]
		},
		new Place
		{
			Variant = 6,
			Loc = 20,
			Vehicles = new Ent[5]
			{
				new Ent("buzzard", new Vector3(584.328f, -1616.49f, 25.227f), 165.998f),
				new Ent("mule2", new Vector3(542.8742f, -1652.6595f, 27.6157f), 215.1999f),
				new Ent("insurgent", new Vector3(588.992f, -1590.701f, 25.985f), 68.2f),
				new Ent("buzzard", new Vector3(327.6934f, -1643.4486f, 97.496f), 279.3998f),
				new Ent("buzzard", new Vector3(344.0245f, -1419.6344f, 75.1742f), 229.5996f)
			},
			Peds = new Ent[18]
			{
				new Ent("g_m_y_korlieut_01", new Vector3(559.816f, -1591.155f, 27.16f), 58.397f, "weapon_pumpshotgun"),
				new Ent("g_m_y_korlieut_01", new Vector3(558.653f, -1603.556f, 26.895f), 96.397f, "weapon_pistol"),
				new Ent("g_m_y_korlieut_01", new Vector3(557.065f, -1603.889f, 26.95f), 283.397f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(553.521f, -1610.721f, 27.146f), 344.796f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(540.459f, -1602.461f, 27.811f), 299.796f, "weapon_pistol"),
				new Ent("g_m_y_korlieut_01", new Vector3(576.181f, -1630.786f, 24.965f), 214.6f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(582.608f, -1617.143f, 25.299f), 100.599f, "weapon_pistol"),
				new Ent("g_m_y_korlieut_01", new Vector3(572.428f, -1627.065f, 25.551f), 186.995f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(572.38f, -1628.896f, 25.444f), 8.795f, "weapon_pistol"),
				new Ent("g_m_y_korlieut_01", new Vector3(552.729f, -1640.925f, 27.153f), 143.594f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(569.857f, -1616.826f, 26.377f), 271.998f, "weapon_pumpshotgun"),
				new Ent("g_m_y_korlieut_01", new Vector3(558.808f, -1618.421f, 27.032f), 321.999f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(545.645f, -1638.318f, 27.351f), 227.798f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(589.85f, -1590.752f, 28.632f), 68.2f, "weapon_pistol", 2, 7),
				new Ent("g_m_y_korlieut_01", new Vector3(530.7377f, -1599.929f, 28.0535f), 98.799f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(549.458f, -1619.284f, 33.331f), 318.997f, "weapon_sniperrifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(552.204f, -1593.27f, 35.592f), 189.797f, "weapon_sniperrifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(568.4103f, -1590.3632f, 26.9468f), 317.1998f, "weapon_pistol")
			},
			Props = new Ent[15]
			{
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(567.8745f, -1578.535f, 27.2617f), new Vector3(-1.3052f, 5.2883f, -39.5398f)),
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(558.6978f, -1589.4762f, 27.2293f), new Vector3(0f, 0f, 139.3995f)),
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(582.1529f, -1605.9796f, 25.8511f), new Vector3(-3.1368f, 2.8359f, -86.823f)),
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(573.3203f, -1616.7488f, 26.7054f), new Vector3(0f, 0f, 167.4993f)),
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(577.1542f, -1632.3912f, 25.0018f), new Vector3(0f, 0f, -40.7009f)),
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(551.7762f, -1642.4159f, 27.1529f), new Vector3(0f, 0f, 67.499f)),
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(554.5617f, -1608.8536f, 27.079f), new Vector3(0f, 0f, 67.499f)),
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(544.2536f, -1599.9443f, 27.6772f), new Vector3(0f, 0f, 51.2989f)),
				new Ent("prop_box_wood02a_mws", new Vector3(556.339f, -1625.454f, 27.38f), new Vector3(0f, 0f, 50.598f)),
				new Ent("prop_box_wood04a", new Vector3(569.7427f, -1588.0918f, 26.8006f), new Vector3(0f, 0f, -63.0001f)),
				new Ent("prop_box_wood04a", new Vector3(574.354f, -1625.075f, 25.493f), new Vector3(-1.934f, 5.661f, -58.105f)),
				new Ent("prop_box_wood04a", new Vector3(560.159f, -1602.107f, 26.9074f), new Vector3(0f, 0f, -67.0005f)),
				new Ent("prop_box_wood04a", new Vector3(571.6456f, -1598.8529f, 26.4697f), new Vector3(-0.9344f, 4.4677f, -20.7638f)),
				new Ent("prop_box_wood04a", new Vector3(571.3797f, -1630.8085f, 25.4298f), new Vector3(-1.2657f, -6.4403f, 160.7275f)),
				new Ent("prop_box_wood04a", new Vector3(529.6761f, -1600.2269f, 28.0733f), new Vector3(0f, 0f, -76.8006f))
			},
			Supplies = new Vector3[0]
		},
		new Place
		{
			Variant = 6,
			Loc = 21,
			Vehicles = new Ent[5]
			{
				new Ent("buzzard", new Vector3(-772.4422f, -2824.734f, 12.9444f), 292.9998f),
				new Ent("mule2", new Vector3(-792.1227f, -2764.589f, 12.9442f), 16.8f),
				new Ent("insurgent", new Vector3(-791.3665f, -2739.975f, 12.9441f), 179.5992f),
				new Ent("buzzard", new Vector3(-726.6338f, -2272.244f, 87.744f), 174.9998f),
				new Ent("buzzard", new Vector3(-1143.3446f, -3437.1487f, 36.8101f), 330.3996f)
			},
			Peds = new Ent[18]
			{
				new Ent("g_m_y_korlieut_01", new Vector3(-787.8158f, -2771.8623f, 12.944f), 256.9992f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(-819.139f, -2772.858f, 12.944f), 57.598f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(-811.88f, -2787.212f, 12.947f), 6.998f, "weapon_pistol"),
				new Ent("g_m_y_korlieut_01", new Vector3(-825.919f, -2791.046f, 12.95f), 301.998f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(-803.715f, -2801.472f, 12.948f), 60.997f, "weapon_pistol"),
				new Ent("g_m_y_korlieut_01", new Vector3(-785.875f, -2803.58f, 12.945f), 333.997f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(-793.571f, -2797.985f, 12.946f), 81.396f, "weapon_pistol"),
				new Ent("g_m_y_korlieut_01", new Vector3(-795.179f, -2797.853f, 12.947f), 262.995f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(-807.462f, -2769.286f, 12.944f), 201.795f, "weapon_pistol"),
				new Ent("g_m_y_korlieut_01", new Vector3(-806.573f, -2770.817f, 12.944f), 28.995f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(-815.079f, -2796.586f, 12.95f), 114.795f, "weapon_pistol"),
				new Ent("g_m_y_korlieut_01", new Vector3(-816.354f, -2797.205f, 12.95f), 289.994f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(-824.002f, -2802.61f, 12.951f), 157.598f, "weapon_pumpshotgun"),
				new Ent("g_m_y_korlieut_01", new Vector3(-793.626f, -2820.793f, 12.945f), 157.598f, "weapon_carbinerifle"),
				new Ent("g_m_y_korlieut_01", new Vector3(-790.9864f, -2739.3682f, 15.5974f), 179.5992f, "weapon_pistol", 2, 7),
				new Ent("g_m_y_korlieut_01", new Vector3(-797.2537f, -2740.6182f, 12.9355f), 49.9989f, "weapon_pistol"),
				new Ent("g_m_y_korlieut_01", new Vector3(-774.0955f, -2821.8582f, 12.9445f), 43.1988f, "weapon_pumpshotgun"),
				new Ent("g_m_y_korlieut_01", new Vector3(-798.0082f, -2812.9272f, 12.9464f), 169.7985f, "weapon_carbinerifle")
			},
			Props = new Ent[11]
			{
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(-798.445f, -2814.233f, 12.946f), new Vector3(0f, 0f, -120.002f)),
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(-784f, -2800.441f, 12.945f), new Vector3(0f, 0f, -176.402f)),
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(-804.568f, -2800.193f, 12.948f), new Vector3(0f, 0f, -30.602f)),
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(-796.758f, -2778.544f, 12.944f), new Vector3(0f, 0f, 59.398f)),
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(-811.622f, -2784.09f, 12.946f), new Vector3(0f, 0f, -15.202f)),
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(-820.432f, -2771.655f, 12.944f), new Vector3(0f, 0f, -30.802f)),
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(-824.441f, -2790.063f, 12.95f), new Vector3(0f, 0f, -121.802f)),
				new Ent("gr_prop_gr_cratespile_01a", new Vector3(-772.022f, -2819.798f, 12.944f), new Vector3(0f, 0f, -87.803f)),
				new Ent("prop_box_wood02a_mws", new Vector3(-806.2302f, -2750.3616f, 12.9443f), new Vector3(0f, 0f, 150.9997f)),
				new Ent("prop_box_wood04a", new Vector3(-798.5701f, -2739.8503f, 12.9358f), new Vector3(0f, 0f, 49.9989f)),
				new Ent("prop_box_wood04a", new Vector3(-774.9175f, -2820.6208f, 12.9471f), new Vector3(0f, 0f, 43.1988f))
			},
			Supplies = new Vector3[0]
		},
		new Place
		{
			Variant = 7,
			Loc = 22,
			Vehicles = new Ent[5]
			{
				new Ent("insurgent", new Vector3(-182.3781f, 2252.2532f, 116.8835f), 6.3894f),
				new Ent("insurgent", new Vector3(-182.3928f, 2218.089f, 119.713f), 354.3894f),
				new Ent("valkyrie", new Vector3(-182.1907f, 2253.0505f, 160.7196f), 7.8f),
				new Ent("bulldozer", new Vector3(-251.357f, 2597.6467f, 61.8377f), 289.1895f),
				new Ent("insurgent", new Vector3(-181.2474f, 2230.0059f, 118.8635f), 354.3894f)
			},
			Peds = new Ent[12]
			{
				new Ent("s_m_m_chemsec_01", new Vector3(-183.22f, 2253.9434f, 118.5031f), 6.3894f, null, 0, -1),
				new Ent("s_m_m_chemsec_01", new Vector3(-182.1763f, 2253.9614f, 118.5844f), 6.3894f, null, 0, 7),
				new Ent("s_m_m_chemsec_01", new Vector3(-181.7587f, 2243.1826f, 119.8096f), 6.3894f, null, -2, -1),
				new Ent("s_m_m_chemsec_01", new Vector3(-180.9384f, 2243.16f, 119.9748f), 6.3894f, null, -2, 0),
				new Ent("s_m_m_chemsec_01", new Vector3(-181.7184f, 2231.325f, 121.0769f), 6.3894f, null, -2, -1),
				new Ent("s_m_m_chemsec_01", new Vector3(-180.7298f, 2231.0725f, 121.2245f), 6.3894f, null, -2, 0),
				new Ent("s_m_m_chemsec_01", new Vector3(-182.8507f, 2218.9624f, 122.0052f), 6.3894f, null, 1, -1),
				new Ent("s_m_m_chemsec_01", new Vector3(-182.1839f, 2218.7532f, 122.0747f), 6.3894f, null, 1, 7),
				new Ent("s_m_m_chemsec_01", new Vector3(-183.5577f, 2255.9924f, 162.8219f), 6.3894f, null, 2, -1),
				new Ent("s_m_m_chemsec_01", new Vector3(-183.5577f, 2255.9924f, 162.8219f), 6.3894f, null, 2, 0),
				new Ent("s_m_m_chemsec_01", new Vector3(-183.5577f, 2255.9924f, 162.8219f), 6.3894f, null, 2, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(-183.5577f, 2255.9924f, 162.8219f), 6.3894f, null, 2, 2)
			},
			Props = new Ent[10]
			{
				new Ent("prop_barrier_work04a", new Vector3(-252.1433f, 2617.1895f, 62.0194f), new Vector3(0f, 0f, -146.6015f)),
				new Ent("prop_barrier_work04a", new Vector3(-260.5254f, 2610.1326f, 61.9519f), new Vector3(0f, 0f, -144.8014f)),
				new Ent("prop_barrier_work04a", new Vector3(-206.6044f, 2580.8418f, 62.9474f), new Vector3(0f, -5.1003f, 51.3987f)),
				new Ent("prop_barrier_work04a", new Vector3(-213.2646f, 2572.6995f, 63.1739f), new Vector3(0f, 0f, 43.7989f)),
				new Ent("prop_woodpile_01c", new Vector3(-235.6554f, 2589.2607f, 61.689f), new Vector3(4.5517f, -3.9916f, 42.7501f)),
				new Ent("prop_conc_blocks01a", new Vector3(-246.047f, 2609.8428f, 62.193f), new Vector3(8.1997f, 0.5111f, -39.6392f)),
				new Ent("prop_conc_blocks01a", new Vector3(-232.8712f, 2586.8179f, 61.5278f), new Vector3(4.2723f, -0.2709f, -32.393f)),
				new Ent("prop_woodpile_01c", new Vector3(-225.8776f, 2595.3193f, 61.4684f), new Vector3(0.5789f, 7.5527f, 60.7542f)),
				new Ent("prop_portacabin01", new Vector3(-257.6542f, 2604.5662f, 62.0952f), new Vector3(-0.4f, 0f, 133.7915f)),
				new Ent("prop_worklight_03b", new Vector3(-251.3264f, 2615.863f, 62.2797f), new Vector3(1.2094f, -3.6701f, 5.8295f))
			},
			Supplies = new Vector3[2]
			{
				new Vector3(-180.9886f, 2241.6138f, 117.9223f),
				new Vector3(-181.2474f, 2230.0059f, 118.8635f)
			}
		},
		new Place
		{
			Variant = 7,
			Loc = 23,
			Vehicles = new Ent[0],
			Peds = new Ent[12]
			{
				new Ent("s_m_m_chemsec_01", new Vector3(293.1486f, -2938.633f, 7.4762f), 23.5988f, null, 0, -1),
				new Ent("s_m_m_chemsec_01", new Vector3(293.428f, -2938.625f, 7.4746f), 23.5988f, null, 0, 7),
				new Ent("s_m_m_chemsec_01", new Vector3(293.9765f, -2951.7217f, 7.4313f), 23.5988f, null, -2, -1),
				new Ent("s_m_m_chemsec_01", new Vector3(293.9765f, -2951.7217f, 7.4313f), 23.5988f, null, -2, 0),
				new Ent("s_m_m_chemsec_01", new Vector3(293.6797f, -2965.783f, 7.4191f), 23.5988f, null, -2, -1),
				new Ent("s_m_m_chemsec_01", new Vector3(293.6797f, -2965.783f, 7.4191f), 23.5988f, null, -2, 0),
				new Ent("s_m_m_chemsec_01", new Vector3(293.6363f, -2977.9812f, 7.5192f), 23.5988f, null, 1, -1),
				new Ent("s_m_m_chemsec_01", new Vector3(293.6363f, -2977.9812f, 7.5192f), 23.5988f, null, 1, 7),
				new Ent("s_m_m_chemsec_01", new Vector3(293.2331f, -2964.4404f, 59.1221f), 23.5988f, null, 2, -1),
				new Ent("s_m_m_chemsec_01", new Vector3(293.2331f, -2964.4404f, 59.1221f), 23.5988f, null, 2, 0),
				new Ent("s_m_m_chemsec_01", new Vector3(293.2331f, -2964.4404f, 59.1221f), 23.5988f, null, 2, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(293.2331f, -2964.4404f, 59.1221f), 23.5988f, null, 2, 2)
			},
			Props = new Ent[7]
			{
				new Ent("prop_barier_conc_05c", new Vector3(246.1104f, -2659.858f, 5.0575f), new Vector3(0f, 0f, -54.8008f)),
				new Ent("prop_barier_conc_05c", new Vector3(249.1237f, -2664.4387f, 5.081f), new Vector3(0f, 0f, -57.201f)),
				new Ent("prop_barier_conc_05c", new Vector3(251.7242f, -2668.9688f, 5.0575f), new Vector3(0f, 0f, -61.8011f)),
				new Ent("prop_barier_conc_05c", new Vector3(253.915f, -2673.195f, 5.0575f), new Vector3(0f, 0f, -61.8011f)),
				new Ent("prop_barier_conc_05c", new Vector3(256.109f, -2677.7563f, 5.0577f), new Vector3(0f, 0f, -66.0013f)),
				new Ent("prop_barier_conc_05c", new Vector3(257.9245f, -2682.2993f, 5.0577f), new Vector3(0f, 0f, -69.6018f)),
				new Ent("prop_barier_conc_05c", new Vector3(259.8103f, -2687.6472f, 5.0577f), new Vector3(0f, 0f, -73.2015f))
			},
			Supplies = new Vector3[2]
			{
				new Vector3(294.3323f, -2952.1008f, 4.9416f),
				new Vector3(294.2102f, -2965.807f, 4.9297f)
			}
		},
		new Place
		{
			Variant = 7,
			Loc = 24,
			Vehicles = new Ent[0],
			Peds = new Ent[12]
			{
				new Ent("s_m_m_chemsec_01", new Vector3(-817.2792f, 2876.1042f, 25.3405f), 294.9999f, null, 0, -1),
				new Ent("s_m_m_chemsec_01", new Vector3(-816.9985f, 2874.5994f, 25.4707f), 294.9999f, null, 0, 7),
				new Ent("s_m_m_chemsec_01", new Vector3(-831.8224f, 2869.4534f, 25.4536f), 289.3999f, null, -2, -1),
				new Ent("s_m_m_chemsec_01", new Vector3(-831.5239f, 2868.1238f, 25.5901f), 289.3999f, null, -2, 0),
				new Ent("s_m_m_chemsec_01", new Vector3(-846.3517f, 2863.658f, 25.2865f), 285.7997f, null, -2, -1),
				new Ent("s_m_m_chemsec_01", new Vector3(-846.2443f, 2862.7668f, 25.3731f), 285.7997f, null, -2, 0),
				new Ent("s_m_m_chemsec_01", new Vector3(-862.4904f, 2859.4653f, 24.6011f), 280.3996f, null, 1, -1),
				new Ent("s_m_m_chemsec_01", new Vector3(-862.9438f, 2858.143f, 24.565f), 280.3996f, null, 1, 7),
				new Ent("s_m_m_chemsec_01", new Vector3(-850.9875f, 2868.0388f, 68.9874f), 287.7985f, null, 2, -1),
				new Ent("s_m_m_chemsec_01", new Vector3(-850.9875f, 2868.0388f, 68.9874f), 287.7985f, null, 2, 0),
				new Ent("s_m_m_chemsec_01", new Vector3(-850.9875f, 2868.0388f, 68.9874f), 287.7985f, null, 2, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(-850.9875f, 2868.0388f, 68.9874f), 287.7985f, null, 2, 2)
			},
			Props = new Ent[6]
			{
				new Ent("prop_conc_blocks01a", new Vector3(-369.595f, 2951.506f, 23.872f), new Vector3(0f, 0f, -101.202f)),
				new Ent("prop_woodpile_01c", new Vector3(-362.529f, 2950.231f, 24.174f), new Vector3(0f, 0f, -12.401f)),
				new Ent("prop_woodpile_01c", new Vector3(-366.726f, 2959.798f, 23.878f), new Vector3(0f, 0f, 78.598f)),
				new Ent("prop_conc_blocks01a", new Vector3(-367.697f, 2949.439f, 24.009f), new Vector3(4.269f, -1.92f, -129.73f)),
				new Ent("prop_conc_blocks01a", new Vector3(-359.003f, 2959.512f, 24.277f), new Vector3(-3.52f, -1.083f, 96.764f)),
				new Ent("prop_woodpile_01c", new Vector3(-456.137f, 2975.215f, 24.034f), new Vector3(-3.905f, 6.286f, -101.388f))
			},
			Supplies = new Vector3[2]
			{
				new Vector3(-833.0451f, 2868.319f, 23.4356f),
				new Vector3(-847.7075f, 2862.819f, 23.2449f)
			}
		},
		new Place
		{
			Variant = 8,
			Loc = 25,
			Vehicles = new Ent[5]
			{
				new Ent("barracks", new Vector3(-2138.415f, 3276.599f, 31.81f), 237.998f),
				new Ent("barracks", new Vector3(-2130.783f, 3259.2764f, 31.8103f), 150.1994f),
				new Ent("flatbed", new Vector3(-2410.81f, 3332.999f, 31.829f), 240.6f),
				new Ent("flatbed", new Vector3(-2417.0535f, 3321.9238f, 31.8292f), 240.6f),
				new Ent("rhino", new Vector3(-2420.0422f, 3276.3828f, 31.8301f), 327.9595f)
			},
			Peds = new Ent[16]
			{
				new Ent("s_m_y_marine_03", new Vector3(-2135.507f, 3281.173f, 31.81f), 294.397f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-2134.123f, 3281.584f, 31.81f), 122.796f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-2125.0486f, 3260.5042f, 31.8103f), 327.3987f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-2124.0837f, 3261.7036f, 31.8103f), 130.599f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-2134.168f, 3274.035f, 31.81f), 58.995f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-2124.813f, 3275.468f, 31.81f), 250.995f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-2122.654f, 3274.293f, 31.81f), 65.395f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-2122.106f, 3275.345f, 31.81f), 65.395f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-2123.218f, 3273.202f, 31.81f), 65.395f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-2132.843f, 3286.473f, 37.733f), 154.994f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-2135.31f, 3289.63f, 37.733f), 79.394f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-2136.54f, 3289.885f, 37.733f), 254.993f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-2143.818f, 3295.688f, 37.733f), 311.193f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-2149.374f, 3295.498f, 37.733f), 156.393f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-2149.882f, 3294.195f, 37.733f), 335.792f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-2420.0422f, 3276.3828f, 31.8301f), 327.9595f, "weapon_combatmg", 4)
			},
			Props = new Ent[6]
			{
				new Ent("prop_air_cargo_04a", new Vector3(-2121.0508f, 3280.5095f, 31.8141f), new Vector3(0f, 0f, -136.6007f)),
				new Ent("prop_air_cargo_04a", new Vector3(-2131.933f, 3278.87f, 31.8f), new Vector3(0f, 0f, -72.001f)),
				new Ent("prop_air_cargo_04a", new Vector3(-2126.269f, 3257.017f, 31.8141f), new Vector3(0f, 0f, 90.1992f)),
				new Ent("prop_generator_03b", new Vector3(-2131.838f, 3290.3042f, 37.7919f), new Vector3(0f, 0f, 69.7985f)),
				new Ent("prop_generator_03b", new Vector3(-2132.7744f, 3288.0786f, 31.8696f), new Vector3(0f, 0f, -162.8015f)),
				new Ent("prop_generator_03b", new Vector3(-2115.5984f, 3271.8567f, 31.8696f), new Vector3(0f, 0f, 104.9984f))
			},
			Supplies = new Vector3[2]
			{
				new Vector3(-2142.467f, 3296.38f, 37.932f),
				new Vector3(-2151.06f, 3297.121f, 37.932f)
			}
		},
		new Place
		{
			Variant = 8,
			Loc = 26,
			Vehicles = new Ent[5]
			{
				new Ent("barracks", new Vector3(-1516.7898f, -2714.918f, 12.9445f), 257.399f),
				new Ent("barracks", new Vector3(-1513.8593f, -2701.1045f, 12.945f), 130.9984f),
				new Ent("flatbed", new Vector3(-1248.376f, -2801.542f, 12.951f), 91.598f),
				new Ent("flatbed", new Vector3(-1253.109f, -2809.225f, 12.95f), 241.598f),
				new Ent("cargoplane", new Vector3(-1472.624f, -2728.83f, 12.82f), 236.0454f)
			},
			Peds = new Ent[15]
			{
				new Ent("s_m_y_marine_03", new Vector3(-1512.1821f, -2708.705f, 12.9449f), 186.1982f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1510.6881f, -2711.6497f, 12.9445f), -0.4021f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1512.4489f, -2711.5093f, 12.9445f), -0.4021f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1514.5665f, -2711.0474f, 12.9445f), 349.7977f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1508.636f, -2717.8118f, 12.9446f), 129.3951f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1509.4392f, -2718.7827f, 12.9446f), 312.9955f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1503.3936f, -2704.5647f, 12.9831f), 220.3942f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1502.2365f, -2705.7683f, 12.9449f), 40.5941f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1517.8474f, -2704.2449f, 12.945f), 313.7971f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1521.0261f, -2710.2979f, 12.945f), 295.9965f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1506.8541f, -2709.631f, 12.9445f), 250.6773f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1512.1278f, -2697.19f, 12.9449f), 364.9932f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1473.016f, -2729.835f, 15.433f), 70.0646f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1463.9414f, -2733.949f, 15.4361f), 155.3853f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1453.1593f, -2738.713f, 15.4394f), 52.9706f, "weapon_combatmg")
			},
			Props = new Ent[7]
			{
				new Ent("prop_air_cargo_04a", new Vector3(-1518.8928f, -2709.2788f, 12.9488f), new Vector3(0f, 0f, -163.2032f)),
				new Ent("prop_air_cargo_04a", new Vector3(-1509.2709f, -2704.605f, 12.9349f), new Vector3(0f, 0f, 147.1987f)),
				new Ent("prop_air_cargo_04a", new Vector3(-1506.4739f, -2713.2834f, 12.9345f), new Vector3(0f, 0f, 91.7993f)),
				new Ent("prop_generator_03b", new Vector3(-1525.0839f, -2712.41f, 13.0043f), new Vector3(0f, 0f, -73.6052f)),
				new Ent("prop_generator_03b", new Vector3(-1505.358f, -2699.5515f, 13.0043f), new Vector3(0f, 0f, 150.1944f)),
				new Ent("prop_generator_03b", new Vector3(-1505.919f, -2718.4487f, 13.0039f), new Vector3(0f, 0f, 21.595f)),
				new Ent("prop_air_cargo_04a", new Vector3(-1475.4823f, -2728.4912f, 15.308f), new Vector3(0f, 0f, -29.2002f))
			},
			Supplies = new Vector3[2]
			{
				new Vector3(-1465.1632f, -2736.0083f, 15.617f),
				new Vector3(-1467.7538f, -2729.8518f, 15.617f)
			}
		},
		new Place
		{
			Variant = 9,
			Loc = 27,
			Vehicles = new Ent[2]
			{
				new Ent("tiptruck", new Vector3(3613.5874f, 3740.4453f, 27.6901f), 327.8f),
				new Ent("tiptruck", new Vector3(3619.3596f, 3734.7402f, 27.6901f), 327.8f)
			},
			Peds = new Ent[25]
			{
				new Ent("s_m_m_chemsec_01", new Vector3(3608.367f, 3740.636f, 27.69f), 42.325f, "weapon_pistol", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3609.309f, 3729.363f, 28.689f), 76.525f, "weapon_pistol", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3608.052f, 3729.905f, 28.689f), 251.525f, "weapon_carbinerifle", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3612.333f, 3721.792f, 28.689f), 329.724f, "weapon_carbinerifle", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3601.865f, 3707.109f, 28.689f), 327.8f, "weapon_pistol", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3593.989f, 3707.176f, 28.689f), 343.799f, "weapon_carbinerifle", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3600.257f, 3717.563f, 28.689f), 149.599f, "weapon_carbinerifle", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3590.494f, 3718.845f, 28.689f), 88.999f, "weapon_pistol", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3601.757f, 3728.018f, 28.689f), 250.998f, "weapon_carbinerifle", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3597.264f, 3690.727f, 27.821f), 337.998f, "weapon_pistol", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3593.163f, 3695.628f, 27.821f), 224.598f, "weapon_pistol", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3593.065f, 3679.2f, 26.62f), 325.797f, "weapon_carbinerifle", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3589.853f, 3686.678f, 26.621f), 238.797f, "weapon_carbinerifle", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3567.274f, 3702.701f, 27.122f), 177.52f, "weapon_pistol", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3564.149f, 3683.902f, 27.122f), 325.797f, "weapon_carbinerifle", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3558.369f, 3666.79f, 27.122f), 35.997f, "weapon_carbinerifle", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3559.555f, 3674.528f, 27.122f), 170.52f, "weapon_pistol", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3553.929f, 3672.685f, 27.122f), 336.591f, "weapon_pistol", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3562.859f, 3678.822f, 27.122f), 86.392f, "weapon_carbinerifle", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3558.751f, 3669.112f, 27.122f), 160.592f, "weapon_pistol", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3588.674f, 3707.51f, 28.658f), 317.189f, "weapon_carbinerifle", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3603.511f, 3688.738f, 27.821f), 40.788f, "weapon_carbinerifle", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3581.609f, 3693.929f, 26.122f), 247.588f, "weapon_pistol", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3575.9895f, 3690.1194f, 26.1218f), 267.3879f, "weapon_pistol", -1, 1),
				new Ent("s_m_m_chemsec_01", new Vector3(3555.384f, 3679.17f, 27.122f), 328.987f, "weapon_carbinerifle", -1, 1)
			},
			Props = new Ent[9]
			{
				new Ent("hei_prop_heist_apecrate", new Vector3(3601.182f, 3689.438f, 27.821f), new Vector3(0f, 0f, 145.922f)),
				new Ent("hei_prop_heist_apecrate", new Vector3(3591.681f, 3685.923f, 26.621f), new Vector3(0f, 0f, -34.879f)),
				new Ent("hei_prop_heist_apecrate", new Vector3(3593.759f, 3680.483f, 26.618f), new Vector3(0f, 0f, -124.879f)),
				new Ent("hei_prop_heist_apecrate", new Vector3(3568.87f, 3698.981f, 27.121f), new Vector3(0f, 0f, -10.079f)),
				new Ent("prop_sec_gate_01d", new Vector3(3554.451f, 3665.064f, 27.727f), new Vector3(-0.1f, 179.699f, -10.231f)),
				new Ent("hei_prop_heist_apecrate", new Vector3(3554.141f, 3674.731f, 27.122f), new Vector3(0f, 0f, 80.787f)),
				new Ent("prop_mb_crate_01b", new Vector3(3552.7383f, 3666.0432f, 27.1219f), new Vector3(0f, 0f, -10.2039f)),
				new Ent("prop_mb_cargo_04a", new Vector3(3554.348f, 3665.8696f, 27.1219f), new Vector3(0f, 0f, -9.4039f)),
				new Ent("hei_prop_hei_securitypanel", new Vector3(3624.5999f, 3749.4536f, 29.0096f), new Vector3(0.0029f, 0f, 145.0748f))
			},
			Supplies = new Vector3[8]
			{
				new Vector3(3560.6128f, 3672.8816f, 28.141f),
				new Vector3(3555.0479f, 3666.6204f, 27.385f),
				new Vector3(3561.1604f, 3676.1936f, 27.3862f),
				new Vector3(3553.0098f, 3667.7656f, 27.7254f),
				new Vector3(3560.726f, 3673.7373f, 28.1472f),
				new Vector3(3554.0247f, 3666.7864f, 27.3827f),
				new Vector3(3562.3853f, 3676.0554f, 27.3693f),
				new Vector3(3554.5032f, 3666.7388f, 27.3745f)
			}
		},
		new Place
		{
			Variant = 9,
			Loc = 28,
			Vehicles = new Ent[2]
			{
				new Ent("buzzard", new Vector3(476.112f, -3283.101f, 5.069f), 193.2f),
				new Ent("buzzard", new Vector3(489.525f, -3294.677f, 5.069f), 114f)
			},
			Peds = new Ent[25]
			{
				new Ent("s_m_y_blackops_02", new Vector3(569.364f, -3126.467f, 17.769f), 181.799f, "weapon_carbinerifle", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(574.011f, -3124.403f, 17.769f), 88.799f, "weapon_pistol", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(568.983f, -3123.019f, 17.769f), 64.998f, "weapon_pistol", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(567.67f, -3122.643f, 17.769f), 258.798f, "weapon_carbinerifle", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(484.7503f, -3285.6643f, 5.0693f), 236.1993f, "weapon_pistol", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(578.195f, -3113.175f, 5.069f), 246.798f, "weapon_pistol", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(579.709f, -3113.993f, 5.069f), 61.798f, "weapon_carbinerifle", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(598.232f, -3126.937f, 5.069f), 204.397f, "weapon_carbinerifle", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(550.595f, -3125.749f, 5.07f), 114.193f, "weapon_pistol", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(549.389f, -3126.862f, 5.07f), 308.393f, "weapon_carbinerifle", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(567.969f, -3123.61f, 5.069f), 354.594f, "weapon_carbinerifle", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(567.923f, -3122.292f, 5.069f), 183.593f, "weapon_pistol", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(551f, -3131.396f, 16.36f), 209.192f, "weapon_carbinerifle", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(550.899f, -3118.196f, 17.714f), 90.797f, "weapon_pistol", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(506.627f, -3131.165f, 5.07f), 18.396f, "weapon_carbinerifle", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(506.232f, -3129.495f, 5.07f), 198.595f, "weapon_pistol", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(485.314f, -3114.008f, 5.294f), 300.198f, "weapon_pistol", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(540.964f, -3119.383f, 7.566f), 187.195f, "weapon_pistol", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(587.57f, -3117.874f, 17.715f), 270.997f, "weapon_pistol", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(578.176f, -3128.132f, 5.069f), 187.197f, "weapon_pistol", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(591.204f, -3122.441f, 10.851f), 104.196f, "weapon_carbinerifle", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(582.549f, -3131.352f, 16.371f), 187.195f, "weapon_carbinerifle", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(577.741f, -3118.397f, 17.769f), 44.995f, "weapon_carbinerifle", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(576.799f, -3117.288f, 17.769f), 222.594f, "weapon_pistol", -1, 1),
				new Ent("s_m_y_blackops_02", new Vector3(486.1302f, -3286.2327f, 5.0693f), 62.7993f, "weapon_carbinerifle", -1, 1)
			},
			Props = new Ent[10]
			{
				new Ent("prop_box_wood04a", new Vector3(598.769f, -3128.055f, 5.072f), new Vector3(0f, 0f, 11.2f)),
				new Ent("prop_box_wood04a", new Vector3(579.31f, -3116.02f, 5.072f), new Vector3(0f, 0f, -13.409f)),
				new Ent("prop_box_wood04a", new Vector3(565.833f, -3122.458f, 5.072f), new Vector3(0f, 0f, -105.41f)),
				new Ent("prop_box_wood04a", new Vector3(547.403f, -3125.716f, 5.072f), new Vector3(0f, 0f, -104.21f)),
				new Ent("prop_mb_crate_01b", new Vector3(574.32f, -3127.132f, 17.769f), new Vector3(0f, 0f, 0f)),
				new Ent("prop_mb_crate_01b", new Vector3(566.894f, -3126.708f, 17.769f), new Vector3(0f, 0f, 89.199f)),
				new Ent("prop_box_wood04a", new Vector3(504.999f, -3130.248f, 5.072f), new Vector3(0f, 0f, 88.395f)),
				new Ent("prop_box_wood04a", new Vector3(485.9197f, -3283.2349f, 5.0719f), new Vector3(0f, 0f, -21f)),
				new Ent("hei_prop_hei_securitypanel", new Vector3(551.987f, -3119.234f, 19.108f), new Vector3(0f, 0f, -90f)),
				new Ent("hei_prop_hei_securitypanel", new Vector3(586.184f, -3119.187f, 19.102f), new Vector3(-0.014f, 0f, 92.802f))
			},
			Supplies = new Vector3[8]
			{
				new Vector3(568.224f, -3127.82f, 18.665f),
				new Vector3(574.342f, -3125.347f, 18.372f),
				new Vector3(567.021f, -3125.74f, 17.983f),
				new Vector3(566.216f, -3125.745f, 17.993f),
				new Vector3(573.063f, -3125.251f, 18.597f),
				new Vector3(562.694f, -3121.733f, 17.973f),
				new Vector3(575.612f, -3121.808f, 18.043f),
				new Vector3(573.166f, -3120.621f, 18.312f)
			}
		},
		new Place
		{
			Variant = 10,
			Loc = 29,
			Vehicles = new Ent[4]
			{
				new Ent("barracks", new Vector3(-1805.958f, 2999.983f, 31.81f), 132.996f),
				new Ent("barracks", new Vector3(-1807.099f, 2968.324f, 31.81f), 207.199f),
				new Ent("cargobob", new Vector3(-1970.2148f, 2919.8093f, 32.0824f), 321.3995f),
				new Ent("cargobob", new Vector3(-1977.987f, 2935.641f, 32.078f), 256.597f)
			},
			Peds = new Ent[15]
			{
				new Ent("s_m_y_marine_03", new Vector3(-1805.54f, 2942.763f, 31.81f), 258.79f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1809.445f, 2957.513f, 31.81f), 25.599f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1810.109f, 2959.164f, 31.81f), 204.999f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1807.735f, 3002.675f, 31.81f), 209.79f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1813.366f, 2998.577f, 31.81f), 26.191f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1971.049f, 2930.595f, 32.077f), 208.194f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1970.234f, 2929.218f, 32.072f), 7.993f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1969.575f, 2930.708f, 32.077f), 157.593f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1812.19f, 2935.322f, 31.81f), 328.193f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1802.813f, 2967.89f, 31.81f), 334.39f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1802.107f, 2969.269f, 31.81f), 163.59f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1795.972f, 2950.451f, 31.81f), 61.391f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1798.437f, 2952.073f, 31.81f), 237.791f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1797.607f, 2953.289f, 31.81f), 237.791f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(-1799.187f, 2950.612f, 31.81f), 258.79f, "weapon_combatmg")
			},
			Props = new Ent[6]
			{
				new Ent("prop_air_cargo_04a", new Vector3(-1799.011f, 2957.293f, 31.8f), new Vector3(0f, 0f, 147.6f)),
				new Ent("prop_air_cargo_04a", new Vector3(-1803.42f, 2972.08f, 31.799f), new Vector3(0f, 0f, 116.999f)),
				new Ent("prop_air_cargo_04a", new Vector3(-1813.431f, 2960.007f, 31.8f), new Vector3(0f, 0f, 165.999f)),
				new Ent("prop_generator_03b", new Vector3(-1963.4644f, 2933.738f, 32.1f), new Vector3(0f, 0f, 58.597f)),
				new Ent("prop_generator_03b", new Vector3(-1794.483f, 2945.456f, 31.869f), new Vector3(0f, 0f, 81.396f)),
				new Ent("prop_generator_03b", new Vector3(-1812.259f, 2947.508f, 31.87f), new Vector3(0f, 0f, -45.605f))
			},
			Supplies = new Vector3[2]
			{
				new Vector3(-1803.298f, 2942.22f, 31.81f),
				new Vector3(-1805.958f, 2999.983f, 31.81f)
			}
		},
		new Place
		{
			Variant = 10,
			Loc = 30,
			Vehicles = new Ent[4]
			{
				new Ent("barracks", new Vector3(52.557f, 6915.155f, 12.315f), 9.4f),
				new Ent("cargobob", new Vector3(31.7733f, 6897.911f, 11.9986f), 65.9999f),
				new Ent("cargobob", new Vector3(29.0068f, 6879.329f, 12.8663f), 19.7999f),
				new Ent("barracks", new Vector3(60.049f, 6898.251f, 12.146f), 42f)
			},
			Peds = new Ent[15]
			{
				new Ent("s_m_y_marine_03", new Vector3(96.276f, 6921.824f, 19.62f), 259.395f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(96.134f, 6920.632f, 19.753f), 270.395f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(101.4727f, 6913.6943f, 19.3405f), 216.7986f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(102.1422f, 6912.5864f, 19.287f), 27.5984f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(108.8419f, 6929.052f, 18.4866f), 115.598f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(127.102f, 6923.805f, 19.93f), 222.595f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(128.993f, 6922.019f, 19.954f), 47.995f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(113.282f, 6922.139f, 19.66f), 263.997f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(114.483f, 6921.911f, 19.758f), 84.598f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(109.2301f, 6918.234f, 19.472f), 76.9983f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(56.822f, 6910.109f, 12.384f), 250.797f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(96.644f, 6923.105f, 19.342f), 234.196f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(57.677f, 6909.168f, 12.393f), 19.796f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(58.196f, 6910.234f, 12.412f), 112.796f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(98.5726f, 6921.2417f, 19.3279f), 77.9969f, "weapon_combatmg")
			},
			Props = new Ent[6]
			{
				new Ent("prop_air_cargo_04a", new Vector3(107.2803f, 6928.221f, 18.4485f), new Vector3(-8.942f, -1.8689f, 21.652f)),
				new Ent("prop_air_cargo_04a", new Vector3(100.8591f, 6910.526f, 19.3815f), new Vector3(6.7829f, 2.7943f, 58.4322f)),
				new Ent("prop_air_cargo_04a", new Vector3(114.59f, 6919.051f, 19.885f), new Vector3(0f, 0f, -75.401f)),
				new Ent("prop_generator_03b", new Vector3(94.0374f, 6916.372f, 20.646f), new Vector3(-10.7309f, 0.7262f, -74.9346f)),
				new Ent("prop_generator_03b", new Vector3(114.5032f, 6927.961f, 19.0803f), new Vector3(6.9241f, 7.1119f, 152.1687f)),
				new Ent("prop_generator_03b", new Vector3(48.204f, 6902.6577f, 12.0217f), new Vector3(0f, 0f, -65.0002f))
			},
			Supplies = new Vector3[2]
			{
				new Vector3(106.933f, 6918.789f, 19.26f),
				new Vector3(52.557f, 6915.155f, 12.315f)
			}
		},
		new Place
		{
			Variant = 10,
			Loc = 31,
			Vehicles = new Ent[4]
			{
				new Ent("barracks", new Vector3(1602.152f, -1718.9832f, 87.1192f), 119.9998f),
				new Ent("barracks", new Vector3(1583.411f, -1720.9f, 87.144f), 365.198f),
				new Ent("cargobob", new Vector3(1582.11f, -1798.441f, 88.738f), 256.4f),
				new Ent("cargobob", new Vector3(1568.321f, -1680.15f, 87.165f), 14.798f)
			},
			Peds = new Ent[15]
			{
				new Ent("s_m_y_marine_03", new Vector3(1598.2783f, -1711.6711f, 87.1285f), 45.9996f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(1589.555f, -1720.409f, 87.092f), 99.999f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(1586.987f, -1720.905f, 87.092f), 280.599f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(1586.91f, -1719.428f, 87.106f), 280.599f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(1587.543f, -1722.303f, 87.079f), 280.599f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(1582.57f, -1732.13f, 86.968f), 271.597f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(1590.098f, -1706.833f, 87.139f), 177.799f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(1590.223f, -1708.434f, 87.138f), 9.998f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(1590.247f, -1736.944f, 87.057f), 328.998f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(1583.637f, -1732.62f, 86.989f), 62.197f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(1598.9636f, -1727.6732f, 86.985f), 130.5991f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(1597.6656f, -1728.5504f, 86.9881f), 308.5986f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(1586.967f, -1785.239f, 87.457f), 150.999f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(1585.652f, -1786.242f, 87.411f), 287.199f, "weapon_combatmg"),
				new Ent("s_m_y_marine_03", new Vector3(1587.091f, -1786.833f, 87.512f), 43.798f, "weapon_combatmg")
			},
			Props = new Ent[6]
			{
				new Ent("prop_air_cargo_04a", new Vector3(1595.8218f, -1726.3436f, 86.974f), new Vector3(0f, 0f, -5.8005f)),
				new Ent("prop_air_cargo_04a", new Vector3(1586.965f, -1707.6f, 87.136f), new Vector3(0f, 0f, -88.602f)),
				new Ent("prop_air_cargo_04a", new Vector3(1583.959f, -1729.186f, 86.936f), new Vector3(0f, 0f, -113.802f)),
				new Ent("prop_generator_03b", new Vector3(1587.464f, -1738.442f, 87.101f), new Vector3(0f, 0f, -9.005f)),
				new Ent("prop_generator_03b", new Vector3(1606.1573f, -1710.5344f, 87.1867f), new Vector3(0f, 0f, 123.798f)),
				new Ent("prop_generator_03b", new Vector3(1574.968f, -1703.279f, 87.212f), new Vector3(0f, 0f, -135.405f))
			},
			Supplies = new Vector3[2]
			{
				new Vector3(1596.8701f, -1709.6968f, 87.1284f),
				new Vector3(1602.152f, -1718.9832f, 87.1192f)
			}
		},
		new Place
		{
			Variant = 11,
			Loc = 32,
			Vehicles = new Ent[2]
			{
				new Ent("slamvan2", new Vector3(878.231f, -3274.344f, 4.9f), 61.399f),
				new Ent("slamvan2", new Vector3(939.141f, -3296.188f, 4.897f), 133.198f)
			},
			Peds = new Ent[12]
			{
				new Ent("g_m_y_lost_01", new Vector3(893.415f, -3285.466f, 5.984f), 78.596f, "weapon_combatmg", -2, 1),
				new Ent("g_m_y_lost_01", new Vector3(941.664f, -3293.785f, 4.898f), 133.198f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(909.424f, -3287.631f, 4.899f), 245.398f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(880.676f, -3286.824f, 4.896f), 87.995f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(897.257f, -3281.819f, 4.9f), 349.998f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(886.177f, -3283.211f, 4.898f), 310.794f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(887.239f, -3282.448f, 4.898f), 119.594f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(897.389f, -3280.856f, 4.9f), 169.397f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(913.146f, -3282.989f, 4.9f), 35.799f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(912.505f, -3282.004f, 4.901f), 221.999f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(881.267f, -3276.025f, 4.899f), 59.999f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(900.007f, -3285.078f, 7.713f), 75.993f, "weapon_combatmg")
			},
			Props = new Ent[8]
			{
				new Ent("prop_woodpile_01c", new Vector3(884.027f, -3280.695f, 4.904f), new Vector3(0f, 0f, -39.602f)),
				new Ent("prop_woodpile_01c", new Vector3(910.95f, -3281.115f, 4.907f), new Vector3(0f, 0f, 0f)),
				new Ent("prop_conc_blocks01a", new Vector3(895.133f, -3280.458f, 4.905f), new Vector3(0f, 0f, -97.002f)),
				new Ent("prop_conc_blocks01a", new Vector3(913.47f, -3290.006f, 4.903f), new Vector3(0f, 0f, 73.799f)),
				new Ent("prop_conc_blocks01a", new Vector3(881.915f, -3272.797f, 4.905f), new Vector3(0f, 0f, -69.802f)),
				new Ent("prop_generator_03b", new Vector3(885.291f, -3287.86f, 4.955f), new Vector3(0f, 0f, -62.401f)),
				new Ent("prop_generator_03b", new Vector3(885.605f, -3273.814f, 4.96f), new Vector3(0f, 0f, -122.201f)),
				new Ent("prop_generator_03b", new Vector3(915.78f, -3280.82f, 4.956f), new Vector3(0f, 0f, 116.398f))
			},
			Supplies = new Vector3[2]
			{
				new Vector3(893.849f, -3285.832f, 4.898f),
				new Vector3(925.4732f, -3297.635f, 4.8962f)
			}
		},
		new Place
		{
			Variant = 11,
			Loc = 33,
			Vehicles = new Ent[2]
			{
				new Ent("slamvan2", new Vector3(-1627.0669f, -808.4405f, 9.1155f), 283.9992f),
				new Ent("slamvan2", new Vector3(-1608.277f, -825.387f, 9.0549f), 212.7965f)
			},
			Peds = new Ent[12]
			{
				new Ent("g_m_y_lost_01", new Vector3(-1599.119f, -848.402f, 10.374f), 85.798f, "weapon_combatmg", -2, 1),
				new Ent("g_m_y_lost_01", new Vector3(-1610.1505f, -822.627f, 9.0547f), 214.7965f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(-1604.302f, -832.133f, 9.077f), 320.197f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(-1628.3392f, -811.2896f, 9.0938f), 93.3962f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(-1592.876f, -844.254f, 8.953f), 115.397f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(-1594.022f, -845.014f, 8.953f), 303.197f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(-1630.4358f, -806.4158f, 9.1682f), 123.9963f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(-1607.4111f, -817.2011f, 9.026f), 266.5983f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(-1605.9503f, -817.6063f, 9.0154f), 77.3979f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(-1587.615f, -833.652f, 8.987f), 173.396f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(-1587.739f, -834.782f, 8.976f), -7.205f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(-1590.925f, -826.778f, 8.968f), 65.998f, "weapon_combatmg")
			},
			Props = new Ent[8]
			{
				new Ent("prop_conc_blocks01a", new Vector3(-1601.8196f, -832.4402f, 9.0702f), new Vector3(0f, 0f, -147.8026f)),
				new Ent("prop_conc_blocks01a", new Vector3(-1589.891f, -833.956f, 9.012f), new Vector3(0f, 0f, 70.796f)),
				new Ent("prop_woodpile_01c", new Vector3(-1608.2118f, -814.64f, 9.0358f), new Vector3(0f, 0f, -59.2015f)),
				new Ent("prop_woodpile_01c", new Vector3(-1592.576f, -841.79f, 8.968f), new Vector3(0f, 0f, -75.402f)),
				new Ent("prop_conc_blocks01a", new Vector3(-1631.9739f, -804.858f, 9.1912f), new Vector3(0f, 0f, 125.7966f)),
				new Ent("prop_generator_03b", new Vector3(-1617.3827f, -819.4385f, 9.1324f), new Vector3(0f, 0f, -106.001f)),
				new Ent("prop_generator_03b", new Vector3(-1589.871f, -827.341f, 9.025f), new Vector3(0f, 0f, 159.399f)),
				new Ent("prop_generator_03b", new Vector3(-1606.453f, -848.38f, 9.149f), new Vector3(0f, 0f, -79.401f))
			},
			Supplies = new Vector3[2]
			{
				new Vector3(-1598.988f, -848.876f, 8.97f),
				new Vector3(-1597.8347f, -827.5842f, 9.0111f)
			}
		},
		new Place
		{
			Variant = 11,
			Loc = 34,
			Vehicles = new Ent[2]
			{
				new Ent("slamvan2", new Vector3(1015.3906f, 2448.9453f, 43.4135f), 24.7978f),
				new Ent("slamvan2", new Vector3(1030.525f, 2438.1885f, 44.0278f), 120.3964f)
			},
			Peds = new Ent[12]
			{
				new Ent("g_m_y_lost_01", new Vector3(1008.6647f, 2459.2966f, 50.1455f), 55.9994f, "weapon_combatmg", -2, 1),
				new Ent("g_m_y_lost_01", new Vector3(1018.743f, 2450.543f, 43.434f), 145.398f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(1018.083f, 2449.167f, 43.374f), 316.198f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(1031.7565f, 2435.148f, 44.1615f), 273.1982f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(1021.476f, 2458.615f, 48.57f), 238.999f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(1022.729f, 2457.941f, 48.57f), 65.199f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(1027.343f, 2439.522f, 48.57f), 204.596f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(1027.583f, 2438.088f, 48.57f), 35.396f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(1024.897f, 2453.448f, 43.727f), 238.998f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(1010.4005f, 2458.6497f, 48.5704f), 160.7992f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(1033.8097f, 2439.8718f, 44.2732f), 120.3964f, "weapon_combatmg"),
				new Ent("g_m_y_lost_01", new Vector3(1024.1793f, 2446.9236f, 57.3789f), 110.199f, "weapon_combatmg")
			},
			Props = new Ent[8]
			{
				new Ent("prop_conc_blocks01a", new Vector3(1030.475f, 2434.489f, 44.329f), new Vector3(-4.992f, -1.873f, -73.482f)),
				new Ent("prop_conc_blocks01a", new Vector3(1019.284f, 2457.547f, 48.575f), new Vector3(0f, 0f, -69.2f)),
				new Ent("prop_woodpile_01c", new Vector3(1012.6872f, 2439.2727f, 43.9257f), new Vector3(-1.72f, 5.329f, 13.6779f)),
				new Ent("prop_woodpile_01c", new Vector3(1025.034f, 2438.846f, 48.576f), new Vector3(0f, 0f, -173.601f)),
				new Ent("prop_conc_blocks01a", new Vector3(1023.27f, 2452.747f, 43.601f), new Vector3(0f, 0f, -90.402f)),
				new Ent("prop_generator_03b", new Vector3(1014.409f, 2434.003f, 44.526f), new Vector3(-7.625f, -11.551f, -41.973f)),
				new Ent("prop_generator_03b", new Vector3(1009.286f, 2452.836f, 44.529f), new Vector3(-11.204f, -4.178f, -110.011f)),
				new Ent("prop_generator_03b", new Vector3(1013.3096f, 2456.727f, 48.6298f), new Vector3(0f, 0f, 55.9994f))
			},
			Supplies = new Vector3[2]
			{
				new Vector3(1009.4182f, 2459.8628f, 48.5704f),
				new Vector3(1020.5203f, 2436.225f, 44.2904f)
			}
		},
		new Place
		{
			Variant = 13,
			Loc = 35,
			Vehicles = new Ent[3]
			{
				new Ent("dinghy4", new Vector3(-677.955f, 6178.302f, 0f), 60.4f),
				new Ent("dinghy4", new Vector3(-671.316f, 6181.198f, 0f), 73.6f),
				new Ent("frogger", new Vector3(10.9857f, -1031.4229f, -2042.623f), 99.1999f)
			},
			Peds = new Ent[22]
			{
				new Ent("g_m_m_chigoon_02", new Vector3(10.908f, -1023.903f, -2046.172f), 301.996f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(10.908f, -1029.783f, -2055.648f), 15.996f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(10.908f, -1028.497f, -2055.983f), 198.196f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(1.565f, -1034.079f, -2047.933f), 318.195f, "weapon_pumpshotgun"),
				new Ent("g_m_m_chigoon_02", new Vector3(1.585f, -1032.493f, -2046.602f), 134.595f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(2.0615f, -1027.6407f, -2066.2708f), 77.7987f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(2.061f, -1022.851f, -2068.905f), 165.598f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(2.051f, -1017.844f, -2066.57f), 349.794f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(4.889f, -1016.325f, -2091.153f), 70.994f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(4.884f, -1008.31f, -2092.609f), 349.794f, "weapon_pumpshotgun"),
				new Ent("g_m_m_chigoon_02", new Vector3(6.911f, -1007.05f, -2118.794f), 27.593f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(6.949f, -1006.22f, -2119.639f), 211.193f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(7.971f, -1017.115f, -2087.922f), 104.793f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(7.971f, -1017.343f, -2089.111f), 284.192f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(7.971f, -1032.327f, -2054.297f), 179.792f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(7.971f, -1030.071f, -2041.819f), 209.992f, "weapon_pumpshotgun"),
				new Ent("g_m_m_chigoon_02", new Vector3(7.971f, -1031.255f, -2041.167f), 29.792f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(11.782f, -1017.571f, -2085.318f), 101.992f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(11.782f, -1015.177f, -2080.424f), -3.608f, "weapon_pumpshotgun"),
				new Ent("g_m_m_chigoon_02", new Vector3(10.907f, -1028.495f, -2074.05f), 134.391f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(4.883f, -1035.776f, -2032.84f), 211.59f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(4.883f, -1036.678f, -2031.883f), 53.59f, "weapon_pistol")
			},
			Props = new Ent[18]
			{
				new Ent("prop_box_wood04a", new Vector3(4.8851f, -1034.3643f, -2035.4055f), new Vector3(0f, 0f, -102.6009f)),
				new Ent("prop_box_wood04a", new Vector3(4.8855f, -1032.1675f, -2031.1562f), new Vector3(0f, 0f, -83.2006f)),
				new Ent("prop_box_wood04a", new Vector3(4.8849f, -1034.5731f, -2034.0068f), new Vector3(0f, 0f, -111.0011f)),
				new Ent("prop_box_wood04a", new Vector3(6.0212f, -1034.4716f, -2035.1631f), new Vector3(0f, 0f, -138.701f)),
				new Ent("prop_box_wood04a", new Vector3(7.9737f, -1016.1455f, -2099.2925f), new Vector3(0f, 0f, -89.4014f)),
				new Ent("prop_box_wood04a", new Vector3(6.833f, -1006.479f, -2116.514f), new Vector3(0f, 0f, -114.6f)),
				new Ent("prop_box_wood04a", new Vector3(7.972f, -1008.249f, -2107.488f), new Vector3(0f, 0f, -132.8f)),
				new Ent("prop_box_wood04a", new Vector3(8.931f, -1009.552f, -2105.989f), new Vector3(0f, 0f, 170.2f)),
				new Ent("prop_box_wood04a", new Vector3(7.971f, -1010.605f, -2108.888f), new Vector3(0f, 0f, 75.197f)),
				new Ent("prop_box_wood04a", new Vector3(4.885f, -1026.833f, -2038.152f), new Vector3(0f, 0f, -62.201f)),
				new Ent("prop_box_wood04a", new Vector3(4.577f, -1037.368f, -2024.073f), new Vector3(0f, 0f, 64.998f)),
				new Ent("prop_box_wood04a", new Vector3(4.885f, -1037.017f, -2037.315f), new Vector3(0f, 0f, 49.398f)),
				new Ent("prop_box_wood04a", new Vector3(4.886f, -1039.337f, -2030.383f), new Vector3(0f, 0f, 70.597f)),
				new Ent("prop_box_wood04a", new Vector3(10.91f, -1026.663f, -2047.544f), new Vector3(0f, 0f, 31.198f)),
				new Ent("prop_box_wood04a", new Vector3(10.91f, -1028.331f, -2049.878f), new Vector3(0f, 0f, 91.198f)),
				new Ent("prop_box_wood04a", new Vector3(4.888f, -1024.525f, -2076.655f), new Vector3(0f, 0f, 74.997f)),
				new Ent("prop_box_wood04a", new Vector3(6.046f, -1024.225f, -2076.521f), new Vector3(0f, 0f, -25.403f)),
				new Ent("prop_box_wood04a", new Vector3(5.895f, -1026.474f, -2039.636f), new Vector3(0f, 89.952f, 126.366f))
			},
			Supplies = new Vector3[8]
			{
				new Vector3(8.165f, -1015.083f, -2085.79f),
				new Vector3(2.246f, -1018.873f, -2068.389f),
				new Vector3(8.166f, -1030.172f, -2055.798f),
				new Vector3(1.7833f, -1032.204f, -2051.8765f),
				new Vector3(5.079f, -1010.477f, -2086.421f),
				new Vector3(5.079f, -1007.983f, -2093.797f),
				new Vector3(11.103f, -1021.457f, -2064.843f),
				new Vector3(11.976f, -1021.873f, -2085.597f)
			}
		},
		new Place
		{
			Variant = 13,
			Loc = 36,
			Vehicles = new Ent[3]
			{
				new Ent("mule3", new Vector3(481.035f, -2210.68f, 4.918f), 241.799f),
				new Ent("mule3", new Vector3(501.271f, -2182.383f, 4.918f), 332.199f),
				new Ent("mule3", new Vector3(454.738f, -2171.651f, 4.918f), 350.999f)
			},
			Peds = new Ent[22]
			{
				new Ent("g_m_m_chigoon_02", new Vector3(467.5595f, -2203.2808f, 4.9176f), 46.7992f, "weapon_pumpshotgun"),
				new Ent("g_m_m_chigoon_02", new Vector3(467.6418f, -2204.5483f, 4.9176f), 10.3993f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(492.917f, -2214.103f, 14.789f), 188.196f, "weapon_sniperrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(445.7655f, -2210.16f, 4.9177f), 240.1993f, "weapon_pumpshotgun"),
				new Ent("g_m_m_chigoon_02", new Vector3(496.682f, -2178.8792f, 4.9182f), 194.1994f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(496.7809f, -2180.3877f, 4.9182f), 5.3998f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(461.793f, -2163.308f, 14.789f), 348.197f, "weapon_sniperrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(452.521f, -2178.609f, 4.918f), 172.795f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(452.617f, -2179.62f, 4.918f), -1.205f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(460.554f, -2180.912f, 4.918f), 117.795f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(467.55f, -2190.081f, 4.918f), 182.2f, "weapon_pumpshotgun"),
				new Ent("g_m_m_chigoon_02", new Vector3(467.462f, -2192.238f, 4.918f), 363.198f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(470.467f, -2175.419f, 4.918f), 343.199f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(481.845f, -2173.85f, 4.918f), 329.593f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(456.876f, -2198.437f, 4.918f), 147.599f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(454.738f, -2194.016f, 4.918f), 254.4f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(484.715f, -2212.603f, 4.918f), 68.999f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(496.645f, -2191.078f, 4.918f), 320.992f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(497.711f, -2189.646f, 4.918f), 136.791f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(487.367f, -2197.782f, 4.918f), 308.991f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(481.391f, -2198.715f, 4.918f), 167.999f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(491.39f, -2176.593f, 4.918f), 325.198f, "weapon_pumpshotgun")
			},
			Props = new Ent[9]
			{
				new Ent("prop_box_wood04a", new Vector3(474.416f, -2206.323f, 4.921f), new Vector3(0f, 0f, -97.203f)),
				new Ent("prop_box_wood04a", new Vector3(459.288f, -2182.207f, 4.92f), new Vector3(0f, 0f, -28.202f)),
				new Ent("prop_box_wood04a", new Vector3(470.422f, -2176.717f, 4.92f), new Vector3(0f, 0f, -28.202f)),
				new Ent("prop_box_wood04a", new Vector3(468.245f, -2188.075f, 4.92f), new Vector3(0f, 0f, -28.202f)),
				new Ent("prop_box_wood04a", new Vector3(487.655f, -2187.521f, 4.921f), new Vector3(0f, 0f, 151.799f)),
				new Ent("prop_box_wood04a", new Vector3(488.387f, -2196.93f, 4.921f), new Vector3(0f, 0f, -43.203f)),
				new Ent("prop_box_wood04a", new Vector3(494.0947f, -2197.6917f, 4.9209f), new Vector3(0f, 0f, 151.1986f)),
				new Ent("prop_container_ld2", new Vector3(445.8023f, -2193.6633f, 4.9162f), new Vector3(0f, 0f, 62.7991f)),
				new Ent("prop_box_wood04a", new Vector3(448.0924f, -2192.2344f, 4.9204f), new Vector3(0f, 0f, 62.1991f))
			},
			Supplies = new Vector3[8]
			{
				new Vector3(468.719f, -2185.769f, 5.412f),
				new Vector3(487.005f, -2189.967f, 5.413f),
				new Vector3(471.595f, -2175.804f, 5.412f),
				new Vector3(454.539f, -2185.683f, 15.318f),
				new Vector3(500.059f, -2191.438f, 15.342f),
				new Vector3(453.9531f, -2176.5776f, 5.4121f),
				new Vector3(495.1736f, -2197.0142f, 5.4127f),
				new Vector3(445.3009f, -2196.4976f, 5.6008f)
			}
		},
		new Place
		{
			Variant = 13,
			Loc = 37,
			Vehicles = new Ent[2]
			{
				new Ent("mule3", new Vector3(-208.299f, -2388.788f, 5.001f), 244.6f),
				new Ent("mule3", new Vector3(-143.494f, -2387.455f, 5f), 41.2f)
			},
			Peds = new Ent[22]
			{
				new Ent("g_m_m_chigoon_02", new Vector3(-227.858f, -2360.676f, 24.335f), 251.199f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(-226.731f, -2361.08f, 24.335f), 63.998f, "weapon_pumpshotgun"),
				new Ent("g_m_m_chigoon_02", new Vector3(-221.408f, -2373.964f, 20.333f), 180.597f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(-249.683f, -2362.102f, 8.319f), 331.997f, "weapon_pumpshotgun"),
				new Ent("g_m_m_chigoon_02", new Vector3(-248.997f, -2361.013f, 8.319f), 159.797f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(-191.652f, -2368.914f, 8.319f), 76.396f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(-215.408f, -2352.902f, 8.319f), 13.996f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(-184.982f, -2354.714f, 8.319f), 109.996f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(-185.994f, -2355.423f, 8.319f), 302.995f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(-123.46f, -2369.16f, 8.319f), 308.399f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(-122.473f, -2368.326f, 8.319f), 123.2f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(-87.28f, -2369.53f, 13.297f), 140.994f, "weapon_pumpshotgun"),
				new Ent("g_m_m_chigoon_02", new Vector3(-88.146f, -2370.682f, 13.297f), 318.393f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(-98.493f, -2358.234f, 8.363f), 87.993f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(-163.572f, -2377.955f, 8.319f), 359.792f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(-147.484f, -2354.06f, 8.319f), 178.792f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(-208.767f, -2374.463f, 8.319f), 0.391f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(-145.506f, -2378.684f, 10.972f), 146.391f, "weapon_pistol"),
				new Ent("g_m_m_chigoon_02", new Vector3(-161.887f, -2353.746f, 10.972f), 24.99f, "weapon_pumpshotgun"),
				new Ent("g_m_m_chigoon_02", new Vector3(-213.217f, -2377.726f, 16.333f), 159.39f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(-241.3286f, -2358.0251f, 16.3326f), 31.2f, "weapon_assaultrifle"),
				new Ent("g_m_m_chigoon_02", new Vector3(-185.0519f, -2374.8748f, 8.3192f), 173.7997f, "weapon_pistol")
			},
			Props = new Ent[0],
			Supplies = new Vector3[8]
			{
				new Vector3(-227.674f, -2364.5f, 24.83f),
				new Vector3(-242.047f, -2361.267f, 8.814f),
				new Vector3(-213.071f, -2370.163f, 16.827f),
				new Vector3(-212.502f, -2367.449f, 8.814f),
				new Vector3(-188.53f, -2360.016f, 8.814f),
				new Vector3(-123.985f, -2362.186f, 8.814f),
				new Vector3(-85.428f, -2367.282f, 13.792f),
				new Vector3(-88.42f, -2360.536f, 13.792f)
			}
		},
		new Place
		{
			Variant = 20,
			Loc = 64,
			Vehicles = new Ent[0],
			Peds = new Ent[0],
			Props = new Ent[0],
			Supplies = new Vector3[1]
			{
				new Vector3(-1715.9634f, 2702.7922f, -0.0884f)
			}
		}
	};
}
