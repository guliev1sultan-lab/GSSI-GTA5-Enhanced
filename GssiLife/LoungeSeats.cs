using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class LoungeSeats
{
	internal const int FirstRole = 651;

	internal const int Count = 15;

	private const float AreaWidth = 0.928f;

	private static readonly Vector3 AreaNear = new Vector3(0.015f, -0.25f, -0.222f);

	private static readonly Vector3 AreaFar = new Vector3(0.015f, -1.05f, 1.486f);

	private static readonly string[] Pose = new string[5] { "A", "B", "C", "D", "E" };

	private readonly List<Vector3> pos = new List<Vector3>();

	private readonly List<float> head = new List<float>();

	private readonly List<int> index = new List<int>();

	private readonly Random rng = new Random();

	private int seated = -1;

	private int scene = -1;

	private int stage;

	private int pose;

	private int nextIdleAt;

	private int nextTurnAt;

	private Vector3 walkTo;

	private int walkUntil;

	private bool club;

	private int clubTvSeats;

	private Prop remote;

	private int pendingPose;

	internal bool Seated => seated >= 0;

	internal int SeatCount => pos.Count;

	internal void SeatAt(int i, out Vector3 p, out float h, out int idx)
	{
		p = pos[i];
		h = head[i];
		idx = index[i];
	}

	internal bool OnTvSeat => seated >= 0 && stage == 2 && IsTvSeat(index[seated]);

	internal static float Width(int seat)
	{
		switch (seat)
		{
		case 6:
			return 1.269504f;
		default:
			if (seat != 14)
			{
				if (seat == 11 || seat == 12)
				{
					return 0.7424f;
				}
				return 0.928f;
			}
			goto case 13;
		case 13:
			return 1.856f;
		}
	}

	internal static bool TvSofa(int seat)
	{
		return seat >= 3 && seat <= 5;
	}

	internal static int StartPose(int seat)
	{
		return seat switch
		{
			5 => 0,
			4 => 4,
			3 => 3,
			_ => 3,
		};
	}

	internal static string Dict(int pose)
	{
		return Dict(club: false, pose);
	}

	internal static string Dict(bool club, int pose)
	{
		return (club ? "ANIM@AMB@CLUBHOUSE@SEATING@MALE@VAR_" : "ANIM@AMB@OFFICE@SEATING@MALE@VAR_") + Pose[pose] + "@BASE@";
	}

	internal static void Compute(Vector3 basePoint, float baseYaw, float[] row, Vector3 shift, out Vector3 pos, out float heading)
	{
		Compute(basePoint, baseYaw, row, shift, swapXZ: false, Vector3.Zero, out pos, out heading);
	}

	internal static void Compute(Vector3 basePoint, float baseYaw, float[] row, Vector3 shift, bool swapXZ, Vector3 seatOffset, out Vector3 pos, out float heading)
	{
		double num = (double)baseYaw * Math.PI / 180.0;
		float num2 = (swapXZ ? row[2] : row[0]);
		float num3 = row[1];
		float num4 = (swapXZ ? row[0] : row[2]);
		pos = new Vector3(basePoint.X + (float)((double)num2 * Math.Cos(num) - (double)num3 * Math.Sin(num)), basePoint.Y + (float)((double)num2 * Math.Sin(num) + (double)num3 * Math.Cos(num)), basePoint.Z + num4 - 0.5f);
		for (heading = baseYaw + row[3] + 180f; heading > 360f; heading -= 360f)
		{
		}
		while (heading < 0f)
		{
			heading += 360f;
		}
		pos += Along(heading, new Vector3(0f, 0.045f, 0f)) + Along(heading, seatOffset);
		pos += (swapXZ ? new Vector3(shift.Z, shift.Y, shift.X) : shift);
	}

	private static Vector3 Along(float heading, Vector3 off)
	{
		double num = (double)heading * Math.PI / 180.0;
		return new Vector3((float)((double)off.X * Math.Cos(num) - (double)off.Y * Math.Sin(num)), (float)((double)off.X * Math.Sin(num) + (double)off.Y * Math.Cos(num)), off.Z);
	}

	internal static Vector3 OfficeSeatOffset(int seat)
	{
		switch (seat)
		{
		case 0:
			return new Vector3(0f, -0.02f, -0.028f);
		case 1:
		case 2:
			return new Vector3(0f, 0.06f, -0.028f);
		case 3:
			return new Vector3(0f, 0f, -0.028f);
		case 4:
		case 5:
		case 11:
		case 12:
			return new Vector3(0f, 0.08f, 0f);
		case 6:
			return new Vector3(0f, 0f, -0.03f);
		default:
			return Vector3.Zero;
		}
	}

	internal static int NextPose(int seat, int pose)
	{
		if (seat <= 5 || (seat >= 8 && seat <= 12))
		{
			return pose switch
			{
				3 => 4,
				0 => 3,
				_ => 0,
			};
		}
		return (pose + 1) % 5;
	}

	internal void PlaceTable(bool clubhouse, Vector3 basePoint, float baseYaw, float[][] rows, Vector3 shift, int tvSeats)
	{
		List<Vector3> list = new List<Vector3>();
		List<float> list2 = new List<float>();
		List<int> list3 = new List<int>();
		for (int i = 0; i < rows.Length; i++)
		{
			if (!float.IsNaN(rows[i][3]))
			{
				Compute(basePoint, baseYaw, rows[i], shift, clubhouse, clubhouse ? Vector3.Zero : OfficeSeatOffset(i), out var item, out var heading);
				list.Add(item);
				list2.Add(heading);
				list3.Add(i);
			}
		}
		club = clubhouse;
		clubTvSeats = tvSeats;
		Place(list, list2, list3);
	}

	private bool IsTvSeat(int seat)
	{
		return club ? (seat < clubTvSeats) : TvSofa(seat);
	}

	private int Start(int seat)
	{
		return (!club) ? StartPose(seat) : 0;
	}

	private int Next(int seat, int p)
	{
		return club ? ((p + 1) % 3) : NextPose(seat, p);
	}

	private string D(int p)
	{
		return Dict(club, p);
	}

	internal void PlaceAs(bool clubhouse, IList<Vector3> p, IList<float> h, IList<int> seat)
	{
		club = clubhouse;
		clubTvSeats = 0;
		Place(p, h, seat);
	}

	internal void Place(IList<Vector3> p, IList<float> h, IList<int> seat)
	{
		pos.Clear();
		head.Clear();
		index.Clear();
		pos.AddRange(p);
		head.AddRange(h);
		index.AddRange(seat);
		GssiLog.Write("office lounge: seats " + pos.Count);
	}

	private static string Text(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private static Vector3 Offset(Vector3 origin, float heading, Vector3 off)
	{
		return Function.Call<Vector3>(Hash.GET_OFFSET_FROM_COORD_AND_HEADING_IN_WORLD_COORDS, origin.X, origin.Y, origin.Z, heading, off.X, off.Y, off.Z);
	}

	private static bool Load(string d)
	{
		Function.Call(Hash.REQUEST_ANIM_DICT, d);
		int num = Game.GameTime + 3000;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, d) && Game.GameTime < num)
		{
			Script.Yield();
		}
		return Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, d);
	}

	internal bool Tick(Ped me, bool menuOpen)
	{
		if (seated >= 0)
		{
			TickSeated(me);
			return true;
		}
		if (menuOpen || me.IsDead || me.IsInVehicle() || me.IsRunning)
		{
			return false;
		}
		for (int i = 0; i < pos.Count; i++)
		{
			if (me.Position.DistanceTo(pos[i]) > 3f || InteriorLife.SeatTaken(pos[i]))
			{
				continue;
			}
			Vector3 vector = Offset(pos[i], head[i], AreaNear);
			Vector3 vector2 = Offset(pos[i], head[i], AreaFar);
			if (Function.Call<bool>(Hash.IS_ENTITY_IN_ANGLED_AREA, me, vector.X, vector.Y, vector.Z, vector2.X, vector2.Y, vector2.Z, Width(index[i]), false, true, 0))
			{
				GssiHint.Frame(IsTvSeat(index[i]) ? Text("MPTV_WALKOFF", "Нажмите ~INPUT_CONTEXT~, чтобы сесть.") : Text("MPJAC_SIT", "Нажмите ~INPUT_CONTEXT~, чтобы сесть."));
				if (Game.IsControlJustPressed(Control.Context))
				{
					Sit(me, i);
				}
				return true;
			}
		}
		return false;
	}

	private void Sit(Ped me, int c)
	{
		pose = Start(index[c]);
		if (!Load(D(pose)))
		{
			GssiLog.Write("lounge: dict not loaded " + D(pose));
			return;
		}
		seated = c;
		Vector3 vector = pos[c];
		walkTo = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_POSITION, D(pose), "enter", vector.X, vector.Y, vector.Z, 0f, 0f, head[c], 0f, 2);
		Vector3 vector2 = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_ROTATION, D(pose), "enter", vector.X, vector.Y, vector.Z, 0f, 0f, head[c], 0f, 2);
		Function.Call(Hash.TASK_GO_STRAIGHT_TO_COORD, me.Handle, walkTo.X, walkTo.Y, walkTo.Z, 1f, 100, vector2.Z, 0.01f);
		walkUntil = Game.GameTime + 3000;
		stage = 0;
		GssiLog.Write("office lounge: sit seat " + index[c] + " pose " + Pose[pose]);
	}

	private void Play(Ped me, string clip, int loopFlags)
	{
		Vector3 vector = pos[seated];
		scene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, vector.X, vector.Y, vector.Z, 0f, 0f, head[seated], 2);
		Function.Call(Hash.SET_SYNCHRONIZED_SCENE_HOLD_LAST_FRAME, scene, true);
		Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, me, scene, D(pose), clip, 4f, -1.5f, loopFlags, 16, 1000f, 0);
		if (remote != null && remote.Exists())
		{
			remote.IsVisible = true;
			Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, remote.Handle, scene, clip + "_REMOTE", D(pose), 4f, -4f, 0, 1000f);
		}
	}

	private void TakeRemote(Ped me)
	{
		Model model = new Model("ex_prop_tv_settop_remote");
		if (model.IsInCdImage && model.Request(2000))
		{
			remote = World.CreateProp(model, me.Position, dynamic: false, placeOnGround: false);
			model.MarkAsNoLongerNeeded();
			if (remote != null)
			{
				Function.Call(Hash.SET_ENTITY_COLLISION, remote.Handle, false, false);
				remote.IsVisible = false;
			}
		}
	}

	private void Base(Ped me)
	{
		Play(me, "base", 13);
		Function.Call(Hash.SET_SYNCHRONIZED_SCENE_LOOPED, scene, true);
		stage = 2;
		nextIdleAt = Game.GameTime + rng.Next(30000, 40000);
	}

	private float Phase()
	{
		return Function.Call<bool>(Hash.IS_SYNCHRONIZED_SCENE_RUNNING, scene) ? Function.Call<float>(Hash.GET_SYNCHRONIZED_SCENE_PHASE, scene) : 1f;
	}

	private void TickSeated(Ped me)
	{
		Game.DisableControlThisFrame(Control.Attack);
		Game.DisableControlThisFrame(Control.Aim);
		Game.DisableControlThisFrame(Control.Jump);
		if (me.IsDead)
		{
			Release(me);
			return;
		}
		switch (stage)
		{
		case 0:
			if (me.Position.DistanceTo(walkTo) < 0.15f || Game.GameTime > walkUntil)
			{
				if (IsTvSeat(index[seated]))
				{
					TakeRemote(me);
				}
				Play(me, "enter", 13);
				stage = 1;
			}
			break;
		case 1:
			if (Phase() >= 1f)
			{
				Base(me);
			}
			break;
		case 2:
		{
			bool flag = Function.Call<bool>(Hash.IS_USING_KEYBOARD_AND_MOUSE, 2);
			string text = (flag ? Text("MPOF_AC_PC_EXIT", "~INPUT_SCRIPT_LEFT_AXIS_X~ — сменить позу.~n~~INPUT_SCRIPT_RRIGHT~ — встать.") : Text("MPOF_AC_EXIT", "~INPUT_SCRIPT_LEFT_AXIS_X~ — сменить позу.~n~~INPUT_FRONTEND_RIGHT~ — встать."));
			if (remote != null)
			{
				text += "~n~~INPUT_CONTEXT~ Телевизор вкл./выкл.~n~~INPUT_CELLPHONE_RIGHT~ Канал";
			}
			GssiHint.Frame(text);
			if (Game.IsControlJustPressed(flag ? Control.ScriptRRight : Control.FrontendRight))
			{
				Play(me, "exit", 12);
				stage = 3;
				break;
			}
			float controlValueNormalized = Game.GetControlValueNormalized(Control.ScriptLeftAxisX);
			if (Math.Abs(controlValueNormalized) > 0.5f && Game.GameTime >= nextTurnAt)
			{
				int num = Next(index[seated], pose);
				if (Load(D(num)))
				{
					if (remote != null)
					{
						Play(me, "EXIT_" + Pose[pose], 13);
						pendingPose = num;
						stage = 4;
					}
					else
					{
						Play(me, Pose[pose] + "_TO_" + Pose[num], 12);
						pose = num;
						stage = 1;
					}
					nextTurnAt = Game.GameTime + 500;
					GssiLog.Write("lounge: pose " + Pose[num]);
				}
			}
			else if (Game.GameTime >= nextIdleAt)
			{
				Play(me, BoardroomSeats.Idles[rng.Next(3)], 13);
				stage = 1;
			}
			break;
		}
		case 3:
			if (Phase() >= 0.98f)
			{
				Release(me);
			}
			break;
		case 4:
			if (Phase() >= 1f)
			{
				pose = pendingPose;
				Play(me, "ENTER_" + Pose[pose], 13);
				stage = 1;
			}
			break;
		}
	}

	private void Release(Ped me)
	{
		if (remote != null && remote.Exists())
		{
			remote.Delete();
		}
		remote = null;
		seated = -1;
		scene = -1;
		stage = 0;
		if (me != null && me.Exists())
		{
			me.Task.ClearAll();
		}
	}

	internal void Remove()
	{
		if (seated >= 0)
		{
			Release(Game.Player.Character);
		}
		pos.Clear();
		head.Clear();
		index.Clear();
	}
}
