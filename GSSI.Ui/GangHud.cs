using System;
using GTA.Native;
using GSSI.Core;
using GSSI.Gangs;

namespace GSSI.Ui;

public static class GangHud
{
	private const float W = 340f;

	private const float Right = 40f;

	private const float Top = 200f;

	public static void Draw(GangWar gw)
	{
		if (Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE))
		{
			return;
		}

		if (string.IsNullOrEmpty(gw.S.MyGangId)) return;
		float x = Gfx.VW - 340f - 40f;
		float num = 200f;
		StreakBanner(gw.Streaks);
		Session session = gw.Ai.Active ?? gw.Ai.WarAway;

		if (session != null && (session.Alert != Alert.Calm || session.WarMode || session == gw.Ai.WarAway))
		{
			num += DistrictPanel(gw, session, x, num) + 8f;
		}
		if (num < 940f && gw.Wars.Engaged != null)
		{
			num += WarPanel(gw, gw.Wars.Engaged, x, num) + 8f;
		}
		if (num < 940f && gw.Ai.Neutral != null)
		{
			num += NeutralPanel(gw, gw.Ai.Neutral, x, num) + 8f;
		}
		if (num < 940f && gw.Hitmen.Active)
		{
			Gang gang = gw.S.Find(gw.Hitmen.Gang);
			num += InfoPanel(x, num, Loc.T("hit.title"), string.Format("{0}: {1}/{2}", Loc.T("hit.left"), gw.Hitmen.Alive, gw.Hitmen.Total), gang?.Name, Col.Rgb(gang?.Color ?? 16729685)) + 8f;
		}
		Missions missions = gw.Missions;
		if (num < 940f && missions.Active.HasValue)
		{
			string note = ((missions.TimeLeft > 0f) ? $"{Math.Floor(missions.TimeLeft / 60f)}:{(int)missions.TimeLeft % 60:00}" : null);
			num += InfoPanel(x, num, Missions.Title(missions.Active.Value), missions.Objective, note, Theme.Accent) + 8f;
		}
		if (num < 940f && gw.Feds.Objective != null)
		{
			num += InfoPanel(x, num, Loc.T("fed.title"), gw.Feds.Objective, null, new Col(60, 110, 240)) + 8f;
		}
		if (num < 940f && StateTerritory.Objective != null)
		{
			num += InfoPanel(x, num, "ГОСУДАРСТВО", StateTerritory.Objective, StateTerritory.Note, new Col(150, 150, 150)) + 8f;
		}
		if (num < 940f && gw.Politics.Objective != null)
		{
			Gang gang2 = gw.S.Find(gw.Politics.Assassination?.Gang);
			num += InfoPanel(x, num, Loc.T("sch.assassinate"), gw.Politics.Objective, gang2?.Name, Col.Rgb(gang2?.Color ?? 16729685)) + 8f;
		}
		int count = gw.Politics.D.Pending.Count;
		if (count > 0)
		{
			Gfx.Text(string.Format("{0} ({1})  —  {2}", Loc.T("ev.waiting"), count, Pad.Show(gw.S.MenuKey)), Gfx.VW - 40f, 1020f, 0.3f, Theme.Accent.WithAlpha((int)(170.0 + 80.0 * Math.Sin(Ui.Time * 4f))), Align.Right, 0, shadow: true);
		}
		if (missions.Prompt != null)
		{
			KeyPrompt("E", missions.Prompt);
		}
		if (missions.Cutscene)
		{
			Gfx.Rect(0f, 0f, Gfx.VW, 110f, new Col(0, 0, 0));
			Gfx.Rect(0f, 970f, Gfx.VW, 110f, new Col(0, 0, 0));
			if (missions.Subtitle != null)
			{
				Gfx.Text(missions.Subtitle, Gfx.VW / 2f, 996f, 0.42f, Theme.Text, Align.Center, 0, shadow: true);
			}
			return;
		}
		if (num < 940f && gw.Economy.Carried != null)
		{
			num += InfoPanel(x, num, Loc.T("eco.carrying"), string.Format("{0} {1}", gw.Economy.Carried.Amount, Loc.T("eco.res")), Loc.T("eco.carrying.note"), new Col(242, 197, 17)) + 8f;
		}
		if (num < 1000f)
		{
			num += PossessPanel(gw, x, num);
		}
		if (num < 1040f)
		{
			CrewPanel(gw, x, num);
		}
		RecruitPrompt(gw);
		if (gw.Economy.UnloadDistrict != 0)
		{
			KeyPrompt(gw.S.UnloadKey, string.Format("{0} ({1})", Loc.T("eco.unload"), gw.Economy.Carried?.Amount ?? 0));
		}
	}

	private static void StreakBanner(KillStreaks ks)
	{
		float num = ks.BannerUntil - Ui.Time;
		if (ks.Banner != null && !(num <= 0f))
		{
			float num2 = 2.5f - num;
			float num3 = Math.Max(0f, Math.Min(1f, Math.Min(num2 * 6f, num * 2f)));
			float num4 = 1.05f + Math.Max(0f, 0.25f - num2) * 1.2f;
			Gfx.Text(c: new Col(255, 200, 40, (int)(255f * num3)), s: ks.Banner.ToUpperInvariant(), x: Gfx.VW / 2f, y: 230f, scale: num4, align: Align.Center, font: 4, shadow: true);
			if (ks.Spree >= 5)
			{
				Gfx.Text(string.Format("{0}: {1}", Loc.T("ks.kills"), ks.Spree), Gfx.VW / 2f, 230f + num4 * 70f, 0.36f, new Col(240, 240, 240, (int)(220f * num3)), Align.Center, 0, shadow: true);
			}
		}
	}

	public static void FinanceLine(GangWar gw, float x, float y, float w)
	{
		int num = gw.Map.TotalResources(gw.S.MyGangId, gw.S);
		Gfx.Text(string.Format("{0}: {1}", Loc.T("fin.gang"), num), x, y, 0.26f, Theme.Text);
		Gfx.Text(string.Format("{0}  +{1} / -{2}", Loc.T("fin.hour"), gw.IncomeLastHour, gw.ExpenseLastHour), x + w, y, 0.26f, Theme.Muted, Align.Right);
	}

	private static float InfoPanel(float x, float y, string caption, string value, string note, Col accent)
	{
		Gfx.Rect(x, y, 340f, 92f, Theme.Panel.WithAlpha(215));
		Gfx.Rect(x, y, 4f, 92f, accent);
		Gfx.Text(caption.ToUpperInvariant(), x + 18f, y + 10f, 0.26f, Theme.Muted);
		Gfx.Text(Gfx.Fit(value, 304f, 0.5f, 4), x + 18f, y + 26f, 0.5f, accent, Align.Left, 4);
		if (!string.IsNullOrEmpty(note))
		{
			Gfx.Text(Gfx.Fit(note, 304f, 0.26f), x + 18f, y + 92f - 26f, 0.26f, Theme.Text);
		}
		return 92f;
	}

	private static float PossessPanel(GangWar gw, float x, float y)
	{
		Gang gang = gw.S.Find(gw.S.MyGangId);
		Col accent = ((gang != null) ? Col.Rgb(gang.Color) : Theme.Accent);
		if (gw.Possession.Active)
		{
			return InfoPanel(x, y, Loc.T("pos.title"), gw.Map.AreaName(gw.Possession.District), Pad.Show(gw.S.PossessKey) + "  " + Loc.T("pos.back"), accent) + 8f;
		}
		int num = gw.Possession.Available(gw.CurrentZone);
		if (num == 0)
		{
			return 0f;
		}
		Gfx.Rect(x, y, 340f, 40f, Theme.Panel.WithAlpha(215));
		Gfx.Rect(x, y, 4f, 40f, Theme.Accent);
		float num2 = x + 48f;
		if (Pad.Active)
		{
			num2 = x + 14f + Ui.PadIcons(Pad.Spec(gw.S.PossessKey), x + 14f, y + 20f, 22f) + 12f;
		}
		else
		{
			Gfx.Rect(x + 14f, y + 8f, 24f, 24f, Theme.Text);
			Gfx.TextMid(gw.S.PossessKey, x + 26f, y + 20f, 0.32f, new Col(15, 15, 18), Align.Center);
		}
		Gfx.TextMid(Gfx.Fit(Loc.T("pos.hint") + ": " + gw.Map.AreaName(num), x + 340f - 16f - num2, 0.28f), num2, y + 20f, 0.28f, Theme.Text);
		return 48f;
	}

	private static int slotFrame = -1;
	private static int slotN;

	private static float NextSlotY()
	{
		int frameCount = GTA.Game.FrameCount;
		if (frameCount != slotFrame)
		{
			slotFrame = frameCount;
			slotN = 0;
		}
		return 910f - 48f * slotN++;
	}

	public static void HintLine(string text)
	{
		if (!Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE))
		{
			float num = Gfx.TextWidth(text, 0.32f) + 40f;
			float x = (Gfx.VW - num) / 2f;
			float num2 = NextSlotY();
			Gfx.Rect(x, num2, num, 40f, Theme.Panel);
			Gfx.Rect(x, num2, 3f, 40f, new Col(80, 160, 255));
			Gfx.TextMid(text, Gfx.VW / 2f, num2 + 20f, 0.32f, Theme.Text, Align.Center);
		}
	}

	public static void KeyPrompt(string key, string text)
	{
		if (Pad.Active)
		{
			string spec = Pad.Spec(key);
			float num = Ui.PadIconsWidth(spec);
			float num2 = Gfx.TextWidth(text, 0.34f) + num + 40f;
			float num3 = 40f;
			float num4 = (Gfx.VW - num2) / 2f;
			float num5 = NextSlotY();
			Gfx.Rect(num4, num5, num2, num3, Theme.Panel.WithAlpha(220));
			Ui.PadIcons(spec, num4 + 10f, num5 + num3 / 2f);
			Gfx.TextMid(text, num4 + num + 24f, num5 + num3 / 2f, 0.34f, Theme.Text);
		}
		else
		{
			float num6 = Math.Max(24f, Gfx.TextWidth(key, 0.3f) + 14f);
			float num7 = Gfx.TextWidth(text, 0.34f) + num6 + 46f;
			float num8 = 40f;
			float num9 = (Gfx.VW - num7) / 2f;
			float num10 = NextSlotY();
			Gfx.Rect(num9, num10, num7, num8, Theme.Panel.WithAlpha(220));
			Gfx.Rect(num9 + 8f, num10 + 8f, num6, 24f, Theme.Text);
			Gfx.TextMid(key, num9 + 8f + num6 / 2f, num10 + num8 / 2f, 0.3f, new Col(15, 15, 18), Align.Center);
			Gfx.TextMid(text, num9 + num6 + 20f, num10 + num8 / 2f, 0.34f, Theme.Text);
		}
	}

	private static float WarPanel(GangWar gw, WarState w, float x, float y)
	{
		Gang gang = gw.S.Find(w.Attacker);
		Gang gang2 = gw.S.Find(w.Defender);
		if (gang == null || gang2 == null)
		{
			return 0f;
		}
		Gfx.Rect(x, y, 340f, 92f, Theme.Panel.WithAlpha(215));
		Gfx.Rect(x, y, 170f, 4f, Col.Rgb(gang.Color));
		Gfx.Rect(x + 170f, y, 170f, 4f, Col.Rgb(gang2.Color));
		Gfx.Text(Loc.T("hud.gangwar").ToUpperInvariant(), x + 18f, y + 12f, 0.26f, Theme.Muted);
		Squad squad = gw.Wars.RaidOf(w);
		Session session = gw.Ai.SessionFor(w.District);
		int num = ((squad != null) ? (squad.Alive + squad.ToSpawn) : 0);
		int num2 = ((session != null) ? (session.Alive + session.Pending.Count) : 0);
		float num3 = 152f;
		Gfx.Text(Gfx.Fit($"{gang.Name}  {num}", num3 - 8f, 0.3f), x + 18f, y + 34f, 0.3f, Col.Rgb(gang.Color));
		Gfx.Text(Gfx.Fit($"{num2}  {gang2.Name}", num3 - 8f, 0.3f), x + 340f - 18f, y + 34f, 0.3f, Col.Rgb(gang2.Color), Align.Right);
		string myGangId = gw.S.MyGangId;
		Gfx.Text(Gfx.Fit((w.Attacker == myGangId || w.Defender == myGangId) ? Loc.T("hud.war.help") : Loc.T("hud.war.watch"), 304f, 0.26f), x + 18f, y + 62f, 0.26f, Theme.Text);
		return 92f;
	}

	private static float NeutralPanel(GangWar gw, NeutralCapture n, float x, float y)
	{
		Gang gang = gw.S.Find(gw.S.MyGangId);
		if (gang == null)
		{
			return 0f;
		}
		Gfx.Rect(x, y, 340f, 100f, Theme.Panel.WithAlpha(215));
		Gfx.Rect(x, y, 4f, 100f, Theme.Muted);
		Gfx.Text(Loc.T("hud.neutral").ToUpperInvariant(), x + 18f, y + 10f, 0.26f, Theme.Muted);
		float num = n.Progress / Math.Max(1f, gw.S.NeutralCaptureSeconds);
		Gfx.Text(string.Format("{0}  {1}/{2:0} {3}", Loc.T("hud.capture"), Math.Floor(n.Progress), gw.S.NeutralCaptureSeconds, Loc.T("hud.sec")), x + 18f, y + 30f, 0.3f, Theme.Text);
		Gfx.Rect(x + 18f, y + 56f, 304f, 6f, Theme.Off);
		Gfx.Rect(x + 18f, y + 56f, 304f * num, 6f, Col.Rgb(gang.Color));
		Col c = Theme.Muted;
		bool flag = (int)(Ui.Time * 3f) % 2 == 0;
		string s;
		if (n.LeftAt >= 0f)
		{
			float num2 = Math.Max(0f, n.LeftAt + gw.S.ReturnSeconds - Ui.Time);
			s = string.Format("{0}  {1} {2}", Loc.T("hud.return"), Math.Ceiling(num2), Loc.T("hud.sec"));
			c = ((flag || num2 > 10f) ? Theme.Accent : Theme.Text);
		}
		else if (n.Invasion != null && !n.Invasion.Wiped)
		{
			Gang gang2 = gw.S.Find(n.Invasion.GangId);
			s = string.Format("{0}: {1}  {2}", Loc.T("hud.invasion"), gang2?.Name, n.Invasion.Alive + n.Invasion.ToSpawn);
			c = Theme.Accent;
		}
		else if (!n.CanAfford)
		{
			s = string.Format("{0} {1} {2} ({3} {4})", Loc.T("cost.need"), gw.S.NeutralCost, Loc.T("eco.res"), Loc.T("cost.have"), gw.Map.TotalResources(gw.S.MyGangId, gw.S));
			c = Theme.Accent;
		}
		else if (n.CompanionsNear < gw.S.NeutralMinCompanions)
		{
			s = string.Format("{0}  {1}/{2}", Loc.T("hud.needcrew"), n.CompanionsNear, gw.S.NeutralMinCompanions);
			c = Theme.Accent;
		}
		else
		{
			s = Loc.T("hud.holding");
		}
		Gfx.Text(Gfx.Fit(s, 304f, 0.28f), x + 18f, y + 72f, 0.28f, c);
		return 100f;
	}

	private static float DistrictPanel(GangWar gw, Session s, float x, float y)
	{
		Gang gang = gw.S.Find(s.GangId);
		if (gang == null)
		{
			return 0f;
		}
		bool num = gang.Id == gw.S.MyGangId;
		bool flag = s == gw.Ai.WarAway && s != gw.Ai.Active;
		float num2 = ((!num) ? 96f : ((gw.Ai.OwnTurfWantedLeft > 0f) ? 120f : 96f));
		Col c = Col.Rgb(gang.Color);
		Gfx.Rect(x, y, 340f, num2, Theme.Panel.WithAlpha(215));
		Gfx.Rect(x, y, 4f, num2, c);
		Gfx.Text(Loc.T(num ? "hud.own" : "hud.territory").ToUpperInvariant(), x + 18f, y + 10f, 0.26f, Theme.Muted);
		Gfx.Text(Gfx.Fit(gang.Name, 170f, 0.5f, 4), x + 18f, y + 26f, 0.5f, c, Align.Left, 4);
		Gfx.Text(string.Format("{0}: {1}/{2}", Loc.T("hud.members"), s.Alive + s.Pending.Count, Math.Max(s.Total, 0)), x + 340f - 16f, y + 12f, 0.26f, Theme.Muted, Align.Right);
		Gfx.Text(string.Format("{0}: {1}/100", Loc.T("plan.resources"), gw.Map.Resources(s.District)), x + 340f - 16f, y + 34f, 0.26f, Theme.Muted, Align.Right);
		if (num)
		{
			float ownTurfWantedLeft = gw.Ai.OwnTurfWantedLeft;
			if (ownTurfWantedLeft > 0f)
			{
				Gfx.Text(string.Format("{0}  {1} {2}", Loc.T("hud.copsleave"), Math.Ceiling(ownTurfWantedLeft), Loc.T("hud.sec")), x + 18f, y + num2 - 52f, 0.28f, Theme.Text);
			}
			FinanceLine(gw, x + 18f, y + num2 - 28f, 304f);
			return num2;
		}
		float num3 = y + num2 - 28f;
		bool flag2 = (int)(Ui.Time * 3f) % 2 == 0;
		if (flag)
		{
			float num4 = Math.Max(0f, s.LeftAt + gw.S.ReturnSeconds - Ui.Time);
			Gfx.Text(string.Format("{0}  {1} {2}", Loc.T("hud.return"), Math.Ceiling(num4), Loc.T("hud.sec")), x + 18f, num3, 0.3f, (flag2 || num4 > 10f) ? Theme.Accent : Theme.Text);
			return num2;
		}
		switch (s.Alert)
		{
		case Alert.Calm:
		{
			if (s.Idle <= 0.05f)
			{
				Gfx.Text(Loc.T("hud.calm"), x + 18f, num3, 0.28f, Theme.Muted);
				break;
			}
			float num6 = Math.Min(1f, s.Idle / gw.S.NoticeSeconds);
			Gfx.Text(Loc.T("hud.watching"), x + 18f, num3, 0.28f, Theme.Text);
			Gfx.Rect(x + 150f, num3 + 8f, 172f, 6f, Theme.Off);
			Gfx.Rect(x + 150f, num3 + 8f, 172f * num6, 6f, Col.Lerp(new Col(240, 200, 60), Theme.Accent, num6));
			break;
		}
		case Alert.Provoked:
		{
			float num5 = Math.Max(0f, s.FireAt - Ui.Time);
			Gfx.Text(string.Format("{0}  {1} {2}", Loc.T("hud.leave"), Math.Ceiling(num5), Loc.T("hud.sec")), x + 18f, num3, 0.3f, (flag2 || num5 > 10f) ? Theme.Accent : Theme.Text);
			break;
		}
		case Alert.Hostile:
			Gfx.Text(Gfx.Fit(Loc.T("hud.war"), 306f, 0.3f), x + 18f, num3, 0.3f, Theme.Accent);
			break;
		}
		return num2;
	}

	private static void CrewPanel(GangWar gw, float x, float y)
	{
		Gang gang = gw.S.Find(gw.S.MyGangId);
		if (gang != null && gw.Ai.CompanionCount != 0)
		{
			Gfx.Rect(x, y, 340f, 36f, Theme.Panel.WithAlpha(200));
			Gfx.Rect(x, y, 4f, 36f, Col.Rgb(gang.Color));
			Gfx.TextMid(string.Format("{0}  {1}/{2}", Loc.T("hud.crew"), gw.Ai.CompanionCount, gw.Crew.MaxActive), x + 18f, y + 18f, 0.32f, Col.Rgb(gang.Color));
		}
	}

	private static void RecruitPrompt(GangWar gw)
	{
		if (gw.Ai.AimedAtRecruitable)
		{
			string s = (gw.Ai.AimedIsCompanion ? Loc.T("hud.dismiss") : Loc.T("hud.recruit"));
			float num = Gfx.TextWidth(s, 0.34f) + 70f;
			float num2 = 40f;
			float num3 = (Gfx.VW - num) / 2f;
			float num4 = NextSlotY();
			Gfx.Rect(num3, num4, num, num2, Theme.Panel.WithAlpha(220));
			Gfx.Rect(num3 + 8f, num4 + 8f, 24f, 24f, Theme.Text);
			Gfx.TextMid("E", num3 + 20f, num4 + num2 / 2f, 0.34f, new Col(15, 15, 18), Align.Center);
			Gfx.TextMid(s, num3 + 44f, num4 + num2 / 2f, 0.34f, Theme.Text);
		}
	}
}
