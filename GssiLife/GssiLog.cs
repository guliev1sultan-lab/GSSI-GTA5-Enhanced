using System;
using System.Globalization;
using System.IO;

namespace GssiLife;

public static class GssiLog
{
	private static string path;

	public static string Dir => path == null ? null : Path.GetDirectoryName(path);

	public static void Init(string dir)
	{
		path = Path.Combine(dir, "gssilife.log");
		try
		{
			if (File.Exists(path) && new FileInfo(path).Length > 524288)
			{
				File.Delete(path);
			}
		}
		catch
		{
		}
		Write("---- GssiLife started ----");
	}

	public static void Write(string message)
	{
		if (path == null)
		{
			return;
		}
		try
		{
			File.AppendAllText(path, DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + " " + message + Environment.NewLine);
		}
		catch
		{
		}
	}
}
