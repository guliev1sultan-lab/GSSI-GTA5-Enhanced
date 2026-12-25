using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

public sealed class SecuroServScreen
{
	private const string Sounds = "GTAO_Exec_SecuroServ_Computer_Sounds";

	private const int VwIdBase = 23;

	private static readonly float[,] WhXY = new float[22, 2]
	{
		{ 234.2376f, -1946.627f },
		{ 896.4013f, -1035.933f },
		{ -1082.821f, -1261.822f },
		{ 51.31f, -2570.59f },
		{ 274.46f, -3015.293f },
		{ -424.789f, 185.59f },
		{ 1569.81f, -2130.083f },
		{ -1268.769f, -812.7471f },
		{ -528.27f, -1784.095f },
		{ 359.2f, 326.078f },
		{ -295.311f, -1353.118f },
		{ -315.2554f, -2697.967f },
		{ 540.4222f, -1945.05f },
		{ 500.0675f, -651.895f },
		{ 1013.557f, -2150.798f },
		{ -262.9621f, 202.4988f },
		{ -1070.599f, -2003.346f },
		{ 962.5995f, -1557.725f },
		{ -873.377f, -2734.696f },
		{ 95.899f, -2216.529f },
		{ 1018.735f, -2511.857f },
		{ 759.7921f, -899.2148f }
	};

	private static readonly float[,] VwXY = new float[9, 2]
	{
		{ 1001.701f, -1859.269f },
		{ 1763.221f, -1654.817f },
		{ 144.3986f, -3002.219f },
		{ -1156.016f, -2174.042f },
		{ -512.1462f, -2198.591f },
		{ -66.34f, -1827.459f },
		{ 804.2842f, -2224.391f },
		{ -634.8254f, -1780.845f },
		{ 1211.081f, -1262.385f }
	};

	private static readonly int[] CargoLabel = new int[22]
	{
		3, 2, 1, 0, 8, 4, 9, 6, 12, 14,
		13, 10, 20, 11, 17, 19, 5, 15, 7, 21,
		18, 16
	};

	private static readonly int[] VwLabel = new int[9] { 2, 7, 8, 9, 10, 3, 6, 1, 5 };

	private enum Ask
	{
		None,
		Info,
		BuyWarehouse,
		Shipment,
		Sell,
		VehSource,
		VehInterior,
		VehBuy
	}

	private static readonly int[] EnabledControls = new int[23]
	{
		187, 188, 189, 190, 195, 196, 197, 198, 199, 200,
		201, 202, 203, 205, 206, 207, 208, 237, 238, 239,
		240, 241, 242
	};

	private readonly CargoWorld cargo;

	private readonly VehicleCargoWorld vcargo;

	private Scaleform movie;

	private PlayerState state;

	private float officeX;

	private float officeY;

	private Action onClose;

	internal Action OpenPropertySite;

	private Vector3 openPos;

	private int screen = -1;

	private Ask ask;

	private bool overlay;

	private int askIdx = -1;

	private int askCrates;

	private int vwStyle;

	private int retSel = -1;

	private int retWh = -1;

	private int selExpires;

	private int retScreen = -1;

	private int screenExpires;

	private int nextScreenPoll;

	private float lastMx = -1f;

	private float lastMy = -1f;

	private int stickLx = 127;

	private int stickLy = 127;

	private int stickRx = 127;

	private int stickRy = 127;

	private int lastCooldown;

	private readonly HashSet<string> tutShown = new HashSet<string>();

	public bool Active { get; private set; }

	public SecuroServScreen(CargoWorld cargo, VehicleCargoWorld vcargo)
	{
		this.cargo = cargo;
		this.vcargo = vcargo;
	}

	public void Open(PlayerState s, float ox, float oy, Action closed)
	{
		if (Active)
		{
			return;
		}
		state = s;
		officeX = ox;
		officeY = oy;
		onClose = closed;
		Active = true;
		screen = -1;
		ask = Ask.None;
		overlay = false;
		askIdx = -1;
		vwStyle = 0;
		retSel = -1;
		retWh = -1;
		retScreen = -1;
		nextScreenPoll = 0;
		lastMx = -1f;
		lastMy = -1f;
		lastCooldown = 0;
		tutShown.Clear();
		Ped character = Game.Player.Character;
		openPos = (character != null && character.Exists()) ? character.Position : Vector3.Zero;
		if (!LoadMovie())
		{
			Close();
			return;
		}
		Fill();
		Function.Call(Hash.START_AUDIO_SCENE, "GTAO_Computer_Screen_Active_Scene");
		GssiLog.Write("securoserv opened");
	}

