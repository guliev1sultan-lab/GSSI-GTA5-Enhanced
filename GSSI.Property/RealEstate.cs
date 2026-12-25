using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Jobs;
using GSSI.Ui;

namespace GSSI.Property;

public class RealEstate
{
	private enum Where
	{
		Outside,
		Apartment,
		Garage
	}

	private enum DoorKind
	{
		Apartment,
		GarageWalk,
		Drive
	}

	private const string FileName = "realestate.json";

	public const int DefaultPricePercent = 100;

	private RealEstateFile data = new RealEstateFile();

	private Where where;

	private PropertyDef here;

	private Vector3 aptSpawn;

	private Vector3 aptExit;

	private float aptHeading;

	private readonly List<(Vehicle car, StoredCar rec)> parked = new List<(Vehicle, StoredCar)>();

	private readonly Dictionary<int, (int propId, StoredCar rec)> outCars = new Dictionary<int, (int, StoredCar)>();

	private readonly List<Blip> blips = new List<Blip>();

	private string blipsFor;

	private float nextRestHint;

	private int fadeStage;

	private float fadeT;

	private Action fadeAction;

	private float nextRecover;

	private Vector3 target;

	private float targetHeading;

	private bool frozen;

	private Action fadeAfter;

	private Action fadeAfterLoad;

	public string Prompt { get; private set; }

	public string PromptKey { get; private set; } = "E";

	public string Hint { get; private set; }

	public bool Inside => where != Where.Outside;

	public int PricePercent
	{
		get
		{
			return data.PricePercent.GetValueOrDefault(100);
		}
		set
		{
			data.PricePercent = value;
			Save();
		}
	}

	public bool Enabled
	{
		get
		{
			return data.Enabled.GetValueOrDefault(true);
		}
		set
		{
			data.Enabled = value;
			Save();
			if (!value)
			{
				LeaveGarageCars();
				ClearBlips();
			}
			else
			{
				blipsFor = null;
			}
		}
	}

	public int OwnedCount => Mine().Count;

	public int TotalOwned => data.Owned.Values.Sum((List<OwnedProperty> l) => l.Count);

	public static RealEstate Current;

	public void Load()
	{
		Current = this;
		data = Storage.Load<RealEstateFile>("realestate.json") ?? new RealEstateFile();
		if (data.Owned == null)
		{
			data.Owned = new Dictionary<string, List<OwnedProperty>>();
		}
	}

	public void Save()
	{
		Storage.Save("realestate.json", data);
	}

	public int PriceOf(PropertyDef p)
	{
		return (int)Math.Round((double)(p.Price * PricePercent) / 100.0 / 1000.0) * 1000;
	}

	public static string Character()
	{
		string proxyCharacter = SkinChanger.ProxyCharacter;
		if (proxyCharacter != null)
		{
			return proxyCharacter;
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return "other";
		}
		return (uint)character.Model.Hash switch
		{
			225514697u => "michael",
			2602752943u => "franklin",
			2608926626u => "trevor",
			_ => "other",
		};
	}

	public List<OwnedProperty> Mine()
	{
		string key = Character();
		if (!data.Owned.TryGetValue(key, out var value))
		{
			value = (data.Owned[key] = new List<OwnedProperty>());
		}
		return value;
	}

	public bool Owns(int id)
	{
		return Mine().Any((OwnedProperty o) => o.Id == id);
	}

	public bool Buy(PropertyDef p, out string reason)
	{
		reason = null;
		if (Owns(p.Id))
		{
			reason = Loc.T("prop.already");
			return false;
		}
		int num = PriceOf(p);
		if (Wallet.Money < num)
		{
			reason = Loc.T("prop.nomoney");
			return false;
		}
		Wallet.Money -= num;
		Mine().Add(new OwnedProperty
		{
			Id = p.Id
		});
		Save();
		blipsFor = null;
		Stats.Max("props.owned", TotalOwned);
		Stats.Add("props.spent", num);
		Toast.Show("Dynasty 8", p.Name, new Col(30, 140, 70), Loc.T("prop.bought"));
		return true;
	}

	public int SellValueOf(PropertyDef p)
	{
		return (int)((long)PriceOf(p) * 70L / 100L);
	}

