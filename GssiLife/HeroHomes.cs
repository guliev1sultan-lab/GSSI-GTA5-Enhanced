using System;
using System.Collections.Generic;
using System.Globalization;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public static class HeroHomes
{
	internal const string RespawnKey = "herohome.respawn";

	internal static bool RespawnHere(PlayerState s, string cat)
	{
		return s != null && s.Data.TryGetValue(RespawnKey, out string v) && v == cat;
	}

	internal static void SetRespawn(PlayerState s, string cat, bool on)
	{
		if (s == null) return;
		if (on) s.Data[RespawnKey] = cat;
		else if (RespawnHere(s, cat)) s.Data.Remove(RespawnKey);
		GssiLog.Write("hero homes: respawn " + cat + " " + (on ? "on" : "off"));
	}

	internal static bool Owned(PlayerState s, string cat)
	{
		return s != null && s.Businesses.TryGetValue(cat + "_0", out BusinessState b) && b.Owned;
	}
}

public sealed class HeroHomesScript : Script
{

	private static readonly string[] Known =
	{
		"v_res_mbbed", "v_res_msonbed", "v_res_mbdresser", "prop_tv_flat_michael",
		"v_res_tre_bed1", "v_res_tre_bed2", "v_res_tre_wardrobe", "prop_tv_06", "prop_tv_03", "prop_tv_flat_01",
		"v_res_fh_bed", "v_res_fa_bed", "v_res_fh_wardrobe", "v_res_fa_wardrobe",
	};

	private int nextBlips, nextProbe;
	private bool wasDown;
	private int respawnAt;
	private readonly HashSet<string> logged = new HashSet<string>();
	private string probeCat;
	private int probeSince;

