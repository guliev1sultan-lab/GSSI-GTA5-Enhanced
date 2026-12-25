using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Gangs;
using GSSI.Ui;

namespace GSSI.Guards;

public class Guards
{
	public class Preset
	{
		public string Ru, En;
		public string[] Models;
		public WeaponHash Primary, Secondary;
		public int Health, Price;
	}

	public class WeaponDef { public string Ru, En; public WeaponHash Hash; }

	public class CarDef { public string Name, Model; public int Price; public bool Siren; }

	private class Guard
	{
		public Ped Ped;
		public Blip Blip;
		public bool CarRole;
		public Vehicle Car;
	}

	private class GuardCar
	{
		public Vehicle V;
		public Blip Blip;
		public int Task;
		public int Target;
		public int Side;
		public int NextApply;
	}

	public static string L(string ru, string en) => Loc.IsRussian ? ru : en;

	public static readonly Preset[] Presets =
	{
		new Preset { Ru = "Элитная охрана (как в колонне)", En = "Elite security", Models = new[] { "s_m_m_highsec_01" }, Primary = WeaponHash.CarbineRifle, Secondary = WeaponHash.CombatPistol, Health = 400, Price = 2000 },
		new Preset { Ru = "Охранники", En = "Security", Models = new[] { "s_m_m_highsec_01", "s_m_m_highsec_02" }, Primary = WeaponHash.Pistol, Secondary = 0, Health = 200, Price = 600 },
		new Preset { Ru = "Частная военная компания", En = "Private contractor", Models = new[] { "s_m_m_chemsec_01" }, Primary = WeaponHash.AssaultRifle, Secondary = WeaponHash.CombatPistol, Health = 300, Price = 1200 },
		new Preset { Ru = "Спецназ", En = "Tactical response", Models = new[] { "s_m_y_swat_01" }, Primary = WeaponHash.CarbineRifle, Secondary = WeaponHash.CombatPistol, Health = 400, Price = 2500 },
		new Preset { Ru = "Армия", En = "Military", Models = new[] { "s_m_y_marine_03" }, Primary = WeaponHash.AdvancedRifle, Secondary = WeaponHash.CombatPistol, Health = 500, Price = 4000 },
		new Preset { Ru = "Уличные бойцы", En = "Street muscle", Models = new[] { "g_m_y_famdnf_01", "g_m_y_famca_01", "g_m_y_famfor_01" }, Primary = WeaponHash.Pistol, Secondary = 0, Health = 150, Price = 250 },
	};

	public static readonly WeaponDef[] Weapons =
	{
		new WeaponDef { Ru = "Нет", En = "None", Hash = 0 },
		new WeaponDef { Ru = "Пистолет", En = "Pistol", Hash = WeaponHash.Pistol },
		new WeaponDef { Ru = "Боевой пистолет", En = "Combat pistol", Hash = WeaponHash.CombatPistol },
		new WeaponDef { Ru = "Тяжёлый пистолет", En = "Heavy pistol", Hash = WeaponHash.HeavyPistol },
		new WeaponDef { Ru = "Пистолет .50", En = "Pistol .50", Hash = WeaponHash.Pistol50 },
		new WeaponDef { Ru = "Автоматический пистолет", En = "AP pistol", Hash = WeaponHash.APPistol },
		new WeaponDef { Ru = "Микро-ПП", En = "Micro SMG", Hash = WeaponHash.MicroSMG },
		new WeaponDef { Ru = "Пистолет-пулемёт", En = "SMG", Hash = WeaponHash.SMG },
		new WeaponDef { Ru = "Боевой ПП", En = "Combat PDW", Hash = WeaponHash.CombatPDW },
		new WeaponDef { Ru = "Помповый дробовик", En = "Pump shotgun", Hash = WeaponHash.PumpShotgun },
		new WeaponDef { Ru = "Штурмовой дробовик", En = "Assault shotgun", Hash = WeaponHash.AssaultShotgun },
		new WeaponDef { Ru = "Автомат", En = "Assault rifle", Hash = WeaponHash.AssaultRifle },
		new WeaponDef { Ru = "Карабин", En = "Carbine rifle", Hash = WeaponHash.CarbineRifle },
		new WeaponDef { Ru = "Улучшенная винтовка", En = "Advanced rifle", Hash = WeaponHash.AdvancedRifle },
		new WeaponDef { Ru = "Спецкарабин", En = "Special carbine", Hash = WeaponHash.SpecialCarbine },
		new WeaponDef { Ru = "Винтовка буллпап", En = "Bullpup rifle", Hash = WeaponHash.BullpupRifle },
		new WeaponDef { Ru = "Пулемёт", En = "MG", Hash = WeaponHash.MG },
		new WeaponDef { Ru = "Боевой пулемёт", En = "Combat MG", Hash = WeaponHash.CombatMG },
		new WeaponDef { Ru = "Снайперская винтовка", En = "Sniper rifle", Hash = WeaponHash.SniperRifle },
	};

	public static readonly CarDef[] Cars =
	{
		new CarDef { Name = "FBI Granger (сирена)", Model = "fbi2", Price = 1500, Siren = true },
		new CarDef { Name = "FBI Buffalo (сирена)", Model = "fbi", Price = 1500, Siren = true },
		new CarDef { Name = "Шериф Granger (сирена)", Model = "sheriff2", Price = 1200, Siren = true },
		new CarDef { Name = "Полиция без опознавательных (сирена)", Model = "police4", Price = 1200, Siren = true },
		new CarDef { Name = "Спецназ Riot, бронированный (сирена)", Model = "riot", Price = 6000, Siren = true },
		new CarDef { Name = "Baller LE LWB (бронированный)", Model = "baller6", Price = 2000 },
		new CarDef { Name = "Benefactor XLS (бронированный)", Model = "xls2", Price = 2000 },
		new CarDef { Name = "Cognoscenti (бронированный)", Model = "cognoscenti2", Price = 2500 },
		new CarDef { Name = "Schafter LWB (бронированный)", Model = "schafter6", Price = 2500 },
		new CarDef { Name = "Kuruma (бронированный)", Model = "kuruma2", Price = 3500 },
		new CarDef { Name = "Insurgent", Model = "insurgent2", Price = 5000 },
		new CarDef { Name = "Granger", Model = "granger", Price = 400 },
		new CarDef { Name = "Dubsta 6x6", Model = "dubsta3", Price = 2500 },
		new CarDef { Name = "Huntley S", Model = "huntley", Price = 1500 },
		new CarDef { Name = "Toros", Model = "toros", Price = 2000 },
	};

	public static readonly string[] RoeRu = { "Защищать меня", "Не стрелять", "Нападать первыми", "Только кулаки" };
	public static readonly string[] RoeEn = { "Defend me", "Hold fire", "Attack first", "Fists only" };
	public static readonly string[] DriveRu = { "Обычно", "Быстро", "Стоп" };
	public static readonly string[] SirenRu = { "Без сирен", "Мигалки без звука", "Мигалки со звуком" };
	public static readonly string[] StyleRu = { "Спокойно (по правилам)", "Быстро (на красный)", "Жёстко (обгоны, тараны)" };
	public static readonly string[] FormationRu = { "Конвой: ведущая машина впереди, остальные за мной", "Вокруг меня (впереди, сзади, по бокам)" };
	private static readonly int[] StyleCode = { 786603, 2883621, 1074528293 };
	private static readonly int[] AroundSide = { 0, -1, 3, 4, 1, 2 };

	public GuardsFile S = new GuardsFile();
	public Func<bool> MenuOpen = () => false;
	public Func<Gang> MyGang = () => null;

	private readonly List<Guard> guards = new List<Guard>();
	private readonly List<GuardCar> cars = new List<GuardCar>();
	private Vehicle vipCar;

	private Ped chauffeur;
	private Vehicle chCar;
	private bool chSpawned;
	private bool chRolling;
	private Vector3 chDest;
	private int chSpeed = 80;
	private int chNext;
	private readonly Dictionary<Keys, bool> keyWas = new Dictionary<Keys, bool>();
	private Blip vipBlip;
	private int strobeAt;
	private bool strobeOn;
	private readonly Random rnd = new Random();
	private int nextTick;
	private int nextScan;
	private bool cWas;

	private GuardCar driveCar;
	private Vector3 driveTo;
	private int driveMode;
	private int driveNext;

	private Vehicle medicCar;
	private Ped medic;
	private Blip medicBlip;
	private bool medicParked;
	private int medicSlow;
	private int medicNext;
	private int medicStart;
	private bool eWas;
	private int immunityUntil;
	public bool HoldPosition { get; private set; }
	public bool GuardsOut { get; private set; }
	public bool ConvoyHalt { get; private set; }
	public bool AttackAll { get; private set; }
	public string Hint;

