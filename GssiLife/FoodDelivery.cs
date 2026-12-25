using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GSSI.Core;
using GssiMenus;
using GssiMenus.Menus;
using GssiPhone;

namespace GssiLife;

public sealed class FoodDeliveryScript : Script
{
	private sealed class Dish
	{
		public string Name; public int Price; public int Heal; public string Note;
		public Dish(string n, int p, int h, string note) { Name = n; Price = p; Heal = h; Note = note; }
	}

	private static readonly Dish[] Menu =
	{
		new Dish("Бургер", 35, 35, "сочный бургер с картошкой"),
		new Dish("Пицца", 60, 55, "целая пицца, большая коробка"),
		new Dish("Шаурма", 45, 45, "шаурма с курицей и соусом"),
		new Dish("Хот-дог", 25, 25, "быстрый перекус"),
		new Dish("Газировка", 20, 10, "холодный напиток"),
		new Dish("Комбо-обед", 80, 90, "бургер, картошка и напиток")
	};

	private enum Phase { None, Waiting, Drive, Foot, Wait, Hand, Leave }

	private readonly ObjectPool pool = new ObjectPool();
	private NativeMenu menu;
	private bool menuBuilt, phoneAdded;
	private int nextPhone, lastVisible = -10000, openedAt;
	private bool phoneOff;

	private Phase phase = Phase.None;
	private Dish order;
	private int readyAt, spawnedAt, phaseAt, nextThink, nextTask;
	private bool onFoot, waitSaid, wandered;
	private Ped courier;
	private Vehicle bike;
	private Prop bag;
	private Blip blip;
	private Vector3 lastDest;
	private readonly Random rnd = new Random();

	public FoodDeliveryScript()
	{
		Tick += (s, e) => { try { Step(); } catch (Exception ex) { GssiLog.Write("food: " + ex.Message); } };
		Aborted += (s, e) => { try { Cleanup(); } catch { } };
		Interval = 0;
	}

	private void AddPhoneContact()
	{
		if (CustomGssiPhone.Instance == null) return;
		phoneAdded = true;
		var c = new GssiPhoneContact("GSSI · Доставка еды");
		c.Icon = ContactIcon.Taxi;
		c.DialTimeout = 900;
		c.Answered += delegate
		{
			CustomGssiPhone.Instance.Close(800);
			OpenMenu();
		};
		CustomGssiPhone.Instance.Contacts.Add(c);
		GssiLog.Write("food: контакт в телефоне добавлен");
	}

	private void BuildMenu()
	{
		if (menuBuilt) return;
		menuBuilt = true;
		menu = new NativeMenu("GSSI", "GSSI · Доставка еды");
		pool.Add(menu);
		HelperStyle.Apply(menu, "GSSI · Доставка еды");
	}

