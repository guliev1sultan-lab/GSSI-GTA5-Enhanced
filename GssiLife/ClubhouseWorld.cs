using System;
using GTA;
using GTA.Math;
using GTA.UI;

namespace GssiLife;

internal sealed class ClubhouseWorld
{
	internal ClubhouseLife Life;

	internal CustomerBikes Customer;

	private readonly OfficeGarageInterior interior = new OfficeGarageInterior { KeepIpl = true };

	private readonly OpenRoadScreen openRoad = new OpenRoadScreen();

	private Blip blip;

	private int blipLocation = -1;
	private int blipEntVer = -1;

	private int interiorLocation = -1;

	private int nextInteraction;

	private PlayerState stateRef;

	private Action saveRef;

	private readonly Vehicle[] bikes = new Vehicle[10];

	private static readonly Vector3[][] BikeSlots = new Vector3[2][]
	{
		new Vector3[10]
		{
			new Vector3(1099.25f, -3142.59f, -38.5f),
			new Vector3(1099.245f, -3144.522f, -38.5f),
			new Vector3(1099.32f, -3146.45f, -38.5f),
			new Vector3(1099.249f, -3148.42f, -38.5f),
			new Vector3(1098.929f, -3150.045f, -38.5f),
			new Vector3(1102.561f, -3142.525f, -38.5f),
			new Vector3(1103.732f, -3144.066f, -38.5f),
			new Vector3(1103.856f, -3145.718f, -38.5f),
			new Vector3(1103.68f, -3148.077f, -38.5f),
			new Vector3(1103.377f, -3150.186f, -38.5f)
		},
		new Vector3[10]
		{
			new Vector3(1008.32f, -3159.5f, -40f),
			new Vector3(1006.16f, -3159.39f, -40f),
			new Vector3(1004.177f, -3159.22f, -40f),
			new Vector3(1002.027f, -3159.25f, -40f),
			new Vector3(1000.207f, -3159.135f, -40f),
			new Vector3(1007.9f, -3162.6f, -40f),
			new Vector3(1005.9f, -3162.5f, -40f),
			new Vector3(1004.12f, -3162.41f, -40f),
			new Vector3(1002.3f, -3162.47f, -40f),
			new Vector3(1000.2f, -3162.35f, -40f)
		}
	};

	private static readonly float[][] BikeHeadings = new float[2][]
	{
		new float[10] { -117f, -117f, -121f, -112f, -140f, 126f, 122f, 115f, 106f, 110f },
		new float[10] { 140f, 144f, 145f, 144f, 144f, 40f, 40f, 40f, 40f, 40f }
	};

	private readonly ChairSeat deskSeat = new ChairSeat("bkr_prop_clubhouse_offchair_01a", "ANIM@AMB@CLUBHOUSE@BOSS@MALE@");

	private static readonly Vector3[] DeskChairAt = new Vector3[2]
	{
		new Vector3(1116.1733f, -3160.743f, -37.2659f),
		new Vector3(1008.0178f, -3169.9172f, -39.3052f)
	};

	private static readonly float[] DeskChairYaw = new float[2] { 90f, -90f };

	private int dressedLayout = -1;

	private bool dressedLocker;

	private bool dressedShop;

	private static string BikeKey(int i)
	{
		return "clubhouse.bike" + i;
	}

	private VehicleSnapshot Stored(int i)
	{
		if (stateRef == null || !stateRef.Data.TryGetValue(BikeKey(i), out var value))
		{
			return null;
		}
		try
		{
			return VehicleSnapshot.Deserialize(value);
		}
		catch
		{
			return null;
		}
	}

	private int FreeSlot()
	{
		for (int i = 0; i < bikes.Length; i++)
		{
			if (Stored(i) == null)
			{
				return i;
			}
		}
		return -1;
	}

	internal int BikeCount()
	{
		int num = 0;
		for (int i = 0; i < bikes.Length; i++)
		{
			if (Stored(i) != null)
			{
				num++;
			}
		}
		return num;
	}

	private void SpawnBikes(int layout)
	{
		for (int i = 0; i < bikes.Length; i++)
		{
			if (bikes[i] != null && bikes[i].Exists())
			{
				continue;
			}
			VehicleSnapshot vehicleSnapshot = Stored(i);
			if (vehicleSnapshot != null)
			{
				Vehicle vehicle = vehicleSnapshot.Spawn(BikeSlots[layout][i], BikeHeadings[layout][i]);
				if (vehicle == null)
				{
					GssiLog.Write("clubhouse: bike " + i + " failed to spawn");
					continue;
				}
				vehicle.IsPersistent = true;
				bikes[i] = vehicle;
			}
		}
	}

