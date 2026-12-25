using System;
using System.Text.RegularExpressions;
using GTA;
using GTA.UI;

namespace GssiLife;

internal static class GssiNotify
{
	private const int JobLen = 80;
	private const int AskLen = 150;
	private static readonly Regex Codes = new Regex("~[a-zA-Z]~");
	private static readonly Regex Spaces = new Regex("\\s{2,}");
	private static string lastJob;
	private static int lastJobAt;

	public static void Purchase(string text)
	{
		if (string.IsNullOrEmpty(text)) return;
		GssiLog.Write("notify buy: " + Plain(text));
		try { Notification.PostTicker(text, isImportant: true); } catch { }
	}

	public static void Job(string place, string text)
	{
		if (string.IsNullOrEmpty(text)) return;
		string line = (string.IsNullOrEmpty(place) ? "" : Plain(place) + ": ") + Plain(text);
		GssiLog.Write("notify job: " + line);
		int now = Game.GameTime;
		if (line == lastJob && now - lastJobAt < 5000) return;
		lastJob = line;
		lastJobAt = now;
		try { Notification.PostTicker("~c~" + Cut(line, JobLen) + "~s~", isImportant: false); } catch { }
	}

	public static void Auto(string text)
	{
		if (string.IsNullOrEmpty(text)) return;
		GssiLog.Write("notify auto: " + Plain(text));
	}

	public static void Ask(string who, string text)
	{
		if (string.IsNullOrEmpty(text)) return;
		string line = Plain(text);
		GssiLog.Write("notify ask: " + (who ?? "") + " — " + line);
		try { Notification.PostTicker((string.IsNullOrEmpty(who) ? "" : "~b~" + Plain(who) + ":~s~ ") + Cut(line, AskLen), isImportant: true); } catch { }
	}

	public static void Result(string place, string err, string okText)
	{
		if (!string.IsNullOrEmpty(err)) { Purchase(err.StartsWith("~") ? err : "~r~" + err); return; }
		Job(place, okText);
	}

	internal static string Plain(string s)
	{
		if (string.IsNullOrEmpty(s)) return "";
		s = s.Replace("~n~", " ");
		s = Codes.Replace(s, "");
		return Spaces.Replace(s, " ").Trim();
	}

	private static string Cut(string s, int max) => s.Length <= max ? s : s.Substring(0, max - 1).TrimEnd() + "…";
}
