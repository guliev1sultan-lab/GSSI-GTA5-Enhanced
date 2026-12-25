using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Gangs;

public class GssiCouriers
{
	private sealed class Courier
	{
		public string Gang;
		public int FromD, ToD;
		public Vector2 From, To, Pos;
		public int Value;
		public bool Chased;
		public float ChasedUntil;
		public bool Hostile;
		public Blip Blip;
		public Ride Real;
		public float NextCheck;
		public bool Tolled;
		public string Hunter;
		public Ride Chaser;
		public float OnMyTurfSince = -1f;
	}

	public bool TransitOk(string gang)
	{
		if (gang == gw.S.MyGangId) return true;
		if (gw.Ai.FriendlyToPlayer(gang)) return true;
		return gw.S.TransitAllowed != null && gw.S.TransitAllowed.Contains(gang);
	}

	public void SetTransit(string gang, bool allow)
	{
		if (gw.S.TransitAllowed == null) gw.S.TransitAllowed = new List<string>();
		gw.S.TransitAllowed.Remove(gang);
		if (allow) gw.S.TransitAllowed.Add(gang);
		gw.SaveSettings();
	}

	private const float Speed = 14f;
	private const int MaxCouriers = 2;
	private readonly GangWar gw;
	private readonly Random rnd = new Random();
	private readonly List<Courier> list = new List<Courier>();
	private float nextStart = -1f;
	private float last = -1f;

	public GssiCouriers(GangWar gw)
	{
		this.gw = gw;
	}

	public void Tick(Ped player)
	{
		float now = GSSI.Ui.Ui.Time;
		float dt = last < 0f ? 0f : Math.Min(1f, now - last);
		last = now;
		if (nextStart < 0f) nextStart = now + 60f + rnd.Next(60);
		if (now >= nextStart)
		{
			nextStart = now + 120f + rnd.Next(180);
			if (list.Count < MaxCouriers) TryStart();
		}
		foreach (Courier c in list.ToList())
		{
			try { Step(c, player, dt, now); }
			catch (Exception ex) { Log.Write("Courier error: " + ex.Message); Finish(c, null); }
		}
	}

	private void TryStart()
	{

		var gangs = gw.S.Gangs.Where(g => gw.Map.DistrictsOf(g.Id, gw.S).Count >= 2).ToList();
		if (gangs.Count == 0) return;
		Gang gang = (rnd.Next(100) < 35 && gangs.Any(g => g.Id == gw.S.MyGangId) && !list.Any(c => c.Gang == gw.S.MyGangId))
			? gangs.First(g => g.Id == gw.S.MyGangId)
			: gangs[rnd.Next(gangs.Count)];
		List<int> ds = gw.Map.DistrictsOf(gang.Id, gw.S);
		int a = ds[rnd.Next(ds.Count)], b = ds[rnd.Next(ds.Count)];
		if (a == b || !Territory.SameRegion(a, b)) return;
		Vector2 pa = gw.Map.DistrictCenter(a), pb = gw.Map.DistrictCenter(b);
		if (pa.DistanceTo(pb) < 500f) return;
		var c = new Courier { Gang = gang.Id, FromD = a, ToD = b, From = pa, To = pb, Pos = pa, Value = rnd.Next(8, 31) * 1000 };
		bool cross = Crosses(c);
		list.Add(c);
		MakeBlip(c);
		if (gang.Id == gw.S.MyGangId)
		{
			Toast.Show("Курьер", string.Format("Ваш курьер везёт ${0:N0}: {1} → {2}{3}", c.Value, gw.Map.AreaName(a), gw.Map.AreaName(b), cross ? " (через чужую территорию!)" : ""), new Col(90, 200, 120));
		}
		Log.Write($"Courier {gang.Id}: {a} -> {b}, ${c.Value}, cross={cross}");
	}

	private bool Crosses(Courier c)
	{
		for (int i = 1; i < 20; i++)
		{
			Vector2 p = c.From + (c.To - c.From) * (i / 20f);
			Zone z = gw.Map.ZoneAt(new Vector3(p.X, p.Y, 0f), gw.S);
			if (z != null && z.Gang != "" && z.Gang != c.Gang) return true;
		}
		return false;
	}