	private static string SitText()
	{
		string localizedString = Game.GetLocalizedString("MPJAC_SIT");
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? "~INPUT_CONTEXT~ Сесть" : localizedString;
	}

	private bool LoadFurnished(int layout)
	{
		if (!interior.Load(ClubhouseCatalog.Ipls[layout], ClubhouseCatalog.InteriorProbes[layout]))
		{
			return false;
		}
		dressedLayout = -1;
		Dress(layout);
		return true;
	}

	private int Pick(string key, int min, int max)
	{
		if (stateRef == null || !stateRef.Data.TryGetValue(key, out var value) || !int.TryParse(value, out var result))
		{
			return min;
		}
		return Math.Max(min, Math.Min(max, result));
	}

	private void Dress(int layout)
	{
		bool flag = stateRef != null && stateRef.Data.ContainsKey("clubhouse.gunlocker");
		bool flag2 = stateRef != null && stateRef.Data.ContainsKey("clubhouse.bikeshop");
		if (layout != dressedLayout || flag != dressedLocker || flag2 != dressedShop)
		{
			int num = Pick("clubhouse.mural", 0, 8);
			int walls = Pick("clubhouse.walls", 0, 1);
			int hanging = Pick("clubhouse.hanging", 0, 1);
			interior.DressClubhouse(layout, ClubhouseCatalog.MuralOfSlot[layout][num], flag, flag2, walls, hanging, Furniture());
			dressedLayout = layout;
			dressedLocker = flag;
			dressedShop = flag2;
			dressedSig = RenoSig();
		}
	}

	private int Furniture()
	{
		if (stateRef == null || !stateRef.Data.ContainsKey("clubhouse.furniture"))
		{
			return 1;
		}
		return Pick("clubhouse.furniture", 0, 1);
	}

	private string dressedSig;

	private string RenoSig()
	{
		if (stateRef == null)
		{
			return "";
		}
		string s = "";
		foreach (string k in new string[7] { "clubhouse.mural", "clubhouse.walls", "clubhouse.hanging", "clubhouse.furniture", "clubhouse.gunlocker", "clubhouse.bikeshop", "clubhouse.emblem" })
		{
			stateRef.Data.TryGetValue(k, out var v);
			s += k + "=" + v + ";";
		}
		return s;
	}

	private void DespawnBikes()
	{
		for (int i = 0; i < bikes.Length; i++)
		{
			if (bikes[i] != null && bikes[i].Exists())
			{
				bikes[i].Delete();
			}
			bikes[i] = null;
		}
	}

