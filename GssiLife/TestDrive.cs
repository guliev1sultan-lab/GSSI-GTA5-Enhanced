using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

public sealed class TestDriveScript : Script
{
	private const int DriveMs = 120000;
	private const float MaxDist = 1500f;
	internal const string Plate = "TESTDRIVE";

	private static Vehicle veh;
	private static int phase;
	private static int phaseAt, endAt;
	private static Vector3 backPos;
	private static float backHead;
	private static string pendingModel;
	private static int pendingColor = -1;
	private static Blip blip;
	private static string endWhy = "";
	private static bool logged;

	public static bool Active => phase != 0;
	internal static bool IsTest(Vehicle v)
	{
		try { return v != null && veh != null && v.Exists() && veh.Exists() && v.Handle == veh.Handle; } catch { return false; }
	}

	internal static string Start(string model, int colorId)
	{
		if (phase != 0) return "Тест-драйв уже идёт";
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists() || me.IsDead || me.IsInVehicle()) return "Сейчас нельзя";
		if (Game.Player.WantedLevel > 0) return "Сначала избавьтесь от розыска";
		Model m = new Model(model);
		if (!m.IsInCdImage || !m.IsVehicle) return "Эта машина для тест-драйва недоступна";
		pendingModel = model; pendingColor = colorId;
		backPos = me.Position; backHead = me.Heading;
		phase = 1; phaseAt = Game.GameTime; logged = false;
		Screen.FadeOut(600);
		GssiLog.Write("test drive: старт " + model);
		return null;
	}

	public TestDriveScript()
	{
		Interval = 0;
		Tick += OnTick;
		Aborted += (s, e) => { try { Kill(); } catch { } };
	}

	private static void Kill()
	{
		try { if (blip != null && blip.Exists()) blip.Delete(); } catch { }
		blip = null;
		try { if (veh != null && veh.Exists()) { veh.IsPersistent = true; veh.Delete(); } } catch { }
		veh = null;
		if (phase != 0) { try { Screen.FadeIn(300); } catch { } }
		phase = 0;
	}

	private void OnTick(object sender, EventArgs e)
	{
		if (phase == 0) return;
		try { Step(); }
		catch (Exception ex) { GssiLog.Write("test drive: ошибка " + ex.Message); try { Kill(); } catch { } }
	}

	private void Step()
	{
		int now = Game.GameTime;
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) { Kill(); return; }
		if (phase == 1)
		{
			if (!Screen.IsFadedOut && now - phaseAt < 900) return;
			float[] d = Showroom.Delivery;
			Vector3 at = new Vector3(d[0], d[1], d[2]);
			Model m = new Model(pendingModel);
			if (!m.Request(3000)) { GssiLog.Write("test drive: модель не загрузилась"); phase = 0; Screen.FadeIn(500); GssiNotify.Purchase("~r~Тест-драйв не удался"); return; }
			Function.Call(Hash.CLEAR_AREA_OF_VEHICLES, at.X, at.Y, at.Z, 6f, false, false, false, false, false, false, 0);
			veh = World.CreateVehicle(m, at, d[3]);
			m.MarkAsNoLongerNeeded();
			if (veh == null) { phase = 0; Screen.FadeIn(500); GssiNotify.Purchase("~r~Тест-драйв не удался"); return; }
			veh.IsPersistent = true;
			Function.Call(Hash.SET_VEHICLE_NUMBER_PLATE_TEXT, veh.Handle, Plate);
			if (pendingColor >= 0) { Function.Call(Hash.SET_VEHICLE_COLOURS, veh.Handle, pendingColor, pendingColor); }
			veh.LockStatus = VehicleLockStatus.Unlocked;
			veh.IsEngineRunning = true;
			me.SetIntoVehicle(veh, VehicleSeat.Driver);
			blip = BlipReg.Make(Showroom.Anchor);
			if (blip != null)
			{
				Function.Call(Hash.SET_BLIP_SPRITE, blip.Handle, 225);
				Function.Call(Hash.SET_BLIP_COLOUR, blip.Handle, 5);
				blip.Name = "Вернуться в салон";
				blip.ShowRoute = true;
			}
			endAt = now + DriveMs;
			phase = 2; phaseAt = now;
			Screen.FadeIn(600);
			GssiNotify.Auto("Тест-драйв: 2 минуты. Повреждения бесплатны. Вернитесь в салон или просто выйдите из машины.");
			return;
		}
		if (phase == 2)
		{
			int left = endAt - now;
			string why = null;
			if (veh == null || !veh.Exists() || veh.IsDead) why = "машина разбита";
			else if (left <= 0) why = "время вышло";
			else if (!me.IsInVehicle(veh) && now - phaseAt > 3000) why = "вышли из машины";
			else if (veh.Position.DistanceTo(Showroom.Anchor) > MaxDist) why = "уехали слишком далеко";
			else if (Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, veh.Handle) != 0) why = "въезд в помещение";
			else if (me.IsDead) why = "игрок погиб";
			if (why != null) { endWhy = why; phase = 3; phaseAt = now; Screen.FadeOut(600); return; }

			int sec = Math.Max(0, left / 1000);
			string txt = "ТЕСТ-ДРАЙВ  " + (sec / 60) + ":" + (sec % 60).ToString("00");
			new TextElement(txt, new System.Drawing.PointF(Screen.Width / 2f, 40f), 0.7f, left < 15000 ? System.Drawing.Color.OrangeRed : System.Drawing.Color.White, GTA.UI.Font.ChaletLondon, Alignment.Center, false, true).Draw();
			return;
		}
		if (phase == 3)
		{
			if (!Screen.IsFadedOut && now - phaseAt < 900) return;
			try { if (blip != null && blip.Exists()) blip.Delete(); } catch { }
			blip = null;
			Vector3 to = backPos;
			if (!SimeonShowroomScript.HallUp)
			{
				float[] d = Showroom.Delivery;
				to = new Vector3(d[0], d[1], d[2] + 0.5f);
			}
			me.Task.ClearAllImmediately();
			try { if (veh != null && veh.Exists()) { veh.IsPersistent = true; veh.Delete(); } } catch { }
			veh = null;
			me.Position = to;
			me.Heading = backHead;
			me.IsPositionFrozen = true;
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, to.X, to.Y, to.Z);
			Function.Call(Hash.SET_FOCUS_POS_AND_VEL, to.X, to.Y, to.Z, 0f, 0f, 0f);
			phase = 4; phaseAt = now;
			return;
		}
		if (phase == 4)
		{
			bool ready = Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me.Handle);
			if (!ready && now - phaseAt < 3500) return;
			me.IsPositionFrozen = false;
			Function.Call(Hash.CLEAR_FOCUS);
			phase = 0;
			Screen.FadeIn(700);
			GssiNotify.Auto("Тест-драйв окончен: " + endWhy + ".");
			GssiLog.Write("test drive: конец (" + endWhy + "), игрок возвращён, тестовая машина удалена");
		}
	}
}
