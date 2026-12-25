using System;
using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

public sealed class CargoWorld
{
	private const int SourceCooldownMs = 300000;

	private const int SellCooldownMs = 1800000;

	private const int RaidMinMs = 18000000;

	private const int RaidMaxMs = 36000000;

	private const int RaidLimitMs = 300000;

	private const string MixedUnlockKey = "cargo.mixed.unlocked";

	private const string MixedCooldownKey = "cargo.mixed.cooldownMs";

	private const string TutorialKey = "cargo.tutorial";

	private const int KCrates = 0;

	private const int KVehicle = 1;

	private const int KMoving = 2;

	private const int KHeli = 3;

	private const int KThief = 4;

	private const int KTargets = 5;

	private const int KBoats = 6;

	internal static readonly Vector3[] Entrances = new Vector3[22]
	{
		new Vector3(234.2376f, -1946.627f, 23.1f),
		new Vector3(896.4013f, -1035.933f, 35.7f),
		new Vector3(-1082.821f, -1261.822f, 4.6f),
		new Vector3(51.31f, -2570.59f, 5f),
		new Vector3(274.46f, -3015.293f, 4.69f),
		new Vector3(-424.789f, 185.59f, 79.8f),
		new Vector3(1569.81f, -2130.083f, 77.33f),
		new Vector3(-1268.769f, -812.7471f, 16.108f),
		new Vector3(-528.27f, -1784.095f, 20.55f),
		new Vector3(359.2f, 326.078f, 102.88f),
		new Vector3(-295.311f, -1353.118f, 30.31f),
		new Vector3(-315.2554f, -2697.967f, 6.55f),
		new Vector3(540.4222f, -1945.05f, 23.98f),
		new Vector3(500.0675f, -651.895f, 23.9f),
		new Vector3(1013.557f, -2150.798f, 30.53f),
		new Vector3(-262.9621f, 202.4988f, 84.37f),
		new Vector3(-1070.599f, -2003.346f, 14.79f),
		new Vector3(962.5995f, -1557.725f, 29.8f),
		new Vector3(-873.377f, -2734.696f, 12.92f),
		new Vector3(95.899f, -2216.529f, 5.171f),
		new Vector3(1018.735f, -2511.857f, 27.47f),
		new Vector3(759.7921f, -899.2148f, 24.21f)
	};

	private static readonly string[] Ipl = new string[3] { "ex_exec_warehouse_placement_interior_1_int_warehouse_s_dlc_milo_", "ex_exec_warehouse_placement_interior_0_int_warehouse_m_dlc_milo_", "ex_exec_warehouse_placement_interior_2_int_warehouse_l_dlc_milo_" };

	private static readonly Vector3[] Centre = new Vector3[3]
	{
		new Vector3(1094.988f, -3101.776f, -39f),
		new Vector3(1056.486f, -3105.724f, -39f),
		new Vector3(1006.967f, -3102.079f, -39f)
	};

	private static readonly Vector3[] Exit = new Vector3[3]
	{
		new Vector3(1104.767f, -3099.539f, -40f),
		new Vector3(1072.769f, -3102.537f, -40f),
		new Vector3(1027.522f, -3101.361f, -40f)
	};

	private static readonly Vector3[] Laptop = new Vector3[3]
	{
		new Vector3(1088.822f, -3101.395f, -39.9f),
		new Vector3(1049.514f, -3100.566f, -39.9f),
		new Vector3(994.0709f, -3099.978f, -39.9f)
	};

	private readonly ObjectPool pool;

	private readonly Action save;

	private readonly NativeMenu catalog = new NativeMenu("СекьюроСерв", "Склады особого груза");

	private readonly NativeMenu laptop = new NativeMenu("Склад", "Работник склада");

	private readonly NativeMenu bench = new NativeMenu("Склад", "Улучшения транспорта доставки");

	private Prop benchProp;

	private readonly CargoScreen screen = new CargoScreen();

	private readonly Random rng = new Random();

	private readonly List<Prop> crates = new List<Prop>();

	private readonly Dictionary<int, Blip> blips = new Dictionary<int, Blip>();
	private int blipEntVer = -1;

	private PlayerState state;

	private int insideIdx = -1;

	private Ped worker;

	private bool armed = true;

	private int lastSave;

	private int srcWh = -1;

	private int srcCrates;

	private int srcStage;

	private int srcType;

	private int sourceSaveRetryAt;

	private Vector3 srcPoint;

	private Prop srcCrate;

	private readonly List<Ped> guards = new List<Ped>();

	private Blip srcBlip;

	private int srcDeadline;

	private int srcVariant;

	private int srcTrips;

	private int srcSpecial = -1;

	private readonly Dictionary<int, int> sourceReadyAt = new Dictionary<int, int>();

	private readonly Dictionary<int, int> sellReadyAt = new Dictionary<int, int>();

	private Vehicle srcTruck;

	private Ped srcTruckDriver;

	private int raidWh = -1;

	private int raidDeadline;

	private int raidNextCheck;

	private bool raidSpawned;

	private Blip raidBlip;

	private readonly List<Ped> raiders = new List<Ped>();

	private readonly List<Vehicle> raiderCars = new List<Vehicle>();

	private int saleWh = -1;

	private int saleTotal;

	private int saleLeft;

	private int saleVehiclesLeft;

	private int saleShare;

	private long salePaid;

	private long saleValue;

	private Vehicle saleVeh;

	private Blip saleBlip;

	private Vector3 saleDrop;

	private int saleDeadline;

	private int saleAmbushAt;

	private readonly List<Ped> saleEnemies = new List<Ped>();

	private readonly List<Vehicle> saleEnemyCars = new List<Vehicle>();

	private static readonly Vector3 MixedDrop = new Vector3(1204.83f, -3116.08f, 5.06f);

	private Vehicle mixedTruck;

	private Prop mixedCrate;

	private Blip mixedBlip;

	private int mixedDeadline;

	private int mixedReadyAt;

	private bool mixedTimerLoaded;

	private static readonly float[][][] StaffPosts = new float[3][][]
	{
		new float[3][]
		{
			new float[4] { 1099.822f, -3097.927f, -40.02092f, 156f },
			new float[4] { 1103.173f, -3101.958f, -39.02092f, 24.12f },
			new float[4] { 1093.597f, -3098.03f, -40.00166f, -172.5f }
		},
		new float[3][]
		{
			new float[4] { 1071.233f, -3097.829f, -39.00166f, 134.75f },
			new float[4] { 1071.512f, -3107.35f, -40.00166f, 50.25f },
			new float[4] { 1060.139f, -3098.929f, -40.00166f, 90f }
		},
		new float[3][]
		{
			new float[4] { 1025.093f, -3098.251f, -39.00166f, 104f },
			new float[4] { 1001.805f, -3092.803f, -40.00166f, -166.86f },
			new float[4] { 997.8175f, -3109.485f, -39.00166f, -53.74f }
		}
	};

	private static readonly string[] StaffModels = new string[4] { "ig_warehouseboss", "s_m_m_warehouse_01", "s_f_m_warehouse_01", "s_m_m_warehouse_01" };

	private static readonly string[] Tutorial = new string[4] { "WHOUSE_TUT_1", "WHOUSE_TUT_2", "WHOUSE_TUT_3", "WHOUSE_TUT_4" };

	private static readonly string[] TutorialFallback = new string[4] { "Купленный особый груз, доставленный на склад, хранится на этих стеллажах.", "Весь груз со склада можно продать покупателю в любой момент через этот ноутбук.", "Сотрудник склада тоже может привезти для вас особый груз.", "На этом верстаке можно улучшить транспорт доставки, чтобы груз доехал до покупателя." };

	private readonly List<Blip> insideBlips = new List<Blip>();

	private int tutorialStep = -1;

	private int tutorialAt;

	private bool remoteScreen;

	private readonly Dictionary<int, int> staffEnd = new Dictionary<int, int>();

	private bool staffLoaded;

	private static readonly int[] SrcKind = new int[20]
	{
		1, 1, 0, 2, 1, 0, 1, 2, 0, 0,
		3, 3, 0, 4, 0, 0, 1, 5, 6, 2
	};

	private static readonly int[] GlobalLocs = new int[20]
	{
		0, 1, 2, 3, 4, 5, 11, 12, 18, 19,
		20, 21, 22, 23, 24, 45, 46, 47, 48, 49
	};

	private static readonly string[] HideoutGang = new string[5] { "G_M_Y_Lost_01", "G_M_Y_MexGoon_01", "G_M_Y_Korean_01", "G_M_M_MexBoss_01", "G_M_M_ArmGoon_01" };

	private static readonly string[] SrcIntro = new string[20]
	{
		"BYCB_VIPHELP1", "BYCB_VIPHELP1", "BYCB_TXTMSG33", "BYCB_TXTMSG4", "BYCB_TXTMSG7", "BYCB_VIPHELP1", "BYCB_TXTMSG5", "BYCB_TXTMSG6", "BYCB_VIPHELP1", "BYCB_VIPHELP1",
		"BYCB_TXTMSG4", "BYCB_TXTMSG4", "BYCB_TXTMSG14", "BYCB_TXTMSG15", "BYCB_VIPHELP1", "BYCB_AMHELP", "BYCB_TXTMSG18", "BYCB_ASS_TAR_2", "BYCB_TXTMSG26", "BYCB_TXTMSG28"
	};

	private static readonly string[] SrcIntroRu = new string[20]
	{
		"На ваш груз поставлен маячок, он отмечен на карте. Заберите груз и отвезите на склад.", "На ваш груз поставлен маячок, он отмечен на карте. Заберите груз и отвезите на склад.", "Продавец скоро будет над вашей точкой. Чтобы обозначить место сброса, нужна сигнальная ракета.", "Третья сторона добралась до груза раньше нас и забрала его. Они в движении, куда едут — неизвестно. Действуйте быстро.", "Стоп. Грузовик ещё в районе, но там большая активность. Похоже, две группы, вероятно вооружены. Может, подождать и посмотреть.", "На ваш груз поставлен маячок, он отмечен на карте. Заберите груз и отвезите на склад.", "Плохие новости. Кто-то слил информацию, и наш товар стоит в охраняемой машине на полицейской стоянке. Попробуете попросить вежливо?", "Полиция изъяла товар, но маячок ещё работает. Они вас не ждут: угоните фургон и привезите домой.", "На ваш груз поставлен маячок, он отмечен на карте. Заберите груз и отвезите на склад.", "На ваш груз поставлен маячок, он отмечен на карте. Заберите груз и отвезите на склад.",
		"Третья сторона добралась до груза раньше нас и забрала его. Они в движении, куда летят — неизвестно. Действуйте быстро.", "Третья сторона добралась до груза раньше нас и забрала его. Они в движении, куда летят — неизвестно. Действуйте быстро.", "Самолёт курьера упал. Случайность или нет — полиция уже в курсе. Езжайте по сигналу маячка и посмотрите, что осталось.", "До продавца кто-то добрался! Маячок приведёт прямо к ним. Они пешком, так что догоните быстро. Делайте что нужно.", "На ваш груз поставлен маячок, он отмечен на карте. Заберите груз и отвезите на склад.", "Осмотрите район: следы крови или выжившие могут привести к ящикам.", "Пусто? Разберёмся. Похоже, они глушат маячок. Я обновил сигнал на вашем телефоне, надеюсь, сработает.", "Найдите и устраните цели.", "Груз перехватили ещё до берега. Его держат в море — придётся намочить ноги.", "Нас водят за нос. Вижу несколько сигналов маячка, а груз один. Отсюда не помочь: проверяйте на месте."
	};

	private int srcLoc;

	private int srcDelivered;

	private int srcTwistAt;

	private int srcCargoIndex;

	private int srcWantedCap;

	private bool srcSpawned;

	private bool srcCarrying;

	private bool srcTwistDone;

	private bool srcRevealed;

	private readonly List<Prop> srcProps = new List<Prop>();

	private readonly List<Vehicle> srcVehs = new List<Vehicle>();

	private readonly List<Ped> srcTargets = new List<Ped>();

	private Vehicle srcHeli;

	private int srcCrateOffset;

	private int specWh = -1;

	private int specDeadline;

	private long specValue;

	private Vehicle specVeh;

	private Blip specBlip;

	private Vector3 specDrop;

	private List<int> specItems;

	private int saleVariant;

	private int saleRegion;

	private int saleVehIndex;

	private int saleVehCount;

	private int saleStage;

	private readonly List<Vector3> saleDrops = new List<Vector3>();

	private int saleDropsDone;

	private int saleDropsTotal;

	private int saleBonus;

	private int saleLastHealth;

	private int saleStallAt;

	private int saleRepairUntil;

	private int saleNextBoatAt;

	private int saleBoatWave;

	private bool saleEntered;

	private bool saleCopsPending;

	private static readonly string[] SaleIntro = new string[14]
	{
		"SCONTRA_TXT_1", "SCONTRA_TXT_7", "SCONTRA_TXT_1", "SCONTRA_TXT_10", "SCONTRA_TXT_12", "SCONTRA_TXT_1", "SCONTRA_TXT_1", "SCONTRA_TXT_11", "SCONTRA_TXT_21", "SCONTRA_TXT_13",
		"SCONTRA_TXT_17", "SCONTRA_TXT_21", "SCONTRA_TXT_21", "SCONTRA_TXT_18"
	};

	private static readonly string[] SaleIntroRu = new string[14]
	{
		"Машина готова, босс. Довезите её до точки сдачи. Осторожнее: груз могут попытаться уничтожить.", "Машина готова, босс. Будьте внимательны: точек сдачи несколько.", "Машина готова, босс. Довезите её до точки сдачи. Осторожнее: груз могут попытаться уничтожить.", "Покупатель обещал премию. Довезите груз в идеальном состоянии, чтобы получить больше. Езжайте аккуратно!", "Покупатель осторожничает: точного места не дал, но включил сигнал Трекер. Удачной охоты!", "Машина готова, босс. Довезите её до точки сдачи. Осторожнее: груз могут попытаться уничтожить.", "Машина готова, босс. Довезите её до точки сдачи. Осторожнее: груз могут попытаться уничтожить.", "Полиция ищет нас радаром — держитесь ниже!", "Как вы просили, товар перегружен в транспорт для доставки.", "Местные готовят вам жёсткую посадку. Сначала разберитесь с ними, потом продадим.",
		"Последний сброс — над закрытой зоной. Ждите серьёзного сопротивления и полицию.", "Как вы просили, товар перегружен в транспорт для доставки.", "Как вы просили, товар перегружен в транспорт для доставки.", "Кто-то слил место стоянки буксира. Уберите их или хватайте буксир и уходите. Решать вам."
	};

	private string pendingCall;

	private int pendingCallAt;

	private bool armyAnnounced;

	internal bool RemoteActive => remoteScreen && screen.Active;

	private int SourceWait(int idx)
	{
		int value;
		return sourceReadyAt.TryGetValue(idx, out value) ? Math.Max(0, value - Game.GameTime) : 0;
	}

	internal int SourceWaitMs(int idx)
	{
		return SourceWait(idx);
	}

	internal int SellWaitMs(int idx)
	{
		int value;
		return sellReadyAt.TryGetValue(idx, out value) ? Math.Max(0, value - Game.GameTime) : 0;
	}

	internal bool Busy => srcWh >= 0 || saleWh >= 0;

	internal bool ManagesVehicle(Vehicle vehicle)
	{
		return saleVeh == vehicle;
	}

	internal static CargoWorld Instance;

	internal void MarkSourced(int idx)
	{
		if (idx >= 0) sourceReadyAt[idx] = Game.GameTime + SourceCooldownMs;
	}

	public CargoWorld(ObjectPool pool, Action save)
	{
		Instance = this;
		this.pool = pool;
		this.save = save;
		pool.Add(catalog);
		pool.Add(laptop);
		pool.Add(bench);
	}

	private BusinessState Wh(int idx)
	{
		BusinessState value;
		return (state.Businesses.TryGetValue("cargo_" + idx, out value) && value.Owned) ? value : null;
	}

	private int OwnedCount()
	{
		int num = 0;
		for (int i = 0; i < 22; i++)
		{
			if (Wh(i) != null)
			{
				num++;
			}
		}
		return num;
	}

	public bool OwnsOffice()
	{
		foreach (BusinessState value in state.Businesses.Values)
		{
			if (value.Owned && value.Category == "ceo_office")
			{
				return true;
			}
		}
		return false;
	}

	public void OpenCatalog(PlayerState s)
	{
		state = s;
		catalog.Clear();
		catalog.Add(new NativeItem("Складов: " + OwnedCount() + "/" + 5, "Ящики закупаются с ноутбука на складе")
		{
			Enabled = false
		});
		for (int i = 0; i < 22; i++)
		{
			int idx = i;
			int num = CargoCore.SizeOf(i);
			BusinessState businessState = Wh(i);
			string text = CargoCore.Names[i] + " (" + CargoCore.Areas[i] + ", " + CargoCore.SizeNames[num] + " " + CargoCore.Capacity[num] + ")";
			NativeItem nativeItem = new NativeItem(((businessState != null) ? "[куплен] " : "") + text, (businessState != null) ? ("Запас: " + businessState.Stock + "/" + CargoCore.Capacity[num]) : "Купить склад");
			nativeItem.AltTitle = ((businessState != null) ? (businessState.Stock + "/" + CargoCore.Capacity[num]) : ("$" + CargoCore.Prices[i].ToString("N0")));
			nativeItem.Enabled = businessState == null;
			nativeItem.Activated += delegate
			{
				Buy(idx);
			};
			catalog.Add(nativeItem);
		}
		catalog.Visible = true;
	}

