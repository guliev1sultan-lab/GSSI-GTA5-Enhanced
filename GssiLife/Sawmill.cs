using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Control = GTA.Control;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public static class Sawmill
{
	public const string Pfx = "sawmill.";
	public const string Id = "sawmill";
	public const string Name = "Лесопилка Палето-Форест";
	public const string BizId = "Лесопилка Палето-Форест";
	public const long Price = 1600000L;
	public const long Daily = 10000L;
	public const bool SaleBlip = true;
	public const string Desc = "Лесопилка в Палето-Форест: большой двор, штабеля брёвен, цеха. После покупки здесь идёт работа: рабочие, погрузчик, лесовоз с брёвнами приезжает и уезжает, у ворот своя охрана. Доход идёт в банк бизнеса каждый игровой день.";

	public static readonly Vector3 Anchor = new Vector3(-566.0f, 5388.0f, 70.0f);

	internal static readonly Vector3 Yard = new Vector3(-568.0f, 5362.0f, 70.0f);

	public const string CatLabel = "Лесопилка";
	public const string Glyph = "Л";
	public const int Kind = 1;
	public const int ColR = 120, ColG = 90, ColB = 50;

	private static string KeyOwned => Pfx + "owned";
	internal static string KeyDay => Pfx + "day";

	public static bool Owned()
	{
		try
		{
			PlayerState s = GssiLifeScript.Instance?.StateForMenu;
			return s != null && s.Data.TryGetValue(KeyOwned, out string v) && v == "1";
		}
		catch { return false; }
	}

	internal static string Money(long v) => "$" + v.ToString("N0", CultureInfo.InvariantCulture);

	internal static string Buy(PlayerState st)
	{
		if (st == null) return "Мод ещё загружается";
		if (Owned()) return "Уже ваше";
		if (st.Bank < Price) return "Не хватает денег: нужно " + Money(Price) + ", на личном счёте " + Money(st.Bank);
		st.Bank -= Price;
		st.Data[KeyOwned] = "1";
		st.Data[KeyDay] = BusinessBank.DayNo.ToString(CultureInfo.InvariantCulture);
		GssiLog.Write("sawmill: куплена за " + Price.ToString(CultureInfo.InvariantCulture));
		try { Reputation.Add(40, "купил: " + Name); } catch { }
		Persist();
		GssiLog.Write("sawmill: сохранено");
		return null;
	}

	public static string BuyFromMap() => Buy(GssiLifeScript.Instance?.StateForMenu);

	internal static void Persist()
	{
		try { GssiLifeScript.Instance?.SaveNow(); } catch { }
		try { File.WriteAllText(Path.Combine(Path.GetDirectoryName(typeof(Sawmill).Assembly.Location), "GssiLife", "do_save.txt"), "1"); } catch { }
	}
}

public sealed class SawmillScript : Script
{
	private const float SpawnDist = 250f, DropDist = 320f;
	private static readonly string[] SignModels = { "prop_forsale_lrg_01", "prop_forsale_lrg_02", "prop_forsale_sign_01", "prop_forsale_dyn_02" };
	private static readonly string[] LogModels =
	{
		"prop_logpile_01", "prop_logpile_02", "prop_logpile_03", "prop_logpile_04", "prop_logpile_05", "prop_logpile_06", "prop_logpile_07",
		"prop_woodpile_01a", "prop_woodpile_01b", "prop_woodpile_01c", "prop_woodpile_02a", "prop_woodpile_03a"
	};
	private static readonly string[] WorkerModels = { "s_m_y_construct_01", "s_m_y_construct_02", "s_m_m_gardener_01" };
	private static readonly string[] Scenarios = { "WORLD_HUMAN_HAMMERING", "WORLD_HUMAN_WELDING", "WORLD_HUMAN_CLIPBOARD", "WORLD_HUMAN_CONST_DRILL", "WORLD_HUMAN_HAMMERING", "WORLD_HUMAN_STAND_IMPATIENT" };

	private readonly Random rnd = new Random();
	private int errAt, nextSlow, nextBlip, nextIncome, nextKeep;
	private bool wasOwned, ownedKnown;

	private Vector3 circle;
	private bool circleOk;
	private int circleTries, circleNext;
	private Prop sign;
	private Blip blip;
	private bool blipOwned;
	private Model signModel;
	private bool signChosen;
	private int menu;
	private int menuAt;
	private bool cancelPrev;
	private int coolUntil;

	private bool up, laid;
	private int scanI, scanFails, scanNext, tickNext, scanLoggedAt;
	private readonly List<Vector3> cells = new List<Vector3>();
	private float yardZ;
	private Vector3 hub, parkAt, roadNode;
	private float parkHeading;
	private bool parkOk;
	private readonly List<Vector3> far = new List<Vector3>();
	private readonly List<Ped> workers = new List<Ped>(), guards = new List<Ped>();
	private readonly List<Vector3> workerCell = new List<Vector3>();
	private readonly List<Prop> props = new List<Prop>();
	private Vehicle forklift, truck, trailer;
	private Ped liftDriver, truckDriver;
	private Vector3 liftA, liftB;
	private bool liftHaveRoute, liftToB;
	private int liftNext;
	private readonly Queue<string> queue = new Queue<string>();
	private bool queued;
	private int refillAt;

