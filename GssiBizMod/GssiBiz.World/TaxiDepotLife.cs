using System;
using System.Collections.Generic;
using System.Linq;
using GssiBiz.Core;
using GssiBiz.Infrastructure;
using GssiBiz.Models;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiBiz.World;

internal static class TaxiDepotSpots
{
	public const string DowntownCab = "east_vinewood_downtown_cab";

	public const string Port = "la_puerta_taxi_depot";

	private static readonly Vector4[] DowntownSpots =
	{
		new Vector4(899.0837f, -180.4414f, 73.4115f, 238.7553f),
		new Vector4(897.1274f, -183.3882f, 73.3531f, 238.4949f),
		new Vector4(903.4929f, -191.7166f, 73.3883f, 60.5255f),
		new Vector4(904.9221f, -188.7516f, 73.4204f, 60.5921f),
		new Vector4(906.9083f, -186.0502f, 73.6249f, 58.2671f),
		new Vector4(908.7374f, -183.2168f, 73.7542f, 57.1579f),
		new Vector4(911.3865f, -163.0307f, 73.9763f, 194.4093f),
		new Vector4(913.5932f, -159.4309f, 74.3888f, 193.9838f),
		new Vector4(916.0979f, -170.6549f, 74.0125f, 100.604f),
		new Vector4(918.3217f, -167.1944f, 74.2036f, 101.5165f),
		new Vector4(920.6716f, -163.4763f, 74.4108f, 96.2972f)
	};

	private static readonly Vector4[] PortSpots =
	{
		new Vector4(-445.256439f, -2167.26221f, 9.676767f, 0f),
		new Vector4(-439.8472f, -2167.412f, 9.676767f, 0f),
		new Vector4(-429.020569f, -2166.79614f, 9.676767f, 0f),
		new Vector4(-414.306274f, -2181.244f, 9.948283f, 270f),
		new Vector4(-413.89743f, -2175.92163f, 9.676767f, 270f),
		new Vector4(-461.49f, -2167.26f, 9.676767f, 0f),
		new Vector4(-450.67f, -2167.26f, 9.676767f, 0f),
		new Vector4(-456.08f, -2167.26f, 9.676767f, 0f),
		new Vector4(-414.1f, -2170.6f, 9.676767f, 270f),
		new Vector4(-414.5f, -2186.56f, 9.948283f, 270f)
	};

	public static Vector4[] For(string businessId)
	{
		if (string.Equals(businessId, DowntownCab, StringComparison.OrdinalIgnoreCase))
		{
			return DowntownSpots;
		}
		if (string.Equals(businessId, Port, StringComparison.OrdinalIgnoreCase))
		{
			return PortSpots;
		}
		return null;
	}

	public static int EmployeeLimit(string businessId)
	{
		return For(businessId)?.Length ?? -1;
	}

	public static Vector3 IdlePos(string businessId)
	{
		if (string.Equals(businessId, Port, StringComparison.OrdinalIgnoreCase))
		{
			return new Vector3(-437.5f, -2167.6f, 9.68f);
		}
		return new Vector3(900.9f, -175.6f, 74.0f);
	}
}

internal sealed class TaxiDepotLife
{

	private enum SlotState { Away, Arriving, WaitDepart, Departing, Driving, Returning, WaitEnter, Entering, Parking, Leaving }

	private sealed class Slot
	{
		public int Index;
		public Vehicle Taxi;
		public Ped Driver;
		public bool SpawnedTaxi;
		public bool HasEmployee;
		public int SpotIdx;
		public int TargetIdx = -1;
		public SlotState State;
		public DateTime Until;
		public DateTime StateStart;
		public DateTime LastDepart = DateTime.MinValue;
		public Vector3 LastPos;
		public DateTime LastMove;
		public DateTime NextHold;
	}

	private static readonly string[] DriverModels = { "a_m_m_eastsa_02", "a_m_y_stbla_02", "a_m_m_soucent_01", "a_m_y_latino_01", "a_m_m_afriamer_01", "a_m_y_eastsa_01", "a_m_m_bevhills_01", "a_m_y_business_02" };

	private static readonly int CarefulFlags = unchecked((int)(
		VehicleDrivingFlags.StopForVehicles |
		VehicleDrivingFlags.StopForPeds |
		VehicleDrivingFlags.StopAtTrafficLights |
		VehicleDrivingFlags.SteerAroundPeds |
		VehicleDrivingFlags.SteerAroundObjects |
		VehicleDrivingFlags.SteerAroundStationaryVehicles |
		VehicleDrivingFlags.AdjustCruiseSpeedBasedOnRoadSpeed |
		VehicleDrivingFlags.ForceJoinInRoadDirection));

