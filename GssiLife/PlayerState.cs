using System;
using System.Collections.Generic;

namespace GssiLife;

public sealed class PlayerState
{
	public const int FormatVersion = 1;

	public string Protagonist = "Franklin";

	public long Cash;

	private long bank;

	public long Bank
	{
		get
		{
			try
			{
				if (GTA.Game.Player != null) bank = GTA.Game.Player.Money;
			}
			catch
			{
			}
			return bank;
		}
		set
		{
			long v = Math.Max(0L, Math.Min(int.MaxValue, value));
			bank = v;
			try
			{
				if (GTA.Game.Player != null && GTA.Game.Player.Money != (int)v) GTA.Game.Player.Money = (int)v;
			}
			catch
			{
			}
		}
	}

	internal void SetBankFromFile(long value)
	{
		bank = value;
	}

	public readonly Dictionary<string, BusinessState> Businesses = new Dictionary<string, BusinessState>(StringComparer.OrdinalIgnoreCase);

	public readonly Dictionary<string, string> Data = new Dictionary<string, string>(StringComparer.Ordinal);

	public BusinessState Business(string id)
	{
		if (!Businesses.TryGetValue(id, out var value))
		{
			value = new BusinessState();
			value.Id = id;
			Businesses.Add(id, value);
		}
		return value;
	}

	public BusinessState BuyExclusive(string id, string category, int location)
	{
		foreach (BusinessState value in Businesses.Values)
		{
			if (value.Owned && string.Equals(value.Category, category, StringComparison.OrdinalIgnoreCase))
			{
				value.Owned = false;
			}
		}
		BusinessState businessState = Business(id);
		businessState.Category = category;
		businessState.Location = location;
		businessState.Owned = true;
		return businessState;
	}
}
