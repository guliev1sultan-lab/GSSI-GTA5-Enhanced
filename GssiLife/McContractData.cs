using GTA.Math;

namespace GssiLife;

internal static class McContractData
{
	internal static readonly Vector3[][] GunrunningCases = new Vector3[3][]
	{
		new Vector3[7]
		{
			new Vector3(1920.8f, 4716.3f, 41.86f),
			new Vector3(1922.4f, 4714.8f, 41.86f),
			new Vector3(1926.2f, 4717.4f, 41.86f),
			new Vector3(1925.1f, 4715.3f, 41.86f),
			new Vector3(1938.0936f, 4719.661f, 40.1198f),
			new Vector3(1918.8837f, 4710.767f, 40.1939f),
			new Vector3(1935.9f, 4717.767f, 40.1939f)
		},
		new Vector3[8]
		{
			new Vector3(-1554.8f, -2312.8f, 6.4f),
			new Vector3(-1552.1f, -2311.6f, 6.3f),
			new Vector3(-1552.8f, -2308.9f, 6.4f),
			new Vector3(-1550.8f, -2307.3f, 6.04f),
			new Vector3(-1544.3f, -2299.4f, 4.8445f),
			new Vector3(-1553.495f, -2311.548f, 4.8528f),
			new Vector3(-1552.8114f, -2309.9954f, 4.833f),
			new Vector3(-1551.6385f, -2308.4106f, 4.8014f)
		},
		new Vector3[8]
		{
			new Vector3(-2295.3f, 2416.7f, 0.5161f),
			new Vector3(-2291.1514f, 2413.2f, 0.5f),
			new Vector3(-2298.121f, 2409.7466f, 0.4218f),
			new Vector3(-2287.3f, 2424.3647f, 0.6f),
			new Vector3(-2296.3523f, 2412.07f, 0.4668f),
			new Vector3(-2290.2097f, 2417.7446f, 0.4179f),
			new Vector3(-2291.6055f, 2416.436f, 0.4161f),
			new Vector3(-2291.7134f, 2417.4985f, 0.4253f)
		}
	};

	internal static readonly Vector3[][] GunrunningGuards = new Vector3[3][]
	{
		new Vector3[9]
		{
			new Vector3(1942.575f, 4717.376f, 40.705f),
			new Vector3(1939.521f, 4722.115f, 40.337f),
			new Vector3(1946.603f, 4728.92f, 40.109f),
			new Vector3(1940.971f, 4719.395f, 40.102f),
			new Vector3(1938.671f, 4719.962f, 40.145f),
			new Vector3(1935.15f, 4714.871f, 40.096f),
			new Vector3(1936.372f, 4715.852f, 40.08f),
			new Vector3(1940.728f, 4720.163f, 40.119f),
			new Vector3(1916.04f, 4711.155f, 40.196f)
		},
		new Vector3[9]
		{
			new Vector3(-1537.8086f, -2293.9526f, 4.7897f),
			new Vector3(-1545.5709f, -2298.212f, 4.6182f),
			new Vector3(-1543.0803f, -2297.9673f, 4.675f),
			new Vector3(-1543.72f, -2295.096f, 5.359f),
			new Vector3(-1544.9048f, -2305.6006f, 4.733f),
			new Vector3(-1545.7819f, -2300.524f, 4.737f),
			new Vector3(-1546.3445f, -2299.6443f, 4.6737f),
			new Vector3(-1549.7654f, -2300.8835f, 4.6733f),
			new Vector3(-1542.369f, -2291.407f, 5.171f)
		},
		new Vector3[9]
		{
			new Vector3(-2315.3503f, 2412.8154f, 0.4158f),
			new Vector3(-2301.2551f, 2412.2625f, 0.416f),
			new Vector3(-2287.293f, 2424.218f, 0.473f),
			new Vector3(-2298.4185f, 2412.6277f, 0.416f),
			new Vector3(-2292.655f, 2413.599f, 0.416f),
			new Vector3(-2294.6382f, 2417.6377f, 0.4847f),
			new Vector3(-2302.1072f, 2410.1436f, 0.4161f),
			new Vector3(-2299.611f, 2412.074f, 0.416f),
			new Vector3(-2292.895f, 2412.108f, 0.4179f)
		}
	};

