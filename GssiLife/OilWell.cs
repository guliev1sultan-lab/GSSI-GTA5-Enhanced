using System;
using System.Collections.Generic;
using System.Globalization;
using GTA;
using GTA.Math;
using GTA.Native;
using Control = GTA.Control;

namespace GssiLife;

public static class OilWell
{
	public const string Pfx = "oil.";
	public const string Id = "oilwell";
	public const string Name = "Нефтяные вышки Мурьета";
	public const string BizId = "Нефтяные вышки Мурьета";
	public const long Price = 2400000L;
	public const long Daily = 20000L;
	public const long Capacity = 1500L;
	public const int Wells = 2;
	public const long RepairCost = 12000L;
	public const string Desc = "Две качалки на нефтяном поле Мурьета. Добыча идёт сама день и ночь, нефть копится на складе (до 1 500 барр.). У вагончика — «Продать нефть»: выручка в банк бизнеса. Раз в несколько дней качалка ломается — её надо починить.";
	public const string CatLabel = "Нефтяная вышка";
	public const string Glyph = "Н";
	public const int Kind = 1;
	public const int ColR = 40, ColG = 40, ColB = 40;

	public static readonly Vector3 Anchor = new Vector3(1703.5f, -1635.0f, 111.49f);
	internal static readonly Vector3[] WellPos = { new Vector3(1674.0f, -1650.5f, 110.2f), new Vector3(1737.56f, -1635.58f, 110.88f) };

	internal static string KeyOwned => Pfx + "owned";
	internal static string KeyStock => Pfx + "stock";
	internal static string KeyT => Pfx + "t";
	internal static string KeyBreakAt => Pfx + "breakat";
	internal static string KeyBroken => Pfx + "broken";

	private static PlayerState St => GssiLifeScript.Instance?.StateForMenu;

	public static bool Owned()
	{
		try { PlayerState s = St; return s != null && s.Data.TryGetValue(KeyOwned, out string v) && v == "1"; }
		catch { return false; }
	}

	internal static string Money(long v) => "$" + v.ToString("N0", CultureInfo.InvariantCulture);

	internal static long GetL(PlayerState s, string k)
	{
		try { return s.Data.TryGetValue(k, out string v) && long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out long n) ? n : 0L; }
		catch { return 0L; }
	}

	internal static void SetL(PlayerState s, string k, long v) { s.Data[k] = v.ToString(CultureInfo.InvariantCulture); }

	internal static long NowMin()
	{
		TimeSpan t = World.CurrentTimeOfDay;
		return (long)BusinessBank.DayNo * 1440L + (long)t.TotalMinutes;
	}

	internal static long BarrelPrice() => 55 + (BusinessBank.DayNo * 7 % 11);

	internal static string Buy(PlayerState st)
	{
		if (st == null) return "Мод ещё загружается";
		if (Owned()) return "Уже ваше";
		if (st.Bank < Price) return "Не хватает денег: нужно " + Money(Price) + ", на личном счёте " + Money(st.Bank);
		st.Bank -= Price;
		st.Data[KeyOwned] = "1";
		SetL(st, KeyStock, 0);
		SetL(st, KeyT, NowMin());
		SetL(st, KeyBreakAt, NowMin() + 1440L * (3 + new Random().Next(0, 5)));
		st.Data[KeyBroken] = "0";
		GssiLog.Write("oil: куплено за " + Price.ToString(CultureInfo.InvariantCulture));
		try { Reputation.Add(40, "купил: " + Name); } catch { }
		SaleKit.Persist();
		GssiLog.Write("oil: сохранено");
		return null;
	}

	public static string BuyFromMap() => Buy(St);

	public static long SellValue() => Owned() ? SaleKit.Share(Price) : -1L;

	public static string Sell()
	{
		PlayerState st = St;
		if (st == null) return "Мод ещё загружается";
		if (!Owned()) return "Вышки уже не ваши";
		string r = SaleKit.Outside();
		if (r != null) return r;
		long v = SaleKit.Share(Price);
		if ((r = SaleKit.CanReceive(st, v)) != null) return r;
		st.Data.Remove(KeyOwned); st.Data.Remove(KeyStock); st.Data.Remove(KeyT); st.Data.Remove(KeyBreakAt); st.Data.Remove(KeyBroken);
		long toCeo = BusinessBank.MoveSafeToCeo(BizId, "Проданы нефтяные вышки: деньги из их сейфа перенесены в сейф CEO");
		st.Bank += v;
		GssiLog.Write("oil: проданы за " + v + (toCeo > 0 ? ", из сейфа в сейф CEO " + toCeo : ""));
		SaleKit.Persist();
		return Name + " проданы за " + Money(v);
	}
}

