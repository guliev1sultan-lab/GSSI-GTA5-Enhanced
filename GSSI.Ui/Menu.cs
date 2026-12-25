using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Gangs;
using GSSI.Items;
using GSSI.Jobs;
using GSSI.Property;

namespace GSSI.Ui;

public partial class Menu
{
	private enum Page
	{
		Home,
		Hub,
		Planning,
		Gangs,
		Settings,
		Inventory,
		Trade,
		Politics,
		Powers,
		Achievements,
		Finale,
		Crew,
		Extras,
		ModSettings,
		ExtrasSa,
		ExtrasOnline,
		ExtrasMisc,
		Market,
		Stash,
		TerrEditor,
		Guards,
		Business,
		Player,
		Internet,
		Bank,
		MapShop
	}

	private enum EditorTab
	{
		General,
		Skins,
		Vehicles,
		Territories
	}

	private enum ExtrasKind
	{
		Sa,
		Online,
		Misc
	}

	private class BalanceRow
	{
		public string Key;

		public string Unit;

		public string Label;

		public int Min;

		public int Max;

		public Func<int> Get;

		public Action<int> Set;

		public bool Section => Get == null;
	}

	private int achTab;

	private int achScroll;

	private int crewScroll;

	private string crewSelected;

	private const int TileCount = 8;

	public const string Version = "Beta 0.7.0";

	private readonly GangWar gw;

	private Page page;

	private float openT;

	private bool wantOpen;

	private bool inventoryDirect;

	private string selectedGang;

	private int gangScroll;

	private int skinScroll;

	private int vehicleScroll;

	private EditorTab tab;

	private string newModel = "";

	private string confirmDeleteId;

	private float confirmDeleteUntil;

	private int resetStep;

	private string pendingDifficulty;

	private Action pendingLayout;

	private readonly ItemsFeature items;

	private const float LogoH = 96f;

	private const float LogoAspect = 3.7771204f;

	private static (float x, float y, float w, float h) tooltipBox;

	public SideJobs Jobs;

	public RealEstate Estate;

	private string extSelected;

	private bool otEditor;

	private string otQuery = "";

	private string otLastQuery = "";

	private int otScroll;

	private Dictionary<int, string> otNames;

	private const string PropertyId = "property";

	private int propScroll;

	private const string SkinId = "skin";

	private string skinQuery = "";

	private string skinLastQuery = "";

	private int skinListScroll;

	private bool skinLookTab;

	private string skinHover;

	private float skinHoverSince;

	private static readonly string[] SkinParts = new string[12]
	{
		"head", "beard", "hair", "torso", "legs", "bag", "shoes", "acc", "under", "armor",
		"decal", "top"
	};

	private int skinLookScroll;

	private const string DensityId = "density";

	private string lastQuery = "";

	private int balanceScroll;

	private int invTab;

	private int invScroll;

	private string invSelected;

	private int marketScroll;

	private int marketSellScroll;

	private int modBalanceScroll;

	private float camX;

	private float camY;

	private float mapScale;

	private bool mapFitted;

	private int hoverDistrict;

	private int selectedDistrict;

	private bool holdingsView;

	private bool pressing;

	private bool dragging;

	private float pressX;

	private float pressY;

	private float dragCamX;

	private float dragCamY;

	private int cacheRevision = -1;

	private bool cacheWorld;

	private readonly List<(float x1, float y1, float x2, float y2, Col color)> landRects = new List<(float, float, float, float, Col)>();

	private readonly List<(string name, Vector2 at)> areaLabels = new List<(string, Vector2)>();

	private readonly Dictionary<int, Vector2> districtCenters = new Dictionary<int, Vector2>();

	private float boundsX1;

	private float boundsY1;

	private float boundsX2;

	private float boundsY2;

	private static readonly Col Water = new Col(12, 24, 38);

	private static readonly Col Land = new Col(44, 50, 61);

	private bool paintMode;

	private string paintGang = "";

	private const float MaxScale = 1.2f;

	private int polTab;

	private int polGangScroll;

	private int polLogScroll;

	private int polEvent;

	private string polGang;

	private string polRole;

	public GangPowers Powers;

	private int powerCar;

	private int stashTab;

	private int stashScroll;

	private int stashInvScroll;

	private bool stashAnywhere;

	private int tradeTab;

	private int tradeScroll;

	private int haggle;

	private int vehicleClassIndex;

	private string tradeSelected;

	private bool LayoutLocked
	{
		get
		{
			if (!gw.Map.Loaded)
			{
				return File.Exists(Storage.PathOf("territories.json"));
			}
			return true;
		}
	}

	public bool IsOpen => wantOpen;

	public bool OnHome => page == Page.Home;

	public bool Visible
	{
		get
		{
			if (!wantOpen)
			{
				return openT > 0.01f;
			}
			return true;
		}
	}

	public bool OnInventory
	{
		get
		{
			if (wantOpen)
			{
				return page == Page.Inventory;
			}
			return false;
		}
	}

	private bool DensityChanged
	{
		get
		{
			if (Jobs.PedDensity == 100)
			{
				return Jobs.TrafficDensity != 100;
			}
			return true;
		}
	}

	private Politics Pol => gw.Politics;

	public Shipments Ships { get; set; }

	private void DrawAchievements(float slide)
	{
		float num = (Gfx.VW - 1320f) / 2f;
		float num2 = 90f + slide;
		Panel(num, num2, 1320f, 900f);
		if (BackButton(num + 36f, num2 + 30f))
		{
			return;
		}
		Header(num + 36f + 60f, num2 + 30f, 1188f, Loc.T("ach.title"), string.Format("{0}: {1} / {2}", Loc.T("ach.earnedcount"), Stats.EarnedCount, Stats.All.Length), Loc.T("hint.back"));
		string[] array = new string[1] { Loc.T("inv.all") }.Concat(Stats.Categories.Select((string c) => Loc.T("ach.cat." + c))).ToArray();
		float num3 = num2 + 132f;
		float num4 = Math.Min(200f, (1248f - (float)(array.Length - 1) * 8f) / (float)array.Length);
		for (int i = 0; i < array.Length; i++)
		{
			if (Ui.Button("ach.tab." + i, num + 36f + (float)i * (num4 + 8f), num3, num4, 38f, array[i], (achTab == i) ? BtnStyle.Primary : BtnStyle.Ghost, enabled: true, 0.28f))
			{
				achTab = i;
				achScroll = 0;
			}
		}
		List<AchievementDef> list = (from a in Stats.All
			where achTab == 0 || a.Category == Stats.Categories[achTab - 1]
			orderby Stats.Earned(a.Id) descending, Math.Min(1.0, (double)Stats.Get(a.Stat) / (double)a.Goal) descending
			select a).ToList();
		float num5 = num3 + 56f;
		float num6 = num2 + 900f - 36f - num5;
		float num7 = 617f;
		int num8 = Math.Max(1, (int)(num6 / 96f));
		int count = (list.Count + 2 - 1) / 2;
		Ui.Scroll(ref achScroll, count, num8, (int r) => "ach.row." + r, num + 36f, num5, 1248f, (float)num8 * 96f);
		for (int j = 0; j < list.Count; j++)
		{
			int num9 = j / 2;
			if (num9 >= achScroll && num9 < achScroll + num8)
			{
				AchievementDef achievementDef = list[j];
				float num10 = num + 36f + (float)(j % 2) * (num7 + 14f);
				float num11 = num5 + (float)(num9 - achScroll) * 96f;
				bool flag = Stats.Earned(achievementDef.Id);
				long num12 = Math.Min(Stats.Get(achievementDef.Stat), achievementDef.Goal);
				Col col = new Col(242, 197, 17);
				Gfx.Rect(num10, num11, num7, 86f, flag ? Col.Lerp(Theme.Surface, col, 0.08f) : Theme.Surface);
				Gfx.Rect(num10, num11, 5f, 86f, flag ? col : Theme.Off);
				Gfx.Text(Gfx.Fit(Loc.T("ach." + achievementDef.Id), num7 - 200f, 0.32f), num10 + 20f, num11 + 10f, 0.32f, flag ? col : Theme.Text);
				Gfx.Text(Gfx.Fit(Loc.T("ach." + achievementDef.Id + ".d"), num7 - 40f, 0.28f), num10 + 20f, num11 + 42f, 0.28f, Theme.Muted);
				if (flag)
				{
					Gfx.Text(Stats.EarnedOn(achievementDef.Id), num10 + num7 - 16f, num11 + 12f, 0.28f, Theme.Dim, Align.Right);
					continue;
				}
				Gfx.Text($"{num12:N0} / {achievementDef.Goal:N0}", num10 + num7 - 16f, num11 + 12f, 0.28f, Theme.Muted, Align.Right);
				Gfx.Rect(num10 + 20f, num11 + 96f - 26f, num7 - 40f, 5f, Theme.Off);
				Gfx.Rect(num10 + 20f, num11 + 96f - 26f, (num7 - 40f) * (float)num12 / (float)achievementDef.Goal, 5f, Theme.Accent);
			}
		}
	}

	private void DrawCrew(float slide)
	{
		float num = (Gfx.VW - 1320f) / 2f;
		float num2 = 90f + slide;
		Panel(num, num2, 1320f, 900f);
		if (BackButton(num + 36f, num2 + 30f))
		{
			return;
		}
		Crew crew = gw.Crew;
		int num3 = crew.MaxActive - gw.S.MaxCompanions;
		string text = ((num3 < gw.S.CrewExtraMax && gw.S.CrewAuthorityStep > 0) ? string.Format("    {0} {1}", Loc.T("crew.next"), (num3 + 1) * gw.S.CrewAuthorityStep) : "");
		Header(num + 36f + 60f, num2 + 30f, 1188f, Loc.T("crew.title"), string.Format("{0}: {1} / {2}{3}", Loc.T("crew.active"), gw.Ai.CompanionCount, crew.MaxActive, text), Loc.T("hint.back"));
		List<Friend> list = (from f in crew.Friends
			orderby f.Dead, crew.IsActive(f.Id) descending, f.HospitalUntil > 0f, f.Level descending
			select f).ToList();
		float num4 = num2 + 140f;
		float num5 = 560f;
		float num6 = num2 + 900f - 36f - num4;
		if (list.Count == 0)
		{
			Gfx.Paragraph(Loc.T("crew.empty"), num + 36f, num4, num5, 0.32f, Theme.Muted);
			return;
		}
		if (crewSelected == null || crew.Get(crewSelected) == null)
		{
			crewSelected = list[0].Id;
		}
		int num7 = Math.Max(1, (int)(num6 / 66f));
		Ui.Scroll(ref crewScroll, list.Count, num7, (int i) => "crew." + list[i].Id, num + 36f, num4, num5, (float)num7 * 66f);
		for (int j = 0; j < list.Count; j++)
		{
			Friend friend = list[j];
			string text2 = "crew." + friend.Id;
			if (j < crewScroll || j >= crewScroll + num7)
			{
				Ui.Ghost(text2);
				continue;
			}
			float num8 = num4 + (float)(j - crewScroll) * 66f;
			bool flag = Ui.Reg(text2, num + 36f, num8, num5, 60f);
			bool flag2 = crewSelected == friend.Id;
			float t = Ui.Anim(text2, (flag2 || flag || Ui.Focused(text2)) ? 1f : 0f);
			Gfx.Rect(num + 36f, num8, num5, 60f, Col.Lerp(Theme.Surface, Theme.SurfaceHi, t));
			Gfx.Rect(num + 36f, num8, 5f, 60f, StatusColor(friend));
			if (flag2)
			{
				Gfx.Frame(num + 36f, num8, num5, 60f, 1f, Theme.Accent);
			}
			Gfx.Text(Gfx.Fit(friend.Name, num5 - 200f, 0.32f), num + 36f + 18f, num8 + 6f, 0.32f, friend.Dead ? Theme.Dim : (friend.Unique ? new Col(242, 197, 17) : Theme.Text));
			Gfx.Text(string.Format("{0} {1}  /  {2}  /  {3}", Loc.T("crew.level"), friend.Level + GssiLife.Reputation.MemberTitleSuffix(friend.Level), Loc.T("perk." + friend.Perk), StatusText(friend)), num + 36f + 18f, num8 + 36f, 0.28f, Theme.Muted);
			Hearts(friend, num + 36f + num5 - 18f, num8 + 10f);
			if (Ui.Activated(text2, flag) && crewSelected != friend.Id)
			{
				crewSelected = friend.Id;
				Gfx.Sound("SELECT");
			}
		}
		FriendCard(crew.Get(crewSelected), num + 36f + num5 + 24f, num4, 1248f - num5 - 24f, num6);
	}

	private Col StatusColor(Friend f)
	{
		if (!f.Dead)
		{
			if (!gw.Crew.IsActive(f.Id))
			{
				if (!(f.HospitalUntil > gw.S.PlayTime))
				{
					return new Col(80, 200, 100);
				}
				return Theme.Accent;
			}
			return new Col(80, 160, 255);
		}
		return Theme.Off;
	}

	private string StatusText(Friend f)
	{
		if (f.Dead)
		{
			return Loc.T("crew.dead");
		}
		if (f.Councillor)
		{
			return Loc.T("crew.oncouncil");
		}
		if (gw.Crew.IsActive(f.Id))
		{
			return Loc.T("crew.withyou");
		}
		if (f.HospitalUntil > gw.S.PlayTime)
		{
			return string.Format("{0} {1} {2}", Loc.T("crew.inhospital"), Math.Ceiling((f.HospitalUntil - gw.S.PlayTime) / 60f), Loc.T("set.min"));
		}
		return Loc.T("crew.ready");
	}

	private static void Hearts(Friend f, float x, float y)
	{
		for (int i = 0; i < 3; i++)
		{
			bool flag = i < f.Lives && !f.Dead;
			HeartIcon(x - (float)(3 - i) * 22f, y, 18f, flag ? new Col(230, 60, 70) : Theme.Off);
		}
	}

	private static void HeartIcon(float x, float y, float s, Col c)
	{
		float num = s / 6f;
		Gfx.Rect(x + num * 0.5f, y, num * 2f, num, c);
		Gfx.Rect(x + num * 3.5f, y, num * 2f, num, c);
		Gfx.Rect(x, y + num, s, num * 2f, c);
		Gfx.Rect(x + num, y + num * 3f, num * 4f, num, c);
		Gfx.Rect(x + num * 2f, y + num * 4f, num * 2f, num, c);
		Gfx.Rect(x + num * 2.5f, y + num * 5f, num, num * 0.8f, c);
	}

	private void FriendCard(Friend f, float x, float y, float w, float h)
	{
		Gfx.Rect(x, y, w, h, Theme.Surface);
		if (f == null)
		{
			return;
		}
		Crew crew = gw.Crew;
		Gfx.Rect(x, y, w, 4f, StatusColor(f));
		float num = 150f;
		Gfx.Rect(x + 20f, y + 20f, num, num, new Col(18, 21, 28));
		if (!f.Dead)
		{
			string text = Portraits.Get("fr." + f.Id, f.Model, f.Look);
			if (text != null)
			{
				Gfx.Sprite(text, text, x + 20f, y + 20f, num, num);
			}
		}
		float x2 = x + num + 40f;
		float maxWidth = w - num - 60f;
		float num2 = y + 20f + Gfx.Paragraph(f.Name, x2, y + 16f, maxWidth, 0.48f, f.Unique ? new Col(242, 197, 17) : Theme.Text, 4) + 6f;
		if (f.Unique)
		{
			Gfx.TextFit(Loc.T("crew.unique"), x2, num2, maxWidth, 0.28f, new Col(242, 197, 17));
			num2 += 24f;
		}
		Gfx.TextFit(StatusText(f), x2, num2, maxWidth, 0.28f, StatusColor(f));
		Hearts(f, x + w - 20f, y + 24f);
		float num3 = y + num + 40f;
		Label(string.Format("{0} {1} / {2}", Loc.T("crew.level"), f.Level, 10) + GssiLife.Reputation.MemberTitleSuffix(f.Level), x + 20f, num3);
		Gfx.Text(string.Format("{0}: {1}", Loc.T("crew.kills"), f.Kills), x + w - 20f, num3, 0.28f, Theme.Muted, Align.Right);
		num3 += 26f;
		float num4 = ((f.Level >= 10) ? 1f : ((float)(f.Xp % 100) / 100f));
		Gfx.Rect(x + 20f, num3, w - 40f, 8f, Theme.Off);
		Gfx.Rect(x + 20f, num3, (w - 40f) * num4, 8f, new Col(80, 160, 255));
		num3 += 26f;
		Gfx.TextFit(Loc.T("crew.levelinfo"), x + 20f, num3, w - 40f, 0.28f, Theme.Dim);
		num3 += 40f;
		Label(Loc.T("crew.perk"), x + 20f, num3);
		num3 += 26f;
		Gfx.TextFit(Loc.T("perk." + f.Perk), x + 20f, num3, w - 40f, 0.32f, Theme.Text);
		num3 += 34f;
		num3 += Gfx.Paragraph(Loc.T("perk." + f.Perk + ".d"), x + 20f, num3, w - 40f, 0.28f, Theme.Muted) + 20f;
		float num5 = y + h - 200f - 10f;
		if (!f.Dead)
		{
			bool num6 = crew.IsActive(f.Id);
			string text2 = (num6 ? null : crew.CantCall(f));
			if (num6)
			{
				if (Ui.Button("crew.recall", x + 20f, num5, w - 40f, 42f, Loc.T("crew.recall"), BtnStyle.Normal, enabled: true, 0.32f))
				{
					crew.Recall(f);
				}
			}
			else if (Ui.Button("crew.call", x + 20f, num5, w - 40f, 42f, text2 ?? Loc.T("crew.call"), BtnStyle.Primary, text2 == null, 0.32f))
			{
				string text3 = crew.CallOver(f);
				if (text3 != null)
				{
					Toast.Show(f.Name, text3, Theme.Accent);
				}
				else
				{
					Close();
				}
			}
			num5 += 50f;
			bool flag = f.Lives >= 3;
			if (Ui.Button("crew.life", x + 20f, num5, w - 40f, 42f, flag ? Loc.T("crew.fulllives") : string.Format("{0}  ${1:N0}", Loc.T("crew.buylife"), gw.S.CrewLifePrice), BtnStyle.Normal, !flag, 0.32f))
			{
				string text4 = crew.BuyLife(f);
				if (text4 != null)
				{
					Toast.Show(f.Name, text4, Theme.Accent);
				}
			}
			num5 += 50f;
			bool flag2 = f.Level >= 10;
			if (Ui.Button("crew.train", x + 20f, num5, w - 40f, 42f, flag2 ? Loc.T("crew.maxlevel") : string.Format("{0}  ${1:N0}", Loc.T("crew.train"), crew.TrainPrice(f)), BtnStyle.Normal, !flag2, 0.32f))
			{
				string text5 = crew.Train(f);
				if (text5 != null)
				{
					Toast.Show(f.Name, text5, Theme.Accent);
				}
			}
			num5 += 50f;
		}
		if (Ui.Button("crew.forget." + f.Id, x + 20f, num5, w - 40f, 42f, Loc.T(f.Dead ? "crew.remove" : "crew.forget"), BtnStyle.Danger, !f.Councillor, 0.28f))
		{
			crew.Forget(f);
			crewSelected = null;
			Portraits.ReleaseAll();
		}
	}

	private void Layout(Action change)
	{
		if (resetStep <= 0)
		{
			if (!LayoutLocked)
			{
				change();
				return;
			}
			pendingLayout = change;
			resetStep = 1;
			Ui.ResetFocus();
		}
	}

	internal static Menu Current;

	public Menu(GangWar gw, ItemsFeature items)
	{
		Current = this;
		this.gw = gw;
		this.items = items;
	}

	public void Open()
	{
		wantOpen = true;
		page = Page.Home;
		inventoryDirect = false;
		Ui.ResetFocus();
		Gfx.Sound("SELECT");
	}

	public void OpenInventory()
	{
		wantOpen = true;
		page = Page.Inventory;
		inventoryDirect = true;
		Ui.ResetFocus();
		Gfx.Sound("SELECT");
	}

	public void Close()
	{
		wantOpen = false;
		Portraits.ReleaseAll();
		Ui.ResetFocus();
		Gfx.Sound("BACK");
	}

	public void Back()
	{
		if (resetStep > 0)
		{
			resetStep = 0;
			pendingDifficulty = null;
			pendingLayout = null;
			Ui.ResetFocus();
			Gfx.Sound("BACK");
		}
		else if (page == Page.Home || page == Page.Trade || page == Page.Market || page == Page.Stash || page == Page.Finale || (page == Page.Inventory && inventoryDirect))
		{
			Close();
		}
		else if (page == Page.Internet && netFromMap)
		{
			netFromMap = false;
			page = Page.MapShop;
			Ui.ResetFocus();
			Gfx.Sound("BACK");
		}
		else if (page == Page.TerrEditor)
		{
			page = Page.Gangs;
			Ui.ResetFocus();
			Gfx.Sound("BACK");
		}
		else
		{
			page = ((page == Page.Planning || page == Page.Gangs || page == Page.Settings || page == Page.Politics || page == Page.Powers || page == Page.Crew) ? Page.Hub : ((page == Page.ExtrasSa || page == Page.ExtrasOnline || page == Page.ExtrasMisc) ? Page.Extras : Page.Home));
			Ui.ResetFocus();
			Gfx.Sound("BACK");
		}
	}

	public void Draw()
	{

		RunPendingOpen();
		openT = Ui.Anim("menu#open", wantOpen ? 1f : 0f, 12f);
		if (!wantOpen && openT < 0.01f)
		{
			openT = 0f;
			return;
		}
		Gfx.Opacity = openT;
		Gfx.Rect(0f, 0f, Gfx.VW, 1080f, Theme.Backdrop);
		if (wantOpen)
		{
			Ui.BeginFrame();
		}
		float slide = (1f - openT) * 24f;
		Ui.Blocked = resetStep > 0;
		if (tooltipBox.w > 0f && resetStep == 0)
		{
			Gfx.SetMask(tooltipBox.x, tooltipBox.y, tooltipBox.w, tooltipBox.h);
		}
		tooltipBox = (x: 0f, y: 0f, w: 0f, h: 0f);
		if (resetStep == 0)
		{
			switch (page)
			{
			case Page.Home:
				DrawHome(slide);
				break;
			case Page.Hub:
				DrawHub(slide);
				break;
			case Page.Planning:
				DrawPlanning(slide);
				break;
			case Page.TerrEditor:
				DrawTerritoryEditor(slide);
				break;
			case Page.Gangs:
				DrawGangs(slide);
				break;
			case Page.Settings:
				DrawSettings(slide);
				break;
			case Page.Inventory:
				DrawInventory(slide);
				break;
			case Page.Trade:
				DrawTrade(slide);
				break;
			case Page.Market:
				DrawMarket(slide);
				break;
			case Page.Stash:
				DrawStash(slide);
				break;
			case Page.Politics:
				DrawPolitics(slide);
				break;
			case Page.Powers:
				DrawPowers(slide);
				break;
			case Page.Achievements:
				DrawAchievements(slide);
				break;
			case Page.Finale:
				DrawFinale(slide);
				break;
			case Page.Crew:
				DrawCrew(slide);
				break;
			case Page.Extras:
				DrawExtras(slide);
				break;
			case Page.ExtrasSa:
				DrawExtrasSection(slide, ExtrasKind.Sa);
				break;
			case Page.ExtrasOnline:
				DrawExtrasSection(slide, ExtrasKind.Online);
				break;
			case Page.ExtrasMisc:
				DrawExtrasSection(slide, ExtrasKind.Misc);
				break;
			case Page.ModSettings:
				DrawModSettings(slide);
				break;
			case Page.Guards:
				DrawGuards(slide);
				break;
			case Page.Business:
				DrawBusiness(slide);
				break;
			case Page.Player:
				DrawPlayer(slide);
				break;
			case Page.Internet:
				DrawInternet(slide);
				break;
			case Page.MapShop:
				DrawMapShop(slide);
				break;
			case Page.Bank:
				DrawBank(slide);
				break;
			}
		}
		Ui.Blocked = false;
		Gfx.ClearMask();
		if (Ui.Tooltip != null && resetStep == 0)
		{
			DrawTooltip(Ui.Tooltip);
		}
		if (resetStep > 0)
		{
			DrawResetDialog();
		}
		if (wantOpen)
		{
			Ui.EndFrame();
		}
		Gfx.Opacity = 1f;
	}

	private void Header(float x, float y, float w, string title, string subtitle, string hint)
	{

		float hintW = Math.Min(w * 0.4f, Gfx.TextWidth(hint, SzSmall) + 24f);
		Gfx.Rect(x, y, 4f, 84f, Theme.Accent);
		Gfx.TextFit(title, x + 22f, y - 6f, w - 22f - hintW, 0.8f, Theme.Text, Align.Left, 4);
		Gfx.TextFit(subtitle.ToUpperInvariant(), x + 24f, y + 58f, w - 24f - hintW, SzSmall, Theme.Muted);
		PadHint(hint, x + w, y + 12f);
	}

	private static void PadHint(string hint, float right, float y)
	{

		int num = hint.IndexOf("  ", StringComparison.Ordinal);
		if (!Pad.Active || num < 0)
		{
			Gfx.Text(hint, right, y, SzSmall, Theme.Dim, Align.Right);
			return;
		}
		string s = hint.Substring(num).Trim();
		float num2 = Gfx.TextWidth(s, SzSmall);
		Gfx.Text(s, right, y, SzSmall, Theme.Dim, Align.Right);
		Ui.PadIcons("B", right - num2 - 34f, y + 12f, 22f);
	}

	private static void Label(string text, float x, float y, float maxW = 560f)
	{
		Gfx.TextFit(text.ToUpperInvariant(), x, y, maxW, 0.28f, Theme.Muted);
	}

	private static void Panel(float x, float y, float w, float h)
	{
		Gfx.Rect(x, y, w, h, Theme.Panel);
		Gfx.Rect(x, y, w, 2f, Theme.Accent.WithAlpha(160));
	}

	private bool BackButton(float x, float y)
	{
		if (!Ui.Button("page.back", x, y, 44f, 84f, "<", BtnStyle.Ghost, enabled: true, 0.5f))
		{
			return false;
		}
		Back();
		return true;
	}

	private void Go(Page p)
	{
		page = p;
		Ui.ResetFocus();
		Gfx.Sound("SELECT");
	}

	private static void LogoSubtitle(float lx, float ly)
	{
		float num = 362.60355f;
		float x = lx + num * 0.4016f;
		float num2 = num * 0.589f;
		float scale = Math.Min(0.34f, 0.3f * num2 / Math.Max(1f, Gfx.TextWidth("SINGLEPLAYER OVERHAUL", 0.3f)));
		Gfx.TextMid("SINGLEPLAYER OVERHAUL", x, ly + 72.96f, scale, new Col(205, 208, 214));
	}

	private const float SzTitle = 0.55f;
	private const float SzBody = 0.32f;
	private const float SzSmall = 0.28f;
	private static string T(string ru, string en) => GSSI.Guards.Guards.L(ru, en);

	private const bool HeistsTileOn = false;

	private void DrawHome(float slide)
	{

		float HW = Math.Min(Gfx.VW - 48f, 1480f);
		float num = (Gfx.VW - HW) / 2f;

		int[] order = HeistsTileOn ? new[] { 0, 5, 6, 7, 8, 1, 9, 10, 2, 3, 4 } : new[] { 0, 5, 6, 7, 8, 1, 9, 2, 3, 4 };
		int cols = order.Length % 5 == 0 ? 5 : 4;
		int rows = (order.Length + cols - 1) / cols;
		float num4 = rows == 2 ? 200f : 140f;
		float gap = 16f;
		float PH = 144f + rows * num4 + (rows - 1) * gap + 68f;
		float num2 = (1080f - PH) / 2f + slide;
		Gfx.Rect(num, num2, HW, PH, Theme.Panel);
		Gfx.Rect(num, num2, HW, 2f, Theme.Accent.WithAlpha(160));
		if (resetStep > 0 || !Icons.Draw("logo", num + 32f, num2 + 24f, 362.60355f, 96f, 1f))
		{
			Header(num + 32f, num2 + 32f, HW - 64f, Loc.T("mod.title"), Loc.T("mod.subtitle"), Loc.T("hint.close"));
		}
		else
		{
			LogoSubtitle(num + 32f, num2 + 24f);
			PadHint(Loc.T("hint.close"), num + HW - 32f, num2 + 44f);
		}
		float num3 = (HW - 64f - gap * (cols - 1)) / cols;
		float num5 = num2 + 144f;
		for (int k = 0; k < order.Length; k++)
		{
			int i = order[k];
			float x = num + 32f + (float)(k % cols) * (num3 + gap);
			float y = num5 + (float)(k / cols) * (num4 + gap);
			switch (i)
			{
			case 0:
				GangWarTile(x, y, num3, num4);
				break;
			case 1:
				FeatureTile("tile.inv", "02", T("Инвентарь", "Inventory"), T("Найденные вещи", "Things you found"), x, y, num3, num4, delegate
				{
					inventoryDirect = false;
					Go(Page.Inventory);
				});
				break;
			case 2:
				FeatureTile("tile.ach", "03", T("Достижения", "Achievements"), string.Format("{0} / {1}", Stats.EarnedCount, Stats.All.Length), x, y, num3, num4, delegate
				{
					Go(Page.Achievements);
				});
				break;
			case 3:
				FeatureTile("tile.extras", "04", T("Прочее", "Other"), T("Режимы, трафик, население", "Modes, traffic, population"), x, y, num3, num4, delegate
				{
					Go(Page.Extras);
				});
				break;
			case 4:
				FeatureTile("tile.settings", "05", T("Настройки", "Settings"), T("Язык, клавиши, баланс", "Language, keys, balance"), x, y, num3, num4, delegate
				{
					Go(Page.ModSettings);
				}, gear: true);
				break;
			case 5:
				FeatureTile("tile.guards", "06", T("Охрана", "Bodyguards"), (GuardsFeature != null) ? (T("Нанято: ", "Hired: ") + GuardsFeature.Alive) : T("Телохранители", "Bodyguards"), x, y, num3, num4, delegate
				{
					Go(Page.Guards);
				});
				break;
			case 6:
				FeatureTile("tile.biz", "07", T("Бизнесы", "Businesses"), (GssiLife.GssiLifeScript.Instance != null) ? (T("Ваших: ", "Yours: ") + GssiLife.GssiLifeScript.Instance.OwnedBusinesses().Count) : "", x, y, num3, num4, delegate
				{
					Go(Page.Business);
				});
				break;
			case 7:
				FeatureTile("tile.bank", "08", T("Банк", "Bank"), BankTileDesc(), x, y, num3, num4, delegate
				{
					Go(Page.Bank);
				});
				break;
			case 8:
				FeatureTile("tile.player", "09", T("Игрок", "Player"), T("Телепорт, бессмертие, патроны", "Teleport, god mode, ammo"), x, y, num3, num4, delegate
				{
					Go(Page.Player);
				});
				break;
			case 9:
				FeatureTile("tile.net", "10", T("Интернет", "Internet"), T("Сайты и магазины", "Sites and shops"), x, y, num3, num4, delegate
				{
					netFromMap = false;
					Go(Page.Internet);
				});
				break;
			default:
				FeatureTile("tile.heists", "11", T("Ограбления", "Heists"), T("Банки, Кайо-Перико", "Banks, Cayo Perico"), x, y, num3, num4, delegate
				{
					Close();
					GssiLife.Heists.HeistMenu.Open();
				});
				break;
			}
		}
		float fy = num5 + rows * num4 + (rows - 1) * gap + 24f;
		string text = "GSSI  ·  gssiai.com";
		if (Pad.Active)
		{
			string spec = Pad.Spec(gw.S.MenuKey);
			float num6 = Ui.PadIconsWidth(spec, 22f);
			float num7 = Gfx.TextWidth("—  " + text, SzSmall);
			float num8 = num + (HW - num6 - 14f - num7) / 2f;
			Ui.PadIcons(spec, num8, fy + 22f, 22f);
			Gfx.TextMid("—  " + text, num8 + num6 + 14f, fy + 22f, SzSmall, Theme.Dim);
		}
		else
		{
			Gfx.TextMid(gw.S.MenuKey + "  —  " + text, num + HW / 2f, fy + 22f, SzSmall, Theme.Dim, Align.Center);
		}
		if (TrashButton("home.reset", num + HW - 32f - 44f, fy, 44f, 44f))
		{
			resetStep = 1;
			Ui.ResetFocus();
		}
		if (Ui.Hover(num + HW - 32f - 44f, fy, 44f, 44f))
		{
			Ui.Tooltip = T("Сбросить весь прогресс мода", "Reset all mod progress");
		}
	}

	private bool TrashButton(string id, float x, float y, float w, float h)
	{
		bool flag = Ui.Reg(id, x, y, w, h);
		float t = Ui.Anim(id, (Ui.Focused(id) || flag) ? 1f : 0f);
		Gfx.Rect(x, y, w, h, Col.Lerp(Theme.Surface, new Col(70, 28, 32), t));
		Gfx.Frame(x, y, w, h, 1f, Col.Lerp(Theme.Border, Theme.Accent, t));
		Col c = Col.Lerp(Theme.Muted, Theme.Text, t);
		float num = x + w / 2f;
		float num2 = y + 11f;
		Gfx.Rect(num - 4f, num2, 8f, 3f, c);
		Gfx.Rect(num - 11f, num2 + 3f, 22f, 3f, c);
		Gfx.Rect(num - 8f, num2 + 8f, 16f, 15f, c);
		Col c2 = Col.Lerp(Theme.Surface, new Col(70, 28, 32), t);
		for (int i = -1; i <= 1; i++)
		{
			Gfx.Rect(num + (float)i * 4.5f - 1f, num2 + 11f, 2f, 9f, c2);
		}
		bool num3 = Ui.Activated(id, flag);
		if (num3)
		{
			Gfx.Sound("SELECT");
		}
		return num3;
	}

