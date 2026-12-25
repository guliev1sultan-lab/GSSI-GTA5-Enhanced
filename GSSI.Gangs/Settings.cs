using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace GSSI.Gangs;

[DataContract]
public class Settings
{
	[DataMember(Order = 0)]
	public int Version = 18;

	[DataMember(Order = 1)]
	public string MenuKey = "F3";

	[DataMember(Order = 33)]
	public string InventoryKey = "I";

	[DataMember(Order = 158)]
	public bool TutorialOff;

	[DataMember(Order = 159)]
	public int TutorialStep;

	[DataMember(Order = 160)]
	public string GraffitiKey = "K";

	[DataMember(Order = 161)]
	public int SprayCanPrice = 150;

	[DataMember(Order = 162)]
	public int LaunderGangCap = 15;

	[DataMember(Order = 163)]
	public int GraffitiAuthCapX10 = 10;

	[DataMember(Order = 164)]
	public bool DebugMode;

	[DataMember(Order = 165)]
	public List<string> DeletedGangs = new List<string>();

	[DataMember(Order = 166)]
	public string Difficulty;

	[DataMember(Order = 167)]
	public bool NeutralGoneShown;

	[DataMember(Order = 168)]
	public int CashBox;

	[DataMember(Order = 169)]
	public long CashEarned;

	[DataMember(Order = 170)]
	public float NextCashTick;

	[DataMember(Order = 171)]
	public int IncomePerResource = 12;

	[DataMember(Order = 172)]
	public int ResourceBuyPrice = 4000;

	[DataMember(Order = 173)]
	public int CrewTrainPrice = 20000;

	[DataMember(Order = 174)]
	public int CouncilTrainPrice = 40000;

	[DataMember(Order = 175)]
	public int FedIntervalMinutes = 30;

	[DataMember(Order = 176)]
	public int FedChance = 50;

	[DataMember(Order = 177)]
	public int FedDefendMinutes = 8;

	[DataMember(Order = 178)]
	public int FedRetakeMinutes = 10;

	[DataMember(Order = 179)]
	public float NextFedRoll;

	[DataMember(Order = 180)]
	public List<int> FedDistricts = new List<int>();

	[DataMember(Order = 181)]
	public bool FedIntroShown;

	[DataMember(Order = 183)]
	public bool StreakVoiceOn;

	[DataMember(Order = 184)]
	public string StreakVoice = "male";

	[DataMember(Order = 185)]
	public List<string> RevengeGangs = new List<string>();

	[DataMember(Order = 186)]
	public List<float> RevengeAt = new List<float>();

	[DataMember(Order = 187)]
	public int StrikeSalvos = 6;

	[DataMember(Order = 188)]
	public int StrikePerSalvo = 10;

	[DataMember(Order = 189)]
	public int ArmyMinutes = 5;

	[DataMember(Order = 190)]
	public int ArmySoldiers = 4;

	[DataMember(Order = 191)]
	public bool FromZero;

	[DataMember(Order = 192)]
	public string FromZeroDone = "";

	[DataMember(Order = 193)]
	public bool LoseWeaponsOnDeath;

	[DataMember(Order = 195)]
	public bool GangSkinOn;

	[DataMember(Order = 197)]
	public int HangoutsMax = 4;

	[DataMember(Order = 198)]
	public int StreetCrimeChance = 35;

	[DataMember(Order = 199)]
	public int PoliceRaidChance = 30;

	[DataMember(Order = 200)]
	public int RaidResistChance = 25;

	[DataMember(Order = 201)]
	public int MarketPricePct = 150;

	[DataMember(Order = 202)]
	public int MarketSellPct = 60;

	[DataMember(Order = 203)]
	public int FightersEasy = 25;

	[DataMember(Order = 204)]
	public int FightersNormal = 35;

	[DataMember(Order = 205)]
	public int FightersHard = 45;

	[DataMember(Order = 206)]
	public bool HideHud;

	[DataMember(Order = 210)]
	public int LiveMinutes = 20;

	[DataMember(Order = 211)]
	public int LiveDonoChance = 20;

	[DataMember(Order = 212)]
	public int LiveDonoPct = 100;

	[DataMember(Order = 213)]
	public int LiveCrowdPct = 100;

