using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal static class FuelSystem
{
	internal static bool Busy;
	internal const float PricePerPercent = 3f;
	internal const int CanPrice = 600;

	internal static readonly Vector3[] Stations =
	{
		new Vector3(-71.3f, -1761.2f, 29.5f),
		new Vector3(264.7f, -1261.0f, 29.2f),
		new Vector3(1208.7f, -1402.6f, 35.2f),
		new Vector3(818.8f, -1029.9f, 26.2f),
		new Vector3(1181.3f, -329.6f, 69.2f),
		new Vector3(621.1f, 269.5f, 103.0f),
		new Vector3(-1437.6f, -276.4f, 46.2f),
		new Vector3(-2096.6f, -318.1f, 13.0f),
		new Vector3(-1799.0f, 803.1f, 138.4f),
		new Vector3(-524.8f, -1211.0f, 18.2f),
		new Vector3(2581.6f, 361.6f, 108.5f),
		new Vector3(-319.8f, -1471.8f, 30.6f),
		new Vector3(175.3f, -1561.7f, 29.3f),
		new Vector3(-723.7f, -935.5f, 19.2f),
		new Vector3(-2555.3f, 2334.0f, 33.1f),
		new Vector3(49.7f, 2778.3f, 57.9f),
		new Vector3(264.1f, 2607.1f, 45.0f),
		new Vector3(1207.6f, 2660.2f, 37.8f),
		new Vector3(2538.0f, 2593.8f, 37.9f),
		new Vector3(2680.0f, 3265.0f, 55.2f),
		new Vector3(2005.1f, 3774.3f, 32.2f),
		new Vector3(1688.4f, 4930.9f, 42.1f),
		new Vector3(1039.3f, 2671.8f, 39.5f),
		new Vector3(1785.6f, 3330.5f, 41.4f),
		new Vector3(1702.8f, 6416.9f, 33.6f),
		new Vector3(179.9f, 6602.6f, 31.9f),
		new Vector3(-94.0f, 6420.1f, 31.5f)
	};

	internal static readonly float[] Radius = { 35.0f, 35.0f, 35.0f, 35.0f, 35.0f, 35.0f, 35.0f, 35.0f, 35.0f, 35.0f, 35.0f, 35.0f, 35.0f, 35.0f, 35.0f, 35.0f, 35.0f, 35.0f, 35.0f, 35.0f, 35.0f, 35.0f, 35.0f, 35.0f, 35.0f, 35.0f, 35.0f };

	internal static readonly Vector3[][] PumpSpots =
	{
		new Vector3[] { new Vector3(-63.6f, -1767.9f, 28.3f), new Vector3(-61.0f, -1760.9f, 28.3f), new Vector3(-69.5f, -1758.0f, 28.5f), new Vector3(-72.0f, -1765.1f, 28.5f), new Vector3(-80.2f, -1762.1f, 28.8f), new Vector3(-77.6f, -1755.1f, 28.8f) },
		new Vector3[] { new Vector3(256.4f, -1253.5f, 28.3f), new Vector3(256.4f, -1261.3f, 28.3f), new Vector3(256.4f, -1268.6f, 28.3f), new Vector3(265.1f, -1268.6f, 28.3f), new Vector3(265.1f, -1261.3f, 28.3f), new Vector3(265.1f, -1253.5f, 28.3f), new Vector3(273.8f, -1253.5f, 28.3f), new Vector3(273.8f, -1261.3f, 28.3f), new Vector3(273.8f, -1268.6f, 28.3f) },
		new Vector3[] { new Vector3(1212.9f, -1404.0f, 34.4f), new Vector3(1210.1f, -1406.9f, 34.4f), new Vector3(1204.2f, -1401.0f, 34.4f), new Vector3(1207.1f, -1398.2f, 34.4f) },
		new Vector3[] { new Vector3(810.7f, -1026.2f, 25.4f), new Vector3(810.7f, -1030.9f, 25.4f), new Vector3(819.0f, -1030.9f, 25.4f), new Vector3(819.0f, -1026.2f, 25.4f), new Vector3(827.3f, -1026.2f, 25.6f), new Vector3(827.3f, -1030.9f, 25.6f) },
		new Vector3[] { new Vector3(1186.4f, -338.2f, 68.4f), new Vector3(1179.0f, -339.5f, 68.4f), new Vector3(1177.5f, -331.0f, 68.3f), new Vector3(1184.9f, -329.7f, 68.3f), new Vector3(1183.1f, -321.0f, 68.4f), new Vector3(1175.7f, -322.3f, 68.4f) },
		new Vector3[] { new Vector3(612.4f, 274.0f, 102.3f), new Vector3(612.4f, 263.8f, 102.3f), new Vector3(621.0f, 263.8f, 102.3f), new Vector3(621.0f, 274.0f, 102.3f), new Vector3(629.6f, 274.0f, 102.3f), new Vector3(629.6f, 263.8f, 102.3f) },
		new Vector3[] { new Vector3(-1429.1f, -279.2f, 45.4f), new Vector3(-1438.1f, -268.7f, 45.4f), new Vector3(-1444.5f, -274.2f, 45.4f), new Vector3(-1435.5f, -284.7f, 45.4f) },
		new Vector3[] { new Vector3(-2088.8f, -327.4f, 12.2f), new Vector3(-2088.1f, -321.0f, 12.2f), new Vector3(-2087.2f, -312.8f, 12.2f), new Vector3(-2096.1f, -311.9f, 12.2f), new Vector3(-2096.8f, -320.1f, 12.2f), new Vector3(-2097.5f, -326.5f, 12.2f), new Vector3(-2106.1f, -325.6f, 12.2f), new Vector3(-2105.4f, -319.2f, 12.2f), new Vector3(-2104.5f, -311.0f, 12.2f) },
		new Vector3[] { new Vector3(-1795.9f, 812.0f, 137.7f), new Vector3(-1790.8f, 806.4f, 137.7f), new Vector3(-1797.2f, 800.6f, 137.7f), new Vector3(-1802.3f, 806.1f, 137.7f), new Vector3(-1808.7f, 800.0f, 137.7f), new Vector3(-1803.6f, 794.4f, 137.7f) },
		new Vector3[] { new Vector3(-522.2f, -1217.4f, 17.3f), new Vector3(-524.9f, -1216.2f, 17.3f), new Vector3(-529.5f, -1214.0f, 17.3f), new Vector3(-532.3f, -1212.7f, 17.3f), new Vector3(-528.6f, -1204.8f, 17.3f), new Vector3(-525.8f, -1206.0f, 17.3f), new Vector3(-521.2f, -1208.2f, 17.3f), new Vector3(-518.5f, -1209.5f, 17.3f) },
		new Vector3[] { new Vector3(2588.4f, 358.6f, 107.7f), new Vector3(2588.6f, 364.1f, 107.7f), new Vector3(2581.2f, 364.4f, 107.7f), new Vector3(2580.9f, 358.9f, 107.7f), new Vector3(2573.5f, 359.2f, 107.7f), new Vector3(2573.8f, 364.7f, 107.7f) },
		new Vector3[] { new Vector3(-329.8f, -1471.6f, 29.7f), new Vector3(-324.7f, -1480.4f, 29.7f), new Vector3(-317.3f, -1476.1f, 29.7f), new Vector3(-322.3f, -1467.3f, 29.7f), new Vector3(-314.9f, -1463.0f, 29.7f), new Vector3(-309.9f, -1471.8f, 29.7f) },
		new Vector3[] { new Vector3(181.8f, -1562.0f, 28.3f), new Vector3(175.0f, -1568.4f, 28.3f), new Vector3(169.3f, -1562.3f, 28.3f), new Vector3(176.0f, -1555.9f, 28.3f) },
		new Vector3[] { new Vector3(-732.6f, -932.5f, 18.2f), new Vector3(-732.6f, -939.3f, 18.2f), new Vector3(-724.0f, -939.3f, 18.2f), new Vector3(-724.0f, -932.5f, 18.2f), new Vector3(-715.4f, -932.5f, 18.2f), new Vector3(-715.4f, -939.3f, 18.2f) },
		new Vector3[] { new Vector3(-2551.4f, 2327.1f, 32.2f), new Vector3(-2558.0f, 2326.7f, 32.3f), new Vector3(-2558.5f, 2334.1f, 32.3f), new Vector3(-2552.6f, 2334.5f, 32.3f), new Vector3(-2552.4f, 2341.9f, 32.2f), new Vector3(-2558.8f, 2341.5f, 32.2f) },
		new Vector3[] { new Vector3(50.3f, 2778.5f, 57.0f), new Vector3(48.9f, 2779.6f, 57.0f) },
		new Vector3[] { new Vector3(265.0f, 2607.2f, 44.0f), new Vector3(263.1f, 2606.8f, 44.0f) },
		new Vector3[] { new Vector3(1208.5f, 2659.4f, 36.9f), new Vector3(1209.6f, 2658.4f, 36.9f), new Vector3(1205.9f, 2662.0f, 36.9f) },
		new Vector3[] { new Vector3(2539.8f, 2594.8f, 37.0f) },
		new Vector3[] { new Vector3(2680.9f, 3266.4f, 54.4f), new Vector3(2678.5f, 3262.3f, 54.4f) },
		new Vector3[] { new Vector3(2009.3f, 3776.8f, 31.4f), new Vector3(2006.2f, 3775.0f, 31.4f), new Vector3(2003.9f, 3773.5f, 31.4f), new Vector3(2001.5f, 3772.2f, 31.4f) },
		new Vector3[] { new Vector3(1684.6f, 4931.7f, 41.2f), new Vector3(1690.1f, 4927.8f, 41.2f) },
		new Vector3[] { new Vector3(1043.2f, 2674.4f, 38.7f), new Vector3(1035.4f, 2674.4f, 38.7f), new Vector3(1035.4f, 2667.9f, 38.7f), new Vector3(1043.2f, 2667.9f, 38.7f) },
		new Vector3[] { new Vector3(1785.0f, 3331.5f, 40.3f), new Vector3(1786.1f, 3329.9f, 40.4f) },
		new Vector3[] { new Vector3(1697.8f, 6418.3f, 31.8f), new Vector3(1701.7f, 6416.5f, 31.8f), new Vector3(1705.7f, 6414.6f, 31.8f) },
		new Vector3[] { new Vector3(187.0f, 6606.2f, 31.1f), new Vector3(179.7f, 6604.9f, 31.1f), new Vector3(172.3f, 6603.6f, 31.1f) },
		new Vector3[] { new Vector3(-97.1f, 6416.8f, 30.6f), new Vector3(-91.3f, 6422.5f, 30.6f) }
	};

	internal static readonly string[] Pumps =
	{
		"prop_gas_pump_1a", "prop_gas_pump_1b", "prop_gas_pump_1c", "prop_gas_pump_1d", "prop_gas_pump_old2",
		"prop_gas_pump_old3", "prop_vintage_pump"
	};

	internal static readonly HashSet<string> Electric = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"voltic", "voltic2", "surge", "khamelion", "raiden", "cyclone", "cyclone2", "tezeract", "neon", "imorgon", "iwagen",
		"omnisegt", "virtue", "powersurge", "buffalo5", "dilettante", "dilettante2", "caddy", "caddy2", "caddy3", "airtug",
		"rcbandito", "minitank", "coureur", "vivanite", "inductor", "inductor2", "envisage", "eurosx32"
	};
}

