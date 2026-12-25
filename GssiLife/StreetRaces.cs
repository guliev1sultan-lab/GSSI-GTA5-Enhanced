using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;

namespace GssiLife;

internal static class StreetRaces
{
	internal static bool Active;
}

public class StreetRacesScript : Script
{
	private sealed class Spot
	{
		public Vector3 Anchor;
		public Vector3[][] Routes;
		public string Name;
		public Blip Blip;
	}

	private sealed class Opp
	{
		public Ped Ped;
		public Vehicle Car;
		public int Prog;
		public int FinishedAt;
		public int StuckSince;
		public float Speed;
	}

	private enum Phase { Idle, Menu, Count, Run, End }

	private static readonly string[] CarModels = { "comet2", "jester", "banshee", "carbonizzare", "feltzer2", "ninef", "massacro", "sultan", "elegy2", "coquette", "buffalo2", "surano" };
	private static readonly string[] PedModels = { "a_m_y_hipster_01", "a_m_y_runner_01", "a_m_y_vinewood_01", "a_m_y_genstreet_01", "a_m_y_beach_01" };
	private static readonly int[] Stakes = { 1000, 5000, 20000 };

	private static readonly string[] SpotNames = { "Порт Элизиан", "Даунтаун", "Вайнвуд-Хиллс", "Веспуччи-Бич" };
	private static readonly Vector3[][][] SpotRoutes =
	{
		new Vector3[][]
		{
			new Vector3[] { new Vector3(-223.5f, -2622.9f, 5.0f), new Vector3(85.8f, -2612.0f, 5.1f), new Vector3(212.3f, -2393.2f, 6.9f), new Vector3(357.3f, -2234.8f, 9.5f), new Vector3(-23.0f, -2042.4f, 18.2f), new Vector3(-293.3f, -2107.8f, 21.4f), new Vector3(-465.2f, -1966.1f, 24.1f), new Vector3(-723.6f, -2135.8f, 12.7f), new Vector3(-1056.6f, -2581.1f, 12.7f), new Vector3(-910.5f, -2690.2f, 12.8f), new Vector3(-816.1f, -2554.5f, 12.8f), new Vector3(-524.5f, -2171.3f, 5.7f), new Vector3(-709.0f, -1941.6f, 6.6f), new Vector3(-904.4f, -2095.3f, 8.1f), new Vector3(-1088.1f, -2009.9f, 12.2f), new Vector3(-768.9f, -1611.7f, 13.6f) },
			new Vector3[] { new Vector3(-379.1f, -2499.2f, 5.0f), new Vector3(-98.8f, -2625.7f, 5.1f), new Vector3(162.1f, -2473.3f, 5.0f), new Vector3(439.2f, -2514.3f, 14.0f), new Vector3(703.5f, -2793.8f, 5.3f), new Vector3(755.0f, -2427.8f, 19.4f), new Vector3(725.8f, -2055.0f, 28.3f), new Vector3(399.5f, -2142.4f, 15.9f), new Vector3(84.6f, -2036.5f, 17.4f), new Vector3(-162.3f, -2050.9f, 23.2f), new Vector3(-393.9f, -2151.7f, 9.5f), new Vector3(-679.4f, -2341.7f, 12.2f), new Vector3(-1035.9f, -2074.2f, 12.4f), new Vector3(-946.1f, -1813.9f, 18.8f), new Vector3(-642.8f, -1399.6f, 10.2f), new Vector3(-534.4f, -1042.8f, 21.7f) },
			new Vector3[] { new Vector3(112.7f, -3059.5f, 5.0f), new Vector3(168.7f, -2845.6f, 5.0f), new Vector3(271.5f, -2686.3f, 5.0f), new Vector3(294.4f, -2852.0f, 5.0f), new Vector3(286.3f, -3070.4f, 4.9f), new Vector3(181.4f, -3328.4f, 4.8f), new Vector3(305.8f, -3211.1f, 4.8f), new Vector3(194.1f, -2947.2f, 5.4f), new Vector3(264.8f, -2673.2f, 17.9f), new Vector3(1173.9f, -2573.4f, 34.0f), new Vector3(1637.1f, -2533.4f, 72.6f), new Vector3(1697.4f, -2349.5f, 100.7f), new Vector3(1817.1f, -1645.1f, 116.8f), new Vector3(1821.9f, -1450.3f, 121.0f), new Vector3(1965.4f, -919.1f, 78.0f), new Vector3(1338.0f, -1626.8f, 51.4f) }
		},
		new Vector3[][]
		{
			new Vector3[] { new Vector3(-438.8f, -657.8f, 30.1f), new Vector3(-769.3f, -651.1f, 29.0f), new Vector3(-1001.5f, -451.7f, 36.3f), new Vector3(-1035.7f, -293.5f, 36.8f), new Vector3(-880.7f, -132.6f, 36.9f), new Vector3(-762.4f, -337.5f, 35.3f), new Vector3(-602.6f, -452.8f, 33.5f), new Vector3(-604.6f, -214.5f, 36.1f), new Vector3(-729.1f, 9.2f, 37.1f), new Vector3(-864.6f, 110.9f, 53.5f), new Vector3(-579.2f, 127.2f, 60.8f), new Vector3(-124.3f, 74.2f, 70.1f), new Vector3(33.8f, -19.1f, 68.5f), new Vector3(171.6f, -208.4f, 53.2f), new Vector3(333.1f, -350.3f, 45.6f), new Vector3(243.5f, -199.4f, 53.3f) },
			new Vector3[] { new Vector3(-219.2f, -558.1f, 33.7f), new Vector3(-239.4f, -398.1f, 29.4f), new Vector3(-461.7f, -251.4f, 35.1f), new Vector3(-532.1f, -451.4f, 33.3f), new Vector3(-1141.7f, -642.7f, 10.6f), new Vector3(-1640.0f, -713.4f, 10.2f), new Vector3(-2002.3f, -393.4f, 11.0f), new Vector3(-1639.4f, -593.0f, 32.6f), new Vector3(-1283.7f, -493.4f, 32.2f), new Vector3(-1089.1f, -411.7f, 35.6f), new Vector3(-861.5f, -670.4f, 26.8f), new Vector3(-856.0f, -851.0f, 18.3f), new Vector3(-767.4f, -1132.6f, 9.7f), new Vector3(-656.1f, -1483.2f, 9.7f), new Vector3(-678.8f, -1671.6f, 24.2f), new Vector3(-490.5f, -1781.7f, 20.0f) }
		},
		new Vector3[][]
		{
			new Vector3[] { new Vector3(854.6f, 1288.0f, 357.9f), new Vector3(433.5f, 1301.1f, 269.8f), new Vector3(448.8f, 1103.9f, 231.7f), new Vector3(450.7f, 879.9f, 197.0f), new Vector3(296.4f, 1003.9f, 209.5f), new Vector3(145.3f, 938.7f, 209.1f), new Vector3(-352.3f, 964.1f, 232.3f), new Vector3(-586.4f, 979.6f, 240.6f), new Vector3(-806.9f, 961.1f, 235.5f), new Vector3(-1640.2f, 1015.9f, 152.5f), new Vector3(-1492.1f, 2141.6f, 55.8f), new Vector3(-1075.2f, 2195.4f, 87.8f), new Vector3(-817.8f, 1809.1f, 167.0f), new Vector3(-767.7f, 1633.2f, 205.2f), new Vector3(-719.8f, 1165.9f, 263.0f), new Vector3(-360.2f, 1452.2f, 287.9f) },
			new Vector3[] { new Vector3(850.1f, 1342.5f, 351.8f), new Vector3(528.1f, 1329.3f, 288.6f), new Vector3(516.2f, 1093.5f, 229.5f), new Vector3(463.6f, 872.8f, 197.0f), new Vector3(821.4f, 959.2f, 237.8f), new Vector3(926.0f, 730.1f, 181.6f), new Vector3(1084.5f, 782.1f, 152.7f), new Vector3(1035.4f, 1505.4f, 174.0f), new Vector3(140.9f, 1644.3f, 227.9f), new Vector3(304.8f, 1005.8f, 209.5f), new Vector3(-315.6f, 1021.0f, 232.8f), new Vector3(-720.1f, 998.1f, 237.0f), new Vector3(-725.3f, 1158.0f, 262.4f), new Vector3(-426.6f, 1414.9f, 292.1f), new Vector3(-192.9f, 1468.4f, 288.0f), new Vector3(240.4f, 1347.8f, 237.5f) }
		},
		new Vector3[][]
		{
			new Vector3[] { new Vector3(-1091.5f, -1715.1f, 3.4f), new Vector3(-1086.3f, -1467.6f, 4.1f), new Vector3(-873.4f, -1183.6f, 4.0f), new Vector3(-692.1f, -1570.6f, 16.9f), new Vector3(-762.4f, -1786.0f, 27.9f), new Vector3(-695.6f, -2000.8f, 25.1f), new Vector3(-416.8f, -1852.3f, 19.2f), new Vector3(-247.2f, -1843.2f, 28.2f), new Vector3(-165.0f, -2073.0f, 24.8f), new Vector3(39.0f, -2043.8f, 17.3f), new Vector3(245.9f, -2062.8f, 16.7f), new Vector3(375.8f, -1918.2f, 23.6f), new Vector3(517.1f, -1708.1f, 28.6f), new Vector3(1033.8f, -1763.7f, 34.8f), new Vector3(1322.3f, -1626.6f, 51.2f), new Vector3(1187.0f, -1433.9f, 34.0f) }
		}
	};

