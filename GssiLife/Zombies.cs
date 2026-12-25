using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public sealed class ZombiesScript : Script
{
	private sealed class Z
	{
		public Ped P;
		public int DeadAt, LastBite, LastOrder, LastHp, OutAt;
	}

	private sealed class Place
	{
		public string Key, Name, Type;
		public Vector3 Origin, Center;
		public float Radius;
		public Vector3[] Probes;
		public int MaxAlive, WaveSize;
		public bool AvoidHeal;
		public readonly HashSet<int> Ids = new HashSet<int>();
		public int IdsAt;
		public readonly List<Z> Zs = new List<Z>();
		public bool Active;
		public int State;
		public int Spawned, Wave, NextSpawn, QuietUntil, FailTries, EnteredAt;
		public bool RelaxLogged;
	}

	private static readonly Place[] Places =
	{
		new Place { Key = "pillbox", Name = "Больница Pillbox", Type = "v_hospital", Origin = new Vector3(300.9423f, -586.1784f, 42.2919f), Center = new Vector3(302f, -588f, 43.3f), Radius = 70f,
			Probes = new[] { new Vector3(305.5f, -588.5f, 43.3f), new Vector3(307.3065f, -589.9595f, 43.302f), new Vector3(300.9423f, -586.1784f, 43.3f), new Vector3(303f, -587.5f, 43.3f) },
			MaxAlive = 8, WaveSize = 10, AvoidHeal = true },
		new Place { Key = "morgue", Name = "Морг", Type = "v_coroner", Origin = new Vector3(279.9322f, -1337.4902f, 23.7419f), Center = new Vector3(265f, -1350f, 28f), Radius = 90f,
			Probes = new[] { new Vector3(247.7852f, -1366.4725f, 28.648f), new Vector3(279.0734f, -1337.0759f, 23.5545f), new Vector3(288.9353f, -1347.943f, 23.5378f), new Vector3(277.2329f, -1336.3568f, 24f),
				new Vector3(239.4876f, -1360.4357f, 38.5342f), new Vector3(256.6936f, -1363.8687f, 29.5428f), new Vector3(294.457f, -1351.7913f, 23.5344f) },
			MaxAlive = 6, WaveSize = 8, AvoidHeal = false },
	};

	private static readonly string[] HospModels = { "u_m_y_zombie_01", "s_m_m_doctor_01", "s_m_m_paramedic_01", "s_m_m_scientist_01", "a_m_m_skidrow_01", "a_m_m_tramp_01", "s_m_m_janitor" };
	private static readonly string[] MorgModels = { "u_m_y_zombie_01", "s_m_m_scientist_01", "s_m_m_doctor_01", "a_m_m_tramp_01", "s_m_m_janitor", "a_m_m_skidrow_01" };
	private static readonly string[] NeutralGroups = { "COP", "SECURITY_GUARD", "PRIVATE_SECURITY", "MEDIC", "FIREMAN", "CIVMALE", "CIVFEMALE", "ARMY", "AMBIENT_GANG_LOST" };
	private const string Clip = "move_m@drunk@verydrunk";
	private const int HeadBone = 31086;

	private readonly Random rnd = new Random();
	private int nextSlow, nextOff, errAt, nextRel;
	private bool off, wasOff;
	private int zGroup;
	private bool groupOk;
	private readonly Dictionary<string, Model> models = new Dictionary<string, Model>();
	private readonly List<Model> okModels = new List<Model>();
	private bool modelsChosen;

	public ZombiesScript()
	{
		Interval = 0;
		Tick += OnTick;
		Aborted += (s, e) => { try { foreach (Place p in Places) KillAll(p, "мод остановлен"); } catch { } };
	}

	private void Err(string where, Exception ex)
	{
		if (Game.GameTime < errAt) return;
		errAt = Game.GameTime + 10000;
		GssiLog.Write("zombies: " + where + " " + ex.GetType().Name + ": " + ex.Message);
	}

	internal static bool NearZombie(Vector3 pos, float r)
	{
		try
		{
			foreach (Place pl in Places)
				foreach (Z z in pl.Zs)
					if (z.P != null && z.P.Exists() && !z.P.IsDead && z.P.Position.DistanceTo(pos) < r) return true;
		}
		catch { }
		return false;
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			if (Game.IsLoading) return;
			int now = Game.GameTime;
			if (now < nextSlow) return;
			nextSlow = now + 250;
			if (now >= nextOff)
			{
				nextOff = now + 1000;
				bool o = false;
				try { string d = GssiLog.Dir; o = d != null && File.Exists(Path.Combine(d, "zombies-off.txt")); } catch { }
				off = o;
				if (off != wasOff) { wasOff = off; GssiLog.Write("zombies: " + (off ? "выключено файлом zombies-off.txt" : "включено")); }
			}
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists()) return;
			bool block = off || me.IsDead || Function.Call<bool>(Hash.GET_MISSION_FLAG) || JailScript.Active;
			int myInt = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle);
			foreach (Place pl in Places)
			{
				bool inside = !block && myInt != 0 && IsInside(pl, me, myInt, now);
				if (!inside)
				{
					if (pl.Active || pl.Zs.Count > 0) KillAll(pl, block ? "остановлено" : "игрок вышел");
					continue;
				}
				if (!pl.Active) Enter(pl, now);
				Update(pl, me, myInt, now);
			}
		}
		catch (Exception ex) { Err("tick", ex); }
	}

	private bool IsInside(Place pl, Ped me, int myInt, int now)
	{
		if (me.Position.DistanceTo2D(pl.Center) > pl.Radius) return false;
		if (now - pl.IdsAt > 2000 || !pl.Ids.Contains(myInt))
		{
			if (now - pl.IdsAt > 2000)
			{
				pl.IdsAt = now;
				try
				{
					int t = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS_WITH_TYPE, pl.Origin.X, pl.Origin.Y, pl.Origin.Z, pl.Type);
					if (t != 0) pl.Ids.Add(t);
					foreach (Vector3 v in pl.Probes)
					{
						int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, v.X, v.Y, v.Z);
						if (id != 0) pl.Ids.Add(id);
					}
				}
				catch { }
			}
		}
		return pl.Ids.Contains(myInt);
	}

	private void Enter(Place pl, int now)
	{
		pl.Active = true;
		pl.State = 0;
		pl.Spawned = 0;
		pl.EnteredAt = now;
		pl.NextSpawn = now + 4000;
		pl.FailTries = 0;
		pl.RelaxLogged = false;
		GssiLog.Write("zombies: игрок вошёл — " + pl.Name + " (помещения " + string.Join(",", pl.Ids) + "), волна " + (pl.Wave + 1));
		EnsureGroup();
		ChooseModels();
		try { Function.Call(Hash.REQUEST_ANIM_SET, Clip); Function.Call(Hash.REQUEST_ANIM_DICT, "melee@unarmed@streamed_core"); } catch { }
	}

	private void KillAll(Place pl, string why)
	{
		int n = 0;
		foreach (Z z in pl.Zs)
		{
			try { if (z.P != null && z.P.Exists()) { z.P.IsPersistent = false; z.P.Delete(); n++; } } catch { }
		}
		pl.Zs.Clear();
		bool was = pl.Active;
		pl.Active = false;
		pl.State = 0;
		pl.Spawned = 0;
		if (was || n > 0) GssiLog.Write("zombies: " + pl.Name + " — убрано " + n + " (" + why + ")");
	}

	private void ChooseModels()
	{
		if (modelsChosen) return;
		modelsChosen = true;
		foreach (string s in HospModels) Try(s);
		foreach (string s in MorgModels) Try(s);
		GssiLog.Write("zombies: моделей доступно " + models.Count + " из " + (HospModels.Length + MorgModels.Length));
	}

	private void Try(string name)
	{
		if (models.ContainsKey(name)) return;
		try { Model m = new Model(name); if (m.IsInCdImage && m.IsValid) models[name] = m; } catch { }
	}

	private Model PickModel(Place pl)
	{
		string[] list = pl.Key == "pillbox" ? HospModels : MorgModels;
		for (int tries = 0; tries < 10; tries++)
		{
			string n = list[rnd.Next(list.Length)];
			if (!models.TryGetValue(n, out Model m)) continue;
			if (!m.IsLoaded) { m.Request(); continue; }
			return m;
		}

		foreach (string n in list) if (models.TryGetValue(n, out Model m2) && m2.IsLoaded) return m2;
		foreach (string n in list) if (models.TryGetValue(n, out Model m3)) m3.Request();
		return default(Model);
	}

	private void EnsureGroup()
	{
		if (!groupOk)
		{
			try
			{
				OutputArgument o = new OutputArgument();
				Function.Call(Hash.ADD_RELATIONSHIP_GROUP, "GSSI_ZOMBIE", o);
				zGroup = o.GetResult<int>();
				groupOk = zGroup != 0;
			}
			catch { groupOk = false; }
		}
		if (!groupOk) return;
		try
		{
			int pg = Function.Call<int>(Hash.GET_PED_RELATIONSHIP_GROUP_HASH, Game.Player.Character.Handle);
			Function.Call(Hash.SET_RELATIONSHIP_BETWEEN_GROUPS, 5, zGroup, pg);
			Function.Call(Hash.SET_RELATIONSHIP_BETWEEN_GROUPS, 5, pg, zGroup);
			Function.Call(Hash.SET_RELATIONSHIP_BETWEEN_GROUPS, 0, zGroup, zGroup);
			foreach (string g in NeutralGroups)
			{
				int h = Function.Call<int>(Hash.GET_HASH_KEY, g);
				Function.Call(Hash.SET_RELATIONSHIP_BETWEEN_GROUPS, 1, zGroup, h);
				Function.Call(Hash.SET_RELATIONSHIP_BETWEEN_GROUPS, 1, h, zGroup);
			}
		}
		catch { }
	}

	private void Update(Place pl, Ped me, int myInt, int now)
	{
		if (now >= nextRel) { nextRel = now + 5000; EnsureGroup(); }
		bool ready = Function.Call<bool>(Hash.IS_INTERIOR_READY, myInt) && Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me.Handle);

		int alive = 0;
		for (int i = pl.Zs.Count - 1; i >= 0; i--)
		{
			Z z = pl.Zs[i];
			Ped p = z.P;
			if (p == null || !p.Exists()) { pl.Zs.RemoveAt(i); continue; }
			if (p.IsDead)
			{
				if (z.DeadAt == 0) z.DeadAt = now;
				else if (now - z.DeadAt > 30000) { p.IsPersistent = false; p.Delete(); pl.Zs.RemoveAt(i); }
				continue;
			}

			if (Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, p.Handle) == 0)
			{
				if (z.OutAt == 0) z.OutAt = now;
				else if (now - z.OutAt > 4000) { p.IsPersistent = false; p.Delete(); pl.Zs.RemoveAt(i); GssiLog.Write("zombies: зомби вне помещения — удалён"); continue; }
			}
			else z.OutAt = 0;
			alive++;
			Think(z, me, now);
		}

		if (pl.State == 0)
		{
			if (ready && now >= pl.NextSpawn && alive < pl.MaxAlive && pl.Spawned < pl.WaveSize && !me.IsInVehicle())
			{
				pl.NextSpawn = now + 1000 + rnd.Next(0, 1000);
				if (SpawnOne(pl, me, myInt, now)) { pl.Spawned++; if (pl.Spawned >= pl.WaveSize) pl.State = 1; }
			}
		}
		else if (pl.State == 1)
		{
			if (alive == 0)
			{
				int reward = 150 + rnd.Next(0, 251);
				try { GssiEconomy.Money += reward; } catch { }
				pl.State = 2;
				pl.QuietUntil = now + 120000 + rnd.Next(0, 60000);
				GssiLog.Write("zombies: " + pl.Name + " — волна " + (pl.Wave + 1) + " зачищена, награда $" + reward + ", тишина " + (pl.QuietUntil - now) / 1000 + " с");
				try { GTA.UI.Screen.ShowSubtitle("Зомби зачищены. Находка: $" + reward.ToString(CultureInfo.InvariantCulture), 3000); } catch { }
			}
		}
		else if (now >= pl.QuietUntil)
		{
			pl.Wave++;
			pl.State = 0;
			pl.Spawned = 0;
			pl.NextSpawn = now + 2000;
			GssiLog.Write("zombies: " + pl.Name + " — новая волна " + (pl.Wave + 1));
		}
	}

	private bool SpawnOne(Place pl, Ped me, int myInt, int now)
	{
		Model m = PickModel(pl);
		if (!m.IsValid) return false;
		Vector3 pt = Vector3.Zero;
		bool found = false;
		float myFloor = me.Position.Z - 1.0f;
		for (int t = 0; t < 14 && !found; t++)
		{
			double ang = rnd.NextDouble() * Math.PI * 2.0;
			float r = 9f + (float)rnd.NextDouble() * 21f;
			float x = me.Position.X + (float)Math.Cos(ang) * r, y = me.Position.Y + (float)Math.Sin(ang) * r;
			OutputArgument o = new OutputArgument();
			if (!Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x, y, me.Position.Z + 1.2f, o, false, false)) continue;
			float gz = o.GetResult<float>();
			if (Math.Abs(gz - myFloor) > 1.0f) continue;
			if (Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, x, y, gz + 1f) != myInt) continue;
			Vector3 c = new Vector3(x, y, gz);
			if (pl.AvoidHeal && c.DistanceTo2D(WoundsScript.HealPos) < 10f) continue;

			bool hidden = World.Raycast(me.Position + new Vector3(0f, 0f, 0.5f), c + new Vector3(0f, 0f, 1f), IntersectFlags.Map).DidHit;
			if (!hidden && (t < 7 || r < 12f)) continue;

			bool safe = false;
			try
			{
				OutputArgument sv = new OutputArgument();
				if (Function.Call<bool>(Hash.GET_SAFE_COORD_FOR_PED, x, y, gz, true, sv, 16))
				{
					Vector3 v = sv.GetResult<Vector3>();
					if (v.DistanceTo2D(c) < 1.5f && Math.Abs(v.Z - gz) < 1.0f) { c = new Vector3(v.X, v.Y, gz); safe = true; }
				}
			}
			catch { }
			if (!safe)
			{
				pl.FailTries++;
				if (pl.FailTries < 30) continue;
				if (!ClearAround(c)) continue;
				if (!pl.RelaxLogged) { pl.RelaxLogged = true; GssiLog.Write("zombies: " + pl.Name + " — навигации нет, точки по лучам"); }
			}
			pt = c; found = true;
		}
		if (!found) return false;
		Ped p = World.CreatePed(m, new Vector3(pt.X, pt.Y, pt.Z + 0.9f), (float)(rnd.NextDouble() * 360.0));
		if (p == null || !p.Exists()) return false;
		Setup(p);
		pl.Zs.Add(new Z { P = p, LastHp = p.Health, LastBite = now + 800 });
		GssiLog.Write("zombies: " + pl.Name + " — зомби " + pl.Zs.Count + " (волна " + (pl.Wave + 1) + ", " + (pl.Spawned + 1) + "/" + pl.WaveSize + ") в " + pt.X.ToString("0.0", CultureInfo.InvariantCulture) + "," + pt.Y.ToString("0.0", CultureInfo.InvariantCulture));
		return true;
	}

	private static bool ClearAround(Vector3 c)
	{
		Vector3[] d = { new Vector3(1f, 0f, 0f), new Vector3(-1f, 0f, 0f), new Vector3(0f, 1f, 0f), new Vector3(0f, -1f, 0f) };
		foreach (Vector3 v in d)
			if (World.Raycast(c + new Vector3(0f, 0f, 0.9f), v, 0.7f, IntersectFlags.Map | IntersectFlags.Objects).DidHit) return false;
		return true;
	}

	private void Setup(Ped p)
	{
		int h = p.Handle;
		p.IsPersistent = true;
		try { Function.Call(Hash.REMOVE_ALL_PED_WEAPONS, h, true); } catch { }
		if (groupOk) Function.Call(Hash.SET_PED_RELATIONSHIP_GROUP_HASH, h, zGroup);
		Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, h, true);
		Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, h, 0, false);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, h, 46, true);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, h, 5, true);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, h, 17, false);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, h, 0, false);
		Function.Call(Hash.SET_PED_CAN_SWITCH_WEAPON, h, false);
		Function.Call(Hash.SET_PED_SUFFERS_CRITICAL_HITS, h, true);
		Function.Call(Hash.SET_PED_AS_ENEMY, h, true);
		Function.Call(Hash.STOP_PED_SPEAKING, h, true);
		Function.Call(Hash.SET_ENTITY_MAX_HEALTH, h, 220);
		p.Health = 220;
		try { Function.Call(Hash.SET_PED_MOVEMENT_CLIPSET, h, Clip, 0.25f); } catch { }
		try { Function.Call(Hash.APPLY_PED_DAMAGE_PACK, h, "BigHitByVehicle", 0f, 1f); Function.Call(Hash.APPLY_PED_DAMAGE_PACK, h, "SCR_Torture", 0f, 1f); } catch { }
	}

	private void Think(Z z, Ped me, int now)
	{
		Ped p = z.P;

		int hp = p.Health;
		if (hp < z.LastHp)
		{
			int bone = 0;
			try { OutputArgument o = new OutputArgument(); if (Function.Call<bool>(Hash.GET_PED_LAST_DAMAGE_BONE, p.Handle, o)) bone = o.GetResult<int>(); } catch { }
			if (bone != HeadBone && hp > 0)
			{
				int back = (int)((z.LastHp - hp) * 0.65f);
				if (back > 0) { p.Health = Math.Min(220, hp + back); hp = p.Health; }
			}
			try { Function.Call(Hash.CLEAR_PED_LAST_DAMAGE_BONE, p.Handle); } catch { }
		}
		z.LastHp = hp;

		Vector3 mp = me.Position, zp = p.Position;
		float d = zp.DistanceTo(mp);
		if (d > 1.8f || Math.Abs(zp.Z - mp.Z) > 1.6f)
		{
			if (now - z.LastOrder > 900)
			{
				z.LastOrder = now;
				Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, p.Handle, mp.X, mp.Y, mp.Z, 1.0f, -1, 0.8f, 0, 0f);
			}
			return;
		}

		if (now - z.LastBite < 1500) return;
		z.LastBite = now;
		z.LastOrder = now - 500;
		Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, p.Handle, me.Handle, 600);
		try
		{
			if (Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, "melee@unarmed@streamed_core"))
				Function.Call(Hash.TASK_PLAY_ANIM, p.Handle, "melee@unarmed@streamed_core", "heavy_punch_a", 8f, -8f, 700, 48, 0f, false, false, false);
		}
		catch { }
		Bite(me);
	}

	private void Bite(Ped me)
	{
		if (me.IsDead) return;
		int dmg = rnd.Next(8, 13);
		int armor = me.Armor;
		if (armor > 0) { int ab = Math.Min(armor, dmg); me.Armor = armor - ab; dmg -= ab; }
		if (dmg > 0)
		{
			if (me.Health - dmg <= 0) me.Kill(); else me.Health = me.Health - dmg;
		}
		try { Function.Call(Hash.SHAKE_GAMEPLAY_CAM, "SMALL_EXPLOSION_SHAKE", 0.05f); } catch { }
	}
}
