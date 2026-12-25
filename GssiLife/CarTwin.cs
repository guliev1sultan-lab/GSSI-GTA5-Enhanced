using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;

namespace GssiLife;

public class CarTwinScript : Script
{
	private int nextAt, logAt, removed;

	public CarTwinScript()
	{
		Tick += OnTick;
		Interval = 0;
	}

	private static string Plate(Vehicle v)
	{
		try { return (Function.Call<string>(Hash.GET_VEHICLE_NUMBER_PLATE_TEXT, v.Handle) ?? "").Trim().ToUpperInvariant(); } catch { return ""; }
	}

	private void OnTick(object sender, EventArgs e)
	{
		int now = Game.GameTime;
		if (now < nextAt) return;
		nextAt = now + 1000;
		try
		{
			if (Game.IsLoading || Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT)) return;
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || me.IsDead) return;
			Vehicle mine = me.IsInVehicle() ? me.CurrentVehicle : Game.Player.LastVehicle;
			if (mine == null || !mine.Exists() || mine.IsDead) return;
			if (me.IsInVehicle() && mine.Driver != me) return;

			string plate = Plate(mine);
			if (plate.Length < 4) return;
			int model = mine.Model.Hash;
			foreach (Vehicle v in World.GetAllVehicles())
			{
				if (v == null || !v.Exists() || v.Handle == mine.Handle || v.Model.Hash != model) continue;
				if (!Function.Call<bool>(Hash.IS_ENTITY_A_MISSION_ENTITY, v.Handle)) continue;
				if (Plate(v) != plate) continue;
				if (!Function.Call<bool>(Hash.IS_VEHICLE_SEAT_FREE, v.Handle, -1, false) || Function.Call<int>(Hash.GET_VEHICLE_NUMBER_OF_PASSENGERS, v.Handle) > 0) continue;
				float d = v.Position.DistanceTo(mine.Position);
				v.IsPersistent = true;
				v.Delete();
				removed++;
				if (now >= logAt)
				{
					logAt = now + 5000;
					GssiLog.Write("car twin: убран двойник машины " + plate + " (" + d.ToString("0") + " м от настоящей), всего убрано " + removed);
				}
			}
		}
		catch (Exception ex)
		{
			if (now >= logAt) { logAt = now + 30000; GssiLog.Write("car twin: ошибка " + ex.Message); }
		}
	}
}
