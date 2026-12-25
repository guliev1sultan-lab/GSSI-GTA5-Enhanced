using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Jobs;

public class Firefighter : SideJob
{
	private class Site
	{
		public Vector3 Pos;

		public Vehicle Car;

		public Ped Victim;

		public readonly List<int> Fires = new List<int>();

		public bool Lit;

		public bool Out;

		public int Blip;
	}

	private static readonly string[] Cars = new string[10] { "asea", "emperor", "premier", "ingot", "stanier", "primo", "regina", "tornado", "blista", "dilettante" };

	private static readonly string[] People = new string[4] { "a_m_y_genstreet_01", "a_m_m_salton_01", "a_f_y_tourist_01", "a_m_y_hipster_01" };

	private readonly List<Site> sites = new List<Site>();

	private float nextLevelAt;

	public override string Id => "firefighter";

	public Firefighter(SideJobs m)
		: base(m)
	{
	}

	public override bool Eligible(Vehicle v)
	{
		return SideJob.ModelIs(v, "firetruk");
	}

	protected override void OnStart()
	{
		NewLevel();
	}

	private void NewLevel()
	{
		ClearFires();
		sites.Clear();
		Ped p = Game.Player.Character;
		int num = Math.Min(4, 1 + base.Level / 4);
		float num2 = Math.Min(1100f, 250f + (float)base.Level * 50f);
		for (int i = 0; i < num; i++)
		{
			if (!RoadSpot(p.Position, num2 * 0.6f, num2, out var pos, out var heading))
			{
				continue;
			}
			Vehicle vehicle = SpawnVehicle(Cars[Rnd.Next(Cars.Length)], pos, heading);
			if (vehicle == null)
			{
				continue;
			}
			Function.Call(Hash.SET_ENTITY_PROOFS, vehicle, false, false, true, false, false, false, false, false);
			vehicle.IsEngineRunning = false;
			Site site = new Site
			{
				Pos = vehicle.Position,
				Car = vehicle
			};
			if (base.Level >= 3)
			{
				site.Victim = SpawnPed(People[Rnd.Next(People.Length)], vehicle.Position + vehicle.RightVector * 3f);
				if (site.Victim != null)
				{
					site.Victim.IsInvincible = true;
					Function.Call(Hash.TASK_COWER, site.Victim, -1);
				}
			}
			site.Blip = Blip(vehicle, 1, Loc.T("job.firefighter.fire"));
			sites.Add(site);
		}
		if (sites.Count == 0)
		{
			Stop(Loc.T("pw.noroad"), fail: true);
			return;
		}
		base.EndsAt = GSSI.Ui.Ui.Time + 70f + sites.Max((Site s) => s.Pos.DistanceTo(p.Position)) / 7f + (float)sites.Count * 25f;
		Toast.Show(base.Title, string.Format("{0} {1}", Loc.T("job.level"), base.Level), new Col(80, 160, 255), string.Format("{0}: {1}", Loc.T("job.firefighter.go"), sites.Count));
	}

	private void Light(Site s)
	{
		s.Lit = true;
		Function.Call(Hash.START_ENTITY_FIRE, s.Car);
		for (int i = 0; i < 3; i++)
		{
			Vector3 vector = s.Pos + new Vector3((float)(Rnd.NextDouble() - 0.5) * 4f, (float)(Rnd.NextDouble() - 0.5) * 4f, -0.4f);
			s.Fires.Add(Function.Call<int>(Hash.START_SCRIPT_FIRE, vector.X, vector.Y, vector.Z, 12, false));
		}
		if (s.Victim != null && s.Victim.Exists())
		{
			Function.Call(Hash.START_ENTITY_FIRE, s.Victim);
		}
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
		foreach (Site item in sites.Where((Site s) => !s.Out))
		{
			float num = item.Pos.DistanceTo(p.Position);
			if (!item.Lit)
			{
				if (num < 160f)
				{
					Light(item);
				}
			}
			else
			{
				if (num > 70f)
				{
					continue;
				}
				bool num2 = item.Car != null && item.Car.Exists() && Function.Call<bool>(Hash.IS_ENTITY_ON_FIRE, item.Car);
				bool flag = item.Victim != null && item.Victim.Exists() && Function.Call<bool>(Hash.IS_ENTITY_ON_FIRE, item.Victim);
				int num3 = Function.Call<int>(Hash.GET_NUMBER_OF_FIRES_IN_RANGE, item.Pos.X, item.Pos.Y, item.Pos.Z, 7f);
				if (!(num2 || flag) && num3 <= 0)
				{
					item.Out = true;
					Unblip(item.Blip);
					if (item.Victim != null && item.Victim.Exists())
					{
						item.Victim.IsInvincible = false;
						Function.Call(Hash.TASK_WANDER_STANDARD, item.Victim, 10f, 10);
					}
					Gfx_Ok();
				}
			}
		}
		int num4 = sites.Count((Site s) => s.Out);
		base.Objective = string.Format("{0}: {1}/{2}", Loc.T("job.firefighter.put"), num4, sites.Count);
		base.Detail = null;
		if (num4 >= sites.Count)
		{
			LevelDone(50 * base.Level * base.Level);
			ClearFires();
			base.EndsAt = 0f;
			nextLevelAt = GSSI.Ui.Ui.Time + 4f;
		}
	}

	private static void Gfx_Ok()
	{
		Gfx.Sound("CHECKPOINT_NORMAL", "HUD_MINI_GAME_SOUNDSET");
	}

	private void ClearFires()
	{
		foreach (Site site in sites)
		{
			foreach (int fire in site.Fires)
			{
				Function.Call(Hash.REMOVE_SCRIPT_FIRE, fire);
			}
			site.Fires.Clear();
			if (site.Car != null && site.Car.Exists())
			{
				Function.Call(Hash.STOP_ENTITY_FIRE, site.Car);
			}
		}
	}

	protected override void OnStop()
	{
		ClearFires();
	}
}
