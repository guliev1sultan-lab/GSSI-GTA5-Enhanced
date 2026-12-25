using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Items;

public class RpRunner
{
	private RpAction current;

	private float endsAt;

	private float startedAt;

	private Prop prop;

	private int scenarioTries;

	private float scenarioCheckAt = float.MaxValue;

	private const int MaxScenarioTries = 6;

	private string fx;

	private float fxEndsAt;

	private float speedUntil;

	private float guardUntil;

	private bool speedOn;

	private bool guardOn;

	private string propOverride;

	public bool Busy => current != null;

	public bool PlayingInstrument
	{
		get
		{
			if (current != null)
			{
				return current.Instrument;
			}
			return false;
		}
	}

	public string BuffText
	{
		get
		{
			List<string> list = new List<string>();
			if (speedOn)
			{
				list.Add(string.Format("{0} {1}", Loc.T("buff.speed"), Math.Ceiling(speedUntil - GSSI.Ui.Ui.Time)));
			}
			if (guardOn)
			{
				list.Add(string.Format("{0} {1}", Loc.T("buff.guard"), Math.Ceiling(guardUntil - GSSI.Ui.Ui.Time)));
			}
			if (list.Count != 0)
			{
				return string.Join("   ", list);
			}
			return null;
		}
	}

	public float FxLeft
	{
		get
		{
			if (fx != null)
			{
				return Math.Max(0f, fxEndsAt - GSSI.Ui.Ui.Time);
			}
			return 0f;
		}
	}

