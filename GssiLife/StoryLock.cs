using System.Collections.Generic;
using GTA;
using GTA.Native;

namespace GssiLife;

internal sealed class StoryLock
{
	private static readonly string[] Scripts = new string[5] { "mission_triggerer_a", "mission_triggerer_b", "mission_triggerer_c", "mission_triggerer_d", "comms_controller" };

	private static readonly int[] MissionSprites = new int[15]
	{
		76, 77, 78, 79, 86, 88, 120, 124, 208, 209,
		210, 211, 214, 352, 355
	};

	private static readonly int[] ForSaleSprites = new int[2] { 370, 371 };

	private int next;

	private readonly HashSet<string> reported = new HashSet<string>();

	internal void Tick()
	{
		int gameTime = Game.GameTime;
		if (gameTime < next)
		{
			return;
		}
		next = gameTime + 3000;
		string[] scripts = Scripts;
		foreach (string text in scripts)
		{
			int num = Game.GenerateHash(text);
			if (Function.Call<int>(Hash.GET_NUMBER_OF_THREADS_RUNNING_THE_SCRIPT_WITH_THIS_HASH, num) > 0)
			{
				Function.Call(Hash.TERMINATE_ALL_SCRIPTS_WITH_THIS_NAME, text);
				if (reported.Add(text))
				{
					GssiLog.Write("story lock: stopped " + text);
				}
			}
		}
		Hide(MissionSprites);
		Hide(ForSaleSprites);
	}

	private static void Hide(int[] sprites)
	{
		foreach (int num in sprites)
		{
			int num2 = Function.Call<int>(Hash.GET_FIRST_BLIP_INFO_ID, num);
			while (Function.Call<bool>(Hash.DOES_BLIP_EXIST, num2))
			{
				Function.Call(Hash.SET_BLIP_DISPLAY, num2, 0);
				num2 = Function.Call<int>(Hash.GET_NEXT_BLIP_INFO_ID, num);
			}
		}
	}
}
