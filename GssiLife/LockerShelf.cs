using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class LockerShelf
{
	internal static readonly string[] Models = new string[9] { "w_pi_pistol", "w_ar_specialcarbine", "w_sg_pumpshotgun", "w_sb_microsmg", "w_ex_pe", "w_ex_grenadefrag", "w_mg_combatmg", "w_sr_marksmanrifle", "w_ar_assaultrifle" };

	private readonly Vector3[] at;

	private readonly Vector3[] rot;

	private readonly Prop[] props = new Prop[9];

	internal LockerShelf(Vector3[] positions, Vector3[] rotations)
	{
		at = positions;
		rot = rotations;
	}

	internal static LockerShelf Clubhouse(int layout)
	{
		if (layout == 0)
		{
			return new LockerShelf(new Vector3[9]
			{
				new Vector3(1123.581f, -3162.034f, -36.518f),
				new Vector3(1123.543f, -3161.791f, -37.087f),
				new Vector3(1123.552f, -3161.686f, -37.1155f),
				new Vector3(1123.643f, -3161.716f, -36.5125f),
				new Vector3(1123.663f, -3161.424f, -36.5038f),
				new Vector3(1123.463f, -3161.473f, -36.4626f),
				new Vector3(1123.523f, -3161.572f, -37.11f),
				new Vector3(1123.533f, -3161.452f, -37.0909f),
				new Vector3(1123.573f, -3161.344f, -37.0979f)
			}, new Vector3[9]
			{
				new Vector3(90f, 0f, 45f),
				new Vector3(0.4f, -66.4f, 0f),
				new Vector3(0f, -66.7f, 0f),
				new Vector3(90f, 0f, 45f),
				new Vector3(0f, 0f, 45f),
				new Vector3(0f, 0f, 0f),
				new Vector3(0f, -66.7f, 0f),
				new Vector3(0f, -66.7f, 0f),
				new Vector3(-0.5f, -67.5f, 0f)
			});
		}
		return new LockerShelf(new Vector3[9]
		{
			new Vector3(1008.045f, -3172.328f, -38.5522f),
			new Vector3(1008.3f, -3172.288f, -39.1287f),
			new Vector3(1008.416f, -3172.298f, -39.1587f),
			new Vector3(1008.36f, -3172.408f, -38.5543f),
			new Vector3(1008.626f, -3172.368f, -38.5304f),
			new Vector3(1008.717f, -3172.259f, -38.5008f),
			new Vector3(1008.5197f, -3172.278f, -39.1481f),
			new Vector3(1008.638f, -3172.328f, -39.146f),
			new Vector3(1008.752f, -3172.298f, -39.1248f)
		}, new Vector3[9]
		{
			new Vector3(90f, 0f, -45f),
			new Vector3(0f, -66.4f, -90f),
			new Vector3(0f, -66f, -90f),
			new Vector3(90f, 0f, -45f),
			new Vector3(0f, 0f, 45f),
			new Vector3(0f, 0f, 0f),
			new Vector3(0f, -66f, -90f),
			new Vector3(0f, -66f, -90f),
			new Vector3(0f, -66f, -90f)
		});
	}

	internal static LockerShelf Bunker()
	{
		return new LockerShelf(new Vector3[9]
		{
			new Vector3(909.1112f, -3203.614f, -96.8351f),
			new Vector3(908.858f, -3203.1648f, -97.3851f),
			new Vector3(908.888f, -3203.275f, -97.4151f),
			new Vector3(909.0444f, -3203.285f, -96.8324f),
			new Vector3(908.8055f, -3203.13f, -96.8219f),
			new Vector3(908.9572f, -3202.9912f, -96.7859f),
			new Vector3(908.922f, -3203.365f, -97.4251f),
			new Vector3(908.858f, -3203.0652f, -97.4126f),
			new Vector3(908.858f, -3202.9348f, -97.4426f)
		}, new Vector3[9]
		{
			new Vector3(90f, 73.44f, 0f),
			new Vector3(0f, -70f, 19f),
			new Vector3(0f, -70f, 19f),
			new Vector3(90f, 72f, 0f),
			new Vector3(0f, 0f, 0f),
			new Vector3(0f, 0f, -65.52f),
			new Vector3(0f, -70f, 19f),
			new Vector3(0f, -70f, 19f),
			new Vector3(0f, -70f, 19.44f)
		});
	}

	internal void Update(bool[] show)
	{
		for (int i = 0; i < props.Length; i++)
		{
			bool flag = show != null && i < show.Length && show[i];
			bool flag2 = props[i] != null && props[i].Exists();
			if (flag && !flag2)
			{
				props[i] = Make(i);
			}
			else if (!flag && flag2)
			{
				props[i].Delete();
				props[i] = null;
			}
		}
	}

	private Prop Make(int i)
	{
		int num;
		if (i == 7)
		{
			string[] array = new string[3] { "w_sr_marksmanrifle", "w_at_scope_large", "w_sr_marksmanrifle_mag1" };
			foreach (string input in array)
			{
				Function.Call(Hash.REQUEST_MODEL, Game.GenerateHash(input));
			}
			array = new string[3] { "w_sr_marksmanrifle", "w_at_scope_large", "w_sr_marksmanrifle_mag1" };
			foreach (string input in array)
			{
				if (!Function.Call<bool>(Hash.HAS_MODEL_LOADED, Game.GenerateHash(input)))
				{
					return null;
				}
			}
			num = Function.Call<int>(Hash.CREATE_WEAPON_OBJECT, Game.GenerateHash("WEAPON_MARKSMANRIFLE"), 0, at[i].X, at[i].Y, at[i].Z, true, 1f, 0, 0, 1);
		}
		else
		{
			int num2 = Game.GenerateHash(Models[i]);
			Function.Call(Hash.REQUEST_MODEL, num2);
			if (!Function.Call<bool>(Hash.HAS_MODEL_LOADED, num2))
			{
				return null;
			}
			num = Function.Call<int>(Hash.CREATE_OBJECT_NO_OFFSET, num2, at[i].X, at[i].Y, at[i].Z, false, false, false);
			Function.Call(Hash.SET_MODEL_AS_NO_LONGER_NEEDED, num2);
		}
		if (num == 0)
		{
			return null;
		}
		Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, num, at[i].X, at[i].Y, at[i].Z, false, false, true);
		Function.Call(Hash.SET_ENTITY_ROTATION, num, rot[i].X, rot[i].Y, rot[i].Z, 2, true);
		Function.Call(Hash.FREEZE_ENTITY_POSITION, num, true);
		Function.Call(Hash.SET_ENTITY_INVINCIBLE, num, true);
		return Entity.FromHandle(num) as Prop;
	}

	internal void Remove()
	{
		for (int i = 0; i < props.Length; i++)
		{
			if (props[i] != null && props[i].Exists())
			{
				props[i].Delete();
			}
			props[i] = null;
		}
	}
}
