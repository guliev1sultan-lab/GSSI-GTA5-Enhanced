using System;
using System.Collections.Generic;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;

namespace GssiLife;

public sealed class CityJobsScript : Script
{
	private enum Kind { None, Trash, Bus, Mail }

	private sealed class Depot
	{
		public Kind Kind;
		public string Name, Verb;
		public Vector3 Marker, Spawn;
		public float Heading;
		public string[] Models;
		public int Sprite, Color;
		public Blip Blip;
		public float GroundZ;
		public int GroundAt;
	}

	private static readonly Depot[] Depots =
	{

		new Depot { Kind = Kind.Trash, Name = "мусорщик", Verb = "Смена мусорщика", Marker = new Vector3(-313.84f, -1522.82f, 27.56f), Spawn = new Vector3(-333.84f, -1527.28f, 27.28f), Heading = 2f, Models = new[] { "trash", "trash2" }, Sprite = 318, Color = 25 },

		new Depot { Kind = Kind.Bus, Name = "водитель автобуса", Verb = "Смена водителя автобуса", Marker = new Vector3(462.22f, -641.15f, 28.45f), Spawn = new Vector3(460.79f, -655.44f, 27.75f), Heading = 175f, Models = new[] { "bus" }, Sprite = 513, Color = 3 },

		new Depot { Kind = Kind.Mail, Name = "почтальон", Verb = "Смена почтальона", Marker = new Vector3(132.96f, 96.13f, 82.51f), Spawn = new Vector3(130.50f, 88.77f, 82.12f), Heading = 248.5f, Models = new[] { "boxville4", "boxville2", "boxville" }, Sprite = 478, Color = 5 },
	};

	private static readonly float[][] TrashSpots =
	{
		new[] { -168.07f, -1662.80f }, new[] { 118.06f, -1943.96f }, new[] { 297.94f, -2018.26f }, new[] { 424.98f, -1523.57f },
		new[] { 488.49f, -1284.10f }, new[] { 307.47f, -1033.60f }, new[] { 239.19f, -681.50f }, new[] { 543.51f, -204.41f },
		new[] { 268.72f, -25.92f }, new[] { 267.03f, 276.01f }, new[] { 21.65f, 375.44f }, new[] { -546.90f, 286.57f },
		new[] { -683.23f, -169.62f }, new[] { -771.02f, -218.06f }, new[] { -1057.06f, -515.45f }, new[] { -1558.64f, -478.22f },
		new[] { -1350.00f, -895.64f }, new[] { -1243.73f, -1359.72f }, new[] { -845.87f, -1113.07f }, new[] { -635.21f, -1226.45f },
		new[] { -587.74f, -1739.13f },
	};

	private static readonly float[][] BusStops =
	{
		new[] { 293.48f, -590.16f, 42.74f }, new[] { 304.36f, -764.56f, 29.31f }, new[] { -110.31f, -1686.29f, 29.31f },
		new[] { -250.14f, -886.78f, 30.63f }, new[] { -576.45f, -998.99f, 21.79f }, new[] { -712.83f, -824.56f, 23.54f },
		new[] { -692.63f, -670.44f, 30.86f },
	};

	private static readonly float[][] MailSpots =
	{
		new[] { 426.05f, 100.21f, 99.24f }, new[] { 326.33f, 167.19f, 102.62f }, new[] { 307.59f, 170.77f, 102.99f },
		new[] { 153.43f, 227.44f, 105.78f }, new[] { 296.95f, -230.19f, 52.97f }, new[] { 117.80f, -164.12f, 53.73f },
		new[] { -18.83f, -113.39f, 55.93f }, new[] { -53.84f, -98.68f, 56.83f }, new[] { -283.30f, -53.00f, 48.40f },
		new[] { -428.83f, 15.49f, 45.23f },
	};

