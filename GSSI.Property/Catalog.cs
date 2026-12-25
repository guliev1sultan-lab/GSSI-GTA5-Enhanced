using System;
using System.Collections.Generic;
using System.Linq;
using GTA.Math;
using GTA.Native;
using GSSI.Core;

namespace GSSI.Property;

public static class Catalog
{
	public const int PointSpawn = 6;

	public const int PointExitA = 1;

	public const int PointExitB = 2;

	private static readonly HashSet<int> badLogged = new HashSet<int>();

	private static readonly Dictionary<(int, int), (Vector3, float)> cache = new Dictionary<(int, int), (Vector3, float)>();

	private static readonly Dictionary<int, (Vector3 spawn, float heading, Vector3 doorA, Vector3 doorB)> fixedLayouts = new Dictionary<int, (Vector3, float, Vector3, Vector3)>
	{
		[8] = (new Vector3(347.3975f, -1001.446f, -100.1982f), 4.881f, new Vector3(347.0897f, -1002.554f, -96.94618f), new Vector3(347.0861f, -1003.8f, -100.886f)),
		[17] = (new Vector3(264.5677f, -1000.625f, -100.0086f), 38.4697f, new Vector3(265.082f, -1000.701f, -100.0086f), new Vector3(265.0666f, -1002.635f, -97.25862f))
	};

