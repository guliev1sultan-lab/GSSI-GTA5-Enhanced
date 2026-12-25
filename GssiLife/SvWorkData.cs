using System;
using GTA.Math;

namespace GssiLife;

internal static class SvWorkData
{
	internal static readonly Vector3[][] RampedCrates = new Vector3[4][]
	{
		new Vector3[60]
		{
			new Vector3(-884.129f, -2461.6365f, 16.3888f),
			new Vector3(1388.602f, -2217.8877f, 65.0995f),
			new Vector3(-783.6414f, -2058.386f, 11.9458f),
			new Vector3(865.3986f, -2356.4995f, 30.5205f),
			new Vector3(377.3467f, -2146.4224f, 16.6211f),
			new Vector3(-699.3919f, -1294.6964f, 15.5f),
			new Vector3(830.4626f, -1937.264f, 29.3197f),
			new Vector3(-1107.4847f, -1968.0029f, 16.1356f),
			new Vector3(512.5564f, -1836.8092f, 29.7203f),
			new Vector3(475.3855f, -1789.9677f, 30.4411f),
			new Vector3(302.7302f, -1772.3411f, 30.9751f),
			new Vector3(483.9517f, -1705.5751f, 31.6185f),
			new Vector3(219.594f, -1679.0111f, 30.9113f),
			new Vector3(1155.7572f, -1638.6787f, 38.8362f),
			new Vector3(185.591f, -1628.5741f, 30.9805f),
			new Vector3(-1210.6296f, -1524.1366f, 7.7f),
			new Vector3(-1311.3925f, -1513.9083f, 6.012f),
			new Vector3(132.1206f, -1497.571f, 32.3326f),
			new Vector3(-123.2601f, -1413.9596f, 34.0565f),
			new Vector3(820.6632f, -1281.6185f, 27.4448f),
			new Vector3(-1442.3508f, -1044.0405f, 7.1286f),
			new Vector3(1128.9751f, -1241.7692f, 23.4315f),
			new Vector3(-1148.1545f, -1227.2704f, 8.542f),
			new Vector3(-183.7f, -1124.9f, 25.6581f),
			new Vector3(278.6868f, -1121.4646f, 32.679f),
			new Vector3(-32.9889f, -1074.7113f, 30.3181f),
			new Vector3(278.3488f, -1067.9758f, 32.679f),
			new Vector3(-91.7617f, -1061.048f, 30.0739f),
			new Vector3(260.0661f, -990.4756f, 31.4824f),
			new Vector3(519.9556f, -978.7725f, 29.5889f),
			new Vector3(215.1326f, -937.5717f, 33.7048f),
			new Vector3(-558.1499f, -881.1689f, 29.3734f),
			new Vector3(23.5342f, -730.9727f, 46.3384f),
			new Vector3(-490.6079f, -702.0991f, 36.4509f),
			new Vector3(-1472.8556f, -696.6291f, 28.9732f),
			new Vector3(1142.3867f, -667.1762f, 60.4279f),
			new Vector3(930.7209f, -528.8072f, 62.3513f),
			new Vector3(-1470.8527f, -512.7974f, 33.6377f),
			new Vector3(-1386.1915f, -520.6139f, 33.7328f),
			new Vector3(1115.7288f, -393.6584f, 71.4484f),
			new Vector3(7.8926f, -211.6104f, 55.1478f),
			new Vector3(1049.4952f, -377.6323f, 69.8177f),
			new Vector3(-1627.0403f, -370.5471f, 50.0509f),
			new Vector3(-964.8293f, -358.969f, 38.7358f),
			new Vector3(814.0959f, -289.8889f, 68.2215f),
			new Vector3(-1560.9625f, -243.8771f, 53.1283f),
			new Vector3(-1294.9253f, 285.6244f, 68.4069f),
			new Vector3(-1238.4667f, -271.3769f, 42.2982f),
			new Vector3(-564.8177f, 92.1737f, 65.2417f),
			new Vector3(-799.7658f, -99.3633f, 41.4159f),
			new Vector3(389.5801f, -76.1132f, 70.4412f),
			new Vector3(242.7725f, 105.7245f, 96.7196f),
			new Vector3(-242.2484f, 310.5102f, 94.8556f),
			new Vector3(-549.8729f, 317.6168f, 85.912f),
			new Vector3(1204.0059f, 350.4988f, 84.077f),
			new Vector3(895.7036f, 503.7084f, 124.5727f),
			new Vector3(-1964.221f, 647.5505f, 126.2289f),
			new Vector3(1354.6415f, -1691.9551f, 63.2196f),
			new Vector3(-1505.9329f, 1509.1516f, 116.9128f),
			new Vector3(-539.5449f, -1811.7135f, 26.7263f)
		},
		new Vector3[60]
		{
			new Vector3(-884.129f, -2461.6365f, 16.3888f),
			new Vector3(1388.602f, -2217.8877f, 65.0995f),
			new Vector3(-783.6414f, -2058.386f, 11.9458f),
			new Vector3(865.3986f, -2356.4995f, 30.5205f),
			new Vector3(377.3467f, -2146.4224f, 16.6211f),
			new Vector3(-699.3919f, -1294.6964f, 15.5f),
			new Vector3(830.4626f, -1937.264f, 29.3197f),
			new Vector3(-1107.4847f, -1968.0029f, 16.1356f),
			new Vector3(512.5564f, -1836.8092f, 29.7203f),
			new Vector3(475.3855f, -1789.9677f, 30.4411f),
			new Vector3(302.7302f, -1772.3411f, 30.9751f),
			new Vector3(483.9517f, -1705.5751f, 31.6185f),
			new Vector3(219.594f, -1679.0111f, 30.9113f),
			new Vector3(1155.7572f, -1638.6787f, 38.8362f),
			new Vector3(185.591f, -1628.5741f, 30.9805f),
			new Vector3(-1210.6296f, -1524.1366f, 7.7f),
			new Vector3(-1311.3925f, -1513.9083f, 6.012f),
			new Vector3(132.1206f, -1497.571f, 32.3326f),
			new Vector3(-123.2601f, -1413.9596f, 34.0565f),
			new Vector3(820.6632f, -1281.6185f, 27.4448f),
			new Vector3(-1442.3508f, -1044.0405f, 7.1286f),
			new Vector3(1128.9751f, -1241.7692f, 23.4315f),
			new Vector3(-1148.1545f, -1227.2704f, 8.542f),
			new Vector3(-183.7f, -1124.9f, 25.6581f),
			new Vector3(278.6868f, -1121.4646f, 32.679f),
			new Vector3(-32.9889f, -1074.7113f, 30.3181f),
			new Vector3(278.3488f, -1067.9758f, 32.679f),
			new Vector3(-91.7617f, -1061.048f, 30.0739f),
			new Vector3(260.0661f, -990.4756f, 31.4824f),
			new Vector3(519.9556f, -978.7725f, 29.5889f),
			new Vector3(215.1326f, -937.5717f, 33.7048f),
			new Vector3(-558.1499f, -881.1689f, 29.3734f),
			new Vector3(23.5342f, -730.9727f, 46.3384f),
			new Vector3(-490.6079f, -702.0991f, 36.4509f),
			new Vector3(-1472.8556f, -696.6291f, 28.9732f),
			new Vector3(1142.3867f, -667.1762f, 60.4279f),
			new Vector3(930.7209f, -528.8072f, 62.3513f),
			new Vector3(-1470.8527f, -512.7974f, 33.6377f),
			new Vector3(-1386.1915f, -520.6139f, 33.7328f),
			new Vector3(1115.7288f, -393.6584f, 71.4484f),
			new Vector3(7.8926f, -211.6104f, 55.1478f),
			new Vector3(1049.4952f, -377.6323f, 69.8177f),
			new Vector3(-1627.0403f, -370.5471f, 50.0509f),
			new Vector3(-964.8293f, -358.969f, 38.7358f),
			new Vector3(814.0959f, -289.8889f, 68.2215f),
			new Vector3(-1560.9625f, -243.8771f, 53.1283f),
			new Vector3(-1294.9253f, 285.6244f, 68.4069f),
			new Vector3(-1238.4667f, -271.3769f, 42.2982f),
			new Vector3(-564.8177f, 92.1737f, 65.2417f),
			new Vector3(-799.7658f, -99.3633f, 41.4159f),
			new Vector3(389.5801f, -76.1132f, 70.4412f),
			new Vector3(242.7725f, 105.7245f, 96.7196f),
			new Vector3(-242.2484f, 310.5102f, 94.8556f),
			new Vector3(-549.8729f, 317.6168f, 85.912f),
			new Vector3(1204.0059f, 350.4988f, 84.077f),
			new Vector3(895.7036f, 503.7084f, 124.5727f),
			new Vector3(-1964.221f, 647.5505f, 126.2289f),
			new Vector3(1354.6415f, -1691.9551f, 63.2196f),
			new Vector3(-1505.9329f, 1509.1516f, 116.9128f),
			new Vector3(-539.5449f, -1811.7135f, 26.7263f)
		},
		new Vector3[60]
		{
			new Vector3(2542.7483f, 2595.642f, 40.081f),
			new Vector3(2355.1401f, 2614.22f, 49.9945f),
			new Vector3(315.4605f, 2619.0728f, 46.9956f),
			new Vector3(2757.8708f, 2804.4783f, 43.3754f),
			new Vector3(2196.2979f, 3310.1323f, 49.3884f),
			new Vector3(429.6685f, 2990.6665f, 43.6215f),
			new Vector3(1981.2336f, 3057.6785f, 48.9214f),
			new Vector3(2395.9172f, 3126.502f, 50.6233f),
			new Vector3(2033.2766f, 3185.568f, 47.6471f),
			new Vector3(1690.9987f, 3287.097f, 43.594f),
			new Vector3(2043.3007f, 3434.4324f, 45.0571f),
			new Vector3(389.6534f, 3572.5396f, 37.5284f),
			new Vector3(1123.8234f, 2638.6135f, 41.4673f),
			new Vector3(1612.1627f, 3625.136f, 37.3557f),
			new Vector3(99.2937f, 3601.8948f, 40.6623f),
			new Vector3(962.5332f, 3617.8655f, 35.103f),
			new Vector3(1434.7485f, 3637.5234f, 37.5076f),
			new Vector3(1780.9332f, 3637.9521f, 37.1028f),
			new Vector3(916.1602f, 3644.2214f, 34.5831f),
			new Vector3(6.8871f, 3664.9165f, 41.6757f),
			new Vector3(1502.7505f, 3676.944f, 36.3393f),
			new Vector3(1615.577f, 3711.3574f, 36.7999f),
			new Vector3(1664.5806f, 3744.8848f, 37.2669f),
			new Vector3(1939.6931f, 3804.2378f, 34.659f),
			new Vector3(1765.1627f, 3821.1409f, 36.6964f),
			new Vector3(2411.949f, 4023.6746f, 39.2148f),
			new Vector3(2444.6055f, 4063.52f, 41.1269f),
			new Vector3(2888.636f, 4400.3315f, 53.2232f),
			new Vector3(2704.61f, 4131.3213f, 45.4841f),
			new Vector3(2639.831f, 4243.086f, 47.2446f),
			new Vector3(2566.19f, 4280.0737f, 44.1902f),
			new Vector3(2705.0442f, 4312.973f, 48.2157f),
			new Vector3(2669.0083f, 3288.264f, 57.3048f),
			new Vector3(1334.899f, 4358.5693f, 46.2141f),
			new Vector3(2661.385f, 3465.4824f, 57.6237f),
			new Vector3(2870.0603f, 4725.0806f, 53.1496f),
			new Vector3(1972.024f, 4623.1143f, 43.4442f),
			new Vector3(1729.678f, 4679.675f, 45.9855f),
			new Vector3(2578.5547f, 4649.438f, 35.7095f),
			new Vector3(2416.392f, 4759.0215f, 37.5386f),
			new Vector3(2258.5283f, 4833.385f, 43.1482f),
			new Vector3(2249.8591f, 4909.754f, 44.268f),
			new Vector3(1502.656f, 3587.4749f, 37.9929f),
			new Vector3(2484.379f, 4965.4194f, 47.2151f),
			new Vector3(2405.1316f, 5015.985f, 48.4436f),
			new Vector3(1870.4414f, 5061.5054f, 55.113f),
			new Vector3(2478.6697f, 3446.1824f, 53.1455f),
			new Vector3(-768.6166f, 5515.5366f, 35.467f),
			new Vector3(2222.1926f, 5577.2456f, 56.2788f),
			new Vector3(-691.2645f, 5807.9824f, 18.6575f),
			new Vector3(-324.117f, 6075.616f, 33.2181f),
			new Vector3(-28.6278f, 6310.6406f, 32.794f),
			new Vector3(-361.2877f, 6336.182f, 32.0231f),
			new Vector3(-240.5627f, 6365.8706f, 34.321f),
			new Vector3(753.9541f, 6457.603f, 34.358f),
			new Vector3(363.0958f, 6466.3276f, 32.4979f),
			new Vector3(-230.8488f, 6444.342f, 33.5411f),
			new Vector3(82.8883f, 6646.875f, 34.7327f),
			new Vector3(443.3742f, 6504.9556f, 31.1201f),
			new Vector3(340.1482f, 6613.417f, 31.7586f)
		},
		new Vector3[60]
		{
			new Vector3(2542.7483f, 2595.642f, 40.081f),
			new Vector3(2355.1401f, 2614.22f, 49.9945f),
			new Vector3(315.4605f, 2619.0728f, 46.9956f),
			new Vector3(2757.8708f, 2804.4783f, 43.3754f),
			new Vector3(2196.2979f, 3310.1323f, 49.3884f),
			new Vector3(429.6685f, 2990.6665f, 43.6215f),
			new Vector3(1981.2336f, 3057.6785f, 48.9214f),
			new Vector3(2395.9172f, 3126.502f, 50.6233f),
			new Vector3(2033.2766f, 3185.568f, 47.6471f),
			new Vector3(1690.9987f, 3287.097f, 43.594f),
			new Vector3(2043.3007f, 3434.4324f, 45.0571f),
			new Vector3(389.6534f, 3572.5396f, 37.5284f),
			new Vector3(1123.8234f, 2638.6135f, 41.4673f),
			new Vector3(1612.1627f, 3625.136f, 37.3557f),
			new Vector3(99.2937f, 3601.8948f, 40.6623f),
			new Vector3(962.5332f, 3617.8655f, 35.103f),
			new Vector3(1434.7485f, 3637.5234f, 37.5076f),
			new Vector3(1780.9332f, 3637.9521f, 37.1028f),
			new Vector3(916.1602f, 3644.2214f, 34.5831f),
			new Vector3(6.8871f, 3664.9165f, 41.6757f),
			new Vector3(1502.7505f, 3676.944f, 36.3393f),
			new Vector3(1615.577f, 3711.3574f, 36.7999f),
			new Vector3(1664.5806f, 3744.8848f, 37.2669f),
			new Vector3(1939.6931f, 3804.2378f, 34.659f),
			new Vector3(1765.1627f, 3821.1409f, 36.6964f),
			new Vector3(2411.949f, 4023.6746f, 39.2148f),
			new Vector3(2444.6055f, 4063.52f, 41.1269f),
			new Vector3(2888.636f, 4400.3315f, 53.2232f),
			new Vector3(2704.61f, 4131.3213f, 45.4841f),
			new Vector3(2639.831f, 4243.086f, 47.2446f),
			new Vector3(2566.19f, 4280.0737f, 44.1902f),
			new Vector3(2705.0442f, 4312.973f, 48.2157f),
			new Vector3(2669.0083f, 3288.264f, 57.3048f),
			new Vector3(1334.899f, 4358.5693f, 46.2141f),
			new Vector3(2661.385f, 3465.4824f, 57.6237f),
			new Vector3(2870.0603f, 4725.0806f, 53.1496f),
			new Vector3(1972.024f, 4623.1143f, 43.4442f),
			new Vector3(1729.678f, 4679.675f, 45.9855f),
			new Vector3(2578.5547f, 4649.438f, 35.7095f),
			new Vector3(2416.392f, 4759.0215f, 37.5386f),
			new Vector3(2258.5283f, 4833.385f, 43.1482f),
			new Vector3(2249.8591f, 4909.754f, 44.268f),
			new Vector3(1502.656f, 3587.4749f, 37.9929f),
			new Vector3(2484.379f, 4965.4194f, 47.2151f),
			new Vector3(2405.1316f, 5015.985f, 48.4436f),
			new Vector3(1870.4414f, 5061.5054f, 55.113f),
			new Vector3(2478.6697f, 3446.1824f, 53.1455f),
			new Vector3(-768.6166f, 5515.5366f, 35.467f),
			new Vector3(2222.1926f, 5577.2456f, 56.2788f),
			new Vector3(-691.2645f, 5807.9824f, 18.6575f),
			new Vector3(-324.117f, 6075.616f, 33.2181f),
			new Vector3(-28.6278f, 6310.6406f, 32.794f),
			new Vector3(-361.2877f, 6336.182f, 32.0231f),
			new Vector3(-240.5627f, 6365.8706f, 34.321f),
			new Vector3(753.9541f, 6457.603f, 34.358f),
			new Vector3(363.0958f, 6466.3276f, 32.4979f),
			new Vector3(-230.8488f, 6444.342f, 33.5411f),
			new Vector3(82.8883f, 6646.875f, 34.7327f),
			new Vector3(443.3742f, 6504.9556f, 31.1201f),
			new Vector3(340.1482f, 6613.417f, 31.7586f)
		}
	};

