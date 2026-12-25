using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

public sealed class OfficeWorld
{
	private const string ChairModel = "ex_prop_offchair_exec_02";

	private const string BossDict = "anim@amb@office@boss@male@";

	private const int RoleAssistant = 629;

	private const int RoleAssistantChair = 863;

	public const long OrgNameChangePrice = 50000L;

	internal static readonly Vector3[] Street = new Vector3[4]
	{
		new Vector3(-1380f, -501.789f, 32f),
		new Vector3(-116.292f, -606.989f, 35f),
		new Vector3(-1582.3f, -557.1933f, 33.5f),
		new Vector3(-62.03f, -793.789f, 43f)
	};

	private static readonly Vector3[] Inside = new Vector3[4]
	{
		new Vector3(-1384.56f, -478.158f, 71f),
		new Vector3(-139.7103f, -628.6006f, 167.82f),
		new Vector3(-1573.788f, -571.0647f, 107.5f),
		new Vector3(-73.9f, -819.158f, 242f)
	};

	private static readonly Vector3[] Centre = new Vector3[4]
	{
		new Vector3(-1392.667f, -480.4736f, 72.04217f),
		new Vector3(-141.2f, -620.91f, 168.82f),
		new Vector3(-1579.756f, -565.0661f, 108.523f),
		new Vector3(-75.85f, -826.99f, 243.386f)
	};

	private static readonly Vector3[] Desk = new Vector3[4]
	{
		new Vector3(-1372.233f, -464.029f, 71.05f),
		new Vector3(-125.77f, -642.02f, 167.9f),
		new Vector3(-1555.582f, -575.1f, 107.6f),
		new Vector3(-80.68f, -801.2f, 242.4f)
	};

	private static readonly Vector3[] PaChair = new Vector3[4]
	{
		new Vector3(-1379.6f, -477.4772f, 71f),
		new Vector3(-139.1f, -633.8f, 167.9f),
		new Vector3(-1570.7037f, -575.1425f, 107.6f),
		new Vector3(-72.4f, -814.6f, 242.4f)
	};

	private static readonly float[] PaHeading = new float[4] { -45f, -138f, -85f, 20f };

	private static readonly Vector3[] PaPos = new Vector3[4]
	{
		new Vector3(-1379.8f, -477.4772f, 71f),
		new Vector3(-139.1157f, -633.6f, 167.9f),
		new Vector3(-1570.8f, -574.95f, 107.5f),
		new Vector3(-72.4f, -814.6f, 242.5f)
	};

	private static readonly float[] PaRot = new float[4] { 103f, 10f, 38f, 180f };

	private static readonly float[] PaChairRot = new float[4] { -90f, 180f, 200f, 180f };

	private static readonly float[] CeoChairRot = new float[4] { -45f, -138f, -85f, 20f };

	private readonly BoardroomSeats boardroom = new BoardroomSeats();

	private readonly LoungeSeats lounge = new LoungeSeats();

	private readonly InteriorLife life = new InteriorLife();

	private static readonly Vector3[] LoungeBase = new Vector3[4]
	{
		new Vector3(-1384.5636f, -478.2699f, 71.0421f),
		new Vector3(-139.5395f, -629.0757f, 167.8204f),
		new Vector3(-1573.8491f, -571.0254f, 107.5229f),
		new Vector3(-73.7992f, -818.958f, 242.3858f)
	};

	private static readonly float[] LoungeBaseYaw = new float[4] { 8f, -84f, -54f, 70f };

	private static readonly Vector3[] RoofIn = new Vector3[4]
	{
		new Vector3(-1376.52f, -472.758f, 71f),
		new Vector3(-134.68f, -636.725f, 167f),
		new Vector3(-1565.7f, -575.6f, 107f),
		new Vector3(-74.52767f, -809.6809f, 242.5f)
	};

	private static readonly Vector3[] RoofOut = new Vector3[4]
	{
		new Vector3(-1368.32f, -471f, 83f),
		new Vector3(-133.469f, -584.263f, 200.7f),
		new Vector3(-1563.06f, -569f, 114f),
		new Vector3(-66f, -819.158f, 320.5f)
	};

	private static readonly Vector3[] RoofDoor = new Vector3[4]
	{
		new Vector3(-1370.2104f, -471.8008f, 84.9007f),
		new Vector3(-135.279f, -584.869f, 201.746f),
		new Vector3(-1560.996f, -570f, 113.149f),
		new Vector3(-68.5001f, -822.6728f, 321.5059f)
	};

	private static readonly Vector3?[] padCache = new Vector3?[4];

	private static readonly Vector3?[] Bed = new Vector3?[4]
	{
		new Vector3(-1381.42f, -465f, 72f),
		new Vector3(-127.36f, -633.138f, 168f),
		new Vector3(-1560f, -568f, 108f),
		null
	};

	private readonly ObjectPool pool;

	private readonly NativeMenu garageAccess = new NativeMenu("Гаражи CEO", "Выбрать гараж");

	private readonly OfficeGarageInterior garageInterior = new OfficeGarageInterior();

	private readonly OfficeGarageInterior workshopInterior = new OfficeGarageInterior();

	private int activeGarage = -1;

	private int activeGarageOffice = -1;

	private int workshopSlot = -1;

	private readonly Vehicle[] garageCars = new Vehicle[20];

	internal Predicate<Vehicle> CanParkPersonalVehicle;

	internal Action<Vehicle, Func<Vehicle, bool>> OpenWorkshopTuning;

	private readonly Action save;

	private readonly NativeMenu pc = new NativeMenu("GSSI · Офис", "Ремонт и улучшения офиса");

	private readonly NativeMenu pcLook = new NativeMenu("GSSI · Офис", "Помощник и название", "Помощник, название организации, шрифт и цвет таблички.");

	private readonly NativeMenu pcRooms = new NativeMenu("GSSI · Офис", "Сейф и комнаты", "Сейф, шкафчик для оружия, жилая комната.");

	private readonly NativeMenu pcGarage = new NativeMenu("GSSI · Офис", "Гаражи и мастерская", "Покупка гаражей и мастерской, их оформление.");

	private NativeMenu pcTarget;

	private NativeMenu pegCarsMenu;

	private NativeMenu pegHeliMenu;

	private void ClosePc()
	{
		pcLook.Visible = false;
		pcRooms.Visible = false;
		pcGarage.Visible = false;
		pc.Visible = false;
	}

	private PlayerState stateRef;

	private Blip blip;

	private int blipLoc = -1;
	private int blipEntVer = -1;

	private bool inside;

	private bool armed = true;

	private Ped assistant;

	private Prop paChair;

	private Prop ceoChair;

	public SecuroServScreen Securo;

	private bool seated;

	private Vector3 sceneOrigin;

	private float sceneRot;

	private int lastFeeAt = -1;

	private int officeInterior;

	private int cashStage = -1;

	public Action OpenCargo;

	public Action OpenVehicleCargo;

	public Func<string> MixedGoodsStatus;

	public Func<bool> StartMixedGoods;

	public Action OpenCeoServices;

	private readonly OfficeVault vault;

	private readonly OfficeAmenities amenities;

	private readonly OfficeShower shower = new OfficeShower();

	private readonly OfficeBed bed = new OfficeBed();

	private string audioScene;

	private int audioSceneStopAt;

	private int deskRt = -1;

	private readonly PropertyTv officeTv = new PropertyTv();

	private int tvNextTry;

	private int tvTries;

	private bool tvSearched;

	private bool tvPrompt;

	private readonly NativeMenu levelMenu = new NativeMenu("", "");

	private bool levelAdded;

	internal static readonly long[] OfficeCashThresholds = new long[24]
	{
		50000L, 100000L, 150000L, 300000L, 500000L, 750000L, 1000000L, 1500000L, 2000000L, 2500000L,
		3000000L, 3500000L, 4000000L, 4500000L, 5000000L, 6000000L, 7000000L, 8000000L, 9000000L, 10000000L,
		12500000L, 15000000L, 17500000L, 20000000L
	};

	private string swagApplied;

	private static readonly string[] SetChairModels = new string[6] { "ex_prop_offchair_exec_01", "ex_prop_offchair_exec_02", "ex_prop_offchair_exec_03", "ex_prop_offchair_exec_04", "v_corp_offchair", "ex_prop_offchair_exec_05" };

	private static readonly Vector3[] OfficeAnchor = new Vector3[4]
	{
		new Vector3(-1383.9543f, -476.7112f, 73.507f),
		new Vector3(-138.0029f, -629.739f, 170.2854f),
		new Vector3(-1572.1869f, -570.8315f, 109.9879f),
		new Vector3(-74.8895f, -817.6883f, 244.8508f)
	};

	private static readonly float[] OfficeAnchorHeading = new float[4] { 8f, -84f, -54f, 70f };

	private Vector3 paOrigin;

	private float paRotation;

	private string paDict;

	private int paScene = -1;

	private int paNextIdleAt;

	private bool paIdle;

	private readonly Random paRng = new Random();

	private static readonly Vector3[] AssistantBlipAt = new Vector3[4]
	{
		new Vector3(-1380.1173f, -477.7654f, 72.1366f),
		new Vector3(-139.1908f, -633.1746f, 168.8882f),
		new Vector3(-1571.4681f, -574.3857f, 108.5551f),
		new Vector3(-72.2164f, -814.9074f, 243.6987f)
	};

	private Blip assistantBlip;

	private static readonly float[] SitHeading = new float[4] { -162f, 97f, 124f, -109f };

	private static readonly string[] GarageDecorNames = new string[4] { "Декор 1", "Декор 2", "Декор 3", "Декор 4" };

	private static readonly long[] GarageDecorPrice = new long[4] { 150000L, 285000L, 415000L, 500000L };

	private static readonly long[] GarageLightingPrice = new long[9] { 75000L, 81500L, 85000L, 87500L, 92500L, 99500L, 105000L, 127500L, 150000L };

	private static readonly long[] GarageNumberingPrice = new long[9] { 50000L, 62500L, 75000L, 87500L, 100000L, 132500L, 165000L, 197500L, 250000L };

	private readonly NativeMenu desk = new NativeMenu("GSSI · Рабочий стол", "СекьюроСерв");

	private bool deskAdded;

	private bool standRequested;

	private BusinessState deskOffice;

	private bool openingSub;

	private static readonly Vector3[] CarSpawn = new Vector3[4]
	{
		new Vector3(-1373f, -473.96f, 31f),
		new Vector3(-144.336f, -577.952f, 31f),
		new Vector3(-1541.52f, -570.96f, 25f),
		new Vector3(-83f, -815.158f, 35f)
	};

	private readonly NativeMenu paMenu = new NativeMenu("GSSI · Помощник", "Чем могу помочь?");

	private bool paAdded;

	private static readonly string[] Fonts = new string[13]
	{
		"Шрифт 1", "Шрифт 2", "Шрифт 3", "Шрифт 4", "Шрифт 5", "Шрифт 6", "Шрифт 7", "Шрифт 8", "Шрифт 9", "Шрифт 10",
		"Шрифт 11", "Шрифт 12", "Шрифт 13"
	};

	private static readonly string[] Colors = new string[8] { "Белый", "Серый", "Чёрный", "Красный", "Оранжевый", "Жёлтый", "Зелёный", "Синий" };

	private static readonly string[] PegasusCars = new string[7] { "insurgent", "limo2", "stretch", "technical", "marshall", "monster", "brickade" };

	private static readonly string[] PegasusCarLabels = new string[7] { "PA_MENUD_CN1", "PA_MENUD_CN2", "PA_MENUD_CN3", "PA_MENUD_CN4", "PA_MENUD_CN5", "PA_MENUD_CN6", "PA_MENUD_CN7" };

	private static readonly string[] PegasusCarNames = new string[7] { "HVY Insurgent Pick-Up", "Turreted Limo", "Dundreary Stretch", "Karin Technical", "Cheval Marshall", "The Liberator", "MTL Brickade" };

	private static readonly string[] PegasusHelis = new string[14]
	{
		"cargobob", "cargobob2", "valkyrie", "savage", "buzzard", "swift", "swift", "swift2", "supervolito", "supervolito2",
		"volatus", "frogger", "maverick", "annihilator"
	};

	private static readonly string[] PegasusHeliNames = new string[14]
	{
		"Cargobob", "Cargobob Jetsam", "Valkyrie", "Savage", "Buzzard Attack Chopper", "Swift", "Swift Flying Bravo", "Swift Deluxe", "SuperVolito", "SuperVolito Carbon",
		"Volatus", "Frogger", "Maverick", "Annihilator"
	};

	private static readonly int[] PegasusCarFee = new int[7] { 500, 500, 200, 500, 200, 200, 200 };

	private static readonly int[] PegasusHeliFee = new int[14]
	{
		200, 200, 2000, 3000, 500, 200, 200, 200, 200, 200,
		200, 200, 200, 1000
	};

	private int paSpeechAt;

	private string pendingPaLine;

	private bool paGreeted;

	private int paChatAt;

	private Vehicle pegasusVehicle;

	private NativeMenu pvMenu;

	private NativeMenu pegMenu;

	private int orgStage;

	private int orgMovie;

	private int orgRt = -1;

	internal static string[] SignFonts => Fonts;

	internal static string[] SignColors => Colors;

	private string OrgName
	{
		get
		{
			string value;
			return stateRef.Data.TryGetValue("office.orgname", out value) ? value : "";
		}
	}

	private int OrgFont
	{
		get
		{
			string value;
			int result;
			return (stateRef.Data.TryGetValue("office.orgfont", out value) && int.TryParse(value, out result)) ? result : 0;
		}
	}

	private int OrgColor
	{
		get
		{
			string value;
			int result;
			return (stateRef.Data.TryGetValue("office.orgcolor", out value) && int.TryParse(value, out result)) ? result : 0;
		}
	}

