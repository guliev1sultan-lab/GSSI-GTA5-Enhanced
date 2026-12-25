using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using GTA;
using GTA.Native;
using GSSI.Core;

namespace GSSI.Gangs;

public static class ModelCatalog
{
	public class Entry
	{
		public string Model;

		public string En;

		public string Ru;

		public bool Curated;

		internal string Index;

		public string Label
		{
			get
			{
				if (!Loc.IsRussian)
				{
					return En;
				}
				return Ru;
			}
		}
	}

	private static List<Entry> peds;

	private static List<Entry> vehicles;

	private static Dictionary<string, Entry> pedByModel;

	private static Dictionary<string, Entry> vehicleByModel;

	private static readonly Regex AmbientName = new Regex("^(.+?)(\\d{2})([ASGUM])([MF])([YMO])$", RegexOptions.Compiled);

	private static readonly string[] Prefixes = new string[30]
	{
		"ig_", "cs_", "csb_", "u_m_y_", "u_m_m_", "u_m_o_", "u_f_y_", "u_f_m_", "u_f_o_", "s_m_y_",
		"s_m_m_", "s_m_o_", "s_f_y_", "s_f_m_", "a_m_y_", "a_m_m_", "a_m_o_", "a_f_y_", "a_f_m_", "a_f_o_",
		"g_m_y_", "g_m_m_", "g_f_y_", "mp_m_", "mp_f_", "mp_g_m_", "hc_", "player_", "a_c_", ""
	};

	private static readonly HashSet<string> Animals = new HashSet<string>
	{
		"boar", "cat", "chimp", "chop", "cormorant", "cow", "coyote", "crow", "deer", "dolphin",
		"fish", "hen", "humpback", "husky", "killerwhale", "mountainlion", "pig", "pigeon", "poodle", "pug",
		"rabbit", "rat", "retriever", "rhesus", "rottweiler", "seagull", "hammershark", "tigershark", "shepherd", "stingray",
		"westy", "panther", "chickenhawk", "rabbit02", "chop02", "coyote02", "deer02", "mtlion02", "pug02", "rat02",
		"rottweiler02", "westy02", "poodle02", "cat02"
	};

	private static readonly (string from, string to)[] Translit = new(string, string)[42]
	{
		("sch", "щ"),
		("sh", "ш"),
		("ch", "ч"),
		("th", "т"),
		("ph", "ф"),
		("kh", "х"),
		("zh", "ж"),
		("ts", "ц"),
		("ee", "и"),
		("oo", "у"),
		("ck", "к"),
		("qu", "кв"),
		("ya", "я"),
		("yu", "ю"),
		("ey", "ей"),
		("ay", "ей"),
		("a", "а"),
		("b", "б"),
		("c", "к"),
		("d", "д"),
		("e", "е"),
		("f", "ф"),
		("g", "г"),
		("h", "х"),
		("i", "и"),
		("j", "дж"),
		("k", "к"),
		("l", "л"),
		("m", "м"),
		("n", "н"),
		("o", "о"),
		("p", "п"),
		("q", "к"),
		("r", "р"),
		("s", "с"),
		("t", "т"),
		("u", "у"),
		("v", "в"),
		("w", "у"),
		("x", "кс"),
		("y", "и"),
		("z", "з")
	};

	private static readonly VehicleClass[] NoGangCars = new VehicleClass[4]
	{
		VehicleClass.Trains,
		VehicleClass.Boats,
		VehicleClass.Helicopters,
		VehicleClass.Planes
	};

