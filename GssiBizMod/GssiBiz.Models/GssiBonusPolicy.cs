using System;

namespace GssiBiz.Models;

public static class GssiBonusPolicy
{
	public const int MaximumTier = 4;

	public static int TierForOwnedCount(int ownedCount)
	{
		if (ownedCount >= 50)
		{
			return 4;
		}
		if (ownedCount >= 40)
		{
			return 3;
		}
		if (ownedCount >= 25)
		{
			return 2;
		}
		if (ownedCount >= 10)
		{
			return 1;
		}
		return 0;
	}

	public static int BonusPercentForTier(int tier)
	{
		return Math.Max(0, Math.Min(4, tier)) switch
		{
			1 => 2,
			2 => 4,
			3 => 7,
			4 => 10,
			_ => 0,
		};
	}

	public static int Apply(int income, int ownedCount)
	{
		if (income <= 0)
		{
			return 0;
		}
		int num = 100 + BonusPercentForTier(TierForOwnedCount(ownedCount));
		return (int)Math.Min(2147483647m, Math.Round((decimal)income * (decimal)num / 100m, MidpointRounding.AwayFromZero));
	}
}
