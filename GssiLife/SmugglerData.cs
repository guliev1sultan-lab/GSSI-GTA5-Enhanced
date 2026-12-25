using System;
using GTA.Math;

namespace GssiLife;

internal static class SmugglerData
{
	internal sealed class Place
	{
		public int Variant;

		public int Loc;

		public GunrunData.Ent[] Vehicles;

		public GunrunData.Ent[] Peds;

		public Vector3[] Cargo;

		public string[] Air = new string[0];

		public bool Flying;
	}

	internal static readonly Place[] Places = new Place[64]
	{
		new Place
		{
			Variant = 0,
			Loc = 0,
			Vehicles = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("brickade", new Vector3(-1391.758f, 195.8287f, 57.6872f), 0f),
				new GunrunData.Ent("brickade", new Vector3(-1391.758f, 195.8287f, 57.6872f), 0f)
			},
			Peds = new GunrunData.Ent[0],
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 0,
			Loc = 1,
			Vehicles = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("brickade", new Vector3(1066.8962f, -519.0798f, 61.4449f), 0f),
				new GunrunData.Ent("brickade", new Vector3(1066.8962f, -519.0798f, 61.4449f), 0f)
			},
			Peds = new GunrunData.Ent[0],
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 0,
			Loc = 2,
			Vehicles = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("brickade", new Vector3(1785.2509f, 3685.7651f, 33.2577f), 0f),
				new GunrunData.Ent("brickade", new Vector3(1785.2509f, 3685.7651f, 33.2577f), 0f)
			},
			Peds = new GunrunData.Ent[0],
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 0,
			Loc = 3,
			Vehicles = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("brickade", new Vector3(2390.7458f, 4880.3086f, 40.0175f), 0f),
				new GunrunData.Ent("brickade", new Vector3(2390.7458f, 4880.3086f, 40.0175f), 0f)
			},
			Peds = new GunrunData.Ent[0],
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 0,
			Loc = 4,
			Vehicles = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("brickade", new Vector3(-175.0695f, 6359.571f, 30.5224f), 0f),
				new GunrunData.Ent("brickade", new Vector3(-175.0695f, 6359.571f, 30.5224f), 0f)
			},
			Peds = new GunrunData.Ent[0],
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 2,
			Loc = 24,
			Vehicles = new GunrunData.Ent[14]
			{
				new GunrunData.Ent("frogger", new Vector3(1289.082f, -3329.913f, 4.942f), 105.799f),
				new GunrunData.Ent("mule", new Vector3(1245.691f, -3298.611f, 4.816f), 268.797f),
				new GunrunData.Ent("mule", new Vector3(1245.838f, -3289.054f, 4.745f), 268.997f),
				new GunrunData.Ent("mule", new Vector3(1245.615f, -3262.964f, 4.73f), 268.997f),
				new GunrunData.Ent("frogger", new Vector3(1275.917f, -3269.02f, 4.902f), 285.997f),
				new GunrunData.Ent("frogger", new Vector3(1292.811f, -3243.031f, 4.9063f), 225.997f),
				new GunrunData.Ent("mule", new Vector3(1293.533f, -3261.29f, 4.907f), 201.797f),
				new GunrunData.Ent("mule", new Vector3(1275.804f, -3240.082f, 4.902f), 271.796f),
				new GunrunData.Ent("tug", new Vector3(1306.2466f, -3245.7712f, 1.5f), 180.7958f),
				new GunrunData.Ent("tug", new Vector3(1263.333f, -3356.031f, 0f), 90.396f),
				new GunrunData.Ent("tug", new Vector3(1332.9474f, -3334.115f, 0.1875f), 218.7957f),
				new GunrunData.Ent("frogger", new Vector3(1272.94f, -3315.992f, 4.902f), 207.796f),
				new GunrunData.Ent("frogger", new Vector3(744.2346f, -3176.6636f, 4.9005f), 118.396f),
				new GunrunData.Ent("frogger", new Vector3(735.2852f, -3166.1895f, 4.9005f), 339.7958f)
			},
			Peds = new GunrunData.Ent[15]
			{
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(1292.865f, -3333.497f, 4.904f), 168.197f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(1292.024f, -3335.079f, 4.903f), 343.396f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(1269.8988f, -3327.7295f, 4.9016f), 333.596f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(1245.584f, -3332.266f, 5.029f), 54.796f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(1274.381f, -3245.824f, 7.712f), 338.796f, "weapon_rpg"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(1289.874f, -3301.747f, 23.393f), 149.595f, "weapon_rpg"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(1277.907f, -3258.96f, 7.712f), 162.795f, "weapon_rpg"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(1296.452f, -3266.749f, 4.907f), 111.795f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(1295.1f, -3267.391f, 4.907f), 295.395f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(1288.6592f, -3234.7737f, 4.9046f), 47.794f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(1286.9646f, -3234.1013f, 4.9039f), 245.394f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(1244.97f, -3267.945f, 4.684f), 122.194f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(1246.036f, -3284.022f, 5.029f), 80.193f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(1277.752f, -3270.18f, 4.902f), 206.193f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(1271.685f, -3316.92f, 4.902f), 296.193f, "weapon_assaultrifle")
			},
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 2,
			Loc = 25,
			Vehicles = new GunrunData.Ent[14]
			{
				new GunrunData.Ent("mule", new Vector3(2353.294f, 4875.862f, 40.826f), 326.599f),
				new GunrunData.Ent("mule", new Vector3(2346.724f, 4882.214f, 40.826f), 326.599f),
				new GunrunData.Ent("mule", new Vector3(2336.423f, 4845.095f, 40.13f), 43.599f),
				new GunrunData.Ent("mule", new Vector3(2330.078f, 4838.892f, 40.037f), 43.599f),
				new GunrunData.Ent("mule", new Vector3(2270.416f, 4842.071f, 39.542f), 225.999f),
				new GunrunData.Ent("frogger", new Vector3(2262.713f, 4850.47f, 39.659f), 266.199f),
				new GunrunData.Ent("frogger", new Vector3(2266.514f, 4920.749f, 39.953f), 129.198f),
				new GunrunData.Ent("frogger", new Vector3(2250.674f, 4941.726f, 40.099f), 228.998f),
				new GunrunData.Ent("mule", new Vector3(2268.309f, 4962.323f, 40.57f), 149.599f),
				new GunrunData.Ent("mule", new Vector3(2270.169f, 4975.375f, 41.172f), 243.398f),
				new GunrunData.Ent("frogger", new Vector3(2281.656f, 4883.926f, 39.994f), 301.198f),
				new GunrunData.Ent("frogger", new Vector3(2301.145f, 4897.729f, 40.289f), 68.998f),
				new GunrunData.Ent("frogger", new Vector3(2002.1001f, 4712.492f, 40.6149f), 329.1977f),
				new GunrunData.Ent("frogger", new Vector3(1988.9009f, 4705.6772f, 40.5671f), 255.3974f)
			},
			Peds = new GunrunData.Ent[15]
			{
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(2334.589f, 4860.638f, 51.164f), 229.194f, "weapon_rpg"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(2311.195f, 4884.191f, 51.17f), 52.394f, "weapon_rpg"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(2333.878f, 4890.064f, 40.811f), 10.994f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(2333.304f, 4891.508f, 40.813f), 190.793f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(2253.415f, 4941.463f, 40.216f), 302.593f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(2279.546f, 4914.087f, 40.034f), 176.593f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(2270.767f, 4966.59f, 40.729f), 151.392f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(2293.625f, 4933.867f, 40.421f), 208.992f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(2280.246f, 4947.119f, 40.331f), 129.792f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(2267.735f, 4853.688f, 39.671f), 91.792f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(2266.428f, 4853.894f, 39.669f), 262.592f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(2324.546f, 4928.312f, 40.512f), 309.791f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(2305.976f, 4863.044f, 40.808f), 12.791f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(2305.573f, 4864.413f, 40.808f), 185.991f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(2256.129f, 4957.866f, 43.373f), 218.191f, "weapon_rpg")
			},
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 2,
			Loc = 26,
			Vehicles = new GunrunData.Ent[14]
			{
				new GunrunData.Ent("mule", new Vector3(2352.392f, 3041.452f, 47.152f), 295.598f),
				new GunrunData.Ent("mule", new Vector3(2377.854f, 3058.273f, 47.153f), 6.998f),
				new GunrunData.Ent("mule", new Vector3(2350.705f, 3107.205f, 47.23f), 155.997f),
				new GunrunData.Ent("mule", new Vector3(2346.458f, 3108.068f, 47.22f), 155.997f),
				new GunrunData.Ent("mule", new Vector3(2423.236f, 3132.772f, 47.182f), 252.196f),
				new GunrunData.Ent("buzzard", new Vector3(2412.903f, 3136.74f, 47.209f), 209.996f),
				new GunrunData.Ent("mule", new Vector3(2394.283f, 3100.48f, 47.152f), 332.797f),
				new GunrunData.Ent("mule", new Vector3(2406.004f, 3097.66f, 47.153f), 211.597f),
				new GunrunData.Ent("mule", new Vector3(6586f / (float)Math.E, 3110.182f, 47.153f), 110.797f),
				new GunrunData.Ent("buzzard", new Vector3(2369.6873f, 3119.73f, 47.2706f), 2.596f),
				new GunrunData.Ent("buzzard", new Vector3(2367.487f, 3106.164f, 46.927f), 245.596f),
				new GunrunData.Ent("buzzard", new Vector3(2439.7964f, 8454f / (float)Math.E, 46.6891f), 264.7957f),
				new GunrunData.Ent("buzzard", new Vector3(2408.4583f, 3324.275f, 46.6277f), 285.7957f),
				new GunrunData.Ent("buzzard", new Vector3(2411.6665f, 3336.4106f, 45.9022f), 51.7955f)
			},
			Peds = new GunrunData.Ent[15]
			{
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2357.072f, 3072.47f, 47.166f), 85.597f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2400.932f, 3127.196f, 51.046f), 206.197f, "weapon_rpg"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2372.066f, 3061.218f, 49.938f), 304.596f, "weapon_rpg"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2375.476f, 3030.531f, 52.678f), 210.396f, "weapon_rpg"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2403.087f, 3101.762f, 47.153f), 215.596f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2427.642f, 3112.139f, 47.176f), 120.195f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2366.285f, 3115.281f, 47.326f), 343.595f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2366.598f, 3116.801f, 47.389f), 180.395f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2440.723f, 3106.481f, 46.569f), 59.995f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2439.382f, 3107.084f, 46.77f), 244.995f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2415.866f, 3133.103f, 47.174f), 136.794f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2414.316f, 3131.963f, 47.166f), 306.394f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2411.899f, 3043.151f, 47.152f), 114.393f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2380.094f, 3040.832f, 47.153f), 195.593f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2356.214f, 3043.366f, 47.152f), 116.993f, "weapon_carbinerifle")
			},
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 3,
			Loc = 42,
			Vehicles = new GunrunData.Ent[10]
			{
				new GunrunData.Ent("tug", new Vector3(1707.0422f, -2820.6853f, 0.1875f), 305.3998f),
				new GunrunData.Ent("tug", new Vector3(-3295.115f, 1558.6477f, -1.6875f), 176.1992f),
				new GunrunData.Ent("tug", new Vector3(3519.4211f, 5210.8936f, 1.1249f), 176.1992f),
				new GunrunData.Ent("trash2", new Vector3(1745.8531f, 3755.4138f, 32.9299f), 208.5994f),
				new GunrunData.Ent("trash2", new Vector3(-302.6415f, 6229.312f, 30.4542f), 136.9994f),
				new GunrunData.Ent("trash2", new Vector3(987.3046f, -657.9983f, 56.6113f), 115.7992f),
				new GunrunData.Ent("trash2", new Vector3(310.8066f, 2577.6968f, 43.1253f), 214.5991f),
				new GunrunData.Ent("trash2", new Vector3(-1437.483f, 262.3509f, 59.9146f), 38.799f),
				new GunrunData.Ent("trash2", new Vector3(110.2688f, -1865.4857f, 23.4505f), 65.999f),
				new GunrunData.Ent("trash2", new Vector3(-548.0477f, -658.3134f, 32.2713f), 90.7484f)
			},
			Peds = new GunrunData.Ent[7]
			{
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(1745.8531f, 3755.4138f, 32.9299f), 0f, null, 3, -1),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-302.6415f, 6229.312f, 30.4542f), 0f, null, 4, -1),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(987.3046f, -657.9983f, 56.6113f), 0f, null, 5, -1),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(310.8066f, 2577.6968f, 43.1253f), 0f, null, 6, -1),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-1437.483f, 262.3509f, 59.9146f), 0f, null, 7, -1),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(110.2688f, -1865.4857f, 23.4505f), 0f, null, 8, -1),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-548.0477f, -658.3134f, 32.2713f), 0f, null, 9, -1)
			},
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 3,
			Loc = 43,
			Vehicles = new GunrunData.Ent[10]
			{
				new GunrunData.Ent("tug", new Vector3(3136.3308f, -392.7423f, 0.375f), 353.4967f),
				new GunrunData.Ent("tug", new Vector3(1040.385f, 4050.61f, 30.75f), 143.4953f),
				new GunrunData.Ent("tug", new Vector3(-2239.246f, 4972.64f, 0.3751f), 211.4949f),
				new GunrunData.Ent("trash2", new Vector3(2067.4177f, 5013.0254f, 40.0294f), 225.4949f),
				new GunrunData.Ent("trash2", new Vector3(-3175.101f, 910.9316f, 13.5213f), 267.4948f),
				new GunrunData.Ent("trash2", new Vector3(123.36f, -26.8273f, 66.7593f), 162.6947f),
				new GunrunData.Ent("trash2", new Vector3(1212.2954f, -1764.003f, 38.9814f), 81.6943f),
				new GunrunData.Ent("trash2", new Vector3(2554.1746f, 1641.6437f, 28.0813f), 91.2942f),
				new GunrunData.Ent("trash2", new Vector3(1173.3838f, 1815.548f, 73.6187f), 128.6939f),
				new GunrunData.Ent("trash2", new Vector3(197.664f, 6574.6973f, 30.8134f), 185.0938f)
			},
			Peds = new GunrunData.Ent[7]
			{
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(2067.4177f, 5013.0254f, 40.0294f), 0f, null, 3, -1),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-3175.101f, 910.9316f, 13.5213f), 0f, null, 4, -1),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(123.36f, -26.8273f, 66.7593f), 0f, null, 5, -1),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(1212.2954f, -1764.003f, 38.9814f), 0f, null, 6, -1),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(2554.1746f, 1641.6437f, 28.0813f), 0f, null, 7, -1),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(1173.3838f, 1815.548f, 73.6187f), 0f, null, 8, -1),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(197.664f, 6574.6973f, 30.8134f), 0f, null, 9, -1)
			},
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 3,
			Loc = 44,
			Vehicles = new GunrunData.Ent[10]
			{
				new GunrunData.Ent("tug", new Vector3(571.7643f, 6911.3447f, 1.8749f), 55.4935f),
				new GunrunData.Ent("tug", new Vector3(3157.6143f, 1536.3463f, 0.1875f), 340.2933f),
				new GunrunData.Ent("tug", new Vector3(126.953f, -2746.483f, 0.937f), 136.0929f),
				new GunrunData.Ent("trash2", new Vector3(978.0015f, -3104.985f, 4.9007f), 180.893f),
				new GunrunData.Ent("trash2", new Vector3(302.0589f, -1067.9849f, 28.4224f), 358.8927f),
				new GunrunData.Ent("trash2", new Vector3(-1506.2325f, -697.7436f, 26.6401f), 48.8925f),
				new GunrunData.Ent("trash2", new Vector3(316.5249f, 1002.4792f, 209.5461f), -0.3075f),
				new GunrunData.Ent("trash2", new Vector3(416.6307f, 3479.7122f, 33.659f), 288.4923f),
				new GunrunData.Ent("trash2", new Vector3(-1550.3002f, 1405.9318f, 123.897f), 313.2919f),
				new GunrunData.Ent("trash2", new Vector3(2510.5288f, 4131.2876f, 37.587f), 330.892f)
			},
			Peds = new GunrunData.Ent[7]
			{
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(978.0015f, -3104.985f, 4.9007f), 0f, null, 3, -1),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(302.0589f, -1067.9849f, 28.4224f), 0f, null, 4, -1),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-1506.2325f, -697.7436f, 26.6401f), 0f, null, 5, -1),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(316.5249f, 1002.4792f, 209.5461f), 0f, null, 6, -1),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(416.6307f, 3479.7122f, 33.659f), 0f, null, 7, -1),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-1550.3002f, 1405.9318f, 123.897f), 0f, null, 8, -1),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(2510.5288f, 4131.2876f, 37.587f), 0f, null, 9, -1)
			},
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 5,
			Loc = 48,
			Vehicles = new GunrunData.Ent[5]
			{
				new GunrunData.Ent("buzzard2", new Vector3(984.542f, 67.051f, 106.768f), 172.385f),
				new GunrunData.Ent("buzzard2", new Vector3(-1009.968f, -756.622f, 78.858f), 331.998f),
				new GunrunData.Ent("buzzard2", new Vector3(-770.518f, 769.088f, 212.199f), 344.794f),
				new GunrunData.Ent("buzzard2", new Vector3(766.081f, -1707.192f, 43.147f), 220.588f),
				new GunrunData.Ent("rogue", new Vector3(-2211.002f, 257.606f, 197.109f), 34.983f)
			},
			Peds = new GunrunData.Ent[5]
			{
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(993.839f, 63.433f, 103.018f), 236.184f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(-1002.324f, -760.707f, 78.858f), 329.393f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(-773.1f, 780.86f, 212.963f), 330.39f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(768.73f, -1703.733f, 43.147f), 202.187f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(-2210.406f, 269.121f, 197.109f), 171.982f, "weapon_carbinerifle")
			},
			Cargo = new Vector3[5]
			{
				new Vector3(1000.546f, 62.77f, 103.019f),
				new Vector3(-1011.056f, -736.02f, 75.538f),
				new Vector3(-776.544f, 783.152f, 212.964f),
				new Vector3(781.778f, -1710.784f, 43.148f),
				new Vector3(-2202.349f, 262.105f, 197.11f)
			}
		},
		new Place
		{
			Variant = 5,
			Loc = 49,
			Vehicles = new GunrunData.Ent[5]
			{
				new GunrunData.Ent("buzzard2", new Vector3(37.532f, 181.276f, 125.216f), 251.4f),
				new GunrunData.Ent("buzzard2", new Vector3(51.856f, -1014.278f, 82.406f), 248.197f),
				new GunrunData.Ent("buzzard2", new Vector3(-1646.982f, -507.289f, 77.507f), 233.991f),
				new GunrunData.Ent("buzzard2", new Vector3(-35.898f, -603.824f, 111.004f), 71.598f),
				new GunrunData.Ent("rogue", new Vector3(-697.53f, 681.457f, 157.587f), 118.794f)
			},
			Peds = new GunrunData.Ent[5]
			{
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(36.335f, 160.14f, 125.216f), 335.799f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(61.077f, -1019.272f, 78.78f), 322.195f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(-1660.653f, -525.339f, 74.057f), 298.191f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(-28.885f, -608.424f, 111.004f), 305.193f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(-712.716f, 699.536f, 169.036f), 295.39f, "weapon_carbinerifle")
			},
			Cargo = new Vector3[5]
			{
				new Vector3(36.483f, 170.196f, 125.218f),
				new Vector3(63.494f, -1012.497f, 78.799f),
				new Vector3(-1649.159f, -514.501f, 77.509f),
				new Vector3(-35.747f, -591.402f, 105.329f),
				new Vector3(-711.274f, 673.145f, 157.588f)
			}
		},
		new Place
		{
			Variant = 5,
			Loc = 50,
			Vehicles = new GunrunData.Ent[5]
			{
				new GunrunData.Ent("buzzard2", new Vector3(-659.848f, 325.699f, 139.152f), 198.6f),
				new GunrunData.Ent("buzzard2", new Vector3(-225.632f, -845.773f, 127.891f), 71.193f),
				new GunrunData.Ent("buzzard2", new Vector3(766.52f, -1772.638f, 52.292f), 174.597f),
				new GunrunData.Ent("buzzard2", new Vector3(-836.833f, -718.593f, 120.273f), 272.792f),
				new GunrunData.Ent("rogue", new Vector3(328.417f, 105.27f, 144.169f), 34.2f)
			},
			Peds = new GunrunData.Ent[5]
			{
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(-640.537f, 322.246f, 139.152f), 202.8f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(-235.761f, -836.681f, 124.257f), 213.592f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(767.098f, -1778.02f, 52.292f), 326.596f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(-817.849f, -716.638f, 123.238f), 334.591f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(304.545f, 121.992f, 144.169f), 161.797f, "weapon_carbinerifle")
			},
			Cargo = new Vector3[5]
			{
				new Vector3(-648.513f, 322.35f, 139.153f),
				new Vector3(-216.639f, -840.679f, 124.258f),
				new Vector3(754.777f, -1780.667f, 48.293f),
				new Vector3(-827.937f, -723.258f, 120.274f),
				new Vector3(305.426f, 113.926f, 144.17f)
			}
		},
		new Place
		{
			Variant = 7,
			Loc = 33,
			Vehicles = new GunrunData.Ent[5]
			{
				new GunrunData.Ent("lazer", new Vector3(-2200.5774f, -384.6226f, 600f), 0f),
				new GunrunData.Ent("lazer", new Vector3(-2250.5774f, -384.6226f, 600f), 0f),
				new GunrunData.Ent("lazer", new Vector3(-2300.5774f, -384.6226f, 600f), 0f),
				new GunrunData.Ent("lazer", new Vector3(-2350.5774f, -384.6226f, 600f), 0f),
				new GunrunData.Ent("lazer", new Vector3(-2400.5774f, -384.6226f, 600f), 0f)
			},
			Peds = new GunrunData.Ent[5]
			{
				new GunrunData.Ent("s_m_m_highsec_01", new Vector3(-2200.5774f, -384.6226f, 600f), 0f, null, 0, -1),
				new GunrunData.Ent("s_m_m_highsec_01", new Vector3(-2250.5774f, -384.6226f, 600f), 0f, null, 1, -1),
				new GunrunData.Ent("s_m_m_highsec_01", new Vector3(-2300.5774f, -384.6226f, 600f), 0f, null, 2, -1),
				new GunrunData.Ent("s_m_m_highsec_01", new Vector3(-2350.5774f, -384.6226f, 600f), 0f, null, 3, -1),
				new GunrunData.Ent("s_m_m_highsec_01", new Vector3(-2400.5774f, -384.6226f, 600f), 0f, null, 4, -1)
			},
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 7,
			Loc = 34,
			Vehicles = new GunrunData.Ent[5]
			{
				new GunrunData.Ent("lazer", new Vector3(2380.1345f, 1280.5082f, 600f), 0f),
				new GunrunData.Ent("lazer", new Vector3(2430.1345f, 1280.5082f, 600f), 0f),
				new GunrunData.Ent("lazer", new Vector3(2480.1345f, 1280.5082f, 600f), 0f),
				new GunrunData.Ent("lazer", new Vector3(2530.1345f, 1280.5082f, 600f), 0f),
				new GunrunData.Ent("lazer", new Vector3(2580.1345f, 1280.5082f, 600f), 0f)
			},
			Peds = new GunrunData.Ent[5]
			{
				new GunrunData.Ent("s_m_m_highsec_01", new Vector3(2380.1345f, 1280.5082f, 600f), 0f, null, 0, -1),
				new GunrunData.Ent("s_m_m_highsec_01", new Vector3(2430.1345f, 1280.5082f, 600f), 0f, null, 1, -1),
				new GunrunData.Ent("s_m_m_highsec_01", new Vector3(2480.1345f, 1280.5082f, 600f), 0f, null, 2, -1),
				new GunrunData.Ent("s_m_m_highsec_01", new Vector3(2530.1345f, 1280.5082f, 600f), 0f, null, 3, -1),
				new GunrunData.Ent("s_m_m_highsec_01", new Vector3(2580.1345f, 1280.5082f, 600f), 0f, null, 4, -1)
			},
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 7,
			Loc = 35,
			Vehicles = new GunrunData.Ent[5]
			{
				new GunrunData.Ent("lazer", new Vector3(720.6462f, 2531.46f, 600f), 0f),
				new GunrunData.Ent("lazer", new Vector3(770.6462f, 2531.46f, 600f), 0f),
				new GunrunData.Ent("lazer", new Vector3(820.6462f, 2531.46f, 600f), 0f),
				new GunrunData.Ent("lazer", new Vector3(870.6462f, 2531.46f, 600f), 0f),
				new GunrunData.Ent("lazer", new Vector3(920.6462f, 2531.46f, 600f), 0f)
			},
			Peds = new GunrunData.Ent[5]
			{
				new GunrunData.Ent("s_m_m_highsec_01", new Vector3(720.6462f, 2531.46f, 600f), 0f, null, 0, -1),
				new GunrunData.Ent("s_m_m_highsec_01", new Vector3(770.6462f, 2531.46f, 600f), 0f, null, 1, -1),
				new GunrunData.Ent("s_m_m_highsec_01", new Vector3(820.6462f, 2531.46f, 600f), 0f, null, 2, -1),
				new GunrunData.Ent("s_m_m_highsec_01", new Vector3(870.6462f, 2531.46f, 600f), 0f, null, 3, -1),
				new GunrunData.Ent("s_m_m_highsec_01", new Vector3(920.6462f, 2531.46f, 600f), 0f, null, 4, -1)
			},
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 8,
			Loc = 45,
			Vehicles = new GunrunData.Ent[1]
			{
				new GunrunData.Ent("titan", new Vector3(2162.094f, -4399.935f, 700f), 0f)
			},
			Peds = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("mp_m_exarmy_01", new Vector3(2162.094f, -4399.935f, 700f), 0f, null, 0, -1),
				new GunrunData.Ent("mp_m_exarmy_01", new Vector3(2162.094f, -4399.935f, 700f), 0f, null, 0, 8)
			},
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 8,
			Loc = 46,
			Vehicles = new GunrunData.Ent[1]
			{
				new GunrunData.Ent("titan", new Vector3(-5746.767f, -771.9508f, 700f), 300.399f)
			},
			Peds = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("mp_m_exarmy_01", new Vector3(-5746.767f, -771.9508f, 700f), 0f, null, 0, -1),
				new GunrunData.Ent("mp_m_exarmy_01", new Vector3(-5746.767f, -771.9508f, 700f), 0f, null, 0, 8)
			},
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 8,
			Loc = 47,
			Vehicles = new GunrunData.Ent[1]
			{
				new GunrunData.Ent("titan", new Vector3(-4836.3115f, 8009.9873f, 700f), 228.7984f)
			},
			Peds = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("mp_m_exarmy_01", new Vector3(-4836.3115f, 8009.9873f, 700f), 0f, null, 0, -1),
				new GunrunData.Ent("mp_m_exarmy_01", new Vector3(-4836.3115f, 8009.9873f, 700f), 0f, null, 0, 8)
			},
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 9,
			Loc = 11,
			Vehicles = new GunrunData.Ent[3]
			{
				new GunrunData.Ent("insurgent2", new Vector3(3557.532f, 3668.033f, 32.889f), 104.597f),
				new GunrunData.Ent("buzzard", new Vector3(3576.591f, 3656.36f, 32.899f), 47.6f),
				new GunrunData.Ent("buzzard", new Vector3(3573.451f, 3667.0017f, 32.8886f), 103.7997f)
			},
			Peds = new GunrunData.Ent[15]
			{
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(3554.969f, 3656.62f, 32.889f), 10.999f, "weapon_carbinerifle"),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(3554.421f, 3658.565f, 32.889f), 201.399f, "weapon_carbinerifle"),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(3546.928f, 3673.249f, 35.177f), 169.399f, "weapon_carbinerifle"),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(3570.44f, 3677.338f, 40.007f), 166.399f, "weapon_carbinerifle"),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(3564.608f, 3668.072f, 32.927f), 104.599f, "weapon_carbinerifle"),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(3584.5146f, 3696.2656f, 35.6428f), 166.999f, "weapon_carbinerifle"),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(3541.938f, 3670.831f, 32.889f), 81.199f, "weapon_carbinerifle"),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(3555.623f, 3649.024f, 45.033f), 349.798f, "weapon_carbinerifle"),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(3615.5022f, 3705.7405f, 42.4911f), 263.7979f, "weapon_carbinerifle"),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(3537.7185f, 3714.2944f, 35.6426f), 85.7481f, "weapon_carbinerifle"),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(3527.66f, 3737.2776f, 35.7308f), 142.1965f, "weapon_carbinerifle"),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(3577.148f, 3658.646f, 32.899f), 173.997f, "weapon_carbinerifle"),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(3559.525f, 3646.379f, 40.34f), 264.398f, "weapon_carbinerifle"),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(3540.801f, 3658.951f, 32.889f), 79.998f, "weapon_carbinerifle"),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(3584.188f, 3681.268f, 40.007f), 164.597f, "weapon_carbinerifle")
			},
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 9,
			Loc = 12,
			Vehicles = new GunrunData.Ent[6]
			{
				new GunrunData.Ent("granger", new Vector3(1804.908f, 2611.814f, 44.622f), 43.998f),
				new GunrunData.Ent("primo", new Vector3(1706.601f, 2610.102f, 44.565f), 268.998f),
				new GunrunData.Ent("pbus", new Vector3(1736.967f, 2604.451f, 44.565f), 90.199f),
				new GunrunData.Ent("pbus", new Vector3(1654.336f, 2604.484f, 44.565f), 89.798f),
				new GunrunData.Ent("riot", new Vector3(1673.2805f, 2607.976f, 44.5649f), 90.7998f),
				new GunrunData.Ent("riot", new Vector3(1673.4609f, 2601.0017f, 44.5649f), 286.7996f)
			},
			Peds = new GunrunData.Ent[16]
			{
				new GunrunData.Ent("s_m_m_prisguard_01", new Vector3(1803.6864f, 2610.1611f, 44.5703f), 40.9986f, "weapon_pumpshotgun", 3, -1),
				new GunrunData.Ent("s_m_m_prisguard_01", new Vector3(1803.02f, 2610.914f, 44.572f), 218.999f, "weapon_pistol", 3, -1),
				new GunrunData.Ent("s_m_y_swat_01", new Vector3(1816.4915f, 2602.6572f, 44.5967f), 271.9946f, "weapon_carbinerifle", 3, -1),
				new GunrunData.Ent("s_m_m_prisguard_01", new Vector3(1703.291f, 2610.092f, 44.565f), 274.795f, "weapon_pistol", 3, -1),
				new GunrunData.Ent("s_m_y_swat_01", new Vector3(1678.1202f, 2607.7178f, 44.5649f), 75.3451f, "weapon_carbinerifle", 3, -1),
				new GunrunData.Ent("s_m_m_prisguard_01", new Vector3(1718.6387f, 2615.9607f, 44.5649f), 268.1928f, "weapon_carbinerifle", 3, -1),
				new GunrunData.Ent("s_m_m_prisguard_01", new Vector3(1721.7976f, 2595.4514f, 54.448f), 342.5938f, "weapon_carbinerifle", 3, -1),
				new GunrunData.Ent("s_m_m_prisguard_01", new Vector3(1748.209f, 2613.931f, 54.448f), 177.594f, "weapon_carbinerifle", 3, -1),
				new GunrunData.Ent("s_m_m_prisguard_01", new Vector3(1758.906f, 2615.033f, 44.565f), 117.593f, "weapon_pumpshotgun", 3, -1),
				new GunrunData.Ent("s_m_m_prisguard_01", new Vector3(1757.887f, 2614.084f, 44.565f), 313.593f, "weapon_pistol", 3, -1),
				new GunrunData.Ent("s_m_m_prisguard_01", new Vector3(1776.056f, 2600.167f, 44.565f), 0.193f, "weapon_pumpshotgun", 3, -1),
				new GunrunData.Ent("s_m_m_prisguard_01", new Vector3(1758.8451f, 2599.0312f, 54.4479f), 87.393f, "weapon_carbinerifle", 3, -1),
				new GunrunData.Ent("s_m_m_prisguard_01", new Vector3(1732.3331f, 2603.1353f, 44.5649f), 341.7934f, "weapon_pumpshotgun", 3, -1),
				new GunrunData.Ent("s_m_m_prisguard_01", new Vector3(1732.5511f, 2604.1782f, 44.5649f), 160.9928f, "weapon_pistol", 3, -1),
				new GunrunData.Ent("s_m_m_prisguard_01", new Vector3(1656.778f, 2601.661f, 44.565f), 104.593f, "weapon_carbinerifle", 3, -1),
				new GunrunData.Ent("s_m_m_prisguard_01", new Vector3(1655.2925f, 2601.1982f, 44.5649f), 285.5923f, "weapon_pistol", 3, -1)
			},
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 9,
			Loc = 13,
			Vehicles = new GunrunData.Ent[4]
			{
				new GunrunData.Ent("rhino", new Vector3(-1945.0726f, 3361.658f, 31.8569f), 157.5989f),
				new GunrunData.Ent("cargobob", new Vector3(-1945.963f, 3317.142f, 31.96f), 328.749f),
				new GunrunData.Ent("buzzard", new Vector3(-1951.61f, 3335.502f, 31.96f), 69.149f),
				new GunrunData.Ent("buzzard", new Vector3(-1955.774f, 3324.837f, 31.96f), 259.748f)
			},
			Peds = new GunrunData.Ent[16]
			{
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(-1977.756f, 3295.155f, 39.216f), 192.799f, "weapon_carbinerifle", 3, -1),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(-1932.189f, 3343.387f, 39.227f), 70.799f, "weapon_carbinerifle", 3, -1),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(-1936.34f, 3332.095f, 34.416f), 272.799f, "weapon_carbinerifle", 3, -1),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(-1956.428f, 3298.485f, 31.96f), 148.799f, "weapon_carbinerifle", 3, -1),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(-1952.4753f, 3331.7998f, 31.9602f), 37.799f, "weapon_carbinerifle", 3, -1),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(-1953.7706f, 3333.0857f, 31.9602f), 214.798f, "weapon_carbinerifle", 3, -1),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(-1970.2975f, 3319.267f, 31.9603f), 323.5974f, "weapon_carbinerifle", 3, -1),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(-1970.1691f, 3321.631f, 31.9603f), 167.5974f, "weapon_carbinerifle", 3, -1),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(-1960.415f, 3356.9502f, 31.9603f), 152.7975f, "weapon_carbinerifle", 3, -1),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(-1962.6656f, 3312.2817f, 31.9602f), 147.798f, "weapon_carbinerifle", 3, -1),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(-1946.528f, 3313.016f, 31.96f), 46.597f, "weapon_carbinerifle", 3, -1),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(-1921.968f, 3346.394f, 39.161f), 325.796f, "weapon_carbinerifle", 3, -1),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(-1946.1185f, 3357.3948f, 31.9371f), 334.9957f, "weapon_carbinerifle", 3, -1),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(-1975.679f, 3343.3333f, 32.0184f), 56.9967f, "weapon_carbinerifle", 3, -1),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(-1981.7f, 3304.792f, 39.161f), 87.196f, "weapon_carbinerifle", 3, -1),
				new GunrunData.Ent("s_m_y_blackops_01", new Vector3(-1955.774f, 3324.837f, 31.96f), 0f, null, 3, -1)
			},
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 11,
			Loc = 27,
			Vehicles = new GunrunData.Ent[9]
			{
				new GunrunData.Ent("dinghy2", new Vector3(-3224.951f, 3030.632f, -0.188f), 135.099f),
				new GunrunData.Ent("dinghy2", new Vector3(-3177.213f, 3017.18f, 0f), -5.501f),
				new GunrunData.Ent("tug", new Vector3(-3198.541f, 3050.2588f, 0.0001f), 10.699f),
				new GunrunData.Ent("tug", new Vector3(-3209.321f, 3000.0488f, -0.1333f), 258.4989f),
				new GunrunData.Ent("seashark", new Vector3(-3204.2336f, 3025.1838f, -0.75f), 211.0987f),
				new GunrunData.Ent("seashark", new Vector3(-3199.0186f, 3008.576f, -0.1876f), 98.8988f),
				new GunrunData.Ent("submersible2", new Vector3(-3239.5442f, 3016.6643f, 1f), 306.399f),
				new GunrunData.Ent("submersible2", new Vector3(-3249.768f, 3021.1711f, 1f), 126.1985f),
				new GunrunData.Ent("cargobob2", new Vector3(-3243.656f, 3017.9814f, 33.8841f), 313.5976f)
			},
			Peds = new GunrunData.Ent[21]
			{
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-3224.951f, 3030.632f, -0.188f), 0f, "weapon_pistol", 0, -1),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-3224.951f, 3030.632f, -0.188f), 0f, "weapon_microsmg", 0, 0),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-3177.213f, 3017.18f, 0f), 0f, "weapon_pistol", 1, -1),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-3177.213f, 3017.18f, 0f), 0f, "weapon_microsmg", 1, 0),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-3204.2336f, 3025.1838f, -0.75f), 0f, "weapon_pistol", 4, -1),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-3199.0186f, 3008.576f, -0.1876f), 0f, "weapon_pistol", 5, -1),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-3244.1345f, 3020.2588f, 1f), 153.3984f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-3244.7468f, 3018.8955f, 1f), 336.9981f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-3243.656f, 3017.9814f, 33.8841f), 0f, "weapon_assaultrifle", 8, -1),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-3243.656f, 3017.9814f, 33.8841f), 0f, "weapon_pistol", 8, 2),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-3243.656f, 3017.9814f, 33.8841f), 0f, "weapon_assaultrifle", 8, 1),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-2.5f, -14.2f, 1.2f), 135.2581f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3.2f, -10.45f, 0.7f), 989.4f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-2.4f, -6.7f, 3.1f), 139.4581f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-1.6f, 11.5f, 1.3f), 46.7581f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(2.2f, 7.15f, 3.1f), -21.0419f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-2.5f, -14.2f, 1.2f), 135.2581f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3.2f, -10.45f, 0.7f), 989.4f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-2.4f, -6.7f, 3.1f), 139.4581f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-1.6f, 11.5f, 1.3f), 46.7581f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(2.2f, 7.15f, 3.1f), -21.0419f, "weapon_assaultrifle")
			},
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 11,
			Loc = 28,
			Vehicles = new GunrunData.Ent[9]
			{
				new GunrunData.Ent("dinghy2", new Vector3(3905.375f, 3022.754f, 0f), 362.999f),
				new GunrunData.Ent("dinghy2", new Vector3(3853.009f, 3019.213f, 0f), 160.599f),
				new GunrunData.Ent("tug", new Vector3(3883.7744f, 3059.9897f, 0.9743f), 325.5988f),
				new GunrunData.Ent("tug", new Vector3(3869.8308f, 2984.1692f, 0.5626f), 252.3984f),
				new GunrunData.Ent("seashark", new Vector3(3873.8062f, 3029.2185f, -0.1875f), 219.3983f),
				new GunrunData.Ent("seashark", new Vector3(3886.6416f, 3000.9807f, 0.7493f), 306.3982f),
				new GunrunData.Ent("submersible2", new Vector3(3847.8335f, 3043.4338f, 1f), 12.6f),
				new GunrunData.Ent("submersible2", new Vector3(3858.3618f, 3040.0496f, 1f), 193f),
				new GunrunData.Ent("cargobob2", new Vector3(3852.7705f, 3043.378f, 33.6913f), 197.1989f)
			},
			Peds = new GunrunData.Ent[21]
			{
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3905.375f, 3022.754f, 0f), 0f, "weapon_pistol", 0, -1),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3905.375f, 3022.754f, 0f), 0f, "weapon_microsmg", 0, 0),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3853.009f, 3019.213f, 0f), 0f, "weapon_pistol", 1, -1),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3853.009f, 3019.213f, 0f), 0f, "weapon_microsmg", 1, 0),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3873.8062f, 3029.2185f, -0.1875f), 0f, "weapon_pistol", 4, -1),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3886.6416f, 3000.9807f, 0.7493f), 0f, "weapon_pistol", 5, -1),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3853.1433f, 3044.2876f, 1f), 156.3995f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3852.5837f, 3042.889f, 1f), 334.399f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3852.7705f, 3043.378f, 33.6913f), 0f, "weapon_assaultrifle", 8, -1),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3852.7705f, 3043.378f, 33.6913f), 0f, "weapon_pistol", 8, 2),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3852.7705f, 3043.378f, 33.6913f), 0f, "weapon_assaultrifle", 8, 1),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-2.5f, -14.2f, 1.2f), 135.2581f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3.2f, -10.45f, 0.7f), 989.4f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-2.4f, -6.7f, 3.1f), 139.4581f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-1.6f, 11.5f, 1.3f), 46.7581f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(2.2f, 7.15f, 3.1f), -21.0419f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-2.5f, -14.2f, 1.2f), 135.2581f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3.2f, -10.45f, 0.7f), 989.4f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-2.4f, -6.7f, 3.1f), 139.4581f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-1.6f, 11.5f, 1.3f), 46.7581f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(2.2f, 7.15f, 3.1f), -21.0419f, "weapon_assaultrifle")
			},
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 11,
			Loc = 29,
			Vehicles = new GunrunData.Ent[9]
			{
				new GunrunData.Ent("dinghy2", new Vector3(3400.269f, 6304.79f, 0f), 104.999f),
				new GunrunData.Ent("dinghy2", new Vector3(3382.743f, 6361.986f, -0.188f), 277.199f),
				new GunrunData.Ent("tug", new Vector3(3417.6838f, 6340.3457f, 0.0001f), 212.2f),
				new GunrunData.Ent("tug", new Vector3(3372.5913f, 6328.211f, 0.1875f), 317.2001f),
				new GunrunData.Ent("seashark", new Vector3(3396.8887f, 6331.045f, 1.3126f), 246.9999f),
				new GunrunData.Ent("seashark", new Vector3(3387.4465f, 6316.538f, 0.9375f), 34.9991f),
				new GunrunData.Ent("submersible2", new Vector3(3368.7874f, 6292.145f, 1f), 279.5998f),
				new GunrunData.Ent("submersible2", new Vector3(3362.107f, 6300.268f, 1f), 99.7996f),
				new GunrunData.Ent("cargobob2", new Vector3(3366.3618f, 6296.549f, 33.567f), 280.3986f)
			},
			Peds = new GunrunData.Ent[21]
			{
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3400.269f, 6304.79f, 0f), 0f, "weapon_pistol", 0, -1),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3400.269f, 6304.79f, 0f), 0f, "weapon_microsmg", 0, 0),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3382.743f, 6361.986f, -0.188f), 0f, "weapon_pistol", 1, -1),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3382.743f, 6361.986f, -0.188f), 0f, "weapon_microsmg", 1, 0),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3396.8887f, 6331.045f, 1.3126f), 0f, "weapon_pistol", 4, -1),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3387.4465f, 6316.538f, 0.9375f), 0f, "weapon_pistol", 5, -1),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3363.8655f, 6295.7754f, 1f), 299.5987f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3365.067f, 6296.5205f, 1f), 113.5985f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3366.3618f, 6296.549f, 33.567f), 0f, "weapon_assaultrifle", 8, -1),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3366.3618f, 6296.549f, 33.567f), 0f, "weapon_pistol", 8, 2),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3366.3618f, 6296.549f, 33.567f), 0f, "weapon_assaultrifle", 8, 1),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-2.5f, -14.2f, 1.2f), 135.2581f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3.2f, -10.45f, 0.7f), 989.4f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-2.4f, -6.7f, 3.1f), 139.4581f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-1.6f, 11.5f, 1.3f), 46.7581f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(2.2f, 7.15f, 3.1f), -21.0419f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-2.5f, -14.2f, 1.2f), 135.2581f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(3.2f, -10.45f, 0.7f), 989.4f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-2.4f, -6.7f, 3.1f), 139.4581f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(-1.6f, 11.5f, 1.3f), 46.7581f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_chigoon_02", new Vector3(2.2f, 7.15f, 3.1f), -21.0419f, "weapon_assaultrifle")
			},
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 12,
			Loc = 0,
			Vehicles = new GunrunData.Ent[3]
			{
				new GunrunData.Ent("buzzard", new Vector3(1726.708f, 3283.271f, 40.067f), 331.397f),
				new GunrunData.Ent("pyro", new Vector3(1733.3347f, 3320.65f, 40.2235f), 177.8002f),
				new GunrunData.Ent("pyro", new Vector3(1724.4729f, 3313.0564f, 40.2235f), 220.4002f)
			},
			Peds = new GunrunData.Ent[16]
			{
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1743.856f, 3296.61f, 40.117f), 193.998f, "weapon_pistol"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1721.797f, 3304.43f, 40.223f), 114.798f, "weapon_pistol"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1721.607f, 3320.017f, 40.223f), 33.598f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1739.903f, 3310.823f, 40.223f), 41.998f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1739.029f, 3311.913f, 40.223f), 212.798f, "weapon_pistol"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1728.027f, 3313.413f, 40.223f), 323.797f, "weapon_pistol"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1728.622f, 3314.655f, 40.223f), 141.997f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1728.319f, 3296.102f, 40.223f), 328.798f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1728.999f, 3297.426f, 40.223f), 150.398f, "weapon_pistol"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1716.8959f, 3317.1418f, 40.2235f), 183.996f, "weapon_pistol"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1724.4331f, 3287.9612f, 40.1522f), 351.9976f, "weapon_pistol"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1724.5315f, 3289.6213f, 40.1871f), 171.5968f, "weapon_pistol"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1756.3555f, 3297.5012f, 40.154f), 290.3968f, "weapon_pistol"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1757.8159f, 3297.6514f, 40.1514f), 105.5965f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1727.0168f, 3326.0593f, 40.2235f), 355.1956f, "weapon_pistol"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1736.5751f, 3328.026f, 40.2235f), 249.5953f, "weapon_carbinerifle")
			},
			Cargo = new Vector3[3]
			{
				new Vector3(1726.507f, 3288.5317f, 40.1832f),
				new Vector3(1747.519f, 3294.149f, 40.095f),
				new Vector3(1751.4196f, 3294.19f, 40.1339f)
			}
		},
		new Place
		{
			Variant = 12,
			Loc = 1,
			Vehicles = new GunrunData.Ent[3]
			{
				new GunrunData.Ent("frogger", new Vector3(2149.058f, 4797.271f, 40.136f), 58.197f),
				new GunrunData.Ent("rogue", new Vector3(2133.585f, 4778.6807f, 39.9703f), 16.9998f),
				new GunrunData.Ent("rogue", new Vector3(2131.6846f, 4793.2812f, 40.1269f), 49.7998f)
			},
			Peds = new GunrunData.Ent[16]
			{
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2138.027f, 4795.798f, 40.111f), 25.997f, "weapon_microsmg"),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2124.896f, 4785.83f, 39.97f), 326.596f, "weapon_pistol"),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2125.711f, 4786.782f, 39.97f), 134.196f, "weapon_microsmg"),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2136.816f, 4785.323f, 39.97f), 39.799f, "weapon_pistol"),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2135.83f, 4786.41f, 39.97f), 219.199f, "weapon_pistol"),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2126f, 4775.52f, 39.97f), 118.799f, "weapon_microsmg"),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2137.563f, 4775.1f, 39.97f), 310.598f, "weapon_pistol"),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2138.546f, 4776.208f, 39.97f), 133.797f, "weapon_microsmg"),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2145.823f, 4775.587f, 39.998f), 281.997f, "weapon_pistol"),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2142.65f, 4786.065f, 39.97f), 284.997f, "weapon_microsmg"),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2145.5415f, 4793.8145f, 40.1418f), 290.9969f, "weapon_pistol"),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2146.8486f, 4794.527f, 40.1416f), 118.1959f, "weapon_pistol"),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2116.4878f, 4784.138f, 40.0225f), 73.9966f, "weapon_pistol"),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2143.0986f, 4777.269f, 39.9703f), 110.3964f, "weapon_pistol"),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2128.042f, 4769.7456f, 39.9703f), 86.1963f, "weapon_pistol"),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2137.144f, 4770.1353f, 40.0288f), 265.1954f, "weapon_microsmg")
			},
			Cargo = new Vector3[3]
			{
				new Vector3(2119.6475f, 4788.5083f, 40.1355f),
				new Vector3(2138.1533f, 4799.0483f, 40.144f),
				new Vector3(2141.5098f, 4800.019f, 40.1179f)
			}
		},
		new Place
		{
			Variant = 12,
			Loc = 2,
			Vehicles = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("buzzard2", new Vector3(-680.2657f, 74.655f, 68.6856f), 205.8001f),
				new GunrunData.Ent("buzzard2", new Vector3(-676.298f, 101.511f, 54.855f), 6.199f)
			},
			Peds = new GunrunData.Ent[16]
			{
				new GunrunData.Ent("s_m_m_highsec_01", new Vector3(-681.991f, 72.33f, 68.686f), 101.799f, "weapon_pistol"),
				new GunrunData.Ent("s_m_m_highsec_01", new Vector3(-701.956f, 65.44f, 68.686f), 308.599f, "weapon_pistol"),
				new GunrunData.Ent("s_m_m_highsec_01", new Vector3(-685.388f, 59.906f, 68.686f), 227.798f, "weapon_pistol"),
				new GunrunData.Ent("s_m_m_highsec_01", new Vector3(-680.096f, 101.055f, 54.855f), 9.998f, "weapon_pistol"),
				new GunrunData.Ent("a_m_y_epsilon_01", new Vector3(-683.356f, 72.042f, 68.686f), 268.798f, "weapon_unarmed"),
				new GunrunData.Ent("a_m_y_epsilon_01", new Vector3(-680.307f, 102.354f, 54.855f), 179.798f, "weapon_unarmed"),
				new GunrunData.Ent("a_m_y_epsilon_01", new Vector3(-681.42f, 82.988f, 68.686f), 169.397f, "weapon_unarmed"),
				new GunrunData.Ent("a_m_y_epsilon_01", new Vector3(-697.754f, 57.821f, 68.686f), 231.397f, "weapon_unarmed"),
				new GunrunData.Ent("a_m_y_epsilon_01", new Vector3(-708.57f, 73.349f, 68.686f), 176.596f, "weapon_unarmed"),
				new GunrunData.Ent("a_m_y_epsilon_01", new Vector3(-708.576f, 72.288f, 68.686f), 354.596f, "weapon_unarmed"),
				new GunrunData.Ent("a_m_y_epsilon_01", new Vector3(-690.4533f, 76.3671f, 54.8554f), 23.7977f, "weapon_unarmed"),
				new GunrunData.Ent("s_m_m_highsec_01", new Vector3(-697.0634f, 71.039f, 58.8734f), 359.1973f, "weapon_pistol"),
				new GunrunData.Ent("s_m_m_highsec_01", new Vector3(-666.7314f, 98.2226f, 54.8554f), 202.7967f, "weapon_pistol"),
				new GunrunData.Ent("a_m_y_epsilon_01", new Vector3(-670.3982f, 92.1167f, 54.8554f), 352.3976f, "weapon_unarmed"),
				new GunrunData.Ent("s_m_m_highsec_01", new Vector3(-711.2704f, 56.4375f, 68.6856f), 31.1986f, "weapon_pistol"),
				new GunrunData.Ent("s_m_m_highsec_01", new Vector3(-696.6024f, 56.8736f, 68.6856f), 52.1986f, "weapon_pistol")
			},
			Cargo = new Vector3[10]
			{
				new Vector3(-706.037f, 71.9896f, 68.6906f),
				new Vector3(-698.7879f, 59.4819f, 68.6906f),
				new Vector3(-694.0869f, 71.4397f, 59.3617f),
				new Vector3(-688.0873f, 80.3286f, 55.8244f),
				new Vector3(-704.835f, 70.1889f, 68.6813f),
				new Vector3(-697.4631f, 53.1259f, 68.6815f),
				new Vector3(-675.454f, 72.473f, 68.685f),
				new Vector3(-679.539f, 81.161f, 68.685f),
				new Vector3(-685.654f, 78.252f, 68.685f),
				new Vector3(-681.631f, 69.591f, 68.685f)
			}
		},
		new Place
		{
			Variant = 13,
			Loc = 14,
			Vehicles = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("mule", new Vector3(-401.8466f, 6379.912f, 12.9703f), 287.5984f),
				new GunrunData.Ent("mule", new Vector3(-391.3758f, 6381.695f, 13.1631f), 38.7981f)
			},
			Peds = new GunrunData.Ent[0],
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 13,
			Loc = 15,
			Vehicles = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("mule", new Vector3(1307.9705f, 6510.4595f, 18.9334f), 155.5974f),
				new GunrunData.Ent("mule", new Vector3(1313.2063f, 6512.0244f, 18.7545f), 171.1973f)
			},
			Peds = new GunrunData.Ent[0],
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 13,
			Loc = 16,
			Vehicles = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("mule", new Vector3(2042.0511f, 4725.894f, 40.4531f), 117.1967f),
				new GunrunData.Ent("mule", new Vector3(2033.4088f, 4721.5312f, 40.4334f), 115.3968f)
			},
			Peds = new GunrunData.Ent[0],
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 13,
			Loc = 17,
			Vehicles = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("mule", new Vector3(-2270.638f, 4283.808f, 44.877f), 48.7958f),
				new GunrunData.Ent("mule", new Vector3(-2268.0857f, 4287.9604f, 45.1511f), 238.1951f)
			},
			Peds = new GunrunData.Ent[0],
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 13,
			Loc = 18,
			Vehicles = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("mule", new Vector3(1274.4612f, 3160.5254f, 39.8807f), 253.5953f),
				new GunrunData.Ent("mule", new Vector3(1265.5695f, 3164.435f, 39.7985f), 240.3952f)
			},
			Peds = new GunrunData.Ent[0],
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 13,
			Loc = 19,
			Vehicles = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("mule", new Vector3(1304.9149f, 1451.2892f, 98.2596f), 183.3948f),
				new GunrunData.Ent("mule", new Vector3(1296.1133f, 1432.9905f, 99.1033f), 175.1951f)
			},
			Peds = new GunrunData.Ent[0],
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 13,
			Loc = 20,
			Vehicles = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("mule", new Vector3(-3174.8477f, 1205.0298f, 8.5478f), 354.1935f),
				new GunrunData.Ent("mule", new Vector3(-3173.6492f, 1214.3809f, 8.7268f), 354.5936f)
			},
			Peds = new GunrunData.Ent[0],
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 13,
			Loc = 21,
			Vehicles = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("mule", new Vector3(648.6086f, -1044.4624f, 21.1075f), 178.9931f),
				new GunrunData.Ent("mule", new Vector3(652.8605f, -1046.0258f, 21.3577f), 184.5931f)
			},
			Peds = new GunrunData.Ent[0],
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 13,
			Loc = 22,
			Vehicles = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("mule", new Vector3(605.8329f, -1709.2822f, 21.0144f), 355.593f),
				new GunrunData.Ent("mule", new Vector3(604.9275f, -1721.1699f, 20.3649f), 356.3931f)
			},
			Peds = new GunrunData.Ent[0],
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 13,
			Loc = 23,
			Vehicles = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("mule", new Vector3(1286.001f, -2561.8174f, 43.1652f), 325.3924f),
				new GunrunData.Ent("mule", new Vector3(1294.5327f, -2548.0015f, 42.657f), 176.5919f)
			},
			Peds = new GunrunData.Ent[0],
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 14,
			Loc = 3,
			Vehicles = new GunrunData.Ent[4]
			{
				new GunrunData.Ent("buzzard2", new Vector3(1076.655f, 2191.104f, 47.085f), 340.796f),
				new GunrunData.Ent("speedo", new Vector3(1104.629f, 2209.558f, 47.526f), 87.795f),
				new GunrunData.Ent("speedo", new Vector3(1162.039f, 2130.15f, 54.151f), 179.595f),
				new GunrunData.Ent("speedo", new Vector3(1146.468f, 2099.037f, 54.8f), 202.545f)
			},
			Peds = new GunrunData.Ent[15]
			{
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1093.78f, 2140.327f, 56.695f), 251.195f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1130.813f, 2124.792f, 54.556f), 268.595f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1127.52f, 2101.5f, 54.772f), 107.195f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1113.373f, 2182.493f, 44.535f), 38.197f, "weapon_carbinerifle", 0, -1),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1112.533f, 2183.417f, 44.568f), 216.797f, "weapon_carbinerifle", 0, -1),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1075.16f, 2193.236f, 47.259f), 37.795f, "weapon_carbinerifle", 3, -1),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1135.335f, 2191.693f, 78.33f), 353.195f, "weapon_rpg"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1123.011f, 2126.863f, 78.272f), 86.195f, "weapon_rpg", 0, -1),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1145.076f, 2102.481f, 54.8f), 198.394f, "weapon_carbinerifle", 0, -1),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1108.083f, 2209.375f, 47.907f), 82.594f, "weapon_carbinerifle", 2, -1),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1100.402f, 2161.894f, 52.415f), 292.394f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1131.636f, 2179.651f, 47.966f), 0.393f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1101.571f, 2096.392f, 53.158f), 336.192f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1126.184f, 2100.957f, 54.772f), 293.792f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(1163.853f, 2129.017f, 54.211f), 237.795f, "weapon_carbinerifle")
			},
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 14,
			Loc = 4,
			Vehicles = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("buzzard2", new Vector3(2748.92f, 1442.478f, 23.489f), 294.595f),
				new GunrunData.Ent("speedo", new Vector3(2765.959f, 1439.864f, 23.477f), 321.995f)
			},
			Peds = new GunrunData.Ent[15]
			{
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2715.271f, 1480.323f, 43.561f), 71.599f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2733.868f, 1424.111f, 23.489f), 52.798f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2732.957f, 1424.497f, 23.489f), 238.597f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2716.831f, 1502.566f, 41.253f), 160.997f, "weapon_carbinerifle", 0, -1),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2715.288f, 1462.307f, 23.501f), 272.397f, "weapon_carbinerifle", 0, -1),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2716.252f, 1462.303f, 23.501f), 94.995f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2722.413f, 1510.587f, 43.561f), 135.795f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2741.34f, 1556.582f, 39.338f), 249.594f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2719.455f, 1539.602f, 49.536f), 107.395f, "weapon_rpg"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2729.297f, 1529.243f, 39.337f), 70.195f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2733.219f, 1580.919f, 65.543f), 345.197f, "weapon_rpg"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2729.475f, 1574.6906f, 49.5362f), 73.996f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2740.005f, 1543.623f, 49.692f), 339.196f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2749.464f, 1445.561f, 23.489f), 147.395f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(2764.94f, 1441.234f, 23.449f), 260.795f, "weapon_carbinerifle")
			},
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 14,
			Loc = 5,
			Vehicles = new GunrunData.Ent[5]
			{
				new GunrunData.Ent("kuruma", new Vector3(-1558.417f, 110.348f, 55.78f), 90.398f),
				new GunrunData.Ent("kuruma", new Vector3(-1525.604f, 91.675f, 55.538f), 246.598f),
				new GunrunData.Ent("kuruma", new Vector3(-1523.906f, 97.249f, 55.672f), 29.198f),
				new GunrunData.Ent("supervolito", new Vector3(-1575.068f, 92.26f, 57.675f), 316.795f),
				new GunrunData.Ent("supervolito", new Vector3(-1524.365f, 74.045f, 60.314f), 277.795f)
			},
			Peds = new GunrunData.Ent[15]
			{
				new GunrunData.Ent("g_m_m_korboss_01", new Vector3(-1558.803f, 108.016f, 55.78f), 75.199f, "weapon_carbinerifle"),
				new GunrunData.Ent("g_m_m_korboss_01", new Vector3(-1560.034f, 108.345f, 55.78f), 269.798f, "weapon_carbinerifle"),
				new GunrunData.Ent("g_m_m_korboss_01", new Vector3(-1547.337f, 115.781f, 55.78f), 49.198f, "weapon_carbinerifle"),
				new GunrunData.Ent("g_m_m_korboss_01", new Vector3(-1584.318f, 81.096f, 58.21f), 331.597f, "weapon_carbinerifle", 0, -1),
				new GunrunData.Ent("g_m_m_korboss_01", new Vector3(-1538.719f, 126.825f, 55.78f), 66.998f, "weapon_carbinerifle", 0, -1),
				new GunrunData.Ent("g_m_m_korboss_01", new Vector3(-1537.634f, 122.583f, 63.544f), 90.398f, "weapon_rpg", 3, -1),
				new GunrunData.Ent("g_m_m_korboss_01", new Vector3(-1525.2184f, 75.4085f, 60.314f), 178.5978f, "weapon_carbinerifle"),
				new GunrunData.Ent("g_m_m_korboss_01", new Vector3(-1570.808f, 114.973f, 58.179f), 134.998f, "weapon_carbinerifle"),
				new GunrunData.Ent("g_m_m_korboss_01", new Vector3(-1541.0206f, 66.5022f, 56.5391f), 147.9965f, "weapon_carbinerifle"),
				new GunrunData.Ent("g_m_m_korboss_01", new Vector3(-1570.878f, 126.969f, 57.281f), 165.998f, "weapon_carbinerifle"),
				new GunrunData.Ent("g_m_m_korboss_01", new Vector3(-1541.314f, 65.5921f, 56.5391f), 332.9967f, "weapon_carbinerifle"),
				new GunrunData.Ent("g_m_m_korboss_01", new Vector3(-1583.789f, 82.004f, 58.21f), 148.597f, "weapon_carbinerifle"),
				new GunrunData.Ent("g_m_m_korboss_01", new Vector3(-1552.523f, 84.412f, 60.313f), 138.795f, "weapon_rpg"),
				new GunrunData.Ent("g_m_m_korboss_01", new Vector3(-1575.14f, 94.819f, 57.568f), 218.595f, "weapon_carbinerifle"),
				new GunrunData.Ent("g_m_m_korboss_01", new Vector3(-1499.468f, 102.278f, 54.574f), 226.198f, "weapon_carbinerifle")
			},
			Cargo = new Vector3[0]
		},
		new Place
		{
			Variant = 26,
			Loc = 51,
			Vehicles = new GunrunData.Ent[1]
			{
				new GunrunData.Ent("slamvan2", new Vector3(-1783.8888f, -854.4708f, 6.8299f), 234.5997f)
			},
			Peds = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(-1790.93f, -850.3152f, 6.7606f), 230.7424f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(-1789.3066f, -851.5523f, 6.8008f), 50.3422f, "weapon_pumpshotgun")
			},
			Cargo = new Vector3[2]
			{
				new Vector3(-1784.0635f, -850.1891f, 6.8085f),
				new Vector3(-1789.1035f, -853.5162f, 6.7837f)
			}
		},
		new Place
		{
			Variant = 26,
			Loc = 52,
			Vehicles = new GunrunData.Ent[1]
			{
				new GunrunData.Ent("slamvan2", new Vector3(616.0158f, -536.3337f, 14.2045f), 347.799f)
			},
			Peds = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(612.6701f, -542.7713f, 14.2353f), 287.7988f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(614.1082f, -542.3696f, 14.2096f), 98.5984f, "weapon_pumpshotgun")
			},
			Cargo = new Vector3[2]
			{
				new Vector3(612.77f, -538.2505f, 14.2585f),
				new Vector3(616.9852f, -540.8159f, 14.1693f)
			}
		},
		new Place
		{
			Variant = 26,
			Loc = 53,
			Vehicles = new GunrunData.Ent[1]
			{
				new GunrunData.Ent("slamvan2", new Vector3(1738.927f, -1558.6775f, 111.657f), 140.5976f)
			},
			Peds = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(1744.527f, -1552.651f, 111.641f), 177.199f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(1744.609f, -1553.903f, 111.645f), 357.799f, "weapon_pumpshotgun")
			},
			Cargo = new Vector3[2]
			{
				new Vector3(1743.5668f, -1556.5587f, 111.6542f),
				new Vector3(1742.1045f, -1553.3013f, 111.6492f)
			}
		},
		new Place
		{
			Variant = 26,
			Loc = 54,
			Vehicles = new GunrunData.Ent[1]
			{
				new GunrunData.Ent("slamvan2", new Vector3(-3289.2593f, 986.4471f, 2.5968f), 145.5968f)
			},
			Peds = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(-3286.9302f, 994.4673f, 2.4803f), 103.3963f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(-3288.4001f, 994.0409f, 2.3186f), 291.196f, "weapon_pumpshotgun")
			},
			Cargo = new Vector3[2]
			{
				new Vector3(-3285.797f, 989.0798f, 3.0015f),
				new Vector3(-3284.0188f, 989.4413f, 3.2194f)
			}
		},
		new Place
		{
			Variant = 26,
			Loc = 55,
			Vehicles = new GunrunData.Ent[1]
			{
				new GunrunData.Ent("slamvan2", new Vector3(2529.63f, 1026.5852f, 76.1964f), 352.9966f)
			},
			Peds = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(2525.7617f, 1027.0326f, 76.432f), 202.112f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(2526.5225f, 1025.3094f, 76.4609f), 24.5119f, "weapon_pumpshotgun")
			},
			Cargo = new Vector3[2]
			{
				new Vector3(2527.5244f, 1022.5158f, 76.52f),
				new Vector3(2523.115f, 1023.6847f, 76.7563f)
			}
		},
		new Place
		{
			Variant = 26,
			Loc = 56,
			Vehicles = new GunrunData.Ent[1]
			{
				new GunrunData.Ent("slamvan2", new Vector3(2428.6138f, 1469.3f, 37.8038f), 39.3946f)
			},
			Peds = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(2432.6914f, 1466.1274f, 37.3969f), 148.5952f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(2432.2397f, 1464.6962f, 37.513f), 343.3949f, "weapon_pumpshotgun")
			},
			Cargo = new Vector3[2]
			{
				new Vector3(2429.7095f, 1464.3807f, 37.8687f),
				new Vector3(2434.1326f, 1467.6989f, 37.1543f)
			}
		},
		new Place
		{
			Variant = 26,
			Loc = 57,
			Vehicles = new GunrunData.Ent[1]
			{
				new GunrunData.Ent("slamvan2", new Vector3(1357.5342f, 1408.5576f, 102.2637f), 118.7941f)
			},
			Peds = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(1362.6135f, 1411.7999f, 102.3359f), 252.3936f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(1363.9839f, 1411.3595f, 102.3687f), 71.7935f, "weapon_pumpshotgun")
			},
			Cargo = new Vector3[2]
			{
				new Vector3(1362.0426f, 1408.2795f, 102.3434f),
				new Vector3(1360.7832f, 1412.739f, 102.2822f)
			}
		},
		new Place
		{
			Variant = 26,
			Loc = 58,
			Vehicles = new GunrunData.Ent[1]
			{
				new GunrunData.Ent("slamvan2", new Vector3(308.9504f, 2425.6035f, 46.4931f), 124.9933f)
			},
			Peds = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(315.1063f, 2424.0776f, 47.2845f), 280.393f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(316.2569f, 2424.4243f, 47.3108f), 111.9926f, "weapon_pumpshotgun")
			},
			Cargo = new Vector3[2]
			{
				new Vector3(312.7105f, 2428.318f, 46.6684f),
				new Vector3(315.7248f, 2421.8354f, 47.6608f)
			}
		},
		new Place
		{
			Variant = 26,
			Loc = 59,
			Vehicles = new GunrunData.Ent[1]
			{
				new GunrunData.Ent("slamvan2", new Vector3(1198.3041f, 3074.848f, 39.9078f), 248.8422f)
			},
			Peds = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(1191.4181f, 3078.1978f, 39.9078f), 292.0419f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(1192.7694f, 3078.74f, 39.9078f), 112.0414f, "weapon_pumpshotgun")
			},
			Cargo = new Vector3[2]
			{
				new Vector3(1195.0182f, 3078.152f, 39.909f),
				new Vector3(1192.868f, 3075.707f, 39.909f)
			}
		},
		new Place
		{
			Variant = 26,
			Loc = 60,
			Vehicles = new GunrunData.Ent[1]
			{
				new GunrunData.Ent("slamvan2", new Vector3(98.7975f, 3660.0198f, 38.755f), 77.7349f)
			},
			Peds = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(107.5576f, 3655.8435f, 38.7549f), 308.1346f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(108.8687f, 3656.7449f, 38.7072f), 127.5342f, "weapon_pumpshotgun")
			},
			Cargo = new Vector3[2]
			{
				new Vector3(103.6748f, 3658.6477f, 38.756f),
				new Vector3(108.3548f, 3659.7373f, 38.7445f)
			}
		},
		new Place
		{
			Variant = 26,
			Loc = 61,
			Vehicles = new GunrunData.Ent[1]
			{
				new GunrunData.Ent("slamvan2", new Vector3(1010.7133f, 4354.9756f, 42.2786f), 239.7339f)
			},
			Peds = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(1006.0247f, 4355.015f, 42.917f), 340.1346f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(1006.497f, 4356.051f, 42.8266f), 150.9342f, "weapon_pumpshotgun")
			},
			Cargo = new Vector3[2]
			{
				new Vector3(1006.9199f, 4352.676f, 42.8155f),
				new Vector3(1005.2342f, 4357.577f, 42.9967f)
			}
		},
		new Place
		{
			Variant = 26,
			Loc = 62,
			Vehicles = new GunrunData.Ent[1]
			{
				new GunrunData.Ent("slamvan2", new Vector3(2031.4851f, 4787.4937f, 40.7912f), 267.9337f)
			},
			Peds = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(2025.517f, 4787.821f, 40.7012f), 313.933f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(2026.6233f, 4788.78f, 40.7303f), 131.5326f, "weapon_pumpshotgun")
			},
			Cargo = new Vector3[2]
			{
				new Vector3(2023.9475f, 4788.623f, 40.6078f),
				new Vector3(2026.594f, 4791.573f, 40.6569f)
			}
		},
		new Place
		{
			Variant = 26,
			Loc = 63,
			Vehicles = new GunrunData.Ent[1]
			{
				new GunrunData.Ent("slamvan2", new Vector3(2649.1694f, 4236.36f, 43.3915f), 128.9334f)
			},
			Peds = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(2653.9087f, 4232.7793f, 42.3191f), 281.9332f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(2655.4548f, 4232.901f, 42.2673f), 91.1332f, "weapon_pumpshotgun")
			},
			Cargo = new Vector3[2]
			{
				new Vector3(2652.6838f, 4238.966f, 43.3375f),
				new Vector3(2654.485f, 4235.0063f, 42.4772f)
			}
		},
		new Place
		{
			Variant = 26,
			Loc = 64,
			Vehicles = new GunrunData.Ent[1]
			{
				new GunrunData.Ent("slamvan2", new Vector3(769.3394f, 6585.5645f, 1.3929f), 276.5425f)
			},
			Peds = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(758.6412f, 6588.3745f, 1.3421f), 225.542f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(759.8186f, 20695f / (float)Math.PI, 1.3243f), 46.5419f, "weapon_pumpshotgun")
			},
			Cargo = new Vector3[2]
			{
				new Vector3(764.2339f, 6586.0654f, 1.3567f),
				new Vector3(763.3056f, 6583.923f, 1.3745f)
			}
		},
		new Place
		{
			Variant = 26,
			Loc = 65,
			Vehicles = new GunrunData.Ent[1]
			{
				new GunrunData.Ent("slamvan2", new Vector3(-339.9335f, 6457.4297f, 1.0282f), 130.3411f)
			},
			Peds = new GunrunData.Ent[2]
			{
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(-335.4713f, 6464.469f, 1.0265f), 64.7406f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_y_lost_01", new Vector3(-336.8973f, 6464.6035f, 1.0551f), 255.5403f, "weapon_pumpshotgun")
			},
			Cargo = new Vector3[2]
			{
				new Vector3(-334.1346f, 6462.803f, 1.0304f),
				new Vector3(-336.6118f, 6460.749f, 0.9864f)
			}
		},
		new Place
		{
			Variant = 1,
			Loc = 30,
			Vehicles = new GunrunData.Ent[0],
			Peds = new GunrunData.Ent[4]
			{
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2573.1538f, 6181.2007f, 162.424f), 116.9998f),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2572.915f, 6175.194f, 162.9417f), 167.6f),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2579.1562f, 6174.752f, 163.3838f), 356.799f),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2562.8848f, 6177.633f, 162.5126f), 267.399f)
			},
			Cargo = new Vector3[1]
			{
				new Vector3(2568.906f, 6169.397f, 159.77f)
			},
			Air = new string[4] { "maverick", "maverick", "buzzard2", "buzzard2" }
		},
		new Place
		{
			Variant = 1,
			Loc = 31,
			Vehicles = new GunrunData.Ent[0],
			Peds = new GunrunData.Ent[4]
			{
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(-399.4203f, 5842.636f, 45.4566f), 168.199f),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(-408.8625f, 5813.502f, 53.2642f), 13.2f),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(-401.2626f, 5811.197f, 53.2378f), 13.2f),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(-407.1889f, 5802.803f, 54.5755f), 139.1999f)
			},
			Cargo = new Vector3[1]
			{
				new Vector3(-405.815f, 5808.422f, 53.815f)
			},
			Air = new string[4] { "maverick", "maverick", "buzzard2", "buzzard2" }
		},
		new Place
		{
			Variant = 1,
			Loc = 32,
			Vehicles = new GunrunData.Ent[0],
			Peds = new GunrunData.Ent[4]
			{
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2817.8054f, -1461.092f, 9.0637f), 209.2971f),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2786.5566f, -1505.1354f, 7.6518f), 352.5977f),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2799.5942f, -1517.7476f, 6.9735f), 111.5975f),
				new GunrunData.Ent("g_m_y_mexgang_01", new Vector3(2805.5874f, -1510.6223f, 8.2916f), 244.7971f)
			},
			Cargo = new Vector3[1]
			{
				new Vector3(2791.9495f, -1512.5062f, 16.0495f)
			},
			Air = new string[4] { "maverick", "maverick", "buzzard2", "buzzard2" }
		},
		new Place
		{
			Variant = 10,
			Loc = 39,
			Vehicles = new GunrunData.Ent[0],
			Peds = new GunrunData.Ent[20]
			{
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-180.8231f, -992.3263f, 253.357f), 271.7958f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-160.3267f, -989.1707f, 253.1315f), 157.998f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-171.43f, -963.765f, 253.357f), 341.797f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-162.1393f, -993.4059f, 253.1315f), 200.797f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-161.374f, -994.5391f, 253.1315f), 27.797f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-176.8964f, -1005.3085f, 253.1315f), 72.1969f, "weapon_pumpshotgun"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-159.4269f, -1014.7977f, 253.1315f), 212.7957f, "weapon_pumpshotgun"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-160.9709f, -1015.3647f, 253.1315f), 246.1948f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-142.074f, -966.156f, 253.131f), 23.996f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-142.934f, -964.597f, 253.131f), 205.196f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-151.773f, -942.141f, 253.131f), 201.195f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-152.801f, -960.127f, 253.131f), 107.995f, "weapon_pumpshotgun"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-143.803f, -974.004f, 253.131f), 257.193f, "weapon_pumpshotgun"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-152.268f, -1004.254f, 253.131f), 313.993f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-147.1f, -994.49f, 260.852f), 161.193f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-152.819f, -985.958f, 253.131f), 46.992f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-148.619f, -951.681f, 253.131f), 269.592f, "weapon_pistol"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-147.133f, -951.752f, 253.131f), 80.392f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-170.741f, -980.019f, 253.131f), 196.191f, "weapon_pumpshotgun"),
				new GunrunData.Ent("g_m_m_armgoon_01", new Vector3(-154.076f, -984.87f, 253.131f), 226.792f, "weapon_pistol")
			},
			Cargo = new Vector3[6]
			{
				new Vector3(-177.9828f, -1005.0557f, 253.1313f),
				new Vector3(-159.7218f, -1016.6276f, 253.1313f),
				new Vector3(-162.8824f, -991.1367f, 253.1313f),
				new Vector3(-168.6418f, -979.2914f, 253.1313f),
				new Vector3(-156.0735f, -962.7341f, 253.1313f),
				new Vector3(-154.6575f, -955.2259f, 253.1313f)
			},
			Air = new string[4] { "frogger", "frogger", "frogger", "buzzard2" }
		},
		new Place
		{
			Variant = 10,
			Loc = 40,
			Vehicles = new GunrunData.Ent[0],
			Peds = new GunrunData.Ent[20]
			{
				new GunrunData.Ent("g_m_y_korlieut_01", new Vector3(449.462f, -262.52f, 70.238f), 161.598f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_y_korlieut_01", new Vector3(442.651f, -261.782f, 70.247f), 357.197f, "weapon_pistol"),
				new GunrunData.Ent("g_m_y_korlieut_01", new Vector3(423.16f, -259.255f, 70.25f), 20.397f, "weapon_pistol"),
				new GunrunData.Ent("g_m_y_korlieut_01", new Vector3(422.516f, -258.425f, 70.251f), 211.197f, "weapon_pumpshotgun"),
				new GunrunData.Ent("g_m_y_korlieut_01", new Vector3(414.287f, -236.019f, 73.251f), 101.595f, "weapon_pistol"),
				new GunrunData.Ent("g_m_y_korlieut_01", new Vector3(442.547f, -260.569f, 70.247f), 173.195f, "weapon_pumpshotgun"),
				new GunrunData.Ent("g_m_y_korlieut_01", new Vector3(453.584f, -259.089f, 73.807f), 114.796f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_y_korlieut_01", new Vector3(401.521f, -242.696f, 73.252f), 206.195f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_y_korlieut_01", new Vector3(439.391f, -268.246f, 70.245f), 204.996f, "weapon_pistol"),
				new GunrunData.Ent("g_m_y_korlieut_01", new Vector3(431.611f, -266.863f, 70.249f), 157.996f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_y_korlieut_01", new Vector3(407.7993f, -248.8011f, 71.4987f), 247.396f, "weapon_pumpshotgun"),
				new GunrunData.Ent("g_m_y_korlieut_01", new Vector3(446.305f, -267.281f, 70.238f), 286.595f, "weapon_pistol"),
				new GunrunData.Ent("g_m_y_korlieut_01", new Vector3(447.542f, -266.996f, 70.238f), 103.995f, "weapon_pistol"),
				new GunrunData.Ent("g_m_y_korlieut_01", new Vector3(412.912f, -236.345f, 73.251f), 281.994f, "weapon_pumpshotgun"),
				new GunrunData.Ent("g_m_y_korlieut_01", new Vector3(446.86f, -272.326f, 73.807f), 13.994f, "weapon_pistol"),
				new GunrunData.Ent("g_m_y_korlieut_01", new Vector3(402.363f, -243.797f, 73.252f), 27.593f, "weapon_pistol"),
				new GunrunData.Ent("g_m_y_korlieut_01", new Vector3(421.379f, -249.522f, 73.251f), 175.595f, "weapon_pumpshotgun"),
				new GunrunData.Ent("g_m_y_korlieut_01", new Vector3(406.669f, -258.085f, 70.24f), 335.194f, "weapon_pistol"),
				new GunrunData.Ent("g_m_y_korlieut_01", new Vector3(430.744f, -253.762f, 70.253f), 166.595f, "weapon_assaultrifle"),
				new GunrunData.Ent("g_m_y_korlieut_01", new Vector3(399.449f, -248.934f, 73.252f), 105.994f, "weapon_pistol")
			},
			Cargo = new Vector3[6]
			{
				new Vector3(448.6235f, -263.3119f, 70.2381f),
				new Vector3(418.2304f, -261.1306f, 70.2553f),
				new Vector3(419.9077f, -245.4991f, 73.2511f),
				new Vector3(399.3304f, -251.4556f, 73.2518f),
				new Vector3(410.1058f, -258.8917f, 70.2394f),
				new Vector3(441.1131f, -268.1046f, 70.2421f)
			},
			Air = new string[4] { "supervolito2", "supervolito2", "buzzard2", "buzzard2" }
		},
		new Place
		{
			Variant = 10,
			Loc = 41,
			Vehicles = new GunrunData.Ent[0],
			Peds = new GunrunData.Ent[20]
			{
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(273.69f, 218.698f, 136.757f), 286.395f, "weapon_assaultshotgun"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(275.351f, 219.248f, 136.757f), 106.195f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(306.293f, 294.227f, 131.091f), 109.394f, "weapon_pistol"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(300.332f, 268.405f, 131.091f), 340.994f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(284.686f, 283.326f, 131.091f), 37.794f, "weapon_pistol"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(283.728f, 284.528f, 131.091f), 215.593f, "weapon_pistol"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(254.6654f, 265.5165f, 136.7574f), 173.1915f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(282.549f, 294.187f, 131.091f), 15.593f, "weapon_pistol"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(260.601f, 256.865f, 136.757f), 98.792f, "weapon_assaultshotgun"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(258.817f, 256.414f, 136.757f), 296.192f, "weapon_pistol"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(261.207f, 212.967f, 136.757f), 66.392f, "weapon_pistol"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(275.37f, 265.657f, 136.757f), 333.991f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(290.703f, 247.523f, 122.819f), 16.19f, "weapon_pistol"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(289.878f, 249.024f, 122.819f), 204.59f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(283.138f, 240.139f, 127.398f), 287.79f, "weapon_assaultshotgun"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(277.176f, 201.076f, 136.757f), 234.39f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(261.957f, 251.711f, 136.757f), 167.592f, "weapon_carbinerifle"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(286.243f, 228.271f, 136.757f), 247.192f, "weapon_pistol"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(296.809f, 305.152f, 131.091f), 158.792f, "weapon_assaultshotgun"),
				new GunrunData.Ent("mp_g_m_pros_01", new Vector3(304.936f, 293.503f, 131.091f), 286.59f, "weapon_carbinerifle")
			},
			Cargo = new Vector3[6]
			{
				new Vector3(274.817f, 221.791f, 136.757f),
				new Vector3(260.35f, 215.605f, 136.757f),
				new Vector3(289.6048f, 252.6826f, 122.8194f),
				new Vector3(254.2712f, 254.6904f, 136.7573f),
				new Vector3(263.6f, 262.96f, 136.757f),
				new Vector3(281.949f, 295.837f, 131.091f)
			},
			Air = new string[4] { "buzzard", "buzzard", "buzzard2", "buzzard2" }
		},
		new Place
		{
			Variant = 4,
			Loc = 0,
			Vehicles = new GunrunData.Ent[0],
			Peds = new GunrunData.Ent[0],
			Cargo = new Vector3[0],
			Air = new string[3] { "cargoplane", "cargoplane", "cargoplane" },
			Flying = true
		}
	};
}
