using GTA;
using GTA.UI;

namespace GssiLife;

internal static class BigMessage
{
	private static Scaleform movie;

	private static int until;

	internal static void ShowMessage(string title, string text, int ms)
	{
		if (movie == null)
		{
			movie = new Scaleform("MP_BIG_MESSAGE_FREEMODE");
		}
		int num = Game.GameTime + 1500;
		while (!movie.IsLoaded && Game.GameTime < num)
		{
			Script.Yield();
		}
		if (!movie.IsLoaded)
		{
			Notification.PostTicker(title + ": " + text, isImportant: true);
			return;
		}
		movie.CallFunction("SHOW_SHARD_CENTERED_MP_MESSAGE", title, text, 5, 2);
		until = Game.GameTime + ms;
	}

	internal static void Tick()
	{
		if (movie != null && Game.GameTime <= until)
		{
			movie.Render2D();
		}
	}
}
