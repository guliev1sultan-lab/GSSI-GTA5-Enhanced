using System;

namespace GSSI.Ui;

public struct Col
{
	public byte R;

	public byte G;

	public byte B;

	public byte A;

	public Col(int r, int g, int b, int a = 255)
	{
		R = (byte)r;
		G = (byte)g;
		B = (byte)b;
		A = (byte)a;
	}

	public static Col Rgb(int rgb, int a = 255)
	{
		return new Col((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF, a);
	}

	public Col WithAlpha(int a)
	{
		return new Col(R, G, B, a);
	}

	public Col Fade(float k)
	{
		return new Col(R, G, B, (int)((float)(int)A * Math.Max(0f, Math.Min(1f, k))));
	}

	public static Col Lerp(Col a, Col b, float t)
	{
		t = Math.Max(0f, Math.Min(1f, t));
		return new Col((int)((float)(int)a.R + (float)(b.R - a.R) * t), (int)((float)(int)a.G + (float)(b.G - a.G) * t), (int)((float)(int)a.B + (float)(b.B - a.B) * t), (int)((float)(int)a.A + (float)(b.A - a.A) * t));
	}
}
