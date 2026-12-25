using System.Collections.Generic;
using System.Text;
using GTA.Native;

namespace GSSI.Ui;

public static class Gfx
{
	public const float VH = 1080f;

	public static float Opacity = 1f;

	public const int FontBody = 0;

	public const int FontTitle = 4;

	public static bool HudHidden;

	private static bool maskOn;

	private static float maskX;

	private static float maskY;

	private static float maskW;

	private static float maskH;

	public static bool MaskBypass;

	public static float VW { get; private set; } = 1920f;

	public static void BeginFrame()
	{
		float num = Function.Call<float>(Hash.GET_ASPECT_RATIO, false);
		if (num < 1f || num > 5f)
		{
			num = 1.7777778f;
		}
		VW = 1080f * num;
		Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 7);
	}

	public static void Rect(float x, float y, float w, float h, Col c)
	{
		if (!(w <= 0f) && !(h <= 0f))
		{
			Function.Call(Hash.DRAW_RECT, (x + w / 2f) / VW, (y + h / 2f) / 1080f, w / VW, h / 1080f, (int)c.R, (int)c.G, (int)c.B, (int)((float)(int)c.A * Opacity), false);
		}
	}

	public static void Frame(float x, float y, float w, float h, float t, Col c)
	{
		Rect(x, y, w, t, c);
		Rect(x, y + h - t, w, t, c);
		Rect(x, y + t, t, h - 2f * t, c);
		Rect(x + w - t, y + t, t, h - 2f * t, c);
	}

	public static float LineHeight(float scale, int font = 0)
	{
		return Function.Call<float>(Hash.GET_RENDERED_CHARACTER_HEIGHT, scale, font) * 1080f;
	}

	public static void SetMask(float x, float y, float w, float h)
	{
		maskOn = true;
		maskX = x;
		maskY = y;
		maskW = w;
		maskH = h;
	}

	public static void ClearMask()
	{
		maskOn = false;
	}

	private static bool Masked(string s, float x, float y, float scale, Align align, int font)
	{
		if (!maskOn || MaskBypass)
		{
			return false;
		}
		float num = LineHeight(scale, font) * 1.4f;
		if (y > maskY + maskH || y + num < maskY)
		{
			return false;
		}
		float num2 = TextWidth(s, scale, font);
		float num3 = align switch
		{
			Align.Right => x - num2,
			Align.Left => x,
			_ => x - num2 / 2f,
		};
		if (num3 < maskX + maskW)
		{
			return num3 + num2 > maskX;
		}
		return false;
	}

	public static void Text(string s, float x, float y, float scale, Col c, Align align = Align.Left, int font = 0, bool shadow = false, float wrapRight = 0f)
	{
		if (string.IsNullOrEmpty(s) || Masked(s, x, y, scale, align, font))
		{
			return;
		}
		Function.Call(Hash.SET_TEXT_FONT, font);
		Function.Call(Hash.SET_TEXT_SCALE, scale, scale);
		Function.Call(Hash.SET_TEXT_COLOUR, (int)c.R, (int)c.G, (int)c.B, (int)((float)(int)c.A * Opacity));
		if (shadow)
		{
			Function.Call(Hash.SET_TEXT_DROP_SHADOW);
		}
		switch (align)
		{
		case Align.Center:
			Function.Call(Hash.SET_TEXT_JUSTIFICATION, 0);
			break;
		case Align.Right:
			Function.Call(Hash.SET_TEXT_JUSTIFICATION, 2);
			Function.Call(Hash.SET_TEXT_WRAP, 0f, x / VW);
			break;
		default:
			Function.Call(Hash.SET_TEXT_JUSTIFICATION, 1);
			if (wrapRight > 0f)
			{
				Function.Call(Hash.SET_TEXT_WRAP, x / VW, wrapRight / VW);
			}
			break;
		}
		Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, LabelFor(s));
		AddLongString(s);
		Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT, (align == Align.Right) ? 0f : (x / VW), y / 1080f, 0);
	}

	public static void TextMid(string s, float x, float cy, float scale, Col c, Align align = Align.Left, int font = 0, bool shadow = false)
	{
		float num = LineHeight(scale, font);
		Text(s, x, cy - num * 0.62f, scale, c, align, font, shadow);
	}

	public static float TextWidth(string s, float scale, int font = 0)
	{
		if (string.IsNullOrEmpty(s))
		{
			return 0f;
		}
		Function.Call(Hash.BEGIN_TEXT_COMMAND_GET_SCREEN_WIDTH_OF_DISPLAY_TEXT, LabelFor(s));
		AddLongString(s);
		Function.Call(Hash.SET_TEXT_FONT, font);
		Function.Call(Hash.SET_TEXT_SCALE, scale, scale);
		return Function.Call<float>(Hash.END_TEXT_COMMAND_GET_SCREEN_WIDTH_OF_DISPLAY_TEXT, true) * VW;
	}

	public static float LineAdvance(float scale, int font = 0)
	{
		return scale * ((font == 4) ? 66f : 71f);
	}

	public static List<string> Wrap(string s, float maxWidth, float scale, int font = 0)
	{
		List<string> list = new List<string>();
		if (string.IsNullOrEmpty(s))
		{
			return list;
		}
		string text = "";
		string[] array = s.Split(' ');
		foreach (string text2 in array)
		{
			string text3 = ((text.Length == 0) ? text2 : (text + " " + text2));
			if (text.Length > 0 && TextWidth(text3, scale, font) > maxWidth)
			{
				list.Add(text);
				text = text2;
			}
			else
			{
				text = text3;
			}

			while (text.Length > 1 && TextWidth(text, scale, font) > maxWidth)
			{
				int n = text.Length - 1;
				while (n > 1 && TextWidth(text.Substring(0, n), scale, font) > maxWidth)
				{
					n--;
				}
				list.Add(text.Substring(0, n));
				text = text.Substring(n);
			}
		}
		if (text.Length > 0)
		{
			list.Add(text);
		}
		return list;
	}

	public static List<string> WrapMax(string s, float maxWidth, float scale, int maxLines, int font = 0)
	{
		List<string> list = Wrap(s, maxWidth, scale, font);
		if (maxLines > 0 && list.Count > maxLines)
		{
			string rest = list[maxLines - 1];
			for (int i = maxLines; i < list.Count; i++)
			{
				rest += " " + list[i];
			}
			list = list.GetRange(0, maxLines);
			list[maxLines - 1] = Fit(rest, maxWidth, scale, font);
		}
		return list;
	}

	public static float ParagraphMax(string s, float x, float y, float maxWidth, float scale, Col c, int maxLines, int font = 0)
	{
		List<string> list = WrapMax(s, maxWidth, scale, maxLines, font);
		float num = LineAdvance(scale, font);
		for (int i = 0; i < list.Count; i++)
		{
			Text(list[i], x, y + (float)i * num, scale, c, Align.Left, font);
		}
		return (float)list.Count * num;
	}

	public static void TextFit(string s, float x, float y, float maxWidth, float scale, Col c, Align align = Align.Left, int font = 0)
	{
		Text(Fit(s, maxWidth, scale, font), x, y, scale, c, align, font);
	}

	public static float Paragraph(string s, float x, float y, float maxWidth, float scale, Col c, int font = 0)
	{
		List<string> list = Wrap(s, maxWidth, scale, font);
		float num = LineAdvance(scale, font);
		for (int i = 0; i < list.Count; i++)
		{
			Text(list[i], x, y + (float)i * num, scale, c, Align.Left, font);
		}
		return (float)list.Count * num;
	}

	public static string Fit(string s, float maxWidth, float scale, int font = 0)
	{
		if (string.IsNullOrEmpty(s) || TextWidth(s, scale, font) <= maxWidth)
		{
			return s;
		}
		for (int num = s.Length - 1; num > 0; num--)
		{
			string text = s.Substring(0, num) + "...";
			if (TextWidth(text, scale, font) <= maxWidth)
			{
				return text;
			}
		}
		return "...";
	}

	private static string LabelFor(string s)
	{
		if (Encoding.UTF8.GetByteCount(s) <= 96)
		{
			return "STRING";
		}
		return "CELL_EMAIL_BCON";
	}

	private static void AddLongString(string s)
	{
		s = s.Replace('~', '-');
		int j;
		for (int i = 0; i < s.Length; i += j)
		{
			j = 0;
			int num = 0;
			for (; i + j < s.Length; j++)
			{
				int byteCount = Encoding.UTF8.GetByteCount(s.Substring(i + j, 1));
				if (num + byteCount > 96)
				{
					break;
				}
				num += byteCount;
			}
			Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, s.Substring(i, j));
		}
	}

	public static void Sprite(string dict, string name, float x, float y, float w, float h, float alpha = 1f)
	{
		Function.Call(Hash.DRAW_SPRITE, dict, name, (x + w / 2f) / VW, (y + h / 2f) / 1080f, w / VW, h / 1080f, 0f, 255, 255, 255, (int)(255f * alpha * Opacity), false);
	}

	public static void Sound(string name, string set = "HUD_FRONTEND_DEFAULT_SOUNDSET")
	{
		Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, name, set, true);
	}
}
