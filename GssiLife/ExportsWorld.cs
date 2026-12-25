using System;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.UI;

namespace GssiLife;

public sealed class ExportsWorld
{
	private static readonly Vector3[] Spots = new Vector3[26]
	{
		new Vector3(-1030f, -2730f, 20f),
		new Vector3(-1625f, -980f, 13f),
		new Vector3(-250f, -2030f, 27f),
		new Vector3(60f, -1750f, 29f),
		new Vector3(1000f, -50f, 74f),
		new Vector3(690f, 600f, 128f),
		new Vector3(-2240f, 260f, 174f),
		new Vector3(-1290f, 300f, 64f),
		new Vector3(1390f, 3600f, 35f),
		new Vector3(-440f, 6020f, 31f),
		new Vector3(1175f, 2642f, 37f),
		new Vector3(1700f, 4930f, 42f),
		new Vector3(-1370f, 50f, 54f),
		new Vector3(-520f, -250f, 35f),
		new Vector3(190f, -930f, 30f),
		new Vector3(1140f, -793f, 57f),
		new Vector3(2560f, 385f, 108f),
		new Vector3(-740f, 5590f, 41f),
		new Vector3(110f, -720f, 33f),
		new Vector3(1850f, 2600f, 45f),
		new Vector3(-200f, -180f, 43f),
		new Vector3(-1150f, -1600f, 4f),
		new Vector3(100f, -1950f, 20f),
		new Vector3(150f, -1450f, 29f),
		new Vector3(3540f, 3670f, 28f),
		new Vector3(-1220f, -170f, 39f)
	};

	private static readonly Vector3 DropPoint = new Vector3(1204.83f, -3116.08f, 5.06f);

	private readonly Action save;

	private readonly Random rng = new Random();

	private PlayerState state;

	private int day = -1;

	private int mask;

	private int[] list;

	private Vehicle car;

	private int carSlot = -1;

	private Blip carBlip;

	private Blip dropBlip;

	private bool collected;

	private int nextSpawnAt;

	public ExportsWorld(Action save)
	{
		this.save = save;
	}

	internal bool ManagesVehicle(Vehicle vehicle)
	{
		return car == vehicle;
	}

	private void Load()
	{
		int num = ExportsCore.DayNumber(DateTime.UtcNow);
		if (num != day)
		{
			string value;
			int num2 = (state.Data.TryGetValue("exports.day", out value) ? int.Parse(value) : (-1));
			mask = ((num2 == num && state.Data.TryGetValue("exports.mask", out var value2)) ? int.Parse(value2) : 0);
			if (day >= 0 && day != num)
			{
				Cleanup();
				GssiLog.Write("exports: new day, list reset");
			}
			day = num;
			list = ExportsCore.ListForDay(day);
			state.Data["exports.day"] = day.ToString();
			state.Data["exports.mask"] = mask.ToString();
		}
	}

