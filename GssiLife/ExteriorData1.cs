using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal static class ExteriorData1
{

	internal sealed class DoorScene
	{
		public string Name;
		public Vector3 Point;
		public float ExitHeading;
		public Vector3 CamP, CamR;
		public float CamF;
	}

	private static DoorScene D(string name, float px, float py, float pz, float exitH, float cx, float cy, float cz, float rx, float ry, float rz, float fov)
	{
		return new DoorScene { Name = name, Point = new Vector3(px, py, pz), ExitHeading = exitH, CamP = new Vector3(cx, cy, cz), CamR = new Vector3(rx, ry, rz), CamF = fov };
	}

	internal static readonly DoorScene[] Clubhouses = new DoorScene[12]
	{
		D("clubhouse Great Chaparral", 46.8286f, 2789.5867f, 56.8783f, 322f, 47.483208f, 2788.058f, 58.452034f, -1.609905f, -0.050702f, 26.16432f, 38f),
		D("clubhouse Sandy Shores", 1738.004f, 3708.644f, 33.136f, -159f, 1734.8202f, 3709.049f, 34.539253f, 1.492825f, -0.085494f, -94.46148f, 21f),
		D("clubhouse Paleto SW", -342.36f, 6065.496f, 30.509f, 135f, -343.99777f, 6067.1284f, 32.25699f, -6.1195f, 0.116859f, -129.04971f, 18f),
		D("clubhouse Del Perro", -1472.1595f, -919.8719f, 9.025f, 230f, -1473.2317f, -921.6639f, 10.42345f, -2.428516f, -0.032469f, -22.644066f, 43f),
		D("clubhouse Rancho", 253.86f, -1809.132f, 26.154f, -132f, 254.94388f, -1807.3206f, 27.628801f, -0.252823f, -0.200463f, 145.1105f, 24f),
		D("clubhouse Pillbox Hill", 38.108315f, -1029.5714f, 28.5669f, 67f, 36.916344f, -1030.8391f, 30.251883f, -4.955771f, -0.072793f, -23.51704f, 34f),
		D("clubhouse Grapeseed", 2472.108f, 4110.74f, 37.065f, -112f, 2472.7632f, 4112.579f, 38.881607f, -7.489403f, 0.048921f, 161.9735f, 25f),
		D("clubhouse Paleto NE", -39.385f, 6420.715f, 30.683f, 45f, -40.147297f, 6419.2593f, 32.26235f, -1.430565f, 0.008784f, -37.568604f, 31f),
		D("clubhouse Vespucci Beach", -1135.159f, -1568.442f, 3.408f, 35f, -1133.1603f, -1567.4343f, 5.008084f, -0.669292f, -0.082458f, 127.09876f, 27f),
		D("clubhouse La Mesa", 939.6199f, -1458.8795f, 30.4678f, 180f, 941.2058f, -1458.3849f, 31.99033f, -2.881305f, 0.069815f, 111.23191f, 39f),
		D("clubhouse Downtown Vinewood", 189.78f, 309.55f, 104.39f, 5f, 187.24655f, 309.1672f, 106.12668f, -4.899244f, 0.092152f, -80.15679f, 21f),
		D("clubhouse Hawick", -22.05f, -191.6f, 51.35f, -20f, -24.885988f, -190.96452f, 53.101295f, -10.212523f, 0.071275f, -93.717575f, 31f)
	};

	internal static readonly DoorScene[] AgencyDoors = new DoorScene[4]
	{
		D("agency Little Seoul", -591.11f, -707.96f, 35.28f, 0f, -593.1803f, -707.8593f, 36.9035f, -1.1097f, 0f, -67.8809f, 50f),
		D("agency Vespucci", -1038.72f, -758.01f, 18.84f, 84.5842f, -1038.8821f, -754.9689f, 20.5991f, -6.0146f, 0f, 162.9787f, 50f),
		D("agency Rockford", -1019.17f, -414.74f, 38.62f, 30.3629f, -1017.1765f, -413.6804f, 40.1999f, -2.1579f, 0f, 94.9047f, 50f),
		D("agency Hawick", 391.31f, -75.76f, 67.18f, 160.8567f, 389.5125f, -75.0849f, 68.9734f, -5.837f, 0f, -136.1508f, 50f)
	};

	private static int cam;

	private static void CamOff(bool smooth)
	{
		Function.Call(Hash.RENDER_SCRIPT_CAMS, false, smooth, smooth ? 600 : 0, true, false, 0);
		if (cam != 0) { Function.Call(Hash.DESTROY_CAM, cam, false); cam = 0; }
	}

	private static void CamOn(DoorScene d)
	{
		if (cam != 0) { Function.Call(Hash.DESTROY_CAM, cam, false); cam = 0; }
		cam = Function.Call<int>(Hash.CREATE_CAM_WITH_PARAMS, "DEFAULT_SCRIPTED_CAMERA", d.CamP.X, d.CamP.Y, d.CamP.Z, d.CamR.X, d.CamR.Y, d.CamR.Z, d.CamF, false, 2);
		Function.Call(Hash.SET_CAM_ACTIVE, cam, true);
		Function.Call(Hash.RENDER_SCRIPT_CAMS, true, false, 0, true, false, 0);
	}

	private static void Frame()
	{
		Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
		Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
		ExteriorScenes.Tick();
		Script.Wait(0);
	}

	private static void Walk(Ped me, float heading, float metres, int ms)
	{
		Vector3 f = new Vector3((float)-Math.Sin(heading * Math.PI / 180.0), (float)Math.Cos(heading * Math.PI / 180.0), 0f);
		Vector3 p = me.Position + f * metres;
		Function.Call(Hash.TASK_GO_STRAIGHT_TO_COORD, me.Handle, p.X, p.Y, p.Z, 1f, ms + 500, heading, 0.1f);
		int until = Game.GameTime + ms;
		while (Game.GameTime < until) Frame();
	}

	internal static bool DoorIn(DoorScene d, Ped me)
	{
		if (d == null || me == null || !me.Exists() || me.IsDead || me.IsInVehicle()) return false;
		try
		{
			GssiLog.Write("exterior: door in " + d.Name);
			float inH = (d.ExitHeading + 180f) % 360f;
			me.Position = new Vector3(d.Point.X, d.Point.Y, d.Point.Z + 1f);
			me.Heading = inH;
			CamOn(d);
			Walk(me, inH, 1.6f, 1300);
			GTA.UI.Screen.FadeOut(450);
			int until = Game.GameTime + 600;
			while (Game.GameTime < until) Frame();
			Function.Call(Hash.CLEAR_PED_TASKS_IMMEDIATELY, me.Handle);
			CamOff(false);
			return true;
		}
		catch (Exception ex)
		{
			GssiLog.Write("exterior: door in failed " + ex.Message);
			CamOff(false);
			return false;
		}
	}

	internal static bool DoorOut(DoorScene d, Ped me)
	{
		if (d == null || me == null || !me.Exists() || me.IsDead) return false;
		try
		{
			GssiLog.Write("exterior: door out " + d.Name);
			Vector3 at = new Vector3(d.Point.X, d.Point.Y, d.Point.Z + 1f);
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, at.X, at.Y, at.Z);
			me.IsPositionFrozen = true;
			me.Position = at;
			me.Heading = d.ExitHeading;
			int until = Game.GameTime + 4000;
			while (!Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me.Handle) && Game.GameTime < until) Frame();
			me.IsPositionFrozen = false;
			CamOn(d);
			GTA.UI.Screen.FadeIn(450);
			Walk(me, d.ExitHeading, 1.8f, 1400);
			Function.Call(Hash.CLEAR_PED_TASKS, me.Handle);
			CamOff(true);
			return true;
		}
		catch (Exception ex)
		{
			GssiLog.Write("exterior: door out failed " + ex.Message);
			try { me.IsPositionFrozen = false; } catch { }
			CamOff(false);
			GTA.UI.Screen.FadeIn(400);
			return false;
		}
	}

	private static ExteriorScenes.GarageSite A(string name, float ax, float ay, float az, float bx, float by, float bz, float sx, float sy, float sz, float h,
		float cx, float cy, float cz, float rx, float ry, float rz)
	{
		return new ExteriorScenes.GarageSite
		{
			Name = name,
			DoorA = new Vector3(ax, ay, az), DoorB = new Vector3(bx, by, bz),
			CarStart = new Vector3(sx, sy, sz), CarHeading = h,
			CamP0 = new Vector3(cx, cy, cz), CamR0 = new Vector3(rx, ry, rz), CamP1 = new Vector3(cx, cy, cz), CamR1 = new Vector3(rx, ry, rz), CamF = 50f,
			NoShutter = true
		};
	}

	internal static readonly ExteriorScenes.GarageSite[] AgencyGarages = new ExteriorScenes.GarageSite[4]
	{
		A("agency garage Little Seoul", -614.9235f, -736.2521f, 26.88276f, -614.9235f, -740.2846f, 30.055063f, -621.3941f, -738.3404f, 26.4838f, 271.1021f, -623.9554f, -733.9899f, 29.3033f, -10.1155f, 0f, -109.0837f),
		A("agency garage Vespucci", -991.0212f, -763.97107f, 14.772817f, -983.22906f, -763.99115f, 17.870977f, -987.0657f, -771.4231f, 15.031f, 359.9032f, -991.2945f, -774.3544f, 20.2359f, -22.2745f, 0f, -24.5955f),
		A("agency garage Rockford", -1028.9136f, -410.96973f, 32.287163f, -1032.7822f, -412.94595f, 35.47135f, -1033.7303f, -406.1613f, 32.2732f, 206.9174f, -1031.2848f, -403.1543f, 34.5765f, -13.4359f, 0f, -175.134f),
		A("agency garage Hawick", 356.52747f, -79.62252f, 66.108696f, 360.318f, -68.95592f, 69.321915f, 366.6149f, -77.1692f, 66.3368f, 71.2684f, 364.055f, -81.0363f, 69.9697f, -21.4127f, 0f, 44.646f)
	};

	private static ExteriorScenes.GarageSite Office(int loc)
	{
		Vector3 door = OfficeGarageCatalog.StreetMarker(loc);
		float exitH;
		Vector3 start = OfficeGarageCatalog.StreetExit(loc, out exitH);
		float inH = ((exitH + 180f) % 360f + 360f) % 360f;
		Vector3 o = start - door;
		o.Z = 0f;
		o = o.Length() < 0.1f ? new Vector3(0f, 1f, 0f) : o / o.Length();
		Vector3 perp = new Vector3(-o.Y, o.X, 0f);
		float yaw = ((inH + 180f) % 360f);
		if (yaw > 180f) yaw -= 360f;
		Vector3 top = new Vector3(door.X + o.X * 2f, door.Y + o.Y * 2f, door.Z + 10f);
		return new ExteriorScenes.GarageSite
		{
			Name = "office garage " + loc,
			DoorA = door - perp * 2.5f, DoorB = door + perp * 2.5f + new Vector3(0f, 0f, 2.5f),
			CarStart = start, CarHeading = inH,
			CamP0 = top, CamR0 = new Vector3(-86f, 0f, yaw), CamP1 = top - new Vector3(0f, 0f, 1f), CamR1 = new Vector3(-88f, 0f, yaw), CamF = 45f,
			NoShutter = true
		};
	}

	private static ExteriorScenes.GarageSite[] officeGarages;

	internal static ExteriorScenes.GarageSite OfficeGarage(int loc)
	{
		if (loc < 0 || loc > 3) return null;
		if (officeGarages == null)
		{
			var list = new ExteriorScenes.GarageSite[4];
			for (int i = 0; i < 4; i++) list[i] = Office(i);
			officeGarages = list;
		}
		return officeGarages[loc];
	}
}
