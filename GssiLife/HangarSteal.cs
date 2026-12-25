using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class HangarSteal
{
	private static readonly string[] SmallCrate = new string[8] { "sm_prop_smug_crate_s_narc", "sm_prop_smug_crate_s_hazard", "sm_prop_smug_crate_s_medical", "sm_prop_smug_crate_s_bones", "sm_prop_smug_crate_s_antiques", "sm_prop_smug_crate_s_jewellery", "sm_prop_smug_crate_s_tobacco", "sm_prop_smug_crate_s_fake" };

	private readonly McMissionKit kit = new McMissionKit();

	private readonly Random rng = new Random();

	private SmugglerData.Place place;

	private Vector3 centre;

	private int cargoType;

	private bool spawned;

	private bool alerted;

	private Prop crate;

	private Vehicle carrier;

	private Blip areaBlip;

	private Blip crateBlip;

	private readonly List<Ped> crew = new List<Ped>();

	private readonly List<Vehicle> cars = new List<Vehicle>();

	private readonly HashSet<Ped> fleeing = new HashSet<Ped>();

	private int alertAt;

	internal static int Code(int v, int loc)
	{
		return 100 + v * 100 + loc;
	}

	internal static int VariantOf(int code)
	{
		return (code - 100) / 100;
	}

	internal static int LocOf(int code)
	{
		return (code - 100) % 100;
	}

	private static string L(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	internal bool Setup(int code, int type)
	{
		int num = VariantOf(code);
		int num2 = LocOf(code);
		this.place = null;
		SmugglerData.Place[] places = SmugglerData.Places;
		foreach (SmugglerData.Place place in places)
		{
			if (place.Variant == num && place.Loc == num2)
			{
				this.place = place;
			}
		}
		if (this.place == null)
		{
			return false;
		}
		cargoType = Math.Max(0, Math.Min(7, type));
		Vector3 zero = Vector3.Zero;
		int num3 = 0;
		Vector3[] cargo = this.place.Cargo;
		foreach (Vector3 vector in cargo)
		{
			zero += vector;
			num3++;
		}
		GunrunData.Ent[] peds = this.place.Peds;
		foreach (GunrunData.Ent ent in peds)
		{
			if (ent.Veh < 0)
			{
				zero += ent.Pos;
				num3++;
			}
		}
		if (num3 == 0)
		{
			peds = this.place.Vehicles;
			foreach (GunrunData.Ent ent in peds)
			{
				zero += ent.Pos;
				num3++;
			}
		}
		centre = ((num3 > 0) ? (zero / num3) : Vector3.Zero);
		if (this.place.Flying)
		{
			Vector3 position = Game.Player.Character.Position;
			double num4 = rng.NextDouble() * Math.PI * 2.0;
			centre = position + new Vector3((float)(Math.Cos(num4) * 1800.0), (float)(Math.Sin(num4) * 1800.0), 0f);
			centre.Z = 350f;
		}
		areaBlip = BlipReg.Make(centre);
		areaBlip.Sprite = BlipSprite.Cargo;
		areaBlip.Color = BlipColor.Green;
		areaBlip.ShowRoute = true;
		areaBlip.Name = L("SMOT_CRATES", "Груз");
		GssiLog.Write("hangar steal setup v " + num + " loc " + num2);
		return true;
	}

	private void Spawn()
	{
		spawned = true;
		GunrunData.Ent[] vehicles = place.Vehicles;
		foreach (GunrunData.Ent ent in vehicles)
		{
			Vehicle vehicle = kit.Car(ent.Model, ent.Pos, ent.H, persistent: false);
			if (vehicle != null)
			{
				vehicle.PositionNoOffset = ent.Pos;
				vehicle.Heading = ent.H;
				kit.Vehicles.Remove(vehicle);
				vehicle.IsPersistent = true;
			}
			cars.Add(vehicle);
		}
		vehicles = place.Peds;
		foreach (GunrunData.Ent ent in vehicles)
		{
			Vehicle vehicle = ((ent.Veh >= 0 && ent.Veh < cars.Count) ? cars[ent.Veh] : null);
			Model model = new Model(ent.Model);
			if (!model.IsInCdImage || !model.Request(3000))
			{
				continue;
			}
			Ped ped;
			if (vehicle != null && vehicle.Exists())
			{
				VehicleSeat seat = ((ent.Seat < -1) ? VehicleSeat.Driver : ((VehicleSeat)ent.Seat));
				if (!vehicle.IsSeatFree(seat))
				{
					seat = VehicleSeat.Any;
				}
				ped = vehicle.CreatePedOnSeat(seat, model);
			}
			else
			{
				ped = World.CreatePed(model, ent.Pos, ent.H);
			}
			model.MarkAsNoLongerNeeded();
			if (!(ped == null))
			{
				ped.IsPersistent = true;
				ped.RelationshipGroup = kit.EnemyGroupPublic();
				Function.Call(Hash.SET_PED_DIES_WHEN_INJURED, ped.Handle, true);
				Function.Call(Hash.SET_PED_KEEP_TASK, ped.Handle, true);
				ped.Weapons.Give((ent.Weapon != null) ? ((WeaponHash)Game.GenerateHash(ent.Weapon)) : WeaponHash.MicroSMG, 9999, equipNow: true, isAmmoLoaded: true);
				ped.Accuracy = 25;
				ped.Armor = 50;
				if (vehicle == null)
				{
					Function.Call(Hash.TASK_GUARD_CURRENT_POSITION, ped.Handle, 10f, 10f, true);
				}
				else if (ped.SeatIndex == VehicleSeat.Driver && !vehicle.Model.IsHelicopter && !vehicle.Model.IsPlane)
				{
					Function.Call(Hash.TASK_VEHICLE_MISSION, ped.Handle, vehicle.Handle, 0, 1, 10f, 22713, -1f, -1f, false);
				}
				Blip blip = ped.AddBlip();
				blip.Color = BlipColor.Red;
				blip.Scale = 0.7f;
				crew.Add(ped);
				kit.Enemies.Add(ped);
			}
		}
		Vector3 vector = centre + new Vector3((0f - centre.X) * 0.5f, (0f - centre.Y) * 0.5f, 0f);
		for (int j = 0; j < place.Air.Length; j++)
		{
			double num = (double)j * Math.PI * 2.0 / (double)Math.Max(1, place.Air.Length);
			Vector3 at = centre + new Vector3((float)(Math.Cos(num) * (double)(place.Flying ? 60 : 200)), (float)(Math.Sin(num) * (double)(place.Flying ? 60 : 200)), place.Flying ? 0f : 60f);
			Vehicle vehicle2 = kit.Car(place.Air[j], at, (float)(num * 180.0 / Math.PI), persistent: true);
			if (vehicle2 == null)
			{
				continue;
			}
			kit.Vehicles.Remove(vehicle2);
			vehicle2.IsPersistent = true;
			vehicle2.IsEngineRunning = true;
			if (vehicle2.Model.IsHelicopter)
			{
				Function.Call(Hash.SET_HELI_BLADES_FULL_SPEED, vehicle2.Handle);
			}
			if (vehicle2.Model.IsPlane)
			{
				vehicle2.LandingGearState = VehicleLandingGearState.Retracted;
				vehicle2.ForwardSpeed = 40f;
			}
			cars.Add(vehicle2);
			Model model2 = new Model(place.Flying ? "s_m_y_blackops_01" : ((place.Peds.Length > 0) ? place.Peds[0].Model : "s_m_y_blackops_01"));
			if (!model2.Request(3000))
			{
				continue;
			}
			for (int k = -1; k < ((!place.Flying) ? 1 : 0); k++)
			{
				Ped ped = vehicle2.CreatePedOnSeat((VehicleSeat)k, model2);
				if (!(ped == null))
				{
					ped.IsPersistent = true;
					ped.RelationshipGroup = kit.EnemyGroupPublic();
					ped.Weapons.Give(WeaponHash.CombatMG, 9999, equipNow: true, isAmmoLoaded: true);
					Function.Call(Hash.SET_PED_KEEP_TASK, ped.Handle, true);
					if (k == -1 && place.Flying)
					{
						Function.Call(Hash.TASK_PLANE_MISSION, ped.Handle, vehicle2.Handle, 0, 0, vector.X, vector.Y, 350f, 4, 30f, 10f, 0f, 1200, 1200, true);
					}
					Blip blip = ped.AddBlip();
					blip.Color = BlipColor.Red;
					blip.Scale = 0.7f;
					crew.Add(ped);
					kit.Enemies.Add(ped);
				}
			}
			model2.MarkAsNoLongerNeeded();
		}
		if (place.Flying)
		{
			carrier = ((cars.Count > 0) ? cars[rng.Next(cars.Count)] : null);
			if (carrier != null)
			{
				crateBlip = carrier.AddBlip();
				crateBlip.Sprite = BlipSprite.Cargo;
				crateBlip.Color = BlipColor.Green;
				crateBlip.Name = L("SMOT_CARGOPL", "Грузовой самолёт");
			}
		}
		else if (place.Cargo.Length > 0)
		{
			DropCrate(place.Cargo[rng.Next(place.Cargo.Length)]);
		}
		else if (cars.Count > 0 && cars[0] != null)
		{
			carrier = cars[0];
			crateBlip = carrier.AddBlip();
			crateBlip.Sprite = BlipSprite.Cargo;
			crateBlip.Color = BlipColor.Green;
			crateBlip.Name = L("SMOT_CRATES", "Груз");
			Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, "SMOT_DESTFIND");
			Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, carrier.LocalizedName);
			Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, true, 7000);
		}
		else
		{
			DropCrate(centre);
		}
	}

	private void DropCrate(Vector3 at)
	{
		Model model = new Model(SmallCrate[cargoType]);
		if (!model.IsInCdImage || !model.Request(3000))
		{
			model = new Model("sm_prop_smug_crate_s_narc");
		}
		if (!model.Request(3000))
		{
			return;
		}
		OutputArgument outputArgument = new OutputArgument();
		if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, at.X, at.Y, at.Z + 30f, outputArgument, false, false))
		{
			at.Z = outputArgument.GetResult<float>();
		}
		crate = World.CreateProp(model, at + new Vector3(0f, 0f, 0.2f), dynamic: true, placeOnGround: true);
		model.MarkAsNoLongerNeeded();
		if (!(crate == null))
		{
			crate.IsPersistent = true;
			if (crateBlip != null && crateBlip.Exists())
			{
				crateBlip.Delete();
			}
			crateBlip = crate.AddBlip();
			crateBlip.Sprite = BlipSprite.Cargo;
			crateBlip.Color = BlipColor.Green;
			crateBlip.Name = L("SMOT_CRATES", "Груз");
		}
	}

	internal bool Tick(Ped me)
	{
		if (!spawned && (place.Flying || me.Position.DistanceTo(centre) < 400f))
		{
			Spawn();
		}
		if (!spawned)
		{
			return false;
		}
		if (areaBlip != null && areaBlip.Exists() && me.Position.DistanceTo(centre) < 150f)
		{
			areaBlip.Delete();
			areaBlip = null;
		}
		if (Game.GameTime > alertAt)
		{
			alertAt = Game.GameTime + 500;
			foreach (Ped item in crew)
			{
				if (item == null || !item.Exists() || item.IsDead)
				{
					continue;
				}
				bool flag = item.HasBeenDamagedBy(me) || (item.IsInVehicle() && item.CurrentVehicle.HasBeenDamagedBy(me));
				if (flag)
				{
					alerted = true;
				}
				if (!flag && !(item.Position.DistanceTo(me.Position) < 60f) && (!alerted || !(item.Position.DistanceTo(me.Position) < 250f)))
				{
					continue;
				}
				Vehicle currentVehicle = item.CurrentVehicle;
				if (currentVehicle != null && currentVehicle == carrier && item.SeatIndex == VehicleSeat.Driver && !currentVehicle.Model.IsHelicopter && !currentVehicle.Model.IsPlane)
				{
					if (fleeing.Add(item))
					{
						Function.Call(Hash.TASK_VEHICLE_MISSION_PED_TARGET, item.Handle, currentVehicle.Handle, me.Handle, 8, 30f, 786468, 1000f, 1000f, true);
					}
				}
				else if (!item.IsInCombat)
				{
					item.Task.Combat(me);
				}
			}
		}
		if (carrier != null)
		{
			Ped ped = (carrier.Exists() ? carrier.Driver : null);
			if ((!carrier.Exists() || carrier.IsDead || me.IsInVehicle(carrier) || (ped != null && ped.IsDead) || (ped == null && carrier.Exists() && carrier.Speed < 1f && alerted)) && (!carrier.Exists() || carrier.HeightAboveGround < 4f || carrier.IsDead))
			{
				Vector3 at = (carrier.Exists() ? (carrier.Position + carrier.RightVector * 3f) : me.Position);
				if (crateBlip != null && crateBlip.Exists())
				{
					crateBlip.Delete();
				}
				carrier = null;
				DropCrate(at);
			}
			return false;
		}
		if (crate != null && crate.Exists() && !me.IsInVehicle() && me.Position.DistanceTo(crate.Position) < 2.2f)
		{
			crate.Delete();
			crate = null;
			if (crateBlip != null && crateBlip.Exists())
			{
				crateBlip.Delete();
			}
			return true;
		}
		return false;
	}

	internal void Cleanup()
	{
		Blip[] array = new Blip[2] { areaBlip, crateBlip };
		foreach (Blip blip in array)
		{
			if (blip != null && blip.Exists())
			{
				blip.Delete();
			}
		}
		if (crate != null && crate.Exists())
		{
			crate.Delete();
		}
		foreach (Ped item in crew)
		{
			if (item != null && item.Exists())
			{
				if (item.AttachedBlip != null)
				{
					item.AttachedBlip.Delete();
				}
				item.MarkAsNoLongerNeeded();
			}
		}
		foreach (Vehicle car in cars)
		{
			if (car != null && car.Exists())
			{
				car.IsPersistent = false;
				car.MarkAsNoLongerNeeded();
			}
		}
		crew.Clear();
		cars.Clear();
		fleeing.Clear();
		kit.Clear(deleteVehicles: false);
		spawned = (alerted = false);
		crate = null;
		carrier = null;
		areaBlip = (crateBlip = null);
	}
}
