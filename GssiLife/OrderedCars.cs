using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;

namespace GssiLife;

internal static class OrderedCars
{
	internal const float Far = 120f;
	internal static readonly List<Vehicle> Cars = new List<Vehicle>();

	internal static void Track(Vehicle v)
	{
		if (v == null || !v.Exists()) return;
		v.IsPersistent = true;
		Cars.Add(v);
		GssiLog.Write("ordered cars: машина принята под присмотр, всего " + Cars.Count);
	}
}

public class OrderedCarsScript : Script
{
	private int nextAt;

	public OrderedCarsScript()
	{
		Tick += OnTick;
		Aborted += (s, e) =>
		{
			foreach (Vehicle v in OrderedCars.Cars) { try { if (v != null && v.Exists()) { v.AttachedBlip?.Delete(); v.MarkAsNoLongerNeeded(); } } catch { } }
			OrderedCars.Cars.Clear();
		};
		Interval = 0;
	}

	private void OnTick(object sender, EventArgs e)
	{
		int now = Game.GameTime;
		if (now < nextAt) return;
		nextAt = now + 1000;
		try
		{
			if (OrderedCars.Cars.Count == 0 || Game.IsLoading) return;
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists()) return;
			for (int i = OrderedCars.Cars.Count - 1; i >= 0; i--)
			{
				Vehicle v = OrderedCars.Cars[i];
				if (v == null || !v.Exists()) { OrderedCars.Cars.RemoveAt(i); continue; }
				if (me.IsInVehicle(v)) continue;
				float d = v.Position.DistanceTo(me.Position);
				if (d < OrderedCars.Far && !(v.IsDead && d > 60f)) continue;
				try { v.AttachedBlip?.Delete(); } catch { }
				bool empty = Function.Call<bool>(Hash.IS_VEHICLE_SEAT_FREE, v.Handle, -1, false);
				if (empty) v.Delete(); else v.MarkAsNoLongerNeeded();
				OrderedCars.Cars.RemoveAt(i);
				GssiLog.Write("ordered cars: заказанная машина убрана (" + d.ToString("0") + " м от игрока), осталось " + OrderedCars.Cars.Count);
			}
		}
		catch (Exception ex) { GssiLog.Write("ordered cars: ошибка " + ex.Message); nextAt = now + 30000; }
	}
}