	private void OpenMenu()
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists() || me.IsDead) return;
		BuildMenu();
		menu.Clear();
		if (phase != Phase.None)
		{
			menu.Add(new NativeItem("Заказ уже в пути: " + order.Name, "Дождитесь курьера") { Enabled = false });
			var cancel = new NativeItem("Отменить заказ", "Деньги не списываются");
			cancel.Activated += (o, e) => { menu.Visible = false; Cancel("вы отменили заказ", true); };
			menu.Add(cancel);
		}
		else
		{
			foreach (Dish d in Menu)
			{
				Dish dd = d;
				var it = new NativeItem(d.Name, d.Note + ". Здоровье +" + d.Heal + ". Оплата курьеру при получении.");
				it.AltTitle = "$" + d.Price;
				it.Activated += (o, e) => { menu.Visible = false; Order(dd); };
				menu.Add(it);
			}
		}
		openedAt = Game.GameTime;
		phoneOff = false;
		menu.Visible = true;
		GssiLog.Write("food: меню открыто");
	}

	private void MenuTick()
	{
		if (!menuBuilt) return;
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

	private void Order(Dish d)
	{
		if (phase != Phase.None) return;
		if (GssiEconomy.Money < d.Price)
		{
			GTA.UI.Notification.PostTicker("~r~Доставка еды:~s~ не хватает денег на " + d.Name + " ($" + d.Price + ").", false);
			return;
		}
		order = d;
		phase = Phase.Waiting;
		readyAt = Game.GameTime + 60000 + rnd.Next(120000);
		phaseAt = Game.GameTime;
		GTA.UI.Notification.PostTicker("~y~Доставка еды:~s~ заказ принят — " + d.Name + ", $" + d.Price + " при получении. Курьер будет через " + ((readyAt - Game.GameTime) / 60000 + 1) + " мин.", false);
		GssiLog.Write("food: заказ " + d.Name + " $" + d.Price + ", курьер через " + (readyAt - Game.GameTime) / 1000 + " с");
	}

	private void Cancel(string why, bool say)
	{
		string dish = order != null ? order.Name : "?";
		Cleanup();
		if (say) GTA.UI.Notification.PostTicker("~r~Доставка еды:~s~ заказ (" + dish + ") отменён — " + why + ". Деньги не списаны.", false);
		GssiLog.Write("food: отмена — " + why);
	}

	private void Cleanup()
	{
		phase = Phase.None;
		order = null;
		waitSaid = false;
		try { if (blip != null && blip.Exists()) blip.Delete(); } catch { }
		blip = null;
		try { if (bag != null && bag.Exists()) bag.Delete(); } catch { }
		bag = null;
		try { if (courier != null && courier.Exists()) { courier.IsPersistent = false; courier.Delete(); } } catch { }
		courier = null;
		try { if (bike != null && bike.Exists()) { bike.IsPersistent = false; bike.Delete(); } } catch { }
		bike = null;
	}

	private static bool Indoors(Ped me)
	{
		return Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle) != 0;
	}

	private static bool Reachable(Ped me, out Vector3 node)
	{
		node = me.Position;
		OutputArgument o = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE, me.Position.X, me.Position.Y, me.Position.Z, o, 1, 3f, 0f)) return false;
		node = o.GetResult<Vector3>();
		if (Indoors(me)) return false;
		return node.DistanceTo(me.Position) < 60f;
	}

	private bool PickSpawn(Ped me, out Vector3 pos, out float heading, bool foot)
	{
		pos = Vector3.Zero; heading = 0f;
		for (int i = 0; i < 8; i++)
		{
			double a = rnd.NextDouble() * Math.PI * 2;
			float r = foot ? 55f + rnd.Next(40) : 140f + rnd.Next(90);
			Vector3 guess = me.Position + new Vector3((float)Math.Cos(a) * r, (float)Math.Sin(a) * r, 0f);
			Vector3 p = foot ? World.GetNextPositionOnSidewalk(guess) : World.GetNextPositionOnStreet(guess, false);
			if (p == Vector3.Zero) continue;
			float d = p.DistanceTo(me.Position);
			if (d < (foot ? 35f : 90f) || d > 320f) continue;
			pos = p;
			OutputArgument op = new OutputArgument(), oh = new OutputArgument(), ol = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_NTH_CLOSEST_VEHICLE_NODE_WITH_HEADING, p.X, p.Y, p.Z, 1, op, oh, ol, 1, 3f, 0f))
				heading = oh.GetResult<float>();
			else
				heading = (float)rnd.NextDouble() * 360f;
			return true;
		}
		return false;
	}

	private void SpawnCourier(Ped me)
	{
		Reachable(me, out Vector3 node);
		bool reach = !Indoors(me) && node.DistanceTo(me.Position) < 60f;
		bool foot = reach && rnd.Next(100) < 25;
		if (!PickSpawn(me, out Vector3 pos, out float heading, foot))
		{
			Cancel("курьер не смог выехать", true);
			return;
		}
		string[] names = { "s_m_y_pizzaboy_01", "a_m_y_runner_01", "a_m_y_hipster_01" };
		Ped ped = null;
		if (!foot)
		{
			Model bm = new Model("faggio");
			bike = Spawn.Vehicle(bm, pos, heading, "food bike");
			bm.MarkAsNoLongerNeeded();
			if (bike == null || !bike.Exists()) { Cancel("курьер не смог выехать", true); return; }
			bike.IsPersistent = true;
			foreach (string n in names)
			{
				Model pm = new Model(n);
				if (!Spawn.Known(pm)) continue;
				ped = Spawn.PedOnSeat(bike, VehicleSeat.Driver, pm, "food courier");
				pm.MarkAsNoLongerNeeded();
				if (ped != null && ped.Exists()) break;
			}
		}
		else
		{
			foreach (string n in names)
			{
				Model pm = new Model(n);
				if (!Spawn.Known(pm)) continue;
				ped = Spawn.Ped(pm, pos, heading, "food courier");
				pm.MarkAsNoLongerNeeded();
				if (ped != null && ped.Exists()) break;
			}
		}
		if (ped == null || !ped.Exists()) { Cancel("курьер не смог выехать", true); return; }
		courier = ped;
		courier.IsPersistent = true;
		courier.BlockPermanentEvents = true;
		Function.Call(Hash.SET_PED_KEEP_TASK, courier.Handle, true);
		Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, courier.Handle, 0, false);
		onFoot = foot;

		Model bagM = new Model("prop_paper_bag_01");
		if (Spawn.Known(bagM))
		{
			bag = Spawn.Prop(bagM, courier.Position + new Vector3(0f, 0f, 1f), dynamic: false, placeOnGround: false);
			if (bag != null && bag.Exists())
				Function.Call(Hash.ATTACH_ENTITY_TO_ENTITY, bag.Handle, courier.Handle, Function.Call<int>(Hash.GET_PED_BONE_INDEX, courier.Handle, 28422), 0.08f, 0f, -0.02f, 0f, 0f, 0f, true, true, false, false, 2, true);
		}
		bagM.MarkAsNoLongerNeeded();
		blip = courier.AddBlip();
		blip.Sprite = BlipSprite.Standard;
		blip.Color = BlipColor.Yellow;
		blip.Scale = 0.8f;
		blip.Name = "Курьер (еда)";
		spawnedAt = Game.GameTime;
		phaseAt = Game.GameTime;
		lastDest = Vector3.Zero;
		nextTask = 0;
		phase = foot ? Phase.Foot : Phase.Drive;
		GTA.UI.Notification.PostTicker("~y~Доставка еды:~s~ курьер выехал" + (foot ? " (идёт пешком)" : " на скутере") + ". Он на карте.", false);
		GssiLog.Write("food: курьер " + (foot ? "пешком" : "на скутере") + " у " + pos + ", до игрока " + (int)pos.DistanceTo(me.Position) + " м");
	}

	private void Step()
	{
		if (Game.IsLoading) return;
		int now = Game.GameTime;
		if (!phoneAdded && now > nextPhone)
		{
			nextPhone = now + 2000;
			AddPhoneContact();
		}
		MenuTick();
		if (phase == Phase.None) return;
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;
		if (me.IsDead || Game.Player.IsDead) { Cancel("вы погибли", true); return; }
		if (phase == Phase.Waiting)
		{
			if (now >= readyAt) SpawnCourier(me);
			return;
		}
		if (courier == null || !courier.Exists() || courier.IsDead)
		{
			Cancel("курьер не доехал", true);
			return;
		}
		if (now - spawnedAt > 420000) { Cancel("слишком долго ждали", true); return; }
		if (phase != Phase.Leave && courier.Position.DistanceTo(me.Position) > 650f) { Cancel("вы уехали слишком далеко", true); return; }
		if (phase != Phase.Leave && !onFoot && (bike == null || !bike.Exists() || bike.IsDead))
		{
			if (phase == Phase.Drive) { Cancel("скутер курьера разбит", true); return; }
		}
		if (now < nextThink) return;
		nextThink = now + 400;

		bool reach = Reachable(me, out Vector3 node);
		float dc = courier.Position.DistanceTo(me.Position);
		switch (phase)
		{
			case Phase.Drive:
			{
				if (bike != null && bike.Exists() && !courier.IsInVehicle(bike)) { courier.SetIntoVehicle(bike, VehicleSeat.Driver); }
				if (node.DistanceTo(lastDest) > 25f || now > nextTask)
				{
					lastDest = node;
					nextTask = now + 8000;
					Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD, courier.Handle, bike.Handle, node.X, node.Y, node.Z, 22f, 0, bike.Model.Hash, 786603, 6f, 1f);
				}
				if (reach && dc < 40f)
				{
					StartFoot(me);
				}
				else if (courier.Position.DistanceTo(node) < 12f && !reach)
				{
					phase = Phase.Wait; phaseAt = now;
					if (courier.IsInVehicle()) courier.Task.ClearAll();
					SayWait(me);
				}
				else if (courier.Position.DistanceTo(node) < 12f && reach)
				{
					StartFoot(me);
				}
				break;
			}
			case Phase.Wait:
			{
				if (reach && dc < 220f) StartFoot(me);
				break;
			}
			case Phase.Foot:
			{
				if (!reach && !onFoot)
				{

					phase = Phase.Wait; phaseAt = now; courier.Task.ClearAll(); SayWait(me);
					break;
				}
				if (!reach && onFoot)
				{
					phase = Phase.Wait; phaseAt = now; courier.Task.ClearAll(); SayWait(me);
					break;
				}
				float hand = me.IsInVehicle() ? 4.5f : 2.6f;
				if (dc <= hand && me.Velocity.Length() < 6f)
				{
					BeginHandover(me);
					break;
				}
				if (now > nextTask)
				{
					nextTask = now + 2500;
					Function.Call(Hash.TASK_GO_TO_ENTITY, courier.Handle, me.Handle, -1, 1.8f, 2.0f, 1073741824, 0);
				}
				break;
			}
			case Phase.Hand:
			{
				if (now - phaseAt > 2200) FinishHandover(me);
				break;
			}
			case Phase.Leave:
			{
				if (!onFoot && !wandered && bike != null && bike.Exists() && courier.IsInVehicle(bike))
				{
					wandered = true;
					Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, courier.Handle, bike.Handle, 15f, 786603);
				}
				if (now - phaseAt > 22000 || courier.Position.DistanceTo(me.Position) > 140f)
				{
					Cleanup();
					GssiLog.Write("food: курьер и скутер удалены");
				}
				break;
			}
		}
	}

	private void SayWait(Ped me)
	{
		if (blip != null && blip.Exists())
		{
			blip.ShowRoute = true;
			blip.Color = BlipColor.Red;
		}
		if (!waitSaid)
		{
			waitSaid = true;
			GTA.UI.Notification.PostTicker("~y~Доставка еды:~s~ курьер ждёт у дороги (метка на карте) — выйдите к нему.", false);
			GssiLog.Write("food: курьер ждёт у узла дороги, игрок недоступен");
		}
	}

	private void StartFoot(Ped me)
	{
		if (blip != null && blip.Exists()) { blip.ShowRoute = false; blip.Color = BlipColor.Yellow; }
		waitSaid = false;
		phase = Phase.Foot; phaseAt = Game.GameTime; nextTask = 0;
		if (courier.IsInVehicle())
		{
			Function.Call(Hash.TASK_LEAVE_VEHICLE, courier.Handle, bike.Handle, 0);
			nextTask = Game.GameTime + 1800;
		}
	}

	private void BeginHandover(Ped me)
	{
		phase = Phase.Hand; phaseAt = Game.GameTime;
		courier.Task.ClearAll();
		Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, courier.Handle, me.Handle, 1500);
		string dict = "mp_common";
		Function.Call(Hash.REQUEST_ANIM_DICT, dict);
		int t0 = Game.GameTime;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict) && Game.GameTime - t0 < 800) Script.Wait(0);
		if (Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict))
			Function.Call(Hash.TASK_PLAY_ANIM, courier.Handle, dict, "givetake1_a", 8f, -8f, 1800, 48, 0f, false, false, false);
		try { Function.Call(Hash.PLAY_PED_AMBIENT_SPEECH_NATIVE, courier.Handle, "GENERIC_HI", "SPEECH_PARAMS_FORCE_NORMAL"); } catch { }
	}

	private void FinishHandover(Ped me)
	{
		Dish d = order;
		if (GssiEconomy.Money < d.Price)
		{
			Cancel("не хватило денег на оплату курьеру", true);
			return;
		}
		GssiEconomy.Money -= d.Price;
		try { me.Health = Math.Min(me.MaxHealth, me.Health + d.Heal); } catch { }
		GTA.UI.Notification.PostTicker("~g~Доставка еды:~s~ " + d.Name + " получен(а), -$" + d.Price + ", здоровье +" + d.Heal + ".", false);
		GssiLog.Write("food: доставлено " + d.Name + " -$" + d.Price + " heal " + d.Heal);
		try { if (bag != null && bag.Exists()) bag.Delete(); } catch { }
		bag = null;
		try { if (blip != null && blip.Exists()) blip.Delete(); } catch { }
		blip = null;
		phase = Phase.Leave; phaseAt = Game.GameTime;
		order = null;
		courier.Task.ClearAll();
		if (!onFoot && bike != null && bike.Exists())
		{
			courier.Task.EnterVehicle(bike, VehicleSeat.Driver, 8000, 2f);
			wandered = false;
		}
		else
		{
			Function.Call(Hash.TASK_WANDER_STANDARD, courier.Handle, 10f, 10);
		}
	}
}
