using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Gangs;
using GSSI.Ui;

namespace GSSI.Items;

public class Traders
{
	public static readonly TraderDef[] All = new TraderDef[4]
	{
		new TraderDef
		{
			Id = "tony",
			NameEn = "Tony \"Silk\" Lo",
			NameRu = "Тони «Шёлк» Ло",
			Model = "g_m_m_chiboss_01"
		},
		new TraderDef
		{
			Id = "clarissa",
			NameEn = "Clarissa Vance",
			NameRu = "Кларисса Вэнс",
			Model = "a_f_m_bevhills_02"
		},
		new TraderDef
		{
			Id = "hank",
			NameEn = "Old Hank",
			NameRu = "Старый Хэнк",
			Model = "a_m_o_salton_01"
		},
		new TraderDef
		{
			Id = "diego",
			NameEn = "Diego \"Knife\" Vargas",
			NameRu = "Диего «Нож» Варгас",
			Model = "s_m_y_dealer_01"
		}
	};

	private static readonly string[] GuardModels = new string[3] { "s_m_m_highsec_01", "s_m_m_highsec_02", "s_m_y_blackops_01" };

	private static readonly HashSet<string> FoodUses = new HashSet<string> { "eat", "feast", "snack", "soda", "drink", "booze", "coffee", "stupor" };

	private readonly Func<Settings> settings;

	private readonly Inventory inv;

	private readonly Random rnd = new Random();

	private RelationshipGroup group;

	private bool groupMade;

	public const string CourierId = "courier";

	public Func<Vector3, bool> SpotAllowed;

	private Vector3 meetAt;

	private Ped trader;

	private readonly List<Ped> guards = new List<Ped>();

	private int blip;

	private float leaveAt;

	private static Dictionary<string, List<WeaponHash>> weaponsOf;

	private static Dictionary<string, List<VehicleHash>> vehiclesOf;

	private static readonly VehicleClass[] NotSold = new VehicleClass[5]
	{
		VehicleClass.Trains,
		VehicleClass.Boats,
		VehicleClass.Helicopters,
		VehicleClass.Planes,
		VehicleClass.Cycles
	};

	private static readonly Dictionary<WeaponHash, string> weaponNames = new Dictionary<WeaponHash, string>();

	private static readonly Dictionary<VehicleHash, string> vehicleNames = new Dictionary<VehicleHash, string>();

	private static readonly Dictionary<VehicleHash, int> vehiclePrices = new Dictionary<VehicleHash, int>();

	private static readonly Dictionary<VehicleHash, VehicleClass> vehicleClasses = new Dictionary<VehicleHash, VehicleClass>();

	private static readonly Dictionary<uint, int> GroupPrice = new Dictionary<uint, int>
	{
		[StringHash.AtStringHash("GROUP_MELEE")] = 400,
		[StringHash.AtStringHash("GROUP_PISTOL")] = 2500,
		[StringHash.AtStringHash("GROUP_SMG")] = 6000,
		[StringHash.AtStringHash("GROUP_RIFLE")] = 12000,
		[StringHash.AtStringHash("GROUP_MG")] = 20000,
		[StringHash.AtStringHash("GROUP_SHOTGUN")] = 7000,
		[StringHash.AtStringHash("GROUP_SNIPER")] = 25000,
		[StringHash.AtStringHash("GROUP_HEAVY")] = 90000,
		[StringHash.AtStringHash("GROUP_THROWN")] = 800,
		[StringHash.AtStringHash("GROUP_STUNGUN")] = 1500,
		[StringHash.AtStringHash("GROUP_PETROLCAN")] = 300
	};

	private const int PriceFactor = 2;

	private Settings S => settings();

	public TraderDef Current { get; private set; }

	public TraderState State { get; private set; }

	public bool PromptVisible { get; private set; }

	public bool Remote { get; private set; }

	public int RemoteDeals { get; private set; }

	public Ped TraderPed => trader;

	public event Action TradeRequested;

	public Traders(Inventory inv, Func<Settings> settings)
	{
		this.inv = inv;
		this.settings = settings;
	}

