using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Gangs;

public class GangWar
{
	private const string SettingsFile = "settings.json";

	private readonly List<(float at, int delta)> ledger = new List<(float, int)>();

	private float nextMapSave;

	private string lastOwner;

	private float nextZoneCheck;

	private float saveAt = -1f;

	private Zone currentZone;

	public Settings S { get; private set; }

	public Territory Map { get; } = new Territory();

	public GangAi Ai { get; }

	public WarManager Wars { get; }

	public Economy Economy { get; }

	public Possession Possession { get; }

	public Missions Missions { get; }

	public HitSquad Hitmen { get; }

	public Politics Politics { get; }

	public Holdings Holdings { get; }

	public GssiRaids Raids { get; }

	public GssiCouriers Couriers { get; }

	public GssiSpecOps SpecOps { get; }

	public Crew Crew { get; }

	public Graffiti Graffiti { get; }

	public StreetMission Street { get; }

	public Federals Feds { get; }

	public KillStreaks Streaks { get; }

	public bool Endgame => Politics.D.FinaleShown;

	public int IncomeLastHour => ledger.Where(((float at, int delta) e) => e.delta > 0 && S.PlayTime - e.at <= 3600f).Sum(((float at, int delta) e) => e.delta);

	public int ExpenseLastHour => -ledger.Where(((float at, int delta) e) => e.delta < 0 && S.PlayTime - e.at <= 3600f).Sum(((float at, int delta) e) => e.delta);

	public bool Enabled => S.GangWarEnabled;

	public Zone CurrentZone => currentZone;

	public static GangWar Current { get; private set; }

	public GangWar()
	{
		Current = this;
		Ai = new GangAi(this);
		Wars = new WarManager(this);
		Economy = new Economy(this);
		Possession = new Possession(this);
		Missions = new Missions(this);
		Hitmen = new HitSquad(this);
		Politics = new Politics(this);
		Holdings = new Holdings(this);
		Raids = new GssiRaids(this);
		Couriers = new GssiCouriers(this);
		SpecOps = new GssiSpecOps(this);
		Crew = new Crew(this);
		Graffiti = new Graffiti(this);
		Street = new StreetMission(this);
		Feds = new Federals(this);
		Streaks = new KillStreaks(this);
		Map.ResourcesChanged += delegate(string gang, int delta)
		{
			if (S != null && !(gang != S.MyGangId) && !string.IsNullOrEmpty(gang))
			{
				ledger.Add((S.PlayTime, delta));
				ledger.RemoveAll(((float at, int delta) e) => S.PlayTime - e.at > 3600f);
			}
		};
	}

	private void StopAll()
	{
		Possession.Shutdown();
		Feds.Shutdown();
		Politics.AbortMission();
		Crew.Shutdown();
		Graffiti.Shutdown();
		Street.Shutdown();
		Missions.Cancel();
		Hitmen.Cancel();
		Economy.Shutdown();
		Wars.HideSkulls();
		Ai.ReleaseAll();
	}

	public void SaveSettings()
	{
		Storage.Save("settings.json", S);
	}

	public void Init()
	{
		Log.Write("Startup:   settings");
		S = Storage.Load<Settings>("settings.json") ?? new Settings();
		Normalize();
		Storage.Save("settings.json", S);
		Log.Write("Startup:   politics");
		Politics.Load();
		Log.Write("Startup:   crew");
		Crew.Load();
		Log.Write("Startup:   graffiti");
		Graffiti.Load();
		Log.Write("Startup:   gang war switch is " + (S.GangWarEnabled ? "on" : "off"));
		if (S.GangWarEnabled)
		{
			Activate();
		}
		Function.Call(Hash.UNLOCK_MINIMAP_ANGLE);
	}