	private static readonly PropertyDef[] props = new PropertyDef[85]
	{
		new PropertyDef(1, "MP_PROP_1", "MP_PROP_1DES", 1, 1, 10, 0, 400000, 6, "", new Vector3(-773.4775f, 310.6321f, 84.6981f), new Vector3(-774.1072f, 303.6408f, 84.7069f), "DYN_MP_1"),
		new PropertyDef(2, "MP_PROP_2", "MP_PROP_2DES", 1, 2, 10, 0, 373000, 6, "", new Vector3(-773.4775f, 310.6321f, 84.6981f), new Vector3(-774.1072f, 303.6408f, 84.7069f), "DYN_MP_2"),
		new PropertyDef(3, "MP_PROP_3", "MP_PROP_3DES", 1, 3, 10, 0, 391000, 6, "", new Vector3(-773.4775f, 310.6321f, 84.6981f), new Vector3(-774.1072f, 303.6408f, 84.7069f), "DYN_MP_3"),
		new PropertyDef(4, "MP_PROP_4", "MP_PROP_4DES", 1, 4, 10, 0, 382000, 6, "", new Vector3(-773.4775f, 310.6321f, 84.6981f), new Vector3(-774.1072f, 303.6408f, 84.7069f), "DYN_MP_4"),
		new PropertyDef(5, "MP_PROP_5", "MP_PROP_5DES", 2, 5, 10, 0, 217000, 6, "", new Vector3(-250.8403f, -946.8867f, 30.221f), new Vector3(-258.657f, -979.0373f, 30.2196f), "DYN_MP_5"),
		new PropertyDef(6, "MP_PROP_6", "MP_PROP_6DES", 2, 6, 10, 0, 223000, 6, "", new Vector3(-250.8403f, -946.8867f, 30.221f), new Vector3(-258.657f, -979.0373f, 30.2196f), "DYN_MP_6"),
		new PropertyDef(7, "MP_PROP_7", "MP_PROP_7DES", 3, 7, 10, 0, 205000, 6, "", new Vector3(-1438.141f, -546.4819f, 33.7424f), new Vector3(-1437.538f, -548.4748f, 33.7424f), "DYN_MP_7"),
		new PropertyDef(8, "MP_PROP_8", "MP_PROP_8DES", 8, 8, 6, 0, 130000, 5, "", new Vector3(282.0378f, -158.5011f, 62.6221f), new Vector3(272.6708f, -156.0256f, 62.3682f), "DYN_MP_8"),
		new PropertyDef(9, "MP_PROP_9", "MP_PROP_9DES", 9, 9, 6, 0, 128000, 5, "", new Vector3(2.8889f, 35.7762f, 70.5349f), new Vector3(0.7433f, 30.957f, 70.0813f), "DYN_MP_9"),
		new PropertyDef(10, "MP_PROP_10", "MP_PROP_10DES", 10, 10, 6, 0, 126000, 5, "", new Vector3(9.74f, 84.6906f, 77.3975f), new Vector3(-11.8278f, 96.4341f, 77.5908f), "DYN_MP_10"),
		new PropertyDef(11, "MP_PROP_11", "MP_PROP_11DES", 11, 11, 6, 0, 146000, 5, "", new Vector3(-512.1465f, 111.2223f, 62.351f), new Vector3(-512.1901f, 115.9776f, 62.318f), "DYN_MP_11"),
		new PropertyDef(12, "MP_PROP_12", "MP_PROP_12DES", 12, 12, 6, 0, 125000, 5, "", new Vector3(-197.3405f, 88.1053f, 68.7422f), new Vector3(-202.4989f, 98.5772f, 68.4945f), "DYN_MP_12"),
		new PropertyDef(13, "MP_PROP_13", "MP_PROP_13DES", 13, 13, 6, 0, 141000, 5, "", new Vector3(-631.8065f, 170.2451f, 60.3941f), new Vector3(-637.3282f, 169.9458f, 60.4572f), "DYN_MP_13"),
		new PropertyDef(14, "MP_PROP_14", "MP_PROP_14DES", 14, 14, 6, 0, 150000, 5, "", new Vector3(-973.3757f, -1429.425f, 6.6791f), new Vector3(-990.0446f, -1438.654f, 4.0512f), "DYN_MP_14"),
		new PropertyDef(15, "MP_PROP_15", "MP_PROP_15DES", 15, 15, 6, 0, 137000, 5, "", new Vector3(-829.1362f, -855.0104f, 18.6297f), new Vector3(-831.3257f, -850.3224f, 18.5661f), "DYN_MP_15"),
		new PropertyDef(16, "MP_PROP_16", "MP_PROP_16DES", 16, 16, 6, 0, 134000, 5, "", new Vector3(-757.5739f, -755.5591f, 25.5697f), new Vector3(-753.0964f, -753.3385f, 25.6773f), "DYN_MP_16"),
		new PropertyDef(17, "MP_PROP_17", "MP_PROP_17DES", 17, 17, 2, 0, 115000, 4, "", new Vector3(-45.1289f, -57.0925f, 62.2531f), new Vector3(-53.1021f, -61.712f, 59.0581f), "DYN_MP_17"),
		new PropertyDef(18, "MP_PROP_18", "MP_PROP_18DES", 18, 18, 2, 0, 99000, 4, "", new Vector3(-206.7293f, 184.142f, 79.3279f), new Vector3(-213.5534f, 184.6969f, 77.9346f), "DYN_MP_18"),
		new PropertyDef(19, "MP_PROP_19", "MP_PROP_19DES", 19, 19, 2, 0, 80000, 4, "", new Vector3(-811.7045f, -984.1961f, 13.1538f), new Vector3(-816.0616f, -992.5058f, 12.4806f), "DYN_MP_19"),
		new PropertyDef(20, "MP_PROP_20", "MP_PROP_20DES", 20, 20, 2, 0, 87000, 4, "", new Vector3(-664.0032f, -853.6744f, 23.4325f), new Vector3(-668.6069f, -848.1468f, 23.2887f), "DYN_MP_20"),
		new PropertyDef(21, "MP_PROP_21", "MP_PROP_21DES", 21, 21, 2, 0, 112000, 4, "", new Vector3(-1534.025f, -324.5247f, 46.5237f), new Vector3(-1540.297f, -322.4765f, 46.3136f), "DYN_MP_21"),
		new PropertyDef(22, "MP_PROP_22", "MP_PROP_22DES", 22, 22, 2, 0, 105000, 4, "", new Vector3(-1561.381f, -412.1974f, 41.389f), new Vector3(-1556.617f, -417.2538f, 41.1883f), "DYN_MP_22"),
		new PropertyDef(23, "MP_PROP_23", "MP_PROP_23DES", 23, 23, 2, 0, 93000, 4, "", new Vector3(-1608.851f, -429.184f, 39.439f), new Vector3(-1614.846f, -425.6327f, 39.3947f), "DYN_MP_23"),
		new PropertyDef(24, "MP_PROP_24", "MP_PROP_24DES", 24, 24, 10, 1, 150000, 3, "", new Vector3(965.1798f, -1031.32f, 39.8384f), new Vector3(965.1798f, -1031.32f, 39.8384f), "DYN_MP_24"),
		new PropertyDef(25, "MP_PROP_25", "MP_PROP_25DES", 25, 25, 6, 1, 77500, 2, "", new Vector3(893.8858f, -887.0587f, 26.0899f), new Vector3(893.8858f, -887.0587f, 26.0899f), "DYN_MP_25"),
		new PropertyDef(26, "MP_PROP_26", "MP_PROP_26DES", 26, 26, 10, 1, 142500, 3, "", new Vector3(817.4396f, -923.2914f, 25.1455f), new Vector3(817.4396f, -923.2914f, 25.1455f), "DYN_MP_26"),
		new PropertyDef(27, "MP_PROP_27", "MP_PROP_27DES", 27, 27, 10, 1, 135000, 3, "", new Vector3(760.4014f, -758.006f, 25.8063f), new Vector3(760.4014f, -758.006f, 25.8063f), "DYN_MP_27"),
		new PropertyDef(28, "MP_PROP_28", "MP_PROP_28DES", 28, 28, 6, 1, 70000, 2, "", new Vector3(842.0649f, -1162.52f, 24.2681f), new Vector3(842.0649f, -1162.52f, 24.2681f), "DYN_MP_28"),
		new PropertyDef(29, "MP_PROP_29", "MP_PROP_29DES", 29, 29, 2, 1, 29500, 1, "", new Vector3(527.3356f, -1602.143f, 28.1478f), new Vector3(527.3356f, -1602.143f, 28.1478f), "DYN_MP_29"),
		new PropertyDef(30, "MP_PROP_30", "MP_PROP_30DES", 30, 30, 2, 1, 32000, 1, "", new Vector3(571.3317f, -1569.211f, 27.5769f), new Vector3(571.3317f, -1569.211f, 27.5769f), "DYN_MP_30"),
		new PropertyDef(31, "MP_PROP_31", "MP_PROP_31DES", 31, 31, 2, 1, 25000, 1, "", new Vector3(724.9683f, -1191.589f, 23.2793f), new Vector3(724.9683f, -1191.589f, 23.2793f), "DYN_MP_31"),
		new PropertyDef(32, "MP_PROP_32", "MP_PROP_32DES", 32, 32, 6, 1, 80000, 2, "", new Vector3(501.0715f, -1494.16f, 28.289f), new Vector3(501.0715f, -1494.16f, 28.289f), "DYN_MP_32"),
		new PropertyDef(33, "MP_PROP_33", "MP_PROP_33DES", 33, 33, 6, 1, 72500, 2, "", new Vector3(478.0967f, -1547.739f, 28.2826f), new Vector3(478.0967f, -1547.739f, 28.2826f), "DYN_MP_33"),
		new PropertyDef(34, "MP_PROP_34", "MP_PROP_34DES", 3, 34, 10, 0, 200000, 6, "", new Vector3(-1438.141f, -546.4819f, 33.7424f), new Vector3(-1437.538f, -548.4748f, 33.7424f), "DYN_MP_34"),
		new PropertyDef(35, "MP_PROP_35", "MP_PROP_35DES", 4, 35, 10, 0, 335000, 6, "", new Vector3(-916.2685f, -457.9519f, 38.5999f), new Vector3(-926.9868f, -458.9109f, 36.2744f), "DYN_MP_35"),
		new PropertyDef(36, "MP_PROP_36", "MP_PROP_36DES", 4, 36, 10, 0, 319000, 6, "", new Vector3(-916.2685f, -457.9519f, 38.5999f), new Vector3(-926.9868f, -458.9109f, 36.2744f), "DYN_MP_36"),
		new PropertyDef(37, "MP_PROP_37", "MP_PROP_37DES", 4, 37, 10, 0, 304000, 6, "", new Vector3(-916.2685f, -457.9519f, 38.5999f), new Vector3(-926.9868f, -458.9109f, 36.2744f), "DYN_MP_37"),
		new PropertyDef(38, "MP_PROP_38", "MP_PROP_38DES", 5, 38, 10, 0, 235000, 6, "", new Vector3(-49.541f, -581.6407f, 36.1681f), new Vector3(-54.8035f, -583.1857f, 35.8327f), "DYN_MP_38"),
		new PropertyDef(39, "MP_PROP_39", "MP_PROP_39DES", 5, 39, 10, 0, 247000, 6, "", new Vector3(-49.541f, -581.6407f, 36.1681f), new Vector3(-54.8035f, -583.1857f, 35.8327f), "DYN_MP_39"),
		new PropertyDef(40, "MP_PROP_40", "MP_PROP_40DES", 6, 40, 10, 0, 241000, 6, "", new Vector3(-938.8708f, -378.8302f, 37.9613f), new Vector3(-933.3674f, -395.4044f, 37.9613f), "DYN_MP_40"),
		new PropertyDef(41, "MP_PROP_41", "MP_PROP_41DES", 6, 41, 10, 0, 253000, 6, "", new Vector3(-938.8708f, -378.8302f, 37.9613f), new Vector3(-933.3674f, -395.4044f, 37.9613f), "DYN_MP_41"),
		new PropertyDef(42, "MP_PROP_42", "MP_PROP_42DES", 7, 42, 10, 0, 270000, 6, "", new Vector3(-618.4424f, 32.5811f, 42.5305f), new Vector3(-618.4301f, 31.9811f, 42.5303f), "DYN_MP_42"),
		new PropertyDef(43, "MP_PROP_43", "MP_PROP_43DES", 7, 43, 10, 0, 286000, 6, "", new Vector3(-618.4424f, 32.5811f, 42.5305f), new Vector3(-618.4301f, 31.9811f, 42.5303f), "DYN_MP_43"),
		new PropertyDef(44, "MP_PROP_44", "MP_PROP_44DES", 34, 44, 2, 1, 26500, 1, "", new Vector3(-67.0695f, 6429.729f, 30.4383f), new Vector3(-67.0695f, 6429.729f, 30.4383f), "DYN_MP_44"),
		new PropertyDef(45, "MP_PROP_45", "MP_PROP_45DES", 35, 45, 2, 1, 26000, 1, "", new Vector3(-249.6617f, 6235.997f, 30.4891f), new Vector3(-249.6617f, 6235.997f, 30.4891f), "DYN_MP_45"),
		new PropertyDef(46, "MP_PROP_46", "MP_PROP_46DES", 36, 46, 2, 1, 27500, 1, "", new Vector3(2556.83f, 4671.37f, 32.9989f), new Vector3(2556.83f, 4671.37f, 32.9989f), "DYN_MP_46"),
		new PropertyDef(47, "MP_PROP_48", "MP_PROP_48DES", 37, 47, 2, 1, 32000, 1, "", new Vector3(2463.384f, 1585.373f, 31.7201f), new Vector3(2463.384f, 1585.373f, 31.7201f), "DYN_MP_48"),
		new PropertyDef(48, "MP_PROP_49", "MP_PROP_49DES", 38, 48, 2, 1, 31500, 1, "", new Vector3(-2203.834f, 4245.811f, 46.9031f), new Vector3(-2203.834f, 4245.811f, 46.9031f), "DYN_MP_49"),
		new PropertyDef(49, "MP_PROP_50", "MP_PROP_50DES", 39, 49, 2, 1, 29000, 1, "", new Vector3(211.8593f, 2605.902f, 44.9672f), new Vector3(211.8593f, 2605.902f, 44.9672f), "DYN_MP_50"),
		new PropertyDef(50, "MP_PROP_51", "MP_PROP_51DES", 40, 50, 6, 1, 62500, 2, "", new Vector3(187.7611f, 2782.947f, 44.6553f), new Vector3(187.7611f, 2782.947f, 44.6553f), "DYN_MP_51"),
		new PropertyDef(51, "MP_PROP_52", "MP_PROP_52DES", 41, 51, 2, 1, 28000, 1, "", new Vector3(643.8202f, 2787.873f, 40.9563f), new Vector3(643.8202f, 2787.873f, 40.9563f), "DYN_MP_52"),
		new PropertyDef(52, "MP_PROP_57", "MP_PROP_57DES", 42, 52, 6, 1, 65000, 2, "", new Vector3(-1129.377f, 2697.944f, 17.8005f), new Vector3(-1129.377f, 2697.944f, 17.8005f), "DYN_MP_57"),
		new PropertyDef(53, "MP_PROP_59", "MP_PROP_59DES", 43, 53, 6, 1, 75000, 2, "", new Vector3(-7.1931f, -1648.7f, 28.3206f), new Vector3(-7.1931f, -1648.7f, 28.3206f), "DYN_MP_59"),
		new PropertyDef(54, "MP_PROP_60", "MP_PROP_60DES", 44, 54, 10, 1, 105000, 3, "", new Vector3(1026.017f, -2404.073f, 28.72f), new Vector3(1026.017f, -2404.073f, 28.72f), "DYN_MP_60"),
		new PropertyDef(55, "MP_PROP_61", "MP_PROP_61DES", 45, 55, 6, 1, 67500, 2, "", new Vector3(867.3748f, -2233.064f, 29.512f), new Vector3(867.3748f, -2233.064f, 29.512f), "DYN_MP_61"),
		new PropertyDef(56, "MP_PROP_62", "MP_PROP_62DES", 46, 56, 10, 1, 112500, 3, "", new Vector3(-662.9977f, -2375.878f, 12.9198f), new Vector3(-662.9977f, -2375.878f, 12.9198f), "DYN_MP_62"),
		new PropertyDef(57, "MP_PROP_63", "MP_PROP_63DES", 47, 57, 10, 1, 120000, 3, "", new Vector3(-1084.306f, -2237.953f, 12.2685f), new Vector3(-1084.306f, -2237.953f, 12.2685f), "DYN_MP_63"),
		new PropertyDef(58, "MP_PROP_64", "MP_PROP_64DES", 48, 58, 2, 1, 34000, 1, "", new Vector3(-341.5999f, -1471.628f, 29.7515f), new Vector3(-341.5999f, -1471.628f, 29.7515f), "DYN_MP_64"),
		new PropertyDef(59, "MP_PROP_65", "MP_PROP_65DES", 49, 59, 2, 1, 33500, 1, "", new Vector3(-1239.297f, -257.472f, 37.9577f), new Vector3(-1239.297f, -257.472f, 37.9577f), "DYN_MP_65"),
		new PropertyDef(60, "MP_PROP_66", "MP_PROP_66DES", 50, 60, 2, 1, 35000, 1, "", new Vector3(895.2067f, -142.3797f, 75.9438f), new Vector3(895.2067f, -142.3797f, 75.9438f), "DYN_MP_66"),
		new PropertyDef(61, "MP_PROP_67", "MP_PROP_67DES", 1, 61, 10, 0, 175000, 6, "DYN_UPDATEDINT", new Vector3(-773.4775f, 310.6321f, 84.6981f), new Vector3(-774.1072f, 303.6408f, 84.7069f), "DYN_MP_1"),
		new PropertyDef(62, "MP_PROP_68", "MP_PROP_68DES", 3, 62, 10, 0, 175000, 6, "DYN_UPDATEDINT", new Vector3(-1438.141f, -546.4819f, 33.7424f), new Vector3(-1437.538f, -548.4748f, 33.7424f), "DYN_MP_7"),
		new PropertyDef(63, "MP_PROP_69", "MP_PROP_69DES", 6, 63, 10, 0, 175000, 6, "DYN_UPDATEDINT", new Vector3(-938.8708f, -378.8302f, 37.9613f), new Vector3(-933.3674f, -395.4044f, 37.9613f), "DYN_MP_40"),
		new PropertyDef(64, "MP_PROP_70", "MP_PROP_70DES", 7, 64, 10, 0, 175000, 6, "DYN_UPDATEDINT", new Vector3(-618.4424f, 32.5811f, 42.5305f), new Vector3(-618.4301f, 31.9811f, 42.5303f), "DYN_MP_42"),
		new PropertyDef(65, "MP_PROP_71", "MP_PROP_71DES", 5, 65, 10, 0, 175000, 6, "DYN_UPDATEDINT", new Vector3(-49.541f, -581.6407f, 36.1681f), new Vector3(-54.8035f, -583.1857f, 35.8327f), "DYN_MP_38"),
		new PropertyDef(66, "MP_PROP_72", "MP_PROP_72DES", 51, 66, 6, 0, 175000, 5, "", new Vector3(-1405.411f, 526.8572f, 122.8361f), new Vector3(-1409.14f, 534.6944f, 121.9111f), "DYN_MP_72"),
		new PropertyDef(67, "MP_PROP_73", "MP_PROP_73DES", 52, 67, 6, 0, 143000, 5, "", new Vector3(1336.899f, -1578.744f, 53.4443f), new Vector3(1338.163f, -1580.722f, 53.0517f), "DYN_MP_73"),
		new PropertyDef(68, "MP_PROP_74", "MP_PROP_74DES", 53, 68, 6, 0, 155000, 5, "", new Vector3(-104.9801f, 6529.164f, 29.1719f), new Vector3(-108.2526f, 6531.63f, 28.8092f), "DYN_MP_74"),
		new PropertyDef(69, "MP_PROP_75", "MP_PROP_75DES", 54, 69, 6, 0, 165000, 5, "", new Vector3(-302.6793f, 6327.531f, 31.8915f), new Vector3(-774.1072f, 303.6408f, 84.7069f), "DYN_MP_75"),
		new PropertyDef(70, "MP_PROP_76", "MP_PROP_76DES", 55, 70, 2, 0, 121000, 4, "", new Vector3(-14.8944f, 6557.818f, 32.2454f), new Vector3(-12.7249f, 6559.958f, 30.971f), "DYN_MP_76"),
		new PropertyDef(71, "MP_PROP_77", "MP_PROP_77DES", 56, 71, 2, 0, 120000, 4, "", new Vector3(1900.406f, 3772.148f, 31.886f), new Vector3(1901.758f, 3770.143f, 31.7519f), "DYN_MP_77"),
		new PropertyDef(72, "MP_PROP_78", "MP_PROP_78DES", 57, 72, 2, 0, 118000, 4, "", new Vector3(1663.031f, 4776.304f, 41.0075f), new Vector3(1664.526f, 4776.464f, 40.9783f), "DYN_MP_78"),
		new PropertyDef(73, "MP_PROP_83", "MP_PROP_83DES", 58, 73, 10, 0, 800000, 6, "DYN_STILTAPT", new Vector3(-194.9809f, 501.7973f, 132.4774f), new Vector3(-176.7676f, 503.9538f, 135.8529f), "DYN_MP_80"),
		new PropertyDef(74, "MP_PROP_84", "MP_PROP_84DES", 59, 74, 10, 0, 762000, 6, "DYN_STILTAPT", new Vector3(348.275f, 446.7f, 145f), new Vector3(350.0362f, 443.1544f, 146.9524f), "DYN_MP_81"),
		new PropertyDef(75, "MP_PROP_85", "MP_PROP_85DES", 60, 75, 10, 0, 672000, 6, "DYN_STILTAPT", new Vector3(-749.1125f, 616.125f, 140.9f), new Vector3(-751.3826f, 621.3622f, 141.254f), "DYN_MP_82"),
		new PropertyDef(76, "MP_PROP_86", "MP_PROP_86DES", 61, 76, 10, 0, 705000, 6, "DYN_STILTAPT", new Vector3(-692.5033f, 596.4478f, 141.53f), new Vector3(-687.2443f, 597.7927f, 142.6471f), "DYN_MP_83"),
		new PropertyDef(77, "MP_PROP_87", "MP_PROP_87DES", 62, 77, 10, 0, 478000, 6, "DYN_STILTAPT", new Vector3(122.4f, 568.4f, 183.1f), new Vector3(118.369f, 569.6913f, 183.3575f), "DYN_MP_84"),
		new PropertyDef(78, "MP_PROP_89", "MP_PROP_89DES", 63, 78, 10, 0, 608000, 6, "DYN_STILTAPT", new Vector3(-558.1771f, 669.1576f, 143.5971f), new Vector3(-558.2228f, 664.6216f, 144.4907f), "DYN_MP_85"),
		new PropertyDef(79, "MP_PROP_90", "MP_PROP_90DES", 64, 79, 10, 0, 525000, 6, "DYN_STILTAPT", new Vector3(-731.0388f, 593.46f, 140.6234f), new Vector3(-732.5507f, 594.9288f, 141.064f), "DYN_MP_86"),
		new PropertyDef(80, "MP_PROP_92", "MP_PROP_92DES", 65, 80, 10, 0, 571000, 6, "DYN_STILTAPT", new Vector3(-849.8375f, 702.65f, 147.325f), new Vector3(-853.3578f, 697.1407f, 147.8176f), "DYN_MP_87"),
		new PropertyDef(81, "MP_PROP_94", "MP_PROP_94DES", 66, 81, 10, 0, 449000, 6, "DYN_STILTAPT", new Vector3(-1302.448f, 455.2224f, 96.771f), new Vector3(-1295.008f, 456.3158f, 96.1681f), "DYN_MP_89"),
		new PropertyDef(82, "MP_PROP_95", "MP_PROP_95DES", 67, 82, 10, 0, 727000, 6, "DYN_STILTAPT", new Vector3(368.8f, 432.8f, 144.6f), new Vector3(372.453f, 431.8328f, 143.7681f), "DYN_MP_90"),
		new PropertyDef(83, "MP_PROP_79", "MP_PROP_79DES", 1, 83, 10, 0, 985000, 6, "DYN_CUSTOMAPT", new Vector3(-773.4775f, 310.6321f, 84.6981f), new Vector3(-774.1072f, 303.6408f, 84.7069f), "DYN_MP_91"),
		new PropertyDef(84, "MP_PROP_80", "MP_PROP_80DES", 1, 84, 10, 0, 905000, 6, "DYN_CUSTOMAPT", new Vector3(-773.4775f, 310.6321f, 84.6981f), new Vector3(-774.1072f, 303.6408f, 84.7069f), "DYN_MP_92"),
		new PropertyDef(85, "MP_PROP_81", "MP_PROP_81DES", 1, 85, 10, 0, 1100000, 6, "DYN_CUSTOMAPT", new Vector3(-773.4775f, 310.6321f, 84.6981f), new Vector3(-774.1072f, 303.6408f, 84.7069f), "DYN_MP_93")
	};

