using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Items;

namespace GssiLife;

public sealed class DivingScript : Script
{
	private sealed class Zone
	{
		public readonly string Name; public readonly float[][] Pts; public Vector3 Centre; public float Radius; public Blip Blip;
		public Zone(string name, float[][] pts)
		{
			Name = name; Pts = pts;
			float x = 0, y = 0, z = 0;
			foreach (float[] p in pts) { x += p[0]; y += p[1]; z += p[2]; }
			Centre = new Vector3(x / pts.Length, y / pts.Length, z / pts.Length);
			foreach (float[] p in pts) Radius = Math.Max(Radius, new Vector3(p[0], p[1], 0f).DistanceTo(new Vector3(Centre.X, Centre.Y, 0f)));
			Radius += 45f;
		}
	}

	private static readonly Zone[] Zones =
	{
		new Zone("Восточный порт", new[] { new[] { 1864.603f, -2969.040f, -43.647f }, new[] { 1862.825f, -3027.665f, -43.214f }, new[] { 1808.464f, -2988.835f, -45.475f }, new[] { 1803.117f, -2998.012f, -44.676f }, new[] { 1796.427f, -3016.335f, -47.170f } }),
		new Zone("Дель-Перро", new[] { new[] { -1876.681f, -1184.799f, -17.841f }, new[] { -1887.775f, -1196.699f, -23.068f }, new[] { -1882.653f, -1201.338f, -18.995f }, new[] { -1903.273f, -1208.602f, -22.026f }, new[] { -1938.580f, -1160.351f, -25.578f } }),
		new Zone("Грейт-Оушен, юг", new[] { new[] { -2744.139f, -560.734f, -50.103f }, new[] { -2791.518f, -511.984f, -55.843f }, new[] { -2771.026f, -492.228f, -51.070f }, new[] { -2804.065f, -476.060f, -49.456f }, new[] { -2821.096f, -434.994f, -41.353f } }),
		new Zone("Грейт-Оушен, север", new[] { new[] { -2900.037f, -435.979f, -37.283f }, new[] { -2866.451f, -428.840f, -37.709f }, new[] { -2897.140f, -418.298f, -39.882f }, new[] { -2864.731f, -418.886f, -40.338f }, new[] { -2881.335f, -406.442f, -41.171f } }),
		new Zone("Чумаш", new[] { new[] { -3257.732f, 1881.623f, -19.459f }, new[] { -3255.213f, 1897.936f, -20.545f }, new[] { -3233.280f, 1901.584f, -14.720f }, new[] { -3265.219f, 1941.329f, -22.116f }, new[] { -3203.106f, 1928.042f, -11.692f } }),
		new Zone("Занкудо", new[] { new[] { -3177.687f, 3058.001f, -33.036f }, new[] { -3180.808f, 3025.336f, -36.388f }, new[] { -3192.311f, 3011.324f, -40.072f } }),
		new Zone("Палето, залив", new[] { new[] { -1017.898f, 6332.637f, -7.443f }, new[] { -1028.666f, 6338.829f, -8.870f }, new[] { -1034.255f, 6380.606f, -9.950f }, new[] { -1087.104f, 6377.872f, -11.828f }, new[] { -1080.512f, 6389.944f, -9.039f } }),
		new Zone("Палето, море", new[] { new[] { -1038.793f, 6603.984f, -28.738f }, new[] { -1024.568f, 6590.598f, -28.937f }, new[] { -962.643f, 6589.606f, -29.376f }, new[] { -973.862f, 6574.554f, -23.477f }, new[] { -973.719f, 6538.116f, -31.357f } })
	};

	private static readonly Vector3 ShopPos = new Vector3(-1684.13f, -1068.91f, 13.15f);
	private const float ShopHeading = 100f;
	private const int ScubaPrice = 650;

