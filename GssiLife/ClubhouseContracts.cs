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

internal sealed class ClubhouseContracts
{
	private static readonly string[] Names = new string[10] { "Gunrunning", "Torched", "Fragile Goods", "Jailbreak", "Outrider", "Guns for Hire", "Nine Tenths of the Law", "By the Pound", "P.O.W.", "Cracked" };

	private static readonly int[] Pay = new int[10] { 15000, 15000, 3000, 20000, 3000, 14000, 6000, 12000, 20000, 6000 };

	private static readonly int[] LimitSec = new int[10] { 1800, 900, 900, 1800, 1800, 1800, 1800, 1800, 1800, 1800 };

	private static readonly Vector3[] PowEntry = new Vector3[3]
	{
		new Vector3(-1023.0995f, -2705.826f, 12.6907f),
		new Vector3(418.2871f, -978.9586f, 28.4265f),
		new Vector3(2465.094f, 4960.095f, 44.124f)
	};

	private static readonly Vector3[] PowClient = new Vector3[3]
	{
		new Vector3(-1063.7284f, -2692.1099f, -8.4101f),
		new Vector3(459.8763f, -994.7685f, 23.9149f),
		new Vector3(2443.1387f, 4986.8125f, 50.5648f)
	};

	private static readonly Vector3[] PowDrop = new Vector3[3]
	{
		new Vector3(294.0549f, -1448.8428f, 28.9666f),
		new Vector3(179.7816f, 3033.0366f, 42.9756f),
		new Vector3(225.353f, 379.0078f, 105.5171f)
	};

	private static readonly string[] PowGuardModel = new string[3] { "g_m_y_lost_01", "s_m_y_cop_01", "a_m_m_hillbilly_01" };

	private static readonly Vector3[] SafeAt = new Vector3[3]
	{
		new Vector3(83.7851f, 3710.7485f, 40.8322f),
		new Vector3(31.3278f, -2692.9026f, 11.7638f),
		new Vector3(977.656f, -104.683f, 74.582f)
	};

	private static readonly Vector3[] SafeDrop = new Vector3[3]
	{
		new Vector3(-3148.655f, 1043.2225f, 19.732f),
		new Vector3(-3148.655f, 1043.2225f, 19.732f),
		new Vector3(775.7865f, 4184.0396f, 40.7858f)
	};

	private static readonly string[] SafePlace = new string[3] { "BSC_B1B", "BSC_B1", "BSC_B0" };

	private static readonly string[] SafePlaceRu = new string[3] { "Stab City", "Pacific Allied Shipyard", "Клубхаус Lost" };

	private int crackUntil;

	private static readonly Vector3[] NineEntry = new Vector3[3]
	{
		new Vector3(-66.0629f, -535.4803f, 30.9105f),
		new Vector3(816.974f, -1321.205f, 25.077f),
		new Vector3(1414.1576f, 4398.523f, 42.97f)
	};

	private static readonly Vector3[] NineDrop = new Vector3[3]
	{
		new Vector3(261.0435f, 2579.0532f, 44.0821f),
		new Vector3(-500.8526f, 302.7271f, 82.2071f),
		new Vector3(1357.4602f, 3617.6865f, 33.8887f)
	};

	private static readonly string[] NinePlace = new string[3] { "GB_STEALSTRAP", "GB_STEALSTRA1", "GB_STEALSTRA2" };

	private static readonly string[] NinePlaceRu = new string[3] { "Въезжайте в ~y~тоннель.", "Езжайте на ~y~штрафстоянку.", "Езжайте в ~y~рыбацкий посёлок." };

	private static readonly string[] BikerBikes = new string[6] { "daemon", "hexer", "bagger", "zombiea", "wolfsbane", "nightblade" };

	private static readonly Vector3 PoundDrop = new Vector3(1912.5541f, 3292.1614f, 43.1224f);

	private static readonly string[] PoundGo = new string[3] { "BK_DEAL_SCRP", "BK_DEAL_CATF", "BK_DEAL_GOCF" };

	private static readonly string[] PoundGoRu = new string[3] { "Езжайте на ~y~свалку Роджера.", "Езжайте в ~y~Catfish View.", "Езжайте на ~y~птицефабрику." };

	private Prop package;

	private static readonly Vector3[] GunsPlace = new Vector3[3]
	{
		new Vector3(-1699.135f, -289.1163f, 50.8123f),
		new Vector3(1368.4822f, 1151.8783f, 112.759f),
		new Vector3(136.0228f, -1310.0361f, 28.069f)
	};

	private static readonly string[][] AllyModel = new string[3][]
	{
		new string[4] { "S_M_M_StrPreach_01", "A_F_Y_Business_02", "A_M_Y_Business_01", "A_M_Y_Business_01" },
		new string[4] { "G_M_Y_PoloGoon_01", "G_M_M_ChiBoss_01", "G_M_Y_PoloGoon_01", "G_M_Y_PoloGoon_01" },
		new string[4] { "S_M_M_HighSec_01", "S_M_M_HighSec_01", "S_F_Y_StripperLite", "S_F_Y_StripperLite" }
	};

	private static readonly Vector3[][] AllyAt = new Vector3[3][]
	{
		new Vector3[4]
		{
			new Vector3(-1685.231f, -292.0344f, 50.8919f),
			new Vector3(-1685.1431f, -292.7288f, 50.8919f),
			new Vector3(-1674.0114f, -301.9999f, 50.812f),
			new Vector3(-1706.1091f, -304.7366f, 50.8123f)
		},
		new Vector3[4]
		{
			new Vector3(1412.3198f, 1148.6179f, 113.3342f),
			new Vector3(1407.5155f, 1155.1915f, 113.443f),
			new Vector3(1407.9618f, 1154.4607f, 113.4431f),
			new Vector3(1412.726f, 1149.0525f, 113.3342f)
		},
		new Vector3[4]
		{
			new Vector3(126.1905f, -1284.3501f, 28.2829f),
			new Vector3(117.3476f, -1294.7556f, 28.2751f),
			new Vector3(93.7272f, -1292.0074f, 28.2688f),
			new Vector3(113.6609f, -1287.8943f, 27.4587f)
		}
	};

	private static readonly float[][] AllyHeading = new float[3][]
	{
		new float[4] { 176.3888f, 11.5891f, 55.5815f, 285.7864f },
		new float[4] { 333.9921f, 211.1986f, 26.9984f, 157.7915f },
		new float[4] { 194.1997f, 298.9994f, 289.1985f, 289.1985f }
	};

	private static readonly WeaponHash[][] AllyGun = new WeaponHash[3][]
	{
		new WeaponHash[4]
		{
			WeaponHash.SawnOffShotgun,
			WeaponHash.SMG,
			WeaponHash.AssaultRifle,
			WeaponHash.AssaultRifle
		},
		new WeaponHash[4]
		{
			WeaponHash.SMG,
			WeaponHash.AssaultRifle,
			WeaponHash.SMG,
			WeaponHash.SMG
		},
		new WeaponHash[4]
		{
			WeaponHash.SMG,
			WeaponHash.SMG,
			WeaponHash.PumpShotgun,
			WeaponHash.SNSPistol
		}
	};

