using System;
using System.Collections.Generic;
using GTA.Native;

namespace GssiLife;

internal static class McFactoryInterior
{
	private static int dryerStep;

	private static readonly string[][] Names = new string[5][]
	{
		new string[6] { "meth_lab_security_high", "meth_lab_empty", "meth_lab_basic", "meth_lab_upgrade", "meth_lab_setup", "meth_lab_production" },
		new string[16]
		{
			"equipment_basic", "equipment_upgrade", "security_low", "security_high", "set_up", "production_basic", "production_upgrade", "table_equipment", "table_equipment_upgrade", "coke_press_basic",
			"coke_press_upgrade", "coke_cut_01", "coke_cut_02", "coke_cut_03", "coke_cut_04", "coke_cut_05"
		},
		new string[4] { "weed_standard_equip", "weed_upgrade_equip", "weed_low_security", "weed_security_upgrade" },
		new string[25]
		{
			"counterfeit_standard_equip_no_prod", "counterfeit_upgrade_equip_no_prod", "counterfeit_standard_equip", "counterfeit_upgrade_equip", "counterfeit_low_security", "counterfeit_security", "money_cutter", "special_chairs", "counterfeit_setup", "counterfeit_cashpile20a",
			"counterfeit_cashpile20b", "counterfeit_cashpile20c", "counterfeit_cashpile20d", "dryera_on", "dryera_off", "dryera_open", "dryerb_on", "dryerb_off", "dryerb_open", "dryerc_on",
			"dryerc_off", "dryerc_open", "dryerd_on", "dryerd_off", "dryerd_open"
		},
		new string[16]
		{
			"interior_basic", "interior_upgrade", "security_low", "security_high", "equipment_basic", "equipment_upgrade", "set_up", "production", "clutter", "Chair01",
			"Chair02", "Chair03", "Chair04", "Chair05", "Chair06", "Chair07"
		}
	};

	private static bool Equipment(BusinessState b)
	{
		return b.EquipmentLevel > 0;
	}

	private static bool Staff(BusinessState b)
	{
		return b.Staff > 0;
	}

	private static bool Security(BusinessState b)
	{
		return b.SecurityLevel > 0;
	}

	private static bool NoSupplies(BusinessState b)
	{
		return b.Supplies <= 0;
	}

	private static bool Full(int type, BusinessState b)
	{
		return b.Stock >= McProduction.Table[type].Capacity;
	}

	internal static void NewVisit()
	{
		dryerStep = (dryerStep + 1) % 4;
	}

	internal static void Apply(int factoryType, int interior, BusinessState business)
	{
		if (interior != 0)
		{

			Dictionary<string, bool> want = new Dictionary<string, bool>();
			Visit(factoryType, business, delegate(string name, bool enabled)
			{
				want[name] = enabled;
			});
			bool changed = false;
			foreach (KeyValuePair<string, bool> kv in want)
			{
				bool active = Function.Call<bool>(Hash.IS_INTERIOR_ENTITY_SET_ACTIVE, interior, kv.Key);
				if (active != kv.Value)
				{
					Function.Call(kv.Value ? Hash.ACTIVATE_INTERIOR_ENTITY_SET : Hash.DEACTIVATE_INTERIOR_ENTITY_SET, interior, kv.Key);
					changed = true;
				}
			}
			if (changed)
			{
				BusinessKit.RefreshIfLoaded(interior, "mc factory");
			}
		}
	}

