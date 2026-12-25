using System;
using System.Collections.Generic;
using GSSI.Core;
using GSSI.Gangs;

namespace GSSI.Ui;

public static class Tutorial
{
	public const int Steps = 9;

	private static bool sawPolitics;

	private static bool sawTraders;

	private static int shownStep = -1;

	private static float stepAt;

	public static void Saw(string what)
	{
		if (what == "politics")
		{
			sawPolitics = true;
		}
		if (what == "traders")
		{
			sawTraders = true;
		}
	}

	private static bool Done(int step, GangWar gw, bool menuOpen)
	{
		Settings s = gw.S;
		switch (step)
		{
		case 0:
			return menuOpen;
		case 1:
			return gw.Enabled;
		case 2:
			return s.Find(s.MyGangId) != null;
		case 3:
			if (gw.CurrentZone != null && gw.CurrentZone.Gang == s.MyGangId)
			{
				return s.MyGangId != "";
			}
			return false;
		case 4:
			return gw.Ai.CompanionCount > 0;
		case 5:
			return Stats.Get("captured") > 0;
		case 6:
			if (Stats.Get("actions") <= 0)
			{
				return Stats.Get("powers") > 0;
			}
			return true;
		case 7:
			if (!sawTraders)
			{
				return Stats.Get("trademoney") > 0;
			}
			return true;
		case 8:
			return sawPolitics;
		default:
			return true;
		}
	}

	public static void Tick(GangWar gw, bool menuOpen)
	{
		Settings s = gw.S;
		if (s == null || !s.TutorialEnabled || s.TutorialStep >= 9 || string.IsNullOrEmpty(s.MyGangId))
		{
			return;
		}
		bool flag = false;
		while (s.TutorialStep < 9 && Done(s.TutorialStep, gw, menuOpen))
		{
			s.TutorialStep++;
			flag = true;
		}
		if (flag)
		{
			gw.SaveSettings();
			Gfx.Sound("CHECKPOINT_PERFECT", "HUD_MINI_GAME_SOUNDSET");
			if (s.TutorialStep >= 9)
			{
				Toast.Show(Loc.T("tut.title"), Loc.T("tut.done"), new Col(80, 200, 100), Loc.T("tut.done.note"));
			}
		}
	}

	public static void Draw(GangWar gw)
	{
		Settings s = gw.S;
		if (s != null && s.TutorialEnabled && s.TutorialStep < 9 && !string.IsNullOrEmpty(s.MyGangId))
		{
			if (shownStep != s.TutorialStep)
			{
				shownStep = s.TutorialStep;
				stepAt = Ui.Time;
			}
			float opacity = Math.Min(1f, (Ui.Time - stepAt) / 0.4f);
			float opacity2 = Gfx.Opacity;
			Gfx.Opacity = opacity;
			string s2 = Loc.T("tut." + s.TutorialStep).Replace("{menu}", Pad.Show(s.MenuKey)).Replace("{inv}", Pad.Show(s.InventoryKey));
			List<string> list = Gfx.Wrap(s2, 424f, 0.3f);
			float num = 58f + (float)list.Count * Gfx.LineAdvance(0.3f) + 26f;
			float num2 = 780f - num;
			Gfx.Rect(40f, num2, 460f, num, Theme.Panel);
			Gfx.Rect(40f, num2, 4f, num, new Col(80, 200, 100));
			Gfx.Text(string.Format("{0}  {1}/{2}", Loc.T("tut.title").ToUpperInvariant(), s.TutorialStep + 1, 9), 58f, num2 + 12f, 0.26f, new Col(80, 200, 100));
			Gfx.Paragraph(s2, 58f, num2 + 40f, 424f, 0.3f, Theme.Text);
			Gfx.Text(Loc.T("tut.off"), 58f, num2 + num - 26f, 0.22f, Theme.Dim);
			Gfx.Opacity = opacity2;
		}
	}
}