	private void MakeBlip(Courier c)
	{
		c.Blip = BlipReg.Make(new Vector3(c.Pos.X, c.Pos.Y, 0f));
		Function.Call(Hash.SET_BLIP_SPRITE, c.Blip.Handle, 477);
		Function.Call(Hash.SET_BLIP_SCALE, c.Blip.Handle, 0.75f);
		Gang g = gw.S.Find(c.Gang);
		if (c.Gang == gw.S.MyGangId) GssiLife.OwnBlip.People(c.Blip);
		else if (g != null) Function.Call(Hash.SET_BLIP_COLOUR, c.Blip.Handle, (g.R << 24) | (g.G << 16) | (g.B << 8) | 0xFF);
		Function.Call(Hash.SET_BLIP_AS_SHORT_RANGE, c.Blip.Handle, false);
		Label(c);
	}

	private void Label(Courier c)
	{
		if (c.Blip == null || !c.Blip.Exists()) return;
		Gang g = gw.S.Find(c.Gang);
		string who = c.Gang == gw.S.MyGangId ? "Ваш курьер" : ("Курьер " + (g?.Name ?? ""));
		string st = c.Chased ? " — ПОГОНЯ!" : (c.Hostile ? " — на чужой территории" : "");
		c.Blip.Name = string.Format("{0} (${1:N0}){2}", who, c.Value, st);
		c.Blip.IsFlashing = c.Chased;
	}

	private void Step(Courier c, Ped player, float dt, float now)
	{
		if (gw.Map.DistrictOwner(c.ToD) != c.Gang) { Finish(c, null); return; }
		Vector2 pp = new Vector2(player.Position.X, player.Position.Y);
		if (c.Real != null)
		{
			RealStep(c, player, pp, now);
			return;
		}

		Vector2 dir = c.To - c.Pos;
		float left = dir.Length();
		if (left < 30f) { Delivered(c); return; }
		dir.Normalize();
		c.Pos += dir * Math.Min(left, Speed * dt);
		if (c.Blip != null && c.Blip.Exists()) c.Blip.Position = new Vector3(c.Pos.X, c.Pos.Y, 0f);
		if (now >= c.NextCheck)
		{
			c.NextCheck = now + 5f;
			Zone z = gw.Map.ZoneAt(new Vector3(c.Pos.X, c.Pos.Y, 0f), gw.S);
			bool hostile = z != null && z.Gang != "" && z.Gang != c.Gang;
			if (hostile != c.Hostile) { c.Hostile = hostile; Label(c); }
			bool myTurf = hostile && z.Gang == gw.S.MyGangId;
			if (myTurf && TransitOk(c.Gang))
			{

				if (!c.Tolled)
				{
					c.Tolled = true;
					int toll = c.Value / 10;
					gw.Map.AdjustStash(z.District, 0, toll, save: true);
					Toast.Show("Пошлина", string.Format("Курьер {0} заплатил за проход: +${1:N0} в общак", gw.S.Find(c.Gang)?.Name ?? "", toll), new Col(90, 200, 120));
				}
			}
			else if (myTurf && !c.Chased && rnd.Next(100) < 20)
			{

				c.Chased = true;
				c.Hunter = gw.S.MyGangId;
				c.ChasedUntil = now + 25f;
				Label(c);
				Toast.Show("Курьер на вашей земле", "Ваши бойцы прижали курьера " + (gw.S.Find(c.Gang)?.Name ?? "") + " без разрешения — отжимают груз", new Col(242, 197, 17));
			}

			else if (hostile && !myTurf && !c.Chased && rnd.Next(100) < 6)
			{
				c.Hunter = z.Gang;
				c.Chased = true;
				c.ChasedUntil = now + 30f;
				Label(c);
				if (c.Gang == gw.S.MyGangId) Toast.Show("Курьер", "За вашим курьером погоня! " + (gw.S.Find(z.Gang)?.Name ?? ""), Theme.Accent);
				if (z.Gang == gw.S.MyGangId) Toast.Show("Курьер", "Ваши сели на хвост чужому курьеру (" + (gw.S.Find(c.Gang)?.Name ?? "") + ")", new Col(242, 197, 17));
			}
			if (c.Chased && now >= c.ChasedUntil)
			{
				string hunter = c.Hunter ?? z?.Gang ?? "";
				if (rnd.Next(100) < (hunter == gw.S.MyGangId ? 70 : 50))
				{
					Lost(c, hunter);
					return;
				}
				c.Chased = false;
				Label(c);
				if (c.Gang == gw.S.MyGangId) Toast.Show("Курьер", "Ваш курьер оторвался от погони", new Col(90, 200, 120));
			}
		}

		if (pp.DistanceTo(c.Pos) < 300f && pp.DistanceTo(c.Pos) > 90f) SpawnReal(c, player);
	}

