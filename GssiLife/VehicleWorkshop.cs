using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using Keys = System.Windows.Forms.Keys;

namespace GssiLife;

internal static class VehicleWorkshop
{
	private enum Cat
	{
		Weapons,
		Mines,
		Bombs,
		Counter,
		Armour,
		Ram,
		Perf,
		Body,
		Interior,
		Wheels,
		Livery,
		Imani,
		Count
	}

	private enum CamKind { Default, Front, Rear, Side, Wheel, Engine, Exhaust, Top, Interior }

	private static readonly string[] SlotNames = new string[50]
	{
		"Спойлер", "Передний бампер", "Задний бампер", "Пороги", "Выхлоп", "Рама", "Решётка радиатора", "Капот", "Крыло", "Правое крыло",
		"Крыша", "Двигатель", "Тормоза", "Коробка передач", "Сигнал", "Подвеска", "Броня", "Закись азота", "Турбонаддув", "Сабвуфер",
		"Дым шин", "Гидравлика", "Ксенон", "Колёса", "Задние колёса", "Номерная рамка", "Именной номер", "Отделка салона", "Украшения", "Приборная панель",
		"Циферблаты", "Динамики в дверях", "Сиденья", "Руль", "Рычаг КПП", "Таблички", "Аудиосистема", "Багажник", "Гидравлика", "Блок двигателя",
		"Воздушный фильтр", "Стойки", "Накладки арок", "Антенны", "Отделка кузова", "Бак", "Стёкла", "Двери", "Ливрея", "Световая панель"
	};

	private static readonly Dictionary<string, KeyValuePair<string, Cat>> Labels = new Dictionary<string, KeyValuePair<string, Cat>>(StringComparer.OrdinalIgnoreCase)
	{
		{ "TOP_PWEAPON", new KeyValuePair<string, Cat>("Основное оружие", Cat.Weapons) },
		{ "TOP_SWEAPON", new KeyValuePair<string, Cat>("Дополнительное оружие", Cat.Weapons) },
		{ "TOP_WEAPONS", new KeyValuePair<string, Cat>("Оружие", Cat.Weapons) },
		{ "TOP_TURRET_B", new KeyValuePair<string, Cat>("Турель", Cat.Weapons) },
		{ "TOP_MINE", new KeyValuePair<string, Cat>("Мины", Cat.Mines) },
		{ "TOP_PBOMBS", new KeyValuePair<string, Cat>("Бомбы", Cat.Bombs) },
		{ "TOP_COUNTERM", new KeyValuePair<string, Cat>("Контрмеры", Cat.Counter) },
		{ "TOP_WARMOR", new KeyValuePair<string, Cat>("Броня оружия", Cat.Armour) },
		{ "TOP_ARM_PLAT", new KeyValuePair<string, Cat>("Бронеплиты", Cat.Armour) },
		{ "TOP_BPLATING", new KeyValuePair<string, Cat>("Бронирование корпуса", Cat.Armour) },
		{ "TOP_UPLATING", new KeyValuePair<string, Cat>("Бронирование днища", Cat.Armour) },
		{ "TOP_PLAT", new KeyValuePair<string, Cat>("Бронеплиты", Cat.Armour) },
		{ "TOP_PLAT_M", new KeyValuePair<string, Cat>("Бронеплиты (доп.)", Cat.Armour) },
		{ "TOP_SHIELD", new KeyValuePair<string, Cat>("Щит", Cat.Armour) },
		{ "TOP_SPIKE", new KeyValuePair<string, Cat>("Шипы", Cat.Ram) },
		{ "TOP_BULL", new KeyValuePair<string, Cat>("Кенгурятник", Cat.Ram) },
		{ "TOP_PUSH", new KeyValuePair<string, Cat>("Таран", Cat.Ram) },
		{ "TOP_AVEN_TECH", new KeyValuePair<string, Cat>("Технологии Avenger", Cat.Perf) },
		{ "TOP_IMANI_TECH", new KeyValuePair<string, Cat>("Технологии Имани", Cat.Perf) },
		{ "TOP_HSWTURBO", new KeyValuePair<string, Cat>("Турбо HSW", Cat.Perf) },
		{ "TOP_HSWUPGRADE", new KeyValuePair<string, Cat>("Улучшение HSW", Cat.Perf) },
		{ "TOP_INTERCOOL", new KeyValuePair<string, Cat>("Интеркулер", Cat.Perf) },
		{ "TOP_THRUST", new KeyValuePair<string, Cat>("Ускорители", Cat.Perf) },
		{ "TOP_JUMP", new KeyValuePair<string, Cat>("Прыжок", Cat.Perf) },
		{ "TOP_SEARCHLIGHT", new KeyValuePair<string, Cat>("Прожектор", Cat.Body) },
		{ "TOP_PROPELLER", new KeyValuePair<string, Cat>("Винты", Cat.Body) },
		{ "TOP_TAILFIN", new KeyValuePair<string, Cat>("Хвостовое оперение", Cat.Body) },
		{ "TOP_BLADES", new KeyValuePair<string, Cat>("Лопасти", Cat.Body) },
		{ "TOP_ROOF", new KeyValuePair<string, Cat>("Крыша", Cat.Body) },
		{ "TOP_BONNET", new KeyValuePair<string, Cat>("Капот", Cat.Body) },
		{ "TOP_BUMF", new KeyValuePair<string, Cat>("Передний бампер", Cat.Body) },
		{ "TOP_BUMR", new KeyValuePair<string, Cat>("Задний бампер", Cat.Body) },
		{ "TOP_ROLLBAR", new KeyValuePair<string, Cat>("Дуга безопасности", Cat.Body) },
		{ "TOP_CAGE", new KeyValuePair<string, Cat>("Каркас", Cat.Body) },
		{ "TOP_SNORKEL", new KeyValuePair<string, Cat>("Шноркель", Cat.Body) },
		{ "TOP_ROOFRAIL", new KeyValuePair<string, Cat>("Рейлинги", Cat.Body) },
		{ "TOP_SPARE", new KeyValuePair<string, Cat>("Запаска", Cat.Body) },
		{ "TOP_WINP", new KeyValuePair<string, Cat>("Защита окон", Cat.Body) },
		{ "TOP_WINDSH", new KeyValuePair<string, Cat>("Лобовое стекло", Cat.Body) },
		{ "TOP_MUD", new KeyValuePair<string, Cat>("Брызговики", Cat.Body) },
		{ "TOP_SEAT", new KeyValuePair<string, Cat>("Сиденья", Cat.Interior) },
		{ "TOP_TRUNK", new KeyValuePair<string, Cat>("Багажник", Cat.Interior) },
		{ "TOP_ENGINE", new KeyValuePair<string, Cat>("Блок двигателя", Cat.Interior) }
	};

