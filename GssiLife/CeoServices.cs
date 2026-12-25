using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

public sealed class CeoServices
{
	internal struct CeoVehicle
	{
		public string Model;

		public string Name;

		public int Price;

		public bool Air;

		public CeoVehicle(string m, string n, int p, bool air)
		{
			Model = m;
			Name = n;
			Price = p;
			Air = air;
		}
	}

	internal const int BribePrice = 15000;

	internal const int BribeMs = 120000;

	internal const int GhostPrice = 12000;

	internal const int GhostMs = 180000;

	internal const int AbilityCooldownMs = 600000;

	internal const int HeliRidePrice = 5000;

	internal const int CooldownMs = 120000;

	internal static readonly CeoVehicle[] Vehicles = new CeoVehicle[14]
	{
		new CeoVehicle("baller6", "Baller LE LWB (бронированный)", 5000, air: false),
		new CeoVehicle("cognoscenti2", "Cognoscenti (бронированный)", 5000, air: false),
		new CeoVehicle("schafter6", "Schafter LWB (бронированный)", 5000, air: false),
		new CeoVehicle("xls2", "XLS (бронированный)", 5000, air: false),
		new CeoVehicle("limo2", "Лимузин с турелью", 20000, air: false),
		new CeoVehicle("rumpo3", "Rumpo Custom", 7000, air: false),
		new CeoVehicle("brickade", "Brickade", 9000, air: false),
		new CeoVehicle("stretch", "Stretch", 0, air: false),
		new CeoVehicle("patriot2", "Patriot Stretch", 0, air: false),
		new CeoVehicle("superd", "Super Diamond", 5000, air: false),
		new CeoVehicle("volatus", "Volatus", 10000, air: true),
		new CeoVehicle("supervolito", "SuperVolito", 10000, air: true),
		new CeoVehicle("buzzard", "Buzzard (боевой)", 25000, air: true),
		new CeoVehicle("havok", "Havok", 5000, air: true)
	};

	internal static readonly CeoVehicle ChauffeurCar = new CeoVehicle("schafter6", "Schafter LWB (бронированный)", 20000, air: false);

	private readonly ObjectPool pool;

	private readonly NativeMenu menu = new NativeMenu("GSSI · CEO", "Услуги организации");

	private readonly NativeMenu carsMenu = new NativeMenu("GSSI · CEO", "Машины", "Наземный транспорт: подъедет к дороге рядом.");

	private readonly NativeMenu airMenu = new NativeMenu("GSSI · CEO", "Вертолёты", "Подлетит и сядет рядом.");

	private readonly NativeMenu lawMenu = new NativeMenu("GSSI · CEO", "Защита от полиции", "Подкуп властей и невидимость для полиции.");

	private readonly Random rng = new Random();

	private PlayerState state;

	private Vehicle ceoCar;

	private Ped driver;

	private Blip carBlip;

	private bool chauffeured;

	private bool heliRide;

	private bool rideMoving;

	private HeliTaxi taxi;

	private Chauffeur chauffeur;

	private bool rideUsed;

	private bool leaving;

	private int leaveUntil;

	private int nextVehicleAt;

	private int bribeUntil;

	private int ghostUntil;

	private int bribeNext;

	private int ghostNext;

	public Action OpenSpecialVehicles;

	public Action OpenVipWork;

	public CeoServices(ObjectPool pool)
	{
		this.pool = pool;
		pool.Add(menu);
		pool.Add(carsMenu);
		pool.Add(airMenu);
		pool.Add(lawMenu);
	}

	internal bool ManagesVehicle(Vehicle v)
	{
		return v != null && ceoCar != null && v == ceoCar;
	}

	private static bool OwnsOffice(PlayerState s)
	{
		if (s == null)
		{
			return false;
		}
		foreach (BusinessState value in s.Businesses.Values)
		{
			if (value.Owned && value.Category == "ceo_office")
			{
				return true;
			}
		}
		return false;
	}

	private bool Pay(int price)
	{

		if (!BusinessBank.Spend(BusinessBank.CeoId, price, "Услуги CEO (помощник)"))
		{
			Notification.PostTicker("~r~Не хватает денег в сейфе CEO.", isImportant: true);
			return false;
		}
		return true;
	}

