using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class BunkerScreen
{
	private const string Sounds = "DLC_GR_Disruption_Logistics_Sounds";

	private const int AskNone = 0;
	private const int AskSell = 2;
	private const int AskSteal = 3;
	private const int AskSellLarge = 5;
	private const int AskShutdown = 6;
	private const int AskRestart = 7;
	private const int AskBuy = 8;
	private const int AskStaffManu = 9;
	private const int AskStaffResearch = 10;
	private const int AskStaffBoth = 11;
	private const int AskUpgradeStaff = 12;
	private const int AskUpgradeSecurity = 13;
	private const int AskUpgradeEquipment = 14;
	private const int AskFastTrack = 15;

	private static readonly int[] EnabledControls = new int[23]
	{
		187, 188, 189, 190, 195, 196, 197, 198, 199, 200,
		201, 202, 203, 204, 205, 206, 237, 238, 239, 240,
		241, 242, 0
	};

	private Scaleform movie;

	private PlayerState state;

	private BusinessState bunker;

	private Action save;

	private Func<bool, bool> startSale;

	private Func<bool> startSteal;

	private readonly Random rng = new Random();

	private int screen = -1;

	private int ask;

	private bool overlay;

	private bool sellLosSantos;

	private int supplyQuote;

	private long fastTrackQuote;

	private int retSel = -1;

	private int retScreen = -1;

	private int selExpires;

	private float clickX;

	private float clickY;

	private int fastTrackProject = -1;

	private int retDeactivated = -1;

	private int lastSig = -1;

	private int stickLx = 127;

	private int stickLy = 127;

	private int stickRx = 127;

	private int stickRy = 127;

	private Vector3 openPos;

	private Action onClose;

	internal bool Active => movie != null;

	internal void Open(PlayerState s, BusinessState b, Action saveState, Func<bool, bool> sale, Func<bool> steal, Action closed)
	{
		if (movie != null)
		{
			return;
		}
		LaptopExtras.Set(s, b);
		state = s;
		bunker = b;
		save = saveState;
		startSale = sale;
		startSteal = steal;
		onClose = closed;
		screen = -1;
		ask = AskNone;
		overlay = false;
		retSel = -1;
		retScreen = -1;
		retDeactivated = -1;
		fastTrackProject = -1;
		lastSig = -1;
		Ped character = Game.Player.Character;
		openPos = (character != null && character.Exists()) ? character.Position : Vector3.Zero;
		movie = new Scaleform("DISRUPTION_LOGISTICS");
		int num = Game.GameTime + 3000;
		while (!movie.IsLoaded && Game.GameTime < num)
		{
			Script.Yield();
		}
		if (!movie.IsLoaded)
		{
			GssiLog.Write("bunker: DISRUPTION_LOGISTICS did not load");
			Notification.PostTicker("~r~Компьютер бункера не загрузился.", isImportant: true);
			Close(animate: true, sound: false);
			return;
		}
		Fill(full: true);
		if (!Function.Call<bool>(Hash.IS_AUDIO_SCENE_ACTIVE, "GTAO_Computer_Screen_Active_Scene"))
		{
			Function.Call(Hash.START_AUDIO_SCENE, "GTAO_Computer_Screen_Active_Scene");
		}
		GssiLog.Write("bunker: computer opened (stock " + b.Stock + ", supplies " + b.Supplies + ", research " + BunkerCore.ResearchPercent(s, b) + "%, staff " + BunkerCore.Assignment(s, b) + ", active " + b.Active + ")");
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

	private static void PStr(string v)
	{
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_TEXTURE_NAME_STRING, v ?? "");
	}

	private static void PLiteral(string v)
	{
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_LITERAL_STRING, v ?? "");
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

	private static void PText(string label, string fallback, long number = long.MinValue)
	{
		if (HasLabel(label))
		{
			Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, label);
			if (number != long.MinValue)
			{
				Function.Call(Hash.ADD_TEXT_COMPONENT_INTEGER, (int)Math.Min(2147483647L, number));
			}
			Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
		}
		else
		{
			PStr((number != long.MinValue) ? (fallback ?? "").Replace("~1~", number.ToString("N0")) : fallback);
		}
	}

	private static void Sound(string name)
	{
		Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, name, Sounds, true);
	}

	private void Event(int id)
	{
		movie.CallFunction("SET_INPUT_EVENT", (float)id, -1f, -1f, -1f, -1f);
	}

	private void ReleaseEvent(int id)
	{
		movie.CallFunction("SET_INPUT_RELEASE_EVENT", (float)id, -1f, -1f, -1f, -1f);
	}

	private static void Help(string label, int ms)
	{
		if (HasLabel(label))
		{
			Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, label);
			Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, true, ms);
		}
	}

	private void Show(int s)
	{
		if (screen != s)
		{
			GssiLog.Write("bunker: show screen " + s + " (was " + screen + ")");
			screen = s;
			movie.CallFunction("SHOW_SCREEN", s);
		}
	}

	private static long Stat(PlayerState s, string k)
	{
		string value;
		long result;
		return (s.Data.TryGetValue("bunker.stat." + k, out value) && long.TryParse(value, out result)) ? result : 0;
	}

	private static int Pct(long done, long tries)
	{
		return (tries > 0) ? ((int)Math.Min(100.0, Math.Round((double)done * 100.0 / (double)tries))) : 0;
	}

	private static int Clamp100(int v)
	{
		return Math.Max(0, Math.Min(100, v));
	}

	private bool ShutDown => !bunker.Active;

	private void Fill(bool full)
	{
		SetStats();
		SetResupplies();
		SetUpgrades();
		SetSellPrices();
		SetResearch();
		if (full)
		{
			for (int i = 0; i < BunkerCatalog.Research.Length; i++)
			{
				AddUnlockable(i);
			}
		}
		SetButtonStates();
		lastSig = Signature();
	}

	private int Signature()
	{
		return bunker.Supplies | (bunker.Stock << 8) | (BunkerCore.ResearchPercent(state, bunker) << 16) | (BunkerCore.Assignment(state, bunker) << 24) | ((bunker.Active ? 1 : 0) << 26);
	}

	private static string BunkerLabel(int image)
	{
		return "MP_BUNKER_" + ((image >= 7) ? (image + 2) : (image + 1));
	}

	private int Status()
	{
		if (ShutDown)
		{
			return 2;
		}
		return BunkerCore.Producing(state, bunker, rng) ? 1 : 3;
	}

	private void SetStats()
	{
		BunkerCatalog.Site site = BunkerCatalog.Sites[bunker.Location];
		Vector3 entrance = (site.Image == 10) ? new Vector3(-3101.287f, 1362.6764f, 19.2333f) : site.Entrance;
		string zone = Function.Call<string>(Hash.GET_NAME_OF_ZONE, entrance.X, entrance.Y, entrance.Z);
		long salesBC = Stat(state, "salesBC");
		long salesLS = Stat(state, "salesLS");
		if (!Begin("SET_STATS"))
		{
			return;
		}
		PLiteral("Franklin");
		PLiteral(CargoScreen.OrgNameOf(state));
		PLiteral("UA_BUNKER_TXD_" + site.Image);
		PText(BunkerLabel(site.Image), site.Name + " Bunker");
		PText(zone, site.Name);
		PInt(Status());
		PInt(Clamp100(bunker.Stock));
		PInt(Clamp100(BunkerCore.ResearchPercent(state, bunker)));
		PInt(Clamp100(bunker.Supplies));
		PInt((int)Math.Min(2147483647L, Stat(state, "earned")));
		PInt((int)(salesBC + salesLS));
		PInt(Clamp100(Pct(Stat(state, "supDone"), Math.Max(Stat(state, "supDone"), Stat(state, "supTries")))));
		PInt(Clamp100(Pct(salesLS, Math.Max(salesLS, Stat(state, "triesLS")))));
		PInt(Clamp100(Pct(salesBC, Math.Max(salesBC, Stat(state, "triesBC")))));
		PInt((int)Stat(state, "units"));
		PInt(BunkerCore.UnlockedCount(state));
		PInt(BunkerCatalog.Research.Length);
		PInt(BunkerCore.Assignment(state, bunker));
		End();
	}

	private void SetResupplies()
	{
		movie.CallFunction("SET_RESUPPLIES", McSupplies.Price(bunker), 2, 2, -1);
	}

	private void SetUpgrades()
	{
		int equipment = (bunker.EquipmentLevel > 0) ? (-1) : ((int)BunkerCatalog.EquipmentPrice);
		int staff = (bunker.Staff > 0) ? (-1) : ((int)BunkerCatalog.StaffPrice);
		int security = (bunker.SecurityLevel > 0) ? (-1) : ((int)BunkerCatalog.SecurityPrice);
		movie.CallFunction("SET_UPGRADES", equipment, 2, staff, 2, security, 2, -1, -1, -1);
	}

	private void SetSellPrices()
	{
		movie.CallFunction("SET_SELL_PRICES", (int)Math.Min(2147483647L, BunkerCore.SalePrice(bunker, losSantos: true)), (int)Math.Min(2147483647L, BunkerCore.SalePrice(bunker, losSantos: false)));
	}

	private void SetResearch()
	{
		int pct = BunkerCore.ResearchPercent(state, bunker);
		int project = BunkerCore.CurrentProject(state, bunker, rng);
		int assign = BunkerCore.Assignment(state, bunker);
		string image = "";
		string desc = "RES_UNLCK_FT_D1";
		string title = "RES_UNLCK_LCK";
		string descFb = "Персонал работает над текущим проектом. Можно ускорить исследование.";
		string titleFb = "ЗАКРЫТО";
		int stage = 0;
		if (project < 0)
		{
			desc = "DL_NO_PROJECT_D";
			descFb = "Нет активных проектов.";
			title = "DL_NO_PROJECT_T";
			titleFb = "Проект: нет";
		}
		else if (pct == 0 && assign == 0)
		{
			desc = "RES_UNLCK_FT_D5";
			descFb = "Назначьте персонал на исследования на странице «Персонал».";
			title = "DL_NO_PROJECT_T";
			titleFb = "Проект: нет";
		}
		else if (pct < 100)
		{
			if (pct <= 0)
			{
				title = "RES_NEXT_PROJ";
				titleFb = "Следующий проект:";
				desc = (assign == 0) ? "RES_UNLCK_FT_D3" : "RES_UNLCK_FT_D2";
				descFb = (assign == 0) ? "Назначьте персонал на исследования." : "Персонал начнёт следующий проект, когда будет сырьё.";
			}
			else
			{
				if (assign == 0)
				{
					desc = "RES_UNLCK_FT_D4";
					descFb = "Назначьте персонал на исследования или ускорьте проект.";
				}
				title = "RES_CUR_PROJ";
				titleFb = "Текущий проект:";
			}
			stage = 1;
			image = "UA_UNLOCK_" + (project + 1);
		}
		else
		{
			stage = 2;
			image = "UA_UNLOCK_" + (project + 1);
			desc = "RES_UNLCK_D_" + project;
			descFb = BunkerCatalog.Research[project];
			title = "RES_CUR_PROJ";
			titleFb = "Текущий проект:";
		}
		if (!Begin("SET_RESEARCH"))
		{
			return;
		}
		PInt((int)BunkerCore.FastTrackPrice(pct));
		PInt(Clamp100(pct));
		PLiteral(image);
		PInt(stage);
		PText(desc, descFb);
		PText(title, titleFb);
		PInt(-1);
		End();
	}

	private void AddUnlockable(int i)
	{
		bool flag = BunkerCore.IsUnlocked(state, i);
		if (!Begin("ADD_RESEARCH_UNLOCKABLE"))
		{
			return;
		}
		PInt(flag ? 2 : 1);
		PLiteral("UA_UNLOCK_" + (i + 1) + (flag ? "" : "_LOCKED"));
		if (flag)
		{
			PText("RES_UNLCK_T_" + i, BunkerCatalog.Research[i]);
		}
		else
		{
			PText("RES_UNLCK_LCK", "ЗАКРЫТО");
		}
		PText(flag ? ("RES_UNLCK_D_" + i) : "RES_UNLCK_LCK_D", flag ? BunkerCatalog.Research[i] : "Откройте это исследованием.");
		PInt(i);
		End();
	}

	private void SetButtonStates()
	{
		int pct = BunkerCore.ResearchPercent(state, bunker);
		int setup = 0;
		int resupply = ShutDown ? 1 : 2;
		int research = ShutDown ? 1 : 2;
		int staff = 2;
		int upgrades = 2;
		int shutdown = ShutDown ? 0 : 2;
		int restart = ShutDown ? 2 : 0;
		int sell = (bunker.Stock <= 0) ? 1 : 2;
		int fastTrack = (pct < 1 || pct > 99 || fastTrackProject >= 0) ? 1 : 2;
		int buy = (bunker.Supplies >= 100) ? 1 : 2;
		movie.CallFunction("SET_BUTTON_STATES", setup, resupply, research, staff, upgrades, shutdown, restart, sell, fastTrack, buy);
	}

	private void Overlay(int kind, string textLabel, string textFallback, bool confirm, bool failSound, bool linkSound, long number = long.MinValue, string image = null, string titleLabel = null, string titleFallback = null)
	{
		if (!Begin("SHOW_OVERLAY"))
		{
			return;
		}
		PText(textLabel, textFallback, number);
		if (confirm)
		{
			PText("WHOUSE_CONF", "Подтвердить");
			PText("WHOUSE_CANC", "Отмена");
		}
		else
		{
			PText("OR_OVRLY_OK", "OK");
			PText("", "");
		}
		if (!string.IsNullOrEmpty(image))
		{
			PLiteral(image);
		}
		if (!string.IsNullOrEmpty(titleLabel))
		{
			PText(titleLabel, titleFallback);
		}
		End();
		if (linkSound)
		{
			Sound("Click_Link");
		}
		else if (failSound)
		{
			Sound("Click_Fail");
		}
		ask = kind;
		overlay = true;
		GssiLog.Write("bunker: overlay " + kind + " " + textLabel + ((number != long.MinValue) ? (" $" + number) : ""));
	}

	private void Info(string label, string fallback, bool fail = true)
	{
		Overlay(AskNone, label, fallback, confirm: false, fail, linkSound: false);
	}

	private void Ask(int kind, string label, string fallback, long number = long.MinValue, bool link = true)
	{
		Overlay(kind, label, fallback, confirm: true, failSound: false, link, number);
	}

	private void HideOverlay()
	{
		movie.CallFunction("HIDE_OVERLAY");
		overlay = false;
		ask = AskNone;
		if (fastTrackProject >= 0 && !fastTrackWaiting)
		{

			AddUnlockable(fastTrackProject);
			fastTrackProject = -1;
			SetButtonStates();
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

	internal void Tick()
	{
		if (!Active)
		{
			return;
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists() || character.IsDead || (openPos != Vector3.Zero && character.Position.DistanceTo(openPos) > 5f))
		{
			GssiLog.Write("bunker: player moved away or died, computer closed");
			Close();
			return;
		}
		Game.DisableAllControlsThisFrame();
		int[] enabledControls = EnabledControls;
		foreach (int num in enabledControls)
		{
			if (num != 0)
			{
				Function.Call(Hash.ENABLE_CONTROL_ACTION, 2, num, true);
			}
		}

		Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
		Function.Call(Hash.HIDE_SCRIPTED_HUD_COMPONENT_THIS_FRAME, 19);
		Function.Call(Hash.THEFEED_HIDE_THIS_FRAME);
		Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 1);
		ScreenFade.Draw(movie);
		if (Released(199))
		{
			GssiLog.Write("bunker: computer closed (pause)");
			Close();
			return;
		}

		if (Pressed(200))
		{
			Back();
			if (!Active)
			{
				return;
			}
		}
		ForwardInput();
		if (!Active)
		{
			return;
		}
		PollFastTrack();
		PollSelection();
		RefreshIfChanged();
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
		if (cursor)
		{
			if (Pressed(188))
			{
				Event(301);
			}
			if (Pressed(187))
			{
				Event(300);
			}
			if (Released(187))
			{
				ReleaseEvent(300);
			}
			if (Released(188))
			{
				ReleaseEvent(301);
			}
		}
		else
		{
			if (Pressed(188))
			{
				Event(188);
			}
			if (Pressed(187))
			{
				Event(187);
			}
		}
		if (Pressed(189))
		{
			Event(189);
		}
		if (Pressed(190))
		{
			Event(190);
		}
		bool accept = Pressed(201);
		if (accept)
		{
			Event(201);
		}
		if (Released(202))
		{
			Back();
			if (!Active)
			{
				return;
			}
		}
		if (Pressed(203))
		{
			Event(203);
		}
		if (Pressed(204))
		{
			Event(204);
		}
		bool click = false;
		if (cursor)
		{
			float x = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 2, 239);
			float y = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 2, 240);
			movie.CallFunction("SET_MOUSE_INPUT", x, y);
			click = Pressed(237);
			if (click)
			{

				Event(201);
				clickX = x;
				clickY = y;
			}
			if (Pressed(238))
			{
				Back();
				if (!Active)
				{
					return;
				}
			}

			ScreenInput.Wheel(movie);
		}
		else
		{
			Sticks();
		}
		if (accept || click)
		{
			RequestSelection();
		}
	}

	private int lastBackAt;

	private void Back()
	{
		if (fastTrackWaiting || Game.GameTime - lastBackAt < 300)
		{
			return;
		}
		lastBackAt = Game.GameTime;
		Event(202);
		Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "Click_Back", "DLC_Biker_Computer_Sounds", true);
		if ((screen == 0 || screen == 1 || screen < 0) && !overlay)
		{
			GssiLog.Write("bunker: back on screen " + screen + ", computer closed");
			Close();
			return;
		}
		if (overlay)
		{
			GssiLog.Write("bunker: overlay " + ask + " closed by back");
			HideOverlay();
		}
		else
		{
			GssiLog.Write("bunker: back to home screen from " + screen);
			screen = 1;
		}
	}

	private void Sticks()
	{
		int num = Function.Call<int>(Hash.GET_CONTROL_VALUE, 2, 195);
		int num2 = Function.Call<int>(Hash.GET_CONTROL_VALUE, 2, 196);
		if (num != 127 || stickLx != 127 || num2 != 127 || stickLy != 127)
		{
			stickLx = num;
			stickLy = num2;
			movie.CallFunction("SET_ANALOG_STICK_INPUT", true, num, num2);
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
		if (Begin("GET_CURRENT_SCREEN_ID"))
		{
			retScreen = Function.Call<int>(Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE);
		}
		selExpires = Game.GameTime + 1000;
	}

	private void PollSelection()
	{
		if (retSel < 0)
		{
			return;
		}
		bool flag = retScreen < 0 || Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, retScreen);
		if (Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, retSel) && flag)
		{
			int sel = Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, retSel);
			int num = ((retScreen >= 0) ? Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, retScreen) : screen);
			retSel = -1;
			retScreen = -1;
			if (num != screen)
			{
				GssiLog.Write("bunker: screen " + screen + " -> " + num);
				screen = num;
			}
			Handle(sel);
		}
		else if (Game.GameTime >= selExpires)
		{
			GssiLog.Write("bunker: selection result timed out on screen " + screen);
			retSel = -1;
			retScreen = -1;
			Fallback();
		}
	}

	private void RefreshIfChanged()
	{
		if (overlay || fastTrackProject >= 0 || Function.Call<int>(Hash.GET_FRAME_COUNT) % 30 != 0)
		{
			return;
		}
		int num = Signature();
		if (num != lastSig)
		{
			Fill(full: false);
		}
	}

	private bool fastTrackWaiting;

	private void PollFastTrack()
	{
		if (!fastTrackWaiting)
		{
			return;
		}
		if (retDeactivated < 0)
		{
			if (Begin("APP_IS_DEACTIVATED"))
			{
				retDeactivated = Function.Call<int>(Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE);
			}
			return;
		}
		if (!Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, retDeactivated))
		{
			return;
		}
		bool flag = Function.Call<bool>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_BOOL, retDeactivated);
		retDeactivated = -1;
		if (flag)
		{
			return;
		}
		fastTrackWaiting = false;
		int num = fastTrackProject;
		GssiLog.Write("bunker: fast-track animation finished, project " + num);
		Overlay(AskNone, "RES_UNLCK_D_" + num, BunkerCatalog.Research[num], confirm: false, failSound: false, linkSound: false, long.MinValue, "UA_UNLOCK_" + (num + 1), "UA_FT_TITLE", "Исследование завершено");
	}

	private void Fallback()
	{
		if (screen == 0)
		{
			Show(1);
			return;
		}
		if (screen != 1 || overlay || !In(clickX, clickY, 0.156f, 0.322f, 0.43f, 0.93f))
		{
			return;
		}
		float num = clickY;
		int sel = ((num > 0.493f && num < 0.536f) ? 3 : ((num > 0.557f && num < 0.602f) ? 4 : ((num > 0.619f && num < 0.662f) ? 21 : ((num > 0.683f && num < 0.725f) ? 5 : ((num > 0.736f && num < 0.786f) ? 6 : (-1))))));
		if (sel >= 0)
		{
			GssiLog.Write("bunker: home fallback by click position -> " + sel);
			Handle(sel);
		}
	}

	private bool SupplyOnWay()
	{
		if (McSupplies.Remaining(state, bunker) > 0)
		{
			return true;
		}
		BunkerCore.Job job = BunkerCore.ReadJob(state);
		return job != null && job.Kind == 1;
	}

	private bool CanLaunch()
	{
		return BunkerCore.ReadJob(state) == null && !BunkerCore.RaidActive(state, null);
	}

	private void Handle(int sel)
	{
		GssiLog.Write("bunker: selection " + sel + " on screen " + screen + " overlay " + ask);
		if (fastTrackWaiting)
		{
			return;
		}
		if (screen == 0 && !overlay)
		{

			Sound("Click_Link");
			Show(1);
			return;
		}
		switch (sel)
		{
		case 0:
			Sound("Click_Link");
			HideOverlay();
			return;
		case 1:
			Confirm();
			return;
		case 2:

			Sound("Click_Link");
			return;
		case 3:
			if (ShutDown)
			{
				Info("OR_RESUP_RES", "Возобновите производство или исследования, чтобы закупать сырьё.");
			}
			else
			{
				Sound("Click_Link");
				Show(2);
			}
			return;
		case 4:
			if (ShutDown)
			{
				Info("OR_RESEA_RES", "Возобновите производство или исследования, чтобы управлять исследованиями.");
			}
			else
			{
				Sound("Click_Link");
				Show(3);
			}
			return;
		case 5:
			Sound("Click_Link");
			Show(4);
			return;
		case 6:
			Sound("Click_Link");
			Show(5);
			return;
		case 7:
			if (SupplyOnWay())
			{
				Info("UA_CANT_SDOWN", "Нельзя закрыть бизнес, пока доставляется сырьё.");
			}
			else if (BunkerCore.RaidActive(state, bunker.Id))
			{
				Info("UA_CANT_SDOWN1", "Нельзя закрыть бизнес во время нападения.");
			}
			else
			{
				Ask(AskShutdown, "OR_STOP_PRODG", "Весь товар и прогресс исследований будут потеряны. Закрыть бизнес?");
			}
			return;
		case 8:
			AskRestartOverlay();
			return;
		case 9:
		case 10:
			sellLosSantos = sel == 9;
			AskSellOverlay();
			return;
		case 11:
			AskBuyOverlay();
			return;
		case 12:
			if (bunker.Supplies >= 100)
			{
				Info("OR_MIS_NA_B", "Сырьё сейчас не нужно.");
			}
			else if (SupplyOnWay())
			{
				Info("OR_MIS_NA_C", "Партия сырья уже в пути.");
			}
			else if (!CanLaunch())
			{
				Info("BKR_TF_R6", "Не удалось начать задание.");
			}
			else
			{
				Ask(AskSteal, "BU_STEAL_SUP", "Украсть сырьё для бизнеса?");
			}
			return;
		case 13:
		case 14:
		case 15:
			AskUpgradeOverlay(sel - 13);
			return;
		case 16:
			if (BunkerCore.Assignment(state, bunker) == 0)
			{
				Info("UA_MODE_S_FAIL1", "Персонал уже занят производством.");
			}
			else
			{
				Ask(AskStaffManu, "UA_MODE_S_CON_A", "Назначить весь персонал на производство?", long.MinValue, link: false);
			}
			return;
		case 17:
			if (BunkerCore.Assignment(state, bunker) == 1)
			{
				Info("UA_MODE_S_FAIL2", "Персонал уже занят исследованиями.");
			}
			else if (BunkerCore.AllUnlocked(state))
			{
				Info("UA_MODE_S_FAIL4", "Все исследования завершены.");
			}
			else
			{
				Ask(AskStaffResearch, "UA_MODE_S_CON_B", "Назначить весь персонал на исследования?", long.MinValue, link: false);
			}
			return;
		case 18:
			if (BunkerCore.Assignment(state, bunker) == 2)
			{
				Info("UA_MODE_S_FAIL3", "Персонал уже занят производством и исследованиями.");
			}
			else if (BunkerCore.AllUnlocked(state))
			{
				Info("UA_MODE_S_FAIL4", "Все исследования завершены.");
			}
			else
			{
				Ask(AskStaffBoth, "UA_MODE_S_CON_C", "Разделить персонал между производством и исследованиями?", long.MinValue, link: false);
			}
			return;
		case 19:
			AskFastTrackOverlay();
			return;
		case 20:
			Sound("Click_Link");
			Show(6);
			return;
		case 21:
			if (bunker.Stock > 0)
			{
				Sound("Click_Link");
				Show(7);
			}
			else
			{
				Info("DL_BUS_EMPTY", "Нет оружия для продажи.");
			}
			return;
		case 1000:
		case 1001:
		case 1002:
			Sound("Click_Link");
			return;
		}
	}

	private void AskRestartOverlay()
	{
		int assign = BunkerCore.Assignment(state, bunker);
		if (bunker.Supplies <= 0)
		{
			string[] array = new string[3] { "UA_START_PRD_N1", "UA_START_PRD_N2", "UA_START_PRD_N3" };
			Ask(AskRestart, array[assign], "Без сырья работа не начнётся. Возобновить бизнес?");
		}
		else
		{
			string[] array2 = new string[3] { "UA_START_PROD1", "UA_START_PROD2", "UA_START_PROD3" };
			Ask(AskRestart, array2[assign], "Возобновить работу бизнеса?");
		}
	}

	private void AskSellOverlay()
	{
		if (bunker.Stock <= 0)
		{
			Info("DL_BUS_EMPTY", "Нет оружия для продажи.");
		}
		else if (!CanLaunch())
		{
			Info("BKR_TF_R6", "Не удалось начать задание.");
		}
		else if (bunker.Stock > 25)
		{
			Overlay(AskSellLarge, "OR_SELL_GDB", "Для большой продажи может понадобиться несколько машин.", confirm: false, failSound: false, linkSound: true);
		}
		else
		{
			Ask(AskSell, "UA_SELL_GD", "Продать весь запас оружия?");
		}
		GssiLog.Write("bunker: sell asked, " + (sellLosSantos ? "Los Santos" : "Blaine County") + " $" + BunkerCore.SalePrice(bunker, sellLosSantos));
	}

	private void AskBuyOverlay()
	{
		int num = McSupplies.Price(bunker);
		state.Bank = Game.Player.Money;
		if (ShutDown)
		{
			Info("OR_RESUP_RES", "Возобновите производство или исследования, чтобы закупать сырьё.");
		}
		else if (bunker.Supplies >= 100)
		{
			Info("OR_MIS_NA_B", "Сырьё сейчас не нужно.");
		}
		else if (SupplyOnWay())
		{
			Info("OR_MIS_NA_C", "Партия сырья уже в пути.");
		}
		else if (state.Bank < num)
		{
			Info("OR_BS_PAY_NM", "Не хватает денег на сырьё.");
		}
		else
		{
			supplyQuote = num;
			Ask(AskBuy, "OR_BUY_SUP", "Купить сырьё за $~1~?", num);
		}
	}

	private void AskUpgradeOverlay(int which)
	{
		int num = which switch
		{
			1 => bunker.Staff,
			0 => bunker.EquipmentLevel,
			_ => bunker.SecurityLevel,
		};
		long num2 = which switch
		{
			1 => BunkerCatalog.StaffPrice,
			0 => BunkerCatalog.EquipmentPrice,
			_ => BunkerCatalog.SecurityPrice,
		};
		state.Bank = Game.Player.Money;
		if (num > 0)
		{
			Info("OR_UPGR_OWN", "Это улучшение уже куплено.");
		}
		else if (state.Bank < num2)
		{
			Info("OR_UPG_NO_MONEY", "Не хватает денег на это улучшение.");
		}
		else
		{
			Ask(which switch
			{
				0 => AskUpgradeEquipment,
				2 => AskUpgradeSecurity,
				_ => AskUpgradeStaff,
			}, "OR_BUY_UPGR", "Купить это улучшение за $" + num2.ToString("N0") + "?");
		}
	}

	private void AskFastTrackOverlay()
	{
		int num = BunkerCore.ResearchPercent(state, bunker);
		int num2 = BunkerCore.Assignment(state, bunker);
		long num3 = BunkerCore.FastTrackPrice(num);
		state.Bank = Game.Player.Money;
		if (num == 0)
		{
			if (num2 == 0)
			{
				Info("UA_FTR_FAIL_NR1", "Нет активных проектов: назначьте персонал на исследования.");
			}
			else if (bunker.Supplies == 0)
			{
				Info("UA_FTR_FAIL_NR2", "Нет активных проектов: нужно сырьё.");
			}
			else
			{
				Info("UA_FTR_FAIL_NR", "Нет активных проектов для ускорения.");
			}
		}
		else if (num >= 100)
		{
			Info("UA_FTR_FAIL_FUL", "Текущий проект уже завершён.");
		}
		else if (BunkerCore.AllUnlocked(state) || BunkerCore.CurrentProject(state, bunker, rng) < 0)
		{
			Info("UA_FTR_FAIL_NR", "Нет активных проектов для ускорения.");
		}
		else if (state.Bank < num3)
		{
			Info("UA_FTR_FAIL_NM", "Не хватает денег на ускорение исследования.");
		}
		else
		{
			fastTrackQuote = num3;
			Ask(AskFastTrack, "UA_FTR_CONF", "Заплатить $~1~ за ускорение текущего исследования?", num3);
		}
	}

	private void Confirm()
	{
		int num = ask;
		GssiLog.Write("bunker: confirm overlay " + num);
		state.Bank = Game.Player.Money;
		switch (num)
		{
		case AskSell:
			Sound("Click_Special");
			HideOverlay();
			try
			{
				if (startSale != null && startSale(sellLosSantos))
				{
					GssiLog.Write("bunker: sale started, " + (sellLosSantos ? "Los Santos" : "Blaine County"));
					Close();
					return;
				}
			}
			catch (Exception ex)
			{
				GssiLog.Write("bunker: sale start failed: " + ex.Message);
			}
			Info("BKR_TF_R6", "Не удалось начать задание.");
			return;
		case AskSteal:
			Sound("Click_Special");
			HideOverlay();
			try
			{
				if (startSteal != null && startSteal())
				{
					GssiLog.Write("bunker: steal supplies started");
					Close();
					return;
				}
			}
			catch (Exception ex2)
			{
				GssiLog.Write("bunker: steal start failed: " + ex2.Message);
			}
			Info("BKR_TF_R6", "Не удалось начать задание.");
			return;
		case AskSellLarge:
			HideOverlay();
			Ask(AskSell, "UA_SELL_GD", "Продать весь запас оружия?");
			return;
		case AskShutdown:
			Sound("Business_Shutdown");
			HideOverlay();
			try
			{
				BunkerCore.Shutdown(state, bunker, save);
				GssiLog.Write("bunker: business shut down");
			}
			catch (Exception ex3)
			{
				GssiLog.Write("bunker: shutdown failed: " + ex3.Message);
			}
			Fill(full: false);
			Show(1);
			return;
		case AskRestart:
			Sound("Business_Restart");
			HideOverlay();
			try
			{
				BunkerCore.Restart(state, bunker, save);
				GssiLog.Write("bunker: business restarted");
			}
			catch (Exception ex4)
			{
				GssiLog.Write("bunker: restart failed: " + ex4.Message);
			}
			Fill(full: false);
			return;
		case AskBuy:
		{
			Sound("Click_Special");
			HideOverlay();
			bool flag = false;
			try
			{
				flag = McSupplies.TryOrder(state, bunker, supplyQuote, save);
			}
			catch (Exception ex5)
			{
				GssiLog.Write("bunker: supply order failed: " + ex5.Message);
			}
			SyncMoney();
			if (flag)
			{
				GssiLog.Write("bunker: supplies bought for $" + supplyQuote);
				Info("OR_RSP_PAID", "Сырьё уже едет в бункер.", fail: true);
				Help((bunker.Supplies <= 0) ? "UA_PSUP_OTW0" : "UA_PSUP_OTW1", 8000);
			}
			else
			{
				Info("UA_PSUP_FAIL", "Сейчас нельзя купить сырьё.");
			}
			Fill(full: false);
			return;
		}
		case AskStaffManu:
		case AskStaffResearch:
		case AskStaffBoth:
		{
			Sound("Click_Special");
			HideOverlay();
			int num2 = num - AskStaffManu;
			try
			{
				BunkerCore.SaveAssignment(state, bunker, num2, save);
				GssiLog.Write("bunker: staff assigned " + new string[3] { "manufacturing", "research", "both" }[num2]);

				UpgradeBought?.Invoke();
			}
			catch (Exception ex6)
			{
				GssiLog.Write("bunker: staff save failed: " + ex6.Message);
			}
			Fill(full: false);
			return;
		}
		case AskUpgradeStaff:
		case AskUpgradeSecurity:
		case AskUpgradeEquipment:
		{
			int num3 = num switch
			{
				AskUpgradeEquipment => 0,
				AskUpgradeStaff => 1,
				_ => 2,
			};
			HideOverlay();
			bool flag2 = false;
			try
			{
				flag2 = BunkerCore.TryUpgrade(state, bunker, num3, save);
			}
			catch (Exception ex7)
			{
				GssiLog.Write("bunker: upgrade failed: " + ex7.Message);
			}
			SyncMoney();
			if (flag2)
			{
				Sound("Click_Special");
				GssiLog.Write("bunker: upgrade bought " + new string[3] { "equipment", "staff", "security" }[num3]);
				UpgradeBought?.Invoke();
			}
			else
			{
				Info("OR_UPG_NO_MONEY", "Не хватает денег на это улучшение.");
			}
			Fill(full: false);
			return;
		}
		case AskFastTrack:
		{
			HideOverlay();
			if (state.Bank < fastTrackQuote)
			{
				Info("UA_FTR_FAIL_NM", "Не хватает денег на ускорение исследования.");
				return;
			}
			Sound("Click_Special");
			bool flag3 = false;
			int project = -1;
			try
			{
				flag3 = BunkerCore.TryFastTrack(state, bunker, rng, out project, save);
			}
			catch (Exception ex8)
			{
				GssiLog.Write("bunker: fast-track failed: " + ex8.Message);
			}
			SyncMoney();
			if (!flag3 || project < 0)
			{
				Info("UA_TRANS_FAIL", "Сейчас нельзя ускорить исследование.");
				return;
			}
			GssiLog.Write("bunker: fast-track paid $" + fastTrackQuote + ", project " + project);
			fastTrackProject = project;
			fastTrackWaiting = true;
			retDeactivated = -1;
			SetButtonStates();
			movie.CallFunction("ACTIVATE_FAST_TRACK");
			SetStats();
			SetResearch();
			return;
		}
		}

		Sound("Click_Link");
		HideOverlay();
	}

	internal Action UpgradeBought;

	private void SyncMoney()
	{
		Game.Player.Money = (int)Math.Min(2147483647L, Math.Max(0L, state.Bank));
	}

	internal void Close(bool animate = true)
	{
		Close(animate, sound: true);
	}

	private void Close(bool animate, bool sound)
	{
		LaptopExtras.Clear();
		if (movie != null)
		{
			if (sound)
			{
				Sound("Exit");
			}
			movie.Dispose();
			if (Function.Call<bool>(Hash.IS_AUDIO_SCENE_ACTIVE, "GTAO_Computer_Screen_Active_Scene"))
			{
				Function.Call(Hash.STOP_AUDIO_SCENE, "GTAO_Computer_Screen_Active_Scene");
			}
			GssiLog.Write("bunker: computer closed");
		}
		movie = null;
		ask = AskNone;
		overlay = false;
		retSel = -1;
		retScreen = -1;
		retDeactivated = -1;
		fastTrackWaiting = false;
		fastTrackProject = -1;
		screen = -1;
		Action action = onClose;
		onClose = null;
		if (animate)
		{
			action?.Invoke();
		}
	}
}
