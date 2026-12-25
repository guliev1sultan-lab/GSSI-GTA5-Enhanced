using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GssiLife;

internal sealed class BunkerStorage
{
	private static readonly Vector3[] CratePos = new Vector3[35]
	{
		new Vector3(918.0762f, -3233.553f, -99.29f),
		new Vector3(917.455f, -3231.86f, -99.29f),
		new Vector3(917.8137f, -3230.3757f, -99.29f),
		new Vector3(916.6675f, -3228.079f, -99.29f),
		new Vector3(916.424f, -3222.085f, -99.29f),
		new Vector3(916.024f, -3219.905f, -99.29f),
		new Vector3(915.0478f, -3217.955f, -99.29f),
		new Vector3(929.4294f, -3239.7043f, -99.29f),
		new Vector3(932.3951f, -3239.353f, -99.29f),
		new Vector3(935.0101f, -3239.74f, -99.29f),
		new Vector3(938.0048f, -3239.7593f, -99.29f),
		new Vector3(940.6334f, -3239.468f, -99.29f),
		new Vector3(942.5807f, -3239.505f, -99.29f),
		new Vector3(944.7498f, -3239.5232f, -99.29f),
		new Vector3(925.9312f, -3235.3582f, -99.29f),
		new Vector3(927.8091f, -3235.5996f, -99.29f),
		new Vector3(930.0591f, -3234.9968f, -99.29f),
		new Vector3(931.6411f, -3235.31f, -99.29f),
		new Vector3(934.9592f, -3233.146f, -99.29f),
		new Vector3(937.2183f, -3233.4138f, -99.29f),
		new Vector3(934.4614f, -3235.288f, -99.29f),
		new Vector3(937.2183f, -3235.1987f, -99.29f),
		new Vector3(941.0244f, -3234.8906f, -99.29f),
		new Vector3(941.0244f, -3232.8713f, -99.29f),
		new Vector3(939.026f, -3230.6658f, -99.29f),
		new Vector3(941.0535f, -3230.5999f, -99.29f),
		new Vector3(943.2751f, -3233.4336f, -99.29f),
		new Vector3(943.2751f, -3231.5068f, -99.29f),
		new Vector3(945.3622f, -3235.1987f, -99.29f),
		new Vector3(945.3622f, -3233.2449f, -99.29f),
		new Vector3(945.3622f, -3231.068f, -99.29f),
		new Vector3(950f, -3236.0881f, -99.29f),
		new Vector3(930.3836f, -3229.8333f, -99.29f),
		new Vector3(927.9138f, -3229.9148f, -99.29f),
		new Vector3(925.825f, -3230.2483f, -99.29f)
	};

	private static readonly float[] CrateRot = new float[35]
	{
		-165.23f, -0.55f, -71.98f, 33.04f, 17.47f, -161.84f, 29.72f, -85.22f, -90.65f, -90.65f,
		-90.65f, 94.79f, 94.79f, 94.79f, -88.18f, -1f, -88.18f, -88.18f, 93.98f, -176.23f,
		89.75f, -85.64f, 95.95f, 91.73f, 90.42f, -88.37f, -92.77f, -80.9f, 180f, 180f,
		180f, 92.2f, -90.71f, -83.17f, 106.93f
	};

