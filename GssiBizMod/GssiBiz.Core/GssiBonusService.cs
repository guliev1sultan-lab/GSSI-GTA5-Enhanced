using GssiBiz.Infrastructure;
using GssiBiz.Models;
using GTA;
using GTA.UI;

namespace GssiBiz.Core;

internal sealed class GssiBonusService
{
	private readonly BusinessManager manager;

	private readonly BusinessSaveData saveData;

	private readonly SaveService saveService;

	private readonly Logger logger;

	private int nextCheckAt;

	public GssiBonusService(BusinessManager manager, BusinessSaveData saveData, SaveService saveService, Logger logger)
	{
		this.manager = manager;
		this.saveData = saveData;
		this.saveService = saveService;
		this.logger = logger;
	}

	public int Apply(int income)
	{
		return GssiBonusPolicy.Apply(income, manager.OwnedCount);
	}

	public void Tick()
	{
		if (Game.GameTime < nextCheckAt)
		{
			return;
		}
		nextCheckAt = Game.GameTime + 1000;
		int num = GssiBonusPolicy.TierForOwnedCount(manager.OwnedCount);
		if (num > saveData.HighestGssiBonusTierNotified && !saveService.IsSaving)
		{
			int highestGssiBonusTierNotified = saveData.HighestGssiBonusTierNotified;
			saveData.HighestGssiBonusTierNotified = num;
			if (!saveService.Save(saveData))
			{
				saveData.HighestGssiBonusTierNotified = highestGssiBonusTierNotified;
				logger.Error("Gssi Bonus tier notification state could not be saved.");
				return;
			}
			int num2 = GssiBonusPolicy.BonusPercentForTier(num);
			logger.Info("Gssi Bonus tier reached: " + num + "; " + manager.OwnedCount + " businesses owned, daily income +" + num2 + "%.");
			Notification.PostTicker("~g~Бонус империи открыт!~s~~n~" + manager.OwnedCount + " бизнес(ов) у вас~n~Доход бизнесов в день +" + num2 + "%", isImportant: false, cacheMessage: false);
		}
	}
}
