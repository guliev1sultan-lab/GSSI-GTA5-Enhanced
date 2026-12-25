using GTA.Math;

namespace GssiLife;

internal static class CargoSaleData
{
	internal static readonly int[] GameId = new int[22]
	{
		4, 3, 2, 1, 9, 5, 10, 7, 13, 15,
		14, 11, 21, 12, 18, 20, 6, 16, 8, 22,
		19, 17
	};

	internal static readonly Vector3[][] LandSpawn = new Vector3[22][]
	{
		new Vector3[3]
		{
			new Vector3(257.9049f, -1957.5347f, 22.0042f),
			new Vector3(256.9997f, -1973.1771f, 20.8855f),
			new Vector3(241.0012f, -1996.4098f, 18.6848f)
		},
		new Vector3[3]
		{
			new Vector3(883.4796f, -1017.3135f, 31.3352f),
			new Vector3(917.6459f, -993.7324f, 35.4143f),
			new Vector3(899.5668f, -994.5377f, 33.1194f)
		},
		new Vector3[3]
		{
			new Vector3(-1078.2617f, -1239.8512f, 4.1434f),
			new Vector3(-1077.1154f, -1242.0277f, 4.2154f),
			new Vector3(-1071.3932f, -1252.4434f, 4.7051f)
		},
		new Vector3[3]
		{
			new Vector3(75.566f, -2540.649f, 5f),
			new Vector3(80.18f, -2534.817f, 5f),
			new Vector3(89.799f, -2530.9238f, 5f)
		},
		new Vector3[3]
		{
			new Vector3(282.588f, -2994.0945f, 4.6682f),
			new Vector3(262.0403f, -2999.0247f, 4.7474f),
			new Vector3(270.8913f, -2989.357f, 4.7132f)
		},
		new Vector3[3]
		{
			new Vector3(-439.4763f, 178.6946f, 74.2514f),
			new Vector3(-404.2649f, 199.9949f, 81.7681f),
			new Vector3(-447.0587f, 178.2333f, 74.2037f)
		},
		new Vector3[3]
		{
			new Vector3(1544.658f, -2177.7598f, 76.3443f),
			new Vector3(1548.647f, -2141.337f, 76.448f),
			new Vector3(1534.3113f, -2158.243f, 76.6882f)
		},
		new Vector3[3]
		{
			new Vector3(-1280.453f, -829.5875f, 16.0992f),
			new Vector3(-1271.1072f, -848.6555f, 12.0146f),
			new Vector3(-1285.7533f, -813.0154f, 16.3218f)
		},
		new Vector3[3]
		{
			new Vector3(-551.9077f, -1766.7131f, 20.7291f),
			new Vector3(-543.8981f, -1763.5194f, 20.6171f),
			new Vector3(-515.0387f, -1766.265f, 20.374f)
		},
		new Vector3[3]
		{
			new Vector3(346.8094f, 337.0167f, 104.1991f),
			new Vector3(348.4588f, 354.0681f, 104.0595f),
			new Vector3(339.818f, 313.7482f, 103.4573f)
		},
		new Vector3[3]
		{
			new Vector3(-299.124f, -1326.5293f, 30.3017f),
			new Vector3(-263.9384f, -1369.8977f, 30.3f),
			new Vector3(-263.8943f, -1385.9792f, 30.3057f)
		},
		new Vector3[3]
		{
			new Vector3(-338.8323f, -2704.0728f, 5.028f),
			new Vector3(-330.3534f, -2695.2747f, 5.0115f),
			new Vector3(-321.6567f, -2686.351f, 5.0111f)
		},
		new Vector3[3]
		{
			new Vector3(557.2414f, -1960.6893f, 23.8062f),
			new Vector3(536.7711f, -1974.1625f, 23.8071f),
			new Vector3(538.3644f, -1984.8577f, 23.751f)
		},
		new Vector3[3]
		{
			new Vector3(517.5385f, -645.653f, 23.7512f),
			new Vector3(518.8716f, -629.5131f, 23.7529f),
			new Vector3(503.5738f, -624.4263f, 23.8131f)
		},
		new Vector3[3]
		{
			new Vector3(1049.0791f, -2171.6245f, 30.6872f),
			new Vector3(1095.8883f, -2175.6707f, 30.3221f),
			new Vector3(1096.3728f, -2168.761f, 30.2795f)
		},
		new Vector3[3]
		{
			new Vector3(-264.0942f, 188.8373f, 84.1883f),
			new Vector3(-248.7708f, 180.1573f, 76.8737f),
			new Vector3(-233.9646f, 210.537f, 84.1244f)
		},
		new Vector3[3]
		{
			new Vector3(-1100.7379f, -2038.4714f, 12.2665f),
			new Vector3(-1090.5939f, -2049.7307f, 12.271f),
			new Vector3(-1062.5372f, -2009.4802f, 12.1616f)
		},
		new Vector3[3]
		{
			new Vector3(900.0145f, -1572.7136f, 29.8542f),
			new Vector3(927.0326f, -1579.5712f, 29.4263f),
			new Vector3(922.7253f, -1538.2245f, 29.8691f)
		},
		new Vector3[3]
		{
			new Vector3(-869.777f, -2705.1458f, 12.9452f),
			new Vector3(-892.0394f, -2739.9224f, 12.8285f),
			new Vector3(-887.17f, -2742.6404f, 12.8285f)
		},
		new Vector3[3]
		{
			new Vector3(101.8777f, -2230.1423f, 5.0333f),
			new Vector3(115.9594f, -2230.1365f, 5.0333f),
			new Vector3(131.7841f, -2230.2332f, 5.0333f)
		},
		new Vector3[3]
		{
			new Vector3(981.4014f, -2510.991f, 27.302f),
			new Vector3(979.4924f, -2527.6545f, 27.302f),
			new Vector3(1024.333f, -2504.33f, 27.3434f)
		},
		new Vector3[3]
		{
			new Vector3(786.6585f, -900.3587f, 24.0527f),
			new Vector3(754.1151f, -872.9401f, 24.0701f),
			new Vector3(753.661f, -861.8409f, 24.2223f)
		}
	};