	public string Sell(PropertyDef p)
	{
		if (p == null || !Owns(p.Id)) return "Это место уже не ваше";
		if (Inside || fadeStage != 0) return "Сначала выйдите из квартиры или гаража на улицу";
		OwnedProperty o = Mine().FirstOrDefault((OwnedProperty x) => x.Id == p.Id);
		if (o == null) return "Это место уже не ваше";
		int price = SellValueOf(p);
		if ((long)Wallet.Money + price > int.MaxValue) return "Ваш баланс не может принять всю сумму продажи";
		var lot = new List<string[]>();
		int lostOut = 0;
		foreach (StoredCar c in o.Cars)
		{
			if (c == null || c.Car == null) continue;
			if (IsOut(c, null)) { lostOut++; continue; }
			string snap = null;
			try { snap = GssiLife.SaleKit.SnapOf(c.Car); } catch { }
			if (snap == null) return "Не получилось записать машину из гаража — продажа отменена, ничего не потеряно";
			lot.Add(new[] { snap, string.IsNullOrEmpty(c.Car.Name) ? "Машина из гаража" : c.Car.Name });
		}
		if (lot.Count > 0)
		{
			int free = GssiLife.ImpoundScript.LotFree;
			if (free < 0) return "Штрафплощадка ещё загружается — попробуйте через пару секунд";
			if (free < lot.Count) return "В гараже машин: " + lot.Count + ", а на штрафплощадке места " + free + ". Сначала заберите машины из гаража";
			if (!GssiLife.ImpoundScript.Deposit(lot)) return "Не вышло перевезти машины на штрафплощадку — продажа отменена";
		}
		Mine().Remove(o);
		Wallet.Money += price;
		Save();
		blipsFor = null;
		ClearBlips();
		Log.Write("Property: sold " + p.Label + " for " + price + ", cars to impound " + lot.Count);
		GssiLife.GssiLog.Write("map sell: Dynasty 8 «" + p.Label + "» продано за " + price + ", машин на штрафплощадку " + lot.Count + (lostOut > 0 ? ", на улице осталось " + lostOut : ""));
		try { Toast.Show("Dynasty 8", "Продано: " + p.Name, new Col(30, 140, 70)); } catch { }
		return p.Name + " продано за $" + price.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + (lot.Count > 0 ? ". Машин на штрафплощадке (Дэвис): " + lot.Count : "");
	}

	public void Reset()
	{
		LeaveGarageCars();
		ClearBlips();
		ReleasePins();
		data = new RealEstateFile();
		Storage.Delete("realestate.json");
		where = Where.Outside;
		here = null;
		outCars.Clear();
	}

	public void Shutdown()
	{
		LeaveGarageCars();
		ClearBlips();
		if (fadeStage != 0)
		{
			Function.Call(Hash.DO_SCREEN_FADE_IN, 0);
		}
		Save();
	}