	private static readonly InteriorDef[] interiors = new InteriorDef[58]
	{
		new InteriorDef(1, new Vector3(-794.9184f, 339.6266f, 200.4135f), 180f, 1, new Vector3(-794.9184f, 339.6266f, 200.4135f), 180f, 0),
		new InteriorDef(2, new Vector3(-761.0982f, 317.6259f, 169.5963f), 0f, 1, new Vector3(-794.9184f, 339.6266f, 200.4135f), 180f, 0),
		new InteriorDef(3, new Vector3(-761.1888f, 317.6295f, 216.0503f), 0f, 1, new Vector3(-794.9184f, 339.6266f, 200.4135f), 180f, 0),
		new InteriorDef(4, new Vector3(-795.3856f, 340.0188f, 152.7941f), 180f, 1, new Vector3(-794.9184f, 339.6266f, 200.4135f), 180f, 0),
		new InteriorDef(5, new Vector3(-258.1807f, -950.6853f, 70.0239f), 70f, 1, new Vector3(-794.9184f, 339.6266f, 200.4135f), 180f, 0),
		new InteriorDef(6, new Vector3(-285.0051f, -957.6552f, 85.3035f), -110f, 1, new Vector3(-794.9184f, 339.6266f, 200.4135f), 180f, 0),
		new InteriorDef(7, new Vector3(-1471.882f, -530.7484f, 62.34918f), -145f, 1, new Vector3(-794.9184f, 339.6266f, 200.4135f), 180f, 0),
		new InteriorDef(8, new Vector3(342.8157f, -997.4288f, -100f), 0f, 8, new Vector3(342.8157f, -997.4288f, -100f), 0f, 0),
		new InteriorDef(9, new Vector3(342.8157f, -997.4288f, -100f), 0f, 8, new Vector3(342.8157f, -997.4288f, -100f), 0f, 0),
		new InteriorDef(10, new Vector3(342.8157f, -997.4288f, -100f), 0f, 8, new Vector3(342.8157f, -997.4288f, -100f), 0f, 0),
		new InteriorDef(11, new Vector3(342.8157f, -997.4288f, -100f), 0f, 8, new Vector3(342.8157f, -997.4288f, -100f), 0f, 0),
		new InteriorDef(12, new Vector3(342.8157f, -997.4288f, -100f), 0f, 8, new Vector3(342.8157f, -997.4288f, -100f), 0f, 0),
		new InteriorDef(13, new Vector3(342.8157f, -997.4288f, -100f), 0f, 8, new Vector3(342.8157f, -997.4288f, -100f), 0f, 0),
		new InteriorDef(14, new Vector3(342.8157f, -997.4288f, -100f), 0f, 8, new Vector3(342.8157f, -997.4288f, -100f), 0f, 0),
		new InteriorDef(15, new Vector3(342.8157f, -997.4288f, -100f), 0f, 8, new Vector3(342.8157f, -997.4288f, -100f), 0f, 0),
		new InteriorDef(16, new Vector3(342.8157f, -997.4288f, -100f), 0f, 8, new Vector3(342.8157f, -997.4288f, -100f), 0f, 0),
		new InteriorDef(17, new Vector3(260.3297f, -997.4288f, -100f), 0f, 17, new Vector3(260.3297f, -997.4288f, -100f), 0f, 0),
		new InteriorDef(18, new Vector3(260.3297f, -997.4288f, -100f), 0f, 17, new Vector3(260.3297f, -997.4288f, -100f), 0f, 0),
		new InteriorDef(19, new Vector3(260.3297f, -997.4288f, -100f), 0f, 17, new Vector3(260.3297f, -997.4288f, -100f), 0f, 0),
		new InteriorDef(20, new Vector3(260.3297f, -997.4288f, -100f), 0f, 17, new Vector3(260.3297f, -997.4288f, -100f), 0f, 0),
		new InteriorDef(21, new Vector3(260.3297f, -997.4288f, -100f), 0f, 17, new Vector3(260.3297f, -997.4288f, -100f), 0f, 0),
		new InteriorDef(22, new Vector3(260.3297f, -997.4288f, -100f), 0f, 17, new Vector3(260.3297f, -997.4288f, -100f), 0f, 0),
		new InteriorDef(23, new Vector3(260.3297f, -997.4288f, -100f), 0f, 17, new Vector3(260.3297f, -997.4288f, -100f), 0f, 0),
		new InteriorDef(34, new Vector3(-1471.882f, -530.7484f, 49.72156f), -145f, -1, new Vector3(-794.9184f, 339.6266f, 200.4135f), 180f, 0),
		new InteriorDef(35, new Vector3(-885.3702f, -451.4775f, 119.327f), 27.55617f, -1, new Vector3(-794.9184f, 339.6266f, 200.4135f), 180f, 0),
		new InteriorDef(36, new Vector3(-913.0385f, -438.4284f, 114.3997f), -153.3093f, -1, new Vector3(-794.9184f, 339.6266f, 200.4135f), 180f, 0),
		new InteriorDef(37, new Vector3(-892.5499f, -430.4789f, 88.25368f), 116.9193f, -1, new Vector3(-794.9184f, 339.6266f, 200.4135f), 180f, 0),
		new InteriorDef(38, new Vector3(-35.0462f, -576.317f, 82.90739f), 160f, -1, new Vector3(-794.9184f, 339.6266f, 200.4135f), 180f, 0),
		new InteriorDef(39, new Vector3(-10.3788f, -590.7431f, 93.02542f), 70f, -1, new Vector3(-794.9184f, 339.6266f, 200.4135f), 180f, 0),
		new InteriorDef(40, new Vector3(-900.6311f, -376.7462f, 78.27306f), 26.92611f, -1, new Vector3(-794.9184f, 339.6266f, 200.4135f), 180f, 0),
		new InteriorDef(41, new Vector3(-929.483f, -374.5104f, 102.2329f), -152.5531f, -1, new Vector3(-794.9184f, 339.6266f, 200.4135f), 180f, 0),
		new InteriorDef(42, new Vector3(-617.1647f, 64.6042f, 100.8196f), 180f, -1, new Vector3(-794.9184f, 339.6266f, 200.4135f), 180f, 0),
		new InteriorDef(43, new Vector3(-584.2015f, 42.7133f, 86.4187f), 0f, -1, new Vector3(-794.9184f, 339.6266f, 200.4135f), 180f, 0),
		new InteriorDef(61, new Vector3(-778.5056f, 332.3779f, 212.1968f), 90f, 61, new Vector3(-778.5056f, 332.3779f, 212.1968f), 90f, 1),
		new InteriorDef(62, new Vector3(-1463.15f, -540.2369f, 74.2439f), -145f, 61, new Vector3(-778.5056f, 332.3779f, 212.1968f), 90f, 1),
		new InteriorDef(63, new Vector3(-914.4202f, -375.8189f, 114.4743f), -63f, 61, new Vector3(-778.5056f, 332.3779f, 212.1968f), 90f, 1),
		new InteriorDef(64, new Vector3(-609.5665f, 50.2203f, 98.3998f), -90f, 61, new Vector3(-778.5056f, 332.3779f, 212.1968f), 90f, 1),
		new InteriorDef(65, new Vector3(-22.2487f, -589.1461f, 80.2305f), 69.88f, 61, new Vector3(-778.5056f, 332.3779f, 212.1968f), 90f, 1),
		new InteriorDef(66, new Vector3(342.8157f, -997.4288f, -100f), 0f, 8, new Vector3(342.8157f, -997.4288f, -100f), 0f, 0),
		new InteriorDef(67, new Vector3(342.8157f, -997.4288f, -100f), 0f, 8, new Vector3(342.8157f, -997.4288f, -100f), 0f, 0),
		new InteriorDef(68, new Vector3(342.8157f, -997.4288f, -100f), 0f, 8, new Vector3(342.8157f, -997.4288f, -100f), 0f, 0),
		new InteriorDef(69, new Vector3(342.8157f, -997.4288f, -100f), 0f, 8, new Vector3(342.8157f, -997.4288f, -100f), 0f, 0),
		new InteriorDef(70, new Vector3(260.3297f, -997.4288f, -100f), 0f, 17, new Vector3(260.3297f, -997.4288f, -100f), 0f, 0),
		new InteriorDef(71, new Vector3(260.3297f, -997.4288f, -100f), 0f, 17, new Vector3(260.3297f, -997.4288f, -100f), 0f, 0),
		new InteriorDef(72, new Vector3(260.3297f, -997.4288f, -100f), 0f, 17, new Vector3(260.3297f, -997.4288f, -100f), 0f, 0),
		new InteriorDef(73, new Vector3(-171.3969f, 494.2671f, 134.4935f), 11f, 73, new Vector3(-171.3969f, 494.2671f, 134.4935f), 11f, 2),
		new InteriorDef(74, new Vector3(339.4982f, 434.0887f, 146.2206f), -63.5f, 73, new Vector3(-171.3969f, 494.2671f, 134.4935f), 11f, 2),
		new InteriorDef(75, new Vector3(-761.3884f, 615.7333f, 140.9805f), -71.5f, 73, new Vector3(-171.3969f, 494.2671f, 134.4935f), 11f, 2),
		new InteriorDef(76, new Vector3(-678.1752f, 591.0076f, 142.2196f), 40.5f, 73, new Vector3(-171.3969f, 494.2671f, 134.4935f), 11f, 2),
		new InteriorDef(77, new Vector3(120.0541f, 553.793f, 181.0943f), 6f, 77, new Vector3(120.0541f, 553.793f, 181.0943f), 6f, 3),
		new InteriorDef(78, new Vector3(-571.4039f, 655.2008f, 142.6293f), -14.5f, 77, new Vector3(120.0541f, 553.793f, 181.0943f), 6f, 3),
		new InteriorDef(79, new Vector3(-742.2565f, 587.6547f, 143.0577f), -29f, 77, new Vector3(120.0541f, 553.793f, 181.0943f), 6f, 3),
		new InteriorDef(80, new Vector3(-857.2222f, 685.051f, 149.6502f), 4.5f, 77, new Vector3(120.0541f, 553.793f, 181.0943f), 6f, 3),
		new InteriorDef(81, new Vector3(-1287.65f, 443.2707f, 94.6919f), 0f, 77, new Vector3(120.0541f, 553.793f, 181.0943f), 6f, 3),
		new InteriorDef(82, new Vector3(374.2012f, 416.9688f, 142.6977f), -14f, 77, new Vector3(120.0541f, 553.793f, 181.0943f), 6f, 3),
		new InteriorDef(83, new Vector3(-787.7805f, 334.9232f, 186.1134f), 90f, 83, new Vector3(-787.7805f, 334.9232f, 186.1134f), 90f, 4),
		new InteriorDef(84, new Vector3(-787.7805f, 334.9232f, 215.8384f), 90f, 83, new Vector3(-787.7805f, 334.9232f, 186.1134f), 90f, 4),
		new InteriorDef(85, new Vector3(-773.2258f, 322.8252f, 194.8862f), -90f, 83, new Vector3(-787.7805f, 334.9232f, 186.1134f), 90f, 4)
	};