	internal static readonly float[][] LandHeading = new float[22][]
	{
		new float[3] { 48f, 324.2342f, 325.1249f },
		new float[3] { 0.3993f, 92.9994f, 92.9994f },
		new float[3] { 299.4024f, 298.7994f, 302.7997f },
		new float[3] { 208.6f, 209.6f, 209.1995f },
		new float[3] { 86.546f, 89.5971f, 88.5975f },
		new float[3] { 0f, 3.1991f, 357.3996f },
		new float[3] { 151.6492f, 169.649f, 200.4493f },
		new float[3] { 218.9982f, 215.5996f, 308.5542f },
		new float[3] { 233.9757f, 234.8527f, 245.6889f },
		new float[3] { 164.4331f, 165.2123f, 250.3085f },
		new float[3] { 270.3038f, 359.4676f, 359.5525f },
		new float[3] { 315.3995f, 315.3995f, 315.3995f },
		new float[3] { 306.6468f, 295.806f, 298.8189f },
		new float[3] { 169.0126f, 173.9054f, 83.0145f },
		new float[3] { 170.6689f, 81.7539f, 82.4021f },
		new float[3] { 285.2916f, 271.8376f, 175.7747f },
		new float[3] { 315.1989f, 315.3998f, 135.1994f },
		new float[3] { 89.2575f, 88.0328f, 180.3578f },
		new float[3] { 331.6f, 330f, 330f },
		new float[3] { 269.4978f, 268.5489f, 272.5778f },
		new float[3] { 351.747f, 350.7536f, 89.672f },
		new float[3] { 1.5266f, 269.7469f, 275.278f }
	};

	internal static readonly Vector3[][] LandDrop = new Vector3[3][]
	{
		new Vector3[20]
		{
			new Vector3(-1143.777f, -2223.1814f, 12.1958f),
			new Vector3(-815.8469f, -771.4702f, 20.0395f),
			new Vector3(-247.3628f, -252.8104f, 35.519f),
			new Vector3(-20.1711f, -196.9198f, 51.3703f),
			new Vector3(-1206.2441f, 332.5545f, 69.9894f),
			new Vector3(-737.7712f, -271.9272f, 35.9486f),
			new Vector3(-10.6554f, -1032.7806f, 27.9804f),
			new Vector3(203.926f, -1469.3774f, 28.1446f),
			new Vector3(1242.2141f, -3156.2065f, 4.5283f),
			new Vector3(-3157.4482f, 1127.8721f, 19.844f),
			new Vector3(-1805.8086f, -406.731f, 43.6066f),
			new Vector3(-2091.8076f, -295.2459f, 12.0469f),
			new Vector3(1499.6403f, -1888.1902f, 70.8845f),
			new Vector3(521.9511f, -2731.8757f, 5.0571f),
			new Vector3(620.4022f, 193.6013f, 97.381f),
			new Vector3(-2190.606f, -414.4555f, 12.1441f),
			new Vector3(2528.0896f, -311.8917f, 91.9929f),
			new Vector3(1475.0928f, 1140.7708f, 113.3343f),
			new Vector3(-164.1015f, 976.5763f, 234.9009f),
			new Vector3(-125.636f, -2244.6597f, 6.8117f)
		},
		new Vector3[20]
		{
			new Vector3(-1133.3865f, -2229.2734f, 12.1957f),
			new Vector3(-834.9979f, -771.7531f, 20.0186f),
			new Vector3(-242.6335f, -240.8987f, 35.519f),
			new Vector3(1.871f, -202.816f, 51.742f),
			new Vector3(-1208.8444f, 340.3609f, 70.0006f),
			new Vector3(-727.7335f, -287.528f, 35.9482f),
			new Vector3(-28.01f, -1030.5559f, 27.8435f),
			new Vector3(190.617f, -1454.1287f, 28.1416f),
			new Vector3(1242.0881f, -3148.6748f, 4.5282f),
			new Vector3(-3170.3228f, 1126.0115f, 19.9681f),
			new Vector3(-1792.4104f, -394.6852f, 44.0166f),
			new Vector3(-2104.0642f, -294.0901f, 12.0469f),
			new Vector3(1458.824f, -1937.2811f, 70.3057f),
			new Vector3(529.5776f, -2736.3481f, 5.0569f),
			new Vector3(602.5372f, 147.507f, 97.0363f),
			new Vector3(-2189.2864f, -384.7161f, 12.3121f),
			new Vector3(2490.0193f, -332.8641f, 91.9927f),
			new Vector3(1481.6548f, 1140.735f, 113.3343f),
			new Vector3(-130.6895f, 1005.8308f, 234.732f),
			new Vector3(-125.1937f, -2249.1235f, 6.8117f)
		},
		new Vector3[20]
		{
			new Vector3(-1190.6583f, -2196.3591f, 12.1951f),
			new Vector3(-810.0179f, -747.1166f, 22.3082f),
			new Vector3(-243.9944f, -218.211f, 35.519f),
			new Vector3(-47.888f, -188.9245f, 51.1469f),
			new Vector3(-1194.6648f, 323.0352f, 69.7224f),
			new Vector3(-703.6254f, -299.056f, 35.6984f),
			new Vector3(-20.652f, -1017.7872f, 27.9166f),
			new Vector3(182.8745f, -1485.7114f, 28.1416f),
			new Vector3(1242.4669f, -3142.3396f, 4.5282f),
			new Vector3(-3183.809f, 1088.8976f, 19.8407f),
			new Vector3(-1784.5775f, -378.8281f, 43.9675f),
			new Vector3(-2077.491f, -336.0633f, 12.1576f),
			new Vector3(1484.1759f, -1923.2976f, 70.2404f),
			new Vector3(492.0316f, -2718.3252f, 5.0576f),
			new Vector3(611.6172f, 168.9255f, 97.2794f),
			new Vector3(-2205.85f, -370.1107f, 12.283f),
			new Vector3(2527.8977f, -307.077f, 91.9929f),
			new Vector3(1497.4729f, 1130.5264f, 113.3343f),
			new Vector3(-105.4721f, 1004.1418f, 234.7601f),
			new Vector3(-125.1227f, -2253.7258f, 6.8117f)
		}
	};

