using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using GTA;
using GTA.Native;
using GSSI.Core;
using GSSI.Gangs;
using GSSI.Ui;

namespace GSSI;

public static class LiveStream
{
	private class Msg
	{
		public string User;

		public string Text;

		public string Emo;

		public string Badge;

		public Col Color;

		public float At;

		public bool Deleted;
	}

	private class Heart
	{
		public float X;

		public float Y;

		public float Born;

		public float Life;

		public float Size;

		public float Phase;

		public string Emo;
	}

	private class Dono
	{
		public string User;

		public string Text;

		public int Amount;

		public float At;
	}

	private static readonly Random rnd = new Random();

	private static bool live;

	private static float startedAt;

	private static float endsAt;

	private static float viewers;

	private static float peak;

	private static float hype;

	private static float nextChat;

	private static float nextHeart;

	private static float nextScan;

	private static float nextPrune;

	private static float lastBanner;

	private static float nextEvent;

	private static float killCrowd;

	private static float lastKillAt;

	private static bool wasArmed;

	private static readonly int Unarmed = -1569615261;

	private static float diedAt;

	private const float AfterDeath = 10f;

	private static int earned;

	private static int kills;

	private static readonly List<Msg> chat = new List<Msg>();

	private static readonly List<(float at, Msg msg)> queued = new List<(float, Msg)>();

	private static readonly List<Heart> hearts = new List<Heart>();

	private static readonly Queue<Dono> donos = new Queue<Dono>();

	private static Dono dono;

	private static readonly HashSet<int> seenDead = new HashSet<int>();

	private static readonly Queue<string> recent = new Queue<string>();

	private static readonly Queue<string> recentNicks = new Queue<string>();

	public static string Key = "J";

	private static Settings S;

	private static readonly Col[] Palette = new Col[10]
	{
		new Col(255, 80, 80),
		new Col(255, 160, 60),
		new Col(255, 220, 70),
		new Col(120, 220, 90),
		new Col(70, 200, 160),
		new Col(80, 180, 255),
		new Col(140, 130, 255),
		new Col(200, 110, 255),
		new Col(255, 110, 200),
		new Col(160, 230, 255)
	};

	private static readonly string[] NickA = new string[40]
	{
		"night", "pixel", "drift", "ghost", "neon", "vinewood", "sandy", "grove", "lucky", "cyber",
		"mango", "frosty", "turbo", "silent", "chill", "retro", "cosmic", "ocean", "midnight", "blaze",
		"lazy", "happy", "wild", "salty", "foxy", "big", "lil", "mr", "its", "real",
		"sleepy", "spicy", "crispy", "rusty", "golden", "velvet", "tiny", "mega", "crazy", "quiet"
	};

	private static readonly string[] NickB = new string[35]
	{
		"wolf", "fox", "rider", "king", "queen", "sniper", "panda", "tiger", "owl", "cat",
		"boi", "hunter", "dude", "shark", "raven", "bear", "ninja", "viking", "gecko", "bandit",
		"racer", "drifter", "potato", "noodle", "moth", "goose", "kiwi", "taco", "pickle", "falcon",
		"otter", "bagel", "lynx", "comet", "toast"
	};

	private static readonly string[] NickC = new string[22]
	{
		"", "", "", "_", "77", "2009", "_ttv", "xx", "99", "_gg",
		"1337", "_yt", "0", "13", "_live", "_irl", "777", "_v2", "_x", "42",
		"2k", "_fr"
	};

	private static readonly string[] NickRu = new string[30]
	{
		"Санёк", "Димон", "Котейка", "Лиса_в_кедах", "Пельмень", "Бобр_Добр", "Тёма", "Виталя", "Ангелина", "Настюша",
		"Кузя", "Дед_Инсайд", "Морковка", "Бублик", "Гоша", "Шаурма_Лорд", "Маринка", "Ёжик", "Ванёк", "Серёга",
		"Колян", "Мандаринка", "Тапок", "Кефир", "Батон", "Сырник", "Жека", "Ленусик", "Борщ", "Кактус"
	};

	private static readonly string[] Mood = new string[20]
	{
		"fire", "skull", "joy", "rofl", "eyes", "hundred", "goat", "heart", "sparkles", "cool",
		"mindblown", "clap", "salute", "zap", "crown", "cold", "cry", "wow", "boom", "muscle"
	};

	private static readonly (string[] en, string[] ru) Tags = (en: new string[7] { "chat ", "bro ", "yo ", "ok ", "lol ", "nah ", "wait " }, ru: new string[7] { "чат ", "бро ", "йоу ", "ну ", "ахах ", "не ну ", "стоп " });

	private static readonly (string[] en, string[] ru) Tails = (en: new string[7] { " lol", " fr", " ngl", " tbh", " xd", " lmao", " no cap" }, ru: new string[7] { " ахах", " реально", " кста", " имхо", " хд", " лол", " отвечаю" });

	private static readonly (string en, string ru, string emo)[] Crave = new(string, string, string)[19]
	{
		("when's the next one?", "когда следующий?", "eyes"),
		("we came for blood", "мы пришли за жестью", "skull"),
		("chat is getting bored", "чат скучает", "sweat"),
		("find someone already", "найди уже кого-нибудь", "eyes"),
		("don't be soft today", "ты чего такой добрый сегодня", "cold"),
		("do something", "давай уже", "zap"),
		("we didn't come for a walk", "мы не на прогулку пришли", "skull"),
		("boring... give us more", "скучно, дай жести", "sweat"),
		("no mercy today?", "сегодня без пощады?", "cold"),
		("dono for the next one", "донат за следующего", "money"),
		("that guy over there", "вон тот, справа", "eyes"),
		("pick someone, anyone", "выбери любого", "target"),
		("chat wants action", "чат хочет движа", "fire"),
		("i paid for violence", "я плачу за жесть", "money"),
		("go go go", "погнали", "rocket"),
		("stop walking, start hunting", "хватит гулять, начинай охоту", "target"),
		("someone's gonna regret walking here", "кто-то пожалеет, что гулял тут", "skull"),
		("someone is gonna get it", "сейчас кому-то прилетит", "eyes"),
		("i smell action", "чую движуху", "eyes")
	};

