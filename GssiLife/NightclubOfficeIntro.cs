using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class NightclubOfficeIntro
{
	private struct Shot
	{
		public int Ms;

		public Vector3 P0;

		public Vector3 R0;

		public Vector3 P1;

		public Vector3 R1;

		public float F0;

		public float F1;

		public string Text;
	}

	private const string SeenKey = "club.officeIntro";

	private static readonly Shot[] Shots = new Shot[3]
	{
		new Shot
		{
			Ms = 13000,
			P0 = new Vector3(-1607.6981f, -3013.9546f, -74.6542f),
			R0 = new Vector3(-5.6724f, 0f, 144.9169f),
			F0 = 50f,
			P1 = new Vector3(-1607.6992f, -3013.9539f, -74.6544f),
			R1 = new Vector3(-7.0496f, 0.1884f, 66.3717f),
			F1 = 50f,
			Text = "CLUB_TUT_0"
		},
		new Shot
		{
			Ms = 8000,
			P0 = new Vector3(-1618.4554f, -3011.8496f, -73.746f),
			R0 = new Vector3(-8.805f, 0f, 0.8071f),
			F0 = 50f,
			P1 = new Vector3(-1618.439f, -3012.8022f, -73.6969f),
			R1 = new Vector3(-6.828f, 0.0307f, 0.8568f),
			F1 = 50f,
			Text = "CLUB_TUT_1"
		},
		new Shot
		{
			Ms = 10000,
			P0 = new Vector3(-1619.5405f, -3012.8901f, -74.6523f),
			R0 = new Vector3(-8.8373f, 0f, -107.5281f),
			F0 = 50f,
			P1 = new Vector3(-1618.0817f, -3013.3518f, -74.8903f),
			R1 = new Vector3(-7.4677f, 0f, -107.5281f),
			F1 = 50f,
			Text = "CLUB_TUT_2"
		}
	};

	private static readonly int OfficeRoom = Game.GenerateHash("Int_01_orifice");

	private int shot = -1;

	private int shotEnd;

	private int camA;

	private int camB;

	internal bool Active => shot >= 0;

	internal bool ShouldStart(Ped me, PlayerState state)
	{
		if (Active || state.Data.ContainsKey("club.officeIntro") || me.IsInVehicle())
		{
			return false;
		}
		return Function.Call<int>(Hash.GET_ROOM_KEY_FROM_ENTITY, me.Handle) == OfficeRoom || me.Position.DistanceTo(NightclubCatalog.DeskMarker) < 4f;
	}

	internal void Start(Ped me, PlayerState state, Action save)
	{
		state.Data["club.officeIntro"] = "1";
		try
		{
			save();
		}
		catch
		{
		}
		me.Task.ClearAll();
		Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, false, 256);
		shot = -1;
		Next();
		GssiLog.Write("club: office intro");
	}

	private void Next()
	{
		Destroy();
		this.shot++;
		if (this.shot >= Shots.Length)
		{
			Finish();
			return;
		}
		Shot shot = Shots[this.shot];
		camA = Function.Call<int>(Hash.CREATE_CAM_WITH_PARAMS, "DEFAULT_SCRIPTED_CAMERA", shot.P0.X, shot.P0.Y, shot.P0.Z, shot.R0.X, shot.R0.Y, shot.R0.Z, shot.F0, false, 2);
		camB = Function.Call<int>(Hash.CREATE_CAM_WITH_PARAMS, "DEFAULT_SCRIPTED_CAMERA", shot.P1.X, shot.P1.Y, shot.P1.Z, shot.R1.X, shot.R1.Y, shot.R1.Z, shot.F1, false, 2);
		Function.Call(Hash.SHAKE_CAM, camA, "HAND_SHAKE", 0.15f);
		Function.Call(Hash.SHAKE_CAM, camB, "HAND_SHAKE", 0.15f);
		Function.Call(Hash.SET_CAM_ACTIVE, camA, true);
		Function.Call(Hash.RENDER_SCRIPT_CAMS, true, this.shot == 0, 1000, true, false, 0);
		Function.Call(Hash.SET_CAM_ACTIVE_WITH_INTERP, camB, camA, shot.Ms, 1, 1);
		shotEnd = Game.GameTime + shot.Ms;
	}

	internal void Tick()
	{
		if (Active)
		{
			Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
			Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, Shots[shot].Text);
			Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, false, -1);
			if (Game.IsControlJustPressed(Control.FrontendCancel))
			{
				Finish();
			}
			else if (Game.GameTime >= shotEnd)
			{
				Next();
			}
		}
	}

	private void Destroy()
	{
		if (camA != 0)
		{
			Function.Call(Hash.DESTROY_CAM, camA, false);
		}
		if (camB != 0)
		{
			Function.Call(Hash.DESTROY_CAM, camB, false);
		}
		camA = (camB = 0);
	}

	internal void Finish()
	{
		if (shot >= 0)
		{
			shot = -1;
			Function.Call(Hash.RENDER_SCRIPT_CAMS, false, true, 800, true, false, 0);
			Destroy();
			Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, true, 0);
			Function.Call(Hash.CLEAR_HELP, true);
		}
	}
}
