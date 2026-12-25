using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Gangs;

public class Missions
{
	private class BrawlState
	{
		public Ped Target;

		public float OrderedAt;

		public float LastSwing = -100f;

		public bool VsPlayer;
	}

	private readonly GangWar gw;

	private readonly Random rnd = new Random();

	private int target;

	private string enemy;

	private float endsAt;

	private int stage;

	private Vector3 spot;

	private int blip;

	private readonly List<Ped> allies = new List<Ped>();

	private readonly List<Ped> enemies = new List<Ped>();

	private readonly List<Ride> convoy = new List<Ride>();

	private Squad squad;

	private Ped boss;

	private int bossBlip;

	private readonly List<Ped> guards = new List<Ped>();

	private int cam;

	private float stageAt;

	private Vehicle bossCar;

	private readonly HashSet<int> sold = new HashSet<int>();

	private const int BrawlActive = 4;

	private int allyReserve;

	private int enemyReserve;

	private bool brawlArmed;

	private Gang brawlMine;

	private Gang brawlFoe;

	private float brawlBonus;

	private float nextReinforce;

	private RelationshipGroup brawlA;

	private RelationshipGroup brawlB;

	private bool brawlGroupsMade;

	private static readonly WeaponHash[] ColdSteel = new WeaponHash[10]
	{
		WeaponHash.Bat,
		WeaponHash.KnuckleDuster,
		WeaponHash.Knife,
		WeaponHash.Crowbar,
		WeaponHash.GolfClub,
		WeaponHash.Hammer,
		WeaponHash.Nightstick,
		WeaponHash.Wrench,
		WeaponHash.Machete,
		WeaponHash.Bottle
	};

	private const int NoMeleeFlag = 122;

	private float nextBrawlOrders;

	private float nextBrawlLog;

	private readonly Dictionary<int, BrawlState> brawlTargets = new Dictionary<int, BrawlState>();

	private const float Reach = 1.5f;

	private static readonly string[] Lines = new string[5] { "act.neg.l1", "act.neg.l2", "act.neg.l3", "act.neg.l4", "act.neg.l5" };

	private static readonly string[] BossCars = new string[8] { "baller2", "cavalcade2", "schafter2", "cognoscenti", "felon", "oracle2", "huntley", "superd" };

	private Ped dealTarget;

	private bool hadBat;

	private static readonly int[] WeaponControls = new int[20]
	{
		37, 12, 13, 14, 15, 16, 17, 99, 100, 115,
		116, 157, 158, 159, 160, 161, 162, 163, 164, 165
	};

	private Settings S => gw.S;

	private Territory Map => gw.Map;

	public MissionKind? Active { get; private set; }

	public int Target => target;

	public string Objective { get; private set; } = "";

	public string Prompt { get; private set; }

	public float TimeLeft
	{
		get
		{
			if (Active.HasValue && !(endsAt <= 0f))
			{
				return Math.Max(0f, endsAt - GSSI.Ui.Ui.Time);
			}
			return 0f;
		}
	}

	public string Subtitle { get; private set; }

	public bool Cutscene => cam != 0;

	public int HoldsDistrict
	{
		get
		{
			if (Active != MissionKind.Brawl && Active.GetValueOrDefault() != MissionKind.Raid)
			{
				return 0;
			}
			return target;
		}
	}

	public Missions(GangWar gw)
	{
		this.gw = gw;
	}

	public static string Title(MissionKind k)
	{
		return Loc.T("act." + k.ToString().ToLowerInvariant());
	}

	public float CooldownLeft(MissionKind k)
	{
		if (!S.ActionLastRun.TryGetValue(k.ToString(), out var value))
		{
			return 0f;
		}
		return Math.Max(0f, value + S.ActionCooldownMinutes * 60f - S.PlayTime);
	}

	public string CantStart(MissionKind k, int district)
	{
		if (Active.HasValue)
		{
			return Loc.T("act.busy");
		}
		if (string.IsNullOrEmpty(S.MyGangId) || S.Find(S.MyGangId) == null)
		{
			return Loc.T("gw.pickgang");
		}
		string text = Map.DistrictOwner(district);
		if (text == "" || text == S.MyGangId)
		{
			return Loc.T("act.enemyonly");
		}
		if (gw.Wars.WarIn(district) != null)
		{
			return Loc.T("act.war");
		}
		float num = CooldownLeft(k);
		if (num > 0f)
		{
			return string.Format("{0} {1} {2}", Loc.T("act.cooldown"), Math.Ceiling(num / 60f), Loc.T("set.min"));
		}
		if (k == MissionKind.Deal && Map.Fighters(district) < S.DealTarget)
		{
			return string.Format("{0} {1}", Loc.T("act.needfighters"), S.DealTarget);
		}
		if (gw.Possession.Active)
		{
			return Loc.T("act.busy");
		}
		return null;
	}