	internal static readonly Vector3[][] MultiDrop = new Vector3[5][]
	{
		new Vector3[5]
		{
			new Vector3(-707.0764f, -120.0074f, 36.5922f),
			new Vector3(-1696.0033f, -443.9459f, 40.2671f),
			new Vector3(-789.0488f, -402.33f, 34.9388f),
			new Vector3(-754.5149f, -1061.6315f, 10.95f),
			new Vector3(-1674.8657f, 404.3879f, 87.9936f)
		},
		new Vector3[5]
		{
			new Vector3(133.3449f, -372.5482f, 42.257f),
			new Vector3(932.5692f, -4.6969f, 77.7649f),
			new Vector3(-133.423f, -26.4075f, 57.1028f),
			new Vector3(50.0543f, -913.4272f, 28.8183f),
			new Vector3(225.4608f, -29.0171f, 68.7371f)
		},
		new Vector3[5]
		{
			new Vector3(-299.8723f, -617.105f, 32.4082f),
			new Vector3(-549.9492f, -902.8572f, 22.8788f),
			new Vector3(-15.4556f, -1087.4534f, 25.6721f),
			new Vector3(-1039.15f, -1592.79f, 3.8447f),
			new Vector3(-871.0274f, -224.0974f, 38.4019f)
		},
		new Vector3[5]
		{
			new Vector3(318.3301f, -179.1691f, 56.6632f),
			new Vector3(164.1423f, -1282.7645f, 28.2341f),
			new Vector3(1189.4916f, -1382.9866f, 34.1077f),
			new Vector3(1002.1241f, -1856.8547f, 29.8898f),
			new Vector3(1153.5549f, -469.6292f, 65.5486f)
		},
		new Vector3[5]
		{
			new Vector3(234.9748f, -1772.6523f, 27.6514f),
			new Vector3(429.9525f, -1519.8954f, 28.3023f),
			new Vector3(64.8993f, -1416.8972f, 28.3117f),
			new Vector3(-692.3597f, -2287.1567f, 11.9528f),
			new Vector3(662.7217f, -2672.8208f, 5.0812f)
		}
	};

	internal static readonly Vector3[][] StingDrop = new Vector3[5][]
	{
		new Vector3[5]
		{
			new Vector3(-1299.4523f, 262.6427f, 62.4118f),
			new Vector3(-695.6533f, 40.4916f, 42.2066f),
			new Vector3(-423.2495f, -333.4061f, 32.1091f),
			new Vector3(-811.9092f, -954.7036f, 14.3921f),
			new Vector3(-1398.5836f, -458.2471f, 33.4826f)
		},
		new Vector3[5]
		{
			new Vector3(-369.0282f, -119.8091f, 37.7011f),
			new Vector3(191.6113f, 295.0079f, 104.5737f),
			new Vector3(46.4537f, -100.893f, 55.2574f),
			new Vector3(274.1785f, 6.6766f, 78.2459f),
			new Vector3(-23.201f, -715.1903f, 31.3893f)
		},
		new Vector3[5]
		{
			new Vector3(-585.7718f, -754.8728f, 28.487f),
			new Vector3(-944.804f, -1526.4298f, 4.0691f),
			new Vector3(-1192.9956f, -730.683f, 19.8283f),
			new Vector3(132.2173f, -1060.2695f, 28.1924f),
			new Vector3(-832.2669f, -1267.9912f, 4.0004f)
		},
		new Vector3[5]
		{
			new Vector3(332.3376f, -1258.7462f, 30.6282f),
			new Vector3(1249.7144f, -344.7008f, 68.0822f),
			new Vector3(1240.6886f, -1096.6858f, 37.5253f),
			new Vector3(1212.7217f, -1764.7648f, 39.0275f),
			new Vector3(1108.7799f, -781.7119f, 57.2627f)
		},
		new Vector3[5]
		{
			new Vector3(186.5039f, -1675.6888f, 28.5411f),
			new Vector3(-146.6724f, -1421.5548f, 29.8175f),
			new Vector3(444.3614f, -1754.7988f, 27.8588f),
			new Vector3(-297.4062f, -2219.2466f, 8.3765f),
			new Vector3(585.7614f, -2808.5112f, 5.0589f)
		}
	};

