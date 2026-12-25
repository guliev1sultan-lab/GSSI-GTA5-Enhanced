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

internal sealed class HangarWorld
{
	private enum RoosterDuty
	{
		AtPost,
		Leaving,
		Away,
		Returning
	}

	internal const int FmCodeBase = 100000;

	private static readonly string[] Mercs = new string[2] { "s_m_y_blackops_01", "s_m_y_blackops_02" };

	private static readonly string[] Gang = new string[3] { "g_m_y_mexgoon_01", "g_m_y_mexgoon_02", "g_m_y_mexgoon_03" };

	private static readonly string[] Lighting = new string[3] { "set_lighting_hangar_a", "set_lighting_hangar_b", "set_lighting_hangar_c" };

	private readonly OfficeGarageInterior interior = new OfficeGarageInterior();

	private readonly HangarScreen screen = new HangarScreen();

	private readonly ChairSeat seat = new ChairSeat();

	private readonly McMissionKit kit = new McMissionKit();

	private readonly List<Prop> crates = new List<Prop>();

	private readonly Random rng = new Random();

	private Ped rooster;

	private RoosterDuty roosterDuty;

	private Vector3 roosterPost;

	private int roosterWalkUntil;

	private int roosterRetryAt;

	private Blip blip;

	private int blipLocation = -1;
	private int blipEntVer = -1;

	private bool inside;

	private int shownCrates = -1;

	private int lastTick = -1;

	private int checkpointMs;

	private int nextDoor;

	private HangarCore.Job job;

	private int jobTick;

	private int waves;

	private int nextWave;

	private Vehicle missionCar;

	private Ped driver;

	private Ped carrier;

	private Prop item;

	private Blip goal;

	private Vector3 target;

	private Vector3 drop;

	private bool spawned;

	private Vector3[] airDrops = new Vector3[0];

	private bool remoteScreen;

	private static readonly Vector3[] WorkerShort = new Vector3[3]
	{
		new Vector3(-1290.644f, -3033.016f, -48.475f),
		new Vector3(-1305.162f, -2996.106f, -48.475f),
		new Vector3(-1291.057f, -3028.476f, -44.077f)
	};

	private static readonly float[] WorkerShortH = new float[3] { -82.75f, 0f, -82.75f };

	private static readonly int[] WorkerShortA = new int[3] { 429, 430, 431 };

	private static readonly Vector3[] WorkerLong = new Vector3[13]
	{
		new Vector3(-1290.579f, -3005.957f, -48.475f),
		new Vector3(-1290.803f, -3002.279f, -48.475f),
		new Vector3(-1299.163f, -3002.279f, -48.475f),
		new Vector3(-1293.241f, -3034.559f, -44.077f),
		new Vector3(-1293.241f, -3034.559f, -44.077f),
		new Vector3(-1289.838f, -3004.281f, -48.475f),
		new Vector3(-1298.972f, -3012.067f, -44.087f),
		new Vector3(-1298.972f, -3012.067f, -44.087f),
		new Vector3(-1299.152f, -3029.902f, -44.077f),
		new Vector3(-1289.838f, -3004.281f, -48.475f),
		new Vector3(-1295.589f, -3034.41f, -48.49f),
		new Vector3(-1305.162f, -2996.106f, -48.475f),
		new Vector3(-1294.724f, -3024.302f, -48.492f)
	};

	private static readonly float[] WorkerLongH = new float[13]
	{
		84f, 119.25f, -117.5f, -90f, -90f, 121.5f, 180f, 180f, -176.26f, 121.5f,
		-86.75f, 0f, 180f
	};

	private static readonly int[] WorkerLongA = new int[13]
	{
		431, 432, 433, 434, 434, 429, 435, 435, 436, 429,
		437, 430, 436
	};

	private Ped worker;

	private Prop workerProp;

	private static readonly Vector3[] AircraftSlot = new Vector3[20]
	{
		new Vector3(-1266.9f, -3035f, -48f),
		new Vector3(-1252.6f, -3028f, -48f),
		new Vector3(-1258.6f, -3032f, -48f),
		new Vector3(-1266.9f, -3022f, -48f),
		new Vector3(-1275.2f, -3032f, -48f),
		new Vector3(-1281.2f, -3028f, -48f),
		new Vector3(-1266.9f, -3019f, -48f),
		new Vector3(-1252.6f, -3011f, -48f),
		new Vector3(-1281.2f, -3011f, -48f),
		new Vector3(-1258.6f, -3004f, -48f),
		new Vector3(-1266.9f, -3002f, -48f),
		new Vector3(-1277.4f, -3004f, -48f),
		new Vector3(-1252.6f, -2991f, -48f),
		new Vector3(-1266.9f, -2984f, -48f),
		new Vector3(-1278.7f, -2990f, -48f),
		new Vector3(-1266.9f, -2985f, -48f),
		new Vector3(-1265.4f, -2981.5f, -48f),
		new Vector3(-1255.6f, -2974f, -48f),
		new Vector3(-1279.2f, -2974f, -48f),
		new Vector3(-1272.478f, -3005.846f, -46.79f)
	};

	private static readonly float[] AircraftSlotH = new float[20]
	{
		10f, 36f, 26f, -8f, -20f, -34f, 2f, 20f, -22f, 16f,
		10f, -25f, 26f, 6f, -40f, -6f, -2f, 38f, -30f, 17.375f
	};

	private static readonly Vector3[] AircraftExit = new Vector3[5]
	{
		new Vector3(-1145.0232f, -3390.3862f, 12.9451f),
		new Vector3(-1374.7026f, -3263.3584f, 12.9448f),
		new Vector3(-2478.3691f, 3262.2566f, 31.8293f),
		new Vector3(-2029.812f, 3141.0208f, 31.8103f),
		new Vector3(-1892.7717f, 3089.299f, 31.8103f)
	};

	private static readonly float[] AircraftExitH = new float[5] { 330.3997f, 330.3995f, 147.9996f, 147.7997f, 148.3997f };

	private static readonly Vector3 ExitCircle = new Vector3(-1266.9f, -3041f, -47.85f);

	internal Action<Vehicle> OpenWorkshop;

	private readonly List<Vehicle> parkedAircraft = new List<Vehicle>();

	private readonly PropertyTv hangarTv = new PropertyTv();

	private bool tvPending;

	private int monitorRt = -1;

	private static readonly string[] HallLight = new string[3] { "set_lighting_hangar_a", "set_lighting_hangar_b", "set_lighting_hangar_c" };

	private static readonly int[] NeutralHall = new int[6] { 0, 2, 1, 2, 2, 2 };

	private static readonly int[] TintHall = new int[6] { 2, 0, 0, 0, 0, 1 };

	private readonly ObjectPool roosterPool = new ObjectPool();

	private NativeMenu roosterMenu = new NativeMenu("Рустер");

	private bool roosterMenuAdded;

	private readonly HangarSteal smSteal = new HangarSteal();

	private readonly FmContentRun fmRun = new FmContentRun();

	internal static readonly string[] FmResupply = BuildFm();

	private static readonly string[] FmHint = new string[4] { "Груз охраняют. Перебейте охрану и заберите ящики.", "Ящики с груза самолёта лежат на месте крушения. Заберите их.", "Груз спрятан у конкурентов. Заберите ящики.", "Груз в прицепе у охраны. Заберите ящики." };

	internal bool RemoteActive => remoteScreen && screen.Active;

	internal static HangarWorld Instance;

	internal HangarWorld()
	{
		Instance = this;
	}

	internal string PhoneSource(PlayerState state, Action save)
	{
		BusinessState b = HangarCore.Owned(state);
		if (b == null) return "Нет ангара";
		if (HangarCore.Total(HangarCore.Cargo(state, b)) >= 50) return "Ангар полон";
		if (HangarCore.ReadJob(state) != null) return "Уже идёт задание ангара";
		for (int t = 0; t < 8; t++)
		{
			if (HangarCore.Cooldown(state, t) > 0) continue;
			return StartSource(state, b, t, save) ? null : "Сейчас нельзя начать задание";
		}
		return DispatchCooldown.Wait(state, b) ?? "Перерыв между заданиями";
	}