	public void Tick()
	{
		string prompt = (Hint = null);
		Prompt = prompt;
		PromptKey = "E";
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists() || TickFade())
		{
			return;
		}
		if (!Enabled)
		{
			if (blips.Count > 0)
			{
				ClearBlips();
			}
			return;
		}
		if (blipsFor != Character())
		{
			MakeBlips();
		}
		if (character.IsDead)
		{
			where = Where.Outside;
			here = null;
			return;
		}
		switch (where)
		{
		case Where.Outside:
			TickOutside(character);
			break;
		case Where.Apartment:
			TickApartment(character);
			break;
		case Where.Garage:
			TickGarage(character);
			break;
		}
	}

	public bool KeyDown(Keys key)
	{
		if (fadeStage != 0 || !Enabled)
		{
			return false;
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists() || character.IsDead)
		{
			return false;
		}
		switch (where)
		{
		case Where.Outside:
		{
			if (key != Keys.E && key != Keys.H)
			{
				return false;
			}
			DoorKind kind;
			PropertyDef propertyDef = DoorNear(character, out kind);
			if (propertyDef == null)
			{
				return false;
			}
			bool flag = key == Keys.H && kind == DoorKind.Apartment && propertyDef.GarageSize > 0;
			if (key == Keys.H && !flag)
			{
				return false;
			}
			if (Game.Player.WantedLevel > 0)
			{
				Toast.Show(propertyDef.Name, Loc.T("prop.wanted"), Theme.Accent);
				return true;
			}
			if (kind == DoorKind.Drive)
			{
				ParkAndEnter(character, propertyDef);
			}
			else if (kind == DoorKind.GarageWalk || flag)
			{
				EnterGarage(propertyDef, null);
			}
			else
			{
				EnterApartment(propertyDef);
			}
			return true;
		}
		case Where.Apartment:
		{
			bool flag2 = Near(character.Position, aptExit, 2.6f);
			if (key == Keys.E && flag2)
			{
				LeaveToStreet(here.Door);
				return true;
			}
			if (key == Keys.H && flag2 && here.GarageSize > 0)
			{
				EnterGarage(here, null);
				return true;
			}
			if (key == Keys.H && !flag2)
			{
				Rest(character);
				return true;
			}
			return false;
		}
		case Where.Garage:
		{
			GarageDef garageDef = Catalog.Garage(here.GarageSize);
			if (character.IsInVehicle())
			{
				return false;
			}
			if (!Near(character.Position, garageDef.WalkExit, 1.6f))
			{
				return false;
			}
			switch (key)
			{
			case Keys.E:
				LeaveGarageCars();
				LeaveToStreet(here.Door);
				return true;
			case Keys.H:
				if (!here.GarageOnly)
				{
					LeaveGarageCars();
					EnterApartment(here);
					return true;
				}
				break;
			}
			return false;
		}
		default:
			return false;
		}
	}

	private void Recover(Ped player)
	{
		if (GSSI.Ui.Ui.Time < nextRecover)
		{
			return;
		}
		nextRecover = GSSI.Ui.Ui.Time + 1f;
		Vector3 position = player.Position;

		int playerInterior = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, player);
		if (playerInterior == 0)
		{
			return;
		}

		foreach (OwnedProperty item in Mine().Concat(data.Owned.Values.SelectMany(x => x)).ToList())
		{
			PropertyDef propertyDef = Catalog.Get(item.Id);
			if (propertyDef != null)
			{
				if (!propertyDef.GarageOnly && Catalog.ApartmentPoints(propertyDef, out var spawn, out var heading, out var exit) && spawn.DistanceTo(position) < 25f && InteriorAt(spawn) == playerInterior)
				{
					here = propertyDef;
					where = Where.Apartment;
					aptSpawn = spawn;
					aptHeading = heading;
					aptExit = exit;
					Log.Write("Property: found the player inside " + propertyDef.Label + ".");
					break;
				}
				if (propertyDef.GarageSize > 0 && Catalog.Garage(propertyDef.GarageSize).Spawn.DistanceTo(position) < 30f && InteriorAt(Catalog.Garage(propertyDef.GarageSize).Spawn) == playerInterior)
				{
					here = propertyDef;
					where = Where.Garage;
					SpawnParked(propertyDef, Catalog.Garage(propertyDef.GarageSize));
					Log.Write("Property: found the player inside the garage of " + propertyDef.Label + ".");
					break;
				}
			}
		}
	}

	private void TickOutside(Ped player)
	{
		if (!reported)
		{
			ReportInteriors();
		}
		IplsNearOwned(player.Position);
		Recover(player);
		if (where != 0)
		{
			return;
		}
		Vector3 position = player.Position;
		foreach (OwnedProperty item in Mine())
		{
			PropertyDef propertyDef = Catalog.Get(item.Id);
			if (propertyDef != null && !(propertyDef.Door.DistanceTo(position) > 80f))
			{
				Marker(propertyDef.Door, 1f, 30, 140, 70, Loc.T(propertyDef.GarageOnly ? "prop.m.garage" : "prop.m.apartment"));
				if (propertyDef.GarageSize > 0 && !SameDoor(propertyDef))
				{
					Marker(propertyDef.CarDoor, 3f, 30, 140, 70, Loc.T("prop.m.garage"));
				}
			}
		}
		DoorKind kind;
		PropertyDef door = DoorNear(player, out kind);
		if (door == null)
		{
			return;
		}
		switch (kind)
		{
		case DoorKind.Drive:
		{
			OwnedProperty ownedProperty = Mine().First((OwnedProperty x) => x.Id == door.Id);
			int num = door.GarageSize - ownedProperty.Cars.Count((StoredCar c) => !IsOut(c, player.CurrentVehicle));
			Prompt = ((num > 0 || OutCarOf(player.CurrentVehicle, door.Id) != null) ? (Loc.T("prop.park") + ": " + door.Name) : Loc.T("prop.full"));
			break;
		}
		case DoorKind.GarageWalk:
			Prompt = Loc.T("prop.entergarage") + ": " + door.Name;
			break;
		default:
			Prompt = Loc.T("prop.enter") + ": " + door.Name;
			if (!door.GarageOnly && door.GarageSize > 0)
			{
				Hint = "H - " + Loc.T("prop.togarage");
			}
			break;
		}
	}

	private static bool SameDoor(PropertyDef p)
	{
		return p.CarDoor.DistanceTo(p.Door) <= 2f;
	}

	private PropertyDef DoorNear(Ped player, out DoorKind kind)
	{
		kind = DoorKind.Apartment;
		Vector3 position = player.Position;
		Vehicle currentVehicle = player.CurrentVehicle;
		bool flag = currentVehicle != null && currentVehicle.Exists() && player.SeatIndex == VehicleSeat.Driver;
		foreach (OwnedProperty item in Mine())
		{
			PropertyDef propertyDef = Catalog.Get(item.Id);
			if (propertyDef == null)
			{
				continue;
			}
			if (flag)
			{
				if (propertyDef.GarageSize > 0 && propertyDef.CarDoor.DistanceTo(position) < 5f && (currentVehicle.Model.IsCar || currentVehicle.Model.IsBike))
				{
					kind = DoorKind.Drive;
					return propertyDef;
				}
			}
			else if (!player.IsInVehicle())
			{
				if (Near(position, propertyDef.Door, 1.6f))
				{
					kind = (propertyDef.GarageOnly ? DoorKind.GarageWalk : DoorKind.Apartment);
					return propertyDef;
				}
				if (propertyDef.GarageSize > 0 && !SameDoor(propertyDef) && Near(position, propertyDef.CarDoor, 2.5f))
				{
					kind = DoorKind.GarageWalk;
					return propertyDef;
				}
			}
		}
		return null;
	}

	private static void Marker(Vector3 at, float size, int r, int g, int b, string label = null)
	{
		if (Gfx.HudHidden)
		{
			return;
		}
		float num = at.Z;
		OutputArgument outputArgument = new OutputArgument();
		if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, at.X, at.Y, at.Z + 1.5f, outputArgument, false, false))
		{
			float result = outputArgument.GetResult<float>();
			if (Math.Abs(result - at.Z) < 3f)
			{
				num = result;
			}
		}
		Function.Call(Hash.DRAW_MARKER, 1, at.X, at.Y, num + 0.02f, 0f, 0f, 0f, 0f, 0f, 0f, size, size, 0.8f, r, g, b, 140, false, false, 2, false, 0, 0, false);
		if (label != null)
		{
			Label3D(new Vector3(at.X, at.Y, num + 1.6f), label);
		}
	}

	private static void Label3D(Vector3 at, string text)
	{
		float num = GameplayCamera.Position.DistanceTo(at);
		if (!(num > 30f) && !Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE))
		{
			OutputArgument outputArgument = new OutputArgument();
			OutputArgument outputArgument2 = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_SCREEN_COORD_FROM_WORLD_COORD, at.X, at.Y, at.Z, outputArgument, outputArgument2))
			{
				float scale = Math.Max(0.28f, 0.5f - num * 0.008f);
				Gfx.Text(text, outputArgument.GetResult<float>() * Gfx.VW, outputArgument2.GetResult<float>() * 1080f, scale, Theme.Text, Align.Center, 0, shadow: true);
			}
		}
	}

	private void EnterApartment(PropertyDef p)
	{
		if (!Catalog.ApartmentPoints(p, out var spawn, out var heading, out var exit))
		{
			Toast.Show(p.Name, Loc.T("prop.nointerior"), Theme.Accent);
			return;
		}
		Fade(delegate
		{

			if (!PrepareInterior(p, spawn))
			{
				Ped me = Game.Player.Character;
				target = me.Position;
				frozen = false;
				fadeAfter = delegate
				{
					Toast.Show(p.Name, Loc.T("prop.notloaded"), Theme.Accent);
				};
				return;
			}
			Teleport(spawn, heading);
			here = p;
			where = Where.Apartment;
			aptSpawn = spawn;
			aptHeading = heading;
			aptExit = exit;
			Ped character = Game.Player.Character;
			character.Health = character.MaxHealth;
			Log.Write($"Property: entered {p.Label} (type {p.Type}) at {spawn}, door {exit}, interior {InteriorAt(spawn)}");
		}, delegate
		{
			if (where == Where.Apartment && InteriorAt(aptSpawn) == 0)
			{
				Log.Write($"Property: no interior at {aptSpawn} for {here.Label}, back outside.");
				Toast.Show(here.Name, Loc.T("prop.nointerior"), Theme.Accent);
				LeaveToStreet(here.Door);
			}
		});
	}

	private static string[] IplsOf(PropertyDef p)
	{
		switch (p.Type)
		{
		case 73: return new[] { "apa_stilt_ch2_05e_ext1" };
		case 74: return new[] { "apa_stilt_ch2_04_ext1" };
		case 75: return new[] { "apa_stilt_ch2_09b_ext3" };
		case 76: return new[] { "apa_stilt_ch2_09c_ext2" };
		case 77: return new[] { "apa_stilt_ch2_05c_ext1" };
		case 78: return new[] { "apa_stilt_ch2_09c_ext3" };
		case 79: return new[] { "apa_stilt_ch2_09c_ext1", "apa_stilt_ch2_09c_int" };
		case 80: return new[] { "apa_stilt_ch2_09b_ext2" };
		case 81: return new[] { "apa_stilt_ch2_12b_ext1" };
		case 82: return new[] { "apa_stilt_ch2_04_ext2" };
		case 83:
		case 84:
		case 85: return new[] { "apa_v_mp_h_01_a", "apa_v_mp_h_01_b", "apa_v_mp_h_01_c" };
		default: return null;
		}
	}

	private static void RequestIpls(PropertyDef p)
	{
		string[] array = IplsOf(p);
		if (array == null)
		{
			return;
		}
		foreach (string text in array)
		{
			if (!Function.Call<bool>(Hash.IS_IPL_ACTIVE, text))
			{
				Function.Call(Hash.REQUEST_IPL, text);
			}
		}
	}

	private readonly HashSet<int> pinnedIds = new HashSet<int>();

	private bool PrepareInterior(PropertyDef p, Vector3 spawn)
	{
		RequestIpls(p);
		Ped me = Game.Player.Character;
		bool focused = false;
		int id = 0;
		int until = Game.GameTime + 8000;
		try
		{
			if (me.Position.DistanceTo(spawn) > 100f)
			{
				Function.Call(Hash.SET_FOCUS_POS_AND_VEL, spawn.X, spawn.Y, spawn.Z, 0f, 0f, 0f);
				focused = true;
			}
			while (Game.GameTime < until)
			{
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, spawn.X, spawn.Y, spawn.Z);
				id = InteriorAt(spawn);
				if (id != 0)
				{
					break;
				}
				RequestIpls(p);
				Script.Wait(50);
			}
		}
		finally
		{
			if (focused)
			{
				Function.Call(Hash.CLEAR_FOCUS);
			}
		}
		if (id == 0)
		{
			Log.Write($"Property: {p.Label} (type {p.Type}): no interior at {spawn} after IPL request, not entering.");
			return false;
		}
		if (Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, id))
		{
			Log.Write($"Property: interior {id} ({p.Label}) was disabled, switching on.");
		}
		GssiLife.BusinessKit.EnableOnce(id, spawn);
		pinnedIds.Add(id);
		if (!GssiLife.BusinessKit.ReadyAt(spawn, 8000))
		{
			Log.Write($"Property: interior {id} ({p.Label}) not ready, not entering.");
			ReleasePins();
			return false;
		}
		return true;
	}

	private void ReleasePins()
	{
		foreach (int id in pinnedIds)
		{
			GssiLife.BusinessKit.Unpin(id);
		}
		pinnedIds.Clear();
	}

	private float nextIplNear;

	private void IplsNearOwned(Vector3 position)
	{
		if (GSSI.Ui.Ui.Time < nextIplNear)
		{
			return;
		}
		nextIplNear = GSSI.Ui.Ui.Time + 5f;
		foreach (OwnedProperty item in Mine())
		{
			PropertyDef propertyDef = Catalog.Get(item.Id);
			if (propertyDef == null || IplsOf(propertyDef) == null)
			{
				continue;
			}
			InteriorDef interiorDef = Catalog.Interior(propertyDef.Type);
			if (propertyDef.Door.DistanceTo(position) < 300f || (interiorDef != null && interiorDef.Origin.DistanceTo(position) < 300f))
			{
				RequestIpls(propertyDef);
			}
		}
	}

	private bool reported;

	private void ReportInteriors()
	{
		reported = true;
		int ok = 0;
		List<string> missing = new List<string>();
		foreach (PropertyDef p in Catalog.All)
		{
			bool good;
			try
			{
				if (p.GarageOnly)
				{
					good = p.GarageSize > 0 && Catalog.Garage(p.GarageSize) != null;
				}
				else
				{
					InteriorDef def = Catalog.Interior(p.Type);
					good = def != null && Catalog.ApartmentPoints(p, out var sp, out var _, out var _) && sp.DistanceTo(def.Origin) < 80f;
				}
			}
			catch (Exception ex)
			{
				good = false;
				Log.Write("Property: check of " + p.Label + " failed: " + ex.Message);
			}
			if (good)
			{
				ok++;
			}
			else
			{
				missing.Add(p.Label + "(type " + p.Type + ")");
			}
		}
		Log.Write($"property interiors: {ok} ok, {missing.Count} missing ({string.Join(", ", missing)})");
	}

	private void TickApartment(Ped player)
	{
		Marker(aptExit, 1f, 30, 140, 70, Loc.T("prop.m.exit"));
		if (Near(player.Position, aptExit, 2.6f))
		{
			Prompt = Loc.T("prop.tostreet");
			if (here.GarageSize > 0)
			{
				Hint = "H - " + Loc.T("prop.togarage");
			}
		}
		else if (GSSI.Ui.Ui.Time < nextRestHint || player.Position.DistanceTo(aptSpawn) < 6f)
		{
			Hint = "H - " + Loc.T("prop.rest");
		}
		if (player.Position.DistanceTo(aptSpawn) > 60f)
		{
			where = Where.Outside;
			here = null;
			ReleasePins();
		}
	}

	private void Rest(Ped player)
	{
		Fade(delegate
		{
			GssiLife.PropActions.SleepCore(player);
			Stats.Add("props.rests", 1L);
		}, delegate
		{
			Toast.Show(here.Name, Loc.T("prop.rested"), new Col(30, 140, 70));
		});
		nextRestHint = GSSI.Ui.Ui.Time + 5f;
	}

	private void ParkAndEnter(Ped player, PropertyDef p)
	{
		Vehicle veh = player.CurrentVehicle;
		OwnedProperty ownedProperty = Mine().First((OwnedProperty x) => x.Id == p.Id);
		StoredCar storedCar = OutCarOf(veh, p.Id);
		StoredCar rec = storedCar;
		if (rec == null)
		{
			HashSet<int> hashSet = new HashSet<int>(from c in ownedProperty.Cars
				where !IsOut(c, veh)
				select c.Slot);
			int slot = -1;
			int s;
			for (s = 0; s < p.GarageSize; s++)
			{
				if (slot >= 0)
				{
					break;
				}
				if (!hashSet.Contains(s) && ownedProperty.Cars.All((StoredCar c) => c.Slot != s))
				{
					slot = s;
				}
			}
			for (int i = 0; i < p.GarageSize; i++)
			{
				if (slot >= 0)
				{
					break;
				}
				if (!hashSet.Contains(i))
				{
					slot = i;
				}
			}
			if (slot < 0)
			{
				Toast.Show(p.Name, Loc.T("prop.full"), Theme.Accent);
				return;
			}
			ownedProperty.Cars.RemoveAll((StoredCar c) => c.Slot == slot);
			rec = new StoredCar
			{
				Slot = slot
			};
			ownedProperty.Cars.Add(rec);
		}
		rec.Car = VehicleData.From(veh);
		rec.Out = false;
		outCars.Remove(veh.Handle);
		Save();
		Stats.Add("props.stored", 1L);
		if (ownedProperty.Cars.Count >= 10)
		{
			Stats.Max("props.fullgarage", 1L);
		}
		Fade(delegate
		{
			player.Task.WarpOutOfVehicle(veh);
			veh.Delete();
			EnterGarageNow(p, rec.Slot);
		});
	}

	private StoredCar OutCarOf(Vehicle v, int propId)
	{
		if (!(v != null) || !outCars.TryGetValue(v.Handle, out (int, StoredCar) value) || value.Item1 != propId)
		{
			return null;
		}
		return value.Item2;
	}

	private bool IsOut(StoredCar c, Vehicle except)
	{
		if (!c.Out)
		{
			return false;
		}
		foreach (KeyValuePair<int, (int, StoredCar)> outCar in outCars)
		{
			if (outCar.Value.Item2 == c && (except == null || outCar.Key != except.Handle) && Function.Call<bool>(Hash.DOES_ENTITY_EXIST, outCar.Key))
			{
				return true;
			}
		}
		return false;
	}

	private void EnterGarage(PropertyDef p, int? standAt)
	{
		Fade(delegate
		{
			EnterGarageNow(p, standAt);
		});
	}

	private void EnterGarageNow(PropertyDef p, int? nextToSlot)
	{
		GarageDef g = Catalog.Garage(p.GarageSize);
		here = p;
		where = Where.Garage;
		Teleport(g.Spawn, g.SpawnHeading);
		fadeAfterLoad = delegate
		{
			SpawnParked(p, g);
			Log.Write($"Property: garage of {p.Label} ({p.GarageSize} bays), {parked.Count} cars, interior {InteriorAt(g.Spawn)}.");
		};
	}

	private void SpawnParked(PropertyDef p, GarageDef g)
	{
		LeaveGarageCars();
		OwnedProperty ownedProperty = Mine().FirstOrDefault((OwnedProperty x) => x.Id == p.Id);
		if (ownedProperty == null)
		{
			return;
		}
		foreach (StoredCar car in ownedProperty.Cars)
		{
			if (car.Car != null && car.Slot >= 0 && car.Slot < g.Slots.Length && !IsOut(car, null))
			{
				SlotDef slotDef = g.Slots[car.Slot];
				Vehicle vehicle = car.Car.Spawn(slotDef.Pos, slotDef.Heading);
				if (!(vehicle == null))
				{
					Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, vehicle, 5f);
					vehicle.IsPersistent = true;
					car.Out = false;
					parked.Add((vehicle, car));
				}
			}
		}
	}

	private void TickGarage(Ped player)
	{
		GarageDef garageDef = Catalog.Garage(here.GarageSize);
		Vehicle veh = player.CurrentVehicle;
		if (veh == null || !veh.Exists())
		{
			Marker(garageDef.WalkExit, 1f, 30, 140, 70, Loc.T("prop.m.exit"));
			if (Near(player.Position, garageDef.WalkExit, 1.6f))
			{
				Prompt = Loc.T("prop.tostreet");
				if (!here.GarageOnly)
				{
					Hint = "H - " + Loc.T("prop.toapartment");
				}
			}
			else
			{
				Hint = Loc.T("prop.drivehint");
			}
		}
		else if (player.SeatIndex == VehicleSeat.Driver && parked.Any(((Vehicle car, StoredCar rec) x) => x.car == veh))
		{
			DriveOut(player, veh);
		}
		if (player.Position.DistanceTo(garageDef.Spawn) > 80f)
		{
			LeaveGarageCars();
			where = Where.Outside;
			here = null;
			ReleasePins();
		}
	}

	private void DriveOut(Ped player, Vehicle veh)
	{
		PropertyDef p = here;
		StoredCar rec = parked.FirstOrDefault(((Vehicle car, StoredCar rec) x) => x.car == veh).rec;
		Fade(delegate
		{
			foreach (var item2 in parked)
			{
				Vehicle item = item2.car;
				if (item != veh && item.Exists())
				{
					item.Delete();
				}
			}
			parked.Clear();
			Vector3 vector = p.CarDoor;
			float heading = veh.Heading;
			OutputArgument outputArgument = new OutputArgument();
			OutputArgument outputArgument2 = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, vector.X, vector.Y, vector.Z, outputArgument, outputArgument2, 1, 3f, 0f))
			{
				Vector3 result = outputArgument.GetResult<Vector3>();
				if (result.DistanceTo(vector) < 25f)
				{
					vector = result;
					heading = outputArgument2.GetResult<float>();
				}
			}
			veh.Position = vector + new Vector3(0f, 0f, 0.5f);
			veh.Heading = heading;
			Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, veh, 5f);
			veh.IsPersistent = false;
			if (rec != null)
			{
				rec.Out = true;
				outCars[veh.Handle] = (p.Id, rec);
				Save();
			}
			LoadAround(vector);
			where = Where.Outside;
			here = null;
			ReleasePins();
		});
	}

	private void LeaveGarageCars()
	{
		Ped character = Game.Player.Character;
		foreach (var item2 in parked)
		{
			Vehicle item = item2.car;
			if (item.Exists() && (!(character != null) || !(character.CurrentVehicle == item)))
			{
				item.Delete();
			}
		}
		parked.Clear();
	}

	private void LeaveToStreet(Vector3 door)
	{
		Fade(delegate
		{
			Teleport(door, Game.Player.Character.Heading + 180f);
			where = Where.Outside;
			here = null;
			ReleasePins();
		});
	}

	private void Teleport(Vector3 pos, float heading)
	{
		Ped character = Game.Player.Character;
		target = pos;
		targetHeading = heading;
		Entity entity = (character.IsInVehicle() ? ((Entity)character.CurrentVehicle) : ((Entity)character));
		Function.Call(Hash.SET_ENTITY_COORDS, entity, pos.X, pos.Y, pos.Z, false, false, false, true);
		entity.Heading = heading;
		Function.Call(Hash.FREEZE_ENTITY_POSITION, entity, true);
		frozen = true;
		EnableInterior(pos);
		LoadAround(pos);
	}

	private void EnableInterior(Vector3 pos)
	{
		int num = InteriorAt(pos);
		if (num != 0)
		{
			if (Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, num))
			{
				Function.Call(Hash.DISABLE_INTERIOR, num, false);
				Log.Write($"Property: interior {num} at {pos} was disabled, switched on.");
			}
			Function.Call(Hash.CAP_INTERIOR, num, false);
			pinnedIds.Add(num);
			GssiLife.BusinessKit.Pin(num, pos, "real estate");
		}
	}

	private bool Arrived()
	{
		Ped character = Game.Player.Character;
		int num = InteriorAt(target);
		if (num != 0 && !Function.Call<bool>(Hash.IS_INTERIOR_READY, num))
		{
			return false;
		}
		if (!Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, character))
		{
			return false;
		}
		if (Function.Call<bool>(Hash.IS_NEW_LOAD_SCENE_ACTIVE))
		{
			return Function.Call<bool>(Hash.IS_NEW_LOAD_SCENE_LOADED);
		}
		return true;
	}

	private void Unfreeze()
	{
		if (frozen)
		{
			frozen = false;
			Ped character = Game.Player.Character;
			Entity entity = (character.IsInVehicle() ? ((Entity)character.CurrentVehicle) : ((Entity)character));
			Function.Call(Hash.SET_ENTITY_COORDS, entity, target.X, target.Y, target.Z, false, false, false, true);
			entity.Heading = targetHeading;
			Function.Call(Hash.FREEZE_ENTITY_POSITION, entity, false);
			if (entity is Vehicle vehicle)
			{
				Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, vehicle, 5f);
			}
		}
	}

	private static void LoadAround(Vector3 pos)
	{
		Function.Call(Hash.REQUEST_COLLISION_AT_COORD, pos.X, pos.Y, pos.Z);
		Function.Call(Hash.NEW_LOAD_SCENE_START_SPHERE, pos.X, pos.Y, pos.Z, 40f, 0);
	}

	private static bool Near(Vector3 a, Vector3 b, float r)
	{
		if (new Vector2(a.X - b.X, a.Y - b.Y).Length() < r)
		{
			return Math.Abs(a.Z - b.Z) < 2.5f;
		}
		return false;
	}

	private static int InteriorAt(Vector3 pos)
	{
		return Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, pos.X, pos.Y, pos.Z);
	}

	private void Fade(Action move, Action after = null)
	{
		if (fadeStage == 0)
		{
			fadeAction = move;
			fadeAfter = after;
			fadeStage = 1;
			fadeT = GSSI.Ui.Ui.Time;
			Function.Call(Hash.DO_SCREEN_FADE_OUT, 350);
		}
	}

	private bool TickFade()
	{
		if (fadeStage == 0)
		{
			return false;
		}
		float time = GSSI.Ui.Ui.Time;
		Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
		if (fadeStage == 1 && (Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT) || time - fadeT > 1.5f))
		{
			try
			{
				fadeAction?.Invoke();
			}
			catch (Exception ex)
			{
				Log.Write("Property move failed: " + ex);
			}
			fadeStage = 2;
			fadeT = time;
		}
		else if (fadeStage == 2)
		{
			bool flag = Arrived();
			if ((flag && time - fadeT > 0.4f) || time - fadeT > 8f)
			{
				if (!flag && InteriorAt(target) != 0 && where != 0)
				{
					Log.Write($"Property: interior {InteriorAt(target)} at {target} didn't load in 8 s (disabled {Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, InteriorAt(target))}), back outside.");
					Vector3 pos = here?.Door ?? target;
					fadeAfterLoad = null;
					fadeAfter = delegate
					{
						Toast.Show(Loc.T("prop.title"), Loc.T("prop.notloaded"), Theme.Accent);
					};
					LeaveGarageCars();
					where = Where.Outside;
					here = null;
					ReleasePins();
					Teleport(pos, Game.Player.Character.Heading);
					fadeT = time;
					return true;
				}
				if (!flag)
				{
					Log.Write($"Property: {target} not loaded after 8 s, interior {InteriorAt(target)}.");
				}
				Unfreeze();
				Action action = fadeAfterLoad;
				fadeAfterLoad = null;
				try
				{
					action?.Invoke();
				}
				catch (Exception ex2)
				{
					Log.Write("Property after-load failed: " + ex2);
				}
				Function.Call(Hash.NEW_LOAD_SCENE_STOP);
				Function.Call(Hash.DO_SCREEN_FADE_IN, 500);
				fadeStage = 0;
				Action action2 = fadeAfter;
				fadeAfter = null;
				try
				{
					action2?.Invoke();
				}
				catch (Exception ex3)
				{
					Log.Write("Property after-move failed: " + ex3);
				}
			}
		}
		return fadeStage != 0;
	}

	private void MakeBlips()
	{
		ClearBlips();
		blipsFor = Character();
		foreach (OwnedProperty item in Mine())
		{
			PropertyDef propertyDef = Catalog.Get(item.Id);
			if (propertyDef != null)
			{
				Blip blip = BlipReg.Make(propertyDef.Door);
				blip.Sprite = (propertyDef.GarageOnly ? BlipSprite.Garage : BlipSprite.Safehouse);
				GssiLife.OwnBlip.Style(blip);
				blip.IsShortRange = true;
				blip.Name = propertyDef.Name;
				blips.Add(blip);
			}
		}
	}

	private void ClearBlips()
	{
		foreach (Blip blip in blips)
		{
			if (blip.Exists())
			{
				blip.Delete();
			}
		}
		blips.Clear();
		blipsFor = null;
	}

	public void Route(PropertyDef p)
	{
		Function.Call(Hash.SET_NEW_WAYPOINT, p.Door.X, p.Door.Y);
	}

	public int CarsIn(OwnedProperty o)
	{
		return o.Cars.Count((StoredCar c) => c.Car != null);
	}
}