	internal static readonly Vector3[][] RestrictedDrop = new Vector3[5][]
	{
		new Vector3[5]
		{
			new Vector3(-449.1798f, 1587.8698f, 358.0182f),
			new Vector3(-3225.1182f, 1286.5251f, 4.4326f),
			new Vector3(-1586.6179f, 5206.799f, 3.0067f),
			new Vector3(1310.9404f, 4324.8687f, 37.0952f),
			new Vector3(-2113.7385f, 2836.9211f, 31.8098f)
		},
		new Vector3[5]
		{
			new Vector3(3809.7239f, 4462.7285f, 3.2886f),
			new Vector3(2482.5913f, 1592.2926f, 31.7203f),
			new Vector3(1233.0326f, 1915.3671f, 76.9579f),
			new Vector3(891.9604f, 3580.1948f, 32.3722f),
			new Vector3(3521.9387f, 3726.9714f, 35.4464f)
		},
		new Vector3[5]
		{
			new Vector3(2580.5012f, 493.3184f, 107.4995f),
			new Vector3(358.391f, 939.3512f, 204.4465f),
			new Vector3(410.5613f, 2988.3008f, 39.5277f),
			new Vector3(2718.1536f, 4314.578f, 45.8063f),
			new Vector3(1681.8484f, 2514.129f, 44.5649f)
		},
		new Vector3[5]
		{
			new Vector3(1883.5526f, -1038.1775f, 77.9114f),
			new Vector3(532.6779f, -175.9999f, 53.5182f),
			new Vector3(-1370.041f, 145.2471f, 55.1749f),
			new Vector3(-1843.1736f, -1222.6248f, 12.0172f),
			new Vector3(496.9435f, -3309.3408f, 5.0699f)
		},
		new Vector3[5]
		{
			new Vector3(737.5259f, 1298.1493f, 359.296f),
			new Vector3(855.9249f, -2342.031f, 29.3313f),
			new Vector3(2311.147f, -2101.4346f, 4.7593f),
			new Vector3(2332.7302f, 2582.8508f, 45.6677f),
			new Vector3(2525.849f, -381.3248f, 91.9928f)
		}
	};