	public int Alive => guards.Count(g => Ok(g.Ped));
	public int PersonalAlive => guards.Count(g => Ok(g.Ped) && !g.CarRole);
	public int ConvoyAlive => guards.Count(g => Ok(g.Ped) && g.CarRole);
	public int Wanted => S.Count + S.ConvoyCars * S.PerCar;
	public int CarCount => cars.Count(c => Ok(c.V));

	public bool EscortNear()
	{
		Ped me = Game.Player.Character;
		return me != null && guards.Any(g => Ok(g.Ped) && g.Ped.Position.DistanceTo(me.Position) < 80f);
	}
	public bool Driving => driveCar != null;
	public int DriveMode => driveMode;
	public bool MedicComing => medicCar != null;
	public int ImmunityLeft => Math.Max(0, (immunityUntil - Game.GameTime) / 1000);
	public Preset CurPreset => Presets[Math.Max(0, Math.Min(Presets.Length - 1, S.Preset))];
	public CarDef CurCar => Cars[Math.Max(0, Math.Min(Cars.Length - 1, S.Car))];
	public CarDef CurVip => Cars[Math.Max(0, Math.Min(Cars.Length - 1, S.VipCar))];
	public int VipPrice => S.Paid ? CurVip.Price : 0;
	public bool HasVip => Ok(vipCar);

	private static bool Ok(Entity e) => e != null && e.Exists() && !e.IsDead;
	private static Ped Me => Game.Player.Character;
	private static int Clamp(int v, int a, int b) => Math.Max(a, Math.Min(b, v));

	public void Load()
	{
		S = Storage.Load<GuardsFile>("guards.json") ?? new GuardsFile();
		if (S.Version < 2)
		{

			var d = new GuardsFile();
			bool convoy = S.Mode != 0;
			S.ConvoyCars = convoy ? Math.Max(1, Math.Min(6, (S.Count + 2) / 3)) : d.ConvoyCars;
			S.Count = 3;
			S.PerCar = d.PerCar; S.Sirens = d.Sirens; S.CarArmor = d.CarArmor;
			S.Spacing = d.Spacing; S.MaxSpeed = d.MaxSpeed; S.DriveStyle = d.DriveStyle; S.Formation = d.Formation;
			S.Dismount = d.Dismount; S.BlackCars = d.BlackCars;
			if (S.Preset == 0) S.Preset = 5;
			if (S.Primary >= 5) S.Primary++;
			if (S.Secondary >= 5) S.Secondary++;
		}
		if (S.Version < 4)
		{
			S.Formation = 0;
		}
		if (S.Version < 3)
		{
			S.Vip = true;
			S.VipCar = 5;
			S.Car = 0;
			S.Version = 3;
		}
		if (S.Version < 4) S.Version = 4;
		S.Count = Clamp(S.Count, 0, 6);
		S.ConvoyCars = Clamp(S.ConvoyCars, 0, 6);
		S.PerCar = Clamp(S.PerCar, 1, 4);
		S.Spacing = Clamp(S.Spacing, 5, 40);
		S.MaxSpeed = Clamp(S.MaxSpeed, 60, 220);
		S.DriveStyle = Clamp(S.DriveStyle, 0, 2);
		S.Formation = Clamp(S.Formation, 0, 1);
		S.Sirens = Clamp(S.Sirens, 0, 2);
		if (S.Accuracy <= 0) S.Accuracy = 60;
	}

	public void Save() => Storage.Save("guards.json", S);

	public int HirePrice => S.Paid ? CurPreset.Price : 0;
	public int CarPrice => S.Paid ? CurCar.Price : 0;

	public int MissingCost()
	{
		int needFoot = Math.Max(0, S.Count - PersonalAlive);

		int convoyWant = Math.Max(0, S.ConvoyCars - CarCount) * S.PerCar;
		foreach (GuardCar gc in cars) if (Ok(gc.V)) convoyWant += Math.Min(S.PerCar, SeatsOf(gc.V));
		int needConvoy = Math.Max(0, convoyWant - ConvoyAlive);
		int needCars = Math.Max(0, S.ConvoyCars - CarCount);
		return (needFoot + needConvoy) * HirePrice + needCars * CarPrice + (S.Vip && !HasVip ? VipPrice : 0);
	}

	public string Hire()
	{
		Save();
		int made = 0;

		if (chauffeur != null) DismissChauffeur(Me, takeWheel: true);

		var foot = guards.Where(g => Ok(g.Ped) && !g.CarRole).ToList();
		for (int i = foot.Count - 1; i >= S.Count; i--) RemoveGuard(foot[i], delete: false);
		var conv = guards.Where(g => Ok(g.Ped) && g.CarRole).ToList();
		for (int i = conv.Count - 1; i >= S.ConvoyCars * S.PerCar; i--) RemoveGuard(conv[i], delete: false);
		foreach (GuardCar c in cars.Skip(S.ConvoyCars).ToList()) RemoveCar(c, delete: false);

		int cost = MissingCost();
		if (Wallet.Money < cost) return L($"Не хватает денег: нужно ${cost}", $"Not enough money: need ${cost}");

		for (int i = PersonalAlive; i < S.Count; i++)
		{
			Ped p = SpawnGuard(Me.Position.Around(3f + i * 0.6f));
			if (p != null) made++;
		}
		takenSlots.Clear();

		if (S.Vip && !HasVip) SpawnVip();

		CleanCars();
		while (CarCount < S.ConvoyCars)
		{
			if (BuyCar(charge: false) == null) break;
		}
		foreach (GuardCar c in cars.Where(x => Ok(x.V)).ToList())
		{
			int inCar = guards.Count(g => Ok(g.Ped) && g.CarRole && g.Car == c.V);
			for (int seat = inCar; seat < Math.Min(S.PerCar, SeatsOf(c.V)); seat++)
			{
				Ped p = SpawnGuardInCar(c.V);
				if (p != null) made++;
			}
		}

		int paid = Math.Max(0, Math.Min(cost, cost - MissingCost()));
		if (paid > 0) Wallet.Money -= paid;
		if (paid < cost) Log.Write($"Guards: charged ${paid} of ${cost} (not everything could be spawned).");
		Log.Write($"Guards: hired {made}; foot {PersonalAlive}, convoy {ConvoyAlive} in {CarCount} cars.");
		return made > 0 || paid > 0
			? L($"Охрана: рядом {PersonalAlive}, в колонне {ConvoyAlive} ({CarCount} маш.)", $"Guards: {PersonalAlive} close, {ConvoyAlive} in convoy")
			: L("Охрана уже в сборе", "Guards already here");
	}

	public string Refresh()
	{
		Save();
		foreach (Guard g in guards.Where(x => Ok(x.Ped) && x.Ped != chauffeur).ToList())
		{
			Vector3 pos = g.Ped.Position;
			Vehicle car = g.Ped.IsInVehicle() ? g.Ped.CurrentVehicle : null;
			VehicleSeat seat = car != null ? g.Ped.SeatIndex : VehicleSeat.None;
			bool role = g.CarRole;
			Vehicle assigned = g.Car;
			RemoveGuard(g, delete: true);
			Ped p = SpawnGuard(pos);
			if (p == null) continue;
			Guard ng = guards.Last();
			ng.CarRole = role;
			ng.Car = assigned;
			if (car != null && car.Exists()) p.SetIntoVehicle(car, seat);
		}
		foreach (GuardCar c in cars) if (Ok(c.V)) DressCar(c.V);
		if (HasVip) DressCar(vipCar, vip: true);
		return L("Охрана и машины обновлены", "Guards and cars refreshed");
	}

	private Ped SpawnGuard(Vector3 pos)
	{
		Ped p = CreateGuard(m => Spawn.Ped(m, pos, Me.Heading, "guard"));
		if (p == null) return null;
		guards.Add(new Guard { Ped = p, Blip = MakeBlip(p), CarRole = false });
		return p;
	}

	private Ped SpawnGuardInCar(Vehicle v)
	{
		VehicleSeat seat = v.IsSeatFree(VehicleSeat.Driver) ? VehicleSeat.Driver : VehicleSeat.None;
		if (seat == VehicleSeat.None)
		{
			for (int i = 0; i < v.PassengerCapacity; i++)
				if (v.IsSeatFree((VehicleSeat)i)) { seat = (VehicleSeat)i; break; }
		}
		if (seat == VehicleSeat.None) return null;
		Ped p = CreateGuard(m => Spawn.PedOnSeat(v, seat, m, "convoy guard"));
		if (p == null) return null;
		guards.Add(new Guard { Ped = p, Blip = MakeBlip(p), CarRole = true, Car = v });
		return p;
	}

	private Ped CreateGuard(Func<Model, Ped> make)
	{
		string model = PickModel();
		Ped p = make(ModelCatalog.ToModel(model));
		if (p == null && model != CurPreset.Models[0]) p = make(ModelCatalog.ToModel(CurPreset.Models[0]));
		if (p == null || !p.Exists()) return null;
		Setup(p);
		return p;
	}

