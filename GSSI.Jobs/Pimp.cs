using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Jobs;

public class Pimp : SideJob
{
	private enum Stage
	{
		PickGirl,
		Boarding,
		ToClient,
		Working,
		Trouble,
		Return
	}

	private static readonly string[] Girls = new string[3] { "s_f_y_hooker_01", "s_f_y_hooker_02", "s_f_y_hooker_03" };

	private static readonly string[] Clients = new string[6] { "a_m_m_business_01", "a_m_y_business_02", "a_m_m_salton_02", "a_m_m_tourist_01", "a_m_y_vinewood_01", "a_m_m_bevhills_01" };

	private static readonly string[] Cars = new string[6] { "buccaneer2", "virgo", "peyote", "voodoo", "chino2", "faction2" };

	private Stage stage;

	private Ped girl;

	private Ped client;

	private Vector3 meet;

	private Vector3 corner;

	private Vector3 meetRoad;

	private float workEnds;

	private bool violent;

	private int girlBlip;

	private int targetBlip;

	public override string Id => "pimp";

	public override int BonusGoal => 10;

	public override string[] OwnVehicles => Cars;

	protected override bool AllowOnFoot
	{
		get
		{
			if (stage != Stage.Working)
			{
				return stage == Stage.Trouble;
			}
			return true;
		}
	}

	public Pimp(SideJobs m)
		: base(m)
	{
	}

	public override bool Eligible(Vehicle v)
	{
		return SideJob.ModelIs(v, Cars);
	}

	protected override void OnStart()
	{
		NewGirl();
	}