	internal static readonly Vector3[][] AirDrop = new Vector3[5][]
	{
		new Vector3[20]
		{
			new Vector3(-670.0045f, 849.1271f, 224.0524f),
			new Vector3(-400.403f, 876.396f, 230.2865f),
			new Vector3(-874.7065f, -25.0867f, 40.7714f),
			new Vector3(-537.2419f, 615.7321f, 136.7603f),
			new Vector3(-2174.3716f, -408.0548f, 12.2911f),
			new Vector3(-1554.3876f, 840.493f, 181.9932f),
			new Vector3(-1940.9934f, 1787.9861f, 172.0708f),
			new Vector3(-3015.4749f, 91.9937f, 10.6141f),
			new Vector3(-3174.3914f, 1108.5411f, 19.8395f),
			new Vector3(-1731.3015f, -194.1319f, 57.2888f),
			new Vector3(-2198.402f, 4260.8135f, 47.0475f),
			new Vector3(-187.4784f, 1554.4452f, 321.2434f),
			new Vector3(-2015.946f, 597.9245f, 116.7153f),
			new Vector3(163.7828f, 474.4106f, 141.2679f),
			new Vector3(-1609.7881f, -816.7905f, 9.0389f),
			new Vector3(-36.5543f, 3023.273f, 39.906f),
			new Vector3(-2817.4788f, 2320.1743f, 1.6076f),
			new Vector3(-220.7927f, 3662.0562f, 63.4125f),
			new Vector3(-2512.1626f, 3610.0425f, 12.7256f),
			new Vector3(-1603.8721f, 3092.4167f, 31.5661f)
		},
		new Vector3[20]
		{
			new Vector3(-381.3748f, 282.9188f, 83.8448f),
			new Vector3(-106.229f, 909.09f, 235.2054f),
			new Vector3(-59.7287f, 1958.5195f, 189.1861f),
			new Vector3(1101.413f, 2122.263f, 52.4739f),
			new Vector3(1213.9872f, 2655.7063f, 36.81f),
			new Vector3(-1513.6312f, 1495.1249f, 114.6609f),
			new Vector3(659.1781f, 603.3151f, 128.0561f),
			new Vector3(79.8783f, -432.2236f, 36.553f),
			new Vector3(-285.1832f, 2546.9656f, 73.0644f),
			new Vector3(-1549.6068f, 118.4193f, 55.6403f),
			new Vector3(-512.8932f, 1184.8152f, 323.9306f),
			new Vector3(2447.034f, 1583.6608f, 31.7203f),
			new Vector3(2695.2861f, 2768.6914f, 36.883f),
			new Vector3(2100.727f, 2332.2666f, 93.2854f),
			new Vector3(-877.3867f, -38.4123f, 37.7636f),
			new Vector3(1458.1472f, 1113.4032f, 113.334f),
			new Vector3(-1161.0194f, 933.2432f, 196.7478f),
			new Vector3(770.8779f, -233.7807f, 65.1145f),
			new Vector3(2178.2253f, 3314.6758f, 45.0137f),
			new Vector3(705.1279f, 3121.0967f, 42.8557f)
		},
		new Vector3[20]
		{
			new Vector3(56.9063f, 3715.5032f, 38.7549f),
			new Vector3(982.8329f, 3587.8691f, 32.5401f),
			new Vector3(1941.305f, 3826.197f, 30.91f),
			new Vector3(2932.4353f, 4307.926f, 49.8501f),
			new Vector3(-2093.3218f, 2623.675f, 0.1029f),
			new Vector3(-1911.57f, 2047.2981f, 139.7377f),
			new Vector3(741.1844f, 2568.981f, 74.6179f),
			new Vector3(2333.234f, 2553.3855f, 45.6677f),
			new Vector3(-299.0912f, 2834.3528f, 56.3827f),
			new Vector3(-2821.0476f, 1423.3333f, 99.8296f),
			new Vector3(1800.9795f, 4611.315f, 36.1828f),
			new Vector3(2615.0215f, 3263.9014f, 54.2129f),
			new Vector3(1735.6095f, 3039.561f, 60.1301f),
			new Vector3(1337.2615f, 4372.085f, 43.3327f),
			new Vector3(787.413f, 4199.0054f, 42.0116f),
			new Vector3(519.8339f, 3076.2349f, 39.2289f),
			new Vector3(1373.7266f, 2172.6624f, 96.7173f),
			new Vector3(2484.9785f, 4118.6846f, 37.0647f),
			new Vector3(2378.74f, 5052.728f, 45.4446f),
			new Vector3(-255.3838f, 2194.5513f, 128.7711f)
		},
		new Vector3[20]
		{
			new Vector3(1518.8007f, 785.9623f, 76.4403f),
			new Vector3(1581.0769f, 2165.04f, 78.3579f),
			new Vector3(2527.6206f, 2632.5574f, 36.9449f),
			new Vector3(2709.9963f, 4145.5884f, 42.7586f),
			new Vector3(1080.862f, -693.2229f, 56.9129f),
			new Vector3(2126.9749f, 4795.901f, 40.1411f),
			new Vector3(714.4439f, 4174.8945f, 39.7092f),
			new Vector3(-200.5495f, 3661.389f, 50.7431f),
			new Vector3(-589.3684f, 5303.4746f, 69.2145f),
			new Vector3(-1150.7759f, 4924.217f, 220.44f),
			new Vector3(381.9156f, 3559.2659f, 32.7679f),
			new Vector3(1752.8813f, 3322.9077f, 40.1889f),
			new Vector3(1422.6189f, 4382.7534f, 42.9035f),
			new Vector3(1830.3932f, 3834.776f, 32.322f),
			new Vector3(1054.4926f, 2669.53f, 38.5525f),
			new Vector3(2719.4187f, 3510.7598f, 60.526f),
			new Vector3(-691.6814f, 5774.155f, 16.331f),
			new Vector3(1123.8881f, 3589.8884f, 30.4069f),
			new Vector3(-89.1929f, 6132.0366f, 29.3863f),
			new Vector3(357.4159f, 4442.63f, 61.914f)
		},
		new Vector3[20]
		{
			new Vector3(-2531.017f, 2329.048f, 32.0599f),
			new Vector3(-1114.9017f, 2707.8047f, 22.8413f),
			new Vector3(182.5478f, 3056.533f, 42.0161f),
			new Vector3(1563.9586f, 3572.5676f, 32.76f),
			new Vector3(2530.2039f, 4207.563f, 39.0731f),
			new Vector3(-1602.4337f, 235.0285f, 58.3189f),
			new Vector3(-65.4509f, 1895.882f, 195.0575f),
			new Vector3(667.8909f, 1279.8309f, 359.296f),
			new Vector3(2674.6284f, 1453.6962f, 23.5008f),
			new Vector3(2941.7024f, 2781.8252f, 38.5054f),
			new Vector3(892.1917f, 3649.8801f, 31.8108f),
			new Vector3(1336.44f, 2751.4304f, 50.5583f),
			new Vector3(2382.1096f, 3051.2532f, 47.1529f),
			new Vector3(1945.1578f, 4623.212f, 39.4508f),
			new Vector3(-221.1028f, 1006.303f, 231.3454f),
			new Vector3(-682.4611f, 535.6774f, 109.7483f),
			new Vector3(1215.7158f, 1871.8457f, 77.9239f),
			new Vector3(2962.1875f, 3482.6863f, 70.3452f),
			new Vector3(2131.3706f, 1937.6934f, 92.7868f),
			new Vector3(-3196.841f, 1307.0767f, 22.8526f)
		}
	};

	internal static readonly Vector3[] ClearLand = new Vector3[5]
	{
		new Vector3(1700.7347f, 3275.5322f, 40.1501f),
		new Vector3(-12.182f, 3040.162f, 39.806f),
		new Vector3(-2106.7024f, 2623.1267f, 0.1216f),
		new Vector3(214.3879f, 2455.8562f, 55.6948f),
		new Vector3(2124.3894f, 2907.4243f, 46.5752f)
	};