	private static readonly (string en, string ru, string emo)[] Idle = new(string, string, string)[70]
	{
		("hi chat", "всем привет", "wave"),
		("yo", "здарова", "wave"),
		("first time here", "первый раз тут", "eyes"),
		("hey hey", "приветики", "wave"),
		("hello from Texas", "привет из Казани", "wave"),
		("watching from London", "смотрю из Питера", "tv"),
		("greetings from Ohio", "привет с Новосиба", "wave"),
		("hi from Toronto", "привет из Минска", "wave"),
		("Florida in the chat", "Екб на связи", "wave"),
		("Sydney says hi", "Алматы на месте", "wave"),
		("W stream", "кайф стрим", "fire"),
		("the vibe is immaculate", "вайб топ", "sparkles"),
		("just got here, what did i miss", "только зашёл, что было?", "popcorn"),
		("lurking", "просто смотрю", "eyes"),
		("lock in", "собрался", "muscle"),
		("we chilling", "чилим", "cool"),
		("following rn", "подписался", "heart"),
		("love the stream", "обожаю стрим", "pinkheart"),
		("streamer is goated", "стример легенда", "goat"),
		("he's cooking", "он готовит", "fire"),
		("aura +1000", "аура +1000", "sparkles"),
		("let him cook", "дайте ему поготовить", "fire"),
		("calm before the storm", "затишье перед бурей", "eyes"),
		("los santos at night hits different", "ночной лос-сантос это база", "star"),
		("nice car", "тачка огонь", "car"),
		("drive safe lol", "аккуратнее на дороге", "sweat"),
		("hydrate streamer", "стример, попей водички", "pray"),
		("gm", "доброе утро", "smile"),
		("gn chat", "всем спокойной ночи", "wave"),
		("this is my comfort stream", "мой любимый стрим", "heart"),
		("mods are sleeping", "модеры спят", "eyes"),
		("clip that", "клипните это", "camera"),
		("no way", "да ладно", "wow"),
		("chat be nice", "чат, без токсика", "handshake"),
		("who else watching at 3am", "кто ещё смотрит в 3 ночи", "eyes"),
		("100% real footage", "кадры 100% реальные", "tv"),
		("rate the fit", "оцените прикид", "cool"),
		("big fan", "большой фанат", "star"),
		("we're so back", "мы вернулись", "rocket"),
		("main character energy", "энергия главного героя", "crown"),
		("brain on max", "мозг на максимум", "brain"),
		("o7", "о7", "salute"),
		("respect", "уважение", "salute"),
		("sheesh", "шиииш", "cold"),
		("that's so tuff", "это жёстко", "cold"),
		("how long you been streaming?", "давно стримишь?", "eyes"),
		("what's the plan today", "какой план на сегодня?", "brain"),
		("my mom is watching too", "мама тоже смотрит", "heart"),
		("skipping homework for this", "забил на домашку ради этого", "sweat"),
		("on my lunch break watching", "смотрю в обед", "popcorn"),
		("streamer pls say hi", "стример, передай привет", "pray"),
		("bro walks like a boss", "походка босса", "cool"),
		("can't stop watching", "не могу оторваться", "eyes"),
		("shoutout to the mods", "респект модерам", "salute"),
		("this is so chill", "так уютно тут", "smile"),
		("lowkey addicted", "кажется, я подсел", "sweat"),
		("hi from my phone", "смотрю с телефона", "wave"),
		("tell me you're not scared", "скажи, что не страшно", "sweat"),
		("the hood is calm today", "в районе тихо сегодня", "eyes"),
		("bro is on patrol", "брат на патруле", "cool"),
		("damn this is good", "чёрт, как же хорошо", "fire"),
		("holy sh*t the details", "ох*еть детализация", "mindblown"),
		("this sh*t is wild", "это пи*дец как круто", "skull"),
		("ain't no way bro", "да не может быть", "wow"),
		("real ones are here early", "настоящие пришли заранее", "salute"),
		("sub goal when?", "когда цель по донатам?", "money"),
		("brb snacks", "отойду за чипсами", "popcorn"),
		("back, what happened", "вернулся, что было?", "eyes"),
		("who's the guy in the hoodie", "кто этот в худи?", "eyes"),
		("chat, he's locked in", "чат, он собран", "muscle")
	};

	private static readonly (string en, string ru, string emo)[] Hype = new(string, string, string)[63]
	{
		("MORE", "ЕЩЁ", "fire"),
		("again", "ещё раз", "boom"),
		("don't stop", "не останавливайся", "zap"),
		("NEXT", "СЛЕДУЮЩЕГО", "skull"),
		("harder", "жёстче", "cold"),
		("that's what we pay for", "вот за это донатим", "money"),
		("more, more, more", "ещё, ещё, ещё", "fire"),
		("who's next", "кто следующий", "eyes"),
		("now that's a show", "вот это шоу", "popcorn"),
		("finally some action", "наконец-то движ", "zap"),
		("he didn't even see it coming", "он даже не понял", "skull"),
		("brutal", "жестоко", "cold"),
		("chat wants another", "чат хочет ещё", "fire"),
		("MLG", "MLG", "target"),
		("360 NO SCOPE", "360 НОУСКОУП", "target"),
		("HEADSHOT", "ХЕДШОТ", "target"),
		("insane", "имба", "fire"),
		("clip it", "клипайте", "camera"),
		("WWWW", "WWWW", "fire"),
		("W", "W", null),
		("he's HIM", "он ОН", "skull"),
		("aim is crazy", "аим нереальный", "target"),
		("no shot", "не может быть", "mindblown"),
		("EZ", "изи", "cool"),
		("clean", "чисто", "sparkles"),
		("goated", "легенда", "goat"),
		("bro is locked in", "брат собрался", "muscle"),
		("aura farming", "фармит ауру", "sparkles"),
		("cinema", "кино", "popcorn"),
		("absolute cinema", "это кино", "popcorn"),
		("POG", "ПОГ", "mindblown"),
		("reaction time is unreal", "реакция бешеная", "zap"),
		("crazy", "жесть", "boom"),
		("did you see that", "видели?!", "eyes"),
		("bro has no chill", "братан без тормозов", "fire"),
		("flawless", "без единой ошибки", "gem"),
		("cold blooded", "хладнокровно", "cold"),
		("that was smooth", "плавно", "ok"),
		("too easy", "слишком легко", "cool"),
		("ggs", "гг вп", "handshake"),
		("insane clutch", "клатч", "trophy"),
		("+1000 aura", "+1000 ауры", "sparkles"),
		("holy sh*t", "ох*еть", "mindblown"),
		("what the f***", "какого х*ра", "skull"),
		("f***ing clean", "бл*ть, как чисто", "sparkles"),
		("damn son", "ну ты даёшь", "fire"),
		("sh*t that was fast", "е*ать, как быстро", "zap"),
		("wtf was that", "что это было", "mindblown"),
		("f*** yeah", "з*ебись", "muscle"),
		("bro is a f***ing menace", "он, бл*, монстр", "skull"),
		("deleted", "удалён", "skull"),
		("rip bozo", "покойся с миром", "skull"),
		("1 tap", "с одного", "target"),
		("no mercy", "без пощады", "cold"),
		("that's tuff", "жёстко", "cold"),
		("replay that", "повтор!", "camera"),
		("chat is going crazy", "чат сходит с ума", "fire"),
		("not even close", "даже близко не было", "cool"),
		("speed", "скорость", "zap"),
		("bro blinked and won", "моргнул и победил", "eyes"),
		("thats a highlight", "это в хайлайты", "trophy"),
		("put that in the montage", "в монтаж это", "camera"),
		("john wick moment", "момент джона уика", "gun")
	};

