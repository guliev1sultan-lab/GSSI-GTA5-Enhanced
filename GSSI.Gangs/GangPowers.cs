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

public class GangPowers
{
	private class Job
	{
		public string Kind;

		public int Stage;

		public float StageAt;

		public float Deadline;

		public Ped Ped;

		public readonly List<Ped> Peds = new List<Ped>();

		public Vehicle Car;

		public readonly List<Vehicle> Cars = new List<Vehicle>();

		public string Model;

		public Vector3 Target;

		public int Blip;
	}

	public static readonly PowerDef[] Defs = new PowerDef[14]
	{
		new PowerDef
		{
			Id = "friend",
			Authority = 0,
			Cooldown = 15
		},
		new PowerDef
		{
			Id = "car",
			Authority = 10,
			Cooldown = 15
		},
		new PowerDef
		{
			Id = "street",
			Authority = 10,
			Cooldown = 180
		},
		new PowerDef
		{
			Id = "live",
			Authority = 10,
			Cooldown = 30
		},
		new PowerDef
		{
			Id = "squad",
			Authority = 18,
			Cooldown = 15
		},
		new PowerDef
		{
			Id = "smuggle",
			Authority = 26,
			Cooldown = 15
		},
		new PowerDef
		{
			Id = "stash",
			Authority = 34,
			Cooldown = 360
		},
		new PowerDef
		{
			Id = "drugs",
			Authority = 42,
			Cooldown = 120
		},
		new PowerDef
		{
			Id = "cops",
			Authority = 50,
			Cooldown = 120
		},
		new PowerDef
		{
			Id = "heli",
			Authority = 58,
			Cooldown = 60
		},
		new PowerDef
		{
			Id = "plane",
			Authority = 66,
			Cooldown = 60
		},
		new PowerDef
		{
			Id = "motorcade",
			Authority = 74,
			Cooldown = 240
		},
		new PowerDef
		{
			Id = "strike",
			Authority = 85,
			Cooldown = 60
		},
		new PowerDef
		{
			Id = "army",
			Authority = 95,
			Cooldown = 240
		}
	};

	private static readonly string[] Helis = new string[7] { "frogger", "maverick", "swift", "supervolito", "volatus", "buzzard2", "havok" };

	private static readonly string[] Planes = new string[7] { "cuban800", "duster", "mammatus", "velum2", "vestra", "stunt", "dodo" };

	private static readonly string[] Drugs = new string[10] { "weed_bag", "weed_brick", "coke_baggie", "coke_brick", "meth_bag", "meth_crystal", "heroin", "ecstasy", "lean", "crack" };

	private const int DriveStyle = 786603;

	private const int RushStyle = 786468;

	private readonly GangWar gw;

	private readonly ItemsFeature items;

	private readonly Random rnd = new Random();

	public Func<bool> MenuOpen = () => false;

	private readonly List<Job> jobs = new List<Job>();

	private readonly List<(Vector3 at, float when)> strikeQueue = new List<(Vector3, float)>();

	private const float StrikeView = 450f;

	private const int ExpCar = 7;

	private const int ExpPlane = 8;

	private const int ExpTanker = 31;

	private const int ExpBlimp = 29;

	private const int ExpBombWide = 60;

	private const int ExpOrbital = 59;

	private static readonly int StrikeRocket = Game.GenerateHash("WEAPON_AIRSTRIKE_ROCKET");

	private readonly List<(int fire, float until)> strikeFires = new List<(int, float)>();

	private readonly List<(Vector3 at, float latest)> strikeFalling = new List<(Vector3, float)>();

	private static readonly string[] Soldiers = new string[3] { "s_m_y_marine_01", "s_m_y_marine_03", "s_m_m_marine_01" };

	private static readonly WeaponHash[] ArmyGuns = new WeaponHash[4]
	{
		WeaponHash.CarbineRifle,
		WeaponHash.SpecialCarbine,
		WeaponHash.CombatMG,
		WeaponHash.AssaultRifle
	};

	private const float ArmyLeash = 500f;

	private int lastAnnounced = -1;

	private Settings S => gw.S;

	private PoliticsData D => gw.Politics.D;

	private Gang MyGang => S.Find(S.MyGangId);

	private float Now => S.PlayTime;

	public string Hint { get; private set; }

	public string Prompt { get; private set; }

	public int StashPayout
	{
		get
		{
			int num = Math.Max(100, S.StashCash);
			int num2 = ((!string.IsNullOrEmpty(S.MyGangId)) ? gw.Map.DistrictsOf(S.MyGangId, S).Count : 0);
			return Math.Max(num * 10, Math.Min(num * 75, num * num2));
		}
	}

	public GangPowers(GangWar gw, ItemsFeature items)
	{
		this.gw = gw;
		this.items = items;
	}

	public int AuthorityFor(string id)
	{
		if (!S.PowerAuthority.TryGetValue(id, out var value))
		{
			return 0;
		}
		return value;
	}

	public int CooldownMinutes(string id)
	{
		if (!S.PowerCooldown.TryGetValue(id, out var value))
		{
			return 15;
		}
		return value;
	}

	public float CooldownLeft(string id)
	{
		if (!D.PowerLast.TryGetValue(id, out var value))
		{
			return 0f;
		}
		return Math.Max(0f, value + (float)CooldownMinutes(id) * 60f - Now);
	}

	public bool Unlocked(string id)
	{
		return D.UnlockLevel >= (float)AuthorityFor(id);
	}

	private bool Busy(string id)
	{
		return jobs.Any((Job j) => j.Kind == id);
	}

	public string CantUse(string id)
	{
		if (!gw.Enabled || !gw.Map.Loaded)
		{
			return Loc.T("gw.offhint");
		}
		if (MyGang == null)
		{
			return Loc.T("gw.pickgang");
		}
		if (!Unlocked(id))
		{
			return string.Format("{0} {1}", Loc.T("pol.authority"), AuthorityFor(id));
		}
		float num = CooldownLeft(id);
		if (num > 0f)
		{
			return FormatLeft(num);
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists() || character.IsDead)
		{
			return Loc.T("use.busy");
		}
		if (gw.Possession.Active)
		{
			return Loc.T("act.busy");
		}
		if (Busy(id))
		{
			return Loc.T("pw.busy");
		}
		switch (id)
		{
		case "friend":
			if (gw.Ai.CompanionCount >= gw.Crew.MaxActive)
			{
				return string.Format("{0} {1}/{2}", Loc.T("gw.crewfull"), gw.Ai.CompanionCount, gw.Crew.MaxActive);
			}
			break;
		case "car":
			if (MyGang.Vehicles.Count == 0)
			{
				return Loc.T("pw.nocars");
			}
			break;
		case "street":
			if (gw.Street.Active || gw.Missions.Active.HasValue)
			{
				return Loc.T("act.busy");
			}
			break;
		case "live":
			if (LiveStream.Live)
			{
				return Loc.T("pw.busy");
			}
			break;
		case "smuggle":
			if (items.Traders.State != 0)
			{
				return Loc.T("pw.traderbusy");
			}
			break;
		case "cops":
			if (Game.Player.WantedLevel == 0)
			{
				return Loc.T("pw.nowanted");
			}
			break;
		case "heli":
		case "plane":
			if (character.IsInVehicle())
			{
				return Loc.T("pw.outcar");
			}
			break;
		}
		return null;
	}

