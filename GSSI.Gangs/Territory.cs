using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;

namespace GSSI.Gangs;

public partial class Territory
{
	private const float MinX = -4000f;

	private const float MaxX = 4400f;

	private const float MinY = -4000f;

	private const float MaxY = 8400f;

	private const float CityX1 = -3200f;

	private const float CityX2 = 1900f;

	private const float CityY1 = -3700f;

	private const float CityY2 = 1600f;

	private const float Snap = 5f;

	private float DistrictArea = 160000f;

	public const int StartDistricts = 5;

	public const int BigGangDistricts = 12;

	public const int BigGangs = 2;

	private const string File = "territories.json";

	private readonly List<Zone> zones = new List<Zone>();

	private readonly Dictionary<int, List<Zone>> districts = new Dictionary<int, List<Zone>>();

	private readonly Dictionary<int, HashSet<int>> districtNeighbours = new Dictionary<int, HashSet<int>>();

	private readonly List<int> blips = new List<int>();

	private readonly Dictionary<int, int> resources = new Dictionary<int, int>();

	private readonly Dictionary<int, List<string>> buildings = new Dictionary<int, List<string>>();

	private readonly Dictionary<int, int> stashRes = new Dictionary<int, int>();

	private readonly Dictionary<int, int> stashMoney = new Dictionary<int, int>();

	private readonly Dictionary<int, float> stashCarry = new Dictionary<int, float>();

	public Func<string> OverflowGang = () => "";

	public Func<int> OverflowPercent = () => 20;

	public Func<int, int> FighterBonus = (int d) => 0;

	private readonly Random resRnd = new Random();

	public const int FreshResources = 25;

	private bool dirty;

	private int seed;

	private const int WaterTestVersion = 3;

	private static bool useHeightmap = true;

	private const float SeaLevelLand = 1.2f;

	private List<(Vector2 a, Vector2 b, int d1, int d2)> borders;

	private const float SpeckArea = 40000f;

	private const int DisplayMapOnly = 3;

	public static int MaxFighters => Difficulty.MaxFighters;

	public int Revision { get; private set; }

	public IReadOnlyList<Zone> AllZones => zones;

	public bool Loaded { get; private set; }

	public List<WarState> Wars { get; private set; } = new List<WarState>();

	public IEnumerable<int> DistrictIds => districts.Keys;

	public event Action<string, int> ResourcesChanged;

	public event Action<int, string, string> OwnerChanged;

	public IReadOnlyList<string> Buildings(int d)
	{
		if (!buildings.TryGetValue(d, out var value))
		{
			return Array.Empty<string>();
		}
		return value;
	}

	public bool HasBuilding(int d, string id)
	{
		if (buildings.TryGetValue(d, out var value))
		{
			return value.Contains(id);
		}
		return false;
	}

	public void AddBuilding(int d, string id)
	{
		if (!buildings.TryGetValue(d, out var value))
		{
			value = (buildings[d] = new List<string>());
		}
		if (!value.Contains(id))
		{
			value.Add(id);
		}
		Save();
	}

	public void RemoveBuilding(int d, string id)
	{
		if (buildings.TryGetValue(d, out var value) && value.Remove(id))
		{
			Save();
		}
	}

	public int StashRes(int d)
	{
		if (!stashRes.TryGetValue(d, out var value))
		{
			return 0;
		}
		return value;
	}

	public int StashMoney(int d)
	{
		if (!stashMoney.TryGetValue(d, out var value))
		{
			return 0;
		}
		return value;
	}

	public void AdjustStash(int d, int res, int money, bool save = true)
	{
		stashRes[d] = Math.Max(0, StashRes(d) + res);
		stashMoney[d] = Math.Max(0, StashMoney(d) + money);
		Revision++;
		if (save)
		{
			Save();
		}
		else
		{
			dirty = true;
		}
	}

	public int Resources(int d)
	{
		if (!resources.TryGetValue(d, out var value))
		{
			return 0;
		}
		return value;
	}

	public void SetResources(int d, int value)
	{
		resources[d] = Math.Max(0, Math.Min(100, value));
		Revision++;
		Save();
	}

	public int TotalResources(string gangId, Settings s)
	{
		return ((IEnumerable<int>)DistrictsOf(gangId, s)).Sum((Func<int, int>)Resources);
	}