	private static readonly GarageDef[] garages = new GarageDef[3]
	{
		new GarageDef(2, new Vector3(173.1406f, -1008.099f, -99.9999f), 343.276f, new Vector3(172.7787f, -1003.21f, -99.9999f), new Vector3(179.0661f, -1003.424f, -100.0622f), new Vector3(179.089f, -1006.223f, -97.24995f), new SlotDef[2]
		{
			new SlotDef(new Vector3(171.4693f, -1003.677f, -99.9999f), 178.4085f),
			new SlotDef(new Vector3(175.2003f, -1003.816f, -99.9999f), 178.4085f)
		}),
		new GarageDef(6, new Vector3(206.1946f, -1006.424f, -99.999f), 11.222f, new Vector3(198.6071f, -1000.536f, -100f), new Vector3(207.8867f, -999.075f, -100.25f), new Vector3(207.0936f, -999.0939f, -97.49996f), new SlotDef[6]
		{
			new SlotDef(new Vector3(193.1573f, -1003.332f, -99.9999f), 0.0168f),
			new SlotDef(new Vector3(196.6948f, -1003.332f, -99.9999f), 0.0168f),
			new SlotDef(new Vector3(200.1865f, -1003.332f, -99.9999f), 0.0168f),
			new SlotDef(new Vector3(203.8078f, -1003.332f, -99.9999f), 0.0168f),
			new SlotDef(new Vector3(193.5414f, -997.6031f, -99.9999f), 211.0307f),
			new SlotDef(new Vector3(198.0267f, -997.2191f, -99.9999f), 206.5741f)
		}),
		new GarageDef(10, new Vector3(229.2159f, -1005.104f, -99.9999f), 352.7715f, new Vector3(227.8602f, -991.1093f, -99.9999f), new Vector3(237.9517f, -1004.842f, -100.2499f), new Vector3(239.1281f, -1004.828f, -97.26435f), new SlotDef[10]
		{
			new SlotDef(new Vector3(224.3354f, -980.8477f, -99.9999f), 241.3985f),
			new SlotDef(new Vector3(224.3354f, -986.3477f, -99.9999f), 241.3985f),
			new SlotDef(new Vector3(224.3354f, -991.8477f, -99.9999f), 241.3985f),
			new SlotDef(new Vector3(224.3354f, -997.3477f, -99.9999f), 241.3985f),
			new SlotDef(new Vector3(224.3354f, -1002.848f, -99.9999f), 241.3985f),
			new SlotDef(new Vector3(232.6471f, -980.8477f, -99.9999f), 116.3088f),
			new SlotDef(new Vector3(232.6471f, -986.3477f, -99.9999f), 116.3088f),
			new SlotDef(new Vector3(232.6471f, -991.8477f, -99.9999f), 116.3088f),
			new SlotDef(new Vector3(232.6471f, -997.3477f, -99.9999f), 116.3088f),
			new SlotDef(new Vector3(232.6471f, -1002.848f, -99.9999f), 116.3088f)
		})
	};