	private readonly List<Spot> spots = new List<Spot>();
	private readonly List<Opp> opps = new List<Opp>();
	private readonly List<Vector3> cps = new List<Vector3>();
	private readonly List<float> cpDir = new List<float>();
	private readonly Random rnd = new Random();
	private Phase phase = Phase.Idle;
	private bool off, wasOff, blipsOn, eDown, backDown, k1, k2, k3;
	private int offAt, errAt, spotAt, menuAt, cleanAt;
	private Spot cur;
	private Vector3 startPos;
	private float startHeading;
	private int stake, variant, total, playerProg, countAt, runStart, noticeAt, outCarSince, endAt, place;
	private bool noticed, countWent;
	private Vehicle playerCar;
	private Blip cpBlip;

	public StreetRacesScript()
	{
		for (int i = 0; i < SpotNames.Length; i++) spots.Add(new Spot { Anchor = SpotRoutes[i][0][0], Routes = SpotRoutes[i], Name = SpotNames[i] });
		Tick += OnTick;
		Aborted += (s, e) => { try { Cleanup("перезагрузка скриптов"); Blips(false); } catch { } };
		Interval = 0;
	}

	private static string Dir => GssiLog.Dir;

	private static bool Night()
	{
		int h = Function.Call<int>(Hash.GET_CLOCK_HOURS);
		return h >= 21 || h < 5;
	}

