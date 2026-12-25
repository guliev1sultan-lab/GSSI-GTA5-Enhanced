using System;
using System.IO;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Items;

public class GuitarPlayer
{
	private static readonly string[] Chords = new string[8] { "C", "G", "Am", "Em", "F", "D", "Dm", "E" };

	private static readonly string Dir = Storage.PathOf(Path.Combine("sounds", "guitar"));

	private static readonly int[] Blocked = new int[26]
	{
		1, 2, 24, 25, 37, 44, 140, 141, 142, 143,
		257, 263, 264, 14, 15, 16, 17, 157, 158, 159,
		160, 161, 162, 163, 164, 165
	};

	private readonly Random rnd = new Random();

	private int selected;

	private Vector2 stick;

	private bool loaded;

	private float strumAt = -10f;

	private bool strumUp;

	public bool Active { get; private set; }

	public void Tick(bool playing)
	{
		if (!playing)
		{
			if (Active)
			{
				Active = false;
				Unload();
			}
			return;
		}
		if (!Active)
		{
			Active = true;
			stick = Vector2.Zero;
			Load();
		}
		int[] blocked = Blocked;
		foreach (int num in blocked)
		{
			Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, num, true);
		}
		float x = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 1);
		float y = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 2);
		stick += new Vector2(x, y) * 0.6f;
		if (stick.Length() > 1f)
		{
			stick = stick.Normalized;
		}
		if (stick.Length() > 0.55f)
		{
			int num2 = ((int)Math.Round((Math.Atan2(stick.Y, stick.X) * 180.0 / Math.PI + 90.0) / 45.0) % 8 + 8) % 8;
			if (num2 != selected)
			{
				selected = num2;
				Gfx.Sound("NAV_LEFT_RIGHT");
			}
		}
		if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 24))
		{
			Strum(up: false);
		}
		if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 25))
		{
			Strum(up: true);
		}
	}

	public void SelectChord(int index)
	{
		if (index >= 0 && index < Chords.Length)
		{
			selected = index;
			stick = Vector2.Zero;
		}
	}

	private void Strum(bool up)
	{
		Stats.Add("chords", 1L);
		string text = Alias(selected, up);
		Audio.Send($"setaudio {text} volume to {rnd.Next(780, 1000)}");
		Audio.Send("play " + text + " from 0");
		strumAt = GSSI.Ui.Ui.Time;
		strumUp = up;
	}

	private static string Alias(int chord, bool up)
	{
		return string.Format("sol_gtr_{0}_{1}", chord, up ? "u" : "d");
	}

	private void Load()
	{
		if (loaded)
		{
			return;
		}
		int num = 0;
		for (int i = 0; i < Chords.Length; i++)
		{
			bool[] array = new bool[2] { false, true };
			foreach (bool flag in array)
			{
				string text = Path.Combine(Dir, Chords[i] + "_" + (flag ? "up" : "down") + ".wav");
				if (File.Exists(text))
				{
					Audio.Send("close " + Alias(i, flag));
					Audio.Send("open \"" + text + "\" type mpegvideo alias " + Alias(i, flag));
					num++;
				}
			}
		}
		loaded = true;
		if (num == 0)
		{
			Log.Write("Guitar: no strum sounds in " + Dir + " (run tools/make_guitar.py).");
		}
	}

	private void Unload()
	{
		if (loaded)
		{
			for (int i = 0; i < Chords.Length; i++)
			{
				Audio.Send("close " + Alias(i, up: false));
				Audio.Send("close " + Alias(i, up: true));
			}
			loaded = false;
		}
	}

	public void Shutdown()
	{
		Active = false;
		Unload();
	}

	public void DrawHud()
	{
		if (Active)
		{
			float num = Gfx.VW / 2f;
			float num2 = 830f;
			float num3 = 118f;
			float num4 = Math.Max(0f, 1f - (GSSI.Ui.Ui.Time - strumAt) / 0.35f);
			Gfx.Rect(num - 62f, num2 - 46f, 124f, 92f, Theme.Panel.WithAlpha(220));
			Gfx.Frame(num - 62f, num2 - 46f, 124f, 92f, 2f, Col.Lerp(Theme.Border, Theme.Accent, num4));
			Gfx.TextMid(Chords[selected], num, num2 - 6f, 0.9f, Theme.Text, Align.Center, 4);
			if (num4 > 0f)
			{
				Gfx.TextMid(strumUp ? Loc.T("gtr.up") : Loc.T("gtr.down"), num, num2 + 30f, 0.26f, Theme.Accent.WithAlpha((int)(255f * num4)), Align.Center);
			}
			for (int i = 0; i < Chords.Length; i++)
			{
				double num5 = ((double)i * 45.0 - 90.0) * Math.PI / 180.0;
				float num6 = num + (float)Math.Cos(num5) * num3 * 1.35f;
				float num7 = num2 + (float)Math.Sin(num5) * num3;
				bool flag = i == selected;
				float num8 = (flag ? 78f : 66f);
				float num9 = (flag ? 46f : 40f);
				Gfx.Rect(num6 - num8 / 2f, num7 - num9 / 2f, num8, num9, flag ? Theme.Accent.WithAlpha(230) : Theme.Panel.WithAlpha(200));
				Gfx.Frame(num6 - num8 / 2f, num7 - num9 / 2f, num8, num9, 1f, flag ? Theme.Text : Theme.Border);
				Gfx.TextMid(Chords[i], num6, num7 - 2f, flag ? 0.46f : 0.38f, Theme.Text, Align.Center);
				Gfx.Text((i + 1).ToString(), num6 - num8 / 2f + 5f, num7 - num9 / 2f + 2f, 0.2f, flag ? Theme.Text : Theme.Dim);
			}
			Gfx.Text(Loc.T("gtr.hint"), num, num2 + num3 + 44f, 0.28f, Theme.Text.WithAlpha(210), Align.Center, 0, shadow: true);
		}
	}
}
