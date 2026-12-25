using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public sealed class WantedGuard : Script
{
	private const string ScriptName = "restrictedareas";
	private const string MovedKey = "hangar.boughtMoved";

	private int lastLevel;
	private int nextStop;
	private bool stoppedLogged;
	private bool moveDone;
	private int moveAt;

	public WantedGuard()
	{
		Interval = 1000;
		Tick += OnTick;
	}

	private void OnTick(object sender, EventArgs e)
	{
		int now = Game.GameTime;
		try { WatchWanted(); } catch (Exception ex) { GssiLog.Write("wanted guard: watch " + ex.Message); }
		PlayerState s = GssiLifeScript.Instance?.StateForMenu;
		if (s == null) return;
		if (now >= nextStop)
		{
			nextStop = now + 3000;
			try { StopRestrictedAreas(s); } catch (Exception ex) { GssiLog.Write("wanted guard: stop " + ex.Message); }
		}
		if (!moveDone)
		{
			if (moveAt == 0) moveAt = now + 20000;
			else if (now >= moveAt)
			{
				try { MoveBought(s); } catch (Exception ex) { GssiLog.Write("wanted guard: move " + ex.Message); moveDone = true; }
			}
		}
	}

	private void StopRestrictedAreas(PlayerState s)
	{
		if (!SiteCarsWindow.HasHangar(s)) return;
		int hash = Game.GenerateHash(ScriptName);
		if (Function.Call<int>(Hash.GET_NUMBER_OF_THREADS_RUNNING_THE_SCRIPT_WITH_THIS_HASH, hash) <= 0) return;
		Function.Call(Hash.TERMINATE_ALL_SCRIPTS_WITH_THIS_NAME, ScriptName);
		if (!stoppedLogged)
		{
			stoppedLogged = true;
			GssiLog.Write("wanted guard: stopped " + ScriptName + " (hangar owner: LSIA / Zancudo are not restricted areas, as online)");
		}
	}

	private void WatchWanted()
	{
		Player p = Game.Player;
		int level = p.WantedLevel;
		if (level > lastLevel)
		{
			Ped me = p.Character;
			Vector3 pos = me.Position;
			string zone = Function.Call<string>(Hash.GET_NAME_OF_ZONE, pos.X, pos.Y, pos.Z);
			string veh = "on foot";
			if (me.IsInVehicle() && me.CurrentVehicle != null) veh = "in " + me.CurrentVehicle.Model.Hash + (me.CurrentVehicle.IsStolen ? " (stolen)" : "");
			int ago = BusinessKit.LastActionAt == 0 ? -1 : (Game.GameTime - BusinessKit.LastActionAt) / 1000;
			bool ra = Function.Call<int>(Hash.GET_NUMBER_OF_THREADS_RUNNING_THE_SCRIPT_WITH_THIS_HASH, Game.GenerateHash(ScriptName)) > 0;
			GssiLog.Write("wanted: " + lastLevel + " -> " + level + " at " + pos + ", zone " + zone + ", " + veh
				+ ", restrictedareas " + (ra ? "running" : "stopped") + ", last mod action " + BusinessKit.LastAction + " (" + ago + " s ago)");
		}
		lastLevel = level;
	}

	private void MoveBought(PlayerState s)
	{
		if (!SiteCarsWindow.HasHangar(s)) return;
		moveDone = true;
		if (s.Data.ContainsKey(MovedKey)) return;
		s.Data[MovedKey] = "1";
		Vector3 spot = new Vector3(-1275f, -3385f, 13.94f);
		int moved = 0;
		foreach (Vehicle v in World.GetNearbyVehicles(spot, 80f))
		{
			if (v == null || !v.Exists() || !v.IsPersistent) continue;
			if (!(v.Model.IsPlane || v.Model.IsHelicopter)) continue;
			string plate = v.Mods.LicensePlate ?? "";
			if (!plate.StartsWith("GSSI")) continue;
			if (Game.Player.Character.IsInVehicle(v)) continue;
			string where = SiteCarsWindow.ParkInHangar(s, v);
			if (where == null) { GssiLog.Write("wanted guard: hangar full, bought aircraft left at LSIA"); break; }
			Blip bl = v.AttachedBlip;
			if (bl != null && bl.Exists()) bl.Delete();
			v.Delete();
			moved++;
			GssiLog.Write("wanted guard: bought aircraft moved to hangar (" + where + ")");
		}
		if (moved > 0) GssiLifeScript.Instance?.SaveNow();
		else GssiLog.Write("wanted guard: no bought aircraft found at LSIA (nothing to move)");
	}
}