	private void Blips(bool on)
	{
		if (on == blipsOn) return;
		blipsOn = on;
		foreach (Spot s in spots)
		{
			try { if (s.Blip != null && s.Blip.Exists()) s.Blip.Delete(); } catch { }
			s.Blip = null;
			if (!on) continue;
			try
			{
				Blip b = BlipReg.Make(s.Anchor);
				if (b == null) continue;
				Function.Call(Hash.SET_BLIP_SPRITE, b.Handle, 315);
				Function.Call(Hash.SET_BLIP_COLOUR, b.Handle, 5);
				Function.Call(Hash.SET_BLIP_SCALE, b.Handle, 0.8f);
				b.Name = "Уличная гонка";
				b.IsShortRange = true;
				s.Blip = b;
			}
			catch { }
		}
		GssiLog.Write("race: значки сбора " + (on ? "включены (ночь)" : "сняты"));
	}

	private void EnsureAhead() { }

	private bool Begin(Ped me, Vehicle v, int stakeIdx)
	{
		stake = Stakes[stakeIdx];
		if (Game.Player.WantedLevel > 0) { GTA.UI.Notification.PostTicker("Гонка: пока вас ищут, никто не поедет.", false); return false; }
		if (GssiEconomy.Money < stake) { GTA.UI.Notification.PostTicker("~r~Гонка:~s~ не хватает денег на ставку.", false); return false; }
		playerCar = v;
		startPos = v.Position;
		startHeading = v.Heading;
		variant = rnd.Next(cur.Routes.Length);
		cps.Clear(); cpDir.Clear();
		cps.AddRange(cur.Routes[variant]);
		total = cps.Count;
		int want = 3 + rnd.Next(3);
		double rad = startHeading * Math.PI / 180.0;
		Vector3 fwd = new Vector3((float)(-Math.Sin(rad)), (float)Math.Cos(rad), 0f);
		Vector3 right = new Vector3(fwd.Y, -fwd.X, 0f);
		float[][] slots = { new float[] { -3.8f, 0f }, new float[] { 3.8f, 0f }, new float[] { -3.8f, 8.5f }, new float[] { 3.8f, 8.5f }, new float[] { 0f, 17f } };
		for (int i = 0; i < want && i < slots.Length; i++)
		{
			Vector3 pos = startPos + right * slots[i][0] - fwd * slots[i][1];
			Opp o = SpawnOpp(pos, startHeading);
			if (o != null) opps.Add(o);
		}
		if (opps.Count < 2)
		{
			GTA.UI.Notification.PostTicker("Гонка: не нашлось места для соперников. Отъедите на открытое место.", false);
			GssiLog.Write("race: соперников удалось создать " + opps.Count + " — отмена");
			DeleteOpps();
			cps.Clear(); cpDir.Clear();
			return false;
		}
		GssiEconomy.Money -= stake;
		StreetRaces.Active = true;
		playerProg = 0;
		place = 0;
		noticed = false; countWent = false;
		outCarSince = 0;
		noticeAt = rnd.Next(100) < 45 ? Game.GameTime + 18000 + rnd.Next(30000) : 0;
		countAt = Game.GameTime;
		phase = Phase.Count;
		foreach (Opp o in opps) { try { o.Car.IsPositionFrozen = true; } catch { } }
		try { v.IsPositionFrozen = true; } catch { }
		cpBlip = BlipReg.Make(cps[0]);
		if (cpBlip != null)
		{
			Function.Call(Hash.SET_BLIP_SPRITE, cpBlip.Handle, 1);
			Function.Call(Hash.SET_BLIP_COLOUR, cpBlip.Handle, 5);
			Function.Call(Hash.SET_BLIP_ROUTE, cpBlip.Handle, true);
			cpBlip.Name = "Чекпоинт";
		}
		GTA.UI.Notification.PostTicker("Гонка: ставка $" + stake.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ") + ", соперников " + opps.Count + ". Приготовьтесь.", false);
		GssiLog.Write("race: старт, точка " + cur.Name + ", ставка $" + stake + ", соперников " + opps.Count + ", набор " + variant + ", чекпоинтов " + total);
		return true;
	}

	private Opp SpawnOpp(Vector3 pos, float heading)
	{
		Vehicle car = null;
		for (int t = 0; t < 4 && car == null; t++)
		{
			Model m = new Model(CarModels[rnd.Next(CarModels.Length)]);
			if (!Spawn.Known(m)) continue;
			car = Spawn.Vehicle(m, pos, heading, "race car");
			m.MarkAsNoLongerNeeded();
		}
		if (car == null || !car.Exists()) return null;
		car.IsPersistent = true;
		try { Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, car.Handle, 5f); } catch { }
		car.Heading = heading;
		Ped ped = null;
		for (int t = 0; t < 4 && ped == null; t++)
		{
			Model pm = new Model(PedModels[rnd.Next(PedModels.Length)]);
			if (!Spawn.Known(pm)) continue;
			ped = Spawn.PedOnSeat(car, VehicleSeat.Driver, pm, "race driver");
			pm.MarkAsNoLongerNeeded();
		}
		if (ped == null || !ped.Exists())
		{
			try { car.IsPersistent = false; car.Delete(); } catch { }
			return null;
		}
		ped.IsPersistent = true;
		ped.BlockPermanentEvents = true;
		Function.Call(Hash.SET_PED_KEEP_TASK, ped.Handle, true);
		Function.Call(Hash.SET_DRIVER_ABILITY, ped.Handle, 1f);
		Function.Call(Hash.SET_DRIVER_AGGRESSIVENESS, ped.Handle, 0.9f);
		return new Opp { Ped = ped, Car = car, Speed = 42f + (float)rnd.NextDouble() * 12f };
	}