	private static readonly (string en, string ru, string emo)[] Streak = new(string, string, string)[18]
	{
		("DON'T STOP NOW", "НЕ ОСТАНАВЛИВАЙСЯ", "fire"),
		("THIS IS WHAT WE CAME FOR", "ВОТ ЗА ЭТИМ МЫ ПРИШЛИ", "skull"),
		("MORE MORE MORE", "ЕЩЁ ЕЩЁ ЕЩЁ", "boom"),
		("WHAT", "ЧТО", "mindblown"),
		("THIS IS INSANE", "ЭТО БЕЗУМИЕ", "fire"),
		("UNSTOPPABLE", "ЕГО НЕ ОСТАНОВИТЬ", "rocket"),
		("GOAT GOAT GOAT", "ЛЕГЕНДА", "goat"),
		("CLIP IT NOW", "КЛИПАЙТЕ СРОЧНО", "camera"),
		("chat we're witnessing history", "чат, это история", "trophy"),
		("MVP", "MVP", "crown"),
		("nah he's built different", "он из другого теста", "flex"),
		("king of los santos", "король лос-сантоса", "crown"),
		("HOLY SH*T", "ОХ*ЕТЬ", "mindblown"),
		("WHAT THE F***", "ЧТО ЗА Х*РНЯ", "skull"),
		("nobody can stop him", "его никто не остановит", "rocket"),
		("this is a massacre", "это разнос", "boom"),
		("send help lol", "вызывайте подмогу", "joy"),
		("the whole hood is shaking", "весь район трясётся", "boom")
	};

	private static readonly (string en, string ru, string emo)[] Suspect = new(string, string, string)[22]
	{
		("oh he pulled it out", "оу, он достал ствол", "eyes"),
		("what is he doing", "что он задумал", "eyes"),
		("chat i think it's starting", "чат, кажется, начинается", "eyes"),
		("is he serious?", "он серьёзно?", "wow"),
		("something's about to happen", "сейчас что-то будет", "eyes"),
		("don't look away", "не отворачивайтесь", "eyes"),
		("he picked someone", "он кого-то выбрал", "target"),
		("i don't like this", "мне не по себе", "sweat"),
		("is this what i think it is", "это то, о чём я думаю?", "eyes"),
		("uh oh", "ой-ой", "sweat"),
		("here we go", "понеслась", "eyes"),
		("nobody move lol", "всем замереть", "eyes"),
		("my heart is racing", "сердце колотится", "sweat"),
		("put it away man", "убери, чувак", "pray"),
		("who's the unlucky one", "кому сегодня не повезёт", "skull"),
		("finally", "наконец-то", "fire"),
		("oh no oh no", "ой нет, ой нет", "scream"),
		("chat get ready", "чат, готовьтесь", "popcorn"),
		("he's not bluffing", "он не блефует", "cold"),
		("look at his hands", "смотрите на руки", "eyes"),
		("this is the part i came for", "вот ради этого я тут", "eyes"),
		("silence in chat", "тишина в чате", "eyes")
	};

	private static readonly (string en, string ru, string emo)[] Shock = new(string, string, string)[28]
	{
		("this is staged", "это постановка", "eyes"),
		("they're actors", "там актёры", "eyes"),
		("fake", "фейк", null),
		("i'm shaking", "меня трясёт", "scream"),
		("why am i watching this", "зачем я это смотрю", "cry"),
		("i'm out", "я ушёл", "wave"),
		("leaving, this is too much", "ухожу, это перебор", "wave"),
		("is anyone recording this", "кто-нибудь записывает?", "camera"),
		("reported", "кинул репорт", null),
		("this can't be real", "этого не может быть", "wow"),
		("i feel sick", "мне плохо", "cold"),
		("chat what is wrong with you", "чат, что с вами не так", "wow"),
		("someone stop him", "остановите его кто-нибудь", "pray"),
		("i didn't sign up for this", "я на такое не подписывался", "sweat"),
		("my hands are shaking", "руки трясутся", "sweat"),
		("this is a crime", "это преступление", null),
		("police are on the way i hope", "надеюсь, полиция уже едет", "pray"),
		("i can't look", "не могу смотреть", "cry"),
		("WHAT DID I JUST SEE", "ЧТО Я СЕЙЧАС УВИДЕЛ", "scream"),
		("no no no no", "нет нет нет нет", "scream"),
		("how is this still live", "как это до сих пор в эфире", "wow"),
		("people in chat are sick", "люди в чате больные", null),
		("i'm calling someone", "я звоню куда надо", null),
		("this is real, oh god", "это реально, боже", "scream"),
		("i'll never sleep again", "я теперь не усну", "cry"),
		("unfollowed", "отписался", null),
		("how many is that now", "сколько уже?", "wow"),
		("it keeps going", "это не прекращается", "cry")
	};

	private static readonly (string en, string ru, string emo)[] Sick = new(string, string, string)[18]
	{
		("i live for this", "я ради этого живу", "fire"),
		("best thing i've seen all year", "лучшее за год", "trophy"),
		("finally a real stream", "наконец-то настоящий стрим", "fire"),
		("this is what i pay my internet for", "вот за это я плачу за интернет", "money"),
		("my favorite streamer", "мой любимый стример", "heart"),
		("i'm so happy rn", "я так счастлив сейчас", "smile"),
		("chat we're eating today", "чат, сегодня пируем", "fire"),
		("again again again", "ещё ещё ещё", "boom"),
		("i want more", "хочу ещё", "eyes"),
		("don't let them go", "никого не отпускай", "cold"),
		("the shocked ones can leave", "кто в шоке, на выход", "wave"),
		("this is art", "это искусство", "sparkles"),
		("i'm gonna rewatch this", "буду пересматривать", "camera"),
		("best day of my life", "лучший день в жизни", "crown"),
		("he's an artist", "он художник", "sparkles"),
		("cry about it", "плачьте дальше", "joy"),
		("ignore the snowflakes", "не слушай неженок", "cold"),
		("more for the people", "ещё, народ просит", "fire")
	};

	private static readonly (string en, string ru)[] CheerWave = new(string, string)[6]
	{
		("MORE", "ЕЩЁ"),
		("AGAIN", "ЕЩЁ РАЗ"),
		("NEXT", "СЛЕДУЮЩЕГО"),
		("KEKW", "KEKW"),
		("YESSS", "ДААА"),
		("W", "W")
	};

	private static readonly (string en, string ru)[] ShockWave = new(string, string)[6]
	{
		("D:", "D:"),
		("?????", "?????"),
		("WHAT", "ЧТО"),
		("NO", "НЕТ"),
		("monkaS", "monkaS"),
		("...", "...")
	};

	private static readonly (string en, string ru, string emo)[] OffTopic = new(string, string, string)[12]
	{
		("what's the song?", "что за трек?", null),
		("where are you from?", "ты откуда?", null),
		("how old are you?", "сколько тебе лет?", null),
		("what part of town is this", "это какой район?", null),
		("did you eat today", "ты ел сегодня?", null),
		("what are you streaming from", "с чего стримишь?", null),
		("when's the next stream", "когда следующий стрим?", null),
		("is that your car", "это твоя тачка?", "car"),
		("what time is it there", "сколько у тебя времени?", null),
		("do you have a dog", "у тебя есть собака?", null),
		("what's your favorite food", "любимая еда?", null),
		("can you read my message", "прочитай моё сообщение", "pray")
	};

	private static readonly string[] EmotesEn = new string[16]
	{
		"KEKW", "LUL", "monkaS", "Pog", "OMEGALUL", "Sadge", "PepeHands", "5Head", "D:", "lmaooo",
		"????", "!!!!", "...", "xdd", "hahaha", ":)"
	};

	private static readonly string[] EmotesRu = new string[16]
	{
		"KEKW", "LUL", "monkaS", "Pog", "OMEGALUL", "Sadge", "PepeHands", "ахахахах", ")))", "????",
		"!!!!", "...", "хаха", "ору", "жиза", "ппц"
	};

