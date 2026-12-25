using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class BoardroomSeats
{
	internal const int FirstRole = 678;

	private static readonly int[] OfficeVariant = new int[11]
	{
		0, 1, 2, 0, 1, 2, 0, 1, 0, 1,
		2
	};

	private static readonly int[] ClubVariant = new int[8] { 0, 0, 2, 1, 1, 1, 0, 0 };

	private static readonly string[] Var = new string[3] { "A", "B", "C" };

	internal static readonly string[] Idles = new string[5] { "idle_a", "idle_b", "idle_c", "idle_d", "idle_e" };

	private static readonly Vector3 AreaNear = new Vector3(0.007073f, 0.455076f, -0.493f);

	private static readonly Vector3 AreaFar = new Vector3(0.026754f, 2.28f, 0.819594f);

	private readonly List<Prop> chairs = new List<Prop>();

	private readonly List<int> seatIndex = new List<int>();

	private readonly Random rng = new Random();

	private bool office;

	private int seated = -1;

	private int scene = -1;

	private int stage;

	private int nextIdleAt;

	private int pose = 1;

	private string centreDict;

	private string dict;

	private bool turnHeld;

	internal Action<Action> OpenLaptop;

	internal Func<bool> LaptopOpen;

	internal bool Seated => seated >= 0;

	private static bool Keyboard => Function.Call<bool>(Hash.IS_USING_KEYBOARD_AND_MOUSE, 2);

	internal static int Count(bool office)
	{
		return office ? 10 : 8;
	}

	internal static int HeadSeat(bool office)
	{
		return office ? 6 : 0;
	}

	internal static bool Turnable(bool office, int seat)
	{
		return office ? (seat < 6) : (seat < 8);
	}

	internal static bool Laptop(bool office, int seat)
	{
		return office && seat > 6 && seat < 10;
	}

	internal static string ChairModel(bool office)
	{
		return office ? "ex_prop_offchair_exec_02" : "bkr_prop_clubhouse_chair_01";
	}

	internal static string Dict(bool office, int seat)
	{
		if (seat == HeadSeat(office))
		{
			return office ? "ANIM@AMB@OFFICE@BOARDROOM@BOSS@MALE@" : "ANIM@AMB@CLUBHOUSE@BOARDROOM@BOSS@MALE@BASE@";
		}
		int num = (office ? OfficeVariant[seat] : ClubVariant[seat]);
		return (office ? "ANIM@AMB@OFFICE@BOARDROOM@CREW@MALE@VAR_" : "ANIM@AMB@CLUBHOUSE@BOARDROOM@CREW@MALE@VAR_") + Var[num] + "@BASE@";
	}

	internal static string PoseDict(string centre, int pose)
	{
		if (pose == 1)
		{
			return centre;
		}
		return centre.Substring(0, centre.Length - "BASE@".Length) + ((pose == 0) ? "BASE_L@" : "BASE_R@");
	}

	internal void Place(bool isOffice, IList<Vector3> pos, IList<float> heading)
	{
		Remove();
		office = isOffice;
		Model model = new Model(ChairModel(office));
		if (!model.IsInCdImage || !model.Request(3000))
		{
			GssiLog.Write("boardroom: chair model missing " + ChairModel(office));
			return;
		}
		for (int i = 0; i < pos.Count; i++)
		{
			Prop prop = World.CreateProp(model, pos[i], new Vector3(0f, 0f, heading[i]), dynamic: false, placeOnGround: false);
			if (!(prop == null))
			{
				prop.PositionNoOffset = pos[i];
				prop.Rotation = new Vector3(0f, 0f, heading[i]);
				prop.IsPositionFrozen = true;
				chairs.Add(prop);
				seatIndex.Add(i);
			}
		}
		model.MarkAsNoLongerNeeded();
		GssiLog.Write("boardroom: " + (office ? "office" : "clubhouse") + " chairs " + chairs.Count + "/" + pos.Count);
		if (office)
		{
			PlaceTableDecor(pos, heading);
		}
	}

	private readonly List<Prop> decor = new List<Prop>();

	private void PlaceTableDecor(IList<Vector3> pos, IList<float> heading)
	{
		int made = 0;
		for (int i = 0; i < Math.Min(5, pos.Count); i++)
		{
			string d = Dict(true, i);
			if (!Load(d))
			{
				GssiLog.Write("boardroom decor: dict not loaded " + d);
				continue;
			}
			made += DecorProp("ex_prop_exec_cigar_01", d, "enter_cigar", pos[i], heading[i]) ? 1 : 0;
			made += DecorProp("ex_prop_exec_ashtray_01", d, "enter_ashtray", pos[i], heading[i]) ? 1 : 0;
		}
		GssiLog.Write("boardroom decor: cigars/ashtrays " + made + "/" + Math.Min(5, pos.Count) * 2);
	}

	private bool DecorProp(string modelName, string d, string clip, Vector3 seatPos, float seatHeading)
	{
		Vector3 p = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_POSITION, d, clip, seatPos.X, seatPos.Y, seatPos.Z, 0f, 0f, seatHeading, 0f, 2);
		Vector3 r = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_ROTATION, d, clip, seatPos.X, seatPos.Y, seatPos.Z, 0f, 0f, seatHeading, 0f, 2);
		if (p.DistanceTo(seatPos) > 3f)
		{
			GssiLog.Write("boardroom decor: no clip " + clip + " in " + d);
			return false;
		}
		Model m = new Model(modelName);
		if (!m.IsInCdImage || !m.Request(3000))
		{
			GssiLog.Write("boardroom decor: model missing " + modelName);
			return false;
		}
		Prop prop = World.CreateProp(m, p, r, dynamic: false, placeOnGround: false);
		m.MarkAsNoLongerNeeded();
		if (prop == null)
		{
			return false;
		}
		prop.PositionNoOffset = p;
		Function.Call(Hash.SET_ENTITY_ROTATION, prop.Handle, r.X, r.Y, r.Z, 2, true);
		prop.IsPositionFrozen = true;
		prop.IsInvincible = true;
		decor.Add(prop);
		return true;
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
		for (int i = 0; i < chairs.Count; i++)
		{
			Prop prop = chairs[i];
			if (!(prop == null) && prop.Exists() && !(me.Position.DistanceTo(prop.Position) > 3f) && !InteriorLife.SeatTaken(prop.Position) && InFront(me, prop))
			{
				GssiHint.Frame(Text("MPJAC_SIT", "Нажмите ~INPUT_CONTEXT~, чтобы сесть."));
				if (Game.IsControlJustPressed(Control.Context))
				{
					Sit(me, i);
				}
				return true;
			}
		}
		return false;
	}

	private bool InFront(Ped me, Prop chair)
	{
		float z = chair.Rotation.Z;
		Vector3 areaFar = AreaFar;
		if (!office)
		{
			areaFar.Y -= 0.88f;
		}
		Vector3 vector = Offset(chair.Position, z, AreaNear);
		Vector3 vector2 = Offset(chair.Position, z, areaFar);
		if (!Function.Call<bool>(Hash.IS_ENTITY_IN_ANGLED_AREA, me, vector.X, vector.Y, vector.Z, vector2.X, vector2.Y, vector2.Z, 1.15f, false, true, 0))
		{
			return false;
		}
		Vector3 vector3 = chair.Position - me.Position;
		float num = (float)(Math.Atan2(0f - vector3.X, vector3.Y) * 180.0 / Math.PI);
		return Math.Abs(Norm(num - me.Heading)) <= 60f;
	}

	private static Vector3 Offset(Vector3 origin, float heading, Vector3 off)
	{
		return Function.Call<Vector3>(Hash.GET_OFFSET_FROM_COORD_AND_HEADING_IN_WORLD_COORDS, origin.X, origin.Y, origin.Z, heading, off.X, off.Y, off.Z);
	}

	private static float Norm(float a)
	{
		while (a > 180f)
		{
			a -= 360f;
		}
		while (a < -180f)
		{
			a += 360f;
		}
		return a;
	}

	private static string Text(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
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

	private void Sit(Ped me, int c)
	{
		string text = Dict(office, seatIndex[c]);
		if (!Load(text))
		{
			GssiLog.Write("boardroom: dict not loaded " + text);
			return;
		}
		centreDict = (dict = text);
		seated = c;
		stage = 0;
		pose = 1;
		Play(me, "enter", 1.5f);
		GssiLog.Write("boardroom: sit seat " + seatIndex[c] + " " + text);
	}

	private void Play(Ped me, string clip, float blendIn)
	{
		Prop prop = chairs[seated];
		Vector3 position = prop.Position;
		Vector3 rotation = prop.Rotation;
		scene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, position.X, position.Y, position.Z, rotation.X, rotation.Y, rotation.Z, 2);
		Function.Call(Hash.SET_SYNCHRONIZED_SCENE_HOLD_LAST_FRAME, scene, true);
		Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, me, scene, dict, clip, blendIn, -1.5f, 13, 16, 1000f, 0);
		Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, prop.Handle, scene, clip + "_chair", dict, 4f, -4f, 0, 1000f);
	}

	private void Base(Ped me)
	{
		Play(me, "base", 4f);
		Function.Call(Hash.SET_SYNCHRONIZED_SCENE_LOOPED, scene, true);
		stage = 1;
		nextIdleAt = Game.GameTime + rng.Next(30000, 40000);
	}

	private float Phase()
	{
		return Function.Call<bool>(Hash.IS_SYNCHRONIZED_SCENE_RUNNING, scene) ? Function.Call<float>(Hash.GET_SYNCHRONIZED_SCENE_PHASE, scene) : 1f;
	}

	private string SeatedHelp(int seat)
	{
		bool keyboard = Keyboard;
		if (Laptop(office, seat))
		{
			return keyboard ? Text("OFFLAPTOPPC", "Нажмите ~INPUT_SCRIPT_RRIGHT~, чтобы встать.~n~Нажмите ~INPUT_FRONTEND_ACCEPT~, чтобы открыть ноутбук.") : Text("OFFLAPTOP", "Нажмите ~INPUT_FRONTEND_RIGHT~, чтобы встать.~n~Нажмите ~INPUT_FRONTEND_ACCEPT~, чтобы открыть ноутбук.");
		}
		if (!Turnable(office, seat))
		{
			return keyboard ? Text("MPOFSEAT_PCEXIT", "Нажмите ~INPUT_SCRIPT_RRIGHT~, чтобы встать.") : Text("MPOFSEAT_EXIT", "Нажмите ~INPUT_FRONTEND_RIGHT~, чтобы встать.");
		}
		string label = ((pose != 0) ? ((pose != 1) ? (keyboard ? "MPOFSEAT_EXIT_PCR" : "MPOFSEAT_EXIT_R") : (keyboard ? "MPOFSEAT_EX_PCC" : "MPOFSEAT_EXIT_C")) : (keyboard ? "MPOFSEAT_EXIT_PCL" : "MPOFSEAT_EXIT_L"));
		return Text(label, "~INPUT_SCRIPT_LEFT_AXIS_X~ — повернуться.~n~" + (keyboard ? "~INPUT_SCRIPT_RRIGHT~" : "~INPUT_FRONTEND_RIGHT~") + " — встать.");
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
		int seat = seatIndex[seated];
		switch (stage)
		{
		case 0:
			if (Phase() >= 1f)
			{
				Base(me);
			}
			break;
		case 1:
		case 2:
		{
			GssiHint.Frame(SeatedHelp(seat));
			Control control = (Keyboard ? Control.ScriptRRight : Control.FrontendRight);
			if (Game.IsControlJustPressed(control))
			{
				Play(me, "exit", 4f);
				stage = 3;
			}
			else if (Laptop(office, seat) && OpenLaptop != null && Game.IsControlJustPressed(Control.FrontendAccept))
			{
				UseLaptop(me);
			}
			else if (!Turnable(office, seat) || !Turn(me))
			{
				if (stage == 2 && Phase() >= 1f)
				{
					Base(me);
				}
				else if (stage == 1 && Game.GameTime >= nextIdleAt)
				{
					Play(me, Idles[rng.Next((office && pose == 1) ? 5 : 3)], 4f);
					stage = 2;
				}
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
			if (LaptopOpen == null || !LaptopOpen())
			{
				stage = 5;
				PlayComputer(me, "COMPUTER_EXIT");
			}
			break;
		case 5:
			if (Phase() >= 1f)
			{
				Base(me);
			}
			break;
		}
	}

	private bool Turn(Ped me)
	{
		float controlValueNormalized = Game.GetControlValueNormalized(Control.ScriptLeftAxisX);
		if (Math.Abs(controlValueNormalized) < 0.5f)
		{
			turnHeld = false;
			return false;
		}
		if (turnHeld)
		{
			return false;
		}
		turnHeld = true;
		int num = pose + ((controlValueNormalized > 0f) ? 1 : (-1));
		if (num < 0 || num > 2)
		{
			return false;
		}
		if (pose == 1)
		{
			string d = PoseDict(centreDict, num);
			if (!Load(d))
			{
				return false;
			}
			dict = d;
			Play(me, "enter", 1.5f);
		}
		else
		{
			Play(me, "exit", 4f);
			dict = centreDict;
		}
		pose = num;
		stage = 0;
		GssiLog.Write("boardroom: face " + pose);
		return true;
	}

	private void PlayComputer(Ped me, string clip)
	{
		if (Function.Call<float>(Hash.GET_ANIM_DURATION, dict, clip) <= 0f)
		{
			scene = -1;
		}
		else
		{
			Play(me, clip, 4f);
		}
	}

	private void UseLaptop(Ped me)
	{
		PlayComputer(me, "COMPUTER_ENTER");
		stage = 4;
		OpenLaptop(delegate
		{
		});
		GssiLog.Write("boardroom: laptop seat " + seatIndex[seated]);
	}

	private void Release(Ped me)
	{
		seated = -1;
		scene = -1;
		stage = 0;
		pose = 1;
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
		foreach (Prop chair in chairs)
		{
			if (chair != null && chair.Exists())
			{
				chair.Delete();
			}
		}
		chairs.Clear();
		seatIndex.Clear();
		foreach (Prop d in decor)
		{
			if (d != null && d.Exists())
			{
				d.Delete();
			}
		}
		decor.Clear();
	}
}
