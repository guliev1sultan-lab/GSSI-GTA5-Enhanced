using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal sealed class NightclubWarehouse
{
	internal const string Ipl = "ba_int_placement_ba_interior_1_dlc_int_02_ba_milo_";

	private static readonly Vector3 Probe = new Vector3(-1505.783f, -3012.587f, -80f);

	private static readonly Vector3 WarehouseLift = new Vector3(-1507.531f, -3015.821f, -80.242f);

	private static readonly Vector3[] ClubLift = new Vector3[2]
	{
		new Vector3(-1618.385f, -2999.431f, -79.149f),
		new Vector3(-1618.543f, -3007.394f, -76.205f)
	};

	private static readonly float[] ClubLiftHeading = new float[2] { 0f, 180f };

	private static readonly int[] Cap = new int[7] { 50, 100, 10, 20, 80, 60, 40 };

	private static readonly int[] FirstSet = new int[7] { -1, -1, 12, 14, 18, 34, 46 };

	private static readonly string[] Sets = BuildSets();

	private static readonly Vector3[] Place = new Vector3[44]
	{
		Vector3.Zero,
		new Vector3(-1516.363f, -3041.814f, -79.623f),
		new Vector3(-1517.4679f, -3039.961f, -79.623f),
		new Vector3(-1518.579f, -3041.852f, -79.623f),
		new Vector3(-1517.129f, -3043.5334f, -80.2421f),
		new Vector3(-1517.4789f, -3036.8816f, -80.2401f),
		new Vector3(-1519.2096f, -3039.7778f, -80.2421f),
		new Vector3(-1518.7489f, -3020.7346f, -80.2421f),
		new Vector3(-1518.7489f, -3020.7346f, -80.2421f),
		new Vector3(-1497.1251f, -3038.8386f, -80.2422f),
		new Vector3(-1497.1251f, -3038.8386f, -80.2422f),
		new Vector3(-1515.3165f, -3030.396f, -80.2422f),
		new Vector3(-1515.3165f, -3030.396f, -80.2422f),
		new Vector3(-1514.9442f, -3020.833f, -80.2421f),
		new Vector3(-1514.9442f, -3020.833f, -80.2421f),
		new Vector3(-1516.1812f, -3029.0034f, -80.2422f),
		new Vector3(-1516.1812f, -3029.0034f, -80.2422f),
		new Vector3(-1515.2167f, -3032.5632f, -80.2422f),
		new Vector3(-1515.2167f, -3032.5632f, -80.2422f),
		new Vector3(-1516.6934f, -3033.6626f, -80.2422f),
		new Vector3(-1516.6934f, -3033.6626f, -80.2422f),
		new Vector3(-1509.2683f, -3009.712f, -80.2423f),
		new Vector3(-1503.485f, -3005.777f, -82.057f),
		new Vector3(-1498.0171f, -3009.0518f, -79.1401f),
		new Vector3(-1503.5605f, -3029.705f, -79.2501f),
		new Vector3(-1498.8647f, -3036.2239f, -80.2421f),
		new Vector3(-1509.594f, -3006.792f, -82.057f),
		new Vector3(-1512.0735f, -3005.4705f, -82.0454f),
		new Vector3(-1510.1929f, -3038.5715f, -80.2421f),
		new Vector3(-1509.9357f, -3034.9338f, -80.2421f),
		new Vector3(-1507.6311f, -3009.575f, -80.2423f),
		new Vector3(-1517.8475f, -2987.482f, -83.2074f),
		new Vector3(-1517.4932f, -3022.0972f, -80.2421f),
		new Vector3(-1513.2957f, -3042.223f, -80.2421f),
		new Vector3(-1503.5476f, -3032.5764f, -80.2422f),
		new Vector3(-1517.188f, -3031.5876f, -80.2422f),
		new Vector3(-1494.1763f, -3012.8518f, -80.2421f),
		new Vector3(-1497.0609f, -3031.7405f, -80.2422f),
		new Vector3(-1511.8085f, -3032.6436f, -80.2422f),
		new Vector3(-1522.2335f, -3010.5923f, -80.2421f),
		new Vector3(-1493.0566f, -3010.6997f, -80.2421f),
		new Vector3(-1497.501f, -2983.89f, -83.2073f),
		new Vector3(-1497.6526f, -3002.5803f, -83.2072f),
		new Vector3(-1516.2433f, -3041.8262f, -79.8101f)
	};

	private static readonly float[] PlaceHeading = new float[44]
	{
		0f, 23.9f, 130f, -106.7643f, -36.5139f, -2.6995f, 135.8379f, 43.877f, 43.877f, -72.4954f,
		-72.4954f, -56.4895f, -56.4895f, -137.4023f, -137.4023f, -41.2414f, -41.2414f, -119.8666f, -119.8666f, -119.268f,
		-119.268f, 0.4353f, 58.3471f, 175.9533f, 111.2822f, -90.6865f, 1.5707f, -60.7882f, -61.5898f, -27.3988f,
		179.9044f, 35.7884f, -24.1179f, 74.3199f, 64.1717f, -2.1935f, 5.5128f, 38.0235f, -65.9367f, -91.0597f,
		88.3466f, -25.0116f, -22.9372f, -120f
	};

	private static readonly int[] PlaceAnim = new int[44]
	{
		0, 13, 13, 13, 1, 2, 3, 2, 1, 2,
		1, 2, 1, 2, 1, 2, 1, 2, 1, 2,
		1, 8, 14, 9, 10, 11, 15, 16, 12, 4,
		4, 5, 6, 7, 4, 18, 18, 6, 4, 4,
		4, 5, 7, 17
	};

	private static readonly int[] Station = new int[7] { 7, 9, 15, 11, 13, 19, 17 };

	private readonly OfficeGarageInterior interior = new OfficeGarageInterior();

	private readonly ObjectPool pool = new ObjectPool();

	private readonly NativeMenu menu = new NativeMenu("NIGHTCLUB");

	private readonly List<Prop> props = new List<Prop>();

	private readonly List<Ped> staff = new List<Ped>();

	private readonly Random rng = new Random();

	private int floor;

	private int nextPrompt;

	internal Func<bool> HasTerrorbyte;

	internal Action DriveTerrorbyte;

	internal Vector3 ExitToStreet;

	private bool returnToClub;

	internal bool Inside => floor > 0;

	internal bool MenuOpen => menu.Visible;

	internal static Vector3 ClubArrival => new Vector3(-1617.8649f, -3007.5452f, -76.2051f);

	internal static Vector3 ProbePoint => Probe;

	internal bool Resume(PlayerState state, BusinessState b, int f)
	{
		if (!interior.Load(Ipl, Probe))
		{
			return false;
		}
		ClearFloor();
		floor = f;
		clubState = state;
		clubHere = b;
		state.Data["club.lastInside"] = b.Id;
		SpawnGoods(state, b);
		SpawnStaff(state, b);
		if (f == 1)
		{
			SpawnDelivery(state, b);
		}
		nextPrompt = Game.GameTime + 1500;
		return true;
	}

	internal NightclubWarehouse()
	{
		pool.Add(menu);
	}

	private static string[] BuildSets()
	{
		List<string> list = new List<string>();
		list.AddRange(new string[2] { "Int02_ba_coke01", "Int02_ba_coke02" });
		for (int i = 1; i <= 4; i++)
		{
			list.Add("Int02_ba_meth0" + i);
		}
		for (int i = 1; i <= 16; i++)
		{
			list.Add("Int02_ba_Weed" + i.ToString("00"));
		}
		for (int i = 1; i <= 12; i++)
		{
			list.Add("Int02_ba_Forged" + i.ToString("00"));
		}
		for (int i = 1; i <= 8; i++)
		{
			list.Add("Int02_ba_Cash0" + i);
		}
		return list.ToArray();
	}

	private static string L(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private static bool StorageOwned(BusinessState b, int f)
	{
		return f == 1 || f <= NightclubCatalog.StorageFloors(b);
	}

	private static bool GarageOwned(BusinessState b, int f)
	{
		return f == 1 || (f <= 4 && f - 1 <= NightclubCatalog.GarageFloors(b));
	}

	private bool FloorOpen(BusinessState b, int f)
	{
		return StorageOwned(b, f) || GarageOwned(b, f) || (f == 5 && Terrorbyte());
	}

	private PlayerState clubState;

	private BusinessState clubHere;

	private readonly Vehicle[] delivery = new Vehicle[3];

	private static readonly Vector3[] DeliverySpots = new Vector3[3]
	{
		new Vector3(-1501.2502f, -2992.3347f, -83.2073f),
		new Vector3(-1507.4998f, -2992.4539f, -83.2073f),
		new Vector3(-1513.7507f, -2994.5303f, -83.2073f)
	};

	internal readonly GarageDriveOut DriveOut = new GarageDriveOut("club garage", new Vector3(-1518f, -2999.3f, -83.2f), new Vector3(-1497f, -3003.5f, -83.2f), "Заехать в гараж клуба");

	internal static readonly GarageDriveOut.Street[] Streets = new GarageDriveOut.Street[10]
	{
		new GarageDriveOut.Street(new Vector3(227.62f, -3136.88f, 4.7903f), 180f, new Vector3(199.905f, -3127.519f, 4.79f), 88.997f, new Vector3(232.07f, -3114.384f, 4.79f), 359.999f),
		new GarageDriveOut.Street(new Vector3(-670.829f, -2392.53f, 12.9431f), 235f, new Vector3(-688.998f, -2390.957f, 12.858f), 138f, new Vector3(-699.6118f, -2392.324f, 12.8917f), 138.798f),
		new GarageDriveOut.Street(new Vector3(-1173.46f, -1173.71f, 4.6236f), 10f, new Vector3(-1187.407f, -1207.538f, 6.453f), 100.2f, new Vector3(-1158.625f, -1196.764f, 2.456f), 100.2f),
		new GarageDriveOut.Street(new Vector3(908.823f, -2097.34f, 29.551f), 180f, new Vector3(903.3087f, -2077.1973f, 29.7024f), 85.3998f, new Vector3(898.352f, -2088.743f, 29.669f), 265.196f),
		new GarageDriveOut.Street(new Vector3(333.38f, -994.532f, 28.2185f), 3.1838f, new Vector3(335.509f, -1006.479f, 28.319f), 179.2f, new Vector3(318.698f, -1037.145f, 28.122f), 89.998f),
		new GarageDriveOut.Street(new Vector3(733.792f, -1291.26f, 25.2845f), 275f, new Vector3(707.072f, -1336.593f, 24.775f), 180.45f, new Vector3(723.171f, -1317.188f, 25.292f), 89.8f),
		new GarageDriveOut.Street(new Vector3(-164.142f, -1292.8f, 30.2921f), 360f, new Vector3(-100.5587f, -1289.3608f, 28.348f), 0f, new Vector3(-178.829f, -1291.164f, 30.296f), 179.599f),
		new GarageDriveOut.Street(new Vector3(-1237.53f, -693.801f, 22.7721f), 120f, new Vector3(-1230.382f, -696.184f, 22.311f), 307.997f, new Vector3(-1186.931f, -732.402f, 19.558f), 307.799f),
		new GarageDriveOut.Street(new Vector3(377.998f, 228.485f, 102.0406f), 68.1481f, new Vector3(389.268f, 215.374f, 102.083f), 159f, new Vector3(380.801f, 211.548f, 101.95f), 159.199f),
		new GarageDriveOut.Street(new Vector3(-21.6571f, 219.415f, 105.712f), 360f, new Vector3(22.98f, 206.855f, 105.63f), 340.198f, new Vector3(-16.406f, 197.79f, 101.154f), 254.397f)
	};

	internal static GarageDriveOut.Street StreetOf(BusinessState b)
	{
		return (b != null && b.Location >= 0 && b.Location < Streets.Length) ? Streets[b.Location] : null;
	}

	internal bool Manages(Vehicle v)
	{
		return v != null && (Array.IndexOf(delivery, v) >= 0 || DriveOut.Manages(v));
	}

	internal Vector3 Entrance;

	internal void TickStreet(Ped me, PlayerState state, BusinessState b, bool menuOpen)
	{
		if (b == null)
		{
			return;
		}
		DriveOut.TickOutside(me, StreetOf(b), b.Id, menuOpen, (Vehicle car, int slot) => DriveIn(state, b, car, slot));
	}

	private bool DriveIn(PlayerState state, BusinessState b, Vehicle car, int slot)
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists() || car == null || !car.Exists() || slot < 0 || slot >= delivery.Length)
		{
			return false;
		}
		GTA.UI.Screen.FadeOut(500);
		Script.Wait(550);
		NightclubCore.SaveDelivery(state, b, slot, car);
		try
		{
			SaveRef?.Invoke();
		}
		catch (Exception ex)
		{
			GssiLog.Write("club drive in save: " + ex.Message);
		}
		car.Velocity = Vector3.Zero;
		me.Task.ClearAllImmediately();
		Vector3 entrance = Entrance;
		bool ok = Enter(state, b, 1, delegate
		{
			if (entrance != Vector3.Zero)
			{
				InteriorMapFix.Resume(entrance);
			}
		}, slot);
		if (!ok)
		{

			if (car.Exists())
			{
				me.SetIntoVehicle(car, VehicleSeat.Driver);
			}
			if (Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT))
			{
				GTA.UI.Screen.FadeIn(500);
			}
		}
		return ok;
	}

	private bool Terrorbyte()
	{

		return HasTerrorbyte != null && HasTerrorbyte() && (clubHere == null || NightclubCore.TerrorbyteHere(clubState, clubHere));
	}

	internal bool TickClub(Ped me, PlayerState state, BusinessState b, Action save, Action leaveClub)
	{
		clubState = state;
		clubHere = b;
		if (menu.Visible)
		{
			pool.Process();
			MenuWheel.Tick(pool);
			return true;
		}
		if (me.IsInVehicle() || Game.GameTime < nextPrompt)
		{
			return false;
		}
		for (int i = 0; i < ClubLift.Length; i++)
		{
			if (!(me.Position.DistanceTo(ClubLift[i]) > 1.3f))
			{
				GssiHint.Frame("~INPUT_CONTEXT~ " + L("HUB_EXIT_F1", "Лифт"));
				if (Game.IsControlJustPressed(Control.Context))
				{
					OpenMenu(state, b, save, 0, leaveClub, i);
				}
				return true;
			}
		}
		return false;
	}

	private void OpenMenu(PlayerState state, BusinessState b, Action save, int current, Action leaveClub, int clubLift)
	{
		menu.Clear();
		menu.BannerText.Text = L("CLUB_TITLE", "NIGHTCLUB");

		if (ExitToStreet != Vector3.Zero)
		{
			NativeItem exit = new NativeItem(L("HUB_EXIT", "Выйти"));
			exit.Activated += delegate
			{
				menu.Visible = false;
				Ped me = Game.Player.Character;
				if (current == 0 && leaveClub != null)
				{
					Ride(me, ClubLift[clubLift], ClubLiftHeading[clubLift]);
					leaveClub();
				}
				else
				{
					Ride(me, WarehouseLift, 0f);
					Leave();
				}
				BusinessKit.MoveSafe(me, ExitToStreet, -1f, fade: false);
				Script.Wait(300);
				GTA.UI.Screen.FadeIn(600);
				GssiLog.Write("club lift: exit to street");
			};
			menu.Add(exit);
		}
		if (current != 0)
		{
			NativeItem nativeItem = new NativeItem(L("HUB_EXIT_C", "Ночной клуб"));
			nativeItem.Activated += delegate
			{
				menu.Visible = false;
				GoClub();
			};
			menu.Add(nativeItem);
		}
		for (int j = 1; j <= 5; j++)
		{
			if (j == current || !FloorOpen(b, j))
			{
				continue;
			}
			NativeItem nativeItem2 = new NativeItem(L((j != 5) ? ("HUB_EXIT_F" + j) : (Terrorbyte() ? "HUB_EXIT_F5" : "HUB_EXIT_F5_S"), "Подвал " + j));
			int i = j;
			nativeItem2.Activated += delegate
			{
				menu.Visible = false;

				if (current == 0 && leaveClub != null)
				{
					Ride(Game.Player.Character, ClubLift[clubLift], ClubLiftHeading[clubLift]);
					Enter(state, b, i, leaveClub);
				}
				else
				{
					Ride(Game.Player.Character, WarehouseLift, 0f);
					Enter(state, b, i, null);
				}
			};
			menu.Add(nativeItem2);
		}
		menu.Visible = true;
	}

	private static void Ride(Ped me, Vector3 at, float heading)
	{
		Function.Call(Hash.REQUEST_ANIM_DICT, "anim@apt_trans@elevator");
		int num = Game.GameTime + 1500;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, "anim@apt_trans@elevator") && Game.GameTime < num)
		{
			Script.Yield();
		}
		if (Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, "anim@apt_trans@elevator"))
		{
			int num2 = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, at.X, at.Y, at.Z, 0f, 0f, heading, 2);
			Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, me.Handle, num2, "anim@apt_trans@elevator", "elev_1", 1000f, -1000f, 4, 0, 1148846080, 0);
			Script.Wait(1600);
		}
		int num3 = Function.Call<int>(Hash.GET_SOUND_ID);
		Function.Call(Hash.PLAY_SOUND_FRONTEND, num3, "elevator_descend_loop", "dlc_xm_facility_entry_exit_sounds", true);
		GTA.UI.Screen.FadeOut(500);
		Script.Wait(1500);
		Function.Call(Hash.STOP_SOUND, num3);
		Function.Call(Hash.RELEASE_SOUND_ID, num3);
		me.Task.ClearAllImmediately();
	}

	private bool Enter(PlayerState state, BusinessState b, int f, Action fromClub, int seatSlot = -1)
	{
		Ped character = Game.Player.Character;
		int was = floor;
		ClearFloor();
		if (!interior.Load("ba_int_placement_ba_interior_1_dlc_int_02_ba_milo_", Probe))
		{
			GTA.UI.Screen.FadeIn(500);
			Notification.PostTicker("~r~Склад клуба не загрузился.", isImportant: true);
			GssiLog.Write("club warehouse: interior not loaded, stay " + ((fromClub != null) ? "in club" : ("on B" + was)));
			floor = (fromClub != null) ? 0 : was;
			return false;
		}
		floor = f;
		clubState = state;
		clubHere = b;
		state.Data["club.lastInside"] = b.Id;

		if (ApplySets(state, b))
		{
			bool again = BusinessKit.ReadyAt(WarehouseLift, 12000);
			GssiLog.Write("club warehouse: sets refreshed, ready again " + again);
		}

		bool moved = BusinessKit.MoveSafe(character, WarehouseLift + new Vector3(0f, 0.9f, 0f), 0f, fade: false);
		if (!moved && fromClub != null)
		{

			floor = 0;
			interior.Dispose();
			GTA.UI.Screen.FadeIn(500);
			Notification.PostTicker("~r~Склад клуба ещё не загрузился — попробуйте лифт ещё раз.", isImportant: true);
			GssiLog.Write("club warehouse: move to B" + f + " failed - player stays in club");
			return false;
		}
		fromClub?.Invoke();
		SpawnGoods(state, b);
		SpawnStaff(state, b);
		if (f == 1)
		{
			SpawnDelivery(state, b);
			if (seatSlot >= 0 && seatSlot < delivery.Length && delivery[seatSlot] != null && delivery[seatSlot].Exists())
			{
				character.SetIntoVehicle(delivery[seatSlot], VehicleSeat.Driver);
				seatedSince = -1;
			}
		}
		Script.Wait(300);
		GTA.UI.Screen.FadeIn(700);
		nextPrompt = Game.GameTime + 1500;
		GssiLog.Write("club warehouse: floor B" + f + (moved ? "" : " (move not confirmed, player already in warehouse)"));
		return true;
	}

	private void GoClub()
	{
		Ped character = Game.Player.Character;
		Ride(character, WarehouseLift, 0f);

		returnToClub = true;
	}

	internal bool TakeReturnToClub()
	{
		bool result = returnToClub;
		returnToClub = false;
		return result;
	}

	internal void Tick(PlayerState state, BusinessState b, Action save)
	{
		if (!Inside)
		{
			return;
		}
		Ped character = Game.Player.Character;
		if (b == null || character == null || !character.Exists() || character.IsDead || character.Position.DistanceTo(Probe) > 80f)
		{
			Leave();
		}
		else if (menu.Visible)
		{
			pool.Process();
			MenuWheel.Tick(pool);
		}
		else if (floor == 1 && DriveOut.TickInside(character, StreetOf(b), b.Id, (Vehicle v) => Array.IndexOf(delivery, v), delegate(Vehicle v, int slot)
		{
			NightclubCore.SaveDelivery(state, b, slot, v);
			try
			{
				save?.Invoke();
			}
			catch (Exception ex)
			{
				GssiLog.Write("club drive out save: " + ex.Message);
			}
		}, delegate(Vehicle v, int slot)
		{

			delivery[slot] = null;
			seatedSince = -1;
			Leave();
		}))
		{
		}
		else if (TickDelivery(character))
		{
		}
		else if (Game.GameTime >= nextPrompt && !character.IsInVehicle() && character.Position.DistanceTo(WarehouseLift) < 1.5f)
		{
			bool flag = floor == 5 && Terrorbyte() && DriveTerrorbyte != null;
			GssiHint.Frame("~INPUT_CONTEXT~ " + L("CLUB_TITLE", "Лифт") + (flag ? "~n~~INPUT_CONTEXT_SECONDARY~ Выехать на Терробайт" : ""));
			if (Game.IsControlJustPressed(Control.Context))
			{
				OpenMenu(state, b, save, floor, null, 0);
			}
			else if (flag && Game.IsControlJustPressed(Control.ContextSecondary))
			{
				GTA.UI.Screen.FadeOut(400);
				Script.Wait(450);
				Leave();
				DriveTerrorbyte();
			}
		}
	}

	private bool ApplySets(PlayerState state, BusinessState b)
	{
		int id = interior.InteriorId;
		if (id == 0)
		{
			return false;
		}

		Dictionary<string, bool> want = new Dictionary<string, bool>();
		Action<string, bool> action = delegate(string nm, bool on)
		{
			want[nm] = on;
		};
		int num = floor;
		bool flag = b.EquipmentLevel > 0;
		bool flag2 = b.SecurityLevel > 0;
		for (int i = 1; i <= 5; i++)
		{
			action("Int02_ba_floor0" + i, i == num);
		}
		action("Int02_ba_equipment_upgrade", flag);
		action("Int02_ba_FanBlocker01", !flag);
		action("Int02_ba_DeskPC", num == 1);
		action("Int02_ba_sec_desks_L1", num == 1);
		action("Int02_ba_sec_desks_L2345", num != 1 && flag);
		action("Int02_ba_sec_upgrade_desk", flag2 && num == 1);
		action("Int02_ba_sec_upgrade_desk02", flag2 && num != 1 && flag);
		action("Int02_ba_sec_upgrade_strg", flag2 && StorageOwned(b, num));
		action("Int02_ba_sec_upgrade_grg", flag2 && GarageOwned(b, num));
		action("Int02_ba_truckmod", num switch
		{
			5 => Terrorbyte(),
			1 => true,
			_ => false,
		});
		action("Int02_ba_storage_blocker", num > 1 && !GarageOwned(b, num));
		action("Int02_ba_garage_blocker", num > 1 && !StorageOwned(b, num));
		action("Int02_ba_clutterstuff", arg2: false);
		string[] sets = Sets;
		foreach (string arg in sets)
		{
			action(arg, arg2: false);
		}
		int[] array = NightclubCore.Stock(state, b);
		for (int k = 2; k < 7; k++)
		{
			int num2 = Cap[k] / 5;
			int num3 = num2 * (num - 1);
			int num4 = Math.Min(array[k] - 1, num2 * num - 1);
			for (int l = num3; l <= num4; l++)
			{
				action(Sets[FirstSet[k] - 12 + (l - num3)], arg2: true);
			}
		}
		bool changed = interior.Sets(delegate(Action<string, bool> set)
		{
			foreach (KeyValuePair<string, bool> kv in want)
			{
				set(kv.Key, kv.Value);
			}
		});
		if (changed)
		{
			BusinessKit.RefreshIfLoaded(id, "club warehouse");
		}
		return changed;
	}

	private int Variant(PlayerState state, int g)
	{
		string key = "club.crateLook" + g;
		if (state.Data.TryGetValue(key, out var value) && int.TryParse(value, out var result))
		{
			return result;
		}
		result = ((g == 1) ? (1 + rng.Next(5)) : (6 + rng.Next(10)));
		state.Data[key] = result.ToString();
		return result;
	}

	private void SpawnGoods(PlayerState state, BusinessState b)
	{
		int[] array = NightclubCore.Stock(state, b);
		for (int i = 0; i < 2; i++)
		{
			if (array[i] <= 0)
			{
				continue;
			}
			int num = Cap[i] / 5;
			int num2 = num * (floor - 1);
			int num3 = Math.Min(array[i] - 1, num * floor - 1);
			int num4 = Variant(state, i);
			for (int j = num2; j <= num3; j++)
			{
				Vector3 vector = ((i == 0) ? HubProps.Pos0[j] : HubProps.Pos1[j]);
				float num5 = ((i == 0) ? HubProps.Rot0[j] : HubProps.Rot1[j]);
				string name = HubProps.Names[(i == 0) ? HubProps.Model0[num4 - 6, j] : HubProps.Model1[num4 - 1, j]];
				Model model = new Model(name);
				if (model.IsInCdImage && model.Request(2000))
				{
					Prop prop = World.CreateProp(model, vector, dynamic: false, placeOnGround: false);
					model.MarkAsNoLongerNeeded();
					if (!(prop == null))
					{
						prop.PositionNoOffset = vector;
						Function.Call(Hash.SET_ENTITY_ROTATION, prop.Handle, 0f, 0f, num5, 2, true);
						prop.IsPositionFrozen = true;
						props.Add(prop);
					}
				}
			}
		}
	}

	private void SpawnStaff(PlayerState state, BusinessState b)
	{
		List<int> list = new List<int>();
		int num = 0;
		int[] array = NightclubCore.Stock(state, b);
		List<int> list2;
		if (floor == 1)
		{
			int[] array2 = NightclubCore.Technicians(state, b);
			for (int i = 0; i < array2.Length; i++)
			{
				if (array2[i] == -2)
				{
					continue;
				}
				list2 = new List<int>();
				int num2 = array2[i];
				if (num2 >= 0)
				{
					for (int j = 1; j <= 6; j++)
					{
						list2.Add(j);
					}
					if (array[num2] > 0 && num < 3)
					{
						list2.Add(Station[num2]);
						list2.Add(Station[num2] + 1);
					}
				}
				else
				{
					for (int j = 21; j <= 28; j++)
					{
						if (j != 28 || b.EquipmentLevel > 0)
						{
							list2.Add(j);
						}
					}
				}
				list2.RemoveAll(list.Contains);
				if (list2.Count != 0)
				{
					int num3 = list2[rng.Next(list2.Count)];
					list.Add(num3);
					if (num3 >= 7 && num3 <= 20)
					{
						num++;
					}
					Spawn("S_M_Y_WareTech_01", num3);
				}
			}
		}
		if (b.SecurityLevel <= 0)
		{
			return;
		}
		list2 = new List<int>();
		if (floor == 1)
		{
			for (int j = 29; j <= 36; j++)
			{
				if (j != 33)
				{
					list2.Add(j);
				}
			}
		}
		else
		{
			for (int j = 37; j <= 43; j++)
			{
				if (((j != 37 && j != 38) || StorageOwned(b, floor)) && (j < 39 || j > 41 || GarageOwned(b, floor)) && (j != 43 || (StorageOwned(b, floor) && b.EquipmentLevel != 0)) && j != 42)
				{
					list2.Add(j);
				}
			}
		}
		if (list2.Count > 0)
		{
			Spawn("MP_M_SecuroGuard_01", list2[rng.Next(list2.Count)]);
		}
	}

	private void Spawn(string model, int place)
	{
		Model model2 = new Model(model);
		if (!model2.IsInCdImage || !model2.Request(3000))
		{
			return;
		}
		Ped ped = World.CreatePed(model2, Place[place], PlaceHeading[place]);
		model2.MarkAsNoLongerNeeded();
		if (ped == null)
		{
			return;
		}
		ped.IsPersistent = true;
		ped.BlockPermanentEvents = true;
		ped.CanRagdoll = false;
		ped.PositionNoOffset = Place[place];
		ped.Heading = PlaceHeading[place];
		staff.Add(ped);
		int num = PlaceAnim[place];
		string text = null;
		string text2 = null;
		string animName = null;
		string text3 = null;
		switch (num)
		{
		case 1:
			text = "CODE_HUMAN_MEDIC_TIME_OF_DEATH";
			break;
		case 2:
			text = "WORLD_HUMAN_CLIPBOARD_FACILITY";
			break;
		case 3:
			text = "WORLD_HUMAN_STAND_MOBILE_FACILITY";
			break;
		case 4:
			text = "WORLD_HUMAN_GUARD_STAND";
			break;
		case 5:
			text = "WORLD_HUMAN_SECURITY_SHINE_TORCH";
			break;
		case 6:
			text = "CODE_HUMAN_POLICE_INVESTIGATE";
			break;
		case 7:
			text = "WORLD_HUMAN_WINDOW_SHOP_BROWSE";
			break;
		case 8:
			text = "WORLD_HUMAN_AA_COFFEE";
			break;
		case 9:
			text = "WORLD_HUMAN_SEAT_WALL_TABLET";
			break;
		case 10:
			text2 = "amb@world_human_leaning@male@wall@back@mobile@idle_a";
			animName = "idle_a";
			text3 = "prop_npc_phone";
			break;
		case 11:
			text = "WORLD_HUMAN_PICNIC";
			break;
		case 12:
			text = "WORLD_HUMAN_SMOKING_POT";
			break;
		case 13:
			text2 = "anim@amb@office@boss@male@";
			animName = "computer_idle";
			text3 = "ba_prop_battle_club_chair_01";
			break;
		case 14:
			text2 = "amb@prop_human_seat_chair_drink_beer@male@idle_a";
			animName = "idle_a";
			text3 = "prop_beer_bottle";
			break;
		case 15:
			text2 = "amb@prop_human_seat_chair@male@elbows_on_knees@base";
			animName = "base";
			break;
		case 16:
			text2 = "amb@prop_human_seat_chair@male@left_elbow_on_knee@idle_a";
			animName = "idle_a";
			break;
		case 17:
			text2 = "amb@prop_human_seat_computer@male@base";
			animName = "base";
			text3 = "ba_prop_battle_club_chair_01";
			break;
		}
		if (text != null)
		{
			Function.Call(Hash.TASK_START_SCENARIO_AT_POSITION, ped.Handle, text, Place[place].X, Place[place].Y, Place[place].Z, PlaceHeading[place], -1, false, true);
		}
		else
		{
			if (text2 == null)
			{
				return;
			}
			ped.IsPositionFrozen = true;
			ped.Task.PlayAnimation(text2, animName, 8f, -1, AnimationFlags.Loop);
			if (text3 == null)
			{
				return;
			}
			Model model3 = new Model(text3);
			if (!model3.Request(2000))
			{
				return;
			}
			Prop prop;
			if (text3 == "ba_prop_battle_club_chair_01")
			{
				prop = World.CreateProp(model3, Place[place], dynamic: false, placeOnGround: false);
				if (prop != null)
				{
					prop.PositionNoOffset = Place[place] - new Vector3(0f, 0f, 0.05f);
					prop.Heading = PlaceHeading[place] + 180f;
					prop.IsPositionFrozen = true;
				}
			}
			else
			{
				prop = World.CreateProp(model3, ped.Position, dynamic: false, placeOnGround: false);
				if (prop != null)
				{
					Function.Call(Hash.ATTACH_ENTITY_TO_ENTITY, prop.Handle, ped.Handle, Function.Call<int>(Hash.GET_PED_BONE_INDEX, ped.Handle, 28422), 0f, 0f, 0f, 0f, 0f, 0f, true, true, false, false, 2, true);
				}
			}
			model3.MarkAsNoLongerNeeded();
			if (prop != null)
			{
				props.Add(prop);
			}
		}
	}

	private void SpawnDelivery(PlayerState state, BusinessState b)
	{
		for (int i = 0; i < 3; i++)
		{

			if (DriveOut.IsOut(b.Id, i))
			{
				Vehicle outside = DriveOut.StreetCar;
				if (outside != null && !outside.IsDead)
				{
					NightclubCore.SaveDelivery(state, b, i, outside);
				}
				DriveOut.Forget(delete: true);
				GssiLog.Write("club warehouse: delivery " + i + " recalled from street");
			}
			VehicleSnapshot snap = NightclubCore.Delivery(state, b, i);
			Vehicle v = null;
			try
			{
				if (snap != null)
				{
					v = snap.Spawn(DeliverySpots[i], 180f);
				}
				else
				{
					Model m = new Model(NightclubCore.DeliveryModels[i]);
					if (m.IsInCdImage && m.Request(3000))
					{
						v = World.CreateVehicle(m, DeliverySpots[i], 180f);
						MissionCar.Mark(v);
						m.MarkAsNoLongerNeeded();
					}
				}
			}
			catch (Exception ex)
			{
				GssiLog.Write("club delivery spawn " + i + ": " + ex.Message);
			}
			if (v != null && v.Exists())
			{
				v.IsPersistent = true;
				v.PlaceOnGround();
			}
			delivery[i] = v;
		}
		GssiLog.Write("club warehouse: delivery vehicles of " + b.Id);
	}

	private int seatedSince = -1;

	private bool TickDelivery(Ped me)
	{
		if (floor < 1 || floor > 4 || clubHere == null)
		{
			seatedSince = -1;
			return false;
		}
		if (!me.IsInVehicle())
		{
			seatedSince = -1;
			for (int d = 0; d < delivery.Length; d++)
			{
				Vehicle dv = delivery[d];
				if (dv != null && dv.Exists() && me.Position.DistanceTo(dv.Position) <= 2.5f)
				{
					GssiHint.Frame("Сядьте за руль, чтобы открыть мастерскую");
					return false;
				}
			}
			return false;
		}
		Vehicle cur = me.CurrentVehicle;
		if (cur == null || !cur.Exists() || cur.Driver != me || VehicleWorkshop.Visible)
		{
			return false;
		}
		int now = Game.GameTime;
		bool fresh = seatedSince < 0;
		if (fresh)
		{
			seatedSince = now;
		}

		bool own = Array.IndexOf(delivery, cur) >= 0;
		if (own)
		{
			VehicleWorkshop.EnsureDrivable(cur, "club garage");
		}
		if (now - seatedSince < 10000)
		{
			GTA.UI.Screen.ShowHelpTextThisFrame("~INPUT_CONTEXT~ Мастерская" + ((floor == 1 && own) ? "~n~Выезд на улицу — езжайте вперёд к воротам (жёлтая полоса)" : ""), fresh);
		}

		if (Game.IsControlJustPressed(Control.Context) && !DriveOut.InZone(cur.Position))
		{
			PlayerState st = clubState;
			BusinessState club = clubHere;
			int slot = Array.IndexOf(delivery, cur);
			VehicleWorkshop.Open(cur, "Мастерская клуба", delegate(Vehicle car)
			{
				if (slot >= 0)
				{
					NightclubCore.SaveDelivery(st, club, slot, car);
					try
					{
						SaveRef?.Invoke();
					}
					catch (Exception ex)
					{
						GssiLog.Write("club delivery save: " + ex.Message);
					}
				}
				return true;
			}, null, "nightclub");
		}
		return true;
	}

	internal Action SaveRef;

	private void ClearFloor()
	{
		for (int i = 0; i < delivery.Length; i++)
		{
			if (delivery[i] != null && delivery[i].Exists())
			{
				Ped me = Game.Player.Character;
				if (me != null && me.Exists() && me.IsInVehicle(delivery[i]))
				{
					me.Task.WarpOutOfVehicle(delivery[i]);
				}
				delivery[i].Delete();
			}
			delivery[i] = null;
		}
		foreach (Prop prop in props)
		{
			if (prop != null && prop.Exists())
			{
				prop.Delete();
			}
		}
		foreach (Ped item in staff)
		{
			if (item != null && item.Exists())
			{
				item.Delete();
			}
		}
		props.Clear();
		staff.Clear();
	}

	internal void Leave()
	{
		menu.Visible = false;
		ClearFloor();
		interior.Dispose();
		floor = 0;
	}
}
