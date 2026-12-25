using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace GSSI.Ui;

public static class TextInput
{
	private static bool? forced;

	private static readonly (Keys key, char ru)[] Ru = new(Keys, char)[33]
	{
		(Keys.Q, 'й'),
		(Keys.W, 'ц'),
		(Keys.E, 'у'),
		(Keys.R, 'к'),
		(Keys.T, 'е'),
		(Keys.Y, 'н'),
		(Keys.U, 'г'),
		(Keys.I, 'ш'),
		(Keys.O, 'щ'),
		(Keys.P, 'з'),
		(Keys.OemOpenBrackets, 'х'),
		(Keys.OemCloseBrackets, 'ъ'),
		(Keys.A, 'ф'),
		(Keys.S, 'ы'),
		(Keys.D, 'в'),
		(Keys.F, 'а'),
		(Keys.G, 'п'),
		(Keys.H, 'р'),
		(Keys.J, 'о'),
		(Keys.K, 'л'),
		(Keys.L, 'д'),
		(Keys.OemSemicolon, 'ж'),
		(Keys.OemQuotes, 'э'),
		(Keys.Z, 'я'),
		(Keys.X, 'ч'),
		(Keys.C, 'с'),
		(Keys.V, 'м'),
		(Keys.B, 'и'),
		(Keys.N, 'т'),
		(Keys.M, 'ь'),
		(Keys.Oemcomma, 'б'),
		(Keys.OemPeriod, 'ю'),
		(Keys.Oemtilde, 'ё')
	};

	private static IntPtr Layout => GetKeyboardLayout(GetWindowThreadProcessId(GetForegroundWindow(), IntPtr.Zero));

	public static bool TypesRussian => forced ?? (((long)Layout & 0xFFFF) == 1049);

	[DllImport("user32.dll")]
	private static extern int ToUnicodeEx(uint vk, uint scan, byte[] state, StringBuilder buf, int size, uint flags, IntPtr layout);

	[DllImport("user32.dll")]
	private static extern IntPtr GetKeyboardLayout(uint threadId);

	[DllImport("user32.dll")]
	private static extern IntPtr GetForegroundWindow();

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(IntPtr hWnd, IntPtr pid);

	[DllImport("user32.dll")]
	private static extern uint MapVirtualKeyEx(uint code, uint mapType, IntPtr layout);

	[DllImport("user32.dll")]
	private static extern short GetKeyState(int vk);

	public static void Toggle()
	{
		forced = !TypesRussian;
		Gfx.Sound("NAV_LEFT_RIGHT");
	}

	public static bool IsSwitch(KeyEventArgs e)
	{
		Keys keyCode = e.KeyCode;
		if ((keyCode != Keys.ShiftKey && keyCode != Keys.LShiftKey && keyCode != Keys.RShiftKey) || (!e.Alt && !e.Control))
		{
			if (keyCode == Keys.Menu || keyCode == Keys.LMenu || keyCode == Keys.RMenu || keyCode == Keys.ControlKey || keyCode == Keys.LControlKey || keyCode == Keys.RControlKey)
			{
				return e.Shift;
			}
			return false;
		}
		return true;
	}

	public static string ToText(KeyEventArgs e)
	{
		if (e.Control || e.Alt)
		{
			return null;
		}
		Keys keys = e.KeyCode & Keys.KeyCode;
		bool flag = (GetKeyState(20) & 1) != 0;
		if (forced.GetValueOrDefault())
		{
			(Keys, char)[] ru = Ru;
			for (int i = 0; i < ru.Length; i++)
			{
				(Keys, char) tuple = ru[i];
				if (tuple.Item1 == keys)
				{
					return ((e.Shift ^ flag) ? char.ToUpper(tuple.Item2) : tuple.Item2).ToString();
				}
			}
			if (keys == Keys.OemQuestion)
			{
				if (!e.Shift)
				{
					return ".";
				}
				return ",";
			}
		}
		else if (forced == false && keys >= Keys.A && keys <= Keys.Z)
		{
			char c = (char)(97 + (keys - 65));
			return ((e.Shift ^ flag) ? char.ToUpper(c) : c).ToString();
		}
		IntPtr layout = Layout;
		byte[] array = new byte[256];
		if (e.Shift)
		{
			array[16] = 128;
			array[160] = 128;
		}
		if (flag)
		{
			array[20] = 1;
		}
		uint scan = MapVirtualKeyEx((uint)keys, 0u, layout);
		StringBuilder stringBuilder = new StringBuilder(8);
		int num = ToUnicodeEx((uint)keys, scan, array, stringBuilder, stringBuilder.Capacity, 4u, layout);
		if (num <= 0)
		{
			return null;
		}
		string text = stringBuilder.ToString(0, num);
		string text2 = text;
		for (int i = 0; i < text2.Length; i++)
		{
			if (char.IsControl(text2[i]))
			{
				return null;
			}
		}
		return text;
	}
}
