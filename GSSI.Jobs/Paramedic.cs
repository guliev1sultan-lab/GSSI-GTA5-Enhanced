using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Jobs;

public class Paramedic : SideJob
{
	private class Patient
	{
		public Ped Ped;

		public int Blip;

		public bool Aboard;

		public bool Delivered;

		public Vector3 Stop;
	}

	private static readonly Vector3[] Hospitals = new Vector3[6]
	{
		new Vector3(298f, -584f, 43f),
		new Vector3(340f, -1396f, 32f),
		new Vector3(-449f, -341f, 34f),
		new Vector3(1151f, -1529f, 34f),
		new Vector3(1839f, 3672f, 34f),
		new Vector3(-247f, 6331f, 32f)
	};

	private static readonly string[] People = new string[8] { "a_m_y_hipster_01", "a_f_y_tourist_01", "a_m_m_bevhills_01", "a_f_m_downtown_01", "a_m_y_genstreet_01", "a_f_y_hipster_02", "a_m_o_soucent_01", "a_f_y_soucent_02" };

	private const int Capacity = 3;

	private readonly List<Patient> patients = new List<Patient>();

	private int hospitalBlip;

	private float nextLevelAt;

	private float lastBody = -1f;

	private float nextGroan;

	private float nextHurtToast;

	private const string WritheDict = "combat@damage@writhe";

	private const float DeliveryBonus = 30f;

	protected override string TimeoutText => Loc.T("job.paramedic.bled");

	public override string Id => "paramedic";

	public Paramedic(SideJobs m)
		: base(m)
	{
	}

	public override bool Eligible(Vehicle v)
	{
		return SideJob.ModelIs(v, "ambulance");
	}

	protected override void OnStart()
	{
		lastBody = -1f;
		NewLevel();
	}