public class FuelScript : Script
{
	private readonly Dictionary<int, float> tank = new Dictionary<int, float>();
	private readonly Dictionary<string, float> saved = new Dictionary<string, float>();
	private readonly List<Blip> blips = new List<Blip>();
	private readonly Random rnd = new Random();
	private Vehicle car;
	private float fuel = 100f, owed;
	private bool usesFuel, filling, atPump, eDown, off, blipsMade, warned, emptyNoted;
	private int lastMs, pumpAt, saveAt, offAt, errAt, nearStation = -1;
	private string key;

	public FuelScript()
	{
		Tick += OnTick;
		Aborted += (s, e) =>
		{
			Pay(); Keep(); Save();
			foreach (Blip b in blips) { try { if (b != null && b.Exists()) b.Delete(); } catch { } }
			blips.Clear();
			FuelSystem.Busy = false;
		};
		Interval = 0;
		Load();
	}

	private static string Dir => GssiLog.Dir;

	private void Load()
	{
		try
		{
			if (Dir == null) return;
			string f = Path.Combine(Dir, "fuel.txt");
			if (!File.Exists(f)) return;
			foreach (string line in File.ReadAllLines(f))
			{
				string[] p = line.Split('|');
				float v;
				if (p.Length == 2 && float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out v)) saved[p[0]] = Math.Max(0f, Math.Min(100f, v));
			}
		}
		catch (Exception ex) { GssiLog.Write("fuel: не прочитан fuel.txt — " + ex.Message); }
	}

	private void Save()
	{
		try
		{
			if (Dir == null) return;
			var lines = new List<string>();
			foreach (var kv in saved) lines.Add(kv.Key + "|" + kv.Value.ToString("0.0", CultureInfo.InvariantCulture));
			File.WriteAllLines(Path.Combine(Dir, "fuel.txt"), lines.ToArray());
		}
		catch (Exception ex) { GssiLog.Write("fuel: не записан fuel.txt — " + ex.Message); }
	}

	private void Keep()
	{
		if (car == null || !usesFuel) return;
		try
		{
			if (car.Exists()) tank[car.Handle] = fuel;
			if (key != null) saved[key] = fuel;
		}
		catch { }
	}

	private void Pay()
	{
		int sum = (int)Math.Round(owed);
		owed = 0f;
		if (sum <= 0) return;
		long money = GssiEconomy.Money;
		GssiEconomy.Money = Math.Max(0, money - sum);
		GssiLog.Write("fuel: заправка оплачена $" + sum + ", в баке " + fuel.ToString("0") + "%");
		GTA.UI.Notification.PostTicker("Заправка: -$" + sum.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ") + ". В баке " + fuel.ToString("0") + "%.", false);
	}

	private void Take(Vehicle v)
	{
		Pay(); Keep();
		filling = false; atPump = false; warned = false; emptyNoted = false; FuelSystem.Busy = false;
		car = v; key = null; usesFuel = false;
		if (v == null) return;
		VehicleClass c = v.ClassType;
		string name = "";
		try { name = Function.Call<string>(Hash.GET_DISPLAY_NAME_FROM_VEHICLE_MODEL, v.Model.Hash) ?? ""; } catch { }
		usesFuel = c != VehicleClass.Cycles && c != VehicleClass.Boats && c != VehicleClass.Helicopters && c != VehicleClass.Planes
			&& c != VehicleClass.Trains && !FuelSystem.Electric.Contains(name);
		if (!usesFuel) return;
		{

			string plate = "";
			try { plate = (Function.Call<string>(Hash.GET_VEHICLE_NUMBER_PLATE_TEXT, v.Handle) ?? "").Trim().ToUpperInvariant(); } catch { }
			string k = plate.Length >= 4 ? plate + "#" + v.Model.Hash : null;
			if (k != null && (saved.ContainsKey(k) || (saved.Count < 300 && Function.Call<bool>(Hash.IS_ENTITY_A_MISSION_ENTITY, v.Handle)))) key = k;
		}
		float f;
		if (tank.TryGetValue(v.Handle, out f)) fuel = f;
		else if (key != null && saved.TryGetValue(key, out f)) fuel = f;
		else fuel = key != null ? 100f : 35f + (float)rnd.NextDouble() * 60f;
		if (tank.Count > 400) tank.Clear();
	}

	private readonly Blip[] stationBlip = new Blip[FuelSystem.Stations.Length];
	private readonly bool[] bad = new bool[FuelSystem.Stations.Length];
	private readonly int[] miss = new int[FuelSystem.Stations.Length];
	private int checkAt;

	private void MakeBlips()
	{
		blipsMade = true;
		try
		{
			string f = Dir == null ? null : Path.Combine(Dir, "fuel-nostation.txt");
			if (f != null && File.Exists(f))
				foreach (string line in File.ReadAllLines(f)) { int i; if (int.TryParse(line.Trim(), out i) && i >= 0 && i < bad.Length) bad[i] = true; }
		}
		catch { }
		for (int i = 0; i < FuelSystem.Stations.Length; i++)
		{
			if (bad[i]) continue;
			try
			{
				Blip b = BlipReg.Make(FuelSystem.Stations[i]);
				if (b == null) continue;
				Function.Call(Hash.SET_BLIP_SPRITE, b.Handle, 361);
				Function.Call(Hash.SET_BLIP_COLOUR, b.Handle, 0);
				Function.Call(Hash.SET_BLIP_SCALE, b.Handle, 0.7f);
				b.Name = "Заправка";
				b.IsShortRange = true;
				blips.Add(b);
				stationBlip[i] = b;
			}
			catch { }
		}
		GssiLog.Write("fuel: система топлива включена, заправок на карте " + blips.Count);
	}

	private void CheckStations(Vector3 me)
	{
		for (int i = 0; i < FuelSystem.Stations.Length; i++)
		{
			if (bad[i] || miss[i] < 0) continue;
			Vector3 c = FuelSystem.Stations[i];
			float rr = FuelSystem.Radius[i];
			if (c.DistanceToSquared(me) > rr * rr) continue;
			bool found = false;
			foreach (string m in FuelSystem.Pumps)
			{
				if (Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, c.X, c.Y, c.Z, rr, Function.Call<int>(Hash.GET_HASH_KEY, m), false, false, false) != 0) { found = true; break; }
			}
			if (found) { miss[i] = -1; continue; }
			if (++miss[i] < 4) continue;
			bad[i] = true;
			try { if (stationBlip[i] != null && stationBlip[i].Exists()) stationBlip[i].Delete(); } catch { }
			blips.Remove(stationBlip[i]); stationBlip[i] = null;
			GssiLog.Write("fuel: в месте " + i + " (" + c.X.ToString("0") + ", " + c.Y.ToString("0") + ") колонок нет — значок снят");
			try { if (Dir != null) File.AppendAllText(Path.Combine(Dir, "fuel-nostation.txt"), i + Environment.NewLine); } catch { }
		}
	}

	private bool PumpNear(Vehicle v)
	{
		Vector3 p = v.Position;
		nearStation = -1;
		for (int i = 0; i < FuelSystem.Stations.Length; i++)
			if (!bad[i] && FuelSystem.Stations[i].DistanceToSquared(p) < (FuelSystem.Radius[i] + 25f) * (FuelSystem.Radius[i] + 25f)) { nearStation = i; break; }
		if (nearStation < 0) return false;
		foreach (Vector3 q in FuelSystem.PumpSpots[nearStation])
			if (Math.Abs(q.Z - p.Z) < 5f && (q.X - p.X) * (q.X - p.X) + (q.Y - p.Y) * (q.Y - p.Y) < 6.5f * 6.5f) return true;
		foreach (string m in FuelSystem.Pumps)
		{
			int h = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, p.X, p.Y, p.Z, 6.5f, Function.Call<int>(Hash.GET_HASH_KEY, m), false, false, false);
			if (h != 0) return true;
		}
		return false;
	}

	private static void Text(string t, float x, float y, float scale, int r, int g, int b, int a, bool right)
	{
		Function.Call(Hash.SET_TEXT_FONT, 4);
		Function.Call(Hash.SET_TEXT_SCALE, 0f, scale);
		Function.Call(Hash.SET_TEXT_COLOUR, r, g, b, a);
		Function.Call(Hash.SET_TEXT_OUTLINE);
		if (right) { Function.Call(Hash.SET_TEXT_JUSTIFICATION, 2); Function.Call(Hash.SET_TEXT_WRAP, 0f, x); }
		Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, "STRING");
		Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, t);
		Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT, x, y, 0);
	}

	private void Hud(Vehicle v)
	{
		float left = 0.017f, w = 0.140f, top = 0.752f;
		try
		{

			float safe = Function.Call<float>(Hash.GET_SAFE_ZONE_SIZE);
			float pad = (1f - safe) * 0.5f;
			left = pad + 0.004f;
			top = 1f - pad - 0.238f;
		}
		catch { }
		int kmh = (int)Math.Round(Math.Abs(v.Speed) * 3.6f);
		Function.Call(Hash.DRAW_RECT, left + w * 0.5f, top + 0.021f, w, 0.044f, 0, 0, 0, 110, false);
		Text(kmh + " км/ч", left + 0.004f, top + 0.001f, 0.36f, 255, 255, 255, 235, false);
		if (!usesFuel) { Text("без топлива", left + w - 0.003f, top + 0.006f, 0.26f, 150, 200, 255, 220, true); return; }
		float f = Math.Max(0f, Math.Min(100f, fuel)) / 100f;
		int r = 255, g = 255, b = 255;
		if (fuel < 10f) { r = 235; g = 50; b = 45; } else if (fuel < 25f) { r = 245; g = 165; b = 40; }
		if (filling) { r = 90; g = 220; b = 120; }
		Text("топливо " + fuel.ToString("0") + "%", left + w - 0.003f, top + 0.006f, 0.26f, r, g, b, 230, true);
		const float barH = 0.006f;
		float barY = top + 0.036f, bw = w - 0.008f, bl = left + 0.004f;
		Function.Call(Hash.DRAW_RECT, bl + bw * 0.5f, barY, bw, barH, 255, 255, 255, 45, false);
		if (f > 0.001f) Function.Call(Hash.DRAW_RECT, bl + bw * f * 0.5f, barY, bw * f, barH, r, g, b, 230, false);
	}

	private void OnTick(object sender, EventArgs e)
	{
		int now = Game.GameTime;
		try
		{
			if (now >= offAt)
			{
				offAt = now + 5000;
				bool was = off;
				off = Dir != null && File.Exists(Path.Combine(Dir, "fuel-off.txt"));
				if (off != was) GssiLog.Write("fuel: " + (off ? "выключено файлом fuel-off.txt" : "включено"));
				if (off) { Pay(); FuelSystem.Busy = false; foreach (Blip b in blips) { try { if (b != null && b.Exists()) b.Delete(); } catch { } } blips.Clear(); blipsMade = false; }
			}
			if (off || Game.IsLoading) { lastMs = now; return; }
			if (!blipsMade) MakeBlips();

			Ped me = Game.Player.Character;
			Vehicle v = me != null && me.Exists() && !me.IsDead && me.IsInVehicle() ? me.CurrentVehicle : null;
			if (v != null && (!v.Exists() || v.Driver != me)) v = null;
			if (now >= checkAt && me != null && me.Exists()) { checkAt = now + 2000; CheckStations(me.Position); }
			if (v == null) { if (car != null) { Take(null); Save(); } lastMs = now; return; }
			if (car == null || car.Handle != v.Handle) Take(v);

			float dt = Math.Min(0.25f, Math.Max(0f, (now - lastMs) / 1000f));
			lastMs = now;

			bool show = !Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE) && !Function.Call<bool>(Hash.IS_HUD_HIDDEN)
				&& !Function.Call<bool>(Hash.IS_CUTSCENE_PLAYING) && Function.Call<bool>(Hash.IS_SCREEN_FADED_IN) && !VehicleWorkshop.Active;
			if (show) Hud(v);
			if (!usesFuel) return;

			bool mission = Function.Call<bool>(Hash.GET_MISSION_FLAG);
			bool engine = Function.Call<bool>(Hash.GET_IS_VEHICLE_ENGINE_RUNNING, v.Handle);
			float speed = Math.Abs(v.Speed);

			if (engine && !mission && !filling && fuel > 0f)
			{
				float rpm = Math.Max(0.2f, Math.Min(1f, v.CurrentRPM));
				fuel = Math.Max(0f, fuel - (0.008f + 0.12f * rpm * rpm) * dt);
			}

			if (fuel <= 0f && !mission)
			{
				if (engine) Function.Call(Hash.SET_VEHICLE_ENGINE_ON, v.Handle, false, true, true);
				if (!emptyNoted) { emptyNoted = true; GssiLog.Write("fuel: бак пуст"); }
			}
			else if (fuel < 10f && !warned) { warned = true; GTA.UI.Notification.PostTicker("~o~Топливо на исходе. Заправки отмечены на карте.", true); }

			if (now >= pumpAt)
			{
				pumpAt = now + 700;
				atPump = speed < 1.5f && PumpNear(v);
				if (!atPump && filling) { filling = false; Pay(); }
			}

			bool eKey = Game.IsKeyPressed(System.Windows.Forms.Keys.E);
			bool press = eKey && !eDown;
			eDown = eKey;
			if (GssiHint.ModWindowOpen) press = false;
			bool stranded = fuel <= 0f && !atPump && speed < 1f && !mission;
			FuelSystem.Busy = show && (atPump || stranded);
			if (!show) return;

			if (atPump)
			{
				if (filling)
				{
					long money = GssiEconomy.Money;
					float add = Math.Min(100f - fuel, 7f * dt);
					if (owed + add * FuelSystem.PricePerPercent > money) { filling = false; Pay(); GTA.UI.Notification.PostTicker("~r~Не хватает денег на топливо.", true); }
					else { fuel += add; owed += add * FuelSystem.PricePerPercent; }
					if (fuel >= 99.95f) { fuel = 100f; filling = false; Pay(); }
					else if (press) { filling = false; Pay(); }
					GssiHint.Frame("Заправка… " + fuel.ToString("0") + "%. E — остановить.", false);
				}
				else if (fuel < 99f)
				{
					GssiHint.Frame("E — заправить машину ($" + ((int)Math.Ceiling((100f - fuel) * FuelSystem.PricePerPercent)) + " до полного)", false);
					if (press) { filling = true; warned = false; emptyNoted = false; Function.Call(Hash.SET_VEHICLE_ENGINE_ON, v.Handle, false, true, true); GssiLog.Write("fuel: заправка начата, в баке " + fuel.ToString("0") + "%"); }
				}
			}
			else if (stranded)
			{
				GssiHint.Frame("Бак пуст. E — привезут канистру ($" + FuelSystem.CanPrice + ")", false);
				if (press)
				{
					long money = GssiEconomy.Money;
					if (money < FuelSystem.CanPrice) GTA.UI.Notification.PostTicker("~r~Не хватает денег на канистру.", true);
					else
					{
						GssiEconomy.Money = money - FuelSystem.CanPrice;
						fuel = 20f; warned = false; emptyNoted = false;
						GssiLog.Write("fuel: канистра, в баке 20%");
						GTA.UI.Notification.PostTicker("Канистра залита: 20% бака. -$" + FuelSystem.CanPrice, false);
					}
				}
			}

			if (now >= saveAt) { saveAt = now + 30000; Keep(); Save(); }
		}
		catch (Exception ex)
		{
			if (now >= errAt) { errAt = now + 30000; GssiLog.Write("fuel: ошибка " + ex.Message); }
		}
	}
}
