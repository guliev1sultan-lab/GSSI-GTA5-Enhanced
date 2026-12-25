using GTA.Math;

namespace GssiLife;

internal static class McResupplyData
{
	internal static readonly Vector3[] Anchor = new Vector3[175]
	{
		new Vector3(-1238.8511f, -1400.535f, 3.2165f),
		new Vector3(-1014.2174f, -533.1254f, 35.2295f),
		new Vector3(-20.5298f, -1271.142f, 28.273f),
		new Vector3(1284.595f, -2562.1226f, 43.0983f),
		new Vector3(450.3504f, -1230.4711f, 29.034f),
		new Vector3(145.7378f, 322.3651f, 111.1386f),
		new Vector3(1511.7168f, -2098.7117f, 75.777f),
		new Vector3(777.491f, 1287.714f, 359.297f),
		new Vector3(-1715.441f, -1134.02f, 12.075f),
		new Vector3(-1832.078f, -2805.618f, 12.944f),
		new Vector3(848.653f, -3209.231f, 4.901f),
		new Vector3(1121.2118f, 239.838f, 79.8556f),
		new Vector3(-3054.2773f, 608.0347f, 6.2058f),
		new Vector3(-2955.04f, 402.565f, 14.059f),
		new Vector3(1220.405f, 1870.591f, 77.908f),
		new Vector3(1110.4274f, -1262.8817f, 19.3388f),
		new Vector3(-1307.914f, -1258.692f, 3.536f),
		new Vector3(-172.4439f, -41.4259f, 51.3666f),
		new Vector3(-500.5161f, -64.1044f, 38.8799f),
		new Vector3(1141.1024f, -1319.1995f, 33.6567f),
		new Vector3(-1567.8386f, -239.2559f, 48.4769f),
		new Vector3(-1033.6527f, -2216.249f, 7.9812f),
		new Vector3(491.1942f, -2136.7896f, 4.9175f),
		new Vector3(2548.7385f, 341.2728f, 107.4612f),
		new Vector3(-480.7506f, -450.5746f, 33.2013f),
		new Vector3(-575.8843f, -133.6788f, 34.8194f),
		new Vector3(385.3026f, -1633.9333f, 28.2919f),
		new Vector3(-1079.7545f, -883.9249f, 3.6029f),
		new Vector3(851.1126f, -1403.54f, 25.1226f),
		new Vector3(-1307.5834f, -1527.4987f, 3.3451f),
		new Vector3(979.195f, -127.704f, 72.938f),
		new Vector3(977.524f, -1824.118f, 30.159f),
		new Vector3(-680.7855f, -879.4637f, 23.4991f),
		new Vector3(-1578.277f, -85.852f, 53.134f),
		new Vector3(-145.437f, -956.396f, 20.277f),
		new Vector3(0f, 0f, 0f),
		new Vector3(0f, 0f, 0f),
		new Vector3(0f, 0f, 0f),
		new Vector3(0f, 0f, 0f),
		new Vector3(0f, 0f, 0f),
		new Vector3(-53.0294f, -1418.961f, 28.328f),
		new Vector3(85.7264f, -824.765f, 30.0518f),
		new Vector3(-892.1681f, 132.276f, 58.3107f),
		new Vector3(192.946f, 61.563f, 82.601f),
		new Vector3(-703.855f, -1137.8f, 9.613f),
		new Vector3(187.2586f, 1246.9894f, 224.4599f),
		new Vector3(1881.0984f, -1032.1796f, 77.8668f),
		new Vector3(-803.2568f, 884.084f, 202.1938f),
		new Vector3(-2334.7673f, 263.5585f, 168.6021f),
		new Vector3(822.6735f, -2979.9612f, 5.0207f),
		new Vector3(370.895f, 793.555f, 186.567f),
		new Vector3(348.939f, -1098.917f, 28.413f),
		new Vector3(-138.215f, 984.602f, 235.012f),
		new Vector3(-3188.038f, 1209.957f, 8.607f),
		new Vector3(1220.717f, -3000.777f, 4.865f),
		new Vector3(-690.8977f, -611.4503f, 31.1423f),
		new Vector3(-1776.953f, -252.487f, 48.395f),
		new Vector3(-1327.994f, 350.675f, 62.719f),
		new Vector3(-523.9545f, -249.077f, 34.7553f),
		new Vector3(291.944f, 195.6205f, 103.3726f),
		new Vector3(717.497f, -3858.922f, 0f),
		new Vector3(1983.776f, -3537.736f, -0.187f),
		new Vector3(-2529.737f, -3526.052f, 0.375f),
		new Vector3(58.069f, -4048.858f, 0f),
		new Vector3(-2531.218f, -1086.706f, 0.937f),
		new Vector3(2223.367f, 5604.375f, 53.73f),
		new Vector3(1541.822f, 6332.851f, 23.074f),
		new Vector3(1538.296f, 1709.668f, 108.789f),
		new Vector3(96.485f, -1983.731f, 19.444f),
		new Vector3(1319.396f, -531.179f, 71.122f),
		new Vector3(-1890.009f, 267.117f, 85.454f),
		new Vector3(145.7378f, 322.3651f, 111.1386f),
		new Vector3(159.484f, -1256.225f, 28.185f),
		new Vector3(-1362.2162f, 493.5369f, 102.9044f),
		new Vector3(2607.515f, 2794.158f, 32.709f),
		new Vector3(-2784.369f, 1432.2349f, 99.9284f),
		new Vector3(707.0178f, 4181.916f, 39.7092f),
		new Vector3(1607.271f, 3560.033f, 34.43f),
		new Vector3(2324.722f, 2573.176f, 45.668f),
		new Vector3(1351.564f, 3266.227f, 37.337f),
		new Vector3(607.7536f, -411.5009f, 23.7449f),
		new Vector3(-434.221f, -2170.867f, 10.344f),
		new Vector3(-1095.199f, -1647.733f, 3.398f),
		new Vector3(157.597f, -3198.468f, 5.022f),
		new Vector3(-946.112f, 595.853f, 100.005f),
		new Vector3(372.4159f, -1249.6185f, 31.5091f),
		new Vector3(1456.2463f, 1136.5758f, 113.3255f),
		new Vector3(-1864.608f, 2073.913f, 139.996f),
		new Vector3(1815.799f, 3906.3738f, 36.2175f),
		new Vector3(-462.759f, -2683.652f, 7.761f),
		new Vector3(1087.279f, -2337.688f, 29.22f),
		new Vector3(-21.441f, -1286.825f, 32.276f),
		new Vector3(2718.743f, 1553.78f, 23.501f),
		new Vector3(3546.5344f, 3704.4949f, 35.6426f),
		new Vector3(-1614.2638f, 3105.805f, 31.5659f),
		new Vector3(-1088.3582f, -2404.3108f, 12.9452f),
		new Vector3(-2239.7952f, 259.7494f, 173.6024f),
		new Vector3(1331.7415f, -1563.0442f, 53.0515f),
		new Vector3(374.8803f, 3408.0461f, 35.4035f),
		new Vector3(871.0349f, 2380.6377f, 53.0893f),
		new Vector3(-1929.8822f, 2062.0793f, 139.8384f),
		new Vector3(-502.7667f, 5167.5654f, 88.5884f),
		new Vector3(2182.595f, -625.5231f, 95.8305f),
		new Vector3(665.8118f, -1302.871f, 22.2289f),
		new Vector3(1585.022f, 3367.705f, 36.389f),
		new Vector3(-1213.2039f, -332.6346f, 36.7809f),
		new Vector3(148.0202f, -1041.5529f, 28.3679f),
		new Vector3(316.9535f, -279.7082f, 53.1647f),
		new Vector3(-352.8193f, -50.7577f, 48.0364f),
		new Vector3(-114.7433f, 6468.952f, 30.6267f),
		new Vector3(1176.4283f, 2708.34f, 37.0879f),
		new Vector3(-2963.1091f, 485.4919f, 14.7082f),
		new Vector3(0f, 0f, 0f),
		new Vector3(0f, 0f, 0f),
		new Vector3(0f, 0f, 0f),
		new Vector3(0f, 0f, 0f),
		new Vector3(0f, 0f, 0f),
		new Vector3(0f, 0f, 0f),
		new Vector3(0f, 0f, 0f),
		new Vector3(500.9953f, -1495.6056f, 28.2887f),
		new Vector3(-306.078f, -1194.3041f, 23.3644f),
		new Vector3(1514.2993f, 766.6217f, 76.5565f),
		new Vector3(1551.1461f, 3723.742f, 33.5063f),
		new Vector3(1253.8975f, 1829.7255f, 80.3815f),
		new Vector3(1443.3959f, 6493.772f, 19.2088f),
		new Vector3(53.1556f, -798.3552f, 30.5914f),
		new Vector3(-517.5797f, -678.1479f, 32.6712f),
		new Vector3(-1183.1229f, -883.3275f, 12.7615f),
		new Vector3(1266.059f, -363.5351f, 68.0571f),
		new Vector3(415.9828f, -1902.3915f, 24.6188f),
		new Vector3(-1825.3259f, 789.7377f, 137.2213f),
		new Vector3(-438.8133f, 1597.5897f, 357.4732f),
		new Vector3(806.726f, -1073.2175f, 27.926f),
		new Vector3(52.7956f, -1480.081f, 28.2709f),
		new Vector3(-627.9026f, -306.3939f, 34.344f),
		new Vector3(-760.229f, 5580.359f, 35.715f),
		new Vector3(1262.771f, 3545.986f, 34.156f),
		new Vector3(2367.2483f, 2543.4507f, 45.6674f),
		new Vector3(2663.8582f, 1647.2152f, 23.591f),
		new Vector3(1469.5287f, 6551.8335f, 13.6859f),
		new Vector3(-1493.8678f, 4971.4272f, 62.8999f),
		new Vector3(1877.726f, 6408.4146f, 45.6693f),
		new Vector3(3427.5923f, 3761.2312f, 29.6426f),
		new Vector3(2693.03f, 3272.0945f, 54.2405f),
		new Vector3(-2549.511f, 2316.6694f, 32.2158f),
		new Vector3(1249.812f, -334.981f, 68.082f),
		new Vector3(-646.743f, -1749.078f, 23.432f),
		new Vector3(1982.629f, 3786.232f, 31.181f),
		new Vector3(2588.2048f, 443.4924f, 107.4557f),
		new Vector3(970.9243f, 3616.4763f, 31.6212f),
		new Vector3(1362.8193f, -554.5222f, 73.3379f),
		new Vector3(-1151.8676f, 948.8068f, 198.0139f),
		new Vector3(140.45f, -246.704f, 50.504f),
		new Vector3(874.578f, -2174.948f, 29.519f),
		new Vector3(45.724f, -1450.489f, 28.312f),
		new Vector3(-493.817f, -2224.67f, 5.788f),
		new Vector3(674.72f, 672.161f, 127.911f),
		new Vector3(-3169.228f, 1105.144f, 19.706f),
		new Vector3(2863.803f, 1513.051f, 23.567f),
		new Vector3(-1183.289f, -363.908f, 35.547f),
		new Vector3(2352.1423f, 4872.04f, 40.8114f),
		new Vector3(2593.027f, 3171.4802f, 50.0521f),
		new Vector3(854.003f, 2357.536f, 52.059f),
		new Vector3(1438.18f, 3615.838f, 33.93f),
		new Vector3(736.687f, 4191.176f, 39.728f),
		new Vector3(1458.731f, 6542.056f, 13.836f),
		new Vector3(-2271.835f, 4280.214f, 44.651f),
		new Vector3(-1132.408f, 2694.927f, 17.8f),
		new Vector3(-744.342f, 5538.266f, 32.486f),
		new Vector3(-100.727f, 6580.415f, 28.402f),
		new Vector3(-556.357f, 290.0981f, 81.1763f),
		new Vector3(-1171.9191f, -2042.6718f, 12.9125f),
		new Vector3(1440.448f, -2294.4116f, 65.9201f),
		new Vector3(2941.746f, 2782.836f, 38.598f),
		new Vector3(3688.924f, 4562.783f, 24.188f)
	};

