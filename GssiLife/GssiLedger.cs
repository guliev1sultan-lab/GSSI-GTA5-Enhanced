using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace GssiLife;

public static class GssiLedger
{
	internal static PlayerState State;
	private const int Keep = 300;

	public struct Entry
	{
		public DateTime Time;
		public string Category;
		public long Amount;
		public string Text;
	}

	private static string Resolve(string category, out string id)
	{
		id = null;
		if (State != null && category != null && State.Businesses.TryGetValue(category, out BusinessState b) && !string.IsNullOrEmpty(b.Category) && b.Category != category)
		{
			id = category;
			return b.Category;
		}
		return category;
	}

	internal static string KeyOf(BusinessState b) => b == null ? null : (McExtras.TypeOf(b.Category) >= 0 ? b.Id : b.Category);
	public static void Income(BusinessState b, long amount, string text) => Income(KeyOf(b), amount, text);
	public static void Expense(BusinessState b, long amount, string text) => Expense(KeyOf(b), amount, text);

	public static void Income(string category, long amount, string text)
	{
		if (amount <= 0) return;
		category = Resolve(category, out string bizId);
		Add(category, amount, bizId != null ? "[" + bizId + "] " + text : text, bizId);
		long dirtyPart = DirtyMoney.OnIncome(State, category, amount, text);
		BusinessBank.OnIncome(category, bizId, amount, dirtyPart, text);

		if (text == "Бизнес продан" || text == "Удачный день" || text == BonusText || (text != null && text.StartsWith("Бизнесы: "))) return;
		try
		{
			if (State == null || !OwnerPicks.Mech("ceo_office", "gssi")) return;
			int n = GssiEconomy.Owned(State).Count();
			if (n <= 0) return;
			long bonus = amount * Math.Min(15, n) / 100;
			if (bonus <= 0) return;
			Add("ceo_office", bonus, BonusText);
			BusinessBank.Deposit("ceo_office", bonus, BonusText);
		}
		catch (Exception ex) { GssiLog.Write("gssi bonus: " + ex.Message); }
	}

	private const string BonusText = "Бонус империи";

	public static void Expense(string category, long amount, string text)
	{
		if (amount <= 0) return;
		category = Resolve(category, out string bizId);
		Add(category, -amount, bizId != null ? "[" + bizId + "] " + text : text, bizId);
		BusinessBank.OnExpense(category, bizId, amount, text);
	}

	public static void IncomeById(string businessId, long amount, string text)
	{
		Income(businessId, amount, text);
	}

	private static void Add(string category, long amount, string text, string bizId = null)
	{
		try
		{
			PlayerState s = State;
			if (s == null) return;
			category = string.IsNullOrEmpty(category) ? "other" : category;
			string key = (amount >= 0 ? "ledger.in." : "ledger.out.") + category;
			s.Data.TryGetValue(key, out string old);
			long.TryParse(old, NumberStyles.Integer, CultureInfo.InvariantCulture, out long total);
			s.Data[key] = (total + Math.Abs(amount)).ToString(CultureInfo.InvariantCulture);
			if (bizId != null)
			{
				string ik = (amount >= 0 ? "ledger.in." : "ledger.out.") + bizId;
				s.Data.TryGetValue(ik, out string iold);
				long.TryParse(iold, NumberStyles.Integer, CultureInfo.InvariantCulture, out long itotal);
				s.Data[ik] = (itotal + Math.Abs(amount)).ToString(CultureInfo.InvariantCulture);
			}
			string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + "|" + category + "|" + amount.ToString(CultureInfo.InvariantCulture) + "|" + (text ?? "").Replace("|", "/").Replace("\n", " ");
			s.Data.TryGetValue("ledger.log", out string log);
			var lines = string.IsNullOrEmpty(log) ? new List<string>() : log.Split('\n').ToList();
			lines.Add(line);
			if (lines.Count > Keep) lines.RemoveRange(0, lines.Count - Keep);
			s.Data["ledger.log"] = string.Join("\n", lines);
			GssiLog.Write("ledger: " + line);
		}
		catch (Exception ex)
		{
			GssiLog.Write("ledger: " + ex.Message);
		}
	}

	public static long TotalIn(string category) => Read("ledger.in." + category);
	public static long TotalOut(string category) => Read("ledger.out." + category);

	private static long Read(string key)
	{
		if (State == null || !State.Data.TryGetValue(key, out string v)) return 0;
		long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out long r);
		return r;
	}

	public static List<Entry> Recent(int max)
	{
		var list = new List<Entry>();
		if (State == null || !State.Data.TryGetValue("ledger.log", out string log) || string.IsNullOrEmpty(log)) return list;
		string[] lines = log.Split('\n');
		for (int i = lines.Length - 1; i >= 0 && list.Count < max; i--)
		{
			string[] p = lines[i].Split(new[] { '|' }, 4);
			if (p.Length < 4) continue;
			DateTime.TryParseExact(p[0], "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime t);
			long.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out long a);
			list.Add(new Entry { Time = t, Category = p[1], Amount = a, Text = p[3] });
		}
		return list;
	}

	public static long Since(TimeSpan span, bool income)
	{
		DateTime from = DateTime.Now - span;
		long sum = 0;
		foreach (Entry e in Recent(Keep))
		{
			if (e.Time < from) break;
			if (income ? e.Amount > 0 : e.Amount < 0) sum += Math.Abs(e.Amount);
		}
		return sum;
	}
}