	public List<int> OwnedIndices(PlayerState s)
	{
		state = s;
		List<int> list = new List<int>();
		for (int i = 0; i < 22; i++)
		{
			if (Wh(i) != null)
			{
				list.Add(i);
			}
		}
		return list;
	}

	public void StartSourceFromPc(int idx, int n)
	{
		if (srcWh >= 0 || saleWh >= 0)
		{
			Notification.PostTicker("~r~Уже идёт другая операция с грузом.", isImportant: true);
			return;
		}
		BusinessState businessState = Wh(idx);
		if (businessState == null || businessState.Stock + n > CargoCore.Capacity[CargoCore.SizeOf(idx)])
		{
			Notification.PostTicker("~r~На складе нет места.", isImportant: true);
		}
		else
		{
			StartSource(idx, n);
		}
	}

	public void Buy(int idx)
	{
		state.Bank = Game.Player.Money;
		try
		{
			if (!CargoCore.TryPurchase(state, idx, save))
			{
				Notification.PostTicker("~r~Покупка недоступна. Проверьте баланс и лимит складов.", isImportant: true);
				return;
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("cargo purchase failed: " + ex.Message);
			Notification.PostTicker("~r~Не удалось сохранить покупку склада.", isImportant: true);
			return;
		}
		Game.Player.Money = (int)state.Bank;
		GssiLog.Write("cargo: bought warehouse " + idx + " " + CargoCore.Names[idx]);
		Notification.PostTicker("~g~СекьюроСерв~s~: склад " + CargoCore.Names[idx] + " куплен.", isImportant: true);
		catalog.Visible = false;
	}

	public void Tick(PlayerState s, bool menuOpen)
	{
		state = s;
		if (!screen.Active)
		{
			remoteScreen = false;
		}
		if (screen.Active && remoteScreen)
		{
			screen.Tick();
			return;
		}
		if (screen.Active)
		{
			Ped character = Game.Player.Character;
			if (character != null && character.Exists() && !character.IsDead && insideIdx >= 0 && Wh(insideIdx) != null && character.Position.DistanceTo(Centre[CargoCore.SizeOf(insideIdx)]) <= 60f)
			{
				screen.Tick();
				return;
			}
			screen.Close();
			LeaveInterior();
		}
		UpdateBlips();
		UpdateStaff();
		UpdateSource();
		UpdateSale();
		UpdateSpecialSale();
		UpdateRaid();
		UpdateMixedGoods();
		int gameTime = Game.GameTime;
		if (gameTime - lastSave > 30000 || gameTime < lastSave)
		{
			lastSave = gameTime;
			SaveTimers();
		}
		Ped character2 = Game.Player.Character;
		if (character2 == null || !character2.Exists())
		{
			return;
		}
		if (insideIdx < 0 && ReloadResume.Pending("cargo"))
		{
			ResumeAfterReload();
		}
		if (insideIdx >= 0)
		{
			int num = CargoCore.SizeOf(insideIdx);
			if (character2.Position.DistanceTo(Centre[num]) > 60f)
			{
				LeaveInterior();
				return;
			}
			PropertyRules.NoCombatThisFrame(character2);
			UpdateWarehouseWorker(num);
			TickTutorial();
			if (menuOpen || character2.IsDead)
			{
				return;
			}
			if (worker != null && worker.Exists() && character2.Position.DistanceTo(worker.Position) < 2f)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Поговорить с работником склада");
				if (Game.IsControlJustPressed(Control.Context))
				{
					OpenLaptop(insideIdx);
				}
				return;
			}
			if (character2.Position.DistanceTo(Laptop[num]) < 1.6f)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Ноутбук склада");
				if (Game.IsControlJustPressed(Control.Context))
				{
					OpenScreen(insideIdx);
				}
				return;
			}
			float[] array = CargoCore.WorkbenchSpot[num];
			if (character2.Position.DistanceTo(new Vector3(array[0], array[1], array[2])) < 1.3f)
			{
				GssiHint.Frame(SaleText("WARE_VEH_UPG", "~INPUT_CONTEXT~ Улучшения транспорта доставки"));
				if (Game.IsControlJustPressed(Control.Context))
				{
					OpenBench();
				}
			}
			else if (Marker(character2, Exit[num], "~INPUT_CONTEXT~ Выйти со склада"))
			{
				Go(character2, Entrances[insideIdx], delegate
				{
					LeaveInterior();
				});
			}
		}
		else
		{
			if (menuOpen || character2.IsDead || character2.IsInVehicle())
			{
				return;
			}
			for (int i = 0; i < 22; i++)
			{
				if (Wh(i) != null && !(character2.Position.DistanceTo(Entrances[i]) > 30f))
				{
					int idx = i;
					if (Marker(character2, Entrances[i], "~INPUT_CONTEXT~ Войти на склад " + CargoCore.Names[i]))
					{
						EnterInterior(idx, character2);
					}
					break;
				}
			}
		}
	}

	private bool Marker(Ped me, Vector3 at, string text)
	{
		float num = ((Math.Abs(me.Position.Z - at.Z) < 3f) ? me.Position.DistanceTo2D(at) : 999f);
		if (num < 30f)
		{
			World.DrawMarker(MarkerType.Cylinder, at - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(1.6f, 1.6f, 0.8f), Color.FromArgb(120, 240, 200, 80));
		}
		if (num > 2.2f)
		{
			armed = true;
			return false;
		}
		if (!armed)
		{
			return false;
		}
		GssiHint.Frame(text);
		if (!Game.IsControlJustPressed(Control.Context))
		{
			return false;
		}
		armed = false;
		return true;
	}

	private void Go(Ped me, Vector3 to, Action after)
	{
		GTA.UI.Screen.FadeOut(400);
		Script.Wait(500);
		SafeMove.Exit(me, to);
		after?.Invoke();
		Script.Wait(300);
		GTA.UI.Screen.FadeIn(500);
	}

	private void UpdateBlips()
	{
		if (blipEntVer != EntranceBook.Version) { blipEntVer = EntranceBook.Version; foreach (var bb in blips.Values) if (bb != null && bb.Exists()) bb.Delete(); blips.Clear(); }
		for (int i = 0; i < 22; i++)
		{
			bool flag = Wh(i) != null;
			Blip value;
			bool flag2 = blips.TryGetValue(i, out value) && value != null && value.Exists();
			if (flag && !flag2)
			{
				value = BlipReg.Make(Entrances[i]);
				OwnBlip.Style(value);
				value.Sprite = BlipSprite.Warehouse;
				OwnBlip.Style(value);
				value.IsShortRange = true;
				value.Name = "Склад: " + CargoCore.Names[i];
				blips[i] = value;
			}
			else if (!flag && flag2)
			{
				value.Delete();
				blips.Remove(i);
			}
		}
	}

	private void ResumeAfterReload()
	{
		int cur = ReloadResume.PlayerInterior();
		if (cur == 0)
		{
			return;
		}
		for (int size = 0; size < Centre.Length; size++)
		{
			if (cur != ReloadResume.InteriorAt(Centre[size]))
			{
				continue;
			}
			for (int i = 0; i < 22; i++)
			{
				if (Wh(i) == null || CargoCore.SizeOf(i) != size || !ReloadResume.Claim("cargo"))
				{
					continue;
				}
				BusinessKit.Pin(cur, Centre[size], "warehouse");
				insideIdx = i;
				SpawnCrates(i);
				SpawnWorker(size);
				SpawnBench(size);
				InsideBlips(i, size);
				InteriorMapFix.Resume(Entrances[i]);
				ReloadResume.Log("cargo", CargoCore.Names[i] + " size " + size);
				return;
			}
		}
	}

	private void EnterInterior(int idx, Ped me)
	{
		int num = CargoCore.SizeOf(idx);
		GTA.UI.Screen.FadeOut(500);
		Script.Wait(600);
		Function.Call(Hash.REQUEST_IPL, Ipl[num]);
		int num2 = Interiors.Wait(Centre[num]);
		if (num2 != 0)
		{
			BusinessKit.Pin(num2, Centre[num], "warehouse");
			int num3 = Game.GameTime + 4000;
			while (!Function.Call<bool>(Hash.IS_INTERIOR_READY, num2) && Game.GameTime < num3)
			{
				Script.Wait(50);
			}
		}
		bool moved = false;
		try
		{

			moved = num2 != 0 && BusinessKit.MoveSafe(me, Exit[num], -1f, false);
		}
		finally
		{
			if (!moved) GTA.UI.Screen.FadeIn(600);
		}
		if (!moved)
		{
			Notification.PostTicker("~r~GssiLife:~s~ склад не прогрузился, попробуйте ещё раз", isImportant: true);
			GssiLog.Write("cargo: enter failed - player not moved, size " + num + " interior=" + num2);
			return;
		}
		insideIdx = idx;
		SpawnCrates(idx);
		SpawnWorker(num);
		SpawnBench(num);
		InsideBlips(idx, num);
		if (!state.Data.ContainsKey("cargo.tutorial"))
		{
			tutorialStep = 0;
			tutorialAt = Game.GameTime + 1500;
		}
		InteriorMapFix.Resume(Entrances[idx]);
		GssiLog.Write("cargo: enter " + CargoCore.Names[idx] + " size " + num + " interior=" + num2);
		Script.Wait(300);
		GTA.UI.Screen.FadeIn(600);
		if (num2 == 0)
		{
			Notification.PostTicker("~r~GssiLife:~s~ интерьер склада не найден", isImportant: true);
		}
	}

	private void SpawnWorker(int size)
	{
		if (worker != null && worker.Exists())
		{
			worker.Delete();
		}
		Model model = new Model(StaffModels[Math.Max(0, insideIdx) % StaffModels.Length]);
		if (!model.IsInCdImage || !model.Request(3000))
		{
			model = new Model("s_m_m_warehouse_01");
			if (!model.Request(3000))
			{
				return;
			}
		}
		float[] array = StaffPosts[size][rng.Next(3)];
		Vector3 vector = new Vector3(array[0], array[1], array[2]);
		BusinessKit.PurgeModelNear(new string[2] { "ig_warehouseboss", "s_m_y_waretech_01" }, vector, 60f);
		worker = World.CreatePed(model, vector, array[3]);
		model.MarkAsNoLongerNeeded();
		if (!(worker == null))
		{
			worker.IsPersistent = true;
			worker.IsInvincible = true;
			worker.BlockPermanentEvents = true;
			worker.Heading = array[3];
			Function.Call(Hash.TASK_START_SCENARIO_AT_POSITION, worker, "WORLD_HUMAN_CLIPBOARD_FACILITY", vector.X, vector.Y, vector.Z, array[3], -1, false, true);
			Script.Wait(500);
			GssiLog.Write(string.Concat("cargo: staff ", worker.Model.Hash, " at ", vector, " h ", array[3], " now ", worker.Exists() ? worker.Position.ToString() : "gone"));
		}
	}

	private void UpdateWarehouseWorker(int size)
	{
		if (insideIdx < 0)
		{
			return;
		}
		bool flag = state.Data.ContainsKey("cargo.staff." + insideIdx);
		bool flag2 = worker != null && worker.Exists() && !worker.IsDead;
		if (flag)
		{
			if (worker != null && worker.Exists())
			{
				worker.Delete();
			}
			worker = null;
		}
		else if (!flag2)
		{
			SpawnWorker(size);
		}
	}

	private void OpenBench()
	{
		bench.Clear();
		for (int i = 0; i < 3; i++)
		{
			for (int j = 0; j < 2; j++)
			{
				int c = i;
				int u = j;
				bool flag = CargoCore.HasUpgrade(state, c, u);
				long price = CargoCore.UpgradePrice[c][u];
				NativeItem nativeItem = new NativeItem(SaleText(CargoCore.UpgradeCategoryLabel[c], CargoCore.UpgradeCategoryName[c]) + ": " + SaleText(CargoCore.UpgradeLabel[c][u], CargoCore.UpgradeName[c][u]), SaleText(CargoCore.UpgradeHelpLabel[c][u], ""), flag ? "Куплено" : ("$" + price.ToString("N0")));
				nativeItem.Enabled = !flag;
				nativeItem.Activated += delegate
				{
					if (!CargoCore.HasUpgrade(state, c, u))
					{
						if (Game.Player.Money < price)
						{
							Notification.PostTicker("~r~Не хватает денег.", isImportant: true);
						}
						else
						{
							int money = Game.Player.Money;
							Game.Player.Money = money - (int)price;
							state.Data[CargoCore.UpgradeKey(c, u)] = "1";
							try
							{
								save();
							}
							catch (Exception ex)
							{
								Game.Player.Money = money;
								state.Data.Remove(CargoCore.UpgradeKey(c, u));
								GssiLog.Write("cargo: upgrade save " + ex.Message);
								return;
							}
							GssiLog.Write("cargo: delivery vehicle upgrade " + c + "/" + u + " bought for " + price);
							OpenBench();
						}
					}
				};
				bench.Add(nativeItem);
			}
		}
		bench.Visible = true;
	}

	private void InsideBlips(int idx, int size)
	{
		foreach (Blip insideBlip in insideBlips)
		{
			if (insideBlip != null && insideBlip.Exists())
			{
				insideBlip.Delete();
			}
		}
		insideBlips.Clear();
		int num = -1;
		for (int i = 0; i < 22; i++)
		{
			if (num >= 0)
			{
				break;
			}
			if (Wh(i) != null)
			{
				num = i;
			}
		}
		if (worker != null && worker.Exists())
		{
			Blip blip = worker.AddBlip();
			blip.Sprite = BlipSprite.VIP;
			blip.Name = ((idx == num) ? SaleText("SRC_CRG_BLIP_L", "Лупе") : SaleText("SRC_CRG_BLIP", "Сотрудник склада"));
			blip.IsShortRange = true;
			insideBlips.Add(blip);
		}
		float[] array = CargoCore.WorkbenchSpot[size];
		Blip blip2 = BlipReg.Make(new Vector3(array[0], array[1], array[2]));
		blip2.Sprite = BlipSprite.BunkerVehicleWorkshop;
		blip2.Name = SaleText("WHOUSE_WB_BLP", "Верстак");
		blip2.IsShortRange = true;
		insideBlips.Add(blip2);
	}

	private void TickTutorial()
	{
		if (tutorialStep < 0 || Game.GameTime < tutorialAt)
		{
			return;
		}
		if (tutorialStep >= Tutorial.Length)
		{
			tutorialStep = -1;
			state.Data["cargo.tutorial"] = "1";
			try
			{
				save();
				return;
			}
			catch (Exception ex)
			{
				GssiLog.Write("cargo tutorial save: " + ex.Message);
				return;
			}
		}
		GTA.UI.Screen.ShowHelpText(SaleText(Tutorial[tutorialStep], TutorialFallback[tutorialStep]), 7000);
		tutorialStep++;
		tutorialAt = Game.GameTime + 7500;
	}

	private void SpawnBench(int size)
	{
		if (benchProp != null && benchProp.Exists())
		{
			benchProp.Delete();
		}
		benchProp = null;
		Model model = new Model("ex_prop_ex_toolchest_01");
		if (!model.IsInCdImage || !model.Request(2000))
		{
			GssiLog.Write("cargo: workbench model not loaded");
			return;
		}
		float[] array = CargoCore.WorkbenchProp[size];
		benchProp = World.CreateProp(model, new Vector3(array[0], array[1], array[2]), new Vector3(0f, 0f, array[3]), dynamic: false, placeOnGround: false);
		model.MarkAsNoLongerNeeded();
		if (benchProp != null)
		{
			benchProp.PositionNoOffset = new Vector3(array[0], array[1], array[2]);
			benchProp.IsPositionFrozen = true;
		}
	}

	private void ApplyDeliveryUpgrades(Vehicle v, int cat)
	{
		if (!(v == null) && v.Exists())
		{
			if (cat != 1)
			{
				Function.Call(Hash.SET_VEHICLE_STRONG, v.Handle, true);
			}
			Function.Call(Hash.SET_VEHICLE_DAMAGE_SCALE, v.Handle, CargoCore.HasUpgrade(state, cat, 0) ? 0.08f : 0.2f);
			if (cat == 0 && CargoCore.HasUpgrade(state, 0, 1))
			{
				Function.Call(Hash.SET_VEHICLE_TYRES_CAN_BURST, v.Handle, false);
			}
			if (cat == 2 && CargoCore.HasUpgrade(state, 2, 1))
			{
				Function.Call(Hash.MODIFY_VEHICLE_TOP_SPEED, v.Handle, 150f);
			}
		}
	}

	private void LeaveInterior()
	{
		if (benchProp != null && benchProp.Exists())
		{
			benchProp.Delete();
		}
		benchProp = null;
		bench.Visible = false;
		foreach (Blip insideBlip in insideBlips)
		{
			if (insideBlip != null && insideBlip.Exists())
			{
				insideBlip.Delete();
			}
		}
		insideBlips.Clear();
		tutorialStep = -1;
		if (worker != null && worker.Exists())
		{
			worker.Delete();
		}
		worker = null;
		insideIdx = -1;
		foreach (Prop crate in crates)
		{
			if (crate != null && crate.Exists())
			{
				crate.Delete();
			}
		}
		crates.Clear();
	}

	private void SpawnCrates(int idx)
	{
		foreach (Prop crate in crates)
		{
			if (crate != null && crate.Exists())
			{
				crate.Delete();
			}
		}
		crates.Clear();
		BusinessState businessState = Wh(idx);
		if (businessState == null)
		{
			return;
		}
		int size = CargoCore.SizeOf(idx);
		int num = Math.Min(businessState.Stock, CargoSlots.Count(size));
		string text = CargoSlots.Types(state, idx, businessState.Stock, rng);
		string text2 = null;
		for (int i = 0; i < num; i++)
		{
			Random random = new Random(idx * 7919 + i * 131 + text[i]);
			string text3 = CargoSlots.Model(size, i, text[i] - 97, random);
			for (int j = 0; j < 10; j++)
			{
				if (!(text3 == text2))
				{
					break;
				}
				if (CargoSlots.ForcedBig(size, i))
				{
					break;
				}
				text3 = CargoSlots.Model(size, i, text[i] - 97, random);
			}
			text2 = text3;
			Model model = new Model(text3);
			if (!model.IsInCdImage)
			{
				model = new Model("ex_prop_crate_closed_bc");
			}
			if (model.Request(2000))
			{
				Prop current = World.CreateProp(model, CargoSlots.Position(size, i), new Vector3(0f, 0f, CargoSlots.Heading(size, i)), dynamic: false, placeOnGround: false);
				model.MarkAsNoLongerNeeded();
				if (current != null)
				{
					current.PositionNoOffset = CargoSlots.Position(size, i);
					current.IsPositionFrozen = true;
					crates.Add(current);
				}
			}
		}
	}

	internal bool OpenRemote(int idx, bool sell)
	{
		if (Wh(idx) == null || screen.Active)
		{
			return false;
		}
		if (!sell)
		{
			OpenLaptop(idx);
			return true;
		}
		OpenScreen(idx);
		remoteScreen = screen.Active;
		return remoteScreen;
	}

	private void OpenScreen(int idx)
	{
		BusinessState businessState = Wh(idx);
		if (businessState == null)
		{
			return;
		}
		if (srcWh >= 0 || saleWh >= 0)
		{
			Notification.PostTicker("~r~Уже идёт другая операция с грузом.", isImportant: true);
			return;
		}
		int num = CargoCore.SizeOf(idx);
		Ped me = Game.Player.Character;
		me.Task.StandStill(-1);
		LaptopExtras.Set(state, businessState);
		screen.Open(CargoCore.Names[idx], CargoCore.Areas[idx], num, CargoCore.Capacity[num], businessState.Stock, state, (int n, long pay) => StartSale(idx, n, pay), delegate
		{
			if (me.Exists())
			{
				me.Task.ClearAll();
			}
		});
	}

	private void OpenLaptop(int idx)
	{
		BusinessState businessState = Wh(idx);
		if (businessState == null)
		{
			return;
		}
		int num = CargoCore.SizeOf(idx);
		int num2 = CargoCore.Capacity[num];
		laptop.Clear();
		laptop.Name = CargoCore.Names[idx];
		laptop.Add(new NativeItem("Запас: " + businessState.Stock + "/" + num2 + " ящиков", "Стоимость при продаже всего: $" + CargoCore.SellTotal(businessState.Stock).ToString("N0"))
		{
			Enabled = false
		});
		bool flag = srcWh >= 0 || saleWh >= 0;
		for (int j = 1; j <= 3; j++)
		{
			int i = j;
			NativeItem nativeItem = new NativeItem("Закупить " + i + ((i == 1) ? " ящик" : " ящика"), "Цена $" + CargoCore.SourceCost[i - 1].ToString("N0") + ". Нужно забрать груз (охрана!) и привезти на склад.");
			nativeItem.AltTitle = "$" + CargoCore.SourceCost[i - 1].ToString("N0");
			nativeItem.Enabled = !flag && businessState.Stock + i <= num2 && SourceWait(idx) == 0;
			nativeItem.Activated += delegate
			{
				StartSource(idx, i);
			};
			laptop.Add(nativeItem);
		}
		string key = "cargo.staff." + idx;
		bool flag2 = state.Data.ContainsKey(key);
		NativeItem nativeItem2 = new NativeItem(flag2 ? "Сотрудник ищет груз…" : "Отправить сотрудника за грузом", "$" + 7500L.ToString("N0") + ", 48 минут, привезёт 1–3 ящика");
		nativeItem2.Enabled = !flag2 && businessState.Stock < num2;
		nativeItem2.Activated += delegate
		{
			if (!ClickGuard.Allow("cargo-staff|" + idx)) return;
			state.Bank = Game.Player.Money;
			try
			{
				if (!CargoCore.TryOrderStaff(state, Wh(idx), save))
				{
					Notification.PostTicker("~r~Сотрудник сейчас не может принять заказ. Проверьте баланс и место на складе.", isImportant: true);
					return;
				}
			}
			catch (Exception ex)
			{
				GssiLog.Write("cargo staff order: " + ex.Message);
				Notification.PostTicker("~r~Не удалось сохранить заказ сотруднику.", isImportant: true);
				return;
			}
			Game.Player.Money = (int)state.Bank;
			staffEnd[idx] = Game.GameTime + 2880000;
			laptop.Visible = false;
			Notification.PostTicker("Сотрудник склада отправился за грузом.", isImportant: true);
		};
		laptop.Add(nativeItem2);

		int heat = WarehouseHeat.Heat(state, idx);
		laptop.Add(new NativeItem("Жара склада: " + heat + "/100" + (heat >= 60 ? "  — ОПАСНО" : ""), "Растёт от каждого завезённого ящика, спадает со временем. При 60+ полиция может устроить облаву.")
		{
			Enabled = false
		});
		float mk = WarehouseHeat.Market(state);
		int mkp = (int)Math.Round((mk - 1f) * 100f);
		laptop.Add(new NativeItem("Покупатели сегодня: " + (mkp >= 0 ? "+" : "") + mkp + "% к цене", "Настроение рынка меняется примерно раз в 48 минут. Продавайте, когда платят больше.")
		{
			Enabled = false
		});
		bool guarded = WarehouseHeat.Guarded(state, idx);
		NativeItem guardItem = new NativeItem(guarded ? "Охрана склада: нанята (уволить)" : "Нанять охрану склада", guarded ? ("Содержание $" + WarehouseHeat.GuardUpkeep.ToString("N0") + " каждые 48 минут. Жара растёт вдвое медленнее, при облаве без вас охрана в 2 из 3 случаев спасает товар.") : ("$" + WarehouseHeat.GuardHire.ToString("N0") + " сразу и $" + WarehouseHeat.GuardUpkeep.ToString("N0") + " каждые 48 минут. Жара растёт вдвое медленнее, при облаве без вас охрана в 2 из 3 случаев спасает товар."));
		if (!guarded) guardItem.AltTitle = "$" + WarehouseHeat.GuardHire.ToString("N0");
		guardItem.Activated += delegate
		{
			if (!ClickGuard.Allow("cargo-guard|" + idx)) return;
			Notification.PostTicker(WarehouseHeat.ToggleGuard(state, "cargo", "ceo_office", idx, CargoCore.Names[idx]), isImportant: true);
			try { save(); } catch { }
			OpenLaptop(idx);
		};
		if (WarehouseHeat.GuardsEnabled) laptop.Add(guardItem);
		laptop.Add(new NativeItem("Продажа — через ноутбук склада", "Три покупателя: весь груз, 50% или 20%.")
		{
			Enabled = false
		});

		int fetchCost = (int)CargoCore.SourceCost[2];
		NativeItem fetchItem = new NativeItem("Отправить рабочих за грузом", "$" + fetchCost.ToString("N0") + ". Водитель и охранник привезут 3 ящика — как ваша закупка на 3 ящика.");
		fetchItem.AltTitle = "$" + fetchCost.ToString("N0");
		fetchItem.Enabled = businessState.Stock + 3 <= num2;
		fetchItem.Activated += delegate
		{
			if (!ClickGuard.Allow("cargo-fetch|" + idx)) return;
			if (!BusinessBank.Need("ceo_office", fetchCost)) { Notification.PostTicker("~r~Не хватает денег.", isImportant: true); return; }
			string cdw = DispatchCooldown.Wait(state, businessState);
			if (cdw != null) { Notification.PostTicker("~r~" + cdw, isImportant: true); return; }
			string err = NpcDelivery.Instance.Fetch(state, "ceo_office", "спецгруз 3 ящ. (" + CargoCore.Names[idx] + ")", Entrances[idx], "cargo:" + businessState.Id + ":3");
			if (err != null) { Notification.PostTicker("~r~" + err, isImportant: true); return; }
			DispatchCooldown.Mark(state, businessState);
			GssiLedger.Expense("ceo_office", fetchCost, "Рабочие за грузом");
			laptop.Visible = false;
		};
		laptop.Add(fetchItem);

		string[] buyerNames = { "весь груз", "50%", "20%" };
		for (int b = 0; b < 3; b++)
		{
			int bi = b;
			if (!CargoScreen.Offered(businessState.Stock, bi)) continue;
			int cr = CargoScreen.Crates(businessState.Stock, bi);
			long pay = (long)(CargoScreen.Pay(businessState.Stock, bi) * WarehouseHeat.Market(state));
			NativeItem ci = new NativeItem("Доставить курьером: " + buyerNames[bi] + " (" + cr + " ящ.)", "Груз везёт ваш офисный работник, спереди и сзади машины охраны. Доставка всегда доходит. Вы получите $" + (pay * (100 - NpcDelivery.FeePercent) / 100).ToString("N0") + " (рабочим — зарплата и премия).");
			ci.AltTitle = "$" + (pay * (100 - NpcDelivery.FeePercent) / 100).ToString("N0");
			ci.Enabled = !flag;
			ci.Activated += delegate
			{
				if (!ClickGuard.Allow("cargo-courier|" + idx + "|" + bi)) return;
				BusinessState wh = Wh(idx);
				if (wh == null || wh.Stock < cr) return;
				string err = NpcDelivery.Instance.Start(state, "ceo_office", "спецгруз " + cr + " ящ. (" + CargoCore.Names[idx] + ")", Entrances[idx], pay, "mule");
				if (err != null) { Notification.PostTicker("~r~" + err, isImportant: true); return; }
				try { CargoCore.CommitStockChange(wh, -cr, save); } catch { }
				laptop.Visible = false;
			};
			laptop.Add(ci);
		}
		if (state.Data.TryGetValue("cargo.special.offer", out var value) && int.TryParse(value, out var result) && result >= 0 && result < CargoCore.SpecialNames.Length)
		{
			NativeItem nativeItem3 = new NativeItem("Особый предмет: " + CargoCore.SpecialNames[result], "Дороже обычной закупки, продаётся отдельно за большие деньги. Привезите его на склад.");
			nativeItem3.AltTitle = "$" + CargoCore.SpecialCosts[result].ToString("N0");
			nativeItem3.Enabled = !flag && SourceWait(idx) == 0;
			int t = result;
			nativeItem3.Activated += delegate
			{
				StartSource(idx, 1, t);
			};
			laptop.Add(nativeItem3);
		}
		List<int> list = CargoCore.SpecialItems(state, idx);
		if (list.Count > 0)
		{
			List<string> list2 = new List<string>();
			foreach (int item in list)
			{
				list2.Add(CargoCore.SpecialNames[item]);
			}
			NativeItem nativeItem4 = new NativeItem("Продать особые предметы (" + list.Count + ")", string.Join(", ", list2.ToArray()) + ". Одна машина, покупатель особых предметов.");
			nativeItem4.AltTitle = "$" + CargoCore.SpecialValue(list).ToString("N0");
			nativeItem4.Enabled = !flag && specVeh == null;
			nativeItem4.Activated += delegate
			{
				StartSpecialSale(idx);
			};
			laptop.Add(nativeItem4);
		}
		laptop.Visible = true;
	}

	private void AddUpgrade(string title, string key, long price, string about)
	{
		bool flag = state.Data.ContainsKey(key);
		NativeItem nativeItem = new NativeItem((flag ? "[куплено] " : "Улучшение: ") + title, about);
		nativeItem.AltTitle = (flag ? "" : ("$" + price.ToString("N0")));
		nativeItem.Enabled = !flag;
		nativeItem.Activated += delegate
		{
			if (!state.Data.ContainsKey(key))
			{
				if (Game.Player.Money < price)
				{
					Notification.PostTicker("~r~Не хватает денег.", isImportant: true);
				}
				else
				{
					int money = Game.Player.Money;
					Game.Player.Money = (int)(money - price);
					state.Data[key] = "1";
					try
					{
						save();
					}
					catch (Exception ex)
					{
						state.Data.Remove(key);
						Game.Player.Money = money;
						GssiLog.Write("cargo upgrade save: " + ex.Message);
						return;
					}
					laptop.Visible = false;
					Notification.PostTicker(title + ": куплено.", isImportant: true);
				}
			}
		};
		laptop.Add(nativeItem);
	}

	private void UpdateStaff()
	{
		int gameTime = Game.GameTime;
		if (!staffLoaded)
		{
			staffLoaded = true;
			for (int i = 0; i < 22; i++)
			{
				if (state.Data.TryGetValue("cargo.staff." + i, out var value) && int.TryParse(value, out var result))
				{
					staffEnd[i] = gameTime + Math.Max(0, result);
				}
			}
		}
		List<int> list = new List<int>();
		foreach (KeyValuePair<int, int> item in staffEnd)
		{
			if (gameTime >= item.Value)
			{
				list.Add(item.Key);
			}
		}
		foreach (int item2 in list)
		{
			BusinessState businessState = Wh(item2);
			if (businessState == null)
			{
				staffEnd.Remove(item2);
				continue;
			}
			if (rng.Next(100) == 0)
			{
				int num = rng.Next(CargoCore.SpecialNames.Length);
				List<int> list2 = CargoCore.SpecialItems(state, item2);
				list2.Add(num);
				CargoCore.SetSpecialItems(state, item2, list2);
				state.Data.Remove("cargo.staff." + item2);
				state.Data["cargo.mixed.unlocked"] = "1";
				try
				{
					save();
				}
				catch (Exception ex)
				{
					GssiLog.Write("cargo staff special save: " + ex.Message);
				}
				staffEnd.Remove(item2);
				GssiNotify.Job("Рабочий · Склад " + CargoCore.Names[item2], "привёз особый предмет — " + CargoCore.SpecialNames[num]);
				GssiLog.Write("cargo: staff brought special item " + num + " to " + item2);
				continue;
			}
			int num2 = rng.Next(11);
			string key = "cargo.goods.level." + num2;
			string value2;
			bool flag = state.Data.TryGetValue(key, out value2);
			CargoCore.RecordSourcedGoods(state, num2);
			int num3;
			try
			{
				num3 = CargoCore.DeliverStaffOrder(state, businessState, CargoCore.StaffCrates(rng.Next(100)), save);
			}
			catch (Exception ex)
			{
				if (flag)
				{
					state.Data[key] = value2;
				}
				else
				{
					state.Data.Remove(key);
				}
				staffEnd[item2] = gameTime + 5000;
				GssiLog.Write("cargo staff delivery: " + ex.Message);
				continue;
			}
			staffEnd.Remove(item2);
			state.Data["cargo.mixed.unlocked"] = "1";
			try
			{
				save();
			}
			catch (Exception ex)
			{
				GssiLog.Write("cargo mixed goods unlock save: " + ex.Message);
			}
			GssiLog.Write("cargo: staff brought " + num3 + " to " + item2);
			GssiNotify.Job("Рабочий · Склад " + CargoCore.Names[item2], "привёз " + num3 + " ящ., запас " + businessState.Stock);
			if (insideIdx == item2)
			{
				SpawnCrates(item2);
			}
		}
	}

	private void SaveTimers()
	{
		if (state == null)
		{
			return;
		}
		int gameTime = Game.GameTime;
		foreach (KeyValuePair<int, int> item in staffEnd)
		{
			state.Data["cargo.staff." + item.Key] = Math.Max(0, item.Value - gameTime).ToString();
		}
		if (mixedTimerLoaded)
		{
			state.Data["cargo.mixed.cooldownMs"] = Math.Max(0, mixedReadyAt - gameTime).ToString();
		}
		if (staffEnd.Count > 0 || mixedTimerLoaded)
		{
			save();
		}
	}

	public string MixedGoodsStatus(PlayerState s)
	{
		state = s;
		LoadMixedTimer();
		if (OwnedIndices(s).Count == 0 || !s.Data.ContainsKey("cargo.mixed.unlocked"))
		{
			return (OwnedIndices(s).Count == 0) ? "Нужен склад особого груза, и сотрудник склада должен сходить за грузом." : "Дождитесь, пока сотрудник склада вернётся с грузом.";
		}
		if (mixedTruck != null)
		{
			return "Доставка смешанных товаров уже выполняется.";
		}
		int num = mixedReadyAt - Game.GameTime;
		if (num > 0)
		{
			return "Следующая партия будет готова через " + num / 60000 + ":" + (num / 1000 % 60).ToString("00") + ".";
		}
		return null;
	}

	public bool StartMixedGoods(PlayerState s)
	{
		string text = MixedGoodsStatus(s);
		if (text != null)
		{
			Notification.PostTicker("~r~Экспорт недоступен:~s~ " + text, isImportant: true);
			return false;
		}
		List<int> list = OwnedIndices(s);
		if (list.Count == 0)
		{
			return false;
		}
		int num = list[rng.Next(list.Count)];
		Vector3 nextPositionOnStreet = World.GetNextPositionOnStreet(Entrances[num]);
		Model model = new Model(VehicleHash.Flatbed);
		if (!model.Request(3000))
		{
			return false;
		}
		mixedTruck = World.CreateVehicle(model, nextPositionOnStreet);
		MissionCar.Mark(mixedTruck);
		model.MarkAsNoLongerNeeded();
		if (mixedTruck == null || !mixedTruck.Exists())
		{
			return false;
		}
		mixedTruck.IsPersistent = true;
		Blip blip = mixedTruck.AddBlip();
		if (blip != null)
		{
			blip.Color = BlipColor.Blue;
			blip.Name = "Смешанные товары";
		}
		Model model2 = new Model("ex_prop_crate_closed_bc");
		if (model2.Request(2000))
		{
			mixedCrate = World.CreateProp(model2, mixedTruck.Position, dynamic: false, placeOnGround: false);
			model2.MarkAsNoLongerNeeded();
			if (mixedCrate != null)
			{
				Function.Call(Hash.ATTACH_ENTITY_TO_ENTITY, mixedCrate, mixedTruck, 0, 0f, -1.2f, 0.72f, 0f, 0f, 0f, false, false, false, false, 2, true);
			}
		}
		mixedBlip = BlipReg.Make(MixedDrop);
		mixedBlip.Color = BlipColor.Yellow;
		mixedBlip.ShowRoute = true;
		mixedBlip.Name = "Терминал";
		mixedDeadline = Game.GameTime + 1200000;
		Notification.PostTicker("~b~Экспорт смешанных товаров:~s~ Flatbed ждёт у склада " + CargoCore.Names[num] + ". Доставьте его в Терминал.", isImportant: true);
		GssiLog.Write("cargo: mixed goods started at warehouse " + num);
		return true;
	}

	private void LoadMixedTimer()
	{
		if (!mixedTimerLoaded && state != null)
		{
			mixedTimerLoaded = true;
			int result = 0;
			if (state.Data.TryGetValue("cargo.mixed.cooldownMs", out var value))
			{
				int.TryParse(value, out result);
			}
			mixedReadyAt = Game.GameTime + Math.Max(0, result);
		}
	}

	private void UpdateMixedGoods()
	{
		LoadMixedTimer();
		if (mixedTruck == null)
		{
			return;
		}
		if (!mixedTruck.Exists() || mixedTruck.IsDead || Game.GameTime > mixedDeadline)
		{
			EndMixedGoods(success: false);
			return;
		}
		if (mixedTruck.Position.DistanceTo(MixedDrop) < 40f)
		{
			World.DrawMarker(MarkerType.Cylinder, MixedDrop - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(5f, 5f, 1f), Color.FromArgb(120, 240, 200, 80));
		}
		if (mixedTruck.Position.DistanceTo(MixedDrop) < 7f && mixedTruck.Speed < 2f)
		{
			EndMixedGoods(success: true);
		}
	}

	private void EndMixedGoods(bool success)
	{
		if (success)
		{
			long bank = state.Bank;
			long num = Math.Min(2147483647L, (long)Game.Player.Money + 50000L);
			state.Bank = num;
			mixedReadyAt = Game.GameTime + 2880000;
			state.Data["cargo.mixed.cooldownMs"] = 2880000.ToString();
			try
			{
				save();
			}
			catch (Exception ex)
			{
				state.Bank = bank;
				mixedReadyAt = Game.GameTime;
				state.Data["cargo.mixed.cooldownMs"] = "0";
				GssiLog.Write("cargo mixed goods payout save: " + ex.Message);
				Notification.PostTicker("~r~Не удалось сохранить доставку. Повторите въезд в точку.", isImportant: true);
				return;
			}
			Game.Player.Money = (int)num;
			Notification.PostTicker("~g~Смешанные товары доставлены:~s~ $50,000.", isImportant: true);
		}
		else
		{
			Notification.PostTicker("~r~Экспорт смешанных товаров провален.", isImportant: true);
		}
		if (mixedBlip != null && mixedBlip.Exists())
		{
			mixedBlip.Delete();
		}
		if (mixedCrate != null && mixedCrate.Exists())
		{
			mixedCrate.Delete();
		}
		if (mixedTruck != null && mixedTruck.Exists())
		{
			mixedTruck.IsPersistent = false;
			mixedTruck.MarkAsNoLongerNeeded();
		}
		mixedTruck = null;
		mixedCrate = null;
		mixedBlip = null;
	}

	private void StartSource(int idx, int n)
	{
		StartSource(idx, n, -1);
	}

	private static Vector3 BuyAnchor(int loc)
	{
		Vector3 vector = CargoBuyData.Anchor[loc];
		if (vector == Vector3.Zero && CargoBuyData.Crates[loc].Length > 0)
		{
			vector = CargoBuyData.Crates[loc][0];
		}
		return vector;
	}

	private Vector3 BuyCrate(int loc, int i)
	{
		Vector3[] array = CargoBuyData.Crates[loc];
		if (array.Length == 0)
		{
			return BuyAnchor(loc) + new Vector3(1.5f * (float)i, 0f, 0f);
		}
		return array[(srcCrateOffset + i) % array.Length];
	}

	private void StartSource(int idx, int n, int special)
	{
		long num = ((special >= 0) ? CargoCore.SpecialCosts[special] : CargoCore.SourceCost[n - 1]);
		int num2 = SourceWait(idx);
		if (num2 > 0)
		{
			Notification.PostTicker("~r~Следующая закупка через " + num2 / 60000 + ":" + (num2 / 1000 % 60).ToString("00") + ".", isImportant: true);
			return;
		}
		if (!BusinessBank.Need("ceo_office", num))
		{
			Notification.PostTicker("~r~Не хватает денег.", isImportant: true);
			return;
		}
		if (!ClickGuard.Allow("cargo-source|" + idx)) return;
		GssiLedger.Expense("ceo_office", num, "Закупка спецгруза");
		laptop.Visible = false;
		srcWh = idx;
		srcCrates = n;
		srcStage = 1;
		srcSpecial = special;
		srcType = rng.Next(11);
		sourceSaveRetryAt = 0;
		state.Data.TryGetValue("cargo.buy.hist", out var value);
		srcVariant = CargoCore.PickBuyVariant(value, rng);
		state.Data["cargo.buy.hist"] = CargoCore.PushSaleHistory(value, srcVariant);
		srcLoc = CargoCore.PickBuyLocation(srcVariant, rng);
		srcPoint = BuyAnchor(srcLoc);
		srcCrateOffset = rng.Next(1000);
		srcDeadline = Game.GameTime + 900000;
		srcDelivered = 0;
		srcSpawned = false;
		srcCarrying = false;
		srcTwistDone = false;
		srcRevealed = false;
		srcTwistAt = 0;
		srcCargoIndex = 0;
		srcWantedCap = ((srcVariant == 6 || srcVariant == 7 || srcVariant == 8 || srcVariant == 12 || srcVariant == 17 || srcVariant == 18) ? 3 : 0);
		srcTrips = ((SrcKind[srcVariant] == 1 || SrcKind[srcVariant] == 2) ? 1 : n);
		SetSourceBlip(srcPoint, srcVariant == 16 || srcVariant == 15, "Груз СекьюроСерв");
		GssiLog.Write("cargo: source " + n + " for " + idx + " variant " + srcVariant + " loc " + srcLoc + " at " + srcPoint);
		CargoScreen.Add(state, "buyTries", 1L);
		Notification.PostTicker("~b~СекьюроСерв~s~: груз оплачен ($" + num.ToString("N0") + "): " + ((special >= 0) ? CargoCore.SpecialNames[special] : CargoCore.GoodsNames[srcType]) + ".", isImportant: true);
		Assistant(SrcIntro[srcVariant], SrcIntroRu[srcVariant]);
		PaCall(CargoCore.SourceCall(srcVariant, special, FemaleAssistant(), rng.Next(6)), 4000);
		if (srcTrips > 1)
		{
			Assistant("BYCB_TXTMSG20", "У нас не хватает помощников, чтобы унести все ящики разом. Придётся сделать несколько ходок.");
		}
	}

	private void SetSourceBlip(Vector3 at, bool area, string name)
	{
		if (srcBlip != null && srcBlip.Exists())
		{
			srcBlip.Delete();
		}
		if (area)
		{
			srcBlip = BlipReg.Make(at, 150f);
			srcBlip.Color = BlipColor.Yellow;
			srcBlip.Alpha = 110;
			Function.Call(Hash.SET_NEW_WAYPOINT, at.X, at.Y);
		}
		else
		{
			srcBlip = BlipReg.Make(at);
			srcBlip.Color = BlipColor.Green;
			srcBlip.ShowRoute = true;
		}
		srcBlip.Name = name;
	}

	private Ped SrcGuard(Model m, Vector3 at, bool attack, WeaponHash gun)
	{
		Ped ped = World.CreatePed(m, at, rng.Next(360));
		if (ped == null)
		{
			return null;
		}
		ped.Weapons.Give(gun, 400, equipNow: true, isAmmoLoaded: true);
		ped.RelationshipGroup = Game.GenerateHash("HATES_PLAYER");
		if (attack)
		{
			ped.Task.Combat(Game.Player.Character);
		}
		else
		{
			ped.Task.GuardCurrentPosition();
		}
		Blip blip = ped.AddBlip();
		if (blip != null)
		{
			blip.Color = BlipColor.Red;
			blip.Scale = 0.7f;
		}
		guards.Add(ped);
		return ped;
	}

	private void SrcGuards(string model, Vector3 centre, int count, float radius, bool attack)
	{
		Model m = new Model(model);
		if (!m.Request(3000))
		{
			return;
		}
		for (int i = 0; i < count; i++)
		{
			Vector3 at = centre + new Vector3((float)(rng.NextDouble() * 2.0 * (double)radius - (double)radius), (float)(rng.NextDouble() * 2.0 * (double)radius - (double)radius), 0f);
			if (World.GetGroundHeight(new Vector3(at.X, at.Y, centre.Z + 5f), out var height))
			{
				at.Z = height;
			}
			SrcGuard(m, at, attack, (i % 3 == 0) ? WeaponHash.AssaultRifle : WeaponHash.MicroSMG);
		}
		m.MarkAsNoLongerNeeded();
	}

	private void SrcCarAttack(string car, string ped, int cars)
	{
		Ped character = Game.Player.Character;
		Model model = new Model(car);
		Model model2 = new Model(ped);
		if (!model.Request(3000) || !model2.Request(3000))
		{
			return;
		}
		for (int i = 0; i < cars; i++)
		{
			Vector3 nextPositionOnStreet = World.GetNextPositionOnStreet(character.Position + new Vector3((float)(rng.NextDouble() * 240.0 - 120.0), (float)(rng.NextDouble() * 240.0 - 120.0), 0f));
			Vehicle vehicle = World.CreateVehicle(model, nextPositionOnStreet);
			if (vehicle == null)
			{
				continue;
			}
			saleEnemyCars.Add(vehicle);
			for (int j = -1; j <= 1; j++)
			{
				Ped ped2 = vehicle.CreatePedOnSeat((VehicleSeat)j, model2);
				if (!(ped2 == null))
				{
					ped2.Weapons.Give(WeaponHash.MicroSMG, 400, equipNow: true, isAmmoLoaded: true);
					ped2.RelationshipGroup = Game.GenerateHash("HATES_PLAYER");
					ped2.Task.Combat(character);
					Blip blip = ped2.AddBlip();
					if (blip != null)
					{
						blip.Color = BlipColor.Red;
						blip.Scale = 0.7f;
					}
					guards.Add(ped2);
				}
			}
		}
		model.MarkAsNoLongerNeeded();
		model2.MarkAsNoLongerNeeded();
	}

	private void SrcSpawnCrates(Vector3[] at)
	{
		Model model = new Model((srcSpecial >= 0) ? "ex_prop_crate_closed_bc" : "ex_prop_crate_closed_bc");
		if (!model.Request(3000))
		{
			return;
		}
		foreach (Vector3 position in at)
		{
			Prop prop = World.CreateProp(model, position, dynamic: false, placeOnGround: true);
			if (!(prop == null))
			{
				Blip blip = prop.AddBlip();
				if (blip != null)
				{
					blip.Color = BlipColor.Green;
					blip.Name = "Груз";
					blip.Scale = 0.8f;
				}
				srcProps.Add(prop);
			}
		}
		model.MarkAsNoLongerNeeded();
	}

	private Vector3[] SrcCratePositions()
	{
		int num = srcTrips - srcDelivered;
		Vector3[] array = new Vector3[num];
		for (int i = 0; i < num; i++)
		{
			ref Vector3 reference = ref array[i];
			reference = BuyCrate(srcLoc, i);
		}
		return array;
	}

	private Vehicle SrcCargoVehicle(string model, Vector3 at, float heading, string driverModel, bool moving)
	{
		Model model2 = new Model(model);
		if (!model2.Request(4000))
		{
			return null;
		}
		Vehicle vehicle = World.CreateVehicle(model2, at, heading);
		if (driverModel == null) MissionCar.Mark(vehicle);
		model2.MarkAsNoLongerNeeded();
		if (vehicle == null)
		{
			return null;
		}
		vehicle.IsPersistent = true;
		if (!vehicle.Model.IsBoat && !vehicle.Model.IsHelicopter)
		{
			vehicle.PlaceOnGround();
		}
		srcVehs.Add(vehicle);
		if (driverModel != null)
		{
			Model model3 = new Model(driverModel);
			if (model3.Request(3000))
			{
				Ped ped = vehicle.CreatePedOnSeat(VehicleSeat.Driver, model3);
				Ped ped2 = (vehicle.Model.IsHelicopter ? null : vehicle.CreatePedOnSeat(VehicleSeat.Passenger, model3));
				model3.MarkAsNoLongerNeeded();
				Ped[] array = new Ped[2] { ped, ped2 };
				foreach (Ped ped3 in array)
				{
					if (!(ped3 == null))
					{
						ped3.Weapons.Give(WeaponHash.MicroSMG, 300, equipNow: false, isAmmoLoaded: true);
						ped3.RelationshipGroup = Game.GenerateHash("HATES_PLAYER");
						guards.Add(ped3);
					}
				}
				if (ped != null && moving)
				{
					if (vehicle.Model.IsHelicopter)
					{
						Function.Call(Hash.SET_HELI_BLADES_FULL_SPEED, vehicle.Handle);
						Vector3 vector = vehicle.Position + vehicle.ForwardVector * 1500f;
						Function.Call(Hash.TASK_HELI_MISSION, ped.Handle, vehicle.Handle, 0, 0, vector.X, vector.Y, vector.Z + 60f, 4, 20f, 10f, -1f, 60, 60, -1f, 128);
					}
					else
					{
						Function.Call(Hash.SET_VEHICLE_AVOID_PLAYER_VEHICLE_RIOT_VAN_MISSION, vehicle.Handle);
						Function.Call(Hash.TASK_VEHICLE_MISSION, ped.Handle, vehicle.Handle, 0, 1, 10f, 22713, -1f, -1f, false);
					}
				}
			}
		}
		Blip blip = vehicle.AddBlip();
		if (blip != null)
		{
			blip.Color = BlipColor.Green;
			blip.Name = "Груз";
		}
		return vehicle;
	}

	private void SpawnSourceSetup()
	{
		srcSpawned = true;
		Ped character = Game.Player.Character;
		Vector3 vector = BuyCrate(srcLoc, 0);
		switch (srcVariant)
		{
		case 0:
			SrcCargoVehicle("speedo", vector, rng.Next(360), null, moving: false);
			SrcGuards("G_M_Y_MexGoon_01", vector, 3, 8f, attack: false);
			break;
		case 2:
			SrcSpawnCrates(SrcCratePositions());
			break;
		case 3:
			SrcCargoVehicle("speedo", World.GetNextPositionOnStreet(srcPoint), 0f, "G_M_Y_MexGoon_02", moving: true);
			break;
		case 4:
			SrcCargoVehicle("mule", vector, rng.Next(360), null, moving: false);
			SrcGuards("G_M_Y_Lost_01", vector + new Vector3(7f, 0f, 0f), 4, 4f, attack: false);
			SrcGuards("G_M_Y_MexGoon_01", vector - new Vector3(7f, 0f, 0f), 4, 4f, attack: false);
			break;
		case 5:
		case 8:
			SrcSpawnCrates(SrcCratePositions());
			break;
		case 6:
			SrcCargoVehicle("policet", vector, rng.Next(360), null, moving: false);
			break;
		case 7:
		{
			Vehicle vehicle = SrcCargoVehicle("policet", World.GetNextPositionOnStreet(srcPoint), 0f, "S_M_Y_Cop_01", moving: true);
			break;
		}
		case 9:
			SrcSpawnCrates(SrcCratePositions());
			SrcGuards(HideoutGang[Math.Max(0, Math.Min(4, srcLoc - 30))], vector, 8, 12f, attack: false);
			break;
		case 10:
		case 11:
			srcHeli = SrcCargoVehicle((srcVariant == 10) ? "frogger" : "valkyrie", srcPoint + new Vector3(0f, 0f, 70f), 0f, "S_M_Y_BlackOps_01", moving: true);
			if (srcHeli != null && srcHeli.AttachedBlip != null)
			{
				srcHeli.AttachedBlip.Sprite = BlipSprite.Helicopter;
				srcHeli.AttachedBlip.Color = BlipColor.Red;
			}
			Notification.PostTicker(SaleText("BYCB_CLT_CNT3", "Уничтожьте ~a~.").Replace("~a~", SaleText("BYCB_HELI", "вертолёт")), isImportant: true);
			break;
		case 12:
			SrcSpawnCrates(SrcCratePositions());
			SrcGuards("S_M_Y_Cop_01", vector, 4, 10f, attack: false);
			Game.Player.WantedLevel = Math.Max(Game.Player.WantedLevel, 3);
			break;
		case 13:
		{
			Model model3 = new Model("G_M_Y_SalvaGoon_01");
			if (!model3.Request(3000))
			{
				break;
			}
			Vector3 nextPositionOnStreet = World.GetSafeCoordForPed(srcPoint + new Vector3(40f, 40f, 0f));
			if (nextPositionOnStreet == Vector3.Zero)
			{
				nextPositionOnStreet = srcPoint;
			}
			Ped ped2 = World.CreatePed(model3, nextPositionOnStreet);
			model3.MarkAsNoLongerNeeded();
			if (ped2 != null)
			{
				ped2.RelationshipGroup = Game.GenerateHash("HATES_PLAYER");
				ped2.Weapons.Give(WeaponHash.Pistol, 100, equipNow: false, isAmmoLoaded: true);
				ped2.Task.FleeFrom(character);
				Blip blip = ped2.AddBlip();
				if (blip != null)
				{
					blip.Color = BlipColor.Red;
					blip.Name = "Вор";
				}
				srcTargets.Add(ped2);
			}
			break;
		}
		case 14:
		case 15:
		{
			SrcSpawnCrates(SrcCratePositions());
			if (srcVariant != 15)
			{
				break;
			}
			Model model2 = new Model("G_M_Y_MexGoon_03");
			if (!model2.Request(3000))
			{
				break;
			}
			for (int i = 0; i < 4; i++)
			{
				Ped ped = World.CreatePed(model2, vector + new Vector3((float)(rng.NextDouble() * 12.0 - 6.0), (float)(rng.NextDouble() * 12.0 - 6.0), 0f));
				if (ped != null)
				{
					ped.Kill();
					ped.MarkAsNoLongerNeeded();
				}
			}
			model2.MarkAsNoLongerNeeded();
			break;
		}
		case 16:
			SrcCargoVehicle("speedo", vector, rng.Next(360), null, moving: false);
			if (srcVehs.Count > 0 && srcVehs[0].AttachedBlip != null)
			{
				srcVehs[0].AttachedBlip.Alpha = 0;
			}
			break;
		case 17:
		{
			Model model4 = new Model("A_M_M_Business_01");
			Model m = new Model("S_M_M_HighSec_01");
			if (!model4.Request(3000) || !m.Request(3000))
			{
				break;
			}
			for (int i = 0; i < 2; i++)
			{
				Vector3 nextPositionOnStreet = BuyCrate(srcLoc, i);
				Ped ped2 = World.CreatePed(model4, nextPositionOnStreet);
				if (!(ped2 == null))
				{
					ped2.RelationshipGroup = Game.GenerateHash("HATES_PLAYER");
					ped2.Task.Cower(-1);
					Blip blip = ped2.AddBlip();
					if (blip != null)
					{
						blip.Color = BlipColor.Red;
						blip.Name = "Цель";
					}
					srcTargets.Add(ped2);
					for (int j = 0; j < 2; j++)
					{
						SrcGuard(m, nextPositionOnStreet + new Vector3(1.5f * (float)(j + 1), 1f, 0f), attack: false, WeaponHash.Pistol);
					}
				}
			}
			model4.MarkAsNoLongerNeeded();
			m.MarkAsNoLongerNeeded();
			break;
		}
		case 18:
		{
			Model model = new Model("dinghy");
			if (model.Request(3000))
			{
				float heading;
				Vector3 nextPositionOnStreet = SpawnSpots.Car(character.Position, out heading);
				Vehicle vehicle2 = World.CreateVehicle(model, OnWater(srcPoint));
				if (vehicle2 != null)
				{
					vehicle2.IsPersistent = true;
					saleEnemyCars.Add(vehicle2);
					Blip blip = vehicle2.AddBlip();
					if (blip != null)
					{
						blip.Sprite = BlipSprite.Boat;
						blip.Color = BlipColor.White;
						blip.Name = "Dinghy";
					}
				}
				model.MarkAsNoLongerNeeded();
			}
			GTA.UI.Screen.ShowHelpText(SaleText("BYCB_DINGHY", "На радаре отмечена лодка Dinghy — на ней можно выйти в море."), 8000);
			for (int i = 0; i < 2; i++)
			{
				Vehicle vehicle = SrcCargoVehicle("tropic", OnWater(BuyCrate(srcLoc, i)), 0f, "G_M_M_MexBoss_01", moving: false);
				if (vehicle != null && vehicle.AttachedBlip != null)
				{
					vehicle.AttachedBlip.Color = BlipColor.Red;
				}
			}
			Game.Player.WantedLevel = Math.Min(Game.Player.WantedLevel, 3);
			break;
		}
		case 19:
		{
			srcCargoIndex = rng.Next(3);
			for (int i = 0; i < 3; i++)
			{
				Vector3 nextPositionOnStreet = World.GetNextPositionOnStreet(srcPoint + new Vector3((float)(rng.NextDouble() * 300.0 - 150.0), (float)(rng.NextDouble() * 300.0 - 150.0), 0f));
				SrcCargoVehicle("speedo", nextPositionOnStreet, 0f, "G_M_Y_MexGoon_02", moving: true);
			}
			GTA.UI.Screen.ShowHelpText(SaleText("BYCB_MMVHELP", "Груз в одной из машин. Подъезжайте к каждой вплотную, чтобы узнать, внутри ли товар."), 9000);
			break;
		}
		}
		if ((SrcKind[srcVariant] == 2 || SrcKind[srcVariant] == 3 || SrcKind[srcVariant] == 4) && srcBlip != null && srcBlip.Exists())
		{
			srcBlip.Delete();
			srcBlip = null;
		}
		GssiLog.Write("cargo: source setup variant " + srcVariant + " vehicles " + srcVehs.Count + " crates " + srcProps.Count + " guards " + guards.Count);
	}

	private void SourceToWarehouse(string what)
	{
		srcStage = 2;
		SetSourceBlip(Entrances[srcWh], area: false, "Склад");
		srcBlip.Color = BlipColor.Yellow;
		Notification.PostTicker(SaleText("BYCB_CLT_DEL0", "Отвезите ~a~ на ~y~склад.").Replace("~a~", what).Replace("~HUD_COLOUR_YELLOW~", "~y~"), isImportant: true);
		if (!srcRevealed)
		{
			srcRevealed = true;
			Assistant("BYCB_TXTMSG30", "Нашли! Пора везти домой.");
		}
	}

	private void SourceTaken()
	{
		if (!srcTwistDone)
		{
			srcTwistDone = true;
			switch (srcVariant)
			{
			case 5:
				SrcCarAttack("cavalcade", "G_M_Y_MexGoon_01", 2);
				Assistant("BYCB_TXTMSG11", "Это засада, продавец нас сдал. Уходите оттуда, быстро!");
				break;
			case 14:
				SrcGuards("G_M_Y_Korean_01", Game.Player.Character.Position, 6, 18f, attack: true);
				Assistant("BYCB_TXTMSG16", "Это ловушка! Спокойно, груз настоящий — забирайте и уходите.");
				break;
			case 15:
				SrcCarAttack("baller", "G_M_Y_SalvaGoon_01", 2);
				break;
			case 8:
				Game.Player.WantedLevel = 3;
				Assistant("BYCB_TXTMSG31", "Полиция! Видимо, следили за сбросом. Оторвитесь: на склад их приводить нельзя.");
				break;
			case 6:
			case 7:
				Game.Player.WantedLevel = 3;
				Assistant("BYCB_TXTMSG34", "Сначала оторвитесь от полиции, потом возвращайтесь на склад.");
				break;
			case 2:
				srcTwistAt = Game.GameTime + 20000;
				break;
			}
		}
	}

	private void UpdateSource()
	{
		if (srcWh < 0)
		{
			return;
		}
		Ped character = Game.Player.Character;
		if (character.IsDead || Game.GameTime > srcDeadline)
		{
			EndSource(ok: false, character.IsDead ? "Франклин погиб" : SaleText("BYCB_NODEL2", "Груз не забран"));
			return;
		}
		int num = SrcKind[srcVariant];
		if (srcTwistAt > 0 && Game.GameTime > srcTwistAt)
		{
			srcTwistAt = 0;
			SrcCarAttack("granger", "G_M_Y_Lost_01", 2);
			Assistant("BYCB_TXTMSG10", "Нельзя больше держать товар под открытым небом. Возвращайтесь на склад как можно скорее!");
		}
		if (srcStage == 1)
		{
			float num2 = character.Position.DistanceTo(srcPoint);
			if (!srcSpawned)
			{
				if (!(num2 < ((num == 2 || num == 3) ? 300f : 200f)))
				{
					return;
				}
				SpawnSourceSetup();
			}
			if (srcVariant == 1 && !srcTwistDone && num2 < 25f)
			{
				srcTwistDone = true;
				int num3 = srcLoc;
				for (int i = 0; i < 30; i++)
				{
					if (srcLoc != num3)
					{
						break;
					}
					srcLoc = GlobalLocs[rng.Next(GlobalLocs.Length)];
				}
				srcPoint = BuyAnchor(srcLoc);
				SetSourceBlip(srcPoint, area: false, "Груз СекьюроСерв");
				Assistant("BYCB_TXTMSG2", "Продавец испугался. Он едет на запасное место — перестраиваю ваш GPS.");
				srcVariant = 0;
				srcSpawned = false;
				return;
			}
			if (srcVariant == 16 && srcVehs.Count > 0 && srcVehs[0].Exists())
			{
				GTA.UI.Screen.ShowSubtitle("Трекер: " + (int)character.Position.DistanceTo2D(srcVehs[0].Position) + " м, " + Compass(character.Position, srcVehs[0].Position), 100);
			}
			if (srcVariant == 14 && !srcTwistDone && srcProps.Count > 0 && character.Position.DistanceTo(srcProps[0].Position) < 12f)
			{
				SourceTaken();
			}
			if (num == 3)
			{
				if (srcHeli != null && (!srcHeli.Exists() || srcHeli.IsDead || srcHeli.EngineHealth <= 0f))
				{
					Vector3 vector = (srcHeli.Exists() ? srcHeli.Position : srcPoint);
					if (World.GetGroundHeight(vector + new Vector3(0f, 0f, 2f), out var height))
					{
						vector.Z = height + 0.2f;
					}
					if (srcHeli.Exists() && srcHeli.AttachedBlip != null)
					{
						srcHeli.AttachedBlip.Delete();
					}
					srcHeli = null;
					srcVehs.Clear();
					Vector3[] array = new Vector3[srcTrips - srcDelivered];
					for (int j = 0; j < array.Length; j++)
					{
						ref Vector3 reference = ref array[j];
						reference = vector + new Vector3(1.5f * (float)j, 1f, 0f);
					}
					SrcSpawnCrates(array);
					Notification.PostTicker(SaleText("BYCB_CLT_CNT0", "Заберите ~a~.").Replace("~a~", "груз"), isImportant: true);
				}
				else if (srcHeli != null)
				{
					return;
				}
			}
			if ((num == 4 || num == 5) && srcTargets.Count > 0)
			{
				bool flag = false;
				Vector3 position = srcPoint;
				foreach (Ped srcTarget in srcTargets)
				{
					if (srcTarget != null && srcTarget.Exists())
					{
						position = srcTarget.Position;
						if (!srcTarget.IsDead)
						{
							flag = true;
						}
						else if (srcTarget.AttachedBlip != null)
						{
							srcTarget.AttachedBlip.Delete();
						}
					}
				}
				if (flag)
				{
					return;
				}
				srcTargets.Clear();
				Vector3[] array = new Vector3[srcTrips - srcDelivered];
				for (int j = 0; j < array.Length; j++)
				{
					ref Vector3 reference2 = ref array[j];
					reference2 = ((num == 4) ? (position + new Vector3(1.2f * (float)j, 0.5f, 0f)) : BuyCrate(srcLoc, 2 + j));
				}
				SrcSpawnCrates(array);
				if (num == 5)
				{
					Game.Player.WantedLevel = Math.Max(Game.Player.WantedLevel, 2);
					Assistant("BYCB_TXTMSG24", "Похоже, вы доказали серьёзность намерений: продавец только что сообщил место груза. Отправляю на ваш GPS.");
				}
			}
			if (num == 6 && srcVehs.Count > 0)
			{
				bool flag = false;
				foreach (Ped guard in guards)
				{
					if (guard != null && guard.Exists() && !guard.IsDead)
					{
						flag = true;
					}
				}
				if (flag)
				{
					return;
				}
				List<Vector3> list = new List<Vector3>();
				for (int j = 0; j < srcTrips - srcDelivered; j++)
				{
					list.Add(OnWater(srcVehs[Math.Min(j, srcVehs.Count - 1)].Position + new Vector3(3f + (float)j, 0f, 0f)));
				}
				foreach (Vehicle srcVeh in srcVehs)
				{
					if (srcVeh != null && srcVeh.Exists())
					{
						if (srcVeh.AttachedBlip != null)
						{
							srcVeh.AttachedBlip.Delete();
						}
						srcVeh.IsPersistent = false;
						srcVeh.MarkAsNoLongerNeeded();
					}
				}
				srcVehs.Clear();
				SrcSpawnCrates(list.ToArray());
			}
			if (num == 1 || num == 2)
			{
				for (int j = 0; j < srcVehs.Count; j++)
				{
					Vehicle current3 = srcVehs[j];
					if (current3 == null || !current3.Exists() || current3.IsDead)
					{
						if (srcVariant != 19 || j == srcCargoIndex)
						{
							EndSource(ok: false, SaleText("BYCB_DEST", "Груз уничтожен"));
							break;
						}
						continue;
					}
					if (srcVariant == 19 && j != srcCargoIndex)
					{
						if (current3.AttachedBlip != null && character.Position.DistanceTo(current3.Position) < 12f)
						{
							current3.AttachedBlip.Delete();
							Notification.PostTicker("В этой машине груза нет.", isImportant: true);
						}
						continue;
					}
					if (srcVariant == 19 && !srcRevealed && character.Position.DistanceTo(current3.Position) < 12f)
					{
						srcRevealed = true;
						Assistant("BYCB_TXTMSG19", "Эй, это наш ящик в кузове того фургона!");
					}
					if (srcVariant == 16 && current3.AttachedBlip != null && character.Position.DistanceTo(current3.Position) < 25f)
					{
						current3.AttachedBlip.Alpha = 255;
					}
					if (character.IsInVehicle(current3))
					{
						srcTruck = current3;
						SourceTaken();
						SourceToWarehouse((srcSpecial >= 0) ? CargoCore.SpecialNames[srcSpecial] : "груз");
						break;
					}
				}
				return;
			}
			if (srcCarrying)
			{
				SourceToWarehouse("груз");
				return;
			}
			for (int j = srcProps.Count - 1; j >= 0; j--)
			{
				Prop prop = srcProps[j];
				if (prop == null || !prop.Exists())
				{
					srcProps.RemoveAt(j);
				}
				else if ((!character.IsInVehicle() || (character.CurrentVehicle.Model.IsBoat && num == 6)) && !(character.Position.DistanceTo(prop.Position) > ((num == 6) ? 6f : 2.5f)))
				{
					GssiHint.Frame("~INPUT_CONTEXT~ " + SaleText("BYCB_CLT_CNT0", "Забрать ~a~.").Replace("~a~", "груз"));
					if (Game.IsControlJustPressed(Control.Context))
					{
						if (prop.AttachedBlip != null)
						{
							prop.AttachedBlip.Delete();
						}
						prop.Delete();
						srcProps.RemoveAt(j);
						srcCarrying = true;
						SourceTaken();
						SourceToWarehouse((srcSpecial >= 0) ? CargoCore.SpecialNames[srcSpecial] : "груз");
						break;
					}
				}
			}
			return;
		}
		bool flag2 = srcTruck != null;
		if (flag2 && (!srcTruck.Exists() || srcTruck.IsDead))
		{
			EndSource(ok: false, SaleText("BYCB_DEST", "Груз уничтожен"));
		}
		else
		{
			if ((flag2 ? srcTruck.Position : character.Position).DistanceTo(Entrances[srcWh]) >= 8f || (flag2 && (!character.IsInVehicle(srcTruck) || !(srcTruck.Speed < 3f))))
			{
				return;
			}
			if (Game.Player.WantedLevel > 0)
			{
				GTA.UI.Screen.ShowSubtitle(SaleText("BYCB_CLY_LSC0", "Оторвитесь от полиции."), 100);
				return;
			}
			BusinessState businessState = Wh(srcWh);
			if (businessState == null)
			{
				EndSource(ok: false, "Склад недоступен");
			}
			else
			{
				if (Game.GameTime < sourceSaveRetryAt)
				{
					return;
				}
				int change = ((!flag2) ? 1 : srcCrates);
				bool flag3 = flag2 || srcDelivered + 1 >= srcTrips;
				if (srcSpecial >= 0)
				{
					List<int> list2 = CargoCore.SpecialItems(state, srcWh);
					list2.Add(srcSpecial);
					CargoCore.SetSpecialItems(state, srcWh, list2);
					state.Data.Remove("cargo.special.offer");
					try
					{
						save();
					}
					catch (Exception ex)
					{
						list2.RemoveAt(list2.Count - 1);
						CargoCore.SetSpecialItems(state, srcWh, list2);
						sourceSaveRetryAt = Game.GameTime + 5000;
						GssiLog.Write("cargo special save: " + ex.Message);
						return;
					}
					Notification.PostTicker("~g~Особый предмет на складе:~s~ " + CargoCore.SpecialNames[srcSpecial] + ". Продаётся отдельно от ящиков.", isImportant: true);
					GssiLog.Write("cargo: special item " + srcSpecial + " delivered to " + srcWh);
					EndSource(ok: true, null);
					return;
				}
				string key = "cargo.goods.level." + srcType;
				string value;
				bool flag4 = state.Data.TryGetValue(key, out value);
				int num4 = (flag3 ? CargoCore.RecordSourcedGoods(state, srcType) : 0);
				int num5;
				try
				{
					num5 = CargoCore.CommitStockChange(businessState, change, save);
				}
				catch (Exception ex)
				{
					if (flag3)
					{
						if (flag4)
						{
							state.Data[key] = value;
						}
						else
						{
							state.Data.Remove(key);
						}
					}
					sourceSaveRetryAt = Game.GameTime + 5000;
					GssiLog.Write("cargo source delivery save: " + ex.Message);
					return;
				}
				CargoSlots.Add(state, srcWh, businessState.Stock - num5, num5, srcType, rng);
				srcDelivered += ((!flag2) ? 1 : srcTrips);
				srcCarrying = false;
				if (srcDelivered >= srcTrips)
				{
					CargoCore.JobDone(state);
				}
				GssiLog.Write("cargo: delivered " + num5 + " to " + srcWh + " goods " + srcType + " (" + srcDelivered + "/" + srcTrips + ")");
				if (!flag3)
				{
					srcStage = 1;
					srcDeadline = Math.Max(srcDeadline, Game.GameTime + 600000);
					SetSourceBlip((srcProps.Count > 0 && srcProps[0].Exists()) ? srcProps[0].Position : srcPoint, area: false, "Груз СекьюроСерв");
					Notification.PostTicker("~g~Ящик на складе~s~ (запас " + businessState.Stock + "). Осталось забрать: " + (srcTrips - srcDelivered) + ".", isImportant: true);
				}
				else
				{
					Notification.PostTicker("~g~Груз доставлен.~s~ Запас " + businessState.Stock + ".", isImportant: true);
					MaybeOfferSpecial();
					EndSource(ok: true, null);
				}
			}
		}
	}

	private void EndSource(bool ok, string why)
	{
		if (!ok)
		{
			Notification.PostTicker("~r~Закупка провалена:~s~ " + why + ".", isImportant: true);
			GssiLog.Write("cargo: source failed " + why);
		}
		else
		{
			CargoScreen.Add(state, "buys", 1L);
		}
		if (srcWh >= 0)
		{
			sourceReadyAt[srcWh] = Game.GameTime + 300000;
		}
		if (srcBlip != null && srcBlip.Exists())
		{
			srcBlip.Delete();
		}
		if (srcCrate != null && srcCrate.Exists())
		{
			srcCrate.Delete();
		}
		foreach (Prop srcProp in srcProps)
		{
			if (srcProp != null && srcProp.Exists())
			{
				if (srcProp.AttachedBlip != null)
				{
					srcProp.AttachedBlip.Delete();
				}
				srcProp.Delete();
			}
		}
		srcProps.Clear();
		foreach (Ped guard in guards)
		{
			if (guard != null && guard.Exists())
			{
				if (guard.AttachedBlip != null)
				{
					guard.AttachedBlip.Delete();
				}
				guard.MarkAsNoLongerNeeded();
			}
		}
		guards.Clear();
		foreach (Ped srcTarget in srcTargets)
		{
			if (srcTarget != null && srcTarget.Exists())
			{
				if (srcTarget.AttachedBlip != null)
				{
					srcTarget.AttachedBlip.Delete();
				}
				srcTarget.MarkAsNoLongerNeeded();
			}
		}
		srcTargets.Clear();
		Ped character = Game.Player.Character;
		foreach (Vehicle srcVeh in srcVehs)
		{
			if (srcVeh == null || !srcVeh.Exists())
			{
				continue;
			}
			if (srcVeh.AttachedBlip != null)
			{
				srcVeh.AttachedBlip.Delete();
			}
			if (ok && srcVeh == srcTruck)
			{
				if (character != null && character.IsInVehicle(srcVeh))
				{
					character.Task.LeaveVehicle(srcVeh, closeDoor: false);
					Script.Wait(1200);
				}
				srcVeh.Delete();
			}
			else
			{
				srcVeh.IsPersistent = false;
				srcVeh.MarkAsNoLongerNeeded();
			}
		}
		srcVehs.Clear();
		if (saleWh < 0)
		{
			foreach (Vehicle saleEnemyCar in saleEnemyCars)
			{
				if (saleEnemyCar != null && saleEnemyCar.Exists())
				{
					if (saleEnemyCar.AttachedBlip != null)
					{
						saleEnemyCar.AttachedBlip.Delete();
					}
					saleEnemyCar.IsPersistent = false;
					saleEnemyCar.MarkAsNoLongerNeeded();
				}
			}
			saleEnemyCars.Clear();
		}
		srcTruck = null;
		srcTruckDriver = null;
		srcHeli = null;
		srcBlip = null;
		srcCrate = null;
		srcWh = -1;
		srcStage = 0;
		srcSpecial = -1;
		srcCarrying = false;
	}

	private void MaybeOfferSpecial()
	{
		int num = (int)CargoScreen.Stat(state, "srcSinceSpecial") + 1;
		state.Data["cargo.stat.srcSinceSpecial"] = num.ToString();
		if (num >= 20 && !state.Data.ContainsKey("cargo.special.offer") && rng.Next(100) < 10)
		{
			int num2 = rng.Next(CargoCore.SpecialNames.Length);
			state.Data["cargo.special.offer"] = num2.ToString();
			state.Data["cargo.stat.srcSinceSpecial"] = "0";
			Notification.PostTicker("~b~Помощник:~s~ «Босс, есть особый предмет — " + CargoCore.SpecialNames[num2] + ". Купить можно на ноутбуке любого склада».", isImportant: true);
			GssiLog.Write("cargo: special item offered " + num2);
		}
	}

	private void StartSpecialSale(int idx)
	{
		List<int> list = CargoCore.SpecialItems(state, idx);
		if (list.Count == 0 || specVeh != null || saleWh >= 0 || srcWh >= 0)
		{
			return;
		}
		Model model = new Model("cog552");
		if (!model.Request(4000))
		{
			return;
		}
		float heading;
		Vector3 position = SpawnSpots.Car(Entrances[idx], out heading);
		specVeh = World.CreateVehicle(model, position, heading);
		MissionCar.Mark(specVeh);
		model.MarkAsNoLongerNeeded();
		if (!(specVeh == null))
		{
			specVeh.IsPersistent = true;
			CargoCore.SetSpecialItems(state, idx, new List<int>());
			try
			{
				save();
			}
			catch (Exception ex)
			{
				CargoCore.SetSpecialItems(state, idx, list);
				specVeh.Delete();
				specVeh = null;
				GssiLog.Write("cargo special sale save: " + ex.Message);
				return;
			}
			laptop.Visible = false;
			specWh = idx;
			specItems = list;
			specValue = CargoCore.SpecialValue(list);
			Blip blip = specVeh.AddBlip();
			blip.Color = BlipColor.Blue;
			blip.Name = "Особые предметы";
			specDrop = CargoSaleData.LandDrop[0][rng.Next(20)];
			specBlip = BlipReg.Make(specDrop);
			specBlip.Color = BlipColor.Yellow;
			specBlip.ShowRoute = true;
			specBlip.Name = "Покупатель особых предметов";
			specDeadline = Game.GameTime + 1200000;
			saleAmbushAt = Game.GameTime + 60000 + rng.Next(60000);
			Notification.PostTicker("~b~Продажа особых предметов~s~ ($" + specValue.ToString("N0") + "): машина у склада, доставьте покупателю.", isImportant: true);
			GssiLog.Write("cargo: special sale " + specValue + " from " + idx);
		}
	}

	private void UpdateSpecialSale()
	{
		if (specVeh == null)
		{
			return;
		}
		if (!specVeh.Exists() || specVeh.IsDead || Game.GameTime > specDeadline)
		{
			EndSpecialSale(ok: false);
			return;
		}
		if (saleWh < 0 && saleAmbushAt > 0 && Game.GameTime > saleAmbushAt)
		{
			saleAmbushAt = 0;
			saleVeh = specVeh;
			saleVariant = 5;
			SpawnSaleAmbush();
			saleVeh = null;
		}
		if (specVeh.Position.DistanceTo(specDrop) < 40f)
		{
			World.DrawMarker(MarkerType.Cylinder, specDrop - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(5f, 5f, 1f), Color.FromArgb(120, 240, 200, 80));
		}
		if (specVeh.Position.DistanceTo(specDrop) < 7f && specVeh.Speed < 2f)
		{
			EndSpecialSale(ok: true);
		}
	}

	private void EndSpecialSale(bool ok)
	{
		if (ok)
		{
			GssiLedger.Income("ceo_office", specValue, "Спецгруз: продажа (миссия сам)");
			state.Data["cargo.stat.earned"] = (CargoScreen.Stat(state, "earned") + specValue).ToString();
			try
			{
				save();
			}
			catch (Exception ex)
			{
				GssiLog.Write("cargo special payout save: " + ex.Message);
			}
			Notification.PostTicker("~g~Особые предметы проданы:~s~ $" + specValue.ToString("N0"), isImportant: true);
			Ped character = Game.Player.Character;
			if (character.IsInVehicle(specVeh))
			{
				character.Task.LeaveVehicle(specVeh, closeDoor: false);
			}
		}
		else
		{
			Notification.PostTicker("~r~Особые предметы потеряны~s~ — они не возвращаются на склад (как в Online).", isImportant: true);
		}
		GssiLog.Write("cargo: special sale end ok=" + ok);
		if (specBlip != null && specBlip.Exists())
		{
			specBlip.Delete();
		}
		if (specVeh != null && specVeh.Exists())
		{
			if (specVeh.AttachedBlip != null)
			{
				specVeh.AttachedBlip.Delete();
			}
			specVeh.IsPersistent = false;
			specVeh.MarkAsNoLongerNeeded();
		}
		foreach (Ped saleEnemy in saleEnemies)
		{
			if (saleEnemy != null && saleEnemy.Exists())
			{
				if (saleEnemy.AttachedBlip != null)
				{
					saleEnemy.AttachedBlip.Delete();
				}
				saleEnemy.MarkAsNoLongerNeeded();
			}
		}
		saleEnemies.Clear();
		specVeh = null;
		specBlip = null;
		specWh = -1;
		specItems = null;
	}

	private void UpdateRaid()
	{
		TickPaCall();
		int gameTime = Game.GameTime;
		if (raidWh < 0)
		{
			if (raidNextCheck == 0)
			{
				raidNextCheck = gameTime + 18000000 + rng.Next(18000000);
			}
			else
			{
				if (gameTime < raidNextCheck)
				{
					return;
				}
				if (srcWh >= 0 || saleWh >= 0 || insideIdx >= 0)
				{
					raidNextCheck = gameTime + 60000;
					return;
				}
				List<int> list = new List<int>();
				for (int i = 0; i < 22; i++)
				{
					BusinessState businessState = Wh(i);
					if (businessState != null && CargoCore.RaidEligible(businessState.Stock, CargoCore.SizeOf(i)))
					{
						list.Add(i);
					}
				}
				if (list.Count == 0)
				{
					raidNextCheck = gameTime + 60000;
				}
				if (list.Count != 0)
				{
					raidWh = list[rng.Next(list.Count)];
					raidDeadline = gameTime + 300000;
					PaCall(CargoCore.RaidCall(FemaleAssistant(), rng.Next(3)), 1000);
					raidSpawned = false;
					raidBlip = BlipReg.Make(Entrances[raidWh]);
					raidBlip.Color = BlipColor.Red;
					raidBlip.ShowRoute = true;
					raidBlip.Name = "Нападение на склад";
					raidBlip.IsFlashing = true;
					GssiLog.Write("cargo: raid on " + raidWh);
					Notification.PostTicker("~r~Помощник:~s~ «Босс, на склад " + CargoCore.Names[raidWh] + " напали! Отбейте его за 5 минут, иначе потеряем груз».", isImportant: true);
				}
			}
			return;
		}
		Ped character = Game.Player.Character;
		BusinessState businessState2 = Wh(raidWh);
		if (businessState2 == null)
		{
			EndRaid(defended: true);
			return;
		}
		int num = raidDeadline - gameTime;
		GTA.UI.Screen.ShowSubtitle("Защитите склад: " + Math.Max(0, num) / 60000 + ":" + (Math.Max(0, num) / 1000 % 60).ToString("00"), 100);
		if (num <= 0 || character.IsDead)
		{
			EndRaid(defended: false);
			return;
		}
		if (!raidSpawned && character.Position.DistanceTo(Entrances[raidWh]) < 160f)
		{
			SpawnRaiders();
		}
		if (!raidSpawned)
		{
			return;
		}
		foreach (Ped raider in raiders)
		{
			if (raider != null && raider.Exists() && !raider.IsDead)
			{
				return;
			}
		}
		EndRaid(defended: true);
	}

	private void SpawnRaiders()
	{
		raidSpawned = true;
		Model model = new Model(PedHash.MexGoon01GMY);
		Model model2 = new Model("cavalcade2");
		if (!model.Request(3000))
		{
			return;
		}
		Vector3 vector = Entrances[raidWh];
		int num = 6 + rng.Next(4);
		for (int i = 0; i < num; i++)
		{
			Vector3 nextPositionOnSidewalk = World.GetNextPositionOnSidewalk(vector + new Vector3((float)(rng.NextDouble() * 24.0 - 12.0), (float)(rng.NextDouble() * 24.0 - 12.0), 0f));
			Ped ped = World.CreatePed(model, nextPositionOnSidewalk);
			if (!(ped == null))
			{
				ped.Weapons.Give((i % 3 == 0) ? WeaponHash.AssaultRifle : WeaponHash.MicroSMG, 400, equipNow: true, isAmmoLoaded: true);
				ped.RelationshipGroup = Game.GenerateHash("HATES_PLAYER");
				ped.Task.Combat(Game.Player.Character);
				Blip blip = ped.AddBlip();
				if (blip != null)
				{
					blip.Color = BlipColor.Red;
				}
				raiders.Add(ped);
			}
		}
		if (model2.Request(3000))
		{
			for (int i = 0; i < 2; i++)
			{
				Vehicle vehicle = World.CreateVehicle(model2, World.GetNextPositionOnStreet(vector + new Vector3(8f * (float)(i + 1), 6f, 0f)), rng.Next(360));
				if (vehicle != null)
				{
					raiderCars.Add(vehicle);
				}
			}
		}
		model.MarkAsNoLongerNeeded();
		model2.MarkAsNoLongerNeeded();
		GssiLog.Write("cargo: raiders " + raiders.Count);
	}

	private void EndRaid(bool defended)
	{
		BusinessState businessState = ((raidWh >= 0) ? Wh(raidWh) : null);
		if (defended)
		{
			Notification.PostTicker("~g~Склад отбит.~s~ Груз в безопасности.", isImportant: true);
		}
		else if (businessState != null)
		{
			int num = CargoCore.RaidLoss(businessState.Stock);
			int num2 = 0;
			try
			{
				num2 = -CargoCore.CommitStockChange(businessState, -num, save);
			}
			catch (Exception ex)
			{
				GssiLog.Write("cargo raid loss save: " + ex.Message);
			}
			Notification.PostTicker("~r~Склад не отбит.~s~ Потеряно ящиков: " + num2 + ". Запас " + businessState.Stock + ".", isImportant: true);
			GssiLog.Write("cargo: raid lost " + num2);
			if (insideIdx == raidWh)
			{
				SpawnCrates(raidWh);
			}
		}
		if (raidBlip != null && raidBlip.Exists())
		{
			raidBlip.Delete();
		}
		foreach (Ped raider in raiders)
		{
			if (raider != null && raider.Exists())
			{
				if (raider.AttachedBlip != null)
				{
					raider.AttachedBlip.Delete();
				}
				raider.MarkAsNoLongerNeeded();
			}
		}
		foreach (Vehicle raiderCar in raiderCars)
		{
			if (raiderCar != null && raiderCar.Exists())
			{
				raiderCar.MarkAsNoLongerNeeded();
			}
		}
		raiders.Clear();
		raiderCars.Clear();
		raidBlip = null;
		raidWh = -1;
		raidNextCheck = Game.GameTime + 18000000 + rng.Next(18000000);
	}

	private static string SaleText(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private void Assistant(string label, string fallback)
	{
		Notification.PostTicker("~b~Помощник:~s~ " + SaleText(label, fallback), isImportant: true);
	}

	private bool FemaleAssistant()
	{
		foreach (BusinessState value in state.Businesses.Values)
		{
			if (value.Owned && value.Category == "ceo_office")
			{
				return value.Staff != 1;
			}
		}
		return true;
	}

	private void PaCall(string root, int delayMs)
	{
		pendingCall = root;
		pendingCallAt = Game.GameTime + delayMs;
		Dialogue.Preload("EXCALAU");
	}

	private void TickArmyAnnouncer()
	{
		if (saleWh < 0 || saleVariant != 10)
		{
			armyAnnounced = false;
		}
		else if (!armyAnnounced && saleDrops.Count == 1 && !(Game.Player.Character.Position.DistanceTo(saleDrops[0]) > 60f))
		{
			string text = "ARMY_ANN" + (1 + saleRegion % 4);
			if (Dialogue.Announce(3, "ARMT_ANNOUNCER", "ARMYAUD", text))
			{
				armyAnnounced = true;
				GssiLog.Write("cargo: army announcer " + text);
			}
		}
	}

	private void TickPaCall()
	{
		TickArmyAnnouncer();
		if (pendingCall != null && Game.GameTime >= pendingCallAt)
		{
			bool flag = FemaleAssistant();
			if (Dialogue.Phone(flag ? 2 : 3, flag ? "EXECPA_FEMALE" : "EXECPA_MALE", "EXCALAU", pendingCall))
			{
				GssiLog.Write("cargo: assistant call " + pendingCall);
				pendingCall = null;
			}
			else if (Game.GameTime > pendingCallAt + 15000)
			{
				pendingCall = null;
			}
		}
	}

	private static Vector3 OnWater(Vector3 c)
	{
		OutputArgument outputArgument = new OutputArgument();
		if (Function.Call<bool>(Hash.GET_WATER_HEIGHT, c.X, c.Y, 20f, outputArgument))
		{
			return new Vector3(c.X, c.Y, outputArgument.GetResult<float>() + 0.5f);
		}
		return new Vector3(c.X, c.Y, c.Z + 0.5f);
	}

	private bool StartSale(int idx, int crates, long value)
	{
		BusinessState businessState = Wh(idx);
		if (businessState == null || crates <= 0 || crates > businessState.Stock || srcWh >= 0 || saleWh >= 0)
		{
			GssiLog.Write("cargo: sale refused wh=" + (businessState != null) + " crates=" + crates + " stock=" + (businessState?.Stock ?? (-1)) + " source=" + srcWh + " sale=" + saleWh);
			return false;
		}
		if (sellReadyAt.TryGetValue(idx, out var value2) && value2 > Game.GameTime)
		{
			Notification.PostTicker("Продажа с этого склада будет доступна через " + ((value2 - Game.GameTime) / 60000 + 1) + " мин.", isImportant: true);
			return false;
		}
		state.Data.TryGetValue("cargo.sale.hist", out var value3);
		saleVariant = CargoCore.PickSaleVariant(value3, crates, rng);
		saleRegion = rng.Next(5);
		saleVehCount = CargoCore.SaleVehicles(saleVariant, crates);
		saleVehIndex = 0;
		Vehicle vehicle = CreateSaleVehicle(idx);
		if (vehicle == null || !vehicle.Exists())
		{
			GssiLog.Write("cargo: sale vehicle not created, variant " + saleVariant);
			return false;
		}
		try
		{
			state.Data["cargo.sale.hist"] = CargoCore.PushSaleHistory(value3, saleVariant);
			CargoCore.CommitStockChange(businessState, -crates, save);
		}
		catch
		{
			vehicle.Delete();
			throw;
		}
		laptop.Visible = false;
		saleWh = idx;
		saleTotal = crates;
		saleLeft = crates;
		saleValue = value;
		saleVehiclesLeft = saleVehCount;
		saleShare = (int)Math.Ceiling((double)saleTotal / (double)saleVehiclesLeft);
		salePaid = 0L;
		saleBonus = ((saleVariant == 3) ? 9000 : 0);
		if (insideIdx == idx)
		{
			SpawnCrates(idx);
		}
		GssiLog.Write("cargo: sale " + saleTotal + " crates from " + idx + ", variant " + saleVariant + ", region " + saleRegion + ", vehicles " + saleVehiclesLeft);
		CargoScreen.Add(state, "saleTries", 1L);
		Assistant(SaleIntro[saleVariant], SaleIntroRu[saleVariant]);
		PaCall(CargoCore.SaleCall(saleVariant, FemaleAssistant(), rng.Next(3), saleTotal), 4000);
		NextSaleVehicle(vehicle);
		return true;
	}

	private Vehicle CreateSaleVehicle(int warehouse)
	{
		int num = CargoCore.SaleCategory(saleVariant);
		bool flag = num == 1 && saleVehCount == 1 && saleTotal >= 30;
		if (num == 1 && saleTotal == 0)
		{
			flag = false;
		}
		string text = num switch
		{
			1 => flag ? "titan" : "cuban800",
			2 => "tug",
			_ => "brickade",
		};
		Model model = new Model(text);
		if (!model.Request(5000))
		{
			GssiLog.Write(text + " not loaded");
			return null;
		}
		try
		{
			Vector3 position;
			float heading;
			switch (num)
			{
			case 2:
			{
				bool flag2 = saleVariant == 13;
				position = OnWater((flag2 ? CargoSaleData.TugDefend : CargoSaleData.TugAttacked)[saleRegion]);
				heading = (flag2 ? CargoSaleData.TugDefendHeading : CargoSaleData.TugAttackedHeading)[saleRegion];
				break;
			}
			case 1:
			{
				int num2 = rng.Next(flag ? CargoSaleData.TitanSpawn.Length : CargoSaleData.CubanSpawn.Length);
				position = (flag ? CargoSaleData.TitanSpawn : CargoSaleData.CubanSpawn)[num2];
				heading = (flag ? CargoSaleData.TitanHeading : CargoSaleData.CubanHeading)[num2];
				break;
			}
			default:
				position = CargoSaleData.LandSpawn[warehouse][Math.Min(2, saleVehIndex)];
				heading = CargoSaleData.LandHeading[warehouse][Math.Min(2, saleVehIndex)];
				break;
			}
			Vehicle vehicle = World.CreateVehicle(model, position, heading);
			MissionCar.Mark(vehicle);
			if (vehicle != null && num != 2)
			{
				vehicle.PlaceOnGround();
			}
			ApplyDeliveryUpgrades(vehicle, num);
			return vehicle;
		}
		finally
		{
			model.MarkAsNoLongerNeeded();
		}
	}

	private void BuildSaleDrops()
	{
		saleDrops.Clear();
		int num = Math.Min(2, saleVehIndex);
		int num2 = Math.Min(saleShare, saleLeft);
		Vector3 position = Entrances[saleWh];
		switch (saleVariant)
		{
		case 1:
			saleDrops.AddRange(CargoSaleData.MultiDrop[saleRegion]);
			break;
		case 2:
			saleDrops.AddRange(CargoSaleData.StingDrop[saleRegion]);
			break;
		case 10:
			saleDrops.AddRange(CargoSaleData.RestrictedDrop[saleRegion]);
			break;
		case 7:
		case 8:
		case 11:
		{
			List<int> list = new List<int>();
			for (int j = 0; j < 20; j++)
			{
				list.Add(j);
			}
			int num3 = CargoCore.AirDrops(num2);
			for (int j = 0; j < num3; j++)
			{
				int index = rng.Next(list.Count);
				saleDrops.Add(CargoSaleData.AirDrop[saleRegion][list[index]]);
				list.RemoveAt(index);
			}
			break;
		}
		case 9:
			saleDrops.Add(CargoSaleData.ClearLand[saleRegion]);
			break;
		case 12:
			saleDrops.Add(OnWater(CargoSaleData.SeaDropAttacked[saleRegion]));
			break;
		case 13:
			saleDrops.Add(OnWater(CargoSaleData.SeaDropDefend[saleRegion]));
			break;
		default:
		{
			Vector3 item = Vector3.Zero;
			for (int i = 0; i < 60; i++)
			{
				item = CargoSaleData.LandDrop[num][rng.Next(20)];
				if (item.DistanceTo(position) >= 1200f)
				{
					break;
				}
			}
			saleDrops.Add(item);
			break;
		}
		}
		saleDropsTotal = saleDrops.Count;
		saleDropsDone = 0;
	}

	private Vector3 NearestSaleDrop(Vector3 from)
	{
		Vector3 result = saleDrops[0];
		float num = float.MaxValue;
		foreach (Vector3 saleDrop in saleDrops)
		{
			float num2 = saleDrop.DistanceTo2D(from);
			if (num2 < num)
			{
				num = num2;
				result = saleDrop;
			}
		}
		return result;
	}

	private void SetSaleBlip()
	{
		if (saleBlip != null && saleBlip.Exists())
		{
			saleBlip.Delete();
		}
		saleBlip = null;
		if (saleDrops.Count != 0)
		{
			saleDrop = NearestSaleDrop((saleVeh != null && saleVeh.Exists()) ? saleVeh.Position : Game.Player.Character.Position);
			if (saleVariant != 4)
			{
				saleBlip = BlipReg.Make(saleDrop);
				saleBlip.Color = BlipColor.Yellow;
				saleBlip.ShowRoute = CargoCore.SaleCategory(saleVariant) == 0;
				saleBlip.Name = "Точка сдачи";
			}
		}
	}

	private void NextSaleVehicle(Vehicle prepared = null)
	{
		if (saleVehiclesLeft <= 0 || saleLeft <= 0)
		{
			EndSale();
			return;
		}
		saleVeh = prepared ?? CreateSaleVehicle(saleWh);
		if (saleVeh == null)
		{
			EndSale();
			return;
		}
		saleVeh.IsPersistent = true;
		Blip blip = saleVeh.AddBlip();
		blip.Color = BlipColor.Blue;
		blip.Name = "Груз";
		int num = CargoCore.SaleCategory(saleVariant);
		ApplyDeliveryUpgrades(saleVeh, num);
		BuildSaleDrops();
		saleEntered = false;
		saleStage = 0;
		saleCopsPending = false;
		saleStallAt = 0;
		saleRepairUntil = 0;
		saleBoatWave = 0;
		saleNextBoatAt = 0;
		saleLastHealth = (int)saleVeh.BodyHealth;
		saleDeadline = Game.GameTime + 1800000;
		saleAmbushAt = 0;
		SetSaleBlip();
		if (saleBlip != null)
		{
			saleBlip.Alpha = 0;
		}
		Notification.PostTicker(num switch
		{
			1 => SaleText("SCONTRA_DROP_LS", "Езжайте в ~y~аэропорт LSIA~s~ и сядьте в ~b~самолёт."),
			2 => SaleText("SCONTRA_VEH_2", "Сядьте в ~b~буксир."),
			_ => SaleText("SCONTRA_VEH", "Сядьте в ~b~грузовик.") + ((saleVehCount > 1) ? (" Машина " + (saleVehIndex + 1) + " из " + saleVehCount + ".") : ""),
		}, isImportant: true);
		if (saleVariant == 13)
		{
			SpawnGroundEnemies(CargoSaleData.DockPeds[saleRegion], CargoSaleData.DockPedHeading[saleRegion], "G_M_M_MexBoss_01");
		}
	}

	private void SpawnGroundEnemies(Vector3[] at, float[] heading, string pedModel)
	{
		Model model = new Model(pedModel);
		if (!model.Request(3000))
		{
			return;
		}
		for (int i = 0; i < at.Length; i++)
		{
			Ped ped = World.CreatePed(model, at[i], (i < heading.Length) ? heading[i] : 0f);
			if (!(ped == null))
			{
				ped.Weapons.Give((i % 3 == 0) ? WeaponHash.AssaultRifle : WeaponHash.MicroSMG, 500, equipNow: true, isAmmoLoaded: true);
				ped.RelationshipGroup = Game.GenerateHash("HATES_PLAYER");
				ped.Armor = 50;
				Blip blip = ped.AddBlip();
				if (blip != null)
				{
					blip.Color = BlipColor.Red;
					blip.Scale = 0.7f;
				}
				saleEnemies.Add(ped);
			}
		}
		model.MarkAsNoLongerNeeded();
		GssiLog.Write("cargo: sale ground enemies " + saleEnemies.Count);
	}

	private int SaleEnemiesAlive()
	{
		int num = 0;
		foreach (Ped saleEnemy in saleEnemies)
		{
			if (saleEnemy != null && saleEnemy.Exists() && !saleEnemy.IsDead)
			{
				num++;
			}
			else if (saleEnemy != null && saleEnemy.Exists() && saleEnemy.AttachedBlip != null)
			{
				saleEnemy.AttachedBlip.Delete();
			}
		}
		return num;
	}

	private void SpawnSaleAmbush()
	{
		if (saleVeh == null || !saleVeh.Exists())
		{
			return;
		}
		string[] array = new string[3] { "schafter2", "huntley", "kuruma" };
		string[] array2 = new string[3] { "G_M_M_ArmGoon_01", "G_M_M_MexBoss_01", "G_M_Y_Korean_01" };
		int num = ((saleVariant != 5) ? 1 : rng.Next(3));
		Model model = new Model(array[num]);
		Model model2 = new Model(array2[num]);
		if (!model.Request(3000) || !model2.Request(3000))
		{
			return;
		}
		for (int i = 0; i < 2; i++)
		{
			Vector3 nextPositionOnStreet = World.GetNextPositionOnStreet(saleVeh.Position - saleVeh.ForwardVector * (90f + 30f * (float)i));
			Vehicle vehicle = World.CreateVehicle(model, nextPositionOnStreet, saleVeh.Heading);
			if (vehicle == null)
			{
				continue;
			}
			saleEnemyCars.Add(vehicle);
			for (int j = -1; j <= 0; j++)
			{
				Ped ped = vehicle.CreatePedOnSeat((VehicleSeat)j, model2);
				if (!(ped == null))
				{
					ped.Weapons.Give(WeaponHash.MicroSMG, 400, equipNow: true, isAmmoLoaded: true);
					ped.RelationshipGroup = Game.GenerateHash("HATES_PLAYER");
					ped.Task.Combat(Game.Player.Character);
					Blip blip = ped.AddBlip();
					if (blip != null)
					{
						blip.Color = BlipColor.Red;
					}
					saleEnemies.Add(ped);
				}
			}
		}
		model.MarkAsNoLongerNeeded();
		model2.MarkAsNoLongerNeeded();
		GssiLog.Write("cargo: sale ambush " + saleEnemies.Count);
		Assistant("SCONTRA_TXT_16", "Я знаю, как работают эти ребята. Советую их убрать — оторваться будет непросто.");
	}

	private void SpawnSaleBuzzards()
	{
		Model model = new Model("buzzard");
		Model model2 = new Model("S_M_Y_BlackOps_01");
		if (!model.Request(4000) || !model2.Request(3000))
		{
			return;
		}
		for (int i = 0; i < 3; i++)
		{
			Vector3 position = saleVeh.Position - saleVeh.ForwardVector * (250f + 80f * (float)i) + new Vector3(60f * (float)(i - 1), 0f, 40f);
			Vehicle vehicle = World.CreateVehicle(model, position, saleVeh.Heading);
			if (vehicle == null)
			{
				continue;
			}
			saleEnemyCars.Add(vehicle);
			Function.Call(Hash.SET_HELI_BLADES_FULL_SPEED, vehicle.Handle);
			Ped ped = vehicle.CreatePedOnSeat(VehicleSeat.Driver, model2);
			if (!(ped == null))
			{
				ped.RelationshipGroup = Game.GenerateHash("HATES_PLAYER");
				ped.Task.Combat(Game.Player.Character);
				Blip blip = vehicle.AddBlip();
				if (blip != null)
				{
					blip.Sprite = BlipSprite.Helicopter;
					blip.Color = BlipColor.Red;
				}
				saleEnemies.Add(ped);
			}
		}
		model.MarkAsNoLongerNeeded();
		model2.MarkAsNoLongerNeeded();
		Assistant("SCONTRA_TXT_15", "У нас гости, идут прямо на... компанию! Уберите их.");
	}

	private void SpawnSaleBoats()
	{
		Model model = new Model("dinghy");
		Model model2 = new Model("G_M_M_MexBoss_01");
		if (!model.Request(4000) || !model2.Request(3000))
		{
			return;
		}
		Vector3[] array = CargoSaleData.SeaEnemyBoats[saleRegion];
		for (int i = 0; i < 2; i++)
		{
			Vector3 position = OnWater(array[Math.Min(array.Length - 1, saleBoatWave * 2 + i)]);
			Vehicle vehicle = World.CreateVehicle(model, position);
			if (vehicle == null)
			{
				continue;
			}
			saleEnemyCars.Add(vehicle);
			for (int j = -1; j <= 0; j++)
			{
				Ped ped = vehicle.CreatePedOnSeat((VehicleSeat)j, model2);
				if (!(ped == null))
				{
					ped.Weapons.Give(WeaponHash.MicroSMG, 500, equipNow: true, isAmmoLoaded: true);
					ped.RelationshipGroup = Game.GenerateHash("HATES_PLAYER");
					ped.Task.Combat(Game.Player.Character);
					Blip blip = ped.AddBlip();
					if (blip != null)
					{
						blip.Color = BlipColor.Red;
					}
					saleEnemies.Add(ped);
				}
			}
		}
		model.MarkAsNoLongerNeeded();
		model2.MarkAsNoLongerNeeded();
		saleBoatWave++;
		Assistant("SCONTRA_TXT_14", "Будьте начеку: быстро приближаются враги. Защитите товар любой ценой.");
	}

	private void LoseSaleVehicle(string why)
	{
		int num = Math.Min(saleShare, saleLeft);
		Notification.PostTicker("~r~" + why + "~s~ (" + num + " ящ.).", isImportant: true);
		GssiLog.Write("cargo: sale vehicle lost, crates " + num);
		saleLeft -= num;
		saleVehiclesLeft--;
		saleVehIndex++;
		if (saleVeh != null && saleVeh.Exists())
		{
			if (saleVeh.AttachedBlip != null)
			{
				saleVeh.AttachedBlip.Delete();
			}
			saleVeh.IsPersistent = false;
			saleVeh.MarkAsNoLongerNeeded();
		}
		saleVeh = null;
		NextSaleVehicle();
	}

	private void DeliverSaleVehicle()
	{
		int num = Math.Min(saleShare, saleLeft);
		long num2 = saleValue * num / saleTotal;
		num2 = (long)(num2 * WarehouseHeat.Market(state));
		if (saleVariant == 3 && saleVehiclesLeft == 1)
		{
			num2 += Math.Max(0, saleBonus);
		}
		GssiLedger.Income("ceo_office", num2, "Продажа спецгруза");
		salePaid += num2;
		saleLeft -= num;
		saleVehiclesLeft--;
		saleVehIndex++;
		GssiLog.Write("cargo: sale delivered " + num + " pay " + num2);
		Notification.PostTicker("~g~Груз доставлен:~s~ $" + num2.ToString("N0"), isImportant: true);
		Ped character = Game.Player.Character;
		if (CargoCore.SaleCategory(saleVariant) == 0 && character.IsInVehicle(saleVeh))
		{
			character.Task.LeaveVehicle(saleVeh, closeDoor: false);
		}
		if (saleVeh.AttachedBlip != null)
		{
			saleVeh.AttachedBlip.Delete();
		}
		saleVeh.IsPersistent = false;
		saleVeh.MarkAsNoLongerNeeded();
		saleVeh = null;
		NextSaleVehicle();
	}

	private static string Compass(Vector3 from, Vector3 to)
	{
		double num = Math.Atan2(to.X - from.X, to.Y - from.Y) * 180.0 / Math.PI;
		if (num < 0.0)
		{
			num += 360.0;
		}
		string[] array = new string[8] { "С", "СВ", "В", "ЮВ", "Ю", "ЮЗ", "З", "СЗ" };
		return array[(int)Math.Round(num / 45.0) % 8];
	}

	private void UpdateSale()
	{
		if (saleWh < 0)
		{
			return;
		}
		Ped character = Game.Player.Character;
		int num = CargoCore.SaleCategory(saleVariant);
		if (saleVeh == null || !saleVeh.Exists() || saleVeh.IsDead)
		{
			LoseSaleVehicle(SaleText("GB_SELL_BM_04", "Груз потерян"));
			return;
		}
		if (Game.GameTime > saleDeadline)
		{
			LoseSaleVehicle("Время вышло, груз потерян");
			return;
		}
		int num2 = saleDeadline - Game.GameTime;
		bool flag = character.IsInVehicle(saleVeh);
		if (!saleEntered)
		{
			if (!flag)
			{
				return;
			}
			saleEntered = true;
			if (saleBlip != null && saleBlip.Exists())
			{
				saleBlip.Alpha = 255;
			}
			saleAmbushAt = ((saleVariant == 5) ? (Game.GameTime + 45000 + rng.Next(60000)) : 0);
			if (saleVariant == 6)
			{
				saleStallAt = Game.GameTime + 60000 + rng.Next(90000);
			}
			if (saleVariant == 11)
			{
				saleAmbushAt = Game.GameTime + 40000 + rng.Next(40000);
			}
			if (saleVariant == 12)
			{
				saleNextBoatAt = Game.GameTime + 30000;
			}
			string message = ((saleVariant == 4) ? SaleText("SCONTRA_DROP_T", "Найдите точку сдачи с помощью Трекер.") : ((saleVariant == 7) ? SaleText((saleDropsTotal > 1) ? "SCONTRA_FLY_DP" : "SCONTRA_FLY_D", "Летите низко и доставьте груз в ~y~точки сдачи.") : ((saleVariant == 9) ? SaleText("SCONTRA_CLAND", "Посадите самолёт, чтобы сдать груз.") : ((saleVariant == 10) ? SaleText("SCONTRA_DROPR", "Доставьте груз в ~y~закрытую зону.") : SaleText((saleDropsTotal > 1) ? "SCONTRA_DROPP" : "SCONTRA_DROP", "Доставьте груз в ~y~точку сдачи.")))));
			Notification.PostTicker(message, isImportant: true);
			if (num == 1 && saleVariant != 9)
			{
				GTA.UI.Screen.ShowHelpText(SaleText("SCONTRA_HLP8", "Нажмите ~INPUT_FRONTEND_RIGHT~, чтобы сбросить груз, когда летите над точкой сдачи."), 8000);
			}
			if (saleVariant == 7)
			{
				GTA.UI.Screen.ShowHelpText(SaleText("SCONTRA_HLP13", "Летите как можно ниже, чтобы вас не засекла полиция."), 8000);
			}
			if (saleVariant == 9)
			{
				SpawnGroundEnemies(CargoSaleData.ClearPeds[saleRegion], CargoSaleData.ClearPedHeading[saleRegion], "G_M_Y_Lost_01");
			}
		}
		if (saleVariant == 5 && saleAmbushAt > 0 && Game.GameTime > saleAmbushAt)
		{
			saleAmbushAt = 0;
			SpawnSaleAmbush();
		}
		if (saleVariant == 11 && saleAmbushAt > 0 && Game.GameTime > saleAmbushAt)
		{
			saleAmbushAt = 0;
			SpawnSaleBuzzards();
		}
		if (saleVariant == 12 && saleNextBoatAt > 0 && Game.GameTime > saleNextBoatAt && saleBoatWave < 3)
		{
			SpawnSaleBoats();
			saleNextBoatAt = ((saleBoatWave < 3) ? (Game.GameTime + 70000) : 0);
		}
		if (saleVariant == 3)
		{
			int num3 = (int)saleVeh.BodyHealth;
			if (num3 < saleLastHealth - 2)
			{
				saleBonus = Math.Max(0, saleBonus - (200 + rng.Next(101)));
			}
			saleLastHealth = num3;
			GTA.UI.Screen.ShowSubtitle(SaleText("SCONTRA_HUD_DMG", "ПРЕМИЯ ЗА ДОСТАВКУ") + ": $" + saleBonus.ToString("N0"), 100);
		}
		if (saleVariant == 7 && flag)
		{
			float num4 = ((saleVeh.Model.Hash == Game.GenerateHash("titan")) ? 70f : 50f);
			if (saleVeh.HeightAboveGround > num4 && saleVeh.IsInAir)
			{
				if (Game.Player.WantedLevel < 2)
				{
					Game.Player.WantedLevel = 2;
				}
				GssiHint.Frame(SaleText("SCONTRA_HLP11", "На этой высоте вас видит полиция. Летите как можно ниже к земле."));
			}
		}
		if (saleVariant == 6 && saleStage == 0 && saleStallAt > 0 && Game.GameTime > saleStallAt && flag)
		{
			saleStage = 1;
			saleVeh.IsEngineRunning = false;
			saleVeh.IsDriveable = false;
			SpawnSaleAmbush();
			GTA.UI.Screen.ShowHelpText(SaleText("SCONTRA_RP_H2", "Машина сломалась. Подойдите к её передней части, чтобы починить."), 8000);
		}
		if (saleVariant == 6 && saleStage == 1)
		{
			Vector3 vector = saleVeh.Position + saleVeh.ForwardVector * (saleVeh.Model.Dimensions.frontTopRight.Y + 1.2f);
			World.DrawMarker(MarkerType.Cylinder, vector - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(1f, 1f, 0.6f), Color.FromArgb(120, 93, 182, 229));
			if (!character.IsInVehicle() && character.Position.DistanceTo(vector) < 1.8f)
			{
				if (saleRepairUntil == 0)
				{
					GssiHint.Frame(SaleText("SCONTRA_RP_H1", "Нажмите ~INPUT_FRONTEND_RIGHT~, чтобы починить машину."));
					if (Game.IsControlJustPressed(Control.FrontendRight) || Game.IsControlJustPressed(Control.Context))
					{
						saleRepairUntil = Game.GameTime + 20000;
						character.Task.StartScenarioInPlace("WORLD_HUMAN_WELDING");
					}
				}
			}
			else if (saleRepairUntil != 0 && character.Position.DistanceTo(vector) > 3f)
			{
				saleRepairUntil = 0;
				character.Task.ClearAll();
			}
			if (saleRepairUntil != 0)
			{
				GTA.UI.Screen.ShowSubtitle(SaleText("SCONTRA_RP_PR", "Защищайте ~b~машину~s~, пока её чинят.") + " " + Math.Max(0, (saleRepairUntil - Game.GameTime) / 1000) + " c", 100);
				if (Game.GameTime > saleRepairUntil)
				{
					character.Task.ClearAll();
					saleVeh.IsDriveable = true;
					saleVeh.IsEngineRunning = true;
					saleVeh.EngineHealth = Math.Max(saleVeh.EngineHealth, 600f);
					saleStage = 2;
					saleRepairUntil = 0;
					Notification.PostTicker("Машина починена. " + SaleText("SCONTRA_DROP", "Доставьте груз в ~y~точку сдачи."), isImportant: true);
				}
			}
			return;
		}
		if (saleCopsPending)
		{
			if (Game.Player.WantedLevel > 0)
			{
				GTA.UI.Screen.ShowSubtitle("Оторвитесь от полиции.", 100);
				return;
			}
			saleCopsPending = false;
			if (saleDrops.Count == 0)
			{
				DeliverSaleVehicle();
				return;
			}
			SetSaleBlip();
		}
		if (saleDrops.Count == 0)
		{
			DeliverSaleVehicle();
			return;
		}
		Vector3 vector2 = NearestSaleDrop(saleVeh.Position);
		if (vector2 != saleDrop)
		{
			SetSaleBlip();
		}
		float num5 = saleVeh.Position.DistanceTo2D(saleDrop);
		if (saleVariant == 4)
		{
			GTA.UI.Screen.ShowSubtitle("Трекер: " + (int)num5 + " м, " + Compass(saleVeh.Position, saleDrop), 100);
		}
		else if (saleDropsTotal > 1)
		{
			GTA.UI.Screen.ShowSubtitle(SaleText("SCONTRA_HUD_SC", "СДАНО") + ": " + saleDropsDone + "/" + saleDropsTotal + "  ·  " + num2 / 60000 + ":" + (num2 / 1000 % 60).ToString("00"), 100);
		}
		bool flag3;
		if (num == 1 && saleVariant != 9)
		{
			World.DrawMarker(MarkerType.Cylinder, saleDrop - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(50f, 50f, 250f), Color.FromArgb(60, 240, 200, 80));
			bool flag2 = num5 < 50f;
			if (flag2 && flag)
			{
				GssiHint.Frame(SaleText("SCONTRA_CDROP", "Нажмите ~INPUT_FRONTEND_RIGHT~, чтобы сбросить груз."));
			}
			flag3 = flag2 && flag && (Game.IsControlJustPressed(Control.FrontendRight) || Game.IsControlJustPressed(Control.VehicleHorn));
			if (flag3)
			{
				DropCrate();
			}
		}
		else if (saleVariant == 9)
		{
			int num6 = SaleEnemiesAlive();
			if (num5 < 400f && num6 > 0)
			{
				GTA.UI.Screen.ShowSubtitle(SaleText("SCONTRA_AIRCAE", "Уберите ~r~врагов.") + " (" + num6 + ")", 100);
			}
			World.DrawMarker(MarkerType.Cylinder, saleDrop - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(10f, 10f, 1.5f), Color.FromArgb(110, 240, 200, 80));
			flag3 = num6 == 0 && num5 < 15f && saleVeh.Speed < 3f && !saleVeh.IsInAir;
		}
		else if (num == 2)
		{
			if (saleVeh.Position.DistanceTo(saleDrop) < 300f)
			{
				World.DrawMarker(MarkerType.Cylinder, saleDrop - new Vector3(0f, 0f, 2f), Vector3.Zero, Vector3.Zero, new Vector3(25f, 25f, 6f), Color.FromArgb(110, 240, 200, 80));
			}
			flag3 = num5 < 25f && saleVeh.Speed < 4f;
		}
		else
		{
			if (num5 < 60f)
			{
				World.DrawMarker(MarkerType.Cylinder, saleDrop - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(5f, 5f, 1f), Color.FromArgb(120, 240, 200, 80));
			}
			flag3 = saleVeh.Position.DistanceTo(saleDrop) < 7f && saleVeh.Speed < 2f;
		}
		if (!flag3)
		{
			return;
		}
		saleDrops.Remove(saleDrop);
		saleDropsDone++;
		GssiLog.Write("cargo: sale drop " + saleDropsDone + "/" + saleDropsTotal);
		if (saleVariant == 2 && saleDropsDone == 1)
		{
			Game.Player.WantedLevel = 3;
			saleCopsPending = true;
			Assistant("SCONTRA_TXT_8", "За этой сдачей следила полиция. Оторвитесь, пока покупатель не запаниковал.");
			return;
		}
		if (saleVariant == 10 && saleDrops.Count == 0)
		{
			Game.Player.WantedLevel = 3;
		}
		if (saleDrops.Count > 0)
		{
			Notification.PostTicker("~g~Сдано " + saleDropsDone + " из " + saleDropsTotal + ".", isImportant: true);
			SetSaleBlip();
		}
		else
		{
			DeliverSaleVehicle();
		}
	}

	private void DropCrate()
	{
		try
		{
			Model model = new Model("prop_box_wood02a_pu");
			if (model.Request(1000))
			{
				Prop prop = World.CreateProp(model, saleVeh.Position - new Vector3(0f, 0f, 3f), dynamic: true, placeOnGround: false);
				if (prop != null)
				{
					prop.Velocity = saleVeh.Velocity * 0.6f;
					prop.MarkAsNoLongerNeeded();
				}
				model.MarkAsNoLongerNeeded();
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("cargo drop crate: " + ex.Message);
		}
	}

	private void EndSale()
	{
		foreach (Ped saleEnemy in saleEnemies)
		{
			if (saleEnemy != null && saleEnemy.Exists())
			{
				if (saleEnemy.AttachedBlip != null)
				{
					saleEnemy.AttachedBlip.Delete();
				}
				saleEnemy.MarkAsNoLongerNeeded();
			}
		}
		foreach (Vehicle saleEnemyCar in saleEnemyCars)
		{
			if (saleEnemyCar != null && saleEnemyCar.Exists())
			{
				if (saleEnemyCar.AttachedBlip != null)
				{
					saleEnemyCar.AttachedBlip.Delete();
				}
				saleEnemyCar.MarkAsNoLongerNeeded();
			}
		}
		saleEnemies.Clear();
		saleEnemyCars.Clear();
		if (saleBlip != null && saleBlip.Exists())
		{
			saleBlip.Delete();
		}
		if (saleVeh != null && saleVeh.Exists())
		{
			if (saleVeh.AttachedBlip != null)
			{
				saleVeh.AttachedBlip.Delete();
			}
			saleVeh.IsPersistent = false;
			saleVeh.MarkAsNoLongerNeeded();
		}
		if (saleWh >= 0)
		{
			sellReadyAt[saleWh] = Game.GameTime + 1800000;
			Notification.PostTicker((salePaid > 0) ? ("~b~" + SaleText("GB_SELL_BM_03", "Вы доставили особый груз") + ".~s~ Итого: $" + salePaid.ToString("N0")) : ("~r~" + SaleText("GB_SELL_BM_04", "Вы не смогли доставить особый груз") + "."), isImportant: true);
			if (state != null)
			{
				if (salePaid > 0)
				{
					CargoScreen.Add(state, "sales", 1L);
				}
				CargoCore.JobDone(state);
				state.Data["cargo.stat.earned"] = (CargoScreen.Stat(state, "earned") + salePaid).ToString();
				save();
			}
		}
		saleWh = -1;
		saleVeh = null;
		saleBlip = null;
		saleDrops.Clear();
	}

	public string[] SummaryLines(PlayerState s)
	{
		state = s;
		List<string> list = new List<string>();
		for (int i = 0; i < 22; i++)
		{
			BusinessState businessState = Wh(i);
			if (businessState != null)
			{
				list.Add(CargoCore.Names[i] + ": " + businessState.Stock + "/" + CargoCore.Capacity[CargoCore.SizeOf(i)] + (s.Data.ContainsKey("cargo.staff." + i) ? " (сотрудник в пути)" : ""));
			}
		}
		return list.ToArray();
	}

	public void Cleanup()
	{
		if (screen.Active)
		{
			screen.Close();
		}
		LeaveInterior();
		foreach (Blip value in blips.Values)
		{
			if (value != null && value.Exists())
			{
				value.Delete();
			}
		}
		blips.Clear();
		if (srcWh >= 0)
		{
			EndSource(ok: false, "скрипт перезагружен");
		}
		if (raidWh >= 0)
		{
			if (raidBlip != null && raidBlip.Exists())
			{
				raidBlip.Delete();
			}
			foreach (Ped raider in raiders)
			{
				if (raider != null && raider.Exists())
				{
					raider.Delete();
				}
			}
			raiders.Clear();
			raidWh = -1;
		}
		if (saleWh >= 0)
		{
			EndSale();
		}
		if (specVeh != null)
		{
			EndSpecialSale(ok: false);
		}
		if (mixedTruck != null)
		{
			EndMixedGoods(success: false);
		}
	}
}
