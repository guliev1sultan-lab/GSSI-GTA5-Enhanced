using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal static class CeoCashFloor
{
	private const long MaxStageMoney = 20000000L;
	private const long PerPile = 2500000L;
	private const int MaxPiles = 36;
	private static readonly string[] Models = { "bkr_prop_bkr_cashpile_01", "prop_cash_pile_01", "hei_prop_heist_cash_pile", "ex_prop_exec_cashpile" };
	private static readonly List<Prop> props = new List<Prop>();
	private static int nextCheck;
	private static int builtCount = -1;
	private static int builtInterior;

	internal static int WantedPiles()
	{
		long extra = BusinessBank.CeoSafe - MaxStageMoney;
		if (extra <= 0) return 0;
		return (int)Math.Min(MaxPiles, 1 + extra / PerPile);
	}

	internal static void Tick(Ped me, int interior, Vector3 chair, float chairHeading, bool inOffice)
	{
		if (!inOffice || interior == 0) { if (props.Count > 0) Clear(); return; }
		if (Game.GameTime < nextCheck) return;
		nextCheck = Game.GameTime + 2000;
		int want = WantedPiles();
		if (want == builtCount && interior == builtInterior && props.TrueCount() == want) return;
		Clear();
		builtCount = want;
		builtInterior = interior;
		if (want <= 0) return;
		Model model = default;
		bool found = false;
		foreach (string name in Models)
		{
			Model m = new Model(name);
			if (m.IsInCdImage && m.IsValid) { model = m; found = true; break; }
		}
		if (!found) { GssiLog.Write("ceo cash floor: no pile model"); builtCount = -1; return; }
		if (!model.IsLoaded) { model.Request(); builtCount = -1; return; }
		float h = chairHeading * (float)Math.PI / 180f;
		Vector2 fwd = new Vector2(-(float)Math.Sin(h), (float)Math.Cos(h));
		Vector2 right = new Vector2((float)Math.Cos(h), (float)Math.Sin(h));

		var spots = new List<Vector3>();
		for (int row = 0; row < 6 && spots.Count < want; row++)
		{
			for (int c = 0; c < 9 && spots.Count < want; c++)
			{
				float lat = (c - 4) * 1.4f;
				float dmax = -1f;
				for (float d = 2.5f; d <= 14f; d += 0.5f)
				{
					Vector3 p = new Vector3(chair.X + fwd.X * d + right.X * lat, chair.Y + fwd.Y * d + right.Y * lat, chair.Z + 0.5f);
					if (Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, p.X, p.Y, p.Z) == interior) dmax = d; else if (dmax > 0) break;
				}
				if (dmax < 4.5f) continue;
				float dd = dmax - 1.3f - row * 0.8f;
				if (dd < 3.5f) continue;
				float gz = chair.Z;
				OutputArgument oz = new OutputArgument();
				float px = chair.X + fwd.X * dd + right.X * lat, py = chair.Y + fwd.Y * dd + right.Y * lat;
				if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, px, py, chair.Z + 1.0f, oz, false))
				{
					float z = oz.GetResult<float>();
					if (Math.Abs(z - chair.Z) < 0.6f) gz = z;
				}
				spots.Add(new Vector3(px, py, gz));
			}
		}
		int n = 0;
		foreach (Vector3 sp in spots)
		{
			try
			{
				Prop pr = World.CreateProp(model, sp, new Vector3(0f, 0f, (n * 47) % 360), false, false);
				if (pr == null) continue;
				pr.IsPositionFrozen = true;
				pr.IsInvincible = true;
				props.Add(pr);
				n++;
			}
			catch (Exception ex) { GssiLog.Write("ceo cash floor: " + ex.Message); break; }
		}
		GssiLog.Write("ceo cash floor: piles " + n + "/" + want + " (CEO safe $" + BusinessBank.CeoSafe + ")");
	}

	private static int TrueCount(this List<Prop> l)
	{
		int n = 0;
		foreach (Prop p in l) if (p != null && p.Exists()) n++;
		return n;
	}

	internal static void Clear()
	{
		foreach (Prop p in props)
		{
			try { if (p != null && p.Exists()) p.Delete(); } catch { }
		}
		props.Clear();
		builtCount = -1;
	}
}