	private static readonly string[] CoralProps = { "prop_coral_bush_01", "prop_coral_flat_01", "prop_coral_pillar_01", "prop_coral_stone_03", "prop_starfish_01" };
	private static readonly string[] CrateProps = { "prop_box_wood05a", "prop_mb_crate_01a", "prop_box_wood02a_pu" };

	private sealed class Find
	{
		public Zone Z; public int Idx; public Vector3 Pos; public string Item, Name; public Prop Prop; public bool Live;
	}

	private static readonly string[] DiveItems = { "coral_red", "coral_blue", "pearl", "old_coin", "sunken_crate" };

	private readonly Random rnd = new Random();
	private readonly List<Find> finds = new List<Find>();
	private readonly HashSet<string> taken = new HashSet<string>();
	private readonly Dictionary<string, bool> have = new Dictionary<string, bool>();
	private readonly RpLoot.DigitKeys keys = new RpLoot.DigitKeys();
	private int dayKey = -1, offAt, slowAt, errAt, scubaAt, grabAt = -1;
	private bool off, blipsMade, scubaOn, started;
	private Find grabbing;
	private Ped shop; private Blip shopBlip; private int shopAt;
	private bool menu; private int coolUntil;

	public DivingScript()
	{
		Interval = 0;
		Tick += OnTick;
		Aborted += (o, e) => { try { Wipe(); DropShop(); DropBlips(); } catch { } };
	}

	private void Err(string where, Exception ex)
	{
		int now = Game.GameTime;
		if (errAt != 0 && now - errAt < 20000) return;
		errAt = now;
		GssiLog.Write("diving: " + where + " " + ex.GetType().Name + ": " + ex.Message);
	}