	private static readonly Dictionary<VehicleClass, (string en, string ru)> ClassNames = new Dictionary<VehicleClass, (string, string)>
	{
		[VehicleClass.Compacts] = ("compact", "компакт малолитражка"),
		[VehicleClass.Sedans] = ("sedan", "седан"),
		[VehicleClass.SUVs] = ("suv", "внедорожник джип"),
		[VehicleClass.Coupes] = ("coupe", "купе"),
		[VehicleClass.Muscle] = ("muscle", "маслкар"),
		[VehicleClass.SportsClassics] = ("classic", "классика ретро"),
		[VehicleClass.Sports] = ("sports", "спорткар спортивная"),
		[VehicleClass.Super] = ("super", "суперкар"),
		[VehicleClass.Motorcycles] = ("motorcycle bike", "мотоцикл байк"),
		[VehicleClass.OffRoad] = ("off-road", "бездорожье"),
		[VehicleClass.Industrial] = ("industrial", "промышленный"),
		[VehicleClass.Utility] = ("utility", "служебный"),
		[VehicleClass.Vans] = ("van", "фургон"),
		[VehicleClass.Cycles] = ("bicycle", "велосипед"),
		[VehicleClass.Service] = ("service", "сервис автобус такси"),
		[VehicleClass.Emergency] = ("emergency police", "экстренные полиция"),
		[VehicleClass.Military] = ("military", "военный"),
		[VehicleClass.Commercial] = ("commercial truck", "грузовик коммерческий"),
		[VehicleClass.OpenWheel] = ("open wheel", "болид")
	};