	private static readonly Vector3[][] GunsFrom = new Vector3[3][]
	{
		new Vector3[3]
		{
			new Vector3(-1541.3187f, -313.391f, 46.7243f),
			new Vector3(-1536.4142f, -183.7483f, 54.2558f),
			new Vector3(-1765.0156f, -517.9686f, 37.722f)
		},
		new Vector3[2]
		{
			new Vector3(1300.425f, 938.8102f, 104.9546f),
			new Vector3(1289.9706f, 1321.8572f, 105.6687f)
		},
		new Vector3[3]
		{
			new Vector3(137.8386f, -1449.2722f, 28.218f),
			new Vector3(62.7883f, -1221.7012f, 28.4973f),
			new Vector3(257.6937f, -1286.118f, 28.139f)
		}
	};

	private readonly List<Ped> allies = new List<Ped>();

	private Ped contact;

	private int nextWaveAt;

	private int defendUntil;

	private static readonly string[] Info = new string[10] { "Езжайте на сделку с оружием, заберите кейсы, погрузите в фургон и отвезите в точку сдачи.", "Езжайте на место и сожгите боеприпасы коктейлями Молотова или взрывчаткой.", "Уничтожьте все фургоны Lost MC.", "Угоните тюремный автобус и довезите заключённых до вертолётов.", "На мотоцикле с двумя местами заберите связных и по одному отвезите в точку сдачи.", "Защищайте союзников, пока не выйдет время.", "Угоните мотоцикл и доставьте его в точку сдачи.", "Заберите товар у дилеров и отвезите в Grand Senora Desert.", "Вытащите клиента из плена и довезите до безопасного места.", "Найдите сейф, вскройте его и отвезите деньги в точку сдачи." };

	private readonly NativeMenu menu = new NativeMenu("", "CLUBHOUSE CONTRACTS");

	private readonly Random rng = new Random();

	private readonly List<Ped> enemies = new List<Ped>();

	private readonly List<Prop> props = new List<Prop>();

	private readonly List<Vehicle> vehicles = new List<Vehicle>();

	private readonly List<Blip> blips = new List<Blip>();

	private int job = -1;

	private int deadline;

	private int place;

	private int count;

	private int need;

	private int stage;

	private bool spawned;

	private Vector3 goalAt;

	private Blip goal;

	private Vehicle cargo;

	private PlayerState state;

	private Action save;

	private readonly HashSet<Vehicle> fleeing = new HashSet<Vehicle>();

	internal bool Active => job >= 0;

	internal ClubhouseContracts(ObjectPool pool)
	{
		pool.Add(menu);
	}

	internal bool ManagesVehicle(Vehicle v)
	{
		return v != null && (v == cargo || vehicles.Contains(v));
	}

	private static string T(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	internal static int[] Offered()
	{
		int num = Function.Call<int>(Hash.GET_CLOCK_DAY_OF_MONTH) + 31 * Function.Call<int>(Hash.GET_CLOCK_MONTH);
		int[] array = new int[3];
		for (int i = 0; i < 3; i++)
		{
			array[i] = (num * 3 + i) % Names.Length;
		}
		return array;
	}

	internal void Open(PlayerState s, Action saveState)
	{
		state = s;
		save = saveState;
		menu.Clear();
		if (job >= 0)
		{
			menu.Add(new NativeItem(T("CHMMD_UNAV2", "Другой контракт уже выполняется."))
			{
				Enabled = false
			});
			menu.Visible = true;
			return;
		}
		int[] array = Offered();
		for (int j = 0; j < 3; j++)
		{
			int i;
			int num = (i = array[j]);
			NativeItem nativeItem = new NativeItem(Names[num], Info[num] + " Время: " + LimitSec[num] / 60 + " мин.");
			nativeItem.AltTitle = "$" + Pay[num].ToString("N0");
			nativeItem.Activated += delegate
			{
				menu.Visible = false;
				Start(i);
			};
			menu.Add(nativeItem);
		}
		menu.Visible = true;
	}

	private void SetGoal(Vector3 at, string name, BlipColor color)
	{
		if (goal != null && goal.Exists())
		{
			goal.Delete();
		}
		goalAt = at;
		goal = BlipReg.Make(at);
		goal.Color = color;
		goal.ShowRoute = true;
		goal.Name = name;
	}

	private void Start(int k)
	{
		job = k;
		deadline = Game.GameTime + LimitSec[k] * 1000;
		count = 0;
		need = 0;
		stage = 0;
		spawned = false;
		cargo = null;
		switch (k)
		{
		case 0:
			place = rng.Next(McContractData.GunrunningCases.Length);
			SetGoal(McContractData.GunrunningVehicles[place][0], T("GB_UNLOAD_BLIP", "Сделка с оружием"), BlipColor.Yellow);
			Notification.PostTicker("~b~Оружие~s~: " + T("GB_UNLOAD_HELP", "Езжайте на ~y~сделку с оружием."), isImportant: true);
			break;
		case 1:
			place = rng.Next(McContractData.TorchedMunitions.Length);
			SetGoal(McContractData.TorchedMunitions[place][0], T("BA_PROP_BLIP", "Боеприпасы"), BlipColor.Yellow);
			Notification.PostTicker("~b~Поджог~s~: " + T("BA_H_INTRO", "Езжайте на место и сожгите боеприпасы."), isImportant: true);
			break;
		case 2:
			SpawnVans();
			Notification.PostTicker("~b~Хрупкий груз~s~: " + T("DV_SH_OBJ", "Уничтожьте фургоны Lost MC"), isImportant: true);
			break;
		case 3:
			place = rng.Next(3);
			SetGoal(McContractData.JailbreakBus[place], T("FP_BUS", "Тюремный автобус"), BlipColor.Blue);
			Notification.PostTicker("~b~Побег из тюрьмы~s~: " + T("FP_INTRO_STRAP", "Угоните тюремный автобус"), isImportant: true);
			break;
		case 4:
			place = rng.Next(McContractData.OutriderContacts.Length);
			need = 3;
			SetGoal(McContractData.OutriderPoints[place][0], "Связные", BlipColor.Blue);
			Notification.PostTicker("~b~Сопровождение~s~: " + T("SHU_OBJGET", "Заберите ~b~связного~s~ на мотоцикле."), isImportant: true);
			GTA.UI.Screen.ShowHelpText(T("SHU_H_2SEAT", "Чтобы забрать связного, нужен мотоцикл с двумя местами."), 8000);
			break;
		case 5:
			place = rng.Next(3);
			SetGoal(GunsPlace[place], "Союзники", BlipColor.Blue);
			Notification.PostTicker("~b~Наёмники~s~: " + T("LR_HELP_01", "Защитите союзников, чтобы получить деньги."), isImportant: true);
			break;
		case 6:
			place = rng.Next(3);
			SetGoal(NineEntry[place], "Мотоциклы", BlipColor.Yellow);
			Notification.PostTicker("~b~Право сильного~s~: " + T(NinePlace[place], NinePlaceRu[place]), isImportant: true);
			break;
		case 8:
			place = rng.Next(3);
			SetGoal(PowEntry[place], T((place == 1) ? "RES_BLPOL" : ((place == 2) ? "RES_BLONL" : "RES_BUDBL"), "Клиент"), BlipColor.Yellow);
			Notification.PostTicker("~b~P.O.W.~s~: " + T("BIGM_RESCD", "Спасите клиента"), isImportant: true);
			break;
		case 9:
			place = rng.Next(3);
			SetGoal(SafeAt[place], T(SafePlace[place], SafePlaceRu[place]), BlipColor.Yellow);
			Notification.PostTicker("~b~Взлом~s~: " + T("BSC_HELP_LI", "Вскройте сейф и доставьте деньги в точку сдачи."), isImportant: true);
			break;
		case 7:
			place = rng.Next(McContractData.PoundDealers.Length);
			SetGoal(McContractData.PoundDealers[place][0], T("BK_DEAL_DBLIP", "Дилер"), BlipColor.Yellow);
			Notification.PostTicker("~b~На вес~s~: " + T(PoundGo[place], PoundGoRu[place]), isImportant: true);
			break;
		}
		GssiLog.Write("clubhouse contract start " + Names[k] + " place " + place);
		McCalls.Queue(malcolm: true, McCalls.ContractRoot(k, place, rng.Next(6)), 3000);
	}

	private Ped Enemy(string model, Vector3 at, WeaponHash gun)
	{
		Model model2 = new Model(model);
		if (!model2.IsInCdImage || !model2.Request(3000))
		{
			return null;
		}
		Ped ped = World.CreatePed(model2, at, rng.Next(360));
		model2.MarkAsNoLongerNeeded();
		if (ped == null)
		{
			return null;
		}
		ped.Weapons.Give(gun, 400, equipNow: true, isAmmoLoaded: true);
		ped.RelationshipGroup = Game.GenerateHash("HATES_PLAYER");
		ped.Task.GuardCurrentPosition();
		Blip blip = ped.AddBlip();
		if (blip != null)
		{
			blip.Color = BlipColor.Red;
			blip.Scale = 0.7f;
		}
		enemies.Add(ped);
		return ped;
	}

	private Vehicle Car(string model, Vector3 at, float heading)
	{
		Model model2 = new Model(model);
		if (!model2.IsInCdImage || !model2.Request(4000))
		{
			return null;
		}
		Vehicle vehicle = World.CreateVehicle(model2, at, heading);
		MissionCar.Mark(vehicle);
		model2.MarkAsNoLongerNeeded();
		if (vehicle == null)
		{
			return null;
		}
		vehicle.IsPersistent = true;
		vehicles.Add(vehicle);
		return vehicle;
	}

	private void SpawnVans()
	{
		fleeing.Clear();
		Model model = new Model("g_m_y_lost_01");
		model.Request(3000);
		Vector3[] fragileVans = McContractData.FragileVans;
		foreach (Vector3 position in fragileVans)
		{
			Vehicle vehicle = Car("gburrito", World.GetNextPositionOnStreet(position), 0f);
			if (!(vehicle == null))
			{
				Ped ped = vehicle.CreatePedOnSeat(VehicleSeat.Driver, model);
				if (ped != null)
				{
					ped.Weapons.Give(WeaponHash.MicroSMG, 300, equipNow: false, isAmmoLoaded: true);
					ped.RelationshipGroup = Game.GenerateHash("HATES_PLAYER");
					Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, ped.Handle, vehicle.Handle, 20f, 786603);
					enemies.Add(ped);
				}
				Blip blip = vehicle.AddBlip();
				if (blip != null)
				{
					blip.Color = BlipColor.Red;
					blip.Name = "Фургон Lost MC";
				}
			}
		}
		model.MarkAsNoLongerNeeded();
		need = vehicles.Count;
	}

