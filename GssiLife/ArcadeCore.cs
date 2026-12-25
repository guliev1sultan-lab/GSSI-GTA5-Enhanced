using System;
using System.Collections.Generic;
using System.Globalization;

namespace GssiLife;

internal static class ArcadeCore
{
	internal sealed class CabinetType
	{
		internal readonly int Id;

		internal readonly string Name;

		internal readonly long Price;

		internal CabinetType(int id, string name, long price)
		{
			Id = id;
			Name = name;
			Price = price;
		}
	}

	internal const int Slots = 35;

	internal const int StreetCrimes = 10;

	internal static readonly CabinetType[] Types = new CabinetType[17]
	{
		new CabinetType(0, "Space Monkey 3: Bananas Gone Bad", 360000L),
		new CabinetType(1, "Badlands Revenge II", 362500L),
		new CabinetType(2, "The Wizard's Ruin", 420000L),
		new CabinetType(3, "Race and Chase: Street Legal", 410000L),
		new CabinetType(4, "Race and Chase: Get Truckin'", 369500L),
		new CabinetType(5, "Race and Chase: Crotch Rockets", 385000L),
		new CabinetType(6, "Defender of the Faith", 152500L),
		new CabinetType(7, "Monkey's Paradise", 90000L),
		new CabinetType(8, "Penetrator", 101500L),
		new CabinetType(9, "Invade and Persuade II", 245000L),
		new CabinetType(10, "Street Crimes: Gang Wars Edition", 0L),
		new CabinetType(11, "Мадам Назар Speaks (гадалка)", 315000L),
		new CabinetType(12, "Кран с игрушками", 295000L),
		new CabinetType(13, "Профессор любви", 261500L),
		new CabinetType(14, "Топор ярости", 666000L),
		new CabinetType(15, "QUB3D", 333000L),
		new CabinetType(16, "Camhedz", 362500L)
	};

	private static readonly int[][] Pairs = new int[4][]
	{
		new int[2] { 7, 8 },
		new int[2] { 13, 14 },
		new int[2] { 15, 16 },
		new int[2] { 30, 31 }
	};

	private static readonly int[][] StreetGroups = new int[4][]
	{
		new int[4] { 23, 24, 25, 26 },
		new int[4] { 3, 4, 5, 6 },
		new int[4] { 9, 10, 11, 12 },
		new int[4] { 17, 18, 19, 20 }
	};

	internal static CabinetType Type(int id)
	{
		CabinetType[] types = Types;
		foreach (CabinetType cabinetType in types)
		{
			if (cabinetType.Id == id)
			{
				return cabinetType;
			}
		}
		return null;
	}

	internal static bool PairOnly(int type)
	{
		return type == 4 || type == 16;
	}

	internal static bool WallOrPair(int type)
	{
		return type == 12 || type == 13 || type == 14;
	}

	internal static int PairMate(int slot)
	{
		int[][] pairs = Pairs;
		foreach (int[] array in pairs)
		{
			if (array[0] == slot)
			{
				return array[1];
			}
			if (array[1] == slot)
			{
				return array[0];
			}
		}
		return -1;
	}

	private static string Key(BusinessState b)
	{
		return b.Id + ".slots";
	}

	private static string OwnedKey(BusinessState b)
	{
		return b.Id + ".ownedCabinets";
	}

	internal static int OwnedMask(PlayerState s, BusinessState b)
	{
		int num = 1024;
		if (s.Data.TryGetValue(OwnedKey(b), out var value) && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			num |= result;
		}
		int[] array = Layout(s, b);
		foreach (int num2 in array)
		{
			if (num2 >= 0)
			{
				num |= 1 << num2;
			}
		}
		return num;
	}

	internal static bool Owns(PlayerState s, BusinessState b, int type)
	{
		return Type(type) != null && (OwnedMask(s, b) & (1 << type)) != 0;
	}

