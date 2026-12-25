using System;
using GTA.Native;

namespace GssiLife;

internal static class BusinessHud
{
	internal struct Row
	{
		public string Label;

		public float Fill;

		public int R;

		public int G;

		public int B;

		public string Value;

		public Row(string label, float fill, int r, int g, int b, string value = null)
		{
			Label = label;
			Fill = fill;
			R = r;
			G = g;
			B = b;
			Value = value;
		}
	}

	private const float W = 0.185f;
	private const float Right = 0.985f;
	private const float Bottom = 0.955f;
	private const float Pad = 0.009f;
	private const float TitleH = 0.034f;
	private const float BarRowH = 0.046f;
	private const float ValueRowH = 0.034f;

	private static void Rect(float x, float y, float w, float h, int r, int g, int b, int a)
	{

		Function.Call(Hash.DRAW_RECT, x + w / 2f, y + h / 2f, w, h, r, g, b, a);
	}

	private static void Text(string text, float x, float y, float scale, int r, int g, int b, int a, bool right = false, int font = 4)
	{
		Function.Call(Hash.SET_TEXT_FONT, font);
		Function.Call(Hash.SET_TEXT_SCALE, 0f, scale);
		Function.Call(Hash.SET_TEXT_COLOUR, r, g, b, a);
		Function.Call(Hash.SET_TEXT_DROPSHADOW, 0, 0, 0, 0, 0);
		if (right)
		{
			Function.Call(Hash.SET_TEXT_JUSTIFICATION, 2);
			Function.Call(Hash.SET_TEXT_WRAP, 0f, x);
		}
		Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, "STRING");
		Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, text);
		Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT, x, y, 0);
	}

	internal static void Draw(params Row[] rows)
	{
		Draw("БИЗНЕС", rows);
	}

	internal static void Draw(string title, params Row[] rows)
	{
		if (rows == null || rows.Length == 0) return;
		float h = TitleH + Pad;
		foreach (Row r in rows) h += (r.Fill < 0f) ? ValueRowH : BarRowH;
		float x = Right - W;
		float y = Bottom - h;

		Rect(x, y, W, h, 8, 10, 14, 200);
		Rect(x, y, W, 0.004f, 242, 179, 76, 235);

		Text("GSSI", x + Pad, y + 0.007f, 0.34f, 242, 179, 76, 255, false, 4);
		Text(title, x + W - Pad, y + 0.007f, 0.34f, 235, 235, 235, 255, true, 4);
		Rect(x + Pad, y + TitleH - 0.002f, W - 2f * Pad, 0.0012f, 255, 255, 255, 40);
		float cy = y + TitleH + 0.004f;
		foreach (Row row in rows)
		{
			if (row.Fill < 0f)
			{

				Text(row.Label, x + Pad + 0.012f, cy + 0.004f, 0.33f, 200, 200, 200, 255);
				Rect(x + Pad, cy + 0.013f, 0.006f, 0.010f, 242, 179, 76, 255);
				if (row.Value != null) Text(row.Value, x + W - Pad, cy + 0.002f, 0.38f, 242, 179, 76, 255, true);
				cy += ValueRowH;
				continue;
			}
			float f = Math.Max(0f, Math.Min(1f, row.Fill));
			int pct = (int)Math.Round(f * 100f);

			Rect(x + Pad, cy + 0.009f, 0.006f, 0.010f, row.R, row.G, row.B, 255);
			Text(row.Label, x + Pad + 0.012f, cy, 0.33f, 220, 220, 220, 255);
			Text(row.Value ?? (pct + "%"), x + W - Pad, cy, 0.33f, 255, 255, 255, 255, true);

			float bx = x + Pad, by = cy + 0.031f, bw = W - 2f * Pad, bh = 0.007f;
			Rect(bx, by, bw, bh, 255, 255, 255, 28);
			if (f > 0f) Rect(bx, by, bw * f, bh, row.R, row.G, row.B, 235);
			cy += BarRowH;
		}
	}
}