	internal static readonly Vector3[][] StockCrates = new Vector3[4][]
	{
		new Vector3[30]
		{
			new Vector3(683.618f, -1617.444f, 8.476f),
			new Vector3(134.641f, -3183.916f, 5.152f),
			new Vector3(548.023f, -3219.639f, 0f),
			new Vector3(1182.7592f, -2759.7168f, 0.2007f),
			new Vector3(1020.448f, -3034.312f, 5.195f),
			new Vector3(689.332f, -954.126f, 22.745f),
			new Vector3(612.004f, -2129.786f, 0f),
			new Vector3(2855.961f, -1441.106f, 13.716f),
			new Vector3(1010.733f, -1410.435f, 28.485f),
			new Vector3(1289.156f, -1056.536f, 38.504f),
			new Vector3(283.6723f, -2261.921f, -0.17007f),
			new Vector3(772.341f, -105.88f, 77.258f),
			new Vector3(1740.24f, -1502.051f, 113.246f),
			new Vector3(2803.456f, -549.06f, 0f),
			new Vector3(2374.3718f, -2248.2651f, 0.4568f),
			new Vector3(90.238f, -444.985f, 36.847f),
			new Vector3(2917.4583f, 1006.3f, -0.1241f),
			new Vector3(1088.757f, -623.545f, 55.096f),
			new Vector3(1967.862f, 423.426f, 160.033f),
			new Vector3(1113.178f, -175.019f, 53.304f),
			new Vector3(43.892f, 940.902f, 196.408f),
			new Vector3(1276.204f, -1906.841f, 37.51f),
			new Vector3(628.799f, -2553.01f, 0f),
			new Vector3(522.287f, -1310.621f, 28.825f),
			new Vector3(1362.983f, -72.407f, 75.178f),
			new Vector3(333.836f, 740.387f, 178.817f),
			new Vector3(216.665f, 44.311f, 82.819f),
			new Vector3(990.062f, -1991.705f, 30.776f),
			new Vector3(1866.1138f, 24.3215f, 160.2776f),
			new Vector3(1828.535f, -2728.3777f, 0f)
		},
		new Vector3[30]
		{
			new Vector3(-1729.544f, -193.278f, 57.757f),
			new Vector3(-2905.891f, -624.2507f, 0.2007f),
			new Vector3(-1714.1641f, -1979.2017f, 0.2007f),
			new Vector3(-331.2979f, -3260.3376f, 0.2007f),
			new Vector3(54.272f, -2037.435f, -0.153f),
			new Vector3(-687.799f, -1405.963f, 4.295f),
			new Vector3(-1258.9979f, 6.5347f, 45.219f),
			new Vector3(-7.271f, -2738.451f, 0.594f),
			new Vector3(-851.579f, -1086.414f, 8.552f),
			new Vector3(-774.467f, -193.776f, 36.578f),
			new Vector3(-3250.9717f, 615.4984f, 0.2007f),
			new Vector3(-426.299f, -2198.103f, 9.147f),
			new Vector3(-522.071f, -1508.172f, 7.969f),
			new Vector3(-1005.486f, -1755.887f, 5.844f),
			new Vector3(-2191.6797f, -475.4544f, 0.2007f),
			new Vector3(-3400.19f, 966.8513f, 0.2007f),
			new Vector3(-1812.9767f, -3763.9219f, 0.2007f),
			new Vector3(-1742.2f, -956.7f, -0.1299f),
			new Vector3(-1258.9271f, -885.1243f, -0.1299f),
			new Vector3(-1023.1301f, -1294.9755f, -0.5699f),
			new Vector3(-1356.764f, -929.225f, 8.704f),
			new Vector3(-489.49f, -994.623f, 28.13f),
			new Vector3(-325.316f, -432.198f, 31.034f),
			new Vector3(-156.717f, -1895.941f, 23.125f),
			new Vector3(-1755.676f, 186.092f, 63.442f),
			new Vector3(-207.562f, 771.778f, 196.408f),
			new Vector3(-387.838f, 388.861f, 107.328f),
			new Vector3(-559.455f, -2898.8f, 0f),
			new Vector3(-4.5699f, -2361.5588f, 0.1986f),
			new Vector3(-3098.628f, 385.078f, 1.714f)
		},
		new Vector3[30]
		{
			new Vector3(-116.282f, 7283.663f, 16.675f),
			new Vector3(-1029.2283f, 6346.2026f, -0.0931f),
			new Vector3(244.418f, 3610.056f, 33.079f),
			new Vector3(-1570.2214f, 5254.98f, -0.2512f),
			new Vector3(-230.3627f, 2984.9753f, 18.2163f),
			new Vector3(-284.917f, 6627.445f, 6.498f),
			new Vector3(-689.981f, 5441.262f, 40.789f),
			new Vector3(-1405.0416f, 4333.219f, -0.1384f),
			new Vector3(-766.9f, 2212.052f, 81.702f),
			new Vector3(751.708f, 2786.073f, 66.256f),
			new Vector3(-941.352f, 5201.371f, 120.322f),
			new Vector3(-805.566f, 4461.022f, 15.375f),
			new Vector3(-2003.469f, 4878.395f, 0.957f),
			new Vector3(-2694.595f, 2803.361f, 0f),
			new Vector3(-1572.524f, 1434.452f, 117.822f),
			new Vector3(775.6631f, 3924.3826f, 29.3319f),
			new Vector3(-247.78f, 4264.281f, 29.707f),
			new Vector3(-1414.0282f, 2492.7212f, 25.5042f),
			new Vector3(-2075.4236f, 2608.271f, -0.2088f),
			new Vector3(977.2637f, 4191.4346f, 29.9943f),
			new Vector3(-2557.3423f, 4296.395f, 0.0431f),
			new Vector3(283.406f, 6782.203f, 14.695f),
			new Vector3(166.301f, 2007.201f, 132.719f),
			new Vector3(-369.551f, 4975.064f, 203.687f),
			new Vector3(-392.262f, 5838.787f, 45.356f),
			new Vector3(-388.957f, 3832.681f, 55.615f),
			new Vector3(-1099.368f, 2963.18f, 14.464f),
			new Vector3(-3205.406f, 1729.437f, 0.15f),
			new Vector3(-2679.2732f, 3583.4148f, 0f),
			new Vector3(238.7958f, 4208.422f, 30.296f)
		},
		new Vector3[30]
		{
			new Vector3(3061.9058f, 1505.5148f, -0.1056f),
			new Vector3(2609.491f, 1780.475f, 14.193f),
			new Vector3(3513.69f, 2542.678f, 7.962f),
			new Vector3(2474.744f, 4659.937f, 29.184f),
			new Vector3(2780.494f, 4965.225f, 29.292f),
			new Vector3(4080.958f, 4507.966f, 1f),
			new Vector3(3328.7437f, 5304.1074f, 0.4569f),
			new Vector3(3669.836f, 5644.524f, 10.679f),
			new Vector3(1869.01f, 3345.264f, 42.588f),
			new Vector3(1876.69f, 4312.912f, 30f),
			new Vector3(2433.659f, 5518.979f, 38.927f),
			new Vector3(3945.761f, 3728.317f, 0.584f),
			new Vector3(2155.069f, 3841.566f, 29.8804f),
			new Vector3(278.596f, 7542.691f, -0.112f),
			new Vector3(1446.5063f, 3890.4055f, 30.0713f),
			new Vector3(2172.3523f, 4584.5107f, 29.7069f),
			new Vector3(1312.637f, 6550.311f, 3.875f),
			new Vector3(2459.3699f, 6692.3994f, -0.2931f),
			new Vector3(3132.304f, 6425.025f, -0.2931f),
			new Vector3(3073.258f, 2069.878f, 0.169f),
			new Vector3(1417.544f, 2794.447f, 51.54f),
			new Vector3(1663.782f, 4915.312f, 37.29f),
			new Vector3(2744.817f, 5229.995f, 52.482f),
			new Vector3(3686.2432f, 4747.119f, 0.1986f),
			new Vector3(1030.7502f, 6724.986f, 0.1756f),
			new Vector3(1400.736f, 4275.934f, 33.633f),
			new Vector3(2893.689f, 3735.27f, 43.196f),
			new Vector3(2396.26f, 3307.283f, 46.639f),
			new Vector3(1145.069f, 2103.853f, 54.799f),
			new Vector3(483.163f, 6784.269f, 0f)
		}
	};