	public void Start(MissionKind k, int district)
	{
		if (CantStart(k, district) == null)
		{
			Active = k;
			target = district;
			enemy = Map.DistrictOwner(district);
			stage = 0;
			endsAt = 0f;
			Objective = "";
			Prompt = null;
			sold.Clear();
			S.ActionLastRun[k.ToString()] = S.PlayTime;
			gw.SaveSettings();
			if (k != MissionKind.Negotiate)
			{
				gw.Politics.OnPlayerAggression(enemy);
			}
			Vector2 vector = Map.DistrictCenter(district);
			spot = new Vector3(vector.X, vector.Y, 0f);
			Log.Write($"Action {k} on district {district} ({enemy}).");
			switch (k)
			{
			case MissionKind.Brawl:
				StartBrawl();
				break;
			case MissionKind.Negotiate:
				endsAt = GSSI.Ui.Ui.Time + 600f;
				MarkTarget();
				Objective = Loc.T("act.negotiate.go");
				break;
			case MissionKind.Raid:
				StartRaid();
				break;
			case MissionKind.BossCar:
				MarkTarget();
				Objective = Loc.T("act.bosscar.go");
				break;
			case MissionKind.Deal:
				endsAt = GSSI.Ui.Ui.Time + S.DealMinutes * 60f;
				MarkTarget();
				Objective = string.Format("{0} 0/{1}", Loc.T("act.deal.go"), S.DealTarget);
				break;
			}
			if (Active.HasValue)
			{
				Toast.Show(Title(k), Map.AreaName(district), Col.Rgb(S.Find(enemy)?.Color ?? 16777215), Objective);
			}
		}
	}

	private void MarkTarget()
	{
		blip = BlipReg.Add(Function.Call<int>(Hash.ADD_BLIP_FOR_COORD, spot.X, spot.Y, 0f));
		Function.Call(Hash.SET_BLIP_SPRITE, blip, 1);
		Function.Call(Hash.SET_BLIP_COLOUR, blip, 5);
		Function.Call(Hash.SET_BLIP_ROUTE, blip, true);
		new Blip(blip).Name = Title(Active.Value);
	}

	public void Tick(Ped player, Zone zone)
	{
		Prompt = null;
		if (!Active.HasValue || player == null || !player.Exists())
		{
			return;
		}
		if (player.IsDead)
		{
			Finish(success: false, Loc.T("act.dead"));
			return;
		}
		if (endsAt > 0f && GSSI.Ui.Ui.Time > endsAt && Active.GetValueOrDefault() != MissionKind.BossCar)
		{
			Finish(success: false, Loc.T("act.timeout"));
			return;
		}
		switch (Active.Value)
		{
		case MissionKind.Brawl:
			TickBrawl();
			break;
		case MissionKind.Negotiate:
			TickNegotiate(player);
			break;
		case MissionKind.Raid:
			TickRaid(player, zone);
			break;
		case MissionKind.BossCar:
			TickBossCar(player, zone);
			break;
		case MissionKind.Deal:
			TickDeal(player, zone);
			break;
		}
	}

	private void StartBrawl()
	{
		Gang gang = S.Find(S.MyGangId);
		Gang gang2 = S.Find(enemy);
		Ped character = Game.Player.Character;
		Vector2 vector = new Vector2(spot.X, spot.Y);
		StreamArea(vector);
		Vector3 vector2 = Vector3.Zero;
		List<Zone> list = Map.DistrictZones(target);
		if (list == null || list.Count == 0)
		{
			Finish(success: false, Loc.T("pos.fail"));
			return;
		}
		for (int i = 0; i < 15; i++)
		{
			if (!(vector2 == Vector3.Zero))
			{
				break;
			}
			Zone zone = list[rnd.Next(list.Count)];
			vector2 = GangAi.FindGround((i == 0) ? vector : zone.Center, 50f);
		}
		if (vector2 == Vector3.Zero)
		{
			Function.Call(Hash.CLEAR_FOCUS);
			Finish(success: false, Loc.T("pos.fail"));
			return;
		}
		spot = vector2;
		brawlArmed = rnd.Next(2) == 0;
		hadBat = Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, character, -1786099057, false);
		if (brawlArmed && !hadBat)
		{
			character.Weapons.Give(WeaponHash.Bat, 1, equipNow: true, isAmmoLoaded: true);
		}
		LockBrawlWeapon(character);

