using System;
using GTA.Math;

namespace GssiLife;

internal static class YachtData
{
	internal const int Count = 36;
	internal const int RefIndex = 36;
	internal const int MetaBlock = 5;
	internal const float CreateDistance = 1000f;

	internal const string HullModel = "APA_MP_APA_YACHT";
	internal const string InteriorType = "apa_mpapa_yacht";
	internal const string WindowModel = "APA_MP_APA_YACHT_WIN";

	internal const int RoleCaptain = 467;
	internal const int RoleBridgeIn = 520;
	internal const int RoleBridgeOut = 521;
	internal const int RoleDoor = 526;
	internal const int RoleEnterA1 = 583, RoleEnterA2 = 584;
	internal const int RoleEnterB1 = 516, RoleEnterB2 = 517;
	internal const int RoleExit1 = 518, RoleExit2 = 519;
	internal const int RoleJacuzziSeat = 485;

	internal static readonly string[] ModelNames = { "Orion", "Pisces", "Aquarius" };
	internal static readonly string[] FittingNames = { "Хром (Chrome)", "Золото (Gold)" };
	internal static readonly string[] LightNames = { "Presidential Gold", "Presidential Blue", "Presidential Rose", "Presidential Green", "Vivacious Gold", "Vivacious Blue", "Vivacious Rose", "Vivacious Green" };
	internal static readonly string[] ColourNames = { "Pacific", "Azure", "Nautical", "Continental", "Battleship", "Intrepid", "Uniform", "Classico", "Mediterranean", "Command", "Mariner", "Ruby", "Vintage", "Pristine", "Merchant", "Voyager" };

	internal static readonly int[] ModelPrice = { 6000000, 7000000, 8000000 };
	internal static readonly int[] ModelModPrice = { 500000, 1000000, 2000000 };
	internal static readonly int[] FittingPrice = { 100000, 750000 };
	internal static readonly int[] LightPrice = { 350000, 315000, 330000, 300000, 600000, 525000, 550000, 500000 };
	internal static readonly int[] ColourPrice = { 100000, 300000, 135000, 450000, 475000, 635000, 315000, 620000, 365000, 495000, 170000, 340000, 425000, 220000, 195000, 650000 };
	internal const int FlagPrice = 25000;
	internal const int NamePrice = 250000;
	internal const int MovePrice = 25000;

	internal const int FreeLight = 3;

	internal static readonly string[] ZoneNames = { "Норт-Чумаш", "Лаго-Занкудо", "Пасифик-Блаффс", "Веспуччи-Бич", "Аэропорт Лос-Сантоса", "Терминал", "Паломино-Хайлендс", "Горы Татавиам", "Хребет Сан-Шаньски", "Гора Гордо", "Прокопио-Бич", "Палето-Бэй" };

	internal static int[] ZoneLocations(int zone)
	{
		if (zone == 0) return new[] { 3, 4, 5 };
		if (zone == 1) return new[] { 0, 1, 2 };
		int first = zone * 3;
		return new[] { first, first + 1, first + 2 };
	}

	internal static int ZoneOf(int loc)
	{
		if (loc >= 3 && loc <= 5) return 0;
		if (loc >= 0 && loc <= 2) return 1;
		return Math.Max(0, Math.Min(11, loc / 3));
	}

	internal static string[] OptionModels(int model)
	{
		switch (model)
		{
			case 0: return new[] { "APA_MP_APA_YACHT_OPTION1", "APA_MP_APA_YACHT_OPTION1_COLA" };
			case 1: return new[] { "APA_MP_APA_YACHT_OPTION2", "APA_MP_APA_YACHT_OPTION2_COLA", "APA_MP_APA_YACHT_OPTION2_COLB" };
			default: return new[] { "APA_MP_APA_YACHT_OPTION3", "APA_MP_APA_YACHT_OPTION3_COLA", "APA_MP_APA_YACHT_OPTION3_COLB", "APA_MP_APA_YACHT_OPTION3_COLC", "APA_MP_APA_YACHT_OPTION3_COLD", "APA_MP_APA_YACHT_OPTION3_COLE" };
		}
	}