	public void Tick(PlayerState state, bool menuOpen, Action save)
	{
		stateRef = state;
		saveRef = save;
		IslandBiz.Tick();
		if (Customer != null)
		{
			Customer.TickOutside(Game.Player.Character);
		}
		int num = OwnedLocation(state);
		UpdateBlip(num);
		Ped player = Game.Player.Character;

		if (interiorLocation < 0 && num >= 0 && player != null && player.Exists())
		{
			ClubhouseCatalog.Address ra = ClubhouseCatalog.Addresses[num];
			if (ReloadResume.Check("clubhouse", ClubhouseCatalog.InteriorProbes[ra.Layout]) && interior.Load(ClubhouseCatalog.Ipls[ra.Layout], ClubhouseCatalog.InteriorProbes[ra.Layout]))
			{
				dressedLayout = ra.Layout;
				dressedLocker = state.Data.ContainsKey("clubhouse.gunlocker");
				dressedShop = state.Data.ContainsKey("clubhouse.bikeshop");
				dressedSig = RenoSig();
				interiorLocation = num;
				if (Life != null)
				{
					Life.Enter(ra.Layout);
				}
				if (Customer != null)
				{
					Customer.Enter(ra.Layout, state, save, dressedShop);
				}
				SpawnBikes(ra.Layout);
				nextInteraction = Game.GameTime + 700;
				InteriorMapFix.Resume(ra.Entrance);
				ReloadResume.Log("clubhouse", num.ToString());
			}
		}
		if (player == null || !player.Exists())
		{
			openRoad.Close();
		}
		else if (interiorLocation >= 0)
		{
			ClubhouseCatalog.Address previous = ClubhouseCatalog.Addresses[interiorLocation];
			if (!menuOpen && !openRoad.Active && !TextInput.Active && !player.IsInVehicle() && dressedSig != null && dressedSig != RenoSig())
			{
				GssiLog.Write("clubhouse: renovation while inside - reload");
				BusinessKit.ReloadInPlace("clubhouse", player, previous.Entrance, delegate
				{
					dressedLayout = -1;
					Dress(previous.Layout);
					return 0;
				});
				return;
			}
			Dress(previous.Layout);
			if (player.IsDead || player.Position.DistanceTo(ClubhouseCatalog.InteriorProbes[previous.Layout]) > 65f)
			{
				CloseInterior();
			}
			else
			{
				if (num == interiorLocation && TickRideOut(player, previous, menuOpen))
				{
					return;
				}
				if (num != interiorLocation || (CanInteract(player, menuOpen) && (ClubhouseHarmony.Exit(interiorLocation, player, ClubhouseCatalog.InteriorDoors[previous.Layout]) || AtDoor(player, ClubhouseCatalog.InteriorDoors[previous.Layout], "~INPUT_CONTEXT~ Выйти из клубхауса"))))
				{

					Screen.FadeOut(350);
					Script.Wait(400);
					if (interiorLocation >= ExteriorData1.Clubhouses.Length || !ExteriorData1.DoorOut(ExteriorData1.Clubhouses[interiorLocation], player))
					{
						if (!MovePlayer(player, previous.Entrance, IslandBiz.ExitHeading("mc_clubhouse", interiorLocation)))
						{

							Notification.PostTicker("~r~Не удалось выйти, попробуйте ещё раз.", isImportant: true);
							nextInteraction = Game.GameTime + 1500;
							return;
						}
					}
					nextInteraction = Game.GameTime + 800;
					CloseInterior();
				}
				else
				{
					if ((Customer != null && !openRoad.Active && Customer.TickInside(player, menuOpen, delegate(Vehicle b)
					{
						RideOutCustomer(player, b, previous);
					})) || (Life != null && !openRoad.Active && Life.Tick(state, save, menuOpen)))
					{
						return;
					}
					Vector3 vector = ClubhouseCatalog.OpenRoadDesk[previous.Layout];
					if (openRoad.Active)
					{
						if (menuOpen || player.IsInVehicle() || player.Position.DistanceTo(vector) > 4f)
						{
							openRoad.Close();
						}
						else
						{
							openRoad.Tick();
						}
						return;
					}
					if (deskSeat.Seated)
					{
						deskSeat.StandUp(player);
					}
					if (CanInteract(player, menuOpen) && AtDoor(player, vector, SitText()))
					{
						deskSeat.PlaceExact(DeskChairAt[previous.Layout], DeskChairYaw[previous.Layout]);
						if (!deskSeat.Sit(player))
						{
							GssiLog.Write("clubhouse: desk seat unavailable, opening standing");
						}
						openRoad.Open(state, save);
					}
				}
			}
		}
		else
		{
			if (num < 0 || TickRideIn(player, num, menuOpen) || !CanInteract(player, menuOpen))
			{
				return;
			}
			ClubhouseCatalog.Address address = ClubhouseCatalog.Addresses[num];
			if (!(ClubhouseHarmony.Enter(num, player, address.Entrance) || AtDoor(player, address.Entrance, "~INPUT_CONTEXT~ Войти в клубхаус")))
			{
				return;
			}
			if (!LoadFurnished(address.Layout))
			{
				Notification.PostTicker("~r~Интерьер клубхауса не загрузился.", isImportant: true);
				return;
			}
			if (!player.Exists() || player.IsDead || player.IsInVehicle() || player.Position.DistanceTo(address.Entrance) > 3f)
			{
				interior.Dispose();
				return;
			}

			bool scened = num < ExteriorData1.Clubhouses.Length && ExteriorData1.DoorIn(ExteriorData1.Clubhouses[num], player);

			Vector3 inside = ClubhouseCatalog.InteriorDoors[address.Layout];
			if (!scened)
			{
				Screen.FadeOut(350);
				Script.Wait(400);
			}
			player.IsPositionFrozen = true;
			bool ready = BusinessKit.ReadyAt(inside, interior.LastRefreshed ? 12000 : 6000);
			player.IsPositionFrozen = false;
			if (!ready || !BusinessKit.MoveSafe(player, inside, -1f, false))
			{
				Screen.FadeIn(500);
				nextInteraction = Game.GameTime + 1500;
				Notification.PostTicker("~r~Интерьер клубхауса не загрузился.", isImportant: true);
				GssiLog.Write("clubhouse: enter " + num + " cancelled - interior not ready, stayed outside");
				return;
			}
			interiorLocation = num;
			if (Life != null)
			{
				Life.Enter(ClubhouseCatalog.Addresses[num].Layout);
			}
			if (Customer != null)
			{
				Customer.Enter(ClubhouseCatalog.Addresses[num].Layout, stateRef, saveRef, stateRef.Data.ContainsKey("clubhouse.bikeshop"));
			}
			SpawnBikes(address.Layout);
			Screen.FadeIn(600);
			nextInteraction = Game.GameTime + 700;
			InteriorMapFix.Resume(address.Entrance);
			GssiLog.Write("clubhouse: enter " + num);
		}
	}

