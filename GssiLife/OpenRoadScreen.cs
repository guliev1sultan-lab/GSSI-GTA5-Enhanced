using System;
using GTA;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class OpenRoadScreen
{
	private static readonly int[,] MarkerIds = new int[5, 4]
	{
		{ 23, 21, 24, 22 },
		{ 18, 17, 20, 19 },
		{ 7, 5, 8, 6 },
		{ 11, 9, 12, 10 },
		{ 15, 13, 16, 14 }
	};

	private static readonly int[] TypeIds = new int[5] { 3, 4, 1, 2, 0 };

	private static readonly int[] FirstIds = new int[5] { 21, 17, 5, 9, 13 };

	private static readonly string[] ImageGroups = new string[5] { "METH", "CRACK", "WEED", "FCASH", "FID" };

	private static readonly string[] LabelGroups = new string[5] { "METH", "CRACK", "WEED", "CASH", "FAKEID" };

	private static readonly string[] UpgradeGroups = new string[5] { "meth", "coke", "weed", "fakecash", "fake_id" };

	private Scaleform movie;

	private PlayerState state;

	private Action save;

	private int eventResult = -1;

	private int businessResult = -1;

	private int resultExpires;

	private int pendingFactory = -1;

	private int pendingLocation = -1;

	private long pendingPrice;

	private int managedType = -1;

	private BusinessState managedBusiness;

	private Action updateInterior;

	private McPurchases.Upgrade? pendingUpgrade;

	private int pendingSupplyPrice;

	private bool? pendingDistantSale;

	private int pendingSalePrice;

	private Func<bool, bool> startSale;

	private Func<bool> startResupply;

	private bool pendingResupply;

	private int pendingLifecycle;

	internal Func<bool> startSetup;

	internal bool Active => movie != null;

	internal void Open(PlayerState playerState, Action saveState)
	{
		if (Active)
		{
			return;
		}
		try
		{
			OpenMovie(playerState, saveState);
			if (Active)
			{
				FillMap();
			}
		}
		catch (Exception error)
		{
			Recover(error);
		}
	}

	internal void OpenFactory(PlayerState playerState, Action saveState, int type, BusinessState business, Action changed, Func<bool, bool> sale, Func<bool> resupply)
	{
		if (Active || business == null)
		{
			return;
		}
		try
		{
			OpenMovie(playerState, saveState);
			if (Active)
			{
				managedType = type;
				managedBusiness = business;
				LaptopExtras.Set(playerState, business);
				updateInterior = changed;
				startSale = sale;
				startResupply = resupply;
				FillFactory(showHome: true);
			}
		}
		catch (Exception error)
		{
			Recover(error);
		}
	}

	private void OpenMovie(PlayerState playerState, Action saveState)
	{
		if (!Active)
		{
			state = playerState;
			save = saveState;
			movie = new Scaleform("BIKER_BUSINESSES");
			int gameTime = Game.GameTime;
			while (!movie.IsLoaded && Game.GameTime - gameTime < 3000)
			{
				Script.Wait(0);
			}
			if (!movie.IsLoaded)
			{
				Close();
				Notification.PostTicker("~r~The Open Road не загрузился.", isImportant: true);
			}
		}
	}

	private void FillFactory(bool showHome)
	{
		McFactoryCatalog.Factory factory = McFactoryCatalog.Factories[managedType];
		BusinessState businessState = managedBusiness;
		int num = MarkerIds[managedType, Math.Min(businessState.Location, MarkerIds.GetLength(1) - 1)];
		int num2 = num - FirstIds[managedType] + 1;
		string text = "MP_BWH_" + ImageGroups[managedType] + "_" + num2 + "D";
		string text2 = "MP_BWH_" + LabelGroups[managedType] + "_" + num2;
		movie.CallFunction("SET_PLAYER_DATA", "Franklin", true);
		int num3 = ((McSupplies.Remaining(state, businessState) == 0 && businessState.Active) ? McSupplies.Price(businessState) : 0);
		McProduction.Rules rules = McProduction.Table[managedType];
		int num4 = Math.Min(rules.Capacity, Math.Max(0, businessState.Stock)) * rules.Value(businessState);
		int num5 = McSales.Status(state, managedType, businessState);
		bool flag = McSales.SetUp(state, businessState);
		int num6 = ((rules.Capacity > 0) ? ((int)Math.Round((double)Math.Min(rules.Capacity, Math.Max(0, businessState.Stock)) * 100.0 / (double)rules.Capacity)) : 0);
		int num7 = Math.Max(0, Math.Min(100, (int)Math.Round((double)businessState.Supplies * 100.0 / 100.0)));
		movie.CallFunction("ADD_BUSINESS", 1, TypeIds[managedType], text, text2, text, num5, 0, 0, num6, num4, num7, flag, 0, 0, 0, flag || businessState.Supplies < 100, num3);
		movie.CallFunction("ADD_BUSINESS_STATS", 1, 0, 0, 0, 0, 0);
		AddUpgrade(1, "OR_UPG_0", factory.EquipmentPrice, "_upg_0", businessState.EquipmentLevel > 0);
		AddUpgrade(3, "OR_UPG_1", factory.StaffPrice, "_upg_2", businessState.Staff > 0);
		AddUpgrade(2, "OR_UPG_2", factory.SecurityPrice, "_upg_1", businessState.SecurityLevel > 0);
		movie.CallFunction("ADD_BUSINESS_BUYER", 1, 1, "OR_BYR_DETAILS2", "OR_GOODS_BYR2", McSales.Quote(managedType, businessState, distant: false));
		movie.CallFunction("ADD_BUSINESS_BUYER", 1, 2, "OR_BYR_DETAILS1", "OR_GOODS_BYR1", McSales.Quote(managedType, businessState, distant: true));
		bool flag2 = startSale != null && businessState.Active && businessState.Stock > 0 && McSales.Read(state) == null;
		movie.CallFunction("SET_BUSINESS_BUYER_STATUS", 1, 1, flag2);
		movie.CallFunction("SET_BUSINESS_BUYER_STATUS", 1, 2, flag2);
		movie.CallFunction("SET_START_PRODUCTION_STATUS", flag);
		if (showHome)
		{
			movie.CallFunction("showScreen", 5);
		}
	}

	private void AddUpgrade(int id, string label, int price, string imageSuffix, bool installed)
	{
		movie.CallFunction("ADD_BUSINESS_UPGRADE", 1, id, label, price, UpgradeGroups[managedType] + imageSuffix);
		movie.CallFunction("SET_BUSINESS_UPGRADE_STATUS", 1, id, installed);
	}

	private void FillMap()
	{
		for (int i = 0; i < McFactoryCatalog.Factories.Length; i++)
		{
			McFactoryCatalog.Factory factory = McFactoryCatalog.Factories[i];
			for (int j = 0; j < factory.Sites.Length && j < MarkerIds.GetLength(1); j++)
			{

				BusinessState businessState = OwnedAt(state, factory.Category, j);
				int num = MarkerIds[i, j];
				int num2 = num - FirstIds[i] + 1;
				string text = "MP_BWH_" + ImageGroups[i] + "_" + num2 + "D";
				string text2 = "MP_BWH_" + LabelGroups[i] + "_" + num2;
				string text3 = ((i == 1 || i == 3) ? ("MP_BWH_" + ImageGroups[i] + "_0" + num2 + "D") : text);
				bool flag = businessState != null && businessState.Location == j;
				int num3 = (int)McPurchases.Price(state, factory, j);
				movie.CallFunction("ADD_BUSINESS", num, TypeIds[i], text, text2, text3, flag ? 1 : 0, factory.Sites[j].Price, num3, 0, 0, 0, false, 0, 0, 0, true, 0);
			}
		}
		movie.CallFunction("SET_PLAYER_DATA", "Franklin", true);
		movie.CallFunction("showScreen", 0);
	}

	internal void Tick()
	{
		try
		{
			TickMovie();
		}
		catch (Exception error)
		{
			Recover(error);
		}
	}

	private void TickMovie()
	{

		if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_RELEASED, 2, 237) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_RELEASED, 2, 201))
		{
			movie?.CallFunction("SET_INPUT_RELEASE_EVENT", 201f, -1f, -1f, -1f, -1f);
		}
		if (!Active)
		{
			return;
		}
		Game.DisableAllControlsThisFrame();

		Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
		float num = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 239);
		float num2 = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 240);
		movie.CallFunction("SET_MOUSE_INPUT", num, num2);
		ScreenFade.Draw(movie);
		ScreenInput.Wheel(movie);
		if (Pressed(200) || Pressed(202) || Pressed(238))
		{
			if (pendingFactory >= 0 || pendingUpgrade.HasValue || pendingSupplyPrice > 0 || pendingDistantSale.HasValue || pendingResupply)
			{
				CancelPurchase();
			}
			else
			{
				Close();
			}
			return;
		}
		if (Game.GameTime >= resultExpires)
		{
			eventResult = (businessResult = -1);
		}
		if (eventResult < 0 && businessResult < 0)
		{
			if (Pressed(189))
			{
				movie.CallFunction("SET_INPUT_EVENT", 189);
			}
			if (Pressed(190))
			{
				movie.CallFunction("SET_INPUT_EVENT", 190);
			}
			if (Pressed(237) || Pressed(201))
			{
				movie.CallFunction("SET_INPUT_EVENT", 201f, -1f, -1f, -1f, -1f);
				eventResult = RequestResult("GET_CURRENT_SELECTION");
				businessResult = RequestResult("GET_SELECTED_BUSINESS_ID");
				resultExpires = Game.GameTime + 1000;
			}
		}
		if (eventResult >= 0 && businessResult >= 0 && Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, eventResult) && Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, businessResult))
		{
			int num3 = Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, eventResult);
			int num4 = Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, businessResult);
			eventResult = (businessResult = -1);
			GssiLog.Write("open road: selection " + num3 + " business " + num4 + ((managedType >= 0) ? (" (factory " + managedType + ")") : ""));
			if (managedType >= 0)
			{
				HandleFactorySelection(num3);
			}
			else if (pendingFactory >= 0 && num3 == 101)
			{
				ConfirmPurchase();
			}
			else if (pendingFactory >= 0 && (num3 == 102 || num3 == 151515))
			{
				CancelPurchase();
			}
			else if (pendingFactory < 0 && num3 == 2001)
			{
				AskPurchase(num4);
			}
		}
	}

	private void HandleFactorySelection(int selection)
	{
		if (pendingResupply)
		{
			if (selection == 102)
			{
				CancelPurchase();
			}
			if (selection == 101)
			{
				ConfirmResupply();
			}
			return;
		}
		if (pendingDistantSale.HasValue)
		{
			if (selection == 102)
			{
				CancelPurchase();
			}
			if (selection == 101)
			{
				ConfirmSale();
			}
			return;
		}
		if (pendingSupplyPrice > 0)
		{
			if (selection == 102)
			{
				CancelPurchase();
			}
			if (selection == 101)
			{
				ConfirmSupplyOrder();
			}
			return;
		}
		if (pendingUpgrade.HasValue)
		{
			if (selection == 102)
			{
				CancelPurchase();
			}
			if (selection == 101)
			{
				ConfirmUpgrade();
			}
			return;
		}
		if (pendingLifecycle != 0)
		{
			int what = pendingLifecycle;
			CancelPurchase();
			pendingLifecycle = 0;
			if (selection == 101)
			{
				ConfirmLifecycle(what);
			}
			return;
		}
		McFactoryCatalog.Factory factory = McFactoryCatalog.Factories[managedType];
		switch (selection)
		{
		case 3002:
			if (!McSales.SetUp(state, managedBusiness))
			{
				Overlay("OR_UPGR_NS", "Сначала обустройте это предприятие, потом покупайте улучшения.");
			}
			else if (McSales.Shut(state, managedBusiness))
			{
				Overlay("OR_UPGR_RES", "Сначала возобновите производство, потом покупайте улучшения.");
			}
			break;
		case 3003:
			AskLifecycle(3003, "OR_BUS_SETUP", "Обустроить это предприятие?");
			break;
		case 3005:
			if (McSupplies.Remaining(state, managedBusiness) > 0)
			{
				Overlay("UA_CANT_SDOWN", "Нельзя остановить предприятие, пока везут сырьё.");
			}
			else
			{
				AskLifecycle(3005, "OR_STOP_PROD", "Весь товар будет потерян. Остановить предприятие?");
			}
			break;
		case 3006:
			if (!McSales.SetUp(state, managedBusiness))
			{
				Overlay("OR_BS_NOT_SETUP", "Сначала обустройте предприятие.");
			}
			else
			{
				AskLifecycle(3006, (managedBusiness.Supplies <= 0) ? "OR_START_PRD_NS" : "OR_START_PROD", "Начать производство?");
			}
			break;
		case 3008:
			AskUpgrade(McPurchases.Upgrade.Equipment, "Оборудование", factory.EquipmentPrice, managedBusiness.EquipmentLevel);
			break;
		case 3009:
			AskUpgrade(McPurchases.Upgrade.Staff, "Персонал", factory.StaffPrice, managedBusiness.Staff);
			break;
		case 3010:
			AskUpgrade(McPurchases.Upgrade.Security, "Охрана", factory.SecurityPrice, managedBusiness.SecurityLevel);
			break;
		default:
			if (selection != 3012)
			{
				switch (selection)
				{
				case 3014:
					AskSupplyOrder();
					break;
				case 3015:
					AskResupply();
					break;
				case 999:
					movie.CallFunction("showScreen", 4);
					break;
				default:
					if (selection != 3013)
					{
						break;
					}
					goto case 3004;
				case 3004:
				case 3007:
					GssiLog.Write("Open Road: button " + selection + " has no action in the game either");
					break;
				}
				break;
			}
			goto case 3011;
		case 3011:
			AskSale(selection == 3012);
			break;
		}
	}

	private static string L(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private void Overlay(string label, string fallback)
	{
		movie.CallFunction("SHOW_OVERLAY", L(label, fallback), "OR_OVRLY_OK", "");
	}

	private void AskLifecycle(int what, string label, string fallback)
	{
		pendingLifecycle = what;
		movie.CallFunction("SHOW_OVERLAY", L(label, fallback), "WHOUSE_CONF", "WHOUSE_CANC");
	}

	private void ConfirmLifecycle(int what)
	{
		BusinessState businessState = managedBusiness;
		try
		{
			switch (what)
			{
			case 3003:
				if (startSetup != null && startSetup())
				{
					Close();
				}
				else
				{
					Notification.PostTicker("~y~Не удалось начать обустройство.", isImportant: true);
				}
				return;
			case 3005:
				businessState.Stock = 0;
				businessState.Active = false;
				state.Data[McSales.SetupKey(businessState)] = "1";
				state.Data[McSales.ShutKey(businessState)] = "1";
				break;
			case 3006:
				businessState.Active = true;
				state.Data.Remove(McSales.ShutKey(businessState));
				break;
			}
			save();
			if (updateInterior != null)
			{
				updateInterior();
			}
			FillFactory(showHome: false);
		}
		catch (Exception ex)
		{
			GssiLog.Write("Open Road business state: " + ex.Message);
		}
	}

	private void AskResupply()
	{
		if (startResupply == null || !managedBusiness.Active || managedBusiness.Supplies >= 100 || McSupplies.Remaining(state, managedBusiness) > 0 || McSales.Read(state) != null)
		{
			Notification.PostTicker("~y~Добыча сырья сейчас недоступна.", isImportant: true);
			return;
		}
		pendingResupply = true;
		movie.CallFunction("SHOW_OVERLAY", L("OR_STEAL_SUP", "Начать добычу сырья?"), "WHOUSE_CONF", "WHOUSE_CANC");
	}

	private void ConfirmResupply()
	{
		CancelPurchase();
		try
		{
			if (startResupply != null && startResupply())
			{
				Close();
			}
			else
			{
				Notification.PostTicker("~y~Не удалось начать добычу сырья.", isImportant: true);
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("MC resupply start failed: " + ex.Message);
			Notification.PostTicker("~r~Не удалось сохранить задание.", isImportant: true);
		}
	}

	private void AskSale(bool distant)
	{
		int num = McSales.Quote(managedType, managedBusiness, distant);
		if (num <= 0 || !managedBusiness.Active || McSales.Read(state) != null || startSale == null)
		{
			Notification.PostTicker("~y~Нет товара или уже идёт продажа MC.", isImportant: true);
			return;
		}
		pendingDistantSale = distant;
		pendingSalePrice = num;
		movie.CallFunction("SHOW_OVERLAY", L("OR_SELL_GD", "Продать товар?") + " " + (distant ? "Дальняя" : "Местная") + " — $" + num.ToString("N0"), "WHOUSE_CONF", "WHOUSE_CANC");
	}

	private void ConfirmSale()
	{
		bool value = pendingDistantSale.Value;
		int num = pendingSalePrice;
		CancelPurchase();
		try
		{
			if (McSales.Quote(managedType, managedBusiness, value) != num || !startSale(value))
			{
				Notification.PostTicker("~y~Цена изменилась или продажа недоступна.", isImportant: true);
				FillFactory(showHome: false);
			}
			else
			{
				Close();
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("MC sale reservation failed: " + ex.Message);
			Notification.PostTicker("~r~Не удалось начать продажу.", isImportant: true);
		}
	}

	private void AskSupplyOrder()
	{
		int num = McSupplies.Remaining(state, managedBusiness);
		if (num > 0)
		{
			Notification.PostTicker("Сырьё в пути: " + (num + 59999) / 60000 + " мин.", isImportant: true);
			return;
		}
		if (!managedBusiness.Active || McSupplies.Price(managedBusiness) == 0)
		{
			Notification.PostTicker("~y~Заказ сырья сейчас недоступен.", isImportant: true);
			return;
		}
		pendingSupplyPrice = McSupplies.Price(managedBusiness);
		movie.CallFunction("SHOW_OVERLAY", L("OR_BUY_SUP", "Заказать сырьё за $~1~?").Replace("~1~", pendingSupplyPrice.ToString("N0")), "WHOUSE_CONF", "WHOUSE_CANC");
	}

	private void ConfirmSupplyOrder()
	{
		int quotedPrice = pendingSupplyPrice;
		CancelPurchase();
		state.Bank = Game.Player.Money;
		try
		{
			if (!McSupplies.TryOrder(state, managedBusiness, quotedPrice, save))
			{
				Notification.PostTicker("~r~Заказ недоступен. Проверьте цену и баланс.", isImportant: true);
				return;
			}
			Game.Player.Money = (int)state.Bank;
			FillFactory(showHome: false);
			Notification.PostTicker("Сырьё заказано. Доставка через 10 минут.", isImportant: true);
		}
		catch (Exception ex)
		{
			GssiLog.Write("MC supplies order failed: " + ex.Message);
			Notification.PostTicker("~r~Не удалось сохранить заказ сырья.", isImportant: true);
		}
	}

	internal void RefreshFactory()
	{
		if (!Active || managedType < 0)
		{
			return;
		}
		try
		{
			FillFactory(showHome: false);
		}
		catch (Exception error)
		{
			Recover(error);
		}
	}

	private void AskUpgrade(McPurchases.Upgrade upgrade, string title, int price, int installed)
	{
		if (installed <= 0)
		{
			pendingUpgrade = upgrade;
			movie.CallFunction("SHOW_OVERLAY", L("OR_BUY_UPGR", "Купить улучшение?") + " " + title + " — $" + price.ToString("N0"), "WHOUSE_CONF", "WHOUSE_CANC");
		}
	}

	private void ConfirmUpgrade()
	{
		McPurchases.Upgrade value = pendingUpgrade.Value;
		CancelPurchase();
		McFactoryCatalog.Factory factory = McFactoryCatalog.Factories[managedType];
		state.Bank = Game.Player.Money;
		try
		{
			if (!McPurchases.TryBuyUpgrade(state, factory, managedBusiness, value, save))
			{
				Notification.PostTicker("~r~Улучшение недоступно. Проверьте баланс.", isImportant: true);
				return;
			}
			Game.Player.Money = (int)state.Bank;
			if (updateInterior != null)
			{
				updateInterior();
			}
			FillFactory(showHome: false);
		}
		catch (Exception ex)
		{
			GssiLog.Write("Open Road upgrade failed: " + ex.Message);
			Notification.PostTicker("~r~Не удалось сохранить улучшение.", isImportant: true);
		}
	}

	private static bool Pressed(int control)
	{
		return Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, control) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, control);
	}

	private int RequestResult(string method)
	{
		if (!Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie.Handle, method))
		{
			return -1;
		}
		return Function.Call<int>(Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE);
	}

	private static bool TryRead(ref int handle, out int value)
	{
		value = -1;
		if (handle < 0 || !Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, handle))
		{
			return false;
		}
		value = Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, handle);
		handle = -1;
		return true;
	}

	private void AskPurchase(int id)
	{
		if (!TryResolveMarker(id, out var type, out var location))
		{
			GssiLog.Write("open road: unknown business id " + id);
			return;
		}
		McFactoryCatalog.Factory factory = McFactoryCatalog.Factories[type];

		BusinessState mine = OwnedAt(state, factory.Category, location);
		if (mine != null && ManageHook != null)
		{
			PlayerState st = state;
			Action sv = save;
			GssiLog.Write("open road: manage " + mine.Id);
			Close();
			ManageHook(this, st, sv, type, mine);
			return;
		}
		bool single = PropertyRegistry.SingleOwner(factory.Category);
		BusinessState businessState = single ? McPurchases.Owned(state, factory.Category) : null;
		if (mine == null && McPurchases.Owned(state, "mc_clubhouse") == null)
		{

			GssiLog.Write("open road: buy blocked - no clubhouse");
			Overlay("OR_NO_CLUBH", "Нужен клубхаус МК. Купите его на сайте Maze Bank Foreclosures.");
			return;
		}
		if (mine == null)
		{
			if (businessState != null && McSupplies.Remaining(state, businessState) > 0)
			{
				Notification.PostTicker("Дождитесь доставки сырья перед переездом.", isImportant: true);
				return;
			}
			pendingFactory = type;
			pendingLocation = location;
			pendingPrice = McPurchases.Price(state, factory, location);
			movie.CallFunction("SHOW_OVERLAY", L("OR_BUY_BUS", "Купить предприятие?") + " " + factory.Sites[location].Area + " — $" + pendingPrice.ToString("N0"), "WHOUSE_CONF", "WHOUSE_CANC");
		}
	}

	internal static Action<OpenRoadScreen, PlayerState, Action, int, BusinessState> ManageHook;

	private static BusinessState OwnedAt(PlayerState s, string category, int location)
	{
		foreach (BusinessState v in s.Businesses.Values)
		{
			if (v.Owned && v.Category == category && v.Location == location)
			{
				return v;
			}
		}
		return null;
	}

	internal static bool TryResolveMarker(int id, out int type, out int location)
	{
		for (type = 0; type < MarkerIds.GetLength(0); type++)
		{
			for (location = 0; location < MarkerIds.GetLength(1); location++)
			{
				if (MarkerIds[type, location] == id)
				{
					return true;
				}
			}
		}
		type = (location = -1);
		return false;
	}

	private void ConfirmPurchase()
	{
		int num = pendingFactory;
		int location = pendingLocation;
		long num2 = pendingPrice;
		CancelPurchase();
		McFactoryCatalog.Factory factory = McFactoryCatalog.Factories[num];
		state.Bank = Game.Player.Money;
		if (McPurchases.Owned(state, "mc_clubhouse") == null)
		{
			Notification.PostTicker("~r~Нужен клубхаус МК~s~ — купите его на сайте Maze Bank Foreclosures.", isImportant: true);
			return;
		}
		if (McPurchases.Price(state, factory, location) != num2 || state.Bank < num2)
		{
			Notification.PostTicker("~r~Покупка недоступна. Проверьте цену и баланс.", isImportant: true);
			return;
		}
		try
		{
			if (McPurchases.TryBuy(state, factory, location, save))
			{
				Game.Player.Money = (int)state.Bank;
				FillMap();
				Notification.PostTicker("~g~Предприятие куплено и активировано.", isImportant: true);
				GssiLog.Write("open road: bought " + factory.Category + " at " + location);
			}
			else
			{
				Notification.PostTicker("~y~Покупка не прошла: проверьте баланс или район банды.", isImportant: true);
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("Open Road purchase failed: " + ex.Message);
			Notification.PostTicker("~r~Не удалось сохранить покупку.", isImportant: true);
		}
	}

	private void CancelPurchase()
	{
		pendingFactory = (pendingLocation = -1);
		pendingUpgrade = null;
		pendingSupplyPrice = 0;
		pendingDistantSale = null;
		pendingResupply = false;
		eventResult = (businessResult = -1);
		movie.CallFunction("HIDE_OVERLAY");
	}

	internal void Close()
	{
		Scaleform scaleform = movie;
		movie = null;
		state = null;
		save = null;
		managedType = -1;
		managedBusiness = null;
		LaptopExtras.Clear();
		updateInterior = null;
		pendingUpgrade = null;
		pendingSupplyPrice = 0;
		pendingDistantSale = null;
		startSale = null;
		startResupply = null;
		pendingResupply = false;
		pendingFactory = (pendingLocation = -1);
		eventResult = (businessResult = -1);
		try
		{
			scaleform?.Dispose();
		}
		catch (Exception ex)
		{
			GssiLog.Write("Open Road movie disposal: " + ex.Message);
		}
	}

	private void Recover(Exception error)
	{
		GssiLog.Write("Open Road terminal: " + error.Message);
		Close();
		Notification.PostTicker("~r~The Open Road закрылся из-за ошибки. Откройте ноутбук снова.", isImportant: true);
	}
}
