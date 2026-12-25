using System;
using GSSI.Core;

namespace GSSI.Gangs;

public static class Difficulty
{
	public const string Easy = "easy";

	public const string Normal = "normal";

	public const string Hard = "hard";

	public static readonly string[] All = new string[3] { "easy", "normal", "hard" };

	internal static Settings S;

	public static string Current
	{
		get
		{
			if (S != null && !string.IsNullOrEmpty(S.Difficulty))
			{
				return S.Difficulty;
			}
			return "normal";
		}
	}

	public static bool IsEasy => Current == "easy";

	public static bool IsHard => Current == "hard";

	public static int MaxFighters
	{
		get
		{
			if (S != null)
			{

				int file = IsEasy ? S.FightersEasy : (IsHard ? S.FightersHard : S.FightersNormal);
				int half = IsEasy ? 12 : (IsHard ? 22 : 17);
				return Math.Max(1, Math.Min(file, half));
			}
			return 17;
		}
	}

	public static float WarChance
	{
		get
		{
			if (!IsHard)
			{
				return 1.7f;
			}
			return 2.295f;
		}
	}

	public static float RaidSize
	{
		get
		{
			if (!IsEasy)
			{
				if (!IsHard)
				{
					return 1.5f;
				}
				return 2f;
			}
			return 1f;
		}
	}

	public static int RaidFloor
	{
		get
		{
			if (!IsHard)
			{
				return 10;
			}
			return 15;
		}
	}

	public static float ExpansionChance
	{
		get
		{
			if (!IsEasy)
			{
				if (!IsHard)
				{
					return 1f;
				}
				return 2.2f;
			}
			return 0.5f;
		}
	}

	public static float ExpansionInterval
	{
		get
		{
			if (!IsHard)
			{
				return 1f;
			}
			return 0.5f;
		}
	}

	public static float Authority
	{
		get
		{
			if (!IsEasy)
			{
				if (!IsHard)
				{
					return 1f;
				}
				return 0.65f;
			}
			return 1.35f;
		}
	}

	public static float StreakAuthority => (IsHard ? 30f : 40f) / (float)MaxFighters;

	public static float TraderRep
	{
		get
		{
			if (!IsEasy)
			{
				if (!IsHard)
				{
					return 1f;
				}
				return 0.65f;
			}
			return 1.35f;
		}
	}

	public static bool HeavyWeapons => IsHard;

	public static bool LoseInventoryOnDeath => !IsEasy;

	public static float Income
	{
		get
		{
			if (!IsEasy)
			{
				if (!IsHard)
				{
					return 1f;
				}
				return 0.8f;
			}
			return 1.25f;
		}
	}

	public static string Name(string d)
	{
		return Loc.T("diff." + d);
	}

	public const float RaidDensity = 0.5f;

	public const int HangoutsCap = 2;

	public static int RaidCount(Random rnd)
	{
		int minValue = Math.Min(S.RaidMin, S.RaidMax);
		int num = Math.Max(S.RaidMin, S.RaidMax);
		return Math.Max(3, (int)Math.Round((float)Math.Max(RaidFloor, (int)Math.Round((float)rnd.Next(minValue, num + 1) * RaidSize)) * RaidDensity));
	}
}
