using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Ui;

namespace GSSI.Core;

public static class Spawn
{
	private static float lastCountAt = -100f;

	private static string lastCounts = "";

	public static bool Known(Model m)
	{
		if (m.Hash != 0 && Function.Call<bool>(Hash.IS_MODEL_IN_CDIMAGE, m.Hash))
		{
			return Function.Call<bool>(Hash.IS_MODEL_VALID, m.Hash);
		}
		return false;
	}

	public static bool Load(Model m, int timeoutMs = 1000, string why = null)
	{
		if (Function.Call<bool>(Hash.HAS_MODEL_LOADED, m.Hash))
		{
			return true;
		}
		if (!Known(m))
		{
			Fail(why, m, "the game doesn't know this model");
			return false;
		}
		DateTime dateTime = DateTime.UtcNow.AddMilliseconds(timeoutMs);
		while (!Function.Call<bool>(Hash.HAS_MODEL_LOADED, m.Hash))
		{
			Function.Call(Hash.REQUEST_MODEL, m.Hash);
			if (DateTime.UtcNow > dateTime)
			{
				Function.Call(Hash.SET_MODEL_AS_NO_LONGER_NEEDED, m.Hash);
				Fail(why, m, $"model didn't load in {timeoutMs} ms");
				return false;
			}
			Frame.Yield();
		}
		return true;
	}

	public static Ped Ped(Model m, Vector3 pos, float heading = 0f, string why = null)
	{
		if (!Load(m, 1000, why ?? "ped"))
		{
			return null;
		}
		int num = Function.Call<int>(Hash.CREATE_PED, 26, m.Hash, pos.X, pos.Y, pos.Z, heading, false, false);
		if (num == 0)
		{
			Fail(why ?? "ped", m, "the game refused to create the ped");
			return null;
		}
		return (Ped)Entity.FromHandle(num);
	}

	public static Ped PedOnSeat(Vehicle v, VehicleSeat seat, Model m, string why = null)
	{
		if (v == null || !v.Exists() || !Load(m, 1000, why ?? "ped in vehicle"))
		{
			return null;
		}
		int num = Function.Call<int>(Hash.CREATE_PED_INSIDE_VEHICLE, v.Handle, 26, m.Hash, (int)seat, false, false);
		if (num == 0)
		{
			Fail(why ?? "ped in vehicle", m, "the game refused to create the ped");
			return null;
		}
		return (Ped)Entity.FromHandle(num);
	}

	public static Vehicle Vehicle(Model m, Vector3 pos, float heading = 0f, string why = null)
	{
		if (!Load(m, 1000, why ?? "vehicle"))
		{
			return null;
		}

		if (Busy(pos))
		{
			bool found = false;
			for (int n = 1; n <= 16 && !found; n++)
			{
				OutputArgument op = new OutputArgument(), oh = new OutputArgument(), ol = new OutputArgument();
				if (!Function.Call<bool>(Hash.GET_NTH_CLOSEST_VEHICLE_NODE_WITH_HEADING, pos.X, pos.Y, pos.Z, n, op, oh, ol, 1, 3f, 0f)) continue;
				Vector3 c = op.GetResult<Vector3>();
				if (c.DistanceTo(pos) > 70f || Busy(c)) continue;
				pos = c + new Vector3(0f, 0f, 0.5f);
				heading = oh.GetResult<float>();
				found = true;
			}
			if (!found)
			{
				return null;
			}
		}
		int num = Function.Call<int>(Hash.CREATE_VEHICLE, m.Hash, pos.X, pos.Y, pos.Z, heading, false, false, false);
		if (num == 0)
		{
			Fail(why ?? "vehicle", m, "the game refused to create the vehicle");
			return null;
		}
		return (Vehicle)Entity.FromHandle(num);
	}

	private static bool Busy(Vector3 p)
	{
		foreach (Vehicle v in World.GetNearbyVehicles(p, 6.5f))
		{
			if (v != null && v.Exists()) return true;
		}
		return false;
	}

	public static Prop Prop(Model m, Vector3 pos, bool dynamic, bool placeOnGround, string why = null)
	{
		if (!Load(m, 1000, why ?? "prop"))
		{
			return null;
		}
		int num = Function.Call<int>(Hash.CREATE_OBJECT, m.Hash, pos.X, pos.Y, pos.Z, true, true, dynamic);
		if (num == 0)
		{
			Fail(why ?? "prop", m, "the game refused to create the object");
			return null;
		}
		if (placeOnGround)
		{
			Function.Call(Hash.PLACE_OBJECT_ON_GROUND_PROPERLY, num);
		}
		return (Prop)Entity.FromHandle(num);
	}

	private static void Fail(string why, Model m, string reason)
	{
		float time = GSSI.Ui.Ui.Time;
		if (time - lastCountAt > 5f)
		{
			lastCountAt = time;
			try
			{
				lastCounts = $"peds {World.GetAllPeds().Length}, vehicles {World.GetAllVehicles().Length}, props {World.GetAllProps().Length}";
			}
			catch
			{
				lastCounts = "?";
			}
		}
		Log.Write(string.Format("Spawn failed ({0}): model 0x{1:X8} - {2}. World: {3}.", why ?? "?", (uint)m.Hash, reason, lastCounts));
	}
}
