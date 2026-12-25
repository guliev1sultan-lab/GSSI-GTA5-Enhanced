using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

public sealed class AutoShopWorld
{
	private sealed class StaffRun
	{
		public int DoneAt;

		public long Pay;

		public string Label = "";

		public int Worker = -1;
	}

	private const string InteriorPlacementIpl = "tr_int_placement_tr_interior_0_tuner_mod_garage_milo_";

	private const float VehicleInHeading = 180f;

	private const float MarkerRadius = 1.6f;

	private const Hash REQUEST_IPL = Hash.REQUEST_IPL;

	private const Hash GET_INTERIOR_AT_COORDS = Hash.GET_INTERIOR_AT_COORDS;

	private const Hash PIN_INTERIOR_IN_MEMORY = Hash.PIN_INTERIOR_IN_MEMORY;

	private const Hash IS_INTERIOR_READY = Hash.IS_INTERIOR_READY;

	private const Hash ACTIVATE_ENTITY_SET = Hash.ACTIVATE_INTERIOR_ENTITY_SET;

	private const Hash DEACTIVATE_ENTITY_SET = Hash.DEACTIVATE_INTERIOR_ENTITY_SET;

	private const Hash SET_ENTITY_SET_TINT = Hash.SET_INTERIOR_ENTITY_SET_TINT_INDEX;

	private const Hash REFRESH_INTERIOR = Hash.REFRESH_INTERIOR;

	private static readonly string[] Ipls = new string[5] { "tr_tuner_shop_mission", "tr_tuner_shop_strawberry", "tr_tuner_shop_rancho", "tr_tuner_shop_burton", "tr_tuner_shop_mesa" };

	internal static readonly Vector3[] Entrances = new Vector3[5]
	{
		new Vector3(488.98f, -897.41f, 24.79f),
		new Vector3(-144.58f, -1341.37f, 28.87f),
		new Vector3(231.54f, -1875.7f, 25.41f),
		new Vector3(-171f, -31.4f, 51.27f),
		new Vector3(759.36f, -675.13f, 27.86f)
	};

	private static readonly float[] Headings = new float[5] { 85f, 0f, 50f, 70f, 90f };

	private static readonly Vector3 InteriorProbe = new Vector3(-1350f, 160f, -100f);

	private static readonly Vector3 InteriorSpawn = new Vector3(-1356.3967f, 162.3236f, -100.1943f);

	private const float InteriorSpawnHeading = 189.3496f;

	private static readonly Vector3 InteriorExit = new Vector3(-1335.1687f, 146.8197f, -99.1944f);

	private static readonly Vector3 VehicleInSpot = new Vector3(-1357.89f, 168.39f, -99.77f);

	private static readonly Vector3[] LiftSpots = new Vector3[2]
	{
		new Vector3(-1353.116f, 165.313f, -99.8085f),
		new Vector3(-1364.04f, 160.861f, -99.0695f)
	};

	private static readonly float[] LiftHeadings = new float[2] { 180f, 270f };

	private static readonly Vector3 SessantaCarSpot = new Vector3(-1364.9346f, 155.12f, -99.9515f);

	private const float SessantaCarHeading = 270.2975f;

	private readonly ObjectPool pool;

	private readonly Action save;

	private readonly NativeMenu workMenu = new NativeMenu("Автомастерская", "Заказ клиента");

	private readonly Random rng = new Random();

	private readonly ClientJob[] jobs = new ClientJob[2];

	private readonly Vehicle[] jobCars = new Vehicle[2];

	private readonly List<StaffRun> staffRuns = new List<StaffRun>();

	private Blip blip;

	private int blipLocation = -1;
	private int blipEntVer = -1;

	private bool inside;

	private bool armed = true;

	private int lastIpl = -1;

	private int deliveringLift = -1;

	private Vector3 deliveryPoint;

	private Blip deliveryBlip;

	private BusinessState currentShop;

	private int menuLift = -1;

	private readonly string spotsFile;

	private Dictionary<string, float[]> spots;

	private readonly Ped[] staffPeds = new Ped[2];

	private readonly Vehicle[] staffInspectionCar = new Vehicle[2];

	private readonly Vector3[] staffDestination = new Vector3[2];

	private readonly int[] staffArrivalDeadline = new int[2];

	private static readonly string[] StaffModels = new string[2] { "s_m_m_autoshop_03", "s_f_m_autoshop_01" };

	private static readonly string[] StaffScenarios = new string[2] { "WORLD_HUMAN_CLIPBOARD", "WORLD_HUMAN_STAND_MOBILE" };

	private static readonly Vector3[] StaffDefaults = new Vector3[2]
	{
		new Vector3(-1361.0786f, 159.0363f, -99.9943f),
		new Vector3(-1359.3383f, 152.3411f, -99.1943f)
	};

	private static readonly float[] StaffHeadings = new float[2] { 61.39f, 325.19f };

	private Vehicle sessantaCar;

	private PlayerState stateRef;

	private bool jobsLoaded;

	private readonly ClientJobs.Arrival[] arrivals = new ClientJobs.Arrival[2]
	{
		new ClientJobs.Arrival(),
		new ClientJobs.Arrival()
	};

	private int deliveryStartedAt = -1;

	private int lastFeeAt = -1;

	private static readonly Vector3[] GarageSlots = new Vector3[10]
	{
		new Vector3(-1341.5f, 156.75f, -99.6944f),
		new Vector3(-1337.5f, 156.75f, -99.6944f),
		new Vector3(-1333.5f, 156.75f, -99.6944f),
		new Vector3(-1329.5f, 156.75f, -99.6944f),
		new Vector3(-1325.25f, 149f, -99.6944f),
		new Vector3(-1325.5f, 141.25f, -99.6944f),
		new Vector3(-1329.5f, 141.25f, -99.6944f),
		new Vector3(-1333.5f, 141.25f, -99.6944f),
		new Vector3(-1337.5f, 141.25f, -99.6944f),
		new Vector3(-1341.5f, 141.25f, -99.6944f)
	};

	private static readonly float[] GarageHeadings = new float[10] { 160f, 160f, 160f, 160f, 90f, 20f, 20f, 20f, 20f, 20f };

	private readonly Vehicle[] garageCars = new Vehicle[10];

	private int emblemRt = -1;

	private string emblemTxd = "";

	private static readonly Dictionary<string, long> CarPrices = new Dictionary<string, long>
	{
		{ "rhapsody", 140000L },
		{ "futo", 9000L },
		{ "asbo", 408000L },
		{ "nebula", 797000L },
		{ "fagaloa", 335000L },
		{ "dynasty", 450000L },
		{ "issi3", 360000L },
		{ "hermes", 535000L },
		{ "primo2", 409000L },
		{ "vstr", 1285000L },
		{ "glendale2", 720000L },
		{ "schafter3", 116000L },
		{ "surano", 99000L },
		{ "seminole2", 678000L },
		{ "raiden", 1375000L },
		{ "vamos", 596000L },
		{ "coquette3", 695000L },
		{ "everon", 1475000L },
		{ "penumbra2", 1380000L },
		{ "jugular", 1225000L },
		{ "swinger", 909000L },
		{ "rebla", 1175000L },
		{ "sentinel2", 95000L },
		{ "dominator3", 725000L },
		{ "flashgt", 1675000L },
		{ "riata", 380000L },
		{ "warrener", 120000L },
		{ "cheetah2", 865000L },
		{ "paragon", 905000L },
		{ "entity2", 2305000L },
		{ "tempesta", 1329000L },
		{ "toros", 498000L },
		{ "comet2", 100000L },
		{ "gp1", 1260000L },
		{ "thrax", 2325000L },
		{ "sc1", 1603000L },
		{ "neo", 1875000L }
	};

	private static readonly Vector3 ModShopSpot = new Vector3(-1344.7329f, 152.569f, -100.1944f);

	private readonly NativeMenu modMenu = new NativeMenu("Автомастерская", "Тюнинг (скидка 5%)");

	private bool modMenuAdded;

	private static readonly VehicleModType[] ShopMods = new VehicleModType[20]
	{
		VehicleModType.Engine,
		VehicleModType.Brakes,
		VehicleModType.Transmission,
		VehicleModType.Suspension,
		VehicleModType.Armor,
		VehicleModType.Spoilers,
		VehicleModType.FrontBumper,
		VehicleModType.RearBumper,
		VehicleModType.SideSkirt,
		VehicleModType.Exhaust,
		VehicleModType.Frame,
		VehicleModType.Grille,
		VehicleModType.Hood,
		VehicleModType.Fender,
		VehicleModType.RightFender,
		VehicleModType.Roof,
		VehicleModType.FrontWheel,
		VehicleModType.RearWheel,
		VehicleModType.Horns,
		VehicleModType.Livery
	};

	private bool scanned;

	internal static readonly Vector3[] Customers = new Vector3[16]
	{
		new Vector3(-3180f, 1100f, 20f),
		new Vector3(-1190f, -1500f, 4f),
		new Vector3(-985f, 600f, 104f),
		new Vector3(-1150f, 330f, 70f),
		new Vector3(-810f, -1390f, 5f),
		new Vector3(-2190f, -380f, 13f),
		new Vector3(-540f, 680f, 145f),
		new Vector3(-150f, 230f, 95f),
		new Vector3(-1390f, -580f, 30f),
		new Vector3(1700f, 4830f, 42f),
		new Vector3(-1035f, -2730f, 20f),
		new Vector3(1240f, -630f, 68f),
		new Vector3(-1000f, -1090f, 2f),
		new Vector3(-1000f, 820f, 172f),
		new Vector3(-1670f, -540f, 35f),
		new Vector3(-1220f, -170f, 39f)
	};

	private int lastRunSave;

	internal static AutoShopWorld Instance;

	internal int PhoneReadyLift()
	{
		if (currentShop == null || !currentShop.Owned) return -1;
		for (int i = 0; i < jobs.Length; i++)
		{
			if (jobs[i] != null && jobs[i].Ready && deliveringLift != i) return i;
		}
		return -1;
	}

	internal string PhoneReadyLabel()
	{
		int lift = PhoneReadyLift();
		return lift < 0 ? null : jobs[lift].Label;
	}

	internal string PhoneDeliver(int mode)
	{
		int lift = PhoneReadyLift();
		if (lift < 0) return "Нет готовых заказов";
		if (mode == 0)
		{
			Vehicle car = jobCars[lift];
			if (car == null || !car.Exists()) return "Машина клиента в мастерской — приезжайте и начните доставку (метка)";
			StartSelfDelivery(currentShop, lift);
			return null;
		}
		if (mode == 1)
		{
			if (AvailableStaff(currentShop.Staff) < 0) return AutoShopCatalog.StaffCount(currentShop.Staff) == 0 ? "Сотрудники не наняты" : "Все сотрудники заняты";
			StartStaffDelivery(lift);
			return jobs[lift] == null ? null : "Сотрудник не выехал";
		}
		StartCourierDelivery(lift);
		return jobs[lift] == null ? null : "Курьер не выехал";
	}

