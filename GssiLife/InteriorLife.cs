using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class InteriorLife
{
	internal enum Kind
	{
		Computer,
		Board,
		Sofa,
		Stand,
		Lean
	}

	internal sealed class Spot
	{
		internal Vector3 Pos;

		internal float Head;

		internal Kind Kind;

		internal string Dict;

		internal string DictF;

		internal string Clip = "BASE";

		internal string[] Scenarios;

		internal string ChairModel;

		internal bool Ok;

		internal Npc Who;

		internal Prop Chair;

		internal int DispatchSeat = -1;

		internal string DispatchPlace;
	}

	internal sealed class Def
	{
		internal string[] Models;

		internal bool Female;

		internal Kind[] Start;

		internal bool Near;

		internal int DispatchSeat = -1;

		internal string DispatchPlace;

		internal Spot Seat;
	}

	internal sealed class Npc
	{
		internal Def Def;

		internal Ped Ped;

		internal Spot At;

		internal Spot Target;

		internal int State;

		internal int Until;

		internal int NextMove;

		internal int NextIdle;

		internal int RetryAt;

		internal int WalkStart;

		internal int LastCheck;

		internal int Stuck;

		internal int Scene = -1;

		internal bool InIdle;

		internal bool Pending;

		internal Vector3 Approach;

		internal Vector3 LastPos;

		internal bool SawOff;

		internal bool Leaving;

		internal int LeaveStage;
	}

	private const int StIdle = 0;

	private const int StExit = 1;

	private const int StWalk = 2;

	private const int StEnter = 3;

	private const int StWait = 4;

	private static readonly List<InteriorLife> Active = new List<InteriorLife>();

	private static readonly string[] Idles = new string[3] { "idle_a", "idle_b", "idle_c" };

	private readonly Random rng = new Random();

	private readonly List<Spot> spots = new List<Spot>();

	private readonly List<Npc> npcs = new List<Npc>();

	private string tag = "";

	private bool active;

	private int interior;

	private int nextTick;

	private int leftAt;

	private int nextLog;

	private Vector3 entry;

	internal bool IsActive => active;

	internal static bool PlayerIn(string tag)
	{
		for (int i = 0; i < Active.Count; i++)
		{
			if (Active[i].tag == tag && Active[i].interior != 0)
			{
				return true;
			}
		}
		return false;
	}

	internal static List<Vector3> DispatchDesks(string tag, bool onlyTaken)
	{
		List<Vector3> list = new List<Vector3>();
		for (int i = 0; i < Active.Count; i++)
		{
			if (Active[i].tag != tag || Active[i].interior == 0)
			{
				continue;
			}
			foreach (Spot spot in Active[i].spots)
			{
				if (!spot.Ok)
				{
					continue;
				}
				bool taken = spot.DispatchSeat >= 0 && spot.Who != null && spot.Who.Ped != null && spot.Who.Ped.Exists() && !spot.Who.Leaving;
				if (onlyTaken ? taken : (spot.Kind == Kind.Computer || taken))
				{
					list.Add(spot.Pos);
				}
			}
		}
		return list;
	}

	internal static bool SeatTaken(Vector3 p)
	{
		for (int i = 0; i < Active.Count; i++)
		{
			List<Spot> list = Active[i].spots;
			for (int j = 0; j < list.Count; j++)
			{
				Spot spot = list[j];
				if (spot.Who != null && (spot.Kind == Kind.Board || spot.Kind == Kind.Sofa) && Math.Abs(spot.Pos.X - p.X) < 0.5f && Math.Abs(spot.Pos.Y - p.Y) < 0.5f && Math.Abs(spot.Pos.Z - p.Z) < 1f)
				{
					return true;
				}
			}
		}
		return false;
	}

	internal void Begin(string name, List<Spot> list, List<Def> defs)
	{
		Stop();
		tag = name;
		spots.AddRange(list);
		foreach (Def def in defs)
		{
			npcs.Add(new Npc
			{
				Def = def,
				RetryAt = 0
			});
		}
		HashSet<string> hashSet = new HashSet<string>();
		foreach (Spot spot in spots)
		{
			if (spot.Dict != null)
			{
				hashSet.Add(spot.Dict);
			}
			if (spot.DictF != null)
			{
				hashSet.Add(spot.DictF);
			}
		}
		foreach (string item in hashSet)
		{
			Function.Call(Hash.REQUEST_ANIM_DICT, item);
		}
		interior = 0;
		leftAt = 0;
		nextTick = 0;
		entry = Vector3.Zero;
		active = true;
		Active.Add(this);
		GssiLog.Write("interior life [" + tag + "]: ready, spots " + spots.Count + ", people " + npcs.Count);
	}

	internal void Stop()
	{
		if (!active && npcs.Count == 0 && spots.Count == 0)
		{
			return;
		}
		foreach (Npc npc in npcs)
		{
			Kill(npc);
		}
		npcs.Clear();
		spots.Clear();
		Active.Remove(this);
		active = false;
		interior = 0;
	}

	private void Kill(Npc n)
	{
		if (n.At != null && n.At.Who == n)
		{
			n.At.Who = null;
		}
		if (n.Target != null && n.Target.Who == n)
		{
			n.Target.Who = null;
		}
		n.At = null;
		n.Target = null;
		if (n.Ped != null && n.Ped.Exists())
		{
			n.Ped.Delete();
		}
		n.Ped = null;
		n.State = StIdle;
		n.Scene = -1;
		n.Leaving = false;
		n.LeaveStage = 0;
	}

	private void Despawn(string why)
	{
		foreach (Npc npc in npcs)
		{
			Kill(npc);
			npc.RetryAt = 0;
			npc.SawOff = false;
		}
		foreach (Spot spot in spots)
		{
			spot.Ok = false;
		}
		interior = 0;
		GssiLog.Write("interior life [" + tag + "]: people removed (" + why + ")");
	}

	internal void Tick(Ped me)
	{
		if (!active)
		{
			return;
		}
		int gameTime = Game.GameTime;
		if (gameTime < nextTick)
		{
			return;
		}
		nextTick = gameTime + 250;
		if (me == null || !me.Exists())
		{
			return;
		}
		int num = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle);
		if (interior != 0)
		{
			if (num != interior)
			{
				if (leftAt == 0)
				{
					leftAt = gameTime;
				}
				else if (gameTime - leftAt > 4000)
				{
					Despawn("player left");
					leftAt = 0;
				}
				return;
			}
			leftAt = 0;
		}
		else
		{
			if (num == 0 || !Function.Call<bool>(Hash.IS_INTERIOR_READY, num) || !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me.Handle))
			{
				return;
			}
			interior = num;
			entry = me.Position;
			foreach (Spot spot in spots)
			{
				spot.Ok = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, spot.Pos.X, spot.Pos.Y, spot.Pos.Z + 0.3f) == interior;
			}
			int num2 = 0;
			foreach (Spot spot2 in spots)
			{
				if (spot2.Ok)
				{
					num2++;
				}
			}
			GssiLog.Write("interior life [" + tag + "]: interior " + interior + ", valid spots " + num2 + "/" + spots.Count);
			if (num2 == 0)
			{
				interior = 0;
				nextTick = gameTime + 4000;
				return;
			}
		}
		foreach (Npc npc in npcs)
		{
			TickNpc(npc, me, gameTime);
		}
		if (gameTime >= nextLog)
		{
			nextLog = gameTime + 30000;
			int num3 = 0;
			foreach (Npc npc2 in npcs)
			{
				if (npc2.Ped != null && npc2.Ped.Exists())
				{
					num3++;
				}
			}
			GssiLog.Write("interior life [" + tag + "]: people " + num3 + "/" + npcs.Count);
		}
	}

	private void TickNpc(Npc n, Ped me, int now)
	{
		if (n.Def.DispatchSeat >= 0 && DispatchPre(n, me, now))
		{
			return;
		}
		if (n.Ped == null || !n.Ped.Exists())
		{
			if (n.Ped != null)
			{
				Kill(n);
				n.RetryAt = now + 8000;
			}
			if (now >= n.RetryAt)
			{
				n.RetryAt = now + 3000;
				SpawnNpc(n, me, now);
			}
			return;
		}
		switch (n.State)
		{
		case StIdle:
			TickIdle(n, me, now);
			break;
		case StExit:
			if (Phase(n) >= 0.97f || now > n.Until)
			{
				if (n.At != null && n.At.Who == n)
				{
					n.At.Who = null;
				}
				n.At = null;
				n.Ped.Task.ClearAll();
				StartWalk(n, now);
			}
			break;
		case StWalk:
			TickWalk(n, me, now);
			break;
		case StEnter:
			if (Phase(n) >= 1f || now > n.Until)
			{
				PlayScene(n, n.At, "base", 13, loop: true);
				n.State = StIdle;
				n.InIdle = false;
				n.NextIdle = now + rng.Next(15000, 35000);
			}
			break;
		case StWait:
			if (n.At == null)
			{
				n.State = StIdle;
			}
			else if (Loaded(DictFor(n, n.At)))
			{
				Activate(n, n.At, n.Pending, now);
			}
			else if (now > n.Until)
			{
				GssiLog.Write("interior life [" + tag + "]: dict not loaded " + DictFor(n, n.At));
				n.At.Who = null;
				n.At = null;
				StandHere(n);
				n.State = StIdle;
				n.NextMove = now + 20000;
			}
			break;
		}
	}

	private void TickIdle(Npc n, Ped me, int now)
	{
		Spot at = n.At;
		if (at != null && (at.Kind == Kind.Board || at.Kind == Kind.Sofa))
		{
			if (n.InIdle)
			{
				if (Phase(n) >= 1f)
				{
					PlayScene(n, at, "base", 13, loop: true);
					n.InIdle = false;
					n.NextIdle = now + rng.Next(15000, 35000);
				}
			}
			else if (now >= n.NextIdle)
			{
				PlayScene(n, at, Idles[rng.Next(Idles.Length)], 13, loop: false);
				n.InIdle = true;
			}
		}
		else if (now >= n.LastCheck)
		{
			n.LastCheck = now + 5000;
			if (at == null || at.Kind == Kind.Stand)
			{
				if (!Function.Call<bool>(Hash.IS_PED_USING_ANY_SCENARIO, n.Ped.Handle))
				{
					if (at != null)
					{
						StartScenario(n, at);
					}
					else
					{
						StandHere(n);
					}
				}
			}
			else if (at.Kind == Kind.Computer || at.Kind == Kind.Lean)
			{
				string d = DictFor(n, at);
				if (Loaded(d) && !Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM, n.Ped.Handle, d, at.Clip, 3))
				{
					n.Ped.Task.PlayAnimation(d, at.Clip, 8f, -8f, -1, AnimationFlags.Loop, 0f);
				}
			}
		}
		if (n.Def.DispatchSeat >= 0)
		{

			if (n.At == null && now >= n.NextMove && n.Def.Seat != null && (n.Def.Seat.Who == null || n.Def.Seat.Who == n))
			{
				n.Def.Seat.Who = n;
				n.Target = n.Def.Seat;
				n.NextMove = int.MaxValue;
				StartWalk(n, now);
			}
			return;
		}
		if (now >= n.NextMove)
		{
			if (!BeginMove(n, me, now))
			{
				n.NextMove = now + 25000;
			}
		}
	}

	private bool BeginMove(Npc n, Ped me, int now)
	{
		List<Spot> list = new List<Spot>();
		foreach (Spot spot in spots)
		{
			if (spot.Ok && spot.Who == null && spot.DispatchSeat < 0 && Compatible(n.Def, spot) && !(spot.Pos.DistanceTo2D(me.Position) < 1.8f && Math.Abs(spot.Pos.Z - me.Position.Z) < 2.5f))
			{
				list.Add(spot);
			}
		}
		if (list.Count == 0)
		{
			return false;
		}
		Spot spot2 = list[rng.Next(list.Count)];
		spot2.Who = n;
		n.Target = spot2;
		n.NextMove = now + rng.Next(120000, 300000);
		Spot at = n.At;
		if (at != null && (at.Kind == Kind.Board || at.Kind == Kind.Sofa))
		{
			PlayScene(n, at, "exit", 12, loop: false);
			n.State = StExit;
			n.Until = now + 4500;
			return true;
		}
		if (at != null && at.Who == n)
		{
			at.Who = null;
		}
		n.At = null;
		n.Ped.IsPositionFrozen = false;
		n.Ped.Task.ClearAll();
		StartWalk(n, now);
		return true;
	}

	private void StartWalk(Npc n, int now)
	{
		Spot target = n.Target;
		n.Ped.IsPositionFrozen = false;
		if (target == null)
		{
			StandHere(n);
			n.State = StIdle;
			return;
		}
		Vector3 vector = Approach(target);
		n.Approach = vector;
		float num = ((target.Kind == Kind.Board || target.Kind == Kind.Sofa) ? 0.6f : 1f);
		Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, n.Ped.Handle, vector.X, vector.Y, vector.Z - num, 1f, 20000, 0.5f, false, target.Head);
		n.State = StWalk;
		n.WalkStart = now;
		n.LastCheck = now;
		n.LastPos = n.Ped.Position;
		n.Stuck = 0;
	}

	private void TickWalk(Npc n, Ped me, int now)
	{
		Spot target = n.Target;
		if (target == null)
		{
			StandHere(n);
			n.State = StIdle;
			return;
		}
		Vector3 position = n.Ped.Position;
		bool flag = position.DistanceTo2D(n.Approach) < 0.7f && Math.Abs(position.Z - n.Approach.Z) < 2.2f;
		if (!flag && now - n.LastCheck >= 2500)
		{
			if (position.DistanceTo(n.LastPos) < 0.35f)
			{
				n.Stuck++;
				if (n.Stuck == 1)
				{
					Function.Call(Hash.TASK_GO_STRAIGHT_TO_COORD, n.Ped.Handle, n.Approach.X, n.Approach.Y, n.Approach.Z, 1f, 10000, target.Head, 0.2f);
				}
			}
			n.LastPos = position;
			n.LastCheck = now;
			if (n.Stuck >= 3)
			{
				flag = true;
				n.Ped.PositionNoOffset = n.Approach;
			}
		}
		if (!flag && now - n.WalkStart > 25000)
		{
			flag = true;
			n.Ped.PositionNoOffset = n.Approach;
		}
		if (!flag)
		{
			return;
		}
		n.Target = null;
		if (target.Pos.DistanceTo2D(me.Position) < 0.9f && Math.Abs(target.Pos.Z - me.Position.Z) < 2.5f)
		{
			target.Who = null;
			StandHere(n);
			n.State = StIdle;
			n.NextMove = now + 15000;
			return;
		}
		n.Ped.Task.ClearAll();
		Activate(n, target, enter: true, now);
	}

	private void SpawnNpc(Npc n, Ped me, int now)
	{
		List<Spot> list = new List<Spot>();
		foreach (Spot spot in spots)
		{
			if (!spot.Ok || spot.Who != null || spot.DispatchSeat >= 0 || !Compatible(n.Def, spot) || (spot.Pos.DistanceTo2D(me.Position) < 1.2f && Math.Abs(spot.Pos.Z - me.Position.Z) < 2.5f))
			{
				continue;
			}
			if (n.Def.Start != null && Array.IndexOf(n.Def.Start, spot.Kind) < 0)
			{
				continue;
			}
			list.Add(spot);
		}
		if (n.Def.Near && list.Count > 1)
		{
			Spot spot2 = null;
			foreach (Npc npc in npcs)
			{
				if (npc != n && npc.At != null && npc.At.Kind == Kind.Board)
				{
					spot2 = npc.At;
				}
				else if (npc != n && npc.At != null && spot2 == null)
				{
					spot2 = npc.At;
				}
			}
			if (spot2 != null)
			{
				List<Spot> list2 = list.FindAll((Spot s) => s.Pos.DistanceTo(spot2.Pos) < 2.9f);
				if (list2.Count > 0)
				{
					list = list2;
				}
			}
		}
		if (list.Count == 0)
		{
			return;
		}
		Spot spot3 = list[rng.Next(list.Count)];
		Model model = default(Model);
		bool flag = false;
		string[] models = n.Def.Models;
		foreach (string text in models)
		{
			Model model2 = new Model(text);
			if (model2.IsInCdImage && model2.IsPed)
			{
				model = model2;
				flag = true;
				break;
			}
		}
		if (!flag || !model.Request(1500))
		{
			return;
		}
		Ped ped = World.CreatePed(model, spot3.Pos, spot3.Head);
		model.MarkAsNoLongerNeeded();
		if (ped == null || !ped.Exists())
		{
			return;
		}
		ped.IsPersistent = true;
		ped.BlockPermanentEvents = true;
		ped.AlwaysKeepTask = true;
		ped.IsInvincible = true;
		ped.CanRagdoll = false;
		ped.PositionNoOffset = spot3.Pos;
		ped.Heading = spot3.Head;
		ped.IsPositionFrozen = true;
		ped.Weapons.RemoveAll();
		ped.RelationshipGroup = me.RelationshipGroup;
		Function.Call(Hash.SET_PED_CAN_BE_TARGETTED, ped.Handle, false);
		Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped.Handle, 0, false);
		n.Ped = ped;
		n.Target = null;
		n.NextMove = now + rng.Next(40000, 150000);
		spot3.Who = n;
		Activate(n, spot3, enter: false, now);
	}

	private void Activate(Npc n, Spot s, bool enter, int now)
	{
		n.At = s;
		s.Who = n;
		Ped ped = n.Ped;
		if (s.Kind == Kind.Board || s.Kind == Kind.Sofa)
		{
			if (!Loaded(s.Dict))
			{
				n.State = StWait;
				n.Pending = enter;
				n.Until = now + 6000;
				return;
			}
			ped.IsPositionFrozen = false;
			if (!enter)
			{
				ped.PositionNoOffset = s.Pos;
				ped.Heading = s.Head;
			}
			if (enter)
			{
				PlayScene(n, s, "enter", 13, loop: false);
				n.State = StEnter;
				n.Until = now + 4500;
			}
			else
			{
				PlayScene(n, s, "base", 13, loop: true);
				n.State = StIdle;
			}
			n.InIdle = false;
			n.NextIdle = now + rng.Next(8000, 30000);
			return;
		}
		if (s.Kind == Kind.Computer || s.Kind == Kind.Lean)
		{
			string text = DictFor(n, s);
			if (!Loaded(text))
			{
				n.State = StWait;
				n.Pending = enter;
				n.Until = now + 6000;
				return;
			}
			ped.PositionNoOffset = s.Pos;
			ped.Heading = s.Head;
			ped.IsPositionFrozen = true;
			ped.Task.PlayAnimation(text, s.Clip, 8f, -8f, -1, AnimationFlags.Loop, 0f);
			n.State = StIdle;
			n.LastCheck = now + 5000;
			return;
		}
		ped.PositionNoOffset = s.Pos;
		ped.Heading = s.Head;
		ped.IsPositionFrozen = true;
		StartScenario(n, s);
		n.State = StIdle;
		n.LastCheck = now + 5000;
	}

	private bool DispatchPre(Npc n, Ped me, int now)
	{
		Spot seat = n.Def.Seat;
		bool duty = seat != null && Assistants.OnDuty(n.Def.DispatchPlace, n.Def.DispatchSeat);
		if (n.Ped == null || !n.Ped.Exists())
		{
			if (n.Ped != null)
			{
				Kill(n);
				n.RetryAt = now + 8000;
			}
			if (!duty)
			{
				n.SawOff = true;
				return true;
			}
			if (now < n.RetryAt)
			{
				return true;
			}
			n.RetryAt = now + 3000;
			if (!seat.Ok || (seat.Who != null && seat.Who != n))
			{
				return true;
			}
			bool walkIn = n.SawOff && entry != Vector3.Zero && entry.DistanceTo(seat.Pos) < 60f;
			if (SpawnDispatcher(n, me, now, walkIn))
			{
				n.SawOff = false;
			}
			return true;
		}
		if (n.Leaving)
		{
			TickLeave(n, now);
			return true;
		}
		if (!duty)
		{
			BeginLeave(n, now);
			return true;
		}
		return false;
	}

	private bool SpawnDispatcher(Npc n, Ped me, int now, bool walkIn)
	{
		Spot seat = n.Def.Seat;
		if (!walkIn && seat.Pos.DistanceTo2D(me.Position) < 1.2f && Math.Abs(seat.Pos.Z - me.Position.Z) < 2.5f)
		{
			return false;
		}
		Assistants.LookOf(n.Def.DispatchPlace, n.Def.DispatchSeat, out var models, out var female);
		if (seat.Kind == Kind.Board || seat.Kind == Kind.Sofa)
		{
			female = false;
		}
		n.Def.Female = female;
		Model model = default(Model);
		bool flag = false;
		foreach (string text in models)
		{
			Model model2 = new Model(text);
			if (model2.IsInCdImage && model2.IsPed)
			{
				model = model2;
				flag = true;
				break;
			}
		}
		if (!flag || !model.Request(1500))
		{
			return false;
		}
		Vector3 at = walkIn ? entry : seat.Pos;
		Ped ped = World.CreatePed(model, at, walkIn ? 0f : seat.Head);
		model.MarkAsNoLongerNeeded();
		if (ped == null || !ped.Exists())
		{
			return false;
		}
		ped.IsPersistent = true;
		ped.BlockPermanentEvents = true;
		ped.AlwaysKeepTask = true;
		ped.IsInvincible = true;
		ped.CanRagdoll = false;
		ped.Weapons.RemoveAll();
		ped.RelationshipGroup = me.RelationshipGroup;
		Function.Call(Hash.SET_PED_CAN_BE_TARGETTED, ped.Handle, false);
		Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped.Handle, 0, false);
		n.Ped = ped;
		n.NextMove = int.MaxValue;
		n.Leaving = false;
		n.LeaveStage = 0;
		seat.Who = n;
		if (walkIn)
		{
			n.At = null;
			n.Target = seat;
			StartWalk(n, now);
			GssiLog.Write("interior life [" + tag + "]: assistant " + n.Def.DispatchSeat + " arrives");
		}
		else
		{
			ped.PositionNoOffset = seat.Pos;
			ped.Heading = seat.Head;
			ped.IsPositionFrozen = true;
			n.Target = null;
			Activate(n, seat, enter: false, now);
		}
		return true;
	}

	private void BeginLeave(Npc n, int now)
	{
		n.Leaving = true;
		n.LeaveStage = 0;
		n.Until = now + 4500;
		Spot at = n.At;
		if (at != null && (at.Kind == Kind.Board || at.Kind == Kind.Sofa) && n.State == StIdle)
		{
			PlayScene(n, at, "exit", 12, loop: false);
		}
		else
		{
			n.Until = now;
		}
		GssiLog.Write("interior life [" + tag + "]: assistant " + n.Def.DispatchSeat + " leaves (fired)");
	}

	private void TickLeave(Npc n, int now)
	{
		if (n.LeaveStage == 0)
		{
			if (now < n.Until && Phase(n) < 0.97f)
			{
				return;
			}
			if (n.At != null && n.At.Who == n)
			{
				n.At.Who = null;
			}
			if (n.Target != null && n.Target.Who == n)
			{
				n.Target.Who = null;
			}
			n.At = null;
			n.Target = null;
			n.Ped.IsPositionFrozen = false;
			n.Ped.Task.ClearAll();
			if (entry == Vector3.Zero || entry.DistanceTo(n.Ped.Position) > 60f)
			{
				Kill(n);
				n.SawOff = true;
				return;
			}
			Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, n.Ped.Handle, entry.X, entry.Y, entry.Z, 1f, 30000, 0.5f, false, 0f);
			n.LeaveStage = 1;
			n.Until = now + 30000;
			return;
		}
		if (n.Ped.Position.DistanceTo(entry) < 1.6f || now > n.Until)
		{
			Kill(n);
			n.SawOff = true;
		}
	}

	private void StartScenario(Npc n, Spot s)
	{
		string[] array = s.Scenarios;
		string text = ((array != null && array.Length != 0) ? array[rng.Next(array.Length)] : "WORLD_HUMAN_STAND_IMPATIENT");
		Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, n.Ped.Handle, text, -1, false);
	}

	private void StandHere(Npc n)
	{
		n.At = null;
		if (n.Ped != null && n.Ped.Exists())
		{
			n.Ped.IsPositionFrozen = false;
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, n.Ped.Handle, "WORLD_HUMAN_STAND_IMPATIENT", -1, false);
		}
	}

	private static bool Compatible(Def d, Spot s)
	{
		if (d.Female && (s.Kind == Kind.Board || s.Kind == Kind.Sofa))
		{
			return false;
		}
		return true;
	}

	private static string DictFor(Npc n, Spot s)
	{
		return (n.Def.Female && s.DictF != null) ? s.DictF : s.Dict;
	}

	private static bool Loaded(string d)
	{
		if (string.IsNullOrEmpty(d))
		{
			return false;
		}
		Function.Call(Hash.REQUEST_ANIM_DICT, d);
		return Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, d);
	}

	private static Vector3 Approach(Spot s)
	{
		if ((s.Kind == Kind.Board || s.Kind == Kind.Sofa) && Loaded(s.Dict))
		{
			Vector3 vector = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_POSITION, s.Dict, "enter", s.Pos.X, s.Pos.Y, s.Pos.Z, 0f, 0f, s.Head, 0f, 2);
			if (vector.DistanceTo(s.Pos) < 3f)
			{
				return vector;
			}
		}
		return s.Pos;
	}

	private void PlayScene(Npc n, Spot s, string clip, int flags, bool loop)
	{
		int num = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, s.Pos.X, s.Pos.Y, s.Pos.Z, 0f, 0f, s.Head, 2);
		Function.Call(Hash.SET_SYNCHRONIZED_SCENE_HOLD_LAST_FRAME, num, true);
		Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, n.Ped.Handle, num, s.Dict, clip, 4f, -1.5f, flags, 16, 1000f, 0);
		if (s.ChairModel != null)
		{
			if (s.Chair == null || !s.Chair.Exists())
			{
				int num2 = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, s.Pos.X, s.Pos.Y, s.Pos.Z, 0.7f, Game.GenerateHash(s.ChairModel), false, false, false);
				s.Chair = ((num2 != 0) ? Entity.FromHandle(num2) as Prop : null);
			}
			if (s.Chair != null && s.Chair.Exists())
			{
				Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, s.Chair.Handle, num, clip + "_chair", s.Dict, 4f, -4f, 0, 1000f);
			}
		}
		if (loop)
		{
			Function.Call(Hash.SET_SYNCHRONIZED_SCENE_LOOPED, num, true);
		}
		n.Scene = num;
	}

	private static float Phase(Npc n)
	{
		if (n.Scene < 0)
		{
			return 1f;
		}
		return Function.Call<bool>(Hash.IS_SYNCHRONIZED_SCENE_RUNNING, n.Scene) ? Function.Call<float>(Hash.GET_SYNCHRONIZED_SCENE_PHASE, n.Scene) : 1f;
	}
}
