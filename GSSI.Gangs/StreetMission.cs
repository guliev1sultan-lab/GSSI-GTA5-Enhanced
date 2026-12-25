using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Gangs;

public class StreetMission
{
	private enum Kind
	{
		Harassed,
		CarBack,
		Debtor,
		Cops,
		Ride,
		Bag,
		Ambush
	}

	private enum Stage
	{
		GoMeet,
		Intro,
		Task,
		Return,
		Outro
	}

	private static readonly string[] Males = new string[8] { "a_m_y_hipster_01", "a_m_y_genstreet_01", "a_m_y_stbla_02", "a_m_y_soucent_02", "a_m_y_skater_01", "a_m_y_downtown_01", "a_m_y_mexthug_01", "a_m_y_stwhi_01" };

	private static readonly string[] Females = new string[6] { "a_f_y_hipster_02", "a_f_y_genhot_01", "a_f_y_soucent_02", "a_f_y_skater_01", "a_f_y_eastsa_03", "a_f_y_vinewood_04" };

	private static readonly string[] Thugs = new string[4] { "g_m_y_strpunk_01", "g_m_y_strpunk_02", "a_m_y_methhead_01", "g_m_y_pologoon_01" };

	private static readonly string[] Cars = new string[8] { "dominator", "gauntlet", "buffalo", "sultan", "tailgater", "phoenix", "blista", "futo" };

	private static readonly string[] MaleFirst = new string[8] { "Isaiah", "Mateo", "Dion", "Kyle", "Rafael", "Jerome", "Cody", "Tomas" };

	private static readonly string[] FemaleFirst = new string[8] { "Kiara", "Luz", "Shay", "Ivy", "Daniela", "Tasha", "Mia", "Roxy" };

	private static readonly string[] Last = new string[8] { "Moreno", "Banks", "Walsh", "Cruz", "Daniels", "Ayala", "Pope", "Navarro" };

	private static readonly string[] Nick = new string[8] { "Spark", "Kid", "Lucky", "Wheels", "Doc", "Flash", "Nails", "Shorty" };

	private readonly GangWar gw;

	private readonly Random rnd = new Random();

	private RelationshipGroup thugGroup;

	private bool groupMade;

	private Kind kind;

	private Stage stage;

	private Ped stranger;

	private Ped target;

	private readonly List<Ped> thugs = new List<Ped>();

	private Vehicle car;

	private Vector3 dest;

	private Prop bag;

	private bool hasBag;

	private bool ambushed;

	private float ambushAt;

	private Vehicle chaser;

	private readonly List<Kind> bagOfKinds = new List<Kind>();

	private int blip;

	private float stageAt;

	private float endsAt;

	private bool female;

	private bool debtPaid;

	private string first;

	private string nick;

	private string last;

	private string model;

	private float sayUntil;

	public bool Active { get; private set; }

	public string Hint { get; private set; }

	public string Subtitle { get; private set; }

	private string Name
	{
		get
		{
			if (nick == null)
			{
				return first + " " + last;
			}
			return first + " \"" + nick + "\" " + last;
		}
	}

	public StreetMission(GangWar gw)
	{
		this.gw = gw;
	}

	private string L(string key)
	{
		return Loc.T(key).Replace("{name}", first).Replace("{gang}", gw.S.Find(gw.S.MyGangId)?.Name ?? "");
	}