	internal static string LightModel(int model, int light)
	{
		string[] l = { "L1A", "L1B", "L1C", "L1D", "L2A", "L2B", "L2C", "L2D" };
		return "APA_MP_APA_Y" + (Clamp(model, 0, 2) + 1) + "_" + l[Clamp(light, 0, 7)];
	}

	internal static string RailModel(int model, int fitting)
	{
		return "APA_MP_APA_YACHT_O" + (Clamp(model, 0, 2) + 1) + "_RAIL_" + (fitting == 1 ? "B" : "A");
	}

	internal const string RadarModel = "APA_MP_APA_YACHT_RADAR_01A";
	internal const string JacuzziModel = "APA_MP_APA_YACHT_JACUZZI_RIPPLE1";
	internal const string FlagBase = "PROP_GOLF_BALL";

	internal static string DoorModel(int fitting) => fitting == 0 ? "APA_MP_APA_YACHT_DOOR" : "APA_MP_APA_YACHT_DOOR2";

	internal static void Radar(int model, int i, out Vector3 off, out float heading)
	{
		float[][] p =
		{
			new[] { 0.953125f, -2.17139f, 9.60403f, 90f, 1.27979f, -1.99268f, 13.4305f, -180f, 5.48218f, -1.98486f, 18.1568f, -90f },
			new[] { -2.24878f, -1.99268f, 17.32f, -90f, 1.6189f, -1.99268f, 14.0505f, -180f, 7.63501f, -1.99268f, 10.3491f, 90f },
			new[] { 10.8328f, -1.99268f, 9.85299f, 90f, -0.226318f, -1.96289f, 12.8964f, 180f, -15.052f, -1.99463f, 9.06741f, 90f }
		};
		float[] a = p[Clamp(model, 0, 2)];
		off = new Vector3(a[i * 4], a[i * 4 + 1], a[i * 4 + 2]);
		heading = a[i * 4 + 3];
	}

	internal static readonly Vector3 JacuzziOffset = new Vector3(-50.8065f, -1.98013f, 0.136816f);
	internal static readonly Vector3 FlagOffset = new Vector3(-0.14f, -58.1f, -3.38f);
	internal static readonly Vector3 FlagRotation = new Vector3(49.68f, 0f, 0f);

	internal static readonly string[] Flags = { "SCOTLAND_YT", "US_YT", "FRANCE", "ITALY", "SWEDEN", "ARGENTINA", "EU_YT", "FINLAND", "NETHERLANDS", "PORTUGAL", "SOUTHKOREA", "AUSTRALIA", "GERMAN_YT", "SWITZERLAND", "BELGIUM", "TURKEY", "CHINA", "HUNGARY", "NEWZEALAND", "PUERTORICO", "BRAZIL", "JAPAN_YT", "JAMAICA", "MEXICO_YT", "IRELAND", "CROATIA", "ISRAEL", "NIGERIA", "SLOVAKIA", "SPAIN", "COLOMBIA", "AUSTRIA", "WALES", "CZECHREP", "LSTEIN", "PALESTINE", "SOUTHAFRICA", "CANADA_YT", "UK_YT", "NORWAY", "RUSSIA_YT", "ENGLAND", "DENMARK", "MALTA", "POLAND", "SLOVENIA" };

	internal static string FlagModel(int flag) => flag < 0 || flag >= Flags.Length ? null : "APA_PROP_FLAG_" + Flags[flag];

	internal static readonly string[] VehModels = { "SUPERVOLITO2", "DINGHY4", "SEASHARK3", "SEASHARK3", "TORO2", "SEASHARK3", "SEASHARK3" };
	internal static readonly float[] VehSpots =
	{
		-0.2508f, -32.3f, 0.8727f, 0f,
		11.25f, -55.8404f, -11f, 340.8939f,
		6.75f, -63f, -11f, 206.26f,
		4.5f, -63f, -11f, 206.26f,
		-11.25f, -55.8404f, -11f, 20f,
		-4.5f, -63f, -11f, 153.7463f,
		-6.75f, -63f, -11f, 153.7463f
	};

