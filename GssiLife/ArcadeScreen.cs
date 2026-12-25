using System;
using GTA;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class ArcadeScreen
{
	private static readonly int[] Texture = new int[17]
	{
		3, 4, 8, 6, 7, 5, 9, 10, 11, 2,
		1, 14, 12, 15, 13, 16, 17
	};

	private static readonly int[] OnApp = new int[11]
	{
		0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
		10
	};

	private Scaleform movie;

	private PlayerState state;

	private BusinessState arcade;

	private Action save;

	private Func<int, bool> buyUpgrade;

	private int screen;

	private int eventResult = -1;

	private int resultExpires;

	private int chosen = -1;

	private int pending = -1;

	private int pendingUpgrade = -1;

	internal bool Active => movie != null;

	private static string L(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private static void Text(string label)
	{
		Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, label);
		Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
	}

	internal void Open(PlayerState s, BusinessState b, Action saveState, Func<int, bool> upgrade, Func<int, bool> owned, string zone, string name)
	{
		state = s;
		arcade = b;
		save = saveState;
		buyUpgrade = upgrade;
		movie = new Scaleform("ARCADE_MANAGEMENT");
		int num = Game.GameTime + 3000;
		while (!movie.IsLoaded && Game.GameTime < num)
		{
			Script.Yield();
		}
		if (!movie.IsLoaded)
		{
			movie.Dispose();
			movie = null;
			return;
		}
		Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie.Handle, "SET_PLAYER_DATA");
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_PLAYER_NAME_STRING, "Franklin");
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_PLAYER_NAME_STRING, "");
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_PLAYER_NAME_STRING, zone);
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_PLAYER_NAME_STRING, name);
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, (int)Math.Min(2147483647L, BusinessBank.SafeOf(b.Id)));
		Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
		Fill(owned);
		screen = 0;
		movie.CallFunction("SHOW_SCREEN", 0);
	}

	private void Fill(Func<int, bool> owned)
	{
		int[] onApp = OnApp;
		foreach (int num in onApp)
		{
			ArcadeCore.CabinetType cabinetType = ArcadeCore.Type(num);
			if (cabinetType != null)
			{
				Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie.Handle, "ADD_CABINET");
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, num);
				Text("ARC_MAC_G" + num);
				Text("ARC_MAC_G" + num + "_D");
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_TEXTURE_NAME_STRING, "CABINET_" + Texture[num]);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, (int)cabinetType.Price);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, -1);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, ArcadeCore.Owns(state, arcade, num));
				Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
			}
		}
		long[] array = new long[2] { 1740000L, 1460000L };
		for (int j = 0; j < 2; j++)
		{
			Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie.Handle, "ADD_UPGRADE");
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, j);
			Text((j == 0) ? "ARC_APP_UPG_0" : "ARC_APP_UPG_1");
			Text((j == 0) ? "ARC_APP_UPG_0_D" : "ARC_APP_UPG_1_D");
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_TEXTURE_NAME_STRING, (j == 0) ? "UPGRADE_1" : "UPGRADE_2");
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, (int)array[j]);
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, -1);
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, owned?.Invoke(j) ?? false);
			Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
		}
	}

	private static bool Pressed(int c)
	{
		return Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, c) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, c);
	}

	internal void Tick()
	{

		if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_RELEASED, 2, 237) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_RELEASED, 2, 201))
		{
			movie?.CallFunction("SET_INPUT_RELEASE_EVENT", 201f, -1f, -1f, -1f, -1f);
		}
		if (movie == null)
		{
			return;
		}
		Game.DisableAllControlsThisFrame();

		Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
		float num = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 239);
		float num2 = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 240);
		movie.CallFunction("SET_MOUSE_INPUT", num, num2);
		ScreenFade.Draw(movie);
		if (Pressed(200) || Pressed(202) || Pressed(177))
		{
			if (pending != -1 || pendingUpgrade >= 0)
			{
				pending = -1;
				pendingUpgrade = -1;
				movie.CallFunction("HIDE_OVERLAY");
			}
			else if (screen != 0)
			{
				screen = 0;
				movie.CallFunction("SHOW_SCREEN", 0);
			}
			else
			{
				Close();
			}
			return;
		}
		if (eventResult < 0 && (Pressed(237) || Pressed(201)))
		{
			movie.CallFunction("SET_INPUT_EVENT", 201f, -1f, -1f, -1f, -1f);
			if (Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie.Handle, "GET_CURRENT_SELECTION"))
			{
				eventResult = Function.Call<int>(Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE);
				resultExpires = Game.GameTime + 800;
			}
		}
		if (eventResult >= 0 && Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, eventResult))
		{
			int sel = Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, eventResult);
			eventResult = -1;
			Handle(sel);
		}
		else if (eventResult >= 0 && Game.GameTime >= resultExpires)
		{
			eventResult = -1;
		}
	}

	private void Overlay(string title, string text, bool confirm)
	{
		Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie.Handle, "SHOW_OVERLAY");
		Text(title);
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_PLAYER_NAME_STRING, text);
		Text(confirm ? "WHOUSE_CONF" : "OR_OVRLY_OK");
		Text(confirm ? "WHOUSE_CANC" : "");
		Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
	}

	private void Handle(int sel)
	{
		if (pending != -1 || pendingUpgrade >= 0)
		{
			movie.CallFunction("HIDE_OVERLAY");
			if (sel == 1 && (pending >= 0 || pendingUpgrade >= 0))
			{
				state.Bank = Game.Player.Money;
				bool flag = false;
				try
				{
					flag = ((pending >= 0) ? ArcadeCore.BuyType(state, arcade, pending, save) : (buyUpgrade != null && buyUpgrade(pendingUpgrade)));
				}
				catch (Exception ex)
				{
					GssiLog.Write("arcade screen buy: " + ex.Message);
				}
				Game.Player.Money = (int)Math.Min(2147483647L, Math.Max(0L, state.Bank));
				if (flag)
				{
					Notification.PostTicker("~g~Куплено.~s~ Расставить автомат — в меню ноутбука (~INPUT_CONTEXT_SECONDARY~).", isImportant: true);
				}
				movie.CallFunction("CLEAR_ALL");
				Fill(null);
			}
			pending = -1;
			pendingUpgrade = -1;
			return;
		}
		switch (sel)
		{
		case 202:
			screen = 0;
			movie.CallFunction("SHOW_SCREEN", 0);
			return;
		case 203:
			screen = 1;
			movie.CallFunction("SHOW_SCREEN", 1);
			return;
		case 204:
		{
			if (chosen < 0)
			{
				return;
			}
			ArcadeCore.CabinetType cabinetType = ArcadeCore.Type(chosen);
			if (cabinetType != null && !ArcadeCore.Owns(state, arcade, chosen))
			{
				if (Game.Player.Money < cabinetType.Price)
				{
					Overlay("ARC_APP_OV_1_T", L("ARC_APP_OV_1_Mb", "Не хватает денег на этот автомат."), confirm: false);
					pending = -2;
				}
				else
				{
					pending = chosen;
					Overlay("ARC_APP_OV_1_T", L("ARC_APP_OV_1_M", "Купить ~a~ за $~1~?").Replace("~a~", L("ARC_MAC_G" + chosen, cabinetType.Name)).Replace("~1~", cabinetType.Price.ToString("N0")), confirm: true);
				}
			}
			return;
		}
		}
		if (sel >= 0 && sel < 100)
		{
			if (screen == 1)
			{
				chosen = sel;
			}
			else if (sel <= 1)
			{
				pendingUpgrade = sel;
				Overlay("ARC_APP_OV_2_T", "Купить улучшение?", confirm: true);
			}
		}
	}

	internal void Close()
	{
		if (movie != null)
		{
			movie.Dispose();
		}
		movie = null;
		eventResult = -1;
		pending = -1;
		pendingUpgrade = -1;
	}
}
