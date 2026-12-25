using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class WallSafe
{
	private const string ArcadeDictionary = "anim_heist@arcade_property@arcade_safe_open@male@";

	private string Dictionary = "anim_heist@arcade_property@arcade_safe_open@male@";

	private bool office;

	private Prop door;

	private int model;

	private Vector3 doorPos;

	private float heading;

	private bool sceneAtDoor;

	private Ped player;

	private Action collect;

	private int stage;

	private int scene;

	private int timeout;

	private readonly List<Prop> piles = new List<Prop>();

	internal bool Active => stage != 0;

	internal Vector3 Door => doorPos;

	internal void ShowCash(int count, CashPile[] table, bool local)
	{
		if (table == null)
		{
			count = 0;
		}
		count = Math.Min(count, (table != null) ? table.Length : 0);
		while (piles.Count > count)
		{
			Prop prop = piles[piles.Count - 1];
			piles.RemoveAt(piles.Count - 1);
			if (prop != null && prop.Exists())
			{
				prop.Delete();
			}
		}
		while (piles.Count < count)
		{
			CashPile cashPile = table[piles.Count];
			Model model = new Model(cashPile.Model);
			if (!model.IsInCdImage || !model.Request(500))
			{
				break;
			}
			Vector3 vector = (local ? Function.Call<Vector3>(Hash.GET_OFFSET_FROM_COORD_AND_HEADING_IN_WORLD_COORDS, doorPos.X, doorPos.Y, doorPos.Z, heading, cashPile.X, cashPile.Y, cashPile.Z) : new Vector3(cashPile.X, cashPile.Y, cashPile.Z));
			Prop prop = Function.Call<Prop>(Hash.CREATE_OBJECT_NO_OFFSET, cashPile.Model, vector.X, vector.Y, vector.Z, false, false, false);
			model.MarkAsNoLongerNeeded();
			if (prop == null || !prop.Exists())
			{
				break;
			}
			prop.IsPersistent = true;
			prop.IsPositionFrozen = true;
			prop.IsCollisionEnabled = false;
			prop.Rotation = new Vector3(0f, 0f, local ? (heading + cashPile.Rot) : cashPile.Rot);
			piles.Add(prop);
		}
	}

	internal void Ensure(int doorModel, Vector3 at, float doorHeading, bool atDoor = false, string officeDictionary = null)
	{
		if (door != null && door.Exists() && this.model == doorModel && doorPos == at)
		{
			return;
		}
		Remove();
		this.model = doorModel;
		doorPos = at;
		heading = doorHeading;
		office = officeDictionary != null;
		Dictionary = (office ? officeDictionary : "anim_heist@arcade_property@arcade_safe_open@male@");
		sceneAtDoor = atDoor || office;
		Model model = new Model(doorModel);
		if (model.IsInCdImage && model.Request(1500))
		{
			Function.Call(Hash.CREATE_MODEL_HIDE_EXCLUDING_SCRIPT_OBJECTS, at.X, at.Y, at.Z, 2f, doorModel, true);
			door = Function.Call<Prop>(Hash.CREATE_OBJECT_NO_OFFSET, doorModel, at.X, at.Y, at.Z, false, false, false);
			model.MarkAsNoLongerNeeded();
			if (door == null || !door.Exists())
			{
				door = null;
				return;
			}
			door.IsPersistent = true;
			door.IsPositionFrozen = true;
			door.Rotation = new Vector3(0f, 0f, doorHeading);
		}
	}

	internal bool Start(Ped ped, Action commit)
	{
		if (Active)
		{
			return true;
		}
		if (door == null || !door.Exists())
		{
			return false;
		}
		player = ped;
		collect = commit;
		Function.Call(Hash.REQUEST_ANIM_DICT, Dictionary);
		timeout = Game.GameTime + 2500;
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
		if (menuOpen || Game.IsControlJustPressed(Control.FrontendCancel) || player == null || !player.Exists() || player.IsDead || player.IsInVehicle() || door == null || !door.Exists() || player.Position.DistanceTo(doorPos) > 4f)
		{
			Cancel();
		}
		else if (stage == 1)
		{
			if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, Dictionary))
			{
				if (Game.GameTime >= timeout)
				{
					Cancel();
				}
			}
			else if (Begin("safe_open"))
			{
				stage = 2;
			}
			else
			{
				GssiLog.Write("safe: open clip unavailable");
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
			Finish();
		}
		else
		{
			Action action = collect;
			collect = null;
			action?.Invoke();
			if (Begin("safe_close"))
			{
				stage = 3;
			}
			else
			{
				Finish();
			}
		}
	}

	private bool Begin(string arcadeClip)
	{
		string text = ((!office) ? arcadeClip : ((arcadeClip == "safe_open") ? "open" : "close"));
		string text2 = (office ? (text + "_door") : (text + "_safedoor"));
		if (Function.Call<float>(Hash.GET_ANIM_DURATION, Dictionary, text) <= 0f || Function.Call<float>(Hash.GET_ANIM_DURATION, Dictionary, text2) <= 0f)
		{
			return false;
		}
		Vector3 vector = (sceneAtDoor ? doorPos : Function.Call<Vector3>(Hash.GET_OFFSET_FROM_COORD_AND_HEADING_IN_WORLD_COORDS, doorPos.X, doorPos.Y, doorPos.Z, heading, 6.1535f, 1.2053f, -2.3696f));
		scene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, vector.X, vector.Y, vector.Z, 0f, 0f, sceneAtDoor ? heading : (heading - 270f), 2);
		if (scene < 0)
		{
			return false;
		}
		Function.Call(Hash.SET_SYNCHRONIZED_SCENE_HOLD_LAST_FRAME, scene, true);
		if (!Function.Call<bool>(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, door, scene, text2, Dictionary, 1.5f, -1.5f, 0, 1000f))
		{
			return false;
		}
		Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, player, scene, Dictionary, text, 1.5f, -1.5f, 13, 16, 1.5f, 0);
		timeout = Game.GameTime + (int)(Function.Call<float>(Hash.GET_ANIM_DURATION, Dictionary, text) * 1000f) + 2000;
		return true;
	}

	private void Finish()
	{
		stage = 0;
		if (player != null && player.Exists() && !player.IsDead)
		{
			player.Task.ClearAll();
		}
		ResetDoor();
		player = null;
	}

	private void ResetDoor()
	{
		if (!(door == null) && door.Exists())
		{
			string[] array = (office ? new string[2] { "open_door", "close_door" } : new string[2] { "safe_open_safedoor", "safe_close_safedoor" });
			foreach (string text in array)
			{
				Function.Call(Hash.STOP_ENTITY_ANIM, door, text, Dictionary, -1.5f);
			}
			door.Position = doorPos;
			door.Rotation = new Vector3(0f, 0f, heading);
		}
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
			if (flag)
			{
				ResetDoor();
			}
			player = null;
		}
	}

	internal void Remove()
	{
		Cancel();
		ShowCash(0, null, local: false);
		if (door != null && door.Exists())
		{
			door.Delete();
		}
		door = null;
		if (model != 0)
		{
			Function.Call(Hash.REMOVE_MODEL_HIDE, doorPos.X, doorPos.Y, doorPos.Z, 2f, model, false);
		}
		model = 0;
		Function.Call(Hash.REMOVE_ANIM_DICT, Dictionary);
	}
}