	internal const string CaptainModel = "MP_M_BOATSTAFF_01";
	internal const string CaptainDict = "ANIM@AMB@YACHT@CAPTAIN@";
	internal static string JacuzziDict(int seat) => "anim@amb@yacht@jacuzzi@seated@male@variation_0" + (seat % 5 + 1) + "@";

	internal static int Clamp(int v, int lo, int hi) => v < lo ? lo : (v > hi ? hi : v);

	internal static Vector3 AnchorPos(int i) => new Vector3(Anchor[i * 4], Anchor[i * 4 + 1], Anchor[i * 4 + 2]);
	internal static float AnchorHeading(int i) => Anchor[i * 4 + 3];
	internal static Vector3 HullPos(int i) => new Vector3(Hull[i * 4], Hull[i * 4 + 1], Hull[i * 4 + 2]);
	internal static float HullHeading(int i) => Hull[i * 4 + 3];
	internal static Vector3 ShorePos(int i) => new Vector3(Shore[i * 4], Shore[i * 4 + 1], Shore[i * 4 + 2]);
	internal static float ShoreHeading(int i) => Shore[i * 4 + 3];

	internal static float FrameHeading(int i) => AnchorHeading(i) + 90.005f;
	internal static Vector3 FramePos(int i) => AnchorPos(i) + RotZ(new Vector3(0.08f, -17.998f, 0.701f), FrameHeading(i));

	internal static Vector3 FromFrame(int i, Vector3 off) => FramePos(i) + RotZ(off, FrameHeading(i));

	internal static Vector3 FromHull(int i, Vector3 off) => HullPos(i) + RotZ(off, HullHeading(i));

	internal static Vector3 RotZ(Vector3 v, float deg)
	{
		double r = deg * Math.PI / 180.0, c = Math.Cos(r), s = Math.Sin(r);
		return new Vector3((float)(v.X * c - v.Y * s), (float)(v.X * s + v.Y * c), v.Z);
	}

	internal static float Wrap(float h)
	{
		while (h > 180f) h -= 360f;
		while (h < -180f) h += 360f;
		return h;
	}

	internal static int NearestZone(Vector3 p)
	{
		int best = 3;
		float bd = float.MaxValue;
		for (int z = 0; z < 12; z++)
		{
			Vector3 c = Vector3.Zero;
			foreach (int l in ZoneLocations(z)) c += AnchorPos(l);
			c /= 3f;
			float d = new Vector2(c.X - p.X, c.Y - p.Y).Length();
			if (d < bd) { bd = d; best = z; }
		}
		return best;
	}

	internal static readonly float[] Anchor = {
		-3555.1155f, 1473.0128f, 9.7027f, 57f,
		-3147.0488f, 2827.088f, 9.7027f, -88f,
		-3277.473f, 2159.8499f, 9.7027f, -93f,
		-2822.4194f, 4054.8396f, 9.7027f, 72f,
		-3249.849f, 3704.6814f, 9.7027f, -98f,
		-2383.1934f, 4685.0034f, 9.7027f, 47f,
		-3224.6863f, -215.9825f, 9.7027f, -3f,
		-3447.8765f, 291.9275f, 9.7027f, 97f,
		-2713.098f, -528.3185f, 9.7027f, -33f,
		-1981.6182f, -1537.2692f, 9.7027f, 142f,
		-2100.817f, -2533.2332f, 9.7027f, -143f,
		-1599.6425f, -1891.2773f, 9.7027f, 112f,
		-733.6151f, -3916.9846f, 9.7027f, -168f,
		-363.3534f, -3568.56f, 9.7027f, 57f,
		-1478.436f, -3753.5378f, 9.7027f, -18f,
		1535.974f, -3061.8774f, 9.7027f, 62f,
		2471.4185f, -2430.9297f, 9.7027f, 12f,
		2067.3708f, -2813.0103f, 9.7027f, -148f,
		3021.0881f, -1513.6022f, 9.7027f, 72f,
		3025.9556f, -704.3854f, 9.7027f, -98f,
		2961.8628f, -2007.6315f, 9.7027f, 47f,
		3398.1694f, 1958.5214f, 9.7027f, 77f,
		3428.6812f, 1202.0597f, 9.7027f, -148f,
		3787.8298f, 2567.8838f, 9.7027f, -93f,
		4235.9463f, 4004.2522f, 9.7027f, -118f,
		4245.1514f, 4595.375f, 9.7027f, -68f,
		4209.057f, 3392.7053f, 9.7027f, -98f,
		3738.8098f, 5768.2524f, 9.7027f, -43f,
		3472.9656f, 6315.245f, 9.7027f, -23f,
		3693.4683f, 5194.6587f, 9.7027f, 122f,
		572.9806f, 7142.138f, 9.7027f, -58f,
		2024.036f, 6907.536f, 9.7027f, -173f,
		1377.2958f, 6863.2305f, 9.7027f, -3f,
		-1169.3605f, 6000.214f, 9.7027f, -88f,
		-759.2205f, 6573.955f, 9.7027f, -153f,
		-373.8432f, 6964.86f, 9.7027f, -108f,
		-1478.436f, -3753.5378f, 9.7027f, -18f,
	};