	private static readonly Dictionary<string, (string en, string ru)> Words = Parse("\nafriamer|African American|Афроамериканец; beach|Beach|Пляжник; beachvesp|Vespucci Beach|Пляжник Веспуччи; bevhills|Rockford Hills|Житель Рокфорд-Хиллз;\nbusiness|Businessman|Бизнесмен; downtown|Downtown|Житель центра; eastsa|East LS|Житель Восточного ЛС; farmer|Farmer|Фермер;\nfatlatin|Latino (heavy)|Латинос (полный); fatbla|Black (heavy)|Темнокожий (полный); fatwhite|White (heavy)|Белый (полный); fatcult|Cultist (heavy)|Сектант (полный);\ngenfat|Heavy|Полный прохожий; genstreet|Passer-by|Прохожий; genhot|Hottie|Красотка; golfer|Golfer|Гольфист; hasjew|Hasidic Jew|Хасид;\nhillbilly|Hillbilly|Деревенщина; hippie|Hippie|Хиппи; hippy|Hippie|Хиппи; hipster|Hipster|Хипстер; indian|Indian|Индиец; jetski|Jet skier|Гидроциклист;\nktown|Koreatown|Житель Корея-тауна; A:korean|Korean|Кореец; latino|Latino|Латинос; malibu|Surfer|Серфер; mexcntry|Mexican (country)|Мексиканец (сельский);\nmexlabor|Mexican laborer|Мексиканец-рабочий; mexthug|Mexican thug|Мексиканский бандит; polynesian|Polynesian|Полинезиец; prolhost|Hostage|Заложник;\nrurmeth|Meth head (rural)|Наркоман (сельский); methhead|Meth head|Наркоман; salton|Salton|Житель Сэлтона; skater|Skater|Скейтер; skidrow|Homeless|Бездомный;\nsocenlat|South LS Latino|Латинос Южного ЛС; soucent|South LS|Житель Южного ЛС; soucentmc|South LS (old)|Старик Южного ЛС; stbla|Street (black)|Уличный (темнокожий);\nstlat|Street (latino)|Уличный (латинос); stwhi|Street (white)|Уличный (белый); sunbathe|Sunbather|Загорающий; tennis|Tennis player|Теннисист;\ntourist|Tourist|Турист; tramp|Tramp|Бродяга; trampbeac|Beach tramp|Пляжный бродяга; tranvest|Transvestite|Трансвестит; transvest|Transvestite|Трансвестит;\nvinewood|Vinewood|Житель Вайнвуда; yoga|Yoga|Йога; runner|Runner|Бегун; roadcyc|Road cyclist|Велосипедист; cyclist|Cyclist|Велосипедист;\nmotox|Motocross rider|Мотокроссер; musclbeac|Muscle Beach|Качок с пляжа; juggalo|Juggalo|Джаггало; gay|Gay|Гей; dhill|Downhill rider|Даунхилл-райдер;\nepsilon|Epsilonist|Эпсилонист; acult|Altruist|Альтруист; breakdance|Breakdancer|Брейкдансер; fitness|Fitness|Фитнес; bodybuild|Bodybuilder|Бодибилдер;\npaparazzi|Paparazzi|Папарацци; hiker|Hiker|Пеший турист; clubcust|Club guest|Посетитель клуба; smartcaspat|Casino guest|Гость казино; scdressy|Dressy|Нарядный;\nbevhills|Rockford Hills|Житель Рокфорд-Хиллз; genhot|Hottie|Красотка; topless|Topless|Топлес; ktown|Koreatown|Житель Корея-тауна; rurclub|Country club|Сельский клуб;\nairworker|Airport worker|Работник аэропорта; ammucity|Ammu-Nation clerk|Продавец Ammu-Nation; armoured|Armoured guard|Инкассатор; armymech|Army mechanic|Армейский механик;\nautopsy|Coroner|Патологоанатом; autoshop|Mechanic|Автомеханик; barman|Barman|Бармен; bartender|Bartender|Бармен; baywatch|Lifeguard|Спасатель;\nblackops|Black Ops|Спецназ Black Ops; bouncer|Bouncer|Вышибала; busboy|Busboy|Помощник официанта; busker|Busker|Уличный музыкант; butler|Butler|Дворецкий;\nchef|Chef|Повар; chemsec|Chemical plant guard|Охрана химзавода; ciasec|IAA agent|Агент IAA; cntrybar|Country bar|Бармен (кантри); construct|Builder|Строитель;\ncop|Police|Полицейский; dealer|Dealer|Дилер; devhw|Developer|Программист; dockwork|Dock worker|Докер; doctor|Doctor|Доктор; dwservice|Service staff|Обслуживающий персонал;\nfactory|Factory worker|Рабочий завода; fiboffice|FIB office|Сотрудник FIB; fibsec|FIB security|Охрана FIB; fibmugger|FIB agent|Агент FIB; fireman|Firefighter|Пожарный;\ngaffer|Gaffer|Осветитель; gardener|Gardener|Садовник; garbage|Garbage man|Мусорщик; gentransport|Transport worker|Транспортник; hairdress|Hairdresser|Парикмахер;\nhwaycop|Highway patrol|Дорожный патруль; hooker|Hooker|Проститутка; highsec|Security|Охрана; janitor|Janitor|Уборщик; lathandy|Handyman|Разнорабочий;\nlifeinvad|Lifeinvader|Сотрудник Lifeinvader; linecook|Cook|Повар; lsmetro|Metro worker|Работник метро; maid|Maid|Горничная; mariachi|Mariachi|Мариачи;\nmarine|Marine|Морпех; migrant|Migrant|Мигрант; movprem|Premiere guest|Гость премьеры; movspace|Astronaut (movie)|Астронавт (кино); mime|Mime|Мим;\nparamedic|Paramedic|Медик; pilot|Pilot|Пилот; postal|Postman|Почтальон; prisguard|Prison guard|Тюремный охранник; prismuscl|Prisoner (muscle)|Заключённый-качок;\nprisoner|Prisoner|Заключённый; ranger|Park ranger|Рейнджер; robber|Robber|Грабитель; scientist|Scientist|Учёный; scrubs|Nurse|Медсестра;\nsecurity|Security|Охранник; sheriff|Sheriff|Шериф; shop|Shop clerk|Продавец; snowcop|Police (winter)|Полицейский (зима); strperf|Street performer|Уличный артист;\nstrpreach|Preacher|Уличный проповедник; strvend|Street vendor|Уличный торговец; stripper|Stripper|Стриптизёрша; swat|SWAT|Спецназ SWAT; sweatshop|Seamstress|Швея;\ntrucker|Trucker|Дальнобойщик; ups|Courier|Курьер; uscg|Coast guard|Береговая охрана; valet|Valet|Парковщик; waiter|Waiter|Официант; waretech|Warehouse|Кладовщик;\nwestsec|Security|Охранник; winclean|Window cleaner|Мойщик окон; xmech|Mechanic|Механик; casino|Casino staff|Персонал казино; clown|Clown|Клоун;\npestcont|Pest control|Дезинсектор; cop|Police|Полицейский; dockwork|Dock worker|Докер; beachbar|Beach bar|Бармен пляжа; bikerchic|Biker girl|Байкерша;\nballaeast|Ballas East|Баллас (Восток); ballaorig|Ballas Original|Баллас (Оригинал); ballasout|Ballas South|Баллас (Юг); ballas|Ballas|Баллас;\nfamilies|Families|Фэмилис; famca|Families Carson|Фэмилис (Карсон); famdnf|Families DNF|Фэмилис (DNF); famfor|Families Forum|Фэмилис (Форум);\nazteca|Aztecas|Ацтекас; mexgang|Mexican gang|Мексиканская банда; mexgoon|Vagos|Вагос; vagos|Vagos|Вагос; mexboss|Cartel boss|Босс картеля;\nsalvaboss|Marabunta boss|Босс Марабунты; salvagoon|Marabunta|Марабунта; lost|Lost MC|Лост МС; G:korean|Korean gang|Корейская банда (Кангпэ);\nkorlieut|Korean lieutenant|Корейский лейтенант; korboss|Korean boss|Корейский босс; armboss|Armenian boss|Армянский босс; armgoon|Armenian mob|Армянская мафия;\narmlieut|Armenian lieutenant|Армянский лейтенант; chiboss|Triad boss|Босс триады; chigoon|Triad|Триада; chicold|Triad enforcer|Боевик триады;\npologoon|Polo goon|Бандит в поло; strpunk|Street punk|Уличный панк; chemwork|Meth cook|Варщик; cartelguards|Cartel guard|Охрана картеля;\nalien|Alien|Пришелец; bankman|Banker|Банкир; bikehire|Bike hire|Прокат велосипедов; filmdirector|Director|Режиссёр; griff|Griff|Грифф; jesus|Jesus|Иисус;\njewelsec|Jewelry guard|Охрана ювелирного; jewelthief|Jewel thief|Ювелирный вор; partytarget|Party guest|Тусовщик; prolsec|Security|Охрана;\npromourn|Mourner|Скорбящий; rsranger|Ranger|Рейнджер; sbike|Biker|Байкер; staggrm|Groom|Жених; tattoo|Tattoo artist|Татуировщик; militarybum|Army bum|Бомж-вояка;\nspyactor|Spy actor|Актёр-шпион; spyactress|Spy actress|Актриса-шпионка; corpse|Corpse|Труп; zombie|Zombie|Зомби; princess|Princess|Принцесса; mani|Mani|Мани;\ncomjane|Jane|Джейн; baygor|Baygor|Бейгор; justin|Justin|Джастин; hippie|Hippie|Хиппи; cop|Police|Полицейский; dock|Dock worker|Докер; armymech|Army mechanic|Армейский механик");

