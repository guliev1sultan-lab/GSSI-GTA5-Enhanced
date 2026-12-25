using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal static class EntranceGuards
{
	private static readonly Dictionary<string, List<Ped>> guards = new Dictionary<string, List<Ped>>();
	private static int nextAt;

	internal static void Tick(PlayerState s)
	{
		if (s == null || Game.GameTime < nextAt) return;
		nextAt = Game.GameTime + 2000;
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;
		var near = new HashSet<string>();
		foreach (BusinessState b in s.Businesses.Values.Where(x => x.Owned && x.Location >= 0))
		{
			if (!GangLink.PositionOf(b.Category, b.Location, out Vector3 door)) continue;
			if (me.Position.DistanceTo(door) > 150f) continue;
			near.Add(b.Id);
			if (guards.TryGetValue(b.Id, out var list) && list.All(g => g.Exists() && !g.IsDead)) continue;
			if (list != null) foreach (Ped g in list) if (g.Exists()) g.Delete();
			guards[b.Id] = Spawn(door, EntranceBook.Heading(b.Category, b.Location));
		}
		foreach (string id in guards.Keys.ToList())
		{
			if (near.Contains(id)) continue;
			foreach (Ped g in guards[id]) if (g.Exists()) g.Delete();
			guards.Remove(id);
		}
	}

	private static List<Ped> Spawn(Vector3 door, float enterHeading)
	{
		var list = new List<Ped>();
		Model m = new Model("s_m_m_highsec_01");
		if (!m.Request(3000)) return list;
		Vector3 outward;
		if (!float.IsNaN(enterHeading))
		{
			double r = (enterHeading + 180.0) * Math.PI / 180.0;
			outward = new Vector3((float)-Math.Sin(r), (float)Math.Cos(r), 0f);
		}
		else
		{
			Vector3 street = World.GetNextPositionOnStreet(door);
			outward = street - door; outward.Z = 0f;
			if (outward.Length() < 0.5f) outward = new Vector3(0f, 1f, 0f);
			outward.Normalize();
		}
		Vector3 side = new Vector3(-outward.Y, outward.X, 0f);
		float heading = (float)(Math.Atan2(-outward.X, outward.Y) * 180.0 / Math.PI);
		float dist = StandOff(door, outward, out string how);
		var used = new List<Vector3>();
		foreach (float k in new[] { -1.8f, 1.8f })
		{
			Vector3 want = door + outward * dist + side * k;
			want = ExteriorData2.AvoidVehicleLane(want, door, side, k);
			Vector3 p = SafeSpot(want, door, used);
			used.Add(p);
			Ped g = World.CreatePed(m, p, heading);
			if (g == null) continue;
			g.IsPersistent = true;
			g.Weapons.Give(WeaponHash.CarbineRifle, 600, true, true);
			g.Armor = 100;
			g.RelationshipGroup = Game.Player.Character.RelationshipGroup;
			Function.Call(Hash.SET_PED_COMBAT_ABILITY, g, 2);
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, g, "WORLD_HUMAN_GUARD_STAND", 0, true);
			list.Add(g);
		}
		GssiLog.Write("entrance guards: door " + door + " h" + (float.IsNaN(enterHeading) ? "?" : enterHeading.ToString("0")) + " " + how + " -> " + string.Join(" ", used));
		m.MarkAsNoLongerNeeded();
		return list;
	}

	private static float Ground(float x, float y, float from)
	{
		OutputArgument gz = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x, y, from, gz, false, false)) return float.NaN;
		return gz.GetResult<float>();
	}

	private static float StandOff(Vector3 door, Vector3 outward, out string how)
	{
		how = "flat";

		float top = door.Z + 1.2f;
		float doorG = Ground(door.X, door.Y, top);
		if (float.IsNaN(doorG) || doorG > door.Z + 0.3f) doorG = door.Z - 1f;
		const float step = 0.5f;
		var g = new List<float>();
		for (float d = 0.5f; d <= 9.01f; d += step)
		{
			Vector3 p = door + outward * d;

			g.Add(Ground(p.X, p.Y, top + d * 0.6f));
		}
		int steps = -1;
		for (int i = 0; i < g.Count; i++)
		{
			if (!float.IsNaN(g[i]) && Math.Abs(g[i] - doorG) > 0.45f) { steps = i; break; }
			if ((i + 1) * step > 4f) break;
		}
		if (steps < 0) return 1.6f;

		for (int i = steps; i + 2 < g.Count; i++)
		{
			if (float.IsNaN(g[i]) || float.IsNaN(g[i + 1]) || float.IsNaN(g[i + 2])) continue;
			if (Math.Abs(g[i + 1] - g[i]) < 0.15f && Math.Abs(g[i + 2] - g[i]) < 0.15f)
			{
				float d = (i + 1) * step + 0.6f;
				how = "stairs " + (g[i] - doorG).ToString("0.0") + "m, foot at " + ((i + 1) * step).ToString("0.0") + "m";
				return d;
			}
		}
		how = "stairs, no flat ground";
		return 1.6f;
	}

	private static Vector3 SafeSpot(Vector3 want, Vector3 door, List<Vector3> used)
	{

		float g = Ground(want.X, want.Y, Math.Max(want.Z, door.Z) + 1.2f);
		bool hasG = !float.IsNaN(g) && Math.Abs(g - (door.Z - 1f)) < 6f;

		Vector3 safe = World.GetSafeCoordForPed(want, false, 16);
		bool ok = safe != Vector3.Zero && safe.DistanceTo2D(want) < 1.5f && used.All(u => u.DistanceTo(safe) > 1.2f)
			&& (hasG ? Math.Abs(safe.Z - 1f - g) < 0.5f : Math.Abs(safe.Z - door.Z) < 2.5f);
		if (ok) return safe;
		if (hasG) want.Z = g + 1f;
		return want;
	}

	internal static void Cleanup()
	{
		foreach (var l in guards.Values) foreach (Ped g in l) if (g.Exists()) g.Delete();
		guards.Clear();
	}
}
