using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class BunkerStaffScenes
{
	private sealed class Act
	{
		internal readonly int Id;

		internal readonly string Dict;

		internal readonly string[] Clips;

		internal readonly string[] PropModels;

		internal readonly string[][] PropClips;

		internal Act(int id, string dict, string[] clips, string[] propModels, string[][] propClips)
		{
			Id = id;
			Dict = dict;
			Clips = clips;
			PropModels = propModels;
			PropClips = propClips;
		}
	}

	private sealed class Outfit
	{
		internal readonly int[] Comps;

		internal readonly int Hat;

		internal readonly int Glasses;

		internal readonly string Weapon;

		internal Outfit(int[] comps, int hat, int glasses, string weapon)
		{
			Comps = comps;
			Hat = hat;
			Glasses = glasses;
			Weapon = weapon;
		}
	}

	private sealed class Scene
	{
		internal Act Act;

		internal Ped Ped;

		internal Prop[] Props;

		internal Vector3 Pos;

		internal float Heading;

		internal int Handle = -1;

		internal int Clip;
	}

	private static readonly Act[] Acts = new Act[12]
	{
		new Act(168, "anim@amb@board_room@diagram_blueprints@", new string[12]
		{
			"base_amy_skater_01", "coffee_grab_01_amy_skater_01", "draw_circles_01_amy_skater_01", "idle_01_amy_skater_01", "idle_02_amy_skater_01", "idle_03_amy_skater_01", "idle_04_amy_skater_01", "look_around_01_amy_skater_01", "look_around_02_amy_skater_01", "look_around_03_amy_skater_01",
			"look_around_04_amy_skater_01", "look_around_05_amy_skater_01"
		}, new string[1] { "prop_mug_04" }, new string[12][]
		{
			new string[1] { "base_prop_mug_04" },
			new string[1] { "coffee_grab_01_prop_mug_04" },
			new string[1] { "draw_circles_01_prop_mug_04" },
			new string[1] { "idle_01_prop_mug_04" },
			new string[1] { "idle_02_prop_mug_04" },
			new string[1] { "idle_03_prop_mug_04" },
			new string[1] { "idle_04_prop_mug_04" },
			new string[1] { "look_around_01_prop_mug_04" },
			new string[1] { "look_around_02_prop_mug_04" },
			new string[1] { "look_around_03_prop_mug_04" },
			new string[1] { "look_around_04_prop_mug_04" },
			new string[1] { "look_around_05_prop_mug_04" }
		}),
		new Act(170, "anim@amb@range@weapon_test@", new string[3] { "base_amy_skater_01", "weapon_test_busrt_01_amy_skater_01", "weapon_inspect_01_amy_skater_01" }, new string[1] { "w_ar_assaultrifle" }, new string[3][]
		{
			new string[1] { "base_w_ar_assaultriflemk2" },
			new string[1] { "weapon_test_busrt_01_w_ar_assaultriflemk2" },
			new string[1] { "weapon_inspect_01_w_ar_assaultrifle" }
		}),
		new Act(171, "anim@amb@range@weapon_test@", new string[2] { "weapon_inspect_01_amy_skater_01", "weapon_inspect_02_amy_skater_01" }, new string[4] { "prop_pencil_01", "prop_notepad_02", "w_ar_assaultrifle_mag1", "w_ar_assaultrifle" }, new string[2][]
		{
			new string[4] { "weapon_inspect_01_prop_pencil_01", "weapon_inspect_01_prop_notepad_02", "weapon_inspect_01_w_ar_assaultrifle_mag1", "weapon_inspect_01_w_ar_assaultrifle" },
			new string[4] { "weapon_inspect_02_prop_pencil_01", "weapon_inspect_02_prop_notepad_02", "weapon_inspect_02_w_ar_assaultrifle_mag1", "weapon_inspect_02_w_ar_assaultrifle" }
		}),
		new Act(173, "anim@amb@board_room@stenographer@paper@", new string[11]
		{
			"base_right_amy_skater_01", "tired_01_right_amy_skater_01", "tired_02_right_amy_skater_01", "break_01_right_amy_skater_01", "look_around_01_right_amy_skater_01", "idle_01_right_amy_skater_01", "glance_board_01_right_amy_skater_01", "glance_board_02_right_amy_skater_01", "reach_out_01_right_amy_skater_01", "stretch_01_right_amy_skater_01",
			"thinking_01_right_amy_skater_01"
		}, new string[2] { "prop_pencil_01", "v_ilev_chair02_ped" }, new string[11][]
		{
			new string[2] { "base_right_prop_pencil_01", "base_right_v_ilev_chair02_ped" },
			new string[2] { "tired_01_right_prop_pencil_01", "tired_01_right_v_ilev_chair02_ped" },
			new string[2] { "tired_02_right_prop_pencil_01", "tired_02_right_v_ilev_chair02_ped" },
			new string[2] { "break_01_right_prop_pencil_01", "break_01_right_v_ilev_chair02_ped" },
			new string[2] { "look_around_01_right_prop_pencil_01", "look_around_01_right_v_ilev_chair02_ped" },
			new string[2] { "idle_01_right_prop_pencil_01", "idle_01_right_v_ilev_chair02_ped" },
			new string[2] { "glance_board_01_right_prop_pencil_01", "glance_board_01_right_v_ilev_chair02_ped" },
			new string[2] { "glance_board_02_right_prop_pencil_01", "glance_board_02_right_v_ilev_chair02_ped" },
			new string[2] { "reach_out_01_right_prop_pencil_01", "reach_out_01_right_v_ilev_chair02_ped" },
			new string[2] { "stretch_01_right_prop_pencil_01", "stretch_01_right_v_ilev_chair02_ped" },
			new string[2] { "thinking_01_right_prop_pencil_01", "thinking_01_right_v_ilev_chair02_ped" }
		}),
		new Act(174, "anim@amb@board_room@stenographer@computer@", new string[12]
		{
			"tired_01_right_amy_skater_01", "disgusted_01_right_amy_skater_01", "disgusted_02_right_amy_skater_01", "glance_board_01_right_amy_skater_01", "glance_board_02_right_amy_skater_01", "glance_board_03_right_amy_skater_01", "idle_01_right_amy_skater_01", "idle_02_right_amy_skater_01", "investigate_computer_01_right_amy_skater_01", "look_around_01_right_amy_skater_01",
			"look_around_02_right_amy_skater_01", "scratch_leg_01_right_amy_skater_01"
		}, new string[2] { "gr_prop_GR_Chair02_ped", "gr_prop_gr_laptop_01c" }, new string[12][]
		{
			new string[2] { "tired_01_right_v_ilev_chair02_ped", "tired_01_right_gr_prop_gr_laptop_01a" },
			new string[2] { "disgusted_01_right_v_ilev_chair02_ped", "disgusted_01_right_gr_prop_gr_laptop_01a" },
			new string[2] { "disgusted_02_right_v_ilev_chair02_ped", "disgusted_02_right_gr_prop_gr_laptop_01a" },
			new string[2] { "glance_board_01_right_v_ilev_chair02_ped", "glance_board_01_right_gr_prop_gr_laptop_01a" },
			new string[2] { "glance_board_02_right_v_ilev_chair02_ped", "glance_board_02_right_gr_prop_gr_laptop_01a" },
			new string[2] { "glance_board_03_right_v_ilev_chair02_ped", "glance_board_03_right_gr_prop_gr_laptop_01a" },
			new string[2] { "idle_01_right_v_ilev_chair02_ped", "idle_01_right_gr_prop_gr_laptop_01a" },
			new string[2] { "idle_02_right_v_ilev_chair02_ped", "idle_02_right_gr_prop_gr_laptop_01a" },
			new string[2] { "investigate_computer_01_right_v_ilev_chair02_ped", "investigate_computer_01_right_gr_prop_gr_laptop_01a" },
			new string[2] { "look_around_01_right_v_ilev_chair02_ped", "look_around_01_right_gr_prop_gr_laptop_01a" },
			new string[2] { "look_around_02_right_v_ilev_chair02_ped", "look_around_02_right_gr_prop_gr_laptop_01a" },
			new string[2] { "scratch_leg_01_right_v_ilev_chair02_ped", "scratch_leg_01_right_gr_prop_gr_laptop_01a" }
		}),
		new Act(175, "anim@amb@board_room@whiteboard@", new string[17]
		{
			"base_amy_skater_01", "curious_01_amy_skater_01", "disgust_01_amy_skater_01", "examine_close_01_amy_skater_01", "idle_01_amy_skater_01", "idle_02_amy_skater_01", "idle_03_amy_skater_01", "idle_04_amy_skater_01", "knuckle_crack_01_amy_skater_01", "look_around_01_amy_skater_01",
			"look_around_02_amy_skater_01", "read_02_amy_skater_01", "read_01_amy_skater_01", "read_03_amy_skater_01", "think_01_amy_skater_01", "think_02_amy_skater_01", "tired_01_amy_skater_01"
		}, new string[0], new string[17][]
		{
			new string[0],
			new string[0],
			new string[0],
			new string[0],
			new string[0],
			new string[0],
			new string[0],
			new string[0],
			new string[0],
			new string[0],
			new string[0],
			new string[0],
			new string[0],
			new string[0],
			new string[0],
			new string[0],
			new string[0]
		}),
		new Act(176, "anim@amb@board_room@supervising@", new string[18]
		{
			"confused_01_lo_amy_skater_01", "counting_01_lo_amy_skater_01", "dissaproval_01_lo_amy_skater_01", "idle_01_lo_amy_skater_01", "idle_02_lo_amy_skater_01", "observe_04_lo_amy_skater_01", "look_around_01_lo_amy_skater_01", "look_around_02_amy_skater_01", "look_left_01_amy_skater_01", "observe_05_lo_amy_skater_01",
			"look_left_02_amy_skater_01", "look_right_01_amy_skater_01", "look_right_02_amy_skater_01", "look_up_01_amy_skater_01", "look_up_02_amy_skater_01", "observe_01_lo_amy_skater_01", "observe_02_lo_amy_skater_01", "observe_03_lo_amy_skater_01"
		}, new string[2] { "prop_pencil_01", "bkr_prop_fakeid_clipboard_01a" }, new string[18][]
		{
			new string[2] { "confused_01_lo_prop_pencil_01", "confused_01_lo_bkr_prop_fakeid_clipboard_01a" },
			new string[2] { "counting_01_lo_prop_pencil_01", "counting_01_lo_bkr_prop_fakeid_clipboard_01a" },
			new string[2] { "dissaproval_01_lo_prop_pencil_01", "dissaproval_01_lo_bkr_prop_fakeid_clipboard_01a" },
			new string[2] { "idle_01_lo_prop_pencil_01", "idle_01_lo_bkr_prop_fakeid_clipboard_01a" },
			new string[2] { "idle_02_lo_prop_pencil_01", "idle_02_lo_bkr_prop_fakeid_clipboard_01a" },
			new string[2] { "observe_04_lo_prop_pencil_01", "observe_04_lo_bkr_prop_fakeid_clipboard_01a" },
			new string[2] { "look_around_01_lo_prop_pencil_01", "look_around_01_lo_bkr_prop_fakeid_clipboard_01a" },
			new string[2] { "look_around_02_prop_pencil_01", "look_around_02_bkr_prop_fakeid_clipboard_01a" },
			new string[2] { "look_left_01_prop_pencil_01", "look_left_01_bkr_prop_fakeid_clipboard_01a" },
			new string[2] { "observe_05_lo_prop_pencil_01", "observe_05_lo_bkr_prop_fakeid_clipboard_01a" },
			new string[2] { "look_left_02_prop_pencil_01", "look_left_02_bkr_prop_fakeid_clipboard_01a" },
			new string[2] { "look_right_01_prop_pencil_01", "look_right_01_bkr_prop_fakeid_clipboard_01a" },
			new string[2] { "look_right_02_prop_pencil_01", "look_right_02_bkr_prop_fakeid_clipboard_01a" },
			new string[2] { "look_up_01_prop_pencil_01", "look_up_01_bkr_prop_fakeid_clipboard_01a" },
			new string[2] { "look_up_02_prop_pencil_01", "look_up_02_bkr_prop_fakeid_clipboard_01a" },
			new string[2] { "observe_01_lo_prop_pencil_01", "observe_01_lo_bkr_prop_fakeid_clipboard_01a" },
			new string[2] { "observe_02_lo_prop_pencil_01", "observe_02_lo_bkr_prop_fakeid_clipboard_01a" },
			new string[2] { "observe_03_lo_prop_pencil_01", "observe_03_lo_bkr_prop_fakeid_clipboard_01a" }
		}),
		new Act(177, "anim@amb@range@assemble_guns@", new string[11]
		{
			"base_amy_skater_01", "clip_test_01_amy_skater_01", "clip_test_02_amy_skater_01", "expel_cartridge_01_amy_skater_01", "idle_01_amy_skater_01", "idle_02_amy_skater_01", "idle_03_amy_skater_01", "look_around_01_amy_skater_01", "look_around_02_amy_skater_01", "look_around_03_amy_skater_01",
			"trigger_test_01_amy_skater_01"
		}, new string[3] { "gr_prop_GR_Chair02_ped", "w_ar_carbineriflemk2", "w_ar_carbineriflemk2_mag1" }, new string[11][]
		{
			new string[3] { "base_v_ilev_chair02_ped", "base_w_ar_carbineriflemk2", "base_w_ar_carbineriflemk2_mag1" },
			new string[3] { "clip_test_01_v_ilev_chair02_ped", "clip_test_01_w_ar_carbineriflemk2", "clip_test_01_w_ar_carbineriflemk2_mag1" },
			new string[3] { "clip_test_02_v_ilev_chair02_ped", "clip_test_02_w_ar_carbineriflemk2", "clip_test_02_w_ar_carbineriflemk2_mag1" },
			new string[3] { "expel_cartridge_01_v_ilev_chair02_ped", "expel_cartridge_01_w_ar_carbineriflemk2", "expel_cartridge_01_w_ar_carbineriflemk2_mag1" },
			new string[3] { "idle_01_v_ilev_chair02_ped", "idle_01_w_ar_carbineriflemk2", "idle_01_w_ar_carbineriflemk2_mag1" },
			new string[3] { "idle_02_v_ilev_chair02_ped", "idle_02_w_ar_carbineriflemk2", "idle_02_w_ar_carbineriflemk2_mag1" },
			new string[3] { "idle_03_v_ilev_chair02_ped", "idle_03_w_ar_carbineriflemk2", "idle_03_w_ar_carbineriflemk2_mag1" },
			new string[3] { "look_around_01_v_ilev_chair02_ped", "look_around_01_w_ar_carbineriflemk2", "look_around_01_w_ar_carbineriflemk2_mag1" },
			new string[3] { "look_around_02_v_ilev_chair02_ped", "look_around_02_w_ar_carbineriflemk2", "look_around_02_w_ar_carbineriflemk2_mag1" },
			new string[3] { "look_around_03_v_ilev_chair02_ped", "look_around_03_w_ar_carbineriflemk2", "look_around_03_w_ar_carbineriflemk2_mag1" },
			new string[3] { "trigger_test_01_v_ilev_chair02_ped", "trigger_test_01_w_ar_carbineriflemk2", "trigger_test_01_w_ar_carbineriflemk2_mag1" }
		}),
		new Act(178, "anim@amb@range@load_clips@", new string[7] { "base_amy_skater_01", "idle_01_amy_skater_01", "idle_02_amy_skater_01", "investigate_01_amy_skater_01", "investigate_02_amy_skater_01", "investigate_03_amy_skater_01", "look_around_01_amy_skater_01" }, new string[6] { "gr_prop_gr_bulletscrate_01a", "gr_prop_gr_crate_mag_01a", "gr_prop_gr_crate_mag_01a", "gr_prop_GR_Chair02_ped", "w_ar_assaultriflemk2_mag1", "w_ar_carbineriflemk2_mag1" }, new string[7][]
		{
			new string[6] { "base_gr_prop_gr_bulletscrate_01a", "base_gr_prop_gr_crate_mag_01a", "base_gr_prop_gr_crate_mag_01a^1", "base_v_ilev_chair02_ped", "base_w_ar_assaultriflemk2_mag1", "base_w_ar_carbineriflemk2_mag1" },
			new string[6] { "idle_01_gr_prop_gr_bulletscrate_01a", "idle_01_gr_prop_gr_crate_mag_01a", "idle_01_gr_prop_gr_crate_mag_01a^1", "idle_01_v_ilev_chair02_ped", "idle_01_w_ar_assaultriflemk2_mag1", "idle_01_w_ar_carbineriflemk2_mag1" },
			new string[6] { "idle_02_gr_prop_gr_bulletscrate_01a", "idle_02_gr_prop_gr_crate_mag_01a", "idle_02_gr_prop_gr_crate_mag_01a^1", "idle_02_v_ilev_chair02_ped", "idle_02_w_ar_assaultriflemk2_mag1", "idle_02_w_ar_carbineriflemk2_mag1" },
			new string[6] { "investigate_01_gr_prop_gr_bulletscrate_01a", "investigate_01_gr_prop_gr_crate_mag_01a", "investigate_01_gr_prop_gr_crate_mag_01a^1", "investigate_01_v_ilev_chair02_ped", "investigate_01_w_ar_assaultriflemk2_mag1", "investigate_01_w_ar_carbineriflemk2_mag1" },
			new string[6] { "investigate_02_gr_prop_gr_bulletscrate_01a", "investigate_02_gr_prop_gr_crate_mag_01a", "investigate_02_gr_prop_gr_crate_mag_01a^1", "investigate_02_v_ilev_chair02_ped", "investigate_02_w_ar_assaultriflemk2_mag1", "investigate_02_w_ar_carbineriflemk2_mag1" },
			new string[6] { "investigate_03_gr_prop_gr_bulletscrate_01a", "investigate_03_gr_prop_gr_crate_mag_01a", "investigate_03_gr_prop_gr_crate_mag_01a^1", "investigate_03_v_ilev_chair02_ped", "investigate_03_w_ar_assaultriflemk2_mag1", "investigate_03_w_ar_carbineriflemk2_mag1" },
			new string[6] { "look_around_01_gr_prop_gr_bulletscrate_01a", "look_around_01_gr_prop_gr_crate_mag_01a", "look_around_01_gr_prop_gr_crate_mag_01a^1", "look_around_01_v_ilev_chair02_ped", "look_around_01_w_ar_assaultriflemk2_mag1", "look_around_01_w_ar_carbineriflemk2_mag1" }
		}),
		new Act(179, "anim@amb@board_room@stenographer@computer@", new string[12]
		{
			"base_right_amy_skater_01", "disgusted_01_right_amy_skater_01", "disgusted_02_right_amy_skater_01", "glance_board_01_right_amy_skater_01", "glance_board_02_right_amy_skater_01", "glance_board_03_right_amy_skater_01", "idle_01_right_amy_skater_01", "idle_02_right_amy_skater_01", "tired_01_right_amy_skater_01", "look_around_01_right_amy_skater_01",
			"look_around_02_right_amy_skater_01", "scratch_leg_01_right_amy_skater_01"
		}, new string[1] { "gr_prop_GR_Chair02_ped" }, new string[12][]
		{
			new string[1] { "base_right_v_ilev_chair02_ped" },
			new string[1] { "disgusted_01_right_v_ilev_chair02_ped" },
			new string[1] { "disgusted_02_right_v_ilev_chair02_ped" },
			new string[1] { "glance_board_01_right_v_ilev_chair02_ped" },
			new string[1] { "glance_board_02_right_v_ilev_chair02_ped" },
			new string[1] { "glance_board_03_right_v_ilev_chair02_ped" },
			new string[1] { "idle_01_right_v_ilev_chair02_ped" },
			new string[1] { "idle_02_right_v_ilev_chair02_ped" },
			new string[1] { "tired_01_right_v_ilev_chair02_ped" },
			new string[1] { "look_around_01_right_v_ilev_chair02_ped" },
			new string[1] { "look_around_02_right_v_ilev_chair02_ped" },
			new string[1] { "scratch_leg_01_right_v_ilev_chair02_ped" }
		}),
		new Act(120, "anim@amb@business@bgen@bgen_no_work@", new string[4] { "stand_phone_idle_01_nowork", "stand_phone_idle_02_nowork", "stand_phone_idle_03_nowork", "stand_phone_lookaround_nowork" }, new string[1] { "prop_npc_phone" }, new string[4][]
		{
			new string[1] { "stand_phone_idle_01_phone01" },
			new string[1] { "stand_phone_idle_02_phone01" },
			new string[1] { "stand_phone_idle_03_phone01" },
			new string[1] { "stand_phone_lookaround_phone01" }
		}),
		new Act(165, "missbigscore1guard_wait_rifle", new string[4] { "wait_base", "wait_a", "wait_b", "wait_c" }, new string[0], new string[4][]
		{
			new string[0],
			new string[0],
			new string[0],
			new string[0]
		})
	};

	private static readonly Dictionary<int, Outfit> Outfits = new Dictionary<int, Outfit>
	{
		{
			1,
			new Outfit(new int[12]
			{
				0, 4, 0, 3, 3, 0, 4, 2, 0, 8,
				2, 0
			}, -1, -1, null)
		},
		{
			2,
			new Outfit(new int[12]
			{
				0, 4, 0, 3, 7, 0, 4, 2, 0, 8,
				4, 0
			}, -1, -1, null)
		},
		{
			3,
			new Outfit(new int[0], 0, -1, null)
		},
		{
			4,
			new Outfit(new int[9] { 3, 6, 0, 4, 2, 1, 8, 3, 2 }, 0, -1, null)
		},
		{
			5,
			new Outfit(new int[12]
			{
				0, 7, 0, 3, 5, 0, 4, 3, 1, 8,
				1, 0
			}, -1, 4, null)
		},
		{
			6,
			new Outfit(new int[12]
			{
				0, 7, 0, 3, 7, 0, 4, 3, 1, 8,
				4, 1
			}, -1, 4, null)
		},
		{
			8,
			new Outfit(new int[12]
			{
				0, 3, 0, 3, 6, 0, 4, 4, 0, 8,
				3, 0
			}, 3, -1, null)
		},
		{
			10,
			new Outfit(new int[12]
			{
				0, 6, 0, 3, 6, 0, 4, 3, 0, 8,
				3, 2
			}, 3, -1, null)
		},
		{
			12,
			new Outfit(new int[12]
			{
				0, 2, 0, 3, 7, 0, 4, 1, 1, 8,
				4, 1
			}, -1, -1, null)
		},
		{
			14,
			new Outfit(new int[12]
			{
				0, 5, 0, 3, 6, 0, 4, 2, 1, 8,
				3, 1
			}, 2, -1, null)
		},
		{
			16,
			new Outfit(new int[12]
			{
				0, 1, 0, 3, 7, 0, 4, 4, 2, 8,
				4, 2
			}, 3, 0, null)
		},
		{
			17,
			new Outfit(new int[18]
			{
				0, 8, 0, 2, 2, 0, 3, 8, 1, 4,
				6, 0, 5, 1, 0, 8, 5, 0
			}, -1, -1, "WEAPON_ASSAULTRIFLE")
		},
		{
			18,
			new Outfit(new int[18]
			{
				0, 9, 0, 2, 2, 0, 3, 8, 0, 4,
				5, 0, 5, 1, 0, 8, 5, 0
			}, -1, -1, "WEAPON_PUMPSHOTGUN")
		}
	};

	private static readonly Vector3[] IdlePos = new Vector3[4]
	{
		new Vector3(900.468f, -3232.915f, -98.292f),
		new Vector3(907.53f, -3230.968f, -98.292f),
		new Vector3(905.843f, -3228.639f, -98.262f),
		new Vector3(890.593f, -3223.861f, -98.262f)
	};

	private static readonly float[] IdleHeading = new float[4] { 180f, 94.784f, -91.08f, 21.6f };

	private readonly List<Scene> scenes = new List<Scene>();

	private readonly List<Prop> statics = new List<Prop>();

	private readonly Random rng = new Random();

	internal bool Healthy
	{
		get
		{
			foreach (Scene scene in scenes)
			{
				if (scene.Ped == null || !scene.Ped.Exists() || scene.Ped.IsDead)
				{
					return false;
				}
			}
			return true;
		}
	}

	private static Act Find(int id)
	{
		Act[] acts = Acts;
		foreach (Act act in acts)
		{
			if (act.Id == id)
			{
				return act;
			}
		}
		return null;
	}

	private static void Station(int i, bool equipment, out int act, out Vector3 pos, out float heading)
	{
		switch (i)
		{
		case 0:
			act = 175;
			pos = new Vector3(889.344f, -3202.585f, -97.868f);
			heading = 180f;
			break;
		case 1:
			act = 168;
			pos = new Vector3(891.987f, -3202.378f, -98.803f);
			heading = 7.4f;
			break;
		case 2:
			act = 173;
			pos = new Vector3(891.682f, -3201.343f, -98.794f);
			heading = 180f;
			break;
		case 3:
			act = (equipment ? 174 : 173);
			pos = new Vector3(892.338f, -3202.582f, equipment ? (-98.807f) : (-98.794f));
			heading = 10.44f;
			break;
		case 4:
			act = 179;
			pos = new Vector3(891.638f, -3212.44f, -98.787f);
			heading = -161.64f;
			break;
		case 5:
			act = 179;
			pos = new Vector3(888.225f, -3213.723f, -98.787f);
			heading = -161.64f;
			break;
		case 6:
			act = 178;
			pos = new Vector3(886.199f, -3203.45f, -98.803f);
			heading = -96.48f;
			break;
		case 7:
			act = 170;
			pos = new Vector3(886.037f, -3198.227f, -99.188f);
			heading = 130.32f;
			break;
		default:
			act = 176;
			pos = new Vector3(884.118f, -3207.504f, -99.212f);
			heading = 114.84f;
			break;
		}
	}

	private static bool FreeChair(int i, out Vector3 pos, out float heading)
	{
		switch (i)
		{
		case 1:
			pos = new Vector3(892.989f, -3201.381f, -98.671f);
			heading = -77.04f;
			return true;
		case 2:
			pos = new Vector3(892.464f, -3200.968f, -98.671f);
			heading = 1.8f;
			return true;
		case 3:
			pos = new Vector3(891.489f, -3203.231f, -98.671f);
			heading = 180f;
			return true;
		case 4:
			pos = new Vector3(892.102f, -3211.781f, -98.671f);
			heading = 11.88f;
			return true;
		case 5:
			pos = new Vector3(888.664f, -3213.195f, -98.671f);
			heading = 33.12f;
			return true;
		default:
			pos = Vector3.Zero;
			heading = 0f;
			return false;
		}
	}

	internal void Build(int research, bool equipment, bool manufacturingOn, int idle, bool security)
	{
		Clear();
		Model model = new Model("mp_m_weapwork_01");
		if (!model.IsInCdImage || !model.Request(3000))
		{
			GssiLog.Write("bunker staff: mp_m_weapwork_01 not loaded");
			return;
		}
		bool[] array = new bool[9];
		int num = Math.Max(0, Math.Min(9, research));
		int num2 = 0;
		while (num2 < num)
		{
			int num3 = rng.Next(9);
			if (!array[num3])
			{
				array[num3] = true;
				num2++;
			}
		}
		bool[] array2 = new bool[3];
		bool[] array3 = new bool[3];
		if (num > 0 || manufacturingOn)
		{
			int num4 = ((rng.Next(2) == 0) ? 1 : 3);
			for (int i = 0; i < num4; i++)
			{
				bool flag = rng.Next(2) == 0;
				if (flag && manufacturingOn)
				{
					array2[i] = true;
					array3[i] = true;
				}
				else
				{
					if (flag || num <= 0)
					{
						continue;
					}
					int num5 = -1;
					for (int j = 0; j < 8; j++)
					{
						if (num5 >= 0)
						{
							break;
						}
						int num3 = rng.Next(9);
						if (array[num3])
						{
							num5 = num3;
						}
					}
					if (num5 >= 0)
					{
						array[num5] = false;
						array2[i] = true;
					}
				}
			}
		}
		int num6 = 7;
		for (int num3 = 8; num3 >= 0; num3--)
		{
			Station(num3, equipment, out var act, out var pos, out var heading);
			Vector3 pos2;
			float heading2;
			if (array[num3])
			{
				Spawn(model, Find(act), pos, heading, 2 * (Math.Max(0, num6) + 1));
				num6--;
			}
			else if (FreeChair(num3, out pos2, out heading2))
			{
				Static("gr_prop_GR_Chair02_ped", pos2, heading2);
			}
		}
		if (array[2])
		{
			Static("prop_a4_pile_01", new Vector3(892.423f, -3201.132f, -98.407f), -138.6f);
		}
		if (!equipment && array[3])
		{
			Static("prop_a4_pile_01", new Vector3(891.66f, -3202.985f, -98.407f), 35.64f);
		}
		for (int i = 0; i < 3; i++)
		{
			if (array2[i])
			{
				int outfit = (array3[i] ? (2 * i + 1) : (2 * i + 2));
				switch (i)
				{
				case 0:
					Spawn(model, Find(171), new Vector3(899.225f, -3171.5f, -98.089f), -7.92f, outfit);
					break;
				case 1:
					Spawn(model, Find(177), new Vector3(894.01f, -3174.944f, -97.725f), 0f, outfit);
					Static("v_ilev_chair02_ped", new Vector3(892.8181f, -3174.9104f, -97.6002f), 83.58f);
					break;
				default:
					Spawn(model, Find(178), new Vector3(893.847f, -3175.155f, -97.731f), -16.2f, outfit);
					Static("v_ilev_chair02_ped", new Vector3(894.2933f, -3175.8228f, -97.6002f), -171.42f);
					Static("v_ilev_chair02_ped", new Vector3(893.0759f, -3175.8228f, -97.6002f), 150f);
					break;
				}
			}
		}
		for (int i = 0; i < Math.Min(idle, IdlePos.Length); i++)
		{
			Spawn(model, Find(120), IdlePos[i], IdleHeading[i], 2 * i + 1);
		}
		if (security)
		{
			Spawn(model, Find(165), new Vector3(895.575f, -3241.575f, -98.27f), 90f, 17);
			Spawn(model, Find(165), new Vector3(916.175f, -3236f, -98.29f), 119.52f, 18);
		}
		model.MarkAsNoLongerNeeded();
		GssiLog.Write("bunker staff: research=" + num + " scenes=" + scenes.Count + " props=" + statics.Count + " security=" + security);
	}

	private static bool LoadDict(string dict)
	{
		Function.Call(Hash.REQUEST_ANIM_DICT, dict);
		int num = Game.GameTime + 2000;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict) && Game.GameTime < num)
		{
			Script.Wait(0);
		}
		return Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict);
	}

	private static Model Load(string name)
	{
		Model result = new Model(name);
		if (!result.IsInCdImage || !result.Request(2000))
		{
			return null;
		}
		return result;
	}

	private void Static(string model, Vector3 pos, float heading)
	{
		Model model2 = Load(model);
		if (model2 == null)
		{
			GssiLog.Write("bunker staff: missing model " + model);
			return;
		}
		Prop prop = Function.Call<Prop>(Hash.CREATE_OBJECT_NO_OFFSET, model2.Hash, pos.X, pos.Y, pos.Z, false, true, false);
		model2.MarkAsNoLongerNeeded();
		if (!(prop == null) && prop.Exists())
		{
			prop.Rotation = new Vector3(0f, 0f, heading);
			prop.IsPositionFrozen = true;
			statics.Add(prop);
		}
	}

	private void Spawn(Model model, Act act, Vector3 pos, float heading, int outfit)
	{
		if (act == null)
		{
			return;
		}
		string dict = act.Dict;
		if (!LoadDict(dict))
		{
			GssiLog.Write("bunker staff: dict not loaded " + dict);
			return;
		}
		Vector3 position = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_POSITION, dict, act.Clips[0], pos.X, pos.Y, pos.Z, 0f, 0f, heading, 0f, 2);
		Ped ped = World.CreatePed(model, position, heading);
		if (ped == null)
		{
			return;
		}
		ped.IsPersistent = true;
		ped.BlockPermanentEvents = true;
		ped.CanRagdoll = false;
		ped.IsInvincible = true;
		Dress(ped, outfit);
		Scene scene = new Scene();
		scene.Act = act;
		scene.Ped = ped;
		scene.Pos = pos;
		scene.Heading = heading;
		scene.Props = new Prop[act.PropModels.Length];
		Scene scene2 = scene;
		for (int i = 0; i < act.PropModels.Length; i++)
		{
			string text = act.PropClips[0][i];
			if (text == null)
			{
				continue;
			}
			Model model2 = Load(act.PropModels[i]);
			if (model2 == null)
			{
				GssiLog.Write("bunker staff: missing model " + act.PropModels[i]);
				continue;
			}
			Vector3 vector = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_POSITION, dict, text, pos.X, pos.Y, pos.Z, 0f, 0f, heading, 0f, 2);
			Vector3 vector2 = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_ROTATION, dict, text, pos.X, pos.Y, pos.Z, 0f, 0f, heading, 0f, 2);
			Prop prop = Function.Call<Prop>(Hash.CREATE_OBJECT_NO_OFFSET, model2.Hash, vector.X, vector.Y, vector.Z, false, true, false);
			model2.MarkAsNoLongerNeeded();
			if (!(prop == null) && prop.Exists())
			{
				Function.Call(Hash.SET_ENTITY_ROTATION, prop, vector2.X, vector2.Y, vector2.Z, 2, true);
				prop.IsInvincible = true;
				prop.IsPositionFrozen = true;
				scene2.Props[i] = prop;
			}
		}
		scenes.Add(scene2);
		Play(scene2, 0, 1000f);
	}

	private static void Dress(Ped p, int outfit)
	{
		if (Outfits.TryGetValue(outfit, out var value))
		{
			for (int i = 0; i < 12; i++)
			{
				Function.Call(Hash.SET_PED_COMPONENT_VARIATION, p, i, 0, 0, 0);
			}
			for (int j = 0; j + 2 < value.Comps.Length; j += 3)
			{
				Function.Call(Hash.SET_PED_COMPONENT_VARIATION, p, value.Comps[j], value.Comps[j + 1], value.Comps[j + 2], 0);
			}
			if (value.Hat >= 0)
			{
				Function.Call(Hash.SET_PED_PROP_INDEX, p, 0, value.Hat, 0, true, 0);
			}
			else
			{
				Function.Call(Hash.CLEAR_PED_PROP, p, 0, 0);
			}
			if (value.Glasses >= 0)
			{
				Function.Call(Hash.SET_PED_PROP_INDEX, p, 1, value.Glasses, 0, true, 0);
			}
			else
			{
				Function.Call(Hash.CLEAR_PED_PROP, p, 1, 0);
			}
			if (value.Weapon != null)
			{
				p.Weapons.Give((WeaponHash)Game.GenerateHash(value.Weapon), 60, equipNow: true, isAmmoLoaded: true);
			}
		}
	}

	private void Play(Scene s, int clip, float blend)
	{
		if (s.Ped == null || !s.Ped.Exists())
		{
			return;
		}
		string dict = s.Act.Dict;
		if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict))
		{
			Function.Call(Hash.REQUEST_ANIM_DICT, dict);
			return;
		}
		int num = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, s.Pos.X, s.Pos.Y, s.Pos.Z, 0f, 0f, s.Heading, 2);
		Function.Call(Hash.SET_SYNCHRONIZED_SCENE_LOOPED, num, false);
		Function.Call(Hash.SET_SYNCHRONIZED_SCENE_HOLD_LAST_FRAME, num, true);
		Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, s.Ped, num, dict, s.Act.Clips[clip], blend, 0f - blend, 5, 16, 1000f, 0);
		for (int i = 0; i < s.Props.Length; i++)
		{
			Prop prop = s.Props[i];
			string text = s.Act.PropClips[clip][i];
			if (!(prop == null) && prop.Exists() && text != null)
			{
				Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, prop, num, text, dict, 1000f, -1000f, 0, 1000f);
			}
		}
		s.Handle = num;
		s.Clip = clip;
	}

	internal void Tick()
	{
		foreach (Scene scene in scenes)
		{
			if (!(scene.Ped == null) && scene.Ped.Exists() && (scene.Handle < 0 || !Function.Call<bool>(Hash.IS_SYNCHRONIZED_SCENE_RUNNING, scene.Handle) || !(Function.Call<float>(Hash.GET_SYNCHRONIZED_SCENE_PHASE, scene.Handle) < 0.99f)))
			{
				int clip = 0;
				if (scene.Clip == 0 && scene.Act.Clips.Length > 1 && rng.Next(2) == 0)
				{
					clip = 1 + rng.Next(scene.Act.Clips.Length - 1);
				}
				Play(scene, clip, 8f);
			}
		}
	}

	internal void Clear()
	{
		foreach (Scene scene in scenes)
		{
			if (scene.Ped != null && scene.Ped.Exists())
			{
				scene.Ped.Delete();
			}
			Prop[] props = scene.Props;
			foreach (Prop prop in props)
			{
				if (prop != null && prop.Exists())
				{
					prop.Delete();
				}
			}
		}
		scenes.Clear();
		foreach (Prop @static in statics)
		{
			if (@static != null && @static.Exists())
			{
				@static.Delete();
			}
		}
		statics.Clear();
	}
}
