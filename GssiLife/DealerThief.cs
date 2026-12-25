using System;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public sealed class DealerThiefScript : Script
{
	private const int ChaseMs = 90000;
	private const int MinGapMs = 20 * 60000, MaxGapMs = 40 * 60000;
	private static readonly string[] ThiefModels = { "a_m_y_skater_01", "a_m_y_stlat_01", "a_m_y_soucent_01", "a_m_y_methhead_01", "a_m_y_stbla_01", "g_m_y_strpunk_02" };

	private enum Ph { Idle, Loading, Chase, Caught, Over }

	private readonly Random rnd = new Random();
	private Ph ph = Ph.Idle;
	private int nextAt, offAt, phAt, loadAt, dropAt;
	private bool off;
	private Ped thief;
	private Vehicle bike;
	private Blip blip;
	private int dK;
	private long lost;
	private string dName = "";
	private Vector3 start;
	private bool onBike;
	private Model pm, bm;

	public DealerThiefScript()
	{
		Interval = 0;
		Tick += OnTick;
		Aborted += (o, e) => Cleanup(true);
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			int now = Game.GameTime;
			if (now >= offAt)
			{
				offAt = now + 5000;
				bool o = false;
				try { o = GssiLog.Dir != null && File.Exists(Path.Combine(GssiLog.Dir, "dealerthief-off.txt")); } catch { }
				if (o != off) { off = o; GssiLog.Write("dealer thief: " + (o ? "выключено файлом dealerthief-off.txt" : "включено")); if (o) Cleanup(true); }
			}
			if (off || Game.IsLoading) return;
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists()) return;
			if (nextAt == 0) nextAt = now + rnd.Next(MinGapMs, MaxGapMs + 1);
			switch (ph)
			{
				case Ph.Idle:
					if (now < nextAt) break;
					if (me.IsDead || Function.Call<bool>(Hash.GET_MISSION_FLAG) || Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS) || !Function.Call<bool>(Hash.IS_SCREEN_FADED_IN) || GssiHint.ModWindowOpen || RpLoot.Indoors(me))
					{ nextAt = now + 15000; break; }
					Begin(me, now);
					break;
				case Ph.Loading: Loading(me, now); break;
				case Ph.Chase: Chase(me, now); break;
				case Ph.Caught: CaughtTick(me, now); break;
				case Ph.Over:
					if (now >= dropAt || (thief != null && thief.Exists() && thief.Position.DistanceTo(me.Position) > 120f)) Cleanup(false);
					break;
			}
		}
		catch (Exception ex) { Fail("tick", ex); }
	}

	private int errAt;
	private void Fail(string where, Exception ex)
	{
		int now = Game.GameTime;
		if (now - errAt > 20000 || errAt == 0) { errAt = now; GssiLog.Write("dealer thief: " + where + " " + ex.GetType().Name + ": " + ex.Message); }
		Cleanup(true);
	}

	private void Begin(Ped me, int now)
	{
		if (!StreetDealersScript.ThiefBegin(me.Position, out dK, out Ped dealer, out dName, out lost))
		{
			nextAt = now + 60000;
			return;
		}
		start = dealer.Position;
		string pname = ThiefModels[rnd.Next(ThiefModels.Length)];
		pm = new Model(pname);
		if (!pm.IsInCdImage) { pm = new Model("a_m_y_skater_01"); }
		pm.Request();
		onBike = rnd.Next(2) == 0;
		bm = new Model("faggio");
		if (onBike && bm.IsInCdImage) bm.Request(); else onBike = false;
		ph = Ph.Loading; phAt = now; loadAt = now;
		GssiLog.Write("dealer thief: старт у барыги «" + dName + "», украдено " + lost + "/1000 ед., " + (onBike ? "мопед" : "пешком"));
	}

	private void Loading(Ped me, int now)
	{
		if (now - loadAt > 6000) { GssiLog.Write("dealer thief: модель не загрузилась, отмена"); ReturnNow(); return; }
		if (!pm.IsLoaded || (onBike && !bm.IsLoaded)) return;
		Vector3 at = start + new Vector3(1.2f, 1.2f, 0f);
		thief = World.CreatePed(pm, at);
		if (thief == null || !thief.Exists()) { ReturnNow(); return; }
		thief.IsPersistent = true;
		thief.Armor = 0;
		Function.Call(Hash.SET_PED_KEEP_TASK, thief.Handle, true);
		Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, thief.Handle, 0, false);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, thief.Handle, 46, false);
		Vector3 away = FarPoint(me.Position, start);
		if (onBike)
		{
			bike = World.CreateVehicle(bm, at, thief.Heading);
			if (bike != null && bike.Exists())
			{
				bike.IsPersistent = true;
				thief.SetIntoVehicle(bike, VehicleSeat.Driver);
				Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD, thief.Handle, bike.Handle, away.X, away.Y, away.Z, 24f, 0, bike.Model.Hash, 786468, 5f, 1f);
			}
			else onBike = false;
		}
		if (!onBike)
		{
			Function.Call(Hash.SET_PED_MOVE_RATE_OVERRIDE, thief.Handle, 1.15f);
			Function.Call(Hash.TASK_SMART_FLEE_PED, thief.Handle, me.Handle, 600f, -1, false, false);
		}
		blip = thief.AddBlip();
		if (blip != null)
		{
			BlipReg.Add(blip.Handle);
			blip.Color = BlipColor.Red;
			blip.Name = "Вор (товар барыги)";
			Function.Call(Hash.SET_BLIP_FLASHES, blip.Handle, true);
		}
		GssiNotify.Job("Барыга: " + dName, "Покупатель схватил товар и убегает! Догоните вора.");
		ph = Ph.Chase; phAt = now;
	}

	private Vector3 FarPoint(Vector3 me, Vector3 from)
	{
		Vector3 dir = from - me;
		if (dir.Length() < 1f) dir = new Vector3(1f, 0f, 0f);
		dir.Normalize();
		Vector3 probe = from + dir * 350f + new Vector3((float)(rnd.NextDouble() * 120 - 60), (float)(rnd.NextDouble() * 120 - 60), 0f);
		Vector3 on = World.GetNextPositionOnStreet(probe, false);
		return on == Vector3.Zero ? probe : on;
	}

	private void Chase(Ped me, int now)
	{
		if (thief == null || !thief.Exists()) { Lose("вор пропал"); return; }
		if (me.IsDead) { Cleanup(true); return; }
		bool stopped = thief.IsDead;
		if (!stopped)
		{
			bool hit = Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, thief.Handle, me.Handle, true);
			bool offBike = onBike && (bike == null || !bike.Exists() || !thief.IsInVehicle());
			if (hit || thief.IsRagdoll || offBike || (onBike && bike != null && bike.Exists() && (bike.IsDead || bike.EngineHealth < 0f)))
			{
				if (thief.Position.DistanceTo(me.Position) < 60f) stopped = true;
			}
		}
		if (stopped)
		{
			Surrender();
			return;
		}
		if (blip != null && now - phAt >= ChaseMs) { try { if (blip.Exists()) blip.Delete(); } catch { } blip = null; }
		if (now - phAt >= ChaseMs || thief.Position.DistanceTo(me.Position) > 450f) Lose("не догнали");
	}

	private void Surrender()
	{
		try { if (blip != null && blip.Exists()) { Function.Call(Hash.SET_BLIP_FLASHES, blip.Handle, false); } } catch { }
		if (!thief.IsDead)
		{
			thief.Task.ClearAll();
			Function.Call(Hash.CLEAR_PED_TASKS_IMMEDIATELY, thief.Handle);
			Function.Call(Hash.TASK_HANDS_UP, thief.Handle, 120000, Game.Player.Character.Handle, -1, 0);
		}
		ph = Ph.Caught; phAt = Game.GameTime;
		GssiLog.Write("dealer thief: вор остановлен" + (thief.IsDead ? " (убит)" : ""));
	}

	private void CaughtTick(Ped me, int now)
	{
		if (thief == null || !thief.Exists()) { Lose("вор пропал"); return; }
		if (now - phAt > 120000 || thief.Position.DistanceTo(me.Position) > 200f) { Lose("не забрали вовремя"); return; }
		if (thief.Position.DistanceTo(me.Position) > 2.4f || me.IsInVehicle() || GssiHint.ModWindowOpen) return;
		GssiHint.Frame("~INPUT_CONTEXT~ Забрать товар и деньги у вора (вернуть барыге)");
		if (!Game.IsControlJustPressed(Control.Context)) return;
		long bonus = rnd.Next(100, 301);
		StreetDealersScript.ThiefReturn(dK, lost, bonus);
		GssiNotify.Ask("Барыга: " + dName, "товар вернули, премия $" + bonus);
		GssiLog.Write("dealer thief: товар возвращён барыге «" + dName + "», " + lost + "/1000 ед., премия $" + bonus);
		FinishScene(now);
	}

	private void Lose(string why)
	{
		GssiNotify.Job("Барыга: " + dName, "вор скрылся, товар потерян");
		GssiLog.Write("dealer thief: товар потерян (" + why + "), " + lost + "/1000 ед.");
		FinishScene(Game.GameTime);
	}

	private void ReturnNow()
	{

		StreetDealersScript.ThiefReturn(dK, lost, 0);
		GssiLog.Write("dealer thief: вора создать не вышло, товар возвращён");
		Cleanup(true);
	}

	private void FinishScene(int now)
	{
		try { if (blip != null && blip.Exists()) blip.Delete(); } catch { }
		blip = null;
		try
		{
			if (thief != null && thief.Exists() && !thief.IsDead)
			{
				thief.Task.ClearAll();
				Function.Call(Hash.TASK_SMART_FLEE_PED, thief.Handle, Game.Player.Character.Handle, 300f, -1, false, false);
			}
		}
		catch { }
		ph = Ph.Over; dropAt = now + 15000;
	}

	private void Cleanup(bool all)
	{
		try { if (blip != null && blip.Exists()) blip.Delete(); } catch { }
		blip = null;
		try { if (thief != null && thief.Exists()) thief.Delete(); } catch { }
		try { if (bike != null && bike.Exists()) bike.Delete(); } catch { }
		thief = null; bike = null;
		try { if (pm.IsValid) pm.MarkAsNoLongerNeeded(); } catch { }
		try { if (bm.IsValid) bm.MarkAsNoLongerNeeded(); } catch { }
		ph = Ph.Idle;
		nextAt = Game.GameTime + rnd.Next(MinGapMs, MaxGapMs + 1);
	}
}