	internal static readonly float[] Hull = {
		-3542.82f, 1488.25f, 5.42995f, -123.045f,
		-3148.38f, 2807.55f, 5.42995f, 91.955f,
		-3280.5f, 2140.51f, 5.42995f, 86.955f,
		-2814.49f, 4072.74f, 5.42995f, -108.045f,
		-3254.55f, 3685.68f, 5.42995f, 81.955f,
		-2368.44f, 4697.87f, 5.42995f, -133.045f,
		-3205.34f, -219.01f, 5.42995f, 176.955f,
		-3448.25f, 311.502f, 5.42995f, -83.045f,
		-2697.86f, -540.612f, 5.42995f, 146.955f,
		-1995.73f, -1523.69f, 5.42997f, -38.045f,
		-2117.58f, -2543.35f, 5.42995f, 36.955f,
		-1605.07f, -1872.47f, 5.42995f, -68.045f,
		-753.082f, -3919.07f, 5.42995f, 11.955f,
		-351.061f, -3553.32f, 5.42995f, -123.045f,
		-1460.54f, -3761.47f, 5.42995f, 161.955f,
		1546.89f, -3045.63f, 5.42995f, -118.045f,
		2490.89f, -2428.85f, 5.42995f, -168.045f,
		2049.79f, -2821.62f, 5.42995f, 31.955f,
		3029.02f, -1495.7f, 5.42995f, -108.045f,
		3021.25f, -723.39f, 5.42995f, 81.955f,
		2976.62f, -1994.76f, 5.42995f, -133.045f,
		3404.51f, 1977.04f, 5.42995f, -103.045f,
		3411.1f, 1193.44f, 5.42995f, 31.955f,
		3784.8f, 2548.54f, 5.42995f, 86.955f,
		4225.03f, 3988f, 5.42995f, 61.955f,
		4250.58f, 4576.57f, 5.42995f, 111.955f,
		4204.36f, 3373.7f, 5.42995f, 81.955f,
		3751.68f, 5753.5f, 5.42995f, 136.955f,
		3490.11f, 6305.79f, 5.42995f, 156.955f,
		3684.85f, 5212.24f, 5.42995f, -58.045f,
		581.595f, 7124.56f, 5.42995f, 121.955f,
		2004.46f, 6907.16f, 5.42997f, 6.955f,
		1396.64f, 6860.2f, 5.42995f, 176.955f,
		-1170.69f, 5980.68f, 5.42995f, 91.955f,
		-777.487f, 6566.91f, 5.42995f, 26.955f,
		-381.774f, 6946.96f, 5.42995f, 71.955f,
	};

