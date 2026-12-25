using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTA;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

public static class BusinessBank
{
	public const string KeyBalance = "bank.business";
	public const string CeoId = "ceo_office";
	public const int CeoSharePercent = 30;
	public const int DividendDays = 7;
	public const int DividendPercent = 50;
	private const string KeyMigrated = "bank.migrated";
	private const string KeyDivDay = "bank.divday";
	private const string KeyOps = "bank.ops";
	private const string KeyDays = "bank.days";
	private const string KeyDayNo = "bank.dayno";
	private const int KeepOps = 600;

	public static Action SaveHook;
	public static readonly DateTime SessionStart = DateTime.Now;

	private static PlayerState S => GssiLedger.State;

	private static bool dirty;
	private static int saveAt;
	private static int nextCheck;

	public static long LastShortfall { get; private set; }

	public struct Op
	{
		public DateTime Time;
		public int Day;
		public string Clock;
		public string Biz;
		public long Amount;
		public string Text;
		public char To;
	}

	private static BusinessState Biz(string id)
	{
		PlayerState s = S;
		if (s == null || string.IsNullOrEmpty(id)) return null;
		return s.Businesses.TryGetValue(id, out BusinessState b) ? b : null;
	}

	private static long PseudoGet(string id)
	{
		PlayerState s = S;
		if (s == null || !s.Data.TryGetValue(id + ".safe", out string v)) return 0;
		long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out long r);
		return Math.Max(0, r);
	}

	private static void PseudoSet(string id, long v)
	{
		PlayerState s = S;
		if (s == null) return;
		if (v <= 0) s.Data.Remove(id + ".safe");
		else s.Data[id + ".safe"] = v.ToString(CultureInfo.InvariantCulture);
	}

	public static long SafeOf(string id)
	{
		if (S == null || string.IsNullOrEmpty(id)) return 0;
		return PseudoGet(id);
	}

	private static void SetSafe(string id, long v)
	{
		PseudoSet(id, Math.Max(0, v));
		dirty = true;
	}

	private static void AddSafe(string id, long delta) => SetSafe(id, SafeOf(id) + delta);

	public static long CeoSafe => SafeOf(CeoId);

	public static bool HasCeoOffice
	{
		get { BusinessState b = Biz(CeoId); return b != null && b.Owned; }
	}

	public static List<KeyValuePair<string, long>> Safes(bool onlyNonZero = false)
	{
		var list = new List<KeyValuePair<string, long>>();
		PlayerState s = S;
		if (s == null) return list;
		var seen = new HashSet<string>();
		foreach (var kv in s.Businesses)
		{
			if (!kv.Value.Owned) continue;
			seen.Add(kv.Key);
			long v = PseudoGet(kv.Key);
			if (onlyNonZero && v <= 0) continue;
			list.Add(new KeyValuePair<string, long>(kv.Key, v));
		}
		foreach (string k in s.Data.Keys.Where(k => k.EndsWith(".safe", StringComparison.Ordinal)).ToList())
		{
			string id = k.Substring(0, k.Length - 5);
			if (seen.Contains(id)) continue;
			long v = PseudoGet(id);
			if (v <= 0) continue;
			list.Add(new KeyValuePair<string, long>(id, v));
		}
		return list;
	}

	public static long Balance
	{
		get
		{
			if (S == null) return 0;
			long sum = 0;
			foreach (var kv in Safes()) sum += kv.Value;
			return sum;
		}
	}

	public static long Personal => Game.Player.Money;

	public static int DividendIn
	{
		get
		{
			PlayerState s = S;
			int last = DayNo;
			if (s != null && s.Data.TryGetValue(KeyDivDay, out string v)) int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out last);
			return Math.Max(0, DividendDays - (DayNo - last));
		}
	}

	public static int DayNo
	{
		get
		{
			PlayerState s = S;
			if (s == null || !s.Data.TryGetValue(KeyDayNo, out string v)) return 1;
			int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int r);
			return Math.Max(1, r);
		}
	}

	internal static bool IsCashIncome(string text) => text != null && text == "Бизнес продан";

	internal static bool IsPersonalExpense(string category, string text)
	{
		if (category == "vehicles") return true;
		if (text == null) return false;
		return text.StartsWith("Warstock") || text.StartsWith("Купил себе") || text.StartsWith("Тюнинг") || text.StartsWith("Ливрея")
			|| text.StartsWith("Покраска") || text.StartsWith("Ремонт машины") || text.StartsWith("Обслуживание своей машины");
	}

	internal static bool IsRecordOnly(string text) => text == "Кража из сейфа";

	internal static void OnIncome(string category, string bizId, long amount, long dirtyPart, string text)
	{
		try
		{
			if (S == null || amount <= 0) return;
			string biz = bizId ?? category;
			if (IsCashIncome(text)) { AddOp(biz, amount, text, 'P'); return; }
			long clean = Math.Max(0, amount - Math.Max(0, dirtyPart));
			if (clean > 0) Earn(biz, clean, dirtyPart > 0 ? text + " (без грязной доли)" : text);
		}
		catch (Exception ex) { GssiLog.Write("bank: income " + ex.Message); }
	}

	internal static void OnExpense(string category, string bizId, long amount, string text)
	{
		try
		{
			if (S == null || amount <= 0) return;
			string biz = bizId ?? category;
			if (IsRecordOnly(text)) { AddOp(biz, -amount, text, 'N'); return; }
			if (IsPersonalExpense(category, text)) { AddOp(biz, -amount, text, 'P'); return; }
			SpendUpTo(biz, amount, text);
		}
		catch (Exception ex) { GssiLog.Write("bank: expense " + ex.Message); }
	}

	internal static void Deposit(string biz, long amount, string text) => Earn(CeoId, amount, text);

	public static long Earn(string biz, long amount, string text)
	{
		try
		{
			if (S == null || amount <= 0) return 0;
			if (string.IsNullOrEmpty(biz)) biz = "other";
			string suffix = "";
			if (biz == CeoId)
			{
				AddSafe(CeoId, amount);
			}
			else if (!HasCeoOffice)
			{
				AddSafe(biz, amount);
				suffix = " (офиса CEO нет — всё в сейф бизнеса)";
			}
			else
			{
				long toCeo = amount * CeoSharePercent / 100;
				AddSafe(biz, amount - toCeo);
				if (toCeo > 0) AddSafe(CeoId, toCeo);
				suffix = " (70% сейф бизнеса, 30% сейф CEO)";
			}
			AddOp(biz, amount, (text ?? "") + suffix, 'B');
			return amount;
		}
		catch (Exception ex) { GssiLog.Write("bank: earn " + ex.Message); return 0; }
	}

	public static bool CanSpend(string biz, long cost)
	{
		if (cost <= 0) return true;
		if (S == null) return false;
		if (string.IsNullOrEmpty(biz) || biz == CeoId) return CeoSafe >= cost;
		return SafeOf(biz) + CeoSafe >= cost;
	}

	public static bool Spend(string biz, long amount, string text)
	{
		if (amount <= 0) return true;
		return Take(biz, amount, text, partial: false) == amount;
	}

	public static long SpendUpTo(string biz, long amount, string text)
	{
		if (amount <= 0) return 0;
		return Take(biz, amount, text, partial: true);
	}

	private static long Take(string biz, long amount, string text, bool partial)
	{
		LastShortfall = 0;
		try
		{
			if (S == null) return 0;
			if (string.IsNullOrEmpty(biz)) biz = "other";
			long own = SafeOf(biz);
			long fromOwn = Math.Min(own, amount);
			long rest = amount - fromOwn;
			long fromCeo = 0;
			if (biz != CeoId) fromCeo = Math.Min(CeoSafe, rest);
			rest -= fromCeo;
			if (rest > 0 && !partial) { LastShortfall = rest; GssiLog.Write("bank: spend refused " + biz + " " + amount + " (нет денег в сейфах) " + text); return 0; }
			if (fromOwn > 0) AddSafe(biz, -fromOwn);
			if (fromCeo > 0) AddSafe(CeoId, -fromCeo);
			long paid = fromOwn + fromCeo;
			if (paid > 0) AddOp(biz, -paid, (text ?? "") + (fromCeo > 0 ? " (из сейфа CEO $" + fromCeo.ToString(CultureInfo.InvariantCulture) + ")" : ""), 'B');
			if (rest > 0)
			{
				LastShortfall = rest;
				AddOp(biz, -rest, "Не хватило денег в сейфах: " + text, 'N');
			}
			return paid;
		}
		catch (Exception ex) { GssiLog.Write("bank: take " + ex.Message); return 0; }
	}

	public static long SpendAnyUpTo(long amount, string text)
	{
		if (S == null || amount <= 0) return 0;
		long want = Math.Min(amount, Balance);
		if (want <= 0) return 0;
		long fromCeo = Math.Min(CeoSafe, want);
		if (fromCeo > 0) AddSafe(CeoId, -fromCeo);
		long rest = want - fromCeo;
		long fromOthers = rest > 0 ? TakeProportional(rest, Safes(true).Where(k => k.Key != CeoId).ToList()) : 0;
		long paid = fromCeo + fromOthers;
		if (paid > 0) AddOp("note", -paid, text ?? "Списание", 'B');
		return paid;
	}

	public static long Loss(string id, long amount, string text)
	{
		long have = SafeOf(id);
		long lost = Math.Min(have, amount);
		if (lost <= 0) return 0;
		AddSafe(id, -lost);
		return lost;
	}

	private static void Sweep(PlayerState s)
	{
		foreach (var kv in s.Businesses)
		{
			BusinessState b = kv.Value;
			if (b.Safe <= 0) continue;
			long m = b.Safe;
			b.Safe = 0;
			Earn(kv.Key, m, "Доход бизнеса (накопленное)");
		}
	}

	internal static void OnBusinessSold(BusinessState b)
	{
		try
		{
			if (S == null || b == null || b.Id == CeoId) return;
			long m = b.Safe + SafeOf(b.Id);
			if (m <= 0) return;
			b.Safe = 0;
			SetSafe(b.Id, 0);
			AddSafe(CeoId, m);
			AddOp(b.Id, m, "Бизнес продан: деньги из его сейфа перенесены в сейф CEO", 'T');
		}
		catch (Exception ex) { GssiLog.Write("bank: sold " + ex.Message); }
	}

	internal static long MoveSafeToCeo(string id, string why)
	{
		try
		{
			if (S == null || string.IsNullOrEmpty(id) || id == CeoId) return 0;
			long m = SafeOf(id);
			if (m <= 0) return 0;
			SetSafe(id, 0);
			AddSafe(CeoId, m);
			AddOp(id, m, why ?? "Продано: деньги из его сейфа перенесены в сейф CEO", 'T');
			return m;
		}
		catch (Exception ex) { GssiLog.Write("bank: move safe " + ex.Message); return 0; }
	}

	public static bool Need(long cost, bool partial = false) => cost <= 0 || partial || Balance >= cost;
	public static bool Need(string biz, long cost, bool partial = false) => cost <= 0 || partial || CanSpend(biz, cost);
	public static bool CanPay(long cost) => cost <= 0 || Balance >= cost;
	public static bool CanPay(string biz, long cost) => CanSpend(biz, cost);

	private static long TakeProportional(long amount, List<KeyValuePair<string, long>> from)
	{
		long total = from.Sum(k => k.Value);
		if (amount <= 0 || total <= 0) return 0;
		amount = Math.Min(amount, total);
		var shares = new long[from.Count];
		long sum = 0;
		for (int i = 0; i < from.Count; i++)
		{
			shares[i] = (long)((decimal)amount * from[i].Value / total);
			sum += shares[i];
		}
		long rem = amount - sum;
		for (int i = 0; i < from.Count && rem > 0; i++)
		{
			long room = from[i].Value - shares[i];
			long add = Math.Min(room, rem);
			shares[i] += add;
			rem -= add;
		}
		long taken = 0;
		for (int i = 0; i < from.Count; i++)
		{
			if (shares[i] <= 0) continue;
			AddSafe(from[i].Key, -shares[i]);
			taken += shares[i];
		}
		return taken;
	}

	private static long RoomOnPersonal() => Math.Max(0, int.MaxValue - (long)Game.Player.Money);

	public static long ToPersonal(long amount)
	{
		if (S == null || amount <= 0) return 0;
		long want = Math.Min(Math.Min(amount, Balance), RoomOnPersonal());
		if (want <= 0) return 0;
		long fromCeo = Math.Min(CeoSafe, want);
		if (fromCeo > 0) AddSafe(CeoId, -fromCeo);
		long rest = want - fromCeo;
		long fromOthers = rest > 0 ? TakeProportional(rest, Safes(true).Where(k => k.Key != CeoId).ToList()) : 0;
		long total = fromCeo + fromOthers;
		if (total <= 0) return 0;
		GssiEconomy.Money += total;
		AddOp("transfer", -total, "Снято на личный счёт", 'T');
		GssiLog.Write("bank: to personal " + total + ", in safes " + Balance);
		SaveNow();
		RequestGameSave();
		return total;
	}

	public static long ToBusiness(long amount)
	{
		if (S == null || amount <= 0) return 0;
		long take = Math.Min(amount, Game.Player.Money);
		if (take <= 0) return 0;
		long before = Game.Player.Money;
		GssiEconomy.Money -= take;
		long moved = before - Game.Player.Money;
		if (moved <= 0) return 0;
		AddSafe(CeoId, moved);
		AddOp("transfer", moved, "Вложено с личного счёта в сейф CEO", 'T');
		GssiLog.Write("bank: to business " + moved + ", in safes " + Balance);
		SaveNow();
		return moved;
	}

	public static long Withdraw(string biz, long amount)
	{
		if (S == null) return 0;
		long have = SafeOf(biz);
		long want = amount <= 0 ? have : Math.Min(amount, have);
		want = Math.Min(want, RoomOnPersonal());
		if (want <= 0) return 0;
		AddSafe(biz, -want);
		GssiEconomy.Money += want;
		AddOp(biz, -want, "Забрано из сейфа на личный счёт", 'T');
		GssiLog.Write("bank: withdraw " + biz + " " + want);
		SaveNow();
		RequestGameSave();
		return want;
	}

	public static void Tick()
	{
		PlayerState s = S;
		if (s == null) return;
		int now = Game.GameTime;
		try
		{
			if (now >= nextCheck && !Game.IsLoading)
			{
				nextCheck = now + 3000;
				Migrate(s);
				Sweep(s);
				CheckDividends(s);
			}
			if (dirty && now - saveAt > 2000) SaveNow();
		}
		catch (Exception ex) { GssiLog.Write("bank: tick " + ex.Message); }
	}

	private static void Migrate(PlayerState s)
	{
		if (s.Data.ContainsKey(KeyMigrated)) return;
		long old = 0;
		if (s.Data.TryGetValue(KeyBalance, out string v)) long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out old);
		s.Data[KeyMigrated] = "1";
		if (!s.Data.ContainsKey(KeyDivDay)) s.Data[KeyDivDay] = DayNo.ToString(CultureInfo.InvariantCulture);
		if (old > 0)
		{
			AddSafe(CeoId, old);
			s.Data[KeyBalance] = "0";
			AddOp("transfer", old, "Перенос старого счёта бизнеса в сейф офиса CEO", 'T');
			GssiLog.Write("bank: migrated old account " + old + " to CEO safe");
		}
		dirty = true;
		SaveNow();
	}

	private static void CheckDividends(PlayerState s)
	{
		int last = DayNo;
		if (s.Data.TryGetValue(KeyDivDay, out string v)) int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out last);
		else { s.Data[KeyDivDay] = DayNo.ToString(CultureInfo.InvariantCulture); dirty = true; return; }
		if (DayNo - last < DividendDays) return;
		var safes = Safes(true);
		long total = safes.Sum(k => k.Value);
		long want = Math.Min(total * DividendPercent / 100, RoomOnPersonal());
		s.Data[KeyDivDay] = DayNo.ToString(CultureInfo.InvariantCulture);
		dirty = true;
		if (want <= 0) { SaveNow(); return; }
		long paid = TakeProportional(want, safes);
		if (paid <= 0) { SaveNow(); return; }
		GssiEconomy.Money += paid;
		AddOp("transfer", -paid, "Дивиденды: " + DividendPercent + "% сейфов на личный счёт (раз в " + DividendDays + " игровых дней)", 'T');
		GssiLog.Write("bank: dividends " + paid + " day " + DayNo);
		GssiNotify.Purchase("~g~Дивиденды:~s~ $" + paid.ToString("N0", CultureInfo.InvariantCulture) + " на личный счёт");
		SaveNow();
		RequestGameSave();
	}

	public static void RequestGameSave()
	{
		try
		{
			string dir = GssiLog.Dir;
			if (!string.IsNullOrEmpty(dir)) System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "do_save.txt"), "1");
		}
		catch (Exception ex) { GssiLog.Write("bank: do_save " + ex.Message); }
	}

	private static void SaveNow()
	{
		saveAt = Game.GameTime;
		dirty = false;
		try { SaveHook?.Invoke(); } catch (Exception ex) { GssiLog.Write("bank: save " + ex.Message); }
	}

	internal static void OnNewDay(PlayerState s)
	{
		if (s == null) return;
		s.Data[KeyDayNo] = (DayNo + 1).ToString(CultureInfo.InvariantCulture);
		GssiLog.Write("bank: day " + DayNo);
	}

	private static void AddOp(string biz, long amount, string text, char to)
	{
		PlayerState s = S;
		if (s == null) return;
		string clock = "--:--";
		try { clock = Function.Call<int>(Hash.GET_CLOCK_HOURS).ToString("00") + ":" + Function.Call<int>(Hash.GET_CLOCK_MINUTES).ToString("00"); } catch { }
		int day = DayNo;
		string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "|" + day.ToString(CultureInfo.InvariantCulture) + "|" + clock + "|" + (biz ?? "other") + "|" + amount.ToString(CultureInfo.InvariantCulture) + "|" + to + "|" + (text ?? "").Replace("|", "/").Replace("\n", " ");
		s.Data.TryGetValue(KeyOps, out string log);
		var lines = string.IsNullOrEmpty(log) ? new List<string>() : log.Split('\n').ToList();
		lines.Add(line);
		if (lines.Count > KeepOps) lines.RemoveRange(0, lines.Count - KeepOps);
		s.Data[KeyOps] = string.Join("\n", lines);

		if (to == 'B') AddDay(s, day, amount);
		dirty = true;
	}

	private static void AddDay(PlayerState s, int day, long amount)
	{
		var days = ReadDays(s);
		days.TryGetValue(day, out long[] v);
		if (v == null) v = new long[2];
		if (amount >= 0) v[0] += amount; else v[1] += -amount;
		days[day] = v;
		var keep = days.Keys.OrderByDescending(k => k).Take(14).OrderBy(k => k);
		s.Data[KeyDays] = string.Join(";", keep.Select(k => k.ToString(CultureInfo.InvariantCulture) + ":" + days[k][0].ToString(CultureInfo.InvariantCulture) + ":" + days[k][1].ToString(CultureInfo.InvariantCulture)));
	}

	private static Dictionary<int, long[]> ReadDays(PlayerState s)
	{
		var r = new Dictionary<int, long[]>();
		if (s == null || !s.Data.TryGetValue(KeyDays, out string v) || string.IsNullOrEmpty(v)) return r;
		foreach (string part in v.Split(';'))
		{
			string[] p = part.Split(':');
			if (p.Length < 3) continue;
			if (!int.TryParse(p[0], out int d)) continue;
			long.TryParse(p[1], out long i);
			long.TryParse(p[2], out long o);
			r[d] = new[] { i, o };
		}
		return r;
	}

	public static List<(int day, long inc, long outc)> Days(int n)
	{
		var d = ReadDays(S);
		int today = DayNo;
		var list = new List<(int, long, long)>();
		for (int k = today - n + 1; k <= today; k++)
		{
			if (k < 1) continue;
			d.TryGetValue(k, out long[] v);
			list.Add((k, v?[0] ?? 0, v?[1] ?? 0));
		}
		return list;
	}

	public static List<Op> Ops(int max = KeepOps)
	{
		var list = new List<Op>();
		PlayerState s = S;
		if (s == null || !s.Data.TryGetValue(KeyOps, out string log) || string.IsNullOrEmpty(log)) return list;
		string[] lines = log.Split('\n');
		for (int i = lines.Length - 1; i >= 0 && list.Count < max; i--)
		{
			string[] p = lines[i].Split(new[] { '|' }, 7);
			if (p.Length < 7) continue;
			DateTime.TryParseExact(p[0], "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime t);
			int.TryParse(p[1], out int day);
			long.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out long a);
			list.Add(new Op { Time = t, Day = day, Clock = p[2], Biz = p[3], Amount = a, To = p[5].Length > 0 ? p[5][0] : 'B', Text = p[6] });
		}
		return list;
	}

	public static string Article(string text, long amount, char to)
	{
		string t = text ?? "";
		if (to == 'T') return t.StartsWith("Дивиденды") ? "Дивиденды" : "Перевод";
		if (to == 'N' && t.StartsWith("Доплачено")) return "Доплата с личного";
		if (amount >= 0)
		{
			if (t.StartsWith("Дивиденды")) return "Дивиденды";
			if (t.StartsWith("Бизнес продан")) return "Продажа бизнеса";
			if (t.Contains("Отмыв")) return "Отмывание";
			if (t.Contains("Крышеван")) return "Крышевание";
			if (t.StartsWith("Продажа") || t.StartsWith("Доставка курьером") || t.StartsWith("Оптовик") || t.StartsWith("Экспорт")) return "Продажи";
			if (t.StartsWith("Сотрудники") || t.Contains("(рабочие)")) return "Работа рабочих";
			if (t.StartsWith("Бонус") || t.StartsWith("Удачный") || t.StartsWith("Проблема")) return "Бонусы";
			return "Задания и контракты";
		}
		if (t.Contains("арплат") || t.Contains("ремия") || t.StartsWith("Охрана")) return "Зарплаты и охрана";
		if (t.StartsWith("Налог")) return "Налоги и содержание";
		if (t.StartsWith("Проверка") || t.Contains("штраф")) return "Штрафы";
		if (t.Contains("емонт") || t.StartsWith("Поломка")) return "Ремонт";
		if (t.StartsWith("Улучшение") || t.StartsWith("Darnell")) return "Улучшения";
		if (t.Contains("акупк") || t.Contains("сырь") || t.Contains("редства") || t.Contains("за грузом") || t.StartsWith("Уход")) return "Закупки";
		if (t.StartsWith("Кража")) return "Кражи";
		if (to == 'P') return "Свои покупки";
		return "Прочее";
	}
}