	internal static readonly Vector3[][] GunrunningVehicles = new Vector3[3][]
	{
		new Vector3[5]
		{
			new Vector3(1920.4833f, 4715.372f, 40.1972f),
			new Vector3(1945.0043f, 4729.088f, 40.1182f),
			new Vector3(1943.721f, 4722.0166f, 40.0604f),
			new Vector3(1941.946f, 4717.496f, 40.06f),
			new Vector3(1939.56f, 4722.241f, 40.08f)
		},
		new Vector3[5]
		{
			new Vector3(-1554.2682f, -2313.7f, 4.8741f),
			new Vector3(-1538.4891f, -2291.916f, 4.7273f),
			new Vector3(-1542.6539f, -2292.0354f, 4.5426f),
			new Vector3(-1545.0325f, -2293.4167f, 4.454f),
			new Vector3(-1546.0325f, -2294.4167f, 4.454f)
		},
		new Vector3[5]
		{
			new Vector3(-2290.047f, 2418.781f, 0.423f),
			new Vector3(-2317.1172f, 2411.0647f, 0.4155f),
			new Vector3(-1542.6539f, -2292.0354f, 4.5426f),
			new Vector3(-1545.0325f, -2293.4167f, 4.454f),
			new Vector3(-1546.0325f, -2294.4167f, 4.454f)
		}
	};

	internal static readonly Vector3[] GunrunningDrop = new Vector3[3]
	{
		new Vector3(-564.1616f, 302.2307f, 82.1587f),
		new Vector3(1257.7073f, 2729.1323f, 37.4998f),
		new Vector3(772.7288f, -3169.736f, 4.9005f)
	};

	internal static readonly Vector3[][] TorchedMunitions = new Vector3[3][]
	{
		new Vector3[14]
		{
			new Vector3(497.315f, -542.709f, 23.751f),
			new Vector3(493.425f, -573.23f, 23.578f),
			new Vector3(504.663f, -551.697f, 23.751f),
			new Vector3(489.098f, -553.629f, 23.75f),
			new Vector3(486.181f, -527.706f, 23.751f),
			new Vector3(498.286f, -531.455f, 23.751f),
			new Vector3(497.87f, -518.281f, 23.761f),
			new Vector3(490.103f, -534.918f, 23.751f),
			new Vector3(506.3f, -562.039f, 23.752f),
			new Vector3(498.516f, -559.359f, 23.752f),
			new Vector3(493.7022f, -545.3748f, 23.7538f),
			new Vector3(496.4471f, -569.6809f, 23.667f),
			new Vector3(488.2099f, -533.2653f, 23.8757f),
			new Vector3(504.5942f, -561.7835f, 23.877f)
		},
		new Vector3[14]
		{
			new Vector3(139.704f, -239.695f, 50.529f),
			new Vector3(135.134f, -242.588f, 50.54f),
			new Vector3(151.844f, -250.996f, 50.415f),
			new Vector3(149.735f, -243.106f, 50.461f),
			new Vector3(100.73f, -241.543f, 50.399f),
			new Vector3(114.701f, -237.73f, 52.361f),
			new Vector3(125.885f, -242.789f, 52.361f),
			new Vector3(119.814f, -247.089f, 50.399f),
			new Vector3(139.422f, -249.531f, 50.438f),
			new Vector3(130.972f, -253.697f, 50.399f),
			new Vector3(133.025f, -253.921f, 50.402f),
			new Vector3(134.067f, -247.462f, 50.458f),
			new Vector3(147.1269f, -249.7601f, 50.5735f),
			new Vector3(124.4677f, -246.3967f, 50.5252f)
		},
		new Vector3[15]
		{
			new Vector3(201.796f, 2746.566f, 42.426f),
			new Vector3(188.817f, 2744.519f, 42.426f),
			new Vector3(185.386f, 2758.314f, 44.655f),
			new Vector3(175.179f, 2776.463f, 44.703f),
			new Vector3(220.716f, 2746.832f, 42.339f),
			new Vector3(200.828f, 2767.209f, 42.426f),
			new Vector3(184.503f, 2771.761f, 44.655f),
			new Vector3(207.121f, 2771.619f, 44.655f),
			new Vector3(199.554f, 2776.833f, 44.655f),
			new Vector3(224.522f, 2764.788f, 42.427f),
			new Vector3(182.36f, 2747.143f, 42.429f),
			new Vector3(200.257f, 2748.463f, 42.429f),
			new Vector3(177.258f, 2770.968f, 44.669f),
			new Vector3(191.6169f, 2747.1538f, 42.5508f),
			new Vector3(184.2191f, 2770.116f, 44.7798f)
		}
	};

