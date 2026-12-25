using System;
using GTA;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class GameBrowser
{
	private static readonly int[] BunkerSiteOfGameId = new int[11]
	{
		6, 7, 5, 10, 8, 9, 4, 0, 1, 2,
		3
	};

	private static readonly string[] BunkerLabel = new string[11]
	{
		"MP_BUNKER_1", "MP_BUNKER_2", "MP_BUNKER_3", "MP_BUNKER_4", "MP_BUNKER_5", "MP_BUNKER_6", "MP_BUNKER_7", "MP_BUNKER_9", "MP_BUNKER_10", "MP_BUNKER_11",
		"MP_BUNKER_12"
	};

	private static readonly string[] BunkerTexture = new string[11]
	{
		"MP_BNKR1", "MP_BNKR2", "MP_BNKR3", "MP_BNKR4", "MP_BNKR5", "MP_BNKR6", "MP_BNKR7", "MP_BNKR9", "MP_BNKR10", "MP_BNKR11",
		"MP_BNKR8"
	};

	private Scaleform movie;

	private Scaleform fonts;

	private string page;

	private int filledFor = -1;

	private int lastSite = -2;

	private int eventSel = -1;

	private PlayerState state;

	internal bool Active => movie != null;

	internal void Open(PlayerState s, string pageId)
	{
		state = s;
		page = pageId;
		filledFor = -1;
		lastSite = -2;
		eventSel = -1;
		fonts = new Scaleform("font_lib_web");
		movie = new Scaleform("web_browser");
		int num = Game.GameTime + 4000;
		while ((!movie.IsLoaded || !fonts.IsLoaded) && Game.GameTime < num)
		{
			Script.Yield();
		}
		if (!movie.IsLoaded)
		{
			GssiLog.Write("web: web_browser did not load");
			Notification.PostTicker("~r~Браузер не загрузился.", isImportant: true);
			Close();
		}
		else
		{
			Fill();
			Go(page);
			GssiLog.Write("web: opened " + page);
		}
	}

	private void Go(string id)
	{
		if (Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie.Handle, "GO_TO_WEBPAGE"))
		{
			Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "STRING");
			Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_WEBSITE, id);
			Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
			Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
		}
	}

	private bool Begin(string m)
	{
		return Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie.Handle, m);
	}

	private static void I(int v)
	{
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, v);
	}

	private static void F(float v)
	{
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_FLOAT, v);
	}

	private static void B(bool v)
	{
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, v);
	}

	private static void Lit(string v)
	{
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_LITERAL_STRING, v);
	}

	private static void PName(string v)
	{
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_PLAYER_NAME_STRING, v);
	}

	private static void Label(string v)
	{
		Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, v);
		Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
	}

	private static void End()
	{
		Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
	}

	private static int Clamp(long v)
	{
		return (int)Math.Max(0L, Math.Min(2147483647L, v));
	}

	private void Fill()
	{
		if (Begin("SET_DATA_SLOT_EMPTY"))
		{
			End();
		}
		if (Begin("SET_DATA_SLOT"))
		{
			I(0);
			I(-1);
			I(-1);
			I(-1);
			I(-1);
			I(-1);
			I(-1);
			I(-1);
			I(1);
			I(-1);
			Lit("Franklin");
			Lit("");
			I(-1);
			I(-1);
			B(v: true);
			Lit("");
			End();
		}
		int num = -1;
		BusinessState businessState = BunkerCore.Owned(state);
		if (businessState != null)
		{
			num = businessState.Location;
		}
		for (int i = 0; i < 11; i++)
		{
			int num2 = BunkerSiteOfGameId[i];
			BunkerCatalog.Site site = BunkerCatalog.Sites[num2];
			bool flag = num2 == num;
			int v = 16 + i;
			if (Begin("SET_DATA_SLOT"))
			{
				I(v);
				I(21 + i);
				Label(BunkerLabel[i]);
				I(2);
				F(site.Entrance.X);
				F(site.Entrance.Y);
				PName(BunkerTexture[i]);
				Label("MP_BWH_WEA_" + i + "D");
				Label("");
				I((!flag) ? Clamp(site.Price) : 0);
				I(flag ? Clamp(BunkerCatalog.StylePrices[0]) : 0);
				I(Clamp(BunkerCatalog.StylePrices[1]));
				I(Clamp(BunkerCatalog.StylePrices[2]));
				I(Clamp(265000L));
				I(Clamp(BunkerCatalog.RangePrices[1]));
				I(Clamp(BunkerCatalog.RangePrices[2]));
				I(Clamp(175000L));
				I(Clamp(BunkerCatalog.CaddyPrices[1]));
				I(Clamp(BunkerCatalog.CaddyPrices[2]));
				End();
			}
			if (Begin("APPEND_OFFICE_DATA_SLOT"))
			{
				I(v);
				for (int j = 0; j < 10; j++)
				{
					I(-1);
				}
				B(v: false);
				End();
			}
		}
		if (Begin("UPDATE_TEXT"))
		{
			End();
		}
	}

	private static bool Pressed(int c)
	{
		return Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, c) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, c);
	}

	internal void Tick()
	{
		if (!Active)
		{
			return;
		}
		Game.DisableAllControlsThisFrame();
		Function.Call(Hash.SET_MOUSE_CURSOR_THIS_FRAME);
		Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
		int num = Function.Call<int>(Hash.GET_CURRENT_WEBSITE_ID);
		if (num != lastSite)
		{
			GssiLog.Write("web: website id " + num);
			lastSite = num;
		}
		if (num == 28 && filledFor != 28)
		{
			Fill();
			filledFor = 28;
		}
		movie.CallFunction("SET_MOUSE_INPUT", Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 239), Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 240));
		ScreenFade.Draw(movie);
		if (Pressed(200) || Pressed(177))
		{
			Close();
		}
		else if (Pressed(202))
		{
			if (Begin("GO_BACK"))
			{
				End();
			}
		}
		else if (eventSel >= 0)
		{
			if (Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, eventSel))
			{
				int num2 = Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, eventSel);
				eventSel = -1;
				GssiLog.Write("web: site " + num + " selection " + num2);
			}
		}
		else if (Pressed(237) || Pressed(201))
		{
			if (Begin("SET_INPUT_EVENT"))
			{
				F(16f);
				End();
			}
			if (Begin("GET_CURRENT_SELECTION"))
			{
				eventSel = Function.Call<int>(Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE);
			}
		}
	}

	internal void Close()
	{
		if (movie != null)
		{
			movie.Dispose();
		}
		if (fonts != null)
		{
			fonts.Dispose();
		}
		movie = null;
		fonts = null;
		eventSel = -1;
	}
}
