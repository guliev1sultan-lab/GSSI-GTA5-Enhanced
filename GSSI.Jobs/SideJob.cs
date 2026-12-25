using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Jobs;

public abstract class SideJob
{
	protected const float ReturnSeconds = 30f;

	protected readonly SideJobs Mgr;

	protected readonly Random Rnd = new Random();

	private readonly List<Entity> spawned = new List<Entity>();

	private readonly List<int> blips = new List<int>();

	private float outSince = -1f;

	private static readonly Hash NodeProperties = Hash.GET_VEHICLE_NODE_PROPERTIES;

	private static readonly Hash RoadBoundary = Hash.GET_ROAD_BOUNDARY_USING_HEADING;

	private static readonly Hash GroundNormal = Hash.GET_GROUND_Z_AND_NORMAL_FOR_3D_COORD;

	protected const float StopRadius = 6f;

	public abstract string Id { get; }

	public virtual int BonusGoal => 12;

	public virtual string[] OwnVehicles => null;

	public bool Active { get; private set; }

	public int Level { get; protected set; }

	public int Earned { get; private set; }

	public float EndsAt { get; protected set; }

	public string Objective { get; protected set; } = "";

	public string Detail { get; protected set; }

	public string Title => Loc.T("job." + Id);

	protected virtual string LevelWord => "job.levels";

	protected virtual string TimeoutText => Loc.T("act.timeout");

	protected virtual bool AllowOnFoot => false;

	protected SideJob(SideJobs mgr)
	{
		Mgr = mgr;
	}

	public abstract bool Eligible(Vehicle v);

	public void Start()
	{
		Active = true;
		Level = 1;
		Earned = 0;
		EndsAt = 0f;
		outSince = -1f;
		Objective = "";
		Detail = null;
		Toast.Show(Title, Loc.T("job.started"), new Col(80, 160, 255), Loc.T("job.tabtostop"));
		OnStart();
	}

	public void Stop(string reason, bool fail)
	{
		if (Active)
		{
			Active = false;
			OnStop();
			Cleanup();
			string noteText = string.Format("{0}: ${1:N0}   {2}: {3}", Loc.T("job.earned"), Earned, Loc.T(LevelWord), Math.Max(0, Level - 1));
			Toast.Show(Title, reason ?? Loc.T("job.ended"), fail ? Theme.Accent : new Col(80, 160, 255), noteText);
			Mgr.Save();
		}
	}

	protected abstract void OnStart();

	protected abstract void OnTick(Ped p);

	protected virtual void OnStop()
	{
	}

	public void Tick(Ped p)
	{
		if (!Active || p == null || !p.Exists())
		{
			return;
		}
		if (p.IsDead)
		{
			Stop(Loc.T("act.dead"), fail: true);
			return;
		}
		Vehicle currentVehicle = p.CurrentVehicle;
		if (currentVehicle == null || !currentVehicle.Exists() || !Eligible(currentVehicle))
		{
			if (outSince < 0f)
			{
				outSince = GSSI.Ui.Ui.Time;
			}
			float num = 30f - (GSSI.Ui.Ui.Time - outSince);
			if (num <= 0f)
			{
				Stop(Loc.T("job.leftcar"), fail: true);
				return;
			}
			Detail = string.Format("{0} {1} {2}", Loc.T("job.backin"), Math.Ceiling(num), Loc.T("hud.sec"));
			if (!AllowOnFoot)
			{
				return;
			}
		}
		else
		{
			outSince = -1f;
		}
		if (EndsAt > 0f && GSSI.Ui.Ui.Time > EndsAt)
		{
			Stop(TimeoutText, fail: true);
		}
		else
		{
			OnTick(p);
		}
	}

	protected void Pay(int money)
	{
		if (money > 0)
		{
			Wallet.Money += money;
			Earned += money;
			Stats.Add("jobmoney", money);
			Gfx.Sound("PURCHASE", "HUD_LIQUOR_STORE_SOUNDSET");
		}
	}

	protected void LevelDone(int money)
	{
		Pay(money);
		Toast.Show(Title, string.Format("{0} {1}", Loc.T("job.leveldone"), Level), new Col(80, 200, 100), $"+${money:N0}");
		Mgr.Progress(this, Level);
		Level++;
		Cleanup();
	}

	protected T Track<T>(T e) where T : Entity
	{
		if (e != null && e.Exists())
		{
			e.IsPersistent = true;
			spawned.Add(e);
		}
		return e;
	}

	protected void Untrack(Entity e)
	{
		spawned.Remove(e);
	}