	private void NewLevel()
	{
		patients.Clear();
		hospitalBlip = 0;
		Ped character = Game.Player.Character;
		float num = 0f;
		for (int i = 0; i < base.Level; i++)
		{
			if (RoadSpot(character.Position, 150f, Math.Min(1200f, 400f + (float)base.Level * 60f), out var pos, out var _, hidden: false))
			{
				Ped ped = SpawnPed(People[Rnd.Next(People.Length)], Kerb(pos));
				if (!(ped == null))
				{
					Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, ped, true);
					Bleed(ped);
					Patient patient = new Patient
					{
						Ped = ped,
						Stop = SideJob.RoadBeside(ped)
					};
					patient.Blip = Blip(ped, 2, Loc.T("job.paramedic.patient"));
					patients.Add(patient);
					num += ped.Position.DistanceTo(character.Position);
				}
			}
		}
		if (patients.Count == 0)
		{
			Stop(Loc.T("pw.noroad"), fail: true);
			return;
		}
		base.EndsAt = GSSI.Ui.Ui.Time + 40f + num / (7f * Math.Max(1f, (float)patients.Count / 2f));
		Toast.Show(base.Title, string.Format("{0} {1}", Loc.T("job.level"), base.Level), new Col(80, 160, 255), string.Format("{0}: {1}", Loc.T("job.paramedic.go"), patients.Count));
	}

	private void Bleed(Ped ped, bool first = true)
	{
		if (first)
		{
			Function.Call(Hash.APPLY_PED_DAMAGE_PACK, ped, "BigHitByVehicle", 0f, 1f);
			Function.Call(Hash.APPLY_PED_DAMAGE_PACK, ped, "SCR_Dumpster", 0f, 1f);
		}
		Function.Call(Hash.REQUEST_ANIM_DICT, "combat@damage@writhe");
		if (Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, "combat@damage@writhe"))
		{
			Function.Call(Hash.TASK_PLAY_ANIM, ped, "combat@damage@writhe", "writhe_loop", 4f, -4f, -1, 1, 0f, false, false, false);
		}
		else
		{
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, ped, "WORLD_HUMAN_BUM_SLUMPED", 0, true);
		}
		if (first)
		{
			Vector3 position = ped.Position;
			Function.Call(Hash.ADD_DECAL, 1010, position.X, position.Y, position.Z - 0.9f, 0f, 0f, -1f, 0f, 1f, 0f, 1.6f, 1.6f, 0.35f, 0f, 0f, 1f, -1f, false, false, false);
		}
	}

	private Vector3 NearestHospital(Vector3 from)
	{
		return Hospitals.OrderBy((Vector3 h) => h.DistanceTo(from)).First();
	}

	protected override void OnTick(Ped p)
	{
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
		Vehicle amb = p.CurrentVehicle;
		if (patients.Any((Patient x) => !x.Delivered && (!x.Ped.Exists() || x.Ped.IsDead)))
		{
			Stop(Loc.T("job.paramedic.died"), fail: true);
			return;
		}
		int num = patients.Count((Patient x) => x.Aboard && !x.Delivered);
		int num2 = patients.Count((Patient x) => x.Delivered);
		if (GSSI.Ui.Ui.Time >= nextGroan)
		{
			nextGroan = GSSI.Ui.Ui.Time + 4f + (float)Rnd.NextDouble() * 4f;
			foreach (Patient item in patients.Where((Patient x) => !x.Delivered && x.Ped.Exists()))
			{
				if (!item.Aboard && !Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM, item.Ped, "combat@damage@writhe", "writhe_loop", 3))
				{
					Bleed(item.Ped, first: false);
				}
				if (item.Ped.Position.DistanceTo(p.Position) < 30f)
				{
					item.Ped.PlayAmbientSpeech("GENERIC_SHOCKED_HIGH");
				}
			}
		}
		if (amb != null && Eligible(amb))
		{
			float bodyHealth = amb.BodyHealth;
			if (lastBody >= 0f && bodyHealth < lastBody - 10f && num > 0)
			{
				base.EndsAt -= Math.Min(15f, (lastBody - bodyHealth) / 4f);
				if (GSSI.Ui.Ui.Time >= nextHurtToast)
				{
					nextHurtToast = GSSI.Ui.Ui.Time + 5f;
					Toast.Show(base.Title, Loc.T("job.paramedic.careful"), Theme.Accent, null, "careful");
				}
			}
			lastBody = bodyHealth;
		}
		base.Detail = string.Format("{0}: {1}/{2}   {3}: {4}/{5}", Loc.T("job.paramedic.aboard"), num, 3, Loc.T("job.paramedic.saved"), num2, patients.Count);
		if (num2 == patients.Count)
		{
			LevelDone(50 * base.Level * base.Level + 100 * patients.Count);
			base.EndsAt = 0f;
			nextLevelAt = GSSI.Ui.Ui.Time + 4f;
		}
		else
		{
			if (amb == null || !Eligible(amb))
			{
				return;
			}
			foreach (Patient item2 in patients.Where((Patient x) => x.Aboard && !x.Delivered && !x.Ped.IsInVehicle(amb) && !x.Ped.IsGettingIntoVehicle && x.Ped.Position.DistanceTo(amb.Position) > 25f))
			{
				item2.Aboard = false;
				item2.Blip = Blip(item2.Ped, 2, Loc.T("job.paramedic.patient"));
				num--;
			}
			foreach (Patient item3 in patients.Where((Patient x) => !x.Aboard && !x.Delivered))
			{
				SideJob.StopMarker(item3.Stop, 80, 220, 120);
				if (num < 3 && SideJob.StoppedFor(amb, item3.Stop, item3.Ped))
				{
					VehicleSeat? vehicleSeat = new VehicleSeat[3]
					{
						VehicleSeat.LeftRear,
						VehicleSeat.RightRear,
						VehicleSeat.Passenger
					}.Cast<VehicleSeat?>().FirstOrDefault((VehicleSeat? s) => (int)s.Value < amb.PassengerCapacity && amb.IsSeatFree(s.Value));
					if (!vehicleSeat.HasValue)
					{
						break;
					}
					Function.Call(Hash.CLEAR_PED_TASKS, item3.Ped);
					Function.Call(Hash.TASK_ENTER_VEHICLE, item3.Ped, amb, 20000, (int)vehicleSeat.Value, 2f, 1, 0);
					item3.Aboard = true;
					Unblip(item3.Blip);
					item3.Blip = 0;
					num++;
					base.EndsAt += 20f;
				}
			}
			Vector3 at = SideJob.RoadNear(NearestHospital(amb.Position));
			if (num > 0 && hospitalBlip == 0)
			{
				hospitalBlip = Blip(at, 1, Loc.T("job.paramedic.hospital"));
			}
			if (num == 0 && hospitalBlip != 0)
			{
				Unblip(hospitalBlip);
				hospitalBlip = 0;
			}
			if (num > 0)
			{
				SideJob.StopMarker(at, 230, 70, 80);
			}
			bool flag = patients.Where((Patient x) => x.Aboard && !x.Delivered).All((Patient x) => x.Ped.IsInVehicle(amb));
			bool num3 = num > 0 && flag && SideJob.StoppedAt(amb, at, 8f);
			base.Objective = ((num == 0) ? Loc.T("job.paramedic.pick") : ((num >= 3 || !patients.Any((Patient x) => !x.Aboard && !x.Delivered)) ? Loc.T("job.paramedic.drive") : Loc.T("job.paramedic.pickordrive")));
			if (!num3)
			{
				return;
			}
			int num4 = 0;
			foreach (Patient item4 in patients.Where((Patient x) => x.Aboard && !x.Delivered && x.Ped.Exists() && x.Ped.IsInVehicle(amb)).ToList())
			{
				item4.Delivered = true;
				num4++;
				Function.Call(Hash.TASK_LEAVE_VEHICLE, item4.Ped, amb, 0);
				Function.Call(Hash.TASK_WANDER_STANDARD, item4.Ped, 10f, 10);
			}
			Unblip(hospitalBlip);
			hospitalBlip = 0;
			if (num4 > 0 && patients.Any((Patient x) => !x.Delivered))
			{
				base.EndsAt += 30f * (float)num4;
				Toast.Show(base.Title, string.Format("+{0:0} {1}", 30f * (float)num4, Loc.T("hud.sec")), new Col(80, 160, 255), null, "medtime");
			}
		}
	}
}