	private void SpawnScene()
	{
		spawned = true;
		switch (job)
		{
		case 0:
		{
			Vector3[] array2 = McContractData.GunrunningVehicles[place];
			cargo = Car("speedo", array2[0], 0f);
			if (cargo != null)
			{
				cargo.PlaceOnGround();
				Blip blip = cargo.AddBlip();
				if (blip != null)
				{
					blip.Color = BlipColor.Blue;
					blip.Name = "Фургон";
				}
			}
			Model model3 = new Model("prop_gun_case_01");
			Vector3[] array;
			if (model3.Request(3000))
			{
				array = McContractData.GunrunningCases[place];
				foreach (Vector3 position in array)
				{
					Prop prop = World.CreateProp(model3, position, dynamic: false, placeOnGround: false);
					if (!(prop == null))
					{
						prop.PositionNoOffset = position;
						prop.IsPositionFrozen = true;
						Blip blip = prop.AddBlip();
						if (blip != null)
						{
							blip.Color = BlipColor.Green;
							blip.Scale = 0.7f;
							blip.Name = "Кейс";
						}
						props.Add(prop);
					}
				}
				model3.MarkAsNoLongerNeeded();
			}
			need = props.Count;
			array = McContractData.GunrunningGuards[place];
			foreach (Vector3 position in array)
			{
				Enemy("g_m_m_armgoon_01", position, WeaponHash.AssaultRifle);
			}
			if (goal != null && goal.Exists())
			{
				goal.Delete();
				goal = null;
			}
			GTA.UI.Screen.ShowHelpText(T("GB_UNLOAD_HELPC", "Заберите кейсы с оружием и погрузите их в фургон."), 8000);
			break;
		}
		case 1:
		{
			Model model3 = new Model("prop_box_ammo03a_set");
			if (!model3.IsInCdImage)
			{
				model3 = new Model("prop_box_wood02a_pu");
			}
			Vector3[] array;
			if (model3.Request(3000))
			{
				array = McContractData.TorchedMunitions[place];
				foreach (Vector3 position in array)
				{
					Prop prop = World.CreateProp(model3, position, dynamic: false, placeOnGround: true);
					if (!(prop == null))
					{
						Blip blip = prop.AddBlip();
						if (blip != null)
						{
							blip.Color = BlipColor.Red;
							blip.Scale = 0.7f;
							blip.Name = T("BA_PROP_BLIP", "Боеприпасы");
						}
						props.Add(prop);
					}
				}
				model3.MarkAsNoLongerNeeded();
			}
			need = props.Count;
			array = McContractData.TorchedGuards[place];
			foreach (Vector3 position in array)
			{
				Enemy("g_m_m_chigoon_01", position, WeaponHash.MicroSMG);
			}
			Game.Player.Character.Weapons.Give(WeaponHash.Molotov, 10, equipNow: true, isAmmoLoaded: true);
			if (goal != null && goal.Exists())
			{
				goal.Delete();
				goal = null;
			}
			GTA.UI.Screen.ShowHelpText(T("BA_H_MOLO", "Вам выданы коктейли Молотова, чтобы сжечь боеприпасы."), 8000);
			break;
		}
		case 3:
		{
			cargo = Car("pbus", World.GetNextPositionOnStreet(McContractData.JailbreakBus[place]), 0f);
			if (cargo == null)
			{
				break;
			}
			Model model = new Model("s_m_m_prisguard_01");
			Model model2 = new Model("s_m_y_prisoner_01");
			if (model.Request(3000))
			{
				Ped ped = cargo.CreatePedOnSeat(VehicleSeat.Driver, model);
				if (ped != null)
				{
					ped.Weapons.Give(WeaponHash.Pistol, 100, equipNow: false, isAmmoLoaded: true);
					ped.RelationshipGroup = Game.GenerateHash("HATES_PLAYER");
					ped.Task.CruiseWithVehicle(cargo, 16f);
					enemies.Add(ped);
				}
				model.MarkAsNoLongerNeeded();
			}
			if (model2.Request(3000))
			{
				for (int i = 1; i <= 3; i++)
				{
					Ped ped2 = cargo.CreatePedOnSeat((VehicleSeat)i, model2);
					if (ped2 != null)
					{
						ped2.BlockPermanentEvents = true;
						ped2.RelationshipGroup = Game.Player.Character.RelationshipGroup;
					}
				}
				model2.MarkAsNoLongerNeeded();
			}
			if (goal != null && goal.Exists())
			{
				goal.Delete();
			}
			goal = cargo.AddBlip();
			goal.Color = BlipColor.Blue;
			goal.Name = T("FP_BUS", "Тюремный автобус");
			break;
		}
		}
		if (job == 4)
		{
			Model model3 = new Model("a_m_y_business_02");
			if (model3.Request(3000))
			{
				Vector3[] array3 = McContractData.OutriderContacts[place];
				for (int k = 0; k < need && k < array3.Length; k++)
				{
					Ped ped3 = World.CreatePed(model3, array3[k], rng.Next(360));
					if (!(ped3 == null))
					{
						ped3.IsPersistent = true;
						ped3.BlockPermanentEvents = true;
						ped3.RelationshipGroup = Game.Player.Character.RelationshipGroup;
						Blip blip = ped3.AddBlip();
						if (blip != null)
						{
							blip.Color = BlipColor.Blue;
							blip.Name = "Связной";
						}
						allies.Add(ped3);
					}
				}
				model3.MarkAsNoLongerNeeded();
			}
			if (goal != null && goal.Exists())
			{
				goal.Delete();
				goal = null;
			}
		}
		if (job == 8)
		{
			Model model3 = new Model("a_m_y_business_02");
			if (model3.Request(3000))
			{
				contact = World.CreatePed(model3, PowClient[place], rng.Next(360));
				model3.MarkAsNoLongerNeeded();
				if (contact != null)
				{
					contact.PositionNoOffset = PowClient[place];
					contact.IsPersistent = true;
					contact.BlockPermanentEvents = true;
					contact.RelationshipGroup = Game.Player.Character.RelationshipGroup;
					contact.IsInvincible = true;
					contact.IsPositionFrozen = true;
					contact.Task.Cower(-1);
					Blip blip = contact.AddBlip();
					if (blip != null)
					{
						blip.Color = BlipColor.Blue;
						blip.Name = T("RES_BUDBL", "Клиент");
					}
				}
			}
			Vector3[] array4 = ((place < McContractData.PowGuards.Length) ? McContractData.PowGuards[place] : new Vector3[0]);
			Vector3[] array = array4;
			foreach (Vector3 position in array)
			{
				Enemy(PowGuardModel[place], position, (place == 1) ? WeaponHash.Pistol : WeaponHash.MicroSMG);
			}
			for (int k = array4.Length; k < 6; k++)
			{
				Enemy(PowGuardModel[place], PowClient[place] + new Vector3((float)(rng.NextDouble() * 16.0 - 8.0), (float)(rng.NextDouble() * 16.0 - 8.0), 0f), (place == 1) ? WeaponHash.Pistol : WeaponHash.PumpShotgun);
			}
			if (place == 1)
			{
				Game.Player.WantedLevel = Math.Max(Game.Player.WantedLevel, 3);
			}
			if (goal != null && goal.Exists())
			{
				goal.Delete();
				goal = null;
			}
			Notification.PostTicker(T("RES_BUDDY1", "Спасите ~a~.").Replace("~a~", T("RES_BUDDY", "клиента")), isImportant: true);
		}
		if (job == 9)
		{
			Vector3[] array4 = McContractData.CrackedGuards[place];
			Vector3[] array = array4;
			foreach (Vector3 position in array)
			{
				Enemy("g_m_y_lost_01", position, WeaponHash.MicroSMG);
			}
			for (int k = array4.Length; k < 6; k++)
			{
				Enemy("g_m_y_lost_02", SafeAt[place] + new Vector3((float)(rng.NextDouble() * 20.0 - 10.0), (float)(rng.NextDouble() * 20.0 - 10.0), 0f), WeaponHash.PumpShotgun);
			}
			Notification.PostTicker(T("BSC_LOCATE", "Найдите сейф."), isImportant: true);
		}
		if (job == 6)
		{
			bool flag = place == 1;
			Vector3[] array5 = McContractData.NineBikes[place];
			for (int k = 0; k < array5.Length; k++)
			{
				Vehicle vehicle = Car(BikerBikes[rng.Next(BikerBikes.Length)], array5[k], rng.Next(360));
				if (!(vehicle == null))
				{
					Blip blip = vehicle.AddBlip();
					if (blip != null)
					{
						blip.Color = BlipColor.Blue;
						blip.Scale = 0.8f;
						blip.Name = "Мотоцикл";
					}
				}
			}
			Vector3[] array = McContractData.NineGuards[place];
			foreach (Vector3 position in array)
			{
				Enemy(flag ? "s_m_y_cop_01" : "g_m_y_lost_01", position, flag ? WeaponHash.Pistol : WeaponHash.MicroSMG);
			}
			if (goal != null && goal.Exists())
			{
				goal.Delete();
				goal = null;
			}
			Notification.PostTicker(T("GB_STEAL_OBJ4", "Угоните ~b~мотоцикл."), isImportant: true);
		}
		if (job == 7)
		{
			Vector3[] array = McContractData.PoundDealers[place];
			for (int j = 0; j < array.Length; j++)
			{
				Vector3 position = array[j];
				if (position.DistanceTo(McContractData.PoundDealers[place][0]) < 150f)
				{
					Enemy("g_m_y_ballaorig_01", position, WeaponHash.MicroSMG);
				}
			}
			if (goal != null && goal.Exists())
			{
				goal.Delete();
				goal = null;
			}
			Notification.PostTicker(T("BK_DEAL_KILL", "Уберите ~r~дилеров."), isImportant: true);
		}
		if (job == 5)
		{
			for (int k = 0; k < 4; k++)
			{
				Model model4 = new Model(AllyModel[place][k]);
				if (!model4.IsInCdImage || !model4.Request(3000))
				{
					continue;
				}
				Ped ped4 = World.CreatePed(model4, AllyAt[place][k], AllyHeading[place][k]);
				model4.MarkAsNoLongerNeeded();
				if (!(ped4 == null))
				{
					ped4.IsPersistent = true;
					ped4.Weapons.Give(AllyGun[place][k], 500, equipNow: true, isAmmoLoaded: true);
					ped4.RelationshipGroup = Game.Player.Character.RelationshipGroup;
					ped4.Task.GuardCurrentPosition();
					Blip blip = ped4.AddBlip();
					if (blip != null)
					{
						blip.Color = BlipColor.Blue;
						blip.Name = "Союзник";
					}
					allies.Add(ped4);
				}
			}
			need = allies.Count;
			defendUntil = Game.GameTime + 300000;
			nextWaveAt = Game.GameTime + 15000;
			if (goal != null && goal.Exists())
			{
				goal.Delete();
				goal = null;
			}
			GTA.UI.Screen.ShowHelpText(T("LR_HELP_07", "Защищайте союзников, пока не выйдет время. Задание провалится, если погибнут все."), 8000);
		}
		GssiLog.Write("clubhouse contract scene " + Names[job] + " props " + props.Count + " enemies " + enemies.Count);
	}

