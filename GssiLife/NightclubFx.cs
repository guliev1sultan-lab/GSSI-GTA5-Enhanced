using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class NightclubFx
{
	private static readonly string[] DjCode = new string[4] { "SOL", "TOU", "DIX", "TBM" };

	private static readonly string[] LightCode = new string[4] { "LED", "GEO", "RIB", "LSER" };

	private static readonly string[] NameCode = new string[9] { "OMEGA", "GEFANGNIS", "PARADISE", "LOS", "MAIS", "PALACE", "GALAXY", "TECH", "FUNHOUSE" };

	private static readonly string[] ScreenModels = new string[3] { "ba_prop_club_screens_02", "ba_prop_club_screens_01", "ba_prop_battle_club_screen" };

	private static readonly Vector3[] FloorSmoke = new Vector3[3]
	{
		new Vector3(-1600f, -3012f, -80f),
		new Vector3(-1595f, -3012f, -80f),
		new Vector3(-1590f, -3012f, -80f)
	};

	private static readonly Vector3[] Machines = new Vector3[4]
	{
		new Vector3(-1602.9324f, -3019.1f, -79.99f),
		new Vector3(-1593.2377f, -3017.05f, -79.99f),
		new Vector3(-1597.1343f, -3008.2f, -79.99f),
		new Vector3(-1589.9657f, -3008.5178f, -79.99f)
	};

	private static readonly Vector3[] MachineRot = new Vector3[4]
	{
		new Vector3(0f, -10f, 66f),
		new Vector3(0f, -10f, 110f),
		new Vector3(0f, -10f, -122.53f),
		new Vector3(0f, -10f, -166.97f)
	};

	private const int IceActiveMs = 60000;

	private const int IceCooldownMs = 120000;

	private int rt = -1;

	private string playlist;
	private bool rtReady;

	private readonly int[] fx = new int[7];

	private bool smoking;

	private int iceNext;

	internal void Begin()
	{
		Clear();
		iceNext = Game.GameTime + 20000;
	}

	internal void Tick(PlayerState state, BusinessState b)
	{
		try
		{
			Screens(state, b);
			Ice(b.PersonalQuarters);
		}
		catch (Exception ex)
		{
			GssiLog.Write("club fx: " + ex.Message);
			Clear();
		}
	}

	private void Screens(PlayerState state, BusinessState b)
	{
		string want = "PL_" + DjCode[NightclubCore.Dj(state, b)] + "_" + LightCode[NightclubCatalog.Light(b) & 3] + "_" + NameCode[NightclubCatalog.Name(b)];
		if (!rtReady)
		{
			const string name = "Club_Projector";
			if (!Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_REGISTERED, name))
			{
				Function.Call(Hash.REGISTER_NAMED_RENDERTARGET, name, false);
			}
			foreach (string m in ScreenModels)
			{
				int h = Game.GenerateHash(m);
				if (!Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_LINKED, h))
				{
					Function.Call(Hash.LINK_NAMED_RENDERTARGET, h);
				}
			}
			rt = Function.Call<int>(Hash.GET_NAMED_RENDERTARGET_RENDER_ID, name);
			rtReady = true;
			playlist = null;
		}
		if (want != playlist)
		{
			playlist = want;
			Function.Call(Hash.SET_TV_CHANNEL_PLAYLIST, 0, want, true);
			Function.Call(Hash.SET_TV_AUDIO_FRONTEND, true);
			Function.Call(Hash.SET_TV_VOLUME, -5f);
			Function.Call(Hash.SET_TV_CHANNEL, 0);
			GssiLog.Write("club fx: screens " + want + " rt " + rt);
		}
		Function.Call(Hash.SET_TEXT_RENDER_ID, rt);
		Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 4);
		Function.Call(Hash.SET_SCRIPT_GFX_DRAW_BEHIND_PAUSEMENU, true);
		Function.Call(Hash.DRAW_TV_CHANNEL, 0.5f, 0.5f, 1f, 1f, 0f, 255, 255, 255, 255);
		Function.Call(Hash.SET_TEXT_RENDER_ID, Function.Call<int>(Hash.GET_DEFAULT_SCRIPT_RENDERTARGET_RENDER_ID));
	}

	private void Ice(bool owned)
	{
		int now = Game.GameTime;
		if (!owned)
		{
			if (smoking) StopIce();
			return;
		}
		if (now < iceNext) return;
		if (smoking)
		{
			StopIce();
			iceNext = now + IceCooldownMs;
			return;
		}
		Function.Call(Hash.REQUEST_NAMED_PTFX_ASSET, "scr_ba_club");
		if (!Function.Call<bool>(Hash.HAS_NAMED_PTFX_ASSET_LOADED, "scr_ba_club"))
		{
			iceNext = now + 500;
			return;
		}
		for (int i = 0; i < 7; i++)
		{
			bool floor = i < 3;
			Vector3 p = floor ? FloorSmoke[i] : Machines[i - 3];
			Vector3 r = floor ? Vector3.Zero : MachineRot[i - 3];
			Function.Call(Hash.USE_PARTICLE_FX_ASSET, "scr_ba_club");
			fx[i] = Function.Call<int>(Hash.START_PARTICLE_FX_LOOPED_AT_COORD, floor ? "scr_ba_club_smoke" : "scr_ba_club_smoke_machine", p.X, p.Y, p.Z, r.X, r.Y, r.Z, floor ? 1f : 5f, false, false, false, true);
			if (fx[i] != 0) Function.Call(Hash.SET_PARTICLE_FX_LOOPED_COLOUR, fx[i], 0.025f, 0f, 0.05f, true);
		}
		smoking = true;
		iceNext = now + IceActiveMs;
		GssiLog.Write("club fx: dry ice on");
	}

	private void StopIce()
	{
		for (int i = 0; i < fx.Length; i++)
		{
			if (fx[i] != 0 && Function.Call<bool>(Hash.DOES_PARTICLE_FX_LOOPED_EXIST, fx[i]))
			{
				Function.Call(Hash.REMOVE_PARTICLE_FX, fx[i], true);
			}
			fx[i] = 0;
		}
		smoking = false;
	}

	internal void Clear()
	{
		try
		{
			StopIce();
			if (rtReady)
			{
				Function.Call(Hash.SET_TV_CHANNEL, -1);
				if (Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_REGISTERED, "Club_Projector"))
				{
					Function.Call(Hash.RELEASE_NAMED_RENDERTARGET, "Club_Projector");
				}
			}
		}
		catch { }
		rt = -1;
		rtReady = false;
		playlist = null;
	}
}