	public static string FormatLeft(float seconds)
	{
		int num = (int)Math.Ceiling(seconds / 60f);
		if (num < 60)
		{
			return string.Format("{0} {1}", num, Loc.T("set.min"));
		}
		return string.Format("{0} {1} {2} {3}", num / 60, Loc.T("pw.h"), num % 60, Loc.T("set.min"));
	}

	private void Used(string id)
	{
		D.PowerLast[id] = Now;
		gw.Politics.Save();
		Stats.Add("powers", 1L);
		if (id == "motorcade")
		{
			Stats.Add("motorcades", 1L);
		}
		if (id == "heli" || id == "plane")
		{
			Stats.Add("aircraft", 1L);
		}
		if (id == "strike")
		{
			Stats.Add("strikes", 1L);
		}
		if (id == "live")
		{
			Stats.Add("stream.started", 1L);
		}
		if (id == "army")
		{
			Stats.Add("armycalls", 1L);
		}
	}

	public string Use(string id, string arg = null)
	{
		string text = CantUse(id);
		if (text != null)
		{
			return text;
		}
		Ped character = Game.Player.Character;
		Gang myGang = MyGang;
		gw.Ai.SetAttitude(myGang.Id, Relationship.Respect);
		switch (id)
		{
		case "friend":
			text = OnFoot(id, character, myGang, 1);
			break;
		case "street":
			text = gw.Street.Start();
			break;
		case "live":
			LiveStream.Start((float)Math.Max(1, S.LiveMinutes) * 60f);
			Toast.Show(Loc.T("pw.live"), myGang.Name, new Col(145, 70, 255), string.Format("{0} {1}", Math.Max(1, S.LiveMinutes), Loc.T("set.min")));
			break;
		case "car":
			text = CarDelivery(character, myGang, arg ?? myGang.Vehicles[rnd.Next(myGang.Vehicles.Count)]);
			break;
		case "squad":
			jobs.Add(new Job
			{
				Kind = id,
				StageAt = GSSI.Ui.Ui.Time + (float)S.SquadDelay
			});
			Toast.Show(Loc.T("pw.squad"), myGang.Name, Col.Rgb(myGang.Color), string.Format("{0} {1} {2}", Loc.T("pw.squad.eta"), S.SquadDelay, Loc.T("hud.sec")));
			break;
		case "smuggle":
			text = OnFoot(id, character, myGang, 1);
			break;
		case "stash":
		{
			int stashPayout = StashPayout;
			Wallet.Money += stashPayout;
			Gfx.Sound("PURCHASE", "HUD_LIQUOR_STORE_SOUNDSET");
			Toast.Show(Loc.T("pw.stash"), $"+${stashPayout:N0}", new Col(110, 210, 120), string.Format("{0} {1}", gw.Map.DistrictsOf(S.MyGangId, S).Count, Loc.T("pw.stash.districts")));
			break;
		}
		case "drugs":
			text = OnFoot(id, character, myGang, 1);
			break;
		case "cops":
			Function.Call(Hash.CLEAR_PLAYER_WANTED_LEVEL, Game.Player);
			Game.Player.WantedLevel = 0;
			Toast.Show(Loc.T("pw.cops"), myGang.Name, Col.Rgb(myGang.Color), Loc.T("pw.cops.done"));
			break;
		case "heli":
			text = Aircraft(character, myGang, Helis, plane: false);
			break;
		case "plane":
			text = Aircraft(character, myGang, Planes, plane: true);
			break;
		case "motorcade":
			text = Motorcade(character, myGang);
			break;
		case "strike":
		{
			text = Strike(character, int.TryParse(arg, out var result) ? result : 0);
			break;
		}
		case "army":
			text = Army(character, myGang);
			break;
		default:
			return null;
		}
		if (text == null)
		{
			Used(id);
		}
		return text;
	}