	internal void Tick(PlayerState s, Action saveState)
	{
		McCalls.Tick();
		state = s;
		save = saveState;
		if (job < 0)
		{
			return;
		}
		Ped character = Game.Player.Character;
		int num = deadline - Game.GameTime;
		if (character.IsDead || num <= 0)
		{
			End(ok: false);
			return;
		}
		string text = num / 60000 + ":" + (num / 1000 % 60).ToString("00");
		switch (job)
		{
		case 0:
			if (!spawned)
			{
				if (!(character.Position.DistanceTo(goalAt) < 200f))
				{
					GTA.UI.Screen.ShowSubtitle("Gunrunning  ·  " + text, 100);
					break;
				}
				SpawnScene();
			}
			if (cargo == null || !cargo.Exists() || cargo.IsDead)
			{
				Notification.PostTicker(T("GB_UNLOADLOSEV", "Фургон уничтожен"), isImportant: true);
				End(ok: false);
			}
			else if (stage == 0)
			{
				for (int num5 = props.Count - 1; num5 >= 0; num5--)
				{
					Prop prop = props[num5];
					if (prop == null || !prop.Exists())
					{
						props.RemoveAt(num5);
					}
					else if (!character.IsInVehicle() && !(character.Position.DistanceTo(prop.Position) > 2f))
					{
						GssiHint.Frame("~INPUT_CONTEXT~ Забрать кейс");
						if (Game.IsControlJustPressed(Control.Context))
						{
							if (prop.AttachedBlip != null)
							{
								prop.AttachedBlip.Delete();
							}
							prop.Delete();
							props.RemoveAt(num5);
							count++;
						}
					}
				}
				GTA.UI.Screen.ShowSubtitle(T("GB_HUDUNLOADCRAT", "КЕЙСОВ ПОГРУЖЕНО") + ": " + count + "/" + need + "  ·  " + text, 100);
				if (count >= need)
				{
					stage = 1;
					SetGoal(McContractData.GunrunningDrop[rng.Next(McContractData.GunrunningDrop.Length)], T("GB_HUDSAFEUNLOAD", "Точка сдачи"), BlipColor.Yellow);
					Notification.PostTicker("Все кейсы в фургоне. Отвезите фургон в точку сдачи.", isImportant: true);
				}
			}
			else
			{
				GTA.UI.Screen.ShowSubtitle("Gunrunning  ·  " + text, 100);
				if (cargo.Position.DistanceTo(goalAt) < 50f)
				{
					World.DrawMarker(MarkerType.Cylinder, goalAt - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(5f, 5f, 1.2f), Color.FromArgb(120, 240, 200, 80));
				}
				if (character.IsInVehicle(cargo) && cargo.Position.DistanceTo(goalAt) < 7f && cargo.Speed < 2f)
				{
					End(ok: true);
				}
			}
			break;
		case 1:
		{
			if (!spawned)
			{
				if (!(character.Position.DistanceTo(goalAt) < 200f))
				{
					GTA.UI.Screen.ShowSubtitle("Torched  ·  " + text, 100);
					break;
				}
				SpawnScene();
			}
			for (int num5 = props.Count - 1; num5 >= 0; num5--)
			{
				Prop prop = props[num5];
				if (prop == null || !prop.Exists() || Function.Call<bool>(Hash.IS_ENTITY_ON_FIRE, prop.Handle) || prop.Health < prop.MaxHealth || Function.Call<bool>(Hash.IS_EXPLOSION_IN_SPHERE, -1, prop.Position.X, prop.Position.Y, prop.Position.Z, 2.5f) || Function.Call<int>(Hash.GET_NUMBER_OF_FIRES_IN_RANGE, prop.Position.X, prop.Position.Y, prop.Position.Z, 1.8f) > 0)
				{
					if (prop != null && prop.Exists())
					{
						if (prop.AttachedBlip != null)
						{
							prop.AttachedBlip.Delete();
						}
						World.AddExplosion(prop.Position, ExplosionType.Molotov1, 0.3f, 0.2f);
						prop.Delete();
					}
					props.RemoveAt(num5);
					count++;
				}
			}
			GTA.UI.Screen.ShowSubtitle(T("BA_HUD", "БОЕПРИПАСЫ") + ": " + count + "/" + need + "  ·  " + text, 100);
			if (need > 0 && count >= need)
			{
				End(ok: true);
			}
			break;
		}
		case 2:
		{
			for (int num5 = vehicles.Count - 1; num5 >= 0; num5--)
			{
				Vehicle vehicle = vehicles[num5];
				if (vehicle != null && vehicle.Exists() && !vehicle.IsDead && vehicle.Driver != null && !vehicle.Driver.IsPlayer && !fleeing.Contains(vehicle) && Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, vehicle.Handle, character.Handle, true))
				{
					fleeing.Add(vehicle);
					Function.Call(Hash.TASK_VEHICLE_MISSION_PED_TARGET, vehicle.Driver.Handle, vehicle.Handle, character.Handle, 8, 25f, 786468, 1000f, 1000f, true);
				}
				if (!(vehicle != null) || !vehicle.Exists() || vehicle.IsDead || !(vehicle.EngineHealth > 0f))
				{
					if (vehicle != null && vehicle.Exists())
					{
						if (vehicle.AttachedBlip != null)
						{
							vehicle.AttachedBlip.Delete();
						}
						vehicle.IsPersistent = false;
						vehicle.MarkAsNoLongerNeeded();
					}
					vehicles.RemoveAt(num5);
					count++;
				}
			}
			GTA.UI.Screen.ShowSubtitle(T((vehicles.Count == 1) ? "DV_OBJ1" : "DV_OBJ", "Уничтожьте ~r~фургоны.") + "  " + count + "/" + need + "  ·  " + text, 100);
			if (need > 0 && count >= need)
			{
				End(ok: true);
			}
			break;
		}
		case 3:
			if (!spawned)
			{
				if (!(character.Position.DistanceTo(goalAt) < 300f))
				{
					GTA.UI.Screen.ShowSubtitle("Jailbreak  ·  " + text, 100);
					break;
				}
				SpawnScene();
			}
			if (cargo == null || !cargo.Exists() || cargo.IsDead)
			{
				End(ok: false);
			}
			else if (stage == 0)
			{
				GTA.UI.Screen.ShowSubtitle(T("FP_HIJACK", "Угоните ~b~тюремный автобус.") + "  ·  " + text, 100);
				if (character.IsInVehicle(cargo) && cargo.Driver == character)
				{
					stage = 1;
					Game.Player.WantedLevel = Math.Max(Game.Player.WantedLevel, 3);
					SetGoal(McContractData.JailbreakHelis[place], T("FP_DEST", "Вертолёты"), BlipColor.Yellow);
					Notification.PostTicker("~b~Связной:~s~ " + T("FP_HIJACK_TEXT", "Вертолёты ждут, гоните туда быстро."), isImportant: true);
				}
			}
			else
			{
				GTA.UI.Screen.ShowSubtitle(T("FP_DELIVER", "Доставьте заключённых к ~y~вертолётам.") + "  ·  " + text, 100);
				if (cargo.Position.DistanceTo(goalAt) < 80f)
				{
					World.DrawMarker(MarkerType.Cylinder, goalAt - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(8f, 8f, 1.5f), Color.FromArgb(120, 240, 200, 80));
				}
				if (character.IsInVehicle(cargo) && cargo.Position.DistanceTo(goalAt) < 12f && cargo.Speed < 2f)
				{
					End(ok: true);
				}
			}
			break;
		case 4:
		{
			if (!spawned)
			{
				if (!(character.Position.DistanceTo(goalAt) < 200f))
				{
					GTA.UI.Screen.ShowSubtitle("Outrider  ·  " + text, 100);
					break;
				}
				SpawnScene();
			}
			GTA.UI.Screen.ShowSubtitle(T("SHU_HUD_CON", "СВЯЗНЫХ ДОСТАВЛЕНО") + ": " + count + "/" + need + "  ·  " + text, 100);
			Vehicle currentVehicle = character.CurrentVehicle;
			bool flag = currentVehicle != null && currentVehicle.Driver == character && currentVehicle.Model.IsBike && currentVehicle.PassengerCapacity >= 1;
			if (contact == null)
			{
				int num7 = 0;
				foreach (Ped ally in allies)
				{
					if (ally == null || !ally.Exists() || ally.IsDead)
					{
						continue;
					}
					num7++;
					if (!flag || !(currentVehicle.Speed < 2f) || !(character.Position.DistanceTo(ally.Position) < 8f))
					{
						continue;
					}
					contact = ally;
					ally.Task.EnterVehicle(currentVehicle, VehicleSeat.Passenger, 8000, 2f);
					if (ally.AttachedBlip != null)
					{
						ally.AttachedBlip.Delete();
					}
					Vector3 nextPositionOnStreet2 = World.GetNextPositionOnStreet(McContractData.OutriderPoints[place][2]);
					SetGoal(nextPositionOnStreet2, T("SHU_GOTO_BLIP", "Точка сдачи"), BlipColor.Yellow);
					Notification.PostTicker(T("SHU_OBJDEL", "Доставьте связного в ~y~точку сдачи."), isImportant: true);
					break;
				}
				if (num7 == 0)
				{
					End(count > 0);
				}
			}
			else if (!contact.Exists() || contact.IsDead)
			{
				allies.Remove(contact);
				contact = null;
				if (goal != null && goal.Exists())
				{
					goal.Delete();
					goal = null;
				}
			}
			else if (flag && contact.IsInVehicle(currentVehicle) && currentVehicle.Position.DistanceTo(goalAt) < 10f && currentVehicle.Speed < 2f)
			{
				contact.Task.LeaveVehicle(currentVehicle, closeDoor: false);
				contact.IsPersistent = false;
				contact.MarkAsNoLongerNeeded();
				allies.Remove(contact);
				contact = null;
				count++;
				if (goal != null && goal.Exists())
				{
					goal.Delete();
					goal = null;
				}
				if (count >= need || allies.Count == 0)
				{
					End(ok: true);
				}
				else
				{
					Notification.PostTicker(T("SHU_OBJGET", "Заберите ~b~связного~s~ на мотоцикле."), isImportant: true);
				}
			}
			break;
		}
		case 8:
			if (!spawned)
			{
				if (!(character.Position.DistanceTo(goalAt) < 200f))
				{
					GTA.UI.Screen.ShowSubtitle("P.O.W.  ·  " + text, 100);
					break;
				}
				SpawnScene();
			}
			if (contact == null || !contact.Exists() || contact.IsDead)
			{
				GssiLog.Write("clubhouse contract P.O.W.: client lost, exists=" + (contact != null && contact.Exists()) + " stage " + stage);
				Notification.PostTicker(T("RES_DCONTACT", "Клиент погиб"), isImportant: true);
				End(ok: false);
				break;
			}
			if (stage == 0)
			{
				GTA.UI.Screen.ShowSubtitle(T("RES_BUDDY1", "Спасите ~a~.").Replace("~a~", T("RES_BUDDY", "клиента")) + "  ·  " + text, 100);
				if (character.Position.DistanceTo(contact.Position) < 3f)
				{
					stage = 1;
					contact.IsInvincible = false;
					contact.IsPositionFrozen = false;
					contact.Task.ClearAllImmediately();
					int num6 = Function.Call<int>(Hash.GET_PLAYER_GROUP, Game.Player.Handle);
					Function.Call(Hash.SET_PED_AS_GROUP_MEMBER, contact.Handle, num6);
					Function.Call(Hash.SET_PED_NEVER_LEAVES_GROUP, contact.Handle, true);
					if (contact.AttachedBlip != null)
					{
						contact.AttachedBlip.Delete();
					}
					SetGoal(PowDrop[place], T("RES_BLDROP", "Убежище"), BlipColor.Yellow);
					Notification.PostTicker(T("RES_BUDDY5", "Отвезите ~a~ в ~y~~a~.").Replace("~a~ ~s~", "клиента ").Replace("~HUD_COLOUR_YELLOW~~a~", "~y~убежище").Replace("~a~", "клиента"), isImportant: true);
				}
				break;
			}
			GTA.UI.Screen.ShowSubtitle("P.O.W.  ·  " + text, 100);
			if (character.Position.DistanceTo(goalAt) < 50f)
			{
				World.DrawMarker(MarkerType.Cylinder, goalAt - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(4f, 4f, 1.2f), Color.FromArgb(120, 240, 200, 80));
			}
			if (character.Position.DistanceTo(goalAt) < 7f && contact.Position.DistanceTo(goalAt) < 12f)
			{
				if (Game.Player.WantedLevel > 0)
				{
					GTA.UI.Screen.ShowSubtitle(T("BK_DEAL_COPS", "Оторвитесь от полиции."), 200);
					break;
				}
				Function.Call(Hash.REMOVE_PED_FROM_GROUP, contact.Handle);
				End(ok: true);
			}
			break;
		case 9:
			if (!spawned)
			{
				if (!(character.Position.DistanceTo(goalAt) < 200f))
				{
					GTA.UI.Screen.ShowSubtitle("Cracked  ·  " + text, 100);
					break;
				}
				SpawnScene();
			}
			if (stage == 0)
			{
				GTA.UI.Screen.ShowSubtitle(T("BSC_CRACK", "Вскройте ~b~сейф.") + "  ·  " + text, 100);
				if (character.Position.DistanceTo(SafeAt[place]) < 2.2f && !character.IsInVehicle())
				{
					if (crackUntil == 0)
					{
						GssiHint.Frame("~INPUT_CONTEXT~ Вскрыть сейф");
						if (Game.IsControlJustPressed(Control.Context))
						{
							crackUntil = Game.GameTime + 12000;
							character.Task.StartScenarioInPlace("PROP_HUMAN_BUM_BIN");
						}
					}
					else if (Game.GameTime > crackUntil)
					{
						character.Task.ClearAll();
						crackUntil = 0;
						stage = 1;
						SetGoal(SafeDrop[place], T("BSC_B2", "Точка сдачи"), BlipColor.Yellow);
						Notification.PostTicker(T("BSC_DELIVER", "Доставьте деньги в ~y~точку сдачи."), isImportant: true);
					}
					else
					{
						GTA.UI.Screen.ShowSubtitle("Вскрытие сейфа… " + Math.Max(0, (crackUntil - Game.GameTime) / 1000) + " c", 100);
					}
				}
				else if (crackUntil != 0)
				{
					crackUntil = 0;
					character.Task.ClearAll();
				}
			}
			else
			{
				GTA.UI.Screen.ShowSubtitle(T("BSC_CASHB", "ДЕНЬГИ") + "  ·  " + text, 100);
				if (character.Position.DistanceTo(goalAt) < 50f)
				{
					World.DrawMarker(MarkerType.Cylinder, goalAt - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(4f, 4f, 1.2f), Color.FromArgb(120, 240, 200, 80));
				}
				if (character.Position.DistanceTo(goalAt) < 6f && (!character.IsInVehicle() || character.CurrentVehicle.Speed < 2f))
				{
					End(ok: true);
				}
			}
			break;
		case 6:
			if (!spawned)
			{
				if (!(character.Position.DistanceTo(goalAt) < 220f) && !(character.Position.DistanceTo(McContractData.NineBikes[place][0]) < 220f))
				{
					GTA.UI.Screen.ShowSubtitle("Nine Tenths of the Law  ·  " + text, 100);
					break;
				}
				SpawnScene();
			}
			if (stage == 0)
			{
				GTA.UI.Screen.ShowSubtitle(T("GB_STEAL_OBJ4", "Угоните ~b~мотоцикл.") + "  ·  " + text, 100);
				int num4 = 0;
				foreach (Vehicle vehicle2 in vehicles)
				{
					if (vehicle2 == null || !vehicle2.Exists() || vehicle2.IsDead)
					{
						continue;
					}
					num4++;
					if (!character.IsInVehicle(vehicle2))
					{
						continue;
					}
					cargo = vehicle2;
					stage = 1;
					if (vehicle2.AttachedBlip != null)
					{
						vehicle2.AttachedBlip.Delete();
					}
					if (place == 1)
					{
						Game.Player.WantedLevel = Math.Max(Game.Player.WantedLevel, 2);
					}
					SetGoal(NineDrop[place], T("BK_DEAL_DRBL", "Точка сдачи"), BlipColor.Yellow);
					Notification.PostTicker("~b~Связной:~s~ " + ((place == 1) ? T("GBSTEALBITXT2", "Эти байки горячие. Сбросьте хвост, прежде чем везти их домой.") : T("GBSTEALBITXT1", "Надеюсь, эти байки того стоят. Выбирайтесь наружу.")), isImportant: true);
					break;
				}
				if (num4 == 0)
				{
					End(ok: false);
				}
				break;
			}
			if (cargo == null || !cargo.Exists() || cargo.IsDead)
			{
				End(ok: false);
				break;
			}
			GTA.UI.Screen.ShowSubtitle(T("GB_STEAL_OBJ3", "Доставьте мотоцикл в ~y~точку сдачи.") + "  ·  " + text, 100);
			if (cargo.Position.DistanceTo(goalAt) < 50f)
			{
				World.DrawMarker(MarkerType.Cylinder, goalAt - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(4f, 4f, 1.2f), Color.FromArgb(120, 240, 200, 80));
			}
			if (character.IsInVehicle(cargo) && cargo.Position.DistanceTo(goalAt) < 6f && cargo.Speed < 2f)
			{
				if (Game.Player.WantedLevel > 0)
				{
					GTA.UI.Screen.ShowSubtitle(T("BK_DEAL_COPS", "Оторвитесь от полиции."), 200);
				}
				else
				{
					End(ok: true);
				}
			}
			break;
		case 7:
			if (!spawned)
			{
				if (!(character.Position.DistanceTo(goalAt) < 200f))
				{
					GTA.UI.Screen.ShowSubtitle("By the Pound  ·  " + text, 100);
					break;
				}
				SpawnScene();
			}
			if (stage == 0)
			{
				int num2 = 0;
				Vector3 position = goalAt;
				foreach (Ped enemy in enemies)
				{
					if (!(enemy != null) || !enemy.Exists())
					{
						continue;
					}
					if (!enemy.IsDead)
					{
						num2++;
						continue;
					}
					position = enemy.Position;
					if (enemy.AttachedBlip != null)
					{
						enemy.AttachedBlip.Delete();
					}
				}
				GTA.UI.Screen.ShowSubtitle(T("BK_DEAL_KILL", "Уберите ~r~дилеров.") + "  (" + num2 + ")  ·  " + text, 100);
				if (num2 > 0)
				{
					break;
				}
				Model model2 = new Model("prop_drug_package");
				if (!model2.IsInCdImage)
				{
					model2 = new Model("prop_box_ammo04a");
				}
				if (model2.Request(3000))
				{
					package = World.CreateProp(model2, position + new Vector3(0f, 0f, 0.2f), dynamic: false, placeOnGround: true);
					model2.MarkAsNoLongerNeeded();
				}
				if (package != null)
				{
					Blip blip = package.AddBlip();
					if (blip != null)
					{
						blip.Color = BlipColor.Green;
						blip.Name = T("BK_DEAL_PBLIP", "Товар");
					}
				}
				stage = 1;
				Notification.PostTicker(T("BK_DEAL_RETP", "Заберите ~a~.").Replace("~a~", T("BK_DEAL_PACK", "товар")), isImportant: true);
				break;
			}
			if (stage == 1)
			{
				GTA.UI.Screen.ShowSubtitle("By the Pound  ·  " + text, 100);
				if (package == null || !package.Exists())
				{
					End(ok: false);
				}
				else
				{
					if (character.IsInVehicle() || !(character.Position.DistanceTo(package.Position) < 2f))
					{
						break;
					}
					GssiHint.Frame("~INPUT_CONTEXT~ Забрать товар");
					if (Game.IsControlJustPressed(Control.Context))
					{
						if (package.AttachedBlip != null)
						{
							package.AttachedBlip.Delete();
						}
						package.Delete();
						package = null;
						stage = 2;
						Game.Player.WantedLevel = Math.Max(Game.Player.WantedLevel, 2);
						SetGoal(PoundDrop, T("BK_DEAL_BLDES", "Grand Senora Desert"), BlipColor.Yellow);
						Notification.PostTicker("~b~Связной:~s~ " + T("BK_DEAL_TXT4", "Похоже, там полный бардак. Делайте что угодно, но уйдите с радаров."), isImportant: true);
					}
				}
				break;
			}
			GTA.UI.Screen.ShowSubtitle(T("BK_DEAL_DROP", "Доставьте ~a~ в ~y~Grand Senora Desert.").Replace("~a~", T("BK_DEAL_PACK", "товар")) + "  ·  " + text, 100);
			if (character.Position.DistanceTo(goalAt) < 50f)
			{
				World.DrawMarker(MarkerType.Cylinder, goalAt - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(4f, 4f, 1.2f), Color.FromArgb(120, 240, 200, 80));
			}
			if (character.Position.DistanceTo(goalAt) < 6f && (!character.IsInVehicle() || character.CurrentVehicle.Speed < 2f))
			{
				if (Game.Player.WantedLevel > 0)
				{
					GTA.UI.Screen.ShowSubtitle(T("BK_DEAL_COPS", "Оторвитесь от полиции."), 200);
				}
				else
				{
					End(ok: true);
				}
			}
			break;
		case 5:
		{
			if (!spawned)
			{
				if (!(character.Position.DistanceTo(goalAt) < 150f))
				{
					GTA.UI.Screen.ShowSubtitle("Guns for Hire  ·  " + text, 100);
					break;
				}
				SpawnScene();
			}
			int num2 = 0;
			foreach (Ped ally2 in allies)
			{
				if (ally2 != null && ally2.Exists() && !ally2.IsDead)
				{
					num2++;
				}
				else if (ally2 != null && ally2.Exists() && ally2.AttachedBlip != null)
				{
					ally2.AttachedBlip.Delete();
				}
			}
			if (num2 == 0)
			{
				Notification.PostTicker(T("LR_FAIL", "Вы не смогли защитить союзников"), isImportant: true);
				End(ok: false);
				break;
			}
			int num3 = defendUntil - Game.GameTime;
			GTA.UI.Screen.ShowSubtitle(T("LR_DEFEND", "Защитите ~b~союзников.") + "  " + num2 + "/" + need + "  ·  " + Math.Max(0, num3 / 60000) + ":" + (Math.Max(0, num3 / 1000) % 60).ToString("00"), 100);
			if (num3 <= 0)
			{
				count = num2;
				End(ok: true);
				break;
			}
			if (Game.GameTime > nextWaveAt)
			{
				nextWaveAt = Game.GameTime + 45000;
				Vector3[] array = GunsFrom[place];
				Vector3 nextPositionOnStreet = World.GetNextPositionOnStreet(array[rng.Next(array.Length)]);
				Vehicle vehicle = Car("cavalcade", nextPositionOnStreet, 0f);
				Model model = new Model("g_m_y_lost_02");
				if (vehicle != null && model.Request(3000))
				{
					for (int i = -1; i <= 2; i++)
					{
						Ped ped = vehicle.CreatePedOnSeat((VehicleSeat)i, model);
						if (!(ped == null))
						{
							ped.Weapons.Give(WeaponHash.MicroSMG, 500, equipNow: true, isAmmoLoaded: true);
							ped.RelationshipGroup = Game.GenerateHash("HATES_PLAYER");
							Blip blip = ped.AddBlip();
							if (blip != null)
							{
								blip.Color = BlipColor.Red;
								blip.Scale = 0.7f;
							}
							enemies.Add(ped);
						}
					}
					if (vehicle.Driver != null)
					{
						Function.Call(Hash.TASK_VEHICLE_MISSION_COORS_TARGET, vehicle.Driver.Handle, vehicle.Handle, GunsPlace[place].X, GunsPlace[place].Y, GunsPlace[place].Z, 4, 25f, 786469, 3f, 10f, true);
					}
					model.MarkAsNoLongerNeeded();
					Notification.PostTicker("~r~Связной:~s~ " + T("LR_GANG_CHASE", "Вот оно, они идут всерьёз."), isImportant: true);
				}
			}
			{
				foreach (Ped enemy2 in enemies)
				{
					if (enemy2 != null && enemy2.Exists() && !enemy2.IsDead && enemy2.Position.DistanceTo(GunsPlace[place]) < 60f && !enemy2.IsInCombat)
					{
						enemy2.Task.Combat(character);
					}
				}
				break;
			}
		}
		}
	}

	private void End(bool ok)
	{
		int num = job;
		job = -1;
		if (goal != null && goal.Exists())
		{
			goal.Delete();
		}
		goal = null;
		foreach (Prop prop in props)
		{
			if (prop != null && prop.Exists())
			{
				if (prop.AttachedBlip != null)
				{
					prop.AttachedBlip.Delete();
				}
				prop.Delete();
			}
		}
		props.Clear();
		foreach (Ped enemy in enemies)
		{
			if (enemy != null && enemy.Exists())
			{
				if (enemy.AttachedBlip != null)
				{
					enemy.AttachedBlip.Delete();
				}
				enemy.MarkAsNoLongerNeeded();
			}
		}
		enemies.Clear();
		Ped character = Game.Player.Character;
		foreach (Vehicle vehicle in vehicles)
		{
			if (!(vehicle == null) && vehicle.Exists())
			{
				if (vehicle.AttachedBlip != null)
				{
					vehicle.AttachedBlip.Delete();
				}
				if (ok && vehicle == cargo && character.IsInVehicle(vehicle))
				{
					character.Task.LeaveVehicle(vehicle, closeDoor: false);
					Script.Wait(1200);
				}
				vehicle.IsPersistent = false;
				vehicle.MarkAsNoLongerNeeded();
			}
		}
		vehicles.Clear();
		cargo = null;
		foreach (Ped ally in allies)
		{
			if (ally != null && ally.Exists())
			{
				if (ally.AttachedBlip != null)
				{
					ally.AttachedBlip.Delete();
				}
				ally.IsPersistent = false;
				ally.MarkAsNoLongerNeeded();
			}
		}
		if (contact != null && contact.Exists() && !allies.Contains(contact))
		{
			if (contact.AttachedBlip != null)
			{
				contact.AttachedBlip.Delete();
			}
			contact.IsPersistent = false;
			contact.MarkAsNoLongerNeeded();
		}
		allies.Clear();
		contact = null;
		crackUntil = 0;
		if (package != null && package.Exists())
		{
			if (package.AttachedBlip != null)
			{
				package.AttachedBlip.Delete();
			}
			package.Delete();
		}
		package = null;
		if (num < 0)
		{
			return;
		}
		if (ok)
		{
			int num2 = Pay[num];
			if (num == 5 && count >= need)
			{
				num2 += 2000;
			}
			if (num == 4 && need > 0)
			{
				num2 = Pay[num] * count / need;
			}
			GssiLedger.Income("mc_clubhouse", num2, "Контракт клубхауса");
			if (state != null)
			{
				state.Data.TryGetValue("clubhouse.contracts.done", out var value);
				int.TryParse(value, out var result);
				state.Data["clubhouse.contracts.done"] = (result + 1).ToString();
				state.Data.TryGetValue("clubhouse.contracts.earned", out var value2);
				long.TryParse(value2, out var result2);
				state.Data["clubhouse.contracts.earned"] = (result2 + num2).ToString();
				CargoCore.JobDone(state);
				try
				{
					save();
				}
				catch (Exception ex)
				{
					GssiLog.Write("clubhouse contract save: " + ex.Message);
				}
			}
			Notification.PostTicker("~g~" + Names[num] + " выполнен:~s~ $" + num2.ToString("N0"), isImportant: true);
		}
		else
		{
			Notification.PostTicker("~r~" + Names[num] + " провален.", isImportant: true);
		}
		GssiLog.Write("clubhouse contract end " + Names[num] + " ok=" + ok);
	}

	internal void Cleanup()
	{
		if (job >= 0)
		{
			End(ok: false);
		}
	}
}