	public string[] TodayLines(PlayerState s)
	{
		state = s;
		Load();
		string[] array = new string[10];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = (((mask & (1 << i)) != 0) ? "[сдана] " : "") + ExportsCore.Labels[list[i]];
		}
		return array;
	}

	public void Tick(PlayerState s, bool unlocked)
	{
		state = s;
		if (!unlocked)
		{
			Cleanup();
			return;
		}
		Load();
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return;
		}
		int gameTime = Game.GameTime;
		if (car != null && (!car.Exists() || car.IsDead))
		{
			Notification.PostTicker("~r~Экзотический экспорт:~s~ машина потеряна, она появится снова позже.", isImportant: true);
			GssiLog.Write("exports: car lost slot " + carSlot);
			Cleanup();
			nextSpawnAt = gameTime + 60000;
		}
		if (car == null)
		{
			int num = ExportsCore.NextSlot(mask);
			if (num >= 0 && gameTime >= nextSpawnAt)
			{
				SpawnCar(num, character.Position);
			}
			return;
		}
		if (!collected && character.IsInVehicle(car))
		{
			collected = true;
			if (carBlip != null && carBlip.Exists())
			{
				carBlip.Delete();
			}
			dropBlip = BlipReg.Make(DropPoint);
			dropBlip.Color = BlipColor.Blue;
			dropBlip.ShowRoute = true;
			dropBlip.Name = "Экзотический экспорт — доки";
			Notification.PostTicker("~b~Экзотический экспорт~s~: отвезите " + ExportsCore.Labels[list[carSlot]] + " в доки. Без розыска.", isImportant: true);
			GssiLog.Write("exports: collected " + ExportsCore.Models[list[carSlot]]);
		}
		if (!collected)
		{
			return;
		}
		float num2 = car.Position.DistanceTo(DropPoint);
		if (num2 < 40f)
		{
			World.DrawMarker(MarkerType.Cylinder, DropPoint - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(5f, 5f, 1f), Color.FromArgb(120, 0, 147, 255));
		}
		if (!(num2 < 7f) || !(car.Speed < 2f))
		{
			return;
		}
		if (Game.Player.WantedLevel > 0)
		{
			Screen.ShowSubtitle("Сначала уйдите от полиции.", 100);
			return;
		}
		long num3 = ExportsCore.Pay(mask, carSlot);
		mask |= 1 << carSlot;
		state.Data["exports.mask"] = mask.ToString();
		GssiLedger.Income("auto_shop", num3, "Экспорт машины");
		save();
		Notification.PostTicker("~g~Экзотический экспорт~s~: машина сдана. $" + num3.ToString("N0") + ((num3 > 20000) ? " (бонус за все 10!)" : ""), isImportant: true);
		GssiLog.Write("exports: delivered slot " + carSlot + " pay " + num3);
		if (character.IsInVehicle(car))
		{
			character.Task.LeaveVehicle(car, closeDoor: false);
		}
		car.IsPersistent = false;
		car.MarkAsNoLongerNeeded();
		car = null;
		if (dropBlip != null && dropBlip.Exists())
		{
			dropBlip.Delete();
		}
		dropBlip = null;
		collected = false;
		carSlot = -1;
		nextSpawnAt = gameTime + 60000;
	}

	private void SpawnCar(int slot, Vector3 playerPos)
	{
		for (int i = 0; i < 10; i++)
		{
			Vector3 vector = Spots[rng.Next(Spots.Length)];
			if (vector.DistanceTo(playerPos) < 300f)
			{
				continue;
			}
			Model model = new Model(ExportsCore.Models[list[slot]]);
			if (!model.IsInCdImage || !model.IsVehicle)
			{
				GssiLog.Write("exports: model not in game " + ExportsCore.Models[list[slot]] + " — counted as delivered without pay");
				mask |= 1 << slot;
				state.Data["exports.mask"] = mask.ToString();
			}
			else if (model.Request(4000))
			{
				Vector3 vector2 = World.GetNextPositionOnStreet(vector);
				if (vector2 == Vector3.Zero || vector2.DistanceTo(vector) > 200f)
				{
					vector2 = vector;
				}
				car = World.CreateVehicle(model, vector2, rng.Next(360));
				MissionCar.Mark(car);
				model.MarkAsNoLongerNeeded();
				if (!(car == null))
				{
					car.IsPersistent = true;
					car.LockStatus = VehicleLockStatus.Unlocked;
					car.Mods.InstallModKit();
					car.Mods.PrimaryColor = (VehicleColor)rng.Next(0, 160);
					carSlot = slot;
					collected = false;
					carBlip = car.AddBlip();
					carBlip.Color = BlipColor.Blue;
					carBlip.Name = "Экзотический экспорт: " + ExportsCore.Labels[list[slot]];
					GssiLog.Write("exports: spawned " + ExportsCore.Models[list[slot]] + " at " + vector2);
				}
			}
			break;
		}
	}

	public void Cleanup()
	{
		if (carBlip != null && carBlip.Exists())
		{
			carBlip.Delete();
		}
		if (dropBlip != null && dropBlip.Exists())
		{
			dropBlip.Delete();
		}
		if (car != null && car.Exists() && !Game.Player.Character.IsInVehicle(car))
		{
			car.Delete();
		}
		car = null;
		carBlip = null;
		dropBlip = null;
		collected = false;
		carSlot = -1;
	}
}