	internal static readonly Vector3[][] TorchedGuards = new Vector3[3][]
	{
		new Vector3[14]
		{
			new Vector3(486.5351f, -533.5987f, 23.7512f),
			new Vector3(492.0983f, -521.6939f, 23.7551f),
			new Vector3(493.658f, -522.1191f, 23.7606f),
			new Vector3(505.8804f, -554.4047f, 23.7512f),
			new Vector3(494.1348f, -540.6574f, 23.7512f),
			new Vector3(493.3467f, -541.8639f, 23.7512f),
			new Vector3(489.384f, -552.254f, 23.7506f),
			new Vector3(502.8006f, -562.4299f, 23.7528f),
			new Vector3(496.5614f, -564.2542f, 23.6911f),
			new Vector3(496.0448f, -565.9291f, 23.6507f),
			new Vector3(501.607f, -568.8f, 23.751f),
			new Vector3(502.775f, -569.762f, 23.751f),
			new Vector3(495.039f, -573.675f, 23.607f),
			new Vector3(504.743f, -564.105f, 23.752f)
		},
		new Vector3[14]
		{
			new Vector3(146.4861f, -246.0087f, 50.4794f),
			new Vector3(148.0436f, -246.0254f, 50.4664f),
			new Vector3(117.7149f, -239.7443f, 52.361f),
			new Vector3(111.309f, -236.9868f, 54.247f),
			new Vector3(99.8069f, -241.5304f, 54.4878f),
			new Vector3(123f, -246.0031f, 50.3995f),
			new Vector3(139.2456f, -240.9275f, 50.5291f),
			new Vector3(131.4467f, -246.0616f, 50.4572f),
			new Vector3(131.8067f, -247.2425f, 50.4521f),
			new Vector3(116.7192f, -240.7742f, 52.361f),
			new Vector3(94.751f, -239.896f, 54.488f),
			new Vector3(97.681f, -241.719f, 50.399f),
			new Vector3(150.592f, -258.294f, 50.399f),
			new Vector3(149.947f, -260.218f, 50.399f)
		},
		new Vector3[14]
		{
			new Vector3(175.653f, 2773.814f, 44.703f),
			new Vector3(177.258f, 2773.598f, 44.703f),
			new Vector3(182.066f, 2779.686f, 44.656f),
			new Vector3(213.135f, 2770.858f, 44.655f),
			new Vector3(211.638f, 2771.476f, 44.655f),
			new Vector3(192.074f, 2748.944f, 42.426f),
			new Vector3(200.074f, 2752.484f, 42.426f),
			new Vector3(201.379f, 2752.186f, 42.426f),
			new Vector3(185.842f, 2755.196f, 44.655f),
			new Vector3(219.614f, 2746.756f, 42.339f),
			new Vector3(194.583f, 2735.117f, 42.426f),
			new Vector3(198.619f, 2735.702f, 42.426f),
			new Vector3(182.916f, 2752.091f, 42.426f),
			new Vector3(183.23f, 2750.26f, 42.426f)
		}
	};

	internal static readonly Vector3[] FragileVans = new Vector3[4]
	{
		new Vector3(1823.2039f, 3939.8918f, 32.3719f),
		new Vector3(-1163.0365f, 2631.37f, 14.7724f),
		new Vector3(-406.4812f, -524.3717f, 41.3123f),
		new Vector3(588.6156f, -1216.7173f, 40.4461f)
	};

	internal static readonly Vector3[][] OutriderContacts = new Vector3[2][]
	{
		new Vector3[8]
		{
			new Vector3(-330.8624f, 205.817f, 86.9194f),
			new Vector3(-329.312f, 206.19f, 86.919f),
			new Vector3(-338.414f, 210.191f, 87.569f),
			new Vector3(-343.694f, 215.896f, 86.011f),
			new Vector3(-343.533f, 214.886f, 86.191f),
			new Vector3(-344.748f, 215.26f, 86.021f),
			new Vector3(-335.06f, 207.278f, 87.57f),
			new Vector3(-328.513f, 212.478f, 86.913f)
		},
		new Vector3[8]
		{
			new Vector3(318.136f, 2625.519f, 43.462f),
			new Vector3(317.091f, 2624.849f, 43.465f),
			new Vector3(318.394f, 2624.476f, 43.467f),
			new Vector3(336.579f, 2615.574f, 43.505f),
			new Vector3(323.944f, 2618.067f, 43.493f),
			new Vector3(320.874f, 2618.277f, 43.471f),
			new Vector3(334.052f, 2632.995f, 43.455f),
			new Vector3(333.312f, 2633.76f, 43.447f)
		}
	};

