using System;
using System.Globalization;

namespace GssiLife;

internal sealed class OfficeGarageState
{
	private readonly PlayerState state;

	private readonly string prefix;

	public bool OwnsWorkshop
	{
		get
		{
			string value;
			return state.Data.TryGetValue(prefix + "workshop", out value) && value == "1";
		}
	}

	public OfficeGarageState(PlayerState state, int office)
	{
		if (state == null)
		{
			throw new ArgumentNullException("state");
		}
		OfficeGarageCatalog.GarageIpl(office, 0);
		this.state = state;
		prefix = "office.garage." + office.ToString(CultureInfo.InvariantCulture) + ".";
	}

	public bool OwnsModule(int module)
	{
		string value;
		return state.Data.TryGetValue(ModuleKey(module) + ".owned", out value) && value == "1";
	}

	public bool MarkPurchased(int module)
	{
		if (OwnsModule(module) || (module > 0 && !OwnsModule(module - 1)))
		{
			return false;
		}
		state.Data[ModuleKey(module) + ".owned"] = "1";
		return true;
	}

	public bool CanPurchase(int module)
	{
		return !OwnsModule(module) && (module == 0 || OwnsModule(module - 1));
	}

	internal void RollbackPurchase(int module)
	{
		state.Data.Remove(ModuleKey(module) + ".owned");
	}

	public bool TryPurchaseWorkshop()
	{
		if (OwnsWorkshop || !OwnsModule(0))
		{
			return false;
		}
		state.Data[prefix + "workshop"] = "1";
		return true;
	}

	internal void RollbackWorkshopPurchase()
	{
		state.Data.Remove(prefix + "workshop");
	}

	internal bool UpdateVehicle(int module, int slot, VehicleSnapshot snapshot)
	{
		if (!OwnsModule(module) || !IsSlotOccupied(module, slot))
		{
			return false;
		}
		state.Data[SlotKey(module, slot)] = snapshot.Serialize();
		return true;
	}

	public int CountOccupied(int module)
	{
		if (!OwnsModule(module))
		{
			return 0;
		}
		int num = 0;
		for (int i = 0; i < 20; i++)
		{
			if (state.Data.ContainsKey(SlotKey(module, i)))
			{
				num++;
			}
		}
		return num;
	}

	public bool TryReadVehicle(int module, int slot, out VehicleSnapshot vehicle)
	{
		vehicle = null;
		string key = SlotKey(module, slot);
		if (!OwnsModule(module) || !state.Data.TryGetValue(key, out var value))
		{
			return false;
		}
		try
		{
			vehicle = VehicleSnapshot.Deserialize(value);
		}
		catch (FormatException)
		{
			return false;
		}
		catch (OverflowException)
		{
			return false;
		}
		return vehicle != null;
	}

	public int FirstFreeSlot(int module)
	{
		if (!OwnsModule(module))
		{
			return -1;
		}
		for (int i = 0; i < 20; i++)
		{
			if (!state.Data.ContainsKey(SlotKey(module, i)))
			{
				return i;
			}
		}
		return -1;
	}

	public bool IsSlotOccupied(int module, int slot)
	{
		return state.Data.ContainsKey(SlotKey(module, slot));
	}

	public bool TryPark(int module, int slot, VehicleSnapshot vehicle)
	{
		if (vehicle == null)
		{
			throw new ArgumentNullException("vehicle");
		}
		string key = SlotKey(module, slot);
		if (!OwnsModule(module) || state.Data.ContainsKey(key))
		{
			return false;
		}
		state.Data.Add(key, vehicle.Serialize());
		return true;
	}

	public bool RemoveVehicle(int module, int slot)
	{
		string key = SlotKey(module, slot);
		return OwnsModule(module) && state.Data.Remove(key);
	}

	private string ModuleKey(int module)
	{
		if (module < 0 || module >= 3)
		{
			throw new ArgumentOutOfRangeException("module");
		}
		return prefix + module.ToString(CultureInfo.InvariantCulture);
	}

	private string SlotKey(int module, int slot)
	{
		if (slot < 0 || slot >= 20)
		{
			throw new ArgumentOutOfRangeException("slot");
		}
		return ModuleKey(module) + ".vehicle." + slot.ToString(CultureInfo.InvariantCulture);
	}
}
