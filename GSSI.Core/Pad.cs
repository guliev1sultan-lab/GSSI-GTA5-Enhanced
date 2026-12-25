using System;
using System.Collections.Generic;
using System.Windows.Forms;
using GTA.Native;
using GSSI.Ui;

namespace GSSI.Core;

public static class Pad
{
	private static readonly Hash UsingKeyboard = Hash.IS_USING_KEYBOARD_AND_MOUSE;

	public const int Up = 188;

	public const int Down = 187;

	public const int Left = 189;

	public const int Right = 190;

	public const int A = 201;

	public const int B = 202;

	public const int X = 203;

	public const int Y = 204;

	public const int LB = 205;

	public const int RB = 206;

	private static readonly Dictionary<int, float> repeatAt = new Dictionary<int, float>();

	private static readonly int[] Shadowed = new int[25]
	{
		19, 20, 27, 51, 52, 74, 80, 81, 82, 83,
		84, 85, 45, 22, 23, 75, 140, 141, 142, 172,
		173, 174, 175, 176, 177
	};

	public static string MenuKey = "F3";

	public static string InventoryKey = "I";

	public static string UnloadKey = "G";

	public static string GraffitiKey = "K";

	public static string PossessKey = "J";

	private static string oskFor;

	public static bool Active => !Function.Call<bool>(UsingKeyboard, 2);

	public static bool Modifier => Pressed(206);

	public static bool AnyTyping => oskFor != null;

	public static bool Pressed(int c)
	{
		return Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 2, c);
	}

	public static bool JustPressed(int c)
	{
		return Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, c);
	}

	public static bool Repeat(int c)
	{
		float time = GSSI.Ui.Ui.Time;
		if (JustPressed(c))
		{
			repeatAt[c] = time + 0.4f;
			return true;
		}
		if (!Pressed(c))
		{
			repeatAt.Remove(c);
			return false;
		}
		if (repeatAt.TryGetValue(c, out var value) && time >= value)
		{
			repeatAt[c] = time + 0.09f;
			return true;
		}
		return false;
	}

	public static void BlockShadowed()
	{
		int[] shadowed = Shadowed;
		foreach (int num in shadowed)
		{
			Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, num, true);
		}
	}

	public static Keys Combo(Keys menu, Keys inventory, Keys unload, Keys graffiti, Keys possess)
	{
		if (!Modifier)
		{
			return Keys.None;
		}
		BlockShadowed();
		if (JustPressed(187))
		{
			return menu;
		}
		if (JustPressed(188))
		{
			return inventory;
		}
		if (JustPressed(189))
		{
			return unload;
		}
		if (JustPressed(190))
		{
			return graffiti;
		}
		if (JustPressed(203))
		{
			return possess;
		}
		if (JustPressed(202))
		{
			return Keys.Tab;
		}
		if (JustPressed(204))
		{
			return Keys.H;
		}
		return Keys.None;
	}

	public static string Spec(string key)
	{
		if (key == null)
		{
			return "";
		}
		if (key.Equals("E", StringComparison.OrdinalIgnoreCase))
		{
			return "RIGHT";
		}
		if (key.Equals("TAB", StringComparison.OrdinalIgnoreCase))
		{
			return "RB+B";
		}
		if (key.Equals("H", StringComparison.OrdinalIgnoreCase))
		{
			return "RB+Y";
		}
		if (key.Equals("ESC", StringComparison.OrdinalIgnoreCase))
		{
			return "B";
		}
		if (key == MenuKey)
		{
			return "RB+DOWN";
		}
		if (key == InventoryKey)
		{
			return "RB+UP";
		}
		if (key == UnloadKey)
		{
			return "RB+LEFT";
		}
		if (key == GraffitiKey)
		{
			return "RB+RIGHT";
		}
		if (key == PossessKey)
		{
			return "RB+X";
		}
		return key;
	}

	public static string Words(string key)
	{
		string[] array = Spec(key).Split('+');
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = Word(array[i]);
		}
		return string.Join(" + ", array);
	}

	private static string Word(string p)
	{
		bool isRussian = Loc.IsRussian;
		switch (p)
		{
		case "UP":
			if (!isRussian)
			{
				return "Up";
			}
			return "вверх";
		case "DOWN":
			if (!isRussian)
			{
				return "Down";
			}
			return "вниз";
		case "LEFT":
			if (!isRussian)
			{
				return "Left";
			}
			return "влево";
		case "RIGHT":
			if (!isRussian)
			{
				return "Right";
			}
			return "вправо";
		default:
			return p;
		}
	}

	public static string Show(string key)
	{
		if (!Active)
		{
			return key;
		}
		return Words(key);
	}

	public static void OpenKeyboard(string id, string current, int maxLength = 40)
	{
		oskFor = id;
		Function.Call(Hash.DISPLAY_ONSCREEN_KEYBOARD, 0, "FMMC_KEY_TIP8", "", current ?? "", "", "", "", maxLength);
	}

	public static bool KeyboardDone(string id, out string text)
	{
		text = null;
		if (oskFor != id)
		{
			return false;
		}
		int num = Function.Call<int>(Hash.UPDATE_ONSCREEN_KEYBOARD);
		if (num == 0)
		{
			return false;
		}
		oskFor = null;
		if (num != 1)
		{
			return false;
		}
		text = Function.Call<string>(Hash.GET_ONSCREEN_KEYBOARD_RESULT) ?? "";
		return true;
	}

	public static bool Typing(string id)
	{
		return oskFor == id;
	}
}