	private Blip MakeBlip(Ped p)
	{
		Blip b = p.AddBlip();
		b.Color = BlipColor.Blue;
		b.Scale = 0.5f;
		b.IsShortRange = true;
		b.Name = L("Охрана", "Guard");
		return b;
	}

	private string PickModel()
	{
		if (S.Skin == "gang")
		{
			Gang g = MyGang();
			if (g != null && g.Skins.Count > 0) { var rank = GSSI.Gangs.Lore.RankSkins(g.Skins); return rank[rnd.Next(rank.Count)]; }
		}
		else if (!string.IsNullOrEmpty(S.Skin))
		{
			return S.Skin;
		}
		string[] ms = CurPreset.Models;
		return ms[rnd.Next(ms.Length)];
	}

	public WeaponHash PrimaryHash => S.Primary < 0 ? CurPreset.Primary : Weapons[Clamp(S.Primary, 0, Weapons.Length - 1)].Hash;
	public WeaponHash SecondaryHash => S.Secondary < 0 ? CurPreset.Secondary : Weapons[Clamp(S.Secondary, 0, Weapons.Length - 1)].Hash;

	private void Setup(Ped p)
	{
		p.IsPersistent = true;
		int hp = CurPreset.Health + S.HealthBonus;
		p.MaxHealth = hp;
		p.Health = hp;
		p.Armor = S.Armor ? 100 : 0;
		p.Accuracy = Clamp(S.Accuracy, 1, 100);
		p.CanSufferCriticalHits = !S.NoHeadshot;
		p.IsInvincible = S.GuardGod;
		Arm(p);
		p.RelationshipGroup = Me.RelationshipGroup;
		Function.Call(Hash.SET_PED_CAN_BE_TARGETTED_BY_PLAYER, p, Game.Player, false);
		Function.Call(Hash.SET_PED_CONFIG_FLAG, p, 17, false);
		Function.Call(Hash.SET_PED_CONFIG_FLAG, p, 24, false);
		Function.Call(Hash.SET_PED_CONFIG_FLAG, p, 35, false);
		Function.Call(Hash.SET_PED_CONFIG_FLAG, p, 281, true);
		Function.Call(Hash.SET_PED_CONFIG_FLAG, p, 374, true);
		Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, p, 0, false);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, p, 46, true);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, p, 3, false);
		p.KeepTaskWhenMarkedAsNoLongerNeeded = true;
		ApplyRoe(p);
	}

	private void Arm(Ped p)
	{
		p.Weapons.RemoveAll();
		if (S.Roe == 3) return;
		WeaponHash a = PrimaryHash, b = SecondaryHash;
		if (b != 0) p.Weapons.Give(b, 9999, equipNow: false, isAmmoLoaded: true);
		if (a != 0) p.Weapons.Give(a, 9999, equipNow: true, isAmmoLoaded: true);
	}

	public void ApplyLive()
	{
		Save();
		foreach (Guard g in guards)
		{
			if (!Ok(g.Ped)) continue;
			g.Ped.Accuracy = Clamp(S.Accuracy, 1, 100);
			g.Ped.Armor = S.Armor ? 100 : 0;
			g.Ped.CanSufferCriticalHits = !S.NoHeadshot;
			g.Ped.IsInvincible = S.GuardGod;
			Arm(g.Ped);
			ApplyRoe(g.Ped);
		}
		foreach (GuardCar c in cars) if (Ok(c.V)) { DressCar(c.V); c.Task = 0; }
	}

	private void ApplyRoe(Ped p)
	{
		bool passive = S.Roe == 1;
		Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, p, passive);
		p.BlockPermanentEvents = passive;
		Function.Call(Hash.SET_PED_KEEP_TASK, p, true);
		Function.Call(Hash.SET_PED_COMBAT_ABILITY, p, passive ? 0 : 2);
		Function.Call(Hash.SET_PED_COMBAT_RANGE, p, S.Roe == 3 ? 0 : 2);
		Function.Call(Hash.SET_PED_COMBAT_MOVEMENT, p, S.Roe == 2 ? 3 : 1);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, p, 5, !passive);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, p, 23, S.Roe == 3);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, p, 46, !passive);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, p, 52, !passive);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, p, 100, !passive);
	}

	public string DismissAll()
	{
		int n = guards.Count;
		foreach (Guard g in guards.ToList()) RemoveGuard(g, delete: false);
		foreach (GuardCar c in cars.ToList()) RemoveCar(c, delete: false);
		RemoveVip(delete: false);
		driveCar = null;
		HoldPosition = false;
		return n > 0 ? L($"Отпущено охранников: {n}", $"Dismissed {n} guards") : L("Охраны нет", "No guards");
	}

	public string DismissConvoy()
	{
		int n = 0;
		foreach (Guard g in guards.Where(x => x.CarRole).ToList()) { RemoveGuard(g, delete: false); n++; }
		foreach (GuardCar c in cars.ToList()) RemoveCar(c, delete: false);
		driveCar = null;
		return L($"Колонна отпущена ({n} чел.)", $"Convoy dismissed ({n})");
	}

	private void RemoveGuard(Guard g, bool delete)
	{
		guards.Remove(g);
		if (g.Blip != null && g.Blip.Exists()) g.Blip.Delete();
		if (g.Ped == null || !g.Ped.Exists()) return;
		LeaveGroup(g.Ped);
		if (delete) { g.Ped.Delete(); return; }
		g.Ped.IsInvincible = false;
		g.Ped.BlockPermanentEvents = false;
		Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, g.Ped, false);
		if (g.Ped == chauffeur || (g.Ped.IsInVehicle() && Ok(Me) && Me.IsInVehicle(g.Ped.CurrentVehicle))) { g.Ped.MarkAsNoLongerNeeded(); return; }
		if (g.Ped.IsInVehicle()) Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, g.Ped, g.Ped.CurrentVehicle, 20f, 786603);
		else g.Ped.Task.WanderAround();
		g.Ped.MarkAsNoLongerNeeded();
	}

	private void RemoveCar(GuardCar c, bool delete)
	{
		cars.Remove(c);
		if (c.Blip != null && c.Blip.Exists()) c.Blip.Delete();
		if (driveCar == c) driveCar = null;
		if (c.V == null || !c.V.Exists()) return;
		c.V.IsSirenActive = false;
		c.V.IsInvincible = false;
		if (delete) c.V.Delete();
		else c.V.MarkAsNoLongerNeeded();
	}

	private static void JoinGroup(Ped p)
	{
		PedGroup grp = Me.PedGroup;
		if (p.IsInGroup || grp.MemberCount >= 7) return;
		grp.Add(p, leader: false);
		p.NeverLeavesGroup = true;
		Function.Call(Hash.SET_PED_CAN_TELEPORT_TO_GROUP_LEADER, p, Function.Call<int>(Hash.GET_PED_GROUP_INDEX, Me), true);
	}

	private static void LeaveGroup(Ped p)
	{
		if (p.IsInGroup) Function.Call(Hash.REMOVE_PED_FROM_GROUP, p);
	}

	public void ModeChanged()
	{
		Save();
		foreach (GuardCar c in cars) c.Task = 0;
	}

	private static int SeatsOf(Vehicle v) => Math.Max(1, v.PassengerCapacity + 1);

	private void CleanCars()
	{
		cars.RemoveAll(c =>
		{
			if (Ok(c.V)) return false;
			if (c.Blip != null && c.Blip.Exists()) c.Blip.Delete();
			if (driveCar == c) driveCar = null;
			return true;
		});
	}

	private readonly List<Vector3> takenSlots = new List<Vector3>();

	private bool RoadSlot(Vector3 near, out Vector3 pos, out float heading)
	{
		Ped me = Me;
		for (int n = 1; n < 40; n++)
		{
			OutputArgument op = new OutputArgument(), oh = new OutputArgument(), ol = new OutputArgument();
			if (!Function.Call<bool>(Hash.GET_NTH_CLOSEST_VEHICLE_NODE_WITH_HEADING, near.X, near.Y, near.Z, n, op, oh, ol, 1, 3f, 0f)) continue;
			Vector3 c = op.GetResult<Vector3>();
			float hd = oh.GetResult<float>();
			if (c.DistanceTo(me.Position) < 6f) continue;
			if (takenSlots.Any(t => t.DistanceTo(c) < 8f)) continue;
			if (World.GetNearbyVehicles(c, 5f).Any(v => v.Exists() && v != me.CurrentVehicle)) continue;
			if (World.GetNearbyPeds(c, 2f).Any(x => x.Exists() && x != me)) continue;
			if (Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, c.X, c.Y, c.Z) != 0) continue;
			float diff = Math.Abs(((hd - me.Heading) % 360f + 540f) % 360f - 180f);
			if (diff > 90f) hd = (hd + 180f) % 360f;
			takenSlots.Add(c);
			pos = c;
			heading = hd;
			return true;
		}
		pos = World.GetNextPositionOnStreet(near);
		heading = me.Heading;
		takenSlots.Add(pos);
		return false;
	}

	private void SpawnVip()
	{
		Ped me = Me;
		RoadSlot(me.Position + me.ForwardVector * 10f, out Vector3 pos, out float hd);
		Vehicle v = Spawn.Vehicle(ModelCatalog.ToModel(CurVip.Model), pos, hd, "vip car");
		if (v == null || !v.Exists()) return;
		v.IsPersistent = true;
		Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v);
		DressCar(v);
		v.LockStatus = VehicleLockStatus.Unlocked;
		v.IsEngineRunning = true;
		vipCar = v;
		vipBlip = v.AddBlip();
		vipBlip.Color = BlipColor.Yellow;
		vipBlip.Scale = 0.8f;
		vipBlip.Name = L("Ваша машина", "Your car");
		Log.Write("Guards: VIP car " + CurVip.Model + " delivered.");
	}

	private void RemoveVip(bool delete)
	{
		if (vipBlip != null && vipBlip.Exists()) vipBlip.Delete();
		vipBlip = null;
		if (vipCar != null && vipCar.Exists())
		{
			vipCar.IsInvincible = false;
			if (delete) vipCar.Delete(); else vipCar.MarkAsNoLongerNeeded();
		}
		vipCar = null;
	}

	private GuardCar BuyCar(bool charge)
	{
		if (charge && Wallet.Money < CarPrice)
		{
			Hint = L($"Нет денег на машину колонны (${CarPrice})", $"No money for a convoy car (${CarPrice})");
			return null;
		}
		Ped me = Me;
		int n = cars.Count;

		Vector3 near = n == 0 ? me.Position + me.ForwardVector * 28f : me.Position - me.ForwardVector * (12f + n * 11f);
		RoadSlot(near, out Vector3 pos, out float hd);
		Vehicle v = Spawn.Vehicle(ModelCatalog.ToModel(CurCar.Model), pos, hd, "convoy car");
		if (v == null || !v.Exists()) return null;
		v.IsPersistent = true;
		Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v);
		DressCar(v);
		Blip b = v.AddBlip();
		b.Color = BlipColor.Blue;
		b.Scale = 0.65f;
		b.IsShortRange = true;
		b.Name = L("Колонна", "Convoy");
		var gc = new GuardCar { V = v, Blip = b, Side = AroundSide[n % AroundSide.Length] };
		cars.Add(gc);
		if (charge && CarPrice > 0) Wallet.Money -= CarPrice;
		Log.Write("Guards: convoy car " + CurCar.Model + " delivered.");
		return gc;
	}

	private void DressCar(Vehicle v, bool vip = false)
	{
		Function.Call(Hash.SET_VEHICLE_MOD_KIT, v, 0);
		if (S.BlackCars)
		{
			Function.Call(Hash.SET_VEHICLE_COLOURS, v, 0, 0);
			Function.Call(Hash.SET_VEHICLE_EXTRA_COLOURS, v, 0, 0);
			v.Mods.WindowTint = VehicleWindowTint.Limo;
		}
		if (S.CarArmor)
		{
			foreach (int mod in new[] { 11, 12, 13, 15, 16 })
			{
				int count = Function.Call<int>(Hash.GET_NUM_VEHICLE_MODS, v, mod);
				if (count > 0) Function.Call(Hash.SET_VEHICLE_MOD, v, mod, count - 1, false);
			}
			Function.Call(Hash.TOGGLE_VEHICLE_MOD, v, 18, true);
			Function.Call(Hash.SET_VEHICLE_TYRES_CAN_BURST, v, false);
			Function.Call(Hash.SET_VEHICLE_STRONG, v, true);
			Function.Call(Hash.SET_VEHICLE_HAS_STRONG_AXLES, v, true);
		}
		else
		{
			Function.Call(Hash.SET_VEHICLE_TYRES_CAN_BURST, v, true);
		}
		v.IsInvincible = S.CarGod;
		if (!vip) SetSiren(v);
	}

	private void SetSiren(Vehicle v)
	{
		bool on = S.Sirens > 0;
		v.IsSirenActive = on;
		v.IsSirenSilent = S.Sirens == 1;
	}

	public void SirensChanged()
	{
		Save();
		foreach (GuardCar c in cars) if (Ok(c.V)) SetSiren(c.V);
		if (Ok(vipCar)) SetSiren(vipCar);
	}

	public void Tick()
	{
		Hint = null;
		if (MenuOpen()) PrimeKeys();
		if (guards.Count == 0 && cars.Count == 0 && vipCar == null && chauffeur == null && medicCar == null && immunityUntil == 0)
		{
			if (!MenuOpen() && Ok(Me)) ChauffeurKeys(Me);
			return;
		}
		if (vipCar != null && !Ok(vipCar)) { RemoveVip(delete: false); Toast.Show(L("Охрана", "Guards"), L("Ваша машина уничтожена", "Your car was destroyed"), Theme.Accent); }
		Ped me = Me;
		if (!Ok(me)) return;
		if (!MenuOpen())
		{
			AttackKey(me);
			BoardKey(me);
			Medic(me);
		}
		Immunity();
		Strobe();
		if (!MenuOpen()) ChauffeurKeys(me);
		ChauffeurTick(me);
		int now = Game.GameTime;
		if (now < nextTick) return;
		nextTick = now + 500;
		Cleanup();
		CleanCars();
		Vehicle myCar = me.IsInVehicle() ? me.CurrentVehicle : null;
		GuardCar mine = myCar == null ? null : cars.FirstOrDefault(c => c.V == myCar);
		foreach (Guard g in guards)
		{
			if (!Ok(g.Ped) || HoldPosition) continue;
			if (g.Ped == chauffeur) continue;
			if (driveCar != null && g.Car == driveCar.V) continue;
			if (!g.CarRole) { FootGuard(g, me); continue; }
			if (g.Car == null || !Ok(g.Car)) { g.Car = FreeCar(); if (g.Car == null) { FootGuard(g, me); continue; } }
			CarGuard(g, me, myCar, mine);
		}
		DriveCars(me, myCar, mine);
		if (driveCar != null) DriveTick();
		if ((S.Roe == 2 || AttackAll) && now >= nextScan)
		{
			nextScan = now + 2000;
			ScanAggressive(me);
		}
		CatchUp(me, myCar);
	}

	private void Strobe()
	{
		if (S.Sirens == 0 || (cars.Count == 0 && vipCar == null)) return;
		int now = Game.GameTime;
		if (now < strobeAt) return;
		strobeAt = now + 180;
		strobeOn = !strobeOn;
		var strobeCars = cars.Select(c => c.V).ToList();
		if (Ok(vipCar)) strobeCars.Add(vipCar);
		foreach (Vehicle sv in strobeCars)
		{
			if (!Ok(sv) || sv.HasSiren) continue;
			var c = new { V = sv };
			Function.Call(Hash.SET_VEHICLE_INDICATOR_LIGHTS, c.V, 0, strobeOn);
			Function.Call(Hash.SET_VEHICLE_INDICATOR_LIGHTS, c.V, 1, !strobeOn);
			Function.Call(Hash.SET_VEHICLE_FULLBEAM, c.V, strobeOn);
			Function.Call(Hash.SET_VEHICLE_LIGHTS, c.V, 2);
		}
	}

	private Vehicle FreeCar()
	{
		foreach (GuardCar c in cars)
		{
			if (!Ok(c.V)) continue;
			int used = guards.Count(x => Ok(x.Ped) && x.Car == c.V);
			if (used < Math.Min(S.PerCar, SeatsOf(c.V))) return c.V;
		}
		return null;
	}

	private void Cleanup()
	{
		for (int i = guards.Count - 1; i >= 0; i--)
		{
			Guard g = guards[i];
			if (Ok(g.Ped)) continue;
			if (g.Blip != null && g.Blip.Exists()) g.Blip.Delete();
			if (g.Ped != null && g.Ped.Exists()) g.Ped.MarkAsNoLongerNeeded();
			guards.RemoveAt(i);
			Toast.Show(L("Охрана", "Guards"), L("Охранник погиб", "A guard is down"), Theme.Accent, $"{Alive}/{Wanted}");
		}
	}

	private void FootGuard(Guard g, Ped me)
	{
		if (g.Ped.IsInGroup) return;
		JoinGroup(g.Ped);
		if (!g.Ped.IsInGroup && !g.Ped.IsInCombat && !g.Ped.IsInVehicle() && g.Ped.Position.DistanceTo(me.Position) > 6f)
		{
			Function.Call(Hash.TASK_FOLLOW_TO_OFFSET_OF_ENTITY, g.Ped, me, (float)(rnd.NextDouble() * 4 - 2), -2.5f, 0f, 3f, -1, 2f, true);
		}
	}

	private void CarGuard(Guard g, Ped me, Vehicle myCar, GuardCar mine)
	{
		Ped p = g.Ped;
		Vehicle car = g.Car;
		LeaveGroup(p);

		if (mine != null && car == mine.V)
		{
			if (!p.IsInVehicle(car) && !IsEntering(p)) EnterAny(p, car, driverOk: false);
			return;
		}

		bool perimeter = GuardsOut || (S.Dismount && myCar == null && me.Position.DistanceTo(car.Position) < 60f && car.Speed < 1f);
		if (perimeter)
		{

			Ped carDriver = car.Driver;
			bool noDriver = carDriver == null || !carDriver.Exists() || carDriver.IsDead;
			bool isDriver = carDriver == p || (noDriver && guards.FirstOrDefault(x => Ok(x.Ped) && x.Car == car)?.Ped == p);
			if (isDriver)
			{
				if (!p.IsInVehicle(car) && !IsEntering(p)) p.Task.EnterVehicle(car, VehicleSeat.Driver, -1, 2f);
				return;
			}
			if (p.IsInVehicle())
			{
				if (!IsLeaving(p)) { p.Task.LeaveVehicle(); }
				return;
			}
			if (!p.IsInCombat && !Function.Call<bool>(Hash.GET_IS_TASK_ACTIVE, p, 203))
			{
				Function.Call(Hash.TASK_GUARD_CURRENT_POSITION, p, 8f, 8f, true);
			}
			return;
		}
		if (p.IsInCombat && myCar == null) return;
		if (!p.IsInVehicle(car) && !IsEntering(p))
		{
			bool wantDriver = car.Driver == null || !car.Driver.Exists() || car.Driver.IsDead;
			EnterAny(p, car, wantDriver);
		}
	}

	private static bool IsEntering(Ped p) => Function.Call<bool>(Hash.GET_IS_TASK_ACTIVE, p, 160) || Function.Call<bool>(Hash.GET_IS_TASK_ACTIVE, p, 161);
	private static bool IsLeaving(Ped p) => Function.Call<bool>(Hash.GET_IS_TASK_ACTIVE, p, 2);

	private void EnterAny(Ped p, Vehicle car, bool driverOk)
	{
		if (driverOk && car.IsSeatFree(VehicleSeat.Driver)) { p.Task.EnterVehicle(car, VehicleSeat.Driver, -1, 2f); return; }
		for (int i = 0; i < car.PassengerCapacity; i++)
		{
			if (car.IsSeatFree((VehicleSeat)i)) { p.Task.EnterVehicle(car, (VehicleSeat)i, -1, 2f); return; }
		}
	}

	private void DriveCars(Ped me, Vehicle myCar, GuardCar mine)
	{
		int now = Game.GameTime;
		Entity lead = myCar;
		int idx = 0;
		float speed = S.MaxSpeed / 3.6f;
		int style = StyleCode[Clamp(S.DriveStyle, 0, 2)];
		foreach (GuardCar c in cars)
		{
			if (!Ok(c.V) || c == mine || c == driveCar) continue;
			Ped d = c.V.Driver;
			if (d == null || !d.Exists() || d.IsDead || !guards.Any(g => g.Ped == d)) continue;
			if (ConvoyHalt || HoldPosition) { Stop(c, d); idx++; continue; }
			if (myCar != null && S.Formation == 0 && idx == 0 && myCar.Driver == me)
			{

				bool wp = Function.Call<bool>(Hash.IS_WAYPOINT_ACTIVE);
				float gap = c.V.Position.DistanceTo(myCar.Position);
				if (wp)
				{
					Vector3 to = World.WaypointPosition;
					if (c.Task != 4 || now >= c.NextApply)
					{
						Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE, d, c.V, to.X, to.Y, to.Z, speed, style, 15f);
						Function.Call(Hash.SET_DRIVER_ABILITY, d, 1f);
						Function.Call(Hash.SET_PED_KEEP_TASK, d, true);
						c.Task = 4;
						c.NextApply = now + 15000;
					}
					float cruise = gap > 80f ? 1f : gap > 50f ? 7f : Math.Min(speed, Math.Max(14f, myCar.Speed + 6f));
					Function.Call(Hash.SET_DRIVE_TASK_CRUISE_SPEED, d, cruise);
				}
				else if (c.Task != 5 || now >= c.NextApply)
				{
					Function.Call(Hash.TASK_VEHICLE_ESCORT, d, c.V, myCar, 0, speed, style, (float)S.Spacing, 20, 25f);
					Function.Call(Hash.SET_PED_KEEP_TASK, d, true);
					c.Task = 5;
					c.NextApply = now + 12000;
				}
				idx++;
				continue;
			}
			if (myCar != null)
			{
				bool boarding = guards.Any(g => Ok(g.Ped) && g.Car == c.V && !g.Ped.IsInVehicle(c.V));
				if (boarding && c.V.Position.DistanceTo(me.Position) < 40f) { Stop(c, d); idx++; continue; }
				Vehicle target;
				int side;
				if (S.Formation == 1) { target = myCar; side = AroundSide[idx % AroundSide.Length]; }
				else { target = lead as Vehicle ?? myCar; side = -1; }
				if (c.Task != 1 || c.Target != target.Handle || c.Side != side || now >= c.NextApply)
				{
					Function.Call(Hash.TASK_VEHICLE_ESCORT, d, c.V, target, side, speed, style, (float)S.Spacing, 20, 25f);
					Function.Call(Hash.SET_DRIVER_ABILITY, d, 1f);
					Function.Call(Hash.SET_DRIVER_AGGRESSIVENESS, d, S.DriveStyle == 2 ? 1f : 0.5f);
					Function.Call(Hash.SET_PED_KEEP_TASK, d, true);
					c.Task = 1;
					c.Target = target.Handle;
					c.Side = side;
					c.NextApply = now + 12000;
				}
				lead = c.V;
				idx++;
				continue;
			}

			float dist = c.V.Position.DistanceTo(me.Position);
			if (S.Dismount && dist < 60f) { Stop(c, d); idx++; continue; }
			if (dist > 30f)
			{
				if (c.Task != 2 || now >= c.NextApply)
				{
					Vector3 to = me.Position;
					Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE, d, c.V, to.X, to.Y, to.Z, Math.Min(speed, 20f), 786603, 15f + idx * S.Spacing * 0.5f);
					c.Task = 2;
					c.NextApply = now + 5000;
				}
			}
			else Stop(c, d);
			idx++;
		}
	}

	private void Stop(GuardCar c, Ped d)
	{
		if (c.Task == 3) return;

		Function.Call(Hash.CLEAR_PED_TASKS, d);
		Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, d, c.V, 1, 4000);
		Function.Call(Hash.SET_PED_KEEP_TASK, d, true);
		c.Task = 3;
	}

	private void CatchUp(Ped me, Vehicle myCar)
	{
		foreach (GuardCar c in cars)
		{
			if (!Ok(c.V) || c == driveCar || (myCar != null && c.V == myCar)) continue;
			if (c.V.Position.DistanceTo(me.Position) > 300f && !c.V.IsOnScreen)
			{
				Vector3 pos = World.GetNextPositionOnStreet(me.Position - me.ForwardVector * 35f);
				c.V.Position = pos;
				c.V.Heading = me.Heading;
				c.Task = 0;
			}
		}
		foreach (Guard g in guards)
		{
			if (!Ok(g.Ped) || g.Ped.IsInVehicle() || g.CarRole) continue;
			if (g.Ped.Position.DistanceTo(me.Position) > 150f && !g.Ped.IsOnScreen && myCar == null) g.Ped.Position = me.Position.Around(5f);
		}
	}

	public string ToggleHold()
	{
		if (Alive == 0) return L("Охраны нет", "No guards");
		HoldPosition = !HoldPosition;
		foreach (Guard g in guards)
		{
			if (!Ok(g.Ped)) continue;
			if (HoldPosition) { LeaveGroup(g.Ped); g.Ped.Task.StandStill(-1); Function.Call(Hash.SET_PED_KEEP_TASK, g.Ped, true); }
			else { g.Ped.Task.ClearAll(); ApplyRoe(g.Ped); }
		}
		foreach (GuardCar c in cars) c.Task = 0;
		return HoldPosition ? L("Охрана стоит на месте", "Guards hold position") : L("Охрана снова с вами", "Guards follow you again");
	}

	public string Reset()
	{
		Ped me = Me;
		HoldPosition = false;
		GuardsOut = false;
		ConvoyHalt = false;
		AttackAll = false;
		driveCar = null;
		takenSlots.Clear();
		bool inCar = me.IsInVehicle();
		foreach (Guard g in guards.Where(x => Ok(x.Ped) && !x.CarRole && x.Ped != chauffeur))
		{
			g.Ped.Task.ClearAllImmediately();
			if (!inCar) g.Ped.Position = me.Position.Around(2.5f);
			ApplyRoe(g.Ped);
			JoinGroup(g.Ped);
		}
		int n = 0;
		foreach (GuardCar c in cars.Where(x => Ok(x.V)))
		{
			if (inCar && c.V == me.CurrentVehicle) { n++; continue; }
			Vector3 near = n == 0 ? me.Position + me.ForwardVector * 28f : me.Position - me.ForwardVector * (12f + n * 11f);
			RoadSlot(near, out Vector3 pos, out float hd);
			c.V.Position = pos;
			c.V.Heading = hd;
			c.V.Velocity = Vector3.Zero;
			Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, c.V);
			c.V.Repair();
			var crew = guards.Where(x => Ok(x.Ped) && x.CarRole && x.Car == c.V).ToList();
			for (int i = 0; i < crew.Count; i++)
			{
				crew[i].Ped.Task.ClearAllImmediately();
				Function.Call(Hash.SET_PED_INTO_VEHICLE, crew[i].Ped, c.V, i == 0 ? -1 : i - 1);
			}
			c.Task = 0;
			n++;
		}
		if (Ok(vipCar) && !(inCar && me.CurrentVehicle == vipCar))
		{
			RoadSlot(me.Position + me.ForwardVector * 10f, out Vector3 vp, out float vh);
			vipCar.Position = vp;
			vipCar.Heading = vh;
			vipCar.Velocity = Vector3.Zero;
			Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, vipCar);
		}
		return L("Сброс: охрана возле вас, колонна на дороге", "Reset: guards with you");
	}

	public string Regroup()
	{
		foreach (Guard g in guards)
		{
			if (!Ok(g.Ped) || g.Ped.IsInVehicle()) continue;
			g.Ped.Task.ClearAll();
			ApplyRoe(g.Ped);
			if (!g.CarRole && g.Ped.Position.DistanceTo(Me.Position) > 40f) g.Ped.Position = Me.Position.Around(4f);
		}
		foreach (GuardCar c in cars) c.Task = 0;
		HoldPosition = false;
		return L("Охрана собрана", "Guards regrouped");
	}

	public string ConvoyOut()
	{
		GuardsOut = !GuardsOut;
		foreach (GuardCar c in cars) c.Task = 0;
		if (!GuardsOut)
		{
			foreach (Guard g in guards.Where(x => Ok(x.Ped) && x.CarRole)) g.Ped.Task.ClearAll();
			return L("Охрана колонны садится в машины", "Convoy guards mount up");
		}
		int n = 0;
		foreach (Guard g in guards.Where(x => Ok(x.Ped) && x.CarRole && x.Ped.IsInVehicle()))
		{
			if (g.Ped.CurrentVehicle.Driver == g.Ped) continue;
			g.Ped.Task.LeaveVehicle();
			n++;
		}
		return L($"Охрана колонны вышла ({n}) и стоит в оцеплении, пока не отмените", $"Convoy guards out ({n})");
	}

	public string ToggleConvoyHalt()
	{
		ConvoyHalt = !ConvoyHalt;
		foreach (GuardCar c in cars) c.Task = 0;
		return ConvoyHalt ? L("Колонна стоит, пока не отмените", "Convoy halted") : L("Колонна снова едет за вами", "Convoy moves again");
	}

	public string ToggleAttackAll()
	{
		AttackAll = !AttackAll;
		if (!AttackAll) foreach (Guard g in guards.Where(x => Ok(x.Ped))) { g.Ped.Task.ClearAll(); ApplyRoe(g.Ped); }
		return AttackAll ? L("Охрана атакует всех врагов вокруг", "Guards attack all enemies") : L("Охрана снова только защищает", "Guards defend only");
	}

	private void AttackKey(Ped me)
	{
		bool down = Game.IsKeyPressed(Keys.C);
		bool just = down && !cWas;
		cWas = down;
		if (!just || Alive == 0) return;
		OutputArgument arg = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_ENTITY_PLAYER_IS_FREE_AIMING_AT, Game.Player, arg)) return;
		Entity e = Entity.FromHandle(arg.GetResult<int>());
		if (!(e is Ped target) || target == me || target.IsDead || guards.Any(g => g.Ped == target)) return;
		int n = 0;
		foreach (Guard g in guards)
		{
			if (!Ok(g.Ped) || (driveCar != null && g.Ped == driveCar.V.Driver)) continue;
			if (g.Ped.IsInVehicle() && g.Ped.CurrentVehicle.Driver == g.Ped) continue;
			g.Ped.Task.Combat(target);
			n++;
		}
		if (n > 0) GTA.UI.Screen.ShowSubtitle(L($"Охрана ({n}): уничтожить цель!", $"Guards ({n}): take the target!"), 2000);
	}

	private void ScanAggressive(Ped me)
	{
		foreach (Guard g in guards)
		{
			if (!Ok(g.Ped) || g.Ped.IsInCombat || g.Ped.IsInVehicle()) continue;
			Ped best = null;
			float bd = 60f;
			foreach (Ped x in World.GetNearbyPeds(g.Ped.Position, 60f))
			{
				if (!Ok(x) || x == me || x.RelationshipGroup == me.RelationshipGroup) continue;
				int rel = Function.Call<int>(Hash.GET_RELATIONSHIP_BETWEEN_PEDS, x, me);
				if (rel < 4 && !x.IsInCombatAgainst(me)) continue;
				float d = x.Position.DistanceTo(g.Ped.Position);
				if (d < bd) { bd = d; best = x; }
			}
			if (best != null) g.Ped.Task.Combat(best);
		}
	}

	private void BoardKey(Ped me)
	{
		bool fJust = Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, 23) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 23);
		if (me.IsInVehicle()) return;
		Vehicle near = cars.Where(c => Ok(c.V) && c.V.Position.DistanceTo(me.Position) < 6f).Select(c => c.V).FirstOrDefault();
		if (near == null) return;
		Vehicle closest = World.GetNearbyVehicles(me.Position, 6f).Where(v => v.Exists()).OrderBy(v => v.Position.DistanceTo(me.Position)).FirstOrDefault();
		if (closest != near) return;
		GssiHint.Frame(L("F — сесть пассажиром в машину колонны", "F — board the convoy car"));

		if (fJust || Function.Call<bool>(Hash.IS_CONTROL_PRESSED, 0, 23) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, 23)) Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 23, true);
		if (!fJust) return;
		float side = Vector3.Dot(me.Position - near.Position, near.RightVector);
		VehicleSeat[] order = side >= 0 ? new[] { VehicleSeat.RightRear, VehicleSeat.LeftRear, VehicleSeat.Passenger } : new[] { VehicleSeat.LeftRear, VehicleSeat.RightRear, VehicleSeat.Passenger };
		foreach (VehicleSeat s in order)
		{
			if ((int)s < near.PassengerCapacity && near.IsSeatFree(s))
			{
				Function.Call(Hash.TASK_ENTER_VEHICLE, me, near, -1, (int)s, 1f, 16, 0);
				return;
			}
		}

		Ped give = guards.Select(g => g.Ped).FirstOrDefault(p => Ok(p) && p.IsInVehicle(near) && near.Driver != p);
		if (give != null)
		{
			VehicleSeat seat = give.SeatIndex;
			give.Task.LeaveVehicle();
			Function.Call(Hash.TASK_ENTER_VEHICLE, me, near, 4000, (int)seat, 1f, 16, 0);
			return;
		}
		GTA.UI.Screen.ShowSubtitle(L("Нет свободного места", "No free seat"), 2500);
	}

	private bool KeyJust(Keys k)
	{
		bool down = Game.IsKeyPressed(k);
		keyWas.TryGetValue(k, out bool was);
		keyWas[k] = down;
		return down && !was;
	}

	private void PrimeKeys()
	{
		foreach (Keys k in new[] { Keys.V, Keys.NumPad8, Keys.NumPad2, Keys.NumPad4, Keys.NumPad6, Keys.NumPad5, Keys.E }) keyWas[k] = Game.IsKeyPressed(k);
		eWas = Game.IsKeyPressed(Keys.E);
	}

	private void ChauffeurKeys(Ped me)
	{
		bool shift = Game.IsKeyPressed(Keys.ShiftKey);
		bool v = KeyJust(Keys.V);
		bool n8 = KeyJust(Keys.NumPad8), n2 = KeyJust(Keys.NumPad2), n4 = KeyJust(Keys.NumPad4), n6 = KeyJust(Keys.NumPad6), n5 = KeyJust(Keys.NumPad5);
		bool e = KeyJust(Keys.E);
		if (shift && v)
		{
			string msg = chauffeur == null ? CallChauffeur(me) : DismissChauffeur(me, takeWheel: true);
			if (msg != null) GTA.UI.Screen.ShowSubtitle(msg, 3500);
			return;
		}
		if (chauffeur == null || !Ok(chauffeur) || !Ok(chCar) || !me.IsInVehicle(chCar) || chCar.Driver != chauffeur) return;
		if (e && !chRolling) { Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 51, true); GTA.UI.Screen.ShowSubtitle(StartRide(), 3000); return; }
		if (!shift) return;
		if (n8) GTA.UI.Screen.ShowSubtitle(StartRide(), 2500);
		else if (n2) { chRolling = false; Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, chauffeur, chCar, 6, 3000); GTA.UI.Screen.ShowSubtitle(L("~y~Шофёр: стоп", "~y~Driver: stop"), 2000); }
		else if (n4) { chSpeed = Math.Max(30, chSpeed - 10); chNext = 0; GTA.UI.Screen.ShowSubtitle(L($"Скорость: {chSpeed} км/ч", $"Speed: {chSpeed} km/h"), 1500); }
		else if (n6) { chSpeed = Math.Min(220, chSpeed + 10); chNext = 0; GTA.UI.Screen.ShowSubtitle(L($"Скорость: {chSpeed} км/ч", $"Speed: {chSpeed} km/h"), 1500); }
		else if (n5) { foreach (GuardCar c in cars) c.Task = 0; GTA.UI.Screen.ShowSubtitle(L("~y~Колонна: восстановить строй", "~y~Convoy: regroup"), 2000); }
	}

	private string CallChauffeur(Ped me)
	{
		if (!me.IsInVehicle()) return L("Сядьте за руль своей машины, потом Shift+V", "Get in your car first");
		Vehicle car = me.CurrentVehicle;
		if (car.Driver != me) return L("Вы не за рулём", "You are not driving");
		VehicleSeat back = VehicleSeat.None;
		foreach (VehicleSeat s2 in new[] { VehicleSeat.RightRear, VehicleSeat.LeftRear, VehicleSeat.Passenger })
			if ((int)s2 < car.PassengerCapacity && car.IsSeatFree(s2)) { back = s2; break; }
		if (back == VehicleSeat.None) return L("В машине нет свободного места для вас", "No free seat for you");

		Guard g = guards.Where(x => Ok(x.Ped) && !x.CarRole && !x.Ped.IsInCombat).OrderBy(x => x.Ped.Position.DistanceTo(car.Position)).FirstOrDefault();
		Ped ch;
		if (g != null) { ch = g.Ped; chSpawned = false; LeaveGroup(ch); }
		else
		{
			Vector3 at = car.Position + car.RightVector * -2.5f;
			ch = Spawn.Ped(ModelCatalog.ToModel("s_m_m_highsec_01"), at, car.Heading, "chauffeur");
			if (ch == null) return L("Шофёр не пришёл", "No driver available");
			Setup(ch);
			chSpawned = true;
		}

		Function.Call(Hash.SET_PED_INTO_VEHICLE, me, car, (int)back);
		if (ch.IsInVehicle(car)) Function.Call(Hash.SET_PED_INTO_VEHICLE, ch, car, -1);
		else if (ch.Position.DistanceTo(car.Position) > 25f) Function.Call(Hash.SET_PED_INTO_VEHICLE, ch, car, -1);
		else ch.Task.EnterVehicle(car, VehicleSeat.Driver, 10000, 2f);
		ch.BlockPermanentEvents = true;
		Function.Call(Hash.SET_PED_KEEP_TASK, ch, true);
		chauffeur = ch;
		chCar = car;
		chRolling = false;
		chSpeed = Math.Min(S.MaxSpeed, 90);
		return L("Шофёр садится за руль. E — ехать к метке", "Driver takes the wheel. E — go to the waypoint");
	}

	private string DismissChauffeur(Ped me, bool takeWheel)
	{
		Ped ch = chauffeur;
		Vehicle car = chCar;
		chauffeur = null;
		chCar = null;
		chRolling = false;
		if (ch != null && ch.Exists())
		{
			ch.BlockPermanentEvents = false;
			if (!chSpawned) ApplyRoe(ch);
		}
		if (takeWheel && Ok(car) && me.IsInVehicle(car))
		{
			if (ch != null && ch.Exists() && ch.IsInVehicle(car))
			{
				VehicleSeat mySeat = me.SeatIndex;
				Function.Call(Hash.SET_PED_INTO_VEHICLE, ch, car, (int)mySeat);
			}
			Function.Call(Hash.SET_PED_INTO_VEHICLE, me, car, -1);
			ReleaseSpawnedChauffeur(ch);
			return L("Вы снова за рулём", "You are driving again");
		}
		ReleaseSpawnedChauffeur(ch);
		return L("Шофёр отпущен", "Driver dismissed");
	}

	private void ReleaseSpawnedChauffeur(Ped ch)
	{
		if (!chSpawned || ch == null || !ch.Exists()) return;
		if (ch.IsInVehicle()) Function.Call(Hash.TASK_LEAVE_VEHICLE, ch, ch.CurrentVehicle, 16);
		ch.MarkAsNoLongerNeeded();
	}

	private string StartRide()
	{
		if (!Function.Call<bool>(Hash.IS_WAYPOINT_ACTIVE)) return L("~r~Поставьте метку на карте", "~r~Set a waypoint");
		chDest = World.WaypointPosition;
		chRolling = true;
		chNext = 0;
		return L("~g~Едем к метке", "~g~Driving to the waypoint");
	}

	private void ChauffeurTick(Ped me)
	{
		if (chauffeur == null) return;
		if (!Ok(chauffeur) || !Ok(chCar))
		{
			chauffeur = null; chCar = null; chRolling = false;
			GTA.UI.Screen.ShowSubtitle(L("~r~Шофёра больше нет", "~r~Driver lost"), 3000);
			return;
		}
		bool inCar = me.IsInVehicle(chCar);
		if (!inCar)
		{

			if (chRolling)
			{
				chRolling = false;
				Function.Call(Hash.CLEAR_PED_TASKS, chauffeur);
				Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, chauffeur, chCar, 1, 4000);
			}
			return;
		}
		if (chCar.Driver != chauffeur) return;

		if (!chRolling) return;
		if (chauffeur.Position.DistanceTo(chDest) < 15f)
		{
			chRolling = false;
			Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, chauffeur, chCar, 6, 4000);
			GTA.UI.Screen.ShowSubtitle(L("~g~Приехали", "~g~Arrived"), 3000);
			return;
		}
		int now = Game.GameTime;
		if (now < chNext) return;
		chNext = now + 5000;
		Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE, chauffeur, chCar, chDest.X, chDest.Y, chDest.Z, chSpeed / 3.6f, StyleCode[Clamp(S.DriveStyle, 0, 2)], 10f);
		Function.Call(Hash.SET_DRIVER_ABILITY, chauffeur, 1f);
	}

	public string DriveToWaypoint()
	{
		if (!Function.Call<bool>(Hash.IS_WAYPOINT_ACTIVE)) return L("Сначала поставьте метку на карте", "Set a waypoint first");
		Ped me = Me;
		GuardCar c = me.IsInVehicle() ? cars.FirstOrDefault(x => x.V == me.CurrentVehicle) : null;
		if (c == null) return L("Сядьте пассажиром в машину колонны (F рядом с ней)", "Sit in a convoy car as a passenger");
		if (c.V.Driver == me) return L("Вы за рулём — выйдите и нажмите F у машины", "You are driving");
		Ped d = c.V.Driver;
		if (d == null || !d.Exists() || !guards.Any(g => g.Ped == d))
		{
			Guard g = guards.FirstOrDefault(x => Ok(x.Ped) && x.Ped.IsInVehicle(c.V)) ?? guards.FirstOrDefault(x => Ok(x.Ped));
			if (g == null) return L("Нет охранника за руль", "No guard to drive");
			g.Car = c.V;
			if (g.Ped.IsInVehicle(c.V)) g.Ped.SetIntoVehicle(c.V, VehicleSeat.Driver);
			else g.Ped.Task.EnterVehicle(c.V, VehicleSeat.Driver, -1, 2f);
		}
		driveCar = c;
		driveTo = World.WaypointPosition;
		driveMode = 0;
		driveNext = 0;
		return L("Водитель везёт вас к метке, колонна сопровождает", "Driving to the waypoint");
	}

	public void SetDriveMode(int m) { driveMode = m; driveNext = 0; }

	public string CancelDrive()
	{
		if (driveCar == null) return L("Поездки нет", "No ride");
		driveCar.Task = 0;
		driveCar = null;
		return L("Поездка отменена", "Ride cancelled");
	}

	private void DriveTick()
	{
		if (!Ok(driveCar.V)) { driveCar = null; return; }
		Ped d = driveCar.V.Driver;
		if (d == null || !d.Exists() || d.IsDead) return;
		if (!Me.IsInVehicle(driveCar.V))
		{
			Function.Call(Hash.CLEAR_PED_TASKS, d);
			Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, d, driveCar.V, 1, 4000);
			driveCar.Task = 3;
			driveCar = null;
			return;
		}
		if (d.Position.DistanceTo(driveTo) < 15f)
		{
			Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, d, driveCar.V, 6, 3000);
			GTA.UI.Screen.ShowSubtitle(L("Приехали", "Arrived"), 3000);
			driveCar.Task = 3;
			driveCar = null;
			return;
		}
		int now = Game.GameTime;
		if (now < driveNext) return;
		driveNext = now + 5000;
		if (driveMode == 2) { Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, d, driveCar.V, 6, 6000); return; }
		float speed = driveMode == 1 ? S.MaxSpeed / 3.6f : Math.Min(S.MaxSpeed / 3.6f, 22f);
		int style = driveMode == 1 ? StyleCode[2] : StyleCode[Clamp(S.DriveStyle, 0, 1)];
		Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE, d, driveCar.V, driveTo.X, driveTo.Y, driveTo.Z, speed, style, 10f);
	}

	public string Bribe()
	{
		int stars = Game.Player.Wanted.WantedLevel;
		if (stars == 0) return L("Вас не ищут", "You are not wanted");
		int price = !S.Paid ? 0 : stars <= 2 ? 500 : stars == 3 ? 2500 : 10000;
		if (Wallet.Money < price) return L($"Нужно ${price}", $"Need ${price}");
		Wallet.Money -= price;
		Function.Call(Hash.CLEAR_PLAYER_WANTED_LEVEL, Game.Player);
		return L($"Полиция подкуплена за ${price}", $"Police bribed for ${price}");
	}

	public string Immunize()
	{
		if (ImmunityLeft > 0) return L($"Неприкосновенность уже есть: {ImmunityLeft} сек", $"Immunity active: {ImmunityLeft}s");
		int price = S.Paid ? 15000 : 0;
		if (Wallet.Money < price) return L($"Нужно ${price}", $"Need ${price}");
		Wallet.Money -= price;
		immunityUntil = Game.GameTime + 5 * 60 * 1000;
		Function.Call(Hash.CLEAR_PLAYER_WANTED_LEVEL, Game.Player);
		return L("Неприкосновенность на 5 минут: полиция вас не ищет", "Immunity for 5 minutes");
	}

	private void Immunity()
	{
		if (immunityUntil == 0) return;
		if (Game.GameTime >= immunityUntil)
		{
			immunityUntil = 0;
			Toast.Show(L("Охрана", "Guards"), L("Неприкосновенность закончилась", "Immunity expired"), Theme.Accent);
			return;
		}
		if (Game.Player.Wanted.WantedLevel > 0)
		{
			Game.Player.Wanted.SetWantedLevel(0, false);
			Game.Player.Wanted.ApplyWantedLevelChangeNow(false);
		}
	}

	public int MedicPrice()
	{
		if (!S.Paid) return 0;
		int cost = 2500 + Missing(Me) * 5;
		foreach (Guard g in guards) if (Ok(g.Ped)) cost += Missing(g.Ped) * 5;
		return cost;
	}

	private static int Missing(Ped p) => p.MaxHealth > 0 ? Math.Max(0, p.MaxHealth - p.Health) * 100 / p.MaxHealth : 0;

	public string CallMedic()
	{
		if (medicCar != null) return L("Медики уже едут", "Medics are on the way");
		if (Wallet.Money < (S.Paid ? 2500 : 0)) return L("Нужно от $2500", "Need at least $2500");
		Ped me = Me;
		double a = rnd.NextDouble() * Math.PI * 2;
		Vector3 pos = World.GetNextPositionOnStreet(me.Position + new Vector3((float)Math.Cos(a) * 100f, (float)Math.Sin(a) * 100f, 0f));
		Vehicle v = Spawn.Vehicle(ModelCatalog.ToModel("ambulance"), pos, 0f, "medic car") ?? Spawn.Vehicle(ModelCatalog.ToModel("landstalker2"), pos, 0f, "medic car");
		if (v == null) return L("Медики не смогли выехать", "Medics could not deploy");
		v.IsPersistent = true;
		v.IsInvincible = true;
		Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v);
		Ped m = Spawn.PedOnSeat(v, VehicleSeat.Driver, ModelCatalog.ToModel("s_m_m_paramedic_01"), "medic");
		if (m == null) { v.Delete(); return L("Медики не смогли выехать", "Medics could not deploy"); }
		m.BlockPermanentEvents = true;
		Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, m, true);
		Function.Call(Hash.SET_PED_KEEP_TASK, m, true);
		medicCar = v;
		medic = m;
		medicParked = false;
		medicSlow = 0;
		medicNext = 0;
		medicStart = Game.GameTime;
		medicBlip = v.AddBlip();
		medicBlip.Color = BlipColor.Green;
		medicBlip.Name = L("Медики", "Medics");
		return L("Медики едут. Подойдите к задней двери машины и нажмите E", "Medics en route. Press E at the back of the car");
	}

	private void Medic(Ped me)
	{
		if (medicCar == null) return;
		if (!Ok(medicCar) || medic == null || !medic.Exists()) { EndMedic(); return; }
		bool ePressed = Game.IsKeyPressed(Keys.E);
		bool eJust = ePressed && !eWas;
		eWas = ePressed;
		if (!medicParked)
		{
			int now = Game.GameTime;
			float dist = medicCar.Position.DistanceTo(me.Position);

			if (now - medicStart > 90000 || dist > 400f)
			{
				EndMedic();
				GTA.UI.Screen.ShowSubtitle(L("Медики не доехали. Вызовите снова", "Medics gave up. Call again"), 3000);
				return;
			}
			if (now >= medicNext)
			{
				Vector3 dir = medicCar.Position - me.Position;
				Vector3 to = dir.Length() > 0.1f ? me.Position + dir.Normalized * 13f : me.Position;
				Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE, medic, medicCar, to.X, to.Y, to.Z, dist > 40f ? 25f : 8f, 786475, 3f);
				medicNext = now + (dist > 40f ? 5000 : 2000);
			}
			medicSlow = dist < 14f && medicCar.Speed < 1.5f ? medicSlow + 1 : 0;
			if (medicSlow >= 45)
			{
				medicParked = true;
				medic.Task.ClearAll();
				Function.Call(Hash.SET_VEHICLE_DOOR_OPEN, medicCar, 5, false, false);
			}
			return;
		}
		Vector3 back = medicCar.Position - medicCar.ForwardVector * 4f;
		Function.Call(Hash.DRAW_MARKER, 1, back.X, back.Y, back.Z - 0.9f, 0f, 0f, 0f, 0f, 0f, 0f, 2.5f, 2.5f, 1f, 0, 200, 80, 160, false, false, 2, false, null, null, false);
		if (me.Position.DistanceTo(back) < 2.5f && !me.IsInVehicle())
		{
			int price = MedicPrice();
			GssiHint.Frame(L($"E — лечение для вас и охраны (${price})", $"E — treatment (${price})"));
			if (eJust)
			{
				if (Wallet.Money < price) { GTA.UI.Screen.ShowSubtitle(L($"Нужно ${price}", $"Need ${price}"), 3000); return; }
				Wallet.Money -= price;
				me.Health = me.MaxHealth;
				int n = 0;
				foreach (Guard g in guards) if (Ok(g.Ped)) { g.Ped.Health = g.Ped.MaxHealth; if (S.Armor) g.Ped.Armor = 100; n++; }
				foreach (GuardCar c in cars) if (Ok(c.V)) c.V.Repair();
				GTA.UI.Screen.ShowSubtitle(L($"Вылечены вы и охрана ({n}), машины починены. ${price}", $"Healed ({n}). ${price}"), 4000);
				EndMedic();
			}
		}
	}

	private void EndMedic()
	{
		if (medicBlip != null && medicBlip.Exists()) medicBlip.Delete();
		if (medicCar != null && medicCar.Exists())
		{
			Function.Call(Hash.SET_VEHICLE_DOOR_SHUT, medicCar, 5, false);
			if (medic != null && medic.Exists()) Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, medic, medicCar, 15f, 786468);
			medicCar.MarkAsNoLongerNeeded();
		}
		if (medic != null && medic.Exists()) medic.MarkAsNoLongerNeeded();
		medicCar = null;
		medic = null;
		medicBlip = null;
	}

	public List<(string name, int hp, string state)> Roster()
	{
		var list = new List<(string, int, string)>();
		int f = 0, c = 0;
		foreach (Guard g in guards)
		{
			if (!Ok(g.Ped)) continue;
			int hp = Math.Min(100, g.Ped.Health * 100 / Math.Max(1, g.Ped.MaxHealth));
			string st = g.Ped.IsInCombat ? L("В бою", "Fighting")
				: g.Ped.IsInVehicle() ? (g.Ped.CurrentVehicle.Driver == g.Ped ? L("За рулём", "Driving") : L("В машине", "In car"))
				: g.CarRole ? L("Оцепление", "Perimeter")
				: L("Рядом с вами", "Near you");
			string name = g.CarRole ? L("Колонна ", "Convoy ") + (++c) : L("Личный ", "Personal ") + (++f);
			list.Add((name, hp, st));
		}
		return list;
	}

	public void Shutdown()
	{
		if (chauffeur != null) DismissChauffeur(Game.Player.Character, takeWheel: true);
		RemoveVip(delete: false);
		foreach (Guard g in guards.ToList()) RemoveGuard(g, delete: false);
		foreach (GuardCar c in cars.ToList()) RemoveCar(c, delete: false);
		EndMedic();
	}
}
