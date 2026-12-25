using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public sealed class CityLifeScript : Script
{
	private sealed class Busy
	{
		public Ped Ped;
		public DateTime Until;
	}

	private sealed class Witness
	{
		public Ped Ped;
		public int Stage;
		public DateTime Next;
	}

	private sealed class Crash
	{
		public Ped Driver;
		public Vehicle Car;
		public int Stage;
		public DateTime Next;
	}

	private static readonly string[] MorningActs = { "WORLD_HUMAN_AA_COFFEE", "WORLD_HUMAN_STAND_MOBILE", "WORLD_HUMAN_SMOKING", "WORLD_HUMAN_TOURIST_MAP" };
	private static readonly string[] DayActs = { "WORLD_HUMAN_STAND_MOBILE", "WORLD_HUMAN_SMOKING", "WORLD_HUMAN_AA_COFFEE", "WORLD_HUMAN_TOURIST_MOBILE", "WORLD_HUMAN_HANG_OUT_STREET", "WORLD_HUMAN_STAND_IMPATIENT" };
	private static readonly string[] EveningActs = { "WORLD_HUMAN_DRINKING", "WORLD_HUMAN_SMOKING", "WORLD_HUMAN_PARTYING", "WORLD_HUMAN_HANG_OUT_STREET", "WORLD_HUMAN_STAND_MOBILE" };
	private static readonly string[] NightActs = { "WORLD_HUMAN_SMOKING", "WORLD_HUMAN_DRINKING", "WORLD_HUMAN_STAND_MOBILE" };

	private static readonly int CarefulFlags = unchecked((int)(
		VehicleDrivingFlags.StopForVehicles |
		VehicleDrivingFlags.StopForPeds |
		VehicleDrivingFlags.StopAtTrafficLights |
		VehicleDrivingFlags.SteerAroundPeds |
		VehicleDrivingFlags.SteerAroundObjects |
		VehicleDrivingFlags.SteerAroundStationaryVehicles |
		VehicleDrivingFlags.ForceJoinInRoadDirection));

	private readonly Random rnd = new Random();
	private readonly List<Busy> busy = new List<Busy>();
	private readonly List<Witness> witnesses = new List<Witness>();
	private readonly List<Crash> crashes = new List<Crash>();
	private readonly HashSet<int> seenPeds = new HashSet<int>();
	private readonly HashSet<int> calmCars = new HashSet<int>();
	private readonly int civMale;
	private readonly int civFemale;
	private DateTime nextPeds, nextCars, nextClean, nextReport;
	private DateTime lastShot = DateTime.MinValue;
	private int lastWanted;
	private int acts, calls, silenced, calmed, crashScenes;
	private bool errorLogged;

	public CityLifeScript()
	{
		civMale = Function.Call<int>(Hash.GET_HASH_KEY, "CIVMALE");
		civFemale = Function.Call<int>(Hash.GET_HASH_KEY, "CIVFEMALE");
		Interval = 100;
		Tick += OnTick;
		Aborted += (s, e) => busy.Clear();
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || me.IsDead)
			{
				return;
			}
			DateTime now = DateTime.Now;
			bool inside = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle) != 0;
			Witnesses(me, now);
			if (!inside)
			{
				if (now >= nextPeds) { nextPeds = now.AddSeconds(2); Pedestrians(me, now); }
				if (now >= nextCars) { nextCars = now.AddSeconds(1); Drivers(me, now); }
			}
			Crashes(me, now);
			EndBusy(now);
			if (now >= nextClean)
			{
				nextClean = now.AddSeconds(60);
				seenPeds.Clear();
				calmCars.Clear();
			}
			if (now >= nextReport)
			{
				nextReport = now.AddMinutes(5);
				if (acts + calls + silenced + calmed + crashScenes > 0)
				{
					GssiLog.Write($"city life: activities {acts}, witness calls {calls}, no-witness crimes {silenced}, calm drivers {calmed}, crash scenes {crashScenes}");
				}
			}
		}
		catch (Exception ex)
		{
			if (!errorLogged)
			{
				errorLogged = true;
				GssiLog.Write("city life error: " + ex);
			}
		}
	}

	private bool IsCivilian(Ped p)
	{
		if (p == null || !p.Exists() || p.IsDead || !p.IsHuman || p == Game.Player.Character)
		{
			return false;
		}
		if (Function.Call<bool>(Hash.IS_ENTITY_A_MISSION_ENTITY, p.Handle))
		{
			return false;
		}
		int type = Function.Call<int>(Hash.GET_PED_TYPE, p.Handle);
		if (type != 4 && type != 5)
		{
			return false;
		}
		int group = Function.Call<int>(Hash.GET_PED_RELATIONSHIP_GROUP_HASH, p.Handle);
		return group == civMale || group == civFemale;
	}

	private static bool IsCop(Ped p)
	{
		if (p == null || !p.Exists() || p.IsDead)
		{
			return false;
		}
		int type = Function.Call<int>(Hash.GET_PED_TYPE, p.Handle);
		return type == 6 || type == 27 || type == 29;
	}

	private void Pedestrians(Ped me, DateTime now)
	{
		if (me.IsInVehicle() && me.CurrentVehicle.Speed > 15f)
		{
			return;
		}
		if (busy.Count >= 8)
		{
			return;
		}
		int hour = Function.Call<int>(Hash.GET_CLOCK_HOURS);
		string[] list = hour >= 6 && hour < 11 ? MorningActs : hour < 18 ? DayActs : hour < 23 ? EveningActs : NightActs;
		if (hour < 6)
		{
			list = NightActs;
		}
		int started = 0;
		foreach (Ped p in GTA.World.GetNearbyPeds(me, 45f))
		{
			if (started >= 2 || busy.Count >= 8)
			{
				break;
			}
			if (!seenPeds.Add(p.Handle) || !IsCivilian(p) || p.IsInVehicle() || p.Position.DistanceTo(me.Position) < 6f)
			{
				continue;
			}
			if (rnd.Next(100) >= 18 || !Function.Call<bool>(Hash.IS_PED_WALKING, p.Handle) || Function.Call<bool>(Hash.IS_PED_FLEEING, p.Handle) || Function.Call<bool>(Hash.IS_PED_IN_COMBAT, p.Handle, 0))
			{
				continue;
			}
			Vector3 pos = p.Position;
			if (Function.Call<bool>(Hash.IS_POINT_ON_ROAD, pos.X, pos.Y, pos.Z, 0))
			{
				continue;
			}

			Ped friend = null;
			foreach (Ped q in GTA.World.GetNearbyPeds(p, 4f))
			{
				if (q != p && !seenPeds.Contains(q.Handle) && IsCivilian(q) && !q.IsInVehicle() && Function.Call<bool>(Hash.IS_PED_WALKING, q.Handle))
				{
					friend = q;
					break;
				}
			}
			int secs = rnd.Next(15, 45);
			if (friend != null && rnd.Next(2) == 0)
			{
				seenPeds.Add(friend.Handle);
				Chat(p, friend);
				Chat(friend, p);
				busy.Add(new Busy { Ped = p, Until = now.AddSeconds(secs) });
				busy.Add(new Busy { Ped = friend, Until = now.AddSeconds(secs) });
			}
			else
			{
				Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, p.Handle, list[rnd.Next(list.Length)], 0, true);
				busy.Add(new Busy { Ped = p, Until = now.AddSeconds(secs) });
			}
			acts++;
			started++;
		}
	}

	private void Chat(Ped a, Ped b)
	{
		Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, a.Handle, b.Handle, 1500);
		Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, a.Handle, "WORLD_HUMAN_HANG_OUT_STREET", 1500, true);
		a.PlayAmbientSpeech("GENERIC_HI", SpeechModifier.Standard);
	}

	private void EndBusy(DateTime now)
	{
		for (int i = busy.Count - 1; i >= 0; i--)
		{
			Busy b = busy[i];
			if (b.Ped == null || !b.Ped.Exists() || b.Ped.IsDead)
			{
				busy.RemoveAt(i);
				continue;
			}
			if (now >= b.Until || Function.Call<bool>(Hash.IS_PED_FLEEING, b.Ped.Handle))
			{
				if (!Function.Call<bool>(Hash.IS_PED_FLEEING, b.Ped.Handle))
				{
					Function.Call(Hash.TASK_WANDER_STANDARD, b.Ped.Handle, 10f, 10);
				}
				busy.RemoveAt(i);
			}
		}
	}

	private void Witnesses(Ped me, DateTime now)
	{
		if (me.IsShooting)
		{
			lastShot = now;
		}
		int wanted = Function.Call<int>(Hash.GET_PLAYER_WANTED_LEVEL, Game.Player.Handle);
		bool justGot = lastWanted == 0 && wanted > 0;
		lastWanted = wanted;
		if (justGot && (now - lastShot).TotalSeconds < 2 && !Function.Call<bool>(Hash.GET_MISSION_FLAG))
		{
			OnCrime(me, now, wanted);
		}
		for (int i = witnesses.Count - 1; i >= 0; i--)
		{
			Witness w = witnesses[i];
			if (w.Ped == null || !w.Ped.Exists())
			{

				Report(w, "witness out of sight");
				witnesses.RemoveAt(i);
				continue;
			}
			if (w.Ped.IsDead)
			{
				GssiLog.Write("city life: witness silenced, no call");
				witnesses.RemoveAt(i);
				continue;
			}
			if (now < w.Next)
			{
				continue;
			}
			if (w.Stage == 0)
			{
				Function.Call(Hash.TASK_USE_MOBILE_PHONE_TIMED, w.Ped.Handle, 7000);
				w.Ped.PlayAmbientSpeech("GENERIC_FRIGHTENED_HIGH", SpeechModifier.Standard);
				w.Stage = 1;
				w.Next = now.AddSeconds(7);
				GTA.UI.Notification.PostTicker("~o~Свидетель звонит в полицию!", false);
			}
			else
			{
				Report(w, "witness called police");
				Function.Call(Hash.TASK_SMART_FLEE_PED, w.Ped.Handle, me.Handle, 120f, -1, false, false);
				witnesses.RemoveAt(i);
			}
		}
	}

	private void Report(Witness w, string why)
	{
		int cur = Function.Call<int>(Hash.GET_PLAYER_WANTED_LEVEL, Game.Player.Handle);
		if (cur < 2)
		{
			Function.Call(Hash.SET_PLAYER_WANTED_LEVEL, Game.Player.Handle, 2, false);
			Function.Call(Hash.SET_PLAYER_WANTED_LEVEL_NOW, Game.Player.Handle, false);
		}
		lastWanted = Math.Max(cur, 2);
		calls++;
		GssiLog.Write("city life: " + why);
	}

	private void OnCrime(Ped me, DateTime now, int wanted)
	{

		foreach (Ped p in GTA.World.GetNearbyPeds(me, 90f))
		{
			if (IsCop(p) && Function.Call<bool>(Hash.HAS_ENTITY_CLEAR_LOS_TO_ENTITY, p.Handle, me.Handle, 17))
			{
				return;
			}
		}
		Ped witness = null;
		float best = float.MaxValue;
		foreach (Ped p in GTA.World.GetNearbyPeds(me, 50f))
		{
			if (!IsCivilian(p) || p.IsInVehicle())
			{
				continue;
			}
			if (!Function.Call<bool>(Hash.HAS_ENTITY_CLEAR_LOS_TO_ENTITY, p.Handle, me.Handle, 17))
			{
				continue;
			}
			float d = p.Position.DistanceTo(me.Position);
			if (d < best)
			{
				best = d;
				witness = p;
			}
		}

		Function.Call(Hash.SET_PLAYER_WANTED_LEVEL, Game.Player.Handle, 0, false);
		Function.Call(Hash.SET_PLAYER_WANTED_LEVEL_NOW, Game.Player.Handle, false);
		lastWanted = 0;
		if (witness == null)
		{
			silenced++;
			GssiLog.Write("city life: crime without witnesses, no stars (was " + wanted + ")");
			return;
		}
		foreach (Witness w in witnesses)
		{
			if (w.Ped == witness)
			{
				return;
			}
		}
		Function.Call(Hash.TASK_SMART_FLEE_PED, witness.Handle, me.Handle, 60f, 5000, false, false);
		witnesses.Add(new Witness { Ped = witness, Stage = 0, Next = now.AddSeconds(4) });
		GssiLog.Write($"city life: witness at {best:0} m runs to call police");
	}

	private void Drivers(Ped me, DateTime now)
	{
		foreach (Vehicle v in GTA.World.GetNearbyVehicles(me, 120f))
		{
			if (v == null || !v.Exists() || v == me.CurrentVehicle)
			{
				continue;
			}
			Ped d = v.Driver;
			if (d == null || !IsCivilian(d))
			{
				continue;
			}
			int cls = Function.Call<int>(Hash.GET_VEHICLE_CLASS, v.Handle);
			if (cls == 18 || cls == 15 || cls == 16 || cls == 14 || cls == 21)
			{
				continue;
			}
			if (calmCars.Add(v.Handle))
			{
				Function.Call(Hash.SET_DRIVER_ABILITY, d.Handle, 1.0f);
				Function.Call(Hash.SET_DRIVER_AGGRESSIVENESS, d.Handle, 0.0f);
				Function.Call(Hash.SET_DRIVE_TASK_DRIVING_STYLE, d.Handle, CarefulFlags);
				calmed++;
			}

			if (crashes.Count < 3 && v.Speed < 2f && Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ANY_VEHICLE, v.Handle))
			{
				Function.Call(Hash.CLEAR_ENTITY_LAST_DAMAGE_ENTITY, v.Handle);
				if (v.Position.DistanceTo(me.Position) < 60f && rnd.Next(100) < 70 && !crashes.Exists(c => c.Car == v))
				{
					d.BlockPermanentEvents = true;
					Function.Call(Hash.TASK_LEAVE_VEHICLE, d.Handle, v.Handle, 0);
					crashes.Add(new Crash { Driver = d, Car = v, Stage = 0, Next = now.AddSeconds(2) });
					crashScenes++;
				}
			}
		}
	}

	private void Crashes(Ped me, DateTime now)
	{
		for (int i = crashes.Count - 1; i >= 0; i--)
		{
			Crash c = crashes[i];
			if (c.Driver == null || !c.Driver.Exists() || c.Driver.IsDead || c.Car == null || !c.Car.Exists() || c.Car.IsDead)
			{
				if (c.Driver != null && c.Driver.Exists())
				{
					c.Driver.BlockPermanentEvents = false;
				}
				crashes.RemoveAt(i);
				continue;
			}
			if (now < c.Next)
			{
				continue;
			}
			switch (c.Stage)
			{
			case 0:
			{

				Entity other = null;
				foreach (Vehicle v in GTA.World.GetNearbyVehicles(c.Car.Position, 8f))
				{
					if (v != c.Car)
					{
						other = v;
						break;
					}
				}
				if (other != null)
				{
					Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, c.Driver.Handle, other.Handle, 2000);
				}
				if (rnd.Next(2) == 0)
				{
					c.Driver.PlayAmbientSpeech("GENERIC_CURSE_HIGH", SpeechModifier.ForceShouted);
					Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, c.Driver.Handle, "WORLD_HUMAN_STAND_IMPATIENT", 2000, true);
				}
				else
				{
					c.Driver.PlayAmbientSpeech("GENERIC_SHOCKED_MED", SpeechModifier.Standard);
					Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, c.Driver.Handle, "WORLD_HUMAN_STAND_MOBILE", 2000, true);
				}
				c.Stage = 1;
				c.Next = now.AddSeconds(rnd.Next(8, 15));
				break;
			}
			case 1:
				Function.Call(Hash.TASK_ENTER_VEHICLE, c.Driver.Handle, c.Car.Handle, 15000, -1, 1f, 1, 0);
				c.Stage = 2;
				c.Next = now.AddSeconds(16);
				break;
			default:
				if (c.Driver.IsInVehicle(c.Car))
				{
					Function.Call(Hash.SET_DRIVE_TASK_DRIVING_STYLE, c.Driver.Handle, CarefulFlags);
					Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, c.Driver.Handle, c.Car.Handle, 12f, CarefulFlags);
				}
				else
				{
					Function.Call(Hash.TASK_WANDER_STANDARD, c.Driver.Handle, 10f, 10);
				}
				c.Driver.BlockPermanentEvents = false;
				crashes.RemoveAt(i);
				break;
			}
		}
	}
}
