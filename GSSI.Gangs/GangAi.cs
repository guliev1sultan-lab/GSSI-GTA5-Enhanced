using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Items;
using GSSI.Ui;

namespace GSSI.Gangs;

public class GangAi
{

	public static Func<bool> BossEscort = () => false;

	private enum HangoutKind
	{
		Car,
		Smoke,
		Battle,
		Circle,
		Party,
		Market
	}

	private class Hangout
	{
		public HangoutKind Kind;

		public Vehicle Car;

		public Member Rapper;

		public Member Dj;

		public string Station;

		public bool Shut;

		public float NextRadio;

		public readonly List<Member> Crowd = new List<Member>();

		public Member A;

		public Member B;

		public Vector3 Center;

		public float NextGesture;

		public float NextBeat;

		public bool TurnA;

		public bool Seen;

		public readonly List<Prop> Props = new List<Prop>();

		public readonly HashSet<Member> Dancing = new HashSet<Member>();

		public bool Music;

		public MarketStall Stall;

		public Blip Blip;
	}

	public class MarketOffer
	{
		public string ItemId;

		public WeaponHash Weapon;

		public int Price;

		public int Left;

		public bool IsWeapon => ItemId == null;
	}

	public class MarketStall
	{
		public string GangId;

		public Ped Seller;

		public readonly List<MarketOffer> Goods = new List<MarketOffer>();
	}

	private enum Act
	{
		None,
		Scenario,
		Patrol,
		Chat,
		ChatPartner,
		Rap,
		Deal,
		Mug
	}

	private class Life
	{
		public Act Act;

		public float Until;

		public float StepAt;

		public float NextBeat;

		public int Step;

		public Member Partner;

		public Ped Target;
	}

	private enum ArrestStage
	{
		Approach,
		HandsUp,
		Boarding,
		InCar,
		Resist,
		Free
	}

	private class Arrest
	{
		public Member M;

		public Ped Cop;

		public Vehicle Car;

		public int Seat;

		public ArrestStage Stage;

		public float At;
	}

	private enum RaidStage
	{
		Arriving,
		Arresting,
		Leaving
	}

	private class Raid
	{
		public Session S;

		public RaidStage Stage;

		public readonly List<Vehicle> Cars = new List<Vehicle>();

		public readonly List<Ped> Cops = new List<Ped>();

		public readonly List<Arrest> Arrests = new List<Arrest>();

		public Vector3 Target;

		public float StartedAt;

		public float StageAt;

		public bool Seen;

		public int Taken;

		public int Freed;

		public readonly HashSet<Vehicle> Driving = new HashSet<Vehicle>();
	}

	private const float SpawnNear = 20f;

	private const float ReleaseAfter = 90f;

	private const float ReleaseDistance = 600f;

	private const float IdleSpeed = 1.5f;

	private static readonly string[] Scenarios = new string[5] { "WORLD_HUMAN_HANG_OUT_STREET", "WORLD_HUMAN_SMOKING", "WORLD_HUMAN_DRINKING", "WORLD_HUMAN_STAND_IMPATIENT", "WORLD_HUMAN_GUARD_STAND" };

	private static readonly string[] Insults = new string[5] { "GENERIC_INSULT_HIGH", "GENERIC_CURSE_HIGH", "GENERIC_FUCK_YOU", "CHALLENGE_THREATEN", "GENERIC_INSULT_MED" };

	private const string ShoveDict = "reaction@shove";

	private const string ShoveAnim = "shove_var_a";

	private readonly GangWar gw;

	private readonly Random rnd = new Random();

	private readonly Dictionary<int, Session> sessions = new Dictionary<int, Session>();

	private readonly Dictionary<string, RelationshipGroup> groups = new Dictionary<string, RelationshipGroup>();

	private float nextSpawn;

	private bool deathHandled;

	private bool wantedSuppressed;

	private float ownTurfSince = -1f;

	private readonly List<Member> companions = new List<Member>();

	private Member aimed;

	private float nextSeparation;

	private const int GroupSize = 7;

	private const float CompanionReach = 175f;

	private readonly List<Member> suspended = new List<Member>();

	private const int SafePavement = 28;

	private const int SafeAny = 24;

	private const float MaxAboveStreet = 4f;

	private const float SettleSeconds = 12f;

	private const float StandingHeight = 1.3f;

	private readonly List<(Ped ped, float until)> settling = new List<(Ped, float)>();

	private float nextSettle;

	private static readonly WeaponHash[] HeavyLoadout = new WeaponHash[12]
	{
		WeaponHash.AssaultRifle,
		WeaponHash.CarbineRifle,
		WeaponHash.SpecialCarbine,
		WeaponHash.CompactRifle,
		WeaponHash.BullpupRifle,
		WeaponHash.PumpShotgun,
		WeaponHash.SawnOffShotgun,
		WeaponHash.AssaultShotgun,
		WeaponHash.AssaultSMG,
		WeaponHash.MG,
		WeaponHash.CombatMG,
		WeaponHash.Gusenberg
	};

	private static readonly WeaponHash[] Heaviest = new WeaponHash[2]
	{
		WeaponHash.RPG,
		WeaponHash.GrenadeLauncher
	};

	private const int HeavyShare = 15;

	private Ped heavyCarrier;

	private static readonly int MeleeGroup = (int)StringHash.AtStringHash("GROUP_MELEE");

	private float nextWarBlips;

	internal static bool WarPhaseBlue;

	private static readonly List<Member> Flashers = new List<Member>();

	private const float EmptyCaptureSeconds = 10f;

	private static readonly Dictionary<string, string[]> StreetGroups = new Dictionary<string, string[]>
	{
		["families"] = new string[1] { "AMBIENT_GANG_FAMILY" },
		["ballas"] = new string[1] { "AMBIENT_GANG_BALLAS" },
		["vagos"] = new string[1] { "AMBIENT_GANG_MEXICAN" },
		["aztecas"] = new string[1] { "AMBIENT_GANG_MEXICAN" },
		["marabunta"] = new string[2] { "AMBIENT_GANG_MARABUNTE", "AMBIENT_GANG_SALVA" },
		["lost"] = new string[1] { "AMBIENT_GANG_LOST" },
		["kkangpae"] = new string[1] { "AMBIENT_GANG_KOREAN" },
		["oneil"] = new string[1] { "AMBIENT_GANG_HILLBILLY" },
		["cult"] = new string[1] { "AMBIENT_GANG_CULT" }
	};

	private float nextStreetGang;

	private string streetGangSet;

	private readonly Dictionary<Session, List<Hangout>> hangouts = new Dictionary<Session, List<Hangout>>();

	private readonly Dictionary<Session, int> hangoutTarget = new Dictionary<Session, int>();

	private readonly Dictionary<Session, float> nextHangoutTry = new Dictionary<Session, float>();

	private static readonly string[] Stations = new string[4] { "RADIO_03_HIPHOP_NEW", "RADIO_09_HIPHOP_OLD", "RADIO_14_DANCE_02", "RADIO_12_REGGAE" };

	private static readonly string[] Gestures = new string[7] { "gesture_bring_it_on", "gesture_damn", "gesture_hand_down", "gesture_point", "gesture_you_soft", "gesture_why", "gesture_me" };

	private static readonly string[] TalkGestures = new string[7] { "gesture_hello", "gesture_shrug_hard", "gesture_why", "gesture_point", "gesture_me", "gesture_hand_down", "gesture_no_way" };

	private const string GestureDict = "gestures@m@standing@casual";

	private static readonly string[] CrowdScenarios = new string[5] { "WORLD_HUMAN_SMOKING", "WORLD_HUMAN_DRINKING", "WORLD_HUMAN_HANG_OUT_STREET", "WORLD_HUMAN_SMOKING_POT", "WORLD_HUMAN_PARTYING" };

	private static readonly string[] CheerScenarios = new string[3] { "WORLD_HUMAN_CHEERING", "WORLD_HUMAN_PARTYING", "WORLD_HUMAN_HANG_OUT_STREET" };

	private static readonly (string dict, string anim)[] Dances = new(string, string)[6]
	{
		("missfbi3_sniping", "dance_m_default"),
		("special_ped@mountain_dancer@monologue_3@monologue_3a", "mnt_dnc_buttwag"),
		("move_clown@p_m_two_idles@", "fidget_short_dance"),
		("anim@mp_player_intcelebrationmale@uncle_disco", "uncle_disco"),
		("anim@mp_player_intcelebrationmale@raise_the_roof", "raise_the_roof"),
		("anim@mp_player_intcelebrationmale@salsa_roll", "salsa_roll")
	};

	private const string BoomboxEmitter = "SE_Script_Placed_Prop_Emitter_Boombox";

	private static readonly WeaponHash[] CheapGuns = new WeaponHash[13]
	{
		WeaponHash.Pistol,
		WeaponHash.SNSPistol,
		WeaponHash.VintagePistol,
		WeaponHash.CombatPistol,
		WeaponHash.HeavyPistol,
		WeaponHash.MicroSMG,
		WeaponHash.MachinePistol,
		WeaponHash.SawnOffShotgun,
		WeaponHash.DoubleBarrelShotgun,
		WeaponHash.Knife,
		WeaponHash.Machete,
		WeaponHash.Bat,
		WeaponHash.Hatchet
	};

	private const int KeeperSprite = 306;

	private Ped keeper;

	private int keeperBlip;

	private int keeperDistrict;

	private float nextKeeperTry;

	private readonly Dictionary<Member, Life> life = new Dictionary<Member, Life>();

	private float nextLifePrune;

	private static readonly string[] LifeScenarios = new string[12]
	{
		"WORLD_HUMAN_HANG_OUT_STREET", "WORLD_HUMAN_SMOKING", "WORLD_HUMAN_DRINKING", "WORLD_HUMAN_SMOKING_POT", "WORLD_HUMAN_STAND_MOBILE", "WORLD_HUMAN_LEANING", "WORLD_HUMAN_GUARD_STAND", "WORLD_HUMAN_DRUG_DEALER", "WORLD_HUMAN_PUSH_UPS", "WORLD_HUMAN_SIT_UPS",
		"WORLD_HUMAN_MUSCLE_FLEX", "WORLD_HUMAN_STAND_IMPATIENT"
	};

	private const string DealDict = "mp_common";

	private NeutralCapture neutral;

	private Raid raid;

	private float nextRaidRoll;

	private float raidCooldownUntil;

	private static readonly string[] CopCars = new string[3] { "police", "police2", "police3" };

	private static readonly string[] SheriffCars = new string[2] { "sheriff", "sheriff2" };

	private readonly List<Squad> squads = new List<Squad>();

	private float nextPark;

	private const bool GssiParkedGangCars = false;

	private const int GssiMaxSceneCars = 2;

	private int GssiSceneCars(Session s)
	{
		if (!hangouts.TryGetValue(s, out var list))
		{
			return 0;
		}
		return list.Count((Hangout h) => h.Car != null && h.Car.Exists());
	}

	private float gssiNextCarLog;

	private int gssiCarsReleased;

	internal const int StyleRushed = 1074528293;

	internal const int StyleNormal = 786603;

	private float nextPatrol;

	private float SpawnFar => Math.Max(40f, Math.Min(250f, S.SpawnFarthest));

	public Session Active { get; private set; }

	private Settings S => gw.S;

	public Session WarAway { get; private set; }

	public float OwnTurfWantedLeft { get; private set; }

	public int CompanionCount => companions.Count;

	public IReadOnlyList<Member> Companions => companions;

	public bool AimedAtRecruitable => aimed != null;

	public bool AimedIsCompanion
	{
		get
		{
			if (aimed != null)
			{
				return companions.Contains(aimed);
			}
			return false;
		}
	}

	public bool MarketPrompt { get; private set; }

	public MarketStall Market { get; private set; }

	public Vector3 KeeperSpot { get; private set; }

	public bool KeeperPrompt { get; private set; }

	public NeutralCapture Neutral => neutral;

	private float RideTo => SpawnFar;

	private float RideFrom => Math.Min(90f, SpawnFar * 0.6f);

	public event Action MarketRequested;

	public event Action KeeperRequested;

	public GangAi(GangWar gw)
	{
		this.gw = gw;
	}

	private float nextTurfCheck;
	private readonly Dictionary<string, float> calmHold = new Dictionary<string, float>();

	private void LoseChaseOnOtherTurf(Ped player)
	{
		if (GSSI.Ui.Ui.Time < nextTurfCheck) return;
		nextTurfCheck = GSSI.Ui.Ui.Time + 1f;
		string owner;
		try { owner = gw.Map.OwnerAt(player.Position, S) ?? ""; } catch { return; }
		if (owner == "") return;
		var calmed = new List<string>();
		foreach (Session s in sessions.Values)
		{
			if (s.Alert == Alert.Calm || s.WarMode || s.GangId == owner) continue;
			s.Alert = Alert.Calm;
			s.Idle = 0f;
			foreach (Member m in s.Members)
			{
				if (m.Dead || m.Ped == null || !m.Ped.Exists()) continue;
				m.Provoker = false;
				m.Blip?.Delete();
				m.Blip = null;
				Function.Call(Hash.CLEAR_ENTITY_LAST_DAMAGE_ENTITY, m.Ped.Handle);
				Function.Call(Hash.CLEAR_PED_TASKS, m.Ped.Handle);
				Idle(m);
			}
			if (!calmed.Contains(s.GangId)) calmed.Add(s.GangId);
		}
		foreach (Squad q in squads)
		{
			if (!q.HostileToPlayer || q.GangId == owner || (!string.IsNullOrEmpty(S.MyGangId) && q.TargetGang == S.MyGangId)) continue;
			q.HostileToPlayer = false;
			foreach (Member m in q.Members)
			{
				if (m.Dead || m.Ped == null || !m.Ped.Exists()) continue;
				m.Blip?.Delete();
				m.Blip = null;
				Function.Call(Hash.CLEAR_ENTITY_LAST_DAMAGE_ENTITY, m.Ped.Handle);
				Function.Call(Hash.CLEAR_PED_TASKS, m.Ped.Handle);
			}
			if (!calmed.Contains(q.GangId)) calmed.Add(q.GangId);
		}
		foreach (string id in calmed)
		{
			calmHold[id] = GSSI.Ui.Ui.Time + 10f;
			bool still = sessions.Values.Any((Session s) => s.GangId == id && (s.Alert == Alert.Hostile || s.WarMode)) || squads.Any((Squad q) => q.GangId == id && q.HostileToPlayer);
			if (!still && id != S.MyGangId) SetAttitude(id, Relationship.Neutral);
			Log.Write("gangs: погоня банды " + id + " прекращена — игрок на территории банды " + owner);
		}
	}

	public void Tick(float dt, Ped player, Zone zone)
	{
		try { if (player != null && player.Exists()) LoseChaseOnOtherTurf(player); } catch (Exception ex) { Log.Write("gangs: turf calm error " + ex.Message); }
		if (player == null || !player.Exists() || player.IsDead)
		{
			if (player != null && player.Exists() && player.IsDead && !deathHandled)
			{
				deathHandled = true;
				OnPlayerDied();
				gw.Wars.OnPlayerDied();
			}
			ReleaseAll();
			return;
		}
		deathHandled = false;
		Settle(player);
		StreetGangFriendly(player);
		Session value = null;
		if (zone != null && zone.Gang != "" && zone.District != gw.Missions.HoldsDistrict)
		{

			bool emp = zone.Gang == S.MyGangId && gw.Holdings.InGssi(zone.District) && gw.Wars.WarIn(zone.District) == null;
			int key = emp ? GssiKey : zone.District;
			if (!sessions.TryGetValue(key, out value) || value.GangId != zone.Gang)
			{
				if (value != null)
				{
					Release(value);
				}
				value = emp ? StartGssi() : Start(zone);
			}
			else if (emp)
			{
				RefreshGssi(value, player);
			}
			value.LeftAt = -1f;
		}
		if (Active != null && Active != value)
		{
			Active.LeftAt = GSSI.Ui.Ui.Time;
			Active.EmptySince = -1f;
			if (Active.Alert == Alert.Provoked)
			{
				CalmDown(Active);
			}
		}
		Active = value;
		WarAway = null;
		foreach (Session item in sessions.Values.ToList())
		{
			UpdateMembers(item, player);
			UpdatePatrols(item, player);
			if (item == Active)
			{
				continue;
			}
			float num = ((item.LeftAt > 0f) ? (GSSI.Ui.Ui.Time - item.LeftAt) : 0f);
			if (item.Alert == Alert.Hostile)
			{
				if (num > S.ReturnSeconds)
				{
					Gang gang = S.Find(item.GangId);
					Toast.Show(Loc.T("gw.abandoned"), gang?.Name ?? "", Col.Rgb(gang?.Color ?? 16729685));
					Release(item);
				}
				else
				{
					WarAway = item;
				}
			}
			else if ((item.District != GssiKey && item.Zones.Count > 0 && new Vector2(player.Position.X, player.Position.Y).DistanceTo(item.Zones[0].Center) > 600f) || num > 90f)
			{
				Release(item);
			}
		}
		UpdateCompanions(player);
		UpdateSquads(player);
		UpdateWarBlips();
		UpdateNeutral(dt, player, zone);
		UpdateWanted(player);
		TryRecruit((Active != null && Active.GangId == S.MyGangId) ? Active : null, player);
		if (raid != null)
		{
			TickRaid(raid, player, GSSI.Ui.Ui.Time);
		}
		UpdateKeeper(Active, player);
		if (Active == null)
		{
			MarketPrompt = false;
			return;
		}
		SpawnPatrols(Active, player);
		SpawnPending(Active, player);
		ParkVehicles(Active, player);
		UpdateHangout(Active, player);
		UpdateLife(Active, player);
		UpdateRaid(Active, player);
		if (Active.GangId != S.MyGangId && !Active.WarMode)
		{
			Watch(Active, player, dt);
		}
		CheckCapture(Active);
	}

	public Session SessionFor(int district)
	{
		if (!sessions.TryGetValue(district, out var value))
		{
			return null;
		}
		return value;
	}

	public int CompanionsNear(Ped player)
	{
		return companions.Count((Member m) => m.Ped.Exists() && !m.Ped.IsDead && m.Ped.Position.DistanceTo(player.Position) < 60f);
	}

	private void UpdateWanted(Ped player)
	{
		if (gw.Feds.ForceWanted)
		{
			wantedSuppressed = false;
			OwnTurfWantedLeft = 0f;
			return;
		}
		bool flag = Active != null && !string.IsNullOrEmpty(S.MyGangId) && Active.GangId == S.MyGangId;
		if (!flag)
		{
			ownTurfSince = -1f;
		}
		else if (ownTurfSince < 0f)
		{
			ownTurfSince = GSSI.Ui.Ui.Time;
		}
		float num = (flag ? (GSSI.Ui.Ui.Time - ownTurfSince) : 0f);
		float num2 = gw.Politics.WantedDelay(S.OwnTurfWantedDelay);
		bool flag2 = flag && num >= num2;
		bool flag3 = Function.Call<int>(Hash.GET_PLAYER_WANTED_LEVEL, Game.Player) > 0;
		OwnTurfWantedLeft = ((flag && !flag2 && flag3) ? (num2 - num) : 0f);
		if (sessions.Values.Any((Session s) => s.Alert == Alert.Hostile) || squads.Any((Squad q) => q.HostileToPlayer && q.Alive + q.ToSpawn > 0) || gw.Missions.Active.HasValue || gw.Hitmen.Active || flag2)
		{
			if (!wantedSuppressed)
			{
				Game.MaxWantedLevel = 0;
				wantedSuppressed = true;
			}
			if (Function.Call<int>(Hash.GET_PLAYER_WANTED_LEVEL, Game.Player) > 0)
			{
				Function.Call(Hash.SET_PLAYER_WANTED_LEVEL, Game.Player, 0, false);
				Function.Call(Hash.SET_PLAYER_WANTED_LEVEL_NOW, Game.Player, false);
			}
		}
		else if (wantedSuppressed)
		{
			Game.MaxWantedLevel = 5;
			wantedSuppressed = false;
		}
	}