	internal static readonly Vector3[][] PlowSupplies = new Vector3[8][]
	{
		new Vector3[4]
		{
			new Vector3(-193.115f, -1058.902f, 22.387f),
			new Vector3(-188.575f, -1061.389f, 22.28f),
			new Vector3(-148.517f, -1037.777f, 26.274f),
			new Vector3(-150.642f, -1042.637f, 26.274f)
		},
		new Vector3[4]
		{
			new Vector3(1398.0586f, 4356.782f, 41.4943f),
			new Vector3(1392.6022f, 4359.203f, 41.707f),
			new Vector3(1391.2667f, 4372.9946f, 42.5113f),
			new Vector3(1388.9929f, 4378.905f, 42.5121f)
		},
		new Vector3[4]
		{
			new Vector3(57.345f, 3649.508f, 38.69f),
			new Vector3(62.694f, 3651.817f, 38.625f),
			new Vector3(78.972f, 3653.457f, 38.684f),
			new Vector3(85.434f, 3652.835f, 38.555f)
		},
		new Vector3[4]
		{
			new Vector3(-2211.004f, 4280.544f, 46.898f),
			new Vector3(-2215.075f, 4275.053f, 46.5f),
			new Vector3(-2224.168f, 4260.079f, 45.401f),
			new Vector3(-2227.928f, 4255.057f, 45.025f)
		},
		new Vector3[4]
		{
			new Vector3(3.2175f, 3040.1829f, 39.6644f),
			new Vector3(0.5116f, 3046.1248f, 39.6516f),
			new Vector3(-47.9032f, 3012.1855f, 38.8393f),
			new Vector3(-41.9124f, 3007.0889f, 38.9889f)
		},
		new Vector3[4]
		{
			new Vector3(959.849f, -1715.115f, 29.465f),
			new Vector3(966.594f, -1715.842f, 29.407f),
			new Vector3(955.523f, -1744.889f, 30.19f),
			new Vector3(962.112f, -1745.805f, 30.215f)
		},
		new Vector3[4]
		{
			new Vector3(189.877f, -3249.744f, 4.784f),
			new Vector3(178.557f, -3284.66f, 4.591f),
			new Vector3(183.2309f, -3249.8535f, 4.7426f),
			new Vector3(176.6302f, -3249.462f, 4.5986f)
		},
		new Vector3[4]
		{
			new Vector3(2785.9998f, 1480.9468f, 23.5475f),
			new Vector3(2779.4995f, 1483.2468f, 23.4924f),
			new Vector3(2802.1765f, 1563.6246f, 23.5027f),
			new Vector3(2808.1938f, 1564.5134f, 23.5464f)
		}
	};

