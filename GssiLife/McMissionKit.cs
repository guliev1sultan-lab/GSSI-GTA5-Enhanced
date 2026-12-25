using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class McMissionKit
{
	internal readonly List<Ped> Enemies = new List<Ped>();

	internal readonly List<Vehicle> Vehicles = new List<Vehicle>();

	internal readonly List<Prop> Props = new List<Prop>();

	private readonly Random rng = new Random();

	internal static readonly Vector3[] LosSantos = new Vector3[15]
	{
		new Vector3(-1036f, -2731f, 13f),
		new Vector3(180f, -1040f, 29f),
		new Vector3(-560f, -1800f, 22f),
		new Vector3(900f, -2350f, 30f),
		new Vector3(1150f, -470f, 66f),
		new Vector3(-1560f, -430f, 35f),
		new Vector3(360f, 330f, 103f),
		new Vector3(-700f, -920f, 19f),
		new Vector3(480f, -1550f, 29f),
		new Vector3(-60f, -1450f, 31f),
		new Vector3(1200f, -1300f, 35f),
		new Vector3(-1310f, -1100f, 6f),
		new Vector3(-300f, -1350f, 31f),
		new Vector3(-150f, 250f, 95f),
		new Vector3(2560f, 385f, 108f)
	};

	internal static readonly Vector3[] BlaineCounty = new Vector3[15]
	{
		new Vector3(1700f, 4930f, 42f),
		new Vector3(1960f, 3740f, 32f),
		new Vector3(-440f, 6020f, 31f),
		new Vector3(2680f, 3500f, 53f),
		new Vector3(1180f, 2650f, 37f),
		new Vector3(230f, 2600f, 46f),
		new Vector3(-1100f, 2700f, 19f),
		new Vector3(-2550f, 2330f, 33f),
		new Vector3(1520f, 6340f, 23f),
		new Vector3(-180f, 6290f, 31f),
		new Vector3(2470f, 4100f, 38f),
		new Vector3(1390f, 3600f, 35f),
		new Vector3(2000f, 3050f, 47f),
		new Vector3(-1580f, 5150f, 20f),
		new Vector3(2900f, 4400f, 49f)
	};

	internal static bool InBlaineCounty(Vector3 p)
	{
		return p.Y > 1000f;
	}

	internal static Vector3 Pick(bool blaine, Random random, Vector3 awayFrom, float minDistance)
	{
		Vector3[] array = (blaine ? BlaineCounty : LosSantos);
		for (int i = 0; i < 12; i++)
		{
			Vector3 result = array[random.Next(array.Length)];
			if (result.DistanceTo(awayFrom) >= minDistance)
			{
				return result;
			}
		}
		return array[random.Next(array.Length)];
	}

	internal static Vector3 WalkwayNear(float x, float y, out bool ok)
	{
		ok = false;
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return new Vector3(x, y, 30f);
		}
		if (Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, character) != 0 || character.Position.Z < -10f)
		{
			return new Vector3(x, y, character.Position.Z);
		}
		Vector3 vector = new Vector3(x, y, character.Position.Z);
		if (new Vector2(x - character.Position.X, y - character.Position.Y).Length() > 150f)
		{
			return new Vector3(x, y, character.Position.Z);
		}
		Vector3 safeCoordForPed = World.GetSafeCoordForPed(vector, sidewalk: true, 16);
		if (safeCoordForPed == Vector3.Zero || safeCoordForPed.DistanceTo(vector) > 30f)
		{
			safeCoordForPed = World.GetSafeCoordForPed(vector, sidewalk: false, 16);
		}
		if (safeCoordForPed != Vector3.Zero && safeCoordForPed.DistanceTo(vector) <= 30f)
		{
			ok = true;
			return safeCoordForPed;
		}
		float[] array = new float[2] { 6f, 25f };
		foreach (float num in array)
		{
			float groundHeight = World.GetGroundHeight(new Vector3(x, y, character.Position.Z + num));
			if (groundHeight != 0f && groundHeight > -50f && Math.Abs(groundHeight - character.Position.Z) < 40f)
			{
				ok = true;
				return new Vector3(x, y, groundHeight + 0.5f);
			}
		}
		return vector;
	}

	internal static Vector3 Street(Vector3 p)
	{
		Vector3 nextPositionOnStreet = World.GetNextPositionOnStreet(p);
		return (nextPositionOnStreet == Vector3.Zero) ? p : nextPositionOnStreet;
	}

	internal static Vector3 Foot(Vector3 p)
	{
		Vector3 safeCoordForPed = World.GetSafeCoordForPed(p, sidewalk: false, 16);
		if (safeCoordForPed != Vector3.Zero)
		{
			return safeCoordForPed;
		}
		float groundHeight = World.GetGroundHeight(new Vector3(p.X, p.Y, p.Z + 50f));
		return (groundHeight > -100f) ? new Vector3(p.X, p.Y, groundHeight + 1f) : p;
	}

	private static int EnemyGroup()
	{
		int num = Game.GenerateHash("HATES_PLAYER");
		Function.Call(Hash.SET_RELATIONSHIP_BETWEEN_GROUPS, 5, num, Game.GenerateHash("PLAYER"));
		Function.Call(Hash.SET_RELATIONSHIP_BETWEEN_GROUPS, 5, Game.GenerateHash("PLAYER"), num);
		return num;
	}

	internal Ped Enemy(string model, Vector3 at, WeaponHash weapon, bool blip)
	{
		Model model2 = new Model(model);
		if (!model2.IsInCdImage || !model2.Request(3000))
		{
			model2 = new Model(PedHash.Lost01GMY);
			if (!model2.Request(3000))
			{
				return null;
			}
		}
		Ped ped = World.CreatePed(model2, at, rng.Next(360));
		model2.MarkAsNoLongerNeeded();
		if (ped == null || !ped.Exists())
		{
			return null;
		}
		Arm(ped, weapon, blip);
		return ped;
	}

	internal RelationshipGroup EnemyGroupPublic()
	{
		return EnemyGroup();
	}

	internal void Arm(Ped p, WeaponHash weapon, bool blip)
	{
		p.IsPersistent = true;
		p.Weapons.Give(weapon, 400, equipNow: true, isAmmoLoaded: true);
		p.RelationshipGroup = EnemyGroup();
		p.Armor = 30;
		p.Accuracy = 25;
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, p, 46, true);
		Function.Call(Hash.SET_PED_COMBAT_ABILITY, p, 1);
		p.Task.Combat(Game.Player.Character);
		if (blip)
		{
			Blip blip2 = p.AddBlip();
			blip2.Color = BlipColor.Red;
			blip2.Scale = 0.7f;
			blip2.Name = "Враг";
		}
		Enemies.Add(p);
	}

	internal void GroupAt(Vector3[] points, Vector3 center, int count, string[] models, WeaponHash[] weapons, float radius)
	{
		if (points == null || points.Length == 0)
		{
			Group(center, count, models, weapons, radius);
			return;
		}
		for (int i = 0; i < points.Length; i++)
		{
			Enemy(models[i % models.Length], points[i], weapons[i % weapons.Length], blip: true);
		}
	}

	internal void Group(Vector3 center, int count, string[] models, WeaponHash[] weapons, float radius)
	{
		for (int i = 0; i < count; i++)
		{
			double num = rng.NextDouble() * Math.PI * 2.0;
			double num2 = 3.0 + rng.NextDouble() * (double)radius;
			Vector3 at = Foot(center + new Vector3((float)(Math.Cos(num) * num2), (float)(Math.Sin(num) * num2), 0f));
			Enemy(models[i % models.Length], at, weapons[i % weapons.Length], blip: true);
		}
	}

	internal Vehicle Car(string model, Vector3 at, float heading, bool persistent)
	{
		Model model2 = new Model(model);
		if (!model2.IsInCdImage || !model2.Request(4000))
		{
			return null;
		}
		Vehicle vehicle = World.CreateVehicle(model2, at, heading);
		model2.MarkAsNoLongerNeeded();
		if (vehicle == null || !vehicle.Exists())
		{
			return null;
		}
		vehicle.IsPersistent = persistent;
		MissionCar.Mark(vehicle, model);
		Vehicles.Add(vehicle);
		return vehicle;
	}

	internal void ChaserWave(Vector3 near, string vehicleModel, int vehicles, int riders, string[] pedModels, WeaponHash weapon)
	{
		for (int i = 0; i < vehicles; i++)
		{
			double num = rng.NextDouble() * Math.PI * 2.0;
			Vector3 at = Street(near + new Vector3((float)(Math.Cos(num) * 140.0), (float)(Math.Sin(num) * 140.0), 0f));
			Vehicle vehicle = Car(vehicleModel, at, rng.Next(360), persistent: true);
			if (vehicle == null)
			{
				continue;
			}
			for (int j = 0; j < riders; j++)
			{
				Model model = new Model(pedModels[(i + j) % pedModels.Length]);
				if (model.Request(3000))
				{
					Ped ped = vehicle.CreatePedOnSeat((j == 0) ? VehicleSeat.Driver : ((VehicleSeat)(j - 1)), model);
					model.MarkAsNoLongerNeeded();
					if (!(ped == null))
					{
						Arm(ped, weapon, blip: true);
					}
				}
			}
		}
	}

	internal Prop Item(string model, Vector3 at)
	{
		Model model2 = new Model(model);
		if (!model2.IsInCdImage || !model2.Request(3000))
		{
			model2 = new Model("prop_box_wood02a");
		}
		if (!model2.Request(3000))
		{
			return null;
		}
		Prop prop = World.CreateProp(model2, at, dynamic: true, placeOnGround: true);
		model2.MarkAsNoLongerNeeded();
		if (prop == null)
		{
			return null;
		}
		prop.IsPersistent = true;
		Props.Add(prop);
		return prop;
	}

	internal int AliveEnemies()
	{
		int num = 0;
		foreach (Ped enemy in Enemies)
		{
			if (enemy == null || !enemy.Exists())
			{
				continue;
			}
			if (enemy.IsDead)
			{
				if (enemy.AttachedBlip != null && enemy.AttachedBlip.Exists())
				{
					enemy.AttachedBlip.Delete();
				}
			}
			else
			{
				num++;
			}
		}
		return num;
	}

	internal void Clear(bool deleteVehicles)
	{
		foreach (Ped enemy in Enemies)
		{
			if (enemy != null && enemy.Exists())
			{
				if (enemy.AttachedBlip != null && enemy.AttachedBlip.Exists())
				{
					enemy.AttachedBlip.Delete();
				}
				enemy.IsPersistent = false;
				enemy.MarkAsNoLongerNeeded();
			}
		}
		foreach (Vehicle vehicle in Vehicles)
		{
			if (vehicle != null && vehicle.Exists())
			{
				if (vehicle.AttachedBlip != null && vehicle.AttachedBlip.Exists())
				{
					vehicle.AttachedBlip.Delete();
				}
				bool flag = Game.Player.Character.IsInVehicle(vehicle);
				if (deleteVehicles && !flag && vehicle.Position.DistanceTo(Game.Player.Character.Position) > 60f)
				{
					vehicle.Delete();
					continue;
				}
				vehicle.IsPersistent = false;
				vehicle.MarkAsNoLongerNeeded();
			}
		}
		foreach (Prop prop in Props)
		{
			if (prop != null && prop.Exists())
			{
				prop.Delete();
			}
		}
		Enemies.Clear();
		Vehicles.Clear();
		Props.Clear();
	}

	internal static void Lester(string title, string text)
	{
		Notification.PostTicker("~o~LJT · " + title + "~s~~n~" + text, isImportant: true);
	}
}