	private static readonly Dictionary<string, string> Names = ParseNames("\nmichael|Майкл; franklin|Франклин; trevor|Тревор; lamar|Ламар; lester|Лестер; amanda|Аманда; jimmy|Джимми; tracy|Трейси; tracey|Трейси; dave|Дэйв;\nsteve|Стив; devin|Девин; wade|Уэйд; ron|Рон; floyd|Флойд; simeon|Симеон; stretch|Стретч; tonya|Тоня; denise|Дениз; nigel|Найджел; maude|Мод;\njosh|Джош; hao|Хао; martin|Мартин; madrazo|Мадрасо; patricia|Патрисия; molly|Молли; solomon|Соломон; tanisha|Таниша; beverly|Беверли; cletus|Клетус;\ndom|Дом; barry|Барри; agatha|Агата; lazlow|Лазлоу; omega|Омега; paige|Пейдж; packie|Пэки; rickie|Рики; taliana|Талиана; tom|Том; davis|Дэвис;\ntownley|Таунли; disanto|Де Санта; desanta|Де Санта; philips|Филипс; crest|Крест; norton|Нортон; haines|Хейнс; sanchez|Санчес; hugh|Хью; fabien|Фабьен;\nkaren|Карен; brad|Брэд; chengsr|Ченг-старший; cheng|Ченг; wei|Вэй; tao|Тао; mrs|Миссис; mr|Мистер; dr|Доктор; friedlander|Фридлендер; isiah|Айзек;\nabigail|Эбигейл; andreas|Андреас; ashley|Эшли; benny|Бенни; bride|Невеста; car|Машина; chef|Шеф; chrisformage|Крис Формаж; clay|Клэй; terry|Терри;\ngerald|Джеральд; hunter|Хантер; janet|Джанет; jay|Джей; jewel|Ювелир; johnny|Джонни; klebitz|Клебиц; kerry|Керри; mcintosh|Макинтош; maryann|Мэри-Энн;\nlacey|Лэйси; marnie|Марни; milton|Милтон; mrk|Мистер К; nervous|Нервный; oneil|О'Нил; ortega|Ортега; oscar|Оскар; priest|Священник; russian|Русский;\ndreyfuss|Дрейфус; talina|Талина; tenniscoach|Тренер по теннису; vagos|Вагос; zimbor|Зимбор; english|Английский; billionaire|Миллиардер; gunman|Стрелок;\ngoons|Громилы; cutscene|катсцена; agent|Агент; yusuf|Юсуф; miguel|Мигель; avon|Эйвон; hertz|Герц; moodyman|Муди; dre|Дре; sessanta|Сессанта;\nkdj|KDJ; anita|Анита; avery|Эйвери; pavel|Павел; tom|Том; casino|Казино; vincent|Винсент; jackie|Джеки; georgina|Джорджина; brucie|Бруси; charlie|Чарли;\nreed|Рид; dale|Дейл; floyd|Флойд; jimmyboston|Джимми Бостон; boston|Бостон; car3guy1|Парень с машиной; ballasog|Баллас OG; ballas|Баллас; ramp|Рэмпейдж");

