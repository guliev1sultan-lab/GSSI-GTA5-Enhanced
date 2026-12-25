using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public sealed class BusinessTerritoryScript : Script
{
	private sealed class Terr
	{
		public string Key;
		public string GuardId;
		public Vector3 Pos;
		public float PedR;
		public float RoadHalf;
	}

	private sealed class Intr
	{
		public string TerrKey, GuardId;
		public int SeenAt, WarnAt, GuardHandle, AssignedAt;
		public bool Warned, Attacked;
		public string Model;
		public int Lost;
	}

	private const float NearDist = 150f;
	private const int TickMs = 1500;
	private const int WarnToAttackMs = 12000;

	private readonly Random rnd = new Random();
	private int nextTick, nextOwnedRead, nextDefsRead;
	private readonly Dictionary<string, Terr> terrs = new Dictionary<string, Terr>();
	private readonly Dictionary<string, Vector3> roadBoxes = new Dictionary<string, Vector3>();
	private readonly Dictionary<string, float> roadHalf = new Dictionary<string, float>();
	private readonly Dictionary<string, bool> roadNear = new Dictionary<string, bool>();
	private readonly HashSet<string> roadLogged = new HashSet<string>();
	private readonly Dictionary<int, Intr> intr = new Dictionary<int, Intr>();
	private string zoneKey;

	private readonly Dictionary<string, Vector3> bvPos = new Dictionary<string, Vector3>(StringComparer.OrdinalIgnoreCase);
	private readonly HashSet<string> bvOwned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
	private static string bvDir;
	private long defsLen = -1;

	public BusinessTerritoryScript()
	{
		Interval = 250;
		Tick += OnTick;
		Aborted += OnAborted;
	}

	private void OnAborted(object sender, EventArgs e)
	{
		try { Function.Call(Hash.CLEAR_PED_NON_CREATION_AREA); } catch { }
		foreach (var kv in roadBoxes)
		{
			try { RoadsBack(kv.Value, roadHalf[kv.Key]); } catch { }
		}
		roadBoxes.Clear();
	}

	private void OnTick(object sender, EventArgs e)
	{
		int now = Game.GameTime;
		if (now < nextTick) return;
		nextTick = now + TickMs;
		try { Step(now); }
		catch (Exception ex)
		{
			GssiLog.Write("territory: tick " + ex.Message);
			nextTick = now + 5000;
		}
	}

	private static void SizeFor(string category, out float pedR, out float roads)
	{
		pedR = 30f; roads = 0f;
		switch (category)
		{
			case "bunker":
			case "hangar": pedR = 35f; roads = 20f; return;
			case "ceo_office": pedR = 20f; return;
			case "cargo_wh":
			case "vehicle_wh":
			case "auto_shop":
			case "nightclub":
			case "mc_clubhouse": pedR = 30f; return;
			case "story_scrapyard": pedR = 40f; roads = 40f; return;
		}
		if (McExtras.TypeOf(category) >= 0) { pedR = 35f; roads = 20f; return; }
		if (category != null && category.StartsWith("story_")) { pedR = 25f; return; }
		pedR = 25f;
	}

	private static void SizeForBv(string id, string bvCategory, out float pedR, out float roads)
	{
		pedR = 25f; roads = 0f;
		if (id == "el_burro_scrapyard") { pedR = 40f; roads = 40f; return; }
		if (id == "la_puerta_taxi_depot") { pedR = 35f; roads = 25f; return; }
		if (bvCategory == "Retail" || bvCategory == "Services") pedR = 20f;
		else if (bvCategory == "Automotive") pedR = 30f;
	}

	private void Step(int now)
	{
		Ped me = Game.Player.Character;
		PlayerState st = GssiLedger.State;
		if (me == null || !me.Exists() || st == null) return;

		if (now >= nextOwnedRead) { nextOwnedRead = now + 5000; RebuildTerritories(st, now); }

		bool inside = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me) != 0;
		Vector3 mp = me.Position;

		Terr nearest = null; float nearestD = float.MaxValue;
		var near = new List<Terr>();
		foreach (Terr t in terrs.Values)
		{
			float d = mp.DistanceTo(t.Pos);
			bool wasNear = roadNear.TryGetValue(t.Key, out bool wn) && wn;
			bool isNear = d <= NearDist;
			roadNear[t.Key] = isNear;
			if (!isNear) continue;
			near.Add(t);
			if (d < nearestD) { nearestD = d; nearest = t; }

			if (t.RoadHalf > 0f && (!roadBoxes.ContainsKey(t.Key) || !wasNear)) RoadsOff(t);
		}

		string want = (nearest != null && !inside) ? nearest.Key : null;
		if (want != zoneKey)
		{
			zoneKey = want;
			if (want == null) Function.Call(Hash.CLEAR_PED_NON_CREATION_AREA);
			else
			{
				float r = nearest.PedR;
				Function.Call(Hash.SET_PED_NON_CREATION_AREA, nearest.Pos.X - r, nearest.Pos.Y - r, nearest.Pos.Z - 25f, nearest.Pos.X + r, nearest.Pos.Y + r, nearest.Pos.Z + 30f);
			}
		}

		if (inside) { ForgetAll(); return; }
		Intruders(near, me, now);
	}

	private void RebuildTerritories(PlayerState st, int now)
	{
		var fresh = new Dictionary<string, Terr>();

		foreach (BusinessState b in st.Businesses.Values)
		{
			if (!b.Owned || string.IsNullOrEmpty(b.Category)) continue;
			Vector3 pos = Vector3.Zero;
			StoryBiz.Item story = StoryBiz.Find(b.Category);
			if (story != null && story.House) continue;
			if (story != null) pos = story.Pos;
			else if (!GangLink.PositionOf(b.Category, b.Location, out pos)) continue;
			if (pos == Vector3.Zero) continue;
			SizeFor(b.Category, out float pr, out float rh);
			fresh[b.Id] = new Terr { Key = b.Id, GuardId = b.Id, Pos = pos, PedR = pr, RoadHalf = rh };
		}

		ReadGssiBiz(now);
		foreach (string id in bvOwned)
		{
			if (!bvPos.TryGetValue(id, out Vector3 pos) || pos == Vector3.Zero) continue;
			bool dup = false;
			foreach (Terr t in fresh.Values) if (t.Pos.DistanceTo2D(pos) < 15f) { dup = true; break; }
			if (dup) continue;
			SizeForBv(id, BvCategory(id), out float pr, out float rh);
			string key = "bv:" + id;
			fresh[key] = new Terr { Key = key, GuardId = null, Pos = pos, PedR = pr, RoadHalf = rh };
		}

		foreach (string key in new List<string>(roadBoxes.Keys))
		{
			if (fresh.ContainsKey(key) && fresh[key].RoadHalf > 0f) continue;
			try { RoadsBack(roadBoxes[key], roadHalf[key]); } catch { }
			GssiLog.Write("territory: " + key + " roads back");
			roadBoxes.Remove(key); roadHalf.Remove(key); roadLogged.Remove(key);
		}
		foreach (string key in new List<string>(terrs.Keys))
			if (!fresh.ContainsKey(key)) ForgetTerr(key);

		terrs.Clear();
		foreach (var kv in fresh) terrs[kv.Key] = kv.Value;
	}

	private readonly Dictionary<string, string> bvCat = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
	private string BvCategory(string id) => bvCat.TryGetValue(id, out string c) ? c : "";

	private static string BvDir()
	{
		if (bvDir == null)
			bvDir = Path.Combine(Path.GetDirectoryName(typeof(BusinessTerritoryScript).Assembly.Location), "GssiBiz");
		return bvDir;
	}

	private static string ReadShared(string path)
	{
		using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
		using (var sr = new StreamReader(fs)) return sr.ReadToEnd();
	}

	private static readonly Regex IdRx = new Regex("\"Id\"\\s*:\\s*\"([^\"]+)\"", RegexOptions.Compiled);
	private static readonly Regex CatRx = new Regex("\"Category\"\\s*:\\s*\"([^\"]*)\"", RegexOptions.Compiled);
	private static readonly Regex PosRx = new Regex("\"Position\"\\s*:\\s*\\{\\s*\"X\"\\s*:\\s*(-?[0-9.]+)\\s*,\\s*\"Y\"\\s*:\\s*(-?[0-9.]+)\\s*,\\s*\"Z\"\\s*:\\s*(-?[0-9.]+)", RegexOptions.Compiled);

	private void ReadGssiBiz(int now)
	{
		try
		{
			string dir = BvDir();
			string defs = Path.Combine(dir, "businesses.json");
			if (File.Exists(defs))
			{
				long len = new FileInfo(defs).Length;
				if (len != defsLen)
				{
					defsLen = len;
					string t = ReadShared(defs);
					bvPos.Clear(); bvCat.Clear();
					MatchCollection ids = IdRx.Matches(t);
					for (int i = 0; i < ids.Count; i++)
					{
						int from = ids[i].Index;
						int to = i + 1 < ids.Count ? ids[i + 1].Index : t.Length;
						string chunk = t.Substring(from, to - from);
						Match pm = PosRx.Match(chunk);
						if (!pm.Success) continue;
						string id = ids[i].Groups[1].Value;
						bvPos[id] = new Vector3(F(pm.Groups[1].Value), F(pm.Groups[2].Value), F(pm.Groups[3].Value));
						Match cm = CatRx.Match(chunk);
						if (cm.Success) bvCat[id] = cm.Groups[1].Value;
					}
				}
			}
			string save = Path.Combine(dir, "GssiBiz.save.json");
			bvOwned.Clear();
			if (!File.Exists(save)) return;
			string s = ReadShared(save);
			int a = s.IndexOf("\"OwnedBusinesses\"", StringComparison.Ordinal);
			if (a < 0) return;
			int lb = s.IndexOf('[', a), rb = s.IndexOf(']', a);
			if (lb < 0 || rb < lb) return;
			foreach (Match m in Regex.Matches(s.Substring(lb, rb - lb), "\"([^\"]+)\"")) bvOwned.Add(m.Groups[1].Value);
		}
		catch (Exception ex) { GssiLog.Write("territory: read GssiBiz " + ex.Message); }
	}

	private static float F(string v) => float.Parse(v, CultureInfo.InvariantCulture);

	private void RoadsOff(Terr t)
	{
		float h = t.RoadHalf;
		Vector3 c = t.Pos;
		Function.Call(Hash.SET_ROADS_IN_AREA, c.X - h, c.Y - h, c.Z - 15f, c.X + h, c.Y + h, c.Z + 15f, false, true);
		roadBoxes[t.Key] = c; roadHalf[t.Key] = h;
		if (roadLogged.Add(t.Key)) GssiLog.Write("territory: " + t.Key + " roads off (+-" + (int)h + " m)");
	}

	private static void RoadsBack(Vector3 c, float h)
	{
		Function.Call(Hash.SET_ROADS_BACK_TO_ORIGINAL, c.X - h, c.Y - h, c.Z - 15f, c.X + h, c.Y + h, c.Z + 15f, false, true);
	}

	private void ForgetTerr(string key)
	{
		var drop = new List<int>();
		foreach (var kv in intr) if (kv.Value.TerrKey == key) drop.Add(kv.Key);
		foreach (int h in drop) intr.Remove(h);
		roadNear.Remove(key);
	}

	private void ForgetAll() { intr.Clear(); }

	private static bool InZone(Terr t, Vector3 p) => Math.Abs(p.X - t.Pos.X) <= t.PedR && Math.Abs(p.Y - t.Pos.Y) <= t.PedR && Math.Abs(p.Z - t.Pos.Z) < 12f;

	private void Intruders(List<Terr> near, Ped me, int now)
	{
		if (!SiteGuards.Enabled) return;
		int myGroup = Function.Call<int>(Hash.GET_PED_RELATIONSHIP_GROUP_HASH, me);
		var seenNow = new HashSet<int>();
		var busy = new HashSet<int>();
		foreach (Intr i in intr.Values) if (i.GuardHandle != 0 && !i.Attacked) busy.Add(i.GuardHandle);

		foreach (Terr t in near)
		{
			if (t.GuardId == null) continue;
			float scan = t.PedR * 1.5f;
			foreach (Ped p in World.GetNearbyPeds(t.Pos, scan))
			{
				if (p == null || !p.Exists() || p.IsDead || !p.IsHuman || p.Handle == me.Handle) continue;
				if (!InZone(t, p.Position)) continue;
				if (!IsStranger(p, myGroup)) continue;

				seenNow.Add(p.Handle);
				if (!intr.TryGetValue(p.Handle, out Intr it))
				{
					it = new Intr { TerrKey = t.Key, GuardId = t.GuardId, SeenAt = now, Model = ((uint)p.Model.Hash).ToString("X8") };
					intr[p.Handle] = it;
				}
				Handle(t, it, p, now, busy);
			}
		}

		var gone = new List<int>();
		foreach (var kv in intr) if (!seenNow.Contains(kv.Key)) gone.Add(kv.Key);
		foreach (int h in gone)
		{
			Intr it = intr[h];
			if (++it.Lost < 2) continue;
			if (it.Warned || it.Attacked) GssiLog.Write("territory: " + it.TerrKey + " intruder " + it.Model + " left");
			intr.Remove(h);
		}
	}

	private static bool IsStranger(Ped p, int myGroup)
	{
		if (p.IsPersistent) return false;
		if (p.IsInVehicle()) return false;
		if (Function.Call<bool>(Hash.IS_PED_A_PLAYER, p)) return false;
		if (Function.Call<bool>(Hash.IS_ENTITY_A_MISSION_ENTITY, p)) return false;
		if (Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, p) != 0) return false;
		int type = Function.Call<int>(Hash.GET_PED_TYPE, p);
		if (type == 6 || type == 27 || type == 29) return false;
		if (Function.Call<int>(Hash.GET_PED_RELATIONSHIP_GROUP_HASH, p) == myGroup) return false;
		if (Function.Call<bool>(Hash.IS_PED_GROUP_MEMBER, p, Function.Call<int>(Hash.GET_PLAYER_GROUP, Game.Player.Handle))) return false;
		return true;
	}

	private void Handle(Terr t, Intr it, Ped p, int now, HashSet<int> busy)
	{
		it.Lost = 0;
		bool armed = false;
		try { armed = p.Weapons.Current.Hash != WeaponHash.Unarmed; } catch { }

		Ped guard = null;
		if (it.GuardHandle != 0)
		{
			guard = Entity.FromHandle(it.GuardHandle) as Ped;
			if (guard == null || !guard.Exists() || guard.IsDead) { guard = null; busy.Remove(it.GuardHandle); it.GuardHandle = 0; }
		}
		if (guard == null)
		{
			if (it.Attacked) return;
			guard = BusinessPatrols.GuardFor(t.GuardId, p.Position, busy);
			if (guard == null) return;
			it.GuardHandle = guard.Handle; it.AssignedAt = now; busy.Add(guard.Handle);
			Function.Call(Hash.TASK_GO_TO_ENTITY, guard, p, 8000, 4.0f, 2.0f, 1073741824f, 0);
		}
		BusinessPatrols.HoldGuard(t.GuardId, guard.Handle, 8000);

		if (it.Attacked) return;

		if (armed || (it.Warned && now - it.WarnAt >= WarnToAttackMs))
		{
			it.Attacked = true;
			Function.Call(Hash.TASK_COMBAT_PED, guard, p, 0, 16);
			BusinessPatrols.HoldGuard(t.GuardId, guard.Handle, 20000);
			GssiLog.Write("territory: " + t.Key + " intruder " + it.Model + " attacked" + (armed ? " (armed)" : " (did not leave)"));
			return;
		}

		if (!it.Warned)
		{
			float gd = guard.Position.DistanceTo(p.Position);
			if (gd <= 8f || now - it.AssignedAt > 20000)
			{
				it.Warned = true; it.WarnAt = now;
				Warn(guard, p);
				GssiLog.Write("territory: " + t.Key + " intruder " + it.Model + " warned");
			}
			else if (now - it.AssignedAt > 4000 && (now - it.AssignedAt) % 6000 < TickMs)
			{
				Function.Call(Hash.TASK_GO_TO_ENTITY, guard, p, 8000, 4.0f, 2.0f, 1073741824f, 0);
			}
		}
		else if ((now - it.WarnAt) % 4000 < TickMs)
		{

			Function.Call(Hash.TASK_SMART_FLEE_PED, p, guard, 150f, -1, false, false);
		}
	}

	private void Warn(Ped guard, Ped intruder)
	{
		try
		{
			Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, guard, intruder, 1500);
			string dict = "gestures@m@standing@casual";
			Function.Call(Hash.REQUEST_ANIM_DICT, dict);
			if (Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict))
				Function.Call(Hash.TASK_PLAY_ANIM, guard, dict, "gesture_no_way", 4f, -4f, 1800, 48, 0f, false, false, false);
			Function.Call(Hash.PLAY_PED_AMBIENT_SPEECH_NATIVE, guard, "GENERIC_INSULT_MED", "SPEECH_PARAMS_FORCE_NORMAL");
		}
		catch { }
		Function.Call(Hash.CLEAR_PED_TASKS, intruder);
		Function.Call(Hash.TASK_SMART_FLEE_PED, intruder, guard, 150f, -1, false, false);
	}
}
