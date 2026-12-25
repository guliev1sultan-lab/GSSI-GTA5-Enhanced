using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal sealed class ClubhouseLife
{
	private const int ContractRole = 911;

	internal const string GunLockerKey = "clubhouse.gunlocker";

	internal const int BarPerDay = 5000;

	internal const int BarCap = 100000;

	internal const string BikeShopKey = "clubhouse.bikeshop";

	private static readonly Vector3[] BartenderAt = new Vector3[2]
	{
		new Vector3(1120.9756f, -3144.7769f, -38.225f),
		new Vector3(998.624f, -3170.376f, -35.2273f)
	};

	private static readonly float[] BartenderHeading = new float[2] { -90f, 0f };

	private static readonly Vector3[] DrinkStand = new Vector3[2]
	{
		new Vector3(1122.9402f, -3144.7898f, -38.0628f),
		new Vector3(998.6367f, -3168.4119f, -35.0725f)
	};

	private static readonly float[] DrinkHeading = new float[2] { 88.58f, 181.42f };

	private static readonly Vector3[] LockerA = new Vector3[2]
	{
		new Vector3(1125.1609f, -3160.9219f, -38.0627f),
		new Vector3(1016.5751f, -3150.2986f, -39.8931f)
	};

	private static readonly Vector3[] LockerB = new Vector3[2]
	{
		new Vector3(1124.0565f, -3160.9219f, -36.0627f),
		new Vector3(1015.1532f, -3150.2986f, -37.8931f)
	};

	private static readonly Vector3[] BarEarnings = new Vector3[2]
	{
		new Vector3(1114.302f, -3161.76f, -36.85f),
		new Vector3(1011.026f, -3168.869f, -38.9875f)
	};

	private static readonly string[] Stations = new string[4] { "HIDDEN_RADIO_BIKER_CLASSIC_ROCK", "HIDDEN_RADIO_BIKER_HIP_HOP", "HIDDEN_RADIO_BIKER_MODERN_ROCK", "HIDDEN_RADIO_BIKER_PUNK" };

	private static readonly string[] StationNames = new string[4] { "Classic Rock", "Hip Hop", "Modern Rock", "Punk" };

	private static readonly string[][] Emitters = new string[2][]
	{
		new string[3] { "SE_bkr_biker_dlc_int_01_BAR", "SE_bkr_biker_dlc_int_01_GRG", "SE_bkr_biker_dlc_int_01_REC" },
		new string[2] { "SE_bkr_biker_dlc_int_02_REC", "SE_bkr_biker_dlc_int_02_GRG" }
	};

	private readonly NativeMenu jukebox = new NativeMenu("", "JUKEBOX");

	private int playing = -1;

	private int jukeboxCheckAt;

	private bool nearJukebox;

	private readonly ObjectPool pool;

	private readonly GunLocker locker;

	private LockerShelf shelf;

	private int shelfAt;

	private readonly Random rng = new Random();

	private readonly List<Ped> patrons = new List<Ped>();

	private Ped bartender;

	private int layout = -1;

	private int drinks;

	private int drunkUntil;

	private int lastDrinkAt;

	private int busyUntil;

	private Vector3 board;

	private bool boardKnown;

	private int barSpeechAt;

	private bool barGreeted;

	private bool atBar;

	private bool passedOut;

	internal Action<PlayerState, Action> OpenContracts;

	internal Action<Vehicle> OpenBikeShop;

	private readonly List<Prop> patronProps = new List<Prop>();

	private readonly BoardroomSeats boardroom = new BoardroomSeats();

	private readonly PropertyTv tv = new PropertyTv();

	private bool tvPending;

	private bool pendingScreens;

	private readonly ClubhouseScreens screens = new ClubhouseScreens();

	private readonly LoungeSeats lounge = new LoungeSeats();

	private readonly InteriorLife life = new InteriorLife();

	private Prop barBag;

	private static readonly float[] BarBagYaw = new float[2] { -97.75f, -83.75f };

	internal bool MenuVisible => locker.Visible || jukebox.Visible;

	internal ClubhouseLife(ObjectPool pool)
	{
		this.pool = pool;
		locker = new GunLocker(pool);
		pool.Add(jukebox);
	}

	private void BarSay(string context)
	{
		if (!(bartender == null) && bartender.Exists() && !bartender.IsDead && Game.GameTime >= barSpeechAt)
		{
			Function.Call(Hash.PLAY_PED_AMBIENT_SPEECH_NATIVE, bartender.Handle, context, "SPEECH_PARAMS_FORCE", 0);
			barSpeechAt = Game.GameTime + 4000;
			GssiLog.Write("clubhouse: bartender " + context);
		}
	}

	private void SetJukebox(int station)
	{
		playing = station;
		if (layout < 0)
		{
			return;
		}
		if (bartender != null && bartender.Exists() && Game.Player.Character.Position.DistanceTo(bartender.Position) < 20f)
		{
			BarSay("BIKERBAR_JUKE");
		}
		string[] array = Emitters[layout];
		foreach (string text in array)
		{
			if (station >= 0)
			{
				Function.Call(Hash.SET_EMITTER_RADIO_STATION, text, Stations[station]);
			}
			Function.Call(Hash.SET_STATIC_EMITTER_ENABLED, text, station >= 0);
		}
	}

	private void OpenJukebox()
	{
		jukebox.Clear();
		jukebox.Name = T("JBOX_MENU_T", "JUKEBOX");
		for (int j = 0; j < Stations.Length; j++)
		{
			int i = j;
			string title = T("JBOX_PLIST_" + j, StationNames[j]);
			NativeItem nativeItem = new NativeItem(title, (j == playing) ? T("JBOX_PLIST_PLY", "Сейчас играет.") : T("JBOX_CONF_PUR", "Запустить выбранный плейлист."));
			nativeItem.AltTitle = "$1";
			nativeItem.Activated += delegate
			{
				if (Game.Player.Money < 1)
				{
					Notification.PostTicker(T("JBOX_NO_MONEY", "Для музыкального автомата нужен $1 наличными."), isImportant: true);
				}
				else
				{
					Game.Player.Money--;
					Ped character = Game.Player.Character;
					Function.Call(Hash.REQUEST_ANIM_DICT, "anim@amb@clubhouse@jukebox@");
					SetJukebox(i);
					jukebox.Visible = false;
				}
			};
			jukebox.Add(nativeItem);
		}
		NativeItem nativeItem2 = new NativeItem(T("JBOX_M_OFF", "Выключить"), T("JBOX_TOFF", "Выключить музыкальный автомат."));
		nativeItem2.Activated += delegate
		{
			SetJukebox(-1);
			jukebox.Visible = false;
		};
		jukebox.Add(nativeItem2);
		jukebox.Visible = true;
	}

	private static string T(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private static Ped Actor(string model, Vector3 at, float heading, string dict, string clip)
	{
		Model model2 = new Model(model);
		if (!model2.IsInCdImage || !model2.Request(3000))
		{
			return null;
		}
		Ped ped = World.CreatePed(model2, at, heading);
		model2.MarkAsNoLongerNeeded();
		if (ped == null)
		{
			return null;
		}
		ped.PositionNoOffset = at;
		ped.Heading = heading;
		ped.IsPersistent = true;
		ped.IsInvincible = true;
		ped.BlockPermanentEvents = true;
		ped.IsPositionFrozen = true;
		Function.Call(Hash.REQUEST_ANIM_DICT, dict);
		int num = Game.GameTime + 2000;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict) && Game.GameTime < num)
		{
			Script.Yield();
		}
		Function.Call(Hash.TASK_PLAY_ANIM, ped.Handle, dict, clip, 8f, -8f, -1, 1, 0f, false, false, false);
		return ped;
	}

	internal static string PatronPropModel(int activity)
	{
		switch (activity)
		{
		case 417:
		case 420:
			return "prop_cs_ciggy_01";
		case 414:
		case 418:
			return "ex_p_ex_tumbler_01_s";
		case 413:
		case 415:
		case 416:
			return "prop_cs_beer_bot_01";
		case 419:
		case 421:
			return "prop_amb_phone";
		case 411:
		case 412:
			return "prop_bar_stool_01";
		default:
			return null;
		}
	}

	private void PatronProp(Ped p, int activity)
	{
		string text = PatronPropModel(activity);
		if (text == null)
		{
			return;
		}
		Model model = new Model(text);
		if (!model.IsInCdImage || !model.Request(2000))
		{
			return;
		}
		Prop prop;
		if (activity == 411 || activity == 412)
		{
			Vector3 vector = ((activity == 411) ? new Vector3(1122.76f, -3143.686f, -38.063f) : new Vector3(999.901f, -3169.038f, -35.088f));
			prop = World.CreateProp(model, vector, dynamic: false, placeOnGround: false);
			if (prop != null)
			{
				prop.PositionNoOffset = vector;
				prop.Rotation = new Vector3(0f, 0f, 90f);
				prop.IsPositionFrozen = true;
			}
		}
		else
		{
			prop = World.CreateProp(model, p.Position, dynamic: false, placeOnGround: false);
			if (prop != null)
			{
				float num = ((text == "ex_p_ex_tumbler_01_s") ? 0.035f : 0f);
				Function.Call(Hash.ATTACH_ENTITY_TO_ENTITY, prop.Handle, p.Handle, Function.Call<int>(Hash.GET_PED_BONE_INDEX, p.Handle, 28422), 0f, 0f, num, 0f, 0f, 0f, false, false, false, false, 2, true, 0);
			}
		}
		model.MarkAsNoLongerNeeded();
		if (prop != null)
		{
			patronProps.Add(prop);
		}
	}

	internal void Enter(int interior)
	{
		Leave();
		layout = interior;
		BusinessKit.PurgeModelNear("MP_F_CHBar_01", BartenderAt[layout], 40f);
		bartender = Actor("MP_F_CHBar_01", BartenderAt[layout], BartenderHeading[layout], "anim@amb@clubhouse@bar@bartender@", "base_bartender");
		ClubPed[] array = ClubhousePedData.Sets[layout][rng.Next(ClubhousePedData.Sets[layout].Length)];
		ClubPed[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			ClubPed clubPed = array2[i];
			if (ClubhousePedData.Anim(clubPed.Activity, out var dict, out var clip))
			{
				Ped ped = Actor(clubPed.Female ? "A_F_M_GenBiker_01" : "A_M_M_GenBiker_01", clubPed.Position, clubPed.Heading, dict, clip);
				if (ped != null)
				{
					PatronProp(ped, clubPed.Activity);
				}
				if (ped != null)
				{
					patrons.Add(ped);
				}
			}
		}
		OutputArgument outputArgument = new OutputArgument();
		OutputArgument outputArgument2 = new OutputArgument();
		boardKnown = Function.Call<bool>(Hash.GET_BASE_ELEMENT_LOCATION_FROM_METADATA_BLOCK, outputArgument, outputArgument2, 911, 7 + layout);
		board = (boardKnown ? outputArgument.GetResult<Vector3>() : Vector3.Zero);
		if (float.IsNaN(board.X) || board == Vector3.Zero)
		{
			boardKnown = false;
		}
		List<Vector3> list = new List<Vector3>();
		List<float> list2 = new List<float>();
		for (int j = 0; j < BoardroomSeats.Count(office: false); j++)
		{
			OutputArgument outputArgument3 = new OutputArgument();
			OutputArgument outputArgument4 = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_BASE_ELEMENT_LOCATION_FROM_METADATA_BLOCK, outputArgument3, outputArgument4, 678 + j, 7 + layout))
			{
				Vector3 result = outputArgument3.GetResult<Vector3>();
				if (!float.IsNaN(result.X) && !(result == Vector3.Zero))
				{
					list.Add(result);
					list2.Add(outputArgument4.GetResult<Vector3>().Z);
				}
			}
		}
		boardroom.Place(isOffice: false, list, list2);
		tvPending = true;
		pendingScreens = true;
		Model model = new Model("bkr_prop_duffel_bag_01a");
		if (model.IsInCdImage && model.Request(2000))
		{
			barBag = World.CreateProp(model, BarEarnings[layout], dynamic: false, placeOnGround: false);
			model.MarkAsNoLongerNeeded();
			if (barBag != null)
			{
				barBag.PositionNoOffset = BarEarnings[layout];
				barBag.Rotation = new Vector3(0f, 0f, BarBagYaw[layout]);
				barBag.IsPositionFrozen = true;
				barBag.IsVisible = false;
			}
		}
		if (layout == 0)
		{
			lounge.PlaceTable(clubhouse: true, new Vector3(1110.5989f, -3154.0771f, -34.9342f), 0f, LoungeSeatData.Clubhouse[0], new Vector3(-2.99f, -32.82f, 3.847f), 3);
		}
		else
		{
			lounge.PlaceTable(clubhouse: true, new Vector3(1005.806f, -3157.6702f, -36.0897f), -54f, LoungeSeatData.Clubhouse[1], new Vector3(-3.802f, 1.493f, 0f), 4);
		}
		if (list.Count >= 2)
		{
			InteriorLifeSpots.StartClubhouse(life, list, list2, lounge);
		}
		GssiLog.Write("clubhouse life: interior " + layout + " bartender " + (bartender != null) + " patrons " + patrons.Count + " board " + (boardKnown ? board.ToString() : "none"));
	}

	internal void Leave()
	{
		life.Stop();
		boardroom.Remove();
		tv.Stop();
		screens.Leave();
		lounge.Remove();
		if (barBag != null && barBag.Exists())
		{
			barBag.Delete();
		}
		barBag = null;
		if (bartender != null && bartender.Exists())
		{
			barSpeechAt = 0;
			BarSay("BIKERBAR_FAREWELL");
			bartender.Delete();
		}
		bartender = null;
		barGreeted = false;
		atBar = false;
		foreach (Ped patron in patrons)
		{
			if (patron != null && patron.Exists())
			{
				patron.Delete();
			}
		}
		foreach (Prop patronProp in patronProps)
		{
			if (patronProp != null && patronProp.Exists())
			{
				patronProp.Delete();
			}
		}
		patronProps.Clear();
		patrons.Clear();
		locker.Close();
		if (shelf != null)
		{
			shelf.Remove();
		}
		shelf = null;
		jukebox.Visible = false;
		if (playing >= 0)
		{
			SetJukebox(-1);
		}
		nearJukebox = false;
		layout = -1;
	}

	private static bool InArea(Vector3 p, Vector3 a, Vector3 b, float width)
	{
		Vector3 position = (a + b) * 0.5f;
		float val = a.DistanceTo2D(b) * 0.5f + width * 0.5f;
		return p.DistanceTo2D(position) < Math.Max(val, width * 0.5f) && p.Z > Math.Min(a.Z, b.Z) - 0.5f && p.Z < Math.Max(a.Z, b.Z) + 0.5f;
	}

	internal bool Tick(PlayerState state, Action save, bool menuOpen)
	{
		TickDrunk();
		if (layout < 0)
		{
			return false;
		}
		if (!pendingScreens)
		{
			screens.SyncLook(state);
		}
		screens.Draw();
		Ped character = Game.Player.Character;
		life.Tick(character);
		if (locker.Visible || jukebox.Visible)
		{
			Game.DisableControlThisFrame(Control.Attack);
			return true;
		}
		if (pendingScreens)
		{
			pendingScreens = false;
			state.Data.TryGetValue("clubhouse.contracts.done", out var value);
			int.TryParse(value, out var result);
			state.Data.TryGetValue("clubhouse.contracts.earned", out var value2);
			long.TryParse(value2, out var result2);
			screens.Enter(layout, ClubhouseContracts.Offered(), result, result2);
			screens.SetName(ClubhouseScreens.ClubName(state));
			screens.SetLook(state);
			if (state.Data.ContainsKey("clubhouse.namepending"))
			{
				string userInput = Game.GetUserInput(WindowTitle.EnterMessage20, ClubhouseScreens.ClubName(state), 15);
				if (!string.IsNullOrWhiteSpace(userInput))
				{
					state.Data["clubhouse.name"] = userInput.Trim();
					state.Data.Remove("clubhouse.namepending");
					save();
					screens.SetName(userInput.Trim());
				}
			}
		}
		if (tvPending)
		{
			tvPending = false;
			string text = ((layout == 0) ? "prop_tv_flat_michael" : "prop_tv_flat_02");
			tv.Start(ClubhouseCatalog.InteriorProbes[layout], 40f, text, text, "tvscreen", state, save, "clubhouse.tv");
		}
		if (lounge.OnTvSeat)
		{
			tv.Tick(character, menuOpen, remoteControl: true);
		}
		else if (tv.Tick(character, menuOpen || boardroom.Seated || lounge.Seated || Game.GameTime < busyUntil))
		{
			return true;
		}
		if (Game.GameTime < busyUntil)
		{
			return true;
		}
		if (boardroom.Tick(character, menuOpen))
		{
			return true;
		}
		if (lounge.Tick(character, menuOpen))
		{
			return true;
		}
		if (menuOpen)
		{
			return false;
		}
		if (character.IsInVehicle())
		{
			Vehicle currentVehicle = character.CurrentVehicle;
			if (currentVehicle == null || !currentVehicle.Model.IsBike || currentVehicle.Driver != character || currentVehicle.Speed > 1f || OpenBikeShop == null)
			{
				return false;
			}
			if (state.Data.ContainsKey("clubhouse.bikeshop"))
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Мастерская мотоциклов");
				if (Game.IsControlJustPressed(Control.Context))
				{
					OpenBikeShop(currentVehicle);
					return true;
				}
			}
			else
			{
				GssiHint.Frame("Мастерская мотоциклов не куплена.~n~~INPUT_CONTEXT~ Купить за $" + 530000.ToString("N0"));
				if (Game.IsControlJustPressed(Control.Context))
				{
					if (Game.Player.Money < 530000)
					{
						Notification.PostTicker("~r~Не хватает денег.", isImportant: true);
						return false;
					}
					int money = Game.Player.Money;
					Game.Player.Money = money - 530000;
					state.Data["clubhouse.bikeshop"] = "1";
					try
					{
						save();
					}
					catch (Exception ex)
					{
						Game.Player.Money = money;
						state.Data.Remove("clubhouse.bikeshop");
						GssiLog.Write("clubhouse bike shop save: " + ex.Message);
						return false;
					}
					Notification.PostTicker("Мастерская мотоциклов клубхауса куплена.", isImportant: true);
					barSpeechAt = 0;
					BarSay("BIKERBAR_MODSHOP");
				}
			}
			return false;
		}
		AccrueBar(state);
		if (Game.GameTime > jukeboxCheckAt)
		{
			jukeboxCheckAt = Game.GameTime + 700;
			Vector3 position = character.Position;
			nearJukebox = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, position.X, position.Y, position.Z, 2f, Game.GenerateHash("bkr_prop_clubhouse_jukebox_01a"), false, false, false) != 0;
		}
		if (nearJukebox)
		{
			GssiHint.Frame(T("JBOX_INTERACT", "Нажмите ~INPUT_CONTEXT~, чтобы включить музыкальный автомат."));
			if (Game.IsControlJustPressed(Control.Context))
			{
				OpenJukebox();
				return true;
			}
			return false;
		}
		if (bartender != null && bartender.Exists())
		{
			float num = character.Position.DistanceTo(bartender.Position);
			if (!barGreeted && num < 6f)
			{
				barGreeted = true;
				BarSay("BIKERBAR_PRES_GREET");
			}
			if (atBar && character.Position.DistanceTo(DrinkStand[layout]) > 3f)
			{
				atBar = false;
				BarSay("BIKERBAR_GENBYE");
			}
		}
		if (character.Position.DistanceTo(DrinkStand[layout]) < 1.3f)
		{
			if (!atBar)
			{
				atBar = true;
				BarSay(passedOut ? "BIKERBAR_PASSOUT_RETURN" : "BIKERBAR_OFFERDRINK");
				passedOut = false;
			}
			if (drinks < 10)
			{
				GssiHint.Frame(T("CLU_BAR_PROMPT", "Нажмите ~INPUT_CONTEXT~, чтобы заказать выпивку."));
				if (Game.IsControlJustPressed(Control.Context))
				{
					Drink(character);
					return true;
				}
			}
			return false;
		}
		int num2 = BarMoney(state);
		if (num2 > 0 && character.Position.DistanceTo(BarEarnings[layout]) < 1.2f)
		{
			GssiHint.Frame(T("BBR_COLLECT", "Нажмите ~INPUT_CONTEXT~, чтобы забрать выручку бара.") + " $" + num2.ToString("N0"));
			if (Game.IsControlJustPressed(Control.Context))
			{
				int money = Game.Player.Money;
				GssiLedger.Income("mc_clubhouse", num2, "Выручка бара клубхауса");
				state.Data["clubhouse.bar.money"] = "0";
				try
				{
					save();
				}
				catch (Exception ex)
				{
					Game.Player.Money = money;
					state.Data["clubhouse.bar.money"] = num2.ToString();
					GssiLog.Write("clubhouse bar save: " + ex.Message);
					return false;
				}
				Notification.PostTicker(T("BBR_COLLECT_S", "Выручка бара получена: $~1~").Replace("~1~", num2.ToString("N0")), isImportant: true);
			}
			return false;
		}
		if (barBag != null && barBag.Exists() && barBag.IsVisible != num2 > 0)
		{
			barBag.IsVisible = num2 > 0;
		}
		if (state.Data.ContainsKey("clubhouse.gunlocker") && Game.GameTime - shelfAt > 1000)
		{
			shelfAt = Game.GameTime;
			if (shelf == null)
			{
				shelf = LockerShelf.Clubhouse(layout);
			}
			shelf.Update(GunLocker.Shelf(state, character));
		}
		if (InArea(character.Position, LockerA[layout], LockerB[layout], 2f))
		{
			if (state.Data.ContainsKey("clubhouse.gunlocker"))
			{
				GssiHint.Frame(T("OF_VAULT_MENU", "Нажмите ~INPUT_CONTEXT~, чтобы настроить набор оружия."));
				if (Game.IsControlJustPressed(Control.Context) && !character.IsRunning)
				{
					character.Task.AchieveHeading((layout == 0) ? 276.097f : 178.3187f);
					locker.Open(state, save);
				}
			}
			else
			{
				GssiHint.Frame(T("CH_GUN_DIS", "Оружейный шкаф покупается как дополнение клубхауса.") + "~n~~INPUT_CONTEXT~ Купить за $" + 320000.ToString("N0"));
				if (Game.IsControlJustPressed(Control.Context))
				{
					if (Game.Player.Money < 320000)
					{
						Notification.PostTicker("~r~Не хватает денег.", isImportant: true);
						return false;
					}
					int money = Game.Player.Money;
					Game.Player.Money = money - 320000;
					state.Data["clubhouse.gunlocker"] = "1";
					try
					{
						save();
					}
					catch (Exception ex)
					{
						Game.Player.Money = money;
						state.Data.Remove("clubhouse.gunlocker");
						GssiLog.Write("clubhouse locker save: " + ex.Message);
						return false;
					}
					Notification.PostTicker("Оружейный шкаф клубхауса куплен.", isImportant: true);
					barSpeechAt = 0;
					BarSay("BIKERBAR_LOCKER");
				}
			}
			return false;
		}
		if (boardKnown && OpenContracts != null && character.Position.DistanceTo(board) < 2f)
		{
			GssiHint.Frame(T("CHM_INIT", "Нажмите ~INPUT_CONTEXT~, чтобы открыть контракты клубхауса."));
			if (Game.IsControlJustPressed(Control.Context) && OpenContracts != null)
			{
				OpenContracts(state, save);
				return true;
			}
		}
		return false;
	}

	private void Drink(Ped me)
	{
		string[] array = new string[4] { "one", "two", "three", "four" };
		string text = array[Math.Min(3, drinks)];
		string text2 = "anim@amb@clubhouse@bar@drink@" + text;
		Function.Call(Hash.REQUEST_ANIM_DICT, text2);
		int num = Game.GameTime + 2000;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, text2) && Game.GameTime < num)
		{
			Script.Yield();
		}
		me.PositionNoOffset = DrinkStand[layout];
		me.Heading = DrinkHeading[layout];
		Function.Call(Hash.TASK_PLAY_ANIM, me.Handle, text2, text + "_player", 8f, -8f, -1, 0, 0f, false, false, false);
		if (bartender != null && bartender.Exists())
		{
			Function.Call(Hash.TASK_PLAY_ANIM, bartender.Handle, text2, text + "_bartender", 8f, -8f, -1, 0, 0f, false, false, false);
			Function.Call(Hash.TASK_PLAY_ANIM, bartender.Handle, "anim@amb@clubhouse@bar@bartender@", "base_bartender", 4f, -4f, -1, 1, 0f, false, false, false);
		}
		float val = Function.Call<float>(Hash.GET_ANIM_DURATION, text2, text + "_player");
		busyUntil = Game.GameTime + (int)(Math.Max(3f, Math.Min(20f, val)) * 1000f);
		barSpeechAt = 0;
		BarSay((drinks < 3) ? "BIKERBAR_POURDRINK" : "BIKERBAR_DRINKLOTS");
		drinks++;
		lastDrinkAt = Game.GameTime;
		if (drinks >= 9)
		{
			passedOut = true;
			barSpeechAt = 0;
			BarSay("BIKERBAR_PASSOUT");
		}
		int gameTime = Game.GameTime;
		drunkUntil = ((drunkUntil > gameTime) ? drunkUntil : gameTime) + 60000;
		GssiLog.Write("clubhouse: drink " + drinks);
	}

	private void TickDrunk()
	{
		if (drunkUntil == 0)
		{
			return;
		}
		Ped character = Game.Player.Character;
		if (Game.GameTime > drunkUntil || character.IsDead)
		{
			drunkUntil = 0;
			drinks = 0;
			Function.Call(Hash.CLEAR_TIMECYCLE_MODIFIER);
			Function.Call(Hash.STOP_GAMEPLAY_CAM_SHAKING, true);
			Function.Call(Hash.RESET_PED_MOVEMENT_CLIPSET, character.Handle, 1f);
			Function.Call(Hash.SET_PED_IS_DRUNK, character.Handle, false);
		}
		else
		{
			if (Game.GameTime < busyUntil)
			{
				return;
			}
			if (!Function.Call<bool>(Hash.IS_GAMEPLAY_CAM_SHAKING))
			{
				Function.Call(Hash.SHAKE_GAMEPLAY_CAM, "DRUNK_SHAKE", (drinks <= 0) ? 0.1f : Math.Min(1f, (float)drinks / 10f));
			}
			if (drinks >= 2)
			{
				Function.Call(Hash.SET_TIMECYCLE_MODIFIER, "DRUNK");
				Function.Call(Hash.SET_TIMECYCLE_MODIFIER_STRENGTH, 0.25f);
			}
			if (drinks >= 3)
			{
				Function.Call(Hash.REQUEST_ANIM_SET, "move_m@drunk@verydrunk");
				if (Function.Call<bool>(Hash.HAS_ANIM_SET_LOADED, "move_m@drunk@verydrunk"))
				{
					Function.Call(Hash.SET_PED_MOVEMENT_CLIPSET, character.Handle, "move_m@drunk@verydrunk", 1f);
				}
				Function.Call(Hash.SET_PED_IS_DRUNK, character.Handle, true);
			}
		}
	}

	internal static int BarMoney(PlayerState s)
	{
		string value;
		int result;
		return (s.Data.TryGetValue("clubhouse.bar.money", out value) && int.TryParse(value, out result)) ? result : 0;
	}

	internal static bool AddBarDay(PlayerState s, int day)
	{
		string value;
		int result;
		bool flag = ((s.Data.TryGetValue("clubhouse.bar.day", out value) && int.TryParse(value, out result)) ? true : false);
		int.TryParse(value, out result);
		if (flag && result == day)
		{
			return false;
		}
		s.Data["clubhouse.bar.day"] = day.ToString();
		if (!flag)
		{
			return false;
		}
		s.Data["clubhouse.bar.money"] = Math.Min(100000, BarMoney(s) + 5000).ToString();
		return true;
	}

	private void AccrueBar(PlayerState state)
	{
		int day = Function.Call<int>(Hash.GET_CLOCK_DAY_OF_MONTH) + 31 * Function.Call<int>(Hash.GET_CLOCK_MONTH);
		if (AddBarDay(state, day) && BarMoney(state) >= 100000)
		{
			Notification.PostTicker(T("BBR_ADD_FULL_I", "Касса бара заполнена. Заберите выручку, иначе новые деньги не добавятся."), isImportant: true);
		}
	}
}
