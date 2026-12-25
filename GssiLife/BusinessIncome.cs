using System;

namespace GssiLife;

public static class BusinessIncome
{
	public const long CycleMs = 2880000L;

	public const long SafeCap = 500000L;

	public static long PayPerDelivery(BusinessState b)
	{
		return 25000 + (long)b.EquipmentLevel * 10000L;
	}

	public static long Accrue(BusinessState b, long elapsedMs)
	{
		if (!b.Owned || !b.Active || b.Staff <= 0 || elapsedMs <= 0)
		{
			return 0L;
		}
		b.ProgressMs += elapsedMs;
		long num = 0L;
		while (b.ProgressMs >= 2880000)
		{
			b.ProgressMs -= 2880000L;
			long safe = b.Safe;
			b.Safe = Math.Min(500000L, b.Safe + b.Staff * PayPerDelivery(b));
			num += b.Safe - safe;
		}
		return num;
	}

	public static long Collect(PlayerState state, BusinessState b)
	{
		return BusinessBank.Withdraw(b.Id, 0);
	}

	internal static long Collect(PlayerState state, BusinessState business, int playerMoney, Action save)
	{
		long num = BusinessBank.Withdraw(business.Id, 0);
		try { save?.Invoke(); } catch { }
		return num;
	}
}