	[DataMember(Order = 214)]
	public int FriendOpinion = 40;

	[DataMember(Order = 215)]
	public int CombatDropPct = 20;

	[DataMember(Order = 216)]
	public int ShipIntervalMinutes = 25;

	[DataMember(Order = 217)]
	public int ShipChance = 50;

	[DataMember(Order = 218)]
	public int CoalitionPct = 40;

	[DataMember(Order = 219)]
	public int CoalitionStrength = 100;

	[DataMember(Order = 220)]
	public int AiAllianceMax = 1;

	[DataMember(Order = 221)]
	public float NextShipRoll;

	[DataMember(Order = 196)]
	public string GangSkinModel;

	[DataMember(Order = 194)]
	public string Language = "auto";

	[DataMember(Order = 2)]
	public bool GangWarEnabled;

	[DataMember(Order = 3)]
	public string MyGangId = "";

	[DataMember(Order = 4)]
	public float ZoneMin = 60f;

	[DataMember(Order = 5)]
	public float ZoneMax = 250f;

	[DataMember(Order = 230)]
	public int DistrictSize = 400;

	[DataMember(Order = 231)]
	public int SpawnFarthest = 100;

	[DataMember(Order = 232)]
	public int PatrolCars = 2;

	[DataMember(Order = 233)]
	public int BrawlMinutes = 6;

	[DataMember(Order = 234)]
	public bool ResumeOff;

	[DataMember(Order = 8)]
	public float MapBlipMax = 600f;

	[DataMember(Order = 14)]
	public float RadarBlipMax = 200f;

	[DataMember(Order = 16)]
	public bool RadarZones;

	[DataMember(Order = 17)]
	public int MaxCompanions = 3;

	[DataMember(Order = 152)]
	public int CrewAuthorityStep = 30;

	[DataMember(Order = 153)]
	public int CrewExtraMax = 3;

	[DataMember(Order = 154)]
	public int CrewHospitalMinutes = 20;

	[DataMember(Order = 155)]
	public int CrewLifePrice = 10000;

	[DataMember(Order = 156)]
	public int CanDropChance = 5;

	[DataMember(Order = 157)]
	public int GraffitiAuthorityX10 = 2;

	[DataMember(Order = 18)]
	public float ReturnSeconds = 30f;

	[DataMember(Order = 19)]
	public float OwnTurfWantedDelay = 45f;

	[DataMember(Order = 15)]
	public int RadarRotationSign = -1;

	[DataMember(Order = 6)]
	public int MapAlpha = 120;

	[DataMember(Order = 7)]
	public List<Gang> Gangs = new List<Gang>();

	[DataMember(Order = 9)]
	public bool WorldTerritories;

	[DataMember(Order = 10)]
	public int SpawnMin = 10;

	[DataMember(Order = 11)]
	public int SpawnMax = 40;

	[DataMember(Order = 12)]
	public float NoticeSeconds = 15f;

	[DataMember(Order = 13)]
	public float FireSeconds = 30f;

	[DataMember(Order = 20)]
	public float PlayTime;

	[DataMember(Order = 21)]
	public float NextWarRoll;

	[DataMember(Order = 22)]
	public float WarIntervalMinutes = 10f;

	[DataMember(Order = 23)]
	public float WarChance = 0.25f;

	[DataMember(Order = 24)]
	public float WarMinutes = 3f;

	[DataMember(Order = 25)]
	public int RaidMin = 5;

	[DataMember(Order = 26)]
	public int RaidMax = 12;

	[DataMember(Order = 27)]
	public float RespawnMinutes = 20f;

	[DataMember(Order = 28)]
	public float NeutralCaptureSeconds = 90f;

	[DataMember(Order = 29)]
	public int NeutralMinCompanions = 2;

	[DataMember(Order = 30)]
	public float InvasionChance = 0.25f;

	[DataMember(Order = 31)]
	public int InvasionMin = 3;

	[DataMember(Order = 32)]
	public int InvasionMax = 10;

	[DataMember(Order = 40)]
	public float ResourceTickMinutes = 60f;

	[DataMember(Order = 41)]
	public int ResourceGrowMin = 5;

	[DataMember(Order = 42)]
	public int ResourceGrowMax = 10;

	[DataMember(Order = 43)]
	public int ResourceLossMax = 5;

