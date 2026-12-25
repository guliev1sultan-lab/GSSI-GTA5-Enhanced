using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife.Heists;

internal static class HeistCrew
{
	private sealed class Job
	{
		public string Id;
		public int Prep;
		public int Chance;
		public long StartedUtc, DoneUtc;
		public float Mul;
		public Vector3 Where;
		public Blip Blip;

		public bool Shown, Arrived;
		public Vehicle Van, Target;
		public readonly List<Ped> Crew = new List<Ped>();
	}

	private const string SaveKey = "heist.crew";
	private static readonly List<Job> jobs = new List<Job>();
	private static readonly Random rnd = new Random();
	private static bool loaded;
	private static int nextAct;

	internal static bool Busy(string id) => jobs.Any(j => j.Id == id);

	internal static string Status(string id)
	{
		Job j = jobs.FirstOrDefault(x => x.Id == id);
		if (j == null) return null;
		long left = Math.Max(0, (j.DoneUtc - DateTime.UtcNow.Ticks) / TimeSpan.TicksPerSecond);
		Heist h = HeistData.ById(id);
		string what = j.Prep >= 0 && h != null && j.Prep < h.Preps.Length ? h.Preps[j.Prep].Name : "финал";
		return "рабочие: " + what + ", ещё " + (left / 60) + ":" + (left % 60).ToString("00");
	}

	internal static int Minutes(Heist h, int prep) => prep >= 0 ? 3 + h.Diff : 6 + h.Diff * 3;

	internal static int Chance(Heist h, int prep, int prepsDone)
	{
		int c = prep >= 0 ? 92 - h.Diff * 5 : 80 - h.Diff * 7 + prepsDone * 6;
		return Math.Max(25, Math.Min(95, c));
	}

	private static Vector3 PlaceOf(Heist h, int prep)
	{
		if (prep >= 0 && prep < h.Preps.Length) return h.Preps[prep].At;
		if (h.Special == FinaleSpecial.Atm) return Game.Player.Character.Position;
		if (h.Variants.Length > 0 && h.Variants[0].Site != Vector3.Zero) return h.Variants[0].Site;
		return h.Starts.Length > 0 ? h.Starts[0] : Game.Player.Character.Position;
	}

	internal static void Send(PlayerState s, Heist h, int prep, int chance, float mul)
	{
		if (Busy(h.Id)) return;
		long now = DateTime.UtcNow.Ticks;
		int min = Minutes(h, prep);
		var j = new Job { Id = h.Id, Prep = prep, Chance = chance, StartedUtc = now, DoneUtc = now + min * TimeSpan.TicksPerMinute, Mul = mul, Where = PlaceOf(h, prep) };
		MakeBlip(j);
		jobs.Add(j);
		SaveList(s);
		string what = prep >= 0 ? h.Preps[prep].Name : "финал";
		GssiNotify.Job("Рабочие · " + h.Name, "выехали — " + what + " (~" + min + " мин, удача " + chance + "%)");
		GssiLog.Write("heist crew send: " + h.Id + " prep " + prep + " chance " + chance + " min " + min);
	}

	private static void MakeBlip(Job j)
	{
		Heist h = HeistData.ById(j.Id);
		if (h == null) return;
		j.Blip = BlipReg.Make(j.Where);
		j.Blip.Sprite = BlipSprite.Friend;
		j.Blip.Color = BlipColor.Green;
		j.Blip.Name = "Рабочие: " + h.Name;
	}

