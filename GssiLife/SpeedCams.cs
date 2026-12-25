using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public class SpeedCamsScript : Script
{
	private sealed class Cam
	{
		public Vector3 Anchor;
		public int Limit;
		public bool Snapped, Dead;
		public Vector3 Pos;
		public int LastFine, NextSnap;
		public string Name;
	}

	private readonly List<Cam> cams = new List<Cam>();
	private bool off, wasOff;
	private int offAt, errAt, flashUntil, flashFrom;

	public SpeedCamsScript()
	{

		int n = 0;
		float[][] spots =
		{
			new float[] { -524.26f, -1776.36f, 21.34f, 90 },
			new float[] { 262.11f, -584.34f, 43.04f, 90 },
			new float[] { 2506.07f, 4145.24f, 38.11f, 90 },
			new float[] { -113.00f, 6265.50f, 30.88f, 90 },
			new float[] { 1258.20f, 789.42f, 104.22f, 90 },
			new float[] { 981.00f, 407.42f, 92.24f, 90 },
			new float[] { 1584.93f, -993.46f, 59.39f, 130 },
			new float[] { 2442.20f, -134.60f, 59.39f, 130 },
			new float[] { 2871.80f, 3540.58f, 53.09f, 130 },
			new float[] { 2636.50f, 474.12f, 95.53f, 130 },
			new float[] { 2173.89f, 2736.88f, 46.89f, 130 },
			new float[] { 1551.86f, 6416.44f, 23.96f, 130 },
			new float[] { -900.21f, 5433.85f, 35.95f, 130 },
			new float[] { 2777.27f, 4519.06f, 46.43f, 130 },
			new float[] { 1309.64f, 591.15f, 79.93f, 130 }
		};
		foreach (float[] s in spots) { n++; cams.Add(new Cam { Anchor = new Vector3(s[0], s[1], s[2]), Limit = (int)s[3], Name = (s[3] > 100f ? "шоссе " : "район ") + n }); }
		Tick += OnTick;
		Aborted += (s, e) => { };
		Interval = 0;
	}

	private static string Dir => GssiLog.Dir;

	private void TrySnap(Cam c, Vector3 me)
	{
		if (c.Snapped || c.Dead || Game.GameTime < c.NextSnap) return;
		if (c.Anchor.DistanceTo(me) > 350f) return;
		c.NextSnap = Game.GameTime + 5000;
		OutputArgument o = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE, c.Anchor.X, c.Anchor.Y, c.Anchor.Z, o, 1, 3f, 0f)) return;
		Vector3 n = o.GetResult<Vector3>();
		if (n.DistanceTo(c.Anchor) > 90f)
		{
			c.Dead = true;
			GssiLog.Write("speed cam: " + c.Name + " — дорога далеко от опорной точки, камеры нет");
			return;
		}
		c.Pos = n;
		c.Snapped = true;
		GssiLog.Write("speed cam: " + c.Name + " стоит у узла " + n.X.ToString("0", CultureInfo.InvariantCulture) + ", " + n.Y.ToString("0", CultureInfo.InvariantCulture) + ", лимит " + c.Limit);
	}

	private void OnTick(object sender, EventArgs e)
	{
		int now = Game.GameTime;
		try
		{
			if (now >= offAt)
			{
				offAt = now + 5000;
				off = Dir != null && File.Exists(Path.Combine(Dir, "speedcams-off.txt"));
				if (off != wasOff) { wasOff = off; GssiLog.Write("speed cam: " + (off ? "выключено файлом speedcams-off.txt" : "включено")); }
			}
			if (now < flashUntil)
			{
				float k = (flashUntil - now) / (float)(flashUntil - flashFrom);
				Function.Call(Hash.DRAW_RECT, 0.5f, 0.5f, 1f, 1f, 255, 255, 255, (int)(210 * k), false);
			}
			if (off || Game.IsLoading) return;
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || me.IsDead || !me.IsInVehicle()) return;
			Vehicle v = me.CurrentVehicle;
			if (v == null || !v.Exists() || v.Driver != me) return;
			VehicleClass cls = v.ClassType;
			if (cls == VehicleClass.Boats || cls == VehicleClass.Planes || cls == VehicleClass.Helicopters || cls == VehicleClass.Trains || cls == VehicleClass.Cycles) return;

			Vector3 p = me.Position;
			foreach (Cam c in cams)
			{
				if (c.Dead) continue;
				if (!c.Snapped) { TrySnap(c, p); continue; }
				if (c.Pos.DistanceToSquared(p) > 22f * 22f) continue;
				if (now - c.LastFine < 30000) continue;
				int kmh = (int)Math.Round(v.Speed * 3.6f);
				if (kmh < c.Limit + 10) continue;
				if (Game.Player.WantedLevel > 0 || Function.Call<bool>(Hash.GET_MISSION_FLAG) || StreetRaces.Active) continue;
				if (v.IsSirenActive) continue;
				c.LastFine = now;
				int over = kmh - c.Limit;
				int fine = Math.Min(2000, 150 + over * 15);
				fine = (int)Math.Min((long)fine, Math.Max(0L, GssiEconomy.Money));
				GssiEconomy.Money -= fine;
				flashFrom = now; flashUntil = now + 260;
				try { Audio.PlaySoundFrontend("Camera_Shoot", "Phone_SoundSet_Default"); } catch { }
				GTA.UI.Notification.PostTicker("~r~Камера:~s~ " + kmh + " км/ч при лимите " + c.Limit + ". Штраф $" + fine.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ") + ".", false);
				GssiLog.Write("speed cam: " + c.Name + " " + kmh + "/" + c.Limit + " штраф $" + fine);
			}
		}
		catch (Exception ex)
		{
			if (now >= errAt) { errAt = now + 30000; GssiLog.Write("speed cam: ошибка " + ex.Message); }
		}
	}
}
