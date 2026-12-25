using System.Collections.Generic;
using GTA;

namespace GSSI.Gangs;

public static class Lore
{

	public static List<string> RankSkins(IList<string> skins)
	{
		List<string> list = new List<string>();
		foreach (string s in skins)
		{
			if (!s.StartsWith("ig_") && !s.StartsWith("csb_"))
			{
				list.Add(s);
			}
		}
		return (list.Count > 0) ? list : new List<string>(skins);
	}

	public static readonly Dictionary<string, WeaponHash[]> Loadouts = new Dictionary<string, WeaponHash[]>
	{
		["lost"] = new WeaponHash[4]
		{
			WeaponHash.SawnOffShotgun,
			WeaponHash.Pistol,
			WeaponHash.Bat,
			WeaponHash.Knife
		},
		["oneil"] = new WeaponHash[3]
		{
			WeaponHash.PumpShotgun,
			WeaponHash.DoubleBarrelShotgun,
			WeaponHash.Hatchet
		},
		["madrazo"] = new WeaponHash[3]
		{
			WeaponHash.AssaultRifle,
			WeaponHash.Pistol50,
			WeaponHash.MicroSMG
		},
		["elrubio"] = new WeaponHash[4]
		{
			WeaponHash.CarbineRifle,
			WeaponHash.SMG,
			WeaponHash.Pistol,
			WeaponHash.Knife
		},
		["kayo_smug"] = new WeaponHash[3]
		{
			WeaponHash.AssaultRifle,
			WeaponHash.PumpShotgun,
			WeaponHash.Pistol
		},
		["kayo_port"] = new WeaponHash[3]
		{
			WeaponHash.SMG,
			WeaponHash.Pistol,
			WeaponHash.Bat
		},
		["cult"] = new WeaponHash[3]
		{
			WeaponHash.PumpShotgun,
			WeaponHash.Machete,
			WeaponHash.Pistol
		}
	};

	public static readonly WeaponHash[] DefaultLoadout = new WeaponHash[5]
	{
		WeaponHash.Pistol,
		WeaponHash.SNSPistol,
		WeaponHash.MicroSMG,
		WeaponHash.Bat,
		WeaponHash.Knife
	};

	public static readonly (string code, float x1, float y1, float x2, float y2)[] Overrides = new(string, float, float, float, float)[1] { ("GROVE", -50f, -2050f, 250f, -1850f) };

	public static readonly (string model, string label)[] VehicleCatalog = new(string, string)[36]
	{
		("buccaneer", "Buccaneer"),
		("chino", "Chino"),
		("emperor", "Emperor"),
		("emperor2", "Emperor (rusty)"),
		("baller", "Baller"),
		("baller2", "Baller LE"),
		("faction", "Faction"),
		("peyote", "Peyote"),
		("tornado", "Tornado"),
		("tornado3", "Tornado (rusty)"),
		("manana", "Manana"),
		("voodoo2", "Voodoo (rusty)"),
		("voodoo", "Voodoo"),
		("virgo", "Virgo"),
		("primo", "Primo"),
		("moonbeam", "Moonbeam"),
		("daemon", "Daemon"),
		("hexer", "Hexer"),
		("gburrito", "Gang Burrito"),
		("zombiea", "Zombie Bobber"),
		("fugitive", "Fugitive"),
		("sultan", "Sultan"),
		("asea", "Asea"),
		("washington", "Washington"),
		("bodhi2", "Bodhi"),
		("rebel", "Rebel (rusty)"),
		("rebel2", "Rebel"),
		("sadler", "Sadler"),
		("cavalcade", "Cavalcade"),
		("granger", "Granger"),
		("bfinjection", "BF Injection"),
		("mesa", "Mesa"),
		("sabregt", "Sabre Turbo"),
		("blade", "Blade"),
		("impaler", "Impaler"),
		("dukes", "Dukes")
	};