	protected int Blip(Entity e, int colour, string name, bool route = false)
	{
		int num = Function.Call<int>(Hash.ADD_BLIP_FOR_ENTITY, e);
		Function.Call(Hash.SET_BLIP_COLOUR, num, colour);
		Function.Call(Hash.SET_BLIP_ROUTE, num, route);
		if (route)
		{
			Function.Call(Hash.SET_BLIP_ROUTE_COLOUR, num, colour);
		}
		new Blip(num).Name = name;
		blips.Add(num);
		return num;
	}

	protected int Blip(Vector3 at, int colour, string name, bool route = true)
	{
		int num = BlipReg.Add(Function.Call<int>(Hash.ADD_BLIP_FOR_COORD, at.X, at.Y, at.Z));
		Function.Call(Hash.SET_BLIP_COLOUR, num, colour);
		Function.Call(Hash.SET_BLIP_ROUTE, num, route);
		if (route)
		{
			Function.Call(Hash.SET_BLIP_ROUTE_COLOUR, num, colour);
		}
		new Blip(num).Name = name;
		blips.Add(num);
		return num;
	}

	protected void Unblip(int b)
	{
		if (b != 0)
		{
			new Blip(b).Delete();
			blips.Remove(b);
		}
	}

	protected void Cleanup()
	{
		foreach (int blip in blips)
		{
			new Blip(blip).Delete();
		}
		blips.Clear();
		foreach (Entity item in spawned)
		{
			if (!(item == null) && item.Exists())
			{
				item.AttachedBlip?.Delete();
				item.MarkAsNoLongerNeeded();
			}
		}
		spawned.Clear();
	}