	internal string PhoneSale(PlayerState state, bool air, Action save)
	{
		BusinessState b = HangarCore.Owned(state);
		if (b == null) return "Нет ангара";
		if (HangarCore.Total(HangarCore.Cargo(state, b)) <= 0) return "Нечего продавать";
		if (HangarCore.ReadJob(state) != null) return "Уже идёт задание ангара";
		return StartSale(state, b, -1, air, save) ? null : "Сейчас нельзя начать продажу";
	}

	internal bool ManagesVehicle(Vehicle v)
	{
		return v != null && (v == missionCar || kit.Vehicles.Contains(v) || fmRun.ManagesVehicle(v));
	}

	internal bool OpenRemote(PlayerState state, Action save, Action closed)
	{
		BusinessState b = HangarCore.Owned(state);
		if (b == null || inside || screen.Active)
		{
			return false;
		}
		screen.Open(state, b, (int t) => StartSource(state, b, t, save), (int t, bool air) => StartSale(state, b, t, air, save), closed);
		remoteScreen = screen.Active;
		return remoteScreen;
	}

	internal void Tick(PlayerState state, bool menuOpen, Action save)
	{
		BusinessState b = HangarCore.Owned(state);
		UpdateBlip(b);
		BusinessKit.OtherBlips(state, "hangar", HangarCatalog.Sites.Length, (int i) => HangarCatalog.Sites[i].Entrance, b, (int)BlipSprite.GTAOHangar, "Ангар");
		Operate(state, b, save);
		TickJob(state, save);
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
		if (character == null || !character.Exists() || b == null)
		{
			if (inside)
			{
				Leave(animate: false);
			}
			return;
		}
		HangarCatalog.Site site = HangarCatalog.Sites[b.Location];

		if (!inside && ReloadResume.Check("hangar", HangarCatalog.Probe) && interior.Load("sm_smugdlc_interior_placement_interior_0_smugdlc_int_01_milo_", HangarCatalog.Probe))
		{
			nextDoor = Game.GameTime + 800;
			inside = true;
			BusinessKit.Use(b);
			InteriorMapFix.Resume(site.Entrance);
			renoSig = BusinessKit.Sig(b);
			shownCrates = -1;
			tvPending = true;
			seat.Place(HangarCatalog.ChairPos, 175f);
			SpawnRooster(state);
			SpawnWorker(b);
			SpawnAircraft(state);
			ReloadResume.Log("hangar", b.Location + " (" + b.Id + ")");
		}
		if (inside)
		{
			if (character.IsDead || character.Position.DistanceTo(HangarCatalog.Probe) > 120f)
			{
				Leave(animate: false);
				return;
			}
			if (screen.Active)
			{
				try
				{
					screen.Tick();
					return;
				}
				catch (Exception error)
				{
					RecoverComputer(error);
					return;
				}
			}
			if (seat.Seated)
			{
				seat.StandUp(character);
			}

			if (!menuOpen && !TextInput.Active && renoSig != null && renoSig != BusinessKit.Sig(b))
			{
				GssiLog.Write("hangar: renovation while inside - reload");
				BusinessKit.ReloadInPlace("hangar", character, site.Entrance, delegate
				{
					ApplySets(b);
					return 0;
				});
				return;
			}
			ShowCrates(state, b);
			DrawMonitor();
			if (tvPending)
			{
				tvPending = false;
				hangarTv.Start(HangarCatalog.Probe, 70f, "sm_prop_smug_tv_flat_01", "sm_prop_smug_tv_flat_01", "tvscreen", state, save, "hangar.tv");
			}
			if (hangarTv.Tick(character, menuOpen))
			{
				return;
			}
			if (TickExitAircraft(state, b, character, site, menuOpen, save))
			{
				return;
			}
			if (TickRooster(state, b, character, menuOpen, save) || TickParkedAircraft(state, b, character, site, menuOpen, save))
			{
				return;
			}
			if (Door(character, menuOpen, HangarCatalog.InteriorDoor, "~INPUT_CONTEXT~ Выйти из ангара"))
			{
				bool left = true;
				if (!ExteriorData2.HangarOut(character, b.Location, site.Entrance)) left = MoveOut(character, site.Entrance); else nextDoor = Game.GameTime + 800;
				if (left)
				{
					Leave();
				}
				else
				{
					Notification.PostTicker("~r~Не удалось выйти, попробуйте ещё раз.", isImportant: true);
				}
			}
			else
			{
				if (!Door(character, menuOpen, HangarCatalog.DeskMarker, GameText("MPJAC_SIT", "~INPUT_CONTEXT~ Сесть")))
				{
					return;
				}
				try
				{
					if (!seat.Sit(character))
					{
						GssiLog.Write("hangar: seat unavailable, opening standing");
					}
					screen.Open(state, b, (int t) => StartSource(state, b, t, save), (int t, bool air) => StartSale(state, b, t, air, save), delegate
					{
						seat.StandUp(Game.Player.Character);
					});
				}
				catch (Exception error)
				{
					RecoverComputer(error);
				}
			}
		}
		else
		{
			BusinessKit.Release("hangar");
			if (TickStoreAircraft(state, b, character, site, save))
			{
				return;
			}
			if (character.Position.DistanceTo(site.Entrance) < 3f && character.IsInVehicle())
			{
				GssiHint.Frame("Выйдите из транспорта, чтобы войти в ангар.");
			}
			else if (Door(character, menuOpen, site.Entrance, "~INPUT_CONTEXT~ Войти в ангар"))
			{
				if (job != null && job.Kind == 0 && job.Stage == 1 && job.Location == b.Location)
				{
					GssiLog.Write("hangar: cargo delivered by entering the hangar");
					EndJob(state, success: true, canceled: false, save, null);
				}
				Enter(state, b, character);
			}
		}
	}

	private void RecoverComputer(Exception error)
	{
		GssiLog.Write("hangar computer: " + error.Message);
		try
		{
			screen.Close(animate: false);
		}
		finally
		{
			seat.Abort();
		}
		nextDoor = Game.GameTime + 800;
		Notification.PostTicker("~r~Компьютер ангара закрылся из-за ошибки. Попробуйте открыть его снова.", isImportant: true);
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

	private bool MoveOut(Ped me, Vector3 to)
	{
		bool ok = false;
		try
		{
			ok = me.Exists() && !me.IsDead && BusinessKit.MoveSafe(me, to);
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
				me.Position = to;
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
		if (!interior.Load("sm_smugdlc_interior_placement_interior_0_smugdlc_int_01_milo_", HangarCatalog.Probe))
		{
			Notification.PostTicker("~r~Интерьер ангара не загрузился.", isImportant: true);
			return;
		}
		ApplySets(b);

		if (!BusinessKit.MoveSafe(me, HangarCatalog.InteriorDoor))
		{
			interior.Dispose();
			Notification.PostTicker("~r~Интерьер ангара не загрузился.", isImportant: true);
			return;
		}
		nextDoor = Game.GameTime + 800;
		inside = true;
		BusinessKit.Use(b);
		InteriorMapFix.Resume(HangarCatalog.Sites[b.Location].Entrance);
		GssiLog.Write("hangar: enter " + b.Location + " (" + b.Id + ")");
		shownCrates = -1;
		tvPending = true;
		seat.Place(HangarCatalog.ChairPos, 175f);
		SpawnRooster(state);
		SpawnWorker(b);
		SpawnAircraft(state);
		if (!state.Data.ContainsKey("hangar.help.seen"))
		{
			state.Data["hangar.help.seen"] = "1";
			Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, "HAN_CRG_FRST_HLP");
			Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, true, 8000);
		}
	}

	private static string WorkerDict(int a)
	{
		return a switch
		{
			429 => "amb@world_human_stand_mobile@male@text@base",
			430 => "amb@world_human_smoking@male@male_a@base",
			431 => "amb@world_human_drinking@coffee@male@base",
			432 => "amb@world_human_hang_out_street@male_c@base",
			433 => "amb@world_human_stand_guard@male@base",
			434 => "amb@world_human_smoking_pot@male@base",
			435 => "amb@world_human_leaning@male@wall@back@hands_together@base",
			436 => "amb@world_human_leaning@male@wall@back@texting@base",
			_ => "amb@world_human_leaning@male@wall@back@smoking@base",
		};
	}

