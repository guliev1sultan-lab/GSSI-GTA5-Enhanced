using System;
using System.Collections.Generic;
using System.Globalization;
using GssiBiz.Core;
using GssiBiz.Models;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiBiz.World;

internal sealed class BusinessInteractionController : IDisposable
{
	private enum InteractionView
	{
		None,
		PurchaseConfirmation,
		Manage,
		InteriorManage,
		Overview,
		Financial,
		UpgradeConfirmation,
		Staff,
		StaffConfirmation,
		Marketing,
		MarketingConfirmation,
		SaleConfirmation
	}

	private enum StaffAction
	{
		Hire,
		Fire
	}

	private const float InteriorInteractionDistance = 1.5f;

	private readonly IReadOnlyList<BusinessDefinition> definitions;

	private readonly BusinessManager manager;

	private readonly SaveService saveService;

	private readonly GssiBonusService gssiBonus;

	private readonly BusinessStaffService staff;

	private readonly BusinessMarketingService marketing;

	private readonly BusinessValueService valuation;

	private readonly BusinessReputationService reputation;

	private readonly GssiBizSettings settings;

	private readonly BusinessInstructionalButtons buttons = new BusinessInstructionalButtons();

	private readonly List<BusinessDefinition> candidates = new List<BusinessDefinition>();

	private BusinessDefinition nearest;

	private BusinessDefinition menuBusiness;

	private InteractionView view;

	private StaffAction pendingStaffAction;

	private BusinessStaffRole pendingStaffRole;

	private MarketingCampaignTier pendingMarketingTier;

	private bool nearestIsInterior;

	private bool menuAtInterior;

	private int selectedIndex;

	private int nextCandidateScanAt;

	public bool IsMenuOpen => view != InteractionView.None;

	public BusinessInteractionController(IReadOnlyList<BusinessDefinition> definitions, BusinessManager manager, SaveService saveService, GssiBonusService gssiBonus, BusinessStaffService staff, BusinessMarketingService marketing, BusinessReputationService reputation, BusinessValueService valuation, GssiBizSettings settings)
	{
		this.definitions = definitions;
		this.manager = manager;
		this.saveService = saveService;
		this.gssiBonus = gssiBonus;
		this.staff = staff;
		this.marketing = marketing;
		this.valuation = valuation;
		this.reputation = reputation;
		this.settings = settings;
	}

