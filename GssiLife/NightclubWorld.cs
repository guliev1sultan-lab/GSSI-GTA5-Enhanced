using System;
using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class NightclubWorld
{
	private static readonly int[] DjLightIndex = new int[4] { 1, 3, 2, 4 };

	private static readonly string[] DjPosters = new string[4] { "solomun", "taleofus", "dixon", "madonna" };

	private static readonly string[] CrowdModels = new string[6] { "a_f_y_clubcust_01", "a_f_y_clubcust_02", "a_f_y_clubcust_03", "a_m_y_clubcust_01", "a_m_y_clubcust_02", "a_m_y_clubcust_03" };

	internal static readonly Vector3[] Bars = new Vector3[4]
	{
		new Vector3(-1578.36f, -3015.802f, -78.755f),
		new Vector3(-1585.884f, -3012.447f, -75.753f),
		new Vector3(-1576.411f, -3015.802f, -78.755f),
		new Vector3(-1585.172f, -3015.947f, -75.755f)
	};

	internal static readonly float[] BarHeadings = new float[4] { -180f, -90f, -180f, 320f };

	internal static readonly string[] BarDict = new string[4] { "anim@amb@nightclub@mini@drinking@bar@drink_v2@idle_a", "anim@amb@nightclub@mini@drinking@bar@drink@idle_a", "anim@amb@nightclub@mini@drinking@bar@drink@idle_a", "anim@amb@nightclub@mini@drinking@bar@drink_v2@idle_a" };

	private static readonly Vector3[] Bouncers = new Vector3[3]
	{
		new Vector3(-1606.318f, -3007.498f, -77f),
		new Vector3(-1613.022f, -3005.735f, -76f),
		new Vector3(-1568.605f, -3002.794f, -77f)
	};

	private static readonly float[] BouncerHeadings = new float[3] { -127f, -127f, 144f };

	private static readonly string[] Agents = new string[1] { "s_m_m_ciasec_01" };

	private static readonly string[] Thieves = new string[3] { "g_m_y_mexgoon_01", "g_m_y_mexgoon_02", "g_m_y_famca_01" };

	private readonly OfficeGarageInterior interior = new OfficeGarageInterior();

	private readonly NightclubScreen screen = new NightclubScreen();

	private readonly NightclubSource source = new NightclubSource();

	private readonly ChairSeat seat = new ChairSeat();

	private readonly SafeScene safeScene = new SafeScene();

	private readonly McMissionKit kit = new McMissionKit();

	private readonly McMissionKit raidKit = new McMissionKit();

	private readonly List<Ped> performers = new List<Ped>();

	private readonly List<Ped> podium = new List<Ped>();

	private readonly Ped[] bartenders = new Ped[Bars.Length];

	private readonly Ped[] guards = new Ped[Bouncers.Length];

	private readonly NightclubBar bar = new NightclubBar();

	private readonly NightclubTrouble trouble = new NightclubTrouble();

	private readonly NightclubDance dance = new NightclubDance();

	private readonly NightclubOfficeIntro officeIntro = new NightclubOfficeIntro();

	private readonly NightclubWarehouse warehouse = new NightclubWarehouse();

	private readonly NightclubCrowd crowd = new NightclubCrowd();

	private readonly NightclubFx fx = new NightclubFx();

	private readonly NightclubManager manager = new NightclubManager();

	private static readonly string[] BartenderModels = new string[4] { "s_m_y_clubbar_01", "s_f_y_clubbar_01", "s_f_y_clubbar_01", "s_m_y_clubbar_01" };

	private static readonly Vector3[] BartenderOnline = new Vector3[4]
	{
		new Vector3(-1578.451f, -3016.493f, -79.082f),
		new Vector3(-1584.972f, -3013.211f, -75.924f),
		new Vector3(-1576.951f, -3016.5f, -79.0059f),
		new Vector3(-1584.764f, -3015.29f, -76.081f)
	};

	private static readonly float[] BartenderOnlineHeading = new float[4] { 358f, 82.44f, 356.2f, 141.8f };

	private readonly Dictionary<int, Ped> visitors = new Dictionary<int, Ped>();

	private readonly Random rng = new Random();

	private Ped outsideBouncer;

	private Ped yohan;

	private int yohanSignature = -1;

	private Blip blip;

	private int blipLocation = -1;
	private int blipEntVer = -1;

	private int exteriorCase = -1;

	private int exteriorDj = -1;

	private bool inside;

	private int nextCrowdUpdate;

	private int nextStaffUpdate;

	private int staffDj = -1;

	private int staffDancers = -1;

	private int lastTick = -1;

	private int checkpointMs;

	private int nextDoor;

	private NightclubCore.Job job;

	private int jobTick;

	private int waves;

	private int nextWave;

	private Vehicle missionCar;

	private Ped vip;

	private Blip goal;

	private Vector3[] points = new Vector3[0];

	private bool spawned;

	private bool raidLoaded;

	private bool raidSpawned;

	private int raidWave;

	private int raidTick;

	private int itemsHeld;

	private int itemsBack;

	private Blip raidBlip;

	private readonly List<Prop> loot = new List<Prop>();

	private readonly List<Ped> thieves = new List<Ped>();

	private NightclubMission mission;

	private bool remoteScreen;

	internal Func<bool> HasTerrorbyte
	{
		set
		{
			warehouse.HasTerrorbyte = value;
		}
	}

	internal Action DriveTerrorbyte
	{
		set
		{
			warehouse.DriveTerrorbyte = value;
		}
	}

	internal bool RemoteActive => remoteScreen && screen.Active;

	internal static NightclubWorld Instance;

	internal NightclubWorld()
	{
		Instance = this;
	}

	internal string PhonePromotion(PlayerState state, Action save)
	{
		BusinessState b = NightclubCore.Owned(state);
		if (b == null) return "Нет клуба";
		NightclubCore.Setup(state, b);
		if (NightclubCore.ReadJob(state) != null) return "Уже идёт задание клуба";
		int cd = NightclubCore.ManagementCooldownLeft(state, b);
		if (cd > 0) return "Перерыв: следующая реклама через " + (cd / 60000 + 1) + " мин";
		return StartPromotion(state, b, save) ? null : "Сейчас нельзя начать рекламу";
	}

	internal string PhoneSale(PlayerState state, Action save)
	{
		BusinessState b = NightclubCore.Owned(state);
		if (b == null) return "Нет клуба";
		NightclubCore.Setup(state, b);
		if (NightclubCore.GoodsValue(NightclubCore.Stock(state, b), -1) <= 0) return "Нечего продавать";
		if (NightclubCore.ReadJob(state) != null) return "Уже идёт задание клуба";
		int cd = NightclubCore.SellCooldownLeft(state, b);
		if (cd > 0) return "Перерыв: следующая продажа через " + (cd / 60000 + 1) + " мин";
		return StartSale(state, b, -1, save) ? null : "Сейчас нельзя начать продажу";
	}

	internal string PhoneSource(PlayerState state, int g, Action save)
	{
		BusinessState b = NightclubCore.Owned(state);
		if (b == null) return "Нет клуба";
		NightclubCore.Setup(state, b);
		return source.Start(state, b, g, save);
	}

	internal bool ManagesVehicle(Vehicle v)
	{
		return v != null && (v == missionCar || kit.Vehicles.Contains(v) || raidKit.Vehicles.Contains(v) || (mission != null && mission.ManagesVehicle(v)) || source.Manages(v) || warehouse.Manages(v));
	}

	internal bool OpenRemote(PlayerState state, Action save, Action closed)
	{
		BusinessState b = NightclubCore.Owned(state);
		if (b == null || inside || screen.Active)
		{
			return false;
		}
		NightclubCore.Setup(state, b);
		screen.Open(state, b, save, () => StartPromotion(state, b, save), (int g) => StartSale(state, b, g, save), closed);
		remoteScreen = screen.Active;
		return remoteScreen;
	}

	internal void Tick(PlayerState state, bool menuOpen, Action save)
	{
		BusinessState b = NightclubCore.Owned(state);
		if (b != null)
		{
			NightclubCore.Setup(state, b);
		}
		UpdateBlip(b);
		BusinessKit.OtherBlips(state, "nightclub", NightclubCatalog.Sites.Length, (int i) => NightclubCatalog.Sites[i].Entrance, b, (int)BlipSprite.NightclubProperty, "Ночной клуб");
		UpdateExterior(state, b);
		Operate(state, b, save);
		TickJob(state, save);
		source.Tick(state, save);
		TickRaid(state, b, save);
		if (remoteScreen)
		{
			if (screen.Active)
			{
				screen.Tick();
				return;
			}
			remoteScreen = false;
		}
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists() || b == null)
		{
			if (inside)
			{
				Leave(animate: false);
			}
			if (warehouse.Inside)
			{
				warehouse.Leave();
			}
			return;
		}
		if (!inside && !warehouse.Inside && ReloadResume.Pending("club"))
		{
			BusinessState resumed = ResumeAfterReload(state, b, me);
			if (resumed != null)
			{
				b = resumed;
			}
		}
		NightclubCatalog.Site site = NightclubCatalog.Sites[b.Location];
		warehouse.ExitToStreet = site.Entrance;
		warehouse.Entrance = site.Entrance;
		warehouse.SaveRef = save;
		clubStateRef = state;
		if (warehouse.Inside || (warehouse.MenuOpen && !inside))
		{
			warehouse.Tick(state, b, save);
			if (warehouse.TakeReturnToClub())
			{
				ReturnFromWarehouse(state, b, me);
			}
		}
		else if (warehouse.TakeReturnToClub())
		{
			ReturnFromWarehouse(state, b, me);
		}
		else if (inside)
		{
			if (me.IsDead || me.Position.DistanceTo(NightclubCatalog.Probe) > 90f)
			{
				Leave(animate: false);
				return;
			}
			if (safeScene.Active)
			{
				safeScene.Tick(menuOpen);
				return;
			}
			if (screen.Active)
			{
				screen.Tick();
				return;
			}

			if (!menuOpen && !TextInput.Active && appliedSig != null && appliedSig != RenoSig(state, b))
			{
				GssiLog.Write("club: renovation while inside - reload");
				ClearPeople();
				BusinessKit.ReloadInPlace("club", me, site.Entrance, delegate
				{
					ApplySets(state, b, refresh: false);
					return interior.InteriorId;
				});
				SpawnPeople(state, b);
				return;
			}
			if (seat.Seated)
			{
				seat.StandUp(me);
				RefreshInside(state, b, me);
				SpawnPeople(state, b);
			}
			if (Game.GameTime >= nextStaffUpdate)
			{
				SpawnPeople(state, b);
			}
			UpdateCrowd(state, b, me);

			if (dance.Active)
			{
				if (lastDanceTick > 0 && Game.GameTime > lastDanceTick)
				{
					NightclubTrophies.AddDance(state, b, Math.Min(5000, Game.GameTime - lastDanceTick));
				}
				lastDanceTick = Game.GameTime;
			}
			else
			{
				lastDanceTick = 0;
			}
			if (officeIntro.Active)
			{
				officeIntro.Tick();
			}
			else if (!menuOpen && officeIntro.ShouldStart(me, state))
			{
				officeIntro.Start(me, state, save);
			}
			else if (dance.Active)
			{
				dance.Tick(me);
			}
			else
			{
				if ((!menuOpen && warehouse.TickClub(me, state, b, save, delegate
				{
					Leave(animate: false);
				})) || bar.Tick(me, state, NightclubCore.Popularity(state, b) / 10, bartenders, save))
				{
					return;
				}
				int num = trouble.Tick(me);
				if (num > 0)
				{
					NightclubTrophies.AddTrouble(state, b);
					NightclubCore.SetPopularity(state, b, NightclubCore.Popularity(state, b) + num);
					ApplySets(state, b, refresh: false);
					try
					{
						save();
					}
					catch
					{
					}
				}
				if (!menuOpen && dance.Tick(me))
				{
					return;
				}
				if (manager.TickPanel(state, b, me, menuOpen || Game.GameTime < nextDoor, save))
				{
					return;
				}

				if (BusinessBank.SafeOf(b.Id) > 0 && me.Position.DistanceTo(NightclubCatalog.SafeMarker) <= me.Position.DistanceTo(NightclubCatalog.DeskMarker) && Door(me, menuOpen, NightclubCatalog.SafeMarker, "~INPUT_CONTEXT~ Сейф клуба: $" + BusinessBank.SafeOf(b.Id).ToString("N0")))
				{
					if (!safeScene.Start(me, NightclubCatalog.SafeMarker, delegate
					{
						CollectSafe(state, b, save);
					}, NightclubCatalog.SafeSceneOrigin, NightclubCatalog.SafeSceneHeading))
					{
						CollectSafe(state, b, save);
					}
				}
				else if (Door(me, menuOpen, NightclubCatalog.InteriorDoor, "~INPUT_CONTEXT~ Выйти из клуба"))
				{
					bool left = true;
					if (ExteriorDataClub.WalkOut(b.Location, me, site.Entrance)) nextDoor = Game.GameTime + 800; else left = Move(me, site.Entrance);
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
					if (!Door(me, menuOpen, NightclubCatalog.DeskMarker, "~INPUT_CONTEXT~ Сесть за компьютер"))
					{
						return;
					}
					try
					{
						if (!seat.Sit(me))
						{
							GssiLog.Write("club: seat unavailable, opening standing");
						}
						screen.Open(state, b, save, () => StartPromotion(state, b, save), (int g) => StartSale(state, b, g, save), delegate
						{
							seat.StandUp(Game.Player.Character);
							if (inside && me.Exists() && !me.IsDead && !(me.Position.DistanceTo(NightclubCatalog.Probe) > 90f))
							{
								RefreshInside(state, b, Game.Player.Character);
								SpawnPeople(state, b);
							}
						});
					}
					catch (Exception ex)
					{
						screen.Close(animate: false);
						seat.StandUp(me);
						GssiLog.Write("club computer open: " + ex.Message);
						Notification.PostTicker("~r~Не удалось открыть компьютер клуба.", isImportant: true);
					}
				}
			}
		}
		else
		{
			BusinessKit.Release("nightclub");

			if (outsideBouncer != null && outsideBouncer.Exists())
			{
				outsideBouncer.Delete();
			}
			outsideBouncer = null;
			warehouse.TickStreet(me, state, b, menuOpen);
			if (me.Position.DistanceTo(site.Entrance) < 3f && me.IsInVehicle())
			{
				GssiHint.Frame("Выйдите из машины, чтобы войти в клуб.");
			}
			else if (Door(me, menuOpen, site.Entrance, "~INPUT_CONTEXT~ Войти в клуб"))
			{
				bool scene = ExteriorDataClub.WalkIn(b.Location, me);
				Enter(state, b, me);
				if (scene && Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT)) Screen.FadeIn(600);
			}
		}
	}

	private bool Door(Ped me, bool menuOpen, Vector3 at, string text)
	{
		if (menuOpen || me.IsDead || me.IsInVehicle() || Game.GameTime < nextDoor || me.Position.DistanceTo(at) > 2.2f)
		{
			return false;
		}
		GssiHint.Frame(text);
		return Game.IsControlJustPressed(Control.Context);
	}

	private bool Move(Ped me, Vector3 to)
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

	private void Enter(PlayerState state, BusinessState b, Ped me)
	{
		Enter(state, b, me, NightclubCatalog.InteriorDoor, -1f);
	}

	private void ReturnFromWarehouse(PlayerState state, BusinessState b, Ped me)
	{
		if (Enter(state, b, me, NightclubWarehouse.ClubArrival, 180f))
		{
			warehouse.Leave();
		}
		else
		{
			GssiLog.Write("club: return from warehouse failed - player stays in warehouse");
		}
		Screen.FadeIn(600);
	}

	private bool Enter(PlayerState state, BusinessState b, Ped me, Vector3 at, float heading)
	{
		if (!interior.Load("ba_int_placement_ba_interior_0_dlc_int_01_ba_milo_", NightclubCatalog.Probe))
		{
			Screen.FadeIn(300);
			Notification.PostTicker("~r~Интерьер клуба не загрузился.", isImportant: true);
			return false;
		}

		if (ApplySets(state, b))
		{
			bool again = BusinessKit.ReadyAt(NightclubCatalog.Probe, 12000);
			GssiLog.Write("club: interior ready again after refresh " + again);
		}
		inside = true;
		BusinessKit.Use(b);
		if (!BusinessKit.MoveSafe(me, at, heading))
		{
			inside = false;
			interior.Dispose();
			Notification.PostTicker("~r~Интерьер клуба не загрузился.", isImportant: true);
			return false;
		}
		GssiLog.Write("club: enter " + b.Location + " (" + b.Id + ")");
		InsideTail(state, b);
		return true;
	}

	private void InsideTail(PlayerState state, BusinessState b)
	{
		nextDoor = Game.GameTime + 800;
		state.Data["club.lastInside"] = b.Id;
		InteriorMapFix.Resume(NightclubCatalog.Sites[b.Location].Entrance);
		seat.Place(NightclubCatalog.ChairPos, 340f);
		NightclubCrowd.PurgeLeftovers(IsOurPed);
		crowd.Begin();
		fx.Begin();
		SpawnPeople(state, b);
		trouble.Enter();
	}

	private BusinessState ResumeAfterReload(PlayerState state, BusinessState b, Ped me)
	{
		int cur = ReloadResume.PlayerInterior();
		if (cur == 0 || me.IsDead)
		{
			return null;
		}
		bool inClub = cur == ReloadResume.InteriorAt(NightclubCatalog.Probe);
		bool inWarehouse = !inClub && cur == ReloadResume.InteriorAt(NightclubWarehouse.ProbePoint);
		if ((!inClub && !inWarehouse) || !ReloadResume.Claim("club"))
		{
			return null;
		}
		int floor = 0;
		if (inWarehouse)
		{
			for (int i = 1; i <= 5 && floor == 0; i++)
			{
				if (Function.Call<bool>(Hash.IS_INTERIOR_ENTITY_SET_ACTIVE, cur, "Int02_ba_floor0" + i))
				{
					floor = i;
				}
			}
			if (floor == 0)
			{
				floor = 1;
			}
		}
		List<BusinessState> mine = BusinessKit.All(state, "nightclub", NightclubCatalog.Sites.Length);
		BusinessState pick = null;
		if (state.Data.TryGetValue("club.lastInside", out var lastId))
		{
			pick = mine.Find((BusinessState x) => x.Id == lastId);
		}
		if (pick == null && (floor == 5 || mine.Count > 1))
		{
			string tbId = TerrorbyteCore.ClubId(state);
			pick = mine.Find((BusinessState x) => x.Id == tbId);
		}
		if (pick == null)
		{
			pick = b;
		}
		NightclubCore.Setup(state, pick);
		BusinessKit.Use(pick);
		if (inWarehouse)
		{
			NightclubCatalog.Site site = NightclubCatalog.Sites[pick.Location];
			warehouse.ExitToStreet = site.Entrance;
			warehouse.Entrance = site.Entrance;
			if (!warehouse.Resume(state, pick, floor))
			{
				GssiLog.Write("club: resume after reload - warehouse not ready, nothing changed");
				return null;
			}
			InteriorMapFix.Resume(site.Entrance);
			ReloadResume.Log("club", "warehouse B" + floor + ", club " + pick.Location + " (" + pick.Id + ")");
			return pick;
		}
		if (!interior.Load("ba_int_placement_ba_interior_0_dlc_int_01_ba_milo_", NightclubCatalog.Probe) || ReloadResume.PlayerInterior() != interior.InteriorId)
		{
			interior.Dispose();
			GssiLog.Write("club: resume after reload - club interior not ready, nothing changed");
			return null;
		}
		ApplySets(state, pick, refresh: false);
		inside = true;
		InsideTail(state, pick);
		ReloadResume.Log("club", "club " + pick.Location + " (" + pick.Id + ")");
		return pick;
	}

	private static void CollectSafe(PlayerState state, BusinessState business, Action save)
	{
		VaultMenu.Open(business.Id, "Сейф клуба", save);
	}

	private void Leave(bool animate = true)
	{
		safeScene.Cancel();
		bar.Reset(Game.Player.Character);
		trouble.Leave();
		dance.Stop(Game.Player.Character);
		officeIntro.Finish();
		screen.Close(animate);
		seat.Remove();
		ClearPeople();
		fx.Clear();
		manager.Close();
		interior.Dispose();
		inside = false;
		appliedSig = null;
		appliedTrophySig = null;
	}

	private void RefreshInside(PlayerState state, BusinessState b, Ped me)
	{
		if (!ApplySets(state, b, refresh: false) || me == null || !me.Exists() || me.IsDead)
		{
			return;
		}
		ClearPeople();
		BusinessKit.ReloadInPlace("club", me, NightclubCatalog.Sites[b.Location].Entrance, () => interior.InteriorId);
	}

	private bool ApplySets(PlayerState state, BusinessState b, bool refresh = true)
	{
		int id = interior.InteriorId;
		if (id == 0)
		{
			return false;
		}
		int num = Math.Max(0, Math.Min(2, b.InteriorStyle));
		int num2 = NightclubCore.Dj(state, b);
		int num3 = DjLightIndex[num2];
		int num4 = NightclubCatalog.Light(b);
		int num5 = NightclubCore.Popularity(state, b);

		bool changed = interior.Sets(delegate(Action<string, bool> action)
		{
			for (int i = 0; i < 3; i++)
			{
				action(NightclubCatalog.StyleSets[i], i == num);
				action(NightclubCatalog.PodiumSets[i], i == num && NightclubCatalog.Dancers(b) > 0);
			}
			for (int i = 0; i < 9; i++)
			{
				action(NightclubCatalog.ClubNameSets[i], i == NightclubCatalog.Name(b));
			}
			for (int j = 1; j <= 4; j++)
			{
				action("Int01_ba_dj0" + j, j == num3);
				for (int k = 1; k <= 4; k++)
				{
					action("DJ_0" + j + "_Lights_0" + k, j == num3 && k == num4 + 1);
				}
			}

			action("Int01_ba_lightgrid_01", arg2: true);
			action("light_rigs_off", arg2: true);
			action("int01_ba_lights_screen", num3 == 0);
			action("Int01_ba_Screen", arg2: false);
			action("Int01_ba_equipment_setup", arg2: true);
			action("Int01_ba_equipment_upgrade", b.EquipmentLevel > 0);
			action("Int01_ba_security_upgrade", b.SecurityLevel > 0);
			action("Int01_ba_bar_content", arg2: true);
			action("Int01_ba_booze_01", num5 >= 200);
			action("Int01_ba_booze_02", num5 >= 400);
			action("Int01_ba_booze_03", num5 >= 600);
			action("Int01_ba_dry_ice", b.PersonalQuarters);
			action("Int01_ba_trad_lights", num == 0);
			action("Int01_ba_Clutter", arg2: false);
			action("Int01_ba_Worklamps", arg2: false);
			NightclubTrophies.Apply(action, state, b);
		});
		NightclubTrophies.Tint(id, state, b);
		string trophySig = NightclubTrophies.Sig(state, b);
		if (trophySig != appliedTrophySig)
		{
			if (appliedTrophySig != null)
			{
				changed = true;
			}
			appliedTrophySig = trophySig;
			GssiLog.Write("club trophy: " + NightclubTrophies.Summary(state, b));
		}

		for (int k = 1; k <= 4; k++)
		{
			int model = Game.GenerateHash("ba_rig_dj_all_lights_0" + k + "_off");
			Function.Call(Hash.REMOVE_MODEL_HIDE, -1604.6643f, -3012.5828f, -80f, 20f, model, false);
			if (k != num4 + 1)
			{
				Function.Call(Hash.CREATE_MODEL_HIDE, -1604.6643f, -3012.5828f, -80f, 20f, model, true);
			}
		}
		if (changed && refresh)
		{
			BusinessKit.RefreshIfLoaded(id, "club");
			GssiLog.Write("club: sets changed, style " + num + " light " + num4 + " dj " + num2 + " - refresh");
		}
		appliedSig = RenoSig(state, b);
		return changed;
	}

	private string appliedSig;

	private string appliedTrophySig;

	private int lastDanceTick;

	private PlayerState clubStateRef;

	private static string RenoSig(PlayerState state, BusinessState b)
	{
		return BusinessKit.Sig(b, NightclubCatalog.Light(b), NightclubCatalog.Name(b), NightclubCatalog.Dancers(b));
	}

	private Ped Spawn(string model, Vector3 at, float heading, List<Ped> group = null)
	{
		Model model2 = new Model(model);
		if (!model2.IsInCdImage || !model2.Request(3000))
		{
			return null;
		}
		Ped ped = World.CreatePed(model2, at, heading);
		model2.MarkAsNoLongerNeeded();
		if (ped == null || !ped.Exists())
		{
			return null;
		}
		ped.IsPersistent = true;
		ped.BlockPermanentEvents = true;
		ped.CanRagdoll = false;
		ped.Heading = heading;
		group?.Add(ped);
		return ped;
	}

	private static bool Anim(Ped p, string dict, string clip)
	{
		Function.Call(Hash.REQUEST_ANIM_DICT, dict);
		int num = Game.GameTime + 1500;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict) && Game.GameTime < num)
		{
			Script.Yield();
		}
		if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict))
		{
			return false;
		}
		p.Task.PlayAnimation(dict, clip, 8f, -8f, -1, AnimationFlags.Loop, 0f);
		return true;
	}

	private bool IsOurPed(Ped p)
	{
		return crowd.IsOurs(p) || manager.IsOurs(p) || Array.IndexOf(bartenders, p) >= 0;
	}

	private void SpawnPeople(PlayerState state, BusinessState b)
	{
		nextStaffUpdate = Game.GameTime + 10000;
		Ped me = Game.Player.Character;
		if (interior.InteriorId == 0 || me == null || !me.Exists() || !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me))
		{
			nextStaffUpdate = Game.GameTime + 1000;
			return;
		}
		for (int i = 0; i < bartenders.Length; i++)
		{
			if (bartenders[i] != null && bartenders[i].Exists() && !bartenders[i].IsDead)
			{
				continue;
			}
			PropertyStaff.Delete(ref bartenders[i]);
			Function.Call(Hash.REQUEST_ANIM_DICT, BarDict[i]);
			int num4 = Game.GameTime + 1500;
			while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, BarDict[i]) && Game.GameTime < num4)
			{
				Script.Yield();
			}
			bool animOk = Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, BarDict[i]);
			Vector3 vector = animOk ? Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_POSITION, BarDict[i], "idle_a_bartender", Bars[i].X, Bars[i].Y, Bars[i].Z, 0f, 0f, BarHeadings[i], 0.01f, 2) : Vector3.Zero;
			Vector3 vector2 = animOk ? Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_ROTATION, BarDict[i], "idle_a_bartender", Bars[i].X, Bars[i].Y, Bars[i].Z, 0f, 0f, BarHeadings[i], 0.01f, 2) : Vector3.Zero;

			bool fromAnim = false;

			Ped ped = fromAnim ? Spawn(BartenderModels[i], vector, vector2.Z) : Spawn(BartenderModels[i], BartenderOnline[i], BartenderOnlineHeading[i]);
			bartenders[i] = ped;
			if (ped == null)
			{
				continue;
			}
			if (fromAnim)
			{
				ped.IsPositionFrozen = true;
				Anim(ped, BarDict[i], "idle_a_bartender");
			}
			else
			{
				Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, ped, "WORLD_HUMAN_STAND_IMPATIENT", 0, true);
			}
		}
		UpdateYohan(state, b);
	}

	private static bool GroupPresent(List<Ped> group, int expected)
	{
		return group.Count == expected && group.TrueForAll((Ped p) => p != null && p.Exists() && !p.IsDead);
	}

	private void SpawnDj(int dj)
	{
		if (dj == 1)
		{
			Ped ped = Spawn("ig_talmm", new Vector3(-1603.215f, -3011.961f, -78.8f), -100f, performers);
			if (ped != null)
			{
				ped.IsPositionFrozen = true;
				Anim(ped, "anim@amb@nightclub@djs@tale_of_us@", "tou_dance_a_mm");
			}
			Ped ped2 = Spawn("ig_talcc", new Vector3(-1603.152f, -3013.042f, -78.8f), -95f, performers);
			if (ped2 != null)
			{
				ped2.IsPositionFrozen = true;
				Anim(ped2, "anim@amb@nightclub@djs@tale_of_us@", "tou_dance_a_cc");
			}
			return;
		}
		string[] array = new string[4] { "ig_sol", "", "ig_dix", "ig_djblamadon" };
		string[] array2 = new string[4] { "anim@amb@nightclub@djs@solomun@", "", "anim@amb@nightclub@djs@dixon@", "anim@amb@nightclub@djs@black_madonna@" };
		string[] array3 = new string[4] { "sol_dance_a_sol", "", "dixn_dance_a_dixon", "dance_a_loop_blamadon" };
		Ped ped3 = Spawn(array[dj], new Vector3(-1603.072f, -3012.484f, -78.8f), -84f, performers);
		if (ped3 != null)
		{
			ped3.IsPositionFrozen = true;
			Anim(ped3, array2[dj], array3[dj]);
		}
	}

	private void SpawnDancers(int dancers)
	{
		if (dancers <= 0)
		{
			return;
		}
		int num = (dancers - 1) / 3;
		int num2 = (dancers - 1) % 3;
		string[] array = new string[3] { "u_f_y_dancerave_01", "u_f_y_dancelthr_01", "u_f_y_danceburl_01" };
		string[] array2 = new string[3] { "u_m_y_dancerave_01", "u_m_y_dancelthr_01", "u_m_y_danceburl_01" };
		for (int i = 0; i < 2; i++)
		{
			bool flag = num2 switch
			{
				2 => i == 1,
				1 => true,
				_ => false,
			};
			Vector3 at = ((i == 0) ? new Vector3(-1596.169f, -3007.991f, -79.15f) : new Vector3(-1598.478f, -3015.765f, -79.15f));
			Ped ped = Spawn(flag ? array2[num] : array[num], at, (i == 0) ? (-173f) : (-40f), podium);
			if (ped != null)
			{
				ped.IsPositionFrozen = true;
				Anim(ped, "anim@amb@nightclub@dancers@podium_dancers@", flag ? "hi_dance_facedj_17_v2_male^5" : "hi_dance_facedj_17_v2_female^2");
			}
		}
	}

	private void UpdateCrowd(PlayerState state, BusinessState b, Ped player)
	{
		crowd.Tick(state, b, player, interior.InteriorId);
		manager.TickOffice(state, b, player, interior.InteriorId);
		fx.Tick(state, b);
	}

	private NpcLife.NightclubTechPlan TechnicianPlan(PlayerState state, BusinessState b)
	{
		int[] stock = NightclubCore.Stock(state, b);
		int[] array = new int[7];
		bool[] array2 = new bool[7];
		for (int i = 0; i < 7; i++)
		{
			array[i] = NightclubCore.Capacity(b, i);
			array2[i] = NightclubCore.SourceOwned(state, i);
		}
		return NpcLife.PlanNightclub(NightclubCore.Technicians(state, b), stock, array, array2);
	}

	private void UpdateYohan(PlayerState state, BusinessState b)
	{
		NpcLife.NightclubTechPlan plan = TechnicianPlan(state, b);
		if (yohanSignature == plan.Signature)
		{
			return;
		}
		yohanSignature = plan.Signature;
		GssiLog.Write("club Yohan: working " + plan.Working + ", idle " + plan.Idle + ", missing source " + plan.MissingSource + ", full " + plan.Full + " (technicians are in the warehouse)");
	}

	private void ClearYohan()
	{
		if (yohan != null && yohan.Exists())
		{
			yohan.Delete();
		}
		yohan = null;
		yohanSignature = -1;
	}

	private void ClearPeople()
	{
		ClearStaff();
		crowd.Clear();
		manager.Remove();
		foreach (Ped value in visitors.Values)
		{
			if (value != null && value.Exists())
			{
				value.Delete();
			}
		}
		visitors.Clear();
		nextCrowdUpdate = 0;
	}

	private void ClearStaff()
	{
		ClearGroup(performers);
		ClearGroup(podium);
		for (int i = 0; i < bartenders.Length; i++)
		{
			PropertyStaff.Delete(ref bartenders[i]);
		}
		for (int i = 0; i < guards.Length; i++)
		{
			PropertyStaff.Delete(ref guards[i]);
		}
		staffDj = (staffDancers = -1);
		nextStaffUpdate = 0;
		ClearYohan();
	}

	private static void ClearGroup(List<Ped> group)
	{
		foreach (Ped item in group)
		{
			if (item != null && item.Exists())
			{
				item.Delete();
			}
		}
		group.Clear();
	}

	private void SpawnOutsideBouncer(NightclubCatalog.Site site, Ped me)
	{
		bool flag = me.Position.DistanceTo(site.Entrance) < 120f;
		if (flag && (outsideBouncer == null || !outsideBouncer.Exists()))
		{
			Model model = new Model("s_m_m_bouncer_01");
			if (model.Request(2000))
			{
				outsideBouncer = World.CreatePed(model, site.Bouncer, site.BouncerHeading);
				model.MarkAsNoLongerNeeded();
				if (outsideBouncer != null)
				{
					outsideBouncer.IsPersistent = true;
					outsideBouncer.BlockPermanentEvents = true;
					Anim(outsideBouncer, "mini@strip_club@idles@bouncer@base", "base");
				}
			}
		}
		else if (!flag && outsideBouncer != null && outsideBouncer.Exists())
		{
			outsideBouncer.Delete();
			outsideBouncer = null;
		}
	}

	private void UpdateExterior(PlayerState state, BusinessState b)
	{

		ExteriorDataClub.Tick((b == null) ? (-1) : b.Location, (b == null) ? Vector3.Zero : NightclubCatalog.Sites[b.Location].Entrance, Game.Player.Character);
		int num = ((b == null) ? (-1) : NightclubCatalog.Sites[b.Location].Case);
		int num2 = ((b == null) ? (-1) : NightclubCore.Dj(state, b));
		if (num == exteriorCase && num2 == exteriorDj)
		{
			return;
		}
		if (exteriorCase >= 0)
		{
			Function.Call(Hash.REMOVE_IPL, "ba_barriers_case" + exteriorCase);
			string[] djPosters = DjPosters;
			foreach (string text in djPosters)
			{
				Function.Call(Hash.REMOVE_IPL, "ba_case" + exteriorCase + "_" + text);
			}
		}
		exteriorCase = num;
		exteriorDj = num2;
		if (num >= 0)
		{
			Function.Call(Hash.REQUEST_IPL, "ba_barriers_case" + num);
			Function.Call(Hash.REMOVE_IPL, "ba_case" + num + "_forsale");
			Function.Call(Hash.REQUEST_IPL, "ba_case" + num + "_" + DjPosters[num2]);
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

		foreach (BusinessState one in BusinessKit.All(state, "nightclub", NightclubCatalog.Sites.Length))
		{
			NightclubCore.Setup(state, one);
			OperateOne(state, one, num, save, b != null && one.Id == b.Id);
		}
	}

	private void OperateOne(PlayerState state, BusinessState b, int num, Action save, bool current)
	{
		try
		{
			int num2 = NightclubCore.TickClub(state, b, num);
			bool managerChanged = NightclubManager.Tick(state, b, num);
			NightclubTrophies.TickHotspot(state, b, NightclubCore.Popularity(state, b), num);
			if (num2 > 0)
			{
				Bump(state, "clubEarned", num2);
				if (b.Safe >= 250000)
				{
					McMissionKit.Lester("Тони", "Сейф клуба полон. Забери деньги.");
				}
			}
			int num3 = NightclubCore.TickGoods(state, b, num);
			if (num3 > 0)
			{
				Bump(state, "goodsMade", num3);
			}
			int num4 = ((!current || MansionCore.NegatesRaids(state, b)) ? (-1) : NightclubCore.TickRaids(state, b, num));
			switch (num4)
			{
			case 0:
				McMissionKit.Lester("Тони", "Продажные копы ломятся на склад клуба! Останови их, или они заберут весь товар.");
				break;
			case 1:
				McMissionKit.Lester("Лазлоу", "Какие-то панки украли вещи посетителей! Найди их и верни всё в клуб.");
				break;
			}
			checkpointMs += num;
			if (num2 > 0 || num3 > 0 || num4 >= 0 || managerChanged || checkpointMs >= 30000)
			{
				checkpointMs = 0;
				save();
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("club tick failed: " + ex.Message);
		}
	}

	private static void Bump(PlayerState s, string k, long add)
	{
		long result = 0L;
		if (s.Data.TryGetValue("club.stat." + k, out var value))
		{
			long.TryParse(value, out result);
		}
		s.Data["club.stat." + k] = (result + add).ToString();
	}

	private bool StartPromotion(PlayerState state, BusinessState b, Action save)
	{
		return NightclubCore.TryStartPromotion(state, b, NightclubMission.PickVariant(rng, sale: false), rng.Next(1, 1000000), save);
	}

	private bool StartSale(PlayerState state, BusinessState b, int g, Action save)
	{
		int variant = NightclubMission.PickVariant(rng, sale: true);
		if (g >= 100)
		{
			return NightclubCore.TryStartBuyerSale(state, b, g - 100, variant, rng.Next(1, 1000000), save);
		}
		return NightclubCore.TryStartSale(state, b, g, variant, rng.Next(1, 1000000), save);
	}

	private void SetGoal(Vector3 at, string name)
	{
		if (goal != null && goal.Exists())
		{
			goal.Delete();
		}
		goal = BlipReg.Make(at);
		goal.Color = BlipColor.Yellow;
		goal.ShowRoute = true;
		goal.Name = name;
	}

	private Vector3 Club()
	{
		return McMissionKit.Street(NightclubCatalog.Sites[job.Location].Entrance);
	}

	private bool SetupMission(PlayerState state)
	{
		NightclubCatalog.Site site = NightclubCatalog.Sites[job.Location];
		state.Businesses.TryGetValue(job.BusinessId, out var value);
		int capacity = ((value != null) ? NightclubCore.TotalCapacity(value) : 360);
		mission = new NightclubMission();
		if (!mission.Setup(job.Variant, job.Seed, site.Entrance, site.CarSpawn, site.CarHeading, NightclubMission.SaleVehicle(job.Crates, capacity)))
		{
			mission.Cleanup();
			mission = null;
			return false;
		}
		NightclubCore.ApplyDelivery(state, job.BusinessId, mission.Car);
		McMissionKit.Lester("Тони", Game.GetLocalizedString((job.Kind == 0) ? "MBS_BM_CLUBM" : "MBS_BM_TIT"));
		return true;
	}

	private bool SetupJob()
	{
		NightclubCatalog.Site site = NightclubCatalog.Sites[job.Location];
		Random random = new Random(job.Seed);
		if (job.Kind == 0)
		{
			if (job.Variant == 0)
			{
				missionCar = kit.Car("speedo", McMissionKit.Street(site.CarSpawn), site.CarHeading, persistent: true);
				points = new Vector3[5];
				for (int i = 0; i < 5; i++)
				{
					ref Vector3 reference = ref points[i];
					reference = McMissionKit.Street(McMissionKit.Pick(blaine: false, random, site.Entrance, 400f));
				}
				McMissionKit.Lester("Тони", "Раздай флаеры по городу: проедь все 5 точек на фургоне клуба. 15 минут.");
			}
			else if (job.Variant == 1)
			{
				missionCar = kit.Car("blimp3", new Vector3(-1336f, -3044f, 14.5f), 240f, persistent: true);
				points = new Vector3[4];
				for (int i = 0; i < 4; i++)
				{
					Vector3 vector = McMissionKit.Pick(blaine: false, random, site.Entrance, 300f);
					ref Vector3 reference2 = ref points[i];
					reference2 = new Vector3(vector.X, vector.Y, vector.Z + 120f);
				}
				McMissionKit.Lester("Тони", "Дирижабль с рекламой клуба ждёт в аэропорту LSIA. Пролети над 4 районами. 15 минут.");
			}
			else
			{
				points = new Vector3[1] { McMissionKit.Foot(McMissionKit.Pick(blaine: false, random, site.Entrance, 1200f)) };
				McMissionKit.Lester("Тони", "Знаменитость хочет к нам в клуб. Забери её и привези. 15 минут.");
			}
			if (missionCar != null)
			{
				kit.Vehicles.Remove(missionCar);
				Blip blip = missionCar.AddBlip();
				blip.Color = BlipColor.Blue;
				blip.Name = "Транспорт клуба";
			}
			if (job.Variant == 2 || missionCar != null)
			{
				return true;
			}
			return false;
		}
		missionCar = kit.Car(NightclubCore.SaleVehicle(job.Crates), McMissionKit.Street(site.CarSpawn), site.CarHeading, persistent: true);
		if (missionCar == null)
		{
			return false;
		}
		NightclubCore.ApplyDelivery(clubStateRef, job.BusinessId, missionCar);
		kit.Vehicles.Remove(missionCar);
		Blip blip2 = missionCar.AddBlip();
		blip2.Color = BlipColor.Blue;
		blip2.Name = "Товар клуба";
		int num = ((job.Variant == 1) ? 3 : ((job.Variant != 3) ? 1 : 2));
		points = new Vector3[num];
		for (int i = 0; i < num; i++)
		{
			ref Vector3 reference3 = ref points[i];
			reference3 = McMissionKit.Street(McMissionKit.Pick(random.Next(3) == 0, random, site.Entrance, 1000f));
		}
		McMissionKit.Lester("Тони", "Товар в машине у гаража клуба (" + job.Crates + " ящ.). " + ((num > 1) ? (num + " точки доставки.") : "Одна точка доставки."));
		nextWave = Game.GameTime + 70000;
		return true;
	}

	private void TickJob(PlayerState state, Action save)
	{
		int gameTime = Game.GameTime;
		if (job == null)
		{
			job = NightclubCore.ReadJob(state);
			if (job == null)
			{
				return;
			}
			jobTick = gameTime;
			waves = 0;
			spawned = false;
			if (!SetupMission(state))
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
			NightclubCore.Update(state, job);
		}
		int num2 = job.RemainingMs / 1000;
		Screen.ShowSubtitle(((job.Kind == 0) ? "Реклама клуба" : "Продажа товара") + ": " + num2 / 60 + ":" + (num2 % 60).ToString("00"), 1100);
		if (job.RemainingMs == 0)
		{
			EndJob(state, success: false, canceled: false, save, "время вышло");
			return;
		}
		Ped character = Game.Player.Character;
		if (mission == null)
		{
			return;
		}
		long bonus;
		int num3 = mission.Tick(character, Club(), out bonus);
		if (num3 == 1)
		{
			if (bonus > 0)
			{
				GssiLedger.Income("nightclub", bonus, "Бонус клуба");
				state.Bank = Game.Player.Money;
			}
			EndJob(state, success: true, canceled: false, save, null);
		}
		else if (num3 < 0)
		{
			EndJob(state, success: false, canceled: false, save, mission.FailText);
		}
	}

	private void TickPromotion(PlayerState state, Action save, Ped me)
	{
		if (job.Variant == 2)
		{
			if (job.Stage == 0)
			{
				if (goal == null)
				{
					SetGoal(points[0], "Знаменитость");
				}
				if (!spawned && me.Position.DistanceTo(points[0]) < 150f)
				{
					spawned = true;
					Model model = new Model("a_f_y_bevhills_02");
					if (model.Request(3000))
					{
						vip = World.CreatePed(model, points[0]);
						model.MarkAsNoLongerNeeded();
						if (vip != null)
						{
							vip.IsPersistent = true;
							vip.BlockPermanentEvents = true;
							Blip blip = vip.AddBlip();
							blip.Color = BlipColor.Blue;
						}
					}
				}
				if (vip == null || !vip.Exists())
				{
					return;
				}
				if (vip.IsDead)
				{
					EndJob(state, success: false, canceled: false, save, "знаменитость погибла");
					return;
				}
				if (me.IsInVehicle() && me.Position.DistanceTo(vip.Position) < 12f && !vip.IsInVehicle())
				{
					GssiHint.Frame("Знаменитость садится в машину.");
					vip.Task.EnterVehicle(me.CurrentVehicle, VehicleSeat.Passenger);
				}
				if (vip.IsInVehicle() && me.IsInVehicle(vip.CurrentVehicle))
				{
					job.Stage = 1;
					NightclubCore.Update(state, job);
					SetGoal(Club(), "Клуб");
				}
			}
			else if (vip == null || !vip.Exists() || vip.IsDead)
			{
				EndJob(state, success: false, canceled: false, save, "знаменитость потеряна");
			}
			else
			{
				Vector3 vector = Club();
				if (me.Position.DistanceTo(vector) < 50f)
				{
					World.DrawMarker(MarkerType.Cylinder, vector - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(5f, 5f, 1f), Color.FromArgb(110, 240, 200, 80));
				}
				if (me.Position.DistanceTo(vector) < 8f && me.IsInVehicle() && me.CurrentVehicle.Speed < 2f)
				{
					vip.Task.LeaveVehicle();
					EndJob(state, success: true, canceled: false, save, null);
				}
			}
		}
		else if (missionCar == null || !missionCar.Exists() || missionCar.IsDead)
		{
			EndJob(state, success: false, canceled: false, save, "транспорт уничтожен");
		}
		else
		{
			if (!me.IsInVehicle(missionCar))
			{
				return;
			}
			if (job.Stage >= points.Length)
			{
				EndJob(state, success: true, canceled: false, save, null);
				return;
			}
			Vector3 vector2 = points[job.Stage];
			if (goal == null || !goal.Exists())
			{
				SetGoal(vector2, "Точка " + (job.Stage + 1) + "/" + points.Length);
			}
			World.DrawMarker((job.Variant == 1) ? MarkerType.Cylinder : MarkerType.Cylinder, vector2 - new Vector3(0f, 0f, (job.Variant == 1) ? 30f : 1f), Vector3.Zero, Vector3.Zero, (job.Variant == 1) ? new Vector3(60f, 60f, 60f) : new Vector3(6f, 6f, 1.2f), Color.FromArgb(90, 240, 200, 80));
			float num = ((job.Variant == 1) ? new Vector2(missionCar.Position.X - vector2.X, missionCar.Position.Y - vector2.Y).Length() : missionCar.Position.DistanceTo(vector2));
			if (num < ((job.Variant == 1) ? 60f : 8f))
			{
				job.Stage++;
				NightclubCore.Update(state, job);
				if (goal != null && goal.Exists())
				{
					goal.Delete();
				}
				goal = null;
				Notification.PostTicker("Реклама: " + job.Stage + "/" + points.Length, isImportant: true);
			}
		}
	}

	private void TickSale(PlayerState state, Action save, Ped me)
	{
		if (missionCar == null || !missionCar.Exists() || missionCar.IsDead)
		{
			EndJob(state, success: false, canceled: false, save, "машина с товаром уничтожена");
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
		if (job.Stage >= points.Length)
		{
			EndJob(state, success: true, canceled: false, save, null);
			return;
		}
		Vector3 vector = points[job.Stage];
		if (goal == null || !goal.Exists())
		{
			SetGoal(vector, (job.Variant == 3 && job.Stage == 1) ? "Запасная точка" : "Покупатель");
		}
		if (job.Variant == 2 && waves < 3 && Game.GameTime >= nextWave)
		{
			string[][] array = new string[4][]
			{
				new string[1] { "g_m_y_korean_01" },
				new string[1] { "g_m_m_mexboss_01" },
				new string[1] { "g_m_y_lost_01" },
				new string[1] { "s_m_y_blackops_01" }
			};
			string[] array2 = new string[4] { "fugitive", "cavalcade2", "gburrito", "mesa3" };
			int num = rng.Next(4);
			kit.ChaserWave(me.Position, array2[num], 2, 2, array[num], WeaponHash.MicroSMG);
			waves++;
			nextWave = Game.GameTime + 90000;
		}
		float num2 = missionCar.Position.DistanceTo(vector);
		if (num2 < 50f)
		{
			World.DrawMarker(MarkerType.Cylinder, vector - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(6f, 6f, 1.2f), Color.FromArgb(110, 240, 200, 80));
		}
		if (num2 < 7f && missionCar.Speed < 2f)
		{
			if (job.Variant == 3 && job.Stage == 0)
			{
				Game.Player.WantedLevel = 3;
				McMissionKit.Lester("Тони", "Это засада копов! Уходи от полиции и вези товар на запасную точку.");
			}
			else if (Game.Player.WantedLevel > 0)
			{
				GssiHint.Frame("Сначала оторвитесь от полиции.");
				return;
			}
			job.Stage++;
			NightclubCore.Update(state, job);
			if (goal != null && goal.Exists())
			{
				goal.Delete();
			}
			goal = null;
			if (job.Stage < points.Length && job.Variant == 1)
			{
				Notification.PostTicker("Доставлено " + job.Stage + "/" + points.Length, isImportant: true);
			}
		}
	}

	private void EndJob(PlayerState state, bool success, bool canceled, Action save, string why)
	{
		NightclubCore.Job job = this.job;
		state.Bank = Game.Player.Money;
		try
		{
			NightclubCore.Finish(state, job, success, canceled, save);
		}
		catch (Exception ex)
		{
			GssiLog.Write("club job finish failed: " + ex.Message);
			return;
		}
		Game.Player.Money = (int)Math.Min(2147483647L, Math.Max(0L, state.Bank));
		if (job.Kind == 0)
		{
			if (success)
			{
				Bump(state, "promos", 1L);
				McMissionKit.Lester("Тони", "Отлично! Клуб снова на пике популярности.");
			}
			else
			{
				Notification.PostTicker("~r~Реклама клуба провалена~s~" + ((why != null) ? (": " + why) : ""), isImportant: true);
			}
		}
		else if (canceled)
		{
			Notification.PostTicker("~r~Машина не загрузилась, товар остался на складе.", isImportant: true);
		}
		else if (success)
		{
			Bump(state, "sales", 1L);
			Bump(state, "goodsEarned", job.Payout);
			Bump(state, "goodsSold", job.Crates);
			Notification.PostTicker("~g~Товар продан~s~: $" + job.Payout.ToString("N0"), isImportant: true);
		}
		else
		{
			Notification.PostTicker("~r~Продажа сорвана~s~" + ((why != null) ? (": " + why) : "") + ". Товар потерян.", isImportant: true);
		}
		try
		{
			save();
		}
		catch
		{
		}
		GssiLog.Write("club job end kind " + job.Kind + " success " + success + " pay " + job.Payout);
		CleanupJob();
	}

	private void CleanupJob()
	{
		if (mission != null)
		{
			mission.Cleanup();
			mission = null;
		}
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
		if (vip != null && vip.Exists())
		{
			if (vip.AttachedBlip != null)
			{
				vip.AttachedBlip.Delete();
			}
			vip.MarkAsNoLongerNeeded();
		}
		kit.Clear(deleteVehicles: true);
		goal = null;
		missionCar = null;
		vip = null;
		job = null;
		points = new Vector3[0];
		spawned = false;
		waves = 0;
	}

	private void TickRaid(PlayerState state, BusinessState b, Action save)
	{
		if (b == null || !NightclubCore.RaidActive(state))
		{
			if (raidLoaded)
			{
				CleanupRaid();
			}
			return;
		}
		NightclubCatalog.Site site = NightclubCatalog.Sites[b.Location];
		int gameTime = Game.GameTime;
		int num = NightclubCore.RaidKind(state);
		if (!raidLoaded)
		{
			raidLoaded = true;
			raidSpawned = false;
			raidWave = 0;
			itemsHeld = 0;
			itemsBack = 0;
			raidTick = gameTime;
			raidBlip = BlipReg.Make(site.Entrance);
			raidBlip.Color = BlipColor.Red;
			raidBlip.ShowRoute = true;
			raidBlip.Name = "Налёт на клуб";
		}
		int num2 = NightclubCore.RaidRemaining(state);
		int num3 = gameTime - raidTick;
		if (num3 >= 1000)
		{
			raidTick = gameTime;
			num2 = Math.Max(0, num2 - num3);
			NightclubCore.SetRaid(state, num, num2);
		}
		int num4 = num2 / 1000;
		Screen.ShowSubtitle("~r~Налёт на клуб~s~: " + num4 / 60 + ":" + (num4 % 60).ToString("00"), 1100);
		Ped character = Game.Player.Character;
		if (num2 == 0 || (num == 0 && character.IsDead))
		{
			EndRaid(state, b, defended: false, save);
			return;
		}
		if (num == 0)
		{
			if (!raidSpawned)
			{
				if (!(character.Position.DistanceTo(site.Entrance) > 230f))
				{
					raidSpawned = true;
					for (int i = 0; i < 2; i++)
					{
						Vehicle vehicle = raidKit.Car("police4", McMissionKit.Street(site.Garage + new Vector3(6f * (float)i, 4f, 0f)), site.CarHeading, persistent: true);
					}
					raidKit.Group(site.Garage, 4, Agents, new WeaponHash[2]
					{
						WeaponHash.Pistol,
						WeaponHash.PumpShotgun
					}, 8f);
					raidKit.ChaserWave(site.Garage + new Vector3(0f, 0f, 50f), "polmav", 1, 3, Agents, WeaponHash.CarbineRifle);
					Notification.PostTicker("Уничтожьте полицейских у склада клуба.", isImportant: true);
				}
			}
			else if (raidKit.AliveEnemies() <= 0)
			{
				if (raidWave < 1)
				{
					raidWave++;
					raidKit.ChaserWave(site.Garage, "fbi2", 1, 4, Agents, WeaponHash.SMG);
					raidKit.ChaserWave(site.Garage, "fbi2", 1, 3, Agents, WeaponHash.PumpShotgun);
				}
				else
				{
					EndRaid(state, b, defended: true, save);
				}
			}
			return;
		}
		if (!raidSpawned)
		{
			if (character.Position.DistanceTo(site.Entrance) > 300f)
			{
				return;
			}
			raidSpawned = true;
			for (int i = 0; i < 3; i++)
			{
				Vector3 at = McMissionKit.Street(site.Entrance + new Vector3((float)(rng.NextDouble() * 200.0 - 100.0), (float)(rng.NextDouble() * 200.0 - 100.0), 0f));
				Vehicle vehicle2 = raidKit.Car("bmx", at, rng.Next(360), persistent: true);
				if (vehicle2 == null)
				{
					continue;
				}
				Model model = new Model(Thieves[i % Thieves.Length]);
				if (model.Request(3000))
				{
					Ped ped = vehicle2.CreatePedOnSeat(VehicleSeat.Driver, model);
					model.MarkAsNoLongerNeeded();
					if (!(ped == null))
					{
						ped.IsPersistent = true;
						ped.Weapons.Give(WeaponHash.Pistol, 50, equipNow: false, isAmmoLoaded: true);
						Blip blip = ped.AddBlip();
						blip.Color = BlipColor.Red;
						blip.Name = "Вор";
						ped.Task.FleeFrom(character);
						raidKit.Enemies.Add(ped);
						thieves.Add(ped);
					}
				}
			}
			Vector3 center = McMissionKit.Foot(site.Entrance + new Vector3(120f, -80f, 0f));
			raidKit.Group(center, 2, Thieves, new WeaponHash[2]
			{
				WeaponHash.AssaultRifle,
				WeaponHash.SMG
			}, 4f);
			Notification.PostTicker("Догоните воров и верните 3 вещи посетителей в клуб.", isImportant: true);
		}
		foreach (Ped thief in thieves)
		{
			if (thief != null && thief.Exists() && thief.IsDead && thief.AttachedBlip != null && thief.AttachedBlip.Exists())
			{
				thief.AttachedBlip.Delete();
				Prop prop = raidKit.Item("prop_ld_wallet_01", thief.Position + new Vector3(0f, 0f, 0.3f));
				if (prop != null)
				{
					prop.AddBlip().Color = BlipColor.Green;
					loot.Add(prop);
				}
			}
		}
		for (int i = loot.Count - 1; i >= 0; i--)
		{
			if (loot[i] != null && loot[i].Exists() && character.Position.DistanceTo(loot[i].Position) < 3f)
			{
				loot[i].Delete();
				loot.RemoveAt(i);
				itemsHeld++;
				Notification.PostTicker("Вещь возвращена (" + (itemsHeld + itemsBack) + "/3).", isImportant: true);
			}
		}
		if (itemsHeld > 0 && character.Position.DistanceTo(site.Entrance) < 10f)
		{
			itemsBack += itemsHeld;
			itemsHeld = 0;
		}
		if (itemsBack >= 3)
		{
			EndRaid(state, b, defended: true, save);
		}
	}

	private void EndRaid(PlayerState state, BusinessState b, bool defended, Action save)
	{
		int num = NightclubCore.RaidKind(state);
		try
		{
			NightclubCore.FinishRaid(state, b, defended, save);
		}
		catch (Exception ex)
		{
			GssiLog.Write("club raid finish: " + ex.Message);
			return;
		}
		if (num == 0)
		{
			McMissionKit.Lester("Тони", defended ? "Отбились! Подумай об улучшении охраны." : "Копы забрали весь товар со склада.");
		}
		else
		{
			McMissionKit.Lester("Лазлоу", defended ? "Всё вернули, клиенты довольны!" : "Воры ушли, клубу это не на пользу.");
		}
		GssiLog.Write("club raid end kind " + num + " defended " + defended);
		CleanupRaid();
	}

	private void CleanupRaid()
	{
		if (raidBlip != null && raidBlip.Exists())
		{
			raidBlip.Delete();
		}
		foreach (Prop item in loot)
		{
			if (item != null && item.Exists())
			{
				item.Delete();
			}
		}
		loot.Clear();
		thieves.Clear();
		raidKit.Clear(deleteVehicles: false);
		raidBlip = null;
		raidLoaded = false;
		raidSpawned = false;
		raidWave = 0;
		itemsHeld = 0;
		itemsBack = 0;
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
				blip = BlipReg.Make(NightclubCatalog.Sites[num].Entrance);
				OwnBlip.Style(blip);
				blip.Sprite = BlipSprite.NightclubProperty;
				blip.IsShortRange = true;
				blip.Name = "Ночной клуб";
			}
		}
	}

	internal string Summary(PlayerState state)
	{
		BusinessState businessState = NightclubCore.Owned(state);
		if (businessState == null)
		{
			return null;
		}
		int[] st = NightclubCore.Stock(state, businessState);
		return "Клуб " + NightclubCatalog.Sites[businessState.Location].Name + ": популярность " + NightclubCore.Popularity(state, businessState) / 10 + "%, сейф $" + businessState.Safe.ToString("N0") + ", склад $" + NightclubCore.GoodsValue(st, -1).ToString("N0");
	}

	internal void Cleanup()
	{
		Leave(animate: false);
		warehouse.Leave();
		ExteriorDataClub.Cleanup();
		CleanupJob();
		source.Cleanup();
		CleanupRaid();
		if (outsideBouncer != null && outsideBouncer.Exists())
		{
			outsideBouncer.Delete();
		}
		if (blip != null && blip.Exists())
		{
			blip.Delete();
		}
		blip = null;
		blipLocation = -1;
	}
}
