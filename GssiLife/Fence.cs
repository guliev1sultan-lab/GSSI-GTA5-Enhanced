using System;
using System.Collections.Generic;
using System.Text;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Items;

namespace GssiLife;

public static class Fence
{
	private sealed class Entry { public int Base; public string Group; }

	private static readonly Dictionary<string, Entry> items = new Dictionary<string, Entry>();
	private static int dayKeyCached = -1;

	static Fence()
	{

		foreach (string id in new[] { "fish_roach", "fish_perch", "fish_carp", "fish_trout", "fish_mackerel", "fish_salmon", "fish_pike", "fish_tuna", "fish_sturgeon", "fish_marlin" })
			Register(id, CatalogPrice(id, 100), "fish");
		foreach (string id in new[] { "junk_boot", "junk_can", "junk_bottle", "junk_scrap" })
			Register(id, CatalogPrice(id, 100), "fish");

		foreach (string id in new[] { "meat_venison", "meat_boar", "meat_puma", "meat_coyote", "meat_rabbit", "hide_deer", "hide_boar", "hide_puma", "hide_coyote", "hide_rabbit", "hide_torn" })
			Register(id, CatalogPrice(id, 100), "hunt");

		foreach (string id in new[] { "old_coin", "silver_ring", "signet_ring", "gold_bracelet", "earrings", "gold_coin", "gold_nugget", "gold_bar", "gold_tooth", "gold_medal",
			"diamond_ring", "engagement_ring", "stud_earrings", "hoop_earrings", "gold_chain", "watch_cheap", "watch_gold", "watch_luxury", "leather_wallet", "coin_purse",
			"handbag", "designer_bag", "smartphone", "phone_old", "phone_cracked", "tablet", "laptop", "headphones", "earbuds", "pager", "battery", "floppy", "music_cd", "dvd_movie" })
			Register(id, 0, "loot");
	}

	private static int CatalogPrice(string id, int percent)
	{
		ItemDef d = ItemCatalog.Get(id);
		return d == null ? -percent : Math.Max(1, d.Price * percent / 100);
	}

	public static void Register(string itemId, int basePrice, string group = null)
	{
		if (string.IsNullOrEmpty(itemId)) return;
		if (group == null)
		{
			if (itemId.StartsWith("fish_") || itemId.StartsWith("junk_")) group = "fish";
			else if (itemId.StartsWith("meat_") || itemId.StartsWith("hide_")) group = "hunt";
			else group = "loot";
		}
		items[itemId] = new Entry { Base = basePrice, Group = group };
	}

	public static bool IsRegistered(string itemId) { return itemId != null && items.ContainsKey(itemId); }

	private static int BaseOf(string id, Entry e)
	{
		if (e.Base > 0) return e.Base;
		ItemDef d = ItemCatalog.Get(id);
		if (d == null) return 0;
		int pct = e.Base == 0 ? 55 : -e.Base;
		return Math.Max(1, d.Price * pct / 100);
	}

	private static int DayKey()
	{
		int d = Function.Call<int>(Hash.GET_CLOCK_DAY_OF_MONTH);
		int m = Function.Call<int>(Hash.GET_CLOCK_MONTH);
		int y = Function.Call<int>(Hash.GET_CLOCK_YEAR);
		return y * 400 + m * 32 + d;
	}

	private static double Factor(string id, int day)
	{
		unchecked
		{
			uint h = 2166136261u;
			foreach (char c in id) { h ^= c; h *= 16777619u; }
			h ^= (uint)day; h *= 16777619u; h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
			return 0.85 + 0.30 * ((h % 10001) / 10000.0);
		}
	}

	public static int PriceToday(string itemId)
	{
		if (itemId == null || !items.TryGetValue(itemId, out Entry e)) return 0;
		int b = BaseOf(itemId, e);
		if (b <= 0) return 0;
		return Math.Max(1, (int)Math.Round(b * Factor(itemId, DayKey())));
	}

	internal static string GroupOf(string itemId) { return items.TryGetValue(itemId, out Entry e) ? e.Group : null; }

	internal static void Totals(string group, out int pieces, out long money)
	{
		pieces = 0; money = 0;
		Inventory inv = RpLoot.Inv;
		if (inv == null) return;
		foreach (var kv in items)
		{
			if (group != null && kv.Value.Group != group) continue;
			int n = inv.Count(kv.Key);
			if (n <= 0) continue;
			pieces += n;
			money += (long)n * PriceToday(kv.Key);
		}
	}