	public string Start(ItemDef item, Inventory inv)
	{
		if (GssiLife.RpUse.Handle(item.Id, out var handledMsg))
		{
			return handledMsg;
		}
		RpAction rpAction = RpActions.Get(item.UseKey);
		propOverride = item.UseProp;
		Ped character = Game.Player.Character;
		if (rpAction == null)
		{
			return Loc.T("use.cant");
		}
		if (rpAction.Combat)
		{
			return UseCombat(item, rpAction, inv, character);
		}
		if (character.IsInVehicle())
		{
			return Loc.T("use.vehicle");
		}
		if (character.IsInWater || character.IsRagdoll || character.IsInCombat)
		{
			return Loc.T("use.busy");
		}
		Stop();
		if (rpAction.Consumable && !inv.Remove(item.Id))
		{
			return Loc.T("use.cant");
		}
		Stats.Add("used", 1L);
		if (Traders.IsFood(item))
		{
			Stats.Add("eaten", 1L);
		}
		Function.Call(Hash.CLEAR_PED_TASKS, character);
		Function.Call(Hash.SET_CURRENT_PED_WEAPON, character, -1569615261, true);
		scenarioCheckAt = float.MaxValue;
		if (rpAction.Scenario != null)
		{
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, character, rpAction.Scenario, 0, true);
			if (rpAction.ScenarioProp != null)
			{
				scenarioTries = 1;
				scenarioCheckAt = GSSI.Ui.Ui.Time + 2.5f;
			}
		}
		else
		{
			PlayClip(character, rpAction);
		}
		if (rpAction.Fx != null)
		{
			EndFx();
			fx = rpAction.Fx;
			fxEndsAt = GSSI.Ui.Ui.Time + (float)rpAction.FxMs / 1000f;
			Function.Call(Hash.ANIMPOSTFX_PLAY, rpAction.Fx, 0, true);
		}
		if (rpAction.Armor > 0)
		{
			character.Armor = Math.Min(100, character.Armor + rpAction.Armor);
		}
		if (rpAction.Heal > 0)
		{
			character.Health = Math.Min(character.MaxHealth, character.Health + rpAction.Heal);
		}
		if (rpAction.Effect != null)
		{
			RpEffects.Begin(rpAction.Effect, character);
		}
		if (rpAction.Puff)
		{
			RpEffects.PuffReset(GSSI.Ui.Ui.Time);
		}
		current = rpAction;
		startedAt = GSSI.Ui.Ui.Time;
		endsAt = ((rpAction.Duration > 0f) ? (GSSI.Ui.Ui.Time + rpAction.Duration) : float.MaxValue);
		return null;
	}

	private string UseCombat(ItemDef item, RpAction a, Inventory inv, Ped p)
	{
		if (p.IsDead)
		{
			return Loc.T("use.busy");
		}
		if (a.Armor > 0 && p.Armor >= 100)
		{
			return Loc.T("use.fullarmor");
		}
		if (a.Ammo && !GiveAmmo(p, check: true))
		{
			return Loc.T("use.noweapon");
		}
		if (!inv.Remove(item.Id))
		{
			return Loc.T("use.cant");
		}
		if (a.Ammo)
		{
			GiveAmmo(p, check: false);
		}
		if (a.Armor > 0)
		{
			p.Armor = Math.Min(100, p.Armor + a.Armor);
			Stats.Add("use.plate", 1L);
		}
		if (a.Heal > 0)
		{
			p.Health = Math.Min(p.MaxHealth, p.Health + a.Heal);
		}
		if (a.Buff == "speed")
		{
			speedUntil = GSSI.Ui.Ui.Time + a.BuffSeconds;
		}
		if (a.Buff == "guard")
		{
			guardUntil = GSSI.Ui.Ui.Time + a.BuffSeconds;
		}
		Stats.Add("used", 1L);
		Stats.Add("use.combat", 1L);
		Gfx.Sound("PICK_UP");
		Toast.Show(item.Name, Loc.T("use.fx." + item.UseKey), ItemCatalog.Color(item.Rarity));
		return null;
	}

	private static bool GiveAmmo(Ped p, bool check)
	{
		Weapon bestWeapon = p.Weapons.Current;
		if (bestWeapon == null || bestWeapon.Hash == WeaponHash.Unarmed || bestWeapon.Group == WeaponGroup.Melee || bestWeapon.Group == WeaponGroup.Thrown)
		{
			bestWeapon = p.Weapons.BestWeapon;
			if (bestWeapon == null || bestWeapon.Hash == WeaponHash.Unarmed || bestWeapon.Group == WeaponGroup.Melee)
			{
				return false;
			}
		}
		if (check)
		{
			return true;
		}
		int num = Math.Max(10, bestWeapon.MaxAmmoInClip);
		bestWeapon.Ammo = Math.Min(bestWeapon.MaxAmmo, bestWeapon.Ammo + num * 2);
		return true;
	}

	private void TickBuffs(Ped p)
	{
		if (p == null || !p.Exists() || p.IsDead)
		{
			speedUntil = Math.Min(speedUntil, GSSI.Ui.Ui.Time);
			guardUntil = Math.Min(guardUntil, GSSI.Ui.Ui.Time);
		}
		bool flag = GSSI.Ui.Ui.Time < speedUntil;
		bool flag2 = GSSI.Ui.Ui.Time < guardUntil;
		if (flag || speedOn)
		{
			Function.Call(Hash.SET_RUN_SPRINT_MULTIPLIER_FOR_PLAYER, Game.Player, flag ? 1.35f : 1f);
		}
		if (flag)
		{
			Function.Call(Hash.RESTORE_PLAYER_STAMINA, Game.Player, 1f);
		}
		if (flag2 || guardOn)
		{
			Function.Call(Hash.SET_PLAYER_WEAPON_DEFENSE_MODIFIER, Game.Player, flag2 ? 0.7f : 1f);
			Function.Call(Hash.SET_PLAYER_MELEE_WEAPON_DEFENSE_MODIFIER, Game.Player, flag2 ? 0.7f : 1f);
		}
		speedOn = flag;
		guardOn = flag2;
	}

	private void PlayClip(Ped p, RpAction a)
	{
		if (a.AnimDict != null && LoadDict(a.AnimDict))
		{
			int num = ((a.Duration > 0f) ? ((int)(a.Duration * 1000f)) : (-1));
			Function.Call(Hash.TASK_PLAY_ANIM, p, a.AnimDict, a.Anim, 8f, -8f, num, a.AnimFlags, 0f, false, false, false);
			if (a.Prop != null)
			{
				AttachProp(p, a);
			}
		}
	}

	private static bool HoldsProp(Ped p, string models)
	{
		Vector3 position = p.Position;
		string[] array = models.Split(',');
		for (int i = 0; i < array.Length; i++)
		{
			int num = (int)StringHash.AtStringHash(array[i].Trim());
			int num2 = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, position.X, position.Y, position.Z, 3f, num, false, false, false);
			if (num2 != 0 && Function.Call<bool>(Hash.IS_ENTITY_ATTACHED_TO_ENTITY, num2, p))
			{
				return true;
			}
		}
		return false;
	}

	private void CheckScenarioProp(Ped p)
	{
		if (GSSI.Ui.Ui.Time < scenarioCheckAt)
		{
			return;
		}
		if (HoldsProp(p, current.ScenarioProp))
		{
			scenarioCheckAt = float.MaxValue;
			return;
		}
		Function.Call(Hash.CLEAR_PED_TASKS_IMMEDIATELY, p);
		if (scenarioTries < 6)
		{
			scenarioTries++;
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, p, current.Scenario, 0, false);
			scenarioCheckAt = GSSI.Ui.Ui.Time + 2.5f;
		}
		else
		{
			scenarioCheckAt = float.MaxValue;
			PlayClip(p, current);
			Log.Write("RP: scenario " + current.Scenario + " never gave " + current.ScenarioProp + "; using the clip.");
		}
		startedAt = GSSI.Ui.Ui.Time;
	}

	private static bool LoadDict(string dict)
	{
		Function.Call(Hash.REQUEST_ANIM_DICT, dict);
		for (int i = 0; i < 50; i++)
		{
			if (Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict))
			{
				break;
			}
			Frame.Wait(20);
		}
		return Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict);
	}

	private void AttachProp(Ped p, RpAction a)
	{
		Model m = new Model(propOverride ?? a.Prop);
		if (propOverride != null && !Spawn.Known(m))
		{
			m = new Model(a.Prop);
		}
		if (Spawn.Known(m) && Spawn.Load(m))
		{
			prop = Spawn.Prop(m, p.Position, dynamic: false, placeOnGround: false);
			m.MarkAsNoLongerNeeded();
			if (prop == null || !prop.Exists())
			{
				prop = null;
			}
			else
			{
				prop.AttachTo(p.Bones[a.PropBone], a.PropPos, a.PropRot);
			}
		}
	}

	private void EndFx()
	{
		if (fx != null)
		{
			Function.Call(Hash.ANIMPOSTFX_STOP, fx);
			if (fx.EndsWith("In"))
			{
				Function.Call(Hash.ANIMPOSTFX_PLAY, fx.Substring(0, fx.Length - 2) + "Out", 0, false);
			}
			fx = null;
		}
	}

	public void Tick()
	{
		RpEffects.Tick(Game.Player.Character);
		TickBuffs(Game.Player.Character);
		if (fx != null && (GSSI.Ui.Ui.Time >= fxEndsAt || Game.Player.Character.IsDead || Function.Call<bool>(Hash.IS_PLAYER_BEING_ARRESTED, Game.Player, false)))
		{
			EndFx();
		}
		if (current == null)
		{
			return;
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists() || character.IsDead)
		{
			Stop();
			return;
		}
		if (current.ScenarioProp != null)
		{
			CheckScenarioProp(character);
		}
		if (current.Puff && GSSI.Ui.Ui.Time - startedAt > 1.5f)
		{
			RpEffects.PuffTick(character, GSSI.Ui.Ui.Time);
		}
		if (current != null)
		{
			bool flag = GSSI.Ui.Ui.Time - startedAt > 0.8f && (Math.Abs(Function.Call<float>(Hash.GET_CONTROL_NORMAL, 0, 30)) > 0.3f || Math.Abs(Function.Call<float>(Hash.GET_CONTROL_NORMAL, 0, 31)) > 0.3f || Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, 22) || (!current.Instrument && Function.Call<bool>(Hash.IS_CONTROL_PRESSED, 0, 25)));
			if (GSSI.Ui.Ui.Time >= endsAt)
			{
				Stop();
			}
			else if (flag)
			{
				Stop();
			}
		}
	}

	public void Shutdown()
	{
		Stop();
		EndFx();
		RpEffects.End();
		speedUntil = (guardUntil = 0f);
		TickBuffs(Game.Player.Character);
	}

	public void Stop()
	{
		if (current != null)
		{
			if (current.Puff && GSSI.Ui.Ui.Time - startedAt > 3f)
			{
				RpEffects.Puff(Game.Player.Character);
			}
			current = null;
			Ped character = Game.Player.Character;
			if (character != null && character.Exists() && !character.IsDead)
			{
				Function.Call(Hash.CLEAR_PED_TASKS, character);
			}
			if (prop != null && prop.Exists())
			{
				prop.Delete();
			}
			prop = null;
		}
	}
}
