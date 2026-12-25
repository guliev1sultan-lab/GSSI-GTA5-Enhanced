using System;

namespace GssiLife;

internal static class SafeCash
{
	internal static readonly CashPile[] Local = new CashPile[48]
	{
		new CashPile(-0.1408f, 0.1414f, 0.0297f, 0f, -1170050911),
		new CashPile(-0.4008f, 0.0914f, 0.0384f, 0f, -1448063107),
		new CashPile(-0.0408f, 0.1614f, 0.0232f, -170f, 1597489407),
		new CashPile(-0.0908f, 0.3414f, 0.0232f, 160f, 1597489407),
		new CashPile(-0.4008f, 0.2414f, 0.0384f, 0f, -1448063107),
		new CashPile(-0.4008f, 0.3914f, 0.0384f, 0f, -1448063107),
		new CashPile(-0.3208f, 0.3914f, 0.0384f, 0f, -1448063107),
		new CashPile(-0.3208f, 0.2414f, 0.0384f, 0f, -1448063107),
		new CashPile(-0.3208f, 0.0914f, 0.0384f, 0f, -1448063107),
		new CashPile(-0.2408f, 0.3914f, 0.0384f, 0f, -1448063107),
		new CashPile(-0.2408f, 0.2414f, 0.0384f, 0f, -1448063107),
		new CashPile(-0.2408f, 0.0914f, 0.0384f, 0f, -1448063107),
		new CashPile(-0.2408f, 0.3914f, 0.0813f, 0f, -1448063107),
		new CashPile(-0.2408f, 0.2414f, 0.0813f, 0f, -1448063107),
		new CashPile(-0.2408f, 0.0914f, 0.0813f, 0f, -1448063107),
		new CashPile(-0.3208f, 0.0914f, 0.0813f, 0f, -1448063107),
		new CashPile(-0.4008f, 0.0914f, 0.0813f, 0f, -1448063107),
		new CashPile(-0.4008f, 0.2414f, 0.0813f, 0f, -1448063107),
		new CashPile(-0.3208f, 0.2414f, 0.0813f, 0f, -1448063107),
		new CashPile(-0.4008f, 0.3914f, 0.0813f, 0f, -1448063107),
		new CashPile(-0.3208f, 0.3914f, 0.0813f, 0f, -1448063107),
		new CashPile(-0.2408f, 0.2414f, 0.1252f, 0f, -1448063107),
		new CashPile(-0.2408f, 0.2414f, 0.1681f, 0f, -1448063107),
		new CashPile(-0.3208f, 0.2414f, 0.1681f, 0f, -1448063107),
		new CashPile(-0.3208f, 0.2414f, 0.1252f, 0f, -1448063107),
		new CashPile(-0.4008f, 0.2414f, 0.1252f, 0f, -1448063107),
		new CashPile(-0.4008f, 0.3914f, 0.1252f, 0f, -1448063107),
		new CashPile(-0.3208f, 0.3914f, 0.1252f, 0f, -1448063107),
		new CashPile(-0.3208f, 0.0914f, 0.1252f, 0f, -1448063107),
		new CashPile(-0.4008f, 0.0914f, 0.1252f, 0f, -1448063107),
		new CashPile(-0.2408f, 0.0914f, 0.1252f, 0f, -1448063107),
		new CashPile(-0.2408f, 0.3914f, 0.1681f, 0f, -1448063107),
		new CashPile(-0.2408f, 0.0914f, 0.1681f, 0f, -1448063107),
		new CashPile(-0.3208f, 0.0914f, 0.1681f, 0f, -1448063107),
		new CashPile(-0.4008f, 0.0914f, 0.1681f, 0f, -1448063107),
		new CashPile(-0.4008f, 0.2414f, 0.1681f, 0f, -1448063107),
		new CashPile(-0.2408f, 0.3914f, 0.1252f, 0f, -1448063107),
		new CashPile(-0.4008f, 0.3914f, 0.1681f, 0f, -1448063107),
		new CashPile(-0.3208f, 0.3914f, 0.1681f, 0f, -1448063107),
		new CashPile(-0.4008f, 0.0914f, 0.2115f, 0f, -1448063107),
		new CashPile(-0.4008f, 0.2414f, 0.2115f, 0f, -1448063107),
		new CashPile(-0.4008f, 0.3914f, 0.2115f, 0f, -1448063107),
		new CashPile(-0.3208f, 0.3914f, 0.2115f, 0f, -1448063107),
		new CashPile(-0.3208f, 0.2414f, 0.2115f, 0f, -1448063107),
		new CashPile(-0.3208f, 0.0914f, 0.2115f, 0f, -1448063107),
		new CashPile(-0.2408f, 0.3914f, 0.2115f, 0f, -1448063107),
		new CashPile(-0.2408f, 0.2414f, 0.2115f, 0f, -1448063107),
		new CashPile(-0.2408f, 0.0914f, 0.2115f, 0f, -1448063107)
	};