	private int truckState, truckAt, farIdx;

	public SawmillScript()
	{
		Interval = 0;
		Tick += OnTick;
		Aborted += (o, e) => Cleanup();
	}

	private void Err(string where, Exception ex)
	{
		if (Game.GameTime < errAt) return;
		errAt = Game.GameTime + 10000;
		GssiLog.Write("sawmill: " + where + " " + ex.GetType().Name + ": " + ex.Message);
	}

	private static bool Img(string m) { try { return new Model(m).IsInCdImage; } catch { return false; } }

	private static bool Ground(float x, float y, float from, out float gz)
	{
		OutputArgument o = new OutputArgument();
		bool ok = Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x, y, from, o, false, false);
		gz = ok ? o.GetResult<float>() : 0f;
		return ok;
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			if (Game.IsLoading) return;
			PlayerState st = GssiLifeScript.Instance?.StateForMenu;
			if (st == null) return;
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || me.IsDead) { menu = 0; return; }
			int now = Game.GameTime;
			if (menu != 0) { MenuTick(st, me, now); return; }
			if (now >= nextSlow) { nextSlow = now + 700; Slow(st, me, now); }
			Fast(me, now);
		}
		catch (Exception ex) { Err("tick", ex); }
	}

	private void Cleanup()
	{
		try { DeleteSign(); DeleteBlip(); } catch { }
		try { Despawn("мод остановлен"); } catch { }
		menu = 0;
	}

	private void Slow(PlayerState st, Ped me, int now)
	{
		Vector3 pos = me.Position;
		int myInt = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle);
		bool owned = Sawmill.Owned();
		if (!ownedKnown || owned != wasOwned) { ownedKnown = true; wasOwned = owned; nextBlip = 0; }
		float d = pos.DistanceTo2D(Sawmill.Anchor);
		float dy = pos.DistanceTo2D(Sawmill.Yard);

		if (myInt == 0 && d < 90f && !circleOk && now >= circleNext) FindCircle(now);
		if (!owned && circleOk && myInt == 0 && d < 60f && sign == null) CreateSign();
		if (owned || d > 130f || myInt != 0) DeleteSign();

		if (now >= nextBlip) { nextBlip = now + 3000; Blips(owned); }
		if (now >= nextIncome) { nextIncome = now + 5000; Income(st); }

		if (!owned) { if (up || queued || laid) Despawn("не куплено"); return; }
		if (dy > DropDist) { if (up || queued || laid || cells.Count > 0) Despawn("игрок ушёл (" + (int)dy + " м)"); return; }
		if (dy > SpawnDist || myInt != 0) return;
		if (now < tickNext) return;
		tickNext = now + 700;
		Function.Call(Hash.REQUEST_COLLISION_AT_COORD, Sawmill.Yard.X, Sawmill.Yard.Y, Sawmill.Yard.Z);
		if (!laid) { Scan(now); return; }
		if (!queued) { BuildQueue(); queued = true; }
		int made = 0;
		while (queue.Count > 0 && made < 3) { SpawnOne(queue.Dequeue()); made++; }
		if (queue.Count == 0 && !up)
		{
			up = true;
			GssiLog.Write("sawmill: поставлено — рабочих " + workers.Count + ", охраны " + guards.Count + ", штабелей " + props.Count + ", погрузчик " + (forklift != null) + ", лесовоз " + (truck != null));
		}
		if (up) Keep(now);
	}

	private bool GroundCell(float x, float y, float refZ, float zTol, out Vector3 g)
	{
		g = Vector3.Zero;
		if (!Ground(x, y, 140f, out float gz)) return false;
		if (Math.Abs(gz - refZ) > zTol) return false;
		if (Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, x, y, gz + 1f) != 0) return false;
		if (World.Raycast(new Vector3(x, y, gz + 0.6f), new Vector3(0f, 0f, 1f), 7f, IntersectFlags.Map | IntersectFlags.Objects).DidHit) return false;
		g = new Vector3(x, y, gz);
		return true;
	}

	private void FindCircle(int now)
	{
		circleTries++;
		circleNext = now + 1500;
		Vector3 a = Sawmill.Anchor;
		for (float r = 0f; r <= 14.01f; r += 2f)
		{
			int steps = r < 0.5f ? 1 : 12;
			for (int k = 0; k < steps; k++)
			{
				double ang = k * Math.PI * 2.0 / steps;
				float x = a.X + (float)Math.Cos(ang) * r, y = a.Y + (float)Math.Sin(ang) * r;
				if (!GroundCell(x, y, a.Z, 12f, out Vector3 g)) continue;

				if (Ground(x + 3f, y, g.Z + 3f, out float g1) && Math.Abs(g1 - g.Z) > 1.2f) continue;
				if (Ground(x, y + 3f, g.Z + 3f, out float g2) && Math.Abs(g2 - g.Z) > 1.2f) continue;
				circle = g;
				circleOk = true;
				GssiLog.Write("sawmill: круг продажи на земле z=" + g.Z.ToString("0.0", CultureInfo.InvariantCulture) + " у " + g.X.ToString("0.0", CultureInfo.InvariantCulture) + ", " + g.Y.ToString("0.0", CultureInfo.InvariantCulture) + " (проба " + circleTries + ", радиус " + r + ")");
				return;
			}
		}
		if (circleTries == 1 || circleTries % 10 == 0) GssiLog.Write("sawmill: земля для круга не найдена (проба " + circleTries + ") — жду загрузки");
		if (circleTries >= 6) circleNext = now + 8000;
	}

	private void CreateSign()
	{
		if (!signChosen)
		{
			foreach (string name in SignModels)
			{
				Model m = new Model(name);
				if (m.IsInCdImage && m.IsValid) { signModel = m; GssiLog.Write("sawmill: модель таблички " + name); break; }
			}
			signChosen = true;
			if (!signModel.IsValid) GssiLog.Write("sawmill: модель таблички не найдена (только круг)");
		}
		if (!signModel.IsValid) return;
		if (!signModel.IsLoaded) { signModel.Request(); return; }
		float sx = circle.X, sy = circle.Y - 1.8f, sz = circle.Z;
		if (!Ground(sx, sy, circle.Z + 3f, out float g) || Math.Abs(g - circle.Z) > 1.0f) return;
		sz = g;
		Prop p = World.CreateProp(signModel, new Vector3(sx, sy, sz), new Vector3(0f, 0f, 0f), false, true);
		if (p == null || !p.Exists()) return;
		p.IsPositionFrozen = true;
		p.IsPersistent = true;
		sign = p;
	}

	private void DeleteSign()
	{
		try { if (sign != null && sign.Exists()) { sign.IsPersistent = false; sign.Delete(); } } catch { }
		sign = null;
	}

	private void DeleteBlip()
	{
		try { if (blip != null && blip.Exists()) blip.Delete(); } catch { }
		blip = null;
	}

	private void Blips(bool owned)
	{
		if (!owned && !Sawmill.SaleBlip) { DeleteBlip(); return; }
		if (blip != null && blip.Exists() && blipOwned == owned) return;
		DeleteBlip();
		Blip b = BlipReg.Make(Sawmill.Anchor);
		b.Sprite = (BlipSprite)40;
		b.Scale = 0.85f;
		b.IsShortRange = owned ? false : true;
		if (owned) { b.Name = "Лесопилка Палето-Форест (ваша)"; OwnBlip.Style(b); }
		else { b.Name = "Лесопилка Палето-Форест (продаётся)"; Function.Call(Hash.SET_BLIP_COLOUR, b.Handle, 5); }
		blip = b;
		blipOwned = owned;
	}

	private void Income(PlayerState st)
	{
		if (!Sawmill.Owned()) return;
		int day = BusinessBank.DayNo;
		if (!st.Data.TryGetValue(Sawmill.KeyDay, out string v) || !int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int last))
		{
			st.Data[Sawmill.KeyDay] = day.ToString(CultureInfo.InvariantCulture);
			return;
		}
		if (day <= last) return;
		int days = Math.Min(day - last, 7);
		Random r = new Random(unchecked(day * 7919 + 17));
		long gross = 0;
		for (int i = 0; i < days; i++) gross += 8500 + r.Next(0, 3500);
		st.Data[Sawmill.KeyDay] = day.ToString(CultureInfo.InvariantCulture);
		GssiLedger.Income(Sawmill.BizId, gross, "Лесопилка Палето-Форест: выручка за " + days + " дн.");
		GssiLog.Write("sawmill: income " + gross.ToString(CultureInfo.InvariantCulture) + " (day " + day + ", days " + days + ")");
		try { GssiLifeScript.Instance?.SaveNow(); } catch { }
	}

	private void Fast(Ped me, int now)
	{
		if (!circleOk) return;
		Vector3 pos = me.Position;
		float dx = pos.X - circle.X, dy = pos.Y - circle.Y;
		float d2 = dx * dx + dy * dy;
		if (d2 > 40f * 40f) return;
		bool owned = Sawmill.Owned();
		bool blocked = me.IsInVehicle() || me.IsInCombat || me.IsRagdoll || me.IsFalling || now < coolUntil || GssiHint.ModWindowOpen;
		if (!owned)
		{
			World.DrawMarker(MarkerType.Cylinder, new Vector3(circle.X, circle.Y, circle.Z - 0.05f), Vector3.Zero, Vector3.Zero, new Vector3(1.5f, 1.5f, 0.6f), System.Drawing.Color.FromArgb(110, 240, 200, 80));
			if (d2 > 2.6f * 2.6f || Math.Abs(pos.Z - circle.Z) > 3f) return;
			if (me.IsInVehicle()) { GssiHint.Frame("Продаётся: " + Sawmill.Name + " — " + Sawmill.Money(Sawmill.Price) + ". Выйдите из машины и нажмите E."); return; }
			if (blocked) return;
			GssiHint.Frame("~INPUT_CONTEXT~ Продаётся: " + Sawmill.Name + " — " + Sawmill.Money(Sawmill.Price));
			if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("sawmill-open", 800)) OpenMenu(1, now);
			return;
		}

		if (blocked || d2 > 1.9f * 1.9f || Math.Abs(pos.Z - circle.Z) > 3f) return;
		GssiHint.Frame("~INPUT_CONTEXT~ Лесопилка: отчёт");
		if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("sawmill-open", 800)) OpenMenu(2, now);
	}

	private void OpenMenu(int kind, int now)
	{
		menu = kind;
		menuAt = now;
		cancelPrev = true;
	}

	private void MenuTick(PlayerState st, Ped me, int now)
	{
		Game.DisableControlThisFrame(Control.Phone);
		Game.DisableControlThisFrame(Control.Attack);
		Game.DisableControlThisFrame(Control.Aim);
		Game.DisableControlThisFrame(Control.Context);
		Game.DisableControlThisFrame(Control.FrontendPause);
		Game.DisableControlThisFrame(Control.FrontendPauseAlternate);
		if (now - menuAt > 90000 || me.IsInVehicle()) { menu = 0; return; }
		bool cancel = Game.IsKeyPressed(Keys.RButton) || Game.IsKeyPressed(Keys.Back) || Game.IsControlJustPressed(Control.FrontendCancel);
		bool cancelFresh = cancel && !cancelPrev;
		cancelPrev = cancel;
		if (cancelFresh) { menu = 0; coolUntil = now + 600; return; }
		float dx = me.Position.X - circle.X, dy = me.Position.Y - circle.Y;
		if (dx * dx + dy * dy > 3.5f * 3.5f) { menu = 0; return; }
		if (menu == 1)
		{
			if (Sawmill.Owned()) { menu = 0; return; }
			long bank = st.Bank;
			GssiHint.Menu("ПРОДАЁТСЯ~n~" + Sawmill.Name + "~n~" + Sawmill.Desc + "~n~Цена: " + Sawmill.Money(Sawmill.Price) + "~n~Ваши деньги: " + Sawmill.Money(bank)
				+ (bank < Sawmill.Price ? " ~r~(не хватает)~s~" : "") + "~n~Enter — купить, Backspace — отмена");
			if (!Game.IsControlJustPressed(Control.FrontendAccept) || !ClickGuard.Allow("sawmill-buy", 2000)) return;
			string err = Sawmill.Buy(st);
			if (err == null)
			{
				menu = 0;
				GssiNotify.Purchase("~g~Куплено: " + Sawmill.Name + "~s~. Списано " + Sawmill.Money(Sawmill.Price));
				nextBlip = 0;
			}
			else GssiNotify.Purchase("~r~" + err);
			return;
		}
		if (menu == 2)
		{
			long safe = BusinessBank.SafeOf(Sawmill.BizId);
			GssiHint.Menu("ЛЕСОПИЛКА ПАЛЕТО-ФОРЕСТ — ВАША~n~Выручка: 8 500–12 000 за игровой день, идёт в банк бизнеса~n~В сейфе лесопилки сейчас: " + Sawmill.Money(safe) + "~n~~c~ПКМ / Backspace — закрыть");
			return;
		}
		menu = 0;
	}

	private const int GW = 17, GH = 20;
	private const float GX = -610f, GY = 5320f;

	private bool Clear(float x, float y, float z)
	{
		Vector3[] dirs = { new Vector3(1f, 0f, 0f), new Vector3(-1f, 0f, 0f), new Vector3(0f, 1f, 0f), new Vector3(0f, -1f, 0f) };
		foreach (Vector3 dv in dirs)
			if (World.Raycast(new Vector3(x, y, z + 0.9f), dv, 2.5f, IntersectFlags.Map | IntersectFlags.Objects).DidHit) return false;
		return true;
	}

	private void Scan(int now)
	{
		if (now < scanNext) return;
		int total = GW * GH;
		for (int k = 0; k < 60 && scanI < total; k++, scanI++)
		{
			float x = GX + 5f * (scanI % GW), y = GY + 5f * (scanI / GW);
			if (!GroundCell(x, y, Sawmill.Yard.Z, 28f, out Vector3 g)) continue;
			if (Ground(x + 3f, y, g.Z + 3f, out float g1) && Math.Abs(g1 - g.Z) > 0.9f) continue;
			if (Ground(x, y + 3f, g.Z + 3f, out float g2) && Math.Abs(g2 - g.Z) > 0.9f) continue;
			if (!Clear(x, y, g.Z)) continue;
			cells.Add(g);
		}
		if (scanI < total) return;

		if (cells.Count >= 12)
		{
			var zs = cells.Select(c => c.Z).OrderBy(z => z).ToList();
			float med = zs[zs.Count / 2];

			float bestZ = med; int bestN = -1;
			foreach (float z in zs) { int n = zs.Count(q => Math.Abs(q - z) <= 2f); if (n > bestN) { bestN = n; bestZ = z; } }
			yardZ = bestZ;
			cells.RemoveAll(c => Math.Abs(c.Z - yardZ) > 2.2f);
		}
		if (cells.Count < 12)
		{
			scanFails++;
			if (now - scanLoggedAt > 20000) { scanLoggedAt = now; GssiLog.Write("sawmill: ровной земли мало (клеток " + cells.Count + ", проба " + scanFails + ") — ничего не создаю, жду загрузки земли"); }
			scanI = 0; cells.Clear(); scanNext = now + (scanFails < 5 ? 6000 : 30000);
			return;
		}
		Layout();
	}

	private void Layout()
	{

		int best = -1; hub = cells[0];
		foreach (Vector3 c in cells)
		{
			int n = 0;
			foreach (Vector3 o in cells) if (o.DistanceTo2D(c) <= 16f) n++;
			if (n > best) { best = n; hub = c; }
		}

		roadNode = Vector3.Zero;
		try
		{
			OutputArgument o = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE, hub.X, hub.Y, hub.Z, o, 1, 3f, 0f)) roadNode = o.GetResult<Vector3>();
			if (roadNode != Vector3.Zero && roadNode.DistanceTo2D(hub) > 180f) roadNode = Vector3.Zero;
		}
		catch { }

		far.Clear();
		for (int k = 0; k < 8; k++)
		{
			try
			{
				double ang = k * Math.PI / 4.0;
				float px = hub.X + (float)Math.Cos(ang) * 200f, py = hub.Y + (float)Math.Sin(ang) * 200f;
				OutputArgument o = new OutputArgument();
				if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE, px, py, hub.Z, o, 1, 3f, 0f)) continue;
				Vector3 n = o.GetResult<Vector3>();
				float dd = n.DistanceTo2D(hub);
				if (dd < 110f || dd > 300f) continue;
				bool dup = false; foreach (Vector3 f in far) if (f.DistanceTo2D(n) < 40f) dup = true;
				if (!dup) far.Add(n);
			}
			catch { }
		}

		parkOk = false;
		float bestScore = float.MaxValue;
		foreach (Vector3 c in cells)
		{
			float dh = c.DistanceTo2D(hub);
			if (dh < 6f) continue;
			for (int k = 0; k < 8; k++)
			{
				double ang = k * Math.PI / 4.0;
				Vector3 dir = new Vector3((float)Math.Cos(ang), (float)Math.Sin(ang), 0f);
				bool ok = true;
				for (int s = 3; s <= 16 && ok; s += 3)
				{
					Vector3 q = c - dir * s;
					bool have = false;
					foreach (Vector3 o in cells) if (o.DistanceTo2D(q) <= 3.2f) { have = true; break; }
					if (!have) ok = false;
				}
				if (!ok) continue;
				float score = dh;
				if (roadNode != Vector3.Zero)
				{
					Vector3 toRoad = roadNode - c; toRoad.Z = 0f; toRoad.Normalize();
					score += (1f - Vector3.Dot(dir, toRoad)) * 25f;
				}
				if (score < bestScore) { bestScore = score; parkAt = c; parkHeading = (float)(Math.Atan2(-dir.X, dir.Y) * 180.0 / Math.PI); parkOk = true; }
			}
		}

		liftHaveRoute = false;
		foreach (Vector3 a in cells.OrderBy(c => c.DistanceTo2D(hub)))
		{
			if (a.DistanceTo2D(hub) > 14f) break;
			foreach (Vector3 b in cells.OrderBy(c => c.DistanceTo2D(hub)))
			{
				float dd = a.DistanceTo2D(b);
				if (dd >= 10f && dd <= 22f && b.DistanceTo2D(parkOk ? parkAt : hub) > 8f && a.DistanceTo2D(parkOk ? parkAt : hub) > 8f) { liftA = a; liftB = b; liftHaveRoute = true; break; }
			}
			if (liftHaveRoute) break;
		}
		laid = true;
		GssiLog.Write("sawmill: раскладка по земле — клеток " + cells.Count + ", высота двора " + yardZ.ToString("0.0", CultureInfo.InvariantCulture) + ", центр " + hub
			+ ", дорога " + (roadNode == Vector3.Zero ? "не найдена" : roadNode.ToString()) + ", дальних узлов " + far.Count
			+ ", стоянка лесовоза " + (parkOk ? parkAt + " курс " + parkHeading.ToString("0") : "не найдена") + ", маршрут погрузчика " + liftHaveRoute);
	}

	private void BuildQueue()
	{
		List<string> wm = WorkerModels.Where(Img).ToList();
		if (wm.Count == 0) GssiLog.Write("sawmill: НЕТ моделей рабочих (" + string.Join(",", WorkerModels) + ")");
		for (int i = 0; wm.Count > 0 && i < 6; i++) queue.Enqueue("w:" + wm[i % wm.Count]);
		if (Img("s_m_m_security_01")) { queue.Enqueue("g:s_m_m_security_01"); queue.Enqueue("g:s_m_m_security_01"); }
		else GssiLog.Write("sawmill: НЕТ модели охранника s_m_m_security_01");
		string logs = LogModels.FirstOrDefault(Img);
		List<string> found = LogModels.Where(Img).ToList();
		GssiLog.Write("sawmill: модели брёвен в игре: " + (found.Count == 0 ? "НЕТ ни одной" : string.Join(",", found)));
		for (int i = 0; found.Count > 0 && i < 5; i++) queue.Enqueue("p:" + found[i % found.Count]);
		if (Img("forklift") && liftHaveRoute) queue.Enqueue("v:forklift");
		else GssiLog.Write("sawmill: погрузчик не ставлю (модель " + Img("forklift") + ", маршрут " + liftHaveRoute + ")");
		if (parkOk && Img("trailerlogs") && (Img("phantom") || Img("packer"))) queue.Enqueue("t:trailerlogs");
		else GssiLog.Write("sawmill: лесовоз не ставлю (стоянка " + parkOk + ", trailerlogs " + Img("trailerlogs") + ", phantom " + Img("phantom") + ", packer " + Img("packer") + ")");
	}

	private Vector3 PickCell(IList<Vector3> used, float minGap, Vector3 near, float maxDist)
	{
		foreach (Vector3 c in cells.OrderBy(q => q.DistanceTo2D(near)))
		{
			if (c.DistanceTo2D(near) > maxDist) break;
			if (parkOk && c.DistanceTo2D(parkAt) < 14f) continue;
			bool ok = true;
			foreach (Vector3 u in used) if (u.DistanceTo2D(c) < minGap) { ok = false; break; }
			if (ok) return c;
		}
		return Vector3.Zero;
	}

	private readonly List<Vector3> usedPts = new List<Vector3>();

	private void SpawnOne(string item)
	{
		try
		{
			string kind = item.Substring(0, 1), model = item.Substring(2);
			Model m = new Model(model);
			if (!m.IsInCdImage || !m.Request(3000)) { GssiLog.Write("sawmill: модель не загрузилась: " + model); return; }
			if (kind == "p")
			{
				Vector3 c = PickCell(usedPts, 9f, hub, 30f);
				if (c == Vector3.Zero) { m.MarkAsNoLongerNeeded(); return; }
				usedPts.Add(c);
				Prop p = World.CreateProp(m, new Vector3(c.X, c.Y, c.Z + 0.3f), new Vector3(0f, 0f, (float)rnd.Next(0, 360)), false, true);
				m.MarkAsNoLongerNeeded();
				if (p == null || !p.Exists()) return;
				Function.Call(Hash.PLACE_OBJECT_ON_GROUND_PROPERLY, p.Handle);
				p.IsPositionFrozen = true;
				p.IsPersistent = true;
				props.Add(p);
				return;
			}
			if (kind == "v")
			{
				Vehicle v = World.CreateVehicle(m, new Vector3(liftA.X, liftA.Y, liftA.Z + 0.4f), (float)rnd.Next(0, 360));
				m.MarkAsNoLongerNeeded();
				if (v == null || !v.Exists()) return;
				v.IsPersistent = true;
				Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v, 5.0f);
				Ped d = MakePed(WorkerModels.FirstOrDefault(Img), liftA, true);
				if (d != null) { d.SetIntoVehicle(v, VehicleSeat.Driver); Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, d.Handle, true); }
				forklift = v; liftDriver = d; liftToB = true; liftNext = 0;
				GssiLog.Write("sawmill: погрузчик у " + v.Position);
				return;
			}
			if (kind == "t")
			{
				SpawnTruck(m, parkAt, parkHeading, true);
				return;
			}
			Vector3 cell = kind == "g" ? GuardCell() : PickCell(usedPts, 4f, hub, 26f);
			if (cell == Vector3.Zero) { m.MarkAsNoLongerNeeded(); return; }
			usedPts.Add(cell);
			Ped ped = World.CreatePed(m, new Vector3(cell.X, cell.Y, cell.Z + 0.4f), (float)rnd.Next(0, 360));
			m.MarkAsNoLongerNeeded();
			if (ped == null || !ped.Exists()) return;
			ped.IsPersistent = true;
			if (kind == "w")
			{
				Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, ped.Handle, true);
				Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, ped.Handle, Scenarios[workers.Count % Scenarios.Length], 0, true);
				workers.Add(ped); workerCell.Add(cell);
				if (workers.Count <= 2) GssiLog.Write("sawmill: рабочий " + Scenarios[(workers.Count - 1) % Scenarios.Length] + " у " + ped.Position);
			}
			else
			{
				ped.RelationshipGroup = Game.Player.Character.RelationshipGroup;
				ped.Weapons.Give(WeaponHash.CarbineRifle, 200, true, true);
				ped.Armor = 60;
				Function.Call(Hash.SET_PED_COMBAT_ABILITY, ped.Handle, 1);
				Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, ped.Handle, "WORLD_HUMAN_GUARD_STAND", 0, true);
				try { Blip b = ped.AddBlip(); b.Sprite = BlipSprite.Standard; b.Scale = 0.6f; b.Name = "Охрана лесопилки"; OwnBlip.People(b); } catch { }
				guards.Add(ped);
				GssiLog.Write("sawmill: охранник у " + ped.Position);
			}
		}
		catch (Exception ex) { Err("spawn", ex); }
	}

	private Vector3 GuardCell()
	{
		Vector3 near = roadNode != Vector3.Zero ? roadNode : Sawmill.Anchor;
		foreach (Vector3 c in cells.OrderBy(q => q.DistanceTo2D(near)))
		{
			if (parkOk && c.DistanceTo2D(parkAt) < 12f) continue;
			bool ok = true;
			foreach (Vector3 u in usedPts) if (u.DistanceTo2D(c) < 5f) { ok = false; break; }
			if (ok) return c;
		}
		return Vector3.Zero;
	}

	private Ped MakePed(string model, Vector3 at, bool persistent)
	{
		if (string.IsNullOrEmpty(model)) return null;
		Model m = new Model(model);
		if (!m.IsInCdImage || !m.Request(2500)) return null;
		Ped p = World.CreatePed(m, new Vector3(at.X, at.Y, at.Z + 0.6f), 0f);
		m.MarkAsNoLongerNeeded();
		if (p == null || !p.Exists()) return null;
		p.IsPersistent = persistent;
		return p;
	}

	private void SpawnTruck(Model trailerModel, Vector3 at, float heading, bool atPark)
	{
		string cabName = Img("phantom") ? "phantom" : "packer";
		Model cab = new Model(cabName);
		if (!cab.IsInCdImage || !cab.Request(3000)) return;
		Vehicle t = World.CreateVehicle(cab, new Vector3(at.X, at.Y, at.Z + 0.5f), heading);
		cab.MarkAsNoLongerNeeded();
		if (t == null || !t.Exists()) return;
		t.IsPersistent = true;
		Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, t, 5.0f);
		float rad = heading * (float)Math.PI / 180f;
		Vector3 fwd = new Vector3(-(float)Math.Sin(rad), (float)Math.Cos(rad), 0f);
		Vector3 tp = t.Position - fwd * 9f;
		if (!trailerModel.IsLoaded) trailerModel.Request(3000);
		Vehicle tr = World.CreateVehicle(trailerModel, new Vector3(tp.X, tp.Y, tp.Z + 0.3f), heading);
		trailerModel.MarkAsNoLongerNeeded();
		if (tr == null || !tr.Exists()) { t.IsPersistent = false; t.Delete(); GssiLog.Write("sawmill: прицеп не создался — лесовоз не ставлю"); return; }
		tr.IsPersistent = true;
		Function.Call(Hash.ATTACH_VEHICLE_TO_TRAILER, t.Handle, tr.Handle, 10f);
		Ped drv = MakePed(WorkerModels.FirstOrDefault(Img), at, true);
		if (drv != null) { drv.SetIntoVehicle(t, VehicleSeat.Driver); Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, drv.Handle, true); }
		truck = t; trailer = tr; truckDriver = drv;
		truckState = atPark ? 1 : 4;
		truckAt = Game.GameTime;
		if (atPark) { try { t.IsHandbrakeForcedOn = true; } catch { } }
		GssiLog.Write("sawmill: лесовоз (" + cabName + " + trailerlogs) " + (atPark ? "стоит под погрузкой" : "приезжает") + " у " + t.Position + ", водитель " + (drv != null));
	}

	private void Keep(int now)
	{
		if (now < nextKeep) return;
		nextKeep = now + 1000;

		for (int i = workers.Count - 1; i >= 0; i--)
		{
			Ped p = workers[i];
			if (p == null || !p.Exists() || p.IsDead) { workers.RemoveAt(i); workerCell.RemoveAt(i); if (refillAt == 0) refillAt = now + 90000; continue; }
			if (p.Position.DistanceTo2D(workerCell[i]) > 25f || p.Position.Z < yardZ - 8f)
			{
				Vector3 c = workerCell[i];
				p.Position = new Vector3(c.X, c.Y, c.Z + 0.4f);
				Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, p.Handle, Scenarios[i % Scenarios.Length], 0, true);
			}
		}
		guards.RemoveAll(g => g == null || !g.Exists() || g.IsDead);

		if (forklift != null)
		{
			if (!forklift.Exists() || forklift.IsDead || liftDriver == null || !liftDriver.Exists() || liftDriver.IsDead)
			{
				try { if (liftDriver != null && liftDriver.Exists()) { liftDriver.IsPersistent = false; liftDriver.Delete(); } } catch { }
				try { if (forklift.Exists() && Game.Player.Character.CurrentVehicle != forklift) { forklift.IsPersistent = false; forklift.Delete(); } } catch { }
				forklift = null; liftDriver = null;
				GssiLog.Write("sawmill: погрузчик потерян (убит/сломан)");
			}
			else if (now >= liftNext)
			{
				Vector3 to = liftToB ? liftB : liftA;
				Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD, liftDriver.Handle, forklift.Handle, to.X, to.Y, to.Z, 3f, 0, forklift.Model.Hash, 786603, 1.5f, 1f);
				liftToB = !liftToB;
				liftNext = now + 22000 + rnd.Next(0, 8000);

				if (forklift.Position.DistanceTo2D(hub) > 45f) { forklift.Position = new Vector3(liftA.X, liftA.Y, liftA.Z + 0.5f); }
			}
		}
		TruckTick(now);
		if (refillAt != 0 && now >= refillAt && workers.Count < 4)
		{
			refillAt = 0;
			List<string> wm = WorkerModels.Where(Img).ToList();
			if (wm.Count > 0) queue.Enqueue("w:" + wm[rnd.Next(wm.Count)]);
			up = false;
		}
	}

	private bool OnScreen(Vector3 p) { try { return Function.Call<bool>(Hash.IS_SPHERE_VISIBLE, p.X, p.Y, p.Z, 4f); } catch { return false; } }

	private void DeleteTruck()
	{
		try { if (truckDriver != null && truckDriver.Exists()) { truckDriver.IsPersistent = false; truckDriver.Delete(); } } catch { }
		try { if (trailer != null && trailer.Exists() && !(trailer.PassengerCount > 0)) { trailer.IsPersistent = false; trailer.Delete(); } } catch { }
		try { if (truck != null && truck.Exists() && Game.Player.Character.CurrentVehicle != truck) { truck.IsPersistent = false; truck.Delete(); } } catch { }
		truck = null; trailer = null; truckDriver = null;
	}

	private void TruckTick(int now)
	{
		if (!parkOk || truckState == 0) return;
		Vector3 me = Game.Player.Character.Position;
		bool alive = truck != null && truck.Exists() && !truck.IsDead && truckDriver != null && truckDriver.Exists() && !truckDriver.IsDead;
		if ((truckState == 1 || truckState == 2 || truckState == 4) && !alive)
		{

			GssiLog.Write("sawmill: лесовоз потерян (сломан/убит водитель) — новый через 2 мин");
			DeleteTruck();
			truckState = 3; truckAt = now + 60000; return;
		}
		if (truckState == 1)
		{
			if (now - truckAt < 70000 + (truckAt % 30000)) return;
			if (far.Count == 0) { truckAt = now; return; }
			if (truck.Position.DistanceTo2D(me) < 6f || (truck.PassengerCount > 1)) { truckAt = now - 60000; return; }
			farIdx = rnd.Next(far.Count);
			Vector3 to = far[farIdx];
			try { truck.IsHandbrakeForcedOn = false; } catch { }
			Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD, truckDriver.Handle, truck.Handle, to.X, to.Y, to.Z, 11f, 0, truck.Model.Hash, 786603, 8f, 1f);
			truckState = 2; truckAt = now;
			GssiLog.Write("sawmill: лесовоз с брёвнами выехал со двора к " + to);
			return;
		}
		if (truckState == 2)
		{
			float dd = truck.Position.DistanceTo2D(hub);
			bool gone = dd > 120f || now - truckAt > 110000;
			if (!gone) return;

			if ((!OnScreen(truck.Position) && truck.Position.DistanceTo2D(me) > 70f) || now - truckAt > 170000)
			{
				GssiLog.Write("sawmill: лесовоз уехал (убран на расстоянии " + (int)dd + " м), новый через ~50 с");
				DeleteTruck();
				truckState = 3; truckAt = now;
			}
			return;
		}
		if (truckState == 3)
		{
			if (now < truckAt + 50000) return;
			if (far.Count == 0) { truckState = 0; return; }
			Vector3 n = far[farIdx % far.Count];
			if (OnScreen(n) || n.DistanceTo2D(me) < 90f) return;
			string trl = "trailerlogs";
			Model tm = new Model(trl);
			if (!tm.IsInCdImage || !tm.Request(3000)) return;
			float hd = (float)(Math.Atan2(-(hub.X - n.X), hub.Y - n.Y) * 180.0 / Math.PI);
			SpawnTruck(tm, n, hd, false);
			if (truck != null && truck.Exists() && truckDriver != null && truckDriver.Exists())
			{
				Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD, truckDriver.Handle, truck.Handle, parkAt.X, parkAt.Y, parkAt.Z, 9f, 0, truck.Model.Hash, 786603, 5f, 1f);
				truckAt = now;
			}
			else { DeleteTruck(); truckState = 3; truckAt = now; }
			return;
		}
		if (truckState == 4)
		{
			float dp = truck.Position.DistanceTo2D(parkAt);
			if (dp > 14f && now - truckAt < 150000) return;
			if (dp > 14f)
			{

				if (OnScreen(truck.Position) || truck.Position.DistanceTo2D(me) < 70f) return;
				truck.Position = new Vector3(parkAt.X, parkAt.Y, parkAt.Z + 0.5f);
				truck.Heading = parkHeading;
				GssiLog.Write("sawmill: лесовоз не доехал сам — поставлен на стоянку");
			}
			Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, truckDriver.Handle, truck.Handle, 1, 3000);
			try { truck.IsHandbrakeForcedOn = true; } catch { }
			truckState = 1; truckAt = now;
			GssiLog.Write("sawmill: лесовоз приехал под погрузку");
		}
	}

	private void Despawn(string why)
	{
		bool was = up || queued || laid || workers.Count + guards.Count + props.Count > 0 || truck != null || forklift != null;
		foreach (List<Ped> l in new[] { workers, guards })
		{
			foreach (Ped p in l) { try { if (p != null && p.Exists()) { Blip b = p.AttachedBlip; if (b != null && b.Exists()) b.Delete(); p.IsPersistent = false; p.Delete(); } } catch { } }
			l.Clear();
		}
		workerCell.Clear();
		foreach (Prop p in props) { try { if (p != null && p.Exists()) { p.IsPersistent = false; p.Delete(); } } catch { } }
		props.Clear();
		try { if (liftDriver != null && liftDriver.Exists()) { liftDriver.IsPersistent = false; liftDriver.Delete(); } } catch { }
		try { if (forklift != null && forklift.Exists() && Game.Player.Character.CurrentVehicle != forklift) { forklift.IsPersistent = false; forklift.Delete(); } } catch { }
		forklift = null; liftDriver = null;
		DeleteTruck();
		truckState = 0;
		usedPts.Clear();
		queue.Clear();
		cells.Clear();
		far.Clear();
		queued = false; laid = false; up = false;
		scanI = 0; scanFails = 0; scanNext = 0; refillAt = 0;
		if (was) GssiLog.Write("sawmill: убрано (" + why + ")");
	}
}
