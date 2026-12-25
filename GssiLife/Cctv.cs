using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class Cctv
{
	internal struct Point
	{
		public Vector3 Pos;

		public Vector3 Rot;

		public string Label;

		public string Details;

		public Point(Vector3 pos, Vector3 rot, string label, string details)
		{
			Pos = pos;
			Rot = rot;
			Label = label;
			Details = details;
		}
	}

	private const float Fov = 50f;

	private const float PanRange = 35f;

	private Point[] points;

	private int index;

	private int cam;

	private int bgSound = -1;

	private float panH;

	private float panP;

	private Scaleform movie;

	internal bool Active { get; private set; }

	internal bool Prompt(Ped me, Vector3 a, Vector3 b, float width)
	{
		if (Active || me == null || me.IsInVehicle())
		{
			return false;
		}
		if (!Function.Call<bool>(Hash.IS_ENTITY_IN_ANGLED_AREA, me.Handle, a.X, a.Y, a.Z, b.X, b.Y, b.Z, width, false, true, 0))
		{
			return false;
		}
		Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, "MPCCTV_START");
		Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, false, -1);
		return Game.IsControlJustPressed(Control.Context);
	}

	internal void Start(Point[] cams)
	{
		if (!Active && cams != null && cams.Length != 0)
		{
			points = cams;
			index = 0;
			movie = new Scaleform("SECURITY_CAM");
			int num = Game.GameTime + 2000;
			while (!movie.IsLoaded && Game.GameTime < num)
			{
				Script.Yield();
			}
			Function.Call(Hash.SET_TIMECYCLE_MODIFIER, "CAMERA_secuirity");
			Function.Call(Hash.START_AUDIO_SCENE, "MP_CCTV_SCENE");
			bgSound = Function.Call<int>(Hash.GET_SOUND_ID);
			Function.Call(Hash.PLAY_SOUND_FRONTEND, bgSound, "Background", "MP_CCTV_SOUNDSET", true);
			Game.Player.Character.IsPositionFrozen = true;
			Active = true;
			Show();
			GssiLog.Write("cctv: started");
		}
	}

	private void Show()
	{
		Point point = points[index];
		panH = 0f;
		panP = 0f;
		if (cam != 0)
		{
			Function.Call(Hash.DESTROY_CAM, cam, false);
		}
		cam = Function.Call<int>(Hash.CREATE_CAM, "DEFAULT_SCRIPTED_CAMERA", false);
		Function.Call(Hash.SET_CAM_COORD, cam, point.Pos.X, point.Pos.Y, point.Pos.Z);
		Function.Call(Hash.SET_CAM_ROT, cam, point.Rot.X, point.Rot.Y, point.Rot.Z, 2);
		Function.Call(Hash.SET_CAM_FOV, cam, 50f);
		Function.Call(Hash.SET_CAM_ACTIVE, cam, true);
		Function.Call(Hash.RENDER_SCRIPT_CAMS, true, false, 0, true, false, 0);
		Function.Call(Hash.SET_FOCUS_POS_AND_VEL, point.Pos.X, point.Pos.Y, point.Pos.Z, 0f, 0f, 0f);
		if (movie != null && movie.IsLoaded)
		{
			Label("SET_LOCATION", point.Label);
			Label("SET_DETAILS", point.Details);
			movie.CallFunction("SET_TIME");
		}
	}

	private void Label(string method, string label)
	{
		Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie.Handle, method);
		Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, label);
		Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
		Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
	}

	internal void Tick()
	{
		if (!Active)
		{
			return;
		}
		Game.DisableAllControlsThisFrame();
		Control[] array = new Control[9]
		{
			Control.FrontendCancel,
			Control.FrontendLb,
			Control.FrontendRb,
			Control.FrontendLeft,
			Control.FrontendRight,
			Control.LookLeftRight,
			Control.LookUpDown,
			Control.CursorX,
			Control.CursorY
		};
		foreach (Control control in array)
		{
			Function.Call(Hash.ENABLE_CONTROL_ACTION, 2, (int)control, true);
		}
		Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
		if (movie != null && movie.IsLoaded)
		{
			movie.Render2D();
		}
		Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, "STRING");
		Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, "~INPUT_FRONTEND_LB~ " + Game.GetLocalizedString("CAM_CYCLE_L") + "  ~INPUT_FRONTEND_RB~ " + Game.GetLocalizedString("CAM_CYCLE_R") + "  ~INPUT_FRONTEND_CANCEL~ " + Game.GetLocalizedString("HUD_INPUT3"));
		Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, false, -1);
		if (Game.IsControlJustPressed(Control.FrontendCancel))
		{
			Stop();
			return;
		}
		int num = ((Game.IsControlJustPressed(Control.FrontendRb) || Game.IsControlJustPressed(Control.FrontendRight)) ? 1 : ((Game.IsControlJustPressed(Control.FrontendLb) || Game.IsControlJustPressed(Control.FrontendLeft)) ? (-1) : 0));
		if (num != 0)
		{
			index = (index + num + points.Length) % points.Length;
			Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "Change_Cam", "MP_CCTV_SOUNDSET", true);
			Show();
			return;
		}
		float num2 = Function.Call<float>(Hash.GET_CONTROL_NORMAL, 2, 1);
		float num3 = Function.Call<float>(Hash.GET_CONTROL_NORMAL, 2, 2);
		if (Math.Abs(num2) > 0.1f || Math.Abs(num3) > 0.1f)
		{
			panH = Math.Max(-35f, Math.Min(35f, panH - num2 * 1.2f));
			panP = Math.Max(-35f, Math.Min(35f, panP - num3 * 0.8f));
			Point point = points[index];
			Function.Call(Hash.SET_CAM_ROT, cam, point.Rot.X + panP, point.Rot.Y, point.Rot.Z + panH, 2);
		}
	}

	internal void Stop()
	{
		if (Active)
		{
			Active = false;
			if (cam != 0)
			{
				Function.Call(Hash.SET_CAM_ACTIVE, cam, false);
				Function.Call(Hash.DESTROY_CAM, cam, false);
				cam = 0;
			}
			Function.Call(Hash.RENDER_SCRIPT_CAMS, false, false, 0, true, false, 0);
			Function.Call(Hash.CLEAR_FOCUS);
			Function.Call(Hash.CLEAR_TIMECYCLE_MODIFIER);
			Function.Call(Hash.STOP_AUDIO_SCENE, "MP_CCTV_SCENE");
			if (bgSound >= 0)
			{
				Function.Call(Hash.STOP_SOUND, bgSound);
				Function.Call(Hash.RELEASE_SOUND_ID, bgSound);
				bgSound = -1;
			}
			if (movie != null)
			{
				movie.Dispose();
				movie = null;
			}
			Game.Player.Character.IsPositionFrozen = false;
			GssiLog.Write("cctv: stopped");
		}
	}
}