	public static List<Entry> Peds
	{
		get
		{
			if (peds == null)
			{
				BuildPeds();
			}
			return peds;
		}
	}

	public static List<Entry> Vehicles
	{
		get
		{
			if (vehicles == null)
			{
				BuildVehicles();
			}
			return vehicles;
		}
	}

	public static Model ToModel(string name)
	{
		return new Model((int)HashOf(name));
	}

	public static uint HashOf(string name)
	{
		if (name != null && name.StartsWith("0x") && uint.TryParse(name.Substring(2), NumberStyles.HexNumber, null, out var result))
		{
			return result;
		}
		return StringHash.AtStringHash(name ?? "");
	}

	private static string Hex(uint h)
	{
		return "0x" + h.ToString("X8");
	}

	public static string PedLabel(string model)
	{
		if (pedByModel == null)
		{
			BuildPeds();
		}
		if (!pedByModel.TryGetValue(model, out var value))
		{
			return model;
		}
		return value.Label;
	}

	public static string VehicleLabel(string model)
	{
		if (vehicleByModel == null)
		{
			BuildVehicles();
		}
		if (!vehicleByModel.TryGetValue(model, out var value))
		{
			return model;
		}
		return value.Label;
	}

	public static List<Entry> Search(string query, bool vehicle, int max = 80)
	{
		string[] array = Norm(query).Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
		if (array.Length == 0)
		{
			return new List<Entry>();
		}
		string q = string.Join(" ", array);
		string[] stems = array.Select((string w) => (w.Length < 5 || !IsCyr(w)) ? w : w.Substring(0, w.Length - 1)).ToArray();
		return (from e in vehicle ? Vehicles : Peds
			where stems.All((string w) => e.Index.Contains(w))
			orderby Score(e, q), (!e.Curated) ? 1 : 0
			select e).ThenBy((Entry e) => e.Label, StringComparer.CurrentCultureIgnoreCase).Take(max).ToList();
	}

