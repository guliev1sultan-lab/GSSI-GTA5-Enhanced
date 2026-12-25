using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Gangs;

namespace GssiLife;

internal static class BusinessPatrols
{
	private enum Kind { Hired, Gang }

	private sealed class Post
	{
		public Ped Ped;
		public Kind Kind;
		public int Side;
		public int NextAt;
		public bool Meet;
		public int DeadAt;
	}

	private sealed class Reinforce
	{
		public Vehicle Car;
		public readonly List<Ped> Crew = new List<Ped>();
		public int Stage;
		public int StageAt;
	}

	private sealed class Site
	{
		public string Id;
		public string Category;
		public Vector3 Door;
		public readonly List<Vector3>[] Points = { new List<Vector3>(), new List<Vector3>() };
		public bool PointsTried;
		public readonly List<Post> Posts = new List<Post>();
		public int WantGang;
		public int DeadHired, DeadGang;
		public int EventUntil;
		public bool EventLogged;
		public Reinforce R;
		public int NextReinforceAt;
	}

	private const int MaxPerSite = 4;
	private const int MaxTotal = 12;
	private const int MaxCrew = 4;
	private static readonly Dictionary<string, Site> sites = new Dictionary<string, Site>();
	private static readonly Random rnd = new Random();
	private static int nextTick, nextSpawn, nextBrain;

	private static readonly string[] GangIdle = { "WORLD_HUMAN_SMOKING", "WORLD_HUMAN_STAND_IMPATIENT", "WORLD_HUMAN_HANG_OUT_STREET", "WORLD_HUMAN_SMOKING" };
	private static readonly string[] HiredIdle = { "WORLD_HUMAN_GUARD_STAND", "WORLD_HUMAN_STAND_IMPATIENT", "WORLD_HUMAN_GUARD_STAND", "WORLD_HUMAN_SMOKING" };

	internal static void Tick(PlayerState s)
	{
		if (s == null) return;
		try { SiteGuards.PayTick(s); } catch (Exception ex) { GssiLog.Write("biz patrols: pay " + ex.Message); }

		if (!SiteGuards.Enabled) { if (sites.Count > 0) Cleanup(); return; }
		int now = Game.GameTime;
		if (now < nextTick) return;
		nextTick = now + 500;
		try { Step(s, now); }
		catch (Exception ex) { GssiLog.Write("biz patrols: tick " + ex.Message); }
	}

	private static Gang MyGang()
	{
		try
		{
			GangWar gw = GangWar.Current;
			if (gw == null || gw.S == null || !GangLink.Active()) return null;
			string id = gw.S.MyGangId;
			if (string.IsNullOrEmpty(id)) return null;
			Gang g = gw.S.Find(id);
			return g == null || g.Eliminated ? null : g;
		}
		catch { return null; }
	}

	private static bool TerritoryNear(Gang g, Vector3 door)
	{
		try
		{
			if ((GangLink.OwnerAt(door) ?? "") == g.Id) return true;
			for (int i = 0; i < 8; i++)
			{
				double a = i * Math.PI / 4.0;
				Vector3 p = door + new Vector3((float)Math.Cos(a) * 350f, (float)Math.Sin(a) * 350f, 0f);
				if ((GangLink.OwnerAt(p) ?? "") == g.Id) return true;
			}
		}
		catch { }
		return false;
	}

