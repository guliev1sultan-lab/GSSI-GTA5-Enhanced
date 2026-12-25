using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Jobs;

public class OnlineTraffic
{
	public const string Id = "onlinetraffic";

	public const int DefaultShare = 30;

	private static readonly HashSet<int> TrafficClasses = new HashSet<int>
	{
		0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
		12
	};

	private readonly SideJobs jobs;

	private readonly Random rnd = new Random();

	private List<int> models;

	private readonly HashSet<int> modelSet = new HashSet<int>();

	private readonly HashSet<int> armed = new HashSet<int>();

	private readonly HashSet<int> seen = new HashSet<int>();

	private readonly HashSet<int> swapped = new HashSet<int>();

	private float nextScan;

	private float nextPrune;

	private int lastDriven;

	private static readonly string[] Silly = new string[50]
	{
		"veto", "veto2", "monster", "monster3", "monster4", "monster5", "monstrociti", "marshall", "rcbandito", "minitank",
		"cerberus", "cerberus2", "cerberus3", "bruiser", "bruiser2", "bruiser3", "brutus", "brutus2", "brutus3", "dominator4",
		"dominator5", "dominator6", "impaler2", "impaler3", "impaler4", "imperator", "imperator2", "imperator3", "issi4", "issi5",
		"issi6", "slamvan4", "slamvan5", "slamvan6", "zr380", "zr3802", "zr3803", "deathbike", "deathbike2", "deathbike3",
		"scarab", "scarab2", "scarab3", "dune2", "dune4", "dune5", "phantom2", "boxville5", "zhaba", "trophytruck2"
	};

	private List<int> all;

	private const int PoolCars = 5;

	private const int PoolBikes = 2;

	private const int UsesPerModel = 3;

	private const int MaxKept = 40;

	private const float KeepDistance = 280f;

	private readonly List<int> pool = new List<int>();

	private readonly Dictionary<int, int> uses = new Dictionary<int, int>();

	private readonly List<(Vehicle car, Ped driver)> kept = new List<(Vehicle, Ped)>();

	private float nextLog;

	public bool Enabled => jobs.IsEnabled("onlinetraffic");

	public int SwappedCount { get; private set; }

	public int ModelCount => Models().Count;

	public OnlineTraffic(SideJobs jobs)
	{
		this.jobs = jobs;
	}

	public static IEnumerable<int> DefaultBlocked()
	{
		return Silly.Select((string n) => Game.GenerateHash(n));
	}

	public List<int> AllModels()
	{
		Models();
		return all;
	}

	public void ListChanged()
	{
		models = null;
		HashSet<int> trafficBlocked = jobs.TrafficBlocked;
		foreach (int item in pool.Where(trafficBlocked.Contains).ToList())
		{
			Release(item);
		}
	}

	private List<int> Models()
	{
		if (models != null)
		{
			return models;
		}
		if (all != null)
		{
			HashSet<int> blockedNow = jobs.TrafficBlocked;
			models = all.Where((int h) => !blockedNow.Contains(h)).ToList();
			return models;
		}
		all = new List<int>();
		models = new List<int>();
		int num = Function.Call<int>(Hash.GET_NUM_DLC_VEHICLES);
		for (int i = 0; i < num; i++)
		{
			int num2 = Function.Call<int>(Hash.GET_DLC_VEHICLE_MODEL, i);
			if (num2 != 0 && Function.Call<bool>(Hash.IS_MODEL_IN_CDIMAGE, num2) && Function.Call<bool>(Hash.IS_MODEL_A_VEHICLE, num2) && TrafficClasses.Contains(Function.Call<int>(Hash.GET_VEHICLE_CLASS_FROM_NAME, num2)))
			{
				bool num3 = Function.Call<bool>(Hash.IS_THIS_MODEL_A_CAR, num2);
				bool flag = Function.Call<bool>(Hash.IS_THIS_MODEL_A_BIKE, num2);
				if ((num3 || flag) && modelSet.Add(num2))
				{
					all.Add(num2);
				}
			}
		}
		HashSet<int> blocked = jobs.TrafficBlocked;
		models = all.Where((int h) => !blocked.Contains(h)).ToList();
		Log.Write($"Online traffic: {all.Count} DLC vehicles of {num} fit traffic, {all.Count - models.Count} blocked.");
		return models;
	}