	private void Normalize()
	{
		Difficulty.S = S;
		if (Array.IndexOf(Difficulty.All, S.Difficulty) < 0)
		{
			S.Difficulty = "normal";
		}
		if (S.IncomePerResource <= 0)
		{
			Settings settings = new Settings();
			S.IncomePerResource = settings.IncomePerResource;
			S.ResourceBuyPrice = settings.ResourceBuyPrice;
			S.CrewTrainPrice = settings.CrewTrainPrice;
			S.CouncilTrainPrice = settings.CouncilTrainPrice;
			S.FedIntervalMinutes = settings.FedIntervalMinutes;
			S.FedChance = settings.FedChance;
			S.FedDefendMinutes = settings.FedDefendMinutes;
			S.FedRetakeMinutes = settings.FedRetakeMinutes;
		}
		if (S.Gangs == null)
		{
			S.Gangs = new List<Gang>();
		}
		if (string.IsNullOrEmpty(S.MenuKey))
		{
			S.MenuKey = "F3";
		}
		if (S.MyGangId == null)
		{
			S.MyGangId = "";
		}
		if (S.ZoneMin < 20f)
		{
			S.ZoneMin = 60f;
		}
		if (S.DistrictSize < 150)
		{
			S.DistrictSize = 400;
		}
		if (S.SpawnFarthest < 40)
		{
			S.SpawnFarthest = 100;
		}
		if (S.BrawlMinutes < 1)
		{
			S.BrawlMinutes = 6;
		}
		if (S.ZoneMax < S.ZoneMin * 2f)
		{
			S.ZoneMax = Math.Max(250f, S.ZoneMin * 2f);
		}
		if (S.MapBlipMax < S.ZoneMax)
		{
			S.MapBlipMax = Math.Max(600f, S.ZoneMax);
		}
		S.MapAlpha = Math.Max(20, Math.Min(255, S.MapAlpha));
		if (S.SpawnMax <= 0)
		{
			S.SpawnMin = 10;
			S.SpawnMax = 40;
		}
		S.SpawnMin = Math.Max(0, Math.Min(S.SpawnMin, S.SpawnMax));
		if (S.RadarBlipMax < 50f)
		{
			S.RadarBlipMax = 200f;
		}
		if (S.RadarRotationSign != 1)
		{
			S.RadarRotationSign = -1;
		}
		if (S.NoticeSeconds <= 0f)
		{
			S.NoticeSeconds = 15f;
		}
		if (S.ReturnSeconds <= 0f)
		{
			S.ReturnSeconds = 30f;
		}
		if (S.OwnTurfWantedDelay <= 0f)
		{
			S.OwnTurfWantedDelay = 45f;
		}
		if (S.WarIntervalMinutes <= 0f)
		{
			S.WarIntervalMinutes = 10f;
		}
		if (S.WarChance <= 0f)
		{
			S.WarChance = 0.25f;
		}
		if (S.WarMinutes <= 0f)
		{
			S.WarMinutes = 3f;
		}
		if (S.RaidMax <= 0)
		{
			S.RaidMin = 5;
			S.RaidMax = 12;
		}
		if (S.RespawnMinutes <= 0f)
		{
			S.RespawnMinutes = 20f;
		}
		if (S.NeutralCaptureSeconds <= 0f)
		{
			S.NeutralCaptureSeconds = 90f;
		}
		if (S.NeutralMinCompanions <= 0)
		{
			S.NeutralMinCompanions = 2;
		}
		if (S.InvasionChance <= 0f)
		{
			S.InvasionChance = 0.25f;
		}
		if (S.InvasionMax <= 0)
		{
			S.InvasionMin = 3;
			S.InvasionMax = 10;
		}
		if (S.MaxCompanions <= 0)
		{
			S.MaxCompanions = 3;
		}
		if (S.ResourceTickMinutes <= 0f)
		{
			S.ResourceTickMinutes = 60f;
		}
		if (S.ResourceGrowMax <= 0)
		{
			S.ResourceGrowMin = 5;
			S.ResourceGrowMax = 10;
			S.ResourceLossMax = 5;
			S.ResourceGrowChance = 0.7f;
		}
		if (S.VanRespawnMinutes <= 0f)
		{
			S.VanRespawnMinutes = 30f;
			S.VansPerDistrict = 2;
		}
		if (S.PossessHealth <= 0)
		{
			S.PossessHealth = 400;
		}
		if (string.IsNullOrEmpty(S.UnloadKey))
		{
			S.UnloadKey = "G";
		}
		if (S.ActionLastRun == null)
		{
			S.ActionLastRun = new Dictionary<string, float>();
		}
		if (S.ActionCooldownMinutes <= 0f)
		{
			S.ActionCooldownMinutes = 30f;
			S.BrawlSide = 30;
			S.BrawlHpBonus = 20;
			S.BrawlReward = 25;
			S.NegotiationChance = 35;
			S.NegotiationReward = 10;
			S.RaidEnemies = 40;
			S.RaidReward = 25;
			S.CarMinutes = 3f;
			S.CarReward = 8;
			S.CarPenalty = 10;
			S.DealTarget = 8;
			S.DealRisk = 15;
			S.DealMinutes = 8f;
			S.DealDrain = 35;
			S.DealReward = 15;
		}
		if (S.TraderRep == null)
		{
			S.TraderRep = new Dictionary<string, float>();
		}
		if (S.TraderVolume == null)
		{
			S.TraderVolume = new Dictionary<string, int>();
		}
		if (S.TraderHospitalUntil == null)
		{
			S.TraderHospitalUntil = new Dictionary<string, float>();
		}
		if (S.TraderRepRate <= 0)
		{
			S.TraderRepRate = 100;
			S.TraderRepPerDealCap = 4;
			S.TraderHaggleMax = 30;
			S.TraderHospitalMinutes = 60f;
			S.TraderWeaponRep = 50;
			S.TraderVehicleRep = 90;
		}
		if (S.HitIntervalMinutes <= 0f)
		{
			S.HitIntervalMinutes = 20f;
			S.HitChance = 25;
			S.HitCarsMax = 3;
			S.HitRewardMin = 10;
			S.HitRewardMax = 30;
		}
		if (S.ExpansionIntervalMinutes <= 0f)
		{
			S.ExpansionIntervalMinutes = 20f;
			S.ExpansionChance = 0.35f;
			S.NeutralCost = 30;
			S.AttackCost = 10;
		}
		if (string.IsNullOrEmpty(S.PossessKey))
		{
			S.PossessKey = "J";
		}
		if (string.IsNullOrEmpty(S.GraffitiKey))
		{
			S.GraffitiKey = "K";
		}
		if (S.LiveMinutes <= 0)
		{
			S.LiveMinutes = 20;
		}
		if (S.SprayCanPrice <= 0)
		{
			S.SprayCanPrice = 150;
		}
		if (string.IsNullOrEmpty(S.InventoryKey))
		{
			S.InventoryKey = "I";
		}
		if (S.FireSeconds <= 0f)
		{
			S.FireSeconds = 30f;
		}
		if (S.PowerAuthority == null)
		{
			S.PowerAuthority = new Dictionary<string, int>();
		}
		if (S.PowerCooldown == null)
		{
			S.PowerCooldown = new Dictionary<string, int>();
		}
		PowerDef[] defs = GangPowers.Defs;
		foreach (PowerDef powerDef in defs)
		{
			if (!S.PowerAuthority.ContainsKey(powerDef.Id))
			{
				S.PowerAuthority[powerDef.Id] = powerDef.Authority;
			}
			if (!S.PowerCooldown.ContainsKey(powerDef.Id))
			{
				S.PowerCooldown[powerDef.Id] = powerDef.Cooldown;
			}
		}
		if (S.BuildingCost == null)
		{
			S.BuildingCost = new Dictionary<string, int>();
		}
		BuildingDef[] defs2 = Holdings.Defs;
		foreach (BuildingDef buildingDef in defs2)
		{
			if (!S.BuildingCost.ContainsKey(buildingDef.Id))
			{
				S.BuildingCost[buildingDef.Id] = buildingDef.Cost;
			}
		}
		if (S.CrewAuthorityStep <= 0)
		{
			Settings settings2 = new Settings();
			S.CrewAuthorityStep = settings2.CrewAuthorityStep;
			S.CrewExtraMax = settings2.CrewExtraMax;
			S.CrewHospitalMinutes = settings2.CrewHospitalMinutes;
			S.CrewLifePrice = settings2.CrewLifePrice;
			S.CanDropChance = settings2.CanDropChance;
			S.GraffitiAuthorityX10 = settings2.GraffitiAuthorityX10;
		}
		if (S.MaxBuildings <= 0)
		{
			Settings settings3 = new Settings();
			S.MaxBuildings = settings3.MaxBuildings;
			S.OverflowPercent = settings3.OverflowPercent;
			S.SafehouseFighters = settings3.SafehouseFighters;
			S.GarageBonus = settings3.GarageBonus;
			S.LabIncome = settings3.LabIncome;
			S.CornerMoney = settings3.CornerMoney;
			S.LaunderPrice = settings3.LaunderPrice;
			S.LaunderCap = settings3.LaunderCap;
			S.LookoutBonus = settings3.LookoutBonus;
			S.MedicShare = settings3.MedicShare;
			S.SellPrice = settings3.SellPrice;
		}
		if (S.StashCash <= 0)
		{
			Settings settings4 = new Settings();
			S.StashCash = settings4.StashCash;
			S.DrugsMax = settings4.DrugsMax;
			S.SquadSize = settings4.SquadSize;
			S.SquadDelay = settings4.SquadDelay;
			S.BodyguardMinutes = settings4.BodyguardMinutes;
			S.StrikeDamage = settings4.StrikeDamage;
			S.LeaderTribute = settings4.LeaderTribute;
		}
		if (S.EventIntervalMinutes <= 0f)
		{
			Settings settings5 = new Settings();
			S.EventIntervalMinutes = settings5.EventIntervalMinutes;
			S.EventChance = settings5.EventChance;
			S.EventExpireMinutes = settings5.EventExpireMinutes;
			S.NewsGapMinutes = settings5.NewsGapMinutes;
			S.OpinionDecay = settings5.OpinionDecay;
			S.WarOpinion = settings5.WarOpinion;
			S.TruceCost = settings5.TruceCost;
			S.TruceMinutes = settings5.TruceMinutes;
			S.PactCost = settings5.PactCost;
			S.PactMinutes = settings5.PactMinutes;
			S.AllianceOpinion = settings5.AllianceOpinion;
			S.AllianceAuthority = settings5.AllianceAuthority;
			S.BribeCost = settings5.BribeCost;
			S.BribeOpinion = settings5.BribeOpinion;
			S.TributeAmount = settings5.TributeAmount;
			S.VassalShare = settings5.VassalShare;
			S.BusinessIncome = settings5.BusinessIncome;
			S.VendettaKillX100 = settings5.VendettaKillX100;
			S.DiploCooldownMinutes = settings5.DiploCooldownMinutes;
			S.SchemeTime = settings5.SchemeTime;
			S.AiSchemeChance = settings5.AiSchemeChance;
			S.CouncilCost = settings5.CouncilCost;
			S.RewardCost = settings5.RewardCost;
			S.LoyaltyDrift = settings5.LoyaltyDrift;
			S.CouncilEffect = settings5.CouncilEffect;
			S.AuthorityGain = settings5.AuthorityGain;
			S.AssassinMinutes = settings5.AssassinMinutes;
			S.AiDiplomacyChance = settings5.AiDiplomacyChance;
		}
		if (S.DeletedGangs == null)
		{
			S.DeletedGangs = new List<string>();
		}
		List<Gang> list = Lore.DefaultGangs();
		foreach (Gang lore in list)
		{
			if (S.Find(lore.Id) == null && !S.DeletedGangs.Contains(lore.Id))
			{
				S.Gangs.Insert(Math.Min(S.Gangs.Count, list.FindIndex((Gang g) => g.Id == lore.Id)), lore);
			}
		}
		foreach (Gang g3 in S.Gangs)
		{
			Gang gang = list.FirstOrDefault((Gang d) => d.Id == g3.Id);
			if (g3.Skins == null)
			{
				g3.Skins = new List<string>();
			}
			if (g3.HomeZones == null)
			{
				g3.HomeZones = gang?.HomeZones ?? new List<string>();
			}
			if (g3.WorldZones == null)
			{
				g3.WorldZones = gang?.WorldZones ?? new List<string>();
			}
			if (g3.Vehicles == null)
			{
				g3.Vehicles = gang?.Vehicles ?? new List<string>();
			}
			if (string.IsNullOrWhiteSpace(g3.Name))
			{
				g3.Name = g3.Id;
			}
		}
		if (S.MyGangId != "" && S.Find(S.MyGangId) == null)
		{
			S.MyGangId = "";
		}
		if (S.Version < 2)
		{
			foreach (Gang g2 in S.Gangs)
			{
				Gang gang2 = list.FirstOrDefault((Gang d) => d.Id == g2.Id);
				if (gang2 == null)
				{
					continue;
				}
				foreach (string skin in gang2.Skins)
				{
					if (!g2.Skins.Contains(skin))
					{
						g2.Skins.Add(skin);
					}
				}
			}
			S.Version = 2;
		}
		if (S.Version < 3)
		{
			S.NeutralCost = 15;
			S.AttackCost = 30;
			S.RaidReward = 40;
			S.CarReward = 15;
			S.DealRisk = 5;
			S.OwnIncomeMin = 2;
			S.OwnIncomeMax = 4;
			S.SlowGrowAbove = 70;
			S.SlowGrowMin = 1;
			S.SlowGrowMax = 3;
			S.KillDrainX100 = 167;
			S.Version = 3;
		}
		if (S.Version < 4)
		{
			S.AuthorityGain = 60;
			S.Version = 4;
		}
		if (S.Version < 5)
		{
			S.StashCash = 2000;
			S.TruceCost = 15;
			S.EventIntervalMinutes = 18f;
			S.NewsGapMinutes = 8f;
			S.PowerCooldown["strike"] = 60;
			S.PowerCooldown["leader"] = 240;
			S.LeaderTribute = 50;
			S.Version = 5;
		}
		if (S.Version < 6)
		{
			S.CanDropChance = 5;
			S.LabIncome = 2;
			S.BuildingCost["lab"] = 40;
			S.LaunderGangCap = 15;
			S.GraffitiAuthCapX10 = 10;
			S.Version = 6;
		}
		if (S.Version < 8)
		{
			S.Version = 8;
		}
		if (S.Version < 9)
		{
			if (S.MenuKey == "F5")
			{
				S.MenuKey = "F1";
			}
			S.Version = 9;
		}
		if (S.Version < 10)
		{
			if (S.MenuKey == "F1")
			{
				S.MenuKey = "F3";
			}
			S.Version = 10;
		}
		if (S.Version < 11)
		{
			S.HangoutsMax = 4;
			S.StreetCrimeChance = 35;
			S.Version = 11;
		}
		if (S.Version < 12)
		{
			S.PoliceRaidChance = 30;
			S.RaidResistChance = 25;
			S.MarketPricePct = 150;
			S.MarketSellPct = 60;
			S.Version = 12;
		}
		if (S.Version < 13)
		{
			if (S.KillDrainX100 == 167)
			{
				S.KillDrainX100 = 286;
			}
			if (S.DealTarget == 8)
			{
				S.DealTarget = 5;
			}
			if (S.SafehouseFighters == 5)
			{
				S.SafehouseFighters = 3;
			}
			S.Version = 13;
		}
		if (S.Version < 14)
		{
			S.FightersEasy = 25;
			S.FightersNormal = 35;
			S.FightersHard = 45;
			S.Version = 14;
		}
		if (S.Version < 15)
		{
			S.LiveDonoChance = 20;
			S.LiveDonoPct = 100;
			S.LiveCrowdPct = 100;
			S.Version = 15;
		}
		if (S.Version < 16)
		{
			S.FriendOpinion = 40;
			S.CombatDropPct = 20;
			S.ShipIntervalMinutes = 25;
			S.ShipChance = 50;
			S.CoalitionPct = 40;
			S.CoalitionStrength = 100;
			S.AiAllianceMax = 1;
			S.Version = 16;
		}
		if (S.Version < 17)
		{
			if (S.StashCash >= 10000)
			{
				S.StashCash = 2000;
			}
			S.Version = 17;
		}
		if (S.Version < 18)
		{
			S.PatrolCars = 2;
			S.SpawnFarthest = 100;
			S.BrawlMinutes = 6;
			if (S.DistrictSize < 150)
			{
				S.DistrictSize = 400;
			}
			S.Version = 18;
		}
		if (S.ArmyMinutes <= 0 || S.ArmySoldiers <= 0)
		{
			Settings settings6 = new Settings();
			S.ArmyMinutes = settings6.ArmyMinutes;
			S.ArmySoldiers = settings6.ArmySoldiers;
		}
		if (S.ArmyMinutes > 5)
		{
			S.ArmyMinutes = 5;
		}
		if (S.StrikeSalvos <= 0 || S.StrikePerSalvo <= 0)
		{
			Settings settings7 = new Settings();
			S.StrikeSalvos = settings7.StrikeSalvos;
			S.StrikePerSalvo = settings7.StrikePerSalvo;
		}
		if (S.StreakVoice != "male" && S.StreakVoice != "female")
		{
			S.StreakVoice = "male";
		}
	}