	internal static long Sell(string group, out int pieces)
	{
		pieces = 0;
		Inventory inv = RpLoot.Inv;
		if (inv == null) return 0;
		long sum = 0;
		var keys = new List<string>(items.Keys);
		foreach (string id in keys)
		{
			if (group != null && items[id].Group != group) continue;
			int n = inv.Count(id);
			if (n <= 0) continue;
			int price = PriceToday(id);
			if (price <= 0) continue;
			if (!inv.Remove(id, n)) continue;
			sum += (long)n * price;
			pieces += n;
		}
		if (sum > 0) RpLoot.Money(sum);
		return sum;
	}
}

public sealed class FenceScript : Script
{
	private sealed class Spot
	{
		public readonly string Name; public readonly Vector3 Pos; public readonly float Heading;
		public Ped Ped; public Blip Blip; public bool Grounded; public float Gz; public int NextTry;
		public Spot(string n, float x, float y, float z, float h) { Name = n; Pos = new Vector3(x, y, z); Heading = h; }
	}

	private readonly Spot[] spots =
	{
		new Spot("Скупщик · Строберри", 106.24f, -1280.32f, 29.24f, 210f),
		new Spot("Скупщик · Вайнвуд", 223.98f, 121.53f, 102.76f, 160f),
		new Spot("Скупщик · Миррор-парк", 882.67f, -160.26f, 77.11f, 330f)
	};

	private static readonly string[] Models = { "a_m_m_eastsa_02", "a_m_m_soucent_03", "s_m_m_strvend_01", "a_m_y_soucent_02" };
	private const float SpawnDist = 130f, DropDist = 190f, UseDist = 2.6f, CloseDist = 4.5f;

	private readonly RpLoot.DigitKeys keys = new RpLoot.DigitKeys();
	private int open = -1, nextSlow, nextRefresh, lastMenuAt = -10000, sinceOpen;
	private string menuText = "";
	private bool blipsMade;

	public FenceScript()
	{
		Tick += (s, e) => { try { Step(); } catch (Exception ex) { GssiLog.Write("fence: " + ex.Message); } };
		Aborted += (s, e) => { try { Cleanup(); } catch { } };
		Interval = 0;
	}

	private void Cleanup()
	{
		foreach (Spot sp in spots)
		{
			try { if (sp.Ped != null && sp.Ped.Exists()) { sp.Ped.IsPersistent = false; sp.Ped.Delete(); } } catch { }
			sp.Ped = null;
			try { if (sp.Blip != null && sp.Blip.Exists()) sp.Blip.Delete(); } catch { }
			sp.Blip = null;
		}
		open = -1;
	}