	internal static readonly Vector3[][] ClearPeds = new Vector3[5][]
	{
		new Vector3[10]
		{
			new Vector3(1686.565f, 3283.567f, 40.147f),
			new Vector3(1686.705f, 3282.48f, 40.146f),
			new Vector3(1707.38f, 3285.957f, 40.143f),
			new Vector3(1706.214f, 3284.945f, 40.132f),
			new Vector3(1705.706f, 3290.164f, 44.399f),
			new Vector3(1689.609f, 3277.303f, 40.076f),
			new Vector3(1700.036f, 3286.393f, 47.922f),
			new Vector3(1698.173f, 3288.865f, 40.147f),
			new Vector3(1720.138f, 3285.192f, 43.149f),
			new Vector3(1685.802f, 3278.66f, 40.056f)
		},
		new Vector3[10]
		{
			new Vector3(-22.418f, 3038.632f, 39.986f),
			new Vector3(0.953f, 3048.67f, 39.686f),
			new Vector3(-30.788f, 3049.856f, 39.595f),
			new Vector3(-25.003f, 3034.537f, 43.501f),
			new Vector3(1.45f, 3047.88f, 39.67f),
			new Vector3(-29.428f, 3049.529f, 39.711f),
			new Vector3(-26.525f, 3041.971f, 39.986f),
			new Vector3(-17.376f, 3034.479f, 39.974f),
			new Vector3(-34.036f, 3030.758f, 40.036f),
			new Vector3(-34.53f, 3017.445f, 39.653f)
		},
		new Vector3[10]
		{
			new Vector3(-2119.4717f, 2615.5295f, -0.0022f),
			new Vector3(-2077.927f, 2604.631f, 1.035f),
			new Vector3(-2080.564f, 2603.516f, 1.035f),
			new Vector3(-2086.7917f, 2625.189f, 2.089f),
			new Vector3(-2085.976f, 2616.372f, 0.2f),
			new Vector3(-2097.8813f, 2637.0234f, 1.9161f),
			new Vector3(-2082.671f, 2609.676f, 2.089f),
			new Vector3(-2097.8198f, 2635.863f, 1.8648f),
			new Vector3(-2090.961f, 2638.719f, 2.089f),
			new Vector3(-2118.6753f, 2614.6155f, 0.2f)
		},
		new Vector3[10]
		{
			new Vector3(201.773f, 2444.678f, 59.483f),
			new Vector3(201.069f, 2434.979f, 59.47f),
			new Vector3(194.641f, 2457.049f, 54.709f),
			new Vector3(195.564f, 2455.865f, 54.782f),
			new Vector3(225.521f, 2447.1328f, 56.33f),
			new Vector3(225.092f, 2446.4521f, 56.4106f),
			new Vector3(202.803f, 2444.631f, 62.421f),
			new Vector3(205.382f, 2477.153f, 54.631f),
			new Vector3(211.588f, 2463.634f, 54.958f),
			new Vector3(216.219f, 2470.21f, 54.765f)
		},
		new Vector3[10]
		{
			new Vector3(2108.241f, 2923.977f, 56.432f),
			new Vector3(2109.137f, 2922.911f, 56.43f),
			new Vector3(2137.334f, 2901.555f, 56.268f),
			new Vector3(2112.013f, 2923.713f, 49.932f),
			new Vector3(2130.445f, 2917.955f, 46.663f),
			new Vector3(2136.251f, 2897.009f, 46.331f),
			new Vector3(2136.553f, 2895.294f, 46.241f),
			new Vector3(2122.212f, 2887.214f, 46.196f),
			new Vector3(2108.959f, 2908.356f, 46.703f),
			new Vector3(2139.324f, 2899.315f, 56.267f)
		}
	};

	internal static readonly float[][] ClearPedHeading = new float[5][]
	{
		new float[10] { 173.599f, 12.199f, 130.399f, 310.999f, 228.598f, 199.997f, 173.398f, 196.994f, 162.399f, 134.799f },
		new float[10] { 259.599f, 210.799f, 264.798f, 289.189f, 30.994f, 74.593f, 332.592f, 233.191f, 177.588f, 166.187f },
		new float[10] { 221.9998f, 286.398f, 115.597f, 64.9988f, 56.797f, 171.7995f, 113.395f, 1.4f, 23.597f, 34.2f },
		new float[10] { 272.797f, 270.4f, 198.797f, 26.597f, 151.1986f, 312.7979f, 288.194f, 338.594f, 153.993f, 288.593f },
		new float[10] { 213.399f, 43.798f, 104.798f, 149.397f, 282.398f, 192.393f, 3.193f, 173.199f, 102.998f, 160.998f }
	};

	internal static readonly Vector3[] TugAttacked = new Vector3[5]
	{
		new Vector3(-808.96f, -1507.2671f, 0f),
		new Vector3(87.946f, -2274.0327f, 0f),
		new Vector3(421.2115f, -2759.8538f, 0f),
		new Vector3(774.3229f, -2884.7217f, 0f),
		new Vector3(623.0291f, -3248.27f, 0f)
	};

	internal static readonly float[] TugAttackedHeading = new float[5] { 110.1267f, 93.7369f, 179.0316f, 0.3224f, 183.994f };

	internal static readonly Vector3[] TugDefend = new Vector3[5]
	{
		new Vector3(-114.8788f, -2777.618f, 0f),
		new Vector3(880.7318f, -2652.5876f, 0f),
		new Vector3(-570.7896f, -2778.848f, 0f),
		new Vector3(-720.5604f, -1347.1882f, 0f),
		new Vector3(-485.6249f, -2277.072f, 0f)
	};

	internal static readonly float[] TugDefendHeading = new float[5] { 175.892f, 248.6986f, 133.4317f, 137.4506f, 167.3423f };

	internal static readonly Vector3[] SeaDropAttacked = new Vector3[5]
	{
		new Vector3(-3006.4512f, -1739.2083f, 0.375f),
		new Vector3(362.5889f, -4226.308f, 0f),
		new Vector3(-1197.3007f, -4122.952f, 0f),
		new Vector3(3183.1943f, -3334.239f, 0.7499f),
		new Vector3(2231.8628f, -4262.798f, 0f)
	};

	internal static readonly Vector3[] SeaDropDefend = new Vector3[5]
	{
		new Vector3(1141.957f, -4341.8564f, 0f),
		new Vector3(2548.9612f, -3486.9917f, 0.375f),
		new Vector3(-2044.7532f, -4092.9949f, 0f),
		new Vector3(-2793.705f, -2629.2236f, 0.75f),
		new Vector3(-401.409f, -4391.101f, 0f)
	};

