using System;
using System.Collections.Generic;
using System.Globalization;
using GTA;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal sealed class GunLocker
{
	internal const uint GroupPistol = 416676503u;

	internal const uint GroupRifle = 970310034u;

	internal const uint GroupShotgun = 860033945u;

	internal const uint GroupSniper = 3082541095u;

	internal const uint GroupMg = 1159398588u;

	internal const uint GroupSmg = 3337201093u;

	private const string Prefix = "gunlocker.";

	private static readonly string[] Titles = new string[8] { "Холодное оружие", "Пистолеты", "Пулемёты", "Винтовки", "Дробовики", "Снайперские винтовки", "Тяжёлое оружие", "Взрывчатка" };

	private static readonly string[] ItemLabel = new string[8] { "VAULT_WMENUI_8", "VAULT_WMENUI_9", "VAULT_WMENUI_3", "VAULT_WMENUI_4", "VAULT_WMENUI_2", "VAULT_WMENUI_5", "VAULT_WMENUI_6", "VAULT_WMENUI_7" };

	private static readonly string[] TitleLabel = new string[8] { "VAULT_WMENUT_9", "VAULT_WMENUT_2", "VAULT_WMENUT_4", "VAULT_WMENUT_5", "VAULT_WMENUT_3", "VAULT_WMENUT_6", "VAULT_WMENUT_7", "VAULT_WMENUT_8" };

	private static readonly string[] DescLabel = new string[8] { "VAULT_MENU_D_8", "VAULT_MENU_D_1", "VAULT_MENU_D_3", "VAULT_MENU_D_4", "VAULT_MENU_D_2", "VAULT_MENU_D_5", "VAULT_MENU_D_6", "VAULT_MENU_D_7" };

	private static readonly uint[][] Groups = new uint[8][]
	{
		new uint[1] { 2685387236u },
		new uint[2] { 416676503u, 690389602u },
		new uint[2] { 3337201093u, 1159398588u },
		new uint[1] { 970310034u },
		new uint[1] { 860033945u },
		new uint[1] { 3082541095u },
		new uint[1] { 2725924767u },
		new uint[1] { 1548507267u }
	};

	private readonly ObjectPool pool;

	private readonly NativeMenu root = new NativeMenu("", L("VAULT_WMENUT_1", "ОРУЖЕЙНЫЙ ШКАФ"));

	private bool controlTaken;

	private readonly List<NativeMenu> subs = new List<NativeMenu>();

	private PlayerState state;

	private Action save;

	internal bool Visible
	{
		get
		{
			if (root.Visible)
			{
				return true;
			}
			foreach (NativeMenu sub in subs)
			{
				if (sub.Visible)
				{
					return true;
				}
			}
			return false;
		}
	}

	private static string L(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	internal static bool[] Shelf(PlayerState s, Ped me)
	{
		bool[] array = new bool[9];
		if (me == null || !me.Exists())
		{
			return array;
		}
		foreach (WeaponHash value in Enum.GetValues(typeof(WeaponHash)))
		{
			uint num = (uint)value;
			if (value != WeaponHash.Unarmed && (Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, me.Handle, num, false) || IsStored(s, value)))
			{
				uint g = (uint)Function.Call<int>(Hash.GET_WEAPONTYPE_GROUP, num);
				ShelfFlags(array, value, g);
			}
		}
		return array;
	}

	internal static void ShelfFlags(bool[] show, WeaponHash w, uint g)
	{
		if (g == 416676503)
		{
			show[0] = true;
		}
		if (g == 970310034)
		{
			show[1] = true;
			show[8] = true;
		}
		if (g == 860033945 || w == WeaponHash.Musket)
		{
			show[2] = true;
		}
		if (w == WeaponHash.MicroSMG)
		{
			show[3] = true;
		}
		if (w == WeaponHash.StickyBomb || w == WeaponHash.ProximityMine)
		{
			show[4] = true;
		}
		if (w == WeaponHash.Grenade || w == WeaponHash.SmokeGrenade)
		{
			show[5] = true;
		}
		if (g == 1159398588)
		{
			show[6] = true;
		}
		if (g == 3082541095u && w != WeaponHash.Musket)
		{
			show[7] = true;
		}
	}

	internal GunLocker(ObjectPool objectPool)
	{
		pool = objectPool;
		pool.Add(root);
		NativeMenu nativeMenu = root;
		EventHandler value = delegate
		{
			GiveControlBack();
		};
		nativeMenu.Closed += value;
	}

	private void TakeControl()
	{
		controlTaken = true;
	}

	private void GiveControlBack()
	{
		controlTaken = false;
	}

	internal void Close()
	{
		root.Visible = false;
		foreach (NativeMenu sub in subs)
		{
			sub.Visible = false;
		}
		GiveControlBack();
	}

	internal static bool IsStored(PlayerState s, WeaponHash w)
	{
		int result;
		if (s != null)
		{
			Dictionary<string, string> data = s.Data;
			uint num = (uint)w;
			result = (data.ContainsKey("gunlocker." + num.ToString(CultureInfo.InvariantCulture)) ? 1 : 0);
		}
		else
		{
			result = 0;
		}
		return (byte)result != 0;
	}

	internal void Open(PlayerState current, Action saveState)
	{
		state = current;
		save = saveState;
		Ped character = Game.Player.Character;
		if (!(character == null) && character.Exists() && !character.IsDead)
		{
			ForgetDuplicates(character);
			Build(character);
			root.Visible = true;
			TakeControl();
		}
	}

	private void ForgetDuplicates(Ped me)
	{
		List<string> list = new List<string>();
		foreach (KeyValuePair<string, string> datum in state.Data)
		{
			if (datum.Key.StartsWith("gunlocker.", StringComparison.Ordinal) && uint.TryParse(datum.Key.Substring("gunlocker.".Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) && Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, me.Handle, result, false))
			{
				list.Add(datum.Key);
			}
		}
		foreach (string item in list)
		{
			state.Data.Remove(item);
		}
		if (list.Count > 0)
		{
			save();
		}
	}

	private void Build(Ped me)
	{
		root.Clear();
		foreach (NativeMenu sub in subs)
		{
			pool.Remove(sub);
		}
		subs.Clear();
		HashSet<uint> hashSet = new HashSet<uint>();
		for (int i = 0; i < Titles.Length; i++)
		{
			NativeMenu nativeMenu = new NativeMenu("", L(TitleLabel[i], Titles[i].ToUpperInvariant()), L(DescLabel[i], ""));
			int num = 0;
			List<WeaponHash> weapons = new List<WeaponHash>();
			List<NativeCheckboxItem> items = new List<NativeCheckboxItem>();
			foreach (WeaponHash value2 in Enum.GetValues(typeof(WeaponHash)))
			{
				uint num2 = (uint)value2;
				if (hashSet.Contains(num2) || value2 == WeaponHash.Unarmed)
				{
					continue;
				}
				uint value = (uint)Function.Call<int>(Hash.GET_WEAPONTYPE_GROUP, num2);
				if (Array.IndexOf(Groups[i], value) < 0)
				{
					continue;
				}
				bool flag = Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, me.Handle, num2, false);
				bool flag2 = IsStored(state, value2);
				if (flag || flag2)
				{
					hashSet.Add(num2);
					string text = Weapon.GetDisplayNameFromHash(value2);
					if (string.IsNullOrEmpty(text) || text == "NULL")
					{
						text = value2.ToString();
					}
					NativeCheckboxItem item = new NativeCheckboxItem(text, L(DescLabel[i], "Отметка — оружие в колесе выбора; без отметки — хранится в шкафу."), flag);
					WeaponHash weapon = value2;
					item.CheckboxChanged += delegate
					{
						Toggle(item, weapon);
					};
					weapons.Add(value2);
					items.Add(item);
					num++;
				}
			}
			if (num == 0)
			{
				continue;
			}
			int category = i;
			bool flag3 = state.Data.ContainsKey(AllKey(i));
			NativeListItem<string> all = new NativeListItem<string>(L(TitleLabel[i], Titles[i]), L(DescLabel[i], ""), L("VAULT_SHOW_ALL", "Своя раскладка"), L("VAULT_HIDE_ALL", "Скрыть всё"));
			all.SelectedIndex = (flag3 ? 1 : 0);
			all.ItemChanged += delegate
			{
				HideAll(category, all.SelectedIndex == 1, weapons, items);
			};
			nativeMenu.Add(all);
			foreach (NativeCheckboxItem item2 in items)
			{
				item2.Enabled = !flag3;
				nativeMenu.Add(item2);
			}
			pool.Add(nativeMenu);
			subs.Add(nativeMenu);
			NativeSubmenuItem nativeSubmenuItem = root.AddSubMenu(nativeMenu);
			nativeSubmenuItem.Title = L(ItemLabel[i], Titles[i]);
			nativeSubmenuItem.Description = L(DescLabel[i], "");
		}
		if (subs.Count == 0)
		{
			NativeItem nativeItem = new NativeItem(L("DFLT_MNU_OPT", "Выход"), L("VAULT_MENU_D_9", "У вас нет оружия."));
			nativeItem.Activated += delegate
			{
				Close();
			};
			root.Add(nativeItem);
		}
	}

	private static string AllKey(int c)
	{
		return "gunlocker.all." + c.ToString(CultureInfo.InvariantCulture);
	}

	private void HideAll(int c, bool hide, List<WeaponHash> weapons, List<NativeCheckboxItem> items)
	{
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists() || character.IsDead)
		{
			return;
		}
		try
		{
			if (hide)
			{
				List<string> list = new List<string>();
				foreach (WeaponHash weapon in weapons)
				{
					if (Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, character.Handle, (uint)weapon, false))
					{
						Store(character, weapon);
						uint num = (uint)weapon;
						list.Add(num.ToString(CultureInfo.InvariantCulture));
					}
				}
				state.Data[AllKey(c)] = string.Join(",", list.ToArray());
			}
			else
			{
				if (state.Data.TryGetValue(AllKey(c), out var value))
				{
					string[] array = value.Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries);
					foreach (string s in array)
					{
						if (uint.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
						{
							Take(character, (WeaponHash)result);
						}
					}
				}
				state.Data.Remove(AllKey(c));
			}
			save();
		}
		catch (Exception ex)
		{
			GssiLog.Write("gun locker hide all: " + ex.Message);
			Notification.PostTicker("~r~Оружейный шкаф:~s~ " + ex.Message, isImportant: true);
		}
		for (int j = 0; j < items.Count; j++)
		{
			items[j].Checked = Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, character.Handle, (uint)weapons[j], false);
			items[j].Enabled = !hide;
		}
	}

	private void Toggle(NativeCheckboxItem item, WeaponHash w)
	{
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists() || character.IsDead)
		{
			return;
		}
		try
		{
			if (item.Checked)
			{
				Take(character, w);
			}
			else
			{
				Store(character, w);
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("gun locker: " + ex.Message);
			Notification.PostTicker("~r~Оружейный шкаф:~s~ " + ex.Message, isImportant: true);
		}
		item.Checked = Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, character.Handle, (uint)w, false);
	}

	private void Store(Ped me, WeaponHash w)
	{
		uint num = (uint)w;
		if (!Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, me.Handle, num, false))
		{
			return;
		}
		int num2 = Function.Call<int>(Hash.GET_AMMO_IN_PED_WEAPON, me.Handle, num);
		int num3 = Function.Call<int>(Hash.GET_PED_WEAPON_TINT_INDEX, me.Handle, num);
		List<string> list = new List<string>();
		foreach (WeaponComponentHash value in Enum.GetValues(typeof(WeaponComponentHash)))
		{
			uint num4 = (uint)value;
			if (num4 != 0 && num4 != uint.MaxValue && Function.Call<bool>(Hash.DOES_WEAPON_TAKE_WEAPON_COMPONENT, num, num4) && Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON_COMPONENT, me.Handle, num, num4))
			{
				list.Add(num4.ToString(CultureInfo.InvariantCulture));
			}
		}
		string key = "gunlocker." + num.ToString(CultureInfo.InvariantCulture);
		state.Data[key] = num2.ToString(CultureInfo.InvariantCulture) + "|" + num3.ToString(CultureInfo.InvariantCulture) + "|" + string.Join(",", list.ToArray());
		try
		{
			save();
		}
		catch
		{
			state.Data.Remove(key);
			throw;
		}
		if (me.Weapons.Current.Hash == w)
		{
			me.Weapons.Select(WeaponHash.Unarmed, equipNow: true);
		}
		Function.Call(Hash.REMOVE_WEAPON_FROM_PED, me.Handle, num);
	}

	private void Take(Ped me, WeaponHash w)
	{
		uint num = (uint)w;
		string key = "gunlocker." + num.ToString(CultureInfo.InvariantCulture);
		if (!state.Data.TryGetValue(key, out var value))
		{
			return;
		}
		string[] array = value.Split('|');
		int result = 0;
		int result2 = 0;
		if (array.Length > 0)
		{
			int.TryParse(array[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out result);
		}
		if (array.Length > 1)
		{
			int.TryParse(array[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out result2);
		}
		Function.Call(Hash.GIVE_WEAPON_TO_PED, me.Handle, num, Math.Max(0, result), false, false);
		if (array.Length > 2 && array[2].Length > 0)
		{
			string[] array2 = array[2].Split(',');
			foreach (string s in array2)
			{
				if (uint.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result3))
				{
					Function.Call(Hash.GIVE_WEAPON_COMPONENT_TO_PED, me.Handle, num, result3);
				}
			}
		}
		if (result2 >= 0)
		{
			Function.Call(Hash.SET_PED_WEAPON_TINT_INDEX, me.Handle, num, result2);
		}
		Function.Call(Hash.SET_PED_AMMO, me.Handle, num, Math.Max(0, result), false);
		state.Data.Remove(key);
		try
		{
			save();
		}
		catch
		{
			state.Data[key] = value;
			throw;
		}
	}
}