	public bool StartRemote(Ped courier, string nameEn, string nameRu)
	{
		if (State != 0 || courier == null || !courier.Exists())
		{
			return false;
		}
		Current = new TraderDef
		{
			Id = "courier",
			NameEn = nameEn,
			NameRu = nameRu,
			Model = courier.Model.Hash.ToString()
		};
		trader = courier;
		Remote = true;
		RemoteDeals = 0;
		State = TraderState.Here;
		leaveAt = GSSI.Ui.Ui.Time + 300f;
		return true;
	}

	public void EndRemote()
	{
		if (Remote)
		{
			Remote = false;
			trader = null;
			State = TraderState.Away;
			Current = null;
		}
	}

	public float Rep(string id)
	{
		if (!S.TraderRep.TryGetValue(id, out var value))
		{
			return 0f;
		}
		return value;
	}

	public int Volume(string id)
	{
		if (!S.TraderVolume.TryGetValue(id, out var value))
		{
			return 0;
		}
		return value;
	}

	public float HospitalLeft(string id)
	{
		if (!S.TraderHospitalUntil.TryGetValue(id, out var value))
		{
			return 0f;
		}
		return Math.Max(0f, value - S.PlayTime);
	}

	private void AddRep(string id, float delta)
	{
		S.TraderRep[id] = Math.Max(0f, Math.Min(100f, Rep(id) + delta));
		Stats.Max("traderrep", (long)S.TraderRep[id]);
	}

	private float DealDone(string id, int amount, float discountShare, bool sale)
	{
		float num = Math.Min(S.TraderRepPerDealCap, (float)Math.Sqrt(Math.Max(0, amount)) / 15f);
		if (!sale)
		{
			num *= 0.5f;
		}
		num *= 1f + Math.Max(0f, discountShare) * 1.5f;
		num *= (float)S.TraderRepRate / 100f * Difficulty.TraderRep;
		if (id == "courier")
		{
			RemoteDeals++;
			TraderDef[] all = All;
			foreach (TraderDef traderDef in all)
			{
				S.TraderVolume[traderDef.Id] = Volume(traderDef.Id) + amount / All.Length;
				AddRep(traderDef.Id, num * 0.5f);
			}
			return num;
		}
		S.TraderVolume[id] = Volume(id) + amount;
		AddRep(id, num);
		return num;
	}

	public void BulkDeal(string traderId, IEnumerable<(ItemDef def, int count)> lot, float repBonus)
	{
		float num = 0f;
		int num2 = 0;
		foreach (var item3 in lot)
		{
			ItemDef item = item3.def;
			int item2 = item3.count;
			num += DealDone(traderId, item.Price * item2, 0f, sale: true);
			num2 += item.Price * item2;
		}
		AddRep(traderId, num * repBonus);
		Stats.Add("trademoney", num2);
		Save();
	}

	public bool CanBuyWeapons(string id)
	{
		return Rep(id) >= (float)S.TraderWeaponRep;
	}

	public bool CanBuyVehicles(string id)
	{
		return Rep(id) >= (float)S.TraderVehicleRep;
	}

	private static void BuildAssortment()
	{
		if (weaponsOf == null)
		{
			weaponsOf = All.ToDictionary((TraderDef t) => t.Id, (TraderDef t) => new List<WeaponHash>());
			vehiclesOf = All.ToDictionary((TraderDef t) => t.Id, (TraderDef t) => new List<VehicleHash>());
			Random rnd = new Random(1337);
			List<WeaponHash> list = (from w in (from WeaponHash w in Enum.GetValues(typeof(WeaponHash))
					where w != WeaponHash.Unarmed && Function.Call<bool>(Hash.IS_WEAPON_VALID, w)
					select w).Distinct()
				orderby (uint)w
				select w into _
				orderby rnd.Next()
				select _).ToList();
			for (int i = 0; i < list.Count; i++)
			{
				weaponsOf[All[i % All.Length].Id].Add(list[i]);
			}
			List<VehicleHash> list2 = (from h in (from h in Vehicle.GetAllModels()
					where !NotSold.Contains(ClassOf(h))
					select h).Distinct()
				orderby (uint)h
				select h into _
				orderby rnd.Next()
				select _).ToList();
			for (int j = 0; j < list2.Count; j++)
			{
				vehiclesOf[All[j % All.Length].Id].Add(list2[j]);
			}
			Log.Write($"Trader assortment: {list.Count} weapons, {list2.Count} vehicles.");
		}
	}