	internal static readonly Vector3[][] DockPeds = new Vector3[5][]
	{
		new Vector3[9]
		{
			new Vector3(-106.011f, -2711.141f, 4.997f),
			new Vector3(-104.058f, -2711.94f, 4.996f),
			new Vector3(-92.315f, -2759.717f, 5.087f),
			new Vector3(-93.367f, -2759.866f, 5.087f),
			new Vector3(-77.449f, -2671.311f, 5.009f),
			new Vector3(-78.053f, -2672.953f, 5.012f),
			new Vector3(-100.601f, -2688.139f, 5.001f),
			new Vector3(-93.626f, -2773.771f, 5.087f),
			new Vector3(-96.429f, -2697.867f, 5.013f)
		},
		new Vector3[9]
		{
			new Vector3(884.089f, -2599.981f, 9.116f),
			new Vector3(892.923f, -2618.841f, 4.759f),
			new Vector3(891.161f, -2617.305f, 4.792f),
			new Vector3(885.512f, -2603.554f, 5.107f),
			new Vector3(892.079f, -2626.937f, 2.397f),
			new Vector3(898.665f, -2600.539f, 9.116f),
			new Vector3(891.064f, -2627.698f, 2.174f),
			new Vector3(876.353f, -2629.129f, 2.067f),
			new Vector3(900.892f, -2600.36f, 9.116f)
		},
		new Vector3[9]
		{
			new Vector3(-501.2358f, -2811.8323f, 5.0004f),
			new Vector3(-517.3156f, -2820.2407f, 5.0004f),
			new Vector3(-518.6866f, -2819.4062f, 5.0004f),
			new Vector3(-522.037f, -2794.3145f, 5.0004f),
			new Vector3(-524.2614f, -2801.131f, 5.0004f),
			new Vector3(-524.0466f, -2802.6973f, 5.0004f),
			new Vector3(-511.3055f, -2808.841f, 5.0004f),
			new Vector3(-494.5088f, -2834.5796f, 5.0004f),
			new Vector3(-526.2589f, -2803.0688f, 5.0004f)
		},
		new Vector3[9]
		{
			new Vector3(-707.134f, -1311.7767f, 8.5508f),
			new Vector3(-696.8458f, -1318.9224f, 7.2005f),
			new Vector3(-700.508f, -1316.7605f, 4.1019f),
			new Vector3(-687.0558f, -1335.4413f, 4.1019f),
			new Vector3(-707.6573f, -1353.5397f, 0.6002f),
			new Vector3(-708.6399f, -1354.6143f, 0.6002f),
			new Vector3(-694.9748f, -1331.5516f, 4.1019f),
			new Vector3(-695.9897f, -1330.669f, 4.1019f),
			new Vector3(-704.4351f, -1358.1161f, 4.1022f)
		},
		new Vector3[9]
		{
			new Vector3(-456.904f, -2269.3513f, 7.5208f),
			new Vector3(-457.1874f, -2271.0305f, 7.5208f),
			new Vector3(-451.85f, -2266.866f, 6.608f),
			new Vector3(-426.7677f, -2265.7769f, 6.6082f),
			new Vector3(-454.2534f, -2268.4136f, 6.6082f),
			new Vector3(-460.84f, -2262.911f, 7.521f),
			new Vector3(-430.938f, -2273.629f, 6.608f),
			new Vector3(-432.033f, -2273.013f, 6.608f),
			new Vector3(-442.2232f, -2264.9783f, 6.6082f)
		}
	};

	internal static readonly float[][] DockPedHeading = new float[5][]
	{
		new float[9] { 226.197f, 69.999f, 57.6f, 325.999f, 138.995f, 26.994f, 324.193f, 112.592f, 312.19f },
		new float[9] { 183.597f, 80.797f, 216.796f, 167.996f, 152.395f, 290.792f, 314.794f, 165.592f, 71.392f },
		new float[9] { 180.5975f, 36.797f, 259.5967f, 130.3964f, 182.4457f, 59.8454f, 66.0453f, 64.0452f, 319.8442f },
		new float[9] { 123.3997f, 142.1995f, 136.5994f, 99.396f, 61.3977f, 30.1976f, 79.197f, 180.7967f, 38.5959f },
		new float[9] { 234.4485f, 312.6486f, 330f, 55.0465f, 265.0478f, 349.595f, 23.395f, 286.995f, 359.8465f }
	};

