using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class SalvageTowWorld
{

	private static string TowModel(int choice)
	{
		string[] order = choice == 2 ? new[] { "towtruck4", "towtruck3", "towtruck2" } : new[] { "towtruck3", "towtruck", "towtruck2" };
		foreach (string m in order) if (new GTA.Model(m).IsInCdImage) return m;
		return "towtruck2";
	}

	private static readonly string[] Junk = new string[8] { "emperor2", "tornado3", "rebel", "voodoo2", "glendale", "asea", "ingot", "regina" };

	private readonly McMissionKit kit = new McMissionKit();

	private Vehicle truck;

	private Vehicle target;

	private Blip goal;

	private bool job;

	private string yardId;

	private bool returning;

	private int nextHandoff;

	internal bool ManagesVehicle(Vehicle v)
	{
		return v != null && (v == truck || v == target);
	}

	internal void Tick(PlayerState s, Action save)
	{
		BusinessState businessState = null;
		PropertyDef propertyDef = PropertyRegistry.Find("salvage_yard");

		Ped me0 = Game.Player.Character;
		float best = float.MaxValue;
		foreach (BusinessState value in s.Businesses.Values)
		{
			if (!value.Owned || value.Category != "salvage_yard" || propertyDef == null || value.Location < 0 || value.Location >= propertyDef.Sites.Length || propertyDef.Choice(value, 2) == 0)
			{
				continue;
			}
			if (yardId != null && value.Id == yardId && ((truck != null && truck.Exists()) || job))
			{
				businessState = value;
				break;
			}
			float d = (me0 != null && me0.Exists()) ? me0.Position.DistanceTo(propertyDef.Sites[value.Location].Entrance) : 0f;
			if (d < best)
			{
				best = d;
				businessState = value;
			}
		}
		if (businessState != null && businessState.Id != yardId)
		{
			yardId = businessState.Id;
			GssiLog.Write("salvage tow: yard " + businessState.Location);
		}
		if (businessState == null || propertyDef == null || businessState.Location < 0 || businessState.Location >= propertyDef.Sites.Length || propertyDef.Choice(businessState, 2) == 0)
		{
			Cleanup();
			return;
		}
		Vector3 entrance = propertyDef.Sites[businessState.Location].Entrance;
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return;
		}
		if ((truck == null || !truck.Exists()) && character.Position.DistanceTo(entrance) < 120f)
		{
			truck = kit.Car(TowModel(propertyDef.Choice(businessState, 2)), McMissionKit.Street(entrance + new Vector3(6f, 6f, 0f)), 0f, persistent: true);
			if (truck != null)
			{
				kit.Vehicles.Remove(truck);
				Blip blip = truck.AddBlip();
				blip.Sprite = BlipSprite.TowTruck;
				blip.Color = BlipColor.Blue;
				blip.Name = "Эвакуатор свалки";
			}
		}
		if (truck == null || !truck.Exists())
		{
			return;
		}
		if (!job && character.IsInVehicle(truck) && !PropertyWorld.SalvageCarZone(character.Position))
		{
			GssiHint.Frame("~INPUT_CONTEXT~ Взять заказ на буксировку");
			if (Game.IsControlJustPressed(Control.Context))
			{
				Vector3 at = McMissionKit.Street(McMissionKit.Pick(McMissionKit.InBlaineCounty(entrance), SmallBusinesses.Rng, entrance, 700f));
				target = kit.Car(Junk[SmallBusinesses.Rng.Next(Junk.Length)], at, SmallBusinesses.Rng.Next(360), persistent: true);
				if (!(target == null))
				{
					kit.Vehicles.Remove(target);
					target.BodyHealth = 300f;
					target.EngineHealth = 50f;
					goal = target.AddBlip();
					goal.Color = BlipColor.Yellow;
					goal.ShowRoute = true;
					goal.Name = "Брошенная машина";
					job = true;
					Notification.PostTicker("~b~Свалка~s~: отбуксируйте брошенную машину на свалку (подцепите её крюком эвакуатора).", isImportant: true);
				}
			}
		}
		else
		{
			if (!job)
			{
				return;
			}
			if (target == null || !target.Exists() || target.IsDead)
			{
				Notification.PostTicker("~r~Машина для буксировки потеряна.", isImportant: true);
				EndJob();
				return;
			}
			bool flag = Function.Call<bool>(Hash.IS_VEHICLE_ATTACHED_TO_TOW_TRUCK, truck, target);
			if (flag != returning)
			{
				if (goal != null && goal.Exists())
				{
					goal.Delete();
				}
				returning = flag;
				goal = (flag ? BlipReg.Make(entrance) : target.AddBlip());
				goal.Color = BlipColor.Yellow;
				goal.ShowRoute = true;
				goal.Name = (flag ? "Свалка" : "Брошенная машина");
			}
			if (!flag || !(target.Position.DistanceTo(entrance) < 25f) || Game.GameTime < nextHandoff)
			{
				return;
			}
			int num = SalvageTow.FreeLift(s, businessState);
			if (num < 0)
			{
				GssiHint.Frame("Оба подъёмника заняты — дождитесь разборки.");
				return;
			}
			int payout = 30000 + SmallBusinesses.Rng.Next(10001);
			try
			{
				if (!SalvageTow.StartLift(s, businessState, num, payout, propertyDef.Choice(businessState, 4) == 1, save))
				{
					return;
				}
			}
			catch (Exception ex)
			{
				nextHandoff = Game.GameTime + 5000;
				GssiLog.Write("salvage tow intake: " + ex.Message);
				Notification.PostTicker("~r~Не удалось сохранить приём машины. Машина остаётся на крюке.", isImportant: true);
				return;
			}
			SalvageLiftCars.SetModel(s, businessState, num, target.Model.Hash);
			Function.Call(Hash.DETACH_VEHICLE_FROM_ANY_TOW_TRUCK, target);
			target.Delete();
			target = null;
			Notification.PostTicker("~g~Свалка~s~: машина на подъёмнике " + (num + 1) + ", разборка начата.", isImportant: true);
			EndJob();
		}
	}

	private void EndJob()
	{
		if (goal != null && goal.Exists())
		{
			goal.Delete();
		}
		if (target != null && target.Exists())
		{
			target.IsPersistent = false;
			target.MarkAsNoLongerNeeded();
		}
		goal = null;
		target = null;
		job = false;
		returning = false;
		nextHandoff = 0;
	}

	internal void Cleanup()
	{
		EndJob();
		if (truck != null && truck.Exists() && !Game.Player.Character.IsInVehicle(truck))
		{
			truck.Delete();
		}
		truck = null;
	}
}
