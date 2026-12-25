using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class ChairSeat
{
	private readonly string ChairModel = "ex_prop_offchair_exec_02";

	private readonly string Dict = "anim@amb@office@boss@male@";

	private Prop chair;

	private Ped occupant;

	private Vector3 origin;

	private float yaw;

	internal bool Seated { get; private set; }

	internal bool Placed => chair != null && chair.Exists();

	internal ChairSeat()
	{
	}

	internal ChairSeat(string chairModel, string dict)
	{
		ChairModel = chairModel;
		Dict = dict;
	}

	internal void PlaceExact(Vector3 at, float yaw)
	{
		if (chair != null && chair.Exists())
		{
			return;
		}
		Model model = new Model(ChairModel);
		if (!model.IsInCdImage || !model.Request(3000))
		{
			GssiLog.Write("chair model missing " + ChairModel);
			return;
		}
		chair = World.CreateProp(model, at, new Vector3(0f, 0f, yaw), dynamic: false, placeOnGround: false);
		model.MarkAsNoLongerNeeded();
		if (chair != null)
		{
			chair.PositionNoOffset = at;
			chair.Rotation = new Vector3(0f, 0f, yaw);
			chair.IsPositionFrozen = true;
		}
	}

	internal void Place(Vector3 pos, float playerHeading)
	{
		if (chair != null && chair.Exists())
		{
			return;
		}
		Model model = new Model(ChairModel);
		if (!model.IsInCdImage || !model.Request(3000))
		{
			GssiLog.Write("chair model missing");
			return;
		}
		float groundHeight = World.GetGroundHeight(new Vector3(pos.X, pos.Y, pos.Z + 0.8f));
		float num = ((groundHeight > pos.Z - 2.5f && groundHeight < pos.Z + 0.8f) ? groundHeight : pos.Z);
		model.GetDimensions(out var min, out var _);
		Vector3 position = new Vector3(pos.X, pos.Y, num - min.Z);
		float z = playerHeading - 180f;
		chair = World.CreateProp(model, position, new Vector3(0f, 0f, z), dynamic: true, placeOnGround: false);
		model.MarkAsNoLongerNeeded();
		if (chair != null)
		{
			chair.Position = position;
			chair.Rotation = new Vector3(0f, 0f, z);
			chair.IsPositionFrozen = true;
		}
	}

	private bool Anchor()
	{
		if (chair == null || !chair.Exists())
		{
			return false;
		}
		Function.Call(Hash.REQUEST_ANIM_DICT, Dict);
		int num = Game.GameTime + 2000;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, Dict) && Game.GameTime < num)
		{
			Script.Yield();
		}
		if (Function.Call<float>(Hash.GET_ANIM_DURATION, Dict, "enter_chair") <= 0f)
		{
			return false;
		}
		Vector3 vector = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_ROTATION, Dict, "enter_chair", 0f, 0f, 0f, 0f, 0f, 0f, 0f, 2);
		yaw = chair.Rotation.Z - vector.Z;
		Vector3 vector2 = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_POSITION, Dict, "enter_chair", 0f, 0f, 0f, 0f, 0f, yaw, 0f, 2);
		origin = chair.Position - vector2;
		return true;
	}

	private int Play(Ped me, string clip)
	{
		int num = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, origin.X, origin.Y, origin.Z, 0f, 0f, yaw, 2);
		Function.Call(Hash.SET_SYNCHRONIZED_SCENE_HOLD_LAST_FRAME, num, true);
		Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, me, num, Dict, clip, 8f, -8f, 1028, 0, 1000f, 0);
		if (chair != null && chair.Exists())
		{
			Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, chair, num, clip + "_chair", Dict, 4f, -4f, 0, 1000f);
		}
		return num;
	}

	private static bool Wait(int scene, int maxMs, float phase)
	{
		int num = Game.GameTime + maxMs;
		while (Game.GameTime < num)
		{
			if (Function.Call<float>(Hash.GET_SYNCHRONIZED_SCENE_PHASE, scene) >= phase)
			{
				return true;
			}
			Script.Wait(0);
		}
		return false;
	}

	internal bool Sit(Ped me)
	{
		if (Seated)
		{
			return true;
		}
		if (!Anchor())
		{
			return false;
		}
		occupant = me;
		try
		{
			Seated = Wait(Play(me, "enter"), 6500, 0.95f) && Wait(Play(me, "computer_enter"), 4500, 0.53f);
			return Seated;
		}
		finally
		{
			if (!Seated)
			{
				ClearOccupant();
			}
		}
	}

	internal void StandUp(Ped me)
	{
		if (!Seated)
		{
			return;
		}
		Seated = false;
		try
		{
			if (me != null && me.Exists() && me == occupant && !me.IsDead && Placed)
			{
				Wait(Play(me, "computer_exit"), 4500, 0.98f);
				Wait(Play(me, "exit"), 6500, 0.98f);
			}
		}
		finally
		{
			ClearOccupant();
		}
	}

	private void ClearOccupant()
	{
		Ped ped = occupant;
		occupant = null;
		if (ped != null && ped.Exists() && !ped.IsDead)
		{
			ped.Task.ClearAll();
		}
	}

	internal void Abort()
	{
		Seated = false;
		ClearOccupant();
	}

	internal void Remove()
	{
		Abort();
		if (chair != null && chair.Exists())
		{
			chair.Delete();
		}
		chair = null;
	}
}
