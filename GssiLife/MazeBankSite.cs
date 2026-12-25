using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class MazeBankSite
{
	private enum Kind
	{
		Clubhouse = 1,
		Bunker = 2,
		Hangar = 3,
		Facility = 4,
		Nightclub = 5,
		Arcade = 6,
		AutoShop = 7,
		Salvage = 8,
		Bail = 9,
		Garment = 10,
		SmallBiz = 11,
		FieldHangar = 12,
		Office = 20
	}

	private sealed class Listing
	{
		internal PropertyOffer Offer;

		internal MazeBankData.Listing Data;

		internal Kind Kind;

		internal int Key;

		internal int Slot;

		internal Vector3 Pos;

		internal bool Owned;

		internal long Price;
	}

	private enum Stage
	{
		None,
		LoadingMovie,
		LoadingSite,
		Ready
	}

	private static readonly string[] SmallBizCategory = new string[3] { "carwash", "higgins_helitours", "smoke_on_the_water" };

	private Scaleform movie;

	private Scaleform fonts;

	private Stage stage;

	private int stageUntil;

	private PlayerState state;

	private Func<PropertyOffer, PurchaseOptions, PurchaseQuote> quote;

	private Action<PropertyOffer, PurchaseOptions> purchase;

	private Action fallback;

	private readonly List<Listing> listings = new List<Listing>();

	private int site = -1;

	private string startUrl = "FORECLOSURES_MAZE_D_BANK_COM";

	private int expectedSite = 28;

	private int loadStartedAt;

	private bool containerGone;

	private static readonly HashSet<int> ShopSites = new HashSet<int> { 10, 11, 12, 13, 14, 15, 16, 26, 29 };

	internal Action OpenOwnSite;

	internal Action OpenStoryInternet;

	internal Action Save;

	private static readonly Type ShopType = Type.GetType("GssiLife.OnlineShopSites");

	private static bool ShopHandles(int websiteId)
	{
		return websiteId > 0 && ShopCall("Handles", websiteId) is bool b && b;
	}

	private static object ShopCall(string name, params object[] args)
	{
		if (ShopType == null)
		{
			return null;
		}
		try
		{
			foreach (System.Reflection.MethodInfo m in ShopType.GetMethods(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
			{
				if (m.Name == name && m.GetParameters().Length == args.Length)
				{
					return m.Invoke(null, args);
				}
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("mazebank: OnlineShopSites." + name + " failed: " + (ex.InnerException ?? ex).Message);
		}
		return null;
	}

	private int page = -1;

	private int prevPage = -1;

	private int selection = -1;

	private int selHandle = -1;

	private float lastMx = -1f;

	private float lastMy = -1f;

	private float scroll;

	private int lastFlag13;

	private bool mouseDown;

	private string newOrgName = "";

	private string newClubName = "";
	private const long ClubNamePrice = 50000L;

	private string pendingGo;

	private int pendingAt;

	private bool filledOnce;

	private bool onlineSkin;

	private bool initialised;

	private int siteDynHandle = -1;

	private int settleFrames;

	private int settleUntil;

	private int curSite = -1;

	private int prevSite = -1;

	internal static Func<bool> OpenDynasty8;

	internal bool Active => stage != Stage.None;

	internal void Open(PlayerState player, Func<PropertyOffer, PurchaseOptions, PurchaseQuote> pricing, Action<PropertyOffer, PurchaseOptions> buy, Action onFail)
	{
		Open(player, pricing, buy, onFail, "FORECLOSURES_MAZE_D_BANK_COM");
	}

	internal void Open(PlayerState player, Func<PropertyOffer, PurchaseOptions, PurchaseQuote> pricing, Action<PropertyOffer, PurchaseOptions> buy, Action onFail, string url)
	{
		if (Active)
		{
			return;
		}
		state = player;
		quote = pricing;
		purchase = buy;
		fallback = onFail;
		site = -1;
		page = -1;
		prevPage = -1;
		selection = -1;
		selHandle = -1;
		lastMx = -1f;
		lastMy = -1f;
		scroll = 0f;
		pendingGo = null;
		filledOnce = false;
		initialised = false;
		containerGone = false;
		onlineSkin = false;
		siteDynHandle = -1;
		settleFrames = 0;
		curSite = -1;
		prevSite = -1;
		ShopCall("Reset");
		startUrl = url;
		expectedSite = url.StartsWith("FORECLOSURES") ? 28 : (url.StartsWith("WWW_EYEFIND") ? 2 : (url.StartsWith("WWW_DYNASTY8EXECUTIVE") ? 27 : -1));
		fonts = new Scaleform("font_lib_web");
		movie = new Scaleform("web_browser");
		stage = Stage.LoadingMovie;
		stageUntil = Game.GameTime + 5000;
		Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "ATM_WINDOW", "HUD_FRONTEND_DEFAULT_SOUNDSET", true);
		GssiLog.Write("mazebank: open " + url);
	}

	private int pauseBlockUntil;

	private static void BlockPause()
	{
		Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 199, true);
		Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 200, true);
		Function.Call(Hash.DISABLE_CONTROL_ACTION, 2, 199, true);
		Function.Call(Hash.DISABLE_CONTROL_ACTION, 2, 200, true);
		Function.Call((Hash)0x6D3465A73092F0E6UL);
	}

	internal void Tick()
	{
		if (!Active)
		{
			if (Game.GameTime < pauseBlockUntil)
			{
				BlockPause();
			}
			return;
		}
		BlockPause();
		Ped ped = Game.Player.Character;
		if (ped == null || !ped.Exists() || ped.IsDead)
		{
			Close();
			return;
		}
		Game.DisableAllControlsThisFrame();
		Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);

		if (stage == Stage.LoadingMovie)
		{
			TickLoadMovie();
			return;
		}
		Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 1);
		ScreenFade.Draw(movie);
		if (Pressed(200))
		{
			GssiLog.Write("mazebank: closed by Esc");
			Close();
			return;
		}
		if (stage == Stage.LoadingSite)
		{
			TickLoadSite();
			return;
		}
		if (pendingGo != null && Game.GameTime >= pendingAt)
		{
			Go(pendingGo);
			GssiLog.Write("mazebank: go " + pendingGo);
			pendingGo = null;
		}
		if (!Function.Call<bool>(Hash.HAS_SCALEFORM_CONTAINER_MOVIE_LOADED_INTO_PARENT, movie.Handle))
		{
			containerGone = true;
			return;
		}
		if (containerGone)
		{

			containerGone = false;
			Call("INITIALISE_WEBSITE");
			siteDynHandle = -1;
			if (Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie.Handle, "IS_SITE_DYNAMIC"))
			{
				siteDynHandle = Function.Call<int>(Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE);
			}
			Call("SHOW_CURSOR", true);
			settleFrames = 10;
			settleUntil = Game.GameTime + 6000;
			selHandle = -1;
			site = -1;
			page = -1;
			ShopCall("Reset");
			GssiLog.Write("mazebank: new site container loaded");
		}
		if (settleFrames > 0)
		{
			SendMouse();
			if (siteDynHandle >= 0 && Game.GameTime < settleUntil && !Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, siteDynHandle))
			{
				return;
			}
			siteDynHandle = -1;
			settleFrames--;
			return;
		}

		if (site == 28 && page >= 1 && page <= 2 && stage == Stage.Ready)
		{
			int grp = MazeBankAllWindow.SiteBar();
			if (grp >= 1)
			{
				PlayerState st = state;
				GssiLog.Write("mazebank all: site bar -> group " + grp);
				Close();
				MazeBankAllWindow.Open(grp, st);
				return;
			}
			if (grp == 0)
			{
				SendMouse();
				PollPage();
				return;
			}
		}
		ForwardInput();
		if (!Active)
		{
			return;
		}
		PollSelection();
		if (!Active)
		{
			return;
		}
		PollPage();

		if (Active && site > 0 && OnlineShopSites.Handles(site))
		{
			OnlineShopSites.Tick(movie.Handle, state);
		}
	}

	private void OnSite()
	{
		if (SkinForSite())
		{
			return;
		}
		switch (site)
		{
		case 2:
			FillEyefind();
			break;
		case 27:
			BuildListings();
			FillD8();
			break;
		case 28:
			BuildListings();
			Fill();
			break;
		case 31:

			PrixSite.Fill(movie.Handle, site, Function.Call<int>(Hash.GET_CURRENT_WEBPAGE_ID), state, Save);
			break;
		default:
			if (ShopHandles(site))
			{
				ShopCall("Fill", movie.Handle, site, Function.Call<int>(Hash.GET_CURRENT_WEBPAGE_ID), state);
				GssiLog.Write("mazebank: shop site " + site + " filled by OnlineShopSites");
			}
			else if (ShopSites.Contains(site) && OpenStoryInternet != null)
			{

				GssiLog.Write("mazebank: shop site " + site + " -> story internet");
				GTA.UI.Notification.PostTicker("Магазин открыт в интернете игры — выберите сайт в закладках ещё раз.", isImportant: false);
				Action story = OpenStoryInternet;
				Close();
				story();
			}
			break;
		}
	}

	private static float StorySkin()
	{
		int model = Game.Player.Character.Model.Hash;
		if (model == Function.Call<int>(Hash.GET_HASH_KEY, "player_zero"))
		{
			return 0f;
		}
		if (model == Function.Call<int>(Hash.GET_HASH_KEY, "player_two"))
		{
			return 3f;
		}
		return 2f;
	}

	private void SetSkin(bool online)
	{
		onlineSkin = online;
		Call("SET_GEN9", online);
		Call("SET_BROWSER_SKIN", online ? 1f : StorySkin());
		GssiLog.Write("mazebank: browser skin " + (online ? "online (1, gen9)" : ("story (" + StorySkin() + ")")));
	}

	private bool SkinForSite()
	{
		if (!onlineSkin)
		{
			SetSkin(true);
		}
		if (site == 21)
		{

			if (prevSite == 28)
			{
				GssiLog.Write("mazebank: back through bank site 21");
				Call("GO_BACK");
			}
			else
			{
				GssiLog.Write("mazebank: bank site 21 -> FORECLOSURES_MAZE_D_BANK_COM");
				Go("FORECLOSURES_MAZE_D_BANK_COM");
			}

			return true;
		}
		if (site == 18)
		{

			Func<bool> d8 = OpenDynasty8;
			Action own = OpenOwnSite;
			if (d8 == null && own == null)
			{
				GssiLog.Write("mazebank: dynasty8 site 18 — no handler, back");
				GTA.UI.Notification.PostTicker("Dynasty 8: откройте F3 → «Интернет».", isImportant: false);
				Call("GO_BACK");
				return true;
			}
			GssiLog.Write("mazebank: dynasty8 site 18 -> " + (d8 != null ? "Dynasty8Site" : "own page"));
			Close();
			bool opened = false;
			try
			{
				opened = d8 != null && d8();
			}
			catch (Exception ex)
			{
				GssiLog.Write("mazebank: dynasty8 open failed: " + ex.Message);
			}
			if (!opened)
			{
				if (d8 != null)
				{
					GTA.UI.Notification.PostTicker("Dynasty 8: включите «Недвижимость» в F3 → «Дополнительно» (или выйдите из дома). Открыта страница недвижимости GSSI.", isImportant: false);
				}
				own?.Invoke();
			}
			return true;
		}
		return false;
	}

	private static int WeatherHash(string name)
	{
		return Function.Call<int>(Hash.GET_HASH_KEY, name);
	}

	private void FillEyefind()
	{

		int wh = Function.Call<int>(Hash.GET_NEXT_WEATHER_TYPE_HASH_NAME);
		int weather = 1;
		if (wh == WeatherHash("CLOUDS"))
		{
			weather = 2;
		}
		else if (wh == WeatherHash("OVERCAST") || wh == WeatherHash("SMOG") || wh == WeatherHash("CLOUDY"))
		{
			weather = 3;
		}
		else if (wh == WeatherHash("RAIN"))
		{
			weather = 4;
		}
		else if (wh == WeatherHash("THUNDER"))
		{
			weather = 6;
		}
		else if (wh == WeatherHash("SNOW"))
		{
			weather = 7;
		}
		if (Begin("SET_DATA_SLOT"))
		{
			I(0);
			I(weather);
			End();
		}
		Vector3 pos = Game.Player.Character.Position;
		string zone = Function.Call<string>(Hash.GET_NAME_OF_ZONE, pos.X, pos.Y, pos.Z);
		if (Begin("SET_DATA_SLOT"))
		{
			I(2);
			Text(zone, zone);
			End();
		}
		string[] days = new string[7] { "BS_PH_SU", "BS_PH_M", "BS_PH_TU", "BS_PH_W", "BS_PH_TH", "BS_PH_F", "BS_PH_SA" };
		int day = Function.Call<int>(Hash.GET_CLOCK_DAY_OF_WEEK);
		if (Begin("SET_DATA_SLOT"))
		{
			I(3);
			Text(days[Math.Max(0, Math.Min(6, day))], "");
			End();
		}
		Call("UPDATE_TEXT");
		GssiLog.Write("mazebank: eyefind filled");
	}

	private void TickLoadMovie()
	{
		if (movie.IsLoaded && fonts.IsLoaded)
		{

			Call("SET_WIDESCREEN", Function.Call<bool>(Hash.GET_IS_WIDESCREEN));
			SetSkin(true);
			Go(startUrl);
			stage = Stage.LoadingSite;
			stageUntil = Game.GameTime + 15000;
			loadStartedAt = Game.GameTime;
			GssiLog.Write("mazebank: web_browser loaded, going to " + startUrl);
		}
		else if (Game.GameTime > stageUntil)
		{
			Fail("web_browser not loaded");
		}
	}

	private void TickLoadSite()
	{
		if (!initialised && Function.Call<bool>(Hash.HAS_SCALEFORM_CONTAINER_MOVIE_LOADED_INTO_PARENT, movie.Handle))
		{
			Call("INITIALISE_WEBSITE");
			Call("IS_SITE_DYNAMIC");
			Call("SHOW_CURSOR", true);
			initialised = true;
			GssiLog.Write("mazebank: container loaded, website id " + Function.Call<int>(Hash.GET_CURRENT_WEBSITE_ID));
		}

		int id = Function.Call<int>(Hash.GET_CURRENT_WEBSITE_ID);
		if (initialised && id > 0 && (id == expectedSite || expectedSite < 0 || Game.GameTime - loadStartedAt > 4000))
		{
			stage = Stage.Ready;
			site = id;
			GssiLog.Write("mazebank: site " + id + " ready, page " + Function.Call<int>(Hash.GET_CURRENT_WEBPAGE_ID));
			OnSite();
		}
		else if (Game.GameTime > stageUntil)
		{
			Fail(startUrl + " not loaded");
		}
	}

	private void Fail(string why)
	{
		GssiLog.Write("mazebank: " + why + " — opening our own page");
		Action f = fallback;
		Close();
		f?.Invoke();
	}

	private void ForwardInput()
	{
		if (TextInput.Active)
		{
			return;
		}
		SendMouse();

		if (Held(187) || Held(207) || Pressed(207) || Pressed(187))
		{
			scroll = 200f;
		}
		else if (Held(188) || Held(208) || Pressed(208) || Pressed(188))
		{
			scroll = -200f;
		}
		else if (Held(242))
		{
			scroll = (scroll <= 0f) ? 200f : Math.Min(1000f, scroll + 200f);
		}
		else if (Held(241))
		{
			scroll = (scroll >= 0f) ? -200f : Math.Max(-1000f, scroll - 200f);
		}
		if (scroll != 0f)
		{
			scroll *= 0.9f;
			if (scroll < 5f && scroll > -5f)
			{
				scroll = 0f;
			}
			if (Begin("SET_ANALOG_STICK_INPUT"))
			{
				F(0f);
				F(0f);
				F(scroll);
				B(true);
				End();
			}
		}

		if (Pressed(202) || Pressed(238) || Pressed(25))
		{
			if (site == 2 && page <= 1)
			{
				GssiLog.Write("mazebank: back on Eyefind home (page " + page + ") -> close");
				Close();
				return;
			}
			Call("GO_BACK");
			GssiLog.Write("mazebank: back from page " + page);
			return;
		}
		bool click = Pressed(237);
		bool enter = Pressed(201);

		if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 2, 237))
		{
			mouseDown = true;
		}
		else if (mouseDown)
		{
			mouseDown = false;
			Call("SET_INPUT_RELEASE_EVENT", 237f);
		}
		if ((click || enter) && selHandle < 0)
		{
			Call("SET_INPUT_EVENT", enter ? 16f : 1001f);
			if (Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie.Handle, "GET_CURRENT_SELECTION"))
			{
				selHandle = Function.Call<int>(Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE);
			}
		}
	}

	private void SendMouse()
	{
		float mx = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 2, 239);
		float my = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 2, 240);
		if (mx != lastMx || my != lastMy)
		{
			Call("SET_MOUSE_INPUT", mx, my);
			lastMx = mx;
			lastMy = my;
		}
	}

	private void PollSelection()
	{
		if (selHandle < 0 || !Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, selHandle))
		{
			return;
		}
		int sel = Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, selHandle);
		selHandle = -1;
		if (sel > -1)
		{
			selection = sel;
			GssiLog.Write("mazebank: click on page " + page + " selection " + sel);
			if (site == 27 && page == 5 && sel == 7)
			{
				AskOrgName();
			}

			if (site == 28 && page == 5 && sel == 7)
			{
				AskClubName();
			}

			if (ShopHandles(site) && ShopCall("OnSelection", movie.Handle, site, page, sel, state, Save) is bool done && done)
			{
				GssiLog.Write("mazebank: shop handled selection " + sel);
			}
			if (site == 31 && PrixSite.OnSelection(movie.Handle, site, page, sel, state, Save)) GssiLog.Write("mazebank: prix handled selection " + sel);
		}
	}

	private void PollPage()
	{
		int s = Function.Call<int>(Hash.GET_CURRENT_WEBSITE_ID);
		int p = Function.Call<int>(Hash.GET_CURRENT_WEBPAGE_ID);
		if (s > 0 && s != site)
		{
			GssiLog.Write("mazebank: website id " + s);
			if (s != curSite)
			{
				prevSite = curSite;
				curSite = s;
			}
			site = s;
			OnSite();
			if (!Active || site < 0)
			{
				return;
			}
		}
		if (p <= 0 || p == page)
		{
			return;
		}
		prevPage = page;
		page = p;
		GssiLog.Write("mazebank: page " + prevPage + " -> " + page + " (site " + site + ")");
		if (site == 31) PrixSite.Fill(movie.Handle, site, page, state, Save);

		if (site == 28 && (page == 1 || page == 2))
		{
			BuildListings();
			Fill();
		}
		if (site == 28 && page == 9)
		{
			OnBuyPage();
		}
		if (site == 27 && (page == 1 || page == 2))
		{
			BuildListings();
			FillD8();
		}
		if (ShopHandles(site))
		{
			ShopCall("Fill", movie.Handle, site, page, state);
		}

		if (site == 27 && page == 10 && prevPage == 9)
		{
			OnOfficeBuy();
		}
	}

	private void BuildListings()
	{
		listings.Clear();
		for (int i = 0; i < ClubhouseCatalog.Addresses.Length; i++)
		{
			if (IslandBiz.Hidden("mc_clubhouse", i)) continue;
			Add(Kind.Clubhouse, ClubhouseCatalog.Offer(i), MazeBankData.Clubhouses, 3, ClubhouseCatalog.Addresses[i].Entrance);
		}
		for (int i = 0; i < BunkerCatalog.Sites.Length; i++)
		{
			if (IslandBiz.Hidden("bunker", i)) continue;
			Add(Kind.Bunker, BunkerCatalog.Offer(i), MazeBankData.Bunkers, 16, BunkerCatalog.Sites[i].Entrance);
		}
		for (int i = 0; i < HangarCatalog.Sites.Length; i++)
		{
			Add(Kind.Hangar, HangarCatalog.Offer(i), MazeBankData.Hangars, 48, HangarCatalog.Sites[i].Entrance);
		}
		for (int i = 0; i < NightclubCatalog.Sites.Length; i++)
		{
			Add(Kind.Nightclub, NightclubCatalog.Offer(i), MazeBankData.Nightclubs, 71, NightclubCatalog.Sites[i].Entrance);
		}
		for (int i = 0; i < AutoShopCatalog.Offers.Length && i < AutoShopWorld.Entrances.Length; i++)
		{
			Add(Kind.AutoShop, AutoShopCatalog.Offers[i], MazeBankData.AutoShops, 101, AutoShopWorld.Entrances[i]);
		}
		AddDef(Kind.Arcade, "arcade", MazeBankData.Arcades, 91);
		AddDef(Kind.Salvage, "salvage_yard", MazeBankData.SalvageYards, 107);
		AddDef(Kind.Bail, "bail_office", MazeBankData.BailOffices, 113);
		AddDef(Kind.Garment, "garment_factory", new MazeBankData.Listing[1] { MazeBankData.GarmentFactory }, 121);
		for (int i = 0; i < OfficeCatalog.Names.Length && i < OfficeOnlineId.Length && i < OfficeWorld.Street.Length; i++)
		{
			int oid = OfficeOnlineId[i];
			MazeBankData.Listing od = new MazeBankData.Listing("office", oid, oid, "", OfficeCatalog.Names[i], "", "DYN_OFFICE_" + (oid - 86), 0, "", OfficeWorld.Street[i].X, OfficeWorld.Street[i].Y, OfficeWorld.Street[i].Z);
			Add(Kind.Office, OfficeCatalog.Offer(i), new MazeBankData.Listing[1] { od }, 3, OfficeWorld.Street[i]);
		}
		for (int n = 1; n <= 3; n++)
		{
			if (!SmokeOnlineRemoved.Enabled && SmallBizCategory[n - 1] == SmokeOnlineRemoved.Category) continue;
			AddDef(Kind.SmallBiz, SmallBizCategory[n - 1], new MazeBankData.Listing[1] { MazeBankData.MoneyFronts[n - 1] }, 122 + n * 2);
		}
		AddDef(Kind.Facility, "facility", MazeBankData.Facilities, 41);
		AddDef(Kind.FieldHangar, "field_hangar", new MazeBankData.Listing[1] { MazeBankData.McKenzieHangar }, 122);

		listings.Sort((a, b) => (a.Kind != b.Kind) ? ((int)a.Kind).CompareTo((int)b.Kind) : a.Key.CompareTo(b.Key));
		Dictionary<Kind, int> next = new Dictionary<Kind, int>();
		foreach (Listing l in listings)
		{
			if (l.Kind == Kind.SmallBiz || l.Kind == Kind.Garment)
			{
				continue;
			}
			next.TryGetValue(l.Kind, out int k);
			l.Slot += k;
			next[l.Kind] = k + 1;
		}
	}

	private void AddDef(Kind kind, string category, MazeBankData.Listing[] data, int slot)
	{
		PropertyDef def = PropertyRegistry.Find(category);
		if (def == null || def.Sites == null)
		{
			return;
		}
		for (int i = 0; i < def.Sites.Length; i++)
		{
			Add(kind, def.Offer(i), data, slot, def.Sites[i].Entrance);
		}
	}

	private static MazeBankData.Listing Nearest(MazeBankData.Listing[] data, Vector3 pos)
	{
		MazeBankData.Listing best = null;
		float bestD = 300f * 300f;
		foreach (MazeBankData.Listing d in data)
		{
			float dx = d.X - pos.X;
			float dy = d.Y - pos.Y;
			float dist = dx * dx + dy * dy;
			if (dist < bestD)
			{
				bestD = dist;
				best = d;
			}
		}
		return best;
	}

	private void Add(Kind kind, PropertyOffer offer, MazeBankData.Listing[] data, int slot, Vector3 pos)
	{
		bool owned = state.Businesses.TryGetValue(offer.Id, out BusinessState b) && b.Owned;

		MazeBankData.Listing d = (data.Length == 1) ? data[0] : Nearest(data, pos);
		if (d == null)
		{
			GssiLog.Write("mazebank: no online listing near " + offer.Id + " " + pos);
			return;
		}
		foreach (Listing x in listings)
		{
			if (x.Kind == kind && x.Key == d.OnlineId)
			{
				GssiLog.Write("mazebank: " + offer.Id + " and " + x.Offer.Id + " both match online " + d.NameEn + " — skipped second");
				return;
			}
		}

		long price = owned ? 0L : offer.BasePrice;
		listings.Add(new Listing
		{
			Offer = offer,
			Data = d,
			Kind = kind,
			Key = d.OnlineId,
			Slot = slot,
			Pos = (d.MapX != 0f || d.MapY != 0f) ? new Vector3(d.MapX, d.MapY, 0f) : new Vector3(d.X, d.Y, 0f),
			Owned = owned,
			Price = price
		});
	}

	private static PurchaseOptions PicksFor(PropertyOffer offer)
	{
		PurchaseOptions o = new PurchaseOptions();
		OwnerPicks.ApplyTo(offer.Category, o);
		PropertyPurchaseOption[] rows = RowsFor(offer);
		foreach (PropertyPurchaseOption row in rows)
		{
			if (row.Hidden)
			{
				continue;
			}
			int c = OwnerPicks.Choice(offer.Category, row.Title);
			if (c >= 0 && c < row.Names.Length)
			{
				row.Apply(o, c);
			}
		}
		return o;
	}

	private static PropertyPurchaseOption[] RowsFor(PropertyOffer offer)
	{
		switch (offer.Category)
		{
		case "bunker":
			return BunkerCatalog.PurchaseOptionsList;
		case "hangar":
			return HangarCatalog.PurchaseOptionsList;
		case "nightclub":
			return NightclubCatalog.PurchaseOptionsList;
		case "mc_clubhouse":
			return ClubhouseCatalog.PurchaseOptionsList;
		case "auto_shop":
			return AutoShopCatalog.PurchaseOptionsList;
		default:
		{
			PropertyDef def = PropertyRegistry.Find(offer.Category);
			return (def == null) ? new PropertyPurchaseOption[0] : def.PurchaseOptionsList();
		}
		}
	}

	private Listing OwnedOf(Kind kind)
	{
		foreach (Listing l in listings)
		{
			if (l.Kind == kind && l.Owned)
			{
				return l;
			}
		}
		return null;
	}

	private void Fill()
	{
		Call("SET_DATA_SLOT_EMPTY");
		Headers();
		foreach (Listing l in listings)
		{
			if (l.Kind == Kind.Office)
			{
				continue;
			}
			try
			{
				SendListing(l);
			}
			catch (Exception ex)
			{
				GssiLog.Write("mazebank: listing " + l.Offer.Id + " failed: " + ex.Message);
			}
		}
		Call("UPDATE_TEXT");
		filledOnce = true;
		GssiLog.Write("mazebank: filled " + listings.Count + " listings");
	}

	private void ClubHeader()
	{
		Listing club = OwnedOf(Kind.Clubhouse);
		if (Begin("SET_DATA_SLOT"))
		{
			I(0);
			I(club != null ? club.Key : (-1));
			Ints(8, -1);
			Lit(club != null ? ClubhouseScreens.ClubName(state) : "Franklin");
			Lit(newClubName ?? "");
			I(-1);
			I(-1);
			B(true);
			Lit("");
			End();
		}
	}

	private void AskClubName()
	{
		if (TextInput.Active)
		{
			return;
		}
		Call("HIDE_CURSOR");
		Listing club = OwnedOf(Kind.Clubhouse);
		string cur = !string.IsNullOrEmpty(newClubName) ? newClubName : (club != null ? ClubhouseScreens.ClubName(state) : "");
		GssiLog.Write("mazebank: club name keyboard");
		TextInput.Ask(cur, 15, delegate(string text)
		{
			if (!Active)
			{
				return;
			}
			Call("SHOW_CURSOR", true);
			if (!string.IsNullOrEmpty(text) && text.Trim().Length > 0)
			{
				newClubName = text.Trim();
				GssiLog.Write("mazebank: new club name '" + newClubName + "'");
				ClubHeader();
				Call("UPDATE_TEXT");
			}
		});
	}

	private void Headers()
	{
		ClubHeader();

		sentCurrent.Clear();
		CurHeader(15, OwnedOf(Kind.Bunker), 0, new int[] { 6, 8, 9, 11, 12 });
		CurHeader(47, OwnedOf(Kind.Hangar), 0, new int[] { 6, 10, 12, 16, 18, 20 });
		Header(60, null, 40, 7);

		CurHeader(70, OwnedOf(Kind.Nightclub), 10, new int[] { 6, 8, 11, 15, 18, 21, -1, 25 });
		CurHeader(90, OwnedOf(Kind.Arcade), 60, new int[] { 6, 10, 12, 16, 17, 18, 22 });

		CurHeader(100, OwnedOf(Kind.AutoShop), 70, new int[] { 3, 7, 11, -1, 16, 17, 18, 19, -1 }, 2);
		CurHeader(106, OwnedOf(Kind.Salvage), 102, new int[] { 3, 7, 8, 10, 11 });
		CurHeader(112, OwnedOf(Kind.Bail), 110, new int[] { 3, 4, 5, 6, 7, 8 });
		Header(119, OwnedOf(Kind.Garment), 120, 0);
		Header(120, null, 122, 0);
		for (int n = 1; n <= 3; n++)
		{
			Listing own = null;
			foreach (Listing l in listings)
			{
				if (l.Kind == Kind.SmallBiz && l.Key == n && l.Owned)
				{
					own = l;
				}
			}

			Dictionary<int, int> cur = (own != null) ? CurrentByBit(own) : null;
			if (Begin("SET_DATA_SLOT"))
			{
				I(121 + n * 2);
				I(own != null ? (130 + n) : (-1));
				I(own != null ? (cur.TryGetValue(0, out int t) ? t : 0) : (-1));
				End();
			}
			if (own != null && cur.Count > 0)
			{
				sentCurrent[own.Offer.Id] = cur;
			}
		}
	}

	private readonly Dictionary<string, Dictionary<int, int>> sentCurrent = new Dictionary<string, Dictionary<int, int>>();

	private void CurHeader(int slot, Listing owned, int idBase, int[] bits, int strings = 0)
	{
		Dictionary<int, int> cur = (owned != null) ? CurrentByBit(owned) : null;
		if (Begin("SET_DATA_SLOT"))
		{
			I(slot);
			I(owned != null ? owned.Key + idBase : (-1));
			foreach (int bit in bits)
			{
				I(owned == null ? (-1) : ((bit >= 0 && cur.TryGetValue(bit, out int v)) ? v : 0));
			}
			for (int k = 0; k < strings; k++)
			{
				Lit("");
			}
			End();
		}
		if (owned != null && cur.Count > 0)
		{
			sentCurrent[owned.Offer.Id] = cur;
			GssiLog.Write("mazebank: header " + slot + " " + owned.Offer.Id + " current " + Show(cur));
		}
	}

	private static string Show(Dictionary<int, int> d)
	{
		List<string> p = new List<string>();
		foreach (KeyValuePair<int, int> kv in d)
		{
			p.Add("b" + kv.Key + "=" + kv.Value);
		}
		return string.Join(" ", p);
	}

	private void Header(int slot, Listing owned, int idBase, int extra)
	{
		if (Begin("SET_DATA_SLOT"))
		{
			I(slot);
			I(owned != null ? owned.Key + idBase : (-1));
			Ints(extra, owned != null ? 0 : (-1));
			End();
		}
	}

	private static int RP(PropertyPurchaseOption[] rows, int row, int variant)
	{
		if (rows == null || row < 0 || row >= rows.Length || rows[row] == null || variant < 0 || variant >= rows[row].Prices.Length)
		{
			return 0;
		}
		return Clamp(rows[row].Prices[variant]);
	}

	private static int Step(PropertyPurchaseOption[] rows, int row, int variant)
	{
		return Math.Max(0, RP(rows, row, variant) - RP(rows, row, variant - 1));
	}

	private void Prices(PropertyPurchaseOption[] rows, int row, int from, int to)
	{
		for (int v = from; v <= to; v++)
		{
			I(RP(rows, row, v));
		}
	}

	private void SendListing(Listing l)
	{
		int price = Clamp(l.Price);
		MazeBankData.Listing d = l.Data;
		PropertyPurchaseOption[] r = RowsFor(l.Offer);
		switch (l.Kind)
		{
		case Kind.Clubhouse:

			if (Begin("SET_DATA_SLOT"))
			{
				I(l.Slot);
				I(d.SiteSlot);
				Text(d.NameLabel, l.Offer.Name);
				I(ClubhouseCatalog.Addresses[l.Offer.Location].Layout);
				F(l.Pos.X);
				F(l.Pos.Y);
				PName(d.Picture);
				Text(null, ClubhouseCatalog.Addresses[l.Offer.Location].Street);
				Text(d.DescLabel, ClubhouseCatalog.Addresses[l.Offer.Location].Street);
				I(price);
				Prices(r, 0, 0, 1);
				Prices(r, 1, 0, 1);
				Prices(r, 2, 0, 1);
				Prices(r, 3, 0, 3);
				End();
			}
			if (Begin("APPEND_OFFICE_DATA_SLOT"))
			{
				I(l.Slot);
				Prices(r, 3, 4, 8);
				I(RP(r, 4, 1));
				I(RP(r, 8, 1));
				Prices(r, 6, 1, 9);
				End();
			}
			if (Begin("APPEND_OFFICE_DATA_SLOT"))
			{
				I(l.Slot);
				I(RP(r, 6, 0));
				I(RP(r, 9, 1));
				I(RP(r, 10, 1));
				I(-1);
				Ints(14, -1);
				End();
			}
			if (Begin("APPEND_OFFICE_DATA_SLOT"))
			{
				I(l.Slot);
				Ints(15, -1);
				B(false);
				End();
			}
			break;
		case Kind.Bunker:

			Main(l, 2);
			I(price);
			Prices(r, 0, 0, 2);
			I(RP(r, 1, 1));
			Prices(r, 2, 1, 2);
			I(RP(r, 3, 1));
			Prices(r, 4, 1, 2);
			End();
			if (Begin("APPEND_OFFICE_DATA_SLOT"))
			{
				I(l.Slot);
				Ints(10, -1);
				B(false);
				End();
			}
			break;
		case Kind.Hangar:

			Main(l, 3);
			I(price);
			Prices(r, 0, 0, 8);
			End();
			if (Begin("APPEND_OFFICE_DATA_SLOT"))
			{
				I(l.Slot);
				for (int s = 0; s < 6; s++)
				{
					I(Clamp(HangarCatalog.LightingPrice(s, 0)));
					I(Clamp(HangarCatalog.LightingPrice(s, 1)));
				}
				End();
			}
			if (Begin("APPEND_OFFICE_DATA_SLOT"))
			{
				I(l.Slot);
				for (int s = 6; s < 9; s++)
				{
					for (int v = 0; v < 4; v++)
					{
						I(Clamp(HangarCatalog.LightingPrice(s, v)));
					}
				}
				End();
			}
			if (Begin("APPEND_OFFICE_DATA_SLOT"))
			{
				I(l.Slot);
				Prices(r, 2, 0, 8);
				Prices(r, 3, 0, 2);
				Prices(r, 4, 1, 2);
				I(RP(r, 5, 1));
				End();
			}
			Append(l.Slot, 18, -1);
			Append(l.Slot, 16, -1);
			if (Begin("APPEND_OFFICE_DATA_SLOT"))
			{
				I(l.Slot);
				Ints(15, -1);
				B(false);
				End();
			}
			break;
		case Kind.Nightclub:

			Main(l, 5);
			End();
			if (Begin("APPEND_OFFICE_DATA_SLOT"))
			{
				I(l.Slot);
				I(price);
				Prices(r, 0, 0, 2);
				I(RP(r, 1, 0));
				Prices(r, 1, 0, 3);
				I(RP(r, 6, 1));
				Prices(r, 5, 1, 9);
				End();
			}
			if (Begin("APPEND_OFFICE_DATA_SLOT"))
			{
				I(l.Slot);
				for (int v = 1; v <= 4; v++)
				{
					I(Step(r, 3, v));
				}
				for (int v = 1; v <= 3; v++)
				{
					I(Step(r, 4, v));
				}
				I(0);
				Prices(r, 2, 0, 8);
				End();
			}
			Append(l.Slot, 19, -1);
			Append(l.Slot, 17, -1);
			break;
		case Kind.Arcade:

			Main(l, 6);
			End();
			if (Begin("APPEND_OFFICE_DATA_SLOT"))
			{
				I(l.Slot);
				I(price);
				Prices(r, 2, 0, 8);
				Prices(r, 0, 0, 2);
				End();
			}
			if (Begin("APPEND_OFFICE_DATA_SLOT"))
			{
				I(l.Slot);
				Prices(r, 1, 0, 8);
				I(RP(r, 4, 1));
				I(RP(r, 6, 1));
				Prices(r, 3, 0, 8);
				I(RP(r, 5, 1));
				End();
			}
			Append(l.Slot, 13, -1);
			Append(l.Slot, 21, -1);
			break;
		case Kind.AutoShop:

			Main(l, 7);
			End();
			if (Begin("APPEND_OFFICE_DATA_SLOT"))
			{
				I(l.Slot);
				I(price);
				Prices(r, 0, 0, 8);
				Prices(r, 1, 0, 8);
				End();
			}
			if (Begin("APPEND_OFFICE_DATA_SLOT"))
			{
				I(l.Slot);
				I(RP(r, 2, 0));
				Prices(r, 2, 0, 6);
				I(0);
				I(0);
				I(RP(r, 3, 1));
				I(RP(r, 4, 1));
				I(RP(r, 6, 1));
				I(RP(r, 5, 1));
				I(0);
				End();
			}
			Append(l.Slot, 19, -1);
			Append(l.Slot, 15, -1);
			break;
		case Kind.Salvage:

			Main(l, 8);
			End();
			AppendPrice(l.Slot, price, 0, 0);
			if (Begin("APPEND_OFFICE_DATA_SLOT"))
			{
				I(l.Slot);
				I(RP(r, 1, 1));
				Prices(r, 2, 1, 2);
				I(RP(r, 3, 1));
				I(RP(r, 4, 1));
				End();
			}
			if (Begin("APPEND_OFFICE_DATA_SLOT"))
			{
				I(l.Slot);
				Prices(r, 0, 0, 8);
				End();
			}
			Append(l.Slot, 1, -1);
			Append(l.Slot, 5, -1);
			Append(l.Slot, 9, -1);
			break;
		case Kind.Bail:

			Main(l, 9);
			End();
			AppendPrice(l.Slot, price, 0, 0);
			if (Begin("APPEND_OFFICE_DATA_SLOT"))
			{
				I(l.Slot);
				I(Step(r, 1, 1));
				I(Step(r, 1, 2));
				I(RP(r, 2, 1));
				I(RP(r, 3, 1));
				I(RP(r, 4, 1));
				Prices(r, 0, 0, 2);
				End();
			}
			Append(l.Slot, 1, -1);
			Append(l.Slot, 8, -1);
			break;
		case Kind.Garment:

			Main(l, 10);
			I(price);
			I(-1);
			End();
			break;
		case Kind.SmallBiz:

			Main(l, 11 + l.Key);
			I(price);
			End();
			if (Begin("APPEND_OFFICE_DATA_SLOT"))
			{
				I(l.Slot);
				Prices(r, 0, 0, 8);
				End();
			}
			Append(l.Slot, 1, -1);
			Append(l.Slot, 9, -1);
			break;
		}
	}

	private void Main(Listing l, int type)
	{
		Begin("SET_DATA_SLOT");
		I(l.Slot);
		I(l.Data.SiteSlot);
		Text(l.Data.NameLabel, l.Offer.Name);
		I(type);
		F(l.Pos.X);
		F(l.Pos.Y);
		PName(l.Data.Picture);
		Text(l.Data.DescLabel, "");
		Text(null, "");
	}

	private void Append(int slot, int count, int value)
	{
		if (Begin("APPEND_OFFICE_DATA_SLOT"))
		{
			I(slot);
			Ints(count, value);
			End();
		}
	}

	private void AppendPrice(int slot, int price, int count, int value)
	{
		if (Begin("APPEND_OFFICE_DATA_SLOT"))
		{
			I(slot);
			I(price);
			Ints(count, value);
			End();
		}
	}

	private static readonly int[] OfficeOnlineId = new int[4] { 88, 89, 87, 90 };

	private void FillD8()
	{
		Call("SET_DATA_SLOT_EMPTY");
		D8Header();

		if (Begin("SET_DATA_SLOT"))
		{
			I(7);
			Ints(7, -1);
			End();
		}
		foreach (Listing l in listings)
		{
			if (l.Kind != Kind.Office)
			{
				continue;
			}
			try
			{
				SendOffice(l);
			}
			catch (Exception ex)
			{
				GssiLog.Write("mazebank: office " + l.Offer.Id + " failed: " + ex.Message);
			}
		}
		Call("UPDATE_TEXT");
		GssiLog.Write("mazebank: dynasty8 executive filled");
	}

	private void D8Header()
	{
		Listing owned = OwnedOf(Kind.Office);
		BusinessState b = null;
		if (owned != null)
		{
			state.Businesses.TryGetValue(owned.Offer.Id, out b);
		}
		if (Begin("SET_DATA_SLOT"))
		{
			I(0);
			if (b != null)
			{
				I(owned.Key);
				I(Math.Max(0, Math.Min(8, b.InteriorStyle)));
				I(b.Staff == 1 ? 1 : 0);
				I(OrgInt("office.orgfont"));
				I(OrgInt("office.orgcolor"));
				string name = OrgData("office.orgname");
				Lit(string.IsNullOrEmpty(name) ? "Franklin" : name);
				Lit(newOrgName ?? "");
				I((b.SecurityLevel & 2) != 0 ? 1 : 0);
				I((b.SecurityLevel & 1) != 0 ? 1 : 0);
				I(b.PersonalQuarters ? 1 : 0);
			}
			else
			{
				Ints(5, -1);
				Lit("Franklin");
				Lit("");
				Ints(3, -1);
			}
			B(true);
			End();
		}
		if (Begin("APPEND_OFFICE_DATA_SLOT"))
		{
			I(0);
			Ints(14, -1);
			End();
		}
	}

	private void SendOffice(Listing l)
	{
		int s = l.Slot;
		if (Begin("SET_DATA_SLOT"))
		{
			I(s);
			I(l.Key);
			Text(null, l.Offer.Name);
			F(l.Pos.X);
			F(l.Pos.Y);
			PName(l.Data.Picture);
			Text(null, "");
			I(Clamp(l.Price));
			for (int k = 0; k < 9; k++)
			{
				I(Clamp(OfficeCatalog.DecorPrices[k]));
			}
			End();
		}
		if (Begin("APPEND_OFFICE_DATA_SLOT"))
		{
			I(s);
			I(0);
			I(Clamp(OfficeCatalog.AssistantChangePrice));
			I(0);
			I(0);
			I(Clamp(OfficeCatalog.GunLockerPrice));
			I(Clamp(OfficeCatalog.SafePrice));
			I(Clamp(OfficeCatalog.AccommodationPrice));
			End();
		}
		Append(s, 17, -1);
		if (Begin("APPEND_OFFICE_DATA_SLOT"))
		{
			I(s);
			Text("MP_GAR_" + (l.Key + 9) + "DES", "");
			Ints(15, 0);
			End();
		}
		Append(s, 16, 0);
		Append(s, 16, 0);
		Append(s, 15, 0);
		Append(s, 18, 0);
		if (Begin("APPEND_OFFICE_DATA_SLOT"))
		{
			I(s);
			Ints(7, 0);
			Ints(11, -1);
			End();
		}
		for (int k = 0; k < 4; k++)
		{
			Append(s, 18, -1);
		}
		if (Begin("APPEND_OFFICE_DATA_SLOT"))
		{
			I(s);
			Ints(4, -1);
			B(false);
			End();
		}
	}

	private void OnOfficeBuy()
	{
		int flag = Function.Call<int>(Hash.GET_GLOBAL_ACTIONSCRIPT_FLAG, 12);
		int key = Math.Max(87, Math.Min(90, Bits(flag, 6) + 87));
		GssiLog.Write("mazebank: office buy request id " + key + " (selection " + selection + ", flag12 " + flag + ")");
		Listing l = null;
		foreach (Listing x in listings)
		{
			if (x.Kind == Kind.Office && x.Key == key)
			{
				l = x;
			}
		}

		if (l == null)
		{
			foreach (Listing x in listings)
			{
				if (x.Kind == Kind.Office && x.Owned) { GssiLog.Write("mazebank: office " + key + " not offered -> renovate own office " + x.Key); l = x; break; }
			}
		}
		if (l != null && l.Owned)
		{
			RenovateOffice(l, flag);
			return;
		}
		BuyListing(l, Kind.Office, key, flag);
	}

	private void AskOrgName()
	{
		Call("HIDE_CURSOR");
		string cur = !string.IsNullOrEmpty(newOrgName) ? newOrgName : OrgData("office.orgname");
		GssiLog.Write("mazebank: org name keyboard");
		TextInput.Ask(cur, 15, delegate(string text)
		{
			if (!Active)
			{
				return;
			}
			Call("SHOW_CURSOR", true);
			if (!string.IsNullOrEmpty(text) && text.Trim().Length > 0)
			{
				newOrgName = text.Trim();
				GssiLog.Write("mazebank: new org name '" + newOrgName + "'");
				D8Header();
				Call("UPDATE_TEXT");
			}
		});
	}

	private string OrgData(string key)
	{
		return (state != null && state.Data.TryGetValue(key, out string v)) ? v : "";
	}

	private int OrgInt(string key)
	{
		return int.TryParse(OrgData(key), out int v) ? v : 0;
	}

	private void RenovateOffice(Listing l, int flag)
	{
		BusinessState office;
		if (!state.Businesses.TryGetValue(l.Offer.Id, out office) || !office.Owned)
		{
			Result(false, "MP_OFF_F_BUY_6", "office state not found");
			return;
		}
		int style = (flag >> 6) & 15;
		int staff = (flag >> 10) & 1;
		int font = (flag >> 11) & 15;
		int color = (flag >> 15) & 15;
		bool locker = ((flag >> 19) & 1) != 0;
		bool safe = ((flag >> 20) & 1) != 0;
		bool quarters = ((flag >> 21) & 1) != 0;

		int curFont = OrgInt("office.orgfont");
		int curColor = OrgInt("office.orgcolor");
		bool siteKept = (office.InteriorStyle != 0 && style == office.InteriorStyle) || (office.Staff != 0 && staff == office.Staff) || (curFont != 0 && font == curFont) || (curColor != 0 && color == curColor) || ((office.SecurityLevel & 1) != 0 && safe) || ((office.SecurityLevel & 2) != 0 && locker) || (office.PersonalQuarters && quarters);
		bool anyCurrent = office.InteriorStyle != 0 || office.Staff != 0 || curFont != 0 || curColor != 0 || office.SecurityLevel != 0 || office.PersonalQuarters;
		if (anyCurrent && !siteKept)
		{
			if (style == 0) style = office.InteriorStyle;
			if (staff == 0) staff = office.Staff;
			if (font == 0) font = curFont;
			if (color == 0) color = curColor;
			GssiLog.Write("mazebank: office renovation flag12 " + flag + " — site did not return current options, zero groups kept as they are");
		}
		long total = 0L;
		if (style != office.InteriorStyle && style >= 0 && style < OfficeCatalog.DecorPrices.Length)
		{
			total += OfficeCatalog.DecorPrices[style];
		}
		if (staff != office.Staff)
		{
			total += OfficeCatalog.AssistantChangePrice;
		}
		string oldName = OrgData("office.orgname");
		string name = (!string.IsNullOrEmpty(newOrgName) && newOrgName != oldName) ? newOrgName : null;
		if (name != null && !string.IsNullOrEmpty(oldName))
		{
			total += OfficeWorld.OrgNameChangePrice;
		}
		int extras = 0;
		if (safe && (office.SecurityLevel & 1) == 0)
		{
			extras |= 1;
			total += OfficeCatalog.SafePrice;
		}
		if (locker && (office.SecurityLevel & 2) == 0)
		{
			extras |= 2;
			total += OfficeCatalog.GunLockerPrice;
		}
		bool addQuarters = quarters && !office.PersonalQuarters;
		if (addQuarters)
		{
			total += OfficeCatalog.AccommodationPrice;
		}
		GssiLog.Write("mazebank: office renovation style " + style + " staff " + staff + " font " + font + " color " + color + " safe " + safe + " locker " + locker + " quarters " + quarters + " name '" + (name ?? "") + "' total $" + total);
		if (Game.Player.Money < total)
		{
			GssiNotify.Purchase("~r~Не хватает денег~s~: нужно $" + total.ToString("N0") + ", у вас $" + Game.Player.Money.ToString("N0"));
			Result(false, "MP_OFF_F_BUY_2", "not enough money for renovation: need " + total);
			return;
		}
		if (OfficeWorld.Current == null)
		{
			Result(false, "MP_OFF_F_BUY_6", "office world not ready");
			return;
		}
		Game.Player.Money -= (int)Math.Min(int.MaxValue, total);
		state.Bank = Game.Player.Money;
		office.PaidPrice += total;
		state.Data[RenovatedKey(office.Id)] = "1";
		OfficeWorld.Current.ApplyWebRenovation(state, office, style, staff, name, font, color, extras, addQuarters);
		newOrgName = "";
		Result(true, "MP_OFF_S_REN", "office renovated for $" + total);
	}

	private static int[][] RenoMap(Kind kind)
	{
		switch (kind)
		{
		case Kind.Clubhouse:
			return new int[][] { new[] { 6, 1, 0 }, new[] { 7, 1, 1 }, new[] { 8, 1, 2 }, new[] { 9, 4, 3 }, new[] { 13, 4, 4 }, new[] { 17, 4, 5 }, new[] { 21, 4, 6 }, new[] { 25, 1, 7 }, new[] { 26, 1, 9 }, new[] { 27, 1, 10 } };
		case Kind.Bunker:
			return new int[][] { new[] { 6, 2, 0 }, new[] { 8, 1, 1 }, new[] { 9, 2, 2 }, new[] { 11, 1, 3 }, new[] { 12, 2, 4 } };
		case Kind.Hangar:
			return new int[][] { new[] { 6, 4, 0 }, new[] { 10, 2, 1 }, new[] { 12, 4, 2 }, new[] { 16, 2, 3 }, new[] { 18, 2, 4 }, new[] { 20, 1, 5 } };
		case Kind.Nightclub:
			return new int[][] { new[] { 6, 2, 0 }, new[] { 8, 3, 1 }, new[] { 11, 4, 2 }, new[] { 15, 3, 3 }, new[] { 18, 3, 4 }, new[] { 21, 4, 5 }, new[] { 25, 1, 6 } };
		case Kind.Arcade:

			return new int[][] { new[] { 6, 4, 2 }, new[] { 10, 2, 0 }, new[] { 12, 4, 1 }, new[] { 16, 1, 4 }, new[] { 17, 1, 6 }, new[] { 18, 4, 3 }, new[] { 22, 1, 5 } };
		case Kind.AutoShop:

			return new int[][] { new[] { 3, 4, 0 }, new[] { 7, 4, 1 }, new[] { 11, 4, 2 }, new[] { 16, 1, 3 }, new[] { 17, 1, 4 }, new[] { 18, 1, 6 }, new[] { 19, 1, 5 } };
		case Kind.Salvage:
			return new int[][] { new[] { 3, 4, 0 }, new[] { 7, 1, 1 }, new[] { 8, 2, 2 }, new[] { 10, 1, 3 }, new[] { 11, 1, 4 } };
		case Kind.Bail:

			return new int[][] { new[] { 8, 2, 0 }, new[] { 5, 1, 2 }, new[] { 6, 1, 3 }, new[] { 7, 1, 4 } };
		case Kind.SmallBiz:
			return new int[][] { new[] { 0, 4, 0 } };
		default:
			return new int[0][];
		}
	}

	private static Dictionary<int, int> Decode(Kind kind, int flag)
	{
		Dictionary<int, int> wanted = new Dictionary<int, int>();
		foreach (int[] m in RenoMap(kind))
		{
			wanted[m[2]] = (flag >> m[0]) & ((1 << m[1]) - 1);
		}
		if (kind == Kind.Bail)
		{
			wanted[1] = ((flag >> 3) & 1) + ((flag >> 4) & 1);
		}
		if (kind == Kind.Nightclub && wanted.ContainsKey(1))
		{

			wanted[1] = Math.Max(0, wanted[1] - 1);
		}
		if (kind == Kind.Salvage && wanted.ContainsKey(2))
		{

			wanted[2] = Math.Min(2, wanted[2] + 1);
		}
		if (kind == Kind.AutoShop && wanted.ContainsKey(2))
		{

			wanted[2] = Math.Max(0, wanted[2] - 1);
		}
		return wanted;
	}

	private static int ToSite(Kind kind, int row, int variant, int bitCount)
	{
		int v = variant;
		if (kind == Kind.Nightclub && row == 1)
		{
			v = variant + 1;
		}
		else if (kind == Kind.Salvage && row == 2)
		{
			v = Math.Max(0, variant - 1);
		}
		else if (kind == Kind.AutoShop && row == 2)
		{
			v = variant + 1;
		}
		return Math.Max(0, Math.Min((1 << bitCount) - 1, v));
	}

	private Dictionary<int, int> CurrentByBit(Listing l)
	{
		Dictionary<int, int> res = new Dictionary<int, int>();
		if (l == null || !state.Businesses.TryGetValue(l.Offer.Id, out BusinessState b) || !b.Owned)
		{
			return res;
		}
		PropertyPurchaseOption[] rows = RowsFor(l.Offer);
		foreach (int[] m in RenoMap(l.Kind))
		{
			if (m[2] < 0 || m[2] >= rows.Length || rows[m[2]] == null)
			{
				continue;
			}
			int cur = CurrentChoice(rows[m[2]], b, state);
			if (cur >= 0)
			{
				res[m[0]] = ToSite(l.Kind, m[2], cur, m[1]);
			}
		}
		if (l.Kind == Kind.Bail && rows.Length > 1 && rows[1] != null)
		{

			int n = CurrentChoice(rows[1], b, state);
			if (n >= 0)
			{
				res[3] = (n >= 1) ? 1 : 0;
				res[4] = (n >= 2) ? 1 : 0;
			}
		}
		return res;
	}

	private static PurchaseOptions FromState(BusinessState b, PlayerState s)
	{
		PurchaseOptions o = new PurchaseOptions
		{
			InteriorStyle = b.InteriorStyle,
			Decor = b.Decor,
			GarageLevel = b.GarageLevel,
			Staff = b.Staff,
			EquipmentLevel = b.EquipmentLevel,
			SecurityLevel = b.SecurityLevel,
			PersonalQuarters = b.PersonalQuarters
		};
		foreach (KeyValuePair<string, string> kv in s.Data)
		{
			o.Data[kv.Key] = kv.Value;
		}
		return o;
	}

	private static bool SameAsState(PurchaseOptions o, BusinessState b, PlayerState s)
	{
		if (o.InteriorStyle != b.InteriorStyle || o.Decor != b.Decor || o.GarageLevel != b.GarageLevel || o.Staff != b.Staff || o.EquipmentLevel != b.EquipmentLevel || o.SecurityLevel != b.SecurityLevel || o.PersonalQuarters != b.PersonalQuarters || o.Data.Count != s.Data.Count)
		{
			return false;
		}
		foreach (KeyValuePair<string, string> kv in o.Data)
		{
			if (!s.Data.TryGetValue(kv.Key, out string v) || v != kv.Value)
			{
				return false;
			}
		}
		return true;
	}

	private static int CurrentChoice(PropertyPurchaseOption row, BusinessState b, PlayerState s)
	{
		for (int c = 0; c < row.Names.Length; c++)
		{
			PurchaseOptions o = FromState(b, s);
			row.Apply(o, c);
			if (SameAsState(o, b, s))
			{
				return c;
			}
		}
		return -1;
	}

	private void RenovateListing(Listing l, Kind kind, int flag)
	{
		string pre = Prefix(kind, l.Key);
		BusinessState b;
		if (!state.Businesses.TryGetValue(l.Offer.Id, out b) || !b.Owned)
		{
			Result(false, pre + "_F_BUY_6", "renovation: state not found " + l.Offer.Id);
			return;
		}
		PropertyPurchaseOption[] rows = RowsFor(l.Offer);
		int[][] map = RenoMap(kind);
		if (rows.Length == 0 || map.Length == 0)
		{
			Result(false, pre + "_F_BUY_6", "renovation not supported for " + kind);
			return;
		}
		Dictionary<int, int> wanted = Decode(kind, flag);

		Dictionary<int, int> now = CurrentByBit(l);
		Dictionary<int, int> rowBits = new Dictionary<int, int>();
		Dictionary<int, int> rowNow = new Dictionary<int, int>();
		Dictionary<int, int> rowFlag = new Dictionary<int, int>();
		foreach (int[] m in map)
		{
			rowBits[m[2]] = m[0];
			rowFlag[m[2]] = (flag >> m[0]) & ((1 << m[1]) - 1);
			if (now.TryGetValue(m[0], out int nv))
			{
				rowNow[m[2]] = nv;
			}
		}
		if (kind == Kind.Bail)
		{
			rowFlag[1] = ((flag >> 3) & 1) + ((flag >> 4) & 1);
			if (now.TryGetValue(3, out int a1) && now.TryGetValue(4, out int a2))
			{
				rowNow[1] = a1 + a2;
			}
		}
		bool sent = sentCurrent.TryGetValue(l.Offer.Id, out Dictionary<int, int> was) && was.Count > 0;
		bool kept = false;
		foreach (KeyValuePair<int, int> kv in rowNow)
		{
			if (kv.Value != 0 && rowFlag.TryGetValue(kv.Key, out int fv) && fv == kv.Value)
			{
				kept = true;
			}
		}
		bool trust = sent && kept;
		List<string> keptRows = new List<string>();
		PurchaseOptions o = FromState(b, state);
		long total = 0L;
		List<string> changes = new List<string>();
		foreach (KeyValuePair<int, int> w in wanted)
		{
			if (w.Key < 0 || w.Key >= rows.Length)
			{
				continue;
			}
			PropertyPurchaseOption row = rows[w.Key];
			int v = Math.Max(0, Math.Min(row.Names.Length - 1, w.Value));
			int cur = CurrentChoice(row, b, state);
			if (v == cur)
			{
				continue;
			}
			if (rowFlag.TryGetValue(w.Key, out int got) && got == 0 && (!rowNow.TryGetValue(w.Key, out int had) || (!trust && had != 0)))
			{

				keptRows.Add(row.Title + " = " + (cur >= 0 ? row.Names[cur] : "?"));
				continue;
			}
			row.Apply(o, v);
			long p = (v < row.Prices.Length) ? row.Prices[v] : 0L;
			total += p;
			changes.Add(row.Title + ": " + (cur >= 0 ? row.Names[cur] : "?") + " -> " + row.Names[v] + " $" + p);
		}
		bool renameClub = kind == Kind.Clubhouse && !string.IsNullOrEmpty(newClubName) && newClubName != ClubhouseScreens.ClubName(state);
		if (renameClub)
		{
			total += ClubNamePrice;
			o.Data["clubhouse.name"] = newClubName;
			o.Data.Remove("clubhouse.namepending");
			changes.Add("Название клуба: " + ClubhouseScreens.ClubName(state) + " -> " + newClubName + " $" + ClubNamePrice);
		}
		GssiLog.Write("mazebank: renovation " + l.Offer.Id + " flag13 " + flag + " (" + (trust ? "site returned current options" : (sent ? "site did not return current options" : "no current options sent")) + ") — " + (changes.Count == 0 ? "no changes" : string.Join("; ", changes)) + ", total $" + total + (keptRows.Count > 0 ? (" | kept as is: " + string.Join("; ", keptRows)) : ""));
		if (changes.Count == 0)
		{
			Result(true, pre + "_S_REN", "renovation without changes");
			return;
		}
		if (Game.Player.Money < total)
		{
			GssiNotify.Purchase("~r~Не хватает денег~s~: нужно $" + total.ToString("N0") + ", у вас $" + Game.Player.Money.ToString("N0"));
			Result(false, pre + "_F_BUY_2", "not enough money for renovation: need " + total);
			return;
		}
		Game.Player.Money -= (int)Math.Min(int.MaxValue, total);
		state.Bank = Game.Player.Money;
		b.InteriorStyle = o.InteriorStyle;
		b.Decor = o.Decor;
		b.GarageLevel = o.GarageLevel;
		b.Staff = o.Staff;
		b.EquipmentLevel = o.EquipmentLevel;
		b.SecurityLevel = o.SecurityLevel;
		b.PersonalQuarters = o.PersonalQuarters;
		b.PaidPrice += total;
		List<string> gone = new List<string>();
		foreach (string k in state.Data.Keys)
		{
			if (!o.Data.ContainsKey(k))
			{
				gone.Add(k);
			}
		}
		foreach (string k in gone)
		{
			state.Data.Remove(k);
		}
		foreach (KeyValuePair<string, string> kv in o.Data)
		{
			state.Data[kv.Key] = kv.Value;
		}

		state.Data[RenovatedKey(b.Id)] = "1";
		if (renameClub)
		{
			newClubName = "";
		}
		Save?.Invoke();
		InteriorNotice();
		GTA.UI.Notification.PostTicker("Переделка: " + l.Offer.Name + " — $" + total.ToString("N0"), isImportant: false);
		Result(true, pre + "_S_REN", "renovated " + l.Offer.Id + " for $" + total);
	}

	internal static bool FixClub20261204(PlayerState s)
	{
		const string key = "fix.club.20261204";
		if (s == null || s.Data.ContainsKey(key))
		{
			return false;
		}
		s.Data[key] = "1";
		if (!s.Businesses.TryGetValue("nightclub_9", out BusinessState b) || b == null || !b.Owned)
		{
			GssiLog.Write("fix: club not restored — nightclub_9 not owned");
			return true;
		}
		PropertyPurchaseOption[] rows = NightclubCatalog.PurchaseOptionsList;
		PurchaseOptions o = FromState(b, s);
		int[][] want = new int[][] { new[] { 0, 2 }, new[] { 3, 4 }, new[] { 4, 3 }, new[] { 5, 5 }, new[] { 6, 1 } };
		List<string> log = new List<string>();
		foreach (int[] w in want)
		{
			PropertyPurchaseOption row = rows[w[0]];
			int cur = CurrentChoice(row, b, s);
			row.Apply(o, w[1]);
			log.Add(row.Title + ": " + (cur >= 0 ? row.Names[cur] : "?") + " -> " + row.Names[w[1]]);
		}
		b.InteriorStyle = o.InteriorStyle;
		b.Decor = o.Decor;
		b.GarageLevel = o.GarageLevel;
		b.PersonalQuarters = o.PersonalQuarters;
		s.Data[RenovatedKey(b.Id)] = "1";
		GssiLog.Write("fix: club restored nightclub_9 — " + string.Join("; ", log) + " (light " + rows[1].Names[Math.Max(0, Math.Min(rows[1].Names.Length - 1, CurrentChoice(rows[1], b, s)))] + ", name " + rows[2].Names[Math.Max(0, Math.Min(rows[2].Names.Length - 1, CurrentChoice(rows[2], b, s)))] + " kept), decor " + b.Decor + " floors " + b.GarageLevel);
		GTA.UI.Notification.PostTicker("~g~Клуб:~s~ стиль 3, 5 этажей склада, 3 этажа гаража, танцоры и сухой лёд возвращены. Новый свет и название остались.", isImportant: true);
		InteriorNotice();
		return true;
	}

	internal static bool FixClubDancers20261204(PlayerState s)
	{
		const string key = "fix.club.dancers.20261204";
		if (s == null || s.Data.ContainsKey(key))
		{
			return false;
		}
		s.Data[key] = "1";
		if (!s.Businesses.TryGetValue("nightclub_9", out BusinessState b) || b == null || !b.Owned)
		{
			return true;
		}
		PropertyPurchaseOption row = NightclubCatalog.PurchaseOptionsList[5];
		PurchaseOptions o = FromState(b, s);
		int cur = CurrentChoice(row, b, s);
		row.Apply(o, 4);
		b.InteriorStyle = o.InteriorStyle;
		b.Decor = o.Decor;
		b.GarageLevel = o.GarageLevel;
		b.PersonalQuarters = o.PersonalQuarters;
		s.Data[RenovatedKey(b.Id)] = "1";
		GssiLog.Write("fix: club dancers " + (cur >= 0 ? row.Names[cur] : "?") + " -> " + row.Names[4]);
		GTA.UI.Notification.PostTicker("~g~Клуб:~s~ на подиумах теперь две девушки.", isImportant: true);
		InteriorNotice();
		return true;
	}

	internal static string RenovatedKey(string businessId)
	{
		return "web.renovated." + businessId;
	}

	private static void InteriorNotice()
	{
		int interior = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, Game.Player.Character.Handle);
		if (interior != 0)
		{
			GTA.UI.Notification.PostTicker("Новая отделка появится, когда вы снова войдёте внутрь.", isImportant: false);
		}
	}

	private void OnBuyPage()
	{
		int flag = Function.Call<int>(Hash.GET_GLOBAL_ACTIONSCRIPT_FLAG, 13);
		lastFlag13 = flag;
		Kind kind;
		int key;
		switch (prevPage)
		{
		case 8:
			kind = Kind.Clubhouse;
			key = Bits(flag, 6) + 91;
			break;
		case 20:
			kind = Kind.Bunker;
			key = Bits(flag, 6) + 21;
			break;
		case 27:
			kind = Kind.Hangar;
			key = Bits(flag, 6) + 1;
			break;
		case 41:
			kind = Kind.Nightclub;
			key = Bits(flag, 6) + 1;
			break;
		case 48:
			kind = Kind.Arcade;
			key = Bits(flag, 6) + 1;
			break;
		case 55:
			kind = Kind.AutoShop;
			key = Bits(flag, 3) + 1;
			break;
		case 61:
			kind = Kind.Salvage;
			key = Bits(flag, 3) + 1;
			break;
		case 66:
			kind = Kind.Bail;
			key = Bits(flag, 3) + 1;
			break;
		case 68:
			kind = Kind.Garment;
			key = 1;
			break;
		case 71:
			kind = Kind.SmallBiz;
			key = 1;
			break;
		case 73:
			kind = Kind.SmallBiz;
			key = 2;
			break;
		case 74:
			kind = Kind.SmallBiz;
			key = 3;
			break;
		default:
			GssiLog.Write("mazebank: page 9 from page " + prevPage + " (selection " + selection + ", flag13 " + flag + ") — not a purchase we know");
			return;
		}
		GssiLog.Write("mazebank: buy request kind " + kind + " key " + key + " (page " + prevPage + ", selection " + selection + ", flag13 " + flag + ")");
		Listing l = null;
		foreach (Listing x in listings)
		{
			if (x.Kind == kind && x.Key == key)
			{
				l = x;
			}
		}
		BuyListing(l, kind, key, flag);
	}

	private PurchaseOptions SiteChoice(Listing l, Kind kind, int flag, List<string> log)
	{
		PurchaseOptions o = PicksFor(l.Offer);
		if (kind == Kind.Office)
		{

			int style = Math.Max(0, Math.Min(OfficeCatalog.DecorPrices.Length - 1, (flag >> 6) & 15));
			o.InteriorStyle = style;
			o.Staff = (flag >> 10) & 1;
			o.SecurityLevel = (((flag >> 20) & 1) != 0 ? 1 : 0) | (((flag >> 19) & 1) != 0 ? 2 : 0);
			o.PersonalQuarters = ((flag >> 21) & 1) != 0;
			o.Data["office.orgfont"] = ((flag >> 11) & 15).ToString();
			o.Data["office.orgcolor"] = ((flag >> 15) & 15).ToString();
			if (!string.IsNullOrEmpty(newOrgName))
			{
				o.Data["office.orgname"] = newOrgName;
			}
			log.Add("стиль " + OfficeCatalog.Decors[style] + ", помощник " + o.Staff + ", сейф/шкаф " + o.SecurityLevel + ", жильё " + o.PersonalQuarters + ", шрифт " + o.Data["office.orgfont"] + ", цвет " + o.Data["office.orgcolor"]);
			return o;
		}
		PropertyPurchaseOption[] rows = RowsFor(l.Offer);
		foreach (KeyValuePair<int, int> w in Decode(kind, flag))
		{
			if (w.Key < 0 || w.Key >= rows.Length || rows[w.Key] == null)
			{
				continue;
			}
			PropertyPurchaseOption row = rows[w.Key];
			int v = Math.Max(0, Math.Min(row.Names.Length - 1, w.Value));
			row.Apply(o, v);
			log.Add(row.Title + ": " + row.Names[v] + " $" + RP(rows, w.Key, v));
		}
		if (kind == Kind.Clubhouse && !string.IsNullOrEmpty(newClubName))
		{

			o.Data["clubhouse.namepending"] = "1";
			log.Add("Название клуба: " + newClubName + " $" + ClubNamePrice);
		}
		return o;
	}

	private void BuyListing(Listing l, Kind kind, int key, int flag)
	{
		string pre = Prefix(kind, key);
		if (l == null)
		{
			Result(false, pre + "_F_BUY_6", "listing not offered");
			return;
		}
		if (l.Owned)
		{

			RenovateListing(l, kind, lastFlag13);
			return;
		}
		if (!SmallBusinesses.CanBuy(state, l.Offer.Category))
		{
			Result(false, pre + "_F_BUY_6", "needs Hands On Car Wash first");
			return;
		}
		List<string> chosen = new List<string>();
		PurchaseOptions options = SiteChoice(l, kind, flag, chosen);
		PurchaseQuote q = quote(l.Offer, options);
		GssiLog.Write("purchase: site " + l.Offer.Id + " flag " + flag + " — " + string.Join("; ", chosen) + "; base $" + q.BasePrice + " + options $" + q.OptionsPrice + (q.TradeInCredit > 0 ? (" - trade-in $" + q.TradeInCredit + " (" + q.ReplacedBusinessId + ")") : "") + " = $" + q.Total);
		if (state.Bank < q.Total)
		{
			Result(false, pre + "_F_BUY_2", "not enough money: need " + q.Total + ", have " + state.Bank);
			return;
		}
		try
		{
			purchase(l.Offer, options);
		}
		catch (Exception ex)
		{
			GssiLog.Write("mazebank: purchase threw " + ex.Message);
		}
		bool ok = state.Businesses.TryGetValue(l.Offer.Id, out BusinessState b) && b.Owned;
		if (ok)
		{

			state.Data[RenovatedKey(b.Id)] = "1";
			if (kind == Kind.Office)
			{
				newOrgName = "";
			}
			if (kind == Kind.Clubhouse && !string.IsNullOrEmpty(newClubName))
			{
				state.Data["clubhouse.name"] = newClubName;
				state.Data.Remove("clubhouse.namepending");
				GssiLog.Write("mazebank: clubhouse name saved '" + newClubName + "'");
				newClubName = "";
			}
			Save?.Invoke();
		}
		Result(ok, ok ? (pre + "_S_BUY") : (pre + "_F_BUY_5"), (ok ? "bought " : "purchase refused ") + l.Offer.Id + " for $" + q.Total);
	}

	private void Result(bool ok, string message, string log)
	{
		GssiLog.Write("mazebank: result " + (ok ? "success" : "failed") + " — " + log);
		if (Begin("SET_DATA_SLOT"))
		{
			I(1);
			Text(ok ? "MP_OFF_S_BUY_T" : "MP_OFF_F_BUY_T", ok ? "ПОКУПКА ЗАВЕРШЕНА" : "ПОКУПКА НЕ УДАЛАСЬ");
			End();
		}
		if (Begin("SET_DATA_SLOT"))
		{
			I(2);
			Text(message, ok ? "Поздравляем с покупкой!" : "Сейчас купить этот объект нельзя.");
			End();
		}
		Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, ok ? "Click" : "Click_Fail", "WEB_NAVIGATION_SOUNDS_PHONE", true);
		pendingGo = ((site == 27) ? "WWW_DYNASTY8EXECUTIVEREALTY_COM" : "FORECLOSURES_MAZE_D_BANK_COM") + (ok ? "_S_PURCHASE_D_SUCCESS" : "_S_PURCHASE_D_FAILED");
		pendingAt = Game.GameTime + 1000;
		if (ok)
		{
			BuildListings();
		}
	}

	private static string Prefix(Kind kind, int key)
	{
		switch (kind)
		{
		case Kind.Clubhouse:
			return "MP_CLU";
		case Kind.Bunker:
			return "MP_BUN";
		case Kind.Hangar:
			return "MP_HAN";
		case Kind.Facility:
			return "MP_DBA";
		case Kind.FieldHangar:
			return "MP_FHAN";
		case Kind.Nightclub:
			return "MP_NCL";
		case Kind.Arcade:
			return "MP_ARC";
		case Kind.AutoShop:
			return "MP_AUT";
		case Kind.Salvage:
			return "MP_SVG";
		case Kind.Bail:
			return "MP_BOF";
		case Kind.Office:
			return "MP_OFF";
		case Kind.Garment:
			return "MP_HDEN";
		default:
			return (key == 1) ? "MP_HOCW" : ((key == 2) ? "MP_HH" : "MP_SOTW");
		}
	}

	private static int Bits(int v, int len)
	{
		return v & ((1 << len) - 1);
	}

	private void Go(string id)
	{
		if (Begin("GO_TO_WEBPAGE"))
		{
			Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "STRING");
			Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_WEBSITE, id);
			Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
			End();
		}
	}

	private void Call(string method, params object[] args)
	{
		if (!Begin(method))
		{
			return;
		}
		foreach (object a in args)
		{
			if (a is bool b)
			{
				B(b);
			}
			else if (a is float f)
			{
				F(f);
			}
			else if (a is int i)
			{
				I(i);
			}
		}
		End();
	}

	private bool Begin(string m)
	{
		return movie != null && Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie.Handle, m);
	}

	private static void End()
	{
		Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
	}

	private static void I(int v)
	{
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, v);
	}

	private static void Ints(int count, int v)
	{
		for (int k = 0; k < count; k++)
		{
			I(v);
		}
	}

	private static void F(float v)
	{
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_FLOAT, v);
	}

	private static void B(bool v)
	{
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, v);
	}

	private static void Lit(string v)
	{
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_LITERAL_STRING, v);
	}

	private static void PName(string v)
	{
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_PLAYER_NAME_STRING, v);
	}

	private static void Text(string label, string fallbackText)
	{
		if (!string.IsNullOrEmpty(label) && Function.Call<bool>(Hash.DOES_TEXT_LABEL_EXIST, label))
		{
			Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, label);
			Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
			return;
		}
		Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "STRING");
		Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, fallbackText ?? "");
		Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
	}

	private static int Clamp(long v)
	{
		return (int)Math.Max(0L, Math.Min(2147483647L, v));
	}

	private static bool Pressed(int c)
	{
		return Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, c);
	}

	private static bool Held(int c)
	{
		return Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 2, c);
	}

	internal void Close()
	{
		if (stage != Stage.None)
		{
			GssiLog.Write("mazebank: close");
		}
		pauseBlockUntil = Game.GameTime + 600;
		stage = Stage.None;
		movie?.Dispose();
		fonts?.Dispose();
		movie = null;
		fonts = null;
		selHandle = -1;
		pendingGo = null;
		mouseDown = false;
		newOrgName = "";
		newClubName = "";
		listings.Clear();
		state = null;
		quote = null;
		purchase = null;
		fallback = null;
	}
}