	private static readonly string[] CrateModel = new string[35]
	{
		"gr_prop_gr_crates_rifles_03a", "gr_prop_gr_crates_rifles_01a", "gr_prop_gr_crates_rifles_01a", "gr_prop_gr_crates_rifles_04a", "gr_prop_gr_crates_pistols_01a", "gr_prop_gr_crates_weapon_mix_01a", "gr_prop_gr_crates_pistols_01a", "gr_prop_gr_crates_sam_01a", "gr_prop_gr_crates_sam_01a", "gr_prop_gr_crates_sam_01a",
		"gr_prop_gr_crates_sam_01a", "gr_prop_gr_crates_rifles_01a", "gr_prop_gr_crates_rifles_02a", "gr_prop_gr_crates_rifles_03a", "gr_prop_gr_crates_rifles_01a", "gr_prop_gr_crates_rifles_02a", "gr_prop_gr_crates_pistols_01a", "gr_prop_gr_crates_pistols_01a", "gr_prop_gr_crates_weapon_mix_01a", "gr_prop_gr_crates_pistols_01a",
		"gr_prop_gr_crates_rifles_03a", "gr_prop_gr_crates_pistols_01a", "gr_prop_gr_crates_sam_01a", "gr_prop_gr_crates_weapon_mix_01a", "gr_prop_gr_crates_weapon_mix_01a", "gr_prop_gr_crates_weapon_mix_01a", "gr_prop_gr_crates_weapon_mix_01a", "gr_prop_gr_crates_weapon_mix_01a", "gr_prop_gr_crates_rifles_01a", "gr_prop_gr_crates_rifles_02a",
		"gr_prop_gr_crates_rifles_03a", "gr_prop_gr_crates_rifles_04a", "gr_prop_gr_crates_rifles_02a", "gr_prop_gr_crates_rifles_03a", "gr_prop_gr_crates_rifles_01a"
	};

	private static readonly Vector3[] SupplyPos = new Vector3[5]
	{
		new Vector3(884.1f, -3237.37f, -99.28f),
		new Vector3(886.6f, -3236.79f, -99.28f),
		new Vector3(886.85f, -3238.64f, -99.28f),
		new Vector3(889.1f, -3236.62f, -99.28f),
		new Vector3(889.05f, -3238.64f, -99.28f)
	};

	private static readonly float[] SupplyRot = new float[5] { -9f, 90f, 86f, 95f, 10f };

	private static readonly string[] SupplyModel = new string[5] { "gr_prop_gr_gunsmithsupl_01a", "gr_prop_gr_gunsmithsupl_02a", "gr_prop_gr_gunsmithsupl_03a", "gr_prop_gr_gunsmithsupl_02a", "gr_prop_gr_gunsmithsupl_01a" };

	private readonly List<Prop> crates = new List<Prop>();

	private readonly List<Prop> piles = new List<Prop>();

	private int shownCrates = -1;

	private int shownPiles = -1;

	internal static int CrateCount(int stock)
	{
		return Math.Max(0, Math.Min(35, stock - 1));
	}

	internal static int PileCount(int suppliesPercent)
	{
		if (suppliesPercent <= 0)
		{
			return 0;
		}
		return Math.Min(5, (suppliesPercent + 19) / 20);
	}

	internal void Update(int stock, int suppliesPercent)
	{
		int num = CrateCount(stock);
		int num2 = PileCount(suppliesPercent);
		if (num != shownCrates)
		{
			Fill(crates, num, CratePos, CrateRot, CrateModel);
			shownCrates = num;
		}
		if (num2 != shownPiles)
		{
			Fill(piles, num2, SupplyPos, SupplyRot, SupplyModel);
			shownPiles = num2;
		}
	}

	private static void Fill(List<Prop> list, int count, Vector3[] pos, float[] rot, string[] model)
	{
		while (list.Count > count)
		{
			Prop prop = list[list.Count - 1];
			list.RemoveAt(list.Count - 1);
			if (prop != null && prop.Exists())
			{
				prop.Delete();
			}
		}
		for (int i = list.Count; i < count; i++)
		{
			Model model2 = new Model(model[i]);
			Prop prop2 = null;
			if (model2.IsInCdImage && model2.Request(2000))
			{
				prop2 = World.CreateProp(model2, pos[i], dynamic: false, placeOnGround: false);
				model2.MarkAsNoLongerNeeded();
				if (prop2 != null)
				{
					prop2.PositionNoOffset = pos[i];
					prop2.Rotation = new Vector3(0f, 0f, rot[i]);
					prop2.IsPositionFrozen = true;
				}
			}
			list.Add(prop2);
		}
	}

	internal void Remove()
	{
		foreach (Prop crate in crates)
		{
			if (crate != null && crate.Exists())
			{
				crate.Delete();
			}
		}
		foreach (Prop pile in piles)
		{
			if (pile != null && pile.Exists())
			{
				pile.Delete();
			}
		}
		crates.Clear();
		piles.Clear();
		shownCrates = -1;
		shownPiles = -1;
	}
}
