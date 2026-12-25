using System;
using System.Collections.Generic;
using System.Globalization;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

public sealed class VanRobberyScript : Script
{
	private static readonly string[] VanModels = { "stockade", "boxville", "mule" };
	private const int TipMs = 180000;

	private readonly Random rnd = new Random();
	private int nextAt, phaseAt, stopAt, openAt, heldUntil;
	private int phase;
	private Vehicle van;
	private Ped driver, guard;
	private Blip blip;
	private RelationshipGroup rel;
	private bool relMade, alerted, openStarted, openedDone, reposed;
	private readonly List<Prop> loot = new List<Prop>();
	private int lootAt;
	private string vanName = "";

	public VanRobberyScript()
	{
		Interval = 0;
		Tick += OnTick;
		Aborted += (s, e) => { try { Wipe(true); } catch { } };
	}

	private void Plan(int fromNow) { nextAt = Game.GameTime + fromNow + rnd.Next(0, 1200000); }

	private static bool InCity(Vector3 p) => p.X > -1700f && p.X < 1300f && p.Y > -3200f && p.Y < -100f;

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			if (Game.IsLoading) return;
			int now = Game.GameTime;
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists()) return;
			if (nextAt == 0) { nextAt = now + 600000 + rnd.Next(0, 600000); GssiLog.Write("van robbery: включено, первая наводка через " + ((nextAt - now) / 60000) + " мин"); }
			if (phase == 0)
			{
				if (now < nextAt) return;
				nextAt = now + 15000;
				if (!CanStart(me)) return;
				Spawn(me, now);
				return;
			}
			if (me.IsDead) { Wipe(false); Plan(1200000); return; }
			Step(me, now);
		}
		catch (Exception ex)
		{
			GssiLog.Write("van robbery: ошибка " + ex.Message);
			try { Wipe(true); } catch { }
			Plan(1200000);
		}
	}

	private bool CanStart(Ped me)
	{
		int h = World.CurrentDate.Hour;
		if (h < 8 || h >= 22) return false;
		if (Game.Player.WantedLevel > 0 || Function.Call<bool>(Hash.GET_MISSION_FLAG) || TestDriveScript.Active || GssiHint.ModWindowOpen) return false;
		if (me.IsDead || IslandLink.IsOn) return false;
		if (!InCity(me.Position) || Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle) != 0) return false;
		if (me.IsInVehicle())
		{
			VehicleClass c = me.CurrentVehicle.ClassType;
			if (c == VehicleClass.Planes || c == VehicleClass.Helicopters || c == VehicleClass.Boats || c == VehicleClass.Trains) return false;
		}
		return true;
	}

	private bool FindRoad(Ped me, out Vector3 pos, out float heading)
	{
		pos = Vector3.Zero; heading = 0f;
		Vector3 fwd = me.IsInVehicle() ? me.CurrentVehicle.ForwardVector : me.ForwardVector;
		for (int i = 0; i < 16; i++)
		{
			float d = 150f + (float)rnd.NextDouble() * 110f;
			double side = (rnd.NextDouble() - 0.5) * 120.0;
			Vector3 v = me.Position + fwd * d + new Vector3(-fwd.Y, fwd.X, 0f) * (float)side;
			OutputArgument op = new OutputArgument(), oh = new OutputArgument();
			if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, v.X, v.Y, v.Z, op, oh, 1, 3f, 0f)) continue;
			Vector3 c = op.GetResult<Vector3>();
			if (c.DistanceTo(me.Position) < 110f || Math.Abs(c.Z - me.Position.Z) > 25f || !InCity(c)) continue;
			if (i < 12 && Function.Call<bool>(Hash.IS_SPHERE_VISIBLE, c.X, c.Y, c.Z, 3f)) continue;
			if (World.GetNearbyVehicles(c, 8f).Length > 0) continue;
			pos = c + new Vector3(0f, 0f, 0.5f);
			heading = oh.GetResult<float>();
			return true;
		}
		return false;
	}

	private void Spawn(Ped me, int now)
	{
		if (!FindRoad(me, out Vector3 pos, out float head)) return;
		Model vm = default(Model); bool got = false;
		foreach (string n in VanModels)
		{
			Model t = new Model(n);
			if (t.IsInCdImage && t.IsVehicle && t.Request(2500)) { vm = t; got = true; vanName = n; break; }
		}
		if (!got) { GssiLog.Write("van robbery: нет подходящей модели фургона"); nextAt = now + 600000; return; }
		Model pm = new Model("s_m_m_armoured_01");
		if (!pm.IsInCdImage || !pm.Request(2500)) { pm = new Model("s_m_m_security_01"); pm.Request(2500); }
		van = World.CreateVehicle(vm, pos, head);
		vm.MarkAsNoLongerNeeded();
		if (van == null) { pm.MarkAsNoLongerNeeded(); nextAt = now + 300000; return; }
		van.IsPersistent = true;
		van.LockStatus = VehicleLockStatus.Unlocked;
		try { Function.Call(Hash.SET_VEHICLE_DOORS_LOCKED, van.Handle, 1); } catch { }
		driver = World.CreatePed(pm, pos, head);
		guard = World.CreatePed(pm, pos, head);
		pm.MarkAsNoLongerNeeded();
		if (driver == null || guard == null) { Wipe(true); nextAt = now + 300000; return; }
		if (!relMade) { relMade = true; rel = World.AddRelationshipGroup("GSSI_VAN_GUARDS"); }
		rel.SetRelationshipBetweenGroups(me.RelationshipGroup, Relationship.Neutral, true);
		foreach (Ped p in new[] { driver, guard })
		{
			p.IsPersistent = true;
			p.RelationshipGroup = rel;
			p.Armor = 100;
			p.Weapons.Give(p == driver ? WeaponHash.Pistol : WeaponHash.SMG, 300, true, true);
			p.Accuracy = 35;
			Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, p.Handle, 46, true);
			Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, p.Handle, 0, false);
			Function.Call(Hash.SET_PED_CAN_BE_DRAGGED_OUT, p.Handle, true);
		}
		driver.SetIntoVehicle(van, VehicleSeat.Driver);
		guard.SetIntoVehicle(van, VehicleSeat.Passenger);
		Function.Call(Hash.SET_DRIVER_ABILITY, driver.Handle, 0.7f);
		Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, driver.Handle, van.Handle, 13f, 786603);
		blip = van.AddBlip();
		if (blip != null)
		{
			BlipReg.Add(blip.Handle);
			Function.Call(Hash.SET_BLIP_SPRITE, blip.Handle, 477);
			Function.Call(Hash.SET_BLIP_COLOUR, blip.Handle, 2);
			blip.Name = "Фургон (наводка)";
		}
		phase = 1; phaseAt = now; alerted = false; openStarted = false; openedDone = false; reposed = false;
		GssiNotify.Auto("~y~Наводка:~s~ рядом, по дорогам, едет " + (vanName == "stockade" ? "инкассаторский" : "грузовой") + " фургон (метка на карте). Остановите его и откройте задние двери. Наводка действует 3 минуты.");
		GssiLog.Write("van robbery: наводка, " + vanName + " в " + (int)pos.X + "," + (int)pos.Y + ", " + (int)pos.DistanceTo(me.Position) + " м от игрока");
	}

	private bool DamagedByPlayer()
	{
		Entity pl = Game.Player.Character;
		try
		{
			if (Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, van.Handle, pl.Handle, true)) return true;
			if (Game.Player.Character.IsInVehicle() && Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, van.Handle, Game.Player.Character.CurrentVehicle.Handle, true)) return true;
			if (Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, driver.Handle, pl.Handle, true)) return true;
			if (Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, guard.Handle, pl.Handle, true)) return true;
		}
		catch { }
		return false;
	}

	private Vector3 Rear()
	{
		van.Model.GetDimensions(out Vector3 mn, out Vector3 mx);
		return van.GetOffsetPosition(new Vector3(0f, mn.Y - 1.1f, 0f));
	}

	private void Alert(Ped me)
	{
		if (alerted) return;
		alerted = true;
		rel.SetRelationshipBetweenGroups(me.RelationshipGroup, Relationship.Hate, true);
		foreach (Ped p in new[] { driver, guard })
			if (p != null && p.Exists() && !p.IsDead) { Function.Call(Hash.TASK_COMBAT_PED, p.Handle, me.Handle, 0, 16); }
		GssiLog.Write("van robbery: охрана открыла огонь");
	}

	private void Step(Ped me, int now)
	{
		if (van == null || !van.Exists()) { Finish("фургон пропал", now); return; }
		float dist = van.Position.DistanceTo(me.Position);

		if (phase == 1)
		{
			if (DamagedByPlayer()) Alert(me);
			bool driverGone = driver == null || !driver.Exists() || driver.IsDead || !driver.IsInVehicle(van);
			bool tyre = false;
			for (int i = 0; i < 4 && !tyre; i++) if (Function.Call<bool>(Hash.IS_VEHICLE_TYRE_BURST, van.Handle, i, false)) tyre = true;
			bool still = van.Speed < 1.5f && now - phaseAt > 4000;
			if (still && (driverGone || tyre || alerted || van.IsDead || van.EngineHealth < 400f))
			{
				phase = 2; stopAt = now;
				if (blip != null && blip.Exists()) { Function.Call(Hash.SET_BLIP_COLOUR, blip.Handle, 1); Function.Call(Hash.SET_BLIP_FLASHES, blip.Handle, true); }
				Alert(me);
				GssiNotify.Auto("~y~Фургон остановлен.~s~ Откройте задние двери сзади (E). Охрана стреляет!");
				GssiLog.Write("van robbery: фургон остановлен (водитель выбит " + driverGone + ", колесо " + tyre + ", обстрел " + alerted + ")");
			}
			else if (now - phaseAt > TipMs) { Finish("наводка устарела", now); return; }
			else if (dist > 700f) { Finish("игрок далеко", now); return; }
		}
		else if (phase == 2)
		{
			if (!alerted && DamagedByPlayer()) Alert(me);
			if (DamagedByPlayer()) Alert(me);
			Vector3 rear = Rear();
			bool near = !me.IsInVehicle() && me.Position.DistanceTo(rear) < 2.0f && Math.Abs(me.Position.Z - rear.Z) < 2f;
			if (blip != null && blip.Exists() && openStarted == false) {   }
			if (openStarted)
			{
				if (now >= openAt)
				{
					openStarted = false;
					me.Task.ClearAll();
					OpenAndLoot(me, rear, now);
				}
			}
			else if (near && !GssiHint.ModWindowOpen)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Открыть задние двери фургона");
				if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("van-rob", 1500))
				{
					openStarted = true; openAt = now + 4000;
					me.Heading = Function.Call<float>(Hash.GET_HEADING_FROM_VECTOR_2D, van.Position.X - me.Position.X, van.Position.Y - me.Position.Y);
					const string dict = "mini@repair";
					Function.Call(Hash.REQUEST_ANIM_DICT, dict);
					if (Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict)) me.Task.PlayAnimation(dict, "fixing_a_ped", 8f, -8f, 4000, AnimationFlags.None, 0f);
					GssiLog.Write("van robbery: игрок вскрывает двери");
				}
			}
			if (openStarted && (me.IsDead || me.Position.DistanceTo(rear) > 3.5f)) { openStarted = false; me.Task.ClearAll(); }
			if (now - stopAt > TipMs && !openStarted) { Finish("прошло 3 минуты, фургон ушёл", now); return; }
		}
		else if (phase == 3)
		{
			if (now >= lootAt)
			{
				foreach (Prop p in loot) { try { if (p != null && p.Exists()) p.Delete(); } catch { } }
				loot.Clear();
			}
			if (now - phaseAt > 120000 || dist > 250f) Finish("добыча взята", now);
		}
	}

	private void OpenAndLoot(Ped me, Vector3 rear, int now)
	{
		try { Function.Call(Hash.SET_VEHICLE_DOOR_OPEN, van.Handle, 2, false, false); Function.Call(Hash.SET_VEHICLE_DOOR_OPEN, van.Handle, 3, false, false); } catch { }
		long sum = 5000 + (long)rnd.Next(0, 201) * 100;
		GssiEconomy.Money += sum;
		int stars = rnd.Next(2, 4);
		Game.Player.WantedLevel = Math.Max(Game.Player.WantedLevel, stars);
		Model pm = new Model("prop_cash_pile_01");
		if (pm.IsInCdImage && pm.Request(1000))
		{
			for (int i = 0; i < 4; i++)
			{
				Vector3 at = rear + new Vector3((float)(rnd.NextDouble() - 0.5) * 1.6f, (float)(rnd.NextDouble() - 0.5) * 1.6f, 0f);
				Prop p = World.CreateProp(pm, at, false, false);
				if (p == null) continue;
				p.IsPersistent = true;
				Function.Call(Hash.PLACE_OBJECT_ON_GROUND_PROPERLY, p.Handle);
				loot.Add(p);
			}
			pm.MarkAsNoLongerNeeded();
		}
		lootAt = now + 25000;
		phase = 3; phaseAt = now;
		if (blip != null && blip.Exists()) { try { blip.Delete(); } catch { } }
		blip = null;
		GssiNotify.Auto("~g~Из фургона: $" + sum.ToString("N0", CultureInfo.InvariantCulture) + "~s~. Розыск: " + stars + " зв. Уходите!");
		GssiLog.Write("van robbery: ограблено на $" + sum.ToString(CultureInfo.InvariantCulture) + ", розыск " + stars);
	}

	private void Finish(string why, int now)
	{
		GssiLog.Write("van robbery: конец (" + why + ")");
		if (why == "наводка устарела" || why.StartsWith("прошло")) GssiNotify.Auto("Наводка пропала: фургон ушёл.");
		Wipe(false);
		Plan(1200000);
	}

	private void Wipe(bool now)
	{
		try { if (blip != null && blip.Exists()) blip.Delete(); } catch { }
		blip = null;
		foreach (Prop p in loot) { try { if (p != null && p.Exists()) p.Delete(); } catch { } }
		loot.Clear();
		Ped me = Game.Player.Character;
		bool far = me == null || !me.Exists() || van == null || !van.Exists() || van.Position.DistanceTo(me.Position) > 140f || !Function.Call<bool>(Hash.IS_ENTITY_ON_SCREEN, van.Handle);
		if (now || far)
		{
			foreach (Ped p in new[] { driver, guard }) { try { if (p != null && p.Exists()) { p.IsPersistent = true; p.Delete(); } } catch { } }
			try { if (van != null && van.Exists()) { van.IsPersistent = true; van.Delete(); } } catch { }
		}
		else
		{

			foreach (Ped p in new[] { driver, guard }) { try { if (p != null && p.Exists()) { p.IsPersistent = false; p.MarkAsNoLongerNeeded(); if (!p.IsDead && p.IsInVehicle()) Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, p.Handle, p.CurrentVehicle.Handle, 20f, 786603); } } catch { } }
			try { if (van != null && van.Exists()) { van.IsPersistent = false; van.MarkAsNoLongerNeeded(); } } catch { }
		}
		van = null; driver = null; guard = null; phase = 0;
	}
}
