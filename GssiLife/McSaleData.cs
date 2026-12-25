using System;
using GTA.Math;

namespace GssiLife;

internal static class McSaleData
{
	internal static readonly Vector3[][] ConvoyDrops = new Vector3[2][]
	{
		new Vector3[10]
		{
			new Vector3(1216.8092f, 2390.0403f, 64.5991f),
			new Vector3(2825.7395f, 1672.7787f, 23.6868f),
			new Vector3(1558.718f, 3795.3289f, 33.1075f),
			new Vector3(-2173.835f, 4271.7466f, 47.9632f),
			new Vector3(-2025.1311f, 3386.134f, 30.1418f),
			new Vector3(2734.5361f, 2781.9553f, 34.9415f),
			new Vector3(1217.9451f, 1842.5464f, 78.017f),
			new Vector3(1424.351f, 4379.4834f, 43.1031f),
			new Vector3(1578.1517f, 2200.2834f, 78.118f),
			new Vector3(2385.328f, 3149.508f, 46.1485f)
		},
		new Vector3[10]
		{
			new Vector3(1250.3112f, -1912.972f, 37.5002f),
			new Vector3(-642.7444f, -1726.9796f, 23.4018f),
			new Vector3(-859.8107f, -2411.807f, 12.9444f),
			new Vector3(-1180.4185f, -742.4754f, 18.931f),
			new Vector3(-420.3352f, -328.6894f, 32.1081f),
			new Vector3(178.907f, -1481.6245f, 28.1418f),
			new Vector3(387.9558f, 61.9439f, 96.9779f),
			new Vector3(1374.4055f, -761.5962f, 66.2718f),
			new Vector3(2555.3665f, 406.5885f, 107.455f),
			new Vector3(-3181.745f, 1096.728f, 19.8407f)
		}
	};

	internal static readonly Vector3[][] DodoDrops = new Vector3[2][]
	{
		new Vector3[15]
		{
			new Vector3(2428.5369f, 6901.1113f, 0.7501f),
			new Vector3(3288.9465f, 6714.458f, 0.5623f),
			new Vector3(4061.4756f, 4959.7373f, 0.5624f),
			new Vector3(4255.996f, 2967.701f, 1.3125f),
			new Vector3(-2899.0144f, 2519.6553f, 0.5625f),
			new Vector3(-2567.543f, 5183.713f, -0.1875f),
			new Vector3(-1897.2671f, 5848.3604f, 0.5625f),
			new Vector3(4.7105f, 7951.5894f, -0.1875f),
			new Vector3(825.3421f, 3897.0867f, 29.8125f),
			new Vector3(3401.5056f, 1606.7958f, 0.75f),
			new Vector3(-3719.2546f, 3505.4346f, 0.375f),
			new Vector3(-1259.5303f, 7343.1294f, 0f),
			new Vector3(1213.939f, 7390.842f, -1.125f),
			new Vector3(4440.604f, 6104.9165f, 2.25f),
			new Vector3(2044.8656f, 4256.562f, 30.1875f)
		},
		new Vector3[15]
		{
			new Vector3(3462.1099f, 888.5763f, -0.1875f),
			new Vector3(3842.8674f, -171.3662f, -0.375f),
			new Vector3(1485.5343f, -3655.866f, 0.5625f),
			new Vector3(409.4799f, -3597.1577f, 0.75f),
			new Vector3(-2471.5474f, -1730.5311f, 0.5625f),
			new Vector3(-2373.4517f, -3071.0657f, 0.1875f),
			new Vector3(-1920.7579f, -3517.6746f, -0.75f),
			new Vector3(3055.3718f, -2303.6255f, 1.6875f),
			new Vector3(-3749.4827f, 988.1151f, 0.5625f),
			new Vector3(1970.9617f, 179.8923f, 160.339f),
			new Vector3(-194.8751f, -3019.768f, 0f),
			new Vector3(-3413.7444f, 536.8126f, 0f),
			new Vector3(-2713.8494f, -922.2804f, 0f),
			new Vector3(4061.4019f, -1351.1227f, 0.1875f),
			new Vector3(2745.643f, -3239.9736f, 0f)
		}
	};

