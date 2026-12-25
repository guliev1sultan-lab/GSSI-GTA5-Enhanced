using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class WeedFields
{
	internal const int First = 5;
	internal const int Count = 6;
	internal const int RivalFrom = 8;
	internal const string Category = "mc_weed";

	internal static readonly Vector3[] Anchors =
	{
		new Vector3(2207.87f, 5630.87f, 56.05f),
		new Vector3(2441.0f, 4968.0f, 46.0f),
		new Vector3(2085.0f, 4758.0f, 41.0f),
		new Vector3(2376.0f, 3103.0f, 48.0f),
		new Vector3(-566.0f, 5388.0f, 70.0f),
		new Vector3(-1105.0f, 4655.0f, 245.0f)
	};

	internal static readonly Vector3[] Vans =
	{
		new Vector3(2217.9f, 5622.0f, 56.05f),
		new Vector3(2451.0f, 4959.0f, 46.0f),
		new Vector3(2095.0f, 4749.0f, 41.0f),
		new Vector3(2386.0f, 3094.0f, 48.0f),
		new Vector3(-556.0f, 5379.0f, 70.0f),
		new Vector3(-1095.0f, 4646.0f, 245.0f)
	};

	private const int Cols = 10, Rows = 6;
	private const float StepAlong = 1.7f, StepAcross = 2.2f;
	private const float SpawnDist = 280f, DespawnDist = 400f;
	private const int RestoreMs = 3 * 2880000;

	private static readonly string[] SmallNames = { "bkr_prop_weed_01_small_01a", "bkr_prop_weed_01_small_01b", "bkr_prop_weed_01_small_01c" };
	private static readonly string[] MedNames = { "bkr_prop_weed_med_01a", "bkr_prop_weed_med_01b" };
	private static readonly string[] LargeNames = { "prop_weed_01", "prop_weed_02", "bkr_prop_weed_lrg_01a", "bkr_prop_weed_lrg_01b" };
	private static readonly string[] BagNames = { "bkr_prop_weed_bigbag_open_01a", "bkr_prop_weed_bigbag_01a", "bkr_prop_weed_smallbag_01a", "bkr_prop_weed_bag_01a" };
	private static readonly string[] RackNames = { "bkr_prop_weed_drying_01a", "bkr_prop_weed_drying_02a" };
	private static readonly string[] PalletNames = { "prop_pallet_02a", "prop_pallet_01a" };
	private static readonly string[] WorkerNames = { "a_m_m_farmer_01", "a_m_m_hillbilly_01", "a_m_m_mexlabor_01", "a_m_m_hillbilly_02" };
	private static readonly string[] OwnGuardNames = { "g_m_y_mexgoon_01", "g_m_y_mexgoon_02", "s_m_m_highsec_01" };
	private static readonly string[] RivalGuardNames = { "g_m_y_mexgoon_03", "g_m_y_salvagoon_01", "g_m_y_mexgoon_02" };
	private static readonly string[] CarNames = { "bison", "burrito3", "sadler", "speedo" };
	private static readonly string[] Scenarios = { "WORLD_HUMAN_GARDENER_PLANT", "WORLD_HUMAN_GARDENER_PLANT", "WORLD_HUMAN_HAMMERING", "WORLD_HUMAN_GARDENER_LEAF_BLOWER", "WORLD_HUMAN_CLIPBOARD", "WORLD_HUMAN_GARDENER_PLANT" };

	private const int ModeNone = 0, ModeForSale = 1, ModeOwn = 2, ModeRival = 3, ModeCaptured = 4, ModeBurnt = 5;

	private sealed class Worker
	{
		public Ped P;
		public int Kind;
		public int Next;
	}

	private sealed class Field
	{
		public int Loc, Idx;
		public Vector3 Anchor;
		public bool Active, Snapped, Invalid, EntranceFixed;
		public int SnapTries, NextSnap, ActiveAt;
		public Vector3 Center, Storage;
		public float Heading;
		public Vector3[] Slots = new Vector3[Cols * Rows];
		public Prop[] Bush = new Prop[Cols * Rows];
		public int[] Stage = new int[Cols * Rows];
		public int[] Want = new int[Cols * Rows];
		public int Mode = -1;
		public readonly List<Worker> Workers = new List<Worker>();
		public readonly List<Ped> Guards = new List<Ped>();
		public readonly List<Prop> Bags = new List<Prop>();
		public readonly List<Prop> Decor = new List<Prop>();
		public Vehicle Car;
		public bool DecorBuilt, CarBuilt, Provoked;
		public bool Burning, RaidSeen, ModelsAsked;
		public int BurnAt, NextBurn, RaidStock, NextDiag;
		public readonly List<int> Fires = new List<int>();
	}

	private static Field[] fields;
	private static int nextTick, lastTick, lastErr;
	private static bool disabledLogged;
	private static readonly Random rnd = new Random();
	private static readonly Dictionary<string, List<Model>> modelCache = new Dictionary<string, List<Model>>();
	private static RelationshipGroup rivalGroup;
	private static bool rivalGroupMade;

	internal static bool IsField(string category, int loc) => category == Category && loc >= First && loc < First + Count;

	private static bool Kept(int loc) => loc == First;

	private static bool IsRival(int loc) => loc >= RivalFrom;

	private static string BurnKey(int loc) => "weedf." + loc.ToString(CultureInfo.InvariantCulture) + ".burn";

	private static string BizId(int loc) => Category + "_" + loc.ToString(CultureInfo.InvariantCulture);

	private static bool Owned(PlayerState s, int loc) => s != null && s.Businesses.TryGetValue(BizId(loc), out BusinessState b) && b.Owned;

	private static bool Burnt(PlayerState s, int loc) => s != null && s.Data.ContainsKey(BurnKey(loc));

	private static bool DistrictMine(int loc)
	{
		try
		{
			if (!GangLink.Active()) return false;
			string mine = GangLink.MyGang();
			if (string.IsNullOrEmpty(mine) || loc - First < 0 || loc - First >= Anchors.Length) return false;
			return (GangLink.OwnerAt(Anchors[loc - First]) ?? "") == mine;
		}
		catch { return false; }
	}

	internal static bool Listed(string category, int loc)
	{
		if (!IsField(category, loc)) return false;
		if (!Kept(loc)) return Owned(MapMarket.State, loc);
		if (!IsRival(loc)) return true;
		PlayerState s = MapMarket.State;
		return Owned(s, loc) || Burnt(s, loc) || DistrictMine(loc);
	}

	internal static bool TerritoryFree(string category, int loc)
	{
		return IsField(category, loc) && IsRival(loc) && Burnt(MapMarket.State, loc);
	}

	internal static void Tick()
	{
		int now = Game.GameTime;
		if (now < nextTick) return;
		nextTick = now + 600;
		try
		{
			PlayerState s = MapMarket.State;
			if (s == null) return;
			McFactoryCatalog.Factory fac = McFactoryCatalog.Factories[McExtras.TypeOf(Category)];
			if (fac.Sites.Length < First + Count)
			{
				if (!disabledLogged) { disabledLogged = true; GssiLog.Write("weed fields: в каталоге МК нет адресов 5..10 (Sites=" + fac.Sites.Length + ") — плантации выключены"); }
				return;
			}
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists()) return;
			if (fields == null) Build(fac);
			int dt = lastTick == 0 ? 0 : Math.Min(Math.Max(now - lastTick, 0), 5000);
			lastTick = now;
			DecayBurnt(s, dt);
			UpdateBlips(fac, s, now);
			foreach (Field f in fields) TickField(f, fac, s, me, now);
		}
		catch (Exception ex)
		{
			if (now - lastErr > 20000 || lastErr == 0) { lastErr = now; GssiLog.Write("weed fields tick: " + ex.GetType().Name + ": " + ex.Message); }
			nextTick = now + 3000;
		}
	}

	private static void Build(McFactoryCatalog.Factory fac)
	{
		fields = new Field[Count];
		for (int i = 0; i < Count; i++) fields[i] = new Field { Idx = i, Loc = First + i, Anchor = Anchors[i] };
		GssiLog.Write("weed fields: адресов плантаций " + Count + " (номера " + First + ".." + (First + Count - 1) + ", банд с " + RivalFrom + ")");
	}

	private static void DecayBurnt(PlayerState s, int dt)
	{
		if (dt <= 0) return;
		for (int loc = RivalFrom; loc < First + Count; loc++)
		{
			string key = BurnKey(loc);
			if (!s.Data.TryGetValue(key, out string v)) continue;
			if (Owned(s, loc)) { s.Data.Remove(key); continue; }
			if (!int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int left)) left = RestoreMs;
			left -= dt;
			if (left <= 0)
			{
				s.Data.Remove(key);
				GssiLog.Write("weed fields: банда восстановила плантацию #" + loc);
			}
			else s.Data[key] = left.ToString(CultureInfo.InvariantCulture);
		}
	}

	private static int ModeOf(Field f, PlayerState s, out BusinessState b)
	{
		b = null;
		if (s.Businesses.TryGetValue(BizId(f.Loc), out BusinessState x) && x.Owned) { b = x; return ModeOwn; }
		if (!Kept(f.Loc)) return ModeNone;
		if (!IsRival(f.Loc)) return ModeForSale;
		if (Burnt(s, f.Loc)) return ModeBurnt;
		return DistrictMine(f.Loc) ? ModeCaptured : ModeRival;
	}

	private static float Dist2(Vector3 a, Vector3 b)
	{
		float dx = a.X - b.X, dy = a.Y - b.Y;
		return (float)Math.Sqrt(dx * dx + dy * dy);
	}

	private static void TickField(Field f, McFactoryCatalog.Factory fac, PlayerState s, Ped me, int now)
	{
		float d = Dist2(me.Position, f.Anchor);
		if (d > DespawnDist) { if (f.Active) Despawn(f); return; }
		if (!f.Active)
		{
			if (d > SpawnDist) return;
			if (now < f.NextSnap) return;
			if (!Activate(f, fac, me, now)) return;
		}
		Sync(f, s, me, now);
	}

	private static List<Model> Models(string[] names)
	{
		string key = names[0];
		if (modelCache.TryGetValue(key, out List<Model> l)) return l;
		l = new List<Model>();
		foreach (string n in names)
		{
			Model m = new Model(n);
			if (m.IsInCdImage) l.Add(m);
		}
		modelCache[key] = l;
		if (l.Count == 0) GssiLog.Write("weed fields: нет моделей из набора «" + key + "…»");
		return l;
	}

	private static void AskModels(string[] names)
	{
		foreach (Model m in Models(names)) { if (!m.IsLoaded) m.Request(); }
	}

	private static bool Pick(string[] names, int seed, out Model model)
	{
		model = default(Model);
		List<Model> l = Models(names);
		if (l.Count == 0) return false;
		Model m = l[Math.Abs(seed) % l.Count];
		if (!m.IsLoaded) { m.Request(); return false; }
		model = m;
		return true;
	}

	private static bool Ground(float x, float y, float probeZ, out float z)
	{
		z = 0f;
		OutputArgument gz = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x, y, probeZ, gz, false, false)) return false;
		z = gz.GetResult<float>();
		return true;
	}

	private static bool Water(float x, float y, float z)
	{
		OutputArgument wh = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_WATER_HEIGHT, x, y, z + 1f, wh)) return false;
		return wh.GetResult<float>() > z - 0.4f;
	}

	private static int Score(float cx, float cy, float headingDeg, float probeZ, out float avgZ)
	{
		avgZ = 0f;
		double h = headingDeg * Math.PI / 180.0;
		float ax = (float)Math.Cos(h), ay = (float)Math.Sin(h);
		float bx = -ay, by = ax;
		float hl = Cols * StepAlong * 0.5f + 1f, hw = Rows * StepAcross * 0.5f + 1f;
		float[,] pts = { { 0, 0 }, { hl, hw }, { hl, -hw }, { -hl, hw }, { -hl, -hw }, { hl, 0 }, { -hl, 0 }, { 0, hw }, { 0, -hw } };
		float min = 9999f, max = -9999f, sum = 0f;
		int bad = 0, unknown = 0;
		for (int i = 0; i < 9; i++)
		{
			float x = cx + ax * pts[i, 0] + bx * pts[i, 1], y = cy + ay * pts[i, 0] + by * pts[i, 1];
			if (!Ground(x, y, probeZ, out float z)) { unknown++; continue; }
			if (z < min) min = z;
			if (z > max) max = z;
			sum += z;
			if (Water(x, y, z)) bad += 3;
			if (Function.Call<bool>(Hash.IS_POINT_ON_ROAD, x, y, z + 0.5f, 0)) bad += 3;
		}
		if (unknown >= 3) return -1;
		bad += unknown * 2;
		if (max - min > 1.6f) bad += 2 + (int)((max - min) * 2f);
		avgZ = sum / (9 - unknown);
		return bad;
	}

	private static bool Activate(Field f, McFactoryCatalog.Factory fac, Ped me, int now)
	{
		if (f.Invalid) { f.NextSnap = now + 30000; return false; }
		if (!f.ModelsAsked)
		{
			f.ModelsAsked = true;
			AskModels(SmallNames); AskModels(MedNames); AskModels(LargeNames);
		}
		if (!f.Snapped)
		{
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, f.Anchor.X, f.Anchor.Y, f.Anchor.Z);
			float probe = me.Position.Z + 35f;
			float ground;
			if (!Ground(f.Anchor.X, f.Anchor.Y, probe, out ground))
			{
				f.NextSnap = now + 1500;
				if (++f.SnapTries > 40) { f.Invalid = true; GssiLog.Write("weed fields: #" + f.Loc + " земля у сарая не загрузилась — поле отключено (проверить координаты " + f.Anchor + ")"); }
				return false;
			}
			if (ground < 0.9f)
			{
				f.Invalid = true;
				GssiLog.Write("weed fields: #" + f.Loc + " сарай похож на воду (земля z=" + ground.ToString("0.0", CultureInfo.InvariantCulture) + ") — перенесите вход: F3 → Бизнесы → «Входы: правка»");
				return false;
			}
			FixEntrance(f, fac, ground + 1.0f);
			float bestAvg = ground; int best = int.MaxValue; float bx = 0, by = 0, bh = 0;
			bool anyKnown = false;
			float[] dists = { 28f, 42f, 56f, 70f, 80f };
			for (int di = 0; di < dists.Length && best != 0; di++)
			{
				for (int ai = 0; ai < 12 && best != 0; ai++)
				{
					float a = ai * 30f;
					float cx = f.Anchor.X + (float)Math.Cos(a * Math.PI / 180.0) * dists[di];
					float cy = f.Anchor.Y + (float)Math.Sin(a * Math.PI / 180.0) * dists[di];
					int sc = Score(cx, cy, a + 90f, probe, out float avg);
					if (sc < 0) continue;
					anyKnown = true;
					if (sc < best) { best = sc; bx = cx; by = cy; bh = a + 90f; bestAvg = avg; }
				}
			}
			if (!anyKnown)
			{
				f.NextSnap = now + 2000;
				if (++f.SnapTries > 12) { f.Invalid = true; GssiLog.Write("weed fields: #" + f.Loc + " нет земли вокруг сарая — поле отключено"); }
				return false;
			}
			if (best > 30)
			{
				f.Invalid = true;
				GssiLog.Write("weed fields: #" + f.Loc + " не нашлось ровного сухого места рядом с сараем (лучшая оценка " + best + ") — поле отключено, сдвиньте вход (F3 → Входы)");
				return false;
			}
			f.Center = new Vector3(bx, by, bestAvg);
			f.Heading = bh;
			double hh = bh * Math.PI / 180.0;
			float ux = (float)Math.Cos(hh), uy = (float)Math.Sin(hh), vx = -uy, vy = ux;
			for (int r = 0; r < Rows; r++)
			{
				for (int c = 0; c < Cols; c++)
				{
					float ox = (c - (Cols - 1) * 0.5f) * StepAlong, oy = (r - (Rows - 1) * 0.5f) * StepAcross;
					float x = bx + ux * ox + vx * oy, y = by + uy * ox + vy * oy;
					float z = bestAvg;
					Ground(x, y, probe, out z);
					if (Math.Abs(z - bestAvg) > 2.5f) z = bestAvg;
					f.Slots[r * Cols + c] = new Vector3(x, y, z);
				}
			}

			float dx = f.Center.X - f.Anchor.X, dy = f.Center.Y - f.Anchor.Y;
			float len = (float)Math.Sqrt(dx * dx + dy * dy); if (len < 0.1f) len = 1f;
			dx /= len; dy /= len;
			float sx = f.Anchor.X + dx * 6f - dy * 3.5f, sy = f.Anchor.Y + dy * 6f + dx * 3.5f, sz = bestAvg;
			Ground(sx, sy, probe, out sz);
			f.Storage = new Vector3(sx, sy, sz);
			f.Snapped = true;
			GssiLog.Write("weed fields: #" + f.Loc + " поле встало: центр " + f.Center.X.ToString("0", CultureInfo.InvariantCulture) + "," + f.Center.Y.ToString("0", CultureInfo.InvariantCulture) + "," + f.Center.Z.ToString("0.0", CultureInfo.InvariantCulture) + " курс " + bh.ToString("0", CultureInfo.InvariantCulture) + " оценка " + best);
		}
		f.Active = true;
		f.ActiveAt = now;
		f.Mode = -1;
		return true;
	}

	private static void FixEntrance(Field f, McFactoryCatalog.Factory fac, float z)
	{
		if (f.EntranceFixed) return;
		f.EntranceFixed = true;
		try
		{
			McFactoryCatalog.Site site = fac.Sites[f.Loc];
			EntranceBook.Entry own = EntranceBook.Find(Category, f.Loc);
			if (own != null && own.Edited) { GssiLog.Write("weed fields: #" + f.Loc + " вход переставлен владельцем — высоту входа не трогаю"); return; }
			FieldInfo fe = typeof(McFactoryCatalog.Site).GetField("Entrance", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			FieldInfo fd = typeof(McFactoryCatalog.Site).GetField("DeliverySpawn", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			Vector3 e = site.Entrance;
			if (fe != null && Math.Abs(e.Z - z) >= 0.25f)
			{
				fe.SetValue(site, new Vector3(e.X, e.Y, z));
				EntranceBook.Entry en = EntranceBook.Find(Category, f.Loc);
				if (en != null && !en.Edited) { en.Pos = new Vector3(e.X, e.Y, z); en.Default = en.Pos; en.GroundZ = float.NaN; }
				GssiLog.Write("weed fields: #" + f.Loc + " высота входа " + e.Z.ToString("0.0", CultureInfo.InvariantCulture) + " -> " + z.ToString("0.0", CultureInfo.InvariantCulture));
			}
			if (fd != null)
			{
				Vector3 v = site.DeliverySpawn;
				float vz;
				if (Ground(v.X, v.Y, z + 25f, out vz) && Math.Abs(vz - z) < 8f && vz > 0.5f) fd.SetValue(site, new Vector3(v.X, v.Y, vz + 0.6f));
				else fd.SetValue(site, new Vector3(v.X, v.Y, z + 0.6f));
			}
		}
		catch (Exception ex) { GssiLog.Write("weed fields: fix entrance #" + f.Loc + ": " + ex.Message); }
	}

	private static void Sync(Field f, PlayerState s, Ped me, int now)
	{
		int mode = ModeOf(f, s, out BusinessState b);
		if (mode != f.Mode && !f.Burning)
		{
			ClearPeople(f);
			ClearDecor(f);
			f.Provoked = false;
			f.Mode = mode;
			GssiLog.Write("weed fields: #" + f.Loc + " режим " + ModeName(mode));
		}
		if (f.Burning) { BurnStep(f, now); return; }

		if (mode == ModeRival) CheckPlayerFire(f, s, me, now);
		if (mode == ModeOwn) CheckRaid(f, b, now);
		if (f.Burning) return;

		FillWanted(f, mode, b);
		ApplyBushes(f, 10);
		if (mode != ModeNone && mode != ModeBurnt) SyncDecor(f, mode, b);
		SyncPeople(f, mode, b, me, now);
	}

	private static string ModeName(int m)
	{
		switch (m) { case ModeForSale: return "продаётся"; case ModeOwn: return "ваша"; case ModeRival: return "банды"; case ModeCaptured: return "перешла к вам (район ваш)"; case ModeBurnt: return "сожжена"; }
		return "пусто";
	}

	private static void FillWanted(Field f, int mode, BusinessState b)
	{
		int n = f.Want.Length;
		Array.Clear(f.Want, 0, n);
		switch (mode)
		{
			case ModeForSale:

				break;
			case ModeRival:
			case ModeCaptured:
				for (int i = 0; i < n; i++) f.Want[i] = (i % 11 == 10) ? 0 : 3;
				break;
			case ModeOwn:
				if (b == null) break;
				int type = McExtras.TypeOf(Category);
				McProduction.Rules rules = McProduction.Table[type];
				int cap = Math.Max(1, rules.Capacity);
				int grown = (int)Math.Min((long)n, (long)Math.Max(0, b.Stock) * n / cap);
				for (int i = 0; i < grown; i++) f.Want[i] = 3;
				int next = grown;
				if (b.Stock < cap && b.Supplies >= rules.Cost(b) && next < n)
				{
					double p = 0;
					try { p = McProduction.Progress(MapMarket.State, b) / (double)Math.Max(1, rules.Interval(b)); } catch { }
					f.Want[next++] = p > 0.5 ? 2 : 1;
				}
				int sap = (int)((long)Math.Max(0, Math.Min(b.Supplies, 100)) * n / 100);
				for (int k = 0; k < sap && next < n; k++) f.Want[next++] = 1;
				for (int k = next; k < Math.Min(n, 12); k++) f.Want[k] = 1;
				break;
		}
	}

	private static void ApplyBushes(Field f, int budget)
	{
		for (int i = 0; i < f.Want.Length && budget > 0; i++)
		{
			int w = f.Want[i];
			bool alive = f.Bush[i] != null && f.Bush[i].Exists();
			if (alive && f.Stage[i] == w) continue;
			if (!alive && w == 0 && f.Stage[i] == 0) continue;
			if (alive) { try { f.Bush[i].Delete(); } catch { } f.Bush[i] = null; f.Stage[i] = 0; }
			if (w == 0) { budget--; continue; }
			string[] names = w == 1 ? SmallNames : (w == 2 ? MedNames : LargeNames);
			if (!Pick(names, i * 7 + f.Loc, out Model m)) continue;
			Prop p = World.CreateProp(m, f.Slots[i], new Vector3(0f, 0f, (i * 53 + f.Loc * 17) % 360), false, false);
			budget--;
			if (p == null) continue;
			Function.Call(Hash.SET_ENTITY_COLLISION, p.Handle, false, false);
			p.IsPositionFrozen = true;
			f.Bush[i] = p;
			f.Stage[i] = w;
		}
	}

	private static void SyncDecor(Field f, int mode, BusinessState b)
	{
		int bags = mode == ModeOwn ? (b == null ? 0 : Math.Min(8, b.Stock / 10)) : (mode == ModeRival || mode == ModeCaptured ? 6 : 0);
		if (!f.DecorBuilt)
		{

			if (Pick(PalletNames, 0, out Model pm))
			{
				Prop pal = World.CreateProp(pm, f.Storage, new Vector3(0f, 0f, f.Heading), false, false);
				if (pal != null) { pal.IsPositionFrozen = true; f.Decor.Add(pal); }
			}
			else return;
			for (int k = 0; k < 2; k++)
			{
				if (!Pick(RackNames, k, out Model rm)) break;
				double h = f.Heading * Math.PI / 180.0;
				Vector3 at = new Vector3(f.Storage.X + (float)Math.Cos(h + 1.57) * (3.2f + k * 2.2f), f.Storage.Y + (float)Math.Sin(h + 1.57) * (3.2f + k * 2.2f), f.Storage.Z);
				float gz; if (Ground(at.X, at.Y, f.Storage.Z + 6f, out gz) && Math.Abs(gz - f.Storage.Z) < 3f) at.Z = gz;
				Prop rack = World.CreateProp(rm, at, new Vector3(0f, 0f, f.Heading), false, false);
				if (rack != null) { rack.IsPositionFrozen = true; f.Decor.Add(rack); }
			}
			f.DecorBuilt = true;
		}
		if (f.DecorBuilt)
		{

			while (f.Bags.Count > bags) { Prop p = f.Bags[f.Bags.Count - 1]; f.Bags.RemoveAt(f.Bags.Count - 1); try { p.Delete(); } catch { } }
			while (f.Bags.Count < bags)
			{
				if (!Pick(BagNames, f.Bags.Count, out Model bm)) break;
				int k = f.Bags.Count;
				float ox = (k % 2 == 0 ? -0.28f : 0.28f), oy = ((k / 2) % 2 == 0 ? -0.22f : 0.22f), oz = 0.18f + (k / 4) * 0.34f;
				double h = f.Heading * Math.PI / 180.0;
				Vector3 at = new Vector3(f.Storage.X + (float)(Math.Cos(h) * ox - Math.Sin(h) * oy), f.Storage.Y + (float)(Math.Sin(h) * ox + Math.Cos(h) * oy), f.Storage.Z + oz);
				Prop bag = World.CreateProp(bm, at, new Vector3(0f, 0f, f.Heading + k * 41), false, false);
				if (bag == null) break;
				bag.IsPositionFrozen = true;
				f.Bags.Add(bag);
			}
		}

		if (!f.CarBuilt && Dist2(Game.Player.Character.Position, f.Center) < 130f)
		{
			if (Pick(CarNames, f.Loc, out Model cm))
			{
				double h = f.Heading * Math.PI / 180.0;
				float cx = f.Anchor.X - (float)Math.Cos(h + 1.57) * 7f, cy = f.Anchor.Y - (float)Math.Sin(h + 1.57) * 7f;
				float cz; if (!Ground(cx, cy, f.Anchor.Z + 6f, out cz) || Math.Abs(cz - f.Anchor.Z) > 4f) cz = f.Anchor.Z;
				Vehicle v = World.CreateVehicle(cm, new Vector3(cx, cy, cz + 0.4f), f.Heading + 90f);
				if (v != null)
				{
					v.IsPersistent = true;
					Function.Call(Hash.SET_VEHICLE_DOORS_LOCKED, v.Handle, 2);
					Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v.Handle, 5.0f);
					f.Car = v;
				}
			}
			f.CarBuilt = true;
		}
	}

	private static void ClearDecor(Field f)
	{
		foreach (Prop p in f.Bags) { try { p.Delete(); } catch { } }
		f.Bags.Clear();
		foreach (Prop p in f.Decor) { try { p.Delete(); } catch { } }
		f.Decor.Clear();
		if (f.Car != null) { try { f.Car.Delete(); } catch { } f.Car = null; }
		f.DecorBuilt = false;
		f.CarBuilt = false;
	}

	private static void ClearPeople(Field f)
	{
		foreach (Worker w in f.Workers) { try { if (w.P != null) w.P.Delete(); } catch { } }
		f.Workers.Clear();
		foreach (Ped g in f.Guards) { try { g.Delete(); } catch { } }
		f.Guards.Clear();
	}

	private static void EnsureRival()
	{
		if (rivalGroupMade) return;
		rivalGroupMade = true;
		try
		{
			rivalGroup = World.AddRelationshipGroup("GSSI_WEEDRIVAL");
			RelationshipGroup pg = Game.Player.Character.RelationshipGroup;
			Function.Call(Hash.SET_RELATIONSHIP_BETWEEN_GROUPS, 3, rivalGroup.Hash, pg.Hash);
			Function.Call(Hash.SET_RELATIONSHIP_BETWEEN_GROUPS, 3, pg.Hash, rivalGroup.Hash);
		}
		catch (Exception ex) { GssiLog.Write("weed fields: relationship group: " + ex.Message); }
	}

	private static void Diag(Field f, int mode, BusinessState b, int now)
	{
		if (now < f.NextDiag) return;
		f.NextDiag = now + 10000;
		string why = "";
		if (b == null && mode == ModeOwn) why += " нет бизнеса;";
		if (!f.Snapped) why += " не snapped;";
		if (f.Invalid) why += " invalid;";
		if (f.Burning) why += " горит;";
		if (f.Workers.Count == 0 && !Models(WorkerNames).Exists(m => m.IsLoaded)) why += " модели рабочих не загружены;";
		int bushes = 0; foreach (Prop p in f.Bush) if (p != null && p.Exists()) bushes++;
		GssiLog.Write("weed fields: #" + f.Loc + " " + ModeName(mode) + " — active=" + f.Active + ", snapped=" + f.Snapped + ", invalid=" + f.Invalid + ", рабочих " + f.Workers.Count + ", охраны " + f.Guards.Count + ", кустов " + bushes + (b != null ? ", склад " + b.Stock + ", сырьё " + b.Supplies + ", staff " + b.Staff : "") + ", причина:" + (why == "" ? " нет" : why));
	}

	private static void SyncPeople(Field f, int mode, BusinessState b, Ped me, int now)
	{
		bool own = mode == ModeOwn;
		bool rival = mode == ModeRival;
		bool sale = false;
		if (!own && !rival && !sale) { if (f.Workers.Count > 0 || f.Guards.Count > 0) ClearPeople(f); return; }
		if (own && b == null) return;
		if (now - f.ActiveAt < 800) return;
		Diag(f, mode, b, now);
		if (Dist2(me.Position, f.Center) > 130f) return;
		Function.Call(Hash.REQUEST_COLLISION_AT_COORD, f.Center.X, f.Center.Y, f.Center.Z);
		int wantWorkers = sale ? 3 : rival ? 3 : Math.Min(6, 3 + (b.Staff > 0 ? 2 : 0) + (b.EquipmentLevel > 0 ? 1 : 0));
		int wantGuards = sale ? 0 : rival ? 2 : Math.Min(3, 1 + (b.SecurityLevel > 0 ? 1 : 0) + (b.EquipmentLevel > 0 ? 1 : 0));
		if (rival) EnsureRival();
		AskModels(WorkerNames);
		AskModels(own ? OwnGuardNames : RivalGuardNames);
		int made = 0;
		while (f.Workers.Count < wantWorkers && made < 2)
		{
			if (!Pick(WorkerNames, f.Workers.Count + f.Loc, out Model m)) break;
			int slot = rnd.Next(f.Slots.Length);
			Ped ped = World.CreatePed(m, f.Slots[slot] + new Vector3(0.9f, 0f, 0.15f), (float)rnd.NextDouble() * 360f);
			made++;
			if (ped == null) { GssiLog.Write("weed fields: #" + f.Loc + " рабочий не создан (CreatePed вернул null)"); break; }
			ped.IsPersistent = true;
			ped.BlockPermanentEvents = true;
			if (rival) ped.RelationshipGroup = rivalGroup;
			Worker w = new Worker { P = ped, Kind = f.Workers.Count % Scenarios.Length, Next = 0 };
			f.Workers.Add(w);
		}
		while (f.Guards.Count < wantGuards && made < 3)
		{
			if (!Pick(own ? OwnGuardNames : RivalGuardNames, f.Guards.Count + f.Loc, out Model m)) break;
			double h = f.Heading * Math.PI / 180.0;
			float side = f.Guards.Count % 2 == 0 ? 1f : -1f;
			float gx = f.Anchor.X + (float)Math.Cos(h + 1.57) * 3.5f * side + (float)Math.Cos(h) * 2f * (f.Guards.Count / 2);
			float gy = f.Anchor.Y + (float)Math.Sin(h + 1.57) * 3.5f * side + (float)Math.Sin(h) * 2f * (f.Guards.Count / 2);
			float gz; if (!Ground(gx, gy, f.Anchor.Z + 6f, out gz) || Math.Abs(gz - f.Anchor.Z) > 4f) gz = f.Anchor.Z;
			Ped g = World.CreatePed(m, new Vector3(gx, gy, gz + 0.2f), (float)rnd.NextDouble() * 360f);
			made++;
			if (g == null) break;
			g.IsPersistent = true;
			g.Weapons.Give(own ? WeaponHash.CarbineRifle : WeaponHash.Pistol, 500, true, true);
			g.Armor = own ? 100 : 40;
			if (own)
			{
				g.RelationshipGroup = me.RelationshipGroup;
				try { Blip bl = g.AddBlip(); OwnBlip.People(bl); Function.Call(Hash.SET_BLIP_SCALE, bl.Handle, 0.5f); bl.Name = "Охрана плантации"; } catch { }
			}
			else g.RelationshipGroup = rivalGroup;
			Function.Call(Hash.SET_PED_COMBAT_ABILITY, g.Handle, 2);
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, g.Handle, "WORLD_HUMAN_GUARD_STAND", 0, true);
			f.Guards.Add(g);
		}

		foreach (Worker w in f.Workers)
		{
			if (w.P == null || !w.P.Exists() || w.P.IsDead) continue;
			if (now < w.Next) continue;
			w.Next = now + 40000 + rnd.Next(50000);
			string sc = Scenarios[w.Kind % Scenarios.Length];
			Vector3 at;
			if (sc == "WORLD_HUMAN_HAMMERING" || sc == "WORLD_HUMAN_CLIPBOARD") at = f.Storage + new Vector3(((float)rnd.NextDouble() - 0.5f) * 2f, ((float)rnd.NextDouble() - 0.5f) * 2f, 0f);
			else
			{
				int tries = 0, slot;
				do { slot = rnd.Next(f.Slots.Length); tries++; } while (tries < 12 && f.Stage[slot] == 0);
				at = f.Slots[slot] + new Vector3(0.8f, 0.3f, 0f);
			}
			Function.Call(Hash.CLEAR_PED_TASKS, w.P.Handle);
			Function.Call(Hash.TASK_START_SCENARIO_AT_POSITION, w.P.Handle, sc, at.X, at.Y, at.Z, (float)rnd.NextDouble() * 360f, 0, false, false);
		}

		if (rival && !f.Provoked) CheckProvoked(f, me);
	}

	private static void CheckProvoked(Field f, Ped me)
	{
		foreach (Ped g in f.Guards)
		{
			if (g == null || !g.Exists()) continue;
			if (g.IsDead || Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, g.Handle, me.Handle, true)) { Provoke(f, me); return; }
		}
		foreach (Worker w in f.Workers)
		{
			if (w.P == null || !w.P.Exists()) continue;
			if (w.P.IsDead || Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, w.P.Handle, me.Handle, true)) { Provoke(f, me); return; }
		}
	}

	private static void Provoke(Field f, Ped me)
	{
		if (f.Provoked) return;
		f.Provoked = true;
		try
		{
			Function.Call(Hash.SET_RELATIONSHIP_BETWEEN_GROUPS, 5, rivalGroup.Hash, me.RelationshipGroup.Hash);
			Function.Call(Hash.SET_RELATIONSHIP_BETWEEN_GROUPS, 5, me.RelationshipGroup.Hash, rivalGroup.Hash);
			foreach (Ped g in f.Guards)
			{
				if (g == null || !g.Exists() || g.IsDead) continue;
				Function.Call(Hash.TASK_COMBAT_PED, g.Handle, me.Handle, 0, 16);
			}
			foreach (Worker w in f.Workers)
			{
				if (w.P == null || !w.P.Exists() || w.P.IsDead) continue;
				w.P.BlockPermanentEvents = false;
				Function.Call(Hash.TASK_SMART_FLEE_PED, w.P.Handle, me.Handle, 120f, -1, false, false);
			}
		}
		catch (Exception ex) { GssiLog.Write("weed fields: provoke: " + ex.Message); }
		GssiLog.Write("weed fields: #" + f.Loc + " охрана банды нападает");
	}

	private static void Ignite(Field f, Vector3 at)
	{
		if (f.Fires.Count >= 8) return;
		int h = Function.Call<int>(Hash.START_SCRIPT_FIRE, at.X, at.Y, at.Z, 6, false);
		if (h != 0) f.Fires.Add(h);
	}

	private static void StopFires(Field f)
	{
		foreach (int h in f.Fires) { try { Function.Call(Hash.REMOVE_SCRIPT_FIRE, h); } catch { } }
		f.Fires.Clear();
		try { Function.Call(Hash.STOP_FIRE_IN_RANGE, f.Center.X, f.Center.Y, f.Center.Z, 35f); } catch { }
	}

	private static void CheckPlayerFire(Field f, PlayerState s, Ped me, int now)
	{
		if (now - f.ActiveAt < 3000) return;
		if (Dist2(me.Position, f.Center) > 150f) return;
		bool fire = Function.Call<int>(Hash.GET_NUMBER_OF_FIRES_IN_RANGE, f.Center.X, f.Center.Y, f.Center.Z, 18f) > 0;
		bool boom = !fire && Function.Call<bool>(Hash.IS_EXPLOSION_IN_SPHERE, -1, f.Center.X, f.Center.Y, f.Center.Z, 20f);
		if (!fire && !boom) return;
		BurnByPlayer(f, s, me, now);
	}

	private static void BurnByPlayer(Field f, PlayerState s, Ped me, int now)
	{
		string ownerId = "";
		try { ownerId = GangLink.OwnerAt(f.Anchor) ?? ""; } catch { }
		string gang = string.IsNullOrEmpty(ownerId) ? "местной банды" : "банды «" + GangLink.GangName(ownerId) + "»";
		s.Data[BurnKey(f.Loc)] = RestoreMs.ToString(CultureInfo.InvariantCulture);
		try { MapMarket.SaveState?.Invoke(); } catch (Exception ex) { GssiLog.Write("weed fields: save: " + ex.Message); }
		GssiLog.Write("weed fields: #" + f.Loc + " поджёг игрок — плантация " + gang + " горит, восстановится через 3 игровых дня");
		try { Notification.PostTicker("~r~Плантация " + gang + " горит!~s~ Уходите — вас видели. Её можно будет купить дешевле.", isImportant: true); } catch { }
		try { if (Game.Player.WantedLevel < 2) Game.Player.WantedLevel = 2; } catch { }
		try { Reputation.Add(6, "сожжена плантация " + gang); } catch { }
		GangEffects(f, ownerId);
		Provoke(f, me);
		f.Burning = true;
		f.BurnAt = now;
		f.NextBurn = now;
	}

	private static void GangEffects(Field f, string ownerId)
	{
		try
		{
			GSSI.Gangs.GangWar gw = GSSI.Gangs.GangWar.Current;
			if (gw == null || string.IsNullOrEmpty(ownerId)) return;
			string mine = GangLink.MyGang();
			if (!string.IsNullOrEmpty(mine) && ownerId != mine)
			{
				gw.Politics.AddOpinion(ownerId, mine, "сожжена плантация", -30f, 2f);
				GssiLog.Write("weed fields: отношение банды " + ownerId + " к вам −30");
			}
			GSSI.Gangs.Zone z = gw.Map.ZoneAt(f.Anchor, gw.S);
			if (z != null)
			{
				int before = gw.Map.Resources(z.District);
				int after = Math.Max(0, before - 12);
				gw.Map.SetResources(z.District, after);
				GssiLog.Write("weed fields: ресурсы района " + z.District + " " + before + " -> " + after);
			}
		}
		catch (Exception ex) { GssiLog.Write("weed fields: gang effects: " + ex.Message); }
	}

	private static void CheckRaid(Field f, BusinessState b, int now)
	{
		McRaids.Raid raid = null;
		try { raid = McRaids.Read(MapMarket.State); } catch { }
		bool on = raid != null && raid.BusinessId == b.Id && raid.Variant == 1;
		if (on && !f.RaidSeen)
		{
			f.RaidSeen = true;
			f.RaidStock = b.Stock;
			for (int i = 0; i < 2; i++) Ignite(f, f.Slots[rnd.Next(f.Slots.Length)]);
			GssiLog.Write("weed fields: #" + f.Loc + " налёт — поле подожжено, склад " + b.Stock);
			try { Notification.PostTicker("~r~На плантацию напали и подожгли поле!~s~ Приедьте и отбейте налётчиков — урожай уцелеет.", isImportant: true); } catch { }
		}
		else if (!on && f.RaidSeen)
		{
			f.RaidSeen = false;
			if (b.Stock == 0 && f.RaidStock > 0)
			{
				GssiLog.Write("weed fields: #" + f.Loc + " налёт не отбит — урожай сгорел (было " + f.RaidStock + ")");
				try { Notification.PostTicker("~r~Налётчики сожгли урожай.~s~", isImportant: true); } catch { }
				f.Burning = true;
				f.BurnAt = now;
				f.NextBurn = now;
				for (int i = 0; i < f.Want.Length; i++) { if (f.Bush[i] != null && f.Bush[i].Exists()) continue; if (f.RaidStock * f.Want.Length / 80 > i) PlantTemp(f, i); }
			}
			else
			{
				StopFires(f);
				GssiLog.Write("weed fields: #" + f.Loc + " налёт отбит, огонь потушен");
				try { Notification.PostTicker("~g~Налёт отбит.~s~ Огонь на поле потушен, урожай цел.", isImportant: false); } catch { }
			}
		}
	}

	private static void PlantTemp(Field f, int i)
	{
		if (!Pick(LargeNames, i + f.Loc, out Model m)) return;
		Prop p = World.CreateProp(m, f.Slots[i], new Vector3(0f, 0f, (i * 53) % 360), false, false);
		if (p == null) return;
		Function.Call(Hash.SET_ENTITY_COLLISION, p.Handle, false, false);
		p.IsPositionFrozen = true;
		f.Bush[i] = p;
		f.Stage[i] = 3;
	}

	private static void BurnStep(Field f, int now)
	{
		int left = 0;
		for (int i = 0; i < f.Bush.Length; i++) if (f.Bush[i] != null && f.Bush[i].Exists()) left++;
		if (left > 0)
		{
			if (f.Fires.Count < 8)
			{
				int tries = 0, k;
				do { k = rnd.Next(f.Bush.Length); tries++; } while (tries < 20 && (f.Bush[k] == null || !f.Bush[k].Exists()));
				if (f.Bush[k] != null && f.Bush[k].Exists()) Ignite(f, f.Bush[k].Position);
			}
			int burn = 3;
			for (int i = 0; i < f.Bush.Length && burn > 0; i++)
			{
				if (f.Bush[i] == null || !f.Bush[i].Exists()) continue;
				if (now - f.BurnAt < 2500) break;
				try { f.Bush[i].Delete(); } catch { }
				f.Bush[i] = null; f.Stage[i] = 0; burn--;
			}
		}
		else if (now - f.BurnAt > 9000)
		{
			StopFires(f);
			foreach (Prop p in f.Bags) { try { p.Delete(); } catch { } }
			f.Bags.Clear();
			f.Burning = false;
			GssiLog.Write("weed fields: #" + f.Loc + " поле выгорело");
		}
	}

	private static Blip[] blips;
	private static string[] blipSig;
	private static int nextBlips;
	private const int WeedSprite = 140;

	private static void UpdateBlips(McFactoryCatalog.Factory fac, PlayerState s, int now)
	{
		if (now < nextBlips) return;
		nextBlips = now + 10000;
		if (blips == null) { blips = new Blip[Count]; blipSig = new string[Count]; }
		bool club = McPurchases.Owned(s, "mc_clubhouse") != null;
		for (int i = 0; i < Count; i++)
		{
			int loc = First + i;
			McFactoryCatalog.Site site = fac.Sites[loc];
			string name = null; int color = 0;
			if (!Owned(s, loc) && Kept(loc))
			{
				string price = "$" + site.Price.ToString("N0", CultureInfo.InvariantCulture);
				string need = club ? "" : " (нужен клуб мотоклуба)";
				if (!IsRival(loc)) name = "Продаётся: плантация " + site.Area + ", " + price + need;
				else if (Burnt(s, loc)) name = "Сожжённая плантация банды, продаётся " + price + need;
				else if (DistrictMine(loc)) name = "Плантация в вашем районе, продаётся " + price + need;
				else
				{
					string gid = ""; try { gid = GangLink.OwnerAt(site.Entrance) ?? ""; } catch { }
					name = "Плантация банды " + (string.IsNullOrEmpty(gid) ? "" : "«" + GangLink.GangName(gid) + "» ") + ": можно сжечь";
					color = 1;
				}
			}
			string sig = name == null ? null : color + "|" + name + "|" + site.Entrance.X.ToString("0.0", CultureInfo.InvariantCulture) + "," + site.Entrance.Y.ToString("0.0", CultureInfo.InvariantCulture) + "," + site.Entrance.Z.ToString("0.0", CultureInfo.InvariantCulture);
			bool alive = blips[i] != null && blips[i].Exists();
			if (sig == blipSig[i] && (sig == null || alive)) continue;
			if (alive) { try { blips[i].Delete(); } catch { } }
			blips[i] = null; blipSig[i] = sig;
			if (sig == null) continue;
			Blip b = BlipReg.Make(site.Entrance);
			Function.Call(Hash.SET_BLIP_SPRITE, b.Handle, WeedSprite);
			Function.Call(Hash.SET_BLIP_COLOUR, b.Handle, color);
			Function.Call(Hash.SET_BLIP_SCALE, b.Handle, 0.95f);
			Function.Call(Hash.SET_BLIP_AS_SHORT_RANGE, b.Handle, false);
			b.Name = name;
			blips[i] = b;
			GssiLog.Write("weed fields: значок #" + loc + " «" + name + "»");
		}
	}

	private static void ClearBlips()
	{
		if (blips == null) return;
		for (int i = 0; i < blips.Length; i++) { if (blips[i] != null && blips[i].Exists()) { try { blips[i].Delete(); } catch { } } blips[i] = null; blipSig[i] = null; }
	}

	private static void Despawn(Field f)
	{
		try
		{
			StopFires(f);
			for (int i = 0; i < f.Bush.Length; i++) { if (f.Bush[i] != null) { try { f.Bush[i].Delete(); } catch { } f.Bush[i] = null; } f.Stage[i] = 0; }
			ClearPeople(f);
			ClearDecor(f);
		}
		catch (Exception ex) { GssiLog.Write("weed fields: despawn #" + f.Loc + ": " + ex.Message); }
		bool wasActive = f.Active;
		f.Active = false;
		f.Burning = false;
		f.RaidSeen = false;
		f.Mode = -1;
		f.Provoked = false;
		f.ModelsAsked = false;
		if (wasActive) GssiLog.Write("weed fields: #" + f.Loc + " убрано (далеко)");
	}

	internal static void Cleanup()
	{
		ClearBlips();
		if (fields == null) return;
		foreach (Field f in fields) Despawn(f);
	}
}
