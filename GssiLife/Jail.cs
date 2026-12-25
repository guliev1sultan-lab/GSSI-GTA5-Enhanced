using System;
using System.Collections.Generic;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public sealed class JailScript : Script
{

	public static bool Active { get; private set; }

	public static int LastSurrenderAt { get; private set; }

	private const int HourMs = 120000;
	private static readonly int[] Fines = { 0, 300, 800, 1800 };
	private static readonly Vector3 Center = new Vector3(1715f, 2527f, 45.5f);
	private const float Leash = 122f;
	private static readonly Vector3 Gate = new Vector3(1848.13f, 2586.05f, 44.67f);
	private const float GateHeading = 269.5f;
	private static readonly Vector3 BailPos = new Vector3(1693.33f, 2569.51f, 44.55f);

	private sealed class Cell { public Vector3 Pos; public float Heading; public Cell(float x, float y, float z, float h) { Pos = new Vector3(x, y, z); Heading = h; } }
	private static readonly Cell[] Yard =
	{
		new Cell(1768.33f, 2566.08f, 45.56f, 176.83f),
		new Cell(1770.59f, 2536.06f, 45.56f, 258.11f),
		new Cell(1792.45f, 2584.37f, 45.56f, 276.24f),
		new Cell(1696.11f, 2525.56f, 45.56f, 187.21f),
	};
	private static readonly string[] CleanNames = { "двор у главного входа", "двор у столовой", "двор у ворот", "блок A" };
	private static readonly Vector3[] CleanPts =
	{
		new Vector3(1765.67f, 2565.91f, 45.56f),
		new Vector3(1761.46f, 2540.41f, 45.56f),
		new Vector3(1792.45f, 2584.37f, 45.56f),
		new Vector3(1700.20f, 2474.81f, 45.56f),
	};

	private readonly Random rnd = new Random();
	private readonly Blip[] cleanBlips = new Blip[4];
	private readonly bool[] cleanDone = new bool[4];
	private Blip bailBlip;

	private bool off;
	private int nextFile, nextCheck, subAt, fixAt, leashMsgAt;
	private bool errorLogged;

	private const string KIn = "jail.in", KLeft = "jail.left", KTotal = "jail.total", KFine = "jail.fine", KLevel = "jail.level", KClean = "jail.clean";
	private bool restoreDone;
	private int nextJailSave, eligibleSince, restoreRetryAt;

	private bool inJail;
	private int endAt, totalMs, fine, level;
	private int cleaning = -1, cleanStart, cleanEnd;

	public JailScript()
	{
		Interval = 0;
		Tick += OnTick;
		Aborted += (s, e) => { try { if (inJail) SaveJail(true); } catch { } try { Cleanup(); } catch { } };
	}

	private static PlayerState St => GssiLifeScript.Instance?.StateForMenu;

	private void SaveJail(bool flush)
	{
		PlayerState st = St;
		if (st == null) return;
		int left = Math.Max(1000, endAt - Game.GameTime);
		st.Data[KIn] = "1";
		st.Data[KLeft] = left.ToString();
		st.Data[KTotal] = Math.Max(totalMs, left).ToString();
		st.Data[KFine] = fine.ToString();
		st.Data[KLevel] = level.ToString();
		var cl = new System.Text.StringBuilder();
		for (int i = 0; i < cleanDone.Length; i++) cl.Append(cleanDone[i] ? '1' : '0');
		st.Data[KClean] = cl.ToString();
		if (flush) { try { GssiLifeScript.Instance?.SaveNow(); } catch { } }
	}

	private static void ClearJail(bool gameSave)
	{
		PlayerState st = St;
		if (st == null) return;
		bool had = st.Data.ContainsKey(KIn);
		st.Data.Remove(KIn); st.Data.Remove(KLeft); st.Data.Remove(KTotal); st.Data.Remove(KFine); st.Data.Remove(KLevel); st.Data.Remove(KClean);
		if (!had) return;
		try { GssiLifeScript.Instance?.SaveNow(); } catch { }
		if (gameSave) GameSave();
	}

	private static void GameSave()
	{
		try
		{
			string dir = GssiLog.Dir;
			if (dir != null) File.WriteAllText(Path.Combine(dir, "do_save.txt"), "1");
		}
		catch (Exception ex) { GssiLog.Write("jail: do_save: " + ex.Message); }
	}

	private bool TryRestore(Ped me, int now)
	{
		if (now < restoreRetryAt) return false;
		PlayerState st = St;
		if (st == null) return false;
		if (!st.Data.TryGetValue(KIn, out string vin) || vin != "1") { restoreDone = true; return false; }
		if (off) { ClearJail(false); restoreDone = true; GssiLog.Write("jail: срок из сохранения снят (выключено файлом)"); return false; }

		bool ready = !Game.IsLoading && !me.IsDead && !Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT) && !Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS)
			&& Game.Player.CanControlCharacter && !Game.IsCutsceneActive && !Function.Call<bool>(Hash.GET_MISSION_FLAG);
		if (!ready) { eligibleSince = 0; return false; }
		if (eligibleSince == 0) eligibleSince = now;
		if (now - eligibleSince < 2500) return false;
		int left = 0, total = 0, fn = 0, lv = 1;
		int.TryParse(st.Data.TryGetValue(KLeft, out string a) ? a : "0", out left);
		int.TryParse(st.Data.TryGetValue(KTotal, out string b) ? b : "0", out total);
		int.TryParse(st.Data.TryGetValue(KFine, out string c0) ? c0 : "0", out fn);
		int.TryParse(st.Data.TryGetValue(KLevel, out string d0) ? d0 : "1", out lv);
		if (left <= 0) { ClearJail(true); restoreDone = true; GssiLog.Write("jail: из сохранения — срок уже вышел, запись снята"); return false; }
		try
		{
			Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, false, 0);
			bool inside = me.Position.DistanceTo(Center) <= Leash * 0.95f;
			if (!inside)
			{
				GTA.UI.Screen.FadeOut(500);
				Script.Wait(600);
				Cell cell = Yard[rnd.Next(Yard.Length)];
				if (!MoveTo(me, cell.Pos, cell.Heading))
				{

					GTA.UI.Screen.FadeIn(500);
					Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, true, 0);
					restoreRetryAt = now + 6000; eligibleSince = 0;
					GssiLog.Write("jail: возврат во двор после перезапуска не удался (двор не загрузился) — повтор через 6 с");
					return true;
				}
			}
			Active = true;
			level = Math.Max(1, Math.Min(3, lv));
			fine = fn;
			totalMs = Math.Max(total, left);
			endAt = Game.GameTime + left;
			string cl = st.Data.TryGetValue(KClean, out string cs) ? cs : "";
			for (int i = 0; i < cleanDone.Length; i++) cleanDone[i] = i < cl.Length && cl[i] == '1';
			cleaning = -1;
			MakeBlips();
			for (int i = 0; i < cleanDone.Length; i++)
				if (cleanDone[i]) { try { if (cleanBlips[i] != null && cleanBlips[i].Exists()) cleanBlips[i].Delete(); } catch { } cleanBlips[i] = null; }
			inJail = true;
			restoreDone = true;
			Game.Player.WantedLevel = 0;
			me.IsPositionFrozen = false;
			Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, true, 0);
			GTA.UI.Screen.FadeIn(700);
			GTA.UI.Notification.PostTicker("~r~Тюрьма:~s~ срок продолжается, осталось " + (left + 59999) / 60000 + " мин.", false);
			GssiLog.Write("jail: срок продолжен после перезапуска, осталось " + left / 1000 + " с" + (inside ? " (игрок уже во дворе)" : ", игрок возвращён во двор"));
			nextJailSave = Game.GameTime + 10000;
			return true;
		}
		catch (Exception ex)
		{
			GssiLog.Write("jail: ошибка возврата в тюрьму " + ex.Message);
			try { me.IsPositionFrozen = false; Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, true, 0); GTA.UI.Screen.FadeIn(300); } catch { }
			restoreRetryAt = now + 8000; eligibleSince = 0;
			return true;
		}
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
				bool o = dir != null && File.Exists(Path.Combine(dir, "jail-off.txt"));
				if (o != off) { off = o; GssiLog.Write("jail: " + (o ? "выключено файлом jail-off.txt" : "включено")); }
			}
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || Game.IsLoading) return;
			if (inJail) { JailTick(me, now); return; }
			if (!restoreDone && TryRestore(me, now)) return;
			if (off || me.IsDead || Game.IsPaused || Game.IsCutsceneActive) return;
			if (now < nextCheck) return;
			nextCheck = now + 150;
			int lvl = Game.Player.WantedLevel;
			if (lvl < 1 || lvl > 3) return;
			if (!CanSurrender(me)) return;
			int hours = lvl;
			GssiHint.Frame("~INPUT_CONTEXT~ Сдаться полиции (штраф $" + Fines[lvl] + ", срок " + hours + " игр. ч.)");
			if (Game.IsControlJustPressed(Control.Context)) Surrender(me, lvl);
		}
		catch (Exception ex)
		{
			if (!errorLogged) { errorLogged = true; GssiLog.Write("jail: ошибка " + ex); }
		}
	}

	private static bool CopNear(Ped me, float r)
	{
		foreach (Ped c in World.GetNearbyPeds(me, r))
		{
			if (c == null || !c.Exists() || c.IsDead || c == me) continue;
			int type = Function.Call<int>(Hash.GET_PED_TYPE, c.Handle);
			if (type == 6 || type == 27) return true;
		}
		return false;
	}

	private bool CanSurrender(Ped me)
	{
		if (me.IsInVehicle() || me.IsRagdoll || me.IsFalling || me.IsJumping || me.IsClimbing || me.IsSwimming) return false;
		if (HostageScript.Holding) return false;
		if (GssiHint.ModWindowOpen || Assistants.AskOpen) return false;
		Weapon w = me.Weapons.Current;
		if (w != null && w.Hash != WeaponHash.Unarmed) return false;
		if (me.Velocity.Length() > 0.6f) return false;
		if (Function.Call<bool>(Hash.GET_MISSION_FLAG)) return false;
		if (GssiLife.Heists.HeistRun.Active) return false;
		return CopNear(me, 15f);
	}

	private void Surrender(Ped me, int lvl)
	{
		Active = true;
		LastSurrenderAt = Game.GameTime;
		level = lvl;
		fine = Fines[lvl];
		Vector3 from = me.Position;
		float fromH = me.Heading;
		GssiLog.Write("jail: сдача, звёзд " + lvl + ", штраф $" + fine + " в точке " + from);
		try
		{
			Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, false, 0);
			me.Task.HandsUp(2500);
			Script.Wait(2200);
			GTA.UI.Screen.FadeOut(900);
			Script.Wait(1000);
			Cell c = Yard[rnd.Next(Yard.Length)];
			if (!MoveTo(me, c.Pos, c.Heading))
			{

				MoveTo(me, from, fromH, false);
				GTA.UI.Screen.FadeIn(700);
				Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, true, 0);
				GTA.UI.Notification.PostTicker("~y~Сдача:~s~ тюрьма сейчас недоступна — вас отпустили с предупреждением (розыск остаётся).", false);
				GssiLog.Write("jail: двор Болингброка не загрузился — отмена, игрок возвращён");
				Active = false;
				return;
			}
			long paid = Math.Min(GssiEconomy.Money, (long)fine);
			if (paid > 0) GssiEconomy.Money -= paid;
			Game.Player.WantedLevel = 0;
			totalMs = lvl * HourMs;
			endAt = Game.GameTime + totalMs;
			inJail = true;
			for (int i = 0; i < cleanDone.Length; i++) cleanDone[i] = false;
			cleaning = -1;
			MakeBlips();
			Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, true, 0);
			me.IsPositionFrozen = false;
			GTA.UI.Screen.FadeIn(900);
			GTA.UI.Notification.PostTicker("~r~Арест:~s~ штраф $" + paid + ", срок " + lvl + " игр. ч. (" + lvl * 2 + " мин). Двор: E у значков «Уборка» сокращает срок, у окна адвоката — залог.", false);
			GssiLog.Write("jail: во дворе, штраф списан $" + paid + ", срок " + totalMs / 1000 + " с");
			restoreDone = true;
			SaveJail(true);
			GameSave();
			nextJailSave = Game.GameTime + 10000;
		}
		catch (Exception ex)
		{
			GssiLog.Write("jail: ошибка сдачи " + ex.Message);
			ClearJail(false);
			Cleanup();
		}
	}

	private bool MoveTo(Ped me, Vector3 pos, float heading, bool ground = true)
	{
		try
		{
			me.IsPositionFrozen = true;
			Function.Call(Hash.NEW_LOAD_SCENE_START_SPHERE, pos.X, pos.Y, pos.Z, 150f, 0);
			me.PositionNoOffset = pos;
			me.Heading = heading;
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, pos.X, pos.Y, pos.Z);
			int t0 = Game.GameTime;
			while (Game.GameTime - t0 < 5000)
			{
				if (Function.Call<bool>(Hash.IS_NEW_LOAD_SCENE_LOADED) && Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me.Handle)) break;
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, pos.X, pos.Y, pos.Z);
				Script.Wait(50);
			}
			Function.Call(Hash.NEW_LOAD_SCENE_STOP);
			bool ok = Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me.Handle);
			if (ok && ground)
			{
				OutputArgument gz = new OutputArgument();
				if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, pos.X, pos.Y, pos.Z + 2f, gz, false, false))
				{
					float g = gz.GetResult<float>();
					if (Math.Abs(g - pos.Z) < 3f) me.PositionNoOffset = new Vector3(pos.X, pos.Y, g);
				}
			}
			me.IsPositionFrozen = false;
			return ok || !ground;
		}
		catch (Exception ex)
		{
			GssiLog.Write("jail: перенос " + ex.Message);
			try { me.IsPositionFrozen = false; } catch { }
			return false;
		}
	}

	private void MakeBlips()
	{
		KillBlips();
		for (int i = 0; i < CleanPts.Length; i++)
		{
			Blip b = BlipReg.Make(CleanPts[i]);
			if (b == null) continue;
			b.Sprite = BlipSprite.Standard;
			b.Color = BlipColor.Yellow;
			b.Scale = 0.7f;
			b.IsShortRange = false;
			b.Name = "Тюрьма: уборка (" + CleanNames[i] + ")";
			cleanBlips[i] = b;
		}
		bailBlip = BlipReg.Make(BailPos);
		if (bailBlip != null)
		{
			bailBlip.Sprite = BlipSprite.Standard;
			bailBlip.Color = BlipColor.Green;
			bailBlip.Scale = 0.8f;
			bailBlip.Name = "Тюрьма: окно адвоката (залог)";
		}
	}

	private void KillBlips()
	{
		for (int i = 0; i < cleanBlips.Length; i++)
		{
			try { if (cleanBlips[i] != null && cleanBlips[i].Exists()) cleanBlips[i].Delete(); } catch { }
			cleanBlips[i] = null;
		}
		try { if (bailBlip != null && bailBlip.Exists()) bailBlip.Delete(); } catch { }
		bailBlip = null;
	}

	private int Bail(int now)
	{
		int left = Math.Max(0, endAt - now);
		return Math.Max(150, (int)((long)fine * 2 * left / Math.Max(1, totalMs)));
	}

	private void JailTick(Ped me, int now)
	{
		if (off || me.IsDead)
		{
			ClearJail(true);
			Cleanup();
			GssiLog.Write("jail: срок прерван (" + (off ? "выключено файлом" : "игрок погиб") + ")");
			return;
		}
		if (Game.IsPaused) return;
		if (now >= nextJailSave) { nextJailSave = now + 10000; SaveJail(true); }

		Game.DisableControlThisFrame(Control.Attack);
		Game.DisableControlThisFrame(Control.Attack2);
		Game.DisableControlThisFrame(Control.Aim);
		Game.DisableControlThisFrame(Control.Enter);
		Game.DisableControlThisFrame(Control.MeleeAttackLight);
		Game.DisableControlThisFrame(Control.MeleeAttackHeavy);
		Function.Call(Hash.DISABLE_PLAYER_FIRING, Game.Player.Handle, true);

		if (now >= fixAt)
		{
			fixAt = now + 500;
			if (Game.Player.WantedLevel > 0) Game.Player.WantedLevel = 0;
			Weapon w = me.Weapons.Current;
			if (w != null && w.Hash != WeaponHash.Unarmed) me.Weapons.Select(WeaponHash.Unarmed);
			if (me.IsInVehicle()) me.Task.LeaveVehicle(me.CurrentVehicle, true);

			if (me.Position.DistanceTo(Center) > Leash)
			{
				if (now - leashMsgAt > 4000)
				{
					leashMsgAt = now;
					GTA.UI.Notification.PostTicker("~r~Тюрьма:~s~ ворота закрыты, за двор не выйти.", false);
					GssiLog.Write("jail: игрок у ограды (" + (int)me.Position.DistanceTo(Center) + " м от центра) — возврат");
				}
				Cell c = Yard[rnd.Next(Yard.Length)];
				MoveTo(me, c.Pos, c.Heading);
			}
		}

		if (cleaning >= 0)
		{
			bool stopped = Game.IsControlJustPressed(Control.Context) || me.IsInVehicle() || me.IsRagdoll
				|| me.Position.DistanceTo(CleanPts[cleaning]) > 4f
				|| (now - cleanStart > 2500 && !Function.Call<bool>(Hash.IS_PED_ACTIVE_IN_SCENARIO, me.Handle));
			if (now >= cleanEnd)
			{
				cleanDone[cleaning] = true;
				try { if (cleanBlips[cleaning] != null && cleanBlips[cleaning].Exists()) cleanBlips[cleaning].Delete(); } catch { }
				cleanBlips[cleaning] = null;
				endAt = Math.Max(now + 10000, endAt - 30000);
				GTA.UI.Notification.PostTicker("~g~Тюрьма:~s~ уборка сделана, срок сокращён на 30 с.", false);
				GssiLog.Write("jail: уборка «" + CleanNames[cleaning] + "» — срок −30 с, осталось " + (endAt - now) / 1000 + " с");
				cleaning = -1;
				me.Task.ClearAll();
			}
			else if (stopped)
			{
				GssiLog.Write("jail: уборка прервана");
				cleaning = -1;
				me.Task.ClearAll();
			}
			else
			{
				GTA.UI.Screen.ShowSubtitle("Уборка: ещё " + (cleanEnd - now + 999) / 1000 + " с   (E — прервать)", 300);
				return;
			}
		}

		if (now >= endAt) { Release(me, "срок вышел"); return; }

		if (now >= subAt)
		{
			subAt = now + 1500;
			int left = (endAt - now + 999) / 1000;
			GTA.UI.Screen.ShowSubtitle("~r~Тюрьма:~s~ осталось " + left / 60 + " мин " + left % 60 + " с", 1700);
		}

		Vector3 p = me.Position;
		if (p.DistanceTo(BailPos) < 2.2f)
		{
			int bail = Bail(now);
			GssiHint.Frame("~INPUT_CONTEXT~ Внести залог $" + bail + " и выйти сейчас");
			if (Game.IsControlJustPressed(Control.Context))
			{
				if (GssiEconomy.Money < bail) GTA.UI.Notification.PostTicker("~r~Залог:~s~ не хватает денег ($" + bail + ").", false);
				else { GssiEconomy.Money -= bail; GssiLog.Write("jail: залог $" + bail); Release(me, "залог внесён"); }
			}
			return;
		}
		for (int i = 0; i < CleanPts.Length; i++)
		{
			if (cleanDone[i]) continue;
			if (new Vector2(p.X - CleanPts[i].X, p.Y - CleanPts[i].Y).Length() > 1.6f || Math.Abs(p.Z - CleanPts[i].Z) > 2.5f) continue;
			GssiHint.Frame("~INPUT_CONTEXT~ Убрать: " + CleanNames[i] + " (срок −30 с)");
			if (Game.IsControlJustPressed(Control.Context))
			{
				cleaning = i;
				cleanStart = now;
				cleanEnd = now + 9000;
				Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, me.Handle, "world_human_janitor", 0, true);
			}
			return;
		}
	}

	private void Release(Ped me, string why)
	{
		try
		{
			Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, false, 0);
			me.Task.ClearAll();
			GTA.UI.Screen.FadeOut(900);
			Script.Wait(1000);
			KillBlips();
			MoveTo(me, Gate, GateHeading);

			int taken = 0;
			foreach (Weapon w in me.Weapons)
			{
				try
				{
					if (w.Hash == WeaponHash.Unarmed || w.Ammo < 20) continue;
					int cut = w.Ammo * 15 / 100;
					if (cut <= 0) continue;
					w.Ammo -= cut;
					taken += cut;
				}
				catch { }
			}
			Game.Player.WantedLevel = 0;
			Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, true, 0);
			GTA.UI.Screen.FadeIn(900);
			GTA.UI.Notification.PostTicker("~g~Вы на свободе:~s~ " + why + (taken > 0 ? ". Изъято патронов: " + taken : "") + ".", false);
			GssiLog.Write("jail: выпущен у ворот — " + why + ", изъято патронов " + taken);
		}
		catch (Exception ex) { GssiLog.Write("jail: ошибка освобождения " + ex.Message); }
		finally
		{
			inJail = false;
			cleaning = -1;
			Active = false;
			KillBlips();
			ClearJail(true);
			try { me.IsPositionFrozen = false; Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, true, 0); } catch { }
		}
	}

	private void Cleanup()
	{
		inJail = false;
		cleaning = -1;
		Active = false;
		KillBlips();
		try
		{
			Ped me = Game.Player.Character;
			if (me != null && me.Exists())
			{
				me.IsPositionFrozen = false;
				Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, true, 0);
				if (Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT) || Function.Call<bool>(Hash.IS_SCREEN_FADING_OUT)) Function.Call(Hash.DO_SCREEN_FADE_IN, 300);
			}
		}
		catch { }
	}
}