	private void SpawnBoardChairs(int loc)
	{
		List<Vector3> list = new List<Vector3>();
		List<float> list2 = new List<float>();
		for (int i = 0; i < BoardroomSeats.Count(office: true); i++)
		{
			if (!OnlinePose(loc, 678 + i, out var pos, out var heading))
			{
				GssiLog.Write("boardroom: no seat role " + (678 + i));
				continue;
			}
			list.Add(pos);
			list2.Add(heading);
		}
		boardroom.Place(isOffice: true, list, list2);
		boardroom.OpenLaptop = delegate(Action closed)
		{
			if (Securo != null)
			{
				Securo.Open(stateRef, Street[loc].X, Street[loc].Y, closed);
			}
		};
		boardroom.LaptopOpen = () => Securo != null && Securo.Active;
		boardSeatPos = list;
		boardSeatHead = list2;
	}

	private List<Vector3> boardSeatPos;

	private List<float> boardSeatHead;

	private void DespawnBoardChairs()
	{
		life.Stop();
		boardroom.Remove();
		lounge.Remove();
	}

	private void PlaceLounge(int loc, int style)
	{
		lounge.PlaceTable(clubhouse: false, LoungeBase[loc], LoungeBaseYaw[loc], LoungeSeatData.Office[Math.Max(0, Math.Min(8, style)) + 1], Vector3.Zero, -1);
	}

	private static int OfficeNear(Vector3 player)
	{
		for (int i = 0; i < Centre.Length; i++)
		{
			if (player.DistanceTo(Centre[i]) < 70f || player.DistanceTo2D(Street[i]) < 60f || player.DistanceTo(RoofDoor[i]) < 60f)
			{
				return i;
			}
		}
		return -1;
	}