	private bool RoadSpot(Ped p, float minR, float maxR, out Vector3 pos, out float heading)
	{
		pos = Vector3.Zero;
		heading = 0f;
		for (int i = 0; i < 20; i++)
		{
			double num = rnd.NextDouble() * Math.PI * 2.0;
			float num2 = minR + (float)rnd.NextDouble() * (maxR - minR);
			Vector3 vector = p.Position + new Vector3((float)Math.Cos(num) * num2, (float)Math.Sin(num) * num2, 0f);
			OutputArgument outputArgument = new OutputArgument();
			OutputArgument outputArgument2 = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, vector.X, vector.Y, vector.Z, outputArgument, outputArgument2, 1, 3f, 0f))
			{
				Vector3 result = outputArgument.GetResult<Vector3>();
				if (!(result.DistanceTo(p.Position) < minR * 0.6f) && !(Math.Abs(result.Z - p.Position.Z) > 30f) && (i >= 14 || !Function.Call<bool>(Hash.IS_SPHERE_VISIBLE, result.X, result.Y, result.Z, 2f)))
				{
					pos = result + new Vector3(0f, 0f, 0.5f);
					heading = outputArgument2.GetResult<float>();
					return true;
				}
			}
		}
		return false;
	}

	private Ped GangPed(Gang g, Vector3 pos)
	{
		Ped ped = gw.Ai.SpawnGangPed(g, pos);
		if (ped == null)
		{
			return null;
		}
		Function.Call(Hash.SET_PED_CAN_BE_TARGETTED_BY_PLAYER, ped, Game.Player, false);
		return ped;
	}

	private Vehicle PaintedVehicle(string model, Vector3 pos, float heading, Gang g)
	{
		Model m = ModelCatalog.ToModel(model);
		if (!Spawn.Known(m) || !Spawn.Load(m, 2000))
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
		Function.Call(Hash.SET_VEHICLE_CUSTOM_PRIMARY_COLOUR, vehicle, g.R, g.G, g.B);
		Function.Call(Hash.SET_VEHICLE_CUSTOM_SECONDARY_COLOUR, vehicle, g.R / 3, g.G / 3, g.B / 3);
		Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, vehicle, 5f);
		return vehicle;
	}

	private static int CoordBlip(Vector3 at, int sprite, int colour, string name)
	{
		int num = BlipReg.Add(Function.Call<int>(Hash.ADD_BLIP_FOR_COORD, at.X, at.Y, at.Z));
		Function.Call(Hash.SET_BLIP_SPRITE, num, sprite);
		Function.Call(Hash.SET_BLIP_COLOUR, num, colour);
		new Blip(num).Name = name;
		return num;
	}

	private static void Release(Entity e)
	{
		if (!(e == null) && e.Exists())
		{
			e.AttachedBlip?.Delete();
			e.MarkAsNoLongerNeeded();
		}
	}

	private static void SendAway(Ped ped, bool run)
	{
		if (ped == null || !ped.Exists() || ped.IsDead)
		{
			Release(ped);
			return;
		}
		Function.Call(Hash.CLEAR_PED_TASKS, ped);
		Vector3 vector = ped.Position + ped.ForwardVector * -60f;
		Function.Call(Hash.TASK_GO_STRAIGHT_TO_COORD, ped, vector.X, vector.Y, vector.Z, run ? 3f : 1.2f, 30000, 0f, 0f);
		ped.AttachedBlip?.Delete();
		ped.MarkAsNoLongerNeeded();
	}

	private bool PlayAnim(Ped ped, string dict, string name, int flags, int ms = -1)
	{
		Function.Call(Hash.REQUEST_ANIM_DICT, dict);
		if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict))
		{
			return false;
		}
		Function.Call(Hash.TASK_PLAY_ANIM, ped, dict, name, 4f, -4f, ms, flags, 0f, false, false, false);
		return true;
	}

	private string OnFoot(string kind, Ped p, Gang g, int count)
	{
		if (!RoadSpot(p, 45f, 80f, out var pos, out var _))
		{
			pos = p.Position - p.ForwardVector * 40f;
		}
		pos = GangAi.FindGround(new Vector2(pos.X, pos.Y), p.Position.Z);
		if (pos == Vector3.Zero)
		{
			pos = p.Position - p.ForwardVector * 40f;
		}
		Ped ped = GangPed(g, pos);
		if (ped == null)
		{
			return Loc.T("pw.fail");
		}
		ped.AddBlip();
		if (ped.AttachedBlip != null)
		{
			GssiLife.OwnBlip.People(ped.AttachedBlip);
			ped.AttachedBlip.Name = Loc.T("pw." + kind);
		}
		Function.Call(Hash.TASK_GO_TO_ENTITY, ped, p, -1, 2.5f, 2.5f, 0f, 0);
		jobs.Add(new Job
		{
			Kind = kind,
			Ped = ped,
			StageAt = GSSI.Ui.Ui.Time,
			Deadline = GSSI.Ui.Ui.Time + 120f
		});
		Toast.Show(Loc.T("pw." + kind), g.Name, Col.Rgb(g.Color), Loc.T("pw.onway"));
		return null;
	}

	private void TickOnFoot(Job j, Ped p)
	{
		if (j.Ped == null || !j.Ped.Exists() || j.Ped.IsDead)
		{
			Finish(j);
			return;
		}
		float num = j.Ped.Position.DistanceTo(p.Position);
		if (j.Stage == 0)
		{
			if (GSSI.Ui.Ui.Time > j.Deadline)
			{
				j.Ped.Position = p.Position - p.ForwardVector * 3f;
				num = 3f;
			}
			else if (GSSI.Ui.Ui.Time - j.StageAt > 3f && num > 3.5f)
			{
				j.StageAt = GSSI.Ui.Ui.Time;
				Function.Call(Hash.TASK_GO_TO_ENTITY, j.Ped, p, -1, 2.5f, (num > 25f) ? 3f : 2f, 0f, 0);
			}
			Hint = string.Format("{0}: {1:0} m", Loc.T("pw." + j.Kind), num);
			if (num > 4f)
			{
				return;
			}
			Function.Call(Hash.CLEAR_PED_TASKS, j.Ped);
			Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, j.Ped, p, 1500);
			j.Stage = 1;
			j.StageAt = GSSI.Ui.Ui.Time;
			switch (j.Kind)
			{
			case "friend":
				j.Ped.AttachedBlip?.Delete();
				if (!gw.Ai.AddCompanion(j.Ped, p))
				{
					SendAway(j.Ped, run: false);
				}
				else
				{
					Toast.Show(Loc.T("pw.friend"), Loc.T("pw.friend.done"), new Col(80, 160, 255));
				}
				j.Ped = null;
				Finish(j);
				break;
			case "smuggle":
				if (!items.Traders.StartRemote(j.Ped, "Gang courier", "Связной банды"))
				{
					SendAway(j.Ped, run: true);
					j.Ped = null;
					Finish(j);
				}
				else
				{
					j.Deadline = GSSI.Ui.Ui.Time + 300f;
					Toast.Show(Loc.T("pw.smuggle"), Loc.T("pw.smuggle.here"), new Col(80, 200, 100));
				}
				break;
			case "drugs":
				PlayAnim(j.Ped, "mp_common", "givetake1_a", 0, 2500);
				PlayAnim(p, "mp_common", "givetake1_b", 0, 2500);
				break;
			}
			return;
		}
		string kind = j.Kind;
		if (!(kind == "smuggle"))
		{
			if (!(kind == "drugs") || GSSI.Ui.Ui.Time - j.StageAt < 2.6f)
			{
				return;
			}
			int num2 = rnd.Next(Math.Max(5, S.DrugsMax * 3 / 5), Math.Max(6, S.DrugsMax + 1));
			Dictionary<string, int> dictionary = new Dictionary<string, int>();
			for (int i = 0; i < num2; i++)
			{
				string text = Drugs[rnd.Next(Drugs.Length)];
				if (ItemCatalog.Get(text) != null)
				{
					items.Inv.Add(text);
					dictionary[text] = ((!dictionary.TryGetValue(text, out var value)) ? 1 : (value + 1));
				}
			}
			Toast.Show(Loc.T("pw.drugs"), string.Format("+{0} {1}", dictionary.Values.Sum(), Loc.T("pw.drugs.items")), new Col(80, 200, 100), string.Join(", ", dictionary.Select((KeyValuePair<string, int> kv) => $"{ItemCatalog.Get(kv.Key)?.Name} x{kv.Value}").Take(4)));
			SendAway(j.Ped, run: false);
			j.Ped = null;
			Finish(j);
		}
		else
		{
			bool flag = items.Traders.RemoteDeals > 0 && !MenuOpen();
			bool flag2 = num > 30f || GSSI.Ui.Ui.Time > j.Deadline || !items.Traders.Remote;
			Hint = Loc.T("pw.smuggle.hint");
			if (j.Stage == 1 && (flag || flag2))
			{
				items.Traders.EndRemote();
				PlayAnim(j.Ped, "pickup_object", "pickup_low", 0, 1500);
				j.Stage = 2;
				j.StageAt = GSSI.Ui.Ui.Time;
			}
			else if (j.Stage == 2 && GSSI.Ui.Ui.Time - j.StageAt > 1.6f)
			{
				SendAway(j.Ped, run: true);
				j.Ped = null;
				Finish(j);
			}
		}
	}

	private string CarDelivery(Ped p, Gang g, string model)
	{
		if (!RoadSpot(p, 120f, 220f, out var pos, out var heading))
		{
			return Loc.T("pw.noroad");
		}
		Vehicle vehicle = PaintedVehicle(model, pos, heading, g);
		if (vehicle == null)
		{
			return Loc.T("pw.fail");
		}
		Ped ped = Spawn.PedOnSeat(vehicle, VehicleSeat.Driver, ModelCatalog.ToModel(PickSkin(g)));
		if (ped == null || !ped.Exists())
		{
			vehicle.Delete();
			return Loc.T("pw.fail");
		}
		gw.Ai.SetupGangPed(ped, g);
		vehicle.AddBlip();
		if (vehicle.AttachedBlip != null)
		{
			GssiLife.OwnBlip.People(vehicle.AttachedBlip);
			vehicle.AttachedBlip.Name = Loc.T("pw.car");
		}
		Job item = new Job
		{
			Kind = "car",
			Ped = ped,
			Car = vehicle,
			Deadline = GSSI.Ui.Ui.Time + 150f
		};
		GangAi.DriveTo(ped, vehicle, p.Position, 25f, 786468, 8f);
		jobs.Add(item);
		Toast.Show(Loc.T("pw.car"), Lore.VehicleLabel(model), Col.Rgb(g.Color), Loc.T("pw.onway"));
		return null;
	}

	private static bool SeatExists(Vehicle v, VehicleSeat seat)
	{
		return (int)seat < v.PassengerCapacity;
	}

	private string PickSkin(Gang g)
	{
		if (g.Skins.Count <= 0)
		{
			return "g_m_y_famca_01";
		}
		List<string> rank = Lore.RankSkins(g.Skins);
		return rank[rnd.Next(rank.Count)];
	}

	private void TickCar(Job j, Ped p)
	{
		if (j.Car == null || !j.Car.Exists() || j.Car.IsDead)
		{
			Release(j.Ped);
			Finish(j);
			return;
		}
		float num = j.Car.Position.DistanceTo(p.Position);
		if (j.Stage == 0)
		{
			Hint = string.Format("{0}: {1:0} m", Loc.T("pw.car"), num);
			if (GSSI.Ui.Ui.Time > j.Deadline && num > 20f)
			{
				if (RoadSpot(p, 15f, 30f, out var pos, out var heading))
				{
					j.Car.Position = pos;
					j.Car.Heading = heading;
				}
				num = 15f;
			}
			else if (GSSI.Ui.Ui.Time - j.StageAt > 4f && num > 14f)
			{
				j.StageAt = GSSI.Ui.Ui.Time;
				GangAi.DriveTo(j.Ped, j.Car, p.Position, (num > 60f) ? 25f : 10f, 786468, 8f);
			}
			if (!(num > 14f))
			{
				Function.Call(Hash.TASK_LEAVE_VEHICLE, j.Ped, j.Car, 0);
				j.Stage = 1;
				j.StageAt = GSSI.Ui.Ui.Time;
			}
		}
		else if (!(GSSI.Ui.Ui.Time - j.StageAt < 2.5f))
		{
			SendAway(j.Ped, run: false);
			j.Ped = null;
			j.Car.AttachedBlip?.Delete();
			j.Car.AddBlip();
			if (j.Car.AttachedBlip != null)
			{
				GssiLife.OwnBlip.People(j.Car.AttachedBlip);
				j.Car.AttachedBlip.Name = Loc.T("pw.yourcar");
			}
			Toast.Show(Loc.T("pw.car"), Loc.T("pw.car.done"), new Col(80, 160, 255));

			GssiLife.OrderedCars.Track(j.Car);
			j.Car = null;
			Finish(j);
		}
	}

	private void TickSquad(Job j, Ped p)
	{
		Gang myGang = MyGang;
		if (myGang == null)
		{
			Finish(j);
			return;
		}
		if (j.Stage == 0)
		{
			float num = j.StageAt - GSSI.Ui.Ui.Time;
			Hint = string.Format("{0}: {1} {2}", Loc.T("pw.squad"), Math.Ceiling(Math.Max(0f, num)), Loc.T("hud.sec"));
			if (num > 0f)
			{
				return;
			}
			for (int i = 0; i < S.SquadSize; i++)
			{
				Vector3 vector = p.Position - p.ForwardVector * (18f + (float)i * 2f) + p.RightVector * (i - 1) * 2.5f;
				Vector3 vector2 = GangAi.FindGround(new Vector2(vector.X, vector.Y), p.Position.Z);
				Ped ped = GangPed(myGang, (vector2 == Vector3.Zero) ? vector : vector2);
				if (!(ped == null))
				{
					p.PedGroup.Add(ped, leader: false);
					ped.NeverLeavesGroup = true;
					ped.AddBlip();
					if (ped.AttachedBlip != null)
					{
						GssiLife.OwnBlip.People(ped.AttachedBlip);
						ped.AttachedBlip.Scale = 0.7f;
					}
					j.Peds.Add(ped);
				}
			}
			Toast.Show(Loc.T("pw.squad"), myGang.Name, Col.Rgb(myGang.Color), Loc.T("pw.squad.here"));
			j.Stage = 1;
			j.Deadline = GSSI.Ui.Ui.Time + (float)S.BodyguardMinutes * 60f;
			return;
		}
		j.Peds.RemoveAll((Ped x) => !x.Exists() || x.IsDead);
		if (j.Peds.Count > 0 && GSSI.Ui.Ui.Time < j.Deadline)
		{
			Hint = string.Format("{0}: {1}  {2}", Loc.T("pw.squad"), j.Peds.Count, FormatLeft(j.Deadline - GSSI.Ui.Ui.Time));
			return;
		}
		foreach (Ped ped2 in j.Peds)
		{
			if (p.PedGroup.Contains(ped2))
			{
				p.PedGroup.Remove(ped2);
			}
			SendAway(ped2, run: false);
		}
		j.Peds.Clear();
		Finish(j);
	}

	private string Aircraft(Ped p, Gang g, string[] models, bool plane)
	{
		float heading = p.Heading;
		Vector3 pos;
		if (plane)
		{
			if (!RoadSpot(p, 40f, 120f, out pos, out heading))
			{
				return Loc.T("pw.noroad");
			}
		}
		else
		{
			OutputArgument outputArgument = new OutputArgument();
			Vector3 vector = p.Position + p.ForwardVector * 14f;
			pos = (Function.Call<bool>(Hash.GET_SAFE_COORD_FOR_PED, vector.X, vector.Y, vector.Z, false, outputArgument, 16) ? outputArgument.GetResult<Vector3>() : vector);
		}
		string text = models[rnd.Next(models.Length)];
		Vehicle vehicle = PaintedVehicle(text, pos + new Vector3(0f, 0f, 1f), heading, g);
		if (vehicle == null)
		{
			text = models[0];
			vehicle = PaintedVehicle(text, pos + new Vector3(0f, 0f, 1f), heading, g);
		}
		if (vehicle == null)
		{
			return Loc.T("pw.fail");
		}
		vehicle.AddBlip();
		if (vehicle.AttachedBlip != null)
		{
			GssiLife.OwnBlip.People(vehicle.AttachedBlip);
			vehicle.AttachedBlip.Name = Loc.T(plane ? "pw.plane" : "pw.heli");
		}
		vehicle.MarkAsNoLongerNeeded();
		Toast.Show(Loc.T(plane ? "pw.plane" : "pw.heli"), vehicle.DisplayName ?? text, Col.Rgb(g.Color), Loc.T("pw.aircraft.done"));
		return null;
	}

	private string Motorcade(Ped p, Gang g)
	{
		if (!RoadSpot(p, 140f, 260f, out var pos, out var heading))
		{
			return Loc.T("pw.noroad");
		}
		Vector3 vector = new Vector3((float)(0.0 - Math.Sin((double)heading * Math.PI / 180.0)), (float)Math.Cos((double)heading * Math.PI / 180.0), 0f);
		Vehicle vehicle = PaintedVehicle("stretch", pos, heading, g);
		if (vehicle == null)
		{
			return Loc.T("pw.fail");
		}
		Ped ped = Spawn.PedOnSeat(vehicle, VehicleSeat.Driver, ModelCatalog.ToModel(PickSkin(g)));
		if (ped == null)
		{
			vehicle.Delete();
			return Loc.T("pw.fail");
		}
		gw.Ai.SetupGangPed(ped, g);
		Job job = new Job
		{
			Kind = "motorcade",
			Ped = ped,
			Car = vehicle,
			Deadline = GSSI.Ui.Ui.Time + 180f
		};
		vehicle.AddBlip();
		if (vehicle.AttachedBlip != null)
		{
			GssiLife.OwnBlip.People(vehicle.AttachedBlip);
			vehicle.AttachedBlip.Name = Loc.T("pw.motorcade");
		}
		for (int i = 1; i <= 3; i++)
		{
			Ride ride = gw.Ai.SpawnRide(g, pos - vector * (9f * (float)i), heading, 2);
			if (ride == null)
			{
				continue;
			}
			job.Cars.Add(ride.Vehicle);
			foreach (Member item in ride.Crew)
			{
				job.Peds.Add(item.Ped);
			}
			Escort(ride.Driver?.Ped, ride.Vehicle, vehicle, i);
		}
		GangAi.DriveTo(ped, vehicle, p.Position, 20f, 786603, 10f);
		jobs.Add(job);
		Toast.Show(Loc.T("pw.motorcade"), g.Name, Col.Rgb(g.Color), Loc.T("pw.onway"));
		return null;
	}

	private static void Escort(Ped driver, Vehicle car, Vehicle limo, int place)
	{
		if (!(driver == null) && driver.Exists())
		{
			Function.Call(Hash.TASK_VEHICLE_ESCORT, driver, car, limo, -1, 30f, 786603, 6f + (float)place * 5f, 20, 20f);
		}
	}

	private static bool Waypoint(out Vector3 at)
	{
		at = Vector3.Zero;
		if (!Function.Call<bool>(Hash.IS_WAYPOINT_ACTIVE))
		{
			return false;
		}
		int num = Function.Call<int>(Hash.GET_FIRST_BLIP_INFO_ID, 8);
		if (!Function.Call<bool>(Hash.DOES_BLIP_EXIST, num))
		{
			return false;
		}
		at = Function.Call<Vector3>(Hash.GET_BLIP_INFO_ID_COORD, num);
		return true;
	}

	private void TickMotorcade(Job j, Ped p)
	{
		Vehicle car = j.Car;
		if (car == null || !car.Exists() || car.IsDead || j.Ped == null || !j.Ped.Exists() || j.Ped.IsDead)
		{
			EndMotorcade(j);
			return;
		}
		float num = car.Position.DistanceTo(p.Position);
		bool flag = p.IsInVehicle(car);
		switch (j.Stage)
		{
		case 0:
		{
			Hint = string.Format("{0}: {1:0} m", Loc.T("pw.motorcade"), num);
			if (GSSI.Ui.Ui.Time > j.Deadline && num > 30f && RoadSpot(p, 20f, 40f, out var pos, out var heading))
			{
				car.Position = pos;
				car.Heading = heading;
				num = 20f;
			}
			else if (GSSI.Ui.Ui.Time - j.StageAt > 4f && num > 16f)
			{
				j.StageAt = GSSI.Ui.Ui.Time;
				GangAi.DriveTo(j.Ped, car, p.Position, (num > 60f) ? 20f : 8f, 786603, 10f);
			}
			if (!(num > 16f))
			{
				Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, j.Ped, car, 1, 100000);
				j.Stage = 1;
			}
			break;
		}
		case 1:
			if (flag)
			{
				j.Stage = 2;
				j.Target = Vector3.Zero;
				j.StageAt = 0f;
				break;
			}
			if (num < 10f && !p.IsInVehicle())
			{
				Prompt = Loc.T("pw.motorcade.enter");
				if (Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, 51))
				{
					Function.Call(Hash.TASK_ENTER_VEHICLE, p, car, 10000, 1, 2f, 1, 0);
				}
			}
			else
			{
				Hint = Loc.T("pw.motorcade.wait");
			}
			if (num > 150f)
			{
				EndMotorcade(j);
			}
			break;
		case 2:
		{
			if (!flag)
			{
				Hint = Loc.T("pw.motorcade.back");
				if (num > 80f)
				{
					EndMotorcade(j);
				}
				else if (num < 10f && !p.IsInVehicle())
				{
					Prompt = Loc.T("pw.motorcade.enter");
					if (Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, 51))
					{
						Function.Call(Hash.TASK_ENTER_VEHICLE, p, car, 10000, 1, 2f, 1, 0);
					}
				}
				break;
			}
			if (!Waypoint(out var at))
			{
				Hint = Loc.T("pw.motorcade.pick");
				if (j.Target != Vector3.Zero)
				{
					j.Target = Vector3.Zero;
					Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, j.Ped, car, 1, 100000);
				}
				break;
			}
			if (at.DistanceTo2D(j.Target) > 5f)
			{
				j.Target = at;
				Vector3 vector = GangAi.FindGround(new Vector2(at.X, at.Y), car.Position.Z);
				Vector3 target = ((vector == Vector3.Zero) ? at : vector);
				GangAi.DriveTo(j.Ped, car, target, 22f, 786603, 15f);
				foreach (var item in j.Cars.Where((Vehicle c) => c.Exists() && !c.IsDead).Select((Vehicle c, int i) => (c: c, i: i)))
				{
					Escort(item.c.Driver, item.c, car, item.i + 1);
				}
			}
			float num2 = car.Position.DistanceTo2D(j.Target);
			Hint = ((num2 < 30f) ? Loc.T("pw.motorcade.arrived") : string.Format("{0} {1:0.0} km", Loc.T("pw.motorcade.going"), num2 / 1000f));
			if (num2 < 30f && j.StageAt == 0f)
			{
				j.StageAt = 1f;
				Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, j.Ped, car, 1, 100000);
				Toast.Show(Loc.T("pw.motorcade"), Loc.T("pw.motorcade.arrived"), new Col(80, 160, 255));
			}
			if (num2 > 40f)
			{
				j.StageAt = 0f;
			}
			break;
		}
		}
	}

	private void EndMotorcade(Job j)
	{
		foreach (Vehicle car in j.Cars)
		{
			car.AttachedBlip?.Delete();
			Release(car);
		}
		foreach (Ped ped in j.Peds)
		{
			Release(ped);
		}
		j.Car?.AttachedBlip?.Delete();
		if (j.Ped != null && j.Ped.Exists() && !j.Ped.IsDead && j.Car != null && j.Car.Exists())
		{
			Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, j.Ped, j.Car, 12f, 786603);
		}
		Release(j.Ped);
		Release(j.Car);
		j.Cars.Clear();
		j.Peds.Clear();
		j.Ped = null;
		j.Car = null;
		Finish(j);
	}

	private string Strike(Ped p, int district)
	{
		Territory map = gw.Map;
		string text = ((district != 0) ? map.DistrictOwner(district) : "");
		if (district == 0 || text == "" || text == S.MyGangId)
		{
			return Loc.T("pw.strike.pick");
		}
		Gang gang = S.Find(text);
		map.AdjustResources(district, -S.StrikeDamage);
		gw.Politics.OnPlayerAggression(text);
		gw.Politics.AddOpinion(text, S.MyGangId, "op.strike", -40f, 2f);
		Toast.Show(Loc.T("pw.strike"), map.AreaName(district), Col.Rgb(gang?.Color ?? 16729685), string.Format("{0}: -{1} {2}", gang?.Name, S.StrikeDamage, Loc.T("eco.res")));
		gw.Politics.Chronicle(string.Format("{0}: {1} ({2}) -{3}", Loc.T("pw.strike"), map.AreaName(district), gang?.Name, S.StrikeDamage), gang?.Color ?? 16729685);
		float num = (from z in map.DistrictZones(district)
			select EdgeDistance(z, p.Position)).DefaultIfEmpty(9999f).Min();
		if (num < 900f)
		{
			int num2 = QueueSalvos(district, p);
			Gfx.Sound("Air_Defences_Activated", "DLC_sum20_Business_Battle_AC_Sounds");
			Log.Write($"Air strike on district {district} ({text}): {num:0} m away, {num2} rockets.");
		}
		else
		{
			Log.Write($"Air strike on district {district} ({text}): {num:0} m away, too far to see, resources only.");
		}
		if (rnd.Next(100) < 40)
		{
			gw.Wars.StartWar(text, S.MyGangId);
		}
		return null;
	}

	private static float EdgeDistance(Zone z, Vector3 at)
	{
		float num = Math.Max(0f, Math.Max(Math.Min(z.X1, z.X2) - at.X, at.X - Math.Max(z.X1, z.X2)));
		float num2 = Math.Max(0f, Math.Max(Math.Min(z.Y1, z.Y2) - at.Y, at.Y - Math.Max(z.Y1, z.Y2)));
		return (float)Math.Sqrt(num * num + num2 * num2);
	}

	private int QueueSalvos(int district, Ped p)
	{
		List<Zone> list = gw.Map.DistrictZones(district);
		if (list.Count == 0)
		{
			return 0;
		}
		Vector3 position = p.Position;
		List<Zone> list2 = new List<Zone>();
		foreach (Zone item2 in list)
		{
			Zone zone = new Zone
			{
				X1 = Math.Max(Math.Min(item2.X1, item2.X2), position.X - 450f),
				X2 = Math.Min(Math.Max(item2.X1, item2.X2), position.X + 450f),
				Y1 = Math.Max(Math.Min(item2.Y1, item2.Y2), position.Y - 450f),
				Y2 = Math.Min(Math.Max(item2.Y1, item2.Y2), position.Y + 450f)
			};
			if (zone.X2 - zone.X1 > 10f && zone.Y2 - zone.Y1 > 10f)
			{
				list2.Add(zone);
			}
		}
		if (list2.Count == 0)
		{
			list2 = list;
		}
		List<Ped> list3 = (from m in gw.Ai.SessionFor(district)?.Members
			where !m.Dead && m.Ped.Exists()
			select m.Ped).ToList() ?? new List<Ped>();
		float num = list2.Sum((Zone z) => Math.Abs((z.X2 - z.X1) * (z.Y2 - z.Y1)));
		OutputArgument outputArgument = new OutputArgument();
		float num2 = GSSI.Ui.Ui.Time + 4f;
		int num3 = Math.Max(1, S.StrikeSalvos);
		int num4 = Math.Max(1, S.StrikePerSalvo);
		for (int i = 0; i < num3; i++)
		{
			float num5 = num2 + (float)i * 2.4f;
			for (int j = 0; j < num4; j++)
			{
				Vector3 item;
				if (j < 2 && list3.Count > 0)
				{
					item = list3[rnd.Next(list3.Count)].Position;
				}
				else
				{
					float num6 = (float)rnd.NextDouble() * num;
					Zone zone2 = list2[list2.Count - 1];
					foreach (Zone item3 in list2)
					{
						num6 -= Math.Abs((item3.X2 - item3.X1) * (item3.Y2 - item3.Y1));
						if (num6 <= 0f)
						{
							zone2 = item3;
							break;
						}
					}
					float num7 = zone2.X1 + (float)rnd.NextDouble() * (zone2.X2 - zone2.X1);
					float num8 = zone2.Y1 + (float)rnd.NextDouble() * (zone2.Y2 - zone2.Y1);
					float z2 = (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, num7, num8, 1000f, outputArgument, false, false) ? outputArgument.GetResult<float>() : p.Position.Z);
					item = new Vector3(num7, num8, z2);
				}
				if (!(item.DistanceTo(p.Position) < 40f))
				{
					strikeQueue.Add((item, num5 + (float)rnd.NextDouble() * 0.8f));
				}
			}
		}
		return strikeQueue.Count;
	}

	private void TickStrikes(Ped p)
	{
		for (int num = strikeQueue.Count - 1; num >= 0; num--)
		{
			var (vector, num2) = strikeQueue[num];
			if (!(GSSI.Ui.Ui.Time < num2))
			{
				strikeQueue.RemoveAt(num);
				Function.Call(Hash.REQUEST_WEAPON_ASSET, StrikeRocket, 31, 0);
				if (Function.Call<bool>(Hash.HAS_WEAPON_ASSET_LOADED, StrikeRocket))
				{
					double num3 = rnd.NextDouble() * Math.PI * 2.0;
					float num4 = 30f + (float)rnd.NextDouble() * 40f;
					Vector3 vector2 = vector + new Vector3((float)Math.Cos(num3) * num4, (float)Math.Sin(num3) * num4, 240f + (float)rnd.NextDouble() * 40f);
					Function.Call(Hash.SHOOT_SINGLE_BULLET_BETWEEN_COORDS, vector2.X, vector2.Y, vector2.Z, vector.X, vector.Y, vector.Z, 250, true, StrikeRocket, 0, true, false, -1f);
					strikeFalling.Add((vector, GSSI.Ui.Ui.Time + 6f));
				}
				else
				{
					StrikeBlast(vector, p);
				}
			}
		}
		for (int num5 = strikeFalling.Count - 1; num5 >= 0; num5--)
		{
			var (at, num6) = strikeFalling[num5];
			if (!(GSSI.Ui.Ui.Time < num6) || Function.Call<bool>(Hash.IS_EXPLOSION_IN_SPHERE, -1, at.X, at.Y, at.Z, 18f))
			{
				strikeFalling.RemoveAt(num5);
				StrikeBlast(at, p);
			}
		}
		for (int num7 = strikeFires.Count - 1; num7 >= 0; num7--)
		{
			if (!(GSSI.Ui.Ui.Time < strikeFires[num7].until))
			{
				Function.Call(Hash.REMOVE_SCRIPT_FIRE, strikeFires[num7].fire);
				strikeFires.RemoveAt(num7);
			}
		}
	}

	private void StrikeBlast(Vector3 at, Ped p)
	{
		float num = ((p != null && p.Exists()) ? at.DistanceTo(p.Position) : 999f);
		if (num < 35f)
		{
			return;
		}
		int num2 = ((num > 120f && rnd.Next(100) < 20) ? 59 : 60);
		Function.Call(Hash.ADD_EXPLOSION, at.X, at.Y, at.Z, num2, 3f, true, false, 2.5f, false);
		int num3 = 2 + rnd.Next(3);
		for (int i = 0; i < num3; i++)
		{
			double num4 = rnd.NextDouble() * Math.PI * 2.0;
			float num5 = 5f + (float)rnd.NextDouble() * 7f;
			Vector3 vector = at + new Vector3((float)Math.Cos(num4) * num5, (float)Math.Sin(num4) * num5, 0f);
			if (!(vector.DistanceTo(p?.Position ?? Vector3.Zero) < 30f))
			{
				int num6 = rnd.Next(4);
				Function.Call(Hash.ADD_EXPLOSION, vector.X, vector.Y, vector.Z, num6 switch
				{
					2 => 8,
					1 => 29,
					0 => 31,
					_ => 7,
				}, 2f, true, false, 1f, false);
			}
		}
		if (rnd.Next(100) < 35 && strikeFires.Count < 30)
		{
			int num7 = Function.Call<int>(Hash.START_SCRIPT_FIRE, at.X, at.Y, at.Z, 12, true);
			if (num7 != 0)
			{
				strikeFires.Add((num7, GSSI.Ui.Ui.Time + 20f + (float)rnd.NextDouble() * 10f));
			}
		}
	}

	private string Army(Ped p, Gang mine)
	{
		if (!RoadSpot(p, 130f, 230f, out var pos, out var heading))
		{
			return Loc.T("pw.noroad");
		}
		Vector3 vector = -new Vector3((float)(0.0 - Math.Sin((double)heading * Math.PI / 180.0)), (float)Math.Cos((double)heading * Math.PI / 180.0), 0f);
		Job job = new Job
		{
			Kind = "army",
			StageAt = GSSI.Ui.Ui.Time,
			Deadline = GSSI.Ui.Ui.Time + 120f
		};
		Vehicle vehicle = ArmyVehicle("rhino", pos, heading, job, 1, mine, isTank: true);
		if (vehicle == null)
		{
			foreach (Ped ped in job.Peds)
			{
				ped.Delete();
			}
			return Loc.T("pw.fail");
		}
		int num = Math.Max(1, S.ArmySoldiers);
		for (int i = 1; i <= 2; i++)
		{
			ArmyVehicle((num <= 4) ? "crusader" : "barracks", pos + vector * (12f * (float)i), heading, job, num, mine, isTank: false);
		}
		job.Car = vehicle;
		jobs.Add(job);
		Toast.Show(Loc.T("pw.army"), mine.Name, new Col(130, 170, 90), string.Format("{0} {1} - {2}", job.Peds.Count, Loc.T("pw.army.men"), Loc.T("pw.onway")));
		Gfx.Sound("Air_Defences_Activated", "DLC_sum20_Business_Battle_AC_Sounds");
		return null;
	}

	private Vehicle ArmyVehicle(string model, Vector3 pos, float heading, Job j, int crew, Gang mine, bool isTank)
	{
		Model m = ModelCatalog.ToModel(model);
		if (!Spawn.Known(m) || !Spawn.Load(m, 2500))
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
		Function.Call(Hash.SET_VEHICLE_ENGINE_ON, vehicle, true, true, false);
		vehicle.AddBlip();
		if (vehicle.AttachedBlip != null)
		{
			if (isTank)
			{
				Function.Call(Hash.SET_BLIP_SPRITE, vehicle.AttachedBlip.Handle, 421);
			}
			GssiLife.OwnBlip.People(vehicle.AttachedBlip);
			vehicle.AttachedBlip.Name = Loc.T("pw.army");
		}
		int num = Math.Min(crew, vehicle.PassengerCapacity + 1);
		for (int i = 0; i < num; i++)
		{
			Model m2 = ModelCatalog.ToModel(Soldiers[rnd.Next(Soldiers.Length)]);
			if (Spawn.Load(m2, 1500))
			{
				Ped ped = Spawn.PedOnSeat(vehicle, (VehicleSeat)(i - 1), m2);
				m2.MarkAsNoLongerNeeded();
				if (!(ped == null) && ped.Exists())
				{
					Soldier(ped, mine);
					j.Peds.Add(ped);
				}
			}
		}
		j.Cars.Add(vehicle);
		return vehicle;
	}

	private void Soldier(Ped ped, Gang mine)
	{
		ped.IsPersistent = true;
		ped.RelationshipGroup = gw.Ai.Group(mine.Id);
		ped.Weapons.Give(ArmyGuns[rnd.Next(ArmyGuns.Length)], 600, equipNow: true, isAmmoLoaded: true);
		ped.Armor = 100;
		ped.MaxHealth = 300;
		ped.Health = 300;
		ped.Accuracy = rnd.Next(45, 65);
		Function.Call(Hash.SET_PED_CAN_BE_TARGETTED_BY_PLAYER, ped, Game.Player, false);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 46, true);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 1, true);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 2, true);
		Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 0, false);
		Function.Call(Hash.SET_PED_KEEP_TASK, ped, true);
	}

	private void TickArmy(Job j, Ped p)
	{
		j.Peds.RemoveAll((Ped x) => !x.Exists() || x.IsDead);
		Vehicle tank = j.Car;
		bool tankOk = tank != null && tank.Exists() && !tank.IsDead;
		if (j.Peds.Count == 0)
		{
			EndArmy(j, timeUp: false);
			return;
		}
		if (j.Stage == 0)
		{
			Hint = Loc.T("pw.army") + ": " + Loc.T("pw.onway");
			bool flag = j.Cars.Any((Vehicle c) => c.Exists() && c.Position.DistanceTo(p.Position) < 35f);
			if (GSSI.Ui.Ui.Time > j.Deadline && !flag)
			{
				if (RoadSpot(p, 25f, 50f, out var pos, out var heading))
				{
					for (int i = 0; i < j.Cars.Count; i++)
					{
						if (j.Cars[i].Exists())
						{
							j.Cars[i].Position = pos + new Vector3((float)i * 6f, (float)i * 6f, 0f);
							j.Cars[i].Heading = heading;
						}
					}
				}
				flag = true;
			}
			if (!flag)
			{
				if (!(GSSI.Ui.Ui.Time - j.StageAt > 4f))
				{
					return;
				}
				j.StageAt = GSSI.Ui.Ui.Time;
				{
					foreach (Vehicle item in j.Cars.Where((Vehicle c) => c.Exists() && c.Driver != null && c.Driver.Exists()))
					{
						GangAi.DriveTo(item.Driver, item, p.Position, 22f, 786468, 15f);
					}
					return;
				}
			}
			foreach (Ped item2 in j.Peds.Where((Ped x) => x.IsInVehicle() && (!tankOk || !x.IsInVehicle(tank))))
			{
				Function.Call(Hash.TASK_LEAVE_VEHICLE, item2, item2.CurrentVehicle, 0);
			}
			Toast.Show(Loc.T("pw.army"), MyGang?.Name ?? "", new Col(130, 170, 90), Loc.T("pw.army.here"));
			j.Stage = 1;
			j.StageAt = 0f;
			j.Deadline = GSSI.Ui.Ui.Time + (float)Math.Min(5, Math.Max(1, S.ArmyMinutes)) * 60f;
			return;
		}
		if (GSSI.Ui.Ui.Time >= j.Deadline)
		{
			EndArmy(j, timeUp: true);
			return;
		}
		if (j.Peds.All((Ped x) => x.Position.DistanceTo(p.Position) > 500f) && (!tankOk || tank.Position.DistanceTo(p.Position) > 500f))
		{
			Toast.Show(Loc.T("pw.army"), MyGang?.Name ?? "", new Col(130, 170, 90), Loc.T("pw.army.far"));
			foreach (Ped ped in j.Peds)
			{
				ped.AttachedBlip?.Delete();
				ped.Delete();
			}
			foreach (Vehicle car in j.Cars)
			{
				if (car.Exists())
				{
					car.AttachedBlip?.Delete();
					car.Delete();
				}
			}
			j.Peds.Clear();
			j.Cars.Clear();
			j.Car = null;
			Finish(j);
			return;
		}
		Hint = string.Format("{0}: {1} {2}{3}  {4}", Loc.T("pw.army"), j.Peds.Count, Loc.T("pw.army.men"), tankOk ? (" + " + Loc.T("pw.army.tank")) : "", FormatLeft(j.Deadline - GSSI.Ui.Ui.Time));
		if (GSSI.Ui.Ui.Time < j.StageAt)
		{
			return;
		}
		j.StageAt = GSSI.Ui.Ui.Time + 3f;
		foreach (Ped ped2 in j.Peds)
		{
			if (Function.Call<bool>(Hash.IS_PED_IN_COMBAT, ped2, 0))
			{
				continue;
			}
			float num = ped2.Position.DistanceTo(p.Position);
			Function.Call(Hash.TASK_COMBAT_HATED_TARGETS_AROUND_PED, ped2, ped2.IsInVehicle() ? 140f : 90f, 0);
			if (!(num < 20f))
			{
				if (ped2.IsInVehicle() && ped2.CurrentVehicle.Driver == ped2)
				{
					GangAi.DriveTo(ped2, ped2.CurrentVehicle, p.Position, 14f, 786603, 20f);
				}
				else if (!ped2.IsInVehicle())
				{
					Function.Call(Hash.TASK_GO_TO_ENTITY, ped2, p, -1, 8f, 3f, 0f, 0);
				}
			}
		}
	}

	private void EndArmy(Job j, bool timeUp)
	{
		Toast.Show(Loc.T("pw.army"), MyGang?.Name ?? "", new Col(130, 170, 90), Loc.T(timeUp ? "pw.army.leave" : "pw.army.lost"));
		foreach (Ped ped in j.Peds)
		{
			SendAway(ped, run: false);
		}
		foreach (Vehicle car in j.Cars)
		{
			Release(car);
		}
		j.Peds.Clear();
		j.Cars.Clear();
		j.Car = null;
		Finish(j);
	}

	private void Finish(Job j)
	{
		if (j.Blip != 0)
		{
			new Blip(j.Blip).Delete();
			j.Blip = 0;
		}
		jobs.Remove(j);
	}

	public void Tick()
	{
		Hint = null;
		Prompt = null;
		Ped character = Game.Player.Character;
		TickStrikes(character);
		AnnounceUnlocks();
		if (jobs.Count == 0)
		{
			return;
		}
		if (character == null || !character.Exists() || character.IsDead || !gw.Enabled)
		{
			Shutdown();
			return;
		}
		foreach (Job item in jobs.ToList())
		{
			switch (item.Kind)
			{
			case "drugs":
			case "friend":
			case "smuggle":
				TickOnFoot(item, character);
				break;
			case "car":
				TickCar(item, character);
				break;
			case "squad":
				TickSquad(item, character);
				break;
			case "motorcade":
				TickMotorcade(item, character);
				break;
			case "army":
				TickArmy(item, character);
				break;
			default:
				Finish(item);
				break;
			}
		}
	}

	private void AnnounceUnlocks()
	{
		if (!gw.Enabled || MyGang == null || GSSI.Ui.Ui.Time < (float)lastAnnounced)
		{
			return;
		}
		lastAnnounced = (int)GSSI.Ui.Ui.Time + 5;
		D.PowersAnnounced.RemoveAll((string id) => !Unlocked(id));
		PowerDef[] defs = Defs;
		foreach (PowerDef powerDef in defs)
		{
			if (Unlocked(powerDef.Id) && !D.PowersAnnounced.Contains(powerDef.Id))
			{
				D.PowersAnnounced.Add(powerDef.Id);
				gw.Politics.Save();
				if (AuthorityFor(powerDef.Id) > 0)
				{
					Toast.Show(Loc.T("pw.unlocked"), Loc.T("pw." + powerDef.Id), new Col(242, 197, 17), Loc.T("pw.unlocked.note"));
				}
			}
		}
	}

	public void Shutdown()
	{
		if (items.Traders.Remote)
		{
			items.Traders.EndRemote();
		}
		foreach (Job item in jobs.ToList())
		{
			Ped character = Game.Player.Character;
			foreach (Ped ped in item.Peds)
			{
				if (character != null && character.Exists() && ped.Exists() && character.PedGroup.Contains(ped))
				{
					character.PedGroup.Remove(ped);
				}
				Release(ped);
			}
			foreach (Vehicle car in item.Cars)
			{
				Release(car);
			}
			Release(item.Ped);
			Release(item.Car);
			Finish(item);
		}
		jobs.Clear();
		strikeQueue.Clear();
		strikeFalling.Clear();
		foreach (var strikeFire in strikeFires)
		{
			Function.Call(Hash.REMOVE_SCRIPT_FIRE, strikeFire.fire);
		}
		strikeFires.Clear();
	}
}
