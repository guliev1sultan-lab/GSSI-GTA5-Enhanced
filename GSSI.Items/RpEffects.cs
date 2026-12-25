using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;
using GSSI.Core;

namespace GSSI.Items;

public static class RpEffects
{
	private sealed class Profile
	{
		public string Clip;
		public string Shake;
		public float ShakeAmp;
		public float Sprint = 1f;
		public bool Stamina;
		public float Seconds;
		public bool Laugh;
	}

	private static readonly Dictionary<string, Profile> profiles = new Dictionary<string, Profile>
	{
		["coke"] = new Profile { Sprint = 1.3f, Stamina = true, Shake = "HAND_SHAKE", ShakeAmp = 0.12f, Seconds = 90f },
		["meth"] = new Profile { Sprint = 1.45f, Stamina = true, Shake = "HAND_SHAKE", ShakeAmp = 0.2f, Clip = "move_m@drunk@slightlydrunk", Seconds = 150f },
		["ecstasy"] = new Profile { Sprint = 1.2f, Stamina = true, Shake = "DRUNK_SHAKE", ShakeAmp = 0.12f, Seconds = 120f },
		["weed"] = new Profile { Sprint = 0.85f, Clip = "move_m@drunk@slightlydrunk", Shake = "DRUNK_SHAKE", ShakeAmp = 0.12f, Seconds = 120f },
		["edible"] = new Profile { Sprint = 0.85f, Clip = "move_m@drunk@slightlydrunk", Shake = "DRUNK_SHAKE", ShakeAmp = 0.15f, Seconds = 180f },
		["shroom"] = new Profile { Sprint = 0.9f, Clip = "move_m@drunk@moderatedrunk", Shake = "DRUNK_SHAKE", ShakeAmp = 0.4f, Seconds = 150f },
		["booze"] = new Profile { Sprint = 0.95f, Clip = "move_m@drunk@moderatedrunk", Shake = "DRUNK_SHAKE", ShakeAmp = 0.25f, Seconds = 75f },
		["stupor"] = new Profile { Sprint = 0.9f, Clip = "move_m@drunk@verydrunk", Shake = "DRUNK_SHAKE", ShakeAmp = 0.35f, Seconds = 90f },
		["gas"] = new Profile { Sprint = 1f, Clip = "move_m@drunk@slightlydrunk", Shake = "DRUNK_SHAKE", ShakeAmp = 0.3f, Seconds = 35f, Laugh = true }
	};

	private static Profile cur;
	private static string curKey;
	private static float endsAt;
	private static int pedHandle;
	private static string clipApplied;
	private static float nextClipAt;
	private static float nextLaughAt;
	private static bool shaking;
	private static bool sprintTouched;

	public static float SprintMul => cur != null ? cur.Sprint : 1f;

	public static bool Active => cur != null;

	public static float Left => cur == null ? 0f : Math.Max(0f, endsAt - GSSI.Ui.Ui.Time);

	public static bool Has(string key) => key != null && profiles.ContainsKey(key);

	public static void Begin(string key, Ped p)
	{
		if (key == null || !profiles.TryGetValue(key, out var pr) || p == null || !p.Exists())
		{
			return;
		}
		End();
		cur = pr;
		curKey = key;
		endsAt = GSSI.Ui.Ui.Time + pr.Seconds;
		pedHandle = p.Handle;
		nextClipAt = 0f;
		nextLaughAt = GSSI.Ui.Ui.Time + 1.2f;
		Log.Write("RP-FX: start " + key + " " + (int)pr.Seconds + "s");
	}

