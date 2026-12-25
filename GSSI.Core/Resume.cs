using System;
using System.Runtime.Serialization;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Ui;

namespace GSSI.Core;

public static class Resume
{
	[DataContract]
	public class Spot
	{
		[DataMember(Order = 0)]
		public float X;

		[DataMember(Order = 1)]
		public float Y;

		[DataMember(Order = 2)]
		public float Z;

		[DataMember(Order = 3)]
		public float Heading;
	}

	private const string File = "lastpos.json";

	private static float nextSave;

	private static float readyAt = -1f;

	private static bool decided;

	private static Vector3 lastSaved;

	public static void Tick(bool enabled)
	{
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists() || character.IsDead)
		{
			return;
		}
		float time = GSSI.Ui.Ui.Time;
		if (!decided)
		{
			if (Function.Call<bool>(Hash.GET_IS_LOADING_SCREEN_ACTIVE) || Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT) || Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS))
			{
				readyAt = -1f;
			}
			else if (readyAt < 0f)
			{
				readyAt = time + 2f;
			}
			else if (!(time < readyAt))
			{
				decided = true;
				if (enabled)
				{
					TryRestore(character);
				}
				nextSave = time + 30f;
			}
		}
		else
		{
			if (time < nextSave)
			{
				return;
			}
			nextSave = time + 30f;
			if (!Function.Call<bool>(Hash.GET_MISSION_FLAG) && Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, character) == 0)
			{
				Vector3 position = character.Position;

				OutputArgument gzSave = new OutputArgument();
				bool onGround = !character.IsFalling && !character.IsRagdoll && !character.IsInAir
					&& Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, position.X, position.Y, position.Z + 0.5f, gzSave, false, false)
					&& position.Z - gzSave.GetResult<float>() < 3f;
				if (onGround && !(position.DistanceTo(lastSaved) < 15f))
				{
					lastSaved = position;
					Storage.Save("lastpos.json", new Spot
					{
						X = position.X,
						Y = position.Y,
						Z = position.Z,
						Heading = character.Heading
					});
				}
			}
		}
	}

	private static void TryRestore(Ped p)
	{
		if (Game.GameTime > 360000 || Function.Call<bool>(Hash.GET_MISSION_FLAG) || p.IsInVehicle())
		{
			return;
		}
		Spot spot = Storage.Load<Spot>("lastpos.json");
		if (spot == null)
		{
			return;
		}
		Vector3 vector = new Vector3(spot.X, spot.Y, spot.Z);
		if (!(vector == Vector3.Zero) && !(vector.DistanceTo(p.Position) < 150f))
		{
			Log.Write($"Resume: back to where the last session ended ({vector.X:0}, {vector.Y:0}, {vector.Z:0}).");
			Function.Call(Hash.DO_SCREEN_FADE_OUT, 400);
			Frame.Wait(450);
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, vector.X, vector.Y, vector.Z);
			global::TeleGuard.Until = Game.GameTime + 12000;
			p.IsPositionFrozen = true;
			Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, p, vector.X, vector.Y, vector.Z + 0.5f, false, false, false);
			p.Heading = spot.Heading;
			DateTime dateTime = DateTime.UtcNow.AddSeconds(6.0);
			while (!Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, p) && DateTime.UtcNow < dateTime)
			{
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, vector.X, vector.Y, vector.Z);
				Frame.Yield();
			}
			OutputArgument outputArgument = new OutputArgument();
			bool placed = false;
			if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, vector.X, vector.Y, vector.Z + 2f, outputArgument, false, false))
			{
				Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, p, vector.X, vector.Y, outputArgument.GetResult<float>() + 0.05f, false, false, false);
				placed = true;
			}

			for (int tries = 0; !placed && tries < 40; tries++)
			{
				foreach (float top in new float[] { 1000f, 600f, 300f, 150f })
				{
					Function.Call(Hash.REQUEST_COLLISION_AT_COORD, vector.X, vector.Y, top);
					if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, vector.X, vector.Y, top, outputArgument, false, false))
					{
						Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, p, vector.X, vector.Y, outputArgument.GetResult<float>() + 1f, false, false, false);
						Log.Write("Resume: saved point was under the map, placed on ground z=" + outputArgument.GetResult<float>().ToString("0.0"));
						placed = true;
						break;
					}
				}
				if (!placed) Frame.Wait(100);
			}
			p.IsPositionFrozen = false;
			lastSaved = p.Position;
			Function.Call(Hash.DO_SCREEN_FADE_IN, 600);
		}
	}
}
