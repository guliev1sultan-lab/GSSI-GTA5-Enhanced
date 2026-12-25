using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class GarmentStaff
{
	private static readonly Vector3[] Spots = new Vector3[4]
	{
		new Vector3(736.15f, -993.033f, -47.39f),
		new Vector3(737.65f, -995.003f, -47.39f),
		new Vector3(737.9f, -992.303f, -46.39f),
		new Vector3(737.6f, -994.153f, -47.39f)
	};

	private static readonly float[] Headings = new float[4] { -94.133f, 71.173f, 145.102f, 172.653f };

	private static readonly string[] Scenarios = new string[4] { "WORLD_HUMAN_DRINKING", "WORLD_HUMAN_LEANING", "WORLD_HUMAN_STAND_IMPATIENT", "WORLD_HUMAN_CLIPBOARD" };

	private static readonly string[] Preferred = new string[4] { "s_m_y_garment_01", "s_f_y_factory_01", "s_m_y_factory_01", "s_f_y_factory_01" };

	private static readonly string[] Fallback = new string[4] { "s_m_m_dockwork_01", "s_f_y_factory_01", "s_m_y_factory_01", "s_f_y_shop_mid" };

	private readonly Ped[] workers = new Ped[Spots.Length];

	private static readonly Vector3[] SewSpots = new Vector3[8]
	{
		new Vector3(741.327f, -991.931f, -41.173f),
		new Vector3(741.314f, -989.431f, -41.185f),
		new Vector3(738.764f, -989.456f, -41.18f),
		new Vector3(738.602f, -991.831f, -41.18f),
		new Vector3(736.227f, -989.406f, -41.18f),
		new Vector3(737.49f, -997.181f, -41.393f),
		new Vector3(737.49f, -999.369f, -41.393f),
		new Vector3(737.49f, -1001.596f, -41.393f)
	};

	private static readonly float[] SewHeadings = new float[8] { 180f, 180f, 180f, 180f, 180f, 90f, 90f, 90f };

	private const string SewDict = "amb@prop_human_seat_sewing@female@base";

	private readonly Ped[] sewers = new Ped[8];

	private readonly int[] sewScenes = new int[8];

	private bool sewLogged;

	private int nextCheck;

	internal void Tick(int interior)
	{
		int gameTime = Game.GameTime;
		if (gameTime < nextCheck)
		{
			return;
		}
		nextCheck = gameTime + 2000;
		for (int i = 0; i < workers.Length; i++)
		{
			if (!(workers[i] != null) || !workers[i].Exists() || workers[i].IsDead)
			{
				PropertyStaff.Delete(ref workers[i]);
				Vector3 point = Spots[i];
				if (Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, point.X, point.Y, point.Z + 1f) == interior)
				{
					workers[i] = PropertyStaff.Spawn(Preferred[i], Fallback[i], point, Headings[i], Scenarios[i]);
				}
			}
		}
		TickSewers(interior);
	}

	private void TickSewers(int interior)
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;
		if (!Function.Call<bool>(Hash.IS_INTERIOR_READY, interior)) return;
		if (Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me) != interior) return;
		Function.Call(Hash.REQUEST_ANIM_DICT, SewDict);
		if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, SewDict)) return;
		for (int i = 0; i < sewers.Length; i++)
		{
			Vector3 p = SewSpots[i];
			if (sewers[i] != null && sewers[i].Exists() && !sewers[i].IsDead)
			{

				if (sewScenes[i] == 0 || !Function.Call<bool>(Hash.IS_SYNCHRONIZED_SCENE_RUNNING, sewScenes[i]))
				{
					StartSew(i);
				}
				continue;
			}
			PropertyStaff.Delete(ref sewers[i]);
			sewScenes[i] = 0;

			if (me.Position.DistanceTo(p) > 45f) continue;
			if (!Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me)) continue;
			if (Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, p.X, p.Y, p.Z + 1f) != interior) continue;
			Model model = new Model("s_f_y_sweatshop_01");
			if (!model.IsInCdImage || !model.IsPed) model = new Model("s_f_m_sweatshop_01");
			if (!model.IsInCdImage || !model.IsPed) model = new Model("s_f_y_factory_01");
			if (!model.IsInCdImage || !model.IsPed) continue;
			model.Request();
			if (!model.IsLoaded) continue;
			Ped ped = World.CreatePed(model, p, SewHeadings[i]);
			model.MarkAsNoLongerNeeded();
			if (ped == null || !ped.Exists()) continue;
			ped.IsPersistent = true;
			ped.BlockPermanentEvents = true;
			ped.AlwaysKeepTask = true;
			ped.CanRagdoll = false;
			sewers[i] = ped;
			StartSew(i);
			if (!sewLogged)
			{
				sewLogged = true;
				bool g = Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, p.X, p.Y, p.Z + 0.6f, new OutputArgument(), false);
				GssiLog.Write("garment sewers: first seamstress at " + p + ", ped z " + ped.Position.Z.ToString("0.00") + " ground found=" + g);
			}
		}
	}

	private void StartSew(int i)
	{
		Ped ped = sewers[i];
		Vector3 p = SewSpots[i];
		int scene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, p.X, p.Y, p.Z, 0f, 0f, SewHeadings[i], 2);
		Function.Call(Hash.SET_SYNCHRONIZED_SCENE_LOOPED, scene, true);
		Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, ped, scene, SewDict, "base", 1000f, -1000f, 261, 0, 1148846080, 0);
		sewScenes[i] = scene;
	}

	internal void Clear()
	{
		for (int j = 0; j < sewers.Length; j++)
		{
			PropertyStaff.Delete(ref sewers[j]);
			sewScenes[j] = 0;
		}
		for (int i = 0; i < workers.Length; i++)
		{
			PropertyStaff.Delete(ref workers[i]);
		}
		nextCheck = 0;
	}
}
