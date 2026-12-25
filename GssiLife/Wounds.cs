using System;
using System.Globalization;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;
using Control = GTA.Control;

namespace GssiLife;

public sealed class WoundsScript : Script
{

	internal static readonly Vector3 HealPos = new Vector3(307.3065f, -589.9595f, 43.302f);
	internal const int HospitalFee = 500, AmbulanceFee = 300;
	private static readonly Vector3 RingTrainer = new Vector3(-1207.0f, -1564.0f, 4.61f);
	private const int DayMs = 2880000;

	private static readonly int[] LegBones = { 58271, 63931, 14201, 51826, 36864, 52301 };
	private static readonly int[] ArmBones = { 45509, 61163, 18905, 40269, 28252, 57005 };
	private static readonly int[] KnifeHashes = { unchecked((int)2578778090u), unchecked((int)2460120199u), -538741184, -581044007 };

	internal static bool Leg, Arm, Bleed;
	internal static bool AnyWound => Leg || Arm || Bleed;
	private int guns, endAt;
	private bool off, wasOff, suspendedLogged, clipSet, shaking, loaded;
	private int lastHealth, nextSlow, nextBleed, nextDrop, nextInfo, nextSave, errAt, nextAmb;
	private readonly Random rnd = new Random();
	private bool healPrev;

	public WoundsScript()
	{
		Interval = 0;
		Tick += OnTick;
		Aborted += (s, e) => { try { StopEffects(Game.Player.Character); } catch { } };
	}

	private static PlayerState St { get { return GssiLifeScript.Instance?.StateForMenu; } }

	private void Err(string where, Exception ex)
	{
		if (Game.GameTime < errAt) return;
		errAt = Game.GameTime + 10000;
		GssiLog.Write("wounds: " + where + " " + ex.GetType().Name + ": " + ex.Message);
	}