	private static string WorkerProp(int a, out int bone)
	{
		bone = 28422;
		switch (a)
		{
		case 429:
		case 436:
			return "prop_amb_phone";
		case 430:
		case 437:
			return "prop_cs_ciggy_01";
		case 431:
			return "p_ing_coffeecup_01";
		case 434:
			bone = 60309;
			return "p_cs_joint_01";
		default:
			return null;
		}
	}

	private void SpawnWorker(BusinessState b)
	{
		RemoveWorker();
		bool flag = b.EquipmentLevel > 0;
		int num = rng.Next(flag ? WorkerLong.Length : WorkerShort.Length);
		Vector3 vector = (flag ? WorkerLong[num] : WorkerShort[num]);
		float heading = (flag ? WorkerLongH[num] : WorkerShortH[num]);
		int num2 = (flag ? WorkerLongA[num] : WorkerShortA[num]);
		Model model = new Model("s_m_m_pilot_02");
		if (!model.Request(3000))
		{
			return;
		}
		worker = World.CreatePed(model, vector, heading);
		model.MarkAsNoLongerNeeded();
		if (worker == null)
		{
			return;
		}
		worker.PositionNoOffset = vector;
		worker.Heading = heading;
		worker.IsPersistent = true;
		worker.BlockPermanentEvents = true;
		string text = WorkerDict(num2);
		Function.Call(Hash.REQUEST_ANIM_DICT, text);
		int num3 = Game.GameTime + 2000;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, text) && Game.GameTime < num3)
		{
			Script.Yield();
		}
		worker.Task.PlayAnimation(text, "base", 8f, -1, AnimationFlags.Loop);
		int bone;
		string text2 = WorkerProp(num2, out bone);
		if (text2 != null)
		{
			Model model2 = new Model(text2);
			if (model2.Request(2000))
			{
				workerProp = World.CreateProp(model2, vector, dynamic: false, placeOnGround: false);
				model2.MarkAsNoLongerNeeded();
				if (workerProp != null)
				{
					Function.Call(Hash.ATTACH_ENTITY_TO_ENTITY, workerProp.Handle, worker.Handle, Function.Call<int>(Hash.GET_PED_BONE_INDEX, worker.Handle, bone), 0f, 0f, 0f, 0f, 0f, 0f, true, true, false, false, 2, true);
				}
			}
		}
		GssiLog.Write("hangar worker place " + num + " activity " + num2);
	}

	private void RemoveWorker()
	{
		if (workerProp != null && workerProp.Exists())
		{
			workerProp.Delete();
		}
		if (worker != null && worker.Exists())
		{
			worker.Delete();
		}
		worker = null;
		workerProp = null;
	}

	private static List<string> Aircraft(PlayerState s)
	{
		List<string> list = new List<string>();
		if (s.Data.TryGetValue("hangar.aircraft", out var value) && value.Length > 0)
		{
			string[] array = value.Split(',');
			foreach (string s2 in array)
			{
				list.Add(Encoding.UTF8.GetString(Convert.FromBase64String(s2)));
			}
		}
		return list;
	}

	private static void SetAircraft(PlayerState s, List<string> list)
	{
		if (list.Count == 0)
		{
			s.Data.Remove("hangar.aircraft");
			return;
		}
		List<string> list2 = new List<string>();
		foreach (string item in list)
		{
			list2.Add(Convert.ToBase64String(Encoding.UTF8.GetBytes(item)));
		}
		s.Data["hangar.aircraft"] = string.Join(",", list2.ToArray());
	}

	private void SpawnAircraft(PlayerState state)
	{
		ClearAircraft();
		List<string> list = Aircraft(state);
		for (int i = 0; i < list.Count && i < AircraftSlot.Length; i++)
		{
			Vehicle vehicle = VehicleSnapshot.Deserialize(list[i]).Spawn(AircraftSlot[i], AircraftSlotH[i]);
			if (vehicle != null)
			{
				vehicle.IsPositionFrozen = true;
				vehicle.LockStatus = VehicleLockStatus.CannotEnter;
				vehicle.IsPersistent = true;
			}
			parkedAircraft.Add(vehicle);
		}
	}

	private void ClearAircraft()
	{
		foreach (Vehicle item in parkedAircraft)
		{
			if (item != null && item.Exists())
			{
				item.Delete();
			}
		}
		parkedAircraft.Clear();
	}

	private bool TickStoreAircraft(PlayerState state, BusinessState b, Ped me, HangarCatalog.Site site, Action save)
	{
		Vehicle currentVehicle = me.CurrentVehicle;
		if (currentVehicle == null || (!currentVehicle.Model.IsPlane && !currentVehicle.Model.IsHelicopter) || currentVehicle.Driver != me || currentVehicle.Position.DistanceTo(site.Outside) > 40f || currentVehicle.Speed > 2f)
		{
			return false;
		}
		if (Aircraft(state).Count >= AircraftSlot.Length)
		{
			GssiHint.Frame(GameText("HANGAR_STORAGE", "В ангаре нет места."));
			return true;
		}
		GssiHint.Frame("~INPUT_CONTEXT~ " + GameText("HANGAR_PAM_BLP", "Поставить самолёт в ангар"));
		if (!Game.IsControlJustPressed(Control.Context))
		{
			return true;
		}
		List<string> list = Aircraft(state);
		list.Add(VehicleSnapshot.Capture(currentVehicle).Serialize());
		SetAircraft(state, list);
		try
		{
			save();
		}
		catch (Exception ex)
		{
			GssiLog.Write("hangar aircraft save: " + ex.Message);
			return true;
		}
		me.Task.WarpOutOfVehicle(currentVehicle);
		currentVehicle.Delete();
		GssiLog.Write("hangar: aircraft stored, " + list.Count + " inside");
		Enter(state, b, me);
		return true;
	}

	private Vehicle workshopAircraft;

	private int workshopIndex = -1;

	private bool TickParkedAircraft(PlayerState state, BusinessState b, Ped me, HangarCatalog.Site site, bool menuOpen, Action save)
	{
		if (workshopAircraft != null && !menuOpen && !VehicleWorkshop.Visible)
		{
			if (workshopAircraft.Exists())
			{
				List<string> saved = Aircraft(state);
				if (workshopIndex >= 0 && workshopIndex < saved.Count)
				{
					saved[workshopIndex] = VehicleSnapshot.Capture(workshopAircraft).Serialize();
					SetAircraft(state, saved);
					try
					{
						save();
					}
					catch (Exception ex)
					{
						GssiLog.Write("hangar workshop save: " + ex.Message);
					}
					GssiLog.Write("hangar: workshop tuning saved for aircraft " + workshopIndex);
				}
			}
			workshopAircraft = null;
			workshopIndex = -1;
		}
		if (menuOpen || me.IsInVehicle())
		{
			return false;
		}
		for (int i = 0; i < parkedAircraft.Count; i++)
		{
			Vehicle vehicle = parkedAircraft[i];
			if (vehicle == null || !vehicle.Exists() || me.Position.DistanceTo(vehicle.Position) > 7f)
			{
				continue;
			}
			bool flag = b.EquipmentLevel > 0;
			GssiHint.Frame("~INPUT_CONTEXT~ Вывести: " + vehicle.LocalizedName + (flag ? "~n~~INPUT_DETONATE~ Мастерская самолётов" : ""));
			if (flag && Game.IsControlJustPressed(Control.Detonate))
			{
				vehicle.IsPositionFrozen = false;
				vehicle.LockStatus = VehicleLockStatus.Unlocked;
				me.SetIntoVehicle(vehicle, VehicleSeat.Driver);

				VehicleWorkshop.Open(vehicle, "Мастерская ангара");
				workshopAircraft = vehicle;
				workshopIndex = i;
				return true;
			}
			if (!Game.IsControlJustPressed(Control.Context))
			{
				return true;
			}
			ExitAircraft(state, b, me, site, vehicle, i, save);
			return true;
		}
		return false;
	}

	private bool TickExitAircraft(PlayerState state, BusinessState b, Ped me, HangarCatalog.Site site, bool menuOpen, Action save)
	{
		if (menuOpen || VehicleWorkshop.Visible || !me.IsInVehicle())
		{
			return false;
		}
		Vehicle veh = me.CurrentVehicle;
		if (veh == null || !veh.Exists() || veh.Driver != me || (!veh.Model.IsPlane && !veh.Model.IsHelicopter))
		{
			return false;
		}
		World.DrawMarker(MarkerType.Cylinder, ExitCircle, Vector3.Zero, Vector3.Zero, new Vector3(6f, 6f, 1.5f), Color.FromArgb(110, 240, 200, 80));
		bool atGate = new Vector2(veh.Position.X - ExitCircle.X, veh.Position.Y - ExitCircle.Y).Length() < 3.5f;
		GssiHint.Frame("~INPUT_CONTEXT~ Вылететь из ангара");
		if (!atGate && !Game.IsControlJustPressed(Control.Context))
		{
			return false;
		}
		ExitAircraft(state, b, me, site, veh, parkedAircraft.IndexOf(veh), save);
		return true;
	}

	private void ExitAircraft(PlayerState state, BusinessState b, Ped me, HangarCatalog.Site site, Vehicle veh, int index, Action save)
	{
		int loc = (b.Location >= 0 && b.Location < AircraftExit.Length) ? b.Location : 0;
		Vector3 to = AircraftExit[loc];
		float heading = AircraftExitH[loc];
		string name = "?";
		try
		{
			name = veh.DisplayName;
		}
		catch
		{
		}
		string fail = null;
		Vehicle nv = null;
		List<string> before = null;
		bool saved = false;
		bool wasOut = Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT);
		if (!wasOut)
		{
			GTA.UI.Screen.FadeOut(350);
			Script.Wait(400);
		}
		try
		{
			if (!BusinessKit.ReadyAt(to, 8000))
			{
				fail = "место снаружи не загрузилось";
			}
			else
			{
				VehicleSnapshot snap = VehicleSnapshot.Capture(veh);
				Function.Call(Hash.SET_FOCUS_POS_AND_VEL, to.X, to.Y, to.Z, 0f, 0f, 0f);
				nv = snap.Spawn(to, heading);
				if (nv == null)
				{
					fail = "модель не создалась";
				}
				else
				{
					Function.Call(Hash.SET_ENTITY_INVINCIBLE, nv.Handle, true);
					nv.IsPositionFrozen = true;
					int until = Game.GameTime + 4000;
					while (Game.GameTime < until && !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, nv.Handle))
					{
						Function.Call(Hash.REQUEST_COLLISION_AT_COORD, to.X, to.Y, to.Z);
						Script.Wait(50);
					}
					if (!Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, nv.Handle))
					{
						fail = "земля снаружи не загрузилась";
					}
					else
					{
						Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, nv.Handle, 5f);
						nv.IsPositionFrozen = false;
						nv.LockStatus = VehicleLockStatus.Unlocked;
						if (index >= 0)
						{
							before = Aircraft(state);
							List<string> after = new List<string>(before);
							if (index < after.Count)
							{
								after.RemoveAt(index);
							}
							SetAircraft(state, after);
							saved = true;
							save();
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			fail = ex.Message;
		}
		finally
		{
			Function.Call(Hash.CLEAR_FOCUS);
		}
		if (fail != null)
		{
			if (saved && before != null)
			{
				SetAircraft(state, before);
			}
			if (nv != null && nv.Exists())
			{
				nv.Delete();
			}
			GssiLog.Write("hangar exit: " + name + " -> " + to + " failed " + fail);
			Notification.PostTicker("~r~Не удалось выехать из ангара: " + fail + ".", isImportant: true);
			if (!wasOut)
			{
				GTA.UI.Screen.FadeIn(500);
			}
			nextDoor = Game.GameTime + 800;
			return;
		}
		workshopAircraft = null;
		workshopIndex = -1;
		me.SetIntoVehicle(nv, VehicleSeat.Driver);
		nv.IsEngineRunning = true;
		if (nv.Model.IsHelicopter)
		{
			Function.Call(Hash.SET_HELI_BLADES_FULL_SPEED, nv.Handle);
		}
		Leave(animate: false);
		nextDoor = Game.GameTime + 800;
		GssiLog.Write("hangar exit: " + name + " -> " + to + " ok");
		if (!wasOut)
		{
			GTA.UI.Screen.FadeIn(500);
		}
		Script.Wait(1200);
		if (nv.Exists())
		{
			Function.Call(Hash.SET_ENTITY_INVINCIBLE, nv.Handle, false);
		}
	}

	private void DrawMonitor()
	{
		Function.Call(Hash.REQUEST_STREAMED_TEXTURE_DICT, "prop_screen_sm_free_trade_shipping", false);
		if (!Function.Call<bool>(Hash.HAS_STREAMED_TEXTURE_DICT_LOADED, "prop_screen_sm_free_trade_shipping"))
		{
			return;
		}
		if (monitorRt < 0)
		{
			if (!Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_REGISTERED, "Smug_Monitor_01"))
			{
				Function.Call(Hash.REGISTER_NAMED_RENDERTARGET, "Smug_Monitor_01", false);
			}
			if (!Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_LINKED, Game.GenerateHash("sm_prop_smug_monitor_01")))
			{
				Function.Call(Hash.LINK_NAMED_RENDERTARGET, Game.GenerateHash("sm_prop_smug_monitor_01"));
			}
			monitorRt = Function.Call<int>(Hash.GET_NAMED_RENDERTARGET_RENDER_ID, "Smug_Monitor_01");
		}
		Function.Call(Hash.SET_TEXT_RENDER_ID, monitorRt);
		Function.Call(Hash.SET_SCRIPT_GFX_ALIGN, 73, 73);
		Function.Call(Hash.SET_SCRIPT_GFX_DRAW_BEHIND_PAUSEMENU, true);
		Function.Call(Hash.DRAW_SPRITE_NAMED_RENDERTARGET, "prop_screen_sm_free_trade_shipping", "prop_screen_sm_free_trade_shipping", 0.5f, 0.5f, 1f, 1f, 0f, 255, 255, 255, 255, 0);
		Function.Call(Hash.RESET_SCRIPT_GFX_ALIGN);
		Function.Call(Hash.SET_TEXT_RENDER_ID, Function.Call<int>(Hash.GET_DEFAULT_SCRIPT_RENDERTARGET_RENDER_ID));
	}

	private void Leave(bool animate = true)
	{
		hangarTv.Stop();
		RemoveWorker();
		ClearAircraft();
		if (Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_REGISTERED, "Smug_Monitor_01"))
		{
			Function.Call(Hash.RELEASE_NAMED_RENDERTARGET, "Smug_Monitor_01");
		}
		monitorRt = -1;
		screen.Close(animate);
		seat.Remove();
		foreach (Prop crate in crates)
		{
			if (crate != null && crate.Exists())
			{
				crate.Delete();
			}
		}
		crates.Clear();
		shownCrates = -1;
		if (rooster != null && rooster.Exists())
		{
			rooster.Delete();
		}
		rooster = null;
		roosterRetryAt = 0;
		interior.Dispose();
		inside = false;
		renoSig = null;
	}

	private string renoSig;

	private string tintSig;

	private void ApplySets(BusinessState b)
	{
		int id = interior.InteriorId;
		if (id == 0)
		{
			return;
		}

		Dictionary<string, bool> want = new Dictionary<string, bool>();
		List<KeyValuePair<string, int>> tints = new List<KeyValuePair<string, int>>();
		Action<string, bool> action = delegate(string n, bool on)
		{
			want[n] = on;
		};
		Action<string, int> action2 = delegate(string n, int c)
		{
			tints.Add(new KeyValuePair<string, int>(n, c));
		};
		int num = Math.Max(0, Math.Min(8, b.InteriorStyle));
		int arg = num + 1;
		action("set_tint_shell", arg2: true);
		action("set_crane_tint", arg2: true);
		action("set_lighting_tint_props", arg2: true);
		bool flag = num <= 2 || num == 6;
		action("set_floor_1", flag);
		action("set_floor_2", !flag);
		int num2 = b.Decor & 3;
		int num3;
		string text;
		int arg2;
		if (num < 6)
		{
			bool flag2 = num2 > 0;
			num3 = (flag2 ? TintHall[num] : NeutralHall[num]);
			text = (flag2 ? ("set_lighting_wall_tint0" + (num + 1)) : "set_lighting_wall_neutral");
			arg2 = (flag2 ? (num + 1) : 10);
		}
		else
		{
			num3 = 2;
			text = ((num2 == 0) ? "set_lighting_wall_neutral" : ("set_lighting_wall_tint0" + (6 + num2)));
			arg2 = ((num2 == 0) ? 10 : (6 + num2));
		}
		for (int i = 0; i < 3; i++)
		{
			action(HallLight[i], i == num3);
		}
		action("set_lighting_wall_neutral", text == "set_lighting_wall_neutral");
		for (int i = 1; i <= 9; i++)
		{
			action("set_lighting_wall_tint0" + i, text == "set_lighting_wall_tint0" + i);
		}
		int num4 = Math.Min(8, b.Decor >> 2);
		for (int i = 1; i <= 9; i++)
		{
			action("set_floor_decal_" + i, i == num4 + 1);
			if (i == num4 + 1)
			{
				action2("set_floor_decal_" + i, arg);
			}
		}
		int num5 = Math.Min(2, b.GarageLevel & 3);
		int num6 = Math.Min(2, b.GarageLevel >> 2);
		action("set_office_basic", num5 == 0);
		action("set_office_traditional", num5 == 1);
		action("set_office_modern", num5 == 2);
		action("set_bedroom_tint", num6 > 0);
		action("set_bedroom_traditional", num6 == 1);
		action("set_bedroom_modern", num6 == 2);
		int hours = World.CurrentTimeOfDay.Hours;
		bool flag3 = hours > 20 || hours < 8;
		action("set_bedroom_blinds_closed", num6 > 0 && flag3);
		action("set_bedroom_blinds_open", num6 > 0 && !flag3);
		action("set_bedroom_clutter", num6 > 0);
		action("set_modarea", b.EquipmentLevel > 0);
		action2("set_tint_shell", arg);
		action2("set_crane_tint", arg);
		action2("set_floor_2", arg);
		action2("set_bedroom_tint", arg);
		action2("set_modarea", arg);
		action2("set_lighting_tint_props", arg2);
		bool changed = interior.Sets(delegate(Action<string, bool> set)
		{
			foreach (KeyValuePair<string, bool> kv in want)
			{
				set(kv.Key, kv.Value);
			}
		});
		string ts = "";
		foreach (KeyValuePair<string, int> t in tints)
		{
			Function.Call(Hash.SET_INTERIOR_ENTITY_SET_TINT_INDEX, id, t.Key, t.Value);
			ts += t.Key + "=" + t.Value + ";";
		}
		if (ts != tintSig)
		{
			changed = true;
			tintSig = ts;
		}
		if (changed)
		{
			BusinessKit.RefreshIfLoaded(id, "hangar");
			GssiLog.Write("hangar: sets changed, style " + b.InteriorStyle + " decor " + b.Decor + " garage " + b.GarageLevel + " - refresh");
		}
		renoSig = BusinessKit.Sig(b);
	}

	private void ShowCrates(PlayerState state, BusinessState b)
	{
		int[] array = HangarCore.Cargo(state, b);
		int num = HangarCore.Total(array);
		if (num == shownCrates)
		{
			return;
		}
		foreach (Prop crate in crates)
		{
			if (crate != null && crate.Exists())
			{
				crate.Delete();
			}
		}
		crates.Clear();
		int num2 = 0;
		for (int i = 0; i < 8; i++)
		{
			if (num2 >= HangarCatalog.CrateSlots.Length)
			{
				break;
			}
			if (array[i] == 0)
			{
				continue;
			}
			int num3 = 0;
			while (num3 < array[i] && num2 < HangarCatalog.CrateSlots.Length)
			{
				string text = HangarCatalog.CrateModels[i];
				if (num2 % 3 == 1)
				{
					text = text.Replace("_crate_l_", "_crate_m_");
				}
				Model model = new Model(text);
				if (!model.IsInCdImage)
				{
					model = new Model(HangarCatalog.CrateModels[i]);
				}
				if (model.Request(3000))
				{
					Prop current = World.CreateProp(model, HangarCatalog.CrateSlots[num2], new Vector3(0f, 0f, HangarCatalog.CrateRot[num2]), dynamic: false, placeOnGround: false);
					model.MarkAsNoLongerNeeded();
					if (!(current == null))
					{
						current.Position = HangarCatalog.CrateSlots[num2];
						current.IsPositionFrozen = true;
						crates.Add(current);
					}
				}
				num3++;
				num2++;
			}
		}
		shownCrates = num;
	}

	private void SpawnRooster(PlayerState state, bool returning = false)
	{
		if (rooster != null && rooster.Exists())
		{
			rooster.Delete();
		}
		rooster = null;
		roosterPost = new Vector3(-1242.4017f, -3017.2646f, -49.4901f);
		if (HangarCore.RoosterBusy(state))
		{
			roosterDuty = RoosterDuty.Away;
			return;
		}
		BusinessKit.PurgeModelNear(new string[2] { "ig_roostermccraw", "csb_roostermccraw" }, roosterPost, 80f);
		Model model = new Model(2086307585);
		if (!model.IsInCdImage)
		{
			model = new Model("ig_roostermccraw");
		}
		if (!model.IsInCdImage)
		{
			model = new Model("csb_roostermccraw");
		}
		if (!model.IsInCdImage)
		{
			model = new Model("ig_rooster");
		}
		if (!model.IsInCdImage)
		{
			model = new Model("s_m_y_airworker");
		}
		if (!model.Request(3000))
		{
			return;
		}
		rooster = World.CreatePed(model, returning ? HangarCatalog.InteriorDoor : roosterPost, 10.0358f);
		model.MarkAsNoLongerNeeded();
		if (!(rooster == null))
		{
			rooster.IsPersistent = true;
			rooster.BlockPermanentEvents = true;
			if (returning)
			{
				WalkRooster(roosterPost, RoosterDuty.Returning);
				return;
			}
			roosterDuty = RoosterDuty.AtPost;
			StartRoosterIdle();
		}
	}

	private void StartRoosterIdle()
	{
		rooster.Task.ClearAll();
		rooster.PositionNoOffset = roosterPost;
		rooster.Heading = 10.0358f;
		Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, rooster, "WORLD_HUMAN_CLIPBOARD_FACILITY", -1, false);
		if (rooster.AttachedBlip == null || !rooster.AttachedBlip.Exists())
		{
			Blip blip = rooster.AddBlip();
			blip.Sprite = BlipSprite.VIP;
			blip.IsShortRange = true;
			blip.Name = GameText("HAN_CRG_BLIP", "Рустер McCraw");
		}
	}

	private void WalkRooster(Vector3 target, RoosterDuty duty)
	{
		roosterDuty = duty;
		roosterWalkUntil = Game.GameTime + 18000;
		rooster.Task.ClearAll();
		Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, rooster, target.X, target.Y, target.Z, 1f, 18000, 0.8f, false, 180f);
	}

	private bool TickRooster(PlayerState state, BusinessState b, Ped me, bool menuOpen, Action save)
	{
		bool flag = HangarCore.RoosterBusy(state);
		if (rooster != null && rooster.Exists() && rooster.IsDead)
		{
			rooster.Delete();
			rooster = null;
		}
		if (rooster == null || !rooster.Exists())
		{
			if (flag || Game.GameTime < roosterRetryAt)
			{
				return false;
			}
			roosterRetryAt = Game.GameTime + 5000;
			bool returning = roosterDuty == RoosterDuty.Away;
			SpawnRooster(state, returning);
			if (rooster == null || !rooster.Exists())
			{
				return false;
			}
		}
		if (flag && roosterDuty != RoosterDuty.Leaving)
		{
			WalkRooster(HangarCatalog.InteriorDoor, RoosterDuty.Leaving);
		}
		if (roosterDuty == RoosterDuty.Leaving)
		{
			if (!flag)
			{
				WalkRooster(roosterPost, RoosterDuty.Returning);
			}
			else if (rooster.Position.DistanceTo(HangarCatalog.InteriorDoor) < 1.5f || Game.GameTime >= roosterWalkUntil)
			{
				rooster.Delete();
				rooster = null;
				roosterDuty = RoosterDuty.Away;
			}
			return false;
		}
		if (roosterDuty == RoosterDuty.Returning)
		{
			if (rooster.Position.DistanceTo(roosterPost) >= 1.5f && Game.GameTime < roosterWalkUntil)
			{
				return false;
			}
			roosterDuty = RoosterDuty.AtPost;
			StartRoosterIdle();
		}
		if (roosterMenu.Visible)
		{
			roosterPool.Process();
			MenuWheel.Tick(roosterPool);
			return true;
		}
		if (flag || menuOpen || me.IsInVehicle())
		{
			return false;
		}
		if (!Function.Call<bool>(Hash.IS_ENTITY_IN_ANGLED_AREA, me.Handle, -1243.4017f, -3016.7646f, -49.4901f, -1241.4017f, -3016.7646f, -47.4901f, 1.25f, false, true, 0) || !Function.Call<bool>(Hash.IS_PED_HEADING_TOWARDS_POSITION, me.Handle, -1242.4017f, -3017.2646f, -48.4901f, 80f))
		{
			return false;
		}
		Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, "HAN_CRG_PROMPT");
		Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, false, -1);
		if (!Game.IsControlJustPressed(Control.Context))
		{
			return true;
		}
		OpenRoosterMenu(state, b, save);
		return true;
	}

	private static string GameText(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private void OpenRoosterMenu(PlayerState state, BusinessState b, Action save)
	{
		if (!roosterMenuAdded)
		{
			roosterPool.Add(roosterMenu);
			roosterMenuAdded = true;
		}
		roosterMenu.Clear();
		roosterMenu.BannerText.Text = GameText("HAN_CRG_T", "ROOSTER MCCRAW");
		bool flag = HangarCore.Total(HangarCore.Cargo(state, b)) >= 50;
		bool flag2 = (long)Game.Player.Money < 25000L;
		NativeItem nativeItem = new NativeItem(GameText("HAN_CRG_1_1", "Добыть груз"), GameText(flag ? "HAN_CRG_2_D" : (flag2 ? "HAN_CRG_3_D" : "HAN_CRG_1_D"), "Отправить Рустера за грузом."), "$" + 25000L.ToString("N0"));
		nativeItem.Enabled = !flag && !flag2;
		nativeItem.Activated += delegate
		{
			roosterMenu.Visible = false;
			HireRooster(state, b, save);
		};
		roosterMenu.Add(nativeItem);
		roosterMenu.Visible = true;
	}

	private void HireRooster(PlayerState state, BusinessState b, Action save)
	{
		state.Bank = Game.Player.Money;
		bool flag = false;
		try
		{
			flag = HangarCore.TryHireRooster(state, b, rng, save);
		}
		catch (Exception ex)
		{
			GssiLog.Write("rooster hire failed: " + ex.Message);
		}
		Game.Player.Money = (int)Math.Min(2147483647L, Math.Max(0L, state.Bank));
		if (flag)
		{
			Notification.PostTicker(GameText("HAN_CRG_TICKER", "Рустер поехал за грузом."), isImportant: true);
			Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, "HAN_CRG_HLP");
			Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, true, 8000);
		}
		else
		{
			Notification.PostTicker("~r~" + GameText("HAN_CRG_3_D", "Не хватает денег или склад полон."), isImportant: true);
		}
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
		if (b == null)
		{
			return;
		}
		try
		{
			HangarCore.TickCooldowns(state, num);
			int type;
			int num2 = HangarCore.TickRooster(state, b, num, save, out type);
			if (type >= 0)
			{
				GssiNotify.Job("Рустер · Ангар", "привёз " + HangarCatalog.CargoNames[type] + " ×" + num2);
			}
			checkpointMs += num;
			if (checkpointMs >= 30000)
			{
				checkpointMs = 0;
				save();
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("hangar tick failed: " + ex.Message);
		}
	}

	private static void Bump(PlayerState s, string k, long add)
	{
		long result = 0L;
		if (s.Data.TryGetValue("hangar.stat." + k, out var value))
		{
			long.TryParse(value, out result);
		}
		s.Data["hangar.stat." + k] = (result + add).ToString();
	}

	private bool StartSource(PlayerState state, BusinessState b, int type, Action save)
	{
		HashSet<int> hashSet = new HashSet<int>();
		SmugglerData.Place[] places = SmugglerData.Places;
		foreach (SmugglerData.Place place in places)
		{
			hashSet.Add(place.Variant);
		}
		List<int> list = new List<int>();
		for (int j = 0; j < FmResupply.Length; j++)
		{
			if (FmContentRun.Has(FmResupply[j]))
			{
				list.Add(j);
			}
		}
		if (list.Count > 0 && rng.Next(hashSet.Count + 4) >= hashSet.Count)
		{
			return HangarCore.TryStartSource(state, b, type, 100000 + list[rng.Next(list.Count)], rng.Next(1, 1000000), save);
		}
		SmugglerData.Place place2 = SmugglerData.Places[rng.Next(SmugglerData.Places.Length)];
		return HangarCore.TryStartSource(state, b, type, HangarSteal.Code(place2.Variant, place2.Loc), rng.Next(1, 1000000), save);
	}

	private static string[] BuildFm()
	{
		string[] array = new string[4] { "Magnet", "Plane", "RC", "Trailer" };
		string[] array2 = new string[12];
		for (int i = 0; i < 12; i++)
		{
			array2[i] = "Smuggler_Resupply_" + array[i / 3] + "_" + i % 3;
		}
		return array2;
	}

	private bool StartSale(PlayerState state, BusinessState b, int type, bool air, Action save)
	{
		return HangarCore.TryStartSale(state, b, type, air, rng.Next(1, 1000000), save);
	}

	private void SetGoal(Vector3 at, string name, BlipColor color)
	{
		if (goal != null && goal.Exists())
		{
			goal.Delete();
		}
		goal = BlipReg.Make(at);
		goal.Color = color;
		goal.ShowRoute = true;
		goal.Name = name;
	}

	private Vector3 Home()
	{
		return HangarCatalog.Sites[job.Location].Entrance;
	}

	private bool SetupJob()
	{
		HangarCatalog.Site site = HangarCatalog.Sites[job.Location];
		Random random = new Random(job.Seed);
		if (job.Kind == 0 && job.Variant >= 100000)
		{
			if (job.Stage == 0)
			{
				int num = job.Variant - 100000;
				object obj = ((num < FmResupply.Length) ? FmContentRun.Load(FmResupply[num]) : null);
				if (obj == null || !fmRun.Setup(obj, "Груз", FmHint[Math.Min(3, num / 3)], "~INPUT_CONTEXT~ Забрать ящик"))
				{
					return false;
				}
				McMissionKit.Lester("Рон", FmHint[Math.Min(3, num / 3)] + " " + HangarCatalog.CargoNames[job.Type] + ", 30 минут.");
				return true;
			}
			SetGoal(Home(), "Ангар", BlipColor.Yellow);
			return true;
		}
		if (job.Kind == 0 && job.Variant >= 100)
		{
			if (job.Stage == 0)
			{
				return smSteal.Setup(job.Variant, job.Type);
			}
			SetGoal(Home(), "Ангар", BlipColor.Yellow);
			return true;
		}
		if (job.Kind == 0)
		{
			target = McMissionKit.Pick(McMissionKit.InBlaineCounty(site.Entrance), random, site.Entrance, 900f);
			target = ((job.Variant == 2) ? McMissionKit.Street(target) : McMissionKit.Foot(target));
			if (job.Stage == 0)
			{
				SetGoal(target, "Груз", BlipColor.Green);
				string[] array = new string[4] { "Разбился вертолёт с грузом, там уже охрана.", "Груз у банды. Перебей их и найди ящик.", "Груз едет в бронированном Brickade. Угони или взорви его.", "Груз в вертолёте на базе конкурентов. Забери вертолёт." };
				McMissionKit.Lester("Рон", array[job.Variant] + " " + HangarCatalog.CargoNames[job.Type] + ", 30 минут.");
			}
			else
			{
				SetGoal(Home(), "Ангар", BlipColor.Yellow);
			}
			return true;
		}
		bool flag = job.Kind == 2;
		int num2 = random.Next(SmugglerSell.Variants.Length);
		missionCar = kit.Car(flag ? SmugglerSell.Aircraft[num2] : "mule", McMissionKit.Street(site.Outside), site.OutsideHeading, persistent: true);
		if (missionCar == null)
		{
			return false;
		}
		kit.Vehicles.Remove(missionCar);
		Blip blip = missionCar.AddBlip();
		blip.Color = BlipColor.Blue;
		blip.Name = "Груз ангара";
		if (flag)
		{
			airDrops = new Vector3[5];
			Vector3[] array2 = SmugglerSell.Drops[num2];
			List<int> list = new List<int>();
			for (int i = 0; i < array2.Length; i++)
			{
				list.Insert(random.Next(list.Count + 1), i);
			}
			for (int i = 0; i < airDrops.Length; i++)
			{
				ref Vector3 reference = ref airDrops[i];
				reference = array2[list[i % list.Count]];
			}
			GssiLog.Write("hangar air sale variant " + SmugglerSell.Variants[num2] + " " + SmugglerSell.Aircraft[num2]);
		}
		else
		{
			drop = McMissionKit.Street(McMissionKit.Pick(random.Next(2) == 0, random, site.Entrance, 1500f));
			McMissionKit.Lester("Рон", "Грузовик загружен. Довези груз покупателю за 20 минут.");
		}
		nextWave = Game.GameTime + 60000;
		return true;
	}

	private void TickJob(PlayerState state, Action save)
	{
		int gameTime = Game.GameTime;
		if (job == null)
		{
			job = HangarCore.ReadJob(state);
			if (job == null)
			{
				return;
			}
			jobTick = gameTime;
			waves = 0;
			spawned = false;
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
			HangarCore.Update(state, job);
		}
		int num2 = job.RemainingMs / 1000;
		GTA.UI.Screen.ShowSubtitle(((job.Kind == 0) ? "Груз" : "Продажа") + ": " + num2 / 60 + ":" + (num2 % 60).ToString("00"), 1100);
		if (job.RemainingMs == 0)
		{
			EndJob(state, success: false, canceled: false, save, "время вышло");
			return;
		}
		Ped character = Game.Player.Character;
		if (job.Kind == 0)
		{
			TickSource(state, save, character);
		}
		else if (job.Kind == 1)
		{
			TickLand(state, save, character);
		}
		else
		{
			TickAir(state, save, character);
		}
	}

	private void TickSource(PlayerState state, Action save, Ped me)
	{
		if (job.Stage == 0 && job.Variant >= 100000)
		{
			int num = fmRun.Tick(me);
			if (num < 0)
			{
				EndJob(state, success: false, canceled: false, save, fmRun.FailText);
			}
			else if (num > 0)
			{
				Collected(state, save);
			}
			return;
		}
		if (job.Stage == 0 && job.Variant >= 100)
		{
			if (smSteal.Tick(me))
			{
				Collected(state, save);
			}
			return;
		}
		if (job.Stage == 0)
		{
			if (!spawned && me.Position.DistanceTo(target) < 250f)
			{
				SpawnSource();
			}
			if (!spawned)
			{
				return;
			}
			if ((job.Variant == 2 || job.Variant == 3) && missionCar != null && missionCar.Exists() && !missionCar.IsDead && me.IsInVehicle(missionCar))
			{
				Collected(state, save);
				return;
			}
			if (item == null && job.Variant == 1 && carrier != null && carrier.Exists() && carrier.IsDead)
			{
				DropItem(carrier.Position);
			}
			if (item == null && job.Variant == 2 && missionCar != null && (!missionCar.Exists() || missionCar.IsDead))
			{
				DropItem(missionCar.Exists() ? (missionCar.Position + missionCar.RightVector * 3f) : target);
				missionCar = null;
			}
			if (job.Variant == 3 && (missionCar == null || !missionCar.Exists() || missionCar.IsDead))
			{
				EndJob(state, success: false, canceled: false, save, "вертолёт с грузом уничтожен");
			}
			else if (item != null && item.Exists() && !me.IsInVehicle() && me.Position.DistanceTo(item.Position) < 2.2f)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Забрать груз");
				if (Game.IsControlJustPressed(Control.Context))
				{
					item.Delete();
					item = null;
					Collected(state, save);
				}
			}
			return;
		}
		Vector3 vector = Home();
		if (waves < 2 && Game.GameTime >= nextWave && me.Position.DistanceTo(vector) > 300f)
		{
			kit.ChaserWave(me.Position, "mesa3", 2, 2, Mercs, WeaponHash.CarbineRifle);
			waves++;
			nextWave = Game.GameTime + 90000;
		}
		if (job.Variant == 3 && missionCar != null && (!missionCar.Exists() || missionCar.IsDead))
		{
			EndJob(state, success: false, canceled: false, save, "вертолёт с грузом уничтожен");
			return;
		}
		float num2 = (me.IsInVehicle() ? me.CurrentVehicle.Position : me.Position).DistanceTo(vector);
		if (num2 < 60f)
		{
			World.DrawMarker(MarkerType.Cylinder, vector - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(8f, 8f, 1.2f), Color.FromArgb(110, 240, 200, 80));
		}
		bool flag = !me.IsInVehicle() || me.CurrentVehicle.Speed < 3f;
		if (num2 < ((job.Variant == 3) ? 30f : 12f) && flag)
		{
			EndJob(state, success: true, canceled: false, save, null);
		}
	}

	private void SpawnSource()
	{
		spawned = true;
		if (goal != null && goal.Exists())
		{
			goal.Delete();
		}
		switch (job.Variant)
		{
		case 0:
		{
			Vehicle vehicle = kit.Car("maverick", target + new Vector3(4f, 4f, 0.5f), rng.Next(360), persistent: true);
			if (vehicle != null)
			{
				vehicle.EngineHealth = -1000f;
				vehicle.BodyHealth = 100f;
				vehicle.IsFireProof = false;
			}
			kit.Group(target, 6, Mercs, new WeaponHash[2]
			{
				WeaponHash.CarbineRifle,
				WeaponHash.SMG
			}, 12f);
			DropItem(target);
			break;
		}
		case 1:
			kit.Group(target, 8, Gang, new WeaponHash[2]
			{
				WeaponHash.MicroSMG,
				WeaponHash.Pistol
			}, 14f);
			if (kit.Enemies.Count > 0)
			{
				carrier = kit.Enemies[rng.Next(kit.Enemies.Count)];
				if (carrier.AttachedBlip != null)
				{
					carrier.AttachedBlip.Color = BlipColor.Green;
					carrier.AttachedBlip.Name = "Груз у него";
				}
			}
			break;
		case 2:
		{
			missionCar = kit.Car("brickade", target, rng.Next(360), persistent: true);
			if (!(missionCar != null))
			{
				break;
			}
			kit.Vehicles.Remove(missionCar);
			Blip blip = missionCar.AddBlip();
			blip.Color = BlipColor.Blue;
			blip.Name = "Brickade с грузом";
			Model model = new Model(Mercs[0]);
			if (model.Request(3000))
			{
				driver = missionCar.CreatePedOnSeat(VehicleSeat.Driver, model);
				model.MarkAsNoLongerNeeded();
				if (driver != null)
				{
					kit.Arm(driver, WeaponHash.SMG, blip: false);
					driver.Task.CruiseWithVehicle(missionCar, 16f);
				}
			}
			kit.ChaserWave(target, "mesa3", 1, 2, Mercs, WeaponHash.CarbineRifle);
			break;
		}
		default:
			missionCar = kit.Car("buzzard2", target, rng.Next(360), persistent: true);
			if (missionCar != null)
			{
				kit.Vehicles.Remove(missionCar);
				Blip blip = missionCar.AddBlip();
				blip.Color = BlipColor.Blue;
				blip.Name = "Вертолёт с грузом";
			}
			kit.Group(target, 8, Mercs, new WeaponHash[2]
			{
				WeaponHash.CarbineRifle,
				WeaponHash.PumpShotgun
			}, 18f);
			break;
		}
	}

	private void DropItem(Vector3 at)
	{
		item = kit.Item(HangarCatalog.CrateModels[Math.Max(0, Math.Min(7, job.Type))].Replace("_l_", "_s_"), at + new Vector3(0f, 0f, 0.3f));
		if (item != null)
		{
			Blip blip = item.AddBlip();
			blip.Color = BlipColor.Green;
			blip.Name = "Груз";
		}
	}

	private void Collected(PlayerState state, Action save)
	{
		job.Stage = 1;
		HangarCore.Update(state, job);
		try
		{
			save();
		}
		catch (Exception ex)
		{
			GssiLog.Write("hangar source save: " + ex.Message);
		}
		SetGoal(Home(), "Ангар", BlipColor.Yellow);
		nextWave = Game.GameTime + 40000;
		Notification.PostTicker("Груз у вас. Возвращайтесь к ангару.", isImportant: true);
	}

	private void TickLand(PlayerState state, Action save, Ped me)
	{
		if (missionCar == null || !missionCar.Exists() || missionCar.IsDead)
		{
			EndJob(state, success: false, canceled: false, save, "грузовик уничтожен");
			return;
		}
		if (!me.IsInVehicle(missionCar))
		{
			if (goal != null && goal.Exists())
			{
				goal.Delete();
				goal = null;
			}
			return;
		}
		if (goal == null || !goal.Exists())
		{
			SetGoal(drop, "Покупатель", BlipColor.Yellow);
		}
		if (waves < 2 && Game.GameTime >= nextWave && missionCar.Position.DistanceTo(drop) > 300f)
		{
			kit.ChaserWave(me.Position, "mesa3", 2, 2, Mercs, WeaponHash.SMG);
			waves++;
			nextWave = Game.GameTime + 100000;
		}
		float num = missionCar.Position.DistanceTo(drop);
		if (num < 50f)
		{
			World.DrawMarker(MarkerType.Cylinder, drop - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(6f, 6f, 1.2f), Color.FromArgb(110, 240, 200, 80));
		}
		if (num < 7f && missionCar.Speed < 2f)
		{
			me.Task.LeaveVehicle(missionCar, closeDoor: false);
			EndJob(state, success: true, canceled: false, save, null);
		}
	}

	private void TickAir(PlayerState state, Action save, Ped me)
	{
		if (missionCar == null || !missionCar.Exists() || missionCar.IsDead)
		{
			EndJob(state, success: false, canceled: false, save, "самолёт уничтожен");
			return;
		}
		if (job.Drops >= airDrops.Length)
		{
			EndJob(state, success: true, canceled: false, save, null);
			return;
		}
		Vector3 vector = airDrops[job.Drops];
		if (!me.IsInVehicle(missionCar))
		{
			if (goal != null && goal.Exists())
			{
				goal.Delete();
				goal = null;
			}
			return;
		}
		if (goal == null || !goal.Exists())
		{
			SetGoal(vector, "Точка сброса " + (job.Drops + 1) + "/" + airDrops.Length, BlipColor.Yellow);
		}
		World.DrawMarker(MarkerType.Cylinder, vector - new Vector3(0f, 0f, 2f), Vector3.Zero, Vector3.Zero, new Vector3(20f, 20f, 120f), Color.FromArgb(70, 240, 200, 80));
		if (!(new Vector2(missionCar.Position.X - vector.X, missionCar.Position.Y - vector.Y).Length() < 60f) || !(missionCar.Position.Z - vector.Z < 200f))
		{
			return;
		}
		GssiHint.Frame("~INPUT_CONTEXT~ Сбросить груз");
		if (Game.IsControlJustPressed(Control.Context))
		{
			job.Drops++;
			HangarCore.Update(state, job);
			try
			{
				save();
			}
			catch (Exception ex)
			{
				GssiLog.Write("hangar drop save: " + ex.Message);
			}
			Notification.PostTicker("~g~Груз сброшен~s~ (" + job.Drops + "/" + airDrops.Length + ")", isImportant: true);
			if (goal != null && goal.Exists())
			{
				goal.Delete();
			}
			goal = null;
		}
	}

	private void EndJob(PlayerState state, bool success, bool canceled, Action save, string why)
	{
		HangarCore.Job job = this.job;
		state.Bank = Game.Player.Money;
		try
		{
			HangarCore.Finish(state, job, success, canceled, save);
		}
		catch (Exception ex)
		{
			GssiLog.Write("hangar finish failed: " + ex.Message);
			return;
		}
		Game.Player.Money = (int)Math.Min(2147483647L, Math.Max(0L, state.Bank));
		if (job.Kind == 0)
		{
			if (!canceled)
			{
				Bump(state, "stealTries", 1L);
			}
			if (success)
			{
				Bump(state, "steals", 1L);
			}
			Notification.PostTicker(success ? ("~g~Груз доставлен в ангар~s~: " + HangarCatalog.CargoNames[job.Type] + " +" + job.Crates) : ("~r~Добыча груза провалена~s~" + ((why != null) ? (": " + why) : "")), isImportant: true);
		}
		else if (canceled)
		{
			Notification.PostTicker("~r~Транспорт не загрузился, груз остался в ангаре.", isImportant: true);
		}
		else
		{
			Bump(state, "saleTries", 1L);
			if (job.Payout > 0)
			{
				Bump(state, "sales", 1L);
				Bump(state, "earned", job.Payout);
			}
			Notification.PostTicker(((job.Payout > 0) ? "~g~" : "~r~") + "Продажа завершена~s~: $" + job.Payout.ToString("N0") + ((why != null) ? (" (" + why + ")") : ""), isImportant: true);
		}
		try
		{
			save();
		}
		catch
		{
		}
		GssiLog.Write("hangar job end kind " + job.Kind + " success " + success + " pay " + job.Payout + ((why != null) ? (" " + why) : ""));
		CleanupJob();
	}

	private void CleanupJob()
	{
		smSteal.Cleanup();
		fmRun.Cleanup();
		if (goal != null && goal.Exists())
		{
			goal.Delete();
		}
		if (missionCar != null && missionCar.Exists())
		{
			if (missionCar.AttachedBlip != null)
			{
				missionCar.AttachedBlip.Delete();
			}
			missionCar.IsPersistent = false;
			missionCar.MarkAsNoLongerNeeded();
		}
		kit.Clear(deleteVehicles: true);
		goal = null;
		missionCar = null;
		driver = null;
		carrier = null;
		item = null;
		job = null;
		spawned = false;
		waves = 0;
		airDrops = new Vector3[0];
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
				blip = BlipReg.Make(HangarCatalog.Sites[num].Entrance);
				OwnBlip.Style(blip);
				blip.Sprite = BlipSprite.GTAOHangar;
				blip.IsShortRange = true;
				blip.Name = "Ангар";
			}
		}
	}

	internal string Summary(PlayerState state)
	{
		BusinessState businessState = HangarCore.Owned(state);
		if (businessState == null)
		{
			return null;
		}
		int[] c = HangarCore.Cargo(state, businessState);
		int num = HangarCore.RoosterLeftMs(state);
		return "Ангар " + HangarCatalog.Sites[businessState.Location].Name + ": груз " + HangarCore.Total(c) + "/50 ($" + HangarCore.SaleValue(c, -1).ToString("N0") + ")" + ((num > 0) ? (", Рустер вернётся через " + (num / 60000 + 1) + " мин") : (HangarCore.RoosterBusy(state) ? ", груз Рустер ожидает разгрузки" : ""));
	}

	internal void Cleanup()
	{
		Leave(animate: false);
		CleanupJob();
		if (blip != null && blip.Exists())
		{
			blip.Delete();
		}
		blip = null;
		blipLocation = -1;
	}
}
