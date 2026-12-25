using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class SalvageStaff
{
	private static readonly Vector3 ManagerSpot = new Vector3(1075.4f, -2274.1f, -50f);

	private static readonly Vector3 IdleSpot = new Vector3(1087.6f, -2272.1f, -50f);

	private static readonly Vector3[] LiftSpots = new Vector3[2]
	{
		new Vector3(1094.9f, -2271.3f, -50f),
		new Vector3(1091.4f, -2271.1f, -50f)
	};

	private Ped manager;

	private Ped worker;

	private int nextCheck;

	private int workerLift = -1;

	private int walkUntil;

	internal void Tick(PlayerState state, BusinessState business, bool hired)
	{
		int gameTime = Game.GameTime;
		if (gameTime < nextCheck)
		{
			return;
		}
		nextCheck = gameTime + 2000;
		if (manager == null || !manager.Exists())
		{
			BusinessKit.PurgeModelNear("ig_jamal", ManagerSpot, 50f);
			manager = PropertyStaff.Spawn("ig_jamal", "s_m_m_autoshop_02", ManagerSpot, 270f, "WORLD_HUMAN_CLIPBOARD");
		}
		int num = -1;
		int num2 = 0;
		while (hired && num2 < LiftSpots.Length)
		{
			if (SalvageTow.LiftOccupied(state, business, num2))
			{
				num = num2;
				break;
			}
			num2++;
		}
		if (!hired)
		{
			PropertyStaff.Delete(ref worker);
			walkUntil = 0;
			return;
		}
		Vector3 vector = ((num < 0) ? IdleSpot : LiftSpots[num]);
		string text = ((num < 0) ? "WORLD_HUMAN_STAND_MOBILE" : "WORLD_HUMAN_CLIPBOARD");
		if (worker == null || !worker.Exists() || worker.IsDead)
		{
			PropertyStaff.Delete(ref worker);
			worker = PropertyStaff.Spawn("s_m_y_xmech_02", "s_m_m_autoshop_02", vector, 90f, text);
			workerLift = num;
			walkUntil = 0;
		}
		else if (num != workerLift)
		{
			workerLift = num;
			walkUntil = gameTime + 20000;
			worker.Task.ClearAll();
			Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, worker, vector.X, vector.Y, vector.Z, 1f, 20000, 0.8f, false, 90f);
		}
		else if (walkUntil != 0)
		{
			bool flag = worker.Position.DistanceTo(vector) < 1.5f;
			if (flag || gameTime >= walkUntil)
			{
				walkUntil = 0;
				worker.Task.ClearAll();
				worker.Task.StartScenarioInPlace(flag ? text : "WORLD_HUMAN_STAND_MOBILE");
			}
		}
	}

	internal void Clear()
	{
		PropertyStaff.Delete(ref manager);
		PropertyStaff.Delete(ref worker);
		nextCheck = 0;
		walkUntil = 0;
	}
}