	private bool LoadMovie()
	{
		if (movie != null)
		{
			movie.Dispose();
		}
		movie = new Scaleform("securoserv");
		int num = Game.GameTime + 3000;
		while (!movie.IsLoaded && Game.GameTime < num)
		{
			Script.Wait(0);
		}
		if (!movie.IsLoaded)
		{
			GssiLog.Write("securoserv scaleform not loaded");
			Notification.PostTicker("~r~СекьюроСерв не загрузился.", isImportant: true);
			return false;
		}
		return true;
	}

	private void Fill()
	{
		movie.CallFunction("SET_PLAYER_DATA", CargoScreen.OfficePlayerData(state, CargoScreen.OrgNameOf(state), officeX, officeY));
		List<int> owned = cargo.OwnedIndices(state);
		for (int i = 0; i < 22; i++)
		{
			AddWarehouse(i, owned);
		}
		int ownedVw = vcargo.OwnedLocation(state);
		int cars = vcargo.CarCount(state);
		for (int j = 0; j < 9; j++)
		{
			AddVehicleWarehouse(j, ownedVw, cars);
		}
		movie.CallFunction("REMOVE_ACTIVE_USER", "Franklin");
		movie.CallFunction("ADD_ACTIVE_USER", "Franklin", "Franklin", "", " ", " ");
		GssiLog.Write("securoserv filled: cargo owned " + owned.Count + ", vehicle wh " + ownedVw + " cars " + cars);
	}