	private bool Suspended(Ped me)
	{
		if (Function.Call<bool>(Hash.GET_MISSION_FLAG)) return true;
		if (JailScript.Active) return true;
		if (me.Position.DistanceTo2D(RingTrainer) < 80f) return true;
		return false;
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			if (Game.IsLoading) return;
			PlayerState st = St;
			if (st == null) return;
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists()) return;
			int now = Game.GameTime;
			if (!loaded) { loaded = true; Load(st, now); lastHealth = me.Health; }
			if (now >= nextSlow)
			{
				nextSlow = now + 200;
				bool o = false;
				try { string d = GssiLog.Dir; o = d != null && File.Exists(Path.Combine(d, "wounds-off.txt")); } catch { }
				off = o;
				if (off != wasOff) { wasOff = off; GssiLog.Write("wounds: " + (off ? "выключено файлом wounds-off.txt" : "включено")); if (off) StopEffects(me); }
				Slow(st, me, now);
			}
			if (off) return;
			Frame(me);
		}
		catch (Exception ex) { Err("tick", ex); }
	}

	private void Load(PlayerState st, int now)
	{
		try
		{
			if (!st.Data.TryGetValue("wounds.state", out string s) || string.IsNullOrEmpty(s)) return;
			string[] f = s.Split(',');
			if (f.Length < 5) return;
			Leg = f[0] == "1"; Arm = f[1] == "1"; Bleed = f[2] == "1";
			int.TryParse(f[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out guns);
			int.TryParse(f[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int rem);
			endAt = now + Math.Max(0, Math.Min(DayMs, rem));
			if (AnyWound) GssiLog.Write("wounds: загружено — нога " + Leg + ", рука " + Arm + ", кровотечение " + Bleed + ", осталось " + rem / 1000 + " с");
		}
		catch { }
	}

	private void SaveState(bool force)
	{
		try
		{
			PlayerState st = St;
			if (st == null) return;
			int rem = AnyWound ? Math.Max(0, endAt - Game.GameTime) : 0;
			st.Data["wounds.state"] = (Leg ? "1" : "0") + "," + (Arm ? "1" : "0") + "," + (Bleed ? "1" : "0") + "," + guns.ToString(CultureInfo.InvariantCulture) + "," + rem.ToString(CultureInfo.InvariantCulture);
			if (force) GssiLifeScript.Instance?.SaveNow();
		}
		catch { }
	}

	internal static void Short(string text)
	{
		try { GTA.UI.Screen.ShowSubtitle(text, 2500); } catch { }
	}

	private void Clear(Ped me, string why)
	{
		bool had = AnyWound;
		Leg = Arm = Bleed = false;
		guns = 0;
		StopEffects(me);
		SaveState(had);
		if (had) GssiLog.Write("wounds: вылечено (" + why + ")");
	}

	private void Slow(PlayerState st, Ped me, int now)
	{
		if (off) return;
		if (me.IsDead) { if (AnyWound) Clear(me, "смерть"); lastHealth = 0; return; }
		int hp = me.Health, max = Math.Max(1, me.MaxHealth);
		bool susp = Suspended(me);
		if (susp)
		{
			if (!suspendedLogged) { suspendedLogged = true; StopEffects(me); }
			lastHealth = hp;
			return;
		}
		suspendedLogged = false;

		int rise = hp - lastHealth;
		if (AnyWound && lastHealth > 0 && rise >= 20)
		{
			bool kit = rise >= 60 || hp >= max - 1;
			if (kit) { Clear(me, "аптечка"); Short("~g~Аптечка:~s~ ранения обработаны"); }
			else if (Bleed || Arm)
			{
				Bleed = false; Arm = false; StopShake();
				if (!Leg) guns = 0;
				SaveState(true);
				GssiLog.Write("wounds: перевязка — кровотечение и рука сняты");
				Short("~g~Бинт:~s~ кровотечение остановлено");
			}
		}

		if (hp < lastHealth - 1) OnDamage(me, hp, max, now);
		lastHealth = hp;

		if (AnyWound && now >= endAt) { Clear(me, "прошло само"); Short("Ранения зажили"); }

		if (Bleed && now >= nextBleed)
		{
			nextBleed = now + 2500;
			if (hp > max / 10 + 1) me.Health = hp - 1;
			if (now >= nextDrop && me.Speed > 0.3f)
			{
				nextDrop = now + 3000;
				try
				{
					Vector3 p = me.Position;
					Function.Call(Hash.ADD_DECAL, 1010, p.X, p.Y, p.Z - 0.9f, 0f, 0f, -1f, 0f, 1f, 0f, 0.35f, 0.35f, 0.4f, 0f, 0f, 1f, 20f, false, false, false);
				}
				catch { }
			}
		}

		if (AnyWound || hp < max) AmbulanceScan(me, now); else ambNear = false;
		ApplyClip(me);
	}

	private void OnDamage(Ped me, int hp, int max, int now)
	{
		bool gun = Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_WEAPON, me.Handle, 0, 2);
		bool knife = false;
		foreach (int h in KnifeHashes) if (h != 0 && Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_WEAPON, me.Handle, h, 0)) { knife = true; break; }
		if (!gun && !knife) { ClearDamage(me); return; }
		int bone = 0;
		try { OutputArgument o = new OutputArgument(); if (Function.Call<bool>(Hash.GET_PED_LAST_DAMAGE_BONE, me.Handle, o)) bone = o.GetResult<int>(); } catch { }
		ClearDamage(me);
		bool before = AnyWound;
		string part = "тело";
		if (Array.IndexOf(LegBones, bone) >= 0) { part = "нога"; if (!Leg) { Leg = true; Short("~r~Ранение:~s~ нога — хромаете"); } }
		else if (Array.IndexOf(ArmBones, bone) >= 0) { part = "рука"; if (!Arm) { Arm = true; Short("~r~Ранение:~s~ рука — дрожит прицел"); } }
		if (gun) guns++;
		bool heavy = hp < max * 0.35f || guns >= 2;
		if (heavy && (gun || knife) && !Bleed) { Bleed = true; nextBleed = now + 2500; Short("~r~Тяжёлое ранение:~s~ кровотечение. Нужен бинт или врач"); }
		if (AnyWound)
		{
			if (!before) endAt = now + DayMs;
			SaveState(!before || true);
			GssiLog.Write("wounds: " + (gun ? "пуля" : "нож") + " → " + part + " (кость " + bone + "), здоровье " + hp + "/" + max + ", пуль " + guns + ", нога " + Leg + ", рука " + Arm + ", кровотечение " + Bleed);
		}
	}

	private static void ClearDamage(Ped me)
	{
		try { Function.Call(Hash.CLEAR_PED_LAST_DAMAGE_BONE, me.Handle); } catch { }
		try { Function.Call(Hash.CLEAR_ENTITY_LAST_WEAPON_DAMAGE, me.Handle); } catch { }
	}

	private void ApplyClip(Ped me)
	{
		if (Leg && !clipSet)
		{
			try
			{
				Function.Call(Hash.REQUEST_ANIM_SET, "move_m@injured");
				if (Function.Call<bool>(Hash.HAS_ANIM_SET_LOADED, "move_m@injured"))
				{
					Function.Call(Hash.SET_PED_MOVEMENT_CLIPSET, me.Handle, "move_m@injured", 0.5f);
					clipSet = true;
				}
			}
			catch { }
		}
		else if (!Leg && clipSet) StopClip(me);
	}

	private void StopClip(Ped me)
	{
		try { Function.Call(Hash.RESET_PED_MOVEMENT_CLIPSET, me.Handle, 0.5f); } catch { }
		clipSet = false;
	}

	private void StopShake()
	{
		if (!shaking) return;
		try { Function.Call(Hash.STOP_GAMEPLAY_CAM_SHAKING, true); } catch { }
		shaking = false;
	}

	private void StopEffects(Ped me)
	{
		if (me == null || !me.Exists()) return;
		if (clipSet) StopClip(me);
		StopShake();
		try { Function.Call(Hash.SET_RUN_SPRINT_MULTIPLIER_FOR_PLAYER, Game.Player.Handle, 1f); } catch { }
	}

	private void Frame(Ped me)
	{
		if (me.IsDead || Suspended(me)) return;
		if (Leg) Function.Call(Hash.SET_RUN_SPRINT_MULTIPLIER_FOR_PLAYER, Game.Player.Handle, 0.75f);
		if (Arm)
		{
			bool aim = me.IsAiming || me.IsShooting;
			if (aim && !shaking) { Function.Call(Hash.SHAKE_GAMEPLAY_CAM, "HAND_SHAKE", 0.35f); shaking = true; }
			else if (!aim && shaking) StopShake();
		}
		HealPointTick(St, me, Game.GameTime);
		if (ambNear) AmbulanceKey(me);
		if (Bleed)
		{

			float pulse = 0.5f + 0.5f * (float)Math.Sin(Game.GameTime / 450.0);
			int a = 14 + (int)(18 * pulse);
			Function.Call(Hash.DRAW_RECT, 0.5f, 0.5f, 1f, 1f, 150, 0, 0, a);
		}
	}

	private void HealPointTick(PlayerState st, Ped me, int now)
	{

		if (me.Position.DistanceTo2D(HealPos) > 14f) return;
		if (Math.Abs(me.Position.Z - HealPos.Z) > 3f) return;
		int myInt = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle);
		if (myInt == 0) return;
		int hospital = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, HealPos.X, HealPos.Y, HealPos.Z);
		if (hospital == 0 || hospital != myInt) return;
		World.DrawMarker(MarkerType.Cylinder, new Vector3(HealPos.X, HealPos.Y, HealPos.Z - 1f), Vector3.Zero, Vector3.Zero, new Vector3(1.2f, 1.2f, 0.5f), System.Drawing.Color.FromArgb(110, 90, 220, 120));
		if (me.Position.DistanceTo2D(HealPos) > 1.8f) return;
		if (me.IsInVehicle() || me.IsInCombat || GssiHint.ModWindowOpen) return;
		GssiHint.Frame("~INPUT_CONTEXT~ Лечение $" + HospitalFee.ToString(CultureInfo.InvariantCulture));
		bool pressed = Game.IsControlJustPressed(Control.Context);
		if (!pressed || !ClickGuard.Allow("wounds-heal", 1200)) return;
		if (ZombiesScript.NearZombie(HealPos, 6f)) { Short("~r~Врач не может подойти: рядом зомби"); return; }
		DoHeal(me, HospitalFee, "больница");
	}

	private void DoHeal(Ped me, int fee, string where)
	{
		if (!AnyWound && me.Health >= me.MaxHealth) { Short("Вы здоровы"); return; }
		if (GssiEconomy.Money < fee) { Short("~r~Не хватает денег~s~ на лечение ($" + fee.ToString(CultureInfo.InvariantCulture) + ")"); return; }
		GssiEconomy.Money -= fee;
		me.Health = me.MaxHealth;
		Clear(me, where);
		lastHealth = me.Health;
		GssiLog.Write("wounds: лечение (" + where + ") за $" + fee.ToString(CultureInfo.InvariantCulture));
		Short("~g~Вылечен.~s~ Списано $" + fee.ToString(CultureInfo.InvariantCulture));
	}

	private bool ambNear;
	private void AmbulanceScan(Ped me, int now)
	{
		if (now < nextAmb) return;
		nextAmb = now + 400;
		ambNear = false;
		if (me.IsInVehicle() || me.IsInCombat) return;
		Vehicle amb = null;
		try
		{
			foreach (Vehicle v in World.GetNearbyVehicles(me.Position, 5f))
				if (v != null && v.Exists() && v.Model.Hash == unchecked((int)Function.Call<uint>(Hash.GET_HASH_KEY, "ambulance"))) { amb = v; break; }
		}
		catch { }
		ambNear = amb != null;
	}

	private void AmbulanceKey(Ped me)
	{
		if (me.IsInVehicle() || me.IsInCombat || GssiHint.ModWindowOpen) return;
		GssiHint.Frame("~INPUT_CONTEXT~ Скорая: осмотр $" + AmbulanceFee.ToString(CultureInfo.InvariantCulture));
		if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("wounds-amb", 1200)) DoHeal(me, AmbulanceFee, "скорая");
	}
}
