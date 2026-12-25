using System;
using System.Globalization;
using GTA;
using GTA.Math;
using GTA.Native;
using System.Windows.Forms;

namespace GssiLife;

internal static class SalvageLiftCars
{

	private static readonly Vector3[] CarSpots = { new Vector3(1089.74f, -2271.0f, -49.6f), new Vector3(1082.21f, -2271.0f, -49.6f) };
	private static readonly Vehicle[] cars = new Vehicle[2];
	private static readonly int[] shown = new int[2];

	internal static void SetModel(PlayerState s, BusinessState b, int lift, int modelHash)
	{
		s.Data[b.Id + ".lift" + lift + ".model"] = modelHash.ToString(CultureInfo.InvariantCulture);
	}

	private static bool keyWas;

	private static int logAt;

	private static readonly Vector3?[] found = new Vector3?[2];
	private static readonly float[] foundHd = new float[2];
	private static int scanAt;

	private static void Scan()
	{
		if (Game.GameTime < scanAt) return;
		scanAt = Game.GameTime + 10000;
		var used = new System.Collections.Generic.List<int>();
		for (int i = 0; i < 2; i++)
		{
			if (found[i].HasValue) continue;
			Prop best = null; float bd = 9f;
			foreach (Prop pr in World.GetNearbyProps(CarSpots[i], 9f))
			{
				if (pr == null || !pr.Exists() || used.Contains(pr.Handle)) continue;
				Vector3 mn, mx;
				pr.Model.GetDimensions(out mn, out mx);
				float lx = mx.X - mn.X, ly = mx.Y - mn.Y, lz = mx.Z - mn.Z;
				float len = Math.Max(lx, ly), wid = Math.Min(lx, ly);
				if (len < 3f || len > 7.5f || wid < 0.3f || lz > 3f) continue;
				float d = pr.Position.DistanceTo(CarSpots[i]);
				if (d < bd) { bd = d; best = pr; }
			}
			if (best != null)
			{
				used.Add(best.Handle);
				Vector3 mn, mx;
				best.Model.GetDimensions(out mn, out mx);
				bool alongY = (mx.Y - mn.Y) >= (mx.X - mn.X);
				found[i] = best.Position;
				foundHd[i] = best.Heading + (alongY ? 0f : 90f);
				GssiLog.Write("salvage lift " + (i + 1) + ": platform model " + best.Model.Hash + " at " + best.Position + " h " + best.Heading.ToString("0") + " dims " + (mx - mn));
			}
		}
	}

	private static bool Spot(PlayerState s, int i, out Vector3 pos, out float heading)
	{
		pos = CarSpots[i]; heading = 0f;
		if (!s.Data.TryGetValue("salvage.liftpos." + i, out string v))
		{
			if (found[i].HasValue) { pos = found[i].Value; heading = foundHd[i]; return true; }
			return false;
		}
		string[] p = v.Split(';');
		if (p.Length < 4) return false;
		pos = new Vector3(F(p[0]), F(p[1]), F(p[2]));
		heading = F(p[3]);
		return true;
	}

	private static float F(string x) => float.Parse(x, CultureInfo.InvariantCulture);
	private static string S(float x) => x.ToString("0.00", CultureInfo.InvariantCulture);