	private void Drive(Opp o)
	{
		if (o.Prog >= total || o.Car == null || !o.Car.Exists() || o.Ped == null || !o.Ped.Exists()) return;
		Vector3 c = cps[Math.Min(o.Prog, cps.Count - 1)];
		Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD, o.Ped.Handle, o.Car.Handle, c.X, c.Y, c.Z, o.Speed, 0, o.Car.Model.Hash, 1074528293, 6f, 1f);
	}

	private void DeleteOpps()
	{
		foreach (Opp o in opps)
		{
			try { if (o.Ped != null && o.Ped.Exists()) { o.Ped.IsPersistent = false; o.Ped.Delete(); } } catch { }
			try { if (o.Car != null && o.Car.Exists()) { o.Car.IsPersistent = false; o.Car.IsPositionFrozen = false; o.Car.Delete(); } } catch { }
		}
		opps.Clear();
	}

	private void Cleanup(string why)
	{
		bool was = phase != Phase.Idle && phase != Phase.Menu;
		DeleteOpps();
		try { if (cpBlip != null && cpBlip.Exists()) cpBlip.Delete(); } catch { }
		cpBlip = null;
		try { if (playerCar != null && playerCar.Exists()) playerCar.IsPositionFrozen = false; } catch { }
		playerCar = null;
		cps.Clear(); cpDir.Clear();
		StreetRaces.Active = false;
		phase = Phase.Idle;
		if (was) GssiLog.Write("race: конец — " + why + ", соперники и машины удалены");
	}

	private void Abort(string why)
	{
		GTA.UI.Notification.PostTicker("~r~Гонка сорвана:~s~ " + why + ". Ставка пропала.", false);
		Cleanup(why);
		cleanAt = Game.GameTime + 3000;
	}

	private static void Big(string t, float scale)
	{
		Function.Call(Hash.SET_TEXT_FONT, 7);
		Function.Call(Hash.SET_TEXT_SCALE, 0f, scale);
		Function.Call(Hash.SET_TEXT_COLOUR, 255, 255, 255, 240);
		Function.Call(Hash.SET_TEXT_OUTLINE);
		Function.Call(Hash.SET_TEXT_CENTRE, true);
		Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, "STRING");
		Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, t);
		Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT, 0.5f, 0.28f, 0);
	}

	private void Markers()
	{
		if (playerProg < total && playerProg < cps.Count)
		{
			Vector3 c = cps[playerProg];
			Function.Call(Hash.DRAW_MARKER, 1, c.X, c.Y, c.Z - 1.2f, 0f, 0f, 0f, 0f, 0f, 0f, 14f, 14f, 6f, 242, 197, 17, 110, false, false, 2, false, null, null, false);
		}
		if (playerProg + 1 < total && playerProg + 1 < cps.Count)
		{
			Vector3 c = cps[playerProg + 1];
			Function.Call(Hash.DRAW_MARKER, 1, c.X, c.Y, c.Z - 1.2f, 0f, 0f, 0f, 0f, 0f, 0f, 9f, 9f, 5f, 255, 255, 255, 70, false, false, 2, false, null, null, false);
		}
	}

	private void OnTick(object sender, EventArgs e)
	{
		int now = Game.GameTime;
		try
		{
			if (now >= offAt)
			{
				offAt = now + 5000;
				off = Dir != null && File.Exists(Path.Combine(Dir, "streetraces-off.txt"));
				if (off != wasOff) { wasOff = off; GssiLog.Write("race: " + (off ? "выключено файлом streetraces-off.txt" : "включено")); }
			}
			if (off)
			{
				if (phase != Phase.Idle) Cleanup("выключено файлом");
				Blips(false);
				return;
			}
			if (Game.IsLoading) return;
			if (now >= spotAt) { spotAt = now + 4000; Blips(Night()); }

			Ped me = Game.Player.Character;
			if (me == null || !me.Exists()) return;
			if (phase == Phase.Idle || phase == Phase.Menu) { Idle(me, now); return; }

			if (me.IsDead || Game.Player.IsDead) { Abort("вы погибли"); return; }
			Vehicle v = me.IsInVehicle() ? me.CurrentVehicle : null;
			if (phase != Phase.End)
			{
				if (v == null || !v.Exists())
				{
					if (outCarSince == 0) outCarSince = now;
					if (now - outCarSince > 10000) { Abort("вы вышли из машины"); return; }
				}
				else outCarSince = 0;
				if (now - countAt > 600000) { Abort("слишком долго"); return; }
			}

			if (phase == Phase.Count)
			{
				int el = now - countAt;
				int n = 3 - el / 1000;
				if (el < 3000)
				{
					Big(n.ToString(), 2.0f);
					if (el % 1000 < 40) { try { GTA.Audio.PlaySoundFrontend("3_2_1", "HUD_MINI_GAME_SOUNDSET"); } catch { } }
				}
				else if (el < 3900)
				{
					Big("ПОЕХАЛИ!", 1.6f);
					if (!countWent)
					{
						countWent = true;
						try { GTA.Audio.PlaySoundFrontend("GO", "HUD_MINI_GAME_SOUNDSET"); } catch { }
						try { if (playerCar != null && playerCar.Exists()) playerCar.IsPositionFrozen = false; } catch { }
						foreach (Opp o in opps) { try { o.Car.IsPositionFrozen = false; Function.Call(Hash.SET_VEHICLE_ENGINE_ON, o.Car.Handle, true, true, false); } catch { } Drive(o); }
						runStart = now;
						phase = Phase.Run;
					}
				}
				Markers();
				return;
			}
			if (countWent && phase == Phase.Count) phase = Phase.Run;
			if (phase == Phase.Count) return;

			if (phase == Phase.Run)
			{
				if (now - runStart < 900) Big("ПОЕХАЛИ!", 1.6f);
				if (noticeAt != 0 && !noticed && now >= noticeAt)
				{
					noticed = true;
					Function.Call(Hash.SET_PLAYER_WANTED_LEVEL, Game.Player, 2, false);
					Function.Call(Hash.SET_PLAYER_WANTED_LEVEL_NOW, Game.Player, false);
					GTA.UI.Notification.PostTicker("~r~Копы заметили гонку!~s~ Розыск 2.", false);
					GssiLog.Write("race: копы заметили, розыск 2");
				}
				EnsureAhead();
				Markers();

				if (v != null && playerProg < total && playerProg < cps.Count)
				{
					Vector3 c = cps[playerProg];
					Vector3 p = me.Position;
					float dx = p.X - c.X, dy = p.Y - c.Y;
					if (dx * dx + dy * dy < 20f * 20f && Math.Abs(p.Z - c.Z) < 14f)
					{
						playerProg++;
						try { GTA.Audio.PlaySoundFrontend("CHECKPOINT_NORMAL", "HUD_MINI_GAME_SOUNDSET"); } catch { }
						if (playerProg >= total) { Finish(me); return; }
						EnsureAhead();
						if (cpBlip != null && cpBlip.Exists() && playerProg < cps.Count) Function.Call(Hash.SET_BLIP_COORDS, cpBlip.Handle, cps[playerProg].X, cps[playerProg].Y, cps[playerProg].Z);
					}
				}

				int ahead = 0;
				foreach (Opp o in opps)
				{
					if (o.FinishedAt != 0) { ahead++; continue; }
					if (o.Car == null || !o.Car.Exists() || o.Ped == null || !o.Ped.Exists() || o.Car.IsDead || o.Ped.IsDead) { o.FinishedAt = -1; continue; }
					if (o.Prog < total && o.Prog < cps.Count)
					{
						Vector3 c = cps[o.Prog];
						Vector3 p = o.Car.Position;
						float dx = p.X - c.X, dy = p.Y - c.Y;
						if (dx * dx + dy * dy < 26f * 26f)
						{
							o.Prog++;
							if (o.Prog >= total) { o.FinishedAt = now; ahead++; GssiLog.Write("race: соперник финишировал, игрок на чекпоинте " + playerProg); try { Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, o.Ped.Handle, o.Car.Handle, 20f, 786603); } catch { } continue; }
							EnsureAhead();
							Drive(o);
						}
					}

					if (o.Car.Speed < 1.2f)
					{
						if (o.StuckSince == 0) o.StuckSince = now;
						else if (now - o.StuckSince > 5000) { o.StuckSince = now; Drive(o); }
					}
					else o.StuckSince = 0;
				}
				place = ahead + 1;
				GssiHint.Menu("Уличная гонка~n~Чекпоинт " + (playerProg + 1) + " из " + total + "~n~Место: " + place + " из " + (opps.Count + 1));
				return;
			}

			if (phase == Phase.End)
			{
				bool far = true;
				foreach (Opp o in opps) { try { if (o.Car != null && o.Car.Exists() && o.Car.Position.DistanceTo(me.Position) < 160f) far = false; } catch { } }
				if (now >= endAt || far) Cleanup("гонка завершена");
			}
		}
		catch (Exception ex)
		{
			if (now >= errAt) { errAt = now + 30000; GssiLog.Write("race: ошибка " + ex.Message); }
			if (phase != Phase.Idle && phase != Phase.Menu) { try { Cleanup("ошибка"); } catch { } }
		}
	}

	private void Finish(Ped me)
	{
		int ahead = 0;
		foreach (Opp o in opps) if (o.FinishedAt > 0) ahead++;
		int pl = ahead + 1;
		if (pl == 1)
		{
			long prize = (long)stake * opps.Count;
			GssiEconomy.Money += prize;
			GTA.UI.Notification.PostTicker("~g~Гонка:~s~ 1-е место! Приз $" + prize.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ") + ".", false);
			try { GTA.Audio.PlaySoundFrontend("Mission_Pass_Notify", "DLC_HEISTS_GENERAL_FRONTEND_SOUNDSET"); } catch { }
		}
		else GTA.UI.Notification.PostTicker("~r~Гонка:~s~ вы приехали " + pl + "-м. Ставка пропала.", false);
		GssiLog.Write("race: финиш, место " + pl + " из " + (opps.Count + 1) + ", ставка $" + stake);
		try { if (cpBlip != null && cpBlip.Exists()) cpBlip.Delete(); } catch { }
		cpBlip = null;
		foreach (Opp o in opps)
		{
			if (o.FinishedAt != 0 || o.Car == null || !o.Car.Exists() || o.Ped == null || !o.Ped.Exists()) continue;
			try { Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, o.Ped.Handle, o.Car.Handle, 20f, 786603); } catch { }
		}
		phase = Phase.End;
		endAt = Game.GameTime + 20000;
	}

	private void Idle(Ped me, int now)
	{
		if (now < cleanAt) return;
		Vehicle v = me.IsInVehicle() ? me.CurrentVehicle : null;
		bool ok = v != null && v.Exists() && v.Driver == me && Night() && blipsOn && !GssiHint.ModWindowOpen;
		if (ok)
		{
			VehicleClass c = v.ClassType;
			ok = c != VehicleClass.Boats && c != VehicleClass.Planes && c != VehicleClass.Helicopters && c != VehicleClass.Trains && c != VehicleClass.Cycles
				&& c != VehicleClass.Motorcycles && c != VehicleClass.Emergency;
		}
		Spot near = null;
		if (ok)
		{
			foreach (Spot s in spots)
				if (s.Anchor.DistanceToSquared(me.Position) < 20f * 20f) { near = s; break; }
		}
		if (near == null || v.Speed > 4f || FuelSystem.Busy)
		{
			if (phase == Phase.Menu) phase = Phase.Idle;
			eDown = Game.IsKeyPressed(System.Windows.Forms.Keys.E);
			return;
		}
		bool eKey = Game.IsKeyPressed(System.Windows.Forms.Keys.E);
		bool press = eKey && !eDown;
		eDown = eKey;
		if (phase == Phase.Idle)
		{
			if (Game.Player.WantedLevel > 0) return;
			GssiHint.Frame("E — уличная гонка", false);
			if (press) { cur = near; phase = Phase.Menu; menuAt = now; GssiLog.Write("race: меню ставок, точка " + near.Name); }
			return;
		}

		GssiHint.Menu("Уличная гонка · ставка~n~1 — $1 000~n~2 — $5 000~n~3 — $20 000~n~Приз за 1-е место: ставка × число соперников~n~ПКМ / Backspace — отмена");
		bool b1 = Game.IsKeyPressed(System.Windows.Forms.Keys.D1) || Game.IsKeyPressed(System.Windows.Forms.Keys.NumPad1);
		bool b2 = Game.IsKeyPressed(System.Windows.Forms.Keys.D2) || Game.IsKeyPressed(System.Windows.Forms.Keys.NumPad2);
		bool b3 = Game.IsKeyPressed(System.Windows.Forms.Keys.D3) || Game.IsKeyPressed(System.Windows.Forms.Keys.NumPad3);
		bool bk = Game.IsKeyPressed(System.Windows.Forms.Keys.Back) || Game.IsKeyPressed(System.Windows.Forms.Keys.RButton);
		bool p1 = b1 && !k1, p2 = b2 && !k2, p3 = b3 && !k3, pb = bk && !backDown;
		k1 = b1; k2 = b2; k3 = b3; backDown = bk;
		if (now - menuAt < 300) return;
		Game.DisableControlThisFrame(Control.VehicleAim);
		if (pb) { phase = Phase.Idle; return; }
		int pick = p1 ? 0 : p2 ? 1 : p3 ? 2 : -1;
		if (pick < 0) return;
		phase = Phase.Idle;
		if (!Begin(me, v, pick)) cleanAt = now + 1500;
	}
}
