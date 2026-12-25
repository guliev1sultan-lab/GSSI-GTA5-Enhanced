using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Jobs;

public class Density
{
	public const int Default = 100;

	public const int Max = 500;

	private const int MaxPeds = 100;

	private const int MaxCars = 80;

	private const int WorldPedLimit = 170;

	private const int WorldCarLimit = 170;

	private const int PedFloor = 20;

	private const int CarFloor = 12;

	private const float PedRadius = 90f;

	private const float CarRadius = 170f;

	private const float PedDrop = 130f;

	private const float CarDrop = 230f;

	private readonly SideJobs jobs;

	private readonly Random rnd = new Random();

	private readonly List<Ped> peds = new List<Ped>();

	private readonly List<(Vehicle car, Ped driver)> cars = new List<(Vehicle, Ped)>();

	private float nextCount;

	private float nextWorld;

	private float nextPedSpawn;

	private float nextCarSpawn;

	private float nextLog;

	private float pedBase;

	private float carBase;

	private int pedTarget;

	private int carTarget;

	private int ambientPeds;

	private int ambientCars;

	private int lastPp = 100;

	private int lastTp = 100;

	private int worldPeds;

	private int worldCars;

	private int pedTries;

	private int pedNoSpot;

	private int pedSeen;

	private int pedMade;

	private int carTries;

	private int carNoNode;

	private int carSeen;

	private int carBlocked;

	private int carMade;

	public int ExtraPeds => peds.Count;

	public int ExtraCars => cars.Count;

	public Density(SideJobs jobs)
	{
		this.jobs = jobs;
	}