	public AutoShopWorld(ObjectPool pool, Action save, string dir)
	{
		Instance = this;
		this.pool = pool;
		this.save = save;
		pool.Add(workMenu);
		spotsFile = Path.Combine(dir, "spots.ini");
		spots = new Dictionary<string, float[]>();
	}

	private Vector3 SpotPos(string name, Vector3 fallback)
	{
		float[] value;
		return spots.TryGetValue(name, out value) ? new Vector3(value[0], value[1], value[2]) : fallback;
	}

	private float SpotHeading(string name, float fallback)
	{
		float[] value;
		return spots.TryGetValue(name, out value) ? value[3] : fallback;
	}

	private Vector3 LiftPos(int lift)
	{
		return SpotPos("lift" + (lift + 1), LiftSpots[lift]);
	}

	private float LiftHead(int lift)
	{
		return SpotHeading("lift" + (lift + 1), LiftHeadings[lift]);
	}

	private void SpawnSessantaCar()
	{
		if (sessantaCar != null && sessantaCar.Exists())
		{
			return;
		}
		Model model = new Model("tailgater2");
		if (!model.IsInCdImage || !model.Request(3000))
		{
			GssiLog.Write("tailgater2 not loaded");
			return;
		}
		sessantaCar = World.CreateVehicle(model, SessantaCarSpot, SessantaCarHeading);
		model.MarkAsNoLongerNeeded();
		if (!(sessantaCar == null))
		{
			sessantaCar.IsPersistent = true;
			sessantaCar.Position = SessantaCarSpot;
			sessantaCar.IsPositionFrozen = true;
			sessantaCar.IsInvincible = true;
			sessantaCar.LockStatus = VehicleLockStatus.IgnoredByPlayer;
		}
	}

	private void SpawnStaff(BusinessState shop)
	{
		SpawnSessantaCar();
		for (int i = 0; i < 2; i++)
		{
			bool flag = (shop.Staff & (1 << i)) != 0 && !StaffAway(i);
			Ped ped = staffPeds[i];
			if (!flag)
			{
				if (ped != null && ped.Exists())
				{
					ped.Delete();
				}
				staffPeds[i] = null;
				if (staffPhones[i] != null && staffPhones[i].Exists())
				{
					staffPhones[i].Delete();
				}
				staffPhones[i] = null;
			}
			else
			{
				if (ped != null && ped.Exists())
				{
					continue;
				}
				Model model = new Model(StaffModels[i]);
				if (!model.IsInCdImage || !model.Request(3000))
				{
					GssiLog.Write("staff model missing: " + StaffModels[i]);
					continue;
				}

				if (staffVariant < 0)
				{
					staffVariant = rng.Next(27);
				}
				OnlineStaffSpot(i, staffVariant, out Vector3 vector, out float heading, out int activity);
				ped = World.CreatePed(model, vector, heading);
				model.MarkAsNoLongerNeeded();
				if (ped == null)
				{
					GssiLog.Write("staff spawn failed " + i);
					continue;
				}
				ped.IsPersistent = true;
				ped.IsInvincible = true;
				ped.BlockPermanentEvents = true;
				ped.CanRagdoll = false;
				ped.Heading = heading;
				StaffActivity(ped, activity);
				staffPeds[i] = ped;
				staffInspectionCar[i] = null;
				staffArrivalDeadline[i] = 0;
				GssiLog.Write("staff " + i + " at " + vector + " activity " + activity + " (online variant " + staffVariant + ")");
			}
		}
	}

