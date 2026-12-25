using System;
using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class McSaleWorld
{
	private static readonly string[] Rednecks = new string[2] { "a_m_m_hillbilly_01", "a_m_m_hillbilly_02" };

	private static readonly string[] Lost = new string[3] { "g_m_y_lost_01", "g_m_y_lost_02", "g_m_y_lost_03" };

	private static readonly string[] Professionals = new string[2] { "s_m_y_blackops_01", "s_m_y_blackops_02" };

	private readonly Random random = new Random();

	private readonly McMissionKit kit = new McMissionKit();

	private McSales.Job job;

	private Vehicle[] cars = new Vehicle[0];

	private List<Vector3>[] drops = new List<Vector3>[0];

	private Blip dropBlip;

	private int dropBlipVehicle = -1;

	private int dropBlipIndex = -1;

	private int lastTick;

	private int checkpoint;

	private int wavesSent;

	private int nextWaveAt;

	private bool driving;

	private Vector3 target;

	private Vehicle supplyCar;

	private Prop crate;

	private Ped carrier;

	private bool targetSpawned;

	private Blip targetBlip;

	private static readonly string[] SaleTitle = new string[10] { "Convoy", "Dodo", "", "Trashmaster", "", "", "Sting Op", "Proven", "Benson", "Border Patrol" };

	private bool stingCops;

	private bool altitudeWarned;

	private static readonly string[] StealTitle = new string[21]
	{
		"Weed Farm", "Fragile Supplies", "Drug Lab", "Chemicals", "Kill Dealers", "Meet Contact", "Destroy Crates", "Security Vans", "Repairman", "Lure",
		"Bank", "Intimidation", "Biker Melee", "", "Signal Flare", "", "", "", "", "",
		"Steal Vehicle"
	};

	private static readonly string[] Hillbillies = new string[2] { "a_m_m_hillbilly_01", "a_m_m_hillbilly_02" };

	private static readonly string[] Cartel = new string[2] { "g_m_y_mexgoon_01", "g_m_y_mexgoon_02" };

	private static readonly string[] Guards = new string[1] { "s_m_m_security_01" };

	private static readonly string[] Dealers = new string[2] { "g_m_y_ballaorig_01", "g_m_y_famca_01" };

	private int stealLoc = -1;

	private int stealMeter;

	private int stealTimerAt;

	private int fragileStart;

	private bool stealRevealed;

	private Ped contact;

	private readonly List<Prop> boxes = new List<Prop>();

	private readonly List<Vehicle> vans = new List<Vehicle>();

	internal bool ManagesVehicle(Vehicle v)
	{
		if (v == null)
		{
			return false;
		}
		Vehicle[] array = cars;
		foreach (Vehicle vehicle in array)
		{
			if (vehicle == v)
			{
				return true;
			}
		}
		return supplyCar == v || kit.Vehicles.Contains(v);
	}

	internal bool Start(PlayerState state, int type, BusinessState business, bool distant, Action save)
	{

		if (IslandBiz.IsIsland(business))
		{
			IslandBiz.Say("с острова товар везут морем — отправляю курьера");
			string seaErr = LaptopExtras.DoCourier(state, business, save);
			if (seaErr != null) IslandBiz.Say(seaErr);
			return seaErr == null;
		}
		state.Data.TryGetValue("mc.sale.hist", out var value);
		int num = McSales.PickSaleVariant(type, value, random);
		if (!McSales.TryStartSale(state, type, business, distant, num, random.Next(1, 1000000), save))
		{
			return false;
		}
		state.Data["mc.sale.hist"] = McSales.PushHistory(value, num);
		GssiLog.Write("mc sale start " + business.Id + " variant " + num);
		McCalls.Queue(malcolm: false, McCalls.SaleRoot(num, random.Next(3)), 3000);
		return true;
	}

	internal bool StartSetup(PlayerState state, int type, BusinessState business, Action save)
	{
		if (IslandBiz.IsIsland(business)) return false;
		int num = McSales.PickStealVariant(type, random);
		if (!McSales.TryStartSetup(state, type, business, num, random.Next(1, 1000000), save))
		{
			return false;
		}
		GssiLog.Write("mc setup start " + business.Id + " variant " + num);
		McCalls.Queue(malcolm: false, McCalls.StealRoot(num), 3000);
		return true;
	}

	internal bool StartResupply(PlayerState state, int type, BusinessState business, Action save)
	{

		if (IslandBiz.IsIsland(business))
		{
			string seaErr = LaptopExtras.DoFetch(state, business, save);
			if (seaErr != null) { IslandBiz.Say(seaErr); return false; }
			IslandBiz.Say("рабочие плывут за сырьём на материк");
			return true;
		}
		int num = McSales.PickStealVariant(type, random);
		if (!McSales.TryStartSteal(state, type, business, num, random.Next(1, 1000000), save))
		{
			return false;
		}
		GssiLog.Write("mc steal start " + business.Id + " variant " + num);
		McCalls.Queue(malcolm: false, McCalls.StealRoot(num), 3000);
		return true;
	}

	internal void Tick(PlayerState state, Action save)
	{
		int gameTime = Game.GameTime;
		if (job == null)
		{
			McSales.DropLegacy(state);
			job = McSales.Read(state);
			if (job == null)
			{
				return;
			}
			lastTick = gameTime;
			checkpoint = 0;
			wavesSent = 0;
			nextWaveAt = 0;
			driving = false;
			targetSpawned = false;
			if (job.RemainingMs <= 0)
			{
				Finish(state, McSales.Outcome.Failed, save, "Время вышло");
				return;
			}
			if ((job.Kind == 0) ? (!SetupSale()) : (!SetupSteal()))
			{
				Finish(state, McSales.Outcome.CanceledBeforeSpawn, save, null);
				return;
			}
		}
		int num = Math.Max(0, gameTime - lastTick);
		if (num >= 1000)
		{
			lastTick = gameTime;
			McSales.SetRemaining(state, job, job.RemainingMs - num);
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
					GssiLog.Write("MC mission checkpoint failed: " + ex.Message);
				}
			}
		}
		ShowTimer();
		if (job.RemainingMs == 0)
		{
			Finish(state, McSales.Outcome.Failed, save, "Время вышло");
		}
		else if (job.Kind == 0)
		{
			TickSale(state, save);
		}
		else
		{
			TickSteal(state, save);
		}
	}

	private void ShowTimer()
	{
		int num = job.RemainingMs / 1000;
		Screen.ShowSubtitle(((job.Kind == 0) ? "Продажа" : "Сырьё") + ": " + num / 60 + ":" + (num % 60).ToString("00"), 1100);
	}

	private static string T(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private static string Product(int factoryType)
	{
		return factoryType switch
		{
			0 => T("SBCONTRA_METH", "мет"),
			1 => T("SBCONTRA_COKE", "кокаин"),
			2 => T("SBCONTRA_WEED", "траву"),
			3 => T("SBCONTRA_MONEY", "фальшивые деньги"),
			_ => T("SBCONTRA_IDS", "поддельные документы"),
		};
	}

	private string SaleModel()
	{
		return job.Variant switch
		{
			1 => "dodo",
			3 => "trash2",
			6 => "bagger",
			8 => "benson",
			9 => "dinghy3",
			_ => McSales.SaleSize(job.Units, McProduction.Table[job.FactoryType].Capacity) switch
			{
				1 => "gburrito2",
				0 => "ratloader2",
				_ => "pounder",
			},
		};
	}

	private static Vector3 OnWater(Vector3 c)
	{
		OutputArgument outputArgument = new OutputArgument();
		if (Function.Call<bool>(Hash.GET_WATER_HEIGHT, c.X, c.Y, 20f, outputArgument))
		{
			return new Vector3(c.X, c.Y, outputArgument.GetResult<float>() + 0.4f);
		}
		return c;
	}

	private static List<Vector3> PickDrops(Vector3[] list, int n, Random r, Vector3 from)
	{
		List<Vector3> list2 = new List<Vector3>();
		for (int i = 0; i < list.Length; i++)
		{
			Vector3 item = list[i];
			if (item.DistanceTo(from) >= 800f)
			{
				list2.Add(item);
			}
		}
		if (list2.Count < n)
		{
			list2 = new List<Vector3>(list);
		}
		List<Vector3> list3 = new List<Vector3>();
		for (int j = 0; j < n; j++)
		{
			if (list2.Count <= 0)
			{
				break;
			}
			int index = r.Next(list2.Count);
			list3.Add(list2[index]);
			list2.RemoveAt(index);
		}
		List<Vector3> list4 = new List<Vector3>();
		Vector3 vector = from;
		while (list3.Count > 0)
		{
			int index2 = 0;
			for (int j = 1; j < list3.Count; j++)
			{
				if (list3[j].DistanceTo(vector) < list3[index2].DistanceTo(vector))
				{
					index2 = j;
				}
			}
			vector = list3[index2];
			list4.Add(vector);
			list3.RemoveAt(index2);
		}
		return list4;
	}

	private bool SetupSale()
	{
		McFactoryCatalog.Site site = McFactoryCatalog.Factories[job.FactoryType].Sites[job.Location];
		bool flag = McMissionKit.InBlaineCounty(site.Entrance);
		if (job.Distant)
		{
			flag = !flag;
		}
		int num = ((!flag) ? 1 : 0);
		cars = new Vehicle[job.Vehicles];
		drops = new List<Vector3>[job.Vehicles];
		stingCops = false;
		altitudeWarned = false;
		Random random = new Random(job.Seed);
		int num2 = random.Next(5);
		int num3 = ((!McMissionKit.InBlaineCounty(site.Entrance)) ? 1 : 0);
		int num4 = 0;
		for (int i = 0; i < job.Vehicles; i++)
		{
			Random random2 = new Random(job.Seed + i * 7919);
			switch (job.Variant)
			{
			case 1:
				drops[i] = PickDrops(McSaleData.DodoDrops[num], 5, random2, site.Entrance);
				break;
			case 3:
				drops[i] = PickDrops(McSaleData.TrashDrops[num], 5, random2, site.Entrance);
				break;
			case 9:
				drops[i] = new List<Vector3>(McSaleData.BorderDrops[num][num2]);
				break;
			case 6:
				drops[i] = new List<Vector3>
				{
					McSaleData.StingDrops[num][(num2 + i) % 5],
					McSaleData.StingBackup[num][random2.Next(McSaleData.StingBackup[num].Length)]
				};
				break;
			case 7:
				drops[i] = PickDrops(McSaleData.ProvenDrops[num], 1, random2, site.Entrance);
				break;
			case 8:
				drops[i] = PickDrops(McSaleData.BensonDrops[num], 1, random2, site.Entrance);
				break;
			default:
				drops[i] = PickDrops(McSaleData.ConvoyDrops[num], 1, random2, site.Entrance);
				break;
			}
			if (job.Resolved(i))
			{
				continue;
			}
			float deliveryHeading = site.DeliveryHeading;
			Vector3 at;
			if (job.Variant == 1)
			{
				at = OnWater(McSaleData.DodoSpawn[num3][Math.Min(i, 2)]);
			}
			else if (job.Variant == 9)
			{
				at = OnWater(McSaleData.BoatSpawn[num3][num2][Math.Min(i, 2)]);
			}
			else
			{
				Vector3 vector = new Vector3((float)Math.Cos((double)deliveryHeading * Math.PI / 180.0), (float)Math.Sin((double)deliveryHeading * Math.PI / 180.0), 0f);
				at = McMissionKit.Street(site.DeliverySpawn + vector * ((float)i * 4.5f));
			}
			Vehicle vehicle = kit.Car(SaleModel(), at, deliveryHeading, persistent: true);
			if (!(vehicle == null))
			{
				kit.Vehicles.Remove(vehicle);
				vehicle.LockStatus = VehicleLockStatus.Unlocked;
				Blip blip = vehicle.AddBlip();
				blip.Color = BlipColor.Blue;
				blip.Name = "Товар MC";
				if (job.Variant == 1)
				{
					blip.Sprite = BlipSprite.Plane;
				}
				if (job.Variant == 9)
				{
					blip.Sprite = BlipSprite.Boat;
				}
				cars[i] = vehicle;
				num4++;
			}
		}
		if (num4 == 0 && !job.AllResolved)
		{
			return false;
		}
		string newValue = Product(job.FactoryType);
		string text = job.Variant switch
		{
			1 => T("BK_SELL_TXTM_1", "Нам не нужна полиция на хвосте. В этот раз летите низко! Следите за радаром.") + " Самолётов: " + job.Vehicles + ", по 5 точек.",
			3 => "Мусоровозов: " + job.Vehicles + ", по 5 точек. Заезжайте в точку задом.",
			9 => "Лодок: " + job.Vehicles + ", по 5 точек вдоль берега.",
			6 => "Мотоциклов Bagger: " + job.Vehicles + ". " + T("SBCONTRA_DPFIN", "Доставьте ~a~ ~b~покупателю.").Replace("~a~", newValue),
			7 => T("BSELL_ALTRUIST", "Вы даёте этим психам хорошую цену, но тёплого приёма не ждите. Подъезжайте не ближе, чем нужно."),
			8 => "Один Benson, одна точка сдачи.",
			_ => "Один грузовик, одна точка сдачи.",
		};
		McMissionKit.Lester(SaleTitle[job.Variant], T("BCONTRA_TXT_9", "Продаём товар. Оружие наготове: если с грузом что-то случится, потеряем много.") + " " + text + " 30 минут.");
		return true;
	}

	private int CurrentCar(Ped me)
	{
		if (!me.IsInVehicle())
		{
			return -1;
		}
		for (int i = 0; i < cars.Length; i++)
		{
			if (cars[i] != null && me.CurrentVehicle == cars[i])
			{
				return i;
			}
		}
		return -1;
	}

	private void TickSale(PlayerState state, Action save)
	{
		Ped character = Game.Player.Character;
		for (int i = 0; i < cars.Length; i++)
		{
			if (!job.Resolved(i) && !(cars[i] == null) && (!cars[i].Exists() || cars[i].IsDead))
			{
				try
				{
					McSales.RecordLost(state, job, i, save);
				}
				catch (Exception ex)
				{
					GssiLog.Write("MC sale lost save: " + ex.Message);
				}
				Notification.PostTicker("~r~Транспорт с товаром уничтожен.", isImportant: true);
				Release(i);
			}
		}
		if (job.AllResolved)
		{
			Finish(state, McSales.Outcome.Completed, save, null);
			return;
		}
		int num = CurrentCar(character);
		if (num < 0 || cars[num].Driver != character)
		{
			if (dropBlip != null && dropBlip.Exists())
			{
				dropBlip.Delete();
				dropBlip = null;
				dropBlipVehicle = -1;
			}
			return;
		}
		int num2 = McSales.DropsNeeded(job);
		int num3 = job.Drops(num);
		Vector3 vector = drops[num][Math.Min(num3, drops[num].Count - 1)];
		bool flag = job.Variant == 1 || job.Variant == 9;
		if (flag)
		{
			vector = OnWater(vector);
		}
		if (stingCops)
		{
			if (Game.Player.WantedLevel > 0)
			{
				Screen.ShowSubtitle(T("BYCB_CLY_LSC0", "Оторвитесь от полиции."), 200);
				return;
			}
			stingCops = false;
			Notification.PostTicker(T("SBCONTRA_DROPT", "Доставьте ~a~ в запасную ~y~точку сдачи.").Replace("~a~", Product(job.FactoryType)), isImportant: true);
		}
		if (dropBlipVehicle != num || dropBlipIndex != num3 || dropBlip == null || !dropBlip.Exists())
		{
			if (dropBlip != null && dropBlip.Exists())
			{
				dropBlip.Delete();
			}
			dropBlip = BlipReg.Make(vector);
			dropBlip.Color = BlipColor.Yellow;
			dropBlip.ShowRoute = !flag;
			dropBlip.Name = ((num2 > 1) ? ("Точка " + (num3 + 1) + "/" + num2) : "Покупатель");
			dropBlipVehicle = num;
			dropBlipIndex = num3;
		}
		if (job.Variant == 0 || job.Variant == 8)
		{
			if (!driving)
			{
				driving = true;
				nextWaveAt = Game.GameTime + 60000;
			}
			if (wavesSent < 3 && Game.GameTime >= nextWaveAt && character.Position.DistanceTo(vector) > 250f)
			{
				kit.ChaserWave(character.Position, "sanchez2", 2, 2, Rednecks, WeaponHash.Pistol);
				wavesSent++;
				nextWaveAt = Game.GameTime + 90000;
				if (wavesSent == 1)
				{
					McMissionKit.Lester("Продажа", "За грузом хвост. Не дай им сорвать продажу.");
				}
			}
		}
		if (job.Variant == 1 && cars[num].IsInAir && cars[num].HeightAboveGround > 50f)
		{
			if (Game.Player.WantedLevel < 3)
			{
				Game.Player.WantedLevel = Math.Max(2, Game.Player.WantedLevel);
			}
			GssiHint.Frame(T("SBIKERP_HIGH", "Не летите так высоко! Снизьтесь, иначе полиция сядет на хвост."));
			if (!altitudeWarned)
			{
				altitudeWarned = true;
				Screen.ShowHelpText(T("BSELL_ALTI", "Высотомер на радаре показывает высоту Dodo. Держитесь ниже верхней черты."), 8000);
			}
		}
		float num4 = (flag ? cars[num].Position.DistanceTo2D(vector) : cars[num].Position.DistanceTo(vector));
		if (num4 < (flag ? 250f : 50f))
		{
			World.DrawMarker(flag ? MarkerType.Cylinder : MarkerType.Cylinder, vector - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, flag ? new Vector3(18f, 18f, 4f) : new Vector3(5f, 5f, 1.2f), Color.FromArgb(110, 240, 200, 80));
		}
		bool flag2 = ((job.Variant != 1) ? ((job.Variant != 9) ? (num4 < 6f && cars[num].Speed < 2f) : (num4 < 18f && cars[num].Speed < 4f)) : (num4 < 22f && cars[num].Speed < 6f && !cars[num].IsInAir));
		if (job.Variant == 1 && num4 < 400f)
		{
			Screen.ShowSubtitle(T("SBIKER_LAND", "Посадите самолёт в точке сдачи, чтобы отдать ~a~.").Replace("~a~", Product(job.FactoryType)), 200);
		}
		if (!flag2)
		{
			return;
		}
		int num5;
		try
		{
			num5 = McSales.RecordDrop(state, job, num, save);
		}
		catch (Exception ex)
		{
			GssiLog.Write("MC sale drop save failed: " + ex.Message);
			return;
		}
		if (dropBlip != null && dropBlip.Exists())
		{
			dropBlip.Delete();
		}
		dropBlip = null;
		dropBlipVehicle = -1;
		if (job.Variant == 6 && !job.Resolved(num))
		{
			Game.Player.WantedLevel = 3;
			stingCops = true;
			McMissionKit.Lester("Sting Op", T("SBIKERS_TXTG1", "Только подумаешь, что копы наконец всё поняли. Оторвитесь от них и сбросьте хвост. Я на связи."));
			return;
		}
		Notification.PostTicker("~g~Товар доставлен~s~ ($" + num5.ToString("N0") + ", выплата в конце)", isImportant: true);
		if (job.Resolved(num))
		{
			Notification.PostTicker(T("BSELL_DEL_COMP", "Доставка завершена. В этом транспорте больше нет товара."), isImportant: true);
			if (job.Variant == 6)
			{
				character.Task.LeaveVehicle(cars[num], closeDoor: false);
			}
			Release(num);
		}
	}

	private void Release(int i)
	{
		Vehicle vehicle = cars[i];
		cars[i] = null;
		if (!(vehicle == null) && vehicle.Exists())
		{
			if (vehicle.AttachedBlip != null && vehicle.AttachedBlip.Exists())
			{
				vehicle.AttachedBlip.Delete();
			}
			vehicle.IsPersistent = false;
			vehicle.MarkAsNoLongerNeeded();
		}
	}

	private Vector3[] Points()
	{
		return (stealLoc >= 0) ? McResupplyData.Ents[stealLoc] : new Vector3[0];
	}

	private void GuardsAt(string[] models, WeaponHash[] weapons, int from, int max, Vector3 fallback, float radius)
	{
		Vector3[] array = Points();
		int num = 0;
		for (int i = from; i < array.Length; i++)
		{
			if (num >= max)
			{
				break;
			}
			if (!(array[i].DistanceTo(target) > 120f))
			{
				Ped ped = kit.Enemy(models[random.Next(models.Length)], array[i], weapons[random.Next(weapons.Length)], blip: true);
				if (ped != null)
				{
					num++;
				}
			}
		}
		if (num < Math.Min(4, max))
		{
			kit.Group(fallback, Math.Min(6, max) - num, models, weapons, radius);
		}
	}

	private void Package(Vector3 at)
	{
		if (!(crate != null) || !crate.Exists())
		{
			crate = kit.Item("prop_box_ammo04a", at + new Vector3(0f, 0f, 0.3f));
			if (crate != null)
			{
				Blip blip = crate.AddBlip();
				blip.Color = BlipColor.Green;
				blip.Name = "Сырьё";
			}
		}
	}

	private bool SetupSteal()
	{
		McFactoryCatalog.Site site = McFactoryCatalog.Factories[job.FactoryType].Sites[job.Location];
		Random random = new Random(job.Seed);
		stealLoc = McSales.StealLocation(job.Variant, job.Seed);
		stealMeter = 0;
		stealTimerAt = 0;
		stealRevealed = false;
		fragileStart = -1;
		Vector3 vector = ((stealLoc >= 0) ? McResupplyData.Anchor[stealLoc] : Vector3.Zero);
		if (vector == Vector3.Zero)
		{
			target = McMissionKit.Pick(McMissionKit.InBlaineCounty(site.Entrance), random, site.Entrance, 700f);
			target = McMissionKit.Street(target);
			stealLoc = -1;
		}
		else
		{
			target = vector;
		}
		bool flag = McSales.StealByVehicle(job.Variant);
		if (job.Stage == 0)
		{
			if (job.Variant != 9)
			{
				targetBlip = BlipReg.Make(target);
				targetBlip.Color = BlipColor.Green;
				targetBlip.ShowRoute = true;
				targetBlip.Name = "Сырьё";
			}
			McMissionKit.Lester(text: job.Variant switch
			{
				2 => T("BRS_LE_TXT1", "Птичка напела, что сырьё на втором этаже. И ещё что-то про серьёзное сопротивление, так что соберитесь."),
				4 => T("BRS_BOSHLPRC", "Сырьё несут враги. Убирайте их, пока не найдёте всё сырьё."),
				6 => T("BRS_PAC_TXT1", "Видите ящики? Сырьё внутри, так что ломайте. И следите за охраной: копы нам тут не нужны."),
				7 => T("BRS_SECV_HLP0", "Бронированные грузовики отмечены на радаре. Остановите их и вскройте задние двери, пока не найдёте сырьё."),
				8 => T("BRS_RM_TXT1", "Вот чёрт. Кто-то успел раньше нас. Сырьё всё равно нужно, так что без церемоний."),
				9 => T("BRS_LURE_GWTD", "Получите уровень розыска и держите его, пока не появятся полицейские машины с сырьём."),
				10 => T("BRS_B_TXT1", "Сырьё внутри банка. Просто так его не отдадут."),
				11 => T("BRS_INT_EXP2", "Если цель убить, место с сырьём узнать не получится.") + " Запугайте цель.",
				12 => T("BRS_BWL_TXT1", "Пора познакомиться с этими уродами поближе. Затейте драку в баре, отделайте их и заберите сырьё."),
				14 => T("BRS_FLRHELP", "Бросьте сигнальную ракету в зоне сброса, чтобы подать знак самолёту с сырьём."),
				1 => T("BRS_FL_HELP1", "Взрывы и столкновения повреждают сырьё.") + " Заберите фургон и везите аккуратно.",
				_ => T("BRS_OPENSTRAP", "Украдите сырьё и доставьте его на производство"),
			} + " 20 минут.", title: StealTitle[job.Variant]);
		}
		else
		{
			if (flag)
			{
				Ped character = Game.Player.Character;
				supplyCar = kit.Car((job.Variant == 9) ? "policet" : "gburrito", McMissionKit.Street(character.Position), character.Heading, persistent: true);
				if (supplyCar == null)
				{
					return false;
				}
				kit.Vehicles.Remove(supplyCar);
				Blip blip = supplyCar.AddBlip();
				blip.Color = BlipColor.Blue;
				blip.Name = "Фургон с сырьём";
			}
			RouteHome();
		}
		return true;
	}

	private void SupplyVan(string model, Vector3 at, float heading)
	{
		supplyCar = kit.Car(model, at, heading, persistent: true);
		if (!(supplyCar == null))
		{
			kit.Vehicles.Remove(supplyCar);
			supplyCar.LockStatus = VehicleLockStatus.Unlocked;
			Blip blip = supplyCar.AddBlip();
			blip.Color = BlipColor.Blue;
			blip.Name = "Фургон с сырьём";
		}
	}

	private void SpawnTarget()
	{
		targetSpawned = true;
		Ped character = Game.Player.Character;
		WeaponHash[] weapons = new WeaponHash[3]
		{
			WeaponHash.PumpShotgun,
			WeaponHash.AssaultRifle,
			WeaponHash.MicroSMG
		};
		WeaponHash[] weapons2 = new WeaponHash[1] { WeaponHash.Pistol };
		switch (job.Variant)
		{
		case 0:
			Package(target);
			GuardsAt(Hillbillies, weapons, 1, 8, target, 12f);
			break;
		case 2:
			Package(target);
			GuardsAt(Cartel, weapons, 1, 10, target, 10f);
			break;
		case 8:
			Package(target);
			GuardsAt(Lost, weapons, 1, 8, target, 10f);
			break;
		case 10:
			Package(target);
			GuardsAt(Guards, weapons2, 1, 6, target, 8f);
			break;
		case 12:
			kit.Group(target, 8, Lost, new WeaponHash[1] { WeaponHash.Unarmed }, 6f);
			break;
		case 4:
			GuardsAt(Dealers, weapons2, 0, 10, target, 14f);
			if (kit.Enemies.Count > 0)
			{
				carrier = kit.Enemies[random.Next(kit.Enemies.Count)];
				Screen.ShowHelpText(T("BRS_BM_EXP0", "Некоторые бандиты несут сырьё. Убирайте их, пока не найдёте всё сырьё."), 8000);
			}
			break;
		case 6:
		{
			Vector3[] array = Points();
			for (int i = 0; i < 4; i++)
			{
				Vector3 at = ((i < array.Length) ? array[i] : (target + new Vector3(2f * (float)i, 0f, 0f)));
				Prop prop = kit.Item("prop_box_wood02a_pu", at);
				if (!(prop == null))
				{
					Blip blip = prop.AddBlip();
					blip.Color = BlipColor.Red;
					blip.Name = "Ящик";
					boxes.Add(prop);
				}
			}
			GuardsAt(Guards, weapons2, 4, 6, target, 12f);
			Screen.ShowHelpText(T("BRS_PAC_HLP0", "Ящики отмечены на радаре. Ломайте их, пока не найдёте сырьё."), 8000);
			break;
		}
		case 5:
			contact = kit.Enemy("a_m_y_business_02", target, WeaponHash.Unarmed, blip: false);
			if (contact != null)
			{
				kit.Enemies.Remove(contact);
				contact.RelationshipGroup = character.RelationshipGroup;
				contact.BlockPermanentEvents = true;
				contact.Task.StartScenarioInPlace("WORLD_HUMAN_STAND_IMPATIENT");
				Blip blip = contact.AddBlip();
				blip.Color = BlipColor.Blue;
				blip.Name = "Связной";
			}
			break;
		case 11:
			contact = kit.Enemy("a_m_m_soucent_03", target, WeaponHash.Unarmed, blip: false);
			if (contact != null)
			{
				kit.Enemies.Remove(contact);
				contact.Task.Cower(-1);
				Blip blip = contact.AddBlip();
				blip.Color = BlipColor.Red;
				blip.Name = "Цель";
			}
			break;
		case 14:
			Screen.ShowHelpText(T("BRS_FLRHELP", "Бросьте сигнальную ракету в зоне сброса, чтобы подать знак самолёту с сырьём."), 8000);
			character.Weapons.Give(WeaponHash.Flare, 2, equipNow: false, isAmmoLoaded: true);
			break;
		case 7:
		{
			for (int i = 0; i < 2; i++)
			{
				Vehicle vehicle = kit.Car("stockade", World.GetNextPositionOnStreet(target + new Vector3(60f * (float)i, 40f * (float)i, 0f)), 0f, persistent: true);
				if (!(vehicle == null))
				{
					Ped ped = vehicle.CreatePedOnSeat(VehicleSeat.Driver, new Model("s_m_m_armoured_01"));
					if (ped != null)
					{
						kit.Arm(ped, WeaponHash.Pistol, blip: false);
						Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, ped.Handle, vehicle.Handle, 12f, 786603);
						kit.Enemies.Add(ped);
					}
					Blip blip = vehicle.AddBlip();
					blip.Color = BlipColor.Red;
					blip.Name = "Бронированный грузовик";
					vans.Add(vehicle);
				}
			}
			Screen.ShowHelpText(T("BRS_VNS_BMBHLP", "Взорвите липкие бомбы на задних дверях бронированного грузовика, чтобы вскрыть его."), 8000);
			break;
		}
		case 1:
			SupplyVan("pony", target, random.Next(360));
			GuardsAt(Cartel, weapons2, 1, 6, target, 10f);
			break;
		case 3:
			SupplyVan("mule", target, random.Next(360));
			GuardsAt(Cartel, weapons, 1, 8, target, 12f);
			break;
		default:
			SupplyVan((random.Next(2) == 0) ? "gburrito" : "speedo", target, random.Next(360));
			kit.Group(target, 8, Lost, weapons, 12f);
			break;
		case 9:
			break;
		}
		if (targetBlip != null && targetBlip.Exists() && job.Variant != 14 && job.Variant != 5 && job.Variant != 11)
		{
			targetBlip.Delete();
			targetBlip = null;
		}
	}

	private void RouteHome()
	{
		McFactoryCatalog.Site site = McFactoryCatalog.Factories[job.FactoryType].Sites[job.Location];
		if (dropBlip != null && dropBlip.Exists())
		{
			dropBlip.Delete();
		}
		dropBlip = BlipReg.Make(site.DeliverySpawn);
		dropBlip.Color = BlipColor.Yellow;
		dropBlip.ShowRoute = true;
		dropBlip.Name = "Производство MC";
		nextWaveAt = Game.GameTime + 45000;
	}

	private void Collected(PlayerState state, Action save)
	{
		try
		{
			McSales.SetStage(state, job, 1, save);
		}
		catch (Exception ex)
		{
			GssiLog.Write("MC steal stage save: " + ex.Message);
			return;
		}
		if (targetBlip != null && targetBlip.Exists())
		{
			targetBlip.Delete();
			targetBlip = null;
		}
		RouteHome();
		if (job.Variant == 10 || job.Variant == 9)
		{
			Game.Player.WantedLevel = Math.Max(Game.Player.WantedLevel, 3);
		}
		if (job.Variant == 1 && supplyCar != null)
		{
			fragileStart = (int)supplyCar.BodyHealth;
		}
		Notification.PostTicker((job.FactoryType == 2) ? T("BRS_WS_UTXT0", "Хорошее начало, сырьё у вас. Теперь везите его на ферму.") : "Сырьё у вас. Везите на производство.", isImportant: true);
	}

	private void TickSteal(PlayerState state, Action save)
	{
		Ped character = Game.Player.Character;
		McFactoryCatalog.Site site = McFactoryCatalog.Factories[job.FactoryType].Sites[job.Location];
		bool flag = McSales.StealByVehicle(job.Variant);
		if (flag && supplyCar != null && (!supplyCar.Exists() || supplyCar.IsDead))
		{
			Finish(state, McSales.Outcome.Failed, save, T("BRS_DEST", "Сырьё уничтожено"));
			return;
		}
		if (job.Stage == 0)
		{
			if (job.Variant == 9)
			{
				if (supplyCar == null)
				{
					if (Game.Player.WantedLevel >= 1)
					{
						if (stealTimerAt == 0)
						{
							stealTimerAt = Game.GameTime + 45000;
						}
					}
					else
					{
						stealTimerAt = 0;
					}
					Screen.ShowSubtitle((Game.Player.WantedLevel >= 1) ? T("BRS_KPWANTD", "Держите уровень розыска, пока не появится сырьё.") : T("BRS_LURE_GWTD", "Получите уровень розыска."), 200);
					if (stealTimerAt == 0 || Game.GameTime <= stealTimerAt)
					{
						return;
					}
					SupplyVan("policet", World.GetNextPositionOnStreet(character.Position + character.ForwardVector * 120f), character.Heading + 180f);
					if (supplyCar != null)
					{
						Ped ped = supplyCar.CreatePedOnSeat(VehicleSeat.Driver, new Model("s_m_y_cop_01"));
						if (ped != null)
						{
							ped.Weapons.Give(WeaponHash.Pistol, 100, equipNow: false, isAmmoLoaded: true);
							Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, ped.Handle, supplyCar.Handle, 20f, 786468);
							kit.Enemies.Add(ped);
						}
					}
				}
				else if (character.IsInVehicle(supplyCar))
				{
					Collected(state, save);
				}
				return;
			}
			if (!targetSpawned && character.Position.DistanceTo(target) < 220f)
			{
				SpawnTarget();
			}
			if (!targetSpawned)
			{
				return;
			}
			if (flag)
			{
				if (supplyCar != null && character.IsInVehicle(supplyCar))
				{
					Collected(state, save);
				}
				return;
			}
			switch (job.Variant)
			{
			case 4:
				if (crate == null && carrier != null && carrier.Exists() && carrier.IsDead)
				{
					Package(carrier.Position);
				}
				break;
			case 12:
				if (crate == null && kit.AliveEnemies() == 0)
				{
					Package(target);
				}
				break;
			case 6:
			{
				for (int num = boxes.Count - 1; num >= 0; num--)
				{
					Prop prop = boxes[num];
					if (prop == null || !prop.Exists() || prop.Health < prop.MaxHealth || Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, prop.Handle, character.Handle, true))
					{
						Vector3 at = ((prop != null && prop.Exists()) ? prop.Position : target);
						if (prop != null && prop.Exists())
						{
							if (prop.AttachedBlip != null)
							{
								prop.AttachedBlip.Delete();
							}
							prop.Delete();
						}
						boxes.RemoveAt(num);
						if (crate == null && (boxes.Count == 0 || random.Next(boxes.Count + 1) == 0))
						{
							Package(at);
						}
						else if (crate == null)
						{
							Notification.PostTicker("В этом ящике пусто.", isImportant: true);
						}
					}
				}
				break;
			}
			case 5:
				if (crate == null && contact != null && contact.Exists() && character.Position.DistanceTo(contact.Position) < 3f && !character.IsInVehicle())
				{
					Package(contact.Position + contact.ForwardVector);
					if (contact.AttachedBlip != null)
					{
						contact.AttachedBlip.Delete();
					}
					kit.ChaserWave(character.Position, "cavalcade", 2, 3, Cartel, WeaponHash.MicroSMG);
					Notification.PostTicker("Связной передал сырьё. За вами хвост — уходите.", isImportant: true);
				}
				break;
			case 11:
				if (!(contact != null) || !contact.Exists() || stealRevealed)
				{
					break;
				}
				if (contact.IsDead)
				{
					Finish(state, McSales.Outcome.Failed, save, T("BRS_INTKILL", "Цель убита до того, как нашли сырьё"));
					return;
				}
				if (Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, contact.Handle, character.Handle, true))
				{
					stealMeter += 15;
					Function.Call(Hash.CLEAR_ENTITY_LAST_DAMAGE_ENTITY, contact.Handle);
				}
				if (character.Position.DistanceTo(contact.Position) < 12f)
				{
					if (Game.Player.IsTargeting(contact))
					{
						stealMeter++;
					}
					if (character.IsShooting)
					{
						stealMeter += 2;
					}
				}
				Screen.ShowSubtitle("Запугивание: " + Math.Min(100, stealMeter / 3) + "%", 200);
				if (stealMeter >= 300)
				{
					stealRevealed = true;
					if (contact.AttachedBlip != null)
					{
						contact.AttachedBlip.Delete();
					}
					Vector3[] array = Points();
					Package((array.Length > 1) ? array[array.Length - 1] : (target + new Vector3(15f, 0f, 0f)));
					Notification.PostTicker("Цель сдала место. Заберите сырьё.", isImportant: true);
				}
				break;
			case 14:
				if (crate == null && stealTimerAt == 0 && character.Position.DistanceTo(target) < 40f)
				{
					GssiHint.Frame("~INPUT_CONTEXT~ Бросить сигнальную ракету");
					if (Game.IsControlJustPressed(Control.Context) || (character.IsShooting && character.Weapons.Current.Hash == WeaponHash.Flare))
					{
						stealTimerAt = Game.GameTime + 12000;
						Notification.PostTicker("Самолёт увидел сигнал. Ждите сброса.", isImportant: true);
					}
				}
				if (crate == null && stealTimerAt != 0 && Game.GameTime > stealTimerAt)
				{
					Package(target);
				}
				break;
			case 7:
			{
				for (int num = vans.Count - 1; num >= 0; num--)
				{
					Vehicle vehicle = vans[num];
					if (vehicle == null || !vehicle.Exists() || vehicle.IsDead || vehicle.EngineHealth <= 0f || Function.Call<bool>(Hash.IS_VEHICLE_DOOR_DAMAGED, vehicle.Handle, 2) || Function.Call<bool>(Hash.IS_VEHICLE_DOOR_DAMAGED, vehicle.Handle, 3))
					{
						Vector3 at = ((vehicle != null && vehicle.Exists()) ? (vehicle.Position - vehicle.ForwardVector * 5f) : target);
						if (vehicle != null && vehicle.Exists() && vehicle.AttachedBlip != null)
						{
							vehicle.AttachedBlip.Delete();
						}
						vans.RemoveAt(num);
						if (crate == null && (vans.Count == 0 || (job.Seed + num) % 2 == 0))
						{
							Package(at);
						}
						else if (crate == null)
						{
							Notification.PostTicker("В этом грузовике сырья нет.", isImportant: true);
						}
					}
				}
				break;
			}
			}
			if (crate != null && crate.Exists() && character.Position.DistanceTo(crate.Position) < 2f && !character.IsInVehicle())
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Забрать сырьё");
				if (Game.IsControlJustPressed(Control.Context))
				{
					crate.Delete();
					crate = null;
					Collected(state, save);
				}
			}
			return;
		}
		if (job.Variant == 1 && supplyCar != null && fragileStart >= 0)
		{
			int num2 = fragileStart - (int)supplyCar.BodyHealth;
			GssiHint.Frame("Сырьё: " + Math.Max(0, 100 - num2 * 100 / 400) + "%");
			if (num2 >= 400)
			{
				Finish(state, McSales.Outcome.Failed, save, T("BRS_DEST", "Сырьё уничтожено"));
				return;
			}
		}
		if (wavesSent < 3 && Game.GameTime >= nextWaveAt && character.Position.DistanceTo(site.DeliverySpawn) > 300f && job.Variant != 9 && job.Variant != 10)
		{
			kit.ChaserWave(character.Position, "daemon", 2, 1, Lost, WeaponHash.Pistol);
			wavesSent++;
			nextWaveAt = Game.GameTime + 80000;
		}
		float num3 = ((flag && supplyCar != null) ? supplyCar.Position : character.Position).DistanceTo(site.DeliverySpawn);
		if (num3 < 50f)
		{
			World.DrawMarker(MarkerType.Cylinder, site.DeliverySpawn - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(5f, 5f, 1.2f), Color.FromArgb(110, 240, 200, 80));
		}
		bool flag2 = ((flag && supplyCar != null) ? (supplyCar.Speed < 2f) : (!character.IsInVehicle() || character.CurrentVehicle.Speed < 2f));
		if (num3 < 7f && flag2)
		{
			if (Game.Player.WantedLevel > 0)
			{
				Screen.ShowSubtitle(T("BYCB_CLY_LSC0", "Оторвитесь от полиции."), 200);
			}
			else
			{
				Finish(state, McSales.Outcome.Completed, save, null);
			}
		}
	}

	private void Finish(PlayerState state, McSales.Outcome outcome, Action save, string why)
	{
		McSales.Job job = this.job;
		state.Bank = Game.Player.Money;
		bool flag;
		try
		{
			flag = McSales.TryFinish(state, job, outcome, save);
		}
		catch (Exception ex)
		{
			GssiLog.Write("MC mission could not be finalized: " + ex.Message);
			return;
		}
		if (!flag)
		{
			GssiLog.Write("MC mission state mismatch: " + job.BusinessId);
		}
		Game.Player.Money = (int)Math.Min(2147483647L, Math.Max(0L, state.Bank));
		if (job.Kind == 0)
		{
			if (outcome == McSales.Outcome.CanceledBeforeSpawn)
			{
				Notification.PostTicker("~r~Транспорт не загрузился. Товар остался на складе.", isImportant: true);
			}
			else
			{
				Notification.PostTicker(((job.Earned > 0) ? "~g~" : "~r~") + "Продажа завершена~s~: $" + job.Earned.ToString("N0") + ((why != null) ? (" (" + why + ")") : ""), isImportant: true);
			}
		}
		else if (outcome == McSales.Outcome.Completed)
		{
			Notification.PostTicker("~g~Сырьё доставлено~s~: +" + job.Units + "%", isImportant: true);
		}
		else
		{
			Notification.PostTicker("~r~Добыча сырья провалена~s~" + ((why != null) ? (": " + why) : ""), isImportant: true);
		}
		GssiLog.Write(string.Concat("mc mission end ", job.BusinessId, " kind ", job.Kind, " ", outcome, " earned ", job.Earned));
		Cleanup();
	}

	internal void Cleanup()
	{
		if (dropBlip != null && dropBlip.Exists())
		{
			dropBlip.Delete();
		}
		if (targetBlip != null && targetBlip.Exists())
		{
			targetBlip.Delete();
		}
		for (int i = 0; i < cars.Length; i++)
		{
			Release(i);
		}
		if (supplyCar != null && supplyCar.Exists())
		{
			if (supplyCar.AttachedBlip != null && supplyCar.AttachedBlip.Exists())
			{
				supplyCar.AttachedBlip.Delete();
			}
			supplyCar.IsPersistent = false;
			supplyCar.MarkAsNoLongerNeeded();
		}
		kit.Clear(deleteVehicles: true);
		cars = new Vehicle[0];
		drops = new List<Vector3>[0];
		foreach (Vehicle van in vans)
		{
			if (van != null && van.Exists() && van.AttachedBlip != null)
			{
				van.AttachedBlip.Delete();
			}
		}
		vans.Clear();
		boxes.Clear();
		if (contact != null && contact.Exists())
		{
			if (contact.AttachedBlip != null)
			{
				contact.AttachedBlip.Delete();
			}
			contact.MarkAsNoLongerNeeded();
		}
		contact = null;
		stealLoc = -1;
		dropBlip = null;
		targetBlip = null;
		supplyCar = null;
		crate = null;
		carrier = null;
		job = null;
		driving = false;
		targetSpawned = false;
		wavesSent = 0;
		dropBlipVehicle = -1;
	}
}
