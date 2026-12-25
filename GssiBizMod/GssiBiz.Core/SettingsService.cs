using System;
using System.IO;
using GssiBiz.Infrastructure;
using GssiBiz.Models;

namespace GssiBiz.Core;

internal sealed class SettingsService
{
	private readonly Logger logger;

	public SettingsService(Logger logger)
	{
		this.logger = logger;
	}

	public GssiBizSettings Load(string path)
	{
		string fullPath = Path.GetFullPath(path);
		GssiBizSettings bizSettings;
		if (File.Exists(fullPath))
		{
			try
			{
				logger.Info("Loading settings: " + fullPath);
				bizSettings = JsonFile.Read<GssiBizSettings>(fullPath);
				if (bizSettings == null)
				{
					throw new InvalidDataException("Settings root is null.");
				}
			}
			catch (Exception exception)
			{
				logger.Exception("Settings at " + fullPath + " could not be loaded; defaults are used without changing the file", exception);
				bizSettings = new GssiBizSettings();
			}
		}
		else
		{
			bizSettings = new GssiBizSettings();
			CreateDefaults(fullPath, bizSettings);
		}
		foreach (string item in bizSettings.Normalize())
		{
			logger.Warn("Config: " + item);
		}
		return bizSettings;
	}

	private void CreateDefaults(string path, GssiBizSettings settings)
	{
		try
		{
			var value = new { settings.InteractionKey, settings.PayoutHour, settings.IncomeVariationPercent, settings.ShowAvailableBusinessBlips, settings.ShowOwnedBusinessBlips, settings.InteractionDistance, settings.BusinessEventChancePercent, settings.BusinessEventCooldownDays };
			JsonFile.WriteNew(path, JsonFile.Serialize(value));
			logger.Info("Created default settings: " + path);
		}
		catch (Exception ex)
		{
			if (File.Exists(path))
			{
				logger.Info("Settings were created concurrently: " + path);
			}
			else
			{
				logger.Warn("Could not create settings at " + path + "; in-memory defaults remain active. " + ex.Message);
			}
		}
	}
}