	private void TryRecruit(Session s, Ped player)
	{
		aimed = null;
		if (gw.Possession.Active || !Game.Player.IsAiming)
		{
			return;
		}
		Entity target = Game.Player.TargetedEntity;
		if (target == null || !target.Exists())
		{
			return;
		}
		aimed = companions.FirstOrDefault((Member m) => m.Ped.Handle == target.Handle) ?? s?.Members.FirstOrDefault((Member m) => !m.Dead && m.Ped.Handle == target.Handle);
		if (aimed == null || !Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, 51))
		{
			return;
		}
		if (companions.Contains(aimed))
		{
			Dismiss(aimed, sayBye: true);
			aimed = null;
		}
		else if (s != null)
		{
			if (companions.Count >= gw.Crew.MaxActive)
			{
				Toast.Show(Loc.T("gw.crewfull"), $"{companions.Count}/{gw.Crew.MaxActive}", Theme.Accent);
			}
			else
			{
				Recruit(s, aimed, player);
			}
		}
	}

	public bool AddCompanion(Ped ped, Ped player, string friendId = null)
	{
		if (companions.Count >= gw.Crew.MaxActive || ped == null || !ped.Exists())
		{
			return false;
		}
		Enlist(new Member
		{
			Ped = ped,
			FriendId = friendId
		}, player);
		return true;
	}

	public void DismissFriend(string friendId)
	{
		Member member = companions.FirstOrDefault((Member x) => x.FriendId == friendId);
		if (member != null)
		{
			Dismiss(member, sayBye: true);
		}
	}

	private void Recruit(Session s, Member m, Ped player)
	{
		s.Members.Remove(m);
		s.Total = Math.Max(0, s.Total - 1);
		Enlist(m, player);
	}

	private void Enlist(Member m, Ped player)
	{
		companions.Add(m);
		LeaveHangout(m);
		m.FriendId = gw.Crew.OnJoined(m.Ped, m.FriendId);
		Function.Call(Hash.CLEAR_PED_TASKS, m.Ped);
		m.Ped.IsPersistent = true;
		m.Escort = player.PedGroup.MemberCount >= 7;
		if (!m.Escort)
		{
			player.PedGroup.Add(m.Ped, leader: false);
			m.Ped.NeverLeavesGroup = true;
		}
		Function.Call(Hash.SET_PED_CAN_BE_TARGETTED_BY_PLAYER, m.Ped, Game.Player, false);
		Fighter(m.Ped);
		m.Blip?.Delete();
		m.Blip = m.Ped.AddBlip();
		GssiLife.OwnBlip.People(m.Blip);
		m.Blip.Scale = 0.75f;
		m.Blip.IsFriendly = true;
		m.Ped.PlayAmbientSpeech("GENERIC_YES");
		Gfx.Sound("SELECT");
	}

	private void Dismiss(Member m, bool sayBye)
	{
		companions.Remove(m);
		m.Blip?.Delete();
		m.Blip = null;
		if (m.Ped.Exists())
		{
			Ped character = Game.Player.Character;
			if (character != null && character.Exists() && character.PedGroup.Contains(m.Ped))
			{
				character.PedGroup.Remove(m.Ped);
			}
			if (sayBye && !m.Ped.IsDead)
			{
				m.Ped.PlayAmbientSpeech("GENERIC_BYE");
				Function.Call(Hash.CLEAR_PED_TASKS, m.Ped);
				Vector3 position = m.Ped.Position;
				Function.Call(Hash.TASK_WANDER_IN_AREA, m.Ped, position.X, position.Y, position.Z, 40f, 3f, 6f);
				Gfx.Sound("BACK");
			}
			m.Ped.MarkAsNoLongerNeeded();
		}
	}

	private void UpdateCompanions(Ped player)
	{
		foreach (Member item in companions.ToList())
		{
			if (!item.Ped.Exists() || item.Ped.IsDead)
			{
				if (item.FriendId != null)
				{
					gw.Crew.OnDied(item.FriendId);
				}
				Dismiss(item, sayBye: false);
			}
		}
		if (suspended.Count > 0)
		{
			return;
		}
		bool flag = player.Speed > 0.5f || player.IsInVehicle();
		if (companions.Count > 0 && GSSI.Ui.Ui.Time >= nextSeparation)
		{
			player.PedGroup.SeparationRange = 175f;
			nextSeparation = GSSI.Ui.Ui.Time + 5f;
		}
		int num = 0;
		foreach (Member companion in companions)
		{
			Ped ped = companion.Ped;
			if (companion.Escort && player.PedGroup.MemberCount < 7)
			{
				companion.Escort = false;
				Function.Call(Hash.CLEAR_PED_TASKS, ped);
			}
			if (!companion.Escort && !player.PedGroup.Contains(ped))
			{
				if (player.PedGroup.MemberCount < 7)
				{
					player.PedGroup.Add(ped, leader: false);
					ped.NeverLeavesGroup = true;
				}
				else
				{
					companion.Escort = true;
				}
			}
			if (companion.NextAct == 0f)
			{
				Fighter(ped);
			}
			if (ped.IsInCombat && GSSI.Ui.Ui.Time >= companion.NextTargetCheck)
			{
				companion.NextTargetCheck = GSSI.Ui.Ui.Time + 0.7f;
				int num2 = Function.Call<int>(Hash.GET_PED_TARGET_FROM_COMBAT_PED, ped, 0);
				if (num2 != 0 && num2 != player.Handle)
				{
					Ped ped2 = Entity.FromHandle(num2) as Ped;
					if (ped2 != null && ped2.Exists() && !ped2.IsDead && !IsThreat(ped2, ped, player))
					{
						Function.Call(Hash.CLEAR_PED_TASKS, ped);
						companion.NextAct = 0.001f;
					}
				}
			}
			if (GSSI.Ui.Ui.Time >= companion.NextAct && !ped.IsInVehicle() && !ped.IsInCombat)
			{
				companion.NextAct = GSSI.Ui.Ui.Time + 1f + (float)rnd.NextDouble() * 0.5f;
				Ped ped3 = NearestThreat(ped, player);
				if (ped3 != null)
				{
					Function.Call(Hash.TASK_COMBAT_PED, ped, ped3.Handle, 0, 16);
					companion.StuckSince = -1f;
					continue;
				}
			}
			if (companion.Escort)
			{
				EscortFollow(companion, player, num++);
			}
			else if (!flag || ped.IsInCombat || ped.IsInVehicle() || ped.IsGettingIntoVehicle || !(ped.Speed < 0.3f) || !(ped.Position.DistanceTo(player.Position) > 12f))
			{
				companion.StuckSince = -1f;
			}
			else if (companion.StuckSince < 0f)
			{
				companion.StuckSince = GSSI.Ui.Ui.Time;
			}
			else if (!(GSSI.Ui.Ui.Time - companion.StuckSince < 3f))
			{
				companion.StuckSince = -1f;
				Function.Call(Hash.CLEAR_PED_TASKS, ped);
				if (ped.Position.DistanceTo(player.Position) > 150f && !ped.IsOnScreen)
				{
					ped.Position = player.Position - player.ForwardVector * 6f;
				}
			}
		}
	}

	private void EscortFollow(Member m, Ped player, int slot)
	{
		Ped ped = m.Ped;
		float time = GSSI.Ui.Ui.Time;
		if (ped.IsInCombat || time < m.EscortOrderAt)
		{
			return;
		}
		m.EscortOrderAt = time + 3f;
		float num = ped.Position.DistanceTo(player.Position);
		if (num > 150f && !ped.IsOnScreen && !ped.IsInVehicle())
		{
			ped.Position = player.Position - player.ForwardVector * 6f;
			return;
		}
		Vehicle currentVehicle = player.CurrentVehicle;
		if (currentVehicle != null && currentVehicle.Exists())
		{
			if (ped.IsInVehicle(currentVehicle))
			{
				return;
			}
			int num2 = Function.Call<int>(Hash.GET_VEHICLE_MAX_NUMBER_OF_PASSENGERS, currentVehicle);
			for (int i = 0; i < num2; i++)
			{
				if (Function.Call<bool>(Hash.IS_VEHICLE_SEAT_FREE, currentVehicle, i, false))
				{
					Function.Call(Hash.TASK_ENTER_VEHICLE, ped, currentVehicle, 10000, i, 2f, 1, 0);
					m.EscortOrderAt = time + 6f;
					return;
				}
			}
		}
		else if (ped.IsInVehicle())
		{
			Function.Call(Hash.TASK_LEAVE_ANY_VEHICLE, ped, 0, 0);
			return;
		}
		int num3 = slot / 4 + 2;
		int num4 = slot % 4;
		Function.Call(Hash.TASK_FOLLOW_TO_OFFSET_OF_ENTITY, ped, player, ((float)num4 - 1.5f) * 1.6f, -1.8f * (float)num3, 0f, (num > 15f) ? 3f : 2f, -1, 1.5f, true);
	}

	private static void Fighter(Ped ped)
	{
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 46, true);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 5, true);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 0, true);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 17, false);
		Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 0, false);
		Function.Call(Hash.SET_PED_COMBAT_ABILITY, ped, 2);
		Function.Call(Hash.SET_PED_COMBAT_RANGE, ped, 2);
		Function.Call(Hash.SET_PED_COMBAT_MOVEMENT, ped, 2);
		Function.Call(Hash.SET_PED_ALERTNESS, ped, 3);
		Function.Call(Hash.SET_PED_SEEING_RANGE, ped, 225f);
		Function.Call(Hash.SET_PED_HEARING_RANGE, ped, 225f);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 21, true);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 50, true);
	}

	private Ped NearestThreat(Ped ped, Ped player)
	{
		Ped result = null;
		float num = 175f;
		Ped[] nearbyPeds = World.GetNearbyPeds(ped, 175f);
		foreach (Ped t in nearbyPeds)
		{
			if (!t.IsDead && t.Handle != player.Handle && !companions.Any((Member c) => c.Ped.Handle == t.Handle) && IsThreat(t, ped, player))
			{
				float num2 = t.Position.DistanceTo(ped.Position);
				if (num2 < num)
				{
					num = num2;
					result = t;
				}
			}
		}
		return result;
	}

	private bool IsThreat(Ped t, Ped companion, Ped player)
	{
		if (IsHostileFighter(t))
		{
			return true;
		}
		if (FriendlyFighter(t))
		{
			return false;
		}
		bool flag = Function.Call<bool>(Hash.IS_PED_IN_COMBAT, t.Handle, player.Handle) || Function.Call<bool>(Hash.IS_PED_IN_COMBAT, t.Handle, companion.Handle);
		if (!t.IsHuman)
		{
			if (flag)
			{
				return t.Position.DistanceTo(player.Position) < 30f;
			}
			return false;
		}
		if (flag)
		{
			return !Function.Call<bool>(Hash.IS_PED_FLEEING, t.Handle);
		}
		bool flag2 = Function.Call<bool>(Hash.IS_PED_IN_MELEE_COMBAT, t.Handle) || t.Weapons.Current.Group == WeaponGroup.Melee;
		if (Function.Call<int>(Hash.GET_RELATIONSHIP_BETWEEN_PEDS, t.Handle, player.Handle) == 5)
		{
			if (!flag2)
			{
				return t.Weapons.Current.Hash != WeaponHash.Unarmed;
			}
			return t.Position.DistanceTo(player.Position) < 60f;
		}
		return false;
	}

	public bool IsEnemyFighter(Ped t)
	{
		if (t == null)
		{
			return false;
		}
		foreach (Session value in sessions.Values)
		{
			if (value.GangId != S.MyGangId && (value.Members.Any((Member m) => m.Ped.Handle == t.Handle) || value.Rides.Any((Ride r) => r.Crew.Any((Member m) => m.Ped.Handle == t.Handle))))
			{
				return true;
			}
		}
		foreach (Squad squad in squads)
		{
			if (squad.GangId != S.MyGangId && squad.Members.Any((Member m) => m.Ped.Handle == t.Handle))
			{
				return true;
			}
		}
		int h = t.Model.Hash;
		return S.Gangs.Any((Gang g) => g.Id != S.MyGangId && g.Skins.Any((string m) => ModelCatalog.HashOf(m) == (uint)h));
	}

	private bool FriendlyFighter(Ped t)
	{
		foreach (Session value in sessions.Values)
		{
			if (value.GangId == S.MyGangId && value.Members.Any((Member m) => m.Ped.Handle == t.Handle))
			{
				return true;
			}
		}
		return false;
	}

	private bool IsHostileFighter(Ped t)
	{
		foreach (Session value in sessions.Values)
		{
			if ((value.Alert == Alert.Hostile || value.WarMode) && value.GangId != S.MyGangId && value.Members.Any((Member m) => !m.Dead && m.Ped.Handle == t.Handle))
			{
				return true;
			}
		}
		foreach (Squad squad in squads)
		{
			if (squad.GangId != S.MyGangId && (squad.HostileToPlayer || squad.TargetGang == S.MyGangId) && squad.Members.Any((Member m) => !m.Dead && m.Ped.Handle == t.Handle))
			{
				return true;
			}
		}
		return false;
	}

	public void SuspendCompanions(Ped leader)
	{
		foreach (Member item in companions.ToList())
		{
			if (item.Ped.Exists() && !item.Ped.IsDead)
			{
				if (leader.PedGroup.Contains(item.Ped))
				{
					leader.PedGroup.Remove(item.Ped);
				}
				Function.Call(Hash.CLEAR_PED_TASKS, item.Ped);
				Function.Call(Hash.TASK_GUARD_CURRENT_POSITION, item.Ped, 10f, 10f, true);
				suspended.Add(item);
			}
		}
	}

	public void ResumeCompanions(Ped leader)
	{
		foreach (Member item in suspended)
		{
			if (item.Ped.Exists() && !item.Ped.IsDead && companions.Contains(item))
			{
				Function.Call(Hash.CLEAR_PED_TASKS, item.Ped);
				leader.PedGroup.Add(item.Ped, leader: false);
				item.Ped.NeverLeavesGroup = true;
			}
		}
		suspended.Clear();
	}

	public void DismissAll()
	{
		foreach (Member item in companions.ToList())
		{
			Dismiss(item, sayBye: false);
		}
	}

	public const int GssiKey = -100;

	private float nextGssiRefresh;

	private int gssiZoneCount;

	private List<Zone> GssiZones()
	{
		var list = new List<Zone>();
		foreach (int d in gw.Holdings.GssiDistricts(S.MyGangId))
		{
			if (gw.Wars.WarIn(d) == null && d != gw.Missions.HoldsDistrict) list.AddRange(gw.Map.DistrictZones(d));
		}
		return list;
	}

	private int RealDistrict(Session s)
	{
		if (s.District != GssiKey) return s.District;
		Zone z = gw.Map.ZoneAt(Game.Player.Character.Position, S);
		if (z != null && z.Gang == S.MyGangId) return z.District;
		List<int> mine = gw.Map.DistrictsOf(S.MyGangId, S);
		return mine.Count > 0 ? mine[0] : s.District;
	}

	private Session StartGssi()
	{
		Session session = new Session
		{
			District = GssiKey,
			GangId = S.MyGangId,
			Zones = GssiZones()
		};
		List<int> mine = gw.Holdings.GssiDistricts(S.MyGangId);
		session.Total = mine.Sum((int d) => gw.Map.Fighters(d));
		Gang gang = S.Find(session.GangId);
		bool cars = gang != null && gang.Vehicles.Count > 0;
		session.VehiclesToPark = cars ? rnd.Next(1, 3) : 0;

		session.PatrolsToSpawn = cars ? (Math.Min(4, Math.Max(1, Math.Min(4, S.PatrolCars)) + 1) + 1) / 2 : 0;
		float totalArea = session.Zones.Sum((Zone z) => z.Area);
		for (int i = 0; i < session.Total; i++)
		{
			session.Pending.Add(new PendingSpawn
			{
				Point = RandomPoint(session.Zones, totalArea)
			});
		}
		gssiZoneCount = session.Zones.Count;
		sessions[GssiKey] = session;
		SetAttitude(session.GangId, Relationship.Respect);
		Log.Write($"Gssi ({session.GangId}): {mine.Count} districts merged, {session.Total} members, {session.PatrolsToSpawn} patrols.");
		return session;
	}

	private void RefreshGssi(Session s, Ped player)
	{
		if (GSSI.Ui.Ui.Time < nextGssiRefresh) return;
		nextGssiRefresh = GSSI.Ui.Ui.Time + 5f;
		List<Zone> zones = GssiZones();
		if (zones.Count != gssiZoneCount && zones.Count > 0)
		{
			s.Zones = zones;
			gssiZoneCount = zones.Count;
		}
		float area = s.Zones.Sum((Zone z) => z.Area);
		foreach (Member m in s.Members.ToList())
		{
			if (m.Dead || m.Ride != null || m.Escort || m.FriendId != null || m.Ped == null || !m.Ped.Exists()) continue;
			if (m.Ped.Position.DistanceTo(player.Position) < 260f || m.Ped.IsOnScreen) continue;
			EndLife(m, remove: true);
			if (m.Blip != null && m.Blip.Exists()) m.Blip.Delete();
			m.Ped.Delete();
			s.Members.Remove(m);
			s.Pending.Add(new PendingSpawn { Point = RandomPoint(s.Zones, area) });
		}
	}

	private Session Start(Zone zone)
	{
		Session session = new Session
		{
			District = zone.District,
			GangId = zone.Gang,
			Zones = gw.Map.DistrictZones(zone.District)
		};
		int val = (session.Total = gw.Map.Fighters(session.District));
		WarState warState = gw.Wars.WarIn(session.District);
		if (warState != null)
		{
			session.WarMode = true;
			session.Total = Math.Min(val, Difficulty.RaidCount(rnd));
		}
		Gang gang = S.Find(session.GangId);
		session.VehiclesToPark = ((gang != null && gang.Vehicles.Count > 0 && warState == null) ? rnd.Next(1, 4) : 0);
		int num = Math.Max(0, Math.Min(4, S.PatrolCars));

		session.PatrolsToSpawn = ((gang != null && gang.Vehicles.Count > 0 && warState == null && num > 0) ? rnd.Next(1, (num + 1) / 2 + 1) : 0);
		float totalArea = session.Zones.Sum((Zone z) => z.Area);
		for (int i = 0; i < session.Total; i++)
		{
			session.Pending.Add(new PendingSpawn
			{
				Point = RandomPoint(session.Zones, totalArea)
			});
		}
		sessions[session.District] = session;
		SetAttitude(session.GangId, (session.GangId == S.MyGangId) ? Relationship.Respect : Relationship.Neutral);
		if (warState != null && warState.Attacker == S.MyGangId)
		{
			GoHostile(session);
		}
		Log.Write($"District {session.District} ({session.GangId}): {session.Total} members, {session.Zones.Count} zones.");
		return session;
	}

	private Vector2 RandomPoint(List<Zone> zones, float totalArea)
	{
		float num = (float)rnd.NextDouble() * totalArea;
		Zone zone = zones[zones.Count - 1];
		foreach (Zone zone2 in zones)
		{
			if (num < zone2.Area)
			{
				zone = zone2;
				break;
			}
			num -= zone2.Area;
		}
		return new Vector2(zone.X1 + 5f + (float)rnd.NextDouble() * Math.Max(1f, zone.X2 - zone.X1 - 10f), zone.Y1 + 5f + (float)rnd.NextDouble() * Math.Max(1f, zone.Y2 - zone.Y1 - 10f));
	}

	private void SpawnPending(Session s, Ped player)
	{
		if (s.Pending.Count == 0 || GSSI.Ui.Ui.Time < nextSpawn)
		{
			return;
		}
		bool flag = s.Alert == Alert.Hostile || s.WarMode;
		nextSpawn = GSSI.Ui.Ui.Time + (flag ? 1.5f : 0.15f);
		Vector2 p2 = new Vector2(player.Position.X, player.Position.Y);
		PendingSpawn pendingSpawn;
		if (flag)
		{
			pendingSpawn = s.Pending[0];
			if (!NearPoint(s, p2, out pendingSpawn.Point))
			{
				return;
			}
		}
		else
		{
			pendingSpawn = s.Pending.FirstOrDefault(delegate(PendingSpawn p)
			{
				float num = p.Point.DistanceTo(p2);
				return num <= SpawnFar && num >= 20f;
			});
		}
		if (pendingSpawn == null)
		{
			return;
		}
		Vector3 vector = FindGround(pendingSpawn.Point, player.Position.Z);
		if (((vector != Vector3.Zero && InDistrict(s, vector) && vector.DistanceTo(player.Position) >= 20f) ? CreateMember(s, vector) : null) == null)
		{
			if (++pendingSpawn.Attempts >= 6)
			{
				s.Pending.Remove(pendingSpawn);
				s.Total--;
			}
			else
			{
				pendingSpawn.Point = RandomPoint(s.Zones, s.Zones.Sum((Zone z) => z.Area));
			}
		}
		else
		{
			s.Pending.Remove(pendingSpawn);
		}
	}

	private bool NearPoint(Session s, Vector2 player, out Vector2 point)
	{
		return NearPoint(s.Zones, player, out point);
	}

	private bool NearPoint(List<Zone> zones, Vector2 player, out Vector2 point)
	{
		float max = SpawnFar * 0.82f;
		float num = Math.Min(50f, max * 0.5f);
		List<Zone> list = zones.Where(delegate(Zone z)
		{
			float num4 = Math.Max(0f, Math.Max(z.X1 - player.X, player.X - z.X2));
			float num5 = Math.Max(0f, Math.Max(z.Y1 - player.Y, player.Y - z.Y2));
			return num4 * num4 + num5 * num5 <= max * max;
		}).ToList();
		if (list.Count == 0)
		{
			list = zones;
		}
		float totalArea = list.Sum((Zone z) => z.Area);
		for (int i = 0; i < 20; i++)
		{
			point = RandomPoint(list, totalArea);
			float num2 = point.DistanceTo(player);
			if (num2 >= num && num2 <= max)
			{
				return true;
			}
		}
		point = RandomPoint(list, totalArea);
		float num3 = point.DistanceTo(player);
		if (num3 >= 20f)
		{
			return num3 <= SpawnFar;
		}
		return false;
	}

	internal static Vector3 FindGround(Vector2 p, float hintZ)
	{
		OutputArgument outputArgument = new OutputArgument();
		bool num = Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE, p.X, p.Y, hintZ, outputArgument, 0, 3f, 0f);
		Vector3 vector = (num ? outputArgument.GetResult<Vector3>() : Vector3.Zero);
		if (!num || new Vector2(vector.X, vector.Y).DistanceTo(p) > 120f)
		{
			return OpenGround(p);
		}
		Vector3 probe = new Vector3(p.X, p.Y, vector.Z + 1f);
		if (StreetLevel(probe, onPavement: true, 28, vector.Z, out var result) || StreetLevel(probe, onPavement: false, 24, vector.Z, out result))
		{
			return result;
		}
		OutputArgument outputArgument2 = new OutputArgument();
		if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, p.X, p.Y, vector.Z + 2f, outputArgument2, false, false))
		{
			float result2 = outputArgument2.GetResult<float>();
			if (Math.Abs(result2 - vector.Z) < 4f)
			{
				return new Vector3(p.X, p.Y, result2);
			}
		}
		return Vector3.Zero;
	}

	private static Vector3 OpenGround(Vector2 p)
	{
		OutputArgument outputArgument = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, p.X, p.Y, 1000f, outputArgument, false, false))
		{
			return Vector3.Zero;
		}
		Vector3 probe = new Vector3(p.X, p.Y, outputArgument.GetResult<float>() + 1f);
		if (!SafeCoord(probe, onSidewalk: false, 24, out var result) || !(Math.Abs(result.Z - probe.Z) < 4f))
		{
			return Vector3.Zero;
		}
		return result;
	}

	private static bool StreetLevel(Vector3 probe, bool onPavement, int flags, float streetZ, out Vector3 result)
	{
		if (SafeCoord(probe, onPavement, flags, out result) && result.Z - streetZ < 4f)
		{
			return streetZ - result.Z < 10f;
		}
		return false;
	}

	private static bool SafeCoord(Vector3 probe, bool onSidewalk, int flags, out Vector3 result)
	{
		OutputArgument outputArgument = new OutputArgument();
		bool flag = Function.Call<bool>(Hash.GET_SAFE_COORD_FOR_PED, probe.X, probe.Y, probe.Z, onSidewalk, outputArgument, flags);
		result = (flag ? outputArgument.GetResult<Vector3>() : Vector3.Zero);
		return flag;
	}

	private static bool InDistrict(Session s, Vector3 p)
	{
		return InZones(s.Zones, p);
	}

	internal static bool InZones(List<Zone> zones, Vector3 p)
	{
		return zones.Any((Zone z) => z.Contains(p.X, p.Y));
	}

	private Ped CreateMember(Session s, Vector3 pos)
	{
		Gang gang = S.Find(s.GangId);
		if (gang == null)
		{
			return null;
		}
		Ped ped = SpawnGangPed(gang, pos);
		if (ped == null)
		{
			return null;
		}
		Member member = new Member
		{
			Ped = ped
		};
		s.Members.Add(member);
		if (s.GangId != S.MyGangId)
		{
			EnemyBlip(member, S.Find(s.GangId));
		}
		else
		{
			FriendlyBlip(member);
		}
		if (s.Alert == Alert.Hostile)
		{
			Attack(member);
		}
		else if (s.WarMode)
		{
			FightHated(member.Ped);
		}
		else
		{
			Idle(member);
		}
		return ped;
	}

	internal Ped SpawnGangPed(Gang gang, Vector3 pos)
	{
		Model? model = PickModel(gang);
		if (!model.HasValue)
		{
			return null;
		}
		Model value = model.Value;
		Function.Call(Hash.REQUEST_COLLISION_AT_COORD, pos.X, pos.Y, pos.Z);
		Ped ped = Spawn.Ped(value, pos, (float)rnd.NextDouble() * 360f);
		value.MarkAsNoLongerNeeded();
		if (ped == null || !ped.Exists())
		{
			return null;
		}
		settling.Add((ped, GSSI.Ui.Ui.Time + 12f));
		SetupGangPed(ped, gang);
		if (gang.Id == S.MyGangId && gw.Holdings.Has(pos, "armory"))
		{
			ped.Weapons.Give((rnd.Next(2) == 0) ? WeaponHash.CarbineRifle : WeaponHash.AssaultSMG, 300, equipNow: true, isAmmoLoaded: true);
			ped.Armor = 60;
		}
		return ped;
	}

	private void Settle(Ped player)
	{
		if (settling.Count == 0 || GSSI.Ui.Ui.Time < nextSettle)
		{
			return;
		}
		nextSettle = GSSI.Ui.Ui.Time + 0.5f;
		OutputArgument outputArgument = new OutputArgument();
		for (int num = settling.Count - 1; num >= 0; num--)
		{
			var (ped, num2) = settling[num];
			if (!ped.Exists() || ped.IsDead || GSSI.Ui.Ui.Time > num2)
			{
				settling.RemoveAt(num);
			}
			else if (!ped.IsInVehicle() && !ped.IsRagdoll && !ped.IsFalling && !ped.IsClimbing && !ped.IsJumping && !(Function.Call<float>(Hash.GET_ENTITY_HEIGHT_ABOVE_GROUND, ped) < 1.3f))
			{
				Vector3 position = ped.Position;
				if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, position.X, position.Y, position.Z + 0.5f, outputArgument, false, false))
				{
					float result = outputArgument.GetResult<float>();
					if (!(position.Z - result < 1.3f) && !(position.Z - result > 6f))
					{
						ped.Position = new Vector3(position.X, position.Y, result);
					}
				}
			}
		}
	}

	internal void SetupGangPed(Ped ped, Gang gang, bool keepLook = false)
	{
		if (!keepLook)
		{
			Function.Call(Hash.SET_PED_RANDOM_COMPONENT_VARIATION, ped, 0);
			Function.Call(Hash.SET_PED_RANDOM_PROPS, ped);
		}
		ped.IsPersistent = true;
		ped.RelationshipGroup = Group(gang.Id);
		WeaponHash[] value;
		WeaponHash[] set = (Lore.Loadouts.TryGetValue(gang.Id, out value) ? value : Lore.DefaultLoadout);
		if (gang.Id == "feds")
		{
			Federals.Arm(ped, rnd);
		}
		else if (StateTerritory.IsState(gang.Id))
		{

		}
		else if (Difficulty.HeavyWeapons && rnd.Next(100) < 15)
		{
			GiveHeavy(ped);
		}
		else
		{
			ped.Weapons.Give(PickLoadoutWeapon(set), 250, equipNow: false, isAmmoLoaded: true);
		}
		ped.Accuracy = rnd.Next(20, 45);
		float num = gw.Politics.FighterHealthMul(gang.Id);
		if (Math.Abs(num - 1f) > 0.01f)
		{
			int num2 = Math.Max(110, (int)((float)ped.MaxHealth * num));
			Function.Call(Hash.SET_PED_MAX_HEALTH, ped, num2);
			Function.Call(Hash.SET_ENTITY_HEALTH, ped, num2);
		}
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 46, true);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 5, true);
		Function.Call(Hash.SET_PED_COMBAT_ABILITY, ped, 1);
		if (StateTerritory.IsState(gang.Id))
		{
			StateTerritory.Arm(ped, gang.Id, rnd);
		}
	}

	private WeaponHash PickLoadoutWeapon(WeaponHash[] set)
	{
		WeaponHash[] array = set.Where((WeaponHash w) => Function.Call<int>(Hash.GET_WEAPONTYPE_GROUP, w) != MeleeGroup).ToArray();
		WeaponHash[] array2 = set.Where((WeaponHash w) => Function.Call<int>(Hash.GET_WEAPONTYPE_GROUP, w) == MeleeGroup).ToArray();
		if (array2.Length != 0 && (array.Length == 0 || rnd.Next(8) == 0))
		{
			return array2[rnd.Next(array2.Length)];
		}
		if (array.Length == 0)
		{
			return WeaponHash.Pistol;
		}
		return array[rnd.Next(array.Length)];
	}

	private void GiveHeavy(Ped ped)
	{
		ped.Weapons.Give(HeavyLoadout[rnd.Next(HeavyLoadout.Length)], 400, equipNow: false, isAmmoLoaded: true);
		ped.Weapons.Give(WeaponHash.Pistol, 100, equipNow: false, isAmmoLoaded: false);
		if ((heavyCarrier == null || !heavyCarrier.Exists() || heavyCarrier.IsDead) && rnd.Next(100) < 25)
		{
			ped.Weapons.Give(Heaviest[rnd.Next(Heaviest.Length)], 12, equipNow: true, isAmmoLoaded: true);
			heavyCarrier = ped;
		}
	}

	private void Rouse(Member m, Ped player, bool chasePlayer)
	{
		float time = GSSI.Ui.Ui.Time;
		if (time < m.RouseAt)
		{
			return;
		}
		m.RouseAt = time + 4f;
		Ped ped = m.Ped;
		if (!(ped == null) && ped.Exists() && !ped.IsDead && !ped.IsInVehicle() && !ped.IsRagdoll && !ped.IsGettingUp && !Function.Call<bool>(Hash.IS_PED_IN_COMBAT, ped.Handle, 0) && !(ped.Velocity.Length() > 0.6f))
		{
			float num = ped.Position.DistanceTo(player.Position);
			if (!chasePlayer || num < 90f)
			{
				FightHated(ped);
			}
			else
			{
				Function.Call(Hash.TASK_GO_TO_ENTITY, ped, player, -1, 30f, 3f, 1073741824, 0);
			}
		}
	}

	internal static void FightHated(Ped ped)
	{
		Function.Call(Hash.TASK_COMBAT_HATED_TARGETS_AROUND_PED, ped, 250f, 0);
	}

	public void EngageDefenders(int district)
	{
		Session session = SessionFor(district);
		if (session == null || session.WarMode)
		{
			return;
		}
		session.WarMode = true;
		foreach (Member item in session.Members.Where((Member m) => !m.Dead))
		{
			FightHated(item.Ped);
		}
	}

	public void MakeHostile(int district)
	{
		Session session = SessionFor(district);
		if (session != null)
		{
			GoHostile(session);
		}
	}

	internal Gang GangOf(string id)
	{
		if (StateTerritory.IsState(id))
		{
			return StateTerritory.GangFor(id);
		}
		if (!(id == "feds"))
		{
			return S.Find(id);
		}
		return Federals.Gang;
	}

	public void ReleaseDistrict(int district)
	{
		Session session = SessionFor(district);
		if (session != null)
		{
			Release(session);
		}
	}

	private Model? PickModel(Gang gang)
	{
		foreach (string item in Lore.RankSkins((gang.Skins.Count > 0) ? gang.Skins : (Lore.DefaultGangs().FirstOrDefault((Gang g) => g.Id == gang.Id)?.Skins ?? new List<string> { "g_m_y_strpunk_01", "g_m_y_strpunk_02" })).OrderBy((string _) => rnd.Next()))
		{
			Model model = ModelCatalog.ToModel(item);
			if (Spawn.Known(model) && model.IsPed && Spawn.Load(model))
			{
				return model;
			}
		}
		return null;
	}

	private void Idle(Member m)
	{
		if (m.Ped.IsInVehicle())
		{
			Vehicle currentVehicle = m.Ped.CurrentVehicle;
			if (currentVehicle.Driver != null && currentVehicle.Driver.Handle == m.Ped.Handle)
			{
				Cruise(m.Ped, currentVehicle);
			}
			return;
		}
		Function.Call(Hash.CLEAR_PED_TASKS, m.Ped);
		if (rnd.NextDouble() < 0.5)
		{
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, m.Ped, Scenarios[rnd.Next(Scenarios.Length)], 0, true);
			return;
		}
		Vector3 position = m.Ped.Position;
		Function.Call(Hash.TASK_WANDER_IN_AREA, m.Ped, position.X, position.Y, position.Z, 25f, 3f, 6f);
	}

	private void UpdateMembers(Session s, Ped player)
	{
		foreach (Member member in s.Members)
		{
			if (member.Dead)
			{
				continue;
			}
			if (!member.Ped.Exists() || member.Ped.IsDead)
			{
				member.Dead = true;
				member.Blip?.Delete();
				member.Blip = null;
				if (member.Ped.Exists() && KilledBy(member.Ped, player))
				{
					s.KilledByPlayer++;
					gw.Politics.OnPlayerKilledFighter(s.GangId);
					gw.Streaks.OnKill(s.GangId, s.District);
				}
				else if (member.Ped.Exists())
				{
					CreditCompanion(member.Ped);
				}
				if (s.GangId != S.MyGangId && member.Ped.Exists())
				{
					gw.Graffiti.OnEnemyDown(member.Ped);
				}
				DrainForDeath(s);
				if (s.GangId != S.MyGangId && s.Alert != Alert.Hostile && member.Ped.Exists() && KilledBy(member.Ped, player))
				{
					GoHostile(s);
				}
				if (member.Ped.Exists())
				{
					member.Ped.MarkAsNoLongerNeeded();
				}
			}
			else if (s.GangId != S.MyGangId && s.Alert != Alert.Hostile && member.Ped.HasBeenDamagedBy(player))
			{
				GoHostile(s);
			}
		}
		if (s.Alert == Alert.Hostile || s.WarMode)
		{
			foreach (Member member2 in s.Members)
			{
				if (!member2.Dead)
				{
					Rouse(member2, player, s.GangId != S.MyGangId && s.Alert == Alert.Hostile);
				}
			}
		}

		bool noGangAim = string.IsNullOrEmpty(S.MyGangId) && !s.Members.Any((Member m) => !m.Dead && m.Ped.Exists() && m.Ped.Position.DistanceTo(player.Position) < 60f && (Function.Call<bool>(Hash.IS_PLAYER_FREE_AIMING_AT_ENTITY, Game.Player, m.Ped) || Function.Call<bool>(Hash.IS_PLAYER_TARGETTING_ENTITY, Game.Player, m.Ped)));
		if (s.GangId != S.MyGangId && s.Alert != Alert.Hostile && !s.WarMode && player.IsShooting && !noGangAim && !FriendlyToPlayer(s.GangId) && (s == Active || s.Members.Any((Member m) => !m.Dead && m.Ped.Position.DistanceTo(player.Position) < 60f)))
		{
			GoHostile(s);
		}
	}

	private void DrainForDeath(Session s)
	{
		float num = (float)S.KillDrainX100 / 100f * 35f / (float)Difficulty.MaxFighters;
		int rd = RealDistrict(s);
		s.DeathDrain += num * ((s.GangId == S.MyGangId) ? gw.Holdings.DrainFactor(rd) : 1f);
		int num2 = (int)s.DeathDrain;
		if (num2 > 0)
		{
			s.DeathDrain -= num2;
			if (gw.Map.DistrictOwner(rd) == s.GangId)
			{
				gw.Map.AdjustResources(rd, -num2, save: false);
			}
		}
	}

	private void CreditCompanion(Ped victim)
	{
		Entity killer = victim.Killer;
		if (!(killer == null) && killer.Exists())
		{
			Member member = companions.FirstOrDefault((Member x) => x.Ped.Exists() && x.Ped.Handle == killer.Handle);
			if (member != null && member.FriendId != null)
			{
				gw.Crew.OnKill(member.FriendId, member.Ped);
			}
		}
	}

	internal static bool KilledBy(Ped victim, Ped player)
	{
		Entity killer = victim.Killer;
		if (killer == null || !killer.Exists())
		{
			return false;
		}
		if (killer.Handle == player.Handle)
		{
			return true;
		}
		if (player.IsInVehicle())
		{
			return killer.Handle == player.CurrentVehicle.Handle;
		}
		return false;
	}

	internal bool FriendlyToPlayer(string gangId)
	{
		if (!string.IsNullOrEmpty(S.MyGangId))
		{
			return gw.Politics.Friendly(gangId, S.MyGangId);
		}
		return false;
	}

	private void Watch(Session s, Ped player, float dt)
	{
		if (s.Alert == Alert.Hostile)
		{
			return;
		}
		if (FriendlyToPlayer(s.GangId) || BossEscort() || string.IsNullOrEmpty(S.MyGangId))
		{
			if (s.Alert == Alert.Provoked)
			{
				CalmDown(s);
			}
			s.Idle = 0f;
			return;
		}
		if (s.Alert == Alert.Calm)
		{
			if ((player.IsInVehicle() ? player.CurrentVehicle.Speed : player.Speed) < 1.5f)
			{
				s.Idle += dt;
			}
			else
			{
				s.Idle = Math.Max(0f, s.Idle - dt);
			}
			if (s.Idle >= S.NoticeSeconds * GssiLife.Reputation.NoticeFactor() && s.Alive > 0)
			{
				Provoke(s, player);
			}
			return;
		}
		if (GSSI.Ui.Ui.Time >= s.FireAt)
		{
			GoHostile(s);
			return;
		}
		foreach (Member member in s.Members)
		{
			if (!member.Provoker || member.Dead || GSSI.Ui.Ui.Time < member.NextAct)
			{
				continue;
			}
			float num = member.Ped.Position.DistanceTo(player.Position);
			if (member.Ped.IsInVehicle())
			{
				Vehicle currentVehicle = member.Ped.CurrentVehicle;
				bool flag = currentVehicle.Driver != null && currentVehicle.Driver.Handle == member.Ped.Handle;
				if (num > 22f)
				{
					if (flag)
					{
						DriveTo(member.Ped, currentVehicle, player.Position, 15f, 786603, 12f);
					}
					member.NextAct = GSSI.Ui.Ui.Time + 2.5f;
				}
				else
				{
					LeaveCar(member.Ped, currentVehicle);
					member.NextAct = GSSI.Ui.Ui.Time + 1.8f;
				}
			}
			else if (num > 2.6f)
			{
				Function.Call(Hash.TASK_GO_TO_ENTITY, member.Ped, player, -1, 1.8f, (num > 15f) ? 2.5f : 1.2f, 1073741824, 0);
				member.NextAct = GSSI.Ui.Ui.Time + 1.5f;
			}
			else
			{
				Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, member.Ped, player, 1200);
				member.Ped.PlayAmbientSpeech(Insults[rnd.Next(Insults.Length)], SpeechModifier.ForceShouted);
				if (num < 1.9f && !player.IsInVehicle())
				{
					Shove(member.Ped, player);
				}
				member.NextAct = GSSI.Ui.Ui.Time + 2.5f + (float)rnd.NextDouble() * 2f;
			}
		}
	}

	private void Provoke(Session s, Ped player)
	{
		s.Alert = Alert.Provoked;
		s.FireAt = GSSI.Ui.Ui.Time + S.FireSeconds;
		int count = rnd.Next(3, 6);
		foreach (Member item in (from m in s.Members
			where !m.Dead
			orderby m.Ped.Position.DistanceTo(player.Position)
			select m).Take(count))
		{
			item.Provoker = true;
			item.NextAct = 0f;
			if (!item.Ped.IsInVehicle())
			{
				Function.Call(Hash.CLEAR_PED_TASKS, item.Ped);
			}
		}
		foreach (Member item2 in s.Members.Where((Member m) => m.Provoker && m.Ride != null).ToList())
		{
			foreach (Member item3 in item2.Ride.Crew.Where((Member c) => !c.Dead))
			{
				item3.Provoker = true;
			}
		}
		Gang gang = S.Find(s.GangId);
		Toast.Show(Loc.T("gw.noticed"), gang?.Name ?? "", Col.Rgb(gang?.Color ?? 16729685));
		Function.Call(Hash.REQUEST_ANIM_DICT, "reaction@shove");
	}

	private void Shove(Ped ped, Ped player)
	{
		if (Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, "reaction@shove"))
		{
			Function.Call(Hash.TASK_PLAY_ANIM, ped, "reaction@shove", "shove_var_a", 8f, -8f, 1200, 48, 0f, false, false, false);
		}
		if (rnd.NextDouble() < 0.35)
		{
			Vector3 normalized = (player.Position - ped.Position).Normalized;
			Function.Call(Hash.SET_PED_TO_RAGDOLL, player, 600, 900, 0, false, false, false);
			Function.Call(Hash.APPLY_FORCE_TO_ENTITY, player, 1, normalized.X * 6f, normalized.Y * 6f, 1f, 0f, 0f, 0f, 0, false, true, true, false, true);
		}
	}

	private void CalmDown(Session s)
	{
		s.Alert = Alert.Calm;
		s.Idle = 0f;
		foreach (Member item in s.Members.Where((Member m) => m.Provoker && !m.Dead))
		{
			item.Provoker = false;
			Idle(item);
		}
	}

	private void GoHostile(Session s)
	{
		if (s.Alert == Alert.Hostile)
		{
			return;
		}
		if (calmHold.TryGetValue(s.GangId, out float hold) && GSSI.Ui.Ui.Time < hold && s != Active)
		{
			return;
		}
		s.Alert = Alert.Hostile;
		SetAttitude(s.GangId, Relationship.Hate);
		foreach (Member item in s.Members.Where((Member m) => !m.Dead))
		{
			Attack(item);
		}
		Gang gang = S.Find(s.GangId);
		Toast.Show(Loc.T("gw.war"), gang?.Name ?? "", Col.Rgb(gang?.Color ?? 16729685));
	}

	private void Attack(Member m)
	{
		Ped character = Game.Player.Character;
		Function.Call(Hash.TASK_COMBAT_PED, m.Ped, character, 0, 16);
		EnemyBlip(m);
	}

	private static void FriendlyBlip(Member m)
	{
		if (!(m.Blip != null))
		{
			m.Blip = m.Ped.AddBlip();
			m.Blip.Color = BlipColor.Green;
			m.Blip.Scale = 0.5f;
			m.Blip.IsShortRange = true;
			m.Blip.IsFriendly = true;
		}
	}

	private void UpdateWarBlips()
	{
		if (GSSI.Ui.Ui.Time < nextWarBlips)
		{
			return;
		}
		nextWarBlips = GSSI.Ui.Ui.Time + 0.4f;
		WarPhaseBlue = !WarPhaseBlue;
		foreach (Session value in sessions.Values)
		{
			bool on = value.GangId != S.MyGangId && value.Alert == Alert.Hostile;
			foreach (Member member2 in value.Members)
			{
				if (!member2.Dead)
				{
					Flash(member2, on);
				}
			}
		}
		foreach (Squad squad in squads)
		{
			bool on2 = squad.GangId != S.MyGangId && (squad.HostileToPlayer || squad.TargetGang == S.MyGangId);
			foreach (Member member3 in squad.Members)
			{
				if (!member3.Dead)
				{
					Flash(member3, on2);
				}
			}
		}
		for (int num = Flashers.Count - 1; num >= 0; num--)
		{
			Member member = Flashers[num];
			if (member.Dead || member.Blip == null || member.Ped == null || !member.Ped.Exists() || member.Ped.IsDead)
			{
				Flashers.RemoveAt(num);
			}
			else
			{
				Paint(member, WarPhaseBlue);
			}
		}
	}

	private static void Paint(Member m, bool red)
	{
		if (!(m.Blip == null) && m.ShownBlue != red)
		{
			m.ShownBlue = red;
			if (red || m.Rgb < 0)
			{
				m.Blip.Color = BlipColor.Red;
			}
			else
			{
				Function.Call(Hash.SET_BLIP_COLOUR, m.Blip.Handle, (m.Rgb << 8) | 0xFF);
			}
		}
	}

	internal static void Flash(Member m, bool on)
	{
		if (m.Blip == null || m.Flashing == on)
		{
			return;
		}
		m.Flashing = on;
		m.Blip.Scale = (on ? 0.75f : 0.6f);
		if (on)
		{
			if (!Flashers.Contains(m))
			{
				Flashers.Add(m);
			}
		}
		else
		{
			Flashers.Remove(m);
			Paint(m, red: false);
		}
	}

	internal static void EnemyBlip(Member m, Gang gang = null)
	{
		if (!(m.Blip != null) && !(m.Ped == null) && m.Ped.Exists())
		{
			m.Flashing = false;
			m.ShownBlue = false;
			m.Rgb = gang?.Color ?? (-1);
			m.Blip = m.Ped.AddBlip();
			if (gang != null)
			{
				Function.Call(Hash.SET_BLIP_COLOUR, m.Blip.Handle, (gang.Color << 8) | 0xFF);
			}
			else
			{
				m.Blip.Color = BlipColor.Red;
			}
			m.Blip.Scale = 0.6f;
			m.Blip.IsShortRange = false;
			m.Blip.Name = gang?.Name ?? "Enemy";
		}
	}

	private void CheckCapture(Session s)
	{
		if (s.GangId == S.MyGangId || s.Pending.Count > 0 || s.Alive > 0 || gw.Wars.WarIn(s.District) != null)
		{
			return;
		}
		if (s.Members.Count == 0 && gw.Map.Fighters(s.District) == 0)
		{
			if (s.EmptySince < 0f)
			{
				s.EmptySince = GSSI.Ui.Ui.Time;
				Toast.Show(Loc.T("gw.empty"), S.Find(s.GangId)?.Name ?? "", Theme.Accent, string.Format("{0} {1:0} {2}", Loc.T("gw.empty.note"), 10f, Loc.T("hud.sec")), "empty");
			}
			if (GSSI.Ui.Ui.Time - s.EmptySince < 10f)
			{
				return;
			}
		}
		else if (s.Members.Count == 0 || s.KilledByPlayer == 0)
		{
			return;
		}
		if (string.IsNullOrEmpty(S.MyGangId))
		{
			if (!s.NoGangHintShown)
			{
				s.NoGangHintShown = true;
				Toast.Show(Loc.T("gw.cleared"), Loc.T("gw.pickgang"), Theme.Accent);
			}
			return;
		}
		Gang gang = S.Find(S.MyGangId);
		if (!gw.Map.SpendResources(S.MyGangId, S.AttackCost, S))
		{
			if (!s.NoFundsHintShown)
			{
				s.NoFundsHintShown = true;
				Toast.Show(Loc.T("gw.cleared"), Loc.T("cost.nofunds"), Theme.Accent, string.Format("{0}: {1}", Loc.T("cost.need"), S.AttackCost));
			}
			return;
		}
		string gangId = s.GangId;
		gw.Map.SetDistrictOwner(s.District, S.MyGangId);
		gw.Wars.Cancel(s.District);
		Log.Write($"District {s.District} captured from {gangId} by {S.MyGangId}.");
		SetAttitude(gangId, Relationship.Neutral);
		Release(s);
		Active = null;
		gw.OnTerritoryChanged();
		Toast.Show(Loc.T("gw.captured"), gang.Name, Col.Rgb(gang.Color));
		Gfx.Sound("Mission_Pass_Notify", "DLC_HEISTS_GENERAL_FRONTEND_SOUNDS");
	}

	private void Release(Session s)
	{
		ReleaseRaid(s);
		ReleaseHangout(s);
		Ped character = Game.Player.Character;
		foreach (Member member in s.Members)
		{
			member.Blip?.Delete();
			member.Blip = null;
			if (!member.Ped.Exists())
			{
				continue;
			}
			bool flag = character == null || member.Ped.Position.DistanceTo(character.Position) > 150f;
			if (!member.Dead && flag && !member.Ped.IsOnScreen)
			{
				member.Ped.Delete();
				continue;
			}
			if (!member.Dead && s.Alert == Alert.Hostile)
			{
				Function.Call(Hash.CLEAR_PED_TASKS, member.Ped);
				Vector3 position = member.Ped.Position;
				Function.Call(Hash.TASK_WANDER_IN_AREA, member.Ped, position.X, position.Y, position.Z, 30f, 3f, 6f);
			}
			member.Ped.MarkAsNoLongerNeeded();
		}
		s.Members.Clear();
		foreach (Vehicle vehicle in s.Vehicles)
		{
			if (vehicle.Exists())
			{
				vehicle.MarkAsNoLongerNeeded();
			}
		}
		s.Vehicles.Clear();
		sessions.Remove(s.District);
		gw.Streaks.EndFight(s.District);
		if (Active == s)
		{
			Active = null;
		}
		if (s.Alert == Alert.Hostile && !sessions.Values.Any((Session o) => o.GangId == s.GangId && o.Alert == Alert.Hostile))
		{
			SetAttitude(s.GangId, Relationship.Neutral);
		}
	}

	public void ReleaseGang(string gangId)
	{
		foreach (Session item in sessions.Values.Where((Session s) => s.GangId == gangId).ToList())
		{
			Release(item);
		}
		foreach (Squad item2 in squads.Where((Squad q) => q.GangId == gangId || q.TargetGang == gangId).ToList())
		{
			EndSquad(item2);
		}
		if (WarAway != null && WarAway.GangId == gangId)
		{
			WarAway = null;
		}
	}

	public void ReleaseAll()
	{
		ReleaseKeeper();
		foreach (Session item in sessions.Values.ToList())
		{
			Release(item);
		}
		foreach (Squad item2 in squads.ToList())
		{
			EndSquad(item2);
		}
		neutral = null;
		Active = null;
		WarAway = null;
		DismissAll();
		if (wantedSuppressed)
		{
			Game.MaxWantedLevel = 5;
			wantedSuppressed = false;
		}
	}

	private void StreetGangFriendly(Ped player)
	{
		if (GSSI.Ui.Ui.Time < nextStreetGang)
		{
			return;
		}
		nextStreetGang = GSSI.Ui.Ui.Time + 5f;
		if (Function.Call<bool>(Hash.GET_MISSION_FLAG))
		{
			return;
		}
		string text = (gw.Enabled ? (S.MyGangId ?? "") : "");
		if (streetGangSet != null && streetGangSet != text && StreetGroups.TryGetValue(streetGangSet, out var value))
		{
			string[] array = value;
			for (int i = 0; i < array.Length; i++)
			{
				SetStreetGroup(array[i], player, Relationship.Neutral);
			}
		}
		streetGangSet = text;
		if (text == "" && gw.Enabled)
		{
			NeutralWhenNoGang(player);
		}
		if (StreetGroups.TryGetValue(text, out var value2))
		{
			string[] array = value2;
			foreach (string text2 in array)
			{
				SetStreetGroup(text2, player, Relationship.Respect);
				int num = Function.Call<int>(Hash.GET_HASH_KEY, text2);
				int hash = Group(text).Hash;
				Function.Call(Hash.SET_RELATIONSHIP_BETWEEN_GROUPS, 1, num, hash);
				Function.Call(Hash.SET_RELATIONSHIP_BETWEEN_GROUPS, 1, hash, num);
			}
		}
	}

	private bool noGangNeutralDone;

	private void NeutralWhenNoGang(Ped player)
	{
		foreach (string[] value in StreetGroups.Values)
		{
			foreach (string name in value)
			{
				SetStreetGroup(name, player, Relationship.Neutral);
			}
		}
		if (noGangNeutralDone)
		{
			return;
		}
		noGangNeutralDone = true;
		foreach (Gang g in S.Gangs)
		{
			bool hostile = sessions.Values.Any((Session s) => s.GangId == g.Id && s.Alert == Alert.Hostile) || squads.Any((Squad q) => q.GangId == g.Id && q.HostileToPlayer);
			if (!hostile)
			{
				SetAttitude(g.Id, Relationship.Neutral);
			}
		}
		Log.Write("gangs: player not in gang -> neutral");
		Log.Write("gangs: density x0.5 (fighters " + Difficulty.MaxFighters + ", hangouts " + Math.Min(S.HangoutsMax, Difficulty.HangoutsCap) + ", raid x" + Difficulty.RaidDensity + ")");
	}

	private static void SetStreetGroup(string name, Ped player, Relationship r)
	{
		int num = Function.Call<int>(Hash.GET_HASH_KEY, name);
		int hash = player.RelationshipGroup.Hash;
		Function.Call(Hash.SET_RELATIONSHIP_BETWEEN_GROUPS, (int)r, num, hash);
		Function.Call(Hash.SET_RELATIONSHIP_BETWEEN_GROUPS, (int)r, hash, num);
	}

	internal RelationshipGroup Group(string gangId)
	{
		if (!groups.TryGetValue(gangId, out var value))
		{
			value = (groups[gangId] = World.AddRelationshipGroup("SOL_" + gangId.ToUpperInvariant()));
		}
		return value;
	}

	internal void SetAttitude(string gangId, Relationship r)
	{
		Ped character = Game.Player.Character;
		if (!(character == null) && character.Exists())
		{
			Group(gangId).SetRelationshipBetweenGroups(character.RelationshipGroup, r, bidirectionally: true);
			if (!string.IsNullOrEmpty(S.MyGangId) && gangId != S.MyGangId && r != Relationship.Respect)
			{
				Group(gangId).SetRelationshipBetweenGroups(Group(S.MyGangId), (r == Relationship.Hate) ? Relationship.Hate : Relationship.Neutral, bidirectionally: true);
			}
		}
	}

	public bool MarketStillOpen(Ped player)
	{
		if (Market != null && Market.Seller != null && Market.Seller.Exists() && !Market.Seller.IsDead && Active != null && Active.Alert == Alert.Calm && player.Position.DistanceTo(Market.Seller.Position) < 5f)
		{
			return hangouts.Values.Any((List<Hangout> l) => l.Any((Hangout h) => h.Stall == Market));
		}
		return false;
	}

	private bool InHangout(Member m)
	{
		return hangouts.Values.Any((List<Hangout> l) => l.Any((Hangout h) => h.Crowd.Contains(m) || h.Dj == m));
	}

	public string ForceHangout(string kind)
	{
		Ped character = Game.Player.Character;
		Session active = Active;
		if (active == null || active.Alert != 0 || active.WarMode || RaidOn(active))
		{
			return Loc.T("set.testnodistrict");
		}
		if (!hangouts.TryGetValue(active, out var value))
		{
			value = (hangouts[active] = new List<Hangout>());
		}
		HangoutKind i = ((kind == "party") ? HangoutKind.Party : HangoutKind.Market);
		foreach (Hangout item in value.Where((Hangout h) => h.Kind == i).ToList())
		{
			DropHangout(item);
			value.Remove(item);
		}
		if (value.Count >= 4)
		{
			DropHangout(value[0]);
			value.RemoveAt(0);
		}
		List<Member> list2 = active.Members.Where((Member m) => !m.Dead && m.Ped.Exists() && !m.Ped.IsInVehicle() && !m.Provoker && m.FriendId == null && !InHangout(m) && !InRaid(m)).ToList();
		Gang gang = S.Find(active.GangId);
		if (list2.Count < 3 || gang == null || (i == HangoutKind.Market && gang.Vehicles.Count == 0))
		{
			return Loc.T("set.testfail");
		}
		foreach (Member item2 in list2)
		{
			EndLife(item2);
		}
		Hangout hangout = ((i == HangoutKind.Party) ? MakeParty(active, list2, character, near: true) : MakeMarket(active, gang, list2, character, near: true));
		if (hangout == null)
		{
			return Loc.T("set.testfail");
		}
		value.Add(hangout);
		return null;
	}

	private void UpdateHangout(Session s, Ped player)
	{
		if (!hangouts.TryGetValue(s, out var list))
		{
			hangouts[s] = (list = new List<Hangout>());
		}
		MarketPrompt = false;
		if (s.Alert != 0 || s.WarMode || RaidOn(s))
		{
			foreach (Hangout item in list)
			{
				EndHangout(item);
			}
			list.Clear();
			return;
		}
		foreach (Hangout item2 in list.ToList())
		{
			TickHangout(s, item2, player);
		}
		if (!hangoutTarget.TryGetValue(s, out var value))
		{
			value = (hangoutTarget[s] = Math.Min(Math.Min(Math.Max(0, S.HangoutsMax), Difficulty.HangoutsCap), 2 + rnd.Next(3)));
		}
		if (list.Count >= value || (nextHangoutTry.TryGetValue(s, out var value2) && GSSI.Ui.Ui.Time < value2))
		{
			return;
		}
		nextHangoutTry[s] = GSSI.Ui.Ui.Time + 3f;
		List<Member> list2 = s.Members.Where((Member m) => !m.Dead && m.Ped.Exists() && !m.Ped.IsInVehicle() && !m.Provoker && m.FriendId == null && !m.Ped.IsOnScreen && !InHangout(m)).ToList();
		Gang gang = S.Find(s.GangId);
		List<HangoutKind> list3 = new List<HangoutKind>();
		if (list2.Count >= 4 && gang != null && gang.Vehicles.Count > 0)
		{
			list3.Add(HangoutKind.Car);
		}
		if (list2.Count >= 4)
		{
			list3.Add(HangoutKind.Battle);
		}
		if (list2.Count >= 3)
		{
			list3.Add(HangoutKind.Smoke);
		}
		if (list2.Count >= 3)
		{
			list3.Add(HangoutKind.Circle);
		}
		if (list2.Count >= 4 && !hangouts.Values.Any((List<Hangout> l) => l.Any((Hangout h) => h.Kind == HangoutKind.Party)))
		{
			list3.Add(HangoutKind.Party);
		}
		if (list2.Count >= 3 && gang != null && gang.Vehicles.Count > 0 && list.All((Hangout h) => h.Kind != HangoutKind.Market))
		{
			list3.Add(HangoutKind.Market);
		}
		if (list3.Count == 0)
		{
			return;
		}
		List<HangoutKind> list4 = list3.Where((HangoutKind k) => list.All((Hangout h) => h.Kind != k)).ToList();
		HangoutKind hangoutKind = ((list4.Count > 0) ? list4 : list3)[rnd.Next(((list4.Count > 0) ? list4 : list3).Count)];
		Hangout hangout = hangoutKind switch
		{
			HangoutKind.Market => MakeMarket(s, gang, list2, player, near: false),
			HangoutKind.Party => MakeParty(s, list2, player, near: false),
			HangoutKind.Car => MakeCarHangout(s, gang, list2, player),
			_ => MakeFootHangout(s, hangoutKind, list2, player),
		};
		if (hangout != null)
		{
			list.Add(hangout);
		}
	}

	private bool FootSpot(Session s, Ped player, out Vector3 spot, bool near = false)
	{
		spot = Vector3.Zero;
		for (int i = 0; i < 12; i++)
		{
			double num = rnd.NextDouble() * Math.PI * 2.0;
			float num2 = (near ? (15f + (float)rnd.NextDouble() * 20f) : (45f + (float)rnd.NextDouble() * 60f));
			Vector3 vector = player.Position + new Vector3((float)Math.Cos(num) * num2, (float)Math.Sin(num) * num2, 0f);
			OutputArgument outputArgument = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_SAFE_COORD_FOR_PED, vector.X, vector.Y, player.Position.Z + 2f, true, outputArgument, 16))
			{
				Vector3 result = outputArgument.GetResult<Vector3>();
				if ((InZones(s.Zones, result) || near) && !(Math.Abs(result.Z - player.Position.Z) > 25f) && (near || !Function.Call<bool>(Hash.IS_SPHERE_VISIBLE, result.X, result.Y, result.Z, 5f)))
				{
					spot = result;
					return true;
				}
			}
		}
		return false;
	}

	private static void Place(Member m, Vector3 at, Vector3 lookAt)
	{
		Function.Call(Hash.CLEAR_PED_TASKS_IMMEDIATELY, m.Ped);
		m.Ped.Position = at;
		m.Ped.Heading = (lookAt - at).ToHeading();
	}

	private Hangout MakeFootHangout(Session s, HangoutKind kind, List<Member> free, Ped player)
	{
		if (!FootSpot(s, player, out var spot))
		{
			return null;
		}
		int count = ((kind == HangoutKind.Battle) ? Math.Min(free.Count, 4 + rnd.Next(3)) : Math.Min(free.Count, 3 + rnd.Next(4)));
		Hangout hangout = new Hangout
		{
			Kind = kind,
			Center = spot
		};
		List<Member> list = free.Take(count).ToList();
		hangout.Crowd.AddRange(list);
		switch (kind)
		{
		case HangoutKind.Smoke:
		{
			hangout.TurnA = rnd.Next(2) == 0;
			for (int k = 0; k < list.Count; k++)
			{
				double num3 = Math.PI * 2.0 * (double)k / (double)list.Count;
				Vector3 at3 = spot + new Vector3((float)Math.Cos(num3) * 1.1f, (float)Math.Sin(num3) * 1.1f, 0f);
				Place(list[k], at3, spot);
				Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, list[k].Ped, hangout.TurnA ? "WORLD_HUMAN_SMOKING_POT" : "WORLD_HUMAN_SMOKING", 0, true);
			}
			return hangout;
		}
		case HangoutKind.Circle:
		{
			for (int j = 0; j < list.Count; j++)
			{
				double num2 = Math.PI * 2.0 * (double)j / (double)list.Count;
				Vector3 at2 = spot + new Vector3((float)Math.Cos(num2) * 1.5f, (float)Math.Sin(num2) * 1.5f, 0f);
				Place(list[j], at2, spot);
				Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, list[j].Ped, CrowdScenarios[rnd.Next(CrowdScenarios.Length)], 0, true);
			}
			return hangout;
		}
		default:
		{
			hangout.A = list[0];
			hangout.B = list[1];
			Place(hangout.A, spot + new Vector3(-1.2f, 0f, 0f), spot + new Vector3(1.2f, 0f, 0f));
			Place(hangout.B, spot + new Vector3(1.2f, 0f, 0f), spot + new Vector3(-1.2f, 0f, 0f));
			for (int i = 2; i < list.Count; i++)
			{
				double num = Math.PI * 2.0 * (double)(i - 2) / (double)Math.Max(1, list.Count - 2) + 0.4;
				Vector3 at = spot + new Vector3((float)Math.Cos(num) * 4f, (float)Math.Sin(num) * 4f, 0f);
				Place(list[i], at, spot);
				Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, list[i].Ped, CheerScenarios[rnd.Next(CheerScenarios.Length)], 0, true);
			}
			hangout.TurnA = true;
			hangout.NextBeat = GSSI.Ui.Ui.Time + 6f;
			return hangout;
		}
		}
	}

	private Hangout MakeCarHangout(Session s, Gang gang, List<Member> free, Ped player)
	{
		Vehicle vehicle = CurbCar(s, gang, player, near: false);
		if (vehicle == null)
		{
			return null;
		}
		Function.Call(Hash.SET_VEHICLE_ENGINE_ON, vehicle, true, true, false);
		for (int i = 0; i < 4; i++)
		{
			Function.Call(Hash.SET_VEHICLE_DOOR_OPEN, vehicle, i, false, false);
		}
		Hangout hangout = new Hangout
		{
			Kind = HangoutKind.Car,
			Car = vehicle,
			Station = Stations[rnd.Next(Stations.Length)],
			Center = vehicle.Position
		};
		int num = Math.Min(free.Count - 1, 3 + rnd.Next(3));
		hangout.Dj = free[num];
		Function.Call(Hash.CLEAR_PED_TASKS_IMMEDIATELY, hangout.Dj.Ped);
		Function.Call(Hash.SET_PED_INTO_VEHICLE, hangout.Dj.Ped, vehicle, -1);
		Radio(hangout);
		Vector3 vector = vehicle.Position + vehicle.RightVector * 3.2f;
		for (int j = 0; j < num; j++)
		{
			Member member = free[j];
			double num2 = Math.PI * (0.15 + 0.7 * (double)j / (double)Math.Max(1, num - 1));
			Vector3 at = vector + vehicle.ForwardVector * (float)Math.Cos(num2) * 2.6f + vehicle.RightVector * (float)Math.Sin(num2) * 1.6f;
			Place(member, at, vector);
			hangout.Crowd.Add(member);
		}
		hangout.Rapper = hangout.Crowd[0];
		for (int k = 1; k < hangout.Crowd.Count; k++)
		{
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, hangout.Crowd[k].Ped, CrowdScenarios[(k - 1) % CrowdScenarios.Length], 0, true);
		}
		return hangout;
	}

	private Vehicle CurbCar(Session s, Gang gang, Ped player, bool near)
	{

		if (GssiSceneCars(s) >= GssiMaxSceneCars)
		{
			return null;
		}
		Vector3 vector = Vector3.Zero;
		float num = 0f;
		for (int i = 0; i < 12; i++)
		{
			if (!(vector == Vector3.Zero))
			{
				break;
			}
			double num2 = rnd.NextDouble() * Math.PI * 2.0;
			float num3 = (near ? (18f + (float)rnd.NextDouble() * 20f) : (45f + (float)rnd.NextDouble() * 60f));
			Vector3 vector2 = player.Position + new Vector3((float)Math.Cos(num2) * num3, (float)Math.Sin(num2) * num3, 0f);
			OutputArgument outputArgument = new OutputArgument();
			OutputArgument outputArgument2 = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, vector2.X, vector2.Y, vector2.Z, outputArgument, outputArgument2, 1, 3f, 0f))
			{
				Vector3 result = outputArgument.GetResult<Vector3>();
				if (near || (InZones(s.Zones, result) && !Function.Call<bool>(Hash.IS_SPHERE_VISIBLE, result.X, result.Y, result.Z, 4f)))
				{
					num = outputArgument2.GetResult<float>();
					Vector3 vector3 = new Vector3((float)Math.Cos((double)num * Math.PI / 180.0), (float)Math.Sin((double)num * Math.PI / 180.0), 0f);
					vector = result + vector3 * 4.5f;
				}
			}
		}
		if (vector == Vector3.Zero)
		{
			return null;
		}
		Model m = ModelCatalog.ToModel(gang.Vehicles[rnd.Next(gang.Vehicles.Count)]);
		if (!Spawn.Known(m) || !Spawn.Load(m))
		{
			return null;
		}
		Vehicle vehicle = Spawn.Vehicle(m, vector, num);
		m.MarkAsNoLongerNeeded();
		if (vehicle == null || !vehicle.Exists())
		{
			return null;
		}
		vehicle.IsPersistent = true;
		Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, vehicle, 5f);
		Function.Call(Hash.SET_VEHICLE_CUSTOM_PRIMARY_COLOUR, vehicle, gang.R, gang.G, gang.B);
		GssiLife.Reputation.PaintCar(vehicle, gang.Id);
		s.Vehicles.Add(vehicle);
		return vehicle;
	}

	private Prop PlaceProp(Hangout h, string model, Vector3 at, float heading)
	{
		Model m = new Model(model);
		if (!Spawn.Known(m) || !Spawn.Load(m))
		{
			return null;
		}
		Prop prop = Spawn.Prop(m, at, dynamic: false, placeOnGround: true);
		m.MarkAsNoLongerNeeded();
		if (prop == null || !prop.Exists())
		{
			return null;
		}
		prop.Heading = heading;
		prop.IsPersistent = true;
		Function.Call(Hash.FREEZE_ENTITY_POSITION, prop, true);
		h.Props.Add(prop);
		return prop;
	}

	private Hangout MakeParty(Session s, List<Member> free, Ped player, bool near)
	{
		if (!FootSpot(s, player, out var spot, near))
		{
			return null;
		}
		Hangout hangout = new Hangout
		{
			Kind = HangoutKind.Party,
			Center = spot,
			Station = Stations[rnd.Next(Stations.Length)]
		};
		float num = (float)rnd.NextDouble() * 360f;
		Prop prop = PlaceProp(hangout, "prop_bbq_5", spot, num);
		Vector3 vector = new Vector3((float)(0.0 - Math.Sin((double)num * Math.PI / 180.0)), (float)Math.Cos((double)num * Math.PI / 180.0), 0f);
		Vector3 vector2 = new Vector3(vector.Y, 0f - vector.X, 0f);
		Prop prop2 = PlaceProp(hangout, "prop_boombox_01", spot + vector * 3.2f + vector2 * 1.4f, num + 180f);
		PlaceProp(hangout, "prop_coolbox_01", spot - vector * 2.4f - vector2 * 1.6f, num);
		if (prop2 != null)
		{
			Function.Call(Hash.LINK_STATIC_EMITTER_TO_ENTITY, "SE_Script_Placed_Prop_Emitter_Boombox", prop2);
			Function.Call(Hash.SET_EMITTER_RADIO_STATION, "SE_Script_Placed_Prop_Emitter_Boombox", hangout.Station);
			Function.Call(Hash.SET_STATIC_EMITTER_ENABLED, "SE_Script_Placed_Prop_Emitter_Boombox", true);
			hangout.Music = true;
		}
		int count = Math.Min(free.Count, 4 + rnd.Next(4));
		List<Member> list = free.Take(count).ToList();
		hangout.Crowd.AddRange(list);
		Member member = list[0];
		Vector3 vector3 = spot - vector * 0.9f;
		Place(member, vector3, spot);
		if (prop != null)
		{
			Function.Call(Hash.TASK_START_SCENARIO_AT_POSITION, member.Ped, "PROP_HUMAN_BBQ", vector3.X, vector3.Y, vector3.Z, (spot - vector3).ToHeading(), 0, true, false);
		}
		else
		{
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, member.Ped, "WORLD_HUMAN_STAND_IMPATIENT", 0, true);
		}
		for (int i = 1; i < list.Count; i++)
		{
			double num2 = Math.PI * 2.0 * (double)i / (double)list.Count + 0.3;
			float num3 = 3f + (float)rnd.NextDouble() * 1.5f;
			Vector3 at = spot + new Vector3((float)Math.Cos(num2) * num3, (float)Math.Sin(num2) * num3, 0f);
			Place(list[i], at, spot);
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, list[i].Ped, CrowdScenarios[rnd.Next(CrowdScenarios.Length)], 0, true);
		}
		return hangout;
	}

	private Hangout MakeMarket(Session s, Gang gang, List<Member> free, Ped player, bool near)
	{
		Vehicle vehicle = CurbCar(s, gang, player, near);
		if (vehicle == null)
		{
			return null;
		}
		Function.Call(Hash.SET_VEHICLE_DOOR_OPEN, vehicle, 5, false, false);
		Hangout hangout = new Hangout
		{
			Kind = HangoutKind.Market,
			Car = vehicle,
			Center = vehicle.Position
		};
		float num = vehicle.Model.Dimensions.frontTopRight.Y - vehicle.Model.Dimensions.rearBottomLeft.Y;
		Vector3 vector = vehicle.Position - vehicle.ForwardVector * (num / 2f + 1f);
		int count = Math.Min(free.Count, 2 + rnd.Next(2));
		List<Member> list = free.Take(count).ToList();
		hangout.Crowd.AddRange(list);
		Member member = list[0];
		Place(member, vector, vector - vehicle.ForwardVector * 3f);
		Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, member.Ped, "WORLD_HUMAN_STAND_IMPATIENT", 0, true);
		for (int i = 1; i < list.Count; i++)
		{
			Vector3 vector2 = vector + vehicle.RightVector * ((i == 1) ? 2.2f : (-2.2f)) + vehicle.ForwardVector * 0.6f;
			Place(list[i], vector2, vector2 - vehicle.ForwardVector * 3f);
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, list[i].Ped, (i == 1) ? "WORLD_HUMAN_GUARD_STAND" : "WORLD_HUMAN_SMOKING", 0, true);
		}
		hangout.Rapper = member;
		hangout.Stall = new MarketStall
		{
			GangId = s.GangId,
			Seller = member.Ped
		};
		StockMarket(hangout.Stall);
		hangout.Blip = member.Ped.AddBlip();
		hangout.Blip.Sprite = BlipSprite.GunVan;
		hangout.Blip.Color = BlipColor.Yellow;
		hangout.Blip.Scale = 1f;
		hangout.Blip.IsShortRange = false;
		hangout.Blip.Name = Loc.T("mk.title");
		return hangout;
	}

	private void StockMarket(MarketStall st)
	{
		foreach (ItemDef item in (from d in ItemCatalog.All
			where d.Category != ItemCategory.Gang && d.Price > 0
			select d into _
			orderby rnd.Next()
			select _).Take(6))
		{
			st.Goods.Add(new MarketOffer
			{
				ItemId = item.Id,
				Price = Math.Max(5, item.Price * S.MarketPricePct / 100),
				Left = 1 + rnd.Next(3)
			});
		}
		foreach (WeaponHash item2 in (from w in CheapGuns
			where Function.Call<bool>(Hash.IS_WEAPON_VALID, w)
			select w into _
			orderby rnd.Next()
			select _).Take(2))
		{
			st.Goods.Add(new MarketOffer
			{
				Weapon = item2,
				Price = Math.Max(50, Traders.WeaponPrice(item2) * S.MarketPricePct / 300 / 50 * 50),
				Left = 1
			});
		}
	}

	private static void Radio(Hangout h)
	{
		Vehicle car = h.Car;
		Function.Call(Hash.SET_VEHICLE_ENGINE_ON, car, true, true, false);
		Function.Call(Hash.SET_VEHICLE_RADIO_ENABLED, car, true);
		Function.Call(Hash.SET_VEHICLE_RADIO_LOUD, car, true);
		Function.Call(Hash.SET_VEH_RADIO_STATION, car, h.Station);
	}

	private static void ShutCar(Hangout h)
	{
		if (!h.Shut)
		{
			h.Shut = true;
			if (!(h.Car == null) && h.Car.Exists())
			{
				Function.Call(Hash.SET_VEHICLE_DOORS_SHUT, h.Car, false);
				Function.Call(Hash.SET_VEHICLE_RADIO_LOUD, h.Car, false);
			}
		}
	}

	private static bool Fine(Member m)
	{
		if (m != null && !m.Dead && m.Ped.Exists() && !m.Ped.IsDead)
		{
			return !m.Provoker;
		}
		return false;
	}

	private bool PlayGesture(Ped p, string[] set)
	{
		Function.Call(Hash.REQUEST_ANIM_DICT, "gestures@m@standing@casual");
		if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, "gestures@m@standing@casual"))
		{
			return false;
		}
		Function.Call(Hash.TASK_PLAY_ANIM, p, "gestures@m@standing@casual", set[rnd.Next(set.Length)], 4f, -4f, -1, 0, 0f, false, false, false);
		return true;
	}

	private void TickHangout(Session s, Hangout h, Ped player)
	{
		if (!h.Seen && h.Center.DistanceTo(player.Position) < 14f)
		{
			h.Seen = true;
			if (h.Kind == HangoutKind.Battle)
			{
				Stats.Add("hang.battle", 1L);
			}
			Stats.Add("hang.any", 1L);
		}
		switch (h.Kind)
		{
		case HangoutKind.Car:
			TickCar(h, player);
			break;
		case HangoutKind.Smoke:
			TickSmoke(h, player);
			break;
		case HangoutKind.Battle:
			TickBattle(h, player);
			break;
		case HangoutKind.Circle:
			TickCircle(h, player);
			break;
		case HangoutKind.Party:
			TickParty(h, player);
			break;
		case HangoutKind.Market:
			TickMarket(h, player);
			break;
		}
	}

	private void TickCar(Hangout h, Ped player)
	{
		Vehicle car = h.Car;
		if ((car != null && car.Exists() && car.Driver != null && car.Driver.Handle == player.Handle) || car == null || !car.Exists() || car.IsDead)
		{
			ShutCar(h);
			return;
		}
		if (GSSI.Ui.Ui.Time >= h.NextRadio && h.Dj != null && h.Dj.Ped.Exists() && !h.Dj.Ped.IsDead && h.Dj.Ped.IsInVehicle(car))
		{
			h.NextRadio = GSSI.Ui.Ui.Time + 5f;
			Radio(h);
		}
		Member rapper = h.Rapper;
		if (Fine(rapper) && !(GSSI.Ui.Ui.Time < h.NextGesture) && PlayGesture(rapper.Ped, Gestures))
		{
			h.NextGesture = GSSI.Ui.Ui.Time + 1.8f + (float)rnd.NextDouble() * 1.4f;
			if (rnd.Next(3) == 0 && rapper.Ped.Position.DistanceTo(player.Position) < 40f)
			{
				rapper.Ped.PlayAmbientSpeech((rnd.Next(2) == 0) ? "GENERIC_CHEER" : "GENERIC_INSULT_MED");
			}
		}
	}

	private void TickSmoke(Hangout h, Ped player)
	{
		float time = GSSI.Ui.Ui.Time;
		if (time < h.NextGesture)
		{
			return;
		}
		h.NextGesture = time + 4f + (float)rnd.NextDouble() * 4f;
		string text = (h.TurnA ? "WORLD_HUMAN_SMOKING_POT" : "WORLD_HUMAN_SMOKING");
		foreach (Member item in h.Crowd.Where((Member m) => Fine(m) && !Function.Call<bool>(Hash.PED_HAS_USE_SCENARIO_TASK, m.Ped)))
		{
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, item.Ped, text, 0, true);
		}
		Member member = (from _ in h.Crowd.Where(Fine)
			orderby rnd.Next()
			select _).FirstOrDefault();
		if (member != null && member.Ped.Position.DistanceTo(player.Position) < 30f && rnd.Next(2) == 0)
		{
			member.Ped.PlayAmbientSpeech((h.TurnA && rnd.Next(2) == 0) ? "GENERIC_CHEER" : ((rnd.Next(2) == 0) ? "CHAT_STATE" : "CHAT_RESP"));
		}
	}

	private void TickBattle(Hangout h, Ped player)
	{
		if (!Fine(h.A) || !Fine(h.B))
		{
			return;
		}
		float time = GSSI.Ui.Ui.Time;
		Member member = (h.TurnA ? h.A : h.B);
		if (time >= h.NextBeat)
		{
			h.TurnA = !h.TurnA;
			h.NextBeat = time + 5f + (float)rnd.NextDouble() * 3f;
			Member member2 = (from m in h.Crowd
				where m != h.A && m != h.B && Fine(m)
				select m into _
				orderby rnd.Next()
				select _).FirstOrDefault();
			if (member2 != null && member2.Ped.Position.DistanceTo(player.Position) < 40f)
			{
				member2.Ped.PlayAmbientSpeech("GENERIC_CHEER");
			}
			Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, h.A.Ped, h.B.Ped, 1500);
			Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, h.B.Ped, h.A.Ped, 1500);
		}
		else if (!(time < h.NextGesture) && PlayGesture(member.Ped, Gestures))
		{
			h.NextGesture = time + 1.3f + (float)rnd.NextDouble();
			if (rnd.Next(2) == 0 && member.Ped.Position.DistanceTo(player.Position) < 40f)
			{
				member.Ped.PlayAmbientSpeech((rnd.Next(2) == 0) ? "GENERIC_INSULT_HIGH" : "GENERIC_INSULT_MED");
			}
		}
	}

	private void TickCircle(Hangout h, Ped player)
	{
		float time = GSSI.Ui.Ui.Time;
		if (time < h.NextGesture)
		{
			return;
		}
		h.NextGesture = time + 2.5f + (float)rnd.NextDouble() * 2.5f;
		Member talker = (from _ in h.Crowd.Where(Fine)
			orderby rnd.Next()
			select _).FirstOrDefault();
		if (talker == null)
		{
			return;
		}
		Function.Call(Hash.TASK_TURN_PED_TO_FACE_COORD, talker.Ped, h.Center.X, h.Center.Y, h.Center.Z, 800);
		PlayGesture(talker.Ped, TalkGestures);
		if (talker.Ped.Position.DistanceTo(player.Position) < 30f)
		{
			talker.Ped.PlayAmbientSpeech((rnd.Next(2) == 0) ? "CHAT_STATE" : "CHAT_RESP");
		}
		foreach (Member item in h.Crowd.Where((Member m) => m != talker && Fine(m) && !Function.Call<bool>(Hash.PED_HAS_USE_SCENARIO_TASK, m.Ped)))
		{
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, item.Ped, CrowdScenarios[rnd.Next(CrowdScenarios.Length)], 0, true);
		}
	}

	private void TickParty(Hangout h, Ped player)
	{
		float time = GSSI.Ui.Ui.Time;
		if (time < h.NextGesture)
		{
			return;
		}
		h.NextGesture = time + 4f + (float)rnd.NextDouble() * 4f;
		Member cook = h.Crowd.FirstOrDefault();
		List<Member> list = h.Crowd.Where((Member m) => m != cook && Fine(m)).ToList();
		if (list.Count == 0)
		{
			return;
		}
		Member member = list[rnd.Next(list.Count)];
		if (h.Dancing.Contains(member) || h.Dancing.Count >= Math.Max(1, list.Count / 2))
		{
			Member member2 = (h.Dancing.Contains(member) ? member : h.Dancing.First());
			h.Dancing.Remove(member2);
			if (Fine(member2))
			{
				Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, member2.Ped, CrowdScenarios[rnd.Next(CrowdScenarios.Length)], 0, true);
			}
		}
		else
		{
			var (text, text2) = Dances[rnd.Next(Dances.Length)];
			Function.Call(Hash.REQUEST_ANIM_DICT, text);
			if (Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, text))
			{
				Function.Call(Hash.CLEAR_PED_TASKS, member.Ped);
				Function.Call(Hash.TASK_PLAY_ANIM, member.Ped, text, text2, 4f, -4f, -1, 1, 0f, false, false, false);
				h.Dancing.Add(member);
			}
			else
			{
				h.NextGesture = time + 0.5f;
			}
		}
		if (rnd.Next(4) == 0 && member.Ped.Position.DistanceTo(player.Position) < 30f)
		{
			member.Ped.PlayAmbientSpeech((rnd.Next(2) == 0) ? "GENERIC_CHEER" : "CHAT_STATE");
		}
	}

	private void TickMarket(Hangout h, Ped player)
	{
		Member rapper = h.Rapper;
		Vehicle car = h.Car;
		if (!Fine(rapper) || car == null || !car.Exists() || car.IsDead)
		{
			h.Blip?.Delete();
			h.Blip = null;
		}
		else if (!player.IsInVehicle() && player.Position.DistanceTo(rapper.Ped.Position) < 2.4f)
		{
			MarketPrompt = true;
			Market = h.Stall;
			if (Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, 51))
			{
				Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, rapper.Ped, player, 2000);
				rapper.Ped.PlayAmbientSpeech("GENERIC_HI");
				this.MarketRequested?.Invoke();
			}
		}
	}

	private static void EndHangout(Hangout h)
	{
		ShutCar(h);
		foreach (Member item in h.Crowd)
		{
			if (item.Ped.Exists())
			{
				Function.Call(Hash.SET_PED_CAN_SWITCH_WEAPON, item.Ped, true);
			}
		}
		if (h.Music)
		{
			h.Music = false;
			Function.Call(Hash.SET_STATIC_EMITTER_ENABLED, "SE_Script_Placed_Prop_Emitter_Boombox", false);
		}
		foreach (Prop prop in h.Props)
		{
			if (prop.Exists())
			{
				if (prop.IsOnScreen)
				{
					Function.Call(Hash.FREEZE_ENTITY_POSITION, prop, false);
					prop.MarkAsNoLongerNeeded();
				}
				else
				{
					prop.Delete();
				}
			}
		}
		h.Props.Clear();
		h.Blip?.Delete();
		h.Blip = null;
	}

	private void DropHangout(Hangout h)
	{
		EndHangout(h);
		foreach (Member item in h.Crowd.Concat(new Member[1] { h.Dj }).Where(Fine))
		{
			Function.Call(Hash.CLEAR_PED_TASKS, item.Ped);
		}
		if (h.Car != null && h.Car.Exists())
		{
			h.Car.MarkAsNoLongerNeeded();
		}
	}

	private void LeaveHangout(Member m)
	{
		foreach (List<Hangout> value in hangouts.Values)
		{
			foreach (Hangout item in value)
			{
				item.Crowd.Remove(m);
				if (item.Rapper == m)
				{
					item.Rapper = null;
				}
				if (item.Dj == m)
				{
					item.Dj = null;
				}
				if (item.A == m)
				{
					item.A = null;
				}
				if (item.B == m)
				{
					item.B = null;
				}
			}
		}
		if (m.Ped.Exists())
		{
			Function.Call(Hash.SET_PED_CAN_SWITCH_WEAPON, m.Ped, true);
		}
	}

	private void ReleaseHangout(Session s)
	{
		hangoutTarget.Remove(s);
		nextHangoutTry.Remove(s);
		if (!hangouts.TryGetValue(s, out var value))
		{
			return;
		}
		hangouts.Remove(s);
		foreach (Hangout item in value)
		{
			EndHangout(item);
			if (item.Car != null && item.Car.Exists())
			{
				Function.Call(Hash.SET_VEHICLE_RADIO_ENABLED, item.Car, false);
				item.Car.MarkAsNoLongerNeeded();
			}
		}
	}

	public bool KeeperHere(Ped player)
	{
		if (keeper != null && keeper.Exists() && !keeper.IsDead && player != null)
		{
			return player.Position.DistanceTo(keeper.Position) < 6f;
		}
		return false;
	}

	private void UpdateKeeper(Session s, Ped player)
	{
		KeeperPrompt = false;
		if (s == null || !(s.GangId == S.MyGangId) || s.WarMode || s.Alert == Alert.Hostile || (s.Alive <= 0 && s.Total <= 0))
		{
			ReleaseKeeper();
			return;
		}
		if (keeperDistrict != s.District)
		{
			ReleaseKeeper();
			keeperDistrict = s.District;
			KeeperSpot = Vector3.Zero;
		}
		if (KeeperSpot == Vector3.Zero)
		{
			if (GSSI.Ui.Ui.Time < nextKeeperTry)
			{
				return;
			}
			nextKeeperTry = GSSI.Ui.Ui.Time + 2f;
			KeeperSpot = FindKeeperSpot(s, player);
			if (KeeperSpot == Vector3.Zero)
			{
				return;
			}
		}
		Gang gang = S.Find(s.GangId);
		if (keeperBlip == 0)
		{
			keeperBlip = BlipReg.Add(Function.Call<int>(Hash.ADD_BLIP_FOR_COORD, KeeperSpot.X, KeeperSpot.Y, KeeperSpot.Z));
			Function.Call(Hash.SET_BLIP_SPRITE, keeperBlip, 306);
			int num = gang?.Color ?? 16777215;
			Function.Call(Hash.SET_BLIP_COLOUR, keeperBlip, (num << 8) | 0xFF);
			Function.Call(Hash.SET_BLIP_SCALE, keeperBlip, 0.8f);
			Function.Call(Hash.SET_BLIP_AS_SHORT_RANGE, keeperBlip, true);
			new Blip(keeperBlip).Name = Loc.T("keep.blip");
		}
		if ((keeper == null || !keeper.Exists() || keeper.IsDead) && player.Position.DistanceTo(KeeperSpot) < 160f && GSSI.Ui.Ui.Time >= nextKeeperTry)
		{
			nextKeeperTry = GSSI.Ui.Ui.Time + 3f;
			if (keeper != null && keeper.Exists())
			{
				keeper.MarkAsNoLongerNeeded();
			}
			keeper = ((gang != null) ? SpawnGangPed(gang, KeeperSpot) : null);
			if (keeper != null)
			{
				keeper.Weapons.RemoveAll();
				keeper.IsInvincible = true;
				keeper.BlockPermanentEvents = true;
				keeper.CanRagdoll = false;
				Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, keeper, "WORLD_HUMAN_CLIPBOARD", 0, true);
			}
		}
		if (!(keeper == null) && keeper.Exists() && !keeper.IsDead && !player.IsInVehicle() && player.Position.DistanceTo(keeper.Position) < 2.4f)
		{
			KeeperPrompt = true;
			if (Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, 51))
			{
				Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, keeper, player, 2000);
				keeper.PlayAmbientSpeech("GENERIC_HI");
				this.KeeperRequested?.Invoke();
			}
		}
	}

	private Vector3 FindKeeperSpot(Session s, Ped player)
	{
		if (s.Zones == null || s.Zones.Count == 0)
		{
			return Vector3.Zero;
		}
		Zone zone = s.Zones.OrderByDescending((Zone q) => Math.Abs(q.Area)).First();
		Vector3 vector = FindGround(zone.Center, player.Position.Z);
		if (vector != Vector3.Zero)
		{
			return vector;
		}
		OutputArgument outputArgument = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE, zone.Center.X, zone.Center.Y, player.Position.Z, outputArgument, 0, 3f, 0f))
		{
			return Vector3.Zero;
		}
		if (!SafeCoord(outputArgument.GetResult<Vector3>(), onSidewalk: true, 16, out var result))
		{
			return Vector3.Zero;
		}
		return result;
	}

	private void ReleaseKeeper()
	{
		if (keeperBlip != 0)
		{
			new Blip(keeperBlip).Delete();
			keeperBlip = 0;
		}
		if (keeper != null && keeper.Exists())
		{
			if (keeper.IsOnScreen)
			{
				keeper.IsInvincible = false;
				keeper.MarkAsNoLongerNeeded();
			}
			else
			{
				keeper.Delete();
			}
		}
		keeper = null;
		keeperDistrict = 0;
		KeeperSpot = Vector3.Zero;
		KeeperPrompt = false;
	}

	private void UpdateLife(Session s, Ped player)
	{
		float time = GSSI.Ui.Ui.Time;
		if (time >= nextLifePrune)
		{
			nextLifePrune = time + 10f;
			foreach (Member item in life.Keys.Where((Member m) => m.Dead || !m.Ped.Exists()).ToList())
			{
				EndLife(item);
			}
		}
		if (s.Alert != 0 || s.WarMode)
		{
			foreach (Member member in s.Members)
			{
				if (life.ContainsKey(member))
				{
					EndLife(member, remove: false);
				}
			}
			return;
		}
		foreach (Member member2 in s.Members)
		{
			if (member2.Dead || !member2.Ped.Exists() || member2.Ped.IsDead || member2.Provoker || member2.FriendId != null || member2.Ped.IsInVehicle() || InHangout(member2) || InRaid(member2))
			{
				if (life.ContainsKey(member2))
				{
					EndLife(member2);
				}
				continue;
			}
			if (!life.TryGetValue(member2, out var value))
			{
				Dictionary<Member, Life> dictionary = life;
				Life obj = new Life
				{
					Until = time + (float)rnd.NextDouble() * 8f
				};
				value = obj;
				dictionary[member2] = obj;
			}
			if (value.Act == Act.ChatPartner && (value.Partner == null || !life.TryGetValue(value.Partner, out var value2) || value2.Act != Act.Chat || value2.Partner != member2))
			{
				value.Act = Act.None;
				value.Until = time;
			}
			TickLife(s, member2, value, player, time);
			if (time >= value.Until && value.Act != Act.ChatPartner)
			{
				Pick(s, member2, value, player, time);
			}
		}
	}

	private void Pick(Session s, Member m, Life l, Ped player, float now)
	{
		EndLife(m, remove: false);
		Life life2 = (this.life[m] = new Life());
		l = life2;
		int num = rnd.Next(100);
		bool flag = s.GangId != S.MyGangId && rnd.Next(100) < S.StreetCrimeChance;
		if ((!flag || num >= 60 || !StartDeal(m, l, now)) && (!flag || num < 60 || !StartMug(m, l, now)) && (num >= 15 || !StartChat(s, m, l, now)))
		{
			if (num < 22)
			{
				StartRap(m, l, now);
				return;
			}
			if (num < 50)
			{
				StartPatrol(s, m, l, now);
				return;
			}
			l.Act = Act.Scenario;
			l.Until = now + 25f + (float)rnd.NextDouble() * 35f;
			Function.Call(Hash.CLEAR_PED_TASKS, m.Ped);
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, m.Ped, LifeScenarios[rnd.Next(LifeScenarios.Length)], 0, true);
		}
	}

	private void StartPatrol(Session s, Member m, Life l, float now)
	{
		l.Act = Act.Patrol;
		l.Until = now + 35f + (float)rnd.NextDouble() * 40f;
		float totalArea = s.Zones.Sum((Zone z) => z.Area);
		Vector2 vector = RandomPoint(s.Zones, totalArea);
		Vector2 vector2 = new Vector2(m.Ped.Position.X, m.Ped.Position.Y);
		if (vector.DistanceTo(vector2) > 70f)
		{
			vector = vector2 + Vector2.Normalize(vector - vector2) * 70f;
		}
		Vector3 vector3 = FindGround(vector, m.Ped.Position.Z);
		if (vector3 == Vector3.Zero)
		{
			Function.Call(Hash.TASK_WANDER_IN_AREA, m.Ped, m.Ped.Position.X, m.Ped.Position.Y, m.Ped.Position.Z, 30f, 3f, 6f);
			return;
		}
		Function.Call(Hash.CLEAR_PED_TASKS, m.Ped);
		Function.Call(Hash.TASK_GO_TO_COORD_ANY_MEANS, m.Ped, vector3.X, vector3.Y, vector3.Z, 1f, 0, false, 786603, 0f);
	}

	private bool StartChat(Session s, Member m, Life l, float now)
	{
		Life value;
		Member member = (from o in s.Members
			where o != m && !o.Dead && o.Ped.Exists() && !o.Ped.IsInVehicle() && !o.Provoker && o.FriendId == null && !InHangout(o) && o.Ped.Position.DistanceTo(m.Ped.Position) < 18f && (!life.TryGetValue(o, out value) || value.Act == Act.Scenario || value.Act == Act.Patrol || value.Act == Act.None)
			orderby o.Ped.Position.DistanceTo(m.Ped.Position)
			select o).FirstOrDefault();
		if (member == null)
		{
			return false;
		}
		EndLife(member, remove: false);
		life[member] = new Life
		{
			Act = Act.ChatPartner,
			Partner = m
		};
		l.Act = Act.Chat;
		l.Partner = member;
		l.Step = 0;
		l.Until = now + 25f + (float)rnd.NextDouble() * 20f;
		Function.Call(Hash.CLEAR_PED_TASKS, m.Ped);
		Function.Call(Hash.CLEAR_PED_TASKS, member.Ped);
		Function.Call(Hash.TASK_GO_TO_ENTITY, m.Ped, member.Ped, -1, 1.3f, 1f, 0f, 0);
		Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, member.Ped, m.Ped, -1);
		return true;
	}

	private void StartRap(Member m, Life l, float now)
	{
		l.Act = Act.Rap;
		l.Until = now + 15f + (float)rnd.NextDouble() * 10f;
		Function.Call(Hash.CLEAR_PED_TASKS, m.Ped);
	}

	private Ped Passerby(Member m)
	{
		return (from p in World.GetNearbyPeds(m.Ped.Position, 30f)
			where p.Exists() && !p.IsDead && p.IsHuman && !p.IsInVehicle() && !Function.Call<bool>(Hash.IS_PED_A_PLAYER, p) && !Function.Call<bool>(Hash.IS_ENTITY_A_MISSION_ENTITY, p) && !IsMemberPed(p)
			orderby p.Position.DistanceTo(m.Ped.Position)
			select p).FirstOrDefault();
	}

	private bool IsMemberPed(Ped p)
	{
		if (!sessions.Values.Any((Session s) => s.Members.Any((Member x) => x.Ped.Handle == p.Handle)))
		{
			return companions.Any((Member c) => c.Ped.Handle == p.Handle);
		}
		return true;
	}

	private bool StartDeal(Member m, Life l, float now)
	{
		Ped ped = Passerby(m);
		if (ped == null)
		{
			return false;
		}
		l.Act = Act.Deal;
		l.Target = ped;
		l.Step = 0;
		l.StepAt = now;
		l.Until = now + 35f;
		ped.IsPersistent = true;
		Function.Call(Hash.CLEAR_PED_TASKS, m.Ped);
		Function.Call(Hash.TASK_GO_TO_ENTITY, m.Ped, ped, -1, 1.2f, 1.2f, 0f, 0);
		Function.Call(Hash.TASK_STAND_STILL, ped, 8000);
		return true;
	}

	private bool StartMug(Member m, Life l, float now)
	{
		Ped ped = Passerby(m);
		if (ped == null)
		{
			return false;
		}
		l.Act = Act.Mug;
		l.Target = ped;
		l.Step = 0;
		l.StepAt = now;
		l.Until = now + 30f;
		ped.IsPersistent = true;
		Function.Call(Hash.SET_CURRENT_PED_WEAPON, m.Ped, 2725352035u, true);
		Function.Call(Hash.CLEAR_PED_TASKS, m.Ped);
		Function.Call(Hash.TASK_GO_TO_ENTITY, m.Ped, ped, -1, 1.2f, 2f, 0f, 0);
		return true;
	}

	private void TickLife(Session s, Member m, Life l, Ped player, float now)
	{
		switch (l.Act)
		{
		case Act.Chat:
		{
			Member partner = l.Partner;
			if (partner == null || partner.Dead || !partner.Ped.Exists() || partner.Ped.IsDead)
			{
				l.Until = now;
			}
			else if (l.Step == 0)
			{
				if (!(m.Ped.Position.DistanceTo(partner.Ped.Position) > 1.9f) || !(now - l.StepAt < 15f))
				{
					l.Step = 1;
					Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, m.Ped, partner.Ped, -1);
					Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, partner.Ped, m.Ped, -1);
					l.NextBeat = now + 1f;
				}
			}
			else if (!(now < l.NextBeat))
			{
				l.NextBeat = now + 2.5f + (float)rnd.NextDouble() * 2f;
				Member member = ((rnd.Next(2) == 0) ? m : partner);
				PlayGesture(member.Ped, TalkGestures);
				if (member.Ped.Position.DistanceTo(player.Position) < 25f)
				{
					member.Ped.PlayAmbientSpeech((rnd.Next(2) == 0) ? "CHAT_STATE" : "CHAT_RESP");
				}
			}
			break;
		}
		case Act.Rap:
			if (!(now < l.NextBeat))
			{
				l.NextBeat = now + 1.6f + (float)rnd.NextDouble() * 1.2f;
				PlayGesture(m.Ped, Gestures);
				if (rnd.Next(3) == 0 && m.Ped.Position.DistanceTo(player.Position) < 30f)
				{
					m.Ped.PlayAmbientSpeech((rnd.Next(2) == 0) ? "GENERIC_CHEER" : "GENERIC_INSULT_MED");
				}
			}
			break;
		case Act.Deal:
		{
			Ped target2 = l.Target;
			if (target2 == null || !target2.Exists() || target2.IsDead)
			{
				l.Until = now;
			}
			else if (l.Step == 0)
			{
				if (m.Ped.Position.DistanceTo(target2.Position) > 1.6f)
				{
					if (now - l.StepAt > 15f)
					{
						l.Until = now;
					}
				}
				else
				{
					l.Step = 1;
					l.StepAt = now;
					Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, target2, m.Ped, 1500);
					Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, m.Ped, target2, 1500);
				}
			}
			else if (l.Step == 1 && now - l.StepAt > 1.2f)
			{
				Function.Call(Hash.REQUEST_ANIM_DICT, "mp_common");
				if (Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, "mp_common"))
				{
					Function.Call(Hash.TASK_PLAY_ANIM, m.Ped, "mp_common", "givetake1_a", 8f, -8f, 2000, 0, 0f, false, false, false);
					Function.Call(Hash.TASK_PLAY_ANIM, target2, "mp_common", "givetake1_b", 8f, -8f, 2000, 0, 0f, false, false, false);
					l.Step = 2;
					l.StepAt = now;
				}
			}
			else if (l.Step == 2 && now - l.StepAt > 2.5f)
			{
				Function.Call(Hash.TASK_WANDER_STANDARD, target2, 10f, 10);
				target2.MarkAsNoLongerNeeded();
				l.Target = null;
				Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, m.Ped, "WORLD_HUMAN_DRUG_DEALER", 0, true);
				l.Act = Act.Scenario;
				l.Until = now + 15f + (float)rnd.NextDouble() * 15f;
			}
			break;
		}
		case Act.Mug:
		{
			Ped target = l.Target;
			if (target == null || !target.Exists() || target.IsDead)
			{
				l.Until = now;
			}
			else if (l.Step == 0)
			{
				if (m.Ped.Position.DistanceTo(target.Position) > 1.7f)
				{
					if (now - l.StepAt > 15f)
					{
						l.Until = now;
					}
					break;
				}
				l.Step = 1;
				l.StepAt = now;
				Function.Call(Hash.CLEAR_PED_TASKS, target);
				Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, m.Ped, target, 1000);
				Function.Call(Hash.TASK_HANDS_UP, target, 4500, m.Ped, -1, false);
				PlayGesture(m.Ped, new string[3] { "gesture_bring_it_on", "gesture_you_soft", "gesture_point" });
				if (m.Ped.Position.DistanceTo(player.Position) < 30f)
				{
					m.Ped.PlayAmbientSpeech("GENERIC_INSULT_HIGH");
				}
			}
			else if (l.Step == 1 && now - l.StepAt > 4.5f)
			{
				if (rnd.Next(3) == 0)
				{
					Function.Call(Hash.TASK_PLAY_ANIM, m.Ped, "gestures@m@standing@casual", "gesture_hand_down", 4f, -4f, 1200, 0, 0f, false, false, false);
				}
				Function.Call(Hash.TASK_SMART_FLEE_PED, target, m.Ped, 100f, -1, false, false);
				if (target.Position.DistanceTo(player.Position) < 30f)
				{
					target.PlayAmbientSpeech("GENERIC_FRIGHTENED_HIGH");
				}
				target.MarkAsNoLongerNeeded();
				l.Target = null;
				l.Act = Act.Scenario;
				l.Until = now + 4f;
				Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, m.Ped, "WORLD_HUMAN_SMOKING", 0, true);
			}
			break;
		}
		case Act.ChatPartner:
			break;
		}
	}

	private void EndLife(Member m, bool remove = true)
	{
		if (!life.TryGetValue(m, out var value))
		{
			return;
		}
		if (value.Target != null && value.Target.Exists())
		{
			value.Target.MarkAsNoLongerNeeded();
		}
		if (value.Partner != null && life.TryGetValue(value.Partner, out var value2) && value2.Partner == m)
		{
			if (value2.Act == Act.ChatPartner)
			{
				life[value.Partner] = new Life
				{
					Until = GSSI.Ui.Ui.Time
				};
			}
			else if (value2.Act == Act.Chat)
			{
				value2.Until = 0f;
			}
		}
		if (remove)
		{
			life.Remove(m);
			return;
		}
		life[m] = new Life
		{
			Until = GSSI.Ui.Ui.Time + 1f
		};
	}

	private void UpdateNeutral(float dt, Ped player, Zone zone)
	{

		if (StateTerritory.Enabled)
		{
			if (neutral != null)
			{
				CancelNeutral();
			}
			return;
		}
		bool flag = zone != null && zone.Gang == "" && !string.IsNullOrEmpty(S.MyGangId) && S.Find(S.MyGangId) != null && !gw.Feds.IsFed(zone.District);
		if (neutral != null && (!flag || zone.District != neutral.District))
		{
			if (neutral.Invasion != null && !neutral.Invasion.Wiped)
			{
				if (neutral.LeftAt < 0f)
				{
					neutral.LeftAt = GSSI.Ui.Ui.Time;
				}
				if (GSSI.Ui.Ui.Time - neutral.LeftAt > S.ReturnSeconds)
				{
					LoseNeutral();
				}
				return;
			}
			CancelNeutral();
		}
		if (!flag)
		{
			return;
		}
		if (neutral == null)
		{
			neutral = new NeutralCapture
			{
				District = zone.District
			};
			if (rnd.NextDouble() < (double)S.InvasionChance)
			{
				neutral.InvasionAt = 10f + (float)rnd.NextDouble() * Math.Max(1f, S.NeutralCaptureSeconds - 30f);
			}
		}
		neutral.LeftAt = -1f;
		neutral.CompanionsNear = CompanionsNear(player);
		neutral.CanAfford = gw.Map.TotalResources(S.MyGangId, S) >= S.NeutralCost;
		if (neutral.CompanionsNear >= S.NeutralMinCompanions && neutral.CanAfford)
		{
			neutral.Progress = Math.Min(S.NeutralCaptureSeconds, neutral.Progress + dt);
		}
		if (neutral.InvasionAt >= 0f && neutral.Invasion == null && neutral.Progress >= neutral.InvasionAt)
		{
			StartInvasion();
		}
		if (neutral.Progress >= S.NeutralCaptureSeconds && (neutral.Invasion == null || neutral.Invasion.Wiped) && neutral.CanAfford)
		{
			WinNeutral();
		}
	}

	private void StartInvasion()
	{
		List<Gang> list = S.Gangs.Where((Gang g) => g.Id != S.MyGangId && !g.Eliminated && gw.Map.CountFor(g.Id, S) > 0).ToList();
		if (list.Count == 0)
		{
			neutral.InvasionAt = -1f;
			return;
		}
		Gang gang = list[rnd.Next(list.Count)];
		int count = rnd.Next(Math.Min(S.InvasionMin, S.InvasionMax), Math.Max(S.InvasionMin, S.InvasionMax) + 1);
		neutral.Invasion = StartSquad(gang.Id, gw.Map.DistrictZones(neutral.District), count, hostileToPlayer: true, S.MyGangId);
		Toast.Show(Loc.T("gw.invasion"), gang.Name, Col.Rgb(gang.Color), Loc.T("gw.invasion.note"));
	}

	private void WinNeutral()
	{
		Gang gang = S.Find(S.MyGangId);
		int district = neutral.District;
		EndSquad(neutral.Invasion);
		neutral = null;
		gw.Map.SpendResources(gang.Id, S.NeutralCost, S);
		gw.Map.SetDistrictOwner(district, gang.Id);
		gw.Map.AdjustResources(district, S.NeutralCost - gw.Map.Resources(district));
		gw.OnTerritoryChanged();
		Toast.Show(Loc.T("gw.captured"), gang.Name, Col.Rgb(gang.Color), string.Format("-{0} {1}", S.NeutralCost, Loc.T("eco.res")));
		Gfx.Sound("Mission_Pass_Notify", "DLC_HEISTS_GENERAL_FRONTEND_SOUNDS");
		Log.Write($"Neutral district {district} taken by {gang.Id}.");
	}

	private void LoseNeutral()
	{
		Gang gang = S.Find(neutral.Invasion.GangId);
		int district = neutral.District;
		EndSquad(neutral.Invasion);
		neutral = null;
		if (gang != null)
		{
			gw.Map.SetDistrictOwner(district, gang.Id);
			gw.OnTerritoryChanged();
			Toast.Show(Loc.T("gw.lostneutral"), gang.Name, Col.Rgb(gang.Color));
			Log.Write($"Neutral district {district} lost to invaders {gang.Id}.");
		}
	}

	private void CancelNeutral()
	{
		EndSquad(neutral?.Invasion);
		neutral = null;
	}

	private void OnPlayerDied()
	{
		if (neutral?.Invasion != null && !neutral.Invasion.Wiped)
		{
			LoseNeutral();
		}
		else
		{
			CancelNeutral();
		}
	}

	private bool InRaid(Member m)
	{
		if (raid != null)
		{
			return raid.Arrests.Any((Arrest a) => a.M == m && a.Stage != ArrestStage.Free);
		}
		return false;
	}

	private bool RaidOn(Session s)
	{
		if (raid != null)
		{
			return raid.S == s;
		}
		return false;
	}

	private void UpdateRaid(Session s, Ped player)
	{
		float time = GSSI.Ui.Ui.Time;
		if (raid != null || time < nextRaidRoll || time < raidCooldownUntil)
		{
			return;
		}
		nextRaidRoll = time + 60f;
		if (S.PoliceRaidChance > 0 && s.Alert == Alert.Calm && !s.WarMode && !Busy())
		{
			double num = 1.0 - Math.Pow(1.0 - (double)Math.Min(99, S.PoliceRaidChance) / 100.0, 0.1);
			if (rnd.NextDouble() < num)
			{
				StartRaid(s, player, debug: false);
			}
		}
	}

	private bool Busy()
	{
		if (Function.Call<int>(Hash.GET_PLAYER_WANTED_LEVEL, Game.Player) <= 0 && !gw.Feds.ForceWanted && !gw.Missions.Active.HasValue && !gw.Hitmen.Active)
		{
			return gw.Possession.Active;
		}
		return true;
	}

	public bool StartRaid(Session s, Ped player, bool debug)
	{
		if (this.raid != null || s == null || s.Alert != 0 || s.WarMode)
		{
			return false;
		}
		List<Member> list = s.Members.Where((Member m) => !m.Dead && m.Ped.Exists() && !m.Ped.IsDead && !m.Ped.IsInVehicle() && m.FriendId == null && !m.Provoker).ToList();
		if (list.Count < 2)
		{
			return false;
		}
		Member anchor = list.OrderBy((Member m) => Math.Abs(m.Ped.Position.DistanceTo(player.Position) - 40f)).First();
		List<Member> list2 = list.OrderBy((Member m) => m.Ped.Position.DistanceTo(anchor.Ped.Position)).Take(Math.Min(list.Count, 2 + rnd.Next(3))).ToList();
		Raid raid = new Raid
		{
			S = s,
			Target = anchor.Ped.Position,
			StartedAt = GSSI.Ui.Ui.Time,
			StageAt = GSSI.Ui.Ui.Time
		};
		bool num = Function.Call<int>(Hash.GET_HASH_OF_MAP_AREA_AT_COORDS, raid.Target.X, raid.Target.Y, raid.Target.Z) == Game.GenerateHash("countryside");
		string[] array = (num ? SheriffCars : CopCars);
		string name = (num ? "s_m_y_sheriff_01" : "s_m_y_cop_01");
		for (int i = 0; i < 2; i++)
		{
			if (!RoadSpot(raid.Target, debug ? 50f : 110f, debug ? 40f : 60f, !debug, out var pos, out var heading))
			{
				continue;
			}
			Model m2 = new Model(array[rnd.Next(array.Length)]);
			Model m3 = new Model(name);
			if (!Spawn.Load(m2, 1500) || !Spawn.Load(m3, 1500))
			{
				continue;
			}
			Vehicle vehicle = Spawn.Vehicle(m2, pos, heading);
			if (vehicle == null || !vehicle.Exists())
			{
				continue;
			}
			vehicle.IsPersistent = true;
			Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, vehicle, 5f);
			Function.Call(Hash.SET_VEHICLE_SIREN, vehicle, true);
			raid.Cars.Add(vehicle);
			for (int j = -1; j <= 0; j++)
			{
				Ped ped = Function.Call<Ped>(Hash.CREATE_PED_INSIDE_VEHICLE, vehicle, 6, m3.Hash, j, false, true);
				if (!(ped == null) && ped.Exists())
				{
					ped.IsPersistent = true;
					ped.Weapons.Give(WeaponHash.Pistol, 200, equipNow: true, isAmmoLoaded: true);
					Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, ped, true);
					raid.Cops.Add(ped);
				}
			}
			m2.MarkAsNoLongerNeeded();
			m3.MarkAsNoLongerNeeded();
			Ped driver = vehicle.Driver;
			if (driver != null && driver.Exists())
			{
				Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE, driver, vehicle, raid.Target.X, raid.Target.Y, raid.Target.Z, 22f, 786468, 14f);
			}
		}
		if (raid.Cars.Count == 0 || raid.Cops.Count < 2)
		{
			foreach (Ped cop in raid.Cops)
			{
				if (cop.Exists())
				{
					cop.Delete();
				}
			}
			foreach (Vehicle car in raid.Cars)
			{
				if (car.Exists())
				{
					car.Delete();
				}
			}
			return false;
		}
		int num2 = 0;
		foreach (Member item in list2)
		{
			if (num2 >= raid.Cars.Count * 2)
			{
				break;
			}
			raid.Arrests.Add(new Arrest
			{
				M = item,
				Car = raid.Cars[num2 % raid.Cars.Count],
				Seat = 1 + num2 / raid.Cars.Count,
				Stage = ArrestStage.Approach
			});
			num2++;
		}
		this.raid = raid;
		foreach (Arrest arrest in raid.Arrests)
		{
			EndLife(arrest.M);
			LeaveHangout(arrest.M);
		}
		Gang gang = S.Find(s.GangId);
		Toast.Show(Loc.T("raid.start"), gang?.Name ?? "", new Col(70, 130, 255), Loc.T((s.GangId == S.MyGangId) ? "raid.start.mine" : "raid.start.them"));
		Log.Write($"Police raid in district {s.District} ({s.GangId}): {raid.Arrests.Count} to arrest.");
		return true;
	}

	private bool RoadSpot(Vector3 from, float min, float spread, bool hidden, out Vector3 pos, out float heading)
	{
		pos = Vector3.Zero;
		heading = 0f;
		for (int i = 0; i < 16; i++)
		{
			double num = rnd.NextDouble() * Math.PI * 2.0;
			float num2 = min + (float)rnd.NextDouble() * spread;
			Vector3 vector = from + new Vector3((float)Math.Cos(num) * num2, (float)Math.Sin(num) * num2, 0f);
			OutputArgument outputArgument = new OutputArgument();
			OutputArgument outputArgument2 = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, vector.X, vector.Y, vector.Z, outputArgument, outputArgument2, 1, 3f, 0f))
			{
				Vector3 result = outputArgument.GetResult<Vector3>();
				if ((!hidden || !Function.Call<bool>(Hash.IS_SPHERE_VISIBLE, result.X, result.Y, result.Z, 4f)) && World.GetNearbyVehicles(result, 4f).Length == 0)
				{
					pos = result + new Vector3(0f, 0f, 0.5f);
					heading = outputArgument2.GetResult<float>();
					return true;
				}
			}
		}
		return false;
	}

	private static bool Up(Ped p)
	{
		if (p != null && p.Exists())
		{
			return !p.IsDead;
		}
		return false;
	}

	private void TickRaid(Raid r, Ped player, float now)
	{
		Session s = r.S;
		if (!r.Seen && r.Cars.Any((Vehicle c) => c.Exists() && c.Position.DistanceTo(player.Position) < 40f))
		{
			r.Seen = true;
			Stats.Add("raid.seen", 1L);
		}
		if ((s.Alert != 0 || s.WarMode || now - r.StartedAt > 240f) && r.Stage != RaidStage.Leaving)
		{
			BeginLeaving(r, now);
			return;
		}
		foreach (Arrest arrest in r.Arrests)
		{
			CheckRescue(r, arrest);
		}
		switch (r.Stage)
		{
		case RaidStage.Arriving:
			if (!r.Cars.Any((Vehicle c) => c.Exists() && c.Position.DistanceTo(r.Target) < 22f) && now - r.StageAt < 50f)
			{
				break;
			}
			r.Stage = RaidStage.Arresting;
			r.StageAt = now;
			foreach (Vehicle c2 in r.Cars)
			{
				if (!c2.Exists())
				{
					continue;
				}
				foreach (Ped item in r.Cops.Where((Ped x) => Up(x) && x.IsInVehicle(c2)))
				{
					Function.Call(Hash.TASK_LEAVE_VEHICLE, item, c2, 256);
				}
			}
			foreach (Arrest arrest2 in r.Arrests)
			{
				if (!Fine(arrest2.M))
				{
					arrest2.Stage = ArrestStage.Free;
					continue;
				}
				arrest2.At = now;
				if (rnd.Next(100) < S.RaidResistChance)
				{
					arrest2.Stage = ArrestStage.Resist;
				}
				else
				{
					Surrender(arrest2);
				}
			}
			if (!r.Arrests.Any((Arrest a) => a.Stage == ArrestStage.Resist))
			{
				break;
			}
			{
				foreach (Arrest item2 in r.Arrests.Where((Arrest a) => a.Stage == ArrestStage.Resist))
				{
					StartResist(r, item2, player);
				}
				break;
			}
		case RaidStage.Arresting:
			TickArrests(r, player, now);
			break;
		case RaidStage.Leaving:
			TickLeaving(r, player, now);
			break;
		}
	}

	private static void Surrender(Arrest a)
	{
		Ped ped = a.M.Ped;
		Function.Call(Hash.CLEAR_PED_TASKS, ped);
		Function.Call(Hash.SET_CURRENT_PED_WEAPON, ped, 2725352035u, true);
		Function.Call(Hash.SET_PED_CAN_SWITCH_WEAPON, ped, false);
		Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, ped, true);
		Function.Call(Hash.TASK_HANDS_UP, ped, -1, 0, -1, false);
		a.Stage = ArrestStage.HandsUp;
	}

	private void StartResist(Raid r, Arrest a, Ped player)
	{
		Ped p = a.M.Ped;
		Function.Call(Hash.SET_PED_CAN_SWITCH_WEAPON, p, true);
		Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, p, false);
		Ped ped = (from c in r.Cops.Where(Up)
			orderby c.Position.DistanceTo(p.Position)
			select c).FirstOrDefault();
		if (ped != null)
		{
			Function.Call(Hash.TASK_COMBAT_PED, p, ped, 0, 16);
		}
		if (p.Position.DistanceTo(player.Position) < 40f)
		{
			p.PlayAmbientSpeech("GENERIC_FUCK_YOU");
		}
	}

	private void TickArrests(Raid r, Ped player, float now)
	{
		List<Ped> list = r.Cops.Where(Up).ToList();
		if (list.Count == 0)
		{
			BeginLeaving(r, now);
			return;
		}
		List<Arrest> list2 = r.Arrests.Where((Arrest a) => a.Stage == ArrestStage.Resist && Fine(a.M)).ToList();
		foreach (Arrest item in r.Arrests.Where((Arrest a) => a.Stage == ArrestStage.Resist && !Fine(a.M)))
		{
			item.Stage = ArrestStage.Free;
		}
		if (list2.Count > 0)
		{
			if (!(now - r.StageAt > 2f))
			{
				return;
			}
			r.StageAt = now;
			foreach (Ped cop in list)
			{
				Arrest arrest = list2.OrderBy((Arrest a) => a.M.Ped.Position.DistanceTo(cop.Position)).First();
				if (!Function.Call<bool>(Hash.IS_PED_IN_COMBAT, cop, arrest.M.Ped))
				{
					Function.Call(Hash.TASK_COMBAT_PED, cop, arrest.M.Ped, 0, 16);
				}
			}
			{
				foreach (Arrest f in list2)
				{
					if (!Function.Call<bool>(Hash.IS_PED_IN_COMBAT, f.M.Ped, 0))
					{
						Ped ped = list.OrderBy((Ped x) => x.Position.DistanceTo(f.M.Ped.Position)).First();
						Function.Call(Hash.TASK_COMBAT_PED, f.M.Ped, ped, 0, 16);
					}
				}
				return;
			}
		}
		foreach (Arrest arrest2 in r.Arrests)
		{
			if (arrest2.Stage == ArrestStage.Free || arrest2.Stage == ArrestStage.InCar)
			{
				continue;
			}
			if (!Fine(arrest2.M) || arrest2.Car == null || !arrest2.Car.Exists() || arrest2.Car.IsDead)
			{
				Release(arrest2);
				continue;
			}
			Ped p = arrest2.M.Ped;
			if (arrest2.Stage == ArrestStage.HandsUp)
			{
				if (arrest2.Cop == null || !Up(arrest2.Cop))
				{
					arrest2.Cop = (from c in list
						orderby r.Arrests.Count((Arrest o) => o.Cop == c && o.Stage == ArrestStage.HandsUp), c.Position.DistanceTo(p.Position)
						select c).First();
					Function.Call(Hash.TASK_GOTO_ENTITY_AIMING, arrest2.Cop, p, 2f, 20f);
					arrest2.At = now;
				}
				if (arrest2.Cop.Position.DistanceTo(p.Position) < 2.6f || now - arrest2.At > 20f)
				{
					arrest2.Stage = ArrestStage.Boarding;
					arrest2.At = now;
					Function.Call(Hash.CLEAR_PED_TASKS, p);
					Function.Call(Hash.TASK_ENTER_VEHICLE, p, arrest2.Car, 30000, arrest2.Seat, 1f, 1, 0);
					Function.Call(Hash.TASK_FOLLOW_TO_OFFSET_OF_ENTITY, arrest2.Cop, p, 0f, -1.2f, 0f, 1f, -1, 1f, true);
				}
			}
			else if (arrest2.Stage == ArrestStage.Boarding)
			{
				if (p.IsInVehicle(arrest2.Car))
				{
					arrest2.Stage = ArrestStage.InCar;
				}
				else if (now - arrest2.At > 25f || (now - arrest2.At > 10f && !p.IsOnScreen))
				{
					Function.Call(Hash.SET_PED_INTO_VEHICLE, p, arrest2.Car, arrest2.Seat);
					arrest2.Stage = ArrestStage.InCar;
				}
				else if (now - arrest2.At > 3f && !Function.Call<bool>(Hash.GET_IS_TASK_ACTIVE, p, 160))
				{
					Function.Call(Hash.TASK_ENTER_VEHICLE, p, arrest2.Car, 30000, arrest2.Seat, 1f, 1, 0);
				}
			}
		}
		if (r.Arrests.All((Arrest a) => a.Stage == ArrestStage.InCar || a.Stage == ArrestStage.Free))
		{
			BeginLeaving(r, now);
		}
	}

	private static void Release(Arrest a)
	{
		a.Stage = ArrestStage.Free;
		if (a.M.Ped.Exists() && !a.M.Ped.IsDead)
		{
			Function.Call(Hash.SET_PED_CAN_SWITCH_WEAPON, a.M.Ped, true);
			Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, a.M.Ped, false);
			if (a.M.Ped.IsInVehicle())
			{
				Function.Call(Hash.TASK_LEAVE_VEHICLE, a.M.Ped, a.M.Ped.CurrentVehicle, 256);
			}
			else
			{
				Function.Call(Hash.CLEAR_PED_TASKS, a.M.Ped);
			}
		}
	}

	private void CheckRescue(Raid r, Arrest a)
	{
		if (a.Stage == ArrestStage.Free || a.Stage == ArrestStage.Resist || r.Stage == RaidStage.Arriving)
		{
			return;
		}
		bool num = a.Car == null || !a.Car.Exists() || a.Car.IsDead || !a.Car.IsDriveable;
		bool flag = !r.Cops.Any(Up);
		if (!num && !flag)
		{
			return;
		}
		if (a.Stage == ArrestStage.InCar || a.Stage == ArrestStage.Boarding)
		{
			r.Freed++;
			if (r.S.GangId == S.MyGangId)
			{
				Stats.Add("raid.rescue", 1L);
			}
		}
		Release(a);
	}

	private void BeginLeaving(Raid r, float now)
	{
		r.Stage = RaidStage.Leaving;
		r.StageAt = now;
		foreach (Arrest item in r.Arrests.Where((Arrest a) => a.Stage != ArrestStage.InCar))
		{
			Release(item);
		}
		foreach (Ped cop in r.Cops.Where(Up))
		{
			Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, cop, true);
			Vehicle vehicle = (from c in r.Cars
				where c.Exists() && !c.IsDead
				orderby c.Position.DistanceTo(cop.Position)
				select c).FirstOrDefault();
			if (vehicle == null)
			{
				Function.Call(Hash.TASK_WANDER_STANDARD, cop, 10f, 10);
				continue;
			}
			int num = ((vehicle.Driver == null || !vehicle.Driver.Exists() || vehicle.Driver == cop) ? (-1) : 0);
			if (!cop.IsInVehicle(vehicle))
			{
				Function.Call(Hash.TASK_ENTER_VEHICLE, cop, vehicle, 20000, num, 2f, 1, 0);
			}
		}
	}

	private void TickLeaving(Raid r, Ped player, float now)
	{
		foreach (Vehicle car in r.Cars.Where((Vehicle c) => c.Exists() && !c.IsDead))
		{
			Ped driver = car.Driver;
			if (driver != null && driver.Exists() && !driver.IsDead && r.Cops.Where(Up).All((Ped c) => c.IsInVehicle(car) || r.Cars.Any((Vehicle o) => o != car && c.IsInVehicle(o)) || c.Position.DistanceTo(car.Position) > 30f) && r.Driving.Add(car))
			{
				Function.Call(Hash.SET_VEHICLE_SIREN, car, false);
				Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, driver, car, 18f, 786603);
			}
		}
		if (r.Cars.All((Vehicle c) => !c.Exists() || c.IsDead || c.Position.DistanceTo(player.Position) > 160f || (c.Position.DistanceTo(player.Position) > 80f && !c.IsOnScreen)) || now - r.StageAt > 90f)
		{
			FinishRaid(r, takeAway: true);
		}
	}

	private void FinishRaid(Raid r, bool takeAway)
	{
		Session s = r.S;
		foreach (Arrest arrest in r.Arrests)
		{
			if (!takeAway || arrest.Stage != ArrestStage.InCar || !Fine(arrest.M) || !(arrest.Car != null) || !arrest.Car.Exists() || arrest.Car.IsDead || !arrest.M.Ped.IsInVehicle(arrest.Car))
			{
				if (arrest.Stage != ArrestStage.Free)
				{
					Release(arrest);
				}
				continue;
			}
			r.Taken++;
			s.Members.Remove(arrest.M);
			s.Total = Math.Max(0, s.Total - 1);
			DrainForDeath(s);
			arrest.M.Blip?.Delete();
			arrest.M.Ped.Delete();
		}
		foreach (Ped cop in r.Cops)
		{
			if (cop.Exists())
			{
				if (!cop.IsOnScreen || cop.IsDead)
				{
					cop.Delete();
				}
				else
				{
					cop.MarkAsNoLongerNeeded();
				}
			}
		}
		foreach (Vehicle car in r.Cars)
		{
			if (car.Exists())
			{
				if (!car.IsOnScreen || car.IsDead)
				{
					car.Delete();
				}
				else
				{
					car.MarkAsNoLongerNeeded();
				}
			}
		}
		if (takeAway && sessions.ContainsValue(s))
		{
			Gang gang = S.Find(s.GangId);
			if (r.Taken > 0)
			{
				Toast.Show(Loc.T("raid.done"), gang?.Name ?? "", new Col(70, 130, 255), string.Format("{0}: {1}", Loc.T("raid.taken"), r.Taken));
			}
			else if (r.Freed > 0)
			{
				Toast.Show(Loc.T("raid.failed"), gang?.Name ?? "", new Col(80, 200, 100), string.Format("{0}: {1}", Loc.T("raid.freed"), r.Freed));
			}
		}
		Log.Write($"Police raid over in district {s.District}: {r.Taken} taken, {r.Freed} freed.");
		raid = null;
		raidCooldownUntil = GSSI.Ui.Ui.Time + 300f;
	}

	private void ReleaseRaid(Session s)
	{
		if (raid != null && (s == null || raid.S == s))
		{
			FinishRaid(raid, takeAway: false);
		}
	}

	public bool IsSquadActive(Squad q)
	{
		if (q != null)
		{
			return squads.Contains(q);
		}
		return false;
	}

	public Squad StartSquad(string gangId, List<Zone> zones, int count, bool hostileToPlayer, string targetGang)
	{
		Squad squad = new Squad
		{
			GangId = gangId,
			Zones = zones,
			Total = count,
			ToSpawn = count,
			HostileToPlayer = hostileToPlayer,
			TargetGang = targetGang
		};
		squads.Add(squad);
		if (targetGang != null)
		{
			Group(gangId).SetRelationshipBetweenGroups(Group(targetGang), Relationship.Hate, bidirectionally: true);
		}
		if (hostileToPlayer)
		{
			SetAttitude(gangId, Relationship.Hate);
		}
		Log.Write(string.Format("Squad of {0} x{1} (target {2}).", gangId, count, targetGang ?? "player"));
		return squad;
	}

	private void SquadTurnsOnPlayer(Squad q)
	{
		if (q.HostileToPlayer)
		{
			return;
		}
		q.HostileToPlayer = true;
		SetAttitude(q.GangId, Relationship.Hate);
		foreach (Member item in q.Members.Where((Member m) => !m.Dead))
		{
			item.Blip?.Delete();
			item.Blip = null;
			EnemyBlip(item, S.Find(q.GangId));
			Flash(item, on: true);
			FightHated(item.Ped);
		}
	}

	private void UpdateSquads(Ped player)
	{
		Vector2 player2 = new Vector2(player.Position.X, player.Position.Y);
		foreach (Squad item in squads.ToList())
		{
			foreach (Member member2 in item.Members)
			{
				if (member2.Dead)
				{
					continue;
				}
				if (!member2.Ped.Exists() || member2.Ped.IsDead)
				{
					member2.Dead = true;
					member2.Blip?.Delete();
					member2.Blip = null;
					if (member2.Ped.Exists() && KilledBy(member2.Ped, player))
					{
						item.KilledByPlayer++;
						SquadTurnsOnPlayer(item);
						gw.Streaks.OnKill(item.GangId, DistrictOf(item));
					}
					if (member2.Ped.Exists())
					{
						member2.Ped.MarkAsNoLongerNeeded();
					}
				}
				else if (!item.HostileToPlayer && member2.Ped.HasBeenDamagedBy(player))
				{
					SquadTurnsOnPlayer(item);
				}
			}
			UpdateRushRides(item.Rides, player);
			foreach (Member member3 in item.Members)
			{
				if (!member3.Dead && (member3.Ride == null || member3.Ride.Unloaded))
				{
					Rouse(member3, player, item.HostileToPlayer);
				}
			}
			if (item.ToSpawn <= 0 || GSSI.Ui.Ui.Time < item.NextSpawn)
			{
				continue;
			}
			item.NextSpawn = GSSI.Ui.Ui.Time + 1.2f;
			if (SendCar(item, player))
			{
				item.NextSpawn = GSSI.Ui.Ui.Time + 5f;
			}
			else
			{
				if (!NearPoint(item.Zones, player2, out var point))
				{
					continue;
				}
				Vector3 vector = FindGround(point, player.Position.Z);
				if (!(vector == Vector3.Zero) && InZones(item.Zones, vector) && !(vector.DistanceTo(player.Position) < 20f))
				{
					Gang gang = GangOf(item.GangId);
					Ped ped = ((gang == null) ? null : SpawnGangPed(gang, vector));
					if (!(ped == null))
					{
						item.ToSpawn--;
						Member member = new Member
						{
							Ped = ped
						};
						item.Members.Add(member);
						SquadBlip(item, member);
						FightHated(ped);
					}
				}
			}
		}
	}

	private void SquadBlip(Squad q, Member m)
	{
		if (q.HostileToPlayer || (q.GangId != S.MyGangId && q.TargetGang == S.MyGangId))
		{
			EnemyBlip(m, S.Find(q.GangId));
			return;
		}
		if (q.GangId != S.MyGangId)
		{
			EnemyBlip(m, S.Find(q.GangId));
			return;
		}
		m.Blip = m.Ped.AddBlip();
		m.Blip.Scale = 0.6f;
		m.Blip.IsShortRange = false;
		GssiLife.OwnBlip.People(m.Blip);
	}

	private static int DistrictOf(Squad q)
	{
		if (q.Zones == null || q.Zones.Count <= 0)
		{
			return -2;
		}
		return q.Zones[0].District;
	}

	public void EndSquad(Squad q)
	{
		if (q == null || !squads.Remove(q))
		{
			return;
		}
		gw.Streaks.EndFight(DistrictOf(q));
		Ped character = Game.Player.Character;
		foreach (Member member in q.Members)
		{
			member.Blip?.Delete();
			member.Blip = null;
			if (!member.Ped.Exists())
			{
				continue;
			}
			if (!member.Dead)
			{
				Function.Call(Hash.CLEAR_PED_TASKS, member.Ped);
				Vector3 position = member.Ped.Position;
				Function.Call(Hash.TASK_WANDER_IN_AREA, member.Ped, position.X, position.Y, position.Z, 40f, 3f, 6f);
				if (character == null || (member.Ped.Position.DistanceTo(character.Position) > 150f && !member.Ped.IsOnScreen))
				{
					member.Ped.Delete();
					continue;
				}
			}
			member.Ped.MarkAsNoLongerNeeded();
		}
		foreach (Ride ride in q.Rides)
		{
			ReleaseCar(ride.Vehicle);
		}
		if (q.TargetGang != null)
		{
			Group(q.GangId).SetRelationshipBetweenGroups(Group(q.TargetGang), Relationship.Neutral, bidirectionally: true);
		}
		bool flag = squads.Any((Squad o) => o.GangId == q.GangId && o.HostileToPlayer) || sessions.Values.Any((Session s) => s.GangId == q.GangId && s.Alert == Alert.Hostile);
		if (q.HostileToPlayer && !flag)
		{
			SetAttitude(q.GangId, Relationship.Neutral);
		}
	}

	private void ParkVehicles(Session s, Ped player)
	{
		if (!GssiParkedGangCars)
		{
			s.VehiclesToPark = 0;
			return;
		}
		if (s.VehiclesToPark <= 0 || GSSI.Ui.Ui.Time < nextPark)
		{
			return;
		}
		nextPark = GSSI.Ui.Ui.Time + 0.5f;
		Gang gang = S.Find(s.GangId);
		if (gang == null || gang.Vehicles.Count == 0)
		{
			s.VehiclesToPark = 0;
		}
		else
		{
			if (!NearPoint(player: new Vector2(player.Position.X, player.Position.Y), zones: s.Zones, point: out var point))
			{
				return;
			}
			OutputArgument outputArgument = new OutputArgument();
			OutputArgument outputArgument2 = new OutputArgument();
			if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, point.X, point.Y, player.Position.Z, outputArgument, outputArgument2, 1, 3f, 0f))
			{
				return;
			}
			Vector3 result = outputArgument.GetResult<Vector3>();
			float result2 = outputArgument2.GetResult<float>();
			float num = (result2 - 90f) * (float)Math.PI / 180f;
			Vector3 vector = new Vector3(result.X - (float)Math.Sin(num) * 5f, result.Y + (float)Math.Cos(num) * 5f, result.Z + 0.5f);
			if (!InZones(s.Zones, vector) || vector.DistanceTo(player.Position) < 25f)
			{
				s.VehiclesToPark--;
				return;
			}
			Model m = ModelCatalog.ToModel(gang.Vehicles[rnd.Next(gang.Vehicles.Count)]);
			s.VehiclesToPark--;
			if (Spawn.Known(m) && m.IsVehicle && Spawn.Load(m))
			{
				Vehicle vehicle = Spawn.Vehicle(m, vector, result2);
				m.MarkAsNoLongerNeeded();
				if (!(vehicle == null) && vehicle.Exists())
				{
					vehicle.IsPersistent = true;
					Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, vehicle, 5f);
					Function.Call(Hash.SET_VEHICLE_CUSTOM_PRIMARY_COLOUR, vehicle, gang.R, gang.G, gang.B);
					Function.Call(Hash.SET_VEHICLE_CUSTOM_SECONDARY_COLOUR, vehicle, gang.R / 3, gang.G / 3, gang.B / 3);
					GssiLife.Reputation.PaintCar(vehicle, gang.Id);
					s.Vehicles.Add(vehicle);
				}
			}
		}
	}

	private bool FindRoadSpawn(List<Zone> zones, Vector3 player, float min, float max, bool insideZones, out Vector3 pos, out float heading)
	{
		pos = Vector3.Zero;
		heading = 0f;
		Vector2 position = new Vector2(player.X, player.Y);
		float totalArea = zones.Sum((Zone z) => z.Area);
		for (int i = 0; i < 12; i++)
		{
			Vector2 vector = RandomPoint(zones, totalArea);
			float num = vector.DistanceTo(position);
			if (num < min || num > max)
			{
				continue;
			}
			OutputArgument outputArgument = new OutputArgument();
			OutputArgument outputArgument2 = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, vector.X, vector.Y, player.Z, outputArgument, outputArgument2, 1, 3f, 0f))
			{
				Vector3 result = outputArgument.GetResult<Vector3>();
				float num2 = result.DistanceTo(player);
				if (!(num2 < min) && !(num2 > max + 40f) && (!insideZones || InZones(zones, result)))
				{
					pos = result + new Vector3(0f, 0f, 0.5f);
					heading = outputArgument2.GetResult<float>();
					return true;
				}
			}
		}
		return false;
	}

	internal Ride SpawnRide(Gang gang, Vector3 pos, float heading, int count, string forcedModel = null)
	{
		Model fm = forcedModel != null ? new Model(forcedModel) : default(Model);
		bool forced = forcedModel != null && fm.IsInCdImage && fm.IsVehicle;
		if (!forced && (gang.Vehicles.Count == 0 || gw.Politics.CarsBurned(gang.Id)))
		{
			return null;
		}
		Model m = forced ? fm : ModelCatalog.ToModel(gang.Vehicles[rnd.Next(gang.Vehicles.Count)]);
		if (!Spawn.Known(m) || !m.IsVehicle || !Spawn.Load(m))
		{
			return null;
		}
		Vehicle vehicle = Spawn.Vehicle(m, pos, heading);
		m.MarkAsNoLongerNeeded();
		if (vehicle == null || !vehicle.Exists())
		{
			return null;
		}
		vehicle.IsPersistent = true;
		Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, vehicle, 5f);
		Function.Call(Hash.SET_VEHICLE_CUSTOM_PRIMARY_COLOUR, vehicle, gang.R, gang.G, gang.B);
		Function.Call(Hash.SET_VEHICLE_CUSTOM_SECONDARY_COLOUR, vehicle, gang.R / 3, gang.G / 3, gang.B / 3);
		GssiLife.Reputation.PaintCar(vehicle, gang.Id);
		float num = gw.Politics.VehicleHealthMul(gang.Id) + ((gang.Id == S.MyGangId) ? gw.Holdings.GarageBonus(pos) : 0f);
		if (num > 1.01f)
		{
			vehicle.BodyHealth = 1000f * num;
			vehicle.MaxHealth = (int)((float)vehicle.MaxHealth * num);
			vehicle.Health = vehicle.MaxHealth;
		}
		Ride ride = new Ride
		{
			Vehicle = vehicle,
			Since = GSSI.Ui.Ui.Time
		};
		VehicleSeat[] array = new VehicleSeat[4]
		{
			VehicleSeat.Driver,
			VehicleSeat.Passenger,
			VehicleSeat.LeftRear,
			VehicleSeat.RightRear
		};
		count = Math.Min(count, Math.Min(array.Length, vehicle.PassengerCapacity + 1));
		for (int i = 0; i < count; i++)
		{
			Model? model = PickModel(gang);
			if (!model.HasValue)
			{
				break;
			}
			Ped ped = Spawn.PedOnSeat(vehicle, array[i], model.Value);
			model.Value.MarkAsNoLongerNeeded();
			if (ped == null || !ped.Exists())
			{
				break;
			}
			SetupGangPed(ped, gang);
			ride.Crew.Add(new Member
			{
				Ped = ped,
				Ride = ride
			});
		}
		if (ride.Crew.Count == 0)
		{
			vehicle.Delete();
			return null;
		}
		return ride;
	}

	internal static void DriveTo(Ped driver, Vehicle v, Vector3 target, float speed, int style, float stopRange)
	{
		Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE, driver, v, target.X, target.Y, target.Z, speed, style, stopRange);
	}

	private static void Cruise(Ped driver, Vehicle v)
	{
		Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, driver, v, 10f, 786603);
	}

	internal static void LeaveCar(Ped ped, Vehicle v)
	{
		Function.Call(Hash.TASK_LEAVE_VEHICLE, ped, v, 256);
	}

	internal static void ReleaseCar(Vehicle v)
	{
		if (v != null && v.Exists())
		{
			v.MarkAsNoLongerNeeded();
		}
	}

	private bool SendCar(Squad q, Ped player)
	{
		Gang gang = GangOf(q.GangId);
		if (gang == null || gang.Vehicles.Count == 0 || q.ToSpawn < 2 || q.Rides.Count((Ride r) => !r.Unloaded) >= 2)
		{
			return false;
		}
		if (!FindRoadSpawn(q.Zones, player.Position, RideFrom, RideTo, insideZones: false, out var pos, out var heading))
		{
			return false;
		}
		Ride ride = SpawnRide(gang, pos, heading, Math.Min(q.ToSpawn, rnd.Next(2, 5)));
		if (ride == null)
		{
			return false;
		}
		q.Rides.Add(ride);
		foreach (Member item in ride.Crew)
		{
			q.Members.Add(item);
			SquadBlip(q, item);
		}
		q.ToSpawn -= ride.Crew.Count;
		DriveTo(ride.Driver.Ped, ride.Vehicle, player.Position, 25f, 1074528293, 18f);
		ride.NextOrder = GSSI.Ui.Ui.Time + 3f;
		return true;
	}

	private void UpdateRushRides(List<Ride> rides, Ped player)
	{
		foreach (Ride ride in rides)
		{
			if (ride.Unloaded)
			{
				if (!(GSSI.Ui.Ui.Time >= ride.FightAt))
				{
					continue;
				}
				ride.FightAt = float.MaxValue;
				foreach (Member item in ride.Crew.Where((Member m) => !m.Dead && m.Ped.Exists()))
				{
					FightHated(item.Ped);
				}
				ReleaseCar(ride.Vehicle);
				continue;
			}
			Member driver = ride.Driver;
			bool flag = ride.Vehicle == null || !ride.Vehicle.Exists() || ride.Vehicle.IsDead;
			bool flag2 = driver == null || driver.Dead || !driver.Ped.Exists() || !driver.Ped.IsInVehicle();
			float num = (flag ? 0f : ride.Vehicle.Position.DistanceTo(player.Position));
			bool flag3 = GSSI.Ui.Ui.Time - ride.Since > 8f && !flag && ride.Vehicle.Speed < 0.5f;
			if (flag || flag2 || num < 30f || flag3 || GSSI.Ui.Ui.Time - ride.Since > 45f)
			{
				Unload(ride);
			}
			else if (GSSI.Ui.Ui.Time >= ride.NextOrder)
			{
				DriveTo(driver.Ped, ride.Vehicle, player.Position, 25f, 1074528293, 18f);
				ride.NextOrder = GSSI.Ui.Ui.Time + 3f;
			}
		}
	}

	private void Unload(Ride r)
	{
		r.Unloaded = true;
		r.FightAt = GSSI.Ui.Ui.Time + 1.5f;
		foreach (Member item in r.Crew.Where((Member m) => !m.Dead && m.Ped.Exists() && m.Ped.IsInVehicle()))
		{
			LeaveCar(item.Ped, item.Ped.CurrentVehicle);
		}
	}

	private void SpawnPatrols(Session s, Ped player)
	{
		if (s.PatrolsToSpawn <= 0 || s.Pending.Count < 2 || GSSI.Ui.Ui.Time < nextPatrol)
		{
			return;
		}
		nextPatrol = GSSI.Ui.Ui.Time + 4f;
		Gang gang = S.Find(s.GangId);
		if (gang == null || gang.Vehicles.Count == 0)
		{
			s.PatrolsToSpawn = 0;
		}
		else
		{
			if (!FindRoadSpawn(s.Zones, player.Position, Math.Min(80f, SpawnFar * 0.6f), SpawnFar, insideZones: true, out var pos, out var heading))
			{
				return;
			}
			s.PatrolsToSpawn--;
			Ride ride = SpawnRide(gang, pos, heading, 2);
			if (ride == null)
			{
				return;
			}
			ride.Patrol = true;
			s.Rides.Add(ride);
			s.Vehicles.Add(ride.Vehicle);
			foreach (Member item in ride.Crew)
			{
				s.Members.Add(item);
				s.Pending.RemoveAt(s.Pending.Count - 1);
				if (s.GangId != S.MyGangId)
				{
					EnemyBlip(item, S.Find(s.GangId));
				}
			}
			Cruise(ride.Driver.Ped, ride.Vehicle);
			ride.NextOrder = GSSI.Ui.Ui.Time + 6f;
		}
	}

	private void PatrolsToFight(Session s, Ped player)
	{
		float time = GSSI.Ui.Ui.Time;
		foreach (Ride ride in s.Rides)
		{
			if (ride.Unloaded)
			{
				if (!(time >= ride.FightAt))
				{
					continue;
				}
				ride.FightAt = float.MaxValue;
				foreach (Member item in ride.Crew.Where((Member m) => !m.Dead && m.Ped.Exists()))
				{
					FightHated(item.Ped);
				}
				ReleaseCar(ride.Vehicle);
				continue;
			}
			Member driver = ride.Driver;
			bool num = ride.Vehicle == null || !ride.Vehicle.Exists() || ride.Vehicle.IsDead;
			bool flag = driver == null || driver.Dead || !driver.Ped.Exists() || !driver.Ped.IsInVehicle();
			if (num || flag)
			{
				Unload(ride);
				continue;
			}
			if (ride.Vehicle.Speed > 1f)
			{
				ride.Since = time;
			}
			float num2 = ride.Vehicle.Position.DistanceTo(player.Position);
			if (s.GangId == S.MyGangId || num2 < 40f || time - ride.Since > 6f)
			{
				Unload(ride);
			}
			else if (time >= ride.NextOrder)
			{
				DriveTo(driver.Ped, ride.Vehicle, player.Position, 22f, 1074528293, 25f);
				ride.NextOrder = time + 3f;
			}
		}
	}

	private void UpdatePatrols(Session s, Ped player)
	{
		if (s.Alert == Alert.Hostile || s.WarMode)
		{
			PatrolsToFight(s, player);
			return;
		}
		GssiCarLog(s);
		List<Ride> gssiDone = null;
		foreach (Ride ride in s.Rides)
		{

			if (ride.Vehicle != null && ride.Vehicle.Exists() && !ride.Unloaded)
			{
				if (ride.Vehicle.Speed > 1f)
				{
					ride.StillSince = -1f;
				}
				else if (ride.StillSince < 0f)
				{
					ride.StillSince = GSSI.Ui.Ui.Time;
				}
				else if (GSSI.Ui.Ui.Time - ride.StillSince > 60f && !ride.Vehicle.IsOnScreen && ride.Vehicle.Position.DistanceTo(player.Position) > 60f)
				{
					ReleaseCar(ride.Vehicle);
					if (gssiDone == null)
					{
						gssiDone = new List<Ride>();
					}
					gssiDone.Add(ride);
					gssiCarsReleased++;
					continue;
				}
				else if (GSSI.Ui.Ui.Time - ride.StillSince > 20f && ride.Driver != null && ride.Driver.Ped.Exists() && ride.Driver.Ped.IsInVehicle())
				{
					Cruise(ride.Driver.Ped, ride.Vehicle);
					ride.StillSince = GSSI.Ui.Ui.Time - 25f;
				}
			}
			Member driver = ride.Driver;
			if (driver == null || driver.Dead || driver.Provoker || !driver.Ped.Exists() || !driver.Ped.IsInVehicle() || ride.Vehicle == null || !ride.Vehicle.Exists() || GSSI.Ui.Ui.Time < ride.NextOrder)
			{
				continue;
			}
			ride.NextOrder = GSSI.Ui.Ui.Time + 6f;

			List<Zone> leash = (s.District != GssiKey && gw.Holdings.InGssi(s.District)) ? gw.Holdings.GangZones(s.GangId) : s.Zones;
			if (leash.Count == 0) leash = s.Zones;
			if (!InZones(leash, ride.Vehicle.Position))
			{
				Vector2 vector = RandomPoint(leash, leash.Sum((Zone z) => z.Area));
				DriveTo(driver.Ped, ride.Vehicle, new Vector3(vector.X, vector.Y, ride.Vehicle.Position.Z), 12f, 786603, 10f);
			}
			else if (ride.Vehicle.Speed < 0.5f)
			{
				Cruise(driver.Ped, ride.Vehicle);
			}
		}
		if (gssiDone != null)
		{
			foreach (Ride r in gssiDone)
			{
				s.Rides.Remove(r);
			}
		}
	}

	private void GssiCarLog(Session s)
	{
		if (s != Active || GSSI.Ui.Ui.Time < gssiNextCarLog)
		{
			return;
		}
		gssiNextCarLog = GSSI.Ui.Ui.Time + 60f;
		int moving = 0;
		int total = 0;
		foreach (Ride r in s.Rides)
		{
			if (r.Vehicle != null && r.Vehicle.Exists())
			{
				total++;
				if (r.Vehicle.Speed > 1f)
				{
					moving++;
				}
			}
		}
		Log.Write($"gang cars: {total} patrol cars ({moving} driving, {total - moving} slow/waiting), released {gssiCarsReleased} stuck, {GssiSceneCars(s)} scene cars (max {GssiMaxSceneCars}), empty parked off");
	}
}