	internal static readonly Vector3[][] PlowGuards = new Vector3[8][]
	{
		new Vector3[3]
		{
			new Vector3(-187.045f, -1033.779f, 26.227f),
			new Vector3(-181.278f, -1046.837f, 25.397f),
			new Vector3(-161.183f, -1030.588f, 26.274f)
		},
		new Vector3[3]
		{
			new Vector3(1352.623f, 4324.653f, 36.946f),
			new Vector3(1311.224f, 4356.119f, 39.776f),
			new Vector3(1345.567f, 4367.523f, 43.344f)
		},
		new Vector3[3]
		{
			new Vector3(78.847f, 3688.217f, 38.561f),
			new Vector3(100.797f, 3730.644f, 38.681f),
			new Vector3(34.198f, 3715.752f, 38.504f)
		},
		new Vector3[3]
		{
			new Vector3(-2179.81f, 4266.95f, 48.048f),
			new Vector3(-2165.256f, 4284.897f, 47.957f),
			new Vector3(-2194.499f, 4252.623f, 46.952f)
		},
		new Vector3[3]
		{
			new Vector3(-12.876f, 3033.405f, 39.877f),
			new Vector3(-33.066f, 3040.792f, 39.987f),
			new Vector3(-15.577f, 3045.325f, 39.912f)
		},
		new Vector3[3]
		{
			new Vector3(970.753f, -1656.066f, 28.265f),
			new Vector3(970.229f, -1682.411f, 28.067f),
			new Vector3(970.302f, -1600.36f, 29.213f)
		},
		new Vector3[3]
		{
			new Vector3(193.106f, -3308.846f, 4.775f),
			new Vector3(176.17f, -3330.722f, 4.774f),
			new Vector3(154.542f, -3328.21f, 5.022f)
		},
		new Vector3[3]
		{
			new Vector3(2784.9167f, 1508.578f, 23.4813f),
			new Vector3(2802.3374f, 1529.4214f, 23.5092f),
			new Vector3(2796.0583f, 1545.1162f, 23.4944f)
		}
	};

