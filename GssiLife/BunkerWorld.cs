using System;
using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;

namespace GssiLife;

internal sealed class BunkerWorld
{
	private const float DuneHeading = 180f;

	internal const int FmCodeBase = 100000;

	private static readonly string[] Mercs = new string[3] { "s_m_y_blackops_01", "s_m_y_blackops_02", "s_m_y_blackops_03" };

	private readonly OfficeGarageInterior interior = new OfficeGarageInterior();

	private readonly BunkerScreen screen = new BunkerScreen();

	private readonly MocInterior mocInterior = new MocInterior();

	private readonly MocWeaponWorkshop mocWeapons;

	private readonly GunLocker gunLocker;

	internal Action<Vehicle> OpenMocWorkshop;

	private readonly ChairSeat seat = new ChairSeat();

	private readonly McMissionKit kit = new McMissionKit();

	private readonly McMissionKit raidKit = new McMissionKit();

	private readonly BunkerStaffScenes staff = new BunkerStaffScenes();

	private readonly Random rng = new Random();

	private Blip blip;

	private int blipLocation = -1;
	private int blipEntVer = -1;

	private bool inside;

	private int crewSignature = -1;

	private int lastTick = -1;

	private int checkpointMs;

	private int nextDoor;

	private int nextMocSave;

	private bool workshopRecoveryAttempted;

	private BunkerCore.Job job;

	private Vehicle[] cars = new Vehicle[0];

	private Vector3[] drops = new Vector3[0];

	private Blip dropBlip;

	private int dropFor = -1;

	private int waves;

	private int nextWave;

	private int jobTick;

	private Vector3 target;

	private bool targetSpawned;

	private Vehicle supplyCar;

	private Ped carrier;

	private Prop crate;

	private Blip targetBlip;

	private static readonly Vector3 DuneBay = new Vector3(868.678f, -3239.935f, -98.584f);

	private static readonly Vector3[] CarGate = new Vector3[12]
	{
		new Vector3(-753.40f, 5944.25f, 19.76f),
		new Vector3(-388.59f, 4338.23f, 56.20f),
		new Vector3(-3029.63f, 3334.49f, 10.07f),
		new Vector3(-3155.38f, 1377.01f, 17.31f),
		new Vector3(1798.87f, 4705.08f, 39.93f),
		new Vector3(40.89f, 2928.09f, 55.72f),
		new Vector3(494.29f, 3015.83f, 41.04f),
		new Vector3(849.68f, 3024.48f, 41.22f),
		new Vector3(2107.54f, 3324.57f, 45.32f),
		new Vector3(2488.67f, 3164.58f, 49.10f),
		new Vector3(1572.07f, 2223.76f, 78.39f),
		IslandBiz.BunkerGate
	};

	private static readonly Vector3[] CarOut = new Vector3[12]
	{
		new Vector3(-746.313f, 5940.402f, 18.167f),
		new Vector3(-386.4257f, 4325.166f, 53.3354f),
		new Vector3(-3030.097f, 3356.409f, 8.0398f),
		new Vector3(-3137.22f, 1378.2778f, 18.441f),
		new Vector3(1781.5994f, 4708.8276f, 39.7381f),
		new Vector3(48.7849f, 2911.5938f, 53.6402f),
		new Vector3(497.5895f, 3028.1028f, 39.5679f),
		new Vector3(850.2878f, 3031.751f, 40.316f),
		new Vector3(2091.7314f, 3324.205f, 44.1972f),
		new Vector3(2485.7732f, 3176.0364f, 48.4308f),
		new Vector3(1582.911f, 2205.483f, 77.915f),
		IslandBiz.BunkerCar
	};

	private static readonly float[] CarOutH = new float[12] { 283.8f, 188.1971f, 307.8f, 269.9999f, 94.3983f, 202.4001f, 336.7987f, 356f, 101.3998f, 12.7999f, 85.397f, IslandBiz.BunkerCarHeading };

	internal static void IslandShift(float dz)
	{
		int i = IslandBiz.BunkerLoc;
		if (i < CarGate.Length) CarGate[i].Z += dz;
		if (i < CarOut.Length) CarOut[i].Z += dz;
	}

	private static readonly Vector3 CarArrival = new Vector3(886.6f, -3244.7f, -98.3f);

	private const float CarArrivalH = 85.45f;

	private readonly GarageDriveOut carDrive = new GarageDriveOut("bunker garage", new Vector3(900f, -3250f, -98.5f), new Vector3(915f, -3240f, -96f), "Заехать в бункер") { AdoptOnExit = false };

	private Vehicle bunkerCar;

	private int bunkerCarLoc = -1;

	private int nextCarPrompt;

	private bool CanDriveInBunker(Vehicle v)
	{
		if (v == null || !v.Exists() || v.IsDead || v == mocCab || v == mocTrailer || v == dune || v == supplyCar || v == mocWorkshopVehicle || carts.Contains(v))
		{
			return false;
		}
		Model m = v.Model;
		return m.IsCar || m.IsBike || m.IsQuadBike;
	}

	private static GarageDriveOut.Street CarStreet(int loc)
	{
		if (loc < 0 || loc >= CarOut.Length)
		{
			return null;
		}
		return new GarageDriveOut.Street(CarGate[loc], 0f, CarOut[loc], CarOutH[loc], Vector3.Zero, 0f);
	}

	private bool TickCarGate(PlayerState state, BusinessState b, Ped me, bool menuOpen)
	{
		int loc = b.Location;
		if (menuOpen || loc < 0 || loc >= CarGate.Length || !me.IsInVehicle() || Game.GameTime < nextCarPrompt)
		{
			return false;
		}
		Vehicle v = me.CurrentVehicle;
		Vector3 p = v.Position;
		Vector3 g = CarGate[loc];
		if (v.Driver != me || new Vector2(p.X - g.X, p.Y - g.Y).Length() > 6.5f || Math.Abs(p.Z - g.Z) > 4f)
		{
			return false;
		}
		if (!CanDriveInBunker(v))
		{
			GssiHint.Frame("На этом транспорте в бункер не заехать.");
			return true;
		}
		if (v.Speed > 6f)
		{
			return true;
		}
		GssiHint.Frame("~INPUT_CONTEXT~ Заехать в бункер");
		if (Game.IsControlJustPressed(Control.Context))
		{
			nextCarPrompt = Game.GameTime + 2000;
			DriveIntoBunker(state, b, me, v);
		}
		return true;
	}

