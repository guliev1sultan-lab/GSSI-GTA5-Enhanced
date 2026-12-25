using GTA;
using GTA.Native;

namespace GssiLife;

internal static class MissionCar
{
	internal static void Mark(Vehicle v)
	{
		if (v != null && v.Exists())
		{
			Mark(v, Function.Call<string>(Hash.GET_DISPLAY_NAME_FROM_VEHICLE_MODEL, v.Model.Hash));
		}
	}

	internal static void Mark(Vehicle v, string model)
	{
		if (v == null || !v.Exists())
		{
			return;
		}
		Function.Call(Hash.SET_VEHICLE_IS_STOLEN, v.Handle, false);
		Function.Call(Hash.SET_VEHICLE_IS_WANTED, v.Handle, false);
		Function.Call(Hash.SET_VEHICLE_HAS_BEEN_OWNED_BY_PLAYER, v.Handle, true);
		v.LockStatus = VehicleLockStatus.Unlocked;
		GssiLog.Write("mission car: " + model + " marked as player's (not stolen)");
	}
}