	private void Step()
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;
		int now = Game.GameTime;
		if (!blipsMade && now > 5000) MakeBlips();
		if (now >= nextSlow)
		{
			nextSlow = now + 700;
			Slow(me);
		}
		if (open >= 0) MenuTick(me);
		else Near(me);
	}

	private void MakeBlips()
	{
		blipsMade = true;
		foreach (Spot sp in spots)
		{
			try
			{
				Blip b = BlipReg.Make(sp.Pos);
				if (b == null) continue;
				b.Sprite = BlipSprite.DollarSign;
				b.Color = BlipColor.Yellow;
				b.Scale = 0.8f;
				b.IsShortRange = true;
				b.Name = sp.Name;
				sp.Blip = b;
			}
			catch (Exception ex) { GssiLog.Write("fence: blip " + ex.Message); }
		}
		GssiLog.Write("fence: точки скупщика созданы (" + spots.Length + ")");
	}

	private void Slow(Ped me)
	{
		int now = Game.GameTime;
		foreach (Spot sp in spots)
		{
			float d = sp.Pos.DistanceTo(me.Position);
			bool have = sp.Ped != null && sp.Ped.Exists();
			if (have && (d > DropDist || sp.Ped.IsDead))
			{
				try { sp.Ped.IsPersistent = false; sp.Ped.Delete(); } catch { }
				sp.Ped = null;
				have = false;
			}
			if (!have && d < SpawnDist && now >= sp.NextTry) SpawnPed(sp);
		}
	}

	private void SpawnPed(Spot sp)
	{
		sp.NextTry = Game.GameTime + 5000;
		try
		{
			OutputArgument gz = new OutputArgument();
			if (!Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, sp.Pos.X, sp.Pos.Y, sp.Pos.Z + 3f, gz, false, false)) return;
			float z = gz.GetResult<float>();
			if (Math.Abs(z - sp.Pos.Z) > 4f) z = sp.Pos.Z - 1f;
			foreach (string n in Models)
			{
				Model m = new Model(n);
				if (!Spawn.Known(m)) continue;
				Ped p = Spawn.Ped(m, new Vector3(sp.Pos.X, sp.Pos.Y, z), sp.Heading, "fence");
				m.MarkAsNoLongerNeeded();
				if (p == null || !p.Exists()) continue;
				p.IsPersistent = true;
				p.BlockPermanentEvents = true;
				p.IsInvincible = true;
				p.CanRagdoll = false;
				Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, p.Handle, "WORLD_HUMAN_STAND_IMPATIENT", 0, true);
				p.IsPositionFrozen = true;
				sp.Ped = p;
				GssiLog.Write("fence: скупщик создан — " + sp.Name);
				return;
			}
		}
		catch (Exception ex) { GssiLog.Write("fence: spawn " + ex.Message); }
	}

	private void Near(Ped me)
	{
		if (!RpLoot.Free(me)) return;
		for (int i = 0; i < spots.Length; i++)
		{
			Spot sp = spots[i];
			if (sp.Pos.DistanceTo(me.Position) > UseDist) continue;
			if (Math.Abs(sp.Pos.Z - me.Position.Z) > 4f) continue;
			GssiHint.Frame("~INPUT_CONTEXT~ Скупщик: продать найденное, рыбу, мясо");
			if (Game.IsControlJustPressed(Control.Context) && Game.GameTime - lastMenuAt > 600)
			{
				open = i;
				sinceOpen = Game.GameTime;
				keys.Reset();
				nextRefresh = 0;
				GssiLog.Write("fence: окно открыто — " + sp.Name);
			}
			return;
		}
	}

	private void MenuTick(Ped me)
	{
		Spot sp = spots[open];
		if (me.IsDead || me.IsInVehicle() || sp.Pos.DistanceTo(me.Position) > CloseDist || keys.Cancel())
		{
			CloseMenu();
			return;
		}
		int now = Game.GameTime;
		Game.DisableControlThisFrame(Control.FrontendPause);
		Game.DisableControlThisFrame(Control.FrontendPauseAlternate);
		if (now >= nextRefresh)
		{
			nextRefresh = now + 500;
			Build();
		}
		GssiHint.Menu(menuText);
		int k = keys.Poll();
		if (k == 0) return;
		string group = k == 1 ? null : k == 2 ? "fish" : k == 3 ? "hunt" : k == 4 ? "loot" : "-";
		if (group == "-") return;
		Fence.Totals(group, out int pcs, out long money);
		if (pcs <= 0)
		{
			GTA.UI.Notification.PostTicker("~y~Скупщик:~s~ у вас нечего показать по этому разделу.", false);
			return;
		}
		long sum = Fence.Sell(group, out int sold);
		GssiNotify.Purchase("~y~Скупщик:~s~ продано " + sold + " шт. на ~g~$" + sum.ToString("N0") + "~s~");
		GssiLog.Write("fence: продано " + sold + " шт. на $" + sum + " (" + (group ?? "всё") + ")");
		Snd(true);
		nextRefresh = 0;
	}

	private static void Snd(bool ok)
	{
		try { GTA.Audio.PlaySoundFrontend(ok ? "PURCHASE" : "ERROR", "HUD_LIQUOR_STORE_SOUNDSET"); } catch { }
	}

	private void CloseMenu()
	{
		open = -1;
		lastMenuAt = Game.GameTime;
	}

	private void Build()
	{
		Fence.Totals(null, out int a, out long am);
		Fence.Totals("fish", out int f, out long fm);
		Fence.Totals("hunt", out int h, out long hm);
		Fence.Totals("loot", out int l, out long lm);
		var sb = new StringBuilder();
		sb.Append("~y~").Append(spots[open].Name).Append("~s~~n~Цены сегодня ±15 % от базовых, завтра будут другие.~n~");
		sb.Append(Row(1, "Продать всё", a, am)).Append("~n~");
		sb.Append(Row(2, "Рыба и мусор с рыбалки", f, fm)).Append("~n~");
		sb.Append(Row(3, "Мясо и шкуры", h, hm)).Append("~n~");
		sb.Append(Row(4, "Найденное и краденое", l, lm)).Append("~n~");
		sb.Append("ПКМ / Backspace — закрыть");
		menuText = sb.ToString();
	}

	private static string Row(int n, string name, int pcs, long money)
	{
		return pcs > 0 ? "~y~" + n + "~s~ — " + name + ": " + pcs + " шт., ~g~$" + money.ToString("N0") + "~s~" : "~c~" + n + " — " + name + ": нет~s~";
	}
}
