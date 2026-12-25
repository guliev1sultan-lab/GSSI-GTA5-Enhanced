using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;

namespace GssiLife;

internal sealed class OfficeVault
{
	private const long CashStep = 250000L;

	private static readonly string[] DoorStyle = new string[9] { "1a", "1b", "1c", "2a", "2a", "2a", "3a", "3a", "3c" };

	private static readonly int[] ShelfRole = new int[8] { 747, 749, 750, 748, 757, 758, 809, 843 };

	private static readonly string[] ShelfModel = new string[8] { "w_pi_pistol", "w_ar_specialcarbine", "w_sg_pumpshotgun", "w_sb_microsmg", "w_ex_pe", "w_ex_grenadefrag", "w_mg_combatmg", "w_sr_marksmanrifle" };

	private static readonly WeaponHash[] ShelfWeapon = new WeaponHash[8]
	{
		WeaponHash.Pistol,
		WeaponHash.SpecialCarbine,
		WeaponHash.PumpShotgun,
		WeaponHash.MicroSMG,
		WeaponHash.StickyBomb,
		WeaponHash.Grenade,
		WeaponHash.CombatMG,
		WeaponHash.MarksmanRifle
	};

	private readonly GunLocker gunLocker;

	private int loc = -1;

	private int style = -1;

	private bool ok;

	private Vector3 lockerA;

	private Vector3 lockerB;

	private Vector3 safeA;

	private Vector3 safeB;

	private float lockerW;

	private float safeW;

	private Prop left;

	private Prop right;

	private readonly Prop[] cash = new Prop[8];

	private readonly Prop[] shelf = new Prop[8];

	private bool safeOpen;

	private bool lockerOpen;

	private int phase;

	private int side;

	private int scene = -1;

	private int walkUntil;

	private bool closing;

	private int lastRefresh;

	private PlayerState stateRef;

	private Vector3 origin;

	private Vector3 originRot;

	private Vector3 lockerStand;

	private Vector3 safeStand;

	private bool lockerStandOk;

	private bool safeStandOk;

	private bool controlOff;

	private bool lockerMenu;

	private bool doorFrozen;

	internal bool Busy => phase != 0 || gunLocker.Visible;

	internal OfficeVault(ObjectPool pool)
	{
		gunLocker = new GunLocker(pool);
	}

