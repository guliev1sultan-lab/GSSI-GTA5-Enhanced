using System;
using GTA;
using GTA.Native;
using GSSI.Jobs;

namespace GSSI.Core;

public static class Wallet
{
	private static readonly string[] CashStats = new string[3] { "SP0_TOTAL_CASH", "SP1_TOTAL_CASH", "SP2_TOTAL_CASH" };

	public static int Money
	{
		get
		{
			int num = ProxyIndex();
			if (num < 0)
			{
				return Game.Player.Money;
			}
			OutputArgument outputArgument = new OutputArgument();
			Function.Call(Hash.STAT_GET_INT, Game.GenerateHash(CashStats[num]), outputArgument, -1);
			return outputArgument.GetResult<int>();
		}
		set
		{
			int num = ProxyIndex();
			if (num < 0)
			{
				Game.Player.Money = value;
			}
			else
			{
				Function.Call(Hash.STAT_SET_INT, Game.GenerateHash(CashStats[num]), Math.Max(0, value), true);
			}
		}
	}

	private static int ProxyIndex()
	{
		return SkinChanger.ProxyCharacter switch
		{
			"trevor" => 2,
			"franklin" => 1,
			"michael" => 0,
			_ => -1,
		};
	}
}