	public void Tick(Ped player)
	{
		if (!Enabled)
		{
			DropAll();
			return;
		}
		float time = GSSI.Ui.Ui.Time;
		TrackDriven(player);
		if (time >= nextPrune)
		{
			nextPrune = time + 30f;
			Prune();
		}
		if (time < nextScan)
		{
			return;
		}
		nextScan = time + 0.25f;
		if (Models().Count == 0)
		{
			return;
		}
		Keep(player);
		FillPool();
		if (time >= nextLog)
		{
			nextLog = time + 60f;
			Log.Write($"Online traffic: {SwappedCount} swapped, {kept.Count} kept, {pool.Count(Loaded)} models ready.");
		}
		int trafficShare = jobs.TrafficShare;
		int num = 0;
		Vehicle[] nearbyVehicles = World.GetNearbyVehicles(player.Position, 260f);
		foreach (Vehicle vehicle in nearbyVehicles)
		{
			if (seen.Contains(vehicle.Handle))
			{
				continue;
			}
			if (!Candidate(vehicle, player))
			{
				seen.Add(vehicle.Handle);
			}
			else
			{
				if (!Unseen(vehicle, player))
				{
					continue;
				}
				bool bike = vehicle.Model.IsBike;
				List<int> list = pool.Where((int m) => Loaded(m) && Function.Call<bool>(Hash.IS_THIS_MODEL_A_BIKE, m) == bike).ToList();
				if (list.Count == 0)
				{
					continue;
				}
				seen.Add(vehicle.Handle);
				if (rnd.Next(100) < trafficShare)
				{
					int num2 = list[rnd.Next(list.Count)];
					Swap(vehicle, num2);
					uses[num2] = (uses.TryGetValue(num2, out var value) ? value : 0) + 1;
					if (armed.Contains(num2) || uses[num2] >= 3)
					{
						Release(num2);
					}
					if (++num >= 3)
					{
						break;
					}
				}
			}
		}
	}

	private static bool Loaded(int m)
	{
		return Function.Call<bool>(Hash.HAS_MODEL_LOADED, m);
	}

	private void FillPool()
	{
		int num = pool.Count((int m) => !Function.Call<bool>(Hash.IS_THIS_MODEL_A_BIKE, m));
		int num2 = pool.Count - num;
		for (int i = 0; i < 20; i++)
		{
			if (num >= 5 && num2 >= 2)
			{
				break;
			}
			int num3 = Pick();
			if (num3 == 0 || pool.Contains(num3))
			{
				continue;
			}
			bool flag = Function.Call<bool>(Hash.IS_THIS_MODEL_A_BIKE, num3);
			if (!(flag ? (num2 >= 2) : (num >= 5)))
			{
				Function.Call(Hash.REQUEST_MODEL, num3);
				pool.Add(num3);
				uses[num3] = 0;
				if (flag)
				{
					num2++;
				}
				else
				{
					num++;
				}
			}
		}
	}

	private void Release(int model)
	{
		pool.Remove(model);
		uses.Remove(model);
		Function.Call(Hash.SET_MODEL_AS_NO_LONGER_NEEDED, model);
	}

	private void Keep(Ped player)
	{
		for (int num = kept.Count - 1; num >= 0; num--)
		{
			var (vehicle, ped) = kept[num];
			if (!vehicle.Exists() || vehicle.IsDead || vehicle.Position.DistanceTo(player.Position) > 280f || vehicle == player.CurrentVehicle || ped == null || !ped.Exists() || ped.IsDead || !ped.IsInVehicle(vehicle) || kept.Count > 40)
			{
				if (vehicle.Exists())
				{
					vehicle.MarkAsNoLongerNeeded();
				}
				if (ped != null && ped.Exists())
				{
					ped.MarkAsNoLongerNeeded();
				}
				kept.RemoveAt(num);
			}
		}
	}