	internal static void Tick(PlayerState s, Action<string, int, bool, long> done)
	{
		if (s == null) return;
		if (!loaded) { loaded = true; LoadList(s); }
		if (jobs.Count == 0) return;
		Ped me = Game.Player.Character;
		long now = DateTime.UtcNow.Ticks;
		foreach (Job j in jobs.ToList())
		{
			try
			{
				if (!j.Shown && me.Position.DistanceTo(j.Where) < 200f) Show(j);
				if (j.Shown) Act(j, me);
			}
			catch (Exception ex) { GssiLog.Write("heist crew show: " + ex.Message); }
			if (now < j.DoneUtc) continue;
			jobs.Remove(j);
			if (j.Blip != null && j.Blip.Exists()) j.Blip.Delete();
			Release(j);
			Heist h = HeistData.ById(j.Id);
			if (h == null) { SaveList(s); continue; }
			bool ok = rnd.Next(100) < j.Chance;
			long pay = 0;
			if (ok && j.Prep < 0) pay = (long)(rnd.Next((int)h.MinPay, (int)h.MaxPay + 1) * j.Mul);
			string what = j.Prep >= 0 && j.Prep < h.Preps.Length ? h.Preps[j.Prep].Name : "финал";
			if (ok) GssiNotify.Job("Рабочие · " + h.Name, "справились — " + what + (pay > 0 ? ", +$" + pay.ToString("N0") : ""));
			else GssiNotify.Job("Рабочие · " + h.Name, "не справились — " + what + ", можно снова");
			PayCrew(h, j, ok);
			SaveList(s);
			GssiLog.Write("heist crew done: " + h.Id + " prep " + j.Prep + " ok " + ok + " $" + pay);
			try { done(j.Id, j.Prep, ok, pay); } catch (Exception ex) { GssiLog.Write("heist crew cb: " + ex.Message); }
		}
	}

	private static void PayCrew(Heist h, Job j, bool ok)
	{
		double realMin = (DateTime.UtcNow.Ticks - j.StartedUtc) / (double)TimeSpan.TicksPerMinute;
		int hours = Math.Max(1, (int)Math.Ceiling(realMin / 2.0));
		long wage = (long)NpcDelivery.WagePerHour * hours;
		long bonus = ok ? rnd.Next(NpcDelivery.BonusMin, NpcDelivery.BonusMax + 1) : 0;
		long all = wage + bonus;
		GssiLedger.Expense("heists", all, "Сотрудникам: зарплата " + hours + " ч" + (bonus > 0 ? " + премия" : "") + " (" + h.Name + ")");
		GssiNotify.Auto("Рабочим (ограбление): зарплата $" + wage + " (" + hours + " ч)" + (bonus > 0 ? ", премия $" + bonus : ""));
		GssiLog.Write("heist crew pay: " + h.Id + " wage " + wage + " bonus " + bonus);
	}

	private static Ped Make(string model, Vector3 at)
	{
		Model m = new Model(model);
		if (!m.Request(3000)) return null;
		Ped p = World.CreatePed(m, at);
		m.MarkAsNoLongerNeeded();
		if (p == null) return null;
		p.IsPersistent = true;
		p.BlockPermanentEvents = true;
		Function.Call(Hash.SET_PED_RELATIONSHIP_GROUP_HASH, p, Game.Player.Character.RelationshipGroup.Hash);
		p.Weapons.Give(WeaponHash.CarbineRifle, 120, true, true);
		return p;
	}

	private static void Show(Job j)
	{
		j.Shown = true;
		Heist h = HeistData.ById(j.Id);
		if (h == null) return;

		Vector3 from = World.GetNextPositionOnStreet(j.Where + new Vector3(90f, 80f, 0f));
		Model vm = new Model("granger");
		if (vm.Request(3000))
		{
			j.Van = World.CreateVehicle(vm, from, 0f);
			vm.MarkAsNoLongerNeeded();
		}
		if (j.Van == null) return;
		j.Van.IsPersistent = true;
		for (int i = 0; i < 3; i++)
		{
			Ped p = Make("s_m_m_highsec_01", from + new Vector3(0f, 0f, 2f));
			if (p == null) continue;
			p.SetIntoVehicle(j.Van, i == 0 ? VehicleSeat.Driver : (VehicleSeat)(i - 1));
			j.Crew.Add(p);
		}
		Ped d = j.Van.GetPedOnSeat(VehicleSeat.Driver);
		if (d != null && d.Exists())
			Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE, d, j.Van, j.Where.X, j.Where.Y, j.Where.Z, 20f, 786603, 15f);