	internal static readonly Vector3[][] OutriderPoints = new Vector3[2][]
	{
		new Vector3[3]
		{
			new Vector3(-318.685f, 222.7164f, 86.8655f),
			new Vector3(-320.4836f, 222.1214f, 86.8378f),
			new Vector3(53.376f, -2795.601f, -13.4135f)
		},
		new Vector3[3]
		{
			new Vector3(321.452f, 2621.148f, 43.483f),
			new Vector3(320.258f, 2622.289f, 43.477f),
			new Vector3(-1621.6534f, 5259.8286f, -3.0547f)
		}
	};

	internal static readonly Vector3[][] GunsAttackers = new Vector3[3][]
	{
		new Vector3[3]
		{
			new Vector3(-1541.3187f, -313.391f, 46.7243f),
			new Vector3(-1536.4142f, -183.7483f, 54.2558f),
			new Vector3(-1765.0156f, -517.9686f, 37.722f)
		},
		new Vector3[2]
		{
			new Vector3(1300.425f, 938.8102f, 104.9546f),
			new Vector3(1289.9706f, 1321.8572f, 105.6687f)
		},
		new Vector3[3]
		{
			new Vector3(137.8386f, -1449.2722f, 28.218f),
			new Vector3(62.7883f, -1221.7012f, 28.4973f),
			new Vector3(257.6937f, -1286.118f, 28.139f)
		}
	};

	internal static readonly Vector3[][] NineBikes = new Vector3[3][]
	{
		new Vector3[6]
		{
			new Vector3(26.122f, -636.801f, 15.088f),
			new Vector3(28.072f, -638.702f, 15.088f),
			new Vector3(18.431f, -652.515f, 15.088f),
			new Vector3(12.175f, -644.25f, 15.088f),
			new Vector3(20.774f, -654.367f, 15.088f),
			new Vector3(6.8059f, -636.003f, 15.483f)
		},
		new Vector3[5]
		{
			new Vector3(851.7f, -1358.918f, 26.254f),
			new Vector3(870.773f, -1351.208f, 25.314f),
			new Vector3(874.555f, -1348.972f, 25.314f),
			new Vector3(850.688f, -1329.3f, 26.288f),
			new Vector3(848.196f, -1340.752f, 25.03f)
		},
		new Vector3[6]
		{
			new Vector3(1355.8721f, 4383.658f, 43.3438f),
			new Vector3(1336.0562f, 4305.132f, 37.1164f),
			new Vector3(1337.3313f, 4362.3467f, 43.3659f),
			new Vector3(1368.584f, 4310.0483f, 37.0895f),
			new Vector3(1360.5797f, 4376.01f, 43.369f),
			new Vector3(1370.516f, 4316.1836f, 37.0272f)
		}
	};

	internal static readonly Vector3[][] NineGuards = new Vector3[3][]
	{
		new Vector3[15]
		{
			new Vector3(27.562f, -639.748f, 15.088f),
			new Vector3(12.019f, -631.778f, 15.088f),
			new Vector3(10.739f, -632.394f, 15.088f),
			new Vector3(24.667f, -636.224f, 15.088f),
			new Vector3(12.078f, -637.768f, 15.088f),
			new Vector3(22.074f, -647.509f, 15.088f),
			new Vector3(20.977f, -647.503f, 15.088f),
			new Vector3(35.358f, -665.881f, 15.483f),
			new Vector3(22.171f, -652.936f, 15.088f),
			new Vector3(22.774f, -653.709f, 15.088f),
			new Vector3(19.258f, -652.501f, 15.088f),
			new Vector3(11.815f, -639.748f, 15.088f),
			new Vector3(22.913f, -652.761f, 15.088f),
			new Vector3(26.321f, -639.578f, 15.088f),
			new Vector3(35.123f, -667.448f, 15.483f)
		},
		new Vector3[11]
		{
			new Vector3(868.558f, -1348.088f, 25.314f),
			new Vector3(869.22f, -1351.299f, 25.314f),
			new Vector3(863.59f, -1341.863f, 25.117f),
			new Vector3(863.197f, -1342.709f, 25.06f),
			new Vector3(860.887f, -1355.453f, 25.087f),
			new Vector3(856.02f, -1355.296f, 25.084f),
			new Vector3(857.393f, -1354.748f, 25.081f),
			new Vector3(857.43f, -1355.922f, 25.086f),
			new Vector3(855.539f, -1334.936f, 25.084f),
			new Vector3(855.329f, -1335.957f, 25.061f),
			new Vector3(866.142f, -1349.779f, 25.314f)
		},
		new Vector3[10]
		{
			new Vector3(1338.9387f, 4361.0884f, 43.3661f),
			new Vector3(1338.7648f, 4359.783f, 43.367f),
			new Vector3(1356.5535f, 4382.489f, 43.3438f),
			new Vector3(1339.8293f, 4309.648f, 37.0807f),
			new Vector3(1338.6133f, 4310.2915f, 37.0608f),
			new Vector3(1367.848f, 4317.18f, 36.892f),
			new Vector3(1366.707f, 4317.156f, 36.805f),
			new Vector3(1366.21f, 4358.599f, 43.5f),
			new Vector3(1347.422f, 4338.12f, 37.091f),
			new Vector3(1357.7676f, 4377.625f, 43.3425f)
		}
	};

