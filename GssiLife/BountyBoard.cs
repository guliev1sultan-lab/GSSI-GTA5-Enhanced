using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal static class BountyBoard
{
	private static readonly ObjectPool pool = new ObjectPool();
	private static readonly NativeMenu menu = new NativeMenu("Доска розыска", "Беглецы под залог");
	private static bool built;
	private static readonly Random rnd = new Random();
	private static readonly string[] First = { "Рикки", "Тайрон", "Глен", "Марти", "Сантос", "Дуэйн", "Карл", "Билли", "Хуан", "Стэн" };
	private static readonly string[] Last = { "Вега", "Мур", "Келли", "Рамирес", "Ховард", "Бойл", "Кросс", "Нэш", "Фрост", "Ли" };
	private static readonly string[] Crimes = { "ограбление", "угон", "нападение", "мошенничество", "наркотики", "побег из-под залога" };
	private static readonly string[] Models = { "g_m_y_mexgoon_01", "g_m_y_ballasout_01", "a_m_y_hipster_01", "g_m_m_chicold_01", "a_m_m_hillbilly_01", "g_m_y_lost_02" };

	private sealed class Target { public string Name, Crime, Model; public int Reward, Crew; }
	private static List<Target> board = new List<Target>();
	private static long boardAt;
	private static Target active;
	private static Ped target;
	private static readonly List<Ped> crew = new List<Ped>();
	private static Blip area;
	private static int aimSince;
	private static bool surrendered;

	internal static void Open(NativeMenu parent = null)
	{
		if (!built) { built = true; pool.Add(menu); }
		menu.Parent = parent;
		long now = DateTime.UtcNow.Ticks / TimeSpan.TicksPerMinute;
		if (board.Count == 0 || now - boardAt >= 48)
		{
			boardAt = now;
			board = Enumerable.Range(0, 3).Select(_ =>
			{
				int danger = rnd.Next(4);
				return new Target
				{
					Name = First[rnd.Next(First.Length)] + " " + Last[rnd.Next(Last.Length)],
					Crime = Crimes[rnd.Next(Crimes.Length)],
					Model = Models[rnd.Next(Models.Length)],
					Crew = danger,
					Reward = 10000 + danger * 15000 + rnd.Next(10) * 1000
				};
			}).ToList();
		}
		menu.Clear();
		foreach (Target t in board)
		{
			var it = new NativeItem(t.Name + " — " + t.Crime, "Живым: $" + t.Reward.ToString("N0") + ", мёртвым: $" + (t.Reward / 2).ToString("N0") + ". Сообщников: " + t.Crew + ".") { Enabled = active == null };
			it.AltTitle = "$" + t.Reward.ToString("N0");
			Target k = t;
			it.Activated += (o, e) => Start(k);
			menu.Add(it);
			var crewIt = new NativeItem("   отправить агентов", "Агенты сами найдут и задержат: ~5 мин, удача " + (90 - k.Crew * 10) + "% (зарплата и премия)") { Enabled = active == null && !CrewJobs.Busy("беглец " + k.Name) };
			crewIt.AltTitle = "+$" + (k.Reward * (100 - CrewJobs.CrewShare) / 100).ToString("N0");
			crewIt.Activated += (o, e) =>
			{
				CrewJobs.Send("bail_office", "беглец " + k.Name, k.Reward, 90 - k.Crew * 10, 5, Game.Player.Character.Position + new Vector3(rnd.Next(-900, 900), rnd.Next(-900, 900), 0f));
				board.Remove(k);
				menu.Visible = false;
			};
			menu.Add(crewIt);
		}
		menu.Visible = true;
	}

	private static void Start(Target t)
	{
		Vector3 me = Game.Player.Character.Position;
		Vector3 at = me;
		for (int i = 0; i < 20; i++)
		{
			double a = rnd.NextDouble() * Math.PI * 2;
			float d = 900f + (float)rnd.NextDouble() * 900f;
			Vector3 p = new Vector3(me.X + (float)Math.Cos(a) * d, me.Y + (float)Math.Sin(a) * d, me.Z);
			at = World.GetNextPositionOnSidewalk(p);
			if (at != Vector3.Zero && at.DistanceTo(me) > 600f) break;
		}
		Model m = new Model(t.Model);
		m.Request(3000);
		target = World.CreatePed(m, at);
		if (target == null) return;
		target.IsPersistent = true;
		target.Weapons.Give(WeaponHash.Pistol, 100, false, true);
		Function.Call(Hash.TASK_WANDER_STANDARD, target, 10f, 10);
		for (int i = 0; i < t.Crew; i++)
		{
			Ped c = World.CreatePed(m, at + new Vector3(rnd.Next(-4, 5), rnd.Next(-4, 5), 0f));
			if (c == null) continue;
			c.IsPersistent = true;
			c.Weapons.Give(WeaponHash.MicroSMG, 300, true, true);
			Function.Call(Hash.TASK_FOLLOW_TO_OFFSET_OF_ENTITY, c, target, rnd.Next(-3, 4) * 1f, rnd.Next(-3, 4) * 1f, 0f, 1.5f, -1, 2f, true);
			crew.Add(c);
		}
		m.MarkAsNoLongerNeeded();
		Vector3 off = new Vector3(rnd.Next(-80, 81), rnd.Next(-80, 81), 0f);
		area = BlipReg.Make(at + off, 180f);
		area.Color = BlipColor.Red;
		area.Alpha = 90;
		area.Name = "Беглец: " + t.Name;
		active = t;
		surrendered = false;
		aimSince = 0;
		menu.Visible = false;
		Notification.PostTicker("~y~Розыск:~s~ " + t.Name + " — где-то в отмеченном районе. Живым — $" + t.Reward.ToString("N0") + ".", isImportant: true);
	}

	internal static void Tick()
	{
		pool.Process();
		MenuWheel.Tick(pool);
		if (active == null) return;
		Ped me = Game.Player.Character;
		if (target == null || !target.Exists()) { End(0, "цель потеряна"); return; }
		if (target.IsDead)
		{
			bool byMe = target.Killer == me;
			End(byMe ? active.Reward / 2 : 0, byMe ? "цель ликвидирована" : "цель погибла");
			return;
		}
		float dist = me.Position.DistanceTo(target.Position);
		if (dist < 60f && area != null && area.Exists())
		{
			area.Delete();
			target.AddBlip().Color = BlipColor.Red;
			foreach (Ped c in crew) if (c.Exists()) { Function.Call(Hash.TASK_COMBAT_PED, c, me, 0, 16); }
			Function.Call(Hash.TASK_SMART_FLEE_PED, target, me, 300f, -1, false, false);
		}
		if (!surrendered)
		{
			bool aiming = Function.Call<bool>(Hash.IS_PLAYER_FREE_AIMING_AT_ENTITY, Game.Player, target) || Function.Call<bool>(Hash.IS_PLAYER_TARGETTING_ENTITY, Game.Player, target);
			if (aiming && dist < 15f)
			{
				if (aimSince == 0) aimSince = Game.GameTime;
				GTA.UI.Screen.ShowSubtitle("Держите на мушке…", 300);
				if (Game.GameTime - aimSince > 3000)
				{
					surrendered = true;
					Function.Call(Hash.CLEAR_PED_TASKS_IMMEDIATELY, target);
					target.Weapons.RemoveAll();
					Function.Call(Hash.TASK_HANDS_UP, target, -1, me, -1, true);
					Notification.PostTicker("~y~" + active.Name + "~s~ сдаётся! Подойдите и задержите (E).", isImportant: true);
				}
			}
			else aimSince = 0;
		}
		else if (dist < 2.5f)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ Задержать");
			if (Game.IsControlJustPressed(Control.Context))
			{
				Function.Call(Hash.DO_SCREEN_FADE_OUT, 500);
				Script.Wait(700);
				target.Delete();
				Function.Call(Hash.DO_SCREEN_FADE_IN, 500);
				End(active.Reward, "задержан и передан полиции");
			}
		}
	}

	private static void End(int pay, string why)
	{
		if (pay > 0)
		{
			GssiLedger.Income("bail_office", pay, "Награда за беглеца");
		}
		Notification.PostTicker((pay > 0 ? "~g~" : "~r~") + "Розыск:~s~ " + (active?.Name ?? "") + " — " + why + (pay > 0 ? ", +$" + pay.ToString("N0") : ""), isImportant: true);
		if (area != null && area.Exists()) area.Delete();
		if (target != null && target.Exists()) { if (target.AttachedBlip != null) target.AttachedBlip.Delete(); target.MarkAsNoLongerNeeded(); }
		foreach (Ped c in crew) if (c.Exists()) c.MarkAsNoLongerNeeded();
		crew.Clear();
		board.Remove(active);
		active = null;
		target = null;
	}

	internal static void Cleanup()
	{
		if (area != null && area.Exists()) area.Delete();
		if (target != null && target.Exists()) target.Delete();
		foreach (Ped c in crew) if (c.Exists()) c.Delete();
	}
}
