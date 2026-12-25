using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class McFactoryExtras
{
	internal static readonly string[] PalletModel = new string[5] { null, "bkr_prop_coke_pallet_01a", "bkr_prop_weed_pallet", "bkr_prop_cashtrolley_01a", null };

	internal static readonly Vector3[][] PalletAt = new Vector3[5][]
	{
		new Vector3[0],
		new Vector3[2]
		{
			new Vector3(1102.8f, -3195.4f, -40f),
			new Vector3(1102.8f, -3197.08f, -40f)
		},
		new Vector3[6]
		{
			new Vector3(1039.57f, -3192.65f, -39.17f),
			new Vector3(1039.54f, -3198.62f, -39.13f),
			new Vector3(1039.54f, -3196.89f, -39.17f),
			new Vector3(1040.07f, -3194.94f, -39.17f),
			new Vector3(1045f, -3198.62f, -39.13f),
			new Vector3(1043.42f, -3200.59f, -39.12f)
		},
		new Vector3[4]
		{
			new Vector3(1119.9235f, -3195.2405f, -41.3993f),
			new Vector3(1119.8395f, -3193.2744f, -41.3916f),
			new Vector3(1118.7875f, -3193.2534f, -41.3929f),
			new Vector3(1117.7405f, -3193.2905f, -41.3911f)
		},
		new Vector3[0]
	};

	internal static readonly float[][] PalletHeading;

	private static readonly Vector3[] WeedBagAt;

	private static readonly float[] WeedBagHeading;

	private static readonly Vector3[] MethTrayAt;

	private readonly List<Prop> pallets = new List<Prop>();

	private readonly List<Prop> bags = new List<Prop>();

	private readonly List<Prop> trays = new List<Prop>();

	private readonly Random rng = new Random();

	private int type = -1;

	private int bagCount = -1;

	private bool traysShown;

	private int laptopRt = -1;

	private bool laptopLinked;

	private static Vector3[] BuildTrays()
	{
		Vector3[] array = new Vector3[26];
		float[] array2 = new float[13]
		{
			-39.743f, -39.603f, -39.473f, -39.343f, -39.203f, -39.073f, -38.943f, -38.803f, -38.673f, -38.543f,
			-38.403f, -38.273f, -38.143f
		};
		for (int i = 0; i < 26; i++)
		{
			ref Vector3 reference = ref array[i];
			reference = new Vector3((i < 13) ? 1007.525f : 1008.235f, -3194.188f, array2[i % 13]);
		}
		return array;
	}

	internal static int WeedBags(bool producing, double cycleProgress)
	{
		if (!producing)
		{
			return 0;
		}
		int num = 0;
		for (int i = 0; i < 4; i++)
		{
			if (cycleProgress >= (double)(i + 1) / 5.0)
			{
				num++;
			}
		}
		return num;
	}

	private static Prop Make(string model, Vector3 at, float heading)
	{
		Model model2 = new Model(model);
		if (!model2.IsInCdImage || !model2.Request(2000))
		{
			return null;
		}
		Prop prop = World.CreateProp(model2, at, dynamic: false, placeOnGround: false);
		model2.MarkAsNoLongerNeeded();
		if (prop == null)
		{
			return null;
		}
		prop.PositionNoOffset = at;
		prop.Rotation = new Vector3(0f, 0f, heading);
		prop.IsPositionFrozen = true;
		return prop;
	}

	internal void Refresh(int factoryType, BusinessState b, PlayerState state)
	{
		if (factoryType != type)
		{
			Clear();
			type = factoryType;
			if (PalletModel[type] != null)
			{
				for (int i = 0; i < PalletAt[type].Length; i++)
				{
					Prop prop = Make(PalletModel[type], PalletAt[type][i], PalletHeading[type][i]);
					if (prop != null)
					{
						pallets.Add(prop);
					}
				}
			}
		}
		bool flag = b != null && b.Active && McWorkers.IsWorking(type, b);
		if (type == 2)
		{
			double cycleProgress = 0.0;
			if (flag && state != null)
			{
				int num = McProduction.Table[type].Interval(b);
				if (num > 0)
				{
					cycleProgress = Math.Min(1.0, (double)McProduction.Progress(state, b) / (double)num);
				}
			}
			int num2 = WeedBags(flag, cycleProgress);
			if (num2 != bagCount)
			{
				foreach (Prop bag in bags)
				{
					if (bag != null && bag.Exists())
					{
						bag.Delete();
					}
				}
				bags.Clear();
				for (int i = 0; i < num2; i++)
				{
					Prop prop = Make("bkr_prop_weed_smallbag_01a", WeedBagAt[i], WeedBagHeading[i]);
					if (prop != null)
					{
						bags.Add(prop);
					}
				}
				bagCount = num2;
			}
		}
		if (type != 0)
		{
			return;
		}
		bool flag2 = b?.Active ?? false;
		if (flag2 == traysShown)
		{
			return;
		}
		foreach (Prop tray in trays)
		{
			if (tray != null && tray.Exists())
			{
				tray.Delete();
			}
		}
		trays.Clear();
		if (flag2)
		{
			HashSet<int> hashSet = new HashSet<int>();
			for (int j = 0; j < 25; j++)
			{
				int num3 = rng.Next(26);
				if (hashSet.Add(num3))
				{
					Prop prop = Make("bkr_prop_meth_tray_02a", MethTrayAt[num3], 0f);
					if (prop != null)
					{
						trays.Add(prop);
					}
				}
			}
		}
		traysShown = flag2;
	}

	internal void DrawLaptop()
	{
		if (!laptopLinked)
		{
			Function.Call(Hash.REQUEST_STREAMED_TEXTURE_DICT, "prop_screen_biker_laptop", false);
			if (!Function.Call<bool>(Hash.HAS_STREAMED_TEXTURE_DICT_LOADED, "prop_screen_biker_laptop"))
			{
				return;
			}
			if (!Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_REGISTERED, "prop_clubhouse_laptop_01a"))
			{
				Function.Call(Hash.REGISTER_NAMED_RENDERTARGET, "prop_clubhouse_laptop_01a", false);
			}
			int num = Function.Call<int>(Hash.GET_HASH_KEY, "bkr_prop_clubhouse_laptop_01a");
			if (!Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_LINKED, num))
			{
				Function.Call(Hash.LINK_NAMED_RENDERTARGET, num);
			}
			laptopRt = Function.Call<int>(Hash.GET_NAMED_RENDERTARGET_RENDER_ID, "prop_clubhouse_laptop_01a");
			laptopLinked = true;
		}
		Function.Call(Hash.SET_TEXT_RENDER_ID, laptopRt);
		Function.Call(Hash.SET_SCRIPT_GFX_ALIGN, 73, 73);
		Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 4);
		Function.Call(Hash.SET_SCRIPT_GFX_DRAW_BEHIND_PAUSEMENU, true);
		Function.Call(Hash.DRAW_SPRITE_NAMED_RENDERTARGET, "prop_screen_biker_laptop", "prop_screen_biker_laptop_2", 0.5f, 0.5f, 1f, 1f, 0f, 255, 255, 255, 255, 0);
		Function.Call(Hash.RESET_SCRIPT_GFX_ALIGN);
		Function.Call(Hash.SET_TEXT_RENDER_ID, Function.Call<int>(Hash.GET_DEFAULT_SCRIPT_RENDERTARGET_RENDER_ID));
	}

	internal void Clear()
	{
		List<Prop>[] array = new List<Prop>[3] { pallets, bags, trays };
		foreach (List<Prop> list in array)
		{
			foreach (Prop item in list)
			{
				if (item != null && item.Exists())
				{
					item.Delete();
				}
			}
			list.Clear();
		}
		type = -1;
		bagCount = -1;
		traysShown = false;
		if (laptopLinked && Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_REGISTERED, "prop_clubhouse_laptop_01a"))
		{
			Function.Call(Hash.RELEASE_NAMED_RENDERTARGET, "prop_clubhouse_laptop_01a");
		}
		laptopRt = -1;
		laptopLinked = false;
	}

	static McFactoryExtras()
	{
		float[][] array = new float[5][]
		{
			new float[0],
			null,
			null,
			null,
			null
		};
		float[] array2 = new float[2];
		array[1] = array2;
		array[2] = new float[6] { 90f, 0f, 0f, -15f, 0f, 90f };
		array[3] = new float[4] { 60.12f, 0f, 0f, 0f };
		array[4] = new float[0];
		PalletHeading = array;
		WeedBagAt = new Vector3[4]
		{
			new Vector3(1036.866f, -3202.995f, -38.31f),
			new Vector3(1035.856f, -3203.01f, -38.31f),
			new Vector3(1034.346f, -3203.01f, -38.31f),
			new Vector3(1033.296f, -3203f, -38.31f)
		};
		WeedBagHeading = new float[4] { 82f, 90f, 95f, 90f };
		MethTrayAt = BuildTrays();
	}
}
