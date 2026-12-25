using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class SafeScene
{
	private const string Dictionary = "anim@amb@office@boss@vault@left@male@";

	private Prop door;

	private Ped player;

	private Vector3 position;

	private Vector3 rotation;

	private Action collect;

	private int stage;

	private int scene;

	private int timeout;

	private bool fixedOrigin;

	private float fixedHeading;

	private Vector3 startPos;

	private float startHeading;

	internal bool Active => stage != 0;

	internal bool Start(Ped ped, Vector3 marker, Action commit)
	{
		return Start(ped, marker, commit, Vector3.Zero, float.NaN);
	}

	internal bool Start(Ped ped, Vector3 marker, Action commit, Vector3 origin, float originHeading)
	{
		if (Active)
		{
			return true;
		}
		Prop prop = Function.Call<Prop>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, marker.X, marker.Y, marker.Z, 2.5f, Game.GenerateHash("ba_prop_door_safe_02"), false, false, false);
		if (prop == null || !prop.Exists())
		{
			return false;
		}
		door = prop;
		position = door.Position;
		rotation = door.Rotation;
		fixedOrigin = origin != Vector3.Zero && !float.IsNaN(originHeading);
		if (fixedOrigin)
		{
			position = origin;
			fixedHeading = originHeading;
		}
		player = ped;
		startPos = ped.Position;
		startHeading = ped.Heading;
		collect = commit;
		Function.Call(Hash.REQUEST_ANIM_DICT, "anim@amb@office@boss@vault@left@male@");
		timeout = Game.GameTime + 2000;
		stage = 1;
		return true;
	}

	internal void Tick(bool menuOpen)
	{
		if (!Active)
		{
			return;
		}
		Game.DisableControlThisFrame(Control.Context);
		if (menuOpen || Game.IsControlJustPressed(Control.FrontendCancel) || player == null || !player.Exists() || player.IsDead || player.IsInVehicle() || door == null || !door.Exists() || player.Position.DistanceTo(position) > 3.5f)
		{
			Cancel();
		}
		else if (stage == 1)
		{
			if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, "anim@amb@office@boss@vault@left@male@"))
			{
				if (Game.GameTime >= timeout)
				{
					Cancel();
				}
			}
			else if (Begin("open", fixedOrigin ? fixedHeading : rotation.Z))
			{
				stage = 2;
			}
			else
			{
				Cancel();
			}
		}
		else if (Function.Call<float>(Hash.GET_SYNCHRONIZED_SCENE_PHASE, scene) < 0.95f)
		{
			if (Game.GameTime >= timeout)
			{
				Cancel();
			}
		}
		else if (stage == 3)
		{
			Cancel();
		}
		else
		{
			Action action = collect;
			collect = null;
			action();
			if (Begin("close", fixedOrigin ? fixedHeading : (rotation.Z + 100f)))
			{
				stage = 3;
			}
			else
			{
				Cancel();
			}
		}
	}

	private bool Begin(string clip, float heading)
	{
		float num = Function.Call<float>(Hash.GET_ANIM_DURATION, "anim@amb@office@boss@vault@left@male@", clip);
		if (num <= 0f || Function.Call<float>(Hash.GET_ANIM_DURATION, "anim@amb@office@boss@vault@left@male@", clip + "_door") <= 0f)
		{
			return false;
		}
		scene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, position.X, position.Y, position.Z, 0f, 0f, heading, 2);
		if (scene < 0)
		{
			return false;
		}
		Function.Call(Hash.SET_SYNCHRONIZED_SCENE_HOLD_LAST_FRAME, scene, true);
		if (!Function.Call<bool>(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, door, scene, clip + "_door", "anim@amb@office@boss@vault@left@male@", 8f, -8f, 0, 1000f))
		{
			return false;
		}
		Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, player, scene, "anim@amb@office@boss@vault@left@male@", clip, 8f, -8f, 0, 0, 1000f, 0);
		timeout = Game.GameTime + (int)(num * 1000f) + 1500;
		return true;
	}

	private void KeepFloor()
	{
		if (player == null || !player.Exists() || player.IsDead)
		{
			return;
		}
		Vector3 at = player.Position;
		if (Math.Abs(at.Z - startPos.Z) <= 0.6f && new Vector2(at.X - startPos.X, at.Y - startPos.Y).Length() <= 2.5f)
		{
			return;
		}
		player.IsPositionFrozen = true;
		player.PositionNoOffset = startPos;
		player.Heading = startHeading;
		int until = Game.GameTime + 3000;
		while (Game.GameTime < until && !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, player))
		{
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, startPos.X, startPos.Y, startPos.Z);
			Script.Yield();
		}
		player.IsPositionFrozen = false;
		GssiLog.Write("safe scene: player ended at " + at + ", returned to " + startPos);
	}

	internal void Cancel()
	{
		if (Active)
		{
			bool flag = stage > 1;
			stage = 0;
			collect = null;
			if (flag && player != null && player.Exists() && !player.IsDead)
			{
				player.Task.ClearAll();
			}
			if (flag && door != null && door.Exists())
			{
				Function.Call(Hash.STOP_ENTITY_ANIM, door, "open_door", "anim@amb@office@boss@vault@left@male@", -8f);
				Function.Call(Hash.STOP_ENTITY_ANIM, door, "close_door", "anim@amb@office@boss@vault@left@male@", -8f);
				door.Rotation = rotation;
			}
			if (flag)
			{
				KeepFloor();
			}
			door = null;
			player = null;
			Function.Call(Hash.REMOVE_ANIM_DICT, "anim@amb@office@boss@vault@left@male@");
		}
	}
}
