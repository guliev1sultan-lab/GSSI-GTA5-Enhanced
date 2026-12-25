using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public sealed class StoryInteriors : Script
{
	private const float OpenDist = 150f;
	private const float ReleaseDist = 250f;
	private const int HoldEveryMs = 3000;
	private const int MaxProbes = 20;

	private struct Door
	{
		public int Hash;
		public string Model;
		public Vector3 Pos;
		public float Radius;
	}

	private sealed class Spot
	{
		public Vector3 Pos;
		public string Type;
		public Spot(float x, float y, float z, string type) { Pos = new Vector3(x, y, z); Type = type; }
	}

	private sealed class Entry
	{
		public readonly string Name;
		public readonly Vector3 Pos;
		public readonly Door[] Doors;
		public readonly string[] Ipls;
		public readonly Spot Interior;

		public bool Active;
		public bool InteriorDone;
		public bool IplOn;
		public int Probes;
		public int NextHold;
		public int ChangedAt;
		public readonly List<int> Ids = new List<int>();
		public Entry(string name, Vector3 pos, Door[] doors, string[] ipls, Spot interior)
		{
			Name = name; Pos = pos; Doors = doors; Ipls = ipls; Interior = interior;
		}
	}

	private static Door D(int hash, string model, float x, float y, float z) => new Door { Hash = hash, Model = model, Pos = new Vector3(x, y, z), Radius = 0f };
	private static Door S(string model, float x, float y, float z, float radius) => new Door { Hash = 0, Model = model, Pos = new Vector3(x, y, z), Radius = radius };

	private static readonly Entry[] Entries =
	{
		new Entry("Fleeca Хоторн (Hawick Ave)", new Vector3(316.39f, -276.49f, 54.52f),
			new[] {
				D(-93934272, "v_ilev_genbankdoor2", 316.39f, -276.49f, 54.52f),
				D(667682830, "v_ilev_genbankdoor1", 313.96f, -275.6f, 54.52f) },
			null, null),
		new Entry("Fleeca Хоук (Burton)", new Vector3(-348.81f, -47.26f, 49.39f),
			new[] {
				D(-2116116146, "v_ilev_genbankdoor2", -348.81f, -47.26f, 49.39f),
				D(-74083138, "v_ilev_genbankdoor1", -351.26f, -46.41f, 49.39f) },
			null, null),
		new Entry("Fleeca Грейт-Оушен", new Vector3(-2965.71f, 484.22f, 16.05f),
			new[] {
				D(1876735830, "v_ilev_genbankdoor2", -2965.71f, 484.22f, 16.05f),
				D(-2112857171, "v_ilev_genbankdoor1", -2965.82f, 481.63f, 16.05f) },
			null, null),
		new Entry("Банк Блейн-Каунти (Палето)", new Vector3(-111f, 6464f, 32f),
			new[] {
				D(178228075, "v_ilev_bank4door02", -111f, 6464f, 32f),
				D(1852297978, "v_ilev_bank4door01", -110f, 6462f, 32f),
				D(421926217, "v_ilev_cbankcountdoor01", -108.91f, 6469.11f, 31.91f) },
			null, null),
		new Entry("Pacific Standard (Алта)", new Vector3(231.62f, 216.23f, 106.4f),
			new[] {
				D(1951546856, "prop_ld_bankdoors_01", 231.62f, 216.23f, 106.4f),
				D(-431382051, "prop_ld_bankdoors_01", 232.72f, 213.88f, 106.4f),
				D(-293975210, "hei_prop_hei_bankdoor_new", 258.32f, 203.84f, 106.43f),
				D(-785215289, "hei_prop_hei_bankdoor_new", 260.76f, 202.95f, 106.43f),
				D(-366143778, "hei_v_ilev_bk_gate_pris", 256.31f, 220.66f, 106.43f) },
			null, null),
		new Entry("FIB, вестибюль", new Vector3(106.38f, -742.7f, 46.18f),
			new[] {
				D(756894459, "v_ilev_fibl_door02", 106.38f, -742.7f, 46.18f),
				D(476981677, "v_ilev_fibl_door01", 105.76f, -746.65f, 46.18f) },
			null, null),
		new Entry("Lifeinvader", new Vector3(-1042.57f, -240.6f, 38.11f),
			new[] {
				D(1259065971, "v_ilev_gtdoor", -1042.57f, -240.6f, 38.11f),
				D(-1563127729, "v_ilev_fb_doorshortl", -1045.1199f, -232.004f, 39.4379f),
				D(759145763, "v_ilev_fb_doorshortr", -1046.5161f, -229.3581f, 39.4379f),
				D(-84399179, "v_ilev_fb_door01", -1083.6201f, -260.4167f, 38.1867f),
				D(-461898059, "v_ilev_fb_door02", -1080.9744f, -259.0204f, 38.1867f),
				D(-1772472848, "v_ilev_door_orangesolid", -1055.96f, -236.43f, 44.17f) },
			null, null),
		new Entry("Simeon Premium Deluxe Motorsport", new Vector3(-39.13f, -1108.22f, 26.72f),
			new[] {
				D(1496005418, "v_ilev_csr_door_l", -39.13f, -1108.22f, 26.72f),
				D(-1863079210, "v_ilev_csr_door_r", -37.33f, -1108.87f, 26.72f),
				D(-293141277, "v_ilev_csr_door_l", -59.89f, -1092.95f, 26.88f),
				D(506750037, "v_ilev_csr_door_r", -60.55f, -1094.75f, 26.89f),
				D(-1831288286, "v_ilev_fib_door1", -31.72f, -1101.85f, 26.57f) },
			null, null),
		new Entry("Шериф Сэнди-Шорс", new Vector3(1855.6848f, 3683.9302f, 34.5928f),
			new[] {
				D(1344911780, "v_ilev_shrfdoor", 1855.6848f, 3683.9302f, 34.5928f) },
			null, new Spot(1854.2538f, 3686.7385f, 33.2671f, "v_sheriff")),
		new Entry("Шериф Палето", new Vector3(-442.66f, 6015.2217f, 31.8663f),
			new[] {
				D(-588495243, "v_ilev_shrf2door", -442.66f, 6015.2217f, 31.8663f),
				D(1815504139, "v_ilev_shrf2door", -444.4985f, 6017.06f, 31.8663f) },
			null, new Spot(-444.8907f, 6013.587f, 30.7164f, "v_sheriff2")),
		new Entry("Офис доктора Фридлендера", new Vector3(-1910.58f, -576.01f, 19.25f),
			new[] {
				D(-864465775, "v_ilev_po_door", -1910.58f, -576.01f, 19.25f) },
			null, new Spot(-1906.7858f, -573.7576f, 19.0773f, "v_psycheoffice")),
		new Entry("Дом Лестера", new Vector3(1274f, -1721f, 55f),
			new[] {
				D(-565026078, "v_ilev_lester_doorfront", 1274f, -1721f, 55f),
				D(1646172266, "v_ilev_lester_doorveranda", 1271.89f, -1707.57f, 53.79f),
				D(204467342, "v_ilev_lester_doorveranda", 1270.77f, -1708.1f, 53.75f) },
			null, new Spot(1274.9338f, -1714.7256f, 53.7715f, "v_lesters")),
		new Entry("Квартира Джэнитора", new Vector3(-107.5401f, -9.0258f, 70.6696f),
			new[] {
				D(-252283844, "v_ilev_janitor_frontdoor", -107.5401f, -9.0258f, 70.6696f) },
			null, new Spot(-111.7116f, -11.912f, 69.5196f, "v_janitor")),
		new Entry("Дом в порту (мастерская Тревора)", new Vector3(134.4f, -2204.1f, 7.52f),
			new[] {
				D(963876966, "v_ilev_tort_door", 134.4f, -2204.1f, 7.52f) },
			null, new Spot(147.433f, -2201.3704f, 3.688f, "v_torture")),
		new Entry("Завод переработки (Recycle)", new Vector3(-608.73f, -1610.32f, 27.16f),
			new[] {
				D(-1811763714, "v_ilev_rc_door3_l", -608.73f, -1610.32f, 27.16f),
				D(1608500665, "v_ilev_rc_door3_r", -611.32f, -1610.09f, 27.16f),
				D(-1456048340, "v_ilev_rc_door3_l", -592.94f, -1631.58f, 27.16f),
				D(943854909, "v_ilev_rc_door3_r", -592.71f, -1628.99f, 27.16f) },
			null, new Spot(-598.6379f, -1608.3986f, 26.0108f, "v_recycle")),
		new Entry("Дом Майкла (Рокфорд-Хиллз)", new Vector3(-817f, 179f, 73f),
			new[] {
				D(-2097039789, "v_ilev_mm_doorm_l", -817f, 179f, 73f),
				D(-2127416656, "v_ilev_mm_doorm_r", -816f, 178f, 73f),
				D(776026812, "prop_bh1_48_backdoor_l", -797f, 177f, 73f),
				D(698422331, "prop_bh1_48_backdoor_r", -795f, 178f, 73f),
				D(535076355, "prop_bh1_48_backdoor_l", -793f, 181f, 73f),
				D(474675599, "prop_bh1_48_backdoor_r", -794f, 183f, 73f) },
			null, null),
		new Entry("Дом Франклина (Форум-драйв)", new Vector3(-14f, -1441f, 31f),
			new[] {
				D(613961892, "v_ilev_fa_frontdoor", -14f, -1441f, 31f) },
			null, null),
		new Entry("Дом Франклина (Вайнвуд-Хиллз)", new Vector3(7.52f, 539.53f, 176.18f),
			new[] {
				D(1201219326, "v_ilev_fh_frontdoor", 7.52f, 539.53f, 176.18f) },
			null, null),

		new Entry("Трейлер Тревора (Сэнди-Шорс)", new Vector3(1973f, 3815f, 34f),
			new[] {
				D(1736361794, "v_ilev_trevtraildr", 1973f, 3815f, 34f) },
			null, null),
		new Entry("Квартира Тревора (Венис)", new Vector3(-1150f, -1521f, 11f),
			new[] {
				D(-1361617046, "v_ilev_trev_doorfront", -1150f, -1521f, 11f) },
			null, null),
		new Entry("Магазин Epsilon (Вайнвуд)", new Vector3(241.3574f, 361.0488f, 105.8963f),
			new[] {
				D(1538555582, "v_ilev_epsstoredoor", 241.3574f, 361.0488f, 105.8963f) },
			null, new Spot(245.1564f, 370.211f, 104.7382f, "v_epsilonism")),
		new Entry("Скотобойня (Abattoir)", new Vector3(962.1f, -2183.83f, 31.06f),
			new[] {
				D(2046930518, "v_ilev_abbmaindoor", 962.1f, -2183.83f, 31.06f),
				D(1208502884, "v_ilev_abbmaindoor2", 961.79f, -2187.08f, 31.06f) },
			null, new Spot(982.233f, -2160.3816f, 28.4761f, "v_abattoir")),
		new Entry("Ранчо Мадрацо", new Vector3(1391f, 1163f, 114f),
			new[] {
				D(2077901353, "v_ilev_ra_door1_l", 1391f, 1163f, 114f),
				D(-2102079126, "v_ilev_ra_door1_r", 1391f, 1161f, 114f),
				D(-1905793212, "prop_cs6_03_door_l", 1396f, 1143f, 115f),
				D(-1797032505, "prop_cs6_03_door_r", 1396f, 1141f, 115f),
				D(-62235167, "v_ilev_ra_door1_l", 1409f, 1146f, 114f),
				D(-1727188163, "v_ilev_ra_door1_r", 1409f, 1148f, 114f),
				D(-562748873, "v_ilev_ra_door1_l", 1408f, 1159f, 114f),
				D(1976429759, "v_ilev_ra_door1_r", 1408f, 1161f, 114f) },
			null, new Spot(1399.973f, 1148.7559f, 113.3336f, "v_ranch")),
		new Entry("Литейная (Foundry)", new Vector3(1083.5471f, -1975.4354f, 31.6222f),
			new[] {
				D(792295685, "prop_ron_door_01", 1083.5471f, -1975.4354f, 31.6222f),
				D(563273144, "prop_ron_door_01", 1065.237f, -2006.0791f, 32.2329f),
				D(-726993043, "prop_ron_door_01", 1085.3069f, -2018.5613f, 41.6289f) },
			null, new Spot(1087.1952f, -1988.445f, 28.649f, "v_foundry")),

		new Entry("Fleeca Легион-сквер", new Vector3(152.41f, -1032.34f, 28.33f),
			new[] { S("v_ilev_genbankdoor1", 152.41f, -1032.34f, 28.33f, 40f), S("v_ilev_genbankdoor2", 152.41f, -1032.34f, 28.33f, 40f) },
			null, null),
		new Entry("Fleeca Рокфорд-Хиллз", new Vector3(-1217.544f, -321.25f, 36.67f),
			new[] { S("v_ilev_genbankdoor1", -1217.544f, -321.25f, 36.67f, 40f), S("v_ilev_genbankdoor2", -1217.544f, -321.25f, 36.67f, 40f) },
			null, null),

		new Entry("Fleeca Гранд-Сенора (Route 68)", new Vector3(1175.5f, 2711f, 38.1f),
			new[] { S("v_ilev_genbankdoor1", 1175.5f, 2711f, 38.1f, 9f), S("v_ilev_genbankdoor2", 1175.5f, 2711f, 38.1f, 9f) },
			null, null),
	};

	public StoryInteriors()
	{
		Interval = 1000;
		Tick += OnTick;
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists()) return;
			if (Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT) || Function.Call<bool>(Hash.IS_SCREEN_FADING_OUT)) return;
			Vector3 pos = me.Position;
			int now = Game.GameTime;
			foreach (Entry en in Entries)
			{
				float d = pos.DistanceTo(en.Pos);
				if (en.Name.StartsWith("Ранчо", StringComparison.Ordinal) && !CityPlaces.Owned("ranch"))
				{

					if (en.Active) Release(en);
					continue;
				}
				if (!en.Active)
				{
					if (d <= OpenDist && now - en.ChangedAt > 12000) { en.ChangedAt = now; Open(en, now); }
				}
				else if (d > ReleaseDist && now - en.ChangedAt > 20000)
				{
					en.ChangedAt = now;
					Release(en);
				}
				else if (now >= en.NextHold)
				{
					en.NextHold = now + HoldEveryMs;
					Hold(en, d);
				}
			}
		}
		catch (Exception ex) { GssiLog.Write("story interiors: tick " + ex.Message); }
	}

	private void Open(Entry en, int now)
	{
		en.Active = true;
		en.Probes = 0;
		en.InteriorDone = false;
		en.NextHold = now + HoldEveryMs;
		int doors = ApplyDoors(en);
		if (en.Ipls != null && en.Ipls.Length > 0)
		{
			BusinessKit.NearIpls("story:" + en.Name, en.Ipls, en.Pos, 0f);
			en.IplOn = true;
		}
		FindInterior(en);
		GssiLog.Write("story interiors: " + en.Name + " opened (doors " + doors + "/" + en.Doors.Length + ", interior " + (en.Ids.Count > 0 ? string.Join(",", en.Ids) : "not found yet") + ")");
	}

	private void Hold(Entry en, float dist)
	{
		ApplyDoors(en);
		if (en.InteriorDone)
		{
			foreach (int id in en.Ids) { bool was = false; try { was = Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, id) || Function.Call<bool>(Hash.IS_INTERIOR_CAPPED, id); } catch { } BusinessKit.EnableOnce(id, en.Pos); if (was) { try { Function.Call(Hash.REFRESH_INTERIOR, id); GssiLog.Write("story interiors: " + en.Name + " помещение " + id + " было выключено — перезагружено"); } catch { } } }
		}
		else if (en.Probes < MaxProbes && dist < 100f)
		{
			FindInterior(en);
		}
	}

	private void Release(Entry en)
	{
		foreach (int id in en.Ids)
		{
			if (BusinessKit.IsPinned(id)) BusinessKit.Unpin(id);
		}
		if (en.IplOn)
		{
			BusinessKit.ForgetIpls("story:" + en.Name, true);
			en.IplOn = false;
		}
		int n = en.Ids.Count;
		en.Ids.Clear();
		en.InteriorDone = false;
		en.Active = false;
		GssiLog.Write("story interiors: " + en.Name + " released (interiors " + n + ")");
	}

	private static int ApplyDoors(Entry en)
	{
		int ok = 0;
		foreach (Door d in en.Doors)
		{
			try { if (UnlockDoor(d)) ok++; } catch (Exception ex) { GssiLog.Write("story interiors: door " + en.Name + " " + ex.Message); }
		}
		return ok;
	}

	private static bool UnlockDoor(Door d)
	{
		return CityPlaces.SoftDoor(d.Hash, Game.GenerateHash(d.Model), d.Pos, d.Radius > 0f ? d.Radius : 3f, false);
	}

	private void FindInterior(Entry en)
	{
		en.Probes++;
		if (en.Interior != null)
		{
			Vector3 c = en.Interior.Pos;
			int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS_WITH_TYPE, c.X, c.Y, c.Z, en.Interior.Type);
			if (id != 0 && !en.Ids.Contains(id)) en.Ids.Add(id);
		}
		if (en.Ids.Count == 0)
		{
			foreach (Door d in en.Doors)
			{
				Vector3 b = d.Pos;
				if (d.Radius > 0f)
				{
					int model = Game.GenerateHash(d.Model);
					int h = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, b.X, b.Y, b.Z, d.Radius, model, false, false, false);
					if (h == 0) continue;
					b = Function.Call<Vector3>(Hash.GET_ENTITY_COORDS, h, true);
				}
				Probe(en, b);
			}
		}

		if (en.Name == "FIB, вестибюль")
			foreach (Vector3 xp in new[] { new Vector3(136.1f, -761.8f, 45.75f), new Vector3(127f, -755f, 45.75f) })
			{
				int xid = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, xp.X, xp.Y, xp.Z);
				if (xid != 0 && !en.Ids.Contains(xid)) en.Ids.Add(xid);
			}
		if (en.Ids.Count == 0) return;
		foreach (int id in en.Ids) { bool was = false; try { was = Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, id) || Function.Call<bool>(Hash.IS_INTERIOR_CAPPED, id); } catch { } BusinessKit.EnableOnce(id, en.Pos); if (was) { try { Function.Call(Hash.REFRESH_INTERIOR, id); GssiLog.Write("story interiors: " + en.Name + " помещение " + id + " было выключено — перезагружено"); } catch { } } }
		en.InteriorDone = true;
		GssiLog.Write("story interiors: " + en.Name + " interior " + string.Join(",", en.Ids) + " enabled");
	}

	private static void Probe(Entry en, Vector3 b)
	{
		for (int ring = 0; ring < 2; ring++)
		{
			float r = ring == 0 ? 1.5f : 3.5f;
			for (int a = 0; a < 8; a++)
			{
				double ang = a * Math.PI / 4.0;
				float x = b.X + (float)Math.Cos(ang) * r;
				float y = b.Y + (float)Math.Sin(ang) * r;
				for (int dz = -1; dz <= 0; dz++)
				{
					int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, x, y, b.Z + dz * 0.8f);
					if (id != 0 && !en.Ids.Contains(id)) en.Ids.Add(id);
				}
			}
		}
	}
}
