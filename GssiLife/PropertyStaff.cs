using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal static class PropertyStaff
{
	internal static Ped Spawn(string name, string fallback, Vector3 point, float heading, string scenario)
	{
		Model model = new Model(name);
		if (!model.IsInCdImage || !model.IsPed)
		{
			model = new Model(fallback);
		}
		if (!model.IsInCdImage || !model.IsPed)
		{
			return null;
		}
		model.Request();
		if (!model.IsLoaded)
		{
			return null;
		}
		Ped ped = World.CreatePed(model, point, heading);
		model.MarkAsNoLongerNeeded();
		if (ped == null || !ped.Exists())
		{
			return null;
		}
		ped.IsPersistent = true;
		ped.BlockPermanentEvents = true;
		ped.AlwaysKeepTask = true;
		ped.CanRagdoll = false;
		if (scenario.StartsWith("PROP_HUMAN_SEAT"))
		{
			Function.Call(Hash.TASK_START_SCENARIO_AT_POSITION, ped, scenario, point.X, point.Y, point.Z, heading, -1, true, true);
		}
		else
		{
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, ped, scenario, -1, false);
		}
		return ped;
	}

	internal static void Delete(ref Ped ped)
	{
		if (ped != null && ped.Exists())
		{
			ped.Delete();
		}
		ped = null;
	}
}
