using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public class LawlessVillageScript : Script
{

	private static readonly Vector3 Center = new Vector3(60f, 3690f, 39f);
	private const float ActivateR = 250f, DropR = 350f, SpawnR = 60f;
	private const float GroundLo = 36.5f, GroundHi = 41.2f;
	private const int WantPeople = 16, MaxWorldPeds = 150;
	private const int AlertMs = 180000, AlertFarR = 300;

	private static readonly string[] PeopleModels =
	{
		"a_m_m_hillbilly_01", "a_m_m_hillbilly_02", "a_m_m_tramp_01", "a_m_o_tramp_01", "a_m_m_trampbeac_01",
		"a_f_m_tramp_01", "a_m_y_methhead_01", "a_f_y_rurmeth_01", "a_m_m_rurmeth_01", "a_m_m_salton_02", "a_m_m_salton_03"
	};
	private static readonly string[] StaticScenarios =
	{
		"WORLD_HUMAN_DRINKING", "WORLD_HUMAN_BUM_SLUMPED", "WORLD_HUMAN_BUM_STANDING", "WORLD_HUMAN_SMOKING", "WORLD_HUMAN_STUPOR"
	};
	private static readonly string[] SwatModels = { "s_m_y_swat_01", "s_m_y_cop_01" };
	private static readonly string[] CarModelsA = { "fbi2", "riot", "police3" };
	private static readonly string[] CarModelsB = { "riot", "fbi2", "police3" };

	private sealed class Res
	{
		public Ped P;
		public int DeadAt;
		public bool InBrawl;
	}

	private sealed class Post
	{
		public Vector3 Node;
		public float Heading;
		public bool Built;
		public Vehicle Car;
		public readonly List<Ped> Guards = new List<Ped>();
		public readonly List<Prop> Props = new List<Prop>();
		public int DeadAt;
	}

	private sealed class MState
	{
		public int Since;
		public int BadUntil;
	}

	private readonly List<Res> people = new List<Res>();
	private readonly List<Post> posts = new List<Post>();
	private readonly List<Res> sideA = new List<Res>();
	private readonly List<Res> sideB = new List<Res>();
	private readonly Dictionary<string, MState> mstate = new Dictionary<string, MState>();
	private readonly HashSet<string> logged = new HashSet<string>();
	private readonly Random rnd = new Random();

	private RelationshipGroup gVil, gA, gB, gSwat;
	private bool groupsReady;
	private Blip blip;
	private int blipCheckAt;

	private bool active;
	private bool planned;
	private int planTries;
	private int nextPlanAt;
	private int nextLogic;
	private int nextSpawnAt;
	private int nextPedCountAt;
	private int pedCount;
	private int nextCollisionAt;
	private int brawlStart;
	private int nextBrawlAt;
	private int brawlNo;
	private int createdPeople;
	private int alertUntil;
	private int nextRetaskAt;
	private int aimMs;
	private int lastErrAt = -100000;
	private int hintUntil;
	private bool hintShown;
	private int lastSummaryAt;

	public LawlessVillageScript()
	{
		Interval = 0;
		Tick += OnTick;
		Aborted += OnAborted;
	}

	private void OnTick(object sender, EventArgs e)
	{
		int now = Game.GameTime;
		if (now < hintUntil) { try { GssiHint.Frame("~r~Беспредельное село.~s~ Спецназ на въездах стоит спокойно. Не трогайте его — иначе нападут."); } catch { } }
		if (now < nextLogic) return;
		nextLogic = now + 250;
		try { Logic(now); }
		catch (Exception ex) { Err("tick", ex); }
	}

	private void OnAborted(object sender, EventArgs e)
	{
		try { ClearAll("мод выгружен"); } catch { }
		try { if (blip != null && blip.Exists()) blip.Delete(); } catch { }
		try { if (groupsReady) { gVil.Remove(); gA.Remove(); gB.Remove(); gSwat.Remove(); } } catch { }
	}

	private void Err(string where, Exception ex)
	{
		int now = Game.GameTime;
		if (now - lastErrAt < 30000) return;
		lastErrAt = now;
		try { GssiLog.Write("lawless village: ошибка " + where + ": " + ex.Message); } catch { }
	}

	private void LogOnce(string key, string text)
	{
		if (logged.Add(key)) { try { GssiLog.Write("lawless village: " + text); } catch { } }
	}

	private void Logic(int now)
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;
		EnsureBlip(now);
		if (Game.IsLoading || me.IsDead || Function.Call<bool>(Hash.GET_MISSION_FLAG)) return;

		float d = Dist2D(me.Position, Center);
		if (active && d > DropR) { ClearAll("игрок далеко"); return; }
		if (!active)
		{
			if (d > ActivateR) return;
			if (!StartUp(now)) return;
		}

		if (now >= nextPedCountAt) { nextPedCountAt = now + 2000; pedCount = World.GetAllPeds().Length; }
		if (now >= nextCollisionAt)
		{
			nextCollisionAt = now + 1000;
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, Center.X, Center.Y, Center.Z);
		}
		if (!hintShown && d < 150f) { hintShown = true; hintUntil = now + 2500; }

		TidyPeople(now);
		SpawnPeople(now, me);
		PlanAndBuildPosts(now, me);
		Brawls(now);
		Checkpoints(now, me, d);
		if (now - lastSummaryAt > 120000)
		{
			lastSummaryAt = now;
			GssiLog.Write("lawless village: жителей " + AliveCount() + ", постов " + BuiltPosts() + "/" + posts.Count + ", разборок было " + brawlNo);
		}
	}

	private bool StartUp(int now)
	{
		try
		{
			Ped me = Game.Player.Character;
			gVil = World.AddRelationshipGroup("GSSI_LV_VIL");
			gA = World.AddRelationshipGroup("GSSI_LV_FA");
			gB = World.AddRelationshipGroup("GSSI_LV_FB");
			gSwat = World.AddRelationshipGroup("GSSI_LV_SWAT");
			RelationshipGroup pg = me.RelationshipGroup;
			RelationshipGroup[] v = { gVil, gA, gB };
			foreach (RelationshipGroup g in v)
			{
				g.SetRelationshipBetweenGroups(pg, Relationship.Neutral, true);
				g.SetRelationshipBetweenGroups(gSwat, Relationship.Neutral, true);
			}
			gVil.SetRelationshipBetweenGroups(gA, Relationship.Neutral, true);
			gVil.SetRelationshipBetweenGroups(gB, Relationship.Neutral, true);
			gA.SetRelationshipBetweenGroups(gB, Relationship.Hate, true);
			gSwat.SetRelationshipBetweenGroups(pg, Relationship.Neutral, true);
			groupsReady = true;
		}
		catch (Exception ex) { Err("группы", ex); return false; }
		active = true;
		planned = false;
		planTries = 0;
		nextPlanAt = now + 1000;
		nextSpawnAt = now + 500;
		nextBrawlAt = now + 12000;
		nextRetaskAt = 0;
		alertUntil = 0;
		aimMs = 0;
		hintShown = false;
		createdPeople = 0;
		lastSummaryAt = now;
		GssiLog.Write("lawless village: старт, центр " + Center.X + "," + Center.Y + "," + Center.Z);
		return true;
	}

	private void ClearAll(string reason)
	{
		int np = 0, nv = 0, npr = 0;
		foreach (Res r in people)
		{
			try { if (r.P != null && r.P.Exists()) { r.P.Delete(); np++; } } catch { }
		}
		people.Clear();
		sideA.Clear();
		sideB.Clear();
		foreach (Post p in posts)
		{
			foreach (Ped g in p.Guards) { try { if (g != null && g.Exists()) { g.Delete(); np++; } } catch { } }
			foreach (Prop o in p.Props) { try { if (o != null && o.Exists()) { o.Delete(); npr++; } } catch { } }
			try { if (p.Car != null && p.Car.Exists()) { p.Car.Delete(); nv++; } } catch { }
		}
		posts.Clear();
		if (active || np + nv + npr > 0)
			GssiLog.Write("lawless village: снято (" + reason + "): людей " + np + ", машин " + nv + ", предметов " + npr);
		active = false;
		planned = false;
		alertUntil = 0;
	}

	private void EnsureBlip(int now)
	{
		if (now < blipCheckAt) return;
		blipCheckAt = now + 10000;
		try
		{
			if (blip != null && blip.Exists()) return;
			blip = BlipReg.Make(new Vector3(Center.X, Center.Y, 0f));
			if (blip == null) return;
			blip.Color = BlipColor.Red;
			blip.Scale = 0.9f;
			blip.IsShortRange = true;
			blip.Name = "Беспредельное село";
		}
		catch (Exception ex) { Err("значок", ex); }
	}

	private int AliveCount()
	{
		int n = 0;
		foreach (Res r in people) if (r.P != null && r.P.Exists() && !r.P.IsDead) n++;
		return n;
	}

	private int BuiltPosts()
	{
		int n = 0;
		foreach (Post p in posts) if (p.Built) n++;
		return n;
	}

	private void TidyPeople(int now)
	{
		Ped me = Game.Player.Character;
		int dead = 0;
		for (int i = people.Count - 1; i >= 0; i--)
		{
			Res r = people[i];
			if (r.P == null || !r.P.Exists()) { people.RemoveAt(i); continue; }
			if (r.P.IsDead)
			{
				if (r.DeadAt == 0) { r.DeadAt = now; GssiLog.Write("lawless village: убит житель"); }
				dead++;
				continue;
			}
			if (Dist2D(r.P.Position, Center) > 130f) { r.P.Delete(); people.RemoveAt(i); }
		}

		if (dead == 0) return;
		for (int i = 0; i < people.Count; i++)
		{
			Res r = people[i];
			if (r.P == null || !r.P.Exists() || !r.P.IsDead || r.DeadAt == 0) continue;
			bool old = now - r.DeadAt > 60000;
			bool many = dead > 6;
			if (!old && !many) continue;
			bool seen = r.P.Position.DistanceTo(me.Position) < 40f && OnScreen(r.P.Position);
			if (seen && now - r.DeadAt < 120000) continue;
			r.P.Delete();
			dead--;
		}
	}

	private readonly System.Collections.Generic.Dictionary<int, int> postCarWait = new System.Collections.Generic.Dictionary<int, int>();

	private bool TryLoad(string name, out Model m)
	{
		m = new Model(name);
		MState s;
		if (!mstate.TryGetValue(name, out s)) { s = new MState(); mstate[name] = s; }
		int now = Game.GameTime;
		if (now < s.BadUntil) return false;
		if (!m.IsInCdImage || !m.IsValid)
		{
			s.BadUntil = now + 600000;
			LogOnce("nomodel:" + name, "модели " + name + " нет в игре — пропущена");
			return false;
		}
		if (m.IsLoaded) { s.Since = 0; return true; }
		if (s.Since == 0) s.Since = now;
		m.Request();
		if (now - s.Since > 5000)
		{
			s.BadUntil = now + 60000;
			s.Since = 0;
			LogOnce("loadfail:" + name, "модель " + name + " не загрузилась за 5 с — пропуск на минуту");
		}
		return false;
	}

	private void SpawnPeople(int now, Ped me)
	{
		if (now < nextSpawnAt) return;
		nextSpawnAt = now + 600;
		if (pedCount > MaxWorldPeds) return;
		if (AliveCount() >= WantPeople) return;
		Vector3 pos;
		if (!FindPoint(me, out pos)) return;

		int start = rnd.Next(PeopleModels.Length);
		for (int k = 0; k < PeopleModels.Length; k++)
		{
			string name = PeopleModels[(start + k) % PeopleModels.Length];
			Model m;
			if (!TryLoad(name, out m)) continue;
			Ped p = World.CreatePed(m, pos, (float)(rnd.NextDouble() * 360.0));
			m.MarkAsNoLongerNeeded();
			if (p == null || !p.Exists()) return;
			p.IsPersistent = true;
			p.RelationshipGroup = gVil;
			Function.Call(Hash.SET_PED_RANDOM_COMPONENT_VARIATION, p, 0);
			Function.Call(Hash.SET_PED_KEEP_TASK, p, true);
			Res r = new Res { P = p };
			people.Add(r);
			createdPeople++;
			GiveLife(r, false);
			if (createdPeople == WantPeople) GssiLog.Write("lawless village: создано жителей " + createdPeople);
			return;
		}
	}

	private void GiveLife(Res r, bool keepPlace)
	{
		Ped p = r.P;
		if (p == null || !p.Exists() || p.IsDead) return;
		p.Task.ClearAll();
		if (rnd.Next(100) < 60)
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, p, StaticScenarios[rnd.Next(StaticScenarios.Length)], 0, true);
		else
			Function.Call(Hash.TASK_WANDER_IN_AREA, p, Center.X, Center.Y, Center.Z, 45f, 2f, 6000f);
	}

	private bool FindPoint(Ped me, out Vector3 pos)
	{
		pos = Vector3.Zero;
		for (int t = 0; t < 8; t++)
		{
			double ang = rnd.NextDouble() * Math.PI * 2.0;
			double rad = 8.0 + Math.Sqrt(rnd.NextDouble()) * (SpawnR - 8.0);
			float x = Center.X + (float)(Math.Cos(ang) * rad);
			float y = Center.Y + (float)(Math.Sin(ang) * rad);
			float z;
			if (!Ground(x, y, Center.Z + 25f, out z)) continue;
			if (z < GroundLo || z > GroundHi) continue;
			Vector3 c = new Vector3(x, y, z);
			if (Function.Call<bool>(Hash.IS_POINT_ON_ROAD, x, y, z, 0)) continue;
			float dp = c.DistanceTo(me.Position);
			if (dp < 25f) continue;
			if (dp < 60f && OnScreen(c + new Vector3(0f, 0f, 1f))) continue;
			bool near = false;
			foreach (Res r in people) if (r.P != null && r.P.Exists() && r.P.Position.DistanceTo(c) < 3f) { near = true; break; }
			if (near) continue;
			pos = c + new Vector3(0f, 0f, 0.1f);
			return true;
		}
		return false;
	}

	private Res PickAlive(List<Res> list)
	{
		var alive = new List<Res>();
		foreach (Res r in list) if (r.P != null && r.P.Exists() && !r.P.IsDead) alive.Add(r);
		return alive.Count == 0 ? null : alive[rnd.Next(alive.Count)];
	}

	private void Brawls(int now)
	{
		if (sideA.Count + sideB.Count > 0)
		{
			int aa = 0, bb = 0;
			foreach (Res r in sideA) if (r.P != null && r.P.Exists() && !r.P.IsDead) aa++;
			foreach (Res r in sideB) if (r.P != null && r.P.Exists() && !r.P.IsDead) bb++;
			if (aa == 0 || bb == 0 || now - brawlStart > 55000)
			{
				GssiLog.Write("lawless village: разборка " + brawlNo + " закончилась: выжили " + aa + " и " + bb);
				EndBrawl();
				nextBrawlAt = now + 40000 + rnd.Next(50000);
				return;
			}

			if (now >= nextRetaskAt)
			{
				nextRetaskAt = now + 3000;
				Retarget(sideA, sideB);
				Retarget(sideB, sideA);
			}
			return;
		}
		if (now < nextBrawlAt) return;
		if (!StartBrawl(now)) nextBrawlAt = now + 8000;
	}

	private void Retarget(List<Res> mine, List<Res> foe)
	{
		foreach (Res r in mine)
		{
			if (r.P == null || !r.P.Exists() || r.P.IsDead) continue;
			Res t = PickAlive(foe);
			if (t == null) return;
			if (!r.P.IsInCombat) Function.Call(Hash.TASK_COMBAT_PED, r.P, t.P, 0, 16);
		}
	}

	private bool StartBrawl(int now)
	{
		var pool = new List<Res>();
		foreach (Res r in people) if (r.P != null && r.P.Exists() && !r.P.IsDead && !r.InBrawl) pool.Add(r);
		if (pool.Count < 4) return false;
		Res seed = pool[rnd.Next(pool.Count)];
		Vector3 sp = seed.P.Position;
		pool.Sort((x, y) => x.P.Position.DistanceTo(sp).CompareTo(y.P.Position.DistanceTo(sp)));
		int na = 2 + rnd.Next(2), nb = 2 + rnd.Next(2);
		if (na + nb > pool.Count) { na = 2; nb = 2; }
		sideA.Clear();
		sideB.Clear();
		for (int i = 0; i < na + nb; i++)
		{
			Res r = pool[i];
			r.InBrawl = true;
			(i < na ? sideA : sideB).Add(r);
		}
		int armed = 0;
		foreach (Res r in sideA) { if (Arm(r, gA)) armed++; }
		foreach (Res r in sideB) { if (Arm(r, gB)) armed++; }
		foreach (Res r in sideA) { Res t = PickAlive(sideB); if (t != null) Function.Call(Hash.TASK_COMBAT_PED, r.P, t.P, 0, 16); }
		foreach (Res r in sideB) { Res t = PickAlive(sideA); if (t != null) Function.Call(Hash.TASK_COMBAT_PED, r.P, t.P, 0, 16); }
		brawlStart = now;
		nextRetaskAt = now + 3000;
		brawlNo++;
		GssiLog.Write("lawless village: разборка " + brawlNo + ": " + na + " на " + nb + ", с оружием " + armed);
		return true;
	}

	private bool Arm(Res r, RelationshipGroup g)
	{
		Ped p = r.P;
		p.Task.ClearAll();
		p.RelationshipGroup = g;
		p.Weapons.RemoveAll();
		WeaponHash w;
		int roll = rnd.Next(100);
		if (roll < 30) w = WeaponHash.Pistol;
		else if (roll < 45) w = WeaponHash.SawnOffShotgun;
		else if (roll < 65) w = WeaponHash.Bat;
		else if (roll < 80) w = WeaponHash.Knife;
		else w = WeaponHash.Unarmed;
		if (w != WeaponHash.Unarmed) p.Weapons.Give(w, 60, true, true);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, p, 46, true);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, p, 5, true);
		Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, p, 0, false);
		Function.Call(Hash.SET_PED_ACCURACY, p, 18);
		return w != WeaponHash.Unarmed;
	}

	private void EndBrawl()
	{
		var all = new List<Res>(sideA);
		all.AddRange(sideB);
		sideA.Clear();
		sideB.Clear();
		foreach (Res r in all)
		{
			r.InBrawl = false;
			if (r.P == null || !r.P.Exists() || r.P.IsDead) continue;
			r.P.RelationshipGroup = gVil;
			r.P.Weapons.RemoveAll();
			GiveLife(r, false);
		}
	}

	private void PlanAndBuildPosts(int now, Ped me)
	{
		if (!planned)
		{
			if (now < nextPlanAt) return;
			nextPlanAt = now + 4000;
			PlanPosts();
			planTries++;
			if (posts.Count >= 2 || planTries >= 3)
			{
				planned = true;
				var sb = new System.Text.StringBuilder();
				foreach (Post p in posts) sb.Append(" (" + (int)p.Node.X + "," + (int)p.Node.Y + "," + (int)p.Node.Z + " курс " + (int)p.Heading + ")");
				GssiLog.Write("lawless village: въезды найдены: " + posts.Count + sb);
			}
			return;
		}
		foreach (Post p in posts)
		{
			if (p.Built) continue;
			if (BuildPost(p, me)) break;
		}
	}

	private void PlanPosts()
	{
		posts.Clear();
		float[] radii = { 160f, 200f, 130f };
		for (int ri = 0; ri < radii.Length && posts.Count < 4; ri++)
		{
			for (int i = 0; i < 24 && posts.Count < 4; i++)
			{
				double ang = i * Math.PI / 12.0;
				float sx = Center.X + (float)(Math.Cos(ang) * radii[ri]);
				float sy = Center.Y + (float)(Math.Sin(ang) * radii[ri]);
				var np = new OutputArgument();
				var nh = new OutputArgument();
				if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, sx, sy, Center.Z, np, nh, 1, 3f, 0)) continue;
				Vector3 node = np.GetResult<Vector3>();
				float heading = nh.GetResult<float>();
				if (Dist2D(node, new Vector3(sx, sy, 0f)) > 28f) continue;
				float dc = Dist2D(node, Center);
				if (dc < 100f || dc > 240f) continue;
				if (Math.Abs(node.Z - Center.Z) > 45f) continue;
				bool close = false;
				foreach (Post q in posts) if (Dist2D(q.Node, node) < 130f) { close = true; break; }
				if (close) continue;
				posts.Add(new Post { Node = node, Heading = heading });
			}
		}
	}

	private bool BuildPost(Post p, Ped me)
	{
		Vector3 f = new Vector3((float)-Math.Sin(p.Heading * Math.PI / 180.0), (float)Math.Cos(p.Heading * Math.PI / 180.0), 0f);
		Vector3 r = new Vector3(f.Y, -f.X, 0f);

		int sign = 0;
		float off = 0f;
		float[] offs = { 9f, 11f, 13f };
		foreach (float o in offs)
		{
			foreach (int sg in new[] { 1, -1 })
			{
				Vector3 t = p.Node + r * (sg * o);
				if (!Function.Call<bool>(Hash.IS_POINT_ON_ROAD, t.X, t.Y, t.Z, 0)) { sign = sg; off = o; break; }
			}
			if (sign != 0) break;
		}
		if (sign == 0) { sign = 1; off = 13f; }

		Vector3 carPos = p.Node + r * (sign * off);
		float z;
		if (!Ground(carPos.X, carPos.Y, p.Node.Z + 6f, out z)) return false;
		carPos.Z = z;
		float dp = carPos.DistanceTo(me.Position);
		if (dp > ActivateR) return false;
		if (dp < 60f && (OnScreen(carPos + new Vector3(0f, 0f, 1.5f)) || OnScreen(p.Node + new Vector3(0f, 0f, 1.5f)))) return false;
		if (pedCount > MaxWorldPeds - 6) return false;

		int idx = posts.IndexOf(p);

		string[] cars = (idx % 2 == 0) ? CarModelsA : CarModelsB;
		Vehicle car = null;
		foreach (string cn in cars)
		{
			Model cm;
			if (!TryLoad(cn, out cm)) continue;
			car = World.CreateVehicle(cm, carPos, p.Heading + sign * 40f);
			cm.MarkAsNoLongerNeeded();
			if (car != null) break;
		}

		if (car == null)
		{
			int since;
			if (!postCarWait.TryGetValue(idx, out since)) { since = Game.GameTime; postCarWait[idx] = since; }
			if (Game.GameTime - since < 8000) return false;
		}

		Model gm = default(Model);
		bool haveGuard = false;
		foreach (string gn in SwatModels) { if (TryLoad(gn, out gm)) { haveGuard = true; break; } }
		if (!haveGuard)
		{
			if (car != null && car.Exists()) car.Delete();
			return false;
		}
		if (car != null && car.Exists())
		{
			car.IsPersistent = true;
			Function.Call(Hash.SET_VEHICLE_DOORS_LOCKED, car, 2);
			Function.Call(Hash.SET_VEHICLE_DOORS_LOCKED_FOR_PLAYER, car, Game.Player.Handle, true);
			car.IsEngineRunning = false;
			Function.Call(Hash.SET_VEHICLE_HANDBRAKE, car, true);
			try { Function.Call(Hash.SET_VEHICLE_SIREN, car, true); Function.Call(Hash.SET_VEHICLE_HAS_MUTED_SIRENS, car, true); } catch { }
			p.Car = car;
		}
		int n = 3 + rnd.Next(2);
		for (int k = 0; k < n; k++)
		{
			Vector3 gp = p.Node + r * (sign * (off - 3.2f)) + f * ((k - (n - 1) / 2f) * 1.8f);
			float gz;
			gp.Z = Ground(gp.X, gp.Y, p.Node.Z + 6f, out gz) ? gz + 0.05f : carPos.Z;
			float gh = HeadingTo(gp, p.Node);
			Ped g = World.CreatePed(gm, gp, gh);
			if (g == null || !g.Exists()) continue;
			g.IsPersistent = true;
			g.RelationshipGroup = gSwat;
			g.BlockPermanentEvents = true;
			g.Armor = 100;
			g.Weapons.Give(WeaponHash.CarbineRifle, 200, true, true);
			Function.Call(Hash.SET_PED_KEEP_TASK, g, true);
			Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, g, 46, true);
			Function.Call(Hash.SET_PED_ACCURACY, g, 40);
			p.Guards.Add(g);
			GuardStance(g, k == 0);
		}
		gm.MarkAsNoLongerNeeded();

		Vector3 bp = p.Node + r * (sign * (off - 1.8f)) + f * -5.5f;
		PlaceProp("prop_barrier_work05", bp, p.Heading, p);
		for (int c = 0; c < 2; c++)
		{
			Vector3 cp = p.Node + r * (sign * (off - 4.4f)) + f * (c == 0 ? 4.5f : -4.5f);
			PlaceProp("prop_roadcone02a", cp, 0f, p);
		}

		p.Built = true;
		GssiLog.Write("lawless village: пост " + idx + " поставлен у " + (int)p.Node.X + "," + (int)p.Node.Y + ": бойцов " + p.Guards.Count + ", машина " + (p.Car != null ? "да" : "нет"));
		if (Game.GameTime < alertUntil) ApplyAlertTo(p, me);
		return true;
	}

	private void PlaceProp(string name, Vector3 pos, float heading, Post p)
	{
		Model m;
		if (!TryLoad(name, out m)) return;
		float z;
		if (!Ground(pos.X, pos.Y, pos.Z + 6f, out z)) { m.MarkAsNoLongerNeeded(); return; }
		pos.Z = z;
		Prop o = World.CreateProp(m, pos, false, true);
		m.MarkAsNoLongerNeeded();
		if (o == null || !o.Exists()) return;
		o.IsPersistent = true;
		o.Heading = heading;
		o.IsPositionFrozen = true;
		p.Props.Add(o);
	}

	private void GuardStance(Ped g, bool clip)
	{
		Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, g, clip ? "WORLD_HUMAN_CLIPBOARD" : "WORLD_HUMAN_GUARD_STAND", 0, true);
	}

	private void Checkpoints(int now, Ped me, float d)
	{
		if (posts.Count == 0) return;
		bool alert = now < alertUntil;
		if (!alert)
		{
			bool hit = false;
			bool aimed = false;
			Vehicle pv = me.IsInVehicle() ? me.CurrentVehicle : null;
			foreach (Post p in posts)
			{
				foreach (Ped g in p.Guards)
				{
					if (g == null || !g.Exists()) continue;
					if (Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, g, me, true)
						|| (pv != null && Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, g, pv, true)))
					{
						hit = true;
						Function.Call(Hash.CLEAR_ENTITY_LAST_DAMAGE_ENTITY, g);
					}
					else if (!g.IsDead && g.Position.DistanceTo(me.Position) < 20f && Function.Call<bool>(Hash.IS_PLAYER_FREE_AIMING_AT_ENTITY, Game.Player.Handle, g))
						aimed = true;
				}
			}
			aimMs = aimed ? aimMs + 250 : 0;
			if (hit || aimMs >= 2500)
			{
				aimMs = 0;
				StartAlert(now, me, hit ? "бойца задели" : "в бойца целились в упор");
			}
		}
		else
		{

			bool far = d > AlertFarR;
			if (now >= alertUntil || far)
			{
				EndAlert(far ? "игрок ушёл дальше " + AlertFarR + " м" : "прошло 3 минуты", me);
				return;
			}
			if (now >= nextRetaskAt)
			{
				nextRetaskAt = now + 2500;
				foreach (Post p in posts)
					foreach (Ped g in p.Guards)
						if (g != null && g.Exists() && !g.IsDead && !Function.Call<bool>(Hash.IS_PED_IN_COMBAT, g, me))
							Function.Call(Hash.TASK_COMBAT_PED, g, me, 0, 16);
			}
		}

		foreach (Post p in posts)
		{
			for (int i = p.Guards.Count - 1; i >= 0; i--)
			{
				Ped g = p.Guards[i];
				if (g == null || !g.Exists()) { p.Guards.RemoveAt(i); continue; }
				if (!g.IsDead) continue;
				if (p.DeadAt == 0) p.DeadAt = now;
				if (now - p.DeadAt > 60000 && !(g.Position.DistanceTo(me.Position) < 40f && OnScreen(g.Position))) { g.Delete(); p.Guards.RemoveAt(i); }
			}
		}
	}

	private void StartAlert(int now, Ped me, string why)
	{
		alertUntil = now + AlertMs;
		nextRetaskAt = now;
		try { gSwat.SetRelationshipBetweenGroups(me.RelationshipGroup, Relationship.Hate, true); } catch { }
		foreach (Post p in posts) ApplyAlertTo(p, me);
		GssiLog.Write("lawless village: ТРЕВОГА блокпостов на 3 минуты (" + why + ")");
		try { GssiNotify.Job("Беспредельное село", "спецназ блокпостов объявил тревогу"); } catch { }
		hintUntil = now + 2500;
	}

	private void ApplyAlertTo(Post p, Ped me)
	{
		foreach (Ped g in p.Guards)
		{
			if (g == null || !g.Exists() || g.IsDead) continue;
			g.BlockPermanentEvents = false;
			Function.Call(Hash.TASK_COMBAT_PED, g, me, 0, 16);
		}
	}

	private void EndAlert(string why, Ped me)
	{
		alertUntil = 0;
		try { gSwat.SetRelationshipBetweenGroups(me.RelationshipGroup, Relationship.Neutral, true); } catch { }
		foreach (Post p in posts)
		{
			int k = 0;
			foreach (Ped g in p.Guards)
			{
				if (g == null || !g.Exists() || g.IsDead) { k++; continue; }
				g.Task.ClearAll();
				g.BlockPermanentEvents = true;
				GuardStance(g, k == 0);
				k++;
			}
		}
		GssiLog.Write("lawless village: тревога окончена (" + why + ")");
	}

	private static float Dist2D(Vector3 a, Vector3 b)
	{
		float dx = a.X - b.X, dy = a.Y - b.Y;
		return (float)Math.Sqrt(dx * dx + dy * dy);
	}

	private static float HeadingTo(Vector3 from, Vector3 to)
	{
		return (float)(Math.Atan2(-(to.X - from.X), to.Y - from.Y) * 180.0 / Math.PI);
	}

	private static bool Ground(float x, float y, float fromZ, out float z)
	{
		var o = new OutputArgument();
		bool ok = Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x, y, fromZ, o, false, false);
		z = ok ? o.GetResult<float>() : 0f;
		return ok && z > -100f;
	}

	private static bool OnScreen(Vector3 p)
	{
		var ox = new OutputArgument();
		var oy = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_SCREEN_COORD_FROM_WORLD_COORD, p.X, p.Y, p.Z, ox, oy)) return false;
		float x = ox.GetResult<float>(), y = oy.GetResult<float>();
		return x > -0.05f && x < 1.05f && y > -0.05f && y < 1.05f;
	}
}
