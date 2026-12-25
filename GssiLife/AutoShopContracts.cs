using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class AutoShopContracts
{
	private const float ContactFee = 0.1f;

	private const long CooldownMs = 3600000L;

	private static readonly string[] ItemSets = new string[12]
	{
		"entity_set_virus", "entity_set_scope", "entity_set_thermal", "entity_set_jammers", "entity_set_container", "entity_set_train", "entity_set_IAA", "entity_set_methLab", "entity_set_bombs", "entity_set_ecu",
		"entity_set_plate", "entity_set_drive"
	};

	internal static readonly int[] Reward = new int[8] { 300000, 185000, 178000, 172000, 175000, 182000, 180000, 170000 };

	private static readonly Vector3 AreaA = new Vector3(-1350.2454f, 137.30379f, -96.10934f);

	private static readonly Vector3 AreaB = new Vector3(-1347.282f, 138.09402f, -94.10934f);

	private static readonly Vector3 CamPos = new Vector3(-1349.2153f, 139.086f, -94.9017f);

	private static readonly Vector3 CamRot = new Vector3(-0.7074f, -0.0428f, -164.7957f);

	internal static PlayerState State;

	private static Scaleform board;

	private static int rt = -1;

	private static int cam = -1;

	private static int selResult = -1;

	private static int selExpires;

	private static bool looking;

	private static TunerMission mission;

	private static int missionPrep = -2;

	private static int missionContract = -1;

	private static readonly Random rng = new Random();

	private static string K(BusinessState b, string k)
	{
		return b.Id + "." + k;
	}

	private static int Get(BusinessState b, string k, int d)
	{
		string value;
		int result;
		return (State != null && b != null && State.Data.TryGetValue(K(b, k), out value) && int.TryParse(value, out result)) ? result : d;
	}

	private static void Set(BusinessState b, string k, long v)
	{
		State.Data[K(b, k)] = v.ToString();
	}

	private static long NowMs()
	{
		return DateTime.UtcNow.Ticks / 10000;
	}

	private static string L(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	internal static int ActiveContract(BusinessState b)
	{
		return Get(b, "contract", -1);
	}

	private static int Preps(BusinessState b)
	{
		return Get(b, "contractPreps", 0);
	}

	internal static bool ManagesVehicle(Vehicle v)
	{
		return mission != null && mission.ManagesVehicle(v);
	}

	private static int[] Offer(BusinessState b)
	{
		if (State.Data.TryGetValue(K(b, "contractOffer"), out var value))
		{
			string[] array = value.Split(',');
			if (array.Length == 3)
			{
				int[] array2 = new int[3];
				for (int i = 0; i < 3; i++)
				{
					int.TryParse(array[i], out array2[i]);
				}
				return array2;
			}
		}
		List<int> list = new List<int>();
		int j;
		for (j = 0; j < 8; j++)
		{
			if (!State.Data.TryGetValue(K(b, "contractCd" + j), out var value2) || !long.TryParse(value2, out var result) || result <= NowMs())
			{
				list.Add(j);
			}
		}
		j = 0;
		while (list.Count < 3 && j < 8)
		{
			if (!list.Contains(j))
			{
				list.Add(j);
			}
			j++;
		}
		int[] array3 = new int[3];
		for (int i = 0; i < 3; i++)
		{
			int index = rng.Next(list.Count);
			array3[i] = list[index];
			list.RemoveAt(index);
		}
		State.Data[K(b, "contractOffer")] = string.Join(",", Array.ConvertAll(array3, (int x) => x.ToString()));
		return array3;
	}

	internal static bool ApplyBoard(int interior, BusinessState b)
	{
		int num = ActiveContract(b);
		int num2 = Preps(b);
		bool flag = (num2 & 1) != 0;
		bool flag2 = (num2 & 2) != 0;
		bool[] array = new bool[12];
		if (num == 1)
		{
			array[1] = flag;
			array[0] = flag2;
			array[10] = true;
		}
		if (num == 2)
		{
			array[2] = flag;
			array[3] = flag2;
		}
		if (num == 3)
		{
			array[4] = flag;
			array[5] = flag2;
			array[9] = true;
		}
		if (num == 5)
		{
			array[6] = flag2;
		}
		if (num == 6)
		{
			array[7] = flag;
			array[8] = flag;
		}
		if (num == 7)
		{
			array[11] = true;
		}
		bool changed = false;
		for (int i = 0; i < ItemSets.Length; i++)
		{
			changed |= AutoShopWorld.Set(interior, ItemSets[i], array[i]);
		}
		return changed;
	}

	private static void Text(string label)
	{
		Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, label);
		Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
	}

	private static void Fill(BusinessState b)
	{
		int num = ActiveContract(b);
		if (num < 0)
		{
			int[] array = Offer(b);
			Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, board.Handle, "SHOW_SELECTION_SCREEN");
			for (int i = 0; i < 3; i++)
			{
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_TEXTURE_NAME_STRING, "SELECTION" + (array[i] + 1));
				Text("TUNPLAN_NAME" + array[i]);
				Text("TUNPLAN_DESC" + array[i]);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, Reward[array[i]]);
			}
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, Get(b, "contractsDone", 0));
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, Get(b, "contractsEarned", 0));
			for (int i = 0; i < 3; i++)
			{
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 1);
			}
			for (int i = 0; i < 3; i++)
			{
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, true);
			}
			Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
			return;
		}
		int num2 = Preps(b);
		Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, board.Handle, "SHOW_MAIN_SCREEN");
		Text("TUNPLAN_NAME" + num);
		Text("TUNPLAN_DESC" + num);
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, Reward[num]);
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_TEXTURE_NAME_STRING, "LOADOUT1");
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_TEXTURE_NAME_STRING, "LOADOUT2");
		for (int j = 0; j < 2; j++)
		{
			Text("TUNPLAN_PNAM" + (num * 2 + j));
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_TEXTURE_NAME_STRING, "PREP" + (num + 1) + "_" + (j + 1));
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, ((num2 & (1 << j)) != 0) ? 2 : ((j == 0 || ((uint)num2 & (true ? 1u : 0u)) != 0) ? 1 : 0));
		}
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_TEXTURE_NAME_STRING, "FINALE" + (num + 1));
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, (num2 == 3) ? 1 : 0);
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, true);
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, true);
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, true);
		Text("TUNPLAN_FINN" + num);
		Text("TUNPLAN_PDES" + num * 2);
		Text("TUNPLAN_PDES" + (num * 2 + 1));
		Text("TUNPLAN_FIND" + num);
		Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
	}

	private static void EnsureBoard(BusinessState b)
	{
		if (board == null)
		{
			board = new Scaleform("AUTO_SHOP_BOARD");
			int num = Game.GameTime + 2000;
			while (!board.IsLoaded && Game.GameTime < num)
			{
				Script.Yield();
			}
			if (!board.IsLoaded)
			{
				board.Dispose();
				board = null;
				return;
			}
			Fill(b);
		}
		if (rt == -1)
		{
			if (!Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_REGISTERED, "AUTO_SHOP_BOARD"))
			{
				Function.Call(Hash.REGISTER_NAMED_RENDERTARGET, "AUTO_SHOP_BOARD", false);
			}
			int num2 = Game.GenerateHash("tr_prop_tr_planning_board_01a");
			if (!Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_LINKED, num2))
			{
				Function.Call(Hash.LINK_NAMED_RENDERTARGET, num2);
			}
			rt = Function.Call<int>(Hash.GET_NAMED_RENDERTARGET_RENDER_ID, "AUTO_SHOP_BOARD");
		}
		Function.Call(Hash.SET_TEXT_RENDER_ID, rt);
		Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 4);
		Function.Call(Hash.DRAW_SCALEFORM_MOVIE, board.Handle, 0.5f, 0.5f, 1f, 1f, 255, 255, 255, 255, 0);
		Function.Call(Hash.SET_TEXT_RENDER_ID, Function.Call<int>(Hash.GET_DEFAULT_SCRIPT_RENDERTARGET_RENDER_ID));
	}

	private static void Release()
	{
		StopLooking();
		if (board != null)
		{
			board.Dispose();
		}
		board = null;
		if (rt != -1 && Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_REGISTERED, "AUTO_SHOP_BOARD"))
		{
			Function.Call(Hash.RELEASE_NAMED_RENDERTARGET, "AUTO_SHOP_BOARD");
		}
		rt = -1;
	}

	private static void StartLooking()
	{
		looking = true;
		cam = Function.Call<int>(Hash.CREATE_CAM_WITH_PARAMS, "DEFAULT_SCRIPTED_CAMERA", CamPos.X, CamPos.Y, CamPos.Z, CamRot.X, CamRot.Y, CamRot.Z, 56.2117f, true, 2);
		Function.Call(Hash.RENDER_SCRIPT_CAMS, true, true, 500, true, false, 0);
		Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, false, 256);
	}

	private static void StopLooking()
	{
		if (looking)
		{
			looking = false;
			Function.Call(Hash.RENDER_SCRIPT_CAMS, false, true, 500, true, false, 0);
			if (cam != -1)
			{
				Function.Call(Hash.DESTROY_CAM, cam, false);
			}
			cam = -1;
			Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, true, 0);
		}
	}

	private static bool Pressed(Control c)
	{
		return Game.IsControlJustPressed(c) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)c);
	}

	internal static bool Tick(PlayerState s, BusinessState b, Ped me, bool inside, Vector3 shopDoor, Action save)
	{
		State = s;
		if (mission != null)
		{
			int num = mission.Tick(me);
			if (num != 0)
			{
				EndMission(b, num > 0, save);
			}
		}
		if (b == null || !inside)
		{
			if (board != null)
			{
				Release();
			}
			return false;
		}
		EnsureBoard(b);
		if (board == null)
		{
			return false;
		}
		if (looking)
		{
			Game.DisableAllControlsThisFrame();
			if (Pressed(Control.FrontendCancel))
			{
				StopLooking();
				return true;
			}
			if (Pressed(Control.FrontendUp))
			{
				board.CallFunction("SET_INPUT_EVENT", 188f);
			}
			if (Pressed(Control.FrontendDown))
			{
				board.CallFunction("SET_INPUT_EVENT", 187f);
			}
			if (Pressed(Control.FrontendLeft))
			{
				board.CallFunction("SET_INPUT_EVENT", 189f);
			}
			if (Pressed(Control.FrontendRight))
			{
				board.CallFunction("SET_INPUT_EVENT", 190f);
			}
			if (Pressed(Control.FrontendX))
			{

				StopLooking();
				GssiLog.Write("auto shop board: city robberies opened");
				Heists.HeistMenu.Open();
				return true;
			}
			if (selResult < 0 && Pressed(Control.FrontendAccept) && Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, board.Handle, "GET_CURRENT_SELECTION"))
			{
				selResult = Function.Call<int>(Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE);
				selExpires = Game.GameTime + 800;
			}
			if (selResult >= 0 && Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, selResult))
			{
				int sel = Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, selResult);
				selResult = -1;
				Select(s, b, sel, shopDoor, save);
			}
			else if (selResult >= 0 && Game.GameTime > selExpires)
			{
				selResult = -1;
			}
			GssiHint.Frame("~INPUT_FRONTEND_ACCEPT~ " + L((ActiveContract(b) < 0) ? "TN_INSTR_ACC" : "CH_INSTR_LM", "Выбрать") + "~n~~INPUT_FRONTEND_X~ Ограбления города (метки H)~n~~INPUT_FRONTEND_CANCEL~ " + L("CH_INSTR_QUIT", "Выход"));
			return true;
		}
		if (me.IsInVehicle() || mission != null)
		{
			return false;
		}
		if (!Function.Call<bool>(Hash.IS_ENTITY_IN_ANGLED_AREA, me.Handle, AreaA.X, AreaA.Y, AreaA.Z, AreaB.X, AreaB.Y, AreaB.Z, 1.75f, false, true, 0))
		{
			return false;
		}
		GssiHint.Frame(L("NHPG_PROMPT", "~INPUT_CONTEXT~ Доска планирования"));
		if (Game.IsControlJustPressed(Control.Context))
		{
			Fill(b);
			StartLooking();
		}
		return true;
	}

	private static void Select(PlayerState s, BusinessState b, int sel, Vector3 shopDoor, Action save)
	{
		int num = ActiveContract(b);
		int num2 = Preps(b);
		if (sel >= 101 && sel <= 103 && num < 0)
		{
			int num3 = Offer(b)[sel - 101];
			Set(b, "contract", num3);
			Set(b, "contractPreps", 0L);
			s.Data.Remove(K(b, "contractOffer"));
			try
			{
				save();
			}
			catch
			{
			}
			Fill(b);
			GssiLog.Write("auto shop contract taken " + num3);
		}
		else
		{
			if (num < 0)
			{
				return;
			}
			int num4 = sel switch
			{
				203 => -1,
				202 => 1,
				201 => 0,
				_ => -2,
			};
			switch (num4)
			{
			case -2:
				return;
			case 1:
				if ((num2 & 1) == 0)
				{
					Notification.PostTicker("Сначала первая подготовка.", isImportant: true);
					return;
				}
				break;
			}
			if (num4 == -1 && num2 != 3)
			{
				Notification.PostTicker("Сначала обе подготовки.", isImportant: true);
			}
			else if (num4 < 0 || (num2 & (1 << num4)) == 0)
			{
				mission = new TunerMission();
				if (!mission.Setup(num, (num4 >= 0) ? (num * 2 + num4) : (-1), shopDoor, rng.Next(1, 1000000)))
				{
					Notification.PostTicker("~r~" + L("GB_MIS_UNAVAIL", "Миссия недоступна") + "~s~ " + mission.FailText, isImportant: true);
					mission.Cleanup();
					mission = null;
				}
				else
				{
					missionPrep = num4;
					missionContract = num;
					StopLooking();
					Notification.PostTicker(L((num4 >= 0) ? ("TUNPLAN_PNAM" + (num * 2 + num4)) : ("TUNPLAN_FINN" + num), "Задание") + ": " + L((num4 >= 0) ? ("TUNPLAN_PDES" + (num * 2 + num4)) : ("TUNPLAN_FIND" + num), ""), isImportant: true);
				}
			}
		}
	}

	private static void EndMission(BusinessState b, bool ok, Action save)
	{
		TunerMission tunerMission = mission;
		mission = null;
		string failText = tunerMission.FailText;
		tunerMission.Cleanup();
		if (b == null)
		{
			return;
		}
		if (!ok)
		{
			Notification.PostTicker("~r~Задание провалено~s~" + ((failText != null) ? (": " + failText) : ""), isImportant: true);
			return;
		}
		if (missionPrep >= 0)
		{
			Set(b, "contractPreps", Preps(b) | (1 << missionPrep));
			Notification.PostTicker("~g~" + L("TUNPLAN_PNAM" + (missionContract * 2 + missionPrep), "Подготовка") + "~s~ выполнена.", isImportant: true);
		}
		else
		{
			int num = Reward[missionContract];
			int num2 = (int)Math.Round((float)num * 0.1f);
			GssiLedger.Income("auto_shop", num - num2, "Контракт автомастерской");
			State.Bank = Game.Player.Money;
			Set(b, "contract", -1L);
			Set(b, "contractPreps", 0L);
			Set(b, "contractCd" + missionContract, NowMs() + 3600000);
			Set(b, "contractsDone", Get(b, "contractsDone", 0) + 1);
			Set(b, "contractsEarned", Get(b, "contractsEarned", 0) + num - num2);
			BigMessage.ShowMessage(L("TUNPLAN_NAME" + missionContract, "КОНТРАКТ"), "$" + (num - num2).ToString("N0") + " (Сессанта: $" + num2.ToString("N0") + ")", 6000);
		}
		try
		{
			save();
		}
		catch
		{
		}
		if (board != null)
		{
			Fill(b);
		}
	}

	internal static void Cleanup()
	{
		Release();
		if (mission != null)
		{
			mission.Cleanup();
			mission = null;
		}
	}
}
