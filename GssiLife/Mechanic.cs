using System;
using System.Collections.Generic;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GssiMenus;
using GssiMenus.Menus;
using GssiPhone;

namespace GssiLife;

public sealed class MechanicScript : Script
{
	private const int Cooldown = 60000, DriveLimit = 90000, MoveCost = 500, ReturnCost = 300, ImpoundExtra = 500;
	private const string OutKey = "mechanic.out";
	private static readonly string[] MechModels = { "s_m_y_xmech_01", "s_m_y_xmech_02", "s_m_m_autoshop_01", "s_m_m_autoshop_02" };

	private sealed class Run
	{
		public Vehicle Car;
		public Ped Mech;
		public string Label;
		public int StartAt, PhaseAt, NextTask, Phase;
		public Vector3 LastDest;
	}

	private readonly ObjectPool pool = new ObjectPool();
	private NativeMenu menu;
	private bool menuBuilt, phoneAdded;
	private int nextPhone, lastVisible = -10000, openedAt, nextOffCheck, nextBlip, nextThink, cooldownUntil;
	private bool phoneOff, off;
	private Action pending;
	private Run run;
	private readonly Random rnd = new Random();
	private readonly Dictionary<int, int> ourBlips = new Dictionary<int, int>();

	private static PlayerState St => GssiLifeScript.Instance?.StateForMenu;

	public MechanicScript()
	{
		Tick += (s, e) => { try { Step(); } catch (Exception ex) { GssiLog.Write("mechanic: ошибка " + ex.GetType().Name + ": " + ex.Message); } };
		Aborted += (s, e) => { try { Cleanup(); } catch { } };
		Interval = 0;
	}

	private static void Msg(string text) => GTA.UI.Notification.PostTicker("~y~Механик:~s~ " + text, false);
	private static void Fail(string text) => GTA.UI.Notification.PostTicker("~r~Механик:~s~ " + text, false);
	private static string Money(long v) => "$" + v.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

	private void AddPhoneContact()
	{
		if (CustomGssiPhone.Instance == null) return;
		phoneAdded = true;
		var c = new GssiPhoneContact("GSSI · Механик");
		c.Icon = ContactIcon.MP_Mechanic;
		c.DialTimeout = 900;
		c.Answered += delegate
		{
			CustomGssiPhone.Instance.Close(800);
			OpenMenu();
		};
		CustomGssiPhone.Instance.Contacts.Add(c);
		GssiLog.Write("mechanic: контакт в телефоне добавлен");
	}

	private void BuildMenu()
	{
		if (menuBuilt) return;
		menuBuilt = true;
		menu = new NativeMenu("GSSI", "GSSI · Механик");
		pool.Add(menu);
		HelperStyle.Apply(menu, "GSSI · Механик");
	}

	private void Show(Action build)
	{
		pending = build;
	}