	internal static readonly Vector3[][] AmphibSupplies = new Vector3[3][]
	{
		new Vector3[12]
		{
			new Vector3(3635.347f, 4971.204f, 0.919f),
			new Vector3(3631.448f, 4970.892f, -0.421f),
			new Vector3(3642.391f, 4973.898f, 3.588f),
			new Vector3(3613.251f, 5023.601f, 10.351f),
			new Vector3(3622.742f, 5016.697f, 10.385f),
			new Vector3(3623.938f, 5031.746f, 9.691f),
			new Vector3(3628.525f, 5000.873f, 11.493f),
			new Vector3(3224.847f, 5337.967f, 2.063f),
			new Vector3(3214.536f, 5327.723f, 1.665f),
			new Vector3(3215.164f, 5339.423f, 3.712f),
			new Vector3(3201.949f, 5351.034f, 7.96f),
			new Vector3(3203.3962f, 5340.176f, 5.5926f)
		},
		new Vector3[13]
		{
			new Vector3(3490.97f, 2530.327f, -0.761f),
			new Vector3(3494.823f, 2538.092f, 2.309f),
			new Vector3(3466.944f, 2572.709f, 14.404f),
			new Vector3(3455.292f, 2573.463f, 13.618f),
			new Vector3(3068.697f, 2131.585f, 1.808f),
			new Vector3(3068.66f, 2124.823f, 1.339f),
			new Vector3(3063.338f, 2214.874f, 2.357f),
			new Vector3(3066.2834f, 2219.7559f, 1.9477f),
			new Vector3(3470.0022f, 2568.652f, 14.2965f),
			new Vector3(3456.018f, 2569.149f, 13.045f),
			new Vector3(3469.9185f, 2583.2356f, 14.8356f),
			new Vector3(3455.2397f, 2580.1365f, 14.9679f),
			new Vector3(3063.6594f, 2114.537f, 0.7557f)
		},
		new Vector3[12]
		{
			new Vector3(-2176.016f, 5145.38f, 0.849f),
			new Vector3(-2173.257f, 5142.451f, -1.421f),
			new Vector3(-2181.488f, 5151.664f, 3.434f),
			new Vector3(-2162.65f, 5192.348f, 14.851f),
			new Vector3(-2174.888f, 5194.353f, 15.91f),
			new Vector3(-2168.104f, 5206.8f, 15.971f),
			new Vector3(-2170.134f, 5180.026f, 14.683f),
			new Vector3(-1445.075f, 5418.81f, 22.211f),
			new Vector3(-1373.936f, 5352.658f, 2.174f),
			new Vector3(-1371.893f, 5341.736f, 2.5f),
			new Vector3(-1432.036f, 5410.028f, 24.748f),
			new Vector3(-1372.9076f, 5360.36f, 1.7014f)
		}
	};

