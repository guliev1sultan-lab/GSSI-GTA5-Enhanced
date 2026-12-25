using System;
using System.Collections.Generic;
using System.Linq;
using GSSI.Core;

namespace GSSI.Items;

public class Stash
{
	private const string File = "stash.json";

	private readonly Dictionary<string, int> counts = new Dictionary<string, int>();

	public int TotalItems => counts.Values.Sum();

	public int Count(string id)
	{
		if (!counts.TryGetValue(id, out var value))
		{
			return 0;
		}
		return value;
	}

	public List<(ItemDef def, int count)> Stacks()
	{
		return (from kv in counts
			where kv.Value > 0
			select (ItemCatalog.Get(kv.Key), Value: kv.Value) into x
			where x.Item1 != null
			orderby x.Item1.Rarity descending, x.Item1.Name
			select x).ToList();
	}

	public void Load()
	{
		counts.Clear();
		InventoryFile inventoryFile = Storage.Load<InventoryFile>("stash.json");
		if (inventoryFile?.Items == null)
		{
			return;
		}
		foreach (InventoryEntry item in inventoryFile.Items)
		{
			if (item.Id != null && item.Count > 0 && ItemCatalog.Get(item.Id) != null)
			{
				counts[item.Id] = item.Count;
			}
		}
	}

	private void Save()
	{
		Storage.Save("stash.json", new InventoryFile
		{
			Items = counts.Select((KeyValuePair<string, int> kv) => new InventoryEntry
			{
				Id = kv.Key,
				Count = kv.Value
			}).ToList()
		});
	}

	public bool Deposit(Inventory inv, string id, int n)
	{
		if (n <= 0 || !inv.Remove(id, n))
		{
			return false;
		}
		counts[id] = Count(id) + n;
		Stats.Add("stash.in", n);
		Save();
		return true;
	}

	public bool Withdraw(Inventory inv, string id, int n)
	{
		int num = Count(id);
		if (n <= 0 || num < n)
		{
			return false;
		}
		if (num == n)
		{
			counts.Remove(id);
		}
		else
		{
			counts[id] = num - n;
		}
		inv.Add(id, n);
		Save();
		return true;
	}

	public int TakeOut(string id, int n)
	{
		int num = Math.Min(n, Count(id));
		if (num <= 0)
		{
			return 0;
		}
		if (num == Count(id))
		{
			counts.Remove(id);
		}
		else
		{
			counts[id] = Count(id) - num;
		}
		Save();
		return num;
	}

	public int DepositAll(Inventory inv)
	{
		int num = 0;
		foreach (var (itemDef, num2) in inv.Stacks())
		{
			if (Deposit(inv, itemDef.Id, num2))
			{
				num += num2;
			}
		}
		return num;
	}

	public int WithdrawAll(Inventory inv)
	{
		int num = 0;
		foreach (var (itemDef, num2) in Stacks())
		{
			if (Withdraw(inv, itemDef.Id, num2))
			{
				num += num2;
			}
		}
		return num;
	}

	public void Clear()
	{
		counts.Clear();
		Storage.Delete("stash.json");
	}
}
