using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;

namespace GssiLife;

internal sealed class OfficeAmenities
{
	private const string WhiskyDict = "anim@safehouse@whisky";

	internal const int DrinkMs = 60000;

	private readonly Wardrobe wardrobe;

	private int loc = -1;

	private bool wardOk;

	private bool dctlOk;

	private bool livOk;

	private Vector3 wardAt;

	private Vector3 dctlA;

	private Vector3 dctlB;

	private Vector3 liv1;

	private Vector3 liv2;

	private Vector3 liv3;

	private Vector3 liv4;

	private float dctlW;

	private bool dctlShown;

	private int scene = -1;

	private int drinks;

	private int lastDrinkAt;

	private int drunkUntil;

	private Prop bottle;

	private Prop tumbler;

	internal static readonly int[] BarRole = new int[3] { 130, 432, 837 };

	internal static readonly int[] BarAreaA = new int[3] { 133, 433, 838 };

	internal static readonly int[] BarAreaB = new int[3] { 134, 434, 839 };

	internal static readonly string[] BarLabel = new string[3] { "SA_WHSKY", "SA_GIN", "SA_RUM" };

	internal static readonly string[] BarFallback = new string[3] { "~INPUT_CONTEXT~ Выпить виски", "~INPUT_CONTEXT~ Выпить джин", "~INPUT_CONTEXT~ Выпить ром" };

	private readonly bool[] barOk = new bool[3];

	private readonly Vector3[] barOrigin = new Vector3[3];

	private readonly Vector3[] barA = new Vector3[3];

	private readonly Vector3[] barB = new Vector3[3];

	private readonly float[] barHeading = new float[3];

	private readonly float[] barW = new float[3];

	private readonly Prop[] restDecanter = new Prop[3];

	private readonly Prop[] restGlass = new Prop[3];

	private bool restReady;

	private int activeBar;

	private Prop trophy;

	private string trophyModel;

	private readonly List<Prop> mapProps = new List<Prop>();

	private string mapShown;

	internal bool Busy => scene >= 0 || wardrobe.Visible;

	internal static string Decanter(int bar)
	{
		return "ba_prop_battle_decanter_0" + (bar + 1) + "_s";
	}

	internal static string Glass(int bar, bool filled)
	{
		return "ex_p_ex_tumbler_0" + (bar + 1) + (filled ? "_s" : "_empty");
	}

	private void RefreshMap(PlayerState state)
	{
		List<string> list = CargoCore.MapMarkers(state);
		string text = string.Join(",", list.ToArray());
		if (text == mapShown)
		{
			return;
		}
		ClearMap();
		mapShown = text;
		if (!OfficeWorld.OnlinePose(loc, 887, out var pos, out var heading))
		{
			GssiLog.Write("office: no map spot");
			return;
		}
		foreach (string item in list)
		{
			Model model = new Model(item);
			if (!model.IsInCdImage || !model.Request(2000))
			{
				GssiLog.Write("office: map marker missing " + item);
				continue;
			}
			Prop prop = World.CreateProp(model, pos, dynamic: false, placeOnGround: false);
			model.MarkAsNoLongerNeeded();
			if (!(prop == null))
			{
				prop.PositionNoOffset = pos;
				prop.Rotation = new Vector3(0f, 0f, heading);
				Function.Call(Hash.SET_ENTITY_COLLISION, prop.Handle, false, false);
				prop.IsPositionFrozen = true;
				mapProps.Add(prop);
			}
		}
		GssiLog.Write("office: map markers " + mapProps.Count + "/" + list.Count);
	}

	private void ClearMap()
	{
		foreach (Prop mapProp in mapProps)
		{
			if (mapProp != null && mapProp.Exists())
			{
				mapProp.Delete();
			}
		}
		mapProps.Clear();
		mapShown = null;
	}