	internal static void Visit(int factoryType, BusinessState b, Action<string, bool> visit)
	{
		if (factoryType < 0 || factoryType >= Names.Length)
		{
			throw new ArgumentOutOfRangeException("factoryType");
		}
		Dictionary<string, bool> on = new Dictionary<string, bool>();
		string[] array = Names[factoryType];
		foreach (string key in array)
		{
			on[key] = false;
		}
		Action<string> action = delegate(string n)
		{
			if (!string.IsNullOrEmpty(n))
			{
				on[n] = true;
			}
		};
		Action<string> action2 = delegate(string n)
		{
			if (!string.IsNullOrEmpty(n))
			{
				on[n] = false;
			}
		};
		int num = (b.Active ? 2 : 0);
		bool flag = Equipment(b);
		bool flag2 = Staff(b);
		bool flag3 = Security(b);
		bool flag4 = b.Active && McWorkers.IsWorking(factoryType, b);
		for (int j = 0; j <= num; j++)
		{
			switch (factoryType)
			{
			case 0:
				switch (j)
				{
				case 0:
					if (flag3)
					{
						action("meth_lab_security_high");
					}
					action("meth_lab_empty");
					break;
				case 1:
					action(flag ? "meth_lab_upgrade" : "meth_lab_basic");
					action("meth_lab_setup");
					action2("meth_lab_empty");
					break;
				default:
					action("meth_lab_production");
					break;
				}
				break;
			case 1:
				switch (j)
				{
				case 0:
					action(flag ? "equipment_upgrade" : "equipment_basic");
					action(flag3 ? "security_high" : "security_low");
					break;
				case 1:
					action("set_up");
					break;
				default:
					if (NoSupplies(b) || Full(1, b))
					{
						action(flag ? "coke_press_upgrade" : "coke_press_basic");
					}
					action(flag ? "production_upgrade" : "production_basic");
					action("table_equipment");
					if (flag)
					{
						action("table_equipment_upgrade");
					}
					action("coke_cut_01");
					action("coke_cut_02");
					action("coke_cut_03");
					if (flag && flag2)
					{
						action("coke_cut_04");
						action("coke_cut_05");
					}
					break;
				}
				break;
			case 3:
				switch (j)
				{
				case 0:
					action((!flag4) ? (flag ? "counterfeit_upgrade_equip_no_prod" : "counterfeit_standard_equip_no_prod") : (flag ? "counterfeit_upgrade_equip" : "counterfeit_standard_equip"));
					action(flag3 ? "counterfeit_security" : "counterfeit_low_security");
					action("money_cutter");
					action("special_chairs");
					break;
				case 1:
					if (flag4)
					{
						action2("counterfeit_standard_equip_no_prod");
						action2("counterfeit_upgrade_equip_no_prod");
						action(flag ? "counterfeit_upgrade_equip" : "counterfeit_standard_equip");
					}
					else
					{
						action2("counterfeit_standard_equip");
						action2("counterfeit_upgrade_equip");
						action(flag ? "counterfeit_upgrade_equip_no_prod" : "counterfeit_standard_equip_no_prod");
					}
					action("counterfeit_setup");
					break;
				default:
					action("counterfeit_cashpile20a");
					action("counterfeit_cashpile20b");
					action("counterfeit_cashpile20c");
					action("counterfeit_cashpile20d");
					action2("money_cutter");
					if (NoSupplies(b) || Full(3, b))
					{
						action("special_chairs");
					}
					else
					{
						action2("special_chairs");
					}
					break;
				}
				break;
			case 4:
				switch (j)
				{
				case 0:
				{
					action(flag ? "interior_upgrade" : "interior_basic");
					action(flag3 ? "security_high" : "security_low");
					for (int k = 1; k <= 7; k++)
					{
						action("Chair0" + k);
					}
					break;
				}
				case 1:
					action(flag ? "equipment_upgrade" : "equipment_basic");
					action("set_up");
					break;
				default:
					action("production");
					if (!flag)
					{
						action("clutter");
					}
					if (!NoSupplies(b) && !Full(4, b))
					{
						action2("Chair01");
						action2("Chair02");
						action2("Chair03");
						action2("Chair06");
						if (flag2)
						{
							action2("Chair05");
							action2("Chair04");
							action2("Chair07");
						}
					}
					break;
				}
				break;
			case 2:
				if (j == 0)
				{
					action(flag ? "weed_upgrade_equip" : "weed_standard_equip");
					if (flag3)
					{
						action("weed_security_upgrade");
						break;
					}
					action("weed_low_security");
					action2("weed_security_upgrade");
				}
				break;
			}
		}
		switch (factoryType)
		{
		case 0:
			if (NoSupplies(b))
			{
				action2("meth_lab_production");
			}
			break;
		case 1:
			if (NoSupplies(b))
			{
				action2("coke_cut_01");
				action2("coke_cut_02");
				action2("coke_cut_03");
				action2("coke_cut_04");
				action2("coke_cut_05");
			}
			break;
		case 3:
			if (NoSupplies(b))
			{
				action2("counterfeit_cashpile20a");
				action2("counterfeit_cashpile20b");
				action2("counterfeit_cashpile20c");
				action2("counterfeit_cashpile20d");
			}
			if (Full(3, b))
			{
				action(flag ? "counterfeit_upgrade_equip_no_prod" : "counterfeit_standard_equip_no_prod");
				action2("counterfeit_cashpile20a");
				action2("counterfeit_cashpile20b");
				action2("counterfeit_cashpile20c");
				action2("counterfeit_cashpile20d");
				action2("counterfeit_standard_equip");
				action2("counterfeit_upgrade_equip");
			}
			Dryers(on, flag4, flag);
			break;
		case 4:
			if (NoSupplies(b))
			{
				action2("production");
			}
			break;
		}
		foreach (KeyValuePair<string, bool> item in on)
		{
			visit(item.Key, item.Value);
		}
		if (factoryType == 2)
		{
			Weed(b, visit);
		}
	}

