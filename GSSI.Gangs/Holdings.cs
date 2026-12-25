using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Gangs;

public class Holdings
{
	public static readonly BuildingDef[] Defs = new BuildingDef[8]
	{
		new BuildingDef
		{
			Id = "safehouse",
			Cost = 70
		},
		new BuildingDef
		{
			Id = "garage",
			Cost = 40
		},
		new BuildingDef
		{
			Id = "lab",
			Cost = 40
		},
		new BuildingDef
		{
			Id = "corner",
			Cost = 40
		},
		new BuildingDef
		{
			Id = "laundry",
			Cost = 60
		},
		new BuildingDef
		{
			Id = "lookout",
			Cost = 45
		},
		new BuildingDef
		{
			Id = "armory",
			Cost = 55
		},
		new BuildingDef
		{
			Id = "medic",
			Cost = 50
		}
	};

	private readonly GangWar gw;

	private readonly Dictionary<int, int> laundered = new Dictionary<int, int>();

	private Settings S => gw.S;

	private Territory Map => gw.Map;

	public int TotalStashRes
	{
		get
		{
			if (S != null)
			{
				return ((IEnumerable<int>)Map.DistrictsOf(S.MyGangId, S)).Sum((Func<int, int>)Map.StashRes);
			}
			return 0;
		}
	}

	public int TotalStashMoney
	{
		get
		{
			if (S != null)
			{
				return ((IEnumerable<int>)Map.DistrictsOf(S.MyGangId, S)).Sum((Func<int, int>)Map.StashMoney);
			}
			return 0;
		}
	}

	public Holdings(GangWar gw)
	{
		Holdings holdings = this;
		this.gw = gw;
		gw.Map.OverflowGang = () => gw.S?.MyGangId ?? "";
		gw.Map.OverflowPercent = () => gw.S?.OverflowPercent ?? 20;
		gw.Map.FighterBonus = delegate(int d)
		{
			if (!holdings.Mine(d)) return 0;
			return gw.Map.HasBuilding(d, "safehouse") ? gw.S.SafehouseFighters : 0;
		};
	}

	public const int MergeAt = 10;

	private readonly Dictionary<string, (int at, bool on, List<int> ds, List<Zone> zones)> gangMerged = new Dictionary<string, (int, bool, List<int>, List<Zone>)>();

	public bool Merged => gw.S != null && MergedGang(gw.S.MyGangId);

	public bool MergedGang(string gangId)
	{
		return Lookup(gangId).on;
	}

	public List<Zone> GangZones(string gangId)
	{
		return Lookup(gangId).zones;
	}

	public List<int> GssiDistricts(string gangId)
	{
		var v = Lookup(gangId);
		return v.on ? v.ds : new List<int>();
	}

	public bool InGssi(int d)
	{
		string o = Map.DistrictOwner(d);
		if (o == "") return false;
		var v = Lookup(o);
		return v.on && v.ds.Contains(d);
	}

	public string Join(int d)
	{
		if (!Mine(d)) return Loc.T("bld.ownonly");
		if (!Merged) return "Единая территория появится на " + MergeAt + " районах";
		if (gw.Wars.WarIn(d) != null) return Loc.T("act.war");
		if (gw.S.GssiJoined == null) gw.S.GssiJoined = new List<int>();
		if (!gw.S.GssiJoined.Contains(d)) gw.S.GssiJoined.Add(d);
		gangMerged.Remove(gw.S.MyGangId);
		gw.SaveSettings();
		return null;
	}

	private (int at, bool on, List<int> ds, List<Zone> zones) Lookup(string gangId)
	{
		if (string.IsNullOrEmpty(gangId) || gw.S == null) return (0, false, new List<int>(), new List<Zone>());
		if (gangMerged.TryGetValue(gangId, out var v) && Game.GameTime - v.at < 1000) return v;
		List<int> ds = Map.DistrictsOf(gangId, gw.S);
		if (gangId == gw.S.MyGangId)
		{
			List<int> j = gw.S.GssiJoined ?? (gw.S.GssiJoined = new List<int>());
			List<int> all = Map.AllDistrictsOf(gangId);
			bool changed = j.RemoveAll((int x) => !all.Contains(x)) > 0;
			List<int> joined = ds.Where(j.Contains).ToList();
			if (joined.Count < MergeAt && ds.Count >= MergeAt)
			{

				foreach (int x in ds) if (!j.Contains(x)) j.Add(x);
				joined = ds.ToList();
				changed = true;
				Toast.Show("Единая территория", "У вас " + ds.Count + " районов — они объединены в одну территорию", new Col(242, 197, 17));
			}
			if (changed) gw.SaveSettings();
			ds = joined;
		}
		var zones = new List<Zone>();
		foreach (int d in ds) zones.AddRange(Map.DistrictZones(d));
		v = (Game.GameTime, ds.Count >= MergeAt, ds, zones);
		gangMerged[gangId] = v;
		return v;
	}