	private void DriveIntoBunker(PlayerState state, BusinessState b, Ped me, Vehicle v)
	{
		GTA.UI.Screen.FadeOut(500);
		Script.Wait(550);
		Vector3 back = v.Position;
		float backH = v.Heading;
		bool ok = false;
		try
		{
			if (!interior.Load("gr_grdlc_interior_placement_interior_1_grdlc_int_02_milo_", BunkerCatalog.Probe))
			{
				Notification.PostTicker("~r~Интерьер бункера не загрузился.", isImportant: true);
				return;
			}
			lastState = state;
			ApplySets(state, b);
			v.Velocity = Vector3.Zero;
			v.IsPositionFrozen = true;
			Function.Call(Hash.SET_ENTITY_COORDS, v.Handle, CarArrival.X, CarArrival.Y, CarArrival.Z + 0.5f, false, false, false, true);
			v.Heading = CarArrivalH;
			int until = Game.GameTime + 6000;
			while (Game.GameTime < until && !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, v.Handle))
			{
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, CarArrival.X, CarArrival.Y, CarArrival.Z);
				Script.Wait(50);
			}
			ok = Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, v.Handle) && v.Position.DistanceTo(CarArrival) < 6f && me.IsInVehicle(v);
			if (!ok)
			{

				Function.Call(Hash.SET_ENTITY_COORDS, v.Handle, back.X, back.Y, back.Z, false, false, false, true);
				v.Heading = backH;
				v.IsPositionFrozen = false;
				interior.Dispose();
				Notification.PostTicker("~r~Бункер ещё не загрузился — попробуйте снова.", isImportant: true);
				GssiLog.Write("bunker garage: drive in failed (not loaded) - car stays outside");
				return;
			}
			v.IsPositionFrozen = false;
			Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v.Handle, 5f);
			bunkerCar = v;
			bunkerCarLoc = b.Location;
			EnterTail(state, b);
			GssiLog.Write("bunker garage: drove in " + b.Location + " model " + v.Model.Hash);
		}
		finally
		{
			GTA.UI.Screen.FadeIn(700);
		}
	}

	private bool TickCarInside(PlayerState state, BusinessState b, Ped me)
	{
		if (!me.IsInVehicle())
		{
			return false;
		}
		Vehicle v = me.CurrentVehicle;
		if (v.Driver != me || !CanDriveInBunker(v))
		{
			return false;
		}
		if (bunkerCar != v)
		{
			bunkerCar = v;
			bunkerCarLoc = b.Location;
		}
		VehicleWorkshop.EnsureDrivable(v, "bunker garage");
		carDrive.TickInside(me, CarStreet(b.Location), b.Id, (Vehicle x) => (x == bunkerCar) ? 0 : (-1), null, delegate
		{
			bunkerCar = null;
			bunkerCarLoc = -1;
			Leave(animate: false);
			nextDoor = Game.GameTime + 1500;
			nextCarPrompt = Game.GameTime + 3000;
		});
		return true;
	}

	private void ParkBunkerCarOutside()
	{
		Vehicle v = bunkerCar;
		int loc = bunkerCarLoc;
		bunkerCar = null;
		bunkerCarLoc = -1;
		try
		{
			Ped me = Game.Player.Character;
			if (v == null || !v.Exists() || v.IsDead || loc < 0 || loc >= CarOut.Length || (me != null && me.Exists() && me.IsInVehicle(v)))
			{
				return;
			}
			Function.Call(Hash.SET_ENTITY_COORDS, v.Handle, CarOut[loc].X, CarOut[loc].Y, CarOut[loc].Z + 0.6f, false, false, false, true);
			v.Heading = CarOutH[loc];
			Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v.Handle, 5f);
			GssiLog.Write("bunker garage: car left inside - parked outside at " + CarOut[loc]);
		}
		catch (Exception ex)
		{
			GssiLog.Write("bunker garage: park outside " + ex.Message);
		}
	}

	private static readonly Vector3[] AmmuStores = new Vector3[11]
	{
		new Vector3(28.423f, -1110.8136f, 28.2848f),
		new Vector3(1704.9661f, 3749.7092f, 33.0188f),
		new Vector3(223.949f, -38.7894f, 68.6483f),
		new Vector3(837.7854f, -1017.9628f, 26.3045f),
		new Vector3(-313.1914f, 6093.351f, 30.4625f),
		new Vector3(-663.4631f, -952.8069f, 20.3143f),
		new Vector3(-1323.0597f, -392.8577f, 35.4596f),
		new Vector3(-1106.1018f, 2684.35f, 18.0953f),
		new Vector3(-3157.9321f, 1081.309f, 19.6953f),
		new Vector3(2562.8818f, 312.8641f, 107.4612f),
		new Vector3(822.48f, -2142.8745f, 27.8496f)
	};

	private static readonly string[][] AmmuGangs = new string[3][]
	{
		new string[2] { "gburrito", "g_m_y_lost_01" },
		new string[2] { "dubsta", "g_m_m_chigoon_01" },
		new string[2] { "mesa3", "s_m_y_blackops_01" }
	};

	private readonly McMissionKit ammuKit = new McMissionKit();

	private Vehicle dune;

	private Blip duneBlip;

	private Blip ammuBlip;

	private bool ammuRunning;

	private int ammuLeft;

	private int ammuTick;

	private int ammuWaves;

	private int ammuNextWave;

	private int ammuGang;

	private Vector3 ammuStore;

	private bool raidLoaded;

	private bool raidSpawned;

	private int raidWave;

	private Blip raidBlip;

	private int raidTick;

	private bool remoteScreen;

	private static readonly Vector3 GunLockerSpot = new Vector3(908.43f, -3203.5f, -97.19f);

	private readonly LockerShelf shelf = LockerShelf.Bunker();

	private readonly BunkerStorage storage = new BunkerStorage();

	private static readonly Cctv.Point[] BunkerCams = new Cctv.Point[7]
	{
		new Cctv.Point(new Vector3(890.2434f, -3225.9353f, -95.9247f), new Vector3(-21.6518f, 0f, -69.0302f), "BUNK_CCTV_1", "MPTV_CCTV1"),
		new Cctv.Point(new Vector3(894.8196f, -3196.8809f, -96.2448f), new Vector3(-20.7705f, 0f, 153.3051f), "BUNK_CCTV_2", "MPTV_CCTV1"),
		new Cctv.Point(new Vector3(865.0455f, -3243.0938f, -94.8266f), new Vector3(-15.1147f, 0f, -93.1612f), "BUNK_CCTV_3", "MPTV_CCTV1"),
		new Cctv.Point(new Vector3(948.0815f, -3238.6194f, -97.0305f), new Vector3(-14.6354f, 0f, 45.9784f), "BUNK_CCTV_4", "MPTV_CCTV1"),
		new Cctv.Point(new Vector3(853.6488f, -3246.57f, -94.0656f), new Vector3(-14.8117f, 0f, 51.552f), "BUNK_CCTV_5", "MPTV_CCTV1"),
		new Cctv.Point(new Vector3(896.8334f, -3166.6987f, -95.6694f), new Vector3(-20.6148f, 0f, 170.5047f), "BUNK_CCTV_6", "MPTV_CCTV1"),
		new Cctv.Point(new Vector3(868.5811f, -3227.4724f, -95.2059f), new Vector3(-13.2581f, 0f, -11.0253f), "BUNK_CCTV_7", "MPTV_CCTV1")
	};

	private static readonly Vector3[] ExteriorCamPos = new Vector3[11]
	{
		new Vector3(525.4482f, 3017.8984f, 50.7942f),
		new Vector3(869.1528f, 3098.1272f, 53.4888f),
		new Vector3(18.832f, 2894.5935f, 68.1748f),
		new Vector3(1567.793f, 2198.8367f, 89.294f),
		new Vector3(2091.049f, 3290.186f, 56.172f),
		new Vector3(2501.718f, 3205.5344f, 60.0577f),
		new Vector3(1778.6304f, 4722.606f, 50.4819f),
		new Vector3(-725.9142f, 5959.9624f, 32.9627f),
		new Vector3(-348.1686f, 4333.478f, 69.2909f),
		new Vector3(-3000.8818f, 3351.3923f, 22.1161f),
		new Vector3(-3126.784f, 1327.5712f, 30.415f)
	};

	private static readonly float[] ExteriorCamRot = new float[11]
	{
		108.5488f, 164.5715f, -19.9631f, -8.5119f, -34.2396f, 168.1174f, -119.717f, 116.3382f, 67.2697f, 113.1823f,
		44.9398f
	};

	private static readonly float[] ExteriorCamPitch = new float[11]
	{
		-13.3451f, -7.7394f, -13.5967f, -16.7729f, -10.861f, -11.8937f, -18.7885f, -16.6971f, -17.2101f, -14.6195f,
		-11.6873f
	};

	private readonly Cctv cctv = new Cctv();

	private readonly ShootingRange range;

	private int laptopRt = -1;

	private static readonly string[] FirstVisitHelp = new string[3] { "GR_ASSIGN_RES", "GR_ASSIGN_RES2", "BUNKER_HELP_2" };

	private int helpStep = -1;

	private int helpAt;

	private int shelfAt;

	private readonly List<Vehicle> carts = new List<Vehicle>();

	private readonly BunkerMachineCrew machineCrew = new BunkerMachineCrew();

	private bool machinesRunning;

	private bool machineCrewOn;

	private bool insideMoc;

	private bool mocFromExternal;

	private Vehicle mocWorkshopVehicle;

	private Vehicle mocCab;

	private Vehicle mocTrailer;

	private readonly GunrunSteal steal = new GunrunSteal();

	private readonly FmContentRun fmRun = new FmContentRun();

	internal static readonly string[] FmSupply = new string[6] { "Sum2_Hack_Plane_1", "Sum2_Hack_Plane_2", "Sum2_Hack_Plane_3", "Sum2_Ocean_Drop_1", "Sum2_Ocean_Drop_2", "Sum2_Ocean_Drop_3" };

	internal bool RemoteActive => remoteScreen && screen.Active;

	private static string GameText(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	internal bool ManagesVehicle(Vehicle v)
	{
		if (v == null)
		{
			return false;
		}
		Vehicle[] array = cars;
		foreach (Vehicle vehicle in array)
		{
			if (vehicle == v)
			{
				return true;
			}
		}
		return v == supplyCar || v == dune || v == mocCab || v == mocTrailer || carts.Contains(v) || fmRun.ManagesVehicle(v) || kit.Vehicles.Contains(v) || raidKit.Vehicles.Contains(v) || ammuKit.Vehicles.Contains(v);
	}

	internal static BunkerWorld Instance;

	internal BunkerWorld(ObjectPool pool)
	{
		Instance = this;
		mocWeapons = new MocWeaponWorkshop(pool);
		gunLocker = new GunLocker(pool);
		range = new ShootingRange(pool);

		screen.UpgradeBought = delegate
		{
			BusinessState businessState = (lastState != null) ? BunkerCore.Owned(lastState) : null;
			if (inside && businessState != null)
			{
				ApplySets(lastState, businessState);
				RefreshCrew(lastState, businessState, force: true);
			}
		};
	}

	internal bool OpenRemote(PlayerState state, Action save, Action closed)
	{
		BusinessState b = BunkerCore.Owned(state);
		if (b == null || inside || screen.Active)
		{
			return false;
		}
		screen.Open(state, b, save, (bool ls) => StartSale(state, b, ls, save), () => StartSteal(state, b, save), closed);
		remoteScreen = screen.Active;
		return remoteScreen;
	}

	internal void Tick(PlayerState state, bool menuOpen, Action save)
	{
		BusinessState b = BunkerCore.Owned(state);
		UpdateBlip(b);
		BusinessKit.OtherBlips(state, "bunker", BunkerCatalog.Sites.Length, (int i) => BunkerCatalog.Sites[i].Entrance, b, (int)BlipSprite.Bunker, "Бункер");
		Operate(state, b, save);
		TickExternalMoc(state, b, save);
		TickJob(state, save);
		TickRaid(state, b, save);
		TickAmmu(state, b, save);
		BigMessage.Tick();
		McCalls.Tick();
		if (remoteScreen)
		{
			if (screen.Active)
			{
				screen.Tick();
				return;
			}
			remoteScreen = false;
		}
		Ped character = Game.Player.Character;
		if (insideMoc)
		{
			TickMoc(state, menuOpen, character, save);
			return;
		}
		if (character != null && character.Exists() && !inside && MocCore.Deployed(state) && mocTrailer != null && mocTrailer.Exists() && !menuOpen && character.Position.DistanceTo(mocTrailer.GetOffsetPosition(new Vector3(0f, -6f, 0f))) < 4f)
		{
			Vehicle currentVehicle = character.CurrentVehicle;
			if (currentVehicle != null && currentVehicle.Exists() && currentVehicle != mocCab && currentVehicle != mocTrailer && MocCore.HasVehicleWorkshop(state) && MocCore.WorkshopCompatible(currentVehicle.Model.Hash))
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Въехать в мастерскую MOC");
				if (Game.IsControlJustPressed(Control.Context))
				{
					EnterMocWorkshop(state, character, currentVehicle, save);
					return;
				}
			}
			else if (currentVehicle != null && currentVehicle.Exists() && currentVehicle != mocCab && currentVehicle != mocTrailer && MocCore.HasVehicleStorage(state))
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Сохранить машину в MOC");
				if (Game.IsControlJustPressed(Control.Context))
				{
					StoreMocVehicleAndEnter(state, character, currentVehicle, save);
					return;
				}
			}
			else if (!character.IsInVehicle())
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Войти в Мобильный командный центр");
				if (Game.IsControlJustPressed(Control.Context))
				{
					EnterMoc(state, character, fromExternal: true);
					return;
				}
			}
		}
		if (character == null || !character.Exists() || b == null || b.Location < 0 || b.Location >= BunkerCatalog.Sites.Length)
		{
			if (inside)
			{
				Leave(animate: false);
			}
			return;
		}
		BunkerCatalog.Site site = BunkerCatalog.Sites[b.Location];

		if (!inside && ReloadResume.Check("bunker", BunkerCatalog.Probe) && interior.Load("gr_grdlc_interior_placement_interior_1_grdlc_int_02_milo_", BunkerCatalog.Probe))
		{
			lastState = state;
			renoSig = RenoSig(state, b);
			EnterTail(state, b);
			ReloadResume.Log("bunker", b.Location + " (" + b.Id + ")");
		}
		if (inside)
		{
			if (character.IsDead || character.Position.DistanceTo(BunkerCatalog.Probe) > 90f)
			{
				Leave(animate: false);
				return;
			}
				if (seat.Placed)
			{
				RemoveOriginalChair();
			}

			if (!menuOpen && !screen.Active && !TextInput.Active && renoSig != null && renoSig != RenoSig(state, b))
			{
				GssiLog.Write("bunker: renovation while inside - reload");
				BusinessKit.ReloadInPlace("bunker", character, site.Entrance, delegate
				{
					ApplySets(state, b);
					RefreshCrew(state, b, force: true);
					return 0;
				});
				return;
			}
			DrawLaptopScreen();
			if (screen.Active)
			{
				screen.Tick();
			}
			else if (cctv.Active)
			{
				cctv.Tick();
			}
			else
			{
				if (range.Tick(state, b, character, save))
				{
					return;
				}
				if (cctv.Prompt(character, new Vector3(904.8114f, -3209.3364f, -98.18792f), new Vector3(906.5398f, -3208.5564f, -96.18792f), 1f))
				{
					cctv.Start(CamsFor(site.Entrance));
					return;
				}
				if (seat.Seated)
				{
					seat.StandUp(character);
				}
				BusinessHud.Draw("БУНКЕР", new BusinessHud.Row("Товар", (float)b.Stock / 100f, 242, 179, 76), new BusinessHud.Row("Исследование", (float)BunkerCore.ResearchPercent(state, b) / 100f, 93, 182, 229), new BusinessHud.Row("Сырьё", (float)b.Supplies / 100f, 114, 204, 114), new BusinessHud.Row("Продажа", -1f, 0, 0, 0, "$" + BunkerCore.SalePrice(b, losSantos: false).ToString("N0")));
				RefreshCrew(state, b);
				storage.Update(b.Stock, b.Supplies * 100 / 100);
				TickFirstVisitHelp(state);
				staff.Tick();
				if (!machinesRunning && machineCrewOn)
				{
					machineCrew.Clear();
					machineCrewOn = false;
				}
				BunkerMachineCrew.InInterior = machinesRunning;
				if (machinesRunning)
				{
					machineCrew.Tick();
					machineCrewOn = true;
				}
				if (mocCab != null && mocCab.Exists() && character.IsInVehicle(mocCab))
				{
					GssiHint.Frame("~INPUT_COVER~ Вывести MOC из бункера");
					if (Game.IsControlJustPressed(Control.Cover))
					{
						DeployMoc(state, b, character, save);
					}
				}
				else
				{
					if (TickCarInside(state, b, character))
					{
						return;
					}
					if (TickDuneInside(state, b, character))
					{
						return;
					}
					if (TickVehicleWorkshop(state, b, character, menuOpen))
					{
						return;
					}
					if (MocCore.Owned(state) && MocHere(state, b) && !MocCore.Deployed(state) && Door(character, menuOpen, new Vector3(835.9142f, -3234.53f, -99.5f), "~INPUT_CONTEXT~ Войти в Мобильный командный центр"))
					{
						EnterMoc(state, character, fromExternal: false);
						return;
					}
					if (Door(character, menuOpen, BunkerCatalog.InteriorDoor, "~INPUT_CONTEXT~ Выйти из бункера"))
					{
						bool left = true;
						if (!ExteriorData2.BunkerOut(character, b.Location, site.Entrance)) left = MoveOut(character, site.Entrance, IslandBiz.ExitHeading("bunker", b.Location)); else nextDoor = Game.GameTime + 800;
						if (left)
						{
							Leave();
						}
						else
						{
							Notification.PostTicker("~r~Не удалось выйти, попробуйте ещё раз.", isImportant: true);
						}
						return;
					}
					if (gunLocker.Visible)
					{
						Game.DisableControlThisFrame(Control.Attack);
						return;
					}
					if (((uint)b.Decor & 4u) != 0 && Game.GameTime - shelfAt > 1000)
					{
						shelfAt = Game.GameTime;
						shelf.Update(GunLocker.Shelf(state, character));
					}
					else if ((b.Decor & 4) == 0)
					{
						shelf.Remove();
					}
					if (((uint)b.Decor & 4u) != 0 && !character.IsRunning && Door(character, menuOpen, GunLockerSpot, "~INPUT_CONTEXT~ " + LockerText()))
					{
						character.Task.AchieveHeading(292.4494f);
						gunLocker.Open(state, save);
					}
					else
					{
						if (!Door(character, menuOpen, BunkerCatalog.DeskMarker, "~INPUT_CONTEXT~ Сесть за компьютер"))
						{
							return;
						}
						try
						{
							if (!seat.Sit(character))
							{
								GssiLog.Write("bunker: seat unavailable, opening standing");
							}
							screen.Open(state, b, save, (bool ls) => StartSale(state, b, ls, save), () => StartSteal(state, b, save), delegate
							{
								seat.StandUp(Game.Player.Character);
							});
						}
						catch (Exception ex)
						{
							screen.Close(animate: false);
							seat.StandUp(character);
							GssiLog.Write("bunker computer open: " + ex.Message);
							Notification.PostTicker("~r~Не удалось открыть компьютер бункера.", isImportant: true);
						}
					}
				}
			}
		}
		else if (Outside() && TickCarGate(state, b, character, menuOpen))
		{
		}
		else if (Outside() && character.Position.DistanceTo(site.Entrance) < 3f && character.IsInVehicle())
		{
			GssiHint.Frame("Выйдите из машины, чтобы войти в бункер.");
		}
		else if (Door(character, menuOpen, site.Entrance, "~INPUT_CONTEXT~ Войти в бункер"))
		{
			Enter(state, b, character);
		}
	}

	private void DrawLaptopScreen()
	{
		Function.Call(Hash.REQUEST_STREAMED_TEXTURE_DICT, "Prop_Screen_GR_Disruption", false);
		if (!Function.Call<bool>(Hash.HAS_STREAMED_TEXTURE_DICT_LOADED, "Prop_Screen_GR_Disruption"))
		{
			return;
		}
		if (laptopRt < 0)
		{
			if (!Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_REGISTERED, "gr_bunker_laptop_01a"))
			{
				Function.Call(Hash.REGISTER_NAMED_RENDERTARGET, "gr_bunker_laptop_01a", false);
			}
			if (!Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_LINKED, Game.GenerateHash("gr_prop_gr_laptop_01a")))
			{
				Function.Call(Hash.LINK_NAMED_RENDERTARGET, Game.GenerateHash("gr_prop_gr_laptop_01a"));
			}
			laptopRt = Function.Call<int>(Hash.GET_NAMED_RENDERTARGET_RENDER_ID, "gr_bunker_laptop_01a");
		}
		Function.Call(Hash.SET_TEXT_RENDER_ID, laptopRt);
		Function.Call(Hash.SET_SCRIPT_GFX_ALIGN, 73, 73);
		Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 4);
		Function.Call(Hash.SET_SCRIPT_GFX_DRAW_BEHIND_PAUSEMENU, true);
		Function.Call(Hash.DRAW_SPRITE_NAMED_RENDERTARGET, "Prop_Screen_GR_Disruption", "Prop_Screen_GR_Disruption", 0.5f, 0.5f, 1f, 1f, 0f, 255, 255, 255, 255, 0);
		Function.Call(Hash.RESET_SCRIPT_GFX_ALIGN);
		Function.Call(Hash.SET_TEXT_RENDER_ID, Function.Call<int>(Hash.GET_DEFAULT_SCRIPT_RENDERTARGET_RENDER_ID));
	}

	private void ReleaseLaptopScreen()
	{
		if (Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_REGISTERED, "gr_bunker_laptop_01a"))
		{
			Function.Call(Hash.RELEASE_NAMED_RENDERTARGET, "gr_bunker_laptop_01a");
		}
		laptopRt = -1;
	}

	private Cctv.Point[] CamsFor(Vector3 door)
	{
		int num = 0;
		for (int i = 1; i < ExteriorCamPos.Length; i++)
		{
			if (ExteriorCamPos[i].DistanceTo(door) < ExteriorCamPos[num].DistanceTo(door))
			{
				num = i;
			}
		}
		Cctv.Point[] array = new Cctv.Point[BunkerCams.Length + 1];
		Array.Copy(BunkerCams, array, BunkerCams.Length);
		ref Cctv.Point reference = ref array[BunkerCams.Length];
		reference = new Cctv.Point(ExteriorCamPos[num], new Vector3(ExteriorCamPitch[num], 0f, ExteriorCamRot[num]), "BUNK_CCTV_8", "MPTV_CCTV1");
		return array;
	}

	private void TickFirstVisitHelp(PlayerState state)
	{
		if (helpStep < 0)
		{
			if (state.Data.ContainsKey("bunker.help.seen"))
			{
				return;
			}
			state.Data["bunker.help.seen"] = "1";
			helpStep = 0;
			helpAt = Game.GameTime + 3000;
		}
		if (helpStep < FirstVisitHelp.Length && Game.GameTime >= helpAt)
		{
			Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, FirstVisitHelp[helpStep]);
			Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, true, 9000);
			helpStep++;
			helpAt = Game.GameTime + 9500;
		}
	}

	private static string LockerText()
	{
		string localizedString = Game.GetLocalizedString("OF_VAULT_MENU");
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? "Настроить набор оружия" : localizedString.Replace("~INPUT_CONTEXT~", "").Trim();
	}

	private bool Door(Ped me, bool menuOpen, Vector3 at, string text)
	{
		if (menuOpen || me.IsDead || me.IsInVehicle() || Game.GameTime < nextDoor || me.Position.DistanceTo(at) > 2.5f)
		{
			return false;
		}
		GssiHint.Frame(text);
		return Game.IsControlJustPressed(Control.Context);
	}

	private bool MoveOut(Ped me, Vector3 to, float heading = -1f)
	{
		bool ok = false;
		try
		{
			ok = me.Exists() && !me.IsDead && BusinessKit.MoveSafe(me, to, heading);
		}
		finally
		{
			nextDoor = Game.GameTime + 800;
		}
		return ok;
	}

	private void Move(Ped me, Vector3 to)
	{
		GTA.UI.Screen.FadeOut(350);
		Script.Wait(400);
		try
		{
			if (me.Exists() && !me.IsDead)
			{
				SafeMove.Exit(me, to);
			}
		}
		finally
		{
			GTA.UI.Screen.FadeIn(500);
		}
		nextDoor = Game.GameTime + 800;
	}

	private void Enter(PlayerState state, BusinessState b, Ped me)
	{
		if (!interior.Load("gr_grdlc_interior_placement_interior_1_grdlc_int_02_milo_", BunkerCatalog.Probe))
		{
			Notification.PostTicker("~r~Интерьер бункера не загрузился.", isImportant: true);
			return;
		}
		lastState = state;
		ApplySets(state, b);

		if (!BusinessKit.MoveSafe(me, BunkerCatalog.InteriorDoor))
		{
			interior.Dispose();
			Notification.PostTicker("~r~Интерьер бункера не загрузился.", isImportant: true);
			return;
		}
		EnterTail(state, b);
	}

	private void EnterTail(PlayerState state, BusinessState b)
	{
		nextDoor = Game.GameTime + 800;
		inside = true;
		BusinessKit.Use(b);
		InteriorMapFix.Resume(BunkerCatalog.Sites[b.Location].Entrance);
		GssiLog.Write("bunker: enter " + b.Location + " (" + b.Id + ")");
		seat.Place(BunkerCatalog.ChairPos, 135f);
		ClearCrew();
		RefreshCrew(state, b, force: true);
		SpawnCarts();
		SpawnMocBay(state);
		CreateInsideBlips(state, b);
	}

	private static readonly Vector3 LaptopBlipPos = new Vector3(908.9161f, -3207.9f, -97.245f);
	private static readonly Vector3 RangeBlipPos = new Vector3(895.9441f, -3172.45f, -98.1236f);
	internal static readonly Vector3 VehicleWorkshopPos = new Vector3(834.0781f, -3243.958f, -98.699f);
	private readonly List<Blip> insideBlips = new List<Blip>();
	private Vector3 mapEntrance;

	private Vector3 MapPos(Vector3 p)
	{
		return new Vector3(mapEntrance.X + (p.X - BunkerCatalog.InteriorDoor.X), mapEntrance.Y + (p.Y - BunkerCatalog.InteriorDoor.Y), mapEntrance.Z);
	}

	private void InsideBlip(Vector3 at, int sprite, string name)
	{
		Blip blip = BlipReg.Make(MapPos(at));
		blip.Sprite = (BlipSprite)sprite;
		blip.Name = name;
		blip.Scale = 1f;
		Function.Call(Hash.SET_BLIP_DISPLAY, blip.Handle, 4);
		insideBlips.Add(blip);
	}

	private void CreateInsideBlips(PlayerState state, BusinessState b)
	{
		DeleteInsideBlips();
		if (b == null || b.Location < 0 || b.Location >= BunkerCatalog.Sites.Length)
		{
			return;
		}
		mapEntrance = BunkerCatalog.Sites[b.Location].Entrance;
		InsideBlip(LaptopBlipPos, 521, GameText("OR_PC_BLIP", "Ноутбук"));
		if ((b.Decor & 3) != 0)
		{
			InsideBlip(RangeBlipPos, 119, GameText("BLIP_119", "Тир"));
		}
		InsideBlip(VehicleWorkshopPos, 566, GameText("BLIP_566", "Мастерская транспорта бункера"));
		GssiLog.Write("bunker: inside blips " + insideBlips.Count + " (laptop, " + (((b.Decor & 3) != 0) ? "range, " : "") + "vehicle workshop), moc owned " + MocCore.Owned(state));
	}

	private void DeleteInsideBlips()
	{
		foreach (Blip blip in insideBlips)
		{
			if (blip != null && blip.Exists())
			{
				blip.Delete();
			}
		}
		insideBlips.Clear();
	}

	private bool TickVehicleWorkshop(PlayerState state, BusinessState b, Ped me, bool menuOpen)
	{
		if (menuOpen || me.Position.DistanceTo(VehicleWorkshopPos) > 3.5f)
		{
			return false;
		}
		if (!MocCore.Owned(state))
		{
			GssiHint.Frame("Мастерская транспорта бункера: купите Мобильный командный центр (сайт Warstock) — здесь его можно улучшать.");
			return false;
		}

		GssiHint.Frame("Мастерская транспорта бункера: модули и цвет MOC — на сайте Warstock.");
		return false;
	}

	private PlayerState lastState;

	private void SpawnCarts()
	{
		DeleteCarts();
		DeleteMocBay();
		mocInterior.Dispose();
		insideMoc = false;
		mocFromExternal = false;
		if (mocWorkshopVehicle != null && mocWorkshopVehicle.Exists())
		{
			mocWorkshopVehicle.Delete();
		}
		mocWorkshopVehicle = null;

		int level = (lastState != null) ? (BunkerCore.Owned(lastState)?.GarageLevel ?? 0) : 0;
		if (level <= 0)
		{
			GssiLog.Write("bunker: no transportation option, no caddies");
			return;
		}
		string name = (level >= 2) ? "caddy3" : "caddy2";
		Model model = new Model(name);
		if (!model.IsInCdImage || !model.Request(3000))
		{
			GssiLog.Write("bunker: " + name + " model unavailable");
			return;
		}
		float[] array = new float[4] { 877f, 874f, 871f, 868f };
		for (int i = 0; i < array.Length; i++)
		{
			Vehicle vehicle = World.CreateVehicle(model, new Vector3(array[i], -3247.7f, -98.893f), 30f);
			if (!(vehicle == null) && vehicle.Exists())
			{
				vehicle.IsPersistent = true;
				vehicle.CanBeVisiblyDamaged = false;
				vehicle.IsInvincible = true;
				Function.Call(Hash.SET_VEHICLE_COLOURS, vehicle, 113, 113);
				Function.Call(Hash.SET_VEHICLE_EXTRA_COLOURS, vehicle, 113, 113);
				Function.Call(Hash.SET_VEHICLE_DIRT_LEVEL, vehicle, 0.1f + (float)rng.NextDouble() * 4.8f);
				Function.Call(Hash.SET_VEHICLE_RADIO_ENABLED, vehicle, false);
				if (level < 2)
				{
					Function.Call(Hash.SET_VEHICLE_EXTRA, vehicle, 2, true);
				}
				else
				{
					bool[] array2 = i switch
					{
						0 => new bool[3] { true, false, true },
						1 => new bool[3] { true, true, true },
						2 => new bool[3] { true, true, false },
						_ => new bool[3] { false, true, true },
					};
					for (int j = 0; j < 3; j++)
					{
						Function.Call(Hash.SET_VEHICLE_EXTRA, vehicle, j + 1, array2[j]);
					}
				}
				carts.Add(vehicle);
			}
		}
		model.MarkAsNoLongerNeeded();
		GssiLog.Write("bunker carts " + carts.Count);
	}

	private void EnterMoc(PlayerState state, Ped me, bool fromExternal)
	{
		if (!mocInterior.Load(state))
		{
			Notification.PostTicker("~r~Интерьер MOC не загрузился.", isImportant: true);
			return;
		}
		mocFromExternal = fromExternal;
		if (fromExternal)
		{
			DeleteMocBay();
		}
		insideMoc = true;
		Move(me, mocInterior.Arrival(state));
		GssiLog.Write(fromExternal ? "moc: entered from external trailer" : "moc: entered from bunker");
	}

	private void TickMoc(PlayerState state, bool menuOpen, Ped me, Action save)
	{
		if (me == null || !me.Exists())
		{
			mocInterior.Dispose();
			insideMoc = false;
			mocFromExternal = false;
		}
		else
		{
			if (mocWeapons.Visible)
			{
				return;
			}
			mocInterior.TickDoors(me);
			if (mocInterior.Command.Tick(state, me, menuOpen, () => EnsureTurretTrailer(state), DeleteMocBay))
			{
				return;
			}
			Vector3 vector = mocInterior.Arrival(state);
			if (mocWorkshopVehicle != null && mocWorkshopVehicle.Exists())
			{
				if (VehicleWorkshop.Visible)
				{
					return;
				}
				if (me.IsInVehicle(mocWorkshopVehicle))
				{
					GssiHint.Frame("~INPUT_CONTEXT~ Модифицировать машину  ~INPUT_COVER~ Выехать из MOC");
					if (Game.IsControlJustPressed(Control.Context))
					{

						PlayerState st = state;
						Action sv = save;
						VehicleWorkshop.Open(mocWorkshopVehicle, "Мастерская MOC", delegate(Vehicle car)
						{
							try
							{
								MocCore.SaveWorkshopVehicle(st, VehicleSnapshot.Capture(car), sv);
							}
							catch (Exception ex)
							{
								GssiLog.Write("moc workshop save: " + ex.Message);
								return false;
							}
							return true;
						});
					}
					if (Game.IsControlJustPressed(Control.Cover))
					{
						ExitMocWorkshop(state, me, save);
					}
				}
				return;
			}
			if (!menuOpen && MocCore.HasWeaponWorkshop(state) && !me.IsInVehicle())
			{
				Vector3 position = ((MocCore.Bay2(state) == 4) ? new Vector3(1101.537f, -3002.34f, -40f) : new Vector3(1102.228f, -2999.026f, -40f));
				if (me.Position.DistanceTo(position) < 2f)
				{
					GssiHint.Frame("~INPUT_CONTEXT~ Использовать оружейную мастерскую Mk II");
					if (Game.IsControlJustPressed(Control.Context))
					{
						mocWeapons.Open(state, save);
					}
					return;
				}
			}
			if (me.IsDead || (me.Position.DistanceTo(vector) > 80f && me.Position.DistanceTo(MocInterior.FrontExit) > 80f))
			{
				ExitMoc(state, me, move: false);
			}
			else if (!menuOpen && MocCore.HasVehicleStorage(state) && MocCore.StoredVehicle(state) != null && me.Position.DistanceTo(MocInterior.FrontExit) < 2.5f)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Вывести сохранённую машину");
				if (Game.IsControlJustPressed(Control.Context))
				{
					RetrieveMocVehicle(state, me, save);
				}
			}
			else if (Door(me, menuOpen, vector, "~INPUT_CONTEXT~ Выйти из MOC") || Door(me, menuOpen, MocInterior.FrontExit, "~INPUT_CONTEXT~ Выйти из MOC"))
			{
				ExitMoc(state, me, move: true);
			}
		}
	}

	private void EnterMocWorkshop(PlayerState state, Ped me, Vehicle vehicle, Action save)
	{
		if (!mocInterior.Load(state))
		{
			Notification.PostTicker("~r~Интерьер MOC не загрузился.", isImportant: true);
			return;
		}
		VehicleSnapshot vehicleSnapshot = VehicleSnapshot.Capture(vehicle);
		try
		{
			MocCore.SaveWorkshopVehicle(state, vehicleSnapshot, save);
		}
		catch (Exception ex)
		{
			mocInterior.Dispose();
			Notification.PostTicker("~r~Машина не вошла в MOC:~s~ " + ex.Message, isImportant: true);
			return;
		}
		me.Task.LeaveVehicle(vehicle, LeaveVehicleFlags.WarpOut);
		vehicle.Delete();
		DeleteMocBay();
		mocWorkshopVehicle = vehicleSnapshot.Spawn(MocInterior.VehicleBay, 0f);
		if (mocWorkshopVehicle == null)
		{
			mocInterior.Dispose();
			SpawnExternalMoc(state, force: true);
			Vehicle vehicle2 = vehicleSnapshot.Spawn((mocTrailer != null && mocTrailer.Exists()) ? mocTrailer.GetOffsetPosition(new Vector3(0f, -10f, 0f)) : MocCore.Position(state), MocCore.Heading(state));
			if (vehicle2 != null)
			{
				vehicle2.IsPersistent = true;
				me.SetIntoVehicle(vehicle2, VehicleSeat.Driver);
				try
				{
					MocCore.ClearWorkshopVehicle(state, save);
				}
				catch
				{
				}
			}
			Notification.PostTicker("~r~Машина не смогла въехать в мастерскую MOC.", isImportant: true);
		}
		else
		{
			mocWorkshopVehicle.IsPersistent = true;
			insideMoc = true;
			mocFromExternal = true;
			me.SetIntoVehicle(mocWorkshopVehicle, VehicleSeat.Driver);
			GssiLog.Write("moc: workshop vehicle entered model=" + vehicleSnapshot.ModelHash);
		}
	}

	private void ExitMocWorkshop(PlayerState state, Ped me, Action save)
	{
		VehicleSnapshot vehicleSnapshot = VehicleSnapshot.Capture(mocWorkshopVehicle);
		try
		{
			MocCore.SaveWorkshopVehicle(state, vehicleSnapshot, save);
		}
		catch (Exception ex)
		{
			Notification.PostTicker("~r~Изменения машины не сохранены:~s~ " + ex.Message, isImportant: true);
			return;
		}
		me.Task.LeaveVehicle(mocWorkshopVehicle, LeaveVehicleFlags.WarpOut);
		mocWorkshopVehicle.Delete();
		mocWorkshopVehicle = null;
		insideMoc = false;
		mocFromExternal = false;
		mocInterior.Dispose();
		SpawnExternalMoc(state, force: true);
		Vector3 pos = ((mocTrailer != null && mocTrailer.Exists()) ? mocTrailer.GetOffsetPosition(new Vector3(0f, -10f, 0f)) : MocCore.Position(state));
		Vehicle vehicle = vehicleSnapshot.Spawn(pos, MocCore.Heading(state));
		if (vehicle != null)
		{
			vehicle.IsPersistent = true;
			me.SetIntoVehicle(vehicle, VehicleSeat.Driver);
			try
			{
				MocCore.ClearWorkshopVehicle(state, save);
			}
			catch (Exception ex)
			{
				GssiLog.Write("moc: workshop transit clear failed " + ex.Message);
			}
		}
		else
		{
			Notification.PostTicker("~r~Не удалось вывести машину из MOC.", isImportant: true);
		}
		GssiLog.Write("moc: workshop vehicle exited");
	}

	private void StoreMocVehicleAndEnter(PlayerState state, Ped me, Vehicle vehicle, Action save)
	{
		if (MocCore.StoredVehicle(state) != null)
		{
			Notification.PostTicker("~r~В MOC уже хранится машина.", isImportant: true);
			return;
		}
		if (!mocInterior.Load(state))
		{
			Notification.PostTicker("~r~Интерьер MOC не загрузился.", isImportant: true);
			return;
		}
		try
		{
			MocCore.StoreVehicle(state, VehicleSnapshot.Capture(vehicle), save);
		}
		catch (Exception ex)
		{
			mocInterior.Dispose();
			Notification.PostTicker("~r~Машина не сохранена:~s~ " + ex.Message, isImportant: true);
			return;
		}
		me.Task.LeaveVehicle(vehicle, LeaveVehicleFlags.WarpOut);
		vehicle.Delete();
		mocFromExternal = true;
		DeleteMocBay();
		insideMoc = true;
		Move(me, mocInterior.Arrival(state));
		GssiLog.Write("moc: personal vehicle stored");
	}

	private void RetrieveMocVehicle(PlayerState state, Ped me, Action save)
	{
		VehicleSnapshot vehicleSnapshot;
		try
		{
			vehicleSnapshot = MocCore.RemoveStoredVehicle(state, save);
		}
		catch (Exception ex)
		{
			Notification.PostTicker("~r~Не удалось выдать машину:~s~ " + ex.Message, isImportant: true);
			return;
		}
		if (vehicleSnapshot == null)
		{
			return;
		}
		bool flag = mocFromExternal;
		insideMoc = false;
		mocFromExternal = false;
		mocInterior.Dispose();
		Vector3 pos;
		float heading;
		if (flag)
		{
			SpawnExternalMoc(state, force: true);
			pos = ((mocTrailer != null && mocTrailer.Exists()) ? mocTrailer.GetOffsetPosition(new Vector3(0f, -10f, 0f)) : MocCore.Position(state));
			heading = MocCore.Heading(state);
		}
		else
		{
			pos = new Vector3(830.5f, -3231.5f, -99.1f);
			heading = -120f;
		}
		Vehicle vehicle = vehicleSnapshot.Spawn(pos, heading);
		if (vehicle == null)
		{
			try
			{
				MocCore.StoreVehicle(state, vehicleSnapshot, save);
			}
			catch
			{
			}
			Notification.PostTicker("~r~Модель сохранённой машины недоступна; машина осталась в MOC.", isImportant: true);
			if (!flag)
			{
				Move(me, new Vector3(835.9142f, -3234.53f, -99.5f));
			}
		}
		else
		{
			vehicle.IsPersistent = true;
			me.SetIntoVehicle(vehicle, VehicleSeat.Driver);
			GssiLog.Write("moc: personal vehicle retrieved");
		}
	}

	private void ExitMoc(PlayerState state, Ped me, bool move)
	{
		mocWeapons.Close();
		bool flag = mocFromExternal;
		insideMoc = false;
		mocFromExternal = false;
		mocInterior.Dispose();
		if (flag)
		{
			SpawnExternalMoc(state, force: true);
			if (move && me != null && me.Exists() && !me.IsDead)
			{
				Vector3 to = ((mocTrailer != null && mocTrailer.Exists()) ? mocTrailer.GetOffsetPosition(new Vector3(0f, -7f, 0f)) : MocCore.Position(state));
				Move(me, to);
			}
			GssiLog.Write("moc: returned to external trailer");
		}
		else
		{
			if (move && me != null && me.Exists() && !me.IsDead)
			{
				Move(me, new Vector3(835.9142f, -3234.53f, -99.5f));
			}
			GssiLog.Write("moc: returned to bunker");
		}
	}

	private void SpawnMocBay(PlayerState state)
	{
		DeleteMocBay();
		if (!MocCore.Owned(state) || MocCore.Deployed(state))
		{
			return;
		}

		BusinessState here = BunkerCore.Owned(state);
		if (!MocHere(state, here))
		{
			GssiLog.Write("moc: stored in another bunker, bay here is empty");
			return;
		}
		Model model = new Model(MocCore.Hauler(state) ? "hauler2" : "phantom3");
		Model model2 = new Model("trailerlarge");
		if (!model.IsInCdImage || !model.Request(5000) || !model2.IsInCdImage || !model2.Request(5000))
		{
			GssiLog.Write("moc: bunker vehicle models unavailable");
			model.MarkAsNoLongerNeeded();
			model2.MarkAsNoLongerNeeded();
			return;
		}
		mocCab = World.CreateVehicle(model, new Vector3(850.214f, -3243.01f, -99.69f), -120f);
		MissionCar.Mark(mocCab);
		mocTrailer = World.CreateVehicle(model2, new Vector3(843.214f, -3237.8f, -97.69f), -120f);
		MissionCar.Mark(mocTrailer);
		model.MarkAsNoLongerNeeded();
		model2.MarkAsNoLongerNeeded();
		if (mocCab == null || !mocCab.Exists() || mocTrailer == null || !mocTrailer.Exists())
		{
			GssiLog.Write("moc: failed to create bunker cab or trailer");
			DeleteMocBay();
			return;
		}
		mocCab.IsPersistent = true;
		mocTrailer.IsPersistent = true;
		mocCab.CanBeVisiblyDamaged = false;
		mocTrailer.CanBeVisiblyDamaged = false;
		RefreshMocTurrets(state);
		Function.Call(Hash.SET_VEHICLE_MOD_KIT, mocCab, 0);
		Function.Call(Hash.SET_VEHICLE_MOD_KIT, mocTrailer, 0);
		Function.Call(Hash.ATTACH_VEHICLE_TO_TRAILER, mocCab, mocTrailer, 10f);
		GssiLog.Write("moc: parked in bunker cab=" + (MocCore.Hauler(state) ? "hauler2" : "phantom3") + " bays=" + MocCore.Bay1(state) + "/" + MocCore.Bay2(state) + "/" + MocCore.Bay3(state));
	}

	private Vehicle EnsureTurretTrailer(PlayerState state)
	{
		if (!MocCore.Deployed(state))
		{
			return null;
		}
		if (mocTrailer == null || !mocTrailer.Exists())
		{
			SpawnExternalMoc(state, force: true);
		}
		RefreshMocTurrets(state);
		return mocTrailer;
	}

	internal void RefreshMocTurrets(PlayerState state)
	{
		if (!(mocTrailer == null) && mocTrailer.Exists())
		{
			int num = MocCore.TrailerRoofMod(state);
			Function.Call(Hash.SET_VEHICLE_MOD_KIT, mocTrailer, 0);
			if (num < 0)
			{
				Function.Call(Hash.REMOVE_VEHICLE_MOD, mocTrailer, 10);
			}
			else
			{
				Function.Call(Hash.SET_VEHICLE_MOD, mocTrailer, 10, num, false);
			}
		}
	}

	private void DeleteMocBay()
	{
		Ped character = Game.Player.Character;
		if (mocCab != null && mocCab.Exists())
		{
			if (character != null && character.Exists() && character.IsInVehicle(mocCab))
			{
				character.Task.LeaveVehicle(mocCab, LeaveVehicleFlags.WarpOut);
			}
			mocCab.Delete();
		}
		if (mocTrailer != null && mocTrailer.Exists())
		{
			mocTrailer.Delete();
		}
		mocCab = null;
		mocTrailer = null;
	}

	private void DeployMoc(PlayerState state, BusinessState bunker, Ped me, Action save)
	{
		if (bunker != null && bunker.Location >= 0 && bunker.Location < BunkerCatalog.Sites.Length)
		{
			BunkerCatalog.Site site = BunkerCatalog.Sites[bunker.Location];
			try
			{
				MocCore.SetDeployment(state, deployed: true, site.CarSpawn, site.CarHeading, save);
			}
			catch (Exception ex)
			{
				Notification.PostTicker("~r~Не удалось вывести MOC:~s~ " + ex.Message, isImportant: true);
				return;
			}
			GTA.UI.Screen.FadeOut(350);
			Script.Wait(400);
			if (me.IsInVehicle(mocCab))
			{
				me.Task.LeaveVehicle(mocCab, LeaveVehicleFlags.WarpOut);
			}
			Leave(animate: false);
			SpawnExternalMoc(state, force: true);
			if (mocCab != null && mocCab.Exists())
			{
				me.SetIntoVehicle(mocCab, VehicleSeat.Driver);
			}
			else
			{
				me.Position = site.CarSpawn;
			}
			GTA.UI.Screen.FadeIn(500);
			GssiLog.Write("moc: deployed from bunker");
		}
	}

	private void TickExternalMoc(PlayerState state, BusinessState bunker, Action save)
	{
		if (!MocCore.Owned(state) || !MocCore.Deployed(state) || inside || insideMoc)
		{
			return;
		}
		Ped character = Game.Player.Character;
		Vector3 position = MocCore.Position(state);
		if ((mocCab == null || !mocCab.Exists()) && character != null && character.Exists() && character.Position.DistanceTo(position) < 450f)
		{
			SpawnExternalMoc(state, force: false);
		}
		if (mocCab == null || !mocCab.Exists())
		{
			return;
		}
		VehicleSnapshot vehicleSnapshot = MocCore.WorkshopVehicle(state);
		if (vehicleSnapshot == null)
		{
			workshopRecoveryAttempted = false;
		}
		else if (!workshopRecoveryAttempted && mocTrailer != null && mocTrailer.Exists())
		{
			workshopRecoveryAttempted = true;
			Vector3 offsetPosition = mocTrailer.GetOffsetPosition(new Vector3(0f, -10f, 0f));
			Vehicle vehicle = vehicleSnapshot.Spawn(offsetPosition, mocCab.Heading);
			if (vehicle != null)
			{
				vehicle.IsPersistent = true;
				try
				{
					MocCore.ClearWorkshopVehicle(state, save);
				}
				catch (Exception ex)
				{
					GssiLog.Write("moc: recovered workshop vehicle, state clear failed " + ex.Message);
				}
				Notification.PostTicker("~g~MOC:~s~ машина из незавершённой мастерской восстановлена.", isImportant: true);
				GssiLog.Write("moc: recovered stranded workshop vehicle model=" + vehicleSnapshot.ModelHash);
			}
			else
			{
				GssiLog.Write("moc: stranded workshop vehicle recovery failed model=" + vehicleSnapshot.ModelHash);
			}
		}
		if (mocCab.IsDead || (mocTrailer != null && mocTrailer.Exists() && mocTrailer.IsDead))
		{
			DeleteMocBay();
			MocCore.SetDeployment(state, deployed: false, Vector3.Zero, 0f, save);
			Notification.PostTicker("~r~MOC уничтожен.~s~ Он возвращён в бункер.", isImportant: true);
		}
		else if (Game.GameTime >= nextMocSave && mocCab.Position.DistanceTo(position) > 2f)
		{
			nextMocSave = Game.GameTime + 15000;
			MocCore.SetDeployment(state, deployed: true, mocCab.Position, mocCab.Heading, save);
		}
	}

	private void SpawnExternalMoc(PlayerState state, bool force)
	{
		Vector3 vector = MocCore.Position(state);
		if (!force && (Game.Player.Character == null || Game.Player.Character.Position.DistanceTo(vector) > 450f))
		{
			return;
		}
		DeleteMocBay();
		Model model = new Model(MocCore.Hauler(state) ? "hauler2" : "phantom3");
		Model model2 = new Model("trailerlarge");
		if (model.IsInCdImage && model.Request(5000) && model2.IsInCdImage && model2.Request(5000))
		{
			float heading = MocCore.Heading(state);
			mocCab = World.CreateVehicle(model, vector, heading);
			MissionCar.Mark(mocCab);
			Vector3 position = ((mocCab != null && mocCab.Exists()) ? mocCab.GetOffsetPosition(new Vector3(0f, 10f, 0f)) : vector);
			mocTrailer = World.CreateVehicle(model2, position, heading);
			MissionCar.Mark(mocTrailer);
			model.MarkAsNoLongerNeeded();
			model2.MarkAsNoLongerNeeded();
			if (mocCab == null || !mocCab.Exists() || mocTrailer == null || !mocTrailer.Exists())
			{
				DeleteMocBay();
				return;
			}
			mocCab.IsPersistent = true;
			mocTrailer.IsPersistent = true;
			Function.Call(Hash.ATTACH_VEHICLE_TO_TRAILER, mocCab, mocTrailer, 10f);
			RefreshMocTurrets(state);
			GssiLog.Write("moc: external pair spawned " + vector.X + "," + vector.Y + "," + vector.Z);
		}
	}

	internal void ReturnMoc(PlayerState state, Action save)
	{
		if (MocCore.Owned(state) && MocCore.Deployed(state))
		{
			MocCore.SetDeployment(state, deployed: false, Vector3.Zero, 0f, save);
			DeleteMocBay();
			if (inside)
			{
				SpawnMocBay(state);
			}
			Notification.PostTicker("MOC возвращён в бункер.", isImportant: true);
			GssiLog.Write("moc: returned to bunker storage");
		}
	}

	private void DeleteCarts()
	{
		Ped character = Game.Player.Character;
		foreach (Vehicle cart in carts)
		{
			if (!(cart == null) && cart.Exists())
			{
				if (character != null && character.Exists() && character.IsInVehicle(cart))
				{
					character.Task.LeaveVehicle(cart, LeaveVehicleFlags.WarpOut);
				}
				cart.Delete();
			}
		}
		carts.Clear();
	}

	private string renoSig;

	private static string RenoSig(PlayerState state, BusinessState b)
	{
		return BusinessKit.Sig(b);
	}

	internal static bool MocHere(PlayerState s, BusinessState b)
	{
		if (s == null || b == null)
		{
			return false;
		}
		if (s.Data.TryGetValue("moc.bunker", out var id) && !string.IsNullOrEmpty(id) && s.Businesses.TryGetValue(id, out var c) && c.Owned)
		{
			return id == b.Id;
		}
		BusinessState first = null;
		foreach (BusinessState v in BusinessKit.All(s, "bunker", BunkerCatalog.Sites.Length))
		{
			if (first == null || string.CompareOrdinal(v.Id, first.Id) < 0)
			{
				first = v;
			}
		}
		if (first == null)
		{
			return false;
		}
		s.Data["moc.bunker"] = first.Id;
		return first.Id == b.Id;
	}

	private static bool Outside()
	{
		BusinessKit.Release("bunker");
		return true;
	}

	private void Leave(bool animate = true)
	{
		renoSig = null;
		ParkBunkerCarOutside();
		gunLocker.Close();
		shelf.Remove();
		storage.Remove();
		cctv.Stop();
		range.Stop();
		ReleaseLaptopScreen();
		if (!ammuRunning)
		{
			DeleteDune();
		}
		DeleteInsideBlips();
		DeleteCarts();
		machineCrew.Clear();
		machineCrewOn = false;
		machinesRunning = false;
		screen.Close(animate);
		seat.Remove();
		ClearCrew();
		interior.Dispose();
		inside = false;
	}

	private void RemoveOriginalChair()
	{
		Prop prop = Function.Call<Prop>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, 908.6f, -3207.25f, -97.59f, 2.5f, 1840382115, false, false, false);
		if (prop != null && prop.Exists())
		{
			prop.Delete();
		}
	}

	private void ApplySets(PlayerState state, BusinessState b)
	{
		int id = interior.InteriorId;
		if (id != 0)
		{
			Action<string, bool> action = delegate(string n, bool on)
			{
				Function.Call(on ? Hash.ACTIVATE_INTERIOR_ENTITY_SET : Hash.DEACTIVATE_INTERIOR_ENTITY_SET, id, n);
			};
			for (int i = 0; i < 3; i++)
			{
				action(BunkerCatalog.StyleSets[i], i == Math.Max(0, Math.Min(2, b.InteriorStyle)));
			}
			action("standard_bunker_set", b.EquipmentLevel == 0);
			action("upgrade_bunker_set", b.EquipmentLevel > 0);
			action("standard_security_set", b.SecurityLevel == 0);
			action("security_upgrade", b.SecurityLevel > 0);
			action("Office_Upgrade_set", b.PersonalQuarters);
			action("Office_blocker_set", !b.PersonalQuarters);
			action("gun_locker_upgrade", (b.Decor & 4) != 0);
			bool flag = (b.Decor & 3) != 0;
			action("gun_range_lights", flag);
			action("gun_wall_blocker", !flag);
			action("gun_range_blocker_set", !flag);

			action("Gun_schematic_set", BunkerCore.Assignment(state, b) != 0);

			int num = Math.Max(0, Math.Min(2, b.InteriorStyle)) | ((b.EquipmentLevel > 0) ? 4 : 0) | ((b.SecurityLevel > 0) ? 8 : 0) | (b.PersonalQuarters ? 16 : 0) | ((b.Decor & 7) << 5) | ((BunkerCore.Assignment(state, b) != 0) ? 256 : 0);
			if (num != appliedSets || id != appliedInterior)
			{
				BusinessKit.RefreshIfLoaded(id, "bunker");
				GssiLog.Write("bunker: entity sets applied, style " + b.InteriorStyle + " equipment " + b.EquipmentLevel + " security " + b.SecurityLevel + " quarters " + b.PersonalQuarters + " decor " + b.Decor + " refresh");
				appliedSets = num;
				appliedInterior = id;
			}
			renoSig = RenoSig(state, b);
		}
	}

	private static int appliedSets = -1;

	private static int appliedInterior;

	private void RefreshCrew(PlayerState state, BusinessState b, bool force = false)
	{
		int num = BunkerCore.Assignment(state, b);
		NpcLife.BunkerPlan bunkerPlan = NpcLife.PlanBunker(b.Active, num, b.Staff > 0, b.Supplies >= BunkerCore.SupplyPerUnit(b), b.Stock < 100, BunkerCore.AllUnlocked(state));
		int num2 = bunkerPlan.Signature | (int)(((b.EquipmentLevel > 0) ? 1u : 0u) << 24) | (int)(((b.SecurityLevel > 0) ? 1u : 0u) << 25) | (int)(((b.Staff > 0) ? 1u : 0u) << 26) | ((num & 3) << 27);
		if (!force && num2 == crewSignature && staff.Healthy)
		{
			return;
		}
		ClearCrew();
		crewSignature = num2;
		machinesRunning = bunkerPlan.Manufacturing > 0;
		BunkerMachineCrew.EquipmentUnlocked = ((b.EquipmentLevel > 0) ? 1 : 0);
		int num3 = 0;
		if (bunkerPlan.Research > 0)
		{
			num3 = ((b.Staff > 0) ? 4 : 2);
			if (num == 1)
			{
				num3 *= 2;
			}
			if (num == 0)
			{
				num3 = 0;
			}
		}
		staff.Build(num3, b.EquipmentLevel > 0, machinesRunning, b.Active ? bunkerPlan.Idle : 0, b.SecurityLevel > 0);
		GssiLog.Write("bunker crew manufacturing=" + bunkerPlan.Manufacturing + " research=" + num3 + " idle=" + bunkerPlan.Idle);
	}

	private void ClearCrew()
	{
		staff.Clear();
		crewSignature = -1;
	}

	private void Operate(PlayerState state, BusinessState b, Action save)
	{
		int gameTime = Game.GameTime;
		if (lastTick < 0 || gameTime < lastTick)
		{
			lastTick = gameTime;
			return;
		}
		int num = gameTime - lastTick;
		if (num < 1000)
		{
			return;
		}
		lastTick = gameTime;

		foreach (BusinessState one in BusinessKit.All(state, "bunker", BunkerCatalog.Sites.Length))
		{
			OperateOne(state, one, num, save, b != null && one.Id == b.Id);
		}
	}

	private void OperateOne(PlayerState state, BusinessState b, int num, Action save, bool current)
	{
		try
		{
			if (McSupplies.Advance(state, b, num, save))
			{
				Notification.PostTicker("Сырьё доставлено в бункер.", isImportant: true);
			}
			int finishedProject;
			int num2 = BunkerCore.Advance(state, b, num * MansionCore.BoostFactor(state, b, DateTime.UtcNow), rng, out finishedProject);
			ProductionLog.Note("бункер", b, 100, b.Staff);
			if (num2 > 0)
			{
				Bump(state, "units", num2);
			}
			if (finishedProject >= 0)
			{
				Notification.PostTicker("~g~Disruption Logistics~s~: исследование завершено — " + BunkerCatalog.Research[finishedProject], isImportant: true);
				save();
			}
			if (current && BunkerCore.TickAmmu(state, num))
			{
				save();
				McMissionKit.Lester("Агент 14", "Контракт Ammu-Nation: лишние детали оружия загружены в Duneloader в бункере.");
			}
			if (current && !MansionCore.NegatesRaids(state, b) && BunkerCore.TickRaidTimer(state, b, num))
			{
				save();
				McMissionKit.Lester("Агент 14", "Merryweather идёт на твой бункер! Защити его, 30 минут.");
				McCalls.QueueCall("AGENT14", "GNRCAUD", 2, McCalls.BunkerRaidRoot(rng.Next(3)), 3000);
			}
			checkpointMs += num;
			if (num2 > 0 || checkpointMs >= 30000)
			{
				checkpointMs = 0;
				save();
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("bunker tick failed: " + ex.Message);
		}
	}

	private static void Bump(PlayerState s, string key, long add)
	{
		long result = 0L;
		if (s.Data.TryGetValue("bunker.stat." + key, out var value))
		{
			long.TryParse(value, out result);
		}
		s.Data["bunker.stat." + key] = (result + add).ToString();
	}

	private static readonly string[] SaleTrucks = new string[3] { "insurgent2", "insurgent3", "phantom2" };

	private bool StartSale(PlayerState state, BusinessState b, bool losSantos, Action save)
	{
		if (b == null || b.Stock <= 0 || BunkerCore.RaidActive(state, null))
		{
			return false;
		}
		string where = losSantos ? "Лос-Сантос" : "округ Блэйн";
		long pay = (long)(BunkerCore.SalePrice(b, losSantos) * WarehouseHeat.Market(state, "bunker", "bunker"));
		GssiLog.Write("bunker sale: choice shown (" + where + ")");
		PhoneBusiness.Choose("Бункер", "Продажа оружия · " + where,
			"Продать самому", "Миссия продажи, как в онлайне. До $" + pay.ToString("N0") + ".", () => StartSaleMission(state, b, losSantos, save) ? null : "Сейчас нельзя начать продажу",
			"Отправить сотрудников (конвой)", "Ваши рабочие везут товар с охраной спереди и сзади. +$" + pay.ToString("N0") + " по прибытии.", () => StartSaleConvoy(state, b, losSantos, save) ? null : "Конвой не выехал");
		return true;
	}

	internal string PhoneSale(PlayerState state, bool self, bool losSantos, Action save)
	{
		BusinessState b = BunkerCore.Owned(state);
		if (b == null) return "Нет бункера";
		if (b.Stock <= 0) return "Нет оружия для продажи";
		if (BunkerCore.RaidActive(state, null)) return "Идёт налёт на бункер";
		return (self ? StartSaleMission(state, b, losSantos, save) : StartSaleConvoy(state, b, losSantos, save)) ? null : "Сейчас нельзя начать продажу";
	}

	internal string PhoneSteal(PlayerState state, Action save)
	{
		BusinessState b = BunkerCore.Owned(state);
		if (b == null) return "Нет бункера";
		if (b.Supplies >= 100) return "Сырьё сейчас не нужно";
		if (BunkerCore.RaidActive(state, null)) return "Идёт налёт на бункер";
		return StartSteal(state, b, save) ? null : "Сейчас нельзя начать задание";
	}

	internal string PhoneCallMoc(PlayerState state, Action save)
	{
		if (!MocCore.Owned(state)) return "Нет MOC";
		if (inside || insideMoc) return "Сначала выйдите из бункера";
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists() || me.IsDead) return "Сейчас нельзя";
		Vector3 at = World.GetNextPositionOnStreet(me.Position + me.ForwardVector * 40f);
		DeleteMocBay();
		MocCore.SetDeployment(state, deployed: true, at, me.Heading, save);
		GssiLog.Write("moc: phone call to " + at.X + "," + at.Y + "," + at.Z);
		return null;
	}

	internal string PhoneReturnMoc(PlayerState state, Action save)
	{
		if (!MocCore.Owned(state)) return "Нет MOC";
		if (!MocCore.Deployed(state)) return "MOC уже в бункере";
		ReturnMoc(state, save);
		return null;
	}

	private bool StartSaleConvoy(PlayerState state, BusinessState b, bool losSantos, Action save)
	{
		if (b == null || b.Stock <= 0 || BunkerCore.RaidActive(state, null) || NpcDelivery.Instance == null || b.Location < 0 || b.Location >= BunkerCatalog.Sites.Length)
		{
			GssiLog.Write("bunker sale: not started (stock " + (b?.Stock ?? 0) + ", raid " + BunkerCore.RaidActive(state, null) + ")");
			return false;
		}
		int units = Math.Min(100, b.Stock);
		long pay = (long)(BunkerCore.SalePrice(b, losSantos) * WarehouseHeat.Market(state, "bunker", "bunker"));
		string truck = SaleTrucks[rng.Next(SaleTrucks.Length)];
		string err = NpcDelivery.Instance.Start(state, "bunker", "оружие из бункера (" + units + "%, " + (losSantos ? "Лос-Сантос" : "округ Блэйн") + ")", BunkerCatalog.Sites[b.Location].Entrance, pay, truck);
		if (err != null)
		{
			Notification.PostTicker("~r~Продажа:~s~ " + err, isImportant: true);
			GssiLog.Write("bunker sale: courier refused - " + err);
			return false;
		}
		b.Stock -= units;
		save();
		GssiLog.Write("bunker sale: courier convoy " + truck + " units " + units + " pay $" + pay + " (" + (losSantos ? "Los Santos" : "Blaine County") + ")");
		McMissionKit.Lester("Агент 14", "Товар погружен. Твои люди везут его с охраной — деньги придут по прибытии.");
		return true;
	}

	private bool StartSaleMission(PlayerState state, BusinessState b, bool losSantos, Action save)
	{

		if (IslandBiz.IsIsland(b))
		{
			IslandBiz.Say("с острова товар везут морем — отправляю рабочих (прибудут через пару минут)");
			return StartSaleConvoy(state, b, losSantos, save);
		}
		int variant = rng.Next(6);
		if (!BunkerCore.TryStartSale(state, b, losSantos, variant, rng.Next(1, 1000000), save))
		{
			return false;
		}
		GssiLog.Write("bunker: sale job started, variant " + variant + ", " + (losSantos ? "Los Santos" : "Blaine County"));
		McCalls.QueueCall("AGENT14", "GNRCAUD", 2, McCalls.BunkerSaleRoot(variant, rng.Next(3)), 1500);
		return true;
	}

	private bool StartSteal(PlayerState state, BusinessState b, Action save)
	{

		if (IslandBiz.IsIsland(b))
		{
			string seaErr = LaptopExtras.DoFetch(state, b, save);
			if (seaErr != null) { IslandBiz.Say(seaErr); return false; }
			IslandBiz.Say("рабочие плывут за сырьём на материк");
			return true;
		}
		List<int> list = GunrunSteal.AllCodes();
		int num = list[rng.Next(list.Count)];
		HashSet<int> hashSet = new HashSet<int>();
		foreach (int item in list)
		{
			hashSet.Add(GunrunSteal.VariantOf(item));
		}
		List<int> list2 = new List<int>();
		for (int i = 0; i < FmSupply.Length; i++)
		{
			if (FmContentRun.Has(FmSupply[i]))
			{
				list2.Add(i);
			}
		}
		if (list2.Count > 0 && rng.Next(hashSet.Count + 2) >= hashSet.Count)
		{
			int variant = 100000 + list2[rng.Next(list2.Count)];
			GssiLog.Write("bunker: steal supplies job (fm_content) variant " + variant);
			return BunkerCore.TryStartSteal(state, b, variant, rng.Next(1, 1000000), save);
		}
		if (!BunkerCore.TryStartSteal(state, b, num, rng.Next(1, 1000000), save))
		{
			return false;
		}
		GssiLog.Write("bunker: steal supplies job started, code " + num);
		McCalls.QueueCall("AGENT14", "GNRCAUD", 2, GunrunSteal.CallRoot(GunrunSteal.VariantOf(num), GunrunSteal.LocOf(num), rng.Next(6)), 1500);
		return true;
	}

	private string SaleModel()
	{
		return job.Variant switch
		{
			0 => "phantom2",
			2 => "dune3",
			3 => "marshall",
			1 => "insurgent2",
			_ => "insurgent3",
		};
	}

	private bool SetupJob()
	{
		BunkerCatalog.Site site = BunkerCatalog.Sites[job.Location];
		if (job.Kind == 0)
		{
			cars = new Vehicle[job.Vehicles];
			drops = new Vector3[job.Vehicles];
			Random random = new Random(job.Seed);
			Vector3[] array = GunrunDrops.For(job.Variant, job.LosSantos);
			int num = 0;
			for (int i = 0; i < job.Vehicles; i++)
			{
				ref Vector3 reference = ref drops[i];
				reference = array[random.Next(array.Length)];
				if (!job.Resolved(i))
				{
					Vector3 at = McMissionKit.Street(site.CarSpawn + new Vector3((float)i * 6f, 0f, 0f));
					Vehicle vehicle = kit.Car(SaleModel(), at, site.CarHeading, persistent: true);
					if (!(vehicle == null))
					{
						kit.Vehicles.Remove(vehicle);
						Blip blip = vehicle.AddBlip();
						blip.Color = BlipColor.Blue;
						blip.Name = "Товар бункера";
						cars[i] = vehicle;
						num++;
					}
				}
			}
			if (num == 0 && !job.AllResolved)
			{
				return false;
			}
			McMissionKit.Lester("Агент 14", "Товар погружен (" + job.Vehicles + " машин(ы)). Время: " + job.RemainingMs / 60000 + " мин.");
			nextWave = Game.GameTime + 60000;
			return true;
		}
		if (job.Variant >= 100000)
		{
			if (job.Stage == 1)
			{
				steal.RouteHome(site.CarSpawn);
				return true;
			}
			int num2 = job.Variant - 100000;
			object obj = ((num2 < FmSupply.Length) ? FmContentRun.Load(FmSupply[num2]) : null);
			string text = ((num2 < 3) ? "Сырьё в грузе самолёта. Заберите его." : "Сырьё сброшено в море у берега. Заберите его.");
			if (obj == null || !fmRun.Setup(obj, "Сырьё", text, "~INPUT_CONTEXT~ Забрать сырьё"))
			{
				return false;
			}
			McMissionKit.Lester("Агент 14", text);
			return true;
		}
		if (job.Variant >= 100)
		{
			return steal.Setup(job.Variant, job.Stage == 1) && SteaHome(site);
		}
		Random random2 = new Random(job.Seed);
		target = BunkerCatalog.SupplyPoints[random2.Next(BunkerCatalog.SupplyPoints.Length)];
		target = ((job.Variant == 0) ? McMissionKit.Street(target) : McMissionKit.Foot(target));
		if (job.Stage == 0)
		{
			targetBlip = BlipReg.Make(target);
			targetBlip.Color = BlipColor.Green;
			targetBlip.ShowRoute = true;
			targetBlip.Name = "Сырьё";
			McMissionKit.Lester("Агент 14", (job.Variant == 0) ? "Merryweather везут груз. Угони машину и пригони к бункеру." : "Охрана Merryweather у груза. Забери ящик и привези в бункер.");
		}
		else
		{
			RouteHome(site);
		}
		return true;
	}

	private void RouteHome(BunkerCatalog.Site site)
	{
		if (dropBlip != null && dropBlip.Exists())
		{
			dropBlip.Delete();
		}
		dropBlip = BlipReg.Make(site.CarSpawn);
		dropBlip.Color = BlipColor.Yellow;
		dropBlip.ShowRoute = true;
		dropBlip.Name = "Бункер";
		nextWave = Game.GameTime + 45000;
	}

	private void TickJob(PlayerState state, Action save)
	{
		int gameTime = Game.GameTime;
		if (job == null)
		{
			job = BunkerCore.ReadJob(state);
			if (job == null)
			{
				return;
			}
			jobTick = gameTime;
			waves = 0;
			targetSpawned = false;
			if (!SetupJob())
			{
				EndJob(state, success: false, canceled: true, save, null);
				return;
			}
		}
		int num = gameTime - jobTick;
		if (num >= 1000)
		{
			jobTick = gameTime;
			job.RemainingMs = Math.Max(0, job.RemainingMs - num);
			BunkerCore.Update(state, job);
		}
		int num2 = job.RemainingMs / 1000;
		GTA.UI.Screen.ShowSubtitle(((job.Kind == 0) ? "Продажа" : "Сырьё") + ": " + num2 / 60 + ":" + (num2 % 60).ToString("00"), 1100);
		if (job.RemainingMs == 0)
		{
			EndJob(state, success: false, canceled: false, save, "время вышло");
			return;
		}
		Ped character = Game.Player.Character;
		BunkerCatalog.Site site = BunkerCatalog.Sites[job.Location];
		if (job.Kind == 0)
		{
			for (int i = 0; i < cars.Length; i++)
			{
				if (!job.Resolved(i) && cars[i] != null && (!cars[i].Exists() || cars[i].IsDead))
				{
					BunkerCore.Lose(state, job, i, save);
					Notification.PostTicker("~r~Машина с товаром уничтожена.", isImportant: true);
					Release(i);
				}
			}
			if (job.AllResolved)
			{
				EndJob(state, success: true, canceled: false, save, null);
				return;
			}
			int num3 = -1;
			for (int i = 0; i < cars.Length; i++)
			{
				if (cars[i] != null && character.IsInVehicle(cars[i]) && cars[i].Driver == character)
				{
					num3 = i;
				}
			}
			if (num3 < 0)
			{
				if (dropBlip != null && dropBlip.Exists())
				{
					dropBlip.Delete();
				}
				dropFor = -1;
				return;
			}
			Vector3 vector = drops[num3];
			if (dropFor != num3 || dropBlip == null || !dropBlip.Exists())
			{
				if (dropBlip != null && dropBlip.Exists())
				{
					dropBlip.Delete();
				}
				dropBlip = BlipReg.Make(vector);
				dropBlip.Color = BlipColor.Yellow;
				dropBlip.ShowRoute = true;
				dropBlip.Name = "Покупатель";
				dropFor = num3;
			}
			string text = null;
			string text2 = null;
			WeaponHash weapon = WeaponHash.MicroSMG;
			int num4 = 2;
			switch (job.Variant)
			{
			case 4:
				text = "mesa3";
				text2 = "s_m_y_blackops_02";
				weapon = WeaponHash.CombatMG;
				break;
			case 1:
				text = "kuruma";
				text2 = "g_m_y_korlieut_01";
				break;
			case 3:
				text = "buzzard";
				text2 = "mp_g_m_pros_01";
				weapon = WeaponHash.CombatMG;
				num4 = 3;
				break;
			case 5:
				text = "daemon";
				text2 = "g_m_y_lost_01";
				break;
			case 2:
				text = ((waves % 2 == 0) ? "dubsta2" : "daemon");
				text2 = "g_m_y_lost_01";
				weapon = WeaponHash.CombatMG;
				break;
			}
			if (text != null && waves < 3 && gameTime >= nextWave)
			{
				kit.ChaserWave(character.Position, text, 2, (text == "daemon") ? 1 : num4, new string[1] { text2 }, weapon);
				waves++;
				nextWave = gameTime + 90000;
			}
			float num5 = cars[num3].Position.DistanceTo(vector);
			if (num5 < 50f)
			{
				World.DrawMarker(MarkerType.Cylinder, vector - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(5f, 5f, 1.2f), Color.FromArgb(110, 240, 200, 80));
			}
			if (num5 < 7f && cars[num3].Speed < 2f)
			{
				Notification.PostTicker("~g~Товар доставлен~s~ ($" + BunkerCore.Deliver(state, job, num3, save).ToString("N0") + ", выплата в конце)", isImportant: true);
				character.Task.LeaveVehicle(cars[num3], closeDoor: false);
				Release(num3);
				if (dropBlip != null && dropBlip.Exists())
				{
					dropBlip.Delete();
				}
				dropFor = -1;
			}
			return;
		}
		if (job.Variant >= 100000)
		{
			if (job.Stage == 0)
			{
				int num6 = fmRun.Tick(character);
				if (num6 < 0)
				{
					EndJob(state, success: false, canceled: false, save, fmRun.FailText);
				}
				else if (num6 > 0)
				{
					job.Stage = 1;
					BunkerCore.Update(state, job);
					try
					{
						save();
					}
					catch (Exception ex)
					{
						GssiLog.Write("bunker fm save: " + ex.Message);
					}
					steal.RouteHome(site.CarSpawn);
					Notification.PostTicker("Сырьё у вас. Везите в бункер.", isImportant: true);
				}
				return;
			}
			Vector3 vector2 = (character.IsInVehicle() ? character.CurrentVehicle.Position : character.Position);
			if (vector2.DistanceTo(site.CarSpawn) < 60f)
			{
				World.DrawMarker(MarkerType.Cylinder, site.CarSpawn - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(6f, 6f, 1.2f), Color.FromArgb(110, 240, 200, 80));
			}
			if (!(vector2.DistanceTo(site.CarSpawn) > 8f))
			{
				if (Game.Player.WantedLevel > 0)
				{
					GssiHint.Frame("Сначала оторвитесь от полиции.");
				}
				else
				{
					EndJob(state, success: true, canceled: false, save, null);
				}
			}
			return;
		}
		if (job.Variant >= 100)
		{
			string why;
			int num7 = steal.Tick(character, site.CarSpawn, delegate
			{
				job.Stage = 1;
				BunkerCore.Update(state, job);
				try
				{
					save();
				}
				catch (Exception ex2)
				{
					GssiLog.Write("bunker steal save: " + ex2.Message);
				}
			}, out why);
			if (num7 > 0)
			{
				EndJob(state, success: true, canceled: false, save, null);
			}
			else if (num7 < 0)
			{
				EndJob(state, success: false, canceled: false, save, why);
			}
			return;
		}
		if (job.Variant == 0 && (targetSpawned || job.Stage == 1) && (supplyCar == null || !supplyCar.Exists() || supplyCar.IsDead))
		{
			if (job.Stage == 1 && supplyCar == null)
			{
				supplyCar = kit.Car("mesa3", McMissionKit.Street(character.Position), character.Heading, persistent: true);
				if (supplyCar != null)
				{
					kit.Vehicles.Remove(supplyCar);
				}
			}
			if (supplyCar == null || !supplyCar.Exists() || supplyCar.IsDead)
			{
				EndJob(state, success: false, canceled: false, save, "машина с сырьём уничтожена");
				return;
			}
		}
		if (job.Stage == 0)
		{
			if (!targetSpawned && character.Position.DistanceTo(target) < 220f)
			{
				targetSpawned = true;
				if (targetBlip != null && targetBlip.Exists())
				{
					targetBlip.Delete();
				}
				if (job.Variant == 0)
				{
					supplyCar = kit.Car("mesa3", target, rng.Next(360), persistent: true);
					if (supplyCar != null)
					{
						kit.Vehicles.Remove(supplyCar);
						Blip blip = supplyCar.AddBlip();
						blip.Color = BlipColor.Blue;
						blip.Name = "Сырьё";
					}
					kit.Group(target, 8, Mercs, new WeaponHash[2]
					{
						WeaponHash.CarbineRifle,
						WeaponHash.SMG
					}, 12f);
				}
				else
				{
					kit.Group(target, 10, Mercs, new WeaponHash[2]
					{
						WeaponHash.Pistol,
						WeaponHash.SMG
					}, 14f);
					if (kit.Enemies.Count > 0)
					{
						carrier = kit.Enemies[rng.Next(kit.Enemies.Count)];
						if (carrier.AttachedBlip != null)
						{
							carrier.AttachedBlip.Color = BlipColor.Green;
						}
					}
				}
			}
			if (job.Variant == 0 && supplyCar != null && character.IsInVehicle(supplyCar))
			{
				Collected(state, site, save);
			}
			if (job.Variant != 1 || !targetSpawned)
			{
				return;
			}
			if (crate == null && carrier != null && carrier.Exists() && carrier.IsDead)
			{
				crate = kit.Item("gr_prop_gr_crates_weapon_mix_01a", carrier.Position + new Vector3(0f, 0f, 0.3f));
				if (crate != null)
				{
					crate.AddBlip().Color = BlipColor.Green;
				}
			}
			if (crate != null && crate.Exists() && !character.IsInVehicle() && character.Position.DistanceTo(crate.Position) < 2.2f)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Забрать сырьё");
				if (Game.IsControlJustPressed(Control.Context))
				{
					crate.Delete();
					crate = null;
					Collected(state, site, save);
				}
			}
		}
		else
		{
			if (waves < 3 && gameTime >= nextWave && character.Position.DistanceTo(site.CarSpawn) > 300f)
			{
				kit.ChaserWave(character.Position, "mesa3", 1, 2, Mercs, WeaponHash.SMG);
				waves++;
				nextWave = gameTime + 80000;
			}
			float num8 = ((job.Variant == 0 && supplyCar != null) ? supplyCar.Position : character.Position).DistanceTo(site.CarSpawn);
			if (num8 < 50f)
			{
				World.DrawMarker(MarkerType.Cylinder, site.CarSpawn - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(5f, 5f, 1.2f), Color.FromArgb(110, 240, 200, 80));
			}
			if (num8 < 8f)
			{
				EndJob(state, success: true, canceled: false, save, null);
			}
		}
	}

	private void Collected(PlayerState state, BunkerCatalog.Site site, Action save)
	{
		job.Stage = 1;
		BunkerCore.Update(state, job);
		try
		{
			save();
		}
		catch (Exception ex)
		{
			GssiLog.Write("bunker steal save: " + ex.Message);
		}
		RouteHome(site);
		Notification.PostTicker("Сырьё у вас. Везите в бункер.", isImportant: true);
	}

	private void Release(int i)
	{
		Vehicle vehicle = cars[i];
		cars[i] = null;
		if (!(vehicle == null) && vehicle.Exists())
		{
			if (vehicle.AttachedBlip != null && vehicle.AttachedBlip.Exists())
			{
				vehicle.AttachedBlip.Delete();
			}
			vehicle.IsPersistent = false;
			vehicle.MarkAsNoLongerNeeded();
		}
	}

	private void EndJob(PlayerState state, bool success, bool canceled, Action save, string why)
	{
		BunkerCore.Job job = this.job;
		state.Bank = Game.Player.Money;
		try
		{
			BunkerCore.Finish(state, job, success, canceled, save);
		}
		catch (Exception ex)
		{
			GssiLog.Write("bunker job finish failed: " + ex.Message);
			return;
		}
		Game.Player.Money = (int)Math.Min(2147483647L, Math.Max(0L, state.Bank));
		if (job.Kind == 0)
		{
			if (canceled)
			{
				Notification.PostTicker("~r~Транспорт не загрузился, товар остался в бункере.", isImportant: true);
			}
			else
			{
				Bump(state, "earned", job.Earned);
				Bump(state, job.LosSantos ? "triesLS" : "triesBC", 1L);
				if (job.Earned > 0)
				{
					Bump(state, "sales", 1L);
					Bump(state, job.LosSantos ? "salesLS" : "salesBC", 1L);
				}
				try
				{
					save();
				}
				catch
				{
				}
				Notification.PostTicker(((job.Earned > 0) ? "~g~" : "~r~") + "Продажа завершена~s~: $" + job.Earned.ToString("N0") + ((why != null) ? (" (" + why + ")") : ""), isImportant: true);
			}
		}
		else
		{
			Bump(state, "supTries", 1L);
			if (success)
			{
				Bump(state, "supDone", 1L);
			}
			try
			{
				save();
			}
			catch
			{
			}
			Notification.PostTicker(success ? ("~g~Сырьё доставлено~s~: +" + job.Units + "%") : ("~r~Добыча сырья провалена~s~" + ((why != null) ? (": " + why) : "")), isImportant: true);
		}
		GssiLog.Write("bunker job end kind " + job.Kind + " success " + success + " earned " + job.Earned);
		CleanupJob();
	}

	private bool SteaHome(BunkerCatalog.Site site)
	{
		if (job.Stage == 1)
		{
			steal.RouteHome(site.CarSpawn);
		}
		return true;
	}

	private void CleanupJob()
	{
		steal.Cleanup();
		fmRun.Cleanup();
		if (dropBlip != null && dropBlip.Exists())
		{
			dropBlip.Delete();
		}
		if (targetBlip != null && targetBlip.Exists())
		{
			targetBlip.Delete();
		}
		for (int i = 0; i < cars.Length; i++)
		{
			Release(i);
		}
		if (supplyCar != null && supplyCar.Exists())
		{
			if (supplyCar.AttachedBlip != null)
			{
				supplyCar.AttachedBlip.Delete();
			}
			supplyCar.IsPersistent = false;
			supplyCar.MarkAsNoLongerNeeded();
		}
		kit.Clear(deleteVehicles: true);
		cars = new Vehicle[0];
		drops = new Vector3[0];
		dropBlip = null;
		targetBlip = null;
		supplyCar = null;
		carrier = null;
		crate = null;
		job = null;
		dropFor = -1;
		waves = 0;
		targetSpawned = false;
	}

	private bool TickDuneInside(PlayerState state, BusinessState b, Ped me)
	{

		if (ammuRunning)
		{
			return false;
		}
		bool ready = BunkerCore.AmmuReady(state);
		if (dune == null || !dune.Exists())
		{
			dune = ammuKit.Car("dloader", DuneBay, 180f, persistent: true);
			if (dune == null)
			{
				return false;
			}
			ammuKit.Vehicles.Remove(dune);
			dune.PositionNoOffset = DuneBay;
			dune.Heading = 180f;
			dune.Mods.LicensePlate = "29KXR232";
			dune.Mods.PrimaryColor = VehicleColor.MatteLightGray;
			dune.Mods.SecondaryColor = VehicleColor.MetallicBlack;
			Function.Call(Hash.SET_VEHICLE_EXTRA, dune.Handle, 2, true);
			Function.Call(Hash.SET_VEHICLE_EXTRA, dune.Handle, 3, true);
			dune.LockStatus = VehicleLockStatus.CannotEnter;
			dune.IsInvincible = true;
			dune.IsPositionFrozen = true;
			duneLoaded = !ready;
			GssiLog.Write("bunker: duneloader parked (parts " + (ready ? "ready" : "not ready") + ")");
		}
		if (duneLoaded != ready)
		{
			duneLoaded = ready;
			if (duneBlip != null && duneBlip.Exists())
			{
				duneBlip.Delete();
			}
			duneBlip = BlipReg.Make(MapPos(DuneBay));
			duneBlip.Sprite = (BlipSprite)556;
			duneBlip.Name = GameText("BUNK_DL_BLIP", "Детали оружия");
			if (ready)
			{
				duneBlip.Color = BlipColor.Blue;
				duneBlip.Scale = 1f;
				duneBlip.IsFlashing = true;
				Function.Call(Hash.SET_BLIP_FLASH_TIMER, duneBlip.Handle, 5000);
				AttachDuneCrate();
				Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, "BUNK_DL_HELP2");
				Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, true, 8000);
			}
			else
			{
				duneBlip.Color = BlipColor.White;
				duneBlip.Scale = 0.8f;
				duneBlip.IsShortRange = true;
				DeleteDuneCrate();
			}
			GssiLog.Write("bunker: duneloader " + (ready ? "loaded with weapon parts" : "empty (contract not ready)"));
		}
		if (me.IsInVehicle() || me.Position.DistanceTo(dune.Position) > 5f)
		{
			return false;
		}
		if (!ready)
		{
			int min = Math.Max(1, BunkerCore.AmmuWait(state) / 60000);
			GssiHint.Frame("Лишних деталей оружия пока нет — будут через ~" + min + " мин.");
			return false;
		}
		Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, "BUNK_DL_START");
		Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, false, -1);
		if (!Game.IsControlJustPressed(Control.Context))
		{
			return false;
		}
		dune.IsPositionFrozen = false;
		dune.LockStatus = VehicleLockStatus.Unlocked;
		dune.IsInvincible = false;
		BunkerCatalog.Site site = BunkerCatalog.Sites[b.Location];
		GTA.UI.Screen.FadeOut(400);
		Script.Wait(450);
		try
		{
			dune.Position = SpawnSpots.Car(site.CarSpawn, out var heading);
			dune.Heading = heading;
			if (!me.IsInVehicle(dune))
			{
				me.SetIntoVehicle(dune, VehicleSeat.Driver);
			}
		}
		finally
		{
			GTA.UI.Screen.FadeIn(600);
		}
		seat.Remove();
		ClearCrew();
		screen.Close();
		interior.Dispose();
		inside = false;
		ammuRunning = true;
		ammuLeft = 900000;
		ammuTick = Game.GameTime;
		ammuWaves = 0;
		ammuGang = rng.Next(AmmuGangs.Length);
		ammuNextWave = Game.GameTime + 60000 + rng.Next(60000);
		ammuStore = AmmuStores[rng.Next(AmmuStores.Length)];
		if (duneBlip != null && duneBlip.Exists())
		{
			duneBlip.Delete();
		}
		ammuBlip = BlipReg.Make(ammuStore);
		ammuBlip.Color = BlipColor.Yellow;
		ammuBlip.ShowRoute = true;
		ammuBlip.Name = "Ammu-Nation";
		BigMessage.ShowMessage(GameText("AND_BM_S_TITLE", "КОНТРАКТ AMMU-NATION"), GameText("AND_BM_S_STRAP", "Доставьте детали оружия в Ammu-Nation"), 4000);
		Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, "AND_HT_START");
		Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, true, 7000);
		GssiLog.Write("ammu contract start to " + ammuStore);
		return true;
	}

	private void TickAmmu(PlayerState state, BusinessState b, Action save)
	{
		if (!ammuRunning)
		{
			return;
		}
		int gameTime = Game.GameTime;
		int num = gameTime - ammuTick;
		if (num >= 1000)
		{
			ammuTick = gameTime;
			ammuLeft = Math.Max(0, ammuLeft - num);
		}
		int num2 = ammuLeft / 1000;
		GTA.UI.Screen.ShowSubtitle(GameText("AND_OBJ_DEL", "Доставьте детали оружия в Ammu-Nation.") + " " + num2 / 60 + ":" + (num2 % 60).ToString("00"), 1100);
		if (dune == null || !dune.Exists() || dune.IsDead)
		{
			EndAmmu(state, delivered: false, save, "детали уничтожены");
			return;
		}
		if (ammuLeft == 0)
		{
			EndAmmu(state, delivered: false, save, "время вышло");
			return;
		}
		Ped character = Game.Player.Character;
		if (ammuWaves < 3 && gameTime >= ammuNextWave && dune.Position.DistanceTo(ammuStore) > 250f)
		{
			ammuKit.ChaserWave(dune.Position, AmmuGangs[ammuGang][0], 2, 2, new string[1] { AmmuGangs[ammuGang][1] }, WeaponHash.MicroSMG);
			ammuWaves++;
			ammuNextWave = gameTime + 70000;
		}
		float num3 = dune.Position.DistanceTo(ammuStore);
		if (num3 < 50f)
		{
			World.DrawMarker(MarkerType.Cylinder, ammuStore - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(5f, 5f, 1.2f), Color.FromArgb(110, 240, 200, 80));
		}
		if (num3 < 7f && dune.Speed < 2f)
		{
			EndAmmu(state, delivered: true, save, null);
		}
	}

	private void EndAmmu(PlayerState state, bool delivered, Action save, string why)
	{
		if (delivered)
		{
			state.Bank = Game.Player.Money;
			try
			{
				BunkerCore.AmmuDelivered(state, save);
			}
			catch (Exception ex)
			{
				GssiLog.Write("ammu pay failed: " + ex.Message);
				return;
			}
			Game.Player.Money = (int)Math.Min(2147483647L, Math.Max(0L, state.Bank));
			BigMessage.ShowMessage(GameText("AND_BM_P_TITLE", "КОНТРАКТ ВЫПОЛНЕН"), GameText("AND_BM_P_STRAP", "Детали оружия доставлены") + " — $" + 50000.ToString("N0"), 5000);
			Game.Player.Character.Task.LeaveVehicle(dune, closeDoor: false);
		}
		else
		{
			BigMessage.ShowMessage(GameText("AND_BM_F_TITLE", "МИССИЯ ОКОНЧЕНА"), GameText("AND_BM_F_STRAP", "Детали оружия не доставлены"), 5000);
		}
		GssiLog.Write("ammu contract end delivered " + delivered + ((why != null) ? (" " + why) : ""));
		ammuRunning = false;
		if (ammuBlip != null && ammuBlip.Exists())
		{
			ammuBlip.Delete();
		}
		ammuBlip = null;
		if (dune != null && dune.Exists())
		{
			if (dune.AttachedBlip != null)
			{
				dune.AttachedBlip.Delete();
			}
			dune.IsPersistent = false;
			dune.MarkAsNoLongerNeeded();
		}
		DeleteDuneCrate();
		duneLoaded = false;
		dune = null;
		ammuKit.Clear(deleteVehicles: true);
	}

	private void DeleteDune()
	{
		DeleteDuneCrate();
		duneLoaded = false;
		if (dune != null && dune.Exists())
		{
			dune.Delete();
		}
		if (duneBlip != null && duneBlip.Exists())
		{
			duneBlip.Delete();
		}
		dune = null;
		duneBlip = null;
	}

	private bool duneLoaded;

	private Prop duneCrate;

	private void AttachDuneCrate()
	{
		if (dune == null || !dune.Exists() || (duneCrate != null && duneCrate.Exists()))
		{
			return;
		}
		Model m = new Model("gr_prop_gr_rsply_crate04b");
		if (!m.IsInCdImage || !m.Request(3000))
		{
			GssiLog.Write("bunker: crate model unavailable");
			return;
		}
		duneCrate = World.CreateProp(m, DuneBay + new Vector3(0f, 0f, -2f), false, false);
		m.MarkAsNoLongerNeeded();
		if (duneCrate == null || !duneCrate.Exists())
		{
			return;
		}
		duneCrate.IsPersistent = true;
		duneCrate.IsInvincible = true;
		int bone = Function.Call<int>(Hash.GET_ENTITY_BONE_INDEX_BY_NAME, dune.Handle, "chassis_dummy");
		Function.Call(Hash.ATTACH_ENTITY_TO_ENTITY, duneCrate.Handle, dune.Handle, bone, 0f, -1.4f, 0.375f, 0f, 0f, 90f, true, false, true, false, 2, true, 0);
	}

	private void DeleteDuneCrate()
	{
		if (duneCrate != null && duneCrate.Exists())
		{
			duneCrate.Delete();
		}
		duneCrate = null;
	}

	private void TickRaid(PlayerState state, BusinessState b, Action save)
	{
		if (b == null || !BunkerCore.RaidActive(state, b.Id))
		{
			if (raidLoaded)
			{
				CleanupRaid();
			}
			return;
		}
		BunkerCatalog.Site site = BunkerCatalog.Sites[b.Location];
		int gameTime = Game.GameTime;
		if (!raidLoaded)
		{
			raidLoaded = true;
			raidSpawned = false;
			raidWave = 0;
			raidTick = gameTime;
			raidBlip = BlipReg.Make(site.Entrance);
			raidBlip.Color = BlipColor.Red;
			raidBlip.ShowRoute = true;
			raidBlip.Name = "Налёт на бункер";
		}
		int num = BunkerCore.RaidRemaining(state);
		int num2 = gameTime - raidTick;
		if (num2 >= 1000)
		{
			raidTick = gameTime;
			num = Math.Max(0, num - num2);
			BunkerCore.SetRaid(state, b.Id, num, BunkerCore.RaidStage(state));
		}
		int num3 = num / 1000;
		GTA.UI.Screen.ShowSubtitle("~r~Налёт на бункер~s~: " + num3 / 60 + ":" + (num3 % 60).ToString("00"), 1100);
		if (num == 0)
		{
			EndRaid(state, defended: false, save);
			return;
		}
		Ped character = Game.Player.Character;
		if (!raidSpawned)
		{
			if (!(character.Position.DistanceTo(site.Entrance) > 230f))
			{
				raidSpawned = true;
				raidKit.Group(site.Entrance, 12, Mercs, new WeaponHash[3]
				{
					WeaponHash.CarbineRifle,
					WeaponHash.SMG,
					WeaponHash.PumpShotgun
				}, 20f);
				Notification.PostTicker("Уничтожьте наёмников Merryweather у бункера.", isImportant: true);
			}
		}
		else if (raidKit.AliveEnemies() <= 0)
		{
			if (raidWave < 2)
			{
				raidWave++;
				raidKit.ChaserWave(site.Entrance, "mesa3", 2, 3, Mercs, WeaponHash.CarbineRifle);
				Notification.PostTicker("Подкрепление Merryweather: волна " + raidWave + "/2.", isImportant: true);
			}
			else
			{
				EndRaid(state, defended: true, save);
			}
		}
	}

	private void EndRaid(PlayerState state, bool defended, Action save)
	{
		try
		{
			BunkerCore.FinishRaid(state, defended, save);
		}
		catch (Exception ex)
		{
			GssiLog.Write("bunker raid finish: " + ex.Message);
			return;
		}
		McMissionKit.Lester(defended ? "Налёт отбит" : "Налёт провален", defended ? "Бункер работает как раньше." : "Товар и сырьё бункера уничтожены. Подумай об охране.");
		GssiLog.Write("bunker raid end defended " + defended);
		CleanupRaid();
	}

	private void CleanupRaid()
	{
		if (raidBlip != null && raidBlip.Exists())
		{
			raidBlip.Delete();
		}
		raidKit.Clear(deleteVehicles: false);
		raidBlip = null;
		raidLoaded = false;
		raidSpawned = false;
		raidWave = 0;
	}

	private void UpdateBlip(BusinessState b)
	{
		int num = b?.Location ?? (-1);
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
				blip = BlipReg.Make(BunkerCatalog.Sites[num].Entrance);
				OwnBlip.Style(blip);
				blip.Sprite = BlipSprite.Bunker;
				blip.IsShortRange = true;
				blip.Name = "Бункер";
			}
		}
	}

	internal string[] Summary(PlayerState state)
	{
		BusinessState businessState = BunkerCore.Owned(state);
		if (businessState == null)
		{
			return new string[0];
		}
		return new string[1] { "Бункер " + BunkerCatalog.Sites[businessState.Location].Name + ": товар " + businessState.Stock + "/100, сырьё " + businessState.Supplies + "%, исследования " + BunkerCore.UnlockedCount(state) + "/51" };
	}

	internal void Cleanup()
	{
		if (ammuRunning)
		{
			if (ammuBlip != null && ammuBlip.Exists())
			{
				ammuBlip.Delete();
			}
			ammuKit.Clear(deleteVehicles: true);
			ammuRunning = false;
		}
		Leave(animate: false);
		BusinessKit.Cleanup();
		DeleteDune();
		CleanupJob();
		CleanupRaid();
		if (blip != null && blip.Exists())
		{
			blip.Delete();
		}
		blip = null;
		blipLocation = -1;
	}
}
