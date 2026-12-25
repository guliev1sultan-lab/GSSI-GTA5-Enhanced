using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public sealed class GraffitiWitnessesScript : Script
{
	private sealed class Reactor
	{
		public Ped Ped;
		public int Until;
		public int Kind;
		public bool Spoke;
	}

	private const float Radius = 15f;
	private const int ReactPercent = 40;

	private static readonly string[] Shouts =
	{
		"Эй! Не порти стену!",
		"Ты что творишь?! Я сейчас полицию позову!",
		"Опять эти художники...",
		"Это чужая стена, хулиган!",
		"Позор! Тут люди живут!",
	};

	private readonly Random rnd = new Random();
	private readonly int civMale, civFemale;
	private readonly List<Reactor> list = new List<Reactor>();
	private readonly HashSet<int> done = new HashSet<int>();
	private bool wasPainting;
	private int copCallAt;
	private bool copCallPending;
	private int sessions, reacts, calls;
	private bool errorLogged;

	public GraffitiWitnessesScript()
	{
		civMale = Function.Call<int>(Hash.GET_HASH_KEY, "CIVMALE");
		civFemale = Function.Call<int>(Hash.GET_HASH_KEY, "CIVFEMALE");
		Interval = 250;
		Tick += OnTick;
		Aborted += (s, e) => ReleaseAll();
	}

	private static bool IsPainting(Ped me)
	{
		return Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM, me.Handle, "switch@franklin@lamar_tagging_wall", "lamar_tagging_wall_loop_lamar", 3)
			|| Function.Call<bool>(Hash.IS_PED_USING_SCENARIO, me.Handle, "WORLD_HUMAN_MAID_CLEAN");
	}

	private bool IsCivilian(Ped p)
	{
		if (p == null || !p.Exists() || p.IsDead || !p.IsHuman || p == Game.Player.Character) return false;
		if (p.IsInVehicle() || p.IsRagdoll || p.IsInCombat || p.IsFleeing) return false;
		if (Function.Call<bool>(Hash.IS_ENTITY_A_MISSION_ENTITY, p.Handle)) return false;
		int type = Function.Call<int>(Hash.GET_PED_TYPE, p.Handle);
		if (type != 4 && type != 5) return false;
		int group = Function.Call<int>(Hash.GET_PED_RELATIONSHIP_GROUP_HASH, p.Handle);
		return group == civMale || group == civFemale;
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || me.IsDead) { ReleaseAll(); wasPainting = false; return; }
			int now = Game.GameTime;
			bool painting = IsPainting(me);
			if (painting && !wasPainting) StartSession(me, now);
			if (!painting && wasPainting)
			{

				foreach (Reactor r in list) r.Until = Math.Min(r.Until, now + 4000 + rnd.Next(4000));
			}
			wasPainting = painting;
			if (painting) Tick1(me, now, true);
			else Tick1(me, now, false);
			if (copCallPending && now >= copCallAt)
			{
				copCallPending = false;
				int cur = Function.Call<int>(Hash.GET_PLAYER_WANTED_LEVEL, Game.Player.Handle);
				if (cur < 1)
				{
					Function.Call(Hash.SET_PLAYER_WANTED_LEVEL, Game.Player.Handle, 1, false);
					Function.Call(Hash.SET_PLAYER_WANTED_LEVEL_NOW, Game.Player.Handle, false);
					GssiLog.Write("graffiti witnesses: police called, 1 star");
				}
			}
		}
		catch (Exception ex)
		{
			if (!errorLogged) { errorLogged = true; GssiLog.Write("graffiti witnesses error: " + ex); }
		}
	}

	private void StartSession(Ped me, int now)
	{
		sessions++;
		done.Clear();
		bool copCaller = rnd.Next(100) < 12;
		bool ownerTaken = false;
		int n = 0;
		foreach (Ped p in World.GetNearbyPeds(me, Radius))
		{
			if (list.Count >= 6) break;
			if (!IsCivilian(p) || done.Contains(p.Handle)) continue;
			done.Add(p.Handle);
			if (rnd.Next(100) >= ReactPercent) continue;
			Reactor r = new Reactor { Ped = p, Until = now + 9000 + rnd.Next(5000) };
			float dist = p.Position.DistanceTo(me.Position);
			int roll = rnd.Next(100);
			if (copCaller && n == 0) r.Kind = 3;
			else if (!ownerTaken && dist > 3f && roll < 25) { r.Kind = 2; ownerTaken = true; }
			else if (roll < 65) r.Kind = 0;
			else r.Kind = 1;
			Start(r, me, now);
			list.Add(r);
			n++;
		}
		reacts += n;
		GssiLog.Write("graffiti witnesses: painting started, reacting " + n + " (sessions " + sessions + ", total " + reacts + ")");
	}

	private void Start(Reactor r, Ped me, int now)
	{
		Ped p = r.Ped;
		Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, p.Handle, true);
		switch (r.Kind)
		{
			case 0:
				Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, p.Handle, me.Handle, 2500);
				Function.Call(Hash.PLAY_PED_AMBIENT_SPEECH_NATIVE, p.Handle, "GENERIC_INSULT_MED", "SPEECH_PARAMS_FORCE_SHOUTED");
				if (p.Position.DistanceTo(me.Position) < 10f)
					GTA.UI.Screen.ShowSubtitle("~y~Прохожий:~s~ " + Shouts[rnd.Next(Shouts.Length)], 3500);
				break;
			case 1:
				Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, p.Handle, me.Handle, 1500);
				Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, p.Handle, "WORLD_HUMAN_MOBILE_FILM_SHOCKING", 0, true);
				break;
			case 2:
				Function.Call(Hash.TASK_GO_TO_ENTITY, p.Handle, me.Handle, 9000, 2.5f, 2f, 1073741824, 0);
				break;
			case 3:
				Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, p.Handle, "WORLD_HUMAN_STAND_MOBILE", 0, true);
				Function.Call(Hash.PLAY_PED_AMBIENT_SPEECH_NATIVE, p.Handle, "GENERIC_INSULT_MED", "SPEECH_PARAMS_FORCE_NORMAL");
				copCallAt = now + 4500 + rnd.Next(3000);
				copCallPending = true;
				calls++;
				break;
		}
	}

	private void Tick1(Ped me, int now, bool painting)
	{
		for (int i = list.Count - 1; i >= 0; i--)
		{
			Reactor r = list[i];
			Ped p = r.Ped;
			if (p == null || !p.Exists() || p.IsDead || p.IsInCombat) { list.RemoveAt(i); continue; }
			if (r.Kind == 2 && !r.Spoke && p.Position.DistanceTo(me.Position) < 4f)
			{
				r.Spoke = true;
				Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, p.Handle, me.Handle, 4000);
				Function.Call(Hash.PLAY_PED_AMBIENT_SPEECH_NATIVE, p.Handle, "GENERIC_INSULT_HIGH", "SPEECH_PARAMS_FORCE_SHOUTED");
				GTA.UI.Screen.ShowSubtitle("~y~Хозяин лавки:~s~ Это моя стена! Немедленно прекрати!", 4000);
				r.Until = Math.Min(r.Until, now + 5000);
			}
			if (now >= r.Until || p.Position.DistanceTo(me.Position) > 40f)
			{
				Release(p);
				list.RemoveAt(i);
			}
		}
	}

	private static void Release(Ped p)
	{
		try
		{
			if (p == null || !p.Exists() || p.IsDead) return;
			Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, p.Handle, false);
			Function.Call(Hash.CLEAR_PED_TASKS, p.Handle);
			Function.Call(Hash.TASK_WANDER_STANDARD, p.Handle, 10f, 10);
		}
		catch { }
	}

	private void ReleaseAll()
	{
		foreach (Reactor r in list) Release(r.Ped);
		list.Clear();
		copCallPending = false;
	}
}