	public int Count(string id)
	{
		if (gw.S == null || string.IsNullOrEmpty(gw.S.MyGangId)) return 0;
		return GssiDistricts(gw.S.MyGangId).Count(d => Map.HasBuilding(d, id));
	}

	public int Slots(int d) => S.MaxBuildings;

	private bool Mine(int d)
	{
		if (gw.S != null && !string.IsNullOrEmpty(gw.S.MyGangId))
		{
			return Map.DistrictOwner(d) == gw.S.MyGangId;
		}
		return false;
	}

	public int CostOf(string id)
	{
		if (!S.BuildingCost.TryGetValue(id, out var value))
		{
			return Defs.First((BuildingDef b) => b.Id == id).Cost;
		}
		return value;
	}

	public bool Has(Vector3 at, string id)
	{
		Zone zone = Map.ZoneAt(at, S);
		if (zone != null && Mine(zone.District))
		{
			return Map.HasBuilding(zone.District, id);
		}
		return false;
	}

	public bool Has(int d, string id)
	{
		if (Mine(d))
		{
			return Map.HasBuilding(d, id);
		}
		return false;
	}

	public string CantBuild(int d, string id)
	{
		if (!Mine(d))
		{
			return Loc.T("bld.ownonly");
		}
		if (Map.HasBuilding(d, id))
		{
			return Loc.T("bld.built");
		}
		if (Map.Buildings(d).Count >= Slots(d))
		{
			return string.Format("{0} {1}", Loc.T("bld.full"), Slots(d));
		}
		if (gw.Wars.WarIn(d) != null)
		{
			return Loc.T("act.war");
		}
		if (Map.TotalResources(S.MyGangId, S) < CostOf(id))
		{
			return Loc.T("dip.nores");
		}
		return null;
	}

	public string SetTotal(string id, int want)
	{
		List<int> ds = GssiDistricts(S.MyGangId).Where((int d) => gw.Wars.WarIn(d) == null).ToList();
		want = Math.Max(0, Math.Min(ds.Count, want));
		List<int> have = ds.Where((int d) => Map.HasBuilding(d, id)).ToList();
		int cost = CostOf(id);
		string name = Loc.T("bld." + id);
		if (want > have.Count)
		{
			int need = want - have.Count, made = 0;
			foreach (int d in ds.Where((int d) => !Map.HasBuilding(d, id) && Map.Buildings(d).Count < Slots(d)).OrderBy((int d) => Map.Buildings(d).Count))
			{
				if (made >= need) break;
				if (!Map.SpendResources(S.MyGangId, cost, S)) break;
				Map.AddBuilding(d, id);
				made++;
			}
			if (made > 0)
			{
				Stats.Add("buildings", made);
				gw.Politics.AddAuthority(made);
				gw.Politics.Chronicle(Loc.T("bld.done") + ": " + name + " ×" + made, 15910161);
			}
			int now = have.Count + made;
			return made == need ? (name + ": теперь " + now) : (name + ": построено " + made + " из " + need + " — не хватило ресурсов (" + cost + " за штуку) или мест");
		}
		if (want < have.Count)
		{
			int drop = have.Count - want;
			foreach (int d in have.OrderByDescending((int d) => Map.Buildings(d).Count).Take(drop))
			{
				Map.RemoveBuilding(d, id);
				Map.AdjustStash(d, cost / 2, 0, save: false);
			}
			Map.Save();
			return name + ": убрано " + drop + ", теперь " + want + " (половина ресурсов вернулась в общак)";
		}
		return name + ": уже " + want;
	}