	public List<WeaponHash> WeaponsOf(string id)
	{
		BuildAssortment();
		return weaponsOf[id].Where((WeaponHash w) => w != WeaponHash.Parachute).ToList();
	}

	public List<VehicleHash> VehiclesOf(string id)
	{
		BuildAssortment();
		return vehiclesOf[id];
	}

	public static VehicleClass ClassOf(VehicleHash h)
	{
		if (!vehicleClasses.TryGetValue(h, out var value))
		{
			value = (vehicleClasses[h] = Vehicle.GetModelClass(new Model(h)));
		}
		return value;
	}

	public static string WeaponName(WeaponHash w)
	{
		if (weaponNames.TryGetValue(w, out var value))
		{
			return value;
		}
		return weaponNames[w] = WeaponNameRaw(w);
	}

	private static string WeaponNameRaw(WeaponHash w)
	{
		string displayNameFromHash = Weapon.GetDisplayNameFromHash(w);
		string text = ((string.IsNullOrEmpty(displayNameFromHash) || displayNameFromHash == "WT_INVALID") ? null : Game.GetLocalizedString(displayNameFromHash));
		if (!string.IsNullOrEmpty(text) && !(text == "NULL") && !(text == "Invalid"))
		{
			return text;
		}
		return Pretty(w.ToString());
	}

