using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public sealed class VineyardScript : Script
{
	private static readonly Vector3 Foreman = new Vector3(-1877.35f, 2132.57f, 127.93f);
	private static readonly Vector3 Press = new Vector3(-1928.8f, 2059.75f, 141.0f);
	private static readonly float[][] Vines =
	{
		new[] { -1875.41f, 2100.37f, 138.86f }, new[] { -1908.69f, 2107.48f, 131.31f }, new[] { -1866.04f, 2112.64f, 134.41f }, new[] { -1907.76f, 2125.35f, 124.03f },
		new[] { -1850.31f, 2142.95f, 122.30f }, new[] { -1888.22f, 2164.51f, 114.81f }, new[] { -1835.52f, 2180.59f, 104.88f }, new[] { -1891.98f, 2208.35f, 94.56f },
		new[] { -1720.37f, 2182.03f, 106.18f }, new[] { -1808.52f, 2173.14f, 107.63f }, new[] { -1784.22f, 2222.80f, 92.86f }, new[] { -1889.13f, 2250.05f, 79.63f },
		new[] { -1861.16f, 2254.32f, 81.04f }, new[] { -1886.75f, 2272.45f, 70.81f }, new[] { -1845.49f, 2274.63f, 73.33f }, new[] { -1687.28f, 2195.76f, 97.87f },
		new[] { -1741.18f, 2173.22f, 114.39f }, new[] { -1743.17f, 2141.11f, 121.18f }, new[] { -1813.84f, 2089.57f, 134.21f }, new[] { -1698.71f, 2150.65f, 110.41f }
	};

	private const int WinePrice = 90, WineCount = 6;
	private const string KeyWineDay = "vineyard.wineday";

	private sealed class Vine { public Vector3 Pos; public bool Done; public Blip Blip; public bool Ground; }

	private enum Ph { Off, Picking, Carry }

	private readonly Random rnd = new Random();
	private readonly List<Vine> vines = new List<Vine>();
	private readonly RpLoot.DigitKeys keys = new RpLoot.DigitKeys();
	private Ph ph = Ph.Off;
	private bool off, menu, blipsMade, started;
	private int offAt, slowAt, errAt, coolUntil, picked, quota, pickAt = -1;
	private long pay;
	private Vine picking;
	private Ped boss; private Blip mainBlip, pressBlip;
	private Prop crate;
	private bool lastInVeh;

	public VineyardScript()
	{
		Interval = 0;
		Tick += OnTick;
		Aborted += (o, e) => { try { EndShift(false); DropBoss(); DropBlips(); } catch { } };
	}

	private void Err(string where, Exception ex)
	{
		int now = Game.GameTime;
		if (errAt != 0 && now - errAt < 20000) return;
		errAt = now;
		GssiLog.Write("vineyard: " + where + " " + ex.GetType().Name + ": " + ex.Message);
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			int now = Game.GameTime;
			if (now >= offAt)
			{
				offAt = now + 5000;
				bool o = false;
				try { o = GssiLog.Dir != null && File.Exists(Path.Combine(GssiLog.Dir, "vineyard-off.txt")); } catch { }
				if (o != off) { off = o; GssiLog.Write("vineyard: " + (o ? "выключено файлом vineyard-off.txt" : "включено")); }
				if (off) { EndShift(false); DropBoss(); DropBlips(); return; }
			}
			if (off || Game.IsLoading) return;
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists()) return;
			if (me.IsDead) { if (ph != Ph.Off) { GssiLog.Write("vineyard: смена прервана (игрок погиб)"); EndShift(false); } menu = false; return; }
			if (!started) { started = true; GssiLog.Write("vineyard: старт"); }
			if (!blipsMade) MakeBlips();
			if (now >= slowAt) { slowAt = now + 500; Slow(me, now); }
			if (menu) { MenuTick(me, now); return; }
			Fast(me, now);
		}
		catch (Exception ex) { Err("tick", ex); }
	}

	private static string Money(long v) { return "$" + v.ToString("N0", CultureInfo.InvariantCulture); }

	private void Slow(Ped me, int now)
	{
		float d = me.Position.DistanceTo2D(Foreman);
		if (boss == null && d < 110f && !RpLoot.Indoors(me)) MakeBoss();
		else if (boss != null && d > 170f) DropBoss();
		if (ph != Ph.Off && me.Position.DistanceTo2D(Foreman) > 1500f) { GssiLog.Write("vineyard: смена прервана (ушли далеко)"); GssiNotify.Job("Виноградник", "смена прервана"); EndShift(false); }
		if (ph == Ph.Picking)
		{
			foreach (Vine v in vines)
			{
				if (v.Done || v.Ground) continue;
				if (v.Pos.DistanceTo2D(me.Position) > 90f) continue;
				OutputArgument g = new OutputArgument();
				if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, v.Pos.X, v.Pos.Y, v.Pos.Z + 6f, g, false, false)) v.Pos = new Vector3(v.Pos.X, v.Pos.Y, g.GetResult<float>());
				v.Ground = true;
			}
		}
		if (ph == Ph.Carry && crate != null)
		{
			bool inVeh = me.IsInVehicle();
			if (inVeh != lastInVeh) { lastInVeh = inVeh; try { crate.IsVisible = !inVeh; } catch { } }
		}
	}

	private void MakeBoss()
	{
		Model m = new Model("a_m_m_farmer_01");
		if (!m.IsInCdImage) return;
		m.Request();
		int t0 = Game.GameTime;
		while (!m.IsLoaded && Game.GameTime - t0 < 500) Script.Wait(0);
		if (!m.IsLoaded) return;
		Vector3 at = Foreman;
		OutputArgument g = new OutputArgument();
		if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, at.X, at.Y, at.Z + 3f, g, false, false)) at.Z = g.GetResult<float>();
		boss = World.CreatePed(m, at, 90f);
		try { m.MarkAsNoLongerNeeded(); } catch { }
		if (boss == null || !boss.Exists()) { boss = null; return; }
		boss.IsPersistent = true; boss.BlockPermanentEvents = true;
		Function.Call(Hash.SET_ENTITY_INVINCIBLE, boss.Handle, true);
		Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, boss.Handle, "WORLD_HUMAN_CLIPBOARD", 0, true);
	}

	private void DropBoss()
	{
		try { if (boss != null && boss.Exists()) boss.Delete(); } catch { }
		boss = null; menu = false;
	}

	private void Fast(Ped me, int now)
	{
		if (now < coolUntil || GssiHint.ModWindowOpen) return;
		if (picking != null) { PickTick(me, now); return; }
		if (me.IsInVehicle() || me.IsRagdoll || me.IsSwimming) return;
		Vector3 p = me.Position;

		if (boss != null && boss.Exists() && p.DistanceTo(boss.Position) < 2.6f)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ Бригадир виноградника: смена, вино");
			if (Game.IsControlJustPressed(Control.Context)) { menu = true; keys.Reset(); }
			return;
		}
		if (ph == Ph.Picking)
		{
			DrawVines(p);
			foreach (Vine v in vines)
			{
				if (v.Done || p.DistanceTo2D(v.Pos) > 1.8f || Math.Abs(p.Z - v.Pos.Z) > 2.5f) continue;
				GssiHint.Frame("~INPUT_CONTEXT~ Собрать грозди (" + picked + "/" + quota + ")");
				if (Game.IsControlJustPressed(Control.Context)) StartPick(me, v, now);
				return;
			}
		}
		else if (ph == Ph.Carry)
		{
			Function.Call(Hash.DRAW_MARKER, 1, Press.X, Press.Y, Press.Z - 0.9f, 0f, 0f, 0f, 0f, 0f, 0f, 2.2f, 2.2f, 1.2f, 160, 60, 200, 110, false, false, 2, false, 0, 0, false);
			if (p.DistanceTo(Press) < 3.2f)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Сдать ящик на пресс (" + Money(pay) + ")");
				if (Game.IsControlJustPressed(Control.Context)) Deliver(now);
			}
		}
	}

	private void DrawVines(Vector3 p)
	{
		foreach (Vine v in vines)
		{
			if (v.Done || p.DistanceTo2D(v.Pos) > 70f) continue;
			Function.Call(Hash.DRAW_MARKER, 1, v.Pos.X, v.Pos.Y, v.Pos.Z - 0.15f, 0f, 0f, 0f, 0f, 0f, 0f, 0.9f, 0.9f, 0.5f, 140, 60, 190, 120, false, false, 2, false, 0, 0, false);
		}
	}

	private void StartPick(Ped me, Vine v, int now)
	{
		picking = v; pickAt = now;
		me.Task.ClearAll();
		Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, me.Handle, "WORLD_HUMAN_GARDENER_PLANT", 0, true);
	}

	private void PickTick(Ped me, int now)
	{
		float t = Math.Min(1f, (now - pickAt) / 3000f);
		if (RpLoot.Interrupted(now - pickAt) || me.IsInVehicle() || me.Position.DistanceTo2D(picking.Pos) > 2.6f)
		{
			me.Task.ClearAll();
			picking = null; coolUntil = now + 400;
			return;
		}
		RpLoot.Rect(0.5f, 0.82f, 0.22f, 0.018f, 0, 0, 0, 170);
		RpLoot.Rect(0.5f - 0.11f + 0.11f * t, 0.82f, 0.22f * t, 0.012f, 160, 80, 220, 230);
		RpLoot.Text("Собираю виноград", 0.5f, 0.79f, 0.34f, 255, 255, 255);
		if (t < 1f) return;
		me.Task.ClearAll();
		Vine v = picking; picking = null; coolUntil = now + 300;
		v.Done = true;
		try { if (v.Blip != null && v.Blip.Exists()) v.Blip.Delete(); } catch { }
		v.Blip = null;
		picked++;
		long rate = rnd.Next(40, 71);
		pay += rate;
		if (picked >= quota) StartCarry(me);
		else RpLoot.Note("~p~Виноградник:~s~ собрано " + picked + " из " + quota + ".");
	}

	private void StartCarry(Ped me)
	{
		ph = Ph.Carry;
		pay += rnd.Next(200, 501);
		Model m = new Model("prop_cs_cardbox_01");
		if (m.IsInCdImage)
		{
			m.Request();
			int t0 = Game.GameTime;
			while (!m.IsLoaded && Game.GameTime - t0 < 400) Script.Wait(0);
			if (m.IsLoaded)
			{
				crate = World.CreateProp(m, me.Position, false, false);
				try { m.MarkAsNoLongerNeeded(); } catch { }
				if (crate != null && crate.Exists())
				{
					int bone = Function.Call<int>(Hash.GET_PED_BONE_INDEX, me.Handle, 24818);
					Function.Call(Hash.ATTACH_ENTITY_TO_ENTITY, crate.Handle, me.Handle, bone, 0.0f, 0.45f, 0.0f, 0f, 0f, 90f, false, false, false, false, 2, true);
				}
			}
		}
		try
		{
			pressBlip = BlipReg.Make(Press);
			if (pressBlip != null) { pressBlip.Sprite = BlipSprite.Standard; pressBlip.Color = BlipColor.Yellow; pressBlip.Name = "Пресс (сдать ящик)"; pressBlip.ShowRoute = true; }
		}
		catch { }
		GssiNotify.Job("Виноградник", "ящик собран — отнесите к прессу");
		GssiLog.Write("vineyard: ящик собран, к оплате " + Money(pay));
	}

	private void Deliver(int now)
	{
		GssiEconomy.Money += pay;
		GssiNotify.Purchase("~g~Виноградник:~s~ смена закончена, оплата " + Money(pay));
		GssiLog.Write("vineyard: смена оплачена " + Money(pay) + " (лоз " + quota + ")");
		EndShift(true);
		coolUntil = now + 800;
		try { GssiLifeScript.Instance?.SaveNow(); } catch { }
	}

	private void EndShift(bool paid)
	{
		try { if (crate != null && crate.Exists()) crate.Delete(); } catch { }
		crate = null;
		foreach (Vine v in vines) { try { if (v.Blip != null && v.Blip.Exists()) v.Blip.Delete(); } catch { } v.Blip = null; }
		vines.Clear();
		try { if (pressBlip != null && pressBlip.Exists()) pressBlip.Delete(); } catch { }
		pressBlip = null;
		picking = null; ph = Ph.Off; picked = 0; quota = 0; pay = 0; lastInVeh = false;
	}

	private void MenuTick(Ped me, int now)
	{
		if (boss == null || !boss.Exists() || me.Position.DistanceTo(boss.Position) > 5f) { menu = false; coolUntil = now + 500; return; }
		PlayerState st = GssiLifeScript.Instance?.StateForMenu;
		long wd = 0;
		if (st != null && st.Data.TryGetValue(KeyWineDay, out string sv)) long.TryParse(sv, NumberStyles.Integer, CultureInfo.InvariantCulture, out wd);
		bool wineOk = BusinessBank.DayNo != wd;
		string l1 = ph == Ph.Off ? "1 — Начать смену (10–15 лоз, $40–70 за гроздь + премия)" : "1 — Смена уже идёт (" + picked + "/" + quota + ")";
		string l2 = wineOk ? "2 — Ящик вина со скидкой: " + WineCount + " бутылок за $" + WinePrice : "2 — Ящик вина (сегодня уже брали)";
		GssiHint.Menu("Виноградник Марло~n~" + l1 + "~n~" + l2 + "~n~3 — Закончить смену без оплаты~n~ПКМ / Backspace — закрыть");
		if (keys.Cancel()) { menu = false; coolUntil = now + 600; return; }
		int k = keys.Poll();
		if (k == 1 && ph == Ph.Off) { StartShift(); menu = false; coolUntil = now + 600; }
		else if (k == 2 && wineOk && st != null)
		{
			if (GssiEconomy.Money < WinePrice) { GssiNotify.Purchase("~r~Не хватает денег: нужно $" + WinePrice); return; }
			if (!RpLoot.Give("wine", WineCount)) { GssiNotify.Purchase("~r~Инвентарь недоступен."); return; }
			GssiEconomy.Money -= WinePrice;
			st.Data[KeyWineDay] = BusinessBank.DayNo.ToString(CultureInfo.InvariantCulture);
			try { GssiLifeScript.Instance?.SaveNow(); } catch { }
			GssiNotify.Purchase("~g~Куплен ящик вина~s~ (" + WineCount + " бутылок). Списано $" + WinePrice);
			GssiLog.Write("vineyard: куплен ящик вина");
		}
		else if (k == 3 && ph != Ph.Off) { EndShift(false); GssiNotify.Job("Виноградник", "смена закончена без оплаты"); menu = false; coolUntil = now + 600; }
	}

	private void StartShift()
	{
		EndShift(false);
		quota = rnd.Next(10, 16);
		var idx = new List<int>();
		for (int i = 0; i < Vines.Length; i++) idx.Add(i);
		for (int i = idx.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); int t = idx[i]; idx[i] = idx[j]; idx[j] = t; }
		for (int n = 0; n < quota && n < idx.Count; n++)
		{
			float[] s = Vines[idx[n]];
			Vine v = new Vine { Pos = new Vector3(s[0], s[1], s[2]) };
			try
			{
				v.Blip = BlipReg.Make(v.Pos);
				if (v.Blip != null) { v.Blip.Sprite = BlipSprite.Standard; v.Blip.Scale = 0.55f; Function.Call(Hash.SET_BLIP_COLOUR, v.Blip.Handle, 27); v.Blip.Name = "Лоза"; v.Blip.IsShortRange = true; }
			}
			catch { }
			vines.Add(v);
		}
		quota = vines.Count;
		ph = Ph.Picking; picked = 0; pay = 0;
		GssiNotify.Job("Виноградник", "смена: соберите " + quota + " гроздей (отмечено на карте)");
		GssiLog.Write("vineyard: смена начата, лоз " + quota);
	}

	private void MakeBlips()
	{
		blipsMade = true;
		try
		{
			mainBlip = BlipReg.Make(Foreman);
			if (mainBlip != null) { mainBlip.Sprite = (BlipSprite)478; Function.Call(Hash.SET_BLIP_COLOUR, mainBlip.Handle, 27); mainBlip.Scale = 0.8f; mainBlip.IsShortRange = true; mainBlip.Name = "Виноградник (подработка)"; }
		}
		catch (Exception ex) { Err("blip", ex); }
	}

	private void DropBlips()
	{
		try { if (mainBlip != null && mainBlip.Exists()) mainBlip.Delete(); } catch { }
		mainBlip = null; blipsMade = false;
	}
}