	public string Build(int d, string id)
	{
		string text = CantBuild(d, id);
		if (text != null)
		{
			return text;
		}
		Map.SpendResources(S.MyGangId, CostOf(id), S);
		Map.AddBuilding(d, id);
		Stats.Add("buildings", 1L);
		gw.Politics.AddAuthority(1f);
		Toast.Show(Loc.T("bld.done"), Loc.T("bld." + id), new Col(242, 197, 17), Map.AreaName(d));
		gw.Politics.Chronicle(Loc.T("bld.done") + ": " + Loc.T("bld." + id) + " — " + Map.AreaName(d), 15910161);
		return null;
	}

	public int MoveToDistrict(int d, int amount)
	{
		if (!Mine(d))
		{
			return 0;
		}
		amount = Math.Min(amount, 100 - Map.Resources(d));
		int num = 0;
		foreach (int item in (from x in Map.DistrictsOf(S.MyGangId, S)
			orderby (x != d) ? 1 : 0
			select x).ThenByDescending(Map.StashRes))
		{
			if (num >= amount)
			{
				break;
			}
			int num2 = Math.Min(Map.StashRes(item), amount - num);
			if (num2 > 0)
			{
				Map.AdjustStash(item, -num2, 0, save: false);
				num += num2;
			}
		}
		if (num > 0)
		{
			Map.AdjustResources(d, num);
		}
		return num;
	}

	public int TakeMoney()
	{
		int num = 0;
		foreach (int item in Map.DistrictsOf(S.MyGangId, S))
		{
			int num2 = Map.StashMoney(item);
			if (num2 > 0)
			{
				num += num2;
				Map.AdjustStash(item, 0, -num2, save: false);
			}
		}
		Map.Save();
		if (num > 0)
		{
			Wallet.Money += num;
			Stats.Add("stashmoney", num);
		}
		return num;
	}

	public int SellStash(int amount)
	{
		int num = 0;
		foreach (int item in Map.DistrictsOf(S.MyGangId, S).OrderByDescending(Map.StashRes))
		{
			int num2 = Math.Min(Map.StashRes(item), amount - num);
			if (num2 > 0)
			{
				Map.AdjustStash(item, -num2, 0, save: false);
				num += num2;
			}
		}
		Map.Save();
		if (num > 0)
		{
			Wallet.Money += num * S.SellPrice;
		}
		return num;
	}

	public int LaunderLeft(int d)
	{
		if (!Has(d, "laundry"))
		{
			return 0;
		}
		int value;
		int val = Math.Max(0, S.LaunderCap - (laundered.TryGetValue(d, out value) ? value : 0));
		int val2 = Math.Max(0, S.LaunderGangCap - laundered.Values.Sum());
		return Math.Min(val, val2);
	}

	public string Launder(int d, int amount)
	{
		if (!Has(d, "laundry"))
		{
			return Loc.T("bld.needlaundry");
		}
		amount = Math.Min(Math.Min(amount, LaunderLeft(d)), 100 - Map.Resources(d));
		if (amount <= 0)
		{
			return Loc.T("bld.laundry.cap");
		}
		int num = amount * S.LaunderPrice;
		if (Wallet.Money < num)
		{
			return Loc.T("trade.nomoney");
		}
		Wallet.Money -= num;
		laundered[d] = (laundered.TryGetValue(d, out var value) ? value : 0) + amount;
		Map.AdjustResources(d, amount);
		Stats.Add("laundered", amount);
		return null;
	}

	public void OnResourceTick()
	{
		laundered.Clear();
		if (S == null || string.IsNullOrEmpty(S.MyGangId))
		{
			return;
		}
		foreach (int item in Map.DistrictsOf(S.MyGangId, S))
		{
			if (Map.HasBuilding(item, "corner"))
			{
				Map.AdjustStash(item, 0, S.CornerMoney, save: false);
			}
		}
		Map.Save();
	}

	public int LabIncome(int d)
	{
		if (!Has(d, "lab"))
		{
			return 0;
		}
		return S.LabIncome;
	}

	public float DrainFactor(int d)
	{
		if (!Has(d, "medic"))
		{
			return 1f;
		}
		return 1f - (float)S.MedicShare / 100f;
	}

	public float GarageBonus(Vector3 at)
	{
		if (!Has(at, "garage"))
		{
			return 0f;
		}
		return (float)S.GarageBonus / 100f;
	}
}