	public void SetEnabled(bool on)
	{
		S.GangWarEnabled = on;
		if (on)
		{
			Activate();
		}
		else
		{
			StopAll();
			Map.HideBlips();
			currentZone = null;
		}
		Storage.Save("settings.json", S);
	}

	public void SetWorldTerritories(bool on)
	{
		S.WorldTerritories = on;
		Storage.Save("settings.json", S);
		if (S.GangWarEnabled)
		{
			Map.ShowBlips(S);
			Wars.RefreshSkulls();
		}
	}

	public void CheckFromZero()
	{
		if (!S.FromZero || !Enabled || !Map.Loaded || string.IsNullOrEmpty(S.MyGangId) || S.MyGangId == S.FromZeroDone)
		{
			return;
		}
		string mine = S.MyGangId;
		S.FromZeroDone = mine;
		MarkDirty();
		List<int> list = Map.AllDistrictsOf(mine);
		if (list.Count <= 1)
		{
			return;
		}
		List<int> list2 = Map.DistrictsOf(mine, S);
		int keep = ((list2.Count > 0) ? list2 : list).OrderByDescending(Map.Resources).First();
		HashSet<int> left = new HashSet<int>(list.Where((int d) => d != keep));
		int count = left.Count;
		List<(Vector2 a, Vector2 b, int d1, int d2)> borders = Map.DistrictBorders();
		Politics.Quietly(delegate
		{
			while (left.Count > 0)
			{
				bool flag = false;
				foreach (int d2 in left.ToList())
				{
					string text = (from g in (from e in borders
							where e.d1 == d2 || e.d2 == d2
							select Map.DistrictOwner((e.d1 == d2) ? e.d2 : e.d1)).Where(Rival)
						group g by g into g
						orderby g.Count() descending
						select g.Key).FirstOrDefault();
					if (text != null)
					{
						GiveAway(d2, text);
						left.Remove(d2);
						flag = true;
					}
				}
				if (!flag)
				{
					foreach (int item in left.ToList())
					{
						Vector2 c = Map.DistrictCenter(item);
						int? num = ((IEnumerable<int>)(from o in Map.DistrictIds
							where !left.Contains(o) && Rival(Map.DistrictOwner(o))
							orderby Map.DistrictCenter(o).DistanceTo(c)
							select o)).Select((Func<int, int?>)((int o) => o)).FirstOrDefault();
						GiveAway(item, num.HasValue ? Map.DistrictOwner(num.Value) : "");
						left.Remove(item);
					}
				}
			}
		});
		OnTerritoryChanged();
		Gang gang = S.Find(mine);
		Toast.Show(Loc.T("set.fromzero"), gang?.Name ?? "", Col.Rgb(gang?.Color ?? 16777215), string.Format("{0}: {1}", Loc.T("set.fromzero.done"), count));
		Log.Write($"Gang starts from zero: {mine} keeps district {keep}, {count} handed over.");
		bool Rival(string g)
		{
			if (!string.IsNullOrEmpty(g) && g != mine && S.Find(g) != null)
			{
				return !S.Find(g).Eliminated;
			}
			return false;
		}
	}

