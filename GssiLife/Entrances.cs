using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class EntranceBook
{
	internal sealed class Entry
	{
		public string Key;
		public string Category;
		public int Loc;
		public int N;
		public string Label;
		public string Source = "мод";
		public Vector3 Original;
		public Vector3 Default;
		public float DefaultHeading = float.NaN;
		public Vector3 Pos;
		public float Heading = float.NaN;
		public bool Edited;
		public bool OwnMarker;
		public Action<Vector3> Push;
		public float GroundZ = float.NaN;
	}

	private static readonly Dictionary<string, Entry> byKey = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
	private static readonly List<Entry> list = new List<Entry>();
	private static readonly HashSet<string> doneCats = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
	private static Dictionary<string, float[]> saved;
	private static string file;
	private static int nextRegister;
	private static int nextOwned;
	private static readonly HashSet<string> owned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
	private static readonly List<Blip> allBlips = new List<Blip>();
	private static bool backWas;
	private static int editSince;

	internal static bool EditMode { get; private set; }
	internal static bool ShowAll { get; private set; }

	internal static event Action Changed;
	internal static int Version { get; private set; }

	private static void RaiseChanged()
	{
		Version++;
		try { Changed?.Invoke(); }
		catch (Exception ex) { GssiLog.Write("entrances: Changed handler failed: " + ex.Message); }
	}

	private struct Fix
	{
		public float X, Y, Z, H;
		public string Src;
	}

	private static readonly Dictionary<string, Fix> OnlineFix = BuildFixes();

	private static void F(Dictionary<string, Fix> d, string key, float x, float y, float z, float h, string src)
	{
		d[key] = new Fix { X = x, Y = y, Z = z + 1f, H = h, Src = src };
	}

	private static void H(Dictionary<string, Fix> d, string key, float h, string src)
	{
		d[key] = new Fix { X = float.NaN, Y = float.NaN, Z = float.NaN, H = h, Src = src };
	}

	private static Dictionary<string, Fix> BuildFixes()
	{
		var d = new Dictionary<string, Fix>(StringComparer.OrdinalIgnoreCase);
		const float N = float.NaN;

		F(d, "arcade:0:0", -245.64f, 6210.96f, 30.94f, 315f, "freemode func_5899 (128)");
		F(d, "arcade:1:0", 1695.85f, 4783.85f, 41.02f, 280f, "freemode func_5899 (129)");
		F(d, "arcade:2:0", 758.46f, -814.57f, 25.3f, 100.37f, "freemode func_5899 (133)");
		F(d, "arcade:3:0", -115.17f, -1771.64f, 28.86f, 227.71f, "freemode func_5899 (130)");
		F(d, "arcade:4:0", -1269.72f, -304.09f, 36.0f, 66.71f, "freemode func_5899 (132)");
		F(d, "arcade:5:0", -601.11f, 280.47f, 81.04f, 90f, "freemode func_5899 (131)");

		F(d, "bail_office:0:0", -64.674f, 6505.639f, 30.491f, -3.466f, "freemode func_3595 (171)");
		F(d, "bail_office:1:0", 128.25f, -1711.26f, 28.27f, -31.4f, "freemode func_3595 (170)");
		F(d, "bail_office:2:0", -1412.482f, -654.385f, 27.673f, -143.25f, "freemode func_3595 (169)");
		F(d, "bail_office:3:0", 486.754f, -943.513f, 26.107f, 0f, "freemode func_3595 (167)");
		F(d, "bail_office:4:0", 122.418f, 11.402f, 67.158f, 72.2f, "freemode func_3595 (168)");

		F(d, "garment_factory:0:0", 718.12f, -975.91f, 23.91f, 0f, "freemode func_3473 (172)");

		F(d, "nightclub:0:0", 195.534f, -3168.88f, 4.7903f, 270f, "freemode func_6951 (108)");
		F(d, "nightclub:1:0", -675.225f, -2459.15f, 12.8444f, 332f, "freemode func_6951 (107)");
		F(d, "nightclub:2:0", -1174.85f, -1152.3f, 4.56128f, 105.5f, "freemode func_6951 (111)");
		F(d, "nightclub:3:0", 871.47f, -2099.57f, 29.3768f, 271.99f, "freemode func_6951 (106)");
		F(d, "nightclub:4:0", 345.7519f, -978.8848f, 28.2681f, 90f, "freemode func_6951 (103)");
		F(d, "nightclub:5:0", 757.009f, -1332.32f, 26.1802f, 354.79f, "freemode func_6951 (102)");
		F(d, "nightclub:6:0", -120.906f, -1260.49f, 28.2088f, 90f, "freemode func_6951 (104)");
		F(d, "nightclub:7:0", -1283.38f, -649.916f, 25.5198f, 212.14f, "freemode func_6951 (110)");
		F(d, "nightclub:8:0", 373.05f, 252.13f, 101.9097f, 160f, "freemode func_6951 (109)");
		F(d, "nightclub:9:0", 5.53709f, 221.35f, 106.6566f, 70f, "freemode func_6951 (105)");

		F(d, "hangar:0:0", -1153.0896f, -3411.8274f, 12.945f, N, "freemode func_4606 (83)");
		F(d, "hangar:1:0", -1396.2682f, -3268.0266f, 12.9448f, N, "freemode func_4606 (84)");
		F(d, "hangar:2:0", -2469.0989f, 3276.5771f, 31.8302f, N, "freemode func_4606 (87)");
		F(d, "hangar:3:0", -2020.328f, 3158.7747f, 31.8103f, N, "freemode func_4606 (85)");
		F(d, "hangar:4:0", -1877.0913f, 3110.341f, 31.8103f, N, "freemode func_4606 (86)");

		H(d, "bunker:0:0", 98.43f, "freemode func_8004 (77)");
		H(d, "bunker:1:0", 358.13f, "freemode func_8004 (78)");
		H(d, "bunker:2:0", 100.51f, "freemode func_8004 (79)");
		H(d, "bunker:3:0", 92.42f, "freemode func_8004 (80)");
		H(d, "bunker:4:0", 269.15f, "freemode func_8004 (76)");
		H(d, "bunker:5:0", 25.77f, "freemode func_8004 (72)");
		H(d, "bunker:6:0", 141.69f, "freemode func_8004 (70)");
		H(d, "bunker:7:0", 177.24f, "freemode func_8004 (71)");
		H(d, "bunker:8:0", 295.12f, "freemode func_8004 (74)");
		H(d, "bunker:9:0", 188.70f, "freemode func_8004 (75)");
		H(d, "bunker:10:0", 1.58f, "freemode func_8004 (73)");

		H(d, "mc_clubhouse:0:0", 142f, "property_ext func_7261 (75)");
		H(d, "mc_clubhouse:1:0", 21f, "property_ext func_7261 (77)");
		F(d, "mc_clubhouse:2:0", -342.36f, 6065.496f, 30.509f, 315f, "property_ext func_7261 (76)");
		H(d, "mc_clubhouse:3:0", 50f, "property_ext func_7261 (73)");
		H(d, "mc_clubhouse:4:0", 48f, "property_ext func_7261 (72)");
		H(d, "mc_clubhouse:5:0", 247f, "property_ext func_7261 (74)");
		F(d, "mc_clubhouse:6:0", 2472.108f, 4110.74f, 37.065f, 68f, "property_ext func_7261 (81)");
		H(d, "mc_clubhouse:7:0", 225f, "property_ext func_7261 (82)");
		F(d, "mc_clubhouse:8:0", -1135.159f, -1568.442f, 3.408f, 215f, "property_ext func_7261 (83)");
		H(d, "mc_clubhouse:9:0", 0f, "property_ext func_7261 (78)");
		H(d, "mc_clubhouse:10:0", 185f, "property_ext func_7261 (79)");
		H(d, "mc_clubhouse:11:0", 160f, "property_ext func_7261 (80)");

		H(d, "ceo_office:0:0", 126f, "property_ext func_7261 (69)");
		H(d, "ceo_office:1:0", 70.5f, "property_ext func_7261 (70)");
		H(d, "ceo_office:2:0", 36.36f, "property_ext func_7261 (68)");

		float[,] wh =
		{
			{ 247.473f, -1956.943f, 22.1908f, 137.16f }, { 896.3665f, -1035.7493f, 34.1096f, 180f }, { -1083.054f, -1261.893f, 4.534f, 120.96f },
			{ 54.191f, -2569.248f, 5.0046f, 268.92f }, { 274.5224f, -3015.413f, 4.6993f, 268.92f }, { -424.828f, 185.825f, 79.775f, 358.56f },
			{ 1569.6896f, -2129.7925f, 77.3351f, 285.84f }, { -1268.1187f, -812.2741f, 16.1075f, 307.8f }, { -528.5296f, -1784.5729f, 20.5853f, 151.56f },
			{ 349.839f, 328.889f, 103.272f, 345.6f }, { -295.8596f, -1353.2384f, 30.3138f, 88.2f }, { -315.551f, -2698.654f, 6.5495f, 135.72f },
			{ 539.346f, -1945.682f, 23.984f, 122.4f }, { 499.81f, -651.982f, 23.909f, 82.8f }, { 1037.8134f, -2173.0623f, 30.5334f, 85.68f },
			{ -245.3405f, 203.3286f, 82.818f, 1.44f }, { -1042.482f, -2023.5159f, 12.1616f, 223.56f }, { 926.2818f, -1560.3114f, 29.7404f, 269.64f },
			{ -873.65f, -2735.948f, 12.9438f, 239.04f }, { 96.1538f, -2216.3997f, 5.1712f, 270.36f }, { 1019.116f, -2511.69f, 27.302f, 266.4f },
			{ 759.566f, -909.466f, 24.244f, 89.64f }
		};
		int[] whOnline = { 3, 2, 1, 0, 8, 4, 9, 6, 12, 14, 13, 10, 20, 11, 17, 19, 5, 15, 7, 21, 18, 16 };
		for (int i = 0; i < 22; i++)
		{
			F(d, "cargo_wh:" + i + ":0", wh[i, 0], wh[i, 1], wh[i, 2], wh[i, 3], "freemode func_8324 (" + whOnline[i] + ")");
		}

		F(d, "mc_meth:0:0", 201.8909f, 2461.7825f, 54.6885f, 201.24f, "freemode func_8114 (32)");
		F(d, "mc_meth:1:0", 52.903f, 6338.585f, 30.35f, 29.16f, "freemode func_8114 (22)");
		F(d, "mc_meth:2:0", 1181.44f, -3113.82f, 5.03f, 90.72f, "freemode func_8114 (37)");
		F(d, "mc_meth:3:0", 1454.671f, -1651.986f, 66.0f, 202.32f, "freemode func_8114 (27)");
		F(d, "mc_cocaine:0:0", 387.5332f, 3585.0417f, 32.2922f, 348.12f, "freemode func_8114 (34)");
		F(d, "mc_cocaine:1:0", 51.7653f, 6486.1626f, 30.428f, 316.44f, "freemode func_8114 (24)");
		F(d, "mc_cocaine:2:0", -253.31f, -2591.1501f, 4.97f, 273.6f, "freemode func_8114 (39)");
		F(d, "mc_cocaine:3:0", -1462.622f, -381.826f, 37.802f, 225.36f, "freemode func_8114 (29)");
		F(d, "mc_weed:0:0", 2848.369f, 4450.147f, 47.5139f, 108.36f, "freemode func_8114 (33)");
		F(d, "mc_weed:1:0", 416.7524f, 6520.753f, 26.7121f, 267.48f, "freemode func_8114 (23)");
		F(d, "mc_weed:2:0", 136.973f, -2472.795f, 4.98f, 234.72f, "freemode func_8114 (38)");
		F(d, "mc_weed:3:0", 102.14f, 175.26f, 103.56f, 161.28f, "freemode func_8114 (28)");
		F(d, "mc_cash:0:0", 636.6344f, 2785.1262f, 41.0111f, 185.4f, "freemode func_8114 (35)");
		F(d, "mc_cash:1:0", -413.6606f, 6171.9385f, 30.4782f, 316.44f, "freemode func_8114 (25)");
		F(d, "mc_cash:2:0", 671.451f, -2667.502f, 5.0812f, 93.6f, "freemode func_8114 (40)");
		F(d, "mc_cash:3:0", -1171.005f, -1380.922f, 3.937f, 33.48f, "freemode func_8114 (30)");
		F(d, "mc_documents:0:0", 1657.066f, 4851.732f, 40.9882f, 99.36f, "freemode func_8114 (36)");
		F(d, "mc_documents:1:0", -163.6828f, 6334.8447f, 30.5808f, 316.44f, "freemode func_8114 (26)");
		F(d, "mc_documents:2:0", -331.52f, -2778.97f, 4.12f, 93.6f, "freemode func_8114 (41)");
		F(d, "mc_documents:3:0", 299.071f, -759.072f, 28.333f, 251.64f, "freemode func_8114 (31)");

		H(d, "agency:0:0", 180f, "freemode func_4820 (157)");
		H(d, "agency:1:0", 264.58f, "freemode func_4820 (158)");
		H(d, "agency:2:0", 210.36f, "freemode func_4820 (156)");
		H(d, "agency:3:0", 340.86f, "freemode func_4820 (155)");
		H(d, "auto_shop:0:0", 85f, "freemode func_5179 (153)");
		H(d, "auto_shop:1:0", 0f, "freemode func_5179 (150)");
		H(d, "auto_shop:2:0", 50f, "freemode func_5179 (152)");
		H(d, "auto_shop:3:0", 70f, "freemode func_5179 (151)");
		H(d, "auto_shop:4:0", 90f, "freemode func_5179 (149)");
		H(d, "salvage_yard:0:0", 219.53f, "freemode func_4023 (162)");
		H(d, "salvage_yard:1:0", 243.39f, "freemode func_4023 (163)");
		H(d, "salvage_yard:2:0", 86.83f, "freemode func_4023 (166)");
		H(d, "salvage_yard:3:0", 178.11f, "freemode func_4023 (165)");
		H(d, "salvage_yard:4:0", 147.70f, "freemode func_4023 (164)");
		H(d, "carwash:0:0", 355f, "freemode func_3095 (174)");
		H(d, "smoke_on_the_water:0:0", 128f, "freemode func_3095 (175)");
		H(d, "higgins_helitours:0:0", 193f, "freemode func_3095 (176)");
		H(d, "field_hangar:0:0", 112.68f, "freemode func_3236 (173)");
		return d;
	}

	private static void Reg(string cat, int count, Func<int, Vector3> get, Action<int, Vector3> set, Func<int, string> name, bool ownMarker)
	{
		if (doneCats.Contains(cat)) return;
		if (count <= 0) return;
		doneCats.Add(cat);
		string biz = Biz(cat);
		for (int i = 0; i < count; i++)
		{
			int loc = i;
			if (IslandBiz.Hidden(cat, i)) continue;
			Vector3 orig;
			try { orig = get(i); } catch { continue; }
			var e = new Entry
			{
				Key = cat + ":" + i + ":0",
				Category = cat,
				Loc = i,
				N = 0,
				Original = orig,
				Default = orig,
				OwnMarker = ownMarker,
				Push = v => { try { set(loc, v); } catch (Exception ex) { GssiLog.Write("entrances: push " + cat + ":" + loc + " failed: " + ex.Message); } }
			};
			string site = null;
			try { site = name?.Invoke(i); } catch { }
			e.Label = string.IsNullOrEmpty(site) ? biz : biz + " " + site;
			if (OnlineFix.TryGetValue(e.Key, out Fix f))
			{
				if (!float.IsNaN(f.X))
				{
					e.Default = new Vector3(f.X, f.Y, f.Z);
					e.Source = "онлайн";
				}
				else if (orig.Z != 0f) e.Source = "онлайн";
				e.DefaultHeading = f.H;
			}
			e.Pos = e.Default;
			e.Heading = e.DefaultHeading;
			if (saved != null && saved.TryGetValue(e.Key, out float[] s) && s.Length >= 4)
			{
				e.Pos = new Vector3(s[0], s[1], s[2]);
				e.Heading = s[3];
				e.Edited = true;
			}
			byKey[e.Key] = e;
			list.Add(e);
			if (e.Pos != orig)
			{
				e.Push(e.Pos);
				GssiLog.Write("entrances: " + e.Key + " " + (e.Edited ? "owner" : "online fix") + " " + V(e.Pos) + " (was " + V(orig) + ")");
			}
		}
		RaiseChanged();
	}

	private static Action<int, Vector3> FieldSetter(Func<int, object> item)
	{
		return (i, v) =>
		{
			object o = item(i);
			FieldInfo fi = o.GetType().GetField("Entrance", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			fi.SetValue(o, v);
		};
	}

	private static void RegisterAll()
	{
		Reg("cargo_wh", CargoWorld.Entrances.Length, i => CargoWorld.Entrances[i], (i, v) => CargoWorld.Entrances[i] = v, i => CargoCore.Names[i], true);
		Reg("vehicle_wh", VehicleCargoWorld.Entrances.Length, i => VehicleCargoWorld.Entrances[i], (i, v) => VehicleCargoWorld.Entrances[i] = v, i => VehicleCargoCore.WarehouseNames[i], true);
		Reg("ceo_office", OfficeWorld.Street.Length, i => OfficeWorld.Street[i], (i, v) => OfficeWorld.Street[i] = v, i => OfficeCatalog.Names[i], true);
		Reg("auto_shop", AutoShopWorld.Entrances.Length, i => AutoShopWorld.Entrances[i], (i, v) => AutoShopWorld.Entrances[i] = v, i => AutoShopCatalog.Offers[i].Name, true);
		Reg("bunker", BunkerCatalog.Sites.Length, i => BunkerCatalog.Sites[i].Entrance, FieldSetter(i => BunkerCatalog.Sites[i]), i => BunkerCatalog.Sites[i].Name, false);
		Reg("hangar", HangarCatalog.Sites.Length, i => HangarCatalog.Sites[i].Entrance, FieldSetter(i => HangarCatalog.Sites[i]), i => HangarCatalog.Sites[i].Name, false);
		Reg("nightclub", NightclubCatalog.Sites.Length, i => NightclubCatalog.Sites[i].Entrance, FieldSetter(i => NightclubCatalog.Sites[i]), i => NightclubCatalog.Sites[i].Name, false);
		Reg("mc_clubhouse", ClubhouseCatalog.Addresses.Length, i => ClubhouseCatalog.Addresses[i].Entrance, FieldSetter(i => ClubhouseCatalog.Addresses[i]), i => ClubhouseCatalog.Addresses[i].Area, false);
		foreach (McFactoryCatalog.Factory f in McFactoryCatalog.Factories)
		{
			McFactoryCatalog.Factory ff = f;
			Reg(ff.Category, ff.Sites.Length, i => ff.Sites[i].Entrance, FieldSetter(i => ff.Sites[i]), i => ff.Sites[i].Area, false);
		}
		foreach (PropertyDef d in PropertyRegistry.All.ToList())
		{
			PropertyDef dd = d;
			if (dd.Sites == null) continue;
			Reg(dd.Category, dd.Sites.Length, i => dd.Sites[i].Entrance, (i, v) => dd.Sites[i].Entrance = v, i => dd.Sites[i].Name, false);
		}
	}

	private static void Init()
	{
		if (saved != null) return;
		saved = new Dictionary<string, float[]>(StringComparer.OrdinalIgnoreCase);
		try
		{
			string dir = Path.Combine(Path.GetDirectoryName(typeof(EntranceBook).Assembly.Location) ?? ".", "GssiLife");
			Directory.CreateDirectory(dir);
			file = Path.Combine(dir, "entrances.json");
			if (File.Exists(file))
			{
				if (MiniJson.Parse(File.ReadAllText(file, Encoding.UTF8)) is Dictionary<string, object> root)
				{
					foreach (var kv in root)
					{
						if (!(kv.Value is Dictionary<string, object> o)) continue;
						float x = Num(o, "x"), y = Num(o, "y"), z = Num(o, "z"), h = Num(o, "h");
						if (float.IsNaN(x) || float.IsNaN(y) || float.IsNaN(z)) continue;
						saved[kv.Key] = new[] { x, y, z, h };
					}
				}

				if (saved.Remove("ceo_office:3:0")) GssiLog.Write("entrances: случайный перенос ceo_office:3:0 сброшен");
				GssiLog.Write("entrances: loaded " + saved.Count + " owner edits from entrances.json");
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("entrances: load failed: " + ex.Message);
		}
	}

	private static float Num(Dictionary<string, object> o, string k)
	{
		return o.TryGetValue(k, out object v) && v is double dv ? (float)dv : float.NaN;
	}

	private static void Save()
	{
		try
		{
			var sb = new StringBuilder();
			sb.Append("{\n");
			bool first = true;
			foreach (Entry e in list.Where(x => x.Edited))
			{
				if (!first) sb.Append(",\n");
				first = false;
				sb.Append("  \"").Append(e.Key).Append("\": { \"x\": ").Append(Fl(e.Pos.X)).Append(", \"y\": ").Append(Fl(e.Pos.Y))
					.Append(", \"z\": ").Append(Fl(e.Pos.Z)).Append(", \"h\": ").Append(Fl(float.IsNaN(e.Heading) ? 0f : e.Heading)).Append(", \"name\": \"")
					.Append((e.Label ?? "").Replace("\"", "'")).Append("\" }");
			}
			sb.Append("\n}\n");
			File.WriteAllText(file, sb.ToString(), new UTF8Encoding(false));
		}
		catch (Exception ex)
		{
			GssiLog.Write("entrances: save failed: " + ex.Message);
		}
	}

	private static string Fl(float f) => f.ToString("0.000", CultureInfo.InvariantCulture);
	private static string V(Vector3 v) => "(" + v.X.ToString("0.00", CultureInfo.InvariantCulture) + ", " + v.Y.ToString("0.00", CultureInfo.InvariantCulture) + ", " + v.Z.ToString("0.00", CultureInfo.InvariantCulture) + ")";

	private static string Biz(string cat)
	{
		try { return GSSI.Ui.Menu.BizName(cat); } catch { return cat; }
	}

	internal static Entry Find(string category, int loc, int n = 0)
	{
		EnsureReady();
		byKey.TryGetValue(category + ":" + loc + ":" + n, out Entry e);
		return e;
	}

	internal static Vector3 Pos(string category, int loc, Vector3 fallback, int n = 0)
	{
		Entry e = Find(category, loc, n);
		return e != null ? e.Pos : fallback;
	}

	internal static float Heading(string category, int loc, int n = 0)
	{
		Entry e = Find(category, loc, n);
		return e != null ? e.Heading : float.NaN;
	}

	private static void EnsureReady()
	{
		Init();
		if (Game.GameTime < nextRegister) return;
		nextRegister = Game.GameTime + 3000;
		try { RegisterAll(); }
		catch (Exception ex) { GssiLog.Write("entrances: register failed: " + ex.Message); }
	}

	internal static Entry Nearest(Vector3 p, float max)
	{
		EnsureReady();
		Entry best = null; float bd = max;
		foreach (Entry e in list)
		{
			float d = e.Pos.DistanceTo(p);
			if (d < bd) { bd = d; best = e; }
		}
		return best;
	}

	internal static void Move(Entry e, Vector3 pos, float heading)
	{
		e.Pos = pos;
		e.Heading = heading;
		e.Edited = true;
		e.GroundZ = float.NaN;
		e.Push(pos);
		Save();
		GssiLog.Write("entrances: owner moved " + e.Key + " (" + e.Label + ") to " + V(pos) + " h" + heading.ToString("0", CultureInfo.InvariantCulture));
		if (ShowAll) { RemoveBlips(); MakeBlips(); }
		RaiseChanged();
	}

	internal static void Reset(Entry e)
	{
		e.Pos = e.Default;
		e.Heading = e.DefaultHeading;
		e.Edited = false;
		e.GroundZ = float.NaN;
		e.Push(e.Pos);
		Save();
		GssiLog.Write("entrances: owner reset " + e.Key + " to " + V(e.Pos));
		if (ShowAll) { RemoveBlips(); MakeBlips(); }
		RaiseChanged();
	}

	internal static void ToggleEdit()
	{
		EnsureReady();
		EditMode = !EditMode;
		editSince = EditMode ? Game.GameTime : 0;
		GssiLog.Write("entrances: edit mode " + (EditMode ? "on" : "off"));
		Notification.PostTicker(EditMode ? "~y~Входы: правка включена.~s~ Подойдите к входу: E — перенести сюда, Backspace — вернуть как было." : "Входы: правка выключена.", isImportant: true);
	}

	internal static void ToggleShowAll()
	{
		EnsureReady();
		ShowAll = !ShowAll;
		RemoveBlips();
		if (ShowAll) MakeBlips();
		Notification.PostTicker(ShowAll ? "На карте показаны все входы (" + list.Count + "). Зелёные — исправленные вами." : "Метки входов убраны с карты.", isImportant: true);
	}

	private static void MakeBlips()
	{
		foreach (Entry e in list)
		{
			try
			{
				Blip b = BlipReg.Make(e.Pos);
				b.Sprite = BlipSprite.Standard;
				b.Color = e.Edited ? BlipColor.Green : BlipColor.Yellow;
				b.Scale = 0.6f;
				b.IsShortRange = false;
				b.Name = "Вход: " + e.Label + " №" + (e.N + 1);
				allBlips.Add(b);
			}
			catch
			{
			}
		}
	}

	private static void RemoveBlips()
	{
		foreach (Blip b in allBlips)
		{
			try { if (b != null && b.Exists()) b.Delete(); } catch { }
		}
		allBlips.Clear();
	}

	internal static void Tick(PlayerState s)
	{
		EnsureReady();
		Ped me = Game.Player.Character;
		if (s == null || me == null || !me.Exists() || me.IsDead) return;
		if (Game.GameTime >= nextOwned)
		{
			nextOwned = Game.GameTime + 1000;
			owned.Clear();
			foreach (BusinessState b in s.Businesses.Values)
			{
				if (b.Owned && b.Location >= 0) owned.Add(b.Category + ":" + b.Location);
			}
		}
		Vector3 p = me.Position;
		bool inInterior = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me) != 0;
		Entry nearest = null;
		float nearestD = float.MaxValue;
		foreach (Entry e in list)
		{
			float d2 = (float)Math.Sqrt((p.X - e.Pos.X) * (p.X - e.Pos.X) + (p.Y - e.Pos.Y) * (p.Y - e.Pos.Y));
			if (d2 > 60f || Math.Abs(p.Z - e.Pos.Z) > 15f) continue;
			if (EditMode && d2 < nearestD) { nearest = e; nearestD = d2; }
			if (inInterior || e.OwnMarker || SimpleBiz.Is(e.Category) || !owned.Contains(e.Category + ":" + e.Loc)) continue;

		}
		if (EditMode) EditTick(me, nearest, nearestD);
	}

	private static void DrawCircle(Entry e, Color c)
	{
		if (float.IsNaN(e.GroundZ))
		{
			OutputArgument gz = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, e.Pos.X, e.Pos.Y, e.Pos.Z + 1.5f, gz, false, false))
			{
				float z = gz.GetResult<float>();
				if (Math.Abs(z - e.Pos.Z) < 3f) e.GroundZ = z;
			}
		}

		float baseZ = float.IsNaN(e.GroundZ) ? e.Pos.Z - 0.9f : e.GroundZ;
		World.DrawMarker(MarkerType.Cylinder, new Vector3(e.Pos.X, e.Pos.Y, baseZ - 0.05f), Vector3.Zero, Vector3.Zero, new Vector3(1.5f, 1.5f, 0.6f), c);
	}

	private static void EditTick(Ped me, Entry e, float d)
	{

		bool inInt = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle) != 0;
		bool near = e != null && d <= 25f && !inInt;
		if (near) Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 51, true);

		if (inInt || (editSince > 0 && Game.GameTime - editSince > 180000))
		{
			EditMode = false;
			GssiLog.Write("entrances: edit mode auto-off");
			return;
		}
		bool back = Game.IsKeyPressed(Keys.Back);
		bool backNow = back && !backWas;
		backWas = back;
		if (!near)
		{
			if (!me.IsInVehicle()) GssiHint.Menu("Входы: правка (выключить — F3 → Бизнесы)~n~Рядом нет входа. Подойдите к зданию ближе 25 м.");
			return;
		}
		DrawCircle(e, Color.FromArgb(150, 93, 182, 229));
		string src = e.Edited ? "ваша правка" : (e.Source == "онлайн" ? "как в онлайне" : "точка мода");
		GssiHint.Menu("Входы: правка (выключить — F3 → Бизнесы)~n~Вход: " + e.Label + " №" + (e.N + 1) + " · " + d.ToString("0") + " м · " + src
			+ "~n~E — перенести этот вход сюда (где вы стоите и куда смотрите)~n~Backspace — вернуть как было");
		if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 51) && !me.IsInVehicle())
		{
			Move(e, me.Position, me.Heading);
			Notification.PostTicker("~g~Вход перенесён:~s~ " + e.Label + " №" + (e.N + 1), isImportant: true);
		}
		else if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 51) && me.IsInVehicle())
		{
			Notification.PostTicker("Выйдите из машины и встаньте у двери, потом E.", isImportant: true);
		}
		else if (backNow)
		{
			if (e.Edited)
			{
				Reset(e);
				Notification.PostTicker("Вход возвращён: " + e.Label + " №" + (e.N + 1), isImportant: true);
			}
			else
			{
				Notification.PostTicker("Этот вход вы не меняли — он и так как было.", isImportant: true);
			}
		}
	}

	internal static void Cleanup()
	{
		RemoveBlips();
		ShowAll = false;
	}
}