	private static void Dryers(Dictionary<string, bool> on, bool producing, bool equip)
	{
		string[] array = new string[4] { "a", "b", "c", "d" };
		foreach (string text in array)
		{
			string[] array2 = new string[3] { "on", "off", "open" };
			foreach (string text2 in array2)
			{
				on["dryer" + text + "_" + text2] = false;
			}
		}
		Action<string, string> action = delegate(string d, string st)
		{
			on["dryer" + d + "_" + st] = true;
		};
		if (!producing)
		{
			action("a", "off");
			action("b", "off");
			if (equip)
			{
				action("c", "off");
				action("d", "off");
			}
			return;
		}
		switch (dryerStep)
		{
		case 0:
			action("a", "open");
			action("b", "on");
			if (equip)
			{
				action("c", "on");
				action("d", "on");
			}
			break;
		case 1:
			action("a", "on");
			action("b", "open");
			if (equip)
			{
				action("c", "on");
				action("d", "on");
			}
			break;
		case 2:
			action("a", "on");
			action("b", "on");
			if (equip)
			{
				action("c", "open");
				action("d", "on");
			}
			break;
		default:
			action("a", "on");
			action("b", "on");
			if (equip)
			{
				action("c", "on");
				action("d", "open");
			}
			break;
		}
	}

	private static void Weed(BusinessState b, Action<string, bool> visit)
	{
		Dictionary<string, bool> on = new Dictionary<string, bool>();
		string text = "abcdefghi";
		foreach (char c in text)
		{
			on["weed_hose" + c] = false;
			for (int j = 1; j <= 3; j++)
			{
				on["weed_growth" + c + "_stage" + j] = false;
			}
			on["light_growth" + c + "_stage23_standard"] = false;
			on["light_growth" + c + "_stage23_upgrade"] = false;
		}
		on["weed_set_up"] = false;
		on["weed_drying"] = false;
		on["weed_chairs"] = true;
		int num = McWorkers.Stage(2, b);
		Action<string, int, int> action = delegate(string rows, int from, int to)
		{
			foreach (char c2 in rows)
			{
				if (from > 0)
				{
					on["weed_growth" + c2 + "_stage" + from] = false;
				}
				on["weed_growth" + c2 + "_stage" + to] = true;
			}
		};
		for (int k = 1; k <= num; k++)
		{
			switch (k)
			{
			case 1:
				on["weed_set_up"] = true;
				break;
			case 2:
				text = "abcdefghi";
				foreach (char c in text)
				{
					on["weed_hose" + c] = true;
					on["light_growth" + c + "_stage23_" + (Equipment(b) ? "upgrade" : "standard")] = true;
				}
				action("abcdefghi", 0, 1);
				break;
			case 3:
				action("adg", 1, 2);
				break;
			case 4:
				action("beh", 1, 2);
				break;
			case 5:
				action("cfi", 1, 2);
				break;
			case 6:
				action("adg", 2, 3);
				break;
			case 7:
				action("beh", 2, 3);
				break;
			case 8:
				action("cfi", 2, 3);
				break;
			case 9:
				if (McWorkers.IsWorking(2, b))
				{
					on["weed_chairs"] = false;
				}
				action("ahi", 3, 2);
				on["weed_drying"] = true;
				break;
			case 10:
				action("gef", 3, 2);
				break;
			case 11:
				action("bcd", 3, 2);
				action("ahi", 2, 3);
				break;
			case 12:
				action("efg", 2, 3);
				break;
			case 13:
				action("bcd", 2, 3);
				break;
			}
		}
		foreach (KeyValuePair<string, bool> item in on)
		{
			visit(item.Key, item.Value);
		}
	}
}