	private void NewGirl()
	{
		Ped character = Game.Player.Character;
		if (!RoadSpot(character.Position, 150f, 500f, out var pos, out var _, hidden: false))
		{
			Stop(Loc.T("pw.noroad"), fail: true);
			return;
		}
		girl = SpawnPed(Girls[Rnd.Next(Girls.Length)], Kerb(pos));
		if (girl == null)
		{
			Stop(Loc.T("pw.fail"), fail: true);
			return;
		}
		corner = SideJob.RoadBeside(girl);
		Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, girl, true);
		Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, girl, "WORLD_HUMAN_PROSTITUTE_HIGH_CLASS", 0, true);
		girlBlip = Blip(girl, 8, Loc.T("job.pimp.girl"));
		stage = Stage.PickGirl;
		base.EndsAt = GSSI.Ui.Ui.Time + 60f + girl.Position.DistanceTo(character.Position) / 8f;
	}

	private void NewClient(Vehicle car)
	{
		if (!RoadSpot(car.Position, 300f, Math.Min(1200f, 400f + (float)base.Level * 60f), out var pos, out var _, hidden: false))
		{
			Stop(Loc.T("pw.noroad"), fail: true);
			return;
		}
		meet = Kerb(pos);
		client = SpawnPed(Clients[Rnd.Next(Clients.Length)], meet);
		if (client == null)
		{
			Stop(Loc.T("pw.fail"), fail: true);
			return;
		}
		meetRoad = SideJob.RoadBeside(client);
		Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, client, true);
		Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, client, "WORLD_HUMAN_STAND_IMPATIENT", 0, true);
		targetBlip = Blip(client, 5, Loc.T("job.pimp.client"), route: true);
		stage = Stage.ToClient;
		base.EndsAt = GSSI.Ui.Ui.Time + 30f + meet.DistanceTo(car.Position) / 9f;
	}

	protected override void OnTick(Ped p)
	{
		Vehicle currentVehicle = p.CurrentVehicle;
		if (girl == null || !girl.Exists() || girl.IsDead)
		{
			Stop(Loc.T("job.pimp.lostgirl"), fail: true);
			return;
		}
		base.Detail = null;
		switch (stage)
		{
		case Stage.PickGirl:
			base.Objective = Loc.T("job.pimp.pick");
			SideJob.StopMarker(corner, 230, 90, 200);
			if (SideJob.StoppedFor(currentVehicle, corner, girl))
			{
				Function.Call(Hash.CLEAR_PED_TASKS, girl);
				Function.Call(Hash.TASK_ENTER_VEHICLE, girl, currentVehicle, 20000, 0, 2f, 1, 0);
				Unblip(girlBlip);
				stage = Stage.Boarding;
				base.EndsAt = 0f;
			}
			break;
		case Stage.Boarding:
			base.Objective = Loc.T("job.taxi.boarding");
			if (!(currentVehicle == null) && girl.IsInVehicle(currentVehicle))
			{
				NewClient(currentVehicle);
			}
			break;
		case Stage.ToClient:
			if (client == null || !client.Exists() || client.IsDead)
			{
				Stop(Loc.T("job.pimp.noclient"), fail: true);
				break;
			}
			base.Objective = string.Format("{0}: {1:0.0} km", Loc.T("job.pimp.drive"), meet.DistanceTo(p.Position) / 1000f);
			SideJob.StopMarker(meetRoad, 230, 90, 200);
			if (!(currentVehicle == null) && girl.IsInVehicle(currentVehicle) && SideJob.StoppedFor(currentVehicle, meetRoad, client, 8f))
			{
				Function.Call(Hash.TASK_LEAVE_VEHICLE, girl, currentVehicle, 0);
				Vector3 vector = meet + client.ForwardVector * 6f;
				Function.Call(Hash.TASK_GO_TO_COORD_ANY_MEANS, girl, vector.X, vector.Y, vector.Z, 1f, 0, false, 786603, 0f);
				Function.Call(Hash.TASK_GO_TO_COORD_ANY_MEANS, client, vector.X + 1f, vector.Y, vector.Z, 1f, 0, false, 786603, 0f);
				Unblip(targetBlip);
				workEnds = GSSI.Ui.Ui.Time + 25f;
				violent = Rnd.Next(100) < 25;
				base.EndsAt = 0f;
				stage = Stage.Working;
			}
			break;
		case Stage.Working:
		{
			float num = workEnds - GSSI.Ui.Ui.Time;
			base.Objective = string.Format("{0} {1} {2}", Loc.T("job.pimp.wait"), Math.Ceiling(Math.Max(0f, num)), Loc.T("hud.sec"));
			if (violent && num < 15f && client != null && client.Exists())
			{
				violent = false;
				client.Weapons.Give((Rnd.Next(2) == 0) ? WeaponHash.Knife : WeaponHash.Pistol, 60, equipNow: true, isAmmoLoaded: true);
				Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, client, false);
				client.Task.Combat(girl);
				targetBlip = Blip(client, 1, Loc.T("job.pimp.bad"));
				girl.IsInvincible = true;
				stage = Stage.Trouble;
				Toast.Show(base.Title, Loc.T("job.pimp.trouble"), Theme_Accent());
			}
			else if (!(num > 0f))
			{
				BackToCar(currentVehicle ?? p.LastVehicle);
			}
			break;
		}
		case Stage.Trouble:
			base.Objective = Loc.T("job.pimp.protect");
			if (!(client != null) || !client.Exists() || client.IsDead)
			{
				girl.IsInvincible = false;
				Pay(150 * base.Level);
				BackToCar(currentVehicle ?? p.LastVehicle);
			}
			break;
		case Stage.Return:
			base.Objective = Loc.T("job.pimp.return");
			if (currentVehicle == null || !Eligible(currentVehicle))
			{
				break;
			}
			if (!girl.IsInVehicle(currentVehicle))
			{
				if (girl.Position.DistanceTo(currentVehicle.Position) < 30f && !girl.IsGettingIntoVehicle)
				{
					Function.Call(Hash.TASK_ENTER_VEHICLE, girl, currentVehicle, 15000, 0, 2f, 1, 0);
				}
			}
			else
			{
				LevelDoneKeepGirl(100 + 60 * base.Level);
			}
			break;
		}
	}

	private static Col Theme_Accent()
	{
		return Theme.Accent;
	}

	private void BackToCar(Vehicle car)
	{
		Unblip(targetBlip);
		if (client != null && client.Exists())
		{
			Function.Call(Hash.TASK_WANDER_STANDARD, client, 10f, 10);
			Untrack(client);
			client.MarkAsNoLongerNeeded();
		}
		client = null;
		if (car != null && car.Exists())
		{
			Function.Call(Hash.TASK_ENTER_VEHICLE, girl, car, 20000, 0, 2f, 1, 0);
		}
		stage = Stage.Return;
	}

	private void LevelDoneKeepGirl(int money)
	{
		Pay(money);
		Toast.Show(base.Title, string.Format("{0} {1}", Loc.T("job.leveldone"), base.Level), new Col(80, 200, 100), $"+${money:N0}");
		Mgr.Progress(this, base.Level);
		base.Level++;
		Vehicle currentVehicle = Game.Player.Character.CurrentVehicle;
		if ((base.Level - 1) % 4 == 0 && currentVehicle != null)
		{
			Function.Call(Hash.TASK_LEAVE_VEHICLE, girl, currentVehicle, 0);
			Function.Call(Hash.TASK_WANDER_STANDARD, girl, 10f, 10);
			Untrack(girl);
			girl.MarkAsNoLongerNeeded();
			girl = null;
			NewGirl();
		}
		else if (currentVehicle != null)
		{
			NewClient(currentVehicle);
		}
	}
}
