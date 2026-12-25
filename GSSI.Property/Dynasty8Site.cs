using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using GTA;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Property;

public static class Dynasty8Site
{
	private const Hash GetCurrentWebsiteId = Hash.GET_CURRENT_WEBSITE_ID;

	private const Hash AddWebsiteComponent = Hash.ADD_TEXT_COMPONENT_SUBSTRING_WEBSITE;

	private const Hash EndMethodReturn = Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE;

	private const Hash IsReturnReady = Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY;

	private const Hash GetReturnInt = Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT;

	private const Hash ContainerLoaded = Hash.HAS_SCALEFORM_CONTAINER_MOVIE_LOADED_INTO_PARENT;

	private const string Site = "WWW_DYNASTY8REALESTATE_COM";

	private const int SiteId = 18;

	private const int PageListings = 2;

	private const int PagePurchase = 4;

	private static RealEstate estate;

	private static int movie;

	private static int fontLib;

	private static int pendingReturn;

	private static int pendingSite;

	private static int pendingPage;

	private static int movieSite = -1;

	private static int moviePage = -1;

	private static int nextPoll;

	private static int initState = 2;

	private static int pendingDynamic;

	private static int initSince;

	private static int refillAt;

	private static int chosenSlot = -1;

	private static int purchaseAt;

	private static float lastMx = -1f;

	private static float lastMy = -1f;

	private static bool started;

	private static float zoomSpeed;

	private static int homePage = -1;

	private static bool closing;

	private static List<PropertyDef> rows = new List<PropertyDef>();

	public static bool Active { get; private set; }

	public static void Open(RealEstate re)
	{
		estate = re;
		Active = true;
		started = (closing = false);
		movieSite = (moviePage = (chosenSlot = -1));
		homePage = -1;
		zoomSpeed = 0f;
		pendingReturn = (pendingSite = (pendingPage = (purchaseAt = (refillAt = 0))));
		initState = 2;
		Log.Write("Dynasty 8: opened");
	}