	public bool SpendResources(string gangId, int amount, Settings s)
	{
		if (amount <= 0)
		{
			return true;
		}
		List<int> list = (from d in DistrictsOf(gangId, s)
			where Resources(d) > 0
			select d).ToList();
		if (((IEnumerable<int>)list).Sum((Func<int, int>)Resources) < amount)
		{
			return false;
		}
		int num = amount;
		while (num > 0)
		{
			list = list.Where((int d) => Resources(d) > 0).OrderByDescending(Resources).ToList();
			int val = Math.Max(1, num / list.Count);
			foreach (int item in list)
			{
				if (num == 0)
				{
					break;
				}
				int num2 = Math.Min(Math.Min(val, Resources(item)), num);
				resources[item] = Resources(item) - num2;
				num -= num2;
				if (num2 > 0)
				{
					this.ResourcesChanged?.Invoke(gangId, -num2);
				}
			}
		}
		Revision++;
		Save();
		return true;
	}

	public int GiveResources(string gangId, int amount, Settings s)
	{
		List<int> list = DistrictsOf(gangId, s);
		if (list.Count == 0 || amount <= 0)
		{
			return 0;
		}
		int num = 0;
		int num2 = amount;
		for (int i = 0; i < 10; i++)
		{
			if (num2 <= 0)
			{
				break;
			}
			List<int> list2 = list.Where((int d) => Resources(d) < 100).ToList();
			if (list2.Count == 0)
			{
				break;
			}
			int val = Math.Max(1, num2 / list2.Count);
			foreach (int item in list2)
			{
				if (num2 == 0)
				{
					break;
				}
				int num3 = AdjustResources(item, Math.Min(val, num2), save: false);
				num += num3;
				num2 -= num3;
			}
		}
		Save();
		return num;
	}

	public int DrainResources(string gangId, int amount, Settings s)
	{
		int num = Math.Min(amount, TotalResources(gangId, s));
		if (!SpendResources(gangId, num, s))
		{
			return 0;
		}
		return num;
	}

	public int AdjustResources(int d, int delta, bool save = true)
	{
		int num = Resources(d);
		resources[d] = Math.Max(0, Math.Min(100, num + delta));
		Revision++;
		int num2 = resources[d] - num;
		if (delta > num2 && delta > 0 && DistrictOwner(d) != "" && DistrictOwner(d) == OverflowGang())
		{
			stashCarry.TryGetValue(d, out var value);
			value += (float)((delta - num2) * OverflowPercent()) / 100f;
			int num3 = (int)value;
			stashCarry[d] = value - (float)num3;
			if (num3 > 0)
			{
				stashRes[d] = StashRes(d) + num3;
			}
		}
		if (num2 != 0)
		{
			this.ResourcesChanged?.Invoke(DistrictOwner(d), num2);
		}
		if (save)
		{
			Save();
		}
		else
		{
			dirty = true;
		}
		return num2;
	}

	public void SaveIfDirty()
	{
		if (dirty)
		{
			Save();
		}
	}

	public int Fighters(int d)
	{
		if (!(DistrictOwner(d) == ""))
		{
			return (int)Math.Round((float)(Resources(d) * MaxFightersOf(d)) / 100f);
		}
		return 0;
	}

	public int MaxFightersOf(int d)
	{
		return MaxFighters + FighterBonus(d);
	}

	public string AreaName(int d)
	{
		string text = (from z in DistrictZones(d)
			group z by z.Code into g
			orderby g.Sum((Zone z) => z.Area) descending
			select g).FirstOrDefault()?.Key;
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		string localizedString = Game.GetLocalizedString(text);
		if (!string.IsNullOrEmpty(localizedString) && !(localizedString == "NULL"))
		{
			return localizedString;
		}
		return text;
	}

	public void Reset()
	{
		HideBlips();
		zones.Clear();
		districts.Clear();
		districtNeighbours.Clear();
		borders = null;
		Wars = new List<WarState>();
		buildings.Clear();
		stashRes.Clear();
		stashMoney.Clear();
		stashCarry.Clear();
		Loaded = false;
		Storage.Delete("territories.json");
	}

	public static bool Active(Zone z, Settings s)
	{
		if (z.World)
		{
			return s.WorldTerritories;
		}
		return true;
	}

	public int CountFor(string gangId, Settings s)
	{
		return zones.Count((Zone z) => z.Gang == gangId && Active(z, s));
	}

	public Zone ZoneAt(Vector3 p, Settings s)
	{
		foreach (Zone zone in zones)
		{
			if (zone.Contains(p.X, p.Y))
			{
				return Active(zone, s) ? zone : null;
			}
		}
		return null;
	}

	public string OwnerAt(Vector3 p, Settings s)
	{
		Zone zone = ZoneAt(p, s);
		if (zone != null && !(zone.Gang == ""))
		{
			return zone.Gang;
		}
		return null;
	}