	internal static readonly Vector3[][] TrashDrops = new Vector3[2][]
	{
		new Vector3[40]
		{
			new Vector3(1946.553f, 3848.936f, 31.173f),
			new Vector3(1841.0621f, 3895.4836f, 32.2833f),
			new Vector3(1560.2172f, 3800.1453f, 33.2544f),
			new Vector3(1588.55f, 2900.709f, 56.058f),
			new Vector3(1409.9146f, 2167.9956f, 96.5534f),
			new Vector3(1309.2335f, 1110.1659f, 104.6029f),
			new Vector3(-1138.1389f, 2676.5068f, 17.0939f),
			new Vector3(-255.5927f, 2185.608f, 129.4257f),
			new Vector3(163.042f, 2232.03f, 89.145f),
			new Vector3(215.6581f, 3040.2183f, 41.2306f),
			new Vector3(518.198f, 3081.815f, 39.56f),
			new Vector3(1026.5967f, 2654.7815f, 38.5511f),
			new Vector3(470.1515f, 2613.4294f, 42.1769f),
			new Vector3(2166.7666f, 3359.9106f, 44.514f),
			new Vector3(1764.448f, 3309.9673f, 40.1595f),
			new Vector3(650.7023f, 3502.2173f, 33.1276f),
			new Vector3(807.696f, 2180.311f, 51.2812f),
			new Vector3(1529.466f, 1724.381f, 109.119f),
			new Vector3(1412.718f, 3614.222f, 33.912f),
			new Vector3(-39.492f, 2857.8f, 58.224f),
			new Vector3(2727.714f, 4291.594f, 47.3187f),
			new Vector3(2523.709f, 4213.176f, 38.934f),
			new Vector3(1963.6824f, 4638.882f, 39.7992f),
			new Vector3(1681.745f, 4680.968f, 42.0554f),
			new Vector3(1709.24f, 4713.9995f, 41.3369f),
			new Vector3(1687.665f, 4971.679f, 41.773f),
			new Vector3(1905.494f, 4924.755f, 47.902f),
			new Vector3(1600.1311f, 6447.8086f, 24.268f),
			new Vector3(1074.053f, 6507.302f, 19.959f),
			new Vector3(406.933f, 6641.465f, 27.304f),
			new Vector3(-11.297f, 6613.899f, 30.393f),
			new Vector3(-157.479f, 6450.529f, 30.441f),
			new Vector3(-110.5607f, 6251.0977f, 30.2798f),
			new Vector3(-425.5597f, 6208.7197f, 29.9159f),
			new Vector3(-773.2371f, 5531.055f, 32.4779f),
			new Vector3(-841.17f, 5406.444f, 33.615f),
			new Vector3(2237.8005f, 5161.4385f, 58.2713f),
			new Vector3(1421.668f, 4368.633f, 43.304f),
			new Vector3(763.354f, 4176.299f, 39.58f),
			new Vector3(2540.658f, 4677.303f, 32.779f)
		},
		new Vector3[40]
		{
			new Vector3(467.219f, -1540.298f, 28.293f),
			new Vector3(-1311.157f, -598.695f, 27.296f),
			new Vector3(-1021.5643f, -1127.7118f, 1.1025f),
			new Vector3(-634.427f, -1223.875f, 11.136f),
			new Vector3(-599.348f, 175.415f, 64.207f),
			new Vector3(-705.872f, -302.134f, 35.751f),
			new Vector3(3.266f, -1824.835f, 24.368f),
			new Vector3(-356.377f, 81.446f, 62.787f),
			new Vector3(455.4892f, -725.7125f, 26.3591f),
			new Vector3(-1306.9952f, -168.6501f, 43.0315f),
			new Vector3(-22.5962f, 215.1706f, 105.5648f),
			new Vector3(971.0678f, -633.0916f, 56.4665f),
			new Vector3(1397.1593f, -1535.6527f, 56.7074f),
			new Vector3(852.9148f, -2307.1426f, 29.3404f),
			new Vector3(475.8266f, -1062.6473f, 28.2115f),
			new Vector3(-1966.0613f, -500.5934f, 10.826f),
			new Vector3(-307.141f, -275.295f, 30.389f),
			new Vector3(315.878f, -181.709f, 56.382f),
			new Vector3(-246.67f, -774.785f, 31.459f),
			new Vector3(-109.298f, -1458.554f, 32.464f),
			new Vector3(-1017.3215f, 504.8095f, 78.4535f),
			new Vector3(-1630.454f, 81.513f, 61.2486f),
			new Vector3(-1514.6327f, -413.2709f, 34.597f),
			new Vector3(-1428.5638f, -649.4637f, 27.6734f),
			new Vector3(-663.382f, -967.998f, 20.1988f),
			new Vector3(-572.2941f, -858.0829f, 25.2536f),
			new Vector3(-82.0467f, -1315.4186f, 28.2145f),
			new Vector3(488.1603f, -1278.8959f, 28.4124f),
			new Vector3(1268.7533f, -1583.3154f, 51.6875f),
			new Vector3(159.3053f, -1816.8137f, 27.2342f),
			new Vector3(953.2253f, -1719.2828f, 29.6613f),
			new Vector3(-759.6809f, 365.0873f, 86.8667f),
			new Vector3(1244.3738f, -346.5426f, 68.0822f),
			new Vector3(414.6804f, -2067.89f, 20.4995f),
			new Vector3(-313.8132f, -1537.8275f, 26.6973f),
			new Vector3(-1263.3208f, -1373.7311f, 3.1453f),
			new Vector3(-3049.436f, 173.3395f, 10.6054f),
			new Vector3(1384.9103f, -2044.3638f, 50.9985f),
			new Vector3(-154.4409f, 987.5869f, 233.9823f),
			new Vector3(149.4402f, -2400.073f, 5.0003f)
		}
	};

