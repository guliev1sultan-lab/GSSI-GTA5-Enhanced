using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Jobs;

public class Taxi : SideJob
{
	private static readonly string[] People = new string[8] { "a_m_y_business_01", "a_f_y_business_01", "a_m_m_tourist_01", "a_f_y_tourist_02", "a_m_y_hipster_02", "a_f_y_vinewood_01", "a_m_m_bevhills_02", "a_f_m_bevhills_01" };

	private Ped fare;

	private int stage;

	private int streak;

	private int fareBlip;

	private Vector3 dest;

	private Vector3 pickup;

	private float tripStart;

	private float tripDist;

	public override string Id => "taxi";

	public override int BonusGoal => 50;

	protected override string LevelWord => "job.fares";

	public Taxi(SideJobs m)
		: base(m)
	{
	}

	public override bool Eligible(Vehicle v)
	{
		return SideJob.ModelIs(v, "taxi");
	}

	protected override void OnStart()
	{
		streak = 0;
		NextFare();
	}

	private void NextFare()
	{
		Ped character = Game.Player.Character;
		stage = 0;
		if (!RoadSpot(character.Position, 80f, 280f, out var pos, out var _, hidden: false))
		{
			Stop(Loc.T("pw.noroad"), fail: true);
			return;
		}
		fare = SpawnPed(People[Rnd.Next(People.Length)], Kerb(pos));
		if (fare == null)
		{
			Stop(Loc.T("pw.fail"), fail: true);
			return;
		}
		pickup = SideJob.RoadBeside(fare);
		Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, fare, true);
		Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, fare, "WORLD_HUMAN_STAND_MOBILE", 0, true);
		fareBlip = Blip(fare, 5, Loc.T("job.taxi.fare"));
		base.EndsAt = 0f;
	}

	protected override void OnTick(Ped p)
	{
		Vehicle currentVehicle = p.CurrentVehicle;
		if (fare == null || !fare.Exists() || fare.IsDead)
		{
			Stop(Loc.T("job.taxi.lostfare"), fail: true);
			return;
		}
		base.Detail = string.Format("{0}: {1}   {2}: {3}", Loc.T("job.taxi.streak"), streak, Loc.T("job.taxi.total"), Mgr.Best(Id));
		switch (stage)
		{
		case 0:
			base.Objective = Loc.T("job.taxi.pick");
			SideJob.StopMarker(pickup);
			if (SideJob.StoppedFor(currentVehicle, pickup, fare))
			{
				Function.Call(Hash.CLEAR_PED_TASKS, fare);
				Function.Call(Hash.TASK_ENTER_VEHICLE, fare, currentVehicle, 20000, 1, 2f, 1, 0);
				stage = 1;
			}
			break;
		case 1:
			base.Objective = Loc.T("job.taxi.boarding");
			if (!(currentVehicle == null) && fare.IsInVehicle(currentVehicle))
			{
				if (!RoadSpot(currentVehicle.Position, 600f, 2400f, out dest, out var _, hidden: false))
				{
					Stop(Loc.T("pw.noroad"), fail: true);
					break;
				}
				Unblip(fareBlip);
				fareBlip = Blip(dest, 5, Loc.T("job.taxi.dest"));
				tripDist = dest.DistanceTo(currentVehicle.Position);
				tripStart = GSSI.Ui.Ui.Time;
				base.EndsAt = GSSI.Ui.Ui.Time + 25f + tripDist / 11f;
				fare.PlayAmbientSpeech("TAXID_BEGIN_JOURNEY");
				stage = 2;
			}
			break;
		case 2:
			base.Objective = string.Format("{0}: {1:0.0} km", Loc.T("job.taxi.drive"), dest.DistanceTo(p.Position) / 1000f);
			SideJob.StopMarker(dest);
			if (!(currentVehicle == null) && fare.IsInVehicle(currentVehicle) && SideJob.StoppedAt(currentVehicle, dest, 8f))
			{
				float num = Math.Max(0f, base.EndsAt - GSSI.Ui.Ui.Time);
				int num2 = (int)(25f + tripDist * 0.6f + num * 2f);
				streak++;
				if (streak % 5 == 0)
				{
					num2 += 500 * (streak / 5);
					Toast.Show(base.Title, string.Format("{0}: {1}", Loc.T("job.taxi.streak"), streak), new Col(242, 197, 17), $"+${500 * (streak / 5):N0}");
				}
				Pay(num2);
				Toast.Show(base.Title, $"+${num2:N0}", new Col(80, 200, 100), Loc.T("job.taxi.paid"));
				Function.Call(Hash.TASK_LEAVE_VEHICLE, fare, currentVehicle, 0);
				Function.Call(Hash.TASK_WANDER_STANDARD, fare, 10f, 10);
				Untrack(fare);
				fare.MarkAsNoLongerNeeded();
				fare = null;
				Unblip(fareBlip);
				base.Level++;
				Mgr.AddCount(this);
				NextFare();
			}
			break;
		}
	}
}
