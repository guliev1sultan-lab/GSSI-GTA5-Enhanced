using System.Collections.Generic;
using System.Linq;
using GSSI.Core;

namespace GSSI.Items;

public class Inventory
{
	private const string File = "inventory.json";

	private readonly Dictionary<string, int> counts = new Dictionary<string, int>();

	public int TotalItems => counts.Values.Sum();

	public int TotalValue => counts.Sum((KeyValuePair<string, int> kv) => (ItemCatalog.Get(kv.Key)?.Price ?? 0) * kv.Value);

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
		InventoryFile inventoryFile = Storage.Load<InventoryFile>("inventory.json");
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

	public void Save()
	{
		Storage.Save("inventory.json", new InventoryFile
		{
			Items = counts.Select((KeyValuePair<string, int> kv) => new InventoryEntry
			{
				Id = kv.Key,
				Count = kv.Value
			}).ToList()
		});
	}

	public void Add(string id, int n = 1)
	{
		counts[id] = Count(id) + n;
		Save();
	}

	public bool Remove(string id, int n = 1)
	{
		int num = Count(id);
		if (num < n)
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
		Save();
		return true;
	}

	public void Clear()
	{
		counts.Clear();
		Storage.Delete("inventory.json");
	}
}