	private void SpawnReal(Courier c, Ped player)
	{
		Gang gang = gw.S.Find(c.Gang);
		if (gang == null) return;
		OutputArgument op = new OutputArgument(), oh = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, c.Pos.X, c.Pos.Y, player.Position.Z, op, oh, 1, 3f, 0f)) return;
		Vector3 at = op.GetResult<Vector3>();
		Ride r = gw.Ai.SpawnRide(gang, at + new Vector3(0f, 0f, 0.5f), oh.GetResult<float>(), 2);
		if (r == null || r.Driver == null) return;
		c.Real = r;
		if (c.Blip != null && c.Blip.Exists()) c.Blip.Delete();
		c.Blip = r.Vehicle.AddBlip();
		Function.Call(Hash.SET_BLIP_SPRITE, c.Blip.Handle, 477);
		if (c.Gang == gw.S.MyGangId) GssiLife.OwnBlip.People(c.Blip);
		else Function.Call(Hash.SET_BLIP_COLOUR, c.Blip.Handle, (gang.R << 24) | (gang.G << 16) | (gang.B << 8) | 0xFF);
		Label(c);
		Drive(c);
	}

	private void Drive(Courier c)
	{
		Ped d = c.Real.Driver.Ped;
		Vector3 to = new Vector3(c.To.X, c.To.Y, d.Position.Z);
		Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE, d, c.Real.Vehicle, to.X, to.Y, to.Z, 18f, 786603, 30f);
	}

	private void RealStep(Courier c, Ped player, Vector2 pp, float now)
	{
		Vehicle v = c.Real.Vehicle;
		Ped d = c.Real.Driver?.Ped;
		bool dead = v == null || !v.Exists() || v.IsDead || d == null || !d.Exists() || d.IsDead || !d.IsInVehicle(v);
		if (dead)
		{

			if (c.Gang != gw.S.MyGangId && c.Chaser != null && c.Chaser.Vehicle != null)
			{
				Zone zz = gw.Map.ZoneAt(v != null && v.Exists() ? v.Position : player.Position, gw.S);
				int dd = (zz != null && zz.Gang == gw.S.MyGangId) ? zz.District : gw.Map.DistrictsOf(gw.S.MyGangId, gw.S).FirstOrDefault();
				gw.Map.AdjustStash(dd, 0, c.Value, save: true);
				Toast.Show("Груз отжат", string.Format("Ваши забрали груз банды {0}: +${1:N0} в общак", gw.S.Find(c.Gang)?.Name ?? "", c.Value), new Col(242, 197, 17));
			}
			else if (c.Gang != gw.S.MyGangId && player.Position.DistanceTo(v != null && v.Exists() ? v.Position : player.Position) < 150f)
			{
				Wallet.Money += c.Value;
				Toast.Show("Курьер перехвачен", string.Format("+${0:N0} — груз банды {1}", c.Value, gw.S.Find(c.Gang)?.Name ?? ""), new Col(242, 197, 17));
				gw.Map.AdjustResources(c.FromD, -2, save: true);
			}
			else if (c.Gang == gw.S.MyGangId)
			{
				Toast.Show("Курьер", "Ваш курьер потерян", Theme.Accent);
			}
			Finish(c, null);
			return;
		}
		Vector2 vp = new Vector2(v.Position.X, v.Position.Y);
		c.Pos = vp;
		if (c.Gang != gw.S.MyGangId)
		{
			Zone z = gw.Map.ZoneAt(v.Position, gw.S);
			bool mine = z != null && z.Gang == gw.S.MyGangId;
			if (mine && TransitOk(c.Gang) && !c.Tolled)
			{
				c.Tolled = true;
				int toll = c.Value / 10;
				gw.Map.AdjustStash(z.District, 0, toll, save: true);
				Toast.Show("Пошлина", string.Format("Курьер {0} заплатил за проход: +${1:N0}", gw.S.Find(c.Gang)?.Name ?? "", toll), new Col(90, 200, 120));
			}
			else if (mine && !TransitOk(c.Gang))
			{
				if (c.OnMyTurfSince < 0f) c.OnMyTurfSince = now;
				if (c.Chaser == null && now - c.OnMyTurfSince > 4f) SendChaser(c, v);
			}
		}
		if (vp.DistanceTo(c.To) < 40f) { Delivered(c); return; }
		if (now >= c.NextCheck)
		{
			c.NextCheck = now + 6f;
			if (v.Speed < 0.5f) Drive(c);
		}

		if (pp.DistanceTo(vp) > 450f && !v.IsOnScreen)
		{
			foreach (Member m in c.Real.Crew) if (m.Ped != null && m.Ped.Exists()) m.Ped.Delete();
			if (v.Exists()) v.Delete();
			c.Real = null;
			MakeBlip(c);
		}
	}

	private void SendChaser(Courier c, Vehicle target)
	{
		Gang me = gw.S.Find(gw.S.MyGangId);
		if (me == null) return;
		Vector3 back = target.Position - target.ForwardVector * 35f;
		OutputArgument op = new OutputArgument(), oh = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, back.X, back.Y, back.Z, op, oh, 1, 3f, 0f)) return;
		Ride r = gw.Ai.SpawnRide(me, op.GetResult<Vector3>() + new Vector3(0f, 0f, 0.5f), oh.GetResult<float>(), 2);
		if (r == null || r.Driver == null) { c.Chaser = new Ride(); return; }
		c.Chaser = r;
		c.Chased = true;
		c.Hunter = gw.S.MyGangId;
		Label(c);
		Function.Call(Hash.TASK_VEHICLE_CHASE, r.Driver.Ped, c.Real.Driver.Ped);
		foreach (Member m in r.Crew.Skip(1)) Function.Call(Hash.TASK_COMBAT_PED, m.Ped, c.Real.Driver.Ped, 0, 16);
		foreach (Member m in c.Real.Crew) Function.Call(Hash.SET_PED_RELATIONSHIP_GROUP_HASH, m.Ped, Game.GenerateHash("HATES_PLAYER"));
		Toast.Show("Курьер на вашей земле", "Ваши бойцы погнались за курьером " + (gw.S.Find(c.Gang)?.Name ?? "") + " — можете помочь", new Col(242, 197, 17));
	}

	private void Delivered(Courier c)
	{
		if (c.Gang == gw.S.MyGangId)
		{
			gw.Map.AdjustStash(c.ToD, 0, c.Value, save: true);
			Toast.Show("Курьер", string.Format("Доставлено: +${0:N0} в общак ({1})", c.Value, gw.Map.AreaName(c.ToD)), new Col(90, 200, 120));
		}
		else
		{
			gw.Map.AdjustResources(c.ToD, 2, save: true);
		}
		Log.Write($"Courier {c.Gang} delivered ${c.Value}");
		Finish(c, null);
	}

	private void Lost(Courier c, string hunter)
	{
		if (c.Gang == gw.S.MyGangId)
		{
			Toast.Show("Курьер", string.Format("Ваш курьер перехвачен — потеряно ${0:N0}", c.Value), Theme.Accent);
		}
		else if (hunter == gw.S.MyGangId)
		{
			gw.Map.AdjustStash(gw.Map.DistrictsOf(hunter, gw.S).FirstOrDefault(), 0, c.Value, save: true);
			Toast.Show("Курьер", string.Format("Ваши перехватили курьера: +${0:N0} в общак", c.Value), new Col(242, 197, 17));
		}
		Log.Write($"Courier {c.Gang} lost to {hunter}");
		Finish(c, null);
	}

	private void Finish(Courier c, string why)
	{
		if (c.Blip != null && c.Blip.Exists()) c.Blip.Delete();
		if (c.Chaser != null)
		{
			foreach (Member m in c.Chaser.Crew) if (m.Ped != null && m.Ped.Exists()) m.Ped.MarkAsNoLongerNeeded();
			if (c.Chaser.Vehicle != null && c.Chaser.Vehicle.Exists()) c.Chaser.Vehicle.MarkAsNoLongerNeeded();
		}
		if (c.Real != null)
		{
			foreach (Member m in c.Real.Crew) if (m.Ped != null && m.Ped.Exists()) m.Ped.MarkAsNoLongerNeeded();
			if (c.Real.Vehicle != null && c.Real.Vehicle.Exists()) c.Real.Vehicle.MarkAsNoLongerNeeded();
		}
		list.Remove(c);
	}

	public void Cleanup()
	{
		foreach (Courier c in list.ToList())
		{
			if (c.Blip != null && c.Blip.Exists()) c.Blip.Delete();
			if (c.Real != null)
			{
				foreach (Member m in c.Real.Crew) if (m.Ped != null && m.Ped.Exists()) m.Ped.Delete();
				if (c.Real.Vehicle != null && c.Real.Vehicle.Exists()) c.Real.Vehicle.Delete();
			}
		}
		list.Clear();
	}
}
