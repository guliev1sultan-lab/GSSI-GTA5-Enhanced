using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal sealed class PropertyWorld
{
	private readonly PropertyDef def;

	private readonly SalvageStaff salvageStaff;

	private readonly BailStaff bailStaff;

	private readonly AgencyWorld agencyWorld;

	private readonly GarmentStaff garmentStaff;

	private readonly MoneyFrontStaff moneyFrontStaff;

	private readonly NativeMenu agencyComputer;

	private NativeItem agencySafeLine;

	private NativeItem agencyContractsLine;

	private long shownSafe;

	private int shownContracts;

	private readonly Dictionary<int, Blip> blips = new Dictionary<int, Blip>();

	private readonly Dictionary<int, Vector3> computedEntrance = new Dictionary<int, Vector3>();

	private static readonly Dictionary<int, PropertyWorld> interiorOwner = new Dictionary<int, PropertyWorld>();

	private static int resumeWindowEnd = -1;

	private static bool resumeDone;

	private bool ClaimInterior(int id)
	{
		if (id == 0)
		{
			return true;
		}
		if (interiorOwner.TryGetValue(id, out var o) && o != null && o != this)
		{
			return false;
		}
		interiorOwner[id] = this;
		return true;
	}

	private void ReleaseInterior()
	{
		if (interior != 0 && interiorOwner.TryGetValue(interior, out var o) && o == this)
		{
			interiorOwner.Remove(interior);
		}
	}

	private int insideLoc = -1;

	private int interior;

	private int nextDoor;

	private int lastTick = -1;

	private int checkpoint;

	private Vector3 insidePoint;

	private Vector3 exitPoint;

	private float exitGroundZ = float.NaN;

	private sealed class OnlineDoor
	{
		public Vector3 Spawn;
		public float SpawnHeading;
		public Vector3 Exit;
		public Vector3 Outside;
		public float OutsideHeading;
	}

	private static readonly Dictionary<string, OnlineDoor> OnlineDoors = new Dictionary<string, OnlineDoor>
	{

		["garment_factory"] = new OnlineDoor
		{

			Spawn = new Vector3(752.31f, -997.24f, -46.37675f),
			SpawnHeading = 69f,
			Exit = new Vector3(744.4737f, -1005.0955f, -46.292f),
			Outside = new Vector3(718.028f, -978.9323f, 24.1168f),
			OutsideHeading = 180f
		}
	};

	private OnlineDoor Door
	{
		get
		{
			OnlineDoors.TryGetValue(def.Category, out OnlineDoor d);
			return d;
		}
	}

	private void SetExit()
	{
		OnlineDoor d = Door;
		exitPoint = (d != null) ? d.Exit : insidePoint;
		exitGroundZ = float.NaN;
	}

	private void DrawExit(Ped me)
	{
		if (exitPoint == Vector3.Zero || agencyLift != null || me.IsInVehicle() || me.Position.DistanceTo(exitPoint) > 25f) return;
		if (float.IsNaN(exitGroundZ))
		{
			exitGroundZ = exitPoint.Z - 1f;
			OutputArgument gz = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, exitPoint.X, exitPoint.Y, exitPoint.Z + 0.3f, gz, false, false))
			{
				float z = gz.GetResult<float>();
				if (z < exitPoint.Z && exitPoint.Z - z < 2.5f) exitGroundZ = z;
			}
		}
		World.DrawMarker(MarkerType.Cylinder, new Vector3(exitPoint.X, exitPoint.Y, exitGroundZ - 0.05f), Vector3.Zero, Vector3.Zero, new Vector3(1.2f, 1.2f, 0.5f), System.Drawing.Color.FromArgb(110, 240, 200, 80));
	}

	private readonly WallSafe wallSafe = new WallSafe();

	private int nextGameBlipScan;

	private readonly HashSet<int> hiddenBlips = new HashSet<int>();

	internal bool Inside => insideLoc >= 0;

	internal string Category => def.Category;

	internal PropertyWorld(PropertyDef d, ObjectPool menus)
	{
		def = d;
		if (d.Category == "salvage_yard")
		{
			salvageStaff = new SalvageStaff();
		}
		if (d.Category == "bail_office")
		{
			bailStaff = new BailStaff();
		}
		if (d.Category == "garment_factory")
		{
			garmentStaff = new GarmentStaff();
		}
		if ((d.Category == "carwash" || d.Category == "smoke_on_the_water" || d.Category == "higgins_helitours") && !SimpleBiz.Is(d.Category))
		{
			moneyFrontStaff = new MoneyFrontStaff(d.Category);
		}
		if (d.Category == "agency")
		{
			agencyWorld = new AgencyWorld(menus);

			agencyLift = new NativeMenu("", GameText("FHQ_EXT_T", "АГЕНТСТВО"));
			menus.Add(agencyLift);
		}
	}

	private Vector3 ProbeOf(int loc)
	{
		return (def.Probe != Vector3.Zero) ? def.Probe : def.Sites[loc].Inside;
	}

	private Vector3 Entrance(int loc)
	{
		Vector3 entrance = def.Sites[loc].Entrance;
		if (entrance != Vector3.Zero && entrance.Z != 0f)
		{
			return entrance;
		}
		if (computedEntrance.TryGetValue(loc, out var value))
		{
			return value;
		}
		Vector3 vector = ((entrance != Vector3.Zero) ? entrance : ProbeOf(loc));
		value = McMissionKit.WalkwayNear(vector.X, vector.Y, out var ok);
		if (ok)
		{
			computedEntrance[loc] = value;
			GssiLog.Write(def.Category + " entrance " + loc + " placed at " + value);
		}
		return value;
	}

	internal void Tick(PlayerState state, bool menuOpen, Action save)
	{
		List<BusinessState> list = new List<BusinessState>();
		foreach (BusinessState value in state.Businesses.Values)
		{
			if (value.Owned && value.Category == def.Category && value.Location >= 0 && value.Location < def.Sites.Length)
			{
				list.Add(value);
			}
		}
		UpdateBlips(list);
		int gameTime = Game.GameTime;
		int num = ((lastTick >= 0) ? (gameTime - lastTick) : 0);
		if (lastTick < 0 || num >= 1000)
		{
			lastTick = gameTime;
			if (num > 0)
			{
				foreach (BusinessState item in list)
				{
					try
					{
						int num2 = SimpleBiz.Is(def.Category) ? SimpleBiz.Tick(state, item, num) : PropertyRegistry.TickSafe(state, item, def, num);
						if (def.Tick != null)
						{
							def.Tick(state, item, save);
						}
						checkpoint += num;
						if (num2 > 0 || checkpoint >= 30000)
						{
							checkpoint = 0;
							save();
						}
					}
					catch (Exception ex)
					{
						GssiLog.Write(def.Category + " tick failed: " + ex.Message);
					}
				}
			}
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			if (Inside)
			{
				Leave();
			}
			return;
		}

		if (SimpleBiz.Is(def.Category))
		{
			SimpleBiz.Rescue(state, def);
			return;
		}

		if (def.Category == "arcade" && ArcadeInstalled)
		{
			if (Inside)
			{
				Leave();
			}

			if (list.Count > 0)
			{

				if (Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, character) == 0 || arcadeAt == null || !list.Contains(arcadeAt))
				{
					BusinessState best = list[0];
					foreach (BusinessState x in list)
					{
						if (character.Position.DistanceTo(Entrance(x.Location)) < character.Position.DistanceTo(Entrance(best.Location)))
						{
							best = x;
						}
					}
					if (arcadeAt != best)
					{
						arcadeAt = best;
						GssiLog.Write("arcade: current location " + best.Location + " (" + best.Id + ")");
					}
				}
				try
				{
					ArcadeBridge.Tick(def, arcadeAt, state, character, menuOpen, save);
				}
				catch (Exception ex)
				{
					GssiLog.Write("arcade bridge: " + ex.Message);
				}
			}
			return;
		}

		if (resumeWindowEnd < 0)
		{
			resumeWindowEnd = Game.GameTime + 8000;
		}
		if (!resumeDone && Game.GameTime < resumeWindowEnd && insideLoc < 0 && Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, character) != 0)
		{
			BusinessState near = list.Find((BusinessState x) => character.Position.DistanceTo(ProbeOf(x.Location)) < 60f);
			if (near != null)
			{
				PropertyDef.Site st = def.Sites[near.Location];
				Vector3 pr = ProbeOf(near.Location);
				insidePoint = (st.Inside != Vector3.Zero) ? st.Inside : McMissionKit.Foot(pr);
				int resId = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, pr.X, pr.Y, pr.Z);
				if (ClaimInterior(resId))
				{
					resumeDone = true;
					interior = resId;
					insideLoc = near.Location;
					SetExit();
					InteriorMapFix.Resume(Entrance(near.Location));
					GssiLog.Write(def.Category + ": resumed inside after reload, exit at " + exitPoint);
				}
			}
		}
		if (insideLoc >= 0)
		{
			BusinessState b = list.Find((BusinessState x) => x.Location == insideLoc);
				if (b == null || character.IsDead || character.Position.DistanceTo(ProbeOf(insideLoc)) > 120f)
			{
				Leave();
				return;
			}
			if (!menuOpen && !TextInput.Active && renoSig != null && renoSig != RenoSig(b) && !character.IsInVehicle() && (agencyComputer == null || !agencyComputer.Visible))
			{
				GssiLog.Write(def.Category + ": renovation while inside - reload");
				int rid = interior;
				BusinessKit.ReloadInPlace(def.Category, character, Entrance(insideLoc), () => ApplySets(state, b, rid) ? rid : 0);
				renoSig = RenoSig(b);
				return;
			}
			DrawExit(character);

			if (def.Category == "salvage_yard" && character.IsInVehicle())
			{
				Vehicle cv = character.CurrentVehicle;
				if (cv != null && cv == salvageCar && cv.Driver == character)
				{
					VehicleWorkshop.EnsureDrivable(cv, "salvage garage");
				}
				if (!menuOpen && Game.GameTime >= nextDoor && cv != null && cv.Driver == character)
				{
					GssiHint.Frame("~INPUT_CONTEXT~ Выехать на улицу");
					if (Game.IsControlJustPressed(Control.Context))
					{
						nextDoor = Game.GameTime + 1500;
						ExitSalvageByCar(character, cv);
						return;
					}
				}
			}
			if (salvageStaff != null)
			{
				salvageStaff.Tick(state, b, def.Choice(b, 4) == 1);
				SalvageLiftCars.Tick(state, b, def.Choice(b, 4) == 1);
			}
			if (bailStaff != null)
			{
				bailStaff.Tick(state, b, def.Choice(b, 1), def.Probe, insidePoint, interior);
			}
			if (agencyWorld != null)
			{
				try
				{
					if (agencyWorld.Tick(state, b, character, save, (int i) => !PayphoneHits.Running && AgencyCore.TryStart(state, b, i, new Random(), save)))
					{
						return;
					}
				}
				catch (Exception ex)
				{
					GssiLog.Write("agency world: " + ex.Message);
				}
				if (agencyWorld.LeaveForGarage)
				{
					agencyWorld.LeaveForGarage = false;
					Leave();
					AgencyGarage.RequestFromOffice = true;
					return;
				}
				if (agencyWorld.LeaveForSuv)
				{
					agencyWorld.LeaveForSuv = false;
					Vector3 vector = Entrance(insideLoc);
					if (Move(character, vector))
					{
						Leave();
						AgencySuv.Start(vector, vector);
					}
					return;
				}
			}
			if (moneyFrontStaff != null)
			{
				moneyFrontStaff.Tick(interior);
			}
			if (garmentStaff != null)
			{
				garmentStaff.Tick(interior);
			}
			if (agencyComputer != null)
			{
				Vector3 vector2 = SmallBusinesses.AgencyDesk[insideLoc];
				if (agencyComputer.Visible && (character.Position.DistanceTo(vector2) > 4f || character.IsInVehicle()))
				{
					agencyComputer.Visible = false;
				}
				if (agencyComputer.Visible)
				{
					RefreshAgencyComputer(state, b);
					return;
				}
				if (Prompt(character, vector2, 2f, "~INPUT_CONTEXT~ Компьютер агентства", menuOpen))
				{
					OpenAgencyComputer(state, b);
					return;
				}
			}
			if (def.SafeDoorFor != null)
			{
				def.SafeDoorFor(def, b);
			}
			if (def.SafeDoorModel != 0)
			{
				wallSafe.Ensure(def.SafeDoorModel, def.SafeDoor, def.SafeDoorHeading, def.SafeSceneAtDoor, def.SafeOfficeDictionary);
			}
			if (def.SafeDoorModel != 0 && def.SafeCashTable != 0)
			{
				wallSafe.ShowCash(SafeCash.Count(BusinessBank.SafeOf(b.Id), (def.Category == "salvage_yard") ? SmallBusinesses.SalvageSafeCap(b) : def.SafeCap), (def.SafeCashTable == 2) ? SafeCash.Arcade : SafeCash.Local, def.SafeCashTable == 1);
			}
			if (wallSafe.Active)
			{
				wallSafe.Tick(menuOpen);
			}
			else
			{
				if (menuOpen || character.IsInVehicle() || Game.GameTime < nextDoor)
				{
					return;
				}
				bool flag = def.SafeDoorModel != 0;
				Vector3 vector3 = (flag ? def.SafeDoor : ((def.SafePoint == Vector3.Zero) ? (insidePoint + new Vector3(1.5f, 0f, 0f)) : def.SafePoint));
				float num3 = (flag ? 2.2f : 1.8f);
				float num4 = character.Position.DistanceTo(exitPoint);
				float num5 = character.Position.DistanceTo(vector3);
				if (flag && BusinessBank.SafeOf(b.Id) <= 0 && num5 <= num3 && (num4 > 1.6f || num5 < num4))
				{
					GssiHint.Frame("Сейф пуст.");
				}
				if (BusinessBank.SafeOf(b.Id) > 0 && num5 <= num3 && (num4 > 1.6f || num5 < num4))
				{
					if (Prompt(character, vector3, num3, "~INPUT_CONTEXT~ Сейф: $" + BusinessBank.SafeOf(b.Id).ToString("N0"), menuOpen) && (!flag || def.Category == "salvage_yard" || !wallSafe.Start(character, delegate
					{
						CollectSafe(state, b, save);
					})))
					{
						CollectSafe(state, b, save);
					}
				}
				else if ((def.Inside == null || !def.Inside(state, b, character, save)) && !InteriorProps.Inside(state, b, character, save) && Prompt(character, exitPoint, (Door != null) ? 1.6f : 2.5f, "~INPUT_CONTEXT~ " + ((agencyLift != null) ? GameText("FHQ_EXT_T", "Лифт") : "Выйти на улицу"), menuOpen))
				{
					if (agencyLift != null)
					{
						OpenAgencyLift(character);
					}
					else
					{
						OnlineDoor door = Door;
						GssiLog.Write(def.Category + ": exit at " + exitPoint + " -> " + ((door != null) ? door.Outside : Entrance(insideLoc)));
						int exitLoc = insideLoc;
						bool left = true;
						if (def.Category != "salvage_yard" || !ExteriorData2.SalvageOut(character, insideLoc, (door != null) ? door.Outside : Entrance(insideLoc))) left = Move(character, (door != null) ? door.Outside : Entrance(insideLoc), (door != null) ? door.OutsideHeading : -1f);
						if (left)
						{
							Leave();
							ParkSalvageCarOutside(exitLoc);
						}
						else
						{
							Notification.PostTicker("~r~Не удалось выйти, попробуйте ещё раз.", isImportant: true);
						}
					}
				}
			}
			return;
		}

		if (def.Category == "arcade" && ArcadeInstalled) return;

		if (def.Category == "salvage_yard" && character.IsInVehicle())
		{
			Vehicle cv = character.CurrentVehicle;
			foreach (BusinessState item3 in list)
			{
				ExteriorScenes.GarageSite gs = ExteriorData2.SalvageSite(item3.Location);
				if (gs == null || cv == null) continue;
				Vector3 mk = gs.CarMarker;
				float dist = character.Position.DistanceTo(mk);
				if (dist < 30f)
				{
					World.DrawMarker(MarkerType.Cylinder, mk - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(3.5f, 3.5f, 0.8f), System.Drawing.Color.FromArgb(120, 0, 147, 255));
				}
				if (dist > 4.5f || menuOpen || Game.GameTime < nextDoor || cv.Driver != character) continue;
				if (cv.Speed > 3f)
				{
					GssiHint.Frame("Остановитесь у ворот, чтобы заехать.");
					continue;
				}
				GssiHint.Frame("~INPUT_CONTEXT~ " + def.Title + ": заехать");
				if (Game.IsControlJustPressed(Control.Context))
				{
					nextDoor = Game.GameTime + 1500;
					EnterSalvageByCar(state, item3, character, cv);
					return;
				}
			}
			return;
		}
		foreach (BusinessState item2 in list)
		{
			Vector3 vector4 = Entrance(item2.Location);
			if (!(character.Position.DistanceTo(vector4) > 2.5f))
			{
				if (character.IsInVehicle())
				{
					GssiHint.Frame("Выйдите из машины, чтобы войти.");
				}
				else if (Prompt(character, vector4, 2.2f, "~INPUT_CONTEXT~ " + def.Title + ": войти", menuOpen))
				{
					bool exteriorScene = def.Category == "salvage_yard" && ExteriorScenes.WalkIn(ExteriorData2.SalvageSite(item2.Location), character);
					Enter(state, item2, character);
					if (exteriorScene) GTA.UI.Screen.FadeIn(600);
				}
			}
		}
	}

	private static bool? arcadeOnline;

	private static readonly Vector3 SalvageCarBay = new Vector3(1076.502f, -2269.902f, -49.304f);

	private const float SalvageCarBayHeading = 185.088f;

	private Vehicle salvageCar;

	internal static bool SalvageCarZone(Vector3 pos)
	{
		foreach (ExteriorScenes.GarageSite gs in ExteriorData2.Salvage)
		{
			if (gs != null && pos.DistanceTo(gs.CarMarker) <= 4.5f) return true;
		}
		return false;
	}

	private static bool WaitReady(int id, int ms)
	{
		int until = Game.GameTime + ms;
		while (!Function.Call<bool>(Hash.IS_INTERIOR_READY, id) && Game.GameTime < until)
		{
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, SalvageCarBay.X, SalvageCarBay.Y, SalvageCarBay.Z);
			Script.Wait(0);
		}
		return Function.Call<bool>(Hash.IS_INTERIOR_READY, id);
	}

	private static void PlaceCar(Vehicle v, Vector3 to, float heading)
	{
		Function.Call(Hash.SET_ENTITY_COLLISION, v.Handle, true, true);
		v.IsPositionFrozen = true;
		v.Position = to;
		v.Heading = heading;
		int until = Game.GameTime + 5000;
		while (Game.GameTime < until && !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, v.Handle))
		{
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, to.X, to.Y, to.Z);
			Script.Wait(0);
		}
		v.IsPositionFrozen = false;
		Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v.Handle, 5f);
		v.Velocity = Vector3.Zero;
	}

	private static Vector3 SalvageStreet(ExteriorScenes.GarageSite gs, float metres)
	{
		return gs.CarStart + gs.Outward * metres;
	}

	private void EnterSalvageByCar(PlayerState state, BusinessState b, Ped me, Vehicle v)
	{
		ExteriorScenes.GarageSite gs = ExteriorData2.SalvageSite(b.Location);
		PropertyDef.Site site = def.Sites[b.Location];
		if (!string.IsNullOrEmpty(site.ExteriorIpl)) Function.Call(Hash.REQUEST_IPL, site.ExteriorIpl);
		if (!string.IsNullOrEmpty(def.InteriorIpl)) Function.Call(Hash.REQUEST_IPL, def.InteriorIpl);
		Vector3 probe = ProbeOf(b.Location);
		int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, probe.X, probe.Y, probe.Z);
		if (id != 0 && interiorOwner.TryGetValue(id, out var o) && o != null && o != this)
		{
			Notification.PostTicker("~r~Это помещение сейчас занято другим бизнесом.", isImportant: true);
			return;
		}
		if (id != 0)
		{
			BusinessKit.EnableOnce(id, probe);
		}
		ExteriorScenes.CarIn(gs, v);
		if (!Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT))
		{
			GTA.UI.Screen.FadeOut(400);
			Script.Wait(450);
		}
		if (v.Exists()) v.IsPositionFrozen = true;
		if (id == 0)
		{
			int until = Game.GameTime + 3000;
			while (id == 0 && Game.GameTime < until)
			{
				Script.Wait(50);
				id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, probe.X, probe.Y, probe.Z);
			}
			if (id != 0)
			{
				BusinessKit.EnableOnce(id, probe);
			}
		}
		bool claimed = id != 0 && ClaimInterior(id);
		bool ok = claimed && WaitReady(id, 10000);
		if (ok && ApplySets(state, b, id))
		{

			BusinessKit.RefreshIfLoaded(id, "property");
			Script.Wait(0);
			BusinessKit.Pin(id, probe, def.Category, again: true);
			GssiLog.Write(def.Category + ": sets changed - refresh (car entry)");
			ok = WaitReady(id, 15000);
		}
		if (ok && v.Exists())
		{
			PlaceCar(v, SalvageCarBay, SalvageCarBayHeading);
			ok = v.Position.Z > SalvageCarBay.Z - 3f && v.Position.Z < SalvageCarBay.Z + 3f;
		}
		if (!ok || !v.Exists())
		{
			GssiLog.Write(def.Category + ": car entry - interior " + id + " not ready - stay outside");
			if (claimed && interiorOwner.TryGetValue(id, out var mine) && mine == this) interiorOwner.Remove(id);
			if (v.Exists() && gs != null) PlaceCar(v, SalvageStreet(gs, 2f), gs.OutHeading);
			else if (v.Exists()) v.IsPositionFrozen = false;
			GTA.UI.Screen.FadeIn(500);
			Notification.PostTicker("~r~Помещение свалки ещё не загрузилось.~s~ Попробуйте ещё раз.", isImportant: true);
			return;
		}
		interior = id;
		renoSig = RenoSig(b);
		insidePoint = (site.Inside != Vector3.Zero) ? site.Inside : McMissionKit.Foot(probe);
		insideLoc = b.Location;
		SetExit();
		salvageCar = v;
		nextDoor = Game.GameTime + 1500;
		int seen = Game.GameTime + 2000;
		while (Game.GameTime < seen && Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle) == 0) Script.Wait(0);
		InteriorMapFix.Resume(Entrance(b.Location));
		GssiLog.Write(def.Category + ": enter " + site.Name + " by car, interior=" + id + ", player interior " + Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle));
		Script.Wait(300);
		GTA.UI.Screen.FadeIn(600);
	}

	private void ExitSalvageByCar(Ped me, Vehicle v)
	{
		int loc = insideLoc;
		ExteriorScenes.GarageSite gs = ExteriorData2.SalvageSite(loc);
		GTA.UI.Screen.FadeOut(500);
		Script.Wait(550);
		Leave();
		salvageCar = null;
		if (gs != null && v.Exists() && ExteriorScenes.CarOut(gs, v))
		{
			GssiLog.Write(def.Category + ": exit by car (scene) " + loc);
			nextDoor = Game.GameTime + 1500;
			return;
		}
		if (v.Exists()) PlaceCar(v, (gs != null) ? SalvageStreet(gs, 2f) : Entrance(loc), (gs != null) ? gs.OutHeading : v.Heading);
		GssiLog.Write(def.Category + ": exit by car " + loc);
		Script.Wait(200);
		GTA.UI.Screen.FadeIn(600);
		nextDoor = Game.GameTime + 1500;
	}

	private void ParkSalvageCarOutside(int loc)
	{
		Vehicle v = salvageCar;
		salvageCar = null;
		ExteriorScenes.GarageSite gs = ExteriorData2.SalvageSite(loc);
		if (v == null || !v.Exists() || gs == null || v.Position.DistanceTo(SalvageCarBay) > 30f) return;
		try
		{
			PlaceCar(v, SalvageStreet(gs, 4f), gs.OutHeading);
			GssiLog.Write(def.Category + ": car parked outside " + loc + " at " + v.Position);
		}
		catch (Exception ex)
		{
			GssiLog.Write(def.Category + ": park car " + ex.Message);
		}
	}

	private readonly NativeMenu agencyLift;

	private static string GameText(string label, string fallback)
	{
		string s = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(s) || s == "NULL") ? fallback : s;
	}

	private void OpenAgencyLift(Ped me)
	{
		agencyLift.Clear();
		int loc = insideLoc;
		NativeItem ground = new NativeItem(GameText("FHQ_E_O_0", "Выйти на землю"));
		ground.Activated += delegate
		{
			agencyLift.Visible = false;
			if (Move(Game.Player.Character, Entrance(loc)))
			{
				Leave();
				GssiLog.Write("agency: lift -> ground");
			}
		};
		agencyLift.Add(ground);
		NativeItem roof = new NativeItem(GameText("FHQ_E_O_4", "Выйти на крышу"));
		roof.Activated += delegate
		{
			agencyLift.Visible = false;
			Leave();
			AgencyRoof.Request(loc);
			GssiLog.Write("agency: lift -> roof");
		};
		agencyLift.Add(roof);
		NativeItem garage = new NativeItem(GameText("FHQ_E_O_2", "Гараж"));
		garage.Activated += delegate
		{
			agencyLift.Visible = false;
			Leave();
			AgencyGarage.RequestFromOffice = true;
			GssiLog.Write("agency: lift -> garage");
		};
		agencyLift.Add(garage);
		agencyLift.Visible = true;
	}

	private BusinessState arcadeAt;

	private string renoSig;

	private string RenoSig(BusinessState b)
	{
		string s = BusinessKit.Sig(b);
		for (int i = 0; i < 8; i++)
		{
			s += "|" + def.Choice(b, i);
		}
		return s;
	}

	private string tintSig;

	private bool ApplySets(PlayerState state, BusinessState b, int id)
	{
		if (def.Sets == null || id == 0)
		{
			return false;
		}
		if (def.Category == "agency")
		{
			SmallBusinesses.ContractsCache = SmallBusinesses.AgencyContracts(state, b);
			SmallBusinesses.HitsCache = SmallBusinesses.AgencyHits(state, b);
		}
		Dictionary<string, bool> want = new Dictionary<string, bool>();
		def.Sets(b, delegate(string n, bool on)
		{
			want[n] = on;
		}, (int i) => def.Choice(b, i));
		bool changed = false;
		foreach (KeyValuePair<string, bool> kv in want)
		{
			if (Function.Call<bool>(Hash.IS_INTERIOR_ENTITY_SET_ACTIVE, id, kv.Key) != kv.Value)
			{
				Function.Call(kv.Value ? Hash.ACTIVATE_INTERIOR_ENTITY_SET : Hash.DEACTIVATE_INTERIOR_ENTITY_SET, id, kv.Key);
				changed = true;
			}
		}
		if (def.Tints != null)
		{
			def.Tints(id, b);
			string ts = id + "|" + RenoSig(b);
			if (ts != tintSig)
			{
				changed = true;
				tintSig = ts;
			}
		}
		return changed;
	}

	internal static bool ArcadeInstalled
	{
		get
		{
			if (!arcadeOnline.HasValue)
			{

				try
				{
					var proc = System.Diagnostics.Process.GetCurrentProcess();
					string dir = System.IO.Path.GetDirectoryName(proc.MainModule.FileName);
					string log = System.IO.Path.Combine(dir, "ArcadeSP.log");
					arcadeOnline = System.IO.File.Exists(System.IO.Path.Combine(dir, "ArcadeSP.asi")) && System.IO.File.Exists(log) && System.IO.File.GetLastWriteTime(log) >= proc.StartTime;
				}
				catch { arcadeOnline = false; }
			}
			return arcadeOnline.Value;
		}
	}

	private void CollectSafe(PlayerState state, BusinessState b, Action save)
	{
		VaultMenu.Open(b.Id, def.Brand, save);
	}

	private void OpenAgencyComputer(PlayerState state, BusinessState business)
	{
		agencyComputer.Clear();
		agencyComputer.Add(new NativeItem(def.Sites[business.Location].Name)
		{
			Enabled = false
		});
		agencySafeLine = new NativeItem("Сейф")
		{
			Enabled = false
		};
		agencyContractsLine = new NativeItem("Контракты безопасности")
		{
			Enabled = false
		};
		agencyComputer.Add(agencySafeLine);
		agencyComputer.Add(agencyContractsLine);
		agencyComputer.Add(new NativeItem("VIP-контракт", "Недоступен в этой сборке.")
		{
			Enabled = false
		});
		NativeItem nativeItem = new NativeItem("Закрыть компьютер");
		nativeItem.Activated += delegate
		{
			agencyComputer.Visible = false;
		};
		agencyComputer.Add(nativeItem);
		shownSafe = -1L;
		shownContracts = -1;
		RefreshAgencyComputer(state, business);
		agencyComputer.Visible = true;
	}

	private void RefreshAgencyComputer(PlayerState state, BusinessState business)
	{
		int num = SmallBusinesses.AgencyContracts(state, business);
		if (shownSafe != BusinessBank.SafeOf(business.Id) || shownContracts != num)
		{
			shownSafe = BusinessBank.SafeOf(business.Id);
			shownContracts = num;
			agencySafeLine.Title = "В сейфе $" + BusinessBank.SafeOf(business.Id).ToString("N0");
			agencySafeLine.Description = "Суточный доход $" + def.DailyIncome(state, business).ToString("N0");
			agencyContractsLine.Description = "Выполнено: " + num + ". Новые контракты недоступны.";
		}
	}

	private bool Prompt(Ped me, Vector3 at, float r, string text, bool menuOpen)
	{
		if (menuOpen || me.IsDead || me.IsInVehicle() || Game.GameTime < nextDoor || me.Position.DistanceTo(at) > r)
		{
			return false;
		}
		GssiHint.Frame(text);
		if (!Game.IsControlJustPressed(Control.Context))
		{
			return false;
		}
		nextDoor = Game.GameTime + 700;
		return true;
	}

	private bool Move(Ped me, Vector3 to, float heading = -1f)
	{
		bool ok = false;
		try
		{
			ok = me.Exists() && !me.IsDead && BusinessKit.MoveSafe(me, to, heading);
		}
		finally
		{
			nextDoor = Game.GameTime + 800;
		}
		return ok;
	}

	internal void EnterOwned(PlayerState state)
	{
		if (SimpleBiz.Is(def.Category)) return;
		foreach (BusinessState value in state.Businesses.Values)
		{
			if (value.Owned && value.Category == def.Category && value.Location >= 0 && value.Location < def.Sites.Length)
			{
				Enter(state, value, Game.Player.Character);
				break;
			}
		}
	}

	private void Enter(PlayerState state, BusinessState b, Ped me)
	{
		if (SimpleBiz.Is(def.Category)) return;
		PropertyDef.Site site = def.Sites[b.Location];
		if (!string.IsNullOrEmpty(site.ExteriorIpl))
		{
			Function.Call(Hash.REQUEST_IPL, site.ExteriorIpl);
		}
		if (!string.IsNullOrEmpty(def.InteriorIpl))
		{
			Function.Call(Hash.REQUEST_IPL, def.InteriorIpl);
		}
		Vector3 vector = ProbeOf(b.Location);
		interior = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, vector.X, vector.Y, vector.Z);
		if (interior == 0 && (!string.IsNullOrEmpty(site.ExteriorIpl) || !string.IsNullOrEmpty(def.InteriorIpl)))
		{
			int num = Game.GameTime + 3000;
			while (interior == 0 && Game.GameTime < num)
			{
				Script.Wait(50);
				interior = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, vector.X, vector.Y, vector.Z);
			}
		}
			if (interior != 0)
		{
			if (!ClaimInterior(interior))
			{
				GssiLog.Write(def.Category + ": interior " + interior + " is taken by another world - enter refused");
				interior = 0;
				Notification.PostTicker("~r~Это помещение сейчас занято другим бизнесом.", isImportant: true);
				return;
			}
			BusinessKit.EnableOnce(interior, vector);
			int num2 = Game.GameTime + 5000;
			while (!Function.Call<bool>(Hash.IS_INTERIOR_READY, interior) && Game.GameTime < num2)
			{
				Script.Yield();
			}
			if (!Function.Call<bool>(Hash.IS_INTERIOR_READY, interior))
			{
				Leave();
				Notification.PostTicker("~r~Интерьер ещё не загрузился.", isImportant: true);
				return;
			}

			if (ApplySets(state, b, interior))
			{
				BusinessKit.RefreshIfLoaded(interior, "property");
				GssiLog.Write(def.Category + ": sets changed - refresh");

				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, vector.X, vector.Y, vector.Z);
				Script.Wait(0);
				bool again = BusinessKit.ReadyAt(vector, 12000);
				GssiLog.Write(def.Category + ": interior ready again after refresh " + again);
				if (!again)
				{
					Leave();
					Notification.PostTicker("~r~Интерьер ещё не прогрузился после обновления.~s~ Попробуйте ещё раз.", isImportant: true);
					return;
				}
			}
			renoSig = RenoSig(b);
			if (agencyWorld != null)
			{
				try
				{
					agencyWorld.Enter(state, b, def.Choice(b, 0) == 1, def.Choice(b, 1) == 1);
				}
				catch (Exception ex)
				{
					GssiLog.Write("agency enter: " + ex.Message);
				}
			}
			OnlineDoor door = Door;
			insidePoint = (door != null) ? door.Spawn : ((site.Inside != Vector3.Zero) ? site.Inside : McMissionKit.Foot(vector));
			insideLoc = b.Location;
			SetExit();
			GssiLog.Write(def.Category + ": enter " + site.Name + " interior=" + interior + " at " + insidePoint + ", exit at " + exitPoint);
			Vector3 position = me.Position;

			if (!BusinessKit.MoveSafe(me, insidePoint, (door != null) ? door.SpawnHeading : -1f))
			{
				Leave();
				Notification.PostTicker("~r~Интерьер ещё не загрузился.", isImportant: true);
				return;
			}
			nextDoor = Game.GameTime + 800;
			Script.Wait(1200);
			InteriorMapFix.Resume(Entrance(b.Location));
			if (me.Exists() && me.Position.Z < insidePoint.Z - 4f)
			{
				GssiLog.Write(def.Category + ": fell through the interior floor, returned outside");
				Move(me, position);
				Leave();
				Notification.PostTicker("~r~Интерьер не прогрузился, вы возвращены наружу.", isImportant: true);
			}
		}
		else
		{
			GssiLog.Write(def.Category + ": interior not found at probe " + vector);
			Notification.PostTicker("~r~Интерьер не загрузился.~s~ Попробуйте ещё раз чуть позже.", isImportant: true);
		}
	}

	private void Leave()
	{

		void Step(string what, Action act)
		{
			try
			{
				act();
			}
			catch (Exception ex)
			{
				GssiLog.Write(def.Category + ": leave " + what + ": " + ex.Message);
			}
		}
		Step("salvage", () => { if (salvageStaff != null) { salvageStaff.Clear(); SalvageLiftCars.Clear(); } });
		Step("bail", () => { if (bailStaff != null) { bailStaff.Clear(); } });
		Step("agency", () => { if (agencyWorld != null) { agencyWorld.Clear(); } });
		Step("garment", () => { if (garmentStaff != null) { garmentStaff.Clear(); } });
		Step("money front", () => { if (moneyFrontStaff != null) { moneyFrontStaff.Clear(); } });
		Step("props", () => InteriorProps.Leave());
		Step("arcade", () => { if (def.Category == "arcade") { SmallBusinesses.ArcadeLeft(); } });
		Step("computer", () => { if (agencyComputer != null) { agencyComputer.Visible = false; } });
		Step("safe", () => wallSafe.Remove());
		renoSig = null;
		Step("unpin", () => { if (interior != 0) { BusinessKit.Unpin(interior); } });
		ReleaseInterior();
		interior = 0;
		insideLoc = -1;
		exitPoint = Vector3.Zero;
	}

	private void UpdateBlips(List<BusinessState> owned)
	{
		HashSet<int> hashSet = new HashSet<int>();
		foreach (BusinessState item in owned)
		{
			hashSet.Add(item.Location);
		}
		foreach (int item2 in new List<int>(blips.Keys))
		{
			if (!hashSet.Contains(item2))
			{
				if (blips[item2] != null && blips[item2].Exists())
				{
					blips[item2].Delete();
				}
				blips.Remove(item2);
			}
		}
		foreach (int item3 in hashSet)
		{
			if (!blips.TryGetValue(item3, out var value) || !(value != null) || !value.Exists())
			{
				value = BlipReg.Make(Entrance(item3));
				OwnBlip.Style(value);
				value.Sprite = (BlipSprite)def.Blip;
				value.IsShortRange = true;
				value.Name = def.Title;
				blips[item3] = value;
			}
		}

		if (def.Category == "arcade" && hashSet.Count == 0 && Game.GameTime >= nextGameBlipScan)
		{
			nextGameBlipScan = Game.GameTime + 5000;
			HideOtherArcades();
		}
		if (hashSet.Count > 0 && Game.GameTime >= nextGameBlipScan)
		{
			nextGameBlipScan = Game.GameTime + 5000;
			HideGameBlips(hashSet);
		}

		if (def.Category != "arcade" && hiddenBlips.Count > 0 && hashSet.Count == 0)
		{
			RestoreHiddenBlips();
		}
	}

	private void RestoreHiddenBlips()
	{
		foreach (int h in hiddenBlips)
		{
			try
			{
				if (Function.Call<bool>(Hash.DOES_BLIP_EXIST, h) && Function.Call<int>(Hash.GET_BLIP_SPRITE, h) == def.Blip)
				{
					Function.Call(Hash.SET_BLIP_DISPLAY, h, 2);
				}
			}
			catch { }
		}
		hiddenBlips.Clear();
	}

	private void HideGameBlips(HashSet<int> owned)
	{

		if (def.Category == "arcade")
		{
			HideOtherArcades();
			return;
		}
		if (def.Category != "carwash")
		{
			return;
		}
		HashSet<int> hashSet = new HashSet<int>();
		foreach (Blip value in blips.Values)
		{
			if (value != null && value.Exists())
			{
				hashSet.Add(value.Handle);
			}
		}
		int num = Function.Call<int>(Hash.GET_FIRST_BLIP_INFO_ID, 100);
		while (Function.Call<bool>(Hash.DOES_BLIP_EXIST, num))
		{
			if (!hashSet.Contains(num))
			{
				Vector3 vector = Function.Call<Vector3>(Hash.GET_BLIP_INFO_ID_COORD, num);
				foreach (int item in owned)
				{
					if (new Vector2(vector.X - Entrance(item).X, vector.Y - Entrance(item).Y).Length() < 80f)
					{
						Function.Call(Hash.SET_BLIP_DISPLAY, num, 0);
						hiddenBlips.Add(num);
						break;
					}
				}
			}
			num = Function.Call<int>(Hash.GET_NEXT_BLIP_INFO_ID, 100);
		}
	}

	private void HideOtherArcades()
	{
		HashSet<int> mine = new HashSet<int>();
		foreach (Blip value in blips.Values)
		{
			if (value != null && value.Exists())
			{
				mine.Add(value.Handle);
			}
		}
		int num = Function.Call<int>(Hash.GET_FIRST_BLIP_INFO_ID, def.Blip);
		while (Function.Call<bool>(Hash.DOES_BLIP_EXIST, num))
		{

			if (!mine.Contains(num) && !hiddenBlips.Contains(num))
			{
				Vector3 bp = Function.Call<Vector3>(Hash.GET_BLIP_INFO_ID_COORD, num);
				bool near = false;
				for (int i = 0; i < def.Sites.Length && !near; i++)
				{
					Vector3 e = Entrance(i);
					near = new Vector2(bp.X - e.X, bp.Y - e.Y).Length() < 150f;
				}
				if (near)
				{
					Function.Call(Hash.SET_BLIP_DISPLAY, num, 0);
					hiddenBlips.Add(num);
				}
			}
			num = Function.Call<int>(Hash.GET_NEXT_BLIP_INFO_ID, def.Blip);
		}
	}

	internal void Cleanup()
	{
		try
		{
			Leave();
		}
		catch (Exception ex)
		{
			GssiLog.Write(def.Category + ": cleanup leave: " + ex.Message);
		}
		try
		{
			foreach (Blip value in blips.Values)
			{
				if (value != null && value.Exists())
				{
					value.Delete();
				}
			}
			blips.Clear();
			RestoreHiddenBlips();
		}
		catch (Exception ex)
		{
			GssiLog.Write(def.Category + ": cleanup blips: " + ex.Message);
		}
	}
}