	public static void Close()
	{
		if (movie != 0 && Function.Call<bool>(Hash.HAS_SCALEFORM_MOVIE_LOADED, movie))
		{
			Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie, "SUPRESS_HISTORY");
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, false);
			Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
			Call("SHUTDOWN_MOVIE");
			closing = true;
		}
		else
		{
			Finish();
		}
	}

	private static void Finish()
	{
		closing = false;
		Release(movie);
		Release(fontLib);
		movie = (fontLib = 0);
		Active = false;
	}

	private static void Release(int handle)
	{
		if (handle == 0)
		{
			return;
		}
		IntPtr intPtr = Marshal.AllocHGlobal(8);
		try
		{
			Marshal.WriteInt64(intPtr, handle);
			Function.Call(Hash.SET_SCALEFORM_MOVIE_AS_NO_LONGER_NEEDED, intPtr);
		}
		catch (Exception ex)
		{
			Log.Write("Dynasty 8: release failed: " + ex.Message);
		}
		finally
		{
			Marshal.FreeHGlobal(intPtr);
		}
	}

	public static void Tick()
	{
		if (!Active)
		{
			return;
		}
		if (closing)
		{
			Finish();
			return;
		}
		Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
		Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 2);

		foreach (int c in new int[] { 1, 2, 24, 25, 68, 69, 70, 91, 92, 140, 141, 142, 257, 263, 264, 294 })
		{
			Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, c, true);
		}
		if (fontLib == 0)
		{
			fontLib = Function.Call<int>(Hash.REQUEST_SCALEFORM_MOVIE, "font_lib_web");
		}
		if (movie == 0)
		{
			movie = Function.Call<int>(Hash.REQUEST_SCALEFORM_MOVIE, "web_browser");
		}
		if (Function.Call<bool>(Hash.HAS_SCALEFORM_MOVIE_LOADED, fontLib) && Function.Call<bool>(Hash.HAS_SCALEFORM_MOVIE_LOADED, movie))
		{
			if (!started)
			{
				started = true;
				Call("SET_WIDESCREEN", Function.Call<bool>(Hash.GET_IS_WIDESCREEN) ? 1f : 0f);
				Call("SET_BROWSER_SKIN", 1f);
				Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie, "SHOW_CURSOR");
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, true);
				Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
				GoTo("WWW_DYNASTY8REALESTATE_COM");
				StartInit();
			}
			Function.Call(Hash.DRAW_SCALEFORM_MOVIE_FULLSCREEN, movie, 255, 255, 255, 255, 0);
			Watch();
			Input();
		}
	}

	private static void Watch()
	{
		if (pendingSite == 0 && pendingPage == 0 && Game.GameTime >= nextPoll)
		{
			nextPoll = Game.GameTime + 400;
			pendingSite = Ask("GET_SITE_ID");
			pendingPage = Ask("GET_PAGE_ID");
		}
		if (pendingSite != 0 && pendingPage != 0 && Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, pendingSite) && Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, pendingPage))
		{
			int num = Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, pendingSite);
			int num2 = Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, pendingPage);
			pendingSite = (pendingPage = 0);
			if (num != movieSite || num2 != moviePage)
			{
				movieSite = num;
				moviePage = num2;
				if (homePage < 0 && num == 18)
				{
					homePage = num2;
				}
				if (num > 0)
				{
					StartInit();
				}
				if (num == 18 && num2 == 4)
				{
					purchaseAt = Game.GameTime + 1200;
				}
			}
		}
		if (refillAt != 0 && Game.GameTime >= refillAt)
		{
			refillAt = 0;
			Populate();
		}
		SiteInit();
		if (purchaseAt != 0 && Game.GameTime >= purchaseAt)
		{
			purchaseAt = 0;
			FinishPurchase();
		}
		if (pendingReturn != 0 && Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, pendingReturn))
		{
			int num3 = Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, pendingReturn);
			pendingReturn = 0;
			if (movieSite == 18 && moviePage == 2 && num3 >= 0 && num3 < rows.Count * 2)
			{
				chosenSlot = num3 % rows.Count;
			}
		}
	}

	private static void Input()
	{
		float num = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 2, 239);
		float num2 = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 2, 240);
		if (num != lastMx || num2 != lastMy)
		{
			Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie, "SET_MOUSE_INPUT");
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_FLOAT, num);
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_FLOAT, num2);
			Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
			lastMx = num;
			lastMy = num2;
		}

		if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, 237) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, 201))
		{
			Call("SET_INPUT_EVENT", 16f);
			pendingReturn = Ask("GET_CURRENT_SELECTION");
		}

		if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_RELEASED, 2, 237) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_RELEASED, 2, 201))
		{
			Call("SET_INPUT_RELEASE_EVENT", 237f);
		}
		bool onMap = movieSite == 18 && moviePage == 2;
		bool wheelUp = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 2, 241);
		bool wheelDown = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 2, 242);
		if (onMap)
		{

			if (wheelDown)
			{
				zoomSpeed = zoomSpeed <= 0f ? 200f : Math.Min(1000f, zoomSpeed + 200f);
			}
			else if (wheelUp)
			{
				zoomSpeed = zoomSpeed >= 0f ? -200f : Math.Max(-1000f, zoomSpeed - 200f);
			}
			if (zoomSpeed != 0f)
			{
				zoomSpeed *= 0.9f;
				if (zoomSpeed < 5f && zoomSpeed > -5f)
				{
					zoomSpeed = 0f;
				}
				Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie, "SET_ANALOG_STICK_INPUT");
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_FLOAT, 0f);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_FLOAT, 0f);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_FLOAT, zoomSpeed);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, true);
				Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
			}
		}
		else
		{
			zoomSpeed = 0f;
			if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, 241))
			{
				Call("SCROLL_WEBPAGE_PIXELS", -100f);
			}
			if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, 242))
			{
				Call("SCROLL_WEBPAGE_PIXELS", 100f);
			}
		}

		if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, 238))
		{
			Back();
		}
	}

	public static bool Back()
	{
		if (!Active || closing)
		{
			return false;
		}
		if (homePage < 0 || moviePage < 0 || moviePage == homePage || movieSite != 18)
		{
			Close();
			return true;
		}
		Call("GO_BACK");
		return false;
	}

	private static void FinishPurchase()
	{
		if (chosenSlot < 0 || chosenSlot >= rows.Count)
		{
			GoTo("WWW_DYNASTY8REALESTATE_COM_S_PURCHASE_D_ERROR");
			return;
		}
		PropertyDef propertyDef = rows[chosenSlot];
		string reason;
		bool flag = estate.Buy(propertyDef, out reason);
		Log.Write(string.Format("Dynasty 8: purchase {0} ({1}): {2}", propertyDef.Label, estate.PriceOf(propertyDef), flag ? "done" : reason));
		GoTo("WWW_DYNASTY8REALESTATE_COM" + (flag ? "_S_PURCHASE_D_SUCCESS" : (estate.Owns(propertyDef.Id) ? "_S_PURCHASE_D_ERROR" : "_S_PURCHASE_D_FAILED")));
		if (!flag)
		{
			Toast.Show("Dynasty 8", propertyDef.Name, Theme.Accent, reason);
		}
	}

	private static void StartInit()
	{
		initState = 0;
		initSince = Game.GameTime;
		pendingDynamic = 0;
	}

	private static void SiteInit()
	{
		if (initState == 0)
		{
			if (Function.Call<bool>(Hash.HAS_SCALEFORM_CONTAINER_MOVIE_LOADED_INTO_PARENT, movie) || Game.GameTime - initSince >= 10000)
			{
				Call("INITIALISE_WEBSITE");
				pendingDynamic = Ask("IS_SITE_DYNAMIC");
				initState = 1;
			}
		}
		else if (initState == 1 && (Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, pendingDynamic) || Game.GameTime - initSince > 16000))
		{
			initState = 2;
			pendingDynamic = 0;
			Populate();
			refillAt = Game.GameTime + 400;
			Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie, "SET_CURSOR_STATE");
			Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "ARROW");
			Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
			Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
		}
	}

	private static void Populate()
	{
		rows = Catalog.All.Where((PropertyDef p) => !estate.Owns(p.Id)).ToList();
		Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie, "SET_DATA_SLOT_EMPTY");
		Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
		for (int i = 0; i < rows.Count; i++)
		{
			PropertyDef propertyDef = rows[i];
			Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie, "SET_DATA_SLOT");
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, i);
			Label(propertyDef.Label);
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_FLOAT, propertyDef.Door.X);
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_FLOAT, propertyDef.Door.Y);
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, estate.PriceOf(propertyDef));
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_PLAYER_NAME_STRING, propertyDef.Picture);
			Label(propertyDef.DescLabel);
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, propertyDef.SiteSize);
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 1);
			Label(propertyDef.Badge);
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, false);
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 0);
			Label("");
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 0);
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, false);
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, false);
			Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
		}
		Call("UPDATE_TEXT");
	}

	private static bool Exists(string label)
	{
		return Function.Call<bool>(Hash.DOES_TEXT_LABEL_EXIST, label);
	}

	private static void Label(string label)
	{
		if (string.IsNullOrEmpty(label) || !Exists(label))
		{
			Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "STRING");
			Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, label ?? "");
		}
		else
		{
			Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, label);
		}
		Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
	}

	private static int Ask(string method)
	{
		Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie, method);
		return Function.Call<int>(Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE);
	}

	private static void GoTo(string page)
	{
		Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie, "GO_TO_WEBPAGE");
		Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "STRING");
		Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_WEBSITE, page);
		Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
		Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
	}

	private static void Call(string method, float arg = -1f)
	{
		Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie, method);
		if (arg != -1f)
		{
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_FLOAT, arg);
		}
		Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
	}
}
