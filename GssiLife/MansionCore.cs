using System;
using System.Collections.Generic;
using System.Globalization;

namespace GssiLife;

internal static class MansionCore
{
	private const string BoostKey = "concierge.boost";

	private const string LastKey = "concierge.lastBoost";

	private const string SecurityKey = "mansion.security";

	private const string PersonaKey = "concierge.persona";

	private const string MuteKey = "concierge.mute";

	internal const int GarageSlots = 20;

	internal static readonly string[] BoostCategories = new string[7] { "mc_meth", "mc_weed", "mc_cocaine", "mc_cash", "mc_documents", "bunker", "acid_lab" };

	internal static List<BusinessState> Owned(PlayerState s)
	{
		List<BusinessState> list = new List<BusinessState>();
		foreach (BusinessState value in s.Businesses.Values)
		{
			if (value.Owned && value.Category == "mansion" && value.Location >= 0 && value.Location < MansionCatalog.Sites.Length)
			{
				list.Add(value);
			}
		}
		return list;
	}

	internal static bool OwnsAny(PlayerState s)
	{
		return Owned(s).Count > 0;
	}

	internal static int Persona(PlayerState s)
	{
		string value;
		int result;
		return (s.Data.TryGetValue("concierge.persona", out value) && int.TryParse(value, out result)) ? Math.Max(0, Math.Min(2, result)) : 0;
	}

	internal static void SetPersona(PlayerState s, int p)
	{
		s.Data["concierge.persona"] = Math.Max(0, Math.Min(2, p)).ToString(CultureInfo.InvariantCulture);
	}

	internal static bool Muted(PlayerState s)
	{
		return s.Data.ContainsKey("concierge.mute");
	}

	internal static void SetMuted(PlayerState s, bool m)
	{
		if (m)
		{
			s.Data["concierge.mute"] = "1";
		}
		else
		{
			s.Data.Remove("concierge.mute");
		}
	}

	internal static bool SecurityTeam(PlayerState s)
	{
		return s.Data.ContainsKey("mansion.security");
	}

	internal static bool TryBuySecurity(PlayerState s, Action save)
	{
		if (SecurityTeam(s) || !OwnsAny(s) || s.Bank < 1750000)
		{
			return false;
		}
		s.Bank -= 1750000L;
		s.Data["mansion.security"] = "1";
		try
		{
			save();
		}
		catch
		{
			s.Bank += 1750000L;
			s.Data.Remove("mansion.security");
			throw;
		}
		return true;
	}

	internal static void SetSecurity(PlayerState s, bool on)
	{
		if (on)
		{
			s.Data["mansion.security"] = "1";
		}
		else
		{
			s.Data.Remove("mansion.security");
		}
	}

	internal static int PendingReload = -1;

	internal static void MoveGarage(PlayerState s, string fromId, string toId)
	{
		if (string.IsNullOrEmpty(fromId) || string.IsNullOrEmpty(toId) || fromId == toId)
		{
			return;
		}
		int to = 0;
		for (int i = 0; i < 20; i++)
		{
			string key = fromId + ".car" + i.ToString(CultureInfo.InvariantCulture);
			if (!s.Data.TryGetValue(key, out var car))
			{
				continue;
			}
			while (to < 20 && s.Data.ContainsKey(toId + ".car" + to.ToString(CultureInfo.InvariantCulture)))
			{
				to++;
			}
			if (to >= 20)
			{
				break;
			}
			s.Data[toId + ".car" + to.ToString(CultureInfo.InvariantCulture)] = car;
			s.Data.Remove(key);
		}
	}

	internal static bool NegatesRaids(PlayerState s, BusinessState b)
	{
		return (b != null && b.SecurityLevel > 0 && SecurityTeam(s) && OwnsAny(s)) || (b != null && Reputation.SlowsRaids());
	}

	private static bool Read(PlayerState s, out string id, out long endTicks)
	{
		id = null;
		endTicks = 0L;
		if (!s.Data.TryGetValue("concierge.boost", out var value))
		{
			return false;
		}
		int num = value.LastIndexOf('|');
		if (num <= 0 || !long.TryParse(value.Substring(num + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out endTicks))
		{
			return false;
		}
		id = value.Substring(0, num);
		return true;
	}

	internal static string ActiveBoost(PlayerState s, DateTime nowUtc)
	{
		string id;
		long endTicks;
		return (Read(s, out id, out endTicks) && nowUtc.Ticks < endTicks) ? id : null;
	}

	internal static TimeSpan BoostLeft(PlayerState s, DateTime nowUtc)
	{
		string id;
		long endTicks;
		return (Read(s, out id, out endTicks) && nowUtc.Ticks < endTicks) ? TimeSpan.FromTicks(endTicks - nowUtc.Ticks) : TimeSpan.Zero;
	}

	internal static int BoostFactor(PlayerState s, BusinessState b, DateTime nowUtc)
	{
		return (b == null || !OwnsAny(s) || !(ActiveBoost(s, nowUtc) == b.Id)) ? 1 : 3;
	}

	internal static bool Eligible(BusinessState b)
	{
		return b != null && b.Owned && Array.IndexOf(BoostCategories, b.Category) >= 0;
	}

	internal static bool CanBoost(PlayerState s, BusinessState b, DateTime nowUtc)
	{
		s.Data.TryGetValue("concierge.lastBoost", out var value);
		return OwnsAny(s) && Eligible(b) && ActiveBoost(s, nowUtc) == null && value != b.Id;
	}

	internal static bool TryBoost(PlayerState s, BusinessState b, DateTime nowUtc, Action save)
	{
		if (!CanBoost(s, b, nowUtc))
		{
			return false;
		}
		s.Data.TryGetValue("concierge.boost", out var value);
		s.Data.TryGetValue("concierge.lastBoost", out var value2);
		s.Data["concierge.boost"] = b.Id + "|" + nowUtc.AddHours(24.0).Ticks.ToString(CultureInfo.InvariantCulture);
		s.Data["concierge.lastBoost"] = b.Id;
		try
		{
			save();
		}
		catch
		{
			if (value == null)
			{
				s.Data.Remove("concierge.boost");
			}
			else
			{
				s.Data["concierge.boost"] = value;
			}
			if (value2 == null)
			{
				s.Data.Remove("concierge.lastBoost");
			}
			else
			{
				s.Data["concierge.lastBoost"] = value2;
			}
			throw;
		}
		return true;
	}

	internal static string GarageKey(BusinessState m, int slot)
	{
		return m.Id + ".car" + slot.ToString(CultureInfo.InvariantCulture);
	}

	internal static int FreeSlot(PlayerState s, BusinessState m)
	{
		for (int i = 0; i < 20; i++)
		{
			if (!s.Data.ContainsKey(GarageKey(m, i)))
			{
				return i;
			}
		}
		return -1;
	}
}
