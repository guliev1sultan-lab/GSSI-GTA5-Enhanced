using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal static class LaptopApps
{
	private static readonly ObjectPool pool = new ObjectPool();
	private static readonly NativeMenu main = new NativeMenu("Ноутбук", "Приложения");
	private static readonly NativeMenu boostMenu = new NativeMenu("Угон под заказ", "Контракты");
	private static readonly NativeMenu darkMenu = new NativeMenu("Даркнет", "Товары с доставкой в тайник");
	private static readonly NativeMenu bennysMenu = new NativeMenu("Бенниз", "Тюнинг вашей машины");
	private static readonly NativeMenu staffMenu = new NativeMenu("Сотрудники", "Управление персоналом");
	private static bool built;
	private static PlayerState st;
	private static Action save;
	private static BusinessState biz;
	private static readonly Random rnd = new Random();

	internal static bool Visible => pool.AreAnyVisible;

	internal static NativeMenu Main => main;

	internal static void Open(PlayerState s, BusinessState b, Action sv, NativeMenu parent = null)
	{
		st = s; save = sv; biz = b;
		if (!built)
		{
			built = true;
			pool.Add(main); pool.Add(boostMenu); pool.Add(darkMenu); pool.Add(bennysMenu); pool.Add(staffMenu);

			boostMenu.Parent = main; darkMenu.Parent = main; bennysMenu.Parent = main; staffMenu.Parent = main;
		}
		main.Parent = parent;
		main.Clear();
		Item(main, "Угон под заказ", "Контракты на угон машин по классам D, C, B, A, S", () => { FillBoost(); Show(boostMenu); });
		Item(main, "Даркнет", "Оружие и снаряжение — оставят в тайнике рядом с вами", () => { FillDark(); Show(darkMenu); });
		Item(main, "Бенниз — тюнинг", "Механик приедет и поставит детали на машину, в которой вы сидите", () => { FillBennys(); Show(bennysMenu); });
		if (b != null && b.Category == "arcade" && OwnerPicks.Mech("arcade", "games")) Item(main, "Игровые автоматы", "Краш, выше/ниже, мины — на деньги", () => { main.Visible = false; ArcadeGames.Open(main); });
		if (b != null && b.Category == "bail_office" && OwnerPicks.Mech("bail_office", "bounty")) Item(main, "Доска розыска", "Беглецы под залог: живым — полная награда", () => { main.Visible = false; BountyBoard.Open(main); });
		if (b != null) Item(main, "Сотрудники бизнеса", "Найм, увольнение, повышение, зарплаты", () => { FillStaff(); Show(staffMenu); });
		Show(main);
	}

	private static void Show(NativeMenu m)
	{
		foreach (NativeMenu x in new[] { main, boostMenu, darkMenu, bennysMenu, staffMenu }) x.Visible = false;
		m.Visible = true;
	}

	private static NativeItem Item(NativeMenu m, string title, string desc, Action act, string alt = null, bool enabled = true)
	{
		var it = new NativeItem(title, desc) { Enabled = enabled };
		if (alt != null) it.AltTitle = alt;

		string guardKey = "apps|" + m.Name + "|" + title;
		it.Activated += (o, e) => { if (ClickGuard.Allow(guardKey)) act(); };
		m.Add(it);
		return it;
	}

	private static bool Pay(long cost, string cat, string what)
	{
		if (!BusinessBank.CanSpend(cat, cost)) { Notification.PostTicker("~r~Не хватает денег: нужно $" + cost.ToString("N0"), isImportant: true); return false; }
		if (!ClickGuard.Allow("pay|" + cat + "|" + what)) return false;
		if (!BusinessBank.CanSpend(cat, cost)) return false;
		GssiLedger.Expense(cat, cost, what);
		return true;
	}

	internal static void Tick(PlayerState s, Action sv)
	{
		st = s; save = sv;
		pool.Process();
		MenuWheel.Tick(pool);
		if (s == null) return;
		BoostTick();
		DarkTick();
		BennysTick();
		StaffWages();
	}

	private static readonly string[] Classes = { "D", "C", "B", "A", "S" };
	private static readonly string[][] ClassCars =
	{
		new[] { "blista", "asea", "emperor", "issi2" },
		new[] { "sultan", "buffalo", "felon", "dominator" },
		new[] { "elegy2", "feltzer2", "banshee", "comet2" },
		new[] { "zentorno", "turismor", "osiris", "entityxf" },
		new[] { "t20", "adder", "nero", "tezeract" }
	};
	private static readonly int[] ClassPay = { 15000, 30000, 60000, 120000, 250000 };
	private static readonly int[] ClassGuards = { 0, 0, 1, 2, 4 };
	private static readonly int[] ClassWanted = { 0, 0, 1, 2, 3 };
	private static Vehicle boostCar;
	private static int boostClass = -1, boostEnd;
	private static Vector3 boostDrop;
	private static Blip boostBlip, dropBlip;
	private static bool boostEntered;
	private static readonly List<Ped> boostGuards = new List<Ped>();

	private static void FillBoost()
	{
		boostMenu.Clear();
		if (boostClass >= 0) { Item(boostMenu, "Идёт контракт класса " + Classes[boostClass], "Сначала закончите его", () => { }, null, false); }
		long now = DateTime.UtcNow.Ticks / TimeSpan.TicksPerMinute;
		long at = st.Data.TryGetValue("boost.at", out string a) && long.TryParse(a, out long x) ? x : 0;
		if (now - at >= 30 || !st.Data.TryGetValue("boost.offers", out string had) || string.IsNullOrWhiteSpace(had))
		{
			var offers = new List<string>();
			for (int i = 0; i < 3; i++) { int c = Math.Min(4, rnd.Next(5)); offers.Add(c + ":" + ClassCars[c][rnd.Next(ClassCars[c].Length)]); }
			st.Data["boost.offers"] = string.Join(",", offers);
			st.Data["boost.at"] = now.ToString(CultureInfo.InvariantCulture);
		}
		BusinessState yard = Yard();
		bool liftFree = yard == null || SalvageTow.FreeLift(st, yard) >= 0;
		if (yard != null)
		{
			Item(boostMenu, liftFree ? "Машины везите на свалку — встанут на подъёмник" : "Оба подъёмника на свалке заняты", liftFree ? "После сдачи: оплата заказа сразу + выручка за разборку" : "Дождитесь, пока разберут машину, — тогда можно брать заказы", () => { }, null, false);
		}
		foreach (string o in st.Data["boost.offers"].Split(','))
		{
			string[] p = o.Split(':');
			if (p.Length < 2 || !int.TryParse(p[0], out int c)) continue;
			string model = p[1];
			string desc = "Угнать и доставить заказчику. " + (ClassGuards[c] > 0 ? "Охрана: " + ClassGuards[c] + ". " : "") + (ClassWanted[c] > 0 ? "Розыск: " + ClassWanted[c] + " зв. " : "") + "15 минут. Повреждения снижают оплату.";
			string carName = Game.GetLocalizedString(Function.Call<string>(Hash.GET_DISPLAY_NAME_FROM_VEHICLE_MODEL, Game.GenerateHash(model)));
			if (yard != null) desc = desc.Replace("доставить заказчику", "пригнать на свалку");
			Item(boostMenu, "Класс " + Classes[c] + " — " + carName, desc, () => { if (StartBoost(c, model)) RemoveOffer(o); }, "$" + ClassPay[c].ToString("N0"), boostClass < 0 && liftFree);
			string lbl = "угон " + carName + " (класс " + Classes[c] + ")";
			int[] chance = { 95, 90, 80, 65, 50 };
			Item(boostMenu, "   отправить сотрудников", "Угонят сами: ~" + (4 + c) + " мин, удача " + chance[c] + "% (зарплата и премия)", () =>
			{
				CrewJobs.Send("auto_shop", lbl, ClassPay[c], chance[c], 4 + c, Node(Game.Player.Character.Position, 800f, 1600f, out _), () => ToLift(model, c), "steal", model);
				RemoveOffer(o);
				boostMenu.Visible = main.Visible = false;
			}, "+$" + (ClassPay[c] * (100 - CrewJobs.CrewShare) / 100).ToString("N0"), !CrewJobs.Busy(lbl) && liftFree);
		}
	}

	private static BusinessState Yard()
	{
		return st?.Businesses.Values.FirstOrDefault(b => b.Owned && b.Category == "salvage_yard" && b.Location >= 0);
	}

	private static bool YardDrop(out Vector3 at)
	{
		at = Vector3.Zero;
		BusinessState y = Yard();
		return y != null && GangLink.PositionOf(y.Category, y.Location, out at);
	}

	private static bool ToLift(string model, int c)
	{
		BusinessState y = Yard();
		if (y == null) return false;
		int lift = SalvageTow.FreeLift(st, y);
		if (lift < 0) { Notification.PostTicker("~y~Свалка:~s~ подъёмники заняты — машину продали целиком.", isImportant: true); return false; }
		PropertyDef d = PropertyRegistry.Find("salvage_yard");
		bool staff = d != null && d.Choice(y, 4) == 1;
		int parts = (int)(ClassPay[c] / 3);
		if (!SalvageTow.StartLift(st, y, lift, parts, staff, save)) return false;
		SalvageLiftCars.SetModel(st, y, lift, Game.GenerateHash(model));
		Notification.PostTicker("~g~Свалка:~s~ угнанная машина на подъёмнике " + (lift + 1) + ", за разборку ещё $" + parts.ToString("N0"), isImportant: true);
		return true;
	}

	private static void RemoveOffer(string o)
	{
		if (!st.Data.TryGetValue("boost.offers", out string v)) return;
		st.Data["boost.offers"] = string.Join(",", v.Split(',').Where(x => x != o));
	}

	private static string boostModel;

	private static bool StartBoost(int c, string model)
	{
		if (Yard() != null && SalvageTow.FreeLift(st, Yard()) < 0) { Notification.PostTicker("~r~Оба подъёмника на свалке заняты.", isImportant: true); return false; }
		boostModel = model;
		Model m = new Model(model);
		if (!m.IsInCdImage || !m.Request(5000)) { Notification.PostTicker("~r~Машина недоступна", isImportant: true); return false; }
		Vector3 me = Game.Player.Character.Position;
		Vector3 at = Node(me, 800f, 1600f, out float h);
		boostCar = World.CreateVehicle(m, at, h);
		MissionCar.Mark(boostCar);
		m.MarkAsNoLongerNeeded();
		if (boostCar == null) return false;
		boostCar.IsPersistent = true;
		boostClass = c;
		boostEnd = Game.GameTime + 15 * 60000;
		boostEntered = false;
		boostBlip = boostCar.AddBlip();
		boostBlip.Sprite = BlipSprite.PersonalVehicleCar;
		boostBlip.Color = BlipColor.Yellow;
		boostBlip.Name = "Угон: класс " + Classes[c];
		boostBlip.ShowRoute = true;
		for (int i = 0; i < ClassGuards[c]; i++)
		{
			Ped g = World.CreatePed(new Model("s_m_m_security_01"), at + new Vector3(rnd.Next(-6, 7), rnd.Next(-6, 7), 0f));
			if (g == null) continue;
			g.IsPersistent = true;
			g.Weapons.Give(WeaponHash.Pistol, 200, true, true);
			Function.Call(Hash.SET_PED_RELATIONSHIP_GROUP_HASH, g, Game.GenerateHash("SECURITY_GUARD"));
			Function.Call(Hash.TASK_GUARD_CURRENT_POSITION, g, 10f, 10f, true);
			boostGuards.Add(g);
		}
		boostMenu.Visible = main.Visible = false;
		Notification.PostTicker("~y~Угон под заказ:~s~ машина отмечена на карте. 15 минут.", isImportant: true);
		return true;
	}

	private static void BoostTick()
	{
		if (boostClass < 0) return;
		Ped me = Game.Player.Character;
		if (boostCar == null || !boostCar.Exists() || boostCar.IsDead || Game.GameTime > boostEnd) { EndBoost(false, "контракт сорван"); return; }
		if (!boostEntered && me.IsInVehicle(boostCar))
		{
			boostEntered = true;
			if (ClassWanted[boostClass] > 0) Game.Player.WantedLevel = Math.Max(Game.Player.WantedLevel, ClassWanted[boostClass]);
			foreach (Ped g in boostGuards) if (g.Exists()) Function.Call(Hash.TASK_COMBAT_PED, g, me, 0, 16);
			if (!YardDrop(out boostDrop)) boostDrop = Node(boostCar.Position, 1200f, 2200f, out _);
			if (boostBlip != null && boostBlip.Exists()) boostBlip.ShowRoute = false;
			dropBlip = BlipReg.Make(boostDrop);
			dropBlip.Color = BlipColor.Yellow;
			dropBlip.Name = Yard() != null ? "Свалка: сдать угнанную машину" : "Заказчик";
			dropBlip.ShowRoute = true;
			Notification.PostTicker("~y~Угон:~s~ доставьте машину заказчику" + (ClassWanted[boostClass] > 0 ? " — сначала уйдите от полиции." : "."), isImportant: true);
		}
		if (boostEntered)
		{
			GTA.UI.Screen.ShowSubtitle("Угон: " + ((boostEnd - Game.GameTime) / 60000) + ":" + ((boostEnd - Game.GameTime) / 1000 % 60).ToString("00"), 100);
			if (boostCar.Position.DistanceTo(boostDrop) < (Yard() != null ? 25f : 8f) && boostCar.Speed < 2f)
			{
				if (Game.Player.WantedLevel > 0) { GTA.UI.Screen.ShowSubtitle("Уйдите от полиции — заказчик не берёт «горячую» машину", 200); return; }
				float hp = Math.Max(0.5f, Math.Min(1f, boostCar.BodyHealth / 1000f));
				long pay = (long)(ClassPay[boostClass] * hp);
				GssiLedger.Income("auto_shop", pay, "Угон под заказ, класс " + Classes[boostClass]);
				int cls = boostClass;
				bool onLift = ToLift(boostModel ?? "sultan", cls);
				EndBoost(true, "+$" + pay.ToString("N0"));
				if (onLift && boostCarGone != null) boostCarGone();
			}
		}
	}

	private static Action boostCarGone;

	private static void EndBoost(bool ok, string text)
	{
		Notification.PostTicker((ok ? "~g~Угон выполнен:~s~ " : "~r~Угон:~s~ ") + text, isImportant: true);
		if (boostBlip != null && boostBlip.Exists()) boostBlip.Delete();
		if (dropBlip != null && dropBlip.Exists()) dropBlip.Delete();
		foreach (Ped g in boostGuards) if (g.Exists()) g.MarkAsNoLongerNeeded();
		boostGuards.Clear();
		if (boostCar != null && boostCar.Exists())
		{
			if (ok && Game.Player.Character.IsInVehicle(boostCar)) Game.Player.Character.Task.LeaveVehicle();
			Vehicle gone = boostCar;
			boostCarGone = ok && Yard() != null ? (Action)(() => { boostCarGone = null; Script.Wait(1500); if (gone.Exists()) gone.Delete(); }) : null;
			boostCar.MarkAsNoLongerNeeded();
		}
		boostCar = null;
		boostClass = -1;
	}

	private static readonly (string name, WeaponHash w, int ammo, int price)[] DarkItems =
	{
		("Бронежилет (полная броня)", WeaponHash.Unarmed, 0, 5000),
		("Боевой пулемёт + 500 патронов", WeaponHash.CombatMG, 500, 25000),
		("Тяжёлая снайперская винтовка + 50", WeaponHash.HeavySniper, 50, 35000),
		("Гранатомёт RPG + 10 ракет", WeaponHash.RPG, 10, 45000),
		("Липкие бомбы ×10", WeaponHash.StickyBomb, 10, 20000),
		("Миниган + 1000 патронов", WeaponHash.Minigun, 1000, 90000)
	};
	private static Prop crate;
	private static Blip crateBlip;
	private static int crateItem = -1;

	private static void FillDark()
	{
		darkMenu.Clear();
		for (int i = 0; i < DarkItems.Length; i++)
		{
			int k = i;
			Item(darkMenu, DarkItems[i].name, "Оплата сейчас, посылку оставят в тайнике в 300–700 м от вас", () => Order(k), "$" + DarkItems[i].price.ToString("N0"), crateItem < 0);
			Item(darkMenu, "   сотрудник привезёт вам", "Сотрудник заберёт из тайника и привезёт прямо вам через ~2 мин", () =>
			{
				if (!Pay(DarkItems[k].price, "ceo_office", "Даркнет с курьером: " + DarkItems[k].name)) return;
				var it = DarkItems[k];
				CrewJobs.Send("ceo_office", "посылка: " + it.name, 0, 100, 2, Game.Player.Character.Position, () =>
				{
					Ped me = Game.Player.Character;
					if (it.w == WeaponHash.Unarmed) me.Armor = 100; else me.Weapons.Give(it.w, it.ammo, true, true);
				});
				darkMenu.Visible = main.Visible = false;
			}, "$" + (DarkItems[i].price + 2000).ToString("N0"));
		}
	}

	private static void Order(int k)
	{
		if (crateItem >= 0) return;
		if (!Pay(DarkItems[k].price, "ceo_office", "Даркнет: " + DarkItems[k].name)) return;
		Vector3 at = World.GetNextPositionOnSidewalk(Node(Game.Player.Character.Position, 300f, 700f, out _));
		Model m = new Model("prop_box_ammo04a");
		m.Request(3000);
		crate = World.CreateProp(m, at, true, true);
		m.MarkAsNoLongerNeeded();
		crateItem = k;
		crateBlip = BlipReg.Make(at);
		crateBlip.Sprite = BlipSprite.Package;
		crateBlip.Color = BlipColor.Green;
		crateBlip.Name = "Тайник: " + DarkItems[k].name;
		crateBlip.ShowRoute = true;
		darkMenu.Visible = main.Visible = false;
		Notification.PostTicker("~g~Даркнет:~s~ заказ оплачен, тайник отмечен на карте.", isImportant: true);
	}

	private static void DarkTick()
	{
		if (crateItem < 0) return;
		Ped me = Game.Player.Character;
		Vector3 p = crate != null && crate.Exists() ? crate.Position : (crateBlip != null && crateBlip.Exists() ? crateBlip.Position : me.Position);
		if (me.Position.DistanceTo(p) > 2.5f || me.IsInVehicle()) return;
		GssiHint.Frame("~INPUT_CONTEXT~ Забрать посылку");
		if (!Game.IsControlJustPressed(Control.Context)) return;
		var it = DarkItems[crateItem];
		if (it.w == WeaponHash.Unarmed) me.Armor = 100;
		else me.Weapons.Give(it.w, it.ammo, true, true);
		Notification.PostTicker("~g~Получено:~s~ " + it.name, isImportant: true);
		if (crate != null && crate.Exists()) crate.Delete();
		if (crateBlip != null && crateBlip.Exists()) crateBlip.Delete();
		crate = null;
		crateItem = -1;
	}

	private static readonly (string name, int type, int price)[] Kits =
	{
		("Двигатель (максимум)", 11, 40000),
		("Тормоза (максимум)", 12, 20000),
		("Коробка передач (максимум)", 13, 25000),
		("Подвеска (максимум)", 15, 15000),
		("Броня (максимум)", 16, 50000),
		("Турбонаддув", 18, 30000),
		("Всё сразу (скидка 15%)", -1, 153000)
	};
	private static int bennysAt;
	private static int bennysKit = -1;
	private static string bennysPlate;

	private static void FillBennys()
	{
		bennysMenu.Clear();
		Ped me = Game.Player.Character;
		Vehicle v = me.IsInVehicle() ? me.CurrentVehicle : null;
		if (v == null) { Item(bennysMenu, "Сядьте в машину", "Тюнинг ставится на машину, в которой вы сидите", () => { }, null, false); return; }
		for (int i = 0; i < Kits.Length; i++)
		{
			int k = i;
			Item(bennysMenu, Kits[i].name, "Механик Бенниз приедет примерно через минуту и поставит детали", () => OrderKit(k, v), "$" + Kits[i].price.ToString("N0"), bennysKit < 0);
		}
	}

	private static void OrderKit(int k, Vehicle v)
	{
		if (bennysKit >= 0 || v == null || !v.Exists()) return;
		if (!Pay(Kits[k].price, "auto_shop", "Бенниз: " + Kits[k].name)) return;
		bennysKit = k;
		bennysPlate = v.Mods.LicensePlate;
		bennysAt = Game.GameTime + 60000;
		bennysMenu.Visible = main.Visible = false;
		Notification.PostTicker("~b~Бенниз:~s~ заказ принят, механик будет через минуту. Оставайтесь в этой машине или рядом.", isImportant: true);
	}

	private static void BennysTick()
	{
		if (bennysKit < 0 || Game.GameTime < bennysAt) return;
		Ped me = Game.Player.Character;
		Vehicle v = me.IsInVehicle() ? me.CurrentVehicle : World.GetNearbyVehicles(me, 15f).FirstOrDefault(x => x.Mods.LicensePlate == bennysPlate);
		if (v == null || v.Mods.LicensePlate != bennysPlate) return;
		Function.Call(Hash.SET_VEHICLE_MOD_KIT, v, 0);
		foreach (var kit in Kits.Where((x, i) => bennysKit == Kits.Length - 1 ? x.type >= 0 : i == bennysKit))
		{
			if (kit.type == 18) Function.Call(Hash.TOGGLE_VEHICLE_MOD, v, 18, true);
			else
			{
				int n = Function.Call<int>(Hash.GET_NUM_VEHICLE_MODS, v, kit.type);
				if (n > 0) Function.Call(Hash.SET_VEHICLE_MOD, v, kit.type, n - 1, false);
			}
		}
		Notification.PostTicker("~b~Бенниз:~s~ механик приехал и поставил: " + Kits[bennysKit].name, isImportant: true);
		bennysKit = -1;
	}

	private static readonly string[] Names = { "Алекс", "Марко", "Джей", "Рико", "Тони", "Ника", "Сэм", "Лео", "Дэнни", "Вик", "Мия", "Рэй" };
	private const int MaxStaff = 4;
	private const int HirePrice = 10000;

	private static List<(string name, int rank)> Staff(PlayerState s, string bizId)
	{
		var list = new List<(string, int)>();
		if (!s.Data.TryGetValue("staff." + bizId, out string v) || string.IsNullOrEmpty(v)) return list;
		foreach (string e in v.Split(';'))
		{
			string[] p = e.Split(':');
			if (p.Length == 2 && int.TryParse(p[1], out int r)) list.Add((p[0], r));
		}
		return list;
	}

	private static void SetStaff(PlayerState s, string bizId, List<(string name, int rank)> l)
	{
		if (l.Count == 0) s.Data.Remove("staff." + bizId);
		else s.Data["staff." + bizId] = string.Join(";", l.Select(x => x.name + ":" + x.rank));
	}

	internal static int StaffBonus(PlayerState s, BusinessState b) => b == null ? 0 : Math.Min(20, Staff(s, b.Id).Sum(x => x.rank) * 3);

	private static string Rank(int r) => r == 1 ? "работник" : (r == 2 ? "старший" : "управляющий");

	private static void FillStaff()
	{
		staffMenu.Clear();
		if (biz == null) return;
		var l = Staff(st, biz.Id);
		Item(staffMenu, "Сотрудников: " + l.Count + "/" + MaxStaff + " · бонус +" + StaffBonus(st, biz) + "%", "Зарплата каждые 48 минут: $1 000 за ранг. Сотрудники повышают качество товара и процент отмывания.", () => { }, null, false);
		Item(staffMenu, "Нанять сотрудника", "Новый работник (ранг 1)", () =>
		{
			var cur = Staff(st, biz.Id);
			if (cur.Count >= MaxStaff || !Pay(HirePrice, GssiLedger.KeyOf(biz), "Найм сотрудника")) return;
			cur.Add((Names[rnd.Next(Names.Length)], 1));
			SetStaff(st, biz.Id, cur); save?.Invoke(); FillStaff();
		}, "$" + HirePrice.ToString("N0"), l.Count < MaxStaff);
		for (int i = 0; i < l.Count; i++)
		{
			int k = i;
			var e = l[i];
			Item(staffMenu, e.name + " — " + Rank(e.rank), "Повысить ($5 000) — выберите; уволить — пункт ниже", () =>
			{
				var cur = Staff(st, biz.Id);
				if (k >= cur.Count || cur[k].rank >= 3 || !Pay(5000, GssiLedger.KeyOf(biz), "Повышение сотрудника")) return;
				cur[k] = (cur[k].name, cur[k].rank + 1);
				SetStaff(st, biz.Id, cur); save?.Invoke(); FillStaff();
			}, e.rank < 3 ? "повысить $5 000" : "макс.");
			Item(staffMenu, "   уволить " + e.name, "", () =>
			{
				var cur = Staff(st, biz.Id);
				if (k < cur.Count) cur.RemoveAt(k);
				SetStaff(st, biz.Id, cur); save?.Invoke(); FillStaff();
			});
		}
	}

	private static long wageMinute;

	private static void StaffWages()
	{
		long now = DateTime.UtcNow.Ticks / TimeSpan.TicksPerMinute;
		if (wageMinute == 0) { wageMinute = now; return; }
		if (now - wageMinute < 48) return;
		wageMinute = now;
		foreach (BusinessState b in st.Businesses.Values.Where(x => x.Owned))
		{
			var l = Staff(st, b.Id);
			if (l.Count == 0) continue;
			long wage = l.Sum(x => x.rank) * 1000L;
			if (BusinessBank.CanSpend(GssiLedger.KeyOf(b), wage)) { GssiLedger.Expense(b, wage, "Зарплата сотрудникам"); }
			else { SetStaff(st, b.Id, new List<(string, int)>()); GssiNotify.Job("Сотрудники · " + GangLink.GssiName(b.Category), "ушли — нечем платить зарплату"); }
		}
		save?.Invoke();
	}

	private static Vector3 Node(Vector3 from, float min, float max, out float heading)
	{
		heading = 0f;
		for (int i = 0; i < 20; i++)
		{
			double a = rnd.NextDouble() * Math.PI * 2;
			float d = min + (float)rnd.NextDouble() * (max - min);
			Vector3 p = new Vector3(from.X + (float)Math.Cos(a) * d, from.Y + (float)Math.Sin(a) * d, from.Z);
			OutputArgument op = new OutputArgument(), oh = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, p.X, p.Y, p.Z, op, oh, 1, 3f, 0f))
			{
				Vector3 n = op.GetResult<Vector3>();
				float dd = n.DistanceTo(from);
				if (dd >= min * 0.7f && dd <= max * 1.3f) { heading = oh.GetResult<float>(); return n + new Vector3(0f, 0f, 0.5f); }
			}
		}
		return from + new Vector3(min, 0f, 0f);
	}

	internal static void Cleanup()
	{
		if (boostClass >= 0) EndBoost(false, "отменено");
		if (crate != null && crate.Exists()) crate.Delete();
		if (crateBlip != null && crateBlip.Exists()) crateBlip.Delete();
	}
}
