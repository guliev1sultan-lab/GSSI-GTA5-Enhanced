using System;
using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

public sealed class SpecialVehicleWorld
{
	private readonly ObjectPool pool;

	private readonly NativeMenu menu = new NativeMenu("", "Спецтранспорт");

	private readonly Random rng = new Random();

	private PlayerState state;

	private Action save;

	private Vehicle current;

	private Blip currentBlip;

	private int mission = -1;

	private int missionDeadline;

	private readonly int[] missionNext = new int[8];

	private readonly List<Ped> enemies = new List<Ped>();

	private readonly List<Vehicle> targets = new List<Vehicle>();

	private Blip goal;

	private static readonly Vector3 BasementAnchor = new Vector3(974.9542f, -3000.0908f, -35f);

	private static readonly float[][] BasementOffset = new float[8][]
	{
		new float[3] { -12.8555f, -7.5889f, 3.2237f },
		new float[3] { -12.647f, -7.3855f, -4.5872f },
		new float[3] { -12.6738f, -7.2808f, -12.3512f },
		new float[3] { -13.4795f, -7.8441f, -20.1239f },
		new float[3] { -12.8886f, 6.7109f, -20.178f },
		new float[3] { -12.7351f, 7.4053f, -12.3901f },
		new float[3] { -12.9813f, 7.6892f, 3.2148f },
		new float[3] { -13.1537f, 6.6609f, 11.0604f }
	};

	private static readonly Vector3 BasementProbe = new Vector3(969.5376f, -3000.4111f, -48.6469f);

	private static readonly Vector3 BasementDoor = new Vector3(978.2659f, -2999.1682f, -48.6471f);

	private static readonly Vector3 WarehouseInside = new Vector3(970.171f, -2995.51f, -40f);

	private readonly Vehicle[] shown = new Vehicle[8];

	private bool inBasement;

	private readonly List<Vector3> svPoints = new List<Vector3>();

	private readonly List<Prop> svProps = new List<Prop>();

	private readonly List<Blip> svBlips = new List<Blip>();

	private int svCount;

	private int svNeed;

	private int svStage;

	private int svTimer;

	private int svSlowSince;

	private int svNextWave;

	private int svLastHealth;

	private Vehicle svCargo;

	private Vector3 svDrop;

	internal Action<Vehicle, Func<Vehicle, bool>> OpenWorkshopTuning;

	public SpecialVehicleWorld(ObjectPool pool)
	{
		this.pool = pool;
		pool.Add(menu);
	}

	internal static Vector3 BasementSlot(int i, out float heading)
	{

		float[] array = BasementOffset[SpecialVehicleCatalog.BasementSlot[i]];
		heading = ((SpecialVehicleCatalog.BasementSlot[i] < 4) ? 0f : 180f);
		return BasementAnchor + new Vector3(array[2], array[1], array[0]);
	}

	public void EnterBasement(PlayerState s, Action saveState)
	{
		state = s;
		save = saveState;
		if (Warehouse(s) != null)
		{
			GoBasement();
		}
	}

