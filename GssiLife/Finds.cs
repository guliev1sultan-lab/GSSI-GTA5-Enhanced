using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public sealed class FindsScript : Script
{
	private static FindsScript inst;
	private readonly Random rnd = new Random();
	private readonly RpLoot.DigitKeys keys = new RpLoot.DigitKeys();

	private enum Act { None, Bin, Dig, Treasure }

	private Act act = Act.None;
	private int actStart, actEnd;
	private Action actDone;
	private string actLabel;

	private int walletAt = -1;
	private Prop walletProp;
	private Blip walletBlip;
	private Vector3 walletPos;
	private bool walletOn;
	private int walletAmount, walletExpire, walletMenuAt;
	private bool walletMenu;

	private static readonly string[] BinNames =
	{
		"prop_dumpster_01a", "prop_dumpster_02a", "prop_dumpster_02b", "prop_dumpster_3a", "prop_dumpster_4a", "prop_dumpster_4b",
		"prop_bin_01a", "prop_bin_02a", "prop_bin_03a", "prop_bin_04a", "prop_bin_05a", "prop_bin_06a", "prop_bin_07a", "prop_bin_07b", "prop_bin_07c", "prop_bin_07d",
		"prop_bin_08a", "prop_bin_08open", "prop_bin_09a", "prop_bin_10a", "prop_bin_10b", "prop_bin_11a", "prop_bin_11b", "prop_bin_12a", "prop_bin_13a",
		"prop_bin_14a", "prop_bin_14b", "prop_bin_beach_01a", "prop_cs_bin_01", "prop_cs_bin_02", "prop_cs_bin_03"
	};
	private readonly HashSet<int> binHashes = new HashSet<int>();
	private readonly Dictionary<string, int> binCooldown = new Dictionary<string, int>();
	private const int BinCooldownMs = 600000;
	private Vector3 binPos;
	private bool binNear;
	private int nextBinScan;

	private static readonly string[] DetZones = { "DESRT", "SANDY", "BEACH", "DELBE", "PALCOV", "GALFISH", "SLAB" };
	private bool detOn;
	private Vector3 detTgt;
	private bool detHas, detIsTreasure;
	private int detNextTgt, detNextBeep, detOffSince = -1, detMsgAt;
	private float detDist = 999f;

	private bool trActive, trZOk;
	private float trX, trY, trZ, trCx, trCy;
	private int trAmount, trTries, trNextProbe;
	private Blip trArea, trIcon;
	private bool trLoaded;
	private int trSaveFail;

	private static readonly string[] SeaLike = { "OCEANA", "PROL" };

	public FindsScript()
	{
		inst = this;
		foreach (string n in BinNames) binHashes.Add(new Model(n).Hash);
		Tick += (s, e) => { try { Step(); } catch (Exception ex) { GssiLog.Write("finds: " + ex.Message); try { AbortAct(false); } catch { } } };
		Aborted += (s, e) => { try { Cleanup(); } catch { } inst = null; };
		Interval = 0;
	}

	internal static string ToggleDetector()
	{
		FindsScript f = inst;
		return f == null ? "Находки сейчас недоступны." : f.DoToggleDetector();
	}

	internal static string UseMap()
	{
		FindsScript f = inst;
		return f == null ? "Находки сейчас недоступны." : f.DoUseMap();
	}

	private string DoToggleDetector()
	{
		Ped me = Game.Player.Character;
		if (detOn)
		{
			detOn = false; detHas = false;
			RpLoot.Note("~y~Находки:~s~ металлоискатель выключен.");
			GssiLog.Write("finds: металлоискатель выключен");
			return null;
		}
		if (me == null || !me.Exists() || me.IsDead || me.IsInVehicle()) return "Сейчас нельзя.";
		if (Array.IndexOf(DetZones, RpLoot.Zone(me.Position)) < 0) return "Здесь нечего искать: нужен пляж или пустыня.";
		detOn = true; detHas = false; detNextTgt = Game.GameTime + 1500; detOffSince = -1;
		RpLoot.Note("~y~Находки:~s~ металлоискатель включён. Идите по песку: писк чаще — цель ближе. E рядом — копать.");
		GssiLog.Write("finds: металлоискатель включён");
		return null;
	}

	private string DoUseMap()
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists() || me.IsDead) return "Сейчас нельзя.";
		if (trActive) return "Клад уже отмечен на карте: ищите зелёный круг.";
		if (RpLoot.Count("treasure_map") <= 0) return "Карты нет.";
		for (int i = 0; i < 40; i++)
		{
			double a = rnd.NextDouble() * Math.PI * 2;
			float r = 500f + (float)rnd.NextDouble() * 1200f;
			float x = me.Position.X + (float)Math.Cos(a) * r, y = me.Position.Y + (float)Math.Sin(a) * r;
			string zone = Function.Call<string>(Hash.GET_NAME_OF_ZONE, x, y, 50f);
			if (zone == null || Array.IndexOf(SeaLike, zone) >= 0) continue;
			RpLoot.Take("treasure_map");
			trX = x; trY = y; trZOk = false; trTries = 0;
			trAmount = RollTreasure();
			trCx = x + (float)(rnd.NextDouble() * 70 - 35); trCy = y + (float)(rnd.NextDouble() * 70 - 35);
			trActive = true;
			MakeTreasureBlips();
			SaveState();
			RpLoot.Note("~y~Карта клада:~s~ на карте отмечена зона — ~g~зелёный круг~s~. Внутри закопан сундук. Металлоискатель поможет найти место.");
			GssiLog.Write("finds: клад отмечен " + trX.ToString("0") + "," + trY.ToString("0") + " сумма $" + trAmount + " (зона " + zone + ")");
			return null;
		}
		return "Карта выцвела — прочесть не удалось. Попробуйте позже.";
	}

	private int RollTreasure()
	{
		int r = rnd.Next(100);
		if (r < 60) return 5000 + rnd.Next(7001);
		if (r < 85) return 12000 + rnd.Next(10001);
		if (r < 97) return 22000 + rnd.Next(10001);
		return 32000 + rnd.Next(8001);
	}

	private void Cleanup()
	{
		AbortAct(true);
		RemoveWallet();
		try { if (trArea != null && trArea.Exists()) trArea.Delete(); } catch { }
		try { if (trIcon != null && trIcon.Exists()) trIcon.Delete(); } catch { }
		trArea = null; trIcon = null;
	}

	private void Step()
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;
		int now = Game.GameTime;
		if (!trLoaded && now > 3000) LoadState();
		if (walletAt < 0) walletAt = now + 5 * 60000 + rnd.Next(5 * 60000);

		if (act != Act.None) { ActTick(me, now); return; }

		bool free = RpLoot.Free(me) && !RpLoot.Indoors(me);
		WalletLifecycle(me, now, free);
		DetectorTick(me, now, free);
		if (walletMenu) { WalletMenuTick(me); return; }
		if (!free) return;
		if (TryTreasure(me, now)) return;
		if (TryDetectorDig(me)) return;
		if (TryWallet(me)) return;
		TryBin(me, now);
	}

	private void StartAct(Act kind, string scenario, int ms, string label, Action done)
	{
		Ped me = Game.Player.Character;
		act = kind; actStart = Game.GameTime; actEnd = actStart + ms; actLabel = label; actDone = done;
		Function.Call(Hash.SET_CURRENT_PED_WEAPON, me.Handle, -1569615261, true);
		Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, me.Handle, scenario, 0, true);
	}

	private void AbortAct(bool clear)
	{
		if (act == Act.None) return;
		act = Act.None; actDone = null;
		if (clear)
		{
			try
			{
				Ped me = Game.Player.Character;
				if (me != null && me.Exists() && !me.IsDead) Function.Call(Hash.CLEAR_PED_TASKS, me.Handle);
			}
			catch { }
		}
	}

	private void ActTick(Ped me, int now)
	{
		if (me.IsDead || me.IsInVehicle() || me.IsRagdoll || me.IsInCombat || RpLoot.Interrupted(now - actStart))
		{
			AbortAct(true);
			RpLoot.Note("~y~Находки:~s~ прервано.");
			return;
		}
		float t = Math.Min(1f, (float)(now - actStart) / (actEnd - actStart));
		const float cx = 0.5f, cy = 0.88f, w = 0.22f, h = 0.018f;
		RpLoot.Rect(cx, cy, w + 0.004f, h + 0.006f, 0, 0, 0, 200);
		RpLoot.Rect(cx - w / 2f + t * w / 2f, cy, t * w, h, 242, 179, 76, 240);
		RpLoot.Text(actLabel, cx, cy - 0.045f, 0.4f, 255, 255, 255);
		if (now >= actEnd)
		{
			Action d = actDone;
			AbortAct(true);
			if (d != null) d();
		}
	}

	private static string Money(long n) { return "$" + n.ToString("N0", CultureInfo.InvariantCulture); }

	private void WalletLifecycle(Ped me, int now, bool free)
	{
		if (walletOn)
		{
			float d = walletPos.DistanceTo(me.Position);
			if (now > walletExpire || d > 350f) { GssiLog.Write("finds: кошелёк пропал (" + (d > 350f ? "ушли далеко" : "время") + ")"); RemoveWallet(); walletAt = now + 120000 + rnd.Next(120000); return; }
			if (d < 70f)
			{
				float k = 2.5f + 1.5f * (float)Math.Sin(now / 220.0);
				Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, walletPos.X, walletPos.Y, walletPos.Z + 0.25f, 255, 225, 120, 2.5f, k);
			}
			return;
		}
		if (now < walletAt || !free) return;
		SpawnWallet(me, now);
	}

	private void SpawnWallet(Ped me, int now)
	{
		walletAt = now + 20000;
		for (int i = 0; i < 6; i++)
		{
			double a = rnd.NextDouble() * Math.PI * 2;
			float r = 25f + (float)rnd.NextDouble() * 30f;
			Vector3 guess = me.Position + new Vector3((float)Math.Cos(a) * r, (float)Math.Sin(a) * r, 0f);
			Vector3 p = World.GetNextPositionOnSidewalk(guess);
			if (p == Vector3.Zero) continue;
			float d = p.DistanceTo(me.Position);
			if (d < 18f || d > 85f || Math.Abs(p.Z - me.Position.Z) > 12f) continue;
			walletPos = p;
			walletProp = null;
			try
			{
				Model m = new Model("prop_ld_wallet_01");
				if (GSSI.Core.Spawn.Known(m))
				{
					walletProp = GSSI.Core.Spawn.Prop(m, new Vector3(p.X, p.Y, p.Z + 0.3f), false, true, "wallet");
					m.MarkAsNoLongerNeeded();
					if (walletProp != null && walletProp.Exists())
					{
						walletProp.IsPersistent = true;
						walletProp.IsPositionFrozen = true;
						walletPos = walletProp.Position;
					}
					else walletProp = null;
				}
			}
			catch { walletProp = null; }
			walletAmount = 50 + (int)(550.0 * rnd.NextDouble() * rnd.NextDouble());
			walletOn = true;
			walletExpire = now + 10 * 60000;
			try
			{
				walletBlip = BlipReg.Make(walletPos);
				if (walletBlip != null)
				{
					walletBlip.Sprite = BlipSprite.Standard;
					walletBlip.Color = BlipColor.Yellow;
					walletBlip.Scale = 0.55f;
					walletBlip.Name = "Потерянный кошелёк";
				}
			}
			catch { }
			GssiLog.Write("finds: кошелёк лежит в " + ((int)d) + " м, внутри " + Money(walletAmount));
			RpLoot.Note("~y~Находки:~s~ неподалёку на тротуаре что-то блестит — похоже, потерянный кошелёк (значок на карте).");
			return;
		}
	}

	private void RemoveWallet()
	{
		walletOn = false; walletMenu = false;
		try { if (walletProp != null && walletProp.Exists()) { walletProp.IsPersistent = false; walletProp.Delete(); } } catch { }
		walletProp = null;
		try { if (walletBlip != null && walletBlip.Exists()) walletBlip.Delete(); } catch { }
		walletBlip = null;
	}

	private bool TryWallet(Ped me)
	{
		if (!walletOn) return false;
		if (walletPos.DistanceTo(me.Position) > 1.6f || Math.Abs(walletPos.Z - me.Position.Z) > 2.5f) return false;
		GssiHint.Frame("~INPUT_CONTEXT~ Поднять кошелёк");
		if (Game.IsControlJustPressed(Control.Context))
		{
			walletMenu = true;
			walletMenuAt = Game.GameTime;
			keys.Reset();
		}
		return true;
	}

	private void WalletMenuTick(Ped me)
	{
		if (!walletOn || me.IsDead || me.IsInVehicle() || walletPos.DistanceTo(me.Position) > 3.5f || keys.Cancel())
		{
			walletMenu = false;
			return;
		}
		Game.DisableControlThisFrame(Control.FrontendPause);
		Game.DisableControlThisFrame(Control.FrontendPauseAlternate);
		GssiHint.Menu("~y~Потерянный кошелёк~s~~n~Внутри наличные и чьё-то удостоверение.~n~~y~1~s~ — Забрать деньги (~g~" + Money(walletAmount) + "~s~)~n~~y~2~s~ — Вернуть хозяину по адресу из удостоверения~n~ПКМ / Backspace — оставить");
		int k = keys.Poll();
		if (k == 1)
		{
			RpLoot.Money(walletAmount);
			GssiNotify.Purchase("~y~Находки:~s~ вы забрали из кошелька ~g~" + Money(walletAmount) + "~s~.");
			GssiLog.Write("finds: кошелёк — забрали " + Money(walletAmount));
			RemoveWallet();
			walletAt = Game.GameTime + 10 * 60000 + rnd.Next(10 * 60000);
		}
		else if (k == 2)
		{
			int reward = 20 + rnd.Next(101);
			string extra = "";
			bool generous = rnd.Next(100) < 30;
			if (generous)
			{
				int bonus = 100 + rnd.Next(301);
				reward += bonus;
				try { Reputation.Add(1, "вернули потерянный кошелёк"); } catch { }
				extra = " Хозяин очень благодарен (+уважение).";
			}
			RpLoot.Money(reward);
			GssiNotify.Purchase("~y~Находки:~s~ вы вернули кошелёк. Награда ~g~" + Money(reward) + "~s~." + extra);
			GssiLog.Write("finds: кошелёк — вернули, награда " + Money(reward) + (generous ? " (щедро)" : ""));
			RemoveWallet();
			walletAt = Game.GameTime + 10 * 60000 + rnd.Next(10 * 60000);
		}
	}

	private void TryBin(Ped me, int now)
	{
		if (now >= nextBinScan)
		{
			nextBinScan = now + 500;
			binNear = false;
			float best = 1.9f;
			try
			{
				foreach (Prop p in World.GetNearbyProps(me.Position, 1.9f))
				{
					if (p == null || !p.Exists() || !binHashes.Contains(p.Model.Hash)) continue;
					float d = p.Position.DistanceTo(me.Position);
					if (d < best) { best = d; binPos = p.Position; binNear = true; }
				}
			}
			catch { }
		}
		if (!binNear) return;
		string key = (int)binPos.X + ":" + (int)binPos.Y + ":" + (int)binPos.Z;
		bool cool = binCooldown.TryGetValue(key, out int until) && now < until;
		if (cool)
		{
			GssiHint.Frame("Бак недавно обыскивали — пусто");
			return;
		}
		GssiHint.Frame("~INPUT_CONTEXT~ Обыскать бак");
		if (Game.IsControlJustPressed(Control.Context))
		{
			Vector3 at = binPos;
			me.Heading = (at - me.Position).ToHeading();
			binCooldown[key] = now + BinCooldownMs;
			if (binCooldown.Count > 200) PruneBins(now);
			StartAct(Act.Bin, "PROP_HUMAN_BUM_BIN", 3000, "Обыскиваете бак...", () => BinLoot());
		}
	}

	private void PruneBins(int now)
	{
		var del = new List<string>();
		foreach (var kv in binCooldown) if (now > kv.Value) del.Add(kv.Key);
		foreach (string k in del) binCooldown.Remove(k);
	}

	private void BinLoot()
	{
		int r = rnd.Next(100);
		string line;
		if (r < 12) line = "ничего, только вонь";
		else if (r < 38)
		{
			string id = new[] { "junk_can", "junk_bottle", "junk_scrap", "junk_boot" }[rnd.Next(4)];
			RpLoot.Give(id); line = RpLoot.Name(id);
		}
		else if (r < 62)
		{
			string id = new[] { "battery", "battery", "music_cd", "floppy", "phone_cracked" }[rnd.Next(5)];
			RpLoot.Give(id); line = RpLoot.Name(id);
		}
		else if (r < 78)
		{
			int c = 1 + rnd.Next(24);
			RpLoot.Money(c); line = "мелочь " + Money(c);
		}
		else if (r < 94)
		{
			string id = new[] { "coin_purse", "watch_cheap", "leather_wallet" }[rnd.Next(3)];
			RpLoot.Give(id); line = RpLoot.Name(id);
		}
		else if (r < 99)
		{
			string id = new[] { "silver_ring", "gold_bracelet", "earrings" }[rnd.Next(3)];
			RpLoot.Give(id); line = "~y~" + RpLoot.Name(id) + "~s~ (повезло!)";
		}
		else
		{
			RpLoot.Give("treasure_map"); line = "~y~" + RpLoot.Name("treasure_map") + "~s~ (очень повезло!)";
		}
		RpLoot.Note("~y~Бак:~s~ " + line + ".");
		GssiLog.Write("finds: бак — " + PlainLine(line));
	}

	private static string PlainLine(string s) { return s.Replace("~y~", "").Replace("~s~", ""); }

	private void DetectorTick(Ped me, int now, bool free)
	{
		if (!detOn) return;
		if (me.IsDead) { detOn = false; return; }
		string zone = RpLoot.Zone(me.Position);
		bool okZone = Array.IndexOf(DetZones, zone) >= 0;
		if (!okZone && !(trActive && trZOk && detDist < 60f))
		{
			if (detOffSince < 0) detOffSince = now;
			if (now - detOffSince > 6000)
			{
				detOn = false; detHas = false;
				RpLoot.Note("~y~Находки:~s~ песок кончился — металлоискатель выключен.");
				GssiLog.Write("finds: металлоискатель выключен (вышли с песка)");
				return;
			}
		}
		else detOffSince = -1;
		if (me.IsInVehicle()) return;

		if (trActive && trZOk)
		{
			Vector3 tp = new Vector3(trX, trY, trZ);
			if (tp.DistanceTo(me.Position) < 130f) { detTgt = tp; detHas = true; detIsTreasure = true; }
		}
		if (detHas && !detIsTreasure && detTgt.DistanceTo(me.Position) > 110f) detHas = false;
		if (!detHas && now >= detNextTgt) FindTarget(me, now);
		if (!detHas) { detDist = 999f; DrawDetector(0f, "ищем сигнал..."); return; }

		detDist = detTgt.DistanceTo(me.Position);
		float s = Math.Max(0f, Math.Min(1f, 1f - detDist / 60f));
		int period = (int)Math.Max(130f, Math.Min(2600f, detDist * 45f));
		if (now >= detNextBeep)
		{
			detNextBeep = now + period;
			try { GTA.Audio.PlaySoundFrontend("CONFIRM_BEEP", "HUD_MINI_GAME_SOUNDSET"); } catch { }
		}
		DrawDetector(s, detDist < 1.8f ? "СИГНАЛ ПОД НОГАМИ — копайте (E)" : s > 0.7f ? "очень близко" : s > 0.35f ? "сигнал сильнее" : "слабый сигнал");
	}

	private static void DrawDetector(float s, string text)
	{
		const float cx = 0.5f, cy = 0.94f, w = 0.18f, h = 0.012f;
		RpLoot.Rect(cx, cy, w + 0.004f, h + 0.005f, 0, 0, 0, 190);
		RpLoot.Rect(cx - w / 2f + s * w / 2f, cy, Math.Max(0.001f, s * w), h, 90 + (int)(165 * s), 220 - (int)(120 * s), 70, 240);
		RpLoot.Text("Металлоискатель: " + text, cx, cy - 0.04f, 0.36f, 255, 255, 255);
	}

	private void FindTarget(Ped me, int now)
	{
		detNextTgt = now + 1500;
		for (int i = 0; i < 4; i++)
		{
			double a = rnd.NextDouble() * Math.PI * 2;
			float r = 20f + (float)rnd.NextDouble() * 40f;
			float x = me.Position.X + (float)Math.Cos(a) * r, y = me.Position.Y + (float)Math.Sin(a) * r;
			OutputArgument g = new OutputArgument();
			if (!Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x, y, me.Position.Z + 12f, g, true, false)) continue;
			float gz = g.GetResult<float>();
			if (Math.Abs(gz - me.Position.Z) > 8f) continue;
			OutputArgument w = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_WATER_HEIGHT, x, y, me.Position.Z, w) && w.GetResult<float>() > gz - 0.3f) continue;
			if (Array.IndexOf(DetZones, Function.Call<string>(Hash.GET_NAME_OF_ZONE, x, y, gz)) < 0) continue;
			detTgt = new Vector3(x, y, gz);
			detHas = true; detIsTreasure = false;
			GssiLog.Write("finds: цель металлоискателя в " + (int)r + " м");
			return;
		}
	}

	private bool TryDetectorDig(Ped me)
	{
		if (!detOn || !detHas || detIsTreasure) return false;
		if (detTgt.DistanceTo(me.Position) > 1.6f) return false;
		GssiHint.Frame("~INPUT_CONTEXT~ Копать (сигнал металлоискателя)");
		if (Game.IsControlJustPressed(Control.Context))
		{
			StartAct(Act.Dig, "WORLD_HUMAN_GARDENER_PLANT", 5000, "Копаете...", () => DetectorLoot());
		}
		return true;
	}

	private void DetectorLoot()
	{
		int r = rnd.Next(1000);
		string line;
		if (r < 250) { int n = 1 + rnd.Next(3); RpLoot.Give("old_coin", n); line = RpLoot.Name("old_coin") + " ×" + n; }
		else if (r < 450) { string id = rnd.Next(2) == 0 ? "junk_scrap" : "junk_can"; RpLoot.Give(id); line = RpLoot.Name(id); }
		else if (r < 650) { int c = 5 + rnd.Next(36); RpLoot.Money(c); line = "мелкие монеты " + Money(c); }
		else if (r < 800) { RpLoot.Give("silver_ring"); line = "~y~" + RpLoot.Name("silver_ring") + "~s~"; }
		else if (r < 890) { RpLoot.Give("gold_bracelet"); line = "~y~" + RpLoot.Name("gold_bracelet") + "~s~"; }
		else if (r < 940) { RpLoot.Give("signet_ring"); line = "~y~" + RpLoot.Name("signet_ring") + "~s~"; }
		else if (r < 970) { RpLoot.Give("gold_coin"); line = "~y~" + RpLoot.Name("gold_coin") + "~s~!"; }
		else if (r < 990) { RpLoot.Give("treasure_map"); line = "~y~" + RpLoot.Name("treasure_map") + "~s~!"; }
		else { RpLoot.Give("gold_bar"); line = "~y~" + RpLoot.Name("gold_bar") + "~s~!!!"; }
		detHas = false;
		detNextTgt = Game.GameTime + 15000;
		RpLoot.Note("~y~Находка:~s~ " + line + ".");
		GssiLog.Write("finds: металлоискатель — " + PlainLine(line));
	}

	private void MakeTreasureBlips()
	{
		try
		{
			trArea = BlipReg.Make(new Vector3(trCx, trCy, 0f), 120f);
			if (trArea != null) { trArea.Color = BlipColor.Green; trArea.Alpha = 90; trArea.Name = "Клад (примерная зона)"; }
			trIcon = BlipReg.Make(new Vector3(trCx, trCy, 0f));
			if (trIcon != null) { trIcon.Sprite = BlipSprite.Treasure; trIcon.Color = BlipColor.Yellow; trIcon.Scale = 0.9f; trIcon.Name = "Клад (примерная зона)"; }
		}
		catch (Exception ex) { GssiLog.Write("finds: blip клада " + ex.Message); }
	}

	private bool TryTreasure(Ped me, int now)
	{
		if (!trActive) return false;
		Vector3 flat = new Vector3(trX, trY, me.Position.Z);
		float dflat = flat.DistanceTo(me.Position);
		if (dflat > 100f) return false;
		if (!trZOk)
		{
			if (now >= trNextProbe)
			{
				trNextProbe = now + 400;
				ProbeTreasure(me);
			}
			return false;
		}
		Vector3 tp = new Vector3(trX, trY, trZ);
		float d = tp.DistanceTo(me.Position);
		if (d < 14f)
		{
			float k = 1.5f + 1.2f * (float)Math.Sin(now / 260.0);
			Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, trX, trY, trZ + 0.15f, 255, 215, 90, 2.2f, k);
		}
		if (d > 1.7f) return false;
		GssiHint.Frame("~INPUT_CONTEXT~ Копать: в земле что-то блестит");
		if (Game.IsControlJustPressed(Control.Context))
		{
			StartAct(Act.Treasure, "WORLD_HUMAN_GARDENER_PLANT", 6000, "Откапываете сундук...", () => TreasureLoot());
		}
		return true;
	}

	private void ProbeTreasure(Ped me)
	{
		trTries++;
		OutputArgument g = new OutputArgument();
		bool ok = Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, trX, trY, me.Position.Z + 30f, g, true, false);
		if (ok)
		{
			float gz = g.GetResult<float>();
			OutputArgument w = new OutputArgument();
			bool water = Function.Call<bool>(Hash.GET_WATER_HEIGHT, trX, trY, gz + 5f, w) && w.GetResult<float>() > gz - 0.2f;
			bool inside = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, trX, trY, gz + 1f) != 0;
			if (!water && !inside && Math.Abs(gz - me.Position.Z) < 30f)
			{
				trZ = gz; trZOk = true;
				SaveState();
				GssiLog.Write("finds: клад — точка на земле найдена (z " + gz.ToString("0.0", CultureInfo.InvariantCulture) + ") после " + trTries + " проб");
				return;
			}
		}
		if (trTries % 4 == 0 && trTries < 60)
		{

			float nx = trX + (float)(rnd.NextDouble() * 24 - 12), ny = trY + (float)(rnd.NextDouble() * 24 - 12);
			if (Math.Abs(nx - trCx) < 60f && Math.Abs(ny - trCy) < 60f) { trX = nx; trY = ny; }
		}
	}

	private void TreasureLoot()
	{
		long sum = trAmount;
		RpLoot.Money(sum);
		GssiNotify.Purchase("~y~Клад:~s~ вы откопали сундук! Внутри ~g~" + Money(sum) + "~s~.");
		try { GTA.Audio.PlaySoundFrontend("PURCHASE", "HUD_LIQUOR_STORE_SOUNDSET"); } catch { }
		GssiLog.Write("finds: клад откопан, " + Money(sum));
		trActive = false; trZOk = false; detHas = false; detIsTreasure = false;
		try { if (trArea != null && trArea.Exists()) trArea.Delete(); } catch { }
		try { if (trIcon != null && trIcon.Exists()) trIcon.Delete(); } catch { }
		trArea = null; trIcon = null;
		DeleteState();
	}

	private string StatePath()
	{
		string d = GssiLog.Dir;
		return d == null ? null : Path.Combine(d, "finds_state.txt");
	}

	private void SaveState()
	{
		string p = StatePath();
		if (p == null) return;
		try
		{
			File.WriteAllText(p, string.Format(CultureInfo.InvariantCulture, "treasure={0}|{1}|{2}|{3}|{4}", trX, trY, trCx, trCy, trAmount));
		}
		catch (Exception ex) { if (trSaveFail++ < 3) GssiLog.Write("finds: не записалось сохранение клада: " + ex.Message); }
	}

	private void DeleteState()
	{
		string p = StatePath();
		try { if (p != null && File.Exists(p)) File.Delete(p); } catch { }
	}

	private void LoadState()
	{
		trLoaded = true;
		string p = StatePath();
		try
		{
			if (p == null || !File.Exists(p)) return;
			string line = File.ReadAllText(p).Trim();
			if (!line.StartsWith("treasure=")) return;
			string[] a = line.Substring(9).Split('|');
			if (a.Length < 5) return;
			trX = float.Parse(a[0], CultureInfo.InvariantCulture);
			trY = float.Parse(a[1], CultureInfo.InvariantCulture);
			trCx = float.Parse(a[2], CultureInfo.InvariantCulture);
			trCy = float.Parse(a[3], CultureInfo.InvariantCulture);
			trAmount = int.Parse(a[4], CultureInfo.InvariantCulture);
			trActive = true; trZOk = false; trTries = 0;
			MakeTreasureBlips();
			GssiLog.Write("finds: клад восстановлен из сохранения, $" + trAmount);
		}
		catch (Exception ex) { GssiLog.Write("finds: чтение сохранения клада: " + ex.Message); }
	}
}