	private void UpdateStaffWork()
	{
		int num = 0;
		for (int i = 0; i < staffPeds.Length; i++)
		{
			Ped ped = staffPeds[i];
			if (ped == null || !ped.Exists())
			{
				continue;
			}
			Vehicle vehicle = null;
			for (int j = 0; j < jobCars.Length; j++)
			{
				Vehicle vehicle2 = jobCars[j];
				if ((num & (1 << j)) == 0 && j != deliveringLift && jobs[j] != null && !jobs[j].Ready && !(vehicle2 == null) && vehicle2.Exists() && vehicle2.IsPositionFrozen)
				{
					vehicle = vehicle2;
					num |= 1 << j;
					break;
				}
			}
			if (staffInspectionCar[i] != vehicle)
			{
				staffInspectionCar[i] = vehicle;
				Vector3 vector = ((vehicle == null) ? SpotPos("staff" + (i + 1), StaffDefaults[i]) : vehicle.GetOffsetPosition(new Vector3(-2.1f, 0f, 0f)));
				staffDestination[i] = vector;
				staffArrivalDeadline[i] = Game.GameTime + 12000;
				ped.Task.ClearAll();
				Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, ped, vector.X, vector.Y, vector.Z, 1f, 12000, 0.8f, false, ped.Heading);
			}
			if (staffArrivalDeadline[i] == 0)
			{
				continue;
			}
			bool flag = ped.Position.DistanceTo2D(staffDestination[i]) < 1.15f && Math.Abs(ped.Position.Z - staffDestination[i].Z) < 1.5f;
			if (flag || Game.GameTime >= staffArrivalDeadline[i])
			{
				staffArrivalDeadline[i] = 0;
				ped.Task.ClearAll();
				if (flag && vehicle != null)
				{
					Vector3 vector2 = vehicle.Position - ped.Position;
					ped.Heading = Function.Call<float>(Hash.GET_HEADING_FROM_VECTOR_2D, vector2.X, vector2.Y);
					ped.Task.StartScenarioInPlace("WORLD_HUMAN_CLIPBOARD");
				}
				else
				{
					ped.Task.StartScenarioInPlace(StaffScenarios[i]);
				}
			}
		}
	}

	private bool StaffAway(int worker)
	{
		return staffRuns.Exists((StaffRun run) => run.Worker == worker);
	}

	private int AvailableStaff(int hired)
	{
		for (int i = 0; i < staffPeds.Length; i++)
		{
			if ((hired & (1 << i)) != 0 && !StaffAway(i))
			{
				return i;
			}
		}
		return -1;
	}

	private int staffVariant = -1;

	private readonly Prop[] staffPhones = new Prop[2];

	private bool LiftHasCar(int lift)
	{
		return lift >= 0 && lift < jobCars.Length && lift != deliveringLift && jobCars[lift] != null && jobCars[lift].Exists();
	}

	private void OnlineStaffSpot(int ped, int v, out Vector3 pos, out float heading, out int activity)
	{
		if (ped == 0)
		{
			bool lift2 = LiftHasCar(1);
			int k = v % 3;
			bool early = v <= 11;
			if (k == 2 && lift2)
			{
				pos = new Vector3(-1361.0786f, 159.0363f, -99.9943f); heading = 61.3876f; activity = 166;
			}
			else if (k == 0 || (k == 2 && early))
			{
				pos = new Vector3(-1345.79f, 147.8905f, -99.1983f); heading = 0f; activity = 168;
			}
			else
			{
				pos = new Vector3(-1366.401f, 163.7315f, -98.9858f); heading = 70f; activity = 167;
			}
		}
		else
		{
			bool lift1 = LiftHasCar(0);
			bool a = v == 0 || v == 1 || v == 2 || v == 9 || v == 10 || v == 11 || v == 18 || v == 19 || v == 20;
			bool b = v == 3 || v == 4 || v == 5 || v == 12 || v == 13 || v == 14 || v == 21 || v == 22 || v == 23;
			bool c = v == 6 || v == 7 || v == 8 || v == 15;
			if (!a && !b && lift1)
			{
				pos = new Vector3(-1350.7726f, 162.8027f, -100.1943f); heading = 50.328f; activity = 166;
			}
			else if (a || c)
			{
				pos = new Vector3(-1347.5183f, 160.7719f, -100.1944f); heading = 281.8026f; activity = 173;
			}
			else if (b)
			{
				pos = new Vector3(-1359.3383f, 152.3411f, -100.1943f); heading = 325.1877f; activity = 170;
			}
			else
			{
				pos = new Vector3(-1359.4801f, 158.0303f, -100.1944f); heading = 270f; activity = 170;
			}
		}

		if (pos.Z < -100f)
		{
			pos.Z += 1f;
		}
	}

	private void StaffActivity(Ped ped, int activity)
	{
		int i = Array.IndexOf(staffPeds, ped);
		switch (activity)
		{
		case 166:
			ped.Task.StartScenarioInPlace("WORLD_HUMAN_CLIPBOARD");
			break;
		case 167:
			ped.Task.StartScenarioInPlace("WORLD_HUMAN_JANITOR");
			break;
		case 168:
			ped.Task.PlayAnimation("amb@world_human_leaning@male@wall@back@mobile@idle_a", "idle_a", 8f, -1, AnimationFlags.Loop);
			AttachPhone(ped);
			break;
		case 170:
			ped.Task.PlayAnimation("amb@world_human_stand_mobile@male@text@idle_a", "idle_a", 8f, -1, AnimationFlags.Loop);
			AttachPhone(ped);
			break;
		default:
			ped.Task.StartScenarioInPlace("WORLD_HUMAN_STAND_IMPATIENT");
			break;
		}
	}

	private void AttachPhone(Ped ped)
	{
		int slot = (ped.Model.Hash == Game.GenerateHash(StaffModels[0])) ? 0 : 1;
		Model m = new Model("prop_amb_phone");
		if (!m.Request(1500))
		{
			return;
		}
		Prop p = World.CreateProp(m, ped.Position, dynamic: false, placeOnGround: false);
		m.MarkAsNoLongerNeeded();
		if (p == null)
		{
			return;
		}
		Function.Call(Hash.ATTACH_ENTITY_TO_ENTITY, p.Handle, ped.Handle, Function.Call<int>(Hash.GET_PED_BONE_INDEX, ped.Handle, 28422), 0f, 0f, 0f, 0f, 0f, 0f, true, true, false, false, 2, true);
		if (staffPhones[slot] != null && staffPhones[slot].Exists())
		{
			staffPhones[slot].Delete();
		}
		staffPhones[slot] = p;
	}

	private void DespawnStaff()
	{
		staffVariant = -1;
		for (int i = 0; i < staffPhones.Length; i++)
		{
			if (staffPhones[i] != null && staffPhones[i].Exists())
			{
				staffPhones[i].Delete();
			}
			staffPhones[i] = null;
		}
		if (sessantaCar != null && sessantaCar.Exists())
		{
			sessantaCar.Delete();
		}
		sessantaCar = null;
		for (int i = 0; i < 2; i++)
		{
			if (staffPeds[i] != null && staffPeds[i].Exists())
			{
				staffPeds[i].Delete();
			}
			staffPeds[i] = null;
		}
	}

	public static string NameFor(int location)
	{
		string[] array = new string[5] { "Mission Row", "Strawberry", "Rancho", "Burton", "La Mesa" };
		return (location >= 0 && location < array.Length) ? array[location] : "?";
	}

	private static BusinessState Owned(PlayerState state)
	{
		return BusinessKit.Owned(state, "auto_shop", Entrances.Length, (int i) => Entrances[i]);
	}

	private int LiftCount(BusinessState shop)
	{
		return (shop.EquipmentLevel <= 0) ? 1 : 2;
	}

	private BusinessState jobsShop;

	private bool staffRunsLoaded;

	private string JobKey(BusinessState shop, string k)
	{
		if (stateRef == null || shop == null)
		{
			return "autoshop." + k;
		}
		if (!stateRef.Data.TryGetValue("autoshop.primary", out var primary) || string.IsNullOrEmpty(primary))
		{
			stateRef.Data["autoshop.primary"] = shop.Id;
			primary = shop.Id;
		}
		return (primary == shop.Id) ? ("autoshop." + k) : ("autoshop." + shop.Id + "." + k);
	}

	private bool CanSwitchJobs()
	{
		if (inside || deliveringLift >= 0)
		{
			return false;
		}
		for (int i = 0; i < 2; i++)
		{
			if (jobCars[i] != null && jobCars[i].Exists())
			{
				return false;
			}
		}
		return true;
	}

	private void LoadJobs(PlayerState state, BusinessState shop)
	{
		if (jobsLoaded && jobsShop != null && shop != null && jobsShop.Id != shop.Id && CanSwitchJobs())
		{
			try
			{
				SaveJobs();
			}
			catch (Exception ex)
			{
				GssiLog.Write("auto shop jobs switch save: " + ex.Message);
				return;
			}
			for (int i = 0; i < 2; i++)
			{
				jobs[i] = null;
				arrivals[i] = new ClientJobs.Arrival();
			}
			GssiLog.Write("auto shop: client orders " + jobsShop.Id + " -> " + shop.Id);
			jobsLoaded = false;
		}
		if (jobsLoaded)
		{
			return;
		}
		jobsLoaded = true;
		jobsShop = shop;
		for (int i = 0; i < 2; i++)
		{
			if (state.Data.TryGetValue(JobKey(jobsShop, "job" + i), out var value) && !string.IsNullOrEmpty(value))
			{
				try
				{
					jobs[i] = ClientJobs.Deserialize(value);
					jobs[i].Lift = i;
					GssiLog.Write("client order restored lift " + (i + 1) + ": " + jobs[i].Model);
				}
				catch (Exception ex)
				{
					GssiLog.Write("client order load failed: " + ex.Message);
				}
			}
		}
		for (int i = 0; i < 2; i++)
		{
			if (state.Data.TryGetValue(JobKey(jobsShop, "arrival" + i), out var value2))
			{
				string[] array = value2.Split('|');
				if (array.Length == 2 && int.TryParse(array[0], out var result) && int.TryParse(array[1], out var result2))
				{
					int gameTime = Game.GameTime;
					arrivals[i].RollAt = ((result >= 0) ? (gameTime + result) : (-1));
					arrivals[i].ArriveAt = ((result2 >= 0) ? (gameTime + result2) : (-1));
					GssiLog.Write("arrival timer restored lift " + (i + 1) + ": roll in " + result + " ms, arrive in " + result2 + " ms");
				}
			}
		}
		if (staffRunsLoaded)
		{
			return;
		}
		staffRunsLoaded = true;
		if (!state.Data.TryGetValue("autoshop.staffruns", out var value3) || string.IsNullOrEmpty(value3))
		{
			return;
		}
		string[] array2 = value3.Split(';');
		foreach (string text in array2)
		{
			string[] array = text.Split('|');
			if (array.Length != 3 && array.Length != 4)
			{
				continue;
			}
			try
			{
				StaffRun staffRun = new StaffRun();
				staffRun.DoneAt = Game.GameTime + Math.Max(0, int.Parse(array[0]));
				staffRun.Pay = long.Parse(array[1]);
				staffRun.Label = Encoding.UTF8.GetString(Convert.FromBase64String(array[2]));
				if (array.Length == 4 && int.TryParse(array[3], out var result3) && result3 >= 0 && result3 < staffPeds.Length && !StaffAway(result3))
				{
					staffRun.Worker = result3;
				}
				staffRuns.Add(staffRun);
				GssiLog.Write("staff delivery restored: " + staffRun.Label + " in " + array[0] + " ms");
			}
			catch (Exception ex)
			{
				GssiLog.Write("staff run load failed: " + ex.Message);
			}
		}
		foreach (StaffRun staffRun2 in staffRuns)
		{
			if (staffRun2.Worker < 0)
			{
				int num = AvailableStaff(currentShop.Staff);
				staffRun2.Worker = ((num >= 0) ? num : AvailableStaff(3));
			}
		}
	}

	private void SaveJobs()
	{
		if (stateRef == null)
		{
			return;
		}
		string[] array = new string[5] { JobKey(jobsShop, "job0"), JobKey(jobsShop, "job1"), JobKey(jobsShop, "arrival0"), JobKey(jobsShop, "arrival1"), "autoshop.staffruns" };
		string[] array2 = new string[array.Length];
		for (int i = 0; i < array.Length; i++)
		{
			stateRef.Data.TryGetValue(array[i], out array2[i]);
		}
		try
		{
			WriteJobs();
		}
		catch
		{
			for (int i = 0; i < array.Length; i++)
			{
				if (array2[i] == null)
				{
					stateRef.Data.Remove(array[i]);
				}
				else
				{
					stateRef.Data[array[i]] = array2[i];
				}
			}
			throw;
		}
	}

	private void WriteJobs()
	{
		for (int i = 0; i < 2; i++)
		{
			if (jobs[i] == null)
			{
				stateRef.Data.Remove(JobKey(jobsShop, "job" + i));
			}
			else
			{
				stateRef.Data[JobKey(jobsShop, "job" + i)] = ClientJobs.Serialize(jobs[i]);
			}
		}
		int gameTime = Game.GameTime;
		for (int i = 0; i < 2; i++)
		{
			ClientJobs.Arrival arrival = arrivals[i];
			int num = ((arrival.RollAt >= 0) ? Math.Max(0, arrival.RollAt - gameTime) : (-1));
			int num2 = ((arrival.ArriveAt >= 0) ? Math.Max(0, arrival.ArriveAt - gameTime) : (-1));
			stateRef.Data[JobKey(jobsShop, "arrival" + i)] = num + "|" + num2;
		}
		List<string> list = new List<string>();
		foreach (StaffRun staffRun in staffRuns)
		{
			list.Add(Math.Max(0, staffRun.DoneAt - gameTime) + "|" + staffRun.Pay + "|" + Convert.ToBase64String(Encoding.UTF8.GetBytes(staffRun.Label)) + "|" + staffRun.Worker);
		}
		if (list.Count == 0)
		{
			stateRef.Data.Remove("autoshop.staffruns");
		}
		else
		{
			stateRef.Data["autoshop.staffruns"] = string.Join(";", list.ToArray());
		}
		save();
	}

	private void UpdateDailyFee()
	{
		int gameTime = Game.GameTime;
		if (lastFeeAt < 0 || gameTime < lastFeeAt)
		{
			lastFeeAt = gameTime;
		}
		else if (gameTime - lastFeeAt >= 2880000)
		{
			lastFeeAt = gameTime;
			Game.Player.Money = Math.Max(0, Game.Player.Money - 250);
			GssiLog.Write("daily fee -" + 250L);
		}
	}

	public void Tick(PlayerState state, bool menuOpen)
	{
		BusinessState businessState = (currentShop = Owned(state));
		stateRef = state;
		ExteriorScenes.Tick();
		UpdateBlip(businessState);
		BusinessKit.OtherBlips(state, "auto_shop", Entrances.Length, (int i) => Entrances[i], businessState, (int)BlipSprite.AutoShopProperty, "Автомастерская");
		if (businessState == null)
		{
			return;
		}
		LoadJobs(state, businessState);
		UpdateDailyFee();
		if (lastIpl != businessState.Location)
		{
			Function.Call(Hash.REQUEST_IPL, Ipls[businessState.Location]);
			lastIpl = businessState.Location;
		}
		UpdateStaffRuns(businessState);
		Ped character = Game.Player.Character;
		bool flag = inside;
		if (character != null && character.Exists())
		{
			inside = character.Position.DistanceTo(InteriorProbe) < 60f;
		}
		if (flag && !inside)
		{
			Vehicle vehicle = ((character != null && character.Exists() && character.IsInVehicle()) ? character.CurrentVehicle : null);
			if (vehicle != null)
			{
				TakeOutCar(vehicle);
			}
			RefreshGarageSnapshots();
			DespawnClientCars(vehicle);
			DespawnGarage(vehicle);
			DespawnStaff();
			save();
			BusinessKit.Release("auto_shop");
		}
		if (!flag && inside)
		{
			PurgeLeftovers(character != null && character.Exists() && character.IsInVehicle() ? character.CurrentVehicle : null);
			SpawnClientCars(jobsShop ?? businessState);
			SpawnStaff(businessState);
			SpawnGarage();

			if (ReloadResume.Check("auto shop", InteriorProbe))
			{
				BusinessKit.Use(businessState);
				if (renoSig == null) renoSig = BusinessKit.Sig(businessState);
				InteriorMapFix.Resume(Entrances[businessState.Location]);
				ReloadResume.Log("auto shop", businessState.Location + " (" + businessState.Id + ")");
			}
		}
		if (inside)
		{
			DrawEmblem(businessState);

			if (!menuOpen && !TextInput.Active && renoSig != null && renoSig != BusinessKit.Sig(businessState) && character != null && character.Exists() && !character.IsInVehicle())
			{
				BusinessState shop = businessState;
				GssiLog.Write("auto shop: renovation while inside - reload");
				BusinessKit.ReloadInPlace("auto shop", character, Entrances[shop.Location], delegate
				{
					int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, InteriorProbe.X, InteriorProbe.Y, InteriorProbe.Z);

					return (id != 0 && ApplyStyle(id, shop)) ? id : 0;
				});
			}
		}
		UpdateClients(jobsShop ?? businessState);
		UpdateDelivery(businessState);
		if (inside && character != null && character.Exists() && !character.IsDead)
		{

			AutoShopExtras.Greet(staffPeds, character);
		}
		if (menuOpen || character == null || !character.Exists() || character.IsDead || AutoShopContracts.Tick(state, businessState, character, inside, Entrances[businessState.Location], save) || AutoShopExtras.Tick(state, businessState, character, inside, Entrances[businessState.Location]) || (inside && !character.IsInVehicle() && TryClientCarPrompt(businessState, character)) || (inside && TryModShopPrompt(character)))
		{
			return;
		}
		bool flag2 = character.IsInVehicle() && character.CurrentVehicle.Driver == character;
		if (inside && flag2 && !IsWorkCar(character.CurrentVehicle))
		{
			VehicleWorkshop.EnsureDrivable(character.CurrentVehicle, "auto shop");
		}

		Vector3 vector = ((!inside) ? ((flag2 && Site(businessState.Location) != null) ? Site(businessState.Location).CarMarker : Entrances[businessState.Location]) : (flag2 ? VehicleInSpot : InteriorExit));
		float num = (flag2 ? 4f : 1.6f);

		if (inside && !flag2)
		{
			float dDoor = character.Position.DistanceTo2D(InteriorExit);
			float dGate = character.Position.DistanceTo2D(VehicleInSpot);
			if (dGate < dDoor)
			{
				vector = VehicleInSpot;
				num = 2.2f;
			}
			Vector3 other = (vector == InteriorExit) ? VehicleInSpot : InteriorExit;
			if (character.Position.DistanceTo2D(other) < 45f && Math.Abs(character.Position.Z - other.Z) < 3f)
			{
				World.DrawMarker(MarkerType.Cylinder, new Vector3(other.X, other.Y, InteriorExit.Z - 1f), Vector3.Zero, Vector3.Zero, (other == InteriorExit) ? new Vector3(1.6f, 1.6f, 0.8f) : new Vector3(2.2f, 2.2f, 0.8f), Color.FromArgb(120, 0, 147, 255));
			}
		}
		float num2 = ((Math.Abs(character.Position.Z - vector.Z) < 3f) ? character.Position.DistanceTo2D(vector) : 999f);
		if (num2 < (inside ? 45f : 30f))
		{

			Vector3 mk = (inside && !flag2) ? new Vector3(vector.X, vector.Y, InteriorExit.Z - 1f) : (vector - new Vector3(0f, 0f, 1f));
			World.DrawMarker(MarkerType.Cylinder, mk, Vector3.Zero, Vector3.Zero, new Vector3(num, num, 0.8f), Color.FromArgb(120, 0, 147, 255));
		}
		if (num2 > num + 0.6f)
		{
			armed = true;
		}
		else
		{
			if (!armed || (character.IsInVehicle() && !flag2))
			{
				return;
			}
			string helpText = ((!inside) ? (flag2 ? "~INPUT_CONTEXT~ Заехать в автомастерскую" : "~INPUT_CONTEXT~ Войти в автомастерскую") : (flag2 ? "~INPUT_CONTEXT~ Выехать на улицу" : "~INPUT_CONTEXT~ Выйти на улицу"));
			GssiHint.Frame(helpText);
			if (Game.IsControlJustPressed(Control.Context))
			{
				armed = false;
				if (inside)
				{
					Exit(businessState, character);
				}
				else
				{
					Enter(businessState, character);
				}
			}
		}
	}

	private string GarageKey(int i)
	{
		if (stateRef != null && currentShop != null)
		{
			if (!stateRef.Data.TryGetValue("autoshop.primary", out var primary) || string.IsNullOrEmpty(primary))
			{
				stateRef.Data["autoshop.primary"] = currentShop.Id;
				primary = currentShop.Id;
			}
			if (primary != currentShop.Id)
			{
				return "autoshop." + currentShop.Id + ".garage" + i;
			}
		}
		return "autoshop.garage" + i;
	}

	private bool SlotUsed(int i)
	{
		return stateRef != null && stateRef.Data.ContainsKey(GarageKey(i));
	}

	private int FreeSlot()
	{
		for (int i = 0; i < GarageSlots.Length; i++)
		{
			if (!SlotUsed(i))
			{
				return i;
			}
		}
		return -1;
	}

	public int GarageCount()
	{
		int num = 0;
		for (int i = 0; i < GarageSlots.Length; i++)
		{
			if (SlotUsed(i))
			{
				num++;
			}
		}
		return num;
	}

	private bool IsWorkCar(Vehicle v)
	{
		if (v == null)
		{
			return false;
		}
		for (int i = 0; i < 2; i++)
		{
			if (jobCars[i] == v)
			{
				return true;
			}
		}
		return v == sessantaCar;
	}

	internal bool ManagesVehicle(Vehicle vehicle)
	{
		return IsWorkCar(vehicle) || GarageIndexOf(vehicle) >= 0;
	}

	private int GarageIndexOf(Vehicle v)
	{
		for (int i = 0; i < garageCars.Length; i++)
		{
			if (garageCars[i] != null && garageCars[i] == v)
			{
				return i;
			}
		}
		return -1;
	}

	private void SpawnGarage()
	{
		for (int i = 0; i < GarageSlots.Length; i++)
		{
			if (!SlotUsed(i) || (garageCars[i] != null && garageCars[i].Exists()))
			{
				continue;
			}
			try
			{
				VehicleSnapshot vehicleSnapshot = VehicleSnapshot.Deserialize(stateRef.Data[GarageKey(i)]);
				Vehicle vehicle = vehicleSnapshot.Spawn(GarageSlots[i], GarageHeadings[i]);
				if (vehicle == null)
				{
					GssiLog.Write("garage slot " + i + " spawn failed");
					continue;
				}
				vehicle.IsPersistent = true;
				vehicle.Position = GarageSlots[i];
				vehicle.Heading = GarageHeadings[i];
				vehicle.LockStatus = VehicleLockStatus.Unlocked;
				garageCars[i] = vehicle;
			}
			catch (Exception ex)
			{
				GssiLog.Write("garage slot " + i + " load failed: " + ex.Message);
			}
		}
	}

	private void DespawnGarage(Vehicle keep)
	{
		for (int i = 0; i < garageCars.Length; i++)
		{
			Vehicle vehicle = garageCars[i];
			if (!(vehicle == null))
			{
				if (vehicle.Exists() && vehicle != keep)
				{
					vehicle.Delete();
				}
				garageCars[i] = null;
			}
		}
	}

	private void StoreArrivingCar(Vehicle car, Ped me)
	{
		if (!(car == null) && !IsWorkCar(car) && (car.Model.IsCar || car.Model.IsBike))
		{
			int num = FreeSlot();
			if (num < 0)
			{
				Notification.PostTicker("Гараж автомастерской полон (10/10).", isImportant: true);
				return;
			}
			stateRef.Data[GarageKey(num)] = VehicleSnapshot.Capture(car).Serialize();
			car.IsPersistent = true;
			car.Position = GarageSlots[num];
			car.Heading = GarageHeadings[num];
			car.Velocity = Vector3.Zero;
			garageCars[num] = car;
			save();
			GssiLog.Write("garage: stored " + car.Model.Hash.ToString("X8") + " in slot " + num);
			Notification.PostTicker("Машина поставлена в гараж (место " + (num + 1) + "/10).", isImportant: true);
		}
	}

	private void TakeOutCar(Vehicle car)
	{
		int num = GarageIndexOf(car);
		if (num >= 0)
		{
			stateRef.Data.Remove(GarageKey(num));
			garageCars[num] = null;
			save();
			GssiLog.Write("garage: car out of slot " + num);
		}
	}

	private void RefreshGarageSnapshots()
	{
		for (int i = 0; i < garageCars.Length; i++)
		{
			Vehicle vehicle = garageCars[i];
			if (vehicle != null && vehicle.Exists() && !vehicle.IsDead)
			{
				stateRef.Data[GarageKey(i)] = VehicleSnapshot.Capture(vehicle).Serialize();
			}
		}
	}

	private void DrawEmblem(BusinessState shop)
	{
		string text = "MPAutoShopPreset" + (Math.Max(0, Math.Min(6, shop.GarageLevel)) + 1);
		if (text != emblemTxd)
		{
			emblemTxd = text;
			emblemRt = -1;
		}
		Function.Call(Hash.REQUEST_STREAMED_TEXTURE_DICT, text, false);
		if (!Function.Call<bool>(Hash.HAS_STREAMED_TEXTURE_DICT_LOADED, text))
		{
			return;
		}
		if (emblemRt < 0)
		{
			if (!Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_REGISTERED, "table"))
			{
				Function.Call(Hash.REGISTER_NAMED_RENDERTARGET, "table", false);
			}
			int num = Game.GenerateHash("tr_prop_scriptrt_table01a");
			if (!Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_LINKED, num))
			{
				Function.Call(Hash.LINK_NAMED_RENDERTARGET, num);
			}
			emblemRt = Function.Call<int>(Hash.GET_NAMED_RENDERTARGET_RENDER_ID, "table");
			GssiLog.Write("emblem " + text + " rt=" + emblemRt);
			if (emblemRt < 0)
			{
				return;
			}
		}
		Function.Call(Hash.SET_TEXT_RENDER_ID, emblemRt);
		Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 4);
		Function.Call(Hash.SET_SCRIPT_GFX_DRAW_BEHIND_PAUSEMENU, true);
		Function.Call(Hash.DRAW_SPRITE_NAMED_RENDERTARGET, text, text, 0.5f, 0.5f, 1f, 1f, 90f, 255, 255, 255, 255);
		Function.Call(Hash.SET_TEXT_RENDER_ID, Function.Call<int>(Hash.GET_DEFAULT_SCRIPT_RENDERTARGET_RENDER_ID));
	}

	private void AddBuyItem(BusinessState shop, int lift, ClientJob job)
	{
		if (!CarPrices.TryGetValue(job.Model, out var price))
		{
			return;
		}
		NativeItem nativeItem = new NativeItem("Купить эту машину себе", "Цена машины $" + price.ToString("N0") + ". Работы не возвращаются. Машина встанет в гараж.");
		nativeItem.AltTitle = "$" + price.ToString("N0");
		nativeItem.Enabled = job.Ready && FreeSlot() >= 0;
		nativeItem.Activated += delegate
		{
			if (Game.Player.Money < price)
			{
				Notification.PostTicker("~r~Не хватает денег.", isImportant: true);
			}
			else
			{
				Vehicle vehicle = jobCars[lift];
				if (!(vehicle == null) && vehicle.Exists())
				{
					int num = FreeSlot();
					if (num >= 0)
					{
						Game.Player.Money -= (int)price;
						vehicle.IsPositionFrozen = false;
						stateRef.Data[GarageKey(num)] = VehicleSnapshot.Capture(vehicle).Serialize();
						vehicle.Position = GarageSlots[num];
						vehicle.Heading = GarageHeadings[num];
						garageCars[num] = vehicle;
						jobCars[lift] = null;
						GssiLog.Write("bought customer car " + job.Model + " for " + price + " -> slot " + num);
						Notification.PostTicker("~g~Машина клиента куплена~s~ и стоит в гараже (место " + (num + 1) + ").", isImportant: true);
						FinishJob(lift);
					}
				}
			}
		};
		workMenu.Add(nativeItem);
	}

	private static long BasePrice(VehicleModType t, int index)
	{
		if (index < 0)
		{
			return 0L;
		}
		switch (t)
		{
		case VehicleModType.Engine:
			return (new long[5] { 9000L, 12500L, 18000L, 33500L, 40000L })[Math.Min(index, 4)];
		case VehicleModType.Brakes:
			return (new long[4] { 20000L, 27000L, 35000L, 42000L })[Math.Min(index, 3)];
		case VehicleModType.Transmission:
			return (new long[4] { 29500L, 32500L, 40000L, 45000L })[Math.Min(index, 3)];
		case VehicleModType.Suspension:
			return (new long[5] { 1000L, 2000L, 3400L, 4400L, 5500L })[Math.Min(index, 4)];
		case VehicleModType.Armor:
			return (new long[5] { 2500L, 5000L, 7500L, 10000L, 12500L })[Math.Min(index, 4)];
		case VehicleModType.FrontWheel:
		case VehicleModType.RearWheel:
			return 4000 + 500L * (long)index;
		default:
			return 1500 + 750L * (long)index;
		}
	}

	private static long Discounted(long price)
	{
		return price * 95 / 100;
	}

	private bool TryModShopPrompt(Ped me)
	{
		if (!me.IsInVehicle() || me.CurrentVehicle.Driver != me || IsWorkCar(me.CurrentVehicle))
		{
			return false;
		}
		if (me.Position.DistanceTo2D(ModShopSpot) > 4.5f)
		{
			return false;
		}
		World.DrawMarker(MarkerType.Cylinder, ModShopSpot - new Vector3(0f, 0f, 0.9f), Vector3.Zero, Vector3.Zero, new Vector3(4f, 4f, 0.6f), Color.FromArgb(90, 240, 200, 80));
		if (VehicleWorkshop.Visible) return true;
		GssiHint.Frame("~INPUT_CONTEXT~ Мастерская (все детали: оружие, броня, тюнинг)");
		if (Game.IsControlJustPressed(Control.Context))
		{
			VehicleWorkshop.Open(me.CurrentVehicle, "Автомастерская");
		}
		return true;
	}

	internal void OpenModMenu(Vehicle v, bool autoShopPricing = true, Func<Vehicle, bool> commit = null)
	{
		Func<long, long> priceFor = (long price) => autoShopPricing ? Discounted(price) : price;
		if (!modMenuAdded)
		{
			pool.Add(modMenu);
			modMenuAdded = true;
		}
		v.Mods.InstallModKit();
		modMenu.Clear();
		modMenu.Add(new NativeItem("Цены приблизительные", autoShopPricing ? "Тариф автомастерской со скидкой 5%" : "Базовый тариф без скидки")
		{
			Enabled = false
		});
		VehicleModType[] shopMods = ShopMods;
		foreach (VehicleModType vehicleModType in shopMods)
		{
			VehicleMod mod = v.Mods[vehicleModType];
			int count = mod.Count;
			if (count <= 0)
			{
				continue;
			}
			VehicleModType t = vehicleModType;
			object[] array = new object[count + 1];
			array[0] = "Стандарт";
			for (int j = 0; j < count; j++)
			{
				string text = null;
				try
				{
					string text2 = Function.Call<string>(Hash.GET_MOD_TEXT_LABEL, v, (int)t, j);
					if (!string.IsNullOrEmpty(text2))
					{
						text = Game.GetLocalizedString(text2);
					}
				}
				catch
				{
				}
				array[j + 1] = (string.IsNullOrEmpty(text) ? ("Вариант " + (j + 1)) : text) + " — $" + priceFor(BasePrice(t, j)).ToString("N0");
			}
			string text3;
			try
			{
				text3 = mod.LocalizedTypeName;
			}
			catch
			{
				text3 = t.ToString();
			}
			NativeListItem<object> item = new NativeListItem<object>(string.IsNullOrEmpty(text3) ? t.ToString() : text3, "Enter — купить выбранное", array);
			item.SelectedIndex = Math.Max(0, mod.Index + 1);
			item.Activated += delegate
			{
				if (v.Exists())
				{
					int num = item.SelectedIndex - 1;
					int index = mod.Index;
					if (num != index)
					{
						long num2 = ((num < 0) ? 0 : priceFor(BasePrice(t, num)));
						if (Game.Player.Money < num2)
						{
							Notification.PostTicker("~r~Не хватает денег.", isImportant: true);
						}
						else
						{
							int money = Game.Player.Money;
							mod.Index = num;
							if (mod.Index == num)
							{
								Game.Player.Money = money - (int)num2;
								if (commit != null && !commit(v))
								{
									mod.Index = index;
									Game.Player.Money = money;
								}
								else
								{
									GssiLog.Write(string.Concat("modshop ", t, " -> ", num, " $", num2));
								}
							}
						}
					}
				}
			};
			modMenu.Add(item);
		}
		AddToggle(v, "Турбонаддув", VehicleToggleModType.Turbo, priceFor(50000L), commit);
		AddToggle(v, "Ксеноновые фары", VehicleToggleModType.XenonHeadlights, priceFor(7500L), commit);
		if (autoShopPricing)
		{
			object[] array2 = new object[ClientJobs.ColorIds.Length];
			string[] array3 = new string[8] { "Чёрный", "Белый", "Красный", "Синий", "Жёлтый", "Зелёный", "Оранжевый", "Фиолетовый" };
			for (int j = 0; j < array2.Length; j++)
			{
				array2[j] = array3[j] + " (классика — бесплатно)";
			}
			NativeListItem<object> paint = new NativeListItem<object>("Покраска (классика)", "В своей автомастерской классическая краска бесплатно", array2);
			paint.Activated += delegate
			{
				VehicleColor vehicleColor = (VehicleColor)ClientJobs.ColorIds[paint.SelectedIndex];
				v.Mods.PrimaryColor = vehicleColor;
				v.Mods.SecondaryColor = vehicleColor;
			};
			modMenu.Add(paint);
		}
		NativeItem nativeItem = new NativeItem("Ремонт", "Починить машину");
		nativeItem.AltTitle = "$" + priceFor(1000L).ToString("N0");
		nativeItem.Activated += delegate
		{
			if (Game.Player.Money >= priceFor(1000L))
			{
				Game.Player.Money -= (int)priceFor(1000L);
				v.Repair();
			}
		};
		modMenu.Add(nativeItem);
		modMenu.Visible = true;
	}

	private void AddToggle(Vehicle v, string title, VehicleToggleModType t, long price, Func<Vehicle, bool> commit)
	{
		VehicleToggleMod tm = v.Mods[t];
		NativeCheckboxItem cb = new NativeCheckboxItem(title + " — $" + price.ToString("N0"), tm.IsInstalled);
		cb.CheckboxChanged += delegate
		{
			if (v.Exists())
			{
				bool isInstalled = tm.IsInstalled;
				if (cb.Checked != isInstalled)
				{
					int num = (int)(cb.Checked ? price : 0);
					int money = Game.Player.Money;
					if (money < num)
					{
						cb.Checked = isInstalled;
						Notification.PostTicker("~r~Не хватает денег.", isImportant: true);
					}
					else
					{
						tm.IsInstalled = cb.Checked;
						if (tm.IsInstalled != cb.Checked)
						{
							cb.Checked = isInstalled;
						}
						else
						{
							Game.Player.Money = money - num;
							if (commit != null && !commit(v))
							{
								tm.IsInstalled = isInstalled;
								Game.Player.Money = money;
								cb.Checked = isInstalled;
							}
						}
					}
				}
			}
		};
		modMenu.Add(cb);
	}

	private void UpdateBlip(BusinessState shop)
	{
		int num = shop?.Location ?? (-1);
		if (num != blipLocation || blipEntVer != EntranceBook.Version || (num >= 0 && (!(blip != null) || !blip.Exists())))
		{
			if (blip != null && blip.Exists())
			{
				blip.Delete();
			}
			blip = null;
			blipLocation = num;
			blipEntVer = EntranceBook.Version;
			if (num >= 0)
			{
				blip = BlipReg.Make(Entrances[num]);
				OwnBlip.Style(blip);
				blip.Sprite = BlipSprite.AutoShopProperty;
				OwnBlip.Style(blip);
				blip.IsShortRange = true;
				blip.Name = "Автомастерская " + NameFor(num);
			}
		}
	}

	private static ExteriorScenes.GarageSite Site(int loc)
	{
		return (loc >= 0 && loc < ExteriorScenes.AutoShops.Length) ? ExteriorScenes.AutoShops[loc] : null;
	}

	private void Enter(BusinessState shop, Ped me)
	{
		Vehicle vehicle = (me.IsInVehicle() ? me.CurrentVehicle : null);
		ExteriorScenes.GarageSite site = Site(shop.Location);
		AutoShopContracts.State = stateRef;
		Function.Call(Hash.REQUEST_IPL, InteriorPlacementIpl);
		int num = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, InteriorProbe.X, InteriorProbe.Y, InteriorProbe.Z);
		bool needRefresh = false;
		if (num != 0)
		{
			needRefresh = PrepareInterior(num, shop);
		}
		if (vehicle != null)
		{
			ExteriorScenes.CarIn(site, vehicle);
		}
		else
		{
			ExteriorScenes.WalkIn(site, me);
		}
		if (!Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT))
		{
			GTA.UI.Screen.FadeOut(400);
			Script.Wait(450);
		}
		if (vehicle != null && vehicle.Exists())
		{
			vehicle.IsPositionFrozen = true;
		}
		if (num == 0)
		{
			num = Interiors.Wait(InteriorProbe);
			if (num != 0)
			{
				needRefresh = PrepareInterior(num, shop);
			}
		}
		if (num == 0 || !WaitInteriorReady(num, 10000))
		{

			GssiLog.Write("auto shop: interior " + num + " not ready - stay outside (" + NameFor(shop.Location) + ")");
			StayOutside(site, shop, me, vehicle);
			Notification.PostTicker((num == 0) ? "~r~GssiLife:~s~ интерьер не найден (нужны MP-карты)" : "~r~Интерьер автомастерской ещё не загрузился.~s~ Попробуйте ещё раз.", isImportant: true);
			return;
		}
		PurgeLeftovers(vehicle);
		bool moved;
		if (vehicle != null && vehicle.Exists())
		{
			Vector3 to = SpotPos("vehicle_in", VehicleInSpot);
			Function.Call(Hash.SET_ENTITY_COLLISION, vehicle.Handle, true, true);
			vehicle.IsPositionFrozen = true;
			vehicle.Position = to;
			vehicle.Heading = SpotHeading("vehicle_in", 180f);
			int until = Game.GameTime + 5000;
			while (Game.GameTime < until && !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, vehicle.Handle))
			{
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, to.X, to.Y, to.Z);
				Script.Wait(0);
			}
			vehicle.IsPositionFrozen = false;
			vehicle.Velocity = Vector3.Zero;
			moved = true;
		}
		else
		{
			moved = BusinessKit.MoveSafe(me, InteriorSpawn, InteriorSpawnHeading, fade: false);
		}
		if (moved && needRefresh && !RefreshWithPlayerInside(num, me, vehicle))
		{
			moved = false;
		}
		if (!moved)
		{
			GssiLog.Write("auto shop: move inside failed - stay outside");
			StayOutside(site, shop, me, vehicle);
			return;
		}

		int seen = Game.GameTime + 2000;
		while (Game.GameTime < seen && Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle) == 0)
		{
			Script.Wait(0);
		}
		BusinessKit.Use(shop);
		InteriorMapFix.Resume(Entrances[shop.Location]);
		GssiLog.Write("enter " + NameFor(shop.Location) + " interior=" + num + ((vehicle != null) ? " by car" : " on foot") + ", player interior " + Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle));
		inside = true;
		ScanInteriorOnce();
		SpawnGarage();
		if (vehicle != null)
		{
			StoreArrivingCar(vehicle, me);
		}
		SpawnClientCars(shop);
		SpawnStaff(shop);
		Script.Wait(300);
		GTA.UI.Screen.FadeIn(600);
	}

	private void StayOutside(ExteriorScenes.GarageSite site, BusinessState shop, Ped me, Vehicle vehicle)
	{
		try
		{
			if (vehicle != null && vehicle.Exists())
			{
				Function.Call(Hash.SET_ENTITY_COLLISION, vehicle.Handle, true, true);
				vehicle.IsPositionFrozen = false;
				if (site != null)
				{
					Vector3 to = (site.ExitCar != Vector3.Zero) ? site.ExitCar : (site.CarStart + site.Outward * 2f);
					vehicle.IsPositionFrozen = true;
					vehicle.Position = to;
					vehicle.Heading = (site.ExitCar != Vector3.Zero) ? site.ExitCarHeading : site.OutHeading;
					int until = Game.GameTime + 5000;
					while (Game.GameTime < until && !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, vehicle.Handle))
					{
						Function.Call(Hash.REQUEST_COLLISION_AT_COORD, to.X, to.Y, to.Z);
						Script.Wait(0);
					}
					vehicle.IsPositionFrozen = false;
					Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, vehicle.Handle, 5f);
				}
				vehicle.Velocity = Vector3.Zero;
			}
			else if (me != null && me.Exists() && site != null && site.ExitFoot != Vector3.Zero)
			{
				BusinessKit.MoveSafe(me, site.ExitFoot, site.ExitFootHeading, fade: false);
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("auto shop: stay outside " + ex.Message);
		}
		armed = false;
		GTA.UI.Screen.FadeIn(500);
	}

	private static bool WaitInteriorReady(int id, int ms)
	{
		int until = Game.GameTime + ms;
		while (!Function.Call<bool>(Hash.IS_INTERIOR_READY, id) && Game.GameTime < until)
		{
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, InteriorSpawn.X, InteriorSpawn.Y, InteriorSpawn.Z);
			Script.Wait(0);
		}
		return Function.Call<bool>(Hash.IS_INTERIOR_READY, id);
	}

	private static bool PrepareInterior(int id, BusinessState shop)
	{
		bool wasReady = Function.Call<bool>(Hash.IS_INTERIOR_READY, id);
		bool changed = ApplyStyle(id, shop);
		BusinessKit.EnableOnce(id, InteriorSpawn);
		if (changed)
		{
			GssiLog.Write("auto shop: style " + StyleSig(shop) + (wasReady ? " changed in loaded interior - one refresh after move" : " set before load (no refresh)"));
		}
		return changed && wasReady;
	}

	private static bool RefreshWithPlayerInside(int id, Ped me, Vehicle vehicle)
	{
		Entity e = (vehicle != null && vehicle.Exists()) ? (Entity)vehicle : me;
		e.IsPositionFrozen = true;
		try
		{
			Function.Call(Hash.REFRESH_INTERIOR, id);
			Script.Wait(0);
			BusinessKit.Pin(id, InteriorSpawn, "auto shop", again: true);
			bool ok = WaitInteriorReady(id, 15000);
			int until = Game.GameTime + 5000;
			while (ok && Game.GameTime < until && !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, e.Handle))
			{
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, e.Position.X, e.Position.Y, e.Position.Z);
				Script.Wait(0);
			}
			GssiLog.Write("auto shop: refresh with player inside - " + (ok ? "ready" : "NOT ready"));
			return ok;
		}
		finally
		{
			e.IsPositionFrozen = false;
		}
	}

	private static readonly int[] LeftoverPeds = new int[3] { Game.GenerateHash("IG_Sessanta"), Game.GenerateHash("s_m_m_autoshop_03"), Game.GenerateHash("s_f_m_autoshop_01") };

	private static readonly int[] LeftoverProps = new int[3] { Game.GenerateHash("tr_prop_tr_laptop_jimmy"), Game.GenerateHash("prop_off_chair_04_s"), Game.GenerateHash("prop_amb_phone") };

	private void PurgeLeftovers(Vehicle keep)
	{
		int peds = 0, props = 0, cars = 0;
		try
		{
			Ped me = Game.Player.Character;
			foreach (Ped p in World.GetNearbyPeds(InteriorProbe, 50f))
			{
				if (p == null || !p.Exists() || p == me || p.IsPlayer || Array.IndexOf(LeftoverPeds, p.Model.Hash) < 0)
				{
					continue;
				}
				if (Array.IndexOf(staffPeds, p) >= 0 || AutoShopExtras.IsOurs(p))
				{
					continue;
				}
				p.Delete();
				peds++;
			}
			foreach (Prop o in World.GetNearbyProps(InteriorProbe, 50f))
			{
				if (o == null || !o.Exists() || Array.IndexOf(LeftoverProps, o.Model.Hash) < 0 || AutoShopExtras.IsOurs(o))
				{
					continue;
				}
				if (me != null && Function.Call<bool>(Hash.IS_ENTITY_ATTACHED_TO_ENTITY, o.Handle, me.Handle))
				{
					continue;
				}
				o.Delete();
				props++;
			}
			foreach (Vehicle v in World.GetNearbyVehicles(InteriorProbe, 50f))
			{
				if (v == null || !v.Exists() || v == keep || ManagesVehicle(v) || v == sessantaCar || Array.IndexOf(jobCars, v) >= 0)
				{
					continue;
				}
				if (me != null && me.IsInVehicle(v))
				{
					continue;
				}
				v.Delete();
				cars++;
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("auto shop: leftovers " + ex.Message);
		}
		if (peds + props + cars > 0)
		{
			GssiLog.Write("auto shop: removed leftovers from previous run: peds " + peds + ", props " + props + ", cars " + cars);
		}
	}

	private void Exit(BusinessState shop, Ped me)
	{
		Vehicle vehicle = (me.IsInVehicle() ? me.CurrentVehicle : null);
		GTA.UI.Screen.FadeOut(500);
		Script.Wait(550);
		Vector3 position = Entrances[shop.Location];
		if (vehicle != null)
		{
			TakeOutCar(vehicle);
		}
		RefreshGarageSnapshots();

		ExteriorScenes.GarageSite site = Site(shop.Location);
		float outHeading = (site != null) ? site.OutHeading : ((Headings[shop.Location] + 180f) % 360f);
		inside = false;
		DespawnClientCars(vehicle);
		DespawnGarage(vehicle);
		DespawnStaff();
		AutoShopExtras.Leave();
		save();
		BusinessKit.Release("auto_shop");
		if (vehicle != null)
		{
			if (site != null && ExteriorScenes.CarOut(site, vehicle))
			{
				GssiLog.Write("exit " + NameFor(shop.Location) + " by car (scene)");
				return;
			}
			Vector3 to = (site != null && site.ExitCar != Vector3.Zero) ? site.ExitCar : position;
			vehicle.IsPositionFrozen = true;
			vehicle.Position = to;
			vehicle.Heading = (site != null && site.ExitCar != Vector3.Zero) ? site.ExitCarHeading : outHeading;
			int until = Game.GameTime + 5000;
			while (Game.GameTime < until && !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, vehicle.Handle))
			{
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, to.X, to.Y, to.Z);
				Script.Wait(0);
			}
			vehicle.IsPositionFrozen = false;
			Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, vehicle.Handle, 5f);
			vehicle.Velocity = Vector3.Zero;
		}
		else
		{
			Vector3 to = (site != null && site.ExitFoot != Vector3.Zero) ? site.ExitFoot : ((site != null) ? (position + site.Outward * 1.2f) : position);
			BusinessKit.MoveSafe(me, to, (site != null && site.ExitFoot != Vector3.Zero) ? site.ExitFootHeading : outHeading, fade: false);
		}
		GssiLog.Write("exit " + NameFor(shop.Location) + ((vehicle != null) ? " by car" : " on foot"));
		Script.Wait(200);
		GTA.UI.Screen.FadeIn(600);
	}

	private void ScanInteriorOnce()
	{
		if (scanned)
		{
			return;
		}
		scanned = true;
		try
		{
			Prop[] nearbyProps = World.GetNearbyProps(InteriorProbe, 45f);
			GssiLog.Write("SCAN props=" + nearbyProps.Length);
			Prop[] array = nearbyProps;
			foreach (Prop prop in array)
			{
				Vector3 position = prop.Position;
				GssiLog.Write("SCAN prop " + prop.Model.Hash.ToString("X8") + " " + position.X.ToString("0.00") + " " + position.Y.ToString("0.00") + " " + position.Z.ToString("0.00") + " h" + prop.Heading.ToString("0"));
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("SCAN failed: " + ex.Message);
		}
	}

	internal static bool Set(int interior, string name, bool on)
	{
		bool now = Function.Call<bool>(Hash.IS_INTERIOR_ENTITY_SET_ACTIVE, interior, name);
		if (now == on)
		{
			return false;
		}
		Function.Call(on ? Hash.ACTIVATE_INTERIOR_ENTITY_SET : Hash.DEACTIVATE_INTERIOR_ENTITY_SET, interior, name);
		return true;
	}

	private static bool ApplyStyle(int interior, BusinessState shop)
	{
		bool changed = false;
		int num = Math.Max(0, Math.Min(8, shop.InteriorStyle)) + 1;
		for (int i = 1; i <= 9; i++)
		{
			changed |= Set(interior, "entity_set_style_" + i, i == num);
		}
		changed |= Set(interior, "entity_set_tints", on: true);
		int tint = Math.Max(0, shop.Decor) + 1;
		int known;
		if (!appliedTint.TryGetValue(interior, out known) || known != tint)
		{
			Function.Call(Hash.SET_INTERIOR_ENTITY_SET_TINT_INDEX, interior, "entity_set_tints", tint);

			if (appliedTint.ContainsKey(interior))
			{
				changed = true;
			}
			appliedTint[interior] = tint;
		}
		changed |= Set(interior, "entity_set_bedroom", shop.PersonalQuarters);
		changed |= Set(interior, "entity_set_bedroom_empty", !shop.PersonalQuarters);
		changed |= Set(interior, "entity_set_car_lift_default", on: true);
		changed |= Set(interior, "entity_set_car_lift_purchase", shop.EquipmentLevel > 0);
		changed |= Set(interior, "entity_set_box_clutter", on: false);
		changed |= Set(interior, "entity_set_chalkboard", AutoShopContracts.ActiveContract(shop) >= 0);
		changed |= Set(interior, "entity_set_cabinets", on: true);
		changed |= Set(interior, "entity_set_table", shop.EquipmentLevel == 0);
		changed |= Set(interior, "entity_set_laptop", on: true);
		changed |= Set(interior, "entity_set_lightbox", on: true);
		changed |= Set(interior, "entity_set_def_table", on: true);
		changed |= Set(interior, "entity_set_cut_seats", on: false);
		changed |= Set(interior, "entity_set_car_lift_cutscene", on: false);
		changed |= AutoShopContracts.ApplyBoard(interior, shop);
		renoSig = BusinessKit.Sig(shop);
		return changed;
	}

	private static string renoSig;

	private static readonly Dictionary<int, int> appliedTint = new Dictionary<int, int>();

	private static string StyleSig(BusinessState shop)
	{
		return BusinessKit.Sig(shop, AutoShopContracts.ActiveContract(shop));
	}

	private void UpdateClients(BusinessState shop)
	{
		int gameTime = Game.GameTime;
		int num = LiftCount(shop);
		if (stateRef != null && !stateRef.Data.ContainsKey(JobKey(shop, "first")) && jobs[0] == null)
		{
			stateRef.Data[JobKey(shop, "first")] = "1";
			arrivals[0].RollAt = -1;
			arrivals[0].ArriveAt = gameTime + 60000;
			GssiLog.Write("first customer scheduled in 60 s (arrives when Franklin is not inside)");
		}
		for (int i = 0; i < num; i++)
		{
			bool freeLift = jobs[i] == null;
			if (ClientJobs.ArrivalTick(arrivals[i], gameTime, num, freeLift, inside, rng))
			{
				jobs[i] = ClientJobs.Create(rng, i);
				SaveJobs();
				GssiLog.Write("new client lift " + (i + 1) + ": " + jobs[i].Model + " class " + jobs[i].VehicleClass + " tasks=" + jobs[i].Tasks.Count);
				Notification.PostTicker("~b~Sessanta~s~: новый клиент оставил машину в автомастерской — " + jobs[i].Label + ".", isImportant: true);
			}
		}
		for (int i = 0; i < 2; i++)
		{
			Vehicle vehicle = jobCars[i];
			if (vehicle != null && vehicle.Exists() && vehicle.IsDead)
			{
				ReturnToShop(i, "~r~Машина клиента уничтожена.~s~ Она снова в автомастерской, тюнинг сохранён.");
			}
		}
	}

	private void SpawnClientCars(BusinessState shop)
	{
		for (int i = 0; i < LiftCount(shop); i++)
		{
			SpawnClientCar(i);
		}
	}

	private void SpawnClientCar(int lift)
	{
		ClientJob clientJob = jobs[lift];
		if (clientJob == null || lift == deliveringLift || (jobCars[lift] != null && jobCars[lift].Exists()))
		{
			return;
		}
		Model model = new Model(clientJob.Model);
		if (!model.IsInCdImage || !model.IsVehicle)
		{
			GssiLog.Write("client model not in game: " + clientJob.Model);
			return;
		}
		if (!model.Request(3000))
		{
			GssiLog.Write("client model not loaded: " + clientJob.Model);
			return;
		}
		Vector3 vector = LiftPos(lift);
		Vehicle vehicle = World.CreateVehicle(model, vector, LiftHead(lift));
		model.MarkAsNoLongerNeeded();
		if (vehicle == null)
		{
			GssiLog.Write("client car spawn FAILED lift " + (lift + 1) + " at " + vector);
			return;
		}
		vehicle.IsPersistent = true;
		vehicle.Position = vector;
		vehicle.IsPositionFrozen = true;
		vehicle.Mods.InstallModKit();
		vehicle.LockStatus = VehicleLockStatus.Unlocked;
		bool flag = false;
		foreach (ClientTask task in clientJob.Tasks)
		{
			if (task.Done)
			{
				ApplyTask(vehicle, task);
			}
			if (task.Kind == "repair" && task.Done)
			{
				flag = true;
			}
		}
		if (!flag)
		{
			vehicle.BodyHealth = 650f;
			vehicle.EngineHealth = 700f;
		}
		if (!string.IsNullOrEmpty(clientJob.ExtraDone))
		{
			ApplyExtra(vehicle, clientJob.ExtraDone);
		}
		GssiLog.Write("client car " + clientJob.Model + " lift " + (lift + 1) + " at " + vector);
		jobCars[lift] = vehicle;
	}

	private void DespawnClientCars(Vehicle keep)
	{
		for (int i = 0; i < 2; i++)
		{
			Vehicle vehicle = jobCars[i];
			if (!(vehicle == null) && vehicle.Exists() && !(vehicle == keep) && i != deliveringLift)
			{
				vehicle.Delete();
				jobCars[i] = null;
			}
		}
	}

	private bool TryClientCarPrompt(BusinessState shop, Ped me)
	{
		for (int i = 0; i < 2; i++)
		{
			Vehicle vehicle = jobCars[i];
			if (jobs[i] != null && !(vehicle == null) && vehicle.Exists() && i != deliveringLift && !(me.Position.DistanceTo(vehicle.Position) > 3.2f))
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Заказ клиента: " + jobs[i].Label);
				if (Game.IsControlJustPressed(Control.Context))
				{
					OpenWorkMenu(shop, i);
				}
				return true;
			}
		}
		return false;
	}

	private void OpenWorkMenu(BusinessState shop, int lift)
	{
		menuLift = lift;
		ClientJob job = jobs[lift];
		workMenu.Clear();
		workMenu.Name = job.Label + " (" + ClientJobs.ClassNames[job.VehicleClass] + " класс)";
		foreach (ClientTask task in job.Tasks)
		{
			ClientTask t = task;
			NativeItem nativeItem = new NativeItem((t.Done ? "[готово] " : "") + t.Title, t.Done ? "Уже сделано" : "Стоимость работы, вернёт клиент при доставке");
			nativeItem.AltTitle = (t.Done ? "" : ("$" + t.Cost.ToString("N0")));
			nativeItem.Enabled = !t.Done;
			nativeItem.Activated += delegate
			{
				DoTask(shop, lift, t);
			};
			workMenu.Add(nativeItem);
		}
		for (int i = 0; i < ClientJobs.ExtraKinds.Length; i++)
		{
			string kind = ClientJobs.ExtraKinds[i];
			bool flag = job.ExtraDone == kind;
			NativeItem nativeItem2 = new NativeItem("Доп.: " + ClientJobs.ExtraTitles[i] + (flag ? " [установлено]" : ""), "Не входит в заказ. Если клиенту понравится — бонус до $5,000, если нет — штраф. Можно одно.");
			nativeItem2.Enabled = job.Ready && string.IsNullOrEmpty(job.ExtraDone);
			nativeItem2.Activated += delegate
			{
				job.ExtraDone = kind;
				Vehicle vehicle = jobCars[lift];
				if (vehicle != null && vehicle.Exists())
				{
					ApplyExtra(vehicle, kind);
				}
				SaveJobs();
				OpenWorkMenu(shop, lift);
			};
			workMenu.Add(nativeItem2);
		}
		long num = ClientJobs.Payout(job, 100);
		NativeItem nativeItem3 = new NativeItem("Доставить самому", job.Ready ? ("30 минут на доставку. Без повреждений: $" + num.ToString("N0")) : "Сначала выполните весь заказ");
		nativeItem3.Enabled = job.Ready;
		nativeItem3.Activated += delegate
		{
			StartSelfDelivery(shop, lift);
		};
		workMenu.Add(nativeItem3);
		int num2 = AutoShopCatalog.StaffCount(shop.Staff);
		bool flag2 = AvailableStaff(shop.Staff) >= 0;
		NativeItem nativeItem4 = new NativeItem("Отправить с сотрудником", (num2 == 0) ? "Сотрудники не наняты" : ((!flag2) ? "Все сотрудники заняты" : "Сотрудник везёт долго и может повредить машину — тогда оплата меньше"));
		nativeItem4.Enabled = job.Ready && flag2;
		nativeItem4.Activated += delegate
		{
			StartStaffDelivery(lift);
		};
		workMenu.Add(nativeItem4);

		NativeItem courierItem = new NativeItem("Доставить курьером", job.Ready ? ("Эвакуатор с охраной спереди и сзади. Вы получите $" + (num * (100 - NpcDelivery.FeePercent) / 100).ToString("N0") + " (рабочим — зарплата и премия). Могут напасть.") : "Сначала выполните весь заказ");
		courierItem.Enabled = job.Ready && deliveringLift != lift;
		courierItem.Activated += delegate
		{
			StartCourierDelivery(lift);
		};
		workMenu.Add(courierItem);
		AddBuyItem(shop, lift, job);
		workMenu.Visible = true;
	}

	private void DoTask(BusinessState shop, int lift, ClientTask t)
	{
		if (t.Done)
		{
			return;
		}
		if (Game.Player.Money < t.Cost)
		{
			Notification.PostTicker("~r~Не хватает денег на работу.", isImportant: true);
			return;
		}
		long bank = stateRef.Bank;
		stateRef.Bank = Game.Player.Money - t.Cost;
		t.Done = true;
		try
		{
			SaveJobs();
		}
		catch (Exception ex)
		{
			stateRef.Bank = bank;
			t.Done = false;
			GssiLog.Write("client work save: " + ex.Message);
			Notification.PostTicker("~r~Не удалось сохранить работу по заказу.", isImportant: true);
			return;
		}
		Game.Player.Money = (int)stateRef.Bank;
		Vehicle vehicle = jobCars[lift];
		if (vehicle != null && vehicle.Exists())
		{
			ApplyTask(vehicle, t);
		}
		OpenWorkMenu(shop, lift);
		if (jobs[lift] != null && jobs[lift].Ready)
		{
			Notification.PostTicker("~g~Заказ выполнен.~s~ Машину можно доставлять.", isImportant: true);
		}
	}

	private static void SetMod(Vehicle v, VehicleModType type, int level)
	{
		VehicleMod vehicleMod = v.Mods[type];
		if (vehicleMod.Count > 0)
		{
			vehicleMod.Index = Math.Min(level, vehicleMod.Count - 1);
		}
	}

	internal static void ApplyTask(Vehicle v, ClientTask t)
	{
		v.Mods.InstallModKit();
		switch (t.Kind)
		{
		case "repair":
			v.Repair();
			break;
		case "engine":
			SetMod(v, VehicleModType.Engine, t.Level);
			break;
		case "brakes":
			SetMod(v, VehicleModType.Brakes, t.Level);
			break;
		case "transmission":
			SetMod(v, VehicleModType.Transmission, t.Level);
			break;
		case "suspension":
			SetMod(v, VehicleModType.Suspension, t.Level);
			break;
		case "armor":
			SetMod(v, VehicleModType.Armor, t.Level - 1);
			break;
		case "turbo":
			v.Mods[VehicleToggleModType.Turbo].IsInstalled = true;
			break;
		case "xenon":
			v.Mods[VehicleToggleModType.XenonHeadlights].IsInstalled = true;
			break;
		case "respray":
		{
			VehicleColor vehicleColor = (VehicleColor)ClientJobs.ColorIds[Math.Max(0, Math.Min(ClientJobs.ColorIds.Length - 1, t.Level))];
			v.Mods.PrimaryColor = vehicleColor;
			v.Mods.SecondaryColor = vehicleColor;
			break;
		}
		case "wheels":
			SetMod(v, VehicleModType.FrontWheel, t.Level);
			break;
		}
	}

	internal static void ApplyExtra(Vehicle v, string kind)
	{
		v.Mods.InstallModKit();
		switch (kind)
		{
		case "spoiler":
			SetMod(v, VehicleModType.Spoilers, 1);
			break;
		case "exhaust":
			SetMod(v, VehicleModType.Exhaust, 1);
			break;
		case "skirts":
			SetMod(v, VehicleModType.SideSkirt, 1);
			break;
		case "tint":
			v.Mods.WindowTint = VehicleWindowTint.DarkSmoke;
			break;
		case "neon":
			v.Mods.SetNeonLightsOn(VehicleNeonLight.Left, on: true);
			v.Mods.SetNeonLightsOn(VehicleNeonLight.Right, on: true);
			v.Mods.SetNeonLightsOn(VehicleNeonLight.Front, on: true);
			v.Mods.SetNeonLightsOn(VehicleNeonLight.Back, on: true);
			v.Mods.NeonLightsColor = Color.FromArgb(255, 0, 150, 255);
			break;
		case "horn":
			SetMod(v, VehicleModType.Horns, 1);
			break;
		}
	}

	private void StartSelfDelivery(BusinessState shop, int lift)
	{
		Vehicle vehicle = jobCars[lift];
		if (!(vehicle == null) && vehicle.Exists())
		{
			workMenu.Visible = false;
			deliveringLift = lift;
			deliveryStartedAt = Game.GameTime;
			deliveryPoint = McMissionKit.Street(Customers[rng.Next(Customers.Length)]);
			if (deliveryBlip != null && deliveryBlip.Exists())
			{
				deliveryBlip.Delete();
			}
			deliveryBlip = BlipReg.Make(deliveryPoint);
			deliveryBlip.Color = BlipColor.Yellow;
			deliveryBlip.ShowRoute = true;
			deliveryBlip.Name = "Клиент";
			vehicle.IsPositionFrozen = false;
			Game.Player.Character.SetIntoVehicle(vehicle, VehicleSeat.Driver);
			GssiLog.Write("self delivery " + jobs[lift].Label + " to " + deliveryPoint);
			Notification.PostTicker("Отвезите ~y~" + jobs[lift].Label + "~s~ клиенту. Повреждения уменьшат оплату.", isImportant: true);
		}
	}

	private void UpdateDelivery(BusinessState shop)
	{
		if (deliveringLift < 0)
		{
			return;
		}
		int num = deliveringLift;
		Vehicle vehicle = jobCars[num];
		if (vehicle == null || !vehicle.Exists())
		{
			ReturnToShop(num, "Машина клиента потеряна. Она снова в автомастерской.");
			return;
		}
		int num2 = 1800000 - (Game.GameTime - deliveryStartedAt);
		if (num2 <= 0)
		{
			ReturnToShop(num, "~r~Время доставки вышло.~s~ Машина снова в автомастерской.");
			return;
		}
		if (num2 <= 300000)
		{
			GTA.UI.Screen.ShowSubtitle("Доставка: " + num2 / 60000 + ":" + (num2 / 1000 % 60).ToString("00"), 100);
		}
		if (inside)
		{
			return;
		}
		if (vehicle.Position.DistanceTo(deliveryPoint) < 40f)
		{
			World.DrawMarker(MarkerType.Cylinder, deliveryPoint - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(4f, 4f, 1f), Color.FromArgb(120, 240, 200, 80));
		}
		if (vehicle.Position.DistanceTo(deliveryPoint) < 6f && vehicle.Speed < 2f)
		{
			int num3 = (int)Math.Max(0f, Math.Min(100f, vehicle.BodyHealth / 10f));
			long num4 = ClientJobs.Payout(jobs[num], num3);

			if (currentShop != null && currentShop.Supplies >= 10 && OwnerPicks.Mech("auto_shop", "supply")) { currentShop.Supplies -= 10; num4 = num4 * 110 / 100; }
			GssiLedger.Income("auto_shop", num4, "Машина клиента доставлена");
			long num5 = ClientJobs.ExtraBonus(jobs[num]);
			Notification.PostTicker(((num3 < 95) ? "~o~Клиент недоволен повреждениями.~s~" : "~g~Клиент доволен!~s~") + " Оплата: $" + num4.ToString("N0") + ((num5 == 0 || num3 < 95) ? "" : ((num5 > 0) ? (" (бонус $" + num5.ToString("N0") + ")") : " (штраф за доп. улучшение)")), isImportant: true);
			GssiLog.Write("delivered " + jobs[num].Model + " health " + num3 + " pay " + num4);
			Ped character = Game.Player.Character;
			if (character.IsInVehicle(vehicle))
			{
				character.Task.LeaveVehicle(vehicle, closeDoor: false);
			}
			vehicle.IsPersistent = false;
			vehicle.MarkAsNoLongerNeeded();
			jobCars[num] = null;
			FinishJob(num);
		}
	}

	private void ReturnToShop(int lift, string message)
	{
		Vehicle vehicle = jobCars[lift];
		if (vehicle != null && vehicle.Exists())
		{
			vehicle.IsPersistent = false;
			vehicle.MarkAsNoLongerNeeded();
		}
		jobCars[lift] = null;
		if (deliveringLift == lift)
		{
			deliveringLift = -1;
			if (deliveryBlip != null && deliveryBlip.Exists())
			{
				deliveryBlip.Delete();
			}
			deliveryBlip = null;
		}
		Notification.PostTicker(message, isImportant: true);
		GssiLog.Write("client car back to shop lift " + (lift + 1));
		if (inside)
		{
			SpawnClientCar(lift);
		}
	}

	private void StartCourierDelivery(int lift)
	{
		ClientJob clientJob = jobs[lift];
		if (clientJob == null || !clientJob.Ready || currentShop == null || !currentShop.Owned || deliveringLift == lift)
		{
			return;
		}
		long pay = ClientJobs.Payout(clientJob, 100);
		string err = NpcDelivery.Instance.Start(stateRef, "auto_shop", "машина клиента " + clientJob.Label, Entrances[currentShop.Location], pay, "flatbed");
		if (err != null)
		{
			Notification.PostTicker("~r~" + err, isImportant: true);
			return;
		}
		jobs[lift] = null;
		arrivals[lift] = new ClientJobs.Arrival();
		try { SaveJobs(); } catch (Exception ex) { GssiLog.Write("courier delivery save: " + ex.Message); }
		workMenu.Visible = false;
		if (menuLift == lift) menuLift = -1;
		Vehicle vehicle = jobCars[lift];
		if (vehicle != null && vehicle.Exists()) vehicle.Delete();
		jobCars[lift] = null;
	}

	private void StartStaffDelivery(int lift)
	{
		ClientJob clientJob = jobs[lift];
		if (clientJob == null || !clientJob.Ready || currentShop == null || !currentShop.Owned || deliveringLift == lift)
		{
			return;
		}
		int num = AvailableStaff(currentShop.Staff);
		if (num >= 0)
		{
			StaffRun staffRun = new StaffRun();
			staffRun.Worker = num;
			staffRun.DoneAt = Game.GameTime + 720000;
			bool flag = rng.Next(100) < 25;
			staffRun.Pay = ClientJobs.Payout(clientJob, flag ? 60 : 100);
			staffRun.Label = (flag ? "!" : "") + clientJob.Label;
			ClientJobs.Arrival arrival = arrivals[lift];
			staffRuns.Add(staffRun);
			jobs[lift] = null;
			arrivals[lift] = new ClientJobs.Arrival();
			try
			{
				SaveJobs();
			}
			catch (Exception ex)
			{
				staffRuns.Remove(staffRun);
				jobs[lift] = clientJob;
				arrivals[lift] = arrival;
				GssiLog.Write("staff delivery save: " + ex.Message);
				Notification.PostTicker("~r~Не удалось сохранить доставку сотрудником.", isImportant: true);
				return;
			}
			workMenu.Visible = false;
			if (menuLift == lift)
			{
				menuLift = -1;
			}
			if (inside)
			{
				SpawnStaff(currentShop);
			}
			GssiLog.Write("staff delivery " + clientJob.Label + " pay " + staffRun.Pay + (flag ? " damaged" : ""));
			Vehicle vehicle = jobCars[lift];
			if (vehicle != null && vehicle.Exists())
			{
				vehicle.Delete();
			}
			jobCars[lift] = null;
			Notification.PostTicker("Сотрудник забрал ключи и повёз ~b~" + clientJob.Label + "~s~ клиенту.", isImportant: true);
		}
	}

	private void UpdateStaffRuns(BusinessState shop)
	{
		int gameTime = Game.GameTime;
		for (int num = staffRuns.Count - 1; num >= 0; num--)
		{
			if (gameTime < staffRuns[num].DoneAt)
			{
				continue;
			}
			StaffRun staffRun = staffRuns[num];
			bool flag = staffRun.Label.StartsWith("!");
			long num2 = Game.Player.Money + staffRun.Pay;
			if (num2 <= int.MaxValue)
			{
				long bank = stateRef.Bank;
				stateRef.Bank = num2;
				staffRuns.RemoveAt(num);
				try
				{
					SaveJobs();
				}
				catch (Exception ex)
				{
					stateRef.Bank = bank;
					staffRuns.Insert(num, staffRun);
					staffRun.DoneAt = gameTime + 5000;
					GssiLog.Write("staff delivery payout save: " + ex.Message);
					continue;
				}
				Game.Player.Money = (int)num2;
				Notification.PostTicker(flag ? ("~b~Sessanta~s~: машина доехала, но побитая — клиент заплатил не всё. $" + staffRun.Pay.ToString("N0")) : ("~b~Sessanta~s~: клиент доволен, полная оплата. $" + staffRun.Pay.ToString("N0")), isImportant: true);
				GssiLog.Write("staff delivery paid " + staffRun.Pay + (flag ? " (damaged)" : ""));
				if (inside)
				{
					SpawnStaff(shop);
				}
			}
		}
		if (gameTime - lastRunSave > 30000 || gameTime < lastRunSave)
		{
			lastRunSave = gameTime;
			SaveJobs();
		}
	}

	private void FinishJob(int lift)
	{
		jobs[lift] = null;
		jobCars[lift] = null;
		arrivals[lift] = new ClientJobs.Arrival();
		if (deliveringLift == lift)
		{
			deliveringLift = -1;
			if (deliveryBlip != null && deliveryBlip.Exists())
			{
				deliveryBlip.Delete();
			}
			deliveryBlip = null;
		}
		if (menuLift == lift)
		{
			workMenu.Visible = false;
			menuLift = -1;
		}
		SaveJobs();
	}

	public string ClientSummary()
	{
		int num = 0;
		ClientJob[] array = jobs;
		foreach (ClientJob clientJob in array)
		{
			if (clientJob != null)
			{
				num++;
			}
		}
		return "Клиентов ждут: " + num + ", сотрудники в пути: " + staffRuns.Count;
	}

	public void Cleanup()
	{
		ExteriorScenes.Cleanup();
		AutoShopExtras.Leave();
		if (blip != null && blip.Exists())
		{
			blip.Delete();
		}
		if (deliveryBlip != null && deliveryBlip.Exists())
		{
			deliveryBlip.Delete();
		}
		DespawnStaff();
		if (stateRef != null)
		{
			RefreshGarageSnapshots();
		}
		DespawnGarage(Game.Player.Character.IsInVehicle() ? Game.Player.Character.CurrentVehicle : null);
		for (int i = 0; i < 2; i++)
		{
			if (jobCars[i] != null && jobCars[i].Exists())
			{
				jobCars[i].Delete();
			}
		}
	}
}