	internal static int[] Layout(PlayerState s, BusinessState b)
	{
		int[] array = new int[35];
		for (int i = 0; i < 35; i++)
		{
			array[i] = -1;
		}
		if (s.Data.TryGetValue(Key(b), out var value))
		{
			string[] array2 = value.Split(',');
			for (int i = 0; i < 35 && i < array2.Length; i++)
			{
				if (int.TryParse(array2[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) && Type(result) != null)
				{
					array[i] = result;
				}
			}
			return array;
		}
		int result2 = 0;
		if (s.Data.TryGetValue(b.Id + ".cabinets", out var value2))
		{
			int.TryParse(value2, out result2);
		}
		for (int i = 0; i < 35; i++)
		{
			if (result2 <= 0)
			{
				break;
			}
			if (PairMate(i) < 0 && !InStreetGroup(i))
			{
				array[i] = 7;
				result2--;
			}
		}
		return array;
	}

	private static bool InStreetGroup(int slot)
	{
		int[][] streetGroups = StreetGroups;
		foreach (int[] array in streetGroups)
		{
			if (Array.IndexOf(array, slot) >= 0)
			{
				return true;
			}
		}
		return false;
	}

	private static string Pack(int[] slots)
	{
		string[] array = new string[35];
		for (int i = 0; i < 35; i++)
		{
			array[i] = slots[i].ToString(CultureInfo.InvariantCulture);
		}
		return string.Join(",", array);
	}

	internal static int Occupied(PlayerState s, BusinessState b)
	{
		int num = 0;
		int[] array = Layout(s, b);
		foreach (int num2 in array)
		{
			if (num2 >= 0)
			{
				num++;
			}
		}
		return num;
	}

	internal static int DistinctTypes(int[] slots)
	{
		HashSet<int> hashSet = new HashSet<int>();
		foreach (int num in slots)
		{
			if (num >= 0 && num <= 13)
			{
				hashSet.Add(num);
			}
		}
		return hashSet.Count;
	}

	internal static int CrowdLevel(int[] slots)
	{
		int num = DistinctTypes(slots);
		int num2 = 0;
		foreach (int num3 in slots)
		{
			if (num3 >= 0)
			{
				num2++;
			}
		}
		if (num >= 13 && num2 >= 20)
		{
			return 6;
		}
		if (num >= 11 && num2 >= 17)
		{
			return 5;
		}
		if (num >= 9 && num2 >= 14)
		{
			return 4;
		}
		if (num >= 7 && num2 >= 9)
		{
			return 3;
		}
		if (num >= 5 && num2 >= 5)
		{
			return 2;
		}
		if (num >= 2 && num2 >= 2)
		{
			return 1;
		}
		return 0;
	}

	internal static int[] Place(int[] slots, int type)
	{
		switch (type)
		{
		case 10:
		{
			int[] array = slots;
			foreach (int num2 in array)
			{
				if (num2 == 10)
				{
					return null;
				}
			}
			int[][] pairs = StreetGroups;
			foreach (int[] collection in pairs)
			{
				if (AllFree(slots, collection))
				{
					return (int[])collection.Clone();
				}
			}
			return null;
		}
		case 11:
		{
			int[] array = new int[2] { 21, 22 };
			foreach (int num in array)
			{
				if (slots[num] < 0)
				{
					return new int[1] { num };
				}
			}
			return null;
		}
		default:
		{
			int[] array;
			if (WallOrPair(type))
			{
				array = new int[3] { 0, 1, 2 };
				foreach (int num in array)
				{
					if (slots[num] < 0)
					{
						return new int[1] { num };
					}
				}
			}
			int[][] pairs;
			if (PairOnly(type) || WallOrPair(type))
			{
				pairs = Pairs;
				foreach (int[] array2 in pairs)
				{
					if (AllFree(slots, array2))
					{
						return (int[])array2.Clone();
					}
				}
				return null;
			}
			List<int> list = new List<int>();
			for (int j = 0; j < 35; j++)
			{
				if (PairMate(j) < 0 && !InStreetGroup(j) && j != 21 && j != 22)
				{
					list.Add(j);
				}
			}
			array = new int[2] { 21, 22 };
			for (int i = 0; i < array.Length; i++)
			{
				int j = array[i];
				list.Add(j);
			}
			pairs = StreetGroups;
			foreach (int[] collection in pairs)
			{
				list.AddRange(collection);
			}
			pairs = Pairs;
			foreach (int[] array2 in pairs)
			{
				list.AddRange(array2);
			}
			foreach (int item in list)
			{
				if (slots[item] < 0)
				{
					return new int[1] { item };
				}
			}
			return null;
		}
		}
	}

	private static bool AllFree(int[] slots, int[] set)
	{
		foreach (int num in set)
		{
			if (slots[num] >= 0)
			{
				return false;
			}
		}
		return true;
	}

	internal static List<int[]> Placements(int[] slots, int type)
	{
		List<int[]> list = new List<int[]>();
		if (Type(type) == null)
		{
			return list;
		}
		switch (type)
		{
		case 10:
		{
			int[] array = slots;
			foreach (int num2 in array)
			{
				if (num2 == 10)
				{
					return list;
				}
			}
			int[][] pairs = StreetGroups;
			foreach (int[] array3 in pairs)
			{
				if (AllFree(slots, array3))
				{
					list.Add((int[])array3.Clone());
				}
			}
			return list;
		}
		case 11:
		{
			int[] array = new int[2] { 21, 22 };
			foreach (int num in array)
			{
				if (slots[num] < 0)
				{
					list.Add(new int[1] { num });
				}
			}
			return list;
		}
		default:
		{
			if (WallOrPair(type))
			{
				int[] array = new int[3] { 0, 1, 2 };
				for (int i = 0; i < array.Length; i++)
				{
					int num = array[i];
					if (slots[num] < 0)
					{
						list.Add(new int[1] { num });
					}
				}
			}
			if (PairOnly(type) || WallOrPair(type))
			{
				int[][] pairs = Pairs;
				foreach (int[] array2 in pairs)
				{
					if (AllFree(slots, array2))
					{
						list.Add((int[])array2.Clone());
					}
				}
				return list;
			}
			for (int num = 0; num < 35; num++)
			{
				if (slots[num] < 0)
				{
					list.Add(new int[1] { num });
				}
			}
			return list;
		}
		}
	}

	internal static bool BuyType(PlayerState s, BusinessState b, int type, Action save)
	{
		CabinetType cabinetType = Type(type);
		if (cabinetType == null || b == null || !b.Owned || Owns(s, b, type) || !BusinessBank.CanSpend(GssiLedger.KeyOf(b), cabinetType.Price))
		{
			return false;
		}
		string key = OwnedKey(b);
		string value;
		bool flag = s.Data.TryGetValue(key, out value);
		long bank = s.Bank;
		s.Data[key] = (OwnedMask(s, b) | (1 << type)).ToString(CultureInfo.InvariantCulture);
		try
		{
			save();
		}
		catch
		{
			s.Bank = bank;
			if (flag)
			{
				s.Data[key] = value;
			}
			else
			{
				s.Data.Remove(key);
			}
			throw;
		}
		GssiLedger.Expense(b, cabinetType.Price, "Улучшение: игровой автомат");
		return true;
	}

	internal static bool PlaceAt(PlayerState s, BusinessState b, int type, int[] at, Action save)
	{
		if (!Owns(s, b, type) || at == null)
		{
			return false;
		}
		int[] array = Layout(s, b);
		bool flag = false;
		foreach (int[] item in Placements(array, type))
		{
			if (item.Length != at.Length)
			{
				continue;
			}
			flag = true;
			for (int i = 0; i < at.Length; i++)
			{
				if (item[i] != at[i])
				{
					flag = false;
				}
			}
			if (!flag)
			{
				continue;
			}
			break;
		}
		if (!flag)
		{
			return false;
		}
		string key = Key(b);
		string value;
		bool flag2 = s.Data.TryGetValue(key, out value);
		foreach (int num in at)
		{
			array[num] = type;
		}
		s.Data[key] = Pack(array);
		try
		{
			save();
		}
		catch
		{
			if (flag2)
			{
				s.Data[key] = value;
			}
			else
			{
				s.Data.Remove(key);
			}
			throw;
		}
		return true;
	}

	internal static bool RemoveAt(PlayerState s, BusinessState b, int slot, Action save)
	{
		int[] array = Layout(s, b);
		if (slot < 0 || slot >= 35 || array[slot] < 0)
		{
			return false;
		}
		int num = array[slot];
		List<int> list = new List<int>();
		list.Add(slot);
		if (num == 10)
		{
			int[][] streetGroups = StreetGroups;
			foreach (int[] array2 in streetGroups)
			{
				if (Array.IndexOf(array2, slot) >= 0)
				{
					list.Clear();
					list.AddRange(array2);
					break;
				}
				if ((PairOnly(num) || WallOrPair(num)) && PairMate(slot) >= 0 && array[PairMate(slot)] == num)
				{
					list.Add(PairMate(slot));
				}
			}
		}
		string key = Key(b);
		string value;
		bool flag = s.Data.TryGetValue(key, out value);
		foreach (int item in list)
		{
			array[item] = -1;
		}
		s.Data[key] = Pack(array);
		try
		{
			save();
		}
		catch
		{
			if (flag)
			{
				s.Data[key] = value;
			}
			else
			{
				s.Data.Remove(key);
			}
			throw;
		}
		return true;
	}
}