	public static IReadOnlyList<PropertyDef> All => props;

	public static PropertyDef Get(int id)
	{
		return props.FirstOrDefault((PropertyDef p) => p.Id == id);
	}

	public static GarageDef Garage(int size)
	{
		return garages.FirstOrDefault((GarageDef g) => g.Size == size) ?? garages[0];
	}

	public static InteriorDef Interior(int type)
	{
		return interiors.FirstOrDefault((InteriorDef i) => i.Type == type);
	}

	public static string Text(string label)
	{
		if (!Function.Call<bool>(Hash.DOES_TEXT_LABEL_EXIST, label))
		{
			return label;
		}
		return Function.Call<string>(Hash.GET_FILENAME_FOR_AUDIO_CONVERSATION, label);
	}

	public static bool Point(InteriorDef it, int point, out Vector3 pos, out float heading)
	{
		if (cache.TryGetValue((it.Type, point), out var value))
		{
			(pos, heading) = value;
			return true;
		}
		pos = Vector3.Zero;
		heading = 0f;
		OutputArgument outputArgument = new OutputArgument();
		OutputArgument outputArgument2 = new OutputArgument();
		bool flag;
		try
		{
			flag = Function.Call<bool>(Hash.GET_BASE_ELEMENT_LOCATION_FROM_METADATA_BLOCK, outputArgument, outputArgument2, point, it.Meta);
		}
		catch (Exception ex)
		{
			Log.Write("Property: metadata point failed: " + ex.Message);
			return false;
		}
		if (!flag)
		{
			return false;
		}
		Vector3 result = outputArgument.GetResult<Vector3>();
		Vector3 result2 = outputArgument2.GetResult<Vector3>();
		if (result == Vector3.Zero)
		{
			return false;
		}
		Vector3 v = Rotate(result - it.BaseOrigin, 0f - it.BaseHeading);
		v = Rotate(v, it.Heading);
		pos = it.Origin + v;
		heading = result2.Z - it.BaseHeading + it.Heading;
		cache[(it.Type, point)] = (pos, heading);
		return true;
	}