	internal static Vector3? RoofPad(Vector3 player)
	{
		int num = OfficeNear(player);
		if (num < 0)
		{
			return null;
		}
		if (padCache[num].HasValue)
		{
			return padCache[num];
		}
		Vector3 d = RoofDoor[num];
		Function.Call(Hash.REQUEST_COLLISION_AT_COORD, d.X, d.Y, d.Z);
		Script.Wait(300);
		Func<float, float, float> func = delegate(float x, float y)
		{
			OutputArgument outputArgument = new OutputArgument();
			return Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x, y, d.Z + 30f, outputArgument, false, false) ? outputArgument.GetResult<float>() : (-1000f);
		};
		Vector3 vector = Vector3.Zero;
		float num2 = d.Z - 3f;
		bool flag = false;
		for (float num3 = -32f; num3 <= 32f; num3 += 2f)
		{
			for (float num4 = -32f; num4 <= 32f; num4 += 2f)
			{
				float num5 = d.X + num3;
				float num6 = d.Y + num4;
				float num7 = func(num5, num6);
				if (!(num7 < num2 + 0.2f) && Math.Abs(func(num5 + 3f, num6) - num7) < 0.3f && Math.Abs(func(num5 - 3f, num6) - num7) < 0.3f && Math.Abs(func(num5, num6 + 3f) - num7) < 0.3f && Math.Abs(func(num5, num6 - 3f) - num7) < 0.3f)
				{
					vector = new Vector3(num5, num6, num7 + 0.5f);
					num2 = num7;
					flag = true;
				}
			}
		}
		Vector3 vector2 = (flag ? vector : new Vector3(d.X, d.Y, d.Z + 0.5f));
		if (flag)
		{
			ref Vector3? reference = ref padCache[num];
			reference = vector2;
		}
		GssiLog.Write(string.Concat("office: roof pad ", num, " ", vector2, flag ? "" : " (door, no flat area found)"));
		return vector2;
	}

	internal static int CarPadIndex(Vector3 player)
	{
		return OfficeNear(player);
	}

	internal static Vector3? RoofPadOf(int office)
	{
		return (office < 0 || office >= RoofDoor.Length) ? null : RoofPad(RoofDoor[office]);
	}

	internal static Vector3 StreetOf(int office)
	{
		return Street[Math.Max(0, Math.Min(Street.Length - 1, office))];
	}

	internal static Vector3? CarPad(Vector3 player, out float heading)
	{
		heading = 0f;
		int num = OfficeNear(player);
		if (num < 0)
		{
			return null;
		}
		return OfficeGarageCatalog.StreetExit(num, out heading);
	}

	internal static OfficeWorld Current;

	public OfficeWorld(ObjectPool pool, Action save)
	{
		Current = this;
		this.pool = pool;
		this.save = save;
		pool.Add(pc);
		pool.Add(pcLook);
		pool.Add(pcRooms);
		pool.Add(pcGarage);
		pool.Add(garageAccess);
		vault = new OfficeVault(pool);
		amenities = new OfficeAmenities(pool);
	}

	internal static bool OnlineArea(int loc, int roleA, int roleB, out Vector3 a, out Vector3 b, out float width)
	{
		a = (b = Vector3.Zero);
		width = 1.5f;
		if (!OnlinePose(loc, roleA, out a, out var heading) || !OnlinePose(loc, roleB, out b, out heading))
		{
			return false;
		}
		OutputArgument outputArgument = new OutputArgument();
		OutputArgument outputArgument2 = new OutputArgument();
		if (Function.Call<bool>(Hash.GET_BASE_ELEMENT_LOCATION_FROM_METADATA_BLOCK, outputArgument, outputArgument2, roleA, 6))
		{
			float x = outputArgument2.GetResult<Vector3>().X;
			if (x > 0.3f && x < 6f)
			{
				width = x;
			}
		}
		return true;
	}

	private bool reloadStylePending;

	internal void ApplyWebRenovation(PlayerState s, BusinessState office, int style, int staff, string orgName, int font, int color, int extrasBits, bool quarters)
	{
		stateRef = s;
		if (style >= 0 && style <= 8 && style != office.InteriorStyle)
		{
			office.InteriorStyle = style;

			if (inside) reloadStylePending = true;
			GssiLog.Write("office: web renovation style " + style + (inside ? " (reload when site closes)" : " (applies on next entry)"));
		}
		if ((staff == 0 || staff == 1) && staff != office.Staff)
		{
			office.Staff = staff;
			DespawnAssistant();
			if (inside)
			{
				SpawnAssistant(office);
			}
			GssiLog.Write("office: web renovation assistant " + staff);
		}
		if (!string.IsNullOrEmpty(orgName))
		{
			s.Data["office.orgname"] = orgName;
		}
		if (font >= 0 && font <= 12)
		{
			s.Data["office.orgfont"] = font.ToString();
		}
		if (color >= 0 && color <= 7)
		{
			s.Data["office.orgcolor"] = color.ToString();
		}
		orgStage = 0;
		office.SecurityLevel |= extrasBits;
		if (quarters)
		{
			office.PersonalQuarters = true;
		}
		save();
	}

	private static BusinessState Owned(PlayerState s)
	{
		foreach (BusinessState value in s.Businesses.Values)
		{
			if (value.Owned && value.Category == "ceo_office" && value.Location >= 0 && value.Location < 4)
			{
				return value;
			}
		}
		return null;
	}

	public void Tick(PlayerState state, bool menuOpen)
	{
		stateRef = state;
		BusinessState businessState = Owned(state);
		UpdateBlip(businessState);
		if (businessState == null)
		{
			if (activeGarage >= 0)
			{
				CloseGarageInterior();
			}
			DespawnAssistant();
			return;
		}
		UpdateFee();
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return;
		}
		int location = businessState.Location;
		if (reloadStylePending && inside && !menuOpen && !TextInput.Active)
		{

			reloadStylePending = false;
			Vector3 at = character.Position;
			BusinessKit.ReloadInPlace("office", character, Street[location], () =>
			{
				LoadInterior(businessState);
				return Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, at.X, at.Y, at.Z);
			});
			GssiLog.Write("office: style reloaded now -> " + businessState.InteriorStyle);
		}
		if (TickGarageAccess(businessState, character, menuOpen))
		{
			return;
		}
		bool flag = inside;
		inside = character.Position.DistanceTo(Centre[location]) < 45f;
		if (flag && !inside)
		{
			DespawnAssistant();
			amenities.Leave();
			vault.Leave();
			CeoCashFloor.Clear();
			shower.Leave();
			bed.Leave();
		}
		if (!flag && inside)
		{
			SpawnAssistant(businessState);
		}
		if (inside && InOfficeInterior(character))
		{
			PropertyRules.NoCombatThisFrame(character);
		}
		if (inside)
		{
			DrawOrgName();
		}
		if (inside)
		{
			RefreshOfficeCash();
		}
		CeoCashFloor.Tick(character, officeInterior, Desk[location], CeoChairRot[location], inside && InOfficeInterior(character));
		if (inside && !paMenu.Visible)
		{
			TickAssistantLife();
		}
		if (inside)
		{
			TickAssistantSpeech(character);
		}
		if (inside)
		{
			life.Tick(character);
			DrawDeskScreen();
			TickTv(character, businessState, menuOpen);
		}
		TickAudioScene();
		if (DeskTick(character) || tvPrompt || (inside && vault.Tick(character, businessState, stateRef, save, menuOpen)) || (inside && shower.Tick(character, businessState, menuOpen)) || (inside && businessState.PersonalQuarters && location == 3 && bed.Tick(character, businessState, BedAt(location), menuOpen)) || (inside && amenities.Tick(character, businessState, stateRef, save, menuOpen)) || (inside && boardroom.Tick(character, menuOpen)) || (inside && lounge.Tick(character, menuOpen)) || menuOpen || character.IsDead || character.IsInVehicle())
		{
			return;
		}
		if (inside)
		{
			if (character.Position.DistanceTo(Desk[location]) < 1.6f)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Сесть за компьютер СекьюроСерв");
				if (Game.IsControlJustPressed(Control.Context))
				{
					SitAndOpen(businessState, character);
				}
			}

			else if (businessState.PersonalQuarters && (location != 3 || !bed.Ready) && Prompt(character, BedAt(location), 1.8f, "~INPUT_CONTEXT~ Лечь спать"))
			{
				Sleep(character);
			}
			else if (assistant != null && assistant.Exists() && character.Position.DistanceTo(PaPos[location]) < 2.2f)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Поговорить с помощником");
				if (Game.IsControlJustPressed(Control.Context))
				{
					OpenAssistant(businessState);
				}
			}
			else if (Marker(character, Inside[location], "~INPUT_CONTEXT~ " + GameText("PROP_OFFG_SL", "Выбрать этаж")))
			{
				OpenLevelMenu(businessState);
			}
		}
		else if (character.Position.DistanceTo(RoofOut[location]) < 25f && Marker(character, RoofOut[location], "~INPUT_CONTEXT~ Спуститься в офис"))
		{
			EnterOffice(businessState, character, RoofIn[location]);
		}
		else if (Marker(character, Street[location], "~INPUT_CONTEXT~ Войти в офис"))
		{
			EnterOffice(businessState, character, Inside[location]);
		}
	}

	private void ResumeGarageAfterReload(BusinessState office)
	{
		int cur = ReloadResume.PlayerInterior();
		if (cur == 0)
		{
			return;
		}
		int location = office.Location;
		OfficeGarageState gs = new OfficeGarageState(stateRef, location);
		for (int m = 0; m < 3; m++)
		{
			if (!gs.OwnsModule(m) || cur != ReloadResume.InteriorAt(OfficeGarageCatalog.GarageProbe(location, m)) || !ReloadResume.Claim("office garage"))
			{
				continue;
			}
			if (!garageInterior.LoadGarage(location, m))
			{
				GssiLog.Write("office garage: resume after reload - garage not ready, nothing changed");
				return;
			}
			ApplyGarageStyle(m);
			activeGarage = m;
			activeGarageOffice = location;
			RestoreGarageCars(gs, location, m);
			ReloadResume.Log("office garage", "floor " + (m + 1));
			return;
		}
	}

	private bool TickGarageAccess(BusinessState office, Ped me, bool menuOpen)
	{
		int location = office.Location;
		if (activeGarage < 0 && ReloadResume.Pending("office garage"))
		{
			ResumeGarageAfterReload(office);
		}
		if (activeGarage >= 0)
		{
			PropertyRules.NoCombatThisFrame(me);
			if (workshopSlot >= 0)
			{
				return TickOfficeWorkshop(office, me, menuOpen);
			}
			if (me.IsDead || activeGarageOffice != location || me.Position.DistanceTo(OfficeGarageCatalog.GarageProbe(location, activeGarage)) > 75f)
			{
				CloseGarageInterior();
				return false;
			}
			if (me.IsInVehicle() && me.CurrentVehicle.Driver == me && Array.IndexOf(garageCars, me.CurrentVehicle) >= 0)
			{
				VehicleWorkshop.EnsureDrivable(me.CurrentVehicle, "office garage");
			}
			Vector3 at = OfficeGarageCatalog.InteriorMarker(location, activeGarage);
			if (!menuOpen && Prompt(me, at, me.IsInVehicle() ? 5f : 2.5f, (me.IsInVehicle() ? "~INPUT_CONTEXT~ Выйти из гаража" : "~INPUT_CONTEXT~ " + GameText("PROP_OFFG_SL", "Лифт"))))
			{
				float heading;
				Vector3 vector = OfficeGarageCatalog.StreetExit(location, out heading);
				if (me.IsInVehicle())
				{
					Vehicle car = me.CurrentVehicle;
					int num = Array.FindIndex(garageCars, (Vehicle v) => v != null && v.Exists() && v.Handle == car.Handle);
					if (car.Driver == me && num >= 0)
					{
						OfficeGarageState officeGarageState = new OfficeGarageState(stateRef, location);
						int num2 = 0;
						for (int i = 0; i < 3; i++)
						{
							if (officeGarageState.OwnsModule(i))
							{
								num2++;
							}
						}
						if ((officeGarageState.OwnsWorkshop && OpenWorkshopTuning != null) || num2 > 1)
						{
							SelectGarageVehicleExit(office, car, num, vector, heading);
						}
						else
						{
							DriveOut(car, location, num, vector, heading);
						}
					}
					return true;
				}

				OpenGarageLift(office, me, vector, heading);
			}
			return true;
		}
		if (menuOpen || seated || me.IsDead || (me.IsInVehicle() && me.CurrentVehicle.Driver != me))
		{
			return false;
		}
		OfficeGarageState garages = new OfficeGarageState(stateRef, location);
		if (!garages.OwnsModule(0))
		{
			return false;
		}
		Vector3 entrance = OfficeGarageCatalog.StreetMarker(location);

		float gateR = me.IsInVehicle() ? 5f : 2.5f;
		if (me.Position.DistanceTo(entrance) > gateR)
		{
			return false;
		}
		if (!Prompt(me, entrance, gateR, me.IsInVehicle() ? "~INPUT_CONTEXT~ Заехать в гараж CEO" : "~INPUT_CONTEXT~ Гаражи CEO"))
		{
			return true;
		}
		garageAccess.Clear();
		for (int j = 0; j < 3; j++)
		{
			int module = j;
			if (!garages.OwnsModule(module))
			{
				continue;
			}
			NativeItem nativeItem = new NativeItem("Гараж CEO " + (module + 1));
			nativeItem.Activated += delegate
			{
				garageAccess.Visible = false;
				Ped character = Game.Player.Character;
				if (Owned(stateRef) == office && office.Location == location && garages.OwnsModule(module) && !(character == null) && character.Exists() && !character.IsDead && (!character.IsInVehicle() || !(character.CurrentVehicle.Driver != character)) && !(character.Position.DistanceTo(entrance) > gateR + 1f))
				{
					Vehicle vehicle = (character.IsInVehicle() ? character.CurrentVehicle : null);
					int num3 = -1;
					OfficeGarageBays.Bay bay = default(OfficeGarageBays.Bay);
					if (vehicle != null)
					{
						if (!IsPersonalGarageCandidate(vehicle))
						{
							Notification.PostTicker("~r~Этот транспорт нельзя поставить в личный гараж.", isImportant: true);
							return;
						}
						for (int k = 0; k < garageCars.Length; k++)
						{
							if (!garages.IsSlotOccupied(module, k) && OfficeGarageBays.TryGet(location, module, k, out bay))
							{
								num3 = k;
								break;
							}
						}
						if (num3 < 0)
						{
							Notification.PostTicker("~r~Нет свободного парковочного места.", isImportant: true);
							return;
						}
					}
					if (!garageInterior.LoadGarage(location, module))
					{
						Notification.PostTicker("~r~Интерьер гаража не загрузился.", isImportant: true);
					}
					else
					{
						ApplyGarageStyle(module);
						Vector3 arrival = OfficeGarageCatalog.InteriorMarker(location, module);
						if (!(vehicle == null) || garageInterior.TryGetArrival(arrival, out arrival))
						{
							if (vehicle != null)
							{

								ExteriorScenes.CarIn(ExteriorData1.OfficeGarage(location), vehicle);
							}
							GTA.UI.Screen.FadeOut(400);
							Script.Wait(500);
							try
							{
								if (!character.Exists() || character.IsDead || Owned(stateRef) != office || office.Location != location || character.Position.DistanceTo(entrance) > gateR + 1f || ((vehicle == null) ? character.IsInVehicle() : (!IsPersonalGarageCandidate(vehicle) || vehicle.Driver != character)))
								{
									garageInterior.Dispose();
								}
								else
								{
									if (vehicle == null)
									{
										character.Position = arrival;
									}
									else
									{
										Vector3 position = vehicle.Position;
										float heading2 = vehicle.Heading;
										if (!TryPlaceGarageCar(vehicle, bay.Position, bay.Heading) || !ParkIncoming(garages, module, num3, vehicle))
										{
											TryPlaceGarageCar(vehicle, position, heading2);
											garageInterior.Dispose();
											return;
										}
										vehicle.IsPersistent = true;
										garageCars[num3] = vehicle;
									}
									activeGarage = module;
									activeGarageOffice = location;
									RestoreGarageCars(garages, location, module);
								}
								return;
							}
							finally
							{
								GTA.UI.Screen.FadeIn(500);
							}
						}
						garageInterior.Dispose();
						Notification.PostTicker("~r~Не удалось найти пол у входа в гараж.", isImportant: true);
					}
				}
			};
			garageAccess.Add(nativeItem);
		}
		garageAccess.Visible = true;
		return true;
	}

	private void CloseGarageInterior()
	{
		workshopInterior.Dispose();
		workshopSlot = -1;
		for (int i = 0; i < garageCars.Length; i++)
		{
			Vehicle vehicle = garageCars[i];
			if (vehicle != null && vehicle.Exists())
			{
				vehicle.Delete();
			}
			garageCars[i] = null;
		}
		garageInterior.Dispose();
		activeGarage = -1;
		activeGarageOffice = -1;
	}

	private void OpenGarageLift(BusinessState office, Ped me, Vector3 street, float streetHeading)
	{
		if (!levelAdded)
		{
			pool.Add(levelMenu);
			levelAdded = true;
		}
		int loc = office.Location;
		levelMenu.Clear();
		levelMenu.BannerText.Text = GameText("PROP_OFF_M_0", "OFFICE");
		levelMenu.Name = GameText("PROP_OFFG_SL", "Выбрать этаж");
		NativeItem toOffice = new NativeItem(GameText("MP_PROP_MENU_OFF", "Офис"), GameText("MP_MENU_OFFM", "Подняться в офис"));
		toOffice.Activated += delegate
		{
			levelMenu.Visible = false;
			CloseGarageInterior();
			EnterOffice(office, Game.Player.Character, Inside[loc]);
			GssiLog.Write("office: garage lift -> office");
		};
		levelMenu.Add(toOffice);
		OfficeGarageState gs = new OfficeGarageState(stateRef, loc);
		string[] keys = new string[3] { "MP_PROP_MENU_GAR1", "MP_PROP_MENU_GAR2", "MP_PROP_MENU_GAR3" };
		for (int i = 0; i < 3; i++)
		{
			if (!gs.OwnsModule(i)) continue;
			int module = i;
			bool here = module == activeGarage;
			NativeItem g = new NativeItem(GameText(keys[i], "Гараж CEO " + (i + 1)), here ? GameText("PROP_OFF_FLOOR", "Вы уже на этом этаже.") : ("Машин: " + gs.CountOccupied(i) + "/20"));
			g.Enabled = !here;
			g.Activated += delegate
			{
				levelMenu.Visible = false;
				CloseGarageInterior();
				EnterGarageOnFoot(office, module);
				GssiLog.Write("office: garage lift -> garage " + module);
			};
			levelMenu.Add(g);
		}
		NativeItem toStreet = new NativeItem(GameText("PROP_OFF_GR", "Выйти на улицу"));
		toStreet.Activated += delegate
		{
			levelMenu.Visible = false;
			StartAudioScene("EXEC1_Exit_Office_To_Ground_Scene");
			Teleport(Game.Player.Character, street, streetHeading);
			Game.Player.Character.Heading = streetHeading;
			CloseGarageInterior();
			GssiLog.Write("office: garage lift -> street");
		};
		levelMenu.Add(toStreet);
		NativeItem toRoof = new NativeItem(GameText("PROP_OFF_ROOF", "Выйти на крышу"));
		toRoof.Activated += delegate
		{
			levelMenu.Visible = false;
			StartAudioScene("EXEC1_Exit_Office_To_Roof_Scene");
			Teleport(Game.Player.Character, RoofDoor[loc] + new Vector3(0f, 0f, 0.2f), 0f);
			CloseGarageInterior();
			GssiLog.Write("office: garage lift -> roof");
		};
		levelMenu.Add(toRoof);
		levelMenu.Visible = true;
	}

	private void SelectGarageVehicleExit(BusinessState office, Vehicle car, int slot, Vector3 exit, float heading)
	{
		garageAccess.Clear();
		NativeItem nativeItem = new NativeItem("Выезд на улицу");
		NativeItem nativeItem2 = new NativeItem("Мастерская CEO");
		OfficeGarageState officeGarageState = new OfficeGarageState(stateRef, office.Location);
		nativeItem2.Enabled = officeGarageState.OwnsWorkshop && OpenWorkshopTuning != null;
		nativeItem.Activated += delegate
		{
			garageAccess.Visible = false;
			if (IsCurrentGarageDriver(office, car, slot))
			{
				DriveOut(car, office.Location, slot, exit, heading);
			}
		};
		nativeItem2.Activated += delegate
		{
			garageAccess.Visible = false;
			if (IsCurrentGarageDriver(office, car, slot))
			{
				EnterOfficeWorkshop(office, car, slot);
			}
		};
		garageAccess.Add(nativeItem);
		garageAccess.Add(nativeItem2);
		for (int i = 0; i < 3; i++)
		{
			int floor = i;
			if (floor == activeGarage || !officeGarageState.OwnsModule(floor))
			{
				continue;
			}
			int num = officeGarageState.FirstFreeSlot(floor);
			NativeItem nativeItem3 = new NativeItem("Переставить в Гараж CEO " + (floor + 1), (num < 0) ? "Нет свободных мест." : ("Машина встанет на место " + (num + 1) + "."));
			nativeItem3.Enabled = num >= 0;
			nativeItem3.Activated += delegate
			{
				garageAccess.Visible = false;
				if (IsCurrentGarageDriver(office, car, slot))
				{
					MoveToFloor(office, car, slot, floor);
				}
			};
			garageAccess.Add(nativeItem3);
		}
		garageAccess.Visible = true;
	}

	private void MoveToFloor(BusinessState office, Vehicle car, int slot, int floor)
	{
		int location = office.Location;
		int num = activeGarage;
		OfficeGarageState officeGarageState = new OfficeGarageState(stateRef, location);
		int num2 = officeGarageState.FirstFreeSlot(floor);
		if (num2 < 0 || !officeGarageState.TryReadVehicle(num, slot, out var vehicle))
		{
			return;
		}
		vehicle = VehicleSnapshot.Capture(car);
		if (!officeGarageState.RemoveVehicle(num, slot))
		{
			return;
		}
		if (!officeGarageState.TryPark(floor, num2, vehicle))
		{
			officeGarageState.TryPark(num, slot, vehicle);
			return;
		}
		try
		{
			save();
		}
		catch (Exception ex)
		{
			officeGarageState.RemoveVehicle(floor, num2);
			officeGarageState.TryPark(num, slot, vehicle);
			GssiLog.Write("office garage floor move failed: " + ex.Message);
			Notification.PostTicker("~r~Не удалось сохранить перестановку.", isImportant: true);
			return;
		}
		GTA.UI.Screen.FadeOut(400);
		Script.Wait(500);
		try
		{
			Ped character = Game.Player.Character;
			CloseGarageInterior();
			if (!garageInterior.LoadGarage(location, floor))
			{
				Notification.PostTicker("~r~Интерьер гаража не загрузился.", isImportant: true);
				return;
			}
			ApplyGarageStyle(floor);
			activeGarage = floor;
			activeGarageOffice = location;
			RestoreGarageCars(officeGarageState, location, floor);
			Vehicle vehicle2 = garageCars[num2];
			if (vehicle2 != null && vehicle2.Exists() && character != null && character.Exists())
			{
				character.SetIntoVehicle(vehicle2, VehicleSeat.Driver);
			}
			GssiLog.Write("office garage: moved car floor " + num + " slot " + slot + " -> floor " + floor + " slot " + num2);
			Notification.PostTicker("Машина переставлена в Гараж CEO " + (floor + 1) + ", место " + (num2 + 1) + ".", isImportant: true);
		}
		finally
		{
			GTA.UI.Screen.FadeIn(500);
		}
	}

	private bool IsCurrentGarageDriver(BusinessState office, Vehicle car, int slot)
	{
		Ped character = Game.Player.Character;
		return activeGarage >= 0 && Owned(stateRef) == office && activeGarageOffice == office.Location && car != null && car.Exists() && garageCars[slot] == car && character != null && character.Exists() && !character.IsDead && car.Driver == character;
	}

	private void EnterOfficeWorkshop(BusinessState office, Vehicle car, int slot)
	{
		int location = office.Location;
		if (new OfficeGarageState(stateRef, location).OwnsWorkshop)
		{
			Vector3 marker = OfficeGarageCatalog.WorkshopStation(location);

			bool wasDark = Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT);
			if (!wasDark) { GTA.UI.Screen.FadeOut(300); Script.Wait(350); }
			if (!workshopInterior.LoadWorkshop(location) || !workshopInterior.TryGetArrival(marker, out var arrival) || !IsCurrentGarageDriver(office, car, slot))
			{
				workshopInterior.Dispose();
				if (!wasDark) GTA.UI.Screen.FadeIn(400);
				Notification.PostTicker("~r~Мастерская CEO недоступна.", isImportant: true);
			}
			else
			{
				workshopSlot = slot;
				MoveWorkshopCar(car, arrival, car.Heading);
				try
				{
					int t0 = Game.GameTime, itr = 0;
					Function.Call(Hash.NEW_LOAD_SCENE_START_SPHERE, arrival.X, arrival.Y, arrival.Z, 40f, 0);
					while (Game.GameTime - t0 < 6000)
					{
						Function.Call(Hash.REQUEST_COLLISION_AT_COORD, arrival.X, arrival.Y, arrival.Z);
						itr = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, arrival.X, arrival.Y, arrival.Z);
						bool ok = Game.GameTime - t0 > 900
							&& (itr == 0 || Function.Call<bool>(Hash.IS_INTERIOR_READY, itr))
							&& Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, car.Handle)
							&& Function.Call<bool>(Hash.IS_NEW_LOAD_SCENE_LOADED);
						if (ok) break;
						Script.Wait(50);
					}
					Function.Call(Hash.NEW_LOAD_SCENE_STOP);
					GssiLog.Write("office workshop: прогружена за " + (Game.GameTime - t0) + " мс, помещение " + itr);
				}
				catch { }
				OpenWorkshopTuning(car, SaveWorkshopVehicle);
				Script.Wait(250);
				if (!wasDark) GTA.UI.Screen.FadeIn(500);
			}
		}
	}

	private bool TickOfficeWorkshop(BusinessState office, Ped me, bool menuOpen)
	{
		Vehicle vehicle = garageCars[workshopSlot];
		if (me.IsDead || office.Location != activeGarageOffice || vehicle == null || !vehicle.Exists())
		{
			CloseGarageInterior();
			return false;
		}
		if (menuOpen || !Prompt(me, OfficeGarageCatalog.WorkshopStation(office.Location), 6f, "~INPUT_CONTEXT~ Вернуться в гараж CEO"))
		{
			return true;
		}
		if (!OfficeGarageBays.TryGet(office.Location, activeGarage, workshopSlot, out var bay))
		{
			return true;
		}
		if (!SaveWorkshopVehicle(vehicle))
		{
			return true;
		}
		if (vehicle.Driver != me)
		{
			me.SetIntoVehicle(vehicle, VehicleSeat.Driver);
		}
		MoveWorkshopCar(vehicle, bay.Position, bay.Heading);
		workshopSlot = -1;
		workshopInterior.Dispose();
		return true;
	}

	private bool SaveWorkshopVehicle(Vehicle car)
	{
		int num = activeGarage;
		int num2 = workshopSlot;
		if (num < 0 || num2 < 0 || car == null || !car.Exists() || garageCars[num2] != car)
		{
			return false;
		}
		BusinessState businessState = Owned(stateRef);
		if (businessState == null || businessState.Location != activeGarageOffice)
		{
			return false;
		}
		OfficeGarageState officeGarageState = new OfficeGarageState(stateRef, activeGarageOffice);
		if (!officeGarageState.TryReadVehicle(num, num2, out var vehicle))
		{
			return false;
		}
		try
		{
			if (!officeGarageState.UpdateVehicle(num, num2, VehicleSnapshot.Capture(car)))
			{
				return false;
			}
			save();
			return true;
		}
		catch (Exception ex)
		{
			officeGarageState.UpdateVehicle(num, num2, vehicle);
			GssiLog.Write("office workshop save failed: " + ex.Message);
			Notification.PostTicker("~r~Не удалось сохранить тюнинг.", isImportant: true);
			return false;
		}
	}

	private void MoveWorkshopCar(Vehicle car, Vector3 position, float heading)
	{
		GTA.UI.Screen.FadeOut(400);
		Script.Wait(500);
		try
		{
			car.Position = position;
			car.Heading = heading;
			car.Velocity = Vector3.Zero;
		}
		finally
		{
			GTA.UI.Screen.FadeIn(500);
		}
	}

	private bool IsPersonalGarageCandidate(Vehicle car)
	{
		return car != null && car.Exists() && (car.Model.IsCar || car.Model.IsBike) && (CanParkPersonalVehicle == null || CanParkPersonalVehicle(car));
	}

	private bool ParkIncoming(OfficeGarageState garages, int module, int slot, Vehicle incoming)
	{
		bool flag = false;
		try
		{
			if (!incoming.Exists() || !garages.TryPark(module, slot, VehicleSnapshot.Capture(incoming)))
			{
				return false;
			}
			flag = true;
			save();
			return true;
		}
		catch (Exception ex)
		{
			if (flag)
			{
				garages.RemoveVehicle(module, slot);
			}
			GssiLog.Write("office garage parking failed: " + ex.Message);
			Notification.PostTicker("~r~Не удалось сохранить машину.", isImportant: true);
			return false;
		}
	}

	private void RestoreGarageCars(OfficeGarageState garages, int location, int module)
	{
		for (int i = 0; i < garageCars.Length; i++)
		{
			if (!(garageCars[i] != null) && OfficeGarageBays.TryGet(location, module, i, out var bay) && garages.TryReadVehicle(module, i, out var vehicle))
			{
				Vehicle vehicle2 = vehicle.Spawn(bay.Position, bay.Heading);
				if (vehicle2 == null || !vehicle2.Exists())
				{
					GssiLog.Write("office garage failed to restore slot " + i);
					continue;
				}
				vehicle2.IsPersistent = true;
				garageCars[i] = vehicle2;
			}
		}
	}

	private void DriveOut(Vehicle car, int location, int slot, Vector3 exit, float heading)
	{
		OfficeGarageState officeGarageState = new OfficeGarageState(stateRef, location);
		int module = activeGarage;
		if (!officeGarageState.TryReadVehicle(module, slot, out var vehicle))
		{
			return;
		}
		GTA.UI.Screen.FadeOut(400);
		Script.Wait(500);
		try
		{
			Ped character = Game.Player.Character;
			if (character == null || !character.Exists() || character.IsDead || !car.Exists() || car.Driver != character)
			{
				return;
			}
			Vector3 position = car.Position;
			float heading2 = car.Heading;
			if (!TryPlaceGarageCar(car, exit, heading) || !officeGarageState.RemoveVehicle(module, slot))
			{
				TryPlaceGarageCar(car, position, heading2);
				return;
			}
			try
			{
				save();
			}
			catch (Exception ex)
			{
				officeGarageState.TryPark(module, slot, vehicle);
				TryPlaceGarageCar(car, position, heading2);
				GssiLog.Write("office garage checkout failed: " + ex.Message);
				Notification.PostTicker("~r~Не удалось сохранить выезд.", isImportant: true);
				return;
			}
			car.IsPersistent = false;
			car.MarkAsNoLongerNeeded();
			garageCars[slot] = null;
			CloseGarageInterior();
			ExteriorScenes.CarOut(ExteriorData1.OfficeGarage(location), car);
		}
		finally
		{
			GTA.UI.Screen.FadeIn(500);
		}
	}

	private static bool TryPlaceGarageCar(Vehicle car, Vector3 position, float heading)
	{
		if (car == null || !car.Exists())
		{
			return false;
		}
		car.Position = position;
		car.Heading = heading;
		car.Velocity = Vector3.Zero;
		return car.Position.DistanceTo(position) < 2f;
	}

	private bool Prompt(Ped me, Vector3 at, float r, string text)
	{
		if (me.Position.DistanceTo(at) > r)
		{
			return false;
		}
		GssiHint.Frame(text);
		return Game.IsControlJustPressed(Control.Context);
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

	private void DrawDeskScreen()
	{
		if (deskRt == -1)
		{
			Function.Call(Hash.REQUEST_STREAMED_TEXTURE_DICT, "MPDesktop", false);
			if (!Function.Call<bool>(Hash.HAS_STREAMED_TEXTURE_DICT_LOADED, "MPDesktop"))
			{
				return;
			}
			if (!Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_REGISTERED, "prop_ex_computer_screen"))
			{
				Function.Call(Hash.REGISTER_NAMED_RENDERTARGET, "prop_ex_computer_screen", false);
			}
			int num = Function.Call<int>(Hash.GET_HASH_KEY, "ex_prop_monitor_01_ex");
			if (!Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_LINKED, num))
			{
				Function.Call(Hash.LINK_NAMED_RENDERTARGET, num);
			}
			deskRt = Function.Call<int>(Hash.GET_NAMED_RENDERTARGET_RENDER_ID, "prop_ex_computer_screen");
			GssiLog.Write("office: desk screen rt=" + deskRt);
		}
		Function.Call(Hash.SET_TEXT_RENDER_ID, deskRt);
		Function.Call(Hash.SET_SCRIPT_GFX_ALIGN, 73, 73);
		Function.Call(Hash.DRAW_SPRITE_NAMED_RENDERTARGET, "MPDesktop", seated ? "DesktopUI_Map" : "DesktopUI_Login", 0.5f, 0.5f, 1f, 1f, 0f, 255, 255, 255, 255, 0);
		Function.Call(Hash.RESET_SCRIPT_GFX_ALIGN);
		Function.Call(Hash.SET_TEXT_RENDER_ID, Function.Call<int>(Hash.GET_DEFAULT_SCRIPT_RENDERTARGET_RENDER_ID));
	}

	private void TickTv(Ped me, BusinessState office, bool menuOpen)
	{

		if (!tvSearched && Game.GameTime >= tvNextTry)
		{
			tvNextTry = Game.GameTime + 1000;
			tvTries++;

			bool ok = officeTv.Start(Centre[office.Location], 35f, "ex_prop_ex_tv_flat_01", "prop_tv_flat_01_screen", "tvscreen", stateRef, save, "office.tv")
				|| officeTv.Start(Centre[office.Location], 35f, "prop_tv_flat_01", "prop_tv_flat_01_screen", "tvscreen", stateRef, save, "office.tv");
			if (ok || tvTries >= 15) tvSearched = true;
		}
		tvPrompt = (lounge.OnTvSeat ? officeTv.Tick(me, menuOpen, remoteControl: true) : officeTv.Tick(me, menuOpen || boardroom.Seated || lounge.Seated || seated));
	}

	private void TvOff()
	{
		officeTv.Stop();
	}

	private void ResetScreens()
	{
		TvOff();
		tvSearched = false;
		tvTries = 0;
		tvNextTry = 0;
		if (deskRt != -1 && Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_REGISTERED, "prop_ex_computer_screen"))
		{
			Function.Call(Hash.RELEASE_NAMED_RENDERTARGET, "prop_ex_computer_screen");
		}
		deskRt = -1;
	}

	private static string GameText(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private void OpenLevelMenu(BusinessState office)
	{
		if (!levelAdded)
		{
			pool.Add(levelMenu);
			levelAdded = true;
		}
		int loc = office.Location;
		levelMenu.Clear();
		levelMenu.BannerText.Text = GameText("PROP_OFF_M_0", "OFFICE");
		levelMenu.Name = GameText("PROP_OFFG_SL", "Выбрать этаж");
		OfficeGarageState officeGarageState = new OfficeGarageState(stateRef, loc);

		string[] array = new string[3] { "MP_PROP_MENU_GAR1", "MP_PROP_MENU_GAR2", "MP_PROP_MENU_GAR3" };
		string[] desc = new string[3] { "PROP_OFF_GAR1b", "PROP_OFF_GAR2b", "PROP_OFF_GAR3b" };
		for (int i = 0; i < 3; i++)
		{
			if (officeGarageState.OwnsModule(i))
			{
				int module = i;
				NativeItem nativeItem3 = new NativeItem(GameText(array[i], "Гараж CEO " + (i + 1)), GameText(desc[i], "Гараж " + (i + 1)) + " — машин: " + officeGarageState.CountOccupied(i) + "/20");
				nativeItem3.Activated += delegate
				{
					levelMenu.Visible = false;
					EnterGarageOnFoot(office, module);
				};
				levelMenu.Add(nativeItem3);
			}
		}
		NativeItem nativeItem = new NativeItem(GameText("PROP_OFF_GR", "Выйти на улицу"));
		nativeItem.Activated += delegate
		{
			levelMenu.Visible = false;
			PaSay("EXECPA_FAREWELL");

			StartAudioScene("EXEC1_Exit_Office_To_Ground_Scene");
			Teleport(Game.Player.Character, Street[loc], 0f);
		};
		levelMenu.Add(nativeItem);
		NativeItem nativeItem2 = new NativeItem(GameText("PROP_OFF_ROOF", "Выйти на крышу"));
		nativeItem2.Activated += delegate
		{
			levelMenu.Visible = false;
			PaSay("EXECPA_FAREWELL");

			StartAudioScene("EXEC1_Exit_Office_To_Roof_Scene");
			Teleport(Game.Player.Character, RoofDoor[loc] + new Vector3(0f, 0f, 0.2f), 0f);
		};
		levelMenu.Add(nativeItem2);
		levelMenu.Visible = true;
		GssiLog.Write("office: lift menu items " + levelMenu.Items.Count + " first '" + ((levelMenu.Items.Count > 0) ? levelMenu.Items[0].Title : "") + "'");
	}

	private void EnterGarageOnFoot(BusinessState office, int module)
	{
		int location = office.Location;
		OfficeGarageState officeGarageState = new OfficeGarageState(stateRef, location);
		if (!officeGarageState.OwnsModule(module))
		{
			return;
		}
		if (!garageInterior.LoadGarage(location, module))
		{
			Notification.PostTicker("~r~Интерьер гаража не загрузился.", isImportant: true);
			return;
		}
		ApplyGarageStyle(module);
		Vector3 arrival = OfficeGarageCatalog.InteriorMarker(location, module);
		if (!garageInterior.TryGetArrival(arrival, out arrival))
		{
			garageInterior.Dispose();
			Notification.PostTicker("~r~Не удалось найти пол у входа в гараж.", isImportant: true);
			return;
		}
		GTA.UI.Screen.FadeOut(400);
		Script.Wait(500);
		try
		{
			Ped character = Game.Player.Character;
			if (character == null || !character.Exists() || character.IsDead)
			{
				garageInterior.Dispose();
				return;
			}
			character.Position = arrival;
			activeGarage = module;
			activeGarageOffice = location;
			RestoreGarageCars(officeGarageState, location, module);
			GssiLog.Write("office: lift to garage " + (module + 1));
		}
		finally
		{
			GTA.UI.Screen.FadeIn(500);
		}
	}

	private void UpdateBlip(BusinessState office)
	{
		int num = office?.Location ?? (-1);
		if (num != blipLoc || blipEntVer != EntranceBook.Version || (num >= 0 && (!(blip != null) || !blip.Exists())))
		{
			if (blip != null && blip.Exists())
			{
				blip.Delete();
			}
			blip = null;
			blipLoc = num;
			blipEntVer = EntranceBook.Version;
			if (num >= 0)
			{
				blip = BlipReg.Make(Street[num]);
				OwnBlip.Style(blip);
				blip.Sprite = BlipSprite.Office;
				OwnBlip.Style(blip);
				blip.IsShortRange = true;
				blip.Name = "Офис: " + OfficeCatalog.Names[num];
			}
		}
	}

	private static int iplEpoch;

	private static readonly System.Collections.Generic.Dictionary<int, Vector3[]> chairCache = new System.Collections.Generic.Dictionary<int, Vector3[]>();

	private int LoadInterior(BusinessState office)
	{
		int location = office.Location;
		int num = Math.Max(0, Math.Min(8, office.InteriorStyle));
		for (int i = 0; i < 9; i++)
		{
			string text = OfficeCatalog.IplPrefix[location] + OfficeCatalog.DecorSuffix[i];
			if (i == num)
			{
				Function.Call(Hash.REQUEST_IPL, text);
			}
			else if (Function.Call<bool>(Hash.IS_IPL_ACTIVE, text))
			{
				Function.Call(Hash.REMOVE_IPL, text);
				iplEpoch++;
			}
		}

		Vector3 c0 = Centre[location];
		int num2 = WaitInterior(c0, 6000);
		if (num2 == 0)
		{
			Game.Player.Character.Position = c0;
			num2 = WaitInterior(c0, 6000);
		}
		if (num2 == 0)
		{

			string want = OfficeCatalog.IplPrefix[location] + OfficeCatalog.DecorSuffix[num];
			GssiLog.Write("office diag: " + want + " active=" + Function.Call<bool>(Hash.IS_IPL_ACTIVE, want) + " centre=" + c0);

			Function.Call((Hash)0x0888C3502DBBEEF5UL);
			Function.Call(Hash.REQUEST_IPL, want);
			num2 = WaitInterior(c0, 4000);
			GssiLog.Write("office diag: after mp map " + want + " active=" + Function.Call<bool>(Hash.IS_IPL_ACTIVE, want) + " interior=" + num2);
			for (int i = 0; i < 9 && num2 == 0; i++)
			{
				if (i == num) continue;
				string alt = OfficeCatalog.IplPrefix[location] + OfficeCatalog.DecorSuffix[i];
				Function.Call(Hash.REMOVE_IPL, want);
				Function.Call(Hash.REQUEST_IPL, alt);
				int id = WaitInterior(c0, 2000);
				GssiLog.Write("office diag: try " + alt + " active=" + Function.Call<bool>(Hash.IS_IPL_ACTIVE, alt) + " interior=" + id);
				if (id != 0)
				{
					num2 = id;
					num = i;
					Notification.PostTicker("~y~GssiLife:~s~ отделка этого офиса не загрузилась, временно открыта другая", isImportant: true);
				}
				else
				{
					Function.Call(Hash.REMOVE_IPL, alt);
				}
			}
		}
		if (num2 != 0)
		{
			BusinessKit.Pin(num2, c0, "office");
			int num3 = Game.GameTime + 4000;
			while (!Function.Call<bool>(Hash.IS_INTERIOR_READY, num2) && Game.GameTime < num3)
			{
				Script.Wait(50);
			}
			Function.Call(Hash.DEACTIVATE_INTERIOR_ENTITY_SET, num2, "office_chairs");
			Function.Call(Hash.ACTIVATE_INTERIOR_ENTITY_SET, num2, "office_booze");
			Function.Call(office.PersonalQuarters ? Hash.DEACTIVATE_INTERIOR_ENTITY_SET : Hash.ACTIVATE_INTERIOR_ENTITY_SET, num2, "Room_Blocker");
			officeInterior = num2;
			cashStage = -1;
			ApplyOfficeCash(num2, OfficeCashStage(long.MaxValue, BusinessBank.CeoSafe));

			if (BusinessKit.SetsChanged(num2, "office|" + iplEpoch + "|" + num + "|" + office.PersonalQuarters + "|" + cashStage + "|" + SwagSignature()))
			{
				BusinessKit.RefreshIfLoaded(num2, "office 2");
				GssiLog.Write("office: sets changed - refresh");
			}
		}
		GssiLog.Write("office enter " + OfficeCatalog.Names[location] + " decor " + OfficeCatalog.DecorSuffix[num] + " interior=" + num2);
		if (num2 == 0)
		{
			Notification.PostTicker("~r~GssiLife:~s~ интерьер офиса не найден", isImportant: true);
		}
		return num2;
	}

	private static int WaitInterior(Vector3 c, int ms)
	{
		int until = Game.GameTime + ms;
		int id = 0;
		while (Game.GameTime < until)
		{
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, c.X, c.Y, c.Z);
			id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, c.X, c.Y, c.Z);
			if (id != 0) break;
			Script.Wait(100);
		}
		return id;
	}

	internal static int OfficeCashStage(long cargoEarned, long currentBalance)
	{
		long num = Math.Min(Math.Max(0L, cargoEarned), Math.Max(0L, currentBalance));
		int i;
		for (i = 0; i < OfficeCashThresholds.Length && num >= OfficeCashThresholds[i]; i++)
		{
		}
		return i;
	}

	private bool InOfficeInterior(Ped me)
	{
		return officeInterior != 0 && Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me) == officeInterior;
	}

	private void RefreshOfficeCash()
	{

		if (officeInterior != 0 && !InOfficeInterior(Game.Player.Character))
		{
			int num = OfficeCashStage(long.MaxValue, BusinessBank.CeoSafe);
			string text = SwagSignature();
			if (num != cashStage || text != swagApplied)
			{
				ApplyOfficeCash(officeInterior, num);
				BusinessKit.RefreshIfLoaded(officeInterior, "office cash");
			}
		}
	}

	private string SwagSignature()
	{
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < 11; i++)
		{
			stringBuilder.Append(CargoCore.GoodsLevel(stateRef, i));
		}
		return stringBuilder.ToString();
	}

	private void ApplySwag(int interior)
	{
		int num = 0;
		foreach (KeyValuePair<string, bool> item in CargoCore.SwagSets(stateRef))
		{
			Function.Call(item.Value ? Hash.ACTIVATE_INTERIOR_ENTITY_SET : Hash.DEACTIVATE_INTERIOR_ENTITY_SET, interior, item.Key);
			if (item.Value)
			{
				num++;
			}
		}
		swagApplied = SwagSignature();
		GssiLog.Write("office: trophies " + num + "/42 levels " + swagApplied);
	}

	private void ApplyOfficeCash(int interior, int stage)
	{
		ApplySwag(interior);
		cashStage = Math.Max(0, Math.Min(24, stage));
		for (int i = 1; i <= 24; i++)
		{
			Function.Call((i <= cashStage) ? Hash.ACTIVATE_INTERIOR_ENTITY_SET : Hash.DEACTIVATE_INTERIOR_ENTITY_SET, interior, "cash_set_" + i.ToString("00"));
		}
		GssiLog.Write("office: decorative cash stage " + cashStage + "/24");
	}

	private void EnterOffice(BusinessState office, Ped me, Vector3 to)
	{
		if (seated)
		{
			seated = false;
			standRequested = false;
			me.Task.ClearAll();
		}

		StartAudioScene((to == RoofIn[office.Location]) ? "EXEC1_Enter_Office_From_Roof_Scene" : "EXEC1_Enter_Office_From_Ground_Scene");
		Vector3 from = me.Position;
		float fromHeading = me.Heading;
		GTA.UI.Screen.FadeOut(500);
		Script.Wait(600);
		bool moved = false;
		try
		{
			me.IsPositionFrozen = true;
			int id = LoadInterior(office);
			if (id == 0)
			{

				if (me.Position.DistanceTo(from) > 5f) { me.Position = from; me.Heading = fromHeading; }
			}
			else
			{

				moved = BusinessKit.MoveSafe(me, to, -1f, false);
				if (!moved && me.Position.DistanceTo(from) > 5f) { me.Position = from; me.Heading = fromHeading; }
			}
			if (moved)
			{
				inside = true;
				enteringOffice = true;
				try
				{
					me.IsPositionFrozen = true;
					SpawnAssistant(office);
					int until = Game.GameTime + 5000;
					while (Game.GameTime < until && !(Function.Call<bool>(Hash.IS_INTERIOR_READY, officeInterior != 0 ? officeInterior : id)
						&& Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me)))
					{
						Function.Call(Hash.REQUEST_COLLISION_AT_COORD, to.X, to.Y, to.Z);
						Script.Wait(50);
					}
				}
				finally { enteringOffice = false; }
			}
			else
			{
				GssiLog.Write("office: enter failed - player not moved");
				Notification.PostTicker("~r~GssiLife:~s~ офис не прогрузился, попробуйте ещё раз", isImportant: true);
			}
		}
		finally
		{
			me.IsPositionFrozen = false;
			Script.Wait(300);
			GTA.UI.Screen.FadeIn(600);
		}
	}

	private bool enteringOffice;

	private void StartAudioScene(string name)
	{
		if (audioScene != null && audioScene != name)
		{
			Function.Call(Hash.STOP_AUDIO_SCENE, audioScene);
		}
		if (!Function.Call<bool>(Hash.IS_AUDIO_SCENE_ACTIVE, name))
		{
			Function.Call(Hash.START_AUDIO_SCENE, name);
		}
		audioScene = name;

		audioSceneStopAt = Game.GameTime + 2500;
		GssiLog.Write("office: audio scene " + name);
	}

	private void TickAudioScene()
	{
		if (audioScene != null && Game.GameTime >= audioSceneStopAt)
		{
			if (Function.Call<bool>(Hash.IS_AUDIO_SCENE_ACTIVE, audioScene))
			{
				Function.Call(Hash.STOP_AUDIO_SCENE, audioScene);
			}
			audioScene = null;
		}
	}

	private void Teleport(Ped me, Vector3 to, float heading)
	{
		GTA.UI.Screen.FadeOut(400);
		Script.Wait(500);
		SafeMove.Exit(me, to);
		Script.Wait(300);
		GTA.UI.Screen.FadeIn(500);
	}

	private static void LoadDict(string d)
	{
		Function.Call(Hash.REQUEST_ANIM_DICT, d);
		int num = Game.GameTime + 3000;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, d) && Game.GameTime < num)
		{
			Script.Wait(0);
		}
	}

	private static Prop MakeChair(Vector3 pos, float rotZ)
	{
		Model model = new Model("ex_prop_offchair_exec_02");
		if (!model.IsInCdImage || !model.Request(3000))
		{
			GssiLog.Write("chair model missing");
			return null;
		}
		float groundHeight = World.GetGroundHeight(new Vector3(pos.X, pos.Y, pos.Z + 0.8f));
		float num = pos.Z;
		if (groundHeight > pos.Z - 2.5f && groundHeight < pos.Z + 0.8f)
		{
			num = groundHeight;
		}
		model.GetDimensions(out var min, out var _);
		Vector3 position = new Vector3(pos.X, pos.Y, num - min.Z);
		GssiLog.Write("chair data z=" + pos.Z.ToString("0.00") + " floor z=" + num.ToString("0.00") + " min z=" + min.Z.ToString("0.00") + " origin z=" + position.Z.ToString("0.00"));
		Prop prop = World.CreateProp(model, position, new Vector3(0f, 0f, rotZ), dynamic: true, placeOnGround: false);
		model.MarkAsNoLongerNeeded();
		if (prop != null)
		{
			prop.Position = position;
			prop.Rotation = new Vector3(0f, 0f, rotZ);
			prop.IsPositionFrozen = true;
		}
		return prop;
	}

	private static bool FindSetChair(Vector3 near, ref Vector3 at, ref float rotZ)
	{
		Prop prop = null;
		float num = 4f;
		string[] setChairModels = SetChairModels;
		foreach (string text in setChairModels)
		{
			int num2 = Function.Call<int>(Hash.GET_HASH_KEY, text);
			int num3 = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, near.X, near.Y, near.Z, 4f, num2, false, false, false);
			if (num3 == 0)
			{
				continue;
			}
			Prop prop2 = Entity.FromHandle(num3) as Prop;
			if (!(prop2 == null) && prop2.Exists())
			{
				float num4 = prop2.Position.DistanceTo(near);
				if (num4 < num)
				{
					num = num4;
					prop = prop2;
				}
			}
		}
		if (prop == null)
		{
			return false;
		}
		at = prop.Position;
		rotZ = prop.Rotation.Z;
		return true;
	}

	private static Prop MakeChairExact(Vector3 at, float rotZ, string model = null)
	{
		Model model2 = new Model(model ?? "ex_prop_offchair_exec_02");
		if (!model2.IsInCdImage || !model2.Request(3000))
		{
			return null;
		}
		Prop prop = World.CreateProp(model2, at, new Vector3(0f, 0f, rotZ), dynamic: true, placeOnGround: false);
		model2.MarkAsNoLongerNeeded();
		if (prop != null)
		{
			prop.Position = at;
			prop.Rotation = new Vector3(0f, 0f, rotZ);
			prop.IsPositionFrozen = true;
		}
		return prop;
	}

	internal static bool OnlinePose(int loc, int role, out Vector3 pos, out float heading)
	{
		pos = Vector3.Zero;
		heading = 0f;
		OutputArgument outputArgument = new OutputArgument();
		OutputArgument outputArgument2 = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_BASE_ELEMENT_LOCATION_FROM_METADATA_BLOCK, outputArgument, outputArgument2, role, 6))
		{
			return false;
		}
		Vector3 result = outputArgument.GetResult<Vector3>();
		Vector3 result2 = outputArgument2.GetResult<Vector3>();
		if (float.IsNaN(result.X) || result == Vector3.Zero)
		{
			return false;
		}
		Vector3 v = result - OfficeAnchor[0];
		v = RotZ(v, 0f - OfficeAnchorHeading[0]);
		v = RotZ(v, OfficeAnchorHeading[loc]);
		pos = OfficeAnchor[loc] + v;
		for (heading = result2.Z + (OfficeAnchorHeading[loc] - OfficeAnchorHeading[0]); heading > 180f; heading -= 360f)
		{
		}
		while (heading < -180f)
		{
			heading += 360f;
		}
		return true;
	}

	internal static Vector3 OnlineRotation(int loc, int role)
	{
		OutputArgument outputArgument = new OutputArgument();
		OutputArgument outputArgument2 = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_BASE_ELEMENT_LOCATION_FROM_METADATA_BLOCK, outputArgument, outputArgument2, role, 6))
		{
			return Vector3.Zero;
		}
		Vector3 result = outputArgument2.GetResult<Vector3>();
		return new Vector3(result.X, result.Y, result.Z + (OfficeAnchorHeading[loc] - OfficeAnchorHeading[0]));
	}

	private static Vector3 RotZ(Vector3 v, float deg)
	{
		double num = (double)deg * Math.PI / 180.0;
		double num2 = Math.Cos(num);
		double num3 = Math.Sin(num);
		return new Vector3((float)((double)v.X * num2 - (double)v.Y * num3), (float)((double)v.X * num3 + (double)v.Y * num2), v.Z);
	}

	private void SpawnAssistant(BusinessState office)
	{
		ShowAssistantBlip(office.Location);
		int location = office.Location;
		int num = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, Centre[location].X, Centre[location].Y, Centre[location].Z);
		Vector3 at = Desk[location];
		Vector3 at2 = PaChair[location];
		float rotZ = CeoChairRot[location];
		float rotZ2 = PaChairRot[location];
		bool flag = false;
		bool flag2 = false;
		bool chairsTouched = false;
		if (chairCache.TryGetValue(location, out Vector3[] cached))
		{
			at = cached[0];
			rotZ = cached[1].X;
			at2 = cached[2];
			rotZ2 = cached[3].X;
			flag = true;
			flag2 = true;
		}
		else if (num != 0 && (enteringOffice || !InOfficeInterior(Game.Player.Character)) && (ceoChair == null || !ceoChair.Exists() || paChair == null || !paChair.Exists()))
		{
			chairsTouched = true;
			Function.Call(Hash.ACTIVATE_INTERIOR_ENTITY_SET, num, "office_chairs");
			Function.Call(Hash.REFRESH_INTERIOR, num);
			int num2 = Game.GameTime + 2500;
			while (Game.GameTime < num2 && (!flag || !flag2))
			{
				if (!flag)
				{
					flag = FindSetChair(Desk[location], ref at, ref rotZ);
				}
				if (!flag2)
				{
					flag2 = FindSetChair(PaChair[location], ref at2, ref rotZ2);
				}
				if (!flag || !flag2)
				{
					Script.Wait(100);
				}
			}
			GssiLog.Write("office: set chairs ceo " + (flag ? string.Concat(at, " r ", rotZ) : "not found") + " | pa " + (flag2 ? string.Concat(at2, " r ", rotZ2) : "not found"));
			if (!flag2)
			{
				Prop[] nearbyProps = World.GetNearbyProps(PaPos[location], 6f);
				foreach (Prop prop in nearbyProps)
				{
					if (prop != null && prop.Exists())
					{
						GssiLog.Write(string.Concat("office: near reception model ", prop.Model.Hash, " at ", prop.Position, " r ", prop.Rotation.Z.ToString("0.0")));
					}
				}
			}
		}
		if (chairsTouched)
		{
			Function.Call(Hash.DEACTIVATE_INTERIOR_ENTITY_SET, num, "office_chairs");
			Function.Call(Hash.REFRESH_INTERIOR, num);
			if (flag && flag2)
			{
				chairCache[location] = new Vector3[] { at, new Vector3(rotZ, 0f, 0f), at2, new Vector3(rotZ2, 0f, 0f) };
			}
		}
		if (ceoChair == null || !ceoChair.Exists())
		{
			ceoChair = (flag ? MakeChairExact(at, rotZ) : MakeChair(Desk[location], CeoChairRot[location]));
		}
		Vector3 pos;
		float heading;
		bool flag3 = OnlinePose(location, 629, out pos, out heading);
		Vector3 pos2;
		float heading2;
		bool flag4 = OnlinePose(location, 863, out pos2, out heading2);
		GssiLog.Write("office: online pose pa " + (flag3 ? string.Concat(pos, " h ", heading) : "n/a") + " | chair " + (flag4 ? string.Concat(pos2, " h ", heading2) : "n/a"));
		if (paChair == null || !paChair.Exists())
		{
			if (flag4)
			{
				int num3 = Function.Call<int>(Hash.GET_HASH_KEY, "ex_prop_offchair_exec_03");
				Function.Call(Hash.CREATE_MODEL_HIDE_EXCLUDING_SCRIPT_OBJECTS, pos2.X, pos2.Y, pos2.Z, 2f, num3, false);
				paChair = MakeChairExact(pos2, heading2, "ex_prop_offchair_exec_03");
			}
			else
			{
				paChair = (flag2 ? MakeChairExact(at2, rotZ2) : MakeChair(PaChair[location], PaChairRot[location]));
			}
		}
		SpawnBoardChairs(location);
		PlaceLounge(location, office.InteriorStyle);
		if (boardSeatPos != null)
		{
			InteriorLifeSpots.StartOffice(life, boardSeatPos, boardSeatHead, lounge);
		}
		if (assistant != null && assistant.Exists())
		{
			return;
		}
		BusinessKit.PurgeModelNear(new string[2] { "mp_m_execpa_01", "mp_f_execpa_01" }, PaPos[location], 40f);
		bool flag5 = office.Staff == 1;
		Model model = new Model(flag5 ? "mp_m_execpa_01" : "mp_f_execpa_01");
		if (!model.Request(3000))
		{
			GssiLog.Write("assistant model not loaded");
			return;
		}
		assistant = World.CreatePed(model, PaPos[location], PaRot[location]);
		model.MarkAsNoLongerNeeded();
		if (assistant == null)
		{
			return;
		}
		assistant.IsPersistent = true;
		assistant.IsInvincible = true;
		assistant.BlockPermanentEvents = true;
		assistant.Position = PaPos[location];
		assistant.Heading = PaRot[location];
		string text = (flag5 ? "anim@amb@office@pa@male@" : "anim@amb@office@pa@female@");
		Vector3 origin;
		float yaw;
		if (OnlinePose(location, 629, out var pos3, out var heading3))
		{
			origin = pos3;
			yaw = heading3;
			LoadDict(text);
		}
		else if (!FindSeatScene(paChair, text, "base_chair", out origin, out yaw))
		{
			assistant.Delete();
			assistant = null;
			GssiLog.Write("office: assistant seating unavailable");
			return;
		}
		int num4 = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, origin.X, origin.Y, origin.Z, 0f, 0f, yaw, 2);
		if (num4 < 0)
		{
			assistant.Delete();
			assistant = null;
			return;
		}
		paOrigin = origin;
		paRotation = yaw;
		paDict = text;
		paScene = num4;
		paIdle = false;
		paNextIdleAt = Game.GameTime + 15000 + paRng.Next(20000);
		Function.Call(Hash.SET_SYNCHRONIZED_SCENE_LOOPED, num4, true);
		assistant.Task.ClearAll();
		if (!Function.Call<bool>(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, paChair, num4, "base_chair", text, 1000f, -2f, 32781, 1000f))
		{
			Function.Call(Hash.SET_ENTITY_COLLISION, paChair, true, true);
			assistant.Delete();
			assistant = null;
			GssiLog.Write("office: assistant chair animation rejected");
		}
		else
		{
			Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, assistant, num4, text, "pa_base", 1000f, -2f, 261, 0, 1000f, 0);
		}
	}

	private void TickAssistantLife()
	{
		if (assistant == null || !assistant.Exists() || paChair == null || !paChair.Exists() || paDict == null)
		{
			return;
		}
		int gameTime = Game.GameTime;
		if (paIdle)
		{
			if (paScene < 0 || !Function.Call<bool>(Hash.IS_SYNCHRONIZED_SCENE_RUNNING, paScene) || !(Function.Call<float>(Hash.GET_SYNCHRONIZED_SCENE_PHASE, paScene) < 0.98f))
			{
				PlayAssistant("pa_base", "base_chair", looped: true);
				paIdle = false;
				paNextIdleAt = gameTime + 20000 + paRng.Next(25000);
			}
		}
		else if (gameTime >= paNextIdleAt)
		{
			char c = (char)(97 + paRng.Next(4));
			PlayAssistant("pa_idle_" + c, "idle_" + c + "_chair", looped: false);
			paIdle = true;
			GssiLog.Write("office: assistant idle " + c + " scene " + paScene + " running=" + Function.Call<bool>(Hash.IS_SYNCHRONIZED_SCENE_RUNNING, paScene));
		}
	}

	private void PlayAssistant(string pedClip, string chairClip, bool looped)
	{
		int num = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, paOrigin.X, paOrigin.Y, paOrigin.Z, 0f, 0f, paRotation, 2);
		if (num >= 0)
		{
			Function.Call(Hash.SET_SYNCHRONIZED_SCENE_LOOPED, num, looped);
			Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, paChair, num, chairClip, paDict, 4f, -4f, 32781, 1000f);
			Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, assistant, num, paDict, pedClip, 4f, -4f, 261, 0, 1000f, 0);
			paScene = num;
		}
	}

	private static bool FindSeatScene(Prop chair, string dict, string chairClip, out Vector3 origin, out float yaw)
	{
		origin = Vector3.Zero;
		yaw = 0f;
		if (chair == null || !chair.Exists())
		{
			return false;
		}
		LoadDict(dict);
		if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict) || Function.Call<float>(Hash.GET_ANIM_DURATION, dict, chairClip) <= 0f)
		{
			return false;
		}
		Vector3 vector = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_ROTATION, dict, chairClip, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 2);
		yaw = chair.Rotation.Z - vector.Z;
		Vector3 vector2 = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_POSITION, dict, chairClip, 0f, 0f, 0f, 0f, 0f, yaw, 0f, 2);
		origin = chair.Position - vector2;
		GssiLog.Write("office: seat anchor " + origin);
		return true;
	}

	private void ShowAssistantBlip(int loc)
	{
		if (!(assistantBlip != null) || !assistantBlip.Exists())
		{
			assistantBlip = BlipReg.Make(AssistantBlipAt[loc]);
			assistantBlip.Sprite = BlipSprite.Concierge;
			assistantBlip.Name = GameText("OFF_ASS_BLIP", "Помощник");
			assistantBlip.IsShortRange = true;
		}
	}

	private void DespawnAssistant()
	{
		if (assistantBlip != null && assistantBlip.Exists())
		{
			assistantBlip.Delete();
		}
		assistantBlip = null;
		if (assistant != null && assistant.Exists())
		{
			assistant.Delete();
		}
		assistant = null;
		paGreeted = false;
		ResetScreens();
		if (paChair != null && paChair.Exists())
		{
			paChair.Delete();
		}
		if (ceoChair != null && ceoChair.Exists())
		{
			ceoChair.Delete();
		}
		paChair = null;
		ceoChair = null;
		DespawnBoardChairs();
	}

	private int PlayBoss(Ped me, int loc, string clip)
	{
		int num = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, sceneOrigin.X, sceneOrigin.Y, sceneOrigin.Z, 0f, 0f, sceneRot, 2);
		Function.Call(Hash.SET_SYNCHRONIZED_SCENE_HOLD_LAST_FRAME, num, true);
		Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, me, num, "anim@amb@office@boss@male@", clip, 8f, -8f, 1028, 0, 1000f, 0);
		if (ceoChair != null && ceoChair.Exists())
		{
			Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, ceoChair, num, clip + "_chair", "anim@amb@office@boss@male@", 4f, -4f, 0, 1000f);
		}
		return num;
	}

	private bool WaitScene(int scene, int maxMs, float targetPhase = 0.98f)
	{
		int num = Game.GameTime + maxMs;
		if (scene < 0)
		{
			return false;
		}
		while (Game.GameTime < num)
		{
			if (Function.Call<float>(Hash.GET_SYNCHRONIZED_SCENE_PHASE, scene) >= targetPhase)
			{
				return true;
			}
			Script.Wait(0);
		}
		return false;
	}

	private void SitAndOpen(BusinessState office, Ped me)
	{
		if (Securo == null)
		{
			OpenPc(office);
			return;
		}
		int location = office.Location;
		if (!FindSeatScene(ceoChair, "anim@amb@office@boss@male@", "enter_chair", out sceneOrigin, out sceneRot))
		{
			Notification.PostTicker("GssiLife: не удалось найти кресло для посадки.", isImportant: true);
			return;
		}
		int scene = PlayBoss(me, location, "enter");
		if (!WaitScene(scene, 6500, 0.95f))
		{
			me.Task.ClearAll();
			GssiLog.Write("office: enter scene did not reach transition");
			return;
		}
		if (!WaitScene(PlayBoss(me, location, "computer_enter"), 4500, 0.53f))
		{
			me.Task.ClearAll();
			GssiLog.Write("office: computer_enter scene did not reach activation");
			return;
		}
		GssiLog.Write("office: full enter animation complete player z=" + me.Position.Z.ToString("0.00"));
		seated = true;
		standRequested = false;
		GssiLog.Write("office: seated at desk");
		Securo.Open(stateRef, Street[location].X, Street[location].Y, delegate
		{
			StandUp(Game.Player.Character);
		});
	}

	private void StandUp(Ped me)
	{
		if (seated)
		{
			BusinessState businessState = Owned(stateRef);
			seated = false;
			if (businessState != null && me != null && me.Exists())
			{
				int location = businessState.Location;
				int scene = PlayBoss(me, location, "computer_exit");
				WaitScene(scene, 4500);
				int scene2 = PlayBoss(me, location, "exit");
				WaitScene(scene2, 6500);
			}
			me.Task.ClearAll();
		}
	}

	private void UpdateFee()
	{
		int gameTime = Game.GameTime;
		if (lastFeeAt < 0 || gameTime < lastFeeAt)
		{
			lastFeeAt = gameTime;
		}
		else if (gameTime - lastFeeAt >= 2880000)
		{
			lastFeeAt = gameTime;
			Game.Player.Money = Math.Max(0, Game.Player.Money - 800);
			GssiLog.Write("office daily fee -" + 800L);
		}
	}

	private static Vector3 BedAt(int loc)
	{
		if (Bed[loc].HasValue) return Bed[loc].Value;
		Vector3 v = Bed[0].Value - OfficeAnchor[0];
		v = RotZ(v, OfficeAnchorHeading[loc] - OfficeAnchorHeading[0]);
		return OfficeAnchor[loc] + v;
	}

	private void Sleep(Ped me)
	{
		GTA.UI.Screen.FadeOut(800);
		Script.Wait(900);
		World.CurrentTimeOfDay = World.CurrentTimeOfDay.Add(TimeSpan.FromHours(6.0));
		me.Health = me.MaxHealth;
		Script.Wait(500);
		GTA.UI.Screen.FadeIn(800);
		Notification.PostTicker("Вы отдохнули.", isImportant: true);
	}

	public void OpenRenovation(PlayerState s)
	{
		stateRef = s;
		BusinessState businessState = Owned(s);
		if (businessState == null)
		{
			Notification.PostTicker("Сначала купите офис.", isImportant: true);
		}
		else
		{
			OpenPc(businessState);
		}
	}

	private void OpenPc(BusinessState office)
	{
		ClosePc();
		pc.Clear();
		pcLook.Clear();
		pcRooms.Clear();
		pcGarage.Clear();
		pc.Name = OfficeCatalog.Names[office.Location];
		pc.AddSubMenu(pcLook);
		pc.AddSubMenu(pcRooms);
		pc.AddSubMenu(pcGarage);
		pcTarget = pcLook;
		NativeItem nativeItem = new NativeItem("Помощник", "Сменить помощника (сейчас " + ((office.Staff == 1) ? "мужчина" : "женщина") + ").");
		nativeItem.AltTitle = "$" + 150000L.ToString("N0");
		nativeItem.Activated += delegate
		{
			if ((long)Game.Player.Money < 150000L)
			{
				Notification.PostTicker("~r~Не хватает денег.", isImportant: true);
			}
			else
			{
				Game.Player.Money -= 150000;
				office.Staff = ((office.Staff != 1) ? 1 : 0);
				save();
				DespawnAssistant();
				SpawnAssistant(office);
				ClosePc();
			}
		};
		pcTarget.Add(nativeItem);
		bool flag = string.IsNullOrEmpty(OrgName);
		long namePrice = (flag ? 0 : 50000);
		NativeItem nativeItem2 = new NativeItem("Название", (flag ? "Первый раз бесплатно" : ("Смена — $" + 50000L.ToString("N0"))) + ". Появится на табличке в офисе." + (flag ? "" : (" Сейчас: " + OrgName + ".")));
		nativeItem2.AltTitle = ((namePrice == 0) ? "бесплатно" : ("$" + namePrice.ToString("N0")));
		nativeItem2.Activated += delegate
		{
			if (Game.Player.Money < namePrice)
			{
				Notification.PostTicker("~r~Не хватает денег.", isImportant: true);
			}
			else
			{
				ClosePc();
				TextInput.Ask(OrgName, 15, delegate(string userInput)
				{
				if (string.IsNullOrEmpty(userInput) || userInput.Trim().Length == 0)
				{
					pc.Visible = true;
				}
				else
				{
					Game.Player.Money -= (int)namePrice;
					stateRef.Data["office.orgname"] = userInput.Trim();
					save();
					orgStage = 0;
					GssiLog.Write("office: organisation name '" + userInput.Trim() + "' paid " + namePrice);
					Notification.PostTicker("Организация теперь называется ~y~" + userInput.Trim(), isImportant: true);
					OpenPc(office);
				}
				});
			}
		};
		pcTarget.Add(nativeItem2);
		NativeListItem<object> font = new NativeListItem<object>("Шрифт названия", "Входит в смену названия", Values(Fonts));
		font.SelectedIndex = Math.Max(0, Math.Min(12, OrgFont));
		font.ItemChanged += delegate
		{
			stateRef.Data["office.orgfont"] = font.SelectedIndex.ToString();
			save();
			orgStage = 0;
		};
		font.Enabled = !flag;
		pcTarget.Add(font);
		NativeListItem<object> color = new NativeListItem<object>("Цвет названия", "Входит в смену названия", Values(Colors));
		color.SelectedIndex = Math.Max(0, Math.Min(7, OrgColor));
		color.ItemChanged += delegate
		{
			stateRef.Data["office.orgcolor"] = color.SelectedIndex.ToString();
			save();
			orgStage = 0;
		};
		color.Enabled = !flag;
		pcTarget.Add(color);
		pcTarget = pcRooms;
		AddExtra(office, "Сейф с деньгами", 1, 335000L);
		AddExtra(office, "Шкафчик для оружия", 2, 520000L);
		if (!office.PersonalQuarters)
		{
			NativeItem nativeItem3 = new NativeItem("Жилая комната", "Добавить жилое помещение в офис.");
			nativeItem3.AltTitle = "$" + 795000L.ToString("N0");
			nativeItem3.Activated += delegate
			{
				if ((long)Game.Player.Money < 795000L)
				{
					Notification.PostTicker("~r~Не хватает денег.", isImportant: true);
				}
				else
				{
					Game.Player.Money -= 795000;
					office.PersonalQuarters = true;
					office.PaidPrice += 795000L;
					save();
					ClosePc();
					if (officeInterior != 0)
					{

						Ped meQ = Game.Player.Character;
						BusinessKit.ReloadInPlace("office", meQ, Street[office.Location], () =>
						{
							Function.Call(Hash.DEACTIVATE_INTERIOR_ENTITY_SET, officeInterior, "Room_Blocker");
							return officeInterior;
						});
					}
					QueuePaLine("EXECPA_ADDQUARTERS");
				}
			};
			pcTarget.Add(nativeItem3);
		}
		pcTarget = pcGarage;
		AddGaragePurchases(office);
		pc.Visible = true;
	}

	private int GarageSetting(string key)
	{
		string value;
		int result;
		return (!stateRef.Data.TryGetValue("office.garage." + key, out value) || !int.TryParse(value, out result)) ? 1 : result;
	}

	private void ApplyGarageStyle(int module)
	{
		garageInterior.ApplyStyle(module, Math.Max(1, Math.Min(4, GarageSetting("decor"))), Math.Max(1, Math.Min(9, GarageSetting("lighting"))), Math.Max(1, Math.Min(9, GarageSetting("numbering"))));
	}

	private void AddGarageStyle(string title, string key, int count, long[] prices)
	{
		object[] array = new object[count];
		int num = Math.Max(1, Math.Min(count, GarageSetting(key)));
		for (int i = 0; i < count; i++)
		{
			array[i] = ((key == "decor") ? GarageDecorNames[i] : ("Вариант " + (i + 1))) + ((i + 1 == num) ? " (сейчас)" : (" — $" + prices[i].ToString("N0")));
		}
		NativeListItem<object> item = new NativeListItem<object>(title, "Enter — купить выбранный вариант.", array);
		item.SelectedIndex = num - 1;
		item.Activated += delegate
		{
			int num2 = item.SelectedIndex + 1;
			if (num2 != GarageSetting(key))
			{
				long num3 = prices[num2 - 1];
				if (Game.Player.Money < num3)
				{
					Notification.PostTicker("~r~Не хватает денег.", isImportant: true);
				}
				else
				{
					int money = Game.Player.Money;
					string value;
					bool flag = stateRef.Data.TryGetValue("office.garage." + key, out value);
					Game.Player.Money = (int)(money - num3);
					stateRef.Data["office.garage." + key] = num2.ToString();
					try
					{
						save();
					}
					catch (Exception ex)
					{
						Game.Player.Money = money;
						if (flag)
						{
							stateRef.Data["office.garage." + key] = value;
						}
						else
						{
							stateRef.Data.Remove("office.garage." + key);
						}
						GssiLog.Write("office garage style save: " + ex.Message);
						return;
					}
					ClosePc();
					Notification.PostTicker(title + ": вариант " + num2 + ". Изменения видны в гараже.", isImportant: true);
				}
			}
		};
		pcTarget.Add(item);
	}

	private void AddGaragePurchases(BusinessState office)
	{
		int location = office.Location;
		OfficeGarageState garages = new OfficeGarageState(stateRef, location);
		for (int i = 0; i < 3; i++)
		{
			int module = i;
			int price = OfficeGarageCatalog.ModulePrice(module);
			string text = "Гараж CEO " + (module + 1);
			if (garages.OwnsModule(module))
			{
				pcTarget.Add(new NativeItem(text, "Машин: " + garages.CountOccupied(module) + "/20")
				{
					AltTitle = "куплен",
					Enabled = false
				});
				continue;
			}
			NativeItem nativeItem = new NativeItem(text, "Купить этот гараж.");
			nativeItem.AltTitle = "$" + price.ToString("N0");
			nativeItem.Enabled = garages.CanPurchase(module);
			nativeItem.Activated += delegate
			{
				if (Owned(stateRef) == office && office.Location == location && garages.CanPurchase(module))
				{
					int money2 = Game.Player.Money;
					if (money2 < price)
					{
						Notification.PostTicker("~r~Не хватает денег.", isImportant: true);
					}
					else if (garages.MarkPurchased(module))
					{
						QueuePaLine("EXECPA_GARAGE");
						Game.Player.Money = money2 - price;
						try
						{
							save();
						}
						catch (Exception ex2)
						{
							garages.RollbackPurchase(module);
							Game.Player.Money = money2;
							GssiLog.Write("office garage purchase failed: " + ex2.Message);
							Notification.PostTicker("~r~Не удалось сохранить покупку гаража.", isImportant: true);
							return;
						}
						OpenPc(office);
					}
				}
			};
			pcTarget.Add(nativeItem);
		}
		if (garages.OwnsModule(0))
		{
			AddGarageStyle("Оформление гаража", "decor", 4, GarageDecorPrice);
			AddGarageStyle("Освещение гаража", "lighting", 9, GarageLightingPrice);
			AddGarageStyle("Номера этажей", "numbering", 9, GarageNumberingPrice);
		}
		NativeItem nativeItem2 = new NativeItem("Мастерская CEO", garages.OwnsWorkshop ? "Мастерская уже куплена." : "Купить мастерскую (нужен первый гараж).");
		nativeItem2.AltTitle = garages.OwnsWorkshop ? "куплена" : ("$" + 900000L.ToString("N0"));
		nativeItem2.Enabled = garages.OwnsModule(0) && !garages.OwnsWorkshop;
		nativeItem2.Activated += delegate
		{
			if (Owned(stateRef) == office && office.Location == location)
			{
				int money = Game.Player.Money;
				int num = 900000;
				if (money < num)
				{
					Notification.PostTicker("~r~Не хватает денег.", isImportant: true);
				}
				else if (garages.TryPurchaseWorkshop())
				{
					QueuePaLine("EXECPA_MODSHOP");
					Game.Player.Money = money - num;
					try
					{
						save();
					}
					catch (Exception ex)
					{
						garages.RollbackWorkshopPurchase();
						Game.Player.Money = money;
						GssiLog.Write("office workshop purchase failed: " + ex.Message);
						Notification.PostTicker("~r~Не удалось сохранить покупку мастерской.", isImportant: true);
						return;
					}
					OpenPc(office);
				}
			}
		};
		pcTarget.Add(nativeItem2);
	}

	private void AddExtra(BusinessState office, string title, int bit, long price)
	{
		if ((office.SecurityLevel & bit) != 0)
		{
			pcTarget.Add(new NativeItem(title, "Уже установлено.")
			{
				AltTitle = "есть",
				Enabled = false
			});
			return;
		}
		NativeItem nativeItem = new NativeItem(title, "Купить и установить в офисе.");
		nativeItem.AltTitle = "$" + price.ToString("N0");
		nativeItem.Activated += delegate
		{
			if (Game.Player.Money < price)
			{
				Notification.PostTicker("~r~Не хватает денег.", isImportant: true);
			}
			else
			{
				Game.Player.Money -= (int)price;
				office.SecurityLevel |= bit;
				office.PaidPrice += price;
				save();
				ClosePc();
				QueuePaLine((bit == 1) ? "EXECPA_ADDSAFE" : "EXECPA_ADDLOCKER");
				Notification.PostTicker(title + " установлен.", isImportant: true);
			}
		};
		pcTarget.Add(nativeItem);
	}

	private static object[] Values(string[] v)
	{
		object[] array = new object[v.Length];
		for (int i = 0; i < v.Length; i++)
		{
			array[i] = v[i];
		}
		return array;
	}

	private void ShowDesk(BusinessState office)
	{
		if (!deskAdded)
		{
			pool.Add(desk);
			deskAdded = true;
			desk.Closed += delegate
			{
				if (seated && (Securo == null || !Securo.Active) && !openingSub)
				{
					standRequested = true;
				}
			};
		}
		deskOffice = office;
		desk.Clear();
		NativeItem nativeItem = new NativeItem("Особый груз", "Карта складов СекьюроСерв: купить склад, закупить ящики.");
		nativeItem.Activated += delegate
		{
			openingSub = true;
			desk.Visible = false;
			openingSub = false;
			Securo.Open(stateRef, Street[office.Location].X, Street[office.Location].Y, null);
		};
		desk.Add(nativeItem);
		NativeItem nativeItem2 = new NativeItem("Машины на экспорт", "Груз-автомобили (Import/Export): склад автомобилей, поиск машины для угона.");
		nativeItem2.Activated += delegate
		{
			openingSub = true;
			desk.Visible = false;
			openingSub = false;
			if (OpenVehicleCargo != null)
			{
				OpenVehicleCargo();
			}
		};
		desk.Add(nativeItem2);
		NativeItem nativeItem3 = new NativeItem("Склады списком", "Те же склады особого груза в виде списка.");
		nativeItem3.Activated += delegate
		{
			openingSub = true;
			desk.Visible = false;
			openingSub = false;
			if (OpenCargo != null)
			{
				OpenCargo();
			}
		};
		desk.Add(nativeItem3);
		NativeItem nativeItem4 = new NativeItem("Управление офисом", "Помощник, название, сейф, шкафчик, жильё, гаражи.");
		nativeItem4.Activated += delegate
		{
			openingSub = true;
			desk.Visible = false;
			openingSub = false;
			OpenPc(office);
		};
		desk.Add(nativeItem4);
		NativeItem nativeItem5 = new NativeItem("Встать из-за стола", "Выйти из-за компьютера.");
		nativeItem5.Activated += delegate
		{
			standRequested = true;
			openingSub = true;
			desk.Visible = false;
			openingSub = false;
		};
		desk.Add(nativeItem5);
		desk.Visible = true;
	}

	private bool DeskTick(Ped me)
	{
		if (!seated)
		{
			return false;
		}
		if (Securo != null && Securo.Active)
		{
			if (me.IsDead || !inside)
			{
				Securo.Close();
				return true;
			}
			Securo.Tick();
			return true;
		}
		return true;
	}

	private static string PaText(string label, string fallback)
	{
		return GameText(label, fallback);
	}

	private void PaSay(string context)
	{
		if (!(assistant == null) && assistant.Exists() && Game.GameTime >= paSpeechAt)
		{
			string text = ((assistant.Model.Hash == new Model(PedHash.ExecutivePAMale01).Hash) ? "EXECPA_MALE" : "EXECPA_FEMALE");
			Function.Call(Hash.PLAY_PED_AMBIENT_SPEECH_WITH_VOICE_NATIVE, assistant, context, text, "SPEECH_PARAMS_FORCE", false);
			paSpeechAt = Game.GameTime + 2500;
			GssiLog.Write("office: assistant says " + context);
		}
	}

	private void PaLine(string root)
	{
		if (!(assistant == null) && assistant.Exists())
		{
			bool flag = assistant.Model.Hash == new Model(PedHash.ExecutivePAMale01).Hash;
			if (Dialogue.Say(assistant, flag ? 3 : 2, flag ? "EXECPA_MALE" : "EXECPA_FEMALE", "EXCPAAU", root + (flag ? "M" : "F")))
			{
				paSpeechAt = Game.GameTime + 2500;
				GssiLog.Write("office: assistant line " + root);
			}
		}
	}

	internal void QueuePaLine(string context)
	{
		pendingPaLine = context;
	}

	private void TickAssistantSpeech(Ped me)
	{
		if (assistant == null || !assistant.Exists())
		{
			paGreeted = false;
			return;
		}
		float num = me.Position.DistanceTo(assistant.Position);
		if (!paGreeted && num < 6f)
		{
			paGreeted = true;
			PaSay(pendingPaLine ?? "EXECPA_GREET");
			pendingPaLine = null;
			paChatAt = Game.GameTime + 60000 + paRng.Next(60000);
		}
		else if (paGreeted && Game.GameTime > paChatAt && num > 4f && num < 15f)
		{
			if (paRng.Next(2) == 0)
			{
				PaLine("EXCPA_IDLE");
			}
			else
			{
				PaSay("EXECPA_CHATPHONE");
			}
			paChatAt = Game.GameTime + 90000 + paRng.Next(90000);
		}
	}

	private void OpenAssistant(BusinessState office)
	{
		if (!paAdded)
		{
			pool.Add(paMenu);
			paAdded = true;
		}
		paMenu.Clear();
		paMenu.BannerText.Text = "";
		paMenu.Name = PaText((office.Staff == 1) ? "OF_PA_MENUT_1" : "OF_PA_MENUT_1F", "EXECUTIVE ASSISTANT SERVICES");
		if (pvMenu == null)
		{
			pvMenu = new NativeMenu("", PaText("OF_PA_MENUT_3", "PERSONAL VEHICLE"));
			pool.Add(pvMenu);
		}
		pvMenu.Clear();
		OfficeGarageState officeGarageState = new OfficeGarageState(stateRef, office.Location);
		int num = 0;
		for (int k = 0; k < 3; k++)
		{
			if (!officeGarageState.OwnsModule(k))
			{
				continue;
			}
			for (int l = 0; l < 20; l++)
			{
				if (officeGarageState.TryReadVehicle(k, l, out var vehicle))
				{
					int selectedModule = k;
					int selectedSlot = l;
					VehicleSnapshot selectedVehicle = vehicle;
					string text = Function.Call<string>(Hash.GET_DISPLAY_NAME_FROM_VEHICLE_MODEL, vehicle.ModelHash);
					string text2 = (string.IsNullOrEmpty(text) ? "машина" : Game.GetLocalizedString(text));
					if (string.IsNullOrEmpty(text2) || text2 == "NULL")
					{
						text2 = "машина";
					}
					NativeItem nativeItem = new NativeItem(text2, PaText("OF_PA_MEN_PV_D1", "Select a Personal Vehicle to exit the office with.") + " (" + GameText("MP_PROP_OFFG" + (k + 1), "Гараж CEO " + (k + 1)) + ", место " + (l + 1) + ")");
					nativeItem.Activated += delegate
					{
						pvMenu.Visible = false;
						PaLine("EXCPA_PPERS");
						DeliverOfficeGarageCar(office, selectedModule, selectedSlot, selectedVehicle);
					};
					pvMenu.Add(nativeItem);
					num++;
				}
			}
		}
		NativeSubmenuItem nativeSubmenuItem = paMenu.AddSubMenu(pvMenu, PaText("OF_PA_MENUI_2", "Personal Vehicle"));
		nativeSubmenuItem.Description = PaText("OF_PA_MEN_PV_D1", "Select a Personal Vehicle to exit the office with.");
		nativeSubmenuItem.Enabled = num > 0;
		NativeItem nativeItem2 = new NativeItem(PaText("OF_PA_MENUI_4", "Snacks"));
		nativeItem2.Activated += delegate
		{
			Game.Player.Character.Health = Game.Player.Character.MaxHealth;
			paMenu.Visible = false;
			PaLine("EXCPA_SNACK");
		};
		paMenu.Add(nativeItem2);
		if (pegMenu == null)
		{
			pegMenu = new NativeMenu("", PaText("OF_PA_MENUT_9", "PEGASUS CONCIERGE"));
			pool.Add(pegMenu);
		}
		pegMenu.Clear();
		if (pegCarsMenu == null)
		{
			pegCarsMenu = new NativeMenu("", "Машины", "Подать машину к выходу из офиса.");
			pegHeliMenu = new NativeMenu("", "Вертолёты", "Подать вертолёт на крышу.");
			pool.Add(pegCarsMenu);
			pool.Add(pegHeliMenu);
		}
		pegCarsMenu.Clear();
		pegHeliMenu.Clear();
		for (int m = 0; m < PegasusCars.Length; m++)
		{
			int j = m;
			NativeItem nativeItem3 = new NativeItem(PegasusCarNames[m], PaText("OF_PA_MEN_VEHD1", "Request a vehicle to exit the office with."));
			nativeItem3.AltTitle = "$" + PegasusCarFee[j].ToString("N0");
			nativeItem3.Activated += delegate
			{
				pegCarsMenu.Visible = false;
				PegasusExit(office, PegasusCars[j], PegasusCarNames[j], PegasusCarFee[j], heli: false);
			};
			pegCarsMenu.Add(nativeItem3);
		}
		for (int m = 0; m < PegasusHelis.Length; m++)
		{
			int i = m;
			NativeItem nativeItem3 = new NativeItem(PegasusHeliNames[m], PaText("OF_PA_MEN_HEL_D", "Request a helicopter to exit the office with."));
			nativeItem3.AltTitle = "$" + PegasusHeliFee[i].ToString("N0");
			nativeItem3.Activated += delegate
			{
				pegHeliMenu.Visible = false;
				PegasusExit(office, PegasusHelis[i], PegasusHeliNames[i], PegasusHeliFee[i], heli: true, i == 6);
			};
			pegHeliMenu.Add(nativeItem3);
		}
		pegMenu.AddSubMenu(pegCarsMenu);
		pegMenu.AddSubMenu(pegHeliMenu);
		paMenu.AddSubMenu(pegMenu, PaText("OF_PA_MENUI_9", "Pegasus Concierge"));
		if (MixedGoodsStatus != null && StartMixedGoods != null)
		{
			string text3 = MixedGoodsStatus();
			NativeItem nativeItem4 = new NativeItem(PaText("OF_PA_MENUI_10", "Export Mixed Goods"), (text3 == null) ? PaText("OF_PA_MEN_MIS1", "Export mixed goods that your Warehouse staff have accrued.") : text3);
			nativeItem4.Enabled = text3 == null;
			nativeItem4.Activated += delegate
			{
				paMenu.Visible = false;
				PaSay("GENERIC_AGREE");
				StartMixedGoods();
			};
			paMenu.Add(nativeItem4);
		}
		if (OpenCeoServices != null)
		{
			NativeItem nativeItem5 = new NativeItem("Услуги CEO", "Машины, личный водитель, вертолёт с пилотом, защита от полиции.");
			nativeItem5.Activated += delegate
			{
				paMenu.Visible = false;
				OpenCeoServices();
			};
			paMenu.Add(nativeItem5);
		}
		paMenu.Visible = true;
		Dialogue.Preload("EXCPAAU");
		PaLine("EXCPA_OFFER");
	}

	private void PegasusExit(BusinessState office, string model, string name, int fee, bool heli, bool flyingBravo = false)
	{
		if (Game.Player.Money < fee)
		{
			PaLine(heli ? "EXCPA_NHELI" : "EXCPA_NPEG");
			Notification.PostTicker("~r~Не хватает денег.", isImportant: true);
			return;
		}
		Model model2 = new Model(model);
		if (!model2.IsInCdImage || !model2.Request(5000))
		{
			Notification.PostTicker("~r~Транспорт недоступен.", isImportant: true);
			return;
		}
		int location = office.Location;
		float heading = 0f;
		Vector3 vector = ((!heli) ? SpawnSpots.Car(Centre[location], out heading) : SpawnSpots.Heli(Centre[location]));
		PaLine(heli ? "EXCPA_PHELI" : "EXCPA_PPEG");
		if (heli)
		{

			StartAudioScene("EXEC1_Exit_Office_In_Heli_Scene");
		}
		GTA.UI.Screen.FadeOut(500);
		Script.Wait(600);
		try
		{
			if (pegasusVehicle != null && pegasusVehicle.Exists() && !Game.Player.Character.IsInVehicle(pegasusVehicle))
			{
				pegasusVehicle.Delete();
			}
			pegasusVehicle = World.CreateVehicle(model2, vector, heading);
			MissionCar.Mark(pegasusVehicle);
			model2.MarkAsNoLongerNeeded();
			if (pegasusVehicle == null || !pegasusVehicle.Exists())
			{
				Notification.PostTicker("~r~Не удалось подать транспорт.", isImportant: true);
				return;
			}
			Game.Player.Money -= fee;
			if (flyingBravo)
			{
				Function.Call(Hash.SET_VEHICLE_LIVERY, pegasusVehicle, 1);
			}
			pegasusVehicle.PlaceOnGround();
			Ped character = Game.Player.Character;
			character.SetIntoVehicle(pegasusVehicle, VehicleSeat.Driver);
			inside = false;
			DespawnAssistant();
			GssiLog.Write("office: pegasus " + model + " at " + vector);
			Notification.PostTicker("Pegasus: " + name + ".", isImportant: true);
		}
		finally
		{
			GTA.UI.Screen.FadeIn(600);
		}
	}

	private void DeliverOfficeGarageCar(BusinessState office, int module, int slot, VehicleSnapshot snapshot)
	{
		OfficeGarageState officeGarageState = new OfficeGarageState(stateRef, office.Location);
		if (!officeGarageState.TryReadVehicle(module, slot, out var vehicle) || vehicle.Serialize() != snapshot.Serialize())
		{
			Notification.PostTicker("~r~Эта машина уже недоступна.", isImportant: true);
			return;
		}
		float heading;
		Vector3 pos = SpawnSpots.Car(Centre[office.Location], out heading);
		Vehicle vehicle2 = snapshot.Spawn(pos, heading);
		if (vehicle2 == null || !vehicle2.Exists())
		{
			Notification.PostTicker("~r~Не удалось подать машину.", isImportant: true);
			return;
		}
		if (!officeGarageState.RemoveVehicle(module, slot))
		{
			vehicle2.Delete();
			Notification.PostTicker("~r~Место гаража изменилось. Откройте меню снова.", isImportant: true);
			return;
		}
		try
		{
			save();
		}
		catch (Exception ex)
		{
			officeGarageState.TryPark(module, slot, snapshot);
			vehicle2.Delete();
			GssiLog.Write("office assistant vehicle delivery failed: " + ex.Message);
			Notification.PostTicker("~r~Не удалось сохранить выдачу машины.", isImportant: true);
			return;
		}
		vehicle2.IsPersistent = false;
		GTA.UI.Screen.FadeOut(500);
		Script.Wait(600);
		try
		{
			Game.Player.Character.SetIntoVehicle(vehicle2, VehicleSeat.Driver);
			inside = false;
			DespawnAssistant();
		}
		finally
		{
			GTA.UI.Screen.FadeIn(600);
		}
		GssiLog.Write("office: exit with CEO garage car " + module + " slot " + slot);
	}

	private void DrawOrgName()
	{
		string orgName = OrgName;
		if (string.IsNullOrEmpty(orgName))
		{
			return;
		}
		switch (orgStage)
		{
		case 0:
			orgMovie = Function.Call<int>(Hash.REQUEST_SCALEFORM_MOVIE, "ORGANISATION_NAME");
			if (!Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_REGISTERED, "prop_ex_office_text"))
			{
				Function.Call(Hash.REGISTER_NAMED_RENDERTARGET, "prop_ex_office_text", 0);
			}
			if (!Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_LINKED, -2082168399))
			{
				Function.Call(Hash.LINK_NAMED_RENDERTARGET, -2082168399);
			}
			orgRt = Function.Call<int>(Hash.GET_NAMED_RENDERTARGET_RENDER_ID, "prop_ex_office_text");
			orgStage = 1;
			break;
		case 1:
			if (Function.Call<bool>(Hash.HAS_SCALEFORM_MOVIE_LOADED, orgMovie))
			{
				Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, orgMovie, "SET_ORGANISATION_NAME");
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_LITERAL_STRING, orgName);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 0);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, OrgColor);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, OrgFont);
				Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
				Function.Call(Hash.SET_SCALEFORM_MOVIE_TO_USE_LARGE_RT, orgMovie, true);
				orgStage = 2;
				GssiLog.Write("office: organisation sign rt=" + orgRt);
			}
			break;
		case 2:
			Function.Call(Hash.SET_TEXT_RENDER_ID, orgRt);
			Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 4);
			Function.Call(Hash.SET_SCRIPT_GFX_DRAW_BEHIND_PAUSEMENU, true);
			Function.Call(Hash.SET_SCRIPT_GFX_ALIGN, 73, 73);
			Function.Call(Hash.DRAW_SCALEFORM_MOVIE, orgMovie, 0.196f, 0.245f, 0.46f, 0.66f, 255, 255, 255, 255, 0);
			Function.Call(Hash.RESET_SCRIPT_GFX_ALIGN);
			Function.Call(Hash.SET_TEXT_RENDER_ID, Function.Call<int>(Hash.GET_DEFAULT_SCRIPT_RENDERTARGET_RENDER_ID));
			break;
		}
	}

	public string Summary(BusinessState b)
	{
		return OfficeCatalog.Decors[Math.Max(0, Math.Min(8, b.InteriorStyle))] + ", помощник: " + ((b.Staff == 1) ? "мужчина" : "женщина");
	}

	public void Cleanup()
	{
		vault.Cleanup();
		CeoCashFloor.Clear();
		shower.Leave();
		bed.Leave();
		if (audioScene != null)
		{
			Function.Call(Hash.STOP_AUDIO_SCENE, audioScene);
			audioScene = null;
		}
		amenities.Cleanup();
		CloseGarageInterior();
		if (blip != null && blip.Exists())
		{
			blip.Delete();
		}
		DespawnAssistant();
		officeInterior = 0;
		cashStage = -1;
	}
}