	public void Tick(Ped player)
	{
		int pedDensity = jobs.PedDensity;
		int trafficDensity = jobs.TrafficDensity;
		Multipliers(pedDensity, trafficDensity);
		float time = GSSI.Ui.Ui.Time;
		Prune(player);
		if (time >= nextWorld)
		{
			nextWorld = time + 0.5f;
			worldPeds = World.GetAllPeds().Length;
			worldCars = World.GetAllVehicles().Length;
		}
		if (time >= nextCount)
		{
			nextCount = time + 2f;
			ambientPeds = AmbientPeds(player);
			ambientCars = AmbientCars(player);
			pedBase = Math.Max(ambientPeds, pedBase - 1f);
			carBase = Math.Max(ambientCars, carBase - 1f);
			pedTarget = ((pedDensity > 100) ? Math.Min(MaxPeds, (int)Math.Round(Math.Max(pedBase, 20f) * (float)(pedDensity - 100) / 100f)) : 0);
			carTarget = ((trafficDensity > 100) ? Math.Min(80, (int)Math.Round(Math.Max(carBase, 12f) * (float)(trafficDensity - 100) / 100f)) : 0);
		}
		if (peds.Count > pedTarget + 8)
		{
			DropFarthestPeds(player, peds.Count - pedTarget);
		}
		if (cars.Count > carTarget + 4)
		{
			DropFarthestCars(player, cars.Count - carTarget);
		}
		if ((pedDensity > 100 || trafficDensity > 100) && time >= nextLog)
		{
			nextLog = time + 15f;
			Log.Write($"Density: peds {pedDensity}% ambient {ambientPeds} extras {peds.Count}/{pedTarget} (tries {pedTries}, no spot {pedNoSpot}, seen {pedSeen}, made {pedMade}); " + $"traffic {trafficDensity}% ambient {ambientCars} extras {cars.Count}/{carTarget} (tries {carTries}, no node {carNoNode}, seen {carSeen}, blocked {carBlocked}, made {carMade}); " + $"world peds {worldPeds}, vehicles {worldCars}");
			pedTries = (pedNoSpot = (pedSeen = (pedMade = (carTries = (carNoNode = (carSeen = (carBlocked = (carMade = 0))))))));
		}
		if (player.IsDead || Game.IsCutsceneActive || Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS))
		{
			return;
		}
		for (int i = 0; i < 2; i++)
		{
			if (peds.Count >= pedTarget)
			{
				break;
			}
			if (!(time >= nextPedSpawn))
			{
				break;
			}
			if (SpawnPeds(player))
			{
				nextPedSpawn = time + 0.12f;
			}
			else
			{

				nextPedSpawn = time + 0.05f;
			}
		}
		if (cars.Count < carTarget && time >= nextCarSpawn)
		{
			nextCarSpawn = time + (SpawnCar(player) ? 0.35f : 0.15f);
		}
	}

	private void Multipliers(int pp, int tp)
	{
		if (pp != 100)
		{
			float num = Math.Min(1f, (float)pp / 100f);
			Function.Call(Hash.SET_PED_DENSITY_MULTIPLIER_THIS_FRAME, num);
			Function.Call(Hash.SET_SCENARIO_PED_DENSITY_MULTIPLIER_THIS_FRAME, num, num);
			if (pp > 100)
			{
				Function.Call(Hash.SET_PED_POPULATION_BUDGET, 3);
				Function.Call(Hash.SET_REDUCE_PED_MODEL_BUDGET, false);
			}
		}
		if (tp != 100)
		{
			float num2 = Math.Min(1f, (float)tp / 100f);
			Function.Call(Hash.SET_VEHICLE_DENSITY_MULTIPLIER_THIS_FRAME, num2);
			Function.Call(Hash.SET_RANDOM_VEHICLE_DENSITY_MULTIPLIER_THIS_FRAME, num2);
			Function.Call(Hash.SET_PARKED_VEHICLE_DENSITY_MULTIPLIER_THIS_FRAME, num2);
			if (tp > 100)
			{
				Function.Call(Hash.SET_VEHICLE_POPULATION_BUDGET, 3);
				Function.Call(Hash.SET_REDUCE_VEHICLE_MODEL_BUDGET, false);
			}
		}
		if (pp > lastPp)
		{
			Function.Call(Hash.INSTANTLY_FILL_PED_POPULATION);
		}
		if (tp > lastTp)
		{
			Function.Call(Hash.INSTANTLY_FILL_VEHICLE_POPULATION);
		}
		lastPp = pp;
		lastTp = tp;
	}

	private static int AmbientPeds(Ped player)
	{
		return World.GetNearbyPeds(player.Position, 90f).Count((Ped p) => p.Exists() && !p.IsDead && !p.IsInVehicle() && p.IsHuman && !Function.Call<bool>(Hash.IS_ENTITY_A_MISSION_ENTITY, p) && !Function.Call<bool>(Hash.IS_PED_A_PLAYER, p));
	}

	private static int AmbientCars(Ped player)
	{
		return World.GetNearbyVehicles(player.Position, 170f).Count((Vehicle v) => TrafficCar(v) && v != player.CurrentVehicle);
	}

	private static bool TrafficCar(Vehicle v)
	{
		if (!v.Exists() || v.IsDead || Function.Call<bool>(Hash.IS_ENTITY_A_MISSION_ENTITY, v))
		{
			return false;
		}
		Ped driver = v.Driver;
		if (driver != null && driver.Exists() && !driver.IsDead && !Function.Call<bool>(Hash.IS_PED_A_PLAYER, driver))
		{
			if (!v.Model.IsCar)
			{
				return v.Model.IsBike;
			}
			return true;
		}
		return false;
	}

	private Vector3 Around(Vector3 pp, float nearMin, float nearMax, float farMin, float farMax, out bool behind)
	{
		behind = rnd.NextDouble() < 0.75;
		Vector3 direction = GameplayCamera.Direction;
		double num = Math.Atan2(direction.Y, direction.X);
		double num2 = (behind ? (num + Math.PI + (rnd.NextDouble() - 0.5) * Math.PI * 1.1) : (rnd.NextDouble() * Math.PI * 2.0));
		float num3 = (behind ? (nearMin + (float)rnd.NextDouble() * (nearMax - nearMin)) : (farMin + (float)rnd.NextDouble() * (farMax - farMin)));
		return pp + new Vector3((float)Math.Cos(num2) * num3, (float)Math.Sin(num2) * num3, 0f);
	}

	private static bool OnScreen(Vector3 at, float radius)
	{
		return Function.Call<bool>(Hash.IS_SPHERE_VISIBLE, at.X, at.Y, at.Z + 1f, radius);
	}

	private bool SpawnPeds(Ped player)
	{
		if (worldPeds >= WorldPedLimit - 5)
		{
			return false;
		}
		pedTries++;
		Vector3 position = player.Position;
		bool behind;
		Vector3 vector = Around(position, 25f, 75f, 70f, 110f, out behind);
		OutputArgument outputArgument = new OutputArgument();
		Vector3 result;
		if (Function.Call<bool>(Hash.GET_SAFE_COORD_FOR_PED, vector.X, vector.Y, position.Z + 2f, true, outputArgument, 16))
		{
			result = outputArgument.GetResult<Vector3>();
		}
		else
		{
			if (!Function.Call<bool>(Hash.GET_SAFE_COORD_FOR_PED, vector.X, vector.Y, position.Z + 2f, true, outputArgument, 0))
			{
				pedNoSpot++;
				return false;
			}
			result = outputArgument.GetResult<Vector3>();
		}
		float num = result.DistanceTo(position);
		if (num < 20f || num > 115f || Math.Abs(result.Z - position.Z) > 30f)
		{
			pedNoSpot++;
			return false;
		}
		if (num < 60f && OnScreen(result, 1.5f))
		{
			pedSeen++;
			return false;
		}
		if (!behind && OnScreen(result, 1.5f) && num < 95f)
		{
			pedSeen++;
			return false;
		}
		int num2 = 1 + rnd.Next(3);
		for (int i = 0; i < num2; i++)
		{
			if (peds.Count >= pedTarget)
			{
				break;
			}
			Vector3 vector2 = result + new Vector3((float)(rnd.NextDouble() - 0.5) * 3f, (float)(rnd.NextDouble() - 0.5) * 3f, 0f);
			Ped ped = Function.Call<Ped>(Hash.CREATE_RANDOM_PED, vector2.X, vector2.Y, result.Z);
			if (!(ped == null) && ped.Exists())
			{
				Function.Call(Hash.TASK_WANDER_STANDARD, ped, 10f, 10);
				peds.Add(ped);
				pedMade++;
				worldPeds++;
			}
		}
		return true;
	}

	private bool SpawnCar(Ped player)
	{
		if (worldCars >= WorldCarLimit || worldPeds >= WorldPedLimit)
		{
			return false;
		}
		carTries++;
		Vector3 position = player.Position;
		List<int> list = (from v in World.GetNearbyVehicles(position, 170f).Where(TrafficCar)
			select v.Model.Hash).Distinct().ToList();
		if (list.Count == 0)
		{
			return false;
		}
		int num = list[rnd.Next(list.Count)];
		if (!Function.Call<bool>(Hash.HAS_MODEL_LOADED, num))
		{
			return false;
		}
		bool behind;
		Vector3 vector = Around(position, 60f, 120f, 110f, 170f, out behind);
		OutputArgument outputArgument = new OutputArgument();
		OutputArgument outputArgument2 = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, vector.X, vector.Y, position.Z, outputArgument, outputArgument2, 1, 3f, 0f))
		{
			carNoNode++;
			return false;
		}
		Vector3 result = outputArgument.GetResult<Vector3>();
		float result2 = outputArgument2.GetResult<float>();
		float num2 = result.DistanceTo(position);
		if (num2 < 50f || num2 > 200f || Math.Abs(result.Z - position.Z) > 40f)
		{
			carNoNode++;
			return false;
		}
		if (num2 < 110f && OnScreen(result, 3f))
		{
			carSeen++;
			return false;
		}
		if (!behind && OnScreen(result, 3f) && num2 < 150f)
		{
			carSeen++;
			return false;
		}
		if (World.GetNearbyVehicles(result, 7f).Length != 0 || World.GetNearbyPeds(result, 4f).Length != 0)
		{
			carBlocked++;
			return false;
		}
		Vehicle vehicle = Spawn.Vehicle(new Model(num), result + new Vector3(0f, 0f, 0.3f), result2);
		if (vehicle == null || !vehicle.Exists())
		{
			return false;
		}
		Ped ped = Function.Call<Ped>(Hash.CREATE_RANDOM_PED_AS_DRIVER, vehicle, false);
		if (ped == null || !ped.Exists())
		{
			vehicle.Delete();
			return false;
		}
		Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, vehicle, 5f);
		Function.Call(Hash.SET_VEHICLE_ENGINE_ON, vehicle, true, true, false);
		Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, ped, vehicle, 17f, 786603);
		Function.Call(Hash.SET_VEHICLE_FORWARD_SPEED, vehicle, 8f);
		cars.Add((vehicle, ped));
		carMade++;
		worldCars++;
		worldPeds++;
		return true;
	}

	private void Prune(Ped player)
	{
		Vector3 position = player.Position;
		for (int num = peds.Count - 1; num >= 0; num--)
		{
			Ped ped = peds[num];
			if (!ped.Exists() || ped.IsDead || !(ped.Position.DistanceTo(position) < 130f))
			{
				Drop(ped);
				peds.RemoveAt(num);
			}
		}
		for (int num2 = cars.Count - 1; num2 >= 0; num2--)
		{
			var (vehicle, ped2) = cars[num2];
			if (!vehicle.Exists() || vehicle.IsDead || !(vehicle.Position.DistanceTo(position) < 230f) || !(vehicle != player.CurrentVehicle) || !(ped2 != null) || !ped2.Exists() || ped2.IsDead || !ped2.IsInVehicle(vehicle))
			{
				DropCar(cars[num2]);
				cars.RemoveAt(num2);
			}
		}
	}

	private void DropFarthestPeds(Ped player, int n)
	{
		Vector3 pp = player.Position;
		foreach (Ped item in peds.OrderByDescending((Ped x) => x.Position.DistanceTo(pp)).Take(n).ToList())
		{
			Drop(item);
			peds.Remove(item);
		}
	}

	private void DropFarthestCars(Ped player, int n)
	{
		Vector3 pp = player.Position;
		foreach (var item in cars.OrderByDescending(((Vehicle car, Ped driver) x) => x.car.Position.DistanceTo(pp)).Take(n).ToList())
		{
			DropCar(item);
			cars.Remove(item);
		}
	}

	private static bool Gone(Entity e)
	{
		Ped character = Game.Player.Character;
		if (character != null && e.Position.DistanceTo(character.Position) > 80f)
		{
			return !e.IsOnScreen;
		}
		return false;
	}

	private static void Drop(Ped p)
	{
		if (!(p == null) && p.Exists())
		{
			if (!p.IsDead && Gone(p) && !p.IsInVehicle())
			{
				p.Delete();
			}
			else
			{
				p.MarkAsNoLongerNeeded();
			}
		}
	}

	private static void DropCar((Vehicle car, Ped driver) c)
	{
		Ped character = Game.Player.Character;
		bool flag = c.car != null && c.car.Exists() && character != null && (c.car == character.CurrentVehicle || c.car == character.LastVehicle);
		if (c.car != null && c.car.Exists() && !flag && Gone(c.car))
		{
			if (c.driver != null && c.driver.Exists() && c.driver.IsInVehicle(c.car))
			{
				c.driver.Delete();
			}
			c.car.Delete();
			if (c.driver != null && c.driver.Exists())
			{
				c.driver.MarkAsNoLongerNeeded();
			}
		}
		else
		{
			if (c.car != null && c.car.Exists())
			{
				c.car.MarkAsNoLongerNeeded();
			}
			if (c.driver != null && c.driver.Exists())
			{
				c.driver.MarkAsNoLongerNeeded();
			}
		}
	}

	public void DropAll()
	{
		foreach (Ped ped in peds)
		{
			Drop(ped);
		}
		foreach (var car in cars)
		{
			DropCar(car);
		}
		peds.Clear();
		cars.Clear();
		pedTarget = (carTarget = 0);
	}
}