	private static int DayKey()
	{
		return Function.Call<int>(Hash.GET_CLOCK_MONTH) * 40 + Function.Call<int>(Hash.GET_CLOCK_DAY_OF_MONTH);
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
				try { o = GssiLog.Dir != null && File.Exists(Path.Combine(GssiLog.Dir, "diving-off.txt")); } catch { }
				if (o != off) { off = o; GssiLog.Write("diving: " + (o ? "выключено файлом diving-off.txt" : "включено")); }
				if (off) { Wipe(); DropShop(); DropBlips(); SetScuba(false); return; }
			}
			if (off || Game.IsLoading) return;
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || me.IsDead) { grabbing = null; menu = false; return; }
			if (!started)
			{
				started = true;
				BuildFinds();
				ItemSetup();
				GssiLog.Write("diving: старт, зон " + Zones.Length);
			}
			if (!blipsMade) MakeBlips();
			if (now >= slowAt) { slowAt = now + 500; Slow(me, now); }
			if (menu) MenuTick(me, now);
			else
			{
				Draw(me);
				Fast(me, now);
				if (grabbing == null) ShopHint(me, now);
			}
		}
		catch (Exception ex) { Err("tick", ex); }
	}

	private static void ItemSetup()
	{
		Fence.Register("coral_red", 0, "loot");
		Fence.Register("coral_blue", 0, "loot");
		Fence.Register("sunken_crate", 0, "loot");
		Fence.Register("pearl", 0, "loot");
		Fence.Register("old_coin", 0, "loot");
	}

	private void BuildFinds()
	{
		finds.Clear();
		int day = DayKey();
		dayKey = day;
		taken.Clear();
		foreach (Zone z in Zones)
		{
			for (int i = 0; i < z.Pts.Length; i++)
			{
				float[] p = z.Pts[i];
				uint h = (uint)(day * 7919 + (int)Math.Abs(p[0]) * 31 + (int)Math.Abs(p[1])) * 2654435761u;
				int r = (int)((h >> 8) % 100);
				string item = r < 35 ? "coral_red" : r < 55 ? "coral_blue" : r < 70 ? "pearl" : r < 85 ? "old_coin" : "sunken_crate";
				finds.Add(new Find { Z = z, Idx = i, Pos = new Vector3(p[0], p[1], p[2]), Item = item, Name = RpLoot.Name(item) });
			}
		}
		GssiLog.Write("diving: находки дня " + day + ": " + finds.Count);
	}

	private bool ModelOk(string m)
	{
		if (have.TryGetValue(m, out bool ok)) return ok;
		try { ok = new Model(m).IsInCdImage; } catch { ok = false; }
		have[m] = ok;
		return ok;
	}

	private string PickProp(string item)
	{
		string[] list = item == "sunken_crate" ? CrateProps : CoralProps;
		foreach (string m in list) if (ModelOk(m)) return m;
		return null;
	}

	private void Spawn(Find f)
	{
		f.Live = true;
		string name = PickProp(f.Item);
		if (name == null) return;
		Model m = new Model(name);
		m.Request();
		int t0 = Game.GameTime;
		while (!m.IsLoaded && Game.GameTime - t0 < 400) Script.Wait(0);
		if (!m.IsLoaded) return;
		f.Prop = World.CreateProp(m, f.Pos, false, false);
		try { m.MarkAsNoLongerNeeded(); } catch { }
		if (f.Prop != null && f.Prop.Exists()) { f.Prop.IsPositionFrozen = true; f.Prop.IsPersistent = true; }
	}

	private void Despawn(Find f)
	{
		f.Live = false;
		try { if (f.Prop != null && f.Prop.Exists()) f.Prop.Delete(); } catch { }
		f.Prop = null;
	}

	private void Wipe()
	{
		foreach (Find f in finds) Despawn(f);
		grabbing = null;
	}

	private string Key(Find f) { return f.Z.Name + "#" + f.Idx; }

	private void Slow(Ped me, int now)
	{
		int dk = DayKey();
		if (dk != dayKey) { Wipe(); BuildFinds(); }
		Vector3 p = me.Position;
		foreach (Find f in finds)
		{
			bool done = taken.Contains(Key(f));
			float d = p.DistanceTo(f.Pos);
			if (!f.Live && !done && d < 80f) Spawn(f);
			else if (f.Live && (done || d > 120f)) Despawn(f);
		}
		ScubaStep(me, now);
		ShopStep(me, now);
	}

	private void Draw(Ped me)
	{
		Vector3 p = me.Position;
		foreach (Find f in finds)
		{
			if (!f.Live || taken.Contains(Key(f))) continue;
			if (p.DistanceTo(f.Pos) > 55f) continue;
			int r = f.Item == "sunken_crate" ? 255 : f.Item == "old_coin" ? 255 : 80;
			int g = f.Item == "sunken_crate" ? 140 : f.Item == "old_coin" ? 220 : 230;
			int b = f.Item == "sunken_crate" ? 40 : f.Item == "old_coin" ? 80 : 255;
			Function.Call(Hash.DRAW_MARKER, 28, f.Pos.X, f.Pos.Y, f.Pos.Z + 0.25f, 0f, 0f, 0f, 0f, 0f, 0f, 0.55f, 0.55f, 0.55f, r, g, b, 90, false, true, 2, false, 0, 0, false);
			Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, f.Pos.X, f.Pos.Y, f.Pos.Z + 0.4f, r, g, b, 7f, 3f);
		}
	}

	private void Fast(Ped me, int now)
	{
		if (grabbing != null) { GrabTick(me, now); return; }
		if (now < coolUntil || !me.IsSwimmingUnderWater || GssiHint.ModWindowOpen) return;
		Find best = null; float bd = 2.6f;
		foreach (Find f in finds)
		{
			if (!f.Live || taken.Contains(Key(f))) continue;
			float d = me.Position.DistanceTo(f.Pos);
			if (d < bd) { bd = d; best = f; }
		}
		if (best == null) return;
		GssiHint.Frame("~INPUT_CONTEXT~ Собрать: " + best.Name);
		if (Game.IsControlJustPressed(Control.Context)) { grabbing = best; grabAt = now; }
	}

	private void GrabTick(Ped me, int now)
	{
		Find f = grabbing;
		if (!me.IsSwimmingUnderWater || me.Position.DistanceTo(f.Pos) > 3.8f || taken.Contains(Key(f)))
		{
			grabbing = null; coolUntil = now + 400;
			RpLoot.Note("~y~Водолаз:~s~ сбор прерван.");
			return;
		}
		float t = Math.Min(1f, (now - grabAt) / 2500f);
		RpLoot.Rect(0.5f, 0.82f, 0.22f, 0.018f, 0, 0, 0, 170);
		RpLoot.Rect(0.5f - 0.11f + 0.11f * t, 0.82f, 0.22f * t, 0.012f, 80, 220, 255, 230);
		RpLoot.Text("Собираю: " + f.Name, 0.5f, 0.79f, 0.34f, 255, 255, 255);
		if (t < 1f) return;
		grabbing = null; coolUntil = now + 500;
		taken.Add(Key(f));
		Despawn(f);
		int n = f.Item == "pearl" || f.Item == "sunken_crate" ? 1 : rnd.Next(1, 3);
		if (RpLoot.Give(f.Item, n))
		{
			RpLoot.Note("~b~Водолаз:~s~ найдено — " + f.Name + (n > 1 ? " ×" + n : "") + ".");
			GssiLog.Write("diving: собрано " + f.Item + " ×" + n + " (" + f.Z.Name + ")");
		}
		else RpLoot.Note("~y~Водолаз:~s~ инвентарь недоступен.");
	}

	private void SetScuba(bool on)
	{
		try
		{
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists()) return;
			Function.Call(Hash.SET_ENABLE_SCUBA, me.Handle, on);
			Function.Call(Hash.SET_PED_MAX_TIME_UNDERWATER, me.Handle, on ? 600f : 10f);
		}
		catch { }
		scubaOn = on;
	}

	private void ScubaStep(Ped me, int now)
	{
		bool has = RpLoot.Count("scuba_gear") > 0;
		if (has && (!scubaOn || now - scubaAt > 4000)) { scubaAt = now; if (!scubaOn) GssiLog.Write("diving: акваланг надет"); SetScuba(true); }
		else if (!has && scubaOn) { GssiLog.Write("diving: акваланг снят"); SetScuba(false); }
	}

	private void ShopStep(Ped me, int now)
	{
		float d = me.Position.DistanceTo2D(ShopPos);
		if (shop == null && d < 100f && !RpLoot.Indoors(me))
		{
			Model m = new Model("a_m_m_salton_01");
			if (!m.IsInCdImage) return;
			m.Request();
			int t0 = Game.GameTime;
			while (!m.IsLoaded && Game.GameTime - t0 < 500) Script.Wait(0);
			if (!m.IsLoaded) return;
			Vector3 at = ShopPos;
			OutputArgument g = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, at.X, at.Y, at.Z + 1.5f, g, false, false)) at.Z = g.GetResult<float>();
			shop = World.CreatePed(m, at, ShopHeading);
			try { m.MarkAsNoLongerNeeded(); } catch { }
			if (shop != null && shop.Exists())
			{
				shop.IsPersistent = true; shop.BlockPermanentEvents = true;
				Function.Call(Hash.SET_ENTITY_INVINCIBLE, shop.Handle, true);
				Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, shop.Handle, "WORLD_HUMAN_STAND_IMPATIENT", 0, true);
			}
			else shop = null;
		}
		else if (shop != null && d > 160f) DropShop();
	}

	private void DropShop()
	{
		try { if (shop != null && shop.Exists()) shop.Delete(); } catch { }
		shop = null;
		menu = false;
	}

	private int DiveCount(out long money)
	{
		int n = 0; money = 0;
		foreach (string id in DiveItems)
		{
			int c = RpLoot.Count(id);
			if (c <= 0) continue;
			n += c; money += (long)c * Fence.PriceToday(id);
		}
		return n;
	}

	private void MenuTick(Ped me, int now)
	{
		if (shop == null || !shop.Exists() || me.IsDead || me.Position.DistanceTo(shop.Position) > 5f) { menu = false; coolUntil = now + 500; return; }
		int n = DiveCount(out long money);
		bool has = RpLoot.Count("scuba_gear") > 0;
		GssiHint.Menu("Дайв-магазин~n~1 — " + (has ? "Акваланг уже есть" : "Купить акваланг $" + ScubaPrice) + "~n~2 — Продать находки: " + n + " шт., $" + money.ToString("N0", CultureInfo.InvariantCulture) + "~n~ПКМ / Backspace — закрыть");
		if (keys.Cancel()) { menu = false; coolUntil = now + 600; return; }
		int k = keys.Poll();
		if (k == 1 && !has)
		{
			if (GssiEconomy.Money < ScubaPrice) { GssiNotify.Purchase("~r~Не хватает денег: нужно $" + ScubaPrice); return; }
			if (!RpLoot.Give("scuba_gear")) { GssiNotify.Purchase("~r~Инвентарь недоступен."); return; }
			GssiEconomy.Money -= ScubaPrice;
			GssiNotify.Purchase("~g~Куплен акваланг~s~. Списано $" + ScubaPrice + ". Под водой воздуха хватит на 10 минут, пока он в инвентаре.");
			GssiLog.Write("diving: куплен акваланг");
			try { GssiLifeScript.Instance?.SaveNow(); } catch { }
		}
		else if (k == 2 && n > 0)
		{
			long sum = 0;
			foreach (string id in DiveItems)
			{
				int c = RpLoot.Count(id);
				if (c <= 0) continue;
				int pr = Fence.PriceToday(id);
				if (!RpLoot.Take(id, c)) continue;
				sum += (long)c * pr;
			}
			if (sum > 0) { GssiEconomy.Money += sum; GssiNotify.Purchase("~g~Продано находок на $" + sum.ToString("N0", CultureInfo.InvariantCulture)); GssiLog.Write("diving: продано находок на $" + sum); try { GssiLifeScript.Instance?.SaveNow(); } catch { } }
		}
	}

	private void ShopHint(Ped me, int now)
	{
		if (shop == null || !shop.Exists() || now < coolUntil || me.IsInVehicle() || me.IsDead || GssiHint.ModWindowOpen) return;
		if (me.Position.DistanceTo(shop.Position) > 2.6f) return;
		GssiHint.Frame("~INPUT_CONTEXT~ Дайв-магазин: акваланг, продать находки");
		if (Game.IsControlJustPressed(Control.Context)) { menu = true; keys.Reset(); }
	}

	private void MakeBlips()
	{
		blipsMade = true;
		foreach (Zone z in Zones)
		{
			try
			{
				Blip b = BlipReg.Make(new Vector3(z.Centre.X, z.Centre.Y, 0f), z.Radius);
				if (b == null) continue;
				b.Color = BlipColor.Blue;
				Function.Call(Hash.SET_BLIP_ALPHA, b.Handle, 90);
				b.Name = "Подводные тайники: " + z.Name;
				z.Blip = b;
			}
			catch (Exception ex) { Err("blip", ex); }
		}
		try
		{
			shopBlip = BlipReg.Make(ShopPos);
			if (shopBlip != null) { shopBlip.Sprite = BlipSprite.Store; shopBlip.Color = BlipColor.Blue; shopBlip.Scale = 0.7f; shopBlip.IsShortRange = true; shopBlip.Name = "Дайв-магазин"; }
		}
		catch (Exception ex) { Err("shop blip", ex); }
	}

	private void DropBlips()
	{
		foreach (Zone z in Zones) { try { if (z.Blip != null && z.Blip.Exists()) z.Blip.Delete(); } catch { } z.Blip = null; }
		try { if (shopBlip != null && shopBlip.Exists()) shopBlip.Delete(); } catch { }
		shopBlip = null;
		blipsMade = false;
	}
}
