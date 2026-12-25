using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class NightclubCrowd
{

	private static readonly Vector3 Origin = new Vector3(-1604.664f, -3012.583f, -80f);

	private static readonly Vector3 Probe = new Vector3(-1604.664f, -3012.583f, -78f);

	private static readonly string[] MaleModels = new string[3] { "a_m_y_clubcust_01", "a_m_y_clubcust_02", "a_m_y_clubcust_03" };

	private static readonly string[] FemaleModels = new string[3] { "a_f_y_clubcust_01", "a_f_y_clubcust_02", "a_f_y_clubcust_03" };

	private static readonly string[] EliteMale = new string[3] { "a_m_y_bevhills_01", "a_m_y_bevhills_02", "a_m_y_vinewood_02" };

	private static readonly string[] EliteFemale = new string[4] { "a_f_y_bevhills_01", "a_f_y_bevhills_02", "a_f_y_bevhills_03", "a_f_y_bevhills_04" };

	private int feeLevel;

	private static readonly int[] DanceNumbers = new int[5] { 9, 11, 13, 15, 17 };

	private static readonly string[] FaceDj = new string[3] { "anim@amb@nightclub@dancers@crowddance_facedj@low_intesnsity", "anim@amb@nightclub@dancers@crowddance_facedj@med_intensity", "anim@amb@nightclub@dancers@crowddance_facedj@hi_intensity" };

	private static readonly string[] Groups = new string[3] { "anim@amb@nightclub@dancers@crowddance_groups@low_intensity", "anim@amb@nightclub@dancers@crowddance_groups@med_intensity", "anim@amb@nightclub@dancers@crowddance_groups@hi_intensity" };

	private static readonly string[] Prefix = new string[3] { "li", "mi", "hi" };

	private const string PodiumDict = "anim@amb@nightclub@dancers@podium_dancers@";

	private static readonly Vector3[] GuardPos = new Vector3[5]
	{
		new Vector3(-1605.667f, -3007.513f, -76.081f),
		new Vector3(-1612.739f, -3005.532f, -79.006f),
		new Vector3(-1605.2888f, -3017.847f, -78.4049f),
		new Vector3(-1594.8448f, -3004.4146f, -76.0051f),
		new Vector3(-1590.476f, -3010.862f, -79.082f)
	};

	private static readonly float[] GuardHeading = new float[5] { 299.399f, 225f, 314.485f, 133.256f, 88.397f };

	private static readonly Vector3 CloakPos = new Vector3(-1570.2f, -3002.593f, -76.197f);

	private const float CloakHeading = -175f;

	private static readonly Vector3[] PodiumPos = new Vector3[2]
	{
		new Vector3(-1596.083f, -3007.928f, -78.2081f),
		new Vector3(-1598.5236f, -3015.7373f, -78.2102f)
	};

	private static readonly float[] PodiumHeading = new float[2] { 180f, 358.6f };

	private static readonly string[] Emitters = new string[8] { "SE_ba_dlc_int_01_Bogs", "SE_ba_dlc_int_01_Entry_Hall", "SE_ba_dlc_int_01_Entry_Stairs", "SE_ba_dlc_int_01_garage", "SE_ba_dlc_int_01_main_area", "SE_ba_dlc_int_01_main_area_2", "SE_ba_dlc_int_01_office", "SE_ba_dlc_int_01_rear_L_corridor" };

	private static readonly string[] Stations = new string[4] { "RADIO_22_DLC_BATTLE_MIX1_CLUB", "RADIO_23_DLC_BATTLE_MIX2_CLUB", "RADIO_24_DLC_BATTLE_MIX3_CLUB", "RADIO_25_DLC_BATTLE_MIX4_CLUB" };

	private int musicDj = -1;

	private static int layoutCounter;

	private readonly Random rng = new Random();

	private readonly Dictionary<int, Ped> crowd = new Dictionary<int, Ped>();

	private readonly Dictionary<int, int> nextDance = new Dictionary<int, int>();

	private readonly List<Ped> djPeds = new List<Ped>();

	private readonly Ped[] guards = new Ped[GuardPos.Length];

	private readonly Ped[] podium = new Ped[2];

	private Ped cloak;

	private int layout;

	private int nextTick;

	private int djShown = -1;

	private int djFailUntil;

	private int djStep;

	private int podiumShown = -1;

	private int intensity = 1;

	private int nextIntensity;

	private bool loggedWait;

	internal struct Extra
	{
		internal readonly int Id, Type, Activity;
		internal readonly Vector3 Pos;
		internal readonly float Heading;

		internal Extra(int id, float x, float y, float z, float h, int type, int activity)
		{
			Id = id;
			Pos = new Vector3(x, y, z);
			Heading = h;
			Type = type;
			Activity = activity;
		}
	}

	private static readonly Extra Slot146 = new Extra(146, -1572.271f, -3013.729f, -74.306f, 274.75f, 20, 86);

	private static readonly Extra Slot157 = new Extra(157, -1611.9712f, -3009.217f, -79.202f, 222.3817f, 34, 78);

	private static readonly Extra[][] BarGroups = new Extra[3][]
	{
		new Extra[9]
		{
			new Extra(148, -1570.294f, -3008.889f, -74.306f, 26.798f, 12, 1),
			new Extra(149, -1570.41f, -3007.983f, -74.306f, 190.198f, 11, 2),
			new Extra(150, -1578.176f, -3003.019f, -79.006f, 222.797f, 12, 2),
			new Extra(151, -1577.91f, -3003.877f, -79.006f, 17.798f, 12, 1),
			new Extra(152, -1577.313f, -3003.228f, -79.006f, 100.198f, 11, 61),
			new Extra(153, -1576.3365f, -3003.0166f, -78.906f, 260.822f, 11, 2),
			new Extra(154, -1575.5045f, -3003.1594f, -78.906f, 79.822f, 12, 2),
			new Extra(155, -1568.34f, -3002.723f, -76.106f, 145.598f, 12, 2),
			new Extra(156, -1568.479f, -3003.614f, -76.106f, 7.399f, 12, 1)
		},
		new Extra[8]
		{
			new Extra(148, -1568.5385f, -3002.8425f, -76.106f, 181.355f, 11, 2),
			new Extra(149, -1576.2759f, -3003.4329f, -79.006f, 3.3798f, 11, 1),
			new Extra(150, -1568.479f, -3003.614f, -76.106f, 7.399f, 12, 2),
			new Extra(151, -1568.251f, -3009.457f, -74.306f, 192.399f, 12, 2),
			new Extra(152, -1568.291f, -3010.29f, -74.306f, 4.199f, 12, 1),
			new Extra(153, -1576.7585f, -3002.6855f, -78.906f, 209.747f, 12, 2),
			new Extra(154, -1575.9315f, -3002.7644f, -78.906f, 141.047f, 11, 3),
			new Extra(155, -1570.5645f, -3008.4485f, -74.3612f, 270f, 11, 66)
		},
		new Extra[7]
		{
			new Extra(148, -1578.1245f, -3004.337f, -78.906f, 5.374f, 12, 1),
			new Extra(149, -1578.2325f, -3003.49f, -78.906f, 194.398f, 11, 2),
			new Extra(150, -1576.2115f, -3002.9175f, -78.906f, 250.523f, 11, 2),
			new Extra(151, -1575.4406f, -3003.0085f, -78.906f, 68.598f, 11, 1),
			new Extra(152, -1570.3094f, -3009.185f, -74.306f, 357.997f, 11, 2),
			new Extra(153, -1570.3466f, -3008.238f, -74.306f, 190.596f, 12, 1),
			new Extra(154, -1568.1376f, -3003.7512f, -77.206f, 86.7605f, 11, 66)
		}
	};

	private static readonly Extra[][] VipGroups = new Extra[3][]
	{
		new Extra[4]
		{
			new Extra(158, -1609.2247f, -3019.051f, -79.082f, 86.623f, 11, 80),
			new Extra(159, -1610.4758f, -3019.1372f, -79.082f, 272.199f, 11, 3),
			new Extra(160, -1608.7054f, -3011.1335f, -79.082f, 270f, 12, 71),
			new Extra(161, -1612.621f, -3011.208f, -79.2f, 261.4f, 52, 79)
		},
		new Extra[4]
		{
			new Extra(158, -1611.225f, -3019.219f, -79.082f, 345.5402f, 12, 3),
			new Extra(159, -1609.2465f, -3018.693f, -78.972f, 99.1431f, 11, 81),
			new Extra(160, -1611.7405f, -3010.9954f, -79.082f, 115.628f, 11, 1),
			new Extra(161, -1612.621f, -3011.208f, -79.2f, 261.4f, 52, 79)
		},
		new Extra[4]
		{
			new Extra(158, -1608.5425f, -3010.8096f, -79.082f, 270f, 11, 114),
			new Extra(159, -1609.2465f, -3018.693f, -78.972f, 99.1431f, 11, 81),
			new Extra(160, -1610.7822f, -3015.061f, -79.082f, 182.3817f, 12, 1),
			new Extra(161, -1611.2023f, -3016.0767f, -79.082f, 293.932f, 11, 2)
		}
	};

	private static string Scenario(int activity)
	{
		switch (activity)
		{
		case 2: return "WORLD_HUMAN_DRINKING";
		case 3: return "WORLD_HUMAN_SMOKING";
		case 61: return "WORLD_HUMAN_PARTYING";
		case 66: return "WORLD_HUMAN_STAND_MOBILE";
		case 71: return "WORLD_HUMAN_MOBILE_FILM_SHOCKING";
		case 78: return "WORLD_HUMAN_STAND_IMPATIENT";
		case 79: return "WORLD_HUMAN_STAND_MOBILE";
		case 80: return "WORLD_HUMAN_SMOKING_POT";
		case 81: return "WORLD_HUMAN_STAND_MOBILE";
		case 86: return "WORLD_HUMAN_STAND_IMPATIENT";
		default: return "WORLD_HUMAN_HANG_OUT_STREET";
		}
	}

	private static string CelebModel(int slot, int[] celebs, out bool female)
	{
		female = true;
		if (celebs == null || celebs.Length == 0) return null;
		foreach (int c in celebs)
		{
			switch (c)
			{
			case 1: if (slot == 70) { female = false; return "ig_jimmyboston_02"; } break;
			case 2: if (slot == 117) return "ig_lacey_jones_02"; break;
			case 3: if (slot == 71) return "ig_kerrymcintosh_02"; break;
			case 4: if (slot == 108) return "u_f_y_poppymich_02"; break;
			case 5: if (slot == 107) { female = false; return "ig_tylerdix_02"; } break;
			case 6: if (slot == 111) return "u_f_m_miranda_02"; if (slot == 112) return "u_f_y_mistress"; break;
			}
		}
		return null;
	}

	private readonly Dictionary<int, Ped> extras = new Dictionary<int, Ped>();

	private readonly Dictionary<int, bool> celebGender = new Dictionary<int, bool>();

	private int barVariant, vipVariant, extraShown = -2;

	private int[] celebsNow = new int[0];

	internal int Count => crowd.Count;

	internal void Begin()
	{
		Clear();
		barVariant = rng.Next(3);
		vipVariant = rng.Next(3);
		extraShown = -2;
		layout = layoutCounter++ % 2;
		foreach (string d in FaceDj) Function.Call(Hash.REQUEST_ANIM_DICT, d);
		foreach (string d in Groups) Function.Call(Hash.REQUEST_ANIM_DICT, d);
		Function.Call(Hash.REQUEST_ANIM_DICT, PodiumDict);
		loggedWait = false;
		GssiLog.Write("club crowd: begin, layout " + layout);
	}

	internal static int Budget(int popTenths)
	{
		int pct = Math.Max(0, Math.Min(100, popTenths / 10));
		if (pct <= 20) return 50;
		if (pct <= 40) return 70;
		if (pct <= 60) return 90;
		if (pct <= 80) return 110;
		return 125;
	}

	private static bool Ready(Ped me, int interiorId)
	{
		return interiorId != 0 && me != null && me.Exists() && Function.Call<bool>(Hash.IS_INTERIOR_READY, interiorId) && Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me);
	}

	private readonly HashSet<int> badSlots = new HashSet<int>();
	private bool OnFurniture(Ped p, Vector3 slot, int id)
	{
		if (p == null || !p.Exists()) return false;
		if (p.Position.Z - slot.Z < 0.5f) return false;
		badSlots.Add(id);
		GssiLog.Write("club crowd: slot " + id + " on furniture (z " + p.Position.Z.ToString("0.00") + " vs " + slot.Z.ToString("0.00") + ") - removed");
		p.Delete();
		return true;
	}

	private static bool OnFloor(Vector3 at, out Vector3 pos)
	{

		pos = at;
		Function.Call(Hash.REQUEST_COLLISION_AT_COORD, at.X, at.Y, at.Z);
		using (OutputArgument o = new OutputArgument())
		{
			if (!Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, at.X, at.Y, at.Z - 0.4f, o, false, false))
			{
				return false;
			}
			float g = o.GetResult<float>();
			float lift = at.Z - g;
			if (lift < 0.5f || lift > 2.2f)
			{
				return false;
			}
			if (Math.Abs(lift - 1f) > 0.35f)
			{
				pos = new Vector3(at.X, at.Y, g + 1f);
			}
			return true;
		}
	}

	private Ped Make(string model, Vector3 at, float heading)
	{
		Model m = new Model(model);
		if (!m.IsInCdImage || !m.Request(2000))
		{
			return null;
		}
		Ped p = World.CreatePed(m, at, heading);
		m.MarkAsNoLongerNeeded();
		if (p == null || !p.Exists())
		{
			return null;
		}
		p.IsPersistent = true;
		p.BlockPermanentEvents = true;
		p.CanRagdoll = false;
		p.Heading = heading;
		Function.Call(Hash.SET_PED_KEEP_TASK, p, true);
		return p;
	}

	private static bool Has(string dict, string clip)
	{
		return Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict) && Function.Call<float>(Hash.GET_ANIM_DURATION, dict, clip) > 0f;
	}

	private static void PlayInPlace(Ped p, string dict, string clip, float heading)
	{
		p.Heading = heading;
		Function.Call(Hash.TASK_PLAY_ANIM, p, dict, clip, 8f, -8f, -1, 1, 0f, false, false, false);
	}

	private static void PlayAt(Ped p, string dict, string clip, Vector3 at, float heading, int flags)
	{

		Function.Call(Hash.TASK_PLAY_ANIM_ADVANCED, p, dict, clip, at.X, at.Y, at.Z, 0f, 0f, heading, 8f, -8f, -1, flags, 0f, 2, 0);
	}

	private void Dance(Ped p, NightclubCrowdData.Slot s)
	{
		int a = s.Activity;
		bool groups = a >= 24 && a <= 35;
		bool dancer = (a >= 12 && a <= 59);
		if (!dancer)
		{
			Function.Call(Hash.TASK_START_SCENARIO_AT_POSITION, p, "WORLD_HUMAN_PARTYING", s.Pos.X, s.Pos.Y, s.Pos.Z, s.Heading, -1, false, true);
			return;
		}
		int k = (a - 12) % 6 + 1;
		string gender = s.Female ? "_female" : "_male";
		int lvl = Math.Max(0, Math.Min(2, intensity));
		for (int attempt = 0; attempt < 3; attempt++)
		{
			string dict = groups ? Groups[lvl] : FaceDj[lvl];
			string clip = Prefix[lvl] + (groups ? "_dance_crowd_" : "_dance_facedj_") + DanceNumbers[rng.Next(DanceNumbers.Length)].ToString("00") + "_v" + (1 + rng.Next(2)) + gender + "^" + k;
			if (Has(dict, clip))
			{
				PlayInPlace(p, dict, clip, s.Heading);
				return;
			}
			if (attempt == 1)
			{
				groups = false;
			}
		}
		Function.Call(Hash.TASK_START_SCENARIO_AT_POSITION, p, "WORLD_HUMAN_PARTYING", s.Pos.X, s.Pos.Y, s.Pos.Z, s.Heading, -1, false, true);
	}

	internal void Tick(PlayerState state, BusinessState b, Ped me, int interiorId)
	{
		int now = Game.GameTime;
		if (now < nextTick)
		{
			return;
		}
		nextTick = now + 500;
		if (!Ready(me, interiorId))
		{
			if (!loggedWait)
			{
				loggedWait = true;
				GssiLog.Write("club crowd: waiting for interior/collision");
			}
			return;
		}
		int pop = NightclubCore.Popularity(state, b);
		if (now >= nextIntensity)
		{

			int top = (pop >= 670) ? 2 : ((pop >= 340) ? 1 : 0);
			intensity = rng.Next(0, top + 1);
			if (rng.Next(3) > 0) intensity = top;
			nextIntensity = now + 45000 + rng.Next(45000);
		}
		int dj = NightclubCore.Dj(state, b);
		Music(dj);
		TickDj(dj);
		TickPodium(NightclubCatalog.Dancers(b));
		TickStaff(b);
		celebsNow = NightclubCore.Celebs(state, b);
		feeLevel = NightclubCore.FeeLevel(state, b);
		TickCrowd((int)(Budget(pop) * NightclubCore.GuestMul[feeLevel]), me);
		TickExtras(pop > 500, me);
	}

	private void TickExtras(bool busy, Ped me)
	{
		int shown = busy ? 1 : 0;
		List<Extra> want = new List<Extra> { Slot146, Slot157 };
		if (busy)
		{
			want.AddRange(BarGroups[barVariant]);
			want.AddRange(VipGroups[vipVariant]);
		}
		if (shown != extraShown)
		{
			extraShown = shown;
			HashSet<int> keep = new HashSet<int>();
			foreach (Extra e in want) keep.Add(e.Id);
			List<int> drop = new List<int>();
			foreach (KeyValuePair<int, Ped> kv in extras)
			{
				if (!keep.Contains(kv.Key)) drop.Add(kv.Key);
			}
			foreach (int id in drop)
			{
				if (extras[id] != null && extras[id].Exists()) extras[id].Delete();
				extras.Remove(id);
			}
			GssiLog.Write("club crowd: bar/VIP groups " + (busy ? ("on, variants " + barVariant + "/" + vipVariant) : "off (popularity <= 50%)") + ", places " + want.Count);
		}
		int made = 0;
		foreach (Extra e in want)
		{
			if (extras.TryGetValue(e.Id, out Ped p) && p != null && p.Exists() && !p.IsDead)
			{
				if (OnFurniture(p, e.Pos, 1000 + e.Id)) extras.Remove(e.Id);
				continue;
			}
			if (badSlots.Contains(1000 + e.Id) || made >= 3 || me.Position.DistanceTo(e.Pos) < 1.5f || !OnFloor(e.Pos, out Vector3 at))
			{
				continue;
			}
			string model;
			switch (e.Type)
			{
			case 20: model = "s_f_y_clubbar_01"; break;
			case 34: model = "s_m_y_clubbar_01"; break;
			case 11: model = MaleModels[rng.Next(MaleModels.Length)]; break;
			default: model = FemaleModels[rng.Next(FemaleModels.Length)]; break;
			}
			if (p != null && p.Exists()) p.Delete();
			p = Make(model, at, e.Heading);
			if (p == null)
			{
				extras.Remove(e.Id);
				continue;
			}
			if (e.Type == 11 || e.Type == 12 || e.Type == 52) Function.Call(Hash.SET_PED_RANDOM_COMPONENT_VARIATION, p, 0);
			Function.Call(Hash.TASK_START_SCENARIO_AT_POSITION, p, Scenario(e.Activity), at.X, at.Y, at.Z, e.Heading, -1, false, true);
			extras[e.Id] = p;
			made++;
		}
	}

	private void TickCrowd(int budget, Ped me)
	{
		NightclubCrowdData.Slot[] slots = (layout == 0) ? NightclubCrowdData.Layout0 : NightclubCrowdData.Layout1;
		int now = Game.GameTime;

		List<int> drop = new List<int>();
		foreach (KeyValuePair<int, Ped> kv in crowd)
		{
			if (kv.Value == null || !kv.Value.Exists() || kv.Value.IsDead || (kv.Key >= budget && CelebModel(kv.Key, celebsNow, out _) == null))
			{
				drop.Add(kv.Key);
			}
		}
		foreach (int id in drop)
		{
			if (crowd[id] != null && crowd[id].Exists()) crowd[id].Delete();
			crowd.Remove(id);
			nextDance.Remove(id);
			celebGender.Remove(id);
		}
		int made = 0;
		foreach (NightclubCrowdData.Slot s in slots)
		{
			if (s.Id >= budget && CelebModel(s.Id, celebsNow, out _) == null)
			{
				continue;
			}
			if (crowd.TryGetValue(s.Id, out Ped p))
			{
				if (OnFurniture(p, s.Pos, s.Id)) { crowd.Remove(s.Id); continue; }
				if (now >= nextDance[s.Id])
				{
					Dance(p, celebGender.TryGetValue(s.Id, out bool cg) ? new NightclubCrowdData.Slot(s.Id, p.Position.X, p.Position.Y, p.Position.Z, s.Heading, s.Activity, cg) : s);
					nextDance[s.Id] = now + 20000 + rng.Next(20000);
				}
				continue;
			}
			if (badSlots.Contains(s.Id) || made >= 4 || me.Position.DistanceTo(s.Pos) < 1.5f || !OnFloor(s.Pos, out Vector3 at))
			{
				continue;
			}
			string[] pool = s.Female ? FemaleModels : MaleModels;
			if (feeLevel >= 4 || (feeLevel == 3 && rng.Next(2) == 0)) pool = s.Female ? EliteFemale : EliteMale;

			bool female = s.Female;
			string celeb = CelebModel(s.Id, celebsNow, out bool celebFemale);
			p = (celeb != null) ? Make(celeb, at, s.Heading) : null;
			if (p != null)
			{
				female = celebFemale;
				celebGender[s.Id] = celebFemale;
				GssiLog.Write("club crowd: celebrity " + celeb + " at place " + s.Id);
			}
			else
			{
				p = Make(pool[rng.Next(pool.Length)], at, s.Heading);
				if (p == null)
				{
					continue;
				}
				Function.Call(Hash.SET_PED_RANDOM_COMPONENT_VARIATION, p, 0);
			}
			crowd[s.Id] = p;
			Dance(p, new NightclubCrowdData.Slot(s.Id, at.X, at.Y, at.Z, s.Heading, s.Activity, female));
			nextDance[s.Id] = now + 20000 + rng.Next(20000);
			made++;
		}
	}

	private void TickStaff(BusinessState b)
	{
		int n = (b.SecurityLevel > 0) ? 5 : 3;
		for (int i = 0; i < guards.Length; i++)
		{
			if (i >= n)
			{
				Kill(ref guards[i]);
				continue;
			}
			if (guards[i] != null && guards[i].Exists() && !guards[i].IsDead)
			{
				continue;
			}
			Kill(ref guards[i]);
			if (!OnFloor(GuardPos[i], out Vector3 at))
			{
				continue;
			}
			guards[i] = Make("s_m_m_bouncer_01", at, GuardHeading[i]);
			if (guards[i] != null)
			{
				Function.Call(Hash.TASK_START_SCENARIO_AT_POSITION, guards[i], "WORLD_HUMAN_GUARD_STAND", at.X, at.Y, at.Z, GuardHeading[i], -1, false, true);
			}
		}
		if ((cloak == null || !cloak.Exists() || cloak.IsDead) && OnFloor(CloakPos, out Vector3 c))
		{
			Kill(ref cloak);
			cloak = Make("s_m_y_clubbar_01", c, CloakHeading);
			if (cloak != null)
			{
				Function.Call(Hash.TASK_START_SCENARIO_AT_POSITION, cloak, "WORLD_HUMAN_STAND_IMPATIENT", c.X, c.Y, c.Z, CloakHeading, -1, false, true);
			}
		}
	}

	private void TickPodium(int dancers)
	{
		if (dancers != podiumShown)
		{
			Kill(ref podium[0]);
			Kill(ref podium[1]);
			podiumShown = dancers;
		}
		if (dancers <= 0 || !Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, PodiumDict))
		{
			return;
		}
		int style = Math.Min(2, (dancers - 1) / 3);
		int pair = (dancers - 1) % 3;
		string[] fem = new string[3] { "u_f_y_dancerave_01", "u_f_y_dancelthr_01", "u_f_y_danceburl_01" };
		string[] mal = new string[3] { "u_m_y_dancerave_01", "u_m_y_dancelthr_01", "u_m_y_danceburl_01" };
		for (int i = 0; i < 2; i++)
		{
			if (podium[i] != null && podium[i].Exists() && !podium[i].IsDead)
			{
				continue;
			}
			bool male = pair == 1 || (pair == 2 && i == 1);
			if (!OnFloor(PodiumPos[i], out Vector3 at))
			{
				continue;
			}
			podium[i] = Make(male ? mal[style] : fem[style], at, PodiumHeading[i]);
			if (podium[i] != null)
			{
				PlayInPlace(podium[i], PodiumDict, male ? "hi_dance_facedj_17_v2_male^5" : "hi_dance_facedj_17_v2_female^2", PodiumHeading[i]);
			}
		}
	}

	private void TickDj(int dj)
	{
		int now = Game.GameTime;
		if (dj != djShown)
		{
			ClearDj();
			djShown = dj;
			djFailUntil = 0;
			djStep = 0;
		}
		string[] models;
		string dict;
		string[] seq;
		string[] suffix;
		switch (dj)
		{
		case 1:
			models = new string[2] { "ig_talcc", "ig_talmm" };
			dict = "anim@amb@nightclub@djs@tale_of_us@";
			seq = NightclubCrowdData.DjTou;
			suffix = new string[2] { "_cc", "_mm" };
			break;
		case 2:
			models = new string[1] { "ig_dix" };
			dict = "anim@amb@nightclub@djs@dixon@";
			seq = NightclubCrowdData.DjDix;
			suffix = new string[1] { "_dix" };
			break;
		case 3:
			models = new string[1] { "ig_djblamadon" };
			dict = "anim@amb@nightclub@djs@black_madonna@";
			seq = NightclubCrowdData.DjMad;
			suffix = new string[1] { "_blamadon" };
			break;
		default:
			models = new string[1] { "ig_sol" };
			dict = "anim@amb@nightclub@djs@solomun@";
			seq = NightclubCrowdData.DjSol;
			suffix = new string[1] { "_sol" };
			break;
		}
		bool alive = djPeds.Count == models.Length && djPeds.TrueForAll((Ped p) => p != null && p.Exists() && !p.IsDead);
		if (!alive)
		{
			if (now < djFailUntil)
			{
				return;
			}
			ClearDj();
			Function.Call(Hash.REQUEST_ANIM_DICT, dict);
			int until = now + 1500;
			while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict) && Game.GameTime < until) Script.Yield();

			if (!OnFloor(new Vector3(-1603.1f, -3012.5f, -78.0f), out Vector3 booth))
			{
				return;
			}
			foreach (string m in models)
			{
				Ped p = Make(m, booth, 90f);
				if (p == null)
				{
					ClearDj();
					djFailUntil = now + 60000;
					GssiLog.Write("club DJ: model " + m + " not loaded - retry in 60 s");
					return;
				}
				djPeds.Add(p);
			}
			djStep = rng.Next(seq.Length);
			PlayDj(dict, seq, suffix);
			GssiLog.Write("club DJ " + dj + " at the decks (" + models.Length + " ped)");
			return;
		}

		string cur = seq[djStep % seq.Length] + suffix[0];
		bool playing = Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM, djPeds[0], dict, cur, 3);
		float t = playing ? Function.Call<float>((Hash)0x346D81500D088F42uL, djPeds[0], dict, cur) : 1f;
		if (t >= 0.98f)
		{
			djStep = (djStep + 1) % seq.Length;
			PlayDj(dict, seq, suffix);
		}
	}

	private void PlayDj(string dict, string[] seq, string[] suffix)
	{
		for (int tries = 0; tries < 8; tries++)
		{
			string baseName = seq[djStep % seq.Length];
			if (Has(dict, baseName + suffix[0]))
			{
				for (int i = 0; i < djPeds.Count; i++)
				{
					string clip = baseName + suffix[Math.Min(i, suffix.Length - 1)];
					if (Has(dict, clip))
					{

						PlayAt(djPeds[i], dict, clip, Origin, 0f, 790530);
					}
				}
				return;
			}
			djStep = (djStep + 1) % seq.Length;
		}
	}

	private void ClearDj()
	{
		foreach (Ped p in djPeds)
		{
			if (p != null && p.Exists()) p.Delete();
		}
		djPeds.Clear();
	}

	private static void Kill(ref Ped p)
	{
		if (p != null && p.Exists()) p.Delete();
		p = null;
	}

	internal bool IsOurs(Ped p)
	{
		if (p == null) return false;
		if (p == cloak || Array.IndexOf(guards, p) >= 0 || Array.IndexOf(podium, p) >= 0 || djPeds.Contains(p)) return true;
		foreach (Ped c in crowd.Values)
		{
			if (c == p) return true;
		}
		foreach (Ped c in extras.Values)
		{
			if (c == p) return true;
		}
		return false;
	}

	private static readonly string[] LeftoverModels = new string[]
	{
		"a_m_y_clubcust_01", "a_m_y_clubcust_02", "a_m_y_clubcust_03", "a_f_y_clubcust_01", "a_f_y_clubcust_02", "a_f_y_clubcust_03",
		"s_m_m_bouncer_01", "s_m_y_clubbar_01", "s_f_y_clubbar_01", "s_m_y_waretech_01",
		"u_f_y_dancerave_01", "u_f_y_dancelthr_01", "u_f_y_danceburl_01", "u_m_y_dancerave_01", "u_m_y_dancelthr_01", "u_m_y_danceburl_01",
		"ig_sol", "ig_dix", "ig_talcc", "ig_talmm", "ig_djblamadon",
		"a_m_y_bevhills_01", "a_m_y_bevhills_02", "a_m_y_vinewood_02", "a_f_y_bevhills_01", "a_f_y_bevhills_02", "a_f_y_bevhills_03", "a_f_y_bevhills_04",
		"ig_jimmyboston_02", "ig_lacey_jones_02", "ig_kerrymcintosh_02", "u_f_y_poppymich_02", "ig_tylerdix_02", "u_f_m_miranda_02", "u_f_y_mistress"
	};

	internal static int PurgeLeftovers(Func<Ped, bool> keep)
	{
		int n = 0;
		try
		{
			HashSet<int> hashes = new HashSet<int>();
			foreach (string m in LeftoverModels) hashes.Add(Game.GenerateHash(m));
			Ped me = Game.Player.Character;
			foreach (Ped p in World.GetNearbyPeds(Probe, 60f))
			{
				if (p == null || !p.Exists() || p == me || p.IsPlayer || !hashes.Contains(p.Model.Hash) || (keep != null && keep(p)))
				{
					continue;
				}
				p.Delete();
				n++;
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("club purge: " + ex.Message);
		}
		if (n > 0) GssiLog.Write("club purge: removed " + n + " leftover peds");
		return n;
	}

	private void Music(int dj)
	{
		if (dj == musicDj)
		{
			return;
		}
		musicDj = dj;
		string st = Stations[Math.Max(0, Math.Min(3, dj))];
		foreach (string e in Emitters)
		{
			Function.Call(Hash.SET_STATIC_EMITTER_ENABLED, e, true);
			Function.Call(Hash.SET_EMITTER_RADIO_STATION, e, st, 0);
		}
		GssiLog.Write("club music: " + st);
	}

	private void MusicOff()
	{
		if (musicDj < 0)
		{
			return;
		}
		musicDj = -1;
		foreach (string e in Emitters)
		{
			Function.Call(Hash.SET_STATIC_EMITTER_ENABLED, e, false);
		}
	}

	internal void Clear()
	{
		MusicOff();
		foreach (Ped p in crowd.Values)
		{
			if (p != null && p.Exists()) p.Delete();
		}
		crowd.Clear();
		nextDance.Clear();
		celebGender.Clear();
		foreach (Ped p in extras.Values)
		{
			if (p != null && p.Exists()) p.Delete();
		}
		extras.Clear();
		extraShown = -2;
		ClearDj();
		djShown = -1;
		for (int i = 0; i < guards.Length; i++) Kill(ref guards[i]);
		Kill(ref podium[0]);
		Kill(ref podium[1]);
		podiumShown = -1;
		Kill(ref cloak);
		nextTick = 0;
	}
}
