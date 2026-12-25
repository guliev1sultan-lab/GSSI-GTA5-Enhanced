using System;
using System.Globalization;
using GTA;

namespace GssiLife;

internal static class DispatchCooldown
{
	internal const int SupplyGapMs = McSupplies.DeliveryMs;

	private static string Key(BusinessState b) => "fetchcd." + b.Id;

	private static long NowTicks => DateTime.UtcNow.Ticks;

	internal static int WaitMs(PlayerState s, BusinessState b)
	{
		if (s == null || b == null) return 0;
		try
		{
			switch (b.Category)
			{
				case "cargo_wh":
					return CargoWorld.Instance != null ? CargoWorld.Instance.SourceWaitMs(b.Location) : 0;
				case "vehicle_wh":
					return VehicleCargoWorld.Instance != null ? VehicleCargoWorld.Instance.SourceCooldownLeft() : 0;
				case "hangar":
				{
					int min = int.MaxValue;
					for (int t = 0; t < 8; t++) min = Math.Min(min, HangarCore.Cooldown(s, t));
					return min == int.MaxValue ? 0 : min;
				}
			}
			int own = OwnWait(s, b);
			if (b.Category == "bunker" || McExtras.TypeOf(b.Category) >= 0) own = Math.Max(own, McSupplies.Remaining(s, b));
			return own;
		}
		catch (Exception ex)
		{
			GssiLog.Write("fetch cooldown: " + ex.Message);
			return 0;
		}
	}

	internal static string Wait(PlayerState s, BusinessState b)
	{
		int ms = WaitMs(s, b);
		if (ms <= 0) return null;
		return "Перерыв: следующая добыча через " + (ms >= 60000 ? (ms / 60000 + 1) + " мин" : (ms / 1000 + 1) + " с");
	}

	internal static void Mark(PlayerState s, BusinessState b)
	{
		if (s == null || b == null) return;
		try
		{
			switch (b.Category)
			{
				case "cargo_wh":
					CargoWorld.Instance?.MarkSourced(b.Location);
					return;
				case "vehicle_wh":
					VehicleCargoWorld.Instance?.MarkSourced();
					return;
				case "hangar":
				{
					var r = new Random();
					int start = r.Next(8);
					for (int i = 0; i < 8; i++)
					{
						int t = (start + i) % 8;
						if (HangarCore.Cooldown(s, t) > 0) continue;
						s.Data["hangar.cd." + t] = HangarCore.CooldownMs(t, 2).ToString(CultureInfo.InvariantCulture);
						return;
					}
					return;
				}
			}
			s.Data[Key(b)] = (NowTicks + (long)SupplyGapMs * TimeSpan.TicksPerMillisecond).ToString(CultureInfo.InvariantCulture);
		}
		catch (Exception ex) { GssiLog.Write("fetch cooldown mark: " + ex.Message); }
	}

	internal static int SellWaitMs(PlayerState s, BusinessState b)
	{
		if (s == null || b == null || !s.Data.TryGetValue("sellcd." + b.Id, out string v) || !long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out long ready)) return 0;
		long left = (ready - NowTicks) / TimeSpan.TicksPerMillisecond;
		if (left <= 0) { s.Data.Remove("sellcd." + b.Id); return 0; }
		return (int)Math.Min(30 * 60000, left);
	}

	internal static void MarkSold(PlayerState s, BusinessState b, int gapMs)
	{
		if (s == null || b == null) return;
		s.Data["sellcd." + b.Id] = (NowTicks + (long)gapMs * TimeSpan.TicksPerMillisecond).ToString(CultureInfo.InvariantCulture);
	}

	private static int OwnWait(PlayerState s, BusinessState b)
	{
		if (!s.Data.TryGetValue(Key(b), out string v) || !long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out long ready)) return 0;
		long left = (ready - NowTicks) / TimeSpan.TicksPerMillisecond;
		if (left <= 0) { s.Data.Remove(Key(b)); return 0; }
		return (int)Math.Min(SupplyGapMs, left);
	}
}