	public static readonly (string model, string label)[] PedCatalog = new(string, string)[58]
	{
		("g_m_y_famca_01", "Families — Carson"),
		("g_m_y_famdnf_01", "Families — DNF"),
		("g_m_y_famfor_01", "Families — Forum"),
		("g_f_y_families_01", "Families — female"),
		("g_m_y_ballaeast_01", "Ballas — East"),
		("g_m_y_ballaorig_01", "Ballas — Original"),
		("g_m_y_ballasout_01", "Ballas — South"),
		("csb_ballasog", "Ballas — OG"),
		("g_f_y_ballas_01", "Ballas — female"),
		("g_m_y_mexgoon_01", "Vagos — goon 1"),
		("g_m_y_mexgoon_02", "Vagos — goon 2"),
		("g_m_y_mexgoon_03", "Vagos — goon 3"),
		("g_f_y_vagos_01", "Vagos — female"),
		("csb_vagspeak", "Vagos — speaker"),
		("g_m_y_azteca_01", "Aztecas"),
		("g_m_y_mexgang_01", "Mexican gang"),
		("a_m_y_mexthug_01", "Mexican thug"),
		("csb_ramp_mex", "Mexican — rampage"),
		("g_m_m_mexboss_01", "Cartel boss 1"),
		("g_m_m_mexboss_02", "Cartel boss 2"),
		("g_m_y_salvaboss_01", "Marabunta — boss"),
		("g_m_y_salvagoon_01", "Marabunta — goon 1"),
		("g_m_y_salvagoon_02", "Marabunta — goon 2"),
		("g_m_y_salvagoon_03", "Marabunta — goon 3"),
		("g_m_y_lost_01", "Lost MC 1"),
		("g_m_y_lost_02", "Lost MC 2"),
		("g_m_y_lost_03", "Lost MC 3"),
		("g_f_y_lost_01", "Lost MC — female"),
		("ig_terry", "Lost MC — Terry"),
		("ig_clay", "Lost MC — Clay"),
		("g_m_y_korean_01", "Kkangpae 1"),
		("g_m_y_korean_02", "Kkangpae 2"),
		("g_m_y_korlieut_01", "Kkangpae — lieutenant"),
		("g_m_m_korboss_01", "Kkangpae — boss"),
		("g_m_m_armboss_01", "Armenian — boss"),
		("g_m_m_armgoon_01", "Armenian — goon"),
		("g_m_y_armgoon_02", "Armenian — goon 2"),
		("g_m_m_armlieut_01", "Armenian — lieutenant"),
		("g_m_m_chiboss_01", "Triads — boss"),
		("g_m_m_chigoon_01", "Triads — goon 1"),
		("g_m_m_chigoon_02", "Triads — goon 2"),
		("g_m_m_chicold_01", "Triads — enforcer"),
		("g_m_y_pologoon_01", "Polo goon 1"),
		("g_m_y_pologoon_02", "Polo goon 2"),
		("g_m_y_strpunk_01", "Street punk 1"),
		("g_m_y_strpunk_02", "Street punk 2"),
		("a_m_m_hillbilly_01", "Hillbilly 1"),
		("a_m_m_hillbilly_02", "Hillbilly 2"),
		("csb_ramp_hic", "Hillbilly — rampage"),
		("a_m_y_methhead_01", "Methhead"),
		("g_m_m_chemwork_01", "Meth lab worker"),
		("a_m_m_salton_01", "Salton 1"),
		("a_m_m_salton_02", "Salton 2"),
		("a_m_o_acult_01", "Altruist — old 1"),
		("a_m_o_acult_02", "Altruist — old 2"),
		("a_m_y_acult_01", "Altruist — young 1"),
		("a_m_y_acult_02", "Altruist — young 2"),
		("a_m_m_acult_01", "Altruist — adult")
	};

	public static readonly int[] Palette = new int[12]
	{
		2996298, 10174417, 15910161, 2081750, 3106024, 10921638, 14168366, 15759898, 15221651, 8313175,
		9132587, 16777215
	};