	private static string Text(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private static string Dict(int s)
	{
		return (s == 0) ? "ANIM@AMB@OFFICE@BOSS@VAULT@LEFT@MALE@" : "ANIM@AMB@OFFICE@BOSS@VAULT@RIGHT@MALE@";
	}

	private static bool Pose(int l, int role, out Vector3 pos, out Vector3 rot)
	{
		rot = Vector3.Zero;
		if (!OfficeWorld.OnlinePose(l, role, out pos, out var _))
		{
			return false;
		}
		rot = OfficeWorld.OnlineRotation(l, role);
		return true;
	}

	private static bool InArea(Ped me, Vector3 a, Vector3 b, float w)
	{
		return Function.Call<bool>(Hash.IS_ENTITY_IN_ANGLED_AREA, me, a.X, a.Y, a.Z, b.X, b.Y, b.Z, w, false, true, 0);
	}

	private Prop Make(string model, int role, bool visible)
	{
		if (!Pose(loc, role, out var pos, out var rot))
		{
			return null;
		}
		Model model2 = new Model(model);
		if (!model2.IsInCdImage || !model2.Request(3000))
		{
			GssiLog.Write("vault: model " + model + " not loaded");
			return null;
		}
		Prop prop = World.CreateProp(model2, pos, rot, dynamic: false, placeOnGround: false);
		model2.MarkAsNoLongerNeeded();
		if (prop == null)
		{
			return null;
		}
		prop.PositionNoOffset = pos;
		prop.Rotation = rot;
		prop.IsPositionFrozen = true;
		prop.IsInvincible = true;
		prop.IsVisible = visible;
		return prop;
	}

	private void Spawn(BusinessState office)
	{
		Despawn();
		loc = office.Location;
		style = Math.Max(0, Math.Min(8, OfficeStyleIndex(office)));
		ok = OfficeWorld.OnlineArea(loc, 630, 816, out lockerA, out lockerB, out lockerW) & OfficeWorld.OnlineArea(loc, 631, 817, out safeA, out safeB, out safeW);

		string[] array = new string[2] { "_l", "_r" };
		foreach (string text in array)
		{
			int[] array2 = new int[2] { 666, 667 };
			foreach (int role in array2)
			{
				if (Pose(loc, role, out var pos, out var _))
				{

					int dh = Game.GenerateHash("ex_prop_safedoor_office" + DoorStyle[style] + text);
					Function.Call(Hash.CREATE_MODEL_HIDE_EXCLUDING_SCRIPT_OBJECTS, pos.X, pos.Y, pos.Z, 5f, dh, true);
					hides.Add(new HideRec { P = pos, R = 5f, H = dh });
				}
			}
		}
		if (((uint)office.SecurityLevel & 3u) != 0)
		{
			left = Make("ex_prop_safedoor_office" + DoorStyle[style] + "_l", lockerOpen ? 674 : 666, visible: true);
			right = Make("ex_prop_safedoor_office" + DoorStyle[style] + "_r", safeOpen ? 677 : 667, visible: true);
			for (int k = 0; k < cash.Length; k++)
			{
				cash[k] = Make("ex_prop_exec_cashpile", 714 + k, visible: false);
			}
		}
		lockerStandOk = StandPoint(0, out lockerStand);
		safeStandOk = StandPoint(1, out safeStand);
		GssiLog.Write("vault: spawn style " + DoorStyle[style] + " areas " + ok + " doors " + (left != null) + "/" + (right != null) + " open locker/safe " + lockerOpen + "/" + safeOpen + " stand " + lockerStand + " / " + safeStand);
		Refresh(office);
	}

	private bool StandPoint(int s, out Vector3 at)
	{
		at = Vector3.Zero;
		if (!Pose(loc, (s == 0) ? 668 : 669, out var o, out var r))
		{
			return false;
		}
		string text = Dict(s);
		Function.Call(Hash.REQUEST_ANIM_DICT, text);
		int num = Game.GameTime + 2000;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, text) && Game.GameTime < num)
		{
			Script.Yield();
		}
		if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, text))
		{
			return false;
		}
		at = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_POSITION, text, "OPEN", o.X, o.Y, o.Z, r.X, r.Y, r.Z, 0f, 2);
		return at != Vector3.Zero;
	}

	private static bool Close(Ped me, bool standOk, Vector3 stand, Prop door)
	{
		if (!standOk)
		{
			return true;
		}
		Vector3 p = me.Position;
		if (new Vector2(p.X - stand.X, p.Y - stand.Y).Length() > 1.2f)
		{
			return false;
		}
		if (door == null || !door.Exists())
		{
			return true;
		}
		Vector3 d = door.Position - p;
		Vector2 to = new Vector2(d.X, d.Y);
		if (to.Length() < 0.05f)
		{
			return true;
		}
		to.Normalize();
		Vector3 f = me.ForwardVector;
		return to.X * f.X + to.Y * f.Y > 0.25f;
	}

	private static int OfficeStyleIndex(BusinessState office)
	{
		string text = OfficeCatalog.DecorSuffix[Math.Max(0, Math.Min(8, office.InteriorStyle))];
		return (text[1] - 49) * 3 + (text[2] - 97);
	}

	private void Refresh(BusinessState office)
	{
		lastRefresh = Game.GameTime;
		int num = (int)((((uint)office.SecurityLevel & (true ? 1u : 0u)) != 0) ? Math.Min(8L, BusinessBank.CeoSafe / 250000) : 0);
		for (int i = 0; i < cash.Length; i++)
		{
			if (cash[i] != null && cash[i].Exists())
			{
				cash[i].IsVisible = i < num;
			}
		}
		if ((office.SecurityLevel & 2) == 0)
		{
			return;
		}
		Ped character = Game.Player.Character;
		bool[] array = GunLocker.Shelf(stateRef, character);
		for (int i = 0; i < shelf.Length; i++)
		{
			bool flag = array[i];
			bool flag2 = shelf[i] != null && shelf[i].Exists();
			if (flag && !flag2 && Pose(loc, ShelfRole[i], out var pos, out var _))
			{
				int sh = Game.GenerateHash("prop_box_ammo02a");
				Function.Call(Hash.CREATE_MODEL_HIDE, pos.X, pos.Y, pos.Z, 0.05f, sh, true);
				hides.Add(new HideRec { P = pos, R = 0.05f, H = sh });
				shelf[i] = Make(ShelfModel[i], ShelfRole[i], visible: true);
			}
			else if (!flag && flag2)
			{
				shelf[i].Delete();
				shelf[i] = null;
			}
		}
	}

	private struct HideRec { public Vector3 P; public float R; public int H; }
	private readonly List<HideRec> hides = new List<HideRec>();

	private void Despawn()
	{
		foreach (HideRec h in hides)
		{
			try { Function.Call(Hash.REMOVE_MODEL_HIDE, h.P.X, h.P.Y, h.P.Z, h.R, h.H, false); } catch { }
		}
		hides.Clear();
		if (left != null && left.Exists())
		{
			left.Delete();
		}
		if (right != null && right.Exists())
		{
			right.Delete();
		}
		left = (right = null);
		for (int i = 0; i < cash.Length; i++)
		{
			if (cash[i] != null && cash[i].Exists())
			{
				cash[i].Delete();
			}
			cash[i] = null;
		}
		for (int i = 0; i < shelf.Length; i++)
		{
			if (shelf[i] != null && shelf[i].Exists())
			{
				shelf[i].Delete();
			}
			shelf[i] = null;
		}
		loc = -1;
	}

	internal void Leave()
	{
		if (gunLocker.Visible)
		{
			gunLocker.Close();
		}
		if (scene >= 0 || phase != 0)
		{
			Game.Player.Character.Task.ClearAll();
		}
		ControlOn();
		phase = 0;
		scene = -1;
		lockerMenu = false;
		Despawn();
	}

	internal void Cleanup()
	{
		gunLocker.Close();
		Leave();
	}

	private void ControlOff()
	{

		Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, false, 256);
		controlOff = true;
	}

	private void ControlOn()
	{
		if (controlOff)
		{
			Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, true, 0);
			controlOff = false;
		}
	}

	private static bool CanUse()
	{
		return Game.Player.WantedLevel == 0 && GTA.UI.Screen.IsFadedIn;
	}

	internal bool Tick(Ped me, BusinessState office, PlayerState state, Action save, bool menuOpen)
	{
		stateRef = state;
		saveRef = save;
		bool flag = (office.SecurityLevel & 3) != 0;
		if (loc != office.Location || (flag && left == null && right == null) || (!flag && (left != null || right != null)))
		{
			Spawn(office);
		}
		if (Game.GameTime - lastRefresh > 2000)
		{
			Refresh(office);
		}
		if (phase != 0)
		{
			TickAnim(me, state, save);
			return true;
		}
		if (gunLocker.Visible)
		{
			Game.DisableControlThisFrame(Control.Attack);
			return true;
		}
		if (lockerMenu)
		{

			lockerMenu = false;
			ControlOn();
			GssiLog.Write("vault: gun locker menu closed, locker stays open");
		}
		if (menuOpen || me.IsDead || me.IsInVehicle() || !ok)
		{
			return false;
		}
		if (InArea(me, lockerA, lockerB, lockerW))
		{
			if ((office.SecurityLevel & 2) == 0)
			{
				GssiHint.Frame(Text("OFF_GUN_V_DIS", "Купите шкафчик для оружия на dynasty8realestate.com."));
				return true;
			}
			if (me.IsRunning || left == null || !CanUse() || !Close(me, lockerStandOk, lockerStand, left))
			{
				return false;
			}

			GssiHint.Frame(lockerOpen ? Text("OF_VAULT_MENU_C", "~INPUT_CONTEXT~ Настроить набор оружия.~n~~INPUT_FRONTEND_CANCEL~ Закрыть шкафчик.") : Text("OF_VAULT_MENU", "~INPUT_CONTEXT~ Настроить набор оружия"));
			if (Game.IsControlJustPressed(Control.Context))
			{
				if (lockerOpen)
				{
					WalkToMenu(me);
				}
				else
				{
					StartAnim(me, 0, close: false);
				}
			}
			else if (lockerOpen && Game.IsControlJustPressed(Control.FrontendCancel))
			{
				StartAnim(me, 0, close: true);
			}
			return true;
		}
		if (InArea(me, safeA, safeB, safeW))
		{
			if ((office.SecurityLevel & 1) == 0)
			{
				GssiHint.Frame(Text("OFF_VAULT_DIS", "Купите сейф на dynasty8realestate.com."));
				return true;
			}
			if (me.IsRunning || right == null || !CanUse() || !Close(me, safeStandOk, safeStand, right))
			{
				return false;
			}

			GssiHint.Frame(safeOpen ? Text("OF_VAULT_SAFE_2", "~INPUT_CONTEXT~ Закрыть сейф") : Text("OF_VAULT_SAFE_1", "~INPUT_CONTEXT~ Открыть сейф"));
			if (Game.IsControlJustPressed(Control.Context))
			{
				StartAnim(me, 1, safeOpen);
			}
			return true;
		}
		return false;
	}

	private float WalkHeading(int s, string dict, string clip)
	{
		int role = (s == 0) ? 676 : 671;
		if (OfficeWorld.OnlinePose(loc, role, out var _, out var heading))
		{
			return heading;
		}
		return Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_ROTATION, dict, clip, origin.X, origin.Y, origin.Z, originRot.X, originRot.Y, originRot.Z, 0f, 2).Z;
	}

	private void StartAnim(Ped me, int s, bool close)
	{
		side = s;
		closing = close;
		doorFrozen = false;
		if (!Pose(loc, (s == 0) ? 668 : 669, out origin, out originRot))
		{
			GssiLog.Write("vault: no scene origin, toggle without anim");
			AfterAnim();
			GssiLog.Write("vault: " + ((s == 0) ? "gun locker " : "safe ") + (close ? "closed" : "opened") + " (no anim)");
			return;
		}
		string text = Dict(s);
		Function.Call(Hash.REQUEST_ANIM_DICT, text);
		int num = Game.GameTime + 3000;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, text) && Game.GameTime < num)
		{
			Script.Yield();
		}
		if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, text))
		{
			GssiLog.Write("vault: anim dict not loaded");
			AfterAnim();
			return;
		}
		string text2 = (close ? "CLOSE" : "OPEN");
		Vector3 vector = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_POSITION, text, text2, origin.X, origin.Y, origin.Z, originRot.X, originRot.Y, originRot.Z, 0f, 2);
		float heading = WalkHeading(s, text, text2);

		if (s == 1)
		{
			Function.Call(Hash.CLEAR_PED_TASKS_IMMEDIATELY, me.Handle);
		}
		else
		{
			Function.Call(Hash.CLEAR_PED_TASKS, me.Handle);
		}
		ControlOff();
		Function.Call(Hash.TASK_GO_STRAIGHT_TO_COORD, me, vector.X, vector.Y, vector.Z, 1f, 20000, heading, 0.5f);
		phase = 1;
		walkUntil = Game.GameTime + 8000;
		GssiLog.Write("vault: " + ((s == 0) ? "gun locker " : "safe ") + (close ? "close" : "open") + " start, walk to " + vector + " h " + heading.ToString("0.0"));
	}

	private void WalkToMenu(Ped me)
	{
		side = 0;
		closing = false;
		if (!OfficeWorld.OnlinePose(loc, 676, out var pos, out var heading))
		{
			lockerMenu = true;
			gunLocker.Open(stateRef, saveRef);
			return;
		}
		Function.Call(Hash.CLEAR_PED_TASKS, me.Handle);
		ControlOff();
		Function.Call(Hash.TASK_GO_STRAIGHT_TO_COORD, me, pos.X, pos.Y, pos.Z, 1f, 20000, heading, 0.5f);
		phase = 3;
		walkUntil = Game.GameTime + 6000;
		GssiLog.Write("vault: gun locker already open, walk to menu point");
	}

	private Action saveRef;

	private void TickAnim(Ped me, PlayerState state, Action save)
	{
		Game.DisableControlThisFrame(Control.Attack);
		int status = Function.Call<int>(Hash.GET_SCRIPT_TASK_STATUS, me, 2106541073);
		if (phase == 3)
		{
			if (status == 7 || Game.GameTime >= walkUntil || me.IsDead)
			{
				phase = 0;
				Function.Call(Hash.CLEAR_PED_TASKS, me.Handle);
				lockerMenu = true;
				gunLocker.Open(state, save);
				GssiLog.Write("vault: gun locker menu opened");
			}
			return;
		}
		if (phase == 1)
		{
			if (status == 7 || Game.GameTime >= walkUntil)
			{
				string text = Dict(side);
				string text2 = (closing ? "CLOSE" : "OPEN");
				Prop prop = ((side == 0) ? left : right);
				scene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, origin.X, origin.Y, origin.Z, originRot.X, originRot.Y, originRot.Z, 2);

				Function.Call(Hash.SET_SYNCHRONIZED_SCENE_HOLD_LAST_FRAME, scene, true);
				Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, me, scene, text, text2, 1.5f, -1.5f, 13, 16, 1.5f, 0);
				if (prop != null && prop.Exists())
				{
					prop.IsPositionFrozen = false;
					Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, prop, scene, closing ? "CLOSE_DOOR" : "OPEN_DOOR", text, 4f, -4f, 32781, 1000f);
				}
				phase = 2;
			}
			return;
		}
		float num2 = ((scene >= 0 && Function.Call<bool>(Hash.IS_SYNCHRONIZED_SCENE_RUNNING, scene)) ? Function.Call<float>(Hash.GET_SYNCHRONIZED_SCENE_PHASE, scene) : 1f);
		Prop prop2 = ((side == 0) ? left : right);

		if (!doorFrozen && num2 >= ((side == 0) ? 0.85f : 0.95f) && num2 < 0.99f && prop2 != null && prop2.Exists())
		{
			prop2.IsPositionFrozen = true;
			doorFrozen = true;
		}
		if (!(num2 < 0.99f) || me.IsDead)
		{
			if (prop2 != null && prop2.Exists())
			{
				int role = (side == 0) ? (closing ? 666 : 674) : (closing ? 667 : 677);
				if (Pose(loc, role, out var pos, out var rot) && prop2.Position.DistanceTo(pos) > 0.15f)
				{
					prop2.PositionNoOffset = pos;
					prop2.Rotation = rot;
					GssiLog.Write("vault: door snapped to role " + role);
				}
				prop2.IsPositionFrozen = true;
			}
			Function.Call(Hash.CLEAR_PED_TASKS, me.Handle);
			phase = 0;
			scene = -1;
			AfterAnim();
			GssiLog.Write("vault: " + ((side == 0) ? "gun locker " : "safe ") + (closing ? "closed" : "opened"));
			if (side == 0 && !closing && !me.IsDead)
			{

				lockerMenu = true;
				gunLocker.Open(state, save);
				GssiLog.Write("vault: gun locker menu opened");
			}
			else
			{
				ControlOn();
				if (side == 1 && !closing && !me.IsDead) VaultMenu.Open(BusinessBank.CeoId, "Сейф офиса CEO", save);
			}
		}
	}

	private void AfterAnim()
	{
		phase = 0;
		if (side == 0)
		{
			lockerOpen = !closing;
		}
		else
		{
			safeOpen = !closing;
		}
	}
}
