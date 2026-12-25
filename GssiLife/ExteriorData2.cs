using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal static class ExteriorData2
{

	internal static readonly ExteriorScenes.GarageSite[] Salvage = new ExteriorScenes.GarageSite[5]
	{
		new ExteriorScenes.GarageSite
		{
			Name = "salvage Paleto Bay",
			DoorA = new Vector3(-192.3477f, 6269.0234f, 30.4892f), DoorB = new Vector3(-195.0999f, 6266.5303f, 34.4892f),
			CarStart = new Vector3(-197.8606f, 6272.7905f, 30.3892f), CarHeading = 219.526f,
			CamP0 = new Vector3(-193.0883f, 6267.0005f, 35.8655f), CamR0 = new Vector3(-35.3745f, 0f, 40.5212f),
			CamP1 = new Vector3(-193.0883f, 6267.0005f, 35.8655f), CamR1 = new Vector3(-61.2748f, 0f, 40.7366f), CamF = 60f,
			WalkP0 = new Vector3(-191.9052f, 6267.9683f, 32.306f), WalkR0 = new Vector3(-29.044f, 0f, 151.5507f),
			WalkP1 = new Vector3(-191.9052f, 6267.9683f, 32.306f), WalkR1 = new Vector3(-29.044f, 0f, 151.5507f), WalkF = 35f,
			AnimPos = new Vector3(-192.69f, 6266.55f, 30.64f), AnimRot = new Vector3(0f, 0f, -51.526f), AnimName = "gar_open_1_left"
		},
		new ExteriorScenes.GarageSite
		{
			Name = "salvage Sandy Shores",
			DoorA = new Vector3(2512.4028f, 4110.462f, 37.5817f), DoorB = new Vector3(2511.277f, 4108.1543f, 41.5817f),
			CarStart = new Vector3(2506.0284f, 4112.2195f, 37.4817f), CarHeading = 243.3908f,
			CamP0 = new Vector3(2512.9832f, 4108.7583f, 40.3779f), CamR0 = new Vector3(-39.5241f, 0f, 63.6067f),
			CamP1 = new Vector3(2512.9832f, 4108.7583f, 40.3779f), CamR1 = new Vector3(-64.708f, 0f, 63.6067f), CamF = 60f,
			WalkP0 = new Vector3(2513.488f, 4109.896f, 39.2005f), WalkR0 = new Vector3(-32.7172f, 0f, 173.3176f),
			WalkP1 = new Vector3(2513.488f, 4109.896f, 39.2005f), WalkR1 = new Vector3(-32.7172f, 0f, 173.3176f), WalkF = 45f,
			AnimPos = new Vector3(2513.14f, 4108.74f, 37.6f), AnimRot = new Vector3(0f, 0f, -26.38f), AnimName = "gar_open_1_left"
		},
		new ExteriorScenes.GarageSite
		{
			Name = "salvage Murrieta Heights",
			DoorA = new Vector3(1192.2157f, -1264.8751f, 34.1739f), DoorB = new Vector3(1192.6161f, -1258.4529f, 38.1739f),
			CarStart = new Vector3(1198.906f, -1262.0232f, 34.0739f), CarHeading = 86.8325f,
			CamP0 = new Vector3(1190.7942f, -1261.4343f, 39.4382f), CamR0 = new Vector3(-39.6634f, 0f, -95.1627f),
			CamP1 = new Vector3(1190.7942f, -1261.4343f, 39.4382f), CamR1 = new Vector3(-64.3538f, 0f, -95.1627f), CamF = 60f,
			WalkP0 = new Vector3(1190.6337f, -1262.9845f, 35.5402f), WalkR0 = new Vector3(-20.1223f, 0f, 11.0392f),
			WalkP1 = new Vector3(1190.6337f, -1262.9845f, 35.5402f), WalkR1 = new Vector3(-20.1223f, 0f, 11.0392f), WalkF = 40f,
			AnimPos = new Vector3(1190.78f, -1261.4f, 34.22f), AnimRot = new Vector3(0f, 0f, 180f), AnimName = "gar_open_1_left"
		},
		new ExteriorScenes.GarageSite
		{
			Name = "salvage Strawberry",
			DoorA = new Vector3(-13.0495f, -1309.5638f, 28.2609f), DoorB = new Vector3(-17.2308f, -1309.6218f, 32.2637f),
			CarStart = new Vector3(-14.9263f, -1303.0963f, 28.1609f), CarHeading = 178.1145f,
			CamP0 = new Vector3(-15.0863f, -1311.1211f, 32.4709f), CamR0 = new Vector3(-39.4446f, 0f, -0.3627f),
			CamP1 = new Vector3(-15.0863f, -1311.1211f, 32.4709f), CamR1 = new Vector3(-64.7432f, 0f, -0.3627f), CamF = 60f,
			WalkP0 = new Vector3(-12.8601f, -1310.9153f, 29.9958f), WalkR0 = new Vector3(-21.9437f, 0f, 111.1353f),
			WalkP1 = new Vector3(-12.8601f, -1310.9153f, 29.9958f), WalkR1 = new Vector3(-21.9437f, 0f, 111.1353f), WalkF = 35f,
			AnimPos = new Vector3(-15.23f, -1311.33f, 28.27f), AnimRot = new Vector3(0f, 0f, -91.885f), AnimName = "gar_open_1_left"
		},
		new ExteriorScenes.GarageSite
		{
			Name = "salvage La Puerta",
			DoorA = new Vector3(-509.9934f, -1738.715f, 18.2228f), DoorB = new Vector3(-513.4861f, -1736.3074f, 22.2228f),
			CarStart = new Vector3(-508.2661f, -1732.0173f, 18.1228f), CarHeading = 147.6958f,
			CamP0 = new Vector3(-512.8115f, -1739.1255f, 21.9799f), CamR0 = new Vector3(-39.3906f, 0f, -34.4831f),
			CamP1 = new Vector3(-512.8115f, -1739.1255f, 21.9799f), CamR1 = new Vector3(-64.3697f, 0f, -34.8173f), CamF = 60f,
			WalkP0 = new Vector3(-511.5154f, -1739.4619f, 19.5689f), WalkR0 = new Vector3(-16.7393f, 0f, 70.3651f),
			WalkP1 = new Vector3(-511.5154f, -1739.4619f, 19.5689f), WalkR1 = new Vector3(-16.7393f, 0f, 70.3651f), WalkF = 40f,
			AnimPos = new Vector3(-512.72f, -1738.97f, 18.31f), AnimRot = new Vector3(0f, 0f, 230.0222f), AnimName = "gar_open_1_left"
		},
	};

	internal static readonly ExitScene[] SalvageExit = new ExitScene[5]
	{
		new ExitScene { Heading = 39.526f, Cam = new Vector3(-196.045f, 6285.283f, 39.5714f), CamRot = new Vector3(-16.9267f, 0f, -169.6514f), Fov = 50f },
		new ExitScene { Heading = 63.3908f, Cam = new Vector3(2502.812f, 4118.89f, 43.8184f), CamRot = new Vector3(-13.114f, 0f, -148.0929f), Fov = 50f },
		new ExitScene { Heading = 266.8325f, Cam = new Vector3(1211.1914f, -1277.6356f, 49.1354f), CamRot = new Vector3(-26.0551f, 0f, 64.1975f), Fov = 50f },
		new ExitScene { Heading = 358.1145f, Cam = new Vector3(-25.3627f, -1293.0195f, 38.8759f), CamRot = new Vector3(-19.7835f, 0f, -157.8761f), Fov = 50f },
		new ExitScene { Heading = 327.6958f, Cam = new Vector3(-500.2609f, -1726.9788f, 28.4733f), CamRot = new Vector3(-21.5443f, 0f, 117.7638f), Fov = 50f },
	};

	internal static readonly ExteriorScenes.GarageSite[] Warehouses = new ExteriorScenes.GarageSite[9]
	{
		new ExteriorScenes.GarageSite
		{
			Name = "vehicle warehouse 61",
			NoShutter = true, AnimDict = "anim@apt_trans@garage", WalkEnd = 0.45f,
			WalkP0 = new Vector3(1005.6393f, -1854.0849f, 31.5013f), WalkR0 = new Vector3(-26.8902f, -0.038f, 277.1137f),
			WalkP1 = new Vector3(1005.6393f, -1854.0849f, 31.5013f), WalkR1 = new Vector3(-26.8902f, -0.038f, 277.1137f), WalkF = 30.3982f,
			AnimPos = new Vector3(1007.344f, -1854.104f, 30.055f), AnimRot = new Vector3(0f, 0f, 84.24f), AnimName = "gar_open_1_left"
		},
		new ExteriorScenes.GarageSite
		{
			Name = "vehicle warehouse 66",
			NoShutter = true, AnimDict = "anim@apt_trans@hinge_l", WalkEnd = 0.46f,
			WalkP0 = new Vector3(1755.0826f, -1652.7717f, 113.9896f), WalkR0 = new Vector3(-2.252f, 0f, 14.1658f),
			WalkP1 = new Vector3(1755.0826f, -1652.7717f, 113.9896f), WalkR1 = new Vector3(-2.252f, 0f, 14.1658f), WalkF = 50f,
			AnimPos = new Vector3(1753.699f, -1649.109f, 111.65f), AnimRot = new Vector3(0f, 0f, 98.28f), AnimName = "ext_player"
		},
		new ExteriorScenes.GarageSite
		{
			Name = "vehicle warehouse 67",
			NoShutter = true, AnimDict = "anim@apt_trans@garage", WalkEnd = 0.45f,
			WalkP0 = new Vector3(145.861f, -3006.1279f, 7.4713f), WalkR0 = new Vector3(-26.8902f, -0.038f, 102.8737f),
			WalkP1 = new Vector3(145.861f, -3006.1279f, 7.4713f), WalkR1 = new Vector3(-26.8902f, -0.038f, 102.8737f), WalkF = 30.3982f,
			AnimPos = new Vector3(144.163f, -3006.28f, 6.025f), AnimRot = new Vector3(0f, 0f, -90f), AnimName = "gar_open_1_left"
		},
		new ExteriorScenes.GarageSite
		{
			Name = "vehicle warehouse 69",
			NoShutter = true, AnimDict = "anim@apt_trans@hinge_l", WalkEnd = 0.46f,
			WalkP0 = new Vector3(-1157.2069f, -2167.5227f, 14.6173f), WalkR0 = new Vector3(4.5508f, -0.0443f, 47.9725f),
			WalkP1 = new Vector3(-1157.2069f, -2167.5227f, 14.6173f), WalkR1 = new Vector3(4.5508f, -0.0443f, 47.9725f), WalkF = 50f,
			AnimPos = new Vector3(-1160.481f, -2162.972f, 12.411f), AnimRot = new Vector3(0f, 0f, -23.04f), AnimName = "ext_player"
		},
		new ExteriorScenes.GarageSite
		{
			Name = "vehicle warehouse 68",
			NoShutter = true, AnimDict = "anim@apt_trans@hinge_l", WalkEnd = 0.46f,
			WalkP0 = new Vector3(-514.9109f, -2200.7783f, 8.504f), WalkR0 = new Vector3(-19.0944f, 0f, 59.8399f),
			WalkP1 = new Vector3(-514.9109f, -2200.7783f, 8.504f), WalkR1 = new Vector3(-19.0944f, 0f, 59.8399f), WalkF = 50f,
			AnimPos = new Vector3(-522.064f, -2197.247f, 5.396f), AnimRot = new Vector3(0f, 0f, 138.96f), AnimName = "ext_player"
		},
		new ExteriorScenes.GarageSite
		{
			Name = "vehicle warehouse 62",
			NoShutter = true, AnimDict = "anim@apt_trans@garage", WalkEnd = 0.45f,
			WalkP0 = new Vector3(-73.6901f, -1822.1016f, 27.4063f), WalkR0 = new Vector3(-26.8902f, -0.038f, 331.8337f),
			WalkP1 = new Vector3(-73.6901f, -1822.1016f, 27.4063f), WalkR1 = new Vector3(-26.8902f, -0.038f, 331.8337f), WalkF = 30.3982f,
			AnimPos = new Vector3(-72.69f, -1820.721f, 25.96f), AnimRot = new Vector3(0f, 0f, 138.96f), AnimName = "gar_open_1_left"
		},
		new ExteriorScenes.GarageSite
		{
			Name = "vehicle warehouse 65",
			NoShutter = true, AnimDict = "anim@apt_trans@hinge_l", WalkEnd = 0.46f,
			WalkP0 = new Vector3(808.9337f, -2226.6355f, 30.5702f), WalkR0 = new Vector3(-8.7836f, 0f, -2.5026f),
			WalkP1 = new Vector3(808.9337f, -2226.6355f, 30.5702f), WalkR1 = new Vector3(-8.7836f, 0f, -2.5026f), WalkF = 50f,
			AnimPos = new Vector3(809.47f, -2222.665f, 28.602f), AnimRot = new Vector3(0f, 0f, -95.04f), AnimName = "ext_player"
		},
		new ExteriorScenes.GarageSite
		{
			Name = "vehicle warehouse 60",
			NoShutter = true, AnimDict = "anim@apt_trans@garage", WalkEnd = 0.45f,
			WalkP0 = new Vector3(-632.8221f, -1777.5348f, 24.4263f), WalkR0 = new Vector3(-26.8902f, -0.038f, 229.2337f),
			WalkP1 = new Vector3(-632.8221f, -1777.5348f, 24.4263f), WalkR1 = new Vector3(-26.8902f, -0.038f, 229.2337f), WalkF = 30.3982f,
			AnimPos = new Vector3(-631.693f, -1778.812f, 22.98f), AnimRot = new Vector3(0f, 0f, 36.36f), AnimName = "gar_open_1_left"
		},
		new ExteriorScenes.GarageSite
		{
			Name = "vehicle warehouse 64",
			NoShutter = true, AnimDict = "anim@apt_trans@garage", WalkEnd = 0.45f,
			WalkP0 = new Vector3(1213.9219f, -1249.3623f, 36.7863f), WalkR0 = new Vector3(-26.8902f, -0.038f, 188.1937f),
			WalkP1 = new Vector3(1213.9219f, -1249.3623f, 36.7863f), WalkR1 = new Vector3(-26.8902f, -0.038f, 188.1937f), WalkF = 30.3982f,
			AnimPos = new Vector3(1213.935f, -1251.067f, 35.34f), AnimRot = new Vector3(0f, 0f, -4.68f), AnimName = "gar_open_1_left"
		},
	};

	internal static readonly ExitScene[] WarehouseExit = new ExitScene[9]
	{
		new ExitScene { Heading = -1f, Cam = new Vector3(1012.218f, -1868.8105f, 40.1672f), CamRot = new Vector3(-16.8435f, 0f, 30.4879f), Fov = 50f },
		new ExitScene { Heading = -1f, Cam = new Vector3(1770.462f, -1654.995f, 121.1074f), CamRot = new Vector3(-27.1992f, 0f, 60.7515f), Fov = 50f },
		new ExitScene { Heading = -1f, Cam = new Vector3(133.3796f, -2997.328f, 16.4858f), CamRot = new Vector3(-23.3212f, 0f, -128.0707f), Fov = 50f },
		new ExitScene { Heading = -1f, Cam = new Vector3(-1154.2792f, -2196.895f, 24.1398f), CamRot = new Vector3(-17.9349f, 0f, -12.0432f), Fov = 50f },
		new ExitScene { Heading = -1f, Cam = new Vector3(-518.5544f, -2180.6301f, 18.0885f), CamRot = new Vector3(-26.4987f, 0f, -170.4673f), Fov = 50f },
		new ExitScene { Heading = -1f, Cam = new Vector3(-50.4334f, -1820.4833f, 40.6842f), CamRot = new Vector3(-21.9918f, 0f, 89.4914f), Fov = 50f },
		new ExitScene { Heading = -1f, Cam = new Vector3(795.856f, -2239.9753f, 43.3438f), CamRot = new Vector3(-25.9078f, 0f, -21.35f), Fov = 50f },
		new ExitScene { Heading = -1f, Cam = new Vector3(-634.1538f, -1796.4481f, 34.5912f), CamRot = new Vector3(-22.1262f, 0f, 5.0337f), Fov = 50f },
		new ExitScene { Heading = -1f, Cam = new Vector3(1203.7787f, -1268.0126f, 45.1178f), CamRot = new Vector3(-26.6439f, 0f, -50.7787f), Fov = 50f },
	};

	internal static readonly ExteriorScenes.GarageSite[] Mansions = new ExteriorScenes.GarageSite[3]
	{
		new ExteriorScenes.GarageSite
		{
			Name = "mansion Tongva",
			NoShutter = true,
			DoorA = new Vector3(-2556.44f, 1909.34f, 168.61f), DoorB = new Vector3(-2554f, 1915.58f, 170.21f),
			CarStart = new Vector3(-2555.3879f, 1905.9612f, 168.61f), CarHeading = 358.5022f,
			CamP0 = new Vector3(-2554.0505f, 1911.7076f, 170.0652f), CamR0 = new Vector3(-16.5079f, 1.3071f, -36.3421f),
			CamP1 = new Vector3(-2553.5618f, 1911.2965f, 170.0181f), CamR1 = new Vector3(-17.8323f, 1.3071f, -25.6909f), CamF = 42.1606f
		},
		new ExteriorScenes.GarageSite
		{
			Name = "mansion Vinewood",
			NoShutter = true,
			DoorA = new Vector3(544.11f, 774.31f, 201.65f), DoorB = new Vector3(539.06f, 780.14f, 203.25f),
			CarStart = new Vector3(545.3855f, 782.4992f, 201.65f), CarHeading = 144.2188f,
			CamP0 = new Vector3(541.7778f, 777.7502f, 203.448f), CamR0 = new Vector3(-22.1536f, -1.6732f, 29.3941f),
			CamP1 = new Vector3(542.1308f, 778.0967f, 203.3653f), CamR1 = new Vector3(-22.1536f, -1.6826f, 37.044f), CamF = 42.1606f
		},
		new ExteriorScenes.GarageSite
		{
			Name = "mansion Richman",
			NoShutter = true,
			DoorA = new Vector3(-1688.64f, 489.69f, 128.15f), DoorB = new Vector3(-1695.08f, 487.53f, 129.75f),
			CarStart = new Vector3(-1698.0906f, 486.7644f, 128.15f), CarHeading = 286.5233f,
			CamP0 = new Vector3(-1692.395f, 490.796f, 129.9921f), CamR0 = new Vector3(-9.6877f, 0.1713f, 97.072f),
			CamP1 = new Vector3(-1692.6649f, 490.9063f, 129.9391f), CamR1 = new Vector3(-7.9994f, 0.0854f, 99.2564f), CamF = 42.1606f
		},
	};

	internal static readonly ExitScene[] BunkerExit = new ExitScene[11]
	{
		new ExitScene { Heading = 278.4303f, Cam = new Vector3(-744.2582f, 5930.693f, 20.8376f), CamRot = new Vector3(4.5567f, 0.17f, 66.797f), Fov = 37.9924f },
		new ExitScene { Heading = 178.1288f, Cam = new Vector3(-375.6669f, 4334.1265f, 56.2333f), CamRot = new Vector3(5.2777f, 0.2167f, 42.482f), Fov = 33.523f },
		new ExitScene { Heading = 280.5071f, Cam = new Vector3(-3017.0947f, 3360.064f, 10.4347f), CamRot = new Vector3(-0.5116f, 0f, 129.5107f), Fov = 27.2951f },
		new ExitScene { Heading = 272.4161f, Cam = new Vector3(-3148.5386f, 1354.3674f, 19.9068f), CamRot = new Vector3(-2.239f, 0.7952f, 46.9566f), Fov = 32.9787f },
		new ExitScene { Heading = 89.1536f, Cam = new Vector3(1793.2684f, 4720.359f, 40.4442f), CamRot = new Vector3(0.4494f, -1.4685f, -122.7055f), Fov = 32.872f },
		new ExitScene { Heading = 205.7653f, Cam = new Vector3(28.2565f, 2911.6213f, 57.6798f), CamRot = new Vector3(1.7471f, -4.7458f, -9.5868f), Fov = 31.279f },
		new ExitScene { Heading = 321.691f, Cam = new Vector3(478.5258f, 3050.7283f, 42.4357f), CamRot = new Vector3(2.183f, 0.0239f, -168.5278f), Fov = 23.7495f },
		new ExitScene { Heading = 357.2411f, Cam = new Vector3(881.2805f, 3052.5107f, 42.457f), CamRot = new Vector3(1.5168f, -1.9122f, 143.1943f), Fov = 20.3298f },
		new ExitScene { Heading = 115.1212f, Cam = new Vector3(2110.3113f, 3316.3655f, 45.7656f), CamRot = new Vector3(5.5538f, 0.1253f, -27.5078f), Fov = 34.8549f },
		new ExitScene { Heading = 8.6976f, Cam = new Vector3(2505.1694f, 3168.2683f, 50.6965f), CamRot = new Vector3(-0.9383f, -1.5781f, 143.1615f), Fov = 36.5452f },
		new ExitScene { Heading = 181.5784f, Cam = new Vector3(1542.8936f, 2273.3008f, 76.895f), CamRot = new Vector3(1.7884f, -3.1381f, -132.6773f), Fov = 29.016f },
	};

	private static readonly Vector3[][] BunkerLane = new Vector3[11][]
	{
		new Vector3[] { new Vector3(-754.6215f, 5948.259f, 21.4175f), new Vector3(-752.1833f, 5940.237f, 18.0986f), new Vector3(7.5f, 0f, 0f) },
		new Vector3[] { new Vector3(-384.3173f, 4338.909f, 57.5012f), new Vector3(-392.856f, 4337.5444f, 54.9065f), new Vector3(7.5f, 0f, 0f) },
		new Vector3[] { new Vector3(-3030.311f, 3338.6194f, 11.6077f), new Vector3(-3028.9482f, 3330.3513f, 8.5396f), new Vector3(7.5f, 0f, 0f) },
		new Vector3[] { new Vector3(-3154.94f, 1372.4713f, 15.8016f), new Vector3(-3155.8105f, 1381.5417f, 18.8243f), new Vector3(7.5f, 0f, 0f) },
		new Vector3[] { new Vector3(1798.4052f, 4708.997f, 37.9866f), new Vector3(1799.33f, 4701.1606f, 41.8791f), new Vector3(7.5f, 0f, 0f) },
		new Vector3[] { new Vector3(37.1552f, 2926.049f, 54.1235f), new Vector3(44.6158f, 2930.1338f, 57.3102f), new Vector3(7.5f, 0f, 0f) },
		new Vector3[] { new Vector3(497.838f, 3013.2312f, 39.5665f), new Vector3(490.7391f, 3018.4363f, 42.508f), new Vector3(7.5f, 0f, 0f) },
		new Vector3[] { new Vector3(853.774f, 3024.2383f, 39.5934f), new Vector3(845.5792f, 3024.7266f, 42.8542f), new Vector3(2.5625f, 0f, 0f) },
		new Vector3[] { new Vector3(2105.4846f, 3328.1218f, 43.7942f), new Vector3(2109.5908f, 3321.0164f, 46.8393f), new Vector3(7.5f, 0f, 0f) },
		new Vector3[] { new Vector3(2492.9155f, 3165.5098f, 47.7622f), new Vector3(2484.4292f, 3163.646f, 50.4467f), new Vector3(7.5f, 0f, 0f) },
		new Vector3[] { new Vector3(1568.1022f, 2223.7305f, 76.9453f), new Vector3(1576.0345f, 2223.7856f, 79.8275f), new Vector3(7.5f, 0f, 0f) },
	};

	internal static readonly ExitScene[] HangarExit = new ExitScene[5]
	{
		new ExitScene { Heading = 330f, Cam = new Vector3(-1071.5472f, -3454.7898f, 73.1443f), CamRot = new Vector3(-35.0763f, 0f, 82.6064f), Fov = 50f },
		new ExitScene { Heading = 330f, Cam = new Vector3(-1351.5349f, -3296.9448f, 50.2648f), CamRot = new Vector3(-31.4624f, 0f, 80.6953f), Fov = 50f },
		new ExitScene { Heading = 150.3f, Cam = new Vector3(-2410.1184f, 3262.316f, 70.5661f), CamRot = new Vector3(-32.4938f, 0f, 50.2856f), Fov = 50f },
		new ExitScene { Heading = 151.2f, Cam = new Vector3(-2067.8528f, 3218.6f, 84.4931f), CamRot = new Vector3(-37.8214f, 0f, -114.8722f), Fov = 50f },
		new ExitScene { Heading = 149.7f, Cam = new Vector3(-1903.7097f, 3126.0933f, 66.9826f), CamRot = new Vector3(-41.3292f, 0f, -79.7422f), Fov = 50f },
	};

	internal static ExteriorScenes.GarageSite SalvageSite(int loc) { return (loc >= 0 && loc < Salvage.Length) ? Salvage[loc] : null; }
	internal static ExteriorScenes.GarageSite WarehouseSite(int loc) { return (loc >= 0 && loc < Warehouses.Length) ? Warehouses[loc] : null; }
	internal static ExteriorScenes.GarageSite MansionSite(int loc) { return (loc >= 0 && loc < Mansions.Length) ? Mansions[loc] : null; }

	internal sealed class ExitScene
	{
		public float Heading;
		public Vector3 Cam, CamRot;
		public float Fov;
	}

	internal static bool BunkerOut(Ped me, int loc, Vector3 to) { return ExteriorExit.Out(me, to, (loc >= 0 && loc < BunkerExit.Length) ? BunkerExit[loc] : null, -1f, "bunker " + loc); }
	internal static bool HangarOut(Ped me, int loc, Vector3 to) { return ExteriorExit.Out(me, to, (loc >= 0 && loc < HangarExit.Length) ? HangarExit[loc] : null, -1f, "hangar " + loc); }
	internal static bool SalvageOut(Ped me, int loc, Vector3 to) { return ExteriorExit.Out(me, to, (loc >= 0 && loc < SalvageExit.Length) ? SalvageExit[loc] : null, -1f, "salvage " + loc); }
	internal static bool WarehouseOut(Ped me, int loc, Vector3 to, float heading) { return ExteriorExit.Out(me, to, (loc >= 0 && loc < WarehouseExit.Length) ? WarehouseExit[loc] : null, heading, "vehicle warehouse " + loc); }

	private struct Lane
	{
		public Vector3 P, Q;
		public float Half;
	}

	private static List<Lane> lanes;

	private static void AddSites(ExteriorScenes.GarageSite[] arr)
	{
		foreach (ExteriorScenes.GarageSite s in arr)
		{
			if (s == null || s.CarStart == Vector3.Zero) continue;
			Vector3 o = s.Outward;
			float width = new Vector2(s.DoorA.X - s.DoorB.X, s.DoorA.Y - s.DoorB.Y).Length();
			lanes.Add(new Lane { P = s.DoorCentre, Q = s.CarStart + o * 4f, Half = Math.Max(1.6f, Math.Min(width, 6.5f) * 0.5f) + 1.0f });
		}
	}

	private static void BuildLanes()
	{
		lanes = new List<Lane>();
		AddSites(ExteriorScenes.AutoShops);
		AddSites(Salvage);
		foreach (Vector3[] z in BunkerLane)
		{
			lanes.Add(new Lane { P = z[0], Q = z[1], Half = z[2].X * 0.5f + 0.5f });
		}
	}

	internal static Vector3 AvoidVehicleLane(Vector3 want, Vector3 door, Vector3 side, float k)
	{
		try
		{
			if (lanes == null) BuildLanes();
			foreach (Lane l in lanes)
			{
				float ax = l.Q.X - l.P.X, ay = l.Q.Y - l.P.Y;
				float len = (float)Math.Sqrt(ax * ax + ay * ay);
				if (len < 0.5f) continue;
				float ux = ax / len, uy = ay / len;
				float t = Math.Max(0f, Math.Min(len, (want.X - l.P.X) * ux + (want.Y - l.P.Y) * uy));
				float cx = l.P.X + ux * t, cy = l.P.Y + uy * t;
				float dist = (float)Math.Sqrt((want.X - cx) * (want.X - cx) + (want.Y - cy) * (want.Y - cy));
				if (dist >= l.Half) continue;

				float td = Math.Max(0f, Math.Min(len, (door.X - l.P.X) * ux + (door.Y - l.P.Y) * uy));
				float dd = (float)Math.Sqrt((door.X - (l.P.X + ux * td)) * (door.X - (l.P.X + ux * td)) + (door.Y - (l.P.Y + uy * td)) * (door.Y - (l.P.Y + uy * td)));
				if (dd > 25f) continue;

				float nx = -uy, ny = ux;
				float sg = ((nx * side.X + ny * side.Y) >= 0f ? 1f : -1f) * (k >= 0f ? 1f : -1f);
				Vector3 np = new Vector3(cx + nx * sg * (l.Half + 0.6f), cy + ny * sg * (l.Half + 0.6f), want.Z);
				GssiLog.Write("entrance guards: lane avoid " + want + " -> " + np);
				want = np;
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("entrance guards: lane avoid failed " + ex.Message);
		}
		return want;
	}
}

internal static class ExteriorExit
{
	internal static bool Out(Ped me, Vector3 to, ExteriorData2.ExitScene s, float headingOverride, string who)
	{
		if (s == null || me == null || !me.Exists() || me.IsDead) return false;
		int cam = 0;
		try
		{
			GssiLog.Write("exterior: walk out " + who);
			GTA.UI.Screen.FadeOut(350);
			Script.Wait(400);
			float heading = headingOverride >= 0f ? headingOverride : s.Heading;
			me.IsPositionFrozen = true;
			me.Position = to;
			if (heading >= 0f) me.Heading = heading;
			int until = Game.GameTime + 3000;
			while (!Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me.Handle) && Game.GameTime < until)
			{
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, to.X, to.Y, to.Z);
				Script.Wait(0);
			}
			me.IsPositionFrozen = false;
			if (me.Position.DistanceTo(s.Cam) > 150f)
			{
				GTA.UI.Screen.FadeIn(500);
				return true;
			}
			cam = Function.Call<int>(Hash.CREATE_CAM_WITH_PARAMS, "DEFAULT_SCRIPTED_CAMERA", s.Cam.X, s.Cam.Y, s.Cam.Z, s.CamRot.X, s.CamRot.Y, s.CamRot.Z, s.Fov, false, 2);
			Function.Call(Hash.SET_CAM_ACTIVE, cam, true);
			Function.Call(Hash.RENDER_SCRIPT_CAMS, true, false, 0, true, false, 0);
			GTA.UI.Screen.FadeIn(500);
			int end = Game.GameTime + 2200;
			while (Game.GameTime < end)
			{
				Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
				Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
				Script.Wait(0);
			}
			Function.Call(Hash.RENDER_SCRIPT_CAMS, false, true, 900, true, false, 0);
			Script.Wait(0);

			int camEnd = Game.GameTime + 1100;
			while (Game.GameTime < camEnd && Function.Call<bool>(Hash.IS_CAM_INTERPOLATING))
			{
				Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
				Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
				Script.Wait(0);
			}
			return true;
		}
		catch (Exception ex)
		{
			GssiLog.Write("exterior: walk out failed " + ex.Message);
			return true;
		}
		finally
		{
			try
			{
				if (cam != 0) Function.Call(Hash.DESTROY_CAM, cam, false);
				me.IsPositionFrozen = false;
				if (Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT) || Function.Call<bool>(Hash.IS_SCREEN_FADING_OUT)) GTA.UI.Screen.FadeIn(500);
			}
			catch { }
		}
	}
}
