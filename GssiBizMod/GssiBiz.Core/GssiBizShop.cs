using System;
using System.Collections.Generic;
using GssiBiz.Models;
using GTA.UI;

namespace GssiBiz.Core;

public static class GssiBizShop
{
	private static IReadOnlyList<BusinessDefinition> defs;
	private static BusinessManager mgr;
	private static Action refresh;
	private static BusinessValueService valuation;

	internal static void Init(IReadOnlyList<BusinessDefinition> definitions, BusinessManager manager, Action refreshBlips, BusinessValueService valueService = null)
	{
		valuation = valueService;
		defs = definitions;
		mgr = manager;
		refresh = refreshBlips;
	}

	public static bool Ready => defs != null && mgr != null;

	public sealed class Info
	{
		public string Id, Name, Category;
		public int Price, Daily;
		public float X, Y, Z;
		public bool Owned;
	}

	public static List<Info> List()
	{
		var res = new List<Info>();
		if (!Ready) return res;
		foreach (BusinessDefinition d in defs)
		{
			res.Add(new Info
			{
				Id = d.Id, Name = d.Name, Category = d.Category, Price = d.PurchasePrice,
				Daily = mgr.GetDailyIncome(d, 1),
				X = d.PurchaseInteractionPoint.X, Y = d.PurchaseInteractionPoint.Y, Z = d.PurchaseInteractionPoint.Z,
				Owned = mgr.IsOwned(d.Id)
			});
		}
		return res;
	}

	public static bool IsOwned(string id) => Ready && mgr.IsOwned(id);

	private static BusinessDefinition Def(string id)
	{
		if (defs != null) foreach (BusinessDefinition d in defs) if (string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase)) return d;
		return null;
	}

	private static readonly Dictionary<string, KeyValuePair<int, long>> sellCache = new Dictionary<string, KeyValuePair<int, long>>();

	public static long SellValue(string id)
	{
		try
		{

			int now = GTA.Game.GameTime;
			if (sellCache.TryGetValue(id, out KeyValuePair<int, long> c) && now - c.Key < 1000 && now >= c.Key) return c.Value;
			BusinessDefinition d = Def(id);
			long v = d == null || valuation == null || !mgr.IsOwned(id) ? -1 : valuation.GetQuote(d).ResalePrice;
			sellCache[id] = new KeyValuePair<int, long>(now, v);
			return v;
		}
		catch { return -1; }
	}

	public static string Sell(string id)
	{
		BusinessDefinition d = Def(id);
		if (d == null || valuation == null) return "GSSI ещё загружается.";
		if (!mgr.IsOwned(id)) return "Этот бизнес не ваш.";
		if (!valuation.CanSell(d, out string reason)) return reason;
		sellCache.Remove(id);
		if (!valuation.TrySell(d, out int payout, out string error)) return error ?? "Не удалось продать.";
		try { refresh?.Invoke(); } catch { }
		GssiLife.GssiLog.Write("mazebank all: sold " + id + " for " + payout);
		return d.Name + " продан за $" + payout.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
	}

	internal static bool Buy(BusinessDefinition definition, string via, out string error)
	{
		error = null;
		if (mgr == null) { error = "GSSI ещё загружается."; return false; }
		bool ok = mgr.TryPurchase(definition, out error);
		if (ok)
		{
			Notification.PostTicker("~g~Покупка успешна.~s~~n~Теперь ваш:~n~" + definition.Name, isImportant: false, cacheMessage: false);
			try { refresh?.Invoke(); } catch { }
		}
		else
		{
			Notification.PostTicker("~r~Покупка не удалась.~s~~n~" + error, isImportant: true, cacheMessage: false);
		}
		GssiLife.GssiLog.Write("mazebank all: buy " + definition.Id + " via " + via + (ok ? " ok" : " fail: " + error));
		return ok;
	}

	public static bool Buy(string id, out string error)
	{
		error = null;
		BusinessDefinition found = null;
		if (defs != null) foreach (BusinessDefinition d in defs) if (string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase)) { found = d; break; }
		if (found == null) { error = "Нет такого бизнеса."; return false; }
		return Buy(found, "site", out error);
	}
}
