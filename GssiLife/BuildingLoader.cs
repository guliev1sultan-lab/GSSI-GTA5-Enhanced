using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public sealed class BuildingLoader : Script
{
	private const float ReleaseDist = 450f;
	private const int MinHoldMs = 40000;
	private const int MatchFlat = 40;
	private const int MatchDz = 25;

	private sealed class Probe
	{
		public Vector3 Pos;
		public string Type;
		public float Spread;
	}

	private sealed class Building
	{
		public string Name;
		public Vector3 Center;
		public float Radius;
		public string[] Ipls;
		public string[] Removes;
		public Probe[] Probes;
		public bool Active;
		public int OpenedAt, ChangedAt, NextHold, NextDeep, ForceUntil;
		public readonly List<int> Ids = new List<int>();
		public readonly List<string> Removed = new List<string>();
		public readonly HashSet<int> GaveUp = new HashSet<int>();
		public readonly HashSet<int> Refreshed = new HashSet<int>();
		public bool WaitLogged;
	}

	private static Probe P(float x, float y, float z) => new Probe { Pos = new Vector3(x, y, z) };
	private static Probe T(float x, float y, float z, string type) => new Probe { Pos = new Vector3(x, y, z), Type = type };
	private static Probe R(float x, float y, float z, float spread) => new Probe { Pos = new Vector3(x, y, z), Spread = spread };

	private static Building B(string name, float cx, float cy, float cz, float radius, string[] ipls, string[] removes, params Probe[] probes)
	{
		return new Building { Name = name, Center = new Vector3(cx, cy, cz), Radius = radius, Ipls = ipls, Removes = removes, Probes = probes };
	}

	private static readonly Building[] Table =
	{

		B("ФБР: вестибюль и лифтовой холл", 110f, -750f, 45f, 300f, new[] { "FIBlobby" }, new[] { "FIBlobbyfake" },
			R(96f, -742f, 45.7f, 20f), T(108.2572f, -753.5342f, 44.7548f, "v_office_lobby"), R(136.1f, -761.8f, 45.75f, 16f), P(127f, -755f, 45.75f), P(106f, -719.8f, 33.1f)),

		B("Union Depository", 5f, -670f, 30f, 300f, null, null,
			R(-13.7f, -687.8f, 32f, 20f), P(4.8f, -706.5f, 45.1f), T(1.1f, -705.6f, 16.1f, "finbank"), P(0.12f, -705.65f, 15.1f), P(7.25f, -656.98f, 17.14f),
			P(23.9f, -669.8f, 31.5f), P(23.7f, -647.2f, 30.4f), P(23.4f, -637.1f, 30.5f)),

		B("Lifeinvader", -1060f, -248f, 38f, 300f, new[] { "facelobby" }, new[] { "facelobbyfake" },
			R(-1042.57f, -240.6f, 38.1f, 22f), P(-1045.12f, -232f, 38.5f), R(-1083.62f, -260.42f, 38.2f, 22f)),

		B("Больница Pillbox Hill", 300f, -586f, 42.3f, 300f, new[] { "RC12B_HospitalInterior" }, null,
			T(300.9423f, -586.1784f, 42.2919f, "v_hospital"), R(300.9423f, -586.1784f, 43.3f, 20f), P(307.3065f, -589.9595f, 43.302f), P(305.5f, -588.5f, 43.3f)),

		B("Морг (Coroner)", 234.4f, -1355.6f, 40.5f, 300f, new[] { "Coroner_Int_on" }, new[] { "Coroner_Int_off" },
			T(279.9322f, -1337.4902f, 23.7419f, "v_coroner"), R(239.4876f, -1360.4357f, 38.5342f, 16f), P(247.7852f, -1366.4725f, 28.648f), P(256.6936f, -1363.8687f, 29.5428f),
			P(277.2329f, -1336.3568f, 24f), P(288.9353f, -1347.943f, 23.5378f), P(279.0734f, -1337.0759f, 23.5545f), P(294.457f, -1351.7913f, 23.5344f), P(249f, -1372.3f, 39.5f)),

		B("Шериф Сэнди-Шорс", 1856f, 3683f, 33.3f, 300f, null, new[] { "sheriff_cap" },
			T(1854.2538f, 3686.7385f, 33.2671f, "v_sheriff"), R(1856.0288f, 3682.9983f, 33.2675f, 14f), P(1855.6848f, 3683.9302f, 34.5928f)),
		B("Шериф Палето", -441f, 6017f, 30.5f, 300f, null, new[] { "CS1_16_Sheriff_Cap" },
			T(-444.8907f, 6013.587f, 30.7164f, "v_sheriff2"), R(-440.5073f, 6018.766f, 30.49f, 14f), P(-442.66f, 6015.2217f, 31.8663f)),

		B("Офис Соломона", -1010f, -478f, 45f, 300f, null, null,
			P(-1007f, -477.8f, 49f), P(-1003.3f, -478.1f, 49f)),

		B("Казино: зал, лифт, пентхаус", 1010f, 100f, 80f, 300f,
			new[] { "vw_casino_main", "vw_casino_penthouse", "vw_int_placement_vw_interior_1_dlc_casino_apart_milo_" }, null,
			P(1100.363f, 225.167f, -49.99f), P(1084.18f, 213.28f, -50.1f), P(1087.94f, 216.98f, -50.2f),
			T(976.636f, 70.295f, 115.164f, "vw_casino_penthouse"), P(976.61f, 62.12f, 119.23f), P(1001.2f, -150.5f, -63.7f)),

		B("Казино: служебная зона", 2540f, -280f, -60f, 300f,
			new[] {
				"vw_casino_main",
				"ch_int_placement_ch_interior_3_dlc_casino_back_milo_", "ch_int_placement_ch_interior_4_dlc_casino_hotel_milo_",
				"ch_int_placement_ch_interior_5_dlc_casino_loading_milo_", "ch_int_placement_ch_interior_6_dlc_casino_vault_milo_",
				"ch_int_placement_ch_interior_8_dlc_tunnel_milo_", "ch_int_placement_ch_interior_9_dlc_casino_shaft_milo_",
				"vw_casino_garage", "vw_int_placement_vw_interior_2_dlc_casino_garage_milo_",
				"vw_casino_carpark", "vw_int_placement_vw_interior_4_dlc_casino_carpark_milo_" }, null,
			P(2523.4f, -270f, -58.7f), P(2509f, -265.8f, -58.7f), P(2514.5f, -281f, -58.7f), P(2554f, -281.4f, -64.7f), P(2519.9f, -279.2f, -64.7f),
			P(2488.3f, -267.4f, -70.6f), P(2510f, -283.2f, -70.7f), P(2521f, -238.5f, -71.7f), P(2548.3f, -270.1f, -58.7f), P(2542.6f, -213.3f, -58.7f),
			P(2514.9f, -327.9f, -70.6f), P(2650.3f, -339.5f, -65.1f), P(2519.9f, -255.3f, -24.1f), P(2504.4f, -257.2f, -39.1f)),

		B("Автосалон Симеона", -43.5f, -1098.5f, 26.4f, 300f,
			new[] { "v_carshowroom", "shr_int", "hei_showroom_open", "shutter_open", "csr_beforeMission" },
			new[] { "fakeint", "shutter_closed", "csr_afterMissionA", "csr_afterMissionB", "csr_inMission", "carshowroom_broken", "carshowroom_boarded" },
			P(-45f, -1097f, 26.4f), P(-39.1f, -1108.2f, 26.7f), P(-56.2f, -1098.6f, 26.4f), P(-42.8f, -1099.9f, 26.42f), R(-50f, -1090f, 26.4f, 16f)),

		B("Мэйз Банк: хранилище и тоннель", -1310f, -835f, 4f, 300f, null, null,
			T(-1316.9f, -843.515f, 1.43639f, "vbca_tunnel4"), P(-1310.79f, -835.8f, 3.7f), R(-1310.79f, -835.8f, 3.7f, 20f), P(-1299.4f, -824.41f, 6.64f), P(-1304f, -822.4f, 6.4f)),

		B("Ночной клуб", -1604f, -3012f, -78f, 300f,
			new[] { "ba_int_placement_ba_interior_0_dlc_int_01_ba_milo_", "ba_int_placement_ba_interior_1_dlc_int_01_ba_milo_" }, null,
			P(-1604.66f, -3012.58f, -78f), P(-1569.41f, -3017.23f, -75.3f), P(-1619.6f, -3011.3f, -76.7f)),
		B("Склад ночного клуба", -1507f, -3015f, -80f, 300f,
			new[] { "ba_int_placement_ba_interior_1_dlc_int_02_ba_milo_" }, null,
			P(-1507.53f, -3015.82f, -80.24f), P(-1494.2f, -3040.3f, -80.2f), P(-1517.8f, -2987.5f, -83.2f)),
	};

	private static readonly HashSet<int> refreshedAll = new HashSet<int>();

	public BuildingLoader()
	{
		Interval = 1000;
		Tick += OnTick;
	}

	private static float Flat(Vector3 a, Vector3 b)
	{
		float dx = a.X - b.X, dy = a.Y - b.Y;
		return (float)Math.Sqrt(dx * dx + dy * dy);
	}

	private static Building Find(Vector3 at)
	{
		foreach (Building b in Table)
			foreach (Probe p in b.Probes)
				if (Flat(at, p.Pos) <= MatchFlat && Math.Abs(at.Z - p.Pos.Z) <= MatchDz) return b;
		return null;
	}

	internal static bool Covers(Vector3 at) { try { return Find(at) != null; } catch { return false; } }

	internal static bool Request(Vector3 at)
	{
		try
		{
			Building b = Find(at);
			if (b == null) return false;
			if (!b.Active) Open(b, "перенос в " + at);
			b.ForceUntil = Game.GameTime + MinHoldMs;
			return true;
		}
		catch (Exception ex) { GssiLog.Write("building loader: Request " + ex.Message); return false; }
	}

	internal static bool StillLoading(Vector3 at)
	{
		try
		{
			Building b = Find(at);
			if (b == null || !b.Active) return false;
			return Game.GameTime - b.OpenedAt < 6000;
		}
		catch { return false; }
	}

	internal static void ReadyAround(Vector3 at, int until)
	{
		try
		{
			Building b = Find(at);
			if (b == null) return;
			if (!b.Active) Open(b, "перенос в " + at);
			b.ForceUntil = Game.GameTime + MinHoldMs;
			int stop = Math.Min(until, Game.GameTime + 5000);
			Collect(b, true);
			while (Game.GameTime < stop)
			{
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, at.X, at.Y, at.Z);
				Collect(b, false);
				if (AllReady(b)) break;
				Script.Wait(80);
			}
			string notReady = "";
			foreach (int id in b.Ids)
				if (!Function.Call<bool>(Hash.IS_INTERIOR_READY, id)) { notReady += (notReady.Length > 0 ? "," : "") + id; b.GaveUp.Add(id); }
			GssiLog.Write("building loader: " + b.Name + ": части " + string.Join(",", b.Ids) + (notReady.Length == 0 ? " — все готовы" : " — НЕ готовы " + notReady + " (больше не ждём)"));
		}
		catch (Exception ex) { GssiLog.Write("building loader: ReadyAround " + ex.Message); }
	}

	private static bool AllReady(Building b)
	{
		foreach (int id in b.Ids)
			if (!b.GaveUp.Contains(id) && !Function.Call<bool>(Hash.IS_INTERIOR_READY, id)) return false;
		return true;
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || Game.IsLoading) return;
			Vector3 pos = me.Position;
			int now = Game.GameTime;
			foreach (Building b in Table)
			{
				float d = Flat(pos, b.Center);
				if (!b.Active)
				{
					if (d <= b.Radius && now - b.ChangedAt > 12000) Open(b, "игрок в " + (int)d + " м");
				}
				else if (d > ReleaseDist && now - b.OpenedAt > MinHoldMs && now > b.ForceUntil)
				{
					Release(b, (int)d);
				}
				else if (now >= b.NextHold)
				{
					bool young = now - b.OpenedAt < 15000;
					b.NextHold = now + (young ? 1000 : 3000);
					bool deep = now >= b.NextDeep;
					if (deep) b.NextDeep = now + 15000;

					if (b.Removes != null)
						foreach (string r in b.Removes)
							if (Function.Call<bool>(Hash.IS_IPL_ACTIVE, r)) { Function.Call(Hash.REMOVE_IPL, r); if (!b.Removed.Contains(r)) b.Removed.Add(r); }
					Collect(b, deep);
				}
			}
		}
		catch (Exception ex) { GssiLog.Write("building loader: tick " + ex.Message); }
	}

	private static void Open(Building b, string why)
	{
		b.Active = true;
		b.OpenedAt = Game.GameTime;
		b.ChangedAt = b.OpenedAt;
		b.NextHold = b.OpenedAt + 1000;
		b.NextDeep = b.OpenedAt + 15000;
		b.GaveUp.Clear();
		if (b.Removes != null)
			foreach (string r in b.Removes)
				if (Function.Call<bool>(Hash.IS_IPL_ACTIVE, r)) { Function.Call(Hash.REMOVE_IPL, r); b.Removed.Add(r); }
		if (b.Ipls != null && b.Ipls.Length > 0) BusinessKit.NearIpls("bld:" + b.Name, b.Ipls, b.Center, 0f);
		Collect(b, true);
		GssiLog.Write("building loader: " + b.Name + " открыто (" + why + "), IPL " + (b.Ipls == null ? 0 : b.Ipls.Length) + (b.Removed.Count > 0 ? ", выключено " + string.Join(",", b.Removed) : "") + ", части " + (b.Ids.Count == 0 ? "ещё не найдены" : string.Join(",", b.Ids)));
	}

	private static void Release(Building b, int dist)
	{
		foreach (int id in b.Ids)
		{
			if (BusinessKit.IsPinned(id)) BusinessKit.Unpin(id);
			refreshedAll.Remove(id);
		}
		int n = b.Ids.Count;
		b.Ids.Clear();
		b.GaveUp.Clear();
		if (b.Ipls != null && b.Ipls.Length > 0) BusinessKit.ForgetIpls("bld:" + b.Name, true);
		foreach (string r in b.Removed) Function.Call(Hash.REQUEST_IPL, r);
		b.Removed.Clear();
		b.Active = false;
		b.ChangedAt = Game.GameTime;
		GssiLog.Write("building loader: " + b.Name + " отпущено (частей " + n + ", до игрока " + dist + " м)");
	}

	private static void Collect(Building b, bool deep)
	{
		Vector3 me = Game.Player.Character.Position;
		int before = b.Ids.Count;
		foreach (Probe p in b.Probes)
		{
			if (Flat(me, p.Pos) < 70f) Function.Call(Hash.REQUEST_COLLISION_AT_COORD, p.Pos.X, p.Pos.Y, p.Pos.Z);
			AddId(b, p, p.Pos);
			if (deep && p.Spread > 0f)
				for (int ring = 1; ring <= 2; ring++)
				{
					float r = p.Spread * ring / 2f;
					for (int a = 0; a < 8; a++)
					{
						double ang = a * Math.PI / 4.0;
						AddId(b, p, new Vector3(p.Pos.X + (float)Math.Cos(ang) * r, p.Pos.Y + (float)Math.Sin(ang) * r, p.Pos.Z));
					}
				}
		}
		foreach (int id in b.Ids) EnableId(b, id);
		if (b.Ids.Count != before)
			GssiLog.Write("building loader: " + b.Name + ": части " + string.Join(",", b.Ids));
	}

	private static void AddId(Building b, Probe p, Vector3 at)
	{
		int id = p.Type != null && at == p.Pos
			? Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS_WITH_TYPE, at.X, at.Y, at.Z, p.Type)
			: Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, at.X, at.Y, at.Z);
		if (id == 0 || b.Ids.Contains(id)) return;
		if (p.Type != null && at == p.Pos && !Function.Call<bool>(Hash.IS_VALID_INTERIOR, id)) return;
		b.Ids.Add(id);
	}

	private static void EnableId(Building b, int id)
	{
		bool was = false;
		try { was = Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, id) || Function.Call<bool>(Hash.IS_INTERIOR_CAPPED, id); } catch { }
		BusinessKit.EnableOnce(id, b.Center);

		if (was && Function.Call<bool>(Hash.IS_INTERIOR_READY, id) && refreshedAll.Add(id))
		{
			try { Function.Call(Hash.REFRESH_INTERIOR, id); GssiLog.Write("building loader: " + b.Name + ": помещение " + id + " было выключено — включено и обновлено"); } catch { }
		}
	}
}
