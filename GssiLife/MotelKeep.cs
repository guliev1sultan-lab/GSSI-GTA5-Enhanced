using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GssiLife;

public sealed class MotelKeepScript : Script
{
	private static readonly Vector3 Room = new Vector3(1120.548f, 2637.229f, 37.15f);
	private int next, logged;

	public MotelKeepScript()
	{
		Tick += (s, e) => { try { Step(); } catch (Exception ex) { GssiLog.Write("motel keep: " + ex.Message); } };
		Interval = 500;
	}

	private int fresh, readyLogged;

	private void Step()
	{
		if (CityPlaces.IsOff("motel")) return;
		if (Game.IsLoading || Game.GameTime < next) return;
		next = Game.GameTime + 1500;
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists() || me.Position.DistanceTo(Room) > 90f) { if (me != null && me.Exists() && me.Position.DistanceTo(Room) > 250f) fresh = 0; return; }
		int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, Room.X, Room.Y, Room.Z);
		if (id == 0)
		{
			if (logged != -1) { logged = -1; GssiLog.Write("motel keep: помещение комнаты не найдено у " + Room); }
			return;
		}
		bool wasOff = Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, id) || Function.Call<bool>(Hash.IS_INTERIOR_CAPPED, id);
		BusinessKit.EnableOnce(id, Room);
		if (wasOff) { Function.Call(Hash.DISABLE_INTERIOR, id, false); Function.Call(Hash.CAP_INTERIOR, id, false); }
		bool ready = Function.Call<bool>(Hash.IS_INTERIOR_READY, id);
		if (!ready) Function.Call(Hash.PIN_INTERIOR_IN_MEMORY, id);

		if (!ready && fresh != id) { fresh = id; Function.Call(Hash.REFRESH_INTERIOR, id); GssiLog.Write("motel keep: комната id=" + id + " не готова — перезагружена"); }
		if (ready && readyLogged != id) { readyLogged = id; GssiLog.Write("motel keep: комната id=" + id + " готова"); }
		if (logged != id || wasOff)
		{
			logged = id;
			GssiLog.Write("motel keep: комната id=" + id + " была выключена=" + wasOff + " готова=" + ready);
		}
	}
}
