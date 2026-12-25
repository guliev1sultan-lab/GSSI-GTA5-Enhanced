using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using GTA;

namespace GSSI.Core;

public static class Log
{
	private static string fallback;

	public static void Write(string msg)
	{
		string contents = $"[{DateTime.Now:HH:mm:ss.fff}] {msg}{System.Environment.NewLine}";
		if (fallback == null)
		{
			try
			{
				Directory.CreateDirectory(Storage.Dir);
				File.AppendAllText(Storage.PathOf("GSSI.log"), contents);
				return;
			}
			catch (Exception arg)
			{
				fallback = Path.Combine(Path.GetTempPath(), "GSSI.log");
				try
				{
					File.AppendAllText(fallback, $"[{DateTime.Now:HH:mm:ss.fff}] Log folder not writable, logging here: {arg}{System.Environment.NewLine}");
				}
				catch
				{
				}
			}
		}
		try
		{
			File.AppendAllText(fallback, contents);
		}
		catch
		{
		}
	}

	public static void Environment(string modVersion)
	{
		try
		{
			string fileName = Process.GetCurrentProcess().MainModule.FileName;
			string directoryName = Path.GetDirectoryName(fileName);
			Write("================================================================");
			Write("GSSI " + modVersion + ": script loaded (diagnostic logging on).");
			Write("Game: " + fileName + "  version " + Ver(fileName));
			Write($"SHVDN API: {typeof(Script).Assembly.GetName().Version}  file {Ver(typeof(Script).Assembly.Location)}");
			string[] array = new string[3] { "ScriptHookV.dll", "ScriptHookVDotNet.asi", "dinput8.dll" };
			foreach (string text in array)
			{
				Write(text + ": " + (File.Exists(Path.Combine(directoryName, text)) ? Ver(Path.Combine(directoryName, text)) : "MISSING"));
			}
			Write($"Windows: {System.Environment.OSVersion}  64-bit: {System.Environment.Is64BitOperatingSystem}  .NET CLR: {System.Environment.Version}");
			Write("Culture: " + CultureInfo.CurrentCulture.Name + "  data folder: " + Storage.Dir);
			Write("Game folder plugins (*.asi): " + Names(Directory.GetFiles(directoryName, "*.asi")));
			string path = Path.Combine(directoryName, "scripts");
			if (Directory.Exists(path))
			{
				Write("scripts folder: " + Names(Directory.GetFileSystemEntries(path)));
			}
			string dir = Storage.Dir;
			Write(string.Format("Data folder exists: {0}, icons: {1}, ", Directory.Exists(dir), Directory.Exists(Path.Combine(dir, "icons"))) + string.Format("sounds: {0}, settings.json: {1}", Directory.Exists(Path.Combine(dir, "sounds")), File.Exists(Path.Combine(dir, "settings.json"))));
		}
		catch (Exception ex)
		{
			Write("Environment report failed: " + ex);
		}
		static string Names(string[] paths)
		{
			return string.Join(", ", Array.ConvertAll(paths, Path.GetFileName));
		}
		static string Ver(string f)
		{
			try
			{
				FileVersionInfo versionInfo = FileVersionInfo.GetVersionInfo(f);
				return versionInfo.FileVersion + " / " + versionInfo.ProductVersion;
			}
			catch
			{
				return "?";
			}
		}
	}
}
