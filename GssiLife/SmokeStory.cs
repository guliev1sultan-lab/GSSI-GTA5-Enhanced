using System;
using System.Globalization;
using System.IO;
using GTA;

namespace GssiLife;

internal static class SmokeStory
{
	internal const string BizId = "vespucci_smoke_on_water";
	internal const string Category = "smoke_on_the_water";
	internal const string WashKey = "smoke_on_the_water.wash";

	private static bool owned;
	private static int level = 1;
	private static bool staff;
	private static int nextRead;
	private static bool seen;
	private static string savePath;

	internal static bool Owned { get { Refresh(); return owned; } }

	internal static int Level { get { Refresh(); return level; } }

	private static void Refresh()
	{
		int now = Environment.TickCount;
		if (seen && unchecked(now - nextRead) < 0) return;
		nextRead = unchecked(now + 2000);
		bool o = false;
		int lv = 1;
		bool st = false;
		try
		{
			if (savePath == null)
				savePath = Path.Combine(Path.GetDirectoryName(typeof(SmokeStory).Assembly.Location), "GssiBiz", "GssiBiz.save.json");
			if (File.Exists(savePath))
			{
				string t;
				using (var fs = new FileStream(savePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
				using (var sr = new StreamReader(fs)) t = sr.ReadToEnd();
				int a = t.IndexOf("\"OwnedBusinesses\"", StringComparison.Ordinal);
				int b = a < 0 ? -1 : t.IndexOf(']', a);
				if (a >= 0 && b > a) o = t.Substring(a, b - a).IndexOf("\"" + BizId + "\"", StringComparison.OrdinalIgnoreCase) >= 0;
				if (o)
				{
					lv = Math.Max(1, Math.Min(3, ReadInt(t, "\"UpgradeLevels\"", "\"" + BizId + "\":", 1)));
					int sa = t.IndexOf("\"BusinessStaff\"", StringComparison.Ordinal);
					if (sa >= 0)
					{
						int k = t.IndexOf("\"" + BizId + "\":[", sa, StringComparison.Ordinal);
						if (k >= 0)
						{
							int e = t.IndexOf(']', k);
							st = e > k && t.Substring(k, e - k).Contains("\"Id\"");
						}
					}
				}
			}
		}
		catch (Exception ex) { GssiLog.Write("smoke logic: read GssiBiz save: " + ex.Message); return; }
		bool changed = !seen || o != owned;
		owned = o; level = lv; staff = st; seen = true;
		if (changed)
			GssiLog.Write(o ? "smoke logic: story smoke owned -> online features on (level " + lv + ", staff " + (st ? "yes" : "no") + ")" : "smoke logic: story smoke not owned -> online features off");
	}

	private static int ReadInt(string t, string section, string key, int def)
	{
		int s = t.IndexOf(section, StringComparison.Ordinal);
		if (s < 0) return def;
		int k = t.IndexOf(key, s, StringComparison.Ordinal);
		if (k < 0) return def;
		k += key.Length;
		int e = k;
		while (e < t.Length && char.IsDigit(t[e])) e++;
		return e > k && int.TryParse(t.Substring(k, e - k), NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : def;
	}

	internal static int Rate => Math.Min(95, 85 + (staff ? 5 : 0) + Math.Max(0, Level - 1) * 2);

	internal static string Status(PlayerState s) => s == null ? null : DirtyMoney.Status(s, Category);

	internal static bool CanWash(PlayerState s) => s != null && Owned && Status(s) == null && DirtyMoney.Balance(s) > 0;

	internal static string StartWash(PlayerState s)
	{
		if (s == null || !Owned) return "Сюжетный Smoke on the Water не куплен (GSSI)";
		if (Status(s) != null) return "Smoke уже отмывает деньги";
		long amt = Math.Min(DirtyMoney.Balance(s), DirtyMoney.WashCap);
		if (amt <= 0) return "Грязных денег нет";
		DirtyMoney.Take(s, amt);
		long ready = DateTime.UtcNow.Ticks / TimeSpan.TicksPerMinute + DirtyMoney.WashMinutes;
		s.Data[WashKey] = amt.ToString(CultureInfo.InvariantCulture) + "|" + ready.ToString(CultureInfo.InvariantCulture);
		GssiLog.Write("smoke launder: start $" + amt.ToString(CultureInfo.InvariantCulture) + " -> $" + (amt * Rate / 100).ToString(CultureInfo.InvariantCulture) + " rate " + Rate + "% in " + DirtyMoney.WashMinutes + " min");
		return "Отмывание началось: $" + amt.ToString("N0") + " → $" + (amt * Rate / 100).ToString("N0") + " через " + DirtyMoney.WashMinutes + " мин";
	}

	private static int nextTick;

	internal static void Tick(PlayerState s, Action save)
	{
		if (s == null) return;
		int now = Game.GameTime;
		if (now < nextTick) return;
		nextTick = now + 1000;
		try
		{
			Refresh();
			if (!s.Data.TryGetValue(WashKey, out string w)) return;
			string[] p = w.Split('|');
			if (p.Length < 2 || !long.TryParse(p[0], out long amt) || !long.TryParse(p[1], out long ready)) { s.Data.Remove(WashKey); return; }
			if (DateTime.UtcNow.Ticks / TimeSpan.TicksPerMinute < ready) return;
			long clean = amt * Rate / 100;
			GssiLedger.Income(Category, clean, "Отмывание денег");
			s.Data.Remove(WashKey);
			GssiNotify.Auto("Отмыто в Smoke on the Water: +$" + clean.ToString("N0"));
			GssiLog.Write("smoke launder: done $" + amt.ToString(CultureInfo.InvariantCulture) + " -> $" + clean.ToString(CultureInfo.InvariantCulture));
			try { save(); } catch { }
		}
		catch (Exception ex) { GssiLog.Write("smoke launder: tick " + ex.Message); }
	}
}