	[DataMember(Order = 44)]
	public float ResourceGrowChance = 0.7f;

	[DataMember(Order = 45)]
	public float NextResourceTick;

	[DataMember(Order = 46)]
	public int VansPerDistrict = 2;

	[DataMember(Order = 47)]
	public float VanRespawnMinutes = 30f;

	[DataMember(Order = 56)]
	public string UnloadKey = "G";

	[DataMember(Order = 57)]
	public int NeutralCost = 15;

	[DataMember(Order = 58)]
	public int AttackCost = 30;

	[DataMember(Order = 59)]
	public float ExpansionIntervalMinutes = 20f;

	[DataMember(Order = 60)]
	public float ExpansionChance = 0.35f;

	[DataMember(Order = 61)]
	public float NextExpansionRoll;

	[DataMember(Order = 62)]
	public float ActionCooldownMinutes = 30f;

	[DataMember(Order = 63)]
	public Dictionary<string, float> ActionLastRun = new Dictionary<string, float>();

	[DataMember(Order = 64)]
	public int BrawlSide = 30;

	[DataMember(Order = 65)]
	public int BrawlHpBonus = 20;

	[DataMember(Order = 66)]
	public int BrawlReward = 25;

	[DataMember(Order = 67)]
	public int NegotiationChance = 35;

	[DataMember(Order = 68)]
	public int NegotiationReward = 10;

	[DataMember(Order = 69)]
	public int RaidEnemies = 40;

	[DataMember(Order = 70)]
	public int RaidReward = 40;

	[DataMember(Order = 71)]
	public float CarMinutes = 3f;

	[DataMember(Order = 72)]
	public int CarReward = 15;

	[DataMember(Order = 73)]
	public int CarPenalty = 10;

	[DataMember(Order = 74)]
	public int DealTarget = 5;

	[DataMember(Order = 75)]
	public int DealRisk = 5;

	[DataMember(Order = 76)]
	public float DealMinutes = 8f;

	[DataMember(Order = 77)]
	public int DealDrain = 35;

	[DataMember(Order = 78)]
	public int DealReward = 15;

	[DataMember(Order = 79)]
	public int OwnIncomeMin = 2;

	[DataMember(Order = 80)]
	public int OwnIncomeMax = 4;

	[DataMember(Order = 81)]
	public int SlowGrowAbove = 70;

	[DataMember(Order = 82)]
	public int SlowGrowMin = 1;

	[DataMember(Order = 83)]
	public int SlowGrowMax = 3;

	[DataMember(Order = 84)]
	public int KillDrainX100 = 286;

	[DataMember(Order = 85)]
	public float HitIntervalMinutes = 20f;

	[DataMember(Order = 86)]
	public int HitChance = 25;

	[DataMember(Order = 87)]
	public int HitCarsMax = 3;

	[DataMember(Order = 88)]
	public int HitRewardMin = 10;

	[DataMember(Order = 89)]
	public int HitRewardMax = 30;

	[DataMember(Order = 90)]
	public float NextHitRoll;

	[DataMember(Order = 91)]
	public Dictionary<string, float> TraderRep = new Dictionary<string, float>();

	[DataMember(Order = 92)]
	public Dictionary<string, int> TraderVolume = new Dictionary<string, int>();

	[DataMember(Order = 93)]
	public Dictionary<string, float> TraderHospitalUntil = new Dictionary<string, float>();

	[DataMember(Order = 94)]
	public int TraderRepRate = 100;

	[DataMember(Order = 95)]
	public int TraderRepPerDealCap = 4;

	[DataMember(Order = 96)]
	public int TraderHaggleMax = 30;

	[DataMember(Order = 97)]
	public float TraderHospitalMinutes = 60f;

	[DataMember(Order = 98)]
	public int TraderWeaponRep = 50;

	[DataMember(Order = 99)]
	public int TraderVehicleRep = 90;

	[DataMember(Order = 100)]
	public float EventIntervalMinutes = 18f;

	[DataMember(Order = 101)]
	public int EventChance = 70;

	[DataMember(Order = 102)]
	public float EventExpireMinutes = 10f;

	[DataMember(Order = 103)]
	public float NewsGapMinutes = 8f;

	[DataMember(Order = 104)]
	public int OpinionDecay = 100;

