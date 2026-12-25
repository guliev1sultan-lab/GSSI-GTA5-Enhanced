using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class McWorkers
{
	private const int MaxScenes = 17;

	private static readonly string[][] Models = new string[5][]
	{
		new string[1] { "mp_m_meth_01" },
		new string[2] { "mp_f_cocaine_01", "mp_m_cocaine_01" },
		new string[2] { "mp_f_weed_01", "mp_m_weed_01" },
		new string[1] { "mp_m_counterfeit_01" },
		new string[2] { "mp_f_forgery_01", "mp_m_forgery_01" }
	};

	private readonly List<Ped> peds = new List<Ped>();

	private readonly List<Prop> props = new List<Prop>();

	private readonly Random rng = new Random();

	private int type = -1;

	private int stage;

	private bool working;

	private bool staff;

	private bool equipment;

	private bool security;

	private int nextRetry;

	private int expected;

	internal static bool IsWorking(int factoryType, BusinessState b)
	{
		McProduction.Rules rules = McProduction.Table[factoryType];
		return NpcLife.ProductionMode(b.Active, b.Supplies, b.Stock, rules.Capacity, rules.Cost(b)) == NpcBusinessMode.Working;
	}

	internal static int Stage(int factoryType, BusinessState b)
	{
		if (!b.Active)
		{
			return 0;
		}
		if (factoryType != 2 || b.Stock <= 0)
		{
			return 2;
		}
		return (b.Stock <= 6) ? (2 + b.Stock) : (9 + (b.Stock - 7) % 5);
	}

	internal static List<WorkScene> Select(int factoryType, int stage, bool isWorking, bool hasEquipment, bool hasStaff, bool hasSecurity, Random r)
	{
		List<WorkScene> result = new List<WorkScene>();
		McWorkerData.Place(factoryType, stage, !isWorking, hasEquipment, hasStaff, hasSecurity, r, delegate(int activity, float x, float y, float z, float heading)
		{
			if (result.Count < 17)
			{
				result.Add(new WorkScene(activity, new Vector3(x, y, z), heading));
			}
		});
		return result;
	}

	internal void Refresh(int factoryType, BusinessState business)
	{
		McProduction.Rules rules = McProduction.Table[factoryType];
		NpcBusinessMode npcBusinessMode = NpcLife.ProductionMode(business.Active, business.Supplies, business.Stock, rules.Capacity, rules.Cost(business));
		if (npcBusinessMode == NpcBusinessMode.Shutdown)
		{
			if (type >= 0)
			{
				Clear();
			}
			return;
		}
		bool flag = npcBusinessMode == NpcBusinessMode.Working;
		bool flag2 = business.Staff > 0;
		bool flag3 = business.EquipmentLevel > 0;
		bool flag4 = business.SecurityLevel > 0;
		int num = Stage(factoryType, business);
		if (factoryType == type && flag == working && flag2 == staff && flag3 == equipment && flag4 == security && StageGroup(num) == StageGroup(stage) && (Healthy() || Game.GameTime < nextRetry))
		{
			return;
		}

		nextRetry = Game.GameTime + 20000;
		Clear();
		type = factoryType;
		working = flag;
		staff = flag2;
		equipment = flag3;
		security = flag4;
		stage = num;
		expected = 0;
		string[] array = Models[factoryType];
		int num2 = 0;
		int num3 = 0;
		foreach (WorkScene item in Select(factoryType, num, flag, flag3, flag2, flag4, rng))
		{
			string[][] array2 = McWorkerData.Clips(item.Activity);
			if (array2 == null)
			{
				continue;
			}
			int num4 = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, item.Origin.X, item.Origin.Y, item.Origin.Z, 0f, 0f, item.Heading, 2);
			Function.Call(Hash.SET_SYNCHRONIZED_SCENE_LOOPED, num4, true);
			num3++;
			string[][] array3 = array2;
			Model model;
			foreach (string[] array4 in array3)
			{
				string text = array4[0];
				string text2 = ((array4[1].IndexOf('@') >= 0) ? "base" : array4[1]);
				if (!LoadDict(text))
				{
					continue;
				}
				expected++;
				model = new Model(array[num2++ % array.Length]);
				if (model.IsInCdImage && model.Request(3000))
				{
					Ped ped = World.CreatePed(model, item.Origin, item.Heading);
					model.MarkAsNoLongerNeeded();
					if (!(ped == null))
					{
						ped.IsPersistent = true;
						ped.IsInvincible = true;
						ped.BlockPermanentEvents = true;
						Function.Call(Hash.SET_PED_CAN_RAGDOLL, ped.Handle, false);
						Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, ped.Handle, num4, text, text2, 1000f, -8f, 0, 0, 1000f, 0);
						peds.Add(ped);
					}
				}
			}
			string[][] array5 = McWorkerData.Props(item.Activity);
			if (array5 == null)
			{
				continue;
			}
			array3 = array5;
			foreach (string[] array6 in array3)
			{
				model = new Model(array6[0]);
				if (model.IsValid && model.IsInCdImage && LoadDict(array6[1]) && model.Request(2000))
				{
					Prop prop = World.CreateProp(model, item.Origin, dynamic: false, placeOnGround: false);
					model.MarkAsNoLongerNeeded();
					if (!(prop == null))
					{
						prop.IsPersistent = true;
						Function.Call(Hash.SET_ENTITY_COLLISION, prop.Handle, false, false);
						Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, prop.Handle, num4, array6[2], array6[1], 1000f, -8f, 0, 1000f);
						Function.Call(Hash.FORCE_ENTITY_AI_AND_ANIMATION_UPDATE, prop.Handle);
						props.Add(prop);
					}
				}
			}
		}
		GssiLog.Write("mc workers " + factoryType + " stage=" + num + " working=" + flag + " staff=" + flag2 + " scenes=" + num3 + " peds=" + peds.Count + " props=" + props.Count);
	}

	private static int StageGroup(int s)
	{
		return (s >= 2) ? ((s <= 5) ? 1 : ((s <= 8) ? 2 : 3)) : 0;
	}

	private static bool LoadDict(string dict)
	{
		Function.Call(Hash.REQUEST_ANIM_DICT, dict);
		int num = Game.GameTime + 2000;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict) && Game.GameTime < num)
		{
			Script.Yield();
		}
		return Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict);
	}

	private bool Healthy()
	{
		if (peds.Count == 0)
		{
			return expected == 0;
		}
		foreach (Ped ped in peds)
		{
			if (ped == null || !ped.Exists() || ped.IsDead)
			{
				return false;
			}
		}
		return true;
	}

	internal void Clear()
	{
		foreach (Ped ped in peds)
		{
			if (ped != null && ped.Exists())
			{
				ped.Delete();
			}
		}
		foreach (Prop prop in props)
		{
			if (prop != null && prop.Exists())
			{
				prop.Delete();
			}
		}
		peds.Clear();
		props.Clear();
		type = -1;
	}
}
