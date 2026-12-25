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

public class Shipments
{
	private class Chaser
	{
		public Ride Ride;

		public float NextOrder;
	}

	private class Deal
	{
		public TraderDef Trader;

		public List<(ItemDef def, int count)> Cargo;

		public int Units;

		public int Value;

		public Vehicle Truck;

		public Vehicle Trailer;

		public int TruckBlip;

		public int DestBlip;

		public Vector3 Start;

		public Vector3 Dest;

		public bool DestOnRoad;

		public Ped Buyer;

		public Gang Chasers;

		public int ChasersTotal;

		public int ChasersSpawned;

		public readonly List<Chaser> Chase = new List<Chaser>();

		public float Deadline;

		public float NextChaser;
	}

	private class Rival
	{
		public Gang Gang;

		public Vector3 From;

		public Vector3 To;

		public float StartAt;

		public float Duration;

		public int Blip;

		public Vehicle Truck;

		public readonly List<Member> Crew = new List<Member>();

		public bool CrewDown;

		public readonly List<Chaser> Backup = new List<Chaser>();

		public int BackupLeft;

		public float NextBackup;

		public List<(ItemDef def, int count)> Cargo;

		public int Units;

		public int Value;
	}

	public const int MinUnits = 101;

	private const float PriceBonus = 1.3f;

	private const float RepBonus = 0.15f;

	private const float DealMinutes = 20f;

	private const int TruckSprite = 477;

	private readonly GangWar gw;

	private readonly ItemsFeature items;

	private readonly Random rnd = new Random();

	public const int MaxUnits = 600;

	private Deal deal;

	private bool routeToBuyer;

	private Rival rival;

	private Settings S => gw.S;

	public int ContrabandUnits => ContrabandLot().Sum(((ItemDef def, int count) s) => s.count);

	public int ContrabandValue => ContrabandLot().Sum(((ItemDef def, int count) s) => s.def.Price * s.count);

	public int LoadUnits => LoadLot().Sum(((ItemDef def, int count) s) => s.count);

	public int LoadValue => LoadLot().Sum(((ItemDef def, int count) s) => s.def.Price * s.count);

	public bool DealActive => deal != null;

	public string DealHint { get; private set; }

	public bool RivalActive => rival != null;

	public string RivalHint { get; private set; }

	public string Hint => DealHint ?? RivalHint;

	public Shipments(GangWar gw, ItemsFeature items)
	{
		this.gw = gw;
		this.items = items;
	}

	public static bool IsContraband(ItemDef d)
	{
		if (d != null && d.Category == ItemCategory.Gang)
		{
			return !Drops.CombatIds.Contains(d.Id);
		}
		return false;
	}

	public List<(ItemDef def, int count)> ContrabandLot()
	{
		Dictionary<string, (ItemDef, int)> dictionary = new Dictionary<string, (ItemDef, int)>();
		foreach (var (itemDef, num) in items.Inv.Stacks().Concat(items.Stash.Stacks()))
		{
			if (IsContraband(itemDef))
			{
				dictionary[itemDef.Id] = (itemDef, (dictionary.TryGetValue(itemDef.Id, out var value) ? value.Item2 : 0) + num);
			}
		}
		return dictionary.Values.ToList();
	}

	public static int Payout(int value)
	{
		return (int)Math.Round((float)value * 1.3f);
	}

	public static string TruckFor(int units)
	{
		if (units > 150)
		{
			if (units > 350)
			{
				return "phantom";
			}
			return "mule";
		}
		return "speedo";
	}

	public static int ChasersFor(int units)
	{
		return Math.Max(4, Math.Min(10, 4 + (Math.Min(units, 600) - 101) * 6 / 499));
	}

	public List<(ItemDef def, int count)> LoadLot()
	{
		List<(ItemDef, int)> list = new List<(ItemDef, int)>();
		int num = 600;
		foreach (var (item, val) in from x in ContrabandLot()
			orderby x.def.Price descending
			select x)
		{
			if (num <= 0)
			{
				break;
			}
			int num2 = Math.Min(val, num);
			list.Add((item, num2));
			num -= num2;
		}
		return list;
	}

