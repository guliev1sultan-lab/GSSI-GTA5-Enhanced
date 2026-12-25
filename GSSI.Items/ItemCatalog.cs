using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Items;

public static class ItemCatalog
{
	private static readonly Dictionary<string, ItemDef> byId = new Dictionary<string, ItemDef>();

	private static readonly int[] RarityWeights = new int[5] { 60, 25, 10, 4, 1 };

	public static IReadOnlyList<ItemDef> All { get; private set; } = new List<ItemDef>();

	public static ItemDef Get(string id)
	{
		if (id == null || !byId.TryGetValue(id, out var value))
		{
			return null;
		}
		return value;
	}

	public static void Load()
	{
		if (All.Count > 0)
		{
			return;
		}
		List<ItemDef> list = new List<ItemDef>();
		using (Stream stream = typeof(ItemCatalog).Assembly.GetManifestResourceStream("items.txt"))
		{
			using StreamReader streamReader = new StreamReader(stream, Encoding.UTF8);
			string text;
			while ((text = streamReader.ReadLine()) != null)
			{
				if (text.Length != 0 && text[0] != '#')
				{
					string[] array = text.Split('|');
					if (array.Length == 9)
					{
						int result;
						ItemDef itemDef = new ItemDef
						{
							Id = array[0].Trim(),
							Category = ((array[1] == "g") ? ItemCategory.Gang : ((array[1] == "r") ? ItemCategory.Rp : ItemCategory.Everyday)),
							Rarity = ParseRarity(array[2]),
							Price = (int.TryParse(array[3], out result) ? result : 0),
							Use = array[6].Trim(),
							NameEn = array[7].Trim(),
							NameRu = array[8].Trim()
						};
						list.Add(itemDef);
						byId[itemDef.Id] = itemDef;
					}
				}
			}
		}
		All = list;
		Log.Write($"Item catalog: {list.Count} items.");
	}

	private static Rarity ParseRarity(string s)
	{
		return s switch
		{
			"u" => Rarity.Uncommon,
			"r" => Rarity.Rare,
			"e" => Rarity.Epic,
			"l" => Rarity.Legendary,
			_ => Rarity.Common,
		};
	}

	public static Col Color(Rarity r)
	{
		return r switch
		{
			Rarity.Uncommon => new Col(76, 200, 96),
			Rarity.Rare => new Col(64, 146, 245),
			Rarity.Epic => new Col(170, 92, 245),
			Rarity.Legendary => new Col(255, 140, 30),
			_ => new Col(160, 166, 178),
		};
	}

	public static string RarityName(Rarity r)
	{
		return Loc.T("rarity." + r.ToString().ToLowerInvariant());
	}

	public static string CategoryName(ItemCategory c)
	{
		return Loc.T("cat." + c.ToString().ToLowerInvariant());
	}

	public static ItemDef Roll(ItemCategory category, Random rnd)
	{
		int num = rnd.Next(100);
		int num2 = 0;
		Rarity rarity = Rarity.Common;
		for (int i = 0; i < RarityWeights.Length; i++)
		{
			num2 += RarityWeights[i];
			if (num < num2)
			{
				rarity = (Rarity)i;
				break;
			}
		}
		int r;
		for (r = (int)rarity; r >= 0; r--)
		{
			List<ItemDef> list = All.Where((ItemDef d) => d.Category == category && d.Rarity == (Rarity)r).ToList();
			if (list.Count > 0)
			{
				return list[rnd.Next(list.Count)];
			}
		}
		return null;
	}
}
