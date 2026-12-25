using System;
using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class NightclubMission
{
	internal const int SellBonus = 10000;

	private static readonly string[] CallRoot = new string[20]
	{
		"BATFM_SESDO", "BATFM_SEMDO", "BATFM_SEHDO", "BATFM_SERBO", "BATFM_SEPBO", "BATFM_SESDO", "BATFM_SEOO", "BATFM_SENSO", "BATFM_SEFHO", "BATFM_SEFBO",
		"BATFM_MMSRO", "BATFM_MMSSO", "BATFM_MMMO", "BATFM_MMFPO", "BATFM_MMFPO", "BATFM_PROC1", "BATFM_MMRSO", "BATFM_MMFPO", "BATFM_MMFPO", "BATFM_MMFPO"
	};

	private readonly McMissionKit kit = new McMissionKit();

	private readonly Random rng = new Random();

	private readonly List<Blip> blips = new List<Blip>();

	private readonly List<Ped> friends = new List<Ped>();

	private ClubMissionData.Entry e;

	internal Vehicle Car;

	private Vehicle extra;

	private Ped special;

	private bool[] done = new bool[0];

	private bool spawned;

	private bool wave;

	private bool hooked;

	private bool revealed;

	private bool failed;

	private int stage;

	private int timer;

	private int deadDevelopers;

	private Vector3 backup;

	private Vector3 area;

	private string failText;

	private readonly FmContentRun fmRun = new FmContentRun();

	private bool fmBack;

	internal int Variant { get; private set; }

	internal string FailText => failText;

	internal bool ManagesVehicle(Vehicle v)
	{
		return v != null && (v == Car || v == extra || kit.Vehicles.Contains(v) || fmRun.ManagesVehicle(v));
	}

	private static string L(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private static void Objective(string label, string fallback)
	{
		Screen.ShowSubtitle(L(label, fallback), 1100);
	}

	internal static int PickVariant(Random r, bool sale)
	{
		if (sale)
		{
			return 6 + r.Next(10);
		}
		int num = 16 + r.Next(11);
		return num switch
		{
			25 => FmContentRun.Has("Sum2_Drug_Problem_1") ? 30 : (16 + r.Next(9)),
			26 => FmContentRun.Has("Sum2_Paparazzi_1") ? 31 : (16 + r.Next(9)),
			_ => num,
		};
	}

	internal static string SaleVehicle(int crates, int capacity)
	{
		if ((double)crates > Math.Round((double)capacity * 0.5))
		{
			return "pounder2";
		}
		if ((double)crates > Math.Round((double)capacity * 0.25))
		{
			return "mule4";
		}
		return "speedo4";
	}

	internal bool Setup(int variant, int seed, Vector3 clubDoor, Vector3 carSpawn, float carHeading, string saleVehicle)
	{
		Variant = variant;
		if (variant >= 30)
		{
			Random random = new Random(seed);
			string file = ((variant == 30) ? "Sum2_Drug_Problem_" : "Sum2_Paparazzi_") + (1 + random.Next(3));
			object obj = FmContentRun.Load(file);
			string text = ((variant == 30) ? "Дилеры торгуют у клуба. Разберитесь с ними." : "Папарацци снял гостей клуба. Заберите камеру.");
			if (obj == null || !fmRun.Setup(obj, (variant == 30) ? "Дилеры" : "Камера", text, "~INPUT_CONTEXT~ Забрать камеру"))
			{
				return false;
			}
			McMissionKit.Lester("Тони", text);
			return true;
		}
		if (!ClubMissionData.ByVariant.TryGetValue(variant, out var value) || value.Length == 0)
		{
			return false;
		}
		Random random2 = new Random(seed);
		e = value[random2.Next(value.Length)];
		done = new bool[e.Drops.Length];
		string text2 = ((variant <= 15) ? saleVehicle : e.PlayerVehicle);
		Model model = new Model(text2);
		bool flag = model.IsHelicopter || model.IsPlane || text2 == "blimp3";
		if (variant == 12)
		{
			ClubMissionData.Veh veh = ((e.Vehicles.Length > 0) ? e.Vehicles[0] : null);
			if (veh == null)
			{
				return false;
			}
			extra = kit.Car(veh.Model, veh.Pos, veh.Heading, persistent: true);
			Car = kit.Car(saleVehicle, McMissionKit.Street(veh.Pos + new Vector3(18f, 0f, 0f)), veh.Heading, persistent: true);
			if (extra != null)
			{
				kit.Vehicles.Remove(extra);
				Blip blip = extra.AddBlip();
				blip.Sprite = BlipSprite.Cargobob;
				blip.Color = BlipColor.Blue;
				blip.Name = L("MBB_CBOB", "Cargobob");
				blips.Add(blip);
			}
		}
		else if (flag)
		{
			Vector3 at = SpawnSpots.Heli(clubDoor);
			Car = kit.Car(text2, at, carHeading, persistent: true);
		}
		else
		{
			float heading;
			Vector3 at = SpawnSpots.Car(carSpawn, out heading);
			Car = kit.Car(text2, at, heading, persistent: true);
		}
		if (Car == null)
		{
			return false;
		}
		kit.Vehicles.Remove(Car);
		Blip blip2 = Car.AddBlip();
		blip2.Color = BlipColor.Blue;
		blip2.Name = L("MBSOT_COL", "Транспорт");
		blips.Add(blip2);
		if (variant == 11)
		{
			ClubMissionData.Entry entry = value[(Array.IndexOf(value, e) + 1) % value.Length];
			backup = ((entry.Drops.Length > 0) ? entry.Drops[0] : Vector3.Zero);
		}
		if (variant == 15 && e.Drops.Length > 0)
		{
			double num = random2.NextDouble() * Math.PI * 2.0;
			area = e.Drops[0] + new Vector3((float)Math.Cos(num) * 70f, (float)Math.Sin(num) * 70f, 0f);
		}
		if (variant == 18 || variant == 22 || variant == 17 || variant == 23 || variant == 20)
		{
			SpawnTable();
		}
		string text3 = CallRoot[variant - 6];
		int num2 = ((variant == 19 || variant == 23) ? 1 : 2);
		if (num2 > 1)
		{
			text3 += 1 + random2.Next(num2);
		}
		McCalls.QueueCall((variant == 19 || variant == 23) ? "LAZLOW" : "BTL_TONY", (variant == 19 || variant == 23) ? "LAZFMAU" : "BATFMAU", 6, text3, 1500);
		GssiLog.Write("club mission: variant " + variant + " location " + e.Location + " vehicle " + text2 + " call " + text3);
		return true;
	}

	private void SpawnTable()
	{
		if (spawned)
		{
			return;
		}
		spawned = true;
		List<Vehicle> list = new List<Vehicle>();
		ClubMissionData.Veh[] vehicles = e.Vehicles;
		foreach (ClubMissionData.Veh veh in vehicles)
		{
			if (veh.Pos == Vector3.Zero)
			{
				list.Add(null);
				continue;
			}
			Vehicle vehicle = kit.Car(veh.Model, veh.Pos, veh.Heading, persistent: true);
			list.Add(vehicle);
			if (vehicle != null && (Variant == 18 || Variant == 22))
			{
				Blip blip = vehicle.AddBlip();
				blip.Color = BlipColor.Red;
				blip.Name = ((Variant == 18) ? "Машина застройщика" : "Грузовик соперников");
				blips.Add(blip);
			}
		}
		int num = 0;
		for (int j = 0; j < e.Peds.Length; j++)
		{
			ClubMissionData.Ped ped = e.Peds[j];
			bool flag = Hostile(j);
			Vehicle vehicle2 = null;
			if (ped.InVehicle || ped.Pos == Vector3.Zero)
			{
				foreach (Vehicle item in list)
				{
					if (item != null && item.Exists() && item.IsSeatFree(VehicleSeat.Driver))
					{
						vehicle2 = item;
						break;
					}
				}
				if (vehicle2 == null)
				{
					foreach (Vehicle item2 in list)
					{
						if (item2 != null && item2.Exists() && item2.IsSeatFree(VehicleSeat.Passenger))
						{
							vehicle2 = item2;
							break;
						}
					}
				}
				if (vehicle2 == null && ped.Pos == Vector3.Zero)
				{
					continue;
				}
			}
			Model model = new Model(ped.Model);
			if (!model.IsInCdImage || !model.Request(3000))
			{
				continue;
			}
			Ped ped2 = ((vehicle2 != null) ? vehicle2.CreatePedOnSeat(vehicle2.IsSeatFree(VehicleSeat.Driver) ? VehicleSeat.Driver : VehicleSeat.Any, model) : World.CreatePed(model, ped.Pos, ped.Heading));
			model.MarkAsNoLongerNeeded();
			if (ped2 == null)
			{
				continue;
			}
			ped2.IsPersistent = true;
			if (flag)
			{
				WeaponHash weaponHash = ((ped.Weapon != null) ? ((WeaponHash)Game.GenerateHash(ped.Weapon)) : WeaponHash.MicroSMG);
				kit.Arm(ped2, (weaponHash == (WeaponHash)Game.GenerateHash("WEAPON_UNARMED")) ? WeaponHash.Pistol : weaponHash, blip: true);
				if (vehicle2 != null && ped2.SeatIndex == VehicleSeat.Driver && Variant == 22)
				{
					ped2.Task.CruiseWithVehicle(vehicle2, 18f);
				}
			}
			else
			{
				ped2.BlockPermanentEvents = true;
				friends.Add(ped2);
				if (Variant == 18)
				{
					Function.Call(Hash.TASK_WANDER_STANDARD, ped2.Handle, 10f, 10);
				}
			}
			num++;
		}
		ClubMissionData.Prop[] props = e.Props;
		foreach (ClubMissionData.Prop prop in props)
		{
			Prop prop2 = kit.Item(prop.Model, prop.Pos);
			if (prop2 != null)
			{
				prop2.Heading = prop.Heading;
				prop2.IsPositionFrozen = true;
			}
		}
	}

	private bool Hostile(int i)
	{
		return Variant switch
		{
			10 => i >= 3,
			15 => false,
			18 => false,
			19 => false,
			20 => false,
			14 => false,
			23 => i > 0,
			_ => true,
		};
	}

	internal int Tick(Ped me, Vector3 club, out long bonus)
	{
		bonus = 0L;
		if (Variant >= 30)
		{
			if (!fmBack)
			{
				int num = fmRun.Tick(me);
				if (num < 0)
				{
					failText = fmRun.FailText;
					return -1;
				}
				if (num == 0)
				{
					return 0;
				}
				if (Variant == 30)
				{
					return 1;
				}
				fmBack = true;
				Goal(club, "Клуб");
			}
			Vector3 vector = (me.IsInVehicle() ? me.CurrentVehicle.Position : me.Position);
			Screen.ShowSubtitle("Вернитесь в клуб.", 1100);
			if (vector.DistanceTo(club) > 10f)
			{
				return 0;
			}
			if (Game.Player.WantedLevel > 0)
			{
				GssiHint.Frame("Сначала оторвитесь от полиции.");
				return 0;
			}
			return 1;
		}
		if (Car == null || !Car.Exists() || Car.IsDead)
		{
			failText = L("MBS_BM_SUB_F", "Транспорт уничтожен");
			return -1;
		}
		switch (Variant)
		{
		case 6:
		case 7:
		case 8:
		case 13:
			return Drops(me, out bonus);
		case 9:
			return Ambush(me, out bonus);
		case 10:
			return Associate(me, out bonus);
		case 11:
			return Sting(me);
		case 12:
			return Cargobob(me);
		case 14:
			return Follow(me);
		case 15:
			return FindBuyer(me);
		case 16:
		case 17:
			return ToClub(me, club, (Variant == 17) ? 1 : 0);
		case 18:
			return Smash(me);
		case 19:
		case 20:
		case 23:
			return Passenger(me, club);
		case 21:
		case 24:
			return Air(me);
		case 22:
			return Trucks(me);
		default:
			return 1;
		}
	}

	private bool InCar(Ped me)
	{
		return me.IsInVehicle(Car);
	}

	private void Goal(Vector3 at, string name)
	{
		Blip[] array = blips.ToArray();
		foreach (Blip blip in array)
		{
			if (blip != null && blip.Exists() && blip.Name == "drop")
			{
				blip.Delete();
				blips.Remove(blip);
			}
		}
		Blip blip2 = BlipReg.Make(at);
		blip2.Color = BlipColor.Yellow;
		blip2.ShowRoute = true;
		blip2.Name = "drop";
		Function.Call(Hash.BEGIN_TEXT_COMMAND_SET_BLIP_NAME, "STRING");
		Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, name);
		Function.Call(Hash.END_TEXT_COMMAND_SET_BLIP_NAME, blip2.Handle);
		blips.Add(blip2);
	}

	private void ClearGoal()
	{
		Blip[] array = blips.ToArray();
		foreach (Blip blip in array)
		{
			if (blip != null && blip.Exists() && blip.Name == "drop")
			{
				blip.Delete();
				blips.Remove(blip);
			}
		}
	}

	private bool AtDrop(Ped me, out int which)
	{
		which = -1;
		float num = float.MaxValue;
		for (int i = 0; i < done.Length; i++)
		{
			if (!done[i])
			{
				float num2 = Car.Position.DistanceTo(e.Drops[i]);
				if (num2 < num)
				{
					num = num2;
					which = i;
				}
			}
		}
		if (which < 0)
		{
			return false;
		}
		Vector3 vector = e.Drops[which];
		if (num < 80f)
		{
			World.DrawMarker(MarkerType.Cylinder, vector - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(5f, 5f, 1.5f), Color.FromArgb(120, 240, 200, 60));
		}
		return num < 6f && Car.Speed < 2f && InCar(me);
	}

	private int Remaining()
	{
		int num = 0;
		bool[] array = done;
		for (int i = 0; i < array.Length; i++)
		{
			if (!array[i])
			{
				num++;
			}
		}
		return num;
	}

	private void RefreshDropBlips()
	{
		ClearGoal();
		for (int i = 0; i < done.Length; i++)
		{
			if (!done[i])
			{
				Goal(e.Drops[i], L("BB_DROP", "Точка сдачи"));
			}
		}
	}

	private int Drops(Ped me, out long bonus)
	{
		bonus = 0L;
		if (!InCar(me))
		{
			ClearGoal();
			Objective("MBSOT_COL", "Сядьте в транспорт с товаром.");
			return 0;
		}
		if (stage == 0)
		{
			RefreshDropBlips();
			stage = 1;
		}
		Objective((done.Length > 1) ? "MBSOT_DELIV2" : "MBSOT_DELIV", "Доставьте товар на точку сдачи.");
		if (!AtDrop(me, out var which))
		{
			return 0;
		}
		if (Game.Player.WantedLevel > 0)
		{
			GssiHint.Frame("Сначала оторвитесь от полиции.");
			return 0;
		}
		done[which] = true;
		RefreshDropBlips();
		if (Remaining() > 0)
		{
			Notification.PostTicker(L("MBS_BM_SUB_PP", "Сдано") + " " + (done.Length - Remaining()) + "/" + done.Length, isImportant: true);
			return 0;
		}
		if (Variant == 13 && !Car.IsDamaged)
		{
			bonus = 10000L;
			Notification.PostTicker(L("MBS_TK_BON", "Бонус").Replace("~1~", 10000.ToString("N0")), isImportant: true);
		}
		return 1;
	}

	private int Ambush(Ped me, out long bonus)
	{
		bonus = 0L;
		if (e.Peds.Length > 0 && !spawned && me.Position.DistanceTo(e.Peds[0].Pos) < 250f)
		{
			SpawnTable();
			Notification.PostTicker(L("MBSOT_ELIM5", "Уничтожьте врагов на точке."), isImportant: true);
		}
		if (spawned && kit.AliveEnemies() > 0)
		{
			int num = Nearest(e.Peds[0].Pos);
			if (num >= 0 && Car.Position.DistanceTo(e.Drops[num]) < 6f)
			{
				GssiHint.Frame("Сначала уничтожьте врагов.");
				return 0;
			}
		}
		return Drops(me, out bonus);
	}

	private int Nearest(Vector3 p)
	{
		int result = -1;
		float num = float.MaxValue;
		for (int i = 0; i < e.Drops.Length; i++)
		{
			float num2 = p.DistanceTo(e.Drops[i]);
			if (num2 < num)
			{
				num = num2;
				result = i;
			}
		}
		return result;
	}

	private int Associate(Ped me, out long bonus)
	{
		bonus = 0L;
		if (e.Peds.Length > 0 && !spawned && me.Position.DistanceTo(e.Peds[0].Pos) < 200f)
		{
			SpawnTable();
			if (friends.Count > 0)
			{
				special = friends[0];
				Blip blip = special.AddBlip();
				blip.Color = BlipColor.Blue;
				blip.Name = L("MBB_BUYER3", "Помощница покупателя");
				blips.Add(blip);
			}
		}
		if (spawned && !wave && special != null && me.Position.DistanceTo(special.Position) < 60f)
		{
			wave = true;
			foreach (Ped friend in friends)
			{
				friend.RelationshipGroup = Game.Player.Character.RelationshipGroup;
				friend.Weapons.Give(WeaponHash.Pistol, 200, equipNow: true, isAmmoLoaded: true);
				friend.BlockPermanentEvents = false;
			}
			Notification.PostTicker(L("MBS_HLP_PBUYR", "Защитите помощницу покупателя."), isImportant: true);
		}
		if (special != null && special.Exists() && special.IsDead)
		{
			failText = "Помощница покупателя погибла";
			return -1;
		}
		if (wave && kit.AliveEnemies() > 0)
		{
			Screen.ShowSubtitle("Защитите помощницу покупателя: врагов " + kit.AliveEnemies(), 1100);
			int num = ((special != null) ? Nearest(special.Position) : (-1));
			if (num >= 0 && Car.Position.DistanceTo(e.Drops[num]) < 6f)
			{
				return 0;
			}
		}
		return Drops(me, out bonus);
	}

	private int Sting(Ped me)
	{
		if (!InCar(me))
		{
			ClearGoal();
			Objective("MBSOT_COL", "Сядьте в транспорт с товаром.");
			return 0;
		}
		Vector3 vector = ((stage < 2) ? e.Drops[0] : backup);
		if (stage == 0)
		{
			Goal(vector, L("BB_DROP", "Точка сдачи"));
			stage = 1;
		}
		if (stage == 1 && Car.Position.DistanceTo(vector) < 120f)
		{
			SpawnTable();
			Game.Player.WantedLevel = 3;
			stage = 2;
			Goal(backup, L("BB_DROP1", "Запасная точка"));
			McMissionKit.Lester("Тони", L("MBS_HLP_COP", "Покупатель — переодетый коп! Уходи от полиции и вези товар на запасную точку."));
			return 0;
		}
		Objective((stage < 2) ? "MBSOT_D2" : "MBSOT_D5", (stage < 2) ? "Доставьте товар покупателю." : "Доставьте товар на запасную точку.");
		if (stage == 2 && Car.Position.DistanceTo(backup) < 6f && Car.Speed < 2f)
		{
			if (Game.Player.WantedLevel > 0)
			{
				GssiHint.Frame("Сначала оторвитесь от полиции.");
				return 0;
			}
			return 1;
		}
		return 0;
	}

	private int Cargobob(Ped me)
	{
		if (extra == null || !extra.Exists() || extra.IsDead)
		{
			failText = "Cargobob уничтожен";
			return -1;
		}
		Vector3 vector = ((e.Drops.Length > 0) ? e.Drops[0] : Vector3.Zero);
		if (!me.IsInVehicle(extra))
		{
			Objective("MBSOT_COLBOB", "Сядьте в Cargobob.");
			return 0;
		}
		if (!Function.Call<bool>(Hash.DOES_CARGOBOB_HAVE_PICK_UP_ROPE, extra.Handle))
		{
			extra.DropCargobobHook(CargobobHook.Hook);
		}
		hooked = Function.Call<bool>(Hash.IS_VEHICLE_ATTACHED_TO_CARGOBOB, extra.Handle, Car.Handle);
		if (!hooked)
		{
			Objective("MBSOT_COL2", "Подцепите транспорт с товаром.");
			if (extra.Position.DistanceTo(Car.Position) < 9f && extra.HeightAboveGround > 3f)
			{
				Function.Call(Hash.ATTACH_VEHICLE_TO_CARGOBOB, extra.Handle, Car.Handle, -2, 0f, 0f, 0f);
			}
			return 0;
		}
		if (stage == 0)
		{
			Goal(vector, L("BB_DROP", "Точка сдачи"));
			stage = 1;
		}
		if (!spawned && extra.Position.DistanceTo(vector) < 300f)
		{
			SpawnTable();
		}
		Objective("MBSOT_DELIV", "Доставьте товар на точку сдачи.");
		if (Car.Position.DistanceTo(vector) < 15f)
		{
			GssiHint.Frame(L("MBS_HLP_CBOBD", "~INPUT_CONTEXT~ — отцепить транспорт."));
			if (Game.IsControlJustPressed(Control.Context))
			{
				Function.Call(Hash.DETACH_VEHICLE_FROM_ANY_CARGOBOB, Car.Handle);
				return 1;
			}
		}
		return 0;
	}

	private int Follow(Ped me)
	{
		Vector3 vector = ((e.Drops.Length > 0) ? e.Drops[0] : Vector3.Zero);
		if (!InCar(me))
		{
			Objective("MBSOT_COL", "Сядьте в транспорт с товаром.");
			return 0;
		}
		if (!spawned)
		{
			spawned = true;
			ClubMissionData.Veh veh = ((e.Vehicles.Length > 0) ? e.Vehicles[0] : null);
			Vector3 vector2 = veh?.Pos ?? (Car.Position + new Vector3(0f, 0f, 60f));
			Vector3 vector3 = Car.Position + (vector - Car.Position) * 0.3f;
			extra = kit.Car((veh != null) ? veh.Model : "frogger", vector3 + new Vector3(0f, 0f, 70f), 0f, persistent: true);
			if (extra != null)
			{
				kit.Vehicles.Remove(extra);
				Model model = new Model((e.Peds.Length > 0) ? e.Peds[0].Model : "S_M_M_HighSec_02");
				if (model.Request(3000))
				{
					special = extra.CreatePedOnSeat(VehicleSeat.Driver, model);
					model.MarkAsNoLongerNeeded();
				}
				if (special != null)
				{
					special.IsPersistent = true;
					special.BlockPermanentEvents = true;
				}
				extra.IsEngineRunning = true;
				Function.Call(Hash.SET_HELI_BLADES_FULL_SPEED, extra.Handle);
				Blip blip = extra.AddBlip();
				blip.Sprite = BlipSprite.Helicopter;
				blip.Color = BlipColor.Green;
				blip.Name = L("MBB_BUYER", "Вертолёт");
				blips.Add(blip);
			}
			area = vector3;
			McMissionKit.Lester("Тони", L("MBS_HLP_ENTRY2", "Покупатель прислал вертолёт: следуй за ним до точки сдачи."));
		}
		if (extra == null || !extra.Exists() || special == null || !special.Exists())
		{
			revealed = true;
		}
		if (!revealed)
		{
			Objective("MBSOT_FOLLOW", "Следуйте за вертолётом.");
			if (stage == 0 && Car.Position.DistanceTo(extra.Position) < 160f)
			{
				stage = 1;
				Function.Call(Hash.TASK_HELI_MISSION, special.Handle, extra.Handle, 0, 0, vector.X, vector.Y, vector.Z + 40f, 4, 14f, 20f, -1f, 40, 30, -1f, 0);
			}
			if (stage == 1 && extra.Position.DistanceTo(vector) < 70f)
			{
				revealed = true;
				Goal(vector, L("BB_DROP", "Точка сдачи"));
			}
			return 0;
		}
		if (stage < 2)
		{
			stage = 2;
			Goal(vector, L("BB_DROP", "Точка сдачи"));
		}
		Objective("MBSOT_DELIV", "Доставьте товар на точку сдачи.");
		if (vector != Vector3.Zero && Car.Position.DistanceTo(vector) < 80f)
		{
			World.DrawMarker(MarkerType.Cylinder, vector - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(5f, 5f, 1.5f), Color.FromArgb(120, 240, 200, 60));
		}
		return (Car.Position.DistanceTo(vector) < 6f && Car.Speed < 2f) ? 1 : 0;
	}

	private int FindBuyer(Ped me)
	{
		Vector3 vector = ((e.Drops.Length > 0) ? e.Drops[0] : Vector3.Zero);
		if (!InCar(me))
		{
			Objective("MBSOT_COL", "Сядьте в транспорт с товаром.");
			return 0;
		}
		if (stage == 0)
		{
			stage = 1;
			Blip blip = BlipReg.Make(area, 150f);
			blip.Color = BlipColor.Yellow;
			blip.Alpha = 120;
			blips.Add(blip);
			Blip blip2 = BlipReg.Make(area);
			blip2.Sprite = BlipSprite.Standard;
			blip2.Color = BlipColor.Yellow;
			blip2.ShowRoute = true;
			blip2.Name = "drop";
			blips.Add(blip2);
			McMissionKit.Lester("Тони", L("MBS_HLP_QUE", "Покупатель не сказал точное место. Ищи его в отмеченном районе."));
		}
		if (!revealed)
		{
			Objective("FB_ALT1", "Найдите покупателя в отмеченном районе.");
			if (Car.Position.DistanceTo(vector) < 60f)
			{
				revealed = true;
				SpawnTable();
				Goal(vector, L("MBB_BUYER2", "Покупатель"));
			}
			return 0;
		}
		Objective("MBSOT_DELIV", "Доставьте товар покупателю.");
		return (Car.Position.DistanceTo(vector) < 7f && Car.Speed < 2f) ? 1 : 0;
	}

	private int ToClub(Ped me, Vector3 club, int kind)
	{
		if (kind == 1)
		{
			Vehicle vehicle = ((kit.Vehicles.Count > 0) ? kit.Vehicles[0] : null);
			if (vehicle != null && vehicle.Exists() && vehicle != Car)
			{
				kit.Vehicles.Remove(vehicle);
				if (Car.AttachedBlip != null)
				{
					Car.AttachedBlip.Delete();
				}
				Car.MarkAsNoLongerNeeded();
				Car = vehicle;
				Blip blip = Car.AddBlip();
				blip.Color = BlipColor.Blue;
				blip.Name = L("MBS_BM_SUB_J", "Украденные припасы");
				blips.Add(blip);
			}
			if (!InCar(me))
			{
				Objective("MBS_BM_SUB_J", "Верните украденные припасы.");
				return 0;
			}
		}
		else if (!InCar(me))
		{
			if (stage == 0 && e.Drops.Length > 0 && Car.Position.DistanceTo(e.Drops[0]) > 50f)
			{
				Car.PositionNoOffset = McMissionKit.Street(e.Drops[0]);
				stage = 1;
			}
			Objective("MBSOT_COL", "Заберите грузовик с припасами.");
			return 0;
		}
		if (stage < 2)
		{
			stage = 2;
			Goal(club, L("MBB_SERVEN", "Ночной клуб"));
		}
		Screen.ShowSubtitle(L("MBS_BM_SUB_L", "Доставьте припасы в клуб.") + "  " + L("BBHUD_THLTH", "Целость") + " " + Math.Max(0, (int)(Car.HealthFloat / 10f)) + "%", 1100);
		if (Car.Position.DistanceTo(club) < 50f)
		{
			World.DrawMarker(MarkerType.Cylinder, club - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(6f, 6f, 1.5f), Color.FromArgb(120, 240, 200, 60));
		}
		return (Car.Position.DistanceTo(club) < 8f && Car.Speed < 2f) ? 1 : 0;
	}

	private int Smash(Ped me)
	{
		int num = 0;
		for (int i = 0; i < Math.Min(4, kit.Vehicles.Count); i++)
		{
			Vehicle vehicle = kit.Vehicles[i];
			if (vehicle == null || !vehicle.Exists())
			{
				continue;
			}
			if (vehicle.IsDead || vehicle.BodyHealth < 300f || vehicle.EngineHealth < 200f)
			{
				if (vehicle.AttachedBlip != null)
				{
					vehicle.AttachedBlip.Delete();
				}
			}
			else
			{
				num++;
			}
		}
		int num2 = 0;
		foreach (Ped friend in friends)
		{
			if (friend != null && friend.Exists() && friend.IsDead)
			{
				num2++;
			}
		}
		deadDevelopers = num2;
		if (num2 >= 5)
		{
			failText = L("MBS_BM_F8", "Убито слишком много застройщиков");
			return -1;
		}
		Screen.ShowSubtitle(L("MBS_BM_SUB_D", "Разбейте машины застройщиков.") + " " + num, 1100);
		return (num == 0) ? 1 : 0;
	}

	private int Trucks(Ped me)
	{
		int num = 0;
		for (int i = 0; i < Math.Min(4, kit.Vehicles.Count); i++)
		{
			Vehicle vehicle = kit.Vehicles[i];
			if (vehicle != null && vehicle.Exists() && !vehicle.IsDead)
			{
				num++;
			}
			else if (vehicle != null && vehicle.Exists() && vehicle.AttachedBlip != null)
			{
				vehicle.AttachedBlip.Delete();
			}
		}
		Screen.ShowSubtitle(L("MBS_BM_SUB_N", "Уничтожьте грузовики соперников.") + " " + num, 1100);
		return (num == 0) ? 1 : 0;
	}

	private int Passenger(Ped me, Vector3 club)
	{
		if (Variant == 19 && stage == 0)
		{
			stage = 1;
			special = null;
			int num = ((e.Drops.Length > 0) ? rng.Next(e.Drops.Length) : 0);
			area = ((e.Drops.Length > 0) ? e.Drops[num] : Car.Position);
			Vector3[] drops = e.Drops;
			foreach (Vector3 position in drops)
			{
				Blip blip = BlipReg.Make(position, 120f);
				blip.Color = BlipColor.Yellow;
				blip.Alpha = 110;
				blips.Add(blip);
			}
		}
		if (Variant == 19 && special == null)
		{
			Objective("MBS_MB_SNA_I", "Найдите знаменитость.");
			if (me.Position.DistanceTo(area) < 120f)
			{
				Model model = new Model((e.Peds.Length > 0) ? e.Peds[0].Model : "S_M_Y_WareTech_01");
				if (model.Request(3000))
				{
					special = World.CreatePed(model, McMissionKit.Foot(area));
					model.MarkAsNoLongerNeeded();
				}
				if (special != null)
				{
					special.IsPersistent = true;
					special.BlockPermanentEvents = true;
					friends.Add(special);
					Blip blip = special.AddBlip();
					blip.Color = BlipColor.Blue;
					blips.Add(blip);
				}
			}
			return 0;
		}
		if (special == null)
		{
			foreach (Ped friend in friends)
			{
				if (friend != null && friend.Exists())
				{
					special = friend;
					Blip blip = friend.AddBlip();
					blip.Color = BlipColor.Blue;
					blips.Add(blip);
					break;
				}
			}
			if (special == null)
			{
				failText = "Нет пассажира";
				return -1;
			}
		}
		if (special.IsDead)
		{
			failText = L("MBS_BM_SUB_K", "Пассажир погиб");
			return -1;
		}
		if (Variant == 23 && kit.AliveEnemies() > 0 && !special.IsInVehicle())
		{
			Screen.ShowSubtitle(L("MBS_MB_VIP_I", "Спасите знаменитость от копов."), 1100);
		}
		if (!special.IsInVehicle(Car))
		{
			if (!InCar(me))
			{
				Objective("MBSOT_COL", "Сядьте в машину.");
				return 0;
			}
			Objective((Variant == 20) ? "MBSOT_COLCLUB" : "MBSOT_COLSTF", "Заберите пассажира.");
			if (me.Position.DistanceTo(special.Position) < 25f)
			{
				GssiHint.Frame(L("MBS_HLP_SIG5", "~INPUT_VEH_HORN~ — позвать в машину."));
				if (Game.IsControlPressed(Control.VehicleHorn) && !special.IsGettingIntoVehicle)
				{
					foreach (Ped friend2 in friends)
					{
						if (friend2 != null && friend2.Exists() && !friend2.IsDead && !friend2.IsInVehicle())
						{
							friend2.Task.EnterVehicle(Car, VehicleSeat.Any, -1, 2f);
						}
					}
				}
			}
			return 0;
		}
		if (stage < 2)
		{
			stage = 2;
			Goal(club, L("MBB_SERVEN", "Ночной клуб"));
		}
		Objective("MBS_MB_PTA_I", "Отвезите пассажира в клуб.");
		if (Car.Position.DistanceTo(club) < 50f)
		{
			World.DrawMarker(MarkerType.Cylinder, club - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(6f, 6f, 1.5f), Color.FromArgb(120, 240, 200, 60));
		}
		if (Car.Position.DistanceTo(club) < 8f && Car.Speed < 2f)
		{
			foreach (Ped friend3 in friends)
			{
				if (friend3 != null && friend3.Exists() && friend3.IsInVehicle(Car))
				{
					friend3.Task.LeaveVehicle();
				}
			}
			return 1;
		}
		return 0;
	}

	private int Air(Ped me)
	{
		if (!InCar(me))
		{
			Objective("MBSOT_COL", "Сядьте в транспорт.");
			return 0;
		}
		if (stage == 0)
		{
			stage = 1;
			RefreshDropBlips();
			McMissionKit.Lester("Тони", L((Variant == 21) ? "MBS_HLP_ENTRY4" : "MBS_HLP_BPROM", "Лети над отмеченными районами."));
		}
		int num = -1;
		float num2 = float.MaxValue;
		for (int i = 0; i < done.Length; i++)
		{
			if (!done[i])
			{
				float num3 = new Vector2(Car.Position.X - e.Drops[i].X, Car.Position.Y - e.Drops[i].Y).Length();
				if (num3 < num2)
				{
					num2 = num3;
					num = i;
				}
			}
		}
		if (num < 0)
		{
			return 1;
		}
		Screen.ShowSubtitle(L((Variant == 21) ? "MBS_BM_SUB_E" : "MBS_BM_SUB_Z", "Реклама клуба") + " " + (done.Length - Remaining()) + "/" + done.Length, 1100);
		if (num2 > 120f)
		{
			timer = 0;
			return 0;
		}
		float num4 = Car.Position.Z - e.Drops[num].Z;
		if (num4 > 150f)
		{
			GssiHint.Frame(L((Variant == 21) ? "MBS_DROP_HLP4" : "MBS_DROP_HLP5", "Снизьтесь."));
			return 0;
		}
		if (Variant == 21 && num4 < 40f)
		{
			GssiHint.Frame(L("MBS_DROP_HLP2", "Наберите высоту."));
			return 0;
		}
		if (Variant == 21)
		{
			GssiHint.Frame(L("MBS_DPAD_DROP2", "~INPUT_CONTEXT~ — сбросить листовки."));
			if (!Game.IsControlJustPressed(Control.Context))
			{
				return 0;
			}
			Function.Call(Hash.REQUEST_NAMED_PTFX_ASSET, "scr_ba_bb");
			done[num] = true;
		}
		else
		{
			if (timer == 0)
			{
				GssiHint.Frame(L("MBS_DPAD_DROP3", "~INPUT_CONTEXT~ — включить музыку."));
				if (Game.IsControlJustPressed(Control.Context))
				{
					timer = Game.GameTime + 20000;
				}
				return 0;
			}
			Screen.ShowSubtitle(L("MBS_HLP_BPROM2", "Оставайтесь в районе, пока играет музыка.") + " " + Math.Max(0, (timer - Game.GameTime) / 1000), 1100);
			if (Game.GameTime < timer)
			{
				return 0;
			}
			timer = 0;
			done[num] = true;
		}
		RefreshDropBlips();
		return (Remaining() == 0) ? 1 : 0;
	}

	internal void Cleanup()
	{
		fmRun.Cleanup();
		foreach (Blip blip in blips)
		{
			if (blip != null && blip.Exists())
			{
				blip.Delete();
			}
		}
		blips.Clear();
		foreach (Ped friend in friends)
		{
			if (friend != null && friend.Exists())
			{
				if (friend.AttachedBlip != null)
				{
					friend.AttachedBlip.Delete();
				}
				friend.MarkAsNoLongerNeeded();
			}
		}
		friends.Clear();
		if (special != null && special.Exists())
		{
			special.MarkAsNoLongerNeeded();
		}
		if (extra != null && extra.Exists())
		{
			if (extra.AttachedBlip != null)
			{
				extra.AttachedBlip.Delete();
			}
			extra.MarkAsNoLongerNeeded();
		}
		if (Car != null && Car.Exists())
		{
			if (Car.AttachedBlip != null)
			{
				Car.AttachedBlip.Delete();
			}
			Car.IsPersistent = false;
			Car.MarkAsNoLongerNeeded();
		}
		kit.Clear(deleteVehicles: true);
	}
}