	private static string ShortName(string n)
	{
		int i = n.IndexOf(" (", StringComparison.Ordinal);
		return (i > 0) ? n.Substring(0, i) : n;
	}

	private static string NoteOf(string n)
	{
		int i = n.IndexOf(" (", StringComparison.Ordinal);
		return (i > 0) ? (char.ToUpper(n[i + 2]) + n.Substring(i + 3).TrimEnd(')') + ". ") : "";
	}

	private static string PriceText(int price)
	{
		return (price <= 0) ? "бесплатно" : ("$" + price.ToString("N0"));
	}

	private void CloseAll()
	{
		carsMenu.Visible = false;
		airMenu.Visible = false;
		lawMenu.Visible = false;
		menu.Visible = false;
	}

	public void Open(PlayerState s)
	{
		state = s;
		if (!OwnsOffice(s))
		{
			Notification.PostTicker("Услуги CEO доступны после покупки офиса.", isImportant: true);
			return;
		}
		CloseAll();
		menu.Clear();
		carsMenu.Clear();
		airMenu.Clear();
		lawMenu.Clear();
		int num = nextVehicleAt - Game.GameTime;
		CeoVehicle[] vehicles = Vehicles;
		for (int i = 0; i < vehicles.Length; i++)
		{
			CeoVehicle ceoVehicle = vehicles[i];
			CeoVehicle sel = ceoVehicle;
			NativeItem nativeItem = new NativeItem(ShortName(ceoVehicle.Name), NoteOf(ceoVehicle.Name) + (ceoVehicle.Air ? "Подлетит и сядет рядом." : "Подъедет к ближайшей дороге."));
			nativeItem.AltTitle = PriceText(ceoVehicle.Price);
			nativeItem.Enabled = num <= 0;
			nativeItem.Activated += delegate
			{
				CloseAll();
				RequestVehicle(sel, withDriver: false);
			};
			(ceoVehicle.Air ? airMenu : carsMenu).Add(nativeItem);
		}
		menu.AddSubMenu(carsMenu);
		menu.AddSubMenu(airMenu);
		NativeItem nativeItem2 = new NativeItem("Личный водитель", "Бронированный Schafter LWB с водителем. Backspace — старт / стоп, Enter — быстрее; без метки едет к офису.");
		nativeItem2.AltTitle = PriceText(ChauffeurCar.Price);
		nativeItem2.Enabled = true;
		nativeItem2.Activated += delegate
		{
			CloseAll();
			nextVehicleAt = 0;
			RequestVehicle(ChauffeurCar, withDriver: true);
		};
		menu.Add(nativeItem2);
		NativeItem nativeItem3 = new NativeItem("Вертолёт с пилотом", "SuperVolito с пилотом. Метка на карте и Shift — полетели, Ctrl — стоп, H — в офис; у метки можно прыгнуть с парашютом.");
		nativeItem3.AltTitle = PriceText(HeliRidePrice);
		nativeItem3.Enabled = true;
		nativeItem3.Activated += delegate
		{
			CloseAll();
			nextVehicleAt = 0;
			RequestHeliRide();
		};
		menu.Add(nativeItem3);
		if (num > 0)
		{
			menu.Add(new NativeItem("Следующая машина", "Новую машину можно заказать не раньше, чем через это время.")
			{
				AltTitle = (num / 60000) + ":" + (num / 1000 % 60).ToString("00"),
				Enabled = false
			});
		}
		if (ceoCar != null && ceoCar.Exists())
		{
			NativeItem nativeItem4 = new NativeItem("Отпустить машину", "Машина CEO уедет, метка исчезнет.");
			nativeItem4.Activated += delegate
			{
				CloseAll();
				Dismiss();
			};
			menu.Add(nativeItem4);
		}
		NativeItem nativeItem7 = new NativeItem("Подкуп властей", "Снимает розыск и не даёт полиции искать вас 2 минуты.");
		nativeItem7.AltTitle = PriceText(BribePrice);
		nativeItem7.Enabled = Game.GameTime >= bribeUntil && Game.GameTime >= bribeNext;
		nativeItem7.Activated += delegate
		{
			if (Pay(15000))
			{
				CloseAll();
				bribeUntil = Game.GameTime + 120000;
				bribeNext = Game.GameTime + 600000;
				Game.Player.WantedLevel = 0;
				Notification.PostTicker("~b~Подкуп властей~s~: полиция не ищет вас 2 минуты.", isImportant: true);
				GssiLog.Write("ceo: bribe authorities");
			}
		};
		lawMenu.Add(nativeItem7);
		NativeItem nativeItem8 = new NativeItem("Призрачная организация", "3 минуты вас нет на радаре, полиция вас не видит.");
		nativeItem8.AltTitle = PriceText(GhostPrice);
		nativeItem8.Enabled = Game.GameTime >= ghostUntil && Game.GameTime >= ghostNext;
		nativeItem8.Activated += delegate
		{
			if (Pay(12000))
			{
				CloseAll();
				ghostUntil = Game.GameTime + 180000;
				ghostNext = Game.GameTime + 600000;
				Notification.PostTicker("~b~Призрачная организация~s~: 3 минуты вне радара.", isImportant: true);
				GssiLog.Write("ceo: ghost organization");
			}
		};
		lawMenu.Add(nativeItem8);
		menu.AddSubMenu(lawMenu);
		if (OpenVipWork != null)
		{
			NativeItem nativeItem5 = new NativeItem("VIP-работа", "Охота за головами, Экскурсовод, Враждебное поглощение, Возврат имущества.");
			nativeItem5.Activated += delegate
			{
				CloseAll();
				OpenVipWork();
			};
			menu.Add(nativeItem5);
		}
		if (OpenSpecialVehicles != null)
		{
			NativeItem nativeItem6 = new NativeItem("Спецтранспорт", "Склад автомобилей: купить и подать спецтранспорт, задания Special Vehicle Work.");
			nativeItem6.Activated += delegate
			{
				CloseAll();
				OpenSpecialVehicles();
			};
			menu.Add(nativeItem6);
		}
		menu.Visible = true;
	}