	public HeroHomesScript()
	{
		Interval = 0;
		Tick += OnTick;
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			PlayerState st = GssiLifeScript.Instance?.StateForMenu;
			if (st == null) return;
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists()) return;
			int now = Game.GameTime;
			if (now >= nextBlips) { nextBlips = now + 2000; Blips(st); }
			Respawn(st, me, now);
			if (now >= nextProbe) { nextProbe = now + 1000; Probe(st, me, now); }
		}
		catch (Exception ex) { GssiLog.Write("hero homes: tick " + ex.Message); }
	}

	private static void Blips(PlayerState st)
	{
		foreach (StoryBiz.Item it in StoryBiz.Items)
		{
			if (!it.House || !HeroHomes.Owned(st, it.Cat)) continue;
			int num = Function.Call<int>(Hash.GET_FIRST_BLIP_INFO_ID, it.Blip);
			while (Function.Call<bool>(Hash.DOES_BLIP_EXIST, num))
			{
				Vector3 c = Function.Call<Vector3>(Hash.GET_BLIP_INFO_ID_COORD, num);
				if (new Vector2(c.X - it.Pos.X, c.Y - it.Pos.Y).Length() < 4f)
				{
					Blip b = new Blip(num);
					if (b.Color != (BlipColor)OwnBlip.Black)
					{
						OwnBlip.Style(b);
						b.Name = "Дом: " + it.Name + " [Ваш]";
						b.IsShortRange = true;
					}
				}
				num = Function.Call<int>(Hash.GET_NEXT_BLIP_INFO_ID, it.Blip);
			}
		}
	}

	private void Respawn(PlayerState st, Ped me, int now)
	{
		bool down = me.IsDead || Function.Call<bool>(Hash.IS_PLAYER_BEING_ARRESTED, Game.Player.Handle, true);
		if (down) { wasDown = true; respawnAt = 0; return; }
		if (!wasDown) return;
		if (Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT) || Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS) || !Game.Player.CanControlCharacter) return;
		if (respawnAt == 0) { respawnAt = now + 2000; return; }
		if (now < respawnAt) return;
		wasDown = false;
		respawnAt = 0;
		if (Function.Call<bool>(Hash.GET_MISSION_FLAG)) return;
		if (!st.Data.TryGetValue(HeroHomes.RespawnKey, out string cat) || !HeroHomes.Owned(st, cat)) return;
		StoryBiz.Item it = StoryBiz.Find(cat);
		if (it == null || !it.House) return;
		if (me.Position.DistanceTo(it.Pos) < 120f) return;
		GoHome(it, me);
	}

	private static void GoHome(StoryBiz.Item it, Ped me)
	{
		Vector3 pos = it.Pos;
		float heading = 0f;
		Vector3 at = new Vector3(pos.X, pos.Y, pos.Z - 0.9f);

		OutputArgument node = new OutputArgument();
		if (Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE, pos.X, pos.Y, pos.Z, node, 1, 3.0f, 0))
		{
			Vector3 n = node.GetResult<Vector3>();
			Vector2 d = new Vector2(n.X - pos.X, n.Y - pos.Y);
			if (d.Length() > 0.5f) { d.Normalize(); at = new Vector3(pos.X + d.X * 2.2f, pos.Y + d.Y * 2.2f, pos.Z - 0.9f); }
		}
		heading = (float)(Math.Atan2(pos.Y - at.Y, pos.X - at.X) * 180.0 / Math.PI) - 90f;
		GTA.UI.Screen.FadeOut(400);
		Script.Wait(450);
		try
		{
			me.IsPositionFrozen = true;
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, at.X, at.Y, at.Z);
			int t0 = Game.GameTime;
			while (!Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me.Handle) && Game.GameTime - t0 < 3000) Script.Wait(50);
			OutputArgument gz = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, at.X, at.Y, at.Z + 1.5f, gz, false, false))
			{
				float g = gz.GetResult<float>();
				if (Math.Abs(g - at.Z) < 4f) at.Z = g;
			}
			me.PositionNoOffset = at;
			me.Heading = heading;
			GssiLog.Write("hero homes: respawn at " + it.Cat + " " + at.X.ToString("0.0", CultureInfo.InvariantCulture) + ", " + at.Y.ToString("0.0", CultureInfo.InvariantCulture) + ", " + at.Z.ToString("0.0", CultureInfo.InvariantCulture));
		}
		finally
		{
			me.IsPositionFrozen = false;
			GTA.UI.Screen.FadeIn(500);
		}
		GTA.UI.Notification.PostTicker("~g~" + it.Name + ":~s~ вы возрождены у своего дома", isImportant: false);
	}

	private void Probe(PlayerState st, Ped me, int now)
	{
		int interior = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle);
		if (interior == 0) { probeCat = null; return; }
		Vector3 p = me.Position;
		StoryBiz.Item home = null;
		foreach (StoryBiz.Item it in StoryBiz.Items)
		{
			if (it.House && new Vector2(p.X - it.Pos.X, p.Y - it.Pos.Y).Length() < 45f) { home = it; break; }
		}
		if (home == null) { probeCat = null; return; }
		if (probeCat != home.Cat) { probeCat = home.Cat; probeSince = now; return; }
		if (now - probeSince < 4000 || logged.Contains(home.Cat)) return;
		logged.Add(home.Cat);
		var found = new List<string>();
		foreach (string name in Known)
		{
			int h = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, p.X, p.Y, p.Z, 15f, Game.GenerateHash(name), false, false, false);
			if (h == 0) continue;
			Vector3 at = Function.Call<Vector3>(Hash.GET_ENTITY_COORDS, h, false);
			found.Add(name + "@" + at.DistanceTo(p).ToString("0", CultureInfo.InvariantCulture) + "m");
		}
		var hashes = new Dictionary<int, int>();
		try
		{
			foreach (Prop pr in World.GetNearbyProps(p, 10f)) { int hs = pr.Model.Hash; hashes[hs] = hashes.TryGetValue(hs, out int n) ? n + 1 : 1; }
		}
		catch { }
		var all = new List<string>();
		foreach (KeyValuePair<int, int> kv in hashes) { if (all.Count >= 60) break; all.Add(((uint)kv.Key).ToString(CultureInfo.InvariantCulture) + "x" + kv.Value); }
		GssiLog.Write("hero homes: " + home.Cat + " interior " + interior + (HeroHomes.Owned(st, home.Cat) ? " (куплен)" : "") + " known props near: " + (found.Count > 0 ? string.Join("; ", found) : "none")
			+ " | props within 10 m (hash x count): " + string.Join(" ", all));
	}
}
