using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class BunkerMachineCrew
{
	public enum MachineType
	{
		VertMill,
		SpeedMill,
		Lathe,
		InspectGun
	}

	public enum MachineQuality
	{
		A_Low,
		B_Medium,
		C_High
	}

	public class WeaponMachineAnimation
	{
		public List<string> PossibleAnimsLoad = new List<string>();

		public List<string> PossibleAnimsOperate = new List<string>();

		public List<string> PossibleAnimsOperate_hi = new List<string>();

		public List<string> PossibleAnimsUnload = new List<string>();

		public string CurrentAnim { get; set; }

		public Prop Machine { get; set; }

		public Prop MillPart { get; set; }

		public string MillPartModel { get; set; }

		public Prop MillPart2 { get; set; }

		public string MillPart2Model { get; set; }

		public Prop MillCrateA { get; set; }

		public Prop MillCrateB { get; set; }

		public string MillCrateModel { get; set; }

		public Prop MillCage { get; set; }

		public string MillCageModel { get; set; }

		public Ped Worker { get; set; }

		public int SyncScene { get; set; }

		public MachineType Type { get; set; }

		public MachineQuality Quality { get; set; }

		public Vector3 OriginalPosition { get; set; }

		public Vector3 OriginalRotation { get; set; }

		public string AnimDict { get; set; }

		public bool HasLoadedMachine { get; set; }

		public bool IsOperatingMachine { get; set; }

		public int OperateCycles { get; set; }

		public int CompletedCycles { get; set; }

		public int AnimStage { get; set; }

		public bool HasUnloadedMachine { get; set; }

		public bool HasBeenSetup { get; set; }

		public Vector3 MachineOffset { get; set; }

		public WeaponMachineAnimation()
		{
		}

		public Model RequestModel(string Name)
		{
			Model result = new Model(Name);
			result.Request(5000);
			if (result.IsInCdImage && result.IsValid)
			{
				int until = Game.GameTime + 5000;
				while (!result.IsLoaded && Game.GameTime < until)
				{
					Script.Wait(1);
				}
				return result;
			}
			result.MarkAsNoLongerNeeded();
			return result;
		}

		public void Create_Worker()
		{
			Worker = World.CreatePed(RequestModel("mp_m_weapwork_01"), Machine.GetOffsetPosition(new Vector3(0f, -1f, 0f)), Machine.Heading - 180f);
		}

		public void Create_Part()
		{
			MillPart = World.CreateProp(RequestModel(MillPartModel), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
		}

		public void Create_CrateA()
		{
			MillCrateA = World.CreateProp(RequestModel(MillCrateModel), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
		}

		public void Create_CrateB()
		{
			MillCrateB = World.CreateProp(RequestModel(MillCrateModel), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
		}

		public void Create_Cage()
		{
			MillCage = World.CreateProp(RequestModel(MillCageModel), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
		}

		public static string LoadDict(string dict)
		{
			int until = Game.GameTime + 5000;
			while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict) && Game.GameTime < until)
			{
				Function.Call(Hash.REQUEST_ANIM_DICT, dict);
				Script.Yield();
			}
			return dict;
		}

		public WeaponMachineAnimation(Vector3 Pos, Vector3 Rot, MachineType T)
		{
			Random random = new Random();
			OriginalPosition = Pos;
			OriginalRotation = Rot;
			MachineQuality machineQuality2 = (Quality = ((EquipmentUnlocked > 0) ? MachineQuality.C_High : MachineQuality.A_Low));
			if (T == MachineType.VertMill)
			{
				Prop prop = Function.Call<Prop>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, Pos.X, Pos.Y, Pos.Z, 2f, Function.Call<int>(Hash.GET_HASH_KEY, "gr_prop_gr_vertmill_01a"), 0, 0, 0);
				if (prop != null)
				{
					prop.Delete();
				}
				Prop prop2 = Function.Call<Prop>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, Pos.X, Pos.Y, Pos.Z, 2f, Function.Call<int>(Hash.GET_HASH_KEY, "gr_prop_gr_vertmill_01b"), 0, 0, 0);
				if (prop2 != null)
				{
					prop2.Delete();
				}
				Prop prop3 = Function.Call<Prop>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, Pos.X, Pos.Y, Pos.Z, 2f, Function.Call<int>(Hash.GET_HASH_KEY, "gr_prop_gr_vertmill_01c"), 0, 0, 0);
				if (prop3 != null)
				{
					prop3.Delete();
				}
				HasLoadedMachine = false;
				IsOperatingMachine = false;
				OperateCycles = 0;
				HasUnloadedMachine = false;
				if (machineQuality2 == MachineQuality.A_Low)
				{
					Machine = World.CreateProp(RequestModel("gr_prop_gr_vertmill_01a"), OriginalPosition, OriginalRotation, dynamic: false, placeOnGround: false);
					Machine.IsPositionFrozen = true;
				}
				if (machineQuality2 == MachineQuality.C_High)
				{
					Machine = World.CreateProp(RequestModel("gr_prop_gr_vertmill_01b"), OriginalPosition, OriginalRotation, dynamic: false, placeOnGround: false);
					Machine.IsPositionFrozen = true;
				}
				AnimDict = "anim@amb@machinery@vertical_mill@";
				MillPartModel = "gr_prop_gr_part_mill_01a";
				MillCageModel = "gr_prop_gr_millcage_01a";
				MillCrateModel = "gr_prop_gr_3s_millcrate_01a";
				PossibleAnimsOperate.Add("clean_surface_01_");
				PossibleAnimsOperate.Add("clean_surface_02_");
				PossibleAnimsLoad.Add("load_lh_01_");
				PossibleAnimsLoad.Add("load_lh_02_");
				PossibleAnimsLoad.Add("load_ll_01_");
				PossibleAnimsLoad.Add("load_ll_02_");
				PossibleAnimsLoad.Add("load_rh_01_");
				PossibleAnimsLoad.Add("load_rh_02_");
				PossibleAnimsLoad.Add("load_rh_03_");
				PossibleAnimsLoad.Add("load_rl_01_");
				PossibleAnimsLoad.Add("load_rl_02_");
				PossibleAnimsOperate.Add("look_around_left_01_");
				PossibleAnimsOperate.Add("look_around_left_02_");
				PossibleAnimsOperate.Add("look_around_right_01_");
				PossibleAnimsOperate.Add("look_around_right_03_");
				PossibleAnimsOperate.Add("look_around_right_03_");
				PossibleAnimsOperate.Add("look_at_object_");
				PossibleAnimsOperate.Add("look_high_");
				PossibleAnimsOperate.Add("look_low_");
				PossibleAnimsOperate.Add("look_to_left_");
				PossibleAnimsOperate.Add("look_to_right_");
				PossibleAnimsOperate.Add("operate_01_");
				PossibleAnimsOperate_hi.Add("operate_01_hi_");
				PossibleAnimsOperate.Add("operate_02_");
				PossibleAnimsOperate_hi.Add("operate_02_hi_");
				PossibleAnimsOperate.Add("operate_03_");
				PossibleAnimsOperate_hi.Add("operate_03_hi_");
				PossibleAnimsOperate.Add("reachout_");
				PossibleAnimsOperate.Add("stretch_");
				PossibleAnimsUnload.Add("unload_lh_01_");
				PossibleAnimsUnload.Add("unload_lh_02_");
				PossibleAnimsUnload.Add("unload_ll_01_");
				PossibleAnimsUnload.Add("unload_ll_02_");
				PossibleAnimsUnload.Add("unload_rh_01_");
				PossibleAnimsUnload.Add("unload_rh_02_");
				PossibleAnimsUnload.Add("unload_rh_03_");
				PossibleAnimsUnload.Add("unload_rl_01_");
				PossibleAnimsUnload.Add("unload_rl_02_");
			}
			if (T == MachineType.Lathe)
			{
				Prop prop4 = Function.Call<Prop>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, Pos.X, Pos.Y, Pos.Z, 2f, Function.Call<int>(Hash.GET_HASH_KEY, "gr_prop_gr_lathe_01a"), 0, 0, 0);
				if (prop4 != null)
				{
					prop4.Delete();
				}
				Prop prop5 = Function.Call<Prop>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, Pos.X, Pos.Y, Pos.Z, 2f, Function.Call<int>(Hash.GET_HASH_KEY, "gr_prop_gr_lathe_01b"), 0, 0, 0);
				if (prop5 != null)
				{
					prop5.Delete();
				}
				Prop prop6 = Function.Call<Prop>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, Pos.X, Pos.Y, Pos.Z, 2f, Function.Call<int>(Hash.GET_HASH_KEY, "gr_prop_gr_lathe_01c"), 0, 0, 0);
				if (prop6 != null)
				{
					prop6.Delete();
				}
				HasLoadedMachine = false;
				IsOperatingMachine = false;
				OperateCycles = 0;
				HasUnloadedMachine = false;
				if (machineQuality2 == MachineQuality.A_Low)
				{
					Machine = World.CreateProp(RequestModel("gr_prop_gr_lathe_01a"), OriginalPosition, OriginalRotation, dynamic: false, placeOnGround: false);
					Machine.IsPositionFrozen = true;
				}
				if (machineQuality2 == MachineQuality.C_High)
				{
					Machine = World.CreateProp(RequestModel("gr_prop_gr_lathe_01c"), OriginalPosition, OriginalRotation, dynamic: false, placeOnGround: false);
					Machine.IsPositionFrozen = true;
				}
				AnimDict = "anim@amb@machinery@lathe@";
				MillPartModel = "gr_prop_gr_part_lathe_01a";
				MillCrateModel = "gr_prop_gr_2stackcrate_01a";
				PossibleAnimsOperate.Add("adjust_handle_");
				PossibleAnimsOperate.Add("clean_surface_01_");
				PossibleAnimsOperate.Add("clean_surface_02_");
				PossibleAnimsOperate.Add("clean_surface_03_");
				PossibleAnimsLoad.Add("load_01_");
				PossibleAnimsLoad.Add("load_02_");
				PossibleAnimsLoad.Add("load_03_");
				PossibleAnimsLoad.Add("load_04_");
				PossibleAnimsOperate.Add("look_around_left_01_");
				PossibleAnimsOperate.Add("look_around_left_02_");
				PossibleAnimsOperate.Add("look_around_right_01_");
				PossibleAnimsOperate.Add("look_around_right_02_");
				PossibleAnimsOperate.Add("look_around_right_03_");
				PossibleAnimsOperate.Add("look_at_object_");
				PossibleAnimsOperate.Add("look_low_");
				PossibleAnimsOperate.Add("look_to_left_");
				PossibleAnimsOperate.Add("look_to_right_");
				PossibleAnimsOperate.Add("look_to_right_");
				PossibleAnimsOperate.Add("operate_01_");
				PossibleAnimsOperate_hi.Add("operate_01_hi_");
				PossibleAnimsOperate.Add("operate_02_");
				PossibleAnimsOperate_hi.Add("operate_02_hi_");
				PossibleAnimsUnload.Add("reject_01_");
				PossibleAnimsUnload.Add("reject_02_");
				PossibleAnimsUnload.Add("reject_03_");
				PossibleAnimsOperate.Add("stretch_");
				PossibleAnimsUnload.Add("unload_01_");
				PossibleAnimsUnload.Add("unload_02_");
			}
			if (T == MachineType.SpeedMill)
			{
				Prop prop7 = Function.Call<Prop>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, Pos.X, Pos.Y, Pos.Z, 2f, Function.Call<int>(Hash.GET_HASH_KEY, "gr_prop_gr_speeddrill_01a"), 0, 0, 0);
				if (prop7 != null)
				{
					prop7.Delete();
				}
				Prop prop8 = Function.Call<Prop>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, Pos.X, Pos.Y, Pos.Z, 2f, Function.Call<int>(Hash.GET_HASH_KEY, "gr_prop_gr_speeddrill_01b"), 0, 0, 0);
				if (prop8 != null)
				{
					prop8.Delete();
				}
				Prop prop9 = Function.Call<Prop>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, Pos.X, Pos.Y, Pos.Z, 2f, Function.Call<int>(Hash.GET_HASH_KEY, "gr_prop_gr_speeddrill_01c"), 0, 0, 0);
				if (prop9 != null)
				{
					prop9.Delete();
				}
				HasLoadedMachine = false;
				IsOperatingMachine = false;
				OperateCycles = 0;
				HasUnloadedMachine = false;
				if (machineQuality2 == MachineQuality.A_Low)
				{
					Machine = World.CreateProp(RequestModel("gr_prop_gr_speeddrill_01a"), OriginalPosition, OriginalRotation, dynamic: false, placeOnGround: false);
					Machine.IsPositionFrozen = true;
				}
				if (machineQuality2 == MachineQuality.C_High)
				{
					Machine = World.CreateProp(RequestModel("gr_prop_gr_speeddrill_01b"), OriginalPosition, OriginalRotation, dynamic: false, placeOnGround: false);
					Machine.IsPositionFrozen = true;
				}
				AnimDict = "anim@amb@machinery@speed_drill@";
				MillPartModel = "gr_prop_gr_part_drill_01a";
				MillCageModel = "gr_prop_gr_drillcage_01a";
				MillCrateModel = "gr_prop_gr_3s_drillcrate_01a";
				PossibleAnimsLoad.Add("load_lh_01_");
				PossibleAnimsLoad.Add("load_lh_02_");
				PossibleAnimsLoad.Add("load_ll_01_");
				PossibleAnimsLoad.Add("load_ll_02_");
				PossibleAnimsLoad.Add("load_rh_01_");
				PossibleAnimsLoad.Add("load_rh_02_");
				PossibleAnimsLoad.Add("load_rh_03_");
				PossibleAnimsLoad.Add("load_rl_01_");
				PossibleAnimsLoad.Add("load_rl_02_");
				PossibleAnimsOperate.Add("look_around_left_01_");
				PossibleAnimsOperate.Add("look_around_left_02_");
				PossibleAnimsOperate.Add("look_around_right_01_");
				PossibleAnimsOperate.Add("look_around_right_02_");
				PossibleAnimsOperate.Add("look_around_right_03_");
				PossibleAnimsOperate.Add("look_at_object_");
				PossibleAnimsOperate.Add("look_low_");
				PossibleAnimsOperate.Add("look_to_left_");
				PossibleAnimsOperate.Add("look_to_right_");
				PossibleAnimsOperate.Add("operate_01_");
				PossibleAnimsOperate_hi.Add("operate_01_hi_");
				PossibleAnimsOperate.Add("operate_02_");
				PossibleAnimsOperate_hi.Add("operate_02_hi_");
				PossibleAnimsOperate.Add("operate_03_");
				PossibleAnimsOperate.Add("operate_04_");
				PossibleAnimsOperate.Add("reachout_");
				PossibleAnimsOperate.Add("stretch_");
				PossibleAnimsUnload.Add("unload_lh_01_");
				PossibleAnimsUnload.Add("unload_lh_02_");
				PossibleAnimsUnload.Add("unload_ll_01_");
				PossibleAnimsUnload.Add("unload_ll_02_");
				PossibleAnimsUnload.Add("unload_rh_01_");
				PossibleAnimsUnload.Add("unload_rh_02_");
				PossibleAnimsUnload.Add("unload_rh_03_");
				PossibleAnimsUnload.Add("unload_rl_01_");
				PossibleAnimsUnload.Add("unload_rl_02_");
			}
			if (T == MachineType.InspectGun)
			{
				AnimDict = "anim@amb@machinery@weapon_test@";
				MillPartModel = "w_ar_assaultrifle";
				MillPart2Model = "w_ar_assaultrifle_mag1";
				MillCageModel = "prop_pencil_01";
				MillCrateModel = "prop_notepad_02";
			}
			Type = T;
			Create_Worker();
			Create_Part();
			Create_CrateA();
			Create_CrateB();
			Create_Cage();
			if (Machine != null)
			{
				OriginalRotation = Machine.Rotation;
			}
			if (T == MachineType.VertMill)
			{
				CurrentAnim = PossibleAnimsLoad[random.Next(0, PossibleAnimsLoad.Count)];
				string dict = "anim@amb@machinery@vertical_mill@";
				if (MillPart != null)
				{
					MillPart.Delete();
				}
				if (MillCrateA != null)
				{
					MillCrateA.Delete();
				}
				if (MillCrateB != null)
				{
					MillCrateB.Delete();
				}
				if (MillCage != null)
				{
					MillCage.Delete();
				}
				LoadDict(dict);
				MachineOffset = new Vector3(0f, -0.8f, 0f);
				Vector3 offsetPosition = Machine.GetOffsetPosition(new Vector3(0f, -0.8f, 0f));
				float heading = Machine.Heading;
				MillPart = World.CreateProp(RequestModel("gr_prop_gr_part_mill_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
				MillCage = World.CreateProp(RequestModel("gr_prop_gr_millcage_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
				MillCrateA = World.CreateProp(RequestModel("gr_prop_gr_3s_millcrate_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
				MillCrateB = World.CreateProp(RequestModel("gr_prop_gr_3s_millcrate_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
				SyncScene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, offsetPosition.X, offsetPosition.Y, offsetPosition.Z, 0.0, 0.0, heading, 2);
				Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, Worker, SyncScene, LoadDict(dict), CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
				Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, Worker, SyncScene, CurrentAnim + "amy_skater_01", LoadDict(dict), 3000.0, -2f, -2f, 35f, 1148846080, 0);
				Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, MillPart, SyncScene, LoadDict(dict), CurrentAnim + "gr_prop_gr_part_mill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
				Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, MillPart, SyncScene, CurrentAnim + "gr_prop_gr_part_mill_01a", LoadDict(dict), 3000.0, -2f, -2f, 35f, 1148846080, 0);
				Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, Machine, SyncScene, LoadDict(dict), CurrentAnim + "gr_prop_gr_vertmill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
				Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, Machine, SyncScene, CurrentAnim + "gr_prop_gr_vertmill_01a", LoadDict(dict), 3000.0, -2f, -2f, 35f, 1148846080, 0);
				Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, MillCage, SyncScene, LoadDict(dict), CurrentAnim + "gr_prop_gr_millcage_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
				Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, MillCage, SyncScene, CurrentAnim + "gr_prop_gr_millcage_01a", LoadDict(dict), 3000.0, -2f, -2f, 35f, 1148846080, 0);
				Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, MillCrateA, SyncScene, LoadDict(dict), CurrentAnim + "gr_prop_gr_3s_millcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
				Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, MillCrateA, SyncScene, CurrentAnim + "gr_prop_gr_3s_millcrate_01a", LoadDict(dict), 3000.0, -2f, -2f, 35f, 1148846080, 0);
				Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, MillCrateB, SyncScene, LoadDict(dict), CurrentAnim + "gr_prop_gr_3s_millcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
				Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, MillCrateB, SyncScene, CurrentAnim + "gr_prop_gr_3s_millcrate_01a^1", LoadDict(dict), 3000.0, -2f, -2f, 35f, 1148846080, 0);
			}
			if (T == MachineType.SpeedMill)
			{
				CurrentAnim = PossibleAnimsLoad[random.Next(0, PossibleAnimsLoad.Count)];
				string dict2 = "anim@amb@machinery@speed_drill@";
				if (MillPart != null)
				{
					MillPart.Delete();
				}
				if (MillCrateA != null)
				{
					MillCrateA.Delete();
				}
				if (MillCrateB != null)
				{
					MillCrateB.Delete();
				}
				if (MillCage != null)
				{
					MillCage.Delete();
				}
				LoadDict(dict2);
				MachineOffset = new Vector3(0.1f, -0.95f, 0f);
				Vector3 offsetPosition2 = Machine.GetOffsetPosition(new Vector3(0.1f, -0.95f, 0f));
				float heading2 = Machine.Heading;
				MillPart = World.CreateProp(RequestModel("gr_prop_gr_part_drill_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
				MillCage = World.CreateProp(RequestModel("gr_prop_gr_drillcage_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
				MillCrateA = World.CreateProp(RequestModel("gr_prop_gr_3s_drillcrate_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
				MillCrateB = World.CreateProp(RequestModel("gr_prop_gr_3s_drillcrate_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
				SyncScene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, offsetPosition2.X, offsetPosition2.Y, offsetPosition2.Z, 0.0, 0.0, heading2, 2);
				Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, Worker, SyncScene, LoadDict(dict2), CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
				Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, Worker, SyncScene, CurrentAnim + "amy_skater_01", LoadDict(dict2), 3000.0, -2f, -2f, 35f, 1148846080, 0);
				Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, MillPart, SyncScene, LoadDict(dict2), CurrentAnim + "gr_prop_gr_part_drill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
				Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, MillPart, SyncScene, CurrentAnim + "gr_prop_gr_part_drill_01a", LoadDict(dict2), 3000.0, -2f, -2f, 35f, 1148846080, 0);
				Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, Machine, SyncScene, LoadDict(dict2), CurrentAnim + "gr_prop_gr_speeddrill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
				Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, Machine, SyncScene, CurrentAnim + "gr_prop_gr_speeddrill_01a", LoadDict(dict2), 3000.0, -2f, -2f, 35f, 1148846080, 0);
				Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, MillCage, SyncScene, LoadDict(dict2), CurrentAnim + "gr_prop_gr_drillcage_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
				Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, MillCage, SyncScene, CurrentAnim + "gr_prop_gr_drillcage_01a", LoadDict(dict2), 3000.0, -2f, -2f, 35f, 1148846080, 0);
				Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, MillCrateA, SyncScene, LoadDict(dict2), CurrentAnim + "gr_prop_gr_3s_drillcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
				Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, MillCrateA, SyncScene, CurrentAnim + "gr_prop_gr_3s_drillcrate_01a", LoadDict(dict2), 3000.0, -2f, -2f, 35f, 1148846080, 0);
				Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, MillCrateB, SyncScene, LoadDict(dict2), CurrentAnim + "gr_prop_gr_3s_drillcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
				Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, MillCrateB, SyncScene, CurrentAnim + "gr_prop_gr_3s_drillcrate_01a^1", LoadDict(dict2), 3000.0, -2f, -2f, 35f, 1148846080, 0);
			}
			if (T == MachineType.Lathe)
			{
				CurrentAnim = PossibleAnimsLoad[random.Next(0, PossibleAnimsLoad.Count)];
				string dict3 = "anim@amb@machinery@lathe@";
				if (MillPart != null)
				{
					MillPart.Delete();
				}
				if (MillCrateA != null)
				{
					MillCrateA.Delete();
				}
				if (MillCrateB != null)
				{
					MillCrateB.Delete();
				}
				if (MillCage != null)
				{
					MillCage.Delete();
				}
				LoadDict(dict3);
				MachineOffset = new Vector3(-0.2f, -0.6f, 0f);
				Vector3 offsetPosition3 = Machine.GetOffsetPosition(new Vector3(-0.2f, -0.6f, 0f));
				float heading3 = Machine.Heading;
				MillPart = World.CreateProp(RequestModel("gr_prop_gr_part_lathe_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
				MillCrateA = World.CreateProp(RequestModel("gr_prop_gr_2stackcrate_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
				MillCrateB = World.CreateProp(RequestModel("gr_prop_gr_2stackcrate_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
				SyncScene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, offsetPosition3.X, offsetPosition3.Y, offsetPosition3.Z, 0.0, 0.0, heading3, 2);
				Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, Worker, SyncScene, LoadDict(dict3), CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
				Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, Worker, SyncScene, CurrentAnim + "amy_skater_01", LoadDict(dict3), 3000.0, -2f, -2f, 35f, 1148846080, 0);
				Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, MillPart, SyncScene, LoadDict(dict3), CurrentAnim + "gr_prop_gr_part_lathe_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
				Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, MillPart, SyncScene, CurrentAnim + "gr_prop_gr_part_lathe_01a", LoadDict(dict3), 3000.0, -2f, -2f, 35f, 1148846080, 0);
				Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, Machine, SyncScene, LoadDict(dict3), CurrentAnim + "gr_prop_gr_lathe_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
				Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, Machine, SyncScene, CurrentAnim + "gr_prop_gr_lathe_01a", LoadDict(dict3), 3000.0, -2f, -2f, 35f, 1148846080, 0);
				Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, MillCrateA, SyncScene, LoadDict(dict3), CurrentAnim + "gr_prop_gr_2stackcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
				Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, MillCrateA, SyncScene, CurrentAnim + "gr_prop_gr_2stackcrate_01a", LoadDict(dict3), 3000.0, -2f, -2f, 35f, 1148846080, 0);
				Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, MillCrateB, SyncScene, LoadDict(dict3), CurrentAnim + "gr_prop_gr_2stackcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
				Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, MillCrateB, SyncScene, CurrentAnim + "gr_prop_gr_2stackcrate_01a^1", LoadDict(dict3), 3000.0, -2f, -2f, 35f, 1148846080, 0);
			}
			AnimStage = 0;
			HasBeenSetup = true;
		}
	}

	public static List<WeaponMachineAnimation> MachineToolAnims = new List<WeaponMachineAnimation>();

	public bool SetupAnims;

	internal static bool InInterior;

	internal static int EquipmentUnlocked;

	public static string LoadDict(string dict)
	{
		int until = Game.GameTime + 5000;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict) && Game.GameTime < until)
		{
			Function.Call(Hash.REQUEST_ANIM_DICT, dict);
			Script.Yield();
		}
		return dict;
	}

	public static Model RequestModel(string Name)
	{
		Model result = new Model(Name);
		result.Request(5000);
		if (result.IsInCdImage && result.IsValid)
		{
			int until = Game.GameTime + 5000;
			while (!result.IsLoaded && Game.GameTime < until)
			{
				Script.Wait(1);
			}
			return result;
		}
		result.MarkAsNoLongerNeeded();
		return result;
	}

	internal void Clear()
	{
		foreach (WeaponMachineAnimation machineToolAnim in MachineToolAnims)
		{
			Entity[] array = new Entity[7] { machineToolAnim.Machine, machineToolAnim.Worker, machineToolAnim.MillPart, machineToolAnim.MillPart2, machineToolAnim.MillCrateA, machineToolAnim.MillCrateB, machineToolAnim.MillCage };
			foreach (Entity entity in array)
			{
				if (entity != null && entity.Exists())
				{
					entity.Delete();
				}
			}
		}
		MachineToolAnims.Clear();
		SetupAnims = false;
	}

	internal void Tick()
	{
		if (!InInterior && !SetupAnims)
		{
			return;
		}
		if (!InInterior)
		{
			SetupAnims = false;
		}
		if (!InInterior)
		{
			return;
		}
		if (SetupAnims)
		{
			foreach (WeaponMachineAnimation machineToolAnim in MachineToolAnims)
			{
				if (machineToolAnim.Worker == null && machineToolAnim.HasBeenSetup)
				{
					Random random = new Random();
					machineToolAnim.Create_Worker();
					machineToolAnim.Create_Part();
					machineToolAnim.Create_CrateA();
					machineToolAnim.Create_CrateB();
					machineToolAnim.Create_Cage();
					if (machineToolAnim.Type == MachineType.VertMill)
					{
						machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsLoad[random.Next(0, machineToolAnim.PossibleAnimsLoad.Count)];
						string dict = "anim@amb@machinery@vertical_mill@";
						LoadDict(dict);
						machineToolAnim.MachineOffset = new Vector3(0f, -0.8f, 0f);
						Vector3 offsetPosition = machineToolAnim.Machine.GetOffsetPosition(new Vector3(0f, -0.8f, 0f));
						float heading = machineToolAnim.Machine.Heading;
						machineToolAnim.MillPart = World.CreateProp(RequestModel("gr_prop_gr_part_mill_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
						machineToolAnim.MillCage = World.CreateProp(RequestModel("gr_prop_gr_millcage_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
						machineToolAnim.MillCrateA = World.CreateProp(RequestModel("gr_prop_gr_2stackcrate_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
						machineToolAnim.MillCrateB = World.CreateProp(RequestModel("gr_prop_gr_2stackcrate_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
						machineToolAnim.SyncScene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, offsetPosition.X, offsetPosition.Y, offsetPosition.Z, 0.0, 0.0, heading, 2);
						Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
						Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict), 3000.0, -2f, -2f, 35f, 1148846080, 0);
						Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict), machineToolAnim.CurrentAnim + "gr_prop_gr_part_mill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
						Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_mill_01a", LoadDict(dict), 3000.0, -2f, -2f, 35f, 1148846080, 0);
						Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict), machineToolAnim.CurrentAnim + "gr_prop_gr_vertmill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
						Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_vertmill_01a", LoadDict(dict), 3000.0, -2f, -2f, 35f, 1148846080, 0);
						Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCage, machineToolAnim.SyncScene, LoadDict(dict), machineToolAnim.CurrentAnim + "gr_prop_gr_millcage_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
						Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCage, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_millcage_01a", LoadDict(dict), 3000.0, -2f, -2f, 35f, 1148846080, 0);
						Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
						Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a", LoadDict(dict), 3000.0, -2f, -2f, 35f, 1148846080, 0);
						Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
						Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a^1", LoadDict(dict), 3000.0, -2f, -2f, 35f, 1148846080, 0);
					}
					if (machineToolAnim.Type == MachineType.SpeedMill)
					{
						machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsLoad[random.Next(0, machineToolAnim.PossibleAnimsLoad.Count)];
						string dict2 = "anim@amb@machinery@speed_drill@";
						LoadDict(dict2);
						machineToolAnim.MachineOffset = new Vector3(0.1f, -0.95f, 0f);
						Vector3 offsetPosition2 = machineToolAnim.Machine.GetOffsetPosition(new Vector3(0.1f, -0.95f, 0f));
						float heading2 = machineToolAnim.Machine.Heading;
						machineToolAnim.MillPart = World.CreateProp(RequestModel("gr_prop_gr_part_drill_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
						machineToolAnim.MillCage = World.CreateProp(RequestModel("gr_prop_gr_drillcage_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
						machineToolAnim.MillCrateA = World.CreateProp(RequestModel("gr_prop_gr_2stackcrate_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
						machineToolAnim.MillCrateB = World.CreateProp(RequestModel("gr_prop_gr_2stackcrate_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
						machineToolAnim.SyncScene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, offsetPosition2.X, offsetPosition2.Y, offsetPosition2.Z, 0.0, 0.0, heading2, 2);
						Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict2), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
						Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict2), 3000.0, -2f, -2f, 35f, 1148846080, 0);
						Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict2), machineToolAnim.CurrentAnim + "gr_prop_gr_part_drill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
						Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_drill_01a", LoadDict(dict2), 3000.0, -2f, -2f, 35f, 1148846080, 0);
						Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict2), machineToolAnim.CurrentAnim + "gr_prop_gr_speeddrill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
						Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_speeddrill_01a", LoadDict(dict2), 3000.0, -2f, -2f, 35f, 1148846080, 0);
						Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCage, machineToolAnim.SyncScene, LoadDict(dict2), machineToolAnim.CurrentAnim + "gr_prop_gr_drillcage_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
						Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCage, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_drillcage_01a", LoadDict(dict2), 3000.0, -2f, -2f, 35f, 1148846080, 0);
						Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict2), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
						Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a", LoadDict(dict2), 3000.0, -2f, -2f, 35f, 1148846080, 0);
						Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict2), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
						Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a^1", LoadDict(dict2), 3000.0, -2f, -2f, 35f, 1148846080, 0);
					}
					if (machineToolAnim.Type == MachineType.Lathe)
					{
						machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsLoad[random.Next(0, machineToolAnim.PossibleAnimsLoad.Count)];
						string dict3 = "anim@amb@machinery@lathe@";
						LoadDict(dict3);
						machineToolAnim.MachineOffset = new Vector3(-0.2f, -0.6f, 0f);
						Vector3 offsetPosition3 = machineToolAnim.Machine.GetOffsetPosition(new Vector3(-0.2f, -0.6f, 0f));
						float heading3 = machineToolAnim.Machine.Heading;
						machineToolAnim.MillPart = World.CreateProp(RequestModel("gr_prop_gr_part_lathe_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
						machineToolAnim.MillCrateA = World.CreateProp(RequestModel("gr_prop_gr_2stackcrate_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
						machineToolAnim.MillCrateB = World.CreateProp(RequestModel("gr_prop_gr_2stackcrate_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
						machineToolAnim.SyncScene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, offsetPosition3.X, offsetPosition3.Y, offsetPosition3.Z, 0.0, 0.0, heading3, 2);
						Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict3), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
						Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict3), 3000.0, -2f, -2f, 35f, 1148846080, 0);
						Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict3), machineToolAnim.CurrentAnim + "gr_prop_gr_part_lathe_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
						Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_lathe_01a", LoadDict(dict3), 3000.0, -2f, -2f, 35f, 1148846080, 0);
						Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict3), machineToolAnim.CurrentAnim + "gr_prop_gr_lathe_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
						Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_lathe_01a", LoadDict(dict3), 3000.0, -2f, -2f, 35f, 1148846080, 0);
						Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict3), machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
						Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a", LoadDict(dict3), 3000.0, -2f, -2f, 35f, 1148846080, 0);
						Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict3), machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
						Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a^1", LoadDict(dict3), 3000.0, -2f, -2f, 35f, 1148846080, 0);
					}
					machineToolAnim.AnimStage = 0;
					machineToolAnim.HasBeenSetup = true;
				}
				float num = Function.Call<int>(Hash.GET_SYNCHRONIZED_SCENE_PHASE, machineToolAnim.SyncScene);
				num = (num - 1E+09f) / 65353216f * 100f;
				MachineQuality quality = ((EquipmentUnlocked > 0) ? MachineQuality.C_High : MachineQuality.A_Low);
				machineToolAnim.Quality = quality;
				if (machineToolAnim.Machine != null)
				{
					if (!machineToolAnim.Machine.Exists())
					{
						Random random2 = new Random();
						if (machineToolAnim.Type == MachineType.VertMill)
						{
							if (machineToolAnim.Quality == MachineQuality.A_Low)
							{
								machineToolAnim.Machine = World.CreateProp(RequestModel("gr_prop_gr_vertmill_01a"), machineToolAnim.OriginalPosition, machineToolAnim.OriginalRotation, dynamic: false, placeOnGround: false);
								machineToolAnim.Machine.IsPositionFrozen = true;
							}
							if (machineToolAnim.Quality == MachineQuality.C_High)
							{
								machineToolAnim.Machine = World.CreateProp(RequestModel("gr_prop_gr_vertmill_01b"), machineToolAnim.OriginalPosition, machineToolAnim.OriginalRotation, dynamic: false, placeOnGround: false);
								machineToolAnim.Machine.IsPositionFrozen = true;
							}
							machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsLoad[random2.Next(0, machineToolAnim.PossibleAnimsLoad.Count)];
							string dict4 = "anim@amb@machinery@vertical_mill@";
							if (machineToolAnim.MillPart != null)
							{
								machineToolAnim.MillPart.Delete();
							}
							if (machineToolAnim.MillCrateA != null)
							{
								machineToolAnim.MillCrateA.Delete();
							}
							if (machineToolAnim.MillCrateB != null)
							{
								machineToolAnim.MillCrateB.Delete();
							}
							if (machineToolAnim.MillCage != null)
							{
								machineToolAnim.MillCage.Delete();
							}
							LoadDict(dict4);
							machineToolAnim.MachineOffset = new Vector3(0f, -0.8f, 0f);
							Vector3 offsetPosition4 = machineToolAnim.Machine.GetOffsetPosition(new Vector3(0f, -0.8f, 0f));
							float heading4 = machineToolAnim.Machine.Heading;
							machineToolAnim.MillPart = World.CreateProp(RequestModel("gr_prop_gr_part_mill_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
							machineToolAnim.MillCage = World.CreateProp(RequestModel("gr_prop_gr_millcage_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
							machineToolAnim.MillCrateA = World.CreateProp(RequestModel("gr_prop_gr_2stackcrate_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
							machineToolAnim.MillCrateB = World.CreateProp(RequestModel("gr_prop_gr_2stackcrate_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
							machineToolAnim.SyncScene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, offsetPosition4.X, offsetPosition4.Y, offsetPosition4.Z, 0.0, 0.0, heading4, 2);
							Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict4), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
							Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict4), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict4), machineToolAnim.CurrentAnim + "gr_prop_gr_part_mill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
							Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_mill_01a", LoadDict(dict4), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict4), machineToolAnim.CurrentAnim + "gr_prop_gr_vertmill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
							Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_vertmill_01a", LoadDict(dict4), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCage, machineToolAnim.SyncScene, LoadDict(dict4), machineToolAnim.CurrentAnim + "gr_prop_gr_millcage_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
							Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCage, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_millcage_01a", LoadDict(dict4), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict4), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
							Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a", LoadDict(dict4), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict4), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
							Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a^1", LoadDict(dict4), 3000.0, -2f, -2f, 35f, 1148846080, 0);
						}
						if (machineToolAnim.Type == MachineType.SpeedMill)
						{
							if (machineToolAnim.Quality == MachineQuality.A_Low)
							{
								machineToolAnim.Machine = World.CreateProp(RequestModel("gr_prop_gr_speeddrill_01a"), machineToolAnim.OriginalPosition, machineToolAnim.OriginalRotation, dynamic: false, placeOnGround: false);
								machineToolAnim.Machine.IsPositionFrozen = true;
							}
							if (machineToolAnim.Quality == MachineQuality.C_High)
							{
								machineToolAnim.Machine = World.CreateProp(RequestModel("gr_prop_gr_speeddrill_01b"), machineToolAnim.OriginalPosition, machineToolAnim.OriginalRotation, dynamic: false, placeOnGround: false);
								machineToolAnim.Machine.IsPositionFrozen = true;
							}
							machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsLoad[random2.Next(0, machineToolAnim.PossibleAnimsLoad.Count)];
							string dict5 = "anim@amb@machinery@speed_drill@";
							if (machineToolAnim.MillPart != null)
							{
								machineToolAnim.MillPart.Delete();
							}
							if (machineToolAnim.MillCrateA != null)
							{
								machineToolAnim.MillCrateA.Delete();
							}
							if (machineToolAnim.MillCrateB != null)
							{
								machineToolAnim.MillCrateB.Delete();
							}
							if (machineToolAnim.MillCage != null)
							{
								machineToolAnim.MillCage.Delete();
							}
							LoadDict(dict5);
							machineToolAnim.MachineOffset = new Vector3(0.1f, -0.95f, 0f);
							Vector3 offsetPosition5 = machineToolAnim.Machine.GetOffsetPosition(new Vector3(0.1f, -0.95f, 0f));
							float heading5 = machineToolAnim.Machine.Heading;
							machineToolAnim.MillPart = World.CreateProp(RequestModel("gr_prop_gr_part_drill_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
							machineToolAnim.MillCage = World.CreateProp(RequestModel("gr_prop_gr_drillcage_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
							machineToolAnim.MillCrateA = World.CreateProp(RequestModel("gr_prop_gr_2stackcrate_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
							machineToolAnim.MillCrateB = World.CreateProp(RequestModel("gr_prop_gr_2stackcrate_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
							machineToolAnim.SyncScene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, offsetPosition5.X, offsetPosition5.Y, offsetPosition5.Z, 0.0, 0.0, heading5, 2);
							Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict5), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
							Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict5), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict5), machineToolAnim.CurrentAnim + "gr_prop_gr_part_drill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
							Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_drill_01a", LoadDict(dict5), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict5), machineToolAnim.CurrentAnim + "gr_prop_gr_speeddrill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
							Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_speeddrill_01a", LoadDict(dict5), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCage, machineToolAnim.SyncScene, LoadDict(dict5), machineToolAnim.CurrentAnim + "gr_prop_gr_drillcage_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
							Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCage, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_drillcage_01a", LoadDict(dict5), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict5), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
							Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a", LoadDict(dict5), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict5), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
							Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a^1", LoadDict(dict5), 3000.0, -2f, -2f, 35f, 1148846080, 0);
						}
						if (machineToolAnim.Type == MachineType.Lathe)
						{
							if (machineToolAnim.Quality == MachineQuality.A_Low)
							{
								machineToolAnim.Machine = World.CreateProp(RequestModel("gr_prop_gr_lathe_01a"), machineToolAnim.OriginalPosition, machineToolAnim.OriginalRotation, dynamic: false, placeOnGround: false);
								machineToolAnim.Machine.IsPositionFrozen = true;
							}
							if (machineToolAnim.Quality == MachineQuality.C_High)
							{
								machineToolAnim.Machine = World.CreateProp(RequestModel("gr_prop_gr_lathe_01c"), machineToolAnim.OriginalPosition, machineToolAnim.OriginalRotation, dynamic: false, placeOnGround: false);
								machineToolAnim.Machine.IsPositionFrozen = true;
							}
							machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsLoad[random2.Next(0, machineToolAnim.PossibleAnimsLoad.Count)];
							string dict6 = "anim@amb@machinery@lathe@";
							if (machineToolAnim.MillPart != null)
							{
								machineToolAnim.MillPart.Delete();
							}
							if (machineToolAnim.MillCrateA != null)
							{
								machineToolAnim.MillCrateA.Delete();
							}
							if (machineToolAnim.MillCrateB != null)
							{
								machineToolAnim.MillCrateB.Delete();
							}
							if (machineToolAnim.MillCage != null)
							{
								machineToolAnim.MillCage.Delete();
							}
							LoadDict(dict6);
							machineToolAnim.MachineOffset = new Vector3(-0.2f, -0.6f, 0f);
							Vector3 offsetPosition6 = machineToolAnim.Machine.GetOffsetPosition(new Vector3(-0.2f, -0.6f, 0f));
							float heading6 = machineToolAnim.Machine.Heading;
							machineToolAnim.MillPart = World.CreateProp(RequestModel("gr_prop_gr_part_lathe_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
							machineToolAnim.MillCrateA = World.CreateProp(RequestModel("gr_prop_gr_2stackcrate_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
							machineToolAnim.MillCrateB = World.CreateProp(RequestModel("gr_prop_gr_2stackcrate_01a"), new Vector3(0f, 0f, 0f), dynamic: false, placeOnGround: false);
							machineToolAnim.SyncScene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, offsetPosition6.X, offsetPosition6.Y, offsetPosition6.Z, 0.0, 0.0, heading6, 2);
							Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict6), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
							Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict6), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict6), machineToolAnim.CurrentAnim + "gr_prop_gr_part_lathe_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
							Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_lathe_01a", LoadDict(dict6), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict6), machineToolAnim.CurrentAnim + "gr_prop_gr_lathe_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
							Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_lathe_01a", LoadDict(dict6), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict6), machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
							Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a", LoadDict(dict6), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict6), machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
							Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a^1", LoadDict(dict6), 3000.0, -2f, -2f, 35f, 1148846080, 0);
						}
					}
					machineToolAnim.Machine.IsPositionFrozen = true;
				}
				if (Function.Call<int>(Hash.GET_SYNCHRONIZED_SCENE_PHASE, machineToolAnim.SyncScene) >= 1065353216)
				{
					if (machineToolAnim.AnimStage == -1)
					{
						Random random3 = new Random();
						if (machineToolAnim.Type == MachineType.VertMill)
						{
							machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsLoad[random3.Next(0, machineToolAnim.PossibleAnimsLoad.Count)];
							string dict7 = "anim@amb@machinery@vertical_mill@";
							LoadDict(dict7);
							machineToolAnim.Machine.Position = machineToolAnim.OriginalPosition;
							machineToolAnim.Machine.Rotation = machineToolAnim.OriginalRotation;
							Vector3 offsetPosition7 = machineToolAnim.Machine.GetOffsetPosition(machineToolAnim.MachineOffset);
							float heading7 = machineToolAnim.Machine.Heading;
							machineToolAnim.SyncScene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, offsetPosition7.X, offsetPosition7.Y, offsetPosition7.Z, 0.0, 0.0, heading7, 2);
							if (machineToolAnim.Quality == MachineQuality.A_Low)
							{
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict7), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict7), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict7), machineToolAnim.CurrentAnim + "gr_prop_gr_part_mill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_mill_01a", LoadDict(dict7), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict7), machineToolAnim.CurrentAnim + "gr_prop_gr_vertmill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_vertmill_01a", LoadDict(dict7), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCage, machineToolAnim.SyncScene, LoadDict(dict7), machineToolAnim.CurrentAnim + "gr_prop_gr_millcage_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCage, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_millcage_01a", LoadDict(dict7), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict7), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a", LoadDict(dict7), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict7), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a^1", LoadDict(dict7), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							}
							if (machineToolAnim.Quality == MachineQuality.C_High)
							{
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict7), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict7), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict7), machineToolAnim.CurrentAnim + "gr_prop_gr_part_mill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_mill_01a", LoadDict(dict7), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict7), machineToolAnim.CurrentAnim + "gr_prop_gr_vertmill_01b", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_vertmill_01b", LoadDict(dict7), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCage, machineToolAnim.SyncScene, LoadDict(dict7), machineToolAnim.CurrentAnim + "gr_prop_gr_millcage_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCage, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_millcage_01a", LoadDict(dict7), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict7), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a", LoadDict(dict7), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict7), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a^1", LoadDict(dict7), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							}
						}
						if (machineToolAnim.Type == MachineType.SpeedMill)
						{
							machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsLoad[random3.Next(0, machineToolAnim.PossibleAnimsLoad.Count)];
							string dict8 = "anim@amb@machinery@speed_drill@";
							LoadDict(dict8);
							machineToolAnim.Machine.Position = machineToolAnim.OriginalPosition;
							machineToolAnim.Machine.Rotation = machineToolAnim.OriginalRotation;
							Vector3 offsetPosition8 = machineToolAnim.Machine.GetOffsetPosition(machineToolAnim.MachineOffset);
							float heading8 = machineToolAnim.Machine.Heading;
							machineToolAnim.SyncScene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, offsetPosition8.X, offsetPosition8.Y, offsetPosition8.Z, 0.0, 0.0, heading8, 2);
							if (machineToolAnim.Quality == MachineQuality.A_Low)
							{
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict8), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict8), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict8), machineToolAnim.CurrentAnim + "gr_prop_gr_part_drill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_drill_01a", LoadDict(dict8), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict8), machineToolAnim.CurrentAnim + "gr_prop_gr_speeddrill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_speeddrill_01a", LoadDict(dict8), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCage, machineToolAnim.SyncScene, LoadDict(dict8), machineToolAnim.CurrentAnim + "gr_prop_gr_drillcage_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCage, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_drillcage_01a", LoadDict(dict8), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict8), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a", LoadDict(dict8), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict8), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a^1", LoadDict(dict8), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							}
							if (machineToolAnim.Quality == MachineQuality.C_High)
							{
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict8), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict8), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict8), machineToolAnim.CurrentAnim + "gr_prop_gr_part_drill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_drill_01a", LoadDict(dict8), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict8), machineToolAnim.CurrentAnim + "gr_prop_gr_speeddrill_01b", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_speeddrill_01b", LoadDict(dict8), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCage, machineToolAnim.SyncScene, LoadDict(dict8), machineToolAnim.CurrentAnim + "gr_prop_gr_drillcage_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCage, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_drillcage_01a", LoadDict(dict8), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict8), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a", LoadDict(dict8), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict8), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a^1", LoadDict(dict8), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							}
						}
						if (machineToolAnim.Type == MachineType.Lathe)
						{
							machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsLoad[random3.Next(0, machineToolAnim.PossibleAnimsLoad.Count)];
							string dict9 = "anim@amb@machinery@lathe@";
							LoadDict(dict9);
							machineToolAnim.Machine.Position = machineToolAnim.OriginalPosition;
							machineToolAnim.Machine.Rotation = machineToolAnim.OriginalRotation;
							Vector3 offsetPosition9 = machineToolAnim.Machine.GetOffsetPosition(machineToolAnim.MachineOffset);
							float heading9 = machineToolAnim.Machine.Heading;
							machineToolAnim.SyncScene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, offsetPosition9.X, offsetPosition9.Y, offsetPosition9.Z, 0.0, 0.0, heading9, 2);
							if (machineToolAnim.Quality == MachineQuality.A_Low)
							{
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict9), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict9), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict9), machineToolAnim.CurrentAnim + "gr_prop_gr_part_lathe_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_lathe_01a", LoadDict(dict9), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict9), machineToolAnim.CurrentAnim + "gr_prop_gr_lathe_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_lathe_01a", LoadDict(dict9), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict9), machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a", LoadDict(dict9), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict9), machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a^1", LoadDict(dict9), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							}
							if (machineToolAnim.Quality == MachineQuality.C_High)
							{
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict9), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict9), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict9), machineToolAnim.CurrentAnim + "gr_prop_gr_part_lathe_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_lathe_01a", LoadDict(dict9), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict9), machineToolAnim.CurrentAnim + "gr_prop_gr_lathe_01c", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_lathe_01c", LoadDict(dict9), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict9), machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a", LoadDict(dict9), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict9), machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a^1", LoadDict(dict9), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							}
						}
						machineToolAnim.AnimStage = 0;
					}
					else if (machineToolAnim.AnimStage == 0)
					{
						Random random4 = new Random();
						if (machineToolAnim.Type == MachineType.VertMill)
						{
							machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsOperate[random4.Next(0, machineToolAnim.PossibleAnimsOperate.Count)];
							if (machineToolAnim.Quality == MachineQuality.A_Low)
							{
								machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsOperate[random4.Next(0, machineToolAnim.PossibleAnimsOperate.Count)];
							}
							if (machineToolAnim.Quality == MachineQuality.C_High)
							{
								machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsOperate[random4.Next(0, machineToolAnim.PossibleAnimsOperate.Count)];
							}
							string dict10 = "anim@amb@machinery@vertical_mill@";
							LoadDict(dict10);
							machineToolAnim.Machine.Position = machineToolAnim.OriginalPosition;
							machineToolAnim.Machine.Rotation = machineToolAnim.OriginalRotation;
							Vector3 offsetPosition10 = machineToolAnim.Machine.GetOffsetPosition(machineToolAnim.MachineOffset);
							float heading10 = machineToolAnim.Machine.Heading;
							machineToolAnim.SyncScene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, offsetPosition10.X, offsetPosition10.Y, offsetPosition10.Z, 0.0, 0.0, heading10, 2);
							if (machineToolAnim.Quality == MachineQuality.A_Low)
							{
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict10), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict10), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict10), machineToolAnim.CurrentAnim + "gr_prop_gr_part_mill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_mill_01a", LoadDict(dict10), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict10), machineToolAnim.CurrentAnim + "gr_prop_gr_vertmill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_vertmill_01a", LoadDict(dict10), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCage, machineToolAnim.SyncScene, LoadDict(dict10), machineToolAnim.CurrentAnim + "gr_prop_gr_millcage_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCage, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_millcage_01a", LoadDict(dict10), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict10), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a", LoadDict(dict10), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict10), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a^1", LoadDict(dict10), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							}
							if (machineToolAnim.Quality == MachineQuality.C_High)
							{
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict10), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict10), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict10), machineToolAnim.CurrentAnim + "gr_prop_gr_part_mill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_mill_01a", LoadDict(dict10), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict10), machineToolAnim.CurrentAnim + "gr_prop_gr_vertmill_01b", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_vertmill_01b", LoadDict(dict10), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCage, machineToolAnim.SyncScene, LoadDict(dict10), machineToolAnim.CurrentAnim + "gr_prop_gr_millcage_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCage, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_millcage_01a", LoadDict(dict10), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict10), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a", LoadDict(dict10), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict10), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a^1", LoadDict(dict10), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							}
						}
						if (machineToolAnim.Type == MachineType.SpeedMill)
						{
							machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsOperate[random4.Next(0, machineToolAnim.PossibleAnimsOperate.Count)];
							if (machineToolAnim.Quality == MachineQuality.A_Low)
							{
								machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsOperate[random4.Next(0, machineToolAnim.PossibleAnimsOperate.Count)];
							}
							if (machineToolAnim.Quality == MachineQuality.C_High)
							{
								machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsOperate[random4.Next(0, machineToolAnim.PossibleAnimsOperate.Count)];
							}
							string dict11 = "anim@amb@machinery@speed_drill@";
							LoadDict(dict11);
							machineToolAnim.Machine.Position = machineToolAnim.OriginalPosition;
							machineToolAnim.Machine.Rotation = machineToolAnim.OriginalRotation;
							Vector3 offsetPosition11 = machineToolAnim.Machine.GetOffsetPosition(machineToolAnim.MachineOffset);
							float heading11 = machineToolAnim.Machine.Heading;
							machineToolAnim.SyncScene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, offsetPosition11.X, offsetPosition11.Y, offsetPosition11.Z, 0.0, 0.0, heading11, 2);
							if (machineToolAnim.Quality == MachineQuality.A_Low)
							{
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict11), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict11), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict11), machineToolAnim.CurrentAnim + "gr_prop_gr_part_drill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_drill_01a", LoadDict(dict11), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict11), machineToolAnim.CurrentAnim + "gr_prop_gr_speeddrill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_speeddrill_01a", LoadDict(dict11), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCage, machineToolAnim.SyncScene, LoadDict(dict11), machineToolAnim.CurrentAnim + "gr_prop_gr_drillcage_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCage, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_drillcage_01a", LoadDict(dict11), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict11), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a", LoadDict(dict11), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict11), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a^1", LoadDict(dict11), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							}
							if (machineToolAnim.Quality == MachineQuality.C_High)
							{
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict11), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict11), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict11), machineToolAnim.CurrentAnim + "gr_prop_gr_part_drill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_drill_01a", LoadDict(dict11), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict11), machineToolAnim.CurrentAnim + "gr_prop_gr_speeddrill_01b", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_speeddrill_01b", LoadDict(dict11), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCage, machineToolAnim.SyncScene, LoadDict(dict11), machineToolAnim.CurrentAnim + "gr_prop_gr_drillcage_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCage, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_drillcage_01a", LoadDict(dict11), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict11), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a", LoadDict(dict11), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict11), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a^1", LoadDict(dict11), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							}
						}
						if (machineToolAnim.Type == MachineType.Lathe)
						{
							machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsOperate[random4.Next(0, machineToolAnim.PossibleAnimsOperate.Count)];
							if (machineToolAnim.Quality == MachineQuality.A_Low)
							{
								machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsOperate[random4.Next(0, machineToolAnim.PossibleAnimsOperate.Count)];
							}
							if (machineToolAnim.Quality == MachineQuality.C_High)
							{
								machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsOperate_hi[random4.Next(0, machineToolAnim.PossibleAnimsOperate_hi.Count)];
							}
							string dict12 = "anim@amb@machinery@lathe@";
							LoadDict(dict12);
							machineToolAnim.Machine.Position = machineToolAnim.OriginalPosition;
							machineToolAnim.Machine.Rotation = machineToolAnim.OriginalRotation;
							Vector3 offsetPosition12 = machineToolAnim.Machine.GetOffsetPosition(machineToolAnim.MachineOffset);
							float heading12 = machineToolAnim.Machine.Heading;
							machineToolAnim.SyncScene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, offsetPosition12.X, offsetPosition12.Y, offsetPosition12.Z, 0.0, 0.0, heading12, 2);
							if (machineToolAnim.Quality == MachineQuality.A_Low)
							{
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict12), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict12), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict12), machineToolAnim.CurrentAnim + "gr_prop_gr_part_lathe_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_lathe_01a", LoadDict(dict12), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict12), machineToolAnim.CurrentAnim + "gr_prop_gr_lathe_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_lathe_01a", LoadDict(dict12), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict12), machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a", LoadDict(dict12), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict12), machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a^1", LoadDict(dict12), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							}
							if (machineToolAnim.Quality == MachineQuality.C_High)
							{
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict12), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict12), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict12), machineToolAnim.CurrentAnim + "gr_prop_gr_part_lathe_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_lathe_01a", LoadDict(dict12), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict12), machineToolAnim.CurrentAnim + "gr_prop_gr_lathe_01c", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_lathe_01c", LoadDict(dict12), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict12), machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a", LoadDict(dict12), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict12), machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a^1", LoadDict(dict12), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							}
						}
						machineToolAnim.OperateCycles = random4.Next(1, 5);
						machineToolAnim.AnimStage = 1;
					}
					else if (machineToolAnim.AnimStage == 1)
					{
						Random random5 = new Random();
						if (machineToolAnim.CompletedCycles <= machineToolAnim.OperateCycles)
						{
							if (machineToolAnim.Type == MachineType.VertMill)
							{
								machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsOperate[random5.Next(0, machineToolAnim.PossibleAnimsOperate.Count)];
								if (machineToolAnim.Quality == MachineQuality.A_Low)
								{
									machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsOperate[random5.Next(0, machineToolAnim.PossibleAnimsOperate.Count)];
								}
								if (machineToolAnim.Quality == MachineQuality.C_High)
								{
									machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsOperate[random5.Next(0, machineToolAnim.PossibleAnimsOperate.Count)];
								}
								string dict13 = "anim@amb@machinery@vertical_mill@";
								LoadDict(dict13);
								machineToolAnim.Machine.Position = machineToolAnim.OriginalPosition;
								machineToolAnim.Machine.Rotation = machineToolAnim.OriginalRotation;
								Vector3 offsetPosition13 = machineToolAnim.Machine.GetOffsetPosition(machineToolAnim.MachineOffset);
								float heading13 = machineToolAnim.Machine.Heading;
								machineToolAnim.SyncScene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, offsetPosition13.X, offsetPosition13.Y, offsetPosition13.Z, 0.0, 0.0, heading13, 2);
								if (machineToolAnim.Quality == MachineQuality.A_Low)
								{
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict13), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict13), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict13), machineToolAnim.CurrentAnim + "gr_prop_gr_part_mill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_mill_01a", LoadDict(dict13), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict13), machineToolAnim.CurrentAnim + "gr_prop_gr_vertmill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_vertmill_01a", LoadDict(dict13), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCage, machineToolAnim.SyncScene, LoadDict(dict13), machineToolAnim.CurrentAnim + "gr_prop_gr_millcage_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCage, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_millcage_01a", LoadDict(dict13), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict13), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a", LoadDict(dict13), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict13), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a^1", LoadDict(dict13), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								}
								if (machineToolAnim.Quality == MachineQuality.C_High)
								{
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict13), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict13), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict13), machineToolAnim.CurrentAnim + "gr_prop_gr_part_mill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_mill_01a", LoadDict(dict13), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict13), machineToolAnim.CurrentAnim + "gr_prop_gr_vertmill_01b", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_vertmill_01b", LoadDict(dict13), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCage, machineToolAnim.SyncScene, LoadDict(dict13), machineToolAnim.CurrentAnim + "gr_prop_gr_millcage_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCage, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_millcage_01a", LoadDict(dict13), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict13), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a", LoadDict(dict13), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict13), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a^1", LoadDict(dict13), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								}
							}
							if (machineToolAnim.Type == MachineType.SpeedMill)
							{
								machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsOperate[random5.Next(0, machineToolAnim.PossibleAnimsOperate.Count)];
								if (machineToolAnim.Quality == MachineQuality.A_Low)
								{
									machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsOperate[random5.Next(0, machineToolAnim.PossibleAnimsOperate.Count)];
								}
								if (machineToolAnim.Quality == MachineQuality.C_High)
								{
									machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsOperate[random5.Next(0, machineToolAnim.PossibleAnimsOperate.Count)];
								}
								string dict14 = "anim@amb@machinery@speed_drill@";
								LoadDict(dict14);
								machineToolAnim.Machine.Position = machineToolAnim.OriginalPosition;
								machineToolAnim.Machine.Rotation = machineToolAnim.OriginalRotation;
								Vector3 offsetPosition14 = machineToolAnim.Machine.GetOffsetPosition(machineToolAnim.MachineOffset);
								float heading14 = machineToolAnim.Machine.Heading;
								machineToolAnim.SyncScene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, offsetPosition14.X, offsetPosition14.Y, offsetPosition14.Z, 0.0, 0.0, heading14, 2);
								if (machineToolAnim.Quality == MachineQuality.A_Low)
								{
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict14), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict14), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict14), machineToolAnim.CurrentAnim + "gr_prop_gr_part_drill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_drill_01a", LoadDict(dict14), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict14), machineToolAnim.CurrentAnim + "gr_prop_gr_speeddrill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_speeddrill_01a", LoadDict(dict14), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCage, machineToolAnim.SyncScene, LoadDict(dict14), machineToolAnim.CurrentAnim + "gr_prop_gr_drillcage_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCage, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_drillcage_01a", LoadDict(dict14), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict14), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a", LoadDict(dict14), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict14), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a^1", LoadDict(dict14), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								}
								if (machineToolAnim.Quality == MachineQuality.C_High)
								{
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict14), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict14), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict14), machineToolAnim.CurrentAnim + "gr_prop_gr_part_drill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_drill_01a", LoadDict(dict14), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict14), machineToolAnim.CurrentAnim + "gr_prop_gr_speeddrill_01b", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_speeddrill_01b", LoadDict(dict14), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCage, machineToolAnim.SyncScene, LoadDict(dict14), machineToolAnim.CurrentAnim + "gr_prop_gr_drillcage_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCage, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_drillcage_01a", LoadDict(dict14), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict14), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a", LoadDict(dict14), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict14), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a^1", LoadDict(dict14), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								}
							}
							if (machineToolAnim.Type == MachineType.Lathe)
							{
								machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsOperate[random5.Next(0, machineToolAnim.PossibleAnimsOperate.Count)];
								if (machineToolAnim.Quality == MachineQuality.A_Low)
								{
									machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsOperate[random5.Next(0, machineToolAnim.PossibleAnimsOperate.Count)];
								}
								if (machineToolAnim.Quality == MachineQuality.C_High)
								{
									machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsOperate_hi[random5.Next(0, machineToolAnim.PossibleAnimsOperate_hi.Count)];
								}
								string dict15 = "anim@amb@machinery@lathe@";
								LoadDict(dict15);
								machineToolAnim.Machine.Position = machineToolAnim.OriginalPosition;
								machineToolAnim.Machine.Rotation = machineToolAnim.OriginalRotation;
								Vector3 offsetPosition15 = machineToolAnim.Machine.GetOffsetPosition(machineToolAnim.MachineOffset);
								float heading15 = machineToolAnim.Machine.Heading;
								machineToolAnim.SyncScene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, offsetPosition15.X, offsetPosition15.Y, offsetPosition15.Z, 0.0, 0.0, heading15, 2);
								if (machineToolAnim.Quality == MachineQuality.A_Low)
								{
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict15), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict15), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict15), machineToolAnim.CurrentAnim + "gr_prop_gr_part_lathe_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_lathe_01a", LoadDict(dict15), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict15), machineToolAnim.CurrentAnim + "gr_prop_gr_lathe_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_lathe_01a", LoadDict(dict15), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict15), machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a", LoadDict(dict15), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict15), machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a^1", LoadDict(dict15), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								}
								if (machineToolAnim.Quality == MachineQuality.C_High)
								{
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict15), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict15), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict15), machineToolAnim.CurrentAnim + "gr_prop_gr_part_lathe_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_lathe_01a", LoadDict(dict15), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict15), machineToolAnim.CurrentAnim + "gr_prop_gr_lathe_01c", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_lathe_01c", LoadDict(dict15), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict15), machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a", LoadDict(dict15), 3000.0, -2f, -2f, 35f, 1148846080, 0);
									Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict15), machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
									Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a^1", LoadDict(dict15), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								}
							}
							machineToolAnim.CompletedCycles++;
						}
						else
						{
							machineToolAnim.AnimStage = 2;
						}
					}
					else if (machineToolAnim.AnimStage == 2)
					{
						machineToolAnim.CompletedCycles = 0;
						Random random6 = new Random();
						if (machineToolAnim.Type == MachineType.VertMill)
						{
							machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsUnload[random6.Next(0, machineToolAnim.PossibleAnimsUnload.Count)];
							string dict16 = "anim@amb@machinery@vertical_mill@";
							LoadDict(dict16);
							machineToolAnim.Machine.Position = machineToolAnim.OriginalPosition;
							machineToolAnim.Machine.Rotation = machineToolAnim.OriginalRotation;
							Vector3 offsetPosition16 = machineToolAnim.Machine.GetOffsetPosition(machineToolAnim.MachineOffset);
							float heading16 = machineToolAnim.Machine.Heading;
							machineToolAnim.SyncScene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, offsetPosition16.X, offsetPosition16.Y, offsetPosition16.Z, 0.0, 0.0, heading16, 2);
							if (machineToolAnim.Quality == MachineQuality.A_Low)
							{
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict16), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict16), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict16), machineToolAnim.CurrentAnim + "gr_prop_gr_part_mill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_mill_01a", LoadDict(dict16), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict16), machineToolAnim.CurrentAnim + "gr_prop_gr_vertmill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_vertmill_01a", LoadDict(dict16), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCage, machineToolAnim.SyncScene, LoadDict(dict16), machineToolAnim.CurrentAnim + "gr_prop_gr_millcage_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCage, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_millcage_01a", LoadDict(dict16), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict16), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a", LoadDict(dict16), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict16), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a^1", LoadDict(dict16), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							}
							if (machineToolAnim.Quality == MachineQuality.C_High)
							{
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict16), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict16), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict16), machineToolAnim.CurrentAnim + "gr_prop_gr_part_mill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_mill_01a", LoadDict(dict16), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict16), machineToolAnim.CurrentAnim + "gr_prop_gr_vertmill_01b", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_vertmill_01b", LoadDict(dict16), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCage, machineToolAnim.SyncScene, LoadDict(dict16), machineToolAnim.CurrentAnim + "gr_prop_gr_millcage_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCage, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_millcage_01a", LoadDict(dict16), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict16), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a", LoadDict(dict16), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict16), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_millcrate_01a^1", LoadDict(dict16), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							}
						}
						if (machineToolAnim.Type == MachineType.SpeedMill)
						{
							machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsUnload[random6.Next(0, machineToolAnim.PossibleAnimsUnload.Count)];
							string dict17 = "anim@amb@machinery@speed_drill@";
							LoadDict(dict17);
							machineToolAnim.Machine.Position = machineToolAnim.OriginalPosition;
							machineToolAnim.Machine.Rotation = machineToolAnim.OriginalRotation;
							Vector3 offsetPosition17 = machineToolAnim.Machine.GetOffsetPosition(machineToolAnim.MachineOffset);
							float heading17 = machineToolAnim.Machine.Heading;
							machineToolAnim.SyncScene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, offsetPosition17.X, offsetPosition17.Y, offsetPosition17.Z, 0.0, 0.0, heading17, 2);
							if (machineToolAnim.Quality == MachineQuality.A_Low)
							{
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict17), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict17), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict17), machineToolAnim.CurrentAnim + "gr_prop_gr_part_drill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_drill_01a", LoadDict(dict17), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict17), machineToolAnim.CurrentAnim + "gr_prop_gr_speeddrill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_speeddrill_01a", LoadDict(dict17), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCage, machineToolAnim.SyncScene, LoadDict(dict17), machineToolAnim.CurrentAnim + "gr_prop_gr_drillcage_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCage, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_drillcage_01a", LoadDict(dict17), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict17), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a", LoadDict(dict17), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict17), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a^1", LoadDict(dict17), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							}
							if (machineToolAnim.Quality == MachineQuality.C_High)
							{
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict17), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict17), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict17), machineToolAnim.CurrentAnim + "gr_prop_gr_part_drill_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_drill_01a", LoadDict(dict17), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict17), machineToolAnim.CurrentAnim + "gr_prop_gr_speeddrill_01b", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_speeddrill_01b", LoadDict(dict17), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCage, machineToolAnim.SyncScene, LoadDict(dict17), machineToolAnim.CurrentAnim + "gr_prop_gr_drillcage_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCage, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_drillcage_01a", LoadDict(dict17), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict17), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a", LoadDict(dict17), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict17), machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_3s_drillcrate_01a^1", LoadDict(dict17), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							}
						}
						if (machineToolAnim.Type == MachineType.Lathe)
						{
							machineToolAnim.CurrentAnim = machineToolAnim.PossibleAnimsUnload[random6.Next(0, machineToolAnim.PossibleAnimsUnload.Count)];
							string dict18 = "anim@amb@machinery@lathe@";
							LoadDict(dict18);
							machineToolAnim.Machine.Position = machineToolAnim.OriginalPosition;
							machineToolAnim.Machine.Rotation = machineToolAnim.OriginalRotation;
							Vector3 offsetPosition18 = machineToolAnim.Machine.GetOffsetPosition(machineToolAnim.MachineOffset);
							float heading18 = machineToolAnim.Machine.Heading;
							machineToolAnim.SyncScene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, offsetPosition18.X, offsetPosition18.Y, offsetPosition18.Z, 0.0, 0.0, heading18, 2);
							if (machineToolAnim.Quality == MachineQuality.A_Low)
							{
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict18), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict18), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict18), machineToolAnim.CurrentAnim + "gr_prop_gr_part_lathe_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_lathe_01a", LoadDict(dict18), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict18), machineToolAnim.CurrentAnim + "gr_prop_gr_lathe_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_lathe_01a", LoadDict(dict18), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict18), machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a", LoadDict(dict18), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict18), machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a^1", LoadDict(dict18), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							}
							if (machineToolAnim.Quality == MachineQuality.C_High)
							{
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Worker, machineToolAnim.SyncScene, LoadDict(dict18), machineToolAnim.CurrentAnim + "amy_skater_01", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Worker, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "amy_skater_01", LoadDict(dict18), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillPart, machineToolAnim.SyncScene, LoadDict(dict18), machineToolAnim.CurrentAnim + "gr_prop_gr_part_lathe_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillPart, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_part_lathe_01a", LoadDict(dict18), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.Machine, machineToolAnim.SyncScene, LoadDict(dict18), machineToolAnim.CurrentAnim + "gr_prop_gr_lathe_01c", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.Machine, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_lathe_01c", LoadDict(dict18), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, LoadDict(dict18), machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateA, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a", LoadDict(dict18), 3000.0, -2f, -2f, 35f, 1148846080, 0);
								Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, LoadDict(dict18), machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a^1", 3000.0, -2.0, 128, 0, 1148846080, 0);
								Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, machineToolAnim.MillCrateB, machineToolAnim.SyncScene, machineToolAnim.CurrentAnim + "gr_prop_gr_2stackcrate_01a^1", LoadDict(dict18), 3000.0, -2f, -2f, 35f, 1148846080, 0);
							}
						}
						machineToolAnim.AnimStage = -1;
					}
				}
			}
			return;
		}
		SetupAnims = true;
		Prop[] nearbyProps = World.GetNearbyProps(new Vector3(888.0508f, -3210.816f, -99.21804f), 200f);
		Prop[] array = nearbyProps;
		Prop[] array2 = array;
		foreach (Prop prop in array2)
		{
			if (prop.Model == RequestModel("gr_prop_gr_vertmill_01a") || prop.Model == RequestModel("gr_prop_gr_vertmill_01b") || prop.Model == RequestModel("gr_prop_gr_vertmill_01c"))
			{
				prop.Delete();
			}
			if (prop.Model == RequestModel("gr_prop_gr_speeddrill_01a") || prop.Model == RequestModel("gr_prop_gr_speeddrill_01b") || prop.Model == RequestModel("gr_prop_gr_speeddrill_01c"))
			{
				prop.Delete();
			}
			if (prop.Model == RequestModel("gr_prop_gr_lathe_01a") || prop.Model == RequestModel("gr_prop_gr_lathe_01b") || prop.Model == RequestModel("gr_prop_gr_lathe_01c"))
			{
				prop.Delete();
			}
		}
		foreach (WeaponMachineAnimation machineToolAnim2 in MachineToolAnims)
		{
			if (machineToolAnim2.Machine != null)
			{
				machineToolAnim2.Machine.Delete();
			}
			if (machineToolAnim2.Worker != null)
			{
				machineToolAnim2.Worker.Delete();
			}
			if (machineToolAnim2.MillPart2 != null)
			{
				machineToolAnim2.MillPart2.Delete();
			}
			if (machineToolAnim2.MillPart != null)
			{
				machineToolAnim2.MillPart.Delete();
			}
			if (machineToolAnim2.MillCrateB != null)
			{
				machineToolAnim2.MillCrateB.Delete();
			}
			if (machineToolAnim2.MillCrateA != null)
			{
				machineToolAnim2.MillCrateA.Delete();
			}
			if (machineToolAnim2.MillCage != null)
			{
				machineToolAnim2.MillCage.Delete();
			}
		}
		MachineToolAnims.Clear();
		MachineToolAnims.Add(new WeaponMachineAnimation(new Vector3(902.4192f, -3213.753f, -99.30193f), new Vector3(0f, 0f, 4.022075f), MachineType.VertMill));
		MachineToolAnims.Add(new WeaponMachineAnimation(new Vector3(893.432f, -3227.026f, -99.2501f), new Vector3(0f, 0f, -179.3321f), MachineType.SpeedMill));
		MachineToolAnims.Add(new WeaponMachineAnimation(new Vector3(901.7711f, -3228.326f, -99.28338f), new Vector3(0f, 0f, 90.66769f), MachineType.Lathe));
		MachineToolAnims.Add(new WeaponMachineAnimation(new Vector3(905.7312f, -3226.933f, -99.28416f), new Vector3(0f, 0f, 90.66769f), MachineType.Lathe));
		MachineToolAnims.Add(new WeaponMachineAnimation(new Vector3(909.9189f, -3226.936f, -99.28465f), new Vector3(0f, 0f, -179.3321f), MachineType.SpeedMill));
		MachineToolAnims.Add(new WeaponMachineAnimation(new Vector3(891.7285f, -3196.032f, -99.17258f), new Vector3(0f, 0f, 5.625502f), MachineType.Lathe));
		MachineToolAnims.Add(new WeaponMachineAnimation(new Vector3(888.4329f, -3206.185f, -99.1861f), new Vector3(0f, 0f, 15.66773f), MachineType.SpeedMill));
		MachineToolAnims.Add(new WeaponMachineAnimation(new Vector3(888.0508f, -3210.816f, -99.21804f), new Vector3(0f, 0f, -154.3322f), MachineType.VertMill));
		MachineToolAnims.Add(new WeaponMachineAnimation(new Vector3(890.3634f, -3225.182f, -99.2288f), new Vector3(0f, 0f, 109.6254f), MachineType.Lathe));
		MachineToolAnims.Add(new WeaponMachineAnimation(new Vector3(902.2666f, -3220.243f, -99.30193f), new Vector3(0f, 0f, -75.79315f), MachineType.SpeedMill));
	}
}
