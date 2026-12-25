using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Gangs;

public class Economy
{
	private static readonly (string model, int amount)[] VanModels = new(string, int)[10]
	{
		("minivan", 5),
		("paradise", 6),
		("youga", 7),
		("rumpo", 8),
		("burrito3", 9),
		("speedo", 9),
		("pony", 10),
		("boxville2", 12),
		("benson", 14),
		("mule", 15)
	};

	private const int VanSprite = 477;

	private const float VanKeepDistance = 700f;

	private readonly GangWar gw;

	private readonly Random rnd = new Random();

	private readonly List<ResourceVan> vans = new List<ResourceVan>();

	private readonly Dictionary<int, float> lastVanSpawn = new Dictionary<int, float>();

	private float nextVanTry;

	private float cashCarry;

	private Settings S => gw.S;

	private Territory Map => gw.Map;

	public ResourceVan Carried { get; private set; }

	public int UnloadDistrict { get; private set; }

	public int IncomePerHour
	{
		get
		{
			if (!string.IsNullOrEmpty(S.MyGangId) && Map.Loaded)
			{
				return (int)((float)(Map.DistrictsOf(S.MyGangId, S).Sum((int d) => Map.Resources(d)) * S.IncomePerResource) * Difficulty.Income);
			}
			return 0;
		}
	}

	public Economy(GangWar gw)
	{
		this.gw = gw;
	}

	public void Tick(Ped player, Zone zone)
	{
		Drift();
		Income();
		if (player == null || !player.Exists() || player.IsDead)
		{
			Carried = null;
			UnloadDistrict = 0;
		}
		else
		{
			SpawnVans(player, zone);
			UpdateVans(player);
			UnloadDistrict = ((Carried != null && zone != null && zone.Gang != "" && zone.Gang == S.MyGangId) ? zone.District : 0);
		}
	}

	private void Drift()
	{
		if (S.NextResourceTick <= 0f)
		{
			S.NextResourceTick = S.PlayTime + S.ResourceTickMinutes * 60f;
		}
		if (S.PlayTime < S.NextResourceTick)
		{
			return;
		}
		S.NextResourceTick = S.PlayTime + S.ResourceTickMinutes * 60f;
		int num = 0;
		foreach (int item in Map.DistrictIds.ToList())
		{
			string text = Map.DistrictOwner(item);
			if (!(text == ""))
			{
				int delta;
				if (text == S.MyGangId)
				{
					delta = rnd.Next(S.OwnIncomeMin, Math.Max(S.OwnIncomeMin, S.OwnIncomeMax) + 1);
				}
				else if (rnd.NextDouble() < (double)S.ResourceGrowChance)
				{
					bool num2 = Map.Resources(item) >= S.SlowGrowAbove;
					int num3 = (num2 ? S.SlowGrowMin : S.ResourceGrowMin);
					int val = (num2 ? S.SlowGrowMax : S.ResourceGrowMax);
					delta = rnd.Next(num3, Math.Max(num3, val) + 1);
				}
				else
				{
					delta = -rnd.Next(0, S.ResourceLossMax + 1);
				}
				delta = gw.Politics.AdjustDrift(item, text, delta) + gw.Holdings.LabIncome(item);
				Map.AdjustResources(item, delta, save: false);
				num++;
			}
		}
		gw.Politics.OnResourceTick();
		gw.Holdings.OnResourceTick();
		Map.Save();
		gw.SaveSettings();
		Log.Write($"Resources drifted in {num} enemy districts.");
	}

	private void Income()
	{
		if (!(S.PlayTime < S.NextCashTick))
		{
			S.NextCashTick = S.PlayTime + 60f;
			cashCarry += (float)IncomePerHour / 60f;
			int num = (int)cashCarry;
			if (num > 0)
			{
				cashCarry -= num;
				S.CashBox += num;
				S.CashEarned += num;
				Stats.Max("cashearned", S.CashEarned);
			}
		}
	}

	public int CollectCash()
	{
		int cashBox = S.CashBox;
		if (cashBox <= 0)
		{
			return 0;
		}
		Wallet.Money += cashBox;
		S.CashBox = 0;
		gw.SaveSettings();
		Gfx.Sound("PURCHASE", "HUD_LIQUOR_STORE_SOUNDSET");
		Log.Write($"Cash box collected: ${cashBox}.");
		return cashBox;
	}

