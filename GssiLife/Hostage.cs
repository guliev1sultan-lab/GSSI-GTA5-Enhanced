using System;
using System.Collections.Generic;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public sealed class HostageScript : Script
{

	public static Action<string, int> GiveItem;

	public static bool Holding { get; private set; }

	private const string Dict = "anim@gangops@hostage@";
	private const float MaxDist = 1.6f;

	private static readonly string[] LootIds = { "phone_cracked", "phone_old", "watch_cheap", "lighter", "sunglasses", "smartphone", "watch_gold" };
	private static readonly int[] LootW = { 28, 24, 20, 10, 8, 6, 4 };
	private static readonly string[] LootRu = { "телефон с трещиной", "старый телефон", "дешёвые часы", "зажигалку", "солнцезащитные очки", "смартфон", "золотые часы" };

	private readonly Random rnd = new Random();
	private readonly int civMale, civFemale;
	private readonly Dictionary<int, int> cooldown = new Dictionary<int, int>();
	private readonly List<int> softCops = new List<int>();

	private Ped held;
	private int heldAt, breakAt, nextCops, nextAnim;
	private bool offFile;
	private int nextFile, nextFind, nextClean;
	private Ped cand;
	private bool candHostage;

	private Ped pickPed;
	private int pickAt, pickChance;
	private bool errorLogged;

	public HostageScript()
	{
		civMale = Function.Call<int>(Hash.GET_HASH_KEY, "CIVMALE");
		civFemale = Function.Call<int>(Hash.GET_HASH_KEY, "CIVFEMALE");
		Interval = 0;
		Tick += OnTick;
		Aborted += (s, e) => { try { Drop(false, "выгрузка мода"); RestoreCops(); Holding = false; } catch { } };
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
				bool off = dir != null && File.Exists(Path.Combine(dir, "hostage-off.txt"));
				if (off != offFile) { offFile = off; GssiLog.Write("hostage: " + (off ? "выключено файлом hostage-off.txt" : "включено")); }
			}
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || me.IsDead || Game.IsPaused || Game.IsCutsceneActive || Game.IsLoading)
			{
				if (held != null) Drop(false, "игрок выведен из строя");
				pickPed = null;
				return;
			}
			if (offFile) { if (held != null) Drop(false, "выключено"); pickPed = null; return; }

			if (held != null) { HoldTick(me, now); return; }
			if (pickPed != null) { PickTick(me, now); return; }

			if (now >= nextClean)
			{
				nextClean = now + 60000;
				List<int> old = new List<int>();
				foreach (KeyValuePair<int, int> kv in cooldown) if (kv.Value < now) old.Add(kv.Key);
				foreach (int k in old) cooldown.Remove(k);
			}

			if (!CanAct(me)) { cand = null; return; }
			if (now >= nextFind)
			{
				nextFind = now + 120;
				FindCandidate(me, now);
			}
			if (cand == null || !cand.Exists() || cand.IsDead) { cand = null; return; }
			if (cand.Position.DistanceTo(me.Position) > MaxDist + 0.4f) { cand = null; return; }
			if (candHostage)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Взять в заложники");
				if (Game.IsControlJustPressed(Control.Context)) Take(me, cand, now);
			}
			else
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Обчистить карман");
				if (Game.IsControlJustPressed(Control.Context)) StartPick(me, cand, now);
			}
		}
		catch (Exception ex)
		{
			if (!errorLogged) { errorLogged = true; GssiLog.Write("hostage: ошибка " + ex); }
			try { if (held != null) Drop(false, "ошибка"); } catch { }
			pickPed = null;
		}
	}

	private static bool CanAct(Ped me)
	{
		if (me.IsInVehicle() || me.IsRagdoll || me.IsJumping || me.IsFalling || me.IsClimbing || me.IsSwimming) return false;
		if (Function.Call<bool>(Hash.IS_PLAYER_FREE_AIMING, Game.Player.Handle)) return false;
		if (Function.Call<bool>(Hash.IS_PED_SHOOTING, me.Handle)) return false;
		if (GssiHint.ModWindowOpen || Assistants.AskOpen) return false;
		if (JailScript.Active) return false;
		return true;
	}

	private static bool PistolInHand(Ped me)
	{
		Weapon w = me.Weapons.Current;
		if (w == null) return false;
		return w.Group == WeaponGroup.Pistol && w.Ammo > 0;
	}

	private static bool Unarmed(Ped me)
	{
		Weapon w = me.Weapons.Current;
		if (w == null) return true;
		return w.Group == WeaponGroup.Unarmed || w.Group == WeaponGroup.Melee;
	}

	private bool IsCivilian(Ped p)
	{
		if (p == null || !p.Exists() || p.IsDead || !p.IsHuman || p == Game.Player.Character) return false;
		if (p.IsInVehicle() || p.IsRagdoll || p.IsInCombat || p.IsFleeing || p.IsInjured) return false;
		if (Function.Call<bool>(Hash.IS_ENTITY_A_MISSION_ENTITY, p.Handle)) return false;
		if (Function.Call<bool>(Hash.IS_ENTITY_ATTACHED, p.Handle)) return false;
		int type = Function.Call<int>(Hash.GET_PED_TYPE, p.Handle);
		if (type != 4 && type != 5) return false;
		int group = Function.Call<int>(Hash.GET_PED_RELATIONSHIP_GROUP_HASH, p.Handle);
		if (group != civMale && group != civFemale) return false;
		int rel = Function.Call<int>(Hash.GET_RELATIONSHIP_BETWEEN_PEDS, p.Handle, Game.Player.Character.Handle);
		return rel < 4 || rel > 5;
	}

	private static bool BehindHim(Ped me, Ped p)
	{
		Vector3 toMe = me.Position - p.Position;
		if (Math.Abs(toMe.Z) > 1.3f) return false;
		toMe.Z = 0f;
		float d = toMe.Length();
		if (d > MaxDist || d < 0.05f) return false;
		toMe.Normalize();
		Vector3 pf = p.ForwardVector; pf.Z = 0f;
		if (pf.Length() < 0.01f) return false;
		pf.Normalize();
		if (Vector3.Dot(pf, toMe) > -0.45f) return false;
		Vector3 mf = me.ForwardVector; mf.Z = 0f;
		if (mf.Length() < 0.01f) return false;
		mf.Normalize();
		return Vector3.Dot(mf, -toMe) > 0.55f;
	}

	private void FindCandidate(Ped me, int now)
	{
		cand = null;
		bool pistol = PistolInHand(me);
		bool stealth = Function.Call<bool>(Hash.GET_PED_STEALTH_MOVEMENT, me.Handle);
		bool hostageMode = pistol;
		bool pickMode = !pistol && stealth && Unarmed(me);
		if (!hostageMode && !pickMode) return;
		Ped best = null;
		float bestD = MaxDist + 1f;
		foreach (Ped p in World.GetNearbyPeds(me, 2.4f))
		{
			if (!IsCivilian(p)) continue;
			if (cooldown.TryGetValue(p.Handle, out int until) && until > now) continue;
			if (!BehindHim(me, p)) continue;
			float d = p.Position.DistanceTo(me.Position);
			if (d < bestD) { bestD = d; best = p; }
		}
		cand = best;
		candHostage = hostageMode;
	}

	private static bool LoadAnim(string dict, int ms = 900)
	{
		Function.Call(Hash.REQUEST_ANIM_DICT, dict);
		int t0 = Game.GameTime;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict) && Game.GameTime - t0 < ms) Script.Wait(0);
		return Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict);
	}

	private static void Play(Ped p, string dict, string anim, int ms, int flag)
	{
		Function.Call(Hash.TASK_PLAY_ANIM, p.Handle, dict, anim, 8f, -8f, ms, flag, 0f, false, false, false);
	}

	private void Take(Ped me, Ped p, int now)
	{
		cooldown[p.Handle] = now + 8000;
		if (!LoadAnim(Dict))
		{
			GssiLog.Write("hostage: анимации " + Dict + " не загрузились — не берём");
			return;
		}
		held = p;
		heldAt = now;
		breakAt = now + 40000 + rnd.Next(20000);
		Holding = true;
		try
		{
			p.IsPersistent = true;
			p.BlockPermanentEvents = true;
			Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, p.Handle, true);
			Function.Call(Hash.SET_PED_CAN_RAGDOLL, p.Handle, false);
			p.Task.ClearAllImmediately();
			p.Heading = me.Heading;
			Function.Call(Hash.ATTACH_ENTITY_TO_ENTITY, p.Handle, me.Handle, 0, -0.24f, 0.11f, 0f, 0.5f, 0.5f, 0f, false, false, false, false, 2, false);
			Play(me, Dict, "perp_idle", -1, 49);
			Play(p, Dict, "victim_idle", -1, 49);
			Function.Call(Hash.PLAY_PED_AMBIENT_SPEECH_NATIVE, p.Handle, "GENERIC_FRIGHTENED_HIGH", "SPEECH_PARAMS_FORCE_NORMAL");
		}
		catch (Exception ex) { GssiLog.Write("hostage: ошибка захвата " + ex.Message); }
		GTA.UI.Notification.PostTicker("~r~Заложник:~s~ вы держите человека. E — отпустить. Полиция стреляет реже, пока он у вас.", false);
		GssiLog.Write("hostage: взят в заложники (ped " + p.Handle + "), вырвется через " + (breakAt - now) / 1000 + " с");
		nextCops = 0;
		nextAnim = now + 500;
	}

	private void HoldTick(Ped me, int now)
	{
		Ped p = held;
		if (p == null || !p.Exists() || p.IsDead) { Drop(false, "заложник погиб или исчез"); return; }
		if (me.IsInVehicle() || me.IsRagdoll || me.IsFalling) { Drop(true, "вы упали или сели в машину"); return; }
		if (now >= breakAt) { Drop(true, "заложник вырвался сам"); return; }
		if (!PistolInHand(me)) { Drop(true, "пистолет убран"); return; }

		Game.DisableControlThisFrame(Control.Attack);
		Game.DisableControlThisFrame(Control.Attack2);
		Game.DisableControlThisFrame(Control.Aim);
		Game.DisableControlThisFrame(Control.MeleeAttackLight);
		Game.DisableControlThisFrame(Control.MeleeAttackHeavy);
		Game.DisableControlThisFrame(Control.MeleeAttackAlternate);
		Game.DisableControlThisFrame(Control.MeleeBlock);
		Game.DisableControlThisFrame(Control.Sprint);
		Game.DisableControlThisFrame(Control.Jump);
		Game.DisableControlThisFrame(Control.Enter);
		Game.DisableControlThisFrame(Control.Cover);
		Game.DisableControlThisFrame(Control.SelectWeapon);
		Game.DisableControlThisFrame(Control.WeaponWheelNext);
		Game.DisableControlThisFrame(Control.WeaponWheelPrev);
		Game.DisableControlThisFrame(Control.Reload);
		Function.Call(Hash.DISABLE_PLAYER_FIRING, Game.Player.Handle, true);
		Game.Player.SetRunSpeedMultThisFrame(0.75f);

		if (now >= nextAnim)
		{
			nextAnim = now + 600;
			if (!Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM, me.Handle, Dict, "perp_idle", 3)) Play(me, Dict, "perp_idle", -1, 49);
			if (!Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM, p.Handle, Dict, "victim_idle", 3)) Play(p, Dict, "victim_idle", -1, 49);
		}
		if (now >= nextCops)
		{
			nextCops = now + 800;
			SoftenCops(me);
		}

		int left = (breakAt - now) / 1000;
		GssiHint.Frame("~INPUT_CONTEXT~ Отпустить заложника (вырвется через " + left + " с)");
		if (Game.IsControlJustPressed(Control.Context)) Drop(true, "вы отпустили заложника");
	}

	private void SoftenCops(Ped me)
	{
		foreach (Ped c in World.GetNearbyPeds(me, 70f))
		{
			if (c == null || !c.Exists() || c.IsDead) continue;
			int type = Function.Call<int>(Hash.GET_PED_TYPE, c.Handle);
			if (type != 6 && type != 27) continue;
			if (softCops.Contains(c.Handle)) continue;
			softCops.Add(c.Handle);
			Function.Call(Hash.SET_PED_SHOOT_RATE, c.Handle, 8);
			Function.Call(Hash.SET_PED_ACCURACY, c.Handle, 2);
		}
	}

	private void RestoreCops()
	{
		foreach (int h in softCops)
		{
			try
			{
				if (!Function.Call<bool>(Hash.DOES_ENTITY_EXIST, h)) continue;
				Function.Call(Hash.SET_PED_SHOOT_RATE, h, 100);
				Function.Call(Hash.SET_PED_ACCURACY, h, 40);
			}
			catch { }
		}
		softCops.Clear();
	}

	private void Drop(bool animate, string why)
	{
		Ped p = held;
		held = null;
		Holding = false;
		RestoreCops();
		Ped me = Game.Player.Character;
		try
		{
			if (me != null && me.Exists())
			{
				Function.Call(Hash.CLEAR_PED_SECONDARY_TASK, me.Handle);
				me.Task.ClearAnimation(Dict, "perp_idle");
			}
			if (p != null && p.Exists())
			{
				Function.Call(Hash.DETACH_ENTITY, p.Handle, true, false);
				p.Task.ClearAnimation(Dict, "victim_idle");
				Function.Call(Hash.SET_PED_CAN_RAGDOLL, p.Handle, true);
				Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, p.Handle, false);
				p.BlockPermanentEvents = false;
				if (!p.IsDead)
				{
					if (animate && me != null && me.Exists() && Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, Dict))
					{
						Play(me, Dict, "shove_var_a", 900, 48);
						Play(p, Dict, "shoved_back", 900, 48);
					}
					Function.Call(Hash.PLAY_PED_AMBIENT_SPEECH_NATIVE, p.Handle, "GENERIC_SHOCKED_HIGH", "SPEECH_PARAMS_FORCE_NORMAL");
					if (me != null && me.Exists()) Function.Call(Hash.TASK_SMART_FLEE_PED, p.Handle, me.Handle, 120f, 25000, false, false);
					Function.Call(Hash.SET_PED_KEEP_TASK, p.Handle, true);
				}
				p.IsPersistent = false;
				p.MarkAsNoLongerNeeded();
				cooldown[p.Handle] = Game.GameTime + 120000;
			}
		}
		catch (Exception ex) { GssiLog.Write("hostage: ошибка отпускания " + ex.Message); }
		if (animate) GTA.UI.Notification.PostTicker("~y~Заложник:~s~ " + why + ".", false);
		GssiLog.Write("hostage: конец — " + why);
	}

	private void StartPick(Ped me, Ped p, int now)
	{
		cooldown[p.Handle] = now + 300000;
		int chance = 82;
		Vector3 toMe = me.Position - p.Position; toMe.Z = 0f;
		if (toMe.Length() > 0.05f) toMe.Normalize();
		Vector3 pf = p.ForwardVector; pf.Z = 0f;
		if (pf.Length() > 0.01f) pf.Normalize();
		bool looks = Vector3.Dot(pf, toMe) > 0.2f;
		if (looks) chance -= 45;
		if (p.Velocity.Length() > 0.6f) chance -= 8;
		int witnesses = 0;
		foreach (Ped w in World.GetNearbyPeds(me, 16f))
		{
			if (w == null || !w.Exists() || w.IsDead || w == p || w == me) continue;
			int type = Function.Call<int>(Hash.GET_PED_TYPE, w.Handle);
			bool cop = type == 6 || type == 27;
			if (!cop && type != 4 && type != 5) continue;
			if (w.IsInVehicle()) continue;
			Vector3 wf = w.ForwardVector; wf.Z = 0f;
			Vector3 wm = me.Position - w.Position; wm.Z = 0f;
			if (wf.Length() < 0.01f || wm.Length() < 0.05f) continue;
			wf.Normalize(); wm.Normalize();
			if (Vector3.Dot(wf, wm) < 0.25f) continue;
			if (!Function.Call<bool>(Hash.HAS_ENTITY_CLEAR_LOS_TO_ENTITY, w.Handle, me.Handle, 17)) continue;
			witnesses++;
			chance -= cop ? 25 : 10;
		}
		pickChance = Math.Max(8, Math.Min(90, chance));
		pickPed = p;
		pickAt = now;
		if (LoadAnim("mp_common", 600)) Play(me, "mp_common", "givetake1_a", 2000, 49);
		GssiLog.Write("pickpocket: попытка, шанс " + pickChance + "% (смотрит " + (looks ? "да" : "нет") + ", свидетелей " + witnesses + ")");
	}

	private void PickTick(Ped me, int now)
	{
		Ped p = pickPed;
		if (p == null || !p.Exists() || p.IsDead || me.IsInVehicle() || me.IsRagdoll
			|| p.Position.DistanceTo(me.Position) > 2.2f
			|| !Function.Call<bool>(Hash.GET_PED_STEALTH_MOVEMENT, me.Handle))
		{
			me.Task.ClearAnimation("mp_common", "givetake1_a");
			pickPed = null;
			GssiLog.Write("pickpocket: прервано (отошли или вышли из скрытного режима)");
			return;
		}
		Game.DisableControlThisFrame(Control.Sprint);
		Game.DisableControlThisFrame(Control.Attack);
		Game.DisableControlThisFrame(Control.Aim);
		int left = 2000 - (now - pickAt);
		GssiHint.Frame("Обчищаете карман… " + (left > 0 ? left / 100 / 10f + " с" : ""), false);
		if (left > 0) return;
		pickPed = null;
		me.Task.ClearAnimation("mp_common", "givetake1_a");
		bool ok = rnd.Next(100) < pickChance;
		if (ok) PickSuccess(me, p); else PickFail(me, p);
	}

	private void PickSuccess(Ped me, Ped p)
	{
		int cash = 20 + rnd.Next(381);
		cash = Math.Min(cash, 20 + rnd.Next(120) + rnd.Next(262));
		string itemId = null, itemRu = null;
		if (GiveItem != null && rnd.Next(100) < 20)
		{
			int sum = 0; foreach (int w in LootW) sum += w;
			int r = rnd.Next(sum);
			for (int i = 0; i < LootIds.Length; i++) { r -= LootW[i]; if (r < 0) { itemId = LootIds[i]; itemRu = LootRu[i]; break; } }
		}
		if (itemId != null)
		{
			try { GiveItem(itemId, 1); }
			catch (Exception ex) { GssiLog.Write("pickpocket: предмет не выдан " + ex.Message); itemId = null; }
		}
		if (itemId != null)
		{
			GTA.UI.Notification.PostTicker("~g~Карманник:~s~ вы вытащили " + itemRu + ".", false);
			GssiLog.Write("pickpocket: успех, предмет " + itemId);
		}
		else
		{
			GssiEconomy.Money += cash;
			GTA.UI.Notification.PostTicker("~g~Карманник:~s~ в кармане было $" + cash + ".", false);
			GssiLog.Write("pickpocket: успех, $" + cash);
		}
	}

	private void PickFail(Ped me, Ped p)
	{
		int r = rnd.Next(100);
		try
		{
			Function.Call(Hash.PLAY_PED_AMBIENT_SPEECH_NATIVE, p.Handle, "GENERIC_SHOCKED_HIGH", "SPEECH_PARAMS_FORCE_SHOUTED");
			p.Task.ClearAllImmediately();
			if (r < 40)
			{
				Function.Call(Hash.TASK_SMART_FLEE_PED, p.Handle, me.Handle, 100f, 15000, false, false);
				GTA.UI.Notification.PostTicker("~r~Карманник:~s~ он заметил руку в кармане и закричал!", false);
				GssiLog.Write("pickpocket: провал — крик");
			}
			else if (r < 75)
			{
				Function.Call(Hash.TASK_COMBAT_PED, p.Handle, me.Handle, 0, 16);
				GTA.UI.Notification.PostTicker("~r~Карманник:~s~ он заметил вас и лезет в драку!", false);
				GssiLog.Write("pickpocket: провал — драка");
			}
			else
			{
				Function.Call(Hash.TASK_SMART_FLEE_PED, p.Handle, me.Handle, 100f, 15000, false, false);
				if (Game.Player.WantedLevel < 1) Game.Player.WantedLevel = 1;
				GTA.UI.Notification.PostTicker("~r~Карманник:~s~ кто-то увидел кражу — вызвали полицию (1 звезда).", false);
				GssiLog.Write("pickpocket: провал — 1 звезда");
			}
		}
		catch (Exception ex) { GssiLog.Write("pickpocket: ошибка провала " + ex.Message); }
	}
}