	private void OpenMenu()
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists() || me.IsDead) return;
		if (off) { Fail("сейчас недоступен."); return; }
		BuildMenu();
		openedAt = Game.GameTime;
		phoneOff = false;
		PageMain();
		menu.Visible = true;
		GssiLog.Write("mechanic: меню открыто");
	}

	private void MenuTick()
	{
		if (!menuBuilt) return;
		if (pending != null)
		{
			Action a = pending;
			pending = null;
			try { a(); menu.Visible = true; } catch (Exception ex) { GssiLog.Write("mechanic: страница меню — " + ex.Message); menu.Visible = false; }
		}
		if (!pool.AreAnyVisible) phoneOff = false;
		else if (Game.GameTime - openedAt > 300)
		{
			Ped me = Game.Player.Character;
			bool phoneUp = me != null && me.Exists() && Function.Call<bool>(Hash.IS_PED_RUNNING_MOBILE_PHONE_TASK, me);
			if (!phoneUp) phoneOff = true;
			if (me == null || !me.Exists() || me.IsDead || (phoneOff && phoneUp)) menu.Visible = false;
		}
		pool.Process();
		MenuWheel.Tick(pool);
		if (pool.AreAnyVisible) lastVisible = Game.GameTime;
		if (Game.GameTime - lastVisible < 500)
		{
			Game.DisableControlThisFrame(Control.FrontendPause);
			Game.DisableControlThisFrame(Control.FrontendPauseAlternate);
		}
	}

	private NativeItem Add(string title, string desc, string alt, Action act)
	{
		var it = new NativeItem(title, desc);
		if (!string.IsNullOrEmpty(alt)) it.AltTitle = alt;
		if (act != null) it.Activated += (o, e) => act();
		else it.Enabled = false;
		menu.Add(it);
		return it;
	}

	private void Back(Action to, string text = "Назад")
	{
		Add(text, "Вернуться", null, () => Show(to));
	}

	private void Close() { try { if (menu != null) menu.Visible = false; } catch { } }

	private void PageMain()
	{
		menu.Clear();
		Add("Доставить машину", "Механик пригонит машину из вашего гаража к вам. $200-500.", null, () => Show(PageDeliverGarages));
		Add("Перегнать между гаражами", "Переставить машину в другой ваш гараж, сразу. " + Money(MoveCost) + ".", null, () => Show(PageMoveGarages));
		Add("Вернуть машину в гараж", "Убрать с улицы личную машину в гараж. " + Money(ReturnCost) + ".", null, () => Show(PageReturn));
		Add("Забрать со штрафплощадки", "Механик выкупит и пригонит машину с площадки. Выкуп $" + Impound.Fee + " + " + Money(ImpoundExtra) + ".", null, () => Show(PageImpound));
	}

	private List<OwnerGarage> GaragesWithCars()
	{
		var res = new List<OwnerGarage>();
		foreach (OwnerGarage g in OwnerGarages.All(St))
		{
			try { if (g.Cars(false).Count > 0) res.Add(g); } catch (Exception ex) { GssiLog.Write("mechanic: гараж " + g.Id + " не прочитан — " + ex.Message); }
		}
		return res;
	}

	private void PageDeliverGarages()
	{
		menu.Clear();
		List<OwnerGarage> gs = GaragesWithCars();
		if (gs.Count == 0) Add("В гаражах нет машин", "Купите машину и поставьте её в гараж.", null, null);
		foreach (OwnerGarage g0 in gs)
		{
			OwnerGarage g = g0;
			Add(HelperStyle.Cut(g.Name, 38), "Выбрать машину из этого гаража", g.Cars(false).Count + " маш.", () => Show(() => PageDeliverCars(g)));
		}
		Back(PageMain);
	}

	private void PageDeliverCars(OwnerGarage g)
	{
		menu.Clear();
		List<GarageCar> cars = g.Cars(false);
		if (cars.Count == 0) Add("Гараж пуст", "", null, null);
		foreach (GarageCar c0 in cars)
		{
			GarageCar c = c0;
			int cost = CostFor(c.Model);
			Add(HelperStyle.Cut(c.Label, 26), "Номер " + c.Plate + ". Механик пригонит машину к вам: " + Money(cost) + ".", c.Plate + " · " + Money(cost), () => { Close(); Deliver(g, c); });
		}
		Back(PageDeliverGarages);
	}

	private void PageMoveGarages()
	{
		menu.Clear();
		List<OwnerGarage> gs = GaragesWithCars();
		if (gs.Count == 0) Add("В гаражах нет машин", "", null, null);
		foreach (OwnerGarage g0 in gs)
		{
			OwnerGarage g = g0;
			Add(HelperStyle.Cut(g.Name, 38), "Откуда перегнать", g.Cars(false).Count + " маш.", () => Show(() => PageMoveCars(g)));
		}
		Back(PageMain);
	}

	private void PageMoveCars(OwnerGarage g)
	{
		menu.Clear();
		List<GarageCar> cars = g.Cars(false);
		if (cars.Count == 0) Add("Гараж пуст", "", null, null);
		foreach (GarageCar c0 in cars)
		{
			GarageCar c = c0;
			Add(HelperStyle.Cut(c.Label, 26), "Номер " + c.Plate + ". Выбрать гараж назначения.", c.Plate, () => Show(() => PageMoveDest(g, c)));
		}
		Back(PageMoveGarages);
	}

	private void PageMoveDest(OwnerGarage from, GarageCar c)
	{
		menu.Clear();
		int n = 0;
		foreach (OwnerGarage d0 in OwnerGarages.All(St))
		{
			OwnerGarage d = d0;
			if (d.Id == from.Id) continue;
			string why = null;
			int free = 0;
			try
			{
				if (!d.CanAdd) why = "сюда машины не ставятся";
				else if (!d.Accepts(c.Model)) why = "сюда эта машина не подходит";
				else { free = d.Free(); if (free <= 0) why = "нет мест"; }
			}
			catch { why = "недоступно"; }
			n++;
			if (why != null) Add(HelperStyle.Cut(d.Name, 38), why, "мест 0/" + d.Cap, null);
			else Add(HelperStyle.Cut(d.Name, 38), "Перегнать «" + c.Label + "» сюда за " + Money(MoveCost), "мест " + free + "/" + d.Cap, () => { Close(); Move(from, c, d); });
		}
		if (n == 0) Add("Других гаражей нет", "", null, null);
		Back(() => PageMoveCars(from));
	}

	private sealed class StreetCar { public Vehicle V; public string Label, Plate; public float Dist; }

	private List<StreetCar> StreetCars(Ped me)
	{
		var res = new List<StreetCar>();
		var seen = new HashSet<int>();
		Vehicle mine = me.IsInVehicle() ? me.CurrentVehicle : null;
		foreach (ImpoundScript.Info t in ImpoundScript.TrackedList())
		{
			if (t.V == null || !t.V.Exists() || seen.Contains(t.V.Handle) || (mine != null && mine.Handle == t.V.Handle)) continue;
			if (run != null && run.Car != null && run.Car.Handle == t.V.Handle) continue;
			seen.Add(t.V.Handle);
			res.Add(new StreetCar { V = t.V, Label = t.Label, Plate = t.Plate, Dist = t.V.Position.DistanceTo(me.Position) });
		}
		foreach (KeyValuePair<Vehicle, string> kv in ShowroomShopScript.StreetCars())
		{
			if (kv.Key == null || !kv.Key.Exists() || seen.Contains(kv.Key.Handle) || (mine != null && mine.Handle == kv.Key.Handle)) continue;
			seen.Add(kv.Key.Handle);
			res.Add(new StreetCar { V = kv.Key, Label = kv.Value, Plate = OwnerGarages.Norm(kv.Key.Mods.LicensePlate), Dist = kv.Key.Position.DistanceTo(me.Position) });
		}
		res.Sort((a, b) => a.Dist.CompareTo(b.Dist));
		return res;
	}

	private void PageReturn()
	{
		menu.Clear();
		Ped me = Game.Player.Character;
		List<StreetCar> cars = StreetCars(me);
		if (cars.Count == 0) Add("Личных машин на улице нет", "Машины, которые вы вывели из гаража или купили в салоне, будут здесь.", null, null);
		foreach (StreetCar c0 in cars)
		{
			StreetCar c = c0;
			Add(HelperStyle.Cut(c.Label, 24), "Убрать в гараж за " + Money(ReturnCost) + ". Номер " + c.Plate + ".", (int)c.Dist + " м", () => { Close(); ReturnToGarage(c.V, c.Label); });
		}
		Back(PageMain);
	}

	private void PageImpound()
	{
		menu.Clear();
		List<string[]> lot = ImpoundScript.LotCopy();
		if (lot.Count == 0) Add("На штрафплощадке пусто", "", null, null);
		foreach (string[] l0 in lot)
		{
			string[] l = l0;
			Add(HelperStyle.Cut(l[1], 28), "Выкуп $" + Impound.Fee + " + " + Money(ImpoundExtra) + ". Механик пригонит машину.", Money(Impound.Fee + ImpoundExtra), () => { Close(); FromImpound(l[0], l[1]); });
		}
		Back(PageMain);
	}

	private static bool Indoors(Ped me)
	{
		try
		{
			if (Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle) != 0) return true;
			GSSI.Property.RealEstate re = GSSI.Property.RealEstate.Current;
			if (re != null && re.Inside) return true;
		}
		catch { }
		return false;
	}

	private string Gate(bool delivery)
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists() || me.IsDead || Game.Player.IsDead) return "Сейчас не получится.";
		if (off) return "Механик сейчас недоступен.";
		if (St == null) return "Мод ещё загружается.";
		if (Game.Player.WantedLevel >= 2) return "У вас розыск — механик не поедет.";
		bool mission = false;
		try { mission = Function.Call<bool>(Hash.GET_MISSION_FLAG) || Heists.HeistRun.Active; } catch { }
		if (mission) return "Сейчас идёт миссия — механик занят.";
		if (Indoors(me)) return "Выйдите на улицу — механик работает только снаружи.";
		if (run != null) return "Механик уже занят доставкой.";
		if (delivery && Game.GameTime < cooldownUntil) return "Механик на другом заказе, перезарядка " + ((cooldownUntil - Game.GameTime) / 1000 + 1) + " с.";
		return null;
	}

	private static int CostFor(int modelHash)
	{
		try
		{
			Model m = new Model(modelHash);
			if (m.IsBike || m.IsQuadBike) return 200;
			int cls = Function.Call<int>(Hash.GET_VEHICLE_CLASS_FROM_NAME, modelHash);
			if (cls == 7) return 500;
			if (cls == 6 || cls == 5) return 400;
		}
		catch { }
		return 300;
	}

	private static List<string[]> ReadOut(PlayerState st)
	{
		var res = new List<string[]>();
		if (st != null && st.Data.TryGetValue(OutKey, out string raw) && !string.IsNullOrEmpty(raw))
			foreach (string line in raw.Split('\n'))
			{
				int i = line.IndexOf('\t');
				if (i > 0) res.Add(new[] { line.Substring(0, i), line.Substring(i + 1) });
			}
		return res;
	}

	private static void WriteOut(PlayerState st, List<string[]> l)
	{
		if (st == null) return;
		var lines = new List<string>();
		foreach (string[] e in l) lines.Add(e[0] + "\t" + e[1]);
		if (lines.Count == 0) st.Data.Remove(OutKey); else st.Data[OutKey] = string.Join("\n", lines.ToArray());
	}

	private static bool SameCar(string snapA, string plate, int model)
	{
		try
		{
			VehicleSnapshot a = VehicleSnapshot.Deserialize(snapA);
			return a != null && a.ModelHash == model && OwnerGarages.Norm(a.Plate) == OwnerGarages.Norm(plate);
		}
		catch { return false; }
	}

	private void Reconcile(PlayerState st)
	{
		List<string[]> l = ReadOut(st);
		if (l.Count == 0) return;
		var alive = ImpoundScript.TrackedList();
		bool changed = false;
		for (int i = l.Count - 1; i >= 0; i--)
		{
			bool ok = false;
			foreach (ImpoundScript.Info t in alive)
			{
				VehicleSnapshot b = null;
				try { b = VehicleSnapshot.Deserialize(l[i][1]); } catch { }
				if (b != null && t.V != null && t.V.Exists() && t.V.Model.Hash == b.ModelHash && OwnerGarages.Norm(t.Plate) == OwnerGarages.Norm(b.Plate)) { ok = true; break; }
			}
			if (!ok) { l.RemoveAt(i); changed = true; }
		}
		if (l.Count > 40) { l.RemoveRange(0, l.Count - 40); changed = true; }
		if (changed) WriteOut(st, l);
	}

	private static string OriginOf(PlayerState st, Vehicle v)
	{
		int model = v.Model.Hash;
		string plate = v.Mods.LicensePlate;
		foreach (string[] e in ReadOut(st)) if (SameCar(e[1], plate, model)) return e[0];
		return null;
	}

	private static void ForgetOut(PlayerState st, Vehicle v)
	{
		List<string[]> l = ReadOut(st);
		int model = v.Model.Hash;
		string plate = v.Mods.LicensePlate;
		if (l.RemoveAll(e => SameCar(e[1], plate, model)) > 0) WriteOut(st, l);
	}

	private void Deliver(OwnerGarage g, GarageCar c)
	{
		string why = Gate(true);
		if (why != null) { Fail(why); return; }
		int cost = CostFor(c.Model);
		if (GssiEconomy.Money < cost) { Fail("не хватает денег: нужно " + Money(cost) + "."); return; }
		StartDelivery(c.Label, cost, (p, h) => c.Spawn(p, h), () => g.Remove(c), g.Id, "доставка «" + c.Label + "» из «" + g.Name + "»");
	}

	private void FromImpound(string snap, string label)
	{
		string why = Gate(true);
		if (why != null) { Fail(why); return; }
		int cost = Impound.Fee + ImpoundExtra;
		if (GssiEconomy.Money < cost) { Fail("не хватает денег: нужно " + Money(cost) + "."); return; }
		StartDelivery(label, cost, (p, h) => { VehicleSnapshot sn = VehicleSnapshot.Deserialize(snap); return sn?.Spawn(p, h); }, () => ImpoundScript.TakeFromLot(snap), null, "штрафплощадка «" + label + "»");
	}

	private bool PickSpawn(Ped me, out Vector3 pos, out float heading)
	{
		pos = Vector3.Zero; heading = 0f;
		Vector3 best = Vector3.Zero; float bestH = 0f; bool haveBest = false;
		for (int i = 0; i < 16; i++)
		{
			double a = rnd.NextDouble() * Math.PI * 2;
			float r = 60f + rnd.Next(60);
			Vector3 guess = me.Position + new Vector3((float)Math.Cos(a) * r, (float)Math.Sin(a) * r, 0f);
			Vector3 p = World.GetNextPositionOnStreet(guess, false);
			if (p == Vector3.Zero) continue;
			float d = p.DistanceTo(me.Position);
			if (d < 55f || d > 150f) continue;
			float h = (float)rnd.NextDouble() * 360f;
			OutputArgument op = new OutputArgument(), oh = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, p.X, p.Y, p.Z, op, oh, 1, 3f, 0f)) { p = op.GetResult<Vector3>(); h = oh.GetResult<float>(); }
			bool seen = true;
			try { seen = !World.Raycast(me.Position + new Vector3(0f, 0f, 1.2f), p + new Vector3(0f, 0f, 1.2f), IntersectFlags.Map | IntersectFlags.Objects, me).DidHit; } catch { }
			if (!seen) { pos = p; heading = h; return true; }
			if (!haveBest) { best = p; bestH = h; haveBest = true; }
		}
		if (haveBest) { pos = best; heading = bestH; return true; }
		return false;
	}

	private Ped MakeMechanic(Vehicle v)
	{
		foreach (string n in MechModels)
		{
			Model pm = new Model(n);
			if (!Spawn.Known(pm)) continue;
			Ped p = Spawn.PedOnSeat(v, VehicleSeat.Driver, pm, "mechanic");
			pm.MarkAsNoLongerNeeded();
			if (p != null && p.Exists()) return p;
		}
		return null;
	}

	private static void Kill(Entity e)
	{
		try { if (e != null && e.Exists()) { e.IsPersistent = false; e.Delete(); } } catch { }
	}

	private void StartDelivery(string label, int cost, Func<Vector3, float, Vehicle> spawn, Func<bool> commitSource, string originId, string what)
	{
		Ped me = Game.Player.Character;
		if (!PickSpawn(me, out Vector3 pos, out float head)) { Fail("не нашёл дорогу поблизости — не смог выехать. Ничего не списано."); return; }
		Vehicle v = null;
		try { v = spawn(pos + new Vector3(0f, 0f, 0.4f), head); } catch (Exception ex) { GssiLog.Write("mechanic: машина не создана — " + ex.Message); }
		if (v == null || !v.Exists()) { Fail("не удалось подготовить машину. Ничего не списано."); return; }
		v.IsPersistent = true;
		Ped mech = MakeMechanic(v);
		if (mech == null) { Kill(v); Fail("механика не нашлось. Ничего не списано."); return; }
		mech.IsPersistent = true;
		mech.BlockPermanentEvents = true;
		Function.Call(Hash.SET_PED_KEEP_TASK, mech.Handle, true);

		if (!ImpoundScript.Adopt(v, label)) { Kill(mech); Kill(v); Fail("подождите, мод ещё загружается. Ничего не списано."); return; }
		bool removed = false;
		try { removed = commitSource(); } catch (Exception ex) { GssiLog.Write("mechanic: убрать запись — " + ex.Message); }
		if (!removed)
		{
			ImpoundScript.Release(v); Kill(mech); Kill(v);
			Fail("эта машина уже недоступна (место изменилось). Ничего не списано.");
			return;
		}
		PlayerState st = St;
		GssiEconomy.Money = GssiEconomy.Money - cost;
		if (originId != null && st != null)
		{
			List<string[]> l = ReadOut(st);
			string snap = VehicleSnapshot.Capture(v).Serialize();
			l.RemoveAll(e => SameCar(e[1], v.Mods.LicensePlate, v.Model.Hash));
			l.Add(new[] { originId, snap });
			WriteOut(st, l);
		}

		try { OwnerGarages.PurgeStored(st, v.Mods.LicensePlate, v.Model.Hash, null); } catch { }
		SaleKit.Persist();
		cooldownUntil = Game.GameTime + Cooldown;
		run = new Run { Car = v, Mech = mech, Label = label, StartAt = Game.GameTime, PhaseAt = Game.GameTime, Phase = 0 };
		Msg("«" + label + "» выехала к вам, -" + Money(cost) + ". Значок на карте.");
		GssiLog.Write("mechanic: " + what + " -" + Money(cost) + ", выезд в " + (int)pos.DistanceTo(me.Position) + " м от игрока");
	}

	private static bool NearestNode(Vector3 from, out Vector3 node, out float heading)
	{
		node = from; heading = 0f;
		OutputArgument op = new OutputArgument(), oh = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, from.X, from.Y, from.Z, op, oh, 1, 3f, 0f)) return false;
		node = op.GetResult<Vector3>();
		heading = oh.GetResult<float>();
		return true;
	}

	private void RunTick(Ped me, int now)
	{
		Run r = run;
		if (r.Car == null || !r.Car.Exists())
		{
			Kill(r.Mech);
			run = null;
			GssiLog.Write("mechanic: машина пропала по дороге");
			return;
		}
		if (r.Car.IsDead)
		{
			Kill(r.Mech);
			run = null;
			GssiLog.Write("mechanic: машина разбита по дороге (Impound отвезёт на площадку)");
			Fail("машину разбили по дороге.");
			return;
		}
		if (me.IsDead || Game.Player.IsDead) { Kill(r.Mech); run = null; return; }
		if (now < nextThink) return;
		nextThink = now + 400;

		bool haveNode = NearestNode(me.Position, out Vector3 node, out float nodeHead);
		bool indoors = Indoors(me);
		float dc = r.Car.Position.DistanceTo(me.Position);

		if (r.Phase == 0)
		{
			bool noRoad = !haveNode || node.DistanceTo(me.Position) > 60f;
			if (indoors || noRoad || now - r.StartAt > DriveLimit || r.Mech == null || !r.Mech.Exists() || r.Mech.IsDead)
			{
				PlaceAtNode(me, haveNode ? node : me.Position, nodeHead, indoors ? "вы в помещении" : noRoad ? "рядом нет дороги" : "не доехала вовремя");
				return;
			}
			if (!r.Mech.IsInVehicle(r.Car)) r.Mech.SetIntoVehicle(r.Car, VehicleSeat.Driver);
			if (node.DistanceTo(r.LastDest) > 25f || now > r.NextTask)
			{
				r.LastDest = node;
				r.NextTask = now + 8000;
				Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD, r.Mech.Handle, r.Car.Handle, node.X, node.Y, node.Z, 22f, 0, r.Car.Model.Hash, 786603, 6f, 1f);
			}
			if (dc < 14f || r.Car.Position.DistanceTo(node) < 9f) { r.Phase = 1; r.PhaseAt = now; }
		}
		else if (r.Phase == 1)
		{
			Function.Call(Hash.BRING_VEHICLE_TO_HALT, r.Car.Handle, 3f, 1, false);
			if (r.Car.Speed < 1.2f || now - r.PhaseAt > 5000)
			{
				Function.Call(Hash.TASK_LEAVE_VEHICLE, r.Mech.Handle, r.Car.Handle, 0);
				r.Phase = 2; r.PhaseAt = now;
			}
		}
		else if (r.Phase == 2)
		{
			if (!r.Mech.IsInVehicle(r.Car) || now - r.PhaseAt > 5000)
			{
				try { r.Car.LockStatus = VehicleLockStatus.Unlocked; Function.Call(Hash.SET_VEHICLE_ENGINE_ON, r.Car.Handle, true, true, false); } catch { }
				Vector3 away = me.Position + new Vector3((float)Math.Cos(rnd.NextDouble() * 6.28) * 90f, (float)Math.Sin(rnd.NextDouble() * 6.28) * 90f, 0f);
				Vector3 walk = World.GetNextPositionOnSidewalk(away);
				if (walk == Vector3.Zero) walk = away;
				Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, r.Mech.Handle, walk.X, walk.Y, walk.Z, 1.0f, -1, 1f, 0, 0f);
				r.Phase = 3; r.PhaseAt = now;
				Msg("«" + r.Label + "» у вас. Ключи в замке.");
				GssiLog.Write("mechanic: «" + r.Label + "» подана игроку (" + (int)dc + " м)");
			}
		}
		else
		{
			float dm = r.Mech != null && r.Mech.Exists() ? r.Mech.Position.DistanceTo(me.Position) : 999f;
			bool visible = false;
			try { visible = r.Mech != null && r.Mech.Exists() && r.Mech.IsOnScreen; } catch { }
			if (dm > 100f || (dm > 45f && !visible) || now - r.PhaseAt > 40000)
			{
				Kill(r.Mech);
				run = null;
			}
		}
	}

	private void PlaceAtNode(Ped me, Vector3 node, float heading, string why)
	{
		Run r = run;
		try
		{
			Vector3 at = node;
			if (at.DistanceTo(me.Position) < 5f) at = me.Position + me.ForwardVector * 6f;
			Kill(r.Mech);
			r.Car.Velocity = Vector3.Zero;
			r.Car.Position = at + new Vector3(0f, 0f, 0.5f);
			r.Car.Heading = heading;
			Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, r.Car.Handle, 5f);
			r.Car.LockStatus = VehicleLockStatus.Unlocked;
			GssiLog.Write("mechanic: «" + r.Label + "» поставлена на ближайший узел дороги (" + why + "), " + (int)at.DistanceTo(me.Position) + " м от игрока");
			Msg("«" + r.Label + "» оставлена на ближайшей дороге (" + why + "). Значок на карте.");
		}
		catch (Exception ex) { GssiLog.Write("mechanic: постановка на узел — " + ex.Message); }
		run = null;
	}

	private void Move(OwnerGarage from, GarageCar c, OwnerGarage to)
	{
		string why = Gate(false);
		if (why != null) { Fail(why); return; }
		if (GssiEconomy.Money < MoveCost) { Fail("не хватает денег: нужно " + Money(MoveCost) + "."); return; }
		Ped me = Game.Player.Character;
		PlayerState st = St;

		if (to.Free() <= 0 || !to.CanAdd || !to.Accepts(c.Model)) { Fail("в гараже назначения нет места для этой машины."); return; }
		Vehicle temp = null;
		string where = null;
		try
		{
			temp = c.Spawn(me.Position + me.ForwardVector * 8f + new Vector3(0f, 0f, 1.5f), me.Heading);
			if (temp == null || !temp.Exists()) { Fail("не удалось подготовить машину. Ничего не списано."); return; }
			temp.IsPositionFrozen = true;
			temp.IsVisible = false;
			where = to.Add(temp);
		}
		catch (Exception ex) { GssiLog.Write("mechanic: перегон — " + ex.Message); }
		finally { Kill(temp); }
		if (where == null) { Fail("не вышло поставить машину в новый гараж. Ничего не списано."); return; }
		bool removed = false;
		try { removed = from.Remove(c); } catch (Exception ex) { GssiLog.Write("mechanic: перегон, убрать старую запись — " + ex.Message); }
		if (!removed)
		{
			try { to.RemoveMatching(c.Plate, c.Model); } catch { }
			Fail("машина уже не в прежнем гараже. Ничего не списано.");
			SaleKit.Persist();
			return;
		}
		OwnerGarages.PurgeStored(st, c.Plate, c.Model, to.Id);
		GssiEconomy.Money = GssiEconomy.Money - MoveCost;
		SaleKit.Persist();
		Msg("«" + c.Label + "» перегнана: " + where + ". -" + Money(MoveCost));
		GssiLog.Write("mechanic: перегон «" + c.Label + "» " + c.Plate + ": «" + from.Name + "» → «" + to.Name + "» -" + Money(MoveCost));
	}

	private void ReturnToGarage(Vehicle v, string label)
	{
		string why = Gate(false);
		if (why != null) { Fail(why); return; }
		if (v == null || !v.Exists()) { Fail("машина уже пропала."); return; }
		if (GssiEconomy.Money < ReturnCost) { Fail("не хватает денег: нужно " + Money(ReturnCost) + "."); return; }
		Ped me = Game.Player.Character;
		if (me.IsInVehicle(v)) { Fail("сначала выйдите из машины."); return; }
		bool occupied = false;
		try { occupied = v.PassengerCount > 0 || (v.Driver != null && v.Driver.Exists()); } catch { }
		if (occupied) { Fail("в машине кто-то сидит."); return; }
		PlayerState st = St;
		int model = v.Model.Hash;
		string plate = v.Mods.LicensePlate;
		string origin = OriginOf(st, v);
		var all = OwnerGarages.All(st);
		var order = new List<OwnerGarage>();
		foreach (OwnerGarage g in all) if (g.Id == origin) order.Add(g);
		foreach (OwnerGarage g in all) if (g.Id != origin) order.Add(g);
		OwnerGarage dest = null;
		string where = null;
		foreach (OwnerGarage g in order)
		{
			try
			{
				if (!g.CanAdd || !g.Accepts(model) || g.Free() <= 0) continue;
				where = g.Add(v);
				if (where != null) { dest = g; break; }
			}
			catch (Exception ex) { GssiLog.Write("mechanic: возврат в «" + g.Name + "» — " + ex.Message); }
		}
		if (dest == null) { Fail("нет свободного места ни в одном гараже. Ничего не списано."); return; }
		OwnerGarages.PurgeStored(st, plate, model, dest.Id);
		ImpoundScript.Release(v);
		ForgetOut(st, v);
		try { Blip b = v.AttachedBlip; if (b != null && b.Exists()) b.Delete(); } catch { }
		ourBlips.Remove(v.Handle);
		Kill(v);
		GssiEconomy.Money = GssiEconomy.Money - ReturnCost;
		SaleKit.Persist();
		Msg("«" + label + "» убрана: " + where + ". -" + Money(ReturnCost));
		GssiLog.Write("mechanic: возврат «" + label + "» " + plate + " → «" + dest.Name + "»" + (origin != null && origin != dest.Id ? " (прежний гараж недоступен)" : "") + " -" + Money(ReturnCost));
	}

	private void BlipTick(Ped me)
	{
		var tracked = ImpoundScript.TrackedList();
		var alive = new HashSet<int>();
		Vehicle mine = me.IsInVehicle() ? me.CurrentVehicle : null;
		foreach (ImpoundScript.Info t in tracked)
		{
			Vehicle v = t.V;
			if (v == null || !v.Exists()) continue;
			alive.Add(v.Handle);
			bool inside = false;
			try { inside = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, v.Handle) != 0; } catch { }
			bool drivenByMe = mine != null && mine.Handle == v.Handle;
			Blip ab = null;
			try { ab = v.AttachedBlip; } catch { }
			bool has = ab != null && ab.Exists();
			if (inside || drivenByMe)
			{
				if (has && ourBlips.ContainsKey(v.Handle)) { try { ab.Delete(); } catch { } ourBlips.Remove(v.Handle); }
				continue;
			}
			if (has) continue;
			try
			{
				Blip b = v.AddBlip();
				BlipReg.Add(b.Handle);
				b.Sprite = BlipSprite.PersonalVehicleCar;
				b.Name = string.IsNullOrEmpty(t.Label) ? "Моя машина" : t.Label;
				b.IsShortRange = false;
				OwnBlip.Style(b);
				ourBlips[v.Handle] = b.Handle;
			}
			catch { }
		}
		var gone = new List<int>();
		foreach (int h in ourBlips.Keys) if (!alive.Contains(h)) gone.Add(h);
		foreach (int h in gone) ourBlips.Remove(h);
	}

	private void Cleanup()
	{
		if (run != null) { Kill(run.Mech); run = null; }
		foreach (KeyValuePair<int, int> kv in ourBlips)
		{
			try { Vehicle v = Entity.FromHandle(kv.Key) as Vehicle; Blip b = v != null && v.Exists() ? v.AttachedBlip : null; if (b != null && b.Exists() && b.Handle == kv.Value) b.Delete(); } catch { }
		}
		ourBlips.Clear();
	}

	private void Step()
	{
		if (Game.IsLoading) return;
		int now = Game.GameTime;
		if (now >= nextOffCheck)
		{
			nextOffCheck = now + 3000;
			bool o = false;
			try { o = GssiLog.Dir != null && File.Exists(Path.Combine(GssiLog.Dir, "mechanic-off.txt")); } catch { }
			if (o != off)
			{
				off = o;
				GssiLog.Write("mechanic: " + (o ? "выключен файлом mechanic-off.txt" : "включён"));
				if (o) { Close(); Cleanup(); }
			}
		}
		if (off) return;
		if (!phoneAdded && now > nextPhone)
		{
			nextPhone = now + 2000;
			AddPhoneContact();
		}
		MenuTick();
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;
		if (run != null) RunTick(me, now);
		if (now >= nextBlip)
		{
			nextBlip = now + 1000;
			try { BlipTick(me); } catch (Exception ex) { GssiLog.Write("mechanic: значки — " + ex.Message); }
			try { Reconcile(St); } catch { }
		}
	}
}