	public List<Zone> DistrictZones(int district)
	{
		if (!districts.TryGetValue(district, out var value))
		{
			return new List<Zone>();
		}
		return value;
	}

	public string DistrictOwner(int d)
	{
		if (!districts.TryGetValue(d, out var value) || value.Count <= 0)
		{
			return "";
		}
		return value[0].Gang;
	}

	public bool DistrictActive(int d, Settings s)
	{
		if (districts.TryGetValue(d, out var value) && value.Count > 0)
		{
			return Active(value[0], s);
		}
		return false;
	}

	public Vector2 DistrictCenter(int d)
	{
		List<Zone> list = DistrictZones(d);
		if (list.Count == 0)
		{
			return Vector2.Zero;
		}
		float num = 0f;
		float num2 = 0f;
		float num3 = 0f;
		foreach (Zone item in list)
		{
			num += item.Area;
			num2 += item.Center.X * item.Area;
			num3 += item.Center.Y * item.Area;
		}
		return new Vector2(num2 / num, num3 / num);
	}

	public IEnumerable<int> Neighbours(int d)
	{
		if (!districtNeighbours.TryGetValue(d, out var value))
		{
			return Array.Empty<int>();
		}
		return value;
	}

	public List<int> DistrictsOf(string gangId, Settings s)
	{
		return (from kv in districts
			where kv.Value[0].Gang == gangId && Active(kv.Value[0], s)
			select kv.Key).ToList();
	}

	public List<int> AllDistrictsOf(string gangId)
	{
		return (from kv in districts
			where kv.Value[0].Gang == gangId
			select kv.Key).ToList();
	}

	public void SetDistrictOwner(int district, string gangId)
	{
		string text = DistrictOwner(district);
		if (text != (gangId ?? ""))
		{
			buildings.Remove(district);
			stashRes.Remove(district);
			stashMoney.Remove(district);
		}
		SetOwnerNoSave(district, gangId ?? "");
		Save();
		this.OwnerChanged?.Invoke(district, text, gangId ?? "");
	}

	public void LoadOrGenerate(Settings settings)
	{
		zones.Clear();
		TerritoryFile territoryFile = Storage.Load<TerritoryFile>("territories.json");
		if (territoryFile != null && territoryFile.Version == 4 && territoryFile.Zones != null && territoryFile.Zones.Count > 0)
		{
			foreach (Zone zone in territoryFile.Zones)
			{
				if (zone.Gang == null)
				{
					zone.Gang = "";
				}
				if (zone.Code == null)
				{
					zone.Code = "";
				}
				zones.Add(zone);
			}
			Wars = territoryFile.Wars ?? new List<WarState>();
			resources.Clear();
			buildings.Clear();
			stashRes.Clear();
			stashMoney.Clear();
			if (territoryFile.Districts != null)
			{
				foreach (DistrictData district in territoryFile.Districts)
				{
					resources[district.Id] = district.Resources;
					if (district.Buildings != null && district.Buildings.Count > 0)
					{
						buildings[district.Id] = district.Buildings;
					}
					if (district.StashRes > 0)
					{
						stashRes[district.Id] = district.StashRes;
					}
					if (district.StashMoney > 0)
					{
						stashMoney[district.Id] = district.StashMoney;
					}
				}
			}
			seed = territoryFile.Seed;
			Log.Write($"Loaded {zones.Count} territories, {Wars.Count} wars.");
			bool flag = false;
			LogHeights();
			if (territoryFile.WaterPass < 3)
			{
				List<Zone> list = zones.Where((Zone z) => Sample(z.X1, z.Y1, z.X2, z.Y2).water).ToList();
				if ((float)list.Count <= (float)zones.Count * 0.3f)
				{
					foreach (Zone item in list)
					{
						zones.Remove(item);
					}
					Log.Write($"Removed {list.Count} territories over water.");
				}
				else
				{
					Log.Write($"Water test flagged {list.Count}/{zones.Count} territories: too many, nothing removed.");
				}
				Log.Write($"Removed {RemoveSpecks()} lonely specks of territory.");
				flag = true;
			}
			IndexDistricts();
			EnsureIsland(settings);
			if (flag)
			{
				Wars.RemoveAll((WarState w) => !districts.ContainsKey(w.District));
				foreach (int item2 in resources.Keys.Where((int d) => !districts.ContainsKey(d)).ToList())
				{
					resources.Remove(item2);
				}
				Save();
			}
			bool flag2 = false;
			foreach (int key in districts.Keys)
			{
				if (DistrictOwner(key) != "" && !resources.ContainsKey(key))
				{
					resources[key] = resRnd.Next(30, 81);
					flag2 = true;
				}
			}
			if (flag2)
			{
				Save();
			}
		}
		else
		{
			Generate(settings, Environment.TickCount);
		}
		Loaded = true;
	}

