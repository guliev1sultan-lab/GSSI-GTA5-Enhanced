using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public sealed class FishingScript : Script
{
	private sealed class Kind
	{
		public readonly string Id, Name; public readonly int Rarity; public readonly float MinKg, MaxKg; public readonly int WFresh, WSea;
		public Kind(string id, string name, int rarity, float min, float max, int wf, int ws) { Id = id; Name = name; Rarity = rarity; MinKg = min; MaxKg = max; WFresh = wf; WSea = ws; }
	}

	private static readonly Kind[] Table =
	{
		new Kind("fish_roach", "плотва", 0, 0.2f, 0.9f, 24, 0),
		new Kind("fish_perch", "окунь", 0, 0.3f, 1.4f, 20, 6),
		new Kind("fish_carp", "карп", 0, 1.5f, 9f, 16, 0),
		new Kind("fish_trout", "форель", 1, 0.6f, 3f, 10, 6),
		new Kind("fish_mackerel", "скумбрия", 0, 0.4f, 2f, 0, 28),
		new Kind("fish_salmon", "лосось", 2, 2f, 8f, 4, 8),
		new Kind("fish_pike", "щука", 2, 2f, 10f, 6, 0),
		new Kind("fish_tuna", "тунец", 3, 15f, 90f, 0, 8),
		new Kind("fish_sturgeon", "осётр", 3, 12f, 60f, 2, 0),
		new Kind("fish_marlin", "марлин", 4, 80f, 300f, 0, 2),
		new Kind("junk_boot", "старый сапог", -1, 0f, 0f, 5, 5),
		new Kind("junk_can", "ржавая банка", -1, 0f, 0f, 4, 5),
		new Kind("junk_bottle", "пустая бутылка", -1, 0f, 0f, 3, 3),
		new Kind("junk_scrap", "металлолом", -1, 0f, 0f, 2, 3)
	};

	private static readonly string[] Fresh = { "ALAMO", "LAGO", "LACT", "CCREAK", "ZANCUDO", "ZQ_UAR", "MTGORDO" };

	private enum Ph { Idle, Wait, Bite, Game, Reel }

	private static FishingScript inst;
	private readonly Random rnd = new Random();
	private Ph ph = Ph.Idle;
	private int startAt, biteAt, phAt, endedAt = -10000, nextCheck;
	private bool hintOk;
	private Kind cur;
	private bool bottle;
	private bool fresh;
	private int round, rounds;
	private float mark, dir = 1f, zoneC, zoneW, speed;
	private Vector3 waterSpot;

	public FishingScript()
	{
		inst = this;
		Tick += (s, e) => { try { Step(); } catch (Exception ex) { GssiLog.Write("fishing: " + ex.Message); try { Stop(false, null); } catch { } } };
		Aborted += (s, e) => { try { Stop(true, null); } catch { } inst = null; };
		Interval = 0;
	}

	internal static string UseRod()
	{
		FishingScript f = inst;
		if (f == null) return "Рыбалка сейчас недоступна.";
		return f.Begin(true);
	}

	private string Begin(bool fromInventory)
	{
		Ped me = Game.Player.Character;
		if (ph != Ph.Idle) return "Вы уже рыбачите.";
		if (RpLoot.Count("fishing_rod") <= 0) return "Нужна удочка.";
		if (me == null || !me.Exists() || me.IsDead) return "Сейчас нельзя.";
		if (me.IsInVehicle()) return "Выйдите из машины.";
		if (me.IsSwimming || me.IsRagdoll || me.IsFalling || me.IsInCombat) return "Сейчас не до рыбалки.";
		if (!WaterAhead(me, out waterSpot, out fresh)) return "Подойдите к воде: пирс или берег.";
		me.Heading = (waterSpot - me.Position).ToHeading();
		Function.Call(Hash.CLEAR_PED_TASKS, me.Handle);
		Function.Call(Hash.SET_CURRENT_PED_WEAPON, me.Handle, -1569615261, true);
		Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, me.Handle, "WORLD_HUMAN_STAND_FISHING", 0, true);
		int now = Game.GameTime;
		ph = Ph.Wait;
		startAt = now;
		biteAt = now + 5000 + rnd.Next(15001);
		Roll();
		GTA.UI.Notification.PostTicker("~b~Рыбалка:~s~ удочка заброшена. Ждите поклёвку (уйдите с места или ПКМ — смотать).", false);
		GssiLog.Write("fishing: заброс, " + (fresh ? "пресная" : "море") + ", поклёвка через " + (biteAt - now) / 1000 + " с, на крючке: " + (bottle ? "бутылка" : cur.Id));
		return null;
	}

	private void Roll()
	{
		bottle = rnd.Next(1000) < 12;
		int total = 0;
		foreach (Kind k in Table) total += fresh ? k.WFresh : k.WSea;
		int r = rnd.Next(Math.Max(1, total));
		foreach (Kind k in Table)
		{
			int w = fresh ? k.WFresh : k.WSea;
			if (w <= 0) continue;
			if (r < w) { cur = k; return; }
			r -= w;
		}
		cur = Table[1];
	}

	private static bool WaterAhead(Ped me, out Vector3 spot, out bool freshWater)
	{
		spot = Vector3.Zero; freshWater = false;
		float feet = me.Position.Z - 1.0f;
		foreach (float d in new[] { 2.5f, 3.5f, 5f, 7f, 9f })
		{
			Vector3 p = me.Position + me.ForwardVector * d;
			OutputArgument h = new OutputArgument();
			if (!Function.Call<bool>(Hash.GET_WATER_HEIGHT, p.X, p.Y, me.Position.Z, h)) continue;
			float wz = h.GetResult<float>();
			if (feet - wz > 9f || wz - feet > 1.5f) continue;
			OutputArgument g = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, p.X, p.Y, me.Position.Z + 3f, g, true, false) && g.GetResult<float>() > wz - 0.3f) continue;
			spot = new Vector3(p.X, p.Y, wz);
			string zone = RpLoot.Zone(p);
			freshWater = Array.IndexOf(Fresh, zone) >= 0;
			return true;
		}
		return false;
	}

	private void Step()
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;
		int now = Game.GameTime;
		if (ph == Ph.Idle)
		{
			if (now >= nextCheck)
			{
				nextCheck = now + 500;
				hintOk = false;
				if (RpLoot.Free(me) && RpLoot.Count("fishing_rod") > 0 && !RpLoot.Indoors(me))
					hintOk = WaterAhead(me, out Vector3 sp, out bool fr);
			}
			if (hintOk && RpLoot.Free(me))
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Забросить удочку");
				if (Game.IsControlJustPressed(Control.Context) && now - endedAt > 800)
				{
					string err = Begin(false);
					if (err != null) GTA.UI.Notification.PostTicker("~b~Рыбалка:~s~ " + err, false);
				}
			}
			return;
		}

		if (me.IsDead || me.IsInVehicle() || me.IsRagdoll || me.IsInCombat || me.IsSwimming)
		{
			Stop(true, "~b~Рыбалка:~s~ вы бросили удочку.");
			return;
		}
		if (ph == Ph.Wait || ph == Ph.Bite)
		{
			if (RpLoot.Interrupted(now - startAt)) { Stop(true, "~b~Рыбалка:~s~ удочка смотана."); return; }
		}
		else if (ph == Ph.Game || ph == Ph.Reel)
		{
			if (now - startAt > 800 && (Math.Abs(Game.GetControlValueNormalized(Control.MoveLeftRight)) > 0.6f || Math.Abs(Game.GetControlValueNormalized(Control.MoveUpDown)) > 0.6f))
			{
				Stop(true, "~b~Рыбалка:~s~ вы бросили удочку — рыба ушла.");
				return;
			}
		}

		switch (ph)
		{
			case Ph.Wait:
				if (now >= biteAt)
				{
					ph = Ph.Bite;
					phAt = now;
					try { GTA.Audio.PlaySoundFrontend("PICK_UP", "HUD_FRONTEND_DEFAULT_SOUNDSET"); } catch { }
					GssiLog.Write("fishing: поклёвка");
				}
				break;
			case Ph.Bite:
				GTA.UI.Screen.ShowSubtitle("~y~Клюёт!~s~ Жмите ~INPUT_CONTEXT~", 200);
				if (Game.IsControlJustPressed(Control.Context))
				{
					if (bottle || cur.Rarity < 0) { ph = Ph.Reel; phAt = now; }
					else BeginGame(now);
				}
				else if (now - phAt > 3000)
				{
					Stop(true, "~b~Рыбалка:~s~ упустили — рыба сорвалась с крючка.");
				}
				break;
			case Ph.Reel:
				GTA.UI.Screen.ShowSubtitle("~b~Вытягиваете...", 200);
				if (now - phAt > 2000) Finish();
				break;
			case Ph.Game:
				GameTick(now);
				break;
		}
	}

	private void BeginGame(int now)
	{
		ph = Ph.Game;
		round = 0;
		rounds = cur.Rarity <= 1 ? 2 : cur.Rarity <= 3 ? 3 : 4;
		zoneW = new[] { 0.24f, 0.20f, 0.16f, 0.13f, 0.10f }[Math.Max(0, Math.Min(4, cur.Rarity))];
		speed = 0.9f + 0.2f * cur.Rarity;
		mark = 0f; dir = 1f;
		NewZone(now);
		GssiLog.Write("fishing: мини-игра " + cur.Id + ", раундов " + rounds);
	}

	private int roundAt;

	private void NewZone(int now)
	{
		zoneC = zoneW / 2f + 0.05f + (float)rnd.NextDouble() * (1f - zoneW - 0.1f);
		roundAt = now;
	}

	private void GameTick(int now)
	{
		float dt = Math.Min(0.05f, Game.LastFrameTime);
		mark += dir * speed * dt;
		if (mark > 1f) { mark = 1f; dir = -1f; }
		if (mark < 0f) { mark = 0f; dir = 1f; }
		const float cx = 0.5f, cy = 0.86f, w = 0.34f, h = 0.03f;
		RpLoot.Rect(cx, cy, w + 0.006f, h + 0.008f, 0, 0, 0, 200);
		RpLoot.Rect(cx, cy, w, h, 40, 40, 48, 230);
		RpLoot.Rect(cx - w / 2f + zoneC * w, cy, zoneW * w, h, 70, 200, 90, 235);
		RpLoot.Rect(cx - w / 2f + mark * w, cy, 0.004f, h + 0.012f, 255, 255, 255, 255);
		RpLoot.Text("Тяните: ~y~E~s~ в зелёной зоне (" + (round + 1) + "/" + rounds + ")", cx, cy - 0.055f, 0.42f, 255, 255, 255);
		if (Game.IsControlJustPressed(Control.Context))
		{
			if (Math.Abs(mark - zoneC) <= zoneW / 2f)
			{
				round++;
				try { GTA.Audio.PlaySoundFrontend("SELECT", "HUD_FRONTEND_DEFAULT_SOUNDSET"); } catch { }
				if (round >= rounds) { Finish(); return; }
				speed *= 1.12f;
				NewZone(now);
			}
			else
			{
				Stop(true, "~b~Рыбалка:~s~ рыба сорвалась!");
			}
		}
		else if (now - roundAt > 7000)
		{
			Stop(true, "~b~Рыбалка:~s~ слишком долго — рыба ушла.");
		}
	}

	private void Finish()
	{
		string text;
		if (bottle)
		{
			RpLoot.Give("treasure_map");
			text = "~b~Рыбалка:~s~ в сети бутылка с запиской — ~y~" + RpLoot.Name("treasure_map") + "~s~! Откройте в инвентаре.";
			GssiLog.Write("fishing: улов — бутылка с картой клада");
		}
		else if (cur.Rarity < 0)
		{
			RpLoot.Give(cur.Id);
			text = "~b~Рыбалка:~s~ вытащили мусор: " + cur.Name + ".";
			GssiLog.Write("fishing: улов — " + cur.Id);
		}
		else
		{
			double kg = cur.MinKg + rnd.NextDouble() * (cur.MaxKg - cur.MinKg);
			RpLoot.Give(cur.Id);
			string col = cur.Rarity >= 2 ? "~y~" : "~g~";
			text = "~b~Рыбалка:~s~ улов — " + col + cur.Name + "~s~, " + kg.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " кг" + (cur.Rarity >= 3 ? " (редкая рыба!)" : "") + ".";
			GssiLog.Write("fishing: улов — " + cur.Id + " " + kg.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " кг");
			try { GTA.Audio.PlaySoundFrontend("PURCHASE", "HUD_LIQUOR_STORE_SOUNDSET"); } catch { }
		}
		Stop(true, text);
	}

	private void Stop(bool clearTask, string note)
	{
		if (ph != Ph.Idle && clearTask)
		{
			try
			{
				Ped me = Game.Player.Character;
				if (me != null && me.Exists() && !me.IsDead) Function.Call(Hash.CLEAR_PED_TASKS, me.Handle);
			}
			catch { }
		}
		bool wasActive = ph != Ph.Idle;
		ph = Ph.Idle;
		endedAt = Game.GameTime;
		if (wasActive && note != null) GTA.UI.Notification.PostTicker(note, false);
	}
}
