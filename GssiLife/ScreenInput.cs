using System.Collections.Generic;
using GTA;
using GTA.Native;

namespace GssiLife;

internal static class ScreenInput
{
	private static readonly Dictionary<int, int> lastY = new Dictionary<int, int>();

	private static bool Held(int c)
	{
		return Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 2, c) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, c);
	}

	internal static void Wheel(Scaleform movie)
	{
		if (movie != null)
		{
			bool flag = Held(242);
			bool flag2 = Held(241);
			int num = (flag ? 254 : ((!flag2) ? 127 : 0));
			if (!lastY.TryGetValue(movie.Handle, out var value))
			{
				value = 127;
			}
			if (num != 127 || value != 127)
			{
				movie.CallFunction("SET_ANALOG_STICK_INPUT", false, 127, num, flag || flag2);
				lastY[movie.Handle] = num;
			}
		}
	}
}