	internal static readonly float[] Shore = {
		-3215.5286f, 1337.0327f, 1.2217f, 233.0511f,
		-2907.311f, 3083.4292f, 2.1057f, 315.0847f,
		-2781.9832f, 2347.4463f, 1.4625f, 301.6382f,
		-2498.844f, 3752.3284f, 14.2509f, 217.676f,
		-3043.0234f, 3440.0017f, 2.8783f, 267.8972f,
		-2408.2214f, 4243.086f, 9.0072f, 291.9838f,
		-3093.1008f, 192.3021f, 5.8948f, 282.932f,
		-3067.8333f, 182.1174f, 10.48f, 316.2727f,
		-2702.644f, -104.7734f, 4.2172f, 353.8816f,
		-1463.4625f, -1393.5692f, 1.5368f, 287.3892f,
		-1239.7362f, -2066f, 13.2375f, 297.049f,
		-1224.0404f, -1777.9192f, 2.2519f, 335.8759f,
		108.4327f, -3325.7793f, 5f, 0.552f,
		108.5783f, -3258.3467f, 5f, 359.6605f,
		-406.993f, -2851.1216f, 5.0004f, 315.8702f,
		1292.652f, -3088.6887f, 4.9066f, 60.2816f,
		1206.3674f, -2669.0615f, 3.001f, 77.4622f,
		1288.7203f, -3343.1267f, 4.9016f, 83.766f,
		2797.3657f, -698.9788f, 2.5743f, 119.8324f,
		2799.0713f, -713.1099f, 3.5076f, 92.0258f,
		2803.415f, -676.9994f, 1.6518f, 78.5588f,
		2768.2124f, 1263.6573f, 2.8663f, 118.7555f,
		2774.699f, 1207.8546f, 0.7296f, 90.8381f,
		3866.2148f, 4345.1816f, 5.5636f, 24.0254f,
		3868.0266f, 4327.9463f, 5.1203f, 5.5954f,
		3809.3376f, 4456.8545f, 3.1726f, 74.3336f,
		3811.9473f, 4469.669f, 2.9054f, 120.0346f,
		3258.9163f, 5217.6963f, 18.945f, 181.2822f,
		3338.1846f, 5573.443f, 20.3965f, 200.2075f,
		3780.4744f, 4477.698f, 5.2422f, 135.4026f,
		265.2008f, 6992.325f, 2.9654f, 165.6404f,
		1459.0299f, 6570.5986f, 12.3527f, 133.2433f,
		1390.5017f, 6592.286f, 11.5278f, 283.1772f,
		-817.0295f, 5881.5435f, 6.2074f, 258.9158f,
		-635.697f, 6156.9326f, 1.9706f, 272.4947f,
		-99.1651f, 6722.008f, 0.5012f, 268.104f,
	};