	public void AssignDistrict(int district, string gang)
	{
		GiveAway(district, gang ?? "");
		OnTerritoryChanged();
		Log.Write(string.Format("Territory editor: district {0} -> {1}.", district, string.IsNullOrEmpty(gang) ? "neutral" : gang));
	}

	private void GiveAway(int district, string gang)
	{
		Ai.ReleaseDistrict(district);
		Wars.Cancel(district);
		Map.SetDistrictOwner(district, gang);
	}

	public void OnTerritoryChanged()
	{
		if (S.FromZero && !string.IsNullOrEmpty(S.MyGangId) && S.FromZeroDone == S.MyGangId)
		{
			Stats.Max("fromzero", Map.DistrictsOf(S.MyGangId, S).Count);
		}
		Wars.CheckEliminations();
		CheckNeutralGone();
		if (S.GangWarEnabled)
		{
			Map.ShowBlips(S);
		}
		Ped character = Game.Player.Character;
		if (character != null && character.Exists())
		{
			lastOwner = Map.OwnerAt(character.Position, S);
		}
	}

	private void CheckNeutralGone()
	{
		if (!S.NeutralGoneShown && Map.Loaded)
		{
			List<int> list = Map.DistrictIds.Where((int d) => Map.DistrictActive(d, S)).ToList();
			if (list.Count != 0 && !list.Any((int d) => Map.DistrictOwner(d) == ""))
			{
				S.NeutralGoneShown = true;
				MarkDirty();
				Toast.Show(Loc.T("neutral.gone.title"), Loc.T("neutral.gone"), new Col(242, 197, 17), Loc.T("neutral.gone.note"));
				Gfx.Sound("Mission_Pass_Notify", "DLC_HEISTS_GENERAL_FRONTEND_SOUNDS");
				Stats.Add("neutralgone", 1L);
				Log.Write("No neutral districts left.");
			}
		}
	}

