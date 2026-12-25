using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal static class ExteriorScenes
{
	internal sealed class GarageSite
	{
		public string Name;
		public Vector3 DoorA, DoorB;
		public Vector3 CarStart;
		public float CarHeading;
		public Vector3 CamP0, CamR0, CamP1, CamR1;
		public float CamF;
		public Vector3 WalkP0, WalkR0, WalkP1, WalkR1;
		public float WalkF;
		public Vector3 AnimPos, AnimRot;
		public string AnimName;

		public string AnimDict;
		public float WalkEnd;
		public bool NoShutter;

		public Vector3 ExitFoot, ExitCar;
		public float ExitFootHeading, ExitCarHeading;

		public Vector3 DoorCentre => new Vector3((DoorA.X + DoorB.X) * 0.5f, (DoorA.Y + DoorB.Y) * 0.5f, Math.Min(DoorA.Z, DoorB.Z));

		public Vector3 Outward
		{
			get
			{
				Vector3 d = CarStart - DoorCentre;
				d.Z = 0f;
				float l = d.Length();
				return l < 0.01f ? new Vector3(0f, 1f, 0f) : d / l;
			}
		}

		public float OutHeading => (CarHeading + 180f) % 360f;

		public Vector3 CarMarker => new Vector3(DoorCentre.X + Outward.X * 3.2f, DoorCentre.Y + Outward.Y * 3.2f, CarStart.Z + 1f);
	}

	private const string GarageDict = "anim@apt_trans@garage";

	private sealed class Shutter
	{
		public Prop P;
		public Vector3 Home;
		public float Lift;
		public float From, To;
		public int Start, Ms;
	}

	private static readonly Dictionary<string, Shutter> shutters = new Dictionary<string, Shutter>();
	private static readonly HashSet<string> scanned = new HashSet<string>();

	private static Shutter FindShutter(GarageSite s)
	{
		if (s.NoShutter) return null;
		if (shutters.TryGetValue(s.Name, out Shutter old) && old.P != null && old.P.Exists()) return old;
		Vector3 c = s.DoorCentre;
		bool log = scanned.Add(s.Name);
		Prop best = null;
		float bestD = 99f;
		Vector3 bestDim = Vector3.Zero;
		try
		{
			foreach (Prop p in World.GetNearbyProps(c, 7f))
			{
				if (p == null || !p.Exists()) continue;
				p.Model.GetDimensions(out Vector3 mn, out Vector3 mx);
				Vector3 dim = mx - mn;
				float w = Math.Max(dim.X, dim.Y), t = Math.Min(dim.X, dim.Y), h = dim.Z;
				float d = p.Position.DistanceTo2D(c);
				if (log) GssiLog.Write("exterior: shutter scan " + s.Name + ": model 0x" + ((uint)p.Model.Hash).ToString("X8") + " at " + p.Position + " size " + w.ToString("0.0") + "x" + t.ToString("0.0") + "x" + h.ToString("0.0") + " d " + d.ToString("0.0"));
				if (w < 2.4f || w > 8f || h < 1.8f || h > 6f || t > 1.0f || d > 3.5f) continue;
				if (d < bestD) { best = p; bestD = d; bestDim = dim; }
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("exterior: shutter scan failed " + ex.Message);
		}
		if (best == null)
		{
			if (log) GssiLog.Write("exterior: " + s.Name + " - no movable shutter (gate is part of the map, fade only like online)");
			return null;
		}
		var sh = new Shutter { P = best, Home = best.Position, Lift = bestDim.Z * 0.92f };
		shutters[s.Name] = sh;
		GssiLog.Write("exterior: " + s.Name + " shutter 0x" + ((uint)best.Model.Hash).ToString("X8") + " lift " + sh.Lift.ToString("0.0"));
		return sh;
	}

	private static float Ratio(Shutter s)
	{
		float k = s.Ms <= 0 ? 1f : Math.Min(1f, (Game.GameTime - s.Start) / (float)s.Ms);
		k = k * k * (3f - 2f * k);
		return s.From + (s.To - s.From) * k;
	}

	private static void MoveShutter(GarageSite site, float to, int ms)
	{
		Shutter s = FindShutter(site);
		if (s == null) return;
		s.From = Ratio(s);
		s.To = to;
		s.Start = Game.GameTime;
		s.Ms = ms;
		Apply(s);
	}

	private static void Apply(Shutter s)
	{
		if (s.P == null || !s.P.Exists()) return;
		float r = Ratio(s);
		Function.Call(Hash.FREEZE_ENTITY_POSITION, s.P.Handle, true);
		Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, s.P.Handle, s.Home.X, s.Home.Y, s.Home.Z + s.Lift * r, false, false, false);
	}

	internal static void Tick()
	{
		if (shutters.Count == 0) return;
		foreach (Shutter s in shutters.Values)
		{
			if (s.Ms > 0 && Game.GameTime - s.Start <= s.Ms + 50) Apply(s);
		}
	}

	internal static void Cleanup()
	{
		foreach (Shutter s in shutters.Values)
		{
			try
			{
				if (s.P != null && s.P.Exists()) Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, s.P.Handle, s.Home.X, s.Home.Y, s.Home.Z, false, false, false);
			}
			catch { }
		}
		shutters.Clear();
		Cams(false, null);
	}

	private static int camA, camB;

	private static void Cams(bool on, GarageSite s, bool walk = false, bool reverse = false, int ms = 5000)
	{
		if (camA != 0) { Function.Call(Hash.DESTROY_CAM, camA, false); camA = 0; }
		if (camB != 0) { Function.Call(Hash.DESTROY_CAM, camB, false); camB = 0; }
		if (!on)
		{
			Function.Call(Hash.RENDER_SCRIPT_CAMS, false, false, 0, true, false, 0);
			return;
		}
		Vector3 p0 = walk ? s.WalkP0 : s.CamP0, r0 = walk ? s.WalkR0 : s.CamR0, p1 = walk ? s.WalkP1 : s.CamP1, r1 = walk ? s.WalkR1 : s.CamR1;
		float f = walk ? s.WalkF : s.CamF;
		if (reverse) { Vector3 t = p0; p0 = p1; p1 = t; t = r0; r0 = r1; r1 = t; }
		camA = Function.Call<int>(Hash.CREATE_CAM_WITH_PARAMS, "DEFAULT_SCRIPTED_CAMERA", p0.X, p0.Y, p0.Z, r0.X, r0.Y, r0.Z, f, false, 2);
		camB = Function.Call<int>(Hash.CREATE_CAM_WITH_PARAMS, "DEFAULT_SCRIPTED_CAMERA", p1.X, p1.Y, p1.Z, r1.X, r1.Y, r1.Z, f, false, 2);
		Function.Call(Hash.SET_CAM_ACTIVE, camA, true);
		Function.Call(Hash.RENDER_SCRIPT_CAMS, true, false, 0, true, false, 0);
		Function.Call(Hash.SET_CAM_ACTIVE_WITH_INTERP, camB, camA, ms, 1, 1);
	}

	private static void Frame()
	{
		Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
		Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
		Tick();
		Script.Wait(0);
	}

	private static void Fade(bool outFade, int ms)
	{
		if (outFade) GTA.UI.Screen.FadeOut(ms); else GTA.UI.Screen.FadeIn(ms);
		int until = Game.GameTime + ms + 150;
		while (Game.GameTime < until) Frame();
	}

	private static void Sound(string name)
	{
		Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, name, "GTAO_Script_Doors_Faded_Screen_Sounds", true);
	}

	private static Vector3 Fwd(float heading)
	{
		double r = heading * Math.PI / 180.0;
		return new Vector3((float)-Math.Sin(r), (float)Math.Cos(r), 0f);
	}

	internal static bool CarIn(GarageSite s, Vehicle v)
	{
		if (s == null || v == null || !v.Exists()) return false;
		try
		{
			GssiLog.Write("exterior: car in " + s.Name);
			Fade(true, 300);
			v.Position = s.CarStart;
			v.Heading = s.CarHeading;
			Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v.Handle, 5f);
			Vector3 pos = v.Position;
			Function.Call(Hash.SET_ENTITY_COLLISION, v.Handle, false, false);
			Function.Call(Hash.FREEZE_ENTITY_POSITION, v.Handle, true);
			Cams(true, s, ms: 5000);
			if (!s.NoShutter) Sound("Garage_Door_Open");
			MoveShutter(s, 1f, 1600);
			Fade(false, 300);
			Vector3 fwd = Fwd(s.CarHeading);
			Vector3 dc = s.DoorCentre;
			float need = new Vector2(dc.X - pos.X, dc.Y - pos.Y).Length() + 2.5f;
			float gone = 0f;
			int t0 = Game.GameTime, last = t0;
			while (gone < need && Game.GameTime - t0 < 6000)
			{
				int now = Game.GameTime;
				float dt = Math.Min(0.1f, (now - last) / 1000f);
				last = now;
				float k = Math.Min(1f, (now - t0) / 3000f);
				float speed = 1.75f + (3.75f - 1.75f) * k * k * (3f - 2f * k);
				gone += speed * dt;
				Vector3 p = pos + fwd * gone;
				Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, v.Handle, p.X, p.Y, p.Z, false, false, false);
				Frame();
			}
			Fade(true, 500);
			Function.Call(Hash.SET_ENTITY_COLLISION, v.Handle, true, true);
			Function.Call(Hash.FREEZE_ENTITY_POSITION, v.Handle, false);
			Cams(false, s);
			MoveShutter(s, 0f, 0);
			return true;
		}
		catch (Exception ex)
		{
			GssiLog.Write("exterior: car in failed " + ex.Message);
			try
			{
				Function.Call(Hash.SET_ENTITY_COLLISION, v.Handle, true, true);
				Function.Call(Hash.FREEZE_ENTITY_POSITION, v.Handle, false);
			}
			catch { }
			Cams(false, s);
			return false;
		}
	}

	internal static bool CarOut(GarageSite s, Vehicle v)
	{
		if (s == null || v == null || !v.Exists()) return false;
		try
		{
			GssiLog.Write("exterior: car out " + s.Name);
			Vector3 o = s.Outward;
			Vector3 end = s.CarStart + o * 2f;

			v.Position = end;
			v.Heading = s.OutHeading;
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, end.X, end.Y, end.Z);
			int until = Game.GameTime + 4000;
			while (!Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, v.Handle) && Game.GameTime < until) Frame();
			Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v.Handle, 5f);
			float z = v.Position.Z;
			Vector3 dc = s.DoorCentre;
			Vector3 from = new Vector3(dc.X - o.X * 3f, dc.Y - o.Y * 3f, z);
			Vector3 to = new Vector3(end.X, end.Y, z);
			Function.Call(Hash.SET_ENTITY_COLLISION, v.Handle, false, false);
			Function.Call(Hash.FREEZE_ENTITY_POSITION, v.Handle, true);
			Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, v.Handle, from.X, from.Y, from.Z, false, false, false);
			v.Heading = s.OutHeading;
			v.IsEngineRunning = true;
			MoveShutter(s, 1f, 0);
			Cams(true, s, reverse: true, ms: 4500);
			if (!s.NoShutter) Sound("Garage_Door_Open");
			Fade(false, 400);
			float need = new Vector2(to.X - from.X, to.Y - from.Y).Length();
			Vector3 fwd = Fwd(s.OutHeading);
			float gone = 0f;
			int t0 = Game.GameTime, last = t0;
			while (gone < need && Game.GameTime - t0 < 7000)
			{
				int now = Game.GameTime;
				float dt = Math.Min(0.1f, (now - last) / 1000f);
				last = now;
				float k = Math.Min(1f, (now - t0) / 2500f);
				gone += (1.75f + 2f * k) * dt;
				Vector3 p = from + fwd * gone;
				Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, v.Handle, p.X, p.Y, p.Z, false, false, false);
				Frame();
			}
			Function.Call(Hash.SET_ENTITY_COLLISION, v.Handle, true, true);
			Function.Call(Hash.FREEZE_ENTITY_POSITION, v.Handle, false);
			Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v.Handle, 5f);
			v.Velocity = fwd * 3f;
			Function.Call(Hash.RENDER_SCRIPT_CAMS, false, true, 900, true, false, 0);
			Script.Wait(0);
			if (camA != 0) { Function.Call(Hash.DESTROY_CAM, camA, false); camA = 0; }
			if (camB != 0) { Function.Call(Hash.DESTROY_CAM, camB, false); camB = 0; }
			MoveShutter(s, 0f, 1800);
			return true;
		}
		catch (Exception ex)
		{
			GssiLog.Write("exterior: car out failed " + ex.Message);
			try
			{
				Function.Call(Hash.SET_ENTITY_COLLISION, v.Handle, true, true);
				Function.Call(Hash.FREEZE_ENTITY_POSITION, v.Handle, false);
			}
			catch { }
			Cams(false, s);
			return false;
		}
	}

	internal static bool WalkIn(GarageSite s, Ped me)
	{
		if (s == null || me == null || !me.Exists() || string.IsNullOrEmpty(s.AnimName)) return false;
		string dict = string.IsNullOrEmpty(s.AnimDict) ? GarageDict : s.AnimDict;
		Function.Call(Hash.REQUEST_ANIM_DICT, dict);
		int until = Game.GameTime + 2000;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict) && Game.GameTime < until) Script.Wait(0);
		if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict))
		{
			GssiLog.Write("exterior: walk in " + s.Name + " - anim dict not loaded, plain enter");
			return false;
		}
		int scene = -1;
		try
		{
			GssiLog.Write("exterior: walk in " + s.Name);
			Vector3 ip = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_POSITION, dict, s.AnimName, s.AnimPos.X, s.AnimPos.Y, s.AnimPos.Z, s.AnimRot.X, s.AnimRot.Y, s.AnimRot.Z, 0f, 2);
			Vector3 ir = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_ROTATION, dict, s.AnimName, s.AnimPos.X, s.AnimPos.Y, s.AnimPos.Z, s.AnimRot.X, s.AnimRot.Y, s.AnimRot.Z, 0f, 2);
			if (ip == Vector3.Zero || ip.DistanceTo(s.AnimPos) > 3f) { ip = s.AnimPos; ir = s.AnimRot; }
			Cams(true, s, walk: true, ms: 4000);
			Function.Call(Hash.TASK_GO_STRAIGHT_TO_COORD, me.Handle, ip.X, ip.Y, ip.Z, 1f, 3000, ir.Z, 0.1f);
			int t0 = Game.GameTime;
			while (me.Position.DistanceTo2D(ip) > 0.35f && Game.GameTime - t0 < 3200) Frame();
			scene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, s.AnimPos.X, s.AnimPos.Y, s.AnimPos.Z, s.AnimRot.X, s.AnimRot.Y, s.AnimRot.Z, 2);
			Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, me.Handle, scene, dict, s.AnimName, 4f, -4f, 0, 0, 1000f, 0);
			bool opened = false;
			t0 = Game.GameTime;
			while (Game.GameTime - t0 < 5000)
			{
				float ph = Function.Call<bool>(Hash.IS_SYNCHRONIZED_SCENE_RUNNING, scene) ? Function.Call<float>(Hash.GET_SYNCHRONIZED_SCENE_PHASE, scene) : 1f;
				if (!opened && ph >= 0.1f)
				{
					opened = true;
					if (!s.NoShutter) Sound("Garage_Door_Open");
					MoveShutter(s, 0.45f, 1500);
				}
				if (ph >= (s.WalkEnd > 0f ? s.WalkEnd : 0.45f)) break;
				Frame();
			}
			Fade(true, 500);
			Function.Call(Hash.CLEAR_PED_TASKS_IMMEDIATELY, me.Handle);
			Cams(false, s);
			MoveShutter(s, 0f, 0);
			Function.Call(Hash.REMOVE_ANIM_DICT, dict);
			return true;
		}
		catch (Exception ex)
		{
			GssiLog.Write("exterior: walk in failed " + ex.Message);
			Cams(false, s);
			return false;
		}
	}

	internal static readonly GarageSite[] AutoShops = new GarageSite[5]
	{
		new GarageSite
		{
			Name = "auto shop Mission Row",
			DoorA = new Vector3(488.30176f, -896.9004f, 24.8533f), DoorB = new Vector3(488.32303f, -892.7372f, 26.763819f),
			CarStart = new Vector3(494.0564f, -894.8048f, 24.7491f), CarHeading = 90.4914f,
			CamP0 = new Vector3(489.4361f, -894.9392f, 35.6433f), CamR0 = new Vector3(-85.3787f, 0.1425f, -90.2019f),
			CamP1 = new Vector3(489.4505f, -894.9392f, 34.6432f), CamR1 = new Vector3(-89.1722f, 0.1425f, -90.2019f), CamF = 47.319f,
			WalkP0 = new Vector3(488.4486f, -893.36f, 25.3835f), WalkR0 = new Vector3(-0.6473f, 0.0003f, 172.6925f),
			WalkP1 = new Vector3(488.4122f, -893.6423f, 25.3794f), WalkR1 = new Vector3(0.1603f, 0.0201f, 172.7169f), WalkF = 33.1011f,
			AnimPos = new Vector3(488.413f, -895.15f, 24.75f), AnimRot = new Vector3(0f, 0f, -180f), AnimName = "gar_open_1_left",
			ExitFoot = new Vector3(490.1025f, -894.7929f, 24.74f), ExitFootHeading = 270.35f, ExitCar = new Vector3(496.2674f, -895.2114f, 24.5897f), ExitCarHeading = 359.5538f
		},
		new GarageSite
		{
			Name = "auto shop Strawberry",
			DoorA = new Vector3(-149.6184f, -1341.0222f, 28.9074f), DoorB = new Vector3(-145.0549f, -1340.4674f, 30.5574f),
			CarStart = new Vector3(-147.2083f, -1345.2749f, 28.7559f), CarHeading = 0.6857f,
			CamP0 = new Vector3(-147.4761f, -1341.6118f, 42.8117f), CamR0 = new Vector3(-87.8327f, 0.1252f, 179.9003f),
			CamP1 = new Vector3(-147.4761f, -1341.6366f, 42.1584f), CamR1 = new Vector3(-87.8327f, 0.1252f, 179.9003f), CamF = 31.4376f,
			WalkP0 = new Vector3(-148.8068f, -1342.0701f, 30.7246f), WalkR0 = new Vector3(-34.2644f, -0.0028f, -60.8442f),
			WalkP1 = new Vector3(-148.5539f, -1341.93f, 30.5286f), WalkR1 = new Vector3(-29.8713f, -0.0028f, -66.758f), WalkF = 32.2852f,
			AnimPos = new Vector3(-147.294f, -1341.401f, 29.079f), AnimRot = new Vector3(0f, 0f, 90f), AnimName = "gar_open_1_right",
			ExitFoot = new Vector3(-147.065f, -1342.0518f, 28.9133f), ExitFootHeading = 181.44f, ExitCar = new Vector3(-145.7606f, -1346.8221f, 28.7008f), ExitCarHeading = 179.2141f
		},
		new GarageSite
		{
			Name = "auto shop Rancho",
			DoorA = new Vector3(231.43645f, -1874.8008f, 25.55129f), DoorB = new Vector3(234.2596f, -1871.3091f, 27.628351f),
			CarStart = new Vector3(236.3819f, -1876.3363f, 25.3664f), CarHeading = 49.5846f,
			CamP0 = new Vector3(233.3552f, -1873.8276f, 36.9918f), CamR0 = new Vector3(-79.1643f, -0.1211f, -129.8822f),
			CamP1 = new Vector3(233.5042f, -1873.9519f, 35.9422f), CamR1 = new Vector3(-80.9424f, -0.1211f, -129.8822f), CamF = 45.6248f,
			WalkP0 = new Vector3(232.6328f, -1874.2069f, 26.443f), WalkR0 = new Vector3(-21.7924f, 0.0013f, -18.5176f),
			WalkP1 = new Vector3(232.7041f, -1873.9943f, 26.4045f), WalkR1 = new Vector3(-8.5978f, 0.0013f, -18.5176f), WalkF = 35.3225f,
			AnimPos = new Vector3(233.075f, -1873.188f, 25.563f), AnimRot = new Vector3(-4.32f, 0f, 167.76f), AnimName = "gar_open_1_left",
			ExitFoot = new Vector3(234.794f, -1874.4448f, 25.4964f), ExitFootHeading = 231.45f, ExitCar = new Vector3(238.091f, -1878.5231f, 25.2772f), ExitCarHeading = 318.5577f
		},
		new GarageSite
		{
			Name = "auto shop Burton",
			DoorA = new Vector3(-173.46794f, -35.72792f, 51.21305f), DoorB = new Vector3(-172.00858f, -31.398167f, 54.74356f),
			CarStart = new Vector3(-167.7497f, -35.4431f, 51.5349f), CarHeading = 70.3923f,
			CamP0 = new Vector3(-171.712f, -34.102f, 55.0434f), CamR0 = new Vector3(-75.1224f, -0.0292f, -108.9881f),
			CamP1 = new Vector3(-171.66f, -34.1199f, 54.7362f), CamR1 = new Vector3(-79.8577f, -0.0292f, -108.9881f), CamF = 56.1554f,
			WalkP0 = new Vector3(-171.5194f, -36.1929f, 51.856f), WalkR0 = new Vector3(-3.0092f, -0.0019f, 21.9527f),
			WalkP1 = new Vector3(-171.757f, -35.6036f, 51.825f), WalkR1 = new Vector3(0.3106f, -0.0019f, 21.9527f), WalkF = 27.0608f,
			AnimPos = new Vector3(-172.462f, -33.763f, 51.213f), AnimRot = new Vector3(0f, 0f, 166.32f), AnimName = "gar_open_1_right",
			ExitFoot = new Vector3(-170.2913f, -34.3022f, 51.3549f), ExitFootHeading = 253.075f, ExitCar = new Vector3(-163.4841f, -30.7421f, 51.7085f), ExitCarHeading = 158.9757f
		},
		new GarageSite
		{
			Name = "auto shop La Mesa",
			DoorA = new Vector3(758.52264f, -679.63153f, 27.97869f), DoorB = new Vector3(758.5227f, -675.6404f, 29.39465f),
			CarStart = new Vector3(765.1f, -677.7876f, 27.7726f), CarHeading = 90.5946f,
			CamP0 = new Vector3(759.4226f, -677.9504f, 39.5003f), CamR0 = new Vector3(-85.5862f, 0.0742f, -89.9097f),
			CamP1 = new Vector3(759.4663f, -677.9504f, 38.4264f), CamR1 = new Vector3(-87.7742f, 0.0742f, -89.9097f), CamF = 43.5114f,
			WalkP0 = new Vector3(759.2274f, -676.1144f, 28.4832f), WalkR0 = new Vector3(1.6526f, -0.0281f, 163.8247f),
			WalkP1 = new Vector3(759.1586f, -676.3341f, 28.4767f), WalkR1 = new Vector3(-1.2492f, -0.0281f, 162.718f), WalkF = 35.9236f,
			AnimPos = new Vector3(758.865f, -677.805f, 27.851f), AnimRot = new Vector3(0f, 0f, -169.56f), AnimName = "gar_open_1_left",
			ExitFoot = new Vector3(759.8251f, -677.7496f, 27.8368f), ExitFootHeading = 269f, ExitCar = new Vector3(766.5528f, -677.0346f, 27.7239f), ExitCarHeading = 180.0686f
		}
	};
}