	internal static readonly CashPile[] Arcade = new CashPile[48]
	{
		new CashPile(2729.02f, -374.317f, -47.6015f, 0f, -1170050911),
		new CashPile(2729.28f, -374.261f, -47.5928f, 0f, -1448063107),
		new CashPile(2728.92f, -374.333f, -47.608f, -170f, 1597489407),
		new CashPile(2728.97f, -374.511f, -47.608f, 160f, 1597489407),
		new CashPile(2729.28f, -374.413f, -47.5928f, 0f, -1448063107),
		new CashPile(2729.28f, -374.566f, -47.5928f, 0f, -1448063107),
		new CashPile(2729.2f, -374.566f, -47.5928f, 0f, -1448063107),
		new CashPile(2729.2f, -374.413f, -47.5928f, 0f, -1448063107),
		new CashPile(2729.2f, -374.261f, -47.5928f, 0f, -1448063107),
		new CashPile(2729.12f, -374.566f, -47.5928f, 0f, -1448063107),
		new CashPile(2729.12f, -374.413f, -47.5928f, 0f, -1448063107),
		new CashPile(2729.12f, -374.261f, -47.5928f, 0f, -1448063107),
		new CashPile(2729.12f, -374.566f, -47.5499f, 0f, -1448063107),
		new CashPile(2729.12f, -374.413f, -47.5499f, 0f, -1448063107),
		new CashPile(2729.12f, -374.261f, -47.5499f, 0f, -1448063107),
		new CashPile(2729.2f, -374.261f, -47.5499f, 0f, -1448063107),
		new CashPile(2729.28f, -374.261f, -47.5499f, 0f, -1448063107),
		new CashPile(2729.28f, -374.413f, -47.5499f, 0f, -1448063107),
		new CashPile(2729.2f, -374.413f, -47.5499f, 0f, -1448063107),
		new CashPile(2729.28f, -374.566f, -47.5499f, 0f, -1448063107),
		new CashPile(2729.2f, -374.566f, -47.5499f, 0f, -1448063107),
		new CashPile(2729.12f, -374.413f, -47.506f, 0f, -1448063107),
		new CashPile(2729.12f, -374.413f, -47.4631f, 0f, -1448063107),
		new CashPile(2729.2f, -374.413f, -47.4631f, 0f, -1448063107),
		new CashPile(2729.2f, -374.413f, -47.506f, 0f, -1448063107),
		new CashPile(2729.28f, -374.413f, -47.506f, 0f, -1448063107),
		new CashPile(2729.28f, -374.566f, -47.506f, 0f, -1448063107),
		new CashPile(2729.2f, -374.566f, -47.506f, 0f, -1448063107),
		new CashPile(2729.2f, -374.261f, -47.506f, 0f, -1448063107),
		new CashPile(2729.28f, -374.261f, -47.506f, 0f, -1448063107),
		new CashPile(2729.12f, -374.261f, -47.506f, 0f, -1448063107),
		new CashPile(2729.12f, -374.566f, -47.4631f, 0f, -1448063107),
		new CashPile(2729.12f, -374.261f, -47.4631f, 0f, -1448063107),
		new CashPile(2729.2f, -374.261f, -47.4631f, 0f, -1448063107),
		new CashPile(2729.28f, -374.261f, -47.4631f, 0f, -1448063107),
		new CashPile(2729.28f, -374.413f, -47.4631f, 0f, -1448063107),
		new CashPile(2729.12f, -374.566f, -47.506f, 0f, -1448063107),
		new CashPile(2729.28f, -374.566f, -47.4631f, 0f, -1448063107),
		new CashPile(2729.2f, -374.566f, -47.4631f, 0f, -1448063107),
		new CashPile(2729.28f, -374.261f, -47.4197f, 0f, -1448063107),
		new CashPile(2729.28f, -374.413f, -47.4197f, 0f, -1448063107),
		new CashPile(2729.28f, -374.566f, -47.4197f, 0f, -1448063107),
		new CashPile(2729.2f, -374.566f, -47.4197f, 0f, -1448063107),
		new CashPile(2729.2f, -374.413f, -47.4197f, 0f, -1448063107),
		new CashPile(2729.2f, -374.261f, -47.4197f, 0f, -1448063107),
		new CashPile(2729.12f, -374.566f, -47.4197f, 0f, -1448063107),
		new CashPile(2729.12f, -374.413f, -47.4197f, 0f, -1448063107),
		new CashPile(2729.12f, -374.261f, -47.4197f, 0f, -1448063107)
	};

	internal static int Count(long safe, long cap)
	{
		if (safe <= 0 || cap <= 0)
		{
			return 0;
		}
		int val = (int)Math.Ceiling(48.0 * Math.Min(1.0, (double)safe / (double)cap));
		return Math.Max(1, Math.Min(48, val));
	}
}
