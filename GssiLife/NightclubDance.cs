using System;
using System.Runtime.InteropServices;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class NightclubDance
{
	private const int VarClipSet = -2093173432;

	private static readonly Vector3[] Box = new Vector3[8]
	{
		new Vector3(-1603.1967f, -3006.8948f, -79.006065f),
		new Vector3(-1595.9453f, -3011.81f, -79.00597f),
		new Vector3(-1599.7108f, -3017.5332f, -79.006004f),
		new Vector3(-1591.7659f, -3016.1816f, -79.25599f),
		new Vector3(-1604.8766f, -3017.3801f, -78.40488f),
		new Vector3(-1606.546f, -3012.5754f, -77.80126f),
		new Vector3(-1604.8413f, -3012.9277f, -77.80126f),
		new Vector3(-1602.961f, -3012.7605f, -77.80126f)
	};

	private static readonly Vector3[] Size = new Vector3[8]
	{
		new Vector3(3f, 2.5f, 1f),
		new Vector3(5.75f, 3.75f, 1f),
		new Vector3(3.25f, 2.15f, 1f),
		new Vector3(1.5f, 1f, 0.75f),
		new Vector3(0.7f, 0.7f, 1f),
		new Vector3(1f, 3.2f, 1f),
		new Vector3(1f, 2.4f, 1f),
		new Vector3(1f, 3.2f, 1f)
	};

	private static readonly string[] Style = new string[10] { "FEMALE@VAR_A", "FEMALE@VAR_B", "MALE@VAR_B", "MALE@VAR_A", "JUMPER", "TECHNO_MONKEY", "SHUFFLE", "TECHNO_KARATE", "BEACH_BOXING", "SAND_TRIP" };

	private static readonly string[] StyleName = new string[10] { "Getting Down", "Break It Up", "Give It Some", "Zoned In", "Slide", "Loose", "Shuffle", "Into It", "Sway", "Tight" };

	private bool dancing;

	private bool inNetwork;

	private int style = 3;

	private int startedAt;

	private float intensity;

	internal bool Active => dancing;

	private static string ClipSet(int s)
	{
		return "NIGHTCLUB@DANCE_MINIGAME@DANCE_SOLO@" + Style[s];
	}

	private static string Dict(int s)
	{
		return "ANIM@AMB@NIGHTCLUB@MINI@DANCE@DANCE_SOLO@" + Style[s] + "@";
	}

	private static bool OnFloor(Ped me)
	{
		for (int i = 0; i < Box.Length; i++)
		{
			if (Function.Call<bool>(Hash.IS_ENTITY_AT_COORD, me.Handle, Box[i].X, Box[i].Y, Box[i].Z, Size[i].X, Size[i].Y, Size[i].Z, false, true, 0))
			{
				return true;
			}
		}
		return false;
	}

	internal bool Tick(Ped me)
	{
		if (!dancing)
		{
			if (me.IsInVehicle() || !OnFloor(me))
			{
				return false;
			}
			Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, "DANCE_0");
			Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, true, -1);
			if (Game.IsControlJustPressed(Control.Context))
			{
				Start(me);
			}
			return true;
		}
		if (me.IsDead || me.IsInVehicle())
		{
			Stop(me);
			return false;
		}
		Game.DisableControlThisFrame(Control.Jump);
		Game.DisableControlThisFrame(Control.Sprint);
		Game.DisableControlThisFrame(Control.Attack);
		Game.DisableControlThisFrame(Control.MoveLeftRight);
		Game.DisableControlThisFrame(Control.MoveUpDown);
		Game.DisableControlThisFrame(Control.Phone);
		Game.DisableControlThisFrame(Control.SelectWeapon);
		if (Game.IsControlJustPressed(Control.Context) && Game.GameTime > startedAt + 500)
		{
			Stop(me);
			return true;
		}
		if (Game.IsControlJustPressed(Control.PhoneUp))
		{
			style = (style + 1) % Style.Length;
			SetStyle(me);
		}
		if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 22) || Game.IsControlJustPressed(Control.ScriptRDown))
		{
			intensity = Math.Min(1f, intensity + 0.12f);
		}
		else if (!Game.IsControlPressed(Control.ScriptLT))
		{
			intensity = Math.Max(0f, intensity - 0.002f);
		}
		if (Game.IsControlJustPressed(Control.ScriptRLeft))
		{
			intensity = 1f;
		}
		if (Game.IsControlJustPressed(Control.ScriptRUp))
		{
			intensity = 0f;
		}
		if (Game.IsControlPressed(Control.ScriptLB))
		{
			me.Heading += 2f;
		}
		if (Game.IsControlPressed(Control.ScriptRB))
		{
			me.Heading -= 2f;
		}
		float disabledControlValueNormalized = Game.GetDisabledControlValueNormalized(Control.MoveLeftRight);
		float num = 0f - Game.GetDisabledControlValueNormalized(Control.MoveUpDown);
		if (!Function.Call<bool>(Hash.IS_TASK_MOVE_NETWORK_ACTIVE, me.Handle))
		{
			if (Game.GameTime > startedAt + 3000)
			{
				Stop(me);
			}
			return true;
		}
		if (inNetwork && Function.Call<bool>(Hash.GET_TASK_MOVE_NETWORK_EVENT, me.Handle, "IntroFinished"))
		{
			inNetwork = false;
		}
		if (!inNetwork && Function.Call<bool>(Hash.IS_TASK_MOVE_NETWORK_READY_FOR_TRANSITION, me.Handle))
		{
			Function.Call(Hash.REQUEST_TASK_MOVE_NETWORK_STATE_TRANSITION, me.Handle, "DANCE");
		}
		Function.Call(Hash.SET_TASK_MOVE_NETWORK_SIGNAL_FLOAT, me.Handle, "INTENSITY", intensity);
		Function.Call(Hash.SET_TASK_MOVE_NETWORK_SIGNAL_LOCAL_FLOAT, me.Handle, "SPEED", 1f);
		Function.Call(Hash.SET_TASK_MOVE_NETWORK_SIGNAL_FLOAT, me.Handle, "DIRECTION", disabledControlValueNormalized);
		Function.Call(Hash.SET_TASK_MOVE_NETWORK_SIGNAL_FLOAT, me.Handle, "DIRECTION_UP_DOWN", num);
		Function.Call(Hash.SET_TASK_MOVE_NETWORK_SIGNAL_BOOL, me.Handle, "UpperBodyOnOff", false);
		Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, (Game.LastInputMethod == InputMethod.MouseAndKeyboard) ? "DANCE_S_K" : "DANCE_S");
		Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_TEXT_LABEL, "PIMNCLDANSTY" + style);
		Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, "-");
		Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, false, -1);
		return true;
	}

	private static bool Load(int s)
	{
		Function.Call(Hash.REQUEST_CLIP_SET, ClipSet(s));
		Function.Call(Hash.REQUEST_ANIM_DICT, Dict(s));
		int num = Game.GameTime + 3000;
		while (Game.GameTime < num && (!Function.Call<bool>(Hash.HAS_CLIP_SET_LOADED, ClipSet(s)) || !Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, Dict(s))))
		{
			Script.Yield();
		}
		return Function.Call<bool>(Hash.HAS_CLIP_SET_LOADED, ClipSet(s));
	}

	private void Start(Ped me)
	{
		if (!Load(style))
		{
			GssiLog.Write("club dance: clip set did not load " + ClipSet(style));
			return;
		}
		IntPtr intPtr = Marshal.AllocHGlobal(256);
		try
		{
			for (int i = 0; i < 32; i++)
			{
				Marshal.WriteInt64(intPtr, i * 8, 0L);
			}
			Marshal.WriteInt32(intPtr, 0, Game.GenerateHash(ClipSet(style)));
			Marshal.WriteInt32(intPtr, 8, -2093173432);
			Marshal.WriteInt32(intPtr, 48, BitConverter.ToInt32(BitConverter.GetBytes(-1f), 0));
			Marshal.WriteInt32(intPtr, 72, BitConverter.ToInt32(BitConverter.GetBytes(-1f), 0));
			Function.Call(Hash.TASK_MOVE_NETWORK_BY_NAME_WITH_INIT_PARAMS, me.Handle, "Dance_Mini_Game", intPtr, 0.5f, false, 0, 12);
		}
		finally
		{
			Marshal.FreeHGlobal(intPtr);
		}
		dancing = true;
		inNetwork = true;
		intensity = 0.3f;
		startedAt = Game.GameTime;
		Function.Call(Hash.SHAKE_GAMEPLAY_CAM, "CLUB_DANCE_SHAKE", 0.3f);
		GssiLog.Write("club dance: start " + StyleName[style]);
	}

	private void SetStyle(Ped me)
	{
		if (Load(style))
		{
			Function.Call(Hash.SET_TASK_MOVE_NETWORK_ANIM_SET, me.Handle, Game.GenerateHash(ClipSet(style)), -2093173432);
		}
	}

	internal void Stop(Ped me)
	{
		if (dancing)
		{
			dancing = false;
			if (me != null && me.Exists())
			{
				me.Task.ClearAll();
			}
			Function.Call(Hash.STOP_GAMEPLAY_CAM_SHAKING, false);
		}
	}
}