		character.IsPositionFrozen = true;
		Function.Call(Hash.SET_ENTITY_COORDS, character, spot.X, spot.Y, spot.Z + 0.5f, false, false, false, true);
		for (int wc = 0; wc < 100 && !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, character); wc++)
		{
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, spot.X, spot.Y, spot.Z);
			Frame.Wait(40);
		}
		character.IsPositionFrozen = false;
		Function.Call(Hash.CLEAR_FOCUS);
		gw.Ai.SetAttitude(enemy, Relationship.Hate);
		BrawlGroups();
		brawlMine = gang;
		brawlFoe = gang2;
		brawlBonus = 1f + (float)S.BrawlHpBonus / 100f;
		int num = Math.Max(0, S.BrawlSide - 1);
		int brawlSide = S.BrawlSide;
		int num2 = Math.Min(4, num);
		int num3 = Math.Min(4, brawlSide);
		for (int j = 0; j < num2; j++)
		{
			Fighter(gang, spot + Ring(j, 2.5f, -3f), allies, 1f, brawlA);
		}
		for (int k = 0; k < num3; k++)
		{
			Fighter(gang2, spot + Ring(k, 2.5f, 4f), enemies, brawlBonus, brawlB);
		}
		allyReserve = num - num2;
		enemyReserve = brawlSide - num3;
		Log.Write(string.Format("Brawl ({0}): {1}+{2} allies vs {3}+{4} enemies.", brawlArmed ? "cold steel" : "fists", allies.Count, allyReserve, enemies.Count, enemyReserve));
		foreach (Ped enemy in enemies)
		{
			Member m = new Member
			{
				Ped = enemy
			};
			GangAi.EnemyBlip(m, brawlFoe);
			GangAi.Flash(m, on: true);
		}
		Toast.Show(Title(MissionKind.Brawl), Loc.T(brawlArmed ? "act.brawl.armed" : "act.brawl.fists"), Col.Rgb(gang2?.Color ?? 16729685));
		endsAt = GSSI.Ui.Ui.Time + (float)Math.Max(1, S.BrawlMinutes) * 60f;
		Objective = string.Format("{0}: {1}", Loc.T("act.brawl.left"), enemies.Count + enemyReserve);
	}

	private void Reinforce()
	{
		if (GSSI.Ui.Ui.Time < nextReinforce)
		{
			return;
		}
		nextReinforce = GSSI.Ui.Ui.Time + 1.2f;
		if (allyReserve > 0 && allies.Count((Ped a) => a.Exists() && !a.IsDead) < 4 && Arrive(brawlMine, -1f, allies, 1f, brawlA) != null)
		{
			allyReserve--;
		}
		if (enemyReserve > 0 && enemies.Count((Ped e) => e.Exists() && !e.IsDead) < 4)
		{
			Ped ped = Arrive(brawlFoe, 1f, enemies, brawlBonus, brawlB);
			if (ped != null)
			{
				enemyReserve--;
				Member m = new Member
				{
					Ped = ped
				};
				GangAi.EnemyBlip(m, brawlFoe);
				GangAi.Flash(m, on: true);
			}
		}
	}

	private Ped Arrive(Gang gang, float side, List<Ped> list, float health, RelationshipGroup group)
	{
		double num = ((side > 0f) ? 0.5 : (-0.5)) * Math.PI + (rnd.NextDouble() - 0.5) * 1.6;
		Vector3 vector = GangAi.FindGround(new Vector2(spot.X + (float)Math.Cos(num) * 18f, spot.Y + (float)Math.Sin(num) * 18f), spot.Z);
		if (vector == Vector3.Zero)
		{
			vector = spot + new Vector3(0f, side * 6f, 0.5f);
		}
		int count = list.Count;
		Fighter(gang, vector, list, health, group);
		if (list.Count <= count)
		{
			return null;
		}
		return list[list.Count - 1];
	}

	private Vector3 Ring(int i, float spacing, float side)
	{
		float x = ((float)(i % 6) - 2.5f) * spacing + (float)(rnd.NextDouble() - 0.5);
		float y = side + (float)(i / 6) * ((side > 0f) ? 1.6f : (-1.6f)) + (float)(rnd.NextDouble() - 0.5);
		return new Vector3(x, y, 0.5f);
	}

	private void BrawlGroups()
	{
		if (!brawlGroupsMade)
		{
			brawlA = World.AddRelationshipGroup("SOL_BRAWL_A");
			brawlB = World.AddRelationshipGroup("SOL_BRAWL_B");
			brawlGroupsMade = true;
		}
		Ped character = Game.Player.Character;
		brawlA.SetRelationshipBetweenGroups(brawlB, Relationship.Neutral, bidirectionally: true);
		if (!(character == null) && character.Exists())
		{
			brawlA.SetRelationshipBetweenGroups(character.RelationshipGroup, Relationship.Respect, bidirectionally: true);
			brawlB.SetRelationshipBetweenGroups(character.RelationshipGroup, Relationship.Hate, bidirectionally: true);
		}
	}

	private void Fighter(Gang gang, Vector3 pos, List<Ped> list, float healthFactor, RelationshipGroup side)
	{
		if (gang == null)
		{
			return;
		}
		Ped ped = gw.Ai.SpawnGangPed(gang, pos);
		if (!(ped == null))
		{
			ped.RelationshipGroup = side;
			ped.Weapons.RemoveAll();
			if (healthFactor > 1f)
			{
				int num = (int)((float)ped.MaxHealth * healthFactor);
				Function.Call(Hash.SET_PED_MAX_HEALTH, ped, num);
				Function.Call(Hash.SET_ENTITY_HEALTH, ped, num);
			}
			Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 0, false);
			Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 46, true);
			Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 17, false);
			Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, ped, true);
			Function.Call(Hash.SET_PED_CONFIG_FLAG, ped, 122, true);
			if (brawlArmed)
			{
				ped.Weapons.Give(ColdSteel[rnd.Next(ColdSteel.Length)], 1, equipNow: true, isAmmoLoaded: true);
			}
			else
			{
				Function.Call(Hash.SET_CURRENT_PED_WEAPON, ped, -1569615261, true);
			}
			list.Add(ped);
		}
	}

	private void BrawlOrders()
	{
		if (!(GSSI.Ui.Ui.Time < nextBrawlOrders))
		{
			nextBrawlOrders = GSSI.Ui.Ui.Time + 0.2f;
			Ped character = Game.Player.Character;
			List<Ped> opponents = enemies.Where((Ped e) => e.Exists() && !e.IsDead).ToList();
			List<Ped> list = allies.Where((Ped a) => a.Exists() && !a.IsDead).ToList();
			if (character != null && character.Exists() && !character.IsDead)
			{
				list.Add(character);
			}
			BrawlGroups();
			Assign(allies, opponents, character);
			Assign(enemies, list, character);
			if (GSSI.Ui.Ui.Time >= nextBrawlLog)
			{
				nextBrawlLog = GSSI.Ui.Ui.Time + 5f;
				LogBrawl("allies", allies);
				LogBrawl("enemies", enemies);
			}
		}
	}

	private void LogBrawl(string side, List<Ped> fighters)
	{
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		int num5 = 0;
		int num6 = 0;
		int num7 = 0;
		float time = GSSI.Ui.Ui.Time;
		foreach (Ped fighter in fighters)
		{
			if (!fighter.Exists() || fighter.IsDead)
			{
				continue;
			}
			num++;
			if (fighter.IsRagdoll || fighter.IsGettingUp)
			{
				num6++;
				continue;
			}
			if (Function.Call<bool>(Hash.IS_PED_IN_MELEE_COMBAT, fighter))
			{
				num7++;
			}
			int num8;
			if (brawlTargets.TryGetValue(fighter.Handle, out var value) && value.Target != null)
			{
				num8 = (value.Target.Exists() ? 1 : 0);
				if (num8 != 0 && time - value.LastSwing < 3f)
				{
					num2++;
				}
			}
			else
			{
				num8 = 0;
			}
			float num9 = ((num8 != 0) ? fighter.Position.DistanceTo(value.Target.Position) : 99f);
			if (fighter.Speed >= 0.4f)
			{
				num3++;
			}
			else if (num9 < 2.1f)
			{
				num5++;
			}
			else
			{
				num4++;
			}
		}
		Log.Write($"Brawl {side}: alive {num}, swinging {num2}, moving {num3}, idle near {num5}, idle far {num4}, down {num6}, game melee {num7}");
	}

	private void Assign(List<Ped> fighters, List<Ped> opponents, Ped player)
	{
		if (opponents.Count == 0)
		{
			return;
		}
		List<Ped> list = fighters.Where((Ped f) => f.Exists() && !f.IsDead).ToList();
		int maxPerTarget = Math.Max(1, (int)Math.Ceiling((double)list.Count / (double)opponents.Count));
		Dictionary<int, int> load = opponents.ToDictionary((Ped o) => o.Handle, (Ped o) => 0);
		foreach (Ped item in list)
		{
			if (brawlTargets.TryGetValue(item.Handle, out var value) && value.Target != null && load.ContainsKey(value.Target.Handle))
			{
				load[value.Target.Handle]++;
			}
		}
		int playerCap = 2;
		float time = GSSI.Ui.Ui.Time;
		foreach (Ped f2 in list)
		{
			if (!brawlTargets.TryGetValue(f2.Handle, out var value2))
			{
				value2 = (brawlTargets[f2.Handle] = new BrawlState());
			}
			if (!(value2.Target != null) || !value2.Target.Exists() || value2.Target.IsDead || !load.ContainsKey(value2.Target.Handle))
			{
				BrawlState value3;
				Ped obj = (from o in opponents
					where o != player && brawlTargets.TryGetValue(o.Handle, out value3) && value3.Target == f2 && load[o.Handle] < maxPerTarget
					orderby o.Position.DistanceTo(f2.Position)
					select o).FirstOrDefault() ?? (from o in opponents
					where load[o.Handle] < ((o == player) ? playerCap : maxPerTarget)
					orderby o.Position.DistanceTo(f2.Position)
					select o).FirstOrDefault() ?? (from o in opponents
					where o != player
					orderby load[o.Handle], o.Position.DistanceTo(f2.Position)
					select o).FirstOrDefault() ?? opponents[0];
				Ped ped = (value2.Target = obj);
				load[ped.Handle]++;
				value2.OrderedAt = -10f;
				value2.VsPlayer = ped == player;
				Function.Call(Hash.SET_PED_CONFIG_FLAG, f2, 122, !value2.VsPlayer);
			}
			if (f2.IsRagdoll || f2.IsGettingUp)
			{
				continue;
			}
			if (value2.VsPlayer)
			{
				if (!f2.IsInCombat && time - value2.OrderedAt > 1.5f)
				{
					Function.Call(Hash.TASK_COMBAT_PED, f2, value2.Target, 0, 16);
					value2.OrderedAt = time;
				}
			}
			else
			{
				ScriptedFight(f2, value2, time);
			}
		}
	}

	private void ScriptedFight(Ped f, BrawlState s, float now)
	{
		Ped ped = s.Target;
		float num = f.Position.DistanceTo(ped.Position);
		bool flag = Function.Call<bool>(Hash.IS_PED_IN_MELEE_COMBAT, f);
		if (num <= 2f)
		{
			if (flag)
			{
				s.LastSwing = now;
			}
			else if (!(now - s.OrderedAt < 0.8f))
			{
				Function.Call(Hash.SET_PED_CONFIG_FLAG, f, 122, false);
				Function.Call(Hash.TASK_PUT_PED_DIRECTLY_INTO_MELEE, f, ped, 0f, -1f, 0f, 0);
				s.OrderedAt = now;
				s.LastSwing = now;
			}
			return;
		}
		bool flag2 = f.Speed < 0.5f || flag;
		if (now - s.OrderedAt > 1f && (flag2 || now - s.OrderedAt > 4f))
		{
			Function.Call(Hash.SET_PED_CONFIG_FLAG, f, 122, true);
			if (flag)
			{
				Function.Call(Hash.CLEAR_PED_TASKS, f);
			}
			Function.Call(Hash.TASK_GO_TO_ENTITY, f, ped, -1, 1.1f, 3f, 0f, 0);
			s.OrderedAt = now;
		}
	}

	private void TickBrawl()
	{
		LockBrawlWeapon(Game.Player.Character);
		Reinforce();
		BrawlOrders();
		int num = enemies.Count((Ped e) => e.Exists() && !e.IsDead) + enemyReserve;
		Objective = string.Format("{0}: {1}", Loc.T("act.brawl.left"), num);
		if (num <= 0)
		{
			int num2 = Math.Min(S.BrawlReward, Map.Resources(target));
			Map.AdjustResources(target, -num2, save: false);
			int num3 = Map.GiveResources(S.MyGangId, num2, S);
			Finish(success: true, string.Format("+{0} {1}", num3, Loc.T("eco.res")));
		}
	}

	private void TickNegotiate(Ped player)
	{
		float num = player.Position.DistanceTo2D(spot);
		if (stage == 0)
		{
			if (num > 60f)
			{
				return;
			}
			Gang gang = S.Find(enemy);
			spot = GangAi.FindGround(new Vector2(spot.X, spot.Y), player.Position.Z);
			if (spot == Vector3.Zero)
			{
				spot = player.Position + player.ForwardVector * 20f;
			}
			boss = SpawnLeader(gang, spot);
			for (int i = 0; i < 2; i++)
			{
				Ped ped = gw.Ai.SpawnGangPed(gang, spot + new Vector3((i == 0) ? (-1.6f) : 1.6f, -1.2f, 0f));
				if (ped != null)
				{
					guards.Add(ped);
					Function.Call(Hash.TASK_GUARD_CURRENT_POSITION, ped, 3f, 3f, true);
				}
			}
			if (boss != null)
			{
				Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, boss, "WORLD_HUMAN_STAND_IMPATIENT", 0, true);
			}
			new Blip(blip).Delete();
			blip = 0;
			stage = 1;
			Objective = Loc.T("act.negotiate.meet");
		}
		else if (stage == 1)
		{
			if (boss == null || !boss.Exists() || boss.IsDead)
			{
				bool flag = boss != null && boss.Exists() && GangAi.KilledBy(boss, player);
				if (flag)
				{
					gw.Politics.OnPlayerAggression(enemy);
					Stats.Add("leaderskilled", 1L);
					gw.Hitmen.QueueRevenge(enemy);
				}
				ReplaceLeader(flag ? "pol.leaderkilled" : "pol.leaderdied");
				Finish(success: false, Loc.T("act.negotiate.broken"));
			}
			else if (!(num > 6f))
			{
				if (player.IsInVehicle())
				{
					Prompt = Loc.T("act.negotiate.outcar");
				}
				else
				{
					StartCutscene(player);
				}
			}
		}
		else
		{
			if (stage != 2)
			{
				return;
			}
			float num2 = GSSI.Ui.Ui.Time - stageAt;
			int num3 = Math.Min(Lines.Length - 1, (int)(num2 / 2.4f));
			Subtitle = Loc.T(Lines[num3]);
			if (num2 > 6f && num2 < 6.1f)
			{
				PlaceCam(player, second: true);
			}
			if (!(num2 < (float)Lines.Length * 2.4f))
			{
				EndCutscene(player);
				if (rnd.Next(100) < S.NegotiationChance + gw.Politics.NegotiationBonus)
				{
					int num4 = Map.GiveResources(S.MyGangId, S.NegotiationReward, S);
					Finish(success: true, string.Format("+{0} {1}", num4, Loc.T("eco.res")));
				}
				else
				{
					ReplaceLeader("act.negotiate.ousted");
					Finish(success: false, Loc.T("act.negotiate.no"));
				}
			}
		}
	}

	private Ped SpawnLeader(Gang foe, Vector3 at)
	{
		Leader leader = gw.Politics.LeaderOf(enemy);
		Ped ped = null;
		Model m = ModelCatalog.ToModel(leader?.Model ?? "g_m_m_chiboss_01");
		if (Spawn.Known(m) && Spawn.Load(m))
		{
			ped = Spawn.Ped(m, at, (float)rnd.NextDouble() * 360f);
			m.MarkAsNoLongerNeeded();
			if (ped != null && ped.Exists())
			{
				gw.Ai.SetupGangPed(ped, foe);
			}
		}
		if (ped == null || !ped.Exists())
		{
			ped = gw.Ai.SpawnGangPed(foe, at);
		}
		if (ped == null)
		{
			return null;
		}
		bossBlip = Function.Call<int>(Hash.ADD_BLIP_FOR_ENTITY, ped);
		Function.Call(Hash.SET_BLIP_SPRITE, bossBlip, 303);
		Function.Call(Hash.SET_BLIP_COLOUR, bossBlip, (foe.Color << 8) | 0xFF);
		Function.Call(Hash.SET_BLIP_SCALE, bossBlip, 1.4f);
		Function.Call(Hash.SET_BLIP_ROUTE, bossBlip, true);
		new Blip(bossBlip).Name = leader?.Name ?? foe.Name;
		return ped;
	}

	private void ReplaceLeader(string reason)
	{
		if (!string.IsNullOrEmpty(enemy) && S.Find(enemy) != null)
		{
			gw.Politics.NewLeader(enemy, reason);
		}
	}

	private void StartCutscene(Ped player)
	{
		Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player, false, 0);
		Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, player, boss, -1);
		Function.Call(Hash.CLEAR_PED_TASKS, boss);
		Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, boss, player, -1);
		boss.PlayAmbientSpeech("GENERIC_HI");
		cam = Function.Call<int>(Hash.CREATE_CAM, "DEFAULT_SCRIPTED_CAMERA", true);
		PlaceCam(player, second: false);
		Function.Call(Hash.RENDER_SCRIPT_CAMS, true, true, 800, true, false);
		stage = 2;
		stageAt = GSSI.Ui.Ui.Time;
		Objective = Loc.T("act.negotiate.talk");
	}

	private void PlaceCam(Ped player, bool second)
	{
		if (cam != 0)
		{
			Vector3 vector = (player.Position + boss.Position) / 2f;
			Vector3 normalized = Vector3.Cross(boss.Position - player.Position, Vector3.WorldUp).Normalized;
			Vector3 vector2 = (second ? (player.Position - (boss.Position - player.Position).Normalized * 2.2f + normalized * 0.8f + new Vector3(0f, 0f, 0.9f)) : (vector + normalized * 3.2f + new Vector3(0f, 0f, 0.8f)));
			Function.Call(Hash.SET_CAM_COORD, cam, vector2.X, vector2.Y, vector2.Z);
			Function.Call(Hash.POINT_CAM_AT_ENTITY, cam, second ? boss : player, 0f, 0f, 0.5f, true);
		}
	}

	private void EndCutscene(Ped player)
	{
		if (cam != 0)
		{
			Function.Call(Hash.RENDER_SCRIPT_CAMS, false, true, 800, true, false);
			Function.Call(Hash.DESTROY_CAM, cam, false);
			cam = 0;
		}
		Subtitle = null;
		Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player, true, 0);
		Function.Call(Hash.CLEAR_PED_TASKS, player);
	}

	private void StartRaid()
	{
		Gang gang = S.Find(S.MyGangId);
		Ped character = Game.Player.Character;
		for (int i = 0; i < 4; i++)
		{
			double num = rnd.NextDouble() * Math.PI * 2.0;
			Vector3 vector = character.Position + new Vector3((float)Math.Cos(num) * 25f, (float)Math.Sin(num) * 25f, 0f);
			OutputArgument outputArgument = new OutputArgument();
			OutputArgument outputArgument2 = new OutputArgument();
			if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, vector.X, vector.Y, vector.Z, outputArgument, outputArgument2, 1, 3f, 0f))
			{
				continue;
			}
			Vector3 pos = outputArgument.GetResult<Vector3>() + new Vector3((float)i * 2f, (float)i * 2f, 0.5f);
			Ride ride = gw.Ai.SpawnRide(gang, pos, outputArgument2.GetResult<float>(), 3);
			if (ride == null)
			{
				continue;
			}
			foreach (Member item in ride.Crew)
			{
				item.Blip = item.Ped.AddBlip();
				GssiLife.OwnBlip.People(item.Blip);
				item.Blip.Scale = 0.6f;
				Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, item.Ped, 2, true);
			}
			convoy.Add(ride);
		}
		endsAt = GSSI.Ui.Ui.Time + 900f;
		MarkTarget();
		Objective = string.Format("{0} ({1} {2})", Loc.T("act.raid.go"), convoy.Count, Loc.T("act.raid.cars"));
	}

	private void TickRaid(Ped player, Zone zone)
	{
		foreach (Ride item in convoy)
		{
			Member driver = item.Driver;
			if (!item.Unloaded && driver != null && !driver.Dead && driver.Ped.Exists() && driver.Ped.IsInVehicle() && !(GSSI.Ui.Ui.Time < item.NextOrder))
			{
				item.NextOrder = GSSI.Ui.Ui.Time + 2.5f;
				GangAi.DriveTo(driver.Ped, item.Vehicle, player.Position, 28f, 1074528293, 14f);
			}
		}
		if (stage == 0)
		{
			if (zone == null || zone.District != target)
			{
				return;
			}
			stage = 1;
			if (blip != 0)
			{
				new Blip(blip).Delete();
				blip = 0;
			}
			gw.Ai.SetAttitude(enemy, Relationship.Hate);
			squad = gw.Ai.StartSquad(enemy, Map.DistrictZones(target), S.RaidEnemies, hostileToPlayer: true, S.MyGangId);
			foreach (Ride item2 in convoy)
			{
				item2.Unloaded = true;
				foreach (Member item3 in item2.Crew.Where((Member m) => m.Ped.Exists() && !m.Ped.IsDead))
				{
					if (item3.Ped.IsInVehicle())
					{
						GangAi.LeaveCar(item3.Ped, item3.Ped.CurrentVehicle);
					}
					GangAi.FightHated(item3.Ped);
				}
			}
		}
		if (squad != null)
		{
			Objective = string.Format("{0}: {1}", Loc.T("act.raid.left"), squad.Alive + squad.ToSpawn);
			if (!gw.Ai.IsSquadActive(squad))
			{
				Finish(success: false, Loc.T("act.timeout"));
			}
			else if (squad.Wiped)
			{
				int num = Map.GiveResources(S.MyGangId, S.RaidReward, S);
				Finish(success: true, string.Format("+{0} {1}", num, Loc.T("eco.res")));
			}
		}
	}

	private void TickBossCar(Ped player, Zone zone)
	{
		if (stage == 0)
		{
			if (player.Position.DistanceTo2D(spot) > 250f)
			{
				return;
			}
			Map.DistrictZones(target);
			OutputArgument outputArgument = new OutputArgument();
			OutputArgument outputArgument2 = new OutputArgument();
			if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, spot.X, spot.Y, player.Position.Z, outputArgument, outputArgument2, 1, 3f, 0f))
			{
				return;
			}
			Vector3 result = outputArgument.GetResult<Vector3>();
			Model m = new Model(BossCars[rnd.Next(BossCars.Length)]);
			if (!Spawn.Known(m) || !Spawn.Load(m))
			{
				return;
			}
			bossCar = Spawn.Vehicle(m, result + new Vector3(0f, 0f, 0.5f), outputArgument2.GetResult<float>());
			m.MarkAsNoLongerNeeded();
			if (!(bossCar == null) && bossCar.Exists())
			{
				Gang gang = S.Find(enemy);
				bossCar.IsPersistent = true;
				Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, bossCar, 5f);
				if (gang != null)
				{
					Function.Call(Hash.SET_VEHICLE_CUSTOM_PRIMARY_COLOUR, bossCar, gang.R, gang.G, gang.B);
					Function.Call(Hash.SET_VEHICLE_CUSTOM_SECONDARY_COLOUR, bossCar, 20, 20, 20);
				}
				if (blip != 0)
				{
					new Blip(blip).Delete();
				}
				blip = Function.Call<int>(Hash.ADD_BLIP_FOR_ENTITY, bossCar);
				Function.Call(Hash.SET_BLIP_SPRITE, blip, 225);
				Function.Call(Hash.SET_BLIP_COLOUR, blip, 1);
				new Blip(blip).Name = Title(MissionKind.BossCar);
				stage = 1;
				Objective = Loc.T("act.bosscar.steal");
			}
			return;
		}
		if (bossCar == null || !bossCar.Exists() || bossCar.IsDead)
		{
			FailBossCar(Loc.T("act.bosscar.wrecked"));
			return;
		}
		bool flag = player.IsInVehicle() && player.CurrentVehicle.Handle == bossCar.Handle;
		if (stage == 1 && flag)
		{
			stage = 2;
			endsAt = GSSI.Ui.Ui.Time + S.CarMinutes * 60f;
			gw.Ai.MakeHostile(target);
			gw.Ai.SetAttitude(enemy, Relationship.Hate);
			squad = gw.Ai.StartSquad(enemy, Map.DistrictZones(target), 8, hostileToPlayer: true, S.MyGangId);
			Objective = Loc.T("act.bosscar.deliver");
			Toast.Show(Title(MissionKind.BossCar), Loc.T("act.bosscar.alarm"), Theme.Accent);
		}
		if (stage == 2)
		{
			if (GSSI.Ui.Ui.Time > endsAt)
			{
				FailBossCar(Loc.T("act.timeout"));
			}
			else if (flag && zone != null && zone.Gang == S.MyGangId)
			{
				int num = Map.GiveResources(S.MyGangId, S.CarReward, S);
				Finish(success: true, string.Format("+{0} {1}", num, Loc.T("eco.res")));
			}
		}
	}

	private void FailBossCar(string why)
	{
		int num = ((stage == 2) ? Map.DrainResources(S.MyGangId, S.CarPenalty, S) : 0);
		Finish(success: false, (num > 0) ? string.Format("{0}  -{1} {2}", why, num, Loc.T("eco.res")) : why);
	}

	private void TickDeal(Ped player, Zone zone)
	{
		Objective = string.Format("{0} {1}/{2}", Loc.T("act.deal.go"), sold.Count, S.DealTarget);
		dealTarget = null;
		if (zone == null || zone.District != target || player.IsInVehicle())
		{
			return;
		}
		if (blip != 0)
		{
			new Blip(blip).Delete();
			blip = 0;
		}
		Session session = gw.Ai.SessionFor(target);
		if (session == null)
		{
			return;
		}
		dealTarget = (from m in session.Members
			where !m.Dead && m.Ped.Exists() && !m.Ped.IsInVehicle() && !sold.Contains(m.Ped.Handle)
			select m.Ped into pd
			orderby pd.Position.DistanceTo(player.Position)
			select pd).FirstOrDefault((Ped pd) => pd.Position.DistanceTo(player.Position) < 2.4f);
		if (dealTarget == null)
		{
			return;
		}
		Prompt = Loc.T("act.deal.offer");
		if (!Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, 51))
		{
			return;
		}
		sold.Add(dealTarget.Handle);
		Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, dealTarget, player, 1500);
		dealTarget.PlayAmbientSpeech("GENERIC_HI");
		if (rnd.Next(100) < S.DealRisk)
		{
			gw.Ai.MakeHostile(target);
			Finish(success: false, Loc.T("act.deal.caught"));
			return;
		}
		Gfx.Sound("PICK_UP");
		if (sold.Count >= S.DealTarget)
		{
			Map.AdjustResources(target, -S.DealDrain, save: false);
			int num = Map.GiveResources(S.MyGangId, S.DealReward, S);
			Finish(success: true, string.Format("+{0} {1}", num, Loc.T("eco.res")));
		}
	}

	private static void StreamArea(Vector2 c)
	{
		Function.Call(Hash.SET_FOCUS_POS_AND_VEL, c.X, c.Y, 50f, 0f, 0f, 0f);
		Function.Call(Hash.NEW_LOAD_SCENE_START_SPHERE, c.X, c.Y, 50f, 200f, 0);
		for (int i = 0; i < 120; i++)
		{
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, c.X, c.Y, 50f);
			Function.Call(Hash.REQUEST_PATH_NODES_IN_AREA_THIS_FRAME, c.X - 250f, c.Y - 250f, c.X + 250f, c.Y + 250f);
			if (i > 20 && Function.Call<bool>(Hash.IS_NEW_LOAD_SCENE_LOADED))
			{
				break;
			}
			Frame.Wait(40);
		}
		Function.Call(Hash.NEW_LOAD_SCENE_STOP);
	}

	private void LockBrawlWeapon(Ped p)
	{
		if (!(p == null) && p.Exists())
		{
			WeaponHash weaponHash = (brawlArmed ? WeaponHash.Bat : WeaponHash.Unarmed);
			if (Function.Call<int>(Hash.GET_SELECTED_PED_WEAPON, p) != (int)weaponHash)
			{
				Function.Call(Hash.SET_CURRENT_PED_WEAPON, p, (int)weaponHash, true);
			}
			int[] weaponControls = WeaponControls;
			foreach (int num in weaponControls)
			{
				Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, num, true);
			}
		}
	}

	private void UnlockBrawlWeapon()
	{
		Ped character = Game.Player.Character;
		if (!(character == null) && character.Exists())
		{
			if (brawlArmed && !hadBat)
			{
				Function.Call(Hash.REMOVE_WEAPON_FROM_PED, character, -1786099057);
			}
			Function.Call(Hash.SET_CURRENT_PED_WEAPON, character, -1569615261, true);
		}
	}

	private void Finish(bool success, string message)
	{
		if (success)
		{
			gw.Politics.AddAuthority(2f);
			Stats.Add("actions", 1L);
			switch (Active)
			{
			case MissionKind.Brawl:
				Stats.Add("brawls", 1L);
				break;
			case MissionKind.Negotiate:
				Stats.Add("negotiations", 1L);
				break;
			case MissionKind.Raid:
				Stats.Add("raids", 1L);
				break;
			case MissionKind.BossCar:
				Stats.Add("bosscars", 1L);
				break;
			case MissionKind.Deal:
				Stats.Add("deals", 1L);
				break;
			}
		}
		MissionKind? active = Active;
		Active = null;
		Ped character = Game.Player.Character;
		if (cam != 0 && character != null)
		{
			EndCutscene(character);
		}
		if (blip != 0)
		{
			new Blip(blip).Delete();
			blip = 0;
		}
		if (bossBlip != 0)
		{
			new Blip(bossBlip).Delete();
			bossBlip = 0;
		}
		if (active == MissionKind.Brawl)
		{
			UnlockBrawlWeapon();
		}
		foreach (Ped item in allies.Concat(enemies).Concat(guards).Concat(new Ped[1] { boss }))
		{
			if (!(item == null) && item.Exists())
			{
				if (!item.IsDead)
				{
					Function.Call(Hash.CLEAR_PED_TASKS, item);
				}
				item.MarkAsNoLongerNeeded();
			}
		}
		allies.Clear();
		enemies.Clear();
		guards.Clear();
		boss = null;
		brawlTargets.Clear();
		foreach (Ride item2 in convoy)
		{
			foreach (Member item3 in item2.Crew)
			{
				item3.Blip?.Delete();
				if (item3.Ped.Exists())
				{
					item3.Ped.MarkAsNoLongerNeeded();
				}
			}
			GangAi.ReleaseCar(item2.Vehicle);
		}
		convoy.Clear();
		if (squad != null)
		{
			gw.Ai.EndSquad(squad);
			squad = null;
		}
		if (bossCar != null && bossCar.Exists())
		{
			bossCar.MarkAsNoLongerNeeded();
		}
		bossCar = null;
		if (!string.IsNullOrEmpty(enemy))
		{
			gw.Ai.SetAttitude(enemy, Relationship.Neutral);
		}
		Objective = "";
		Prompt = null;
		Subtitle = null;
		if (success)
		{
			Gfx.Sound("Mission_Pass_Notify", "DLC_HEISTS_GENERAL_FRONTEND_SOUNDS");
		}
		if (active.HasValue)
		{
			Toast.Show(Title(active.Value), Loc.T(success ? "act.success" : "act.fail"), success ? new Col(80, 200, 100) : Theme.Accent, message);
		}
		Log.Write(string.Format("Action {0} finished: {1} ({2}).", active, success ? "success" : "fail", message));
	}

	public void Cancel()
	{
		if (Active.HasValue)
		{
			Finish(success: false, Loc.T("act.cancelled"));
		}
	}
}