	private static readonly string[] RiderModels =
	{
		"a_m_y_business_01", "a_f_y_business_01", "a_f_y_tourist_01", "a_m_y_skater_01", "a_f_y_hipster_01",
		"a_m_m_soucent_01", "a_f_m_soucent_01", "a_m_y_hipster_01", "a_f_y_beach_01", "a_m_y_beach_01"
	};

	private readonly Random rnd = new Random();
	private bool off, errorLogged, blipsDone;
	private int nextFile, nextBlips;

	private Depot dep;
	private List<Vector3> stops = new List<Vector3>();
	private int idx;
	private Vehicle veh;
	private Blip blip;
	private int shiftAt, farSince, subAt;
	private long earned;
	private int done;
	private bool returning;

	private Prop spot;
	private Prop carry;
	private bool carrying;
	private readonly List<Prop> leftProps = new List<Prop>();

	private sealed class Rider { public Ped P; public int LeftAt; }
	private readonly List<Rider> riders = new List<Rider>();
	private bool busStopped;
	private int busStopAt;
	private readonly List<Ped> boarding = new List<Ped>();

	public CityJobsScript()
	{
		Interval = 0;
		Tick += OnTick;
		Aborted += (s, e) => { try { EndShift(false, "выгрузка мода", true); KillDepotBlips(); } catch { } };
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			int now = Game.GameTime;
			if (now >= nextFile)
			{
				nextFile = now + 3000;
				string dir = GssiLog.Dir;
				bool o = dir != null && File.Exists(Path.Combine(dir, "cityjobs-off.txt"));
				if (o != off) { off = o; GssiLog.Write("city job: " + (o ? "выключено файлом cityjobs-off.txt" : "включено")); }
			}
			if (off) { if (dep != null) EndShift(false, "выключено", true); KillDepotBlips(); return; }
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || Game.IsLoading) return;
			if (now >= nextBlips) { nextBlips = now + 4000; EnsureDepotBlips(); }
			if (me.IsDead) { if (dep != null) EndShift(false, "вы погибли", true); return; }
			if (Game.IsPaused || Game.IsCutsceneActive) return;