	internal static readonly Vector3[][] ProvenDrops = new Vector3[2][]
	{
		new Vector3[10]
		{
			new Vector3(2357.599f, 2530.1025f, 45.6678f),
			new Vector3(2373.4316f, 2572.6497f, 45.6677f),
			new Vector3(2184.7021f, 3511.6787f, 44.4123f),
			new Vector3(2170.231f, 3504.0679f, 44.5259f),
			new Vector3(860.169f, 2849.632f, 56.4467f),
			new Vector3(870.8168f, 2867.49f, 55.8524f),
			new Vector3(413.1571f, 2985.3958f, 39.6084f),
			new Vector3(393.024f, 2990.3835f, 39.7003f),
			new Vector3(-492.9596f, 6266.1855f, 11.1948f),
			new Vector3(-447.8156f, 6350.2437f, 11.6295f)
		},
		new Vector3[10]
		{
			new Vector3(-1178.0414f, -1576.6422f, 3.3286f),
			new Vector3(-1136.833f, -352.7127f, 36.6737f),
			new Vector3(-1139.6503f, -320.505f, 36.6735f),
			new Vector3(-18.236f, -216.3413f, 45.1815f),
			new Vector3(32.7873f, -211.881f, 51.8573f),
			new Vector3(-1290.9268f, -276.2561f, 37.8304f),
			new Vector3(-1223.5345f, -1320.9851f, 3.3066f),
			new Vector3(-1204.8127f, -1333.1809f, 3.8196f),
			new Vector3(-1119.2269f, -1606.9021f, 3.3277f),
			new Vector3(-121.8735f, -364.7843f, 35.3104f)
		}
	};

	internal static readonly Vector3[][] BensonDrops = new Vector3[2][]
	{
		new Vector3[15]
		{
			new Vector3(-638.0535f, 6068.0176f, 7.2136f),
			new Vector3(1590.2454f, 3900.8206f, 31.0911f),
			new Vector3(1776.0797f, 4598.296f, 36.7055f),
			new Vector3(1647.6282f, 3643.3232f, 33.988f),
			new Vector3(879.3905f, 2339.7302f, 50.6724f),
			new Vector3(2685.232f, 2801.4717f, 39.2155f),
			new Vector3(-468.9186f, 2971.3684f, 25.0515f),
			new Vector3(1407.4281f, 2589.3745f, 35.8217f),
			new Vector3(2680.0085f, 3923.7158f, 42.1682f),
			new Vector3(1867.4082f, 6407.559f, 45.5299f),
			new Vector3(-2328.7522f, 4270.8237f, 27.5226f),
			new Vector3(2456.0837f, 1544.4867f, 34.0485f),
			new Vector3(2788.2703f, 1408.8013f, 23.4383f),
			new Vector3(-3185.0815f, 1093.1023f, 19.8556f),
			new Vector3(146.1344f, 2280.448f, 93.797f)
		},
		new Vector3[15]
		{
			new Vector3(-614.9329f, -2296.9407f, 12.8282f),
			new Vector3(-1189.0726f, -2789.5813f, 12.9444f),
			new Vector3(271.6261f, -3159.5286f, 4.7903f),
			new Vector3(548.4889f, -2616.2634f, 4.704f),
			new Vector3(1251.333f, -1125.0045f, 37.4375f),
			new Vector3(1072.5715f, -2444.2214f, 28.2642f),
			new Vector3(-208.6263f, -1091.3898f, 20.6892f),
			new Vector3(108.6183f, -445.3468f, 40.1308f),
			new Vector3(2550.5525f, 442.1817f, 107.4511f),
			new Vector3(-457.7061f, -969.7913f, 22.5454f),
			new Vector3(76.9457f, -1631.0955f, 28.3918f),
			new Vector3(-291.7224f, -1000.2001f, 29.3598f),
			new Vector3(252.3284f, 378.7073f, 104.5296f),
			new Vector3(29.3364f, -1247.9761f, 28.481f),
			new Vector3(-457.6662f, 374.5519f, 103.7792f)
		}
	};

