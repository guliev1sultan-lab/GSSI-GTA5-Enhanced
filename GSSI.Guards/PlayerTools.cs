using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Windows.Forms;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;

namespace GSSI.Guards;

public class PlayerTools
{
	[DataContract]
	public class ToolsFile
	{
		[DataMember(Order = 0)] public bool God;
		[DataMember(Order = 1)] public bool Ammo;
		[DataMember(Order = 2)] public List<Spot> Spots = new List<Spot>();
	}

	[DataContract]
	public class Spot
	{
		[DataMember(Order = 0)] public int Kind;
		[DataMember(Order = 1)] public float X;
		[DataMember(Order = 2)] public float Y;
		[DataMember(Order = 3)] public float Z;
	}

	private static readonly string[] SpotName = { "Душ", "Умывальник / туалет" };
	private bool k7, k9;
	private int busyUntil;

	public ToolsFile S = new ToolsFile();
	public Func<bool> MenuOpen = () => false;
	private bool keyWas;
	private bool godApplied, ammoApplied;

	public static readonly (string name, Vector3 pos)[] Places =
	{
		("Дом Майкла (Rockford Hills)", new Vector3(-813.6f, 179.5f, 72.2f)),
		("Дом Франклина (Vinewood Hills)", new Vector3(7.9f, 548.1f, 175.9f)),
		("Трейлер Тревора (Sandy Shores)", new Vector3(1982.1f, 3820.6f, 32.4f)),
		("Аэропорт Лос-Сантоса", new Vector3(-1037.0f, -2737.0f, 20.2f)),
		("Крыша Maze Bank Tower", new Vector3(-75.0f, -818.5f, 326.2f)),
		("Пирс Del Perro", new Vector3(-1604.0f, -1048.0f, 13.0f)),
		("Знак Vinewood", new Vector3(711.0f, 1198.0f, 348.5f)),
		("Гора Чилиад (вершина)", new Vector3(501.8f, 5604.0f, 797.9f)),
		("Сэнди-Шорс", new Vector3(1855.0f, 3683.0f, 34.3f)),
		("Палето-Бэй", new Vector3(-150.0f, 6350.0f, 31.6f)),
		("Форт-Занкудо (у ворот)", new Vector3(-1580.0f, 2780.0f, 17.0f)),
		("Казино Diamond", new Vector3(924.0f, 47.0f, 81.1f)),
		("Лос-Сантос Кастомс (Burton)", new Vector3(-365.4f, -131.8f, 37.9f)),
	};

	public void Load()
	{
		S = Storage.Load<ToolsFile>("player.json") ?? new ToolsFile();
		if (S.Spots == null) S.Spots = new List<Spot>();
	}

	public void Save() => Storage.Save("player.json", S);

	public void Tick()
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;

		if (S.God)
		{
			if (!me.IsInvincible) me.IsInvincible = true;
			Function.Call(Hash.SET_ENTITY_PROOFS, me, true, true, true, true, true, true, true, true);
			if (me.Health < me.MaxHealth) me.Health = me.MaxHealth;
			godApplied = true;
		}
		else if (godApplied)
		{
			me.IsInvincible = false;
			Function.Call(Hash.SET_ENTITY_PROOFS, me, false, false, false, false, false, false, false, false);
			godApplied = false;
		}

		if (S.Ammo)
		{
			Function.Call(Hash.SET_PED_INFINITE_AMMO_CLIP, me, true);
			ammoApplied = true;
		}
		else if (ammoApplied)
		{
			Function.Call(Hash.SET_PED_INFINITE_AMMO_CLIP, me, false);
			ammoApplied = false;
		}