	private static readonly int LotFlags = unchecked((int)(
		VehicleDrivingFlags.StopForVehicles |
		VehicleDrivingFlags.StopForPeds |
		VehicleDrivingFlags.SteerAroundPeds |
		VehicleDrivingFlags.SteerAroundObjects |
		VehicleDrivingFlags.SteerAroundStationaryVehicles));

	private const float CruiseSpeed = 9f;
	private const float LotSpeed = 4f;
	private const float ActivateDistance = 220f;
	private const float DeactivateDistance = 320f;
	private const int DepartGapSeconds = 20;
	private const int DriverCycleSeconds = 120;
	private const int StuckSeconds = 30;

	private readonly BusinessDefinition depot;
	private readonly BusinessManager manager;
	private readonly BusinessSaveData saveData;
	private readonly Logger logger;
	private readonly Vector4[] spots;
	private readonly Random rnd = new Random();
	private readonly List<Slot> slots = new List<Slot>();
	private bool active;
	private int activeDrivers;
	private DateTime nextCheck = DateTime.MinValue;
	private DateTime tiltCheckAt = DateTime.MaxValue;
	private Vector3 gate;
	private Slot lotUser;
	private DateTime lotSince;
	private DateTime nextDepartureAt = DateTime.MinValue;

	private TaxiDepotLife(BusinessDefinition depot, Vector4[] spots, BusinessManager manager, BusinessSaveData saveData, Logger logger)
	{
		this.depot = depot;
		this.spots = spots;
		this.manager = manager;
		this.saveData = saveData;
		this.logger = logger;
	}

	public static List<TaxiDepotLife> CreateAll(IReadOnlyList<BusinessDefinition> all, BusinessManager manager, BusinessSaveData saveData, Logger logger)
	{
		List<TaxiDepotLife> list = new List<TaxiDepotLife>();
		foreach (BusinessDefinition def in all)
		{
			Vector4[] s = TaxiDepotSpots.For(def.Id);
			if (s != null)
			{
				list.Add(new TaxiDepotLife(def, s, manager, saveData, logger));
			}
		}
		return list;
	}

	private Vector3 Center => TaxiDepotSpots.IdlePos(depot.Id);

	private Vector3 SpotPos(int i) => new Vector3(spots[i].X, spots[i].Y, spots[i].Z);

	private void Log(string msg)
	{
		logger.Info("taxi depot " + depot.Id + ": " + msg);
		try { global::GssiLife.GssiLog.Write("taxi " + depot.Id + ": " + msg); } catch { }
	}

	public void Tick()
	{
		if (DateTime.Now >= nextCheck)
		{
			nextCheck = DateTime.Now.AddSeconds(1);
			float dist = Game.Player.Character.Position.DistanceTo(Center);
			bool owned = manager.IsOwned(depot.Id);
			if (!active && owned && dist < ActivateDistance)
			{
				Activate();
			}
			else if (active && (!owned || dist > DeactivateDistance))
			{
				Deactivate();
			}
			else if (active && Drivers() != activeDrivers)
			{
				AssignEmployees();
			}
		}
		if (!active)
		{
			return;
		}
		if (DateTime.Now >= tiltCheckAt)
		{
			if (Game.Player.Character.Position.DistanceTo(Center) < 70f)
			{
				tiltCheckAt = DateTime.MaxValue;
				TiltCheck();
			}
			else
			{
				tiltCheckAt = DateTime.Now.AddSeconds(2);
			}
		}

		if (lotUser != null && (DateTime.Now - lotSince).TotalSeconds > 90)
		{
			Log("lot lock of slot " + lotUser.Index + " expired");
			lotUser = null;
		}
		foreach (Slot s in slots)
		{
			try { UpdateSlot(s); } catch (Exception ex) { logger.Exception("taxi slot", ex); }
		}
	}

	private int Drivers()
	{
		if (!saveData.BusinessStaff.TryGetValue(depot.Id, out List<BusinessStaffMember> staff) || staff == null)
		{
			return 0;
		}
		return Math.Min(spots.Length, staff.Count(m => m != null && m.Role == BusinessStaffRole.Employee));
	}