	internal static readonly Vector3[][] SeaEnemyBoats = new Vector3[5][]
	{
		new Vector3[6]
		{
			new Vector3(-1307.618f, -1887.4006f, 0.9108f),
			new Vector3(-13.578f, -3222.2014f, 0.2915f),
			new Vector3(-1809.8356f, -1907.6366f, 1.866f),
			new Vector3(286.5461f, -3696.0251f, 1.0871f),
			new Vector3(-2410.2705f, -1868.3322f, 0.7186f),
			new Vector3(718.25f, -4044.6812f, -0.2507f)
		},
		new Vector3[6]
		{
			new Vector3(-576.5449f, -2540.7446f, -0.0635f),
			new Vector3(1296.5454f, -2852.7937f, -0.1711f),
			new Vector3(-499.324f, -3218.8538f, -0.1554f),
			new Vector3(1738.3656f, -3044.8193f, 0.0141f),
			new Vector3(-80.632f, -3717.8167f, -0.0342f),
			new Vector3(2136.8665f, -3241.9546f, 0.9711f)
		},
		new Vector3[6]
		{
			new Vector3(275.5132f, -3472.108f, 0.8235f),
			new Vector3(-597.775f, -3261.9753f, -0.1605f),
			new Vector3(-152.29f, -3713.823f, 0.9292f),
			new Vector3(-862.6807f, -3684.7676f, -0.1702f),
			new Vector3(-640.2043f, -3922.0105f, 0.1372f),
			new Vector3(-1399.4392f, -3974.3948f, -0.636f)
		},
		new Vector3[6]
		{
			new Vector3(1469.9653f, -2852.0378f, 0.3648f),
			new Vector3(-1376.298f, -1986.7031f, 0.1936f),
			new Vector3(2226.2805f, -3027.3801f, -0.4949f),
			new Vector3(-1920.7928f, -2289.2769f, 0.1088f),
			new Vector3(2709.8125f, -3174.3423f, -0.1984f),
			new Vector3(-2341.8152f, -2455.9001f, 0.705f)
		},
		new Vector3[6]
		{
			new Vector3(944.7946f, -3493.8918f, -0.0673f),
			new Vector3(-651.1104f, -2751.5168f, 0.3129f),
			new Vector3(1361.9331f, -3764.207f, 0.1169f),
			new Vector3(-559.9791f, -3303.8757f, 0.0618f),
			new Vector3(1778.4565f, -4014.8352f, -0.2076f),
			new Vector3(-455.3704f, -3821.3103f, 0.4918f)
		}
	};

	internal static readonly Vector3[] CubanSpawn = new Vector3[30]
	{
		new Vector3(-968.1948f, -2889.6753f, 12.9599f),
		new Vector3(-960.1045f, -3067.6252f, 12.9444f),
		new Vector3(-1067.529f, -3154.7375f, 13.0472f),
		new Vector3(-930.1005f, -3121.0369f, 12.9444f),
		new Vector3(-1086.1022f, -2977.5989f, 12.9449f),
		new Vector3(-1708.2968f, -2959.5718f, 12.9448f),
		new Vector3(-1227.5731f, -2346.825f, 12.9451f),
		new Vector3(-1101.4456f, -2400.557f, 12.9451f),
		new Vector3(-1025.1583f, -2429.9004f, 12.9445f),
		new Vector3(-979.2667f, -2373.1401f, 12.9445f),
		new Vector3(-1070.736f, -2478.9067f, 12.9446f),
		new Vector3(-1297.445f, -2437.8901f, 12.9451f),
		new Vector3(-1291.2418f, -2303.7087f, 13.0883f),
		new Vector3(-1097.9617f, -3434.0132f, 12.9451f),
		new Vector3(-1114.1782f, -2966.9878f, 12.9448f),
		new Vector3(-1730.1891f, -2946.0002f, 12.9443f),
		new Vector3(-1677.4768f, -3094.124f, 12.9447f),
		new Vector3(-1412.5236f, -3248.3083f, 12.9449f),
		new Vector3(-1514.5017f, -3199.3088f, 12.9449f),
		new Vector3(-1602.3079f, -3134.281f, 12.9449f),
		new Vector3(-1275.2009f, -2842.465f, 12.9476f),
		new Vector3(-1257.4706f, -2804.2083f, 12.9502f),
		new Vector3(-1387.5234f, -2721.5176f, 12.9449f),
		new Vector3(-1306.9133f, -2766.7585f, 12.9449f),
		new Vector3(-1441.1241f, -2764.7546f, 12.9449f),
		new Vector3(-1396.8431f, -2642.2615f, 12.9449f),
		new Vector3(-1305.9344f, -3319.5706f, 12.945f),
		new Vector3(-1180.561f, -3380.7502f, 12.945f),
		new Vector3(-1749.9797f, -2842.7273f, 14.1329f),
		new Vector3(-1503.618f, -2733.548f, 12.9449f)
	};

	internal static readonly float[] CubanHeading = new float[30]
	{
		103.3978f, 125.9975f, 91.5969f, 132.3964f, 191.7962f, 15.1962f, 290.1954f, 100.995f, 48.3939f, 104.9941f,
		12.7939f, 109.3935f, 63.1932f, 296.993f, 130.9911f, 306.3914f, 9.3913f, 307.7906f, 305.589f, 330.3874f,
		117.6098f, 131.1266f, 192.5231f, 125.385f, 195.3724f, 86.6037f, 317.811f, 303.5216f, 242.0844f, 99.0054f
	};

	internal static readonly Vector3[] TitanSpawn = new Vector3[12]
	{
		new Vector3(-1230.7406f, -2878.4736f, 12.9451f),
		new Vector3(-1399.5396f, -2559.1582f, 12.9451f),
		new Vector3(-939.5087f, -3095.1177f, 12.9444f),
		new Vector3(-1003.699f, -3407.0466f, 12.8401f),
		new Vector3(-1825.0035f, -3158.9858f, 12.9444f),
		new Vector3(-1870.778f, -3132.809f, 12.9444f),
		new Vector3(-1204.3452f, -2252.822f, 12.9445f),
		new Vector3(-1710.9902f, -2776.27f, 14.1329f),
		new Vector3(-1000.9476f, -2915.1384f, 12.9488f),
		new Vector3(-1085.0864f, -2930.1663f, 12.9456f),
		new Vector3(-1256.4573f, -2150.7021f, 12.9248f),
		new Vector3(-1300.8739f, -2478.3508f, 12.9452f)
	};

	internal static readonly float[] TitanHeading = new float[12]
	{
		329.1949f, 60.5958f, 107.7927f, 61.1982f, 330.5976f, 330.5976f, 109.1921f, 213.3918f, 114.7918f, 195.191f,
		158.391f, 87.1908f
	};
}