	internal static void Tick(PlayerState s, BusinessState b, bool staff)
	{
		Ped me = Game.Player.Character;

		if (false && Game.GameTime > logAt) { logAt = Game.GameTime + 3000; GssiLog.Write("salvage pos " + me.Position.X.ToString("0.00", CultureInfo.InvariantCulture) + " " + me.Position.Y.ToString("0.00", CultureInfo.InvariantCulture) + " " + me.Position.Z.ToString("0.00", CultureInfo.InvariantCulture) + " h " + me.Heading.ToString("0")); }
		bool had0 = found[0].HasValue, had1 = found[1].HasValue;

		if (!had0 && found[0].HasValue) Remove(0);
		if (!had1 && found[1].HasValue) Remove(1);

		bool k = Game.IsKeyPressed(Keys.ControlKey) && Game.IsKeyPressed(Keys.NumPad8);
		if (k && !keyWas)
		{
			Spot(s, 0, out Vector3 a, out _); Spot(s, 1, out Vector3 c, out _);
			int li = me.Position.DistanceTo(a) <= me.Position.DistanceTo(c) ? 0 : 1;
			Vector3 at = me.Position;
			s.Data["salvage.liftpos." + li] = S(at.X) + ";" + S(at.Y) + ";" + S(at.Z - 0.6f) + ";" + S(me.Heading);
			Remove(li);
			GTA.UI.Screen.ShowSubtitle("Подъёмник " + (li + 1) + ": машина будет стоять здесь", 3000);
		}
		keyWas = k;
		for (int i = 0; i < 2; i++)
		{
			string key = b.Id + ".lift" + i;
			if (!s.Data.TryGetValue(key, out string v))
			{

				if (s.Data.ContainsKey(key + ".done")) v = "0:0";
				else
				{
					Remove(i);
					s.Data.Remove(key + ".model");
					continue;
				}
			}
			string[] p = v.Split(':');
			if (p.Length < 2 || !int.TryParse(p[0], out int left)) continue;
			int total = staff ? 1440000 : 2880000;
			float prog = Math.Max(0f, Math.Min(1f, 1f - left / (float)total));
			if (cars[i] == null || !cars[i].Exists())
			{
				int hash = s.Data.TryGetValue(key + ".model", out string m) && int.TryParse(m, out int h) ? h : Game.GenerateHash("emperor2");
				Model model = new Model(hash);
				if (!model.IsInCdImage || !model.Request(3000)) model = new Model("emperor2");
				if (!model.Request(3000)) continue;
				Spot(s, i, out Vector3 at, out float hd);
				cars[i] = World.CreateVehicle(model, at, hd);
				if (cars[i] != null) { cars[i].PositionNoOffset = at + new Vector3(0f, 0f, 0.6f); cars[i].Heading = hd; Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, cars[i], 5f); }
				model.MarkAsNoLongerNeeded();
				if (cars[i] == null) continue;
				cars[i].IsPositionFrozen = true;
				cars[i].IsInvincible = true;

				Function.Call(Hash.SET_ENTITY_COLLISION, cars[i], false, false);
				cars[i].LockStatus = VehicleLockStatus.CannotEnter;
				Function.Call(Hash.SET_VEHICLE_DIRT_LEVEL, cars[i], 12f);
				shown[i] = 0;
			}

			int stage = (int)(prog * 8f);
			while (shown[i] < stage)
			{
				int st = shown[i]++;
				Vehicle c = cars[i];
				switch (st)
				{
					case 0: Function.Call(Hash.SET_VEHICLE_DOOR_BROKEN, c, 4, true); break;
					case 1: Function.Call(Hash.SET_VEHICLE_DOOR_BROKEN, c, 5, true); break;
					case 2: Function.Call(Hash.SET_VEHICLE_DOOR_BROKEN, c, 0, true); Function.Call(Hash.SET_VEHICLE_DOOR_BROKEN, c, 1, true); break;
					case 3: Function.Call(Hash.SET_VEHICLE_DOOR_BROKEN, c, 2, true); Function.Call(Hash.SET_VEHICLE_DOOR_BROKEN, c, 3, true); break;
					case 4: Function.Call(Hash.SET_VEHICLE_TYRE_BURST, c, 0, true, 1000f); Function.Call(Hash.SET_VEHICLE_TYRE_BURST, c, 1, true, 1000f); break;
					case 5: Function.Call(Hash.SET_VEHICLE_TYRE_BURST, c, 4, true, 1000f); Function.Call(Hash.SET_VEHICLE_TYRE_BURST, c, 5, true, 1000f); break;
					case 6: Function.Call(Hash.SMASH_VEHICLE_WINDOW, c, 6); Function.Call(Hash.SMASH_VEHICLE_WINDOW, c, 7); break;
					default: break;
				}
			}
			Spot(s, i, out Vector3 near, out _);
			if (me.Position.DistanceTo(near) < 5f)
			{
				int sec = Math.Max(0, left / 1000);
				GTA.UI.Screen.ShowSubtitle(left <= 0 ? "Подъёмник " + (i + 1) + ": машина разобрана, выручка получена" : "Подъёмник " + (i + 1) + ": разборка " + (int)(prog * 100) + "%, осталось " + sec / 60 + ":" + (sec % 60).ToString("00") + (staff ? " (персонал)" : ""), 200);
			}
		}
	}

	private static void Remove(int i)
	{
		if (cars[i] != null && cars[i].Exists()) cars[i].Delete();
		cars[i] = null;
		shown[i] = 0;
	}

	internal static void Clear()
	{
		Remove(0);
		Remove(1);
	}
}
