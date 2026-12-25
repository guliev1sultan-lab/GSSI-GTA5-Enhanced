using System;
using System.Globalization;
using GTA;

namespace GssiLife;

internal static class SmokeOnlineRemoved
{
	internal const bool Enabled = false;

	internal const string Category = "smoke_on_the_water";

	private const string RefundKey = "smoke_online_refunded";
	private static int nextTry;

	internal static void Tick(PlayerState s, Action save)
	{
		SmokeStory.Tick(s, save);
		if (Enabled || s == null || Game.GameTime < 15000 || Game.GameTime < nextTry) return;
		nextTry = Game.GameTime + 2000;
		if (s.Data.ContainsKey(RefundKey)) return;
		try { Refund(s, save); }
		catch (Exception ex) { GssiLog.Write("smoke online removed: refund failed " + ex.Message); }
	}

	private static void Refund(PlayerState s, Action save)
	{
		long total = 0;
		int count = 0;
		var ids = new System.Collections.Generic.List<string>();
		foreach (BusinessState b in s.Businesses.Values)
		{
			if (b.Category != Category) continue;
			ids.Add(b.Id);
			if (!b.Owned) continue;
			long paid = b.PaidPrice;
			if (paid <= 0)
			{
				PropertyDef d = PropertyRegistry.Find(Category);
				if (d != null && d.Sites != null && b.Location >= 0 && b.Location < d.Sites.Length) paid = d.Offer(b.Location).BasePrice;
				else paid = 850000L;
			}
			total += paid;
			count++;
		}
		foreach (string id in ids)
		{
			s.Businesses.Remove(id);
			s.Data.Remove("econ.value." + id);
			s.Data.Remove(id + ".dayMs");
		}
		if (total > 0) s.Bank += total;
		s.Data[RefundKey] = "1";
		try { save(); }
		catch (Exception ex) { GssiLog.Write("smoke online removed: save failed " + ex.Message); }
		GssiLog.Write("smoke online removed: refunded $" + total.ToString(CultureInfo.InvariantCulture) + " (" + count + " owned)");
		if (count > 0) GssiNotify.Purchase("Smoke on the Water (онлайн) убран, возвращено $" + total.ToString("N0"));
	}
}
