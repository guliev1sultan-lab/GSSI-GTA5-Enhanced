using System.Collections.Generic;
using GTA;

namespace GssiLife;

internal static class ProductionLog
{
	private static readonly Dictionary<string, int> lastAt = new Dictionary<string, int>();
	private static readonly Dictionary<string, int> lastStock = new Dictionary<string, int>();

	internal static void Note(string name, BusinessState b, int max, int workers)
	{
		if (b == null || !b.Owned) return;
		int now = Game.GameTime;
		if (!lastAt.TryGetValue(b.Id, out int t) || now < t) { lastAt[b.Id] = now; lastStock[b.Id] = b.Stock; return; }
		if (now - t < 120000) return;
		int delta = b.Stock - lastStock[b.Id];
		lastAt[b.Id] = now;
		lastStock[b.Id] = b.Stock;
		GssiLog.Write("prod: " + name + " " + b.Stock + "/" + max + ", " + (delta >= 0 ? "+" : "") + delta + " за час, работники " + workers + (b.Supplies <= 0 ? " (нет сырья)" : ""));
	}
}
