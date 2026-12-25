using System;
using GTA.Math;

namespace GssiLife;

internal static class CargoSlots
{
	private static readonly Vector3[] Origin = new Vector3[3]
	{
		new Vector3(1096.3359f, -3096.5315f, -38.4359f),
		new Vector3(1058.4756f, -3108.6985f, -36.8147f),
		new Vector3(1010.8801f, -3108.454f, -36.8147f)
	};

	private static readonly float[][][] Offsets = new float[3][][]
	{
		new float[16][]
		{
			new float[3] { -7.575f, -0.15f, -1.56f },
			new float[3] { -5.05f, -0.15f, -1.56f },
			new float[3] { -7.575f, -0.15f, 0.647f },
			new float[3] { -5.05f, -0.15f, 0.647f },
			new float[3] { -1.275f, -0.15f, -1.56f },
			new float[3] { 1.25f, -0.15f, -1.56f },
			new float[3] { -1.275f, -0.15f, 0.647f },
			new float[3] { 1.25f, -0.15f, 0.647f },
			new float[3] { 4.925f, -0.15f, -1.56f },
			new float[3] { 7.45f, -0.15f, -1.56f },
			new float[3] { 4.925f, -0.15f, 0.647f },
			new float[3] { 7.45f, -0.15f, 0.647f },
			new float[3] { -6.25f, -5.875f, -1.56f },
			new float[3] { -4.2f, -5.875f, -1.56f },
			new float[3] { -1.92f, -5.875f, -1.56f },
			new float[3] { 0.1f, -5.875f, -1.56f }
		},
		new float[42][]
		{
			new float[3] { -5.375f, 13.25f, -3.185f },
			new float[3] { -2.95f, 13.25f, -3.185f },
			new float[3] { -0.525f, 13.25f, -3.185f },
			new float[3] { 1.9f, 13.25f, -3.185f },
			new float[3] { 4.325f, 13.25f, -3.185f },
			new float[3] { 6.75f, 13.25f, -3.185f },
			new float[3] { 9.175f, 13.25f, -3.185f },
			new float[3] { -5.375f, 13.25f, -0.974f },
			new float[3] { -2.95f, 13.25f, -0.974f },
			new float[3] { -0.525f, 13.25f, -0.974f },
			new float[3] { 1.9f, 13.25f, -0.974f },
			new float[3] { 4.325f, 13.25f, -0.974f },
			new float[3] { 6.75f, 13.25f, -0.974f },
			new float[3] { 9.175f, 13.25f, -0.974f },
			new float[3] { -5.375f, 6.05f, -3.185f },
			new float[3] { -2.95f, 6.05f, -3.185f },
			new float[3] { -0.525f, 6.05f, -3.185f },
			new float[3] { 1.9f, 6.05f, -3.185f },
			new float[3] { 4.325f, 6.05f, -3.185f },
			new float[3] { 6.75f, 6.05f, -3.185f },
			new float[3] { 9.175f, 6.05f, -3.185f },
			new float[3] { -5.375f, 6.05f, -0.974f },
			new float[3] { -2.95f, 6.05f, -0.974f },
			new float[3] { -0.525f, 6.05f, -0.974f },
			new float[3] { 1.9f, 6.05f, -0.974f },
			new float[3] { 4.325f, 6.05f, -0.974f },
			new float[3] { 6.75f, 6.05f, -0.974f },
			new float[3] { 9.175f, 6.05f, -0.974f },
			new float[3] { -5.375f, -1.15f, -3.185f },
			new float[3] { -2.95f, -1.15f, -3.185f },
			new float[3] { -0.525f, -1.15f, -3.185f },
			new float[3] { 1.9f, -1.15f, -3.185f },
			new float[3] { 4.325f, -1.15f, -3.185f },
			new float[3] { 6.75f, -1.15f, -3.185f },
			new float[3] { 9.175f, -1.15f, -3.185f },
			new float[3] { -5.375f, -1.15f, -0.974f },
			new float[3] { -2.95f, -1.15f, -0.974f },
			new float[3] { -0.525f, -1.15f, -0.974f },
			new float[3] { 1.9f, -1.15f, -0.974f },
			new float[3] { 4.325f, -1.15f, -0.974f },
			new float[3] { 6.75f, -1.15f, -0.974f },
			new float[3] { 9.175f, -1.15f, -0.974f }
		},
		new float[111][]
		{
			new float[3] { -7.25f, 16.85f, -3.18f },
			new float[3] { -4.825f, 16.85f, -3.18f },
			new float[3] { -2.4f, 16.85f, -3.18f },
			new float[3] { 0.025f, 16.85f, -3.18f },
			new float[3] { 2.45f, 16.85f, -3.18f },
			new float[3] { 4.875f, 16.85f, -3.18f },
			new float[3] { 7.3f, 16.85f, -3.18f },
			new float[3] { -7.25f, 16.85f, -0.971f },
			new float[3] { -4.825f, 16.85f, -0.971f },
			new float[3] { -2.4f, 16.85f, -0.971f },
			new float[3] { 0.025f, 16.85f, -0.971f },
			new float[3] { 2.45f, 16.85f, -0.971f },
			new float[3] { 4.875f, 16.85f, -0.971f },
			new float[3] { 7.3f, 16.85f, -0.971f },
			new float[3] { -7.25f, 16.85f, 1.059f },
			new float[3] { -4.825f, 16.85f, 1.059f },
			new float[3] { -2.4f, 16.85f, 1.059f },
			new float[3] { 0.025f, 16.85f, 1.059f },
			new float[3] { 2.45f, 16.85f, 1.059f },
			new float[3] { 4.875f, 16.85f, 1.059f },
			new float[3] { 7.3f, 16.85f, 1.059f },
			new float[3] { -7.25f, 11.5f, -3.18f },
			new float[3] { -4.825f, 11.5f, -3.18f },
			new float[3] { -2.4f, 11.5f, -3.18f },
			new float[3] { 0.025f, 11.5f, -3.18f },
			new float[3] { 2.45f, 11.5f, -3.18f },
			new float[3] { 4.875f, 11.5f, -3.18f },
			new float[3] { 7.3f, 11.5f, -3.18f },
			new float[3] { -7.25f, 11.5f, -0.971f },
			new float[3] { -4.825f, 11.5f, -0.971f },
			new float[3] { -2.4f, 11.5f, -0.971f },
			new float[3] { 0.025f, 11.5f, -0.971f },
			new float[3] { 2.45f, 11.5f, -0.971f },
			new float[3] { 4.875f, 11.5f, -0.971f },
			new float[3] { 7.3f, 11.5f, -0.971f },
			new float[3] { -7.25f, 11.5f, 1.059f },
			new float[3] { -4.825f, 11.5f, 1.059f },
			new float[3] { -2.4f, 11.5f, 1.059f },
			new float[3] { 0.025f, 11.5f, 1.059f },
			new float[3] { 2.45f, 11.5f, 1.059f },
			new float[3] { 4.875f, 11.5f, 1.059f },
			new float[3] { 7.3f, 11.5f, 1.059f },
			new float[3] { -7.25f, 5.65f, -3.18f },
			new float[3] { -4.825f, 5.65f, -3.18f },
			new float[3] { -2.4f, 5.65f, -3.18f },
			new float[3] { 0.025f, 5.65f, -3.18f },
			new float[3] { 2.45f, 5.65f, -3.18f },
			new float[3] { 4.875f, 5.65f, -3.18f },
			new float[3] { 7.3f, 5.65f, -3.18f },
			new float[3] { -7.25f, 5.65f, -0.971f },
			new float[3] { -4.825f, 5.65f, -0.971f },
			new float[3] { -2.4f, 5.65f, -0.971f },
			new float[3] { 0.025f, 5.65f, -0.971f },
			new float[3] { 2.45f, 5.65f, -0.971f },
			new float[3] { 4.875f, 5.65f, -0.971f },
			new float[3] { 7.3f, 5.65f, -0.971f },
			new float[3] { -7.25f, 5.65f, 1.059f },
			new float[3] { -4.825f, 5.65f, 1.059f },
			new float[3] { -2.4f, 5.65f, 1.059f },
			new float[3] { 0.025f, 5.65f, 1.059f },
			new float[3] { 2.45f, 5.65f, 1.059f },
			new float[3] { 4.875f, 5.65f, 1.059f },
			new float[3] { 7.3f, 5.65f, 1.059f },
			new float[3] { -7.25f, -0.05f, -3.18f },
			new float[3] { -4.825f, -0.05f, -3.18f },
			new float[3] { -2.4f, -0.05f, -3.18f },
			new float[3] { 0.025f, -0.05f, -3.18f },
			new float[3] { 2.45f, -0.05f, -3.18f },
			new float[3] { 4.875f, -0.05f, -3.18f },
			new float[3] { 7.3f, -0.05f, -3.18f },
			new float[3] { -7.25f, -0.05f, -0.971f },
			new float[3] { -4.825f, -0.05f, -0.971f },
			new float[3] { -2.4f, -0.05f, -0.971f },
			new float[3] { 0.025f, -0.05f, -0.971f },
			new float[3] { 2.45f, -0.05f, -0.971f },
			new float[3] { 4.875f, -0.05f, -0.971f },
			new float[3] { 7.3f, -0.05f, -0.971f },
			new float[3] { -7.25f, -0.05f, 1.059f },
			new float[3] { -4.825f, -0.05f, 1.059f },
			new float[3] { -2.4f, -0.05f, 1.059f },
			new float[3] { 0.025f, -0.05f, 1.059f },
			new float[3] { 2.45f, -0.05f, 1.059f },
			new float[3] { 4.875f, -0.05f, 1.059f },
			new float[3] { 7.3f, -0.05f, 1.059f },
			new float[3] { 15.875f, 16.86f, -3.18f },
			new float[3] { 15.875f, 14.44f, -3.18f },
			new float[3] { 15.875f, 12.02f, -3.18f },
			new float[3] { 15.875f, 16.86f, -0.971f },
			new float[3] { 15.875f, 14.44f, -0.971f },
			new float[3] { 15.875f, 12.02f, -0.971f },
			new float[3] { 15.875f, 16.86f, 1.059f },
			new float[3] { 15.875f, 14.44f, 1.059f },
			new float[3] { 15.875f, 12.02f, 1.059f },
			new float[3] { 15.875f, 1.925f, -3.18f },
			new float[3] { 15.875f, -0.435f, -3.18f },
			new float[3] { 15.875f, -2.93f, -3.18f },
			new float[3] { 15.875f, 1.925f, -0.971f },
			new float[3] { 15.875f, -0.435f, -0.971f },
			new float[3] { 15.875f, -2.93f, -0.971f },
			new float[3] { 15.875f, 1.925f, 1.059f },
			new float[3] { 15.875f, -0.435f, 1.059f },
			new float[3] { 15.875f, -2.93f, 1.059f },
			new float[3] { -17.525f, -2.85f, -3.18f },
			new float[3] { -17.525f, -0.5f, -3.18f },
			new float[3] { -17.525f, 1.85f, -3.18f },
			new float[3] { -17.525f, -2.85f, -0.971f },
			new float[3] { -17.525f, -0.5f, -0.971f },
			new float[3] { -17.525f, 1.85f, -0.971f },
			new float[3] { -17.525f, -2.85f, 1.059f },
			new float[3] { -17.525f, -0.5f, 1.059f },
			new float[3] { -17.525f, 1.85f, 1.059f }
		}
	};

