using GTA.Math;

namespace GssiLife;

internal static class GunrunDynamic
{
	internal static readonly Vector3[] DuneloaderAt = new Vector3[15]
	{
		new Vector3(-7.5669f, -1110.4834f, 27.6716f),
		new Vector3(822.0023f, -2143.6636f, 27.8028f),
		new Vector3(859.6363f, -1015.3801f, 28.6696f),
		new Vector3(-706.6183f, -936.6703f, 18.014f),
		new Vector3(-1320.6044f, -385.8827f, 35.5331f),
		new Vector3(238.4215f, -34.8242f, 68.7277f),
		new Vector3(-1107.3934f, 2689.879f, 17.7003f),
		new Vector3(1687.5011f, 3751.8047f, 33.1891f),
		new Vector3(-327.5325f, 6092.662f, 30.4517f),
		new Vector3(2555.5845f, 287.446f, 107.4607f),
		new Vector3(-3156.3716f, 1085.2471f, 19.7061f),
		new Vector3(1707.0765f, 3762.0974f, 33.2616f),
		new Vector3(28.4264f, -1110.8612f, 28.3102f),
		new Vector3(813.0484f, -2117.3113f, 28.3483f),
		new Vector3(-3140.3586f, 1074.844f, 19.6025f)
	};

	internal static readonly Vector3[] ConvoyBase = new Vector3[6]
	{
		new Vector3(609.989f, -396.0122f, 23.7997f),
		new Vector3(-1203.4506f, -638.8818f, 22.9814f),
		new Vector3(1275.2675f, -2019.3428f, 43.3708f),
		new Vector3(260.6941f, 2849.0278f, 42.593f),
		new Vector3(2090.725f, 4269.969f, 31.3953f),
		new Vector3(2556.2148f, 2708.6135f, 41.1924f)
	};

	internal static readonly Vector3[] FleeBase = new Vector3[3]
	{
		new Vector3(2070.5327f, 4776.7544f, 40.014f),
		new Vector3(714.1164f, 4174.8296f, 39.7092f),
		new Vector3(3431.2312f, 5173.87f, 41.207f)
	};

	internal static readonly Vector3[][] FleeTo = new Vector3[3][]
	{
		new Vector3[4]
		{
			new Vector3(1776.1311f, -4400.1567f, 80.019f),
			new Vector3(4500.0186f, -4400.861f, 80.5619f),
			new Vector3(-696.3135f, -4399.999f, 80.1342f),
			new Vector3(-3245.5847f, -4382.177f, 80.3974f)
		},
		new Vector3[4]
		{
			new Vector3(-2223.4119f, -4399.93f, 80.4488f),
			new Vector3(-3747.4963f, -3351.4365f, 80.4823f),
			new Vector3(2775.28f, -4399.94f, 80.3194f),
			new Vector3(4499.9307f, -3350.2043f, 80.0291f)
		},
		new Vector3[4]
		{
			new Vector3(-3746.6804f, -2017.0204f, 80.6557f),
			new Vector3(-3746.9575f, -2862.6177f, 80.5423f),
			new Vector3(-3747.0505f, -3784.9102f, 80.673f),
			new Vector3(-3075.9233f, -4399.9497f, 80.9438f)
		}
	};
}
