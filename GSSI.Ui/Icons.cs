using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using GTA.UI;
using GSSI.Core;

namespace GSSI.Ui;

public static class Icons
{
	private static readonly Dictionary<string, CustomSprite> sprites = new Dictionary<string, CustomSprite>();

	private static readonly HashSet<string> missing = new HashSet<string>();

	private static readonly string Dir = Storage.PathOf("icons");

	public static bool Draw(string id, float x, float y, float size, float alpha = 1f)
	{
		return Draw(id, x, y, size, size, alpha);
	}

	public static bool Draw(string id, float x, float y, float w, float h, float alpha = 1f)
	{
		if (missing.Contains(id))
		{
			return false;
		}
		if (!sprites.TryGetValue(id, out var value))
		{
			string text = Path.Combine(Dir, id + ".png");
			if (!File.Exists(text))
			{
				missing.Add(id);
				return false;
			}
			value = new CustomSprite(text, new SizeF(1f, 1f), new PointF(0f, 0f));
			sprites[id] = value;
		}
		value.Position = new PointF(x * (2f / 3f), y * (2f / 3f));
		value.Size = new SizeF(w * (2f / 3f), h * (2f / 3f));
		value.Color = Color.FromArgb(Math.Max(0, Math.Min(255, (int)(255f * alpha * Gfx.Opacity))), 255, 255, 255);
		value.ScaledDraw();
		return true;
	}
}