	internal static readonly Vector3[][] PoundDealers = new Vector3[3][]
	{
		new Vector3[4]
		{
			new Vector3(-545.405f, -1637.013f, 18.003f),
			new Vector3(-476.965f, -1650.172f, 17.707f),
			new Vector3(-424.9507f, -1678.9569f, 18.0291f),
			new Vector3(-469.5378f, -1713.4225f, 17.6891f)
		},
		new Vector3[6]
		{
			new Vector3(3863.784f, 4467.96f, 0f),
			new Vector3(3815.184f, 4467.91f, 2.679f),
			new Vector3(3814.407f, 4462.249f, 2.996f),
			new Vector3(3821.68f, 4457.58f, 2.449f),
			new Vector3(3822.7244f, 4464.327f, 2.3147f),
			new Vector3(1498.8848f, 6620.3506f, 1.4085f)
		},
		new Vector3[3]
		{
			new Vector3(-127.799f, 6147.255f, 30.362f),
			new Vector3(-144.079f, 6132.938f, 30.369f),
			new Vector3(-142.333f, 6134.907f, 30.325f)
		}
	};

	internal static readonly Vector3[][] CrackedGuards = new Vector3[3][]
	{
		new Vector3[2]
		{
			new Vector3(77.768f, 3710.65f, 39.707f),
			new Vector3(76.194f, 3708.812f, 39.707f)
		},
		new Vector3[7]
		{
			new Vector3(37.1155f, -2688.1978f, 11.7755f),
			new Vector3(28.2388f, -2686.0886f, 11.8041f),
			new Vector3(36.008f, -2675.5774f, 11.0477f),
			new Vector3(28.3914f, -2692.2483f, 11.0138f),
			new Vector3(31.9288f, -2675.373f, 11.045f),
			new Vector3(31.8272f, -2669.092f, 11.1696f),
			new Vector3(34.3974f, -2684.456f, 11.1649f)
		},
		new Vector3[1]
		{
			new Vector3(980.1707f, -108.3921f, 73.7388f)
		}
	};

	internal static readonly Vector3[][] PowGuards = new Vector3[2][]
	{
		new Vector3[4]
		{
			new Vector3(-1063.8323f, -2687.388f, -8.4101f),
			new Vector3(-1057.789f, -2689.6523f, -8.4101f),
			new Vector3(-1059.7565f, -2694.1218f, -8.4101f),
			new Vector3(-1061.7273f, -2685.569f, -8.4101f)
		},
		new Vector3[1]
		{
			new Vector3(449.7443f, -981.2048f, 42.6917f)
		}
	};

	internal static readonly Vector3[] JailbreakBus = new Vector3[3]
	{
		new Vector3(-2084.399f, -316.9909f, 12.0233f),
		new Vector3(814.8083f, -1265.1776f, 25.3f),
		new Vector3(-457.5519f, 6024.337f, 30.3405f)
	};

	internal static readonly Vector3[] JailbreakHelis = new Vector3[3]
	{
		new Vector3(2830.2483f, -672.7087f, 0.4017f),
		new Vector3(-2471.7021f, 4234.9785f, 1.6498f),
		new Vector3(-1775.8904f, 2661.5686f, 1.9879f)
	};
}
