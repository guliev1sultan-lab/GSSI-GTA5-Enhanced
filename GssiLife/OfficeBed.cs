using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class OfficeBed
{
	private sealed class Side
	{
		public bool Ok;

		public Vector3 A;

		public Vector3 B;

		public Vector3 Origin;

		public Vector3 Rot;

		public string Dict;

		public string GetIn;

		public string Loop;

		public string GetOut;
	}

	private const float AreaWidth = 2f;

	private readonly Side[] sides = new Side[2]
	{
		new Side
		{
			Dict = "anim@mp_bedmid@left_var_01",
			GetIn = "f_getin_l_bighouse",
			Loop = "f_sleep_l_loop_bighouse",
			GetOut = "f_getout_l_bighouse"
		},
		new Side
		{
			Dict = "anim@mp_bedmid@right_var_01",
			GetIn = "f_getin_r_bighouse",
			Loop = "f_sleep_r_loop_bighouse",
			GetOut = "f_getout_r_bighouse"
		}
	};

	private int loc = -1;

	private int state;

	private Side cur;

	private int scene = -1;

	private int timer;

	private bool slept;

	private bool controlOff;

	private int hat = -1;

	private int hatTex;

	private int glasses = -1;

	private int glassesTex;

	internal bool Busy => state != 0;

	internal bool Ready => loc >= 0 && (sides[0].Ok || sides[1].Ok);

	private static string Text(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private static bool InArea(Ped me, Vector3 a, Vector3 b, float w)
	{
		return Function.Call<bool>(Hash.IS_ENTITY_IN_ANGLED_AREA, me, a.X, a.Y, a.Z, b.X, b.Y, b.Z, w, false, true, 0);
	}

	private void Resolve(int l, Vector3 oldBed)
	{
		loc = l;
		Resolve(sides[0], 51, 50, 47);
		Resolve(sides[1], 615, 616, 612);
		GssiLog.Write("bed: left " + sides[0].Ok + " " + sides[0].Origin + " right " + sides[1].Ok + " " + sides[1].Origin + "; old BedAt " + oldBed + " dist " + (sides[0].Ok ? sides[0].Origin.DistanceTo(oldBed).ToString("0.00") : "-"));
	}

	private void Resolve(Side s, int roleA, int roleB, int roleOrigin)
	{
		s.Ok = OfficeWorld.OnlinePose(loc, roleA, out s.A, out var heading) && OfficeWorld.OnlinePose(loc, roleB, out s.B, out heading) && OfficeWorld.OnlinePose(loc, roleOrigin, out s.Origin, out heading);
		s.Rot = s.Ok ? OfficeWorld.OnlineRotation(loc, roleOrigin) : Vector3.Zero;
	}

	internal void Leave()
	{
		if (state != 0)
		{
			Stop("leave");
		}
		loc = -1;
	}

	internal bool Tick(Ped me, BusinessState office, Vector3 oldBed, bool menuOpen)
	{
		if (loc != office.Location)
		{
			Resolve(office.Location, oldBed);
		}
		if (state != 0)
		{
			Run(me);
			return true;
		}
		if (menuOpen || me.IsDead || me.IsInVehicle() || me.IsRunning || me.IsSprinting || Game.Player.WantedLevel != 0)
		{
			return false;
		}
		Side[] array = sides;
		foreach (Side side in array)
		{
			if (side.Ok && InArea(me, side.A, side.B, AreaWidth))
			{
				GssiHint.Frame(Text("SA_BED_IN", "~INPUT_CONTEXT~ Лечь в кровать"));
				if (Game.IsControlJustPressed(Control.Context))
				{
					Start(me, side);
				}
				return true;
			}
		}
		return false;
	}

	private void Start(Ped me, Side s)
	{
		Function.Call(Hash.REQUEST_ANIM_DICT, s.Dict);
		int num = Game.GameTime + 3000;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, s.Dict) && Game.GameTime < num)
		{
			Script.Yield();
		}
		if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, s.Dict))
		{
			GssiLog.Write("bed: anim dict not loaded " + s.Dict);
			return;
		}
		cur = s;
		slept = false;

		Function.Call(Hash.CLEAR_AREA_OF_PROJECTILES, s.Origin.X, s.Origin.Y, s.Origin.Z, 3f, 0);
		Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, false, 256);
		controlOff = true;
		Function.Call(Hash.SET_CURRENT_PED_WEAPON, me, (uint)WeaponHash.Unarmed, true);
		Function.Call((Hash)0x3D42B92563939375UL, "SAFEHOUSE ACTIVITY");
		hat = Function.Call<int>(Hash.GET_PED_PROP_INDEX, me, 0);
		hatTex = Function.Call<int>(Hash.GET_PED_PROP_TEXTURE_INDEX, me, 0);
		glasses = Function.Call<int>(Hash.GET_PED_PROP_INDEX, me, 1);
		glassesTex = Function.Call<int>(Hash.GET_PED_PROP_TEXTURE_INDEX, me, 1);
		Function.Call(Hash.CLEAR_PED_PROP, me, 0);
		Function.Call(Hash.CLEAR_PED_PROP, me, 1);
		Vector3 vector = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_POSITION, s.Dict, s.GetIn, s.Origin.X, s.Origin.Y, s.Origin.Z, s.Rot.X, s.Rot.Y, s.Rot.Z, 0f, 2);
		Vector3 vector2 = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_ROTATION, s.Dict, s.GetIn, s.Origin.X, s.Origin.Y, s.Origin.Z, s.Rot.X, s.Rot.Y, s.Rot.Z, 0f, 2);
		Function.Call(Hash.TASK_GO_STRAIGHT_TO_COORD, me, vector.X, vector.Y, vector.Z, 1f, 5000, vector2.Z, 0.05f);
		timer = Game.GameTime + 5500;
		state = 2;
		GssiLog.Write("bed: get in (" + s.Dict + ") walk to " + vector);
	}

	private int Scene(Ped me, string clip, float blendIn)
	{
		int num = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, cur.Origin.X, cur.Origin.Y, cur.Origin.Z, cur.Rot.X, cur.Rot.Y, cur.Rot.Z, 2);
		Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, me, num, cur.Dict, clip, blendIn, -2f, 261, 0, 1000f, 0);
		return num;
	}

	private void Run(Ped me)
	{
		Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
		Function.Call(Hash.THEFEED_HIDE_THIS_FRAME);
		Game.DisableControlThisFrame(Control.Attack);
		if (me.IsDead)
		{
			Stop("dead");
			return;
		}
		bool flag = scene >= 0 && Function.Call<bool>(Hash.IS_SYNCHRONIZED_SCENE_RUNNING, scene);
		float num = (flag ? Function.Call<float>(Hash.GET_SYNCHRONIZED_SCENE_PHASE, scene) : 1f);
		switch (state)
		{
		case 2:
			if (Function.Call<int>(Hash.GET_SCRIPT_TASK_STATUS, me, 2106541073) == 7 || Game.GameTime > timer)
			{
				scene = Scene(me, cur.GetIn, 4f);
				state = 4;
			}
			break;
		case 4:

			if (num > 0.9f)
			{
				scene = Scene(me, cur.Loop, 8f);
				Function.Call(Hash.SET_SYNCHRONIZED_SCENE_LOOPED, scene, true);
				timer = Game.GameTime;
				state = 6;
				GssiLog.Write("bed: lying");
			}
			break;
		case 6:
			GssiHint.Frame(Text("SA_BED_OUT", "~INPUT_SCRIPT_RUP~ Встать с кровати"));
			if (!slept && Game.GameTime - timer > 4000)
			{
				Sleep(me);
			}
			if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, 222))
			{

				scene = Scene(me, cur.GetOut, 2f);
				state = 9;
				GssiLog.Write("bed: get out");
			}
			break;
		case 9:

			if (!flag || num >= 0.99f || Function.Call<bool>(Hash.HAS_ANIM_EVENT_FIRED, me, Game.GenerateHash("BREAK_OUT")))
			{
				Stop("done");
			}
			break;
		}
	}

	private void Sleep(Ped me)
	{
		slept = true;
		GTA.UI.Screen.FadeOut(800);
		Script.Wait(900);
		GTA.World.CurrentTimeOfDay = GTA.World.CurrentTimeOfDay.Add(TimeSpan.FromHours(6.0));
		me.Health = me.MaxHealth;
		Script.Wait(500);
		GTA.UI.Screen.FadeIn(800);
		GTA.UI.Notification.PostTicker("Вы отдохнули.", isImportant: true);
		GssiLog.Write("bed: slept +6h, health full");
	}

	private void Stop(string why)
	{
		Ped character = Game.Player.Character;
		if (character != null && character.Exists())
		{
			Function.Call(Hash.CLEAR_PED_TASKS, character.Handle);
			if (hat >= 0)
			{
				Function.Call(Hash.SET_PED_PROP_INDEX, character, 0, hat, Math.Max(0, hatTex), true);
			}
			if (glasses >= 0)
			{
				Function.Call(Hash.SET_PED_PROP_INDEX, character, 1, glasses, Math.Max(0, glassesTex), true);
			}
		}
		hat = (glasses = -1);
		if (controlOff)
		{
			Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, true, 0);
			controlOff = false;
		}
		Function.Call((Hash)0x643ED62D5EA3BEBDUL);
		scene = -1;
		state = 0;
		GssiLog.Write("bed: end (" + why + ")");
	}
}