	private void Activate()
	{
		Log.Write("Gang war on: territories");
		if (!Map.Loaded)
		{
			Map.LoadOrGenerate(S);
			Wars.OnLoaded();
		}
		Log.Write("Gang war on: politics");
		Politics.OnActivated();
		Log.Write("Gang war on: map blips");
		Map.ShowBlips(S);
		Wars.RefreshSkulls();
		Log.Write("Gang war on: done");
		lastOwner = null;
		nextZoneCheck = 0f;
	}

	public void MarkDirty()
	{
		saveAt = GSSI.Ui.Ui.Time + 0.35f;
	}

	public Gang AddCustomGang()
	{
		int num = S.Gangs.Count((Gang g) => g.Custom) + 1;
		List<int> used = S.Gangs.Select((Gang g) => g.Color).ToList();
		int num2 = Lore.Palette.FirstOrDefault((int c) => !used.Contains(c));
		Gang gang = new Gang
		{
			Id = "custom_" + DateTime.Now.Ticks.ToString("x"),
			Name = string.Format("{0} {1}", Loc.T("gw.newgang"), num),
			Color = ((num2 == 0) ? 15759898 : num2),
			Custom = true
		};
		S.Gangs.Add(gang);
		if (Map.Loaded)
		{
			Map.GrantStart(gang, 5, new Random());
		}
		OnTerritoryChanged();
		MarkDirty();
		return gang;
	}