	internal static readonly Vector3[][] AmphibBoats = new Vector3[3][]
	{
		new Vector3[6]
		{
			new Vector3(3663.949f, 5335.351f, 1.688f),
			new Vector3(3231.853f, 5334.692f, 0.563f),
			new Vector3(3649.011f, 16710f / (float)Math.PI, 1.687f),
			new Vector3(3679.295f, 5352.741f, 1.125f),
			new Vector3(3624.811f, 4976.245f, 0.938f),
			new Vector3(3224.806f, 5320.58f, 0.187f)
		},
		new Vector3[7]
		{
			new Vector3(3074.7788f, 2139.6514f, 1.4527f),
			new Vector3(3205.216f, 1662.277f, 0.938f),
			new Vector3(3180.556f, 1659.329f, 0.187f),
			new Vector3(3222.94f, 1670.872f, 0.563f),
			new Vector3(3498.298f, 2523.752f, 1.832f),
			new Vector3(3072.2239f, 2215.7395f, 0.6692f),
			new Vector3(3446.305f, 2561.875f, 11.943f)
		},
		new Vector3[6]
		{
			new Vector3(-2170.641f, 5128.996f, 0.75f),
			new Vector3(-1378.0282f, 5349.9307f, 1.9671f),
			new Vector3(-1464.036f, 5416.865f, 22.363f),
			new Vector3(-2637.249f, 4844.733f, 1.3125f),
			new Vector3(-2618.4353f, 4855.739f, 1.1249f),
			new Vector3(-2650.2004f, 4834.756f, 0.75f)
		}
	};