	private bool Begin(string method)
	{
		return Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie.Handle, method);
	}

	private static void End()
	{
		Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
	}

	private static void PInt(int v)
	{
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, v);
	}

	private static void PFloat(float v)
	{
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_FLOAT, v);
	}

	private static void PBool(bool v)
	{
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, v);
	}

	private static void PStr(string v)
	{
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_TEXTURE_NAME_STRING, v ?? "");
	}

	private static bool HasLabel(string label)
	{
		if (string.IsNullOrEmpty(label) || !Function.Call<bool>(Hash.DOES_TEXT_LABEL_EXIST, label))
		{
			return false;
		}
		string localizedString = Game.GetLocalizedString(label);
		return !string.IsNullOrEmpty(localizedString) && localizedString != "NULL";
	}

	private static void PText(string label, string fallback, int number = -1)
	{
		if (HasLabel(label))
		{
			Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, label);
			if (number != -1)
			{
				Function.Call(Hash.ADD_TEXT_COMPONENT_INTEGER, number);
			}
			Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
		}
		else
		{
			PStr(fallback);
		}
	}

	private static string L(string label, string fallback)
	{
		return HasLabel(label) ? Game.GetLocalizedString(label) : fallback;
	}

	private void Event(int id)
	{
		movie.CallFunction("SET_INPUT_EVENT", (float)id, -1f, -1f, -1f, -1f);
	}

	private void ReleaseEvent(int id)
	{
		movie.CallFunction("SET_INPUT_RELEASE_EVENT", (float)id, -1f, -1f, -1f, -1f);
	}

	private static void Sound(string name)
	{
		Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, name, Sounds, true);
	}

	private static string ZoneOf(Vector3 p)
	{
		return Function.Call<string>(Hash.GET_NAME_OF_ZONE, p.X, p.Y, p.Z);
	}

	private static string CargoName(int i)
	{
		return L("MP_WHOUSE_" + CargoLabel[i], CargoCore.Names[i]);
	}

	private static string VwName(int l)
	{
		return L("MP_WAREHOUSE_" + VwLabel[l], VehicleCargoCore.WarehouseNames[l] + " — склад автомобилей");
	}

	private void AddWarehouse(int i, List<int> owned)
	{
		int id = CargoLabel[i];
		int slot = owned.IndexOf(i);
		bool own = slot >= 0;
		int size = CargoCore.SizeOf(i);
		BusinessState value = null;
		if (own)
		{
			state.Businesses.TryGetValue("cargo_" + i, out value);
		}
		int stock = value?.Stock ?? 0;
		string zone = (id + 1 == 6 || id + 1 == 8) ? "WH_LISA_1" : ZoneOf(CargoWorld.Entrances[i]);
		if (Begin("ADD_WAREHOUSE"))
		{
			PInt(id);
			PFloat(WhXY[i, 0]);
			PFloat(WhXY[i, 1]);
			PInt((int)CargoCore.Prices[i]);
			PText("MP_WHOUSE_" + id, CargoCore.Names[i]);
			PText(zone, CargoCore.Areas[i]);
			PText("MP_WHOUSE_" + id + "DES", CargoCore.Areas[i]);
			PStr("DYN_MPWH_" + (id + 1));
			PBool(own);
			PInt(size);
			PInt(CargoCore.Capacity[size]);
			PInt(stock);
			PInt(own ? ((int)Math.Min(2147483647L, CargoCore.SellTotal(stock))) : 0);
			PInt(-1);
			PInt(own ? (cargo.SourceWaitMs(i) / 1000) : (-1));
			PInt(own ? slot : (-1));
			PInt(-1);
			End();
		}

		if (Begin("ADD_WAREHOUSE_SHIPMENTS"))
		{
			PInt(id);
			PInt(1);
			PInt((int)CargoCore.SourceCost[0]);
			PStr("");
			PInt(2);
			PInt((int)CargoCore.SourceCost[1]);
			PStr("");
			PInt(3);
			PInt((int)CargoCore.SourceCost[2]);
			PBool(false);
			PInt(-1);
			PInt(-1);
			PInt(-1);
			End();
		}
	}

	private int VwStyle(int location)
	{
		foreach (BusinessState value in state.Businesses.Values)
		{
			if (value.Owned && value.Category == "vehicle_wh" && value.Location == location)
			{
				return value.InteriorStyle;
			}
		}
		return 0;
	}

	private void AddVehicleWarehouse(int i, int ownedVw, int cars)
	{
		int num = VwLabel[i];
		bool own = i == ownedVw;
		long num2 = own ? 0 : VehicleCargoCore.WarehousePrices[i];
		long[] stylePrices = VehicleCargoCore.StylePrices;
		string zone = (num == 9 || num == 10) ? "WH_LISA_1" : ZoneOf(VehicleCargoWorld.Entrances[i]);
		int num3 = vcargo.SourceCooldownLeft();
		if (Begin("ADD_VEHICLE_WAREHOUSE"))
		{
			PInt(num + VwIdBase);
			PFloat(VwXY[i, 0]);
			PFloat(VwXY[i, 1]);
			PInt((int)(own ? 0 : (num2 + stylePrices[0])));
			PInt(-1);
			PInt((int)(num2 + stylePrices[1]));
			PInt(-1);
			PInt((int)(num2 + stylePrices[2]));
			PInt(-1);
			PText("MP_WAREHOUSE_" + num, VehicleCargoCore.WarehouseNames[i] + " — склад автомобилей");
			PText(zone, VehicleCargoCore.WarehouseNames[i]);
			PText("IE_WH_DESC_" + num, own ? ("Ваш склад: " + cars + "/40 машин") : "Вместимость 40 машин");
			PStr("IE_WH_TXD_" + num);
			PBool(own);
			PInt(40);
			PInt(own ? cars : 0);
			PInt(own ? ((int)Math.Min(2147483647L, vcargo.StoredValue(state))) : 0);
			PFloat((num3 > 0) ? ((float)(num3 / 1000)) : 0f);
			PInt(own ? VwStyle(i) : (-1));
			End();
		}
	}

	private int CargoIndexOfId(int id)
	{
		for (int i = 0; i < 22; i++)
		{
			if (CargoLabel[i] == id)
			{
				return i;
			}
		}
		return -1;
	}

	private int VwIndexOfId(int id)
	{
		for (int i = 0; i < 9; i++)
		{
			if (VwLabel[i] + VwIdBase == id)
			{
				return i;
			}
		}
		return -1;
	}

	private void Overlay(Ask kind, string titleLabel, string titleFallback, string textLabel, string textFallback, int number, bool cancel, bool choice, bool interior)
	{
		if (!Begin("SHOW_OVERLAY"))
		{
			return;
		}
		PText(titleLabel, titleFallback);
		PText(textLabel, textFallback, number);
		PText("WHOUSE_CONF", "Подтвердить");
		if (cancel)
		{
			PText("WHOUSE_CANC", "Отмена");
		}
		else
		{
			PStr("");
		}
		PBool(choice);
		PBool(interior);
		End();
		ask = kind;
		overlay = true;
		GssiLog.Write("securoserv overlay " + kind + ": " + (titleLabel ?? titleFallback) + " / " + (HasLabel(textLabel) ? textLabel : textFallback));
	}

	private void Info(string titleLabel, string titleFallback, string textLabel, string textFallback, bool success = false)
	{
		Overlay(Ask.Info, titleLabel, titleFallback, textLabel, textFallback, -1, cancel: false, success, interior: false);
	}

	private void HideOverlay(bool cancelSound)
	{
		movie.CallFunction("HIDE_OVERLAY");
		overlay = false;
		ask = Ask.None;
		if (cancelSound)
		{
			Sound("Popup_Cancel");
		}
	}

	private static bool Pressed(int c)
	{
		return Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, c) || Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 2, c);
	}

	private static bool Released(int c)
	{
		return Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_RELEASED, 2, c) || Function.Call<bool>(Hash.IS_CONTROL_JUST_RELEASED, 2, c);
	}

	private static bool Held(int c)
	{
		return Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 2, c) || Function.Call<bool>(Hash.IS_CONTROL_PRESSED, 2, c);
	}

	private static bool In(float x, float y, float x0, float x1, float y0, float y1)
	{
		return x > x0 && x < x1 && y > y0 && y < y1;
	}

	public void Tick()
	{
		if (!Active || movie == null)
		{
			return;
		}
		Ped character = Game.Player.Character;
		if (character != null && character.Exists() && openPos != Vector3.Zero && character.Position.DistanceTo(openPos) > 5f)
		{
			GssiLog.Write("securoserv: player moved away, closing");
			Close();
			return;
		}
		Game.DisableAllControlsThisFrame();
		int[] enabledControls = EnabledControls;
		foreach (int num in enabledControls)
		{
			Function.Call(Hash.ENABLE_CONTROL_ACTION, 2, num, true);
		}

		Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
		Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 1);
		ScreenFade.Draw(movie);

		if (Released(199) || Pressed(200))
		{
			Close();
			return;
		}
		UpdateCooldown();
		if (MazeBankButton())
		{
			return;
		}
		ForwardInput();
		if (!Active)
		{
			return;
		}
		PollScreen();
		PollSelection();
	}

	private bool MazeBankButton()
	{
		if (screen != 3 || OpenPropertySite == null || overlay)
		{
			return false;
		}
		float x = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 2, 239);
		float y = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 2, 240);
		bool flag = In(x, y, 0.69f, 0.93f, 0.84f, 0.9f);
		PropertySite.Rect(0.69f, 0.84f, 0.24f, 0.06f, flag ? 1535575u : 2437170u);
		PropertySite.Label("Мэйз Банк: недвижимость", 0.705f, 0.854f, 0.34f);
		if (flag && Pressed(237))
		{
			GssiLog.Write("securoserv: maze bank property site");
			Close();
			OpenPropertySite();
			return true;
		}
		return false;
	}

	private void ForwardInput()
	{
		bool cursor = Function.Call<bool>((Hash)0xA571D46727E2B718uL, 2);
		if (Pressed(205))
		{
			Event(205);
		}
		if (Pressed(206))
		{
			Event(206);
		}
		if (Held(207))
		{
			Event(207);
		}
		if (Released(207))
		{
			ReleaseEvent(207);
		}
		if (Held(208))
		{
			Event(208);
		}
		if (Released(208))
		{
			ReleaseEvent(208);
		}
		for (int i = 187; i <= 190; i++)
		{
			if (Pressed(i))
			{
				Event(i);
			}
		}
		bool flag = Pressed(201);
		if (flag)
		{
			Event(201);
		}

		bool flag2 = Pressed(202) || (cursor && Pressed(238));
		if (flag2 && Back())
		{
			return;
		}
		if (Pressed(203))
		{
			Event(203);
		}
		if (Released(201))
		{
			ReleaseEvent(201);
		}
		bool flag3 = false;
		if (cursor)
		{
			float num = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 2, 239);
			float num2 = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 2, 240);
			if (num != lastMx || num2 != lastMy)
			{
				movie.CallFunction("SET_MOUSE_INPUT", num, num2);
				lastMx = num;
				lastMy = num2;
			}
			flag3 = Pressed(237);
			if (flag3)
			{
				Event(237);
			}
			if (Released(237))
			{
				ReleaseEvent(237);
			}
			if (Released(238))
			{
				ReleaseEvent(238);
			}
			if (Held(241))
			{
				Event(241);
			}
			if (Held(242))
			{
				Event(242);
			}
		}
		else
		{
			Sticks();
		}

		if (overlay && (Released(202) || (cursor && Released(238))))
		{
			HideOverlay(cancelSound: true);
			vwStyle = 0;
		}
		if (flag || flag3)
		{
			RequestSelection();
		}
		if (flag || flag2 || flag3)
		{
			RequestScreen();
		}
	}

	private bool Back()
	{
		if ((screen != 4 && screen != 6) || !overlay)
		{
			Event(202);
		}
		if (screen == 3 || screen == 0)
		{
			GssiLog.Write("securoserv: back on screen " + screen + ", closing");
			Close();
			return true;
		}
		return false;
	}

	private void Sticks()
	{
		int num = Function.Call<int>(Hash.GET_CONTROL_VALUE, 2, 195);
		int num2 = Function.Call<int>(Hash.GET_CONTROL_VALUE, 2, 196);
		if (num != 127 || stickLx != 127 || num2 != 127 || stickLy != 127)
		{
			stickLx = num;
			stickLy = num2;
			movie.CallFunction("SET_ANALOG_STICK_INPUT", true, num, num2, false);
		}
		int num3 = Function.Call<int>(Hash.GET_CONTROL_VALUE, 2, 197);
		int num4 = Function.Call<int>(Hash.GET_CONTROL_VALUE, 2, 198);
		if (num3 != 127 || stickRx != 127 || num4 != 127 || stickRy != 127)
		{
			stickRx = num3;
			stickRy = num4;
			movie.CallFunction("SET_ANALOG_STICK_INPUT", false, num3, num4, Held(241) || Held(242));
		}
	}

	private void UpdateCooldown()
	{
		int num = vcargo.SourceCooldownLeft();
		int num2 = ((num > 0) ? (num / 1000 + 1) : 0);
		if (num2 != lastCooldown)
		{
			lastCooldown = num2;
			movie.CallFunction("UPDATE_COOLDOWN", num2);
		}
	}

	private void RequestScreen()
	{
		if (retScreen < 0 && Begin("GET_CURRENT_SCREEN_ID"))
		{
			retScreen = Function.Call<int>(Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE);
			screenExpires = Game.GameTime + 1000;
		}
	}

	private void PollScreen()
	{
		if (retScreen < 0)
		{
			if (Game.GameTime >= nextScreenPoll)
			{
				nextScreenPoll = Game.GameTime + 400;
				RequestScreen();
			}
			return;
		}
		if (Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, retScreen))
		{
			int num = Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, retScreen);
			retScreen = -1;
			if (num != screen)
			{
				OnScreen(num);
			}
		}
		else if (Game.GameTime >= screenExpires)
		{
			retScreen = -1;
		}
	}

	private void RequestSelection()
	{
		if (retSel >= 0)
		{
			return;
		}
		if (Begin("GET_CURRENT_SELECTION"))
		{
			retSel = Function.Call<int>(Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE);
		}
		if (Begin("GET_SELECTED_WAREHOUSE_ID"))
		{
			retWh = Function.Call<int>(Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE);
		}
		selExpires = Game.GameTime + 1000;
	}

	private void PollSelection()
	{
		if (retSel < 0)
		{
			return;
		}
		bool flag = retWh < 0 || Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, retWh);
		if (Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, retSel) && flag)
		{
			int sel = Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, retSel);
			int wh = ((retWh >= 0) ? Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, retWh) : (-1));
			retSel = -1;
			retWh = -1;
			Handle(sel, wh);
		}
		else if (Game.GameTime >= selExpires)
		{
			GssiLog.Write("securoserv: selection result timed out");
			retSel = -1;
			retWh = -1;
		}
	}

	private void OnScreen(int id)
	{
		GssiLog.Write("securoserv screen " + screen + " -> " + id);
		screen = id;
		tutShown.Clear();
		switch (id)
		{
		case 1:
			Tutorial("SECURO_SUM_TUT", 6000);
			break;
		case 2:
			Tutorial((cargo.OwnedIndices(state).Count > 0) ? "SECURO_PURCH_TUT" : "SECURO_MAP_TUT", 8000);
			break;
		case 4:
			Tutorial((vcargo.SourceCooldownLeft() > 0) ? "IE_SEC_TUT5" : "IE_SEC_TUT4", 6000);
			break;
		case 5:
			Tutorial((vcargo.OwnedLocation(state) >= 0) ? "IE_SEC_TUT2" : "IE_SEC_TUT1", 6000);
			break;
		}
	}

	private void Tutorial(string label, int ms)
	{
		if (tutShown.Add(label) && HasLabel(label))
		{
			Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, label);
			Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, true, ms);
		}
	}

	private void Handle(int sel, int wh)
	{
		int num = CargoIndexOfId(wh);
		int num2 = VwIndexOfId(wh);
		GssiLog.Write("securoserv selection " + sel + " warehouse " + wh + " (cargo " + num + ", vehicle " + num2 + ") screen " + screen + " ask " + ask);
		if (num >= 0 && cargo.OwnedIndices(state).Contains(num))
		{
			if (cargo.SourceWaitMs(num) > 0)
			{
				Tutorial("SECURO_BUY_CD", 5000);
			}
			else if (cargo.SellWaitMs(num) > 0)
			{
				Tutorial("SECURO_SELL_CD", 5000);
			}
		}

		if (screen == 0 && sel == 1002)
		{
			movie.CallFunction("showScreen", 3);
			GssiLog.Write("securoserv: login as boss -> desktop");
			return;
		}
		switch (sel)
		{
		case 3007:
			AskBuyWarehouse(num);
			break;
		case 3008:
		case 3009:
		case 3010:
			AskShipment(num, sel - 3007);
			break;
		case 3011:
			AskSell(num);
			break;
		case 3012:
			if (ask == Ask.Info || ask == Ask.None)
			{
				HideOverlay(cancelSound: false);
			}
			else
			{
				Sound("Popup_Confirm_Success");
				ConfirmCargo();
			}
			break;
		case 3013:
			HideOverlay(cancelSound: true);
			break;
		case 4001:
		case 5006:
			Sound("Sell");
			AskSource();
			break;
		case 4003:
		case 5007:
			if (ask == Ask.Info || ask == Ask.None)
			{
				HideOverlay(cancelSound: false);
			}
			else
			{
				Sound("Popup_Confirm_Success");
				ConfirmVehicle();
			}
			break;
		case 4004:
		case 5008:
			HideOverlay(cancelSound: true);
			vwStyle = 0;
			break;
		case 4018:
		case 5005:
			AskBuyVehicleWarehouse((num2 >= 0) ? num2 : ((ask == Ask.VehInterior) ? askIdx : vcargo.OwnedLocation(state)));
			break;
		case 5010:
			AskInteriorForPurchase(num2);
			break;
		case 4023:
		case 5011:
			AskRenovation();
			break;
		case 4015:
		case 5012:
			vwStyle = 0;
			GssiLog.Write("securoserv interior 0");
			break;
		case 4016:
		case 5013:
			vwStyle = 1;
			GssiLog.Write("securoserv interior 1");
			break;
		case 4017:
		case 5014:
			vwStyle = 2;
			GssiLog.Write("securoserv interior 2");
			break;
		case 4019:
		case 5015:
			vwStyle = 0;
			HideOverlay(cancelSound: false);
			break;
		}
	}

	private void AskBuyWarehouse(int idx)
	{
		if (idx < 0 || cargo.OwnedIndices(state).Contains(idx))
		{
			return;
		}
		askIdx = idx;
		Overlay(Ask.BuyWarehouse, "WHOUSE_PURCH", "Покупка склада", "WHOUSE_PURCHQ", "Купить склад " + CargoName(idx) + " за $" + CargoCore.Prices[idx].ToString("N0") + "?", -1, cancel: true, choice: true, interior: false);
	}

	private void AskShipment(int idx, int n)
	{
		if (idx < 0 || !cargo.OwnedIndices(state).Contains(idx))
		{
			return;
		}
		if (cargo.SourceWaitMs(idx) > 0)
		{
			Info("CONTRA_PURFA", "Товар недоступен", "WH_MFREASON_11", "Подождите, пока для этого склада появится новый груз (" + (cargo.SourceWaitMs(idx) / 60000 + 1) + " мин.).");
			return;
		}
		askIdx = idx;
		askCrates = n;
		Overlay(Ask.Shipment, "WHOUSE_SHI", "Закупка груза", null, "Закупить " + n + " ящ. за $" + CargoCore.SourceCost[n - 1].ToString("N0") + " для склада " + CargoName(idx) + "? Груз нужно будет забрать и привезти на склад.", -1, cancel: true, choice: true, interior: false);
	}

	private void AskSell(int idx)
	{
		if (idx < 0 || !cargo.OwnedIndices(state).Contains(idx))
		{
			return;
		}
		state.Businesses.TryGetValue("cargo_" + idx, out var value);
		if (cargo.Busy)
		{
			Sound("Popup_Confirm_Fail");
			Info("CONTRA_SALEF", "Покупатель недоступен", "WH_MFREASON_10", "Сейчас уже идёт другая операция с грузом.");
		}
		else if (value == null || value.Stock <= 0)
		{
			Info("MP_WH_SELL", "Продажа груза", "MP_WH_SELL_FE", "Этот склад пуст.");
		}
		else if (cargo.SellWaitMs(idx) > 0)
		{
			Info("CONTRA_SALEF", "Покупатель недоступен", "WH_MFREASON_9", "Подождите, пока найдётся покупатель (" + (cargo.SellWaitMs(idx) / 60000 + 1) + " мин.).");
		}
		else
		{
			askIdx = idx;
			Overlay(Ask.Sell, "MP_WH_SELL", "Продажа груза", "MP_WH_SELL_C", "Продать особый груз с этого склада?", -1, cancel: true, choice: true, interior: false);
		}
	}

	private void ConfirmCargo()
	{
		Ask ask = this.ask;
		int num = askIdx;
		HideOverlay(cancelSound: false);
		switch (ask)
		{
		case Ask.BuyWarehouse:
		{
			List<int> list = cargo.OwnedIndices(state);
			if (list.Count >= 5)
			{
				Info("WHOUSE_PURFA", "Покупка не удалась", null, "У вас уже 5 складов особого груза.");
				break;
			}
			if (Game.Player.Money < CargoCore.Prices[num])
			{
				Info("WHOUSE_PURFA", "Покупка не удалась", "WHSE_PURCHF_NM", "Недостаточно денег: нужно $" + CargoCore.Prices[num].ToString("N0") + ".");
				break;
			}
			cargo.Buy(num);
			list = cargo.OwnedIndices(state);
			if (list.Contains(num))
			{
				GssiLog.Write("securoserv action: bought cargo warehouse " + num);
				Info("WHOUSE_PURCH", "Покупка склада", "WHOUSE_PURCHD", "Склад куплен.", success: true);

				foreach (int item in list)
				{
					AddWarehouse(item, list);
				}
			}
			else
			{
				Info("WHOUSE_PURFA", "Покупка не удалась", "WHOUSE_PURCHF", "Покупка не удалась.");
			}
			break;
		}
		case Ask.Shipment:
		{
			long num2 = CargoCore.SourceCost[askCrates - 1];
			state.Businesses.TryGetValue("cargo_" + num, out var value);
			if (cargo.Busy)
			{
				Sound("Popup_Confirm_Fail");
				Info("WHOUSE_PURFA", "Покупка не удалась", "WH_MFREASON_10", "Сейчас уже идёт другая операция с грузом.");
			}
			else if (Game.Player.Money < num2)
			{
				Sound("Popup_Confirm_Fail");
				Info("WHOUSE_PURFA", "Покупка не удалась", null, "Недостаточно денег: нужно $" + num2.ToString("N0") + ".");
			}
			else if (value == null || value.Stock + askCrates > CargoCore.Capacity[CargoCore.SizeOf(num)])
			{
				Sound("Popup_Confirm_Fail");
				Info("WHOUSE_PURFA", "Покупка не удалась", null, "На складе нет места.");
			}
			else
			{
				int n = askCrates;
				GssiLog.Write("securoserv action: source " + n + " crates for warehouse " + num);
				Close();
				cargo.StartSourceFromPc(num, n);
			}
			break;
		}
		case Ask.Sell:
		{
			GssiLog.Write("securoserv action: sell from warehouse " + num);
			Close();
			bool flag = false;
			try
			{
				flag = cargo.OpenRemote(num, sell: true);
			}
			catch (Exception ex)
			{
				GssiLog.Write("securoserv sell " + num + ": " + ex.Message);
			}
			if (!flag)
			{
				Sound("Popup_Confirm_Fail");
				Notification.PostTicker("~r~Продажа с этого склада сейчас недоступна.", isImportant: true);
			}
			break;
		}
		}
	}

	private void AskSource()
	{
		if (vcargo.OwnedLocation(state) < 0)
		{
			Info("SEC_VEH_STEAL", "Найти машину", null, "Сначала купите склад автомобилей.");
		}
		else if (vcargo.SourceCooldownLeft() > 0)
		{
			Info("SEC_VEH_STEAL", "Найти машину", "SEC_V_STEAL_F", "Сейчас машин нет. Попробуйте позже (" + (vcargo.SourceCooldownLeft() / 1000 + 1) + " с).");
		}
		else
		{
			Overlay(Ask.VehSource, "SEC_VEH_STEAL", "Найти машину", "SEC_VEH_STEALQ", "СекьюроСерв укажет машину для угона. Доставьте её на склад; ремонт — за ваш счёт.", -1, cancel: true, choice: true, interior: false);
		}
	}

	private void AskInteriorForPurchase(int idx)
	{
		if (idx < 0)
		{
			return;
		}
		int num = vcargo.OwnedLocation(state);
		if (num >= 0 && num != idx && vcargo.CarCount(state) > 0)
		{
			Info("WHOUSE_PURFA", "Покупка не удалась", "SEC_WHOUSE_NEMP", "Сначала продайте все машины со своего склада, потом его можно обменять на другой.");
			return;
		}
		vwStyle = 0;
		askIdx = idx;
		Overlay(Ask.VehInterior, "IEWH_SEL_INTT", "Выбор интерьера", "IEWH_SEL_INTD", "Выберите интерьер для покупки.", -1, cancel: true, choice: true, interior: true);
	}

	private void AskRenovation()
	{
		int num = vcargo.OwnedLocation(state);
		if (num < 0)
		{
			Info("WHOUSE_PURFA", "Покупка не удалась", null, "Сначала купите склад автомобилей.");
			return;
		}
		vwStyle = VwStyle(num);
		askIdx = num;
		Overlay(Ask.VehInterior, "IEWH_SEL_INTT", "Выбор интерьера", "IEWH_SEL_INTD", "Выберите интерьер для покупки.", -1, cancel: true, choice: true, interior: true);
	}

	private long TradeCredit(int idx)
	{
		try
		{
			PropertyOffer propertyOffer = new PropertyOffer();
			propertyOffer.Id = "vehicle_wh_" + idx;
			propertyOffer.Category = "vehicle_wh";
			propertyOffer.Location = idx;
			propertyOffer.BasePrice = VehicleCargoCore.WarehousePrices[idx] + VehicleCargoCore.StylePrices[vwStyle];
			PurchaseOptions purchaseOptions = new PurchaseOptions();
			purchaseOptions.InteriorStyle = vwStyle;
			return Market.Quote(state, propertyOffer, purchaseOptions, null).TradeInCredit;
		}
		catch (Exception ex)
		{
			GssiLog.Write("securoserv trade credit: " + ex.Message);
			return 0L;
		}
	}

	private void AskBuyVehicleWarehouse(int idx)
	{
		if (idx < 0)
		{
			return;
		}
		int num = vcargo.OwnedLocation(state);
		askIdx = idx;
		if (idx == num)
		{
			Overlay(Ask.VehBuy, "IEWHINT_PURCH", "Ремонт склада автомобилей", "IEWHINT_PURCHQ", "Купить этот интерьер за $" + VehicleCargoCore.StylePrices[vwStyle].ToString("N0") + "?", -1, cancel: true, choice: true, interior: false);
		}
		else if (num >= 0)
		{
			long num2 = TradeCredit(idx);
			Overlay(Ask.VehBuy, "IEWHOUSE_PURCH", "Покупка склада автомобилей", "IE_WH_TRADE", "У вас уже есть склад автомобилей: при покупке он обменивается, это сэкономит $" + num2.ToString("N0") + ". Продолжить?", (int)Math.Min(2147483647L, num2), cancel: true, choice: true, interior: false);
		}
		else
		{
			Overlay(Ask.VehBuy, "IEWHOUSE_PURCH", "Покупка склада автомобилей", "IEWHOUSE_PURCHQ", "Купить " + VwName(idx) + " за $" + (VehicleCargoCore.WarehousePrices[idx] + VehicleCargoCore.StylePrices[vwStyle]).ToString("N0") + "?", -1, cancel: true, choice: true, interior: false);
		}
	}

	private void ConfirmVehicle()
	{
		Ask ask = this.ask;
		int num = askIdx;
		HideOverlay(cancelSound: false);
		switch (ask)
		{
		case Ask.VehInterior:

			AskBuyVehicleWarehouse(num);
			break;
		case Ask.VehBuy:
		{
			int num2 = vcargo.OwnedLocation(state);
			int num3 = vwStyle;
			vwStyle = 0;
			if (num == num2)
			{
				if (VwStyle(num2) == num3)
				{
					Info("WHOUSE_PURFA", "Покупка не удалась", "IEWH_INT_PURCHF", "Этот интерьер у вас уже есть.");
					break;
				}
				if (Game.Player.Money < VehicleCargoCore.StylePrices[num3])
				{
					Info("WHOUSE_PURFA", "Покупка не удалась", "IEWH_PURCHF_NM", "Недостаточно денег на этот интерьер.");
					break;
				}
				string text = vcargo.Renovate(state, num3);
				if (text == null)
				{
					GssiLog.Write("securoserv action: renovated vehicle warehouse " + num2 + " style " + num3);
					Info("IEWHOUSE_PURCH", "Склад автомобилей", "IEWHINT_PURCHD", "Ремонт завершён.", success: true);
					AddVehicleWarehouse(num2, num2, vcargo.CarCount(state));
				}
				else
				{
					Info("WHOUSE_PURFA", "Покупка не удалась", null, text);
				}
				break;
			}
			long num4 = VehicleCargoCore.WarehousePrices[num] + VehicleCargoCore.StylePrices[num3] - ((num2 >= 0) ? TradeCredit(num) : 0);
			if (Game.Player.Money < num4)
			{
				Info("WHOUSE_PURFA", "Покупка не удалась", "WHSE_PURCHF_NM", "Недостаточно денег: нужно $" + num4.ToString("N0") + ".");
				break;
			}
			vcargo.Buy(num, num3);
			int num5 = vcargo.OwnedLocation(state);
			if (num5 == num)
			{
				GssiLog.Write("securoserv action: bought vehicle warehouse " + num + " style " + num3 + " (old " + num2 + ")");
				Info("IEWHOUSE_PURCH", "Склад автомобилей", "IEWHOUSE_PURCHD", "Склад автомобилей куплен.", success: true);
				int cars = vcargo.CarCount(state);
				if (num2 >= 0)
				{
					AddVehicleWarehouse(num2, num5, cars);
				}
				AddVehicleWarehouse(num, num5, cars);
			}
			else
			{
				Info("WHOUSE_PURFA", "Покупка не удалась", "WHOUSE_PURCHF", "Покупка не удалась.");
			}
			break;
		}
		case Ask.VehSource:
		{
			string text2 = vcargo.CannotSource(state);
			if (vcargo.CarCount(state) >= 40)
			{
				Sound("Popup_Confirm_Fail");
				Info("SEC_VEH_STEAL", "Найти машину", "SEC_WHOUSE_FULL", "Склад заполнен (40/40). Продайте машину.");
			}
			else if (text2 != null)
			{
				Sound("Popup_Confirm_Fail");
				Info("SEC_VEH_STEAL", "Найти машину", null, text2);
			}
			else
			{
				GssiLog.Write("securoserv action: source vehicle");
				Close();
				vcargo.StartSourcePublic(state);
			}
			break;
		}
		}
	}

	public void Close()
	{
		if (Active)
		{
			Active = false;
			ask = Ask.None;
			overlay = false;
			retSel = -1;
			retWh = -1;
			retScreen = -1;
			screen = -1;
			Sound("Logout");
			Function.Call(Hash.STOP_AUDIO_SCENE, "GTAO_Computer_Screen_Active_Scene");
			if (movie != null)
			{
				movie.Dispose();
			}
			movie = null;
			GssiLog.Write("securoserv closed");
			if (onClose != null)
			{
				onClose();
			}
		}
	}
}
