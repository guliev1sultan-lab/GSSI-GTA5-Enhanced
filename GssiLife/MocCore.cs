using System;
using System.Collections.Generic;
using System.Globalization;
using GTA;
using GTA.Math;

namespace GssiLife;

internal static class MocCore
{
	internal sealed class Configuration
	{
		internal bool Hauler;

		internal int Bay1 = 0;

		internal int Bay2 = 2;

		internal int Bay3 = 2;

		internal int Color;
	}

	internal const long PhantomPrice = 1225000L;

	internal const long HaulerPrice = 1400000L;

	internal const long CommandCenterPrice = 320000L;

	internal const long LivingQuartersPrice = 145000L;

	internal const long WeaponWorkshopPrice = 245000L;

	internal const long WeaponVehicleWorkshopPrice = 955000L;

	internal const long VehicleStoragePrice = 195000L;

	internal const long InteriorColorPrice = 115000L;

	internal const int BayLiving = 0;

	internal const int BayCommand = 1;

	internal const int BayEmpty = 2;

	internal const int BayWeapon = 3;

	internal const int BayWeaponVehicle = 4;

	internal const int BayStorage = 5;

	internal const long RearTurretsPrice = 210000L;

	internal static bool Owned(PlayerState state)
	{
		return GetInt(state, "moc.owned", 0) != 0;
	}

	internal static bool Hauler(PlayerState state)
	{
		return GetInt(state, "moc.hauler", 0) != 0;
	}

	internal static int Bay1(PlayerState state)
	{
		return GetInt(state, "moc.bay1", 0);
	}

	internal static int Bay2(PlayerState state)
	{
		return GetInt(state, "moc.bay2", 2);
	}

	internal static int Bay3(PlayerState state)
	{
		return GetInt(state, "moc.bay3", 2);
	}

	internal static int Color(PlayerState state)
	{
		return GetInt(state, "moc.color", 0);
	}

	internal static bool Deployed(PlayerState state)
	{
		return GetInt(state, "moc.deployed", 0) != 0;
	}

	internal static Vector3 Position(PlayerState state)
	{
		return new Vector3(GetFloat(state, "moc.x"), GetFloat(state, "moc.y"), GetFloat(state, "moc.z"));
	}

	internal static float Heading(PlayerState state)
	{
		return GetFloat(state, "moc.heading");
	}

	internal static bool HasVehicleStorage(PlayerState state)
	{
		return Bay3(state) == 5;
	}

	internal static bool HasVehicleWorkshop(PlayerState state)
	{
		return Bay2(state) == 4;
	}

	internal static bool HasWeaponWorkshop(PlayerState state)
	{
		return Bay2(state) == 3 || Bay2(state) == 4;
	}

	internal static bool HasRearTurrets(PlayerState state)
	{
		return GetInt(state, "moc.turrets", 0) == 1;
	}

	internal static int TrailerRoofMod(PlayerState state)
	{
		if (HasRearTurrets(state))
		{
			return 1;
		}
		return (Bay1(state) != 1) ? (-1) : 0;
	}

	internal static void PurchaseRearTurrets(PlayerState state, Action save)
	{
		if (!Owned(state))
		{
			throw new InvalidOperationException("Сначала купите MOC.");
		}
		if (HasRearTurrets(state))
		{
			throw new InvalidOperationException("Турели уже установлены.");
		}
		if (state.Bank < 210000)
		{
			throw new InvalidOperationException("Не хватает денег на турели.");
		}
		string value;
		bool flag = state.Data.TryGetValue("moc.turrets", out value);
		long bank = state.Bank;
		state.Bank -= 210000L;
		SetInt(state, "moc.turrets", 1);
		try
		{
			save?.Invoke();
		}
		catch
		{
			state.Bank = bank;
			if (flag)
			{
				state.Data["moc.turrets"] = value;
			}
			else
			{
				state.Data.Remove("moc.turrets");
			}
			throw;
		}
	}