	private void RequestVehicle(CeoVehicle v, bool withDriver)
	{
		if (!Pay(v.Price))
		{
			return;
		}
		Dismiss();
		Ped character = Game.Player.Character;
		Model model = new Model(v.Model);
		if (!model.IsInCdImage || !model.Request(5000))
		{
			BusinessBank.Deposit(BusinessBank.CeoId, v.Price, "Услуги CEO: возврат");
			Notification.PostTicker("~r~Машина недоступна.", isImportant: true);
			return;
		}
		float heading = character.Heading;
		if (SpawnSpots.InClosedInterior(character))
		{
			BusinessBank.Deposit(BusinessBank.CeoId, v.Price, "Услуги CEO: возврат");
			model.MarkAsNoLongerNeeded();
			Notification.PostTicker("Помощник: «Выйдите на улицу, босс, — сюда машину не подать».", isImportant: true);
			return;
		}
		Vector3 vector = ((!v.Air) ? SpawnSpots.Car(character.Position, out heading) : SpawnSpots.Heli(character.Position));
		bool flag = v.Air && OfficeWorld.CarPadIndex(character.Position) >= 0;
		ceoCar = World.CreateVehicle(model, vector, heading);
		MissionCar.Mark(ceoCar);
		model.MarkAsNoLongerNeeded();
		if (ceoCar == null || !ceoCar.Exists())
		{
			BusinessBank.Deposit(BusinessBank.CeoId, v.Price, "Услуги CEO: возврат");
			ceoCar = null;
			Notification.PostTicker("~r~Не удалось подать машину.", isImportant: true);
			return;
		}
		ceoCar.IsPersistent = true;
		Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, ceoCar, 5f);
		ceoCar.PlaceOnGround();
		carBlip = ceoCar.AddBlip();
		if (carBlip != null)
		{
			carBlip.Color = BlipColor.Blue;
			carBlip.Name = "Машина CEO";
		}
		nextVehicleAt = Game.GameTime + 120000;
		chauffeured = withDriver;
		heliRide = false;
		rideMoving = false;
		if (withDriver)
		{
			chauffeur = Chauffeur.Create(ceoCar, visibleDriver: true, OfficeHome);
			driver = ((chauffeur != null) ? chauffeur.Driver : null);
		}
		GssiLog.Write("ceo: vehicle " + v.Model + (withDriver ? " with driver" : "") + " at " + vector);
		PutPlayerIn(withDriver ? VehicleSeat.LeftRear : VehicleSeat.Driver);
		Notification.PostTicker("Помощник: «" + v.Name + (withDriver ? " с водителем" : "") + (flag ? " ждёт вас на крыше офиса»." : " ждёт вас рядом»."), isImportant: true);
	}

	private int OwnedOffice()
	{
		if (state == null)
		{
			return -1;
		}
		foreach (BusinessState value in state.Businesses.Values)
		{
			if (value.Owned && value.Category == "ceo_office")
			{
				return value.Location;
			}
		}
		return -1;
	}

	private Vector3 OfficeHome()
	{
		int num = OwnedOffice();
		return (num < 0) ? Vector3.Zero : OfficeWorld.StreetOf(num);
	}

	private void RequestHeliRide()
	{
		if (!Pay(5000))
		{
			return;
		}
		Dismiss();
		Ped character = Game.Player.Character;
		if (SpawnSpots.InClosedInterior(character))
		{
			BusinessBank.Deposit(BusinessBank.CeoId, 5000, "Услуги CEO: возврат");
			Notification.PostTicker("Помощник: «Выйдите на улицу, босс».", isImportant: true);
			return;
		}
		bool flag = OfficeWorld.CarPadIndex(character.Position) >= 0;
		Vector3 vector = SpawnSpots.Heli(character.Position);
		taxi = HeliTaxi.Create(vector, character.Heading, () => OfficeWorld.RoofPadOf(OwnedOffice()));
		if (taxi == null)
		{
			BusinessBank.Deposit(BusinessBank.CeoId, 5000, "Услуги CEO: возврат");
			Notification.PostTicker("~r~Не удалось вызвать вертолёт.", isImportant: true);
			return;
		}
		ceoCar = taxi.Heli;
		driver = taxi.Pilot;
		carBlip = ceoCar.AddBlip();
		if (carBlip != null)
		{
			carBlip.Sprite = BlipSprite.HelicopterAnimated;
			carBlip.Color = BlipColor.White;
			carBlip.Name = ((Game.GetLocalizedString("HTX_BLIP") == "NULL") ? "Вертолёт" : Game.GetLocalizedString("HTX_BLIP"));
		}
		chauffeured = true;
		heliRide = true;
		rideMoving = false;
		nextVehicleAt = Game.GameTime + 120000;
		GssiLog.Write("ceo: heli ride at " + vector);
		PutPlayerIn(VehicleSeat.Passenger);
		Notification.PostTicker("Помощник: «Вертолёт с пилотом ждёт вас" + (flag ? " на крыше офиса" : " рядом") + "».", isImportant: true);
	}

	private void PutPlayerIn(VehicleSeat seat)
	{
		Ped character = Game.Player.Character;
		if (ceoCar == null || !ceoCar.Exists() || character == null || !character.Exists() || character.IsDead)
		{
			return;
		}
		if (!ceoCar.IsSeatFree(seat))
		{
			VehicleSeat[] array = new VehicleSeat[4]
			{
				VehicleSeat.LeftRear,
				VehicleSeat.RightRear,
				VehicleSeat.Passenger,
				VehicleSeat.Driver
			};
			VehicleSeat[] array2 = array;
			foreach (VehicleSeat vehicleSeat in array2)
			{
				if (ceoCar.IsSeatFree(vehicleSeat))
				{
					seat = vehicleSeat;
					break;
				}
			}
		}
		GTA.UI.Screen.FadeOut(500);
		Script.Wait(600);
		try
		{
			if (character.IsInVehicle())
			{
				character.Task.WarpOutOfVehicle(character.CurrentVehicle);
			}
			character.SetIntoVehicle(ceoCar, seat);
			Script.Wait(300);
		}
		finally
		{
			GTA.UI.Screen.FadeIn(700);
		}
		GssiLog.Write(string.Concat("ceo: player seated ", seat, " in ", ceoCar.Model.Hash));
	}

	private void SpawnDriver(string model, VehicleSeat seat)
	{
		Model model2 = new Model(model);
		if (model2.Request(3000))
		{
			driver = ceoCar.CreatePedOnSeat(seat, model2);
			model2.MarkAsNoLongerNeeded();
			if (!(driver == null))
			{
				driver.IsPersistent = true;
				driver.BlockPermanentEvents = true;
				driver.CanBeDraggedOutOfVehicle = false;
				Function.Call(Hash.SET_PED_KEEP_TASK, driver, true);
			}
		}
	}

	private void Dismiss()
	{
		if (carBlip != null && carBlip.Exists())
		{
			carBlip.Delete();
		}
		carBlip = null;
		if (driver != null && driver.Exists())
		{
			driver.IsPersistent = false;
			driver.MarkAsNoLongerNeeded();
		}
		driver = null;
		if (ceoCar != null && ceoCar.Exists())
		{
			Ped character = Game.Player.Character;
			if (character != null && character.IsInVehicle(ceoCar))
			{
				ceoCar.IsPersistent = false;
				ceoCar.MarkAsNoLongerNeeded();
			}
			else
			{
				ceoCar.Delete();
			}
		}
		if (taxi != null && !taxi.Leaving)
		{
			taxi.Delete();
		}
		taxi = null;
		chauffeur = null;
		ceoCar = null;
		chauffeured = false;
		heliRide = false;
		rideMoving = false;
		rideUsed = false;
		leaving = false;
	}

	public void Tick(PlayerState s)
	{
		state = s;
		int gameTime = Game.GameTime;
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return;
		}
		if (gameTime < bribeUntil)
		{
			if (Game.Player.WantedLevel > 0)
			{
				Game.Player.WantedLevel = 0;
			}
			Function.Call(Hash.SET_MAX_WANTED_LEVEL, 0);
		}
		else if (bribeUntil != 0)
		{
			bribeUntil = 0;
			Function.Call(Hash.SET_MAX_WANTED_LEVEL, 5);
			Notification.PostTicker("Подкуп властей закончился.", isImportant: true);
		}
		if (gameTime < ghostUntil)
		{
			Function.Call(Hash.SET_POLICE_IGNORE_PLAYER, Game.Player, true);
			Function.Call(Hash.SET_EVERYONE_IGNORE_PLAYER, Game.Player, true);
		}
		else if (ghostUntil != 0)
		{
			ghostUntil = 0;
			Function.Call(Hash.SET_POLICE_IGNORE_PLAYER, Game.Player, false);
			Function.Call(Hash.SET_EVERYONE_IGNORE_PLAYER, Game.Player, false);
			Notification.PostTicker("Призрачная организация закончилась — вы снова на радаре.", isImportant: true);
		}
		TickRide(character);
	}

	private void TickRide(Ped me)
	{
		if (ceoCar == null)
		{
			return;
		}
		if (!ceoCar.Exists() || ceoCar.IsDead || me.IsDead)
		{
			Dismiss();
			return;
		}
		bool flag = me.IsInVehicle(ceoCar);
		if (flag && chauffeured)
		{
			rideUsed = true;
		}
		if (leaving)
		{
			if (flag)
			{
				leaving = false;
			}
			else if (Game.GameTime > leaveUntil || me.Position.DistanceTo(ceoCar.Position) > 150f)
			{
				GssiLog.Write("ceo: vehicle left");
				Dismiss();
			}
		}
		else if (!flag && me.Position.DistanceTo(ceoCar.Position) > 150f)
		{
			GssiLog.Write("ceo: vehicle abandoned, removed");
			Dismiss();
		}
		else
		{
			if (!chauffeured)
			{
				return;
			}
			if (driver == null || !driver.Exists() || driver.IsDead)
			{
				chauffeured = false;
				return;
			}
			if (heliRide && taxi != null)
			{
				if (!taxi.Tick(me))
				{
					Dismiss();
					return;
				}
				if (taxi.Leaving && !flag)
				{
					leaving = true;
					leaveUntil = Game.GameTime + 40000;
					if (carBlip != null && carBlip.Exists())
					{
						carBlip.Delete();
					}
					carBlip = null;
					return;
				}
				if (flag)
				{
					return;
				}
			}
			if (!flag && rideUsed)
			{
				leaving = true;
				rideMoving = false;
				leaveUntil = Game.GameTime + 40000;
				if (carBlip != null && carBlip.Exists())
				{
					carBlip.Delete();
				}
				carBlip = null;
				if (chauffeur != null)
				{
					chauffeur.DriveAway();
				}
				GssiLog.Write("ceo: drop-off done, vehicle leaving");
				return;
			}
			if (!flag)
			{
				rideMoving = false;
				if (!(me.Position.DistanceTo(ceoCar.Position) < 7f))
				{
					return;
				}
				GssiHint.Frame("~INPUT_ENTER~ Сесть " + (heliRide ? "в вертолёт" : "назад"));
				Game.DisableControlThisFrame(Control.Enter);
				if (Game.IsControlJustPressed(Control.Enter) || Game.IsControlJustPressed(Control.Context) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 23))
				{
					VehicleSeat vehicleSeat = ((!heliRide) ? (ceoCar.IsSeatFree(VehicleSeat.LeftRear) ? VehicleSeat.LeftRear : VehicleSeat.RightRear) : VehicleSeat.Passenger);
					if (heliRide && !ceoCar.IsSeatFree(VehicleSeat.Passenger))
					{
						vehicleSeat = VehicleSeat.LeftRear;
					}
					me.Task.EnterVehicle(ceoCar, vehicleSeat, 10000, 1f, EnterVehicleFlags.None);
					GssiLog.Write("ceo: boarding seat " + vehicleSeat);
				}
				return;
			}
			if (chauffeur != null)
			{
				chauffeur.Tick(me);
				if (chauffeur.Fled)
				{
					chauffeured = false;
				}
				return;
			}
			if (!rideMoving)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ " + (heliRide ? "Лететь к метке" : "Ехать к метке") + "  ~INPUT_VEH_EXIT~ Выйти");
			}
			else
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Остановиться");
			}
			if (!Game.IsControlJustPressed(Control.Context))
			{
				return;
			}
			if (rideMoving)
			{
				rideMoving = false;
				if (heliRide)
				{
					Vector3 position = ceoCar.Position;
					Function.Call(Hash.TASK_HELI_MISSION, driver, ceoCar, 0, 0, position.X, position.Y, World.GetGroundHeight(new Vector3(position.X, position.Y, position.Z)), 20, 10f, 5f, -1f, 0, 0, -1f, 32);
				}
				else
				{
					Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, driver, ceoCar, 1, 3000);
				}
				return;
			}
			if (!Game.IsWaypointActive)
			{
				Notification.PostTicker("Поставьте метку на карте.", isImportant: true);
				return;
			}
			Vector3 waypointPosition = World.WaypointPosition;
			rideMoving = true;
			if (heliRide)
			{
				float groundHeight = World.GetGroundHeight(new Vector3(waypointPosition.X, waypointPosition.Y, 1000f));
				Function.Call(Hash.TASK_HELI_MISSION, driver, ceoCar, 0, 0, waypointPosition.X, waypointPosition.Y, groundHeight, 4, 40f, 10f, -1f, 80, 40, -1f, 32);
				GssiLog.Write("ceo: heli ride to " + waypointPosition);
			}
			else
			{
				waypointPosition = World.GetNextPositionOnStreet(waypointPosition);
				driver.Task.DriveTo(ceoCar, waypointPosition, 8f, 25f);
				GssiLog.Write("ceo: chauffeur to " + waypointPosition);
			}
		}
	}

	public void Cleanup()
	{
		Dismiss();
		if (ghostUntil != 0)
		{
			Function.Call(Hash.SET_POLICE_IGNORE_PLAYER, Game.Player, false);
			Function.Call(Hash.SET_EVERYONE_IGNORE_PLAYER, Game.Player, false);
		}
		if (bribeUntil != 0)
		{
			Function.Call(Hash.SET_MAX_WANTED_LEVEL, 5);
		}
	}
}