	private static Vector3 Rotate(Vector3 v, float degrees)
	{
		double num = (double)degrees * Math.PI / 180.0;
		float num2 = (float)Math.Sin(num);
		float num3 = (float)Math.Cos(num);
		return new Vector3(v.X * num3 - v.Y * num2, v.X * num2 + v.Y * num3, v.Z);
	}

	private static Vector3 Inward(Vector3 door, Vector3 inside)
	{
		Vector3 vector = new Vector3(inside.X - door.X, inside.Y - door.Y, 0f);
		float num = vector.Length();
		if (!(num < 0.01f))
		{
			return door + vector / num * Math.Min(0.8f, num);
		}
		return door;
	}

	private static Vector3 DoorFloor(Vector3 a, Vector3 b)
	{
		return new Vector3((a.X + b.X) / 2f, (a.Y + b.Y) / 2f, Math.Min(a.Z, b.Z));
	}

	public static bool ApartmentPoints(PropertyDef p, out Vector3 spawn, out float heading, out Vector3 exit)
	{
		spawn = (exit = Vector3.Zero);
		heading = 0f;
		InteriorDef interiorDef = Interior(p.Type);
		if (interiorDef == null)
		{
			return false;
		}
		if (fixedLayouts.TryGetValue(interiorDef.Base, out (Vector3, float, Vector3, Vector3) value))
		{
			spawn = value.Item1;
			heading = value.Item2;
			exit = Inward(DoorFloor(value.Item3, value.Item4), spawn);
			return true;
		}
		bool num = Point(interiorDef, 6, out spawn, out heading);
		Vector3 pos;
		float heading2;
		Vector3 pos2;
		bool flag = Point(interiorDef, 1, out pos, out heading2) & Point(interiorDef, 2, out pos2, out heading2);

		bool spawnBad = false;
		if (num && spawn.DistanceTo(interiorDef.Origin) > 80f)
		{
			if (badLogged.Add(p.Type))
			{
				Log.Write($"Property: type {p.Type} spawn point {spawn} is {spawn.DistanceTo(interiorDef.Origin):0} m from the interior {interiorDef.Origin} - using the door instead.");
			}
			num = false;
			spawnBad = true;
		}
		if (flag && (pos.DistanceTo(interiorDef.Origin) > 80f || pos2.DistanceTo(interiorDef.Origin) > 80f))
		{
			if (badLogged.Add(1000 + p.Type))
			{
				Log.Write($"Property: type {p.Type} door points are too far from the interior {interiorDef.Origin}.");
			}
			flag = false;
		}
		if (flag)
		{
			exit = DoorFloor(pos, pos2);
		}
		if (num && flag)
		{
			exit = Inward(exit, spawn);
		}
		if (!num && flag)
		{
			spawn = exit;
			heading = interiorDef.Heading;
			if (spawnBad)
			{

				Vector3 d = new Vector3(interiorDef.Origin.X - exit.X, interiorDef.Origin.Y - exit.Y, 0f);
				float len = d.Length();
				if (len > 0.5f)
				{
					Vector3 u = d / len;
					spawn = new Vector3(exit.X + u.X * 1.5f, exit.Y + u.Y * 1.5f, exit.Z + 1f);
					heading = (float)(Math.Atan2(-u.X, u.Y) * 180.0 / Math.PI);
				}
				else
				{
					spawn = new Vector3(exit.X, exit.Y, exit.Z + 1f);
				}
				num = true;
			}
		}
		if (num && !flag)
		{
			exit = spawn;
		}
		if (!num && !flag)
		{
			Log.Write($"Property: no metadata points for interior type {p.Type} (meta {interiorDef.Meta}).");
		}
		return num || flag;
	}
}
