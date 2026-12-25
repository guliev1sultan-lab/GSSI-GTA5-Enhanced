using System;
using System.Collections.Generic;
using System.Globalization;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class SmallBusinesses
{
	private static readonly string[] NoYes = new string[2] { "Нет", "Да" };

	internal static readonly Random Rng = new Random();

	private static readonly string[] AgencyMissionSets = new string[26]
	{
		"Entity_Set_Moving", "Entity_Set_M_Golf_Intro", "Entity_Set_M_Setup", "Entity_Set_M_Nightclub", "Entity_Set_M_Yacht", "Entity_Set_M_Promoter", "Entity_Set_M_Limo_Photo", "Entity_Set_M_Limo_Wallet", "Entity_Set_M_The_Way", "Entity_Set_M_Billionaire",
		"Entity_Set_M_Families", "Entity_Set_M_Ballas", "Entity_Set_M_Hood", "Entity_Set_M_Fire_Booth", "Entity_Set_M_50", "Entity_Set_M_Taxi", "Entity_Set_M_Gone_Golfing", "Entity_Set_M_Motel", "Entity_Set_M_Construction", "Entity_Set_M_Hit_List",
		"Entity_Set_M_Tuner", "Entity_Set_M_Attack", "Entity_Set_M_Vehicles", "Entity_Set_M_Trip_01", "Entity_Set_M_Trip_02", "Entity_Set_M_Trip_03"
	};

	internal static readonly Vector3[] AgencyGarage = new Vector3[4]
	{
		new Vector3(-615.79f, -738.3f, 26.86f),
		new Vector3(-986.93f, -764.86f, 14.72f),
		new Vector3(-1030.96f, -411.51f, 32.27f),
		new Vector3(359.15f, -74.61f, 66.11f)
	};

	internal static readonly Vector3[] AgencyArmory = new Vector3[4]
	{
		new Vector3(-579.51f, -726.76f, 120.605f),
		new Vector3(-1014.035f, -769.58f, 69.49f),
		new Vector3(-1033.714f, -422.65f, 71.46f),
		new Vector3(378.77f, -47.66f, 110.96f)
	};

	internal static readonly Vector3[] AgencyDesk = new Vector3[4]
	{
		new Vector3(-579.153f, -712.76f, 115.8f),
		new Vector3(-999.8f, -769.84f, 64.69f),
		new Vector3(-1027.259f, -435.345f, 66.66f),
		new Vector3(373.9f, -60.9f, 106.16f)
	};

	internal static readonly string[] HitTrophy = new string[8] { "Entity_Set_M_Taxi", "Entity_Set_M_Gone_Golfing", "Entity_Set_M_Motel", "Entity_Set_M_Hit_List", "Entity_Set_M_Attack", "Entity_Set_M_Construction", "Entity_Set_M_Tuner", "Entity_Set_M_Vehicles" };

	internal static int ContractsCache;

	internal static int HitsCache;

	internal static bool SkipArcadeFloor;

	internal static readonly Vector3 MctChair = new Vector3(2720.05f, -363.48f, -53.98f);

	private static readonly ArcadeScreen ArcadeLaptop = new ArcadeScreen();

	private static readonly Vector3[] LaptopChair = new Vector3[2]
	{
		new Vector3(2702.5266f, -369.45f, -55.1784f),
		new Vector3(2726.55f, -377.3595f, -47.8f)
	};

	private static readonly float[] LaptopYaw = new float[2] { 90f, -175f };

	private static readonly Vector3[,] LaptopArea = new Vector3[2, 2]
	{
		{
			new Vector3(2701.9f, -370.5f, -55.8f),
			new Vector3(2703.1f, -370.4f, -53.8f)
		},
		{
			new Vector3(2727.8f, -377.2f, -48.4f),
			new Vector3(2726.6f, -377.1f, -46.4f)
		}
	};

	private static ChairSeat[] arcadeChairs;

	private static int seatedLaptop = -1;

	private static bool laptopAutoOpen;

	private static ArcadeGarage garage;

	private static Ped wendy;

	private static NightclubBar arcadeBar;

	private static int basementInterior;

	private static int basementDecor = -1;

	private static int basementSeen;

	private static Blip arcLaptopBlip;

	private static Blip arcMctBlip;

	private static bool arcHelpShown;

	internal static ArcadeGarage Garage => garage ?? (garage = new ArcadeGarage());

	private static NightclubBar ArcadeBar => arcadeBar ?? (arcadeBar = new NightclubBar(NightclubBar.ArcadeSpot, isArcade: true));

	private static PropertyDef.Option Opt(string label, string[] names, long[] prices)
	{
		PropertyDef.Option option = new PropertyDef.Option();
		option.Label = label;
		option.Names = names;
		option.Prices = prices;
		return option;
	}

	private static long[] Free(int n)
	{
		return new long[n];
	}

	internal static void Register()
	{
		if (PropertyRegistry.All.Count <= 0)
		{
			PropertyRegistry.All.Add(Agency());
			PropertyRegistry.All.Add(Salvage());
			PropertyRegistry.All.Add(Garment());
			PropertyRegistry.All.Add(CarWash());
			PropertyRegistry.All.Add(Smoke());
			PropertyRegistry.All.Add(Higgins());
			PropertyRegistry.All.Add(Arcade());
			PropertyRegistry.All.Add(Bail());

			PropertyRegistry.All.Add(FacilityCatalog.Def());
			PropertyRegistry.All.Add(McKenzieCatalog.Def());
			StoryBiz.Register();
		}
	}

	private static bool Owns(PlayerState s, string category)
	{
		foreach (BusinessState value in s.Businesses.Values)
		{
			if (value.Owned && value.Category == category)
			{
				return true;
			}
		}
		return false;
	}

	private static PropertyDef Agency()
	{
		PropertyDef propertyDef = new PropertyDef();
		propertyDef.Category = "agency";
		propertyDef.Title = "Агентство F. Clinton and Partner";
		propertyDef.Brand = "Агентство";
		propertyDef.Blip = 826;
		propertyDef.SafeCap = 250000;
		PropertyDef propertyDef2 = propertyDef;
		propertyDef2.Sites = new PropertyDef.Site[4]
		{
			new PropertyDef.Site
			{
				Name = "Little Seoul",
				Price = 2010000L,
				Entrance = new Vector3(-591.11f, -707.96f, 35.28f),
				Inside = new Vector3(-586.7f, -709.27f, 112f),
				ExteriorIpl = "sf_fixeroffice_kt1_08"
			},
			new PropertyDef.Site
			{
				Name = "Vespucci Canals",
				Price = 2145000L,
				Entrance = new Vector3(-1038.72f, -758.01f, 18.84f),
				Inside = new Vector3(-996.65f, -762.361f, 60.876f),
				ExteriorIpl = "sf_fixeroffice_kt1_05"
			},
			new PropertyDef.Site
			{
				Name = "Rockford Hills",
				Price = 2415000L,
				Entrance = new Vector3(-1019.17f, -414.74f, 38.62f),
				Inside = new Vector3(-1019.446f, -435.0184f, 62.85f),
				ExteriorIpl = "sf_fixeroffice_bh1_05"
			},
			new PropertyDef.Site
			{
				Name = "Hawick",
				Price = 2830000L,
				Entrance = new Vector3(391.31f, -75.76f, 67.18f),
				Inside = new Vector3(379.74f, -66.6f, 102.35f),
				ExteriorIpl = "sf_fixeroffice_hw1_08"
			}
		};
		propertyDef2.SafeDoorFor = delegate(PropertyDef def, BusinessState b)
		{
			Vector3[] array = new Vector3[4]
			{
				new Vector3(-577.9704f, -715.6574f, 116.8556f),
				new Vector3(-1003.0128f, -771.1071f, 65.7448f),
				new Vector3(-1030.1279f, -433.3244f, 67.7117f),
				new Vector3(373.6975f, -57.6368f, 107.2136f)
			};
			float[] array2 = new float[4] { 269.85f, 180f, 117f, 70f };
			int num = Math.Max(0, Math.Min(3, b.Location));
			def.SafeDoorModel = 971119102;
			def.SafeDoor = array[num];
			def.SafeDoorHeading = array2[num];
			def.SafeOfficeDictionary = "anim@amb@office@boss@vault@right@male@";
		};
		string[] names = new string[9] { "Обои 1", "Обои 2", "Обои 3", "Обои 4", "Обои 5", "Обои 6", "Обои 7", "Обои 8", "Обои 9" };
		propertyDef2.Options = new PropertyDef.Option[5]
		{
			Opt("Оружейная", NoYes, new long[2] { 0L, 720000L }),
			Opt("Жилые комнаты", NoYes, new long[2] { 0L, 275000L }),
			Opt("Мастерская машин", NoYes, new long[2] { 0L, 800000L }),
			Opt("Обои", names, new long[9] { 0L, 208500L, 232500L, 259500L, 286500L, 322500L, 360000L, 400500L, 442500L }),
			Opt("Картины", new string[3] { "Power & Money", "Pop & Hype", "Loyalty & Respect" }, new long[3] { 0L, 265000L, 340000L })
		};
		propertyDef2.DailyIncome = (PlayerState s, BusinessState b) => Math.Min(40, AgencyContracts(s, b) / 5) * 500;
		propertyDef2.Sets = delegate(BusinessState b, Action<string, bool> set, Func<int, int> ch)
		{
			bool flag = ch(0) == 1;
			set("Entity_Set_Armoury", flag);
			set("Entity_Set_Standard_Office", !flag);
			set("Entity_Set_Blocker", ch(1) != 1);
			for (int i = 1; i <= 9; i++)
			{
				set("Entity_Set_Wpaper_" + i, i == ch(3) + 1);
			}
			for (int i = 1; i <= 3; i++)
			{
				set("Entity_Set_Art_" + i, i == ch(4) + 1);
			}
			set("Entity_Set_Tint_AG", arg2: true);
			set("Entity_Set_Spare_Seats", arg2: false);
			set("Entity_Set_Moving", arg2: false);
			set("Entity_Set_Player_Seats", arg2: false);
			set("Entity_Set_Player_Desk", arg2: true);
			for (int i = 1; i <= 6; i++)
			{
				set("Entity_set_disc_0" + i, arg2: false);
			}
			string[] agencyMissionSets = AgencyMissionSets;
			foreach (string arg in agencyMissionSets)
			{
				set(arg, arg2: false);
			}
			set("Entity_Set_M_50", AgencyContractsDone(b) >= 50);
			for (int k = 0; k < HitTrophy.Length; k++)
			{
				set(HitTrophy[k], AgencyHitDone(b, k));
			}
		};
		propertyDef2.Tints = delegate(int id, BusinessState b)
		{
			Function.Call(Hash.SET_INTERIOR_ENTITY_SET_TINT_INDEX, id, "Entity_Set_Tint_AG", 3);
			Function.Call(Hash.SET_INTERIOR_ENTITY_SET_TINT_INDEX, id, "Entity_Set_Tints", 3);
		};
		return propertyDef2;
	}

	private static int AgencyContractsDone(BusinessState b)
	{
		return ContractsCache;
	}

	private static bool AgencyHitDone(BusinessState b, int k)
	{
		return (HitsCache & (1 << k)) != 0;
	}

	internal static int AgencyHits(PlayerState state, BusinessState agency)
	{
		string value;
		int result;
		return (state.Data.TryGetValue(agency.Id + ".hits", out value) && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result)) ? result : 0;
	}

	internal static int AgencyContracts(PlayerState state, BusinessState agency)
	{
		string value;
		int result;
		return (state.Data.TryGetValue(agency.Id + ".contracts", out value) && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result)) ? Math.Max(0, result) : 0;
	}

	private static PropertyDef Salvage()
	{
		PropertyDef d = new PropertyDef
		{
			Category = "salvage_yard",
			Title = "Свалка Red's Auto Parts",
			Brand = "Свалка",
			Blip = 867,
			SafeCap = 100000,
			InteriorIpl = "m23_2_dlc_int_salvage",
			Probe = new Vector3(1077.276f, -2274.876f, -50f),
			SafePoint = new Vector3(1083.843f, -2275.57f, -50f)
		};
		d.SafeDoorFor = delegate(PropertyDef def, BusinessState b)
		{
			bool flag = def.Choice(b, 3) == 1;
			def.SafeDoorModel = (flag ? (-876374350) : 441705424);
			def.SafeDoor = (flag ? new Vector3(1074.3319f, -2285.4062f, -46.543f) : new Vector3(1075.1292f, -2284.8286f, -46.8328f));
			def.SafeDoorHeading = 180f;
			def.SafeSceneAtDoor = flag;
		};
		Vector3 inside = new Vector3(1098.964f, -2266.814f, -50f);
		d.Sites = new PropertyDef.Site[5]
		{
			new PropertyDef.Site
			{
				Name = "Paleto Bay",
				Price = 1620000L,
				Entrance = new Vector3(-193.6194f, 6267.33f, 31.47225f),
				Inside = inside
			},
			new PropertyDef.Site
			{
				Name = "Sandy Shores",
				Price = 2030000L,
				Entrance = new Vector3(2512.824f, 4108.924f, 38.59916f),
				Inside = inside
			},
			new PropertyDef.Site
			{
				Name = "Murrieta Heights",
				Price = 2420000L,
				Entrance = new Vector3(1191.466f, -1261.536f, 35.15042f),
				Inside = inside
			},
			new PropertyDef.Site
			{
				Name = "Strawberry",
				Price = 2570000L,
				Entrance = new Vector3(-15.02527f, -1310.4f, 29.24864f),
				Inside = inside
			},
			new PropertyDef.Site
			{
				Name = "La Puerta",
				Price = 2690000L,
				Entrance = new Vector3(-512.0999f, -1738.441f, 19.27324f),
				Inside = inside
			}
		};
		long[] prices = new long[9] { 0L, 75000L, 75000L, 75000L, 75000L, 75000L, 75000L, 75000L, 75000L };
		d.Options = new PropertyDef.Option[5]
		{
			Opt("Цвет", new string[9] { "Серый", "Цвет 2", "Цвет 3", "Цвет 4", "Цвет 5", "Цвет 6", "Цвет 7", "Цвет 8", "Цвет 9" }, prices),
			Opt("Торговые скидки", NoYes, new long[2] { 0L, 450000L }),
			Opt("Эвакуатор", new string[3] { "Нет", "Старый эвакуатор", "Новый эвакуатор" }, new long[3] { 0L, 650000L, 1100000L }),
			Opt("Сейф в стене (до $250,000)", NoYes, new long[2] { 0L, 750000L }),
			Opt("Персонал (быстрее разборка)", NoYes, new long[2] { 0L, 625000L })
		};
		d.Sets = delegate(BusinessState b, Action<string, bool> set, Func<int, int> ch)
		{
			set("set_mechanic_basic", ch(4) == 0);
			set("set_mechanic_upgrade", ch(4) == 1);
			set("set_safe_basic", ch(3) == 0);
			set("set_safe_upgrade", ch(3) == 1);
			set("set_car_lift_01_down", arg2: true);
			set("set_car_lift_02_down", arg2: true);
			set("set_tint_b", arg2: true);
		};
		d.DailyIncome = delegate(PlayerState s, BusinessState b)
		{
			int num = SalvageTow.Reputation(s, b);
			SalvageTow.SetReputation(s, b, num - 1);
			return Math.Min(24000, num * 4000);
		};
		d.OnPurchased = delegate(PlayerState s, BusinessState b)
		{
			if (d.Choice(b, 3) != 1)
			{
			}
		};
		d.Tick = delegate(PlayerState s, BusinessState b, Action save)
		{
			SalvageTow.TickLifts(s, b, save);
		};
		d.Inside = SalvageComputer.Inside;
		return d;
	}

	internal static int SalvageSafeCap(BusinessState b)
	{
		PropertyDef propertyDef = PropertyRegistry.Find("salvage_yard");
		return (propertyDef != null && propertyDef.Choice(b, 3) == 1) ? 250000 : 100000;
	}

	private static PropertyDef Garment()
	{
		PropertyDef propertyDef = new PropertyDef();
		propertyDef.Category = "garment_factory";
		propertyDef.Title = "Швейная фабрика Darnell Bros";
		propertyDef.Brand = "Фабрика";
		propertyDef.Blip = 885;
		propertyDef.SafeCap = 100000;
		propertyDef.Probe = new Vector3(752.31f, -997.24f, -47f);
		propertyDef.SafeDoorModel = -1328222651;
		propertyDef.SafeDoor = new Vector3(730.4111f, -997.4609f, -41.1153f);
		propertyDef.SafeDoorHeading = 180f;
		propertyDef.SafeCashTable = 1;
		PropertyDef propertyDef2 = propertyDef;
		propertyDef2.Sites = new PropertyDef.Site[1]
		{
			new PropertyDef.Site
			{
				Name = "La Mesa",
				Price = 2350000L,
				Entrance = new Vector3(718.2f, -980f, 0f),
				ExteriorIpl = "m24_2_garment_factory"
			}
		};
		propertyDef2.DailyIncome = (PlayerState s, BusinessState b) => 1500 + Rng.Next(501);
		return propertyDef2;
	}

	private static PropertyDef CarWash()
	{
		PropertyDef propertyDef = new PropertyDef();
		propertyDef.Category = "carwash";
		propertyDef.Title = "Автомойка Hands On Car Wash";
		propertyDef.Brand = "Автомойка";
		propertyDef.Blip = 100;
		propertyDef.SafeCap = 100000;
		propertyDef.Probe = new Vector3(26.074f, -1398.979f, -75f);
		propertyDef.SafeDoorModel = -270344121;
		propertyDef.SafeDoor = new Vector3(21.7056f, -1395.5942f, -74.2236f);
		propertyDef.SafeDoorHeading = 0f;
		propertyDef.SafeCashTable = 1;
		PropertyDef propertyDef2 = propertyDef;
		propertyDef2.Sites = new PropertyDef.Site[1]
		{
			new PropertyDef.Site
			{
				Name = "Strawberry",
				Price = 1000000L,
				Entrance = new Vector3(26.3f, -1409.75f, 29.33f),
				ExteriorIpl = "m25_1_carwash"
			}
		};
		propertyDef2.Options = new PropertyDef.Option[1] { Opt("Цвет интерьера (цены не найдены)", new string[4] { "Цвет 1", "Цвет 2", "Цвет 3", "Цвет 4" }, Free(4)) };
		propertyDef2.Sets = delegate(BusinessState b, Action<string, bool> set, Func<int, int> ch)
		{
			set("set_carwash_tints", arg2: true);
		};
		propertyDef2.DailyIncome = delegate(PlayerState s, BusinessState b)
		{
			HashSet<string> hashSet = new HashSet<string>();
			foreach (BusinessState value in s.Businesses.Values)
			{
				if (value.Owned)
				{
					hashSet.Add(value.Category);
				}
			}
			int num = 750 + (hashSet.Contains("smoke_on_the_water") || SmokeStory.Owned ? 750 : 0) + (hashSet.Contains("higgins_helitours") ? 750 : 0);
			foreach (string item in hashSet)
			{
				if (item != "carwash" && item != "smoke_on_the_water" && item != "higgins_helitours" && item != "mansion")
				{
					num += 1000;
				}
			}
			if (hashSet.Contains(McKenzieCatalog.Category)) num += McKenzieCatalog.CarWashBonus - 1000;
			return (int)(num * CarwashExtras.IncomeMul(b));
		};
		return propertyDef2;
	}

	private static PropertyDef Smoke()
	{
		PropertyDef propertyDef = new PropertyDef();
		propertyDef.Category = "smoke_on_the_water";
		propertyDef.Title = "Smoke on the Water";
		propertyDef.Brand = "Диспансер";
		propertyDef.Blip = 140;
		propertyDef.SafeCap = 0;
		propertyDef.Probe = new Vector3(-1160.493f, -1538.932f, -50f);
		PropertyDef propertyDef2 = propertyDef;
		propertyDef2.Sites = new PropertyDef.Site[1]
		{
			new PropertyDef.Site
			{
				Name = "Vespucci Beach",
				Price = 850000L,
				Entrance = new Vector3(-1163.74f, -1565.76f, 4.42f),
				ExteriorIpl = "m25_1_smokeonthewater"
			}
		};
		propertyDef2.Sets = delegate(BusinessState b, Action<string, bool> set, Func<int, int> ch)
		{
			set("set_heli", arg2: false);
			set("set_heli_tint", arg2: false);
			set("set_smoke", arg2: true);
			set("set_smoke_tint", arg2: true);
		};
		return propertyDef2;
	}

	private static PropertyDef Arcade()
	{
		PropertyDef d = new PropertyDef
		{
			Category = "arcade",
			Title = "Аркада",
			Brand = "Аркада",
			Blip = 740,
			SafeCap = 100000,
			Probe = new Vector3(2732f, -380f, -50f),
			SafeDoorModel = -1992154984,
			SafeDoor = new Vector3(2728.8481f, -374.6315f, -47.6312f),
			SafeDoorHeading = -90f,
			SafeCashTable = 2
		};
		Vector3 inside = new Vector3(2737.9f, -374.6f, -48f);
		d.Sites = new PropertyDef.Site[6]
		{
			new PropertyDef.Site
			{
				Name = "Pixel Pete's (Paleto Bay)",
				Price = 1235000L,
				Entrance = new Vector3(-244.2f, 6227.1f, 0f),
				Inside = inside
			},
			new PropertyDef.Site
			{
				Name = "Wonderama (Grapeseed)",
				Price = 1565000L,
				Entrance = new Vector3(1694.7f, 4795.5f, 0f),
				Inside = inside
			},
			new PropertyDef.Site
			{
				Name = "Videogeddon (La Mesa)",
				Price = 1875000L,
				Entrance = new Vector3(758.5f, -818.5f, 0f),
				Inside = inside
			},
			new PropertyDef.Site
			{
				Name = "Warehouse (Davis)",
				Price = 2135000L,
				Entrance = new Vector3(-113.8f, -1777.9f, 0f),
				Inside = inside
			},
			new PropertyDef.Site
			{
				Name = "Insert Coin (Rockford Hills)",
				Price = 2345000L,
				Entrance = new Vector3(-1269.93f, -305.36f, 36.99f),
				Inside = inside
			},
			new PropertyDef.Site
			{
				Name = "Eight-Bit (Vinewood)",
				Price = 2530000L,
				Entrance = new Vector3(-599.3f, 279.5f, 0f),
				Inside = inside
			}
		};
		d.Options = new PropertyDef.Option[8]
		{
			Opt("Стиль", new string[3] { "Базовый (по умолчанию)", "Take a Shine", "Exposed Hipster" }, new long[3] { 0L, 290000L, 470000L }),
			Opt("Мурал", new string[9] { "Naked", "Pixelated Thought", "Racing Stripes", "Spray Forever", "So Kawaii", "Another Realm", "Wireframed", "All The Colors", "O Edgy" }, new long[9] { 0L, 50500L, 56000L, 61500L, 68000L, 76000L, 86000L, 96000L, 107500L }),
			Opt("Пол", new string[9] { "Naked", "The Lab", "Scale Up", "Intergalactic", "Yay Rainbow", "Thunderclap", "Understated Stars", "Super Fun Playthings", "Prim and Proper" }, new long[9] { 0L, 78000L, 86000L, 94500L, 104500L, 117000L, 132000L, 148000L, 165000L }),
			Opt("Неон", new string[9] { "Naked", "Emulator", "Crotch Rocket", "Game Over", "BFFL", "Mighty Sword", "LS Nights", "Penetrator", "Adult Content" }, new long[9] { 0L, 107500L, 128000L, 149000L, 171000L, 201000L, 240500L, 280000L, 320000L }),
			Opt("Личные комнаты", NoYes, new long[2] { 0L, 150000L }),
			Opt("Табло рекордов", NoYes, new long[2] { 0L, 295000L }),
			Opt("Гараж на 10 машин", NoYes, new long[2] { 0L, 215000L }),
			Opt("Master Control Terminal", NoYes, new long[2] { 0L, 1740000L })
		};
		d.Sets = delegate(BusinessState b, Action<string, bool> set, Func<int, int> ch)
		{
			int[] array = new int[9] { 0, 4, 2, 5, 3, 8, 6, 7, 1 };
			string[] array2 = new string[4] { "entity_set_arcade_set_derelict", "entity_set_arcade_set_derelict_carpet", "entity_set_arcade_set_derelict_clean_up", "entity_set_arcade_set_streetx4" };
			foreach (string arg in array2)
			{
				set(arg, arg2: false);
			}
			set("entity_set_constant_geometry", arg2: true);
			int num2 = Math.Max(0, Math.Min(2, ch(0))) + 1;
			set("entity_set_arcade_set_ceiling_flat", num2 == 1 || num2 == 2);
			set("entity_set_arcade_set_ceiling_mirror", num2 == 2);
			set("entity_set_arcade_set_ceiling_beams", num2 == 3);
			int num3 = ch(1);
			int num4 = ch(2);
			int num5 = ch(3);
			for (int k = 1; k <= 8; k++)
			{
				set("entity_set_mural_option_0" + k, num3 >= 1 && num3 <= 8 && array[num3] == k);
				set("entity_set_floor_option_0" + k, num4 >= 1 && num4 <= 8 && array[num4] == k);
				set("entity_set_mural_neon_option_0" + k, num5 >= 1 && num5 <= 8 && array[num5] == k);
			}
			bool flag2 = num5 < 1 || num5 > 8;
			set("entity_set_ret_light_no_neon", flag2 && num2 != 3);
			set("entity_set_hip_light_no_neon", flag2 && num2 == 3);
			set("entity_set_big_screen", arg2: true);
			set("entity_set_screens", ch(5) == 1);
		};
		d.DailyIncome = (PlayerState s, BusinessState b) => Math.Min(35, ArcadeCabinets(s, b)) * 5000 / 35;
		d.Inside = delegate(PlayerState s, BusinessState b, Ped me, Action save)
		{
			ArcadeBasement(d, b);
			ArcadeHelp(s, b, d, me, save);
			if (Garage.TickInside(s, b, me, save))
			{
				return true;
			}

			RemoveWendy();
			if (d.Choice(b, 7) == 1 && me.Position.DistanceTo(MctChair) <= 1.6f)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Master Control Terminal");
				if (Game.IsControlJustPressed(Control.Context) && MctScreen.Current != null)
				{
					MctScreen.Current.Open(s, save);
				}
				return true;
			}

			if (SkipArcadeFloor && !ArcadeLaptop.Active && seatedLaptop < 0)
			{
				return false;
			}
			if (ArcadeLaptop.Active)
			{
				ArcadeLaptop.Tick();
				if (ArcadeLaptop.Active || seatedLaptop >= 0)
				{
				}
				return true;
			}
			for (int i = 0; i < 2; i++)
			{
				ArcadeChair(i).PlaceExact(LaptopChair[i], LaptopYaw[i]);
			}
			if (seatedLaptop >= 0)
			{
				GssiHint.Frame(G((seatedLaptop == 1) ? "ARCAPTTRIG" : "AROFFPCNOSET", "~INPUT_FRONTEND_ACCEPT~ Ноутбук~n~~INPUT_FRONTEND_RIGHT~ Встать"));
				if (Game.IsControlJustPressed(Control.FrontendRight))
				{
					ArcadeChair(seatedLaptop).StandUp(me);
					seatedLaptop = -1;
					return true;
				}
				bool flag = laptopAutoOpen || Game.IsControlJustPressed(Control.FrontendAccept);
				laptopAutoOpen = false;
				if (flag)
				{
					ArcadeLaptop.Open(s, b, save, delegate(int u)
					{
						if (u != 0 || d.Choice(b, 7) == 1 || s.Bank < 1740000)
						{
							return false;
						}
						long bank = s.Bank;
						int decor = b.Decor;
						s.Bank -= 1740000L;
						b.Decor = (b.Decor & 0xFFFFFFF) | 0x10000000;
						try
						{
							save();
						}
						catch
						{
							s.Bank = bank;
							b.Decor = decor;
							throw;
						}
						return true;
					}, (int u) => u == 0 && d.Choice(b, 7) == 1, "", "Пиксель Эмпориум");
				}
				return true;
			}
			int num = -1;
			for (int i = 0; i < 2; i++)
			{
				if (Function.Call<bool>(Hash.IS_ENTITY_IN_ANGLED_AREA, me.Handle, LaptopArea[i, 0].X, LaptopArea[i, 0].Y, LaptopArea[i, 0].Z, LaptopArea[i, 1].X, LaptopArea[i, 1].Y, LaptopArea[i, 1].Z, 1.7f, false, true, 0))
				{
					num = i;
				}
			}
			if (num < 0)
			{
				return false;
			}
			GssiHint.Frame("~INPUT_CONTEXT~ " + G("BLIP_521", "Ноутбук"));
			if (Game.IsControlJustPressed(Control.Context))
			{
				if (ArcadeChair(num).Sit(me))
				{
					seatedLaptop = num;
					laptopAutoOpen = true;
				}
			}
			return true;
		};
		return d;
	}

	private static ChairSeat ArcadeChair(int i)
	{
		if (arcadeChairs == null)
		{
			arcadeChairs = new ChairSeat[2]
			{
				new ChairSeat("bkr_prop_clubhouse_offchair_01a", "ANIM@AMB@CLUBHOUSE@BOSS@MALE@"),
				new ChairSeat("sm_prop_smug_offchair_01a", "ANIM@AMB@CLUBHOUSE@BOSS@MALE@")
			};
		}
		return arcadeChairs[i];
	}

	private static void EnsureWendy()
	{
		if (wendy != null && wendy.Exists())
		{
			return;
		}
		Model model = new Model("ig_wendy");
		if (model.IsInCdImage && model.Request(3000))
		{
			Function.Call(Hash.REQUEST_ANIM_DICT, "anim@amb@nightclub@mini@drinking@bar@drink@idle_a");
			int num = Game.GameTime + 1500;
			while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, "anim@amb@nightclub@mini@drinking@bar@drink@idle_a") && Game.GameTime < num)
			{
				Script.Yield();
			}
			Vector3 wendyOrigin = NightclubBar.WendyOrigin;
			Vector3 vector = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_POSITION, "anim@amb@nightclub@mini@drinking@bar@drink@idle_a", "idle_a_bartender", wendyOrigin.X, wendyOrigin.Y, wendyOrigin.Z, 0f, 0f, 92.75f, 0.01f, 2);
			Vector3 vector2 = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_ROTATION, "anim@amb@nightclub@mini@drinking@bar@drink@idle_a", "idle_a_bartender", wendyOrigin.X, wendyOrigin.Y, wendyOrigin.Z, 0f, 0f, 92.75f, 0.01f, 2);
			if (vector == Vector3.Zero)
			{
				vector = wendyOrigin;
			}
			wendy = World.CreatePed(model, vector, vector2.Z);
			model.MarkAsNoLongerNeeded();
			if (!(wendy == null))
			{
				wendy.IsPersistent = true;
				wendy.BlockPermanentEvents = true;
				wendy.IsPositionFrozen = true;
				wendy.Task.PlayAnimation("anim@amb@nightclub@mini@drinking@bar@drink@idle_a", "idle_a_bartender", 8f, -1, AnimationFlags.Loop);
			}
		}
	}

	private static void RemoveWendy()
	{
		if (wendy != null && wendy.Exists())
		{
			wendy.Delete();
		}
		wendy = null;
	}

	private static string G(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private static void ArcadeHelp(PlayerState s, BusinessState b, PropertyDef d, Ped me, Action save)
	{
		Vector3 position = new Vector3(2702.5266f, -369.45f, -55.1784f);
		if (arcLaptopBlip == null || !arcLaptopBlip.Exists())
		{
			arcLaptopBlip = BlipReg.Make(position);
			arcLaptopBlip.Sprite = BlipSprite.Laptop;
			arcLaptopBlip.Scale = 0.8f;
			arcLaptopBlip.Name = G("BLIP_521", "Ноутбук");
		}
		if (d.Choice(b, 7) == 1 && (arcMctBlip == null || !arcMctBlip.Exists()))
		{
			arcMctBlip = BlipReg.Make(MctChair);
			arcMctBlip.Sprite = BlipSprite.Laptop;
			arcMctBlip.Color = BlipColor.Green;
			arcMctBlip.Scale = 0.8f;
			arcMctBlip.Name = G("ARC_MCT_BLIP", "Master Control Terminal");
		}
		if (arcHelpShown)
		{
			return;
		}
		arcHelpShown = true;
		string key = b.Id + ".helpSeen";
		if (!s.Data.ContainsKey(key))
		{
			s.Data[key] = "1";
			try
			{
				save();
			}
			catch
			{
			}
			Screen.ShowHelpText(G("ARC_INIT_HELP", "Купите новые игры на ноутбуке."), 8000);
		}
		else
		{
			Screen.ShowHelpText(G((b.Safe >= d.SafeCap && d.SafeCap > 0) ? "ARCADE_PAY_ENTER_M" : "ARCADE_PAY_ENTER", "Выручка аркады лежит в сейфе в офисе."), 6000);
		}
	}

	internal static void ArcadeLeft()
	{
		if (arcLaptopBlip != null && arcLaptopBlip.Exists())
		{
			arcLaptopBlip.Delete();
		}
		if (arcMctBlip != null && arcMctBlip.Exists())
		{
			arcMctBlip.Delete();
		}
		arcLaptopBlip = (arcMctBlip = null);
		arcHelpShown = false;
		RemoveWendy();
		ArcadeLaptop.Close();
		if (arcadeChairs != null)
		{
			ChairSeat[] array = arcadeChairs;
			foreach (ChairSeat chairSeat in array)
			{
				chairSeat.Remove();
			}
		}
		seatedLaptop = -1;
	}

	internal static void ArcadeBasement(PropertyDef d, BusinessState b)
	{

		basementSeen = Game.GameTime;
		int num = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, 2710f, -360.78f, -56f);
		if (num == 0 || (num == basementInterior && b.Decor == basementDecor))
		{
			return;
		}
		BusinessKit.Pin(num, new Vector3(2710f, -360.78f, -56f), "arcade basement");
		if (Function.Call<bool>(Hash.IS_INTERIOR_READY, num))
		{
			string[] array = new string[10] { "set_plan_pre_setup", "set_plan_scribbles", "set_plan_garage", "set_plan_wall", "set_plan_bed", "set_plan_no_bed", "set_plan_plans", "set_plan_casino", "set_plan_arcade_x4", "set_plan_cockroaches" };
			string[] array2 = array;
			foreach (string text in array2)
			{
				Function.Call(Hash.DEACTIVATE_INTERIOR_ENTITY_SET, num, text);
			}
			Function.Call(Hash.ACTIVATE_INTERIOR_ENTITY_SET, num, "set_plan_setup");
			Function.Call(Hash.ACTIVATE_INTERIOR_ENTITY_SET, num, "set_plan_computer");

			foreach (string extra in new[] { "set_plan_hacker", "set_plan_mechanic", "set_plan_weapons", "set_plan_keypad", "set_plan_plans", "set_plan_casino", "set_plan_arcade_x4", "set_plan_vault" })
			{
				Function.Call(Hash.ACTIVATE_INTERIOR_ENTITY_SET, num, extra);
			}
			Function.Call(Hash.ACTIVATE_INTERIOR_ENTITY_SET, num, (d.Choice(b, 6) == 1) ? "set_plan_garage" : "set_plan_wall");
			Function.Call(Hash.ACTIVATE_INTERIOR_ENTITY_SET, num, (d.Choice(b, 4) == 1) ? "set_plan_bed" : "set_plan_no_bed");
			Function.Call(Hash.REFRESH_INTERIOR, num);
			basementInterior = num;
			basementDecor = b.Decor;
			GssiLog.Write("arcade basement interior=" + num + " garage=" + d.Choice(b, 6) + " quarters=" + d.Choice(b, 4) + " mct=" + d.Choice(b, 7));
		}
	}

	internal static int ArcadeCabinets(PlayerState s, BusinessState b)
	{
		return ArcadeCore.Occupied(s, b);
	}

	private static PropertyDef Bail()
	{
		PropertyDef d = new PropertyDef
		{
			Category = "bail_office",
			Title = "Офис поручителя Bottom Dollar",
			Brand = "Офис поручителя",
			Blip = 893,
			SafeCap = 100000,
			Probe = new Vector3(565.886f, -2688.761f, -50f),
			SafeDoorModel = 441705424,
			SafeDoor = new Vector3(564.1044f, -2706.6484f, -49.2218f),
			SafeDoorHeading = 180f,
			SafeCashTable = 1
		};
		d.Sites = new PropertyDef.Site[5]
		{
			new PropertyDef.Site
			{
				Name = "Paleto Bay",
				Price = 1650000L,
				Entrance = new Vector3(-63.5f, 6522.4f, 0f),
				ExteriorIpl = "m24_1_bailoffice_paletobay"
			},
			new PropertyDef.Site
			{
				Name = "Davis",
				Price = 2000000L,
				Entrance = new Vector3(129.1f, -1718.1f, 0f),
				ExteriorIpl = "m24_1_bailoffice_davis"
			},
			new PropertyDef.Site
			{
				Name = "Del Perro",
				Price = 2350000L,
				Entrance = new Vector3(-1409.6f, -658.1f, 0f),
				ExteriorIpl = "m24_1_bailoffice_delperro"
			},
			new PropertyDef.Site
			{
				Name = "Mission Row",
				Price = 2390000L,
				Entrance = new Vector3(487.3f, -947.6f, 0f),
				ExteriorIpl = "m24_1_bailoffice_missionrow"
			},
			new PropertyDef.Site
			{
				Name = "Downtown Vinewood",
				Price = 2620000L,
				Entrance = new Vector3(123.3f, 9.7f, 0f),
				ExteriorIpl = "m24_1_bailoffice_vinewood"
			}
		};
		d.Options = new PropertyDef.Option[5]
		{
			Opt("Стиль", new string[3] { "Penal Vintage", "Criminal Patterns", "Courtroom Teak" }, new long[3] { 0L, 125000L, 145000L }),
			Opt("Агенты (до 2)", new string[3] { "Нет", "1 агент", "2 агента" }, new long[3] { 0L, 750000L, 1500000L }),
			Opt("Личные комнаты", NoYes, new long[2] { 0L, 295000L }),
			Opt("Оружейный шкаф", NoYes, new long[2] { 0L, 175000L }),
			Opt("Бронирование фургона", NoYes, new long[2] { 0L, 125000L })
		};
		d.Sets = delegate(BusinessState b, Action<string, bool> set, Func<int, int> ch)
		{
			for (int j = 1; j <= 3; j++)
			{
				set("set_style_0" + j, ch(0) == j - 1);
			}
			set("set_no_staff", ch(1) == 0);
			set("set_staff_upgrade", ch(1) > 0);
			set("set_gunsafe_off", ch(3) == 0);
			set("set_gunsafe_on", ch(3) == 1);
			set("set_new_plant", arg2: true);

			for (int j = 1; j <= 3; j++)
			{
				set("SET_QUARTERS_CLOSED_S" + j, ch(2) == 0 && ch(0) == j - 1);
			}
			set("SET_BRANDING", ch(1) == 0);
			set("SET_STAFF_UPGRADE_BRANDING", ch(1) > 0);
		};
		d.Tick = delegate(PlayerState s, BusinessState b, Action save)
		{
			if (s.Data.TryGetValue(b.Id + ".agentsMs", out var value) && int.TryParse(value, out var result))
			{
				result -= 1000;
				if (result > 0)
				{
					s.Data[b.Id + ".agentsMs"] = result.ToString(CultureInfo.InvariantCulture);
				}
				else
				{
					int num = d.Choice(b, 1);
					int num2 = 0;
					for (int i = 0; i < num; i++)
					{
						num2 += 5000 + Rng.Next(5001);
					}
					Notification.PostTicker("~b~Офис поручителя~s~: агенты вернулись, в сейфе +$" + FinishAgentDispatch(s, b, d.SafeCap, num2, save).ToString("N0"), isImportant: true);
				}
			}
		};
		d.Inside = delegate(PlayerState s, BusinessState b, Ped me, Action save)
		{
			if (d.Choice(b, 1) == 0 || s.Data.ContainsKey(b.Id + ".agentsMs"))
			{
				return false;
			}
			Vector3 position = McMissionKit.Foot(d.Probe) + new Vector3(-1.5f, 0f, 0f);
			if (me.Position.DistanceTo(position) > 1.5f)
			{
				return false;
			}
			GssiHint.Frame("~INPUT_CONTEXT~ Отправить агентов за беглецами (вернутся примерно через 48 мин)");
			if (!Game.IsControlJustPressed(Control.Context))
			{
				return true;
			}
			try
			{
				if (TryDispatchAgents(s, b, save))
				{
					Notification.PostTicker("Агенты отправлены.", isImportant: true);
				}
			}
			catch (Exception ex)
			{
				GssiLog.Write("bail dispatch: " + ex.Message);
				Notification.PostTicker("~r~Не удалось сохранить выезд агентов.", isImportant: true);
			}
			return true;
		};
		return d;
	}

	internal static bool TryDispatchAgents(PlayerState state, BusinessState office, Action save)
	{
		string key = office.Id + ".agentsMs";
		if (!office.Owned || state.Data.ContainsKey(key))
		{
			return false;
		}
		state.Data[key] = "2880000";
		try
		{
			save();
		}
		catch
		{
			state.Data.Remove(key);
			throw;
		}
		return true;
	}

	internal static long FinishAgentDispatch(PlayerState state, BusinessState office, int capacity, int payout, Action save)
	{
		string key = office.Id + ".agentsMs";
		if (!state.Data.TryGetValue(key, out var value))
		{
			return 0L;
		}
		long safe = office.Safe;
		long num = Math.Max(0L, Math.Min(payout, capacity - safe));
		office.Safe += num;
		state.Data.Remove(key);
		try
		{
			save();
		}
		catch
		{
			office.Safe = safe;
			state.Data[key] = value;
			throw;
		}
		return num;
	}

	private static PropertyDef Higgins()
	{
		PropertyDef propertyDef = new PropertyDef();
		propertyDef.Category = "higgins_helitours";
		propertyDef.Title = "Higgins Helitours";
		propertyDef.Brand = "Higgins Helitours";
		propertyDef.Blip = 43;
		propertyDef.SafeCap = 0;
		propertyDef.Probe = new Vector3(-1160.493f, -1538.932f, -50f);
		PropertyDef propertyDef2 = propertyDef;
		propertyDef2.Sites = new PropertyDef.Site[1]
		{
			new PropertyDef.Site
			{
				Name = "Vespucci Helipad",
				Price = 900000L,
				Entrance = new Vector3(-753.638f, -1512.132f, 5.02f),
				ExteriorIpl = "m25_1_helitours"
			}
		};
		propertyDef2.Sets = delegate(BusinessState b, Action<string, bool> set, Func<int, int> ch)
		{
			set("set_smoke", arg2: false);
			set("set_smoke_tint", arg2: false);
			set("set_heli", arg2: true);
			set("set_heli_tint", arg2: true);
		};
		return propertyDef2;
	}

	internal static int SaleBonusPercent(PlayerState s, string category)
	{
		if (s == null)
		{
			return 0;
		}
		if (category == "mc_cash" && Owns(s, "carwash"))
		{
			return 35;
		}
		if (category == "mc_weed" && (Owns(s, "smoke_on_the_water") || SmokeStory.Owned))
		{
			return 35;
		}
		if (category == "hangar" && Owns(s, "higgins_helitours"))
		{
			return 10;
		}
		return 0;
	}

	internal static bool CanBuy(PlayerState s, string category)
	{
		return (category != "smoke_on_the_water" && category != "higgins_helitours") || Owns(s, "carwash");
	}
}
