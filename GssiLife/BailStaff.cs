using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class BailStaff
{
	private enum Duty
	{
		AtPost,
		Leaving,
		Away,
		Returning
	}

	private readonly Ped[] staff = new Ped[3];

	private readonly Duty[] duties = new Duty[3];

	private readonly int[] deadlines = new int[3];

	private static readonly Vector3[] Spots = new Vector3[3]
	{
		new Vector3(-2.7f, 0.9f, 0f),
		new Vector3(2.8f, -1f, 0f),
		new Vector3(3.8f, 1f, 0f)
	};

	private int nextCheck;

	internal void Tick(PlayerState state, BusinessState office, int hired, Vector3 probe, Vector3 exit, int interior)
	{
		int gameTime = Game.GameTime;
		if (gameTime < nextCheck)
		{
			return;
		}
		nextCheck = gameTime + 2000;
		bool flag = state.Data.ContainsKey(office.Id + ".agentsMs");
		for (int i = 0; i < staff.Length; i++)
		{
			if (i > hired)
			{
				PropertyStaff.Delete(ref staff[i]);
				duties[i] = Duty.AtPost;
				continue;
			}
			Vector3 vector = probe + Spots[i];
			bool flag2 = i > 0 && flag;
			Ped ped = staff[i];
			if (ped != null && ped.Exists() && !ped.IsDead)
			{
				if (flag2)
				{
					if (duties[i] != Duty.Leaving)
					{
						Walk(i, exit, Duty.Leaving);
					}
					else if (Arrived(i, exit, gameTime))
					{
						PropertyStaff.Delete(ref staff[i]);
						duties[i] = Duty.Away;
					}
				}
				else if (duties[i] == Duty.Leaving)
				{
					Walk(i, vector, Duty.Returning);
				}
				else if (duties[i] == Duty.Returning && Arrived(i, vector, gameTime))
				{
					duties[i] = Duty.AtPost;
					ped.Task.ClearAll();
					ped.Task.StartScenarioInPlace("WORLD_HUMAN_STAND_IMPATIENT");
				}
				continue;
			}
			PropertyStaff.Delete(ref staff[i]);
			if (flag2)
			{
				duties[i] = Duty.Away;
				continue;
			}
			bool flag3 = duties[i] == Duty.Away;
			Vector3 point = (flag3 ? exit : vector);
			if (Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, point.X, point.Y, point.Z + 1f) != interior)
			{
				if (!flag3 || Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, vector.X, vector.Y, vector.Z + 1f) != interior)
				{
					continue;
				}
				flag3 = false;
				point = vector;
			}
			if (i == 0)
			{
				BusinessKit.PurgeModelNear("ig_jenette", point, 50f, staff);
			}
			staff[i] = PropertyStaff.Spawn((i == 0) ? "ig_jenette" : "s_m_y_baywatch_01", (i == 0) ? "a_f_y_business_02" : "s_m_m_security_01", point, (i == 0) ? 270f : 90f, (i == 0) ? "WORLD_HUMAN_CLIPBOARD" : "WORLD_HUMAN_STAND_IMPATIENT");
			if (!(staff[i] == null))
			{
				if (flag3)
				{
					Walk(i, vector, Duty.Returning);
				}
				else
				{
					duties[i] = Duty.AtPost;
				}
			}
		}
	}

	private bool Arrived(int slot, Vector3 point, int now)
	{
		return now >= deadlines[slot] || staff[slot].Position.DistanceTo(point) < 1.5f;
	}

	private void Walk(int slot, Vector3 point, Duty duty)
	{
		duties[slot] = duty;
		deadlines[slot] = Game.GameTime + 15000;
		staff[slot].Task.ClearAll();
		Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, staff[slot], point.X, point.Y, point.Z, 1f, 15000, 0.8f, false, 90f);
	}

	internal void Clear()
	{
		for (int i = 0; i < staff.Length; i++)
		{
			PropertyStaff.Delete(ref staff[i]);
		}
		Array.Clear(duties, 0, duties.Length);
		nextCheck = 0;
	}
}
