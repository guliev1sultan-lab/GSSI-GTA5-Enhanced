using System;
using System.Collections.Generic;

namespace GSSI.Ui;

public static class Toast
{
	private class Card
	{
		public string Caption;

		public string Title;

		public string Note;

		public string Key;

		public Col Color;
	}

	private const float Duration = 4.5f;

	private const float FadeIn = 0.25f;

	private const float FadeOut = 0.6f;

	private const float MinDuration = 2.2f;

	private const int MaxQueued = 8;

	private static readonly List<Card> queue = new List<Card>();

	private static Card current;

	private static float shownAt = -100f;

	private static float duration = 4.5f;

	public static int Queued => queue.Count;

	public static void Show(string captionText, string titleText, Col accent, string noteText = null, string key = null)
	{
		Card card = new Card
		{
			Caption = (captionText ?? ""),
			Title = titleText,
			Note = noteText,
			Color = accent,
			Key = key
		};
		if (key != null)
		{
			queue.RemoveAll((Card c) => c.Key == key);
		}
		if (queue.Exists((Card c) => c.Caption == card.Caption && c.Title == card.Title && c.Note == card.Note))
		{
			return;
		}
		if (current != null && current.Key != null && current.Key == key && Ui.Time - shownAt < duration)
		{
			current = card;
			return;
		}
		queue.Add(card);
		if (queue.Count > 8)
		{
			queue.RemoveAt(0);
		}
	}

	private static void Next()
	{
		current = null;
		if (queue.Count != 0)
		{
			current = queue[0];
			queue.RemoveAt(0);
			shownAt = Ui.Time;
			duration = Math.Max(2.2f, 4.5f - (float)queue.Count * 0.6f);
			Gfx.Sound("Hit_In", "PLAYER_SWITCH_CUSTOM_SOUNDSET");
		}
	}

	public static void Clear()
	{
		queue.Clear();
		current = null;
	}

	public static void Draw()
	{
		if (current == null || Ui.Time - shownAt > duration)
		{
			Next();
		}
		if (current == null)
		{
			return;
		}
		float num = Ui.Time - shownAt;
		if (!(num < 0f) && current.Title != null)
		{
			float num2 = ((num < 0.25f) ? (num / 0.25f) : ((num > duration - 0.6f) ? ((duration - num) / 0.6f) : 1f));
			float num3 = (1f - num2) * -16f;
			float opacity = Gfx.Opacity;
			Gfx.Opacity = num2;
			string caption = current.Caption;
			string title = current.Title;
			string note = current.Note;
			Col color = current.Color;
			float val = Gfx.TextWidth(title, 0.62f, 4);
			float val2 = Gfx.TextWidth(caption, 0.32f);
			float num4 = Math.Max(360f, Math.Max(val2: (note == null) ? 0f : Gfx.TextWidth(note, 0.3f), val1: Math.Max(val, val2)) + 80f);
			num4 = Math.Min(num4, Math.Min(Gfx.VW - 64f, 1100f));
			caption = Gfx.Fit(caption, num4 - 40f, 0.32f);
			title = Gfx.Fit(title, num4 - 40f, 0.62f, 4);
			if (note != null)
			{
				note = Gfx.Fit(note, num4 - 40f, 0.3f);
			}
			float num5 = ((note == null) ? 86f : 116f);
			float num6 = (Gfx.VW - num4) / 2f;
			float num7 = 64f + num3;
			Gfx.Rect(num6, num7, num4, num5, Theme.Panel);
			Gfx.Rect(num6, num7, num4, 4f, color);
			Gfx.Rect(num6, num7 + num5 - 2f, num4, 2f, color.WithAlpha(90));
			Gfx.Text(caption.ToUpperInvariant(), num6 + num4 / 2f, num7 + 14f, 0.32f, Theme.Muted, Align.Center);
			Gfx.Text(title, num6 + num4 / 2f, num7 + 32f, 0.62f, color, Align.Center, 4, shadow: true);
			if (note != null)
			{
				Gfx.Text(note, num6 + num4 / 2f, num7 + 82f, 0.3f, Theme.Text, Align.Center);
			}
			if (queue.Count > 0)
			{
				Gfx.Text($"+{queue.Count}", num6 + num4 - 12f, num7 + 10f, 0.26f, Theme.Dim, Align.Right);
			}
			Gfx.Opacity = opacity;
		}
	}
}
