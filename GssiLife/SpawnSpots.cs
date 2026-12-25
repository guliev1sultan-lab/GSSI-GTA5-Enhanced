using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal static class SpawnSpots
{
	internal static bool InClosedInterior(Ped me)
	{
		if (me == null || !me.Exists())
		{
			return false;
		}
		if (Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me) == 0)
		{
			return false;
		}
		return OfficeWorld.CarPadIndex(me.Position) < 0;
	}

	internal static Vector3 Car(Vector3 near, out float heading)
	{
		Vector3? vector = OfficeWorld.CarPad(near, out heading);
		if (vector.HasValue)
		{
			return vector.Value;
		}
		OutputArgument outputArgument = new OutputArgument();
		OutputArgument outputArgument2 = new OutputArgument();
		if (Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, near.X, near.Y, near.Z, outputArgument, outputArgument2, 1, 3f, 0))
		{
			Vector3 result = outputArgument.GetResult<Vector3>();
			if (result.DistanceTo(near) < 80f)
			{
				heading = outputArgument2.GetResult<float>();
				return result;
			}
		}
		heading = 0f;
		return World.GetNextPositionOnStreet(near);
	}

	internal static Vector3 Heli(Vector3 near)
	{
		Vector3? vector = OfficeWorld.RoofPad(near);
		if (vector.HasValue)
		{
			return vector.Value;
		}
		Function.Call(Hash.REQUEST_COLLISION_AT_COORD, near.X, near.Y, near.Z);
		Func<float, float, float> func = delegate(float x, float y)
		{
			OutputArgument outputArgument = new OutputArgument();
			return Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x, y, near.Z + 120f, outputArgument, false, false) ? outputArgument.GetResult<float>() : (-1000f);
		};
		Vector3 vector2 = Vector3.Zero;
		float num = float.MaxValue;
		for (float num2 = -70f; num2 <= 70f; num2 += 5f)
		{
			for (float num3 = -70f; num3 <= 70f; num3 += 5f)
			{
				float num4 = near.X + num2;
				float num5 = near.Y + num3;
				float num6 = (float)Math.Sqrt(num2 * num2 + num3 * num3);
				if (!(num6 < 8f) && !(num6 >= num))
				{
					float num7 = func(num4, num5);
					if (!(num7 < -500f) && !Function.Call<bool>(Hash.GET_WATER_HEIGHT, num4, num5, num7 + 1f, new OutputArgument()) && Math.Abs(func(num4 + 4f, num5) - num7) < 0.4f && Math.Abs(func(num4 - 4f, num5) - num7) < 0.4f && Math.Abs(func(num4, num5 + 4f) - num7) < 0.4f && Math.Abs(func(num4, num5 - 4f) - num7) < 0.4f)
					{
						vector2 = new Vector3(num4, num5, num7 + 0.6f);
						num = num6;
					}
				}
			}
		}
		if (num < float.MaxValue)
		{
			GssiLog.Write("spawn: heli spot " + vector2);
			return vector2;
		}
		float heading;
		Vector3 vector3 = Car(near, out heading);
		GssiLog.Write("spawn: no flat heli spot, using road " + vector3);
		return vector3 + new Vector3(0f, 0f, 1f);
	}
}
