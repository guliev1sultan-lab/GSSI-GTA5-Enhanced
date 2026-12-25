using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal static class InteriorMapFix
{
	private const float JumpBuilding = 120f;
	private const float FrameJump = 30f;
	private const float SameBusiness = 300f;
	private const int StreetConfirmMs = 2500;
	private const int FreezeMs = 3000;

	private static Vector3 lastOutside;
	private static bool hasOutside;
	private static bool active;
	private static bool explicitEntry;
	private static bool locked;
	private static Vector2 fake;
	private static Vector2 delta;
	private static Vector3 anchor;
	private static bool needDelta;
	private static bool jumped;
	private static Vector3 prev;
	private static int freezeUntil;
	private static int streetSince = -1;
	private static int graceUntil;
	private static int logAt;
	private static int lastLogInterior;
	private static Vector3 lastLogPos;
	private static bool startUnlocked;
	private static int radarId, radarName, radarHeading;
	private static Vector3 radarPos;
	private static bool deltaFromPlayer;
	private static int deltaWaitSince = -1;

	internal static bool PauseMapOnly;

	internal static void Tick()
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;
		Vector3 pos = me.Position;
		int now = Game.GameTime;
		int interior = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me);
		if (!startUnlocked)
		{

			startUnlocked = true;
			Function.Call(Hash.UNLOCK_MINIMAP_POSITION);
			Function.Call(Hash.UNLOCK_MINIMAP_ANGLE);
		}

		if (Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS))
		{
			if (active || locked) Drop("switch");
			hasOutside = false;
			prev = Vector3.Zero;
			return;
		}
		bool frameJump = prev != Vector3.Zero && pos.DistanceTo(prev) > FrameJump;
		if (frameJump)
		{
			jumped = true;
			freezeUntil = now + FreezeMs;
			streetSince = -1;
		}
		prev = pos;

		if (interior == 0)
		{
			if (locked) { Function.Call(Hash.UNLOCK_MINIMAP_POSITION); locked = false; }
			if (streetSince < 0) streetSince = now;

			if (active && now - streetSince > StreetConfirmMs && now > freezeUntil && now > graceUntil) Drop("street");

			if (now > freezeUntil && now > graceUntil && !frameJump) { lastOutside = pos; hasOutside = true; }
		}
		else
		{
			streetSince = -1;
			if (!active)
			{
				Radar(interior); if (radarName == 574787398) { lastOutside = pos; hasOutside = true; jumped = false; return; }

				if (hasOutside && pos.DistanceTo(lastOutside) > JumpBuilding && !Function.Call<bool>(Hash.GET_MISSION_FLAG) && (pos.Z < -40f || (radarName != 0 && radarPos.Z < -40f)))
				{

					fake = new Vector2(lastOutside.X, lastOutside.Y);
					active = true;
					explicitEntry = false;
					needDelta = true;
					jumped = false;
					GssiLog.Write("map: auto building at " + fake + " (jump " + pos.DistanceTo(lastOutside).ToString("0") + " m)");
				}
				else if (!frameJump && now > freezeUntil)
				{

					lastOutside = pos;
					hasOutside = true;
				}
				jumped = false;
			}
			else if (jumped)
			{
				jumped = false;

				if (!explicitEntry && !needDelta && pos.DistanceTo(anchor) > SameBusiness) needDelta = true;
			}
		}

		if (interior != 0 && now > logAt)
		{
			logAt = now + 3000;

			if (interior != lastLogInterior || pos.DistanceTo(lastLogPos) > 5f)
			{
				lastLogInterior = interior;
				lastLogPos = pos;
				GssiLog.Write("inside pos int=" + interior + " " + pos.X.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " " + pos.Y.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " " + pos.Z.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " h " + me.Heading.ToString("0"));
			}
		}
		if (!active || interior == 0) return;
		if (deltaFromPlayer && !needDelta)
		{

			Radar(interior);
			if (radarName != 0) { deltaFromPlayer = false; needDelta = true; }
		}
		if (needDelta)
		{

			Radar(interior);
			if (radarName == 0)
			{
				if (deltaWaitSince < 0) deltaWaitSince = now;
				if (now - deltaWaitSince < 2500) return;
				deltaFromPlayer = true;
			}
			deltaWaitSince = -1;
			needDelta = false;
			anchor = pos;
			delta = new Vector2(fake.X - pos.X, fake.Y - pos.Y);

			if (radarName != 0 && (Math.Abs(radarPos.X) > 1f || Math.Abs(radarPos.Y) > 1f))
			{

				Vector2 a = OwnAnchor(radarName, out bool own) ? ownAnchor : new Vector2(radarPos.X, radarPos.Y);
				Vector2 byRoom = new Vector2(fake.X - a.X, fake.Y - a.Y);
				if (byRoom.Length() >= JumpBuilding) delta = byRoom;
				if (own) GssiLog.Write("map: own anchor " + a + " for interior name " + radarName);
			}

			if (delta.Length() < JumpBuilding) delta = Vector2.Zero;
			GssiLog.Write((explicitEntry ? "map: building at " : "map: auto building at ") + fake + ", shift " + delta);
		}
		float fx = pos.X + delta.X, fy = pos.Y + delta.Y;
		if (Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE))
		{

			if (locked) { Function.Call(Hash.UNLOCK_MINIMAP_POSITION); locked = false; }
			Radar(interior);
			if (radarName != 0)
			{
				Function.Call(Hash.SET_RADAR_AS_INTERIOR_THIS_FRAME, radarName, radarPos.X + delta.X, radarPos.Y + delta.Y, radarHeading, 0);
			}
			Function.Call(Hash.SET_FAKE_PAUSEMAP_PLAYER_POSITION_THIS_FRAME, fx, fy);
			return;
		}
		Function.Call(Hash.SET_FAKE_PAUSEMAP_PLAYER_POSITION_THIS_FRAME, fx, fy);

		Radar(interior);
		if (radarName != 0)
		{
			Function.Call(Hash.SET_RADAR_AS_INTERIOR_THIS_FRAME, radarName, radarPos.X + delta.X, radarPos.Y + delta.Y, radarHeading, 0);
		}
		Function.Call(Hash.HIDE_MINIMAP_EXTERIOR_MAP_THIS_FRAME);
		Function.Call(Hash.LOCK_MINIMAP_POSITION, fx, fy);
		locked = true;
	}

	private static void Radar(int interior)
	{

		if (interior == radarId && radarName != 0) return;
		bool firstRead = interior != radarId;
		radarId = interior;
		OutputArgument p = new OutputArgument();
		OutputArgument n = new OutputArgument();
		Function.Call(Hash.GET_INTERIOR_LOCATION_AND_NAMEHASH, interior, p, n);
		radarPos = p.GetResult<Vector3>();
		radarName = n.GetResult<int>();

		float rad = Function.Call<float>(Hash.GET_INTERIOR_HEADING, interior);
		radarHeading = (int)System.Math.Round(rad * 180.0 / System.Math.PI);
		if (radarName == 0 && !firstRead) return;
		GssiLog.Write("map: interior " + interior + " name=" + radarName + " origin=" + radarPos + " heading=" + rad.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " rad = " + radarHeading + " deg");
	}

	private static Vector2 ownAnchor;
	private static bool OwnAnchor(int name, out bool own)
	{
		own = true;
		switch (name)
		{
			case -1546631014: ownAnchor = new Vector2(891.8754f, -3246.281f); return true;
		}
		own = false;
		return false;
	}

	private static void Drop(string why)
	{
		if (locked || active) Function.Call(Hash.UNLOCK_MINIMAP_POSITION);
		if (active) GssiLog.Write("map: off (" + why + ")");
		locked = false;
		active = false;
		explicitEntry = false;
		needDelta = false;
		deltaFromPlayer = false;
		deltaWaitSince = -1;
		jumped = false;
	}

	internal static void Resume(Vector3 entrance)
	{
		fake = new Vector2(entrance.X, entrance.Y);
		lastOutside = entrance;
		hasOutside = true;
		active = true;
		explicitEntry = true;
		needDelta = true;
		jumped = false;
		graceUntil = Game.GameTime + 5000;
	}

	internal static void Cleanup()
	{
		Function.Call(Hash.UNLOCK_MINIMAP_POSITION);
		locked = false;
		active = false;
		explicitEntry = false;
		needDelta = false;
		deltaFromPlayer = false;
		deltaWaitSince = -1;
		jumped = false;
	}
}
