using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Jobs;

public class Vigilante : SideJob
{
	private static readonly string[] Police = new string[13]
	{
		"police", "police2", "police3", "police4", "policeb", "policet", "sheriff", "sheriff2", "fbi", "fbi2",
		"pranger", "riot", "polmav"
	};

	private static readonly string[] Cars = new string[10] { "sultan", "buffalo", "tailgater", "oracle", "fugitive", "baller", "dominator", "felon", "schafter2", "washington" };

	private static readonly string[] Crooks = new string[8] { "g_m_y_strpunk_01", "g_m_y_strpunk_02", "a_m_y_methhead_01", "g_m_y_mexgoon_02", "g_m_y_ballaorig_01", "a_m_y_mexthug_01", "g_m_m_armgoon_01", "g_m_y_korean_01" };

	private readonly List<Ped> crooks = new List<Ped>();

	private Vehicle car;

	private float nextLevelAt;

	private bool fleeing;

	public override string Id => "vigilante";

	public Vigilante(SideJobs m)
		: base(m)
	{
	}

	public override bool Eligible(Vehicle v)
	{
		return SideJob.ModelIs(v, Police);
	}

	protected override void OnStart()
	{
		NewLevel();
	}

	private void NewLevel()
	{
		crooks.Clear();
		fleeing = false;
		Ped character = Game.Player.Character;
		float num = Math.Min(900f, 250f + (float)base.Level * 40f);
		if (!RoadSpot(character.Position, num * 0.7f, num, out var pos, out var heading))
		{
			Stop(Loc.T("pw.noroad"), fail: true);
			return;
		}
		car = SpawnVehicle(Cars[Rnd.Next(Cars.Length)], pos, heading);
		if (car == null)
		{
			Stop(Loc.T("pw.fail"), fail: true);
			return;
		}
		int num2 = Math.Min(4, 1 + base.Level / 3);
		VehicleSeat[] array = new VehicleSeat[4]
		{
			VehicleSeat.Driver,
			VehicleSeat.Passenger,
			VehicleSeat.LeftRear,
			VehicleSeat.RightRear
		};
		for (int i = 0; i < num2 && i < car.PassengerCapacity + 1; i++)
		{
			Model m = new Model(Crooks[Rnd.Next(Crooks.Length)]);
			if (!Spawn.Load(m, 1500))
			{
				continue;
			}
			Ped ped = Spawn.PedOnSeat(car, array[i], m);
			m.MarkAsNoLongerNeeded();
			if (!(ped == null))
			{
				Track(ped);
				if (base.Level >= 3)
				{
					ped.Weapons.Give((base.Level >= 7) ? WeaponHash.MicroSMG : WeaponHash.Pistol, 300, equipNow: true, isAmmoLoaded: true);
				}
				ped.Accuracy = Math.Min(60, 10 + base.Level * 4);
				Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 46, base.Level >= 5);
				Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 0, false);
				crooks.Add(ped);
				Blip(ped, 1, Loc.T("job.vigilante.crook"));
			}
		}
		if (crooks.Count == 0)
		{
			Stop(Loc.T("pw.fail"), fail: true);
			return;
		}
		Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, crooks[0], car, 18f + (float)base.Level, 786468);
		base.EndsAt = GSSI.Ui.Ui.Time + 90f + pos.DistanceTo(character.Position) / 8f;
		Toast.Show(base.Title, string.Format("{0} {1}", Loc.T("job.level"), base.Level), new Col(80, 160, 255), Loc.T("job.vigilante.go"));
	}

	protected override void OnTick(Ped p)
	{
		SideJob.NoWanted();
		if (nextLevelAt > 0f)
		{
			base.Objective = Loc.T("job.nextlevel");
			if (!(GSSI.Ui.Ui.Time < nextLevelAt))
			{
				nextLevelAt = 0f;
				NewLevel();
			}
			return;
		}
		int num = crooks.Count((Ped c) => c.Exists() && !c.IsDead);
		base.Objective = string.Format("{0}: {1}/{2}", Loc.T("job.vigilante.kill"), crooks.Count - num, crooks.Count);
		base.Detail = null;
		if (num == 0)
		{
			LevelDone(50 * base.Level * base.Level);
			base.EndsAt = 0f;
			nextLevelAt = GSSI.Ui.Ui.Time + 4f;
			return;
		}
		List<Ped> source = crooks.Where((Ped c) => c.Exists() && !c.IsDead).ToList();
		float num2 = source.Min((Ped c) => c.Position.DistanceTo(p.Position));
		if (!fleeing && num2 < 90f)
		{
			fleeing = true;
			foreach (Ped item in source.Where((Ped c) => c.IsInVehicle() && c.SeatIndex == VehicleSeat.Driver))
			{
				Function.Call(Hash.TASK_SMART_FLEE_PED, item, p, 1000f, -1, false, false);
			}
		}
		if (base.Level < 5 || !(num2 < 35f))
		{
			return;
		}
		foreach (Ped item2 in source.Where((Ped c) => !c.IsInCombat))
		{
			item2.Task.Combat(p);
		}
	}
}
