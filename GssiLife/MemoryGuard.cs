using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public sealed class MemoryGuard : Script
{
	private sealed class Bought
	{
		public Vehicle V;
		public bool Used;
	}

	private static readonly List<Bought> bought = new List<Bought>();
	private const int KeepBought = 3;
	private const float BoughtFar = 1500f;
	private const float OldBoughtFar = 300f;

	private int nextPins;
	private int nextLog;
	private int nextOrphans;

	private static HashSet<int> orphanPeds;
	private static HashSet<int> orphanVehs;
	private static HashSet<int> ambientModels;
	private const float OrphanFar = 500f;

	public MemoryGuard()
	{
		Interval = 1000;
		Tick += OnTick;
		try { Snapshot(); } catch (Exception ex) { GssiLog.Write("mem: orphan snapshot " + ex.Message); }
	}

	internal static void TrackBought(Vehicle v)
	{
		if (v != null && v.Exists()) bought.Add(new Bought { V = v });
	}

	private void OnTick(object sender, EventArgs e)
	{
		int now = Game.GameTime;
		if (now >= nextPins)
		{
			nextPins = now + 5000;
			try { BusinessKit.ReleaseFarPins(); } catch (Exception ex) { GssiLog.Write("mem: pins " + ex.Message); }
			try { TickBought(); } catch (Exception ex) { GssiLog.Write("mem: bought " + ex.Message); }
		}
		if (orphanPeds == null)
		{
			try { Snapshot(); } catch (Exception ex) { GssiLog.Write("mem: orphan snapshot " + ex.Message); orphanPeds = new HashSet<int>(); orphanVehs = new HashSet<int>(); }
		}
		if (now >= nextOrphans)
		{
			nextOrphans = now + 30000;
			try { SweepOrphans(); } catch (Exception ex) { GssiLog.Write("mem: orphans " + ex.Message); }
		}
		if (now >= nextLog)
		{
			if (nextLog != 0) { try { LogNow(); } catch (Exception ex) { GssiLog.Write("mem: log " + ex.Message); } }
			nextLog = now + 60000;
		}
	}

	private static void TickBought()
	{
		if (bought.Count == 0) return;
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;
		Vector3 pos = me.Position;
		for (int i = bought.Count - 1; i >= 0; i--)
		{
			Bought b = bought[i];
			if (b.V == null || !b.V.Exists()) { bought.RemoveAt(i); continue; }
			bool mine = me.IsInVehicle(b.V);
			if (mine) { b.Used = true; continue; }
			float d = b.V.Position.DistanceTo(pos);
			bool old = i < bought.Count - KeepBought;
			if (b.V.IsDead || (b.Used && d > BoughtFar) || (old && d > OldBoughtFar))
			{
				Release(b.V);
				GssiLog.Write("mem: bought vehicle " + b.V.Model.Hash + " released (" + (b.V.IsDead ? "dead" : old ? "old" : "left far") + ", " + (int)d + " m)");
				bought.RemoveAt(i);
			}
		}
	}

	private static void Release(Vehicle v)
	{
		try
		{
			Blip bl = v.AttachedBlip;
			if (bl != null && bl.Exists()) bl.Delete();
		}
		catch { }
		v.IsPersistent = false;
		v.MarkAsNoLongerNeeded();
	}

	private static void Snapshot()
	{
		if (orphanPeds != null) return;
		HashSet<int> amb = new HashSet<int>();
		foreach (PedHash h in Enum.GetValues(typeof(PedHash)))
		{
			string n = h.ToString();
			int k = n.Length;
			if (k > 3 && n[k - 3] == 'A' && (n[k - 2] == 'M' || n[k - 2] == 'F') && (n[k - 1] == 'Y' || n[k - 1] == 'M' || n[k - 1] == 'O'))
			{
				amb.Add((int)h);
			}
		}
		HashSet<int> peds = new HashSet<int>();
		HashSet<int> vehs = new HashSet<int>();
		Ped me = Game.Player.Character;
		foreach (Ped p in World.GetAllPeds())
		{
			if (p != null && p.Exists() && p != me && p.IsPersistent && amb.Contains(p.Model.Hash)) peds.Add(p.Handle);
		}
		foreach (Vehicle v in World.GetAllVehicles())
		{
			if (v != null && v.Exists() && v.IsPersistent) vehs.Add(v.Handle);
		}
		ambientModels = amb;
		orphanVehs = vehs;
		orphanPeds = peds;
		GssiLog.Write("mem: orphan snapshot - persistent from previous run: ambient peds " + peds.Count + ", vehicles " + vehs.Count + " (ambient models " + amb.Count + ")");
	}

	private static bool HasBlip(Entity e)
	{
		try
		{
			Blip b = e.AttachedBlip;
			return b != null && b.Exists();
		}
		catch { return false; }
	}

	private static bool SafeAmbient(Ped p, Ped me, int myGroup)
	{
		if (p == null || !p.Exists() || p == me || p.IsPlayer) return false;
		if (!ambientModels.Contains(p.Model.Hash) || HasBlip(p)) return false;
		if (Function.Call<bool>(Hash.IS_PED_GROUP_MEMBER, p.Handle, myGroup)) return false;
		return true;
	}

	private static void SweepOrphans()
	{
		if (orphanPeds == null || ambientModels == null || (orphanPeds.Count == 0 && orphanVehs.Count == 0)) return;
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists() || me.IsDead) return;
		Vector3 pos = me.Position;
		int myGroup = Function.Call<int>(Hash.GET_PED_GROUP_INDEX, me.Handle);
		Vehicle mine = me.CurrentVehicle, last = me.LastVehicle;
		int relV = 0, relP = 0;
		foreach (Vehicle v in World.GetAllVehicles())
		{
			if (v == null || !v.Exists() || !orphanVehs.Contains(v.Handle)) continue;
			if (!v.IsPersistent) { orphanVehs.Remove(v.Handle); continue; }
			if (v == mine || v == last || HasBlip(v) || v.Position.DistanceTo(pos) <= OrphanFar) continue;
			Ped d = v.Driver;
			if (d == null || !d.Exists() || !SafeAmbient(d, me, myGroup)) continue;
			Ped[] occ = v.Occupants;
			bool ok = true;
			foreach (Ped o in occ)
			{
				if (o != null && o.Exists() && !SafeAmbient(o, me, myGroup)) { ok = false; break; }
			}
			if (!ok) continue;
			foreach (Ped o in occ)
			{
				if (o != null && o.Exists() && o.IsPersistent) { orphanPeds.Remove(o.Handle); o.MarkAsNoLongerNeeded(); relP++; }
			}
			orphanVehs.Remove(v.Handle);
			v.MarkAsNoLongerNeeded();
			relV++;
		}
		foreach (Ped p in World.GetAllPeds())
		{
			if (p == null || !p.Exists() || !orphanPeds.Contains(p.Handle)) continue;
			if (!p.IsPersistent) { orphanPeds.Remove(p.Handle); continue; }
			if (p.IsInVehicle() || p.Position.DistanceTo(pos) <= OrphanFar || !SafeAmbient(p, me, myGroup)) continue;
			orphanPeds.Remove(p.Handle);
			p.MarkAsNoLongerNeeded();
			relP++;
		}
		orphanPeds.RemoveWhere(h => !Function.Call<bool>(Hash.DOES_ENTITY_EXIST, h));
		orphanVehs.RemoveWhere(h => !Function.Call<bool>(Hash.DOES_ENTITY_EXIST, h));
		if (relV + relP > 0)
		{
			GssiLog.Write("mem: released orphans of previous run - vehicles " + relV + ", peds " + relP + " (far > " + (int)OrphanFar + " m); left in snapshot: peds " + orphanPeds.Count + ", vehicles " + orphanVehs.Count);
		}
	}

	private static void LogNow()
	{
		Ped me = Game.Player.Character;
		Vector3 pos = (me != null && me.Exists()) ? me.Position : Vector3.Zero;
		int peds = 0, farPeds = 0, vehs = 0, farVehs = 0, props = 0;
		Dictionary<int, int> farModels = new Dictionary<int, int>();
		foreach (Ped p in World.GetAllPeds())
		{
			if (p == null || !p.Exists() || p == me || !p.IsPersistent) continue;
			peds++;
			if (p.Position.DistanceTo(pos) > 500f) { farPeds++; Count(farModels, p.Model.Hash); }
		}
		foreach (Vehicle v in World.GetAllVehicles())
		{
			if (v == null || !v.Exists() || !v.IsPersistent) continue;
			vehs++;
			if (v.Position.DistanceTo(pos) > 500f) { farVehs++; Count(farModels, v.Model.Hash); }
		}
		foreach (Prop o in World.GetAllProps())
		{
			if (o != null && o.Exists() && o.IsPersistent) props++;
		}
		string line = "mem: pinned " + BusinessKit.PinnedCount + ", ipl " + BusinessKit.NearIplsOn
			+ ", persistent peds " + peds + " vehicles " + vehs + " props " + props
			+ " (far >500 m: peds " + farPeds + " vehicles " + farVehs + "), bought " + bought.Count;
		if (farPeds + farVehs >= 15)
		{

			line += "; far top: " + string.Join(", ", farModels.OrderByDescending(kv => kv.Value).Take(5).Select(kv => kv.Key + "x" + kv.Value));
		}
		GssiLog.Write(line);
	}

	private static void Count(Dictionary<int, int> d, int key)
	{
		d.TryGetValue(key, out int n);
		d[key] = n + 1;
	}
}
