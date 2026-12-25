using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class TerrorbyteDrone
{
	private const int Cooldown = 60000;

	private const int ShockCooldown = 12000;

	private const int ShockDamage = 250;

	private const int DetonateMs = 7000;

	private const int BoostMs = 4000;

	private const int BoostRecharge = 15000;

	private const float HeightLimit = 200f;

	private const float DistanceLimit = 500f;

	private const float Speed = 35f;

	private Prop body;

	private int cam = -1;

	private Vector3 origin;

	private float yaw;

	private float pitch;

	private bool missile;

	private int readyAt;

	private int shockAt;

	private int boostUntil;

	private int boostReadyAt;

	private int detonateAt;

	private int endAt;

	internal static Vector3 LastShock;

	internal static int LastShockAt;

	internal bool Active => body != null;

	private static string L(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	internal void Start(Vector3 at)
	{
		Launch(at, isMissile: false);
	}

	internal void StartMissile(Vector3 at)
	{
		Launch(at, isMissile: true);
	}

	private void Launch(Vector3 at, bool isMissile)
	{
		if (Game.GameTime < readyAt)
		{
			Notification.PostTicker("Перезарядка: " + ((readyAt - Game.GameTime) / 1000 + 1) + " с.", isImportant: true);
			return;
		}
		Model model = new Model(isMissile ? "xs_prop_arena_airmissile_01a" : "xs_prop_arena_drone_02");
		if (model.Request(3000))
		{
			body = World.CreateProp(model, at, dynamic: false, placeOnGround: false);
			model.MarkAsNoLongerNeeded();
			if (!(body == null))
			{
				body.HasGravity = false;
				body.IsPositionFrozen = true;
				missile = isMissile;
				origin = at;
				yaw = Game.Player.Character.Heading;
				pitch = (isMissile ? 0f : 0f);
				cam = Function.Call<int>(Hash.CREATE_CAM, "DEFAULT_SCRIPTED_CAMERA", true);
				Function.Call(Hash.ATTACH_CAM_TO_ENTITY, cam, body.Handle, 0f, isMissile ? (-0.6f) : 0f, isMissile ? 0f : (-0.15f), true);
				Function.Call(Hash.SET_CAM_FOV, cam, 60f);
				Function.Call(Hash.RENDER_SCRIPT_CAMS, true, false, 0, true, false, 0);
				Function.Call(Hash.SET_TIMECYCLE_MODIFIER, "eyeINtheSKY");
				endAt = (isMissile ? (Game.GameTime + 15000) : 0);
				detonateAt = 0;
				GssiLog.Write(isMissile ? "terrorbyte: missile" : "terrorbyte: drone");
			}
		}
	}

	internal void Tick()
	{
		if (body == null)
		{
			return;
		}
		if (!body.Exists())
		{
			Stop();
			return;
		}
		Game.DisableAllControlsThisFrame();
		Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
		float num = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 1);
		float num2 = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 2);
		yaw -= num * 4f;
		pitch = Math.Max(-80f, Math.Min(60f, pitch - num2 * 3f));
		Vector3 vector = new Vector3((float)((0.0 - Math.Sin((double)yaw * Math.PI / 180.0)) * Math.Cos((double)pitch * Math.PI / 180.0)), (float)(Math.Cos((double)yaw * Math.PI / 180.0) * Math.Cos((double)pitch * Math.PI / 180.0)), (float)Math.Sin((double)pitch * Math.PI / 180.0));
		Vector3 vector2 = new Vector3(vector.Y, 0f - vector.X, 0f);
		vector2.Normalize();
		float lastFrameTime = Game.LastFrameTime;
		Vector3 vector3 = body.Position;
		if (missile)
		{
			vector3 += vector * 60f * lastFrameTime;
			if (Game.GameTime >= endAt || Function.Call<bool>(Hash.HAS_ENTITY_COLLIDED_WITH_ANYTHING, body.Handle) || World.GetGroundHeight(vector3) > vector3.Z - 0.5f)
			{
				Explode(vector3);
				return;
			}
		}
		else
		{
			float num3 = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 30);
			float num4 = 0f - Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 31);
			float num5 = (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, 22) ? 1f : 0f) - (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, 36) ? 1f : 0f);
			bool flag = Game.GameTime < boostUntil;
			Vector3 vector4 = new Vector3(vector.X, vector.Y, 0f);
			vector4.Normalize();
			vector3 += (vector4 * num4 + vector2 * num3) * 35f * (flag ? 2f : 1f) * lastFrameTime + new Vector3(0f, 0f, num5 * 8f * lastFrameTime);
			float groundHeight = World.GetGroundHeight(vector3);
			if (groundHeight != 0f && vector3.Z < groundHeight + 0.5f)
			{
				vector3.Z = groundHeight + 0.5f;
			}
			if (vector3.Z - origin.Z > 200f)
			{
				vector3.Z = origin.Z + 200f;
			}
			if (new Vector2(vector3.X - origin.X, vector3.Y - origin.Y).Length() > 500f)
			{
				Vector3 vector5 = vector3 - origin;
				vector5.Z = 0f;
				vector5.Normalize();
				vector3 = new Vector3(origin.X + vector5.X * 500f, origin.Y + vector5.Y * 500f, vector3.Z);
			}
			if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 21) && Game.GameTime >= boostReadyAt)
			{
				boostUntil = Game.GameTime + 4000;
				boostReadyAt = Game.GameTime + 15000;
			}
			if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 24) && Game.GameTime >= shockAt)
			{
				Shock(vector3, vector);
			}
			if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 25) && detonateAt == 0)
			{
				detonateAt = Game.GameTime + 7000;
			}
			if (detonateAt != 0 && Game.GameTime >= detonateAt)
			{
				Explode(vector3);
				return;
			}
			GssiHint.Frame("~INPUT_ATTACK~ " + L("MOVE_DRONE_ST", "Шокер") + "~n~~INPUT_AIM~ " + L("MOVE_DRONE_EX", "Подрыв") + ((detonateAt != 0) ? (" " + ((detonateAt - Game.GameTime) / 1000 + 1)) : "") + "~n~~INPUT_SPRINT~ " + L("BOOST_DRONE_E", "Ускорение") + "~n~~INPUT_FRONTEND_CANCEL~ " + L("MOVE_DRONE_RE", "Выход"));
		}
		body.PositionNoOffset = vector3;
		Function.Call(Hash.SET_ENTITY_ROTATION, body.Handle, pitch, 0f, yaw, 2, true);
		Function.Call(Hash.SET_CAM_ROT, cam, pitch, 0f, yaw, 2);
		Function.Call(Hash.SET_FOCUS_POS_AND_VEL, vector3.X, vector3.Y, vector3.Z, 0f, 0f, 0f);
		if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 202))
		{
			Stop();
		}
	}

	private void Shock(Vector3 p, Vector3 fwd)
	{
		shockAt = Game.GameTime + 12000;
		RaycastResult raycastResult = World.Raycast(p, p + fwd * 30f, IntersectFlags.Everything, body);
		LastShock = (raycastResult.DidHit ? raycastResult.HitPosition : (p + fwd * 3f));
		LastShockAt = Game.GameTime;
		Ped ped = (raycastResult.DidHit ? (raycastResult.HitEntity as Ped) : null);
		Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "Shock", "DLC_BTL_Drone_Sounds", true);
		if (!(ped == null) && !(ped == Game.Player.Character))
		{
			Function.Call(Hash.SET_PED_TO_RAGDOLL, ped.Handle, 4000, 4000, 0, false, false, false);
			ped.ApplyDamage(250);
		}
	}

	private void Explode(Vector3 p)
	{
		World.AddExplosion(p, ExplosionType.Grenade, missile ? 3f : 1.5f, 1f, Game.Player.Character);
		Stop();
	}

	internal void Stop()
	{
		if (!(body == null) || cam != -1)
		{
			if (body != null && body.Exists())
			{
				body.Delete();
			}
			body = null;
			Function.Call(Hash.RENDER_SCRIPT_CAMS, false, false, 0, true, false, 0);
			if (cam != -1)
			{
				Function.Call(Hash.DESTROY_CAM, cam, false);
			}
			cam = -1;
			Function.Call(Hash.CLEAR_FOCUS);
			Function.Call(Hash.CLEAR_TIMECYCLE_MODIFIER);
			readyAt = Game.GameTime + 60000;
		}
	}
}