	internal static readonly float[] ShoreAlt = {
		-3101.0115f, 1437.8131f, 16.749f, 68.4861f,
		-2917.6414f, 3057.153f, 2.3254f, 139.554f,
		-2817.1616f, 2320.7517f, 1.608f, 76.4715f,
		-2502.9124f, 3719.5156f, 13.1249f, 55.3889f,
		-2972.3223f, 3456.3098f, 8.8206f, 40.0795f,
		-2418.341f, 4218.9062f, 8.7096f, 345.1725f,
		-3078.0696f, 154.1856f, 9.8672f, 122.1543f,
		-3092.8096f, 432.5182f, 1.3684f, 85.3024f,
		-2823.5728f, -29.9384f, 3.1771f, 178.7297f,
		-1424.592f, -1404.7458f, 3.177f, 100.235f,
		-1332.874f, -2123.4058f, 13.1281f, 75.73f,
		-1217.1301f, -1833.2988f, 1.5737f, 123.5309f,
		134.3913f, -2804.3577f, 5.0002f, 223.52f,
		149.4426f, -2791.039f, 5.0002f, 218.7591f,
		-380.5807f, -2820.3872f, 5.0003f, 160.48f,
		1288.9417f, -3074.0293f, 4.934f, 258.5226f,
		1377.173f, -2710.0352f, 2.1007f, 178.4367f,
		1291.0033f, -3327.3503f, 4.9049f, 271.1578f,
		2684.6345f, -863.2911f, 24.9476f, 212.3963f,
		2784.0935f, -730.8027f, 5.7956f, 299.093f,
		2696.7485f, -828.5058f, 27.1032f, 193.2687f,
		2566.1748f, 1751.5265f, 23.7902f, 273.4148f,
		2567.0396f, 931.361f, 82.2892f, 294.8305f,
		2700.47f, 2979.3467f, 35.5843f, 211.797f,
		3928.7659f, 4393.218f, 15.5509f, 292.8381f,
		3788.6233f, 4507.4893f, 6.0836f, 328.0288f,
		3847.5308f, 4397.8936f, 3.1748f, 338.2054f,
		3275.7273f, 5199.2183f, 17.9096f, 328.593f,
		3368.6536f, 5570.181f, 13.6552f, 359.9985f,
		3392.1343f, 4993.051f, 30.5221f, 300.8156f,
		228.2158f, 6992.481f, 1.5349f, 338.5522f,
		1618.7212f, 6659.7656f, 22.3415f, 342.8323f,
		1142.3761f, 6535.1055f, 17.5983f, 342.9795f,
		-821.1178f, 5935.9595f, 19.9904f, 129.2778f,
		-560.5052f, 6254.325f, 7.6306f, 42.5652f,
		-142.6568f, 6651.6846f, 0.9997f, 32.9657f,
	};

	internal static readonly float[] ShoreWater = {
		-3262.416f, 1343.0431f, 0f, 64.1521f,
		-2959.7612f, 3069.2905f, 0f, 140.7879f,
		-2846.7288f, 2354.843f, 0f, 109.8094f,
		-2638.5295f, 3864.123f, 0f, 59.3129f,
		-3107.2778f, 3475.4226f, 0f, 33.9091f,
		-2392.8477f, 4424.4688f, 0f, 24.173f,
		-3135.2104f, 65.4845f, 0f, 109.4958f,
		-3211.319f, 290.425f, 0f, 92.1519f,
		-2734.0925f, -154.0857f, 0f, 141.6168f,
		-1534.5277f, -1438.445f, 0f, 121.4151f,
		-1402.5754f, -2094.5222f, 0f, 70.1691f,
		-1277.2784f, -1875.2473f, 0f, 118.8218f,
		98.6531f, -3324.3389f, 0f, 167.3062f,
		94.8648f, -3249.4863f, 0f, 164.5406f,
		-456.5881f, -2906.157f, 0f, 162.6687f,
		1308.6777f, -3083.9841f, 0f, 343.9506f,
		1313.2308f, -2800.326f, 0f, 250.5272f,
		1301.8271f, -3357.499f, 0f, 301.3926f,
		2871.9854f, -733.9852f, 0f, 228.3137f,
		2862.4736f, -601.0669f, 0f, 267.4701f,
		2866.8372f, -791.7337f, 0f, 232.5099f,
		2820.8628f, 1272.8854f, 0f, 275.3719f,
		2813.253f, 1202.9548f, 0f, 268.3473f,
		3892.0105f, 4291.3687f, 0f, 228.3766f,
		3907.16f, 4311.7227f, 0f, 256.1528f,
		3854.021f, 4504.268f, 0f, 285.2981f,
		3868.6265f, 4442.403f, 0f, 281.4086f,
		3248.6433f, 5322.5044f, 0f, 274.5202f,
		3386.8867f, 5696.864f, 0f, 285.1223f,
		3800.5732f, 4576.032f, 0f, 328.0469f,
		309.4163f, 7025.832f, 0f, 298.1702f,
		1563.6287f, 6684.272f, 0f, 357.4255f,
		1280.1469f, 6660.7207f, 0f, 344.6634f,
		-915.4951f, 5851.0796f, 0f, 79.7242f,
		-685.4041f, 6252.036f, 0f, 51.8815f,
		-185.4709f, 6733.273f, 0f, 14.6319f,
	};