	private void GoBasement()
	{
		Ped character = Game.Player.Character;
		GTA.UI.Screen.FadeOut(500);
		Script.Wait(600);
		bool moved = false;
		try
		{
			int num = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS_WITH_TYPE, BasementProbe.X, BasementProbe.Y, BasementProbe.Z, "imp_impexp_int_02");
			if (num == 0)
			{
				GssiLog.Write("svw: basement interior not found");
				Notification.PostTicker("~r~Подвал склада сейчас недоступен.", isImportant: true);
				return;
			}

			Function.Call(Hash.DISABLE_INTERIOR, num, false);
			Function.Call(Hash.CAP_INTERIOR, num, false);
			BusinessKit.Pin(num, BasementProbe, "vehicle warehouse basement");

			bool changed = false;
			int[] array = new int[4] { 1, 6, 7, 8 };
			foreach (int num3 in array)
			{
				if (!Function.Call<bool>(Hash.IS_INTERIOR_ENTITY_SET_ACTIVE, num, "pump_0" + num3))
				{
					Function.Call(Hash.ACTIVATE_INTERIOR_ENTITY_SET, num, "pump_0" + num3);
					changed = true;
				}
			}
			array = new int[4] { 2, 3, 4, 5 };
			foreach (int num3 in array)
			{
				if (Function.Call<bool>(Hash.IS_INTERIOR_ENTITY_SET_ACTIVE, num, "pump_0" + num3))
				{
					Function.Call(Hash.DEACTIVATE_INTERIOR_ENTITY_SET, num, "pump_0" + num3);
					changed = true;
				}
			}
			if (changed)
			{
				BusinessKit.RefreshIfLoaded(num, "special vehicle");
			}
			int num2 = Game.GameTime + 8000;
			while (!Function.Call<bool>(Hash.IS_INTERIOR_READY, num) && Game.GameTime < num2)
			{
				Script.Yield();
			}
			if (!Function.Call<bool>(Hash.IS_INTERIOR_READY, num))
			{
				GssiLog.Write("svw: basement not ready, stay");
				Notification.PostTicker("~r~Подвал склада не загрузился, попробуйте ещё раз.", isImportant: true);
				return;
			}

			Vector3 back = character.Position;
			character.IsPositionFrozen = true;
			character.PositionNoOffset = BasementDoor;
			character.Heading = 90f;
			num2 = Game.GameTime + 6000;
			while (!Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, character.Handle) && Game.GameTime < num2)
			{
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, BasementDoor.X, BasementDoor.Y, BasementDoor.Z);
				Script.Yield();
			}
			if (!Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, character.Handle))
			{
				character.PositionNoOffset = back;
				GssiLog.Write("svw: basement collision not loaded, back");
				Notification.PostTicker("~r~Подвал склада не загрузился, попробуйте ещё раз.", isImportant: true);
				return;
			}
			GssiLog.Write("svw: basement interior " + num + " entered");
			inBasement = true;
			moved = true;
			character.IsPositionFrozen = false;
			ShowStored();
		}
		finally
		{
			if (!moved)
			{
				character.IsPositionFrozen = false;
			}
			GTA.UI.Screen.FadeIn(600);
		}
	}

	private void ShowStored()
	{
		for (int i = 0; i < shown.Length; i++)
		{
			if (!SpecialVehicleCatalog.Owned(state, i) || (shown[i] != null && shown[i].Exists()) || (current != null && current.Exists() && current.Model.Hash == Game.GenerateHash(SpecialVehicleCatalog.Models[i])))
			{
				continue;
			}
			Model model = new Model(SpecialVehicleCatalog.Models[i]);
			if (model.IsInCdImage && model.Request(5000))
			{
				float heading;
				Vector3 position = BasementSlot(i, out heading);
				shown[i] = World.CreateVehicle(model, position, heading);
				model.MarkAsNoLongerNeeded();
				if (shown[i] != null)
				{
					shown[i].IsPersistent = true;
					shown[i].PlaceOnGround();
					shown[i].LockStatus = VehicleLockStatus.Unlocked;
					ApplySaved(shown[i], i);
				}
			}
		}
	}

	private void HideStored()
	{
		for (int i = 0; i < shown.Length; i++)
		{
			if (shown[i] != null && shown[i].Exists() && !Game.Player.Character.IsInVehicle(shown[i]))
			{
				shown[i].Delete();
			}
			shown[i] = null;
		}
	}

	private void TickBasement(Ped me)
	{
		if (!inBasement)
		{
			return;
		}
		if (me.Position.DistanceTo(BasementProbe) > 45f)
		{
			inBasement = false;
			HideStored();
			return;
		}
		PropertyRules.NoCombatThisFrame(me);
		if (me.IsInVehicle())
		{
			int num = Array.FindIndex(shown, (Vehicle x) => x != null && x.Exists() && me.IsInVehicle(x));
			if (num < 0 || me.CurrentVehicle.Driver != me || VehicleWorkshop.Visible)
			{
				return;
			}
			VehicleWorkshop.EnsureDrivable(me.CurrentVehicle, "special vehicle");
			GssiHint.Frame("~INPUT_CONTEXT~ Выехать со склада на " + SpecialVehicleCatalog.Names[num] + "\n~INPUT_DETONATE~ Мастерская CEO (тюнинг)");
			if (Game.IsControlJustPressed(Control.Detonate))
			{
				OpenWorkshop(shown[num], num);
				return;
			}
			if (Game.IsControlJustPressed(Control.Context))
			{
				BusinessState businessState = Warehouse(state);
				GTA.UI.Screen.FadeOut(500);
				Script.Wait(600);
				Vehicle vehicle = shown[num];
				shown[num] = null;
				me.Task.WarpOutOfVehicle(vehicle);
				if (vehicle.Exists())
				{
					vehicle.Delete();
				}
				inBasement = false;
				HideStored();
				if (businessState != null && businessState.Location >= 0 && businessState.Location < VehicleCargoWorld.Entrances.Length)
				{
					SafeMove.Exit(me, VehicleCargoWorld.Entrances[businessState.Location]);
				}
				Script.Wait(300);
				GTA.UI.Screen.FadeIn(300);
				Deliver(num);
			}
			return;
		}
		World.DrawMarker(MarkerType.Cylinder, BasementDoor - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(1f, 1f, 0.8f), Color.FromArgb(120, 93, 182, 229));
		if (me.Position.DistanceTo(BasementDoor) < 1.5f)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ Подняться на склад автомобилей");
			if (Game.IsControlJustPressed(Control.Context))
			{
				GTA.UI.Screen.FadeOut(500);
				Script.Wait(600);
				inBasement = false;
				HideStored();
				SafeMove.Exit(me, WarehouseInside);
				GTA.UI.Screen.FadeIn(600);
			}
		}
	}

	internal bool ManagesVehicle(Vehicle v)
	{
		return v != null && current != null && v == current;
	}

	private static BusinessState Warehouse(PlayerState s)
	{
		foreach (BusinessState value in s.Businesses.Values)
		{
			if (value.Owned && value.Category == "vehicle_wh")
			{
				return value;
			}
		}
		return null;
	}

	public void Open(PlayerState s, Action saveState)
	{
		state = s;
		save = saveState;
		if (Warehouse(s) == null)
		{
			Notification.PostTicker("Нужен склад автомобилей (Import/Export).", isImportant: true);
			return;
		}
		menu.Clear();
		menu.Name = "Спецтранспорт · угнано машин: " + SpecialVehicleCatalog.Steals(s);
		NativeItem nativeItem = new NativeItem("Хранилище спецтранспорта", "Подвал склада автомобилей: купленный спецтранспорт стоит на своих местах.");
		nativeItem.Activated += delegate
		{
			menu.Visible = false;
			GoBasement();
		};
		menu.Add(nativeItem);
		for (int j = 0; j < SpecialVehicleCatalog.Models.Length; j++)
		{
			int i = j;
			string text = SpecialVehicleCatalog.Names[j];
			if (SpecialVehicleCatalog.Owned(s, j))
			{
				NativeItem nativeItem2 = new NativeItem("Подать: " + text, "Спецтранспорт со склада автомобилей.");
				nativeItem2.Activated += delegate
				{
					menu.Visible = false;
					Deliver(i);
				};
				menu.Add(nativeItem2);
				NativeItem nativeItem5 = new NativeItem("Мастерская CEO: " + text, "Тюнинг спецтранспорта (Vehicle Workshop в гараже офиса). Сядьте за руль этой машины — поданной или в подвале склада.");
				nativeItem5.Enabled = HasWorkshop(s);
				if (!nativeItem5.Enabled)
				{
					nativeItem5.AltTitle = "нужна мастерская";
				}
				nativeItem5.Activated += delegate
				{
					menu.Visible = false;
					Vehicle currentVehicle = Game.Player.Character.CurrentVehicle;
					if (currentVehicle == null || SpecialVehicleCatalog.IndexOf(currentVehicle) != i)
					{
						Notification.PostTicker("Сядьте за руль: " + SpecialVehicleCatalog.Names[i] + ".", isImportant: true);
						return;
					}
					OpenWorkshop(currentVehicle, i);
				};
				menu.Add(nativeItem5);
			}
			else
			{
				long num = SpecialVehicleCatalog.PriceFor(s, j);
				NativeItem nativeItem3 = new NativeItem("Купить: " + text, SpecialVehicleCatalog.Done(s, j) ? "Цена со скидкой (Special Vehicle Work выполнен)." : "Скидку даёт выполнение Special Vehicle Work с этой машиной.");
				nativeItem3.AltTitle = "$" + num.ToString("N0");
				nativeItem3.Activated += delegate
				{
					Buy(i);
				};
				menu.Add(nativeItem3);
			}
			bool flag = SpecialVehicleCatalog.Unlocked(s, j);
			int num2 = missionNext[j] - Game.GameTime;
			NativeItem nativeItem4 = new NativeItem("Special Vehicle Work: " + text, flag ? ("Задание на этой машине. Оплата $" + SpecialVehicleCatalog.MissionPay[j].ToString("N0") + (SpecialVehicleCatalog.Done(s, j) ? "" : ", открывает скидку на машину.")) : ("Откроется после " + SpecialVehicleCatalog.UnlockSteals[j] + " угнанных машин."));
			nativeItem4.Enabled = flag && mission < 0 && num2 <= 0;
			nativeItem4.AltTitle = ((!flag) ? ("\ud83d\udd12 " + SpecialVehicleCatalog.UnlockSteals[j]) : ((num2 > 0) ? (num2 / 60000 + 1 + " мин") : (SpecialVehicleCatalog.Done(s, j) ? "выполнено" : "")));
			nativeItem4.Activated += delegate
			{
				menu.Visible = false;
				StartMission(i);
			};
			menu.Add(nativeItem4);
		}
		menu.Visible = true;
	}

	private void Buy(int i)
	{
		long num = SpecialVehicleCatalog.PriceFor(state, i);
		if (Game.Player.Money < num)
		{
			Notification.PostTicker("~r~Не хватает денег.", isImportant: true);
			return;
		}
		int money = Game.Player.Money;
		Game.Player.Money = (int)(money - num);
		state.Data["svw.owned." + i] = "1";
		try
		{
			save();
		}
		catch (Exception ex)
		{
			state.Data.Remove("svw.owned." + i);
			Game.Player.Money = money;
			GssiLog.Write("svw buy save: " + ex.Message);
			return;
		}
		Notification.PostTicker("Warstock: " + SpecialVehicleCatalog.Names[i] + " доставлен на склад автомобилей.", isImportant: true);
		GssiLog.Write("svw: bought " + SpecialVehicleCatalog.Models[i] + " for " + num);
		Open(state, save);
	}

	private Vehicle SpawnSpecial(int i)
	{
		Ped character = Game.Player.Character;
		if (SpawnSpots.InClosedInterior(character))
		{
			Notification.PostTicker("Выйдите на улицу — сюда спецтранспорт не подать.", isImportant: true);
			return null;
		}
		Model model = new Model(SpecialVehicleCatalog.Models[i]);
		if (!model.IsInCdImage)
		{
			model = new Model((i == 0) ? "dune4" : SpecialVehicleCatalog.Models[i]);
		}
		if (!model.IsInCdImage || !model.Request(5000))
		{
			Notification.PostTicker("~r~Модель недоступна.", isImportant: true);
			return null;
		}
		if (current != null && current.Exists() && !character.IsInVehicle(current))
		{
			current.Delete();
		}
		float heading;
		Vector3 position = SpawnSpots.Car(character.Position, out heading);
		current = World.CreateVehicle(model, position, heading);
		MissionCar.Mark(current);
		model.MarkAsNoLongerNeeded();
		if (current == null)
		{
			return null;
		}
		current.IsPersistent = true;
		if (SpecialVehicleCatalog.Owned(state, i))
		{
			ApplySaved(current, i);
		}
		else
		{
			SpecialVehicleCatalog.Setup(current);
		}
		currentBlip = current.AddBlip();
		currentBlip.Color = BlipColor.Blue;
		currentBlip.Name = SpecialVehicleCatalog.Names[i];
		GTA.UI.Screen.FadeOut(400);
		Script.Wait(500);
		try
		{
			character.SetIntoVehicle(current, VehicleSeat.Driver);
		}
		finally
		{
			GTA.UI.Screen.FadeIn(500);
		}
		return current;
	}

	private void ApplySaved(Vehicle v, int i)
	{
		string value;
		if (state != null && state.Data.TryGetValue("svw.mods." + i, out value) && !string.IsNullOrEmpty(value))
		{
			try
			{
				VehicleSnapshot.Deserialize(value)?.Apply(v);
			}
			catch (Exception ex)
			{
				GssiLog.Write("svw mods apply: " + ex.Message);
			}
		}
		SpecialVehicleCatalog.Setup(v);
	}

	private static bool HasWorkshop(PlayerState s)
	{
		foreach (BusinessState value in s.Businesses.Values)
		{
			if (value.Owned && value.Category == "ceo_office" && value.Location >= 0 && value.Location < 4 && new OfficeGarageState(s, value.Location).OwnsWorkshop)
			{
				return true;
			}
		}
		return false;
	}

	private void OpenWorkshop(Vehicle v, int i)
	{
		if (v == null || !v.Exists())
		{
			return;
		}
		if (!HasWorkshop(state))
		{
			Notification.PostTicker("Нужна мастерская CEO (Vehicle Workshop) в гараже офиса.", isImportant: true);
			return;
		}
		GssiLog.Write("svw: workshop open " + SpecialVehicleCatalog.Models[i]);

		VehicleWorkshop.Open(v, "Мастерская CEO", delegate(Vehicle car)
		{
			string old;
			bool had = state.Data.TryGetValue("svw.mods." + i, out old);
			state.Data["svw.mods." + i] = VehicleSnapshot.Capture(car).Serialize();
			try
			{
				save();
			}
			catch (Exception ex)
			{
				if (had)
				{
					state.Data["svw.mods." + i] = old;
				}
				else
				{
					state.Data.Remove("svw.mods." + i);
				}
				GssiLog.Write("svw mods save: " + ex.Message);
				return false;
			}
			SpecialVehicleCatalog.Setup(car);
			GssiLog.Write("svw: workshop saved " + SpecialVehicleCatalog.Models[i]);
			return true;
		});
	}

	private void Deliver(int i)
	{
		if (SpawnSpecial(i) != null)
		{
			GssiLog.Write("svw: delivered " + SpecialVehicleCatalog.Models[i]);
		}
	}

	private static string T(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private void SvBlip(Vector3 at, BlipColor color, string name, bool route = false)
	{
		Blip blip = BlipReg.Make(at);
		blip.Color = color;
		blip.Name = name;
		blip.Scale = 0.8f;
		blip.ShowRoute = route;
		svBlips.Add(blip);
	}

	private void SvClearBlips()
	{
		foreach (Blip svBlip in svBlips)
		{
			if (svBlip != null && svBlip.Exists())
			{
				svBlip.Delete();
			}
		}
		svBlips.Clear();
	}

	private void SvEnemyCars(string car, string ped, int cars)
	{
		Model model = new Model(car);
		Model model2 = new Model(ped);
		if (!model.Request(3000) || !model2.Request(3000))
		{
			return;
		}
		for (int i = 0; i < cars; i++)
		{
			Vector3 nextPositionOnStreet = World.GetNextPositionOnStreet(current.Position - current.ForwardVector * (110f + 40f * (float)i));
			Vehicle vehicle = World.CreateVehicle(model, nextPositionOnStreet, current.Heading);
			if (vehicle == null)
			{
				continue;
			}
			targets.Add(vehicle);
			for (int j = -1; j <= 0; j++)
			{
				Ped ped2 = vehicle.CreatePedOnSeat((VehicleSeat)j, model2);
				if (!(ped2 == null))
				{
					ped2.Weapons.Give(WeaponHash.MicroSMG, 500, equipNow: true, isAmmoLoaded: true);
					ped2.RelationshipGroup = Game.GenerateHash("HATES_PLAYER");
					ped2.Task.Combat(Game.Player.Character);
					Blip blip = ped2.AddBlip();
					if (blip != null)
					{
						blip.Color = BlipColor.Red;
						blip.Scale = 0.7f;
					}
					enemies.Add(ped2);
				}
			}
		}
		model.MarkAsNoLongerNeeded();
		model2.MarkAsNoLongerNeeded();
	}

	private void SvGuards(string ped, Vector3[] at)
	{
		Model model = new Model(ped);
		if (!model.Request(3000))
		{
			return;
		}
		foreach (Vector3 position in at)
		{
			Ped ped2 = World.CreatePed(model, position);
			if (!(ped2 == null))
			{
				ped2.Weapons.Give(WeaponHash.AssaultRifle, 500, equipNow: true, isAmmoLoaded: true);
				ped2.RelationshipGroup = Game.GenerateHash("HATES_PLAYER");
				ped2.Task.GuardCurrentPosition();
				Blip blip = ped2.AddBlip();
				if (blip != null)
				{
					blip.Color = BlipColor.Red;
					blip.Scale = 0.6f;
				}
				enemies.Add(ped2);
			}
		}
		model.MarkAsNoLongerNeeded();
	}

	private void SvSupplies(Vector3[] at, int max, bool onWater)
	{
		Model model = new Model("prop_box_wood02a_pu");
		if (!model.Request(3000))
		{
			return;
		}
		for (int i = 0; i < at.Length && i < max; i++)
		{
			Prop prop = World.CreateProp(model, at[i], dynamic: false, !onWater);
			if (!(prop == null))
			{
				prop.IsPositionFrozen = onWater;
				Blip blip = prop.AddBlip();
				if (blip != null)
				{
					blip.Color = BlipColor.Red;
					blip.Scale = 0.7f;
					blip.Name = T("PLOUGH_BL_O", "Припасы");
				}
				svProps.Add(prop);
			}
		}
		model.MarkAsNoLongerNeeded();
	}

	private Vector3 SvNearestRow(Vector3[][] rows, out int row)
	{
		Vector3 position = Game.Player.Character.Position;
		float num = float.MaxValue;
		row = 0;
		for (int i = 0; i < rows.Length; i++)
		{
			float num2 = rows[i][0].DistanceTo(position);
			if (num2 < num)
			{
				num = num2;
				row = i;
			}
		}
		return rows[row][0];
	}

	private void StartMission(int i)
	{
		if (SpawnSpecial(i) == null)
		{
			return;
		}
		mission = i;
		missionDeadline = Game.GameTime + SpecialVehicleCatalog.LimitMin[i] * 60 * 1000;
		svPoints.Clear();
		svCount = 0;
		svNeed = 0;
		svStage = 0;
		svTimer = 0;
		svSlowSince = 0;
		svNextWave = 0;
		svCargo = null;
		Vector3 me = Game.Player.Character.Position;
		Vector3[][] array;
		Vector3[][] array3;
		Vector3[] collection;
		List<Vector3> list;
		switch (i)
		{
		case 2:
			array = SvWorkData.StockCrates;
			goto IL_00e1;
		case 0:
			array = SvWorkData.RampedCrates;
			goto IL_00e1;
		case 1:
		case 6:
		{
			Vector3 vector = VehicleCargoData.SellDrop[rng.Next(VehicleCargoData.SellDrop.Length)];
			for (int k = 0; k < 40; k++)
			{
				if (!(vector.DistanceTo(me) < 1500f))
				{
					break;
				}
				vector = VehicleCargoData.SellDrop[rng.Next(VehicleCargoData.SellDrop.Length)];
			}
			svDrop = vector;
			SetGoal(svDrop, "Точка сдачи");
			if (i == 1)
			{
				Model model = new Model("zentorno");
				if (model.Request(4000))
				{
					svCargo = World.CreateVehicle(model, current.Position + new Vector3(0f, 0f, 3f), current.Heading);
					MissionCar.Mark(svCargo);
					model.MarkAsNoLongerNeeded();
					if (svCargo != null)
					{
						svCargo.IsPersistent = true;
						svCargo.AttachTo(current, new Vector3(0f, -2.6f, 1.25f), Vector3.Zero);
					}
				}
			}
			svLastHealth = 1000;
			svNextWave = Game.GameTime + 30000;
			Notification.PostTicker("~b~" + ((i == 1) ? T("FRT_TRNS", "Transporter") : T("FRT_MODE", "Fortified")) + "~s~: " + T("SIMP_TRN_2", "Доставьте ~a~ в ~y~точку сдачи.").Replace("~a~", (i == 1) ? "машину" : "Armored Boxville"), isImportant: true);
			break;
		}
		case 3:
		{
			List<int> list2 = new List<int>();
			for (int j = 0; j < SvWorkData.PlowSupplies.Length; j++)
			{
				list2.Add(j);
			}
			list2.Sort((int a, int b) => SvWorkData.PlowSupplies[a][0].DistanceTo(me).CompareTo(SvWorkData.PlowSupplies[b][0].DistanceTo(me)));
			for (int j = 0; j < 3; j++)
			{
				svPoints.Add(new Vector3(list2[j], 0f, 0f));
			}
			svStage = -1;
			Notification.PostTicker("~b~Plowed~s~: " + T("PLOUGH_INTHL", "Сядьте в Phantom Wedge и разбейте им все ящики с припасами противника."), isImportant: true);
			break;
		}
		case 4:
		{
			svTimer = Game.GameTime + 15000;
			Vector3[] array2 = SvWorkData.VelocityCheckpoints[0];
			foreach (Vector3 item in array2)
			{
				svPoints.Add(item);
			}
			foreach (Vector3 svPoint in svPoints)
			{
				SvBlip(svPoint, BlipColor.Yellow, T("IE_VEL_CHECKP", "Контрольная точка"));
			}
			GTA.UI.Screen.ShowHelpText(T("IE_VEL_HLP_04", "Вы за рулём Rocket Voltic. Бомба скоро активируется. Наберите скорость и держитесь выше черты на спидометре."), 9000);
			break;
		}
		case 5:
		{
			int row;
			Vector3 at = SvNearestRow(SvWorkData.AmphibSupplies, out row);
			svStage = row;
			svNeed = 9;
			SetGoal(at, T("AMPHIB_BL" + row, "Район"));
			Notification.PostTicker("~b~Amphibious Assault~s~: " + T("AMPHIB_DESTC", "Уничтожьте ~r~припасы."), isImportant: true);
			break;
		}
		case 7:
			{
				list = new List<Vector3>(SvWorkData.FullyTargets[0]);
				list.Sort((Vector3 a, Vector3 b) => a.DistanceTo(me).CompareTo(b.DistanceTo(me)));
				svNeed = 10;
				for (int j = 0; j < svNeed; j++)
				{
					svPoints.Add(list[j]);
					SvBlip(list[j], BlipColor.Red, "Машина с турелью");
				}
				Notification.PostTicker("~b~" + T("FULLY_TITLE", "FULLY LOADED") + "~s~: " + T("FULLY_OBJA", "Уничтожьте ~r~машины с турелями."), isImportant: true);
				GTA.UI.Screen.ShowHelpText(T("FULLY_HLPRN", "Нажмите ~INPUT_VEH_SELECT_NEXT_WEAPON~ для смены оружия Ruiner 2000 и ~INPUT_VEH_AIM~ для огня."), 8000);
				break;
			}
			IL_00e1:
			array3 = array;
			collection = array3[rng.Next(array3.Length)];
			list = new List<Vector3>(collection);
			if (i == 0)
			{
				list.Sort((Vector3 a, Vector3 b) => a.DistanceTo(me).CompareTo(b.DistanceTo(me)));
			}
			svNeed = ((i == 0) ? 15 : Math.Min(30, list.Count));
			for (int j = 0; j < svNeed && j < list.Count; j++)
			{
				svPoints.Add(list[j]);
				SvBlip(list[j], BlipColor.Green, T("IE_RAM_HUD_02", "Ящик с грузом"));
			}
			Notification.PostTicker("~b~" + ((i == 0) ? T("IE_RAM_INT_T", "RAMPED UP") : T("IE_STK_INT_T", "STOCKPILING")) + "~s~: " + ((i == 0) ? "соберите ящики с грузом на Ramp Buggy." : T("IE_STK_OBJ_02", "Соберите ящики с грузом, пока их не уничтожили.")), isImportant: true);
			break;
		}
		GssiLog.Write("svw: mission " + i + " points " + svPoints.Count);
	}

	private void SetGoal(Vector3 at, string name)
	{
		if (goal != null && goal.Exists())
		{
			goal.Delete();
		}
		goal = BlipReg.Make(at);
		goal.Color = BlipColor.Yellow;
		goal.ShowRoute = true;
		goal.Name = name;
	}

	public void Tick(PlayerState s, Action saveState)
	{
		state = s;
		save = saveState;
		Ped character = Game.Player.Character;
		TickBasement(character);
		if (current != null && mission < 0 && current.Exists() && !character.IsInVehicle(current) && character.Position.DistanceTo(current.Position) > 150f)
		{
			Cleanup();
		}
		if (mission < 0)
		{
			return;
		}
		if (character.IsDead || current == null || !current.Exists() || current.IsDead)
		{
			EndMission(ok: false);
			return;
		}
		int num = missionDeadline - Game.GameTime;
		bool flag = num <= 0;
		string text = Math.Max(0, num) / 60000 + ":" + (Math.Max(0, num) / 1000 % 60).ToString("00");
		bool flag2 = character.IsInVehicle(current);
		switch (mission)
		{
		case 0:
		case 2:
			if (flag2)
			{
				for (int num2 = svPoints.Count - 1; num2 >= 0; num2--)
				{
					if (current.Position.DistanceTo2D(svPoints[num2]) < 7f)
					{
						svPoints.RemoveAt(num2);
						svCount++;
						if (num2 < svBlips.Count)
						{
							if (svBlips[num2].Exists())
							{
								svBlips[num2].Delete();
							}
							svBlips.RemoveAt(num2);
						}
					}
				}
			}
			GTA.UI.Screen.ShowSubtitle(T("IE_STK_HUD_01", "ЯЩИКОВ СОБРАНО") + ": " + svCount + "/" + svNeed + "  ·  " + text, 100);
			if (!flag2 && mission == 2)
			{
				GssiHint.Frame(T("IE_STK_HLP_04", "Собирать ящики можно только на Blazer Aqua."));
			}
			if (svCount >= svNeed || flag)
			{
				EndMission(svCount > 0);
			}
			break;
		case 1:
		case 6:
		{
			if (flag)
			{
				EndMission(ok: false);
				break;
			}
			Vehicle vehicle2 = ((mission == 1) ? svCargo : current);
			if (vehicle2 == null || !vehicle2.Exists() || vehicle2.IsDead)
			{
				EndMission(ok: false);
				break;
			}
			GTA.UI.Screen.ShowSubtitle(((mission == 1) ? T("SIMP_TRN_BAR", "СОСТОЯНИЕ МАШИНЫ") : T("SIMP_TRN_BAR1", "СОСТОЯНИЕ ФУРГОНА")) + ": " + Math.Max(0, (int)(vehicle2.BodyHealth / 10f)) + "%  ·  " + text, 100);
			if (flag2 && Game.GameTime > svNextWave && svCount < 3)
			{
				svCount++;
				svNextWave = Game.GameTime + 75000;
				SvEnemyCars((mission == 1) ? "baller" : "insurgent2", (mission == 1) ? "G_M_Y_Lost_01" : "S_M_Y_BlackOps_01", 2);
			}
			if (current.Position.DistanceTo(svDrop) < 60f)
			{
				World.DrawMarker(MarkerType.Cylinder, svDrop - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(6f, 6f, 1.2f), Color.FromArgb(120, 240, 200, 80));
			}
			if (flag2 && current.Position.DistanceTo(svDrop) < 8f && current.Speed < 2f)
			{
				EndMission(ok: true);
			}
			break;
		}
		case 3:
		{
			if (flag)
			{
				EndMission(ok: false);
				break;
			}
			if (svProps.Count == 0)
			{
				svStage++;
				if (svStage >= svPoints.Count)
				{
					EndMission(ok: true);
					break;
				}
				int num3 = (int)svPoints[svStage].X;
				foreach (Ped enemy in enemies)
				{
					if (enemy != null && enemy.Exists())
					{
						if (enemy.AttachedBlip != null)
						{
							enemy.AttachedBlip.Delete();
						}
						enemy.MarkAsNoLongerNeeded();
					}
				}
				enemies.Clear();
				SvSupplies(SvWorkData.PlowSupplies[num3], 4, onWater: false);
				SvGuards("G_M_Y_Lost_01", SvWorkData.PlowGuards[num3]);
				SetGoal(SvWorkData.PlowSupplies[num3][0], T("PLOUGH_BLLR" + num3, "Место " + (svStage + 1)));
				Notification.PostTicker("Цель " + (svStage + 1) + "/3: " + T("PLOUGH_BLLR" + num3, "припасы") + ".", isImportant: true);
			}
			for (int num2 = svProps.Count - 1; num2 >= 0; num2--)
			{
				Prop prop = svProps[num2];
				if (prop == null || !prop.Exists())
				{
					svProps.RemoveAt(num2);
				}
				else if (flag2 && current.Position.DistanceTo(prop.Position) < 5.5f && current.Speed > 3f)
				{
					if (prop.AttachedBlip != null)
					{
						prop.AttachedBlip.Delete();
					}
					World.AddExplosion(prop.Position, ExplosionType.Grenade, 0.2f, 0.3f, null, aubidble: true, invisible: true);
					prop.Delete();
					svProps.RemoveAt(num2);
					svCount++;
				}
			}
			GTA.UI.Screen.ShowSubtitle(T("PLOUGH_HUD_D", "ПРИПАСОВ УНИЧТОЖЕНО") + ": " + svCount + "/12  ·  " + text, 100);
			break;
		}
		case 4:
		{
			if (flag)
			{
				EndMission(ok: true);
				break;
			}
			float num4 = current.Speed * 3.6f;
			if (svStage == 0)
			{
				GTA.UI.Screen.ShowSubtitle(T("IE_VEL_BOMB", "АКТИВАЦИЯ БОМБЫ") + ": " + Math.Max(0, (svTimer - Game.GameTime) / 1000) + " c  ·  " + text, 100);
				if (Game.GameTime > svTimer)
				{
					svStage = 1;
					GTA.UI.Screen.ShowHelpText(T("IE_VEL_HLP_06", "Бомба активирована. Держите Rocket Voltic выше ~1~ км/ч, чтобы она не взорвалась.").Replace("~1~", "100"), 8000);
				}
			}
			else
			{
				if (num4 >= 100f)
				{
					svSlowSince = 0;
				}
				else if (svSlowSince == 0)
				{
					svSlowSince = Game.GameTime;
				}
				else if (Game.GameTime - svSlowSince > 7500)
				{
					current.Explode();
					EndMission(ok: false);
					break;
				}
				GTA.UI.Screen.ShowSubtitle((int)num4 + " / 100 км/ч  ·  " + text + ((svSlowSince != 0) ? ("  ·  ~r~" + T("IE_VEL_EXPL", "ВЗРЫВ") + ": " + Math.Max(0f, 7.5f - (float)(Game.GameTime - svSlowSince) / 1000f).ToString("0.0") + " c") : ""), 100);
				if (svSlowSince != 0)
				{
					GssiHint.Frame(T("IE_VEL_HLP_05", "Скорость упала ниже ~1~ км/ч. Нажмите ~INPUT_VEH_HORN~ для ракетного ускорения.").Replace("~1~", "100"));
				}
			}
			for (int num2 = svPoints.Count - 1; num2 >= 0; num2--)
			{
				if (current.Position.DistanceTo(svPoints[num2]) < 12f)
				{
					svPoints.RemoveAt(num2);
					if (num2 < svBlips.Count)
					{
						if (svBlips[num2].Exists())
						{
							svBlips[num2].Delete();
						}
						svBlips.RemoveAt(num2);
					}
					missionDeadline -= 20000;
					Notification.PostTicker(T("IE_VEL_TCK_01", "Вы взяли контрольную точку: таймер сокращён."), isImportant: true);
				}
			}
			break;
		}
		case 5:
		{
			if (flag)
			{
				EndMission(ok: false);
				break;
			}
			if (svProps.Count == 0 && svCount == 0)
			{
				if (character.Position.DistanceTo(SvWorkData.AmphibSupplies[svStage][0]) > 350f)
				{
					break;
				}
				SvSupplies(SvWorkData.AmphibSupplies[svStage], 9, onWater: true);
				Model model3 = new Model("dinghy");
				Model model2 = new Model("G_M_M_MexBoss_01");
				if (model3.Request(3000) && model2.Request(3000))
				{
					for (int num2 = 0; num2 < 2 && num2 < SvWorkData.AmphibBoats[svStage].Length; num2++)
					{
						Vehicle vehicle = World.CreateVehicle(model3, SvWorkData.AmphibBoats[svStage][num2]);
						if (vehicle == null)
						{
							continue;
						}
						targets.Add(vehicle);
						for (int j = -1; j <= 0; j++)
						{
							Ped ped3 = vehicle.CreatePedOnSeat((VehicleSeat)j, model2);
							if (!(ped3 == null))
							{
								ped3.Weapons.Give(WeaponHash.MicroSMG, 500, equipNow: true, isAmmoLoaded: true);
								ped3.RelationshipGroup = Game.GenerateHash("HATES_PLAYER");
								ped3.Task.Combat(character);
								enemies.Add(ped3);
							}
						}
					}
					model3.MarkAsNoLongerNeeded();
					model2.MarkAsNoLongerNeeded();
				}
				if (goal != null && goal.Exists())
				{
					goal.Delete();
					goal = null;
				}
			}
			for (int num2 = svProps.Count - 1; num2 >= 0; num2--)
			{
				Prop prop = svProps[num2];
				if (prop == null || !prop.Exists() || Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ANY_VEHICLE, prop.Handle) || Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, prop.Handle, character.Handle, true) || prop.Health < prop.MaxHealth)
				{
					if (prop != null && prop.Exists())
					{
						if (prop.AttachedBlip != null)
						{
							prop.AttachedBlip.Delete();
						}
						World.AddExplosion(prop.Position, ExplosionType.Grenade, 0.2f, 0.3f, null, aubidble: true, invisible: true);
						prop.Delete();
					}
					svProps.RemoveAt(num2);
					svCount++;
				}
			}
			GTA.UI.Screen.ShowSubtitle(T("PLOUGH_HUD_D", "ПРИПАСОВ УНИЧТОЖЕНО") + ": " + svCount + "/" + svNeed + "  ·  " + text, 100);
			if (svCount >= svNeed)
			{
				EndMission(ok: true);
			}
			break;
		}
		case 7:
		{
			if (flag)
			{
				EndMission(ok: false);
				break;
			}
			for (int num2 = svPoints.Count - 1; num2 >= 0; num2--)
			{
				if (!(character.Position.DistanceTo(svPoints[num2]) > 280f))
				{
					Model model = new Model("limo2");
					Model model2 = new Model("S_M_Y_BlackOps_01");
					if (model.Request(3000) && model2.Request(3000))
					{
						Vehicle vehicle = World.CreateVehicle(model, svPoints[num2], rng.Next(360));
						if (vehicle != null)
						{
							vehicle.IsPersistent = true;
							targets.Add(vehicle);
							Blip blip = vehicle.AddBlip();
							if (blip != null)
							{
								blip.Color = BlipColor.Red;
								blip.Name = "Машина с турелью";
							}
							Ped ped = vehicle.CreatePedOnSeat(VehicleSeat.Driver, model2);
							Ped ped2 = vehicle.CreatePedOnSeat(VehicleSeat.ExtraSeat1, model2);
							Ped[] array = new Ped[2] { ped, ped2 };
							foreach (Ped ped3 in array)
							{
								if (!(ped3 == null))
								{
									ped3.RelationshipGroup = Game.GenerateHash("HATES_PLAYER");
									ped3.Task.Combat(character);
									enemies.Add(ped3);
								}
							}
						}
						model.MarkAsNoLongerNeeded();
						model2.MarkAsNoLongerNeeded();
					}
					svPoints.RemoveAt(num2);
					if (num2 < svBlips.Count)
					{
						if (svBlips[num2].Exists())
						{
							svBlips[num2].Delete();
						}
						svBlips.RemoveAt(num2);
					}
				}
			}
			for (int num2 = targets.Count - 1; num2 >= 0; num2--)
			{
				Vehicle vehicle = targets[num2];
				if (!(vehicle != null) || !vehicle.Exists() || vehicle.IsDead || !(vehicle.EngineHealth > 0f))
				{
					if (vehicle != null && vehicle.Exists())
					{
						if (vehicle.AttachedBlip != null)
						{
							vehicle.AttachedBlip.Delete();
						}
						vehicle.IsPersistent = false;
						vehicle.MarkAsNoLongerNeeded();
					}
					targets.RemoveAt(num2);
					svCount++;
					Notification.PostTicker(T("FULLY_TCKYDES", "Вы уничтожили машину с турелью."), isImportant: true);
				}
			}
			GTA.UI.Screen.ShowSubtitle(T("FULLY_HUD", "ОСТАЛОСЬ МАШИН") + ": " + (svNeed - svCount) + "  ·  " + text, 100);
			if (svCount >= svNeed)
			{
				EndMission(ok: true);
			}
			break;
		}
		}
	}

	private void EndMission(bool ok)
	{
		int num = mission;
		mission = -1;
		if (num >= 0)
		{
			missionNext[num] = Game.GameTime + SpecialVehicleCatalog.CooldownMin[num] * 60 * 1000;
		}
		if (goal != null && goal.Exists())
		{
			goal.Delete();
		}
		goal = null;
		SvClearBlips();
		foreach (Prop svProp in svProps)
		{
			if (svProp != null && svProp.Exists())
			{
				if (svProp.AttachedBlip != null)
				{
					svProp.AttachedBlip.Delete();
				}
				svProp.Delete();
			}
		}
		svProps.Clear();
		foreach (Vehicle target in targets)
		{
			if (target != null && target.Exists())
			{
				if (target.AttachedBlip != null)
				{
					target.AttachedBlip.Delete();
				}
				target.IsPersistent = false;
				target.MarkAsNoLongerNeeded();
			}
		}
		foreach (Ped enemy in enemies)
		{
			if (enemy != null && enemy.Exists())
			{
				if (enemy.AttachedBlip != null)
				{
					enemy.AttachedBlip.Delete();
				}
				enemy.MarkAsNoLongerNeeded();
			}
		}
		targets.Clear();
		enemies.Clear();
		if (svCargo != null && svCargo.Exists())
		{
			svCargo.Detach();
			svCargo.IsPersistent = false;
			svCargo.MarkAsNoLongerNeeded();
		}
		svCargo = null;
		if (ok && num >= 0)
		{
			long num2 = SpecialVehicleCatalog.PayFor(num, svCount);
			bool flag = !SpecialVehicleCatalog.Done(state, num);
			GssiLedger.Income("vehicle_wh", num2, "Работа спецтранспорта");
			state.Data["svw.done." + num] = "1";
			CargoCore.JobDone(state);
			try
			{
				save();
			}
			catch (Exception ex)
			{
				GssiLog.Write("svw done save: " + ex.Message);
			}
			Notification.PostTicker("~g~Special Vehicle Work выполнен~s~: $" + num2.ToString("N0") + (flag ? (". Открыта цена со скидкой на " + SpecialVehicleCatalog.Names[num] + ".") : ""), isImportant: true);
		}
		else
		{
			Notification.PostTicker("~r~Special Vehicle Work провален.~s~", isImportant: true);
		}
		GssiLog.Write("svw: mission " + num + " end ok=" + ok + " count " + svCount);
		svPoints.Clear();
		if (num >= 0 && !SpecialVehicleCatalog.Owned(state, num))
		{
			Cleanup();
		}
	}

	public void Cleanup()
	{
		HideStored();
		inBasement = false;
		if (mission >= 0)
		{
			EndMission(ok: false);
		}
		if (currentBlip != null && currentBlip.Exists())
		{
			currentBlip.Delete();
		}
		if (current != null && current.Exists())
		{
			if (Game.Player.Character.IsInVehicle(current))
			{
				current.IsPersistent = false;
				current.MarkAsNoLongerNeeded();
			}
			else
			{
				current.Delete();
			}
		}
		current = null;
		currentBlip = null;
	}
}