	private static void Step(PlayerState s, int now)
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;
		bool inside = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me) != 0;
		Gang gang = MyGang();
		var seen = new HashSet<string>();
		var spawnable = new List<(Site site, float dist)>();

		foreach (BusinessState b in s.Businesses.Values.Where(x => x.Owned && x.Location >= 0))
		{
			if (SimpleBiz.Is(b.Category)) continue;
			bool hired = SiteGuards.Supported(b.Category) && SiteGuards.Hired(s, b);
			if (!hired && gang == null) continue;
			if (!GangLink.PositionOf(b.Category, b.Location, out Vector3 door) || door == Vector3.Zero) continue;
			float dist = me.Position.DistanceTo(door);
			sites.TryGetValue(b.Id, out Site site);
			bool ev = site != null && now < site.EventUntil;
			float keepR = ev ? 320f : 220f;
			float spawnR = ev ? 300f : (hired ? 200f : 150f);
			if (inside || dist > keepR) continue;
			if (site == null)
			{
				if (dist > spawnR) continue;
				site = new Site { Id = b.Id, Category = b.Category, Door = door, WantGang = rnd.Next(2, 5) };
				sites[b.Id] = site;
			}
			site.Door = door;
			seen.Add(b.Id);
			if (!site.PointsTried) BuildPoints(site, b);

			foreach (Post p in site.Posts.Where(p => (p.Kind == Kind.Hired && !hired) || (p.Kind == Kind.Gang && gang == null)).ToList())
			{
				Remove(p);
				site.Posts.Remove(p);
			}

			foreach (Post p in site.Posts.Where(p => !p.Ped.Exists() || p.Ped.IsDead).ToList())
			{
				if (p.DeadAt == 0)
				{
					p.DeadAt = now;
					if (p.Kind == Kind.Hired) site.DeadHired++; else site.DeadGang++;
				}
				if (now - p.DeadAt > 20000 || !p.Ped.Exists())
				{
					if (p.Ped.Exists()) p.Ped.MarkAsNoLongerNeeded();
					site.Posts.Remove(p);
				}
			}
			if (dist <= spawnR && site.Points[0].Count + site.Points[1].Count > 0) spawnable.Add((site, dist));
		}

		foreach (string id in sites.Keys.ToList())
		{
			if (seen.Contains(id)) continue;
			ClearSite(sites[id]);
			sites.Remove(id);
		}

		if (now >= nextSpawn)
		{
			int total = sites.Values.Sum(x => x.Posts.Count(p => p.DeadAt == 0));
			foreach (var (site, _) in spawnable.OrderBy(x => x.dist))
			{
				if (total >= MaxTotal) break;
				BusinessState b = s.Businesses.TryGetValue(site.Id, out BusinessState bb) ? bb : null;
				bool hired = b != null && SiteGuards.Supported(b.Category) && SiteGuards.Hired(s, b);
				int haveH = site.Posts.Count(p => p.Kind == Kind.Hired) + site.DeadHired;
				int haveG = site.Posts.Count(p => p.Kind == Kind.Gang) + site.DeadGang;
				int wantH = hired ? SiteGuards.Count : 0;
				int wantG = gang != null ? Math.Max(0, Math.Min(site.WantGang, MaxPerSite - wantH)) : 0;
				Kind? k = null;
				if (site.Posts.Count < MaxPerSite)
				{
					if (haveH < wantH) k = Kind.Hired;
					else if (haveG < wantG) k = Kind.Gang;
				}
				if (k == null) continue;
				SpawnPost(site, k.Value, gang);
				nextSpawn = now + 500;
				break;
			}
		}

		if (now >= nextBrain)
		{
			nextBrain = now + 1000;
			foreach (Site site in sites.Values) Brain(site, me, gang, now);
		}
	}

	private static void BuildPoints(Site site, BusinessState b)
	{
		site.PointsTried = true;
		Vector3 door = site.Door;
		float enterHeading = EntranceBook.Heading(b.Category, b.Location);
		Vector3 outward;
		if (!float.IsNaN(enterHeading))
		{
			double r = (enterHeading + 180.0) * Math.PI / 180.0;
			outward = new Vector3((float)-Math.Sin(r), (float)Math.Cos(r), 0f);
		}
		else
		{
			outward = World.GetNextPositionOnStreet(door) - door;
			outward.Z = 0f;
			if (outward.Length() < 0.5f) outward = new Vector3(0f, 1f, 0f);
			outward.Normalize();
		}
		Vector3 side = new Vector3(-outward.Y, outward.X, 0f);
		for (int sd = 0; sd < 2; sd++)
		{
			float sg = sd == 0 ? -1f : 1f;
			foreach (float k in new[] { 3.5f, 6f, 8.5f, 11f })
			{
				foreach (float d in new[] { 2.5f, 5f })
				{
					Vector3 want = door + outward * d + side * (k * sg);
					want = ExteriorData2.AvoidVehicleLane(want, door, side, k * sg);
					if (!Safe(want, door, out Vector3 p)) continue;

					Vector3 chk = ExteriorData2.AvoidVehicleLane(p, door, side, k * sg);
					if (chk.DistanceTo2D(p) > 0.3f) continue;
					if (p.DistanceTo2D(door) < 3f) continue;
					List<Vector3> all = site.Points[0].Concat(site.Points[1]).ToList();
					if (all.Any(q => q.DistanceTo(p) < 1.5f)) continue;
					site.Points[sd].Add(p);
				}
			}
		}

		if (site.Points[0].Count == 0) site.Points[0].AddRange(site.Points[1]);
		if (site.Points[1].Count == 0) site.Points[1].AddRange(site.Points[0]);
		GssiLog.Write("biz patrols: " + site.Id + " door " + door + " h" + (float.IsNaN(enterHeading) ? "?" : enterHeading.ToString("0"))
			+ " points L" + site.Points[0].Count + " R" + site.Points[1].Count);
	}

	private static bool Safe(Vector3 want, Vector3 door, out Vector3 p)
	{
		p = Vector3.Zero;
		OutputArgument o = new OutputArgument();
		foreach (bool pavement in new[] { true, false })
		{
			if (!Function.Call<bool>(Hash.GET_SAFE_COORD_FOR_PED, want.X, want.Y, door.Z + 1.5f, pavement, o, 16)) continue;
			Vector3 c = o.GetResult<Vector3>();
			if (c == Vector3.Zero || c.DistanceTo2D(want) > 4f || Math.Abs(c.Z - door.Z) > 3f) continue;
			p = c;
			return true;
		}
		return false;
	}

	private static void SpawnPost(Site site, Kind kind, Gang gang)
	{
		int sd = site.Posts.Count(p => p.Side == 0) <= site.Posts.Count(p => p.Side == 1) ? 0 : 1;
		List<Vector3> pts = site.Points[sd];
		if (pts.Count == 0) return;
		Vector3 at = pts[rnd.Next(pts.Count)];
		Ped me = Game.Player.Character;
		Ped ped = null;
		string skin;
		if (kind == Kind.Hired)
		{
			skin = "s_m_m_highsec_01";
			Model m = new Model(skin);
			if (!m.Request(1500)) { GssiLog.Write("biz patrols: model fail " + skin); return; }
			ped = World.CreatePed(m, at, rnd.Next(360));
			m.MarkAsNoLongerNeeded();
			if (ped == null || !ped.Exists()) return;
			ped.IsPersistent = true;
			ped.RelationshipGroup = me.RelationshipGroup;
			ped.Weapons.Give(WeaponHash.CarbineRifle, 600, true, true);
			ped.Armor = 100;
			ped.Accuracy = 55;
			Function.Call(Hash.SET_PED_COMBAT_ABILITY, ped, 2);
		}
		else
		{
			if (gang == null) return;
			List<string> rank = Lore.RankSkins(gang.Skins);
			skin = rank.Count > 0 ? rank[rnd.Next(rank.Count)] : "g_m_y_famca_01";
			Model m = ModelCatalog.ToModel(skin);
			if (!m.Request(1500)) { GssiLog.Write("biz patrols: model fail " + skin); return; }
			ped = World.CreatePed(m, at, rnd.Next(360));
			m.MarkAsNoLongerNeeded();
			if (ped == null || !ped.Exists()) return;
			ArmGang(ped, gang);
		}
		Function.Call(Hash.SET_PED_CAN_BE_TARGETTED_BY_PLAYER, ped, Game.Player, false);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 46, true);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 5, true);
		Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 0, false);
		ped.BlockPermanentEvents = false;
		Post post = new Post { Ped = ped, Kind = kind, Side = sd, NextAt = Game.GameTime + rnd.Next(500, 2500) };
		site.Posts.Add(post);
		GssiLog.Write("biz patrols: + " + kind + " " + skin + " at " + site.Id + " " + at);
	}

	private static void ArmGang(Ped ped, Gang gang)
	{
		GangWar gw = GangWar.Current;
		ped.IsPersistent = true;
		if (gw != null)
		{
			gw.Ai.SetupGangPed(ped, gang);

			gw.Ai.Group(gang.Id).SetRelationshipBetweenGroups(Game.Player.Character.RelationshipGroup, Relationship.Respect, true);
		}
		ped.Armor = 50;
	}

	private static void Brain(Site site, Ped me, Gang gang, int now)
	{
		List<Post> alive = site.Posts.Where(p => p.DeadAt == 0 && p.Ped.Exists() && !p.Ped.IsDead).ToList();
		bool reinfAlive = site.R != null && site.R.Stage < 2;
		List<Ped> hostiles = (alive.Count > 0 || reinfAlive || me.Position.DistanceTo(site.Door) < 120f) ? Hostiles(site, me, alive) : new List<Ped>();
		if (hostiles.Count > 0)
		{
			site.EventUntil = now + 30000;
			if (!site.EventLogged)
			{
				site.EventLogged = true;
				GssiLog.Write("biz patrols: attack at " + site.Id + " — " + hostiles.Count + " hostiles, defenders " + alive.Count);
			}
			foreach (Post p in alive)
			{
				if (Function.Call<bool>(Hash.IS_PED_IN_COMBAT, p.Ped, 0)) continue;
				Ped t = hostiles.OrderBy(h => h.Position.DistanceTo(p.Ped.Position)).First();
				Function.Call(Hash.TASK_COMBAT_PED, p.Ped, t, 0, 16);
				p.NextAt = now + 5000;
			}
			if (gang != null && site.R == null && now >= site.NextReinforceAt)
			{
				site.NextReinforceAt = now + 180000;
				if (TerritoryNear(gang, site.Door)) CallReinforce(site, gang);
				else GssiLog.Write("biz patrols: no gang territory near " + site.Id + " — no reinforcement");
			}
		}
		else if (now > site.EventUntil && site.EventLogged)
		{
			site.EventLogged = false;
			GssiLog.Write("biz patrols: attack over at " + site.Id);
			Reputation.OnBusinessDefended(site.Id);
		}
		if (site.R != null) ReinforceTick(site, hostiles, now);

		foreach (Post p in alive)
		{
			Ped ped = p.Ped;
			if (Function.Call<bool>(Hash.IS_PED_IN_COMBAT, ped, 0) || ped.IsRagdoll) { p.NextAt = Math.Max(p.NextAt, now + 4000); continue; }
			if (now < p.NextAt) continue;
			List<Vector3> pts = site.Points[p.Side];
			if (pts.Count == 0) continue;

			if (ped.Position.DistanceTo(site.Door) > 30f)
			{
				Walk(ped, pts[rnd.Next(pts.Count)]);
				p.NextAt = now + 15000;
				continue;
			}
			Post buddy = alive.FirstOrDefault(o => o != p && o.Kind == p.Kind && !Function.Call<bool>(Hash.IS_PED_IN_COMBAT, o.Ped, 0) && o.Ped.Position.DistanceTo(ped.Position) < 14f);
			int r = rnd.Next(100);
			if (p.Meet && buddy != null && buddy.Ped.Position.DistanceTo(ped.Position) < 4f)
			{

				p.Meet = false;
				Face(ped, buddy.Ped);
				Face(buddy.Ped, ped);
				Scenario(ped, "WORLD_HUMAN_HANG_OUT_STREET");
				Scenario(buddy.Ped, "WORLD_HUMAN_HANG_OUT_STREET");
				p.NextAt = now + rnd.Next(14000, 22000);
				buddy.NextAt = p.NextAt;
				buddy.Meet = false;
			}
			else if (r < 15 && buddy != null)
			{

				Vector3 to = buddy.Ped.Position + (ped.Position - buddy.Ped.Position).Normalized * 1.4f;
				Walk(ped, to);
				p.Meet = true;
				buddy.NextAt = Math.Max(buddy.NextAt, now + 9000);
				p.NextAt = now + 7000;
			}
			else if (r < 60)
			{
				p.Meet = false;
				Walk(ped, pts[rnd.Next(pts.Count)]);
				p.NextAt = now + rnd.Next(9000, 15000);
			}
			else
			{
				p.Meet = false;
				string[] set = p.Kind == Kind.Gang ? GangIdle : HiredIdle;
				Scenario(ped, set[rnd.Next(set.Length)]);
				p.NextAt = now + rnd.Next(14000, 25000);
			}
		}
	}

	private static List<Ped> Hostiles(Site site, Ped me, List<Post> alive)
	{
		var res = new List<Ped>();
		var ours = new HashSet<int>(alive.Select(p => p.Ped.Handle));
		if (site.R != null) foreach (Ped c in site.R.Crew) if (c.Exists()) ours.Add(c.Handle);
		foreach (Ped p in World.GetNearbyPeds(site.Door, 90f))
		{
			if (p == null || !p.Exists() || p.IsDead || p.Handle == me.Handle || ours.Contains(p.Handle) || !p.IsHuman) continue;
			int type = Function.Call<int>(Hash.GET_PED_TYPE, p);
			if (type == 6 || type == 27 || type == 29) continue;
			bool hostile = Function.Call<bool>(Hash.IS_PED_IN_COMBAT, p, me);
			if (!hostile) foreach (Post d in alive) if (Function.Call<bool>(Hash.IS_PED_IN_COMBAT, p, d.Ped)) { hostile = true; break; }
			if (!hostile && p.Position.DistanceTo(site.Door) < 50f && p.Weapons.Current.Hash != WeaponHash.Unarmed
				&& Function.Call<int>(Hash.GET_RELATIONSHIP_BETWEEN_PEDS, p, me) == 5)
				hostile = true;
			if (hostile) res.Add(p);
		}
		return res;
	}

	private static void CallReinforce(Site site, Gang gang)
	{
		Ped me = Game.Player.Character;
		int total = sites.Values.Sum(x => x.Posts.Count(p => p.DeadAt == 0)) + sites.Values.Sum(x => x.R?.Crew.Count ?? 0);
		int crew = Math.Min(MaxCrew, MaxTotal + MaxCrew - total);
		if (crew < 2) { GssiLog.Write("biz patrols: reinforcement skipped (limit)"); return; }
		if (!RoadSpot(site.Door, 110f, 170f, out Vector3 pos, out float heading)) { GssiLog.Write("biz patrols: reinforcement no road"); return; }
		string model = gang.Vehicles.Count > 0 ? gang.Vehicles[rnd.Next(gang.Vehicles.Count)] : "baller";
		Model vm = ModelCatalog.ToModel(model);
		if (!vm.IsInCdImage || !vm.Request(2000)) { vm = new Model("baller"); if (!vm.Request(2000)) return; }
		Vehicle car = World.CreateVehicle(vm, pos, heading);
		vm.MarkAsNoLongerNeeded();
		if (car == null || !car.Exists()) { GssiLog.Write("biz patrols: reinforcement car fail"); return; }
		car.IsPersistent = true;
		Function.Call(Hash.SET_VEHICLE_CUSTOM_PRIMARY_COLOUR, car, gang.R, gang.G, gang.B);
		Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, car, 5f);
		var r = new Reinforce { Car = car, Stage = 0, StageAt = Game.GameTime };
		List<string> rank = Lore.RankSkins(gang.Skins);
		int seats = Math.Min(crew, car.PassengerCapacity + 1);
		for (int i = 0; i < seats; i++)
		{
			string skin = rank.Count > 0 ? rank[rnd.Next(rank.Count)] : "g_m_y_famca_01";
			Model m = ModelCatalog.ToModel(skin);
			if (!m.Request(1500)) continue;
			Ped ped = car.CreatePedOnSeat((VehicleSeat)(i - 1), m);
			m.MarkAsNoLongerNeeded();
			if (ped == null || !ped.Exists()) continue;
			ArmGang(ped, gang);
			Function.Call(Hash.SET_PED_CAN_BE_TARGETTED_BY_PLAYER, ped, Game.Player, false);
			Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 46, true);
			r.Crew.Add(ped);
		}
		if (r.Crew.Count == 0 || car.Driver == null || !car.Driver.Exists())
		{
			foreach (Ped c in r.Crew) if (c.Exists()) c.Delete();
			car.Delete();
			GssiLog.Write("biz patrols: reinforcement crew fail");
			return;
		}
		Blip bl = car.AddBlip();
		if (bl != null) { OwnBlip.People(bl); bl.Name = "Подкрепление банды"; }
		GangAi.DriveTo(car.Driver, car, site.Door, 28f, 786468, 10f);
		site.R = r;
		GssiLog.Write("biz patrols: reinforcement " + gang.Id + " " + model + " x" + r.Crew.Count + " -> " + site.Id + " from " + pos);
		try { GangLink.Notify("Банда", "Бойцы «" + gang.Name + "» едут на помощь: " + GangLink.GssiName(site.Category)); } catch { }
	}

	private static void ReinforceTick(Site site, List<Ped> hostiles, int now)
	{
		Reinforce r = site.R;
		r.Crew.RemoveAll(c => !c.Exists());
		bool carOk = r.Car != null && r.Car.Exists() && !r.Car.IsDead;
		if (r.Stage == 0)
		{
			bool there = carOk && r.Car.Position.DistanceTo(site.Door) < 30f;
			if (there || now - r.StageAt > 70000 || !carOk)
			{
				r.Stage = 1;
				r.StageAt = now;
				foreach (Ped c in r.Crew.Where(c => !c.IsDead))
				{
					if (c.IsInVehicle()) GangAi.LeaveCar(c, c.CurrentVehicle);
				}
				GssiLog.Write("biz patrols: reinforcement arrived at " + site.Id + (there ? "" : " (timeout)"));
			}
			return;
		}
		if (r.Stage == 1)
		{
			foreach (Ped c in r.Crew.Where(c => !c.IsDead && !c.IsInVehicle()))
			{
				if (Function.Call<bool>(Hash.IS_PED_IN_COMBAT, c, 0)) continue;
				if (hostiles.Count > 0)
				{
					Ped t = hostiles.OrderBy(h => h.Position.DistanceTo(c.Position)).First();
					Function.Call(Hash.TASK_COMBAT_PED, c, t, 0, 16);
				}
				else if (c.Position.DistanceTo(site.Door) > 25f)
				{
					Walk(c, site.Door);
				}
			}
			bool over = now > site.EventUntil && now - r.StageAt > 20000;
			bool allDead = r.Crew.All(c => c.IsDead);
			if (over || allDead)
			{
				r.Stage = 2;
				Release(r);
				GssiLog.Write("biz patrols: reinforcement leaves " + site.Id);
			}
			return;
		}
		site.R = null;
	}

	private static void Release(Reinforce r)
	{
		if (r.Car != null && r.Car.Exists())
		{
			if (r.Car.AttachedBlip != null && r.Car.AttachedBlip.Exists()) r.Car.AttachedBlip.Delete();
			r.Car.MarkAsNoLongerNeeded();
		}
		foreach (Ped c in r.Crew)
		{
			if (!c.Exists()) continue;
			if (!c.IsDead) Function.Call(Hash.TASK_WANDER_STANDARD, c, 10f, 10);
			c.MarkAsNoLongerNeeded();
		}
		r.Crew.Clear();
	}

	private static bool RoadSpot(Vector3 at, float minR, float maxR, out Vector3 pos, out float heading)
	{
		pos = Vector3.Zero;
		heading = 0f;
		for (int i = 0; i < 20; i++)
		{
			double a = rnd.NextDouble() * Math.PI * 2.0;
			float d = minR + (float)rnd.NextDouble() * (maxR - minR);
			Vector3 v = at + new Vector3((float)Math.Cos(a) * d, (float)Math.Sin(a) * d, 0f);
			OutputArgument op = new OutputArgument(), oh = new OutputArgument();
			if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, v.X, v.Y, v.Z, op, oh, 1, 3f, 0f)) continue;
			Vector3 c = op.GetResult<Vector3>();
			if (c.DistanceTo(at) < minR * 0.6f || Math.Abs(c.Z - at.Z) > 30f) continue;
			if (i < 14 && Function.Call<bool>(Hash.IS_SPHERE_VISIBLE, c.X, c.Y, c.Z, 2f)) continue;
			if (World.GetNearbyVehicles(c, 6f).Length > 0) continue;
			pos = c + new Vector3(0f, 0f, 0.5f);
			heading = oh.GetResult<float>();
			return true;
		}
		return false;
	}

	private static void Walk(Ped ped, Vector3 to)
	{
		Function.Call(Hash.CLEAR_PED_TASKS, ped);
		Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, ped, to.X, to.Y, to.Z, 1.0f, 20000, 0.5f, 0, 40000f);
	}

	private static void Scenario(Ped ped, string name)
	{
		Function.Call(Hash.CLEAR_PED_TASKS, ped);
		Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, ped, name, 0, true);
	}

	private static void Face(Ped ped, Ped other)
	{
		Vector3 d = other.Position - ped.Position;
		ped.Heading = (float)(Math.Atan2(-d.X, d.Y) * 180.0 / Math.PI);
	}

	private static void Remove(Post p)
	{
		if (p.Ped != null && p.Ped.Exists()) p.Ped.Delete();
	}

	private static void ClearSite(Site site)
	{
		foreach (Post p in site.Posts) Remove(p);
		site.Posts.Clear();
		if (site.R != null)
		{
			foreach (Ped c in site.R.Crew) if (c.Exists()) c.Delete();
			if (site.R.Car != null && site.R.Car.Exists()) site.R.Car.Delete();
			site.R = null;
		}
		GssiLog.Write("biz patrols: cleared " + site.Id);
	}

	internal static Ped GuardFor(string bizId, Vector3 near, HashSet<int> busy)
	{
		if (!sites.TryGetValue(bizId, out Site site)) return null;
		Post best = null;
		float bestScore = float.MaxValue;
		foreach (Post p in site.Posts)
		{
			if (p.DeadAt != 0 || p.Ped == null || !p.Ped.Exists() || p.Ped.IsDead || p.Ped.IsRagdoll) continue;
			if (busy != null && busy.Contains(p.Ped.Handle)) continue;
			if (Function.Call<bool>(Hash.IS_PED_IN_COMBAT, p.Ped, 0)) continue;
			float score = p.Ped.Position.DistanceTo(near) + (p.Kind == Kind.Hired ? 0f : 40f);
			if (score < bestScore) { bestScore = score; best = p; }
		}
		if (best == null) return null;
		best.NextAt = Math.Max(best.NextAt, Game.GameTime + 15000);
		return best.Ped;
	}

	internal static void HoldGuard(string bizId, int handle, int ms)
	{
		if (!sites.TryGetValue(bizId, out Site site)) return;
		foreach (Post p in site.Posts)
			if (p.Ped != null && p.Ped.Exists() && p.Ped.Handle == handle) p.NextAt = Math.Max(p.NextAt, Game.GameTime + ms);
	}

	internal static void Cleanup()
	{
		foreach (Site s in sites.Values)
		{
			foreach (Post p in s.Posts) Remove(p);
			if (s.R != null)
			{
				foreach (Ped c in s.R.Crew) if (c.Exists()) c.Delete();
				if (s.R.Car != null && s.R.Car.Exists()) s.R.Car.Delete();
			}
		}
		sites.Clear();
	}
}
