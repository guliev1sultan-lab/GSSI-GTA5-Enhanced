using System;
using System.Globalization;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class VehicleWear
{
	internal static readonly string[] Parts = { "Масло", "Тормоза", "Шины", "Двигатель" };
	private static readonly float[] LimitKm = { 50f, 80f, 100f, 200f };
	private static readonly int[] Price = { 800, 1500, 2500, 6000 };
	private static int nextAt;
	private static Vehicle lastVeh;
	private static Vector3 lastPos;
	private static string slowedPlate;

	internal static bool EnabledFor(PlayerState s) => Enabled(s);

	internal static bool IsPersonal(Vehicle v)
	{
		if (v == null || !v.Exists() || TestDriveScript.IsTest(v)) return false;
		VehicleClass c = v.ClassType;
		if (c == VehicleClass.Commercial || c == VehicleClass.Industrial || c == VehicleClass.Utility || c == VehicleClass.Service || c == VehicleClass.Emergency
			|| c == VehicleClass.Military || c == VehicleClass.Vans || c == VehicleClass.Planes || c == VehicleClass.Helicopters || c == VehicleClass.Boats || c == VehicleClass.Trains) return false;
		if (Function.Call<bool>(Hash.GET_MISSION_FLAG)) return false;
		return true;
	}

	private static bool Enabled(PlayerState s) => s != null && OwnerPicks.Mech("auto_shop", "wear") && s.Businesses.Values.Any(b => b.Owned && b.Category == "auto_shop");

	private static string Key(Vehicle v) => "wear." + (v.Mods.LicensePlate ?? "").Trim();

	internal static float[] Km(PlayerState s, Vehicle v)
	{
		var r = new float[4];
		if (v == null || !s.Data.TryGetValue(Key(v), out string str)) return r;
		string[] p = str.Split('|');
		for (int i = 0; i < 4 && i < p.Length; i++) float.TryParse(p[i], NumberStyles.Float, CultureInfo.InvariantCulture, out r[i]);
		return r;
	}

	private static void Save(PlayerState s, Vehicle v, float[] km) => s.Data[Key(v)] = string.Join("|", km.Select(x => x.ToString("0.00", CultureInfo.InvariantCulture)));

	internal static int Percent(float[] km, int i) => (int)Math.Min(150f, km[i] / LimitKm[i] * 100f);

	internal static void Tick(PlayerState s)
	{
		if (Game.GameTime < nextAt) return;
		nextAt = Game.GameTime + 2000;
		if (!Enabled(s)) return;
		Ped me = Game.Player.Character;
		Vehicle v = me.IsInVehicle() && me.CurrentVehicle.Driver == me ? me.CurrentVehicle : null;
		if (v == null || !(v.Model.IsCar || v.Model.IsBike) || TestDriveScript.IsTest(v)) { lastVeh = null; return; }
		if (lastVeh != v) { lastVeh = v; lastPos = v.Position; return; }
		float km = v.Position.DistanceTo(lastPos) / 1000f;
		lastPos = v.Position;
		if (km <= 0f || km > 1.5f) return;
		float[] w = Km(s, v);
		bool[] before = Enumerable.Range(0, 4).Select(i => Percent(w, i) >= 100).ToArray();
		for (int i = 0; i < 4; i++) w[i] += km;
		Save(s, v, w);
		for (int i = 0; i < 4; i++)
			if (!before[i] && Percent(w, i) >= 100) Notification.PostTicker("~o~Износ:~s~ " + Parts[i] + " — пора к мастеру (своя автомастерская, F3 → Бизнесы).", isImportant: true);

		bool weak = Percent(w, 0) >= 100 || Percent(w, 3) >= 100;
		if (weak && slowedPlate != Key(v)) { Function.Call(Hash.MODIFY_VEHICLE_TOP_SPEED, v, -15f); slowedPlate = Key(v); }
		if (Percent(w, 3) >= 120 && v.EngineHealth > 300f) v.EngineHealth -= 2f;
		Function.Call(Hash.SET_VEHICLE_REDUCE_GRIP, v, Percent(w, 2) >= 120);
	}

	internal static long ServiceCost(PlayerState s, Vehicle v, BusinessState shop)
	{
		float[] w = Km(s, v);
		long c = 0;
		for (int i = 0; i < 4; i++) if (Percent(w, i) >= 30) c += Price[i];
		return shop.Supplies >= 10 ? c / 2 : c;
	}

	internal static string Service(PlayerState s, Vehicle v, BusinessState shop)
	{
		long cost = ServiceCost(s, v, shop);
		if (cost <= 0) return "Машина в порядке — обслуживать нечего";
		if (Game.Player.Money < cost) return "Нужно $" + cost.ToString("N0");
		GssiEconomy.Money -= cost;
		GssiLedger.Expense("auto_shop", cost, "Обслуживание своей машины");
		if (shop.Supplies >= 10) shop.Supplies -= 10;
		Save(s, v, new float[4]);
		Function.Call(Hash.MODIFY_VEHICLE_TOP_SPEED, v, 0f);
		Function.Call(Hash.SET_VEHICLE_REDUCE_GRIP, v, false);
		v.EngineHealth = 1000f;
		v.Repair();
		slowedPlate = null;
		return "Машина обслужена за $" + cost.ToString("N0");
	}

	internal static string BuyParts(PlayerState s, BusinessState shop)
	{
		if (shop.Supplies >= 100) return "Склад запчастей полон";
		if (!BusinessBank.Need("auto_shop", 25000)) return "Нужно $25 000";
		GssiLedger.Expense("auto_shop", 25000, "Закупка запчастей");
		shop.Supplies = Math.Min(100, shop.Supplies + 50);
		return "Запчасти закуплены: склад " + shop.Supplies + "/100";
	}
}