	public void DeleteGang(Gang g)
	{
		Ai.ReleaseGang(g.Id);
		S.Gangs.Remove(g);
		if (!g.Custom && !S.DeletedGangs.Contains(g.Id))
		{
			S.DeletedGangs.Add(g.Id);
		}
		if (S.MyGangId == g.Id)
		{
			S.MyGangId = "";
		}
		Map.Prune(S);
		OnTerritoryChanged();
		MarkDirty();
	}

	public void RestoreLoreGangs()
	{
		List<Gang> list = Lore.DefaultGangs();
		foreach (Gang lore in list.Where((Gang d) => S.DeletedGangs.Contains(d.Id) && S.Find(d.Id) == null))
		{
			S.Gangs.Insert(Math.Min(S.Gangs.Count, list.FindIndex((Gang d) => d.Id == lore.Id)), lore);
			if (Map.Loaded)
			{
				Map.GrantStart(lore, 5, new Random());
			}
		}
		S.DeletedGangs.Clear();
		OnTerritoryChanged();
		MarkDirty();
	}

	public void Tick(float dt)
	{
		if (saveAt > 0f && GSSI.Ui.Ui.Time >= saveAt)
		{
			saveAt = -1f;
			Storage.Save("settings.json", S);
			if (S.GangWarEnabled)
			{
				Map.ShowBlips(S);
			}
		}
		if (!S.GangWarEnabled)
		{
			StateTerritory.Off(this);
			return;
		}
		Possession.Tick();
		Ped character = Game.Player.Character;
		Ai.Tick(dt, character, currentZone);
		Wars.Tick(dt, character, currentZone);
		Economy.Tick(character, currentZone);
		Raids.Tick();
		Couriers.Tick(character);
		SpecOps.Tick(character);
		Missions.Tick(character, currentZone);
		Feds.Tick(character, currentZone);
		StateTerritory.Tick(this, character, currentZone);
		IslandGangs.Tick(this);
		AiMafia.Tick(this);
		Streaks.Tick(character);
		if (!Endgame)
		{
			Hitmen.Tick(character);
			Politics.Tick(character);
		}
		Crew.Tick();
		Street.Tick();
		Graffiti.Tick(character, currentZone);
		if (GSSI.Ui.Ui.Time >= nextMapSave)
		{
			nextMapSave = GSSI.Ui.Ui.Time + 30f;
			if (Map.Loaded)
			{
				Map.SaveIfDirty();
			}
		}
		if (GSSI.Ui.Ui.Time < nextZoneCheck)
		{
			return;
		}
		nextZoneCheck = GSSI.Ui.Ui.Time + 0.5f;
		if (character == null || !character.Exists())
		{
			return;
		}
		currentZone = Map.ZoneAt(character.Position, S);
		string text = ((currentZone == null || currentZone.Gang == "") ? null : currentZone.Gang);
		if (!(text == lastOwner))
		{
			lastOwner = text;
			Gang gang = ((text == null) ? null : S.Find(text));
			if (gang != null)
			{
				bool flag = gang.Id == S.MyGangId;
				Toast.Show(Loc.T(flag ? "gw.enter.own" : "gw.enter"), gang.Name, Col.Rgb(gang.Color), flag ? Loc.T("gw.enter.own.note") : null, "zone");
			}
		}
	}