	internal static readonly Vector3[][] FullyTargets = new Vector3[1][] { new Vector3[40]
	{
		new Vector3(1427.0092f, 6347.8506f, 22.985f),
		new Vector3(2712.532f, 4133.471f, 42.9335f),
		new Vector3(-569.0112f, 5271.8677f, 69.2606f),
		new Vector3(1541.9663f, 2186.6914f, 77.8069f),
		new Vector3(-284.2027f, 2547.0222f, 73.1041f),
		new Vector3(1286.6194f, 3627.1902f, 32.0364f),
		new Vector3(-1931.4878f, 1776.0785f, 172.4467f),
		new Vector3(1967.6237f, 5175.238f, 46.8019f),
		new Vector3(-2165.9497f, 4286.863f, 47.9855f),
		new Vector3(2390.8198f, 3301.4573f, 46.6257f),
		new Vector3(519.5975f, 3079.3875f, 39.403f),
		new Vector3(3718.0105f, 4529.472f, 20.6912f),
		new Vector3(346.6356f, 4439.5386f, 62.5557f),
		new Vector3(2370.2874f, 2581.4868f, 45.6676f),
		new Vector3(398.306f, 6606.4053f, 27.3361f),
		new Vector3(-446.9376f, 6348.5254f, 11.6333f),
		new Vector3(1954.9724f, 4650.5796f, 39.725f),
		new Vector3(-1632.4525f, 3017.9924f, 30.8255f),
		new Vector3(1589.5785f, 2896.9824f, 56.0904f),
		new Vector3(-44.7196f, 1879.1592f, 195.1783f),
		new Vector3(1513.069f, -2539.6538f, 55.5998f),
		new Vector3(591.7849f, -2908.636f, 5.0503f),
		new Vector3(-2961.336f, 440.7939f, 14.251f),
		new Vector3(-1526.0913f, 855.737f, 180.5942f),
		new Vector3(2672.8271f, 1422.7335f, 23.5008f),
		new Vector3(1906.1614f, 565.1936f, 174.8217f),
		new Vector3(908.5267f, -625.4067f, 57.054f),
		new Vector3(-136.2798f, -1988.1317f, 21.8053f),
		new Vector3(-1237.9711f, -1227.7489f, 5.8678f),
		new Vector3(449.28f, -1497.7798f, 28.292f),
		new Vector3(-307.3905f, -1169.9563f, 22.333f),
		new Vector3(-1045.5931f, -519.7052f, 35.0386f),
		new Vector3(215.707f, -168.908f, 55.344f),
		new Vector3(-637.4504f, 289.9636f, 80.428f),
		new Vector3(1833.7089f, -1178.7959f, 90.2835f),
		new Vector3(280.0267f, 946.5703f, 209.8378f),
		new Vector3(-926.5688f, -2550.235f, 13.0467f),
		new Vector3(869.1536f, -2004.3601f, 29.3059f),
		new Vector3(-230.0828f, -2651.358f, 5.0003f),
		new Vector3(-1813.6887f, -414.9478f, 43.2949f)
	} };