	[DataMember(Order = 105)]
	public int WarOpinion = -40;

	[DataMember(Order = 106)]
	public int TruceCost = 15;

	[DataMember(Order = 107)]
	public float TruceMinutes = 60f;

	[DataMember(Order = 108)]
	public int PactCost = 10;

	[DataMember(Order = 109)]
	public float PactMinutes = 120f;

	[DataMember(Order = 110)]
	public int AllianceOpinion = 50;

	[DataMember(Order = 111)]
	public int AllianceAuthority = 25;

	[DataMember(Order = 112)]
	public int BribeCost = 10;

	[DataMember(Order = 113)]
	public int BribeOpinion = 15;

	[DataMember(Order = 114)]
	public int TributeAmount = 3;

	[DataMember(Order = 115)]
	public int VassalShare = 25;

	[DataMember(Order = 116)]
	public int BusinessIncome = 2;

	[DataMember(Order = 117)]
	public int VendettaKillX100 = 50;

	[DataMember(Order = 118)]
	public float DiploCooldownMinutes = 10f;

	[DataMember(Order = 119)]
	public int SchemeTime = 100;

	[DataMember(Order = 120)]
	public int SchemeSuccessBonus;

	[DataMember(Order = 121)]
	public int SchemeDiscoveryBonus;

	[DataMember(Order = 122)]
	public int AiSchemeChance = 20;

	[DataMember(Order = 123)]
	public int CouncilCost = 10;

	[DataMember(Order = 124)]
	public int RewardCost = 5;

	[DataMember(Order = 125)]
	public int LoyaltyDrift = 3;

	[DataMember(Order = 126)]
	public int CouncilEffect = 100;

	[DataMember(Order = 127)]
	public int AuthorityGain = 60;

	[DataMember(Order = 128)]
	public float AssassinMinutes = 10f;

	[DataMember(Order = 129)]
	public int AiDiplomacyChance = 25;

	[DataMember(Order = 130)]
	public Dictionary<string, int> PowerAuthority = new Dictionary<string, int>();

	[DataMember(Order = 131)]
	public Dictionary<string, int> PowerCooldown = new Dictionary<string, int>();

	[DataMember(Order = 132)]
	public int StashCash = 2000;

	[DataMember(Order = 133)]
	public int DrugsMax = 50;

	[DataMember(Order = 134)]
	public int SquadSize = 3;

	[DataMember(Order = 135)]
	public int SquadDelay = 10;

	[DataMember(Order = 136)]
	public int BodyguardMinutes = 5;

	[DataMember(Order = 137)]
	public int StrikeDamage = 30;

	[DataMember(Order = 138)]
	public int LeaderTribute = 50;

	[DataMember(Order = 140)]
	public Dictionary<string, int> BuildingCost = new Dictionary<string, int>();

	[DataMember(Order = 141)]
	public int MaxBuildings = 3;

	[DataMember(Order = 142)]
	public int OverflowPercent = 20;

	[DataMember(Order = 143)]
	public int SafehouseFighters = 3;

	[DataMember(Order = 144)]
	public int GarageBonus = 20;

	[DataMember(Order = 145)]
	public int LabIncome = 2;

	[DataMember(Order = 146)]
	public int CornerMoney = 1000;

	[DataMember(Order = 147)]
	public int LaunderPrice = 2500;

	[DataMember(Order = 148)]
	public int LaunderCap = 10;

	[DataMember(Order = 149)]
	public int LookoutBonus = 10;

	[DataMember(Order = 150)]
	public int MedicShare = 50;

	[DataMember(Order = 151)]
	public int SellPrice = 1000;

	[DataMember(Order = 54)]
	public string PossessKey = "J";

	[DataMember(Order = 55)]
	public int PossessHealth = 400;

	[DataMember(Order = 235)]
	public List<int> GssiJoined;

	[DataMember(Order = 236)]
	public List<string> TransitAllowed;

	[DataMember(Order = 237)]
	public int SpecSize;

	public bool TutorialEnabled
	{
		get
		{
			return !TutorialOff;
		}
		set
		{
			TutorialOff = !value;
		}
	}

	public Gang Find(string id)
	{
		return Gangs.FirstOrDefault((Gang g) => g.Id == id);
	}
}