	protected bool RoadSpot(Vector3 from, float minR, float maxR, out Vector3 pos, out float heading, bool hidden = true)
	{
		pos = Vector3.Zero;
		heading = 0f;
		for (int i = 0; i < 24; i++)
		{
			double num = Rnd.NextDouble() * Math.PI * 2.0;
			float num2 = minR + (float)Rnd.NextDouble() * (maxR - minR);
			Vector3 vector = from + new Vector3((float)Math.Cos(num) * num2, (float)Math.Sin(num) * num2, 0f);
			OutputArgument outputArgument = new OutputArgument();
			OutputArgument outputArgument2 = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, vector.X, vector.Y, vector.Z, outputArgument, outputArgument2, 1, 3f, 0f))
			{
				Vector3 result = outputArgument.GetResult<Vector3>();
				if (!(result.DistanceTo2D(from) < minR * 0.6f) && (!hidden || i >= 16 || !Function.Call<bool>(Hash.IS_SPHERE_VISIBLE, result.X, result.Y, result.Z, 3f)))
				{
					pos = result + new Vector3(0f, 0f, 0.5f);
					heading = outputArgument2.GetResult<float>();
					return true;
				}
			}
		}
		return false;
	}

	protected bool TruckSpot(Vector3 from, float minR, float maxR, out Vector3 pos, out float heading, bool hidden = true)
	{
		for (int i = 0; i < 40; i++)
		{
			double num = Rnd.NextDouble() * Math.PI * 2.0;
			float num2 = minR + (float)Rnd.NextDouble() * (maxR - minR);
			Vector3 vector = from + new Vector3((float)Math.Cos(num) * num2, (float)Math.Sin(num) * num2, 0f);
			OutputArgument outputArgument = new OutputArgument();
			OutputArgument outputArgument2 = new OutputArgument();
			if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, vector.X, vector.Y, vector.Z, outputArgument, outputArgument2, 1, 3f, 0f))
			{
				continue;
			}
			Vector3 result = outputArgument.GetResult<Vector3>();
			float result2 = outputArgument2.GetResult<float>();
			if (result.DistanceTo2D(from) < minR * 0.6f)
			{
				continue;
			}
			OutputArgument outputArgument3 = new OutputArgument();
			OutputArgument outputArgument4 = new OutputArgument();
			if ((Function.Call<bool>(NodeProperties, result.X, result.Y, result.Z, outputArgument3, outputArgument4) && ((uint)outputArgument4.GetResult<int>() & 0x4DCu) != 0) || (hidden && i < 28 && Function.Call<bool>(Hash.IS_SPHERE_VISIBLE, result.X, result.Y, result.Z, 4f)))
			{
				continue;
			}
			OutputArgument outputArgument5 = new OutputArgument();
			OutputArgument outputArgument6 = new OutputArgument();
			if (Function.Call<bool>(GroundNormal, result.X, result.Y, result.Z + 2f, outputArgument5, outputArgument6) && outputArgument6.GetResult<Vector3>().Z < 0.975f)
			{
				continue;
			}
			pos = result;
			OutputArgument outputArgument7 = new OutputArgument();
			if (Function.Call<bool>(RoadBoundary, result.X, result.Y, result.Z, result2, outputArgument7))
			{
				Vector3 result3 = outputArgument7.GetResult<Vector3>();
				Vector3 vector2 = new Vector3(result.X - result3.X, result.Y - result3.Y, 0f);
				float num3 = vector2.Length();
				if (num3 > 2.5f && num3 < 15f)
				{
					pos = result3 + vector2 / num3 * 2.2f;
				}
			}
			pos += new Vector3(0f, 0f, 0.5f);
			heading = result2;
			return true;
		}
		return RoadSpot(from, minR, maxR, out pos, out heading, hidden);
	}

	protected Vector3 Kerb(Vector3 node)
	{
		OutputArgument outputArgument = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_SAFE_COORD_FOR_PED, node.X, node.Y, node.Z, true, outputArgument, 16))
		{
			return node;
		}
		return outputArgument.GetResult<Vector3>();
	}

	protected static void StopMarker(Vector3 at, int r = 242, int g = 197, int b = 17)
	{
		Ped character = Game.Player.Character;
		if (!(character == null) && !(character.Position.DistanceTo(at) > 250f))
		{
			Function.Call(Hash.DRAW_MARKER, 1, at.X, at.Y, at.Z - 1.1f, 0f, 0f, 0f, 0f, 0f, 0f, 12f, 12f, 1.4f, r, g, b, 110, false, false, 2, false, null, null, false);
		}
	}

	protected static bool StoppedAt(Vehicle v, Vector3 at, float radius = 6f)
	{
		if (v != null && v.Exists() && v.Position.DistanceTo2D(at) < radius + 1f && Math.Abs(v.Position.Z - at.Z) < 6f)
		{
			return v.Speed < 1.5f;
		}
		return false;
	}

	protected static bool StoppedFor(Vehicle v, Vector3 marker, Ped person, float radius = 6f)
	{
		if (!StoppedAt(v, marker, radius))
		{
			if (person != null && person.Exists())
			{
				return StoppedAt(v, person.Position, 12f);
			}
			return false;
		}
		return true;
	}

	protected static Vector3 RoadBeside(Ped person)
	{
		Vector3 position = person.Position;
		OutputArgument outputArgument = new OutputArgument();
		for (int i = 1; i <= 4 && Function.Call<bool>(Hash.GET_NTH_CLOSEST_VEHICLE_NODE, position.X, position.Y, position.Z, i, outputArgument, 1, 3f, 0f); i++)
		{
			Vector3 result = outputArgument.GetResult<Vector3>();
			if (Math.Abs(result.Z - position.Z) < 4f && result.DistanceTo2D(position) < 30f)
			{
				return result;
			}
		}
		return position;
	}

	protected static Vector3 RoadNear(Vector3 spot)
	{
		OutputArgument outputArgument = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE, spot.X, spot.Y, spot.Z, outputArgument, 1, 3f, 0f))
		{
			return spot;
		}
		return outputArgument.GetResult<Vector3>();
	}

	protected Ped SpawnPed(string model, Vector3 at)
	{
		Model m = new Model(model);
		if (!Spawn.Known(m) || !Spawn.Load(m, 1500))
		{
			return null;
		}
		Ped e = Spawn.Ped(m, at);
		m.MarkAsNoLongerNeeded();
		return Track(e);
	}

	protected Vehicle SpawnVehicle(string model, Vector3 at, float heading)
	{
		Model m = new Model(model);
		if (!Spawn.Known(m) || !Spawn.Load(m, 2000))
		{
			return null;
		}
		Vehicle vehicle = Spawn.Vehicle(m, at, heading);
		m.MarkAsNoLongerNeeded();
		if (vehicle != null && vehicle.Exists())
		{
			Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, vehicle, 5f);
		}
		return Track(vehicle);
	}

	protected static bool Stopped(Vehicle v)
	{
		if (v != null && v.Exists())
		{
			return v.Speed < 1.5f;
		}
		return false;
	}

	protected static void NoWanted()
	{
		if (Game.Player.WantedLevel != 0)
		{
			Function.Call(Hash.CLEAR_PLAYER_WANTED_LEVEL, Game.Player);
			Game.Player.WantedLevel = 0;
		}
	}

	protected static bool ModelIs(Vehicle v, params string[] models)
	{
		if (v == null || !v.Exists())
		{
			return false;
		}
		int hash = v.Model.Hash;
		for (int i = 0; i < models.Length; i++)
		{
			if (StringHash.AtStringHash(models[i]) == (uint)hash)
			{
				return true;
			}
		}
		return false;
	}

	public void ForceStop()
	{
		Stop(Loc.T("act.cancelled"), fail: false);
	}
}
