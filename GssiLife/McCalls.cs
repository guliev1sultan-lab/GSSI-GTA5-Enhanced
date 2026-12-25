using GTA;

namespace GssiLife;

internal static class McCalls
{
	private static readonly string[] Sale = new string[13]
	{
		"BPLES_CONV", "BPLES_AIRD", "BPLES_HELI", "BPLES_TRASH", "BPLES_INNEED", "BPLES_POST", "BPLES_STING", "BPLES_PROVEN", "BPLES_BEN", "BPLES_BORDER",
		"BPLES_DROPS", "BPLES_RACE", "BPLES_CLUB"
	};

	private static readonly string[] Steal = new string[15]
	{
		"BPLES_REWEED", "BPLES_FRAG", "BPLES_RELAB", "BPLES_RECHEM", "BPLES_KILLD", "BPLES_REMEET", "BPLES_CRATES", "BPLES_SECVAN", "BPLES_REPAIR", "BPLES_LURE",
		"BPLES_REBANK", "BPLES_REINT", "BPLES_REMEL", "BPLES_REFIRE", "BPLES_REFLAR"
	};

	private static string pending;

	private static string voice;

	private static string block;

	private static int at;

	private static int speaker = 2;

	internal static string SaleRoot(int variant, int r)
	{
		if (variant >= 0 && variant < Sale.Length)
		{
			return Sale[variant];
		}
		return "BPLES_SGEN" + (1 + (r % 3 + 3) % 3);
	}

	internal static string StealRoot(int variant)
	{
		if (variant == 20)
		{
			return "BPLES_STEALV";
		}
		return (variant >= 0 && variant < Steal.Length) ? Steal[variant] : null;
	}

	internal static string RaidRoot(bool police, int factoryType, int r)
	{
		if (police)
		{
			int num = (r % 3 + 3) % 3;
			return (num == 0) ? "BPLES_RAID" : ("BPLES_RAID" + (num + 1));
		}
		return factoryType switch
		{
			0 => "BPLES_RETR",
			1 => "BPLES_SNITCH",
			2 => "BPLES_SHOOT",
			3 => "BPLES_CRASH",
			_ => "BPLES_GETA",
		};
	}

	internal static string ContractRoot(int contract, int variant, int r)
	{
		int num = (r % 3 + 3) % 3;
		int num2 = (r % 2 + 2) % 2;
		switch (contract)
		{
		case 0:
			return (variant % 3 == 1) ? "BPMLA_GUNV" : ((variant % 3 == 2) ? "BPMAL_GUNA" : "BPMAL_GUNL");
		case 1:
			return "BPMAL_BURN" + (num + 1);
		case 2:
			return "BPMAL_VANS" + (num2 + 1);
		case 3:
			return "BPMAL_JAIL" + (num + 1);
		case 4:
			return "BPMAL_SHUT" + (num + 1);
		case 5:
			return "BPMAL_GFH" + (num + 1);
		case 6:
			return "BPMAL_NINE" + (num + 1);
		case 7:
		{
			string text = ((variant % 3 == 1) ? "BPMAL_BTP3" : ((variant % 3 == 2) ? "BPMAL_BTP2" : "BPMAL_BTP1"));
			return (num2 == 0) ? text : (text + "B");
		}
		case 8:
			return "BPMAL_POW" + (num + 1);
		case 9:
			return "BPMAL_CRACK" + (num + 1);
		default:
			return null;
		}
	}

	internal static string BunkerSaleRoot(int variant, int r)
	{
		int num = (r % 3 + 3) % 3 + 1;
		return variant switch
		{
			0 => "GNRC_PHAN" + num,
			1 => "GNRC_FTL" + num,
			2 => "GNRC_SRTT" + num,
			3 => "GNRC_SMHC" + num,
			4 => "GNRC_SMAM" + num,
			_ => "GNRC_SMWC" + num,
		};
	}

	internal static string BunkerStealRoot(int variant, int r)
	{
		return (variant == 0) ? ("GNRC_RSFS" + ((r % 2 + 2) % 2 + 1)) : ("GNRC_RSDIV" + ((r % 3 + 3) % 3 + 1));
	}

	internal static string BunkerRaidRoot(int r)
	{
		int num = (r % 3 + 3) % 3;
		return (num == 0) ? "GNRC_DDBUC" : ("GNRC_DDBUC" + (num + 1));
	}

	internal static void QueueCall(string callVoice, string callBlock, int callSpeaker, string root, int delayMs)
	{
		if (root != null)
		{
			pending = root;
			voice = callVoice;
			block = callBlock;
			speaker = callSpeaker;
			at = Game.GameTime + delayMs;
		}
	}

	internal static void Queue(bool malcolm, string root, int delayMs)
	{
		if (root != null)
		{
			pending = root;
			voice = (malcolm ? "MALCOLM" : "LJT");
			block = (malcolm ? "BPMALAU" : "BPLESAU");
			speaker = 2;
			at = Game.GameTime + delayMs;
		}
	}

	internal static void Tick()
	{
		if (pending != null && Game.GameTime >= at)
		{
			if (Dialogue.Phone(speaker, voice, block, pending))
			{
				GssiLog.Write("mc call " + pending);
				pending = null;
			}
			else if (Game.GameTime > at + 15000)
			{
				pending = null;
			}
		}
	}
}
