using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal static class Interiors
{
	internal static int Wait(Vector3 c, int ms = 6000)
	{
		int until = Game.GameTime + ms;
		int id = 0;
		while (true)
		{
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, c.X, c.Y, c.Z);
			id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, c.X, c.Y, c.Z);
			if (id != 0 || Game.GameTime >= until) break;
			Script.Wait(100);
		}
		if (id == 0) GssiLog.Write("interior still missing at " + c);
		return id;
	}
}
