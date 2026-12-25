using System;
using System.Collections.Generic;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public class CarLocksScript : Script
{
	private sealed class Info
	{
		public int Model;
		public bool Locked, NeedWire, Free, Rich;
		public int Seen;
	}

	private readonly Dictionary<int, Info> info = new Dictionary<int, Info>();
	private readonly Random rnd = new Random();
	private bool off, eDown, wasOff;
	private int offAt, scanAt, pruneAt, errAt, lastDrivenHandle;

	private bool picking, wiring;
	private Vehicle pickCar;
	private int pickStart, pickMs;
	private Vector3 pickFrom;
	private string animDict, animName;

	public CarLocksScript()
	{
		Tick += OnTick;
		Aborted += (s, e) => { try { StopAnim(); Release(); } catch { } };
		Interval = 0;
	}

	private static string Dir => GssiLog.Dir;

	private void Release()
	{
		foreach (var kv in info)
		{
			if (!kv.Value.Locked) continue;
			try
			{
				Vehicle v = Entity.FromHandle(kv.Key) as Vehicle;
				if (v != null && v.Exists() && v.Model.Hash == kv.Value.Model) Function.Call(Hash.SET_VEHICLE_DOORS_LOCKED, v.Handle, 1);
			}
			catch { }
		}
		info.Clear();
		picking = false; wiring = false;
	}

	private static bool Skip(VehicleClass c)
	{
		return c == VehicleClass.Cycles || c == VehicleClass.Boats || c == VehicleClass.Helicopters || c == VehicleClass.Planes
			|| c == VehicleClass.Trains || c == VehicleClass.Motorcycles || c == VehicleClass.Emergency || c == VehicleClass.Military
			|| c == VehicleClass.Service || c == VehicleClass.Utility;
	}

	private static bool Rich(VehicleClass c)
	{
		return c == VehicleClass.Super || c == VehicleClass.Sports || c == VehicleClass.SportsClassics || c == VehicleClass.Coupes || c == VehicleClass.Muscle;
	}

	private void Scan(Ped me)
	{
		Vehicle mine = me.IsInVehicle() ? me.CurrentVehicle : null;
		foreach (Vehicle v in World.GetNearbyVehicles(me.Position, 40f))
		{
			if (v == null || !v.Exists()) continue;
			Info i;
			if (info.TryGetValue(v.Handle, out i))
			{
				i.Seen = Game.GameTime;
				if (i.Model != v.Model.Hash) { info.Remove(v.Handle); i = null; }
				else continue;
			}
			i = new Info { Model = v.Model.Hash, Seen = Game.GameTime };
			info[v.Handle] = i;
			VehicleClass c = v.ClassType;
			bool hasDriver = !Function.Call<bool>(Hash.IS_VEHICLE_SEAT_FREE, v.Handle, -1, false);
			bool blipped = Function.Call<int>(Hash.GET_BLIP_FROM_ENTITY, v.Handle) != 0;
			if ((mine != null && v.Handle == mine.Handle) || hasDriver || v.IsPersistent || blipped || Skip(c) || v.IsDead
				|| v.Speed > 0.5f || Function.Call<bool>(Hash.IS_ENTITY_A_MISSION_ENTITY, v.Handle))
			{
				i.Free = true;
				continue;
			}
			i.Rich = Rich(c);
			if (rnd.Next(100) < (i.Rich ? 80 : 55))
			{
				i.Locked = true;
				Function.Call(Hash.SET_VEHICLE_DOORS_LOCKED, v.Handle, 2);
			}
			else i.Free = true;
		}
		if (Game.GameTime > pruneAt)
		{
			pruneAt = Game.GameTime + 20000;
			var drop = new List<int>();
			foreach (var kv in info)
			{
				bool gone = Game.GameTime - kv.Value.Seen > 40000;
				if (!gone)
				{
					Vehicle v = Entity.FromHandle(kv.Key) as Vehicle;
					gone = v == null || !v.Exists();
				}
				if (gone) drop.Add(kv.Key);
			}
			foreach (int k in drop) info.Remove(k);
			if (info.Count > 700) info.Clear();
		}
	}

	private Vehicle DoorCar(Ped me)
	{
		Vehicle best = null;
		float bestD = 999f;
		foreach (Vehicle v in World.GetNearbyVehicles(me.Position, 6f))
		{
			Info i;
			if (v == null || !v.Exists() || !info.TryGetValue(v.Handle, out i) || !i.Locked || i.Model != v.Model.Hash) continue;
			Vector3 mn, mx;
			v.Model.GetDimensions(out mn, out mx);
			Vector3 loc = v.GetPositionOffset(me.Position);
			float hw = (mx.X - mn.X) * 0.5f + 1.4f, hl = (mx.Y - mn.Y) * 0.5f + 0.9f;
			if (Math.Abs(loc.X) > hw || Math.Abs(loc.Y) > hl) continue;
			float d = v.Position.DistanceTo(me.Position);
			if (d < bestD) { bestD = d; best = v; }
		}
		return best;
	}

	private void Bar(string label, float f)
	{
		f = Math.Max(0f, Math.Min(1f, f));
		const float w = 0.20f, y = 0.86f;
		Function.Call(Hash.DRAW_RECT, 0.5f, y, w + 0.006f, 0.028f, 0, 0, 0, 170, false);
		Function.Call(Hash.DRAW_RECT, 0.5f - w * 0.5f + w * f * 0.5f, y, w * f, 0.018f, 242, 179, 76, 235, false);
		Function.Call(Hash.SET_TEXT_FONT, 4);
		Function.Call(Hash.SET_TEXT_SCALE, 0f, 0.34f);
		Function.Call(Hash.SET_TEXT_COLOUR, 255, 255, 255, 235);
		Function.Call(Hash.SET_TEXT_OUTLINE);
		Function.Call(Hash.SET_TEXT_CENTRE, true);
		Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, "STRING");
		Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, label);
		Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT, 0.5f, y - 0.034f, 0);
	}

	private void PlayAnim(Ped me, string dict, string name, int flag)
	{
		animDict = null; animName = null;
		try
		{
			Function.Call(Hash.REQUEST_ANIM_DICT, dict);
			int t0 = Game.GameTime;
			while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict) && Game.GameTime - t0 < 700) Script.Wait(0);
			if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict)) return;
			Function.Call(Hash.TASK_PLAY_ANIM, me.Handle, dict, name, 4f, -4f, -1, flag, 0f, false, false, false);
			animDict = dict; animName = name;
		}
		catch { }
	}

	private void StopAnim()
	{
		try
		{
			Ped me = Game.Player.Character;
			if (animDict != null && me != null && me.Exists()) Function.Call(Hash.STOP_ANIM_TASK, me.Handle, animDict, animName, 2f);
		}
		catch { }
		animDict = null; animName = null;
	}

	private void Alarm(Vehicle v)
	{
		try
		{
			Function.Call(Hash.SET_VEHICLE_ALARM, v.Handle, true);
			Function.Call(Hash.START_VEHICLE_ALARM, v.Handle);
		}
		catch { }
	}

	private int Witnesses(Ped me)
	{
		int n = 0;
		foreach (Ped p in World.GetNearbyPeds(me.Position, 28f))
		{
			if (p == null || !p.Exists() || p.Handle == me.Handle || p.IsDead || !p.IsHuman || p.IsPlayer) continue;
			if (p.IsPersistent) continue;
			if (Function.Call<bool>(Hash.HAS_ENTITY_CLEAR_LOS_TO_ENTITY, p.Handle, me.Handle, 17)) n++;
		}
		return n;
	}

	private void Notice(string why)
	{
		if (Game.Player.WantedLevel < 1)
		{
			Function.Call(Hash.SET_PLAYER_WANTED_LEVEL, Game.Player, 1, false);
			Function.Call(Hash.SET_PLAYER_WANTED_LEVEL_NOW, Game.Player, false);
		}
		GTA.UI.Notification.PostTicker("~r~Заметили:~s~ " + why + " (розыск 1).", false);
		GssiLog.Write("car locks: розыск 1 — " + why);
	}

	private void FinishPick(Ped me, Vehicle v, Info i)
	{
		StopAnim();
		picking = false;
		Function.Call(Hash.SET_VEHICLE_DOORS_LOCKED, v.Handle, 1);
		i.Locked = false; i.NeedWire = true;
		int w = Witnesses(me);
		bool alarm = rnd.Next(100) < (i.Rich ? 35 : 22);
		if (alarm) Alarm(v);
		GTA.UI.Notification.PostTicker("Замок вскрыт." + (alarm ? " ~r~Сработала сигнализация!" : ""), false);
		GssiLog.Write("car locks: вскрыта " + v.Model.Hash + ", сигнализация " + alarm + ", свидетелей " + w);
		if (alarm && rnd.Next(100) < 50) Notice("сработала сигнализация");
		else if (w > 0 && rnd.Next(100) < 30) Notice("кто-то увидел взлом");
	}

	private void FinishWire(Ped me, Vehicle v, Info i)
	{
		StopAnim();
		wiring = false;
		i.NeedWire = false; i.Free = true;
		Function.Call(Hash.SET_VEHICLE_ENGINE_ON, v.Handle, true, true, false);
		GTA.UI.Notification.PostTicker("Мотор заведён.", false);
		GssiLog.Write("car locks: заведена с проводов " + v.Model.Hash);
		if (Witnesses(me) > 0 && rnd.Next(100) < 15) Notice("увидели угон");
	}

	private void OnTick(object sender, EventArgs e)
	{
		int now = Game.GameTime;
		try
		{
			if (now >= offAt)
			{
				offAt = now + 5000;
				off = Dir != null && File.Exists(Path.Combine(Dir, "carlocks-off.txt"));
				if (off != wasOff) { wasOff = off; GssiLog.Write("car locks: " + (off ? "выключено файлом carlocks-off.txt" : "включено")); }
				if (off) { StopAnim(); Release(); }
			}
			if (off || Game.IsLoading) return;
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || me.IsDead || Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE) || !Function.Call<bool>(Hash.IS_SCREEN_FADED_IN))
			{
				if (picking || wiring) { StopAnim(); picking = false; wiring = false; }
				return;
			}
			bool eKey = Game.IsKeyPressed(System.Windows.Forms.Keys.E);
			bool press = eKey && !eDown;
			eDown = eKey;
			if (GssiHint.ModWindowOpen || StreetRaces.Active) press = false;

			if (me.IsInVehicle())
			{
				Vehicle cv = me.CurrentVehicle;
				if (cv != null && cv.Exists() && cv.Driver == me)
				{
					Info ci;
					if (!info.TryGetValue(cv.Handle, out ci)) { ci = new Info { Model = cv.Model.Hash, Free = true, Seen = now }; info[cv.Handle] = ci; }
					lastDrivenHandle = cv.Handle;
					if (ci.NeedWire && !StreetRaces.Active) { WireTick(me, cv, ci, press); return; }
					if (!ci.NeedWire) { ci.Locked = false; ci.Free = true; }
				}
				if (picking) { StopAnim(); picking = false; }
				return;
			}
			if (wiring) { StopAnim(); wiring = false; }

			if (now >= scanAt) { scanAt = now + 500; Scan(me); }

			if (picking)
			{
				Info pi;
				bool bad = pickCar == null || !pickCar.Exists() || !info.TryGetValue(pickCar.Handle, out pi) || me.Position.DistanceTo(pickFrom) > 1.6f
					|| me.Health < me.MaxHealth * 0.3f;
				if (!bad && press) { GTA.UI.Notification.PostTicker("Вскрытие прервано.", false); bad = true; }
				if (bad) { StopAnim(); picking = false; return; }
				float f = (now - pickStart) / (float)pickMs;
				Bar("Вскрытие замка…", f);
				Game.DisableControlThisFrame(Control.Attack);
				Game.DisableControlThisFrame(Control.Aim);
				if (f >= 1f) FinishPick(me, pickCar, info[pickCar.Handle]);
				return;
			}

			Vehicle car = DoorCar(me);
			if (car == null) return;
			if (Function.Call<bool>(Hash.IS_PED_IN_ANY_VEHICLE, me.Handle, false) || me.IsRagdoll || me.IsFalling || me.IsJumping) return;
			GssiHint.Frame("Машина заперта. E — вскрыть отмычкой", false);
			if (press)
			{
				Info ii = info[car.Handle];
				picking = true;
				pickCar = car;
				pickStart = now;
				pickMs = 3000 + rnd.Next(3000) + (ii.Rich ? 500 : 0);
				pickMs = Math.Min(pickMs, 6000);
				pickFrom = me.Position;
				me.Task.TurnTo(car, 400);
				Script.Wait(250);
				PlayAnim(me, "mini@repair", "fixing_a_ped", 49);
				GssiLog.Write("car locks: вскрытие начато " + pickMs + " мс");
			}
		}
		catch (Exception ex)
		{
			if (now >= errAt) { errAt = now + 30000; GssiLog.Write("car locks: ошибка " + ex.Message); }
		}
	}

	private void WireTick(Ped me, Vehicle v, Info i, bool press)
	{
		int now = Game.GameTime;
		if (!wiring)
		{
			if (Function.Call<bool>(Hash.GET_IS_VEHICLE_ENGINE_RUNNING, v.Handle)) Function.Call(Hash.SET_VEHICLE_ENGINE_ON, v.Handle, false, true, true);
			Game.DisableControlThisFrame(Control.VehicleHorn);
			GssiHint.Frame("Зажигание заперто. E — завести с проводов", false);
			if (press)
			{
				wiring = true; pickStart = now; pickMs = 4000 + rnd.Next(4000);
				PlayAnim(me, "veh@std@ds@base", "hotwire", 1);
				GssiLog.Write("car locks: провода " + pickMs + " мс");
			}
			return;
		}
		Game.DisableControlThisFrame(Control.VehicleHorn);
		Game.DisableControlThisFrame(Control.VehicleExit);
		float f = (now - pickStart) / (float)pickMs;
		Bar("Соединяю провода…", f);
		if (press) { StopAnim(); wiring = false; return; }
		if (f >= 1f) FinishWire(me, v, i);
	}
}
