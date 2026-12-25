using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal sealed class MocWeaponWorkshop
{
	private sealed class AmmoOption
	{
		internal string Name;

		internal int Research;

		internal WeaponComponentHash Component;

		internal int Price;
	}

	private sealed class PartOption
	{
		internal string Name;

		internal string Group;

		internal int Research;

		internal int Price;

		internal WeaponComponentHash Component;
	}

	private readonly NativeMenu menu = new NativeMenu("Мобильный командный центр", "Оружейная мастерская Mk II");

	private PlayerState state;

	private Action save;

	private WeaponHash selected;

	internal bool Visible => menu.Visible;

	internal MocWeaponWorkshop(ObjectPool pool)
	{
		pool.Add(menu);
	}

	internal void Close()
	{
		menu.Visible = false;
	}

	internal void Open(PlayerState current, Action saveState)
	{
		state = current;
		save = saveState;
		Ped character = Game.Player.Character;
		if (!(character == null) && character.Exists() && !character.IsDead)
		{
			RestoreConversions(character);
			RestoreParts(character);
			selected = character.Weapons.Current.Hash;
			Build(character);
			menu.Visible = true;
		}
	}

	private void Build(Ped ped)
	{
		menu.Clear();
		string text = DisplayName(selected);
		List<AmmoOption> list = Options(selected);
		if (list.Count == 0)
		{
			WeaponHash mk2 = Mk2For(selected);
			if (mk2 != 0 && ped.Weapons.HasWeapon(selected) && !ped.Weapons.HasWeapon(mk2))
			{
				int price = ConversionPrice(selected);
				NativeItem nativeItem = new NativeItem("Модифицировать до Mk II — $" + price.ToString("N0"), "Заменить " + DisplayName(selected) + " на " + DisplayName(mk2) + ". Боезапас сохранится.");
				nativeItem.Activated += delegate
				{
					ConvertToMk2(ped, selected, mk2, price);
				};
				menu.Add(nativeItem);
			}
			else
			{
				menu.Add(new NativeItem("Возьмите совместимое оружие в руки", "Можно модифицировать обычное оружие до Mk II или настроить уже имеющееся Mk II.")
				{
					Enabled = false
				});
			}
			AddOwnedConversions(ped);
			AddResearchSummary();
			return;
		}
		menu.Add(new NativeItem("Оружие: " + text, "Установленный специальный магазин заменяется выбранным.")
		{
			Enabled = false
		});
		for (int i = 0; i < list.Count; i++)
		{
			AmmoOption ammoOption = list[i];
			bool flag = BunkerCore.IsUnlocked(state, ammoOption.Research);
			bool flag2 = Has(ped, selected, ammoOption.Component);
			string title = (flag2 ? "[установлено] " : "") + ammoOption.Name;
			string description = (flag ? ("$" + ammoOption.Price.ToString("N0")) : ("Заблокировано: " + BunkerCatalog.Research[ammoOption.Research]));
			NativeItem nativeItem2 = new NativeItem(title, description);
			nativeItem2.Enabled = flag && !flag2;
			AmmoOption chosen = ammoOption;
			nativeItem2.Activated += delegate
			{
				Install(ped, chosen);
			};
			menu.Add(nativeItem2);
		}
		NativeItem nativeItem3 = new NativeItem("Стандартные боеприпасы", "Снять специальный магазин бесплатно");
		nativeItem3.Activated += delegate
		{
			RemoveSpecial(ped);
			Build(ped);
		};
		menu.Add(nativeItem3);
		AddResearchParts(ped);
	}

	private void AddResearchParts(Ped ped)
	{
		List<PartOption> list = ResearchParts(selected);
		if (list.Count == 0)
		{
			return;
		}
		menu.Add(new NativeItem("Исследуемые компоненты", "Результаты исследований бункера")
		{
			Enabled = false
		});
		for (int i = 0; i < list.Count; i++)
		{
			PartOption partOption = list[i];
			bool flag = BunkerCore.IsUnlocked(state, partOption.Research);
			bool flag2 = Has(ped, selected, partOption.Component);
			NativeItem nativeItem = new NativeItem((flag2 ? "[установлено] " : "") + partOption.Name, flag ? ("$" + partOption.Price.ToString("N0")) : ("Заблокировано: " + BunkerCatalog.Research[partOption.Research]));
			nativeItem.Enabled = flag && !flag2;
			PartOption chosen = partOption;
			nativeItem.Activated += delegate
			{
				InstallPart(ped, chosen);
			};
			menu.Add(nativeItem);
		}
	}

	private void InstallPart(Ped ped, PartOption part)
	{
		if (!BunkerCore.IsUnlocked(state, part.Research))
		{
			return;
		}
		if (state.Bank < part.Price)
		{
			Notification.PostTicker("~r~Не хватает денег.~s~ Нужно $" + part.Price.ToString("N0") + ".", isImportant: true);
			return;
		}
		List<WeaponComponentHash> active = ActiveComponents(ped, selected);
		List<PartOption> list = ResearchParts(selected);
		List<uint> list2 = new List<uint>();
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i].Group == part.Group)
			{
				list2.Add((uint)list[i].Component);
			}
		}
		try
		{
			Function.Call(Hash.GIVE_WEAPON_COMPONENT_TO_PED, ped.Handle, (uint)selected, (uint)part.Component);
			if (!Has(ped, selected, part.Component))
			{
				throw new InvalidOperationException("Компонент не поддерживается этим оружием.");
			}
			MocCore.PurchaseWeaponPart(state, (uint)selected, (uint)part.Component, list2.ToArray(), part.Price, save);
			Notification.PostTicker("~g~MOC:~s~ установлено — " + part.Name + ".", isImportant: true);
		}
		catch (Exception ex)
		{
			RestoreComponentSet(ped, selected, active);
			Notification.PostTicker("~r~Компонент не установлен:~s~ " + ex.Message, isImportant: true);
		}
		Build(ped);
	}

	private void RestoreParts(Ped ped)
	{
		WeaponHash[] array = new WeaponHash[12]
		{
			WeaponHash.PistolMk2,
			WeaponHash.SMGMk2,
			WeaponHash.HeavySniperMk2,
			WeaponHash.CombatMGMk2,
			WeaponHash.AssaultrifleMk2,
			WeaponHash.CarbineRifleMk2,
			WeaponHash.BullpupRifleMk2,
			WeaponHash.MarksmanRifleMk2,
			WeaponHash.PumpShotgunMk2,
			WeaponHash.RevolverMk2,
			WeaponHash.SNSPistolMk2,
			WeaponHash.SpecialCarbineMk2
		};
		for (int i = 0; i < array.Length; i++)
		{
			if (ped.Weapons.HasWeapon(array[i]))
			{
				List<uint> list = MocCore.WeaponParts(state, (uint)array[i]);
				for (int j = 0; j < list.Count; j++)
				{
					Function.Call(Hash.GIVE_WEAPON_COMPONENT_TO_PED, ped.Handle, (uint)array[i], list[j]);
				}
			}
		}
	}

	private static List<WeaponComponentHash> ActiveComponents(Ped ped, WeaponHash weapon)
	{
		List<WeaponComponentHash> list = new List<WeaponComponentHash>();
		Array values = Enum.GetValues(typeof(WeaponComponentHash));
		for (int i = 0; i < values.Length; i++)
		{
			WeaponComponentHash weaponComponentHash = (WeaponComponentHash)values.GetValue(i);
			if (Function.Call<bool>(Hash.DOES_WEAPON_TAKE_WEAPON_COMPONENT, (uint)weapon, (uint)weaponComponentHash) && Has(ped, weapon, weaponComponentHash))
			{
				list.Add(weaponComponentHash);
			}
		}
		return list;
	}

	private static void RestoreComponentSet(Ped ped, WeaponHash weapon, List<WeaponComponentHash> active)
	{
		Array values = Enum.GetValues(typeof(WeaponComponentHash));
		for (int i = 0; i < values.Length; i++)
		{
			WeaponComponentHash weaponComponentHash = (WeaponComponentHash)values.GetValue(i);
			if (Function.Call<bool>(Hash.DOES_WEAPON_TAKE_WEAPON_COMPONENT, (uint)weapon, (uint)weaponComponentHash))
			{
				Function.Call(active.Contains(weaponComponentHash) ? Hash.GIVE_WEAPON_COMPONENT_TO_PED : Hash.REMOVE_WEAPON_COMPONENT_FROM_PED, ped.Handle, (uint)weapon, (uint)weaponComponentHash);
			}
		}
	}

	private static PartOption P(string name, string group, int research, WeaponComponentHash component, int price)
	{
		PartOption partOption = new PartOption();
		partOption.Name = name;
		partOption.Group = group;
		partOption.Research = research;
		partOption.Component = component;
		partOption.Price = price;
		return partOption;
	}

	private static List<PartOption> ResearchParts(WeaponHash weapon)
	{
		List<PartOption> list = new List<PartOption>();
		switch (weapon)
		{
		case WeaponHash.PistolMk2:
			list.Add(P("Установленный прицел", "scope", 30, WeaponComponentHash.AtPiRail, 16000));
			list.Add(P("Компенсатор", "muzzle", 31, WeaponComponentHash.AtPiComp, 21000));
			break;
		case WeaponHash.SMGMk2:
			list.Add(P("Голографический прицел", "scope", 32, WeaponComponentHash.AtSightsSMG, 38000));
			list.Add(P("Тяжёлый ствол", "barrel", 33, WeaponComponentHash.AtSbBarrel02, 49000));
			break;
		case WeaponHash.HeavySniperMk2:
			list.Add(P("Прицел ночного видения", "scope", 34, WeaponComponentHash.AtScopeNV, 45000));
			list.Add(P("Тепловизионный прицел", "scope", 35, WeaponComponentHash.AtScopeThermal, 69000));
			list.Add(P("Тяжёлый ствол", "barrel", 36, WeaponComponentHash.AtSrBarrel02, 69000));
			break;
		case WeaponHash.CombatMGMk2:
			list.Add(P("Голографический прицел", "scope", 37, WeaponComponentHash.AtSights, 19000));
			list.Add(P("Тяжёлый ствол", "barrel", 38, WeaponComponentHash.AtMGBarrel02, 49000));
			break;
		case WeaponHash.AssaultrifleMk2:
			list.Add(P("Голографический прицел", "scope", 39, WeaponComponentHash.AtSights, 19000));
			list.Add(P("Тяжёлый ствол", "barrel", 40, WeaponComponentHash.AtArBarrel02, 49000));
			break;
		case WeaponHash.CarbineRifleMk2:
			list.Add(P("Голографический прицел", "scope", 41, WeaponComponentHash.AtSights, 19000));
			list.Add(P("Тяжёлый ствол", "barrel", 42, WeaponComponentHash.AtCrBarrel02, 49000));
			break;
		}
		string text = CamoPrefix(weapon);
		if (text != null)
		{
			string[] array = new string[8] { "Камуфляж «Мазки»", "Камуфляж «Череп»", "Ливрея Sessanta Nove", "Ливрея Perseus", "Леопардовая ливрея", "Ливрея «Зебра»", "Геометрическая ливрея", "Ливрея Boom!" };
			string[] array2 = new string[8] { "02", "04", "05", "06", "07", "08", "09", "10" };
			for (int i = 0; i < array.Length; i++)
			{
				WeaponComponentHash component = (WeaponComponentHash)Enum.Parse(typeof(WeaponComponentHash), text + array2[i]);
				list.Add(P(array[i], "camo", 43 + i, component, 10000));
			}
		}
		return list;
	}

	private static string CamoPrefix(WeaponHash weapon)
	{
		return weapon switch
		{
			WeaponHash.PistolMk2 => "PistolMk2Camo",
			WeaponHash.SMGMk2 => "SMGMk2Camo",
			WeaponHash.AssaultrifleMk2 => "AssaultRifleMk2Camo",
			WeaponHash.CarbineRifleMk2 => "CarbineRifleMk2Camo",
			WeaponHash.CombatMGMk2 => "CombatMGMk2Camo",
			WeaponHash.HeavySniperMk2 => "HeavySniperMk2Camo",
			WeaponHash.BullpupRifleMk2 => "BullpupRifleMk2Camo",
			WeaponHash.MarksmanRifleMk2 => "MarksmanRifleMk2Camo",
			WeaponHash.PumpShotgunMk2 => "PumpShotgunMk2Camo",
			WeaponHash.RevolverMk2 => "RevolverMk2Camo",
			WeaponHash.SNSPistolMk2 => "SNSPistolMk2Camo",
			WeaponHash.SpecialCarbineMk2 => "SpecialCarbineMk2Camo",
			_ => null,
		};
	}

	private void AddOwnedConversions(Ped ped)
	{
		WeaponHash[] array = BaseWeapons();
		bool flag = false;
		foreach (WeaponHash weaponHash in array)
		{
			WeaponHash weaponHash2 = Mk2For(weaponHash);
			if (weaponHash != selected && ped.Weapons.HasWeapon(weaponHash) && !ped.Weapons.HasWeapon(weaponHash2))
			{
				if (!flag)
				{
					menu.Add(new NativeItem("Другое оружие для модификации", "Купленное Франклином оружие")
					{
						Enabled = false
					});
					flag = true;
				}
				int num = ConversionPrice(weaponHash);
				NativeItem nativeItem = new NativeItem(DisplayName(weaponHash) + " → " + DisplayName(weaponHash2), "$" + num.ToString("N0"));
				WeaponHash from = weaponHash;
				WeaponHash to = weaponHash2;
				int cost = num;
				nativeItem.Activated += delegate
				{
					ConvertToMk2(ped, from, to, cost);
				};
				menu.Add(nativeItem);
			}
		}
	}

	private void ConvertToMk2(Ped ped, WeaponHash original, WeaponHash mk2, int price)
	{
		if (!ped.Weapons.HasWeapon(original) || ped.Weapons.HasWeapon(mk2))
		{
			Build(ped);
			return;
		}
		if (state.Bank < price)
		{
			Notification.PostTicker("~r~Не хватает денег.~s~ Нужно $" + price.ToString("N0") + ".", isImportant: true);
			return;
		}
		int val = Function.Call<int>(Hash.GET_AMMO_IN_PED_WEAPON, ped.Handle, (uint)original);
		int index = ConversionIndex(original);
		try
		{
			Function.Call(Hash.REMOVE_WEAPON_FROM_PED, ped.Handle, (uint)original);
			Function.Call(Hash.GIVE_WEAPON_TO_PED, ped.Handle, (uint)mk2, Math.Max(1, val), false, true);
			if (!ped.Weapons.HasWeapon(mk2))
			{
				throw new InvalidOperationException("Игра не выдала оружие Mk II.");
			}
			MocCore.PurchaseMk2(state, index, price, save);
			selected = mk2;
			Notification.PostTicker("~g~MOC:~s~ оружие модифицировано до Mk II.", isImportant: true);
		}
		catch (Exception ex)
		{
			Function.Call(Hash.REMOVE_WEAPON_FROM_PED, ped.Handle, (uint)mk2);
			Function.Call(Hash.GIVE_WEAPON_TO_PED, ped.Handle, (uint)original, Math.Max(1, val), false, true);
			selected = original;
			Notification.PostTicker("~r~Модификация отменена:~s~ " + ex.Message, isImportant: true);
		}
		Build(ped);
	}

	private void RestoreConversions(Ped ped)
	{
		WeaponHash[] array = BaseWeapons();
		for (int i = 0; i < array.Length; i++)
		{
			if (!MocCore.Mk2Owned(state, i))
			{
				continue;
			}
			WeaponHash weaponHash = array[i];
			WeaponHash weaponHash2 = Mk2For(weaponHash);
			if (!ped.Weapons.HasWeapon(weaponHash2) && !GunLocker.IsStored(state, weaponHash2))
			{
				int val = (ped.Weapons.HasWeapon(weaponHash) ? Function.Call<int>(Hash.GET_AMMO_IN_PED_WEAPON, ped.Handle, (uint)weaponHash) : 60);
				if (ped.Weapons.HasWeapon(weaponHash))
				{
					Function.Call(Hash.REMOVE_WEAPON_FROM_PED, ped.Handle, (uint)weaponHash);
				}
				Function.Call(Hash.GIVE_WEAPON_TO_PED, ped.Handle, (uint)weaponHash2, Math.Max(1, val), false, false);
			}
		}
	}

	private static WeaponHash[] BaseWeapons()
	{
		return new WeaponHash[12]
		{
			WeaponHash.Pistol,
			WeaponHash.SMG,
			WeaponHash.AssaultRifle,
			WeaponHash.CarbineRifle,
			WeaponHash.CombatMG,
			WeaponHash.HeavySniper,
			WeaponHash.BullpupRifle,
			WeaponHash.MarksmanRifle,
			WeaponHash.PumpShotgun,
			WeaponHash.Revolver,
			WeaponHash.SNSPistol,
			WeaponHash.SpecialCarbine
		};
	}

	internal static WeaponHash Mk2For(WeaponHash original)
	{
		return original switch
		{
			WeaponHash.Pistol => WeaponHash.PistolMk2,
			WeaponHash.SMG => WeaponHash.SMGMk2,
			WeaponHash.AssaultRifle => WeaponHash.AssaultrifleMk2,
			WeaponHash.CarbineRifle => WeaponHash.CarbineRifleMk2,
			WeaponHash.CombatMG => WeaponHash.CombatMGMk2,
			WeaponHash.HeavySniper => WeaponHash.HeavySniperMk2,
			WeaponHash.BullpupRifle => WeaponHash.BullpupRifleMk2,
			WeaponHash.MarksmanRifle => WeaponHash.MarksmanRifleMk2,
			WeaponHash.PumpShotgun => WeaponHash.PumpShotgunMk2,
			WeaponHash.Revolver => WeaponHash.RevolverMk2,
			WeaponHash.SNSPistol => WeaponHash.SNSPistolMk2,
			WeaponHash.SpecialCarbine => WeaponHash.SpecialCarbineMk2,
			_ => (WeaponHash)0u,
		};
	}

	internal static int ConversionPrice(WeaponHash original)
	{
		return original switch
		{
			WeaponHash.Pistol => 73750,
			WeaponHash.SMG => 85500,
			WeaponHash.AssaultRifle => 98750,
			WeaponHash.CarbineRifle => 107500,
			WeaponHash.CombatMG => 119000,
			WeaponHash.HeavySniper => 165375,
			WeaponHash.BullpupRifle => 105750,
			WeaponHash.MarksmanRifle => 149000,
			WeaponHash.PumpShotgun => 82500,
			WeaponHash.Revolver => 99000,
			WeaponHash.SNSPistol => 79575,
			WeaponHash.SpecialCarbine => 135000,
			_ => 0,
		};
	}

	internal static int ConversionIndex(WeaponHash original)
	{
		WeaponHash[] array = BaseWeapons();
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i] == original)
			{
				return i;
			}
		}
		return -1;
	}

	private void AddResearchSummary()
	{
		for (int i = 25; i <= 29; i++)
		{
			menu.Add(new NativeItem((BunkerCore.IsUnlocked(state, i) ? "[изучено] " : "[не изучено] ") + BunkerCatalog.Research[i])
			{
				Enabled = false
			});
		}
	}

	private void Install(Ped ped, AmmoOption option)
	{
		if (!BunkerCore.IsUnlocked(state, option.Research))
		{
			return;
		}
		if (state.Bank < option.Price)
		{
			Notification.PostTicker("~r~Не хватает денег.~s~ Нужно $" + option.Price.ToString("N0") + ".", isImportant: true);
			return;
		}
		List<WeaponComponentHash> list = ActiveSpecial(ped, selected);
		long bank = state.Bank;
		state.Bank -= option.Price;
		try
		{
			RemoveSpecial(ped);
			Function.Call(Hash.GIVE_WEAPON_COMPONENT_TO_PED, ped.Handle, (uint)selected, (uint)option.Component);
			if (!Has(ped, selected, option.Component))
			{
				throw new InvalidOperationException("Компонент не поддерживается этим оружием.");
			}
			if (save != null)
			{
				save();
			}
			Notification.PostTicker("~g~MOC:~s~ установлено — " + option.Name + ".", isImportant: true);
		}
		catch (Exception ex)
		{
			state.Bank = bank;
			RemoveSpecial(ped);
			for (int i = 0; i < list.Count; i++)
			{
				Function.Call(Hash.GIVE_WEAPON_COMPONENT_TO_PED, ped.Handle, (uint)selected, (uint)list[i]);
			}
			Notification.PostTicker("~r~Улучшение не установлено:~s~ " + ex.Message, isImportant: true);
		}
		Build(ped);
	}

	private void RemoveSpecial(Ped ped)
	{
		List<AmmoOption> list = Options(selected);
		for (int i = 0; i < list.Count; i++)
		{
			Function.Call(Hash.REMOVE_WEAPON_COMPONENT_FROM_PED, ped.Handle, (uint)selected, (uint)list[i].Component);
		}
	}

	private static List<WeaponComponentHash> ActiveSpecial(Ped ped, WeaponHash weapon)
	{
		List<WeaponComponentHash> list = new List<WeaponComponentHash>();
		List<AmmoOption> list2 = Options(weapon);
		for (int i = 0; i < list2.Count; i++)
		{
			if (Has(ped, weapon, list2[i].Component))
			{
				list.Add(list2[i].Component);
			}
		}
		return list;
	}

	private static bool Has(Ped ped, WeaponHash weapon, WeaponComponentHash component)
	{
		return Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON_COMPONENT, ped.Handle, (uint)weapon, (uint)component);
	}

	private static AmmoOption A(string name, int research, WeaponComponentHash component, int price)
	{
		AmmoOption ammoOption = new AmmoOption();
		ammoOption.Name = name;
		ammoOption.Research = research;
		ammoOption.Component = component;
		ammoOption.Price = price;
		return ammoOption;
	}

	private static List<AmmoOption> Options(WeaponHash weapon)
	{
		List<AmmoOption> list = new List<AmmoOption>();
		switch (weapon)
		{
		case WeaponHash.PistolMk2:
			list.Add(A("Зажигательные патроны", 25, WeaponComponentHash.PistolMk2ClipIncendiary, 51000));
			list.Add(A("Экспансивные патроны", 26, WeaponComponentHash.PistolMk2ClipHollowPoint, 66000));
			list.Add(A("Патроны с цельнометаллической оболочкой", 28, WeaponComponentHash.PistolMk2ClipFMJ, 76000));
			break;
		case WeaponHash.SMGMk2:
			list.Add(A("Зажигательные патроны", 25, WeaponComponentHash.SMGMk2ClipIncendiary, 51000));
			list.Add(A("Экспансивные патроны", 26, WeaponComponentHash.SMGMk2ClipHollowPoint, 66000));
			list.Add(A("Патроны с цельнометаллической оболочкой", 28, WeaponComponentHash.SMGMk2ClipFMJ, 76000));
			break;
		case WeaponHash.RevolverMk2:
			list.Add(A("Зажигательные патроны", 25, WeaponComponentHash.RevolverMk2ClipIncendiary, 51000));
			list.Add(A("Экспансивные патроны", 26, WeaponComponentHash.RevolverMk2ClipHollowPoint, 66000));
			list.Add(A("Патроны с цельнометаллической оболочкой", 28, WeaponComponentHash.RevolverMk2ClipFMJ, 76000));
			break;
		case WeaponHash.SNSPistolMk2:
			list.Add(A("Зажигательные патроны", 25, WeaponComponentHash.SNSPistolMk2ClipIncendiary, 51000));
			list.Add(A("Экспансивные патроны", 26, WeaponComponentHash.SNSPistolMk2ClipHollowPoint, 66000));
			list.Add(A("Патроны с цельнометаллической оболочкой", 28, WeaponComponentHash.SNSPistolMk2ClipFMJ, 76000));
			break;
		case WeaponHash.PumpShotgunMk2:
			list.Add(A("Зажигательные патроны", 25, WeaponComponentHash.PumpShotgunMk2ClipIncendiary, 51000));
			list.Add(A("Экспансивные патроны", 26, WeaponComponentHash.PumpShotgunMk2ClipHollowPoint, 76000));
			list.Add(A("Бронебойные патроны", 27, WeaponComponentHash.PumpShotgunMk2ClipArmorPiercing, 66000));
			list.Add(A("Разрывные патроны", 29, WeaponComponentHash.PumpShotgunMk2ClipExplosive, 82000));
			break;
		case WeaponHash.HeavySniperMk2:
			list.Add(A("Зажигательные патроны", 25, WeaponComponentHash.HeavySniperMk2ClipIncendiary, 51000));
			list.Add(A("Бронебойные патроны", 27, WeaponComponentHash.HeavySniperMk2ClipArmorPiercing, 66000));
			list.Add(A("Патроны с цельнометаллической оболочкой", 28, WeaponComponentHash.HeavySniperMk2ClipFMJ, 76000));
			list.Add(A("Разрывные патроны", 29, WeaponComponentHash.HeavySniperMk2ClipExplosive, 115000));
			break;
		default:
			AddRifleOptions(list, weapon);
			break;
		}
		return list;
	}

	private static void AddRifleOptions(List<AmmoOption> r, WeaponHash weapon)
	{
		switch (weapon)
		{
		case WeaponHash.AssaultrifleMk2:
			AddRifle(r, WeaponComponentHash.AssaultRifleMk2ClipIncendiary, WeaponComponentHash.AssaultRifleMk2ClipArmorPiercing, WeaponComponentHash.AssaultRifleMk2ClipFMJ);
			break;
		case WeaponHash.CarbineRifleMk2:
			AddRifle(r, WeaponComponentHash.CarbineRifleMk2ClipIncendiary, WeaponComponentHash.CarbineRifleMk2ClipArmorPiercing, WeaponComponentHash.CarbineRifleMk2ClipFMJ);
			break;
		case WeaponHash.CombatMGMk2:
			AddRifle(r, WeaponComponentHash.CombatMGMk2ClipIncendiary, WeaponComponentHash.CombatMGMk2ClipArmorPiercing, WeaponComponentHash.CombatMGMk2ClipFMJ);
			break;
		case WeaponHash.BullpupRifleMk2:
			AddRifle(r, WeaponComponentHash.BullpupRifleMk2ClipIncendiary, WeaponComponentHash.BullpupRifleMk2ClipArmorPiercing, WeaponComponentHash.BullpupRifleMk2ClipFMJ);
			break;
		case WeaponHash.MarksmanRifleMk2:
			AddRifle(r, WeaponComponentHash.MarksmanRifleMk2ClipIncendiary, WeaponComponentHash.MarksmanRifleMk2ClipArmorPiercing, WeaponComponentHash.MarksmanRifleMk2ClipFMJ);
			break;
		case WeaponHash.SpecialCarbineMk2:
			AddRifle(r, WeaponComponentHash.SpecialCarbineMk2ClipIncendiary, WeaponComponentHash.SpecialCarbineMk2ClipArmorPiercing, WeaponComponentHash.SpecialCarbineMk2ClipFMJ);
			break;
		}
	}

	private static void AddRifle(List<AmmoOption> r, WeaponComponentHash incendiary, WeaponComponentHash armor, WeaponComponentHash fmj)
	{
		r.Add(A("Зажигательные патроны", 25, incendiary, 51000));
		r.Add(A("Бронебойные патроны", 27, armor, 66000));
		r.Add(A("Патроны с цельнометаллической оболочкой", 28, fmj, 76000));
	}

	private static string DisplayName(WeaponHash weapon)
	{
		string text = weapon.ToString();
		return text.Replace("Mk2", " Mk II").Replace("Assaultrifle", "Assault Rifle").Replace("SMG", "SMG ");
	}
}
