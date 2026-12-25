using System.Collections.Generic;
using GTA;

namespace GssiLife;

internal static class ClickGuard
{
	private static readonly Dictionary<string, int> last = new Dictionary<string, int>();

	internal static bool Allow(string key, int ms = 1200)
	{
		int now = Game.GameTime;
		if (last.TryGetValue(key, out int t) && now - t >= 0 && now - t < ms)
		{
			GssiLog.Write("clickguard: повтор отброшен: " + key);
			return false;
		}
		last[key] = now;
		return true;
	}
}