	private static readonly Regex RxWeapons = new Regex(@"(gun|cannon|missile|rocket|turret|flamethrower|minigun|laser|weapon|\bmg\b|пулем|пулём|пушк|ракет|турел|огнем|огнём|орудие|оружие|лазер)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
	private static readonly Regex RxMines = new Regex(@"(\bmines?\b|\bмин[аыу]?\b|\bмины\b)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
	private static readonly Regex RxBombs = new Regex(@"(bomb|бомб)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
	private static readonly Regex RxCounter = new Regex(@"(chaff|flare|countermeasure|smoke screen|контрмер|дипол|ловушк|дымов)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
	private static readonly Regex RxArmour = new Regex(@"(armou?r|plating|бронир|бронеп|\bброня)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
	private static readonly Regex RxRam = new Regex(@"(\bram\b|ramp|spike|таран|шип|кенгурят|трамплин)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

	private static readonly (int Id, string Name)[] PalClassic = new (int, string)[]
	{
		(0, "Чёрный"), (1, "Графитовый"), (2, "Чёрная сталь"), (3, "Тёмное серебро"), (4, "Серебристый"), (5, "Голубовато-серебристый"),
		(6, "Литая сталь"), (7, "Серебро тени"), (11, "Антрацит"), (27, "Красный"), (28, "Торино красный"), (29, "Формула красный"),
		(30, "Огненно-красный"), (31, "Красная грация"), (32, "Гранатовый"), (33, "Закатно-красный"), (34, "Каберне красный"),
		(35, "Конфетно-красный"), (36, "Оранжевый рассвет"), (37, "Классическое золото"), (38, "Оранжевый"), (49, "Тёмно-зелёный"),
		(50, "Гоночный зелёный"), (51, "Морской зелёный"), (52, "Оливковый"), (53, "Ярко-зелёный"), (54, "Бензиновый зелёный"),
		(61, "Галактический синий"), (62, "Тёмно-синий"), (63, "Саксонский синий"), (64, "Синий"), (65, "Синий моряк"),
		(66, "Синий гавани"), (67, "Бриллиантовый синий"), (68, "Синий прибой"), (69, "Морской синий"), (70, "Ультрасиний"),
		(88, "Жёлтый такси"), (89, "Гоночный жёлтый"), (90, "Бронза"), (91, "Жёлтая птица"), (92, "Лайм"), (94, "Шампань"),
		(95, "Бежевый пуэбло"), (96, "Тёмная слоновая кость"), (97, "Шоколадный"), (98, "Золотисто-коричневый"),
		(99, "Светло-коричневый"), (101, "Коричневый мох"), (104, "Тёмный бук"), (106, "Пляжный песок"), (108, "Кремовый"),
		(111, "Ледяной белый"), (112, "Морозный белый"), (135, "Ярко-розовый"), (136, "Лососёвый"), (137, "Розовый"),
		(141, "Полуночный синий"), (142, "Полуночный фиолетовый"), (145, "Ярко-фиолетовый"), (146, "Тёмно-фиолетовый")
	};

	private static readonly (int Id, string Name)[] PalMatte = new (int, string)[]
	{
		(12, "Матовый чёрный"), (13, "Матовый серый"), (14, "Матовый светло-серый"), (39, "Матовый красный"), (40, "Матовый тёмно-красный"),
		(41, "Матовый оранжевый"), (42, "Матовый жёлтый"), (55, "Матовый лайм"), (82, "Матовый тёмно-синий"), (83, "Матовый синий"),
		(84, "Матовый полуночный синий"), (128, "Матовый зелёный"), (129, "Матовый коричневый"), (148, "Матовый фиолетовый"),
		(149, "Матовый тёмно-фиолетовый"), (151, "Матовый лесной зелёный"), (153, "Матовый пустынный коричневый"),
		(154, "Матовый пустынный песок"), (155, "Матовая листва")
	};

	private static readonly (int Id, string Name)[] PalMetal = new (int, string)[]
	{
		(117, "Шлифованная сталь"), (118, "Шлифованная чёрная сталь"), (119, "Шлифованный алюминий"), (120, "Хром"),
		(158, "Чистое золото"), (159, "Шлифованное золото")
	};

	private static readonly string[] WheelTypeNames = new string[13]
	{
		"Спорт", "Масл-кар", "Лоурайдер", "SUV", "Бездорожье", "Тюнер", "Мотоциклы", "Экзотика", "Benny's Original", "Benny's Bespoke", "Open Wheel", "Уличные", "Трековые"
	};

	private static readonly (string Name, int R, int G, int B)[] NeonColors = new (string, int, int, int)[]
	{
		("Белый", 222, 222, 255), ("Синий", 2, 21, 255), ("Электрик", 3, 83, 255), ("Мята", 0, 255, 140), ("Лайм", 94, 255, 1),
		("Жёлтый", 255, 255, 0), ("Золотой", 255, 150, 0), ("Оранжевый", 255, 62, 0), ("Красный", 255, 1, 1), ("Розовый", 255, 50, 100),
		("Ярко-розовый", 255, 5, 190), ("Фиолетовый", 35, 1, 255), ("Ультрафиолет", 15, 3, 255)
	};

	private sealed class Slot
	{
		internal int Type;
		internal string Name;
		internal Cat Cat;
		internal int Count;
		internal string[] ModNames;
	}

	private sealed class State
	{
		internal int[] Mods = new int[50];
		internal int WheelType, Prim, Sec, Pearl, Rim, Tint, Livery;
		internal bool Turbo, Xenon, NeonL, NeonR, NeonF, NeonB;
		internal System.Drawing.Color NeonColor;
	}

	private sealed class Row
	{
		internal string Text;
		internal string Desc;
		internal long Price = -1;
		internal Func<string> RightFn;
		internal Func<bool> Installed;
		internal Action Hover;
		internal Action Enter;
		internal Func<Page> Child;
		internal CamKind? Cam;
	}

	private sealed class Page
	{
		internal string Title;
		internal List<Row> Rows = new List<Row>();
		internal int Sel;
		internal int Top;
		internal CamKind Cam = CamKind.Default;
		internal Page Parent;
	}

	private sealed class Sec
	{
		internal string Key, Name, Desc;
		internal CamKind Cam;
		internal Sec(string k, string n, string d, CamKind c) { Key = k; Name = n; Desc = d; Cam = c; }
	}

	private static readonly Sec[] Secs = new Sec[]
	{
		new Sec("imani", "Технологии Имани", "Доработки Имани (как в онлайне): блок дистанционного управления или глушилка ракет с наведением — ставится одно из двух.", CamKind.Default),
		new Sec("weap", "Вооружение", "Пулемёты, пушки, ракеты, мины, бомбы, контрмеры, таран.", CamKind.Front),
		new Sec("armor", "Броня", "Бронирование машины.", CamKind.Side),
		new Sec("brake", "Тормоза", "Тормозная система.", CamKind.Wheel),
		new Sec("bump", "Бампера", "Передний и задний бампера.", CamKind.Front),
		new Sec("engine", "Двигатель", "Двигатель и моторный отсек.", CamKind.Engine),
		new Sec("exh", "Выхлоп", "Выхлопная система.", CamKind.Exhaust),
		new Sec("hood", "Капот", "Капоты.", CamKind.Front),
		new Sec("lights", "Подсветка", "Ксеноновые фары и неон.", CamKind.Front),
		new Sec("plate", "Номера", "Номерные рамки и именные номера.", CamKind.Rear),
		new Sec("paint", "Покраска", "Основной и дополнительный цвет, перламутр, цвет дисков.", CamKind.Default),
		new Sec("cage", "Защитная рама", "Каркас безопасности.", CamKind.Top),
		new Sec("susp", "Подвеска", "Подвеска.", CamKind.Side),
		new Sec("skirt", "Пороги", "Боковые пороги.", CamKind.Side),
		new Sec("spoil", "Спойлер", "Спойлеры.", CamKind.Rear),
		new Sec("trans", "Трансмиссия", "Коробка передач.", CamKind.Engine),
		new Sec("turbo", "Турбо", "Турбонаддув.", CamKind.Engine),
		new Sec("wheels", "Колёса", "Тип колёс, диски, цвет дисков.", CamKind.Wheel),
		new Sec("tint", "Окна", "Тонировка стёкол.", CamKind.Side),
		new Sec("livery", "Ливреи", "Ливреи и раскраска.", CamKind.Side),
		new Sec("perf", "Дополнительно", "Прочие улучшения.", CamKind.Default),
		new Sec("horn", "Сигнал", "Звуковой сигнал.", CamKind.Front),
		new Sec("body", "Кузов", "Крылья, крыша, решётка, прочие детали кузова.", CamKind.Side),
		new Sec("int", "Салон", "Салон и детали.", CamKind.Interior)
	};

	private static Vehicle car;
	private static Func<Vehicle, bool> commitFn;
	private static Action closedFn;
	private static string place;
	private static string ledger = "other";
	private static readonly List<Slot> slots = new List<Slot>();
	private static State baseline;
	private static Page root, cur;
	private static bool active;
	private static bool frozeByUs;
	private static bool agencyTech;
	private static int openedAt;
	private static int boughtCount;
	private static int blockPauseUntil;
	private static bool hoodOpen;
	private static Item imaniRef;

	private sealed class Item { }

	private static Camera cam;
	private static Vector3 camPos, camLook;
	private static CamKind camKind = CamKind.Default;
	private static float dimW = 2f, dimL = 4.5f, dimH = 1.5f;

	private static float lastMx, lastMy;
	private const int MaxVisible = 10;

	private static string bannerDict, bannerName;
	private static int bannerTry;
	private static int bannerSince;
	private static readonly string[] BannerDicts = new string[] { "shopui_title_carmod", "shopui_title_ie_modgarage", "shopui_title_supermod" };

	internal static bool Visible => active;

	internal static bool ManagesVehicle(Vehicle v)
	{
		return active && car != null && v != null && car == v;
	}

	internal static bool HasSpecialMods(Vehicle v)
	{
		if (v == null || !v.Exists()) return false;
		try
		{
			v.Mods.InstallModKit();
			for (int t = 0; t < 50; t++)
			{
				if (t >= 17 && t <= 22) continue;
				int n = Function.Call<int>(Hash.GET_NUM_VEHICLE_MODS, v.Handle, t);
				if (n <= 0) continue;
				Slot s = Describe(v, t, n);
				if (s.Cat <= Cat.Ram && t != 16) return true;
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("workshop: special check " + ex.Message);
		}
		return false;
	}

	internal static void Open(Vehicle v, string title, Func<Vehicle, bool> commit = null, Action closed = null, string ledgerCategory = null, bool agency = false)
	{
		if (v == null || !v.Exists() || v.IsDead)
		{
			return;
		}
		if (active)
		{
			if (car == v) return;
			Finish();
		}
		car = v;
		commitFn = commit;
		closedFn = closed;
		place = string.IsNullOrEmpty(title) ? "Мастерская" : title;
		ledger = string.IsNullOrEmpty(ledgerCategory) ? "other" : ledgerCategory;
		agencyTech = agency;
		boughtCount = 0;
		hoodOpen = false;
		try
		{
			v.Mods.InstallModKit();
		}
		catch
		{
		}
		Scan(v);
		baseline = Capture();
		frozeByUs = !v.IsPositionFrozen && !v.IsInAir;
		if (frozeByUs) v.IsPositionFrozen = true;
		v.IsEngineRunning = true;
		BuildRoot();
		active = true;
		openedAt = Game.GameTime;
		lastMx = lastMy = -1f;
		bannerTry = 0;
		bannerDict = null;
		bannerSince = Game.GameTime;
		CameraOn();
		GssiLog.Write("workshop: открыл '" + place + "' model=" + v.Model.Hash + " слотов=" + slots.Count);
	}

	internal static void EnsureDrivable(Vehicle v, string who)
	{
		if (v == null || !v.Exists() || v.IsDead || (active && car == v)) return;
		try
		{
			string fixedWhat = "";
			if (v.IsPositionFrozen)
			{
				v.IsPositionFrozen = false;
				fixedWhat += " frozen";
			}
			if (!v.IsDriveable)
			{
				v.IsDriveable = true;
				fixedWhat += " undriveable";
			}
			if (v.EngineHealth <= 0f)
			{
				v.EngineHealth = 300f;
				fixedWhat += " engine";
			}
			if (fixedWhat.Length > 0)
			{
				v.IsEngineRunning = true;
				GssiLog.Write("vworkshop: " + who + " vehicle made drivable:" + fixedWhat);
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("vworkshop: ensure drivable " + ex.Message);
		}
	}

	internal static void Close()
	{
		if (active) Finish();
	}

	private static void Scan(Vehicle v)
	{
		slots.Clear();
		for (int t = 0; t < 50; t++)
		{
			if (t >= 17 && t <= 22) continue;
			int n;
			try
			{
				n = Function.Call<int>(Hash.GET_NUM_VEHICLE_MODS, v.Handle, t);
			}
			catch
			{
				continue;
			}
			if (n <= 0) continue;
			Slot s;
			if (t == ImaniTech.ModSlot && ImaniTech.IsImaniModel(v.Model.Hash))
			{

				if (!agencyTech) continue;
				s = new Slot { Type = t, Count = Math.Min(n, 2), Cat = Cat.Imani, Name = "Технологии Имани" };
				s.ModNames = new string[s.Count];
				for (int j = 0; j < s.Count; j++) s.ModNames[j] = ImaniTech.ModName(j);
			}
			else
			{
				s = Describe(v, t, n);
			}
			slots.Add(s);
		}
	}

	private static Slot Describe(Vehicle v, int t, int n)
	{
		Slot s = new Slot { Type = t, Count = n, ModNames = new string[n] };
		string label = null;
		try
		{
			label = Function.Call<string>(Hash.GET_MOD_SLOT_NAME, v.Handle, t);
		}
		catch
		{
		}
		string name = null;
		Cat cat = DefaultCat(t);
		bool known = false;
		if (!string.IsNullOrEmpty(label) && Labels.TryGetValue(label, out KeyValuePair<string, Cat> kv))
		{
			name = kv.Key;
			cat = kv.Value;
			known = true;
		}
		else if (!string.IsNullOrEmpty(label) && Function.Call<bool>(Hash.DOES_TEXT_LABEL_EXIST, label))
		{
			string txt = Game.GetLocalizedString(label);
			if (!string.IsNullOrEmpty(txt) && txt != "NULL") name = txt;
		}
		if (string.IsNullOrEmpty(name)) name = t < SlotNames.Length ? SlotNames[t] : ("Слот " + t);
		string sample = (label ?? "") + " " + name;
		for (int j = 0; j < n; j++)
		{
			string mn = null;
			try
			{
				string ml = Function.Call<string>(Hash.GET_MOD_TEXT_LABEL, v.Handle, t, j);
				if (!string.IsNullOrEmpty(ml))
				{
					mn = Game.GetLocalizedString(ml);
				}
			}
			catch
			{
			}
			if (string.IsNullOrEmpty(mn) || mn == "NULL") mn = "Вариант " + (j + 1);
			s.ModNames[j] = mn;
			if (j < 6) sample += " " + mn;
		}
		if (!known && t != 11 && t != 12 && t != 13 && t != 15 && t != 23 && t != 24 && t != 48)
		{

			if (RxBombs.IsMatch(sample)) cat = Cat.Bombs;
			else if (RxCounter.IsMatch(sample)) cat = Cat.Counter;
			else if (RxMines.IsMatch(sample)) cat = Cat.Mines;
			else if (RxWeapons.IsMatch(sample)) cat = Cat.Weapons;
			else if (RxArmour.IsMatch(sample)) cat = Cat.Armour;
			else if (RxRam.IsMatch(sample)) cat = Cat.Ram;
		}
		s.Name = name;
		s.Cat = cat;
		return s;
	}

	private static Cat DefaultCat(int t)
	{
		switch (t)
		{
		case 11:
		case 12:
		case 13:
		case 15:
			return Cat.Perf;
		case 16:
			return Cat.Armour;
		case 23:
		case 24:
			return Cat.Wheels;
		case 48:
			return Cat.Livery;
		case 14:
		case 25:
		case 26:
		case 27:
		case 28:
		case 29:
		case 30:
		case 31:
		case 32:
		case 33:
		case 34:
		case 35:
		case 36:
		case 37:
		case 38:
		case 39:
		case 40:
		case 41:
			return Cat.Interior;
		default:
			return Cat.Body;
		}
	}

	private static string SecOf(Slot s)
	{
		switch (s.Cat)
		{
		case Cat.Imani: return "imani";
		case Cat.Weapons:
		case Cat.Mines:
		case Cat.Bombs:
		case Cat.Counter:
		case Cat.Ram: return "weap";
		case Cat.Armour: return "armor";
		case Cat.Wheels: return null;
		}
		switch (s.Type)
		{
		case 12: return "brake";
		case 1:
		case 2: return "bump";
		case 11:
		case 39:
		case 40:
		case 41: return "engine";
		case 4: return "exh";
		case 7: return "hood";
		case 25:
		case 26: return "plate";
		case 5: return "cage";
		case 15: return "susp";
		case 3: return "skirt";
		case 0: return "spoil";
		case 13: return "trans";
		case 48: return "livery";
		case 14: return "horn";
		}
		if (s.Cat == Cat.Perf) return "perf";
		if (s.Cat == Cat.Interior) return "int";
		return "body";
	}

	private static CamKind CamOfSlot(Slot s)
	{
		switch (s.Cat)
		{
		case Cat.Weapons:
		case Cat.Ram: return CamKind.Front;
		case Cat.Mines:
		case Cat.Bombs:
		case Cat.Counter: return CamKind.Rear;
		case Cat.Imani: return CamKind.Default;
		}
		switch (s.Type)
		{
		case 0: return CamKind.Rear;
		case 1:
		case 6:
		case 7:
		case 14: return CamKind.Front;
		case 2:
		case 25:
		case 26:
		case 43: return CamKind.Rear;
		case 4: return CamKind.Exhaust;
		case 5:
		case 10: return CamKind.Top;
		case 11:
		case 13:
		case 39:
		case 40:
		case 41: return CamKind.Engine;
		case 12:
		case 42: return CamKind.Wheel;
		}
		if (s.Cat == Cat.Interior) return CamKind.Interior;
		return CamKind.Side;
	}

	private static long Price(Slot s, int j)
	{
		if (j < 0) return 0L;
		switch (s.Type)
		{
		case 11:
			return (new long[5] { 9000L, 12500L, 18000L, 33500L, 40000L })[Math.Min(j, 4)];
		case 12:
			return (new long[4] { 20000L, 27000L, 35000L, 42000L })[Math.Min(j, 3)];
		case 13:
			return (new long[4] { 29500L, 32500L, 40000L, 45000L })[Math.Min(j, 3)];
		case 15:
			return (new long[5] { 1000L, 2000L, 3400L, 4400L, 5500L })[Math.Min(j, 4)];
		case 16:
			return (new long[5] { 7500L, 12500L, 20000L, 27500L, 35000L })[Math.Min(j, 4)];
		}
		switch (s.Cat)
		{
		case Cat.Imani:
			return ImaniTech.Price(j);
		case Cat.Weapons:
			return 95000L + 40000L * j;
		case Cat.Mines:
			return (new long[6] { 40000L, 45000L, 50000L, 40000L, 45000L, 55000L })[Math.Min(j, 5)];
		case Cat.Bombs:
			return 60000L + 15000L * j;
		case Cat.Counter:
			return 55000L + 20000L * j;
		case Cat.Armour:
			return 25000L + 15000L * j;
		case Cat.Ram:
			return 35000L + 10000L * j;
		case Cat.Wheels:
			return 4000L + 500L * j;
		case Cat.Livery:
			return 5000L + 1000L * j;
		default:
			return 1500L + 750L * j;
		}
	}

	private static State Capture()
	{
		State st = new State();
		for (int t = 0; t < 50; t++)
		{
			st.Mods[t] = (t >= 17 && t <= 22) ? -1 : Function.Call<int>(Hash.GET_VEHICLE_MOD, car.Handle, t);
		}
		st.WheelType = (int)car.Mods.WheelType;
		st.Prim = (int)car.Mods.PrimaryColor;
		st.Sec = (int)car.Mods.SecondaryColor;
		st.Pearl = (int)car.Mods.PearlescentColor;
		st.Rim = (int)car.Mods.RimColor;
		st.Tint = (int)car.Mods.WindowTint;
		st.Livery = Function.Call<int>(Hash.GET_VEHICLE_LIVERY, car.Handle);
		st.Turbo = car.Mods[VehicleToggleModType.Turbo].IsInstalled;
		st.Xenon = car.Mods[VehicleToggleModType.XenonHeadlights].IsInstalled;
		st.NeonL = car.Mods.IsNeonLightsOn(VehicleNeonLight.Left);
		st.NeonR = car.Mods.IsNeonLightsOn(VehicleNeonLight.Right);
		st.NeonF = car.Mods.IsNeonLightsOn(VehicleNeonLight.Front);
		st.NeonB = car.Mods.IsNeonLightsOn(VehicleNeonLight.Back);
		st.NeonColor = car.Mods.NeonLightsColor;
		return st;
	}

	private static void Restore()
	{
		if (car == null || !car.Exists() || baseline == null) return;
		try
		{
			State b = baseline;
			if ((int)car.Mods.WheelType != b.WheelType) car.Mods.WheelType = (VehicleWheelType)b.WheelType;
			foreach (Slot s in slots)
			{
				if (Function.Call<int>(Hash.GET_VEHICLE_MOD, car.Handle, s.Type) != b.Mods[s.Type]) PreviewMod(s.Type, b.Mods[s.Type]);
			}
			if ((int)car.Mods.PrimaryColor != b.Prim) car.Mods.PrimaryColor = (VehicleColor)b.Prim;
			if ((int)car.Mods.SecondaryColor != b.Sec) car.Mods.SecondaryColor = (VehicleColor)b.Sec;
			if ((int)car.Mods.PearlescentColor != b.Pearl) car.Mods.PearlescentColor = (VehicleColor)b.Pearl;
			if ((int)car.Mods.RimColor != b.Rim) car.Mods.RimColor = (VehicleColor)b.Rim;
			if ((int)car.Mods.WindowTint != b.Tint) car.Mods.WindowTint = (VehicleWindowTint)b.Tint;
			if (b.Livery >= 0 && Function.Call<int>(Hash.GET_VEHICLE_LIVERY, car.Handle) != b.Livery) Function.Call(Hash.SET_VEHICLE_LIVERY, car.Handle, b.Livery);
			if (car.Mods[VehicleToggleModType.Turbo].IsInstalled != b.Turbo) car.Mods[VehicleToggleModType.Turbo].IsInstalled = b.Turbo;
			if (car.Mods[VehicleToggleModType.XenonHeadlights].IsInstalled != b.Xenon) car.Mods[VehicleToggleModType.XenonHeadlights].IsInstalled = b.Xenon;
			car.Mods.SetNeonLightsOn(VehicleNeonLight.Left, b.NeonL);
			car.Mods.SetNeonLightsOn(VehicleNeonLight.Right, b.NeonR);
			car.Mods.SetNeonLightsOn(VehicleNeonLight.Front, b.NeonF);
			car.Mods.SetNeonLightsOn(VehicleNeonLight.Back, b.NeonB);
			if (car.Mods.NeonLightsColor != b.NeonColor) car.Mods.NeonLightsColor = b.NeonColor;
		}
		catch (Exception ex)
		{
			GssiLog.Write("workshop: restore " + ex.Message);
		}
	}

	private static void PreviewMod(int type, int idx)
	{
		if (car == null || !car.Exists()) return;
		if (idx < 0) Function.Call(Hash.REMOVE_VEHICLE_MOD, car.Handle, type);
		else Function.Call(Hash.SET_VEHICLE_MOD, car.Handle, type, idx, false);
	}

	private static string SafeName(Vehicle v)
	{
		try
		{
			return v.LocalizedName;
		}
		catch
		{
			return "машина";
		}
	}

	private static bool IsRoadVehicle(Vehicle v)
	{
		if (v == null || !v.Exists()) return false;
		int h = v.Model.Hash;
		return Function.Call<bool>(Hash.IS_THIS_MODEL_A_CAR, h) || Function.Call<bool>(Hash.IS_THIS_MODEL_A_BIKE, h) || Function.Call<bool>(Hash.IS_THIS_MODEL_A_QUADBIKE, h);
	}

	private static bool IsBike()
	{
		int h = car.Model.Hash;
		return Function.Call<bool>(Hash.IS_THIS_MODEL_A_BIKE, h);
	}

	private static bool Damaged(Vehicle v)
	{
		if (v == null || !v.Exists()) return false;
		try
		{
			return v.BodyHealth < 999f || v.EngineHealth < 999f || v.PetrolTankHealth < 999f;
		}
		catch
		{
			return true;
		}
	}

	private static bool Commit()
	{
		if (commitFn == null) return true;
		try
		{
			return commitFn(car);
		}
		catch (Exception ex)
		{
			GssiLog.Write("workshop: commit " + ex.Message);
			return false;
		}
	}

	private static void Snd(string name, string set)
	{
		try
		{
			Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, name, set, true);
		}
		catch
		{
		}
	}

	private static void SndError() { Snd("ERROR", "HUD_FRONTEND_DEFAULT_SOUNDSET"); }

	private static bool Purchase(string what, long price, Func<bool> apply)
	{
		if (car == null || !car.Exists()) return false;
		if (!ClickGuard.Allow("vws|buy|" + what, 800)) return false;
		long money = GssiEconomy.Money;
		if (money < price)
		{
			SndError();
			Notification.PostTicker("~r~Не хватает денег.", isImportant: true);
			GssiLog.Write("workshop: нет денег на '" + what + "' $" + price);
			return false;
		}
		bool ok = false;
		try
		{
			ok = apply();
		}
		catch (Exception ex)
		{
			GssiLog.Write("workshop: apply " + ex.Message);
		}
		if (!ok)
		{
			Restore();
			SndError();
			Notification.PostTicker("~r~Эта деталь не ставится на машину.", isImportant: true);
			return false;
		}
		GssiEconomy.Money = money - price;
		if (!Commit())
		{
			Restore();
			GssiEconomy.Money = money;
			SndError();
			Notification.PostTicker("~r~Не удалось сохранить — покупка отменена.", isImportant: true);
			return false;
		}
		baseline = Capture();
		boughtCount++;
		GssiLedger.Expense(ledger, price, "Тюнинг: " + what + " (" + place + ")");
		Snd("Super_Mod_Garage_Upgrade_Car_Default", null);
		Notification.PostTicker("~g~Установлено:~s~ " + what + (price > 0 ? " ($" + price.ToString("N0") + ")" : ""), isImportant: false);
		GssiLog.Write("workshop: купил '" + what + "' $" + price + " в '" + place + "'");
		return true;
	}

	private static void BuyMod(Slot s, int idx)
	{
		if (baseline.Mods[s.Type] == idx)
		{
			Notification.PostTicker("Уже установлено.", isImportant: false);
			return;
		}
		string what = s.Name + (idx < 0 ? ": стандарт" : ": " + s.ModNames[idx]);
		bool ok = Purchase(what, Price(s, idx), delegate
		{
			PreviewMod(s.Type, idx);
			return Function.Call<int>(Hash.GET_VEHICLE_MOD, car.Handle, s.Type) == idx;
		});
		if (ok && s.Cat == Cat.Imani)
		{
			Notification.PostTicker(ImaniTech.HowTo(idx), isImportant: false);
		}
	}

	private static void BuildRoot()
	{
		root = new Page { Title = place, Cam = CamKind.Default };
		Dictionary<string, List<Slot>> groups = new Dictionary<string, List<Slot>>();
		foreach (Slot s in slots)
		{
			string k = SecOf(s);
			if (k == null) continue;
			if (!groups.TryGetValue(k, out List<Slot> l)) groups[k] = l = new List<Slot>();
			l.Add(s);
		}
		bool road = IsRoadVehicle(car);
		foreach (Sec sec in Secs)
		{
			Sec sc = sec;
			Row row = null;
			switch (sc.Key)
			{
			case "lights":
				if (road) row = MakeRow(sc, LightsPage);
				break;
			case "paint":
				row = MakeRow(sc, PaintPage);
				break;
			case "turbo":
				if (road) row = MakeRow(sc, TurboPage);
				break;
			case "wheels":
				if (HasWheels()) row = MakeRow(sc, WheelsPage);
				break;
			case "tint":
				if (road) row = MakeRow(sc, TintPage);
				break;
			case "livery":
			{
				List<Slot> l;
				groups.TryGetValue("livery", out l);
				int ln = Function.Call<int>(Hash.GET_VEHICLE_LIVERY_COUNT, car.Handle);
				if ((l != null && l.Count > 0) || ln > 1) row = MakeRow(sc, delegate { return LiveryPage(sc, l); });
				break;
			}
			default:
			{
				if (groups.TryGetValue(sc.Key, out List<Slot> l) && l.Count > 0) row = MakeRow(sc, delegate { return SlotsPage(sc, l); }, l.Count);
				break;
			}
			}
			if (row != null) root.Rows.Add(row);
		}
		Row repair = new Row { Text = "Ремонт", Desc = "Починить машину.", RightFn = delegate { return Damaged(car) ? "$500" : "не нужен"; } };
		repair.Enter = delegate
		{
			if (car == null || !car.Exists()) return;
			if (!ClickGuard.Allow("vws|repair", 1500)) return;
			if (!Damaged(car))
			{
				Snd("ERROR", "HUD_FRONTEND_DEFAULT_SOUNDSET");
				Notification.PostTicker("Машина целая — ремонт не нужен.", isImportant: false);
				return;
			}
			if (GssiEconomy.Money < 500)
			{
				SndError();
				Notification.PostTicker("~r~Не хватает денег.", isImportant: true);
				return;
			}
			GssiEconomy.Money -= 500;
			GssiLedger.Expense(ledger, 500, "Ремонт машины (" + place + ")");
			car.Repair();
			Snd("Super_Mod_Garage_Upgrade_Car_Default", null);
			Notification.PostTicker("~g~Машина отремонтирована~s~ ($500).", isImportant: false);
			GssiLog.Write("workshop: ремонт $500 в '" + place + "'");
		};

		root.Rows.Add(new Row { Text = "Мигалки и сирена", Desc = "Проблесковые огни и звук сирены. В машине: E коротко — включить и выключить, держать E — сирена-предупреждение.", Cam = CamKind.Front, Child = SirenPage, RightFn = delegate { return SirenKit.Has(car) ? "стоят" : ""; } });
		root.Rows.Add(repair);
		cur = root;
		root.Sel = 0;
		root.Top = 0;
	}

	private static Row MakeRow(Sec sc, Func<Page> build, int count = -1)
	{
		Row r = new Row { Text = sc.Name, Desc = sc.Desc, Cam = sc.Cam, Child = build };
		if (count > 0) r.RightFn = delegate { return count.ToString(); };
		if (sc.Key == "imani")
		{
			r.RightFn = delegate { return ImaniTech.Describe(Function.Call<int>(Hash.GET_VEHICLE_MOD, car.Handle, ImaniTech.ModSlot)); };
		}
		return r;
	}

	private static Page SlotsPage(Sec sc, List<Slot> l)
	{
		if (l.Count == 1) return SlotPage(l[0]);
		Page p = new Page { Title = sc.Name, Cam = sc.Cam };
		foreach (Slot s0 in l)
		{
			Slot s = s0;
			p.Rows.Add(new Row
			{
				Text = s.Name,
				Cam = CamOfSlot(s),
				Child = delegate { return SlotPage(s); },
				RightFn = delegate
				{
					int i = baseline.Mods[s.Type];
					return i < 0 || i >= s.Count ? "стандарт" : s.ModNames[i];
				}
			});
		}
		return p;
	}

	private static Page SlotPage(Slot s)
	{
		Page p = new Page { Title = s.Name, Cam = CamOfSlot(s) };
		p.Rows.Add(new Row
		{
			Text = "Стандарт",
			Price = 0,
			Desc = "Заводская деталь.",
			Installed = delegate { return baseline.Mods[s.Type] == -1; },
			Hover = delegate { PreviewMod(s.Type, -1); },
			Enter = delegate { BuyMod(s, -1); }
		});
		for (int j0 = 0; j0 < s.Count; j0++)
		{
			int j = j0;
			p.Rows.Add(new Row
			{
				Text = s.ModNames[j],
				Price = Price(s, j),
				Desc = s.Name + ": " + s.ModNames[j] + (s.Cat == Cat.Imani ? ". Ставится одно из двух, как в онлайне. «Стандарт» — снять." : ""),
				Installed = delegate { return baseline.Mods[s.Type] == j; },
				Hover = delegate { PreviewMod(s.Type, j); },
				Enter = delegate { BuyMod(s, j); }
			});
		}
		return p;
	}

	private static Page TurboPage()
	{
		Page p = new Page { Title = "Турбо", Cam = CamKind.Engine };
		p.Rows.Add(new Row
		{
			Text = "Стандарт",
			Price = 0,
			Desc = "Без турбонаддува.",
			Installed = delegate { return !baseline.Turbo; },
			Hover = delegate { car.Mods[VehicleToggleModType.Turbo].IsInstalled = false; },
			Enter = delegate
			{
				if (!baseline.Turbo) { Notification.PostTicker("Уже установлено.", isImportant: false); return; }
				Purchase("Турбо: стандарт", 0, delegate { car.Mods[VehicleToggleModType.Turbo].IsInstalled = false; return true; });
			}
		});
		p.Rows.Add(new Row
		{
			Text = "Турбо-тюнинг",
			Price = 50000,
			Desc = "Турбонаддув: больше мощности.",
			Installed = delegate { return baseline.Turbo; },
			Hover = delegate { car.Mods[VehicleToggleModType.Turbo].IsInstalled = true; },
			Enter = delegate
			{
				if (baseline.Turbo) { Notification.PostTicker("Уже установлено.", isImportant: false); return; }
				Purchase("Турбо-тюнинг", 50000, delegate { car.Mods[VehicleToggleModType.Turbo].IsInstalled = true; return car.Mods[VehicleToggleModType.Turbo].IsInstalled; });
			}
		});
		return p;
	}

	internal static bool Active => active;

	private static Page SirenPage()
	{
		Page p = new Page { Title = "Мигалки и сирена", Cam = CamKind.Front };
		for (int k = 1; k < SirenKit.Models.Length; k++)
		{
			int kind = k;
			p.Rows.Add(new Row
			{
				Text = SirenKit.Names[kind],
				Price = SirenKit.Price,
				Desc = "Настоящая световая балка на крышу и полицейская сирена. В машине: коротко E — включить и выключить, держать E — сирена-предупреждение. Сменить вид позже — бесплатно.",
				Installed = delegate { return SirenKit.Variant(car) == kind; },
				Hover = delegate { SirenKit.Preview(car, kind); },
				Enter = delegate
				{
					int have = SirenKit.Variant(car);
					if (have == kind) { Notification.PostTicker("Уже установлено.", isImportant: false); return; }
					if (have > 0) { SirenKit.Set(car, kind); Notification.PostTicker("Вид мигалок изменён: " + SirenKit.Names[kind] + ".", isImportant: false); return; }
					Purchase("Мигалки и сирена", SirenKit.Price, delegate { SirenKit.Set(car, kind); return true; });
				}
			});
		}
		p.Rows.Add(new Row
		{
			Text = "Снять мигалки и сирену",
			Price = 0,
			Desc = "Убрать балку с машины.",
			Installed = delegate { return !SirenKit.Has(car); },
			Hover = delegate { SirenKit.Preview(car, 0); },
			Enter = delegate
			{
				if (!SirenKit.Has(car)) { Notification.PostTicker("На машине их нет.", isImportant: false); return; }
				SirenKit.Set(car, 0);
				Notification.PostTicker("Мигалки и сирена сняты.", isImportant: false);
			}
		});
		return p;
	}

	private static Page TintPage()
	{
		Page p = new Page { Title = "Окна", Cam = CamKind.Side };
		(int Id, string Name, long Price)[] tints = new (int, string, long)[]
		{
			(0, "Без тонировки", 0), (3, "Лёгкая тонировка", 1000), (2, "Тёмная тонировка", 1250), (1, "Чёрная тонировка", 1750), (5, "Лимузин", 1500), (6, "Зелёная тонировка", 1000)
		};
		foreach ((int Id, string Name, long Price) t0 in tints)
		{
			var t = t0;
			p.Rows.Add(new Row
			{
				Text = t.Name,
				Price = t.Price,
				Desc = "Тонировка стёкол.",
				Installed = delegate { return baseline.Tint == t.Id; },
				Hover = delegate { car.Mods.WindowTint = (VehicleWindowTint)t.Id; },
				Enter = delegate
				{
					if (baseline.Tint == t.Id) { Notification.PostTicker("Уже установлено.", isImportant: false); return; }
					Purchase("Окна: " + t.Name, t.Price, delegate { car.Mods.WindowTint = (VehicleWindowTint)t.Id; return true; });
				}
			});
		}
		return p;
	}

	private static Page LiveryPage(Sec sc, List<Slot> l)
	{
		List<Page> pages = new List<Page>();
		int n = Function.Call<int>(Hash.GET_VEHICLE_LIVERY_COUNT, car.Handle);
		if (n > 1)
		{
			Page p = new Page { Title = "Ливрея", Cam = CamKind.Side };
			for (int j0 = 0; j0 < n; j0++)
			{
				int j = j0;
				string name = null;
				try
				{
					string lb = Function.Call<string>(Hash.GET_LIVERY_NAME, car.Handle, j);
					if (!string.IsNullOrEmpty(lb)) name = Game.GetLocalizedString(lb);
				}
				catch
				{
				}
				if (string.IsNullOrEmpty(name) || name == "NULL") name = "Ливрея " + (j + 1);
				long price = 5000L + 1000L * j;
				p.Rows.Add(new Row
				{
					Text = name,
					Price = price,
					Desc = "Ливрея: " + name,
					Installed = delegate { return baseline.Livery == j; },
					Hover = delegate { Function.Call(Hash.SET_VEHICLE_LIVERY, car.Handle, j); },
					Enter = delegate
					{
						if (baseline.Livery == j) { Notification.PostTicker("Уже установлено.", isImportant: false); return; }
						Purchase("Ливрея: " + name, price, delegate { Function.Call(Hash.SET_VEHICLE_LIVERY, car.Handle, j); return true; });
					}
				});
			}
			pages.Add(p);
		}
		if (l != null) foreach (Slot s in l) pages.Add(SlotPage(s));
		if (pages.Count == 1) return pages[0];
		Page top = new Page { Title = sc.Name, Cam = CamKind.Side };
		foreach (Page pg0 in pages)
		{
			Page pg = pg0;
			top.Rows.Add(new Row { Text = pg.Title, Child = delegate { return pg; } });
		}
		return top;
	}

	private static Page LightsPage()
	{
		Page p = new Page { Title = "Подсветка", Cam = CamKind.Front };
		p.Rows.Add(new Row { Text = "Ксеноновые фары", Desc = "Ксенон или стандартные фары.", Child = XenonPage });
		p.Rows.Add(new Row { Text = "Неон: расположение", Desc = "Где светится неон.", Cam = CamKind.Side, Child = NeonLayoutPage });
		p.Rows.Add(new Row { Text = "Цвет неона", Desc = "Сначала выберите расположение неона.", Cam = CamKind.Side, Child = NeonColorPage });
		return p;
	}

	private static Page XenonPage()
	{
		Page p = new Page { Title = "Ксеноновые фары", Cam = CamKind.Front };
		p.Rows.Add(new Row
		{
			Text = "Стандартные",
			Price = 0,
			Installed = delegate { return !baseline.Xenon; },
			Hover = delegate { car.Mods[VehicleToggleModType.XenonHeadlights].IsInstalled = false; },
			Enter = delegate
			{
				if (!baseline.Xenon) { Notification.PostTicker("Уже установлено.", isImportant: false); return; }
				Purchase("Фары: стандартные", 0, delegate { car.Mods[VehicleToggleModType.XenonHeadlights].IsInstalled = false; return true; });
			}
		});
		p.Rows.Add(new Row
		{
			Text = "Ксенон",
			Price = 7500,
			Installed = delegate { return baseline.Xenon; },
			Hover = delegate { car.Mods[VehicleToggleModType.XenonHeadlights].IsInstalled = true; },
			Enter = delegate
			{
				if (baseline.Xenon) { Notification.PostTicker("Уже установлено.", isImportant: false); return; }
				Purchase("Ксеноновые фары", 7500, delegate { car.Mods[VehicleToggleModType.XenonHeadlights].IsInstalled = true; return true; });
			}
		});
		return p;
	}

	private static void SetNeon(bool l, bool r, bool f, bool b)
	{
		car.Mods.SetNeonLightsOn(VehicleNeonLight.Left, l);
		car.Mods.SetNeonLightsOn(VehicleNeonLight.Right, r);
		car.Mods.SetNeonLightsOn(VehicleNeonLight.Front, f);
		car.Mods.SetNeonLightsOn(VehicleNeonLight.Back, b);
	}

	private static Page NeonLayoutPage()
	{
		Page p = new Page { Title = "Неон: расположение", Cam = CamKind.Side };
		(string Name, bool L, bool R, bool F, bool B, long Price)[] lay = new (string, bool, bool, bool, bool, long)[]
		{
			("Нет", false, false, false, false, 0), ("Спереди", false, false, true, false, 2000), ("Сзади", false, false, false, true, 2000),
			("По бокам", true, true, false, false, 2500), ("Спереди и сзади", false, false, true, true, 3500), ("Вся машина", true, true, true, true, 5000)
		};
		foreach ((string Name, bool L, bool R, bool F, bool B, long Price) x0 in lay)
		{
			var x = x0;
			p.Rows.Add(new Row
			{
				Text = x.Name,
				Price = x.Price,
				Installed = delegate { return baseline.NeonL == x.L && baseline.NeonR == x.R && baseline.NeonF == x.F && baseline.NeonB == x.B; },
				Hover = delegate { SetNeon(x.L, x.R, x.F, x.B); },
				Enter = delegate
				{
					if (baseline.NeonL == x.L && baseline.NeonR == x.R && baseline.NeonF == x.F && baseline.NeonB == x.B) { Notification.PostTicker("Уже установлено.", isImportant: false); return; }
					Purchase("Неон: " + x.Name, x.Price, delegate { SetNeon(x.L, x.R, x.F, x.B); return true; });
				}
			});
		}
		return p;
	}

	private static Page NeonColorPage()
	{
		Page p = new Page { Title = "Цвет неона", Cam = CamKind.Side };
		foreach ((string Name, int R, int G, int B) c0 in NeonColors)
		{
			var c = c0;
			System.Drawing.Color col = System.Drawing.Color.FromArgb(255, c.R, c.G, c.B);
			p.Rows.Add(new Row
			{
				Text = c.Name,
				Price = 1000,
				Installed = delegate { return baseline.NeonColor.R == c.R && baseline.NeonColor.G == c.G && baseline.NeonColor.B == c.B; },
				Hover = delegate
				{
					car.Mods.NeonLightsColor = col;
					if (!(baseline.NeonL || baseline.NeonR || baseline.NeonF || baseline.NeonB)) SetNeon(true, true, true, true);
				},
				Enter = delegate
				{
					if (!(baseline.NeonL || baseline.NeonR || baseline.NeonF || baseline.NeonB))
					{
						SndError();
						Notification.PostTicker("Сначала выберите расположение неона.", isImportant: false);
						return;
					}
					if (baseline.NeonColor.R == c.R && baseline.NeonColor.G == c.G && baseline.NeonColor.B == c.B) { Notification.PostTicker("Уже установлено.", isImportant: false); return; }
					Purchase("Цвет неона: " + c.Name, 1000, delegate { car.Mods.NeonLightsColor = col; return true; });
				}
			});
		}
		return p;
	}

	private static Page PaintPage()
	{
		Page p = new Page { Title = "Покраска", Cam = CamKind.Default };
		p.Rows.Add(new Row { Text = "Основной цвет", Desc = "Цвет кузова.", Child = delegate { return PaintTypes("Основной цвет", 0); } });
		p.Rows.Add(new Row { Text = "Дополнительный цвет", Desc = "Второй цвет (детали кузова).", Child = delegate { return PaintTypes("Дополнительный цвет", 1); } });
		p.Rows.Add(new Row
		{
			Text = "Перламутр",
			Desc = "Перламутровый отлив краски.",
			Child = delegate { return ColorPage("Перламутр", PalClassic, 1000, delegate { return baseline.Pearl; }, delegate (int id) { car.Mods.PearlescentColor = (VehicleColor)id; }); }
		});
		p.Rows.Add(new Row
		{
			Text = "Цвет дисков",
			Desc = "Цвет колёсных дисков.",
			Cam = CamKind.Wheel,
			Child = delegate { return ColorPage("Цвет дисков", PalClassic, 600, delegate { return baseline.Rim; }, delegate (int id) { car.Mods.RimColor = (VehicleColor)id; }, CamKind.Wheel); }
		});
		return p;
	}

	private static Page PaintTypes(string title, int which)
	{
		Page p = new Page { Title = title, Cam = CamKind.Default };
		Func<int> get = delegate { return which == 0 ? baseline.Prim : baseline.Sec; };
		Action<int> set = delegate (int id) { if (which == 0) car.Mods.PrimaryColor = (VehicleColor)id; else car.Mods.SecondaryColor = (VehicleColor)id; };
		p.Rows.Add(new Row { Text = "Классика и металлик", Child = delegate { return ColorPage(title + ": классика", PalClassic, 1500, get, set); } });
		p.Rows.Add(new Row { Text = "Матовые", Child = delegate { return ColorPage(title + ": матовые", PalMatte, 3000, get, set); } });
		p.Rows.Add(new Row { Text = "Металл и хром", Child = delegate { return ColorPage(title + ": металл", PalMetal, 4500, get, set); } });
		return p;
	}

	private static Page ColorPage(string title, (int Id, string Name)[] pal, long price, Func<int> baseColor, Action<int> set, CamKind cam = CamKind.Default)
	{
		Page p = new Page { Title = title, Cam = cam };
		foreach ((int Id, string Name) c0 in pal)
		{
			var c = c0;
			long pr = c.Id == 120 ? 12000L : price;
			p.Rows.Add(new Row
			{
				Text = c.Name,
				Price = pr,
				Desc = title + ": " + c.Name,
				Installed = delegate { return baseColor() == c.Id; },
				Hover = delegate { set(c.Id); },
				Enter = delegate
				{
					if (baseColor() == c.Id) { Notification.PostTicker("Уже установлено.", isImportant: false); return; }
					Purchase(title + " — " + c.Name, pr, delegate { set(c.Id); return true; });
				}
			});
		}
		return p;
	}

	private static bool HasWheels()
	{
		return slots.Exists(delegate (Slot s) { return s.Type == 23; }) || IsRoadVehicle(car);
	}

	private static int RimCount(int type)
	{
		car.Mods.WheelType = (VehicleWheelType)type;
		return Function.Call<int>(Hash.GET_NUM_VEHICLE_MODS, car.Handle, 23);
	}

	private static Page WheelsPage()
	{
		Page p = new Page { Title = "Колёса", Cam = CamKind.Wheel };
		bool bike = IsBike();
		for (int t0 = 0; t0 < WheelTypeNames.Length; t0++)
		{
			int t = t0;
			if (bike != (t == 6)) continue;
			int n;
			try { n = RimCount(t); } catch { n = 0; }
			if (n <= 0) continue;
			p.Rows.Add(new Row
			{
				Text = WheelTypeNames[t],
				Desc = "Диски типа «" + WheelTypeNames[t] + "».",
				Child = delegate { return RimPage(t); },
				RightFn = delegate { return baseline.WheelType == t ? "стоят" : n.ToString(); }
			});
		}
		Restore();
		p.Rows.Add(new Row
		{
			Text = "Цвет дисков",
			Desc = "Цвет колёсных дисков.",
			Child = delegate { return ColorPage("Цвет дисков", PalClassic, 600, delegate { return baseline.Rim; }, delegate (int id) { car.Mods.RimColor = (VehicleColor)id; }, CamKind.Wheel); }
		});
		return p;
	}

	private static Page RimPage(int type)
	{
		Page p = new Page { Title = WheelTypeNames[type], Cam = CamKind.Wheel };
		bool bike = IsBike();
		int n = RimCount(type);
		string[] names = new string[n];
		for (int j = 0; j < n; j++)
		{
			string mn = null;
			try
			{
				string ml = Function.Call<string>(Hash.GET_MOD_TEXT_LABEL, car.Handle, 23, j);
				if (!string.IsNullOrEmpty(ml)) mn = Game.GetLocalizedString(ml);
			}
			catch
			{
			}
			if (string.IsNullOrEmpty(mn) || mn == "NULL") mn = "Диски " + (j + 1);
			names[j] = mn;
		}
		Restore();
		for (int j0 = 0; j0 < n; j0++)
		{
			int j = j0;
			long price = 4000L + 500L * j;
			Action apply = delegate
			{
				car.Mods.WheelType = (VehicleWheelType)type;
				Function.Call(Hash.SET_VEHICLE_MOD, car.Handle, 23, j, false);
				if (bike && Function.Call<int>(Hash.GET_NUM_VEHICLE_MODS, car.Handle, 24) > j) Function.Call(Hash.SET_VEHICLE_MOD, car.Handle, 24, j, false);
			};
			p.Rows.Add(new Row
			{
				Text = names[j],
				Price = price,
				Desc = WheelTypeNames[type] + ": " + names[j],
				Installed = delegate { return baseline.WheelType == type && baseline.Mods[23] == j; },
				Hover = apply,
				Enter = delegate
				{
					if (baseline.WheelType == type && baseline.Mods[23] == j) { Notification.PostTicker("Уже установлено.", isImportant: false); return; }
					Purchase("Колёса: " + WheelTypeNames[type] + " — " + names[j], price, delegate
					{
						apply();
						return Function.Call<int>(Hash.GET_VEHICLE_MOD, car.Handle, 23) == j;
					});
				}
			});
		}
		return p;
	}

	private static void SetSel(Page p, int i, bool sound)
	{
		if (p.Rows.Count == 0) return;
		i = ((i % p.Rows.Count) + p.Rows.Count) % p.Rows.Count;
		bool changed = i != p.Sel;
		p.Sel = i;
		if (p.Sel < p.Top) p.Top = p.Sel;
		if (p.Sel >= p.Top + MaxVisible) p.Top = p.Sel - MaxVisible + 1;
		if (p.Top < 0) p.Top = 0;
		if (changed && sound) Snd("NAV_UP_DOWN", "HUD_FRONTEND_DEFAULT_SOUNDSET");
		if (changed) OnSelChanged();
	}

	private static void OnSelChanged()
	{
		if (cur == null || cur.Rows.Count == 0) return;
		Row r = cur.Rows[cur.Sel];
		try
		{
			if (r.Hover != null) r.Hover();
			else Restore();
		}
		catch (Exception ex)
		{
			GssiLog.Write("workshop: hover " + ex.Message);
		}
		SetCamKind(r.Cam ?? cur.Cam);
	}

	private static void Move(int d)
	{
		if (cur == null) return;
		SetSel(cur, cur.Sel + d, true);
	}

	private static void ShowPage(Page p)
	{
		cur = p;
		Restore();

		int sel = 0;
		for (int i = 0; i < p.Rows.Count; i++)
		{
			if (p.Rows[i].Installed != null && p.Rows[i].Installed()) { sel = i; break; }
		}
		p.Sel = sel;
		p.Top = Math.Max(0, Math.Min(sel, Math.Max(0, p.Rows.Count - MaxVisible)));
		if (p.Sel >= p.Top + MaxVisible) p.Top = p.Sel - MaxVisible + 1;
		if (p.Rows.Count > 0) SetCamKind(p.Rows[p.Sel].Cam ?? p.Cam);
	}

	private static void EnterRow()
	{
		if (cur == null || cur.Rows.Count == 0) return;
		Row r = cur.Rows[cur.Sel];
		if (r.Child != null)
		{
			Page np = null;
			try
			{
				np = r.Child();
			}
			catch (Exception ex)
			{
				GssiLog.Write("workshop: page " + ex.Message);
			}
			if (np == null || np.Rows.Count == 0)
			{
				SndError();
				return;
			}
			np.Parent = cur;
			Snd("SELECT", "HUD_FRONTEND_DEFAULT_SOUNDSET");
			ShowPage(np);
			GssiLog.Write("workshop: раздел '" + np.Title + "'");
		}
		else if (r.Enter != null)
		{
			r.Enter();
		}
	}

	private static void Back()
	{
		if (cur == null) return;
		if (cur.Parent != null)
		{
			Page up = cur.Parent;
			Snd("CANCEL", "HUD_FRONTEND_DEFAULT_SOUNDSET");
			cur = up;
			Restore();
			SetCamKind(up.Rows[up.Sel].Cam ?? up.Cam);
			return;
		}
		Snd("CANCEL", "HUD_FRONTEND_DEFAULT_SOUNDSET");
		Finish();
	}

	internal static void OnKey(Keys k)
	{
		if (!active || Game.GameTime - openedAt < 200) return;
		switch (k)
		{
		case Keys.Up:
		case Keys.W:
			Move(-1);
			break;
		case Keys.Down:
		case Keys.S:
			Move(1);
			break;
		case Keys.Return:
			EnterRow();
			break;
		case Keys.Back:
			Back();
			break;
		}
	}

	internal static void Tick()
	{
		if (!active)
		{
			if (Game.GameTime < blockPauseUntil)
			{
				Game.DisableControlThisFrame(Control.FrontendPause);
				Game.DisableControlThisFrame(Control.FrontendPauseAlternate);
			}
			return;
		}
		Ped me = Game.Player.Character;
		if (car == null || !car.Exists() || car.IsDead || me == null || !me.Exists() || me.IsDead)
		{
			Finish();
			return;
		}

		Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
		Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
		Function.Call((Hash)0xAAE7CE1D63167423UL);

		if (Game.GameTime - openedAt > 200)
		{
			if (Djp(Control.CursorCancel) || Djp(Control.Aim))
			{
				Back();
				if (!active) return;
			}
			if (Djp(Control.CursorScrollUp)) Move(-1);
			if (Djp(Control.CursorScrollDown)) Move(1);
		}

		DrawMenu();
		if (!active) return;
		UpdateCamera();
	}

	private static bool Djp(Control c)
	{
		return Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)c);
	}

	private static float Ar()
	{
		float ar = Function.Call<float>(Hash.GET_ASPECT_RATIO, false);
		return ar < 1f ? 1.7778f : ar;
	}

	private static float TextW(string s, float scale)
	{
		Function.Call(Hash.SET_TEXT_FONT, 0);
		Function.Call(Hash.SET_TEXT_SCALE, 0f, scale);
		Function.Call((Hash)0x54CE8AC98E120CAB, "STRING");
		Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, s);
		return Function.Call<float>((Hash)0x85F061DA64ED2F67UL, true);
	}

	private static string Fit(string s, float scale, float maxW)
	{
		if (string.IsNullOrEmpty(s) || TextW(s, scale) <= maxW) return s;
		int n = s.Length;
		while (n > 1 && TextW(s.Substring(0, n) + "…", scale) > maxW) n--;
		return s.Substring(0, n) + "…";
	}

	private static void Txt(string s, float x, float y, float scale, int r, int g, int b, int a = 255)
	{
		if (string.IsNullOrEmpty(s)) return;
		Function.Call(Hash.SET_TEXT_FONT, 0);
		Function.Call(Hash.SET_TEXT_SCALE, 0f, scale);
		Function.Call(Hash.SET_TEXT_COLOUR, r, g, b, a);
		Function.Call(Hash.SET_TEXT_WRAP, 0f, 1f);
		Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, "STRING");
		Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, s);
		Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT, x, y, 0);
	}

	private static void TxtRight(string s, float xRight, float y, float scale, int r, int g, int b, int a = 255)
	{
		if (string.IsNullOrEmpty(s)) return;
		Txt(s, xRight - TextW(s, scale), y, scale, r, g, b, a);
	}

	private static void Rect(float x, float y, float w, float h, int r, int g, int b, int a)
	{
		Function.Call(Hash.DRAW_RECT, x + w / 2f, y + h / 2f, w, h, r, g, b, a);
	}

	private static void Spr(string dict, string name, float cx, float cy, float w, float h, int r = 255, int g = 255, int b = 255, int a = 255)
	{
		Function.Call(Hash.DRAW_SPRITE, dict, name, cx, cy, w, h, 0f, r, g, b, a, false);
	}

	private static bool Dict(string d)
	{
		Function.Call(Hash.REQUEST_STREAMED_TEXTURE_DICT, d, false);
		return Function.Call<bool>(Hash.HAS_STREAMED_TEXTURE_DICT_LOADED, d);
	}

	private static void ResolveBanner()
	{
		if (bannerDict != null || bannerTry >= BannerDicts.Length) return;
		string d = BannerDicts[bannerTry];
		if (Dict(d))
		{
			Vector3 res = Function.Call<Vector3>(Hash.GET_TEXTURE_RESOLUTION, d, d);
			if (res.X > 64.5f || res.Y > 64.5f)
			{
				bannerDict = d;
				bannerName = d;
				return;
			}
			bannerTry++;
			bannerSince = Game.GameTime;
		}
		else if (Game.GameTime - bannerSince > 2500)
		{
			bannerTry++;
			bannerSince = Game.GameTime;
		}
	}

	private struct Rc { internal float X, Y, W, H; }

	private static void DrawMenu()
	{
		if (cur == null) return;
		bool common = Dict("commonmenu");
		ResolveBanner();
		float ar = Ar();
		float W = 0.4f / ar;
		float X0 = 0.05f, Y0 = 0.05f;
		const float bannerH = 0.1f, subH = 0.0315f, rowH = 0.0352f;
		float pad = 0.006f / ar * 1.78f;

		if (bannerDict != null) Spr(bannerDict, bannerName, X0 + W / 2f, Y0 + bannerH / 2f, W, bannerH);
		else
		{
			Rect(X0, Y0, W, bannerH, 12, 30, 60, 235);
			Rect(X0, Y0 + bannerH - 0.004f, W, 0.004f, 242, 179, 76, 255);
			Txt(place.ToUpperInvariant(), X0 + pad, Y0 + 0.028f, 0.6f, 255, 255, 255);
		}

		float y = Y0 + bannerH;
		Rect(X0, y, W, subH, 0, 0, 0, 255);
		string sub = (cur.Parent == null ? place : cur.Title).ToUpperInvariant();
		Txt(Fit(sub, 0.3f, W * 0.7f), X0 + pad, y + 0.0045f, 0.3f, 255, 255, 255);
		int n = cur.Rows.Count;
		TxtRight((n == 0 ? 0 : cur.Sel + 1) + "/" + n, X0 + W - pad, y + 0.0045f, 0.3f, 255, 255, 255);
		y += subH;

		int vis = Math.Min(MaxVisible, n);
		long money = GssiEconomy.Money;
		Rc[] rects = new Rc[vis];
		for (int i = 0; i < vis; i++)
		{
			int idx = cur.Top + i;
			if (idx >= n) break;
			Row r = cur.Rows[idx];
			bool sel = idx == cur.Sel;
			rects[i] = new Rc { X = X0, Y = y, W = W, H = rowH };
			if (sel) Rect(X0, y, W, rowH, 255, 255, 255, 240);
			else Rect(X0, y, W, rowH, 0, 0, 0, 180);
			int tc = sel ? 0 : 255;
			float rightEdge = X0 + W - pad;
			float iconH = 0.034f, iconW = iconH / ar;
			bool installed = r.Installed != null && r.Installed();
			bool locked = !installed && r.Price > money && r.Price > 0;
			if (installed)
			{
				if (common) Spr("commonmenu", sel ? "shop_garage_icon_b" : "shop_garage_icon_a", rightEdge - iconW / 2f, y + rowH / 2f, iconW, iconH);
				rightEdge -= iconW + pad;
			}
			else if (r.Price >= 0 || r.RightFn != null)
			{
				if (locked)
				{
					if (common) Spr("commonmenu", "shop_lock", rightEdge - iconW / 2f, y + rowH / 2f, iconW, iconH, sel ? 0 : 255, sel ? 0 : 255, sel ? 0 : 255, 255);
					rightEdge -= iconW + pad * 0.5f;
				}
				string right = r.RightFn != null ? r.RightFn() : (r.Price == 0 ? "Бесплатно" : "$" + r.Price.ToString("N0"));
				if (locked) TxtRight(right, rightEdge, y + 0.0055f, 0.34f, sel ? 180 : 255, sel ? 30 : 110, sel ? 30 : 110);
				else TxtRight(right, rightEdge, y + 0.0055f, 0.34f, tc, tc, tc);
				rightEdge -= TextW(right, 0.34f) + pad;
			}
			Txt(Fit(r.Text, 0.34f, rightEdge - (X0 + pad)), X0 + pad, y + 0.0055f, 0.34f, tc, tc, tc);
			y += rowH;
		}

		if (n > MaxVisible)
		{
			Rect(X0, y, W, 0.03f, 0, 0, 0, 200);
			if (common) Spr("commonmenu", "shop_arrows_upanddown", X0 + W / 2f, y + 0.015f, 0.022f / ar * 1.78f, 0.026f);
			y += 0.03f;
		}

		if (n > 0)
		{
			Row r = cur.Rows[cur.Sel];
			string d = r.Desc;
			if (!string.IsNullOrEmpty(d))
			{
				List<string> lines = Wrap(d, 0.3f, W - pad * 2f);
				float h = lines.Count * 0.0265f + 0.014f;
				Rect(X0, y + 0.004f, W, h, 0, 0, 0, 170);
				Rect(X0, y + 0.004f, W, 0.002f, 255, 255, 255, 255);
				for (int i = 0; i < lines.Count; i++) Txt(lines[i], X0 + pad, y + 0.012f + i * 0.0265f, 0.3f, 255, 255, 255);
			}
		}

		TxtRight("$" + money.ToString("N0"), 0.97f, 0.03f, 0.5f, 114, 204, 114);
		Rect(X0, 0.94f, W * 1.5f, 0.03f, 0, 0, 0, 170);
		Txt("W/S, стрелки, колесо — выбор   Enter, ЛКМ — купить   ПКМ, Backspace — назад", X0 + pad, 0.9465f, 0.27f, 255, 255, 255);

		float mx = Game.GetDisabledControlValueNormalized(Control.CursorX);
		float my = Game.GetDisabledControlValueNormalized(Control.CursorY);
		bool moved = Math.Abs(mx - lastMx) > 0.001f || Math.Abs(my - lastMy) > 0.001f;
		lastMx = mx;
		lastMy = my;
		int hit = -1;
		for (int i = 0; i < vis; i++)
		{
			Rc rc = rects[i];
			if (mx >= rc.X && mx <= rc.X + rc.W && my >= rc.Y && my <= rc.Y + rc.H) { hit = cur.Top + i; break; }
		}
		if (hit >= 0 && Game.GameTime - openedAt > 200)
		{
			if (moved && hit != cur.Sel) SetSel(cur, hit, true);
			if (Djp(Control.CursorAccept))
			{
				if (hit != cur.Sel) SetSel(cur, hit, true);
				EnterRow();
			}
		}
	}

	private static List<string> Wrap(string text, float scale, float maxW)
	{
		List<string> res = new List<string>();
		string line = "";
		foreach (string w in text.Split(' '))
		{
			string t = line.Length == 0 ? w : line + " " + w;
			if (line.Length > 0 && TextW(t, scale) > maxW)
			{
				res.Add(line);
				line = w;
			}
			else line = t;
		}
		if (line.Length > 0) res.Add(line);
		return res;
	}

	private static void CameraOn()
	{
		if (car == null || !car.Exists()) return;
		try
		{
			(Vector3 rearBottomLeft, Vector3 frontTopRight) d = car.Model.Dimensions;
			Vector3 size = d.frontTopRight - d.rearBottomLeft;
			dimW = Math.Max(1f, size.X);
			dimL = Math.Max(2f, size.Y);
			dimH = Math.Max(0.8f, size.Z);
		}
		catch
		{
			dimW = 2f;
			dimL = 4.5f;
			dimH = 1.5f;
		}
		camKind = CamKind.Default;
		Vector3 p0, l0;
		try
		{
			p0 = GameplayCamera.Position;
			l0 = p0 + GameplayCamera.Direction * 10f;
		}
		catch
		{
			p0 = car.GetOffsetPosition(new Vector3(4f, 4f, 2f));
			l0 = car.Position;
		}
		cam = World.CreateCamera(p0, Vector3.Zero, 50f);
		camPos = p0;
		camLook = l0;
		cam.Position = camPos;
		cam.PointAt(camLook);
		World.RenderingCamera = cam;
		if (cur != null && cur.Rows.Count > 0) SetCamKind(cur.Rows[cur.Sel].Cam ?? cur.Cam);
	}

	private static void CameraOff()
	{
		if (cam == null) return;
		try
		{
			Function.Call(Hash.RENDER_SCRIPT_CAMS, false, true, 500, true, false, 0);
			if (cam.Exists()) cam.Delete();
		}
		catch
		{
		}
		cam = null;
	}

	private static void SetCamKind(CamKind k)
	{
		if (k == camKind) return;
		camKind = k;

		try
		{
			if (k == CamKind.Engine && !hoodOpen && car != null && car.Exists() && IsRoadVehicle(car))
			{
				Function.Call(Hash.SET_VEHICLE_DOOR_OPEN, car.Handle, 4, false, false);
				hoodOpen = true;
			}
			else if (k != CamKind.Engine && hoodOpen && car != null && car.Exists())
			{
				Function.Call(Hash.SET_VEHICLE_DOOR_SHUT, car.Handle, 4, false);
				hoodOpen = false;
			}
		}
		catch
		{
		}
	}

	private static Vector3 BoneLocal(string bone, Vector3 fallback)
	{
		try
		{
			EntityBone b = car.Bones[bone];
			if (b != null && b.IsValid) return car.GetPositionOffset(b.Position);
		}
		catch
		{
		}
		return fallback;
	}

	private static void CamTarget(CamKind k, out Vector3 pos, out Vector3 look)
	{
		float hw = dimW * 0.5f, hl = dimL * 0.5f;
		Vector3 lp, ll;
		switch (k)
		{
		case CamKind.Front:
			lp = new Vector3(hw * 0.9f + 1.6f, hl + 2.4f, dimH * 0.7f);
			ll = new Vector3(0f, hl * 0.5f, dimH * 0.4f);
			break;
		case CamKind.Rear:
			lp = new Vector3(-hw * 0.9f - 1.6f, -hl - 2.4f, dimH * 0.7f);
			ll = new Vector3(0f, -hl * 0.5f, dimH * 0.45f);
			break;
		case CamKind.Side:
			lp = new Vector3(hw + dimL * 0.8f + 1.2f, 0.4f, dimH * 0.55f);
			ll = new Vector3(0f, 0f, dimH * 0.4f);
			break;
		case CamKind.Wheel:
		{
			Vector3 w = BoneLocal(IsBike() ? "wheel_f" : "wheel_rf", new Vector3(hw, hl * 0.6f, 0.35f));
			lp = new Vector3(w.X + 2.1f, w.Y + 1.0f, w.Z + 0.5f);
			ll = w;
			break;
		}
		case CamKind.Engine:
			lp = new Vector3(0.6f, hl + 2.1f, dimH + 1.1f);
			ll = new Vector3(0f, hl * 0.55f, dimH * 0.55f);
			break;
		case CamKind.Exhaust:
		{
			Vector3 e = BoneLocal("exhaust", new Vector3(0f, -hl, 0.35f));
			lp = new Vector3(e.X + 1.2f, e.Y - 2.3f, e.Z + 0.6f);
			ll = e;
			break;
		}
		case CamKind.Top:
			lp = new Vector3(1.2f, -hl * 0.3f, dimH + 4.2f);
			ll = new Vector3(0f, 0f, dimH * 0.7f);
			break;
		case CamKind.Interior:
			lp = new Vector3(hw + 1.6f, 0.3f, dimH * 0.95f);
			ll = new Vector3(0f, -0.1f, dimH * 0.5f);
			break;
		default:
			lp = new Vector3(hw + dimL * 0.55f + 1.5f, hl + 1.5f, dimH * 0.85f);
			ll = new Vector3(0f, 0f, dimH * 0.4f);
			break;
		}
		pos = car.GetOffsetPosition(lp);
		look = car.GetOffsetPosition(ll);
	}

	private static void UpdateCamera()
	{
		if (cam == null || !cam.Exists() || car == null || !car.Exists()) return;
		CamTarget(camKind, out Vector3 tp, out Vector3 tl);
		float dt = Math.Min(0.06f, Game.LastFrameTime);
		float k = 1f - (float)Math.Exp(-dt * 7f);
		camPos += (tp - camPos) * k;
		camLook += (tl - camLook) * k;
		cam.Position = camPos;
		cam.PointAt(camLook);
	}

	private static void Finish()
	{
		bool wasActive = active;
		active = false;
		try
		{
			Restore();
		}
		catch
		{
		}
		try
		{
			if (hoodOpen && car != null && car.Exists()) Function.Call(Hash.SET_VEHICLE_DOOR_SHUT, car.Handle, 4, false);
		}
		catch
		{
		}
		hoodOpen = false;
		CameraOff();
		if (car != null && car.Exists() && frozeByUs)
		{
			car.IsPositionFrozen = false;
		}
		frozeByUs = false;
		blockPauseUntil = Game.GameTime + 600;
		if (wasActive)
		{
			GssiLog.Write(boughtCount == 0 ? "workshop: отмена, закрыл '" + place + "' без покупок" : "workshop: закрыл '" + place + "', покупок " + boughtCount);
		}
		car = null;
		Action cb = closedFn;
		closedFn = null;
		commitFn = null;
		cur = root = null;
		try
		{
			cb?.Invoke();
		}
		catch (Exception ex)
		{
			GssiLog.Write("workshop: closed cb " + ex.Message);
		}
	}
}

public sealed class VehicleWorkshopScript : Script
{
	public VehicleWorkshopScript()
	{
		Interval = 0;
		KeyDown += delegate (object s, System.Windows.Forms.KeyEventArgs e)
		{
			try
			{
				VehicleWorkshop.OnKey(e.KeyCode);
			}
			catch (Exception ex)
			{
				GssiLog.Write("workshop key: " + ex.Message);
			}
		};
		Tick += delegate
		{
			try
			{
				VehicleWorkshop.Tick();
			}
			catch (Exception ex)
			{
				GssiLog.Write("workshop tick: " + ex.Message);
				try
				{
					VehicleWorkshop.Close();
				}
				catch
				{
				}
			}
		};
	}
}
