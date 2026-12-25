using System;
using System.Collections.Generic;
using System.Globalization;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class GarmentFiles
{
	internal const int SetupCost = 20000;
	internal const int CooldownSec = 300;
	internal const int FirstAward = 50000;
	internal const int RecentMin = 48;
	internal static readonly int[] Reward = { 155000, 158000, 153000, 150000 };

	internal static readonly string[] FileName =
	{
		"Файл «Чёрный ящик»",
		"Файл «Грубая сила»",
		"Файл «Изящное искусство»",
		"Файл «Проект Breakaway»"
	};

	internal static readonly string[] FileWhat =
	{
		"Перехватить грузовой самолёт, сбить его и забрать бортовой самописец.",
		"Проникнуть в Форт-Занкудо и угнать бронемашину Scarab.",
		"Ограбить пентхаус на крыше Maze Bank West и продать произведение искусства.",
		"Найти тайную базу «Project Breakaway» и вынести компромат."
	};

	internal static readonly string[,] OpName =
	{
		{ "Устройство взлома", "Гидролокатор (сонар)", "Самолёт Tula", "Финал: грузовой самолёт" },
		{ "Бронежилеты Merryweather", "Военное снаряжение", "Ключ обхода", "Финал: Scarab из Форт-Занкудо" },
		{ "EMP-заряды", "Вертолёт", "Скан сетчатки", "Финал: пентхаус Maze Bank West" },
		{ "RC Bandito", "Термозаряды", "Вредоносная программа", "Финал: Project Breakaway" }
	};

	private static readonly Dictionary<int, string> PrepSet = new Dictionary<int, string>
	{
		{ 1, "SET_SONAR" }, { 3, "SET_ZANC_ARMOR" }, { 4, "SET_ZANC_KEYCARD" }, { 5, "SET_SMARTKEY" },
		{ 6, "SET_PENT_EMP" }, { 8, "SET_PENT_DRONE" }, { 9, "SET_RC_CONTROLLER" }, { 10, "SET_THERMAL" }, { 11, "SET_MALWARE_DRIVE" }
	};
	private static readonly string[] TrophySet = { "SET_CARGO", "SET_ZANC_SCARAB", "SET_PENT_ROB_EGG", "SET_WHISTLE_DRIVE" };

	internal const int CrewPrepMin = 8, CrewFinaleMin = 15, CrewPrepChance = 85, CrewFinaleChance = 70;

	internal static PlayerState State;
	private static readonly Random rnd = new Random();
	private static Blip crewBlip;

	private static long L(PlayerState s, string k, long def = 0) => s != null && s.Data.TryGetValue(k, out string v) && long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out long r) ? r : def;
	private static void Set(PlayerState s, string k, long v) => s.Data[k] = v.ToString(CultureInfo.InvariantCulture);
	private static long Now => DateTime.UtcNow.Ticks;

	internal static int Active(PlayerState s) => (int)L(s, "garment.file", -1);
	internal static int Preps(PlayerState s) => (int)L(s, "garment.preps");
	internal static bool PrepDone(PlayerState s, int k) => (Preps(s) & (1 << k)) != 0;
	internal static int Times(PlayerState s, int f) => (int)L(s, "garment.done" + f);

	internal static int Priority()
	{
		int week = CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(DateTime.UtcNow, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
		return week % 4;
	}

	internal static long Pay(int f) => f == Priority() ? Reward[f] * 2L : Reward[f];

	internal static int CooldownLeft(PlayerState s) => (int)Math.Max(0, (L(s, "garment.cool") - Now) / TimeSpan.TicksPerSecond);
	internal static int RecentLeft(PlayerState s, int f) => (int)Math.Max(0, (L(s, "garment.recent" + f) - Now) / TimeSpan.TicksPerMinute);

	internal static string Open(PlayerState s, int f, Action save)
	{
		if (Active(s) >= 0) return "Сначала завершите открытый файл.";
		if (CooldownLeft(s) > 0) return "Небольшая задержка перед следующим файлом: ещё " + CooldownLeft(s) + " с.";
		if (RecentLeft(s, f) > 0) return "Этот файл недавно выполнен. Снова — через " + RecentLeft(s, f) + " мин.";
		if (!BusinessBank.Need("garment_factory", SetupCost)) return "Не хватает денег: подготовка файла стоит $" + SetupCost.ToString("N0") + ".";
		GssiLedger.Expense("garment_factory", SetupCost, "Darnell Inc.: открыть " + FileName[f]);
		Set(s, "garment.file", f);
		Set(s, "garment.preps", 0);
		GssiLog.Write("garment: file opened " + f);
		try { save(); } catch { }
		return null;
	}

	internal static void Complete(PlayerState s, int f, int op, Action save, bool crew)
	{
		if (s == null || Active(s) != f) { GssiLog.Write("garment: complete ignored f=" + f + " op=" + op); return; }
		if (op < 3)
		{
			Set(s, "garment.preps", Preps(s) | (1 << op));
			if (crew) GssiNotify.Job("Рабочие · Darnell Inc.", "подготовка «" + OpName[f, op] + "» готова, " + Count(s) + "/3");
			else Notification.PostTicker("~g~Darnell Inc.:~s~ подготовка «" + OpName[f, op] + "» выполнена. Готово " + Count(s) + "/3.", isImportant: true);
			GssiLog.Write("garment: prep done f=" + f + " op=" + op + " crew=" + crew);
		}
		else
		{
			long pay = Pay(f);
			bool first = Times(s, f) == 0;
			if (first) pay += FirstAward;
			GssiLedger.Income("garment_factory", pay, "Darnell Inc.: " + FileName[f] + (crew ? " (рабочие)" : ""));
			Set(s, "garment.done" + f, Times(s, f) + 1);
			Set(s, "garment.file", -1);
			Set(s, "garment.preps", 0);
			Set(s, "garment.cool", Now + CooldownSec * TimeSpan.TicksPerSecond);
			Set(s, "garment.recent" + f, Now + RecentMin * TimeSpan.TicksPerMinute);
			BigMessageSafe("ФАЙЛ ВЫПОЛНЕН", FileName[f] + "  +$" + pay.ToString("N0"));
			Notification.PostTicker("~g~Darnell Inc.:~s~ " + FileName[f] + " выполнен" + (crew ? " рабочими" : "") + ". +$" + pay.ToString("N0") + (first ? " (с наградой $50 000 за первый раз)" : "") + (f == Priority() ? " — приоритетный файл, вдвое." : "."), isImportant: true);
			GssiLog.Write("garment: finale done f=" + f + " pay=" + pay + " crew=" + crew);
		}

		try { save(); } catch { }
	}

	private static void BigMessageSafe(string a, string b)
	{
		try { Screen.ShowSubtitle("~g~" + a + "~s~  " + b, 5000); } catch { }
	}

	internal static int Count(PlayerState s) { int n = 0; for (int k = 0; k < 3; k++) if (PrepDone(s, k)) n++; return n; }

	internal static void Sets(BusinessState b, Action<string, bool> set, Func<int, int> ch)
	{
		PlayerState s = State;
		int f = s == null ? -1 : Active(s);
		foreach (var kv in PrepSet) set(kv.Value, f >= 0 && kv.Key / 3 == f && PrepDone(s, kv.Key % 3));
		for (int i = 0; i < 4; i++) set(TrophySet[i], s != null && Times(s, i) > 0);
	}

	internal static bool CrewBusy(PlayerState s, out int f, out int op, out int minLeft)
	{
		f = op = minLeft = 0;
		if (s == null || !s.Data.TryGetValue("garment.crew", out string v) || string.IsNullOrEmpty(v)) return false;
		string[] p = v.Split('|');
		if (p.Length < 5) return false;

		if (!int.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out f) || f < 0 || f > 3) { f = 0; return false; }
		if (!int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out op) || op < 0 || op > 3) { op = 0; return false; }
		if (!long.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out long end)) return false;
		minLeft = (int)Math.Max(0, (end - Now) / TimeSpan.TicksPerMinute) + 1;
		return true;
	}

	internal static string SendCrew(PlayerState s, int f, int op, Action save)
	{
		if (CrewBusy(s, out _, out _, out _)) return "Рабочие уже на задании.";
		if (GarmentMission.Running) return "Сначала закончите свою миссию.";
		bool fin = op == 3;
		int min = fin ? CrewFinaleMin : CrewPrepMin;
		int chance = fin ? CrewFinaleChance : CrewPrepChance;
		long start = Now;
		s.Data["garment.crew"] = string.Join("|", f.ToString(CultureInfo.InvariantCulture), op.ToString(CultureInfo.InvariantCulture),
			start.ToString(CultureInfo.InvariantCulture), (start + min * TimeSpan.TicksPerMinute).ToString(CultureInfo.InvariantCulture), chance.ToString(CultureInfo.InvariantCulture));
		MakeCrewBlip(f, op);
		GssiNotify.Job("Рабочие · Darnell Inc.", "ушли на задание — " + OpName[f, op] + " (~" + min + " мин, удача " + chance + "%)");
		GssiLog.Write("garment: crew sent f=" + f + " op=" + op + " min=" + min + " chance=" + chance);
		try { save(); } catch { }
		return null;
	}

	private static void MakeCrewBlip(int f, int op)
	{
		if (crewBlip != null && crewBlip.Exists()) crewBlip.Delete();
		Vector3 at = GarmentMission.FirstPoint(f, op);
		if (at == Vector3.Zero) return;
		crewBlip = BlipReg.Make(at);
		crewBlip.Sprite = BlipSprite.Friend;
		crewBlip.Color = BlipColor.Green;
		crewBlip.Name = "Рабочие: " + OpName[f, op];
	}

	private static bool loaded;
	private static int nextCheck;

	internal static void Tick(PlayerState s, Action save)
	{
		State = s;
		if (s == null) return;
		if (!loaded)
		{
			loaded = true;
			if (CrewBusy(s, out int lf, out int lop, out int left)) { MakeCrewBlip(lf, lop); GssiLog.Write("garment: crew resumed f=" + lf + " op=" + lop + " left " + left + " min"); }
		}
		if (Game.GameTime < nextCheck) return;
		nextCheck = Game.GameTime + 1000;
		if (!s.Data.TryGetValue("garment.crew", out string v) || string.IsNullOrEmpty(v)) return;
		string[] p = v.Split('|');
		try
		{
			if (p.Length < 5) throw new FormatException("short");
			long done = long.Parse(p[3], CultureInfo.InvariantCulture);
			if (Now < done) return;
			int f = int.Parse(p[0], CultureInfo.InvariantCulture), op = int.Parse(p[1], CultureInfo.InvariantCulture);
			long start = long.Parse(p[2], CultureInfo.InvariantCulture);
			int chance = int.Parse(p[4], CultureInfo.InvariantCulture);
			if (f < 0 || f > 3 || op < 0 || op > 3) throw new FormatException("f/op");
			s.Data.Remove("garment.crew");
			if (crewBlip != null && crewBlip.Exists()) crewBlip.Delete();
			bool ok = rnd.Next(100) < chance;
			if (ok) Complete(s, f, op, save, true);
			else GssiNotify.Job("Рабочие · Darnell Inc.", "не справились — " + OpName[f, op] + ", можно снова");
			PayCrew(start, ok, OpName[f, op]);
			GssiLog.Write("garment: crew done f=" + f + " op=" + op + " ok=" + ok);
			try { save(); } catch { }
		}
		catch (Exception ex) { s.Data.Remove("garment.crew"); GssiLog.Write("garment: crew bad record " + ex.Message); }
	}

	private static void PayCrew(long startUtc, bool ok, string what)
	{
		double realMin = (Now - startUtc) / (double)TimeSpan.TicksPerMinute;
		int hours = Math.Max(1, (int)Math.Ceiling(realMin / 2.0));
		long wage = (long)NpcDelivery.WagePerHour * hours;
		long bonus = ok ? rnd.Next(NpcDelivery.BonusMin, NpcDelivery.BonusMax + 1) : 0;
		GssiLedger.Expense("garment_factory", wage + bonus, "Рабочим: зарплата " + hours + " ч" + (bonus > 0 ? " + премия" : "") + " (" + what + ")");
		GssiNotify.Auto("Рабочим (Darnell Inc.): зарплата $" + wage + " (" + hours + " ч)" + (bonus > 0 ? ", премия $" + bonus : ""));
		GssiLog.Write("garment: crew pay wage " + wage + " bonus " + bonus);
	}

	internal static void Cleanup()
	{
		if (crewBlip != null && crewBlip.Exists()) crewBlip.Delete();
		loaded = false;
	}
}
