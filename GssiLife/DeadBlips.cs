using GTA;
using GTA.Native;

namespace GssiLife;

internal static class DeadBlips
{
	private static int nextAt;

	internal static void Tick()
	{
		if (Game.GameTime < nextAt)
		{
			return;
		}
		nextAt = Game.GameTime + 500;
		Blip[] allBlips = World.GetAllBlips();
		foreach (Blip blip in allBlips)
		{
			if (!(blip == null) && blip.Exists() && (Function.Call<int>(Hash.GET_BLIP_INFO_ID_TYPE, blip.Handle) == 1 || Function.Call<int>(Hash.GET_BLIP_INFO_ID_TYPE, blip.Handle) == 2))
			{
				int num = Function.Call<int>(Hash.GET_BLIP_INFO_ID_ENTITY_INDEX, blip.Handle);
				if (num != 0 && Function.Call<bool>(Hash.DOES_ENTITY_EXIST, num) && Function.Call<bool>(Hash.IS_ENTITY_A_PED, num) && Function.Call<bool>(Hash.IS_ENTITY_DEAD, num, false) && blip.Color == BlipColor.Red)
				{
					blip.Delete();
				}
			}
		}
	}
}
