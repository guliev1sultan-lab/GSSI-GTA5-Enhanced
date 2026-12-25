using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class ClubhouseScreens
{
	internal static readonly int[] GameContract = new int[10] { 4, 9, 8, 6, 10, 2, 5, 0, 1, 7 };

	private static readonly string[] Title = new string[11]
	{
		"DEAL_DEALN", "CELL_BIKER_RESC", "LR_INTRO_ST", "CELL_BIKER_CK", "GB_BIGUNLOAD_T", "SB_MENU_TITLE", "FP_MENU_TITLE", "SC_MENU_TITLE", "DV_SH_TITLE", "BA_SH_TITLE",
		"SHU_SH_TITLE"
	};

	private static readonly string[] Desc = new string[11]
	{
		"DEAL_DEALND", "CELL_BIKER_RESD", "GFH_MENU_DESC", "CELL_BIKER_CKD", "GB_BIGUNLOAD_D", "SB_MENU_DESC", "FP_MENU_DESC", "SC_MENU_DESC", "DV_MENU_DESC", "BA_MENU_DESC",
		"SHU_MENU_DESC"
	};

	private static readonly string[] Image = new string[11]
	{
		"CHM_IMG0", "CHM_IMG8", "CHM_IMG4", "CHM_IMG10", "CHM_IMG3", "CHM_IMG6", "CHM_IMG5", "CHM_IMG1", "CHM_IMG2", "CHM_IMG9",
		"CHM_IMG7"
	};

	private static readonly Vector2[] MapAt = new Vector2[11]
	{
		new Vector2(-423.0253f, -1681.8883f),
		new Vector2(-1063.7284f, -2692.1099f),
		new Vector2(-1699.135f, -289.1163f),
		new Vector2(1991.0994f, 3054.7307f),
		new Vector2(-564.1616f, 302.2307f),
		new Vector2(-66.0629f, -535.4803f),
		new Vector2(-2084.399f, -316.9909f),
		new Vector2(981.9487f, -103.0691f),
		new Vector2(1823.2039f, 3939.8918f),
		new Vector2(508.5963f, -597.9878f),
		new Vector2(327.452f, 2622.753f)
	};

	private static readonly Vector3[][] TableAt = new Vector3[2][]
	{
		new Vector3[2]
		{
			new Vector3(1115.489f, -3145.093f, -37.2305f),
			new Vector3(1122.9613f, -3142.264f, -36.1325f)
		},
		new Vector3[2]
		{
			new Vector3(1006.9067f, -3150.962f, -39.1031f),
			new Vector3(1013.8388f, -3170.348f, -33.7679f)
		}
	};

	private int layout = -1;

	private int wall;

	private int wallRt = -1;

	private int memorialRt = -1;

	private int laptopRt = -1;

	private int headshot;

	private bool wallFilled;

	private string headTxd;

	private int[] offered;

	private int nameMovie;

	private int nameRt = -1;

	private bool nameFilled;

	private string clubName = "Franklin's MC";

	private int nameFont;

	private int nameColour;

	private int emblem;

	private int tableRt = -1;

	private int contractsDone;

	private long contractEarnings;

	internal static readonly int[] StatType = new int[15]
	{
		0, 1, 0, 0, 2, 2, 2, 2, 2, 2,
		2, 3, 2, 2, 2
	};

	internal static string ClubName(PlayerState s)
	{
		string value;
		return (s != null && s.Data.TryGetValue("clubhouse.name", out value) && !string.IsNullOrEmpty(value)) ? value : "Franklin's MC";
	}

	internal void SetName(string name)
	{
		clubName = name;
		nameFilled = false;
	}

	private static int Look(PlayerState s, string key)
	{
		string value;
		int result;
		return (s != null && s.Data.TryGetValue(key, out value) && int.TryParse(value, out result)) ? result : 0;
	}

	internal void SetLook(PlayerState s)
	{
		nameFont = Look(s, "clubhouse.font");
		nameColour = Look(s, "clubhouse.colour");
		emblem = Look(s, "clubhouse.emblem");
		nameFilled = false;
		if (layout >= 0 && emblem > 0)
		{
			int num = Function.Call<int>(Hash.GET_HASH_KEY, "bkr_prop_rt_clubhouse_table");
			Vector3[] array = TableAt[layout];
			for (int i = 0; i < array.Length; i++)
			{
				Vector3 vector = array[i];
				Function.Call(Hash.REMOVE_MODEL_HIDE, vector.X, vector.Y, vector.Z, 20f, num, false);
			}
			tableRt = Link("clubhouse_table", "bkr_prop_rt_clubhouse_table");
		}
	}

	internal void SyncLook(PlayerState s)
	{
		if (layout < 0 || s == null)
		{
			return;
		}
		int e = Look(s, "clubhouse.emblem");
		int f = Look(s, "clubhouse.font");
		int c = Look(s, "clubhouse.colour");
		if (e == emblem && f == nameFont && c == nameColour)
		{
			return;
		}
		if (emblem > 0 && e != emblem)
		{
			Function.Call(Hash.SET_STREAMED_TEXTURE_DICT_AS_NO_LONGER_NEEDED, "MPClubPreset" + emblem);
		}
		if (e <= 0 && emblem > 0)
		{
			int num = Function.Call<int>(Hash.GET_HASH_KEY, "bkr_prop_rt_clubhouse_table");
			Vector3[] array = TableAt[layout];
			for (int i = 0; i < array.Length; i++)
			{
				Function.Call(Hash.CREATE_MODEL_HIDE, array[i].X, array[i].Y, array[i].Z, 20f, num, true);
			}
			tableRt = -1;
		}
		SetLook(s);
		GssiLog.Write("clubhouse: look changed - emblem " + e + " font " + f + " colour " + c);
	}

	internal static int FontForLanguage(int font, int language)
	{
		return (language == 6 || language == 7 || language == 8 || language == 9 || language == 10 || language == 12) ? (-1) : font;
	}

	internal void Enter(int interiorLayout, int[] offeredContracts, int done, long earnings)
	{
		Leave();
		contractsDone = done;
		contractEarnings = earnings;
		layout = interiorLayout;
		offered = offeredContracts;
		int num = Function.Call<int>(Hash.GET_HASH_KEY, "bkr_prop_rt_clubhouse_table");
		Vector3[] array = TableAt[layout];
		for (int i = 0; i < array.Length; i++)
		{
			Vector3 vector = array[i];
			Function.Call(Hash.CREATE_MODEL_HIDE, vector.X, vector.Y, vector.Z, 20f, num, true);
		}
		wall = Function.Call<int>(Hash.REQUEST_SCALEFORM_MOVIE, "BIKER_MISSION_WALL");
		wallRt = Link("clubhouse_Plan_01a", "bkr_prop_rt_clubhouse_plan_01a");
		memorialRt = Link("memorial_wall_president", "bkr_prop_rt_memorial_president");
		nameMovie = Function.Call<int>(Hash.REQUEST_SCALEFORM_MOVIE, "CLUBHOUSE_NAME");
		nameRt = Link("clubname_blackboard_01a", "bkr_prop_clubhouse_blackboard_01a");
		headshot = Function.Call<int>(Hash.REGISTER_PEDHEADSHOT, Game.Player.Character.Handle);
	}

	private static int Link(string rt, string model)
	{
		if (!Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_REGISTERED, rt))
		{
			Function.Call(Hash.REGISTER_NAMED_RENDERTARGET, rt, false);
		}
		int num = Function.Call<int>(Hash.GET_HASH_KEY, model);
		if (!Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_LINKED, num))
		{
			Function.Call(Hash.LINK_NAMED_RENDERTARGET, num);
		}
		return Function.Call<int>(Hash.GET_NAMED_RENDERTARGET_RENDER_ID, rt);
	}

	private static void Label(string label)
	{
		Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, label);
		Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
	}

	internal void Draw()
	{
		if (layout < 0)
		{
			return;
		}
		if (wall != 0 && Function.Call<bool>(Hash.HAS_SCALEFORM_MOVIE_LOADED, wall))
		{
			if (!wallFilled)
			{
				for (int i = 0; i < 3; i++)
				{
					if (offered == null || i >= offered.Length)
					{
						Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, wall, "HIDE_MISSION");
						Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, i);
						Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
						continue;
					}
					int num = GameContract[offered[i]];
					Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, wall, "SET_MISSION");
					Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, i);
					Label(Title[num]);
					Label(Desc[num]);
					Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_PLAYER_NAME_STRING, Image[num]);
					Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_FLOAT, MapAt[num].X);
					Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_FLOAT, MapAt[num].Y);
					Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
				}
				for (int j = 0; j < 15; j++)
				{
					Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, wall, "SET_STAT");
					Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, j);
					Label("CHM_SDESC_" + j);
					long num2 = j switch
					{
						11 => contractEarnings,
						10 => contractsDone,
						_ => 0L,
					};
					switch (StatType[j])
					{
					case 0:
						Label("PI_BIK_8_3_O");
						break;
					case 1:
					{
						Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "CHM_VTIME");
						for (int k = 0; k < 4; k++)
						{
							Function.Call(Hash.ADD_TEXT_COMPONENT_INTEGER, 0);
						}
						Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
						break;
					}
					case 2:
						Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, (int)num2);
						break;
					default:
						Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "PM_CASH");
						Function.Call(Hash.ADD_TEXT_COMPONENT_INTEGER, (int)Math.Min(2147483647L, num2));
						Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
						break;
					}
					Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
				}
				Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, wall, "SET_SELECTED_MISSION");
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, -1);
				Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
				Function.Call(Hash.SET_SCALEFORM_MOVIE_TO_USE_SUPER_LARGE_RT, wall, true);
				wallFilled = true;
			}
			Function.Call(Hash.SET_TEXT_RENDER_ID, wallRt);
			Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 4);
			Function.Call(Hash.SET_SCRIPT_GFX_DRAW_BEHIND_PAUSEMENU, true);
			Function.Call(Hash.DRAW_SCALEFORM_MOVIE, wall, 0.5f, 0.5f, 1f, 1f, 255, 255, 255, 255, 0);
		}
		if (nameMovie != 0 && Function.Call<bool>(Hash.HAS_SCALEFORM_MOVIE_LOADED, nameMovie))
		{
			if (!nameFilled)
			{
				Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, nameMovie, "SET_CLUBHOUSE_NAME");
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_LITERAL_STRING, clubName);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, nameColour);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, FontForLanguage(nameFont, Function.Call<int>(Hash.GET_CURRENT_LANGUAGE)));
				Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
				Function.Call(Hash.SET_SCALEFORM_MOVIE_TO_USE_LARGE_RT, nameMovie, true);
				nameFilled = true;
			}
			Function.Call(Hash.SET_TEXT_RENDER_ID, nameRt);
			Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 4);
			Function.Call(Hash.SET_SCRIPT_GFX_DRAW_BEHIND_PAUSEMENU, true);
			Function.Call(Hash.DRAW_SCALEFORM_MOVIE, nameMovie, 0.0975f, 0.105f, 0.235f, 0.35f, 255, 255, 255, 255, 0);
		}
		if (headTxd == null && headshot != 0 && Function.Call<bool>(Hash.IS_PEDHEADSHOT_VALID, headshot) && Function.Call<bool>(Hash.IS_PEDHEADSHOT_READY, headshot))
		{
			headTxd = Function.Call<string>(Hash.GET_PEDHEADSHOT_TXD_STRING, headshot);
		}
		if (headTxd != null)
		{
			Function.Call(Hash.SET_TEXT_RENDER_ID, memorialRt);
			Function.Call(Hash.SET_SCRIPT_GFX_ALIGN, 73, 73);
			Function.Call(Hash.DRAW_SPRITE_NAMED_RENDERTARGET, headTxd, headTxd, 0.5f, 0.5f, 1f, 1f, 0f, 255, 255, 255, 255, 0);
			Function.Call(Hash.RESET_SCRIPT_GFX_ALIGN);
		}
		if (emblem > 0 && tableRt != -1)
		{
			string text = "MPClubPreset" + emblem;
			Function.Call(Hash.REQUEST_STREAMED_TEXTURE_DICT, text, false);
			if (Function.Call<bool>(Hash.HAS_STREAMED_TEXTURE_DICT_LOADED, text))
			{
				Function.Call(Hash.SET_TEXT_RENDER_ID, tableRt);
				Function.Call(Hash.SET_SCRIPT_GFX_ALIGN, 73, 73);
				Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 4);
				Function.Call(Hash.SET_SCRIPT_GFX_DRAW_BEHIND_PAUSEMENU, true);
				Function.Call(Hash.DRAW_SPRITE_NAMED_RENDERTARGET, text, text, 0.5f, 0.5f, 1f, 1f, 90f, 255, 255, 255, 255, 0);
				Function.Call(Hash.RESET_SCRIPT_GFX_ALIGN);
			}
		}
		Function.Call(Hash.REQUEST_STREAMED_TEXTURE_DICT, "prop_screen_biker_laptop", false);
		if (Function.Call<bool>(Hash.HAS_STREAMED_TEXTURE_DICT_LOADED, "prop_screen_biker_laptop"))
		{
			if (laptopRt == -1)
			{
				laptopRt = Link("prop_clubhouse_laptop_01a", "bkr_prop_clubhouse_laptop_01a");
			}
			Function.Call(Hash.SET_TEXT_RENDER_ID, laptopRt);
			Function.Call(Hash.SET_SCRIPT_GFX_ALIGN, 73, 73);
			Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 4);
			Function.Call(Hash.DRAW_SPRITE_NAMED_RENDERTARGET, "prop_screen_biker_laptop", "prop_screen_biker_laptop", 0.5f, 0.5f, 1f, 1f, 0f, 255, 255, 255, 255, 0);
			Function.Call(Hash.RESET_SCRIPT_GFX_ALIGN);
		}
		Function.Call(Hash.SET_TEXT_RENDER_ID, Function.Call<int>(Hash.GET_DEFAULT_SCRIPT_RENDERTARGET_RENDER_ID));
	}

	internal void Leave()
	{
		if (layout >= 0 && emblem <= 0)
		{
			int num = Function.Call<int>(Hash.GET_HASH_KEY, "bkr_prop_rt_clubhouse_table");
			Vector3[] array = TableAt[layout];
			for (int i = 0; i < array.Length; i++)
			{
				Vector3 vector = array[i];
				Function.Call(Hash.REMOVE_MODEL_HIDE, vector.X, vector.Y, vector.Z, 20f, num, false);
			}
		}
		if (emblem > 0)
		{
			Function.Call(Hash.SET_STREAMED_TEXTURE_DICT_AS_NO_LONGER_NEEDED, "MPClubPreset" + emblem);
		}
		emblem = 0;
		tableRt = -1;
		string[] array2 = new string[5] { "clubhouse_Plan_01a", "memorial_wall_president", "prop_clubhouse_laptop_01a", "clubname_blackboard_01a", "clubhouse_table" };
		foreach (string text in array2)
		{
			if (Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_REGISTERED, text))
			{
				Function.Call(Hash.RELEASE_NAMED_RENDERTARGET, text);
			}
		}
		if (headshot != 0)
		{
			Function.Call(Hash.UNREGISTER_PEDHEADSHOT, headshot);
		}
		layout = -1;
		wall = 0;
		wallRt = -1;
		memorialRt = -1;
		laptopRt = -1;
		headshot = 0;
		nameMovie = 0;
		nameRt = -1;
		nameFilled = false;
		headTxd = null;
		wallFilled = false;
	}
}