	private static readonly (string en, string ru)[] Pasta = new(string, string)[5]
	{
		("if he gets 10 more i'm buying a lottery ticket", "если он сделает ещё 10, я покупаю лотерейный билет"),
		("this chat is the reason aliens don't visit us", "из-за этого чата пришельцы к нам не прилетают"),
		("my therapist is gonna hear about this", "мой психолог об этом узнает"),
		("type 1 if you're watching from work", "пишите 1, если смотрите с работы"),
		("this stream is sponsored by bad decisions", "спонсор стрима: плохие решения")
	};

	private static readonly (int who, string en, string ru)[][] Arguments = new(int, string, string)[15][]
	{
		new(int, string, string)[4]
		{
			(0, "how is this allowed", "как это вообще разрешено"),
			(1, "@{0} then leave", "@{0} ну так вали"),
			(0, "@{1} you're the problem", "@{1} ты и есть проблема"),
			(3, "@{0} @{1} chill or timeout", "@{0} @{1} успокоились, иначе бан")
		},
		new(int, string, string)[3]
		{
			(0, "it's staged, they're actors", "это постановка, там актёры"),
			(1, "@{0} yeah sure, actors", "@{0} ага, актёры, конечно"),
			(2, "@{0} @{1} you're both annoying", "@{0} @{1} вы оба душные")
		},
		new(int, string, string)[3]
		{
			(0, "streamer is a psycho", "стример психопат"),
			(1, "@{0} and you're watching", "@{0} а ты смотришь"),
			(0, "@{1} so are you", "@{1} ты тоже")
		},
		new(int, string, string)[3]
		{
			(0, "someone call the cops", "вызовите кто-нибудь полицию"),
			(1, "@{0} they're not coming lol", "@{0} никто не приедет ахах"),
			(2, "@{0} already called. kidding", "@{0} уже позвонил. шучу")
		},
		new(int, string, string)[3]
		{
			(0, "who even donates to this??", "кто вообще на это донатит??"),
			(1, "@{0} me. and i'll do it again", "@{0} я. и ещё задоначу"),
			(0, "@{1} sick", "@{1} больной")
		},
		new(int, string, string)[3]
		{
			(0, "chat you're all insane", "чат, вы все больные"),
			(1, "@{0} says the guy in chat", "@{0} сказал чел из чата"),
			(2, "KEKW", "KEKW")
		},
		new(int, string, string)[3]
		{
			(0, "i'm reporting this", "кидаю репорт"),
			(1, "@{0} report doesn't work here lol", "@{0} репорты тут не работают"),
			(0, "@{1} we'll see", "@{1} посмотрим")
		},
		new(int, string, string)[3]
		{
			(0, "first time here, wtf is this", "я тут первый раз, что это вообще"),
			(1, "@{0} welcome lol", "@{0} добро пожаловать"),
			(2, "@{0} you'll get used to it", "@{0} привыкнешь")
		},
		new(int, string, string)[3]
		{
			(0, "mods ban the crybabies", "модеры, баньте нытиков"),
			(3, "@{0} working on it", "@{0} работаем"),
			(1, "@{0} rat", "@{0} крыса")
		},
		new(int, string, string)[3]
		{
			(0, "bet he gets 5 more", "спорим, ещё 5 будет"),
			(1, "@{0} 10 easy", "@{0} легко 10"),
			(0, "@{1} deal", "@{1} забились")
		},
		new(int, string, string)[3]
		{
			(0, "my little brother is watching this", "у меня младший брат это смотрит"),
			(1, "@{0} send him to bed lol", "@{0} отправь его спать"),
			(2, "@{0} bad parenting", "@{0} воспитание на высоте")
		},
		new(int, string, string)[3]
		{
			(0, "this is why the city is like this", "вот поэтому город такой"),
			(1, "@{0} the city was always like this", "@{0} город всегда таким был"),
			(0, "@{1} not like this", "@{1} не настолько")
		},
		new(int, string, string)[3]
		{
			(0, "unmod {1}", "снимите модерку с {1}"),
			(1, "@{0} i'm not even a mod", "@{0} я вообще не модер"),
			(2, "@{0} @{1} lmao", "@{0} @{1} ору")
		},
		new(int, string, string)[3]
		{
			(0, "stop spamming F", "хватит спамить"),
			(1, "@{0} no", "@{0} нет"),
			(2, "@{0} F", "@{0} F")
		},
		new(int, string, string)[3]
		{
			(0, "how do people find this stream", "как люди вообще находят этот стрим"),
			(1, "@{0} same way you did", "@{0} так же, как ты"),
			(0, "@{1} fair", "@{1} справедливо")
		}
	};

