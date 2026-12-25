using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class OfficeShower
{
	private const string Dict = "mp_safehouseshower@male@";

	private const string ClipUndress = "male_shower_undress_&_turn_on_water";

	private const string ClipUndressDoor = "male_shower_undress_&_turn_on_water_door";

	private const string ClipEnterIdle = "male_shower_enter_into_idle";

	private static readonly string[] ClipIdle = new string[4] { "male_shower_idle_a", "male_shower_idle_b", "male_shower_idle_c", "male_shower_idle_d" };

	private const string ClipExit = "Male_Shower_Exit_To_Idle";

	private const string ClipExitDoor = "Male_Shower_Exit_To_Idle_Door";

	private const float PhaseWaterOff = 0.25f;

	private const float PhaseDressed = 0.55f;

	private const int DailyMs = 120000;

	private static readonly string[] DoorModels = new string[3] { "ex_p_mp_h_showerdoor_s", "apa_p_mp_h_showerdoor_s", "p_mp_showerdoor_s" };

	private static readonly Vector3 TriggerL = new Vector3(0.7584f, 0.4343f, 0.0949f);

	private static readonly Vector3 WaterL = new Vector3(0.6904f, -0.4117f, 2.1859f);

	private const float WaterRelZ = 270f;

	private static readonly Vector3 SteamL = new Vector3(0.6704f, -0.3317f, -0.1541f);

	private static readonly Vector3 CamEnterL = new Vector3(0.9024f, 0.5693f, 1.8409f);

	private static readonly Vector3 CamEnterR = new Vector3(8.8696f, 0.0135f, 162.8438f);

	private static readonly Vector3 CamIdleL = new Vector3(0.7024f, 0.8733f, 1.4279f);

	private static readonly Vector3 CamIdleR = new Vector3(-3.7572f, -0.0405f, 175.8827f);

	private static readonly Vector3 CamExitL = new Vector3(0.6564f, 0.9643f, 2.3289f);

	private static readonly Vector3 CamExitR = new Vector3(-23.7941f, 0.0314f, 178.9784f);

	private static readonly Vector3 ExitL = new Vector3(-1.1996f, 0.7383f, -0.2001f);

	private const float ExitRelHeading = 91.446f;

	private static readonly Vector3 DoorFallbackL = new Vector3(-0.1116f, 1.2043f, -0.1951f);

	private int loc = -1;

	private int nextSearch;

	private Prop door;

	private bool ready;

	private Vector3 origin;

	private float heading;

	private int state;

	private int scene = -1;

	private int cam = -1;

	private int timer;

	private int startedAt;

	private int idleIndex;

	private bool firstIdle;

	private bool waterOn;

	private bool undressed;

	private bool dressed;

	private bool doorSound;

	private bool waterStopped;

	private int soundId = -1;

	private int fxWater;

	private int fxSteam;

	private bool controlOff;

	private int usedMs;

	private int usedDay = -1;

	private readonly int[] propIdx = new int[8];

	private readonly int[] propTex = new int[8];

	internal bool Busy => state != 0;

	private static string Text(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private Vector3 At(Vector3 l)
	{
		double num = (double)heading * Math.PI / 180.0;
		float c = (float)Math.Cos(num);
		float s = (float)Math.Sin(num);
		return origin + new Vector3(l.X * c - l.Y * s, l.X * s + l.Y * c, l.Z);
	}

	private Vector3 Rot(Vector3 r)
	{
		return new Vector3(r.X, r.Y, r.Z + heading);
	}

	private void Resolve(Ped me)
	{
		nextSearch = Game.GameTime + 5000;
		Vector3 p = me.Position;
		door = null;
		foreach (string text in DoorModels)
		{
			int num = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, p.X, p.Y, p.Z, 40f, Game.GenerateHash(text), false, false, false);
			if (num != 0)
			{
				door = Entity.FromHandle(num) as Prop;
				if (door == null) continue;
				GssiLog.Write("shower: door " + text + " at " + door.Position + " h " + door.Heading.ToString("0.0"));
				break;
			}
		}
		if (door == null || !door.Exists())
		{
			ready = false;
			GssiLog.Write("shower: door not found near " + p);
			return;
		}
		Function.Call(Hash.REQUEST_ANIM_DICT, Dict);
		int num2 = Game.GameTime + 3000;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, Dict) && Game.GameTime < num2)
		{
			Script.Yield();
		}
		Vector3 d = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_POSITION, Dict, ClipUndressDoor, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 2);
		Vector3 r = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_ROTATION, Dict, ClipUndressDoor, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 2);
		bool anim = d != Vector3.Zero && d.Length() < 3f;
		if (!anim)
		{
			d = DoorFallbackL;
			r = Vector3.Zero;
		}
		heading = door.Heading - r.Z;
		origin = Vector3.Zero;
		origin = door.Position - At(d);
		ready = true;
		GssiLog.Write("shower: scene origin " + origin + " h " + heading.ToString("0.0") + (anim ? " (from door clip)" : " (fallback offset)") + " trigger " + At(TriggerL));
	}

	internal void Leave()
	{
		if (state != 0)
		{
			Abort("leave");
		}
		loc = -1;
		ready = false;
		door = null;
	}

	internal bool Tick(Ped me, BusinessState office, bool menuOpen)
	{
		if (!office.PersonalQuarters)
		{
			if (state != 0)
			{
				Abort("no quarters");
			}
			return false;
		}
		if (loc != office.Location)
		{
			loc = office.Location;
			ready = false;
			nextSearch = 0;
		}
		if (!ready && Game.GameTime >= nextSearch)
		{
			Resolve(me);
		}
		if (!ready)
		{
			return false;
		}
		if (state != 0)
		{
			Run(me);
			return true;
		}
		if (menuOpen || me.IsDead || me.IsInVehicle() || me.IsRunning || Game.Player.WantedLevel != 0)
		{
			return false;
		}

		Vector3 vector = At(TriggerL);
		Vector3 position = me.Position;
		if (new Vector2(position.X - vector.X, position.Y - vector.Y).Length() > 1f || Math.Abs(position.Z - vector.Z) > 1.5f)
		{
			return false;
		}
		int num = Function.Call<int>(Hash.GET_CLOCK_DAY_OF_MONTH);
		if (num != usedDay)
		{
			usedDay = num;
			usedMs = 0;
		}
		if (usedMs > DailyMs)
		{
			GssiHint.Frame(Text("SA_SHWR_IN2", "Сегодня больше принять душ нельзя."));
			return true;
		}
		GssiHint.Frame(Text("SA_SHWR_IN", "~INPUT_CONTEXT~ Принять душ"));
		if (Game.IsControlJustPressed(Control.Context))
		{
			Start(me);
		}
		return true;
	}

	private void CamTo(Vector3 l, Vector3 r, float fov)
	{
		Vector3 vector = At(l);
		Vector3 vector2 = Rot(r);
		if (cam < 0 || !Function.Call<bool>(Hash.DOES_CAM_EXIST, cam))
		{
			cam = Function.Call<int>(Hash.CREATE_CAM_WITH_PARAMS, "DEFAULT_SCRIPTED_CAMERA", vector.X, vector.Y, vector.Z, vector2.X, vector2.Y, vector2.Z, fov, true, 2);
			Function.Call(Hash.RENDER_SCRIPT_CAMS, true, false, 3000, true, false, 0);
			Function.Call(Hash.SHAKE_CAM, cam, "HAND_SHAKE", 0.2f);
			return;
		}
		Function.Call(Hash.SET_CAM_PARAMS, cam, vector.X, vector.Y, vector.Z, vector2.X, vector2.Y, vector2.Z, fov, 0, 1, 1, 2);
	}

	private int Scene(Ped me, string clip, float blendIn)
	{
		int num = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, origin.X, origin.Y, origin.Z, 0f, 0f, heading, 2);
		Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, me, num, Dict, clip, blendIn, -8f, 1, 0, 1000f, 0);
		return num;
	}

	private void DoorAnim(int sc, string clip, float blendIn)
	{
		if (door != null && door.Exists())
		{
			Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, door, sc, clip, Dict, blendIn, -8f, 1, 1000f);
		}
	}

	private void Start(Ped me)
	{
		Function.Call(Hash.REQUEST_ANIM_DICT, Dict);
		int num = Game.GameTime + 3000;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, Dict) && Game.GameTime < num)
		{
			Script.Yield();
		}
		if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, Dict))
		{
			GssiLog.Write("shower: anim dict not loaded");
			return;
		}

		Function.Call(Hash.CLEAR_AREA_OF_PROJECTILES, origin.X, origin.Y, origin.Z, 3f, 0);
		Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, false, 256);
		controlOff = true;
		Function.Call(Hash.SET_CURRENT_PED_WEAPON, me, (uint)WeaponHash.Unarmed, true);
		Function.Call((Hash)0x3D42B92563939375UL, "SAFEHOUSE ACTIVITY");
		CamTo(CamEnterL, CamEnterR, 40f);
		scene = Scene(me, ClipUndress, 1000f);
		DoorAnim(scene, ClipUndressDoor, 2f);
		waterOn = (undressed = (dressed = (doorSound = (waterStopped = false))));
		firstIdle = true;
		idleIndex = 0;
		startedAt = Game.GameTime;
		timer = Game.GameTime;

		soundId = Function.Call<int>(Hash.GET_SOUND_ID);
		Function.Call(Hash.PLAY_SOUND_FROM_ENTITY, -1, "MP_APARTMENT_SHOWER_GET_UNDRESSED_MASTER", me, 0, false, 0);
		state = 10;
		GssiLog.Write("shower: start at " + origin + " h " + heading.ToString("0.0"));
	}

	private void Undress(Ped me)
	{

		for (int i = 0; i < 8; i++)
		{
			propIdx[i] = Function.Call<int>(Hash.GET_PED_PROP_INDEX, me, i);
			propTex[i] = Function.Call<int>(Hash.GET_PED_PROP_TEXTURE_INDEX, me, i);
		}
		Function.Call(Hash.CLEAR_ALL_PED_PROPS, me);
		Function.Call(Hash.CLEAR_PED_BLOOD_DAMAGE, me);
		undressed = true;
	}

	private void Redress(Ped me)
	{
		if (!undressed)
		{
			return;
		}
		for (int i = 0; i < 8; i++)
		{
			if (propIdx[i] >= 0)
			{
				Function.Call(Hash.SET_PED_PROP_INDEX, me, i, propIdx[i], Math.Max(0, propTex[i]), true);
			}
		}
		undressed = false;
	}

	private void WaterOn(Ped me)
	{

		Function.Call(Hash.REQUEST_NAMED_PTFX_ASSET, "core");
		Function.Call(Hash.USE_PARTICLE_FX_ASSET, "core");
		Vector3 vector = At(WaterL);
		fxWater = Function.Call<int>(Hash.START_PARTICLE_FX_LOOPED_AT_COORD, "ent_amb_shower", vector.X, vector.Y, vector.Z, -45f, 0f, heading + WaterRelZ, 1f, false, false, false, true);
		Function.Call(Hash.USE_PARTICLE_FX_ASSET, "core");
		Vector3 vector2 = At(SteamL);
		fxSteam = Function.Call<int>(Hash.START_PARTICLE_FX_LOOPED_AT_COORD, "ent_amb_shower_steam", vector2.X, vector2.Y, vector2.Z, 0f, 0f, 0f, 1f, false, false, false, true);
		if (soundId < 0)
		{
			soundId = Function.Call<int>(Hash.GET_SOUND_ID);
		}
		Function.Call(Hash.PLAY_SOUND_FROM_ENTITY, soundId, "MP_APARTMENT_SHOWER_MASTER", me, 0, false, 0);
		waterOn = true;
		GssiLog.Write("shower: water on fx " + fxWater + "/" + fxSteam);
	}

	private void WaterOff()
	{
		if (fxWater != 0)
		{
			Function.Call(Hash.STOP_PARTICLE_FX_LOOPED, fxWater, false);
		}
		if (fxSteam != 0)
		{
			Function.Call(Hash.STOP_PARTICLE_FX_LOOPED, fxSteam, false);
		}
		fxWater = (fxSteam = 0);
		waterStopped = true;
	}

	private void StopSound()
	{
		if (soundId >= 0)
		{
			Function.Call(Hash.STOP_SOUND, soundId);
		}
	}

	private void Run(Ped me)
	{
		Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
		Game.DisableControlThisFrame(Control.Attack);
		if (me.IsDead)
		{
			Abort("dead");
			return;
		}
		float num = ((scene >= 0 && Function.Call<bool>(Hash.IS_SYNCHRONIZED_SCENE_RUNNING, scene)) ? Function.Call<float>(Hash.GET_SYNCHRONIZED_SCENE_PHASE, scene) : 1f);
		switch (state)
		{
		case 10:

			if (Game.GameTime - timer > 2000)
			{
				WaterOn(me);
				Undress(me);
				timer = Game.GameTime;
				state = 11;
			}
			break;
		case 11:

			if (Game.GameTime - timer > 1500)
			{
				CamTo(CamIdleL, CamIdleR, 32f);
				if (firstIdle)
				{
					scene = Scene(me, ClipEnterIdle, 1000f);
				}
				firstIdle = false;
				state = 9;
			}
			break;
		case 9:
		{
			GssiHint.Frame(Text("SA_SHWR_OUT", "~INPUT_SCRIPT_RUP~ Выйти из душа"));
			bool flag = usedMs + (Game.GameTime - startedAt) > DailyMs;
			if (num > 0.99f && !flag)
			{

				scene = Scene(me, ClipIdle[Math.Min(idleIndex, 3)], 8f);
				idleIndex = (idleIndex + 1) % 5;
			}
			if (flag || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, 222))
			{
				usedMs += Game.GameTime - startedAt;
				ExitStart(me, flag ? "time limit" : "key");
			}
			break;
		}
		case 13:

			if (num >= 0.176f)
			{
				StopSound();
			}
			if (!doorSound && num >= 0.8f)
			{
				Function.Call(Hash.PLAY_SOUND_FROM_ENTITY, -1, "MP_APARTMENT_SHOWER_DOOR_OPEN_MASTER", me, 0, false, 0);
				doorSound = true;
			}
			if (!waterStopped && num > PhaseWaterOff)
			{
				WaterOff();
			}
			if (!dressed && num > PhaseDressed)
			{
				Redress(me);
				Function.Call(Hash.CLEAR_PED_TASKS, me.Handle);
				Vector3 vector = At(ExitL);
				Function.Call(Hash.SET_ENTITY_COORDS, me, vector.X, vector.Y, vector.Z, true, false, false, true);
				me.Heading = heading + ExitRelHeading;
				Function.Call(Hash.PLAY_SOUND_FROM_ENTITY, -1, "MP_APARTMENT_SHOWER_GET_DRESSED_MASTER", me, 0, false, 0);
				dressed = true;
			}
			if (num >= 0.99f)
			{
				Finish(me);
			}
			break;
		}
	}

	private void ExitStart(Ped me, string why)
	{

		scene = Scene(me, ClipExit, 1000f);
		DoorAnim(scene, ClipExitDoor, 1000f);
		CamTo(CamExitL, CamExitR, 48f);
		state = 13;
		GssiLog.Write("shower: exit (" + why + "), used today " + usedMs / 1000 + " s");
	}

	private void Finish(Ped me)
	{

		if (!dressed)
		{
			Redress(me);
		}
		Function.Call(Hash.CLEAR_PED_TASKS, me.Handle);
		Cleanup();
		GssiLog.Write("shower: end");
	}

	private void Abort(string why)
	{
		Ped character = Game.Player.Character;
		if (character != null && character.Exists())
		{
			Redress(character);
			Function.Call(Hash.CLEAR_PED_TASKS, character.Handle);
		}
		Cleanup();
		GssiLog.Write("shower: aborted (" + why + ")");
	}

	private void Cleanup()
	{
		WaterOff();
		StopSound();
		if (soundId >= 0)
		{
			Function.Call(Hash.RELEASE_SOUND_ID, soundId);
			soundId = -1;
		}
		if (cam >= 0)
		{
			Function.Call(Hash.STOP_RENDERING_SCRIPT_CAMS_USING_CATCH_UP, false, 1f, 3, 0);
			Function.Call(Hash.DESTROY_CAM, cam, false);
			cam = -1;
		}
		if (controlOff)
		{
			Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, true, 0);
			controlOff = false;
		}
		Function.Call((Hash)0x643ED62D5EA3BEBDUL);
		scene = -1;
		state = 0;
	}
}
