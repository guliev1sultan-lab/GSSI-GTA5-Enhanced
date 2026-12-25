using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Gangs;

public class HitSquad
{
	private const float LostDistance = 600f;

	private const float LostSeconds = 60f;

	private readonly GangWar gw;

	private readonly Random rnd = new Random();

	private readonly List<Ride> cars = new List<Ride>();

	private float lostSince = -1f;

	private const float RevengeDelay = 180f;

	private Settings S => gw.S;

	public bool Active { get; private set; }

	public string Gang { get; private set; }

	public int Total { get; private set; }

	public int Alive => cars.Sum((Ride r) => r.Crew.Count((Member m) => !m.Dead && m.Ped.Exists() && !m.Ped.IsDead));

	public HitSquad(GangWar gw)
	{
		this.gw = gw;
	}

	public void QueueRevenge(string gang)
	{
		if (!string.IsNullOrEmpty(gang) && !(gang == S.MyGangId))
		{
			if (S.RevengeGangs == null || S.RevengeAt == null || S.RevengeGangs.Count != S.RevengeAt.Count)
			{
				S.RevengeGangs = new List<string>();
				S.RevengeAt = new List<float>();
			}
			S.RevengeGangs.Add(gang);
			S.RevengeAt.Add(S.PlayTime + 180f);
			gw.MarkDirty();
		}
	}

	private bool TickRevenge()
	{
		if (S.RevengeGangs == null || S.RevengeAt == null || S.RevengeGangs.Count == 0)
		{
			return false;
		}
		if (S.RevengeGangs.Count != S.RevengeAt.Count)
		{
			S.RevengeGangs.Clear();
			S.RevengeAt.Clear();
			return false;
		}
		if (S.PlayTime < S.RevengeAt[0])
		{
			return false;
		}
		string text = S.RevengeGangs[0];
		Gang gang = S.Find(text);
		bool flag = gang != null && !gang.Eliminated && gang.Vehicles.Count > 0 && gw.Map.DistrictsOf(gang.Id, S).Count > 0;
		if (flag && !Start(text, revenge: true))
		{
			return true;
		}
		S.RevengeGangs.RemoveAt(0);
		S.RevengeAt.RemoveAt(0);
		gw.MarkDirty();
		return flag;
	}

	public void Tick(Ped player)
	{
		if (!Active)
		{
			if (TickRevenge())
			{
				return;
			}
			if (S.NextHitRoll <= 0f)
			{
				S.NextHitRoll = S.PlayTime + S.HitIntervalMinutes * 60f;
			}
			if (!(S.PlayTime < S.NextHitRoll))
			{
				S.NextHitRoll = S.PlayTime + S.HitIntervalMinutes * 60f;
				if (rnd.Next(100) < S.HitChance)
				{
					Start();
				}
			}
		}
		else
		{
			if (player == null || !player.Exists())
			{
				return;
			}
			if (player.IsDead)
			{
				End(success: false, Loc.T("hit.dead"));
				return;
			}
			foreach (Ride car in cars)
			{
				foreach (Member item in car.Crew)
				{
					if (!item.Dead && (!item.Ped.Exists() || item.Ped.IsDead))
					{
						item.Dead = true;
						item.Blip?.Delete();
						item.Blip = null;
					}
					else if (!item.Dead)
					{
						GangAi.Flash(item, on: true);
					}
				}
				if (GSSI.Ui.Ui.Time >= car.NextOrder)
				{
					Order(car, player);
				}
			}
			if (Alive == 0)
			{
				float num = Math.Max(0f, Math.Min(1f, (float)(Total - 2) / 10f));
				int amount = (int)Math.Round((float)S.HitRewardMin + (float)(S.HitRewardMax - S.HitRewardMin) * num);
				int num2 = gw.Map.GiveResources(S.MyGangId, amount, S);
				End(success: true, string.Format("+{0} {1}", num2, Loc.T("eco.res")));
			}
			else if (cars.SelectMany((Ride r) => r.Crew).Any((Member m) => !m.Dead && m.Ped.Exists() && m.Ped.Position.DistanceTo(player.Position) < 600f))
			{
				lostSince = -1f;
			}
			else if (lostSince < 0f)
			{
				lostSince = GSSI.Ui.Ui.Time;
			}
			else if (GSSI.Ui.Ui.Time - lostSince > 60f)
			{
				End(success: false, Loc.T("hit.lost"));
			}
		}
	}

	public bool Start()
	{
		return Start(null, revenge: false);
	}