		if (j.Prep >= 0 && j.Prep < h.Preps.Length && h.Preps[j.Prep].Kind == PrepKind.Steal)
		{
			HeistPrep pr = h.Preps[j.Prep];
			Model tm = new Model(pr.Model);
			if (tm.IsInCdImage && tm.Request(3000))
			{
				j.Target = World.CreateVehicle(tm, pr.At, pr.Heading);
				tm.MarkAsNoLongerNeeded();
				if (j.Target != null) { j.Target.IsPersistent = true; MissionCar.Mark(j.Target); }
			}
		}
		GssiLog.Write("heist crew show: " + j.Id + " prep " + j.Prep);
	}

	private static void Act(Job j, Ped me)
	{
		if (Game.GameTime < nextAct) return;
		nextAct = Game.GameTime + 1000;
		if (!j.Arrived && j.Van != null && j.Van.Exists() && j.Van.Position.DistanceTo(j.Where) < 30f && j.Van.Speed < 1f)
		{
			j.Arrived = true;
			foreach (Ped p in j.Crew)
			{
				if (!p.Exists()) continue;
				if (j.Target != null && j.Target.Exists() && p == j.Crew[0])
					Function.Call(Hash.TASK_ENTER_VEHICLE, p, j.Target, 20000, -1, 1.5f, 1, 0);
				else
				{
					Function.Call(Hash.TASK_LEAVE_VEHICLE, p, j.Van, 0);
					Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, p, "WORLD_HUMAN_GUARD_STAND", 0, true);
				}
			}
		}

		if (j.Target != null && j.Target.Exists())
		{
			Ped d = j.Target.GetPedOnSeat(VehicleSeat.Driver);
			if (d != null && d.Exists() && j.Crew.Contains(d) && j.Target.Speed < 1f)
				Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, d, j.Target, 18f, 786603);
		}

		if (me.Position.DistanceTo(j.Where) > 450f)
		{
			Release(j);
			j.Shown = false;
			j.Arrived = false;
		}
	}

	private static void Release(Job j)
	{
		foreach (Ped p in j.Crew) if (p.Exists()) p.MarkAsNoLongerNeeded();
		j.Crew.Clear();
		if (j.Van != null && j.Van.Exists()) j.Van.MarkAsNoLongerNeeded();
		if (j.Target != null && j.Target.Exists()) j.Target.MarkAsNoLongerNeeded();
		j.Van = null;
		j.Target = null;
	}

	internal static void Cleanup()
	{
		foreach (Job j in jobs)
		{
			if (j.Blip != null && j.Blip.Exists()) j.Blip.Delete();
			foreach (Ped p in j.Crew) if (p.Exists()) p.Delete();
			j.Crew.Clear();
			if (j.Van != null && j.Van.Exists()) j.Van.Delete();
			if (j.Target != null && j.Target.Exists()) j.Target.Delete();
		}
		jobs.Clear();
		loaded = false;
	}

	private static string F(float x) => x.ToString("0.0", CultureInfo.InvariantCulture);
	private static float P(string x) => float.Parse(x, CultureInfo.InvariantCulture);

	private static void SaveList(PlayerState s)
	{
		if (jobs.Count == 0) { s.Data.Remove(SaveKey); return; }
		s.Data[SaveKey] = string.Join(";", jobs.Select(j => string.Join("|", j.Id, j.Prep.ToString(CultureInfo.InvariantCulture),
			j.Chance.ToString(CultureInfo.InvariantCulture), j.StartedUtc.ToString(CultureInfo.InvariantCulture),
			j.DoneUtc.ToString(CultureInfo.InvariantCulture), j.Mul.ToString("0.000", CultureInfo.InvariantCulture),
			F(j.Where.X), F(j.Where.Y), F(j.Where.Z))));
	}

	private static void LoadList(PlayerState s)
	{
		if (!s.Data.TryGetValue(SaveKey, out string v) || string.IsNullOrEmpty(v)) return;
		foreach (string e in v.Split(';'))
		{
			try
			{
				string[] p = e.Split('|');
				Heist h = p.Length >= 6 ? HeistData.ById(p[0]) : null;
				if (h == null) continue;
				var j = new Job
				{
					Id = p[0], Prep = int.Parse(p[1], CultureInfo.InvariantCulture), Chance = int.Parse(p[2], CultureInfo.InvariantCulture),
					StartedUtc = long.Parse(p[3], CultureInfo.InvariantCulture), DoneUtc = long.Parse(p[4], CultureInfo.InvariantCulture),
					Mul = float.Parse(p[5], CultureInfo.InvariantCulture)
				};
				if (j.Prep >= h.Preps.Length) continue;
				j.Where = p.Length >= 9 ? new Vector3(P(p[6]), P(p[7]), P(p[8])) : PlaceOf(h, j.Prep);
				MakeBlip(j);
				jobs.Add(j);
			}
			catch (Exception ex) { GssiLog.Write("heist crew load: " + ex.Message); }
		}
		GssiLog.Write("heist crew: resumed " + jobs.Count);
	}
}
