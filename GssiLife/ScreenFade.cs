using System;
using GTA;
using GTA.Native;

namespace GssiLife;

internal static class ScreenFade
{
	internal const int FadeMs = 2000;

	private static int handle = -1;

	private static int startedAt;

	private static int lastDrawAt;

	internal static int Alpha(int elapsedMs)
	{
		return (elapsedMs >= 2000) ? 255 : Math.Max(0, elapsedMs * 255 / 2000);
	}

	internal static void Draw(Scaleform movie)
	{
		int gameTime = Game.GameTime;
		if (movie.Handle != handle || gameTime - lastDrawAt > 500)
		{
			handle = movie.Handle;
			startedAt = gameTime;
		}
		lastDrawAt = gameTime;
		Function.Call(Hash.DRAW_SCALEFORM_MOVIE_FULLSCREEN, movie.Handle, 255, 255, 255, Alpha(gameTime - startedAt), 0);
	}
}
