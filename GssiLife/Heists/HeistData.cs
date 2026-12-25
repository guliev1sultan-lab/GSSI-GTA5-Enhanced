using GTA.Math;

namespace GssiLife.Heists;

internal enum HeistKind { HitNRun, FullSetup, Freeform }

internal enum PrepKind { Steal, Collect, Scope }

internal enum FinaleSpecial { None, Escort, Island, Atm }

internal sealed class HeistPrep
{
	public string Name;
	public PrepKind Kind;
	public string Model;
	public Vector3 At;
	public float Heading;
	public Vector3 Drop;
	public string[] Groups;
	public int Guards;
	public string GuardModel = "g_m_y_mexgoon_01";
	public string[] Ipls;
}

internal sealed class HeistBreach
{
	public Vector3 At;
	public string Label;
	public string[] Hide;
	public float HideRadius = 4f;
	public string[] DeleteSpawned;
	public int Ms = 6000;
}

internal sealed class HeistLoot
{
	public Vector3 At;
	public float Heading;
	public string Model;
	public HeistLoot(float x, float y, float z, float h, string model) { At = new Vector3(x, y, z); Heading = h; Model = model; }
}

internal sealed class HeistVariant
{
	public string Name;
	public Vector3 Site;
	public Vector3 EnterFrom, EnterTo, ExitFrom, ExitTo;
	public string[] Groups;
	public HeistBreach[] Breaches = new HeistBreach[0];
	public HeistLoot[] Loot = new HeistLoot[0];
	public bool AutoEnter;
}

internal sealed class HeistFloor
{
	public float Yaw, U0, U1, V0, V1, Z, EnterHeading;
	public string[] Models;
	public Vector3 ToWorld(float u, float v)
	{
		double a = Yaw * System.Math.PI / 180.0;
		return new Vector3((float)(u * System.Math.Cos(a) - v * System.Math.Sin(a)), (float)(u * System.Math.Sin(a) + v * System.Math.Cos(a)), Z);
	}
	public void ToUV(Vector3 p, out float u, out float v)
	{
		double a = Yaw * System.Math.PI / 180.0;
		u = (float)(p.X * System.Math.Cos(a) + p.Y * System.Math.Sin(a));
		v = (float)(-p.X * System.Math.Sin(a) + p.Y * System.Math.Cos(a));
	}
}

internal sealed class Heist
{
	public string Id, Name, Desc;
	public HeistKind Kind;
	public Vector3[] Starts;
	public string OffWhy;
	public long MinPay, MaxPay;
	public int Diff;
	public int Wanted = 3;
	public float EscapeDist = 300f;
	public string[] Ipls;
	public string GuardModel = "s_m_m_security_01";
	public int ExtraGuards;
	public FinaleSpecial Special;
	public HeistVariant[] Variants;
	public HeistPrep[] Preps = new HeistPrep[0];
	public string Category => Kind == HeistKind.HitNRun ? "Без подготовки" : Kind == HeistKind.FullSetup ? "С подготовкой" : "Свободные (подготовка по желанию)";
}

internal static class HeistData
{

	internal static readonly HeistFloor MazeFloor = new HeistFloor
	{
		Yaw = 34.2f, U0 = -1556.5f, U1 = -1529.5f, V0 = 43.5f, V1 = 65f, Z = 6.36f, EnterHeading = 124.2f,
		Models = new[] { "prop_container_01a", "prop_container_01b", "prop_container_ld2", "prop_container_01c" }
	};

	internal static HeistFloor FloorOf(Heist h, HeistVariant v) => h != null && v != null && (h.Id == "mazebank" || v.EnterTo.DistanceTo(new Vector3(-1300.86f, -821.2f, 7.36f)) < 2f) ? MazeFloor : null;

	private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
	private static HeistLoot L(float x, float y, float z, float h, string m = "hei_prop_hei_cash_trolly_01") => new HeistLoot(x, y, z, h, m);

	private static HeistVariant Fleeca(string name, Vector3 start, Vector3 hack, Vector3 trolly, float trollyRot) => new HeistVariant
	{
		Name = name, Site = start,
		Breaches = new[] { new HeistBreach { At = hack, Label = "взломать хранилище", Hide = new[] { "v_ilev_gb_vauldr" }, HideRadius = 4f, Ms = 9000 },
			new HeistBreach { At = trolly, Label = "открыть решётку", Hide = new[] { "v_ilev_gb_vaubar" }, HideRadius = 6f, Ms = 4000 } },
		Loot = new[] { L(trolly.X, trolly.Y, trolly.Z, trollyRot - 180f) }
	};

