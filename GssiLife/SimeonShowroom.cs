using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GssiLife;

public sealed class SimeonShowroomScript : Script
{
	private static readonly Vector3 Centre = new Vector3(-43.5f, -1098.5f, 26.42f);
	private static readonly string[] IplOn = { "v_carshowroom", "shr_int", "hei_showroom_open", "shutter_open", "csr_beforeMission" };
	private static readonly string[] IplOff = { "fakeint", "shutter_closed", "csr_afterMissionA", "csr_afterMissionB", "csr_inMission", "carshowroom_broken", "carshowroom_boarded" };
	private static readonly float[][] StaffSpots = { new[] { -56.2f, -1098.6f, 26.42f, 25f }, new[] { -42.8f, -1099.9f, 26.42f, 160f } };

	internal static bool HallUp;
	internal static readonly Vector3 HallCentre = Centre;
	private readonly List<Ped> staff = new List<Ped>();
	private bool world, filled;
	private int next, interior;

	public SimeonShowroomScript()
	{
		Tick += (s, e) => { try { Step(); } catch (Exception ex) { GssiLog.Write("showroom: " + ex.Message); } };
		Aborted += (s, e) => Clear();
		Interval = 500;
	}

	private void Step()
	{
		if (Game.IsLoading || Game.GameTime < next) return;
		next = Game.GameTime + 1500;
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;
		if (Function.Call<bool>(Hash.GET_MISSION_FLAG)) { if (filled) Clear(); return; }
		float d = me.Position.DistanceTo(Centre);
		if (d > 260f) { if (filled) Clear(); world = false; return; }
		if (d > 180f) return;
		if (!world)
		{
			world = true;
			foreach (string i in IplOff) if (Function.Call<bool>(Hash.IS_IPL_ACTIVE, i)) { Function.Call(Hash.REMOVE_IPL, i); GssiLog.Write("showroom: убрана заглушка " + i); }
			foreach (string i in IplOn) if (!Function.Call<bool>(Hash.IS_IPL_ACTIVE, i)) { Function.Call(Hash.REQUEST_IPL, i); GssiLog.Write("showroom: включено " + i); }
		}
		if (interior == 0)
		{
			interior = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, Centre.X, Centre.Y, Centre.Z);
			if (interior != 0)
			{
				BusinessKit.EnableOnce(interior, Centre);
				GssiLog.Write("showroom: зал id=" + interior + " готов=" + Function.Call<bool>(Hash.IS_INTERIOR_READY, interior));
			}
		}
		else BusinessKit.Pin(interior, Centre, "showroom");
		if (filled || d > 120f) return;
		if (interior != 0 && !Function.Call<bool>(Hash.IS_INTERIOR_READY, interior)) return;
		filled = true;
		HallUp = true;
		string[] pm = { "a_m_y_business_02", "a_f_y_business_01" };
		for (int i = 0; i < StaffSpots.Length; i++)
		{
			float[] c = StaffSpots[i];
			Model m = new Model(pm[i]);
			if (!m.IsInCdImage || !m.Request(1500)) continue;
			Ped p = World.CreatePed(m, new Vector3(c[0], c[1], c[2]), c[3]);
			m.MarkAsNoLongerNeeded();
			if (p == null) continue;
			p.BlockPermanentEvents = true;
			p.RelationshipGroup = me.RelationshipGroup;
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, p.Handle, i == 0 ? "WORLD_HUMAN_CLIPBOARD" : "WORLD_HUMAN_STAND_IMPATIENT", 0, true);
			staff.Add(p);
		}
		GssiLog.Write("showroom: зал готов, продавцов " + staff.Count);
	}

	private void Clear()
	{
		HallUp = false;
		foreach (Ped p in staff) { try { if (p != null && p.Exists()) p.Delete(); } catch { } }
		staff.Clear(); filled = false; interior = 0;
	}
}