public sealed class OilWellScript : Script
{
	private const float SpawnDist = 250f, DropDist = 320f;
	private readonly Random rnd = new Random();
	private int nextSlow, nextProd, nextBlip, errAt, nextScene, scanFails, scanLog;
	private Blip blip;
	private bool blipUp;
	private readonly List<Prop> props = new List<Prop>();
	private bool sceneUp;
	private readonly Vector3[] wellGround = new Vector3[2];
	private bool groundOk;
	private Vector3 hutGround;
	private long stockCache;
	private bool brokenCache;

	public OilWellScript()
	{
		Interval = 0;
		Tick += OnTick;
		Aborted += (s, e) => { try { DeleteBlip(); Despawn("мод остановлен"); } catch { } };
	}

	private void Err(string where, Exception ex)
	{
		if (Game.GameTime < errAt) return;
		errAt = Game.GameTime + 10000;
		GssiLog.Write("oil: " + where + " " + ex.GetType().Name + ": " + ex.Message);
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			if (Game.IsLoading) return;
			PlayerState st = GssiLifeScript.Instance?.StateForMenu;
			if (st == null) return;
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists()) return;
			int now = Game.GameTime;
			if (now >= nextSlow) { nextSlow = now + 700; Slow(st, me, now); }
			if (now >= nextProd) { nextProd = now + 2000; Produce(st); }
			if (OilWell.Owned() && !me.IsDead) Fast(st, me, now);
		}
		catch (Exception ex) { Err("tick", ex); }
	}

	private void Produce(PlayerState st)
	{
		if (!OilWell.Owned()) return;
		long nowMin = OilWell.NowMin();
		long last = OilWell.GetL(st, OilWell.KeyT);
		if (last <= 0 || nowMin < last) { OilWell.SetL(st, OilWell.KeyT, nowMin); return; }
		if (nowMin == last) return;
		bool broken = st.Data.TryGetValue(OilWell.KeyBroken, out string b) && b == "1";
		long breakAt = OilWell.GetL(st, OilWell.KeyBreakAt);
		if (breakAt <= 0) { breakAt = nowMin + 1440L * 4; OilWell.SetL(st, OilWell.KeyBreakAt, breakAt); }
		long stock = OilWell.GetL(st, OilWell.KeyStock);
		bool changed = false;
		if (!broken)
		{
			long end = Math.Min(nowMin, breakAt);
			long mins = Math.Min(end - last, 1440L * 3);
			if (mins > 0)
			{
				stock = Math.Min(OilWell.Capacity * 1000L, stock + mins * 250L * OilWell.Wells);
				OilWell.SetL(st, OilWell.KeyStock, stock);
				changed = true;
			}
			if (nowMin >= breakAt)
			{
				st.Data[OilWell.KeyBroken] = "1";
				GssiLog.Write("oil: качалки встали (поломка), на складе " + stock / 1000 + " барр.");
				try { GTA.UI.Screen.ShowSubtitle("~y~Нефтяные вышки:~s~ качалка сломалась — нужен ремонт", 3500); } catch { }
				changed = true;
			}
		}
		OilWell.SetL(st, OilWell.KeyT, nowMin);
		if (changed) { try { GssiLifeScript.Instance?.SaveNow(); } catch { } }
	}

	private void Slow(PlayerState st, Ped me, int now)
	{
		bool owned = OilWell.Owned();
		stockCache = owned ? OilWell.GetL(st, OilWell.KeyStock) : 0;
		brokenCache = owned && st.Data.TryGetValue(OilWell.KeyBroken, out string b) && b == "1";
		if (now >= nextBlip)
		{
			nextBlip = now + 3000;
			if (owned && !blipUp)
			{
				Blip bl = BlipReg.Make(OilWell.Anchor);
				bl.Sprite = (BlipSprite)436;
				bl.Scale = 0.85f;
				bl.IsShortRange = false;
				bl.Name = "Нефтяные вышки Мурьета (ваши)";
				OwnBlip.Style(bl);
				blip = bl; blipUp = true;
			}
			else if (!owned && blipUp) { DeleteBlip(); }
		}

		float d = me.Position.DistanceTo2D(OilWell.Anchor);
		if (!owned || d > DropDist) { if (sceneUp || props.Count > 0) Despawn(owned ? "игрок ушёл (" + (int)d + " м)" : "не куплено"); return; }
		if (d > SpawnDist || now < nextScene) return;
		if (Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle) != 0) return;
		nextScene = now + 1500;
		if (!sceneUp) BuildScene();
	}

	private void DeleteBlip()
	{
		try { if (blip != null && blip.Exists()) blip.Delete(); } catch { }
		blip = null; blipUp = false;
	}

	private static bool Ground(float x, float y, float from, out float gz)
	{
		OutputArgument o = new OutputArgument();
		bool ok = Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x, y, from, o, false, false);
		gz = ok ? o.GetResult<float>() : 0f;
		return ok;
	}

	private void BuildScene()
	{
		Function.Call(Hash.REQUEST_COLLISION_AT_COORD, OilWell.Anchor.X, OilWell.Anchor.Y, OilWell.Anchor.Z);
		bool all = true;
		for (int i = 0; i < OilWell.WellPos.Length; i++)
		{
			Vector3 w = OilWell.WellPos[i];
			if (!Ground(w.X, w.Y, w.Z + 25f, out float gz) || Math.Abs(gz - w.Z) > 12f) { all = false; break; }
			wellGround[i] = new Vector3(w.X, w.Y, gz);
		}
		if (all)
		{
			Vector3 a = OilWell.Anchor;
			if (!Ground(a.X, a.Y, a.Z + 25f, out float hz) || Math.Abs(hz - a.Z) > 12f) all = false; else hutGround = new Vector3(a.X, a.Y, hz);
		}
		if (!all)
		{
			scanFails++;
			if (Game.GameTime > scanLog) { scanLog = Game.GameTime + 20000; GssiLog.Write("oil: земля у вышек не найдена (проба " + scanFails + ") — жду загрузки"); }
			nextScene = Game.GameTime + (scanFails < 5 ? 3000 : 15000);
			return;
		}
		groundOk = true;
		int made = 0;
		foreach (string m in new[] { "p_oil_pjack_03_s", "p_oil_pjack_01_s" })
		{
			Model mod = new Model(m);
			if (!mod.IsInCdImage || !mod.IsValid) continue;
			if (!mod.IsLoaded) { mod.Request(); return; }
			for (int i = 0; i < wellGround.Length; i++)
			{
				Prop p = World.CreateProp(mod, wellGround[i], new Vector3(0f, 0f, i == 0 ? 20f : 200f), false, true);
				if (p != null && p.Exists()) { p.IsPositionFrozen = true; p.IsPersistent = true; props.Add(p); made++; }
			}
			break;
		}
		MakeProp("prop_portacabin01", hutGround + new Vector3(2.5f, 1.0f, 0f), 100f, ref made);
		MakeProp("prop_barrel_01a", hutGround + new Vector3(-2.0f, 2.2f, 0f), 0f, ref made);
		MakeProp("prop_barrel_01a", hutGround + new Vector3(-2.9f, 2.6f, 0f), 40f, ref made);
		MakeProp("prop_barrel_02a", hutGround + new Vector3(-2.4f, 3.4f, 0f), 80f, ref made);
		sceneUp = true;
		GssiLog.Write("oil: сцена поставлена, предметов " + made);
	}

	private void MakeProp(string name, Vector3 pos, float heading, ref int made)
	{
		try
		{
			Model m = new Model(name);
			if (!m.IsInCdImage || !m.IsValid) return;
			if (!m.IsLoaded) { m.Request(); int t = 0; while (!m.IsLoaded && t++ < 30) Script.Yield(); if (!m.IsLoaded) return; }
			if (!Ground(pos.X, pos.Y, pos.Z + 4f, out float gz) || Math.Abs(gz - hutGround.Z) > 3f) return;
			Prop p = World.CreateProp(m, new Vector3(pos.X, pos.Y, gz), new Vector3(0f, 0f, heading), false, true);
			if (p != null && p.Exists()) { p.IsPositionFrozen = true; p.IsPersistent = true; props.Add(p); made++; }
		}
		catch { }
	}

	private void Despawn(string why)
	{
		int n = props.Count;
		foreach (Prop p in props) { try { if (p != null && p.Exists()) { p.IsPersistent = false; p.Delete(); } } catch { } }
		props.Clear();
		bool was = sceneUp;
		sceneUp = false; groundOk = false; scanFails = 0;
		if (was || n > 0) GssiLog.Write("oil: сцена убрана (" + why + "), предметов " + n);
	}

	private void Fast(PlayerState st, Ped me, int now)
	{
		Vector3 pos = me.Position;
		if (pos.DistanceTo2D(OilWell.Anchor) > 60f) return;
		if (me.IsInVehicle() || me.IsInCombat || me.IsRagdoll || me.IsFalling || GssiHint.ModWindowOpen) return;
		Vector3 hut = groundOk ? hutGround : OilWell.Anchor;
		float dh = pos.DistanceTo2D(hut);
		if (dh < 25f && Math.Abs(pos.Z - hut.Z) < 4f)
			World.DrawMarker(MarkerType.Cylinder, new Vector3(hut.X, hut.Y, hut.Z - 1f), Vector3.Zero, Vector3.Zero, new Vector3(1.3f, 1.3f, 0.6f), System.Drawing.Color.FromArgb(110, 90, 150, 240));
		if (dh < 2.0f && Math.Abs(pos.Z - hut.Z) < 3f)
		{
			long barrels = stockCache / 1000L;
			long price = OilWell.BarrelPrice();
			if (barrels < 1) { GssiHint.Frame("Склад нефти: " + barrels + "/" + OilWell.Capacity + " барр." + (brokenCache ? " Качалка сломана — почините" : "")); return; }
			GssiHint.Frame("~INPUT_CONTEXT~ Продать нефть: " + barrels + " барр. = " + OilWell.Money(barrels * price));
			if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("oil-sell", 1500)) SellOil(st);
			return;
		}
		for (int i = 0; i < OilWell.WellPos.Length; i++)
		{
			Vector3 w = groundOk ? wellGround[i] : OilWell.WellPos[i];
			if (pos.DistanceTo2D(w) > 25f) continue;
			if (brokenCache) World.DrawMarker(MarkerType.Cylinder, new Vector3(w.X, w.Y, w.Z - 1f), Vector3.Zero, Vector3.Zero, new Vector3(1.3f, 1.3f, 0.6f), System.Drawing.Color.FromArgb(120, 240, 120, 60));
			if (!brokenCache || pos.DistanceTo2D(w) > 3.2f) continue;
			GssiHint.Frame("~INPUT_CONTEXT~ Починить качалку " + OilWell.Money(OilWell.RepairCost));
			if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("oil-repair", 1500)) Repair(st);
			return;
		}
	}

	private void SellOil(PlayerState st)
	{
		long milli = OilWell.GetL(st, OilWell.KeyStock);
		long barrels = milli / 1000L;
		if (barrels < 1) return;
		long price = OilWell.BarrelPrice();
		long gross = barrels * price;
		OilWell.SetL(st, OilWell.KeyStock, milli - barrels * 1000L);
		GssiLedger.Income(OilWell.BizId, gross, "Нефть: продано " + barrels + " барр. по " + OilWell.Money(price));
		stockCache = OilWell.GetL(st, OilWell.KeyStock);
		GssiLog.Write("oil: продано " + barrels + " барр. по " + price + " = " + gross + " (банк бизнеса)");
		SaleKit.Persist();
		try { GTA.UI.Screen.ShowSubtitle("Нефть продана: " + barrels + " барр. ~g~" + OilWell.Money(gross) + "~s~ — в банк бизнеса", 3000); } catch { }
	}

	private void Repair(PlayerState st)
	{
		if (!BusinessBank.Spend(OilWell.BizId, OilWell.RepairCost, "Нефтяные вышки: ремонт качалки"))
		{
			try { GTA.UI.Screen.ShowSubtitle("~r~Не хватает денег в сейфах бизнеса~s~ на ремонт (" + OilWell.Money(OilWell.RepairCost) + ")", 3000); } catch { }
			return;
		}
		long nowMin = OilWell.NowMin();
		st.Data[OilWell.KeyBroken] = "0";
		OilWell.SetL(st, OilWell.KeyT, nowMin);
		OilWell.SetL(st, OilWell.KeyBreakAt, nowMin + 1440L * (3 + rnd.Next(0, 5)));
		brokenCache = false;
		GssiLog.Write("oil: качалка починена за " + OilWell.RepairCost);
		SaleKit.Persist();
		try { GTA.UI.Screen.ShowSubtitle("~g~Качалка починена.~s~ Добыча идёт", 2500); } catch { }
	}
}