	public string BuyResources(int district, int n)
	{
		if (Map.DistrictOwner(district) != S.MyGangId || string.IsNullOrEmpty(S.MyGangId))
		{
			return Loc.T("cost.notyours");
		}
		n = Math.Min(n, 100 - Map.Resources(district));
		if (n <= 0)
		{
			return Loc.T("cost.full");
		}
		int num = n * S.ResourceBuyPrice;
		if (Wallet.Money < num)
		{
			return string.Format("{0} (${1:N0})", Loc.T("trade.nomoney"), num);
		}
		Wallet.Money -= num;
		Map.AdjustResources(district, n, save: false);
		Map.Save();
		Stats.Add("resbought", n);
		Gfx.Sound("PURCHASE", "HUD_LIQUOR_STORE_SOUNDSET");
		Log.Write($"Bought {n} resources into district {district} for ${num}.");
		return null;
	}

	private void SpawnVans(Ped player, Zone zone)
	{
		if (zone == null || zone.Gang == "" || zone.Gang == S.MyGangId || GSSI.Ui.Ui.Time < nextVanTry)
		{
			return;
		}
		nextVanTry = GSSI.Ui.Ui.Time + 1f;
		int d = zone.District;
		if (gw.Wars.WarIn(d) != null || Map.Resources(d) < 5 || (lastVanSpawn.TryGetValue(d, out var value) && S.PlayTime - value < S.VanRespawnMinutes * 60f && vans.Count((ResourceVan v) => v.SourceDistrict == d) == 0) || vans.Count((ResourceVan v) => v.SourceDistrict == d) >= S.VansPerDistrict)
		{
			return;
		}

		if (vans.Any((ResourceVan v) => !v.Stolen && v.Gang == zone.Gang))
		{
			return;
		}
		Gang gang = S.Find(zone.Gang);
		if (gang == null || gw.Politics.CarsBurned(gang.Id))
		{
			return;
		}
		List<Zone> zones = Map.DistrictZones(d);
		Vector2 position = new Vector2(player.Position.X, player.Position.Y);
		for (int i = 0; i < 6; i++)
		{
			Vector2 vector = RandomPoint(zones);
			float num = vector.DistanceTo(position);
			if (num < 60f || num > 220f)
			{
				continue;
			}
			OutputArgument outputArgument = new OutputArgument();
			OutputArgument outputArgument2 = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, vector.X, vector.Y, player.Position.Z, outputArgument, outputArgument2, 1, 3f, 0f))
			{
				Vector3 result = outputArgument.GetResult<Vector3>();
				float result2 = outputArgument2.GetResult<float>();
				float num2 = (result2 - 90f) * (float)Math.PI / 180f;
				Vector3 vector2 = new Vector3(result.X - (float)Math.Sin(num2) * 5f, result.Y + (float)Math.Cos(num2) * 5f, result.Z + 0.5f);
				if (GangAi.InZones(zones, vector2) && Spawn(gang, d, vector2, result2))
				{
					lastVanSpawn[d] = S.PlayTime;
					break;
				}
			}
		}
	}

	private Vector2 RandomPoint(List<Zone> zones)
	{
		Zone zone = zones[rnd.Next(zones.Count)];
		return new Vector2(zone.X1 + (float)rnd.NextDouble() * (zone.X2 - zone.X1), zone.Y1 + (float)rnd.NextDouble() * (zone.Y2 - zone.Y1));
	}

	private bool Spawn(Gang gang, int district, Vector3 pos, float heading)
	{
		(string, int) tuple = VanModels[rnd.Next(VanModels.Length)];
		Model m = new Model(tuple.Item1);
		if (!GSSI.Core.Spawn.Known(m) || !m.IsVehicle || !GSSI.Core.Spawn.Load(m))
		{
			return false;
		}
		Vehicle vehicle = GSSI.Core.Spawn.Vehicle(m, pos, heading);
		m.MarkAsNoLongerNeeded();
		if (vehicle == null || !vehicle.Exists())
		{
			return false;
		}
		vehicle.IsPersistent = true;
		Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, vehicle, 5f);
		Function.Call(Hash.SET_VEHICLE_CUSTOM_PRIMARY_COLOUR, vehicle, gang.R, gang.G, gang.B);
		Function.Call(Hash.SET_VEHICLE_CUSTOM_SECONDARY_COLOUR, vehicle, gang.R / 3, gang.G / 3, gang.B / 3);
		ResourceVan resourceVan = new ResourceVan
		{
			Vehicle = vehicle,
			Amount = tuple.Item2,
			SourceDistrict = district,
			Gang = gang.Id
		};
		resourceVan.Blip = Function.Call<int>(Hash.ADD_BLIP_FOR_ENTITY, vehicle);
		Function.Call(Hash.SET_BLIP_SPRITE, resourceVan.Blip, 477);
		Function.Call(Hash.SET_BLIP_COLOUR, resourceVan.Blip, (gang.Color << 8) | 0xFF);
		Function.Call(Hash.SET_BLIP_SCALE, resourceVan.Blip, 0.85f);
		new Blip(resourceVan.Blip).Name = string.Format("{0} ({1})", Loc.T("eco.vanblip"), resourceVan.Amount);
		vans.Add(resourceVan);
		Log.Write($"Cargo van {tuple.Item1} ({resourceVan.Amount}) for {gang.Id} in district {district}.");
		return true;
	}

	private void UpdateVans(Ped player)
	{
		Carried = null;
		foreach (ResourceVan item in vans.ToList())
		{
			if (item.Vehicle == null || !item.Vehicle.Exists() || item.Vehicle.IsDead)
			{
				Remove(item, deleteVehicle: true);
			}
			else if (player.IsInVehicle() && player.CurrentVehicle.Handle == item.Vehicle.Handle && item.Vehicle.Driver != null && item.Vehicle.Driver.Handle == player.Handle)
			{
				Carried = item;
				if (!item.Stolen)
				{
					item.Stolen = true;
					Session active = gw.Ai.Active;
					if (active != null && active.District == item.SourceDistrict && active.GangId == item.Gang && item.Gang != S.MyGangId)
					{
						gw.Ai.MakeHostile(item.SourceDistrict);
					}
					Function.Call(Hash.SET_VEHICLE_HAS_BEEN_OWNED_BY_PLAYER, item.Vehicle, true);
					Gang gang = S.Find(item.Gang);
					Toast.Show(Loc.T("eco.stolen"), string.Format("{0} {1}", item.Amount, Loc.T("eco.res")), Col.Rgb(gang?.Color ?? 16777215), Loc.T("eco.stolen.note"));
				}
			}
			else if (!item.Stolen && item.Vehicle.Position.DistanceTo(player.Position) > 450f)
			{
				Remove(item, deleteVehicle: true);
			}
		}

		foreach (var grp in vans.Where((ResourceVan v) => !v.Stolen && v.Vehicle != null && v.Vehicle.Exists()).GroupBy((ResourceVan v) => v.Gang).ToList())
		{
			foreach (ResourceVan extra in grp.OrderBy((ResourceVan v) => v.Vehicle.Position.DistanceTo(player.Position)).Skip(1).ToList())
			{
				if (extra.Vehicle.Position.DistanceTo(player.Position) > 120f)
				{
					Log.Write("gang van: лишний фургон банды " + extra.Gang + " убран (у банды только один)");
					Remove(extra, deleteVehicle: true);
				}
			}
		}
	}

	public bool TryUnload()
	{
		if (Carried == null || UnloadDistrict == 0)
		{
			return false;
		}
		ResourceVan carried = Carried;
		int num = Map.AdjustResources(UnloadDistrict, carried.Amount, save: false);
		if (Map.DistrictOwner(carried.SourceDistrict) == carried.Gang)
		{
			Map.AdjustResources(carried.SourceDistrict, -carried.Amount, save: false);
		}
		Map.Save();
		Gang gang = S.Find(S.MyGangId);
		Toast.Show(Loc.T("eco.unloaded"), string.Format("+{0} {1}", num, Loc.T("eco.res")), Col.Rgb(gang?.Color ?? 16777215), $"{Map.AreaName(UnloadDistrict)}: {Map.Resources(UnloadDistrict)}/100");
		Gfx.Sound("PICK_UP");
		Log.Write($"Unloaded {carried.Amount} resources from district {carried.SourceDistrict} to {UnloadDistrict}.");
		Remove(carried, deleteVehicle: false);
		Carried = null;
		return true;
	}

	private void Remove(ResourceVan van, bool deleteVehicle)
	{
		new Blip(van.Blip).Delete();
		if (van.Vehicle != null && van.Vehicle.Exists())
		{
			if (deleteVehicle && !van.Stolen && !van.Vehicle.IsOnScreen)
			{
				van.Vehicle.Delete();
			}
			else
			{
				van.Vehicle.MarkAsNoLongerNeeded();
			}
		}
		vans.Remove(van);
	}

	public void Shutdown()
	{
		foreach (ResourceVan item in vans.ToList())
		{
			Remove(item, deleteVehicle: true);
		}
	}
}