	internal static bool Mk2Owned(PlayerState state, int index)
	{
		if (index < 0 || index >= 12)
		{
			return false;
		}
		return (GetInt(state, "moc.mk2", 0) & (1 << index)) != 0;
	}

	internal static void PurchaseMk2(PlayerState state, int index, int price, Action save)
	{
		if (index < 0 || index >= 12)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		if (price <= 0)
		{
			throw new ArgumentOutOfRangeException("price");
		}
		if (Mk2Owned(state, index))
		{
			throw new InvalidOperationException("Эта модификация Mk II уже куплена.");
		}
		if (state.Bank < price)
		{
			throw new InvalidOperationException("Не хватает денег на модификацию Mk II.");
		}
		string value;
		bool flag = state.Data.TryGetValue("moc.mk2", out value);
		long bank = state.Bank;
		state.Bank -= price;
		SetInt(state, "moc.mk2", GetInt(state, "moc.mk2", 0) | (1 << index));
		try
		{
			save?.Invoke();
		}
		catch
		{
			state.Bank = bank;
			if (flag)
			{
				state.Data["moc.mk2"] = value;
			}
			else
			{
				state.Data.Remove("moc.mk2");
			}
			throw;
		}
	}

	internal static List<uint> WeaponParts(PlayerState state, uint weapon)
	{
		List<uint> list = new List<uint>();
		if (state == null || !state.Data.TryGetValue("moc.parts." + weapon.ToString(CultureInfo.InvariantCulture), out var value))
		{
			return list;
		}
		string[] array = value.Split(',');
		for (int i = 0; i < array.Length; i++)
		{
			if (uint.TryParse(array[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) && !list.Contains(result))
			{
				list.Add(result);
			}
		}
		return list;
	}

	internal static void PurchaseWeaponPart(PlayerState state, uint weapon, uint component, uint[] replace, int price, Action save)
	{
		if (weapon == 0 || component == 0)
		{
			throw new ArgumentOutOfRangeException("component");
		}
		if (price < 0)
		{
			throw new ArgumentOutOfRangeException("price");
		}
		if (state.Bank < price)
		{
			throw new InvalidOperationException("Не хватает денег на компонент оружия.");
		}
		string key = "moc.parts." + weapon.ToString(CultureInfo.InvariantCulture);
		string value;
		bool flag = state.Data.TryGetValue(key, out value);
		long bank = state.Bank;
		List<uint> list = WeaponParts(state, weapon);
		if (replace != null)
		{
			for (int i = 0; i < replace.Length; i++)
			{
				list.Remove(replace[i]);
			}
		}
		if (!list.Contains(component))
		{
			list.Add(component);
		}
		string text = "";
		for (int i = 0; i < list.Count; i++)
		{
			text = text + ((i == 0) ? "" : ",") + list[i].ToString(CultureInfo.InvariantCulture);
		}
		state.Bank -= price;
		state.Data[key] = text;
		try
		{
			save?.Invoke();
		}
		catch
		{
			state.Bank = bank;
			if (flag)
			{
				state.Data[key] = value;
			}
			else
			{
				state.Data.Remove(key);
			}
			throw;
		}
	}

	internal static bool WorkshopCompatible(int modelHash)
	{

		string[] array = new string[10] { "apc", "halftrack", "oppressor", "insurgent3", "technical3", "nightshark", "dune3", "tampa3", "ardent", "trailersmall2" };
		for (int i = 0; i < array.Length; i++)
		{
			if (Game.GenerateHash(array[i]) == modelHash)
			{
				return true;
			}
		}
		return false;
	}

	internal static VehicleSnapshot StoredVehicle(PlayerState state)
	{
		if (state == null || !state.Data.TryGetValue("moc.vehicle", out var value) || string.IsNullOrEmpty(value))
		{
			return null;
		}
		try
		{
			return VehicleSnapshot.Deserialize(value);
		}
		catch
		{
			return null;
		}
	}

	internal static VehicleSnapshot WorkshopVehicle(PlayerState state)
	{
		return ReadVehicle(state, "moc.workshopVehicle");
	}

	internal static void SaveWorkshopVehicle(PlayerState state, VehicleSnapshot vehicle, Action save)
	{
		if (vehicle == null || vehicle.ModelHash == 0)
		{
			throw new InvalidOperationException("Машина мастерской не выбрана.");
		}
		ChangeStateValue(state, "moc.workshopVehicle", vehicle.Serialize(), save);
	}

	internal static void ClearWorkshopVehicle(PlayerState state, Action save)
	{
		ChangeStateValue(state, "moc.workshopVehicle", null, save);
	}

	private static VehicleSnapshot ReadVehicle(PlayerState state, string key)
	{
		if (state == null || !state.Data.TryGetValue(key, out var value) || string.IsNullOrEmpty(value))
		{
			return null;
		}
		try
		{
			return VehicleSnapshot.Deserialize(value);
		}
		catch
		{
			return null;
		}
	}

	internal static void StoreVehicle(PlayerState state, VehicleSnapshot vehicle, Action save)
	{
		if (!HasVehicleStorage(state))
		{
			throw new InvalidOperationException("В MOC не установлен отсек личного транспорта.");
		}
		if (vehicle == null || vehicle.ModelHash == 0)
		{
			throw new InvalidOperationException("Машина не выбрана.");
		}
		if (StoredVehicle(state) != null)
		{
			throw new InvalidOperationException("В MOC уже хранится машина.");
		}
		ChangeVehicleState(state, vehicle.Serialize(), save);
	}

	internal static VehicleSnapshot RemoveStoredVehicle(PlayerState state, Action save)
	{
		VehicleSnapshot vehicleSnapshot = StoredVehicle(state);
		if (vehicleSnapshot == null)
		{
			return null;
		}
		ChangeVehicleState(state, null, save);
		return vehicleSnapshot;
	}

	private static void ChangeVehicleState(PlayerState state, string value, Action save)
	{
		ChangeStateValue(state, "moc.vehicle", value, save);
	}

	private static void ChangeStateValue(PlayerState state, string key, string value, Action save)
	{
		string value2;
		bool flag = state.Data.TryGetValue(key, out value2);
		if (value == null)
		{
			state.Data.Remove(key);
		}
		else
		{
			state.Data[key] = value;
		}
		try
		{
			save?.Invoke();
		}
		catch
		{
			if (flag)
			{
				state.Data[key] = value2;
			}
			else
			{
				state.Data.Remove(key);
			}
			throw;
		}
	}

	internal static string Validate(Configuration c)
	{
		if (c == null)
		{
			return "Конфигурация MOC не выбрана.";
		}
		if (c.Bay1 != 0 && c.Bay1 != 1)
		{
			return "В первом отсеке доступны только жилой модуль или командный центр.";
		}
		if (c.Bay2 != 2 && c.Bay2 != 0 && c.Bay2 != 3 && c.Bay2 != 4)
		{
			return "Недопустимый модуль второго отсека.";
		}
		if (c.Bay3 != 2 && c.Bay3 != 0 && c.Bay3 != 5)
		{
			return "Недопустимый модуль третьего отсека.";
		}
		int num = ((c.Bay1 == 0) ? 1 : 0) + ((c.Bay2 == 0) ? 1 : 0) + ((c.Bay3 == 0) ? 1 : 0);
		if (num > 1)
		{
			return "В MOC может быть только один жилой модуль.";
		}
		if (c.Bay2 == 4 && c.Bay3 != 2)
		{
			return "Объединённая оружейно-транспортная мастерская занимает второй и третий отсеки.";
		}
		if (c.Color < 0 || c.Color > 14)
		{
			return "Недопустимая цветовая схема MOC.";
		}
		return null;
	}

	internal static long Price(Configuration c)
	{
		string text = Validate(c);
		if (text != null)
		{
			throw new ArgumentException(text);
		}
		long num = (c.Hauler ? 1400000 : 1225000);
		if (c.Bay1 == 1)
		{
			num += 320000;
		}
		if (c.Bay2 == 0)
		{
			num += 145000;
		}
		else if (c.Bay2 == 3)
		{
			num += 245000;
		}
		else if (c.Bay2 == 4)
		{
			num += 955000;
		}
		if (c.Bay3 == 0)
		{
			num += 145000;
		}
		else if (c.Bay3 == 5)
		{
			num += 195000;
		}
		if (c.Color > 0)
		{
			num += 115000;
		}
		return num;
	}

	internal static void Purchase(PlayerState state, Configuration c, Action save)
	{
		if (state == null)
		{
			throw new ArgumentNullException("state");
		}
		if (Owned(state))
		{
			throw new InvalidOperationException("MOC уже куплен.");
		}
		if (BunkerCore.Owned(state) == null)
		{
			throw new InvalidOperationException("Сначала купите бункер.");
		}
		long num = Price(c);
		if (state.Bank < num)
		{
			throw new InvalidOperationException("Не хватает денег на MOC.");
		}
		long bank = state.Bank;
		string[] array = new string[6] { "moc.owned", "moc.hauler", "moc.bay1", "moc.bay2", "moc.bay3", "moc.color" };
		string[] array2 = new string[array.Length];
		bool[] array3 = new bool[array.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array3[i] = state.Data.TryGetValue(array[i], out array2[i]);
		}
		state.Bank -= num;
		SetInt(state, "moc.owned", 1);
		SetInt(state, "moc.hauler", c.Hauler ? 1 : 0);
		SetInt(state, "moc.bay1", c.Bay1);
		SetInt(state, "moc.bay2", c.Bay2);
		SetInt(state, "moc.bay3", c.Bay3);
		SetInt(state, "moc.color", c.Color);
		try
		{
			save?.Invoke();
		}
		catch
		{
			state.Bank = bank;
			for (int i = 0; i < array.Length; i++)
			{
				if (array3[i])
				{
					state.Data[array[i]] = array2[i];
				}
				else
				{
					state.Data.Remove(array[i]);
				}
			}
			throw;
		}
	}

	private static int GetInt(PlayerState state, string key, int fallback)
	{
		string value;
		int result;
		return (state != null && state.Data.TryGetValue(key, out value) && int.TryParse(value, out result)) ? result : fallback;
	}

	private static void SetInt(PlayerState state, string key, int value)
	{
		state.Data[key] = value.ToString();
	}

	internal static void SetDeployment(PlayerState state, bool deployed, Vector3 position, float heading, Action save)
	{
		string[] array = new string[5] { "moc.deployed", "moc.x", "moc.y", "moc.z", "moc.heading" };
		string[] array2 = new string[array.Length];
		bool[] array3 = new bool[array.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array3[i] = state.Data.TryGetValue(array[i], out array2[i]);
		}
		SetInt(state, array[0], deployed ? 1 : 0);
		state.Data[array[1]] = position.X.ToString(CultureInfo.InvariantCulture);
		state.Data[array[2]] = position.Y.ToString(CultureInfo.InvariantCulture);
		state.Data[array[3]] = position.Z.ToString(CultureInfo.InvariantCulture);
		state.Data[array[4]] = heading.ToString(CultureInfo.InvariantCulture);
		try
		{
			save?.Invoke();
		}
		catch
		{
			for (int i = 0; i < array.Length; i++)
			{
				if (array3[i])
				{
					state.Data[array[i]] = array2[i];
				}
				else
				{
					state.Data.Remove(array[i]);
				}
			}
			throw;
		}
	}

	private static float GetFloat(PlayerState state, string key)
	{
		string value;
		float result;
		return (state != null && state.Data.TryGetValue(key, out value) && float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out result)) ? result : 0f;
	}
}
