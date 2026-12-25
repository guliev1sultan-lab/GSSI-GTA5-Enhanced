using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GssiLife;

public static class BlipReg
{
	internal static readonly List<int> Handles = new List<int>();

	public static Blip Make(Vector3 pos)
	{
		Blip b = World.CreateBlip(pos);
		if (b != null) Add(b.Handle);
		return b;
	}

	public static Blip Make(Vector3 pos, float radius)
	{
		Blip b = World.CreateBlip(pos, radius);
		if (b != null) Add(b.Handle);
		return b;
	}

	public static int Add(int handle)
	{
		if (handle == 0) return handle;
		if (Handles.Count >= 120) Prune();
		if (!Handles.Contains(handle)) Handles.Add(handle);
		return handle;
	}

	private static void Prune()
	{
		try { Handles.RemoveAll(h => !GTA.Native.Function.Call<bool>(GTA.Native.Hash.DOES_BLIP_EXIST, h)); } catch { }
	}
}

public sealed class ReloadSweepScript : Script
{
	public ReloadSweepScript()
	{
		Aborted += (s, e) => { try { Sweep(); } catch (Exception ex) { try { GssiLog.Write("reload sweep: " + ex.Message); } catch { } } };
	}

	private static void RestoreState()
	{
		try
		{
			Ped p = Game.Player.Character;
			if (p != null && p.Exists())
			{
				if (p.IsPositionFrozen) p.IsPositionFrozen = false;
				Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, true, 0);
			}
		}
		catch { }
		try { Function.Call(Hash.CLEAR_FOCUS); } catch { }
		try { Function.Call(Hash.BUSYSPINNER_OFF); } catch { }
		try { if (Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT) || Function.Call<bool>(Hash.IS_SCREEN_FADING_OUT)) Function.Call(Hash.DO_SCREEN_FADE_IN, 300); } catch { }
		try
		{
			Function.Call(Hash.SET_MAX_WANTED_LEVEL, 5);
			Function.Call(Hash.SET_CREATE_RANDOM_COPS, true);
			Function.Call(Hash.SET_CREATE_RANDOM_COPS_NOT_ON_SCENARIOS, true);
			Function.Call(Hash.SET_CREATE_RANDOM_COPS_ON_SCENARIOS, true);
		}
		catch { }
	}

	private static void Sweep()
	{
		int blips = 0, peds = 0, vehs = 0, props = 0;
		foreach (int h in BlipReg.Handles)
		{
			try
			{
				if (!Function.Call<bool>(Hash.DOES_BLIP_EXIST, h)) continue;
				Blip b = new Blip(h);
				b.Delete();
				blips++;
			}
			catch { }
		}
		BlipReg.Handles.Clear();

		try { if (Function.Call<bool>(Hash.GET_MISSION_FLAG)) { GssiLog.Write("reload sweep: идёт миссия игры — убраны только значки (" + blips + ")"); return; } } catch { }

		RestoreState();
		Ped me = Game.Player.Character;
		Vehicle mine = null, last = null;
		try { mine = me.CurrentVehicle; last = me.LastVehicle; } catch { }
		foreach (Ped p in World.GetAllPeds())
		{
			try
			{
				if (p == null || !p.Exists() || p == me || p.IsPlayer || !p.IsPersistent) continue;
				if (mine != null && p.IsInVehicle(mine)) continue;
				p.Delete(); peds++;
			}
			catch { }
		}
		foreach (Vehicle v in World.GetAllVehicles())
		{
			try
			{
				if (v == null || !v.Exists() || !v.IsPersistent) continue;
				if ((mine != null && v == mine) || (last != null && v == last)) continue;
				v.Delete(); vehs++;
			}
			catch { }
		}
		foreach (Prop o in World.GetAllProps())
		{
			try
			{
				if (o == null || !o.Exists() || !o.IsPersistent) continue;
				if (o.IsAttachedTo(me)) continue;
				o.Delete(); props++;
			}
			catch { }
		}
		GssiLog.Write("reload sweep: при выгрузке убрано значков " + blips + ", людей " + peds + ", машин " + vehs + ", предметов " + props);
	}
}