	private static int Score(Entry e, string q)
	{
		if (e.Model == q)
		{
			return 0;
		}
		if (e.Model.StartsWith(q))
		{
			return 1;
		}
		if (Norm(e.Label).StartsWith(q) || Norm(e.En).StartsWith(q) || Norm(e.Ru).StartsWith(q))
		{
			return 2;
		}
		return 3;
	}

	private static string Norm(string s)
	{
		return (s ?? "").ToLowerInvariant().Replace('ё', 'е').Replace('—', ' ')
			.Replace('_', ' ')
			.Trim();
	}

	private static bool IsCyr(string s)
	{
		return s.Any((char c) => c >= 'а' && c <= 'я');
	}

	private static void Finish(Entry e, string extra)
	{
		e.Index = Norm(e.Model + " " + e.Model.Replace("_", "") + " " + e.En + " " + e.Ru + " " + ToCyrillic(e.En) + " " + extra);
	}

	private static void BuildPeds()
	{
		List<Entry> list = new List<Entry>();
		HashSet<uint> hashSet = new HashSet<uint>();
		(string, string)[] pedCatalog = Lore.PedCatalog;
		for (int i = 0; i < pedCatalog.Length; i++)
		{
			(string, string) tuple = pedCatalog[i];
			uint item = StringHash.AtStringHash(tuple.Item1);
			if (hashSet.Add(item))
			{
				Entry entry = new Entry
				{
					Model = tuple.Item1,
					En = tuple.Item2,
					Curated = true
				};
				entry.Ru = RuFromModel(tuple.Item1) ?? tuple.Item2;
				Finish(entry, "gang банда");
				list.Add(entry);
			}
		}
		PedHash[] allModels = Ped.GetAllModels();
		foreach (PedHash pedHash in allModels)
		{
			uint num = (uint)pedHash;
			if (hashSet.Add(num))
			{
				string name = Enum.GetName(typeof(PedHash), pedHash);
				string text = ((name == null) ? null : DeriveModel(name, num));
				if ((text == null || !text.StartsWith("a_c_")) && (name == null || !Animals.Contains(name.ToLowerInvariant())) && Function.Call<bool>(Hash.IS_MODEL_IN_CDIMAGE, (int)num))
				{
					Entry entry2 = new Entry
					{
						Model = (text ?? Hex(num))
					};
					Describe(entry2, name, text);
					list.Add(entry2);
				}
			}
		}
		peds = list;
		pedByModel = new Dictionary<string, Entry>();
		foreach (Entry item2 in list)
		{
			if (!pedByModel.ContainsKey(item2.Model))
			{
				pedByModel[item2.Model] = item2;
			}
		}
		Log.Write(string.Format("Model catalog: {0} ped models, {1} without a name.", list.Count, list.Count((Entry e) => e.Model.StartsWith("0x"))));
	}

	private static string DeriveModel(string name, uint h)
	{
		Match match = AmbientName.Match(name);
		if (match.Success)
		{
			string text = $"{char.ToLowerInvariant(match.Groups[3].Value[0])}_{char.ToLowerInvariant(match.Groups[4].Value[0])}_{char.ToLowerInvariant(match.Groups[5].Value[0])}_{match.Groups[1].Value.ToLowerInvariant()}_{match.Groups[2].Value}";
			if (StringHash.AtStringHash(text) == h)
			{
				return text;
			}
		}
		string text2 = name.ToLowerInvariant();
		string text3 = (text2.EndsWith("cutscene") ? text2.Substring(0, text2.Length - 8) : text2);
		List<string> list = new List<string> { text3 };
		Match match2 = Regex.Match(text3, "^(.*?[a-z])(\\d+)$");
		if (match2.Success)
		{
			list.Add(match2.Groups[1].Value + "_" + match2.Groups[2].Value.PadLeft(2, '0'));
			list.Add(match2.Groups[1].Value + "_" + match2.Groups[2].Value);
			list.Add(match2.Groups[1].Value);
		}
		else
		{
			list.Add(text3 + "_01");
		}
		string[] prefixes = Prefixes;
		foreach (string text4 in prefixes)
		{
			foreach (string item in list)
			{
				if (StringHash.AtStringHash(text4 + item) == h)
				{
					return text4 + item;
				}
			}
		}
		return null;
	}

