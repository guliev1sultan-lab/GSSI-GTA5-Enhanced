using System;
using System.Globalization;
using System.Reflection;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal static class ClubhouseHarmony
{
	internal const int Loc = 13;
	internal const float Reach = 1.5f, Away = 2.5f;
	private const int LockMs = 3000;

	internal static readonly Vector3 Door = new Vector3(291.87f, 2652.5f, 43.65f);

	private static bool enterArmed = true, exitArmed = true, zDone;
	private static int lockUntil, nextTick, zTries, zNext;

	private static float Flat(Vector3 a, Vector3 b)
	{
		float dx = a.X - b.X, dy = a.Y - b.Y;
		return (float)Math.Sqrt(dx * dx + dy * dy);
	}

	internal static bool Enter(int num, Ped p, Vector3 door)
	{
		if (num != Loc || p == null || !p.Exists() || p.IsDead) return false;
		int now = Game.GameTime;
		float d = Flat(p.Position, door);
		if (d > Away && now >= lockUntil) enterArmed = true;
		if (!enterArmed || now < lockUntil || p.IsInVehicle()) return false;
		if (d > Reach || Math.Abs(p.Position.Z - door.Z) > 3f) return false;
		enterArmed = false;
		exitArmed = false;
		lockUntil = now + LockMs;
		GssiLog.Write("clubhouse harmony: автовход у двери");
		return true;
	}

	internal static bool Exit(int interiorLocation, Ped p, Vector3 interiorDoor)
	{
		if (interiorLocation != Loc || p == null || !p.Exists() || p.IsDead) return false;
		int now = Game.GameTime;
		float d = p.Position.DistanceTo(interiorDoor);
		if (d > Away && now >= lockUntil) exitArmed = true;
		if (!exitArmed || now < lockUntil || p.IsInVehicle()) return false;
		if (d > Reach) return false;
		exitArmed = false;
		enterArmed = false;
		lockUntil = now + LockMs;
		GssiLog.Write("clubhouse harmony: автовыход у двери");
		return true;
	}

	internal static void Tick()
	{
		int now = Game.GameTime;
		if (zDone || now < nextTick) return;
		nextTick = now + 1000;
		try
		{
			if (ClubhouseCatalog.Addresses.Length <= Loc) return;
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists()) return;
			ClubhouseCatalog.Address a = ClubhouseCatalog.Addresses[Loc];
			if (Flat(me.Position, a.Entrance) > 120f || now < zNext) return;
			zNext = now + 1500;
			zTries++;
			OutputArgument gz = new OutputArgument();
			float probe = me.Position.Z + 2f;
			if (!Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, a.Entrance.X, a.Entrance.Y, probe + 30f, gz, false, false))
			{
				if (zTries > 20) { zDone = true; GssiLog.Write("clubhouse harmony: земля у двери не загрузилась"); }
				return;
			}
			float z = gz.GetResult<float>();
			zDone = true;
			if (Math.Abs(z + 1f - a.Entrance.Z) < 1.5f) { GssiLog.Write("clubhouse harmony: высота двери верна " + a.Entrance.Z.ToString("0.0", CultureInfo.InvariantCulture)); return; }
			FieldInfo fi = typeof(ClubhouseCatalog.Address).GetField("Entrance", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (fi == null) return;
			Vector3 e = a.Entrance;
			fi.SetValue(a, new Vector3(e.X, e.Y, z + 1f));
			EntranceBook.Entry en = EntranceBook.Find("mc_clubhouse", Loc);
			if (en != null && !en.Edited) { en.Pos = new Vector3(e.X, e.Y, z + 1f); en.Default = en.Pos; en.GroundZ = float.NaN; }
			GssiLog.Write("clubhouse harmony: высота двери " + e.Z.ToString("0.0", CultureInfo.InvariantCulture) + " -> " + (z + 1f).ToString("0.0", CultureInfo.InvariantCulture));
		}
		catch (Exception ex) { GssiLog.Write("clubhouse harmony tick: " + ex.Message); nextTick = now + 10000; }
	}
}