	private bool TickRideIn(Ped player, int owned, bool menuOpen)
	{
		if (menuOpen || player.IsDead || !player.IsInVehicle() || Game.GameTime < nextInteraction)
		{
			return false;
		}
		Vehicle currentVehicle = player.CurrentVehicle;
		ClubhouseCatalog.Address address = ClubhouseCatalog.Addresses[owned];
		if (currentVehicle.Driver != player || player.Position.DistanceTo(address.Entrance) > 5f)
		{
			return false;
		}
		if (!currentVehicle.Model.IsBike)
		{
			GssiHint.Frame("В гараж клубхауса можно поставить только мотоцикл.");
			return true;
		}
		int num = FreeSlot();
		if (num < 0)
		{
			GssiHint.Frame("Все 10 мест для мотоциклов заняты.");
			return true;
		}
		GssiHint.Frame("~INPUT_CONTEXT~ Заехать в клубхаус");
		if (!Game.IsControlJustPressed(Control.Context))
		{
			return true;
		}
		if (!LoadFurnished(address.Layout))
		{
			Notification.PostTicker("~r~Интерьер клубхауса не загрузился.", isImportant: true);
			return true;
		}

		Screen.FadeOut(350);
		Script.Wait(400);
		if (!BusinessKit.ReadyAt(ClubhouseCatalog.InteriorDoors[address.Layout], interior.LastRefreshed ? 12000 : 6000))
		{
			Screen.FadeIn(500);
			nextInteraction = Game.GameTime + 1500;
			Notification.PostTicker("~r~Интерьер клубхауса не загрузился.", isImportant: true);
			GssiLog.Write("clubhouse: ride-in cancelled - interior not ready, stayed outside");
			return true;
		}
		stateRef.Data[BikeKey(num)] = VehicleSnapshot.Capture(currentVehicle).Serialize();
		try
		{
			saveRef();
		}
		catch (Exception ex)
		{
			stateRef.Data.Remove(BikeKey(num));
			interior.Dispose();
			Screen.FadeIn(500);
			GssiLog.Write("clubhouse bike save failed: " + ex.Message);
			return true;
		}
		Screen.FadeOut(350);
		Script.Wait(400);
		try
		{
			player.Task.WarpOutOfVehicle(currentVehicle);
			currentVehicle.Delete();
			interiorLocation = owned;
			if (Life != null)
			{
				Life.Enter(ClubhouseCatalog.Addresses[owned].Layout);
			}
			if (Customer != null)
			{
				Customer.Enter(ClubhouseCatalog.Addresses[owned].Layout, stateRef, saveRef, stateRef.Data.ContainsKey("clubhouse.bikeshop"));
			}
			SpawnBikes(address.Layout);
			Vehicle vehicle = bikes[num];
			if (vehicle != null && vehicle.Exists())
			{
				player.SetIntoVehicle(vehicle, VehicleSeat.Driver);
			}
			else
			{
				player.Position = ClubhouseCatalog.InteriorDoors[address.Layout];
			}
		}
		finally
		{
			Screen.FadeIn(500);
		}
		nextInteraction = Game.GameTime + 1500;
		InteriorMapFix.Resume(address.Entrance);
		GssiLog.Write("clubhouse: bike stored in bay " + num);
		return true;
	}