public sealed class VehicleBreakdownScript : Script
{
	private readonly Random rnd = new Random();
	private int nextCheck, readAt, nextStall, nextJerk, nextBurst, stallNeed, stallTries, cutsLeft, cutAt;
	private bool stalled, cutOff, smoked;
	private int pe, po, pt; private float eh;
	private int vehHandle;

	public VehicleBreakdownScript() { Interval = 0; Tick += OnTick; }

	private void Reset() { stalled = false; cutOff = false; cutsLeft = 0; smoked = false; vehHandle = 0; }

	private void OnTick(object sender, EventArgs e)
	{
		int now = Game.GameTime;
		try
		{
			if (Game.IsLoading) return;
			if (stalled || cutsLeft > 0) {   } else if (now < nextCheck) return;
			nextCheck = now + 150;
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || me.IsDead || !me.IsInVehicle()) { if (vehHandle != 0) Reset(); return; }
			Vehicle v = me.CurrentVehicle;
			if (v == null || !v.Exists() || v.Driver != me || !VehicleWear.IsPersonal(v)) { if (vehHandle != 0) Reset(); return; }
			PlayerState st = GssiLifeScript.Instance?.StateForMenu;
			if (st == null || !VehicleWear.EnabledFor(st)) return;
			if (vehHandle != v.Handle) { Reset(); vehHandle = v.Handle; nextStall = now + 30000 + rnd.Next(0, 90000); nextJerk = now + 8000; nextBurst = now + 60000 + rnd.Next(0, 120000); }
			if (now >= readAt)
			{
				readAt = now + 1000;
				float[] w = VehicleWear.Km(st, v);
				po = VehicleWear.Percent(w, 0); pt = VehicleWear.Percent(w, 2); pe = VehicleWear.Percent(w, 3);
				eh = v.EngineHealth;
			}
			bool badEngine = po >= 120 || pe >= 120 || eh < 400f;
			bool badTyres = pt >= 120 || pe >= 150;
			if (!badEngine && !badTyres) { if (smoked) { smoked = false; } return; }
			float speed = v.Speed;

			if (badEngine)
			{

				if (v.EngineHealth > 390f) { v.EngineHealth = 390f; if (!smoked) { smoked = true; GssiLog.Write("wear break: дымит (износ масло/мотор/шины " + po + "/" + pe + "/" + pt + "%, здоровье " + eh.ToString("0") + ")"); } }

				if (stalled)
				{
					v.IsEngineRunning = false;
					Function.Call(Hash.SET_VEHICLE_ENGINE_ON, v.Handle, false, true, true);
					if (Game.IsControlJustPressed(Control.VehicleAccelerate))
					{
						stallTries++;
						if (stallTries >= stallNeed)
						{
							stalled = false;
							Function.Call(Hash.SET_VEHICLE_ENGINE_ON, v.Handle, true, false, true);
							v.IsEngineRunning = true;
							Screen.ShowSubtitle("~g~Завелась", 1500);
							nextStall = now + 120000 + rnd.Next(0, 120000) / (pe >= 150 ? 2 : 1);
							GssiLog.Write("wear break: завелась с " + stallTries + "-й попытки");
						}
						else Screen.ShowSubtitle("~o~Не заводится... (" + stallTries + ")", 1200);
					}
					return;
				}
				if (now >= nextStall && speed > 4f)
				{
					stalled = true; stallTries = 0; stallNeed = rnd.Next(2, 5);
					v.IsEngineRunning = false;
					Function.Call(Hash.SET_VEHICLE_ENGINE_ON, v.Handle, false, true, true);
					Screen.ShowSubtitle("~r~Мотор заглох!~s~ Жмите газ, чтобы завести", 3000);
					GssiLog.Write("wear break: мотор заглох (нужно попыток " + stallNeed + ")");
					return;
				}

				if (cutsLeft > 0)
				{
					if (now >= cutAt)
					{
						if (!cutOff) { v.IsEngineRunning = false; Function.Call(Hash.SET_VEHICLE_ENGINE_ON, v.Handle, false, true, true); cutOff = true; cutAt = now + 180; }
						else { v.IsEngineRunning = true; Function.Call(Hash.SET_VEHICLE_ENGINE_ON, v.Handle, true, false, true); cutOff = false; cutsLeft--; cutAt = now + 220; }
					}
				}
				else if (now >= nextJerk && speed > 5f)
				{
					cutsLeft = rnd.Next(2, 4); cutOff = false; cutAt = now;
					nextJerk = now + 15000 + rnd.Next(0, 20000);
				}
			}
			if (badTyres && now >= nextBurst && speed > 12f)
			{
				nextBurst = now + 150000 + rnd.Next(0, 150000);
				int wheel = rnd.Next(0, 4);
				for (int k = 0; k < 4; k++)
				{
					int idx = (wheel + k) % 4;
					if (Function.Call<bool>(Hash.IS_VEHICLE_TYRE_BURST, v.Handle, idx, false)) continue;
					Function.Call(Hash.SET_VEHICLE_TYRE_BURST, v.Handle, idx, false, 1000f);
					Screen.ShowSubtitle("~o~Колесо спустило", 2000);
					GssiLog.Write("wear break: спущено колесо " + idx + " (износ шин " + pt + "%)");
					break;
				}
			}
		}
		catch (Exception ex) { if (now >= nextCheck + 5000) GssiLog.Write("wear break: ошибка " + ex.Message); nextCheck = now + 5000; }
	}
}
