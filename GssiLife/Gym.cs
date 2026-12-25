using System;
using System.Collections.Generic;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public sealed class GymScript : Script
{
	private sealed class Spot
	{
		public string Name, Scenario, Stat;
		public Vector3 Pos;
		public float Heading;
		public int Seconds;
		public Spot(string name, float x, float y, float z, float h, string scenario, string stat, int sec)
		{ Name = name; Pos = new Vector3(x, y, z); Heading = h; Scenario = scenario; Stat = stat; Seconds = sec; }
	}

	private static readonly Spot[] Spots =
	{
		new Spot("Штанга и гантели", -1202.98f, -1565.17f, 4.61f, 212.78f, "world_human_muscle_free_weights", "STRENGTH", 28),
		new Spot("Подтягивания", -1200.02f, -1571.18f, 4.61f, 215.53f, "prop_human_muscle_chin_ups", "STRENGTH", 25),
		new Spot("Отжимания", -1203.32f, -1570.62f, 4.61f, 212.78f, "world_human_push_ups", "STAMINA", 22),
		new Spot("Бег на месте", -1205.27f, -1567.85f, 4.61f, 12.29f, "world_human_jog_standing", "STAMINA", 22),
		new Spot("Йога (зал)", -1204.80f, -1560.19f, 4.61f, 212.78f, "world_human_yoga", "LUNG_CAPACITY", 30),
		new Spot("Йога на пляже", -1221.04f, -1545.01f, 4.69f, 212.78f, "world_human_yoga", "LUNG_CAPACITY", 30),
		new Spot("Йога на пляже", -1217.09f, -1543.43f, 4.72f, 212.78f, "world_human_yoga", "LUNG_CAPACITY", 30),
	};
	private static readonly Vector3 GymBlipPos = new Vector3(-1201.5f, -1568.5f, 4.61f);

	private const int DaySets = 5;
	private const int RestMs = 15000;

	private readonly Random rnd = new Random();
	private Blip blip;
	private bool blipDone;
	private int nextFile, nextBlip, restUntil;
	private bool off;
	private bool errorLogged;

	private Spot cur;
	private int startAt, endAt, subAt;

	public GymScript()
	{
		Interval = 0;
		Tick += OnTick;
		Aborted += (s, e) => { try { StopSet(false); if (blip != null && blip.Exists()) blip.Delete(); } catch { } };
	}

	private static string Ru(string stat)
	{
		if (stat == "STRENGTH") return "Сила";
		if (stat == "STAMINA") return "Выносливость";
		return "Дыхание";
	}

	private static string Prefix(Ped me)
	{
		uint m = (uint)me.Model.Hash;
		if (m == (uint)PedHash.Michael) return "SP0_";
		if (m == (uint)PedHash.Trevor) return "SP2_";
		return "SP1_";
	}

	private static int GetStat(string full)
	{
		OutputArgument o = new OutputArgument();
		if (!Function.Call<bool>(Hash.STAT_GET_INT, Game.GenerateHash(full), o, -1)) return -1;
		return o.GetResult<int>();
	}

	private static void SetStat(string full, int v)
	{
		Function.Call(Hash.STAT_SET_INT, Game.GenerateHash(full), v, true);
	}

	private static int DayId()
	{
		DateTime d = World.CurrentDate;
		return d.Year * 400 + d.DayOfYear;
	}

	private static int SetsToday(string stat)
	{
		PlayerState s = GssiLifeScript.Instance?.StateForMenu;
		if (s == null) return 0;
		if (!s.Data.TryGetValue("gym.day", out string dv) || dv != DayId().ToString()) return 0;
		return s.Data.TryGetValue("gym.n." + stat, out string nv) && int.TryParse(nv, out int n) ? n : 0;
	}

	private static void AddSet(string stat)
	{
		PlayerState s = GssiLifeScript.Instance?.StateForMenu;
		if (s == null) return;
		string day = DayId().ToString();
		if (!s.Data.TryGetValue("gym.day", out string dv) || dv != day)
		{
			s.Data["gym.day"] = day;
			s.Data["gym.n.STRENGTH"] = "0"; s.Data["gym.n.STAMINA"] = "0"; s.Data["gym.n.LUNG_CAPACITY"] = "0";
		}
		s.Data["gym.n." + stat] = (SetsToday(stat) + 1).ToString();
		try { GssiLifeScript.Instance?.SaveNow(); } catch { }
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			int now = Game.GameTime;
			if (now >= nextFile)
			{
				nextFile = now + 3000;
				string dir = GssiLog.Dir;
				bool o = dir != null && File.Exists(Path.Combine(dir, "gym-off.txt"));
				if (o != off) { off = o; GssiLog.Write("gym: " + (o ? "выключено файлом gym-off.txt" : "включено")); }
			}
			if (off) { if (cur != null) StopSet(false); return; }
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || me.IsDead || Game.IsLoading) { if (cur != null) StopSet(false); return; }
			if (now >= nextBlip) { nextBlip = now + 5000; EnsureBlip(); }

			if (cur != null) { SetTick(me, now); return; }
			if (Game.IsPaused || Game.IsCutsceneActive) return;
			Vector3 p = me.Position;

			if (Math.Abs(p.X + 1205f) > 40f || Math.Abs(p.Y + 1560f) > 40f) return;
			if (me.IsInVehicle() || me.IsRagdoll || me.IsFalling || me.IsJumping || me.IsSwimming) return;
			if (GssiHint.ModWindowOpen || Assistants.AskOpen || JailScript.Active || HostageScript.Holding) return;

			Spot near = null;
			float best = 1.3f;
			foreach (Spot s in Spots)
			{
				float dxy = new Vector2(p.X - s.Pos.X, p.Y - s.Pos.Y).Length();
				if (dxy < best && Math.Abs(p.Z - s.Pos.Z) < 2.2f) { best = dxy; near = s; }
			}
			if (near == null) return;

			string ru = Ru(near.Stat);
			if (Game.Player.WantedLevel > 0) { GssiHint.Frame("Тренировка недоступна: вас ищет полиция."); return; }
			if (SetsToday(near.Stat) >= DaySets) { GssiHint.Frame(near.Name + ": на сегодня хватит — навык «" + ru + "» уже тренировали " + DaySets + " раз."); return; }
			if (now < restUntil) { GssiHint.Frame(near.Name + ": отдохните ещё " + (restUntil - now) / 1000 + " с."); return; }
			GssiHint.Frame("~INPUT_CONTEXT~ " + near.Name + " (" + ru + ")");
			if (Game.IsControlJustPressed(Control.Context)) StartSet(me, near, now);
		}
		catch (Exception ex)
		{
			if (!errorLogged) { errorLogged = true; GssiLog.Write("gym: ошибка " + ex); }
			try { StopSet(false); } catch { }
		}
	}

	private void EnsureBlip()
	{
		if (blip != null && blip.Exists()) return;
		blip = BlipReg.Make(GymBlipPos);
		if (blip == null) return;
		blip.Sprite = (BlipSprite)311;
		blip.Color = BlipColor.Green;
		blip.Scale = 0.8f;
		blip.IsShortRange = true;
		blip.Name = "Спортзал (Muscle Sands)";
		if (!blipDone) { blipDone = true; GssiLog.Write("gym: значок зала поставлен, " + Spots.Length + " мест для тренировок"); }
	}

	private void StartSet(Ped me, Spot s, int now)
	{
		cur = s;
		startAt = now;
		endAt = now + s.Seconds * 1000;
		subAt = 0;
		me.Heading = s.Heading;
		Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, me.Handle, s.Scenario, 0, true);
		GssiLog.Write("gym: подход «" + s.Name + "» (" + s.Stat + "), " + s.Seconds + " с");
	}

	private void SetTick(Ped me, int now)
	{
		Spot s = cur;
		Game.DisableControlThisFrame(Control.Attack);
		Game.DisableControlThisFrame(Control.Aim);
		Game.DisableControlThisFrame(Control.Jump);
		Game.DisableControlThisFrame(Control.Enter);
		if (me.IsInVehicle() || me.IsRagdoll || Game.Player.WantedLevel > 0 || me.Position.DistanceTo(s.Pos) > 4f)
		{
			StopSet(false, "прервано");
			return;
		}
		if (now - startAt > 2500 && !Function.Call<bool>(Hash.IS_PED_ACTIVE_IN_SCENARIO, me.Handle))
		{
			StopSet(false, "вы бросили упражнение");
			return;
		}
		if (Game.IsControlJustPressed(Control.Context))
		{
			StopSet(false, "вы прервали подход — прироста нет");
			return;
		}
		if (now >= subAt)
		{
			subAt = now + 900;
			int left = (endAt - now + 999) / 1000;
			GTA.UI.Screen.ShowSubtitle("~g~" + s.Name + "~s~: ещё " + left + " с   (E — прервать)", 1000);
		}
		if (now >= endAt) Finish(me, s);
	}

	private void Finish(Ped me, Spot s)
	{
		string full = Prefix(me) + s.Stat;
		int before = GetStat(full);
		int gain = 1 + rnd.Next(2);
		if (before < 0) before = 0;
		int after = Math.Min(100, before + gain);
		if (after != before) SetStat(full, after);
		AddSet(s.Stat);
		restUntil = Game.GameTime + RestMs;
		string line = Ru(s.Stat) + " " + before + " → " + after;
		GTA.UI.Notification.PostTicker("~g~Тренировка:~s~ " + line + (after >= 100 ? " (максимум)" : "") + ".", false);
		GssiLog.Write("gym: " + full + " " + before + " -> " + after + " («" + s.Name + "», подходов сегодня " + SetsToday(s.Stat) + "/" + DaySets + ")");
		StopSet(true, null);
	}

	private void StopSet(bool done, string why = null)
	{
		if (cur == null) return;
		cur = null;
		try
		{
			Ped me = Game.Player.Character;
			if (me != null && me.Exists()) me.Task.ClearAll();
		}
		catch { }
		if (!done && why != null)
		{
			GTA.UI.Notification.PostTicker("~y~Тренировка:~s~ " + why + ".", false);
			GssiLog.Write("gym: " + why);
		}
	}
}
