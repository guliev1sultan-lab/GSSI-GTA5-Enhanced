using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class IslandFreeRoam
{
	private enum K { Cash, Weed, Coke, Gold, Painting, Safe, Prize }

	private sealed class Def { public string Name; public int W; public long V; public int Ms; public string Model; }

	private static readonly Def[] Defs =
	{
		new Def { Name = "Наличные",      W = 25, V = 90000,  Ms = 4000, Model = "h4_prop_h4_cash_stack_01a" },
		new Def { Name = "Травка",        W = 50, V = 130000, Ms = 4000, Model = "h4_prop_h4_weed_stack_01a" },
		new Def { Name = "Кокаин",        W = 50, V = 210000, Ms = 4000, Model = "h4_prop_h4_coke_stack_01a" },
		new Def { Name = "Золото",        W = 67, V = 330000, Ms = 5000, Model = "h4_prop_h4_gold_stack_01a" },
		new Def { Name = "Картина",       W = 50, V = 190000, Ms = 7000, Model = null },
		new Def { Name = "Сейф Эль Рубио", W = 34, V = 700000, Ms = 9000, Model = null },

		new Def { Name = "Главный приз Эль Рубио (пантера)", W = 1, V = 1900000, Ms = 10000, Model = "h4_prop_h4_art_pant_01a" },
	};

	private sealed class Spot
	{
		public string Id, Zone, Model;
		public K Kind;
		public Vector3 Pos;
		public float Rot;
		public Prop P;
		public long Until;
		public bool BadModel;
		public bool Decor;
	}

	private sealed class Post
	{
		public Vector3 Pos;
		public float H;
		public Vector3[] Walk;
		public bool Out = true;
		public int Gun;
		public GuardRef G;
		public int DeadAt;
	}

	private sealed class GuardRef
	{
		public Ped P;
		public Post Post;
		public float Susp;
		public bool Hostile, Hold, Counted;
		public Blip B;
	}

	private const int Cap = 100;
	private const long DayMs = 2880000L;
	private const long RespawnMs = 2 * DayMs;
	private const long PrizeRespawnMs = 6 * DayMs;
	private static long RespawnFor(Spot s) => s.Kind == K.Prize ? PrizeRespawnMs : RespawnMs;
	private const float LootNear = 170f, LootFar = 270f, GuardNear = 150f, GuardFar = 300f, CashOutDist = 2000f;
	private static readonly Vector3 Center = new Vector3(4950f, -5150f, 0f);

	private static readonly List<Spot> spots = new List<Spot>();
	private static readonly List<Post> posts = new List<Post>();
	private static readonly List<GuardRef> guards = new List<GuardRef>();
	private static readonly List<(Ped ped, int t)> bodies = new List<(Ped, int)>();
	private static readonly Random rnd = new Random();
	private static bool built;
	private static PlayerState st;
	private static Action saveFn;

	private static long clock, lastSavedClock;
	private static int lastNow, clockSaveAt, saveAt;
	private static bool loaded, dirty;
	private static int bagW;
	private static long bagV;
	private static int seenSurrender;
	private static bool wasDead;

	private static Spot act;
	private static int actStart, actUntil;
	private static Vector3 actPos;

	private static bool alarm, relMade;

	private static GuardRef spotter;
	private static int spotUntil, spotHintAt, spotGraceUntil;
	private static Ped spotBody;
	private const int SpotDelay = 3000;
	private static RelationshipGroup rel;
	private static int alarmAt, nextWave, waveNo, calmAt, noiseAt, thinkAt, spawnAt, hintAt, susHintAt, logAt, bodyAt;
	private static int reinfLeft;
	private static bool active;

	internal static bool AlarmOn => alarm;
	internal static bool Busy => act != null;

	internal static void Tick(PlayerState state, Action save)
	{
		try { Run(state, save); }
		catch (Exception ex)
		{
			GssiLog.Write("island theft: ошибка " + ex.Message);
			try { Release("ошибка"); } catch { }
		}
	}

	internal static void Cleanup()
	{
		try
		{
			SaveClock(true);
			Release("выгрузка");
		}
		catch { }
	}

	private static void Run(PlayerState state, Action save)
	{
		if (state == null) return;
		st = state;
		saveFn = save;
		Build();
		Load();
		int now = Game.GameTime;
		Advance(now);
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;

		if (me.IsDead)
		{
			if (!wasDead)
			{
				wasDead = true;
				if (bagV > 0) { GssiLog.Write("island theft: игрок погиб — сумка потеряна ($" + bagV + ")"); Notification.PostTicker("~r~Сумка потеряна:~s~ вас вывели из строя вместе с добычей.", true); }
				ClearBag();
				Release("игрок погиб");
			}
			return;
		}
		wasDead = false;

		int sur = JailScript.LastSurrenderAt;
		if (sur != 0 && sur != seenSurrender)
		{
			seenSurrender = sur;
			if (bagV > 0) { GssiLog.Write("island theft: сдача полиции — сумка сгорела ($" + bagV + ")"); Notification.PostTicker("~r~Сумка потеряна:~s~ вы сдались полиции вместе с добычей.", true); }
			ClearBag();
		}
		if (JailScript.Active) return;

		Vector3 pos = me.Position;
		float dc = Flat(pos, Center);
		CashOut(dc);

		bool heistCayo = Heists.HeistRun.Active;
		if (heistCayo || !IslandLink.IsOn || dc > 3700f)
		{
			if (active) Release(heistCayo ? "идёт ограбление" : "далеко от острова");
			return;
		}
		if (!active)
		{
			active = true;
			GssiLog.Write("island theft: свободная кража включена (мест " + spots.Count + ", постов " + posts.Count + ", в сумке " + bagW + "/" + Cap + ")");
		}

		TickSpots(me, pos, now);
		TickPosts(me, pos, now);
		TickAction(me, now);
		if (act == null) TickInteract(me, pos);
		if (now >= thinkAt) { thinkAt = now + 250; TickGuards(me, pos, now); }
		TickAlarm(me, pos, now);
		DrawBag();
		if (now >= logAt)
		{
			logAt = now + 60000;
			int g = guards.Count(x => x.P != null && x.P.Exists() && !x.P.IsDead);
			int p = spots.Count(x => x.P != null);
			GssiLog.Write("island theft: охранников " + g + ", добычи рядом " + p + ", сумка " + bagW + "/" + Cap + " $" + bagV + (alarm ? ", ТРЕВОГА" : ""));
		}
	}

	private static string D(string k) => st.Data.TryGetValue(k, out string v) ? v : null;
	private static long L(string k) { long.TryParse(D(k), NumberStyles.Integer, CultureInfo.InvariantCulture, out long r); return r; }
	private static void SetL(string k, long v) => st.Data[k] = v.ToString(CultureInfo.InvariantCulture);

	private static void Load()
	{
		if (loaded) return;
		loaded = true;
		clock = L("island.loot.clock");
		lastSavedClock = clock;
		bagW = (int)L("island.loot.bagw");
		bagV = L("island.loot.bagv");
		foreach (Spot s in spots) s.Until = L("island.loot.t." + s.Id);
		GssiLog.Write("island theft: загружено, часы " + clock / 60000 + " мин, сумка " + bagW + "/" + Cap + " $" + bagV);
	}

	private static void Advance(int now)
	{
		int dt = lastNow == 0 ? 0 : now - lastNow;
		lastNow = now;
		if (dt < 0 || dt > 1000) dt = dt < 0 ? 0 : 1000;
		clock += dt;
		SaveClock(false);

		if (dirty && now >= saveAt) { dirty = false; Persist(); }
	}

	private static void SaveClock(bool force)
	{
		if (st == null || !loaded) return;
		int now = Game.GameTime;
		if (!force && now < clockSaveAt) return;
		clockSaveAt = now + 5000;
		if (clock == lastSavedClock) return;
		lastSavedClock = clock;
		SetL("island.loot.clock", clock);
	}

	private static void Persist()
	{
		try { saveFn?.Invoke(); } catch (Exception ex) { GssiLog.Write("island theft: save " + ex.Message); }
		try { BusinessBank.RequestGameSave(); } catch { }
	}

	private static void Changed()
	{
		SetL("island.loot.clock", clock);
		lastSavedClock = clock;
		SetL("island.loot.bagw", bagW);
		SetL("island.loot.bagv", bagV);
		dirty = true;
		saveAt = Game.GameTime + 300;
	}

	private static void ClearBag()
	{
		bagW = 0;
		bagV = 0;
		if (st != null && loaded) Changed();
	}

	private static void CashOut(float dc)
	{
		if (bagV <= 0 || alarm || dc < CashOutDist) return;
		long v = bagV;
		int w = bagW;
		ClearBag();
		GssiEconomy.Money += v;
		SetL("island.loot.total", L("island.loot.total") + v);
		Changed();
		GssiLog.Write("island theft: добыча вывезена, $" + v + " (вес " + w + ") на личный счёт");
		GssiNotify.Job("Кайо-Перико", "добыча продана +$" + v.ToString("N0", CultureInfo.InvariantCulture));
		Audio.PlaySoundFrontend("PICKUP_DEFAULT", "HUD_FRONTEND_STANDARD_PICKUPS_SOUNDSET");
	}

	private static float Flat(Vector3 a, Vector3 b)
	{
		float dx = a.X - b.X, dy = a.Y - b.Y;
		return (float)Math.Sqrt(dx * dx + dy * dy);
	}

	private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

	private static void Build()
	{
		if (built) return;
		built = true;

		float[,] sp =
		{
			{ 4447.822f, -4442.135f, 7.175f }, { 4448.821f, -4444.858f, 7.182f }, { 4435.688f, -4446.595f, 4.25f }, { 4438.332f, -4445.811f, 4.267f },
			{ 4506.064f, -4555.47f, 4.095f }, { 4503.678f, -4556.323f, 4.096f }, { 5064.635f, -4589.759f, 2.801f }, { 5067.557f, -4590.849f, 2.795f },
			{ 5092.602f, -4680.137f, 2.35f }, { 5093.195f, -4683.354f, 2.35f }, { 5091.02f, -4685.678f, 2.351f }, { 5136.102f, -4613.863f, 2.401f },
			{ 5131.834f, -4612.648f, 2.404f }, { 5329.472f, -5272.372f, 33.13f }, { 5328.096f, -5270.587f, 33.129f }, { 5196.664f, -5133.933f, 3.284f },
			{ 5196.121f, -5136.333f, 3.285f }, { 5000.313f, -5163.344f, 2.697f }, { 5001.3f, -5165.434f, 2.697f }, { 4959.845f, -5107.064f, 2.911f },
			{ 4962.675f, -5106.771f, 2.913f }, { 4963.856f, -5109.32f, 2.912f }, { 4926.316f, -5244.514f, 2.461f }, { 4924.385f, -5245.882f, 2.461f },
		};
		float[] rot = { 290.198f, 290.198f, 111.998f, 290.198f, 200.998f, 200.998f, 339.798f, 339.798f, 345.398f, 254.796f, 163.396f, 255.996f, 77.396f, 127.995f, 127.995f, 256.996f, 256.996f, 294.994f, 294.994f, 66.394f, 335.594f, 245.593f, 213.194f, 213.194f };
		int[] kind = { 0, 1, 2, 0, 1, 0, 2, 1, 0, 1, 2, 3, 0, 1, 2, 0, 1, 3, 2, 0, 1, 2, 3, 1 };
		for (int i = 0; i < 24; i++)
			spots.Add(new Spot { Id = "s" + i, Kind = (K)kind[i], Model = Defs[kind[i]].Model, Pos = V(sp[i, 0], sp[i, 1], sp[i, 2]), Rot = rot[i], Zone = ZoneOf(sp[i, 0], sp[i, 1]) });

		float[,] pr =
		{
			{ 5081.753f, -5754.63f, 15.764f }, { 5082.945f, -5758.447f, 15.765f }, { 5029.346f, -5733.933f, 17.81f }, { 5029.777f, -5737.731f, 17.808f },
			{ 5012.031f, -5788.325f, 17.773f }, { 5006.233f, -5785.789f, 17.771f }, { 4998.106f, -5752.379f, 14.783f }, { 5003.947f, -5748.77f, 14.787f },
		};
		float[] pRot = { 325.8f, 142.2f, 316.599f, 139.799f, 214.599f, 36.199f, 147.398f, 328.199f };
		int[] pKind = { 3, 2, 0, 1, 3, 2, 3, 3 };
		for (int i = 0; i < 8; i++)
			spots.Add(new Spot { Id = "p" + i, Kind = (K)pKind[i], Model = Defs[pKind[i]].Model, Pos = V(pr[i, 0], pr[i, 1], pr[i, 2]), Rot = pRot[i], Zone = "особняк Эль Рубио" });

		float[,] pa =
		{
			{ 5081.14f, -5758.794f, 15.981f }, { 5027.032f, -5738.977f, 18.027f }, { 5008.773f, -5783.208f, 17.99f }, { 5014.587f, -5751.069f, 29.006f },
			{ 5004.83f, -5755.521f, 29.006f }, { 4995.553f, -5748.032f, 15.002f }, { 4997.112f, -5745.52f, 15.001f },
		};
		float[] aRot = { -126.8f, -131.7f, 33.5f, -31.83f, 148.17f, 58.17f, 58.17f };
		for (int i = 0; i < 7; i++)
			spots.Add(new Spot { Id = "a" + i, Kind = K.Painting, Model = "h4_prop_h4_painting_01" + (char)('a' + i), Pos = V(pa[i, 0], pa[i, 1], pa[i, 2]), Rot = aRot[i], Zone = "особняк Эль Рубио" });

		spots.Add(new Spot { Id = "safe", Kind = K.Safe, Model = null, Pos = V(5011.31f, -5757.68f, 14.488f), Rot = 0f, Zone = "особняк Эль Рубио" });

		spots.Add(new Spot { Id = "vglass", Kind = K.Prize, Model = "h4_prop_h4_glass_disp_01a", Pos = V(5006.323f, -5756.833f, 14.4936f), Rot = 148.17f, Zone = "подвал-хранилище", Decor = true });
		spots.Add(new Spot { Id = "prize", Kind = K.Prize, Model = "h4_prop_h4_art_pant_01a", Pos = V(5006.3f, -5756.835f, 15.45f), Rot = 148.17f, Zone = "подвал-хранилище" });

		BuildPosts();
		GssiLog.Write("island theft: данные собраны — мест добычи " + spots.Count + ", постов охраны " + posts.Count);
	}

	private static string ZoneOf(float x, float y)
	{
		if (y > -4620f && x < 4700f) return "аэродром";
		if (y > -4720f) return "северные доки";
		if (x > 5280f) return "восточные склады";
		if (y > -5130f) return "порты у казарм";
		return "южные склады";
	}

	private static void BuildPosts()
	{
		var groups = new List<List<Spot>>();
		foreach (Spot s in spots.Where(x => x.Id[0] == 's'))
		{
			var g = groups.FirstOrDefault(l => Flat(l[0].Pos, s.Pos) < 16f);
			if (g == null) groups.Add(new List<Spot> { s });
			else g.Add(s);
		}
		foreach (var g in groups)
		{
			Vector3[] walk = g.Select(x => x.Pos + V(1.8f, 1.8f, 0f)).ToArray();
			posts.Add(new Post { Pos = walk[0], H = rnd.Next(360), Walk = walk.Length > 1 ? walk : null, Gun = posts.Count });
			if (g.Count >= 3) posts.Add(new Post { Pos = walk[walk.Length - 1], H = rnd.Next(360), Walk = walk.Reverse().ToArray(), Gun = posts.Count });
		}

		posts.Add(new Post { Pos = V(4961.5f, -4835f, 5.6f), H = 0f, Walk = new[] { V(4961.5f, -4835f, 5.6f), V(4961.5f, -4824f, 5.6f) }, Gun = posts.Count });
		posts.Add(new Post { Pos = V(5003.5f, -4934f, 9.4f), H = 200f, Walk = new[] { V(5003.5f, -4934f, 9.4f), V(5008f, -4925f, 9.4f) }, Gun = posts.Count });

		V3Post(5084.5f, -5756f, 15.8f, 90f);
		V3Post(5031f, -5736f, 17.8f, 270f);
		V3Post(5010f, -5787f, 17.8f, 0f);
		V3Post(5001f, -5750.5f, 14.8f, 180f);
		V3Post(5008f, -5754f, 14.5f, 30f);
		V3Post(5011f, -5746f, 14.8f, 200f);
		V3Post(5011f, -5750f, 29.0f, 90f);
	}

	private static void V3Post(float x, float y, float z, float h) => posts.Add(new Post { Pos = V(x, y, z), H = h, Out = false, Gun = posts.Count });

	private static bool Taken(Spot s) => clock < s.Until;

	private static bool Mine(Vector3 p) => (IslandMansion.Owned && Flat(p, IslandMansion.Centre) < 140f) || MyDistrict(p);

	private static string Whose(Vector3 p)
	{
		try { string n = GSSI.Gangs.IslandGangs.OwnerName(p); return string.IsNullOrEmpty(n) ? "" : " у «" + n + "»"; } catch { return ""; }
	}

	private static bool MyDistrict(Vector3 p)
	{
		try { return GSSI.Gangs.IslandGangs.OwnedByPlayer(p); } catch { return false; }
	}

	private static void TickSpots(Ped me, Vector3 pos, int now)
	{
		foreach (Spot s in spots)
		{
			float d = pos.DistanceTo(s.Pos);
			if (s.Model == null) continue;
			bool want = !Taken(s) && d < LootNear && !s.BadModel;
			if (s.P != null && (!s.P.Exists() || Taken(s) || d > LootFar))
			{
				if (s.P.Exists()) s.P.Delete();
				s.P = null;
			}
			if (want && s.P == null && d > 4f && now >= spawnAt)
			{
				Model m = new Model(s.Model);
				if (!m.IsInCdImage) { s.BadModel = true; GssiLog.Write("island theft: нет модели " + s.Model); continue; }
				if (!m.IsLoaded) { Function.Call(Hash.REQUEST_MODEL, m.Hash); continue; }
				Prop o = World.CreatePropNoOffset(m, s.Pos, new Vector3(0f, 0f, s.Rot), false);
				m.MarkAsNoLongerNeeded();
				if (o != null && o.Exists()) { o.IsPositionFrozen = true; o.LodDistance = 3000; s.P = o; }
				spawnAt = now + 60;
			}
		}
	}

	private static void TickInteract(Ped me, Vector3 pos)
	{
		if (me.IsInVehicle() || me.IsRagdoll) return;
		Spot best = null;
		float bd = 1.8f;
		foreach (Spot s in spots)
		{
			if (Taken(s) || s.Decor) continue;
			if (s.Kind == K.Safe && IslandMansion.Owned) continue;
			float d = pos.DistanceTo(s.Pos);

			if ((s.Kind == K.Safe || s.Kind == K.Painting || s.Kind == K.Prize) && Math.Abs(pos.Z - s.Pos.Z) < 1.5f) d = new Vector2(pos.X - s.Pos.X, pos.Y - s.Pos.Y).Length();

			if (d < bd) { bd = d; best = s; }
		}
		if (best == null) return;
		Def df = Defs[(int)best.Kind];
		if (Mine(best.Pos))
		{
			GssiHint.Frame("~INPUT_CONTEXT~ — забрать своё: " + df.Name + " (~g~+$" + df.V.ToString("N0", CultureInfo.InvariantCulture) + "~s~ сразу на счёт)", false);
			if (Game.IsControlJustPressed(GTA.Control.Context)) StartAct(me, best, df);
			return;
		}
		if (bagW + df.W > Cap)
		{
			GssiHint.Frame("Не влезает: " + df.Name + " (вес " + df.W + "). Сумка " + bagW + "/" + Cap + " — увезите добычу с острова.", false);
			return;
		}
		GssiHint.Frame("~INPUT_CONTEXT~ — " + (best.Kind == K.Safe ? "вскрыть сейф" : "украсть") + Whose(best.Pos) + ": " + df.Name + " (~g~$" + df.V.ToString("N0", CultureInfo.InvariantCulture) + "~s~, вес " + df.W + ", сумка " + bagW + "/" + Cap + ")");
		if (Game.IsControlJustPressed(GTA.Control.Context)) StartAct(me, best, df);
	}

	private static void StartAct(Ped me, Spot s, Def df)
	{
		act = s;
		actPos = me.Position;
		actStart = Game.GameTime;
		actUntil = actStart + df.Ms;
		if (s.Kind == K.Safe) Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, me, "WORLD_HUMAN_WELDING", 0, true);
		else
		{
			me.Task.TurnTo(s.Pos, 600);
			if (RequestDict("anim@heists@ornate_bank@grab_cash")) me.Task.PlayAnimation("anim@heists@ornate_bank@grab_cash", "grab", 4f, -4f, df.Ms, AnimationFlags.Loop, 0f);
		}
		GssiLog.Write("island theft: начато " + s.Id + " (" + df.Name + ", " + s.Zone + ")");
	}

	private static bool RequestDict(string d)
	{
		Function.Call(Hash.REQUEST_ANIM_DICT, d);
		int until = Game.GameTime + 1500;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, d) && Game.GameTime < until) Script.Yield();
		return Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, d);
	}

	private static void TickAction(Ped me, int now)
	{
		if (act == null) return;
		Def df = Defs[(int)act.Kind];
		if (me.Position.DistanceTo(actPos) > 2.5f || me.IsRagdoll || me.IsInVehicle() || me.IsDead)
		{
			act = null;
			me.Task.ClearAll();
			Screen.ShowSubtitle("Прервано — подойдите ещё раз.", 2500);
			return;
		}
		int left = actUntil - now;
		int pct = Math.Min(100, Math.Max(0, 100 - left * 100 / Math.Max(1, actUntil - actStart)));
		Screen.ShowSubtitle((act.Kind == K.Safe ? "Вскрытие сейфа" : act.Kind == K.Prize ? "Главный приз" : "Добыча: " + df.Name) + "… " + pct + "%", 100);
		if (left > 0) return;
		Spot s = act;
		act = null;
		me.Task.ClearAll();
		if (Taken(s)) return;
		if (Mine(s.Pos))
		{
			s.Until = clock + RespawnFor(s);
			SetL("island.loot.t." + s.Id, s.Until);
			if (s.P != null && s.P.Exists()) s.P.Delete();
			s.P = null;
			GssiEconomy.Money += df.V;
			SetL("island.loot.total", L("island.loot.total") + df.V);
			Changed();
			Audio.PlaySoundFrontend("PICKUP_DEFAULT", "HUD_FRONTEND_STANDARD_PICKUPS_SOUNDSET");
			GssiNotify.Job("Кайо-Перико", "своё: " + df.Name + " +$" + df.V.ToString("N0", CultureInfo.InvariantCulture));
			GssiLog.Write("island theft: своё из особняка " + s.Id + " " + df.Name + " $" + df.V + " на личный счёт");
			return;
		}
		bagW += df.W;
		bagV += df.V;
		s.Until = clock + RespawnFor(s);
		SetL("island.loot.t." + s.Id, s.Until);
		if (s.P != null && s.P.Exists()) s.P.Delete();
		s.P = null;
		Changed();
		Audio.PlaySoundFrontend("PICKUP_DEFAULT", "HUD_FRONTEND_STANDARD_PICKUPS_SOUNDSET");
		GssiNotify.Job("Кайо-Перико", "в сумке " + df.Name + ", " + bagW + "/" + Cap + " · $" + bagV.ToString("N0", CultureInfo.InvariantCulture) + ". Деньги — когда уйдёте с острова");
		GssiLog.Write("island theft: взято " + s.Id + " " + df.Name + " $" + df.V + ", сумка " + bagW + "/" + Cap + " $" + bagV + ", вернётся через " + RespawnFor(s) / 60000 + " мин игрового времени");
	}

	private static void DrawBag()
	{
		if (bagW <= 0) return;
		string t = "Сумка " + bagW + "/" + Cap + "  $" + bagV.ToString("N0", CultureInfo.InvariantCulture) + (alarm ? "  ТРЕВОГА" : "");
		Function.Call(Hash.SET_TEXT_FONT, 0);
		Function.Call(Hash.SET_TEXT_SCALE, 0.0f, 0.38f);
		if (alarm) Function.Call(Hash.SET_TEXT_COLOUR, 255, 80, 80, 255); else Function.Call(Hash.SET_TEXT_COLOUR, 242, 179, 76, 255);
		Function.Call(Hash.SET_TEXT_OUTLINE);
		Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, "STRING");
		Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, t);
		Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT, 0.015f, 0.66f, 0);
	}

	private static void MakeRel()
	{
		if (relMade) return;
		relMade = true;
		rel = World.AddRelationshipGroup("GSSI_ISLAND_THIEF_GUARDS");
		rel.SetRelationshipBetweenGroups(Game.Player.Character.RelationshipGroup, Relationship.Neutral, true);
	}

	private static void TickPosts(Ped me, Vector3 pos, int now)
	{
		foreach (GuardRef g in guards.ToList())
		{
			if (g.P == null || !g.P.Exists()) { RemoveGuard(g); continue; }
			if (g.Hold && Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, g.P)) { g.P.IsPositionFrozen = false; g.Hold = false; }
			else if (g.Hold) Function.Call(Hash.REQUEST_COLLISION_AT_COORD, g.P.Position.X, g.P.Position.Y, g.P.Position.Z);

			if (!alarm && !g.P.IsDead && g.Post != null && pos.DistanceTo(g.P.Position) > GuardFar)
			{
				g.P.Delete();
				g.Post.G = null;
				RemoveGuard(g);
			}
		}
		if (now < spawnAt) return;
		foreach (Post p in posts)
		{
			if (p.G != null) continue;
			if (p.DeadAt > 0 && now < p.DeadAt) continue;
			if (Mine(p.Pos)) continue;
			float d = pos.DistanceTo(p.Pos);
			if (d > GuardNear || d < 25f) continue;
			if (SpawnGuard(p, now)) { spawnAt = now + 150; break; }
		}
	}

	private static bool SpawnGuard(Post p, int now)
	{
		MakeRel();
		string[] names = { "g_m_m_cartelguards_01", "g_m_m_cartelguards_02" };
		Model m = new Model(names[p.Gun % 2]);
		if (!m.IsInCdImage) m = new Model("s_m_m_security_01");
		if (!m.IsLoaded) { Function.Call(Hash.REQUEST_MODEL, m.Hash); return false; }
		Vector3 at = p.Pos;
		if (p.Out)
		{
			float z = World.GetGroundHeight(at + V(0, 0, 4f));
			if (z > 0f) at.Z = z;
		}
		Ped ped = World.CreatePed(m, at, p.H);
		m.MarkAsNoLongerNeeded();
		if (ped == null || !ped.Exists()) return false;
		var g = new GuardRef { Post = p, P = ped };
		SetupGuard(g, alarm);
		p.G = g;
		guards.Add(g);
		if (p.Walk != null && p.Walk.Length > 1)
		{
			TaskSequence seq = new TaskSequence();
			foreach (Vector3 w in p.Walk) { seq.AddTask.GoTo(w); seq.AddTask.Wait(rnd.Next(2500, 6000)); }
			seq.Close(true);
			if (!alarm) ped.Task.PerformSequence(seq);
			seq.Dispose();
		}
		else if (!alarm) Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, ped, "WORLD_HUMAN_GUARD_STAND", 0, true);
		if (!Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, ped))
		{
			ped.IsPositionFrozen = true;
			g.Hold = true;
		}
		return true;
	}

	private static void SetupGuard(GuardRef g, bool hostile)
	{
		Ped ped = g.P;
		ped.IsPersistent = true;
		ped.RelationshipGroup = rel;
		ped.Armor = 40;
		ped.Accuracy = 25;
		ped.MaxHealth = 220;
		ped.Health = 220;
		ped.CanSwitchWeapons = true;
		WeaponHash w = g.Post != null && g.Post.Gun % 3 == 0 ? WeaponHash.Pistol : g.Post != null && g.Post.Gun % 3 == 1 ? WeaponHash.CarbineRifle : WeaponHash.MicroSMG;
		ped.Weapons.Give(w, 500, false, false);
		Function.Call(Hash.SET_PED_COMBAT_ABILITY, ped, 1);
		Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 0, false);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 46, true);
		ped.BlockPermanentEvents = !hostile;
		g.Hostile = hostile;
		if (hostile) MakeHostile(g);
	}

	private static void MakeHostile(GuardRef g)
	{
		Ped ped = g.P;
		if (ped == null || !ped.Exists() || ped.IsDead) return;
		g.Hostile = true;
		ped.BlockPermanentEvents = false;
		ped.Task.ClearAll();
		if (ped.Weapons.BestWeapon != null) ped.Weapons.Select(ped.Weapons.BestWeapon, true);
		Function.Call(Hash.TASK_COMBAT_HATED_TARGETS_AROUND_PED, ped, 250f, 0);
		if (g.B == null || !g.B.Exists())
		{
			g.B = ped.AddBlip();
			g.B.Color = BlipColor.Red;
			g.B.Scale = 0.6f;
		}
	}

	private static void RemoveGuard(GuardRef g)
	{
		guards.Remove(g);
		if (g.B != null && g.B.Exists()) g.B.Delete();
		if (g.Post != null && g.Post.G == g) g.Post.G = null;
	}

	private static void TickGuards(Ped me, Vector3 pos, int now)
	{
		if (guards.Count == 0) return;
		bool night = Function.Call<int>(Hash.GET_CLOCK_HOURS) is int h && (h >= 22 || h < 5);
		float speed = me.Velocity.Length();
		bool stealth = Function.Call<bool>(Hash.GET_PED_STEALTH_MOVEMENT, me);

		float range = 14f;
		if (me.IsInVehicle()) range = 22f;
		else if (stealth) range = 8f;
		else if (speed < 0.6f) range = 11f;
		else if (speed > 4.5f) range = 17f;
		if (me.IsAiming || me.IsShooting) range *= 1.5f;
		if (night) range *= 0.7f;
		if (!alarm && spotter != null && TickSpot(me, now)) return;
		float maxSus = 0f;
		foreach (GuardRef g in guards.ToList())
		{
			Ped gp = g.P;
			if (gp == null || !gp.Exists()) continue;
			if (gp.IsDead)
			{
				if (g.Counted) continue;
				g.Counted = true;
				if (g.Post != null) { g.Post.DeadAt = now + 600000; g.Post.G = null; }
				if (g.B != null && g.B.Exists()) g.B.Delete();
				if (gp != spotBody) bodies.Add((gp, now));
				if (!alarm && now > spotGraceUntil && gp != spotBody && gp.HasBeenDamagedBy(me) && Witnessed(gp, me)) RaiseAlarm("убийство на глазах");
				continue;
			}

			if (g.B == null || !g.B.Exists())
			{
				g.B = gp.AddBlip();
				g.B.Color = BlipColor.Red;
				g.B.Scale = 0.6f;
				g.B.IsShortRange = true;
				g.B.Name = "Охранник";
				Function.Call(Hash.SET_BLIP_SHOW_CONE, g.B.Handle, true, 0);

				Function.Call(Hash.SET_PED_SEEING_RANGE, gp.Handle, 14f);
				Function.Call(Hash.SET_PED_VISUAL_FIELD_MIN_ANGLE, gp.Handle, -35f);
				Function.Call(Hash.SET_PED_VISUAL_FIELD_MAX_ANGLE, gp.Handle, 35f);
				Function.Call(Hash.SET_PED_VISUAL_FIELD_PERIPHERAL_RANGE, gp.Handle, 3f);
			}
			if (alarm) continue;
			if (gp.HasBeenDamagedBy(me) && g != spotter) { RaiseAlarm("ранили охранника"); return; }
			float d = gp.Position.DistanceTo(pos);
			bool sees = false;
			if (d <= 3f) sees = true;
			else if (d <= range)
			{
				Vector3 to = (pos - gp.Position);
				to.Normalize();
				float dot = Vector3.Dot(gp.ForwardVector, to);
				if (dot > 0.80f && Function.Call<bool>(Hash.HAS_ENTITY_CLEAR_LOS_TO_ENTITY, gp, me, 17)) sees = true;
			}
			if (sees) g.Susp += (d < range * 0.4f ? 0.5f : 0.25f); else g.Susp = Math.Max(0f, g.Susp - 0.15f);
			if (g.Susp > maxSus) maxSus = g.Susp;
			if (spotter == null && (g.Susp >= 2f || (d < 4f && g.Susp >= 0.75f))) { StartSpot(g, me, now); return; }
		}
		if (!alarm && maxSus >= 0.5f && now >= susHintAt)
		{
			susHintAt = now + 5000;
			Screen.ShowSubtitle("~y~Охранник что-то заподозрил… спрячьтесь или уйдите с виду.", 2500);
		}

		if (!alarm && me.IsShooting && now > spotGraceUntil)
		{
			bool silenced = Function.Call<bool>(Hash.IS_PED_CURRENT_WEAPON_SILENCED, me);
			float hear = silenced ? 25f : 130f;
			if (guards.Any(g => g.P != null && g.P.Exists() && !g.P.IsDead && g.P.Position.DistanceTo(pos) < hear)) { RaiseAlarm(silenced ? "выстрел рядом" : "выстрелы"); return; }
		}

		if (!alarm && now >= bodyAt)
		{
			bodyAt = now + 500;
			bodies.RemoveAll(b => b.ped == null || !b.ped.Exists() || now - b.t > 120000);
			foreach (var b in bodies)
				foreach (GuardRef g in guards)
				{
					if (g.P == null || !g.P.Exists() || g.P.IsDead) continue;
					if (g.P.Position.DistanceTo(b.ped.Position) < 7f && Function.Call<bool>(Hash.HAS_ENTITY_CLEAR_LOS_TO_ENTITY, g.P, b.ped, 17)) { RaiseAlarm("нашли тело"); return; }
				}
		}
	}

	private static void StartSpot(GuardRef g, Ped me, int now)
	{
		spotter = g;
		spotUntil = now + SpotDelay;
		spotHintAt = 0;
		try
		{
			Ped gp = g.P;
			gp.Task.ClearAll();
			Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, gp, me, SpotDelay);
			Function.Call(Hash.REQUEST_ANIM_DICT, "random@arrests");
			if (Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, "random@arrests"))
				Function.Call(Hash.TASK_PLAY_ANIM, gp, "random@arrests", "generic_radio_chatter", 8f, -8f, SpotDelay, 49, 0f, false, false, false);
			Function.Call(Hash.PLAY_PED_AMBIENT_SPEECH_NATIVE, gp, "GENERIC_SHOCKED_HIGH", "SPEECH_PARAMS_FORCE_SHOUTED");
		}
		catch { }
		Audio.PlaySoundFrontend("TIMER_STOP", "HUD_MINI_GAME_SOUNDSET");
		GssiLog.Write("island theft: охранник заметил — вызывает подмогу по рации, " + (SpotDelay / 1000) + " с, чтобы его убрать");
	}

	private static bool TickSpot(Ped me, int now)
	{
		GuardRef g = spotter;
		if (g.P == null || !g.P.Exists() || g.P.IsDead)
		{
			spotter = null;
			spotBody = g.P;
			spotGraceUntil = now + 2500;
			foreach (GuardRef o in guards) o.Susp = 0f;
			GssiLog.Write("island theft: заметивший охранник убит до вызова — тревоги нет");
			Screen.ShowSubtitle("~g~Успели — подмогу не вызвали.", 2500);
			return false;
		}
		if (now >= spotUntil)
		{
			spotter = null;
			RaiseAlarm("охранник вызвал подмогу по рации");
			return true;
		}
		if (now >= spotHintAt)
		{
			spotHintAt = now + 250;
			float left = (spotUntil - now) / 1000f;
			Screen.ShowSubtitle("~r~Охранник вызывает подмогу по рации!~s~ Уберите его: " + left.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " с", 300);
		}
		return true;
	}

	private static bool Witnessed(Ped dead, Ped me)
	{
		foreach (GuardRef g in guards)
		{
			if (g.P == null || !g.P.Exists() || g.P.IsDead || g.P == dead) continue;
			if (g.P.Position.DistanceTo(dead.Position) > 28f) continue;
			if (Function.Call<bool>(Hash.HAS_ENTITY_CLEAR_LOS_TO_ENTITY, g.P, me, 17)) return true;
		}
		return false;
	}

	private static void RaiseAlarm(string why)
	{
		if (alarm) return;
		alarm = true;
		spotter = null;
		MakeRel();
		alarmAt = Game.GameTime;
		waveNo = 0;
		reinfLeft = 0;
		nextWave = Game.GameTime + 7000;
		calmAt = 0;
		rel.SetRelationshipBetweenGroups(Game.Player.Character.RelationshipGroup, Relationship.Hate, true);
		foreach (GuardRef g in guards.ToList()) MakeHostile(g);
		if (act != null) { act = null; Game.Player.Character.Task.ClearAll(); }
		Audio.PlaySoundFrontend("Beep_Red", "DLC_HEIST_HACKING_SNAKE_SOUNDS");
		Notification.PostTicker("~r~Тревога!~s~ Охрана Эль Рубио вас заметила" + (bagV > 0 ? ". Сумку не потеряйте — уходите живым." : "."), true);
		GssiLog.Write("island theft: ТРЕВОГА (" + why + "), охранников " + guards.Count + ", сумка $" + bagV);
	}

	private static void TickAlarm(Ped me, Vector3 pos, int now)
	{
		if (!alarm) return;

		if (waveNo < 3 && now >= nextWave && reinfLeft == 0)
		{
			waveNo++;
			reinfLeft = 3 + (waveNo == 3 ? 1 : 0);
			nextWave = now + 24000;
			GssiLog.Write("island theft: подкрепление, волна " + waveNo);
			if (waveNo == 1) Screen.ShowSubtitle("~r~Охрана вызывает подкрепление!", 3000);
		}
		if (reinfLeft > 0 && now >= spawnAt)
		{
			spawnAt = now + 500;
			if (SpawnReinforcement(pos)) reinfLeft--;
			else reinfLeft = Math.Max(0, reinfLeft - 1);
		}

		int hostileNear = guards.Count(g => g.P != null && g.P.Exists() && !g.P.IsDead && g.P.Position.DistanceTo(pos) < 260f);
		bool wavesDone = waveNo >= 3 && reinfLeft == 0;
		bool quiet = hostileNear == 0 && wavesDone;
		bool away = hostileNear == 0 || guards.All(g => g.P == null || !g.P.Exists() || g.P.IsDead || g.P.Position.DistanceTo(pos) > 180f);
		if (quiet || (away && now - alarmAt > 30000))
		{
			if (calmAt == 0) calmAt = now + (quiet ? 20000 : 45000);
			if (now >= calmAt) EndAlarm("охрана разбита или потеряла вас");
		}
		else calmAt = 0;
	}

	private static bool SpawnReinforcement(Vector3 pos)
	{
		MakeRel();
		Post src = null;
		var cands = posts.Where(p => p.Out && p.Pos.DistanceTo(pos) > 80f && p.Pos.DistanceTo(pos) < 240f).ToList();
		if (cands.Count > 0) src = cands[rnd.Next(cands.Count)];
		Vector3 at;
		if (src != null) at = src.Pos + V((float)(rnd.NextDouble() * 6 - 3), (float)(rnd.NextDouble() * 6 - 3), 0f);
		else
		{
			double a = rnd.NextDouble() * Math.PI * 2;
			at = pos + V((float)Math.Cos(a) * 110f, (float)Math.Sin(a) * 110f, 0f);
		}
		float z = World.GetGroundHeight(at + V(0, 0, 6f));
		if (z <= 0f) return false;
		at.Z = z;
		Model m = new Model(rnd.Next(2) == 0 ? "g_m_m_cartelguards_01" : "g_m_m_cartelguards_02");
		if (!m.IsInCdImage) m = new Model("s_m_m_security_01");
		if (!m.IsLoaded) { Function.Call(Hash.REQUEST_MODEL, m.Hash); return false; }
		Ped ped = World.CreatePed(m, at, rnd.Next(360));
		m.MarkAsNoLongerNeeded();
		if (ped == null || !ped.Exists()) return false;
		var g = new GuardRef { Post = null, P = ped };
		g.Post = new Post { Gun = rnd.Next(3), Pos = at };
		SetupGuard(g, true);
		g.Post = null;
		guards.Add(g);
		return true;
	}

	private static void EndAlarm(string why)
	{
		if (!alarm) return;
		alarm = false;
		calmAt = 0;
		if (relMade) rel.SetRelationshipBetweenGroups(Game.Player.Character.RelationshipGroup, Relationship.Neutral, true);
		foreach (GuardRef g in guards.ToList())
		{
			if (g.B != null && g.B.Exists()) g.B.Delete();
			g.B = null;
			g.Susp = 0f;
			g.Hostile = false;
			if (g.P == null || !g.P.Exists() || g.P.IsDead) continue;
			if (g.Post == null) { g.P.IsPersistent = false; g.P.MarkAsNoLongerNeeded(); RemoveGuard(g); continue; }
			g.P.BlockPermanentEvents = true;
			g.P.Task.ClearAll();
			g.P.Task.GoTo(g.Post.Pos);
		}
		GssiLog.Write("island theft: тревога снята — " + why);
		Notification.PostTicker("~g~Тревога снята.~s~ " + (bagV > 0 ? "Уходите с острова — тогда сумку продадут." : "Охрана вернулась на посты."), false);
	}

	private static void Release(string why)
	{
		bool had = active || guards.Count > 0 || spots.Any(s => s.P != null);
		active = false;
		act = null;
		foreach (Spot s in spots)
		{
			try { if (s.P != null && s.P.Exists()) s.P.Delete(); } catch { }
			s.P = null;
		}
		foreach (GuardRef g in guards.ToList())
		{
			try
			{
				if (g.B != null && g.B.Exists()) g.B.Delete();
				if (g.P != null && g.P.Exists()) g.P.Delete();
			}
			catch { }
		}
		guards.Clear();
		bodies.Clear();
		foreach (Post p in posts) { p.G = null; }
		if (alarm)
		{
			alarm = false;
			calmAt = 0;
		}
		try { if (relMade) rel.SetRelationshipBetweenGroups(Game.Player.Character.RelationshipGroup, Relationship.Neutral, true); } catch { }
		if (had) GssiLog.Write("island theft: убрано (" + why + ")");
	}
}