	internal static readonly Heist[] AllRaw =
	{
		new Heist
		{
			Id = "fleeca", Name = "Банк Fleeca", Kind = HeistKind.HitNRun, Diff = 2, Wanted = 4, MinPay = 350000, MaxPay = 1100000,
			Desc = "Небольшое отделение: взломать хранилище, забрать тележку с деньгами и уйти от полиции.",
			Starts = new[] { V(317.18f, -269.97f, 52.9f), V(152.41f, -1032.34f, 28.33f), V(-345.69f, -33.2f, 46.53f), V(-1217.544f, -321.25f, 36.67f), V(-2970.65f, 482.4f, 14.4f), V(1175.379f, 2693.28f, 36.91f) },
			Variants = new[]
			{
				Fleeca("Хоторн", V(317.18f, -269.97f, 52.9f), V(311.5506f, -284.5029f, 54.56907f), V(311.2888f, -288.1999f, 53.616f), -28.0066f),
				Fleeca("Легион", V(152.41f, -1032.34f, 28.33f), V(147.2658f, -1046.237f, 29.77327f), V(147.1844f, -1049.924f, 28.8193f), -20.4033f),
				Fleeca("Хоук", V(-345.69f, -33.2f, 46.53f), V(-353.498f, -55.41371f, 49.44156f), V(-353.8292f, -59.0439f, 48.4878f), -34.6244f),
				Fleeca("Рокфорд-Хиллз", V(-1217.544f, -321.25f, 36.67f), V(-1210.415f, -336.423f, 38.18623f), V(-1208.079f, -339.1376f, 37.2323f), 17.0116f),
				Fleeca("Грейт-Оушен", V(-2970.65f, 482.4f, 14.4f), V(-2956.497f, 482.1348f, 16.10213f), V(-2952.945f, 482.7372f, 15.1483f), 76.6865f),
				Fleeca("Гранд-Сенора", V(1175.379f, 2693.28f, 36.91f), V(1175.757f, 2712.793f, 38.49307f), V(1174.826f, 2716.426f, 37.5393f), 162.2452f),
			}
		},
		new Heist
		{
			Id = "paleto", Name = "Банк Палето-Бэй", Kind = HeistKind.HitNRun, Diff = 3, Wanted = 4, MinPay = 650000, MaxPay = 1675000,
			Desc = "Сельский банк: решётка хранилища, тележка с деньгами, погоня до самого шоссе.",
			Starts = new[] { V(-128f, 6443.71f, 29.8f) },
			Variants = new[] { new HeistVariant { Name = "Палето", Site = V(-116.69f, 6435.1f, 30.5f),
				Breaches = new[] { new HeistBreach { At = V(-104.6049f, 6473.4443f, 31.73f), Label = "вскрыть решётку хранилища", Hide = new[] { "v_ilev_cbankvaulgate01" }, HideRadius = 3f, Ms = 10000 } },
				Loot = new[] { L(-104.35f, 6478.826f, 31.62f, 45f - 180f) } } }
		},
		new Heist
		{
			Id = "pacific", Name = "Пасифик Стандард", Kind = HeistKind.HitNRun, Diff = 4, Wanted = 5, MinPay = 1150000, MaxPay = 3125000,
			Desc = "Главный банк города: дверь на лестницу, хранилище, две решётки и 18 тележек.",
			Starts = new[] { V(223.06f, 207.39f, 104.5f) },
			Variants = new[] { new HeistVariant { Name = "Пасифик", Site = V(235f, 216f, 106f),
				EnterFrom = V(257.4089f, 220.2059f, 106.45f), EnterTo = V(253.7687f, 228.1796f, 100.6833f),
				ExitFrom = V(253.7687f, 228.1796f, 100.6833f), ExitTo = V(257.4089f, 220.2059f, 106.45f),
				Breaches = new[]
				{
					new HeistBreach { At = V(253.33f, 228.3f, 100.68f), Label = "взломать пульт хранилища", Hide = new[] { "v_ilev_bk_vaultdoor" }, HideRadius = 6f, Ms = 10000 },
					new HeistBreach { At = V(253.1041f, 221.6255f, 101.6f), Label = "прожечь решётку (термит)", Hide = new[] { "hei_v_ilev_bk_safegate_pris" }, HideRadius = 3f, Ms = 6000 },
					new HeistBreach { At = V(260.9127f, 215.9801f, 101.6f), Label = "прожечь решётку (термит)", Hide = new[] { "hei_v_ilev_bk_safegate_pris" }, HideRadius = 3f, Ms = 6000 },
				},
				Loot = new[]
				{
					L(254f, 216.4f, 100.6f, 159f - 180f), L(255.5f, 215.8f, 100.6f, -20f), L(257.1f, 214.8f, 100.6f, -20f, "ch_prop_gold_trolly_01b"), L(258.7f, 214.2f, 100.6f, -20f),
					L(259.7f, 213.9f, 100.6f, -20f), L(262.2f, 213f, 100.6f, -20f, "ch_prop_gold_trolly_01b"), L(263.5f, 212.4f, 100.6f, -20f), L(265.3f, 212.4f, 100.6f, -290f),
					L(264.3f, 216.1f, 100.6f, -202f), L(263.4f, 216.4f, 100.6f, -202f, "ch_prop_gold_trolly_01b"), L(260.9f, 217.2f, 100.6f, -202f), L(259.7f, 217.7f, 100.6f, -202f),
					L(258.2f, 218.4f, 100.6f, -202f), L(256.7f, 218.4f, 100.6f, -202f, "ch_prop_gold_trolly_01b"), L(254.9f, 219f, 100.6f, -202f), L(249f, 218.4f, 100.6f, -110f),
					L(249.5f, 219.7f, 100.6f, -110f), L(249.9f, 220.9f, 100.6f, -110f, "ch_prop_gold_trolly_01b"),
				} } }
		},
		new Heist
		{
			Id = "jewel", Name = "Ювелирный Vangelico", Kind = HeistKind.HitNRun, Diff = 2, Wanted = 3, MinPay = 125000, MaxPay = 625000,
			Desc = "Разбить витрины и уйти: полиция приезжает примерно через полторы минуты.",
			Starts = new[] { V(-673.6f, -227.4f, 36.09f) },
			Variants = new[] { new HeistVariant { Name = "Vangelico", Site = V(-627f, -233f, 37f),
				Loot = new[]
				{
					L(-626.769f, -235.702f, 37.2f, 0, null), L(-625.706f, -234.791f, 37.2f, 0, null), L(-627.191f, -232.79f, 37.2f, 0, null), L(-628.123f, -233.766f, 37.2f, 0, null),
					L(-625.021f, -231.36f, 37.2f, 0, null), L(-620.39f, -234.155f, 37.2f, 0, null), L(-619.542f, -233.33f, 37.2f, 0, null), L(-619.357f, -230.289f, 37.2f, 0, null),
					L(-617.668f, -230.468f, 37.2f, 0, null), L(-618.44f, -229.531f, 37.2f, 0, null), L(-619.814f, -227.669f, 37.2f, 0, null), L(-620.629f, -226.903f, 37.2f, 0, null),
					L(-623.643f, -227.289f, 37.2f, 0, null), L(-624.627f, -228.187f, 37.2f, 0, null),
				} } }
		},
		new Heist
		{
			Id = "union", OffWhy = "13.12.2026 владелец: убрать — дверь из гаража к хранилищу закрыта, внутрь не попасть", Name = "Юнион Депозитори", Kind = HeistKind.FullSetup, Diff = 5, Wanted = 5, MinPay = 1250000, MaxPay = 4350000,
			Desc = "Золото в подземном хранилище. Нужны: фургон Bugstar, броневик Gruppe 6, вертолёт и C4.",
			Starts = new[] { V(116.79f, -442.26f, 40.12f) }, Ipls = new[] { "FINBANK" }, ExtraGuards = 6,
			Preps = new[]
			{
				new HeistPrep { Name = "Фургон Bugstar", Kind = PrepKind.Steal, Model = "burrito2", At = V(149.87f, -3105.002f, 5.711f), Heading = 0f, Guards = 0 },
				new HeistPrep { Name = "Броневик Gruppe 6", Kind = PrepKind.Steal, Model = "stockade", At = V(872.79f, -1350.214f, 25.91f), Heading = 90f, Guards = 2, GuardModel = "s_m_m_armoured_01" },
				new HeistPrep { Name = "Вертолёт Maverick", Kind = PrepKind.Steal, Model = "maverick", At = V(-1262.219f, -2294.15f, 12.94f), Heading = 67.9f, Guards = 0 },
				new HeistPrep { Name = "Ящик C4 в порту", Kind = PrepKind.Collect, Model = "ch_prop_crate_01a", At = V(-230.16553f, -2375.5754f, 16.610151f), Groups = new[] { "Class1/UnionDP_C4CrateLocs" }, Guards = 4, GuardModel = "s_m_y_dockwork_01" },
			},
			Variants = new[] { new HeistVariant { Name = "Хранилище", Site = V(-13.7145f, -687.805f, 32f),
				EnterFrom = V(4.8268f, -706.5121f, 45.0731f), EnterTo = V(0.12f, -705.65f, 15.13f), ExitFrom = V(0.12f, -705.65f, 15.13f), ExitTo = V(4.8268f, -706.5121f, 45.0731f),
				Breaches = new[] { new HeistBreach { At = V(-3.63722f, -687.673f, 15.1f), Label = "заложить C4 у двери хранилища", Ms = 7000 } },
				Loot = new[]
				{
					L(-0.4237852f, -657.1611f, 15.14073f, 157.5f, "ch_prop_gold_trolly_01a"), L(-4.109085f, -664.4586f, 15.13073f, -109.2f, "ch_prop_gold_trolly_01b"),
					L(-5.574486f, -668.8438f, 15.13073f, -108.2f, "ch_prop_gold_trolly_01c"), L(2.354294f, -658.1786f, 15.13073f, 159.9f, "ch_prop_gold_trolly_01a"),
					L(10.06568f, -660.9405f, 15.13073f, 160.3f, "ch_prop_gold_trolly_01b"), L(7.402965f, -679.4984f, 15.13073f, 70.4f, "ch_prop_gold_trolly_01c"),
					L(-8.328865f, -676.4971f, 15.13073f, -110.4f, "ch_prop_gold_trolly_01a"), L(-6.542074f, -671.6068f, 15.13073f, -111.2f, "ch_prop_gold_trolly_01b"),
					L(13.47014f, -663.3132f, 15.13073f, 69.4f, "ch_prop_gold_trolly_01c"), L(11.60648f, -668.3718f, 15.13073f, 70f, "ch_prop_gold_trolly_01a"),
					L(10.25773f, -672.038f, 15.13073f, 69.6f, "ch_prop_gold_trolly_01b"), L(-2.694389f, -660.3176f, 15.13073f, -110.5f, "ch_prop_gold_trolly_01c"),
				} } }
		},
		new Heist
		{
			Id = "lafuente", Name = "Ранчо Ла-Фуэнте-Бланка", Kind = HeistKind.HitNRun, Diff = 3, Wanted = 2, MinPay = 225000, MaxPay = 985000,
			Desc = "Дом Мартина Мадрасо: охрана картеля, деньги в комнатах.",
			Starts = new[] { V(1309.312f, 1109.406f, 104.5f) }, GuardModel = "g_m_m_cartelguards_01", ExtraGuards = 8,
			Variants = new[] { new HeistVariant { Name = "Ранчо", Site = V(1400f, 1140f, 114.3f),
				Breaches = new[] { new HeistBreach { At = V(1393.91f, 1140.1f, 114.8f), Label = "взломать замок двери", Hide = new string[0], Ms = 5000 } },
				Loot = new[]
				{
					L(1402.402f, 1133.939f, 114.33f, 266f, "h4_prop_h4_cash_stack_01a"), L(1400.061f, 1141.461f, 114.33f, -90f, "h4_prop_h4_cash_stack_01a"),
					L(1395.35f, 1148.704f, 114.33f, 90f, "h4_prop_h4_cash_stack_01a"), L(1399.303f, 1165.555f, 114.33f, 0f, "h4_prop_h4_cash_stack_01a"),
					L(1408.351f, 1145.566f, 114.33f, 268f, "h4_prop_h4_cash_stack_01a"), L(1400.499f, 1129.013f, 114.33f, 180f, "h4_prop_h4_cash_stack_01a"),
				} } }
		},
		new Heist
		{
			Id = "biker", Name = "Клубхаус байкеров", Kind = HeistKind.HitNRun, Diff = 2, Wanted = 1, MinPay = 95000, MaxPay = 550000,
			Desc = "Сейф и товар в клубхаусе The Lost. Внутри — байкеры.",
			Starts = new[] { V(291.87f, 2652.5f, 43.65f) }, GuardModel = "g_m_y_lost_01", ExtraGuards = 6,
			Variants = new[] { new HeistVariant { Name = "Клубхаус", Site = V(186.64f, 2786.45f, 44.9f),
				EnterFrom = V(186.64f, 2786.45f, 44.9f), EnterTo = V(1100.655f, -3159.314f, -38.5f), ExitFrom = V(1100.655f, -3159.314f, -38.5f), ExitTo = V(186.64f, 2786.45f, 44.9f),
				Groups = new[] { "Class1/BikerClubhousePlacements" },
				Breaches = new[] { new HeistBreach { At = V(1118.185f, -3147.918f, -38.0763f), Label = "вскрыть сейф-дверь", DeleteSpawned = new[] { "prop_ld_vault_door" }, Ms = 8000 } } } }
		},
		new Heist
		{
			Id = "cargoship", Name = "Сухогруз «Ла’уб Принцесс»", Kind = HeistKind.Freeform, Diff = 4, Wanted = 0, EscapeDist = 900f, MinPay = 345000, MaxPay = 2150000,
			Desc = "Кокаин картеля на корабле в море. Подготовки по желанию: «Сэвидж», болгарка, термит.",
			Starts = new[] { V(-755.691f, -2819.78f, 12.94f) },
			Preps = new[]
			{
				new HeistPrep { Name = "Вертолёт Savage", Kind = PrepKind.Steal, Model = "savage", At = V(1486f, 1166f, 114f), Groups = new[] { "Cargoship/CargoHeist_Savage" } },
				new HeistPrep { Name = "Болгарка", Kind = PrepKind.Collect, Model = "tr_prop_tr_grinder_01a", At = V(-575f, -1670f, 19f), Groups = new[] { "Cargoship/CargoHeist_Grinder" } },
				new HeistPrep { Name = "Термит", Kind = PrepKind.Collect, Model = "hei_prop_heist_thermite", At = V(-57f, -2725f, 6.5f), Groups = new[] { "Cargoship/CargoHeist_Thermite" } },
			},
			Variants = new[] { new HeistVariant { Name = "Корабль", Site = V(-361f, -4088f, 13f),
				Groups = new[] { "Cargoship/CargoHeist_Main", "Cargoship/CargoHeist_Loot_ShipOnly", "Cargoship/CargoshipNav_1", "Cargoship/CargoshipNav_2", "Cargoship/CargoshipNav_3", "Cargoship/CargoshipNav_4", "Cargoship/CargoshipNav_5", "Cargoship/CargoshipNav_6", "Cargoship/CargoshipNav_7", "Cargoship/CargoshipNav_8", "Cargoship/CargoshipNav_9", "Cargoship/CargoshipNav_10", "Cargoship/CargoshipNav_11" } } }
		},
		new Heist
		{
			Id = "cayo", Name = "Кайо-Перико", Kind = HeistKind.FullSetup, Diff = 5, Wanted = 0, EscapeDist = 1500f, MinPay = 700000, MaxPay = 1900000,
			Desc = "Остров Эль Рубио: главная цель в сейфе кабинета. Заход — на «Лонгфине» от «Косатки».",
			Starts = new[] { V(-155.78f, -2678f, 5.011f) }, Special = FinaleSpecial.Island, GuardModel = "g_m_m_cartelguards_01", ExtraGuards = 10,
			Preps = new[]
			{
				new HeistPrep { Name = "Самолёт Velum", Kind = PrepKind.Steal, Model = "velum2", At = V(1611.1593f, 3179.9597f, 40.8f), Drop = V(-1142.62f, -3392.37f, 12.94f) },
				new HeistPrep { Name = "Катер Longfin", Kind = PrepKind.Steal, Model = "longfin", At = V(834.798f, -1405.5215f, 26.50981f), Drop = V(-155.78f, -2678f, 5.011f), Guards = 3 },
				new HeistPrep { Name = "Плазменный резак (Merryweather)", Kind = PrepKind.Collect, Model = "h4_prop_h4_cutter_01a", At = V(527.03f, -3195.79f, 5.3f), Guards = 5, GuardModel = "s_m_y_blackops_01" },
				new HeistPrep { Name = "Вертолёт Annihilator Stealth", Kind = PrepKind.Steal, Model = "annihilator2", At = V(-1904.9858f, 3190.4329f, 32.08926f), Drop = V(-1142.62f, -3392.37f, 12.94f), Guards = 3, GuardModel = "s_m_y_marine_03" },
			},
			Variants = new[] { new HeistVariant { Name = "Комплекс", Site = V(5011.31f, -5757.687f, 15.5f),
				EnterFrom = V(4011.703f, -4614.37f, 1.2f),
				Breaches = new[] { new HeistBreach { At = V(5009.5f, -5756.9f, 15.48f), Label = "вскрыть сейф Эль Рубио", Ms = 9000 } },
				Loot = new[] { L(5011.31f, -5757.687f, 14.483f, 0f, null), L(5006.323f, -5756.833f, 14.4936f, 0f, "h4_prop_h4_glass_disp_01a") } } }
		},
		new Heist
		{
			Id = "prison", Name = "Побег из тюрьмы", Kind = HeistKind.FullSetup, Diff = 5, Wanted = 4, MinPay = 800000, MaxPay = 3450000,
			Desc = "Вытащить Рашковского из Болингброка и увезти на «Велуме».",
			Starts = new[] { V(1986.89f, 2349.98f, 89.39f) }, Special = FinaleSpecial.Escort, GuardModel = "s_m_m_prisguard_01", ExtraGuards = 8,
			Preps = new[]
			{
				new HeistPrep { Name = "Самолёт Velum", Kind = PrepKind.Steal, Model = "velum2", At = V(2133.7f, 4784.255f, 40.9f), Heading = 22f, Drop = V(-978f, -2995.345f, 13.9f), Guards = 4, GuardModel = "g_m_m_chicold_01" },
				new HeistPrep { Name = "Расписание автобуса", Kind = PrepKind.Collect, Model = "prop_cs_documents_01", At = V(438.0322f, -995.6794f, 30.59504f) },
				new HeistPrep { Name = "Тюремный автобус", Kind = PrepKind.Steal, Model = "pbus", At = V(2054.917f, 3180.077f, 45.16896f), Guards = 2, GuardModel = "s_m_m_prisguard_01" },
				new HeistPrep { Name = "Бронекатер Casco", Kind = PrepKind.Steal, Model = "casco", At = V(915.0944f, -2880.744f, 18.3f), Guards = 3 },
			},
			Variants = new[] { new HeistVariant { Name = "Болингброк", Site = V(1712.64f, 2524.4f, 45.5649f), ExitTo = V(1646.855f, 3236.497f, 40.449f) } }
		},
		new Heist
		{
			Id = "humane", Name = "Рейд на Humane Labs", Kind = HeistKind.FullSetup, Diff = 5, Wanted = 4, MinPay = 1181500, MaxPay = 3000000,
			Desc = "Лаборатория: ключ-карта, данные в конце лаборатории, охрана Merryweather.",
			Starts = new[] { V(2901.012f, 4432.351f, 47.19f) }, GuardModel = "s_m_y_blackops_01", ExtraGuards = 10,
			Preps = new[]
			{
				new HeistPrep { Name = "Коды доступа (авианосец)", Kind = PrepKind.Collect, Model = "hei_prop_heist_card_hack", At = V(3082.857f, -4686.718f, 27.25216f), Guards = 5, GuardModel = "s_m_y_blackops_01",
					Ipls = new[] { "hei_carrier", "hei_carrier_DistantLights", "hei_Carrier_int1", "hei_Carrier_int2", "hei_Carrier_int3", "hei_Carrier_int4", "hei_Carrier_int5", "hei_Carrier_int6", "hei_carrier_LODLights" } },
				new HeistPrep { Name = "Броневик Insurgent", Kind = PrepKind.Steal, Model = "insurgent2", At = V(2940.36f, 2809.564f, 42.09169f), Drop = V(726.233f, 4175.38f, 40.70923f), Guards = 4, GuardModel = "s_m_y_blackops_01" },
				new HeistPrep { Name = "ЭМИ-устройство", Kind = PrepKind.Collect, Model = "hei_prop_heist_emp", At = V(3065.924f, -4778.487f, 11.57459f), Drop = V(671.66f, -2813.231f, 6.099943f), Guards = 4, GuardModel = "s_m_y_blackops_01",
					Ipls = new[] { "hei_carrier", "hei_carrier_DistantLights", "hei_Carrier_int1", "hei_Carrier_int2", "hei_Carrier_int3", "hei_Carrier_int4", "hei_Carrier_int5", "hei_Carrier_int6", "hei_carrier_LODLights" } },
				new HeistPrep { Name = "Вертолёт Valkyrie", Kind = PrepKind.Steal, Model = "valkyrie", At = V(478.4944f, -3370.071f, 6.069909f), Guards = 3, GuardModel = "s_m_y_blackops_01" },
			},
			Variants = new[] { new HeistVariant { Name = "Лаборатория", Site = V(3536f, 3667f, 28.1f),
				Breaches = new[] { new HeistBreach { At = V(3532.696f, 3667.132f, 28.4189f), Label = "вставить ключ-карту", Ms = 4000 } },
				Loot = new[] { L(3531.744f, 3662.771f, 27.52157f, 0f, "prop_ld_case_01") } } }
		},
		new Heist
		{
			Id = "billionaires", Name = "Вечеринка миллиардера", Kind = HeistKind.Freeform, Diff = 3, Wanted = 3, MinPay = 450000, MaxPay = 900000,
			Desc = "Особняк в Ричмане во время вечеринки: хранилище под домом, охрана, суперкары гостей.",
			Starts = new[] { V(-1760.03f, 83.03f, 67.6f) },
			Preps = new[]
			{
				new HeistPrep { Name = "Пропуск диджея", Kind = PrepKind.Collect, Model = "tr_prop_tr_acc_pass_01a", At = V(379f, 419f, 142f), Groups = new[] { "Billionaires/VinewoodHouseObjects" }, Guards = 2 },
				new HeistPrep { Name = "Карта начальника охраны", Kind = PrepKind.Collect, Model = "p_ld_id_card_01", At = V(-1010f, -477f, 51f), Guards = 3, GuardModel = "s_m_m_highsec_01" },
			},
			Variants = new[] { new HeistVariant { Name = "Особняк", Site = V(-1557f, 117f, 57f),
				Groups = new[] { "Billionaires/MansionObjects", "Billionaires/MansionGuardsObjects", "Billionaires/MansionSpeakerObjects", "Billionaires/MansionCCTVsObjects", "Billionaires/MansionVaultObjects", "Billionaires/VaultLootObjects" },
				Breaches = new[] { new HeistBreach { At = V(-1570f, 98f, 57.5f), Label = "взломать хранилище", DeleteSpawned = new[] { "ch_prop_ch_vault_d_door_01a" }, Ms = 9000 } } } }
		},
		new Heist
		{
			Id = "lexington", Name = "Рейд на «Лексингтон»", Kind = HeistKind.Freeform, Diff = 5, Wanted = 0, EscapeDist = 1200f, MinPay = 750000, MaxPay = 3500000,
			Desc = "Авианосец с военным грузом. Подготовки по желанию: ключ-карта, глушилка ПВО, «Валькирия».",
			Starts = new[] { V(1295.66f, -3337.12f, 4.9f) },
			Ipls = new[] { "hei_carrier", "hei_carrier_DistantLights", "hei_Carrier_int1", "hei_Carrier_int2", "hei_Carrier_int3", "hei_Carrier_int4", "hei_Carrier_int5", "hei_Carrier_int6", "hei_carrier_LODLights" },
			Preps = new[]
			{
				new HeistPrep { Name = "Ключ-карта", Kind = PrepKind.Collect, Model = "h4_prop_h4_securitycard_01a", At = V(461f, -989f, 24.9f) },
				new HeistPrep { Name = "Глушилка ПВО", Kind = PrepKind.Collect, Model = "h4_prop_h4_jammer_01a", At = V(-2358f, 3252f, 32.8f), Guards = 4, GuardModel = "s_m_y_marine_03" },
				new HeistPrep { Name = "Вертолёт Valkyrie (порт)", Kind = PrepKind.Steal, Model = "valkyrie", At = V(-445f, -2644f, 6f), Groups = new[] { "Lexington/CargoshipNavs_1", "Lexington/CargoshipNavs_2", "Lexington/CargoshipNavs_3" } },
			},
			Variants = new[] { new HeistVariant { Name = "Авианосец", Site = V(3070f, -4714f, 7f),
				Groups = new[] { "Lexington/AircraftCarrierObjects", "Lexington/AircraftCarrierLoot", "Lexington/Containers", "Lexington/AircraftCarrierNavs_4", "Lexington/AircraftCarrierNavs_5", "Lexington/AircraftCarrierNavs_6", "Lexington/AircraftCarrierNavs_7", "Lexington/AircraftCarrierNavs_14", "Lexington/AircraftCarrierNavs_15", "Lexington/AircraftCarrierNavs_16", "Lexington/AircraftCarrierNavs_20", "Lexington/AircraftCarrierNavs_21" } } }
		},
		new Heist
		{
			Id = "yacht", Name = "Яхта картеля", Kind = HeistKind.Freeform, Diff = 4, Wanted = 0, EscapeDist = 900f, MinPay = 350000, MaxPay = 2250000,
			Desc = "Яхта у Палето: охрана картеля, сейф-комната. Подготовки по желанию: «Лонгфин», дрель.",
			Starts = new[] { V(-992.7f, 6256.53f, 1.6f) },
			Ipls = new[] { "gr_Heist_Yacht2", "gr_Heist_Yacht2_Bar", "gr_Heist_Yacht2_Bedrm", "gr_Heist_Yacht2_Bridge", "gr_Heist_Yacht2_enginrm", "gr_Heist_Yacht2_Lounge" },
			Preps = new[]
			{
				new HeistPrep { Name = "Катер Longfin", Kind = PrepKind.Steal, Model = "longfin", At = V(1563f, 6676f, 0.5f), Groups = new[] { "Yacht/LongfinObjects" } },
				new HeistPrep { Name = "Дрель с лесопилки", Kind = PrepKind.Collect, Model = "hei_prop_heist_drill", At = V(-575f, 5338f, 70.3f), Groups = new[] { "Yacht/DrillNavs_1", "Yacht/DrillNavs_2", "Yacht/DrillNavs_3", "Yacht/DrillNavs_4" } },
			},
			Variants = new[] { new HeistVariant { Name = "Яхта", Site = V(-1410f, 6750f, 5f),
				Groups = new[] { "Yacht/YachtObjects", "Yacht/YachtLoot", "Yacht/YachtNavs_1", "Yacht/YachtNavs_2", "Yacht/YachtNavs_3" },
				Breaches = new[] { new HeistBreach { At = V(-1410f, 6750f, 5f), Label = "вскрыть сейф-комнату", DeleteSpawned = new[] { "ch_prop_ch_vault_d_door_01a" }, Ms = 9000 } } } }
		},
		new Heist
		{
			Id = "train", Name = "Поезд Федерального резерва", Kind = HeistKind.Freeform, Diff = 4, Wanted = 3, MinPay = 850000, MaxPay = 3250000,
			Desc = "Сошедший с рельсов поезд с контейнерами. Подготовки по желанию: ключ-карта, C4, термит.",
			Starts = new[] { V(1785.84f, 3045.28f, 61.9f) }, GuardModel = "s_m_m_armoured_01", ExtraGuards = 6,
			Preps = new[]
			{
				new HeistPrep { Name = "Ключ-карта машиниста", Kind = PrepKind.Collect, Model = "m23_2_prop_m32_trainkey_01a", At = V(-1020f, -423f, 71f), Groups = new[] { "Train/TrainOfficeObjects" } },
				new HeistPrep { Name = "C4 у байкеров", Kind = PrepKind.Collect, Model = "stt_prop_c4_stack", At = V(1321f, 4350f, 41f), Groups = new[] { "Train/LostMCObjects", "Train/LostMCNavs_1", "Train/LostMCNavs_2", "Train/LostMCNavs_4" } },
				new HeistPrep { Name = "Термит на ферме О’Нилов", Kind = PrepKind.Collect, Model = "hei_prop_heist_thermite", At = V(2441f, 4977f, 46f), Groups = new[] { "Train/OneilsFarmNavs_1", "Train/OneilsFarmNavs_2", "Train/OneilsFarmNavs_6" } },
			},
			Variants = new[] { new HeistVariant { Name = "Крушение", Site = V(-510f, 4407f, 78f), Groups = new[] { "Train/TrainCrashObjects" } } }
		},
		new Heist
		{
			Id = "mazebank", Name = "Сберегательный Мэйз Банк", Kind = HeistKind.HitNRun, Diff = 2, Wanted = 3, MinPay = 150000, MaxPay = 850000,

				Desc = "Небольшой банк на западе города: хранилище, ячейки и тележки.",
			Starts = new[] { V(-1341.6f, -859.43f, 15.7f) },
			Variants = new[] { new HeistVariant { Name = "Мэйз Банк", Site = V(-1307.68f, -832.74f, 16.13f),
				EnterFrom = V(-1307.68f, -832.74f, 16.13f), EnterTo = V(-1300.86f, -821.2f, 7.36f), ExitFrom = V(-1299.3997f, -824.41046f, 6.64056f), ExitTo = V(-1307.68f, -832.74f, 16.13f),
				Groups = new[] { "MazeBank/MazebankInterior", "MazeBank/Objects_VaultDoor", "MazeBank/Objects_Loot", "MazeBank/Objects_SafetyDepositBoxes", "MazeBank/Objects_Cameras" },
				Breaches = new[] { new HeistBreach { At = V(-1304.013f, -823.134f, 7.4f), Label = "взломать сканер хранилища", DeleteSpawned = new[] { "prop_ld_vault_door" }, Ms = 9000 } } } }
		},
		new Heist
		{
			Id = "printhouse", Name = "Типография Gruppe 6", Kind = HeistKind.HitNRun, Diff = 3, Wanted = 4, MinPay = 300000, MaxPay = 1500000,
			Desc = "Хранилище денег Gruppe 6 в центре: охрана, сушилки с купюрами, сейф.",
			Starts = new[] { V(-150.97f, -875.12f, 28.5f) },
			Variants = new[] { new HeistVariant { Name = "Типография", Site = V(-247.42314f, -848.0635f, 30.283064f),
				EnterFrom = V(-247.42314f, -848.0635f, 30.283064f), EnterTo = V(519.7555f, -2639.6562f, -49.720814f), ExitFrom = V(519.7555f, -2639.6562f, -49.720814f), ExitTo = V(-247.42314f, -848.0635f, 30.283064f),
				Groups = new[] { "Printhouse/PrinthouseInterior", "Printhouse/Objects_Guards", "Printhouse/Objects_SecondaryLoot", "Printhouse/Objects_Loot", "Printhouse/Objects_Cameras", "Printhouse/Objects_Levers" },
				Breaches = new[] { new HeistBreach { At = V(518.1654f, -2637.5125f, -48.74991f), Label = "вскрыть дверь хранилища", DeleteSpawned = new[] { "ch_prop_ch_vault_d_door_01a" }, Ms = 9000 } } } }
		},
		new Heist
		{
			Id = "betta", Name = "Банк «Бетта»", Kind = HeistKind.HitNRun, Diff = 3, Wanted = 3, MinPay = 250000, MaxPay = 900000,
			Desc = "Банк в Рокфорд-Хиллз: решётки, ячейки, тележки с деньгами.",
			Starts = new[] { V(-1308.53f, -369.83f, 35.64f) },
			Variants = new[] { new HeistVariant { Name = "Бетта", Site = V(-1224f, -344f, 38f),
				Groups = new[] { "Betta/Interior", "Betta/SafetyDepositBoxPlacements", "Betta/Loot", "Betta/CCTV", "Betta/SecurityDoors", "Betta/Locks", "Betta/TellerGlass" },
				Breaches = new[] { new HeistBreach { At = V(-1222f, -344f, 38f), Label = "срезать замки решёток", DeleteSpawned = new[] { "h4_prop_h4_gate_05a", "h4_prop_h4_chain_lock_01a" }, Ms = 7000 } } } }
		},
		new Heist
		{
			Id = "gefangnis", Name = "Галерея «Гефангнис»", Kind = HeistKind.HitNRun, Diff = 3, Wanted = 3, MinPay = 300000, MaxPay = 1200000,
			Desc = "Картинная галерея: вырезать полотна и уйти.",
			Starts = new[] { V(-623.06f, -966.17f, 20.3f) },
			Variants = new[] { new HeistVariant { Name = "Галерея", Site = V(-667f, -892f, 24.7f),
				Groups = new[] { "Gefangnis/Interior", "Gefangnis/Loot", "Gefangnis/Guards", "Gefangnis/CCTV", "Gefangnis/MainDoors" },
				Breaches = new[] { new HeistBreach { At = V(-667f, -892f, 24.7f), Label = "вскрыть главные двери", DeleteSpawned = new[] { "prop_bh1_44_door_01l", "prop_bh1_44_door_01r" }, Ms = 5000 } } } }
		},
		new Heist
		{
			Id = "diamondjewel", Name = "Бриллиантовый салон", Kind = HeistKind.HitNRun, Diff = 3, Wanted = 4, MinPay = 400000, MaxPay = 1500000,
			Desc = "Ювелирный салон с хранилищем: витрины, колье, бриллианты.",
			Starts = new[] { V(396.52f, -872.41f, 28.24f) },
			Variants = new[] { new HeistVariant { Name = "Салон", Site = V(366f, -834f, 29.3f),
				Groups = new[] { "DiamondJewel/Interior", "DiamondJewel/Guards", "DiamondJewel/Cabinets", "DiamondJewel/CCTV", "DiamondJewel/LootDiamonds", "DiamondJewel/MainDoors", "DiamondJewel/VaultDoorObjects", "DiamondJewel/JewelCaseA", "DiamondJewel/JewelCaseB" },
				Breaches = new[]
				{
					new HeistBreach { At = V(366f, -834f, 29.3f), Label = "вскрыть входные двери", DeleteSpawned = new[] { "apa_prop_hei_bankdoor_new" }, Ms = 4000 },
					new HeistBreach { At = V(365f, -816f, 29.3f), Label = "взломать сканер хранилища", DeleteSpawned = new[] { "prop_ld_vault_door" }, Ms = 9000 },
				} } }
		},
		new Heist
		{
			Id = "job247", Name = "Магазин 24/7", Kind = HeistKind.HitNRun, Diff = 1, Wanted = 2, MinPay = 39000, MaxPay = 62000,
			Desc = "Сейф в подсобке круглосуточного магазина (ближайший из девяти).",
			Starts = new[] { V(30f, -1343f, 29.5f), V(377f, 329f, 103.6f), V(-3044f, 588f, 7.9f), V(-3246f, 1004f, 12.8f), V(546f, 2666f, 42.2f), V(1961f, 3745f, 32.3f), V(2676f, 3285f, 55.2f), V(1734f, 6416f, 35f), V(2554f, 385f, 108.6f) },
			Variants = Stores()
		},
		new Heist
		{
			Id = "atm", Name = "Банкомат", Kind = HeistKind.HitNRun, Diff = 1, Wanted = 2, MinPay = 5000, MaxPay = 150000, EscapeDist = 250f,
			Desc = "Подойдите к любому банкомату: распилить болгаркой, собрать деньги и уйти от полиции.",
			Starts = new Vector3[0], Special = FinaleSpecial.Atm,
			Variants = new[] { new HeistVariant { Name = "Банкомат", Site = Vector3.Zero } }
		},
		new Heist
		{
			Id = "silthouse", Name = "Дом на сваях", Kind = HeistKind.HitNRun, Diff = 2, Wanted = 2, MinPay = 112000, MaxPay = 180000,
			Desc = "Богатый дом на холмах: картины, тележки, сейф-комната (один из пяти домов).",
			Starts = new[] { V(-741f, 591f, 142f), V(-1287f, 441f, 95f), V(336f, 433f, 145f), V(-172f, 490f, 135f), V(120f, 557f, 181f) },
			Ipls = new[] { "apa_v_mp_h_01_a" },
			Variants = Houses()
		},
	};