	private void OrderChaser(Chaser c, Ped player, Entity target)
	{
		c.NextOrder = GSSI.Ui.Ui.Time + 3f;
		Member driver = c.Ride.Driver;
		if (driver != null && !driver.Dead && driver.Ped.Exists() && driver.Ped.IsInVehicle())
		{
			if (player.IsInVehicle())
			{
				Function.Call(Hash.TASK_VEHICLE_CHASE, driver.Ped, player);
			}
			else
			{
				GangAi.DriveTo(driver.Ped, c.Ride.Vehicle, target.Position, 25f, 1074528293, 15f);
			}
		}
		foreach (Member item in c.Ride.Crew)
		{
			if (!item.Dead && item.Ped.Exists() && (item != driver || !player.IsInVehicle()))
			{
				Function.Call(Hash.TASK_COMBAT_PED, item.Ped, player, 0, 16);
			}
		}
	}

	private Chaser SpawnChaser(Gang gang, Ped player, float minR, float maxR)
	{
		for (int i = 0; i < 8; i++)
		{
			double num = Math.Atan2(0f - player.ForwardVector.Y, 0f - player.ForwardVector.X) + (rnd.NextDouble() - 0.5) * 2.6;
			float num2 = minR + (float)rnd.NextDouble() * (maxR - minR);
			Vector3 vector = player.Position + new Vector3((float)Math.Cos(num) * num2, (float)Math.Sin(num) * num2, 0f);
			OutputArgument outputArgument = new OutputArgument();
			OutputArgument outputArgument2 = new OutputArgument();
			if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, vector.X, vector.Y, vector.Z, outputArgument, outputArgument2, 1, 3f, 0f))
			{
				continue;
			}
			Vector3 result = outputArgument.GetResult<Vector3>();
			if (result.DistanceTo(player.Position) < minR * 0.7f)
			{
				continue;
			}
			Ride ride = gw.Ai.SpawnRide(gang, result + new Vector3(0f, 0f, 0.5f), outputArgument2.GetResult<float>(), rnd.Next(2, 5));
			if (ride == null)
			{
				return null;
			}
			foreach (Member item in ride.Crew)
			{
				Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, item.Ped, 1, true);
				Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, item.Ped, 2, true);
				Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, item.Ped, 3, true);
				if (gang.Id == "feds")
				{
					Federals.Arm(item.Ped, rnd);
				}
				GangAi.EnemyBlip(item, gang);
				GangAi.Flash(item, on: true);
			}
			return new Chaser
			{
				Ride = ride
			};
		}
		return null;
	}

	private int UpdateChasers(List<Chaser> list, Ped player, Entity target)
	{
		foreach (Chaser item in list.ToList())
		{
			Vehicle vehicle = item.Ride.Vehicle;
			foreach (Member item2 in item.Ride.Crew)
			{
				if (!item2.Dead && (!item2.Ped.Exists() || item2.Ped.IsDead))
				{
					item2.Dead = true;
					item2.Blip?.Delete();
					item2.Blip = null;
				}
			}
			bool num = item.Ride.Crew.Any((Member m) => !m.Dead);
			bool flag = vehicle == null || !vehicle.Exists() || vehicle.Position.DistanceTo(player.Position) > 650f;
			if (!num || flag)
			{
				ReleaseChaser(item);
				list.Remove(item);
			}
			else if (GSSI.Ui.Ui.Time >= item.NextOrder)
			{
				OrderChaser(item, player, target);
			}
		}
		return list.Count;
	}

	private static void ReleaseChaser(Chaser c)
	{
		foreach (Member item in c.Ride.Crew)
		{
			item.Blip?.Delete();
			item.Blip = null;
			if (item.Ped.Exists())
			{
				if (!item.Ped.IsDead && item.Ped.IsInVehicle())
				{
					Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, item.Ped, item.Ped.CurrentVehicle, 15f, 786603);
				}
				item.Ped.MarkAsNoLongerNeeded();
			}
		}
		GangAi.ReleaseCar(c.Ride.Vehicle);
	}

	private bool RoadNode(Vector3 near, out Vector3 node, out float heading)
	{
		OutputArgument outputArgument = new OutputArgument();
		OutputArgument outputArgument2 = new OutputArgument();
		bool flag = Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, near.X, near.Y, near.Z, outputArgument, outputArgument2, 1, 3f, 0f);
		node = (flag ? outputArgument.GetResult<Vector3>() : Vector3.Zero);
		heading = (flag ? outputArgument2.GetResult<float>() : 0f);
		return flag;
	}

	private bool NearestRoad(Vector3 at, out Vector3 node, out float heading)
	{
		node = Vector3.Zero;
		heading = 0f;
		for (int i = 1; i <= 12; i++)
		{
			OutputArgument outputArgument = new OutputArgument();
			OutputArgument outputArgument2 = new OutputArgument();
			OutputArgument outputArgument3 = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_NTH_CLOSEST_VEHICLE_NODE_WITH_HEADING, at.X, at.Y, at.Z, i, outputArgument, outputArgument2, outputArgument3, 1, 3f, 0f))
			{
				Vector3 result = outputArgument.GetResult<Vector3>();
				float num = result.DistanceTo(at);
				if (num > 250f)
				{
					break;
				}
				if (!(num < 5f))
				{
					node = result;
					heading = outputArgument2.GetResult<float>();
					return true;
				}
			}
		}
		return false;
	}

	private Vector3 LandPointAround(Vector3 from, float minR, float maxR, Func<Vector3, bool> ok = null)
	{
		Vector2 position = new Vector2(from.X, from.Y);
		List<Vector3> list = new List<Vector3>();
		foreach (int districtId in gw.Map.DistrictIds)
		{
			foreach (Zone item in gw.Map.DistrictZones(districtId))
			{
				float num = item.Center.DistanceTo(position);
				if (!(num < minR) && !(num > maxR))
				{
					Vector3 vector = new Vector3(item.Center.X, item.Center.Y, from.Z);
					if (ok == null || ok(vector))
					{
						list.Add(vector);
					}
				}
			}
		}
		if (list.Count != 0)
		{
			return list[rnd.Next(list.Count)];
		}
		return Vector3.Zero;
	}

	private static void Paint(Vehicle v, Gang g)
	{
		if (!(v == null) && g != null)
		{
			Function.Call(Hash.SET_VEHICLE_CUSTOM_PRIMARY_COLOUR, v, g.R, g.G, g.B);
			Function.Call(Hash.SET_VEHICLE_CUSTOM_SECONDARY_COLOUR, v, g.R / 3, g.G / 3, g.B / 3);
		}
	}

	private Vehicle MakeVehicle(string model, Vector3 pos, float heading)
	{
		Model m = ModelCatalog.ToModel(model);
		if (!Spawn.Known(m) || !m.IsVehicle || !Spawn.Load(m, 2000))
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
		return vehicle;
	}

	private static int EntityBlip(Entity e, int sprite, int rgb, string name, bool flash)
	{
		int num = Function.Call<int>(Hash.ADD_BLIP_FOR_ENTITY, e);
		Function.Call(Hash.SET_BLIP_SPRITE, num, sprite);
		Function.Call(Hash.SET_BLIP_COLOUR, num, (rgb << 8) | 0xFF);
		if (flash)
		{
			Function.Call(Hash.SET_BLIP_FLASHES, num, true);
			Function.Call(Hash.SET_BLIP_FLASH_INTERVAL, num, 500);
		}
		new Blip(num).Name = name;
		return num;
	}

	private static void DeleteBlip(ref int b)
	{
		if (b != 0)
		{
			new Blip(b).Delete();
		}
		b = 0;
	}

	private Gang PickChasers(int units)
	{
		if (gw.Feds.Active || (units > 350 && rnd.Next(100) < 30))
		{
			return Federals.Gang;
		}
		string mine = S.MyGangId;
		List<Gang> list = S.Gangs.Where((Gang g) => g.Id != mine && !g.Eliminated && g.Vehicles.Count > 0 && gw.Map.DistrictsOf(g.Id, S).Count > 0 && !gw.Politics.Friendly(g.Id, mine) && (!IslandGangs.IsIslandGang(g.Id) || GssiLife.IslandBiz.OnIsland(Game.Player.Character.Position))).ToList();
		if (list.Count == 0)
		{
			return Federals.Gang;
		}
		return list[rnd.Next(list.Count)];
	}

	public string CantDeal(TraderDef t)
	{
		if (deal != null)
		{
			return Loc.T("deal.busy");
		}
		if (!gw.Enabled || string.IsNullOrEmpty(S.MyGangId))
		{
			return Loc.T("gw.offhint");
		}
		if (ContrabandUnits < 101)
		{
			return Loc.T("deal.need");
		}
		if (t != null && items.Traders.HospitalLeft(t.Id) > 0f)
		{
			return Loc.T("trade.hospital");
		}
		return null;
	}

	public string StartDeal(TraderDef t)
	{
		string text = CantDeal(t);
		if (text != null)
		{
			return text;
		}
		Ped character = Game.Player.Character;
		List<(ItemDef, int)> list = LoadLot();
		int num = list.Sum<(ItemDef, int)>(((ItemDef def, int count) s) => s.count);
		int num2 = list.Sum<(ItemDef, int)>(((ItemDef def, int count) s) => s.def.Price * s.count);
		if (!NearestRoad(character.Position, out var node, out var heading))
		{
			return Loc.T("pw.noroad");
		}
		Vector3 vector = LandPointAround(character.Position, 4500f, 6000f, (Vector3 n) => items.Traders.SpotAllowed == null || items.Traders.SpotAllowed(n));
		if (vector == Vector3.Zero)
		{
			vector = LandPointAround(character.Position, 4500f, 6000f);
		}
		if (vector == Vector3.Zero)
		{
			return Loc.T("pw.noroad");
		}
		string text2 = TruckFor(num);
		Vehicle vehicle = MakeVehicle(text2, node + new Vector3(0f, 0f, 0.5f), heading);
		if (vehicle == null)
		{
			return Loc.T("pw.fail");
		}
		Gang gang = S.Find(S.MyGangId);
		Paint(vehicle, gang);
		Vehicle vehicle2 = null;
		if (text2 == "phantom")
		{
			Vector3 vector2 = -vehicle.ForwardVector * 10f;
			vehicle2 = MakeVehicle("trailers", vehicle.Position + vector2, heading);
			if (vehicle2 != null)
			{
				Paint(vehicle2, gang);
				Function.Call(Hash.ATTACH_VEHICLE_TO_TRAILER, vehicle, vehicle2, 1f);
			}
		}
		foreach (var item3 in list)
		{
			ItemDef item = item3.Item1;
			int item2 = item3.Item2;
			int num3 = Math.Min(item2, items.Inv.Count(item.Id));
			if (num3 > 0)
			{
				items.Inv.Remove(item.Id, num3);
			}
			if (item2 > num3)
			{
				items.Stash.TakeOut(item.Id, item2 - num3);
			}
		}
		routeToBuyer = false;
		deal = new Deal
		{
			Trader = t,
			Cargo = list,
			Units = num,
			Value = num2,
			Truck = vehicle,
			Trailer = vehicle2,
			Start = node,
			Dest = vector,
			Chasers = PickChasers(num),
			ChasersTotal = ChasersFor(num),
			Deadline = GSSI.Ui.Ui.Time + 1200f
		};
		deal.TruckBlip = EntityBlip(vehicle, 477, gang?.Color ?? 16777215, Loc.T("deal.truck"), flash: false);
		Function.Call(Hash.SET_BLIP_ROUTE, deal.TruckBlip, true);
		deal.DestBlip = BlipReg.Add(Function.Call<int>(Hash.ADD_BLIP_FOR_COORD, vector.X, vector.Y, vector.Z));
		Function.Call(Hash.SET_BLIP_SPRITE, deal.DestBlip, 52);
		Function.Call(Hash.SET_BLIP_COLOUR, deal.DestBlip, 2);
		new Blip(deal.DestBlip).Name = t.Name;
		gw.Ai.SetAttitude(deal.Chasers.Id, Relationship.Hate);
		Toast.Show(Loc.T("deal.title"), string.Format("{0} {1} → {2}", num, Loc.T("deal.units"), t.Name), new Col(242, 197, 17), Loc.T("deal.start.note"));
		Log.Write($"Big deal: {num} units worth ${num2} to {t.Id} in a {text2}; chasers {deal.Chasers.Id} x{deal.ChasersTotal}.");
		return null;
	}

	private void TickDeal(Ped p)
	{
		Deal deal = this.deal;
		DealHint = null;
		if (p.IsDead)
		{
			EndDeal(Loc.T("deal.lost.dead"), success: false);
			return;
		}
		if (deal.Truck == null || !deal.Truck.Exists() || deal.Truck.IsDead)
		{
			EndDeal(Loc.T("deal.lost.truck"), success: false);
			return;
		}
		if (GSSI.Ui.Ui.Time > deal.Deadline)
		{
			EndDeal(Loc.T("deal.lost.time"), success: false);
			return;
		}
		bool flag = p.IsInVehicle(deal.Truck);
		if (flag != routeToBuyer)
		{
			routeToBuyer = flag;
			Function.Call(Hash.SET_BLIP_ROUTE, deal.TruckBlip, !flag);
			Function.Call(Hash.SET_BLIP_ROUTE, deal.DestBlip, flag);
		}
		float num = new Vector2(deal.Truck.Position.X, deal.Truck.Position.Y).DistanceTo(new Vector2(deal.Dest.X, deal.Dest.Y));
		if (!deal.DestOnRoad && num < 450f && RoadNode(deal.Dest, out var node, out var _))
		{
			deal.Dest = node;
			deal.DestOnRoad = true;
			Function.Call(Hash.SET_BLIP_COORDS, deal.DestBlip, node.X, node.Y, node.Z);
		}
		float num2 = (deal.DestOnRoad ? deal.Truck.Position.DistanceTo(deal.Dest) : num);
		int num3 = (int)(deal.Deadline - GSSI.Ui.Ui.Time);
		DealHint = string.Format("{0}: {1}  {2:0} m  {3}:{4:00}", Loc.T("deal.title"), deal.Trader.Name, num2, num3 / 60, num3 % 60);
		if (deal.DestOnRoad && num2 < 220f && (deal.Buyer == null || !deal.Buyer.Exists()))
		{
			Model m = new Model(deal.Trader.Model);
			if (Spawn.Known(m) && Spawn.Load(m))
			{
				deal.Buyer = Spawn.Ped(m, deal.Dest + new Vector3(3f, 3f, 0.5f));
				m.MarkAsNoLongerNeeded();
				if (deal.Buyer != null && deal.Buyer.Exists())
				{
					deal.Buyer.IsPersistent = true;
					deal.Buyer.BlockPermanentEvents = true;
					deal.Buyer.IsInvincible = true;
					Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, deal.Buyer, "WORLD_HUMAN_STAND_IMPATIENT", 0, true);
				}
			}
		}
		if (deal.DestOnRoad && num2 < 150f)
		{
			Function.Call(Hash.DRAW_MARKER, 1, deal.Dest.X, deal.Dest.Y, deal.Dest.Z - 1f, 0f, 0f, 0f, 0f, 0f, 0f, 8f, 8f, 1.5f, 242, 197, 17, 120, false, false, 2, false, null, null, false);
		}
		if (deal.DestOnRoad && num2 < 9f && deal.Truck.Speed < 2f)
		{
			CompleteDeal();
			return;
		}
		bool num4 = deal.Truck.Position.DistanceTo(deal.Start) > 250f && p.IsInVehicle(deal.Truck);
		int num5 = UpdateChasers(deal.Chase, p, deal.Truck);
		if (!num4 || deal.ChasersSpawned >= deal.ChasersTotal || num5 >= 3 || !(GSSI.Ui.Ui.Time >= deal.NextChaser))
		{
			return;
		}
		deal.NextChaser = GSSI.Ui.Ui.Time + 6f;
		Chaser chaser = SpawnChaser(deal.Chasers, p, 140f, 240f);
		if (chaser != null)
		{
			deal.Chase.Add(chaser);
			deal.ChasersSpawned++;
			OrderChaser(chaser, p, deal.Truck);
			if (deal.ChasersSpawned == 1)
			{
				Toast.Show(Loc.T("deal.chase"), deal.Chasers.Name, Col.Rgb(deal.Chasers.Color), Loc.T("deal.chase.note"));
			}
		}
	}

	private void CompleteDeal()
	{
		Deal deal = this.deal;
		int num = Payout(deal.Value);
		Wallet.Money += num;
		items.Traders.BulkDeal(deal.Trader.Id, deal.Cargo, 0.15f);
		Stats.Add("deals", 1L);
		Stats.Add("deal.units", deal.Units);
		gw.Politics.AddAuthority(Math.Min(5f, (float)deal.Units / 100f));
		Gfx.Sound("Mission_Pass_Notify", "DLC_HEISTS_GENERAL_FRONTEND_SOUNDS");
		Toast.Show(Loc.T("deal.done"), $"+${num:N0}", new Col(110, 210, 120), string.Format("{0}: {1} {2}", deal.Trader.Name, deal.Units, Loc.T("deal.units")));
		Log.Write($"Big deal done: {deal.Units} units, paid ${num}.");
		EndDeal(null, success: true);
	}

	private void EndDeal(string reason, bool success)
	{
		Deal deal = this.deal;
		if (deal == null)
		{
			return;
		}
		DeleteBlip(ref deal.TruckBlip);
		DeleteBlip(ref deal.DestBlip);
		foreach (Chaser item in deal.Chase)
		{
			ReleaseChaser(item);
		}
		deal.Chase.Clear();
		gw.Ai.SetAttitude(deal.Chasers.Id, Relationship.Neutral);
		if (deal.Buyer != null && deal.Buyer.Exists())
		{
			deal.Buyer.IsInvincible = false;
			Function.Call(Hash.CLEAR_PED_TASKS, deal.Buyer);
			Function.Call(Hash.TASK_WANDER_STANDARD, deal.Buyer, 10f, 10);
			deal.Buyer.MarkAsNoLongerNeeded();
		}
		GangAi.ReleaseCar(deal.Trailer);
		GangAi.ReleaseCar(deal.Truck);
		this.deal = null;
		DealHint = null;
		if (!success && reason != null)
		{
			Toast.Show(Loc.T("deal.failed"), reason, Theme.Accent, string.Format("{0} {1} {2}", deal.Units, Loc.T("deal.units"), Loc.T("deal.gone")));
			Log.Write("Big deal failed: " + reason + ".");
		}
	}

	public bool StartRival(bool near = false)
	{
		if (rival != null || !gw.Enabled || !gw.Map.Loaded)
		{
			return false;
		}
		Ped p = Game.Player.Character;
		if (p == null || !p.Exists() || p.IsDead)
		{
			return false;
		}
		string mine = S.MyGangId;
		List<Gang> list = S.Gangs.Where((Gang g) => g.Id != mine && !g.Eliminated && gw.Map.DistrictsOf(g.Id, S).Count > 0 && (string.IsNullOrEmpty(mine) || !gw.Politics.AtPeace(g.Id, mine)) && (!IslandGangs.IsIslandGang(g.Id) || GssiLife.IslandBiz.OnIsland(Game.Player.Character.Position))).ToList();
		if (list.Count == 0)
		{
			return false;
		}
		Gang gang = list[rnd.Next(list.Count)];
		Vector3 vector = (near ? LandPointAround(p.Position, 500f, 800f) : LandPointAround(p.Position, 2000f, 2800f));
		if (vector == Vector3.Zero)
		{
			return false;
		}
		Vector3 vector2 = LandPointAround(vector, 1800f, 2600f, (Vector3 n) => new Vector2(n.X, n.Y).DistanceTo(new Vector2(p.Position.X, p.Position.Y)) > 1500f);
		if (vector2 == Vector3.Zero)
		{
			return false;
		}
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		int num = rnd.Next(30, 71);
		int num2 = rnd.Next(5000, 12001);
		int num3 = 0;
		int num4 = 0;
		for (int i = 0; num4 < num && i < 400; i++)
		{
			ItemDef itemDef = ItemCatalog.Roll(ItemCategory.Gang, rnd);
			if (!IsContraband(itemDef))
			{
				continue;
			}
			if (num3 + itemDef.Price > num2)
			{
				if (itemDef.Rarity > Rarity.Common)
				{
					continue;
				}
				if ((float)(num3 + itemDef.Price) > (float)num2 * 1.1f)
				{
					break;
				}
			}
			dictionary[itemDef.Id] = (dictionary.TryGetValue(itemDef.Id, out var value) ? value : 0) + 1;
			num3 += itemDef.Price;
			num4++;
		}
		if (num4 == 0)
		{
			return false;
		}
		float num5 = vector.DistanceTo(vector2);
		rival = new Rival
		{
			Gang = gang,
			From = vector,
			To = vector2,
			StartAt = GSSI.Ui.Ui.Time,
			Duration = num5 / 9f + 60f,
			Cargo = dictionary.Select((KeyValuePair<string, int> kv) => (ItemCatalog.Get(kv.Key), Value: kv.Value)).ToList(),
			Units = num4,
			Value = num3
		};
		rival.Blip = BlipReg.Add(Function.Call<int>(Hash.ADD_BLIP_FOR_COORD, vector.X, vector.Y, vector.Z));
		Function.Call(Hash.SET_BLIP_SPRITE, rival.Blip, 477);
		Function.Call(Hash.SET_BLIP_COLOUR, rival.Blip, (gang.Color << 8) | 0xFF);
		Function.Call(Hash.SET_BLIP_FLASHES, rival.Blip, true);
		Function.Call(Hash.SET_BLIP_FLASH_INTERVAL, rival.Blip, 500);
		new Blip(rival.Blip).Name = Loc.T("ship.blip") + ": " + gang.Name;
		Toast.Show(Loc.T("ship.title"), gang.Name, Col.Rgb(gang.Color), Loc.T("ship.note"));
		Gfx.Sound("Hack_Success", "DLC_HEIST_BIOLAB_PREP_HACKING_SOUNDS");
		Log.Write($"Rival shipment: {gang.Id}, {num4} units worth ${num3}, {num5:0} m from {vector.X:0},{vector.Y:0}.");
		return true;
	}

	private Vector3 RivalVirtualPos(Rival r)
	{
		float amount = Math.Min(1f, (GSSI.Ui.Ui.Time - r.StartAt) / r.Duration);
		return Vector3.Lerp(r.From, r.To, amount);
	}

	private void TickRival(Ped p)
	{
		Rival rival = this.rival;
		RivalHint = null;
		if (p.IsDead)
		{
			EndRival(null);
			return;
		}
		if (rival.Truck == null)
		{
			Vector3 vector = RivalVirtualPos(rival);
			Function.Call(Hash.SET_BLIP_COORDS, rival.Blip, vector.X, vector.Y, vector.Z);
			if (GSSI.Ui.Ui.Time - rival.StartAt > rival.Duration)
			{
				EndRival(Loc.T("ship.missed"));
			}
			else if (p.Position.DistanceTo(vector) < 380f)
			{
				SpawnRivalTruck(rival, vector, p);
			}
			return;
		}
		if (!rival.Truck.Exists())
		{
			EndRival(Loc.T("ship.missed"));
			return;
		}
		foreach (Member item in rival.Crew)
		{
			if (!item.Dead && (!item.Ped.Exists() || item.Ped.IsDead))
			{
				item.Dead = true;
				item.Blip?.Delete();
				item.Blip = null;
			}
		}
		if (!rival.CrewDown)
		{
			if (!rival.Crew.All((Member m) => m.Dead))
			{
				float num = p.Position.DistanceTo(rival.Truck.Position);
				if (new Vector2(rival.Truck.Position.X, rival.Truck.Position.Y).DistanceTo(new Vector2(rival.To.X, rival.To.Y)) < 30f || num > 900f)
				{
					EndRival(Loc.T("ship.missed"));
					return;
				}
				if (rival.Crew.Any((Member m) => !m.Dead && m.Ped.HasBeenDamagedBy(p)) || rival.Truck.HasBeenDamagedBy(p))
				{
					foreach (Member item2 in rival.Crew.Where((Member m) => !m.Dead && m.Ped.Exists()))
					{
						if (!item2.Ped.IsInCombat)
						{
							Function.Call(Hash.TASK_COMBAT_PED, item2.Ped, p, 0, 16);
						}
					}
				}
				RivalHint = string.Format("{0}: {1}  {2:0} m", Loc.T("ship.blip"), rival.Gang.Name, num);
				return;
			}
			rival.CrewDown = true;
			rival.BackupLeft = rnd.Next(2, 5);
			DeleteBlip(ref rival.Blip);
			rival.Blip = EntityBlip(rival.Truck, 477, 5294180, Loc.T("ship.loot"), flash: true);
			gw.Ai.SetAttitude(rival.Gang.Id, Relationship.Hate);
			Toast.Show(Loc.T("ship.crewdown"), rival.Gang.Name, Col.Rgb(rival.Gang.Color), Loc.T("ship.crewdown.note"));
		}
		UpdateChasers(rival.Backup, p, rival.Truck);
		if (rival.BackupLeft > 0 && GSSI.Ui.Ui.Time >= rival.NextBackup)
		{
			rival.NextBackup = GSSI.Ui.Ui.Time + 7f;
			Chaser chaser = SpawnChaser(rival.Gang, p, 120f, 220f);
			if (chaser != null)
			{
				rival.Backup.Add(chaser);
				rival.BackupLeft--;
				OrderChaser(chaser, p, rival.Truck);
			}
		}
		float num2 = p.Position.DistanceTo(rival.Truck.Position);
		RivalHint = string.Format("{0}  {1:0} m", Loc.T("ship.loot"), num2);
		if (!p.IsInVehicle() && num2 < 4.5f)
		{
			LootRival();
		}
		else if (num2 > 900f)
		{
			EndRival(Loc.T("ship.missed"));
		}
	}

	private void SpawnRivalTruck(Rival r, Vector3 at, Ped p)
	{
		if (!RoadNode(at, out var node, out var heading))
		{
			return;
		}
		Vector3 vector = r.To - node;
		float num = (float)(Math.Atan2(0f - vector.X, vector.Y) * 180.0 / Math.PI);
		if (Math.Abs((heading - num + 540f) % 360f - 180f) > 90f)
		{
			heading = (heading + 180f) % 360f;
		}
		Vehicle vehicle = MakeVehicle((r.Units > 50) ? "mule" : "speedo", node + new Vector3(0f, 0f, 0.5f), heading);
		if (vehicle == null)
		{
			return;
		}
		Paint(vehicle, r.Gang);
		r.Truck = vehicle;
		VehicleSeat[] array = new VehicleSeat[2]
		{
			VehicleSeat.Driver,
			VehicleSeat.Passenger
		};
		foreach (VehicleSeat vehicleSeat in array)
		{
			Ped ped = gw.Ai.SpawnGangPed(r.Gang, node + new Vector3(0f, 0f, 2f));
			if (!(ped == null))
			{
				Function.Call(Hash.SET_PED_INTO_VEHICLE, ped, vehicle, (int)vehicleSeat);
				Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 3, true);
				Member member = new Member
				{
					Ped = ped
				};
				GangAi.EnemyBlip(member, r.Gang);
				r.Crew.Add(member);
			}
		}
		if (r.Crew.Count == 0)
		{
			vehicle.Delete();
			r.Truck = null;
		}
		else
		{
			GangAi.DriveTo(r.Crew[0].Ped, vehicle, r.To, 18f, 786603, 10f);
			DeleteBlip(ref r.Blip);
			r.Blip = EntityBlip(vehicle, 477, r.Gang.Color, Loc.T("ship.blip") + ": " + r.Gang.Name, flash: true);
		}
	}

	private void LootRival()
	{
		Rival rival = this.rival;
		foreach (var (itemDef, n) in rival.Cargo)
		{
			items.Inv.Add(itemDef.Id, n);
		}
		Stats.Add("hijacks", 1L);
		gw.Politics.AddOpinion(rival.Gang.Id, S.MyGangId, "op.hijack", -15f, 2f);
		gw.Politics.AddAuthority(1f);
		Gfx.Sound("PICK_UP");
		Toast.Show(Loc.T("ship.taken"), string.Format("{0} {1}  (~${2:N0})", rival.Units, Loc.T("deal.units"), rival.Value), new Col(110, 210, 120), rival.Gang.Name);
		Log.Write($"Rival shipment of {rival.Gang.Id} taken: {rival.Units} units, ${rival.Value}.");
		EndRival(null);
	}

	private void EndRival(string reason)
	{
		Rival rival = this.rival;
		if (rival == null)
		{
			return;
		}
		DeleteBlip(ref rival.Blip);
		foreach (Chaser item in rival.Backup)
		{
			ReleaseChaser(item);
		}
		foreach (Member item2 in rival.Crew)
		{
			item2.Blip?.Delete();
			if (item2.Ped.Exists())
			{
				item2.Ped.MarkAsNoLongerNeeded();
			}
		}
		GangAi.ReleaseCar(rival.Truck);
		if (rival.CrewDown)
		{
			gw.Ai.SetAttitude(rival.Gang.Id, Relationship.Neutral);
		}
		this.rival = null;
		RivalHint = null;
		if (reason != null)
		{
			Toast.Show(Loc.T("ship.title"), reason, Theme.Accent, rival.Gang.Name);
		}
	}

	public void Tick()
	{
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return;
		}
		if (!gw.Enabled)
		{
			Shutdown();
			return;
		}
		if (deal != null)
		{
			TickDeal(character);
		}
		if (rival != null)
		{
			TickRival(character);
		}
		else
		{
			if (!gw.Map.Loaded || string.IsNullOrEmpty(S.MyGangId))
			{
				return;
			}
			if (S.NextShipRoll <= 0f)
			{
				S.NextShipRoll = S.PlayTime + (float)S.ShipIntervalMinutes * 60f;
			}
			if (S.PlayTime >= S.NextShipRoll)
			{
				S.NextShipRoll = S.PlayTime + (float)Math.Max(5, S.ShipIntervalMinutes) * 60f;
				if (rnd.Next(100) < S.ShipChance && !character.IsDead && !gw.Possession.Active)
				{
					StartRival();
				}
			}
		}
	}

	public void Shutdown()
	{
		if (deal != null)
		{
			foreach (var (itemDef, n) in deal.Cargo)
			{
				items.Inv.Add(itemDef.Id, n);
			}
			EndDeal(null, success: false);
		}
		if (rival != null)
		{
			EndRival(null);
		}
	}
}
