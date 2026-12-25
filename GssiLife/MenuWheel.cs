using GTA.Native;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal static class MenuWheel
{
	internal static void Tick(ObjectPool pool)
	{
		if (pool == null || !pool.AreAnyVisible)
		{
			return;
		}

		Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 14, true);
		Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 15, true);
		Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 16, true);
		Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 17, true);
		bool up = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, 241);
		bool down = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, 242);
		if (!up && !down)
		{
			return;
		}
		foreach (IProcessable p in pool)
		{
			if (p is NativeMenu menu && menu.Visible && menu.Items.Count > 0)
			{
				if (up)
				{
					menu.Previous();
				}
				else
				{
					menu.Next();
				}
				return;
			}
		}
	}
}