	internal static int Count(int size)
	{
		return Offsets[size].Length;
	}

	internal static Vector3 Position(int size, int slot)
	{
		float[] array = Offsets[size][slot];
		return Origin[size] + new Vector3(array[0], array[1], array[2]);
	}

	internal static float Heading(int size, int i)
	{
		switch (size)
		{
		case 0:
			return (i >= 12) ? 180f : 0f;
		case 1:
			return (i == 14 || i == 16 || i == 17 || i == 22 || i == 23 || i == 25 || i == 27 || i > 27) ? 180f : 0f;
		case 2:
		{
			if (i > 83 && i < 102)
			{
				return 270f;
			}
			if (i >= 102 && i < 111)
			{
				return 90f;
			}
			int[] array = new int[33]
			{
				21, 22, 24, 27, 28, 30, 31, 32, 36, 37,
				40, 41, 42, 45, 46, 49, 53, 54, 56, 59,
				60, 62, 63, 64, 66, 69, 70, 74, 76, 77,
				80, 81, 83
			};
			return (Array.IndexOf(array, i) >= 0) ? 180f : 0f;
		}
		default:
			return 0f;
		}
	}

	internal static bool ForcedBig(int size, int i)
	{
		return size == 2 && ((i > 13 && i < 21) || (i > 34 && i < 42) || (i > 55 && i < 63) || (i > 76 && i < 84) || (i > 89 && i < 93) || (i > 98 && i < 102) || (i > 107 && i < 109));
	}

