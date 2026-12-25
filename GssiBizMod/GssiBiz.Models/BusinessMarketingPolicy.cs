using System;

namespace GssiBiz.Models;

public static class BusinessMarketingPolicy
{
	public const int WeakCampaignChancePercent = 20;

	public const int PromotionSynergyBasisPoints = 200;

	public static int Cost(int purchasePrice, MarketingCampaignTier tier)
	{
		if (purchasePrice <= 0)
		{
			return 0;
		}
		int num = tier switch
		{
			MarketingCampaignTier.Premium => 9,
			MarketingCampaignTier.Regional => 5,
			MarketingCampaignTier.Local => 2,
			_ => 0,
		};
		if (num != 0)
		{
			return (int)Math.Min(2147483647m, Math.Round((decimal)purchasePrice * (decimal)num / 100m, MidpointRounding.AwayFromZero));
		}
		return 0;
	}

	public static int Duration(MarketingCampaignTier tier)
	{
		return tier switch
		{
			MarketingCampaignTier.Premium => 7,
			MarketingCampaignTier.Regional => 5,
			MarketingCampaignTier.Local => 3,
			_ => 0,
		};
	}

	public static int MinimumEffectBasisPoints(MarketingCampaignTier tier, bool weak)
	{
		switch (tier)
		{
		default:
			return 0;
		case MarketingCampaignTier.Premium:
			if (!weak)
			{
				return 1200;
			}
			return 400;
		case MarketingCampaignTier.Regional:
			if (!weak)
			{
				return 800;
			}
			return 200;
		case MarketingCampaignTier.Local:
			if (!weak)
			{
				return 400;
			}
			return 0;
		}
	}

	public static int MaximumEffectBasisPoints(MarketingCampaignTier tier, bool weak)
	{
		switch (tier)
		{
		default:
			return 0;
		case MarketingCampaignTier.Premium:
			if (!weak)
			{
				return 2000;
			}
			return 900;
		case MarketingCampaignTier.Regional:
			if (!weak)
			{
				return 1400;
			}
			return 600;
		case MarketingCampaignTier.Local:
			if (!weak)
			{
				return 800;
			}
			return 250;
		}
	}

	public static int MaximumPersistedEffectBasisPoints(MarketingCampaignTier tier)
	{
		return Math.Min(2200, MaximumEffectBasisPoints(tier, weak: false) + 200);
	}

	public static int ApplyRevenueEffect(int income, int effectBasisPoints)
	{
		if (income <= 0)
		{
			return 0;
		}
		int num = Math.Max(0, Math.Min(2200, effectBasisPoints));
		return (int)Math.Min(2147483647m, Math.Round((decimal)income * (decimal)(10000 + num) / 10000m, MidpointRounding.AwayFromZero));
	}

	public static int ApplyPromotionSynergy(int effectBasisPoints, MarketingCampaignTier tier)
	{
		return Math.Min(MaximumPersistedEffectBasisPoints(tier), Math.Max(0, effectBasisPoints) + 200);
	}

	public static string Name(MarketingCampaignTier tier)
	{
		return tier switch
		{
			MarketingCampaignTier.Premium => "Премиум",
			MarketingCampaignTier.Regional => "Региональная",
			MarketingCampaignTier.Local => "Местная",
			_ => "Неизвестная",
		};
	}
}