	private void AssignEmployees()
	{
		activeDrivers = Drivers();
		int n = 0;
		for (int i = 0; i < slots.Count; i++)
		{
			bool had = slots[i].HasEmployee;
			slots[i].HasEmployee = i < activeDrivers;
			if (slots[i].HasEmployee && !had && slots[i].State == SlotState.Away)
			{

				slots[i].Until = DateTime.Now.AddSeconds(5 + n * DepartGapSeconds + rnd.Next(0, 8));
				n++;
			}
		}
	}

	private void FindGate()
	{
		Vector3 c = Vector3.Zero;
		for (int i = 0; i < spots.Length; i++)
		{
			c += SpotPos(i);
		}
		c /= spots.Length;
		gate = c;
		foreach (int nodeType in new[] { 0, 1 })
		{
			OutputArgument op = new OutputArgument();
			OutputArgument oh = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, c.X, c.Y, c.Z, op, oh, nodeType, 3f, 0))
			{
				Vector3 p = op.GetResult<Vector3>();
				if (p.DistanceTo(c) < 80f)
				{
					gate = p;
					Log($"gate {p.X:0.0} {p.Y:0.0} {p.Z:0.0} (node type {nodeType}, {p.DistanceTo(c):0} m from lot)");
					return;
				}
			}
		}
		Log("gate not found, using lot centre");
	}

	private void Activate()
	{
		active = true;
		lotUser = null;
		nextDepartureAt = DateTime.Now.AddSeconds(5);
		FindGate();
		int taxiHash = Game.GenerateHash("taxi");
		for (int i = 0; i < spots.Length; i++)
		{
			Slot s = new Slot
			{
				Index = i,
				SpotIdx = i,
				State = SlotState.Away,
				StateStart = DateTime.Now
			};
			Vector3 p = SpotPos(i);
			Vehicle there = GTA.World.GetNearbyVehicles(p, 2.5f).FirstOrDefault(v => v != null && v.Exists() && v.Driver == null && v != Game.Player.Character.CurrentVehicle);
			if (there != null && there.Model.Hash == taxiHash)
			{
				s.Taxi = there;
				s.Taxi.IsPersistent = true;
			}
			else if (there == null)
			{
				s.Taxi = SpawnVehicle("taxi", p, spots[i].W);
				s.SpawnedTaxi = true;
			}
			if (s.Taxi == null)
			{
				Log($"spot {i} busy or no taxi");
				continue;
			}
			s.Taxi.LockStatus = VehicleLockStatus.Unlocked;
			s.Until = DateTime.MaxValue;
			slots.Add(s);
		}
		AssignEmployees();
		tiltCheckAt = DateTime.Now.AddSeconds(3);
		Log($"active, taxis {slots.Count}/{spots.Length}, drivers {activeDrivers}");
	}

	private void Deactivate()
	{
		active = false;
		lotUser = null;
		foreach (Slot s in slots)
		{
			if (s.Driver != null && s.Driver.Exists())
			{
				s.Driver.Delete();
			}
			if (s.Taxi != null && s.Taxi.Exists() && Game.Player.Character.CurrentVehicle != s.Taxi)
			{
				bool home = s.Taxi.Position.DistanceTo(SpotPos(s.SpotIdx)) < 3f;
				if (s.SpawnedTaxi || !home)
				{
					s.Taxi.Delete();
				}
				else
				{
					s.Taxi.IsPersistent = false;
				}
			}
		}
		slots.Clear();
		Log("inactive");
	}

	public void Dispose()
	{
		if (active)
		{
			Deactivate();
		}
	}

	private void TiltCheck()
	{
		for (int i = slots.Count - 1; i >= 0; i--)
		{
			Slot s = slots[i];
			if (s.Taxi == null || !s.Taxi.Exists() || s.State != SlotState.Away)
			{
				continue;
			}
			Vector3 spot = SpotPos(s.SpotIdx);
			Vector3 rot = s.Taxi.Rotation;
			bool flat = Math.Abs(rot.X) <= 8f && Math.Abs(rot.Y) <= 8f;
			if (flat && s.Taxi.Position.DistanceTo2D(spot) < 2.5f && Math.Abs(s.Taxi.Position.Z - spot.Z) > 1.5f)
			{
				s.Taxi.Position = spot;
				s.Taxi.Heading = spots[s.SpotIdx].W;
				s.Taxi.PlaceOnGround();
				continue;
			}
			if (!flat || s.Taxi.Position.DistanceTo2D(spot) > 2.5f)
			{
				Log($"spot {s.SpotIdx} tilted ({rot.X:0} {rot.Y:0}) or moved, removed");
				if (s.SpawnedTaxi)
				{
					s.Taxi.Delete();
				}
				slots.RemoveAt(i);
				continue;
			}
			if (s.Taxi.EngineHealth < 900f || s.Taxi.IsOnFire)
			{
				s.Taxi.Repair();
			}
		}
		AssignEmployees();
	}

	private void Go(Slot s, SlotState st)
	{
		s.State = st;
		s.StateStart = DateTime.Now;
		s.LastMove = DateTime.Now;
		if (s.Taxi != null && s.Taxi.Exists())
		{
			s.LastPos = s.Taxi.Position;
		}
	}

	private bool TakeLot(Slot s)
	{
		if (lotUser != null && lotUser != s)
		{
			return false;
		}
		if (lotUser == null)
		{
			lotUser = s;
			lotSince = DateTime.Now;
		}
		return true;
	}

	private void FreeLot(Slot s)
	{
		if (lotUser == s)
		{
			lotUser = null;
		}
	}

	private bool SpotFree(int idx, Slot asker)
	{
		foreach (Slot o in slots)
		{
			if (o == asker)
			{
				continue;
			}
			if (o.TargetIdx == idx)
			{
				return false;
			}
			bool home = o.State == SlotState.Away || o.State == SlotState.Arriving || o.State == SlotState.WaitDepart;
			if (home && o.SpotIdx == idx)
			{
				return false;
			}
		}
		Vector3 p = SpotPos(idx);
		return !GTA.World.GetNearbyVehicles(p, 2.5f).Any(v => v != null && v.Exists() && v != asker.Taxi);
	}

	private int PickSpot(Slot s)
	{
		if (SpotFree(s.SpotIdx, s))
		{
			return s.SpotIdx;
		}
		int best = -1;
		float bestD = float.MaxValue;
		for (int i = 0; i < spots.Length; i++)
		{
			if (i == s.SpotIdx || !SpotFree(i, s))
			{
				continue;
			}
			float d = SpotPos(i).DistanceTo(s.Taxi.Position);
			if (d < bestD)
			{
				bestD = d;
				best = i;
			}
		}
		return best;
	}

	private Vector3 WalkInPoint()
	{
		Vector3 c = Center;
		for (int t = 0; t < 12; t++)
		{
			double a = rnd.NextDouble() * Math.PI * 2;
			float r = 35f + (float)rnd.NextDouble() * 25f;
			Vector3 p = c + new Vector3((float)Math.Cos(a) * r, (float)Math.Sin(a) * r, 0f);
			OutputArgument o = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_SAFE_COORD_FOR_PED, p.X, p.Y, p.Z + 2f, true, o, 16))
			{
				Vector3 q = o.GetResult<Vector3>();
				if (q.DistanceTo(c) > 25f && q.DistanceTo(Game.Player.Character.Position) > 12f)
				{
					return q;
				}
			}
		}
		return GTA.World.GetNextPositionOnSidewalk(c.Around(40f));
	}

	private void SetStyle(Ped d, int flags, float speed)
	{
		Function.Call(Hash.SET_DRIVER_ABILITY, d.Handle, 1.0f);
		Function.Call(Hash.SET_DRIVER_AGGRESSIVENESS, d.Handle, 0.0f);
		Function.Call(Hash.SET_DRIVE_TASK_DRIVING_STYLE, d.Handle, flags);
		Function.Call(Hash.SET_DRIVE_TASK_CRUISE_SPEED, d.Handle, speed);
	}

	private void DriveTo(Slot s, Vector3 a, float speed, int flags, float stopRange)
	{
		SetStyle(s.Driver, flags, speed);
		Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE, s.Driver.Handle, s.Taxi.Handle, a.X, a.Y, a.Z, speed, flags, stopRange);
	}

	private void Hold(Slot s)
	{
		if (DateTime.Now >= s.NextHold)
		{
			s.NextHold = DateTime.Now.AddSeconds(2);
			Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, s.Driver.Handle, s.Taxi.Handle, 6, 2500);
		}
	}

	private DateTime NextShift(Slot s)
	{
		DateTime t = s.LastDepart == DateTime.MinValue ? DateTime.Now : s.LastDepart.AddSeconds(DriverCycleSeconds + rnd.Next(0, 15));
		DateTime min = DateTime.Now.AddSeconds(15);
		return t < min ? min : t;
	}

	private void SnapHome(Slot s, string why)
	{
		int idx = s.TargetIdx >= 0 ? s.TargetIdx : PickSpot(s);
		if (idx < 0)
		{
			idx = s.SpotIdx;
		}
		if (s.Driver != null && s.Driver.Exists())
		{
			s.Driver.Delete();
		}
		s.Driver = null;
		Vector3 p = SpotPos(idx);
		s.Taxi.Position = p;
		s.Taxi.Heading = spots[idx].W;
		s.Taxi.PlaceOnGround();
		s.Taxi.IsEngineRunning = false;
		s.SpotIdx = idx;
		s.TargetIdx = -1;
		FreeLot(s);
		Go(s, SlotState.Away);
		s.Until = NextShift(s);
		Log($"slot {s.Index} {why}: put back on spot {idx}");
	}

	private static bool Moving(SlotState st) =>
		st == SlotState.Departing || st == SlotState.Driving || st == SlotState.Returning || st == SlotState.Entering || st == SlotState.Parking;

	private void UpdateSlot(Slot s)
	{
		if (s.Taxi == null || !s.Taxi.Exists() || s.Taxi.IsDead)
		{
			FreeLot(s);
			return;
		}
		Ped me = Game.Player.Character;
		if (me.CurrentVehicle == s.Taxi)
		{
			FreeLot(s);
			return;
		}
		double secs = (DateTime.Now - s.StateStart).TotalSeconds;
		if (s.State != SlotState.Away && (s.Driver == null || !s.Driver.Exists() || s.Driver.IsDead))
		{
			s.Driver = null;
			s.TargetIdx = -1;
			FreeLot(s);
			Go(s, SlotState.Away);
			s.Until = DateTime.Now.AddSeconds(rnd.Next(60, 180));
			return;
		}
		bool unseen = !s.Taxi.IsOnScreen || s.Taxi.Position.DistanceTo(me.Position) > 60f;

		if (Moving(s.State))
		{
			if (s.Taxi.Position.DistanceTo(s.LastPos) > 1f)
			{
				s.LastPos = s.Taxi.Position;
				s.LastMove = DateTime.Now;
			}
			else if ((DateTime.Now - s.LastMove).TotalSeconds > StuckSeconds && unseen)
			{
				SnapHome(s, "stuck " + s.State);
				return;
			}
		}
		switch (s.State)
		{
		case SlotState.Away:
			if (s.HasEmployee && DateTime.Now >= s.Until && s.Taxi.Position.DistanceTo(SpotPos(s.SpotIdx)) < 4f)
			{
				Vector3 from = WalkInPoint();
				s.Driver = SpawnPed(DriverModels[rnd.Next(DriverModels.Length)], from);
				if (s.Driver == null)
				{
					s.Until = DateTime.Now.AddSeconds(30);
					break;
				}
				s.Driver.Task.EnterVehicle(s.Taxi, VehicleSeat.Driver, 90000, 1f);
				Go(s, SlotState.Arriving);
			}
			break;
		case SlotState.Arriving:
			if (s.Driver.IsInVehicle(s.Taxi))
			{
				s.Taxi.IsEngineRunning = true;
				Go(s, SlotState.WaitDepart);
			}
			else if (secs > 90)
			{
				if (!s.Driver.IsOnScreen)
				{
					s.Driver.SetIntoVehicle(s.Taxi, VehicleSeat.Driver);
				}
				else
				{
					s.Driver.Task.EnterVehicle(s.Taxi, VehicleSeat.Driver, 60000, 1f);
					Go(s, SlotState.Arriving);
				}
			}
			break;
		case SlotState.WaitDepart:

			if (DateTime.Now >= nextDepartureAt && TakeLot(s))
			{
				s.LastDepart = DateTime.Now;
				DriveTo(s, gate, LotSpeed, LotFlags, 3f);
				Go(s, SlotState.Departing);
				Log($"slot {s.Index} departs from spot {s.SpotIdx}");
			}
			break;
		case SlotState.Departing:
			if (s.Taxi.Position.DistanceTo2D(gate) < 8f || (secs > 40 && s.Taxi.Position.DistanceTo(SpotPos(s.SpotIdx)) > 20f))
			{
				FreeLot(s);
				nextDepartureAt = DateTime.Now.AddSeconds(DepartGapSeconds);
				SetStyle(s.Driver, CarefulFlags, CruiseSpeed);
				Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, s.Driver.Handle, s.Taxi.Handle, CruiseSpeed, CarefulFlags);
				s.Until = DateTime.Now.AddSeconds(rnd.Next(55, 85));
				Go(s, SlotState.Driving);
				Log($"slot {s.Index} left through the gate");
			}
			break;
		case SlotState.Driving:
			if (DateTime.Now >= s.Until)
			{
				DriveTo(s, gate, CruiseSpeed, CarefulFlags, 6f);
				Go(s, SlotState.Returning);
			}
			break;
		case SlotState.Returning:
			if (s.Taxi.Position.DistanceTo2D(gate) < 15f)
			{
				Go(s, SlotState.WaitEnter);
			}
			break;
		case SlotState.WaitEnter:
			if (TakeLot(s))
			{
				int idx = PickSpot(s);
				if (idx >= 0)
				{
					s.TargetIdx = idx;
					DriveTo(s, SpotPos(idx), LotSpeed, LotFlags, 2f);
					Go(s, SlotState.Entering);
					Log($"slot {s.Index} enters to spot {idx}" + (idx != s.SpotIdx ? $" (own spot {s.SpotIdx} busy)" : ""));
					break;
				}
				FreeLot(s);
			}
			Hold(s);
			if (secs > 90 && (!s.Taxi.IsOnScreen || s.Taxi.Position.DistanceTo(me.Position) > 60f))
			{
				SnapHome(s, "waited at gate too long");
			}
			break;
		case SlotState.Entering:
		{
			Vector3 t = SpotPos(s.TargetIdx);
			if (s.Taxi.Position.DistanceTo(t) < 12f)
			{
				Function.Call(Hash.TASK_VEHICLE_PARK, s.Driver.Handle, s.Taxi.Handle, t.X, t.Y, t.Z, spots[s.TargetIdx].W, 1, 20f, true);
				Go(s, SlotState.Parking);
			}
			break;
		}
		case SlotState.Parking:
		{
			Vector3 t = SpotPos(s.TargetIdx);
			bool there = s.Taxi.Position.DistanceTo(t) < 2.5f && s.Taxi.Speed < 0.3f;
			if (there || secs > 30)
			{
				if (!there && me.Position.DistanceTo(t) > 25f)
				{
					s.Taxi.Position = t;
					s.Taxi.Heading = spots[s.TargetIdx].W;
				}
				s.SpotIdx = s.TargetIdx;
				s.TargetIdx = -1;
				s.Taxi.IsEngineRunning = false;
				s.Driver.Task.LeaveVehicle(s.Taxi, true);
				FreeLot(s);
				Go(s, SlotState.Leaving);
				Log($"slot {s.Index} parked on spot {s.SpotIdx}" + (there ? "" : " (timeout)"));
			}
			break;
		}
		case SlotState.Leaving:
			if (!s.Driver.IsInVehicle() && secs > 2.5 && secs < 4)
			{

				Function.Call(Hash.TASK_WANDER_STANDARD, s.Driver.Handle, 10f, 10);
			}
			if (secs > 6 && (s.Driver.Position.DistanceTo(Center) > 45f || secs > 120) && (!s.Driver.IsOnScreen || s.Driver.Position.DistanceTo(me.Position) > 60f))
			{
				s.Driver.Delete();
				s.Driver = null;
				Go(s, SlotState.Away);
				s.Until = NextShift(s);
			}
			break;
		}
	}

	private Vehicle SpawnVehicle(string model, Vector3 pos, float heading)
	{
		Model m = new Model(model);
		if (!m.IsInCdImage || !m.Request(3000))
		{
			return null;
		}
		Vehicle v = GTA.World.CreateVehicle(m, pos, heading);
		m.MarkAsNoLongerNeeded();
		if (v != null)
		{
			v.IsPersistent = true;
			v.PlaceOnGround();
			if (Math.Abs(v.Position.Z - pos.Z) > 1.5f)
			{
				v.Position = pos;
				v.Heading = heading;
			}
			v.Repair();
		}
		return v;
	}

	private Ped SpawnPed(string model, Vector3 pos)
	{
		Model m = new Model(model);
		if (!m.IsInCdImage || !m.Request(3000))
		{
			return null;
		}
		Ped p = GTA.World.CreatePed(m, pos);
		m.MarkAsNoLongerNeeded();
		if (p != null)
		{
			p.IsPersistent = true;
			p.BlockPermanentEvents = true;
			p.KeepTaskWhenMarkedAsNoLongerNeeded = true;
			p.RelationshipGroup = Game.Player.Character.RelationshipGroup;
		}
		return p;
	}
}