	private void RefreshTrophy(PlayerState state)
	{
		string text = CargoCore.DeskTrophy(CargoCore.Jobs(state));
		if (text == trophyModel && (text == null || (trophy != null && trophy.Exists())))
		{
			return;
		}
		if (trophy != null && trophy.Exists())
		{
			trophy.Delete();
		}
		trophy = null;
		trophyModel = text;
		if (text == null)
		{
			return;
		}
		if (!OfficeWorld.OnlinePose(loc, 810, out var pos, out var heading))
		{
			GssiLog.Write("office: no desk trophy spot");
			return;
		}
		Model model = new Model(text);
		if (model.IsInCdImage && model.Request(2000))
		{
			trophy = World.CreateProp(model, pos, dynamic: false, placeOnGround: false);
			model.MarkAsNoLongerNeeded();
			if (!(trophy == null))
			{
				trophy.PositionNoOffset = pos;
				trophy.Rotation = new Vector3(0f, 0f, heading);
				trophy.IsPositionFrozen = true;
				GssiLog.Write("office: desk trophy " + text);
			}
		}
	}

	internal OfficeAmenities(ObjectPool pool)
	{
		wardrobe = new Wardrobe(pool);
	}

	private static string Text(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private static bool InArea(Ped me, Vector3 a, Vector3 b, float w)
	{
		return Function.Call<bool>(Hash.IS_ENTITY_IN_ANGLED_AREA, me, a.X, a.Y, a.Z, b.X, b.Y, b.Z, w, false, true, 0);
	}

	private void Resolve(int l)
	{
		loc = l;
		ClearRest();
		for (int i = 0; i < 3; i++)
		{
			barOk[i] = OfficeWorld.OnlinePose(l, BarRole[i], out barOrigin[i], out barHeading[i]) && OfficeWorld.OnlineArea(l, BarAreaA[i], BarAreaB[i], out barA[i], out barB[i], out barW[i]);
			if (barW[i] < 1f)
			{
				barW[i] = 1.2f;
			}
		}
		wardOk = OfficeWorld.OnlinePose(l, 40, out wardAt, out var heading);
		dctlOk = OfficeWorld.OnlinePose(l, 909, out dctlA, out heading) && OfficeWorld.OnlinePose(l, 910, out dctlB, out heading);
		dctlW = 2.5f;
		livOk = OfficeWorld.OnlinePose(l, 751, out liv1, out heading) && OfficeWorld.OnlinePose(l, 752, out liv2, out heading) && OfficeWorld.OnlinePose(l, 753, out liv3, out heading) && OfficeWorld.OnlinePose(l, 754, out liv4, out heading);
		GssiLog.Write(string.Concat("office amenities: bars ", barOk[0], "/", barOk[1], "/", barOk[2], " ", barOrigin[0], " ward ", wardOk, " ", wardAt, " dctl ", dctlOk, " liv ", livOk));
	}

	private void PlaceRest()
	{
		restReady = true;
		Function.Call(Hash.REQUEST_ANIM_DICT, "anim@safehouse@whisky");
		int num = Game.GameTime + 3000;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, "anim@safehouse@whisky") && Game.GameTime < num)
		{
			Script.Yield();
		}
		if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, "anim@safehouse@whisky"))
		{
			return;
		}
		for (int i = 0; i < 3; i++)
		{
			if (barOk[i])
			{
				restDecanter[i] = Resting(Decanter(i), "drink_whisky_stage1_bottle", i);
				restGlass[i] = Resting(Glass(i, filled: false), "drink_whisky_stage1_tumbler", i);
			}
		}
		GssiLog.Write("office: bar props placed");
	}

	private Prop Resting(string model, string clip, int b)
	{
		Model model2 = new Model(model);
		if (!model2.IsInCdImage || !model2.Request(2000))
		{
			GssiLog.Write("office: bar model missing " + model);
			return null;
		}
		Vector3 vector = barOrigin[b];
		Vector3 vector2 = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_POSITION, "anim@safehouse@whisky", clip, vector.X, vector.Y, vector.Z, 0f, 0f, barHeading[b], 0f, 2);
		Vector3 rotation = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_ROTATION, "anim@safehouse@whisky", clip, vector.X, vector.Y, vector.Z, 0f, 0f, barHeading[b], 0f, 2);
		Prop prop = World.CreateProp(model2, vector2, dynamic: false, placeOnGround: false);
		model2.MarkAsNoLongerNeeded();
		if (prop == null)
		{
			return null;
		}
		prop.PositionNoOffset = vector2;
		prop.Rotation = rotation;
		Function.Call(Hash.SET_ENTITY_COLLISION, prop.Handle, false, false);
		prop.IsPositionFrozen = true;
		return prop;
	}

	private void ClearRest()
	{
		for (int i = 0; i < 3; i++)
		{
			if (restDecanter[i] != null && restDecanter[i].Exists())
			{
				restDecanter[i].Delete();
			}
			if (restGlass[i] != null && restGlass[i].Exists())
			{
				restGlass[i].Delete();
			}
			restDecanter[i] = (restGlass[i] = null);
		}
		if (trophy != null && trophy.Exists())
		{
			trophy.Delete();
		}
		trophy = null;
		trophyModel = null;
		ClearMap();
		restReady = false;
	}

	private void ShowRest(int b, bool visible)
	{
		if (restDecanter[b] != null && restDecanter[b].Exists())
		{
			restDecanter[b].IsVisible = visible;
		}
		if (restGlass[b] != null && restGlass[b].Exists())
		{
			restGlass[b].IsVisible = visible;
		}
	}

	internal bool Tick(Ped me, BusinessState office, PlayerState state, Action save, bool menuOpen)
	{
		if (loc != office.Location)
		{
			Resolve(office.Location);
		}
		if (!restReady)
		{
			PlaceRest();
		}
		RefreshTrophy(state);
		RefreshMap(state);
		TickDrunk();
		if (scene >= 0)
		{
			TickScene(me);
			return true;
		}
		if (wardrobe.Visible)
		{
			Game.DisableControlThisFrame(Control.Attack);
			return true;
		}
		if (menuOpen || me.IsDead || me.IsInVehicle())
		{
			return false;
		}
		if (dctlOk && InArea(me, dctlA, dctlB, dctlW) && !dctlShown && !Function.Call<bool>(Hash.IS_HELP_MESSAGE_BEING_DISPLAYED))
		{
			GTA.UI.Screen.ShowHelpText(Text("OFF_DCTL_0", "Сядьте на диван, чтобы играть в Don't Cross The Line. Нужно минимум два игрока."), 7000);
			dctlShown = true;
		}
		if (!office.PersonalQuarters && livOk && me.Speed < 0.2f && (InArea(me, liv1, liv3, 1.6f) || InArea(me, liv2, liv4, 1.6f)))
		{
			GssiHint.Frame(Text("OFF_LIV_Q_DIS", "Купите жилое помещение на dynasty8realestate.com, чтобы попасть сюда."));
			return true;
		}
		if (office.PersonalQuarters && wardOk && me.Position.DistanceTo(wardAt) < 1.3f && !me.IsRunning)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ Переодеться (гардероб)");
			if (Game.IsControlJustPressed(Control.Context))
			{
				wardrobe.Open(state, save);
			}
			return true;
		}
		for (int i = 0; i < 3; i++)
		{
			if (barOk[i] && InArea(me, barA[i], barB[i], barW[i]) && !me.IsRunning)
			{
				if (drinks >= 10)
				{
					return false;
				}
				GssiHint.Frame(Text(BarLabel[i], BarFallback[i]));
				if (Game.IsControlJustPressed(Control.Context))
				{
					StartDrink(me, i);
				}
				return true;
			}
		}
		return false;
	}

	private void StartDrink(Ped me, int b)
	{
		Function.Call(Hash.REQUEST_ANIM_DICT, "anim@safehouse@whisky");
		Model model = new Model(Decanter(b));
		Model model2 = new Model(Glass(b, filled: true));
		int num = Game.GameTime + 3000;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, "anim@safehouse@whisky") && Game.GameTime < num)
		{
			Script.Yield();
		}
		if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, "anim@safehouse@whisky") || !model.Request(3000) || !model2.Request(3000))
		{
			GssiLog.Write("office: bar assets not loaded " + b);
			return;
		}
		activeBar = b;
		ShowRest(b, visible: false);
		Vector3 position = barOrigin[b];
		bottle = World.CreateProp(model, position, dynamic: false, placeOnGround: false);
		tumbler = World.CreateProp(model2, position, dynamic: false, placeOnGround: false);
		model.MarkAsNoLongerNeeded();
		model2.MarkAsNoLongerNeeded();
		int num2 = Math.Min(drinks, 3) + 1;
		string text = "drink_whisky_stage" + num2;
		scene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, position.X, position.Y, position.Z, 0f, 0f, barHeading[b], 2);
		Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, me, scene, "anim@safehouse@whisky", text, 4f, -4f, 0, 0, 1148846080, 0);
		if (bottle != null)
		{
			Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, bottle, scene, text + "_bottle", "anim@safehouse@whisky", 4f, -4f, 0, 1148846080);
		}
		if (tumbler != null)
		{
			Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, tumbler, scene, text + "_tumbler", "anim@safehouse@whisky", 4f, -4f, 0, 1148846080);
		}
		GssiLog.Write("office: bar " + b + " " + text);
	}

	private void TickScene(Ped me)
	{
		Game.DisableControlThisFrame(Control.Attack);
		float num = (Function.Call<bool>(Hash.IS_SYNCHRONIZED_SCENE_RUNNING, scene) ? Function.Call<float>(Hash.GET_SYNCHRONIZED_SCENE_PHASE, scene) : 1f);
		if (!(num < 0.99f) || me.IsDead)
		{
			me.Task.ClearAll();
			if (bottle != null && bottle.Exists())
			{
				bottle.Delete();
			}
			if (tumbler != null && tumbler.Exists())
			{
				tumbler.Delete();
			}
			bottle = (tumbler = null);
			ShowRest(activeBar, visible: true);
			scene = -1;
			drinks++;
			lastDrinkAt = Game.GameTime;
			Drunk(me);
		}
	}

	internal static float ShakeOf(int n)
	{
		return (n <= 0) ? 0.1f : Math.Min(1f, (float)n / 10f);
	}

	private void Drunk(Ped me)
	{
		int gameTime = Game.GameTime;
		drunkUntil = ((drunkUntil > gameTime) ? drunkUntil : gameTime) + 60000;
		Function.Call(Hash.STOP_GAMEPLAY_CAM_SHAKING, true);
		Function.Call(Hash.SHAKE_GAMEPLAY_CAM, "DRUNK_SHAKE", ShakeOf(drinks));
		if (drinks >= 2)
		{
			Function.Call(Hash.SET_TIMECYCLE_MODIFIER, "DRUNK");
			Function.Call(Hash.SET_TIMECYCLE_MODIFIER_STRENGTH, 0.25f);
		}
		if (drinks >= 3)
		{
			Function.Call(Hash.REQUEST_ANIM_SET, "move_m@drunk@verydrunk");
			Function.Call(Hash.SET_PED_MOVEMENT_CLIPSET, me, "move_m@drunk@verydrunk", 1f);
			Function.Call(Hash.SET_PED_IS_DRUNK, me, true);
		}
	}

	private void TickDrunk()
	{
		if (drunkUntil != 0 && Game.GameTime > drunkUntil)
		{
			Sober();
		}
	}

	private void Sober()
	{
		drunkUntil = 0;
		drinks = 0;
		Function.Call(Hash.SET_PED_IS_DRUNK, Game.Player.Character, false);
		Function.Call(Hash.CLEAR_TIMECYCLE_MODIFIER);
		Function.Call(Hash.STOP_GAMEPLAY_CAM_SHAKING, true);
		Function.Call(Hash.RESET_PED_MOVEMENT_CLIPSET, Game.Player.Character, 1f);
	}

	internal void Leave()
	{
		dctlShown = false;
		if (wardrobe.Visible)
		{
			wardrobe.Close();
		}
		ClearRest();
	}

	internal void Cleanup()
	{
		wardrobe.Close();
		if (scene >= 0)
		{
			Game.Player.Character.Task.ClearAll();
			scene = -1;
		}
		if (bottle != null && bottle.Exists())
		{
			bottle.Delete();
		}
		if (tumbler != null && tumbler.Exists())
		{
			tumbler.Delete();
		}
		ClearRest();
		if (drunkUntil != 0)
		{
			Sober();
		}
	}
}
