using System;

namespace GssiLife;

internal static class TerrorbyteShop
{
	internal static bool Visible => WarstockWindow.Visible || SiteCarsWindow.Visible;

	internal static void Tick()
	{
		WarstockWindow.Tick();
		SiteCarsWindow.Tick();
	}

	internal static void Cleanup()
	{
		WarstockWindow.Cleanup();
		SiteCarsWindow.Cleanup();
	}

	internal static void OpenFromWarstock(PlayerState s, Action saveState)
	{
		GssiLog.Write("terrorbyte shop: opened from Warstock -> window " + WarstockWindow.Pending);
		WarstockWindow.OpenFromBrowser(WarstockWindow.Pending, s, saveState);
	}

	internal static void Open(PlayerState s, Action saveState, bool withService = true)
	{
		WarstockWindow.Open(WarstockWindow.Page.Terrorbyte, s, saveState, false, withService);
	}
}
