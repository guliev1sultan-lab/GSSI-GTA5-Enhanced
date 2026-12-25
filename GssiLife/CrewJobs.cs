using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class CrewJobs
{
	internal const int CrewShare = 0;
	internal const int WagePerHour = NpcDelivery.WagePerHour;
	internal const int BonusMin = NpcDelivery.BonusMin, BonusMax = NpcDelivery.BonusMax;
	private const string SaveKey = "crew.list";
	private static readonly string[] Classes = { "D", "C", "B", "A", "S" };

	private sealed class Job
	{
		public string Owner, Label, Kind, Model;
		public long Pay;
		public int Chance;
		public long StartedUtc, DoneUtc;
		public string Effect;
		public Vector3 Where;
		public Action OnSuccess;
		public Blip Blip;
		public bool Shown;
		public Vehicle Car;
		public Ped Target;
		public readonly List<Ped> Crew = new List<Ped>();
	}

	private static readonly List<Job> jobs = new List<Job>();
	private static readonly Random rnd = new Random();
	private static bool loaded, dirty;

	internal static bool Busy(string label) => jobs.Any(j => j.Label == label);

	internal static void Send(string owner, string label, long pay, int chance, int minutes, Vector3 where, Action onSuccess = null, string kind = "", string model = null)
	{
		long now = DateTime.UtcNow.Ticks;
		var j = new Job { Owner = owner, Label = label, Pay = pay * (100 - CrewShare) / 100, Chance = chance, StartedUtc = now, DoneUtc = now + minutes * TimeSpan.TicksPerMinute, OnSuccess = onSuccess, Where = where, Kind = kind ?? "", Model = model };
		if (j.Kind == "" && label.StartsWith("угон")) j.Kind = "steal";
		if (j.Kind == "" && label.StartsWith("беглец")) j.Kind = "bounty";
		j.Effect = MakeEffect(j);
		MakeBlip(j);
		jobs.Add(j);

		dirty = true;
		GssiNotify.Job("Сотрудники", "ушли на заказ — " + label + " (~" + minutes + " мин, удача " + chance + "%)");
		GssiLog.Write("crew job: " + owner + " " + label + " $" + j.Pay + " chance=" + chance + " min=" + minutes + " effect=" + j.Effect);
	}

	private static void MakeBlip(Job j)
	{
		if (j.Blip != null && j.Blip.Exists()) j.Blip.Delete();
		j.Blip = BlipReg.Make(j.Where);

		OwnBlip.Small(j.Blip, j.Kind == "steal" ? OwnBlip.SpriteCar : (int)BlipSprite.Friend, "Сотрудники: " + j.Label, 0.7f);
	}

	internal static void Tick(PlayerState s, Action save)
	{
		if (s == null) return;
		if (!loaded) { loaded = true; LoadList(s); }
		if (dirty) { dirty = false; SaveList(s); try { save?.Invoke(); } catch { } }
		if (jobs.Count == 0) return;
		Ped me = Game.Player.Character;
		long now = DateTime.UtcNow.Ticks;
		foreach (Job j in jobs.ToList())
		{
			try
			{
				if (!j.Shown && j.Kind != "" && me.Position.DistanceTo(j.Where) < 200f) Show(j);
				if (j.Shown) Act(j, me);
			}
			catch (Exception ex) { GssiLog.Write("crew job show: " + ex.Message); }
			if (now < j.DoneUtc) continue;
			Finish(j, s, save);
		}
	}

	private static void Finish(Job j, PlayerState s, Action save)
	{
		jobs.Remove(j);
		if (j.Blip != null && j.Blip.Exists()) j.Blip.Delete();
		bool ok = rnd.Next(100) < j.Chance;
		try
		{
			if (ok)
			{
				if (j.Pay > 0) { GssiLedger.Income(j.Owner, j.Pay, "Сотрудники: " + j.Label); }
				try
				{
					if (j.OnSuccess != null) j.OnSuccess();
					else ApplyEffect(j.Effect);
				}
				catch (Exception ex) { GssiLog.Write("crew job effect: " + j.Label + " — " + ex.Message); }
				GssiNotify.Job("Сотрудники", "справились — " + j.Label + (j.Pay > 0 ? ", +$" + j.Pay.ToString("N0") : ""));
			}
			else GssiNotify.Job("Сотрудники", "не справились — " + j.Label);
			PayCrew(j, ok);
		}
		catch (Exception ex) { GssiLog.Write("crew job finish: " + ex.Message); }
		GssiLog.Write("crew job done: " + j.Label + " ok=" + ok + " $" + (ok ? j.Pay : 0));
		Release(j);
		SaveList(s);
		try { save?.Invoke(); } catch { }
	}

	private static void PayCrew(Job j, bool ok)
	{
		double realMin = (DateTime.UtcNow.Ticks - j.StartedUtc) / (double)TimeSpan.TicksPerMinute;
		int hours = Math.Max(1, (int)Math.Ceiling(realMin / 2.0));
		long wage = (long)WagePerHour * hours;
		long bonus = ok ? rnd.Next(BonusMin, BonusMax + 1) : 0;
		long all = wage + bonus;
		GssiLedger.Expense(j.Owner, all, "Сотрудникам: зарплата " + hours + " ч" + (bonus > 0 ? " + премия" : "") + " (" + j.Label + ")");
		GssiNotify.Auto("Сотрудникам: зарплата $" + wage + " (" + hours + " ч)" + (bonus > 0 ? ", премия $" + bonus : ""));
		GssiLog.Write("crew pay: " + j.Label + " wage " + wage + " bonus " + bonus);
	}

	private static string MakeEffect(Job j)
	{
		try
		{
			if (j.Owner == "auto_shop" && j.Kind == "steal" && j.OnSuccess != null)
			{
				int k = j.Label.LastIndexOf("(класс ", StringComparison.Ordinal);
				int c = k >= 0 ? Array.IndexOf(Classes, j.Label.Substring(k + 7).TrimEnd(')', ' ')) : -1;
				if (c >= 0) return "lift:" + (j.Model ?? "sultan") + ":" + c;
			}
			if (j.Owner == "ceo_office" && j.Label.StartsWith("посылка: ", StringComparison.Ordinal))
			{
				string name = j.Label.Substring(9);
				FieldInfo f = typeof(LaptopApps).GetField("DarkItems", BindingFlags.NonPublic | BindingFlags.Static);
				if (f?.GetValue(null) is ValueTuple<string, WeaponHash, int, int>[] items)
				{
					foreach (var it in items)
						if (it.Item1 == name) return "gun:" + ((uint)it.Item2).ToString(CultureInfo.InvariantCulture) + ":" + it.Item3;
				}
			}
		}
		catch (Exception ex) { GssiLog.Write("crew job effect make: " + ex.Message); }
		return "";
	}

	private static void ApplyEffect(string effect)
	{
		if (string.IsNullOrEmpty(effect)) return;
		string[] p = effect.Split(':');
		if (p.Length < 3) return;
		if (p[0] == "lift" && int.TryParse(p[2], out int c))
		{
			MethodInfo m = typeof(LaptopApps).GetMethod("ToLift", BindingFlags.NonPublic | BindingFlags.Static);
			m?.Invoke(null, new object[] { p[1], c });
			GssiLog.Write("crew job: resumed lift " + p[1] + " class " + c);
		}
		else if (p[0] == "gun" && uint.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out uint w) && int.TryParse(p[2], out int ammo))
		{
			Ped me = Game.Player.Character;
			if ((WeaponHash)w == WeaponHash.Unarmed) me.Armor = 100; else me.Weapons.Give((WeaponHash)w, ammo, true, true);
			GssiLog.Write("crew job: resumed parcel " + (WeaponHash)w);
		}
	}

	private static string Clean(string x) => (x ?? "").Replace("|", "/").Replace(";", ",");

	private static void SaveList(PlayerState s)
	{
		if (jobs.Count == 0) { s.Data.Remove(SaveKey); GssiLog.Write("crew job: saved 0"); return; }
		s.Data[SaveKey] = string.Join(";", jobs.Select(j => string.Join("|", Clean(j.Owner), Clean(j.Label), Clean(j.Kind), Clean(j.Model),
			j.Pay.ToString(CultureInfo.InvariantCulture), j.Chance.ToString(CultureInfo.InvariantCulture),
			j.StartedUtc.ToString(CultureInfo.InvariantCulture), j.DoneUtc.ToString(CultureInfo.InvariantCulture),
			F(j.Where.X), F(j.Where.Y), F(j.Where.Z), Clean(j.Effect))));
		GssiLog.Write("crew job: saved " + jobs.Count);
	}

	private static void LoadList(PlayerState s)
	{
		if (!s.Data.TryGetValue(SaveKey, out string v) || string.IsNullOrEmpty(v)) return;
		long now = DateTime.UtcNow.Ticks;
		foreach (string e in v.Split(';'))
		{
			try
			{
				string[] p = e.Split('|');
				if (p.Length < 12) continue;
				var j = new Job
				{
					Owner = p[0], Label = p[1], Kind = p[2], Model = p[3].Length > 0 ? p[3] : null,
					Pay = long.Parse(p[4], CultureInfo.InvariantCulture), Chance = int.Parse(p[5], CultureInfo.InvariantCulture),
					StartedUtc = long.Parse(p[6], CultureInfo.InvariantCulture), DoneUtc = long.Parse(p[7], CultureInfo.InvariantCulture),
					Where = new Vector3(P(p[8]), P(p[9]), P(p[10])), Effect = p[11]
				};
				MakeBlip(j);
				jobs.Add(j);
				GssiLog.Write("crew job: resumed " + j.Label + " left " + Math.Max(0, (j.DoneUtc - now) / TimeSpan.TicksPerSecond) + " s");
			}
			catch (Exception ex) { GssiLog.Write("crew job load: " + ex.Message); }
		}
		GssiLog.Write("crew job: resumed " + jobs.Count);
	}

	private static string F(float x) => x.ToString("0.0", CultureInfo.InvariantCulture);
	private static float P(string x) => float.Parse(x, CultureInfo.InvariantCulture);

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
		return p;
	}

	private static void Show(Job j)
	{
		j.Shown = true;
		Vector3 at = World.GetNextPositionOnStreet(j.Where);
		if (j.Kind == "steal")
		{
			Model m = new Model(j.Model ?? "sultan");
			if (!m.IsInCdImage || !m.Request(3000)) m = new Model("sultan");
			m.Request(3000);
			j.Car = World.CreateVehicle(m, at, rnd.Next(360));
			m.MarkAsNoLongerNeeded();
			if (j.Car != null) j.Car.IsPersistent = true;
			for (int i = 0; i < 2; i++)
			{
				Ped p = Make("s_m_y_xmech_02", World.GetNextPositionOnSidewalk(at + new Vector3(12f + i * 2f, 8f, 0f)));
				if (p == null) continue;
				j.Crew.Add(p);
				if (j.Car != null) Function.Call(Hash.TASK_ENTER_VEHICLE, p, j.Car, 20000, i == 0 ? -1 : 0, 1.5f, 1, 0);
			}
		}
		else if (j.Kind == "bounty")
		{
			j.Target = Make("g_m_y_mexgoon_01", World.GetNextPositionOnSidewalk(at));
			if (j.Target != null) Function.Call(Hash.TASK_WANDER_STANDARD, j.Target, 10f, 10);
			for (int i = 0; i < 2; i++)
			{
				Ped p = Make("s_m_m_highsec_01", World.GetNextPositionOnSidewalk(at + new Vector3(20f, 10f + i * 2f, 0f)));
				if (p == null) continue;
				p.Weapons.Give(WeaponHash.Pistol, 60, true, true);
				j.Crew.Add(p);
				if (j.Target != null) Function.Call(Hash.TASK_GO_TO_ENTITY, p, j.Target, -1, 2.5f, 3f, 0, 0);
			}
		}
	}

	private static int nextAct;

	private static void Act(Job j, Ped me)
	{
		if (Game.GameTime < nextAct) return;
		nextAct = Game.GameTime + 1000;
		if (j.Kind == "steal" && j.Car != null && j.Car.Exists())
		{
			Ped d = j.Car.GetPedOnSeat(VehicleSeat.Driver);
			if (d != null && d.Exists() && j.Crew.Contains(d) && j.Car.Speed < 1f)
			{

				Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, d, j.Car, 18f, 786603);
				if (j.Car.AttachedBlip == null || !j.Car.AttachedBlip.Exists()) OwnBlip.People(j.Car.AddBlip());
			}
		}
		else if (j.Kind == "bounty" && j.Target != null && j.Target.Exists())
		{
			foreach (Ped p in j.Crew)
			{
				if (!p.Exists() || p.Position.DistanceTo(j.Target.Position) > 4f) continue;
				Function.Call(Hash.TASK_AIM_GUN_AT_ENTITY, p, j.Target, -1, false);
				Function.Call(Hash.TASK_HANDS_UP, j.Target, -1, p, -1, true);
			}
		}

		if (me.Position.DistanceTo(j.Where) > 450f && (j.Car == null || !j.Car.Exists() || !j.Car.IsOnScreen)) { Release(j); j.Shown = false; j.Kind = ""; }
	}

	private static void Release(Job j)
	{
		foreach (Ped p in j.Crew) if (p.Exists()) p.MarkAsNoLongerNeeded();
		j.Crew.Clear();
		if (j.Target != null && j.Target.Exists()) j.Target.MarkAsNoLongerNeeded();
		if (j.Car != null && j.Car.Exists())
		{
			if (j.Car.AttachedBlip != null && j.Car.AttachedBlip.Exists()) j.Car.AttachedBlip.Delete();
			j.Car.MarkAsNoLongerNeeded();
		}
		j.Car = null;
		j.Target = null;
	}

	internal static void Cleanup()
	{
		foreach (Job j in jobs)
		{
			if (j.Blip != null && j.Blip.Exists()) j.Blip.Delete();
			foreach (Ped p in j.Crew) if (p.Exists()) p.Delete();
			if (j.Target != null && j.Target.Exists()) j.Target.Delete();
			if (j.Car != null && j.Car.Exists()) j.Car.Delete();
		}
	}
}
