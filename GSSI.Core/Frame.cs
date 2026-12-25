using System;
using GTA;
using GTA.Native;

namespace GSSI.Core;

public static class Frame
{
	public static Action DuringWait;

	private static int lastFrame = -1;

	private static bool inside;

	public static void Yield()
	{
		Busy();
		Script.Yield();
		Busy();
	}

	public static void Wait(int ms)
	{
		DateTime dateTime = DateTime.UtcNow.AddMilliseconds(ms);
		do
		{
			Yield();
		}
		while (DateTime.UtcNow < dateTime);
	}

	private static void Busy()
	{
		int num = Function.Call<int>(Hash.GET_FRAME_COUNT);
		if (num == lastFrame || inside)
		{
			return;
		}
		lastFrame = num;
		inside = true;
		try
		{
			DuringWait?.Invoke();
		}
		catch (Exception ex)
		{
			Log.Write("Frame wait: " + ex.Message);
		}
		finally
		{
			inside = false;
		}
	}
}
