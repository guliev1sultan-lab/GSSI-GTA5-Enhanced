using System;
using System.IO;

namespace GssiBiz.Core;

internal sealed class GssiBizPaths
{
	public string AssemblyFile { get; }

	public string DataDirectory { get; }

	public string BusinessesFile { get; }

	public string SettingsFile { get; }

	public string SaveFile { get; }

	public string LogFile { get; }

	public GssiBizPaths()
		: this(typeof(GssiBizPaths).Assembly.Location)
	{
	}

	internal GssiBizPaths(string assemblyLocation)
	{
		if (string.IsNullOrWhiteSpace(assemblyLocation))
		{
			throw new InvalidOperationException("The GssiBiz assembly location is unavailable.");
		}
		AssemblyFile = Path.GetFullPath(assemblyLocation);

		DataDirectory = Path.Combine(Path.GetDirectoryName(AssemblyFile), "GssiBiz");
		Directory.CreateDirectory(DataDirectory);
		if (string.IsNullOrWhiteSpace(DataDirectory))
		{
			throw new InvalidOperationException("The GssiBiz installation directory is unavailable.");
		}
		BusinessesFile = Path.Combine(DataDirectory, "businesses.json");
		SettingsFile = Path.Combine(DataDirectory, "GssiBiz.settings.json");
		SaveFile = Path.Combine(DataDirectory, "GssiBiz.save.json");
		LogFile = Path.Combine(DataDirectory, "GssiBiz.log");
	}

	public void EnsureDirectory()
	{
		Directory.CreateDirectory(DataDirectory);
	}
}