	public static void Tick(Ped p)
	{
		if (cur == null)
		{
			return;
		}
		bool bad = p == null || !p.Exists() || p.IsDead || p.Handle != pedHandle || Game.Player.IsDead
			|| Function.Call<bool>(Hash.IS_PLAYER_BEING_ARRESTED, Game.Player, false);
		if (bad || GSSI.Ui.Ui.Time >= endsAt)
		{
			Log.Write("RP-FX: end " + curKey + (bad ? " (death/arrest/switch)" : " (time)"));
			End();
			return;
		}
		float now = GSSI.Ui.Ui.Time;

		if (cur.Clip != null && now >= nextClipAt)
		{
			nextClipAt = now + 1.5f;
			Function.Call(Hash.REQUEST_ANIM_SET, cur.Clip);
			if (Function.Call<bool>(Hash.HAS_ANIM_SET_LOADED, cur.Clip))
			{
				Function.Call(Hash.SET_PED_MOVEMENT_CLIPSET, p, cur.Clip, 0.5f);
				clipApplied = cur.Clip;
			}
		}

		if (cur.Shake != null && !Function.Call<bool>(Hash.IS_GAMEPLAY_CAM_SHAKING))
		{
			Function.Call(Hash.SHAKE_GAMEPLAY_CAM, cur.Shake, cur.ShakeAmp);
			shaking = true;
		}

		if (Math.Abs(cur.Sprint - 1f) > 0.001f)
		{
			Function.Call(Hash.SET_RUN_SPRINT_MULTIPLIER_FOR_PLAYER, Game.Player, cur.Sprint);
			sprintTouched = true;
		}
		if (cur.Stamina)
		{
			Function.Call(Hash.RESTORE_PLAYER_STAMINA, Game.Player, 1f);
		}

		if (cur.Laugh && now >= nextLaughAt)
		{
			nextLaughAt = now + 2.5f + (float)(Game.GameTime % 1500) / 1000f;
			Function.Call(Hash.PLAY_PED_AMBIENT_SPEECH_NATIVE, p, "LAUGH", "SPEECH_PARAMS_FORCE_NORMAL");
		}
	}

	public static void End()
	{
		if (cur == null && clipApplied == null && !shaking && !sprintTouched)
		{
			return;
		}
		cur = null;
		curKey = null;
		try
		{
			Ped me = Game.Player.Character;
			if (clipApplied != null)
			{
				if (me != null && me.Exists())
				{
					Function.Call(Hash.RESET_PED_MOVEMENT_CLIPSET, me, 0.5f);
				}
				if (pedHandle != 0 && (me == null || me.Handle != pedHandle))
				{
					Function.Call(Hash.RESET_PED_MOVEMENT_CLIPSET, pedHandle, 0.5f);
				}
			}
			if (shaking)
			{
				Function.Call(Hash.STOP_GAMEPLAY_CAM_SHAKING, true);
			}
			if (sprintTouched)
			{
				Function.Call(Hash.SET_RUN_SPRINT_MULTIPLIER_FOR_PLAYER, Game.Player, 1f);
			}
		}
		catch (Exception ex)
		{
			Log.Write("RP-FX: end error " + ex.Message);
		}
		clipApplied = null;
		shaking = false;
		sprintTouched = false;
		pedHandle = 0;
	}

	private static float nextPuffAt;
	private static float lastEventPuff;

	public static void PuffReset(float now)
	{
		nextPuffAt = now + 4f;
		lastEventPuff = now;
	}

	public static void PuffTick(Ped p, float now)
	{
		if (p == null || !p.Exists() || p.IsDead)
		{
			return;
		}
		bool ev = Function.Call<bool>(Hash.HAS_ANIM_EVENT_FIRED, p, Game.GenerateHash("LOOP_EVENT"))
			|| Function.Call<bool>(Hash.HAS_ANIM_EVENT_FIRED, p, Game.GenerateHash("EXHALE"));
		if (ev)
		{
			lastEventPuff = now;
			Puff(p);
			nextPuffAt = now + 7f;
		}
		else if (now >= nextPuffAt && now - lastEventPuff > 6f)
		{
			Puff(p);
			nextPuffAt = now + 7f;
		}
	}

	public static void Puff(Ped p)
	{
		try
		{
			Function.Call(Hash.REQUEST_PTFX_ASSET);
			if (!Function.Call<bool>(Hash.HAS_PTFX_ASSET_LOADED))
			{
				return;
			}
			bool car = p.IsInVehicle();
			Function.Call<bool>(Hash.START_PARTICLE_FX_NON_LOOPED_ON_PED_BONE, car ? "ent_anim_cig_exhale_mth_car" : "ent_anim_cig_exhale_mth", p, -0.02f, 0.13f, 0f, 0f, 0f, 0f, 31086, 1f, false, false, false);
			Function.Call<bool>(Hash.START_PARTICLE_FX_NON_LOOPED_ON_PED_BONE, car ? "ent_anim_cig_exhale_nse_car" : "ent_anim_cig_exhale_nse", p, 0.02f, 0.16f, 0f, 0f, 0f, 0f, 31086, 1f, false, false, false);
		}
		catch (Exception ex)
		{
			Log.Write("RP-FX: puff error " + ex.Message);
		}
	}
}