	private static readonly (string en, string ru)[] Spam = new(string, string)[8]
	{
		("free viewers, check my profile", "бесплатные зрители, смотрите профиль"),
		("selling accounts dm me", "продаю аккаунты, пишите в лс"),
		("join my channel for more", "заходите ко мне на канал"),
		("FOLLOW FOR FOLLOW", "ВЗАИМНАЯ ПОДПИСКА"),
		("aaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "аааааааааааааааааааааааааааааа"),
		("streamer is a loser lmao", "стример лох ахах"),
		("i know where this is, i'm coming", "я знаю, где это, еду"),
		("CAPS LOCK IS CRUISE CONTROL FOR COOL", "КАПС ЭТО КРУТО")
	};

	private static readonly (string en, string ru)[] ModLines = new(string, string)[4]
	{
		("@{0} timed out (10m)", "@{0} таймаут (10 мин)"),
		("@{0} warning", "@{0} предупреждение"),
		("@{0} banned", "@{0} забанен"),
		("no links, no spam. @{0} bye", "без спама. @{0} пока")
	};

	private static readonly string[] ModsEn = new string[3] { "night_watch_mod", "chatwarden", "the_janitor" };

	private static readonly string[] ModsRu = new string[3] { "Смотритель", "Модер_Сеня", "Дворник" };

	private static readonly (string en, string ru, string emo)[] Death = new(string, string, string)[32]
	{
		("F", "F", null),
		("F", "F", "salute"),
		("FFFFF", "FFFFF", null),
		("press F", "жмите F", "pray"),
		("chat spam F", "чат, спамим F", "salute"),
		("NOOOO", "НЕЕЕТ", "scream"),
		("rip streamer", "покойся, стример", "skull"),
		("he's done", "ему конец", "skull"),
		("stream's over chat", "чат, стрим всё", "cry"),
		("that's karma", "это карма", "eyes"),
		("live by the gun...", "кто с мечом придёт...", "gun"),
		("clip his last moment", "клипните последний момент", "camera"),
		("who's gonna stream now", "кто теперь стримить будет", "cry"),
		("worth it", "оно того стоило", "salute"),
		("legends never die", "легенды не умирают", "crown"),
		("oof", "уф", "wow"),
		("good run", "хороший был забег", "trophy"),
		("we'll miss you", "будем скучать", "cry"),
		("he got what he deserved", "получил по заслугам", "eyes"),
		("damn, so fast", "чёрт, так быстро", "wow"),
		("bro is gone", "брат ушёл", "cry"),
		("f*** no", "бл*ть, нет", "scream"),
		("GG", "гг", "salute"),
		("rest easy king", "спи спокойно, король", "crown"),
		("that was the best stream ever", "это был лучший стрим", "heart"),
		("not like this", "только не так", "cry"),
		("someone call 911 lol", "вызовите скорую ахах", "joy"),
		("the hood got him", "район его забрал", "skull"),
		("sh*t, he's down", "е*ать, он лёг", "skull"),
		("o7 streamer", "о7 стример", "salute"),
		("i'm not crying you're crying", "я не плачу, это ты плачешь", "cry"),
		("end of an era", "конец эпохи", "salute")
	};

	private static readonly (string en, string ru, string emo)[] DonoText = new(string, string, string)[22]
	{
		("for the next one", "на следующего", null),
		("make the next one worse", "следующего жёстче", null),
		("for the brutality", "за жестокость", null),
		("don't you dare stop", "только не останавливайся", null),
		("more of this", "больше такого", null),
		("for the gas money", "на бензин", null),
		("keep it up!", "так держать!", null),
		("best stream tonight", "лучший стрим сегодня", null),
		("buy yourself something nice", "купи себе что-нибудь", null),
		("that play was worth it", "этот момент того стоил", null),
		("love from chat", "любовь от чата", null),
		("for the new car", "на новую тачку", null),
		("hydrate pls", "попей водички", null),
		("that was insane", "это было безумие", null),
		("first dono, be nice", "мой первый донат", null),
		("W streamer", "лучший стример", null),
		("for the ammo", "на патроны", null),
		("that was f***ing sick", "это было ох*енно", null),
		("from your biggest fan", "от главного фаната", null),
		("say hi to my brother", "передай привет брату", null),
		("for the hospital bills lol", "на больничку", null),
		("my whole paycheck", "вся моя зарплата", null)
	};

	public static bool Live => live;

	public static void Start(float seconds)
	{
		live = true;
		startedAt = GSSI.Ui.Ui.Time;
		endsAt = startedAt + seconds;
		viewers = 3 + rnd.Next(12);
		peak = viewers;
		hype = (killCrowd = (diedAt = (lastKillAt = 0f)));
		wasArmed = false;
		earned = (kills = 0);
		chat.Clear();
		queued.Clear();
		hearts.Clear();
		donos.Clear();
		dono = null;
		seenDead.Clear();
		nextChat = GSSI.Ui.Ui.Time + 1.2f;
		nextEvent = GSSI.Ui.Ui.Time + 15f + (float)rnd.NextDouble() * 15f;
		lastBanner = 0f;
		Gfx.Sound("Hit", "RESPAWN_ONLINE_SOUNDSET");
		Ped character = Game.Player.Character;
		if (!(character != null) || !character.Exists())
		{
			return;
		}
		Ped[] nearbyPeds = World.GetNearbyPeds(character, 150f);
		foreach (Ped ped in nearbyPeds)
		{
			if (ped.IsDead)
			{
				seenDead.Add(ped.Handle);
			}
		}
	}

	public static void Stop(bool quiet = false)
	{
		if (live)
		{
			live = false;
			if (!quiet)
			{
				Gfx.Sound("BACK");
				Toast.Show(Loc.T("pw.live"), Loc.T("stream.over"), new Col(145, 70, 255), string.Format("{0}: {1:N0}   {2}: {3}   {4}: ${5:N0}", Loc.T("stream.peak"), (int)peak, Loc.T("crew.kills"), kills, Loc.T("stream.donos"), earned));
			}
		}
	}

	public static void Tick(GangWar gw)
	{
		if (gw != null)
		{
			S = gw.S;
		}
		if (!live)
		{
			return;
		}
		float now = GSSI.Ui.Ui.Time;
		if (now >= endsAt || (gw != null && gw.Possession.Active))
		{
			Stop();
			return;
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return;
		}
		if (character.IsDead && diedAt == 0f)
		{
			OnDeath();
		}
		if (diedAt > 0f && now - diedAt >= 10f)
		{
			Stop();
			return;
		}
		if (diedAt == 0f && now >= nextScan)
		{
			nextScan = now + 0.2f;
			int handle = character.Handle;
			int num = (character.IsInVehicle() ? character.CurrentVehicle.Handle : (-1));
			Ped[] nearbyPeds = World.GetNearbyPeds(character, 150f);
			foreach (Ped ped in nearbyPeds)
			{
				if (ped.IsDead && !seenDead.Contains(ped.Handle))
				{
					seenDead.Add(ped.Handle);
					int num2 = Function.Call<int>(Hash.GET_PED_SOURCE_OF_DEATH, ped.Handle);
					if (num2 != 0 && (num2 == handle || num2 == num))
					{
						OnKill();
					}
				}
			}
		}
		if (now >= nextPrune)
		{
			nextPrune = now + 15f;
			seenDead.RemoveWhere((int h) => !Function.Call<bool>(Hash.DOES_ENTITY_EXIST, h));
		}
		if (gw != null && gw.Streaks.BannerUntil > now && gw.Streaks.BannerUntil != lastBanner)
		{
			lastBanner = gw.Streaks.BannerUntil;
			OnStreak(gw.Streaks.Banner);
		}
		hype = Math.Max(0f, hype - Game.LastFrameTime * 0.08f);
		float num3 = (now - startedAt) / 60f;
		float num4 = 12f + num3 * 45f + killCrowd + hype * 300f;
		viewers += (num4 - viewers) * Math.Min(1f, Game.LastFrameTime * 0.15f) + ((float)rnd.NextDouble() - 0.5f) * 0.8f;
		viewers = Math.Max(1f, viewers);
		if (viewers > peak)
		{
			peak = viewers;
			Stats.Max("stream.viewers", (long)peak);
		}
		bool flag = Function.Call<int>(Hash.GET_SELECTED_PED_WEAPON, character.Handle) != Unarmed;
		bool flag2 = kills > 0 && now - lastKillAt < 90f;
		if (flag && !wasArmed && !flag2 && diedAt == 0f)
		{
			int num5 = 3 + rnd.Next(3);
			for (int j = 0; j < num5; j++)
			{
				Queue(0.4f + (float)j * (0.5f + (float)rnd.NextDouble() * 0.8f), Line(Suspect));
			}
			if (rnd.Next(3) == 0)
			{
				WaveOf("??", "??", 0.3f, 4 + rnd.Next(3));
			}
		}
		wasArmed = flag;
		if (now >= nextChat)
		{
			int num6 = rnd.Next(100);
			Msg m;
			if (!flag2)
			{
				m = ((!flag) ? ((num6 < 12) ? Emote() : ((num6 < 22) ? Line(OffTopic) : Line(Idle))) : ((num6 < 8) ? Emote() : ((num6 < 70) ? Line(Suspect) : Line(Crave))));
			}
			else
			{
				float num7 = Math.Min(1f, (float)kills / 15f);
				m = ((num6 < 8) ? Emote() : ((num6 < 33) ? Line(Hype) : (((float)num6 < 48f + num7 * 15f) ? Line(Shock) : (((float)num6 < 63f + num7 * 20f) ? Line(Sick) : Line(Crave)))));
			}
			Post(m);
			float num8 = Math.Min(1f, viewers / 1500f) * 0.35f + Math.Min(1f, (float)kills / 25f) * 0.35f + hype * 0.3f;
			nextChat = now + (3.6f - num8 * 3f) * (0.5f + (float)rnd.NextDouble());
		}
		if (diedAt == 0f && now >= nextEvent)
		{
			nextEvent = now + 20f + (float)rnd.NextDouble() * 35f;
			if (now - startedAt > 8f)
			{
				ChatEvent();
			}
		}
		for (int num9 = queued.Count - 1; num9 >= 0; num9--)
		{
			if (now >= queued[num9].at)
			{
				Post(queued[num9].msg);
				queued.RemoveAt(num9);
			}
		}
		if (now >= nextHeart)
		{
			SpawnHeart();
			nextHeart = now + Math.Max(0.08f, 1.4f - hype * 1f - Math.Min(1f, (float)kills / 25f) * 0.8f - Math.Min(1f, viewers / 3000f) * 0.4f) * (0.6f + (float)rnd.NextDouble() * 0.8f);
		}
		hearts.RemoveAll((Heart h) => now - h.Born > h.Life);
		if (dono != null && now - dono.At > 5f)
		{
			dono = null;
		}
		if (dono == null && donos.Count > 0)
		{
			dono = donos.Dequeue();
			dono.At = now;
			Gfx.Sound("LOCAL_PLYR_CASH_COUNTER_COMPLETE", "DLC_HEISTS_GENERAL_FRONTEND_SOUNDS");
		}
	}

	private static void OnDeath()
	{
		diedAt = GSSI.Ui.Ui.Time;
		hype = 1f;
		viewers += 30 + rnd.Next(60);
		nextChat = diedAt + 10f + 1f;
		queued.Clear();
		int num = 9 + rnd.Next(5);
		for (int i = 0; i < num; i++)
		{
			Queue(0.3f + (float)i * 8f / (float)num + (float)rnd.NextDouble() * 0.4f, Line(Death));
		}
		for (int j = 0; j < 10; j++)
		{
			SpawnHeart();
		}
	}

	private static void OnKill()
	{
		kills++;
		lastKillAt = GSSI.Ui.Ui.Time;
		hype = Math.Min(1f, hype + 0.35f);
		float num = (float)(S?.LiveCrowdPct ?? 100) / 100f;
		killCrowd += (float)(15 + rnd.Next(30) + kills * 2) * num;
		viewers += (float)(5 + rnd.Next(15)) * num;
		int num2 = 2 + rnd.Next(4) + Math.Min(5, kills / 6);
		float num3 = Math.Min(0.5f, 0.12f + (float)kills * 0.015f);
		for (int i = 0; i < num2; i++)
		{
			Queue(0.2f + (float)rnd.NextDouble() * 2.4f, (rnd.NextDouble() < (double)num3) ? Line(Shock) : Line(Hype));
		}
		if (rnd.Next(100) < 15 + Math.Min(25, kills))
		{
			Wave((rnd.NextDouble() < (double)num3) ? ShockWave : CheerWave, 1f);
		}
		for (int j = 0; j < 6 + rnd.Next(8) + Math.Min(20, kills); j++)
		{
			SpawnHeart();
		}
		if (rnd.Next(100) < (S?.LiveDonoChance ?? 20))
		{
			Donate();
		}
	}

	private static void OnStreak(string banner)
	{
		if (string.IsNullOrEmpty(banner))
		{
			return;
		}
		hype = 1f;
		viewers += 20 + rnd.Next(40);
		string[] array = new string[7] { "fire", "skull", "goat", "crown", "mindblown", "hundred", "boom" };
		WaveOf(banner.ToUpper(), banner.ToUpper(), 0.2f, 5 + rnd.Next(4));
		int num = 6 + rnd.Next(4) + Math.Min(6, kills / 5);
		for (int i = 0; i < num; i++)
		{
			int num2 = rnd.Next(100);
			Msg m = ((num2 < 35) ? Line(Shock) : ((num2 < 55) ? Line(Streak) : Line(Sick)));
			if (rnd.Next(8) == 0)
			{
				m = new Msg
				{
					Text = Stretch(banner.ToUpper()) + new string('!', 1 + rnd.Next(4)),
					Emo = array[rnd.Next(array.Length)]
				};
			}
			Queue(1.2f + (float)rnd.NextDouble() * 3.4f, m);
		}
		for (int j = 0; j < 20; j++)
		{
			SpawnHeart();
		}
	}

	private static void Wave((string en, string ru)[] pool, float delay)
	{
		(string, string) tuple = pool[rnd.Next(pool.Length)];
		WaveOf(tuple.Item1, tuple.Item2, delay, 6 + rnd.Next(5));
	}

	private static void WaveOf(string en, string ru, float delay, int count)
	{
		string text = (Loc.IsRussian ? ru : en);
		for (int i = 0; i < count; i++)
		{
			Queue(delay + (float)rnd.NextDouble() * 1.5f, new Msg
			{
				Text = ((rnd.Next(4) == 0) ? Stretch(text) : text)
			});
		}
		nextChat = Math.Max(nextChat, GSSI.Ui.Ui.Time + delay + 4f);
	}

	private static void ChatEvent()
	{
		int num = rnd.Next(100);
		if (num < 45)
		{
			Argument();
		}
		else if (num < 65)
		{
			SpamAndMod();
		}
		else if (num < 80)
		{
			(string, string) tuple = Pasta[rnd.Next(Pasta.Length)];
			string text;
			if (!Loc.IsRussian)
			{
				(text, _) = tuple;
			}
			else
			{
				text = tuple.Item2;
			}
			string text2 = text;
			int num2 = 3 + rnd.Next(3);
			for (int i = 0; i < num2; i++)
			{
				Queue(0.4f + (float)i * (0.6f + (float)rnd.NextDouble()), new Msg
				{
					Text = text2
				});
			}
		}
		else if (wasArmed || (kills > 0 && GSSI.Ui.Ui.Time - lastKillAt < 90f))
		{
			Argument();
		}
		else
		{
			int num3 = 2 + rnd.Next(2);
			for (int j = 0; j < num3; j++)
			{
				Queue(0.3f + (float)j * 1.4f, Line(OffTopic));
			}
		}
	}

	private static void Argument()
	{
		(int who, string en, string ru)[] obj = Arguments[rnd.Next(Arguments.Length)];
		string text = UserName();
		string text2 = UserName();
		string text3 = UserName();
		Col col = Palette[rnd.Next(Palette.Length)];
		Col col2 = Palette[rnd.Next(Palette.Length)];
		Col col3 = Palette[rnd.Next(Palette.Length)];
		float num = 0.3f;
		(int, string, string)[] array = obj;
		for (int i = 0; i < array.Length; i++)
		{
			(int, string, string) tuple = array[i];
			int item = tuple.Item1;
			string item2 = tuple.Item2;
			string item3 = tuple.Item3;
			string text4 = string.Format(Loc.IsRussian ? item3 : item2, text, text2, text3);
			Msg m = ((item != 3) ? new Msg
			{
				User = item switch
				{
					1 => text2,
					0 => text,
					_ => text3,
				},
				Color = item switch
				{
					1 => col2,
					0 => col,
					_ => col3,
				},
				Text = Sloppy(text4)
			} : new Msg
			{
				User = ModName(),
				Text = text4,
				Badge = "MOD",
				Color = new Col(0, 200, 110)
			});
			Queue(num, m);
			num += 1.6f + (float)rnd.NextDouble() * 2.2f;
		}
	}

	private static void SpamAndMod()
	{
		string text = UserName();
		(string, string) tuple = Spam[rnd.Next(Spam.Length)];
		Msg obj = new Msg
		{
			User = text
		};
		string text2;
		if (!Loc.IsRussian)
		{
			(text2, _) = tuple;
		}
		else
		{
			text2 = tuple.Item2;
		}
		obj.Text = text2;
		Msg m = obj;
		Queue(0.2f, m);
		if (rnd.Next(100) < 75)
		{
			float num = 2.5f + (float)rnd.NextDouble() * 3f;
			queued.Add((GSSI.Ui.Ui.Time + num, new Msg
			{
				User = "__delete__",
				Text = text
			}));
			(string, string) tuple3 = ModLines[rnd.Next(ModLines.Length)];
			float delay = num + 0.3f;
			Msg obj2 = new Msg
			{
				User = ModName(),
				Badge = "MOD",
				Color = new Col(0, 200, 110)
			};
			string format;
			if (!Loc.IsRussian)
			{
				(format, _) = tuple3;
			}
			else
			{
				format = tuple3.Item2;
			}
			obj2.Text = string.Format(format, text);
			Queue(delay, obj2);
		}
	}

	private static string ModName()
	{
		if (!Loc.IsRussian)
		{
			return ModsEn[rnd.Next(ModsEn.Length)];
		}
		return ModsRu[rnd.Next(ModsRu.Length)];
	}

	private static Msg Emote()
	{
		string text = (Loc.IsRussian ? EmotesRu : EmotesEn)[rnd.Next(EmotesEn.Length)];
		return new Msg
		{
			Text = text
		};
	}

	private static void Donate()
	{
		int num = rnd.Next(100);
		int num2 = ((num < 40) ? 100 : ((num < 65) ? 200 : ((num < 83) ? 500 : ((num < 93) ? 1000 : ((num < 98) ? 5000 : 10000)))));
		num2 = Math.Max(10, num2 * (S?.LiveDonoPct ?? 100) / 100 / 10 * 10);
		Wallet.Money += num2;
		earned += num2;
		Stats.Add("stream.donated", num2);
		donos.Enqueue(new Dono
		{
			User = UserName(),
			Amount = num2,
			Text = Line(DonoText).Text
		});
		for (int i = 0; i < 12; i++)
		{
			SpawnHeart();
		}
	}

	private static void Queue(float delay, Msg m)
	{
		queued.Add((GSSI.Ui.Ui.Time + delay, m));
	}

	private static void Post(Msg m)
	{
		if (m.User == "__delete__")
		{
			Msg msg = chat.LastOrDefault((Msg c) => c.User == m.Text && c.Badge == null);
			if (msg != null)
			{
				msg.Deleted = true;
			}
			return;
		}
		m.User = m.User ?? UserName();
		if (m.Color.A == 0)
		{
			m.Color = Palette[rnd.Next(Palette.Length)];
		}
		m.At = GSSI.Ui.Ui.Time;
		chat.Add(m);
		if (chat.Count > 9)
		{
			chat.RemoveAt(0);
		}
	}

	private static void SpawnHeart()
	{
		string[] array = new string[10] { "heart", "heart", "pinkheart", "purpleheart", "blueheart", "yellowheart", "greenheart", "fire", "sparkles", "hundred" };
		hearts.Add(new Heart
		{
			X = Gfx.VW - 150f + (float)rnd.NextDouble() * 60f,
			Y = 870f,
			Born = GSSI.Ui.Ui.Time,
			Life = 2.2f + (float)rnd.NextDouble() * 1.4f,
			Size = 30f + (float)rnd.NextDouble() * 22f,
			Phase = (float)(rnd.NextDouble() * Math.PI * 2.0),
			Emo = array[rnd.Next(array.Length)]
		});
		if (hearts.Count > 60)
		{
			hearts.RemoveAt(0);
		}
	}

	public static void Draw()
	{
		if (!live)
		{
			return;
		}
		float time = GSSI.Ui.Ui.Time;
		float num = 56f;
		float num2 = 130f;
		Gfx.Rect(num, num2, 70f, 30f, new Col(230, 30, 40, 235));
		Gfx.TextMid(Loc.T("stream.live"), num + 35f, num2 + 15f, 0.3f, Theme.Text, Align.Center);
		Gfx.Rect(num + 74f, num2, 130f, 30f, new Col(0, 0, 0, 150));
		Icons.Draw("emo_eyes", num + 80f, num2 + 4f, 22f);
		Gfx.TextMid(((int)viewers).ToString("N0"), num + 108f, num2 + 15f, 0.3f, Theme.Text);
		TimeSpan timeSpan = TimeSpan.FromSeconds(time - startedAt);
		Gfx.Rect(num + 208f, num2, 100f, 30f, new Col(0, 0, 0, 150));
		Gfx.TextMid($"{(int)timeSpan.TotalHours:00}:{timeSpan.Minutes:00}:{timeSpan.Seconds:00}", num + 258f, num2 + 15f, 0.3f, new Col(235, 235, 230, 220), Align.Center);
		TimeSpan timeSpan2 = TimeSpan.FromSeconds(Math.Max(0f, endsAt - time));
		Gfx.Text(string.Format("{0} {1:0}:{2:00}   {3} - {4}", Loc.T("stream.left"), (int)timeSpan2.TotalMinutes, timeSpan2.Seconds, Key, Loc.T("stream.end")), num, num2 + 38f, 0.24f, new Col(220, 220, 220, 170), Align.Left, 0, shadow: true);
		float num3 = 890f;
		float num4 = 520f;
		for (int num5 = chat.Count - 1; num5 >= 0; num5--)
		{
			Msg msg = chat[num5];
			float num6 = time - msg.At;
			float num7 = ((num6 < 0.25f) ? (num6 / 0.25f) : ((num6 > 24f) ? Math.Max(0f, 1f - (num6 - 24f) / 4f) : 1f));
			if (!(num7 <= 0f))
			{
				float num8 = num - (1f - Math.Min(1f, num6 / 0.25f)) * 30f;
				Gfx.Rect(num8 - 8f, num3 - 4f, num4, 34f, new Col(0, 0, 0, (int)(110f * num7)));
				float num9 = num8;
				if (msg.Badge != null)
				{
					float num10 = Gfx.TextWidth(msg.Badge, 0.22f) + 12f;
					Gfx.Rect(num9, num3 + 3f, num10, 22f, new Col(0, 170, 90).Fade(num7));
					Gfx.TextMid(msg.Badge, num9 + num10 / 2f, num3 + 14f, 0.22f, Theme.Text.Fade(num7), Align.Center);
					num9 += num10 + 6f;
				}
				string s = msg.User + ":";
				Gfx.Text(s, num9, num3, 0.3f, msg.Color.Fade(num7), Align.Left, 0, shadow: true);
				float num11 = num9 + Gfx.TextWidth(s, 0.3f) + 8f;
				string s2 = (msg.Deleted ? Loc.T("stream.deleted") : (msg.Text ?? ""));
				bool flag = msg.Emo != null && !msg.Deleted;
				string s3 = Gfx.Fit(s2, num4 - (num11 - num8) - (flag ? 44f : 14f), 0.3f);
				Gfx.Text(s3, num11, num3, 0.3f, (msg.Deleted ? new Col(150, 150, 150) : new Col(240, 240, 240)).Fade(num7), Align.Left, 0, shadow: true);
				if (flag)
				{
					Icons.Draw("emo_" + msg.Emo, num11 + Gfx.TextWidth(s3, 0.3f) + 6f, num3 + 1f, 26f, num7);
				}
				num3 -= 40f;
			}
		}
		foreach (Heart heart in hearts)
		{
			float num12 = (time - heart.Born) / heart.Life;
			float num13 = heart.X + (float)Math.Sin(heart.Phase + num12 * 6f) * 22f;
			float num14 = heart.Y - num12 * 420f;
			float num15 = heart.Size * ((num12 < 0.15f) ? (0.5f + num12 / 0.15f * 0.5f) : 1f);
			Icons.Draw("emo_" + heart.Emo, num13 - num15 / 2f, num14 - num15 / 2f, num15, (num12 > 0.7f) ? ((1f - num12) / 0.3f) : 1f);
		}
		if (dono != null)
		{
			float num16 = time - dono.At;
			float num17 = ((num16 < 0.3f) ? (num16 / 0.3f) : ((num16 > 4.3f) ? Math.Max(0f, (5f - num16) / 0.7f) : 1f));
			float num18 = ((num16 < 0.3f) ? (0.85f + num16 / 0.3f * 0.15f) : 1f);
			string s4 = string.Format(Loc.T("stream.dono"), dono.User, dono.Amount.ToString("N0"));
			float num19 = Math.Max(Gfx.TextWidth(s4, 0.5f * num18), Gfx.TextWidth(dono.Text, 0.34f)) + 120f;
			float num20 = (Gfx.VW - num19) / 2f;
			float num21 = 150f;
			Gfx.Rect(num20, num21, num19, 96f, new Col(20, 16, 30, (int)(215f * num17)));
			Gfx.Rect(num20, num21 + 92f, num19, 4f, new Col(145, 70, 255, (int)(255f * num17)));
			Gfx.Text(s4, Gfx.VW / 2f, num21 + 12f, 0.5f * num18, new Col(255, 215, 80).Fade(num17), Align.Center, 4, shadow: true);
			Gfx.Text(dono.Text, Gfx.VW / 2f, num21 + 56f, 0.34f, new Col(240, 240, 240).Fade(num17), Align.Center, 0, shadow: true);
			Icons.Draw("emo_money", num20 + 18f, num21 + 22f, 52f, num17);
			Icons.Draw("emo_money", num20 + num19 - 70f, num21 + 22f, 52f, num17);
		}
	}

	private static string UserName()
	{
		int num = 0;
		string text;
		while (true)
		{
			if (Loc.IsRussian && rnd.Next(100) < 35)
			{
				text = NickRu[rnd.Next(NickRu.Length)] + ((rnd.Next(2) == 0) ? "" : rnd.Next(10, 99).ToString());
			}
			else
			{
				string text2 = NickA[rnd.Next(NickA.Length)];
				string text3 = NickB[rnd.Next(NickB.Length)];
				text = ((rnd.Next(3) == 0) ? (char.ToUpper(text2[0]) + text2.Substring(1) + char.ToUpper(text3[0]) + text3.Substring(1)) : (text2 + "_" + text3)) + NickC[rnd.Next(NickC.Length)];
			}
			if (!recentNicks.Contains(text) || num > 6)
			{
				break;
			}
			num++;
		}
		Remember(recentNicks, text, 20);
		return text;
	}

	private static void Remember(Queue<string> q, string s, int keep)
	{
		q.Enqueue(s);
		while (q.Count > keep)
		{
			q.Dequeue();
		}
	}

	private static Msg Line((string en, string ru, string emo)[] pool)
	{
		string text = null;
		string emo = null;
		for (int i = 0; i < 12; i++)
		{
			(string, string, string) tuple = pool[rnd.Next(pool.Length)];
			string text2;
			if (!Loc.IsRussian)
			{
				(text2, _, _) = tuple;
			}
			else
			{
				text2 = tuple.Item2;
			}
			text = text2;
			emo = tuple.Item3;
			if (!recent.Contains(text))
			{
				break;
			}
		}
		Remember(recent, text, 40);
		int num = rnd.Next(100);
		if (num < 25)
		{
			text = text.ToLower();
		}
		else if (num < 32)
		{
			text = text.ToUpper();
		}
		if (rnd.Next(100) < 18)
		{
			text = Stretch(text);
		}
		if (rnd.Next(100) < 15)
		{
			text += ((rnd.Next(2) == 0) ? "!!" : "!!!");
		}
		if (rnd.Next(100) < 10)
		{
			text = (Loc.IsRussian ? Tags.ru : Tags.en)[rnd.Next(Tags.en.Length)] + text;
		}
		else if (rnd.Next(100) < 10)
		{
			text += (Loc.IsRussian ? Tails.ru : Tails.en)[rnd.Next(Tails.en.Length)];
		}
		int num2 = rnd.Next(100);
		if (num2 < 15)
		{
			emo = null;
		}
		else if (num2 < 40)
		{
			emo = Mood[rnd.Next(Mood.Length)];
		}
		return new Msg
		{
			Text = Sloppy(text),
			Emo = emo
		};
	}

	private static string Sloppy(string s)
	{
		if (s.Length < 4)
		{
			return s;
		}
		int num = rnd.Next(100);
		int num2 = 1 + rnd.Next(s.Length - 2);
		if (num < 7 && char.IsLetter(s[num2]) && char.IsLetter(s[num2 + 1]))
		{
			s = s.Substring(0, num2) + s[num2 + 1] + s[num2] + s.Substring(num2 + 2);
		}
		else if (num < 12 && char.IsLetter(s[num2]))
		{
			s = s.Remove(num2, 1);
		}
		else if (num < 16 && char.IsLetter(s[num2]))
		{
			s = s.Insert(num2, s[num2].ToString());
		}
		else if (num < 19 && s.Length < 22)
		{
			s = s.Replace(" ", "");
		}
		else if (num < 24 && Loc.IsRussian)
		{
			s = Translit(s);
		}
		return s;
	}

	private static string Translit(string s)
	{
		string[] array = new string[33]
		{
			"a", "b", "v", "g", "d", "e", "e", "zh", "z", "i",
			"y", "k", "l", "m", "n", "o", "p", "r", "s", "t",
			"u", "f", "h", "c", "ch", "sh", "sch", "", "y", "",
			"e", "yu", "ya"
		};
		StringBuilder stringBuilder = new StringBuilder();
		foreach (char c in s)
		{
			int num = "абвгдеёжзийклмнопрстуфхцчшщъыьэюя".IndexOf(char.ToLower(c));
			if (num < 0)
			{
				stringBuilder.Append(c);
				continue;
			}
			string text = array[num];
			stringBuilder.Append((char.IsUpper(c) && text.Length > 0) ? (char.ToUpper(text[0]) + text.Substring(1)) : text);
		}
		return stringBuilder.ToString();
	}

	private static string Stretch(string s)
	{
		int num = s.LastIndexOfAny("aeiouyAEIOUYаеёиоуыэюяАЕЁИОУЫЭЮЯ".ToCharArray());
		if (num >= 0)
		{
			return s.Insert(num, new string(s[num], 2 + rnd.Next(3)));
		}
		return s;
	}
}