	public bool Start(string gangId, bool revenge)
	{
		if (Active || string.IsNullOrEmpty(S.MyGangId) || S.Find(S.MyGangId) == null)
		{
			return false;
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists() || character.IsDead)
		{
			return false;
		}
		List<Gang> list = S.Gangs.Where((Gang g) => g.Id != S.MyGangId && !g.Eliminated && g.Vehicles.Count > 0 && gw.Map.DistrictsOf(g.Id, S).Count > 0 && (!IslandGangs.IsIslandGang(g.Id) || GssiLife.IslandBiz.OnIsland(character.Position))).ToList();
		if (gangId != null)
		{
			list = list.Where((Gang g) => g.Id == gangId).ToList();
		}
		if (list.Count == 0)
		{
			return false;
		}
		Gang gang = list[rnd.Next(list.Count)];
		int num = rnd.Next(1, Math.Max(1, S.HitCarsMax) + 1);
		for (int i = 0; i < num; i++)
		{
			SpawnCar(gang, character);
		}
		if (cars.Count == 0)
		{
			return false;
		}
		Active = true;
		Gang = gang.Id;
		Total = cars.Sum((Ride r) => r.Crew.Count);
		lostSince = -1f;
		gw.Ai.SetAttitude(gang.Id, Relationship.Hate);
		if (revenge)
		{
			Toast.Show(Loc.T("hit.title"), gang.Name + " " + Loc.T("hit.revenge"), Col.Rgb(gang.Color), string.Format("{0}  {1} {2}", Loc.T("hit.revenge.note"), Total, Loc.T("hit.count")));
		}
		else
		{
			Toast.Show(Loc.T("hit.title"), gang.Name + " " + Loc.T("hit.sent"), Col.Rgb(gang.Color), string.Format("{0} {1}", Total, Loc.T("hit.count")));
		}
		Log.Write($"Hitmen: {gang.Id}, {cars.Count} cars, {Total} men.");
		return true;
	}

	private void SpawnCar(Gang gang, Ped player)
	{
		for (int i = 0; i < 6; i++)
		{
			double num = Math.Atan2(0f - player.ForwardVector.Y, 0f - player.ForwardVector.X) + (rnd.NextDouble() - 0.5) * 2.4;
			float num2 = 130f + (float)rnd.NextDouble() * 110f;
			Vector3 vector = player.Position + new Vector3((float)Math.Cos(num) * num2, (float)Math.Sin(num) * num2, 0f);
			OutputArgument outputArgument = new OutputArgument();
			OutputArgument outputArgument2 = new OutputArgument();
			if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, vector.X, vector.Y, vector.Z, outputArgument, outputArgument2, 1, 3f, 0f))
			{
				continue;
			}
			Vector3 node = outputArgument.GetResult<Vector3>();
			if (node.DistanceTo(player.Position) < 90f || cars.Any((Ride c) => c.Vehicle.Exists() && c.Vehicle.Position.DistanceTo(node) < 8f))
			{
				continue;
			}
			Ride ride = gw.Ai.SpawnRide(gang, node + new Vector3(0f, 0f, 0.5f), outputArgument2.GetResult<float>(), rnd.Next(2, 5));
			if (ride == null)
			{
				break;
			}
			foreach (Member item in ride.Crew)
			{
				Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, item.Ped, 1, true);
				Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, item.Ped, 2, true);
				Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, item.Ped, 3, true);
				item.Ped.Accuracy = rnd.Next(30, 55);
				GangAi.EnemyBlip(item, gang);
				GangAi.Flash(item, on: true);
			}
			cars.Add(ride);
			Order(ride, player);
			break;
		}
	}

	private static void Order(Ride r, Ped player)
	{
		r.NextOrder = GSSI.Ui.Ui.Time + 3f;
		Member driver = r.Driver;
		bool flag = driver != null && !driver.Dead && driver.Ped.Exists() && driver.Ped.IsInVehicle();
		if (flag && player.IsInVehicle())
		{
			Function.Call(Hash.TASK_VEHICLE_CHASE, driver.Ped, player);
		}
		foreach (Member item in r.Crew)
		{
			if (!item.Dead && item.Ped.Exists() && (!flag || item != driver || !player.IsInVehicle()))
			{
				Function.Call(Hash.TASK_COMBAT_PED, item.Ped, player, 0, 16);
			}
		}
	}

	private void End(bool success, string message)
	{
		if (success)
		{
			gw.Politics.AddAuthority(2f);
			Stats.Add("hitmen", 1L);
		}
		Active = false;
		foreach (Ride car in cars)
		{
			foreach (Member item in car.Crew)
			{
				item.Blip?.Delete();
				item.Blip = null;
				if (item.Ped.Exists())
				{
					if (!item.Ped.IsDead)
					{
						Function.Call(Hash.CLEAR_PED_TASKS, item.Ped);
					}
					item.Ped.MarkAsNoLongerNeeded();
				}
			}
			GangAi.ReleaseCar(car.Vehicle);
		}
		cars.Clear();
		if (Gang != null)
		{
			gw.Ai.SetAttitude(Gang, Relationship.Neutral);
		}
		Gang gang = S.Find(Gang);
		Toast.Show(Loc.T("hit.title"), Loc.T(success ? "hit.won" : "hit.over"), success ? new Col(80, 200, 100) : Col.Rgb(gang?.Color ?? 16729685), message);
		if (success)
		{
			Gfx.Sound("Mission_Pass_Notify", "DLC_HEISTS_GENERAL_FRONTEND_SOUNDS");
		}
		Log.Write("Hitmen over: " + (success ? "beaten" : message) + ".");
	}

	public void Cancel()
	{
		if (Active)
		{
			End(success: false, Loc.T("act.cancelled"));
		}
	}
}
