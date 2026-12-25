using System;
using GTA;
using GTA.Native;

namespace GssiLife;

internal static class TextInput
{
	private static Action<string> done;
	private static string current;
	private static int max;
	private static int openAt = -1;
	private static bool open;

	internal static bool Active => done != null;

	internal static void Ask(string text, int maxLength, Action<string> onDone)
	{
		done = onDone;
		current = text ?? "";
		max = maxLength;
		open = false;
		openAt = Game.GameTime + 300;
	}

	internal static void Tick()
	{
		if (done == null) return;
		if (!open)
		{
			if (Game.GameTime < openAt) return;
			Function.Call(Hash.DISPLAY_ONSCREEN_KEYBOARD, 0, "FMMC_KEY_TIP8", "", current, "", "", "", max);
			open = true;
			return;
		}
		int st = Function.Call<int>(Hash.UPDATE_ONSCREEN_KEYBOARD);
		if (st == 0) return;
		Action<string> cb = done;
		done = null;
		open = false;
		string res = st == 1 ? Function.Call<string>(Hash.GET_ONSCREEN_KEYBOARD_RESULT) : null;
		GssiLog.Write("text input: state " + st + " '" + res + "'");
		try { cb(string.IsNullOrWhiteSpace(res) ? null : res.Trim()); }
		catch (Exception ex) { GssiLog.Write("text input: " + ex.Message); }
	}
}