		bool down = Game.IsKeyPressed(Keys.ControlKey) && Game.IsKeyPressed(Keys.NumPad0);
		if (down && !keyWas && !MenuOpen())
		{
			string msg = ToWaypoint();
			GTA.UI.Screen.ShowSubtitle(msg, 2000);
		}
		keyWas = down;
		if (!MenuOpen()) SpotsTick(me);
	}

	private void SpotsTick(Ped me)
	{
		bool ctrl = Game.IsKeyPressed(Keys.ControlKey);
		bool n7 = ctrl && Game.IsKeyPressed(Keys.NumPad7), n9 = ctrl && Game.IsKeyPressed(Keys.NumPad9);
		if (n7 && !k7) Mark(me, 0);
		if (n9 && !k9) Mark(me, 1);
		k7 = n7; k9 = n9;
		if (Game.GameTime < busyUntil || me.IsInVehicle() || me.IsDead) return;
		foreach (Spot sp in S.Spots)
		{
			if (me.Position.DistanceTo(new Vector3(sp.X, sp.Y, sp.Z)) > 1.3f) continue;
			GssiHint.Frame(sp.Kind == 0 ? "~INPUT_CONTEXT~ Принять душ" : "~INPUT_CONTEXT~ Умыться");
			if (Game.IsControlJustPressed(GTA.Control.Context)) Use(me, sp.Kind);
			return;
		}
	}

	private void Mark(Ped me, int kind)
	{
		Vector3 p = me.Position;
		Spot near = S.Spots.Find(x => x.Kind == kind && p.DistanceTo(new Vector3(x.X, x.Y, x.Z)) < 1.5f);
		if (near != null)
		{
			S.Spots.Remove(near);
			GTA.UI.Screen.ShowSubtitle(SpotName[kind] + ": отметка убрана", 2500);
		}
		else
		{
			S.Spots.Add(new Spot { Kind = kind, X = p.X, Y = p.Y, Z = p.Z });
			GTA.UI.Screen.ShowSubtitle(SpotName[kind] + ": запомнил это место", 2500);
		}
		Save();
	}

	private void Use(Ped me, int kind)
	{
		busyUntil = Game.GameTime + 2000;
		Function.Call(Hash.DO_SCREEN_FADE_OUT, 600);
		Script.Wait(700);
		Function.Call(Hash.CLEAR_PED_BLOOD_DAMAGE, me);
		Function.Call(Hash.RESET_PED_VISIBLE_DAMAGE, me);
		Function.Call(Hash.CLEAR_PED_ENV_DIRT, me);
		if (kind == 0)
		{
			World.CurrentTimeOfDay = World.CurrentTimeOfDay.Add(TimeSpan.FromMinutes(20));
			if (me.Health < me.MaxHealth) me.Health = Math.Min(me.MaxHealth, me.Health + 25);
			Function.Call(Hash.SET_PED_WETNESS_HEIGHT, me, 2f);
		}
		else
		{
			World.CurrentTimeOfDay = World.CurrentTimeOfDay.Add(TimeSpan.FromMinutes(5));
		}
		Script.Wait(1200);
		Function.Call(Hash.DO_SCREEN_FADE_IN, 600);
		GTA.UI.Screen.ShowSubtitle(kind == 0 ? "Вы приняли душ" : "Вы умылись", 2000);
	}

	public string ToWaypoint()
	{
		if (!Function.Call<bool>(Hash.IS_WAYPOINT_ACTIVE)) return "Поставьте метку на карте";
		Vector3 w = World.WaypointPosition;
		Teleport(new Vector3(w.X, w.Y, 0f), findGround: true);
		return "Телепорт на метку";
	}

	public void Teleport(Vector3 pos, bool findGround)
	{
		Ped me = Game.Player.Character;
		Entity who = me.IsInVehicle() && me.CurrentVehicle.Driver == me ? (Entity)me.CurrentVehicle : me;
		Vector3 origin = who.Position;
		global::TeleGuard.Until = Game.GameTime + 60000;
		Function.Call(Hash.DO_SCREEN_FADE_OUT, 250);
		Frame.Yield();
		if (!findGround)
		{
			Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, who, pos.X, pos.Y, pos.Z, false, false, false);
			global::TeleGuard.Until = Game.GameTime + 4000;
			Function.Call(Hash.DO_SCREEN_FADE_IN, 400);
			return;
		}
		bool okGround = false; float gz = 0f; int ints = 0; bool intsReady = false;
		try
		{
			Function.Call(Hash.FREEZE_ENTITY_POSITION, who, true);
			Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, who, pos.X, pos.Y, 400f, false, false, false);
			Function.Call(Hash.SET_FOCUS_POS_AND_VEL, pos.X, pos.Y, 60f, 0f, 0f, 0f);
			Function.Call(Hash.NEW_LOAD_SCENE_START_SPHERE, pos.X, pos.Y, 60f, 120f, 0);
			int until = Game.GameTime + 12000, groundAt = 0, stable = 0;
			var pinned = new System.Collections.Generic.List<int>();
			while (Game.GameTime < until)
			{
				for (int k = 0; k < 6; k++) Frame.Yield();
				float[] probes = { 1000f, 600f, 300f, 150f, 80f };
				bool got = false; float z = 0f;
				foreach (float pr in probes)
				{
					Function.Call(Hash.REQUEST_COLLISION_AT_COORD, pos.X, pos.Y, pr);
					OutputArgument ga = new OutputArgument();
					if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, pos.X, pos.Y, pr, ga, false, false)) { z = ga.GetResult<float>(); got = true; break; }
				}
				if (!got) { stable = 0; continue; }
				if (!okGround || Math.Abs(z - gz) > 0.5f) { stable = 0; groundAt = Game.GameTime; } else stable++;
				okGround = true; gz = z;
				Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, who, pos.X, pos.Y, gz + 1f, false, false, false);
				Function.Call(Hash.SET_FOCUS_POS_AND_VEL, pos.X, pos.Y, gz, 0f, 0f, 0f);

				intsReady = true;
				for (int ix = -3; ix <= 3; ix++)
					for (int iy = -3; iy <= 3; iy++)
					{
						int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, pos.X + ix * 8f, pos.Y + iy * 8f, gz + 1f);
						if (id == 0) continue;
						if (Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, id) || Function.Call<bool>(Hash.IS_INTERIOR_CAPPED, id)) continue;
						if (!pinned.Contains(id)) { pinned.Add(id); Function.Call(Hash.PIN_INTERIOR_IN_MEMORY, id); }
						if (!Function.Call<bool>(Hash.IS_INTERIOR_READY, id)) intsReady = false;
					}
				ints = pinned.Count;
				bool col = Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, who);
				bool scene = Function.Call<bool>(Hash.IS_NEW_LOAD_SCENE_LOADED);
				int waited = Game.GameTime - groundAt;
				if (stable >= 3 && col && waited > 1200 && ((intsReady && scene) || waited > 7000)) break;
			}
			foreach (int id in pinned) { try { Function.Call(Hash.UNPIN_INTERIOR, id); } catch { } }
		}
		catch (Exception ex) { try { GssiLife.GssiLog.Write("teleport: ошибка " + ex.Message); } catch { } }
		finally
		{
			try { Function.Call(Hash.NEW_LOAD_SCENE_STOP); } catch { }
			try { Function.Call(Hash.CLEAR_FOCUS); } catch { }
		}
		if (okGround)
		{
			Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, who, pos.X, pos.Y, gz + 1f, false, false, false);
			GssiLife.GssiLog.Write("teleport: на метку " + pos.X.ToString("0.0") + ", " + pos.Y.ToString("0.0") + ", земля z=" + gz.ToString("0.0") + ", помещений рядом " + ints + ", готовы=" + intsReady);
		}
		else
		{

			Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, who, origin.X, origin.Y, origin.Z, false, false, false);
			GssiLife.GssiLog.Write("teleport: земля в " + pos.X.ToString("0.0") + ", " + pos.Y.ToString("0.0") + " не загрузилась за 12 с — возвращён на прежнее место");
			GTA.UI.Screen.ShowSubtitle("~y~Место не загрузилось — вернул обратно. Попробуйте ещё раз.", 4000);
		}
		try { who.Velocity = Vector3.Zero; } catch { }
		for (int k = 0; k < 10; k++) Frame.Yield();
		try { Function.Call(Hash.FREEZE_ENTITY_POSITION, who, false); } catch { }
		global::TeleGuard.Until = Game.GameTime + 4000;
		Function.Call(Hash.DO_SCREEN_FADE_IN, 400);
	}
}