	public void DropAll()
	{
		foreach (int item in pool.ToList())
		{
			Release(item);
		}
		foreach (var (vehicle, ped) in kept)
		{
			if (vehicle.Exists())
			{
				vehicle.MarkAsNoLongerNeeded();
			}
			if (ped != null && ped.Exists())
			{
				ped.MarkAsNoLongerNeeded();
			}
		}
		kept.Clear();
	}

	private int Pick()
	{
		List<int> list = Models();
		if (list.Count == 0)
		{
			return 0;
		}
		for (int i = 0; i < 8; i++)
		{
			int num = list[rnd.Next(list.Count)];
			if (!armed.Contains(num))
			{
				return num;
			}
		}
		return 0;
	}

	private bool Candidate(Vehicle v, Ped player)
	{
		if (!v.Exists() || v.IsDead || modelSet.Contains(v.Model.Hash))
		{
			return false;
		}
		if (Function.Call<bool>(Hash.IS_ENTITY_A_MISSION_ENTITY, v))
		{
			return false;
		}
		if (v == player.LastVehicle || v == player.CurrentVehicle)
		{
			return false;
		}
		if (!TrafficClasses.Contains((int)v.ClassType))
		{
			return false;
		}
		Ped driver = v.Driver;
		if (driver == null || !driver.Exists() || driver.IsDead || Function.Call<bool>(Hash.IS_PED_A_PLAYER, driver))
		{
			return false;
		}
		if (Function.Call<bool>(Hash.IS_ENTITY_A_MISSION_ENTITY, driver))
		{
			return false;
		}
		return v.PassengerCount == 0;
	}

	private static bool Unseen(Vehicle v, Ped player)
	{
		float num = v.Position.DistanceTo(player.Position);
		if (num > 35f)
		{
			if (!(num > 100f))
			{
				return !v.IsOnScreen;
			}
			return true;
		}
		return false;
	}

	private bool Swap(Vehicle old, int model)
	{
		Vector3 position = old.Position;
		float heading = old.Heading;
		float speed = old.Speed;
		Ped driver = old.Driver;
		Vehicle vehicle = Spawn.Vehicle(new Model(model), position + new Vector3(0f, 0f, 40f), heading);
		if (vehicle == null || !vehicle.Exists())
		{
			return false;
		}
		if (Function.Call<bool>(Hash.DOES_VEHICLE_HAVE_WEAPONS, vehicle))
		{
			armed.Add(model);
			vehicle.Delete();
			return false;
		}
		Function.Call(Hash.SET_PED_INTO_VEHICLE, driver, vehicle, -1);
		old.Delete();
		vehicle.Position = position;
		vehicle.Heading = heading;
		Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, vehicle, 5f);
		Function.Call(Hash.SET_VEHICLE_ENGINE_ON, vehicle, true, true, false);
		if (speed > 1f)
		{
			Function.Call(Hash.SET_VEHICLE_FORWARD_SPEED, vehicle, speed);
		}
		Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, driver, vehicle, 17f, 786603);
		seen.Add(vehicle.Handle);
		swapped.Add(vehicle.Handle);
		SwappedCount++;
		driver.IsPersistent = true;
		kept.Add((vehicle, driver));
		return true;
	}

	private void TrackDriven(Ped player)
	{
		Vehicle currentVehicle = player.CurrentVehicle;
		if (!(currentVehicle == null) && currentVehicle.Exists() && currentVehicle.Handle != lastDriven && player.SeatIndex == VehicleSeat.Driver)
		{
			lastDriven = currentVehicle.Handle;
			if (swapped.Contains(currentVehicle.Handle))
			{
				jobs.OnlineCarDriven(currentVehicle.Model.Hash);
			}
		}
	}

	private void Prune()
	{
		seen.RemoveWhere((int h) => !Function.Call<bool>(Hash.DOES_ENTITY_EXIST, h));
		swapped.RemoveWhere((int h) => !Function.Call<bool>(Hash.DOES_ENTITY_EXIST, h));
	}
}