	private static void Describe(Entry e, string name, string model)
	{
		if (name == null)
		{
			e.En = (e.Ru = "#" + e.Model.Substring(2));
			Finish(e, "");
			return;
		}
		Match match = AmbientName.Match(name);
		string text = "";
		if (match.Success)
		{
			string text2 = match.Groups[1].Value.ToLowerInvariant();
			string value = match.Groups[2].Value;
			char type = match.Groups[3].Value[0];
			char num = match.Groups[4].Value[0];
			char c = match.Groups[5].Value[0];
			Words.TryGetValue(type + ":" + text2, out (string, string) value2);
			if (value2.Item1 == null)
			{
				Words.TryGetValue(text2, out value2);
			}
			string text3 = value2.Item1 ?? Pretty(match.Groups[1].Value);
			string text4 = value2.Item2 ?? text3;
			bool flag = num == 'F';
			bool flag2 = c == 'O';
			e.En = text3 + " " + value + (flag ? " (F)" : "") + (flag2 ? " (old)" : "");
			e.Ru = text4 + " " + value + (flag ? " (ж)" : "") + (flag2 ? " (пожил.)" : "");
			text = (flag ? "female женщина девушка " : "male мужчина парень ") + (flag2 ? "old пожилой старый " : ((c == 'Y') ? "young молодой " : "")) + TypeWords(type);
		}
		else
		{
			bool flag3 = name.EndsWith("Cutscene");
			string id = (flag3 ? name.Substring(0, name.Length - 8) : name);
			e.En = Pretty(id) + (flag3 ? " (cutscene)" : "");
			e.Ru = NameToRussian(Pretty(id)) + (flag3 ? " (катсцена)" : "");
			text = ((model != null && model.StartsWith("mp_")) ? "online онлайн" : "story сюжет");
		}
		Finish(e, text);
	}

	private static string TypeWords(char type)
	{
		return type switch
		{
			'G' => "gang банда",
			'S' => "service служба работа",
			'U' => "unique особый",
			_ => "street прохожий",
		};
	}

	private static string RuFromModel(string model)
	{
		string[] array = model.Split('_');
		if (array.Length < 4)
		{
			return null;
		}
		string text = array[3];
		if (!Words.TryGetValue(char.ToUpperInvariant(array[0][0]) + ":" + text, out (string, string) value) && !Words.TryGetValue(text, out value))
		{
			return null;
		}
		bool flag = array[1] == "f";
		return value.Item2 + ((array.Length > 4) ? (" " + array[4]) : "") + (flag ? " (ж)" : "");
	}