	public static List<Gang> DefaultGangs()
	{
		return new List<Gang>
		{
			new Gang
			{
				Id = "families",
				Name = "The Families",
				Color = 2996298,
				HomeZones = { "GROVE", "CHAMH", "STRAW" },
				Vehicles = { "buccaneer", "chino", "emperor" },
				Skins = { "g_m_y_famca_01", "g_m_y_famdnf_01", "g_m_y_famfor_01", "g_f_y_families_01" }
			},
			new Gang
			{
				Id = "ballas",
				Name = "Ballas",
				Color = 10174417,
				HomeZones = { "DAVIS" },
				Vehicles = { "baller", "faction", "peyote" },
				Skins = { "g_m_y_ballaeast_01", "g_m_y_ballaorig_01", "g_m_y_ballasout_01", "g_f_y_ballas_01", "csb_ballasog" }
			},
			new Gang
			{
				Id = "vagos",
				Name = "Los Santos Vagos",
				Color = 15910161,
				HomeZones = { "RANCHO", "CYPRE" },
				Vehicles = { "tornado", "manana", "voodoo2" },
				Skins = { "g_m_y_mexgoon_01", "g_m_y_mexgoon_02", "g_m_y_mexgoon_03", "g_f_y_vagos_01", "csb_vagspeak" }
			},
			new Gang
			{
				Id = "aztecas",
				Name = "Varrios Los Aztecas",
				Color = 2081750,
				HomeZones = { "MURRI" },
				WorldZones = { "HARMO", "RTRAK" },
				Vehicles = { "virgo", "primo", "buccaneer" },
				Skins = { "g_m_y_azteca_01", "g_m_y_mexgang_01", "a_m_y_mexthug_01" }
			},
			new Gang
			{
				Id = "marabunta",
				Name = "Marabunta Grande",
				Color = 3106024,
				HomeZones = { "EBURO" },
				Vehicles = { "tornado3", "emperor2", "voodoo2" },
				Skins = { "g_m_y_salvaboss_01", "g_m_y_salvagoon_01", "g_m_y_salvagoon_02", "g_m_y_salvagoon_03" }
			},
			new Gang
			{
				Id = "lost",
				Name = "The Lost MC",
				Color = 10921638,
				HomeZones = { "EAST_V", "SLAB" },
				WorldZones = { "SANDY", "ALAMO", "DESRT", "GREATC" },
				Vehicles = { "daemon", "hexer", "gburrito" },
				Skins = { "g_m_y_lost_01", "g_m_y_lost_02", "g_m_y_lost_03", "g_f_y_lost_01", "ig_terry", "ig_clay" }
			},
			new Gang
			{
				Id = "kkangpae",
				Name = "Kkangpae",
				Color = 14168366,
				HomeZones = { "KOREAT" },
				Vehicles = { "fugitive", "sultan", "asea" },
				Skins = { "g_m_y_korean_01", "g_m_y_korean_02", "g_m_y_korlieut_01", "g_m_m_korboss_01" }
			},
			new Gang
			{
				Id = "oneil",
				Name = "O'Neil Brothers",
				Color = 9132587,
				WorldZones = { "GRAPES", "PALETO", "PALFOR", "PROCOB", "CMSW" },
				Vehicles = { "bodhi2", "rebel", "sadler" },
				Skins = { "a_m_m_hillbilly_01", "a_m_m_hillbilly_02", "a_m_m_salton_01", "a_m_m_salton_02", "csb_ramp_hic", "a_m_y_methhead_01" }
			},
			new Gang
			{
				Id = "madrazo",
				Name = "Madrazo Cartel",
				Color = 15759898,
				WorldZones = { "TONGVAV", "TONGVAH", "CHU", "BANHAMC", "BHAMCA" },
				Vehicles = { "cavalcade", "granger", "baller2" },
				Skins = { "g_m_m_mexboss_01", "g_m_m_mexboss_02", "g_m_y_mexgang_01", "csb_ramp_mex" }
			},
			new Gang
			{
				Id = "cult",
				Name = "Altruist Cult",
				Color = 15221651,
				WorldZones = { "MTCHIL", "MTGORDO", "MTJOSE", "CCREAK" },
				Vehicles = { "bfinjection", "mesa", "rebel2" },
				Skins = { "a_m_o_acult_01", "a_m_o_acult_02", "a_m_y_acult_01", "a_m_y_acult_02", "a_m_m_acult_01" }
			},
			IslandGangs.CartelDefault(),
			IslandGangs.SmugglersDefault(),
			IslandGangs.PortDefault()
		};
	}

	public static string VehicleLabel(string model)
	{
		(string, string)[] vehicleCatalog = VehicleCatalog;
		for (int i = 0; i < vehicleCatalog.Length; i++)
		{
			(string, string) tuple = vehicleCatalog[i];
			if (tuple.Item1 == model)
			{
				return tuple.Item2;
			}
		}
		return ModelCatalog.VehicleLabel(model);
	}

	public static string LabelOf(string model)
	{
		(string, string)[] pedCatalog = PedCatalog;
		for (int i = 0; i < pedCatalog.Length; i++)
		{
			(string, string) tuple = pedCatalog[i];
			if (tuple.Item1 == model)
			{
				return tuple.Item2;
			}
		}
		return ModelCatalog.PedLabel(model);
	}
}