	private static string Pretty(string id)
	{
		if (uint.TryParse(id, out var _))
		{
			return "#" + id;
		}
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < id.Length; i++)
		{
			char c = id[i];
			if (i > 0 && ((char.IsUpper(c) && (char.IsLower(id[i - 1]) || (i + 1 < id.Length && char.IsLower(id[i + 1]) && char.IsUpper(id[i - 1])))) || (char.IsDigit(c) && !char.IsDigit(id[i - 1]))))
			{
				stringBuilder.Append(' ');
			}
			stringBuilder.Append(c);
		}
		return stringBuilder.ToString().Replace("Mk2", "Mk II").Replace("Mk 2", "Mk II");
	}

	public static string VehicleName(VehicleHash h)
	{
		if (vehicleNames.TryGetValue(h, out var value))
		{
			return value;
		}
		return vehicleNames[h] = VehicleNameRaw(h);
	}

	private static string VehicleNameRaw(VehicleHash h)
	{
		string modelDisplayName = Vehicle.GetModelDisplayName(new Model(h));
		string localizedString = Game.GetLocalizedString(modelDisplayName);
		if (!string.IsNullOrEmpty(localizedString) && !(localizedString == "NULL"))
		{
			return localizedString;
		}
		return modelDisplayName ?? h.ToString();
	}

	public static int WeaponPrice(WeaponHash w)
	{
		uint key = (uint)Function.Call<int>(Hash.GET_WEAPONTYPE_GROUP, w);
		int value;
		int num = (GroupPrice.TryGetValue(key, out value) ? value : 3000);
		double num2 = 0.7 + (double)((uint)w % 91u) / 100.0;
		return (int)(Math.Round((double)num * num2 * 2.0 / 50.0) * 50.0);
	}

	public static int VehiclePrice(VehicleHash h)
	{
		if (vehiclePrices.TryGetValue(h, out var value))
		{
			return value;
		}
		return vehiclePrices[h] = VehiclePriceRaw(h) * 2;
	}

	private static int VehiclePriceRaw(VehicleHash h)
	{
		int num = Function.Call<int>(Hash.GET_VEHICLE_MODEL_VALUE, h);
		if (num > 0)
		{
			return Math.Max(2000, num);
		}
		return Vehicle.GetModelClass(new Model(h)) switch
		{
			VehicleClass.Super => 900000,
			VehicleClass.Sports => 150000,
			VehicleClass.SportsClassics => 200000,
			VehicleClass.Military => 1500000,
			VehicleClass.OpenWheel => 1200000,
			VehicleClass.Motorcycles => 25000,
			VehicleClass.Compacts => 15000,
			_ => 45000,
		};
	}

	public static int RpBuyPrice(ItemDef d)
	{
		return Math.Max(5, (int)((float)d.Price * 1.5f * 2f));
	}

	public static bool IsFood(ItemDef d)
	{
		if (d.Category == ItemCategory.Rp && d.UseKey != null)
		{
			return FoodUses.Contains(d.UseKey);
		}
		return false;
	}

	public int MassSellCount(ItemDef d)
	{
		int num = inv.Count(d.Id);
		if (d.Category != ItemCategory.Rp || IsFood(d))
		{
			return num;
		}
		return Math.Max(0, num - 1);
	}

	public string Sell(ItemDef d, int count, float haggle, out bool provoked)
	{
		provoked = false;
		if (Current == null || State != TraderState.Here || count <= 0 || inv.Count(d.Id) < count)
		{
			return Loc.T("trade.fail");
		}
		float num = (float)S.TraderHaggleMax / 100f;
		haggle = Math.Max(0f - num, Math.Min(num, haggle));
		if (haggle > 0f)
		{
			double num2 = 1.0 - (double)(haggle / Math.Max(0.01f, num)) * 0.85;
			if (rnd.NextDouble() > num2)
			{
				if (Remote)
				{
					return Loc.T("trade.refused");
				}
				provoked = true;
				Provoke();
				return Loc.T("trade.refused");
			}
		}
		int num3 = (int)Math.Round((float)(d.Price * count) * (1f + haggle));
		inv.Remove(d.Id, count);
		Stats.Add("trademoney", num3);
		if (haggle > 0f)
		{
			Stats.Add("haggled", 1L);
		}
		if (Remote)
		{
			Stats.Add("smuggled", 1L);
		}
		Wallet.Money += num3;
		DealDone(Current.Id, num3, (0f - haggle) / Math.Max(0.01f, num) * 0.3f, sale: true);
		leaveAt = GSSI.Ui.Ui.Time + 600f;
		Save();
		return null;
	}

	public List<(ItemDef def, int count)> BulkLot()
	{
		return (from s in inv.Stacks()
			select (def: s.def, MassSellCount(s.def)) into s
			where s.Item2 > 0
			select s).ToList();
	}

	public string SellAll(float haggle, out bool provoked, out int earned)
	{
		provoked = false;
		earned = 0;
		List<(ItemDef, int)> list = BulkLot();
		if (Current == null || State != TraderState.Here || list.Count == 0)
		{
			return Loc.T("trade.fail");
		}
		float num = (float)S.TraderHaggleMax / 100f;
		haggle = Math.Max(0f - num, Math.Min(num, haggle));
		if (haggle > 0f && rnd.NextDouble() > 1.0 - (double)(haggle / Math.Max(0.01f, num)) * 0.85)
		{
			if (Remote)
			{
				return Loc.T("trade.refused");
			}
			provoked = true;
			Provoke();
			return Loc.T("trade.refused");
		}
		foreach (var (itemDef, num2) in list)
		{
			earned += (int)Math.Round((float)(itemDef.Price * num2) * (1f + haggle));
			inv.Remove(itemDef.Id, num2);
		}
		Wallet.Money += earned;
		Stats.Add("trademoney", earned);
		if (haggle > 0f)
		{
			Stats.Add("haggled", 1L);
		}
		if (Remote)
		{
			Stats.Add("smuggled", 1L);
		}
		DealDone(Current.Id, earned, (0f - haggle) / Math.Max(0.01f, num) * 0.3f, sale: true);
		leaveAt = GSSI.Ui.Ui.Time + 600f;
		Save();
		return null;
	}

	public void MaxRelations()
	{
		TraderDef[] all = All;
		foreach (TraderDef traderDef in all)
		{
			S.TraderRep[traderDef.Id] = 100f;
		}
		Save();
	}

	public string BuyRp(ItemDef d)
	{
		int num = RpBuyPrice(d);
		if (Wallet.Money < num)
		{
			return Loc.T("trade.nomoney");
		}
		Wallet.Money -= num;
		inv.Add(d.Id);
		DealDone(Current.Id, num, 0f, sale: false);
		Save();
		return null;
	}

	public string BuyWeapon(WeaponHash w)
	{
		if (!CanBuyWeapons(Current.Id))
		{
			return Loc.T("trade.locked");
		}
		Ped character = Game.Player.Character;
		bool flag = Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, character, w, false);
		int num = (flag ? Math.Max(50, WeaponPrice(w) / 5) : WeaponPrice(w));
		if (Wallet.Money < num)
		{
			return Loc.T("trade.nomoney");
		}
		Wallet.Money -= num;
		character.Weapons.Give(w, flag ? 120 : 250, equipNow: true, isAmmoLoaded: true);
		if (!flag)
		{
			Stats.Add("weaponsbought", 1L);
		}
		DealDone(Current.Id, num, 0f, sale: false);
		Save();
		return null;
	}

	public string BuyVehicle(VehicleHash h)
	{
		if (!CanBuyVehicles(Current.Id))
		{
			return Loc.T("trade.locked");
		}
		int num = VehiclePrice(h);
		if (Wallet.Money < num)
		{
			return Loc.T("trade.nomoney");
		}
		Model m = new Model(h);
		if (!Spawn.Known(m) || !Spawn.Load(m, 3000))
		{
			return Loc.T("trade.fail");
		}
		Vector3 vector = ((trader != null && trader.Exists()) ? trader.Position : Game.Player.Character.Position);
		OutputArgument outputArgument = new OutputArgument();
		OutputArgument outputArgument2 = new OutputArgument();
		Vector3 pos = vector + new Vector3(6f, 6f, 0f);
		float heading = 0f;
		if (Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, vector.X, vector.Y, vector.Z, outputArgument, outputArgument2, 1, 3f, 0f))
		{
			pos = outputArgument.GetResult<Vector3>() + new Vector3(0f, 0f, 0.5f);
			heading = outputArgument2.GetResult<float>();
		}
		Vehicle vehicle = Spawn.Vehicle(m, pos, heading);
		m.MarkAsNoLongerNeeded();
		if (vehicle == null || !vehicle.Exists())
		{
			return Loc.T("trade.fail");
		}
		Wallet.Money -= num;
		Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, vehicle, 5f);
		Blip obj = vehicle.AddBlip();
		obj.Sprite = BlipSprite.PersonalVehicleCar;
		obj.Color = BlipColor.Green;
		obj.Name = Loc.T("trade.yourcar");
		vehicle.MarkAsNoLongerNeeded();
		Stats.Add("vehiclesbought", 1L);
		DealDone(Current.Id, num, 0f, sale: false);
		Save();
		return null;
	}

	private void Save()
	{
		Storage.Save("settings.json", S);
	}

	public string CantCall(TraderDef t)
	{
		float num = HospitalLeft(t.Id);
		if (num > 0f)
		{
			return string.Format("{0} {1} {2}", Loc.T("trade.hospital"), Math.Ceiling(num / 60f), Loc.T("set.min"));
		}
		if (State == TraderState.Hostile)
		{
			return Loc.T("trade.angry");
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists() || character.IsDead)
		{
			return Loc.T("use.busy");
		}
		return null;
	}

	private Vector3 FindMeetingSpot(Ped p)
	{
		(float, float)[] array = new(float, float)[3]
		{
			(250f, 200f),
			(450f, 400f),
			(850f, 700f)
		};
		for (int i = 0; i < array.Length; i++)
		{
			(float, float) tuple = array[i];
			float item = tuple.Item1;
			float item2 = tuple.Item2;
			for (int j = 0; j < 16; j++)
			{
				double num = rnd.NextDouble() * Math.PI * 2.0;
				float num2 = item + (float)rnd.NextDouble() * item2;
				Vector3 vector = p.Position + new Vector3((float)Math.Cos(num) * num2, (float)Math.Sin(num) * num2, 0f);
				OutputArgument outputArgument = new OutputArgument();
				if (Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE, vector.X, vector.Y, vector.Z, outputArgument, 0, 3f, 0f))
				{
					Vector3 result = outputArgument.GetResult<Vector3>();
					if (SpotAllowed == null || SpotAllowed(result))
					{
						return result;
					}
				}
			}
		}
		return p.Position + p.ForwardVector * 60f;
	}

	public void Call(TraderDef t)
	{
		if (CantCall(t) == null)
		{
			Dismiss(announce: false);
			Current = t;
			Ped character = Game.Player.Character;
			meetAt = FindMeetingSpot(character);
			blip = BlipReg.Add(Function.Call<int>(Hash.ADD_BLIP_FOR_COORD, meetAt.X, meetAt.Y, meetAt.Z));
			Function.Call(Hash.SET_BLIP_SPRITE, blip, 52);
			Function.Call(Hash.SET_BLIP_COLOUR, blip, 2);
			Function.Call(Hash.SET_BLIP_ROUTE, blip, true);
			new Blip(blip).Name = t.Name;
			State = TraderState.Coming;
			leaveAt = GSSI.Ui.Ui.Time + 900f;
			Toast.Show(Loc.T("trade.coming"), t.Name, new Col(80, 200, 100), Loc.T("trade.coming.note"));
		}
	}

	public void Tick()
	{
		PromptVisible = false;
		if (State == TraderState.Away || Current == null)
		{
			return;
		}
		Ped p = Game.Player.Character;
		if (p == null || !p.Exists())
		{
			return;
		}
		if (p.IsDead)
		{
			Dismiss(announce: false);
			return;
		}
		switch (State)
		{
		case TraderState.Coming:
			if (p.Position.DistanceTo(meetAt) < 180f)
			{
				SpawnTrader(p);
			}
			else if (GSSI.Ui.Ui.Time > leaveAt)
			{
				Dismiss(announce: true);
			}
			break;
		case TraderState.Here:
		{
			if (trader == null || !trader.Exists())
			{
				Dismiss(announce: false);
				break;
			}
			float num = p.Position.DistanceTo(trader.Position);
			if (num > 350f || GSSI.Ui.Ui.Time > leaveAt)
			{
				Dismiss(announce: true);
			}
			else if (num < 2.6f && !p.IsInVehicle())
			{
				PromptVisible = true;
				if (Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, 51))
				{
					this.TradeRequested?.Invoke();
				}
			}
			break;
		}
		case TraderState.Hostile:
			if ((trader == null || !trader.Exists() || trader.IsDead) && guards.All((Ped g) => !g.Exists() || g.IsDead))
			{
				S.TraderHospitalUntil[Current.Id] = S.PlayTime + S.TraderHospitalMinutes * 60f;
				Stats.Add("tradersbeaten", 1L);
				AddRep(Current.Id, -50f);
				Save();
				Toast.Show(Current.Name, Loc.T("trade.beaten"), Theme.Accent, string.Format("-50% / {0} {1}", S.TraderHospitalMinutes, Loc.T("set.min")));
				Dismiss(announce: false);
			}
			else if ((from x in new Ped[1] { trader }.Concat(guards)
				where x != null && x.Exists() && !x.IsDead
				select x).ToList().All((Ped x) => x.Position.DistanceTo(p.Position) > 250f))
			{
				Toast.Show(Current.Name, Loc.T("trade.escaped"), new Col(80, 200, 100));
				Dismiss(announce: false);
			}
			break;
		}
	}

	private RelationshipGroup Group()
	{
		if (!groupMade)
		{
			group = World.AddRelationshipGroup("SOL_TRADER");
			groupMade = true;
		}
		return group;
	}

	private void SpawnTrader(Ped player)
	{
		Vector3 vector = GangAi.FindGround(new Vector2(meetAt.X + 4f, meetAt.Y + 4f), meetAt.Z);
		if (vector == Vector3.Zero)
		{
			vector = meetAt;
		}
		trader = SpawnPed(Current.Model, vector, guard: false);
		if (trader == null)
		{
			return;
		}
		Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, trader, "WORLD_HUMAN_STAND_IMPATIENT", 0, true);
		for (int i = 0; i < 2; i++)
		{
			Ped ped = SpawnPed(GuardModels[i], vector + new Vector3((i == 0) ? (-1.8f) : 1.8f, -1.4f, 0f), guard: true);
			if (!(ped == null))
			{
				Function.Call(Hash.TASK_GUARD_CURRENT_POSITION, ped, 4f, 4f, true);
				guards.Add(ped);
			}
		}
		if (blip != 0)
		{
			new Blip(blip).Delete();
		}
		blip = Function.Call<int>(Hash.ADD_BLIP_FOR_ENTITY, trader);
		Function.Call(Hash.SET_BLIP_SPRITE, blip, 52);
		Function.Call(Hash.SET_BLIP_COLOUR, blip, 2);
		new Blip(blip).Name = Current.Name;
		State = TraderState.Here;
		leaveAt = GSSI.Ui.Ui.Time + 600f;
	}

	private Ped SpawnPed(string modelName, Vector3 pos, bool guard)
	{
		Model m = new Model(modelName);
		if (!Spawn.Known(m) || !Spawn.Load(m, 1500))
		{
			return null;
		}
		Ped ped = Spawn.Ped(m, pos, rnd.Next(360));
		m.MarkAsNoLongerNeeded();
		if (ped == null || !ped.Exists())
		{
			return null;
		}
		ped.IsPersistent = true;
		ped.RelationshipGroup = Group();
		Group().SetRelationshipBetweenGroups(Game.Player.Character.RelationshipGroup, Relationship.Respect, bidirectionally: true);
		if (guard)
		{
			ped.Weapons.Give(WeaponHash.CarbineRifle, 400, equipNow: true, isAmmoLoaded: true);
		}
		else
		{
			ped.Weapons.Give(WeaponHash.Pistol50, 200, equipNow: false, isAmmoLoaded: true);
		}
		Protect(ped, on: true);
		Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, ped, true);
		return ped;
	}

	private static void Protect(Ped ped, bool on)
	{
		Function.Call(Hash.SET_ENTITY_INVINCIBLE, ped, on);
		Function.Call(Hash.SET_ENTITY_PROOFS, ped, on, on, on, on, on, on, on, on);
		Function.Call(Hash.SET_PED_CAN_BE_TARGETTED, ped, !on);
		Function.Call(Hash.SET_PED_CAN_RAGDOLL, ped, !on);
	}

	private void Provoke()
	{
		AddRep(Current.Id, -5f);
		Save();
		State = TraderState.Hostile;
		Group().SetRelationshipBetweenGroups(Game.Player.Character.RelationshipGroup, Relationship.Hate, bidirectionally: true);
		Ped character = Game.Player.Character;
		foreach (Ped item in new Ped[1] { trader }.Concat(guards))
		{
			if (!(item == null) && item.Exists())
			{
				Protect(item, on: false);
				Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, item, false);
				Function.Call(Hash.TASK_COMBAT_PED, item, character, 0, 16);
				Blip obj = item.AddBlip();
				obj.Color = BlipColor.Red;
				obj.Scale = 0.7f;
			}
		}
		if (blip != 0)
		{
			new Blip(blip).Delete();
			blip = 0;
		}
		Toast.Show(Current.Name, Loc.T("trade.attack"), Theme.Accent, Loc.T("trade.attack.note"));
	}

	public void Dismiss(bool announce)
	{
		if (Remote)
		{
			EndRemote();
			return;
		}
		if (announce && Current != null)
		{
			Toast.Show(Current.Name, Loc.T("trade.left"), new Col(160, 166, 178));
		}
		if (blip != 0)
		{
			new Blip(blip).Delete();
			blip = 0;
		}
		foreach (Ped item in new Ped[1] { trader }.Concat(guards))
		{
			if (!(item == null) && item.Exists())
			{
				item.AttachedBlip?.Delete();
				if (!item.IsDead && !item.IsOnScreen)
				{
					item.Delete();
					continue;
				}
				Protect(item, on: false);
				item.MarkAsNoLongerNeeded();
			}
		}
		trader = null;
		guards.Clear();
		if (groupMade)
		{
			Group().SetRelationshipBetweenGroups(Game.Player.Character.RelationshipGroup, Relationship.Respect, bidirectionally: true);
		}
		State = TraderState.Away;
		Current = null;
	}
}