	internal static readonly Vector3[][] VelocityCheckpoints = new Vector3[1][] { new Vector3[40]
	{
		new Vector3(-12.5471f, -1033.3842f, 27.9407f),
		new Vector3(-225.5353f, -1256.0583f, 30.296f),
		new Vector3(16.0575f, -1822.8291f, 23.9043f),
		new Vector3(-575.9898f, -1780.7886f, 21.5207f),
		new Vector3(-843.0934f, -1123.4653f, 6.0613f),
		new Vector3(-1344.4136f, -905.6496f, 12.4259f),
		new Vector3(-1494.6886f, -551.2222f, 31.5933f),
		new Vector3(-487.4636f, -55.8042f, 38.9942f),
		new Vector3(-135.1634f, -31.3893f, 57.1038f),
		new Vector3(1135.4031f, -290.4746f, 67.8807f),
		new Vector3(1252.9078f, -1141.7148f, 37.1863f),
		new Vector3(868.4242f, -1550.1484f, 29.3225f),
		new Vector3(879.5474f, -2358.7622f, 29.2976f),
		new Vector3(-287.0807f, -2212.2422f, 8.9839f),
		new Vector3(-1175.864f, -1771.9407f, 2.8468f),
		new Vector3(215.6712f, -169.1949f, 55.3373f),
		new Vector3(478.5952f, -583.3045f, 27.4997f),
		new Vector3(-497.2143f, -926.4443f, 22.964f),
		new Vector3(-397.733f, 877.0159f, 229.9371f),
		new Vector3(-1336.6615f, 264.4085f, 61.448f),
		new Vector3(-2526.7437f, 2320.3757f, 32.213f),
		new Vector3(-121.6556f, 1927.5679f, 195.9665f),
		new Vector3(-310.9639f, 2733.1455f, 66.9182f),
		new Vector3(401.4146f, 2581.9216f, 42.5196f),
		new Vector3(1281.1223f, 3623.0996f, 32.0391f),
		new Vector3(1968.3236f, 3776.0588f, 31.1957f),
		new Vector3(2523.0469f, 2623.0447f, 36.9449f),
		new Vector3(1970.3756f, 3060.1533f, 45.9732f),
		new Vector3(2709.409f, 4334.9526f, 44.852f),
		new Vector3(1725.9827f, 4807.1763f, 40.678f),
		new Vector3(2933.6184f, 4654.3594f, 47.5449f),
		new Vector3(1574.211f, 6465.274f, 23.7763f),
		new Vector3(396.9822f, 6637.613f, 27.5244f),
		new Vector3(-137.8412f, 6497.159f, 28.7281f),
		new Vector3(-768.6231f, 5521.66f, 32.4827f),
		new Vector3(-1492.1396f, 4977.2993f, 62.5873f),
		new Vector3(-2212.9058f, 4241.9014f, 46.5288f),
		new Vector3(326.0014f, 3399.5315f, 35.434f),
		new Vector3(2467.005f, 1544.1506f, 33.9174f),
		new Vector3(1200.5996f, 1850.8444f, 77.8868f)
	} };
}
