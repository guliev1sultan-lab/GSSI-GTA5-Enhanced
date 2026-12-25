using System;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class McRaidWorld
{
	private static readonly Vector3[] MethHangouts = new Vector3[4]
	{
		new Vector3(2441f, 4972f, 46f),
		new Vector3(1985f, 3820f, 32f),
		new Vector3(-950f, -1290f, 5f),
		new Vector3(360f, 255f, 103f)
	};

	private static readonly string[] MethVans = new string[4] { "bodhi2", "gburrito", "schafter5", "rumpo3" };

	private static readonly string[][] MethGangs = new string[4][]
	{
		new string[2] { "a_m_m_hillbilly_01", "a_m_m_hillbilly_02" },
		new string[2] { "g_m_y_lost_01", "g_m_y_lost_02" },
		new string[2] { "g_m_m_armgoon_01", "g_m_y_armgoon_02" },
		new string[2] { "g_m_y_ballaorig_01", "g_m_y_ballasout_01" }
	};

	private static readonly string[] MethChaseBikes = new string[4] { "sanchez2", "daemon", "bati", "bati" };

	private static readonly Vector3[] Motels = new Vector3[4]
	{
		new Vector3(1142f, 2664f, 38f),
		new Vector3(-696f, 5802f, 17f),
		new Vector3(566f, -1778f, 29f),
		new Vector3(326f, -210f, 54f)
	};

	private static readonly Vector3[] Deals = new Vector3[4]
	{
		new Vector3(2365f, 3105f, 48f),
		new Vector3(1305f, 4325f, 37f),
		new Vector3(-690f, -870f, 24f),
		new Vector3(1660f, 20f, 172f)
	};

	private static readonly string[][] DealGangs = new string[4][]
	{
		new string[2] { "g_m_y_lost_01", "a_m_m_hillbilly_01" },
		new string[2] { "s_m_y_blackops_01", "g_m_m_chigoon_01" },
		new string[2] { "s_m_y_blackops_01", "g_m_y_korean_01" },
		new string[2] { "s_m_y_blackops_01", "g_m_m_chigoon_02" }
	};

	private static readonly string[] DealChaseBikes = new string[4] { "sanchez2", "daemon", "bati", "bati" };

	private static readonly string[] DocVans = new string[4] { "bodhi2", "gburrito", "speedo", "baller" };

	private static readonly string[] DocBikes = new string[4] { "sanchez2", "daemon", "bati", "ruffian" };

	private static readonly string[][] DocGangs = new string[4][]
	{
		new string[1] { "a_m_m_hillbilly_01" },
		new string[1] { "g_m_y_lost_01" },
		new string[1] { "s_m_y_blackops_01" },
		new string[1] { "g_m_y_ballaorig_01" }
	};

	private static readonly string[] Agents = new string[2] { "s_m_m_ciasec_01", "s_m_y_swat_01" };

	private readonly Random random = new Random();

	private readonly McMissionKit kit = new McMissionKit();

	private McRaids.Raid raid;

	private Blip blip;

	private Vehicle van;

	private Ped snitch;

	private Ped driver;

	private Prop item;

	private bool spawned;

	private bool carrying;

	private int lastTick;

	private int checkpoint;

	private int wave;

	private int nextWaveAt;

	internal bool Busy => raid != null;

	internal bool ManagesVehicle(Vehicle v)
	{
		return v != null && (v == van || kit.Vehicles.Contains(v));
	}

	internal void Announce(McRaids.Raid r)
	{
		string name = McFactoryCatalog.Factories[r.FactoryType].Name;
		string text = ((r.Variant == 0) ? ("Продажные копы накрыли: " + name + ". Спаси персонал!") : (r.FactoryType switch
		{
			0 => "Кто-то увёл партию мета и продал банде. Верни её, пока не увезли.",
			1 => "Стукач собирается сдать кокаиновый склад. Убери его и забери показания.",
			2 => "Ферму атакует банда! Товар уходит, пока они там.",
			3 => "Твои фальшивки сейчас уйдут в сделку. Верни сумку.",
			_ => "Твои документы украли, они недалеко от производства. Догони и верни.",
		}));
		McMissionKit.Lester("Налёт", text + " 30 минут.");
		McCalls.Queue(malcolm: false, McCalls.RaidRoot(r.Variant == 0, r.FactoryType, new Random().Next(3)), 3000);
	}

	private Vector3 Spot(McRaids.Raid r)
	{
		McFactoryCatalog.Site site = McFactoryCatalog.Factories[r.FactoryType].Sites[r.Location];
		if (r.Variant == 0 || r.FactoryType == 2)
		{
			return site.Entrance;
		}
		Vector3[] array = McRaidData.RaidPeds[r.FactoryType][r.Location];
		if (array.Length > 0)
		{
			return array[0];
		}
		return r.FactoryType switch
		{
			0 => MethHangouts[r.Location],
			1 => Motels[r.Location],
			3 => Deals[r.Location],
			_ => site.DeliverySpawn,
		};
	}

	internal void Tick(PlayerState state, Action save)
	{
		McCalls.Tick();
		int gameTime = Game.GameTime;
		if (raid == null)
		{
			raid = McRaids.Read(state);
			if (raid == null)
			{
				return;
			}
			lastTick = gameTime;
			checkpoint = 0;
			spawned = false;
			carrying = false;
			wave = 0;
			SetBlip(Spot(raid), (raid.Stage >= 2) ? "Производство" : "Налёт", (raid.Stage < 2) ? BlipColor.Red : BlipColor.Yellow);
			if (raid.Stage >= 2)
			{
				Resume();
			}
		}
		state.Businesses.TryGetValue(raid.BusinessId, out var value);
		if (value == null || !value.Owned)
		{
			Finish(state, defended: true, save, null);
			return;
		}
		int num = Math.Max(0, gameTime - lastTick);
		if (num >= 1000)
		{
			lastTick = gameTime;
			raid.RemainingMs = Math.Max(0, raid.RemainingMs - num);
			int num2 = McRaids.DrainedStock(raid, value.Stock);
			if (num2 < value.Stock)
			{
				value.Stock = num2;
			}
			McRaids.Update(state, raid);
			checkpoint += num;
			if (checkpoint >= 30000)
			{
				checkpoint = 0;
				try
				{
					save();
				}
				catch (Exception ex)
				{
					GssiLog.Write("raid checkpoint: " + ex.Message);
				}
			}
		}
		int num3 = raid.RemainingMs / 1000;
		Screen.ShowSubtitle("~r~Налёт~s~: " + num3 / 60 + ":" + (num3 % 60).ToString("00"), 1100);
		Ped character = Game.Player.Character;
		if (raid.RemainingMs == 0)
		{
			Finish(state, defended: false, save, "время вышло");
			return;
		}
		if (character.IsDead && (raid.Variant == 0 || raid.FactoryType == 1))
		{
			Finish(state, defended: false, save, "Франклин погиб");
			return;
		}
		if (raid.Variant == 0)
		{
			TickCop(state, save, character);
			return;
		}
		switch (raid.FactoryType)
		{
		case 0:
			TickVehicleBack(state, save, character);
			break;
		case 1:
			TickTraitor(state, save, character);
			break;
		case 2:
			TickGangRaid(state, save, character);
			break;
		case 3:
			TickDeal(state, save, character);
			break;
		default:
			TickFleeing(state, save, character);
			break;
		}
	}

	private void SetBlip(Vector3 at, string name, BlipColor color)
	{
		if (blip != null && blip.Exists())
		{
			blip.Delete();
		}
		blip = BlipReg.Make(at);
		blip.Color = color;
		blip.ShowRoute = true;
		blip.Name = name;
		if (color == BlipColor.Red)
		{
			blip.Sprite = BlipSprite.KillListCompetitive;
		}
	}

	private void Stage(PlayerState state, int stage, Action save)
	{
		raid.Stage = stage;
		McRaids.Update(state, raid);
		try
		{
			save();
		}
		catch (Exception ex)
		{
			GssiLog.Write("raid stage save: " + ex.Message);
		}
	}

	private Vector3 Home()
	{
		return McFactoryCatalog.Factories[raid.FactoryType].Sites[raid.Location].DeliverySpawn;
	}

	private void Resume()
	{
		Ped character = Game.Player.Character;
		if (raid.Variant == 0 || raid.FactoryType == 0)
		{
			van = kit.Car((raid.Variant == 0) ? "policet" : MethVans[raid.Location], McMissionKit.Street(character.Position), character.Heading, persistent: true);
			if (van != null)
			{
				kit.Vehicles.Remove(van);
				Blip blip = van.AddBlip();
				blip.Color = BlipColor.Blue;
			}
		}
		else
		{
			carrying = true;
		}
		SetBlip(Home(), "Производство", BlipColor.Yellow);
	}

	private bool ReturnedHome(PlayerState state, Action save, Ped me, bool byVehicle)
	{
		Vector3 vector = Home();
		Vector3 vector2 = ((byVehicle && van != null && van.Exists()) ? van.Position : me.Position);
		if (vector2.DistanceTo(vector) < 50f)
		{
			World.DrawMarker(MarkerType.Cylinder, vector - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(5f, 5f, 1.2f), Color.FromArgb(110, 240, 200, 80));
		}
		if (vector2.DistanceTo(vector) > 7f)
		{
			return false;
		}
		if (Game.Player.WantedLevel > 0)
		{
			GssiHint.Frame("Сначала оторвитесь от полиции.");
			return false;
		}
		Finish(state, defended: true, save, null);
		return true;
	}

	private void Chasers(Ped me, string bike, string[] gang, int maxWaves)
	{
		if (wave < maxWaves && Game.GameTime >= nextWaveAt && !(me.Position.DistanceTo(Home()) < 250f))
		{
			kit.ChaserWave(me.Position, bike, 2, 1, gang, WeaponHash.MicroSMG);
			wave++;
			nextWaveAt = Game.GameTime + 75000;
		}
	}

	private void TickCop(PlayerState state, Action save, Ped me)
	{
		Vector3 vector = Spot(raid);
		if (raid.Stage == 0)
		{
			if (!spawned && me.Position.DistanceTo(vector) < 230f)
			{
				spawned = true;
				kit.GroupAt(McRaidData.CopPeds[raid.FactoryType][raid.Location], vector, 10, Agents, new WeaponHash[2]
				{
					WeaponHash.CarbineRifle,
					WeaponHash.SMG
				}, 18f);
				Notification.PostTicker("Уничтожьте агентов у производства.", isImportant: true);
			}
			if (!spawned || kit.AliveEnemies() != 0)
			{
				return;
			}
			Vector3 at = McMissionKit.Street(vector + new Vector3(160f, 0f, 0f));
			van = kit.Car("policet", at, 0f, persistent: true);
			if (van == null)
			{
				Finish(state, defended: true, save, null);
				return;
			}
			kit.Vehicles.Remove(van);
			Model model = new Model("s_m_y_swat_01");
			if (model.Request(3000))
			{
				driver = van.CreatePedOnSeat(VehicleSeat.Driver, model);
				if (driver != null)
				{
					kit.Arm(driver, WeaponHash.SMG, blip: false);
					Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, driver.Handle, van.Handle, 20f, 786468);
				}
				model.MarkAsNoLongerNeeded();
			}
			Blip blip = van.AddBlip();
			blip.Color = BlipColor.Blue;
			blip.Name = "Фургон с персоналом";
			if (this.blip != null && this.blip.Exists())
			{
				this.blip.Delete();
			}
			this.blip = null;
			McMissionKit.Lester("Налёт", "Копы увозят персонал. Найди фургон и освободи людей!");
			Stage(state, 1, save);
		}
		else if (van == null || !van.Exists() || van.IsDead)
		{
			Finish(state, defended: false, save, "фургон с персоналом уничтожен");
		}
		else
		{
			if (raid.Stage == 1 && me.IsInVehicle(van))
			{
				Game.Player.WantedLevel = Math.Max(Game.Player.WantedLevel, 2);
				SetBlip(Home(), "Производство", BlipColor.Yellow);
				Notification.PostTicker("Оторвитесь от полиции и верните персонал на производство.", isImportant: true);
				Stage(state, 2, save);
			}
			if (raid.Stage == 2)
			{
				ReturnedHome(state, save, me, byVehicle: true);
			}
		}
	}

	private void TickVehicleBack(PlayerState state, Action save, Ped me)
	{
		int location = raid.Location;
		if (raid.Stage == 0)
		{
			Vector3 vector = Spot(raid);
			if (!spawned && me.Position.DistanceTo(vector) < 230f)
			{
				spawned = true;
				van = kit.Car(MethVans[location], McMissionKit.Street(vector), 0f, persistent: true);
				if (van != null)
				{
					kit.Vehicles.Remove(van);
					van.LockStatus = VehicleLockStatus.Unlocked;
					Blip blip = van.AddBlip();
					blip.Color = BlipColor.Blue;
					blip.Name = "Товар";
				}
				kit.GroupAt(McRaidData.RaidPeds[0][raid.Location], vector, 7, MethGangs[location], new WeaponHash[3]
				{
					WeaponHash.AssaultShotgun,
					WeaponHash.MicroSMG,
					WeaponHash.AssaultRifle
				}, 14f);
			}
			if (spawned && (van == null || !van.Exists() || van.IsDead))
			{
				Finish(state, defended: false, save, "машина с товаром уничтожена");
			}
			else if (spawned && me.IsInVehicle(van))
			{
				SetBlip(Home(), "Производство", BlipColor.Yellow);
				nextWaveAt = Game.GameTime + 30000;
				Stage(state, 2, save);
			}
		}
		else if (van == null || !van.Exists() || van.IsDead)
		{
			Finish(state, defended: false, save, "машина с товаром уничтожена");
		}
		else
		{
			Chasers(me, MethChaseBikes[location], MethGangs[location], 3);
			ReturnedHome(state, save, me, byVehicle: true);
		}
	}

	private void TickTraitor(PlayerState state, Action save, Ped me)
	{
		if (raid.Stage == 0)
		{
			Vector3 vector = Spot(raid);
			if (!spawned && me.Position.DistanceTo(vector) < 200f)
			{
				spawned = true;
				Model model = new Model("a_m_y_business_02");
				if (model.Request(3000))
				{
					snitch = World.CreatePed(model, McMissionKit.Foot(vector));
					model.MarkAsNoLongerNeeded();
					if (snitch != null)
					{
						snitch.IsPersistent = true;
						Blip blip = snitch.AddBlip();
						blip.Color = BlipColor.Red;
						blip.Name = "Стукач";
						snitch.Task.StartScenario("WORLD_HUMAN_STAND_MOBILE", 0f);
					}
				}
				kit.Group(vector, 3, new string[1] { "s_m_y_cop_01" }, new WeaponHash[1] { WeaponHash.Pistol }, 6f);
			}
			if (!spawned || (!(snitch == null) && snitch.Exists() && !snitch.IsDead))
			{
				return;
			}
			Vector3 vector2 = ((snitch != null && snitch.Exists()) ? snitch.Position : me.Position);
			if (snitch != null && snitch.Exists())
			{
				if (snitch.AttachedBlip != null)
				{
					snitch.AttachedBlip.Delete();
				}
				snitch.MarkAsNoLongerNeeded();
			}
			snitch = null;
			item = kit.Item("prop_cd_folder_pile1", vector2 + new Vector3(0f, 0f, 0.2f));
			if (item != null)
			{
				Blip blip = item.AddBlip();
				blip.Color = BlipColor.Green;
				blip.Name = "Показания";
			}
			Stage(state, 1, save);
		}
		else if (raid.Stage == 1)
		{
			if (TryPickup(me, "~INPUT_CONTEXT~ Забрать показания"))
			{
				Game.Player.WantedLevel = Math.Max(Game.Player.WantedLevel, 2);
				SetBlip(Home(), "Производство", BlipColor.Yellow);
				Notification.PostTicker("Оторвитесь от полиции и отвезите показания на склад.", isImportant: true);
				Stage(state, 2, save);
			}
		}
		else
		{
			ReturnedHome(state, save, me, byVehicle: false);
		}
	}

	private bool TryPickup(Ped me, string help)
	{
		if (item == null || !item.Exists() || me.IsInVehicle() || me.Position.DistanceTo(item.Position) > 2.2f)
		{
			return false;
		}
		GssiHint.Frame(help);
		if (!Game.IsControlJustPressed(Control.Context))
		{
			return false;
		}
		item.Delete();
		item = null;
		carrying = true;
		return true;
	}

	private void TickGangRaid(PlayerState state, Action save, Ped me)
	{
		bool flag = raid.Location == 2;
		string[] array = (flag ? new string[3] { "g_m_y_mexgoon_01", "g_m_y_mexgoon_02", "g_m_y_mexgoon_03" } : new string[3] { "g_m_y_lost_01", "g_m_y_lost_02", "g_m_y_lost_03" });
		string vehicleModel = (flag ? "bati" : "daemon");
		string text = (flag ? "cavalcade" : "gburrito");
		Vector3 vector = Spot(raid);
		if (!spawned)
		{
			if (me.Position.DistanceTo(vector) > 230f)
			{
				return;
			}
			spawned = true;
			wave = 0;
			kit.GroupAt(McRaidData.RaidPeds[2][raid.Location], vector, 7, array, flag ? new WeaponHash[2]
			{
				WeaponHash.MicroSMG,
				WeaponHash.SMG
			} : new WeaponHash[2]
			{
				WeaponHash.PumpShotgun,
				WeaponHash.AssaultRifle
			}, 16f);
			for (int i = 0; i < 2; i++)
			{
				Vehicle vehicle = kit.Car(text, McMissionKit.Street(vector + new Vector3(8f * (float)i, 6f, 0f)), 0f, persistent: true);
				if (vehicle != null)
				{
					vehicle.LockStatus = VehicleLockStatus.CannotEnter;
				}
			}
			Notification.PostTicker("Перебейте налётчиков и приготовьтесь к подкреплению.", isImportant: true);
		}
		else
		{
			if (kit.AliveEnemies() > 0)
			{
				return;
			}
			if (wave < 3)
			{
				wave++;
				kit.ChaserWave(vector, vehicleModel, (wave == 2) ? 2 : 4, 1, array, WeaponHash.MicroSMG);
				if (wave == 2)
				{
					kit.ChaserWave(vector, text, 1, 4, array, WeaponHash.MicroSMG);
				}
				if (wave == 3)
				{
					kit.ChaserWave(vector + new Vector3(0f, 0f, 60f), "maverick", 1, 4, array, WeaponHash.MicroSMG);
				}
				Notification.PostTicker("Подкрепление налётчиков: волна " + wave + "/3.", isImportant: true);
			}
			else
			{
				Finish(state, defended: true, save, null);
			}
		}
	}

	private void TickDeal(PlayerState state, Action save, Ped me)
	{
		int location = raid.Location;
		if (raid.Stage == 0)
		{
			Vector3 vector = Spot(raid);
			if (!spawned && me.Position.DistanceTo(vector) < 230f)
			{
				spawned = true;
				Vector3 vector2 = McMissionKit.Foot(vector);
				Vector3[] array = McRaidData.RaidPeds[3][raid.Location];
				if (array.Length >= 6)
				{
					int num = array.Length / 2;
					Vector3[] array2 = new Vector3[num];
					Vector3[] array3 = new Vector3[array.Length - num];
					Array.Copy(array, 0, array2, 0, num);
					Array.Copy(array, num, array3, 0, array3.Length);
					kit.GroupAt(array2, vector2, 5, new string[1] { DealGangs[location][1] }, new WeaponHash[2]
					{
						WeaponHash.PumpShotgun,
						WeaponHash.AssaultRifle
					}, 10f);
					kit.GroupAt(array3, vector2, 4, new string[1] { DealGangs[location][0] }, new WeaponHash[2]
					{
						WeaponHash.MicroSMG,
						WeaponHash.SpecialCarbine
					}, 10f);
				}
				else
				{
					kit.Group(vector2, 5, new string[1] { DealGangs[location][1] }, new WeaponHash[2]
					{
						WeaponHash.PumpShotgun,
						WeaponHash.AssaultRifle
					}, 10f);
					kit.Group(vector2, 4, new string[1] { DealGangs[location][0] }, new WeaponHash[2]
					{
						WeaponHash.MicroSMG,
						WeaponHash.SpecialCarbine
					}, 10f);
				}
				item = kit.Item("prop_cs_heist_bag_02", vector2 + new Vector3(0f, 0f, 0.1f));
				if (item != null)
				{
					Blip blip = item.AddBlip();
					blip.Color = BlipColor.Green;
					blip.Name = "Фальшивые деньги";
				}
			}
			if (spawned && TryPickup(me, "~INPUT_CONTEXT~ Забрать сумку"))
			{
				SetBlip(Home(), "Производство", BlipColor.Yellow);
				nextWaveAt = Game.GameTime + 20000;
				McMissionKit.Lester("Налёт", "Просто так уехать не дадут. Береги сумку.");
				Stage(state, 2, save);
			}
		}
		else
		{
			Chasers(me, DealChaseBikes[location], new string[1] { DealGangs[location][1] }, 3);
			ReturnedHome(state, save, me, byVehicle: false);
		}
	}

	private void TickFleeing(PlayerState state, Action save, Ped me)
	{
		int location = raid.Location;
		if (raid.Stage == 0)
		{
			Vector3 vector = Home();
			if (!spawned && me.Position.DistanceTo(vector) < 600f)
			{
				spawned = true;
				Vector3 vector2 = McMissionKit.Street(vector + new Vector3(220f, 120f, 0f));
				van = kit.Car(DocVans[location], vector2, 0f, persistent: true);
				if (van == null)
				{
					Finish(state, defended: true, save, null);
					return;
				}
				kit.Vehicles.Remove(van);
				Model model = new Model(DocGangs[location][0]);
				if (model.Request(3000))
				{
					driver = van.CreatePedOnSeat(VehicleSeat.Driver, model);
					model.MarkAsNoLongerNeeded();
					if (driver != null)
					{
						kit.Arm(driver, WeaponHash.Pistol, blip: false);
						Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, driver.Handle, van.Handle, 12f, 786603);
					}
				}
				Blip blip = van.AddBlip();
				blip.Color = BlipColor.Red;
				blip.Name = "Украденный товар";
				kit.ChaserWave(vector2, DocBikes[location], 2, 1, DocGangs[location], WeaponHash.MicroSMG);
				if (this.blip != null && this.blip.Exists())
				{
					this.blip.Delete();
				}
				this.blip = null;
			}
			if (!spawned)
			{
				return;
			}
			if (van == null || !van.Exists())
			{
				Finish(state, defended: false, save, "товар потерян");
			}
			else if (me.Position.DistanceTo(van.Position) > 900f)
			{
				Finish(state, defended: false, save, "товар потерян из виду");
			}
			else if (driver == null || !driver.Exists() || driver.IsDead || van.IsDead)
			{
				item = kit.Item("prop_box_ammo04a", McMissionKit.Foot(van.Position + van.RightVector * 2.5f));
				if (item != null)
				{
					Blip blip = item.AddBlip();
					blip.Color = BlipColor.Green;
					blip.Name = "Документы";
				}
				if (van.AttachedBlip != null && van.AttachedBlip.Exists())
				{
					van.AttachedBlip.Delete();
				}
				Stage(state, 1, save);
			}
		}
		else if (raid.Stage == 1)
		{
			if (TryPickup(me, "~INPUT_CONTEXT~ Забрать документы"))
			{
				SetBlip(Home(), "Производство", BlipColor.Yellow);
				Stage(state, 2, save);
			}
		}
		else
		{
			ReturnedHome(state, save, me, byVehicle: false);
		}
	}

	private void Finish(PlayerState state, bool defended, Action save, string why)
	{
		McRaids.Raid raid = this.raid;
		bool flag;
		try
		{
			flag = McRaids.TryFinish(state, raid, defended, save);
		}
		catch (Exception ex)
		{
			GssiLog.Write("raid finish failed: " + ex.Message);
			return;
		}
		if (!flag)
		{
			GssiLog.Write("raid state mismatch " + raid.BusinessId);
		}
		string name = McFactoryCatalog.Factories[raid.FactoryType].Name;
		if (defended)
		{
			McMissionKit.Lester("Налёт отбит", name + " работает как раньше.");
		}
		else
		{
			McMissionKit.Lester("Налёт провален", name + ": " + (raid.SeizesSupplies ? "товар и сырьё изъяты" : "товар потерян") + ((why != null) ? (" (" + why + ")") : "") + ". Подумай об улучшении охраны.");
		}
		GssiLog.Write("raid end " + raid.BusinessId + " variant " + raid.Variant + " defended " + defended + ((why != null) ? (" " + why) : ""));
		Cleanup();
	}

	internal void Cleanup()
	{
		if (blip != null && blip.Exists())
		{
			blip.Delete();
		}
		if (van != null && van.Exists())
		{
			if (van.AttachedBlip != null && van.AttachedBlip.Exists())
			{
				van.AttachedBlip.Delete();
			}
			van.IsPersistent = false;
			van.MarkAsNoLongerNeeded();
		}
		if (snitch != null && snitch.Exists())
		{
			if (snitch.AttachedBlip != null)
			{
				snitch.AttachedBlip.Delete();
			}
			snitch.MarkAsNoLongerNeeded();
		}
		kit.Clear(deleteVehicles: false);
		raid = null;
		blip = null;
		van = null;
		snitch = null;
		driver = null;
		item = null;
		spawned = false;
		carrying = false;
		wave = 0;
	}
}