			if (dep == null) { DepotTick(me, now); return; }
			ShiftTick(me, now);
		}
		catch (Exception ex)
		{
			if (!errorLogged) { errorLogged = true; GssiLog.Write("city job: ошибка " + ex); }
			try { EndShift(false, "ошибка", true); } catch { }
		}
	}

	private void EnsureDepotBlips()
	{
		foreach (Depot d in Depots)
		{
			if (d.Blip != null && d.Blip.Exists()) continue;
			d.Blip = BlipReg.Make(d.Marker);
			if (d.Blip == null) continue;
			d.Blip.Sprite = (BlipSprite)d.Sprite;
			d.Blip.Color = (BlipColor)d.Color;
			d.Blip.Scale = 0.8f;
			d.Blip.IsShortRange = true;
			d.Blip.Name = "Работа: " + d.Name;
		}
		if (!blipsDone) { blipsDone = true; GssiLog.Write("city job: значки депо поставлены (мусорщик, автобус, почта)"); }
	}

	private void KillDepotBlips()
	{
		foreach (Depot d in Depots)
		{
			try { if (d.Blip != null && d.Blip.Exists()) d.Blip.Delete(); } catch { }
			d.Blip = null;
		}
	}

	private static float GroundZ(Depot d, Ped me, int now)
	{
		if (now - d.GroundAt > 2500)
		{
			d.GroundAt = now;
			OutputArgument o = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, d.Marker.X, d.Marker.Y, me.Position.Z + 1.5f, o, false, false))
				d.GroundZ = o.GetResult<float>();
			else d.GroundZ = d.Marker.Z;
		}
		return d.GroundZ;
	}

	private static void DrawCircle(Vector3 p, float z, int r, int g, int b)
	{
		Function.Call(Hash.DRAW_MARKER, 1, p.X, p.Y, z - 0.9f, 0f, 0f, 0f, 0f, 0f, 0f, 2.6f, 2.6f, 1.1f, r, g, b, 120, false, false, 2, false, 0, 0, false);
	}

	private void DepotTick(Ped me, int now)
	{
		if (me.IsInVehicle()) return;
		foreach (Depot d in Depots)
		{
			float dxy = new Vector2(me.Position.X - d.Marker.X, me.Position.Y - d.Marker.Y).Length();
			if (dxy > 40f) continue;
			float gz = GroundZ(d, me, now);
			DrawCircle(d.Marker, gz, 242, 179, 76);
			if (dxy > 2.4f || Math.Abs(me.Position.Z - gz) > 3f) continue;
			if (GssiHint.ModWindowOpen || Assistants.AskOpen || JailScript.Active || HostageScript.Holding) return;
			if (Game.Player.WantedLevel > 0) { GssiHint.Frame(d.Verb + ": сначала оторвитесь от полиции."); return; }
			GssiHint.Frame("~INPUT_CONTEXT~ " + d.Verb + " ($60–120 за точку + премия)");
			if (Game.IsControlJustPressed(Control.Context)) StartShift(me, d);
			return;
		}
	}

	private void StartShift(Ped me, Depot d)
	{
		Vehicle v = null;
		foreach (string name in d.Models)
		{
			Model m = new Model(name);
			if (!Spawn.Known(m)) continue;
			v = Spawn.Vehicle(m, d.Spawn, d.Heading, "city job vehicle");
			m.MarkAsNoLongerNeeded();
			if (v != null && v.Exists()) break;
		}
		if (v == null || !v.Exists())
		{
			GTA.UI.Notification.PostTicker("~r~" + d.Verb + ":~s~ машину сейчас выдать не получилось, попробуйте позже.", false);
			GssiLog.Write("city job: не удалось создать машину для «" + d.Name + "»");
			return;
		}
		v.IsPersistent = true;
		v.PlaceOnGround();
		dep = d;
		veh = v;
		stops = BuildRoute(d);
		idx = 0; done = 0; earned = 0; returning = false; carrying = false; busStopped = false;
		shiftAt = Game.GameTime; farSince = 0; subAt = 0;
		me.SetIntoVehicle(v, VehicleSeat.Driver);
		SetBlip(stops[0], StopName(0));
		GTA.UI.Notification.PostTicker("~y~" + d.Verb + ":~s~ машина выдана, точек: " + stops.Count + ". Первая — на карте. Бросить смену — E у круга депо пешком.", false);
		GssiLog.Write("city job: старт «" + d.Name + "», точек " + stops.Count);
	}

	private List<Vector3> BuildRoute(Depot d)
	{
		List<Vector3> list = new List<Vector3>();
		if (d.Kind == Kind.Bus)
		{
			foreach (float[] s in BusStops)
			{
				Vector3 p = new Vector3(s[0], s[1], s[2]);
				OutputArgument op = new OutputArgument(), oh = new OutputArgument(), ol = new OutputArgument();
				if (Function.Call<bool>(Hash.GET_NTH_CLOSEST_VEHICLE_NODE_WITH_HEADING, p.X, p.Y, p.Z, 1, op, oh, ol, 1, 3f, 0f))
				{
					Vector3 n = op.GetResult<Vector3>();
					if (n.DistanceTo(p) < 40f) p = n;
				}
				list.Add(p);
			}
			return list;
		}

		int total = d.Kind == Kind.Trash ? TrashSpots.Length : MailSpots.Length;
		int want = 6 + rnd.Next(3);
		if (d.Kind == Kind.Mail) want = Math.Min(want, total);
		int seed = rnd.Next(total);
		List<int> order = new List<int>();
		for (int i = 0; i < total; i++) order.Add(i);
		Vector3 sp = SpotPos(d.Kind, seed);
		order.Sort((a, b) => Flat(SpotPos(d.Kind, a), sp).CompareTo(Flat(SpotPos(d.Kind, b), sp)));
		List<Vector3> pick = new List<Vector3>();
		for (int i = 0; i < want && i < order.Count; i++) pick.Add(SpotPos(d.Kind, order[i]));
		Vector3 at = d.Marker;
		while (pick.Count > 0)
		{
			int bi = 0; float bd = float.MaxValue;
			for (int i = 0; i < pick.Count; i++) { float f = Flat(pick[i], at); if (f < bd) { bd = f; bi = i; } }
			at = pick[bi];
			list.Add(at);
			pick.RemoveAt(bi);
		}
		return list;
	}

	private static Vector3 SpotPos(Kind k, int i)
	{
		if (k == Kind.Trash) return new Vector3(TrashSpots[i][0], TrashSpots[i][1], 0f);
		return new Vector3(MailSpots[i][0], MailSpots[i][1], MailSpots[i][2]);
	}

	private static float Flat(Vector3 a, Vector3 b) { return new Vector2(a.X - b.X, a.Y - b.Y).Length(); }

	private string StopName(int i)
	{
		if (dep == null) return "";
		if (dep.Kind == Kind.Trash) return "Мусор " + (i + 1) + "/" + stops.Count;
		if (dep.Kind == Kind.Bus) return "Остановка " + (i + 1) + "/" + stops.Count;
		return "Адрес " + (i + 1) + "/" + stops.Count;
	}

	private void SetBlip(Vector3 p, string name)
	{
		try { if (blip != null && blip.Exists()) blip.Delete(); } catch { }
		blip = BlipReg.Make(p);
		if (blip == null) return;
		blip.Sprite = BlipSprite.Standard;
		blip.Color = BlipColor.Yellow;
		blip.Scale = 0.9f;
		blip.Name = "Смена: " + name;
		blip.ShowRoute = true;
	}

	private void EndShift(bool finished, string why, bool instant)
	{
		if (dep == null) return;
		Depot d = dep;
		dep = null;
		Ped me = Game.Player.Character;
		try { if (blip != null && blip.Exists()) blip.Delete(); } catch { }
		blip = null;
		DropCarry();
		try { if (spot != null && spot.Exists()) spot.Delete(); } catch { }
		spot = null;
		foreach (Prop p in leftProps) { try { if (p != null && p.Exists()) p.Delete(); } catch { } }
		leftProps.Clear();
		foreach (Ped p in boarding) { try { if (p != null && p.Exists()) { p.IsPersistent = false; p.Delete(); } } catch { } }
		boarding.Clear();
		foreach (Rider r in riders) { try { if (r.P != null && r.P.Exists()) { r.P.IsPersistent = false; r.P.Delete(); } } catch { } }
		riders.Clear();
		try
		{
			if (veh != null && veh.Exists())
			{
				if (!instant && me != null && me.Exists() && me.IsInVehicle(veh))
				{
					me.Task.LeaveVehicle(veh, LeaveVehicleFlags.None);
					int t0 = Game.GameTime;
					while (me.IsInVehicle(veh) && Game.GameTime - t0 < 3500) Script.Wait(50);
				}
				veh.IsPersistent = false;
				veh.Delete();
			}
		}
		catch { }
		veh = null;
		busStopped = false;
		GssiLog.Write("city job: конец «" + d.Name + "» — " + why + ", точек сделано " + done + ", заработано $" + earned + (finished ? " (полный маршрут)" : ""));
	}

	private void Pay(int sum, string what)
	{
		GssiEconomy.Money += sum;
		earned += sum;
		done++;
		GTA.UI.Notification.PostTicker("~g~" + dep.Verb + ":~s~ " + what + " +$" + sum + " (всего $" + earned + ")", false);
		GssiLog.Write("city job: " + dep.Name + " — " + what + " +$" + sum);
	}

	private void ShiftTick(Ped me, int now)
	{
		if (veh == null || !veh.Exists() || veh.IsDead || veh.IsOnFire && veh.EngineHealth < 50f)
		{
			EndShift(false, "машина потеряна или разбита", true);
			GTA.UI.Notification.PostTicker("~r~Смена:~s~ рабочая машина разбита — смена закончена.", false);
			return;
		}

		float dDepot = Flat(me.Position, dep.Marker);
		if (!me.IsInVehicle() && dDepot < 4f && Math.Abs(me.Position.Z - dep.Marker.Z) < 6f && !carrying)
		{
			float gz = GroundZ(dep, me, now);
			DrawCircle(dep.Marker, gz, 220, 80, 60);
			GssiHint.Frame("~INPUT_CONTEXT~ Закончить смену (заработано $" + earned + (returning ? "" : ", премии не будет") + ")");
			if (Game.IsControlJustPressed(Control.Context)) { EndShift(false, "смена брошена игроком", false); return; }
		}

		if (!me.IsInVehicle(veh) && me.Position.DistanceTo(veh.Position) > 250f)
		{
			if (farSince == 0) farSince = now;
			else if (now - farSince > 45000) { EndShift(false, "вы бросили машину", true); GTA.UI.Notification.PostTicker("~y~Смена:~s~ вы ушли от машины слишком далеко — смена закончена.", false); return; }
		}
		else farSince = 0;
		if (Game.Player.WantedLevel >= 3) { EndShift(false, "розыск 3+ звезды", false); return; }

		if (me.IsInVehicle() && !me.IsInVehicle(veh))
		{

			if (carrying) DropCarry();
		}

		if (returning) { ReturnTick(me, now); return; }
		if (idx >= stops.Count) { StartReturn(); return; }
		switch (dep.Kind)
		{
			case Kind.Trash: TrashTick(me, now); break;
			case Kind.Bus: BusTick(me, now); break;
			case Kind.Mail: MailTick(me, now); break;
		}
	}

	private void NextStop()
	{
		idx++;
		busStopped = false;
		if (idx >= stops.Count) { StartReturn(); return; }
		SetBlip(stops[idx], StopName(idx));
	}

	private void StartReturn()
	{
		returning = true;
		SetBlip(dep.Marker, "верните машину в депо");
		GTA.UI.Notification.PostTicker("~y~" + dep.Verb + ":~s~ все точки сделаны. Верните машину в депо (значок на карте) — получите премию.", false);
		GssiLog.Write("city job: маршрут пройден, возврат в депо");
	}

	private void ReturnTick(Ped me, int now)
	{
		float gz = GroundZ(dep, me, now);
		if (Flat(me.Position, dep.Marker) < 120f) DrawCircle(dep.Marker, gz, 90, 200, 90);
		float dv = Flat(veh.Position, dep.Marker);
		if (dv < 14f && veh.Speed < 3f)
		{
			int bonus = 150 + rnd.Next(150) + 15 * stops.Count;
			GssiEconomy.Money += bonus;
			earned += bonus;
			GTA.UI.Notification.PostTicker("~g~" + dep.Verb + ":~s~ маршрут закончен! Премия +$" + bonus + ", за смену $" + earned + ".", false);
			GssiLog.Write("city job: " + dep.Name + " — премия +$" + bonus);
			EndShift(true, "маршрут пройден", false);
		}
	}

	private static bool LoadAnim(string dict, int ms = 900)
	{
		Function.Call(Hash.REQUEST_ANIM_DICT, dict);
		int t0 = Game.GameTime;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict) && Game.GameTime - t0 < ms) Script.Wait(0);
		return Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict);
	}

	private static Prop MakeProp(string[] names, Vector3 pos, bool ground)
	{
		foreach (string n in names)
		{
			Model m = new Model(n);
			if (!Spawn.Known(m)) continue;
			Prop p = Spawn.Prop(m, pos, false, ground, "city job prop");
			m.MarkAsNoLongerNeeded();
			if (p != null && p.Exists()) return p;
		}
		return null;
	}

	private float GroundAround(Ped me, Vector3 p)
	{
		OutputArgument o = new OutputArgument();
		float start = me.Position.Z + 3f;
		if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, p.X, p.Y, start, o, false, false)) return o.GetResult<float>();
		return me.Position.Z;
	}

	private Vector3 RearOf(Vehicle v)
	{
		v.Model.GetDimensions(out Vector3 mn, out Vector3 mx);
		return v.GetOffsetPosition(new Vector3(0f, mn.Y - 0.3f, 0f));
	}

	private void TakeCarry(Ped me, string[] props, string dict, string anim, int bone, Vector3 off, Vector3 rot)
	{
		DropCarry();
		carry = MakeProp(props, me.Position + new Vector3(0f, 0f, 0.5f), false);
		if (carry != null)
			Function.Call(Hash.ATTACH_ENTITY_TO_ENTITY, carry.Handle, me.Handle, Function.Call<int>(Hash.GET_PED_BONE_INDEX, me.Handle, bone), off.X, off.Y, off.Z, rot.X, rot.Y, rot.Z, true, true, false, true, 1, true);
		carrying = true;
		if (LoadAnim(dict)) Function.Call(Hash.TASK_PLAY_ANIM, me.Handle, dict, anim, 8f, -8f, -1, 49, 0f, false, false, false);
	}

	private void DropCarry()
	{
		carrying = false;
		try { if (carry != null && carry.Exists()) carry.Delete(); } catch { }
		carry = null;
		try
		{
			Ped me = Game.Player.Character;
			if (me != null && me.Exists()) me.Task.ClearAnimation("anim@heists@box_carry@", "idle");
			if (me != null && me.Exists()) me.Task.ClearAnimation("anim@heists@narcotics@trash", "walk");
		}
		catch { }
	}

	private void Say(string text)
	{
		int now = Game.GameTime;
		if (now < subAt) return;
		subAt = now + 3500;
		GTA.UI.Screen.ShowSubtitle(text, 3600);
	}

	private void TrashTick(Ped me, int now)
	{
		Vector3 s = stops[idx];
		float d = Flat(me.Position, s);

		if ((spot == null || !spot.Exists()) && !carrying && d < 130f)
		{
			float gz = GroundAround(me, s);
			spot = MakeProp(new[] { "prop_cs_rub_binbag_01", "prop_rub_binbag_03", "prop_ld_rub_binbag_01" }, new Vector3(s.X, s.Y, gz + 0.4f), true);
			if (spot != null) spot.IsPositionFrozen = true;
			if (spot == null) GssiLog.Write("city job: мешок не создался у " + s);
		}
		if (!carrying)
		{
			if (spot != null && spot.Exists())
			{
				if (d < 40f) Function.Call(Hash.DRAW_MARKER, 0, spot.Position.X, spot.Position.Y, spot.Position.Z + 1.1f, 0f, 0f, 0f, 0f, 0f, 0f, 0.4f, 0.4f, 0.4f, 242, 179, 76, 200, true, false, 2, false, 0, 0, false);
				if (!me.IsInVehicle() && me.Position.DistanceTo(spot.Position) < 1.9f)
				{
					GssiHint.Frame("~INPUT_CONTEXT~ Взять мешок");
					if (Game.IsControlJustPressed(Control.Context))
					{
						try { spot.Delete(); } catch { }
						spot = null;
						TakeCarry(me, new[] { "prop_cs_rub_binbag_01", "prop_rub_binbag_03", "prop_ld_rub_binbag_01" }, "anim@heists@narcotics@trash", "walk", 57005, new Vector3(0.12f, 0f, -0.05f), new Vector3(220f, 120f, 0f));
					}
				}
				else if (me.IsInVehicle() && d < 30f) Say("Выйдите из машины и возьмите мешок (E)");
			}
			return;
		}

		Vector3 rear = RearOf(veh);
		float dr = me.Position.DistanceTo(rear);
		if (me.IsInVehicle()) { DropCarry(); return; }
		Function.Call(Hash.DRAW_MARKER, 0, rear.X, rear.Y, rear.Z + 1.0f, 0f, 0f, 0f, 0f, 0f, 0f, 0.4f, 0.4f, 0.4f, 90, 200, 90, 200, true, false, 2, false, 0, 0, false);
		Game.DisableControlThisFrame(Control.Sprint);
		if (dr < 2.9f)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ Закинуть мешок в кузов");
			if (Game.IsControlJustPressed(Control.Context))
			{
				if (LoadAnim("missfbi4prepp1")) Function.Call(Hash.TASK_PLAY_ANIM, me.Handle, "missfbi4prepp1", "_bag_throw_garbage_man", 8f, -8f, 1100, 48, 0f, false, false, false);
				Script.Wait(900);
				DropCarry();
				Pay(60 + rnd.Next(61), "мусор вывезен (" + (idx + 1) + "/" + stops.Count + ")");
				NextStop();
			}
		}
		else Say("Отнесите мешок к задней части мусоровоза");
	}

	private void BusTick(Ped me, int now)
	{
		Vector3 s = stops[idx];
		float d = Flat(veh.Position, s);
		if (d < 140f) DrawCircle(s, GroundAround(me, s), 242, 179, 76);
		if (!me.IsInVehicle(veh)) { if (d < 60f) Say("Садитесь за руль автобуса"); return; }
		if (!busStopped)
		{
			if (d < 10f && veh.Speed < 1.6f) BeginBusStop(me, s, now);
			else if (d < 25f && veh.Speed >= 1.6f) Say("Остановитесь у остановки");
			return;
		}

		bool seated = true;
		foreach (Ped p in boarding)
		{
			if (p == null || !p.Exists() || p.IsDead) continue;
			if (!p.IsInVehicle(veh)) { seated = false; }
		}
		bool waited = now - busStopAt > 3500;
		bool timeout = now - busStopAt > 14000;
		if ((seated && waited) || timeout)
		{
			foreach (Ped p in boarding)
			{
				if (p == null || !p.Exists()) continue;
				if (p.IsInVehicle(veh)) riders.Add(new Rider { P = p, LeftAt = 0 });
				else { p.IsPersistent = false; p.Delete(); }
			}
			boarding.Clear();
			Function.Call(Hash.SET_VEHICLE_DOORS_SHUT, veh.Handle, false);
			int onboard = 0;
			foreach (Rider r in riders) if (r.LeftAt == 0) onboard++;
			Pay(60 + rnd.Next(61) + 8 * onboard, "остановка " + (idx + 1) + "/" + stops.Count + ", пассажиров " + onboard);
			NextStop();
		}
		else Say("Посадка пассажиров…");
		CleanRiders(now);
	}

	private void BeginBusStop(Ped me, Vector3 s, int now)
	{
		busStopped = true;
		busStopAt = now;
		Function.Call(Hash.SET_VEHICLE_DOOR_OPEN, veh.Handle, 0, false, false);
		Function.Call(Hash.SET_VEHICLE_DOOR_OPEN, veh.Handle, 1, false, false);
		bool last = idx == stops.Count - 1;

		int out_ = 0;
		foreach (Rider r in riders)
		{
			if (r.LeftAt != 0 || r.P == null || !r.P.Exists()) continue;
			if (last || rnd.Next(100) < 55)
			{
				r.LeftAt = now;
				Function.Call(Hash.TASK_LEAVE_VEHICLE, r.P.Handle, veh.Handle, 0);
				out_++;
			}
		}

		int inside = 0;
		foreach (Rider r in riders) if (r.LeftAt == 0) inside++;
		int add = last ? 0 : Math.Min(1 + rnd.Next(3), 8 - inside);
		for (int i = 0; i < add; i++)
		{
			Vector3 side = veh.RightVector * (5f + i * 1.2f);
			Vector3 guess = s + side - veh.ForwardVector * (i * 1.5f);
			Vector3 pos = World.GetNextPositionOnSidewalk(guess);
			if (pos == Vector3.Zero) pos = guess;
			Ped p = null;
			foreach (int tryn in new[] { rnd.Next(RiderModels.Length), rnd.Next(RiderModels.Length) })
			{
				Model m = new Model(RiderModels[tryn]);
				if (!Spawn.Known(m)) continue;
				p = Spawn.Ped(m, pos, veh.Heading + 90f, "city job rider");
				m.MarkAsNoLongerNeeded();
				if (p != null && p.Exists()) break;
			}
			if (p == null || !p.Exists()) continue;
			p.IsPersistent = true;
			p.BlockPermanentEvents = true;
			Function.Call(Hash.SET_PED_KEEP_TASK, p.Handle, true);
			Function.Call(Hash.TASK_ENTER_VEHICLE, p.Handle, veh.Handle, 14000, -2, 1.0f, 1, 0);
			boarding.Add(p);
		}
		GssiLog.Write("city job: автобус — остановка " + (idx + 1) + ", вышло " + out_ + ", садятся " + boarding.Count);
	}

	private void CleanRiders(int now)
	{
		for (int i = riders.Count - 1; i >= 0; i--)
		{
			Rider r = riders[i];
			if (r.P == null || !r.P.Exists()) { riders.RemoveAt(i); continue; }
			if (r.LeftAt != 0 && now - r.LeftAt > 5000 && r.P.IsInVehicle(veh) == false)
			{
				if (now - r.LeftAt > 5500 && now - r.LeftAt < 5800) Function.Call(Hash.TASK_WANDER_STANDARD, r.P.Handle, 10f, 10);
				if (now - r.LeftAt > 20000) { r.P.IsPersistent = false; r.P.Delete(); riders.RemoveAt(i); }
			}
		}
	}

	private void MailTick(Ped me, int now)
	{
		Vector3 s = stops[idx];
		float d = Flat(me.Position, s);
		float gz = d < 120f ? GroundAround(me, s) : s.Z;
		if (d < 140f) DrawCircle(s, gz, 242, 179, 76);
		if (!carrying)
		{
			if (me.IsInVehicle()) return;
			Vector3 rear = RearOf(veh);
			if (me.Position.DistanceTo(rear) < 2.8f)
			{
				if (Flat(veh.Position, s) > 80f) { GssiHint.Frame("Подъедите ближе к адресу (метка на карте)"); return; }
				GssiHint.Frame("~INPUT_CONTEXT~ Взять посылку (адрес " + (idx + 1) + "/" + stops.Count + ")");
				if (Game.IsControlJustPressed(Control.Context))
					TakeCarry(me, new[] { "hei_prop_heist_box", "prop_cs_cardbox_01", "prop_cs_package_01" }, "anim@heists@box_carry@", "idle", 28422, new Vector3(0.025f, 0.08f, 0.255f), new Vector3(-145f, 290f, 0f));
			}
			else if (d < 90f) Say("Возьмите посылку в задней части фургона (E)");
			return;
		}
		if (me.IsInVehicle()) { DropCarry(); return; }
		Game.DisableControlThisFrame(Control.Sprint);
		if (d < 1.9f)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ Оставить посылку у двери");
			if (Game.IsControlJustPressed(Control.Context))
			{
				DropCarry();
				if (LoadAnim("pickup_object")) Function.Call(Hash.TASK_PLAY_ANIM, me.Handle, "pickup_object", "pickup_low", 8f, -8f, 900, 48, 0f, false, false, false);
				Script.Wait(700);
				Prop pk = MakeProp(new[] { "prop_cs_package_01", "prop_cs_cardbox_01" }, new Vector3(s.X, s.Y, gz + 0.3f), true);
				if (pk != null) { pk.IsPositionFrozen = true; leftProps.Add(pk); }
				Pay(60 + rnd.Next(61), "посылка доставлена (" + (idx + 1) + "/" + stops.Count + ")");
				NextStop();
			}
		}
		else Say("Отнесите посылку к двери (круг на земле)");
	}
}