	public void Tick()
	{
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists() || character.IsDead || Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE))
		{
			CloseMenu();
			return;
		}
		Vector3 position = character.Position;
		if (Game.GameTime >= nextCandidateScanAt)
		{
			RebuildCandidates(position);
		}
		FindNearest(position, out var closestSquared);
		float num = (nearestIsInterior ? 1.5f : settings.InteractionDistance);
		if (nearest == null || closestSquared > num * num)
		{
			CloseMenu();
			return;
		}
		if (view != 0 && (menuBusiness != nearest || menuAtInterior != nearestIsInterior))
		{
			CloseMenu();
		}
		if (view == InteractionView.None)
		{
			ShowNearbyHelp(nearest, nearestIsInterior);
		}
		else
		{
			ShowMenu();
		}
	}

	public bool HandleInput(BusinessInputAction action)
	{
		if (saveService.IsSaving)
		{
			return false;
		}
		if (view == InteractionView.None)
		{
			if (action != 0 || nearest == null || !IsPlayerNear(nearest, nearestIsInterior))
			{
				return false;
			}
			menuBusiness = nearest;
			menuAtInterior = nearestIsInterior;
			selectedIndex = 0;
			view = ((!manager.IsOwned(nearest.Id)) ? InteractionView.PurchaseConfirmation : (menuAtInterior ? InteractionView.InteriorManage : InteractionView.Manage));
			return false;
		}
		switch (action)
		{
		case BusinessInputAction.Cancel:
			if (view == InteractionView.UpgradeConfirmation)
			{
				ReturnToManagement(3, 0);
			}
			else if (view == InteractionView.StaffConfirmation)
			{
				view = InteractionView.Staff;
				selectedIndex = 0;
			}
			else if (view == InteractionView.Staff)
			{
				ReturnToManagement(1, StaffManagementIndex());
			}
			else if (view == InteractionView.MarketingConfirmation)
			{
				view = InteractionView.Marketing;
				selectedIndex = 0;
			}
			else if (view == InteractionView.Marketing)
			{
				ReturnToManagement(2, MarketingManagementIndex());
			}
			else if (view == InteractionView.SaleConfirmation)
			{
				ReturnToManagement(5, SaleManagementIndex());
			}
			else if (view == InteractionView.Overview || view == InteractionView.Financial)
			{
				ReturnToManagement((view != InteractionView.Overview) ? 4 : 0, 0);
			}
			else
			{
				CloseMenu();
			}
			return false;
		case BusinessInputAction.Up:
		case BusinessInputAction.Down:
		case BusinessInputAction.Left:
		case BusinessInputAction.Right:
		{
			int num = MenuItemCount();
			int num2 = ((action != BusinessInputAction.Up && action != BusinessInputAction.Left) ? 1 : (-1));
			selectedIndex = (selectedIndex + num2 + num) % num;
			return false;
		}
		default:
			return false;
		case BusinessInputAction.Activate:
		case BusinessInputAction.Accept:
			switch (view)
			{
			case InteractionView.PurchaseConfirmation:
				return ConfirmPurchase();
			case InteractionView.Manage:
				return SelectManagementItem();
			case InteractionView.UpgradeConfirmation:
				return ConfirmUpgrade();
			case InteractionView.Staff:
				return SelectStaffItem();
			case InteractionView.StaffConfirmation:
				return ConfirmStaffAction();
			case InteractionView.Marketing:
				return SelectMarketingItem();
			case InteractionView.MarketingConfirmation:
				return ConfirmMarketingCampaign();
			case InteractionView.SaleConfirmation:
				return ConfirmSale();
			case InteractionView.InteriorManage:
				return SelectInteriorManagementItem();
			case InteractionView.Overview:
			case InteractionView.Financial:
				ReturnToManagement((view != InteractionView.Overview) ? 4 : 0, 0);
				return false;
			default:
				return false;
			}
		}
	}

	public void CloseMenu()
	{
		view = InteractionView.None;
		selectedIndex = 0;
		menuBusiness = null;
		menuAtInterior = false;
	}

	public void Dispose()
	{
		buttons.Dispose();
	}

	private void FindNearest(Vector3 player, out float closestSquared)
	{
		closestSquared = float.MaxValue;
		nearest = null;
		nearestIsInterior = false;
		for (int i = 0; i < candidates.Count; i++)
		{
			BusinessDefinition businessDefinition = candidates[i];
			float num = DistanceSquared(player, businessDefinition.PurchaseInteractionPoint);
			if (num < closestSquared)
			{
				closestSquared = num;
				nearest = businessDefinition;
				nearestIsInterior = false;
			}
			if (manager.IsOwned(businessDefinition.Id) && businessDefinition.InteriorManagementPoint != null)
			{
				num = DistanceSquared(player, businessDefinition.InteriorManagementPoint);
				if (!(num >= closestSquared))
				{
					closestSquared = num;
					nearest = businessDefinition;
					nearestIsInterior = true;
				}
			}
		}
	}

	private void RebuildCandidates(Vector3 player)
	{
		candidates.Clear();
		float num = Math.Max(settings.InteractionDistance, 1.5f) + 20f;
		float num2 = num * num;
		for (int i = 0; i < definitions.Count; i++)
		{
			BusinessDefinition businessDefinition = definitions[i];
			bool num3 = DistanceSquared(player, businessDefinition.PurchaseInteractionPoint) <= num2;
			bool flag = manager.IsOwned(businessDefinition.Id) && businessDefinition.InteriorManagementPoint != null && DistanceSquared(player, businessDefinition.InteriorManagementPoint) <= num2;
			if (num3 || flag)
			{
				candidates.Add(businessDefinition);
			}
		}
		nextCandidateScanAt = Game.GameTime + ((candidates.Count == 0) ? 750 : 250);
	}

	private bool ConfirmPurchase()
	{
		if (selectedIndex != 0)
		{
			CloseMenu();
			return false;
		}
		if (!IsPlayerNear(menuBusiness, menuAtInterior))
		{
			CloseMenu();
			return false;
		}

		if (GssiBizShop.Buy(menuBusiness, "marker", out var error))
		{
			CloseMenu();
			return true;
		}
		return false;
	}

	private bool SelectManagementItem()
	{
		bool flag = manager.GetUpgradeLevel(menuBusiness.Id) < 3;
		if (flag && selectedIndex == 0)
		{
			view = InteractionView.UpgradeConfirmation;
			selectedIndex = 0;
			return false;
		}
		int num = (flag ? 1 : 0);
		if (selectedIndex == num)
		{
			view = InteractionView.Staff;
			selectedIndex = 0;
			return false;
		}
		if (selectedIndex == num + 1)
		{
			view = InteractionView.Marketing;
			selectedIndex = 0;
			return false;
		}
		if (selectedIndex == num + 2)
		{
			return OpenSaleConfirmation();
		}
		CloseMenu();
		return false;
	}

	private bool SelectInteriorManagementItem()
	{
		switch (selectedIndex)
		{
		case 0:
			view = InteractionView.Overview;
			break;
		case 1:
			view = InteractionView.Staff;
			break;
		case 2:
			view = InteractionView.Marketing;
			break;
		case 3:
			if (manager.GetUpgradeLevel(menuBusiness.Id) >= 3)
			{
				Notification.PostTicker("~b~БИЗНЕСЫ~s~~n~Бизнес уже на максимальном уровне.", isImportant: false, cacheMessage: false);
				return false;
			}
			view = InteractionView.UpgradeConfirmation;
			break;
		case 4:
			view = InteractionView.Financial;
			break;
		case 5:
			return OpenSaleConfirmation();
		default:
			CloseMenu();
			return false;
		}
		selectedIndex = 0;
		return false;
	}

	private bool SelectMarketingItem()
	{
		if (marketing.GetActiveCampaign(menuBusiness.Id) != null || selectedIndex == 3)
		{
			ReturnToManagement(2, MarketingManagementIndex());
			return false;
		}
		pendingMarketingTier = ((selectedIndex == 0) ? MarketingCampaignTier.Local : ((selectedIndex == 1) ? MarketingCampaignTier.Regional : MarketingCampaignTier.Premium));
		view = InteractionView.MarketingConfirmation;
		selectedIndex = 0;
		return false;
	}

	private bool ConfirmMarketingCampaign()
	{
		if (selectedIndex != 0)
		{
			view = InteractionView.Marketing;
			selectedIndex = 0;
			return false;
		}
		if (!IsPlayerNear(menuBusiness, menuAtInterior))
		{
			CloseMenu();
			return false;
		}
		if (marketing.TryStartCampaign(menuBusiness, pendingMarketingTier, out var campaign, out var error))
		{
			string text = (campaign.WeakResult ? "Слабый отклик клиентов" : "Реклама запущена");
			Notification.PostTicker("~g~" + text + ".~s~~n~" + menuBusiness.Name + "~n~Доход +" + Percent(campaign.EffectBasisPoints) + " на " + campaign.RemainingPayouts + " дн. выплат.", isImportant: false, cacheMessage: false);
			view = InteractionView.Marketing;
			selectedIndex = 0;
			return false;
		}
		Notification.PostTicker("~b~БИЗНЕСЫ~s~~n~" + error, isImportant: false, cacheMessage: false);
		return false;
	}

	private bool SelectStaffItem()
	{
		if (selectedIndex == 4)
		{
			ReturnToManagement(1, StaffManagementIndex());
			return false;
		}
		pendingStaffAction = ((selectedIndex >= 2) ? StaffAction.Fire : StaffAction.Hire);
		pendingStaffRole = ((selectedIndex == 0 || selectedIndex == 2) ? BusinessStaffRole.Employee : BusinessStaffRole.Manager);
		view = InteractionView.StaffConfirmation;
		selectedIndex = 0;
		return false;
	}

	private bool ConfirmStaffAction()
	{
		if (selectedIndex != 0)
		{
			view = InteractionView.Staff;
			selectedIndex = 0;
			return false;
		}
		bool flag;
		string error;
		if (pendingStaffAction == StaffAction.Hire)
		{
			int incomeBeforeStaff = gssiBonus.Apply(manager.GetDailyIncome(menuBusiness));
			flag = staff.TryHire(menuBusiness, pendingStaffRole, incomeBeforeStaff, out error);
		}
		else
		{
			flag = staff.TryFire(menuBusiness, pendingStaffRole, out error);
		}
		if (flag)
		{
			string text = ((pendingStaffAction == StaffAction.Hire) ? "нанят" : "уволен");
			Notification.PostTicker("~g~Персонал обновлён.~s~~n~" + RoleName(pendingStaffRole) + " " + text + " в " + menuBusiness.Name + ".", isImportant: false, cacheMessage: false);
		}
		else
		{
			Notification.PostTicker("~b~БИЗНЕСЫ~s~~n~" + error, isImportant: false, cacheMessage: false);
		}
		view = InteractionView.Staff;
		selectedIndex = 0;
		return false;
	}

	private bool ConfirmUpgrade()
	{
		if (selectedIndex != 0)
		{
			ReturnToManagement(3, 0);
			return false;
		}
		if (!IsPlayerNear(menuBusiness, menuAtInterior))
		{
			CloseMenu();
			return false;
		}
		int upgradeLevel = manager.GetUpgradeLevel(menuBusiness.Id);
		if (manager.TryUpgrade(menuBusiness, out var error))
		{
			Notification.PostTicker("~g~Улучшение готово.~s~~n~" + menuBusiness.Name + " — теперь уровень " + (upgradeLevel + 1) + ".", isImportant: false, cacheMessage: false);
			CloseMenu();
			return true;
		}
		Notification.PostTicker("~b~БИЗНЕСЫ~s~~n~" + error, isImportant: false, cacheMessage: false);
		return false;
	}

	private bool OpenSaleConfirmation()
	{
		if (!valuation.CanSell(menuBusiness, out var reason))
		{
			Notification.PostTicker("~b~БИЗНЕСЫ~s~~n~" + reason, isImportant: false, cacheMessage: false);
			return false;
		}
		view = InteractionView.SaleConfirmation;
		selectedIndex = 1;
		return false;
	}

	private bool ConfirmSale()
	{
		if (selectedIndex != 0)
		{
			ReturnToManagement(5, SaleManagementIndex());
			return false;
		}
		if (!IsPlayerNear(menuBusiness, menuAtInterior))
		{
			CloseMenu();
			return false;
		}
		string name = menuBusiness.Name;
		if (valuation.TrySell(menuBusiness, out var payout, out var error))
		{
			Notification.PostTicker("~g~Бизнес продан.~s~~n~" + name + "~n~Получено " + Money(payout), isImportant: false, cacheMessage: false);
			CloseMenu();
			return true;
		}
		Notification.PostTicker("~b~БИЗНЕСЫ~s~~n~" + error, isImportant: false, cacheMessage: false);
		return false;
	}

	private void ShowNearbyHelp(BusinessDefinition item, bool interior)
	{
		if (interior)
		{
			GssiHint.Menu("~b~" + item.Name + " — офис~s~~n~~INPUT_CONTEXT~ Открыть управление");
		}
		else if (!manager.IsOwned(item.Id))
		{
			GssiHint.Menu("~INPUT_CONTEXT~ Купить " + item.Name + " на " + Money(item.PurchasePrice) + "~n~Доход в день: " + Money(item.BaseDailyIncome));
		}
		else
		{
			int upgradeLevel = manager.GetUpgradeLevel(item.Id);
			int income = gssiBonus.Apply(manager.GetDailyIncome(item, upgradeLevel));
			income = marketing.ApplyCurrentEffect(item, income);
			StaffSummary summary;
			int value = ExpectedNetIncome(item, income, out summary);
			string text = ((upgradeLevel >= 3) ? "Макс. уровень" : ("Улучшить до ур. " + upgradeLevel));
			GssiHint.Menu("~b~" + item.Name + "~s~ - " + text + "~n~Доход в день: ~g~" + Money(value) + "~s~~n~~INPUT_CONTEXT~ Управлять бизнесом");
		}
	}

	private void ShowMenu()
	{
		if (menuBusiness != null)
		{
			switch (view)
			{
			case InteractionView.PurchaseConfirmation:
				ShowConfirmation("Купить бизнес?", menuBusiness.Name + "~n~Цена " + Money(menuBusiness.PurchasePrice));
				break;
			case InteractionView.UpgradeConfirmation:
			{
				int targetLevel = manager.GetUpgradeLevel(menuBusiness.Id) + 1;
				int value2 = BusinessUpgradePolicy.UpgradeCost(menuBusiness.PurchasePrice, targetLevel);
				ShowConfirmation("Улучшить бизнес?", menuBusiness.Name + "~n~Уровень " + targetLevel + " | Стоимость " + Money(value2));
				break;
			}
			case InteractionView.Manage:
				ShowManagementMenu();
				break;
			case InteractionView.InteriorManage:
				ShowInteriorManagementMenu();
				break;
			case InteractionView.Overview:
				ShowBusinessOverview();
				break;
			case InteractionView.Financial:
				ShowFinancialPerformance();
				break;
			case InteractionView.Staff:
				ShowStaffMenu();
				break;
			case InteractionView.StaffConfirmation:
			{
				string text = ((pendingStaffAction == StaffAction.Hire) ? "Нанять" : "Уволить");
				string text2 = ((pendingStaffAction == StaffAction.Hire) ? ("~n~Зарплата " + Money(BusinessStaffPolicy.Salary(menuBusiness, pendingStaffRole)) + "/день") : string.Empty);
				ShowConfirmation(text + " " + RoleName(pendingStaffRole).ToLowerInvariant() + "?", menuBusiness.Name + text2);
				break;
			}
			case InteractionView.Marketing:
				ShowMarketingMenu();
				break;
			case InteractionView.MarketingConfirmation:
			{
				int value = BusinessMarketingPolicy.Cost(menuBusiness.PurchasePrice, pendingMarketingTier);
				int num = BusinessMarketingPolicy.Duration(pendingMarketingTier);
				ShowConfirmation("Реклама " + BusinessMarketingPolicy.Name(pendingMarketingTier) + " — запустить?", menuBusiness.Name + "~n~Стоимость " + Money(value) + " | " + num + " дн. выплат");
				break;
			}
			case InteractionView.SaleConfirmation:
			{
				BusinessValueQuote quote = valuation.GetQuote(menuBusiness);
				ShowConfirmation("Продать бизнес?", menuBusiness.Name + "~n~Текущая цена " + Money(quote.CurrentValue) + " | Предложение " + Money(quote.ResalePrice) + "~n~Ожид. итог " + SignedMoney(quote.EstimatedProfitLoss));
				break;
			}
			}
		}
	}

	private void ShowManagementMenu()
	{
		int upgradeLevel = manager.GetUpgradeLevel(menuBusiness.Id);
		int income = gssiBonus.Apply(manager.GetDailyIncome(menuBusiness, upgradeLevel));
		income = marketing.ApplyCurrentEffect(menuBusiness, income);
		StaffSummary summary;
		int value = ExpectedNetIncome(menuBusiness, income, out summary);
		BusinessMarketingCampaign activeCampaign = marketing.GetActiveCampaign(menuBusiness.Id);
		BusinessValueQuote quote = valuation.GetQuote(menuBusiness);
		ReputationSummary summary2 = reputation.GetSummary(menuBusiness);
		string text = Header(menuBusiness.Name) + "~n~Уровень " + upgradeLevel + " | Чистыми " + Money(value) + "~n~Довольство клиентов " + summary2.CustomerSatisfaction + " | Репутация " + summary2.Reputation + " | Выручка " + SignedPercent(summary2.RevenueBasisPoints) + "~n~Персонал " + summary.TotalCount + " | Зарплаты " + Money(summary.TotalSalaries) + "~n~Стоимость " + Money(quote.CurrentValue) + " | Итог перепродажи " + SignedMoney(quote.EstimatedProfitLoss) + "~n~Реклама " + ((activeCampaign == null) ? "Нет" : (BusinessMarketingPolicy.Name(activeCampaign.Tier) + " +" + Percent(activeCampaign.EffectBasisPoints) + " | " + activeCampaign.RemainingPayouts + " дн.")) + "~n~";
		bool flag = upgradeLevel < 3;
		int num = (flag ? 1 : 0);
		int num2 = num + 1;
		int num3 = num2 + 1;
		int num4 = num3 + 1;
		string label;
		if (!flag || selectedIndex != 0)
		{
			label = ((selectedIndex == num) ? "Персонал" : ((selectedIndex == num2) ? "Рекламные кампании" : ((selectedIndex != num3) ? "Закрыть" : (valuation.CanSell(menuBusiness, out var _) ? ("Продать бизнес - " + Money(quote.ResalePrice)) : "Продать бизнес — закрыто"))));
		}
		else
		{
			int num5 = upgradeLevel + 1;
			int value2 = BusinessUpgradePolicy.UpgradeCost(menuBusiness.PurchasePrice, num5);
			int income2 = gssiBonus.Apply(manager.GetDailyIncome(menuBusiness, num5));
			income2 = marketing.ApplyCurrentEffect(menuBusiness, income2);
			StaffSummary summary3;
			int value3 = ExpectedNetIncome(menuBusiness, income2, out summary3);
			label = "Улучшить до ур. " + num5 + "~n~Стоимость " + Money(value2) + " | Станет чистыми " + Money(value3);
		}
		if (!flag)
		{
			text += "~g~Макс. уровень~s~~n~";
		}
		text += PageChoice(num4 + 1, label);
		GssiHint.Menu(text);
		buttons.Draw(horizontalNavigation: false);
	}

	private void ShowInteriorManagementMenu()
	{
		int upgradeLevel = manager.GetUpgradeLevel(menuBusiness.Id);
		string reason;
		string label = ((selectedIndex == 0) ? "Обзор бизнеса" : ((selectedIndex == 1) ? "Персонал" : ((selectedIndex == 2) ? "Реклама" : ((selectedIndex != 3) ? ((selectedIndex == 4) ? "Финансы" : ((selectedIndex != 5) ? "Закрыть" : (valuation.CanSell(menuBusiness, out reason) ? ("Продать бизнес - " + Money(valuation.GetQuote(menuBusiness).ResalePrice)) : "Продать бизнес — закрыто"))) : ((upgradeLevel >= 3) ? "Улучшения — макс. уровень" : "Улучшить бизнес")))));
		GssiHint.Menu(Header(menuBusiness.Name) + "~n~Управление офисом~n~" + PageChoice(7, label));
		buttons.Draw(horizontalNavigation: false);
	}

	private void ShowBusinessOverview()
	{
		int upgradeLevel = manager.GetUpgradeLevel(menuBusiness.Id);
		int incomeBeforeStaff = marketing.ApplyCurrentEffect(menuBusiness, gssiBonus.Apply(manager.GetDailyIncome(menuBusiness, upgradeLevel)));
		StaffSummary summary;
		int value = ExpectedNetIncome(menuBusiness, incomeBeforeStaff, out summary);
		BusinessMarketingCampaign activeCampaign = marketing.GetActiveCampaign(menuBusiness.Id);
		BusinessValueQuote quote = valuation.GetQuote(menuBusiness);
		ReputationSummary summary2 = reputation.GetSummary(menuBusiness);
		string text = ((activeCampaign == null) ? "Нет" : (BusinessMarketingPolicy.Name(activeCampaign.Tier) + " +" + Percent(activeCampaign.EffectBasisPoints) + " | " + activeCampaign.RemainingPayouts + " дн."));
		GssiHint.Menu(Header(menuBusiness.Name) + "~n~Обзор бизнеса~n~Уровень " + upgradeLevel + " | Ожид. чистыми " + Money(value) + "~n~Довольство клиентов " + summary2.CustomerSatisfaction + " | Репутация " + summary2.Reputation + " | Выручка " + SignedPercent(summary2.RevenueBasisPoints) + "~n~Персонал " + summary.Employees + " сотрудн. | " + summary.Managers + " управл.~n~Реклама " + text + "~n~Стоимость " + Money(quote.CurrentValue) + " | Итог перепродажи " + SignedMoney(quote.EstimatedProfitLoss) + "~n~" + PageChoice(1, "Назад"));
		buttons.Draw(horizontalNavigation: false);
	}

	private void ShowFinancialPerformance()
	{
		int dailyIncome = manager.GetDailyIncome(menuBusiness);
		int num = GssiBonusPolicy.BonusPercentForTier(GssiBonusPolicy.TierForOwnedCount(manager.OwnedCount));
		int income = gssiBonus.Apply(dailyIncome);
		BusinessMarketingCampaign activeCampaign = marketing.GetActiveCampaign(menuBusiness.Id);
		StaffSummary summary;
		int value = ExpectedNetIncome(incomeBeforeStaff: marketing.ApplyCurrentEffect(menuBusiness, income), definition: menuBusiness, summary: out summary);
		int basisPoints = activeCampaign?.EffectBasisPoints ?? 0;
		BusinessValueQuote quote = valuation.GetQuote(menuBusiness);
		ReputationSummary summary2 = reputation.GetSummary(menuBusiness);
		GssiHint.Menu(Header(menuBusiness.Name) + "~n~Финансы~n~База " + Money(menuBusiness.BaseDailyIncome) + " | Доход уровня " + Money(dailyIncome) + "~n~Империя +" + num + "% | Реклама +" + Percent(basisPoints) + " | Персонал +" + Percent(summary.RevenueBonusBasisPoints) + "~n~Зарплаты " + Money(summary.TotalSalaries) + " | Влияние клиентов " + SignedPercent(summary2.RevenueBasisPoints) + " | Ожид. чистыми " + Money(value) + "~n~Стоимость " + Money(quote.CurrentValue) + " | Предложение " + Money(quote.ResalePrice) + " | Итог " + SignedMoney(quote.EstimatedProfitLoss) + "~n~Средн. чистыми " + Money(quote.RecentAverageIncome) + " | Разброс +/-" + settings.IncomeVariationPercent + "%~n~" + PageChoice(1, "Назад"));
		buttons.Draw(horizontalNavigation: false);
	}

	private void ShowStaffMenu()
	{
		int income = gssiBonus.Apply(manager.GetDailyIncome(menuBusiness));
		income = marketing.ApplyCurrentEffect(menuBusiness, income);
		StaffSummary summary;
		int value = ExpectedNetIncome(menuBusiness, income, out summary);
		int value2 = BusinessStaffPolicy.Salary(menuBusiness, BusinessStaffRole.Employee);
		int value3 = BusinessStaffPolicy.Salary(menuBusiness, BusinessStaffRole.Manager);
		string label = ((selectedIndex == 0) ? ("Нанять сотрудника - " + Money(value2) + "/день") : ((selectedIndex == 1) ? ("Нанять управляющего - " + Money(value3) + "/день") : ((selectedIndex == 2) ? "Уволить сотрудника" : ((selectedIndex == 3) ? "Уволить управляющего" : "Назад"))));
		GssiHint.Menu(Header(menuBusiness.Name) + "~n~Сотрудники " + summary.Employees + " | Управляющие " + summary.Managers + "~n~Зарплаты " + Money(summary.TotalSalaries) + " | Чистыми " + Money(value) + "~n~Доход +" + Percent(summary.RevenueBonusBasisPoints) + " | Защита " + Percent(summary.EventProtectionBasisPoints) + "~n~" + PageChoice(5, label));
		buttons.Draw(horizontalNavigation: false);
	}

	private void ShowMarketingMenu()
	{
		BusinessMarketingCampaign activeCampaign = marketing.GetActiveCampaign(menuBusiness.Id);
		if (activeCampaign != null)
		{
			string text = (activeCampaign.WeakResult ? "Слабый отклик" : "Активна");
			GssiHint.Menu(Header(menuBusiness.Name) + "~n~Реклама: " + BusinessMarketingPolicy.Name(activeCampaign.Tier) + " | " + text + "~n~Доход +" + Percent(activeCampaign.EffectBasisPoints) + " | " + activeCampaign.RemainingPayouts + " дн. выплат~n~Оплачено " + Money(activeCampaign.Cost) + "~n~" + PageChoice(1, "Назад"));
			buttons.Draw(horizontalNavigation: false);
			return;
		}
		MarketingCampaignTier marketingCampaignTier = ((selectedIndex == 0) ? MarketingCampaignTier.Local : ((selectedIndex == 1) ? MarketingCampaignTier.Regional : ((selectedIndex == 2) ? MarketingCampaignTier.Premium : ((MarketingCampaignTier)0))));
		if (marketingCampaignTier == (MarketingCampaignTier)0)
		{
			GssiHint.Menu(Header(menuBusiness.Name) + "~n~Нет активной рекламы.~n~" + PageChoice(4, "Назад"));
			buttons.Draw(horizontalNavigation: false);
			return;
		}
		int basisPoints = BusinessMarketingPolicy.MinimumEffectBasisPoints(marketingCampaignTier, weak: false);
		int basisPoints2 = BusinessMarketingPolicy.MaximumEffectBasisPoints(marketingCampaignTier, weak: false);
		GssiHint.Menu(Header(menuBusiness.Name) + "~n~" + BusinessMarketingPolicy.Name(marketingCampaignTier) + " (реклама) | " + Money(BusinessMarketingPolicy.Cost(menuBusiness.PurchasePrice, marketingCampaignTier)) + "~n~Длительность " + BusinessMarketingPolicy.Duration(marketingCampaignTier) + " дн. выплат~n~Обычно доход +" + Percent(basisPoints) + "-" + Percent(basisPoints2) + " | Риск провала " + 20 + "%~n~" + PageChoice(4, "Запустить рекламу"));
		buttons.Draw(horizontalNavigation: false);
	}

	private void ShowConfirmation(string title, string detail)
	{
		GssiHint.Menu("~b~БИЗНЕСЫ~s~~n~" + title + "~n~" + detail + "~n~" + Choice(0, "Да") + "     " + Choice(1, "Нет"));
		buttons.Draw(horizontalNavigation: true);
	}

	private bool IsPlayerNear(BusinessDefinition item, bool interior)
	{
		if (item == null)
		{
			return false;
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists() || character.IsDead || Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE))
		{
			return false;
		}
		float num = (interior ? 1.5f : settings.InteractionDistance);
		float num2 = num * num;
		WorldPosition worldPosition = (interior ? item.InteriorManagementPoint : item.PurchaseInteractionPoint);
		if (worldPosition != null)
		{
			return DistanceSquared(character.Position, worldPosition) <= num2;
		}
		return false;
	}

	private string Choice(int index, string label)
	{
		if (selectedIndex != index)
		{
			return label;
		}
		return "~y~> " + label + " <~s~";
	}

	private int MenuItemCount()
	{
		switch (view)
		{
		case InteractionView.Manage:
			if (manager.GetUpgradeLevel(menuBusiness.Id) >= 3)
			{
				return 4;
			}
			return 5;
		case InteractionView.InteriorManage:
			return 7;
		case InteractionView.Staff:
			return 5;
		case InteractionView.Marketing:
			if (marketing.GetActiveCampaign(menuBusiness.Id) != null)
			{
				return 1;
			}
			return 4;
		case InteractionView.Overview:
		case InteractionView.Financial:
			return 1;
		default:
			return 2;
		}
	}

	private int StaffManagementIndex()
	{
		return (manager.GetUpgradeLevel(menuBusiness.Id) < 3) ? 1 : 0;
	}

	private int MarketingManagementIndex()
	{
		return StaffManagementIndex() + 1;
	}

	private int SaleManagementIndex()
	{
		return MarketingManagementIndex() + 1;
	}

	private int ExpectedNetIncome(BusinessDefinition definition, int incomeBeforeStaff, out StaffSummary summary)
	{
		summary = staff.GetSummary(definition, incomeBeforeStaff);
		int income = BusinessStaffPolicy.ApplyRevenueBonusBasisPoints(incomeBeforeStaff, summary.RevenueBonusBasisPoints);
		income = reputation.ApplyRevenueEffect(definition, income);
		return BusinessStaffPolicy.DeductSalaries(income, summary.TotalSalaries);
	}

	private void ReturnToManagement(int interiorIndex, int exteriorIndex)
	{
		view = (menuAtInterior ? InteractionView.InteriorManage : InteractionView.Manage);
		selectedIndex = (menuAtInterior ? interiorIndex : exteriorIndex);
	}

	private string PageChoice(int count, string label)
	{
		return "~c~" + (selectedIndex + 1) + "/" + count + "~s~  ~y~> " + label + " <~s~";
	}

	private static string Header(string businessName)
	{
		return "~b~БИЗНЕСЫ~s~~n~" + businessName;
	}

	private static float DistanceSquared(Vector3 player, WorldPosition point)
	{
		float num = player.X - point.X;
		float num2 = player.Y - point.Y;
		float num3 = player.Z - point.Z;
		return num * num + num2 * num2 + num3 * num3;
	}

	private static string Money(int value)
	{
		return "$" + value.ToString("N0", CultureInfo.InvariantCulture);
	}

	private static string SignedMoney(int value)
	{
		return ((value >= 0) ? "+" : "-") + "$" + Math.Abs((long)value).ToString("N0", CultureInfo.InvariantCulture);
	}

	private static string Percent(int basisPoints)
	{
		return ((decimal)basisPoints / 100m).ToString("0.##", CultureInfo.InvariantCulture) + "%";
	}

	private static string SignedPercent(int basisPoints)
	{
		return ((basisPoints >= 0) ? "+" : string.Empty) + Percent(basisPoints);
	}

	private static string RoleName(BusinessStaffRole role)
	{
		if (role != BusinessStaffRole.Manager)
		{
			return "Сотрудник";
		}
		return "Управляющий";
	}
}
