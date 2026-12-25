using System;
using System.Linq;
using GTA;
using GTA.UI;

namespace GssiLife;

internal static class SiteGuards
{

	internal const bool Enabled = false;
	internal const int Count = 2;
	internal const int WagePerHour = NpcDelivery.WagePerHour;
	private const int GameHourMs = 120000;
	private static int nextPay;

	private static string Key(BusinessState b) => "guards." + b.Id;

	internal static bool Supported(string cat) => Enabled && !string.IsNullOrEmpty(cat) && cat != "acid_lab" && !SimpleBiz.Is(cat);

	internal static bool Hired(PlayerState s, BusinessState b) => s != null && b != null && s.Data.ContainsKey(Key(b));

	internal static string Label(PlayerState s, BusinessState b) => Hired(s, b)
		? "Охрана здания: " + Count + " чел. на посту (уволить)"
		: "Нанять охрану здания: " + Count + " чел.  ($" + WagePerHour + "/игр. час каждому)";

	internal static string Toggle(PlayerState s, BusinessState b, string name)
	{
		if (s == null || b == null) return "Бизнес не выбран";
		if (Hired(s, b))
		{
			s.Data.Remove(Key(b));
			GssiLog.Write("site guards: fired " + b.Id);
			return "Охрана уволена: " + name;
		}
		if (!b.Owned) return "Сначала купите бизнес";
		s.Data[Key(b)] = "1";
		GssiLog.Write("site guards: hired " + b.Id);
		return "Охрана нанята: " + name + ". " + Count + " охранника ходят вокруг здания, когда вы рядом. Зарплата $" + WagePerHour + "/игровой час каждому.";
	}

	internal static void PayTick(PlayerState s)
	{
		if (s == null) return;
		if (!Enabled)
		{

			foreach (string k in s.Data.Keys.Where(x => x.StartsWith("guards.", StringComparison.Ordinal)).ToList()) s.Data.Remove(k);
			return;
		}
		int now = Game.GameTime;
		if (nextPay == 0 || nextPay - now > GameHourMs * 2) nextPay = now + GameHourMs;
		if (now < nextPay) return;
		nextPay = now + GameHourMs;
		foreach (BusinessState b in s.Businesses.Values.Where(x => Hired(s, x)).ToList())
		{
			if (!b.Owned) { s.Data.Remove(Key(b)); continue; }
			long wage = (long)WagePerHour * Count;
			if (BusinessBank.Need(GssiLedger.KeyOf(b), wage))
			{
				GssiLedger.Expense(b, wage, "Охрана здания: зарплата 1 ч");
			}
			else
			{
				s.Data.Remove(Key(b));
				GssiLog.Write("site guards: left (no money) " + b.Id);
				GssiNotify.Job("Охрана · " + BizName(b), "ушла — нечем платить зарплату");
			}
		}
	}

	private static string BizName(BusinessState b)
	{
		try { return GangLink.GssiName(b.Category); } catch { return b.Category; }
	}

	internal static void Cleanup()
	{
	}
}