	internal const string RadarName = "apa_mpapa_yachtexterior";
	internal static readonly float[] RadarMap = {
		-3556.266f, 1470.421f, 57f, -3147.593f, 2829.87f, -88f, -3277.773f, 2162.67f, -93f, -2822.859f, 4052.038f, 72f,
		-3249.902f, 3707.517f, -98f, -2384.776f, 4682.65f, 47f, -3227.506f, -216.282f, -3f, -3447.091f, 289.203f, 97f,
		-2715.69f, -527.168f, -33f, -1979.136f, -1538.641f, 142f, -2098.85f, -2531.191f, -143f, -1598.179f, -1893.706f, 112f,
		-730.969f, -3915.965f, -168f, -364.504f, -3571.152f, 57f, -1481.238f, -3753.098f, -18f, 1535.054f, -3064.56f, 62f,
		2468.772f, -2431.949f, 12f, 2069.509f, -2811.147f, -148f, 3020.648f, -1516.404f, 72f, 3025.902f, -701.55f, -98f,
		2960.287f, -2009.984f, 47f, 3397.975f, 1955.692f, 77f, 3430.819f, 1203.923f, -148f, 3787.53f, 2570.704f, -93f,
		4236.866f, 4006.935f, -118f, 4243.688f, 4597.804f, -68f, 4209.004f, 3395.541f, -98f, 3736.457f, 5769.835f, -43f,
		3470.213f, 6315.928f, -23f, 3695.331f, 5192.521f, 122f, 571.117f, 7144.276f, -58f, 2026.761f, 6908.321f, -173f,
		1374.476f, 6862.931f, -3f, -1169.905f, 6002.997f, -88f, -756.928f, 6575.625f, -153f, -373.403f, 6967.661f, -108f,
	};

	internal static readonly float[] DeckSpawn = {
		5.8173f, -48.2285f, -5.5287f, 30.0067f,
		-5.0147f, -46.5139f, -5.5286f, 198.2057f,
		-0.3064f, -40.6402f, -2.431f, 190.904f,
		6.708f, -25.9916f, 0.4969f, 286.8118f,
		-3.9829f, -25.182f, 0.497f, 187.8127f,
		1.187f, -14.8577f, 0.4968f, 223.2354f,
		1.9789f, -43.6601f, -5.5216f, 132.0817f,
		-2.2018f, -43.2581f, -5.5209f, 210.6833f,
		-3.5979f, -37.4337f, -2.4323f, 232.0388f,
		3.5456f, -36.9838f, -2.4323f, 141.3021f,
		2.0707f, -34.8316f, -2.4323f, 157.8206f,
		-1.0928f, -33.9597f, -2.4323f, 175.8183f,
		-5.842f, -28.0408f, 0.5039f, 215.1446f,
		-1.4056f, -15.1676f, 0.5038f, 161.5367f,
		-1.4056f, -15.1676f, 0.5038f, 161.5367f,
		5.7803f, -18.6142f, 0.5038f, 232.0092f,
		4.8851f, -27.8689f, 0.504f, 159.7201f,
		6.4316f, -51.9249f, -5.5218f, 171.7628f,
		-6.4454f, -51.563f, -5.5221f, 170.0196f,
		-6.0149f, -38.0291f, -5.5207f, 141.0158f,
		5.9235f, -38.2919f, -5.5218f, 251.4813f,
		6.8878f, -27.0348f, -5.5218f, 227.1692f,
		6.8878f, -27.0348f, -5.5218f, 227.1692f,
		-6.4161f, -33.4939f, -5.5201f, 129.7836f,
		-6.4161f, -33.4939f, -5.5201f, 129.7836f,
		-6.8883f, -28.2909f, -5.5199f, 176.8486f,
		-6.5118f, -25.1397f, -5.5203f, 113.7529f,
		-6.2417f, -33.0709f, -0.6002f, 188.1441f,
		6.1422f, -32.388f, -0.2794f, 165.495f,
		-0.7784f, -22.1027f, 0.5038f, 172.0094f,
	};
}
