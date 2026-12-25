using GTA;
using GTA.Math;
using GTA.UI;

namespace GssiLife;

internal static class AgencySuv
{
	private static Chauffeur ride;

	private static Blip blip;

	private static Vector3 home;

	internal static bool Active => ride != null;

	internal static bool ManagesVehicle(Vehicle v)
	{
		return ride != null && v == ride.Car;
	}

	private static string L(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	internal static void Start(Vector3 near, Vector3 agencyStreet)
	{
		Stop(delete: true);
		home = agencyStreet;
		Ped character = Game.Player.Character;
		float heading;
		Vector3 vector = SpawnSpots.Car(near, out heading);
		Model model = new Model("jubilee");
		if (!model.IsInCdImage || !model.Request(4000))
		{
			Notification.PostTicker("~r~Машина агентства недоступна.", isImportant: true);
			return;
		}
		Vehicle vehicle = World.CreateVehicle(model, vector, heading);
		MissionCar.Mark(vehicle);
		model.MarkAsNoLongerNeeded();
		if (vehicle == null)
		{
			return;
		}
		vehicle.IsPersistent = true;
		vehicle.PlaceOnGround();
		ride = Chauffeur.Create(vehicle, visibleDriver: true, () => home, "S_M_M_HighSec_05");
		if (ride == null)
		{
			vehicle.Delete();
			return;
		}
		blip = vehicle.AddBlip();
		blip.Sprite = BlipSprite.SUVService;
		blip.Color = BlipColor.Blue;
		blip.Name = L("AMASUV_BLP_SUV", "Машина агентства");
		Screen.FadeOut(500);
		Script.Wait(600);
		try
		{
			if (character.IsInVehicle())
			{
				character.Task.WarpOutOfVehicle(character.CurrentVehicle);
			}
			character.SetIntoVehicle(vehicle, VehicleSeat.LeftRear);
			Script.Wait(300);
		}
		finally
		{
			Screen.FadeIn(700);
		}
		Screen.ShowHelpText(L("AMASUV_HT_INTR", "Машина агентства отвезёт вас в агентство. Поставьте метку на карте, чтобы ехать в другое место."), 9000);
		GssiLog.Write("agency suv at " + vector);
	}

	internal static void Tick()
	{
		if (ride != null)
		{
			Ped character = Game.Player.Character;
			if (ride.Car == null || !ride.Car.Exists() || ride.Car.IsDead || ride.Driver == null || !ride.Driver.Exists() || ride.Driver.IsDead || ride.Fled)
			{
				Stop(delete: false);
			}
			else if (!ride.Tick(character) && character.Position.DistanceTo(ride.Car.Position) > 60f)
			{
				Stop(delete: false);
			}
		}
	}

	internal static void Stop(bool delete)
	{
		if (blip != null && blip.Exists())
		{
			blip.Delete();
		}
		blip = null;
		if (ride != null)
		{
			if (delete)
			{
				ride.Release(deleteCar: true);
			}
			else
			{
				ride.DriveAway();
			}
		}
		ride = null;
	}
}