	private static void DrawTooltip(string text)
	{
		float num = Math.Min(560f, Gfx.TextWidth(text, 0.32f)) + 28f;
		float num2 = (float)Gfx.Wrap(text, num - 28f, 0.32f).Count * Gfx.LineAdvance(0.32f) + 20f;
		float num3 = Math.Min(Ui.MX + 18f, Gfx.VW - num - 8f);
		float num4 = Ui.MY + 24f;
		if (num4 + num2 > 1072f)
		{
			num4 = Ui.MY - num2 - 12f;
		}
		Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 7);
		Gfx.Rect(num3, num4, num, num2, new Col(8, 10, 14, 250));
		Gfx.Frame(num3, num4, num, num2, 1f, Theme.Accent);
		Gfx.Paragraph(text, num3 + 14f, num4 + 10f - 4f, num - 28f, 0.32f, Theme.Text);
		tooltipBox = (x: num3, y: num4, w: num, h: num2);
		Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 4);
	}

	private void DrawResetDialog()
	{
		float num = (Gfx.VW - 640f) / 2f;
		float num2 = 360f;
		Gfx.Rect(0f, 0f, Gfx.VW, 1080f, new Col(0, 0, 0, 150));
		Gfx.Rect(num, num2, 640f, 360f, Theme.Panel.WithAlpha(255));
		Gfx.Rect(num, num2, 640f, 3f, Theme.Accent);
		bool flag = resetStep == 2;
		bool num3 = pendingDifficulty != null;
		bool flag2 = pendingLayout != null;
		string s = ((num3 && !flag) ? (Loc.T("diff.change") + ": " + Difficulty.Name(pendingDifficulty)) : ((flag2 && !flag) ? Loc.T("layout.change") : Loc.T(flag ? "reset.title2" : "reset.title1")));
		string s2 = ((num3 && !flag) ? Loc.T("diff.change.body") : ((flag2 && !flag) ? Loc.T("layout.change.body") : Loc.T(flag ? "reset.body2" : "reset.body1")));
		Gfx.Text(s, num + 36f, num2 + 26f, 0.62f, Theme.Text, Align.Left, 4);
		Gfx.Paragraph(s2, num + 36f, num2 + 86f, 568f, 0.32f, Theme.Muted);
		float num4 = 220f;
		float num5 = 48f;
		float y = num2 + 360f - num5 - 30f;
		if (Ui.Button("reset.cancel", num + 36f, y, num4, num5, Loc.T("reset.cancel"), BtnStyle.Normal, enabled: true, 0.32f))
		{
			resetStep = 0;
			pendingDifficulty = null;
			pendingLayout = null;
			Ui.ResetFocus();
		}
		else
		{
			if (!Ui.Button("reset.ok" + resetStep, num + 640f - 36f - num4, y, num4, num5, Loc.T(flag ? "reset.ok2" : "reset.ok1"), BtnStyle.Danger, enabled: true, 0.32f))
			{
				return;
			}
			if (!flag)
			{
				resetStep = 2;
				Ui.ResetFocus();
				return;
			}
			resetStep = 0;
			Powers?.Shutdown();
			Jobs?.Reset();
			Estate?.Reset();
			pendingLayout?.Invoke();
			if (pendingLayout != null)
			{
				Log.Write($"Territory layout changed: zones {gw.S.ZoneMin:0}-{gw.S.ZoneMax:0} m, districts {gw.S.DistrictSize} m.");
			}
			pendingLayout = null;
			gw.ResetAll(pendingDifficulty);
			items.Reset();
			Stats.Reset();
			if (pendingDifficulty != null)
			{
				Log.Write("Difficulty changed to " + pendingDifficulty + ".");
			}
			pendingDifficulty = null;
			selectedGang = null;
			gangScroll = (skinScroll = 0);
			Ui.ResetFocus();
			Toast.Show(Loc.T("reset.done1"), Loc.T("reset.done2"), Theme.Accent);
		}
	}

	private void GangWarTile(float x, float y, float w, float h)
	{
		float num = 58f;
		float num2 = 28f;
		float num3 = x + w - num - 16f;
		float num4 = y + h - num2 - 16f;
		bool flag = Ui.Reg("tile.gw", x, y, w, h);
		bool flag2 = Ui.Hover(num3 - 6f, num4 - 6f, num + 12f, num2 + 12f);
		float t = Ui.Anim("tile.gw", (Ui.Focused("tile.gw") || (flag && !flag2)) ? 1f : 0f);
		Gfx.Rect(x, y, w, h, Col.Lerp(Theme.Surface, Theme.SurfaceHi, t));
		Gfx.Frame(x, y, w, h, 1f, Col.Lerp(Theme.Border, Theme.Accent, t));
		List<Gang> gangs = gw.S.Gangs;
		float num5 = w / (float)Math.Max(1, gangs.Count);
		for (int i = 0; i < gangs.Count; i++)
		{
			Gfx.Rect(x + (float)i * num5, y, num5 + 0.5f, 5f, Col.Rgb(gangs[i].Color, gw.Enabled ? 255 : 90));
		}
		bool value = gw.Enabled;
		float maxWidth = w - 32f;
		Gfx.TextFit(T("Война банд", "Gang War"), x + 16f, y + 20f, maxWidth, SzTitle, Theme.Text, Align.Left, 4);
		Gfx.TextFit(T("Территории банд", "Gang territories"), x + 16f, y + 20f + Gfx.LineAdvance(SzTitle, 4) + 6f, maxWidth, SzBody, Theme.Muted);
		Gfx.TextMid(value ? Loc.T("on") : Loc.T("off"), num3 - 10f, num4 + num2 / 2f, SzBody, value ? Theme.Accent : Theme.Dim, Align.Right);
		if (!flag2 && Ui.Activated("tile.gw", flag))
		{
			Gfx.Sound("SELECT");
			OpenGangWarPage();
		}
		if (Ui.Toggle("tile.gw.switch", num3, num4, num, num2, ref value))
		{
			gw.SetEnabled(value);
		}
	}

	private void FeatureTile(string id, string number, string title, string desc, float x, float y, float w, float h, Action open, bool gear = false)
	{
		bool flag = Ui.Reg(id, x, y, w, h);
		float num = Ui.Anim(id, (Ui.Focused(id) || flag) ? 1f : 0f);
		Gfx.Rect(x, y, w, h, Col.Lerp(Theme.Surface, Theme.SurfaceHi, num));
		Gfx.Frame(x, y, w, h, 1f, Col.Lerp(Theme.Border, Theme.Accent, num));
		Gfx.Rect(x, y, w, 5f, Theme.Accent.WithAlpha(200));
		float pad = 16f;
		float iconRoom = 0f;
		if (gear && resetStep == 0)
		{
			iconRoom = 44f;
			if (!Icons.Draw("ui_gear", x + w - 50f, y + 18f, 34f, 0.7f + 0.3f * num))
			{
				Gear(x + w - 33f, y + 34f, Col.Lerp(Theme.Muted, Theme.Text, num));
			}
		}
		float maxWidth = w - 2f * pad;
		float ty = y + 20f;
		Gfx.TextFit(title, x + pad, ty, maxWidth - iconRoom, SzTitle, Theme.Text, Align.Left, 4);
		float dy = ty + Gfx.LineAdvance(SzTitle, 4) + 6f;
		int lines = (int)Math.Floor((y + h - 12f - dy) / Gfx.LineAdvance(SzBody));
		if (lines >= 1 && !string.IsNullOrEmpty(desc))
		{
			Gfx.ParagraphMax(desc, x + pad, dy, maxWidth, SzBody, Theme.Muted, Math.Min(lines, 3));
		}
		if (Ui.Activated(id, flag))
		{
			open();
		}
	}

	private static void Gear(float cx, float cy, Col c)
	{
		for (int i = 0; i < 8; i++)
		{
			double num = (double)i * Math.PI / 4.0;
			float num2 = cx + (float)Math.Cos(num) * 13f;
			float num3 = cy + (float)Math.Sin(num) * 13f;
			Gfx.Rect(num2 - 2.5f, num3 - 2.5f, 5f, 5f, c);
		}
		Gfx.Rect(cx - 10f, cy - 7f, 20f, 14f, c);
		Gfx.Rect(cx - 7f, cy - 10f, 14f, 20f, c);
		Gfx.Rect(cx - 3.5f, cy - 3.5f, 7f, 7f, Theme.Surface);
	}

	private void LockedTile(int i, float x, float y, float w, float h)
	{
		Gfx.Rect(x, y, w, h, Theme.Surface.WithAlpha(120));
		Gfx.Frame(x, y, w, h, 1f, Theme.Border.WithAlpha(120));
		Gfx.Text((i + 1).ToString("00"), x + 18f, y + 20f, 0.32f, Theme.Dim.WithAlpha(150));
		Gfx.Rect(x + 18f, y + 70f, w * 0.55f, 10f, Theme.Off.WithAlpha(110));
		Gfx.Rect(x + 18f, y + 90f, w * 0.35f, 10f, Theme.Off.WithAlpha(70));
		Gfx.Text(Loc.T("soon").ToUpperInvariant(), x + 18f, y + h - 44f, 0.28f, Theme.Dim.WithAlpha(170));
	}

	private void OpenGangWarPage()
	{
		page = Page.Hub;
		Ui.ResetFocus();
		if (selectedGang == null || gw.S.Find(selectedGang) == null)
		{
			selectedGang = gw.S.Gangs.FirstOrDefault()?.Id;
		}
	}

	private void OpenMap()
	{
		Close();
		Function.Call(Hash.ACTIVATE_FRONTEND_MENU, (int)StringHash.AtStringHash("FE_MENU_VERSION_SP_PAUSE"), false, -1);
	}

	private void DrawExtras(float slide)
	{
		float num = (Gfx.VW - 1040f) / 2f;
		float num2 = 310f + slide;
		Panel(num, num2, 1040f, 460f);
		if (BackButton(num + 40f, num2 + 34f))
		{
			return;
		}
		Header(num + 40f + 60f, num2 + 34f, 900f, Loc.T("ext.title"), Loc.T("ext.subtitle"), Loc.T("hint.back"));
		if (Jobs != null)
		{
			float num3 = 306.66666f;
			float h = 240f;
			float y = num2 + 160f;
			int count = Jobs.All.FindAll((SideJob j) => Jobs.IsEnabled(j.Id)).Count;
			FeatureTile("ext.tile.sa", "01", Loc.T("ext.sa"), string.Format("{0}  {1}/{2}", Loc.T("ext.sa.d"), count, Jobs.All.Count), num + 40f, y, num3, h, delegate
			{
				Go(Page.ExtrasSa);
			});
			FeatureTile("ext.tile.online", "02", Loc.T("ext.online"), Loc.T("ext.online.d"), num + 40f + num3 + 20f, y, num3, h, delegate
			{
				Go(Page.ExtrasOnline);
			});
			FeatureTile("ext.tile.misc", "03", Loc.T("ext.misc"), Loc.T("ext.misc.d"), num + 40f + 2f * (num3 + 20f), y, num3, h, delegate
			{
				Go(Page.ExtrasMisc);
			});
		}
	}

	private void DrawExtrasSection(float slide, ExtrasKind kind)
	{
		float num = (Gfx.VW - 1400f) / 2f;
		float num2 = 90f + slide;
		Panel(num, num2, 1400f, 900f);
		if (BackButton(num + 34f, num2 + 28f))
		{
			return;
		}
		string text = kind switch
		{
			ExtrasKind.Online => "ext.online",
			ExtrasKind.Sa => "ext.sa",
			_ => "ext.misc",
		};
		Header(num + 34f + 60f, num2 + 28f, 1272f, Loc.T(text), Loc.T(text + ".d"), Loc.T("hint.back"));
		if (Jobs == null)
		{
			return;
		}
		float num3 = num2 + 130f;
		float num4 = num2 + 900f - 34f - num3;
		float x = num + 34f + 520f + 20f;
		float w = 792f;
		switch (kind)
		{
		case ExtrasKind.Sa:
		{
			float num5 = Math.Min(118f, (num4 - (float)(Jobs.All.Count - 1) * 10f) / (float)Jobs.All.Count);
			if (extSelected == null || Jobs.All.TrueForAll((SideJob j) => j.Id != extSelected))
			{
				extSelected = Jobs.All[0].Id;
			}
			SideJob sideJob = null;
			for (int i = 0; i < Jobs.All.Count; i++)
			{
				SideJob sideJob2 = Jobs.All[i];
				if (sideJob2.Id == extSelected)
				{
					sideJob = sideJob2;
				}
				JobRow(sideJob2, num + 34f, num3 + (float)i * (num5 + 10f), 520f, num5);
			}
			JobDetails(sideJob ?? Jobs.All[0], x, num3, w, num4);
			break;
		}
		case ExtrasKind.Online:
			if (extSelected != "property" && extSelected != "onlinetraffic")
			{
				extSelected = "property";
			}
			PropertyRow(num + 34f, num3, 520f, 118f);
			TrafficRow(num + 34f, num3 + 118f + 10f, 520f, 118f);
			if (extSelected == "property")
			{
				PropertyDetails(x, num3, w, num4);
			}
			else
			{
				TrafficDetails(x, num3, w, num4);
			}
			break;
		default:
			if (extSelected != "density" && extSelected != "skin")
			{
				extSelected = "density";
			}
			DensityRow(num + 34f, num3, 520f, 118f);
			SkinRow(num + 34f, num3 + 128f, 520f, 118f);
			if (extSelected == "skin")
			{
				SkinDetails(x, num3, w, num4);
			}
			else
			{
				DensityDetails(x, num3, w, num4);
			}
			break;
		}
	}

	private string JobStatus(SideJob job)
	{
		bool flag = Jobs.HasBonus(job.Id);
		if (job.Id == "trucker")
		{
			return string.Format("{0}: {1}", Loc.T("job.deliveries"), Jobs.Best(job.Id));
		}
		if (job.Id == "taxi")
		{
			if (!flag)
			{
				return string.Format("{0}: {1} / {2}", Loc.T("job.fares"), Jobs.Best(job.Id), job.BonusGoal);
			}
			return string.Format("{0}   {1}: {2}", Loc.T("job.bonusopen"), Loc.T("job.fares"), Jobs.Best(job.Id));
		}
		if (!flag)
		{
			return string.Format("{0}: {1} / {2} {3}", Loc.T("job.bestrun"), Jobs.Best(job.Id), job.BonusGoal, Loc.T("job.inarow"));
		}
		return string.Format("{0}   {1}: {2}", Loc.T("job.bonusopen"), Loc.T("job.bestrun"), Jobs.Best(job.Id));
	}

	private void JobRow(SideJob job, float x, float y, float w, float h)
	{
		string text = "ext.row." + job.Id;
		bool value = Jobs.IsEnabled(job.Id);
		bool flag = extSelected == job.Id;
		float num = 60f;
		float num2 = x + w - num - 18f;
		float num3 = y + 16f;
		bool flag2 = Ui.Reg(text, x, y, w, h);
		bool flag3 = Ui.Hover(num2 - 6f, num3 - 6f, num + 12f, 40f);
		float t = Ui.Anim(text, (flag || Ui.Focused(text) || (flag2 && !flag3)) ? 1f : 0f);
		Gfx.Rect(x, y, w, h, Col.Lerp(Theme.Surface, Theme.SurfaceHi, t));
		Gfx.Rect(x, y, 4f, h, value ? new Col(80, 160, 255) : Theme.Off);
		if (flag)
		{
			Gfx.Frame(x, y, w, h, 1f, Theme.Accent);
		}
		Gfx.TextFit(job.Title, x + 20f, y + 12f, w - 190f, 0.42f, value ? Theme.Text : Theme.Muted, Align.Left, 4);
		Gfx.Text(Gfx.Fit(JobStatus(job), w - 40f, 0.28f), x + 20f, y + h - 34f, 0.28f, Jobs.HasBonus(job.Id) ? new Col(242, 197, 17) : Theme.Dim);
		Gfx.TextMid(value ? Loc.T("on") : Loc.T("off"), num2 - 12f, num3 + 14f, 0.28f, value ? new Col(80, 160, 255) : Theme.Dim, Align.Right);
		if (Ui.Toggle("ext." + job.Id, num2, num3, num, 28f, ref value))
		{
			Jobs.SetEnabled(job, value);
		}
		if (!flag3 && Ui.Activated(text, flag2))
		{
			extSelected = job.Id;
			Gfx.Sound("SELECT");
		}
	}

	private string TrafficStatus()
	{
		return string.Format("{0}: {1}%   {2}: {3}", Loc.T("ot.share"), Jobs.TrafficShare, Loc.T("ot.driven"), Jobs.OnlineDrivenCount);
	}

	private void TrafficRow(float x, float y, float w, float h)
	{
		bool value = Jobs.Traffic.Enabled;
		bool flag = extSelected == "onlinetraffic";
		float num = 60f;
		float num2 = x + w - num - 18f;
		float num3 = y + 16f;
		bool flag2 = Ui.Reg("ext.row.onlinetraffic", x, y, w, h);
		bool flag3 = Ui.Hover(num2 - 6f, num3 - 6f, num + 12f, 40f);
		float t = Ui.Anim("ext.row.onlinetraffic", (flag || Ui.Focused("ext.row.onlinetraffic") || (flag2 && !flag3)) ? 1f : 0f);
		Gfx.Rect(x, y, w, h, Col.Lerp(Theme.Surface, Theme.SurfaceHi, t));
		Gfx.Rect(x, y, 4f, h, value ? new Col(80, 160, 255) : Theme.Off);
		if (flag)
		{
			Gfx.Frame(x, y, w, h, 1f, Theme.Accent);
		}
		Gfx.Text(Gfx.Fit(Loc.T("ot.title"), num2 - x - 110f, 0.42f), x + 20f, y + 12f, 0.42f, value ? Theme.Text : Theme.Muted, Align.Left, 4);
		Gfx.Text(Gfx.Fit(TrafficStatus(), w - 40f, 0.28f), x + 20f, y + h - 34f, 0.28f, Theme.Dim);
		Gfx.TextMid(value ? Loc.T("on") : Loc.T("off"), num2 - 12f, num3 + 14f, 0.28f, value ? new Col(80, 160, 255) : Theme.Dim, Align.Right);
		if (Ui.Toggle("ext.onlinetraffic", num2, num3, num, 28f, ref value))
		{
			Jobs.SetTrafficEnabled(value);
		}
		if (!flag3 && Ui.Activated("ext.row.onlinetraffic", flag2))
		{
			extSelected = "onlinetraffic";
			Gfx.Sound("SELECT");
		}
	}

	private string OtName(int model)
	{
		if (otNames == null)
		{
			otNames = new Dictionary<int, string>();
		}
		if (!otNames.TryGetValue(model, out var value))
		{
			value = Vehicle.GetModelDisplayName(new Model(model));
			string text = (string.IsNullOrEmpty(value) ? null : Game.GetLocalizedString(value));
			value = (otNames[model] = ((!string.IsNullOrEmpty(text) && text != "NULL") ? text : (value ?? $"0x{(uint)model:X8}")));
		}
		return value;
	}

	private void TrafficEditor(float x, float y, float w, float h)
	{
		Col col = new Col(80, 160, 255);
		Gfx.Rect(x, y, w, h, Theme.Surface);
		Gfx.Rect(x, y, w, 4f, col);
		float num = y + 22f;
		num += Gfx.Paragraph(Loc.T("ot.list"), x + 26f, num, w - 52f, 0.5f, Theme.Text, 4) + 4f;
		num += Gfx.Paragraph(Loc.T("ot.list.d"), x + 26f, num, w - 52f, 0.28f, Theme.Muted) + 12f;
		bool flag = Ui.EditingId == "ext.ot.search";
		string value = otQuery;
		Ui.TextField("ext.ot.search", x + 26f, num, w - 52f - 56f, 44f, ref value, Loc.T("ot.search"), true);
		if (Ui.EditingId == "ext.ot.search")
		{
			otQuery = Ui.EditBuffer.ToString();
		}
		else if (flag)
		{
			otQuery = Ui.EditBuffer.ToString().Trim();
		}
		else
		{
			otQuery = value;
		}
		if (Ui.Button("ext.ot.clear", x + w - 26f - 46f, num, 46f, 44f, "X", BtnStyle.Ghost, otQuery.Length > 0, 0.32f))
		{
			otQuery = "";
			if (Ui.EditingId == "ext.ot.search")
			{
				Ui.EditBuffer.Clear();
			}
		}
		string query = otQuery.Trim().ToLowerInvariant();
		if (query != otLastQuery)
		{
			otLastQuery = query;
			otScroll = 0;
		}
		HashSet<int> blocked = Jobs.TrafficBlocked;
		List<int> list = (from m in Jobs.Traffic.AllModels()
			where query.Length == 0 || OtName(m).ToLowerInvariant().Contains(query)
			orderby (!blocked.Contains(m)) ? 1 : 0
			select m).ThenBy(OtName).ToList();
		float num2 = num + 58f;
		float num3 = y + h - 76f;
		int num4 = Math.Max(1, (int)((num3 - num2) / 36f));
		float num5 = (w - 52f - 12f) / 2f;
		int count = (list.Count + 1) / 2;
		Ui.Scroll(ref otScroll, count, num4, (int i) => "ot.m." + list[i * 2], x + 26f, num2, w - 52f, (float)num4 * 36f);
		if (list.Count == 0)
		{
			Gfx.Text(Loc.T("gw.nothing"), x + 26f, num2, 0.28f, Theme.Accent);
		}
		for (int j = 0; j < list.Count; j++)
		{
			int num6 = list[j];
			string text = "ot.m." + num6;
			int num7 = j / 2;
			int num8 = j % 2;
			if (num7 < otScroll || num7 >= otScroll + num4)
			{
				Ui.Ghost(text);
				continue;
			}
			float num9 = x + 26f + (float)num8 * (num5 + 12f);
			float num10 = num2 + (float)(num7 - otScroll) * 36f;
			bool flag2 = !blocked.Contains(num6);
			bool flag3 = Ui.Reg(text, num9, num10, num5, 32f);
			float t = Ui.Anim(text, (Ui.Focused(text) || flag3) ? 1f : 0f);
			Gfx.Rect(num9, num10, num5, 32f, Col.Lerp(Theme.Panel.WithAlpha(140), Theme.SurfaceHi, t));
			Gfx.Rect(num9, num10, 4f, 32f, flag2 ? col : new Col(200, 60, 60));
			Gfx.TextMid(Gfx.Fit(OtName(num6), num5 - 120f, 0.28f), num9 + 14f, num10 + 16f, 0.28f, flag2 ? Theme.Text : Theme.Dim);
			Gfx.TextMid(Loc.T(flag2 ? "ot.allowed" : "ot.blocked"), num9 + num5 - 10f, num10 + 16f, 0.28f, flag2 ? col : new Col(220, 80, 80), Align.Right);
			if (Ui.Activated(text, flag3))
			{
				Jobs.SetTrafficBlocked(num6, flag2);
				Gfx.Sound("SELECT");
			}
		}
		float y2 = y + h - 64f;
		if (Ui.Button("ext.ot.defaults", x + 26f, y2, 300f, 44f, Loc.T("ot.defaults"), BtnStyle.Normal, enabled: true, 0.32f))
		{
			Jobs.ResetTrafficBlocked();
		}
		if (Ui.Button("ext.ot.done", x + w - 326f, y2, 300f, 44f, Loc.T("ot.done"), BtnStyle.Primary, enabled: true, 0.32f))
		{
			otEditor = false;
			Ui.ResetFocus();
		}
	}

	private void TrafficDetails(float x, float y, float w, float h)
	{
		if (otEditor)
		{
			TrafficEditor(x, y, w, h);
			return;
		}
		bool enabled = Jobs.Traffic.Enabled;
		Gfx.Rect(x, y, w, h, Theme.Surface);
		Gfx.Rect(x, y, w, 4f, enabled ? new Col(80, 160, 255) : Theme.Off);
		float num = y + 22f;
		num += Gfx.Paragraph(Loc.T("ot.title"), x + 26f, num, w - 52f, 0.66f, Theme.Text, 4) + 6f;
		Gfx.Text((enabled ? Loc.T("enabled") : Loc.T("disabled")).ToUpperInvariant(), x + 26f, num, 0.28f, enabled ? new Col(80, 160, 255) : Theme.Dim);
		num += 40f;
		Label(Loc.T("ext.how"), x + 26f, num);
		num += 28f;
		num += Gfx.Paragraph(Loc.T("ot.d"), x + 26f, num, w - 52f, 0.32f, Theme.Text) + 24f;
		Label(Loc.T("ot.share"), x + 26f, num);
		int value = Jobs.TrafficShare;
		Gfx.Text($"{value}%", x + w - 26f, num, 0.32f, Theme.Text, Align.Right);
		num += 34f;
		if (Ui.Slider("ext.ot.share", x + 26f, num, w - 52f, 30f, ref value, 5, 100, new Col(80, 160, 255)))
		{
			Jobs.TrafficShare = value;
		}
		num += 52f;
		Gfx.Text(string.Format("{0}: {1}   {2}: {3}   {4}: {5}", Loc.T("ot.models"), Jobs.Traffic.ModelCount, Loc.T("ot.swapped"), Jobs.Traffic.SwappedCount, Loc.T("ot.driven"), Jobs.OnlineDrivenCount), x + 26f, num, 0.28f, Theme.Muted);
		float y2 = y + h - 64f;
		if (Ui.Button("ext.ot.edit", x + 26f, y2, 300f, 44f, string.Format("{0} ({1})", Loc.T("ot.list"), Jobs.TrafficBlocked.Count), BtnStyle.Normal, enabled: true, 0.32f))
		{
			otEditor = true;
			Ui.ResetFocus();
		}
		if (Ui.Button("ext.toggle.onlinetraffic", x + w - 326f, y2, 300f, 44f, enabled ? Loc.T("ext.turnoff") : Loc.T("ext.turnon"), (!enabled) ? BtnStyle.Primary : BtnStyle.Normal, enabled: true, 0.32f))
		{
			Jobs.SetTrafficEnabled(!enabled);
		}
	}

	private string PropertyStatus()
	{
		return string.Format("{0}: {1} / {2}", Loc.T("prop.owned"), Estate?.OwnedCount ?? 0, Catalog.All.Count);
	}

	private void PropertyRow(float x, float y, float w, float h)
	{
		bool value = Estate != null && Estate.Enabled;
		bool flag = extSelected == "property";
		Col col = new Col(30, 160, 80);
		float num = 60f;
		float num2 = x + w - num - 18f;
		float num3 = y + 16f;
		bool flag2 = Ui.Reg("ext.row.property", x, y, w, h);
		bool flag3 = Ui.Hover(num2 - 6f, num3 - 6f, num + 12f, 40f);
		float t = Ui.Anim("ext.row.property", (flag || Ui.Focused("ext.row.property") || (flag2 && !flag3)) ? 1f : 0f);
		Gfx.Rect(x, y, w, h, Col.Lerp(Theme.Surface, Theme.SurfaceHi, t));
		Gfx.Rect(x, y, 4f, h, value ? col : Theme.Off);
		if (flag)
		{
			Gfx.Frame(x, y, w, h, 1f, Theme.Accent);
		}
		Gfx.Text(Gfx.Fit(Loc.T("prop.title"), num2 - x - 110f, 0.42f), x + 20f, y + 12f, 0.42f, value ? Theme.Text : Theme.Muted, Align.Left, 4);
		Gfx.Text(Gfx.Fit(PropertyStatus(), w - 40f, 0.28f), x + 20f, y + h - 34f, 0.28f, Theme.Dim);
		Gfx.TextMid(value ? Loc.T("on") : Loc.T("off"), num2 - 12f, num3 + 14f, 0.28f, value ? col : Theme.Dim, Align.Right);
		if (Estate != null && !Estate.Inside && Ui.Toggle("ext.prop.on", num2, num3, num, 28f, ref value))
		{
			Estate.Enabled = value;
		}
		if (!flag3 && Ui.Activated("ext.row.property", flag2))
		{
			extSelected = "property";
			Gfx.Sound("SELECT");
		}
	}

	private void PropertyDetails(float x, float y, float w, float h)
	{
		Col col = new Col(30, 160, 80);
		Gfx.Rect(x, y, w, h, Theme.Surface);
		Gfx.Rect(x, y, w, 4f, col);
		float num = y + 22f;
		num += Gfx.Paragraph(Loc.T("prop.title"), x + 26f, num, w - 52f, 0.66f, Theme.Text, 4) + 6f;
		Gfx.Text(Loc.T("prop.char." + RealEstate.Character()).ToUpperInvariant(), x + 26f, num, 0.28f, col);
		num += 40f;
		Label(Loc.T("ext.how"), x + 26f, num);
		num += 28f;
		num += Gfx.Paragraph(Loc.T("prop.d"), x + 26f, num, w - 52f, 0.28f, Theme.Text) + 18f;
		Label(Loc.T("prop.prices"), x + 26f, num);
		int pricePercent = Estate.PricePercent;
		Gfx.Text($"{pricePercent}%", x + w - 26f, num, 0.32f, Theme.Text, Align.Right);
		num += 32f;
		int value = pricePercent / 5;
		if (Ui.Slider("ext.prop.price", x + 26f, num, w - 52f, 28f, ref value, 5, 60, col))
		{
			Estate.PricePercent = value * 5;
		}
		num += 46f;
		Label(string.Format("{0}: {1}", Loc.T("prop.owned"), Estate.OwnedCount), x + 26f, num);
		num += 30f;
		List<OwnedProperty> list = Estate.Mine();
		float num2 = y + h - 84f;
		int num3 = Math.Max(1, (int)((num2 - num) / 38f));
		propScroll = Math.Max(0, Math.Min(propScroll, Math.Max(0, list.Count - num3)));
		if (list.Count == 0)
		{
			Gfx.Text(Loc.T("prop.none"), x + 26f, num, 0.28f, Theme.Dim);
		}
		for (int i = propScroll; i < list.Count && i < propScroll + num3; i++)
		{
			OwnedProperty ownedProperty = list[i];
			PropertyDef propertyDef = Catalog.Get(ownedProperty.Id);
			if (propertyDef != null)
			{
				string id = "ext.prop.o" + ownedProperty.Id;
				float num4 = num + (float)(i - propScroll) * 38f;
				bool flag = Ui.Reg(id, x + 26f, num4, w - 52f, 34f);
				Gfx.Rect(x + 26f, num4, w - 52f, 34f, (flag || Ui.Focused(id)) ? Theme.SurfaceHi : Theme.Panel.WithAlpha(120));
				Gfx.TextMid(Gfx.Fit(propertyDef.Name, w - 260f, 0.28f), x + 40f, num4 + 17f, 0.28f, Theme.Text);
				Gfx.TextMid((propertyDef.GarageSize > 0) ? string.Format("{0}: {1}/{2}", Loc.T("prop.cars"), Estate.CarsIn(ownedProperty), propertyDef.GarageSize) : "", x + w - 40f, num4 + 17f, 0.28f, Theme.Muted, Align.Right);
				if (Ui.Activated(id, flag))
				{
					Estate.Route(propertyDef);
					Toast.Show(Loc.T("prop.title"), propertyDef.Name, col, Loc.T("prop.routed"));
				}
			}
		}
		if (list.Count > num3)
		{
			if (Ui.Button("ext.prop.up", x + 26f, num2 - 4f, 60f, 30f, "^", BtnStyle.Normal, propScroll > 0, 0.28f))
			{
				propScroll--;
			}
			if (Ui.Button("ext.prop.down", x + 92f, num2 - 4f, 60f, 30f, "v", BtnStyle.Normal, propScroll < list.Count - num3, 0.28f))
			{
				propScroll++;
			}
		}
		float y2 = y + h - 64f;
		if (Ui.Button("ext.prop.site", x + w - 326f, y2, 300f, 44f, Loc.T("prop.opensite"), BtnStyle.Primary, !Estate.Inside && Estate.Enabled, 0.32f))
		{
			Close();
			Dynasty8Site.Open(Estate);
		}
	}

	private string SkinLabel(string model)
	{
		if (!string.IsNullOrEmpty(model))
		{
			return Lore.LabelOf(model);
		}
		return Loc.T("skin.none");
	}

	private void SkinRow(float x, float y, float w, float h)
	{
		SkinChanger skins = Jobs.Skins;
		bool value = skins.Enabled;
		bool flag = extSelected == "skin";
		Col col = new Col(80, 160, 255);
		float num = 60f;
		float num2 = x + w - num - 18f;
		float num3 = y + 16f;
		bool flag2 = Ui.Reg("ext.row.skin", x, y, w, h);
		bool flag3 = Ui.Hover(num2 - 6f, num3 - 6f, num + 12f, 40f);
		float t = Ui.Anim("ext.row.skin", (flag || Ui.Focused("ext.row.skin") || (flag2 && !flag3)) ? 1f : 0f);
		Gfx.Rect(x, y, w, h, Col.Lerp(Theme.Surface, Theme.SurfaceHi, t));
		Gfx.Rect(x, y, 4f, h, value ? col : Theme.Off);
		if (flag)
		{
			Gfx.Frame(x, y, w, h, 1f, Theme.Accent);
		}
		Gfx.Text(Gfx.Fit(Loc.T("skin.title"), num2 - x - 110f, 0.42f), x + 20f, y + 12f, 0.42f, value ? Theme.Text : Theme.Muted, Align.Left, 4);
		Gfx.Text(Gfx.Fit(SkinLabel(skins.Model), w - 40f, 0.28f), x + 20f, y + h - 34f, 0.28f, Theme.Dim);
		Gfx.TextMid(value ? Loc.T("on") : Loc.T("off"), num2 - 12f, num3 + 14f, 0.28f, value ? col : Theme.Dim, Align.Right);
		if (!string.IsNullOrEmpty(skins.Model) && Ui.Toggle("ext.skin.on", num2, num3, num, 28f, ref value))
		{
			skins.SetEnabled(value);
		}
		if (!flag3 && Ui.Activated("ext.row.skin", flag2))
		{
			extSelected = "skin";
			Gfx.Sound("SELECT");
		}
	}

	private void SkinDetails(float x, float y, float w, float h)
	{
		SkinChanger skins = Jobs.Skins;
		Col col = new Col(80, 160, 255);
		Gfx.Rect(x, y, w, h, Theme.Surface);
		Gfx.Rect(x, y, w, 4f, skins.Enabled ? col : Theme.Off);
		float maxWidth = w - 52f - 150f - 20f;
		float num = y + 22f;
		num += Gfx.Paragraph(Loc.T("skin.title"), x + 26f, num, maxWidth, 0.66f, Theme.Text, 4) + 6f;
		Gfx.Text(Gfx.Fit((skins.Enabled ? SkinLabel(skins.Model) : Loc.T("skin.story")).ToUpperInvariant(), maxWidth, 0.28f), x + 26f, num, 0.28f, skins.Enabled ? col : Theme.Dim);
		num += 34f;
		Gfx.Paragraph(Loc.T("skin.d"), x + 26f, num, maxWidth, 0.28f, Theme.Muted);
		float num2 = y + 22f + 150f + 20f;
		float num3 = (w - 52f - 10f) / 2f;
		if (Ui.Button("ext.skin.tab.models", x + 26f, num2, num3, 38f, Loc.T("skin.tab.models"), (!skinLookTab) ? BtnStyle.Primary : BtnStyle.Ghost, enabled: true, 0.28f))
		{
			skinLookTab = false;
		}
		if (Ui.Button("ext.skin.tab.look", x + 36f + num3, num2, num3, 38f, Loc.T("skin.tab.look"), skinLookTab ? BtnStyle.Primary : BtnStyle.Ghost, skins.CanEditLook, 0.28f))
		{
			skinLookTab = true;
		}
		if (!skins.CanEditLook)
		{
			skinLookTab = false;
		}
		if (skinLookTab)
		{
			SkinLook(x, num2 + 52f, w, y + h - 76f - (num2 + 52f));
			SkinPortrait(x, y, w, 150f, skins.Model);
			float y2 = y + h - 64f;
			if (Ui.Button("ext.skin.random", x + 26f, y2, 220f, 44f, Loc.T("skin.random"), BtnStyle.Normal, enabled: true, 0.32f))
			{
				skins.RandomLook();
			}
			if (Ui.Button("ext.skin.default", x + 256f, y2, 220f, 44f, Loc.T("skin.default"), BtnStyle.Normal, enabled: true, 0.32f))
			{
				skins.DefaultLook();
			}
			return;
		}
		float num4 = num2 + 52f;
		bool flag = Ui.EditingId == "ext.skin.search";
		string value = skinQuery;
		Ui.TextField("ext.skin.search", x + 26f, num4, w - 52f - 56f, 44f, ref value, Loc.T("gw.search.ped"), true);
		if (Ui.EditingId == "ext.skin.search")
		{
			skinQuery = Ui.EditBuffer.ToString();
		}
		else if (flag)
		{
			skinQuery = Ui.EditBuffer.ToString().Trim();
		}
		else
		{
			skinQuery = value;
		}
		if (Ui.Button("ext.skin.clear", x + w - 26f - 46f, num4, 46f, 44f, "X", BtnStyle.Ghost, skinQuery.Length > 0, 0.32f))
		{
			skinQuery = "";
			if (Ui.EditingId == "ext.skin.search")
			{
				Ui.EditBuffer.Clear();
			}
		}
		string text = skinQuery.Trim();
		if (text != skinLastQuery)
		{
			skinLastQuery = text;
			skinListScroll = 0;
		}
		List<string> models;
		if (text.Length == 0)
		{
			models = skins.Recent.ToList();
			(string, string)[] pedCatalog = Lore.PedCatalog;
			for (int j = 0; j < pedCatalog.Length; j++)
			{
				(string, string) tuple = pedCatalog[j];
				if (!models.Contains(tuple.Item1))
				{
					models.Add(tuple.Item1);
				}
			}
		}
		else
		{
			models = (from e in ModelCatalog.Search(text, vehicle: false)
				select e.Model).ToList();
		}
		float num5 = num4 + 58f;
		float num6 = y + h - 76f;
		int num7 = Math.Max(1, (int)((num6 - num5) / 36f));
		float num8 = (w - 52f - 12f) / 2f;
		int count = (models.Count + 1) / 2;
		Ui.Scroll(ref skinListScroll, count, num7, (int i) => "skin.m." + models[i * 2], x + 26f, num5, w - 52f, (float)num7 * 36f);
		string text2 = null;
		if (models.Count == 0)
		{
			Gfx.Text(Loc.T("gw.nothing"), x + 26f, num5, 0.28f, Theme.Accent);
		}
		for (int k = 0; k < models.Count; k++)
		{
			string text3 = models[k];
			string text4 = "skin.m." + text3;
			int num9 = k / 2;
			int num10 = k % 2;
			if (num9 < skinListScroll || num9 >= skinListScroll + num7)
			{
				Ui.Ghost(text4);
				continue;
			}
			float num11 = x + 26f + (float)num10 * (num8 + 12f);
			float num12 = num5 + (float)(num9 - skinListScroll) * 36f;
			bool flag2 = skins.Enabled && text3 == skins.Model;
			bool flag3 = Ui.Reg(text4, num11, num12, num8, 32f);
			float t = Ui.Anim(text4, (Ui.Focused(text4) || flag3) ? 1f : 0f);
			if (flag3 || Ui.Focused(text4))
			{
				text2 = text3;
			}
			Gfx.Rect(num11, num12, num8, 32f, Col.Lerp(Theme.Panel.WithAlpha(140), Theme.SurfaceHi, t));
			if (flag2)
			{
				Gfx.Rect(num11, num12, 4f, 32f, col);
			}
			string text5 = Lore.LabelOf(text3);
			Gfx.TextMid(Gfx.Fit(text5, num8 * 0.58f, 0.28f), num11 + 14f, num12 + 16f, 0.28f, flag2 ? Theme.Text : Theme.Muted);
			if (text5 != text3)
			{
				Gfx.TextMid(Gfx.Fit(text3, num8 * 0.36f, 0.28f), num11 + num8 - 10f, num12 + 16f, 0.28f, Theme.Dim, Align.Right);
			}
			if (Ui.Activated(text4, flag3))
			{
				skins.Choose(text3);
				Gfx.Sound("SELECT");
			}
		}
		if (text2 != skinHover)
		{
			skinHover = text2;
			skinHoverSince = Ui.Time;
		}
		string model = ((text2 != null && Ui.Time - skinHoverSince > 0.35f) ? text2 : (skins.Enabled ? skins.Model : null));
		SkinPortrait(x, y, w, 150f, model);
		float y3 = y + h - 64f;
		if (Ui.Button("ext.skin.off", x + w - 326f, y3, 300f, 44f, Loc.T("skin.back"), BtnStyle.Normal, skins.Enabled, 0.32f))
		{
			skins.SetEnabled(on: false);
		}
	}

	private void SkinPortrait(float x, float y, float w, float pic, string model)
	{
		float num = x + w - 26f - pic;
		float num2 = y + 22f;
		Gfx.Rect(num, num2, pic, pic, Theme.Panel);
		if (model != null)
		{
			string key = "skin." + model;
			string text = Portraits.Get(key, model, Jobs.Skins.LookFor(model));
			if (text != null)
			{
				Gfx.Sprite(text, text, num, num2, pic, pic);
			}
			else
			{
				Gfx.TextMid(Portraits.Failed(key) ? Loc.T("skin.nopreview") : "...", num + pic / 2f, num2 + pic / 2f, 0.32f, Theme.Dim, Align.Center);
			}
		}
	}

	private void SkinLook(float x, float y, float w, float h)
	{
		SkinChanger skins = Jobs.Skins;
		List<int> parts = new List<int>();
		for (int j = 0; j < 12; j++)
		{
			if (skins.Drawables(j) > 1 || skins.Textures(j, skins.Drawable(j)) > 1)
			{
				parts.Add(j);
			}
		}
		if (parts.Count == 0)
		{
			Gfx.Text(Loc.T("skin.nolook"), x + 26f, y, 0.28f, Theme.Muted);
			return;
		}
		int num = Math.Max(1, (int)(h / 50f));
		Ui.Scroll(ref skinLookScroll, parts.Count, num, (int i) => "skin.part." + parts[i], x + 26f, y, w - 52f, (float)num * 50f);
		float num2 = (w - 52f) * 0.3f;
		for (int k = 0; k < parts.Count; k++)
		{
			int num3 = parts[k];
			if (k < skinLookScroll || k >= skinLookScroll + num)
			{
				Ui.Ghost("skin.part." + num3);
				Ui.Ghost("skin.tex." + num3);
				continue;
			}
			float num4 = y + (float)(k - skinLookScroll) * 50f;
			Gfx.Rect(x + 26f, num4, w - 52f, 44f, Theme.Panel.WithAlpha(140));
			Gfx.TextMid(Loc.T("skin.part." + SkinParts[num3]), x + 40f, num4 + 22f, 0.28f, Theme.Text);
			int num5 = skins.Drawable(num3);
			int num6 = Math.Max(1, skins.Drawables(num3));
			int num7 = skins.Texture(num3);
			int num8 = Math.Max(1, skins.Textures(num3, num5));
			float num9 = x + w - 26f - num2;
			float x2 = num9 - 10f - num2;
			int num10 = Ui.Selector("skin.part." + num3, x2, num4 + 3f, num2, 38f, $"{num5 + 1} / {num6}");
			if (num10 != 0)
			{
				skins.SetPart(num3, (num5 + num10 + num6) % num6, 0);
			}
			int num11 = Ui.Selector("skin.tex." + num3, num9, num4 + 3f, num2, 38f, string.Format("{0} {1} / {2}", Loc.T("skin.colour"), num7 + 1, num8));
			if (num11 != 0)
			{
				skins.SetPart(num3, num5, (num7 + num11 + num8) % num8);
			}
		}
	}

	private string DensityStatus()
	{
		return string.Format("{0}: {1}%   {2}: {3}%", Loc.T("den.peds"), Jobs.PedDensity, Loc.T("den.traffic"), Jobs.TrafficDensity);
	}

	private void DensityRow(float x, float y, float w, float h)
	{
		bool densityChanged = DensityChanged;
		bool flag = extSelected == "density";
		bool flag2 = Ui.Reg("ext.row.density", x, y, w, h);
		float t = Ui.Anim("ext.row.density", (flag || Ui.Focused("ext.row.density") || flag2) ? 1f : 0f);
		Gfx.Rect(x, y, w, h, Col.Lerp(Theme.Surface, Theme.SurfaceHi, t));
		Gfx.Rect(x, y, 4f, h, densityChanged ? new Col(80, 160, 255) : Theme.Off);
		if (flag)
		{
			Gfx.Frame(x, y, w, h, 1f, Theme.Accent);
		}
		Gfx.Text(Gfx.Fit(Loc.T("den.title"), w - 40f, 0.42f), x + 20f, y + 12f, 0.42f, densityChanged ? Theme.Text : Theme.Muted, Align.Left, 4);
		Gfx.Text(Gfx.Fit(DensityStatus(), w - 40f, 0.28f), x + 20f, y + h - 34f, 0.28f, Theme.Dim);
		if (Ui.Activated("ext.row.density", flag2))
		{
			extSelected = "density";
			Gfx.Sound("SELECT");
		}
	}

	private void DensityDetails(float x, float y, float w, float h)
	{
		Col col = new Col(80, 160, 255);
		Gfx.Rect(x, y, w, h, Theme.Surface);
		Gfx.Rect(x, y, w, 4f, DensityChanged ? col : Theme.Off);
		float ty = y + 22f;
		ty += Gfx.Paragraph(Loc.T("den.title"), x + 26f, ty, w - 52f, 0.66f, Theme.Text, 4) + 6f;
		Gfx.Text((DensityChanged ? Loc.T("enabled") : Loc.T("den.vanilla")).ToUpperInvariant(), x + 26f, ty, 0.28f, DensityChanged ? col : Theme.Dim);
		ty += 40f;
		Label(Loc.T("ext.how"), x + 26f, ty);
		ty += 28f;
		ty += Gfx.Paragraph(Loc.T("den.d"), x + 26f, ty, w - 52f, 0.32f, Theme.Text) + 24f;
		DensitySlider("den.peds", Jobs.PedDensity, delegate(int v)
		{
			Jobs.PedDensity = v;
		});
		DensitySlider("den.traffic", Jobs.TrafficDensity, delegate(int v)
		{
			Jobs.TrafficDensity = v;
		});
		Gfx.Text(string.Format("{0}: {1}   {2}: {3}", Loc.T("den.extrapeds"), Jobs.Density.ExtraPeds, Loc.T("den.extracars"), Jobs.Density.ExtraCars), x + 26f, ty, 0.28f, Theme.Muted);
		float y2 = y + h - 64f;
		if (Ui.Button("ext.den.reset", x + w - 326f, y2, 300f, 44f, Loc.T("den.reset"), BtnStyle.Normal, DensityChanged, 0.32f))
		{
			Jobs.PedDensity = 100;
			Jobs.TrafficDensity = 100;
		}
		void DensitySlider(string key, int value, Action<int> set)
		{
			Label(Loc.T(key), x + 26f, ty);
			Gfx.Text($"{value}%", x + w - 26f, ty, 0.32f, (value == 100) ? Theme.Muted : Theme.Text, Align.Right);
			ty += 34f;
			int value2 = value / 10;
			if (Ui.Slider("ext." + key, x + 26f, ty, w - 52f, 30f, ref value2, 0, 50, col))
			{
				set(value2 * 10);
			}
			ty += 52f;
		}
	}

	private void JobDetails(SideJob job, float x, float y, float w, float h)
	{
		bool flag = Jobs.IsEnabled(job.Id);
		bool flag2 = Jobs.HasBonus(job.Id);
		Gfx.Rect(x, y, w, h, Theme.Surface);
		Gfx.Rect(x, y, w, 4f, flag ? new Col(80, 160, 255) : Theme.Off);
		float num = y + 22f;
		num += Gfx.Paragraph(job.Title, x + 26f, num, w - 52f, 0.66f, Theme.Text, 4) + 6f;
		Gfx.Text((flag ? Loc.T("enabled") : Loc.T("disabled")).ToUpperInvariant(), x + 26f, num, 0.28f, flag ? new Col(80, 160, 255) : Theme.Dim);
		num += 40f;
		Label(Loc.T("ext.how"), x + 26f, num);
		num += 28f;
		num += Gfx.Paragraph(Loc.T("job." + job.Id + ".d"), x + 26f, num, w - 52f, 0.32f, Theme.Text) + 24f;
		Label(Loc.T("job.bonus"), x + 26f, num);
		num += 28f;
		num += Gfx.Paragraph(Loc.T("job." + job.Id + ".bonus"), x + 26f, num, w - 52f, 0.32f, flag2 ? new Col(242, 197, 17) : Theme.Text) + 14f;
		Gfx.Text(JobStatus(job), x + 26f, num, 0.28f, flag2 ? new Col(242, 197, 17) : Theme.Muted);
		float y2 = y + h - 64f;
		if (job.OwnVehicles != null && flag && Ui.Button("ext.car." + job.Id, x + 26f, y2, 300f, 44f, Loc.T("job.callcar"), BtnStyle.Primary, enabled: true, 0.32f))
		{
			Jobs.SpawnOwnVehicle(job);
			Close();
		}
		string label = (flag ? Loc.T("ext.turnoff") : Loc.T("ext.turnon"));
		if (Ui.Button("ext.toggle." + job.Id, x + w - 326f, y2, 300f, 44f, label, (!flag) ? BtnStyle.Primary : BtnStyle.Normal, enabled: true, 0.32f))
		{
			Jobs.SetEnabled(job, !flag);
		}
	}

	public void OpenFinale()
	{
		wantOpen = true;
		page = Page.Finale;
		inventoryDirect = false;
		Ui.ResetFocus();
		Gfx.Sound("MEDAL_GOLD", "HUD_AWARDS");
	}

	private void DrawFinale(float slide)
	{
		float num = (Gfx.VW - 1200f) / 2f;
		float num2 = 90f + slide;
		Col c = new Col(242, 197, 17);
		Gang gang = gw.S.Find(gw.S.MyGangId);
		Gfx.Rect(num, num2, 1200f, 900f, Theme.Panel.WithAlpha(250));
		Gfx.Rect(num, num2, 1200f, 5f, c);
		if (gang != null)
		{
			Gfx.Rect(num, num2 + 900f - 5f, 1200f, 5f, Col.Rgb(gang.Color));
		}
		Gfx.Text(Loc.T(gw.S.WorldTerritories ? "fin.titlew" : "fin.title").ToUpperInvariant(), num + 600f, num2 + 40f, 1.1f, c, Align.Center, 4, shadow: true);
		Gfx.Text(Loc.T("fin.sub") + " " + gang?.Name, num + 600f, num2 + 130f, 0.42f, Theme.Text, Align.Center);
		Gfx.Text(Politics.RankName(9), num + 600f, num2 + 170f, 0.32f, Theme.Muted, Align.Center);
		long num3 = Stats.Get("minutes");
		(string, string)[] array = new(string, string)[18]
		{
			("fin.time", string.Format("{0} {1} {2} {3}", num3 / 60, Loc.T("pw.h"), num3 % 60, Loc.T("set.min"))),
			("fin.captured", Stats.Get("captured").ToString("N0")),
			("fin.lost", Stats.Get("districtslost").ToString("N0")),
			("fin.wars", Stats.Get("warswon").ToString("N0")),
			("fin.kills", Stats.Get("kills").ToString("N0")),
			("fin.leaders", Stats.Get("leaderskilled").ToString("N0")),
			("fin.army", Stats.Get("armycalls").ToString("N0")),
			("fin.actions", Stats.Get("actions").ToString("N0")),
			("fin.events", Stats.Get("events").ToString("N0")),
			("fin.schemes", Stats.Get("schemesok").ToString("N0")),
			("fin.betrayals", Stats.Get("betrayals").ToString("N0")),
			("fin.buildings", Stats.Get("buildings").ToString("N0")),
			("fin.trade", "$" + Stats.Get("trademoney").ToString("N0")),
			("fin.stash", "$" + Stats.Get("stashmoney").ToString("N0")),
			("fin.companions", Stats.Get("companions").ToString("N0")),
			("fin.fallen", Stats.Get("companionsdead").ToString("N0")),
			("fin.graffiti", Stats.Get("graffiti").ToString("N0")),
			("fin.ach", $"{Stats.EarnedCount} / {Stats.All.Length}")
		};
		float num4 = 532f;
		float num5 = num2 + 230f;
		float num6 = 50f;
		int num7 = (array.Length + 1) / 2;
		for (int i = 0; i < array.Length; i++)
		{
			float num8 = num + 48f + (float)(i / num7) * (num4 + 40f);
			float num9 = num5 + (float)(i % num7) * num6;
			Gfx.Rect(num8, num9, num4, num6 - 8f, Theme.Surface);
			Gfx.TextMid(Loc.T(array[i].Item1), num8 + 16f, num9 + (num6 - 8f) / 2f, 0.32f, Theme.Muted);
			Gfx.TextMid(array[i].Item2, num8 + num4 - 16f, num9 + (num6 - 8f) / 2f, 0.32f, Theme.Text, Align.Right);
		}
		if (Ui.Button("fin.continue", num + 420f, num2 + 900f - 90f, 360f, 50f, Loc.T("fin.continue"), BtnStyle.Primary))
		{
			Close();
		}
	}

	private void DrawGangs(float slide)
	{
		float num = (Gfx.VW - 1180f) / 2f;
		float num2 = 180f + slide;
		Panel(num, num2, 1180f, 720f);
		if (!BackButton(num + 40f, num2 + 34f))
		{
			Header(num + 40f + 60f, num2 + 34f, 1040f, Loc.T("hub.gangs"), Loc.T("hub.gangs.desc"), Loc.T("hint.back"));
			float num3 = num2 + 148f;
			GangList(num + 40f, num3, 400f, 720f - (num3 - num2) - 40f);
			Gang gang = gw.S.Find(selectedGang);
			float x = num + 40f + 440f;
			float w = 660f;
			if (gang != null)
			{
				GangEditor(gang, x, num3, w);
			}
			else
			{
				Gfx.Text(Loc.T("gw.selectgang"), x, num3 + 20f, 0.32f, Theme.Muted);
			}
		}
	}

	private void MyGangSelector(float x, float y, float w, float h)
	{
		List<string> list = new List<string> { "" };
		list.AddRange(from g in gw.S.Gangs
			where !g.Eliminated || g.Id == gw.S.MyGangId
			select g.Id);
		int num = Math.Max(0, list.IndexOf(gw.S.MyGangId));
		string value = ((num == 0) ? Loc.T("gw.nogang") : gw.S.Find(list[num]).Name);
		if (num > 0)
		{
			Gfx.Rect(x, y + h - 3f, w, 3f, Col.Rgb(gw.S.Find(list[num]).Color));
		}
		int num2 = Ui.Selector("gw.mine", x, y, w, h, value);
		if (num2 != 0)
		{
			gw.S.MyGangId = list[(num + num2 + list.Count) % list.Count];
			gw.MarkDirty();
		}
	}

	private void GangList(float x, float y, float w, float h)
	{
		Label(Loc.T("gw.gangs"), x, y);
		float num = y + 28f;
		float num2 = h - 28f - 48f - 14f;
		int num3 = Math.Max(1, (int)(num2 / 58f));
		List<Gang> gangs = gw.S.Gangs;
		Ui.Scroll(ref gangScroll, gangs.Count, num3, (int i) => "gang." + gangs[i].Id, x, num, w, num2);
		for (int j = 0; j < gangs.Count; j++)
		{
			Gang gang = gangs[j];
			string text = "gang." + gang.Id;
			if (j < gangScroll || j >= gangScroll + num3)
			{
				Ui.Ghost(text);
				continue;
			}
			float num4 = num + (float)(j - gangScroll) * 58f;
			bool flag = gang.Id == selectedGang;
			bool flag2 = Ui.Reg(text, x, num4, w, 52f);
			float num5 = Ui.Anim(text, (Ui.Focused(text) || flag2) ? 1f : 0f);
			Gfx.Rect(x, num4, w, 52f, flag ? Theme.SurfaceHi : Col.Lerp(Theme.Surface, Theme.SurfaceHi, num5 * 0.7f));
			if (flag)
			{
				Gfx.Frame(x, num4, w, 52f, 1f, Col.Rgb(gang.Color, 200));
			}
			else if (num5 > 0.05f)
			{
				Gfx.Frame(x, num4, w, 52f, 1f, Theme.Accent.Fade(num5));
			}
			Gfx.Rect(x, num4, 6f, 52f, Col.Rgb(gang.Color));
			Gfx.Rect(x + 20f, num4 + 15f, 22f, 22f, Col.Rgb(gang.Color));
			Gfx.Text(Gfx.Fit(gang.Name, w - 150f, 0.32f), x + 56f, num4 + 6f, 0.32f, Theme.Text);
			int num6 = (gw.Map.Loaded ? gw.Map.DistrictsOf(gang.Id, gw.S).Count : 0);
			string text2 = (gw.Map.Loaded ? string.Format("{0} {1}", num6, Loc.T("gw.districts")) : "");
			if (gang.Custom)
			{
				text2 = ((text2.Length > 0) ? (text2 + "  /  ") : "") + Loc.T("gw.custom");
			}
			if (gang.Eliminated)
			{
				text2 = Loc.T("gw.eliminated");
			}
			Gfx.TextFit(text2, x + 56f, num4 + 30f, w - 56f - 110f, 0.28f, gang.Eliminated ? Theme.Accent : Theme.Muted);
			if (gang.Id == gw.S.MyGangId)
			{
				string s = Loc.T("gw.mine");
				float num7 = Gfx.TextWidth(s, 0.28f) + 16f;
				Gfx.Rect(x + w - num7 - 12f, num4 + 15f, num7, 22f, Col.Rgb(gang.Color));
				Gfx.TextMid(s, x + w - 12f - num7 / 2f, num4 + 26f, 0.28f, new Col(10, 10, 12), Align.Center);
			}
			if (Ui.Activated(text, flag2) && selectedGang != gang.Id)
			{
				selectedGang = gang.Id;
				skinScroll = (vehicleScroll = 0);
				confirmDeleteId = null;
				Gfx.Sound("NAV_UP_DOWN");
			}
		}
		bool flag3 = gw.S.DeletedGangs.Count > 0;
		float num8 = (flag3 ? ((w - 10f) / 2f) : w);
		if (flag3 && Ui.Button("gw.restore", x + num8 + 10f, y + h - 48f, num8, 48f, Loc.T("gw.restore"), BtnStyle.Normal, enabled: true, 0.32f))
		{
			gw.RestoreLoreGangs();
		}
		if (Ui.Button("gw.add", x, y + h - 48f, num8, 48f, Loc.T("gw.add"), BtnStyle.Primary, enabled: true, flag3 ? 0.3f : 0.36f))
		{
			Gang gang2 = gw.AddCustomGang();
			selectedGang = gang2.Id;
			skinScroll = 0;
			gangScroll = Math.Max(0, gw.S.Gangs.Count - num3);
		}
	}

	private void GangEditor(Gang g, float x, float y, float w)
	{
		(EditorTab, string)[] array = new(EditorTab, string)[4]
		{
			(EditorTab.General, Loc.T("gw.tab.general")),
			(EditorTab.Skins, string.Format("{0}  {1}", Loc.T("gw.tab.skins"), g.Skins.Count)),
			(EditorTab.Vehicles, string.Format("{0}  {1}/{2}", Loc.T("gw.tab.vehicles"), g.Vehicles.Count, 10)),
			(EditorTab.Territories, string.Format("{0}  {1}", Loc.T("gw.tab.territories"), gw.Map.Loaded ? gw.Map.AllDistrictsOf(g.Id).Count : 0))
		};
		float num = (w - 16f) / (float)array.Length;
		for (int i = 0; i < array.Length; i++)
		{
			float x2 = x + (float)i * (num + 8f);
			bool flag = tab == array[i].Item1;
			if (Ui.Button("ed.tab." + i, x2, y, num, 40f, array[i].Item2, flag ? BtnStyle.Primary : BtnStyle.Ghost, enabled: true, 0.32f))
			{
				tab = array[i].Item1;
			}
		}
		float num2 = y + 58f;
		float num3 = y + 452f;
		switch (tab)
		{
		case EditorTab.General:
			GeneralTab(g, x, num2, w);
			break;
		case EditorTab.Skins:
			ModelTab(g, vehicle: false, x, num2, w);
			break;
		case EditorTab.Vehicles:
			ModelTab(g, vehicle: true, x, num2, w);
			break;
		case EditorTab.Territories:
			TerritoryTab(g, x, num2, w, num3 - num2 - 12f);
			break;
		}
		float num4 = 388f;
		bool flag2 = gw.S.MyGangId == g.Id;
		float num5 = x + w - num4;
		if (Ui.Button("ed.mine", num5, num3, 206f, 44f, flag2 ? Loc.T("gw.ismine") : Loc.T("gw.setmine"), BtnStyle.Normal, !flag2 && !g.Eliminated, 0.32f))
		{
			gw.S.MyGangId = g.Id;
			gw.MarkDirty();
		}
		bool flag3 = confirmDeleteId == g.Id && Ui.Time < confirmDeleteUntil;
		if (Ui.Button("ed.del", num5 + 218f, num3, 170f, 44f, flag3 ? Loc.T("gw.confirmdel") : Loc.T("gw.delete"), BtnStyle.Danger, enabled: true, flag3 ? 0.26f : 0.32f))
		{
			if (flag3)
			{
				gw.DeleteGang(g);
				selectedGang = gw.S.Gangs.FirstOrDefault()?.Id;
				confirmDeleteId = null;
			}
			else
			{
				confirmDeleteId = g.Id;
				confirmDeleteUntil = Ui.Time + 3f;
			}
		}
	}

	private void TerritoryTab(Gang g, float x, float y, float w, float h)
	{
		if (!gw.Map.Loaded)
		{
			Gfx.Paragraph(Loc.T("gw.terr.nomap"), x, y + 6f, w, 0.32f, Theme.Muted);
			return;
		}
		float num = y + 6f;
		Gfx.Text(string.Format("{0}: {1}", Loc.T("gw.terr.holds"), gw.Map.DistrictsOf(g.Id, gw.S).Count), x, num, 0.32f, Col.Rgb(g.Color));
		num += 44f;
		num += Gfx.Paragraph(Loc.T("gw.terr.hint"), x, num, w, 0.28f, Theme.Muted) + 20f;
		if (Ui.Button("terr.open", x, num, 340f, 48f, Loc.T("terr.open"), BtnStyle.Primary, enabled: true, 0.32f))
		{
			paintGang = g.Id;
			Go(Page.TerrEditor);
		}
	}

	private void GeneralTab(Gang g, float x, float y, float w)
	{
		Label(Loc.T("gw.name"), x, y);
		string value = g.Name;
		if (Ui.TextField("ed.name." + g.Id, x, y + 24f, w, 46f, ref value, Loc.T("gw.name")))
		{
			g.Name = value;
			gw.MarkDirty();
		}
		if (Ui.EditingId == "ed.name." + g.Id)
		{
			Gfx.Text(Loc.T("gw.typing"), x + w, y, 0.28f, Theme.Accent, Align.Right);
		}
		float num = y + 88f;
		Label(Loc.T("gw.color"), x, num);
		float num2 = 36f;
		float num3 = 8f;
		for (int i = 0; i < Lore.Palette.Length; i++)
		{
			int num4 = Lore.Palette[i];
			float num5 = x + (float)i * (num2 + num3);
			float num6 = num + 24f;
			string id = $"ed.sw.{i}";
			bool flag = Ui.Reg(id, num5, num6, num2, num2);
			bool flag2 = Ui.Focused(id) || flag;
			Gfx.Rect(num5, num6, num2, num2, Col.Rgb(num4));
			if (g.Color == num4)
			{
				Gfx.Frame(num5 - 4f, num6 - 4f, num2 + 8f, num2 + 8f, 2f, Theme.Text);
			}
			else if (flag2)
			{
				Gfx.Frame(num5 - 3f, num6 - 3f, num2 + 6f, num2 + 6f, 1f, Theme.Muted);
			}
			if (Ui.Activated(id, flag))
			{
				g.Color = num4;
				gw.MarkDirty();
				Gfx.Sound("SELECT");
			}
		}
		float num7 = x + (float)Lore.Palette.Length * (num2 + num3) + 12f;
		Gfx.Rect(num7, num + 24f, x + w - num7, num2, Col.Rgb(g.Color));
		Gfx.TextMid($"#{g.Color:X6}", num7 + (x + w - num7) / 2f, num + 24f + num2 / 2f, 0.32f, (Lum(g.Color) > 150) ? new Col(15, 15, 18) : Theme.Text, Align.Center);
		int v = g.R;
		int v2 = g.G;
		int v3 = g.B;
		float num8 = num + 74f;
		if (false | ChannelSlider("ed.r", "R", x, num8, w, ref v, new Col(230, 70, 70)) | ChannelSlider("ed.g", "G", x, num8 + 28f, w, ref v2, new Col(70, 200, 90)) | ChannelSlider("ed.b", "B", x, num8 + 56f, w, ref v3, new Col(70, 120, 235)))
		{
			g.Color = (v << 16) | (v2 << 8) | v3;
			gw.MarkDirty();
		}
		float num9 = num8 + 104f;
		Label(Loc.T("gw.status"), x, num9);
		int num10 = (gw.Map.Loaded ? gw.Map.DistrictsOf(g.Id, gw.S).Count : 0);
		Gfx.TextFit(g.Eliminated ? Loc.T("gw.eliminated") : string.Format("{0} {1}", num10, Loc.T("gw.districts")), x, num9 + 22f, w, 0.32f, g.Eliminated ? Theme.Accent : Theme.Text);
		WarState warState = gw.Map.Wars.FirstOrDefault((WarState wr) => wr.Attacker == g.Id || wr.Defender == g.Id);
		if (warState != null)
		{
			Gang gang = gw.S.Find((warState.Attacker == g.Id) ? warState.Defender : warState.Attacker);
			Gfx.TextFit(Loc.T((warState.Attacker == g.Id) ? "gw.attacking" : "gw.defending") + ": " + gang?.Name, x, num9 + 52f, w, 0.32f, Theme.Accent);
		}
	}

	private void ModelTab(Gang g, bool vehicle, float x, float y, float w)
	{
		string text = "ed.search." + (vehicle ? "veh" : "ped");
		bool flag = Ui.EditingId == text;
		string value = newModel ?? "";
		Ui.TextField(text, x, y, w - 56f, 44f, ref value, Loc.T(vehicle ? "gw.search.veh" : "gw.search.ped"), true);
		if (Ui.EditingId == text)
		{
			newModel = Ui.EditBuffer.ToString();
		}
		else if (flag)
		{
			newModel = Ui.EditBuffer.ToString().Trim();
		}
		else
		{
			newModel = value;
		}
		if (Ui.Button("ed.search.clear", x + w - 56f + 10f, y, 46f, 44f, "X", BtnStyle.Ghost, newModel.Length > 0, 0.32f))
		{
			newModel = "";
			if (Ui.EditingId == text)
			{
				Ui.EditBuffer.Clear();
			}
		}
		List<string> selected = (vehicle ? g.Vehicles : g.Skins);
		Func<string, string> labelOf = (vehicle ? new Func<string, string>(Lore.VehicleLabel) : new Func<string, string>(Lore.LabelOf));
		int limit = (vehicle ? 10 : int.MaxValue);
		float y2 = y + 58f;
		string text2 = newModel.Trim();
		if (text2 != lastQuery)
		{
			lastQuery = text2;
			if (vehicle)
			{
				vehicleScroll = 0;
			}
			else
			{
				skinScroll = 0;
			}
		}
		if (text2.Length == 0)
		{
			IEnumerable<string> catalog = (vehicle ? Lore.VehicleCatalog.Select(((string model, string label) v) => v.model) : Lore.PedCatalog.Select(((string model, string label) p) => p.model));
			if (vehicle)
			{
				Checklist("veh.", catalog, selected, labelOf, g, x, y2, w, 8, ref vehicleScroll, limit);
			}
			else
			{
				Checklist("skin.", catalog, selected, labelOf, g, x, y2, w, 8, ref skinScroll, limit);
			}
			return;
		}
		List<string> list = (from e in ModelCatalog.Search(text2, vehicle)
			select e.Model).ToList();
		string text3 = text2.ToLowerInvariant();
		if (!list.Contains(text3) && IsModel(text3, vehicle))
		{
			list.Insert(0, text3);
		}
		Gfx.TextMid((list.Count == 0) ? Loc.T("gw.nothing") : string.Format("{0}: {1}{2}", Loc.T("gw.found"), list.Count, (list.Count >= 80) ? "+" : ""), x + w - 56f - 12f - ((Ui.EditingId == text) ? 52f : 0f), y + 22f, 0.28f, (list.Count == 0) ? Theme.Accent : Theme.Muted, Align.Right);
		if (list.Count != 0)
		{
			if (vehicle)
			{
				Checklist("vehs.", list, selected, labelOf, g, x, y2, w, 8, ref vehicleScroll, limit, appendSelected: false);
			}
			else
			{
				Checklist("skins.", list, selected, labelOf, g, x, y2, w, 8, ref skinScroll, limit, appendSelected: false);
			}
		}
	}

	private static bool IsModel(string model, bool vehicle)
	{
		int num = (int)ModelCatalog.HashOf(model);
		if (Function.Call<bool>(Hash.IS_MODEL_IN_CDIMAGE, num))
		{
			return Function.Call<bool>(vehicle ? Hash.IS_MODEL_A_VEHICLE : Hash.IS_MODEL_A_PED, num);
		}
		return false;
	}

	private void Checklist(string prefix, IEnumerable<string> catalog, List<string> selected, Func<string, string> labelOf, Gang g, float x, float y, float w, int visibleRows, ref int scroll, int limit, bool appendSelected = true)
	{
		List<string> models = catalog.ToList();
		if (appendSelected)
		{
			models.AddRange(selected.Where((string m) => !models.Contains(m)));
		}
		float num = (w - 12f) / 2f;
		int count = (models.Count + 1) / 2;
		Ui.Scroll(ref scroll, count, visibleRows, (int i) => prefix + models[i * 2], x, y, w, (float)visibleRows * 36f);
		bool flag = selected.Count >= limit;
		for (int j = 0; j < models.Count; j++)
		{
			string text = models[j];
			string text2 = prefix + text;
			int num2 = j / 2;
			int num3 = j % 2;
			if (num2 < scroll || num2 >= scroll + visibleRows)
			{
				Ui.Ghost(text2);
				continue;
			}
			float num4 = x + (float)num3 * (num + 12f);
			float num5 = y + (float)(num2 - scroll) * 36f;
			bool flag2 = selected.Contains(text);
			bool flag3 = Ui.Reg(text2, num4, num5, num, 32f);
			float num6 = Ui.Anim(text2, (Ui.Focused(text2) || flag3) ? 1f : 0f);
			Gfx.Rect(num4, num5, num, 32f, Col.Lerp(Theme.Surface, Theme.SurfaceHi, num6));
			if (num6 > 0.05f)
			{
				Gfx.Frame(num4, num5, num, 32f, 1f, Theme.Accent.Fade(num6));
			}
			float num7 = num4 + 10f;
			float num8 = num5 + 7f;
			Gfx.Frame(num7, num8, 18f, 18f, 2f, flag2 ? Col.Rgb(g.Color) : Theme.Dim);
			if (flag2)
			{
				Gfx.Rect(num7 + 5f, num8 + 5f, 8f, 8f, Col.Rgb(g.Color));
			}
			string text3 = labelOf(text);
			Gfx.TextMid(c: flag2 ? Theme.Text : (flag ? Theme.Dim : Theme.Muted), s: Gfx.Fit(text3, num * 0.55f, 0.32f), x: num4 + 38f, cy: num5 + 16f, scale: 0.3f);
			if (text3 != text)
			{
				Gfx.TextMid(Gfx.Fit(text, num * 0.36f, 0.28f), num4 + num - 10f, num5 + 16f, 0.28f, Theme.Dim, Align.Right);
			}
			if (!Ui.Activated(text2, flag3))
			{
				continue;
			}
			if (flag2)
			{
				selected.Remove(text);
			}
			else
			{
				if (flag)
				{
					Gfx.Sound("ERROR");
					continue;
				}
				selected.Add(text);
			}
			gw.MarkDirty();
			Gfx.Sound(flag2 ? "BACK" : "SELECT");
		}
	}

	private static int Lum(int rgb)
	{
		return (((rgb >> 16) & 0xFF) * 3 + ((rgb >> 8) & 0xFF) * 6 + (rgb & 0xFF)) / 10;
	}

	private static bool ChannelSlider(string id, string label, float x, float y, float w, ref int v, Col fill)
	{
		Gfx.TextMid(label, x, y + 11f, 0.32f, Theme.Muted);
		bool result = Ui.Slider(id, x + 24f, y, w - 84f, 22f, ref v, 0, 255, fill);
		Gfx.TextMid(v.ToString(), x + w, y + 11f, 0.32f, Theme.Text, Align.Right);
		return result;
	}

	private void DrawHub(float slide)
	{
		float x = (Gfx.VW - 1240f) / 2f;
		float num = 110f + slide;
		Panel(x, num, 1240f, 860f);
		float cw;
		float ch;
		float cy;
		if (!BackButton(x + 40f, num + 34f))
		{
			Header(x + 40f + 60f, num + 34f, 1100f, Loc.T("gw.title"), Loc.T("hub.subtitle"), Loc.T("hint.back"));
			float num2 = num + 140f;
			Gfx.Rect(x + 40f, num2, 1160f, 60f, Theme.Surface);
			bool value = gw.Enabled;
			Gfx.TextMid(Loc.T("gw.toggle"), x + 40f + 20f, num2 + 30f, 0.32f, Theme.Text);
			if (Ui.Toggle("hub.enabled", x + 40f + 250f, num2 + 15f, 60f, 30f, ref value))
			{
				gw.SetEnabled(value);
			}
			Gang gang = gw.S.Find(gw.S.MyGangId);
			Gfx.TextMid(Gfx.Fit(Loc.T("gw.mygang") + ":  " + (gang?.Name ?? Loc.T("gw.nogang")) + ((gang != null && gw.Map.Loaded) ? $"   {Politics.RankName(gw.Politics.Rank)} ({gw.Politics.TerritoryShare:0.#}%)" : ""), 500f, 0.32f), x + 40f + 360f, num2 + 30f, 0.32f, (gang != null) ? Col.Rgb(gang.Color) : Theme.Muted);
			int num3 = (gw.Map.Loaded ? gw.Map.Wars.Count : 0);
			Gfx.TextMid(string.Format("{0}:  {1}", Loc.T("hub.wars"), num3), x + 1240f - 40f - 20f, num2 + 30f, 0.32f, (num3 > 0) ? Theme.Accent : Theme.Muted, Align.Right);
			if (gw.Politics.D.FinaleShown && Ui.Button("hub.finale", x + 1240f - 40f - 330f, num2 + 12f, 150f, 36f, Loc.T("fin.results"), BtnStyle.Ghost, enabled: true, 0.28f))
			{
				OpenFinale();
			}
			cw = 373.33334f;
			ch = 250f;
			cy = num2 + 84f;
			int num4 = ((gang != null && gw.Map.Loaded) ? gw.Map.DistrictsOf(gang.Id, gw.S).Count : 0);
			HubCard("hub.planning", "01", Loc.T("hub.planning"), Loc.T("hub.planning.desc"), (gang != null) ? string.Format("{0} {1}", num4, Loc.T("gw.districts")) : "", CX(0), CY(0), cw, ch, Page.Planning);
			HubCard("hub.gangs", "02", Loc.T("hub.gangs"), Loc.T("hub.gangs.desc"), string.Format("{0} {1}", gw.S.Gangs.Count, Loc.T("hub.gangcount")), CX(1), CY(1), cw, ch, Page.Gangs);
			int count = gw.Politics.D.Pending.Count;
			HubCard("hub.politics", "03", Loc.T("hub.politics"), Loc.T("hub.politics.desc"), gw.Endgame ? Loc.T("fed.politicsoff") : ((count > 0) ? string.Format("{0}: {1}", Loc.T("ev.waiting"), count) : string.Format("{0}: {1:0}", Loc.T("pol.authority"), gw.Politics.Authority)), CX(2), CY(2), cw, ch, Page.Politics);
			HubCard("hub.powers", "04", Loc.T("pw.title"), Loc.T("pw.desc"), string.Format("{0}: {1:0}", Loc.T("pol.authority"), gw.Politics.Authority), CX(3), CY(3), cw, ch, Page.Powers);
			HubCard("hub.crew", "05", Loc.T("crew.title"), Loc.T("crew.desc"), $"{gw.Ai.CompanionCount}/{gw.Crew.MaxActive}  ({gw.Crew.Friends.Count((Friend f) => !f.Dead)})", CX(4), CY(4), cw, ch, Page.Crew);
			HubCard("hub.settings", "06", Loc.T("hub.settings"), Loc.T("hub.settings.desc"), "", CX(5), CY(5), cw, ch, Page.Settings);
			RepStrip(x + 40f, num + 762f, 1160f);
		}
		float CX(int i)
		{
			return x + 40f + (float)(i % 3) * (cw + 20f);
		}
		float CY(int i)
		{
			return cy + (float)(i / 3) * (ch + 20f);
		}
	}

	private void HubCard(string id, string number, string title, string desc, string stat, float x, float y, float w, float h, Page target)
	{
		bool flag = Ui.Reg(id, x, y, w, h);
		float num = Ui.Anim(id, (Ui.Focused(id) || flag) ? 1f : 0f);
		Gfx.Rect(x, y, w, h, Col.Lerp(Theme.Surface, Theme.SurfaceHi, num));
		Gfx.Frame(x, y, w, h, 1f, Col.Lerp(Theme.Border, Theme.Accent, num));
		Gfx.Rect(x, y, w * (0.25f + 0.75f * num), 4f, Theme.Accent);
		float pad = 24f;
		float maxWidth = w - 2f * pad;
		float num2 = y + 24f;
		num2 += Gfx.ParagraphMax(title, x + pad, num2, maxWidth, SzTitle, Theme.Text, 2, 4);
		float bottom = y + h - 24f;
		float statH = (stat.Length > 0) ? (Gfx.LineAdvance(SzBody) + 8f) : 0f;
		int lines = (int)Math.Floor((bottom - statH - (num2 + 8f)) / Gfx.LineAdvance(SzSmall));
		if (lines >= 1)
		{
			Gfx.ParagraphMax(desc, x + pad, num2 + 8f, maxWidth, SzSmall, Theme.Muted, Math.Min(lines, 4));
		}
		if (stat.Length > 0)
		{
			Gfx.TextFit(stat, x + pad, bottom - Gfx.LineAdvance(SzBody), maxWidth - 28f, SzBody, Theme.Accent);
		}
		Gfx.Text(">", x + w - 36f, y + h - 48f, 0.5f, Col.Lerp(Theme.Dim, Theme.Text, num));
		if (Ui.Activated(id, flag))
		{
			if (target == Page.Gangs && (selectedGang == null || gw.S.Find(selectedGang) == null))
			{
				selectedGang = gw.S.Gangs.FirstOrDefault()?.Id;
			}
			Go(target);
		}
	}

	private void DrawSettings(float slide)
	{
		float num = (Gfx.VW - 1180f) / 2f;
		float num2 = 20f + slide;
		Panel(num, num2, 1180f, 1040f);
		if (BackButton(num + 40f, num2 + 34f))
		{
			return;
		}
		Header(num + 40f + 60f, num2 + 34f, 1040f, Loc.T("hub.settings"), Loc.T("hub.settings.desc"), Loc.T("hint.back"));
		Settings s = gw.S;
		float num3 = 530f;
		float num4 = num + 40f;
		float x = num + 40f + num3 + 40f;
		float num5 = num2 + 148f;
		Label(Loc.T("set.general"), num4, num5);
		float num6 = num5 + 28f;
		bool value = gw.Enabled;
		Row(num4, num6, num3, Loc.T("gw.toggle"));
		if (Ui.Toggle("set.enabled", num4 + num3 - 76f, num6 + 13f, 60f, 30f, ref value))
		{
			gw.SetEnabled(value);
		}
		num6 += 54f;
		Row(num4, num6, num3, Loc.T("diff.title"));
		float num7 = 118f;
		for (int i = 0; i < Difficulty.All.Length; i++)
		{
			string text = Difficulty.All[i];
			bool flag = text == Difficulty.Current;
			float x2 = num4 + num3 - 16f - (float)(Difficulty.All.Length - i) * (num7 + 6f) + 6f;
			if (Ui.Button("set.diff." + text, x2, num6 + 9f, num7, 38f, Difficulty.Name(text), flag ? BtnStyle.Primary : BtnStyle.Normal, enabled: true, 0.28f) && !flag)
			{
				pendingDifficulty = text;
				resetStep = 1;
				Ui.ResetFocus();
			}
			if (Ui.Hover(x2, num6 + 9f, num7, 38f))
			{
				Ui.Tooltip = Loc.T("diff." + text + ".d");
			}
		}
		num6 += 54f;
		Row(num4, num6, num3, Loc.T("gw.mygang"));
		MyGangSelector(num4 + num3 - 276f, num6 + 8f, 260f, 40f);
		num6 += 54f;
		GangSkinRow(num4, num6, num3);
		num6 += 54f;
		bool value2 = s.WorldTerritories;
		Row(num4, num6, num3, Loc.T("gw.world"));
		if (Ui.Toggle("set.world", num4 + num3 - 76f, num6 + 13f, 60f, 30f, ref value2))
		{
			gw.SetWorldTerritories(value2);
		}
		num6 += 54f;
		bool value3 = s.FromZero;
		Row(num4, num6, num3, Loc.T("set.fromzero"));
		if (Ui.Hover(num4, num6, num3 - 90f, 54f))
		{
			Ui.Tooltip = Loc.T("set.fromzero.d");
		}
		if (Ui.Toggle("set.fromzero", num4 + num3 - 76f, num6 + 13f, 60f, 30f, ref value3))
		{
			s.FromZero = value3;
			if (value3)
			{
				s.FromZeroDone = s.MyGangId ?? "";
			}
			gw.SaveSettings();
		}
		num6 += 54f;
		Row(num4, num6, num3, Loc.T("set.voice"));
		if (Ui.Selector("set.voicepick", num4 + num3 - 286f, num6 + 8f, 190f, 40f, Loc.T("set.voice." + s.StreakVoice)) != 0)
		{
			s.StreakVoice = ((s.StreakVoice == "male") ? "female" : "male");
			gw.SaveSettings();
		}
		bool value4 = s.StreakVoiceOn;
		if (Ui.Toggle("set.voiceon", num4 + num3 - 76f, num6 + 13f, 60f, 30f, ref value4))
		{
			s.StreakVoiceOn = value4;
			gw.SaveSettings();
		}
		num6 += 54f;
		Row(num4, num6, num3, Loc.T("set.map"));
		if (Ui.Button("set.openmap", num4 + num3 - 216f, num6 + 8f, 200f, 40f, Loc.T("gw.openmap"), BtnStyle.Normal, enabled: true, 0.32f))
		{
			OpenMap();
		}
		num6 += 54f;
		int v = s.MapAlpha;
		if (SettingSlider("set.alpha", Loc.T("set.alpha"), num4, num6, num3, ref v, 20, 255, ""))
		{
			s.MapAlpha = v;
			gw.MarkDirty();
		}
		num6 += 66f;
		num6 += Gfx.Paragraph(Loc.T("set.movedhint"), num4, num6, num3, 0.28f, Theme.Dim) + 16f;
		if (s.DebugMode)
		{
			GangDebugTests(num4, num6, num3);
		}
		Label(Loc.T("set.balance"), x, num5);
		BalanceList(BalanceRows(), ref balanceScroll, x, num5 + 28f, num3, num2 + 1040f - 40f - (num5 + 28f));
	}

	private void GangSkinRow(float x, float y, float w)
	{
		Settings s = gw.S;
		Gang gang = s.Find(s.MyGangId);
		List<string> list = gang?.Skins ?? new List<string>();
		string text = Loc.T("set.gangskin");
		Row(x, y, w, text);
		float num = x + 18f + Gfx.TextWidth(text, 0.32f) + 14f;
		float w2 = Math.Max(120f, x + w - 88f - num);
		if (Ui.Hover(x, y, num - x, 52f))
		{
			Ui.Tooltip = Loc.T("set.gangskin.d");
		}
		if (Jobs == null || gang == null || list.Count == 0)
		{
			Gfx.TextMid(Loc.T((gang == null) ? "gw.pickgang" : "set.gangskin.none"), x + w - 16f, y + 26f, 0.28f, Theme.Dim, Align.Right);
			return;
		}
		if (!list.Contains(s.GangSkinModel ?? ""))
		{
			s.GangSkinModel = list[0];
		}
		int num2 = Ui.Selector("set.gangskinpick", num, y + 8f, w2, 40f, Lore.LabelOf(s.GangSkinModel));
		if (num2 != 0)
		{
			int index = (list.IndexOf(s.GangSkinModel) + num2 + list.Count) % list.Count;
			s.GangSkinModel = list[index];
			gw.SaveSettings();
			if (s.GangSkinOn)
			{
				Jobs.Skins.Choose(s.GangSkinModel);
			}
		}
		bool value = s.GangSkinOn && Jobs.Skins.Enabled && list.Contains(Jobs.Skins.Model ?? "");
		if (Ui.Toggle("set.gangskinon", x + w - 76f, y + 13f, 60f, 30f, ref value))
		{
			s.GangSkinOn = value;
			gw.SaveSettings();
			if (value)
			{
				Jobs.Skins.Choose(s.GangSkinModel);
			}
			else
			{
				Jobs.Skins.SetEnabled(on: false);
			}
		}
	}

	private static BalanceRow Sec(string key)
	{
		return new BalanceRow
		{
			Key = key
		};
	}

	private static BalanceRow Num(string key, int min, int max, string unit, Func<int> get, Action<int> set)
	{
		return new BalanceRow
		{
			Key = key,
			Min = min,
			Max = max,
			Unit = unit,
			Get = get,
			Set = set
		};
	}

	private List<BalanceRow> BalanceRows()
	{
		Settings s = gw.S;
		string unit = Loc.T("hud.sec");
		string unit2 = Loc.T("set.min");
		List<BalanceRow> list = new List<BalanceRow>
		{
			Sec("set.sec.layout"),
			Num("set.zonemin", 20, 200, "m", () => (int)s.ZoneMin, delegate(int v)
			{
				Layout(delegate
				{
					s.ZoneMin = v;
					s.ZoneMax = Math.Max(s.ZoneMax, (float)v * 2f);
				});
			}),
			Num("set.zonemax", 60, 600, "m", () => (int)s.ZoneMax, delegate(int v)
			{
				Layout(delegate
				{
					s.ZoneMax = Math.Max(v, s.ZoneMin * 2f);
				});
			}),
			Num("set.districtsize", 150, 1000, "m", () => s.DistrictSize, delegate(int v)
			{
				Layout(delegate
				{
					s.DistrictSize = v;
				});
			}),
			Num("set.spawnfar", 40, 250, "m", () => s.SpawnFarthest, delegate(int v)
			{
				s.SpawnFarthest = v;
			}),
			Num("set.patrols", 0, 4, "", () => s.PatrolCars, delegate(int v)
			{
				s.PatrolCars = v;
			}),
			Sec("set.sec.streets"),
			Num("set.notice", 3, 60, unit, () => (int)s.NoticeSeconds, delegate(int v)
			{
				s.NoticeSeconds = v;
			}),
			Num("set.fire", 5, 120, unit, () => (int)s.FireSeconds, delegate(int v)
			{
				s.FireSeconds = v;
			}),
			Num("set.return", 10, 120, unit, () => (int)s.ReturnSeconds, delegate(int v)
			{
				s.ReturnSeconds = v;
			}),
			Num("set.cops", 0, 180, unit, () => (int)s.OwnTurfWantedDelay, delegate(int v)
			{
				s.OwnTurfWantedDelay = Math.Max(1, v);
			}),
			Num("set.crew", 1, 20, "", () => s.MaxCompanions, delegate(int v)
			{
				s.MaxCompanions = v;
			}),
			Num("set.hangouts", 0, 4, "", () => s.HangoutsMax, delegate(int v)
			{
				s.HangoutsMax = v;
			}),
			Num("set.streetcrime", 0, 100, "%", () => s.StreetCrimeChance, delegate(int v)
			{
				s.StreetCrimeChance = v;
			}),
			Num("set.raidchance", 0, 100, "%", () => s.PoliceRaidChance, delegate(int v)
			{
				s.PoliceRaidChance = v;
			}),
			Num("set.raidresist", 0, 100, "%", () => s.RaidResistChance, delegate(int v)
			{
				s.RaidResistChance = v;
			}),
			Num("set.mkprice", 50, 300, "%", () => s.MarketPricePct, delegate(int v)
			{
				s.MarketPricePct = v;
			}),
			Num("set.mksell", 10, 100, "%", () => s.MarketSellPct, delegate(int v)
			{
				s.MarketSellPct = v;
			}),
			Num("set.combatdrop", 0, 100, "%", () => s.CombatDropPct, delegate(int v)
			{
				s.CombatDropPct = v;
			}),
			Num("set.shipint", 5, 120, unit2, () => s.ShipIntervalMinutes, delegate(int v)
			{
				s.ShipIntervalMinutes = v;
			}),
			Num("set.shipchance", 0, 100, "%", () => s.ShipChance, delegate(int v)
			{
				s.ShipChance = v;
			}),
			Sec("set.sec.wars"),
			Num("set.warint", 1, 60, unit2, () => (int)s.WarIntervalMinutes, delegate(int v)
			{
				s.WarIntervalMinutes = v;
			}),
			Num("set.warchance", 0, 100, "%", () => (int)Math.Round(s.WarChance * 100f), delegate(int v)
			{
				s.WarChance = (float)v / 100f;
			}),
			Num("set.warlen", 1, 30, unit2, () => (int)s.WarMinutes, delegate(int v)
			{
				s.WarMinutes = v;
			}),
			Num("set.fighterseasy", 5, 100, "", () => s.FightersEasy, delegate(int v)
			{
				s.FightersEasy = v;
			}),
			Num("set.fightersnormal", 5, 100, "", () => s.FightersNormal, delegate(int v)
			{
				s.FightersNormal = v;
			}),
			Num("set.fightershard", 5, 100, "", () => s.FightersHard, delegate(int v)
			{
				s.FightersHard = v;
			}),
			Num("set.raidmin", 1, 40, "", () => s.RaidMin, delegate(int v)
			{
				s.RaidMin = v;
				s.RaidMax = Math.Max(s.RaidMax, v);
			}),
			Num("set.raidmax", 1, 40, "", () => s.RaidMax, delegate(int v)
			{
				s.RaidMax = v;
				s.RaidMin = Math.Min(s.RaidMin, v);
			}),
			Num("set.respawn", 1, 120, unit2, () => (int)s.RespawnMinutes, delegate(int v)
			{
				s.RespawnMinutes = v;
			}),
			Num("set.possesshp", 200, 1000, "", () => s.PossessHealth, delegate(int v)
			{
				s.PossessHealth = v;
			}),
			Sec("set.sec.neutral"),
			Num("set.capture", 10, 300, unit, () => (int)s.NeutralCaptureSeconds, delegate(int v)
			{
				s.NeutralCaptureSeconds = v;
			}),
			Num("set.invasion", 0, 100, "%", () => (int)Math.Round(s.InvasionChance * 100f), delegate(int v)
			{
				s.InvasionChance = (float)v / 100f;
			}),
			Sec("set.sec.resources"),
			Num("set.restick", 5, 180, unit2, () => (int)s.ResourceTickMinutes, delegate(int v)
			{
				s.ResourceTickMinutes = v;
			}),
			Num("set.resgrowmin", 0, 30, "", () => s.ResourceGrowMin, delegate(int v)
			{
				s.ResourceGrowMin = v;
				s.ResourceGrowMax = Math.Max(s.ResourceGrowMax, v);
			}),
			Num("set.resgrowmax", 0, 30, "", () => s.ResourceGrowMax, delegate(int v)
			{
				s.ResourceGrowMax = v;
				s.ResourceGrowMin = Math.Min(s.ResourceGrowMin, v);
			}),
			Num("set.resloss", 0, 30, "", () => s.ResourceLossMax, delegate(int v)
			{
				s.ResourceLossMax = v;
			}),
			Num("set.resgrowchance", 0, 100, "%", () => (int)Math.Round(s.ResourceGrowChance * 100f), delegate(int v)
			{
				s.ResourceGrowChance = (float)v / 100f;
			}),
			Num("set.ownincmin", 0, 20, "", () => s.OwnIncomeMin, delegate(int v)
			{
				s.OwnIncomeMin = v;
				s.OwnIncomeMax = Math.Max(s.OwnIncomeMax, v);
			}),
			Num("set.ownincmax", 0, 20, "", () => s.OwnIncomeMax, delegate(int v)
			{
				s.OwnIncomeMax = v;
				s.OwnIncomeMin = Math.Min(s.OwnIncomeMin, v);
			}),
			Num("set.slowabove", 0, 100, "", () => s.SlowGrowAbove, delegate(int v)
			{
				s.SlowGrowAbove = v;
			}),
			Num("set.slowmin", 0, 20, "", () => s.SlowGrowMin, delegate(int v)
			{
				s.SlowGrowMin = v;
				s.SlowGrowMax = Math.Max(s.SlowGrowMax, v);
			}),
			Num("set.slowmax", 0, 20, "", () => s.SlowGrowMax, delegate(int v)
			{
				s.SlowGrowMax = v;
				s.SlowGrowMin = Math.Min(s.SlowGrowMin, v);
			}),
			Num("set.killdrain", 0, 500, "/100", () => s.KillDrainX100, delegate(int v)
			{
				s.KillDrainX100 = v;
			}),
			Num("set.vans", 0, 2, "", () => s.VansPerDistrict, delegate(int v)
			{
				s.VansPerDistrict = v;
			}),
			Num("set.vanrespawn", 1, 120, unit2, () => (int)s.VanRespawnMinutes, delegate(int v)
			{
				s.VanRespawnMinutes = v;
			}),
			Sec("set.sec.expansion"),
			Num("set.neutralcost", 0, 100, "", () => s.NeutralCost, delegate(int v)
			{
				s.NeutralCost = v;
			}),
			Num("set.attackcost", 0, 100, "", () => s.AttackCost, delegate(int v)
			{
				s.AttackCost = v;
			}),
			Num("set.expint", 1, 120, unit2, () => (int)s.ExpansionIntervalMinutes, delegate(int v)
			{
				s.ExpansionIntervalMinutes = v;
			}),
			Num("set.expchance", 0, 100, "%", () => (int)Math.Round(s.ExpansionChance * 100f), delegate(int v)
			{
				s.ExpansionChance = (float)v / 100f;
			}),
			Sec("set.sec.actions"),
			Num("set.actcd", 1, 120, unit2, () => (int)s.ActionCooldownMinutes, delegate(int v)
			{
				s.ActionCooldownMinutes = v;
			}),
			Num("set.brawlside", 5, 30, "", () => s.BrawlSide, delegate(int v)
			{
				s.BrawlSide = v;
			}),
			Num("set.brawlhp", 0, 200, "%", () => s.BrawlHpBonus, delegate(int v)
			{
				s.BrawlHpBonus = v;
			}),
			Num("set.brawlreward", 0, 100, "", () => s.BrawlReward, delegate(int v)
			{
				s.BrawlReward = v;
			}),
			Num("set.brawlmin", 1, 30, unit2, () => s.BrawlMinutes, delegate(int v)
			{
				s.BrawlMinutes = v;
			}),
			Num("set.negchance", 0, 100, "%", () => s.NegotiationChance, delegate(int v)
			{
				s.NegotiationChance = v;
			}),
			Num("set.negreward", 0, 50, "", () => s.NegotiationReward, delegate(int v)
			{
				s.NegotiationReward = v;
			}),
			Num("set.raidenemies", 5, 60, "", () => s.RaidEnemies, delegate(int v)
			{
				s.RaidEnemies = v;
			}),
			Num("set.raidreward", 0, 100, "", () => s.RaidReward, delegate(int v)
			{
				s.RaidReward = v;
			}),
			Num("set.carmin", 1, 10, unit2, () => (int)s.CarMinutes, delegate(int v)
			{
				s.CarMinutes = v;
			}),
			Num("set.carreward", 0, 50, "", () => s.CarReward, delegate(int v)
			{
				s.CarReward = v;
			}),
			Num("set.carpenalty", 0, 50, "", () => s.CarPenalty, delegate(int v)
			{
				s.CarPenalty = v;
			}),
			Num("set.dealtarget", 1, 20, "", () => s.DealTarget, delegate(int v)
			{
				s.DealTarget = v;
			}),
			Num("set.dealrisk", 0, 100, "%", () => s.DealRisk, delegate(int v)
			{
				s.DealRisk = v;
			}),
			Num("set.dealmin", 1, 30, unit2, () => (int)s.DealMinutes, delegate(int v)
			{
				s.DealMinutes = v;
			}),
			Num("set.dealdrain", 0, 100, "", () => s.DealDrain, delegate(int v)
			{
				s.DealDrain = v;
			}),
			Num("set.dealreward", 0, 100, "", () => s.DealReward, delegate(int v)
			{
				s.DealReward = v;
			}),
			Sec("set.sec.hit"),
			Num("set.hitint", 1, 120, unit2, () => (int)s.HitIntervalMinutes, delegate(int v)
			{
				s.HitIntervalMinutes = v;
			}),
			Num("set.hitchance", 0, 100, "%", () => s.HitChance, delegate(int v)
			{
				s.HitChance = v;
			}),
			Num("set.hitcars", 1, 5, "", () => s.HitCarsMax, delegate(int v)
			{
				s.HitCarsMax = v;
			}),
			Num("set.hitmin", 0, 100, "", () => s.HitRewardMin, delegate(int v)
			{
				s.HitRewardMin = v;
				s.HitRewardMax = Math.Max(s.HitRewardMax, v);
			}),
			Num("set.hitmax", 0, 100, "", () => s.HitRewardMax, delegate(int v)
			{
				s.HitRewardMax = v;
				s.HitRewardMin = Math.Min(s.HitRewardMin, v);
			}),
			Sec("set.sec.politics"),
			Num("set.evint", 1, 60, unit2, () => (int)s.EventIntervalMinutes, delegate(int v)
			{
				s.EventIntervalMinutes = v;
			}),
			Num("set.evchance", 0, 100, "%", () => s.EventChance, delegate(int v)
			{
				s.EventChance = v;
			}),
			Num("set.evexpire", 1, 60, unit2, () => (int)s.EventExpireMinutes, delegate(int v)
			{
				s.EventExpireMinutes = v;
			}),
			Num("set.newsgap", 0, 30, unit2, () => (int)s.NewsGapMinutes, delegate(int v)
			{
				s.NewsGapMinutes = v;
			}),
			Num("set.opdecay", 0, 300, "%", () => s.OpinionDecay, delegate(int v)
			{
				s.OpinionDecay = v;
			}),
			Num("set.waropinion", -100, 0, "", () => s.WarOpinion, delegate(int v)
			{
				s.WarOpinion = v;
			}),
			Num("set.trucecost", 0, 100, "", () => s.TruceCost, delegate(int v)
			{
				s.TruceCost = v;
			}),
			Num("set.trucemin", 5, 240, unit2, () => (int)s.TruceMinutes, delegate(int v)
			{
				s.TruceMinutes = v;
			}),
			Num("set.pactcost", 0, 100, "", () => s.PactCost, delegate(int v)
			{
				s.PactCost = v;
			}),
			Num("set.pactmin", 5, 480, unit2, () => (int)s.PactMinutes, delegate(int v)
			{
				s.PactMinutes = v;
			}),
			Num("set.allyop", 0, 100, "", () => s.AllianceOpinion, delegate(int v)
			{
				s.AllianceOpinion = v;
			}),
			Num("set.allyauth", 0, 100, "", () => s.AllianceAuthority, delegate(int v)
			{
				s.AllianceAuthority = v;
			}),
			Num("set.bribecost", 0, 50, "", () => s.BribeCost, delegate(int v)
			{
				s.BribeCost = v;
			}),
			Num("set.bribeop", 0, 50, "", () => s.BribeOpinion, delegate(int v)
			{
				s.BribeOpinion = v;
			}),
			Num("set.tribute", 0, 20, "", () => s.TributeAmount, delegate(int v)
			{
				s.TributeAmount = v;
			}),
			Num("set.vassalshare", 0, 100, "%", () => s.VassalShare, delegate(int v)
			{
				s.VassalShare = v;
			}),
			Num("set.business", 0, 10, "", () => s.BusinessIncome, delegate(int v)
			{
				s.BusinessIncome = v;
			}),
			Num("set.vendetta", 0, 500, "/100", () => s.VendettaKillX100, delegate(int v)
			{
				s.VendettaKillX100 = v;
			}),
			Num("set.diplocd", 0, 60, unit2, () => (int)s.DiploCooldownMinutes, delegate(int v)
			{
				s.DiploCooldownMinutes = v;
			}),
			Num("set.schemetime", 20, 300, "%", () => s.SchemeTime, delegate(int v)
			{
				s.SchemeTime = v;
			}),
			Num("set.schemesucc", -50, 50, "%", () => s.SchemeSuccessBonus, delegate(int v)
			{
				s.SchemeSuccessBonus = v;
			}),
			Num("set.schemedisc", -50, 50, "%", () => s.SchemeDiscoveryBonus, delegate(int v)
			{
				s.SchemeDiscoveryBonus = v;
			}),
			Num("set.aischeme", 0, 100, "%", () => s.AiSchemeChance, delegate(int v)
			{
				s.AiSchemeChance = v;
			}),
			Num("set.aidiplo", 0, 100, "%", () => s.AiDiplomacyChance, delegate(int v)
			{
				s.AiDiplomacyChance = v;
			}),
			Num("set.friendop", 0, 100, "", () => s.FriendOpinion, delegate(int v)
			{
				s.FriendOpinion = v;
			}),
			Num("set.aiallies", 1, 4, "", () => s.AiAllianceMax, delegate(int v)
			{
				s.AiAllianceMax = v;
			}),
			Num("set.coalition", 0, 90, "%", () => s.CoalitionPct, delegate(int v)
			{
				s.CoalitionPct = v;
			}),
			Num("set.coalstr", 0, 300, "%", () => s.CoalitionStrength, delegate(int v)
			{
				s.CoalitionStrength = v;
			}),
			Num("set.councilcost", 0, 50, "", () => s.CouncilCost, delegate(int v)
			{
				s.CouncilCost = v;
			}),
			Num("set.rewardcost", 0, 50, "", () => s.RewardCost, delegate(int v)
			{
				s.RewardCost = v;
			}),
			Num("set.loydrift", 0, 20, "", () => s.LoyaltyDrift, delegate(int v)
			{
				s.LoyaltyDrift = v;
			}),
			Num("set.councileff", 0, 300, "%", () => s.CouncilEffect, delegate(int v)
			{
				s.CouncilEffect = v;
			}),
			Num("set.authgain", 0, 300, "%", () => s.AuthorityGain, delegate(int v)
			{
				s.AuthorityGain = v;
			}),
			Num("set.assassin", 2, 30, unit2, () => (int)s.AssassinMinutes, delegate(int v)
			{
				s.AssassinMinutes = v;
			}),
			Sec("set.sec.powers"),
			Num("set.stashcash", 5, 100, "", () => s.StashCash / 100, delegate(int v)
			{
				s.StashCash = v * 100;
			}),
			Num("set.drugsmax", 5, 100, "", () => s.DrugsMax, delegate(int v)
			{
				s.DrugsMax = v;
			}),
			Num("set.squadsize", 1, 6, "", () => s.SquadSize, delegate(int v)
			{
				s.SquadSize = v;
			}),
			Num("set.squaddelay", 0, 60, unit, () => s.SquadDelay, delegate(int v)
			{
				s.SquadDelay = v;
			}),
			Num("set.bodyguard", 1, 30, unit2, () => s.BodyguardMinutes, delegate(int v)
			{
				s.BodyguardMinutes = v;
			}),
			Num("set.strikedmg", 0, 100, "", () => s.StrikeDamage, delegate(int v)
			{
				s.StrikeDamage = v;
			}),
			Num("set.strikesalvos", 1, 12, "", () => s.StrikeSalvos, delegate(int v)
			{
				s.StrikeSalvos = v;
			}),
			Num("set.strikeper", 1, 25, "", () => s.StrikePerSalvo, delegate(int v)
			{
				s.StrikePerSalvo = v;
			}),
			Num("set.armymin", 1, 5, "", () => s.ArmyMinutes, delegate(int v)
			{
				s.ArmyMinutes = v;
			}),
			Num("set.armymen", 1, 8, "", () => s.ArmySoldiers, delegate(int v)
			{
				s.ArmySoldiers = v;
			})
		};
		list.Add(Sec("set.sec.crew"));
		list.Add(Num("set.crewstep", 0, 100, "", () => s.CrewAuthorityStep, delegate(int v)
		{
			s.CrewAuthorityStep = v;
		}));
		list.Add(Num("set.crewextra", 0, 10, "", () => s.CrewExtraMax, delegate(int v)
		{
			s.CrewExtraMax = v;
		}));
		list.Add(Num("set.crewhosp", 1, 120, unit2, () => s.CrewHospitalMinutes, delegate(int v)
		{
			s.CrewHospitalMinutes = v;
		}));
		list.Add(Num("set.crewlife", 0, 100, "$k", () => s.CrewLifePrice / 1000, delegate(int v)
		{
			s.CrewLifePrice = v * 1000;
		}));
		list.Add(Num("set.candrop", 0, 100, "%", () => s.CanDropChance, delegate(int v)
		{
			s.CanDropChance = v;
		}));
		list.Add(Num("set.grauth", 0, 50, "/10", () => s.GraffitiAuthorityX10, delegate(int v)
		{
			s.GraffitiAuthorityX10 = v;
		}));
		list.Add(Num("set.grcap", 0, 100, "/10", () => s.GraffitiAuthCapX10, delegate(int v)
		{
			s.GraffitiAuthCapX10 = v;
		}));
		list.Add(Num("set.canprice", 10, 2000, "$", () => s.SprayCanPrice, delegate(int v)
		{
			s.SprayCanPrice = v;
		}));
		list.Add(Sec("set.sec.money"));
		list.Add(Num("set.income", 0, 100, "$", () => s.IncomePerResource, delegate(int v)
		{
			s.IncomePerResource = v;
		}));
		list.Add(Num("set.resprice", 0, 50, "$k", () => s.ResourceBuyPrice / 1000, delegate(int v)
		{
			s.ResourceBuyPrice = v * 1000;
		}));
		list.Add(Num("set.crewtrain", 0, 200, "$k", () => s.CrewTrainPrice / 1000, delegate(int v)
		{
			s.CrewTrainPrice = v * 1000;
		}));
		list.Add(Num("set.counciltrain", 0, 300, "$k", () => s.CouncilTrainPrice / 1000, delegate(int v)
		{
			s.CouncilTrainPrice = v * 1000;
		}));
		list.Add(Sec("set.sec.feds"));
		list.Add(Num("set.fedinterval", 5, 120, unit2, () => s.FedIntervalMinutes, delegate(int v)
		{
			s.FedIntervalMinutes = v;
		}));
		list.Add(Num("set.fedchance", 0, 100, "%", () => s.FedChance, delegate(int v)
		{
			s.FedChance = v;
		}));
		list.Add(Num("set.feddefend", 1, 30, unit2, () => s.FedDefendMinutes, delegate(int v)
		{
			s.FedDefendMinutes = v;
		}));
		list.Add(Num("set.fedretake", 1, 30, unit2, () => s.FedRetakeMinutes, delegate(int v)
		{
			s.FedRetakeMinutes = v;
		}));
		list.Add(Sec("set.sec.buildings"));
		list.Add(Num("set.maxbld", 1, 8, "", () => s.MaxBuildings, delegate(int v)
		{
			s.MaxBuildings = v;
		}));
		list.Add(Num("set.overflow", 0, 100, "%", () => s.OverflowPercent, delegate(int v)
		{
			s.OverflowPercent = v;
		}));
		list.Add(Num("set.safehouse", 0, 30, "", () => s.SafehouseFighters, delegate(int v)
		{
			s.SafehouseFighters = v;
		}));
		list.Add(Num("set.garage", 0, 100, "%", () => s.GarageBonus, delegate(int v)
		{
			s.GarageBonus = v;
		}));
		list.Add(Num("set.lab", 0, 10, "", () => s.LabIncome, delegate(int v)
		{
			s.LabIncome = v;
		}));
		list.Add(Num("set.corner", 0, 10000, "$", () => s.CornerMoney, delegate(int v)
		{
			s.CornerMoney = v;
		}));
		list.Add(Num("set.launderprice", 100, 20000, "$", () => s.LaunderPrice, delegate(int v)
		{
			s.LaunderPrice = v;
		}));
		list.Add(Num("set.laundercap", 0, 50, "", () => s.LaunderCap, delegate(int v)
		{
			s.LaunderCap = v;
		}));
		list.Add(Num("set.laundergang", 0, 200, "", () => s.LaunderGangCap, delegate(int v)
		{
			s.LaunderGangCap = v;
		}));
		list.Add(Num("set.lookout", 0, 50, "%", () => s.LookoutBonus, delegate(int v)
		{
			s.LookoutBonus = v;
		}));
		list.Add(Num("set.medic", 0, 100, "%", () => s.MedicShare, delegate(int v)
		{
			s.MedicShare = v;
		}));
		list.Add(Num("set.sellprice", 0, 10000, "$", () => s.SellPrice, delegate(int v)
		{
			s.SellPrice = v;
		}));
		BuildingDef[] defs = Holdings.Defs;
		foreach (BuildingDef b in defs)
		{
			string id2 = b.Id;
			list.Add(new BalanceRow
			{
				Key = "bldcost." + id2,
				Label = Loc.T("bld." + id2) + ": " + Loc.T("set.bldcost"),
				Min = 0,
				Max = 200,
				Unit = "",
				Get = () => (!s.BuildingCost.TryGetValue(id2, out var value3)) ? b.Cost : value3,
				Set = delegate(int v)
				{
					s.BuildingCost[id2] = v;
				}
			});
		}
		PowerDef[] defs2 = GangPowers.Defs;
		foreach (PowerDef p in defs2)
		{
			string id = p.Id;
			list.Add(new BalanceRow
			{
				Key = "pw." + id,
				Label = Loc.T("pw." + id) + ": " + Loc.T("set.pwauth"),
				Min = 0,
				Max = 100,
				Unit = "",
				Get = () => (!s.PowerAuthority.TryGetValue(id, out var value2)) ? p.Authority : value2,
				Set = delegate(int v)
				{
					s.PowerAuthority[id] = v;
				}
			});
			list.Add(new BalanceRow
			{
				Key = "pwcd." + id,
				Label = Loc.T("pw." + id) + ": " + Loc.T("set.pwcd"),
				Min = 1,
				Max = 720,
				Unit = unit2,
				Get = () => (!s.PowerCooldown.TryGetValue(id, out var value)) ? p.Cooldown : value,
				Set = delegate(int v)
				{
					s.PowerCooldown[id] = v;
				}
			});
			if (id == "live")
			{
				list.Add(Num("set.liveminutes", 1, 120, unit2, () => s.LiveMinutes, delegate(int v)
				{
					s.LiveMinutes = v;
				}));
				list.Add(Num("set.livedono", 0, 100, "%", () => s.LiveDonoChance, delegate(int v)
				{
					s.LiveDonoChance = v;
				}));
				list.Add(Num("set.livedonopct", 10, 500, "%", () => s.LiveDonoPct, delegate(int v)
				{
					s.LiveDonoPct = v;
				}));
				list.Add(Num("set.livecrowd", 10, 500, "%", () => s.LiveCrowdPct, delegate(int v)
				{
					s.LiveCrowdPct = v;
				}));
			}
		}
		return list;
	}

	private void BalanceList(List<BalanceRow> rows, ref int scroll, float x, float y, float w, float h)
	{
		int num = Math.Max(1, (int)(h / 50f));
		Ui.Scroll(ref scroll, rows.Count, num, (int i) => "bal." + rows[i].Key, x, y, w, (float)num * 50f);
		for (int j = 0; j < rows.Count; j++)
		{
			BalanceRow balanceRow = rows[j];
			if (j < scroll || j >= scroll + num)
			{
				if (!balanceRow.Section)
				{
					Ui.Ghost("bal." + balanceRow.Key);
				}
				continue;
			}
			float num2 = y + (float)(j - scroll) * 50f;
			if (balanceRow.Section)
			{
				Gfx.TextFit((balanceRow.Label ?? Loc.T(balanceRow.Key)).ToUpperInvariant(), x + 4f, num2 + 18f, w - 8f, 0.28f, Theme.Accent);
				continue;
			}
			int v = balanceRow.Get();
			if (SettingSlider("bal." + balanceRow.Key, balanceRow.Label ?? Loc.T(balanceRow.Key), x, num2, w, ref v, balanceRow.Min, balanceRow.Max, balanceRow.Unit))
			{
				balanceRow.Set(v);
				gw.MarkDirty();
			}
		}
	}

	private void TestWar()
	{
		string text = null;
		if (!gw.Enabled)
		{
			text = Loc.T("gw.offhint");
		}
		else if (gw.S.Find(gw.S.MyGangId) == null)
		{
			text = Loc.T("gw.pickgang");
		}
		else if (!gw.Wars.StartWar(null, gw.S.MyGangId))
		{
			text = Loc.T("set.testfail");
		}
		if (text != null)
		{
			Toast.Show(Loc.T("set.testwar"), text, Theme.Accent);
		}
		else
		{
			Close();
		}
	}

	private void TestFinale()
	{
		string mine = gw.S.MyGangId;
		if (!gw.Enabled || !gw.Map.Loaded || gw.S.Find(mine) == null)
		{
			Toast.Show(Loc.T("set.testfinale"), Loc.T("gw.pickgang"), Theme.Accent);
			return;
		}
		gw.Politics.Quietly(delegate
		{
			foreach (int item in gw.Map.DistrictIds.ToList())
			{
				if (gw.Map.DistrictActive(item, gw.S) && gw.Map.DistrictOwner(item) != mine)
				{
					gw.Ai.ReleaseDistrict(item);
					gw.Map.SetDistrictOwner(item, mine);
				}
			}
		});
		foreach (WarState item2 in gw.Map.Wars.ToList())
		{
			gw.Wars.Cancel(item2.District);
		}
		gw.OnTerritoryChanged();
		Close();
	}

	private void TestLoot()
	{
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return;
		}
		Random random = new Random();
		Rarity[] rarities = (Rarity[])Enum.GetValues(typeof(Rarity));
		int i;
		for (i = 0; i < rarities.Length; i++)
		{
			List<ItemDef> list = ItemCatalog.All.Where((ItemDef it) => it.Rarity == rarities[i]).ToList();
			if (list.Count != 0)
			{
				Vector3 near = character.Position + character.ForwardVector * 3f + character.RightVector * (((float)i - (float)(rarities.Length - 1) / 2f) * 1.4f);
				items.Drops.SpawnDrop(list[random.Next(list.Count)], near, exact: true);
			}
		}
		Toast.Show(Loc.T("set.testloot"), "OK", Theme.Accent);
	}

	private static void Row(float x, float y, float w, string label)
	{
		Gfx.Rect(x, y, w, 52f, Theme.Surface);
		Gfx.TextMid(Gfx.Fit(label, w - 36f, 0.32f), x + 18f, y + 26f, 0.32f, Theme.Text);
	}

	private static bool SettingSlider(string id, string label, float x, float y, float w, ref int v, int min, int max, string unit)
	{
		Gfx.Rect(x, y, w, 44f, Theme.Surface);
		float num = w * 0.56f;
		if (Gfx.TextWidth(label, 0.32f) <= num)
		{
			Gfx.TextMid(label, x + 16f, y + 22f, 0.32f, Theme.Text);
		}
		else
		{
			List<string> list = Gfx.Wrap(label, num, 0.28f);
			if (list.Count == 1)
			{
				Gfx.TextMid(list[0], x + 16f, y + 22f, 0.28f, Theme.Text);
			}
			else
			{
				Gfx.TextMid(list[0], x + 16f, y + 13f, 0.28f, Theme.Text);
				Gfx.TextMid(Gfx.Fit(string.Join(" ", list.Skip(1)), num, 0.28f), x + 16f, y + 31f, 0.28f, Theme.Text);
			}
		}
		bool result = Ui.Slider(id, x + w * 0.6f, y + 11f, w * 0.4f - 96f, 22f, ref v, min, max, Theme.Accent);
		Gfx.TextMid(string.Format("{0}{1}", v, (unit.Length > 0) ? (" " + unit) : ""), x + w - 16f, y + 22f, 0.32f, Theme.Text, Align.Right);
		return result;
	}

	private void DrawInventory(float slide)
	{
		float num = (Gfx.VW - 1280f) / 2f;
		float num2 = 110f + slide;
		Panel(num, num2, 1280f, 860f);
		if (BackButton(num + 36f, num2 + 30f))
		{
			return;
		}
		Inventory inv = items.Inv;
		string subtitle = string.Format("{0}: {1}    {2}: ${3:N0}    {4}: {5}", Loc.T("inv.items"), inv.TotalItems, Loc.T("inv.value"), inv.TotalValue, Loc.T("gr.cans"), gw.Graffiti.Cans);
		Header(num + 36f + 60f, num2 + 30f, 1148f, Loc.T("inv.title"), subtitle, gw.S.InventoryKey + " / ПКМ  " + Loc.T("inv.close"));
		string[] array = new string[4]
		{
			Loc.T("inv.all"),
			ItemCatalog.CategoryName(ItemCategory.Everyday),
			ItemCatalog.CategoryName(ItemCategory.Gang),
			ItemCatalog.CategoryName(ItemCategory.Rp)
		};
		float num3 = num2 + 132f;
		float num4 = 180f;
		for (int i = 0; i < array.Length; i++)
		{
			if (Ui.Button("inv.tab." + i, num + 36f + (float)i * (num4 + 8f), num3, num4, 38f, array[i], (invTab == i) ? BtnStyle.Primary : BtnStyle.Ghost, enabled: true, 0.32f))
			{
				invTab = i;
				invScroll = 0;
			}
		}
		float num5 = Gfx.TextWidth(Loc.T("inv.title"), 0.82f, 4);
		float num6 = num + 36f + 60f + 22f + num5 + 30f;
		float num7 = num2 + 30f + 8f;
		bool flag = invTab != 4 && Math.Sin(Ui.Time * 4f) > 0.0;
		if (flag)
		{
			Gfx.Frame(num6 - 3f, num7 - 3f, 206f, 50f, 2f, new Col(80, 200, 100, 220));
		}
		if (Ui.Button("inv.tab.traders", num6, num7, 200f, 44f, ((invTab == 4) ? "" : "$  ") + Loc.T("trade.tab"), (invTab == 4 || flag) ? BtnStyle.Primary : BtnStyle.Normal, enabled: true, 0.32f))
		{
			invTab = ((invTab != 4) ? 4 : 0);
			invScroll = 0;
		}
		if (invTab == 4)
		{
			List<(string, float, float, float, float)> icons = new List<(string, float, float, float, float)>();
			TraderCards(num + 36f, num3 + 54f, 1208f, num2 + 860f - 36f - (num3 + 54f), icons);
			return;
		}
		List<(ItemDef, int)> stacks = (from s in inv.Stacks()
			where invTab == 0 || s.def.Category == (ItemCategory)(invTab - 1)
			orderby (!Drops.CombatIds.Contains(s.def.Id)) ? 1 : 0
			select s).ToList();
		float x = num + 36f;
		float num8 = num3 + 54f;
		float w = 804f;
		float num9 = num2 + 860f - 36f - num8;
		List<(string, float, float, float, float)> list = new List<(string, float, float, float, float)>();
		Grid(stacks, x, num8, w, num9, list);
		ItemDetails(stacks, num + 1280f - 36f - 380f, num8 - 54f, 380f, num9 + 54f, list);
		foreach (var item in list)
		{
			Icons.Draw(item.Item1, item.Item2, item.Item3, item.Item4, item.Item5);
		}
	}

	private void Grid(List<(ItemDef def, int count)> stacks, float x, float y, float w, float h, List<(string, float, float, float, float)> icons)
	{
		if (stacks.Count == 0)
		{
			Gfx.Paragraph(Loc.T("inv.empty"), x + 10f, y + 20f, w - 20f, 0.32f, Theme.Muted);
			return;
		}
		int cols = Math.Max(1, (int)((w + 10f) / 120f));
		int num = Math.Max(1, (int)((h + 10f) / 120f));
		int count = (stacks.Count + cols - 1) / cols;
		Ui.Scroll(ref invScroll, count, num, (int r) => "inv.slot." + stacks[r * cols].def.Id, x, y, w, h);
		float num2 = 0.5f + 0.5f * (float)Math.Sin(Ui.Time * 4f);
		for (int i = 0; i < stacks.Count; i++)
		{
			(ItemDef def, int count) tuple = stacks[i];
			ItemDef item = tuple.def;
			int item2 = tuple.count;
			string text = "inv.slot." + item.Id;
			int num3 = i / cols;
			int num4 = i % cols;
			if (num3 < invScroll || num3 >= invScroll + num)
			{
				Ui.Ghost(text);
				continue;
			}
			float num5 = x + (float)num4 * 120f;
			float num6 = y + (float)(num3 - invScroll) * 120f;
			bool flag = Ui.Reg(text, num5, num6, 110f, 110f);
			bool flag2 = invSelected == item.Id;
			float num7 = Ui.Anim(text, (Ui.Focused(text) || flag || flag2) ? 1f : 0f);
			Col col = ItemCatalog.Color(item.Rarity);
			if (item.Rarity == Rarity.Legendary)
			{
				Gfx.Frame(num5 - 4f, num6 - 4f, 118f, 118f, 3f, col.WithAlpha((int)(90f + 120f * num2)));
			}
			Gfx.Rect(num5, num6, 110f, 110f, Col.Lerp(new Col(20, 23, 30), Col.Lerp(new Col(20, 23, 30), col, 0.28f), 0.6f + 0.4f * num7));
			Gfx.Rect(num5, num6 + 110f - 5f, 110f, 5f, col);
			Gfx.Frame(num5, num6, 110f, 110f, flag2 ? 2f : 1f, flag2 ? Theme.Text : Col.Lerp(col.WithAlpha(90), col, num7));
			if (item2 > 1)
			{
				Gfx.Text("x" + item2, num5 + 110f - 8f, num6 + 110f - 30f, 0.28f, Theme.Text, Align.Right);
			}
			icons.Add((item.Id, num5 + 19f, num6 + 12f, 72f, 1f));
			if (Drops.CombatIds.Contains(item.Id))
			{
				float w2 = Gfx.TextWidth(Loc.T("inv.combat"), 0.28f) + 10f;
				Gfx.Rect(num5 + 4f, num6 + 4f, w2, 20f, Theme.Accent);
				Gfx.Text(Loc.T("inv.combat"), num5 + 9f, num6 + 4f, 0.28f, Theme.Text);
			}
			if (Ui.Activated(text, flag))
			{
				invSelected = item.Id;
				Gfx.Sound("NAV_UP_DOWN");
			}
		}
	}

	private void ItemDetails(List<(ItemDef def, int count)> stacks, float x, float y, float w, float h, List<(string, float, float, float, float)> icons)
	{
		Gfx.Rect(x, y, w, h, Theme.Surface);
		ItemDef itemDef = ItemCatalog.Get(invSelected);
		int num = ((itemDef != null) ? items.Inv.Count(itemDef.Id) : 0);
		if (itemDef == null || num == 0)
		{
			Gfx.Paragraph(Loc.T("inv.pick"), x + 20f, y + 24f, w - 40f, 0.32f, Theme.Muted);
			return;
		}
		Col col = ItemCatalog.Color(itemDef.Rarity);
		Gfx.Rect(x, y, w, 4f, col);
		Gfx.Rect(x + (w - 150f) / 2f, y + 26f, 150f, 150f, Col.Lerp(new Col(20, 23, 30), col, 0.22f));
		Gfx.Frame(x + (w - 150f) / 2f, y + 26f, 150f, 150f, 2f, col);
		icons.Add((itemDef.Id, x + (w - 128f) / 2f, y + 37f, 128f, 1f));
		float num2 = y + 196f;
		num2 += Gfx.Paragraph(itemDef.Name, x + 20f, num2, w - 40f, 0.62f, col, 4) + 6f;
		Gfx.TextFit(ItemCatalog.RarityName(itemDef.Rarity) + "  /  " + ItemCatalog.CategoryName(itemDef.Category), x + 20f, num2, w - 40f, 0.28f, Theme.Muted);
		num2 += 34f;
		Gfx.Text(string.Format("{0}: {1}", Loc.T("inv.count"), num), x + 20f, num2, 0.32f, Theme.Text);
		Gfx.Text($"${itemDef.Price:N0}", x + w - 20f, num2, 0.32f, new Col(110, 210, 120), Align.Right);
		num2 += 36f;
		num2 += Gfx.Paragraph(Loc.T("inv.desc." + itemDef.Category.ToString().ToLowerInvariant()), x + 20f, num2, w - 40f, 0.28f, Theme.Muted) + 8f;
		if (itemDef.Usable)
		{
			RpAction rpAction = RpActions.Get(itemDef.UseKey);
			string text = (rpAction.Consumable ? Loc.T("inv.consumable") : Loc.T("inv.reusable"));
			num2 += Gfx.Paragraph(Loc.T(rpAction.LabelKey) + "  /  " + text, x + 20f, num2, w - 40f, 0.28f, Theme.Accent) + 6f;
			if (rpAction.Combat)
			{
				Gfx.Paragraph(Loc.T("use.fx." + itemDef.UseKey) + ". " + Loc.T("inv.combat.note"), x + 20f, num2, w - 40f, 0.28f, new Col(120, 200, 255));
			}
		}
		float num3 = y + h - 156f - 14f;
		if (Ui.Button("inv.use", x + 20f, num3, w - 40f, 44f, itemDef.Usable ? Loc.T(RpActions.Get(itemDef.UseKey).LabelKey) : Loc.T("inv.notusable"), BtnStyle.Primary, itemDef.Usable && !items.Rp.Busy, 0.32f))
		{
			string text2 = items.Rp.Start(itemDef, items.Inv);
			if (text2 != null)
			{
				Toast.Show(itemDef.Name, text2, col);
			}
			else
			{
				Close();
			}
		}
		if (Ui.Button("inv.drop", x + 20f, num3 + 52f, w - 40f, 44f, Loc.T("inv.drop"), BtnStyle.Normal, enabled: true, 0.32f))
		{
			Ped character = Game.Player.Character;
			if (items.Inv.Remove(itemDef.Id) && character != null && character.Exists())
			{
				items.Drops.SpawnDrop(itemDef, character.Position + character.ForwardVector * 2.5f);
			}
		}
		Ui.Button("inv.sell", x + 20f, num3 + 104f, w - 40f, 44f, Loc.T("inv.sell"), BtnStyle.Normal, enabled: false, 0.32f);
	}

	public void OpenMarket()
	{
		wantOpen = true;
		page = Page.Market;
		marketScroll = (marketSellScroll = 0);
		Ui.ResetFocus();
		Gfx.Sound("SELECT");
	}

	private void DrawMarket(float slide)
	{
		GangAi.MarketStall market = gw.Ai.Market;
		if (market == null || !gw.Ai.MarketStillOpen(Game.Player.Character))
		{
			Close();
			return;
		}
		float num = (Gfx.VW - 1320f) / 2f;
		float num2 = 130f + slide;
		Panel(num, num2, 1320f, 820f);
		List<(string, float, float, float, float)> list = new List<(string, float, float, float, float)>();
		Gang gang = gw.S.Find(market.GangId);
		Gfx.TextFit(Loc.T("mk.title"), num + 34f, num2 + 22f, 900f, 0.72f, Theme.Text, Align.Left, 4);
		Gfx.TextFit(gang?.Name ?? "", num + 34f, num2 + 76f, 700f, 0.32f, (gang != null) ? Col.Rgb(gang.Color) : Theme.Muted);
		Gfx.Text(Loc.T("mk.note"), num + 34f, num2 + 104f, 0.28f, Theme.Dim);
		Gfx.Text($"${Wallet.Money:N0}", num + 1320f - 34f, num2 + 30f, 0.6f, new Col(110, 210, 120), Align.Right, 4);
		Gfx.Text("ПКМ  " + Loc.T("inv.close"), num + 1320f - 34f, num2 + 84f, 0.28f, Theme.Dim, Align.Right);
		float num3 = num2 + 150f;
		float num4 = 614f;
		float num5 = num2 + 820f - 34f - num3 - 34f;
		Label(Loc.T("mk.buy"), num + 34f, num3);
		float num6 = num3 + 34f;
		int money = Wallet.Money;
		List<GangAi.MarketOffer> goods = market.Goods;
		int num7 = Math.Max(1, (int)(num5 / 52f));
		Ui.Scroll(ref marketScroll, goods.Count, num7, (int i) => "mkb." + i, num + 34f, num6, num4, (float)num7 * 52f);
		for (int j = 0; j < goods.Count; j++)
		{
			string id = "mkb." + j;
			if (j < marketScroll || j >= marketScroll + num7)
			{
				Ui.Ghost(id);
				continue;
			}
			GangAi.MarketOffer marketOffer = goods[j];
			float num8 = num6 + (float)(j - marketScroll) * 52f;
			ItemDef itemDef = (marketOffer.IsWeapon ? null : ItemCatalog.Get(marketOffer.ItemId));
			string text = (marketOffer.IsWeapon ? Traders.WeaponName(marketOffer.Weapon) : (itemDef?.Name ?? marketOffer.ItemId));
			Gfx.Rect(num + 34f, num8, num4, 48f, Theme.Surface);
			Gfx.Rect(num + 34f, num8, 4f, 48f, marketOffer.IsWeapon ? Theme.Accent : ItemCatalog.Color(itemDef?.Rarity ?? Rarity.Common));
			float x = num + 34f + 16f;
			if (itemDef != null)
			{
				list.Add((itemDef.Id, num + 34f + 10f, num8 + 4f, 40f, 1f));
				x = num + 34f + 60f;
			}
			Gfx.TextMid(Gfx.Fit(text, num4 - 400f, 0.32f), x, num8 + 24f, 0.32f, Theme.Text);
			Gfx.TextMid((marketOffer.Left > 0) ? string.Format("{0} {1}", Loc.T("mk.left"), marketOffer.Left) : Loc.T("mk.soldout"), num + 34f + num4 - 270f, num8 + 24f, 0.28f, Theme.Muted, Align.Right);
			bool flag = money >= marketOffer.Price && marketOffer.Left > 0;
			Gfx.TextMid($"${marketOffer.Price:N0}", num + 34f + num4 - 160f, num8 + 24f, 0.32f, flag ? new Col(110, 210, 120) : Theme.Accent, Align.Right);
			if (Ui.Button(id, num + 34f + num4 - 146f, num8 + 6f, 136f, 36f, Loc.T("trade.buy"), BtnStyle.Primary, flag, 0.28f))
			{
				Wallet.Money -= marketOffer.Price;
				marketOffer.Left--;
				if (marketOffer.IsWeapon)
				{
					Ped character = Game.Player.Character;
					bool flag2 = Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, character, marketOffer.Weapon, false);
					character.Weapons.Give(marketOffer.Weapon, flag2 ? 60 : 120, equipNow: true, isAmmoLoaded: true);
				}
				else
				{
					items.Inv.Add(marketOffer.ItemId);
				}
				Stats.Add("market.buy", 1L);
				Gfx.Sound("PURCHASE", "HUD_LIQUOR_STORE_SOUNDSET");
				Toast.Show(Loc.T("trade.bought"), text, new Col(80, 200, 100));
			}
		}
		float num9 = num + 34f + num4 + 24f;
		Label(Loc.T("mk.sell"), num9, num3);
		List<(ItemDef def, int count)> stacks = items.Inv.Stacks();
		if (stacks.Count == 0)
		{
			Gfx.Paragraph(Loc.T("trade.nothing"), num9, num6 + 6f, num4, 0.32f, Theme.Muted);
		}
		Ui.Scroll(ref marketSellScroll, stacks.Count, num7, (int i) => "mks." + stacks[i].def.Id, num9, num6, num4, (float)num7 * 52f);
		for (int k = 0; k < stacks.Count; k++)
		{
			(ItemDef def, int count) tuple = stacks[k];
			ItemDef item = tuple.def;
			int item2 = tuple.count;
			string id2 = "mks." + item.Id;
			if (k < marketSellScroll || k >= marketSellScroll + num7)
			{
				Ui.Ghost(id2);
				continue;
			}
			float num10 = num6 + (float)(k - marketSellScroll) * 52f;
			int num11 = Math.Max(1, item.Price * gw.S.MarketSellPct / 100);
			Gfx.Rect(num9, num10, num4, 48f, Theme.Surface);
			Gfx.Rect(num9, num10, 4f, 48f, ItemCatalog.Color(item.Rarity));
			list.Add((item.Id, num9 + 10f, num10 + 4f, 40f, 1f));
			Gfx.TextMid(Gfx.Fit(item.Name, num4 - 400f, 0.32f), num9 + 60f, num10 + 24f, 0.32f, ItemCatalog.Color(item.Rarity));
			Gfx.TextMid($"x{item2}", num9 + num4 - 270f, num10 + 24f, 0.28f, Theme.Muted, Align.Right);
			Gfx.TextMid($"${num11:N0}", num9 + num4 - 160f, num10 + 24f, 0.32f, new Col(110, 210, 120), Align.Right);
			if (Ui.Button(id2, num9 + num4 - 146f, num10 + 6f, 136f, 36f, Loc.T("trade.sell1"), BtnStyle.Normal, enabled: true, 0.28f) && items.Inv.Remove(item.Id))
			{
				Wallet.Money += num11;
				Stats.Add("market.sell", 1L);
				Gfx.Sound("PURCHASE", "HUD_LIQUOR_STORE_SOUNDSET");
				Toast.Show(Loc.T("mk.sold"), $"{item.Name}  +${num11:N0}", new Col(80, 200, 100));
			}
		}
		foreach (var item3 in list)
		{
			Icons.Draw(item3.Item1, item3.Item2, item3.Item3, item3.Item4, item3.Item5);
		}
	}

	private void DrawModSettings(float slide)
	{
		float num = (Gfx.VW - 1180f) / 2f;
		float num2 = 40f + slide;
		Panel(num, num2, 1180f, 1000f);
		if (BackButton(num + 40f, num2 + 34f))
		{
			return;
		}
		Header(num + 40f + 60f, num2 + 34f, 1040f, Loc.T("mset.title"), Loc.T("mset.desc"), Loc.T("hint.back"));
		Settings s = gw.S;
		float num3 = 530f;
		float num4 = num + 40f;
		float x = num + 40f + num3 + 40f;
		float num5 = num2 + 148f;
		Label(Loc.T("set.general"), num4, num5);
		float num6 = num5 + 28f;
		Row(num4, num6, num3, Loc.T("set.lang"));
		int num7 = Ui.Selector("set.langpick", num4 + num3 - 276f, num6 + 8f, 260f, 40f, Loc.T("set.lang." + (s.Language ?? "auto")));
		if (num7 != 0)
		{
			string[] array = new string[3] { "auto", "ru", "en" };
			int num8 = Math.Max(0, Array.IndexOf(array, s.Language ?? "auto"));
			s.Language = array[(num8 + num7 + array.Length) % array.Length];
			Loc.Choice = s.Language;
			Loc.Refresh();
			gw.SaveSettings();
		}
		num6 += 54f;
		Row(num4, num6, num3, Loc.T("set.menukey"));
		int num9 = Ui.Selector("set.menukeypick", num4 + num3 - 216f, num6 + 8f, 200f, 40f, s.MenuKey);
		if (num9 != 0)
		{
			int result = 1;
			if (s.MenuKey != null && s.MenuKey.Length > 1 && s.MenuKey[0] == 'F')
			{
				int.TryParse(s.MenuKey.Substring(1), out result);
			}
			s.MenuKey = "F" + ((Math.Max(1, Math.Min(12, result)) - 1 + num9 + 12) % 12 + 1);
			gw.SaveSettings();
		}
		num6 += 54f;
		bool value = s.LoseWeaponsOnDeath;
		Row(num4, num6, num3, Loc.T("set.loseweapons"));
		if (Ui.Toggle("set.loseweapons", num4 + num3 - 76f, num6 + 13f, 60f, 30f, ref value))
		{
			s.LoseWeaponsOnDeath = value;
			gw.SaveSettings();
		}
		num6 += 54f;
		bool value2 = !s.ResumeOff;
		Row(num4, num6, num3, Loc.T("set.resume"));
		if (Ui.Hover(num4, num6, num3 - 90f, 52f))
		{
			Ui.Tooltip = Loc.T("set.resume.d");
		}
		if (Ui.Toggle("set.resume", num4 + num3 - 76f, num6 + 13f, 60f, 30f, ref value2))
		{
			s.ResumeOff = !value2;
			gw.SaveSettings();
		}
		num6 += 54f;
		Row(num4, num6, num3, Loc.T("set.tutorial"));
		Gfx.TextMid(s.MenuKey + " / " + s.InventoryKey, num4 + num3 - 96f, num6 + 28f, 0.28f, Theme.Dim, Align.Right);
		bool value3 = s.TutorialEnabled;
		if (Ui.Toggle("set.tutorial", num4 + num3 - 76f, num6 + 13f, 60f, 30f, ref value3))
		{
			s.TutorialEnabled = value3;
			if (value3)
			{
				s.TutorialStep = 0;
			}
			gw.SaveSettings();
		}
		num6 += 54f;
		bool value4 = s.HideHud;
		Row(num4, num6, num3, Loc.T("set.hidehud"));
		if (Ui.Hover(num4, num6, num3 - 90f, 52f))
		{
			Ui.Tooltip = Loc.T("set.hidehud.d");
		}
		if (Ui.Toggle("set.hidehud", num4 + num3 - 76f, num6 + 13f, 60f, 30f, ref value4))
		{
			s.HideHud = value4;
			gw.SaveSettings();
		}
		num6 += 54f;
		bool value5 = s.DebugMode;
		Row(num4, num6, num3, Loc.T("set.debug"));
		if (Ui.Toggle("set.debugmode", num4 + num3 - 76f, num6 + 13f, 60f, 30f, ref value5))
		{
			s.DebugMode = value5;
			gw.SaveSettings();
		}
		num6 += 66f;
		if (!s.DebugMode)
		{
			Gfx.Paragraph(Loc.T("set.debughint"), num4, num6, num3, 0.28f, Theme.Dim);
		}
		else
		{
			DebugTests(num4, num6, num3);
		}
		Label(Loc.T("set.balance"), x, num5);
		BalanceList(ModBalanceRows(), ref modBalanceScroll, x, num5 + 28f, num3, num2 + 1000f - 40f - (num5 + 28f));
	}

	private Func<string, bool, bool> TestGrid(float lx, float ry, float colW)
	{
		Label(Loc.T("set.tests"), lx, ry);
		ry += 26f;
		float tw = (colW - 24f) / 4f;
		int i = 0;
		return delegate(string key, bool enabled)
		{
			float x = lx + (float)(i % 4) * (tw + 8f);
			float y = ry + (float)(i / 4) * 46f;
			i++;
			return Ui.Button("set." + key, x, y, tw, 40f, Loc.T("set." + key), BtnStyle.Danger, enabled, 0.28f);
		};
	}

	private void DebugTests(float lx, float ry, float colW)
	{
		Func<string, bool, bool> func = TestGrid(lx, ry, colW);
		if (func("testtraders", arg2: true))
		{
			items.Traders.MaxRelations();
			Toast.Show(Loc.T("set.testtraders"), "100%", Theme.Accent);
		}
		if (func("testloot", arg2: true))
		{
			TestLoot();
		}
		if (func("testjobs", arg2: true))
		{
			Jobs?.UnlockAllBonuses();
			Toast.Show(Loc.T("set.testjobs"), "OK", Theme.Accent);
		}
	}

	private void GangDebugTests(float lx, float ry, float colW)
	{
		Func<string, bool, bool> test = TestGrid(lx, ry, colW);
		if (Test("testwar"))
		{
			TestWar();
		}
		if (Test("testhit"))
		{
			if (!gw.Enabled)
			{
				Toast.Show(Loc.T("set.testhit"), Loc.T("gw.offhint"), Theme.Accent);
			}
			else if (gw.Hitmen.Active || !gw.Hitmen.Start())
			{
				Toast.Show(Loc.T("set.testhit"), Loc.T("set.testfail"), Theme.Accent);
			}
			else
			{
				Close();
			}
		}
		if (Test("testevent"))
		{
			if (!gw.Enabled)
			{
				Toast.Show(Loc.T("set.testevent"), Loc.T("gw.offhint"), Theme.Accent);
			}
			else if (!gw.Politics.FireEvent("*"))
			{
				Toast.Show(Loc.T("set.testevent"), Loc.T("set.testfail"), Theme.Accent);
			}
		}
		if (Test("testauth"))
		{
			gw.Politics.D.Authority = Math.Min(100f, gw.Politics.D.Authority + 25f);
			gw.Politics.AddAuthority(0f);
			gw.Politics.Save();
			Toast.Show(Loc.T("set.testauth"), string.Format("{0}: {1:0}", Loc.T("pol.authority"), gw.Politics.Authority), Theme.Accent);
		}
		if (Test("testfinale"))
		{
			TestFinale();
		}
		if (Test("testfeds", gw.Feds.Active))
		{
			if (gw.Feds.StartAttack())
			{
				Close();
			}
			else
			{
				Toast.Show(Loc.T("set.testfeds"), Loc.T("set.testfail"), Theme.Accent);
			}
		}
		if (Test("testcans"))
		{
			gw.Graffiti.AddCans(10);
		}
		if (Test("testraid"))
		{
			Ped character = Game.Player.Character;
			if (gw.Ai.Active == null)
			{
				Toast.Show(Loc.T("set.testraid"), Loc.T("set.testnodistrict"), Theme.Accent);
			}
			else if (!gw.Ai.StartRaid(gw.Ai.Active, character, debug: true))
			{
				Toast.Show(Loc.T("set.testraid"), Loc.T("set.testfail"), Theme.Accent);
			}
			else
			{
				Close();
			}
		}
		if (Test("testmarket"))
		{
			string text = gw.Ai.ForceHangout("market");
			if (text != null)
			{
				Toast.Show(Loc.T("set.testmarket"), text, Theme.Accent);
			}
			else
			{
				Close();
			}
		}
		if (Test("testkeeper"))
		{
			OpenStash(anywhere: true);
		}
		if (Test("testcontra"))
		{
			Random rnd = new Random();
			int num = 0;
			for (int i = 0; i < 2000; i++)
			{
				if (num >= 150)
				{
					break;
				}
				ItemDef itemDef = ItemCatalog.Roll(ItemCategory.Gang, rnd);
				if (Shipments.IsContraband(itemDef))
				{
					items.Inv.Add(itemDef.Id);
					num++;
				}
			}
			Toast.Show(Loc.T("set.testcontra"), $"+{num}", Theme.Accent);
		}
		if (Test("testship"))
		{
			if (Ships == null || Ships.RivalActive || !Ships.StartRival(near: true))
			{
				Toast.Show(Loc.T("set.testship"), Loc.T("set.testfail"), Theme.Accent);
			}
			else
			{
				Close();
			}
		}
		if (Test("testcombat"))
		{
			foreach (string combatId in Drops.CombatIds)
			{
				items.Inv.Add(combatId, 5);
			}
			Toast.Show(Loc.T("set.testcombat"), "OK", Theme.Accent);
		}
		if (Test("testally"))
		{
			string mine = gw.S.MyGangId;
			List<Gang> list = gw.S.Gangs.Where((Gang g) => g.Id != mine && !g.Eliminated && gw.Map.DistrictsOf(g.Id, gw.S).Count > 0 && gw.Politics.PactOf(mine, g.Id, "alliance") == null).ToList();
			if (string.IsNullOrEmpty(mine) || list.Count == 0)
			{
				Toast.Show(Loc.T("set.testally"), Loc.T("set.testfail"), Theme.Accent);
			}
			else
			{
				Gang gang = list[new Random().Next(list.Count)];
				gw.Politics.AddOpinion(gang.Id, mine, "op.debug", 100f, 0f);
				gw.Politics.AddOpinion(mine, gang.Id, "op.debug", 100f, 0f);
				gw.Politics.AddPact("alliance", mine, gang.Id, 0f);
				gw.Politics.Save();
				Toast.Show(Loc.T("set.testally"), gang.Name, Col.Rgb(gang.Color));
			}
		}
		if (Test("testshare"))
		{
			string mine2 = gw.S.MyGangId;
			Territory map = gw.Map;
			if (string.IsNullOrEmpty(mine2) || !map.Loaded)
			{
				Toast.Show(Loc.T("set.testshare"), Loc.T("set.testfail"), Theme.Accent);
			}
			else
			{
				List<int> list2 = map.DistrictIds.Where((int d) => map.DistrictActive(d, gw.S)).ToList();
				int need = (int)Math.Ceiling((double)list2.Count * 0.4) - map.DistrictsOf(mine2, gw.S).Count;
				int taken = 0;
				List<int> order = (from d in list2
					where map.DistrictOwner(d) != mine2 && gw.Wars.WarIn(d) == null
					orderby (!(map.DistrictOwner(d) == "")) ? 1 : 0
					select d).ThenBy(map.Resources).ToList();
				gw.Politics.Quietly(delegate
				{
					foreach (int item in order)
					{
						if (taken >= need)
						{
							break;
						}
						map.SetDistrictOwner(item, mine2);
						map.AdjustResources(item, 50 - map.Resources(item), save: false);
						taken++;
					}
				});
				map.Save();
				gw.OnTerritoryChanged();
				Toast.Show(Loc.T("set.testshare"), $"+{taken}", Theme.Accent, $"{map.DistrictsOf(mine2, gw.S).Count} / {list2.Count}");
			}
		}
		if (Test("testcoal"))
		{
			string coalitionTarget = gw.Politics.CoalitionTarget;
			Toast.Show(Loc.T("pol.coalition"), (coalitionTarget == null) ? Loc.T("pol.coalition.none") : (gw.S.Find(coalitionTarget)?.Name ?? coalitionTarget), Theme.Accent, $"{gw.Politics.CoalitionShare}% / {gw.S.CoalitionPct}%");
		}
		if (Test("resetcd"))
		{
			gw.S.ActionLastRun.Clear();
			gw.Politics.D.PowerLast.Clear();
			gw.SaveSettings();
			gw.Politics.Save();
			Toast.Show(Loc.T("set.resetcd"), Loc.T("set.resetcd.done"), Theme.Accent);
		}
		bool Test(string key, bool enabled = true)
		{
			return test(key, enabled);
		}
	}

	private List<BalanceRow> ModBalanceRows()
	{
		Settings s = gw.S;
		string unit = Loc.T("set.min");
		return new List<BalanceRow>
		{
			Sec("set.sec.traders"),
			Num("set.trrate", 10, 300, "%", () => s.TraderRepRate, delegate(int v)
			{
				s.TraderRepRate = v;
			}),
			Num("set.trcap", 1, 20, "%", () => s.TraderRepPerDealCap, delegate(int v)
			{
				s.TraderRepPerDealCap = v;
			}),
			Num("set.trhaggle", 0, 50, "%", () => s.TraderHaggleMax, delegate(int v)
			{
				s.TraderHaggleMax = v;
			}),
			Num("set.trhosp", 1, 180, unit, () => (int)s.TraderHospitalMinutes, delegate(int v)
			{
				s.TraderHospitalMinutes = v;
			}),
			Num("set.trweap", 0, 100, "%", () => s.TraderWeaponRep, delegate(int v)
			{
				s.TraderWeaponRep = v;
			}),
			Num("set.trveh", 0, 100, "%", () => s.TraderVehicleRep, delegate(int v)
			{
				s.TraderVehicleRep = v;
			})
		};
	}

	private void DrawPlanning(float slide)
	{
		paintMode = false;
		float num = Math.Min(Gfx.VW - 80f, 1720f);
		float num2 = 960f;
		float num3 = 32f;
		float num4 = (Gfx.VW - num) / 2f;
		float num5 = (1080f - num2) / 2f + slide;
		Panel(num4, num5, num, num2);
		if (BackButton(num4 + num3, num5 + 28f))
		{
			return;
		}
		Header(num4 + num3 + 60f, num5 + 28f, num - 2f * num3 - 60f, Loc.T("hub.planning"), Loc.T("plan.subtitle"), Loc.T("hint.back"));
		if (!gw.Map.Loaded)
		{
			Gfx.Text(Loc.T("gw.offhint"), num4 + num / 2f, num5 + num2 / 2f, 0.4f, Theme.Muted, Align.Center);
			return;
		}
		float mx = num4 + num3;
		float num6 = num5 + 130f;
		float mw = num - 2f * num3 - 380f - 24f;
		float num7 = num2 - 130f - num3;
		RebuildMapCache();
		if (mapOwner != 1)
		{
			mapOwner = 1;
			mapFitted = false;
		}
		if (!mapFitted)
		{
			FitMap(mw, num7, all: true);
		}
		MapInput(mx, num6, mw, num7);
		DrawMap(mx, num6, mw, num7);
		MapControls(mx, num6, mw, num7);
		DistrictPanel(num4 + num - num3 - 380f, num6, 380f, num7);
	}

	private void RebuildMapCache()
	{
		Territory map = gw.Map;
		if (cacheRevision == map.Revision && cacheWorld == gw.S.WorldTerritories)
		{
			return;
		}
		cacheRevision = map.Revision;
		cacheWorld = gw.S.WorldTerritories;
		landRects.Clear();
		List<Zone> source = map.AllZones.Where((Zone z) => Territory.Active(z, gw.S)).ToList();
		foreach (IGrouping<string, Zone> item3 in from z in source
			group z by z.Gang)
		{
			Gang gang = gw.S.Find(item3.Key);
			Col item = ((gang == null) ? Land : Col.Lerp(Land, Col.Rgb(gang.Color), 0.72f));
			foreach (var item4 in Territory.MergedRects(item3.ToList(), 4000f))
			{
				landRects.Add((item4.x1, item4.y1, item4.x2, item4.y2, item));
			}
		}
		districtCenters.Clear();
		foreach (int districtId in map.DistrictIds)
		{
			if (map.DistrictActive(districtId, gw.S))
			{
				districtCenters[districtId] = map.DistrictCenter(districtId);
			}
		}
		areaLabels.Clear();
		foreach (IGrouping<string, Zone> item5 in from z in source
			group z by z.Code)
		{
			if (string.IsNullOrEmpty(item5.Key) || item5.Key == "OCEANA")
			{
				continue;
			}
			float num = item5.Sum((Zone z) => z.Area);
			if (!(num < 400000f))
			{
				Vector2 item2 = new Vector2(item5.Sum((Zone z) => z.Center.X * z.Area) / num, item5.Sum((Zone z) => z.Center.Y * z.Area) / num);
				string localizedString = Game.GetLocalizedString(item5.Key);
				areaLabels.Add(((string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? item5.Key : localizedString, item2));
			}
		}
		boundsX1 = source.Min((Zone z) => z.X1);
		boundsX2 = source.Max((Zone z) => z.X2);
		boundsY1 = source.Min((Zone z) => z.Y1);
		boundsY2 = source.Max((Zone z) => z.Y2);
	}

	private void FitMap(float mw, float mh, bool all)
	{
		camX = (boundsX1 + boundsX2) / 2f;
		camY = (boundsY1 + boundsY2) / 2f;
		mapScale = Math.Min(mw / (boundsX2 - boundsX1), mh / (boundsY2 - boundsY1)) * 0.96f;
		mapFitted = true;
	}

	private float MinScale(float mw, float mh)
	{
		return Math.Min(mw / (boundsX2 - boundsX1), mh / (boundsY2 - boundsY1)) * 0.6f;
	}

	private void MapInput(float mx, float my, float mw, float mh)
	{
		Ui.Reg("map.view", mx, my, mw, mh);
		bool active = Pad.Active;
		bool num = Ui.Hover(mx, my, mw, mh) && !Ui.Blocked && !active;
		float num2 = mx + mw / 2f;
		float num3 = my + mh / 2f;
		if (active && !Ui.Blocked && !Ui.Passive)
		{
			PadMap(mw, mh);
		}
		if (num && Ui.Wheel != 0)
		{
			float num4 = camX + (Ui.MX - num2) / mapScale;
			float num5 = camY - (Ui.MY - num3) / mapScale;
			mapScale = Math.Max(MinScale(mw, mh), Math.Min(1.2f, mapScale * (float)Math.Pow(1.25, Ui.Wheel)));
			camX = num4 - (Ui.MX - num2) / mapScale;
			camY = num5 + (Ui.MY - num3) / mapScale;
		}
		if (num && Ui.MouseClicked)
		{
			pressing = true;
			dragging = false;
			pressX = Ui.MX;
			pressY = Ui.MY;
			dragCamX = camX;
			dragCamY = camY;
		}
		if (pressing && Ui.MouseHeld)
		{
			float num6 = Ui.MX - pressX;
			float num7 = Ui.MY - pressY;
			if (!dragging && num6 * num6 + num7 * num7 > 25f)
			{
				dragging = true;
			}
			if (dragging)
			{
				camX = dragCamX - num6 / mapScale;
				camY = dragCamY + num7 / mapScale;
			}
		}
		else if (pressing)
		{
			if (!dragging && paintMode)
			{
				if (hoverDistrict != 0 && gw.Map.DistrictOwner(hoverDistrict) != (paintGang ?? ""))
				{
					gw.AssignDistrict(hoverDistrict, paintGang ?? "");
					Gfx.Sound("SELECT");
				}
			}
			else if (!dragging)
			{
				selectedDistrict = hoverDistrict;
				Gfx.Sound((selectedDistrict != 0) ? "SELECT" : "BACK");
			}
			pressing = (dragging = false);
		}
		hoverDistrict = 0;
		if (num)
		{
			float x = camX + (Ui.MX - num2) / mapScale;
			float y = camY - (Ui.MY - num3) / mapScale;
			Zone zone = gw.Map.ZoneAt(new Vector3(x, y, 0f), gw.S);
			if (zone != null)
			{
				hoverDistrict = zone.District;
			}
		}
		else if (active)
		{
			Zone zone2 = gw.Map.ZoneAt(new Vector3(camX, camY, 0f), gw.S);
			if (zone2 != null)
			{
				hoverDistrict = zone2.District;
			}
			if (Ui.Activated("map.view", hov: false))
			{
				if (paintMode)
				{
					if (hoverDistrict != 0 && gw.Map.DistrictOwner(hoverDistrict) != (paintGang ?? ""))
					{
						gw.AssignDistrict(hoverDistrict, paintGang ?? "");
						Gfx.Sound("SELECT");
					}
				}
				else
				{
					selectedDistrict = hoverDistrict;
					Gfx.Sound((selectedDistrict != 0) ? "SELECT" : "BACK");
				}
			}
		}
		if (selectedDistrict != 0 && !gw.Map.DistrictActive(selectedDistrict, gw.S))
		{
			selectedDistrict = 0;
		}
	}

	private void PadMap(float mw, float mh)
	{
		float num = Math.Min(0.1f, Ui.LastDt);
		float num2 = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 2, 195);
		float num3 = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 2, 196);
		if (Math.Abs(num2) < 0.15f)
		{
			num2 = 0f;
		}
		if (Math.Abs(num3) < 0.15f)
		{
			num3 = 0f;
		}
		camX += num2 * 700f * num / mapScale;
		camY -= num3 * 700f * num / mapScale;
		float num4 = 0f - Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 2, 198);
		if (Math.Abs(num4) < 0.2f)
		{
			num4 = 0f;
		}
		if (Pad.Pressed(208))
		{
			num4 += 1f;
		}
		if (Pad.Pressed(207))
		{
			num4 -= 1f;
		}
		if (num4 != 0f)
		{
			mapScale = Math.Max(MinScale(mw, mh), Math.Min(1.2f, mapScale * (float)Math.Pow(2.2, num4 * num)));
		}
		camX = Math.Max(boundsX1, Math.Min(boundsX2, camX));
		camY = Math.Max(boundsY1, Math.Min(boundsY2, camY));
	}

	internal bool cleanMap;

	private static readonly Col CleanLand = new Col(52, 58, 64);

	private void DrawMap(float mx, float my, float mw, float mh)
	{
		float cx = mx + mw / 2f;
		float cy = my + mh / 2f;
		Gfx.Rect(mx, my, mw, mh, Water);
		foreach (var landRect in landRects)
		{
			ClippedRect(SX(landRect.x1), SY(landRect.y2), SX(landRect.x2), SY(landRect.y1), mx, my, mw, mh, cleanMap ? CleanLand : landRect.color);
		}
		if (cleanMap)
		{
			DrawMapLabelsAndMe(mx, my, mw, mh, cx, cy);
			return;
		}
		foreach (int fedDistrict in gw.S.FedDistricts)
		{
			foreach (Zone item in gw.Map.DistrictZones(fedDistrict))
			{
				ClippedRect(SX(item.X1), SY(item.Y2), SX(item.X2), SY(item.Y1), mx, my, mw, mh, gw.Feds.FlashColour);
			}
		}
		Territory map = gw.Map;
		bool flag = mapScale > 0.3f;
		int num = 0;
		foreach (var item2 in map.DistrictBorders())
		{
			if (!districtCenters.ContainsKey(item2.d1) || !districtCenters.ContainsKey(item2.d2))
			{
				continue;
			}
			bool flag2 = map.DistrictOwner(item2.d1) != map.DistrictOwner(item2.d2);
			bool flag3 = SelEdge(map, item2.d1, item2.d2, selectedDistrict);
			bool flag4 = SelEdge(map, item2.d1, item2.d2, hoverDistrict);

			if (!flag2 && !flag3 && !flag4 && gw.Holdings.InGssi(item2.d1) && gw.Holdings.InGssi(item2.d2))
			{
				continue;
			}
			if (flag2 || flag || flag3 || flag4)
			{
				Col c = (flag3 ? Theme.Text : (flag4 ? new Col(220, 225, 235, 200) : (flag2 ? new Col(8, 10, 14, 230) : new Col(0, 0, 0, 70))));
				float t = (flag3 ? 3f : ((flag2 || flag4) ? 2f : 1f));
				if (Segment(SX(item2.a.X), SY(item2.a.Y), SX(item2.b.X), SY(item2.b.Y), t, c, mx, my, mw, mh) && ++num > 1200)
				{
					break;
				}
			}
		}
		if (mapScale > 0.05f)
		{
			foreach (var areaLabel in areaLabels)
			{
				float num2 = SX(areaLabel.at.X);
				float num3 = SY(areaLabel.at.Y);
				if (!(num2 < mx + 40f) && !(num2 > mx + mw - 40f) && !(num3 < my + 14f) && !(num3 > my + mh - 14f))
				{
					Gfx.Text(areaLabel.name.ToUpperInvariant(), num2, num3 - 18f, 0.28f, new Col(200, 205, 215, 120), Align.Center);
				}
			}
		}
		float num4 = 0.5f + 0.5f * (float)Math.Sin(Ui.Time * 6f);
		Dictionary<int, WarState> dictionary = map.Wars.ToDictionary((WarState w) => w.District);
		var empSum = new Dictionary<string, int>();
		var empAt = new Dictionary<string, Vector2>();
		foreach (KeyValuePair<int, Vector2> dc in districtCenters)
		{
			string o = map.DistrictOwner(dc.Key);
			if (o == "" || dictionary.ContainsKey(dc.Key) || !gw.Holdings.InGssi(dc.Key)) continue;
			empSum[o] = (empSum.TryGetValue(o, out int v0) ? v0 : 0) + map.Fighters(dc.Key);
		}
		foreach (string o in empSum.Keys.ToList())
		{
			var pts = districtCenters.Where(kv => map.DistrictOwner(kv.Key) == o && !dictionary.ContainsKey(kv.Key) && gw.Holdings.InGssi(kv.Key)).Select(kv => kv.Value).ToList();
			Vector2 mean = new Vector2(pts.Average(p => p.X), pts.Average(p => p.Y));
			empAt[o] = pts.OrderBy(p => p.DistanceTo(mean)).First();
		}
		foreach (var e in empAt)
		{
			float ex = SX(e.Value.X), ey = SY(e.Value.Y);
			if (ex < mx + 16f || ex > mx + mw - 16f || ey < my + 12f || ey > my + mh - 12f) continue;
			string es = empSum[e.Key].ToString();
			float ew = Gfx.TextWidth(es, 0.32f) + 14f;
			Gfx.Rect(ex - ew / 2f, ey - 12f, ew, 24f, new Col(10, 12, 16, 210));
			Gfx.TextMid(es, ex, ey, 0.32f, Theme.Text, Align.Center);
		}
		foreach (KeyValuePair<int, Vector2> districtCenter in districtCenters)
		{
			string text = map.DistrictOwner(districtCenter.Key);
			bool flag5 = dictionary.ContainsKey(districtCenter.Key);
			if (text == "" && !flag5)
			{
				continue;
			}
			if (!flag5 && gw.Holdings.InGssi(districtCenter.Key))
			{
				continue;
			}
			float num5 = SX(districtCenter.Value.X);
			float num6 = SY(districtCenter.Value.Y);
			if (!(num5 < mx + 16f) && !(num5 > mx + mw - 16f) && !(num6 < my + 12f) && !(num6 > my + mh - 12f))
			{
				if (flag5)
				{
					Gfx.Rect(num5 - 15f, num6 - 15f, 30f, 30f, Theme.Accent.WithAlpha((int)(120f + 120f * num4)));
					Gfx.TextMid("!", num5, num6, 0.5f, Theme.Text, Align.Center, 4);
					continue;
				}
				string s = map.Fighters(districtCenter.Key).ToString();
				float num7 = Gfx.TextWidth(s, 0.28f) + 10f;
				Gfx.Rect(num5 - num7 / 2f, num6 - 10f, num7, 20f, new Col(10, 12, 16, 190));
				Gfx.TextMid(s, num5, num6, 0.28f, Theme.Text, Align.Center);
			}
		}
		Ped character = Game.Player.Character;
		if (character != null && character.Exists())
		{
			float num8 = SX(character.Position.X);
			float num9 = SY(character.Position.Y);
			if (num8 > mx && num8 < mx + mw && num9 > my && num9 < my + mh)
			{
				float num10 = 10f + 6f * num4;
				Gfx.Frame(num8 - num10, num9 - num10, num10 * 2f, num10 * 2f, 2f, Theme.Text.WithAlpha(150));
				Gfx.Rect(num8 - 6f, num9 - 6f, 12f, 12f, Theme.Accent);
				Gfx.Frame(num8 - 6f, num9 - 6f, 12f, 12f, 2f, Theme.Text);
			}
		}
		if (Pad.Active)
		{
			float num11 = mx + mw / 2f;
			float num12 = my + mh / 2f;
			Col c2 = (Ui.Focused("map.view") ? Theme.Text : Theme.Text.WithAlpha(120));
			Gfx.Rect(num11 - 14f, num12 - 1f, 10f, 2f, c2);
			Gfx.Rect(num11 + 4f, num12 - 1f, 10f, 2f, c2);
			Gfx.Rect(num11 - 1f, num12 - 14f, 2f, 10f, c2);
			Gfx.Rect(num11 - 1f, num12 + 4f, 2f, 10f, c2);
		}
		Gfx.Frame(mx, my, mw, mh, (Ui.Focused("map.view") && Pad.Active) ? 2f : 1f, (Ui.Focused("map.view") && Pad.Active) ? Theme.Accent : Theme.Border);
		float SX(float wx)
		{
			return cx + (wx - camX) * mapScale;
		}
		float SY(float wy)
		{
			return cy - (wy - camY) * mapScale;
		}
	}

	private void DrawMapLabelsAndMe(float mx, float my, float mw, float mh, float cx, float cy)
	{
		Func<float, float> SX = wx => cx + (wx - camX) * mapScale;
		Func<float, float> SY = wy => cy - (wy - camY) * mapScale;
		Ped me = Game.Player.Character;
		if (me != null && me.Exists())
		{
			float x = SX(me.Position.X), y = SY(me.Position.Y);
			if (x > mx && x < mx + mw && y > my && y < my + mh)
			{
				float pulse = 0.5f + 0.5f * (float)Math.Sin(Ui.Time * 6f);
				float r = 10f + 6f * pulse;
				Gfx.Frame(x - r, y - r, r * 2f, r * 2f, 2f, Theme.Text.WithAlpha(150));
				Gfx.Rect(x - 6f, y - 6f, 12f, 12f, Theme.Accent);
				Gfx.Frame(x - 6f, y - 6f, 12f, 12f, 2f, Theme.Text);
			}
		}
		Gfx.Frame(mx, my, mw, mh, 1f, Theme.Border);
	}

	private static void ClippedRect(float x1, float y1, float x2, float y2, float mx, float my, float mw, float mh, Col c)
	{
		float num = Math.Max(x1, mx);
		float num2 = Math.Max(y1, my);
		float num3 = Math.Min(x2, mx + mw);
		float num4 = Math.Min(y2, my + mh);
		if (num3 > num && num4 > num2)
		{
			Gfx.Rect(num, num2, num3 - num, num4 - num2, c);
		}
	}

	private static bool Segment(float x1, float y1, float x2, float y2, float t, Col c, float mx, float my, float mw, float mh)
	{
		if (Math.Abs(x1 - x2) < 0.01f)
		{
			float num = Math.Max(Math.Min(y1, y2), my);
			float num2 = Math.Min(Math.Max(y1, y2), my + mh);
			if (x1 < mx || x1 > mx + mw || num2 <= num)
			{
				return false;
			}
			Gfx.Rect(x1 - t / 2f, num, t, num2 - num, c);
		}
		else
		{
			float num3 = Math.Max(Math.Min(x1, x2), mx);
			float num4 = Math.Min(Math.Max(x1, x2), mx + mw);
			if (y1 < my || y1 > my + mh || num4 <= num3)
			{
				return false;
			}
			Gfx.Rect(num3, y1 - t / 2f, num4 - num3, t, c);
		}
		return true;
	}

	private void MapControls(float mx, float my, float mw, float mh)
	{
		float num = mx + 14f;
		float y = my + mh - 54f;
		if (Ui.Button("map.zin", num, y, 40f, 40f, "+", BtnStyle.Normal, enabled: true, 0.45f))
		{
			mapScale = Math.Min(1.2f, mapScale * 1.4f);
		}
		if (Ui.Button("map.zout", num + 48f, y, 40f, 40f, "-", BtnStyle.Normal, enabled: true, 0.45f))
		{
			mapScale = Math.Max(MinScale(mw, mh), mapScale / 1.4f);
		}
		if (Ui.Button("map.me", num + 96f, y, 130f, 40f, Loc.T("plan.me"), BtnStyle.Normal, enabled: true, 0.32f))
		{
			Ped character = Game.Player.Character;
			if (character != null && character.Exists())
			{
				camX = character.Position.X;
				camY = character.Position.Y;
				mapScale = Math.Max(mapScale, 0.25f);
			}
		}
		if (Ui.Button("map.all", num + 234f, y, 130f, 40f, Loc.T("plan.all"), BtnStyle.Normal, enabled: true, 0.32f))
		{
			FitMap(mw, mh, all: true);
		}
		if (paintMode)
		{
			Gfx.Text(Loc.T(Pad.Active ? "terr.maphint.pad" : "terr.maphint"), mx + mw - 14f, my + mh - 30f, 0.28f, new Col(200, 205, 215, 150), Align.Right);
			return;
		}

		if (cleanMap)
		{
			return;
		}
		int cashBox = gw.S.CashBox;
		if (Ui.Button("map.cash", num + 372f, y, 210f, 40f, string.Format("{0} ${1:N0}", Loc.T("cash.take"), cashBox), BtnStyle.Primary, cashBox > 0, 0.28f))
		{
			int num2 = gw.Economy.CollectCash();
			Toast.Show(Loc.T("cash.title"), $"+${num2:N0}", new Col(110, 210, 120), string.Format("${0:N0} / {1}", gw.Economy.IncomePerHour, Loc.T("cash.hour")));
		}
		Gfx.Text(Loc.T(Pad.Active ? "plan.hint.pad" : "plan.hint"), mx + mw - 14f, my + mh - 30f, 0.28f, new Col(200, 205, 215, 150), Align.Right);
	}

	private void DrawTerritoryEditor(float slide)
	{
		float num = Math.Min(Gfx.VW - 80f, 1720f);
		float num2 = 960f;
		float num3 = 32f;
		float num4 = (Gfx.VW - num) / 2f;
		float num5 = (1080f - num2) / 2f + slide;
		Panel(num4, num5, num, num2);
		if (BackButton(num4 + num3, num5 + 28f))
		{
			return;
		}
		Header(num4 + num3 + 60f, num5 + 28f, num - 2f * num3 - 60f, Loc.T("terr.title"), Loc.T("terr.subtitle"), Loc.T("hint.back"));
		if (!gw.Map.Loaded)
		{
			Gfx.Text(Loc.T("gw.terr.nomap"), num4 + num / 2f, num5 + num2 / 2f, 0.4f, Theme.Muted, Align.Center);
			return;
		}
		paintMode = true;
		float mx = num4 + num3;
		float num6 = num5 + 130f;
		float mw = num - 2f * num3 - 380f - 24f;
		float num7 = num2 - 130f - num3;
		RebuildMapCache();
		if (mapOwner != 1)
		{
			mapOwner = 1;
			mapFitted = false;
		}
		if (!mapFitted)
		{
			FitMap(mw, num7, all: true);
		}
		MapInput(mx, num6, mw, num7);
		DrawMap(mx, num6, mw, num7);
		MapControls(mx, num6, mw, num7);
		BrushPanel(num4 + num - num3 - 380f, num6, 380f, num7);
	}

	private void BrushPanel(float x, float y, float w, float h)
	{
		Gfx.Rect(x, y, w, h, Theme.Surface);
		Territory map = gw.Map;
		float num = y + 18f;
		Gfx.Text(Loc.T("terr.brush").ToUpperInvariant(), x + 20f, num, 0.28f, Theme.Dim);
		num += 30f;
		List<(string id, string name, Col color)> list = gw.S.Gangs.Select((Gang g) => (id: g.Id, name: g.Name, color: Col.Rgb(g.Color))).ToList();
		list.Add(("", Loc.T("gw.terr.neutral"), Theme.Off));
		foreach (var item in list)
		{
			object obj;
			if (!(item.id == ""))
			{
				(obj, _, _) = item;
			}
			else
			{
				obj = "-";
			}
			string text = "terr.brush." + (string)obj;
			bool flag = (paintGang ?? "") == item.id;
			bool flag2 = Ui.Reg(text, x + 12f, num, w - 24f, 38f);
			float t = Ui.Anim(text, flag ? 1f : ((Ui.Focused(text) || flag2) ? 0.5f : 0f));
			Gfx.Rect(x + 12f, num, w - 24f, 38f, Col.Lerp(Theme.Panel.WithAlpha(140), Theme.SurfaceHi, t));
			if (flag)
			{
				Gfx.Frame(x + 12f, num, w - 24f, 38f, 2f, item.color);
			}
			Gfx.Rect(x + 22f, num + 9f, 20f, 20f, item.color);
			int num2 = ((item.id == "") ? map.DistrictIds.Count((int d) => map.DistrictActive(d, gw.S) && map.DistrictOwner(d) == "") : map.DistrictsOf(item.id, gw.S).Count);
			Gfx.TextMid(Gfx.Fit(item.name, w - 140f, 0.32f), x + 52f, num + 19f, 0.32f, flag ? Theme.Text : Theme.Muted);
			Gfx.TextMid(num2.ToString(), x + w - 24f, num + 19f, 0.28f, Theme.Dim, Align.Right);
			if (Ui.Activated(text, flag2))
			{
				(paintGang, _, _) = item;
				Gfx.Sound("SELECT");
			}
			num += 44f;
			if (num > y + h - 150f)
			{
				break;
			}
		}
		if (hoverDistrict != 0)
		{
			float num3 = y + h - 120f;
			Gfx.Rect(x + 12f, num3, w - 24f, 1f, Theme.Border);
			Gang gang = gw.S.Find(map.DistrictOwner(hoverDistrict));
			Gfx.Text(Gfx.Fit(map.AreaName(hoverDistrict), w - 40f, 0.4f, 4), x + 20f, num3 + 14f, 0.4f, Theme.Text, Align.Left, 4);
			Gfx.Text(Gfx.Fit(gang?.Name ?? Loc.T("gw.terr.neutral"), w - 40f, 0.32f), x + 20f, num3 + 60f, 0.32f, (gang != null) ? Col.Rgb(gang.Color) : Theme.Muted);
		}
	}

	private bool SelEdge(Territory map, int d1, int d2, int sel)
	{
		if (sel == 0) return false;
		string o = map.DistrictOwner(sel);
		if (gw.Holdings.InGssi(sel) && !map.Wars.Any((WarState wr) => wr.District == sel))
		{
			return (map.DistrictOwner(d1) == o && gw.Holdings.InGssi(d1)) != (map.DistrictOwner(d2) == o && gw.Holdings.InGssi(d2));
		}
		return d1 == sel || d2 == sel;
	}

	private void DistrictPanel(float x, float y, float w, float h)
	{
		Gfx.Rect(x, y, w, h, Theme.Surface);
		int d = ((selectedDistrict != 0) ? selectedDistrict : hoverDistrict);
		Territory map = gw.Map;
		float num = y + 20f;
		if (d == 0)
		{
			num += Gfx.Paragraph(Loc.T("plan.pick"), x + 20f, num, w - 40f, 0.32f, Theme.Muted) + 20f;
			CashPanel(x, num, w);
			Legend(x, y + h - 300f, w, 300f);
			return;
		}
		string text = map.DistrictOwner(d);
		Gang gang = gw.S.Find(text);
		Col col = ((gang != null) ? Col.Rgb(gang.Color) : Theme.Muted);
		Gfx.Rect(x, y, w, 4f, col);
		bool emp = gw.Holdings.InGssi(d) && !map.Wars.Any((WarState wr) => wr.District == d);
		List<int> eds = emp ? gw.Holdings.GssiDistricts(text).Where((int x0) => !map.Wars.Any((WarState wr) => wr.District == x0)).ToList() : new List<int> { d };
		Gfx.TextFit(emp ? ("ЕДИНАЯ ТЕРРИТОРИЯ  ·  " + eds.Count + " районов") : (Loc.T("plan.district").ToUpperInvariant() + $"  #{d}"), x + 20f, num, w - 40f, 0.28f, Theme.Dim);
		num += 22f;
		num += Gfx.Paragraph(emp ? ("Империя " + (gang?.Name ?? "")) : map.AreaName(d), x + 20f, num, w - 40f, 0.62f, Theme.Text, 4) + 8f;
		Gfx.Rect(x + 20f, num + 4f, 18f, 18f, col);
		Gfx.Text(Gfx.Fit(gang?.Name ?? Loc.T("plan.neutral"), w - 70f, 0.32f), x + 48f, num, 0.32f, (gang != null) ? col : Theme.Text);
		num += 40f;
		if (holdingsView && selectedDistrict == d && text == gw.S.MyGangId && text != "")
		{
			HoldingsPanel(x, num, w, y + h - num, d);
			return;
		}
		if (selectedDistrict != d)
		{
			holdingsView = false;
		}
		int num2 = emp ? (int)Math.Round(eds.Average((int x0) => map.Resources(x0))) : map.Resources(d);
		Label(Loc.T("plan.resources"), x + 20f, num);
		Gfx.Text($"{num2}/100", x + w - 20f, num, 0.28f, Theme.Text, Align.Right);
		num += 24f;
		Gfx.Rect(x + 20f, num, w - 40f, 10f, Theme.Off);
		Gfx.Rect(x + 20f, num, (w - 40f) * (float)num2 / 100f, 10f, (gang != null) ? col : Theme.Dim);
		num += 24f;
		Label(Loc.T("plan.fighters"), x + 20f, num);
		Gfx.Text(emp ? $"{eds.Sum((int x0) => map.Fighters(x0))} / {eds.Sum((int x0) => map.MaxFightersOf(x0))}" : $"{map.Fighters(d)} / {map.MaxFightersOf(d)}", x + w - 20f, num, 0.28f, Theme.Text, Align.Right);
		num += 34f;
		string myGangId = gw.S.MyGangId;
		WarState warState = map.Wars.FirstOrDefault((WarState wr) => wr.District == d);
		Col c = Theme.Text;
		string s;
		if (warState == null)
		{
			s = ((gang == null) ? Loc.T("plan.status.neutral") : ((!(text == myGangId)) ? Loc.T("plan.status.enemy") : Loc.T("plan.status.mine")));
		}
		else
		{
			s = Loc.T("plan.war") + ": " + gw.S.Find(warState.Attacker)?.Name + " > " + gw.S.Find(warState.Defender)?.Name;
			c = Theme.Accent;
		}
		num += Gfx.Paragraph(s, x + 20f, num, w - 40f, 0.32f, c) + 10f;
		float num3 = eds.Sum((int x0) => map.DistrictZones(x0).Sum((Zone z) => z.Area)) / 1000000f;
		Ped character = Game.Player.Character;
		string text2 = ((character != null && character.Exists()) ? string.Format("{0:0.0} {1}", map.DistrictCenter(d).DistanceTo(new Vector2(character.Position.X, character.Position.Y)) / 1000f, Loc.T("plan.km")) : "-");
		Gfx.Text(string.Format("{0}: {1:0.00} {2}    {3}: {4}", Loc.T("plan.size"), num3, Loc.T("plan.km2"), Loc.T("plan.distance"), text2), x + 20f, num, 0.28f, Theme.Muted);
		num += 40f;
		Label(Loc.T("plan.actions"), x + 20f, num);
		num += 28f;
		if (Ui.Button("plan.route", x + 20f, num, w - 40f, 44f, Loc.T("plan.route"), BtnStyle.Primary, selectedDistrict != 0, 0.32f))
		{
			Vector2 vector = map.DistrictCenter(d);
			Function.Call(Hash.SET_NEW_WAYPOINT, vector.X, vector.Y);
		}
		num += 52f;
		if (text == myGangId && gang != null && selectedDistrict != 0 && !emp && gw.Holdings.Merged && warState == null)
		{
			if (Ui.Button("plan.join", x + 20f, num, w - 40f, 44f, "Соединить с единой территорией", BtnStyle.Primary, enabled: true, 0.32f))
			{
				string jerr = gw.Holdings.Join(d);
				Toast.Show("Единая территория", jerr ?? (map.AreaName(d) + " теперь часть вашей территории"), (jerr != null) ? Theme.Accent : new Col(242, 197, 17));
			}
			num += 52f;
		}
		if (text == myGangId && gang != null && selectedDistrict != 0)
		{
			string label = emp ? string.Format("{0}  ({1} шт. на территории)", Loc.T("bld.title"), eds.Sum((int x0) => map.Buildings(x0).Count)) : string.Format("{0}  ({1}/{2})", Loc.T("bld.title"), map.Buildings(d).Count, gw.Holdings.Slots(d));
			if (Ui.Button("plan.holdings", x + 20f, num, w - 40f, 44f, label, BtnStyle.Normal, enabled: true, 0.32f))
			{
				holdingsView = true;
			}
			num += 52f;
			if (emp)
			{

				List<int> low = eds.Where((int x0) => map.Resources(x0) < 100).ToList();
				int addAll = low.Sum((int x0) => Math.Min(5, 100 - map.Resources(x0)));
				string lbl = addAll > 0 ? string.Format("{0} +{1} на всю территорию  (${2:N0})", Loc.T("cash.buy"), addAll, addAll * gw.S.ResourceBuyPrice) : Loc.T("cost.full");
				if (Ui.Button("plan.buyres", x + 20f, num, w - 40f, 44f, lbl, BtnStyle.Normal, addAll > 0, 0.28f))
				{
					int got = 0;
					string err = null;
					foreach (int x0 in low)
					{
						int n = Math.Min(5, 100 - map.Resources(x0));
						err = gw.Economy.BuyResources(x0, n);
						if (err != null) break;
						got += n;
					}
					Toast.Show(Loc.T("cash.buy"), got > 0 ? ("+" + got + " " + Loc.T("eco.res") + (err != null ? " (" + err + ")" : "")) : (err ?? ""), (got > 0) ? new Col(110, 210, 120) : Theme.Accent);
				}
				num += 52f;
				goto afterBuy;
			}
			int num4 = Math.Min(5, 100 - map.Resources(d));
			string label2 = ((num4 > 0) ? string.Format("{0} +{1}  (${2:N0})", Loc.T("cash.buy"), num4, num4 * gw.S.ResourceBuyPrice) : Loc.T("cost.full"));
			if (Ui.Button("plan.buyres", x + 20f, num, w - 40f, 44f, label2, BtnStyle.Normal, num4 > 0, 0.28f))
			{
				string text3 = gw.Economy.BuyResources(d, num4);
				Toast.Show(Loc.T("cash.buy"), text3 ?? string.Format("+{0} {1}", num4, Loc.T("eco.res")), (text3 != null) ? Theme.Accent : new Col(110, 210, 120));
			}
			num += 52f;
			afterBuy:;
		}
		if (((warState != null && (warState.Attacker == myGangId || warState.Defender == myGangId)) || gw.Feds.DefendingDistrict == d) && gw.Possession.Available(gw.CurrentZone) == d)
		{
			if (Ui.Button("plan.possess", x + 20f, num, w - 40f, 44f, Loc.T("pos.hint") + "  (" + Pad.Show(gw.S.PossessKey) + ")", BtnStyle.Danger, enabled: true, 0.32f))
			{
				Close();
				gw.Possession.Start(d);
			}
			num += 52f;
		}
		if (gang != null && text != myGangId && selectedDistrict != 0 && gw.S.Find(myGangId) != null)
		{

			bool allowT = gw.Couriers.TransitOk(text);
			bool ally = gw.Ai.FriendlyToPlayer(text);
			string tl = ally ? "Курьеры: союзник — проход свободный" : (allowT ? "Курьеры: проход разрешён (пошлина 10%)" : "Курьеры: проход запрещён — ваши отжимают груз");
			if (Ui.Button("plan.transit", x + 20f, num, w - 40f, 40f, tl, allowT ? BtnStyle.Normal : BtnStyle.Danger, !ally, 0.28f))
			{
				gw.Couriers.SetTransit(text, !allowT);
				Toast.Show("Политика", gang.Name + (!allowT ? ": проход курьерам разрешён за пошлину 10%" : ": проход курьерам запрещён"), new Col(242, 197, 17));
			}
			num += 48f;

			var so = gw.SpecOps;
			string why = so.CantSend(d);
			string sl = so.Busy ? ("Спецгруппа на задании: " + map.AreaName(so.Target)) : string.Format("Отправить спецгруппу на захват ({0}/{1})", so.Size, GssiSpecOps.MaxSize);
			if (Ui.Button("plan.spec", x + 20f, num, w - 40f, 40f, sl, BtnStyle.Primary, why == null, 0.28f))
			{
				string r = so.Send(d);
				Toast.Show("Спецгруппа", r ?? ("Выехала на захват: " + map.AreaName(d)), r != null ? Theme.Accent : new Col(90, 200, 120));
			}
			if (Ui.Hover(x + 20f, num, w - 40f, 40f) && why != null) Gfx.TextFit(why, x + 20f, num + 42f, w - 40f, 0.28f, Theme.Muted);
			num += 56f;
			if (!so.Busy)
			{
				float hw = (w - 48f) / 2f;
				if (Ui.Button("plan.specbuy", x + 20f, num, hw, 40f, string.Format("Набрать из районов (до {0})", GssiSpecOps.MaxSize), BtnStyle.Normal, so.Size < GssiSpecOps.MaxSize, 0.28f))
				{
					int before = so.Size;
					string r = so.Recruit();
					Toast.Show("Спецгруппа", r ?? string.Format("Из ваших районов взято {0} бойцов — в группе {1}/{2}", so.Size - before, so.Size, GssiSpecOps.MaxSize), r != null ? Theme.Accent : new Col(90, 200, 120));
				}
				if (Ui.Button("plan.specoff", x + 28f + hw, num, hw, 40f, "Распустить по районам", BtnStyle.Ghost, so.Size > 0, 0.28f))
				{
					string r = so.Disband();
					Toast.Show("Спецгруппа", r ?? "Бойцы вернулись в свои районы", r != null ? Theme.Accent : new Col(90, 200, 120));
				}
				num += 48f;
			}
		}
		if (gang != null && text != myGangId && selectedDistrict != 0)
		{
			foreach (MissionKind value in Enum.GetValues(typeof(MissionKind)))
			{
				string text4 = gw.Missions.CantStart(value, d);
				string label3 = Missions.Title(value) + ((text4 != null) ? ("  (" + text4 + ")") : "");
				if (Ui.Button("plan.act." + value, x + 20f, num, w - 40f, 40f, label3, BtnStyle.Normal, text4 == null, 0.28f))
				{
					Close();
					gw.Missions.Start(value, d);
				}
				num += 46f;
			}
			if (Powers != null && Powers.Unlocked("strike"))
			{
				string text5 = Powers.CantUse("strike");
				if (Ui.Button("plan.strike", x + 20f, num, w - 40f, 40f, Loc.T("pw.strike") + ((text5 != null) ? ("  (" + text5 + ")") : ""), BtnStyle.Danger, text5 == null, 0.28f))
				{
					string text6 = Powers.Use("strike", d.ToString());
					if (text6 != null)
					{
						Toast.Show(Loc.T("pw.strike"), text6, Theme.Accent);
					}
				}
				num += 46f;
			}
		}
		if (selectedDistrict != 0 && h - (num - y) > 360f)
		{
			Legend(x, y + h - 300f, w, 300f);
		}
	}

	private void CashPanel(float x, float y, float w)
	{
		Col col = new Col(110, 210, 120);
		Settings s = gw.S;
		Label(Loc.T("cash.title"), x + 20f, y);
		y += 28f;
		Line("cash.districts", ((!string.IsNullOrEmpty(s.MyGangId)) ? gw.Map.DistrictsOf(s.MyGangId, s).Count : 0).ToString(), Theme.Text);
		Line("cash.rate", string.Format("${0:N0} / {1}", gw.Economy.IncomePerHour, Loc.T("cash.hour")), col);
		Line("cash.box", $"${s.CashBox:N0}", (s.CashBox > 0) ? col : Theme.Text);
		Line("cash.total", $"${s.CashEarned:N0}", Theme.Text);
		y += 6f;
		if (Ui.Button("plan.cash", x + 20f, y, w - 40f, 44f, string.Format("{0}  ${1:N0}", Loc.T("cash.take"), s.CashBox), BtnStyle.Primary, s.CashBox > 0, 0.32f))
		{
			int num = gw.Economy.CollectCash();
			Toast.Show(Loc.T("cash.title"), $"+${num:N0}", col);
		}
		Gfx.Paragraph(Loc.T("cash.hint"), x + 20f, y + 54f, w - 40f, 0.28f, Theme.Dim);
		void Line(string key, string value, Col c)
		{
			Gfx.TextFit(Loc.T(key), x + 20f, y, w * 0.55f, 0.28f, Theme.Muted);
			Gfx.TextFit(value, x + w - 20f, y, w * 0.4f, 0.28f, c, Align.Right);
			y += 28f;
		}
	}

	private readonly Dictionary<string, string> bldWant = new Dictionary<string, string>();

	private void GssiBuildings(float x, float y, float w, float h, Holdings holdings, Territory map)
	{
		List<int> ds = holdings.GssiDistricts(gw.S.MyGangId);
		Label("Здания на всю территорию (впишите количество)", x + 20f, y);
		float num = y + 26f;
		Gfx.TextFit(string.Format("Ресурсы банды: {0}   ·   районов: {1}", map.TotalResources(gw.S.MyGangId, gw.S), ds.Count), x + 20f, num, w - 40f, 0.28f, Theme.Muted);
		num += 26f;
		float rowH = Math.Min(46f, (h - 140f) / (float)Holdings.Defs.Length);
		string tip = null;
		foreach (BuildingDef def in Holdings.Defs)
		{
			int have = ds.Count((int d) => map.HasBuilding(d, def.Id));
			if (!bldWant.TryGetValue(def.Id, out string val) || string.IsNullOrEmpty(val)) val = have.ToString();
			string nm = Loc.T("bld." + def.Id);
			Gfx.TextMid(Gfx.Fit(nm, w - 230f, 0.28f), x + 20f, num + (rowH - 6f) / 2f, 0.28f, Theme.Text);
			Gfx.TextMid(string.Format("есть {0}/{1} · {2} рес.", have, ds.Count, holdings.CostOf(def.Id)), x + w - 140f, num + (rowH - 6f) / 2f, 0.28f, Theme.Muted, Align.Right);
			string edit = val;
			if (Ui.TextField("hold.n." + def.Id, x + w - 130f, num, 110f, rowH - 6f, ref edit, have.ToString()))
			{
				if (int.TryParse(edit.Trim(), out int want))
				{
					string msg = holdings.SetTotal(def.Id, want);
					Toast.Show(nm, msg, new Col(242, 197, 17));
				}
				bldWant.Remove(def.Id);
			}
			else if (edit != val)
			{
				bldWant[def.Id] = edit;
			}
			if (Ui.Hover(x + 20f, num, w - 40f, rowH - 6f))
			{
				tip = Loc.T("bld." + def.Id + ".d") + "  — действует в своём районе, как раньше.";
			}
			num += rowH;
		}
		Gfx.Paragraph(tip ?? "Нажмите на число, впишите сколько нужно и нажмите Enter. Больше — построит в свободных районах (за ресурсы), меньше — снесёт лишние (половина ресурсов вернётся в общак). В районе — по одному каждого вида и не больше обычного лимита зданий.", x + 20f, num + 6f, w - 40f, 0.28f, tip != null ? Theme.Text : Theme.Dim);
	}

	private void HoldingsPanel(float x, float y, float w, float h, int d)
	{
		Territory map = gw.Map;
		Holdings holdings = gw.Holdings;
		float num = y;
		Col accent = new Col(110, 210, 120);
		Label(Loc.T("bld.stash"), x + 20f, num);
		num += 24f;
		Gfx.Text(string.Format("{0}: {1} {2}, ${3:N0}", Loc.T("bld.thisdistrict"), map.StashRes(d), Loc.T("eco.res"), map.StashMoney(d)), x + 20f, num, 0.28f, Theme.Text);
		num += 24f;
		Gfx.Text(string.Format("{0}: {1} {2}, ${3:N0}", Loc.T("bld.allgang"), holdings.TotalStashRes, Loc.T("eco.res"), holdings.TotalStashMoney), x + 20f, num, 0.28f, Theme.Muted);
		num += 32f;
		float num2 = (w - 48f) / 2f;
		int num3 = 100 - map.Resources(d);
		if (Ui.Button("hold.move", x + 20f, num, num2, 40f, string.Format("{0} +{1}", Loc.T("bld.move"), Math.Min(10, Math.Min(num3, holdings.TotalStashRes))), BtnStyle.Primary, num3 > 0 && holdings.TotalStashRes > 0, 0.28f))
		{
			holdings.MoveToDistrict(d, 10);
		}
		if (Ui.Button("hold.money", x + 28f + num2, num, num2, 40f, string.Format("{0} ${1:N0}", Loc.T("bld.takemoney"), holdings.TotalStashMoney), BtnStyle.Normal, holdings.TotalStashMoney > 0, 0.28f))
		{
			int num4 = holdings.TakeMoney();
			Toast.Show(Loc.T("bld.stash"), $"+${num4:N0}", accent);
		}
		num += 46f;
		if (Ui.Button("hold.sell", x + 20f, num, num2, 40f, string.Format("{0} 10 (+${1:N0})", Loc.T("bld.sell"), 10 * gw.S.SellPrice), BtnStyle.Normal, holdings.TotalStashRes >= 1, 0.28f))
		{
			int num5 = holdings.SellStash(10);
			Toast.Show(Loc.T("bld.sell"), string.Format("{0} {1}: +${2:N0}", num5, Loc.T("eco.res"), num5 * gw.S.SellPrice), accent);
		}
		int num6 = holdings.LaunderLeft(d);
		int num7 = Math.Min(10, Math.Min(num6, num3));
		string label = (holdings.Has(d, "laundry") ? string.Format("{0} ${1:N0} > +{2}  ({3}/{4})", Loc.T("bld.launder"), num7 * gw.S.LaunderPrice, num7, num6, gw.S.LaunderCap) : Loc.T("bld.needlaundry"));
		if (Ui.Button("hold.launder", x + 28f + num2, num, num2, 40f, label, BtnStyle.Normal, num7 > 0, 0.28f))
		{
			string text = holdings.Launder(d, num7);
			if (text != null)
			{
				Toast.Show(Loc.T("bld.launder"), text, Theme.Accent);
			}
		}
		num += 56f;
		if (holdings.InGssi(d))
		{
			GssiBuildings(x, num, w, y + h - num, holdings, map);
			if (Ui.Button("hold.back", x + 20f, y + h - 54f, w - 40f, 40f, Loc.T("bld.back"), BtnStyle.Ghost, enabled: true, 0.28f))
			{
				holdingsView = false;
			}
			return;
		}
		Label(string.Format("{0}  {1}/{2}", Loc.T("bld.buildings"), map.Buildings(d).Count, gw.Holdings.Slots(d)), x + 20f, num);
		num += 26f;
		float num8 = Math.Min(42f, (y + h - 60f - 96f - num) / (float)Holdings.Defs.Length);
		string text2 = null;
		BuildingDef[] defs = Holdings.Defs;
		foreach (BuildingDef buildingDef in defs)
		{
			bool flag = map.HasBuilding(d, buildingDef.Id);
			string text3 = (flag ? null : holdings.CantBuild(d, buildingDef.Id));
			string label2 = (flag ? (Loc.T("bld." + buildingDef.Id) + "  (" + Loc.T("bld.built") + ")") : string.Format("{0}  —  {1} {2}", Loc.T("bld." + buildingDef.Id), holdings.CostOf(buildingDef.Id), Loc.T("eco.res")));
			if (Ui.Button("hold.b." + buildingDef.Id, x + 20f, num, w - 40f, num8 - 6f, label2, flag ? BtnStyle.Ghost : BtnStyle.Normal, !flag && text3 == null, 0.28f))
			{
				string text4 = holdings.Build(d, buildingDef.Id);
				if (text4 != null)
				{
					Toast.Show(Loc.T("bld." + buildingDef.Id), text4, Theme.Accent);
				}
			}
			if (Ui.Hover(x + 20f, num, w - 40f, num8 - 6f))
			{
				text2 = Loc.T("bld." + buildingDef.Id + ".d") + ((text3 != null && !flag) ? ("  (" + text3 + ")") : "");
			}
			num += num8;
		}
		float num9 = y + h - 60f - 96f + 6f;
		Gfx.Rect(x + 20f, num9, w - 40f, 84f, Theme.SurfaceHi.WithAlpha(120));
		Gfx.Paragraph(text2 ?? Loc.T("bld.hover"), x + 32f, num9 + 8f, w - 64f, 0.28f, (text2 != null) ? Theme.Text : Theme.Dim);
		if (Ui.Button("hold.back", x + 20f, y + h - 54f, w - 40f, 40f, Loc.T("bld.back"), BtnStyle.Ghost, enabled: true, 0.28f))
		{
			holdingsView = false;
		}
	}

	private void Legend(float x, float y, float w, float h)
	{
		Territory map = gw.Map;
		if (gw.S.Find(gw.S.MyGangId) != null)
		{
			GangHud.FinanceLine(gw, x + 20f, y - 34f, w - 40f);
		}
		Label(Loc.T("plan.legend"), x + 20f, y);
		float num = y + 26f;
		foreach (Gang gang in gw.S.Gangs)
		{
			List<int> list = map.DistrictsOf(gang.Id, gw.S);
			if (list.Count != 0)
			{
				if (num > y + h - 24f)
				{
					break;
				}
				int num2 = ((IEnumerable<int>)list).Sum((Func<int, int>)map.Fighters);
				Gfx.Rect(x + 20f, num + 4f, 14f, 14f, Col.Rgb(gang.Color));
				string text = ((gang.Id == gw.S.MyGangId) ? "" : PactTags(gang.Id));
				Gfx.Text(Gfx.Fit((text.Length > 0) ? (gang.Name + "  [" + text + "]") : gang.Name, w - 170f, 0.28f), x + 42f, num, 0.28f, (gang.Id == gw.S.MyGangId) ? Col.Rgb(gang.Color) : ((text.Length > 0) ? new Col(242, 197, 17) : Theme.Text));
				Gfx.Text($"{list.Count} / {num2}", x + w - 20f, num, 0.28f, Theme.Muted, Align.Right);
				num += 26f;
			}
		}
	}

	private void DrawPolitics(float slide)
	{
		float num = Math.Min(Gfx.VW - 80f, 1640f);
		float num2 = 960f;
		float num3 = 32f;
		float num4 = (Gfx.VW - num) / 2f;
		float num5 = (1080f - num2) / 2f + slide;
		Panel(num4, num5, num, num2);
		Tutorial.Saw("politics");
		if (BackButton(num4 + num3, num5 + 28f))
		{
			return;
		}
		Header(num4 + num3 + 60f, num5 + 28f, num - 2f * num3 - 60f, Loc.T("hub.politics"), Loc.T("pol.subtitle"), Loc.T("hint.back"));
		float x = num4 + num - num3 - 320f;
		float num6 = num5 + 62f;
		Gfx.Text(string.Format("{0}: {1:0}", Loc.T("pol.authority"), Pol.Authority), x, num6, 0.32f, Theme.Text);
		Gfx.Rect(x, num6 + 30f, 320f, 8f, Theme.Off);
		Gfx.Rect(x, num6 + 30f, 320f * Pol.Authority / 100f, 8f, new Col(242, 197, 17));
		if (!gw.Map.Loaded)
		{
			Gfx.Text(Loc.T("gw.offhint"), num4 + num / 2f, num5 + num2 / 2f, 0.4f, Theme.Muted, Align.Center);
			return;
		}
		if (gw.S.Find(gw.S.MyGangId) == null)
		{
			Gfx.Text(Loc.T("gw.pickgang"), num4 + num / 2f, num5 + num2 / 2f, 0.4f, Theme.Muted, Align.Center);
			return;
		}
		int count = Pol.D.Pending.Count;
		string[] array = new string[5]
		{
			Loc.T("pol.tab.gangs"),
			Loc.T("pol.tab.schemes"),
			Loc.T("pol.tab.council"),
			Loc.T("pol.tab.events") + ((count > 0) ? $" ({count})" : ""),
			Loc.T("pol.tab.relations")
		};
		float num7 = num5 + 128f;
		float num8 = 220f;
		for (int i = 0; i < array.Length; i++)
		{
			bool flag = i == 3 && count > 0 && polTab != 3 && Math.Sin(Ui.Time * 5f) > 0.0;
			if (Ui.Button("pol.tab." + i, num4 + num3 + (float)i * (num8 + 8f), num7, num8, 38f, array[i], (polTab == i || flag) ? BtnStyle.Primary : BtnStyle.Ghost, enabled: true, 0.28f))
			{
				polTab = i;
				Ui.ResetFocus();
			}
		}
		float num9 = num7 + 54f;
		float h = num5 + num2 - num3 - num9;
		float num10 = num - 2f * num3;
		if (polGang == null || gw.S.Find(polGang) == null || polGang == gw.S.MyGangId)
		{
			polGang = AiGangs().FirstOrDefault()?.Id;
		}
		switch (polTab)
		{
		case 0:
			PolGangList(num4 + num3, num9, 360f, h);
			GangCard(num4 + num3 + 380f, num9, num10 - 380f, h);
			break;
		case 1:
			PolGangList(num4 + num3, num9, 360f, h);
			SchemesPane(num4 + num3 + 380f, num9, num10 - 380f, h);
			break;
		case 2:
			CouncilPane(num4 + num3, num9, num10, h);
			break;
		case 3:
			EventsPane(num4 + num3, num9, num10, h);
			break;
		case 4:
			RelationsPane(num4 + num3, num9, num10, h);
			break;
		}
	}

	private void RelationsPane(float x, float y, float w, float h)
	{
		List<Gang> list = gw.S.Gangs.Where((Gang g) => !g.Eliminated && gw.Map.DistrictsOf(g.Id, gw.S).Count > 0).ToList();
		Gang gang = gw.S.Find(gw.S.MyGangId);
		if (gang != null && !list.Contains(gang))
		{
			list.Insert(0, gang);
		}
		else if (gang != null)
		{
			list.Remove(gang);
			list.Insert(0, gang);
		}
		if (list.Count == 0)
		{
			return;
		}
		string coalitionTarget = Pol.CoalitionTarget;
		Gfx.Text((coalitionTarget != null) ? string.Format("{0}: {1} ({2}% {3})", Loc.T("pol.coalition"), gw.S.Find(coalitionTarget)?.Name, Pol.CoalitionShare, Loc.T("pol.coalition.ofmap")) : string.Format("{0} ({1}%)", Loc.T("pol.coalition.none"), gw.S.CoalitionPct), x, y, 0.32f, (coalitionTarget != null) ? Theme.Accent : Theme.Muted);
		float num = y + 40f;
		float num2 = 250f;
		int count = list.Count;
		float num3 = Math.Min(110f, (w - num2) / (float)count);
		float num4 = Math.Min(54f, (h - 150f) / (float)(count + 1));
		for (int i = 0; i < count; i++)
		{
			Gang gang2 = list[i];
			float num5 = x + num2 + (float)i * num3;
			Gfx.Rect(num5 + 4f, num, num3 - 8f, 6f, Col.Rgb(gang2.Color));
			Gfx.Text(Gfx.Fit(gang2.Name, num3 - 8f, 0.28f), num5 + num3 / 2f, num + 12f, 0.28f, Theme.Text, Align.Center);
		}
		float num6 = num + num4;
		List<WarState> wars = gw.Map.Wars;
		for (int j = 0; j < count; j++)
		{
			Gang a = list[j];
			float num7 = num6 + (float)j * num4;
			Gfx.Rect(x, num7 + 4f, 6f, num4 - 8f, Col.Rgb(a.Color));
			Gfx.TextMid(Gfx.Fit(a.Name, num2 - 24f, 0.28f), x + 16f, num7 + num4 / 2f, 0.28f, (a.Id == gw.S.MyGangId) ? new Col(242, 197, 17) : Theme.Text);
			for (int k = 0; k < count; k++)
			{
				Gang b = list[k];
				float num8 = x + num2 + (float)k * num3;
				if (a == b)
				{
					Gfx.Rect(num8 + 2f, num7 + 2f, num3 - 4f, num4 - 4f, Theme.Off);
					continue;
				}
				int num9 = Pol.Opinion(a.Id, b.Id);
				float t = (float)Math.Abs(num9) / 100f;
				Col c = ((num9 >= 0) ? Col.Lerp(new Col(30, 34, 42), new Col(40, 120, 60), t) : Col.Lerp(new Col(30, 34, 42), new Col(140, 40, 40), t));
				Gfx.Rect(num8 + 2f, num7 + 2f, num3 - 4f, num4 - 4f, c);
				string text = "";
				if (Pol.PactOf(a.Id, b.Id, "alliance") != null)
				{
					text = Loc.T("pol.tag.alliance");
				}
				else if (Pol.PactOf(a.Id, b.Id, "vassal") != null)
				{
					text = Loc.T("pol.tag.roof");
				}
				else if (Pol.PactOf(a.Id, b.Id, "nap") != null)
				{
					text = Loc.T("pol.tag.nap");
				}
				else if (Pol.PactOf(a.Id, b.Id, "truce") != null)
				{
					text = Loc.T("pol.tag.truce");
				}
				else if (Pol.PactOf(a.Id, b.Id, "tribute") != null)
				{
					text = "$";
				}
				bool flag = wars.Any((WarState wr) => (wr.Attacker == a.Id && wr.Defender == b.Id) || (wr.Attacker == b.Id && wr.Defender == a.Id));
				if (flag)
				{
					text = Loc.T("pol.tag.war");
				}
				Gfx.TextMid(SignedInt(num9), num8 + num3 / 2f - ((text != "") ? 10f : 0f), num7 + num4 / 2f, 0.28f, OpinionColor(num9), Align.Center);
				if (text != "")
				{
					Gfx.TextMid(text, num8 + num3 - 10f, num7 + num4 / 2f, 0.28f, flag ? Theme.Accent : new Col(242, 197, 17), Align.Right);
				}
				if (b.Id == coalitionTarget && a.Id != coalitionTarget)
				{
					Gfx.Frame(num8 + 2f, num7 + 2f, num3 - 4f, num4 - 4f, 1f, Theme.Accent);
				}
			}
		}
		Gfx.Paragraph(string.Format(Loc.T("pol.rel.legend"), gw.S.FriendOpinion), x, num6 + (float)count * num4 + 16f, w, 0.28f, Theme.Dim);
	}

	private List<Gang> AiGangs()
	{
		return (from g in gw.S.Gangs
			where g.Id != gw.S.MyGangId
			orderby g.Eliminated, gw.Map.DistrictsOf(g.Id, gw.S).Count == 0
			select g).ToList();
	}

	private static Col OpinionColor(int op)
	{
		if (op < 25)
		{
			if (op > -25)
			{
				return Theme.Text;
			}
			return new Col(235, 80, 80);
		}
		return new Col(90, 210, 110);
	}

	private static string SignedInt(int v)
	{
		if (v <= 0)
		{
			return v.ToString();
		}
		return "+" + v;
	}

	private string PactTags(string g)
	{
		string mine = gw.S.MyGangId;
		List<string> list = new List<string>();
		foreach (Pact item in from p in Pol.PactsOf(g)
			where p.Has(mine)
			select p)
		{
			string text = item.Kind;
			if (item.Kind == "tribute")
			{
				text = ((item.A == mine) ? "tribute.pay" : "tribute.get");
			}
			if (item.Kind == "vassal")
			{
				text = ((item.A == mine) ? "vassal.mine" : "vassal.theirs");
			}
			string text2 = Loc.T("pact." + text);
			if (item.Until > 0f)
			{
				text2 += string.Format(" {0}{1}", Math.Ceiling((item.Until - gw.S.PlayTime) / 60f), Loc.T("set.min"));
			}
			list.Add(text2);
		}
		return string.Join(" · ", list);
	}

	private void PolGangList(float x, float y, float w, float h)
	{
		List<Gang> gangs = AiGangs();
		int num = Math.Max(1, (int)(h / 74f));
		Ui.Scroll(ref polGangScroll, gangs.Count, num, (int i) => "pol.g." + gangs[i].Id, x, y, w, (float)num * 74f);
		for (int j = 0; j < gangs.Count; j++)
		{
			Gang gang = gangs[j];
			string text = "pol.g." + gang.Id;
			if (j < polGangScroll || j >= polGangScroll + num)
			{
				Ui.Ghost(text);
				continue;
			}
			float num2 = y + (float)(j - polGangScroll) * 74f;
			bool flag = gang.Eliminated || gw.Map.DistrictsOf(gang.Id, gw.S).Count == 0;
			bool flag2 = Ui.Reg(text, x, num2, w, 68f);
			bool flag3 = polGang == gang.Id;
			float t = Ui.Anim(text, (flag3 || Ui.Focused(text) || flag2) ? 1f : 0f);
			Gfx.Rect(x, num2, w, 68f, Col.Lerp(Theme.Surface, Theme.SurfaceHi, t));
			Gfx.Rect(x, num2, 5f, 68f, Col.Rgb(gang.Color, flag ? 80 : 255));
			if (flag3)
			{
				Gfx.Frame(x, num2, w, 68f, 1f, Theme.Accent);
			}
			Gfx.Text(Gfx.Fit(gang.Name, w - 110f, 0.32f), x + 18f, num2 + 8f, 0.32f, flag ? Theme.Dim : Col.Rgb(gang.Color));
			int num3 = Pol.Opinion(gang.Id, gw.S.MyGangId);
			Gfx.Text(SignedInt(num3), x + w - 14f, num2 + 8f, 0.32f, flag ? Theme.Dim : OpinionColor(num3), Align.Right);
			string text2 = (flag ? Loc.T("dip.gone") : PactTags(gang.Id));
			if (text2.Length == 0)
			{
				text2 = Pol.LeaderOf(gang.Id)?.Name ?? "";
			}
			Gfx.Text(Gfx.Fit(text2, w - 32f, 0.28f), x + 18f, num2 + 40f, 0.28f, Theme.Muted);
			if (Ui.Activated(text, flag2) && polGang != gang.Id)
			{
				polGang = gang.Id;
				Gfx.Sound("SELECT");
			}
		}
	}

	private void LeaderPortrait(string gang, float x, float y, float s)
	{
		Gfx.Rect(x, y, s, s, new Col(18, 21, 28));
		Leader leader = Pol.LeaderOf(gang);
		string text = ((leader != null) ? Portraits.Get("leader." + gang + "." + leader.Name, leader.Model) : null);
		if (text != null)
		{
			Gfx.Sprite(text, text, x, y, s, s);
		}
		else
		{
			Gfx.TextMid("?", x + s / 2f, y + s / 2f, 0.8f, Theme.Dim, Align.Center, 4);
		}
	}

	private void GangCard(float x, float y, float w, float h)
	{
		Gang gang = gw.S.Find(polGang);
		Gfx.Rect(x, y, w, h, Theme.Surface);
		if (gang == null)
		{
			return;
		}
		string myGangId = gw.S.MyGangId;
		Gfx.Rect(x, y, w, 4f, Col.Rgb(gang.Color));
		float num = Math.Min(520f, w * 0.44f);
		float num2 = x + 20f;
		float num3 = y + 20f;
		LeaderPortrait(gang.Id, num2, num3, 120f);
		Leader leader = Pol.LeaderOf(gang.Id);
		Gfx.Text(Gfx.Fit(gang.Name, num - 150f, 0.5f), num2 + 136f, num3 - 2f, 0.5f, Col.Rgb(gang.Color), Align.Left, 4);
		Gfx.Text(Loc.T("pol.leader").ToUpperInvariant(), num2 + 136f, num3 + 44f, 0.28f, Theme.Dim);
		Gfx.Paragraph(leader?.Name ?? "?", num2 + 136f, num3 + 62f, num - 150f, 0.32f, Theme.Text);
		bool flag = Pol.Intel(gang.Id);
		float num4 = num3 + 136f;
		Label(Loc.T("pol.traits"), num2, num4);
		num4 += 26f;
		if (leader != null)
		{
			for (int i = 0; i < leader.Traits.Count; i++)
			{
				bool flag2 = flag || i == 0;
				Gfx.Text(flag2 ? Loc.T("tr." + leader.Traits[i]) : "???", num2, num4, 0.32f, flag2 ? Theme.Text : Theme.Dim);
				if (flag2)
				{
					Gfx.Text(Gfx.Fit(Loc.T("tr." + leader.Traits[i] + ".d"), num - 190f, 0.28f), num2 + 170f, num4 + 3f, 0.28f, Theme.Muted);
				}
				num4 += 28f;
			}
		}
		if (!flag)
		{
			Gfx.Text(Loc.T("pol.nointel"), num2, num4, 0.28f, Theme.Dim);
			num4 += 24f;
		}
		num4 += 8f;
		int num5 = gw.Map.TotalResources(gang.Id, gw.S);
		int count = gw.Map.DistrictsOf(gang.Id, gw.S).Count;
		string text = (flag ? num5.ToString() : string.Format("{0} {1}", Loc.T("pol.approx"), (int)(Math.Round((double)num5 / 10.0) * 10.0)));
		Gfx.Text(string.Format("{0}: {1}    {2}: {3}", Loc.T("plan.resources"), text, Loc.T("gw.districts"), count), num2, num4, 0.28f, Theme.Muted);
		num4 += 34f;
		int num6 = Pol.Opinion(gang.Id, myGangId);
		Label(Loc.T("pol.opinion"), num2, num4);
		Gfx.Text(SignedInt(num6), num2 + num - 20f, num4 - 6f, 0.46f, OpinionColor(num6), Align.Right, 4);
		num4 += 30f;
		foreach (var item in Pol.Reasons(gang.Id, myGangId).Take(9))
		{
			if (num4 > y + h - 70f)
			{
				break;
			}
			Gfx.Text(Gfx.Fit(item.text, num - 90f, 0.28f), num2, num4, 0.28f, Theme.Muted);
			Gfx.Text(SignedInt(item.value), num2 + num - 20f, num4, 0.28f, OpinionColor(item.value * 3), Align.Right);
			num4 += 24f;
		}
		string text2 = PactTags(gang.Id);
		if (text2.Length > 0)
		{
			Gfx.Paragraph(text2, num2, y + h - 50f, num - 20f, 0.28f, new Col(242, 197, 17));
		}
		float num7 = x + num + 30f;
		float num8 = (w - num - 50f - 12f) / 2f;
		Label(Loc.T("pol.diplomacy"), num7, y + 20f);
		List<DiploOption> list = Pol.Options(gang.Id);
		float num9 = y + 48f;
		float h2 = 40f;
		float num10 = Math.Min(48f, (h - 70f) / (float)Math.Max(1, (list.Count + 1) / 2));
		for (int j = 0; j < list.Count; j++)
		{
			DiploOption diploOption = list[j];
			float x2 = num7 + (float)(j % 2) * (num8 + 12f);
			float y2 = num9 + (float)(j / 2) * num10;
			string text3 = diploOption.Why ?? JoinNonEmpty((diploOption.Cost > 0) ? string.Format("{0} {1}", diploOption.Cost, Loc.T("eco.res")) : null, (diploOption.Chance < 0) ? null : (flag ? string.Format("{0} {1}%", Loc.T("pol.chance"), diploOption.Chance) : string.Format("{0} {1} {2}%", Loc.T("pol.chance"), Loc.T("pol.approx"), (int)Math.Round((double)diploOption.Chance / 10.0) * 10)));
			string label = diploOption.Label + ((text3.Length > 0) ? ("  (" + text3 + ")") : "");
			if (Ui.Button("dip." + gang.Id + "." + diploOption.Id, x2, y2, num8, h2, label, diploOption.Hostile ? BtnStyle.Danger : BtnStyle.Normal, diploOption.Why == null, 0.28f))
			{
				Pol.Act(gang.Id, diploOption.Id);
			}
		}
	}

	private static string JoinNonEmpty(params string[] parts)
	{
		return string.Join(", ", parts.Where((string p) => !string.IsNullOrEmpty(p)));
	}

	private void SchemesPane(float x, float y, float w, float h)
	{
		Gfx.Rect(x, y, w, h, Theme.Surface);
		Gang gang = gw.S.Find(polGang);
		float num = y + 18f;
		Label(Loc.T("sch.active"), x + 20f, num);
		num += 28f;
		List<Scheme> list = Pol.PlayerSchemes.ToList();
		if (list.Count == 0 && Pol.Assassination == null)
		{
			Gfx.Text(Loc.T("sch.none"), x + 20f, num, 0.28f, Theme.Dim);
			num += 34f;
		}
		foreach (Scheme item in list)
		{
			Gang gang2 = gw.S.Find(item.Target);
			float num2 = Math.Max(0f, Math.Min(1f, (gw.S.PlayTime - item.Start) / Math.Max(1f, item.End - item.Start)));
			Gfx.TextFit(Loc.T("sch." + item.Kind) + " — " + gang2?.Name, x + 20f, num, w * 0.4f, 0.32f, Col.Rgb(gang2?.Color ?? 16777215));
			Gfx.Text(string.Format("{0} {1}%   {2} {3}%   {4} {5}", Loc.T("sch.success"), item.Success, Loc.T("sch.discovery"), item.Discovery, Math.Ceiling((item.End - gw.S.PlayTime) / 60f), Loc.T("set.min")), x + w - 160f, num, 0.28f, Theme.Muted, Align.Right);
			if (Ui.Button("sch.cancel." + item.Kind + item.Target, x + w - 140f, num - 4f, 120f, 32f, Loc.T("sch.cancel"), BtnStyle.Ghost, enabled: true, 0.28f))
			{
				Pol.CancelScheme(item);
			}
			Gfx.Rect(x + 20f, num + 30f, w - 180f, 6f, Theme.Off);
			Gfx.Rect(x + 20f, num + 30f, (w - 180f) * num2, 6f, Theme.Accent);
			num += 50f;
		}
		if (Pol.Assassination != null)
		{
			Gfx.TextFit(Pol.Objective, x + 20f, num, w - 40f, 0.32f, Theme.Accent);
			num += 36f;
		}
		num += 10f;
		if (gang == null)
		{
			return;
		}
		Label(Loc.T("sch.new") + ": " + gang.Name, x + 20f, num);
		num += 28f;
		List<SchemeOption> list2 = Pol.SchemeOptions(gang.Id);
		float num3 = Math.Min(50f, (y + h - num - 10f) / (float)Math.Max(1, list2.Count));
		foreach (SchemeOption item2 in list2)
		{
			Gfx.Rect(x + 16f, num, w - 32f, num3 - 6f, Theme.SurfaceHi.WithAlpha(120));
			Gfx.TextMid(Gfx.Fit(Loc.T("sch." + item2.Def.Id), 210f, 0.32f), x + 28f, num + (num3 - 6f) / 2f, 0.32f, Theme.Text);
			Gfx.TextMid(Gfx.Fit(Loc.T("sch." + item2.Def.Id + ".d"), w * 0.36f, 0.28f), x + 250f, num + (num3 - 6f) / 2f, 0.28f, Theme.Muted);
			Gfx.TextMid(string.Format("{0} {1}   {2} {3}   {4} {5}%   {6} {7}%", item2.Cost, Loc.T("eco.res"), item2.Minutes, Loc.T("set.min"), Loc.T("sch.success"), item2.Success, Loc.T("sch.discovery"), item2.Discovery), x + w - 200f, num + (num3 - 6f) / 2f, 0.28f, Theme.Muted, Align.Right);
			if (Ui.Button("sch.start." + item2.Def.Id, x + w - 186f, num + 4f, 160f, num3 - 14f, item2.Why ?? Loc.T("sch.start"), BtnStyle.Primary, item2.Why == null, 0.28f))
			{
				Pol.StartScheme(gang.Id, item2.Def.Id);
			}
			num += num3;
		}
	}

	private void CouncillorPortrait(Councillor c, float x, float y, float s)
	{
		Gfx.Rect(x, y, s, s, new Col(18, 21, 28));
		string text = Portraits.Get("cn." + c.Id, c.Model);
		if (text != null)
		{
			Gfx.Sprite(text, text, x, y, s, s);
		}
	}

	private string TraitList(List<string> traits)
	{
		return string.Join(", ", traits.Select((string t) => Loc.T("tr." + t)));
	}

	private void CouncilPane(float x, float y, float w, float h)
	{
		float num = w * 0.6f;
		float num2 = Math.Min(104f, h / (float)Politics.Roles.Length);
		for (int i = 0; i < Politics.Roles.Length; i++)
		{
			string text = Politics.Roles[i];
			Councillor councillor = Pol.Seat(text);
			float num3 = y + (float)i * num2;
			bool flag = polRole == text;
			Gfx.Rect(x, num3, num, num2 - 8f, flag ? Theme.SurfaceHi : Theme.Surface);
			if (flag)
			{
				Gfx.Frame(x, num3, num, num2 - 8f, 1f, Theme.Accent);
			}
			float num4 = num2 - 24f;
			if (councillor != null)
			{
				CouncillorPortrait(councillor, x + 10f, num3 + 8f, num4);
			}
			else
			{
				Gfx.Rect(x + 10f, num3 + 8f, num4, num4, new Col(18, 21, 28));
				Gfx.TextMid("+", x + 10f + num4 / 2f, num3 + 8f + num4 / 2f, 0.6f, Theme.Dim, Align.Center);
			}
			float x2 = x + num4 + 24f;
			Gfx.TextFit(Loc.T("cr." + text), x2, num3 + 6f, num - num4 - 300f, 0.32f, Theme.Text);
			Gfx.Text(Gfx.Fit(Loc.T("cr." + text + ".d"), num - num4 - 300f, 0.28f), x2, num3 + 34f, 0.28f, Theme.Muted);
			if (councillor != null)
			{
				Gfx.Text(Gfx.Fit(string.Format("{0} — {1} {2}/5", councillor.Name, Loc.T("cr.skill"), councillor.Skill) + ((councillor.Traits.Count > 0) ? (", " + TraitList(councillor.Traits)) : ""), num - num4 - 300f, 0.28f), x2, num3 + 58f, 0.28f, Theme.Text);
				float num5 = x + num - 260f;
				Gfx.Text(string.Format("{0} {1:0}", Loc.T("cr.loyalty"), councillor.Loyalty), num5, num3 + 6f, 0.28f, (councillor.Loyalty < 25f) ? Theme.Accent : Theme.Muted);
				Gfx.Rect(num5, num3 + 30f, 240f, 6f, Theme.Off);
				Gfx.Rect(num5, num3 + 30f, 240f * councillor.Loyalty / 100f, 6f, (councillor.Loyalty < 25f) ? new Col(235, 80, 80) : new Col(90, 210, 110));
				if (Ui.Button("cr.reward." + text, num5, num3 + 44f, 78f, 34f, string.Format("{0} ({1})", Loc.T("cr.reward"), gw.S.RewardCost), BtnStyle.Normal, enabled: true, 0.28f))
				{
					string text2 = Pol.Reward(text);
					if (text2 != null)
					{
						Toast.Show(Loc.T("cr.reward"), councillor.Name, Theme.Accent, text2);
					}
				}
				bool flag2 = councillor.Skill >= 5;
				if (Ui.Button("cr.train." + text, num5 + 84f, num3 + 44f, 104f, 34f, flag2 ? Loc.T("cr.maxskill") : $"+1  ${Pol.TrainPrice(councillor):N0}", BtnStyle.Normal, !flag2, 0.28f))
				{
					string text3 = Pol.Train(text);
					Toast.Show(Loc.T("cr.train"), councillor.Name, (text3 != null) ? Theme.Accent : new Col(110, 210, 120), text3 ?? string.Format("{0} {1}/5", Loc.T("cr.skill"), councillor.Skill));
				}
				if (Ui.Hover(num5 + 84f, num3 + 44f, 104f, 34f))
				{
					Ui.Tooltip = Loc.T("cr.train.d");
				}
				if (Ui.Button("cr.fire." + text, num5 + 194f, num3 + 44f, 46f, 34f, Loc.T("cr.fire"), BtnStyle.Danger, enabled: true, 0.28f))
				{
					Pol.Dismiss(text);
				}
			}
			if (Ui.Button("cr.pick." + text, x + num - ((councillor != null) ? 300f : 200f), num3 + 8f, (councillor != null) ? 30f : 180f, 34f, (councillor != null) ? ">" : Loc.T("cr.appoint"), flag ? BtnStyle.Primary : BtnStyle.Normal, enabled: true, 0.28f))
			{
				polRole = text;
			}
		}
		float num6 = x + num + 20f;
		float num7 = w - num - 20f;
		Gfx.Rect(num6, y, num7, h, Theme.Surface);
		Label(Loc.T("cr.candidates"), num6 + 20f, y + 18f);
		Gfx.Paragraph((polRole == null) ? Loc.T("cr.pickrole") : string.Format("{0}: {1}  ({2} {3})", Loc.T("cr.for"), Loc.T("cr." + polRole), gw.S.CouncilCost, Loc.T("eco.res")), num6 + 20f, y + 44f, num7 - 40f, 0.28f, Theme.Muted);
		float num8 = y + 84f;
		foreach (Councillor item in Pol.D.Candidates.ToList())
		{
			if (num8 + 110f > y + h)
			{
				break;
			}
			Gfx.Rect(num6 + 16f, num8, num7 - 32f, 104f, Theme.SurfaceHi.WithAlpha(140));
			CouncillorPortrait(item, num6 + 24f, num8 + 8f, 88f);
			Gfx.Text(Gfx.Fit(item.Name, num7 - 160f, 0.32f), num6 + 124f, num8 + 8f, 0.32f, Theme.Text);
			Gfx.Text(string.Format("{0} {1}/5   {2} {3:0}", Loc.T("cr.skill"), item.Skill, Loc.T("cr.loyalty"), item.Loyalty), num6 + 124f, num8 + 36f, 0.28f, Theme.Muted);
			Gfx.Text(Gfx.Fit(TraitList(item.Traits), num7 - 160f, 0.28f), num6 + 124f, num8 + 58f, 0.28f, Theme.Muted);
			if (polRole != null && Ui.Button("cr.hire." + item.Id, num6 + num7 - 156f, num8 + 64f, 130f, 32f, Loc.T("cr.appoint"), BtnStyle.Primary, enabled: true, 0.28f))
			{
				string text4 = Pol.Appoint(polRole, item.Id);
				if (text4 != null)
				{
					Toast.Show(Loc.T("cr.appoint"), item.Name, Theme.Accent, text4);
				}
			}
			num8 += 112f;
		}
	}

	private void EventsPane(float x, float y, float w, float h)
	{
		float num = w * 0.58f;
		List<PendingEvent> pending = Pol.D.Pending;
		Gfx.Rect(x, y, num, h, Theme.Surface);
		if (pending.Count == 0)
		{
			Gfx.Paragraph(Loc.T("ev.none"), x + 24f, y + 24f, num - 48f, 0.32f, Theme.Muted);
		}
		else
		{
			polEvent = Math.Max(0, Math.Min(polEvent, pending.Count - 1));
			for (int j = 0; j < pending.Count; j++)
			{
				if (Ui.Button("ev.pick." + j, x + 20f + (float)j * 54f, y + 16f, 46f, 34f, (j + 1).ToString(), (j == polEvent) ? BtnStyle.Primary : BtnStyle.Ghost, enabled: true, 0.28f))
				{
					polEvent = j;
				}
			}
			PendingEvent pendingEvent = pending[polEvent];
			EventDef eventDef = Pol.EventById(pendingEvent.Id);
			if (eventDef != null)
			{
				Gang gang = gw.S.Find(pendingEvent.Gang);
				float num2 = y + 66f;
				LeaderPortrait(pendingEvent.Gang, x + 24f, num2, 110f);
				Gfx.Paragraph(Pol.Format(eventDef.Title, pendingEvent), x + 152f, num2, num - 180f, 0.52f, Col.Rgb(gang?.Color ?? 16777215), 4);
				float num3 = Math.Max(0f, gw.S.EventExpireMinutes * 60f - (gw.S.PlayTime - pendingEvent.At));
				Gfx.Text(string.Format("{0} {1}:{2:00}", Loc.T("ev.left"), (int)num3 / 60, (int)num3 % 60), x + 152f, num2 + 84f, 0.28f, Theme.Dim);
				num2 += 130f;
				num2 += Gfx.Paragraph(Pol.Format(eventDef.Body, pendingEvent), x + 24f, num2, num - 48f, 0.32f, Theme.Text) + 20f;
				for (int k = 0; k < eventDef.Options.Count; k++)
				{
					EventOption eventOption = eventDef.Options[k];
					string text = Pol.OptionBlocked(eventOption);
					string label = Pol.Format(eventOption.Text, pendingEvent) + ((text != null) ? ("  (" + text + ")") : "");
					if (Ui.Button("ev.opt." + pendingEvent.Id + "." + k, x + 24f, num2, num - 48f, 44f, label, (k != eventDef.Options.Count - 1) ? BtnStyle.Primary : BtnStyle.Normal, text == null, 0.32f))
					{
						Pol.Resolve(pendingEvent, k);
						Ui.ResetFocus();
						return;
					}
					num2 += 48f;
					string text2 = Pol.Describe(eventOption.Effects, pendingEvent);
					num2 = ((text2.Length <= 0) ? (num2 + 6f) : (num2 + (Gfx.Paragraph(text2, x + 30f, num2, num - 60f, 0.28f, Theme.Muted) + 8f)));
				}
			}
		}
		float num4 = x + num + 20f;
		float num5 = w - num - 20f;
		Gfx.Rect(num4, y, num5, h, Theme.Surface);
		Label(Loc.T("ev.chronicle"), num4 + 20f, y + 18f);
		List<Chronicle> log = Pol.D.Log;
		float num6 = y + 48f;
		int num7 = Math.Max(1, (int)((h - 60f) / 52f));
		Ui.Scroll(ref polLogScroll, log.Count, num7, (int i) => "ev.log." + i, num4 + 10f, num6, num5 - 30f, (float)num7 * 52f);
		for (int l = polLogScroll; l < Math.Min(log.Count, polLogScroll + num7); l++)
		{
			Chronicle chronicle = log[l];
			float num8 = num6 + (float)(l - polLogScroll) * 52f;
			Gfx.Rect(num4 + 16f, num8 + 4f, 4f, 40f, Col.Rgb(chronicle.Color));
			int num9 = (int)Math.Max(0f, (gw.S.PlayTime - chronicle.At) / 60f);
			Gfx.Text(string.Format("{0} {1} {2}", num9, Loc.T("set.min"), Loc.T("ev.ago")), num4 + 30f, num8 + 2f, 0.28f, Theme.Dim);
			Gfx.Text(Gfx.Fit(chronicle.Text, num5 - 60f, 0.28f), num4 + 30f, num8 + 22f, 0.28f, Theme.Text);
		}
	}

	private void DrawPowers(float slide)
	{
		float num = Math.Min(Gfx.VW - 80f, 1560f);
		float num2 = 960f;
		float num3 = 32f;
		float num4 = (Gfx.VW - num) / 2f;
		float num5 = (1080f - num2) / 2f + slide;
		Panel(num4, num5, num, num2);
		if (BackButton(num4 + num3, num5 + 28f))
		{
			return;
		}
		Header(num4 + num3 + 60f, num5 + 28f, num - 2f * num3 - 60f, Loc.T("pw.title"), Loc.T("pw.subtitle"), Loc.T("hint.back"));
		float authority = gw.Politics.Authority;
		float num6 = num4 + num - num3 - 460f;
		float num7 = num5 + 66f;
		float num8 = 460f;
		float level = gw.Politics.D.UnlockLevel;
		PowerDef powerDef = (from d in GangPowers.Defs
			where (float)Powers.AuthorityFor(d.Id) > level
			orderby Powers.AuthorityFor(d.Id)
			select d).FirstOrDefault();
		Gfx.Text(string.Format("{0}: {1:0} / 100", Loc.T("pol.authority"), authority), num6, num7, 0.32f, Theme.Text);
		Gfx.Rect(num6, num7 + 30f, num8, 8f, Theme.Off);
		Gfx.Rect(num6, num7 + 30f, num8 * Math.Min(1f, level / 100f), 8f, new Col(242, 197, 17, 90));
		Gfx.Rect(num6, num7 + 30f, num8 * Math.Min(1f, authority / 100f), 8f, new Col(242, 197, 17));
		PowerDef[] defs = GangPowers.Defs;
		foreach (PowerDef powerDef2 in defs)
		{
			Gfx.Rect(num6 + num8 * (float)Powers.AuthorityFor(powerDef2.Id) / 100f - 1f, num7 + 26f, 2f, 16f, Theme.Text.WithAlpha(120));
		}
		Gfx.Text(Gfx.Fit((level > authority + 0.5f) ? string.Format("{0} {1:0}. {2}", Loc.T("pw.keptto"), level, Loc.T("pw.keptto.note")) : ((powerDef != null) ? string.Format("{0}: {1} ({2})", Loc.T("pw.next"), Loc.T("pw." + powerDef.Id), Powers.AuthorityFor(powerDef.Id)) : ""), num8, 0.28f), num6, num7 + 46f, 0.28f, Theme.Muted);
		Gang gang = gw.S.Find(gw.S.MyGangId);
		if (!gw.Enabled || gang == null)
		{
			Gfx.Text(Loc.T((!gw.Enabled) ? "gw.offhint" : "gw.pickgang"), num4 + num / 2f, num5 + num2 / 2f, 0.4f, Theme.Muted, Align.Center);
			return;
		}
		float num9 = 16f;
		float num10 = num5 + 150f;
		float num11 = (num - 2f * num3 - 4f * num9) / 5f;
		float num12 = (num5 + num2 - num3 - num10 - 2f * num9) / 3f;
		for (int j = 0; j < GangPowers.Defs.Length; j++)
		{
			PowerDef def = GangPowers.Defs[j];
			PowerCard(def, j, num4 + num3 + (float)(j % 5) * (num11 + num9), num10 + (float)(j / 5) * (num12 + num9), num11, num12, gang);
		}
	}

	private void PowerCard(PowerDef def, int index, float x, float y, float w, float h, Gang mine)
	{
		bool flag = Powers.Unlocked(def.Id);
		string text = Powers.CantUse(def.Id);
		Powers.CooldownLeft(def.Id);
		Gfx.Rect(x, y, w, h, flag ? Theme.Surface : Theme.Surface.WithAlpha(130));
		Gfx.Rect(x, y, w, 4f, (!flag) ? Theme.Off : ((text == null) ? new Col(80, 200, 100) : Theme.Accent.WithAlpha(170)));
		Gfx.Text((index + 1).ToString("00"), x + 16f, y + 14f, 0.28f, Theme.Dim);
		Gfx.TextFit(Loc.T("pw.every") + " " + GangPowers.FormatLeft((float)Powers.CooldownMinutes(def.Id) * 60f), x + w - 16f, y + 14f, w - 64f, 0.28f, Theme.Dim, Align.Right);
		float num = y + 40f;
		num += Gfx.Paragraph(Loc.T("pw." + def.Id), x + 16f, num, w - 32f, 0.42f, flag ? Theme.Text : Theme.Dim, 4) + 4f;
		Gfx.Paragraph(Loc.T("pw." + def.Id + ".d"), x + 16f, num, w - 32f, 0.28f, flag ? Theme.Muted : Theme.Dim);
		float num2 = y + h - 50f;
		if (!flag)
		{
			Gfx.Text(string.Format("{0}: {1} {2}", Loc.T("pw.locked"), Loc.T("pol.authority"), Powers.AuthorityFor(def.Id)), x + 16f, num2 + 12f, 0.28f, new Col(242, 197, 17));
			return;
		}
		string arg = null;
		if (def.Id == "car" && mine.Vehicles.Count > 0)
		{
			powerCar = (powerCar % mine.Vehicles.Count + mine.Vehicles.Count) % mine.Vehicles.Count;
			int num3 = Ui.Selector("pw.car.sel", x + 16f, num2 - 46f, w - 32f, 38f, Lore.VehicleLabel(mine.Vehicles[powerCar]));
			if (num3 != 0)
			{
				powerCar += num3;
			}
			arg = mine.Vehicles[(powerCar % mine.Vehicles.Count + mine.Vehicles.Count) % mine.Vehicles.Count];
		}
		if (def.Id == "strike")
		{
			if (Ui.Button("pw.use." + def.Id, x + 16f, num2, w - 32f, 40f, text ?? Loc.T("pw.strike.map"), BtnStyle.Danger, text == null, 0.28f))
			{
				Go(Page.Planning);
				Toast.Show(Loc.T("pw.strike"), Loc.T("pw.strike.pick"), Theme.Accent);
			}
		}
		else if (Ui.Button("pw.use." + def.Id, x + 16f, num2, w - 32f, 40f, text ?? Loc.T("pw.use"), BtnStyle.Primary, text == null, 0.32f))
		{
			string text2 = Powers.Use(def.Id, arg);
			if (text2 != null)
			{
				Toast.Show(Loc.T("pw." + def.Id), text2, Theme.Accent);
			}
			else if (def.Id != "stash" && def.Id != "cops")
			{
				Close();
			}
		}
	}

	public void OpenStash(bool anywhere = false)
	{
		wantOpen = true;
		page = Page.Stash;
		stashAnywhere = anywhere;
		stashScroll = (stashInvScroll = 0);
		Ui.ResetFocus();
		Gfx.Sound("SELECT");
	}

	private void DrawStash(float slide)
	{
		if (!stashAnywhere && !gw.Ai.KeeperHere(Game.Player.Character))
		{
			Close();
			return;
		}
		float num = (Gfx.VW - 1360f) / 2f;
		float num2 = 120f + slide;
		Panel(num, num2, 1360f, 840f);
		Gang gang = gw.S.Find(gw.S.MyGangId);
		Gfx.TextFit(Loc.T("keep.title"), num + 34f, num2 + 22f, 900f, 0.72f, Theme.Text, Align.Left, 4);
		Gfx.TextFit(gang?.Name ?? "", num + 34f, num2 + 76f, 700f, 0.32f, (gang != null) ? Col.Rgb(gang.Color) : Theme.Muted);
		Gfx.Text("ПКМ  " + Loc.T("inv.close"), num + 1360f - 34f, num2 + 30f, 0.28f, Theme.Dim, Align.Right);
		string[] array = new string[2]
		{
			Loc.T("keep.tab.stash"),
			Loc.T("keep.tab.deal")
		};
		for (int i = 0; i < array.Length; i++)
		{
			if (Ui.Button("keep.tab." + i, num + 34f + (float)i * 228f, num2 + 112f, 220f, 38f, array[i], (stashTab == i) ? BtnStyle.Primary : BtnStyle.Ghost, enabled: true, 0.28f))
			{
				stashTab = i;
				Ui.ResetFocus();
			}
		}
		float num3 = num2 + 170f;
		List<(string, float, float, float, float)> list = new List<(string, float, float, float, float)>();
		if (stashTab == 0)
		{
			StashPane(num + 34f, num3, 1292f, num2 + 840f - 34f - num3, list);
		}
		else
		{
			DealPane(num + 34f, num3, 1292f, num2 + 840f - 34f - num3);
		}
		foreach (var item in list)
		{
			Icons.Draw(item.Item1, item.Item2, item.Item3, item.Item4, item.Item5);
		}
	}

	private void StashPane(float x, float y, float w, float h, List<(string, float, float, float, float)> icons)
	{
		Stash stash = items.Stash;
		Inventory inv = items.Inv;
		Gfx.Paragraph(Loc.T("keep.note"), x, y, w, 0.28f, Theme.Dim);
		float num = (w - 24f) / 2f;
		float num2 = y + 74f;
		Label(string.Format("{0} ({1})", Loc.T("keep.stash"), stash.TotalItems), x, y + 40f);
		Label(string.Format("{0} ({1})", Loc.T("keep.yours"), inv.TotalItems), x + num + 24f, y + 40f);
		float num3 = h - 74f - 58f;
		int num4 = Math.Max(1, (int)(num3 / 52f));
		List<(ItemDef def, int count)> left = stash.Stacks();
		if (left.Count == 0)
		{
			Gfx.Paragraph(Loc.T("keep.empty"), x, num2 + 6f, num, 0.32f, Theme.Muted);
		}
		Ui.Scroll(ref stashScroll, left.Count, num4, (int i) => "kst." + left[i].def.Id, x, num2, num, (float)num4 * 52f);
		for (int j = 0; j < left.Count; j++)
		{
			(ItemDef def, int count) tuple = left[j];
			ItemDef item = tuple.def;
			int item2 = tuple.count;
			string text = "kst." + item.Id;
			if (j < stashScroll || j >= stashScroll + num4)
			{
				Ui.Ghost(text);
				Ui.Ghost(text + ".all");
				continue;
			}
			float num5 = num2 + (float)(j - stashScroll) * 52f;
			StashRow(item, item2, x, num5, num, 52f, icons);
			if (Ui.Button(text, x + num - 250f, num5 + 6f, 116f, 36f, Loc.T("keep.take1"), BtnStyle.Normal, enabled: true, 0.28f))
			{
				stash.Withdraw(inv, item.Id, 1);
			}
			if (Ui.Button(text + ".all", x + num - 126f, num5 + 6f, 116f, 36f, Loc.T("keep.takeall") + $" ({item2})", BtnStyle.Primary, enabled: true, 0.28f))
			{
				stash.Withdraw(inv, item.Id, item2);
			}
		}
		float num6 = x + num + 24f;
		List<(ItemDef def, int count)> right = inv.Stacks();
		if (right.Count == 0)
		{
			Gfx.Paragraph(Loc.T("trade.nothing"), num6, num2 + 6f, num, 0.32f, Theme.Muted);
		}
		Ui.Scroll(ref stashInvScroll, right.Count, num4, (int i) => "kin." + right[i].def.Id, num6, num2, num, (float)num4 * 52f);
		for (int k = 0; k < right.Count; k++)
		{
			(ItemDef def, int count) tuple2 = right[k];
			ItemDef item3 = tuple2.def;
			int item4 = tuple2.count;
			string text2 = "kin." + item3.Id;
			if (k < stashInvScroll || k >= stashInvScroll + num4)
			{
				Ui.Ghost(text2);
				Ui.Ghost(text2 + ".all");
				continue;
			}
			float num7 = num2 + (float)(k - stashInvScroll) * 52f;
			StashRow(item3, item4, num6, num7, num, 52f, icons);
			if (Ui.Button(text2, num6 + num - 250f, num7 + 6f, 116f, 36f, Loc.T("keep.give1"), BtnStyle.Normal, enabled: true, 0.28f))
			{
				stash.Deposit(inv, item3.Id, 1);
			}
			if (Ui.Button(text2 + ".all", num6 + num - 126f, num7 + 6f, 116f, 36f, Loc.T("keep.giveall") + $" ({item4})", BtnStyle.Primary, enabled: true, 0.28f))
			{
				stash.Deposit(inv, item3.Id, item4);
			}
		}
		float y2 = y + h - 46f;
		if (Ui.Button("keep.takeeverything", x, y2, num, 44f, Loc.T("keep.takeeverything"), BtnStyle.Normal, left.Count > 0, 0.32f))
		{
			int num8 = stash.WithdrawAll(inv);
			Toast.Show(Loc.T("keep.title"), string.Format("{0}: {1}", Loc.T("keep.taken"), num8), Theme.Accent);
		}
		if (Ui.Button("keep.giveeverything", num6, y2, num, 44f, Loc.T("keep.giveeverything"), BtnStyle.Primary, right.Count > 0, 0.32f))
		{
			int num9 = stash.DepositAll(inv);
			Toast.Show(Loc.T("keep.title"), string.Format("{0}: {1}", Loc.T("keep.given"), num9), Theme.Accent);
		}
	}

	private static void StashRow(ItemDef def, int n, float x, float ry, float w, float rowH, List<(string, float, float, float, float)> icons)
	{
		Gfx.Rect(x, ry, w, rowH - 4f, Theme.Surface);
		Gfx.Rect(x, ry, 4f, rowH - 4f, ItemCatalog.Color(def.Rarity));
		icons.Add((def.Id, x + 10f, ry + 4f, 40f, 1f));
		Gfx.TextMid(Gfx.Fit(def.Name, w - 340f, 0.28f), x + 60f, ry + (rowH - 4f) / 2f, 0.28f, ItemCatalog.Color(def.Rarity));
		Gfx.TextMid($"x{n}", x + w - 262f, ry + (rowH - 4f) / 2f, 0.28f, Theme.Muted, Align.Right);
	}

	private void DealPane(float x, float y, float w, float h)
	{
		Shipments ships = Ships;
		if (ships == null)
		{
			return;
		}
		int contrabandUnits = ships.ContrabandUnits;
		int loadValue = ships.LoadValue;
		int loadUnits = ships.LoadUnits;
		float num = y;
		num += Gfx.Paragraph(Loc.T("deal.desc"), x, num, w, 0.28f, Theme.Muted) + 16f;
		bool flag = contrabandUnits >= 101;
		Gfx.Text(string.Format("{0}: {1} {2}", Loc.T("deal.have"), contrabandUnits, Loc.T("deal.units")), x, num, 0.32f, flag ? Theme.Text : Theme.Accent);
		num += 40f;
		if (flag)
		{
			Gfx.Text(string.Format("{0}: {1} / {2} {3}  (${4:N0})", Loc.T("deal.load"), loadUnits, 600, Loc.T("deal.units"), loadValue), x, num, 0.32f, Theme.Text);
			num += 36f;
		}
		if (!flag)
		{
			Gfx.Text(Loc.T("deal.need"), x, num, 0.32f, Theme.Accent);
			return;
		}
		string text = Loc.T("deal.truck." + Shipments.TruckFor(loadUnits));
		Gfx.Text(string.Format("{0}: {1}    {2}: {3}", Loc.T("deal.vehicle"), text, Loc.T("deal.chasers"), Shipments.ChasersFor(loadUnits)), x, num, 0.32f, Theme.Text);
		num += 36f;
		Gfx.Text(string.Format("{0}: ${1:N0}  ({2} ${3:N0})", Loc.T("deal.pay"), Shipments.Payout(loadValue), Loc.T("deal.instead"), loadValue), x, num, 0.32f, new Col(110, 210, 120));
		num += 56f;
		if (ships.DealActive)
		{
			Gfx.Text(Loc.T("deal.busy"), x, num, 0.32f, Theme.Accent);
			return;
		}
		Label(Loc.T("deal.pick"), x, num);
		num += 34f;
		float num2 = (w - 48f) / 4f;
		for (int i = 0; i < Traders.All.Length; i++)
		{
			TraderDef traderDef = Traders.All[i];
			float num3 = x + (float)i * (num2 + 16f);
			string text2 = ships.CantDeal(traderDef);
			Gfx.Rect(num3, num, num2, 150f, Theme.Surface);
			Gfx.Text(Gfx.Fit(traderDef.Name, num2 - 24f, 0.32f), num3 + 12f, num + 14f, 0.32f, Theme.Text);
			Gfx.Text(string.Format("{0}: {1:0}%", Loc.T("trade.relations"), items.Traders.Rep(traderDef.Id)), num3 + 12f, num + 50f, 0.28f, Theme.Muted);
			if (Ui.Button("deal.go." + traderDef.Id, num3 + 12f, num + 92f, num2 - 24f, 44f, text2 ?? Loc.T("deal.go"), BtnStyle.Danger, text2 == null, 0.28f))
			{
				string text3 = ships.StartDeal(traderDef);
				if (text3 != null)
				{
					Toast.Show(Loc.T("deal.title"), text3, Theme.Accent);
				}
				else
				{
					Close();
				}
			}
		}
	}

	public void OpenTrade()
	{
		wantOpen = true;
		page = Page.Trade;
		inventoryDirect = true;
		tradeTab = 0;
		tradeScroll = 0;
		haggle = 0;
		Ui.ResetFocus();
		Gfx.Sound("SELECT");
	}

	private void TraderCards(float x, float y, float w, float h, List<(string, float, float, float, float)> icons)
	{
		Traders traders = items.Traders;
		Tutorial.Saw("traders");
		float num = (w - 48f) / 4f;
		float num2 = Math.Min(h, 430f);
		for (int i = 0; i < Traders.All.Length; i++)
		{
			TraderDef traderDef = Traders.All[i];
			float num3 = x + (float)i * (num + 16f);
			Gfx.Rect(num3, y, num, num2, Theme.Surface);
			bool flag = traders.Current == traderDef;
			Gfx.Rect(num3, y, num, 4f, flag ? new Col(80, 200, 100) : Theme.Accent.WithAlpha(150));
			float num4 = Math.Min(140f, num - 40f);
			float num5 = num3 + (num - num4) / 2f;
			float num6 = y + 18f;
			Gfx.Rect(num5, num6, num4, num4, new Col(18, 21, 28));
			string text = Portraits.Get(traderDef.Id, traderDef.Model);
			if (text != null)
			{
				Gfx.Sprite(text, text, num5, num6, num4, num4);
			}
			else
			{
				Gfx.TextMid("?", num5 + num4 / 2f, num6 + num4 / 2f, 0.8f, Theme.Dim, Align.Center, 4);
			}
			float num7 = num6 + num4 + 12f;
			num7 += Gfx.Paragraph(traderDef.Name, num3 + 14f, num7, num - 28f, 0.42f, Theme.Text, 4) + 6f;
			float num8 = traders.Rep(traderDef.Id);
			Gfx.Text(string.Format("{0}: {1:0}%", Loc.T("trade.relations"), num8), num3 + 14f, num7, 0.28f, Theme.Muted);
			num7 += 22f;
			RepBar(num3 + 14f, num7, num - 28f, num8);
			num7 += 20f;
			Gfx.Text(string.Format("{0}: ${1:N0}", Loc.T("trade.volume"), traders.Volume(traderDef.Id)), num3 + 14f, num7, 0.28f, Theme.Muted);
			num7 += 24f;
			Gfx.Paragraph(Loc.T("trade.weapons") + ": " + (traders.CanBuyWeapons(traderDef.Id) ? Loc.T("trade.open") : (gw.S.TraderWeaponRep + "%")) + "   " + Loc.T("trade.vehicles") + ": " + (traders.CanBuyVehicles(traderDef.Id) ? Loc.T("trade.open") : (gw.S.TraderVehicleRep + "%")), num3 + 14f, num7, num - 28f, 0.28f, Theme.Dim);
			string text2 = traders.CantCall(traderDef);
			string label = (flag ? Loc.T("trade.onway") : (text2 ?? Loc.T("trade.call")));
			if (Ui.Button("trader.call." + traderDef.Id, num3 + 14f, y + num2 - 54f, num - 28f, 40f, label, (!flag && text2 == null) ? BtnStyle.Primary : BtnStyle.Normal, !flag && text2 == null, 0.28f))
			{
				traders.Call(traderDef);
				Close();
			}
		}
	}

	private static void RepBar(float x, float y, float w, float rep)
	{
		Gfx.Rect(x, y, w, 8f, Theme.Off);
		Gfx.Rect(x, y, w * rep / 100f, 8f, (rep >= 90f) ? new Col(255, 140, 30) : ((rep >= 50f) ? new Col(80, 200, 100) : new Col(160, 166, 178)));
		Gfx.Rect(x + w * 0.5f - 1f, y - 3f, 2f, 14f, Theme.Text.WithAlpha(160));
		Gfx.Rect(x + w * 0.9f - 1f, y - 3f, 2f, 14f, Theme.Text.WithAlpha(160));
	}

	private void DrawTrade(float slide)
	{
		Traders tr = items.Traders;
		TraderDef current = tr.Current;
		if (current == null || tr.State != TraderState.Here)
		{
			Close();
			return;
		}
		float num = (Gfx.VW - 1320f) / 2f;
		float num2 = 100f + slide;
		Panel(num, num2, 1320f, 880f);
		List<(string, float, float, float, float)> list = new List<(string, float, float, float, float)>();
		float num3 = 96f;
		Gfx.Rect(num + 34f, num2 + 26f, num3, num3, new Col(18, 21, 28));
		string text = (tr.Remote ? null : Portraits.Get(current.Id, current.Model));
		if (text != null)
		{
			Gfx.Sprite(text, text, num + 34f, num2 + 26f, num3, num3);
		}
		Gfx.TextFit(current.Name, num + 34f + num3 + 20f, num2 + 22f, 760f, 0.72f, Theme.Text, Align.Left, 4);
		float num4 = tr.Rep(current.Id);
		Gfx.Text(string.Format("{0}: {1:0.0}%   {2}: ${3:N0}", Loc.T("trade.relations"), num4, Loc.T("trade.volume"), tr.Volume(current.Id)), num + 34f + num3 + 22f, num2 + 76f, 0.28f, Theme.Muted);
		RepBar(num + 34f + num3 + 22f, num2 + 104f, 360f, num4);
		Gfx.Text($"${Wallet.Money:N0}", num + 1320f - 34f, num2 + 30f, 0.6f, new Col(110, 210, 120), Align.Right, 4);
		Gfx.Text("ПКМ  " + Loc.T("inv.close"), num + 1320f - 34f, num2 + 84f, 0.28f, Theme.Dim, Align.Right);
		string[] array = new string[4]
		{
			Loc.T("trade.sell"),
			Loc.T("trade.buyrp"),
			Loc.T("trade.weapons"),
			Loc.T("trade.vehicles")
		};
		bool[] array2 = new bool[4]
		{
			true,
			!tr.Remote,
			!tr.Remote && tr.CanBuyWeapons(current.Id),
			!tr.Remote && tr.CanBuyVehicles(current.Id)
		};
		if (tr.Remote)
		{
			tradeTab = 0;
		}
		float num5 = num2 + 140f;
		float num6 = 200f;
		for (int i = 0; i < array.Length; i++)
		{
			string label = ((array2[i] || tr.Remote) ? array[i] : $"{array[i]}  ({((i == 2) ? gw.S.TraderWeaponRep : gw.S.TraderVehicleRep)}%)");
			if (Ui.Button("trade.tab." + i, num + 34f + (float)i * (num6 + 8f), num5, num6, 38f, label, (tradeTab == i) ? BtnStyle.Primary : BtnStyle.Ghost, array2[i], 0.28f))
			{
				tradeTab = i;
				tradeScroll = 0;
				tradeSelected = null;
			}
		}
		float num7 = num5 + 54f;
		float h = num2 + 880f - 34f - num7;
		switch (tradeTab)
		{
		case 0:
			SellTab(num + 34f, num7, 1252f, h, list);
			break;
		case 1:
			BuyRpTab(num + 34f, num7, 1252f, h, list);
			break;
		case 2:
			BuyList(num + 34f, num7, 1252f, h, (from r in tr.WeaponsOf(current.Id).Select(delegate(WeaponHash wp)
				{
					uint num8 = (uint)wp;
					return ((string, string, int, string, Func<string>))("w" + num8, Traders.WeaponName(wp), Function_HasWeapon(wp) ? Math.Max(50, Traders.WeaponPrice(wp) / 5) : Traders.WeaponPrice(wp), Function_HasWeapon(wp) ? Loc.T("trade.ammo") : Loc.T("trade.buy"), () => tr.BuyWeapon(wp));
				})
				orderby r.Item3
				select r).ToList());
			break;
		case 3:
			VehicleTab(num + 34f, num7, 1252f, h);
			break;
		}
		foreach (var item in list)
		{
			Icons.Draw(item.Item1, item.Item2, item.Item3, item.Item4, item.Item5);
		}
	}

	private static bool Function_HasWeapon(WeaponHash w)
	{
		return Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, Game.Player.Character, w, false);
	}

	private void SellTab(float x, float y, float w, float h, List<(string, float, float, float, float)> icons)
	{
		Traders traders = items.Traders;
		List<(ItemDef def, int count)> stacks = items.Inv.Stacks();
		float num = w - 420f - 24f;
		if (stacks.Count == 0)
		{
			Gfx.Paragraph(Loc.T("trade.nothing"), x, y + 10f, num, 0.32f, Theme.Muted);
			return;
		}
		int num2 = Math.Max(1, (int)(h / 52f));
		Ui.Scroll(ref tradeScroll, stacks.Count, num2, (int i) => "sell." + stacks[i].def.Id, x, y, num, (float)num2 * 52f);
		for (int j = 0; j < stacks.Count; j++)
		{
			(ItemDef def, int count) tuple = stacks[j];
			ItemDef item = tuple.def;
			int item2 = tuple.count;
			string text = "sell." + item.Id;
			if (j < tradeScroll || j >= tradeScroll + num2)
			{
				Ui.Ghost(text);
				continue;
			}
			float num3 = y + (float)(j - tradeScroll) * 52f;
			bool flag = Ui.Reg(text, x, num3, num, 48f);
			bool flag2 = tradeSelected == item.Id;
			float t = Ui.Anim(text, (Ui.Focused(text) || flag || flag2) ? 1f : 0f);
			Col c = ItemCatalog.Color(item.Rarity);
			Gfx.Rect(x, num3, num, 48f, Col.Lerp(Theme.Surface, Theme.SurfaceHi, t));
			Gfx.Rect(x, num3, 4f, 48f, c);
			icons.Add((item.Id, x + 12f, num3 + 4f, 40f, 1f));
			Gfx.TextMid(Gfx.Fit(item.Name, num - 260f, 0.32f), x + 62f, num3 + 24f, 0.32f, c);
			Gfx.TextMid($"x{item2}", x + num - 150f, num3 + 24f, 0.32f, Theme.Muted, Align.Right);
			Gfx.TextMid($"${item.Price:N0}", x + num - 14f, num3 + 24f, 0.32f, new Col(110, 210, 120), Align.Right);
			if (Ui.Activated(text, flag))
			{
				tradeSelected = item.Id;
				haggle = 0;
				Gfx.Sound("NAV_UP_DOWN");
			}
		}
		float num4 = x + w - 420f;
		Gfx.Rect(num4, y, 420f, h, Theme.Surface);
		ItemDef itemDef = ItemCatalog.Get(tradeSelected);
		int num5 = ((itemDef != null) ? items.Inv.Count(itemDef.Id) : 0);
		if (itemDef == null || num5 == 0)
		{
			Gfx.Paragraph(Loc.T("trade.pick"), num4 + 20f, y + 20f, 380f, 0.32f, Theme.Muted);
			BulkButton(num4 + 20f, y + h - 60f, 380f, 1f + (float)haggle / 100f);
			return;
		}
		Col c2 = ItemCatalog.Color(itemDef.Rarity);
		icons.Add((itemDef.Id, num4 + 155f, y + 18f, 110f, 1f));
		float num6 = y + 140f;
		num6 += Gfx.Paragraph(itemDef.Name, num4 + 20f, num6, 380f, 0.5f, c2, 4) + 8f;
		Gfx.Text(string.Format("{0}: ${1:N0}   {2}: {3}", Loc.T("trade.base"), itemDef.Price, Loc.T("inv.count"), num5), num4 + 20f, num6, 0.28f, Theme.Muted);
		num6 += 40f;
		int traderHaggleMax = gw.S.TraderHaggleMax;
		Label(Loc.T("trade.haggle"), num4 + 20f, num6);
		num6 += 26f;
		Ui.Slider("trade.haggle", num4 + 20f, num6, 380f, 22f, ref haggle, -traderHaggleMax, traderHaggleMax, (haggle >= 0) ? Theme.Accent : new Col(80, 200, 100));
		num6 += 32f;
		string arg = ((haggle <= 0) ? Loc.T("trade.always") : string.Format("{0} {1}%", Loc.T("trade.chance"), Math.Round((1.0 - (double)haggle / (double)Math.Max(1, traderHaggleMax) * 0.85) * 100.0)));
		Gfx.Text(string.Format("{0}{1}%   {2}", (haggle > 0) ? "+" : "", haggle, arg), num4 + 20f, num6, 0.28f, (haggle > 0) ? Theme.Accent : new Col(80, 200, 100));
		num6 += 24f;
		if (haggle > 0)
		{
			Gfx.Paragraph(Loc.T("trade.risk"), num4 + 20f, num6, 380f, 0.28f, Theme.Dim);
		}
		else if (haggle < 0)
		{
			Gfx.Paragraph(Loc.T("trade.discount"), num4 + 20f, num6, 380f, 0.28f, Theme.Dim);
		}
		float num7 = 1f + (float)haggle / 100f;
		int num8 = (int)Math.Round((float)itemDef.Price * num7);
		int num9 = traders.MassSellCount(itemDef);
		float num10 = y + h - 164f;
		if (Ui.Button("trade.sell1", num4 + 20f, num10, 380f, 44f, string.Format("{0}  ${1:N0}", Loc.T("trade.sell1"), num8), BtnStyle.Primary, enabled: true, 0.32f))
		{
			DoSell(itemDef, 1);
		}
		string label = ((num9 > 0) ? string.Format("{0} ({1})  ${2:N0}", Loc.T("trade.sellall"), num9, (int)Math.Round((float)(itemDef.Price * num9) * num7)) : Loc.T("trade.keepone"));
		if (Ui.Button("trade.sellall", num4 + 20f, num10 + 52f, 380f, 44f, label, BtnStyle.Normal, num9 > 0, 0.32f))
		{
			DoSell(itemDef, num9);
		}
		BulkButton(num4 + 20f, num10 + 104f, 380f, num7);
	}

	private void BulkButton(float x, float y, float w, float k)
	{
		List<(ItemDef def, int count)> source = items.Traders.BulkLot();
		int num = source.Sum(((ItemDef def, int count) l) => l.count);
		int num2 = (int)Math.Round((float)source.Sum(((ItemDef def, int count) l) => l.def.Price * l.count) * k);
		if (Ui.Button("trade.bulk", x, y, w, 44f, (num > 0) ? string.Format("{0} ({1})  ${2:N0}", Loc.T("trade.bulk"), num, num2) : Loc.T("trade.bulk"), BtnStyle.Danger, num > 0, 0.32f))
		{
			bool provoked;
			int earned;
			string text = items.Traders.SellAll((float)haggle / 100f, out provoked, out earned);
			if (provoked)
			{
				Close();
				return;
			}
			if (text != null)
			{
				Toast.Show(Loc.T("trade.bulk"), text, Theme.Accent);
				return;
			}
			Gfx.Sound("PURCHASE", "HUD_LIQUOR_STORE_SOUNDSET");
			Toast.Show(Loc.T("trade.bulk"), $"+${earned:N0}", new Col(80, 200, 100));
		}
	}

	private void DoSell(ItemDef d, int count)
	{
		bool provoked;
		string text = items.Traders.Sell(d, count, (float)haggle / 100f, out provoked);
		if (provoked)
		{
			Close();
		}
		else if (text != null)
		{
			Toast.Show(d.Name, text, Theme.Accent);
		}
		else
		{
			Gfx.Sound("PURCHASE", "HUD_LIQUOR_STORE_SOUNDSET");
		}
	}

	private void BuyRpTab(float x, float y, float w, float h, List<(string, float, float, float, float)> icons)
	{
		List<(string, string, int, string, Func<string>)> list = (from d in ItemCatalog.All
			where d.Category == ItemCategory.Rp
			select ((string, string Name, int, string, Func<string>))("rp." + d.Id, Name: d.Name, Traders.RpBuyPrice(d), Loc.T("trade.buy"), () => items.Traders.BuyRp(d))).ToList();
		List<string> list2 = (from d in ItemCatalog.All
			where d.Category == ItemCategory.Rp
			select d.Id).ToList();
		int can = gw.S.SprayCanPrice;
		list.Insert(0, ("can5", string.Format("{0} x5  ({1}: {2})", Loc.T("gr.can"), Loc.T("gr.have"), gw.Graffiti.Cans), can * 9 / 2, Loc.T("trade.buy"), () => BuyCans(5, can * 9 / 2)));
		list.Insert(0, ("can1", string.Format("{0}  ({1}: {2})", Loc.T("gr.can"), Loc.T("gr.have"), gw.Graffiti.Cans), can, Loc.T("trade.buy"), () => BuyCans(1, can)));
		list2.Insert(0, "spray_paint");
		list2.Insert(0, "spray_paint");
		BuyList(x, y, w, h, list, list2, icons);
	}

	private string BuyCans(int n, int price)
	{
		if (Wallet.Money < price)
		{
			return Loc.T("trade.nomoney");
		}
		Wallet.Money -= price;
		gw.Graffiti.AddCans(n);
		return null;
	}

	private void VehicleTab(float x, float y, float w, float h)
	{
		Traders tr = items.Traders;
		List<VehicleHash> source = tr.VehiclesOf(tr.Current.Id);
		List<VehicleClass> classes = (from c in source.Select(Traders.ClassOf).Distinct()
			orderby c
			select c).ToList();
		if (classes.Count == 0)
		{
			return;
		}
		vehicleClassIndex = Math.Max(0, Math.Min(classes.Count - 1, vehicleClassIndex));
		int num = Ui.Selector("trade.vclass", x, y, 420f, 40f, $"{Game.GetLocalizedString(Vehicle.GetClassDisplayName(classes[vehicleClassIndex]))}  ({source.Count((VehicleHash v) => Traders.ClassOf(v) == classes[vehicleClassIndex])})");
		if (num != 0)
		{
			vehicleClassIndex = (vehicleClassIndex + num + classes.Count) % classes.Count;
			tradeScroll = 0;
		}
		VehicleClass cls = classes[vehicleClassIndex];
		List<(string, string, int, string, Func<string>)> rows = (from r in source.Where((VehicleHash v) => Traders.ClassOf(v) == cls).Select(delegate(VehicleHash v)
			{
				uint num2 = (uint)v;
				return ((string, string, int, string, Func<string>))("v" + num2, Traders.VehicleName(v), Traders.VehiclePrice(v), Loc.T("trade.buy"), () => tr.BuyVehicle(v));
			})
			orderby r.Item3
			select r).ToList();
		BuyList(x, y + 52f, w, h - 52f, rows);
	}

	private void BuyList(float x, float y, float w, float h, List<(string id, string name, int price, string action, Func<string> buy)> rows, List<string> iconIds = null, List<(string, float, float, float, float)> icons = null)
	{
		int num = Math.Max(1, (int)(h / 48f));
		Ui.Scroll(ref tradeScroll, rows.Count, num, (int i) => "buy." + rows[i].id, x, y, w, (float)num * 48f);
		int money = Wallet.Money;
		for (int j = 0; j < rows.Count; j++)
		{
			(string, string, int, string, Func<string>) tuple = rows[j];
			if (j < tradeScroll || j >= tradeScroll + num)
			{
				Ui.Ghost("buy." + tuple.Item1);
				continue;
			}
			float num2 = y + (float)(j - tradeScroll) * 48f;
			Gfx.Rect(x, num2, w, 44f, Theme.Surface);
			float x2 = x + 16f;
			if (iconIds != null && icons != null)
			{
				icons.Add((iconIds[j], x + 8f, num2 + 4f, 36f, 1f));
				x2 = x + 56f;
			}
			Gfx.TextMid(Gfx.Fit(tuple.Item2, w - 420f, 0.32f), x2, num2 + 22f, 0.32f, Theme.Text);
			bool flag = money >= tuple.Item3;
			Gfx.TextMid($"${tuple.Item3:N0}", x + w - 200f, num2 + 22f, 0.32f, flag ? new Col(110, 210, 120) : Theme.Accent, Align.Right);
			if (Ui.Button("buy." + tuple.Item1, x + w - 180f, num2 + 4f, 170f, 36f, tuple.Item4, BtnStyle.Primary, flag, 0.28f))
			{
				string text = tuple.Item5();
				if (text != null)
				{
					Toast.Show(tuple.Item2, text, Theme.Accent);
					continue;
				}
				Gfx.Sound("PURCHASE", "HUD_LIQUOR_STORE_SOUNDSET");
				Toast.Show(Loc.T("trade.bought"), tuple.Item2, new Col(80, 200, 100));
			}
		}
	}
}
