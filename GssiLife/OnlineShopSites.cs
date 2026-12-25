using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class OnlineShopSites
{

	internal static Action Save;
	internal static Action OpenKosatka;

	internal static Action OpenTerrorbyte;

	private static readonly int[] Sites = { 10, 11, 12, 13, 15, 16, 26, 29 };

	private static readonly HashSet<int> Special = new HashSet<int> { 245, 323, 324, 357, 402, 518 };
	private const int MocIndex = 323;
	private const int AvengerIndex = 357;
	private const int KosatkaIndex = 518;
	private const int AcidLabIndex = 583;
	internal const int AvengerPrice = 3450000;
	internal const string AvengerKey = "avenger.owned";

	private static int lastSite = -1;
	private static int lastPage = -1;
	private static PlayerState lastState;
	private static int colour;
	private static int lastSel = -1;
	private static int buyingUntil;
	private static readonly HashSet<int> hinted = new HashSet<int>();
	private static int armedPage = -1;
	private static int armedUntil;
	private static int quietPage = -1;

	internal static void Reset()
	{
		lastSite = -1;
		lastPage = -1;
	}

	internal static bool Handles(int websiteId)
	{
		return Array.IndexOf(Sites, websiteId) >= 0;
	}

	internal static void Fill(int movieHandle, int websiteId, int page, PlayerState state, Action save)
	{
		if (save != null)
		{
			Save = save;
		}
		Fill(movieHandle, websiteId, page, state);
	}

	internal static void Fill(int movieHandle, int websiteId, int page, PlayerState state)
	{
		if (!Handles(websiteId))
		{
			return;
		}
		if (websiteId == lastSite && page == lastPage)
		{
			return;
		}
		int prev = websiteId == lastSite ? lastPage : -1;
		if (websiteId != lastSite)
		{
			colour = 0;
			GssiLog.Write("shop site: enter site " + websiteId + " page " + page);
		}
		lastSite = websiteId;
		lastPage = page;
		if (state != null) lastState = state;
		armedPage = -1;
		SendPrices(movieHandle, websiteId);
		if (websiteId == YachtSite.Site) YachtSite.SendPrices(movieHandle, page, state);
		if (websiteId == TerrorbyteSite.Site) TerrorbyteSite.SendPrices(movieHandle, page, state);
		if (IsVehiclePage(websiteId, page) && prev != page)
		{
			colour = 0;
			lastSel = -1;
			int idx = OnlineShopCatalog.Pages[websiteId][page];
			OnlineShopCatalog.Models.TryGetValue(idx, out string m);
			GssiLog.Write("shop site: site " + websiteId + " vehicle page " + page + " idx " + idx + " " + m + " $" + PriceOf(idx));
			if (idx != YachtSite.Index && !hinted.Contains(websiteId))
			{
				hinted.Add(websiteId);
				Say("Купить: кнопка «Купить» на сайте (нажать два раза) или ~b~Пробел~s~ на странице машины.", 5000, false);
			}
		}

		if (prev > 0 && IsBuyPage(websiteId, page) && IsVehiclePage(websiteId, prev))
		{
			GssiLog.Write("shop site: flash buy page " + page + " after vehicle page " + prev);
			Buy(movieHandle, websiteId, prev, state);
		}
	}

	private static string panelText;
	private static int panelUntil;

	private static void Say(string text, int ms, bool important)
	{
		panelText = text;
		panelUntil = Game.GameTime + ms;
		Notification.PostTicker(text.Replace("~n~", " "), isImportant: important);
	}

	internal static void Tick(int movieHandle, PlayerState state)
	{

		bool panel = panelText != null && Game.GameTime < panelUntil;
		if (panel)
		{
			GssiHint.Menu(panelText);
		}
		if (lastSite == 12 && lastPage == 1)
		{
			WarstockHome(movieHandle, state, panel);
			return;
		}

		if ((lastSite == 10 || lastSite == 16) && lastPage == 1 && !panel)
		{
			int site = lastSite;
			lastPage = -1;
			SiteCarsWindow.OpenFromSite(site, state ?? lastState);
			return;
		}
		if (lastSite < 0 || lastPage <= 0 || !IsVehiclePage(lastSite, lastPage))
		{
			return;
		}
		int index = OnlineShopCatalog.Pages[lastSite][lastPage];
		if (index == YachtSite.Index)
		{
			return;
		}
		if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, 22))
		{
			GssiLog.Write("shop site: space buy on site " + lastSite + " page " + lastPage);
			Buy(movieHandle, lastSite, lastPage, state);
		}
	}

	private static int rollHandle = -1;
	private static int rollAt;
	private static int lastRoll = -99;

	private static void WarstockHome(int movie, PlayerState state, bool panelBusy)
	{

		if (rollHandle < 0 && Game.GameTime >= rollAt && Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie, "GET_CURRENT_ROLLOVER"))
		{
			rollHandle = Function.Call<int>(Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE);
			rollAt = Game.GameTime + 500;
		}
		if (rollHandle >= 0 && Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, rollHandle))
		{
			int r = Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, rollHandle);
			rollHandle = -1;
			if (r != lastRoll)
			{
				lastRoll = r;
				GssiLog.Write("shop site: warstock home rollover " + r);
			}
		}
		if (!panelBusy)
		{
			WarstockWindow.BrowserHome(state ?? lastState);
		}
	}

	private static void OpenWindow(WarstockWindow.Page p, PlayerState state)
	{
		lastPage = -1;
		rollHandle = -1;
		GssiLog.Write("shop site: special -> warstock window " + p);
		WarstockWindow.OpenFromSite(p, state ?? lastState);
	}

	private static int FirstPageOf(int index)
	{
		int best = int.MaxValue;
		foreach (KeyValuePair<int, int> kv in OnlineShopCatalog.Pages[12])
		{
			if (kv.Value == index && kv.Key < best && !IsBuyPage(12, kv.Key)) best = kv.Key;
		}
		return best;
	}

	internal static bool OnSelection(int movieHandle, int websiteId, int page, int selection, PlayerState state, Action save)
	{
		if (save != null)
		{
			Save = save;
		}
		if (websiteId == YachtSite.Site && YachtSite.IsYachtPage(page)) return YachtSite.OnSelection(movieHandle, page, selection, state);
		if (websiteId == TerrorbyteSite.Site && TerrorbyteSite.IsPage(page)) return true;
		if (!Handles(websiteId) || !IsVehiclePage(websiteId, page) || selection < 0)
		{
			return false;
		}
		lastSel = selection;
		int index = OnlineShopCatalog.Pages[websiteId][page];
		int c = ColourOf(websiteId, index, selection);
		if (c <= 0)
		{
			if (quietPage != page)
			{
				quietPage = page;
				GssiLog.Write("shop site: site " + websiteId + " page " + page + " sel " + selection + " (not a colour)");
			}

			if (Special.Contains(index))
			{
				return false;
			}
			if (armedPage == page && Game.GameTime < armedUntil)
			{
				armedPage = -1;
				GssiLog.Write("shop site: click buy confirmed on site " + websiteId + " page " + page);
				Buy(movieHandle, websiteId, page, state ?? lastState);
				return true;
			}
			armedPage = page;
			armedUntil = Game.GameTime + 6000;
			OnlineShopCatalog.Models.TryGetValue(index, out string m);
			int p = PriceOf(index);
			Say("Купить ~b~" + Display(m ?? "") + "~s~" + (p >= 0 ? " за $" + p.ToString("N0") : "") + "?~n~Нажмите «Купить» ещё раз (или Пробел).", 6000, false);
			return false;
		}
		colour = c;
		GssiLog.Write("shop site: site " + websiteId + " page " + page + " sel " + selection + " colour " + colour);
		return true;
	}

	private static int ColourOf(int site, int index, int sel)
	{
		switch (site)
		{
		case 10:
		case 26:
		case 29:
			return sel >= 0 && sel <= 15 ? sel % 8 + 1 : 0;
		case 16:
			if (index == 278)
			{
				if (sel >= 2 && sel <= 9) return sel - 1;
				if (sel >= 10 && sel <= 17) return sel - 9;
				return 0;
			}
			return sel >= 0 && sel <= 15 ? sel % 8 + 1 : 0;
		case 12:
			return sel >= 8 && sel <= 15 ? sel - 7 : 0;
		case 11:
			return sel >= 0 && sel <= 3 ? sel % 2 + 1 : 0;
		default:
			return 0;
		}
	}

	private static void SendPrices(int movie, int site)
	{
		if (!OnlineShopCatalog.Pages.TryGetValue(site, out Dictionary<int, int> pages))
		{
			return;
		}
		int sent = 0;
		foreach (KeyValuePair<int, int> kv in pages)
		{
			int price = Special.Contains(kv.Value) ? SpecialPrice(kv.Value) : PriceOf(kv.Value);
			if (kv.Value == YachtSite.Index)
			{
				continue;
			}
			if (!Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie, "SET_PRICES"))
			{
				continue;
			}
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, kv.Key);
			if (price < 0)
			{

				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, -1);
			}
			else
			{

				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, price);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, -1);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 0);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, -1);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, -1);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, -1);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, false);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, false);
			}
			Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
			sent++;
		}

		if (site == 12 && Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie, "SET_DATA_SLOT"))
		{
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 32);
			for (int i = 0; i < 4; i++)
			{
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, -1);
			}
			Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
		}
		if (Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie, "UPDATE_TEXT"))
		{
			Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
		}
		string extra = "";
		if (site == 12)
		{
			extra = " + SET_DATA_SLOT(32,-1,-1,-1,-1); specials: MOC p" + FirstPageOf(MocIndex) + " $" + SpecialPrice(MocIndex) + ", Avenger p" + FirstPageOf(AvengerIndex) + " $" + SpecialPrice(AvengerIndex)
				+ ", Terrorbyte p" + FirstPageOf(TerrorbyteSite.Index) + " $" + SpecialPrice(TerrorbyteSite.Index) + ", Kosatka p" + FirstPageOf(KosatkaIndex) + " $" + SpecialPrice(KosatkaIndex);
		}
		GssiLog.Write("shop site: prices site " + site + " sent " + sent + extra);
	}

	internal static int PriceOf(int index)
	{
		if (index < 0 || Special.Contains(index))
		{
			return -1;
		}
		if (!OnlineShopCatalog.NotForSale.Contains(index) && OnlineShopCatalog.FixedPrices.TryGetValue(index, out int fixedPrice))
		{
			return fixedPrice;
		}
		if (OnlineShopCatalog.Models.TryGetValue(index, out string model) && OnlineShopCatalog.Prices.TryGetValue(model, out int price))
		{
			return price;
		}
		return -1;
	}

	private static bool IsVehiclePage(int site, int page)
	{
		return OnlineShopCatalog.Pages.TryGetValue(site, out Dictionary<int, int> pages) && pages.ContainsKey(page) && !IsBuyPage(site, page);
	}

	private static bool IsBuyPage(int site, int page)
	{
		switch (site)
		{
		case 16:
			return page == 34;
		case 13:
			return page == 12 || page == 26;
		case 12:
			return page == 12 || page == 60 || page == 88 || page == 108 || page == 145;
		case 29:
			return page == 17 || page == 12;
		default:
			return page == 12;
		}
	}

	private static void Buy(int movie, int site, int vehiclePage, PlayerState state)
	{
		if (Game.GameTime < buyingUntil)
		{
			GssiLog.Write("shop site: buy ignored (already buying)");
			return;
		}
		buyingUntil = Game.GameTime + 1500;
		int index = OnlineShopCatalog.Pages[site][vehiclePage];
		if (index == YachtSite.Index) { YachtSite.Buy(movie, state, Save); lastPage = -1; return; }
		if (site == TerrorbyteSite.Site && index == TerrorbyteSite.Index)
		{
			lastPage = -1;
			OpenWindow(WarstockWindow.Page.Terrorbyte, state);
			return;
		}
		OnlineShopCatalog.Models.TryGetValue(index, out string modelName);
		int price = PriceOf(index);
		GssiLog.Write("shop site: buy site " + site + " page " + vehiclePage + " sel " + lastSel + " -> " + modelName + " $" + price + " (idx " + index + ", colour " + colour + ")");
		if (Special.Contains(index) || (index == AcidLabIndex && AcidCore.Owned(state) == null))
		{
			BuySpecial(movie, site, index, state);
			return;
		}
		string err = TryPurchase(site, index, state, out string where, out int paid);
		if (err != null)
		{
			Fail(movie, site, index, err);
			return;
		}
		GoTo(movie, SuccessPage(site, index));
		Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "Click_Special", "WEB_NAVIGATION_SOUNDS_PHONE", true);
		Say("~g~Покупка:~s~ " + Display(modelName) + " за $" + paid.ToString("N0") + ".~n~" + where, 7000, true);
	}

	internal static string TryPurchase(int site, int index, PlayerState state, out string where, out int paid)
	{
		where = null;
		paid = 0;
		OnlineShopCatalog.Models.TryGetValue(index, out string modelName);
		int price = PriceOf(index);
		if (price < 0 || string.IsNullOrEmpty(modelName))
		{
			return "~r~Нет в продаже в одиночной игре.";
		}
		Model model = new Model(modelName);
		if (!model.IsInCdImage || !model.IsVehicle)
		{
			GssiLog.Write("shop site: model " + modelName + " not in game files");
			return "~r~Этой машины нет в файлах игры.";
		}
		long money = GssiEconomy.Money;
		if (money < price)
		{
			return "~r~Не хватает денег:~s~ нужно $" + price.ToString("N0") + ", есть $" + money.ToString("N0");
		}
		where = Deliver(model, site, state);
		if (where == null)
		{
			return "~r~Доставка не удалась, деньги не списаны.";
		}

		GssiEconomy.Money = money - price;
		GssiLedger.Expense("vehicles", price, SiteName(site) + ": " + Display(modelName));
		Save?.Invoke();
		paid = price;
		GssiLog.Write("shop site: bought " + modelName + " for " + price + " -> " + where);
		return null;
	}

	internal static void ResetColour() { colour = 0; }
	internal static string ModelDisplay(string modelName) { return Display(modelName); }
	internal static string SiteTitle(int site) { return SiteName(site); }

	private static bool FacilityOwned(PlayerState s)
	{
		if (s == null) return false;
		foreach (BusinessState b in s.Businesses.Values)
		{
			if (b.Owned && b.Category == FacilityCatalog.Category) return true;
		}
		return false;
	}

	internal static bool AvengerOwned(PlayerState s) => s != null && s.Data.TryGetValue(AvengerKey, out string v) && v == "1";

	private static int SpecialPrice(int index)
	{
		switch (index)
		{
		case MocIndex: return (int)MocCore.PhantomPrice;
		case AvengerIndex: return AvengerPrice;
		case TerrorbyteSite.Index: return (int)TerrorbyteCore.Price;
		case KosatkaIndex: return (int)KosatkaCore.BasePrice;
		default: return -1;
		}
	}

	private static void BuySpecial(int movie, int site, int index, PlayerState state)
	{
		GssiLog.Write("shop site: special buy site " + site + " idx " + index);
		if (state == null)
		{
			Fail(movie, site, index, "~r~Нет сохранения игры.");
			return;
		}
		switch (index)
		{
		case KosatkaIndex:
			OpenWindow(WarstockWindow.Page.Kosatka, state);
			return;
		case MocIndex:
			OpenWindow(WarstockWindow.Page.Moc, state);
			return;
		case AvengerIndex:
			OpenWindow(WarstockWindow.Page.Avenger, state);
			return;
		case AcidLabIndex:
		{

			PropertyOffer offer = AcidCore.Offer();
			state.Bank = Game.Player.Money;
			PurchaseOptions options = new PurchaseOptions();
			PurchaseQuote quote = Market.Quote(state, offer, options, new Dictionary<string, long>());
			if (state.Bank < quote.Total) { Fail(movie, site, index, "~r~Не хватает денег:~s~ нужно $" + quote.Total.ToString("N0") + ", есть $" + state.Bank.ToString("N0")); return; }
			BusinessState bought = null;
			try
			{
				bought = Market.CommitPurchase(state, offer, options, quote, null, Save);
			}
			catch (Exception ex)
			{
				GssiLog.Write("shop site: acid lab " + ex.Message);
			}
			if (bought == null)
			{
				state.Bank = Game.Player.Money;
				Fail(movie, site, index, "~r~Кислотная лаборатория не куплена.");
				return;
			}
			Game.Player.Money = (int)Math.Min(int.MaxValue, Math.Max(0L, state.Bank));
			GssiLedger.Expense(AcidCore.Category, quote.Total, "Warstock: кислотная лаборатория (Brickade 6x6)");
			Success(movie, SuccessPage(site, index), "Кислотная лаборатория (Brickade 6x6)", quote.Total, "Стоит у Freakshop; оборудование — внутри.");
			return;
		}
		case TerrorbyteSite.Index:
			OpenWindow(WarstockWindow.Page.Terrorbyte, state);
			return;
		case 324:
			Fail(movie, site, index, "~y~Это снаряжение, а не транспорт — в одиночной игре не продаётся.");
			return;
		default:
			Fail(movie, site, index, "~y~Этот транспорт покупается в меню бизнеса (F3).");
			return;
		}
	}

	internal static string BuyMoc(PlayerState state, MocCore.Configuration cfg, Action save, out long price)
	{
		price = 0;
		if (state == null) return "Нет сохранения игры.";
		if (MocCore.Owned(state)) return "MOC у вас уже есть.";
		if (BunkerCore.Owned(state) == null) return "Нужен бункер: MOC стоит только в бункере. Купите бункер (F3 → Недвижимость).";
		string bad = MocCore.Validate(cfg);
		if (bad != null) return bad;
		price = MocCore.Price(cfg);
		state.Bank = Game.Player.Money;
		if (state.Bank < price) return "Не хватает денег: нужно $" + price.ToString("N0") + ", есть $" + state.Bank.ToString("N0");
		try
		{
			MocCore.Purchase(state, cfg, save ?? Save);
		}
		catch (Exception ex)
		{
			state.Bank = Game.Player.Money;
			return "MOC не куплен: " + ex.Message;
		}
		Game.Player.Money = (int)Math.Min(int.MaxValue, Math.Max(0L, state.Bank));
		GssiLedger.Expense("bunker", price, "Warstock: MOC (" + (cfg.Hauler ? "Hauler" : "Phantom") + " Custom)");
		GssiLog.Write("shop site: bought MOC for " + price + " (hauler " + cfg.Hauler + ", bays " + cfg.Bay1 + "/" + cfg.Bay2 + "/" + cfg.Bay3 + ", color " + cfg.Color + ")");
		return null;
	}

	internal static string BuyAvenger(PlayerState state, Action save, out string where)
	{
		where = null;
		if (state == null) return "Нет сохранения игры.";
		if (AvengerOwned(state)) return "Avenger у вас уже есть (один на владельца).";
		if (!FacilityOwned(state)) return "Нужен Объект: Avenger стоит в Объекте Судного дня. Купите Объект (F3 → Недвижимость).";
		long money = GssiEconomy.Money;
		if (money < AvengerPrice) return "Не хватает денег: нужно $" + AvengerPrice.ToString("N0") + ", есть $" + money.ToString("N0");
		Model model = new Model("avenger");
		if (!model.IsInCdImage || !model.IsVehicle) return "Avenger нет в файлах игры.";
		where = Deliver(model, 12, null);
		if (where == null) return "Доставка не удалась, деньги не списаны.";
		GssiEconomy.Money = money - AvengerPrice;
		state.Data[AvengerKey] = "1";
		GssiLedger.Expense(FacilityCatalog.Category, AvengerPrice, "Warstock: Avenger");
		(save ?? Save)?.Invoke();
		GssiLog.Write("shop site: bought Avenger for " + AvengerPrice + " -> " + where);
		return null;
	}

	private static void Success(int movie, string page, string what, long price, string where)
	{
		GoTo(movie, page);
		Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "Click_Special", "WEB_NAVIGATION_SOUNDS_PHONE", true);
		Say("~g~Покупка:~s~ " + what + " за $" + price.ToString("N0") + ".~n~" + where, 7000, true);
		GssiLog.Write("shop site: bought " + what + " for " + price + " -> " + where);
	}

	private static void Fail(int movie, int site, int index, string why)
	{
		Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "Click_Fail", "WEB_NAVIGATION_SOUNDS_PHONE", true);
		if (Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie, "UPDATE_TEXT"))
		{
			Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
		}
		GoTo(movie, ErrorPage(site, index));
		Say(why, 7000, true);
		GssiLog.Write("shop site: fail site " + site + " idx " + index + ": " + why);
	}

	private static void GoTo(int movie, string alias)
	{
		if (string.IsNullOrEmpty(alias) || !Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie, "GO_TO_WEBPAGE"))
		{
			return;
		}
		Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "STRING");
		Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_WEBSITE, alias);
		Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
		Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
		lastPage = -1;
		GssiLog.Write("shop site: go to " + alias);
	}

	private static string SiteName(int site)
	{
		switch (site)
		{
		case 10: return "Legendary Motorsport";
		case 11: return "Elitás Travel";
		case 12: return "Warstock Cache & Carry";
		case 13: return "Docktease";
		case 15: return "Pedal and Metal";
		case 16: return "Southern S.A. Super Autos";
		case 26: return "Benny's";
		case 29: return "Arena War";
		default: return "Сайт " + site;
		}
	}

	private static string SuccessPage(int site, int index)
	{
		switch (site)
		{
		case 10: return "WWW_LEGENDARYMOTORSPORT_NET_S_PURCHASE_D_SUCCESS";
		case 11: return "WWW_ELITASTRAVEL_COM_S_PURCHASE_D_SUCCESS";
		case 12: return "WWW_WARSTOCK_D_CACHE_D_AND_D_CARRY_COM_S_PURCHASE_D_SUCCESS";
		case 13: return "WWW_DOCKTEASE_COM_S_PURCHASE_D_SUCCESS";
		case 15: return "WWW_PANDMCYCLES_COM_S_PURCHASE_D_SUCCESS";
		case 16: return "WWW_SOUTHERNSANANDREASSUPERAUTOS_COM_S_PURCHASE_D_SUCCESS";
		case 26: return "WWW_BENNYSORIGINALMOTORWORKS_COM_S_PURCHASE_D_SUCCESS";
		case 29: return "WWW_ARENAWAR_TV_S_VEHICLE_D_PURCHASED";
		default: return null;
		}
	}

	private static string ErrorPage(int site, int index)
	{
		switch (site)
		{
		case 10: return "WWW_LEGENDARYMOTORSPORT_NET_S_PURCHASE_D_ERROR";
		case 11: return "WWW_ELITASTRAVEL_COM_S_PURCHASE_D_ERROR";
		case 12:
			if (index == 323) return "WWW_WARSTOCK_D_CACHE_D_AND_D_CARRY_COM_S_TRUCK_D_PURCHASE_FAIL";
			if (index == 357) return "WWW_WARSTOCK_D_CACHE_D_AND_D_CARRY_COM_S_AVENGER_D_BUY_D_FAIL";
			if (index == 402) return "WWW_WARSTOCK_D_CACHE_D_AND_D_CARRY_COM_S_HACKERTRUCK_D_NOSALE";
			if (index == 518) return "WWW_WARSTOCK_D_CACHE_D_AND_D_CARRY_COM_S_SUB_D_PURCHASE_FAIL";
			return "WWW_WARSTOCK_D_CACHE_D_AND_D_CARRY_COM_S_PURCHASE_D_ERROR";
		case 13: return index == 245 ? "WWW_DOCKTEASE_COM_S_YACHT_D_PURCHASE_FAILED" : "WWW_DOCKTEASE_COM_S_PURCHASE_D_ERROR";
		case 15: return "WWW_PANDMCYCLES_COM_S_PURCHASE_D_ERROR";
		case 16: return "WWW_SOUTHERNSANANDREASSUPERAUTOS_COM_S_PURCHASE_D_ERROR";
		case 26: return "WWW_BENNYSORIGINALMOTORWORKS_COM_S_PURCHASE_D_ERROR";
		case 29: return "WWW_ARENAWAR_TV_S_PURCHASE_D_FAILED";
		default: return null;
		}
	}

	private static string Deliver(Model model, int site, PlayerState state)
	{
		if (!model.Request(5000))
		{
			GssiLog.Write("shop site: model load timeout " + model.Hash);
			return null;
		}
		Ped me = Game.Player.Character;
		Vector3 pos;
		float heading;
		string where;
		bool roadVehicle = !model.IsHelicopter && !model.IsPlane && !model.IsBoat && !model.IsBlimp;
		if (model.IsHelicopter || model.IsBlimp)
		{
			pos = new Vector3(-745.4f, -1468.6f, 5.0f);
			heading = 320f;
			where = "Вертолёт на вертодроме Веспуччи.";
		}
		else if (model.IsPlane)
		{
			pos = new Vector3(-1275.0f, -3385.0f, 13.94f);
			heading = 330f;
			where = "Самолёт в аэропорту LSIA.";
		}
		else if (model.IsBoat)
		{
			pos = WaterSpot(out heading);
			where = "Лодка у марины Пуэрто-дель-Сол.";
		}
		else
		{
			pos = RoadSpot(me.Position, out heading);
			where = "Машина ждёт на дороге рядом (метка на карте).";
		}
		Vehicle v = World.CreateVehicle(model, pos, heading);
		model.MarkAsNoLongerNeeded();
		if (v == null || !v.Exists())
		{
			GssiLog.Write("shop site: spawn failed at " + pos);
			return null;
		}
		ApplyColour(v);
		v.PlaceOnGround();
		v.IsPersistent = true;
		v.Mods.LicensePlate = "GSSI" + new Random().Next(1000, 9999);

		if (roadVehicle && site != 12 && state != null && (model.IsCar || model.IsBike || model.IsQuadBike) && TryParkInOffice(state, v, out string garage))
		{
			v.Delete();
			return garage;
		}

		if ((model.IsPlane || model.IsHelicopter) && state != null && SiteCarsWindow.HasHangar(state))
		{
			string hangarWhere = SiteCarsWindow.ParkInHangar(state, v);
			if (hangarWhere != null)
			{
				v.Delete();
				GssiLog.Write("shop site: aircraft -> hangar (" + hangarWhere + ")");
				return hangarWhere;
			}
			GssiLog.Write("shop site: hangar full, aircraft stays outside");
		}
		Blip blip = v.AddBlip();
		blip.Sprite = model.IsHelicopter ? BlipSprite.Helicopter : model.IsPlane ? BlipSprite.Plane : model.IsBoat ? BlipSprite.Boat : BlipSprite.PersonalVehicleCar;
		blip.Color = BlipColor.Blue;
		blip.Name = Display(model);
		blip.ShowRoute = roadVehicle;
		MemoryGuard.TrackBought(v);
		GssiLog.Write("shop site: spawned " + model.Hash + " at " + pos);
		return where;
	}

	private static void ApplyColour(Vehicle v)
	{
		if (colour <= 0)
		{
			return;
		}
		int combos = Function.Call<int>(Hash.GET_NUMBER_OF_VEHICLE_COLOURS, v.Handle);
		if (combos > 0)
		{
			Function.Call(Hash.SET_VEHICLE_COLOUR_COMBINATION, v.Handle, (colour - 1) % combos);
		}
	}

	private static bool TryParkInOffice(PlayerState state, Vehicle v, out string where)
	{
		where = null;
		foreach (BusinessState b in state.Businesses.Values)
		{
			if (!b.Owned || b.Category != "ceo_office" || b.Location < 0 || b.Location >= 4)
			{
				continue;
			}
			OfficeGarageState garage = new OfficeGarageState(state, b.Location);
			for (int module = 0; module < 3; module++)
			{
				int slot = garage.FirstFreeSlot(module);
				if (slot >= 0 && garage.TryPark(module, slot, VehicleSnapshot.Capture(v)))
				{
					where = "Машина в гараже офиса (этаж " + (module + 1) + ", место " + (slot + 1) + ").";
					GssiLog.Write("shop site: parked in office " + b.Location + " garage " + module + " slot " + slot);
					return true;
				}
			}
		}
		return false;
	}

	private static Vector3 RoadSpot(Vector3 near, out float heading)
	{
		Vector3 around = near + new Vector3(30f, 30f, 0f);
		OutputArgument outPos = new OutputArgument();
		OutputArgument outHeading = new OutputArgument();
		if (Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, around.X, around.Y, around.Z, outPos, outHeading, 1, 3f, 0))
		{
			Vector3 p = outPos.GetResult<Vector3>();
			if (p.DistanceTo(near) > 8f)
			{
				heading = outHeading.GetResult<float>();
				return p;
			}
		}
		heading = Game.Player.Character.Heading;
		return World.GetNextPositionOnStreet(around, true);
	}

	private static Vector3 WaterSpot(out float heading)
	{
		Vector3[] spots =
		{
			new Vector3(-840f, -1420f, 0f),
			new Vector3(-870f, -1460f, 0f),
			new Vector3(-1950f, -1300f, 0f)
		};
		heading = 140f;
		foreach (Vector3 s in spots)
		{
			OutputArgument h = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_WATER_HEIGHT, s.X, s.Y, 50f, h))
			{
				return new Vector3(s.X, s.Y, h.GetResult<float>() + 0.5f);
			}
		}
		return spots[spots.Length - 1];
	}

	private static string Display(Model model)
	{
		string label = Function.Call<string>(Hash.GET_DISPLAY_NAME_FROM_VEHICLE_MODEL, model.Hash);
		string text = string.IsNullOrEmpty(label) ? null : Game.GetLocalizedString(label);
		return string.IsNullOrEmpty(text) || text == "NULL" ? label : text;
	}

	private static string Display(string modelName)
	{
		return Display(new Model(modelName));
	}
}
