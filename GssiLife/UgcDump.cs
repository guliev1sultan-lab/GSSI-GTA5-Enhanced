using System;
using System.Globalization;
using System.IO;
using System.Text;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal static class UgcDump
{
	private static readonly string[] Keys = new string[304]
	{
		"mission", "air", "amb", "anim", "anims", "anm", "anmD", "ar", "ar0", "ar1",
		"ar10", "ar11", "ar2", "ar3", "ar4", "ar5", "ar6", "ar7", "ar8", "ar9",
		"area", "ars", "asi", "atix", "bce", "blkr", "blp", "brd", "brmax", "brord",
		"brtit", "brtyp", "bs", "bs0", "bs1", "bs10", "bs11", "bs2", "bs3", "bs4",
		"bs5", "bs6", "bs7", "bs8", "bs9", "bsa", "bsa0", "bsa1", "bsa10", "bsa11",
		"bsa2", "bsa3", "bsa4", "bsa5", "bsa6", "bsa7", "bsa8", "bsa9", "chpt", "chpts",
		"chvc", "chvs", "col", "colr", "corc", "crt", "cst", "csts", "cv", "debugOnlyVersion",
		"disp", "dr", "dur", "dur0", "dur1", "dur10", "dur11", "dur2", "dur3", "dur4",
		"dur5", "dur6", "dur7", "dur8", "dur9", "ed", "ent", "ents", "epos", "erot",
		"fcs", "feid", "fmbs", "fmnm", "frng", "ftyp", "fvec", "fwd", "grp", "gt",
		"hclr", "hcst", "head", "hr", "ibs", "ibs0", "ibs1", "ibs10", "ibs11", "ibs2",
		"ibs3", "ibs4", "ibs5", "ibs6", "ibs7", "ibs8", "ibs9", "id", "idx", "idx0",
		"idx1", "idx10", "idx11", "idx2", "idx3", "idx4", "idx5", "idx6", "idx7", "idx8",
		"idx9", "iei", "indx", "int", "inte", "ita", "la", "loc", "look", "look0",
		"look1", "look10", "look11", "look2", "look3", "look4", "look5", "look6", "look7", "look8",
		"look9", "max", "me", "min", "mn", "modt", "mrd", "mt", "mvdr", "mvdrs",
		"mvmt", "name", "nd", "num", "numv", "pat", "pd", "pds", "pedi", "pid",
		"plnkp", "pop", "port", "pos", "pos0", "pos1", "pos10", "pos11", "pos2", "pos3",
		"pos4", "pos5", "pos6", "pos7", "pos8", "pos9", "pp", "prps", "ptrl", "rad",
		"rel", "rot", "rspd", "sa", "scen", "scl", "scro", "scro0", "scro1", "scro10",
		"scro11", "scro2", "scro3", "scro4", "scro5", "scro6", "scro7", "scro8", "scro9", "sdst",
		"sear", "seccam", "seccams", "sh", "spd", "sprt", "sr", "sro", "st", "ta",
		"tag", "tags", "tar", "tco", "time", "tohud", "toid", "toid0", "toid1", "toid10",
		"toid11", "toid2", "toid3", "toid4", "toid5", "toid6", "toid7", "toid8", "toid9", "tot",
		"totyp", "totyp0", "totyp1", "totyp10", "totyp11", "totyp2", "totyp3", "totyp4", "totyp5", "totyp6",
		"totyp7", "totyp8", "totyp9", "trg", "tri", "trlr", "trv", "typ", "var", "vce",
		"vco", "vcst", "vds", "veh", "vehv", "vh", "visr", "vmn", "vmx", "vrange",
		"vsize", "vwidth", "want", "wblk", "wfak", "wnum", "wpn", "wrpc", "wrpc0", "wrpc1",
		"wrpc10", "wrpc11", "wrpc2", "wrpc3", "wrpc4", "wrpc5", "wrpc6", "wrpc7", "wrpc8", "wrpc9",
		"wrph", "wrph0", "wrph1", "wrph10", "wrph11", "wrph2", "wrph3", "wrph4", "wrph5", "wrph6",
		"wrph7", "wrph8", "wrph9", "wvs"
	};

	internal static readonly string[] Files = new string[986]
	{
		"Tuner_Setup_1", "Tuner_Setup_2", "Tuner_Setup_3", "Tuner_Setup_4", "Tuner_Prep_Elevator_Pass_1", "Tuner_Prep_Elevator_Pass_2", "Tuner_Prep_Key_Codes_1", "Tuner_Prep_Key_Codes_2", "Tuner_Prep_Scope_Transporter_1", "Tuner_Prep_Scope_Transporter_2",
		"Tuner_Prep_Virus_1", "Tuner_Prep_Virus_2", "Tuner_Prep_Thermal_Charges_1", "Tuner_Prep_Thermal_Charges_2", "Tuner_Prep_Signal_Jammers_1", "Tuner_Prep_Signal_Jammers_2", "Tuner_Prep_Container_Manifest_1", "Tuner_Prep_Container_Manifest_2", "Tuner_Prep_Train_Schedule_1", "Tuner_Prep_Train_Schedule_2",
		"Tuner_Prep_Inside_Man_1", "Tuner_Prep_Inside_Man_2", "Tuner_Prep_Stunt_Ramp_1", "Tuner_Prep_Stunt_Ramp_2", "Tuner_Prep_IAA_Pass_1", "Tuner_Prep_IAA_Pass_2", "Tuner_Prep_Sewer_Schematics_1", "Tuner_Prep_Sewer_Schematics_2", "Tuner_Prep_Meth_Labs_1", "Tuner_Prep_Meth_Labs_2",
		"Tuner_Prep_Meth_Tanker_1", "Tuner_Prep_Meth_Tanker_2", "Tuner_Prep_Locate_Bunker_1", "Tuner_Prep_Locate_Bunker_2", "Tuner_Prep_Locate_Bunker_3", "Tuner_Prep_Locate_Bunker_4", "Tuner_Prep_Warehouse_Defences_1", "Tuner_Prep_Warehouse_Defences_2", "Sum2_Drug_Problem_1", "Sum2_Drug_Problem_2",
		"Sum2_Drug_Problem_3", "Sum2_Paparazzi_1", "Sum2_Paparazzi_2", "Sum2_Paparazzi_3", "Smuggler_Resupply_Magnet_0", "Smuggler_Resupply_Magnet_1", "Smuggler_Resupply_Magnet_2", "Smuggler_Resupply_Trailer_0", "Smuggler_Resupply_Trailer_1", "Smuggler_Resupply_Trailer_2",
		"Smuggler_Resupply_Plane_0", "Smuggler_Resupply_Plane_1", "Smuggler_Resupply_Plane_2", "Smuggler_Resupply_RC_0", "Smuggler_Resupply_RC_1", "Smuggler_Resupply_RC_2", "Smuggler_Sell_Trailer_0", "Smuggler_Sell_Trailer_1", "Smuggler_Sell_Trailer_2", "Smuggler_Sell_Trailer_3",
		"Smuggler_Sell_Trailer_4", "Smuggler_Sell_Dune_Buggy_0", "Smuggler_Sell_Dune_Buggy_1", "Smuggler_Sell_Dune_Buggy_2", "Smuggler_Sell_Dune_Buggy_3", "Smuggler_Sell_Dune_Buggy_4", "Smuggler_Sell_Agile_0", "Smuggler_Sell_Agile_1", "Smuggler_Sell_Agile_2", "Smuggler_Sell_Agile_3",
		"Smuggler_Sell_Agile_4", "Sum2_Hack_Plane_1", "Sum2_Hack_Plane_2", "Sum2_Hack_Plane_3", "Sum2_Ocean_Drop_1", "Sum2_Ocean_Drop_2", "Sum2_Ocean_Drop_3", "Kortz26_Tool_Cutter_0", "Kortz26_Tool_Cutter_1", "Kortz26_Tool_Cutter_2",
		"Kortz26_Tool_Drills_0", "Kortz26_Tool_Drills_1", "Kortz26_Tool_Drills_2", "Kortz26_Disrupt_EMP_0", "Kortz26_Disrupt_EMP_1", "Kortz26_Disrupt_EMP_2", "Kortz26_Disrupt_Equipment_0", "Kortz26_Disrupt_Equipment_1", "Kortz26_Disrupt_Equipment_2", "Kortz26_Disrupt_Routes_0",
		"Kortz26_Disrupt_Routes_1", "Kortz26_Disrupt_Routes_2", "Kortz26_Equipment_Device_0", "Kortz26_Equipment_Device_1", "Kortz26_Equipment_Device_2", "Kortz26_Equipment_Codes_0", "Kortz26_Equipment_Codes_1", "Kortz26_Equipment_Codes_2", "Kortz26_Equipment_Weapons_0", "Kortz26_Equipment_Weapons_1",
		"Kortz26_Equipment_Weapons_2", "Kortz26_Equipment_Weapons_3", "Kortz26_Equipment_Weapons_4", "Kortz26_Entry_Delivery_0", "Kortz26_Entry_Delivery_1", "Kortz26_Entry_Delivery_2", "Kortz26_Entry_Hazmat_0", "Kortz26_Entry_Hazmat_1", "Kortz26_Entry_Hazmat_2", "Kortz26_Entry_Cloner_0",
		"Kortz26_Entry_Cloner_1", "Kortz26_Entry_Cloner_2", "Kortz26_Entry_Tactical_0", "Kortz26_Entry_Tactical_1", "Kortz26_Entry_Tactical_2", "Kortz26_Scope_0", "Kortz26_Scope_1", "Kortz26_Scope_2", "Xmas25_420_Survival_0", "Xmas25_420_Survival_1",
		"Xmas25_420_Survival_2", "Xmas25_420_Survival_3", "Xmas25_420_Survival_4", "Xmas25_420_Survival_8", "Xmas25_420_Survival_9", "RE_Valentines_Cheater_0", "RE_Valentines_Cheater_1", "RE_Valentines_Cheater_2", "RE_Valentines_Cheater_3", "RE_Valentines_Cheater_4",
		"RE_Valentines_Cheater_5", "RE_Valentines_Cheater_6", "RE_Valentines_Cheater_7", "RE_Valentines_Cheater_8", "RE_Valentines_Cheater_9", "RE_Survival_Launch_0", "RE_Getaway_0", "RE_Getaway_1", "RE_Getaway_2", "RE_Getaway_3",
		"RE_Getaway_4", "RE_Getaway_5", "RE_Getaway_6", "RE_Getaway_7", "RE_Getaway_8", "RE_Getaway_9", "RE_Getaway_10", "RE_Getaway_11", "RE_Getaway_12", "RE_Getaway_13",
		"RE_Getaway_14", "Xmas25_Odd_Job_Postal_0", "Xmas25_Odd_Job_Postal_1", "Xmas25_Odd_Job_Postal_2", "Xmas25_Odd_Job_Postal_3", "Xmas25_Odd_Job_Postal_4", "Xmas25_Odd_Job_Postal_5", "Xmas25_Odd_Job_Postal_6", "Xmas25_Odd_Job_Postal_7", "Xmas25_Odd_Job_Postal_8",
		"Xmas25_Odd_Job_Postal_9", "Xmas25_Odd_Job_Forklift_0", "Xmas25_Odd_Job_Forklift_1", "Xmas25_Odd_Job_Forklift_2", "Xmas25_Odd_Job_Firefighter_Car_0", "Xmas25_Odd_Job_Firefighter_Car_1", "Xmas25_Odd_Job_Firefighter_Car_2", "Xmas25_Odd_Job_Firefighter_Car_3", "Xmas25_Odd_Job_Firefighter_Car_4", "Xmas25_Odd_Job_Firefighter_Car_5",
		"Xmas25_Odd_Job_Firefighter_Car_6", "Xmas25_Odd_Job_Firefighter_Car_7", "Xmas25_Odd_Job_Firefighter_Car_8", "Xmas25_Odd_Job_Firefighter_Car_9", "Xmas25_Odd_Job_Firefighter_House_0", "Xmas25_Odd_Job_Firefighter_House_1", "Xmas25_Odd_Job_Firefighter_House_2", "Xmas25_Odd_Job_Firefighter_House_3", "Xmas25_Odd_Job_Firefighter_House_4", "Xmas25_Odd_Job_Firefighter_House_5",
		"Xmas25_Odd_Job_Firefighter_House_6", "Xmas25_Odd_Job_Firefighter_House_7", "Xmas25_Odd_Job_Firefighter_House_8", "Xmas25_Odd_Job_Firefighter_House_9", "Xmas25_Odd_Job_Firefighter_Prop_0", "Xmas25_Odd_Job_Firefighter_Prop_1", "Xmas25_Odd_Job_Firefighter_Prop_2", "Xmas25_Odd_Job_Firefighter_Prop_3", "Xmas25_Odd_Job_Firefighter_Prop_4", "Xmas25_Odd_Job_Firefighter_Prop_5",
		"Xmas25_Odd_Job_Firefighter_Prop_6", "Xmas25_Odd_Job_Firefighter_Prop_7", "Xmas25_Odd_Job_Firefighter_Prop_8", "Xmas25_Odd_Job_Firefighter_Prop_9", "Xmas25_Odd_Job_Firefighter_Cat_0", "Xmas25_Odd_Job_Firefighter_Cat_1", "Xmas25_Odd_Job_Firefighter_Cat_2", "Xmas25_Odd_Job_Firefighter_Cat_3", "Xmas25_Odd_Job_Firefighter_Cat_4", "Xmas25_Odd_Job_Firefighter_Cat_5",
		"Xmas25_Odd_Job_Firefighter_Cat_6", "Xmas25_Odd_Job_Firefighter_Cat_7", "Xmas25_Odd_Job_Firefighter_Cat_8", "Xmas25_Odd_Job_Firefighter_Cat_9", "Xmas25_Odd_Job_Firefighter_Gas_0", "Xmas25_Odd_Job_Firefighter_Gas_1", "Xmas25_Odd_Job_Firefighter_Gas_2", "Xmas25_Odd_Job_Firefighter_Gas_3", "Xmas25_Odd_Job_Firefighter_Gas_4", "Xmas25_Odd_Job_Firefighter_Gas_5",
		"Xmas25_Odd_Job_Firefighter_Gas_6", "Xmas25_Odd_Job_Firefighter_Gas_7", "Xmas25_Odd_Job_Firefighter_Gas_8", "Xmas25_Odd_Job_Firefighter_Gas_9", "Sum25_Odd_Job_Medical_0", "Sum25_Odd_Job_Security_0", "Sum25_Odd_Job_Security_1", "Sum25_Weed_Delivery_0", "Sum25_Weed_Delivery_1", "Sum25_Weed_Delivery_2",
		"Sum25_Weed_Delivery_3", "Sum25_Weed_Delivery_4", "Sum25_Weed_Molotov_0", "Sum25_Weed_Molotov_1", "Sum25_Weed_Molotov_2", "Sum25_Weed_Turf_War_0", "Sum25_Weed_Turf_War_1", "Sum25_Weed_Turf_War_2", "Sum25_Weed_On_Fire_0", "Sum25_Weed_On_Fire_1",
		"Sum25_Weed_On_Fire_2", "Sum25_Weed_Fertilizer_0", "Sum25_Weed_Fertilizer_1", "Sum25_Weed_Fertilizer_2", "Sum25_Higgins_Tour_0", "Sum25_Higgins_Tour_1", "Sum25_Higgins_Tour_2", "Sum25_Higgins_Tour_3", "Sum25_Higgins_Tour_4", "Sum25_Higgins_Parachute_0",
		"Sum25_Higgins_Parachute_1", "Sum25_Higgins_Parachute_2", "Sum25_Higgins_Yacht_0", "Sum25_Higgins_Yacht_1", "Sum25_Higgins_Yacht_2", "Sum25_Higgins_Chase_0", "Sum25_Higgins_Chase_1", "Sum25_Higgins_Chase_2", "Sum25_Higgins_Impound_0", "Sum25_Higgins_Impound_1",
		"Sum25_Higgins_Impound_2", "Sum25_CarWash_Customer_0", "Sum25_CarWash_Customer_1", "Sum25_CarWash_Customer_2", "Sum25_CarWash_Customer_3", "Sum25_CarWash_Customer_4", "Sum25_CarWash_Customer_5", "Sum25_CarWash_Customer_6", "Sum25_CarWash_Customer_7", "Sum25_CarWash_Customer_8",
		"Sum25_CarWash_Customer_9", "Sum25_CarWash_Customer_10", "Sum25_CarWash_Customer_11", "Sum25_CarWash_Customer_12", "Sum25_CarWash_Customer_13", "Sum25_CarWash_Customer_14", "Sum25_CarWash_Customer_15", "Sum25_CarWash_Customer_16", "Sum25_CarWash_Customer_17", "Sum25_CarWash_Customer_18",
		"Sum25_CarWash_Customer_19", "Sum25_CarWash_Stockade_0", "Sum25_CarWash_Stockade_1", "Sum25_CarWash_Stockade_2", "Sum25_CarWash_Burn_Cash_0", "Sum25_CarWash_Burn_Cash_1", "Sum25_CarWash_Burn_Cash_2", "Sum25_CarWash_Sports_Car_0", "Sum25_CarWash_Sports_Car_1", "Sum25_CarWash_Sports_Car_2",
		"Sum25_CarWash_Steal_Cash_0", "Sum25_CarWash_Steal_Cash_1", "Sum25_CarWash_Steal_Cash_2", "RE_Community_0", "RE_Community_1", "RE_Community_2", "Arms_Trafficking_Cargobob_0", "Arms_Trafficking_Cargobob_1", "Arms_Trafficking_Cargobob_2", "Arms_Trafficking_Cargobob_3",
		"Arms_Trafficking_Cargobob_4", "Arms_Trafficking_Plane_0", "Arms_Trafficking_Plane_1", "Arms_Trafficking_Plane_2", "Arms_Trafficking_Plane_3", "Arms_Trafficking_Plane_4", "Arms_Trafficking_Ratel_0", "Arms_Trafficking_Ratel_1", "Arms_Trafficking_Ratel_2", "Arms_Trafficking_Ratel_3",
		"Arms_Trafficking_Ratel_4", "Arms_Trafficking_Rival_0", "Arms_Trafficking_Rival_1", "Arms_Trafficking_Rival_2", "Arms_Trafficking_Rival_3", "Arms_Trafficking_Rival_4", "Hacker_Prep_Bandito_Stash_0", "Hacker_Prep_Bandito_Stash_1", "Hacker_Prep_Bandito_Stash_2", "Hacker_Prep_Thermal_Charges_0",
		"Hacker_Prep_Thermal_Charges_1", "Hacker_Prep_Thermal_Charges_2", "Hacker_Prep_Malware_0", "Hacker_Prep_Malware_1", "Hacker_Prep_Malware_2", "Hacker_Prep_EMP_0", "Hacker_Prep_EMP_1", "Hacker_Prep_EMP_2", "Hacker_Prep_Heli_0", "Hacker_Prep_Heli_1",
		"Hacker_Prep_Heli_2", "Hacker_Prep_Voice_0", "Hacker_Prep_Voice_1", "Hacker_Prep_Voice_2", "Hacker_Prep_Armor_0", "Hacker_Prep_Armor_1", "Hacker_Prep_Armor_2", "Hacker_Prep_Military_Equipment_0", "Hacker_Prep_Military_Equipment_1", "Hacker_Prep_Military_Equipment_2",
		"Hacker_Prep_Override_Key_0", "Hacker_Prep_Override_Key_1", "Hacker_Prep_Override_Key_2", "Hacker_Prep_Plant_Device_0", "Hacker_Prep_Plant_Device_1", "Hacker_Prep_Plant_Device_2", "Hacker_Prep_Sonar_Equipment_0", "Hacker_Prep_Sonar_Equipment_1", "Hacker_Prep_Sonar_Equipment_2", "Hacker_Prep_Tula_0",
		"Hacker_Prep_Tula_1", "Hacker_Prep_Tula_2", "Hacker_Finale_Plane_0", "Hacker_Finale_Zancudo_0", "Hacker_Finale_Tiki_0", "Hacker_Finale_Whistle_0", "Hacker_Finale_Whistle_1", "Hacker_Finale_Whistle_2", "Dispatch_Bomb_0", "Dispatch_Bomb_1",
		"Dispatch_Bomb_2", "Dispatch_Bomb_3", "Dispatch_Bomb_4", "Dispatch_Bomb_5", "Dispatch_Bomb_6", "Dispatch_Bomb_7", "Dispatch_Bomb_8", "Dispatch_Bomb_9", "Dispatch_Drugs_0", "Dispatch_Drugs_1",
		"Dispatch_Drugs_2", "Dispatch_Drugs_3", "Dispatch_Drugs_4", "Dispatch_Drugs_5", "Dispatch_Drugs_6", "Dispatch_Drugs_7", "Dispatch_Drugs_8", "Dispatch_Drugs_9", "Dispatch_Drugs_10", "Dispatch_Drugs_11",
		"Dispatch_Drugs_12", "Dispatch_Drugs_13", "Dispatch_Drugs_14", "Dispatch_Vigilante_0", "Dispatch_Vigilante_1", "Dispatch_Vigilante_2", "Dispatch_Vigilante_3", "Dispatch_Vigilante_4", "Dispatch_Vigilante_5", "Dispatch_Vigilante_6",
		"Dispatch_Vigilante_7", "Dispatch_Vigilante_8", "Dispatch_Vigilante_9", "Dispatch_Vigilante_10", "Dispatch_Vigilante_11", "Dispatch_Vigilante_12", "Dispatch_Vigilante_13", "Dispatch_Vigilante_14", "Dispatch_Taco_0", "Dispatch_Taco_1",
		"Dispatch_Taco_2", "Dispatch_Taco_3", "Dispatch_Taco_4", "Dispatch_Taco_5", "Dispatch_Taco_6", "Dispatch_Taco_7", "Dispatch_Taco_8", "Dispatch_Taco_9", "Dispatch_Informant_0", "Dispatch_Informant_1",
		"Dispatch_Informant_2", "Dispatch_Informant_3", "Dispatch_Informant_4", "Dispatch_Informant_5", "Dispatch_Informant_6", "Dispatch_Informant_7", "Dispatch_Informant_8", "Dispatch_Informant_9", "Dispatch_Prisoner_Transport_0", "Dispatch_Prisoner_Transport_1",
		"Dispatch_Prisoner_Transport_2", "Dispatch_Prisoner_Transport_3", "Dispatch_Prisoner_Transport_4", "Dispatch_Prisoner_Transport_5", "Dispatch_Prisoner_Transport_6", "Dispatch_Heli_0", "Dispatch_Heli_1", "Dispatch_Heli_2", "Dispatch_Heli_3", "Dispatch_Heli_4",
		"Dispatch_Heli_5", "Dispatch_Heli_6", "Dispatch_Heli_7", "Dispatch_Heli_8", "Dispatch_Heli_9", "Daily_Bounty_0", "Daily_Bounty_1", "Daily_Bounty_2", "Daily_Bounty_3", "Daily_Bounty_4",
		"Daily_Bounty_5", "Daily_Bounty_6", "Daily_Bounty_7", "Daily_Bounty_8", "Daily_Bounty_9", "Daily_Bounty_10", "Daily_Bounty_11", "Daily_Bounty_12", "Daily_Bounty_13", "Daily_Bounty_14",
		"Bounty_Arcade_0", "Bounty_Arcade_1", "Bounty_Arcade_2", "Bounty_Clubhouse_0", "Bounty_Clubhouse_1", "Bounty_Clubhouse_2", "Bounty_Intimidation_0", "Bounty_Intimidation_1", "Bounty_Intimidation_2", "Bounty_Prison_Bus_0",
		"Bounty_Prison_Bus_1", "Bounty_Prison_Bus_2", "Bounty_Robbery_0", "Bounty_Robbery_1", "Bounty_Robbery_2", "Salvage_Finale_Cargo_Ship_0", "Salvage_Finale_Mission_Row_0", "Salvage_Finale_Arena_0", "Salvage_Finale_Casino_0", "Salvage_Finale_Submarine_0",
		"Salvage_Prep_Disrupt_Air_0", "Salvage_Prep_Disrupt_Air_1", "Salvage_Prep_Disrupt_Air_2", "Salvage_Prep_Disrupt_Equipment_0", "Salvage_Prep_Disrupt_Equipment_1", "Salvage_Prep_Disrupt_Equipment_2", "Salvage_Prep_Disrupt_Armor_0", "Salvage_Prep_Disrupt_Armor_1", "Salvage_Prep_Disrupt_Armor_2", "Salvage_Prep_Disrupt_Personnel_0",
		"Salvage_Prep_Disrupt_Personnel_1", "Salvage_Prep_Disrupt_Personnel_2", "Salvage_Prep_Disrupt_Weapons_0", "Salvage_Prep_Disrupt_Weapons_1", "Salvage_Prep_Disrupt_Weapons_2", "Salvage_Prep_Coast_Guard_0", "Salvage_Prep_Coast_Guard_1", "Salvage_Prep_Coast_Guard_2", "Salvage_Prep_Skylift_0", "Salvage_Prep_Skylift_1",
		"Salvage_Prep_Skylift_2", "Salvage_Prep_Police_Heli_0", "Salvage_Prep_Police_Heli_1", "Salvage_Prep_Police_Heli_2", "Salvage_Prep_Tactical_0", "Salvage_Prep_Tactical_1", "Salvage_Prep_Tactical_2", "Salvage_Prep_Signal_Jammer_0", "Salvage_Prep_Signal_Jammer_1", "Salvage_Prep_Signal_Jammer_2",
		"Salvage_Prep_Arena_Pass_0", "Salvage_Prep_Arena_Pass_1", "Salvage_Prep_Arena_Pass_2", "Salvage_Prep_LSDS_Van_0", "Salvage_Prep_LSDS_Van_1", "Salvage_Prep_LSDS_Van_2", "Salvage_Prep_Key_Card_0", "Salvage_Prep_Key_Card_1", "Salvage_Prep_Key_Card_2", "Salvage_Prep_Avisa_0",
		"Salvage_Prep_Avisa_1", "Salvage_Prep_Avisa_2", "Salvage_Prep_Sonar_Equipment_0", "Salvage_Prep_Sonar_Equipment_1", "Salvage_Prep_Sonar_Equipment_2", "Salvage_Task_Boat_0", "Salvage_Task_Boat_1", "Salvage_Task_Boat_2", "Salvage_Task_Bolt_Cutters_0", "Salvage_Task_Bolt_Cutters_1",
		"Salvage_Task_Bolt_Cutters_2", "Salvage_Task_Flares_0", "Salvage_Task_Flares_1", "Salvage_Task_Flares_2", "Salvage_Task_Getaway_Vehicle_0", "Salvage_Task_Getaway_Vehicle_1", "Salvage_Task_Getaway_Vehicle_2", "Salvage_Task_Weapon_Stash_1", "Salvage_Task_Weapon_Stash_2", "Salvage_Task_Stun_Guns_0",
		"Salvage_Task_Stun_Guns_1", "Salvage_Task_Stun_Guns_2", "Salvage_Task_Panic_Outfits_0", "Salvage_Task_Panic_Outfits_1", "Salvage_Task_Panic_Outfits_2", "Salvage_Task_Truck_0", "Salvage_Task_Truck_1", "Salvage_Task_Truck_2", "Salvage_Task_Gas_Masks_0", "Salvage_Task_Gas_Masks_1",
		"Salvage_Task_Gas_Masks_2", "Salvage_Task_Rappel_Equipment_0", "Salvage_Task_Rappel_Equipment_1", "Salvage_Task_Rappel_Equipment_2", "Salvage_Task_Scuba_Equipment_0", "Salvage_Task_Scuba_Equipment_1", "Salvage_Task_Scuba_Equipment_2", "Salvage_Task_Blowtorch_0", "Salvage_Task_Blowtorch_1", "Salvage_Task_Blowtorch_2",
		"Salvage_Scope_Docks_0", "Salvage_Scope_Mission_Row_0", "Salvage_Scope_Arena_0", "Salvage_Scope_Casino_0", "Salvage_Scope_Submarine_0", "RE_Christmas_Truck_0", "Bike_Time_Trial_0", "Bike_Time_Trial_1", "Bike_Time_Trial_2", "Bike_Time_Trial_3",
		"Bike_Time_Trial_4", "Bike_Time_Trial_5", "Bike_Time_Trial_6", "Bike_Time_Trial_8", "Bike_Time_Trial_9", "Bike_Time_Trial_10", "Bike_Time_Trial_11", "Bike_Time_Trial_12", "Bike_Time_Trial_13", "Bike_Time_Trial_14",
		"Smuggler_Operation_Carrier_0", "Smuggler_Operation_Airstrike_0", "Smuggler_Operation_Airstrike_1", "Smuggler_Operation_Airstrike_2", "Smuggler_Operation_Facility_0", "Smuggler_Operation_Facility_1", "Smuggler_Operation_Facility_2", "Smuggler_Basement_0", "RE_Armored_Truck_0", "RE_Armored_Truck_1",
		"RE_Armored_Truck_2", "RE_Armored_Truck_3", "RE_Armored_Truck_4", "RE_Armored_Truck_5", "RE_Armored_Truck_6", "RE_Armored_Truck_7", "RE_Armored_Truck_8", "RE_Armored_Truck_9", "RE_Maze_Bank_1", "Daily_Stash_House_1",
		"Daily_Stash_House_2", "Daily_Stash_House_3", "Daily_Stash_House_4", "Daily_Stash_House_5", "Daily_Stash_House_6", "Daily_Stash_House_7", "Daily_Stash_House_8", "Daily_Stash_House_9", "Daily_Stash_House_10", "Daily_Stash_House_11",
		"Daily_Stash_House_12", "Daily_Stash_House_13", "Daily_Stash_House_14", "Daily_Stash_House_15", "Daily_Stash_House_16", "Daily_Stash_House_17", "Daily_Stash_House_18", "Daily_Stash_House_19", "Daily_Stash_House_20", "Daily_Stash_House_21",
		"Daily_Stash_House_22", "Daily_Stash_House_23", "Daily_Stash_House_24", "Daily_Stash_House_25", "Xmas22_Phone_Crop_Dusting_1", "Xmas22_Phone_Crop_Dusting_2", "Xmas22_Phone_Crop_Dusting_3", "Xmas22_Phone_Sprinklers_1", "Xmas22_Phone_Sprinklers_2", "Xmas22_Phone_Sprinklers_3",
		"Xmas22_Phone_Vehicle_Bomb_1", "Xmas22_Phone_Vehicle_Bomb_2", "Xmas22_Phone_Vehicle_Bomb_3", "Xmas22_Phone_Supply_Line_1", "Xmas22_Phone_Supply_Line_2", "Xmas22_Phone_Supply_Line_3", "Xmas22_Phone_Drug_Lord_1", "Xmas22_Phone_Drug_Lord_2", "Xmas22_Phone_Drug_Lord_3", "Xmas22_Sell_Paperboy_1",
		"Xmas22_Sell_Paperboy_2", "Xmas22_Sell_Paperboy_3", "Xmas22_Sell_Paperboy_4", "Xmas22_Sell_Paperboy_5", "Xmas22_Sell_Police_Sting_1", "Xmas22_Sell_Police_Sting_2", "Xmas22_Sell_Police_Sting_3", "Xmas22_Sell_Police_Sting_4", "Xmas22_Sell_Police_Sting_5", "Xmas22_Sell_Stash_1",
		"Xmas22_Sell_Stash_2", "Xmas22_Sell_Stash_3", "Xmas22_Sell_Stash_4", "Xmas22_Sell_Stash_5", "Xmas22_Source_Chemical_Spill_1", "Xmas22_Source_Chemical_Spill_2", "Xmas22_Source_Chemical_Spill_3", "Xmas22_Source_Volatile_Chemicals_1", "Xmas22_Source_Volatile_Chemicals_2", "Xmas22_Source_Volatile_Chemicals_3",
		"Xmas22_Source_Grain_1", "Xmas22_Source_Grain_2", "Xmas22_Source_Grain_3", "Xmas22_Source_Air_Drop_1", "Xmas22_Source_Air_Drop_2", "Xmas22_Source_Air_Drop_3", "Xmas22_Source_Vans_1", "Xmas22_Source_Vans_2", "Xmas22_Source_Vans_3", "Xmas22_Setup_1",
		"Xmas22_Setup_2", "Xmas22_Setup_3", "Xmas22_Setup_4", "Xmas22_Setup_5", "RE_Store_Robbery_1", "RE_Store_Robbery_2", "RE_Store_Robbery_3", "RE_Store_Robbery_4", "RE_Store_Robbery_5", "RE_Store_Robbery_6",
		"RE_Store_Robbery_7", "RE_Store_Robbery_8", "RE_Store_Robbery_9", "RE_Store_Robbery_10", "RE_Store_Robbery_11", "RE_Store_Robbery_12", "RE_Store_Robbery_13", "RE_Store_Robbery_14", "RE_Store_Robbery_15", "RE_Store_Robbery_16",
		"RE_Store_Robbery_17", "RE_Store_Robbery_18", "RE_Store_Robbery_19", "RE_Store_Robbery_20", "RE_Store_Robbery_21", "RE_Store_Robbery_22", "RE_Store_Robbery_23", "RE_Store_Robbery_24", "RE_Store_Robbery_25", "RE_Gang_Convoy_1",
		"RE_Gang_Convoy_2", "RE_Gang_Convoy_3", "RE_Gang_Convoy_4", "RE_Gang_Convoy_5", "RE_Gang_Convoy_6", "RE_Gang_Convoy_7", "Sum2_Ammunation_1", "Sum2_Tugboat_1", "Sum2_Tugboat_2", "Sum2_Tugboat_3",
		"Sum2_Tugboat_4", "Sum2_Tugboat_5", "Sum2_Truck_1", "Sum2_Truck_2", "Sum2_Truck_3", "Sum2_Truck_4", "Sum2_Truck_5", "Sum2_Juggernaut_1", "Sum2_Juggernaut_2", "Sum2_Juggernaut_3",
		"Sum2_Juggernaut_4", "Sum2_Juggernaut_5", "Sum2_Auto_Shop_1", "Sum2_Auto_Shop_2", "Sum2_Auto_Shop_3", "Sum2_Underwater_Cargo_1", "Sum2_Underwater_Cargo_2", "Sum2_Underwater_Cargo_3", "Sum2_Motherboard_1", "Sum2_Motherboard_2",
		"Sum2_Motherboard_3", "Sum2_Rooftop_Container_1", "Sum2_Rooftop_Container_2", "Sum2_Rooftop_Container_3", "Sum2_Bar_Resupply_1", "Sum2_Bar_Resupply_2", "Sum2_Bar_Resupply_3", "Sum2_Bar_Resupply_4", "Sum2_Bar_Resupply_5", "Sum2_Bar_Resupply_6",
		"Sum2_Bar_Resupply_7", "Sum2_Bar_Resupply_8", "Sum2_Bar_Resupply_9", "Sum2_Bar_Resupply_10", "RE_Cerberus_1", "RE_Cerberus_2", "RE_Cerberus_3", "RE_Cerberus_4", "RE_Cerberus_5", "RE_Cerberus_6",
		"RE_Cerberus_7", "RE_Cerberus_8", "RE_Cerberus_9", "RE_Cerberus_10", "RE_Cerberus_11", "RE_Cerberus_12", "RE_Crime_Scene_1", "RE_Crime_Scene_2", "RE_Crime_Scene_3", "RE_Crime_Scene_4",
		"RE_Crime_Scene_5", "RE_Crime_Scene_6", "RE_Crime_Scene_7", "RE_Crime_Scene_8", "RE_Crime_Scene_9", "RE_Crime_Scene_10", "RE_Parachuter_1", "RE_Parachuter_2", "RE_Parachuter_3", "RE_Parachuter_4",
		"RE_Parachuter_5", "RE_Smuggler_Plane_1", "RE_Smuggler_Plane_2", "RE_Smuggler_Plane_3", "RE_Smuggler_Plane_4", "RE_Smuggler_Plane_5", "GR_Skydiving_1", "GR_Skydiving_2", "GR_Skydiving_3", "GR_Skydiving_4",
		"GR_Skydiving_5", "GR_Skydiving_6", "GR_Skydiving_7", "GR_Skydiving_8", "GR_Skydiving_9", "GR_Skydiving_10", "GR_Skydiving_11", "GR_Skydiving_12", "GR_Skydiving_13", "GR_Skydiving_14",
		"GR_Skydiving_15", "GR_Skydiving_16", "GR_Skydiving_17", "GR_Skydiving_18", "GR_Skydiving_19", "GR_Skydiving_20", "GR_Skydiving_21", "GR_Skydiving_22", "GR_Skydiving_23", "GR_Skydiving_24",
		"GR_Skydiving_25", "RE_Phantom_Car_1", "RE_Metal_Detector_1", "RE_Metal_Detector_2", "RE_Metal_Detector_3", "RE_Metal_Detector_4", "RE_Metal_Detector_5", "RE_Metal_Detector_6", "RE_Metal_Detector_7", "RE_Metal_Detector_8",
		"RE_Metal_Detector_9", "RE_Metal_Detector_10", "Fixer_Setup_1", "Fixer_Prep_Nightclub_1", "Fixer_Prep_Nightclub_2", "Fixer_Prep_Yacht_1", "Fixer_Prep_Yacht_2", "Fixer_Prep_Limo_1", "Fixer_Prep_Limo_2", "Fixer_Prep_Way_In_1",
		"Fixer_Prep_Way_In_2", "Fixer_Prep_Families_1", "Fixer_Prep_Families_2", "Fixer_Prep_Ballas_1", "Fixer_Prep_Ballas_2", "Fixer_Hit_Taxi_1", "Fixer_Hit_Taxi_2", "Fixer_Hit_Taxi_3", "Fixer_Hit_Golfing_1", "Fixer_Hit_Golfing_2",
		"Fixer_Hit_Golfing_3", "Fixer_Hit_Motel_1", "Fixer_Hit_Motel_2", "Fixer_Hit_Motel_3", "Fixer_Hit_List_1", "Fixer_Hit_List_2", "Fixer_Hit_List_3", "Fixer_Hit_Attack_1", "Fixer_Hit_Attack_2", "Fixer_Hit_Attack_3",
		"Fixer_Hit_Construction_1", "Fixer_Hit_Construction_2", "Fixer_Hit_Construction_3", "Fixer_Hit_Joyrider_1", "Fixer_Hit_Joyrider_2", "Fixer_Hit_Joyrider_3", "Fixer_Hit_Vehicles_1", "Fixer_Hit_Vehicles_2", "Fixer_Hit_Vehicles_3", "Fixer_Contract_Recovery_Package_1",
		"Fixer_Contract_Recovery_Package_2", "Fixer_Contract_Recovery_Vehicle_1", "Fixer_Contract_Recovery_Vehicle_2", "Fixer_Contract_Recovery_Vehicle_3", "Fixer_Contract_Assault_1", "Fixer_Contract_Assault_2", "Fixer_Contract_Assault_3", "Fixer_Contract_Assault_4", "Fixer_Contract_Assault_5", "Fixer_Contract_Rescue_1",
		"Fixer_Contract_Rescue_2", "Fixer_Contract_Rescue_3", "Fixer_Contract_Rescue_4", "Fixer_Contract_Rescue_5", "Fixer_Contract_Protect_1", "Fixer_Contract_Protect_2", "Fixer_Contract_Protect_3", "Fixer_Contract_Protect_4", "Fixer_Contract_Protect_5", "Fixer_Contract_Tail_1",
		"Fixer_Contract_Tail_2", "Fixer_Contract_Tail_3", "Fixer_Contract_Tail_4", "Fixer_Contract_Tail_5", "RE_Golden_Gun_1", "RE_Golden_Gun_2", "RE_Golden_Gun_3", "RE_Golden_Gun_4", "RE_Golden_Gun_5", "RE_Golden_Gun_6",
		"RE_Golden_Gun_7", "RE_Golden_Gun_8", "RE_Golden_Gun_9", "RE_Golden_Gun_10", "DJ_KM_Skate_Clothing_1", "DJ_KM_Chakra_Stones_1", "DJ_MM_Rental_Car_1", "DJ_MM_Slippers_1", "DJ_PT_Equipment_1", "DJ_PT_Champagne_1",
		"Prep_Pilot_1", "Prep_Pilot_2", "Prep_Pilot_3", "Prep_Pilot2_1", "Prep_Pilot2_2", "Prep_Pilot2_3", "Prep_Scoping_Intro_1", "Prep_Scoping_Smuggler_1", "Prep_Scoping_Smuggler_2", "Prep_Scoping_Smuggler_3",
		"Prep_Scoping_Smuggler_4", "Prep_Scoping_Smuggler_5", "Prep_Scoping_Party_1", "Prep_Scoping_Return_1", "Prep_Scoping_Island_1", "Prep_Scoping_Island_2", "Prep_Scoping_Island_3", "Prep_Vehicles_Stealth_Heli_1", "Prep_Vehicles_Stealth_Heli_2", "Prep_Vehicles_Stealth_Heli_3",
		"Prep_Vehicles_Stealth_Heli2_1", "Prep_Vehicles_Gunboat_1", "Prep_Vehicles_Gunboat2_1", "Prep_Vehicles_Gunboat2_2", "Prep_Vehicles_Gunboat2_3", "Prep_Vehicles_Smuggler_Boat_1", "Prep_Vehicles_Smuggler_Boat_2", "Prep_Vehicles_Smuggler_Boat_3", "Prep_Vehicles_Smuggler_Plane_1", "Prep_Vehicles_Smuggler_Plane_2",
		"Prep_Vehicles_Smuggler_Plane_3", "Prep_Vehicles_Stealth_Plane_1", "Prep_Vehicles_Stealth_Plane_2", "Prep_Vehicles_Stealth_Plane_3", "Prep_Equipment_Demolition_Charges_1", "Prep_Equipment_Demolition_Charges_2", "Prep_Equipment_Acetylene_Torch_1", "Prep_Equipment_Acetylene_Torch_2", "Prep_Equipment_Acetylene_Torch_3", "Prep_Equipment_Plasma_Cutter_1",
		"Prep_Equipment_Plasma_Cutter_2", "Prep_Equipment_Plasma_Cutter_3", "Prep_Equipment_Safe_Codes_1", "Prep_Equipment_Safe_Codes_2", "Prep_Equipment_Safe_Codes_3", "Prep_Equipment_Fingerprint_Cracker_1", "Prep_Equipment_Fingerprint_Cracker_2", "Prep_Equipment_Fingerprint_Cracker_3", "Prep_Equipment_Sonar_Jammer_1", "Prep_Equipment_Sonar_Jammer_2",
		"Prep_Equipment_Sonar_Jammer_3", "Prep_Weapons_1", "Prep_Weapons_2", "Prep_Weapons_3", "Prep_Weapons2_1", "Prep_Weapons2_2", "Prep_Weapons2_3", "Prep_Disruption_Weapons_1", "Prep_Disruption_Weapons_2", "Prep_Disruption_Weapons_3",
		"Prep_Disruption_Armor_1", "Prep_Disruption_Armor_2", "Prep_Disruption_Armor_3", "Prep_Disruption_Backup_1", "Prep_Disruption_Backup_2", "Prep_Disruption_Backup_3", "RE_DrugVehicle_1", "RE_DrugVehicle_2", "RE_DrugVehicle_3", "RE_DrugVehicle_4",
		"RE_DrugVehicle_5", "RE_DrugVehicle_6", "RE_DrugVehicle_7", "RE_DrugVehicle_8", "RE_DrugVehicle_9", "RE_DrugVehicle_10", "RE_DrugVehicle_11", "RE_DrugVehicle_12", "RE_DrugVehicle_13", "RE_DrugVehicle_14",
		"RE_DrugVehicle_15", "RE_DrugVehicle_16", "RE_DrugVehicle_17", "RE_DrugVehicle_18", "RE_DrugVehicle_19", "RE_DrugVehicle_20", "RE_DrugVehicle_21", "RE_DrugVehicle_22", "RE_DrugVehicle_23", "RE_DrugVehicle_24",
		"RE_DrugVehicle_25", "RE_DrugVehicle_26", "RE_DrugVehicle_27", "RE_DrugVehicle_28", "RE_DrugVehicle_29", "RE_DrugVehicle_30", "RE_MovieProps_DrinksGlobe_1", "RE_MovieProps_DrinksGlobe_2", "RE_MovieProps_DrinksGlobe_3", "RE_MovieProps_Sarcophagus_1",
		"RE_MovieProps_Sarcophagus_2", "RE_MovieProps_Sarcophagus_3", "RE_MovieProps_TigerRug_1", "RE_MovieProps_TigerRug_2", "RE_MovieProps_TigerRug_3", "BB_FactoryRaid_1", "BB_FactoryRaid_2", "BB_FactoryRaid_3", "Arms_Ratel_0", "Arms_Ratel_1",
		"Arms_Ratel_2", "Arms_Ratel_3", "Arms_Ratel_4", "Hacker_CargoPlane_0", "Hacker_FinaleTiki_0", "Salvage_Sell_0"
	};

	private static int next;

	private static int startAt;

	internal static string Base;

	internal static string Dir => Path.Combine(Base ?? Path.Combine(Path.GetDirectoryName(typeof(UgcDump).Assembly.Location), "GssiLife"), "ugc");

	internal static void Tick()
	{
		if (next >= Files.Length)
		{
			return;
		}
		if (startAt == 0)
		{
			startAt = Game.GameTime + 20000;
		}
		else
		{
			if (Game.GameTime < startAt)
			{
				return;
			}
			string text = Files[next++];
			string path = Path.Combine(Dir, text + ".json");
			if (File.Exists(path))
			{
				return;
			}
			try
			{
				Directory.CreateDirectory(Dir);
				if (!Function.Call<bool>(Hash.DATAFILE_LOAD_OFFLINE_UGC, text, 0))
				{
					GssiLog.Write("ugc " + text + ": not loaded");
					return;
				}
				long dict = Function.Call<long>(Hash.DATAFILE_GET_FILE_DICT, 0);
				StringBuilder stringBuilder = new StringBuilder();
				Dict(stringBuilder, dict, 0);
				Function.Call(Hash.DATAFILE_DELETE, 0);
				File.WriteAllText(path, stringBuilder.ToString());
				GssiLog.Write("ugc " + text + ": " + stringBuilder.Length + " chars");
			}
			catch (Exception ex)
			{
				GssiLog.Write("ugc " + text + ": " + ex.Message);
			}
		}
	}

	private static string F(float v)
	{
		return v.ToString("R", CultureInfo.InvariantCulture);
	}

	private static string S(string v)
	{
		return "\"" + (v ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
	}

	private static void V(StringBuilder sb, Vector3 v)
	{
		sb.Append('[').Append(F(v.X)).Append(',')
			.Append(F(v.Y))
			.Append(',')
			.Append(F(v.Z))
			.Append(']');
	}

	private static void Dict(StringBuilder sb, long dict, int depth)
	{
		sb.Append('{');
		bool flag = true;
		string[] keys = Keys;
		foreach (string text in keys)
		{
			int num = Function.Call<int>(Hash.DATADICT_GET_TYPE, dict, text);
			if (num <= 0)
			{
				continue;
			}
			if (!flag)
			{
				sb.Append(',');
			}
			flag = false;
			sb.Append(S(text)).Append(':');
			switch (num)
			{
			case 1:
				sb.Append(Function.Call<bool>(Hash.DATADICT_GET_BOOL, dict, text) ? "true" : "false");
				break;
			case 2:
				sb.Append(Function.Call<int>(Hash.DATADICT_GET_INT, dict, text));
				break;
			case 3:
				sb.Append(F(Function.Call<float>(Hash.DATADICT_GET_FLOAT, dict, text)));
				break;
			case 4:
				sb.Append(S(Function.Call<string>(Hash.DATADICT_GET_STRING, dict, text)));
				break;
			case 5:
				V(sb, Function.Call<Vector3>(Hash.DATADICT_GET_VECTOR, dict, text));
				break;
			case 6:
				if (depth < 12)
				{
					Dict(sb, Function.Call<long>(Hash.DATADICT_GET_DICT, dict, text), depth + 1);
				}
				else
				{
					sb.Append("null");
				}
				break;
			case 7:
				if (depth < 12)
				{
					Array(sb, Function.Call<long>(Hash.DATADICT_GET_ARRAY, dict, text), depth + 1);
				}
				else
				{
					sb.Append("null");
				}
				break;
			default:
				sb.Append("null");
				break;
			}
		}
		sb.Append('}');
	}

	private static void Array(StringBuilder sb, long arr, int depth)
	{
		sb.Append('[');
		int num = Function.Call<int>(Hash.DATAARRAY_GET_COUNT, arr);
		for (int i = 0; i < num && i < 2000; i++)
		{
			if (i > 0)
			{
				sb.Append(',');
			}
			switch (Function.Call<int>(Hash.DATAARRAY_GET_TYPE, arr, i))
			{
			case 1:
				sb.Append(Function.Call<bool>(Hash.DATAARRAY_GET_BOOL, arr, i) ? "true" : "false");
				break;
			case 2:
				sb.Append(Function.Call<int>(Hash.DATAARRAY_GET_INT, arr, i));
				break;
			case 3:
				sb.Append(F(Function.Call<float>(Hash.DATAARRAY_GET_FLOAT, arr, i)));
				break;
			case 4:
				sb.Append(S(Function.Call<string>(Hash.DATAARRAY_GET_STRING, arr, i)));
				break;
			case 5:
				V(sb, Function.Call<Vector3>(Hash.DATAARRAY_GET_VECTOR, arr, i));
				break;
			case 6:
				Dict(sb, Function.Call<long>(Hash.DATAARRAY_GET_DICT, arr, i), depth + 1);
				break;
			case 7:
				sb.Append("null");
				break;
			default:
				sb.Append("null");
				break;
			}
		}
		sb.Append(']');
	}
}
