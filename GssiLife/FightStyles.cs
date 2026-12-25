using System;
using System.Collections.Generic;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public sealed class FightStylesScript : Script
{
	private static readonly string[] StyleNames = { "Бокс", "Карате / кикбоксинг", "Уличная драка" };
	private static readonly string[] StyleScen = { "world_human_jog_standing", "world_human_muscle_flex", "world_human_muscle_free_weights" };
	private static readonly long[] LessonPrice = { 2000, 8000, 25000 };
	private static readonly int[] NeedStrength = { 0, 40, 70 };
	private static readonly long[] BetPrice = { 500, 2000, 10000 };
	private const int StrengthFloor = 20;
	private const int IdleDays = 7;
	private const float RingRadius = 6f;
	private const int UnarmedHash = -1569615261;

	private static readonly Vector3 TrainerPos = new Vector3(-1207.0f, -1564.0f, 4.61f);
	private const float TrainerHeading = 120f;

	private readonly Random rnd = new Random();
	private bool off, errorLogged, blipDone;
	private int nextFile, nextBlip, nextSlow, nextMod, nextHit;
	private Blip blip;
	private Ped trainer;
	private int trainerReq;

	private int menu;
	private int row;
	private int menuGuard;

	private int lessonStyle = -1, lessonEnd, lessonStart, lessonSub;
	private Vector3 lessonPos;

	private bool modApplied;
	private float lastDmg = 1f, lastDef = 1f;

	private bool ringOn;
	private int ringLevel, ringEndAt, outSince;
	private long ringBet;
	private Vector3 ringCenter;
	private Ped opp;
	private readonly List<Ped> crowd = new List<Ped>();
	private int ringPhase;
	private int phaseAt;
	private bool ringWin, wantedWas;
	private bool policeIgnored;
	private Model oppModel;

	public FightStylesScript()
	{
		Interval = 0;
		Tick += OnTick;
		Aborted += (s, e) => { try { RingCleanup(true); ResetMods(); StopLesson(false); DeleteTrainer(); if (blip != null && blip.Exists()) blip.Delete(); } catch { } };
	}

	private static PlayerState St { get { return GssiLifeScript.Instance?.StateForMenu; } }

	private static int GetI(string k, int def = 0)
	{
		PlayerState s = St;
		return s != null && s.Data.TryGetValue(k, out string v) && int.TryParse(v, out int n) ? n : def;
	}

	private static void SetI(string k, int v) { PlayerState s = St; if (s != null) s.Data[k] = v.ToString(); }

	private static int Today()
	{
		DateTime d = World.CurrentDate;
		return (int)(d.Date - new DateTime(2000, 1, 1)).TotalDays;
	}

	private int Level(int style) { return Math.Max(0, Math.Min(3, GetI("fight.lv." + style))); }
	private int Active { get { int a = GetI("fight.style", -1); return a >= 0 && a < 3 && Level(a) > 0 ? a : -1; } }

	private void Save()
	{
		try { GssiLifeScript.Instance?.SaveNow(); } catch { }
		try
		{
			string dir = GssiLog.Dir;
			if (dir != null) File.WriteAllText(Path.Combine(dir, "do_save.txt"), "1");
		}
		catch (Exception ex) { GssiLog.Write("fight: do_save: " + ex.Message); }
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

	private static int Strength(Ped me) { return Math.Max(0, GetStat(Prefix(me) + "STRENGTH")); }

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			int now = Game.GameTime;
			if (now >= nextFile)
			{
				nextFile = now + 3000;
				string dir = GssiLog.Dir;
				bool o = dir != null && File.Exists(Path.Combine(dir, "fightstyles-off.txt"));
				if (o != off) { off = o; GssiLog.Write("fight: " + (o ? "выключено файлом fightstyles-off.txt" : "включено")); }
			}
			Ped me = Game.Player.Character;
			if (off || me == null || !me.Exists() || Game.IsLoading || St == null)
			{
				if (off || St == null) { RingCleanup(true); ResetMods(); StopLesson(false); DeleteTrainer(); menu = 0; }
				return;
			}
			if (me.IsDead)
			{
				if (ringOn) RingCleanup(true);
				ResetMods(); StopLesson(false); menu = 0;
				return;
			}
			if (now >= nextBlip) { nextBlip = now + 5000; EnsureBlip(); }
			if (now >= nextSlow) { nextSlow = now + 2500; Decay(me); }
			TrainerTick(me, now);
			if (ringOn) RingTick(me, now);
			if (now >= nextMod) { nextMod = now + 200; ModTick(me, now); }
			if (!ringOn && now >= nextHit) { nextHit = now + 120; HitTick(me); }
			if (lessonStyle >= 0) LessonTick(me, now);
			else if (menu > 0) MenuTick(me, now);
		}
		catch (Exception ex)
		{
			if (!errorLogged) { errorLogged = true; GssiLog.Write("fight: ошибка " + ex); }
			try { RingCleanup(true); StopLesson(false); } catch { }
		}
	}

	private void EnsureBlip()
	{
		if (blip != null && blip.Exists()) return;
		blip = BlipReg.Make(TrainerPos);
		if (blip == null) return;
		blip.Sprite = (BlipSprite)311;
		blip.Color = BlipColor.Red;
		blip.Scale = 0.7f;
		blip.IsShortRange = true;
		blip.Name = "Тренер по боям";
		if (!blipDone) { blipDone = true; GssiLog.Write("fight: значок тренера поставлен"); }
	}

	private void Decay(Ped me)
	{
		int today = Today();
		int last = GetI("fight.last", -1);

		int gym = GetI("gym.day", -1);
		if (gym > 0)
		{
			try { int g = (int)(new DateTime(gym / 400, 1, 1).AddDays(gym % 400 - 1) - new DateTime(2000, 1, 1)).TotalDays; if (g > last) last = g; } catch { }
		}
		if (last < 0) { SetI("fight.last", today); return; }
		if (last > today) { SetI("fight.last", today); return; }
		if (today - last < IdleDays) return;
		if (GetI("fight.decay", -1) == today) return;
		SetI("fight.decay", today);
		string full = Prefix(me) + "STRENGTH";
		int s = GetStat(full);
		if (s <= StrengthFloor) return;
		Function.Call(Hash.STAT_SET_INT, Game.GenerateHash(full), s - 1, true);
		GssiLog.Write("fight: форма падает, сила " + s + " -> " + (s - 1) + " (без тренировок " + (today - last) + " дн.)");
		if (GetI("fight.note", -1) != today)
		{
			SetI("fight.note", today);
			GTA.UI.Notification.PostTicker("~y~Форма падает:~s~ сила " + s + " → " + (s - 1) + ". Загляните в зал.", false);
		}
		try { GssiLifeScript.Instance?.SaveNow(); } catch { }
	}

	private void DeleteTrainer()
	{
		try { if (trainer != null && trainer.Exists()) trainer.Delete(); } catch { }
		trainer = null;
	}

	private void TrainerTick(Ped me, int now)
	{
		float d = new Vector2(me.Position.X - TrainerPos.X, me.Position.Y - TrainerPos.Y).Length();
		if (d > 90f || me.IsInVehicle() && d > 60f)
		{
			if (trainer != null) { DeleteTrainer(); GssiLog.Write("fight: тренер убран (далеко)"); }
			if (menu > 0) menu = 0;
			return;
		}
		if (trainer != null && (!trainer.Exists() || trainer.IsDead)) DeleteTrainer();
		if (trainer == null && d < 60f && now >= trainerReq)
		{
			trainerReq = now + 2000;
			Model m = new Model("a_m_y_musclbeac_01");
			if (!m.IsLoaded) { m.Request(); return; }
			Vector3 p = TrainerPos;
			OutputArgument gz = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, p.X, p.Y, p.Z + 1.5f, gz, false)) p.Z = gz.GetResult<float>();
			else { if (d < 20f) GssiLog.Write("fight: нет земли у точки тренера"); return; }
			trainer = World.CreatePed(m, p);
			if (trainer == null) return;
			trainer.Heading = TrainerHeading;
			trainer.IsPersistent = true;
			trainer.BlockPermanentEvents = true;
			trainer.IsInvincible = true;
			Function.Call(Hash.SET_PED_CAN_RAGDOLL, trainer.Handle, false);
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, trainer.Handle, "world_human_muscle_flex", 0, true);
			m.MarkAsNoLongerNeeded();
			GssiLog.Write("fight: тренер создан " + p);
		}
		if (trainer == null || ringOn || lessonStyle >= 0 || menu > 0) return;
		if (me.IsInVehicle() || Game.IsPaused || Game.IsCutsceneActive) return;
		if (GssiHint.ModWindowOpen || Assistants.AskOpen || JailScript.Active || HostageScript.Holding) return;
		if (me.Position.DistanceTo(trainer.Position) > 2.3f) return;
		if (Function.Call<bool>(Hash.GET_MISSION_FLAG)) return;
		if (Game.Player.WantedLevel > 0) { GssiHint.Frame("Тренер: сначала оторвитесь от полиции."); return; }
		GssiHint.Frame("~INPUT_CONTEXT~ Тренер по боям");
		if (Game.IsControlJustPressed(Control.Context)) { menu = 1; row = 0; menuGuard = now + 400; }
	}

	private string LessonRow(int s)
	{
		int lv = Level(s);
		string n = StyleNames[s] + " — ур. " + lv + "/3";
		if (lv >= 3) return n + " (максимум)";
		int str = Math.Max(0, GetStat(Prefix(Game.Player.Character) + "STRENGTH"));
		long price = LessonPrice[lv];
		string need = NeedStrength[lv] > 0 ? ", сила ≥ " + NeedStrength[lv] + (str < NeedStrength[lv] ? " ~r~(у вас " + str + ")~s~" : "") : "";
		return n + ": урок $" + price.ToString("N0") + need;
	}

	private void MenuTick(Ped me, int now)
	{
		if (me.IsInVehicle() || me.IsRagdoll || Game.Player.WantedLevel > 0 || trainer == null || !trainer.Exists() || me.Position.DistanceTo(trainer.Position) > 4.5f)
		{ menu = 0; return; }
		int active = Active;
		string[] items =
		{
			LessonRow(0), LessonRow(1), LessonRow(2),
			"Действующий стиль: " + (active < 0 ? "нет" : StyleNames[active]) + " (Enter — сменить)",
			"Спарринг на ставку $" + BetPrice[0].ToString("N0") + " (новичок)",
			"Спарринг на ставку $" + BetPrice[1].ToString("N0") + " (боец)",
			"Спарринг на ставку $" + BetPrice[2].ToString("N0") + " (чемпион)",
			"Закрыть"
		};
		int idle = Math.Max(0, Today() - Math.Max(GetI("fight.last", Today()), 0));
		string rows = "";
		for (int i = 0; i < items.Length; i++) rows += (i == row ? "~y~> " : "   ") + items[i] + (i == row ? "~s~" : "") + "~n~";
		string head = "~b~ТРЕНЕР~s~  Сила: " + Strength(me) + (idle >= 3 ? "  (без тренировок " + idle + " дн.)" : "");
		GssiHint.Menu(head + "~n~" + rows + "Стрелки — выбор, Enter — выполнить, ПКМ — назад");
		Game.DisableControlThisFrame(Control.Phone);
		Game.DisableControlThisFrame(Control.Attack);
		Game.DisableControlThisFrame(Control.Aim);
		Game.DisableControlThisFrame(Control.Context);
		if (now < menuGuard) return;
		if (Game.IsControlJustPressed(Control.FrontendUp)) row = (row + items.Length - 1) % items.Length;
		else if (Game.IsControlJustPressed(Control.FrontendDown)) row = (row + 1) % items.Length;
		else if (Game.IsControlJustPressed(Control.FrontendCancel) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)Control.Aim) || Game.IsKeyPressed(System.Windows.Forms.Keys.Back))
		{ menu = 0; menuGuard = now + 600; }
		else if (Game.IsControlJustPressed(Control.FrontendAccept)) { Choose(me, row, now); menuGuard = now + 300; }
	}

	private void Choose(Ped me, int r, int now)
	{
		if (r <= 2) { StartLesson(me, r, now); return; }
		if (r == 3)
		{
			int cur = GetI("fight.style", -1);
			int next = -1;
			for (int k = 1; k <= 4; k++)
			{
				int c = (cur + k) % 4;
				if (c == 3) { next = -1; break; }
				if (Level(c) > 0) { next = c; break; }
			}
			SetI("fight.style", next);
			Save();
			GssiLog.Write("fight: действующий стиль " + (next < 0 ? "нет" : StyleNames[next]));
			GTA.UI.Notification.PostTicker("~g~Стиль:~s~ " + (next < 0 ? "без стиля" : StyleNames[next] + ", ур. " + Level(next)) + ".", false);
			return;
		}
		if (r <= 6) { StartRing(me, r - 4); return; }
		menu = 0;
	}

	private void StartLesson(Ped me, int style, int now)
	{
		int lv = Level(style);
		if (lv >= 3) { GTA.UI.Notification.PostTicker("~y~Тренер:~s~ у вас максимальный уровень этого стиля.", false); return; }
		int str = Strength(me);
		if (str < NeedStrength[lv]) { GTA.UI.Notification.PostTicker("~r~Тренер:~s~ слабоваты. Нужна сила " + NeedStrength[lv] + ", у вас " + str + ".", false); return; }
		if (GssiEconomy.Money < LessonPrice[lv]) { GTA.UI.Notification.PostTicker("~r~Не хватает денег~s~ на урок: $" + LessonPrice[lv].ToString("N0") + ".", false); return; }
		menu = 0;
		lessonStyle = style;
		lessonStart = now;
		lessonEnd = now + (20 + 5 * lv) * 1000;
		lessonSub = 0;
		lessonPos = me.Position;
		Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, me.Handle, StyleScen[style], 0, true);
		GssiLog.Write("fight: урок «" + StyleNames[style] + "» ур." + (lv + 1) + ", сила " + str);
	}

	private void StopLesson(bool done)
	{
		if (lessonStyle < 0) return;
		int style = lessonStyle;
		lessonStyle = -1;
		try { Ped me = Game.Player.Character; if (me != null && me.Exists()) me.Task.ClearAll(); } catch { }
		if (!done) { GTA.UI.Notification.PostTicker("~y~Тренер:~s~ урок прерван, деньги не списаны.", false); GssiLog.Write("fight: урок прерван"); }
	}

	private void LessonTick(Ped me, int now)
	{
		Game.DisableControlThisFrame(Control.Attack);
		Game.DisableControlThisFrame(Control.Aim);
		Game.DisableControlThisFrame(Control.Jump);
		Game.DisableControlThisFrame(Control.Enter);
		if (me.IsInVehicle() || me.IsRagdoll || Game.Player.WantedLevel > 0 || me.Position.DistanceTo(lessonPos) > 3f) { StopLesson(false); return; }
		if (now - lessonStart > 2500 && !Function.Call<bool>(Hash.IS_PED_ACTIVE_IN_SCENARIO, me.Handle)) { StopLesson(false); return; }
		if (Game.IsControlJustPressed(Control.Context) && now - lessonStart > 800) { StopLesson(false); return; }
		if (now >= lessonSub)
		{
			lessonSub = now + 900;
			GTA.UI.Screen.ShowSubtitle("~g~Урок: " + StyleNames[lessonStyle] + "~s~: ещё " + ((lessonEnd - now + 999) / 1000) + " с   (E — прервать)", 1000);
		}
		if (now < lessonEnd) return;
		int style = lessonStyle, lv = Level(style);
		long price = LessonPrice[lv];
		if (GssiEconomy.Money < price) { StopLesson(false); return; }
		GssiEconomy.Money -= price;
		SetI("fight.lv." + style, lv + 1);
		if (Active < 0) SetI("fight.style", style);
		SetI("fight.last", Today());
		Save();
		StopLesson(true);
		GTA.UI.Notification.PostTicker("~g~Урок оплачен:~s~ " + StyleNames[style] + ", уровень " + (lv + 1) + " (−$" + price.ToString("N0") + ").", false);
		GssiLog.Write("fight: куплен урок «" + StyleNames[style] + "» ур." + (lv + 1) + " за $" + price);
	}

	private bool Unarmed(Ped me)
	{
		return !me.IsInVehicle() && (int)me.Weapons.Current.Hash == UnarmedHash;
	}

	private float StrengthBonus(Ped me)
	{
		int s = Strength(me);
		return Math.Max(0f, Math.Min(1f, (s - StrengthFloor) / 80f)) * 0.25f;
	}

	private int EnemiesNear(Ped me)
	{
		int n = 0;
		foreach (Ped p in World.GetNearbyPeds(me, 8f))
			if (p != me && !p.IsDead && Function.Call<bool>(Hash.IS_PED_IN_COMBAT, p.Handle, me.Handle)) n++;
		return n;
	}

	private void ModTick(Ped me, int now)
	{
		bool mission = Function.Call<bool>(Hash.GET_MISSION_FLAG);
		if (mission || !Unarmed(me)) { ResetMods(); return; }
		int a = Active;
		float dmg = 1f + StrengthBonus(me), def = 1f;
		if (a >= 0)
		{
			int lv = Level(a);
			int prog = Math.Min(10, GetI("fight.prog." + a));
			dmg += prog * 0.01f;
			if (a == 0) { dmg *= 1f + 0.15f * lv; def = 1f - 0.1f * lv; }
			else if (a == 1) dmg *= 1f + 0.05f * lv;
			else
			{
				dmg *= 1f + 0.08f * lv;
				int en = EnemiesNear(me);
				if (en >= 2) dmg *= 1f + Math.Min(0.4f, 0.1f * (en - 1)) * (0.7f + 0.15f * lv);
			}
		}
		if (ringOn && ringPhase == 1) def *= ringLevel == 0 ? 0.8f : ringLevel == 1 ? 1f : 1.2f;
		if (modApplied && Math.Abs(dmg - lastDmg) < 0.01f && Math.Abs(def - lastDef) < 0.01f && now % 2000 > 300) return;
		Function.Call(Hash.SET_PLAYER_MELEE_WEAPON_DAMAGE_MODIFIER, Game.Player, dmg, true);
		Function.Call(Hash.SET_PLAYER_MELEE_WEAPON_DEFENSE_MODIFIER, Game.Player, def);
		if (!modApplied) GssiLog.Write("fight: модификаторы ×" + dmg.ToString("0.00") + " защита ×" + def.ToString("0.00"));
		modApplied = true; lastDmg = dmg; lastDef = def;
	}

	private void ResetMods()
	{
		if (!modApplied) return;
		modApplied = false; lastDmg = 1f; lastDef = 1f;
		try
		{
			Function.Call(Hash.SET_PLAYER_MELEE_WEAPON_DAMAGE_MODIFIER, Game.Player, 1f, true);
			Function.Call(Hash.SET_PLAYER_MELEE_WEAPON_DEFENSE_MODIFIER, Game.Player, 1f);
			GssiLog.Write("fight: модификаторы сброшены");
		}
		catch { }
	}

	private void HitTick(Ped me)
	{
		int a = Active;
		if (a < 1 || !Unarmed(me) || Function.Call<bool>(Hash.GET_MISSION_FLAG)) return;
		int lv = Level(a);
		foreach (Ped p in World.GetNearbyPeds(me, 3.5f))
		{
			if (p == me || p == trainer || p.IsDead) continue;
			if (!Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, p.Handle, me.Handle, true)) continue;
			Function.Call(Hash.CLEAR_ENTITY_LAST_DAMAGE_ENTITY, p.Handle);
			if (a == 1)
			{
				Vector3 toMe = (me.Position - p.Position); toMe.Z = 0; toMe.Normalize();
				Vector3 fw = p.ForwardVector; fw.Z = 0;
				bool behind = lv >= 3 && Vector3.Dot(fw, toMe) < -0.2f && !Function.Call<bool>(Hash.IS_PED_IN_COMBAT, p.Handle, me.Handle);
				if (behind || Game.IsControlPressed(Control.Duck) && lv >= 3 && !Function.Call<bool>(Hash.IS_PED_IN_COMBAT, p.Handle, me.Handle))
				{
					int ms = 9000;
					Function.Call(Hash.SET_PED_TO_RAGDOLL, p.Handle, ms, ms, 0, false, false, false);
					GssiLog.Write("fight: нокаут со спины (карате 3)");
				}
				else if (rnd.NextDouble() < 0.10 + 0.07 * lv)
				{
					int ms = 1500 + rnd.Next(1500);
					Function.Call(Hash.SET_PED_TO_RAGDOLL, p.Handle, ms, ms, 0, false, false, false);
					GssiLog.Write("fight: сбит с ног " + ms + " мс (карате " + lv + ")");
				}
			}
			else if (a == 2 && p != opp)
			{
				try
				{
					int w = (int)p.Weapons.Current.Hash;
					if (w != UnarmedHash && Function.Call<int>(Hash.GET_WEAPONTYPE_GROUP, w) == -1609580060 && rnd.NextDouble() < 0.15 + 0.15 * lv)
					{
						Function.Call(Hash.REMOVE_WEAPON_FROM_PED, p.Handle, w);
						GssiLog.Write("fight: обезоружен (драка " + lv + ")");
					}
				}
				catch { }
			}
		}
	}

	private void StartRing(Ped me, int lvl)
	{
		if (ringOn) return;
		if (Function.Call<bool>(Hash.GET_MISSION_FLAG)) { GTA.UI.Notification.PostTicker("~y~Тренер:~s~ сейчас не до спаррингов.", false); return; }
		long bet = BetPrice[lvl];
		if (GssiEconomy.Money < bet) { GTA.UI.Notification.PostTicker("~r~Не хватает денег~s~ на ставку $" + bet.ToString("N0") + ".", false); return; }
		if (me.Health < me.MaxHealth * 0.5f) { GTA.UI.Notification.PostTicker("~y~Тренер:~s~ вы ранены, подлечитесь.", false); return; }
		menu = 0;
		ringLevel = lvl;
		ringBet = bet;
		ringCenter = me.Position;
		ringCenter.Z = me.Position.Z;
		GssiEconomy.Money -= bet;
		ringOn = true;
		ringPhase = 0;
		phaseAt = Game.GameTime;
		outSince = 0;
		ringWin = false;
		wantedWas = false;
		oppModel = new Model(lvl == 2 ? "a_m_y_musclbeac_02" : lvl == 1 ? "a_m_y_beach_03" : "a_m_m_beach_01");
		oppModel.Request();
		Function.Call(Hash.SET_PED_CAN_SWITCH_WEAPON, me.Handle, false);
		Function.Call(Hash.SET_POLICE_IGNORE_PLAYER, Game.Player, true);
		policeIgnored = true;
		GssiLog.Write("fight: спарринг уровень " + (lvl + 1) + ", ставка $" + bet);
	}

	private void RingTick(Ped me, int now)
	{

		if ((int)me.Weapons.Current.Hash != UnarmedHash) me.Weapons.Select(WeaponHash.Unarmed);
		Game.DisableControlThisFrame(Control.SelectWeapon);
		Game.DisableControlThisFrame(Control.SelectNextWeapon);
		Game.DisableControlThisFrame(Control.SelectPrevWeapon);
		Game.DisableControlThisFrame(Control.WeaponWheelNext);
		Game.DisableControlThisFrame(Control.WeaponWheelPrev);
		Game.DisableControlThisFrame(Control.Enter);
		if (Function.Call<bool>(Hash.GET_MISSION_FLAG) || me.IsInVehicle()) { RingAbort("бой отменён", true); return; }
		if (Game.Player.WantedLevel > 0) Game.Player.WantedLevel = 0;
		DrawCircle();

		if (ringPhase == 0)
		{
			if (now - phaseAt > 8000) { RingAbort("не удалось выйти на ринг", true); return; }
			if (!oppModel.IsLoaded) return;
			SpawnRingPeds(me);
			ringPhase = 1; phaseAt = now; ringEndAt = now + 240000;
			GTA.UI.Screen.ShowSubtitle("~r~Бой!~s~ Держитесь в круге.", 2500);
			return;
		}
		if (ringPhase == 1)
		{
			if (opp == null || !opp.Exists()) { RingAbort("соперник пропал", true); return; }
			if (now > ringEndAt) { RingFinish(me, false, "время вышло — ничья, ставка потеряна"); return; }
			float dist = new Vector2(me.Position.X - ringCenter.X, me.Position.Y - ringCenter.Y).Length();
			if (dist > RingRadius)
			{
				if (outSince == 0) outSince = now;
				int left = 5 - (now - outSince) / 1000;
				GTA.UI.Screen.ShowSubtitle("~r~Вернитесь в круг!~s~ " + Math.Max(0, left) + " с", 300);
				if (now - outSince >= 5000) { RingFinish(me, false, "вы вышли за круг"); return; }
			}
			else outSince = 0;
			if (me.Health < me.MaxHealth * 0.2f) { RingFinish(me, false, "вы проиграли"); return; }
			bool downed = opp.IsDead || opp.Health < opp.MaxHealth * 0.15f;
			if (downed) { RingFinish(me, true, "победа"); return; }

			if (now % 3000 < 60 && !Function.Call<bool>(Hash.IS_PED_IN_COMBAT, opp.Handle, me.Handle))
				Function.Call(Hash.TASK_COMBAT_PED, opp.Handle, me.Handle, 0, 16);
			return;
		}

		if (now - phaseAt > 9000) RingCleanup(false);
	}

	private void SpawnRingPeds(Ped me)
	{
		Vector3 c = ringCenter;
		Vector3 dir = me.ForwardVector; dir.Z = 0; dir.Normalize();
		Vector3 op = c + dir * 4f;
		opp = World.CreatePed(oppModel, GroundAt(op, c.Z));
		if (opp != null)
		{
			int hp = ringLevel == 0 ? 180 : ringLevel == 1 ? 240 : 320;
			opp.MaxHealth = hp; opp.Health = hp;
			opp.IsPersistent = true;
			opp.Heading = (me.Position - opp.Position).ToHeading();
			Function.Call(Hash.REMOVE_ALL_PED_WEAPONS, opp.Handle, true);
			Function.Call(Hash.SET_PED_COMBAT_ABILITY, opp.Handle, ringLevel);
			Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, opp.Handle, 46, true);
			Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, opp.Handle, 5, true);
			Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, opp.Handle, 0, false);
			Function.Call(Hash.SET_PED_CAN_RAGDOLL, opp.Handle, true);
			Function.Call(Hash.TASK_COMBAT_PED, opp.Handle, me.Handle, 0, 16);
		}
		oppModel.MarkAsNoLongerNeeded();
		int n = 4 + rnd.Next(3);
		string[] models = { "a_m_y_beach_01", "a_f_y_beach_01", "a_m_y_beachvesp_01", "a_f_y_fitness_01", "a_m_y_musclbeac_02" };
		for (int i = 0; i < n; i++)
		{
			Model m = new Model(models[rnd.Next(models.Length)]);
			if (!m.Request(1500)) continue;
			float ang = (float)(i * 2 * Math.PI / n + rnd.NextDouble() * 0.3);
			Vector3 p = c + new Vector3((float)Math.Cos(ang) * 7.6f, (float)Math.Sin(ang) * 7.6f, 0f);
			Vector3 g = GroundAt(p, c.Z);
			if (Math.Abs(g.Z - c.Z) > 2.5f) { m.MarkAsNoLongerNeeded(); continue; }
			Ped sp = World.CreatePed(m, g);
			m.MarkAsNoLongerNeeded();
			if (sp == null) continue;
			sp.IsPersistent = true;
			sp.BlockPermanentEvents = true;
			sp.Heading = (c - g).ToHeading();
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, sp.Handle, "world_human_cheering", 0, true);
			crowd.Add(sp);
		}
		GssiLog.Write("fight: ринг: соперник " + (opp != null) + ", зрителей " + crowd.Count);
	}

	private static Vector3 GroundAt(Vector3 p, float refZ)
	{
		OutputArgument gz = new OutputArgument();
		if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, p.X, p.Y, refZ + 1.5f, gz, false)) return new Vector3(p.X, p.Y, gz.GetResult<float>());
		return new Vector3(p.X, p.Y, refZ);
	}

	private void DrawCircle()
	{
		for (int i = 0; i < 24; i++)
		{
			float a = (float)(i * Math.PI / 12.0);
			Vector3 p = ringCenter + new Vector3((float)Math.Cos(a) * RingRadius, (float)Math.Sin(a) * RingRadius, -0.9f);
			Function.Call(Hash.DRAW_MARKER, 28, p.X, p.Y, p.Z, 0f, 0f, 0f, 0f, 0f, 0f, 0.25f, 0.25f, 0.25f, 255, 200, 40, 160, false, false, 2, false, 0, 0, false);
		}
	}

	private void RingFinish(Ped me, bool win, string why)
	{
		ringPhase = 2; phaseAt = Game.GameTime;
		ringWin = win;
		if (opp != null && opp.Exists() && !opp.IsDead) { opp.Task.ClearAll(); Function.Call(Hash.TASK_STAND_STILL, opp.Handle, 9000); }
		if (win)
		{
			GssiEconomy.Money += ringBet * 2;
			int today = Today();
			SetI("fight.last", today);
			string extra = "";
			int a = Active;
			if (a >= 0 && GetI("fight.ring.day", -1) != today)
			{
				SetI("fight.ring.day", today);
				int pr = GetI("fight.prog." + a) + 1;
				SetI("fight.prog." + a, pr);
				extra = " Опыт стиля «" + StyleNames[a] + "»: " + Math.Min(10, pr) + "/10.";
			}
			Save();
			GTA.UI.Notification.PostTicker("~g~Победа!~s~ +$" + (ringBet * 2).ToString("N0") + "." + extra, false);
			GssiLog.Write("fight: победа, выигрыш $" + ringBet * 2 + extra);
		}
		else
		{

			try
			{
				me.Task.ClearAll();
				me.Health = Math.Max(me.Health, (int)(me.MaxHealth * 0.5f));
			}
			catch { }
			SetI("fight.last", Today());
			Save();
			GTA.UI.Notification.PostTicker("~r~Вы проиграли~s~ (" + why + "). Ставка $" + ringBet.ToString("N0") + " потеряна.", false);
			GssiLog.Write("fight: поражение — " + why);
		}
		ResetMods();
	}

	private void RingAbort(string why, bool refund)
	{
		if (refund && ringBet > 0 && ringPhase < 2) { GssiEconomy.Money += ringBet; GTA.UI.Notification.PostTicker("~y~Спарринг:~s~ " + why + ", ставка возвращена.", false); }
		GssiLog.Write("fight: спарринг прерван — " + why);
		RingCleanup(false);
	}

	private void RingCleanup(bool abort)
	{
		bool was = ringOn || opp != null || crowd.Count > 0 || policeIgnored;
		ringOn = false; ringPhase = 0; ringBet = 0;
		try { if (opp != null && opp.Exists()) opp.Delete(); } catch { }
		opp = null;
		foreach (Ped p in crowd) { try { if (p != null && p.Exists()) p.Delete(); } catch { } }
		crowd.Clear();
		try
		{
			if (policeIgnored) Function.Call(Hash.SET_POLICE_IGNORE_PLAYER, Game.Player, false);
			policeIgnored = false;
			Ped me = Game.Player.Character;
			if (me != null && me.Exists()) Function.Call(Hash.SET_PED_CAN_SWITCH_WEAPON, me.Handle, true);
		}
		catch { }
		if (was) GssiLog.Write("fight: ринг убран" + (abort ? " (аварийно)" : ""));
	}
}
