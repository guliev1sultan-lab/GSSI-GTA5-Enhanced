using System;
using GTA;
using GTA.Native;
using GSSI.Gangs;
using GSSI.Ui;

namespace GSSI;

public static class StreamCamera
{
	private static bool on;

	private static bool rec;

	private static int savedFoot = -1;

	private static int savedCar = -1;

	private static float nextLook;

	private static readonly string Tag = "BWC-3  X" + new Random().Next(16777216, 268435455).ToString("X7");

	private static readonly int SniperGroup = -1212426201;

	public static bool Active => on;

	public static void Tick(Settings s)
	{
		bool live = LiveStream.Live;
		if (live != on)
		{
			if (live)
			{
				Start();
			}
			else
			{
				Stop();
			}
		}
		rec = on;
		if (!on)
		{
			return;
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return;
		}
		Function.Call(Hash.SET_FOLLOW_PED_CAM_VIEW_MODE, 4);
		Function.Call(Hash.SET_FOLLOW_VEHICLE_CAM_VIEW_MODE, 4);
		Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 0, true);
		Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 80, true);
		int num = Function.Call<int>(Hash.GET_SELECTED_PED_WEAPON, character.Handle);
		if (Function.Call<int>(Hash.GET_WEAPONTYPE_GROUP, num) != SniperGroup)
		{
			Function.Call(Hash.HIDE_HUD_COMPONENT_THIS_FRAME, 14);
		}
		if (!Function.Call<bool>(Hash.IS_GAMEPLAY_CAM_SHAKING))
		{
			Function.Call(Hash.SHAKE_GAMEPLAY_CAM, "HAND_SHAKE", 0.5f);
		}
		float num2;
		if (character.IsInVehicle())
		{
			num2 = 0.35f + Math.Min(1f, character.CurrentVehicle.Speed / 40f) * 0.6f;
		}
		else if (Function.Call<bool>(Hash.IS_PLAYER_FREE_AIMING, Game.Player.Handle))
		{
			num2 = 0.25f;
		}
		else
		{
			float speed = character.Speed;
			num2 = 0.45f + Math.Min(speed, 3f) / 3f * 0.9f;
			if (character.IsSprinting)
			{
				num2 += 1.4f;
			}
			else if (character.IsRunning)
			{
				num2 += 0.6f;
			}
		}
		Function.Call(Hash.SET_GAMEPLAY_CAM_SHAKE_AMPLITUDE, num2);
		if (GSSI.Ui.Ui.Time >= nextLook)
		{
			nextLook = GSSI.Ui.Ui.Time + 2f;
			if (Function.Call<int>(Hash.GET_TIMECYCLE_MODIFIER_INDEX) == -1)
			{
				ApplyLook();
			}
		}
	}

	private static void Start()
	{
		on = true;
		savedFoot = Function.Call<int>(Hash.GET_FOLLOW_PED_CAM_VIEW_MODE);
		savedCar = Function.Call<int>(Hash.GET_FOLLOW_VEHICLE_CAM_VIEW_MODE);
		ApplyLook();
		Function.Call(Hash.SHAKE_GAMEPLAY_CAM, "HAND_SHAKE", 0.5f);
	}

	private static void ApplyLook()
	{
		Function.Call(Hash.SET_TIMECYCLE_MODIFIER, "CAMERA_secuirity");
		Function.Call(Hash.SET_TIMECYCLE_MODIFIER_STRENGTH, 0.3f);
	}

	public static void Stop()
	{
		if (on)
		{
			on = false;
			Function.Call(Hash.STOP_GAMEPLAY_CAM_SHAKING, true);
			Function.Call(Hash.CLEAR_TIMECYCLE_MODIFIER);
			rec = false;
			Function.Call(Hash.CLEAR_EXTRA_TCMODIFIER);
			if (savedFoot >= 0)
			{
				Function.Call(Hash.SET_FOLLOW_PED_CAM_VIEW_MODE, savedFoot);
			}
			if (savedCar >= 0)
			{
				Function.Call(Hash.SET_FOLLOW_VEHICLE_CAM_VIEW_MODE, savedCar);
			}
		}
	}

	public static void Draw()
	{
		if (!on)
		{
			return;
		}
		float vW = Gfx.VW;
		float num = 1080f;
		for (int i = 0; i < 10; i++)
		{
			Col c = new Col(0, 0, 0, 34 - i * 3);
			float num2 = 14f + (float)i * 14f;
			Gfx.Rect(0f, 0f, vW, num2, c);
			Gfx.Rect(0f, num - num2, vW, num2, c);
			Gfx.Rect(0f, 0f, num2 * 1.4f, num, c);
			Gfx.Rect(vW - num2 * 1.4f, 0f, num2 * 1.4f, num, c);
		}
		if (rec)
		{
			Col c2 = new Col(235, 235, 230, 235);
			Col c3 = new Col(0, 0, 0, 130);
			Gfx.Rect(46f, 40f, Math.Max(120f, Gfx.TextWidth(Tag, 0.32f) + 20f), 78f, c3);
			if (DateTime.Now.Millisecond < 600)
			{
				Gfx.Rect(56f, 52f, 18f, 18f, new Col(230, 30, 30, 240));
			}
			Gfx.Text("REC", 84f, 46f, 0.42f, c2, Align.Left, 0, shadow: true);
			Gfx.Text(Tag, 56f, 84f, 0.32f, c2, Align.Left, 0, shadow: true);
			int num3 = Function.Call<int>(Hash.GET_CLOCK_YEAR);
			int num4 = Function.Call<int>(Hash.GET_CLOCK_MONTH) + 1;
			int num5 = Function.Call<int>(Hash.GET_CLOCK_DAY_OF_MONTH);
			int num6 = Function.Call<int>(Hash.GET_CLOCK_HOURS);
			int num7 = Function.Call<int>(Hash.GET_CLOCK_MINUTES);
			string s = $"{num3:0000}-{num4:00}-{num5:00}  T{num6:00}:{num7:00}:{DateTime.Now.Second:00}Z";
			float num8 = Gfx.TextWidth(s, 0.38f);
			float num9 = (vW - num8 - 70f) / 2f;
			Gfx.Rect(num9 - 12f, 40f, num8 + 94f, 40f, c3);
			Gfx.Text(s, num9, 46f, 0.38f, c2, Align.Left, 0, shadow: true);
			float num10 = num9 + num8 + 20f;
			Gfx.Frame(num10, 50f, 40f, 20f, 2f, c2);
			Gfx.Rect(num10 + 40f, 55f, 4f, 10f, c2);
			Gfx.Rect(num10 + 4f, 54f, 26f, 12f, c2);
		}
	}
}