	private static string Pretty(string id)
	{
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < id.Length; i++)
		{
			char c = id[i];
			if (i > 0 && ((char.IsUpper(c) && (char.IsLower(id[i - 1]) || (i + 1 < id.Length && char.IsLower(id[i + 1]) && char.IsUpper(id[i - 1])))) || (char.IsDigit(c) && !char.IsDigit(id[i - 1]))))
			{
				stringBuilder.Append(' ');
			}
			stringBuilder.Append((i == 0) ? char.ToUpperInvariant(c) : c);
		}
		return stringBuilder.ToString();
	}

	private static string NameToRussian(string en)
	{
		return string.Join(" ", en.Split(' ').Select(delegate(string w)
		{
			string key = w.ToLowerInvariant();
			if (Names.TryGetValue(key, out var value))
			{
				return value;
			}
			if (Words.TryGetValue(key, out (string, string) value2))
			{
				return value2.Item2;
			}
			if (w.All(char.IsDigit))
			{
				return w;
			}
			string text = ToCyrillic(w);
			return (text.Length <= 0) ? text : (char.ToUpperInvariant(text[0]) + text.Substring(1));
		}));
	}

	private static string ToCyrillic(string s)
	{
		s = (s ?? "").ToLowerInvariant();
		StringBuilder stringBuilder = new StringBuilder();
		int num = 0;
		while (num < s.Length)
		{
			bool flag = false;
			(string, string)[] translit = Translit;
			for (int i = 0; i < translit.Length; i++)
			{
				(string, string) tuple = translit[i];
				if (string.CompareOrdinal(s, num, tuple.Item1, 0, tuple.Item1.Length) == 0)
				{
					stringBuilder.Append(tuple.Item2);
					num += tuple.Item1.Length;
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				stringBuilder.Append(s[num]);
				num++;
			}
		}
		return stringBuilder.ToString();
	}

	private static void BuildVehicles()
	{
		List<Entry> list = new List<Entry>();
		HashSet<uint> hashSet = new HashSet<uint>();
		VehicleHash[] allModels = Vehicle.GetAllModels();
		foreach (VehicleHash vehicleHash in allModels)
		{
			uint h = (uint)vehicleHash;
			if (!hashSet.Add(h))
			{
				continue;
			}
			Model vehicleModel = new Model((int)h);
			VehicleClass modelClass = Vehicle.GetModelClass(vehicleModel);
			if (!NoGangCars.Contains(modelClass))
			{
				string name2 = Enum.GetName(typeof(VehicleHash), vehicleHash);
				string text = Vehicle.GetModelDisplayName(vehicleModel) ?? "";
				string name = new string[2]
				{
					name2?.ToLowerInvariant(),
					text.ToLowerInvariant()
				}.FirstOrDefault((string n) => !string.IsNullOrEmpty(n) && StringHash.AtStringHash(n) == h);
				string text2 = Game.GetLocalizedString(text);
				if (string.IsNullOrEmpty(text2) || text2 == "NULL")
				{
					text2 = null;
				}
				string text3 = ((Loc.GameIsRussian || text2 == null) ? Pretty(name2 ?? text) : text2);
				Entry entry = new Entry
				{
					Model = (name ?? Hex(h)),
					En = text3,
					Ru = ((Loc.GameIsRussian && text2 != null) ? text2 : text3),
					Curated = Lore.VehicleCatalog.Any(((string model, string label) v) => v.model == name)
				};
				ClassNames.TryGetValue(modelClass, out (string, string) value);
				Finish(entry, text + " " + name2 + " " + value.Item1 + " " + value.Item2);
				list.Add(entry);
			}
		}
		vehicles = list;
		vehicleByModel = new Dictionary<string, Entry>();
		foreach (Entry item in list)
		{
			if (!vehicleByModel.ContainsKey(item.Model))
			{
				vehicleByModel[item.Model] = item;
			}
		}
		Log.Write($"Model catalog: {list.Count} vehicle models.");
	}

	private static Dictionary<string, (string en, string ru)> Parse(string data)
	{
		return (from s in data.Split(';')
			select s.Trim().Split('|') into p
			where p.Length == 3
			group p by p[0].Trim()).ToDictionary((IGrouping<string, string[]> g) => g.Key, (IGrouping<string, string[]> g) => (g.First()[1].Trim(), g.First()[2].Trim()));
	}

	private static Dictionary<string, string> ParseNames(string data)
	{
		return (from s in data.Split(';')
			select s.Trim().Split('|') into p
			where p.Length == 2
			group p by p[0].Trim()).ToDictionary((IGrouping<string, string[]> g) => g.Key, (IGrouping<string, string[]> g) => g.First()[1].Trim());
	}
}
