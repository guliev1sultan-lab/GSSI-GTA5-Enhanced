using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal static class SafeMove
{

	internal static bool Exit(Ped me, Vector3 to, float heading = -1f)
	{
		if (me == null || !me.Exists() || me.IsDead) return false;
		try { if (BusinessKit.MoveSafe(me, to, heading, false)) return true; } catch (Exception ex) { GssiLog.Write("safe move: " + ex.Message); }
		if (!me.Exists() || me.IsDead) return false;
		bool loaded = false;
		try
		{
			me.IsPositionFrozen = true;
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, to.X, to.Y, to.Z);
			me.Position = to;
			if (heading >= 0f) me.Heading = heading;
			int until = Game.GameTime + 6000;
			while (Game.GameTime < until)
			{
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, to.X, to.Y, to.Z);
				if (Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me)) { loaded = true; break; }
				Script.Wait(50);
			}
		}
		finally { if (me.Exists()) me.IsPositionFrozen = false; }
		GssiLog.Write("safe move: forced to " + to + ", collision " + (loaded ? "loaded" : "NOT loaded"));
		return true;
	}

	internal static void PlaceVehicle(Vehicle v, Vector3 to, float heading = -1f)
	{
		if (v == null || !v.Exists()) return;
		try
		{
			Function.Call(Hash.SET_ENTITY_COLLISION, v.Handle, true, true);
			v.IsPositionFrozen = true;
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, to.X, to.Y, to.Z);
			v.Position = to;
			if (heading >= 0f) v.Heading = heading;
			int until = Game.GameTime + 5000;
			while (Game.GameTime < until && !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, v.Handle))
			{
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, to.X, to.Y, to.Z);
				Script.Wait(0);
			}
		}
		finally { if (v.Exists()) v.IsPositionFrozen = false; }
		if (v.Exists())
		{
			Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v.Handle, 5f);
			v.Velocity = Vector3.Zero;
		}
	}
}
