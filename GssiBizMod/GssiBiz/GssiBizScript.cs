using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using GssiBiz.Core;
using GssiBiz.Infrastructure;
using GssiBiz.Models;
using GssiBiz.World;
using GTA;
using GTA.UI;

namespace GssiBiz;

public sealed class GssiBizScript : Script
{
	private Logger logger;

	private BusinessBlipManager blips;

	private BusinessInteractionController interaction;

	private IncomeService income;

	private RandomBusinessEventService businessEvents;

	private GssiBonusService gssiBonus;

	private BusinessStaffService staff;

	private BusinessMarketingService marketing;

	private BusinessValueService valuation;

	private BusinessReputationService reputation;

	private BusinessMoneyService money;

	private VanillaPropertyController vanillaProperties;

	private BusinessInputController input;

	private List<TaxiDepotLife> taxiDepots = new List<TaxiDepotLife>();

	private bool ready;

	public GssiBizScript()
	{
		base.Tick += OnTick;
		base.KeyDown += OnKeyDown;
		base.KeyUp += OnKeyUp;
		base.Aborted += OnAborted;
		base.Interval = 0;
		Initialize();
	}

	private void Initialize()
	{
		try
		{
			GssiBizPaths gssiBizPaths = new GssiBizPaths(Path.IsPathRooted(base.Filename) ? base.Filename : Path.Combine(base.BaseDirectory, base.Filename));
			gssiBizPaths.EnsureDirectory();
			logger = new Logger(gssiBizPaths.LogFile);
			logger.Info("Startup");
			logger.Info("Version 2.1.0");
			Version version = typeof(Script).Assembly.GetName().Version;
			logger.Info("GTA V Enhanced / SHVDNE runtime detected; API " + version?.ToString() + ".");
			logger.Info("Targeted Enhanced vanilla-property integration enabled.");
			logger.Info("Assembly path: " + gssiBizPaths.AssemblyFile);
			logger.Info("Data directory: " + gssiBizPaths.DataDirectory);
			logger.Info("Log file: " + gssiBizPaths.LogFile);
			GssiBizSettings settings = new SettingsService(logger).Load(gssiBizPaths.SettingsFile);
			IReadOnlyList<BusinessDefinition> readOnlyList = new BusinessRepository(logger).Load(gssiBizPaths.BusinessesFile);
			SaveService saveService = new SaveService(gssiBizPaths.SaveFile, logger);
			BusinessSaveData businessSaveData = saveService.Load();
			HashSet<string> knownIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			for (int i = 0; i < readOnlyList.Count; i++)
			{
				knownIds.Add(readOnlyList[i].Id);
			}
			businessSaveData.OwnedBusinesses.RemoveAll((string id) => !knownIds.Contains(id));
			money = new BusinessMoneyService(businessSaveData, saveService, logger);
			BusinessManager businessManager = new BusinessManager(businessSaveData, saveService, money, logger);
			gssiBonus = new GssiBonusService(businessManager, businessSaveData, saveService, logger);
			staff = new BusinessStaffService(businessManager, businessSaveData, saveService, logger);
			marketing = new BusinessMarketingService(businessManager, businessSaveData, saveService, money, logger);
			reputation = new BusinessReputationService(businessManager, businessSaveData, saveService, logger);
			reputation.InitializeOwnedStates(readOnlyList);
			valuation = new BusinessValueService(businessManager, businessSaveData, saveService, money, staff, marketing, reputation, logger);
			valuation.InitializeOwnedStates(readOnlyList);
			businessEvents = new RandomBusinessEventService(readOnlyList, businessManager, businessSaveData, saveService, staff, marketing, money, valuation, reputation, settings, logger);
			vanillaProperties = new VanillaPropertyController(businessManager, businessSaveData, saveService, logger);
			interaction = new BusinessInteractionController(readOnlyList, businessManager, saveService, gssiBonus, staff, marketing, reputation, valuation, settings);
			input = new BusinessInputController(settings, HandleInput, () => interaction.IsMenuOpen || businessEvents.HasPendingDecision);
			blips = new BusinessBlipManager(readOnlyList, businessManager, settings, logger);
			income = new IncomeService(readOnlyList, businessManager, businessSaveData, businessEvents, gssiBonus, staff, marketing, reputation, valuation, money, settings, logger);
			taxiDepots = TaxiDepotLife.CreateAll(readOnlyList, businessManager, businessSaveData, logger);
			ready = true;
			GssiBizShop.Init(readOnlyList, businessManager, blips.RefreshNow, valuation);
			logger.Info("Ready; owned businesses: " + businessManager.OwnedCount + "; taxi depots: " + taxiDepots.Count);
			Notification.PostTicker("~b~GssiBiz [Enhanced]~s~~n~Загружено бизнесов: " + readOnlyList.Count + ".", isImportant: false, cacheMessage: false);
		}
		catch (Exception exception)
		{
			logger?.Exception("Initialization failed", exception);
			Notification.PostTicker("~r~GssiBiz не запустился.~s~~n~См. GssiBiz.log.", isImportant: true, cacheMessage: false);
		}
	}

	private void OnTick(object sender, EventArgs e)
	{
		if (!ready)
		{
			return;
		}
		try
		{
			money.Tick();
			vanillaProperties.Tick();
			gssiBonus.Tick();
			businessEvents.Tick();
			if (businessEvents.HasPendingDecision)
			{
				interaction.CloseMenu();
			}
			else
			{
				interaction.Tick();
			}
			input.Tick();
			blips.Tick();
			income.Tick();
			try
			{
				foreach (TaxiDepotLife td in taxiDepots)
				{
					td.Tick();
				}
			}
			catch (Exception taxiEx)
			{
				logger.Exception("Taxi depot", taxiEx);
			}
		}
		catch (Exception exception)
		{
			logger.Exception("Tick exception", exception);
		}
	}

	private void OnKeyDown(object sender, KeyEventArgs e)
	{
		if (!ready)
		{
			return;
		}
		try
		{
			input.KeyDown(e.KeyCode);
		}
		catch (Exception exception)
		{
			logger.Exception("Interaction exception", exception);
		}
	}

	private void OnKeyUp(object sender, KeyEventArgs e)
	{
		if (ready)
		{
			input.KeyUp(e.KeyCode);
		}
	}

	private void HandleInput(BusinessInputAction action)
	{
		if (!businessEvents.HandleInput(action) && interaction.HandleInput(action))
		{
			blips.RefreshNow();
		}
	}

	private void OnAborted(object sender, EventArgs e)
	{
		try
		{
			foreach (TaxiDepotLife td in taxiDepots)
			{
				td.Dispose();
			}
		}
		catch
		{
		}
		try
		{
			interaction?.Dispose();
		}
		catch
		{
		}
		try
		{
			businessEvents?.Dispose();
		}
		catch
		{
		}
		try
		{
			vanillaProperties?.Dispose();
		}
		catch
		{
		}
		try
		{
			blips?.Dispose();
		}
		catch
		{
		}
		try
		{
			logger?.Dispose();
		}
		catch
		{
		}
		ready = false;
	}
}
