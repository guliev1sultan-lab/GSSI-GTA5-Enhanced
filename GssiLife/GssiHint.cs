using System.Collections.Generic;
using System.Text.RegularExpressions;
using GTA;

internal static class GssiHint
{
	private const int ShowMs = 2000;
	private const int GoneMs = 1500;
	private static readonly Dictionary<string, int> started = new Dictionary<string, int>();
	private static readonly Dictionary<string, int> seen = new Dictionary<string, int>();
	private static readonly Regex digits = new Regex("[0-9$.,:%\\s]+");
	private static int pruneAt;

	private static int menuSeen;
	private static string menuLast;

	internal static bool MenuOpen { get { return menuLast != null && Game.GameTime - menuSeen < 300; } }
	internal static bool ModWindowOpen { get { return MenuOpen || GssiLife.LaptopExtras.WindowOpen || GssiLife.LaptopApps.Visible; } }

	internal static int OtherAt;
	internal static bool Mine;

	internal static void Menu(string text)
	{
		if (string.IsNullOrEmpty(text)) return;
		if (!Mine) OtherAt = GTA.Game.GameTime;
		int now = Game.GameTime;
		bool fresh = now - menuSeen > 500 || menuLast == null;
		menuSeen = now;
		menuLast = text;

		GTA.Native.Function.Call((GTA.Native.Hash)0xD46923FC481CA285UL);
		if (fresh) GTA.Audio.PlaySoundFrontend("SELECT", "HUD_FRONTEND_DEFAULT_SOUNDSET");
		string[] lines = text.Split(new[] { "~n~" }, System.StringSplitOptions.None);
		const float x = 0.015f, y = 0.30f, w = 0.30f, lh = 0.032f;
		float h = lines.Length * lh + 0.016f;
		GTA.Native.Function.Call(GTA.Native.Hash.DRAW_RECT, x + w / 2f, y + h / 2f, w, h, 0, 0, 0, 190);
		GTA.Native.Function.Call(GTA.Native.Hash.DRAW_RECT, x + w / 2f, y + 0.002f, w, 0.004f, 242, 179, 76, 230);
		for (int i = 0; i < lines.Length; i++)
		{
			GTA.Native.Function.Call(GTA.Native.Hash.SET_TEXT_FONT, 0);
			GTA.Native.Function.Call(GTA.Native.Hash.SET_TEXT_SCALE, 0.0f, 0.36f);
			GTA.Native.Function.Call(GTA.Native.Hash.SET_TEXT_COLOUR, 255, 255, 255, 255);
			GTA.Native.Function.Call(GTA.Native.Hash.SET_TEXT_WRAP, x, x + w - 0.008f);
			GTA.Native.Function.Call(GTA.Native.Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, "STRING");
			string line = lines[i];
			for (int k = 0; k < line.Length; k += 90)
				GTA.Native.Function.Call(GTA.Native.Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, line.Substring(k, System.Math.Min(90, line.Length - k)));
			GTA.Native.Function.Call(GTA.Native.Hash.END_TEXT_COMMAND_DISPLAY_TEXT, x + 0.008f, y + 0.008f + i * lh, 0);
		}
	}

	internal static void Frame(string text, bool beep = true)
	{
		if (string.IsNullOrEmpty(text)) return;
		if (!Mine) OtherAt = GTA.Game.GameTime;
		int now = Game.GameTime;

		string key = digits.Replace(text, "");
		bool fresh = !seen.TryGetValue(key, out int last) || now - last > GoneMs;
		seen[key] = now;
		if (fresh) started[key] = now;
		int age = now - started[key];
		if (age < ShowMs)
		{
			GTA.UI.Screen.ShowHelpTextThisFrame(text, fresh);
		}
		if (now > pruneAt)
		{
			pruneAt = now + 10000;
			var old = new List<string>();
			foreach (var kv in seen) if (now - kv.Value > 10000) old.Add(kv.Key);
			foreach (string k in old) { seen.Remove(k); started.Remove(k); }
		}
	}
}