	internal static readonly Vector3[][][] BorderDrops = new Vector3[2][][]
	{
		new Vector3[5][]
		{
			new Vector3[5]
			{
				new Vector3(808.2712f, 4046.062f, 30.1889f),
				new Vector3(-447.0919f, 4439.1094f, 30.0048f),
				new Vector3(-1598.3081f, 4390.777f, -0.008f),
				new Vector3(-2514.802f, 4179.379f, -0.048f),
				new Vector3(-3341.2449f, 3490.262f, 0.0191f)
			},
			new Vector3[5]
			{
				new Vector3(-2121.9883f, 5038.509f, 0.5625f),
				new Vector3(-1739.6345f, 5151.1885f, 0.3751f),
				new Vector3(-1509.4686f, 5725.4653f, 0.1875f),
				new Vector3(-960.0118f, 6100.051f, -0.1875f),
				new Vector3(-425.1715f, 6702.211f, 0f)
			},
			new Vector3[5]
			{
				new Vector3(606.3173f, 7342.8506f, -0.1875f),
				new Vector3(-169.2163f, 7762.534f, 1.125f),
				new Vector3(-417.715f, 7142.0864f, 0.1875f),
				new Vector3(-716.0834f, 6112.288f, -0.1875f),
				new Vector3(-832.1136f, 7014.8564f, 0f)
			},
			new Vector3[5]
			{
				new Vector3(3967.2598f, 4029.9158f, 0f),
				new Vector3(4342.264f, 3667.8804f, -0.1875f),
				new Vector3(3665.222f, 3008.768f, -0.1875f),
				new Vector3(3709.6162f, 2254.4443f, 0.1875f),
				new Vector3(3627.1978f, 1661.066f, -0.1875f)
			},
			new Vector3[5]
			{
				new Vector3(11053f / (float)Math.E, 5057.3447f, 0f),
				new Vector3(3464.7134f, 6143.588f, 0f),
				new Vector3(3084.7764f, 7029.6875f, -0.1875f),
				new Vector3(2188.7356f, 7499.77f, 0.2849f),
				new Vector3(1631.862f, 6822.671f, 0f)
			}
		},
		new Vector3[5][]
		{
			new Vector3[5]
			{
				new Vector3(3572.3052f, -511.0375f, -0.1875f),
				new Vector3(2941.0337f, 175.8028f, 0f),
				new Vector3(2944.3357f, 798.1301f, 0.1874f),
				new Vector3(3232.8027f, 1592.632f, 0.5625f),
				new Vector3(3120.3257f, 2173.747f, 0.3476f)
			},
			new Vector3[5]
			{
				new Vector3(2990.7686f, -1106.8007f, 0.1875f),
				new Vector3(3297.6428f, -1959.0717f, 0f),
				new Vector3(2504.6545f, -2305.0417f, 1.3125f),
				new Vector3(1742.4065f, -2807.717f, -0.375f),
				new Vector3(824.868f, -2654.722f, 0.375f)
			},
			new Vector3[5]
			{
				new Vector3(1347.839f, -3066.1494f, -0.5625f),
				new Vector3(675.9639f, -3253.6257f, 0f),
				new Vector3(251.1761f, -3645.4863f, -0.5625f),
				new Vector3(-220.8856f, -2769.2131f, -0.5625f),
				new Vector3(-540.3663f, -2587.3726f, 0.1875f)
			},
			new Vector3[5]
			{
				new Vector3(-1727.4579f, -1781.4122f, -0.1875f),
				new Vector3(-2155.4941f, -938.1028f, 0f),
				new Vector3(-3068f, -484.3531f, 0f),
				new Vector3(-3755.9397f, 404.5808f, 0.9375f),
				new Vector3(-3355.5723f, 1176.286f, 0.5625f)
			},
			new Vector3[5]
			{
				new Vector3(-3107.4763f, 1547.7842f, -0.375f),
				new Vector3(-2527.2893f, 2562.0237f, -0.1875f),
				new Vector3(-3180.5046f, 3368.533f, 0f),
				new Vector3(-2528.755f, 4265.9336f, -0.3749f),
				new Vector3(-2108.5166f, 5217.1235f, 0.375f)
			}
		}
	};