	private void Generate(Settings settings, int newSeed)
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		LogHeights();
		Random rnd = new Random(newSeed);
		DistrictArea = (float)Math.Max(150, settings.DistrictSize) * (float)Math.Max(150, settings.DistrictSize);
		List<(float, float, float, float)> list = new List<(float, float, float, float)>();
		Split(-4000f, -4000f, 4400f, 8400f, rnd, settings.ZoneMin, settings.ZoneMax, list);
		useHeightmap = true;
		List<(string, bool, bool)> list2 = list.Select<(float, float, float, float), (string, bool, bool)>(((float x1, float y1, float x2, float y2) r) => Sample(r.x1, r.y1, r.x2, r.y2)).ToList();
		int num = list2.Count<(string, bool, bool)>(((string code, bool water, bool oceanByName) s) => !s.water);
		int num2 = list2.Count<(string, bool, bool)>(((string code, bool water, bool oceanByName) s) => !s.oceanByName);
		if ((float)num < (float)num2 * 0.7f)
		{
			useHeightmap = false;
			Log.Write($"Heightmap water test kept only {num} of {num2} blocks: using zone names only.");
		}
		int num3 = 0;
		for (int i = 0; i < list.Count; i++)
		{
			(float, float, float, float) tuple = list[i];
			var (code, flag, flag2) = list2[i];
			if (!(useHeightmap ? flag : flag2))
			{
				bool flag3 = tuple.Item3 > -3200f && tuple.Item1 < 1900f && tuple.Item4 > -3700f && tuple.Item2 < 1600f;
				List<Zone> list3 = zones;
				Zone zone = new Zone();
				num3 = (zone.Id = num3 + 1);
				zone.X1 = tuple.Item1;
				zone.Y1 = tuple.Item2;
				zone.X2 = tuple.Item3;
				zone.Y2 = tuple.Item4;
				zone.World = !flag3;
				zone.Code = code;
				list3.Add(zone);
			}
		}
		int num4 = RemoveSpecks();
		if (num4 > 0)
		{
			Log.Write($"Removed {num4} lonely specks of territory.");
		}
		BuildDistricts();
		IndexDistricts();
		resources.Clear();
		AssignStart(settings, rnd);
		EnsureIsland(settings);
		Wars = new List<WarState>();
		seed = newSeed;
		Log.Write($"Generated {zones.Count} territories in {districts.Count} districts from {list.Count} rectangles " + $"in {stopwatch.ElapsedMilliseconds} ms, seed {newSeed}.");
		Save();
	}

	private static void Split(float x1, float y1, float x2, float y2, Random rnd, float min, float max, List<(float, float, float, float)> output)
	{
		float num = x2 - x1;
		float num2 = y2 - y1;
		bool flag = num >= 2f * min;
		bool flag2 = num2 >= 2f * min;
		bool num3 = num > max || num2 > max;
		bool flag3 = (flag || flag2) && rnd.NextDouble() < 0.45;
		if ((!num3 && !flag3) || (!flag && !flag2))
		{
			output.Add((x1, y1, x2, y2));
			return;
		}
		bool flag4 = ((num > max && !(num2 > max)) ? flag : ((!(num2 > max) || num > max) ? (flag && (!flag2 || ((num > num2) ? (rnd.NextDouble() < 0.75) : (rnd.NextDouble() < 0.25)))) : (!flag2)));
		float num4 = (flag4 ? num : num2);
		float num5 = 0.3f + (float)rnd.NextDouble() * 0.4f;
		float val = (float)Math.Round(num4 * num5 / 5f) * 5f;
		val = Math.Max(min, Math.Min(num4 - min, val));
		if (flag4)
		{
			Split(x1, y1, x1 + val, y2, rnd, min, max, output);
			Split(x1 + val, y1, x2, y2, rnd, min, max, output);
		}
		else
		{
			Split(x1, y1, x2, y1 + val, rnd, min, max, output);
			Split(x1, y1 + val, x2, y2, rnd, min, max, output);
		}
	}

	private static (string code, bool water, bool oceanByName) Sample(float x1, float y1, float x2, float y2)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		int num = 0;
		int num2 = 0;
		for (int i = 0; i < 3; i++)
		{
			for (int j = 0; j < 3; j++)
			{
				float num3 = x1 + (x2 - x1) * (0.2f + 0.3f * (float)i);
				float num4 = y1 + (y2 - y1) * (0.2f + 0.3f * (float)j);
				string text = OverrideAt(num3, num4) ?? Function.Call<string>(Hash.GET_NAME_OF_ZONE, num3, num4, 40f);
				if (text == "OCEANA")
				{
					num++;
					num2++;
				}
				else if (IsOpenWater(num3, num4))
				{
					num++;
				}
				if (!string.IsNullOrEmpty(text))
				{
					dictionary.TryGetValue(text, out var value);
					dictionary[text] = value + 1;
				}
			}
		}
		if (dictionary.Count == 0)
		{
			return (code: "", water: true, oceanByName: true);
		}
		return (code: dictionary.OrderByDescending((KeyValuePair<string, int> kv) => kv.Value).First().Key, water: num >= 5, oceanByName: num2 >= 5);
	}

	private static bool IsOpenWater(float x, float y)
	{
		return Function.Call<float>(Hash.GET_APPROX_HEIGHT_FOR_POINT, x, y) < 1.2f;
	}

	private static void LogHeights()
	{
		(string, float, float)[] source = new(string, float, float)[5]
		{
			("north sea", 0f, 8200f),
			("south sea", 500f, -3900f),
			("city", -200f, -900f),
			("Vespucci beach", -1500f, -1100f),
			("Paleto", -150f, 6400f)
		};
		Log.Write("Heightmap: " + string.Join(", ", source.Select(((string name, float x, float y) p) => $"{p.name} {Function.Call<float>(Hash.GET_APPROX_HEIGHT_FOR_POINT, p.x, p.y):0.0}")));
	}

	private static string OverrideAt(float x, float y)
	{
		(string, float, float, float, float)[] overrides = Lore.Overrides;
		for (int i = 0; i < overrides.Length; i++)
		{
			(string, float, float, float, float) tuple = overrides[i];
			if (x >= tuple.Item2 && x <= tuple.Item4 && y >= tuple.Item3 && y <= tuple.Item5)
			{
				return tuple.Item1;
			}
		}
		return null;
	}

	private void BuildDistricts()
	{
		Dictionary<Zone, List<Zone>> dictionary = ZoneNeighbours();
		foreach (Zone zone2 in zones)
		{
			zone2.District = 0;
		}
		int num = 0;
		foreach (Zone zone3 in zones)
		{
			if (zone3.District != 0)
			{
				continue;
			}
			int district = ++num;
			float num2 = 0f;
			Queue<Zone> queue = new Queue<Zone>();
			zone3.District = district;
			queue.Enqueue(zone3);
			while (queue.Count > 0 && num2 < DistrictArea)
			{
				Zone zone = queue.Dequeue();
				num2 += zone.Area;
				foreach (Zone item in dictionary[zone])
				{
					if (item.District == 0 && item.World == zone3.World)
					{
						item.District = district;
						queue.Enqueue(item);
					}
				}
			}
		}
	}

	private Dictionary<Zone, List<Zone>> ZoneNeighbours()
	{
		Dictionary<(int, int), List<Zone>> dictionary = new Dictionary<(int, int), List<Zone>>();
		foreach (Zone zone3 in zones)
		{
			for (int i = (int)Math.Floor(zone3.X1 / 300f); i <= (int)Math.Floor(zone3.X2 / 300f); i++)
			{
				for (int j = (int)Math.Floor(zone3.Y1 / 300f); j <= (int)Math.Floor(zone3.Y2 / 300f); j++)
				{
					if (!dictionary.TryGetValue((i, j), out var value))
					{
						value = (dictionary[(i, j)] = new List<Zone>());
					}
					value.Add(zone3);
				}
			}
		}
		Dictionary<Zone, List<Zone>> dictionary2 = new Dictionary<Zone, List<Zone>>();
		foreach (Zone zone4 in zones)
		{
			dictionary2[zone4] = new List<Zone>();
		}
		foreach (List<Zone> value2 in dictionary.Values)
		{
			for (int k = 0; k < value2.Count; k++)
			{
				for (int l = k + 1; l < value2.Count; l++)
				{
					Zone zone = value2[k];
					Zone zone2 = value2[l];
					if (Touch(zone, zone2) && !dictionary2[zone].Contains(zone2))
					{
						dictionary2[zone].Add(zone2);
						dictionary2[zone2].Add(zone);
					}
				}
			}
		}
		return dictionary2;
	}

	public List<(Vector2 a, Vector2 b, int d1, int d2)> DistrictBorders()
	{
		if (borders != null)
		{
			return borders;
		}
		borders = new List<(Vector2, Vector2, int, int)>();
		foreach (KeyValuePair<Zone, List<Zone>> item in ZoneNeighbours())
		{
			Zone key = item.Key;
			foreach (Zone item2 in item.Value)
			{
				if (key.District < item2.District)
				{
					if (Math.Abs(key.X2 - item2.X1) < 0.01f || Math.Abs(item2.X2 - key.X1) < 0.01f)
					{
						float x = ((Math.Abs(key.X2 - item2.X1) < 0.01f) ? key.X2 : key.X1);
						borders.Add((new Vector2(x, Math.Max(key.Y1, item2.Y1)), new Vector2(x, Math.Min(key.Y2, item2.Y2)), key.District, item2.District));
					}
					else
					{
						float y = ((Math.Abs(key.Y2 - item2.Y1) < 0.01f) ? key.Y2 : key.Y1);
						borders.Add((new Vector2(Math.Max(key.X1, item2.X1), y), new Vector2(Math.Min(key.X2, item2.X2), y), key.District, item2.District));
					}
				}
			}
		}
		return borders;
	}

	private int RemoveSpecks()
	{
		Dictionary<Zone, List<Zone>> dictionary = ZoneNeighbours();
		HashSet<Zone> hashSet = new HashSet<Zone>();
		List<Zone> list = new List<Zone>();
		foreach (Zone zone in zones)
		{
			if (!hashSet.Add(zone))
			{
				continue;
			}
			List<Zone> list2 = new List<Zone> { zone };
			Queue<Zone> queue = new Queue<Zone>();
			queue.Enqueue(zone);
			while (queue.Count > 0)
			{
				Zone key = queue.Dequeue();
				if (!dictionary.TryGetValue(key, out var value))
				{
					continue;
				}
				foreach (Zone item in value)
				{
					if (hashSet.Add(item))
					{
						list2.Add(item);
						queue.Enqueue(item);
					}
				}
			}
			if (list2.Sum((Zone g) => g.Area) < 40000f)
			{
				list.AddRange(list2);
			}
		}
		foreach (Zone item2 in list)
		{
			zones.Remove(item2);
		}
		return list.Count;
	}

	private static bool Touch(Zone a, Zone b)
	{
		bool num = Math.Min(a.Y2, b.Y2) - Math.Max(a.Y1, b.Y1) > 0.01f && (Math.Abs(a.X2 - b.X1) < 0.01f || Math.Abs(b.X2 - a.X1) < 0.01f);
		bool flag = Math.Min(a.X2, b.X2) - Math.Max(a.X1, b.X1) > 0.01f && (Math.Abs(a.Y2 - b.Y1) < 0.01f || Math.Abs(b.Y2 - a.Y1) < 0.01f);
		return num || flag;
	}

	private void IndexDistricts()
	{
		districts.Clear();
		districtNeighbours.Clear();
		borders = null;
		foreach (Zone zone in zones)
		{
			if (!districts.TryGetValue(zone.District, out var value))
			{
				value = (districts[zone.District] = new List<Zone>());
			}
			value.Add(zone);
		}
		foreach (KeyValuePair<Zone, List<Zone>> item in ZoneNeighbours())
		{
			foreach (Zone item2 in item.Value)
			{
				if (item2.District != item.Key.District)
				{
					if (!districtNeighbours.TryGetValue(item.Key.District, out var value2))
					{
						value2 = (districtNeighbours[item.Key.District] = new HashSet<int>());
					}
					value2.Add(item2.District);
				}
			}
		}
	}

	private void AssignStart(Settings settings, Random rnd)
	{
		foreach (Zone zone in zones)
		{
			zone.Gang = "";
		}
		List<string> candidates = (from g in (from g in settings.Gangs
				where g.Id != settings.MyGangId && g.HomeZones.Count > 0
				select g into _
				orderby rnd.Next()
				select _).Take(2)
			select g.Id).ToList();
		Dictionary<string, int> dictionary = settings.Gangs.ToDictionary((Gang g) => g.Id, (Gang g) => (!candidates.Contains(g.Id)) ? 5 : 12);
		Dictionary<string, List<int>> dictionary2 = new Dictionary<string, List<int>>();
		foreach (Gang gang in settings.Gangs)
		{
			if (IslandGangs.IsIslandGang(gang.Id)) continue;
			int num = SeedFor(gang, rnd);
			if (num != 0)
			{
				SetOwnerNoSave(num, gang.Id, rnd.Next(30, 81));
				dictionary2[gang.Id] = new List<int> { num };
			}
		}
		bool flag = true;
		while (flag)
		{
			flag = false;
			foreach (KeyValuePair<string, List<int>> item in dictionary2)
			{
				if (item.Value.Count < dictionary[item.Key])
				{
					int num2 = Frontier(item.Value, rnd);
					if (num2 != 0)
					{
						SetOwnerNoSave(num2, item.Key, rnd.Next(30, 81));
						item.Value.Add(num2);
						flag = true;
					}
				}
			}
		}
		Log.Write("Start territories: " + string.Join(", ", dictionary2.Select((KeyValuePair<string, List<int>> kv) => $"{kv.Key}={kv.Value.Count}")) + "; big gangs: " + string.Join(", ", candidates) + ".");
	}

	private int SeedFor(Gang g, Random rnd)
	{
		HashSet<string> codes = new HashSet<string>(g.HomeZones.Concat(g.WorldZones), StringComparer.OrdinalIgnoreCase);
		int num = 0;
		float num2 = 0f;
		foreach (KeyValuePair<int, List<Zone>> district in districts)
		{
			if (!(district.Value[0].Gang != "") && !IslandGangs.IsIslandDistrict(district.Key))
			{
				float num3 = district.Value.Where((Zone z) => codes.Contains(z.Code)).Sum((Zone z) => z.Area);
				if (num3 > num2)
				{
					num2 = num3;
					num = district.Key;
				}
			}
		}
		if (num != 0)
		{
			return num;
		}
		return RandomNeutral(rnd, world: false);
	}

	public int RandomNeutral(Random rnd, bool world, Vector2? awayFrom = null, float minDistance = 0f)
	{
		List<int> list = (from kv in districts
			where kv.Value[0].Gang == "" && (world || !kv.Value[0].World) && !IslandGangs.IsIslandDistrict(kv.Key)
			select kv.Key into d
			where !awayFrom.HasValue || DistrictCenter(d).DistanceTo(awayFrom.Value) >= minDistance
			select d).ToList();
		if (list.Count != 0)
		{
			return list[rnd.Next(list.Count)];
		}
		return 0;
	}

	private int Frontier(List<int> ownedDistricts, Random rnd)
	{
		bool world = districts[ownedDistricts[0]][0].World;
		List<int> list = (from d in ownedDistricts.SelectMany(Neighbours).Distinct()
			where districts[d][0].Gang == "" && districts[d][0].World == world
			select d).ToList();
		if (list.Count != 0)
		{
			return list[rnd.Next(list.Count)];
		}
		return 0;
	}

	private void SetOwnerNoSave(int district, string gang, int? res = null)
	{
		foreach (Zone item in DistrictZones(district))
		{
			item.Gang = gang;
		}
		if (gang == "")
		{
			resources[district] = 0;
		}
		else
		{
			resources[district] = res ?? ((Resources(district) > 0) ? Resources(district) : 25);
		}
		Revision++;
	}

	public int GrantStart(Gang g, int count, Random rnd)
	{
		if (IslandGangs.IsIslandGang(g.Id)) return GrantIsland(g.Id);
		int num = SeedFor(g, rnd);
		if (num == 0)
		{
			return 0;
		}
		List<int> list = new List<int> { num };
		SetOwnerNoSave(num, g.Id, rnd.Next(30, 81));
		while (list.Count < count)
		{
			int num2 = Frontier(list, rnd);
			if (num2 == 0)
			{
				break;
			}
			SetOwnerNoSave(num2, g.Id, rnd.Next(30, 81));
			list.Add(num2);
		}
		Save();
		return list.Count;
	}

	public void Save()
	{
		dirty = false;
		Revision++;
		Storage.Save("territories.json", new TerritoryFile
		{
			Version = 4,
			Seed = seed,
			Zones = zones,
			Wars = Wars,
			WaterPruned = true,
			WaterPass = 3,
			Districts = districts.Keys.Select((int d) => new DistrictData
			{
				Id = d,
				Resources = Resources(d),
				StashRes = StashRes(d),
				StashMoney = StashMoney(d),
				Buildings = ((buildings.TryGetValue(d, out var value) && value.Count > 0) ? value : null)
			}).ToList()
		});
	}

	public void Prune(Settings settings)
	{
		bool flag = false;
		foreach (Zone zone in zones)
		{
			if (zone.Gang != "" && settings.Find(zone.Gang) == null)
			{
				zone.Gang = "";
				flag = true;
			}
		}
		if (flag | (Wars.RemoveAll((WarState w) => settings.Find(w.Attacker) == null || settings.Find(w.Defender) == null) > 0))
		{
			Save();
		}
	}

	public void ShowBlips(Settings settings)
	{
		HideBlips();

		if (string.IsNullOrEmpty(settings.MyGangId)) return;
		HashSet<int> contested = new HashSet<int>(Wars.Select((WarState w) => w.District));
		foreach (Gang gang in settings.Gangs)
		{
			foreach (var item in MergedRects(zones.FindAll((Zone z) => z.Gang == gang.Id && Active(z, settings) && !contested.Contains(z.District)), settings.MapBlipMax))
			{
				blips.Add(AddAreaBlip(item, gang, settings, flash: false));
			}
		}
		foreach (int item2 in contested)
		{
			Gang gang2 = settings.Find(DistrictOwner(item2));
			if (gang2 == null || !DistrictActive(item2, settings))
			{
				continue;
			}
			foreach (var item3 in MergedRects(DistrictZones(item2), settings.MapBlipMax))
			{
				blips.Add(AddAreaBlip(item3, gang2, settings, flash: true));
			}
		}
		Log.Write($"Map overlay: {blips.Count} blips.");
	}

	internal static List<(float x1, float y1, float x2, float y2)> MergedRects(List<Zone> mine, float maxSide)
	{
		List<(float, float, float, float)> list = new List<(float, float, float, float)>();
		if (mine.Count == 0)
		{
			return list;
		}
		SortedSet<float> sortedSet = new SortedSet<float>();
		SortedSet<float> sortedSet2 = new SortedSet<float>();
		foreach (Zone item in mine)
		{
			sortedSet.Add(item.X1);
			sortedSet.Add(item.X2);
			sortedSet2.Add(item.Y1);
			sortedSet2.Add(item.Y2);
		}
		List<float> list2 = new List<float>(sortedSet);
		List<float> list3 = new List<float>(sortedSet2);
		int num = list2.Count - 1;
		int num2 = list3.Count - 1;
		bool[,] array = new bool[num, num2];
		foreach (Zone item2 in mine)
		{
			int num3 = list2.BinarySearch(item2.X1);
			int num4 = list2.BinarySearch(item2.X2);
			int num5 = list3.BinarySearch(item2.Y1);
			int num6 = list3.BinarySearch(item2.Y2);
			for (int i = num3; i < num4; i++)
			{
				for (int j = num5; j < num6; j++)
				{
					array[i, j] = true;
				}
			}
		}
		bool[,] array2 = new bool[num, num2];
		for (int k = 0; k < num2; k++)
		{
			for (int l = 0; l < num; l++)
			{
				if (!array[l, k] || array2[l, k])
				{
					continue;
				}
				int m;
				for (m = l; m + 1 < num && array[m + 1, k] && !array2[m + 1, k] && list2[m + 2] - list2[l] <= maxSide; m++)
				{
				}
				int n;
				for (n = k; n + 1 < num2 && list3[n + 2] - list3[k] <= maxSide; n++)
				{
					bool flag = true;
					for (int num7 = l; num7 <= m && flag; num7++)
					{
						flag = array[num7, n + 1] && !array2[num7, n + 1];
					}
					if (!flag)
					{
						break;
					}
				}
				for (int num8 = l; num8 <= m; num8++)
				{
					for (int num9 = k; num9 <= n; num9++)
					{
						array2[num8, num9] = true;
					}
				}
				list.Add((list2[l], list3[k], list2[m + 1], list3[n + 1]));
			}
		}
		return list;
	}

	private static int AddAreaBlip((float x1, float y1, float x2, float y2) r, Gang gang, Settings settings, bool flash)
	{
		float num = r.x2 - r.x1;
		float num2 = r.y2 - r.y1;
		int num3 = BlipReg.Add(Function.Call<int>(Hash.ADD_BLIP_FOR_AREA, r.x1 + num / 2f, r.y1 + num2 / 2f, 0f, num, num2));
		Function.Call(Hash.SET_BLIP_COLOUR, num3, (gang.Color << 8) | 0xFF);
		Function.Call(Hash.SET_BLIP_ALPHA, num3, flash ? Math.Min(255, settings.MapAlpha + 60) : settings.MapAlpha);
		Function.Call(Hash.SET_BLIP_ROTATION, num3, 0);
		Function.Call(Hash.SET_BLIP_DISPLAY, num3, 3);
		Function.Call(Hash.SET_BLIP_AS_SHORT_RANGE, num3, true);
		Function.Call(Hash.SET_BLIP_HIDDEN_ON_LEGEND, num3, true);
		Function.Call(Hash.SET_BLIP_PRIORITY, num3, 0);
		if (flash)
		{
			Function.Call(Hash.SET_BLIP_FLASHES, num3, true);
			Function.Call(Hash.SET_BLIP_FLASH_INTERVAL, num3, 500);
		}
		return num3;
	}

	public void HideBlips()
	{
		foreach (int blip in blips)
		{
			new Blip(blip).Delete();
		}
		blips.Clear();
	}
}