	private static Heist[] all;
	internal static Heist[] All => all ?? (all = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Where(AllRaw, h => h.OffWhy == null)));

	private static HeistVariant[] Stores()
	{
		var v = new HeistVariant[9];
		Vector3[] c = { V(30f, -1343f, 29.5f), V(377f, 329f, 103.6f), V(-3044f, 588f, 7.9f), V(-3246f, 1004f, 12.8f), V(546f, 2666f, 42.2f), V(1961f, 3745f, 32.3f), V(2676f, 3285f, 55.2f), V(1734f, 6416f, 35f), V(2554f, 385f, 108.6f) };
		for (int i = 0; i < 9; i++) v[i] = new HeistVariant { Name = "Магазин " + (i + 1), Site = c[i], Groups = new[] { "Job247/_247Robberies_" + (i + 1) } };
		return v;
	}

	private static HeistVariant[] Houses()
	{
		var v = new HeistVariant[5];
		Vector3[] c = { V(-741f, 591f, 142f), V(-1287f, 441f, 95f), V(336f, 433f, 145f), V(-172f, 490f, 135f), V(120f, 557f, 181f) };
		for (int i = 0; i < 5; i++)
			v[i] = new HeistVariant
			{
				Name = "Дом " + (i + 1), Site = c[i], AutoEnter = true, Groups = new[] { "Silthouse/Silthouses_" + (i + 1) },
				Breaches = new[] { new HeistBreach { At = c[i], Label = "вскрыть сейф-комнату", DeleteSpawned = new[] { "ch_prop_ch_vault_d_door_01a" }, Ms = 8000 } }
			};
		return v;
	}

	internal static Heist ById(string id)
	{
		foreach (Heist h in AllRaw) if (h.Id == id) return h;
		return null;
	}
}