	internal static readonly Vector3[][][] BoatSpawn = new Vector3[2][][]
	{
		new Vector3[5][]
		{
			new Vector3[3]
			{
				new Vector3(1669.8384f, 4463.1235f, 30.2346f),
				new Vector3(1639.4177f, 4463.4346f, 30.2346f),
				new Vector3(1689.9756f, 4447.0337f, 30.2346f)
			},
			new Vector3[3]
			{
				new Vector3(-2474.6245f, 4298.621f, -0.5996f),
				new Vector3(-2466.8176f, 4320.2007f, 0.7852f),
				new Vector3(-2482.8577f, 4284.5923f, 0.7852f)
			},
			new Vector3[3]
			{
				new Vector3(210.034f, 7105.6245f, 0.8233f),
				new Vector3(222.346f, 7102.231f, 0.8233f),
				new Vector3(192.3831f, 7113.8994f, 0.7619f)
			},
			new Vector3[3]
			{
				new Vector3(3875.1858f, 4438.681f, 0f),
				new Vector3(3890.5002f, 4431.8433f, 0.2249f),
				new Vector3(3874.457f, 4451.473f, 0.3764f)
			},
			new Vector3[3]
			{
				new Vector3(3383.3645f, 5199.885f, 0.334f),
				new Vector3(3392.5571f, 5191.6997f, 0.334f),
				new Vector3(3374.513f, 5207.5205f, 0.334f)
			}
		},
		new Vector3[5][]
		{
			new Vector3[3]
			{
				new Vector3(2861.4062f, -589.7202f, 0.0375f),
				new Vector3(2854.2185f, -571.7832f, -0.0609f),
				new Vector3(2866.6196f, -606.0164f, -0.1215f)
			},
			new Vector3[3]
			{
				new Vector3(2861.6638f, -772.0405f, 0.4f),
				new Vector3(2864.028f, -797.7262f, 0.4f),
				new Vector3(2852.859f, -761.8168f, 0.4937f)
			},
			new Vector3[3]
			{
				new Vector3(1153.1974f, -2707.234f, 0.2712f),
				new Vector3(1152.6727f, -2722.8694f, 0.2712f),
				new Vector3(1146.2687f, -2696.7698f, 0.3314f)
			},
			new Vector3[3]
			{
				new Vector3(-823.7054f, -1421.909f, 0.3542f),
				new Vector3(-814.55f, -1428.7703f, 0.3542f),
				new Vector3(-820.3769f, -1412.6f, 0.3492f)
			},
			new Vector3[3]
			{
				new Vector3(-3142.3296f, 603.1377f, -0.1875f),
				new Vector3(-3145.5972f, 590.7033f, 0f),
				new Vector3(-3140.239f, 596.7289f, 0.3751f)
			}
		}
	};

	internal static readonly Vector3[][] DodoSpawn = new Vector3[2][]
	{
		new Vector3[3]
		{
			new Vector3(2110.3616f, 4605.95f, 32.5004f),
			new Vector3(2098.7617f, 4580.9136f, 31.7869f),
			new Vector3(2067.8223f, 4568.9736f, 32.3914f)
		},
		new Vector3[3]
		{
			new Vector3(-2167.467f, -464.1693f, 1.2103f),
			new Vector3(-2140.7605f, -497.2295f, 1.142f),
			new Vector3(-2117.4033f, -518.1268f, 1.1092f)
		}
	};

	internal static readonly Vector3[][] StingDrops = new Vector3[2][]
	{
		new Vector3[5]
		{
			new Vector3(307.7284f, 2890.2678f, 42.4904f),
			new Vector3(2350.7183f, 3035.8467f, 47.1521f),
			new Vector3(283.8634f, 6782.829f, 14.6962f),
			new Vector3(2697.2566f, 4312.563f, 44.852f),
			new Vector3(1694.1171f, 6427.7227f, 31.6272f)
		},
		new Vector3[5]
		{
			new Vector3(1128.3625f, -644.7004f, 55.7914f),
			new Vector3(-815.2786f, 48.4003f, 47.6111f),
			new Vector3(-96.7229f, -419.5907f, 35.3127f),
			new Vector3(-1315.4597f, -767.4545f, 19.1859f),
			new Vector3(-425.1262f, 1124.9425f, 324.8532f)
		}
	};

	internal static readonly Vector3[][] StingBackup = new Vector3[2][]
	{
		new Vector3[3]
		{
			new Vector3(436.6976f, 3549.6567f, 32.2386f),
			new Vector3(-105.0853f, 2796.5205f, 52.3561f),
			new Vector3(2644.6733f, 4252.4087f, 43.7828f)
		},
		new Vector3[3]
		{
			new Vector3(-55.6317f, -2237.4856f, 6.8116f),
			new Vector3(793.4781f, -1598.91f, 30.2601f),
			new Vector3(-826.1995f, -1263.9568f, 4.0004f)
		}
	};
}
