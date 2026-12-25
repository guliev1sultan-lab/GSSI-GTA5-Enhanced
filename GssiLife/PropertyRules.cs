using GTA;
using GTA.Native;

namespace GssiLife;

internal static class PropertyRules
{
	private static readonly int[] CombatInputs = new int[24]
	{
		37, 157, 158, 159, 160, 161, 162, 163, 164, 165,
		54, 55, 47, 140, 141, 142, 143, 24, 25, 44,
		69, 257, 263, 264
	};

	internal static void NoCombatThisFrame(Ped me)
	{
		if (!(me == null) && me.Exists() && !me.IsDead)
		{
			if (!me.IsInVehicle() && me.Weapons.Current.Hash != WeaponHash.Unarmed)
			{
				me.Weapons.Select(WeaponHash.Unarmed, equipNow: true);
			}
			for (int i = 0; i < CombatInputs.Length; i++)
			{
				Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, CombatInputs[i], true);
			}
		}
	}
}