	public string Start()
	{
		if (Active)
		{
			return Loc.T("pw.busy");
		}
		Ped character = Game.Player.Character;
		if (!RoadSpot(character, 180f, 380f, out var pos))
		{
			return Loc.T("pw.noroad");
		}
		female = rnd.Next(100) < 40;
		model = (female ? Females[rnd.Next(Females.Length)] : Males[rnd.Next(Males.Length)]);
		first = (female ? FemaleFirst[rnd.Next(FemaleFirst.Length)] : MaleFirst[rnd.Next(MaleFirst.Length)]);
		last = Last[rnd.Next(Last.Length)];
		nick = ((rnd.NextDouble() < 0.5) ? Nick[rnd.Next(Nick.Length)] : null);
		kind = NextKind();
		stranger = SpawnPed(model, pos);
		if (stranger == null)
		{
			return Loc.T("pw.fail");
		}
		Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, stranger, true);
		stranger.IsInvincible = kind != Kind.Harassed;
		if (kind == Kind.Harassed)
		{
			Function.Call(Hash.TASK_COWER, stranger, -1);
			for (int i = 0; i < 3; i++)
			{
				Ped ped = SpawnPed(Thugs[rnd.Next(Thugs.Length)], pos + new Vector3((float)Math.Cos((double)i * 2.1) * 3f, (float)Math.Sin((double)i * 2.1) * 3f, 0f));
				if (!(ped == null))
				{
					Thug(ped, (i == 0) ? WeaponHash.Pistol : WeaponHash.Bat);
					Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, ped, stranger, -1);
					thugs.Add(ped);
				}
			}
		}
		else
		{
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, stranger, "WORLD_HUMAN_STAND_MOBILE", 0, true);
		}
		blip = Function.Call<int>(Hash.ADD_BLIP_FOR_ENTITY, stranger);
		Function.Call(Hash.SET_BLIP_COLOUR, blip, 5);
		Function.Call(Hash.SET_BLIP_ROUTE, blip, true);
		new Blip(blip).Name = Loc.T("sm.title");
		Active = true;
		stage = Stage.GoMeet;
		endsAt = GSSI.Ui.Ui.Time + 600f;
		Toast.Show(Loc.T("sm.title"), Loc.T("sm.kind." + kind.ToString().ToLowerInvariant()), new Col(242, 197, 17), Loc.T("sm.go"));
		return null;
	}

	private Kind NextKind()
	{
		if (bagOfKinds.Count == 0)
		{
			bagOfKinds.AddRange(from _ in (Kind[])Enum.GetValues(typeof(Kind))
				orderby rnd.Next()
				select _ into k
				where k != kind || !Active
				select k);
		}
		Kind result = bagOfKinds[0];
		bagOfKinds.RemoveAt(0);
		return result;
	}

	private Vehicle ChaseCar(Ped p, float minR, float maxR)
	{
		if (!RoadSpot(p, minR, maxR, out var pos))
		{
			return null;
		}
		OutputArgument outputArgument = new OutputArgument();
		if (Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE, pos.X, pos.Y, pos.Z, outputArgument, 1, 3f, 0f))
		{
			pos = outputArgument.GetResult<Vector3>();
		}
		Model m = new Model(Cars[rnd.Next(Cars.Length)]);
		if (!Spawn.Load(m, 2000))
		{
			return null;
		}
		Vehicle vehicle = Spawn.Vehicle(m, pos + new Vector3(0f, 0f, 0.5f));
		m.MarkAsNoLongerNeeded();
		if (vehicle == null || !vehicle.Exists())
		{
			return null;
		}
		vehicle.IsPersistent = true;
		for (int i = 0; i < 3; i++)
		{
			Ped ped = SpawnPed(Thugs[rnd.Next(Thugs.Length)], pos + new Vector3(0f, 0f, 3f));
			if (!(ped == null))
			{
				Thug(ped, (i == 0) ? WeaponHash.MicroSMG : WeaponHash.Pistol);
				Function.Call(Hash.SET_PED_INTO_VEHICLE, ped, vehicle, i - 1);
				Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 2, true);
				ped.Task.Combat(p);
				thugs.Add(ped);
			}
		}
		return vehicle;
	}

	private bool RoadSpot(Ped p, float minR, float maxR, out Vector3 pos)
	{
		pos = Vector3.Zero;
		for (int i = 0; i < 20; i++)
		{
			double num = rnd.NextDouble() * Math.PI * 2.0;
			float num2 = minR + (float)rnd.NextDouble() * (maxR - minR);
			Vector3 vector = p.Position + new Vector3((float)Math.Cos(num) * num2, (float)Math.Sin(num) * num2, 0f);
			Vector3 vector2 = GangAi.FindGround(new Vector2(vector.X, vector.Y), p.Position.Z);
			if (!(vector2 == Vector3.Zero) && !(Math.Abs(vector2.Z - p.Position.Z) > 40f))
			{
				pos = vector2;
				return true;
			}
		}
		return false;
	}

	private Ped SpawnPed(string name, Vector3 at)
	{
		Model m = new Model(name);
		if (!Spawn.Known(m) || !Spawn.Load(m, 1500))
		{
			return null;
		}
		Ped ped = Spawn.Ped(m, at);
		m.MarkAsNoLongerNeeded();
		if (ped == null || !ped.Exists())
		{
			return null;
		}
		ped.IsPersistent = true;
		return ped;
	}

	private void Thug(Ped t, WeaponHash w)
	{
		if (!groupMade)
		{
			thugGroup = World.AddRelationshipGroup("SOL_THUGS");
			groupMade = true;
		}
		t.RelationshipGroup = thugGroup;
		thugGroup.SetRelationshipBetweenGroups(Game.Player.Character.RelationshipGroup, Relationship.Hate, bidirectionally: true);
		t.Weapons.Give(w, 120, equipNow: true, isAmmoLoaded: true);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, t, 46, true);
		t.AddBlip();
		if (t.AttachedBlip != null)
		{
			t.AttachedBlip.Color = BlipColor.Red;
			t.AttachedBlip.Scale = 0.7f;
		}
	}

	private void Say(string key, float seconds = 4f)
	{
		Subtitle = first + ": " + L(key);
		sayUntil = GSSI.Ui.Ui.Time + seconds;
		if (stranger != null && stranger.Exists())
		{
			stranger.PlayAmbientSpeech("GENERIC_HI");
		}
	}

	private void Route(Vector3 at, int colour, string name)
	{
		if (blip != 0)
		{
			new Blip(blip).Delete();
		}
		blip = BlipReg.Add(Function.Call<int>(Hash.ADD_BLIP_FOR_COORD, at.X, at.Y, at.Z));
		Function.Call(Hash.SET_BLIP_COLOUR, blip, colour);
		Function.Call(Hash.SET_BLIP_ROUTE, blip, true);
		new Blip(blip).Name = name;
	}

	private void RouteTo(Entity e, int colour, string name)
	{
		if (blip != 0)
		{
			new Blip(blip).Delete();
		}
		blip = Function.Call<int>(Hash.ADD_BLIP_FOR_ENTITY, e);
		Function.Call(Hash.SET_BLIP_COLOUR, blip, colour);
		Function.Call(Hash.SET_BLIP_ROUTE, blip, true);
		new Blip(blip).Name = name;
	}

	public void Tick()
	{
		Hint = null;
		if (GSSI.Ui.Ui.Time > sayUntil)
		{
			Subtitle = null;
		}
		if (!Active)
		{
			return;
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return;
		}
		if (character.IsDead)
		{
			Finish(success: false, Loc.T("act.dead"));
			return;
		}
		if (stranger == null || !stranger.Exists() || stranger.IsDead)
		{
			Finish(success: false, Loc.T("sm.fail.dead"));
			return;
		}
		if (GSSI.Ui.Ui.Time > endsAt)
		{
			Finish(success: false, Loc.T("act.timeout"));
			return;
		}
		float num = stranger.Position.DistanceTo(character.Position);
		switch (stage)
		{
		case Stage.GoMeet:
			Hint = string.Format("{0}: {1:0} m", Loc.T("sm.title"), num);
			if (kind == Kind.Harassed)
			{
				if (num < 45f)
				{
					foreach (Ped item in thugs.Where((Ped t) => t.Exists() && !t.IsDead && !t.IsInCombat))
					{
						item.Task.Combat(character);
					}
				}
				if (thugs.Any((Ped t) => t.Exists() && !t.IsDead))
				{
					if (num < 45f)
					{
						Hint = Loc.T("sm.harassed.fight");
					}
					break;
				}
			}
			if (!(num > 6f))
			{
				stranger.IsInvincible = false;
				Function.Call(Hash.CLEAR_PED_TASKS, stranger);
				Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, stranger, character, 2000);
				Say("sm." + kind.ToString().ToLowerInvariant() + ".intro", 6f);
				stage = Stage.Intro;
				stageAt = GSSI.Ui.Ui.Time;
			}
			break;
		case Stage.Intro:
			if (!(GSSI.Ui.Ui.Time - stageAt < 5f))
			{
				BeginTask(character);
			}
			break;
		case Stage.Task:
			TickTask(character, num);
			break;
		case Stage.Return:
			Hint = string.Format("{0} {1}: {2:0} m", Loc.T("sm.return"), first, num);
			if (num < 8f && (kind != Kind.CarBack || (car != null && car.Exists() && car.Position.DistanceTo(stranger.Position) < 15f)) && (kind != Kind.Ambush || thugs.All((Ped t) => !t.Exists() || t.IsDead)))
			{
				Function.Call(Hash.CLEAR_PED_TASKS, stranger);
				Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, stranger, character, 2000);
				Say("sm.outro", 5f);
				stage = Stage.Outro;
				stageAt = GSSI.Ui.Ui.Time;
			}
			break;
		case Stage.Outro:
			if (!(GSSI.Ui.Ui.Time - stageAt < 4f))
			{
				Finish(success: true, null);
			}
			break;
		}
	}

	private void BeginTask(Ped p)
	{
		stage = Stage.Task;
		stageAt = GSSI.Ui.Ui.Time;
		switch (kind)
		{
		case Kind.Harassed:
			stage = Stage.Return;
			break;
		case Kind.CarBack:
		{
			if (!RoadSpot(p, 250f, 450f, out var pos3))
			{
				Finish(success: false, Loc.T("pw.noroad"));
				break;
			}
			Model m2 = new Model(Cars[rnd.Next(Cars.Length)]);
			if (!Spawn.Load(m2, 2000))
			{
				Finish(success: false, Loc.T("pw.fail"));
				break;
			}
			car = Spawn.Vehicle(m2, pos3, (float)rnd.NextDouble() * 360f);
			m2.MarkAsNoLongerNeeded();
			if (car == null)
			{
				Finish(success: false, Loc.T("pw.fail"));
				break;
			}
			car.IsPersistent = true;
			for (int i = 0; i < 2; i++)
			{
				Ped ped = SpawnPed(Thugs[rnd.Next(Thugs.Length)], pos3 + new Vector3((i == 0) ? 3f : (-3f), 2f, 0f));
				if (!(ped == null))
				{
					Thug(ped, WeaponHash.Pistol);
					Function.Call(Hash.TASK_GUARD_CURRENT_POSITION, ped, 8f, 8f, true);
					thugs.Add(ped);
				}
			}
			RouteTo(car, 5, Loc.T("sm.carback.car"));
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, stranger, "WORLD_HUMAN_STAND_IMPATIENT", 0, true);
			break;
		}
		case Kind.Debtor:
		{
			if (!RoadSpot(p, 200f, 380f, out var pos))
			{
				Finish(success: false, Loc.T("pw.noroad"));
				break;
			}
			target = SpawnPed(Males[rnd.Next(Males.Length)], pos);
			if (target == null)
			{
				Finish(success: false, Loc.T("pw.fail"));
				break;
			}
			Function.Call(Hash.TASK_WANDER_IN_AREA, target, pos.X, pos.Y, pos.Z, 20f, 2f, 5f);
			RouteTo(target, 1, Loc.T("sm.debtor.target"));
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, stranger, "WORLD_HUMAN_SMOKING", 0, true);
			debtPaid = false;
			break;
		}
		case Kind.Ride:
		{
			if (!RoadSpot(p, 600f, 1000f, out dest))
			{
				Finish(success: false, Loc.T("pw.noroad"));
				break;
			}
			OutputArgument outputArgument = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE, dest.X, dest.Y, dest.Z, outputArgument, 1, 3f, 0f))
			{
				dest = outputArgument.GetResult<Vector3>();
			}
			stranger.IsInvincible = true;
			if (p.IsInVehicle())
			{
				Function.Call(Hash.TASK_ENTER_VEHICLE, stranger, p.CurrentVehicle, 10000, 0, 2f, 1, 0);
			}
			else
			{
				p.PedGroup.Add(stranger, leader: false);
			}
			Route(dest, 5, Loc.T("sm.ride.dest"));
			chaser = null;
			break;
		}
		case Kind.Bag:
		{
			if (!RoadSpot(p, 200f, 400f, out var pos2))
			{
				Finish(success: false, Loc.T("pw.noroad"));
				break;
			}
			Model m = new Model("prop_cs_heist_bag_02");
			if (!Spawn.Load(m, 2000))
			{
				Finish(success: false, Loc.T("pw.fail"));
				break;
			}
			bag = Spawn.Prop(m, pos2 + new Vector3(0f, 0f, 0.5f), dynamic: true, placeOnGround: true);
			m.MarkAsNoLongerNeeded();
			if (bag == null)
			{
				Finish(success: false, Loc.T("pw.fail"));
				break;
			}
			bag.IsPersistent = true;
			hasBag = false;
			dest = pos2;
			Route(pos2, 5, Loc.T("sm.bag.bag"));
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, stranger, "WORLD_HUMAN_STAND_IMPATIENT", 0, true);
			break;
		}
		case Kind.Ambush:
		{
			double num = rnd.NextDouble() * Math.PI * 2.0;
			Vector3 vector = stranger.Position + new Vector3((float)Math.Cos(num) * 40f, (float)Math.Sin(num) * 40f, 0f);
			Vector3 vector2 = GangAi.FindGround(new Vector2(vector.X, vector.Y), stranger.Position.Z);
			dest = ((vector2 != Vector3.Zero) ? vector2 : stranger.Position);
			Function.Call(Hash.TASK_GO_TO_COORD_ANY_MEANS, stranger, dest.X, dest.Y, dest.Z, 1f, 0, false, 786603, 0f);
			RouteTo(stranger, 5, first);
			ambushed = false;
			break;
		}
		case Kind.Cops:
			if (blip != 0)
			{
				new Blip(blip).Delete();
				blip = 0;
			}
			Game.Player.WantedLevel = 2;
			stranger.IsInvincible = true;
			if (p.IsInVehicle())
			{
				Function.Call(Hash.TASK_ENTER_VEHICLE, stranger, p.CurrentVehicle, 10000, 0, 2f, 1, 0);
			}
			else
			{
				p.PedGroup.Add(stranger, leader: false);
			}
			break;
		}
	}

	private void TickTask(Ped p, float d)
	{
		switch (kind)
		{
		case Kind.CarBack:
			if (car == null || !car.Exists() || car.IsDead)
			{
				Finish(success: false, Loc.T("sm.fail.car"));
				break;
			}
			Hint = (p.IsInVehicle(car) ? Loc.T("sm.carback.drive") : Loc.T("sm.carback.get"));
			if (p.IsInVehicle(car))
			{
				RouteTo(stranger, 5, first);
				stage = Stage.Return;
			}
			break;
		case Kind.Debtor:
		{
			if (target == null || !target.Exists() || target.IsDead)
			{
				Finish(success: false, Loc.T("sm.fail.debtor"));
				break;
			}
			float num6 = target.Position.DistanceTo(p.Position);
			Hint = ((num6 > 15f) ? string.Format("{0}: {1:0} m", Loc.T("sm.debtor.find"), num6) : Loc.T("sm.debtor.press"));
			bool num7 = num6 < 15f && Game.Player.IsAiming && Game.Player.TargetedEntity != null && Game.Player.TargetedEntity.Handle == target.Handle;
			bool flag = Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, target, p, true);
			if (!num7 && !flag)
			{
				stageAt = GSSI.Ui.Ui.Time;
			}
			else if (!(GSSI.Ui.Ui.Time - stageAt < 2f) || flag)
			{
				debtPaid = true;
				Wallet.Money += 1500;
				target.PlayAmbientSpeech("GENERIC_FRIGHTENED_HIGH");
				Function.Call(Hash.TASK_SMART_FLEE_PED, target, p, 200f, -1, false, false);
				target.AttachedBlip?.Delete();
				target.MarkAsNoLongerNeeded();
				target = null;
				Toast.Show(Loc.T("sm.title"), "+$1,500", new Col(110, 210, 120), Loc.T("sm.debtor.paid"));
				RouteTo(stranger, 5, first);
				stage = Stage.Return;
			}
			break;
		}
		case Kind.Ride:
		{
			if (d > 80f)
			{
				Finish(success: false, Loc.T("sm.fail.lost"));
				break;
			}
			Vehicle currentVehicle = p.CurrentVehicle;
			if (currentVehicle == null)
			{
				if (!p.PedGroup.Contains(stranger))
				{
					p.PedGroup.Add(stranger, leader: false);
				}
				Hint = Loc.T("sm.ride.car");
				break;
			}
			if (!stranger.IsInVehicle(currentVehicle))
			{
				if (GSSI.Ui.Ui.Time - stageAt > 3f)
				{
					stageAt = GSSI.Ui.Ui.Time;
					Function.Call(Hash.TASK_ENTER_VEHICLE, stranger, currentVehicle, 10000, 0, 2f, 1, 0);
				}
				Hint = Loc.T("sm.ride.wait");
				break;
			}
			if (chaser == null && currentVehicle.Speed > 8f)
			{
				chaser = ChaseCar(p, 120f, 200f);
				if (chaser != null)
				{
					Say("sm.ride.chased");
				}
			}
			float num = dest.DistanceTo(p.Position);
			Hint = string.Format("{0}: {1:0} m", Loc.T("sm.ride.drive"), num);
			if (!(num > 12f))
			{
				if (p.PedGroup.Contains(stranger))
				{
					p.PedGroup.Remove(stranger);
				}
				stranger.IsInvincible = false;
				Function.Call(Hash.TASK_LEAVE_VEHICLE, stranger, currentVehicle, 0);
				Say("sm.outro", 5f);
				stage = Stage.Outro;
				stageAt = GSSI.Ui.Ui.Time;
			}
			break;
		}
		case Kind.Bag:
		{
			if (hasBag)
			{
				break;
			}
			if (bag == null || !bag.Exists())
			{
				Finish(success: false, Loc.T("pw.fail"));
				break;
			}
			float num5 = bag.Position.DistanceTo(p.Position);
			Hint = string.Format("{0}: {1:0} m", Loc.T("sm.bag.find"), num5);
			if (!(num5 > 2f) && !p.IsInVehicle())
			{
				bag.Delete();
				bag = null;
				hasBag = true;
				Toast.Show(Loc.T("sm.title"), Loc.T("sm.bag.got"), new Col(242, 197, 17), Loc.T("sm.bag.rivals"));
				chaser = ChaseCar(p, 70f, 130f);
				RouteTo(stranger, 5, first);
				stage = Stage.Return;
			}
			break;
		}
		case Kind.Ambush:
			if (!ambushed)
			{
				Hint = Loc.T("sm.ambush.cover");
				if (stranger.Position.DistanceTo(dest) > 4f && GSSI.Ui.Ui.Time - stageAt < 25f)
				{
					break;
				}
				ambushed = true;
				Function.Call(Hash.TASK_COWER, stranger, -1);
				double num2 = rnd.NextDouble() * Math.PI * 2.0;
				for (int i = 0; i < 3; i++)
				{
					double num3 = num2 + (double)(i - 1) * 0.35;
					float num4 = 50f + (float)rnd.NextDouble() * 15f;
					Vector3 vector = GangAi.FindGround(new Vector2(dest.X + (float)Math.Cos(num3) * num4, dest.Y + (float)Math.Sin(num3) * num4), dest.Z);
					if (!(vector == Vector3.Zero))
					{
						Ped ped = SpawnPed(Thugs[rnd.Next(Thugs.Length)], vector);
						if (!(ped == null))
						{
							Thug(ped, (i == 2) ? WeaponHash.Bat : WeaponHash.Pistol);
							Function.Call(Hash.SET_PED_ACCURACY, ped, 15);
							Function.Call(Hash.SET_PED_SHOOT_RATE, ped, 40);
							Function.Call(Hash.TASK_GO_TO_ENTITY, ped, stranger, -1, 20f, 2f, 0f, 0);
							thugs.Add(ped);
						}
					}
				}
				ambushAt = GSSI.Ui.Ui.Time;
				Say("sm.ambush.setup");
				break;
			}
			Hint = Loc.T("sm.ambush.fight");
			foreach (Ped item in thugs.Where((Ped t) => t.Exists() && !t.IsDead && !t.IsInCombat))
			{
				if (GSSI.Ui.Ui.Time - ambushAt > 6f || item.Position.DistanceTo(stranger.Position) < 22f || Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, item, p, true))
				{
					item.Task.Combat((rnd.Next(2) == 0) ? stranger : p);
				}
			}
			if (!thugs.Any((Ped t) => t.Exists() && !t.IsDead))
			{
				stage = Stage.Return;
			}
			break;
		case Kind.Cops:
			if (d > 80f)
			{
				Finish(success: false, Loc.T("sm.fail.lost"));
				break;
			}
			if (!p.IsInVehicle() && !p.PedGroup.Contains(stranger))
			{
				p.PedGroup.Add(stranger, leader: false);
			}
			if (p.IsInVehicle() && !stranger.IsInVehicle() && GSSI.Ui.Ui.Time - stageAt > 3f)
			{
				stageAt = GSSI.Ui.Ui.Time;
				Function.Call(Hash.TASK_ENTER_VEHICLE, stranger, p.CurrentVehicle, 10000, 0, 2f, 1, 0);
			}
			Hint = Loc.T("sm.cops.lose");
			if (Game.Player.WantedLevel <= 0)
			{
				if (p.PedGroup.Contains(stranger))
				{
					p.PedGroup.Remove(stranger);
				}
				stranger.IsInvincible = false;
				stage = Stage.Return;
			}
			break;
		}
	}

	private void Finish(bool success, string why)
	{
		Active = false;
		if (blip != 0)
		{
			new Blip(blip).Delete();
			blip = 0;
		}
		foreach (Ped thug in thugs)
		{
			if (thug.Exists())
			{
				thug.AttachedBlip?.Delete();
				thug.MarkAsNoLongerNeeded();
			}
		}
		thugs.Clear();
		if (target != null && target.Exists())
		{
			target.AttachedBlip?.Delete();
			target.MarkAsNoLongerNeeded();
		}
		target = null;
		if (car != null && car.Exists())
		{
			car.MarkAsNoLongerNeeded();
		}
		car = null;
		if (chaser != null && chaser.Exists())
		{
			chaser.MarkAsNoLongerNeeded();
		}
		chaser = null;
		if (bag != null && bag.Exists())
		{
			bag.Delete();
		}
		bag = null;
		Ped character = Game.Player.Character;
		if (!success)
		{
			if (stranger != null && stranger.Exists())
			{
				if (character != null && character.PedGroup.Contains(stranger))
				{
					character.PedGroup.Remove(stranger);
				}
				stranger.IsInvincible = false;
				stranger.MarkAsNoLongerNeeded();
			}
			stranger = null;
			Toast.Show(Loc.T("sm.title"), Loc.T("sm.failed"), Theme.Accent, why);
			return;
		}
		string perk = Crew.Perks[rnd.Next(Crew.Perks.Length)];
		Friend friend = gw.Crew.NewUnique(model, female, first, nick, last, perk, Crew.LookOf(stranger));
		Gang gang = gw.S.Find(gw.S.MyGangId);
		stranger.IsInvincible = false;
		Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, stranger, false);
		if (gang != null)
		{
			gw.Ai.SetupGangPed(stranger, gang, keepLook: true);
		}
		if (!gw.Ai.AddCompanion(stranger, character, friend.Id))
		{
			Toast.Show(Loc.T("sm.joined"), Name, new Col(242, 197, 17), Loc.T("sm.joined.later"));
			stranger.MarkAsNoLongerNeeded();
		}
		gw.Politics.AddAuthority(1f);
		gw.Politics.Chronicle(Loc.T("sm.joined") + ": " + Name, 15910161);
		Stats.Add("sm.k." + kind.ToString().ToLowerInvariant(), 1L);
		Stats.Max("sm.kinds", Enum.GetNames(typeof(Kind)).Count((string k) => Stats.Get("sm.k." + k.ToLowerInvariant()) > 0));
		stranger = null;
	}

	public void Shutdown()
	{
		if (Active)
		{
			Finish(success: false, Loc.T("act.cancelled"));
		}
	}
}
