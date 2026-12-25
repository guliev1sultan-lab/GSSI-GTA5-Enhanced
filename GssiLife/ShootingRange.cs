using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal sealed class ShootingRange
{
	private sealed class Target
	{
		public Prop Board;

		public Prop Frame;

		public int Type;

		public int Index;

		public float Down;

		public float T;

		public bool Up;

		public int UpAt;
	}

	private const int SpawnEveryMs = 700;

	private const int StayUpMs = 2500;

	private const int RoundMs = 30000;

	private const float FlipSpeed = 2.3f;

	private const string Sounds = "DLC_GR_Bunker_Shooting_Range_Sounds";

	private static readonly Vector3[] BoothA = new Vector3[4]
	{
		new Vector3(892.16205f, -3170.261f, -98.123405f),
		new Vector3(893.7611f, -3170.5261f, -98.123405f),
		new Vector3(895.3466f, -3170.8188f, -98.123405f),
		new Vector3(896.9323f, -3171.0996f, -98.123405f)
	};

	private static readonly Vector3[] BoothB = new Vector3[4]
	{
		new Vector3(893.6292f, -3170.4976f, -95.623405f),
		new Vector3(895.20013f, -3170.7874f, -95.623405f),
		new Vector3(896.7942f, -3171.0793f, -95.623405f),
		new Vector3(898.3902f, -3171.377f, -95.623405f)
	};

	private static readonly Vector3[] LaneBase = new Vector3[4]
	{
		new Vector3(893.9187f, -3164.739f, -98.125f),
		new Vector3(895.5187f, -3165.01f, -98.125f),
		new Vector3(897.0687f, -3165.29f, -98.125f),
		new Vector3(898.68f, -3165.56f, -98.125f)
	};

	private static readonly Vector3[] Offset = new Vector3[18]
	{
		new Vector3(-0.263123f, 0.351074f, 0f),
		new Vector3(0.207214f, 2.095947f, 2.860001f),
		new Vector3(0.572998f, 3.249756f, 0f),
		new Vector3(1.025696f, 4.89624f, 2.860001f),
		new Vector3(1.40918f, 6.148682f, 0f),
		new Vector3(1.624817f, 8.293945f, 2.860001f),
		new Vector3(1.666992f, 9.454102f, 0f),
		new Vector3(2.047852f, 12.534912f, 2.860001f),
		new Vector3(2.185364f, 14.236816f, 0f),
		new Vector3(5.419006f, 29.811768f, 2.860001f),
		new Vector3(5.574097f, 31.612305f, 0f),
		new Vector3(6.467224f, 37.598145f, 2.860001f),
		new Vector3(6.613342f, 39.349365f, 0f),
		new Vector3(7.951904f, 46.01831f, 2.860001f),
		new Vector3(8.47406f, 48.058594f, 0f),
		new Vector3(10.147461f, 56.628174f, 2.860001f),
		new Vector3(10.751465f, 59.131348f, 0f),
		new Vector3(12.390991f, 69.35181f, 2.860001f)
	};

	private static readonly int[] Mask = new int[18]
	{
		10, 2, 10, 2, 10, 2, 10, 2, 10, 4,
		20, 4, 20, 4, 20, 4, 20, 4
	};

	internal static readonly WeaponHash[] Weapons = new WeaponHash[6]
	{
		WeaponHash.Pistol,
		WeaponHash.SMG,
		WeaponHash.AssaultRifle,
		WeaponHash.CarbineRifle,
		WeaponHash.CombatMG,
		WeaponHash.HeavySniper
	};

	internal static readonly int[,] TargetScore = new int[6, 3]
	{
		{ 650, 800, 900 },
		{ 1700, 2200, 2400 },
		{ 2000, 2900, 3400 },
		{ 2300, 3000, 3300 },
		{ 2800, 3600, 4100 },
		{ 350, 500, 550 }
	};

	private static readonly int[] RoundMask = new int[6] { 2, 2, 6, 6, 6, 4 };

	private static readonly int[] MaxUp = new int[6] { 2, 3, 3, 3, 4, 2 };

	private readonly NativeMenu menu;

	private readonly List<Target> targets = new List<Target>();

	private PlayerState state;

	private Action save;

	private int lane = -1;

	private int weapon;

	private int tier;

	private int score;

	private int shots;

	private int hits;

	private int endAt;

	private int nextSpawn;

	private bool running;

	private bool hadWeapon;

	internal bool Active => running || menu.Visible;

	private static string L(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	internal ShootingRange(ObjectPool pool)
	{
		menu = new NativeMenu(L("MP_SR_MENU_2", "ТИР: ИСПЫТАНИЕ"), L("MP_SR_MENU_H0", "Выберите оружие"));
		pool.Add(menu);
	}

	internal static int PassedTier(PlayerState s, int w)
	{
		string value;
		int result;
		return (s.Data.TryGetValue("bunker.range." + w, out value) && int.TryParse(value, out result)) ? Math.Max(0, Math.Min(3, result)) : 0;
	}

	internal bool Tick(PlayerState s, BusinessState bunker, Ped me, Action saveState)
	{
		state = s;
		save = saveState;
		if (running)
		{
			TickRound(me);
			return true;
		}
		if (menu.Visible)
		{
			return true;
		}
		int num = -1;
		for (int i = 0; i < 4; i++)
		{
			if (Function.Call<bool>(Hash.IS_ENTITY_IN_ANGLED_AREA, me.Handle, BoothA[i].X, BoothA[i].Y, BoothA[i].Z, BoothB[i].X, BoothB[i].Y, BoothB[i].Z, 2f, false, true, 0))
			{
				num = i;
			}
		}
		if (num < 0 || me.IsInVehicle())
		{
			return false;
		}
		float num2 = Math.Abs(((me.Heading - 350f) % 360f + 540f) % 360f - 180f);
		if (num2 > 35f)
		{
			return false;
		}
		bool flag = (bunker.Decor & 3) != 0;
		Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, flag ? "MP_SR_START_SP" : "MP_SR_LOCKED_1");
		Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, false, -1);
		if (!flag || !Game.IsControlJustPressed(Control.Context))
		{
			return false;
		}
		lane = num;
		OpenMenu();
		return true;
	}

	private void OpenMenu()
	{
		menu.Clear();
		string[] array = new string[6] { "SR_GUN_1", "SR_GUN_2", "SR_GUN_3", "SR_GUN_4", "SR_GUN_5", "SR_GUN_6" };
		string[] array2 = new string[6] { "Пистолет", "Пистолет-пулемёт", "Штурмовая винтовка", "Карабин", "Боевой пулемёт", "Тяжёлая снайперская" };
		for (int i = 0; i < 6; i++)
		{
			int num = Math.Min(2, PassedTier(state, i));
			string text = L("MP_SR_MENU_H" + (i + 1), "Наберите ~1~ очков").Replace("~1~", TargetScore[i, num].ToString());
			int num2 = text.IndexOf("~1~");
			if (num2 >= 0)
			{
				text = text.Substring(0, num2) + (num + 1) + text.Substring(num2 + 3);
			}
			NativeItem nativeItem = new NativeItem(L(array[i], array2[i]), text, L("MP_SR_SUM_ST_" + (num + 1), "УРОВЕНЬ " + (num + 1)));
			int ww = i;
			nativeItem.Activated += delegate
			{
				menu.Visible = false;
				StartRound(ww);
			};
			menu.Add(nativeItem);
		}
		menu.Visible = true;
	}

	private void StartRound(int w)
	{
		Ped character = Game.Player.Character;
		this.weapon = w;
		tier = Math.Min(2, PassedTier(state, w));
		score = 0;
		shots = 0;
		hits = 0;
		GTA.UI.Screen.FadeOut(400);
		Script.Wait(450);
		try
		{
			Vector3 positionNoOffset = (BoothA[lane] + BoothB[lane]) * 0.5f;
			positionNoOffset.Z = BoothA[lane].Z + 1f;
			character.PositionNoOffset = positionNoOffset;
			character.Heading = 350f;
			hadWeapon = character.Weapons.HasWeapon(Weapons[w]);
			Weapon weapon = character.Weapons.Give(Weapons[w], 999, equipNow: true, isAmmoLoaded: true);
			character.Weapons.Select(weapon);
			SpawnLane();
		}
		finally
		{
			GTA.UI.Screen.FadeIn(500);
		}
		Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, "MP_SR_HELP_4");
		Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, true, 5000);
		running = true;
		endAt = Game.GameTime + 30000;
		nextSpawn = Game.GameTime + 1500;
		GssiLog.Write("range: start weapon " + w + " tier " + (tier + 1) + " lane " + lane);
	}

	private void SpawnLane()
	{
		Clear();
		for (int i = 0; i < 18; i++)
		{
			int num = ((i % 2 == 0) ? 4 : 3);
			Vector3 at = LaneBase[lane] + Offset[i];
			Prop prop = Make("gr_prop_gr_target_01b", at);
			Prop prop2 = Make((num == 4) ? "gr_prop_gr_target_05a" : "gr_prop_gr_target_05c", at);
			if (!(prop == null) && !(prop2 == null))
			{
				prop.Rotation = ((num == 3) ? new Vector3(-20f, 180f, 350f) : new Vector3(0f, 0f, 350f));
				prop.IsPositionFrozen = true;
				prop.IsInvincible = true;
				prop2.PositionNoOffset = GetOffset(at, 350f, new Vector3(0f, 0.178f, (num == 3) ? (-0.12f) : 0.075f));
				Target target = new Target();
				target.Board = prop2;
				target.Frame = prop;
				target.Type = num;
				target.Index = i;
				target.Down = ((num == 3) ? 80f : (-80f));
				target.T = 0f;
				Target target2 = target;
				prop2.Rotation = new Vector3(target2.Down, 0f, 350f);
				prop2.IsPositionFrozen = true;
				Function.Call(Hash.SET_ENTITY_HEALTH, prop2.Handle, 9999, 0, 0);
				targets.Add(target2);
			}
		}
	}

	private static Vector3 GetOffset(Vector3 at, float heading, Vector3 off)
	{
		return Function.Call<Vector3>(Hash.GET_OFFSET_FROM_COORD_AND_HEADING_IN_WORLD_COORDS, at.X, at.Y, at.Z, heading, off.X, off.Y, off.Z);
	}

	private static Prop Make(string model, Vector3 at)
	{
		Model model2 = new Model(model);
		if (!model2.IsInCdImage || !model2.Request(2000))
		{
			return null;
		}
		Prop prop = Function.Call<Prop>(Hash.CREATE_OBJECT_NO_OFFSET, model2.Hash, at.X, at.Y, at.Z, false, false, false, 0);
		model2.MarkAsNoLongerNeeded();
		if (prop != null)
		{
			Function.Call(Hash.SET_ENTITY_LOD_DIST, prop.Handle, 150);
		}
		return prop;
	}

	private void TickRound(Ped me)
	{
		int gameTime = Game.GameTime;
		Game.DisableControlThisFrame(Control.SelectWeapon);
		Game.DisableControlThisFrame(Control.Sprint);
		Game.DisableControlThisFrame(Control.Jump);
		if (me.IsShooting)
		{
			shots++;
		}
		int num = 0;
		foreach (Target target in targets)
		{
			if (target.Board == null || !target.Board.Exists())
			{
				continue;
			}
			float num2 = (target.Up ? 1f : (-1f));
			target.T = Math.Max(0f, Math.Min(1f, target.T + num2 * 2.3f * Game.LastFrameTime));
			target.Board.Rotation = new Vector3((1f - target.T) * target.Down, 0f, 350f);
			if (target.Up)
			{
				num++;
			}
			if (Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_WEAPON, target.Board.Handle, 0, 2))
			{
				Function.Call(Hash.CLEAR_ENTITY_LAST_DAMAGE_ENTITY, target.Board.Handle);
				OutputArgument outputArgument = new OutputArgument();
				if (target.Up && target.T > 0.8f && Function.Call<bool>(Hash.GET_PED_LAST_WEAPON_IMPACT_COORD, me.Handle, outputArgument))
				{
					int num3 = Points(target, outputArgument.GetResult<Vector3>());
					if (num3 > 0)
					{
						score += num3;
						hits++;
						Lower(target, silent: false);
					}
				}
			}
			else if (target.Up && gameTime > target.UpAt + 2500)
			{
				Lower(target, silent: false);
			}
		}
		if (gameTime >= nextSpawn && num < MaxUp[weapon] && gameTime < endAt)
		{
			List<Target> list = new List<Target>();
			foreach (Target target2 in targets)
			{
				if (!target2.Up && target2.T <= 0f && (Mask[target2.Index] & RoundMask[weapon]) != 0)
				{
					list.Add(target2);
				}
			}
			if (list.Count > 0)
			{
				Target current = list[new Random().Next(list.Count)];
				current.Up = true;
				current.UpAt = gameTime;
				Function.Call(Hash.PLAY_SOUND_FROM_ENTITY, -1, "Target_Activate", current.Board.Handle, "DLC_GR_Bunker_Shooting_Range_Sounds", false, 0);
			}
			nextSpawn = gameTime + 700;
		}
		int num4 = Math.Max(0, endAt - gameTime);
		GTA.UI.Screen.ShowSubtitle(L("MP_SR_SCORE", "ОЧКИ") + ": " + score + "   " + L("MP_SR_TARGET", "ЦЕЛЬ") + ": " + TargetScore[weapon, tier] + "   " + L("MP_SR_TIMER", "ВРЕМЯ") + ": " + (num4 / 1000 + 1), 200);
		if (num4 <= 0 || me.IsDead)
		{
			Finish(me);
		}
	}

	private void Lower(Target t, bool silent)
	{
		t.Up = false;
		if (!silent && t.Board != null && t.Board.Exists())
		{
			Function.Call(Hash.PLAY_SOUND_FROM_ENTITY, -1, "Target_Deactivate", t.Board.Handle, "DLC_GR_Bunker_Shooting_Range_Sounds", false, 0);
		}
	}

	private static int Points(Target t, Vector3 hit)
	{
		Vector3 position = t.Board.Position;
		if (t.Type == 4 && Math.Abs(position.Z - hit.Z) < 0.44f)
		{
			return 0;
		}
		if (t.Type == 3)
		{
			if (Math.Abs(position.Z - hit.Z) < 0.44f)
			{
				int num = 0;
				if (t.Board.GetOffsetPosition(new Vector3(0f, 0f, -0.25f)).DistanceTo(hit) >= 0.13f)
				{
					num++;
				}
				if (t.Board.GetOffsetPosition(new Vector3(0f, 0f, -0.41f)).DistanceTo(hit) >= 0.14f)
				{
					num++;
				}
				if (num == 2)
				{
					return 0;
				}
			}
			if (t.Board.GetOffsetPosition(new Vector3(0f, 0f, -0.205f)).DistanceTo(hit) < 0.052f)
			{
				return 15;
			}
			if (t.Board.GetOffsetPosition(new Vector3(0f, 0f, -0.703f)).DistanceTo(hit) < 0.067f || t.Board.GetOffsetPosition(new Vector3(0f, 0f, -0.751f)).DistanceTo(hit) < 0.067f)
			{
				return 10;
			}
			if (t.Board.GetOffsetPosition(new Vector3(0f, 0f, -0.205f)).DistanceTo(hit) < 0.17f)
			{
				return 5;
			}
			return 5;
		}
		if (t.Board.GetOffsetPosition(new Vector3(0.005f, 0f, 1.328f)).DistanceTo(hit) < 0.05f)
		{
			return 15;
		}
		if (t.Board.GetOffsetPosition(new Vector3(0.003f, 0f, 0.827f)).DistanceTo(hit) < 0.065f || t.Board.GetOffsetPosition(new Vector3(0.003f, 0f, 0.777f)).DistanceTo(hit) < 0.065f)
		{
			return 10;
		}
		if (t.Board.GetOffsetPosition(new Vector3(0.005f, 0f, 1.3f)).DistanceTo(hit) < 0.15f)
		{
			return 5;
		}
		return 5;
	}

	private void Finish(Ped me)
	{
		running = false;
		bool flag = score > TargetScore[weapon, tier];
		int num = ((shots > 0) ? Math.Min(100, hits * 100 / Math.Max(1, shots)) : 0);
		BigMessage.ShowMessage(L("MP_SR_SUM_T_" + (weapon + 1), "ИСПЫТАНИЕ").Replace("~HUD_COLOUR_WHITE~", ""), L(flag ? "MP_SR_SUM_E_1" : "MP_SR_SUM_E_2", flag ? "ПРОЙДЕНО" : "ПРОВАЛЕНО") + " — " + score + " / " + TargetScore[weapon, tier] + "  (" + L("MP_SR_SUM_I_4", "Точность") + " " + num + "%)", 5000);
		GssiLog.Write("range: end weapon " + weapon + " tier " + (tier + 1) + " score " + score + " passed " + flag);
		if (flag && PassedTier(state, weapon) == tier)
		{
			state.Data["bunker.range." + weapon] = (tier + 1).ToString();
			bool flag2 = true;
			for (int i = 0; i < 6; i++)
			{
				if (PassedTier(state, i) < tier + 1)
				{
					flag2 = false;
				}
			}
			if (flag2)
			{
				Reward(tier + 1, me);
			}
			try
			{
				save();
			}
			catch (Exception ex)
			{
				GssiLog.Write("range save: " + ex.Message);
			}
		}
		foreach (Target target in targets)
		{
			Lower(target, silent: true);
		}
		if (!hadWeapon)
		{
			me.Weapons.Remove(Weapons[weapon]);
		}
		Script.Wait(300);
		Clear();
	}

	private static void Reward(int tierDone, Ped me)
	{
		Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, "MP_SR_REWARD_" + tierDone);
		Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, true, 8000);
		me.Weapons.Give(tierDone switch
		{
			2 => WeaponHash.GrenadeLauncher,
			1 => WeaponHash.Grenade,
			_ => WeaponHash.RPG,
		}, (tierDone == 1) ? 25 : 20, equipNow: false, isAmmoLoaded: true);
	}

	private void Clear()
	{
		foreach (Target target in targets)
		{
			if (target.Board != null && target.Board.Exists())
			{
				target.Board.Delete();
			}
			if (target.Frame != null && target.Frame.Exists())
			{
				target.Frame.Delete();
			}
		}
		targets.Clear();
	}

	internal void Stop()
	{
		if (running)
		{
			running = false;
			Ped character = Game.Player.Character;
			if (!hadWeapon && character != null && character.Exists())
			{
				character.Weapons.Remove(Weapons[weapon]);
			}
		}
		menu.Visible = false;
		Clear();
	}
}