	private bool TickRideOut(Ped player, ClubhouseCatalog.Address address, bool menuOpen)
	{
		if (menuOpen || player.IsDead || !player.IsInVehicle() || Game.GameTime < nextInteraction)
		{
			return false;
		}
		Vehicle currentVehicle = player.CurrentVehicle;
		int num = Array.IndexOf(bikes, currentVehicle);
		if (num < 0 || currentVehicle.Driver != player)
		{
			return false;
		}
		VehicleWorkshop.EnsureDrivable(currentVehicle, "clubhouse bike");
		GssiHint.Frame("~INPUT_CONTEXT~ Выехать из клубхауса");
		if (!Game.IsControlJustPressed(Control.Context))
		{
			return true;
		}
		stateRef.Data.TryGetValue(BikeKey(num), out var value);
		stateRef.Data.Remove(BikeKey(num));
		try
		{
			saveRef();
		}
		catch (Exception ex)
		{
			if (value != null)
			{
				stateRef.Data[BikeKey(num)] = value;
			}
			GssiLog.Write("clubhouse bike release failed: " + ex.Message);
			return true;
		}
		bikes[num] = null;
		Screen.FadeOut(350);
		Script.Wait(400);
		try
		{
			Vector3 vector = World.GetNextPositionOnStreet(address.Entrance);
			if (vector == Vector3.Zero || vector.DistanceTo(address.Entrance) > 40f)
			{
				vector = address.Entrance;
			}
			SafeMove.PlaceVehicle(currentVehicle, vector);
			currentVehicle.IsPersistent = false;
			if (!player.IsInVehicle(currentVehicle))
			{
				player.SetIntoVehicle(currentVehicle, VehicleSeat.Driver);
			}
		}
		finally
		{
			Screen.FadeIn(500);
		}
		CloseInterior();
		nextInteraction = Game.GameTime + 1500;
		return true;
	}

	private void RideOutCustomer(Ped player, Vehicle bike, ClubhouseCatalog.Address address)
	{
		Screen.FadeOut(350);
		Script.Wait(400);
		try
		{
			Vector3 vector = World.GetNextPositionOnStreet(address.Entrance);
			if (vector == Vector3.Zero || vector.DistanceTo(address.Entrance) > 40f)
			{
				vector = address.Entrance;
			}
			SafeMove.PlaceVehicle(bike, vector);
			if (!player.IsInVehicle(bike))
			{
				player.SetIntoVehicle(bike, VehicleSeat.Driver);
			}
		}
		finally
		{
			Screen.FadeIn(500);
		}
		CloseInterior();
		nextInteraction = Game.GameTime + 1500;
	}

	private bool CanInteract(Ped player, bool menuOpen)
	{
		return !menuOpen && !player.IsDead && !player.IsInVehicle() && Game.GameTime >= nextInteraction;
	}

	private static bool AtDoor(Ped player, Vector3 door, string prompt)
	{
		if (player.Position.DistanceTo(door) > 2.5f)
		{
			return false;
		}
		GssiHint.Frame(prompt);
		return Game.IsControlJustPressed(Control.Context);
	}

	private bool MovePlayer(Ped player, Vector3 position, float heading = -1f)
	{
		bool ok = false;
		try
		{
			ok = player.Exists() && !player.IsDead && BusinessKit.MoveSafe(player, position, heading);
		}
		finally
		{
			Screen.FadeIn(500);
			nextInteraction = Game.GameTime + 700;
		}
		return ok;
	}

	private static int OwnedLocation(PlayerState state)
	{
		foreach (BusinessState value in state.Businesses.Values)
		{
			if (value.Owned && value.Category == "mc_clubhouse" && value.Location >= 0 && value.Location < ClubhouseCatalog.Addresses.Length && !IslandBiz.Hidden("mc_clubhouse", value.Location))
			{
				return value.Location;
			}
		}
		return -1;
	}

	private void UpdateBlip(int location)
	{

		if (location != blipLocation || blipEntVer != EntranceBook.Version || (location >= 0 && (blip == null || !blip.Exists())))
		{
			if (blip != null && blip.Exists())
			{
				blip.Delete();
			}
			blip = null;
			blipLocation = location;
			blipEntVer = EntranceBook.Version;
			if (location >= 0)
			{
				ClubhouseCatalog.Address address = ClubhouseCatalog.Addresses[location];
				blip = BlipReg.Make(address.Entrance);
				OwnBlip.Style(blip);
				blip.Sprite = BlipSprite.BikerClubhouse;
				blip.IsShortRange = true;
				blip.Name = "Клубхаус: " + address.Area;
			}
		}
	}

	private void CloseInterior()
	{
		openRoad.Close();
		deskSeat.Remove();
		if (Customer != null)
		{
			Customer.Leave();
		}
		if (Life != null)
		{
			Life.Leave();
		}
		DespawnBikes();
		interior.Dispose();
		interiorLocation = -1;
	}

	internal void Cleanup()
	{
		CloseInterior();
		UpdateBlip(-1);
	}
}