	internal static readonly Vector3[][] Ents = new Vector3[175][]
	{
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[14]
		{
			new Vector3(2223.367f, 5604.375f, 53.73f),
			new Vector3(2207.813f, 5594.278f, 52.789f),
			new Vector3(2207.595f, 5596.149f, 52.771f),
			new Vector3(2196.89f, 5601.636f, 52.579f),
			new Vector3(2192.467f, 5599.118f, 52.705f),
			new Vector3(2196.249f, 5595.646f, 52.778f),
			new Vector3(2196.3657f, 5608.1304f, 52.4936f),
			new Vector3(2213.252f, 5608.22f, 53.016f),
			new Vector3(2227.766f, 5596.991f, 53.129f),
			new Vector3(2228.625f, 5598.366f, 53.23f),
			new Vector3(2227.284f, 5575.317f, 52.664f),
			new Vector3(2220.734f, 5578.728f, 52.755f),
			new Vector3(2200.6055f, 5612.011f, 52.5211f),
			new Vector3(2217.144f, 5634.98f, 54.933f)
		},
		new Vector3[12]
		{
			new Vector3(1541.822f, 6332.851f, 23.074f),
			new Vector3(1541.99f, 6337.129f, 23.078f),
			new Vector3(1534.581f, 6338.251f, 23.172f),
			new Vector3(1532.25f, 6331.198f, 23.291f),
			new Vector3(1532.586f, 6329.914f, 23.295f),
			new Vector3(1517.545f, 6335.366f, 23.112f),
			new Vector3(1500.878f, 6341.661f, 22.925f),
			new Vector3(1505.647f, 6328.62f, 23.061f),
			new Vector3(1510.234f, 6326.173f, 23.612f),
			new Vector3(1512.621f, 6335.822f, 23.036f),
			new Vector3(1525.219f, 6346.145f, 23.07f),
			new Vector3(1524.152f, 6345.247f, 23.087f)
		},
		new Vector3[11]
		{
			new Vector3(1538.296f, 1709.668f, 108.789f),
			new Vector3(1533.71f, 1714.037f, 109.065f),
			new Vector3(1533.096f, 1712.738f, 108.895f),
			new Vector3(1518.351f, 1704.085f, 109.087f),
			new Vector3(1537.05f, 1703.378f, 108.671f),
			new Vector3(1534.037f, 1704.027f, 108.719f),
			new Vector3(1537.546f, 1700.259f, 108.679f),
			new Vector3(1525.4341f, 1706.5836f, 108.8623f),
			new Vector3(1525.013f, 1710.231f, 109.012f),
			new Vector3(1520.279f, 1714.443f, 109.163f),
			new Vector3(1521.151f, 1713.333f, 109.035f)
		},
		new Vector3[10]
		{
			new Vector3(96.485f, -1983.731f, 19.444f),
			new Vector3(113.232f, -1978.512f, 19.975f),
			new Vector3(118.232f, -1977.591f, 19.924f),
			new Vector3(114.068f, -1960.969f, 20.339f),
			new Vector3(106.097f, -1974.508f, 19.944f),
			new Vector3(101.501f, -1975.017f, 19.933f),
			new Vector3(102.711f, -1975.196f, 19.94f),
			new Vector3(101.809f, -1981.893f, 19.773f),
			new Vector3(100.652f, -1980.782f, 19.718f),
			new Vector3(82.546f, -1984.14f, 19.662f)
		},
		new Vector3[10]
		{
			new Vector3(1319.396f, -531.179f, 71.122f),
			new Vector3(1338.3718f, -517.6409f, 71.0657f),
			new Vector3(1342.796f, -516.9342f, 71.185f),
			new Vector3(1340.0076f, -521.2045f, 71.0657f),
			new Vector3(1342.4371f, -519.9394f, 71.0657f),
			new Vector3(1333.3823f, -519.825f, 71.0657f),
			new Vector3(1330.0563f, -519.116f, 71.0657f),
			new Vector3(1332.344f, -515.08f, 71.066f),
			new Vector3(1331.303f, -514.235f, 71.21f),
			new Vector3(1341.311f, -528.554f, 71.312f)
		},
		new Vector3[10]
		{
			new Vector3(-1890.009f, 267.117f, 85.454f),
			new Vector3(-1886.013f, 269.056f, 85.454f),
			new Vector3(-1882.118f, 270.111f, 85.455f),
			new Vector3(-1887.092f, 258.803f, 85.061f),
			new Vector3(-1885.693f, 258.062f, 85.061f),
			new Vector3(-1892.735f, 251.989f, 85.253f),
			new Vector3(-1887.144f, 240.055f, 85.453f),
			new Vector3(-1894.838f, 265.323f, 85.252f),
			new Vector3(-1875.175f, 250.379f, 85.061f),
			new Vector3(-1876.528f, 249.424f, 85.061f)
		},
		new Vector3[10]
		{
			new Vector3(145.0552f, 320.328f, 111.1386f),
			new Vector3(139.682f, 310.455f, 111.1386f),
			new Vector3(139.8206f, 311.9205f, 111.1386f),
			new Vector3(123.034f, 313.4146f, 111.1395f),
			new Vector3(136.981f, 307.6854f, 111.1386f),
			new Vector3(136.7762f, 319.34f, 111.1386f),
			new Vector3(137.5527f, 318.8812f, 111.1386f),
			new Vector3(146.11f, 312.8365f, 111.1386f),
			new Vector3(148.5522f, 320.4322f, 111.1386f),
			new Vector3(122.8357f, 311.8524f, 111.135f)
		},
		new Vector3[10]
		{
			new Vector3(179.3272f, -1245.5569f, 28.1985f),
			new Vector3(157.433f, -1253.1835f, 28.1731f),
			new Vector3(153.6207f, -1243.4739f, 28.1985f),
			new Vector3(165.7601f, -1248.0408f, 28.1985f),
			new Vector3(162.8093f, -1254.9581f, 28.2921f),
			new Vector3(149.6924f, -1236.4883f, 28.1985f),
			new Vector3(160.4743f, -1233.7089f, 28.3196f),
			new Vector3(159.0182f, -1234.4423f, 28.3195f),
			new Vector3(155.6285f, -1249.2185f, 28.1985f),
			new Vector3(154.1779f, -1249.4545f, 28.1985f)
		},
		new Vector3[10]
		{
			new Vector3(-1371.8f, 479.778f, 103.7f),
			new Vector3(-1368.935f, 489.403f, 103.455f),
			new Vector3(-1363.8788f, 490.7928f, 102.9601f),
			new Vector3(-1350.56f, 485.545f, 102.691f),
			new Vector3(-1351.437f, 475.254f, 102.891f),
			new Vector3(-1352.445f, 474.243f, 102.866f),
			new Vector3(-1352.563f, 491.796f, 102.891f),
			new Vector3(-1360.365f, 492.321f, 102.837f),
			new Vector3(-1359.085f, 492.115f, 102.846f),
			new Vector3(-1358.079f, 479.265f, 103.516f)
		},
		new Vector3[10]
		{
			new Vector3(2601.185f, 2804.296f, 32.82f),
			new Vector3(2610.962f, 2793.66f, 32.708f),
			new Vector3(2606.106f, 2812.86f, 32.742f),
			new Vector3(2606.094f, 2797.879f, 32.721f),
			new Vector3(2606.948f, 2796.563f, 32.725f),
			new Vector3(2615.565f, 2801.733f, 32.718f),
			new Vector3(2614.184f, 2801.586f, 32.719f),
			new Vector3(2609.883f, 2819.251f, 32.562f),
			new Vector3(2605.283f, 2812.256f, 32.738f),
			new Vector3(2598.273f, 2817.808f, 32.748f)
		},
		new Vector3[10]
		{
			new Vector3(-2781.346f, 1431.2354f, 99.9285f),
			new Vector3(-2765.037f, 1436.872f, 100f),
			new Vector3(-2769.716f, 1440.6754f, 100.0007f),
			new Vector3(-2784.7979f, 1445.6311f, 99.8553f),
			new Vector3(-2788.1243f, 1429.918f, 99.9284f),
			new Vector3(-2789.1738f, 1431.1488f, 99.9284f),
			new Vector3(-2792.1865f, 1439.3551f, 99.9284f),
			new Vector3(-2777.18f, 1432.8794f, 99.9362f),
			new Vector3(-2779.6907f, 1421.4644f, 99.9284f),
			new Vector3(-2779.6787f, 1423.0853f, 99.9284f)
		},
		new Vector3[10]
		{
			new Vector3(709.744f, 4179.829f, 39.709f),
			new Vector3(709.092f, 4169.224f, 39.718f),
			new Vector3(721.219f, 4179.948f, 39.709f),
			new Vector3(728.306f, 4175.113f, 39.709f),
			new Vector3(721.302f, 4175.081f, 39.709f),
			new Vector3(719.737f, 4175.373f, 39.709f),
			new Vector3(723.024f, 4166.637f, 39.757f),
			new Vector3(723.152f, 4185.554f, 39.709f),
			new Vector3(723.98f, 4184.852f, 39.709f),
			new Vector3(729.379f, 4192.108f, 39.705f)
		},
		new Vector3[15]
		{
			new Vector3(1607.271f, 3560.033f, 34.43f),
			new Vector3(1613.674f, 3573.632f, 37.7314f),
			new Vector3(1594.1106f, 3598.1243f, 34.4349f),
			new Vector3(1584.5978f, 3624.2263f, 37.7353f),
			new Vector3(1585.2173f, 3590.0557f, 37.7369f),
			new Vector3(1577.2109f, 3616.232f, 37.7802f),
			new Vector3(1593.301f, 3593.138f, 37.7715f),
			new Vector3(1596.752f, 3586.5579f, 37.7715f),
			new Vector3(1600.1476f, 3581.6235f, 37.9148f),
			new Vector3(1592.8492f, 3586.9675f, 37.7715f),
			new Vector3(1593.0339f, 3585.9468f, 37.7715f),
			new Vector3(1604.1997f, 3568.24f, 37.7802f),
			new Vector3(1576.3925f, 3614.9587f, 37.7802f),
			new Vector3(1594.4028f, 3579.7556f, 37.7715f),
			new Vector3(1605.6097f, 3570.639f, 37.7802f)
		},
		new Vector3[10]
		{
			new Vector3(2324.722f, 2573.176f, 45.668f),
			new Vector3(2329.8906f, 2578.8994f, 45.6677f),
			new Vector3(2319.66f, 2571.708f, 45.668f),
			new Vector3(2315.873f, 2572.822f, 45.668f),
			new Vector3(2314.292f, 2577.6277f, 45.6677f),
			new Vector3(2318.56f, 2587.299f, 45.648f),
			new Vector3(2324.464f, 2581.219f, 45.655f),
			new Vector3(2323.737f, 2580.018f, 45.659f),
			new Vector3(2317.847f, 2577.786f, 45.668f),
			new Vector3(2316.579f, 2578.618f, 45.665f)
		},
		new Vector3[11]
		{
			new Vector3(1351.564f, 3266.227f, 37.337f),
			new Vector3(1360.848f, 3275.43f, 36.984f),
			new Vector3(1356.158f, 3271.952f, 37.093f),
			new Vector3(1352.212f, 3276.117f, 36.688f),
			new Vector3(1351.645f, 3274.88f, 36.748f),
			new Vector3(1360.5f, 3266.615f, 37.531f),
			new Vector3(1358.225f, 3266.394f, 37.5f),
			new Vector3(1360.982f, 3272.951f, 37.164f),
			new Vector3(1360.684f, 3269.181f, 37.393f),
			new Vector3(1354.493f, 3266.777f, 37.389f),
			new Vector3(1356.688f, 3274.843f, 36.92f)
		},
		new Vector3[12]
		{
			new Vector3(607.7536f, -411.5009f, 23.7449f),
			new Vector3(600.722f, -469.078f, 25.043f),
			new Vector3(605.769f, -437.312f, 23.745f),
			new Vector3(604.969f, -444.218f, 23.745f),
			new Vector3(598.725f, -438.335f, 23.745f),
			new Vector3(599.535f, -426.803f, 23.745f),
			new Vector3(601.719f, -427.373f, 23.745f),
			new Vector3(601.823f, -456.221f, 23.745f),
			new Vector3(600.545f, -455.114f, 23.745f),
			new Vector3(600.7632f, -444.4445f, 23.7449f),
			new Vector3(604.319f, -452.014f, 23.745f),
			new Vector3(609.438f, -420.677f, 23.745f)
		},
		new Vector3[10]
		{
			new Vector3(-434.221f, -2170.867f, 10.344f),
			new Vector3(-444.407f, -2165.335f, 9.318f),
			new Vector3(-435.927f, -2165.662f, 9.318f),
			new Vector3(-436.842f, -2166.187f, 9.32f),
			new Vector3(-437.1024f, -2182.0806f, 9.3279f),
			new Vector3(-440.36f, -2181.536f, 9.323f),
			new Vector3(-444.922f, -2181.474f, 9.318f),
			new Vector3(-448.192f, -2176.427f, 10.446f),
			new Vector3(-442.883f, -2178.217f, 9.318f),
			new Vector3(-429.1713f, -2168.3433f, 9.3281f)
		},
		new Vector3[12]
		{
			new Vector3(-1095.199f, -1647.733f, 3.398f),
			new Vector3(-1098.474f, -1656.623f, 3.398f),
			new Vector3(-1104.352f, -1665.612f, 6.357f),
			new Vector3(-1105.561f, -1663.448f, 6.357f),
			new Vector3(-1097.655f, -1659.29f, 6.348f),
			new Vector3(-1097.363f, -1660.376f, 6.348f),
			new Vector3(-1102.56f, -1653.979f, 6.97f),
			new Vector3(-1091.1952f, -1651.0695f, 6.4484f),
			new Vector3(-1100.763f, -1659.896f, 9.163f),
			new Vector3(-1091.983f, -1655.087f, 9.157f),
			new Vector3(-1097.723f, -1660.198f, 9.222f),
			new Vector3(-1091.7823f, -1656.8333f, 6.3569f)
		},
		new Vector3[12]
		{
			new Vector3(157.597f, -3198.468f, 5.022f),
			new Vector3(139.965f, -3195.321f, 4.858f),
			new Vector3(146.403f, -3189.602f, 4.858f),
			new Vector3(145.926f, -3188.727f, 4.858f),
			new Vector3(152.849f, -3191.688f, 4.907f),
			new Vector3(140.876f, -3193.478f, 4.858f),
			new Vector3(143.964f, -3179.925f, 4.858f),
			new Vector3(151.914f, -3190.29f, 4.882f),
			new Vector3(156.843f, -3190.249f, 6.036f),
			new Vector3(156.86f, -3199.295f, 5.022f),
			new Vector3(153.1f, -3187.523f, 4.915f),
			new Vector3(142.677f, -3184.256f, 4.858f)
		},
		new Vector3[12]
		{
			new Vector3(-946.112f, 595.853f, 100.005f),
			new Vector3(-945.925f, 594.656f, 100.005f),
			new Vector3(-941.838f, 599.332f, 104.443f),
			new Vector3(-940.698f, 599.931f, 104.443f),
			new Vector3(-953.5f, 612.659f, 108.67f),
			new Vector3(-952.311f, 611.441f, 108.669f),
			new Vector3(-934.049f, 604.464f, 108.769f),
			new Vector3(-939.451f, 616.915f, 108.769f),
			new Vector3(-938.23f, 616.831f, 108.767f),
			new Vector3(-955.852f, 597.821f, 108.303f),
			new Vector3(-954.158f, 597.961f, 108.303f),
			new Vector3(-944.777f, 601.722f, 108.224f)
		},
		new Vector3[12]
		{
			new Vector3(372.4159f, -1249.6185f, 31.5091f),
			new Vector3(368.3938f, -1242.3682f, 31.5089f),
			new Vector3(349.628f, -1230.797f, 31.509f),
			new Vector3(347.2758f, -1236.8652f, 31.509f),
			new Vector3(348.3792f, -1236.1938f, 31.509f),
			new Vector3(351.2424f, -1246.2428f, 31.509f),
			new Vector3(349.7538f, -1246.5436f, 31.509f),
			new Vector3(342.2336f, -1252.6233f, 31.509f),
			new Vector3(342.6555f, -1245.0441f, 31.509f),
			new Vector3(364.4041f, -1236.99f, 31.5088f),
			new Vector3(361.7885f, -1244.5767f, 31.509f),
			new Vector3(362.276f, -1246.3629f, 31.509f)
		},
		new Vector3[12]
		{
			new Vector3(1456.2463f, 1136.5758f, 113.3255f),
			new Vector3(1469.4546f, 1133.4269f, 113.3289f),
			new Vector3(1460.6083f, 1133.2986f, 113.3287f),
			new Vector3(1485.5845f, 1135.0779f, 113.3343f),
			new Vector3(1487.6183f, 1128.5717f, 113.3367f),
			new Vector3(1474.7329f, 1134.895f, 113.3343f),
			new Vector3(1473.3729f, 1136.1813f, 113.3343f),
			new Vector3(1471.7339f, 1144.9672f, 113.3343f),
			new Vector3(1461.7561f, 1146.6469f, 113.334f),
			new Vector3(1462.5193f, 1147.8784f, 113.3342f),
			new Vector3(1491.3279f, 1128.6244f, 113.3343f),
			new Vector3(1480.1603f, 1125.4182f, 113.3343f)
		},
		new Vector3[12]
		{
			new Vector3(-1864.608f, 2073.913f, 139.996f),
			new Vector3(-1892.682f, 2087.707f, 139.995f),
			new Vector3(-1872.658f, 2074.342f, 139.996f),
			new Vector3(-1873.718f, 2073.737f, 139.997f),
			new Vector3(-1885.1f, 2078.153f, 139.997f),
			new Vector3(-1886.219f, 2085.255f, 139.995f),
			new Vector3(-1886.928f, 2086.261f, 139.995f),
			new Vector3(-1879.955f, 2092.161f, 139.994f),
			new Vector3(-1873.387f, 2093.955f, 139.065f),
			new Vector3(-1873.677f, 2095.339f, 138.873f),
			new Vector3(-1894.432f, 2078.717f, 139.998f),
			new Vector3(-1874.26f, 2080.988f, 139.996f)
		},
		new Vector3[12]
		{
			new Vector3(1815.799f, 3906.3738f, 36.2175f),
			new Vector3(1816.5088f, 3907.7405f, 36.2175f),
			new Vector3(1809.5895f, 3892.6736f, 32.8064f),
			new Vector3(1808.8761f, 3907.5793f, 32.7256f),
			new Vector3(1802.5353f, 3915.0024f, 36.0727f),
			new Vector3(1819.6069f, 3894.3801f, 32.6855f),
			new Vector3(1816.9224f, 3917.3696f, 32.5425f),
			new Vector3(1799.2098f, 3908.035f, 32.9844f),
			new Vector3(1800.0778f, 3909.3533f, 32.9114f),
			new Vector3(1811.9745f, 3898.99f, 32.7084f),
			new Vector3(1807.3427f, 3926.3877f, 32.7042f),
			new Vector3(1821.1665f, 3902.7163f, 32.6102f)
		},
		new Vector3[4]
		{
			new Vector3(-462.759f, -2683.652f, 7.761f),
			new Vector3(-460.096f, -2643.152f, 7.761f),
			new Vector3(-508.391f, -2710.002f, 7.76f),
			new Vector3(-430.529f, -2641.913f, 7.761f)
		},
		new Vector3[4]
		{
			new Vector3(1087.279f, -2337.688f, 29.22f),
			new Vector3(1092.878f, -2257.544f, 29.176f),
			new Vector3(1082.428f, -2270.471f, 29.36f),
			new Vector3(1095.0758f, -2314.9866f, 29.0931f)
		},
		new Vector3[4]
		{
			new Vector3(-21.441f, -1286.825f, 32.276f),
			new Vector3(-47.145f, -1327.893f, 28.977f),
			new Vector3(-29.358f, -1268.328f, 28.293f),
			new Vector3(-40.5522f, -1302.0854f, 28.0832f)
		},
		new Vector3[4]
		{
			new Vector3(2718.743f, 1553.78f, 23.501f),
			new Vector3(2759.9368f, 1514.651f, 23.5007f),
			new Vector3(2756.5872f, 1549.8148f, 23.501f),
			new Vector3(2772.0562f, 1571.2339f, 29.7919f)
		},
		new Vector3[4]
		{
			new Vector3(3546.5344f, 3704.4949f, 35.6426f),
			new Vector3(3478.473f, 3756.13f, 31.685f),
			new Vector3(3534.4136f, 3739.4731f, 35.673f),
			new Vector3(3600.9712f, 3729.2092f, 35.3106f)
		},
		new Vector3[4]
		{
			new Vector3(-1614.2638f, 3105.805f, 31.5659f),
			new Vector3(-1653.5345f, 3152.8914f, 30.7075f),
			new Vector3(-1634.8878f, 3018.352f, 30.8255f),
			new Vector3(-1617.5249f, 3071.379f, 31.3001f)
		},
		new Vector3[7]
		{
			new Vector3(-1088.3582f, -2404.3108f, 12.9452f),
			new Vector3(-1049.3065f, -2387.7744f, 27.506f),
			new Vector3(-1094.3127f, -2402.9868f, 12.9452f),
			new Vector3(-1095.3607f, -2402.9172f, 12.9452f),
			new Vector3(-1098.5901f, -2423.0312f, 12.9451f),
			new Vector3(-1099.147f, -2422.0305f, 12.9452f),
			new Vector3(-1080.6699f, -2423.135f, 12.9451f)
		},
		new Vector3[9]
		{
			new Vector3(-2239.7952f, 259.7494f, 173.6024f),
			new Vector3(-2239.8372f, 294.7111f, 183.6052f),
			new Vector3(-2266.982f, 266.6433f, 183.6016f),
			new Vector3(-2247.1f, 267.64f, 173.614f),
			new Vector3(-2255.5093f, 252.2386f, 173.6017f),
			new Vector3(-2254.6865f, 251.205f, 173.6017f),
			new Vector3(-2228.5615f, 253.4118f, 173.6017f),
			new Vector3(-2246.1094f, 275.7967f, 173.6017f),
			new Vector3(-2245.0535f, 275.3733f, 173.6017f)
		},
		new Vector3[9]
		{
			new Vector3(1331.7415f, -1563.0442f, 53.0515f),
			new Vector3(1261.1719f, -1574.2103f, 77.9697f),
			new Vector3(1335.8293f, -1553.2379f, 53.0515f),
			new Vector3(1334.6962f, -1552.0117f, 53.0515f),
			new Vector3(1323.994f, -1552.8911f, 50.2518f),
			new Vector3(1331.2653f, -1579.5814f, 53.1856f),
			new Vector3(1328.5305f, -1572.607f, 53.0515f),
			new Vector3(1340.7974f, -1585.0375f, 53.2821f),
			new Vector3(1341.6534f, -1583.8058f, 53.2069f)
		},
		new Vector3[9]
		{
			new Vector3(374.8803f, 3408.0461f, 35.4035f),
			new Vector3(438.3903f, 3440.3987f, 50.4609f),
			new Vector3(360.845f, 3412.136f, 35.4035f),
			new Vector3(360.9516f, 3413.238f, 35.3456f),
			new Vector3(361.0782f, 3425.2754f, 37.552f),
			new Vector3(370.6835f, 3419.1904f, 35.2934f),
			new Vector3(369.6345f, 3419.2046f, 35.3212f),
			new Vector3(356.8638f, 3409.3027f, 35.4036f),
			new Vector3(350.1174f, 3399.6013f, 41.2786f)
		},
		new Vector3[9]
		{
			new Vector3(871.0349f, 2380.6377f, 53.0893f),
			new Vector3(958.0237f, 2393.0813f, 80.6777f),
			new Vector3(847.1891f, 2373.9426f, 55.802f),
			new Vector3(849.9548f, 2384.4424f, 53.1459f),
			new Vector3(860.9609f, 2371.2585f, 53.7342f),
			new Vector3(861.5726f, 2370.2505f, 53.5292f),
			new Vector3(860.7336f, 2386.6208f, 53.1126f),
			new Vector3(861.8477f, 2387.5942f, 53.1267f),
			new Vector3(830.2946f, 2361.6965f, 51.4858f)
		},
		new Vector3[9]
		{
			new Vector3(-1929.8822f, 2062.0793f, 139.8384f),
			new Vector3(-1949.0258f, 2083.6877f, 151.6173f),
			new Vector3(-1921.8933f, 2048.1042f, 140.5228f),
			new Vector3(-1920.6543f, 2048.0747f, 140.9686f),
			new Vector3(-1921.3035f, 2085.4187f, 137.0539f),
			new Vector3(-1921.1853f, 2086.283f, 136.9374f),
			new Vector3(-1896.0563f, 2060.4011f, 139.9598f),
			new Vector3(-1896.2233f, 2059.3894f, 139.9545f),
			new Vector3(-1898.6945f, 2045.0355f, 139.9082f)
		},
		new Vector3[10]
		{
			new Vector3(-496.4034f, 5167.859f, 87.247f),
			new Vector3(-505.7346f, 5172.3687f, 88.4034f),
			new Vector3(-509.012f, 5167.83f, 88.4932f),
			new Vector3(-499.9164f, 5167.611f, 88.579f),
			new Vector3(-506.9306f, 5172.289f, 88.4298f),
			new Vector3(-495.6701f, 5166.1514f, 86.9289f),
			new Vector3(-510.7925f, 5208.158f, 87.0017f),
			new Vector3(-515.2978f, 5187.306f, 88.5829f),
			new Vector3(-514.0782f, 5186.4897f, 88.5858f),
			new Vector3(-509.5667f, 5166.706f, 88.5283f)
		},
		new Vector3[10]
		{
			new Vector3(2183.8752f, -617.4717f, 95.2203f),
			new Vector3(2202.2869f, -612.2864f, 100.591f),
			new Vector3(2187.4119f, -623.7012f, 96.3205f),
			new Vector3(2191.3882f, -622.7308f, 96.9525f),
			new Vector3(2191.3452f, -625.5317f, 96.2943f),
			new Vector3(2163.73f, -616.7684f, 95.3207f),
			new Vector3(2167.74f, -614.5851f, 95.2831f),
			new Vector3(2176.9814f, -625.3688f, 95.3616f),
			new Vector3(2163.9421f, -617.7948f, 95.3149f),
			new Vector3(2174.1687f, -639.7013f, 94.7061f)
		},
		new Vector3[10]
		{
			new Vector3(673.7896f, -1349.1462f, 23.2366f),
			new Vector3(663.4261f, -1307.2482f, 21.8231f),
			new Vector3(662.0548f, -1308.0181f, 21.6201f),
			new Vector3(671.4999f, -1317.4722f, 23.2987f),
			new Vector3(672.1763f, -1318.4807f, 23.3581f),
			new Vector3(672.8774f, -1332.9255f, 23.403f),
			new Vector3(666.6895f, -1278.3153f, 22.2916f),
			new Vector3(669.2861f, -1295.6968f, 22.8336f),
			new Vector3(668.1089f, -1295.9933f, 22.691f),
			new Vector3(661.7819f, -1325.8817f, 18.8096f)
		},
		new Vector3[10]
		{
			new Vector3(1583.8949f, 3372.4365f, 35.8814f),
			new Vector3(1583.4701f, 3375.8645f, 35.3822f),
			new Vector3(1582.2316f, 3375.7751f, 35.3474f),
			new Vector3(1583.0837f, 3382.2043f, 37.3376f),
			new Vector3(1576.7192f, 3365.8613f, 41.1266f),
			new Vector3(1584.2388f, 3382.7307f, 37.316f),
			new Vector3(1591.3486f, 3368.3933f, 36.5576f),
			new Vector3(1580.5215f, 3362.8357f, 36.6727f),
			new Vector3(1603.3044f, 3383.2913f, 35.6733f),
			new Vector3(1567.01f, 3368.621f, 35.3179f)
		},
		new Vector3[3]
		{
			new Vector3(-1213.2039f, -332.6346f, 36.7809f),
			new Vector3(-1210.3801f, -329.2486f, 36.781f),
			new Vector3(-1212.7844f, -336.277f, 36.7958f)
		},
		new Vector3[3]
		{
			new Vector3(148.0202f, -1041.5529f, 28.3679f),
			new Vector3(152.6281f, -1041.16f, 28.368f),
			new Vector3(145.239f, -1044.2433f, 28.368f)
		},
		new Vector3[3]
		{
			new Vector3(316.9535f, -279.7082f, 53.1647f),
			new Vector3(309.3881f, -282.5396f, 53.1647f),
			new Vector3(312.3035f, -280.0294f, 53.1646f)
		},
		new Vector3[3]
		{
			new Vector3(-352.8193f, -50.7577f, 48.0364f),
			new Vector3(-355.9316f, -53.6013f, 48.0364f),
			new Vector3(-348.337f, -50.4038f, 48.0477f)
		},
		new Vector3[5]
		{
			new Vector3(-114.7433f, 6468.952f, 30.6267f),
			new Vector3(-105.6677f, 6470.665f, 30.6267f),
			new Vector3(-101.3648f, 6463.0913f, 30.6267f),
			new Vector3(-111.2817f, 6470.2856f, 30.6267f),
			new Vector3(-104.0783f, 6478.0137f, 30.6267f)
		},
		new Vector3[3]
		{
			new Vector3(1176.4283f, 2708.34f, 37.0879f),
			new Vector3(1177.7773f, 2711.7297f, 37.1028f),
			new Vector3(1172.5922f, 2706.429f, 37.0991f)
		},
		new Vector3[3]
		{
			new Vector3(-2963.1091f, 485.4919f, 14.7082f),
			new Vector3(-2957.84f, 479.6408f, 14.697f),
			new Vector3(-2961.0808f, 481.3181f, 14.6969f)
		},
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[6]
		{
			new Vector3(503.867f, -1493.3629f, 28.2883f),
			new Vector3(504.6224f, -1494.4047f, 28.2883f),
			new Vector3(504.6451f, -1496.9001f, 28.2883f),
			new Vector3(503.6253f, -1498.007f, 28.2887f),
			new Vector3(500.9527f, -1499.1401f, 28.2889f),
			new Vector3(507.4373f, -1503.8832f, 28.2889f)
		},
		new Vector3[6]
		{
			new Vector3(-312.1628f, -1186.0419f, 23.0713f),
			new Vector3(-310.6528f, -1185.6691f, 23.0333f),
			new Vector3(-308.4798f, -1185.5841f, 22.9995f),
			new Vector3(-309.139f, -1186.9707f, 23.0649f),
			new Vector3(-305.8925f, -1198.1355f, 23.564f),
			new Vector3(-306.1386f, -1182.0898f, 22.8008f)
		},
		new Vector3[6]
		{
			new Vector3(1513.6732f, 765.7475f, 78.4001f),
			new Vector3(1527.0199f, 789.6424f, 76.447f),
			new Vector3(1525.9358f, 788.211f, 76.4419f),
			new Vector3(1526.0186f, 789.6067f, 76.4456f),
			new Vector3(1513.7229f, 770.645f, 76.4407f),
			new Vector3(1516.1913f, 766.4432f, 76.5476f)
		},
		new Vector3[6]
		{
			new Vector3(1551.1157f, 3724.4275f, 35.4848f),
			new Vector3(1545.1212f, 3722.0298f, 33.5886f),
			new Vector3(1547.5483f, 3723.7407f, 33.4954f),
			new Vector3(1546.2008f, 3721.774f, 33.545f),
			new Vector3(1545.146f, 3720.8865f, 33.6064f),
			new Vector3(1551.8186f, 3725.8267f, 33.516f)
		},
		new Vector3[6]
		{
			new Vector3(1254.124f, 1829.9847f, 82.4135f),
			new Vector3(1249.1696f, 1815.6152f, 80.1246f),
			new Vector3(1249.3407f, 1816.9155f, 80.1305f),
			new Vector3(1251.6426f, 1832.6827f, 80.0746f),
			new Vector3(1249.7122f, 1833.2927f, 79.8703f),
			new Vector3(1251.0763f, 1822.674f, 80.2503f)
		},
		new Vector3[6]
		{
			new Vector3(1449.911f, 6495.0728f, 19.3625f),
			new Vector3(1448.1017f, 6495.1567f, 19.3114f),
			new Vector3(1443.4978f, 6497.688f, 19.1405f),
			new Vector3(1442.6526f, 6498.7773f, 19.0986f),
			new Vector3(1449.916f, 6497.0366f, 19.3262f),
			new Vector3(1448.121f, 6497.1196f, 19.2761f)
		},
		new Vector3[4]
		{
			new Vector3(53.1556f, -798.3552f, 30.5914f),
			new Vector3(51.6393f, -796.5381f, 30.597f),
			new Vector3(1964.851f, -973.1319f, 77.4328f),
			new Vector3(1964.2341f, -968.517f, 77.5038f)
		},
		new Vector3[4]
		{
			new Vector3(-517.5797f, -678.1479f, 32.6712f),
			new Vector3(-515.9768f, -675.8896f, 32.6712f),
			new Vector3(-1153.774f, 927.059f, 197.3179f),
			new Vector3(-1156.2605f, 925.5966f, 197.076f)
		},
		new Vector3[4]
		{
			new Vector3(-1183.1229f, -883.3275f, 12.7615f),
			new Vector3(-1180.474f, -885.1118f, 12.8006f),
			new Vector3(1083.7166f, -775.5884f, 57.2062f),
			new Vector3(1080.2471f, -775.7218f, 57.2125f)
		},
		new Vector3[4]
		{
			new Vector3(1266.059f, -363.5351f, 68.0571f),
			new Vector3(1267.0961f, -364.6997f, 68.0488f),
			new Vector3(-944.8234f, -2501.6294f, 13.5492f),
			new Vector3(-947.8298f, -2503.362f, 13.5389f)
		},
		new Vector3[4]
		{
			new Vector3(415.9828f, -1902.3915f, 24.6188f),
			new Vector3(413.5625f, -1899.9163f, 24.6624f),
			new Vector3(-2981.339f, 355.0246f, 13.9461f),
			new Vector3(-2981.0278f, 356.5624f, 13.9469f)
		},
		new Vector3[4]
		{
			new Vector3(-1825.3259f, 789.7377f, 137.2213f),
			new Vector3(-1824.7328f, 792.2637f, 137.1852f),
			new Vector3(748.6979f, -1720.1068f, 28.3946f),
			new Vector3(748.9615f, -1717.6268f, 28.314f)
		},
		new Vector3[4]
		{
			new Vector3(-438.8133f, 1597.5897f, 357.4732f),
			new Vector3(-440.1783f, 1598.8892f, 357.4732f),
			new Vector3(-299.6683f, -1164.1482f, 22.1059f),
			new Vector3(-301.289f, -1162.0038f, 22.0686f)
		},
		new Vector3[4]
		{
			new Vector3(806.726f, -1073.2175f, 27.926f),
			new Vector3(805.5734f, -1071.8856f, 27.4709f),
			new Vector3(-1549.7545f, 1380.0989f, 125.1934f),
			new Vector3(-1551.2634f, 1379.3604f, 125.297f)
		},
		new Vector3[4]
		{
			new Vector3(52.7956f, -1480.081f, 28.2709f),
			new Vector3(48.9854f, -1479.6248f, 28.2728f),
			new Vector3(-138.309f, -257.174f, 42.6f),
			new Vector3(-139.6279f, -254.0565f, 42.4574f)
		},
		new Vector3[4]
		{
			new Vector3(-627.9026f, -306.3939f, 34.344f),
			new Vector3(-628.0246f, -303.3065f, 34.344f),
			new Vector3(2583.988f, 462.0469f, 107.6029f),
			new Vector3(2580.507f, 464.5832f, 107.6221f)
		},
		new Vector3[4]
		{
			new Vector3(-760.229f, 5580.359f, 35.715f),
			new Vector3(-761.0624f, 5582.312f, 35.7147f),
			new Vector3(869.051f, 4277.67f, 49.818f),
			new Vector3(871.7905f, 4274.4023f, 49.7146f)
		},
		new Vector3[4]
		{
			new Vector3(1262.771f, 3545.986f, 34.156f),
			new Vector3(1262.5793f, 3543.2f, 34.0949f),
			new Vector3(3267.652f, 5193.673f, 18.647f),
			new Vector3(3267.5354f, 5195.878f, 18.5816f)
		},
		new Vector3[4]
		{
			new Vector3(2367.2483f, 2543.4507f, 45.6674f),
			new Vector3(2367.0144f, 2545.7212f, 45.6677f),
			new Vector3(-150.2777f, 4254.7314f, 43.9326f),
			new Vector3(-152.0774f, 4253.445f, 43.9326f)
		},
		new Vector3[4]
		{
			new Vector3(2663.8582f, 1647.2152f, 23.591f),
			new Vector3(2666.0159f, 1647.9441f, 23.591f),
			new Vector3(-1280.6329f, 2547.46f, 17.3591f),
			new Vector3(-1282.3707f, 2547.8757f, 17.37f)
		},
		new Vector3[4]
		{
			new Vector3(1469.5287f, 6551.8335f, 13.6859f),
			new Vector3(1467.0044f, 6553.5415f, 13.0021f),
			new Vector3(-2194.7383f, 4289.5625f, 48.1788f),
			new Vector3(-2194.9268f, 4294.4575f, 48.1778f)
		},
		new Vector3[4]
		{
			new Vector3(-1493.8678f, 4971.4272f, 62.8999f),
			new Vector3(-1493.7239f, 4973.524f, 62.8252f),
			new Vector3(-275.9652f, 2843.3767f, 52.7614f),
			new Vector3(-277.7419f, 2842.2747f, 52.9643f)
		},
		new Vector3[4]
		{
			new Vector3(1877.726f, 6408.4146f, 45.6693f),
			new Vector3(1875.782f, 6410.6694f, 45.7787f),
			new Vector3(1988.3107f, 3057.0913f, 46.2154f),
			new Vector3(1986.2222f, 3058.3677f, 46.2142f)
		},
		new Vector3[4]
		{
			new Vector3(3427.5923f, 3761.2312f, 29.6426f),
			new Vector3(3425.2102f, 3760.8047f, 29.6426f),
			new Vector3(-882.5007f, 4411.087f, 19.9037f),
			new Vector3(-883.6259f, 4412.3066f, 19.9037f)
		},
		new Vector3[4]
		{
			new Vector3(2693.03f, 3272.0945f, 54.2405f),
			new Vector3(2694.9558f, 3273.563f, 54.2405f),
			new Vector3(-1894.4509f, 1990.1135f, 141.1348f),
			new Vector3(-1894.8676f, 1992.2744f, 141.0269f)
		},
		new Vector3[4]
		{
			new Vector3(-2549.511f, 2316.6694f, 32.2158f),
			new Vector3(-2547.5632f, 2317.384f, 32.2157f),
			new Vector3(1546.0355f, 2166.3938f, 77.7272f),
			new Vector3(1545.6552f, 2168.6218f, 77.7442f)
		},
		new Vector3[3]
		{
			new Vector3(122.511f, -403.8626f, 40.2514f),
			new Vector3(122.8352f, -402.7485f, 40.2618f),
			new Vector3(123.8882f, -403.5907f, 40.2321f)
		},
		new Vector3[3]
		{
			new Vector3(-115.5588f, -1049.1141f, 26.2735f),
			new Vector3(-114.5336f, -1049.1818f, 26.2736f),
			new Vector3(-115.1324f, -1050.1823f, 26.2736f)
		},
		new Vector3[3]
		{
			new Vector3(1138.8745f, 2208.523f, 47.8392f),
			new Vector3(1140.0421f, 2208.7107f, 47.8138f),
			new Vector3(1139.4933f, 2209.8005f, 47.8564f)
		},
		new Vector3[3]
		{
			new Vector3(2768.7893f, 1408.7017f, 23.5584f),
			new Vector3(2768.405f, 1407.3022f, 23.557f),
			new Vector3(2769.8755f, 1408.0818f, 23.4569f)
		},
		new Vector3[3]
		{
			new Vector3(588.9854f, 2907.2896f, 38.9311f),
			new Vector3(587.764f, 2908.0596f, 38.984f),
			new Vector3(588.8641f, 2908.7388f, 39.0047f)
		},
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[0],
		new Vector3[16]
		{
			new Vector3(-556.357f, 290.0981f, 81.1763f),
			new Vector3(-553.958f, 286.753f, 81.176f),
			new Vector3(-554.596f, 287.779f, 81.176f),
			new Vector3(-571.696f, 289.116f, 78.177f),
			new Vector3(-575.702f, 287.487f, 78.177f),
			new Vector3(-564.3809f, 290.6519f, 84.3764f),
			new Vector3(-559.0345f, 286.976f, 84.3764f),
			new Vector3(-560.352f, 284.717f, 84.376f),
			new Vector3(-560.747f, 285.985f, 84.376f),
			new Vector3(-557.0615f, 287.471f, 81.1763f),
			new Vector3(-554.796f, 282.944f, 81.176f),
			new Vector3(-554.748f, 281.804f, 81.176f),
			new Vector3(-561.814f, 288.184f, 81.177f),
			new Vector3(-575.763f, 288.792f, 78.177f),
			new Vector3(-561.92f, 281.7512f, 84.6764f),
			new Vector3(-563.477f, 286.831f, 84.376f)
		},
		new Vector3[8]
		{
			new Vector3(-1171.9191f, -2042.6718f, 12.9125f),
			new Vector3(-1172.9933f, -2041.8286f, 12.8701f),
			new Vector3(-1167.701f, -2056.3796f, 13.2615f),
			new Vector3(-1167.3147f, -2058.1348f, 13.2319f),
			new Vector3(-1164.931f, -2052.323f, 13.221f),
			new Vector3(-1175.6525f, -2052.2915f, 13.0852f),
			new Vector3(-1175.2645f, -2053.7021f, 13.1304f),
			new Vector3(-1176.6486f, -2057.081f, 13.171f)
		},
		new Vector3[8]
		{
			new Vector3(1440.448f, -2294.4116f, 65.9201f),
			new Vector3(1440.9396f, -2295.857f, 65.9362f),
			new Vector3(1438.0564f, -2280.3396f, 65.5469f),
			new Vector3(1436.222f, -2280.2466f, 65.5056f),
			new Vector3(1442.895f, -2289.436f, 65.891f),
			new Vector3(1428.8856f, -2288.0056f, 65.7408f),
			new Vector3(1441.9393f, -2286.1062f, 65.7996f),
			new Vector3(1436.6113f, -2289.0513f, 65.7644f)
		},
		new Vector3[8]
		{
			new Vector3(2941.746f, 2782.836f, 38.598f),
			new Vector3(2941.007f, 2783.663f, 38.657f),
			new Vector3(2950.76f, 2782.689f, 39.282f),
			new Vector3(2943.992f, 2777.432f, 38.255f),
			new Vector3(2959.039f, 2788.094f, 39.776f),
			new Vector3(2957.401f, 2787.937f, 40.116f),
			new Vector3(2955.751f, 2780.115f, 39.567f),
			new Vector3(2946.387f, 2786.273f, 39.192f)
		},
		new Vector3[8]
		{
			new Vector3(3688.924f, 4562.783f, 24.188f),
			new Vector3(3693.908f, 4554.682f, 24.38f),
			new Vector3(3692.726f, 4555.004f, 24.355f),
			new Vector3(3698.433f, 4550.899f, 24.243f),
			new Vector3(3693.553f, 4570.021f, 24.128f),
			new Vector3(3694.23f, 4569.421f, 24.139f),
			new Vector3(3684.385f, 4557.763f, 24.087f),
			new Vector3(3689.067f, 4558.266f, 24.095f)
		}
	};
}