	internal static string Model(int size, int slot, int type, Random rng)
	{
		bool flag = ForcedBig(size, slot);
		bool flag2 = (flag ? (rng.Next(4) != 0) : (rng.Next(2) == 1));
		bool flag3 = flag || rng.Next(2) == 1;
		int num = rng.Next(2);
		string text = (flag3 ? "bc" : "sc");
		if (flag2 && (type == 0 || type == 1 || type == 4))
		{
			if (flag3)
			{
				return "ex_prop_crate_closed_bc";
			}
			if (num == 0)
			{
				return "ex_prop_crate_closed_sc";
			}
			return type switch
			{
				1 => "ex_prop_crate_closed_rw",
				0 => "ex_prop_crate_closed_ms",
				_ => "ex_prop_crate_closed_mw",
			};
		}
		return type switch
		{
			0 => (num == 0) ? ("ex_prop_crate_med_" + text) : (flag3 ? "ex_prop_crate_biohazard_bc" : "ex_prop_crate_biohazard_sc"),
			1 => "ex_prop_crate_tob_" + text,
			2 => (num == 0) ? ("ex_prop_crate_art_" + text) : ("ex_prop_crate_art_02_" + text),
			3 => "ex_prop_crate_elec_" + text,
			4 => (num == 0) ? ("ex_prop_crate_ammo_" + text) : ("ex_prop_crate_expl_" + text),
			5 => rng.Next(3) switch
			{
				1 => "ex_prop_crate_pharma_" + text,
				0 => "ex_prop_crate_narc_" + text,
				_ => "ex_prop_crate_highend_pharma_" + text,
			},
			6 => "ex_prop_crate_gems_" + text,
			7 => (num == 0) ? ("ex_prop_crate_wlife_" + text) : ("ex_prop_crate_furjacket_" + text),
			8 => (num == 0) ? ("ex_prop_crate_money_" + text) : ("ex_prop_crate_clothing_" + text),
			9 => (num == 0) ? ("ex_prop_crate_jewels_" + text) : ("ex_prop_crate_jewels_racks_" + text),
			10 => "ex_prop_crate_bull_" + text + "_02",
			_ => "ex_prop_crate_closed_" + text,
		};
	}

	private static string Key(int wh)
	{
		return "cargo.ctypes." + wh;
	}

	internal static string Types(PlayerState s, int wh, int stock, Random rng)
	{
		if (!s.Data.TryGetValue(Key(wh), out var value) || value == null)
		{
			value = "";
		}
		if (value.Length > stock)
		{
			value = value.Substring(0, Math.Max(0, stock));
		}
		while (value.Length < stock)
		{
			value += (char)(97 + rng.Next(11));
		}
		s.Data[Key(wh)] = value;
		return value;
	}

	internal static void Add(PlayerState s, int wh, int stockBefore, int count, int type, Random rng)
	{
		string text = Types(s, wh, stockBefore, rng);
		s.Data[Key(wh)] = text + new string((char)(97 + Math.Max(0, Math.Min(10, type))), Math.Max(0, count));
	}
}