	public void ResetAll(string difficulty = null)
	{
		difficulty = difficulty ?? S.Difficulty;
		StopAll();
		Map.Reset();
		Politics.Reset();
		Crew.Reset();
		Graffiti.Reset();
		Toast.Clear();
		Storage.Delete("settings.json");
		Storage.Delete("lastpos.json");
		bool fromZero = S.FromZero;
		string language = S.Language;
		float zoneMin = S.ZoneMin;
		float zoneMax = S.ZoneMax;
		int districtSize = S.DistrictSize;
		S = new Settings
		{
			Difficulty = difficulty,
			FromZero = fromZero,
			Language = language,
			ZoneMin = zoneMin,
			ZoneMax = zoneMax,
			DistrictSize = districtSize
		};
		Normalize();
		Storage.Save("settings.json", S);
		saveAt = -1f;
		currentZone = null;
		lastOwner = null;
		Log.Write("All mod progress was reset by the player (difficulty " + S.Difficulty + ").");
	}

	public void Shutdown()
	{
		try { Couriers.Cleanup(); Raids.Cleanup(); SpecOps.Cleanup(); } catch { }
		StateTerritory.Shutdown(this);
		saveAt = -1f;
		StopAll();
		if (Map.Loaded)
		{
			Map.SaveIfDirty();
		}
		Politics.Shutdown();
		if (S != null)
		{
			Storage.Save("settings.json", S);
		}
		Map.HideBlips();
	}
}
