using System;
using GTA;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class AgencyScreen
{
	private static readonly string[] Name = new string[6] { "FXR_STSTART_RP", "FXR_STSTART_RV", "FXR_STSTART_AS", "FXR_STSTART_RE", "FXR_STSTART_PR", "FXR_STSTART_TD" };

	private static readonly string[] Stat = new string[6] { "FIX_A_STAT_VAR", "FIX_A_STAT_VHR", "FIX_A_STAT_GE", "FIX_A_STAT_VIP", "FIX_A_STAT_AP", "FIX_A_STAT_AD" };

	private Scaleform movie;

	private PlayerState state;

	private BusinessState agency;

	private Action save;

	private Func<int, bool> start;

	private readonly Random rng = new Random();

	private int screen;

	private int tab;

	private int eventResult = -1;

	private int resultExpires;

	internal bool Active => movie != null;

	private static void Text(string label)
	{
		Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, label);
		Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
	}

	private void Begin(string m)
	{
		Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie.Handle, m);
	}

	private static void I(int v)
	{
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, v);
	}

	private static void B(bool v)
	{
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, v);
	}

	private static void S(string v)
	{
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_LITERAL_STRING, v);
	}

	private static void End()
	{
		Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
	}

	internal void Open(PlayerState s, BusinessState b, Action saveState, Func<int, bool> startContract)
	{
		state = s;
		agency = b;
		save = saveState;
		start = startContract;
		movie = new Scaleform("FIXER_APP");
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
		screen = 0;
		Begin("SHOW_LOGIN_SCREEN");
		S("Franklin");
		End();
	}

	private void Home()
	{
		screen = 1;
		Begin("SHOW_HOME_SCREEN");
		Text("FIX_APP_SECU_T");
		Text("FIX_APP_VIP_T");
		B(v: true);
		Text("FIX_VIP_INTRO");
		End();
	}

	private void Contracts()
	{
		screen = 3;
		AgencyCore.Offer[] array = AgencyCore.Offers(state, agency, rng);
		Begin("SHOW_SECURITY_CONTRACT_SELECTION_SCREEN");
		I(AgencyCore.Completed(state, agency));
		I((int)Math.Min(2147483647L, AgencyCore.Earnings(state, agency)));
		for (int i = 0; i < 3; i++)
		{
			Text(Name[array[i].Type]);
			Text(Name[array[i].Type] + "_D");
			I(array[i].Difficulty + 1);
			S("SEC_VIP_LANDING_IMAGE");
		}
		I(AgencyCore.TypeCount(state, agency, array[0].Type));
		for (int i = 0; i < 3; i++)
		{
			I(array[i].Reward);
		}
		B(v: true);
		End();
		Tab(0);
	}

	private void Tab(int i)
	{
		tab = i;
		AgencyCore.Offer[] array = AgencyCore.Offers(state, agency, rng);
		Begin("UPDATE_SECURITY_CONTRACT_SELECTION_SCREEN");
		Text(Stat[array[i].Type]);
		I(AgencyCore.TypeCount(state, agency, array[i].Type));
		B(v: true);
		Text("FAPP_CONTRACTS_COMPLETE");
		I(AgencyCore.Completed(state, agency));
		B(v: true);
		Text("FAPP_EARNINGS");
		I((int)Math.Min(2147483647L, AgencyCore.Earnings(state, agency)));
		B(v: true);
		End();
		Begin("UPDATE_SECURITY_CONTRACT_SELECTION_TAB");
		Text(Name[array[i].Type]);
		Text(Name[array[i].Type] + "_D");
		I(array[i].Difficulty + 1);
		S("SEC_VIP_LANDING_IMAGE");
		I(array[i].Reward);
		End();
		bool flag = AgencyCore.CooldownLeft(state, agency) > 0;
		if (flag)
		{
			GssiHint.Frame(Game.GetLocalizedString("FXR_NX_SEC_WAIT"));
		}
		Begin("UPDATE_START_BUTTON");
		Text("FIX_APP_ACC_CON");
		B(!flag);
		End();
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
		float num = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 2, 239);
		float num2 = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 2, 240);
		movie.CallFunction("SET_MOUSE_INPUT", num, num2);
		ScreenFade.Draw(movie);
		if (Pressed(172))
		{
			movie.CallFunction("SET_INPUT_EVENT", 188f, -1f, -1f, -1f, -1f);
		}
		if (Pressed(173))
		{
			movie.CallFunction("SET_INPUT_EVENT", 187f, -1f, -1f, -1f, -1f);
		}
		if (Pressed(174))
		{
			movie.CallFunction("SET_INPUT_EVENT", 189f, -1f, -1f, -1f, -1f);
		}
		if (Pressed(175))
		{
			movie.CallFunction("SET_INPUT_EVENT", 190f, -1f, -1f, -1f, -1f);
		}
		if (Pressed(202) || Pressed(200) || Pressed(238))
		{
			if (screen == 3)
			{
				Home();
			}
			else
			{
				Close();
			}
			return;
		}
		if (eventResult < 0 && (Pressed(201) || Pressed(237)))
		{
			if (screen == 0)
			{
				Home();
				return;
			}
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

	private void Handle(int sel)
	{
		switch (sel)
		{
		case 216:
			Home();
			break;
		case 203:
		case 220:
		case 221:
			Contracts();
			break;
		case 211:
			Tab(0);
			break;
		case 212:
			Tab(1);
			break;
		case 213:
			Tab(2);
			break;
		case 218:
		{
			if (AgencyCore.CooldownLeft(state, agency) > 0)
			{
				GssiHint.Frame(Game.GetLocalizedString("FXR_NX_SEC_WAIT"));
				break;
			}
			bool flag = false;
			try
			{
				flag = start != null && start(tab);
			}
			catch (Exception ex)
			{
				GssiLog.Write("agency start contract: " + ex.Message);
			}
			if (flag)
			{
				Close();
			}
			break;
		}
		case 204:
		case 219:
			GssiHint.Frame(Game.GetLocalizedString("FIX_VIP_INTRO"));
			break;
		case 217:
			if (screen == 0)
			{
				Home();
			}
			break;
		case 205:
		case 206:
		case 207:
		case 208:
		case 209:
		case 210:
		case 214:
		case 215:
			break;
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
	}
}
