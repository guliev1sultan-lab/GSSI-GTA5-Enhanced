using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class GunrunSteal
{
	private readonly McMissionKit kit = new McMissionKit();

	private readonly Random rng = new Random();

	private int variant;

	private int loc;

	private GunrunData.Place place;

	private Vector3 centre;

	private bool spawned;

	private bool carrying;

	private bool released;

	private bool hacked;

	private bool wanted4;

	private bool alerted;

	private bool helpShown;

	private Prop cargoProp;

	private Prop panel;

	private Prop gate;

	private Vehicle cargoCar;

	private Ped cargoDriver;

	private Blip areaBlip;

	private Blip cargoBlip;

	private Blip homeBlip;

	private Blip panelBlip;

	private readonly List<Ped> guards = new List<Ped>();

	private readonly List<Vehicle> placeCars = new List<Vehicle>();

	private readonly List<Vehicle> fleeing = new List<Vehicle>();

	private Vehicle caseCarrier;

	private int aggroCheck;

	private int hackAt;

	private bool cargoFleeing;

	internal static int Code(int variant, int loc)
	{
		return 100 + variant * 100 + loc;
	}

	internal static int VariantOf(int code)
	{
		return (code - 100) / 100;
	}

	internal static int LocOf(int code)
	{
		return (code - 100) % 100;
	}

	internal static List<int> AllCodes()
	{
		List<int> list = new List<int>();
		GunrunData.Place[] places = GunrunData.Places;
		foreach (GunrunData.Place place in places)
		{
			list.Add(Code(place.Variant, place.Loc));
		}
		for (int j = 0; j < GunrunDynamic.DuneloaderAt.Length; j++)
		{
			list.Add(Code(0, j));
		}
		for (int j = 0; j < GunrunDynamic.ConvoyBase.Length; j++)
		{
			list.Add(Code(2, j));
		}
		for (int j = 0; j < GunrunDynamic.FleeBase.Length; j++)
		{
			list.Add(Code(5, j));
		}
		list.Add(Code(12, 0));
		return list;
	}

	internal static string CargoModel(int v)
	{
		return v switch
		{
			0 => "dloader",
			1 => "gr_prop_gr_rsply_crate03a",
			2 => "ex_prop_adv_case_sm",
			3 => "riot",
			4 => "gr_prop_gr_rsply_crate01a",
			6 => "burrito",
			7 => "insurgent2",
			8 => "w_mg_minigun",
			9 => "w_ar_railgun",
			10 => "rhino",
			11 => "technical3",
			12 => "youga2",
			13 => "gr_prop_gr_rsply_crate02a",
			_ => "ex_prop_adv_case_sm_03",
		};
	}

	internal static bool VehicleCargo(int v)
	{
		return v == 0 || v == 3 || v == 6 || v == 7 || v == 10 || v == 11 || v == 12;
	}

	internal static int Units(int v)
	{
		return VehicleCargo(v) ? 40 : 20;
	}

	internal static string CallRoot(int v, int loc, int r)
	{
		bool flag = true;
		int num = 3;
		string text;
		switch (v)
		{
		case 0:
			text = "GNRC_DUNE1";
			flag = false;
			break;
		case 1:
			if (loc == 1)
			{
				text = "GNRC_ALTHOB";
				flag = false;
			}
			else
			{
				text = "GNRC_ALT";
			}
			break;
		case 2:
			text = "GNRC_RDTL";
			num = 2;
			break;
		case 3:
			text = "GNRC_RSDIV";
			break;
		case 4:
			text = loc switch
			{
				15 => "GNRC_RFLSL",
				14 => "GNRC_RFLML",
				_ => "GNRC_RFLRL",
			};
			flag = false;
			break;
		case 5:
			text = "GNRC_RSFS";
			num = 2;
			break;
		case 6:
			text = "GNRC_RIVAL";
			break;
		case 7:
			text = "GNRC_RSOAC";
			break;
		case 8:
			text = ((loc == 25) ? "GNRC_MINIF1" : "GNRC_MINIL1");
			flag = false;
			break;
		case 9:
			text = ((loc == 27) ? "GNRC_RSSRH" : "GNRC_RSSRM");
			flag = false;
			break;
		case 10:
			text = "GNRC_RSORH";
			break;
		case 11:
			text = "GNRC_LTECH1";
			flag = false;
			break;
		case 12:
			text = (((r & 4) == 0) ? "GNRC_SUGEN" : "GNRC_RSSVN");
			break;
		case 13:
			text = loc switch
			{
				37 => "GNRC_RSYSC",
				35 => "GNRC_RSYSY",
				_ => "GNRC_RSYSD",
			};
			flag = false;
			break;
		default:
			text = "GNRC_SUGEN";
			break;
		}
		return flag ? (text + ((r % num + num) % num + 1)) : text;
	}

	private static string L(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private static string Plain(string s)
	{
		return s.Replace("~HUD_COLOUR_YELLOW~", "~y~").Replace("~HUD_COLOUR_GREEN~", "~g~").Replace("~HUD_COLOUR_RED~", "~r~")
			.Replace("~HUD_COLOUR_BLUE~", "~b~")
			.Replace("~s~", "~w~");
	}

	private static void Help(string label, int ms)
	{
		Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, label);
		Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, "");
		Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, "");
		Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, true, ms);
	}

	internal bool Setup(int code, bool collected)
	{
		variant = VariantOf(code);
		loc = LocOf(code);
		this.place = null;
		GunrunData.Place[] places = GunrunData.Places;
		foreach (GunrunData.Place place in places)
		{
			if (place.Variant == variant && place.Loc == loc)
			{
				this.place = place;
			}
		}
		switch (variant)
		{
		case 0:
			if (loc >= GunrunDynamic.DuneloaderAt.Length)
			{
				return false;
			}
			centre = GunrunDynamic.DuneloaderAt[loc];
			break;
		case 2:
			if (loc >= GunrunDynamic.ConvoyBase.Length)
			{
				return false;
			}
			centre = GunrunDynamic.ConvoyBase[loc];
			break;
		case 5:
			if (loc >= GunrunDynamic.FleeBase.Length)
			{
				return false;
			}
			centre = GunrunDynamic.FleeBase[loc];
			break;
		case 12:
			centre = McMissionKit.Street(Game.Player.Character.Position + new Vector3(420f, 260f, 0f));
			break;
		default:
		{
			if (this.place == null)
			{
				return false;
			}
			Vector3 zero = Vector3.Zero;
			int num = 0;
			GunrunData.Ent[] peds = this.place.Peds;
			foreach (GunrunData.Ent ent in peds)
			{
				zero += ent.Pos;
				num++;
			}
			Vector3[] supplies = this.place.Supplies;
			foreach (Vector3 vector in supplies)
			{
				zero += vector;
				num++;
			}
			centre = ((num > 0) ? (zero / num) : ((this.place.Vehicles.Length > 0) ? this.place.Vehicles[0].Pos : Vector3.Zero));
			break;
		}
		}
		carrying = collected;
		if (!carrying)
		{
			areaBlip = BlipReg.Make(centre);
			areaBlip.Sprite = BlipSprite.SpecialCargo;
			areaBlip.Color = BlipColor.Green;
			areaBlip.ShowRoute = true;
			areaBlip.Name = L("GR_TITLEL", "Gunrunning");
		}
		GssiLog.Write("gunrun steal setup v " + variant + " loc " + loc + " collected " + collected);
		return true;
	}

	private Ped Guard(string model, Vector3 at, float h, string weapon, Vehicle car, int seat)
	{
		Model model2 = new Model(model);
		if (!model2.IsInCdImage || !model2.Request(3000))
		{
			return null;
		}
		Ped ped;
		if (car != null && car.Exists())
		{
			VehicleSeat seat2 = ((seat <= -3) ? VehicleSeat.Driver : ((VehicleSeat)seat));
			if (!car.IsSeatFree(seat2))
			{
				seat2 = VehicleSeat.Any;
			}
			ped = car.CreatePedOnSeat(seat2, model2);
		}
		else
		{
			ped = World.CreatePed(model2, at, h);
		}
		model2.MarkAsNoLongerNeeded();
		if (ped == null)
		{
			return null;
		}
		ped.IsPersistent = true;
		if (car == null)
		{
			ped.Heading = h;
		}
		ped.RelationshipGroup = kit.EnemyGroupPublic();
		Function.Call(Hash.SET_PED_DIES_WHEN_INJURED, ped.Handle, true);
		Function.Call(Hash.SET_PED_HIGHLY_PERCEPTIVE, ped.Handle, true);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped.Handle, 0, true);
		Function.Call(Hash.SET_PED_KEEP_TASK, ped.Handle, true);
		WeaponHash weaponHash = ((weapon != null) ? ((WeaponHash)Game.GenerateHash(weapon)) : WeaponHash.MicroSMG);
		if (car != null && weapon == null)
		{
			weaponHash = WeaponHash.MicroSMG;
		}
		ped.Weapons.Give(weaponHash, 9999, equipNow: true, isAmmoLoaded: true);
		ped.Accuracy = 25;
		ped.Armor = 50;
		if (car == null)
		{
			Function.Call(Hash.TASK_GUARD_CURRENT_POSITION, ped.Handle, 10f, 10f, true);
		}
		Blip blip = ped.AddBlip();
		blip.Color = BlipColor.Red;
		blip.Scale = 0.7f;
		guards.Add(ped);
		kit.Enemies.Add(ped);
		return ped;
	}

	private void Spawn()
	{
		spawned = true;
		Ped character = Game.Player.Character;
		switch (variant)
		{
		case 0:
			SpawnCargo(McMissionKit.Street(centre));
			return;
		case 2:
			SpawnConvoy();
			return;
		case 5:
			SpawnFlee();
			return;
		case 12:
			SpawnVan();
			return;
		}
		GunrunData.Ent[] props = place.Props;
		foreach (GunrunData.Ent ent in props)
		{
			Model model = new Model(ent.Model);
			if (!model.IsInCdImage || !model.Request(2000))
			{
				continue;
			}
			Prop prop = World.CreateProp(model, ent.Pos, dynamic: false, placeOnGround: false);
			model.MarkAsNoLongerNeeded();
			if (!(prop == null))
			{
				prop.PositionNoOffset = ent.Pos;
				prop.Rotation = ent.Rot;
				prop.IsPositionFrozen = true;
				prop.IsPersistent = true;
				kit.Props.Add(prop);
				if (ent.Model == "hei_prop_hei_securitypanel" && panel == null)
				{
					panel = prop;
				}
				if (ent.Model == "prop_sec_gate_01d" && gate == null)
				{
					gate = prop;
				}
			}
		}
		props = place.Vehicles;
		foreach (GunrunData.Ent ent in props)
		{
			Vehicle vehicle = kit.Car(ent.Model, ent.Pos, ent.H, persistent: false);
			if (vehicle != null)
			{
				vehicle.PositionNoOffset = ent.Pos;
				vehicle.Heading = ent.H;
			}
			placeCars.Add(vehicle);
			if (vehicle != null && (ent.Model == "cargobob" || ent.Model.StartsWith("cargobob")))
			{
				Function.Call(Hash.CREATE_PICK_UP_ROPE_FOR_CARGOBOB, vehicle.Handle, 0);
			}
		}
		bool flag = false;
		props = place.Peds;
		foreach (GunrunData.Ent ent in props)
		{
			if (ent.Veh == -2)
			{
				flag = true;
			}
		}
		if (variant != 6 && variant != 3 && (flag || variant != 9))
		{
			SpawnCargo(null);
		}
		props = place.Peds;
		foreach (GunrunData.Ent ent in props)
		{
			Vehicle vehicle = null;
			if (ent.Veh == -2)
			{
				vehicle = cargoCar;
			}
			else if (ent.Veh >= 0 && ent.Veh < placeCars.Count)
			{
				vehicle = placeCars[ent.Veh];
			}
			Ped ped = Guard(ent.Model, ent.Pos, ent.H, ent.Weapon, (ent.Veh != -1) ? vehicle : null, ent.Seat);
			if (ped != null && vehicle != null && vehicle == cargoCar && ped.SeatIndex == VehicleSeat.Driver)
			{
				cargoDriver = ped;
			}
		}
		if (variant == 9)
		{
			SpawnCargo(null);
		}
		if (cargoDriver != null && cargoCar != null)
		{
			Cruise(cargoDriver, cargoCar);
		}
		if (variant == 9 && panel != null)
		{
			panelBlip = panel.AddBlip();
			panelBlip.Color = BlipColor.Green;
			panelBlip.Scale = 0.8f;
			Screen.ShowSubtitle(Plain(L("GR_HACK_OBJ", "Взломайте ~g~панель охраны.")), 6000);
		}
		StartHelp();
	}

	private void StartHelp()
	{
		Ped character = Game.Player.Character;
		switch (variant)
		{
		case 4:
			character.Weapons.Give(WeaponHash.FlareGun, 20, equipNow: false, isAmmoLoaded: true);
			character.Weapons.Give(WeaponHash.Flashlight, 1, equipNow: false, isAmmoLoaded: true);
			Help("GR_FL_EXPLN1", 8000);
			break;
		case 6:
			Help("GR_RO_ELIM", 8000);
			break;
		case 8:
			Help("GR_NEARFLAT1", 8000);
			break;
		case 10:
			Help("GR_SR_CRGOBOB", 8000);
			break;
		case 13:
			Help("GR_YS_STEALTH", 8000);
			break;
		case 3:
			Screen.ShowSubtitle(Plain(L("GR_OBJ_GAIN", "Получите розыск 4 звезды.")), 8000);
			break;
		case 5:
		case 7:
		case 9:
		case 11:
		case 12:
			break;
		}
	}

	private static void Cruise(Ped driver, Vehicle car)
	{
		Function.Call(Hash.TASK_VEHICLE_MISSION, driver.Handle, car.Handle, 0, 1, 10f, 22713, -1f, -1f, false);
	}

	private static void Flee(Ped driver, Vehicle car, Ped from)
	{
		Function.Call(Hash.TASK_VEHICLE_MISSION_PED_TARGET, driver.Handle, car.Handle, from.Handle, 8, 30f, 786468, 1000f, 1000f, true);
	}

	private void SpawnCargo(Vector3? fixedAt)
	{
		Vector3 vector = fixedAt ?? ((place != null && place.Supplies.Length > 0) ? place.Supplies[rng.Next(place.Supplies.Length)] : ((place != null && place.Props.Length > 0) ? place.Props[0].Pos : centre));
		if (VehicleCargo(variant))
		{
			cargoCar = kit.Car(CargoModel(variant), vector, 0f, persistent: true);
			if (cargoCar == null)
			{
				return;
			}
			kit.Vehicles.Remove(cargoCar);
			cargoCar.IsPersistent = true;
			cargoBlip = cargoCar.AddBlip();
			cargoBlip.Sprite = BlipSprite.SpecialCargo;
			cargoBlip.Color = BlipColor.Green;
			cargoBlip.Name = L("GR_DELBUNK", "Сырьё");
		}
		else
		{
			DropCase(vector);
		}
		GssiLog.Write("gunrun steal cargo " + CargoModel(variant) + " at " + vector);
	}

	private void DropCase(Vector3 at)
	{
		Model model = new Model(CargoModel(variant));
		if (!model.IsInCdImage || !model.Request(3000))
		{
			model = new Model("gr_prop_gr_rsply_crate01a");
		}
		if (!model.Request(3000))
		{
			return;
		}
		OutputArgument outputArgument = new OutputArgument();
		if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, at.X, at.Y, at.Z + 50f, outputArgument, false, false))
		{
			float result = outputArgument.GetResult<float>();
			at.Z = result;
		}
		cargoProp = World.CreateProp(model, at + new Vector3(0f, 0f, 0.2f), dynamic: true, placeOnGround: true);
		model.MarkAsNoLongerNeeded();
		if (!(cargoProp == null))
		{
			cargoProp.IsPersistent = true;
			if (cargoBlip != null && cargoBlip.Exists())
			{
				cargoBlip.Delete();
			}
			cargoBlip = cargoProp.AddBlip();
			cargoBlip.Sprite = BlipSprite.SpecialCargo;
			cargoBlip.Color = BlipColor.Green;
			cargoBlip.Name = L("GR_DELBUNK", "Сырьё");
		}
	}

	private void SpawnConvoy()
	{
		Vector3 vector = McMissionKit.Street(centre);
		for (int i = 0; i < 5; i++)
		{
			Vector3 at = McMissionKit.Street(vector + new Vector3((float)i * 9f, (float)i * 3f, 0f));
			Vehicle vehicle = kit.Car((i < 3) ? "mule" : "daemon", at, 0f, persistent: true);
			if (!(vehicle == null))
			{
				Ped ped = Guard("g_m_y_lost_01", at, 0f, null, vehicle, -1);
				if (i < 3 && ped != null)
				{
					fleeing.Add(vehicle);
					Cruise(ped, vehicle);
				}
				else if (ped != null)
				{
					Function.Call(Hash.TASK_VEHICLE_ESCORT, ped.Handle, vehicle.Handle, (fleeing.Count > 0) ? fleeing[0].Handle : 0, -1, 10f, 22713, 6f, 0, 20f);
				}
			}
		}
		if (fleeing.Count > 0)
		{
			caseCarrier = fleeing[rng.Next(fleeing.Count)];
			cargoBlip = caseCarrier.AddBlip();
			cargoBlip.Sprite = BlipSprite.SpecialCargo;
			cargoBlip.Color = BlipColor.Green;
			cargoBlip.Name = L("GR_DELBUNK", "Сырьё");
		}
		Help("GR_BS_EXPLN", 1);
	}

	private void SpawnFlee()
	{
		Vector3[] array = new Vector3[4]
		{
			new Vector3(0f, 0f, 100f),
			new Vector3(0f, 0f, 60f),
			new Vector3(0f, 100f, 60f),
			new Vector3(0f, -100f, 60f)
		};
		Vector3[] array2 = GunrunDynamic.FleeTo[Math.Min(loc, GunrunDynamic.FleeTo.Length - 1)];
		for (int i = 0; i < 4; i++)
		{
			Vehicle vehicle = kit.Car("frogger", centre + array[i], 0f, persistent: true);
			if (vehicle == null)
			{
				continue;
			}
			Ped ped = null;
			for (int j = 0; j < 3; j++)
			{
				Ped ped2 = Guard("g_m_m_armgoon_01", vehicle.Position, 0f, null, vehicle, (j == 0) ? (-1) : (j - 1));
				if (j == 0)
				{
					ped = ped2;
				}
			}
			vehicle.IsEngineRunning = true;
			Function.Call(Hash.SET_HELI_BLADES_FULL_SPEED, vehicle.Handle);
			Vector3 vector = array2[i % array2.Length];
			if (ped != null)
			{
				Function.Call(Hash.TASK_HELI_MISSION, ped.Handle, vehicle.Handle, 0, 0, vector.X, vector.Y, vector.Z, 4, 30f, 10f, -1f, 80, 40, -1f, 0);
			}
			fleeing.Add(vehicle);
		}
		if (fleeing.Count > 0)
		{
			caseCarrier = fleeing[rng.Next(fleeing.Count)];
			cargoBlip = caseCarrier.AddBlip();
			cargoBlip.Sprite = BlipSprite.SpecialCargo;
			cargoBlip.Color = BlipColor.Green;
			cargoBlip.Name = L("GR_DELBUNK", "Сырьё");
		}
	}

	private void SpawnVan()
	{
		Vector3 vector = McMissionKit.Street(centre);
		SpawnCargo(vector);
		if (cargoCar == null)
		{
			return;
		}
		cargoDriver = Guard("g_m_y_lost_01", vector, 0f, null, cargoCar, -1);
		if (cargoDriver != null)
		{
			Cruise(cargoDriver, cargoCar);
		}
		for (int i = 0; i < 2; i++)
		{
			Vehicle vehicle = kit.Car("daemon", McMissionKit.Street(vector + new Vector3(-8f * (float)(i + 1), 0f, 0f)), 0f, persistent: true);
			if (!(vehicle == null))
			{
				Ped ped = Guard("g_m_y_lost_01", vehicle.Position, 0f, null, vehicle, -1);
				if (ped != null)
				{
					Function.Call(Hash.TASK_VEHICLE_ESCORT, ped.Handle, vehicle.Handle, cargoCar.Handle, -1, 10f, 22713, 6f, 0, 20f);
				}
			}
		}
	}

	internal int Tick(Ped me, Vector3 home, Action collected, out string why)
	{
		why = null;
		if (!carrying)
		{
			if (!spawned && me.Position.DistanceTo(centre) < ((variant == 5) ? 700f : 300f))
			{
				Spawn();
			}
			if (!spawned)
			{
				return 0;
			}
			if (areaBlip != null && areaBlip.Exists() && me.Position.DistanceTo(centre) < 120f)
			{
				areaBlip.Delete();
				areaBlip = null;
			}
			Alert(me);
			if (variant == 3 && !wanted4)
			{
				if (Game.Player.WantedLevel >= 4)
				{
					wanted4 = true;
					Screen.ShowSubtitle(Plain(L("GR_OBJ_DISTR", "Отвлекайте полицию.")), 5000);
					SpawnCargo(null);
				}
				return 0;
			}
			if (variant == 9 && !hacked)
			{
				if (panel != null && panel.Exists() && me.Position.DistanceTo(panel.Position) < 1.8f && !me.IsInVehicle())
				{
					if (hackAt == 0)
					{
						Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, "GR_SR_HACK");
						Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, false, -1);
						if (Game.IsControlJustPressed(Control.Context))
						{
							hackAt = Game.GameTime + 6000;
							me.Task.PlayAnimation("anim@heists@keypad@", "idle_a", 8f, 6000, AnimationFlags.Loop);
						}
					}
					else if (Game.GameTime >= hackAt)
					{
						OpenGate();
					}
					else
					{
						Screen.ShowSubtitle(Plain(L("GR_HACK_OBJ", "Взлом панели...")) + " " + (100 - (hackAt - Game.GameTime) * 100 / 6000) + "%", 300);
					}
				}
				else if (hackAt != 0 && Game.GameTime >= hackAt)
				{
					OpenGate();
				}
				else if (panel == null)
				{
					OpenGate();
				}
				return 0;
			}
			if (variant == 6 && !released)
			{
				bool flag = false;
				foreach (Ped guard in guards)
				{
					if (guard != null && guard.Exists() && !guard.IsDead)
					{
						flag = true;
					}
				}
				if (!flag)
				{
					released = true;
					Help("GR_RO_COLLECT", 7000);
					SpawnCargo(null);
				}
				return 0;
			}
			if (caseCarrier != null)
			{
				Ped ped = (caseCarrier.Exists() ? caseCarrier.Driver : null);
				if (!caseCarrier.Exists() || caseCarrier.IsDead || ped == null || ped.IsDead || me.IsInVehicle(caseCarrier))
				{
					Vector3 vector = (caseCarrier.Exists() ? caseCarrier.Position : me.Position);
					if (variant == 5 && caseCarrier.Exists() && caseCarrier.HeightAboveGround > 3f && !caseCarrier.IsDead)
					{
						return 0;
					}
					if (cargoBlip != null && cargoBlip.Exists())
					{
						cargoBlip.Delete();
					}
					caseCarrier = null;
					DropCase(vector + new Vector3(2f, 2f, 0f));
				}
				else if (variant == 5)
				{
					foreach (Vehicle item in fleeing)
					{
						if (item == caseCarrier && item.Position.DistanceTo(GunrunDynamic.FleeTo[Math.Min(loc, 2)][fleeing.IndexOf(item) % 4]) < 150f)
						{
							why = L("GR_LOSTGRBUY", "Сырьё потеряно");
							return -1;
						}
					}
				}
				return 0;
			}
			if (VehicleCargo(variant))
			{
				if (cargoCar == null)
				{
					return 0;
				}
				if (!cargoCar.Exists() || cargoCar.IsDead)
				{
					why = L("GR_DESTGRBUY", "Сырьё уничтожено");
					return -1;
				}
				if (me.IsInVehicle(cargoCar) || IsAirlifted())
				{
					Take(home);
					collected();
				}
			}
			else if (cargoProp != null && cargoProp.Exists() && !me.IsInVehicle() && me.Position.DistanceTo(cargoProp.Position) < 2.2f)
			{
				if (variant == 8)
				{
					me.Weapons.Give(WeaponHash.Minigun, 500, equipNow: true, isAmmoLoaded: true);
				}
				if (variant == 9)
				{
					me.Weapons.Give(WeaponHash.Railgun, 50, equipNow: true, isAmmoLoaded: true);
					Help("GR_SR_DIE", 7000);
				}
				cargoProp.Delete();
				cargoProp = null;
				Take(home);
				collected();
			}
			return 0;
		}
		if (variant == 3 && Game.Player.WantedLevel > 0)
		{
			Screen.ShowSubtitle(Plain(L("GR_LOSE_COPS", "Оторвитесь от полиции.")), 600);
			return 0;
		}
		if (VehicleCargo(variant))
		{
			if (cargoCar != null && (!cargoCar.Exists() || cargoCar.IsDead))
			{
				why = L("GR_DESTGRBUY", "Сырьё уничтожено");
				return -1;
			}
			if (cargoCar != null && cargoCar.Position.DistanceTo(home) < 14f && cargoCar.Speed < 2f)
			{
				if (me.IsInVehicle(cargoCar))
				{
					me.Task.LeaveVehicle(cargoCar, closeDoor: false);
				}
				return 1;
			}
			if (cargoCar == null && me.Position.DistanceTo(home) < 10f)
			{
				return 1;
			}
		}
		else if (me.Position.DistanceTo(home) < 10f)
		{
			return 1;
		}
		if (me.IsDead)
		{
			why = L("GR_LOSTGRBUY", "Сырьё потеряно");
			return -1;
		}
		Screen.ShowSubtitle(Plain(L("GR_DELBUNK", "Доставьте сырьё в бункер.")), 600);
		return 0;
	}

	private bool IsAirlifted()
	{
		if (variant != 10 || cargoCar == null)
		{
			return false;
		}
		foreach (Vehicle placeCar in placeCars)
		{
			if (placeCar != null && placeCar.Exists() && Function.Call<bool>(Hash.IS_VEHICLE_ATTACHED_TO_CARGOBOB, placeCar.Handle, cargoCar.Handle))
			{
				return true;
			}
		}
		return false;
	}

	private void OpenGate()
	{
		hacked = true;
		hackAt = 0;
		if (gate != null && gate.Exists())
		{
			gate.Delete();
			gate = null;
		}
		if (panelBlip != null && panelBlip.Exists())
		{
			panelBlip.Delete();
		}
		Game.Player.Character.Task.ClearAll();
		GssiLog.Write("gunrun steal: panel hacked");
	}

	private void Alert(Ped me)
	{
		if (Game.GameTime < aggroCheck)
		{
			return;
		}
		aggroCheck = Game.GameTime + 500;
		float num = ((variant == 13) ? 15f : 45f);
		foreach (Ped guard in guards)
		{
			if (guard == null || !guard.Exists() || guard.IsDead)
			{
				continue;
			}
			bool flag = guard.HasBeenDamagedBy(me) || (guard.IsInVehicle() && guard.CurrentVehicle.HasBeenDamagedBy(me));
			if (!flag && !(guard.Position.DistanceTo(me.Position) < num) && (!alerted || !(guard.Position.DistanceTo(me.Position) < 120f)))
			{
				continue;
			}
			if (flag)
			{
				alerted = true;
			}
			if (guard == cargoDriver && cargoCar != null && cargoCar.Exists())
			{
				if (!cargoFleeing)
				{
					cargoFleeing = true;
					Flee(guard, cargoCar, me);
				}
			}
			else if (fleeing.Contains(guard.CurrentVehicle) && guard.SeatIndex == VehicleSeat.Driver)
			{
				if (variant == 2 && !guard.IsInCombat)
				{
					Flee(guard, guard.CurrentVehicle, me);
				}
			}
			else if (!guard.IsInCombat)
			{
				guard.Task.Combat(me);
			}
		}
	}

	private void Take(Vector3 home)
	{
		carrying = true;
		if (cargoBlip != null && cargoBlip.Exists() && cargoCar == null)
		{
			cargoBlip.Delete();
		}
		if (areaBlip != null && areaBlip.Exists())
		{
			areaBlip.Delete();
		}
		RouteHome(home);
	}

	internal void RouteHome(Vector3 home)
	{
		if (homeBlip != null && homeBlip.Exists())
		{
			homeBlip.Delete();
		}
		homeBlip = BlipReg.Make(home);
		homeBlip.Sprite = BlipSprite.Bunker;
		homeBlip.Color = BlipColor.Yellow;
		homeBlip.ShowRoute = true;
		homeBlip.Name = L("BUNKER_TITLE", "Бункер");
	}

	internal void Cleanup()
	{
		Blip[] array = new Blip[4] { areaBlip, cargoBlip, homeBlip, panelBlip };
		foreach (Blip blip in array)
		{
			if (blip != null && blip.Exists())
			{
				blip.Delete();
			}
		}
		if (cargoProp != null && cargoProp.Exists())
		{
			cargoProp.Delete();
		}
		if (cargoCar != null && cargoCar.Exists())
		{
			cargoCar.IsPersistent = false;
			cargoCar.MarkAsNoLongerNeeded();
		}
		foreach (Ped guard in guards)
		{
			if (guard != null && guard.Exists())
			{
				if (guard.AttachedBlip != null)
				{
					guard.AttachedBlip.Delete();
				}
				guard.MarkAsNoLongerNeeded();
			}
		}
		guards.Clear();
		placeCars.Clear();
		fleeing.Clear();
		kit.Clear(deleteVehicles: true);
		spawned = (carrying = (released = (hacked = (wanted4 = (alerted = (cargoFleeing = false))))));
		cargoProp = null;
		cargoCar = null;
		cargoDriver = null;
		caseCarrier = null;
		panel = (gate = null);
		hackAt = 0;
		areaBlip = (cargoBlip = (homeBlip = (panelBlip = null)));
	}
}
