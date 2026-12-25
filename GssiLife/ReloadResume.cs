using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal static class ReloadResume
{
	private const int WindowMs = 10000;

	private static int windowEnd = -1;

	private static readonly HashSet<string> done = new HashSet<string>();

	internal static bool Open
	{
		get
		{
			if (windowEnd < 0)
			{
				windowEnd = Game.GameTime + WindowMs;
			}
			return Game.GameTime < windowEnd;
		}
	}

	internal static int PlayerInterior()
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists() || me.IsDead)
		{
			return 0;
		}
		int id = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me);
		if (id == 0 || !Function.Call<bool>(Hash.IS_INTERIOR_READY, id))
		{
			return 0;
		}
		return id;
	}

	internal static int InteriorAt(Vector3 probe)
	{
		return Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, probe.X, probe.Y, probe.Z);
	}

	internal static bool Check(string tag, Vector3 probe)
	{
		if (done.Contains(tag) || !Open)
		{
			return false;
		}
		int cur = PlayerInterior();
		if (cur == 0 || cur != InteriorAt(probe))
		{
			return false;
		}
		done.Add(tag);
		return true;
	}

	internal static bool Claim(string tag)
	{
		if (done.Contains(tag) || !Open)
		{
			return false;
		}
		done.Add(tag);
		return true;
	}

	internal static bool Pending(string tag)
	{
		return !done.Contains(tag) && Open;
	}

	internal static void Log(string who, string what)
	{
		GssiLog.Write(who + ": resumed inside after reload" + (string.IsNullOrEmpty(what) ? "" : " - " + what));
	}
}
