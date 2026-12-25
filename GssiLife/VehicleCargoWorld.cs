using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

public sealed class VehicleCargoWorld
{
	private const string Ipl = "imp_impexp_interior_placement_interior_1_impexp_intwaremed_milo_";

	internal static readonly Vector3[] Entrances = new Vector3[9]
	{
		new Vector3(1001.701f, -1859.269f, 29.88f),
		new Vector3(1763.221f, -1654.817f, 111.6f),
		new Vector3(144.3986f, -3002.219f, 6.03f),
		new Vector3(-1156.016f, -2174.042f, 12.21f),
		new Vector3(-512.1462f, -2198.591f, 5.39f),
		new Vector3(-66.34f, -1827.459f, 25.9f),
		new Vector3(804.2842f, -2224.391f, 28.4f),
		new Vector3(-634.8254f, -1780.845f, 23f),
		new Vector3(1211.081f, -1262.385f, 34.22f)
	};

	private static readonly float[] EntranceHeading = new float[9] { 179f, -165f, 1f, 137f, -42f, -127.74f, 178.4f, 124f, 89f };

	private static readonly Vector3 Probe = new Vector3(994.5925f, -3002.594f, -39.64699f);

	private static readonly Vector3 Inside = new Vector3(970.171f, -2995.51f, -41f);

	private static readonly Vector3 Laptop = new Vector3(964.5682f, -3003.434f, -39.63f);

	private static readonly Vector3 DeskChairAt = new Vector3(964.656f, -3003.6f, -40.0309f);

	private readonly ChairSeat deskSeat = new ChairSeat("bkr_prop_clubhouse_offchair_01a", "ANIM@AMB@CLUBHOUSE@BOSS@MALE@");

	private static readonly Vector3 GarageLift = new Vector3(1006.8627f, -2997.7349f, -39.2055f);

	internal Action OpenBasement;

	private Blip garageBlip;

	private static readonly Vector3[] Slots = new Vector3[40]
	{
		new Vector3(978.292f, -2994.195f, -40.66f),
		new Vector3(978.292f, -3009.745f, -40.66f),
		new Vector3(986.012f, -2997.394f, -40.66f),
		new Vector3(986.642f, -2991.874f, -40.66f),
		new Vector3(991.082f, -2993.794f, -40.66f),
		new Vector3(995.312f, -2991.874f, -40.66f),
		new Vector3(1000.722f, -2989.944f, -40.66f),
		new Vector3(1000.722f, -2993.004f, -40.66f),
		new Vector3(1001.852f, -3003.064f, -40.66f),
		new Vector3(997.642f, -3004.954f, -40.66f),
		new Vector3(997.642f, -3008.154f, -40.66f),
		new Vector3(1001.852f, -3009.714f, -40.66f),
		new Vector3(997.642f, -3011.794f, -40.66f),
		new Vector3(993.142f, -3006.43f, -40.66f),
		new Vector3(954.75f, -3018.348f, -37.89f),
		new Vector3(1009.211f, -3026.794f, -40.66f),
		new Vector3(1004.051f, -3026.794f, -40.66f),
		new Vector3(998.456f, -3026.794f, -40.66f),
		new Vector3(993.247f, -3026.794f, -40.66f),
		new Vector3(1009.211f, -3026.794f, -37.89f),
		new Vector3(1004.051f, -3026.794f, -37.89f),
		new Vector3(998.456f, -3026.794f, -37.89f),
		new Vector3(993.247f, -3026.794f, -37.89f),
		new Vector3(980.072f, -3035.894f, -40.66f),
		new Vector3(976.05f, -3035.894f, -40.66f),
		new Vector3(971.828f, -3035.894f, -40.66f),
		new Vector3(967.728f, -3035.894f, -40.66f),
		new Vector3(963.46f, -3035.894f, -40.66f),
		new Vector3(959.4f, -3035.894f, -40.66f),
		new Vector3(954.75f, -3028.694f, -40.66f),
		new Vector3(954.75f, -3023.622f, -40.66f),
		new Vector3(954.75f, -3018.348f, -40.66f),
		new Vector3(980.072f, -3035.894f, -37.89f),
		new Vector3(976.05f, -3035.894f, -37.89f),
		new Vector3(971.828f, -3035.894f, -37.89f),
		new Vector3(967.728f, -3035.894f, -37.89f),
		new Vector3(963.46f, -3035.894f, -37.89f),
		new Vector3(959.422f, -3035.894f, -37.89f),
		new Vector3(954.75f, -3028.694f, -37.89f),
		new Vector3(954.75f, -3023.622f, -37.89f)
	};

	private static readonly float[] SlotHeading = new float[40]
	{
		180f, 0f, 230f, 0f, 180f, 0f, 270f, 90f, 180f, 90f,
		270f, 180f, 65f, 180f, -90f, 0f, 0f, 0f, 0f, 0f,
		0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -90f,
		-90f, -90f, 0f, 0f, 0f, 0f, 0f, 0f, -90f, -90f
	};

	private readonly ObjectPool pool;

	private readonly Action save;

	private readonly NativeMenu catalog = new NativeMenu("СекьюроСерв", "Склад автомобилей");

	private readonly NativeMenu laptop = new NativeMenu("Ad-Hawk Autos", "Экспорт");

	private readonly VehicleCargoScreen screen = new VehicleCargoScreen();

	private readonly Random rng = new Random();

	private readonly List<Vehicle> parked = new List<Vehicle>();

	private readonly List<Prop> covers = new List<Prop>();

	private PlayerState state;

	private Blip blip;

	private int blipLoc = -1;
	private int blipEntVer = -1;

	private bool inside;

	private bool armed = true;

	private int styleChoice;

	private Vehicle target;

	private int targetModel = -1;

	private int targetPlate;

	private Blip targetBlip;

	private bool targetTaken;

	private int nextSourceAt;

	private int nextSaleAt;

	private Vehicle saleCar;

	private int saleModel = -1;

	private int saleBuyer;

	private Vector3 saleDrop;

	private Blip saleBlip;

	private int saleDeadline;

	private readonly List<Ped> racers = new List<Ped>();

	private readonly List<Vehicle> racerCars = new List<Vehicle>();

	private int racersAt;

	private static readonly int[] StealVariants = new int[17]
	{
		0, 1, 2, 3, 4, 5, 6, 7, 9, 10,
		11, 12, 13, 14, 15, 16, 17
	};

	private static readonly string[] StealName = new string[18]
	{
		"Parked Car", "Moving Car", "Cargobob", "Drunk Driver", "Photo Shoot", "Picture Message", "Crime Scene", "Protected Car", "", "Mansion",
		"Car Meet", "Police Chase", "Eye in the Sky", "Bomb Defuse", "Lapped Race", "Stunt Man", "Race Driver", "Tail Vehicle"
	};

	private static readonly string[] StealInfo = new string[18]
	{
		"Машина стоит без присмотра. Заберите её.", "Машина в движении — владелец катается по городу. У вас 15 минут.", "Машина стоит на барже. Возьмите Cargobob (метка вертолёта), подцепите машину и привезите на склад.", "Владелец пьян и едет как попало. Остановите его, пока он не разбил машину.", "Машина на фотосъёмке. Вокруг люди и охрана.", "Есть только фото места. Найдите машину в отмеченном районе.", "Машина стоит на месте преступления, вокруг полиция.", "Машину охраняют вооружённые люди.", "", "Машина в гараже особняка, территорию охраняют.",
		"Машина на встрече автолюбителей. Найдите её по номеру — там несколько одинаковых.", "Машину угнал вор, за ним гонится полиция. Перехватите.", "Точное место неизвестно. Возьмите полицейский вертолёт и найдите машину с воздуха.", "В машине бомба. После старта держите скорость, пока её не обезвредят.", "Владелец отдаст машину тому, кто проедет его трассу. Пройдите все точки вовремя.", "Машина на съёмочной площадке, её готовят к трюку. Вокруг съёмочная группа и охрана.", "Машина у гонщика и его команды. Заберите её.", "Проследите за машиной до места стоянки и не дайте себя заметить."
	};

	private int sourceVariant;

	private int stealLoc;

	private int stealStage;

	private int stealTimer;

	private int stealSeenMs;

	private int stealCheckpoint;

	private int bombSlowSince;

	private int bombHeldMs;

	private int bombLastTick;

	private int stealDeadline;

	private bool bombArmed;

	private bool bombDefused;

	private bool stealPedsSpawned;

	private bool stealSpooked;

	private Ped thief;

	private Vehicle stealHeli;

	private Blip stealAreaBlip;

	private Vector3 stealCarPos;

	private readonly List<Ped> targetGuards = new List<Ped>();

	private readonly List<Vehicle> stealExtras = new List<Vehicle>();

	private bool remoteScreen;

	private readonly List<string> exportQueue = new List<string>();

	private int exportSold;

	private int exportBuyer;

	private int collection = -1;

	private bool collectionOk;

	private int salePayoutRetryAt;

	internal bool RemoteActive => remoteScreen && screen.Active;

	internal bool ManagesVehicle(Vehicle vehicle)
	{
		return vehicle == target || vehicle == saleCar || parked.Contains(vehicle) || racerCars.Contains(vehicle);
	}

	internal static VehicleCargoWorld Instance;

	internal void MarkSourced()
	{
		nextSourceAt = Game.GameTime + 180000;
	}

	public VehicleCargoWorld(ObjectPool pool, Action save)
	{
		Instance = this;
		this.pool = pool;
		this.save = save;
		pool.Add(catalog);
		pool.Add(laptop);
	}

	private BusinessState Wh()
	{
		foreach (BusinessState value in state.Businesses.Values)
		{
			if (value.Owned && value.Category == "vehicle_wh" && value.Location >= 0 && value.Location < 9)
			{
				return value;
			}
		}
		return null;
	}

	private List<string> Cars()
	{
		List<string> list = new List<string>();
		if (state.Data.TryGetValue("vcargo.cars", out var value) && value.Length > 0)
		{
			list.AddRange(value.Split(','));
		}
		return list;
	}

	private void SetCars(List<string> cars)
	{
		if (cars.Count == 0)
		{
			state.Data.Remove("vcargo.cars");
		}
		else
		{
			state.Data["vcargo.cars"] = string.Join(",", cars.ToArray());
		}
		save();
	}

	public void OpenCatalog(PlayerState s)
	{
		state = s;
		catalog.Clear();
		BusinessState businessState = Wh();
		if (businessState != null)
		{
			int count = Cars().Count;
			catalog.Add(new NativeItem("Ваш склад: " + VehicleCargoCore.WarehouseNames[businessState.Location], "Машин: " + count + "/" + 40)
			{
				Enabled = false
			});
			bool flag = Game.GameTime < nextSourceAt;
			NativeItem nativeItem = new NativeItem("Найти машину для склада", flag ? "Подождите — пауза между угонами 2,5 минуты" : "СекьюроСерв укажет машину; угоните и доставьте на склад");
			nativeItem.Enabled = target == null && saleCar == null && !flag && count < 40;
			nativeItem.Activated += delegate
			{
				catalog.Visible = false;
				StartSource();
			};
			catalog.Add(nativeItem);

			bool wf = LaptopExtras.FetchInfo(state, businessState, out _, out _, out int wcost);
			NativeItem workers = new NativeItem("Отправить рабочих угнать машину", wf ? "$" + wcost.ToString("N0") + ". Привезут на эвакуаторе одну машину на склад." : "Склад полон");
			workers.Enabled = wf;
			workers.Activated += delegate
			{
				GssiNotify.Result(null, LaptopExtras.DoFetch(state, businessState, save), null);
				catalog.Visible = false;
			};
			catalog.Add(workers);

			List<string> carsNow = Cars();
			for (int ci = 0; ci < carsNow.Count; ci++)
			{
				VehicleCargoCore.Decode(carsNow[ci], out int km, out int kp);
				int kIndex = ci, kModel = km, kPlate = kp;
				long keep = VehicleCargoCore.KeepPrice(km);
				NativeItem keepIt = new NativeItem("Купить себе: " + VehicleCargoCore.Labels[km] + " [" + VehicleCargoCore.Plates[km][kp] + "]", "Рыночная стоимость $" + VehicleCargoCore.MarketValue[km].ToString("N0") + ". Ваша цена $" + keep.ToString("N0") + ". Машина будет ждать у входа склада.", "$" + keep.ToString("N0"));
				keepIt.Enabled = saleCar == null && target == null;
				keepIt.Activated += delegate
				{
					catalog.Visible = false;
					KeepCar(businessState, kIndex, kModel, kPlate, keep);
				};
				catalog.Add(keepIt);

				long pay = VehicleCargoCore.Gross[VehicleCargoCore.RangeOf(km), 0];
				NativeItem expIt = new NativeItem("Рабочие экспортируют: " + VehicleCargoCore.Labels[km] + " [" + VehicleCargoCore.Plates[km][kp] + "]", "Ваши рабочие отвезут машину покупателю с охраной. Вы получите $" + pay.ToString("N0") + ". Рабочим — зарплата $50 за игровой час и премия $300–1000.", "+$" + pay.ToString("N0"));
				expIt.Enabled = saleCar == null && target == null;
				expIt.Activated += delegate
				{
					catalog.Visible = false;
					List<string> now = Cars();
					string code = VehicleCargoCore.Encode(kModel, kPlate);
					int at = now.IndexOf(code);
					if (at < 0) return;
					string err = NpcDelivery.Instance.Start(state, "vehicle_wh", "экспорт " + VehicleCargoCore.Labels[kModel], Entrances[businessState.Location], pay, VehicleCargoCore.Models[kModel]);
					if (err != null) { Notification.PostTicker("~r~" + err, isImportant: true); return; }
					now.RemoveAt(at);
					SetCars(now);
					if (inside) SpawnParked();
					GssiLog.Write("vcargo: staff export " + VehicleCargoCore.Models[kModel] + " for " + pay);
				};
				catalog.Add(expIt);
			}
		}
		object[] array = new object[3];
		for (int i = 0; i < 3; i++)
		{
			array[i] = VehicleCargoCore.Styles[i] + ((i == 0) ? " (входит)" : (" +$" + VehicleCargoCore.StylePrices[i].ToString("N0")));
		}
		NativeListItem<object> style = new NativeListItem<object>("Интерьер при покупке", "", array);
		style.ItemChanged += delegate
		{
			styleChoice = style.SelectedIndex;
		};
		catalog.Add(style);
		for (int i = 0; i < 9; i++)
		{
			int idx = i;
			bool flag2 = businessState != null && businessState.Location == i;
			NativeItem nativeItem2 = new NativeItem((flag2 ? "[ваш] " : "") + VehicleCargoCore.WarehouseNames[i], flag2 ? "Уже ваш" : "Можно владеть одним; при замене возвращается 50%");
			nativeItem2.AltTitle = "$" + VehicleCargoCore.WarehousePrices[i].ToString("N0");
			nativeItem2.Enabled = !flag2;
			nativeItem2.Activated += delegate
			{
				Buy(idx);
			};
			catalog.Add(nativeItem2);
		}
		catalog.Visible = true;
	}

	public int OwnedLocation(PlayerState s)
	{
		state = s;
		return Wh()?.Location ?? (-1);
	}

	public int CarCount(PlayerState s)
	{
		state = s;
		return Cars().Count;
	}

	public long StoredValue(PlayerState s)
	{
		state = s;
		long num = 0L;
		foreach (string item in Cars())
		{
			int model;
			try
			{
				VehicleCargoCore.Decode(item, out model, out var _);
			}
			catch
			{
				continue;
			}
			if (model >= 0 && model < VehicleCargoCore.Models.Length)
			{
				num += VehicleCargoCore.Gross[VehicleCargoCore.RangeOf(model), 0];
			}
		}
		return num;
	}

	public int SourceCooldownLeft()
	{
		return Math.Max(0, nextSourceAt - Game.GameTime);
	}

	public string CannotSource(PlayerState s)
	{
		state = s;
		if (target != null || saleCar != null)
		{
			return "Уже идёт угон или продажа.";
		}
		if (SourceCooldownLeft() > 0)
		{
			return "Пауза между угонами: " + SourceCooldownLeft() / 1000 + " с.";
		}
		if (Cars().Count >= 40)
		{
			return "Склад заполнен (40/40).";
		}
		return null;
	}

	internal string PhoneStaffExport(PlayerState s)
	{
		state = s;
		BusinessState wh = Wh();
		if (wh == null) return "Нет склада машин";
		if (saleCar != null || target != null) return "Сначала закончите текущую операцию";
		List<string> now = Cars();
		if (now.Count == 0) return "На складе нет машин";
		int best = 0;
		long bestPay = -1;
		for (int i = 0; i < now.Count; i++)
		{
			VehicleCargoCore.Decode(now[i], out int m, out _);
			long p = VehicleCargoCore.Gross[VehicleCargoCore.RangeOf(m), 0];
			if (p > bestPay) { bestPay = p; best = i; }
		}
		VehicleCargoCore.Decode(now[best], out int kModel, out int kPlate);
		string err = NpcDelivery.Instance.Start(s, "vehicle_wh", "экспорт " + VehicleCargoCore.Labels[kModel], Entrances[wh.Location], bestPay, VehicleCargoCore.Models[kModel]);
		if (err != null) return err;
		now.RemoveAt(best);
		SetCars(now);
		if (inside) SpawnParked();
		GssiLog.Write("vcargo: phone staff export " + VehicleCargoCore.Models[kModel] + " [" + VehicleCargoCore.Plates[kModel][kPlate] + "] for " + bestPay);
		return null;
	}

	public void StartSourcePublic(PlayerState s)
	{
		state = s;
		if (CannotSource(s) == null)
		{
			StartSource();
		}
	}

	public string Renovate(PlayerState s, int style)
	{
		state = s;
		BusinessState businessState = Wh();
		if (businessState == null)
		{
			return "Сначала купите склад автомобилей.";
		}
		style = Math.Max(0, Math.Min(VehicleCargoCore.StylePrices.Length - 1, style));
		if (businessState.InteriorStyle == style)
		{
			return "Этот интерьер у вас уже есть.";
		}
		long num = VehicleCargoCore.StylePrices[style];
		if (!BusinessBank.CanSpend("vehicle_wh", num))
		{
			return "Недостаточно денег на этот интерьер.";
		}
		int interiorStyle = businessState.InteriorStyle;
		businessState.InteriorStyle = style;
		try
		{
			save();
		}
		catch
		{
			businessState.InteriorStyle = interiorStyle;
			return "Не удалось сохранить покупку.";
		}
		GssiLedger.Expense("vehicle_wh", num, "Улучшение: интерьер склада");
		GssiLog.Write("vcargo: renovated to style " + style + " for " + num);
		return null;
	}

	public void Buy(int idx, int style)
	{
		styleChoice = Math.Max(0, Math.Min(2, style));
		Buy(idx);
	}

	private void Buy(int idx)
	{
		if (target != null || saleCar != null)
		{
			Notification.PostTicker("~r~Сначала завершите угон или продажу.", isImportant: true);
			return;
		}
		state.Bank = Game.Player.Money;
		try
		{
			if (!VehicleCargoCore.TryPurchase(state, idx, styleChoice, save))
			{
				Notification.PostTicker("~r~Покупка недоступна. Проверьте баланс и выбранный склад.", isImportant: true);
				return;
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("vehicle warehouse purchase failed: " + ex.Message);
			Notification.PostTicker("~r~Не удалось сохранить покупку склада.", isImportant: true);
			return;
		}
		Game.Player.Money = (int)state.Bank;
		catalog.Visible = false;
		GssiLog.Write("vcargo: bought warehouse " + idx + " style " + styleChoice);
		Notification.PostTicker("~g~СекьюроСерв~s~: склад автомобилей " + VehicleCargoCore.WarehouseNames[idx] + " куплен. Машины переезжают вместе с вами.", isImportant: true);
	}

	public void Tick(PlayerState s, bool menuOpen)
	{
		state = s;
		BusinessState businessState = Wh();
		if (!screen.Active)
		{
			remoteScreen = false;
		}
		if (screen.Active && remoteScreen)
		{
			screen.Tick();
			return;
		}
		if (screen.Active)
		{
			Ped character = Game.Player.Character;
			if (businessState != null && character != null && character.Exists() && !character.IsDead && character.Position.DistanceTo(Probe) < 70f)
			{
				screen.Tick();
				return;
			}
			screen.Close();
		}
		UpdateBlip(businessState);
		UpdateSource(businessState);
		UpdateSale(businessState);
		if (businessState == null)
		{
			return;
		}
		Ped character2 = Game.Player.Character;
		if (character2 == null || !character2.Exists())
		{
			return;
		}
		bool flag = inside;
		inside = character2.Position.DistanceTo(Probe) < 70f;
		if (flag && !inside)
		{
			Despawn();
		}

		if (!flag && inside && ReloadResume.Check("vcargo", Probe))
		{
			SpawnParked();
			InteriorMapFix.Resume(Entrances[businessState.Location]);
			ReloadResume.Log("vcargo", "cars " + Cars().Count);
		}
		if (inside)
		{
			PropertyRules.NoCombatThisFrame(character2);
		}
		if (menuOpen || character2.IsDead)
		{
			return;
		}
		if (inside)
		{
			deskSeat.PlaceExact(DeskChairAt, 270f);
			if (garageBlip == null || !garageBlip.Exists())
			{
				garageBlip = BlipReg.Make(GarageLift);
				garageBlip.Sprite = BlipSprite.Garage;
				string localizedString = Game.GetLocalizedString("IE_UNGRD_GARAGE");
				garageBlip.Name = ((string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? "Гараж" : localizedString);
				garageBlip.IsShortRange = true;
			}
			if (OpenBasement != null && !character2.IsInVehicle() && character2.Position.DistanceTo(GarageLift) < 1.6f)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ " + garageBlip.Name);
				if (Game.IsControlJustPressed(Control.Context))
				{
					OpenBasement();
				}
				return;
			}
			if (deskSeat.Seated && !screen.Active)
			{
				deskSeat.StandUp(character2);
			}
			if (!character2.IsInVehicle() && character2.Position.DistanceTo(Laptop) < 2f && !deskSeat.Seated)
			{
				string localizedString2 = Game.GetLocalizedString("MPJAC_SIT");
				GssiHint.Frame((string.IsNullOrEmpty(localizedString2) || localizedString2 == "NULL") ? "~INPUT_CONTEXT~ Сесть за компьютер" : localizedString2);
				if (Game.IsControlJustPressed(Control.Context))
				{
					if (!deskSeat.Sit(character2))
					{
						GssiLog.Write("vcargo: desk seat unavailable, opening standing");
					}
					OpenScreen(businessState);
				}
			}
			else if (Marker(character2, Inside, "~INPUT_CONTEXT~ Выйти со склада"))
			{
				if (!ExteriorData2.WarehouseOut(character2, businessState.Location, Entrances[businessState.Location], EntranceHeading[businessState.Location])) Go(character2, Entrances[businessState.Location], EntranceHeading[businessState.Location]);
			}
		}
		else if (!character2.IsInVehicle() && character2.Position.DistanceTo(Entrances[businessState.Location]) < 30f && Marker(character2, Entrances[businessState.Location], "~INPUT_CONTEXT~ Войти на склад автомобилей"))
		{
			ExteriorScenes.WalkIn(ExteriorData2.WarehouseSite(businessState.Location), character2);
			Enter(businessState, character2);
		}
	}

	private bool Marker(Ped me, Vector3 at, string text)
	{
		float num = ((Math.Abs(me.Position.Z - at.Z) < 3f) ? me.Position.DistanceTo2D(at) : 999f);
		if (num < 30f)
		{
			World.DrawMarker(MarkerType.Cylinder, at - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(1.6f, 1.6f, 0.8f), Color.FromArgb(120, 240, 200, 80));
		}
		if (num > 2.2f)
		{
			armed = true;
			return false;
		}
		if (!armed)
		{
			return false;
		}
		GssiHint.Frame(text);
		if (!Game.IsControlJustPressed(Control.Context))
		{
			return false;
		}
		armed = false;
		return true;
	}

	private void Go(Ped me, Vector3 to, float h)
	{
		GTA.UI.Screen.FadeOut(400);
		Script.Wait(500);
		SafeMove.Exit(me, to, h);
		Script.Wait(300);
		GTA.UI.Screen.FadeIn(500);
	}

	private void UpdateBlip(BusinessState wh)
	{
		int num = wh?.Location ?? (-1);
		if (num != blipLoc || blipEntVer != EntranceBook.Version || (num >= 0 && (!(blip != null) || !blip.Exists())))
		{
			if (blip != null && blip.Exists())
			{
				blip.Delete();
			}
			blip = null;
			blipLoc = num;
			blipEntVer = EntranceBook.Version;
			if (num >= 0)
			{
				blip = BlipReg.Make(Entrances[num]);
				OwnBlip.Style(blip);
				blip.Sprite = BlipSprite.VehicleWarehouse;
				OwnBlip.Style(blip);
				blip.IsShortRange = true;
				blip.Name = "Склад автомобилей";
			}
		}
	}

	private void Enter(BusinessState wh, Ped me)
	{
		GTA.UI.Screen.FadeOut(500);
		Script.Wait(600);
		Function.Call(Hash.REQUEST_IPL, "imp_impexp_interior_placement_interior_1_impexp_intwaremed_milo_");
		int num = Interiors.Wait(Probe);
		if (num != 0)
		{
			BusinessKit.Pin(num, Probe, "vehicle warehouse");
			int num2 = Game.GameTime + 4000;
			while (!Function.Call<bool>(Hash.IS_INTERIOR_READY, num) && Game.GameTime < num2)
			{
				Script.Wait(50);
			}
			string[] styleSets = VehicleCargoCore.StyleSets;
			foreach (string text in styleSets)
			{
				Function.Call(Hash.DEACTIVATE_INTERIOR_ENTITY_SET, num, text);
			}
			Function.Call(Hash.ACTIVATE_INTERIOR_ENTITY_SET, num, VehicleCargoCore.StyleSets[Math.Max(0, Math.Min(2, wh.InteriorStyle))]);

			if (BusinessKit.SetsChanged(num, "vcargo|" + Math.Max(0, Math.Min(2, wh.InteriorStyle))))
			{
				BusinessKit.RefreshIfLoaded(num, "vcargo");
				GssiLog.Write("vcargo: sets changed - refresh");
			}
		}
		bool moved = false;
		try
		{
			moved = num != 0 && BusinessKit.MoveSafe(me, Inside, -1f, false);
		}
		finally
		{
			if (!moved) GTA.UI.Screen.FadeIn(600);
		}
		if (!moved)
		{
			Notification.PostTicker("~r~GssiLife:~s~ склад автомобилей не прогрузился, попробуйте ещё раз", isImportant: true);
			GssiLog.Write("vcargo: enter failed - player not moved, interior=" + num);
			return;
		}
		inside = true;
		SpawnParked();
		InteriorMapFix.Resume(Entrances[wh.Location]);
		GssiLog.Write("vcargo: enter interior=" + num + " cars " + Cars().Count);
		Script.Wait(300);
		GTA.UI.Screen.FadeIn(600);
		if (num == 0)
		{
			Notification.PostTicker("~r~GssiLife:~s~ интерьер склада автомобилей не найден", isImportant: true);
		}
	}

	private void SpawnParked()
	{
		Despawn();
		List<string> list = Cars();
		int carCount = Math.Min(list.Count, Slots.Length);
		for (int i = 0; i < list.Count && i < Slots.Length; i++)
		{
			VehicleCargoCore.Decode(list[i], out var model, out var plate);
			if (VehicleCargoCore.Covered(i, carCount))
			{
				Model model2 = new Model(VehicleCargoCore.CoverModel(VehicleCargoCore.Models[model]));
				if (model2.IsInCdImage && model2.Request(3000))
				{
					Prop prop = World.CreateProp(model2, Slots[i], new Vector3(0f, 0f, SlotHeading[i]), dynamic: false, placeOnGround: false);
					model2.MarkAsNoLongerNeeded();
					if (!(prop == null))
					{
						prop.PositionNoOffset = Slots[i];
						prop.Rotation = new Vector3(0f, 0f, SlotHeading[i]);
						Function.Call(Hash.SET_OBJECT_TINT_INDEX, prop.Handle, rng.Next(4));
						prop.IsPositionFrozen = true;
						covers.Add(prop);
					}
				}
				continue;
			}
			Model model3 = new Model(VehicleCargoCore.Models[model]);
			if (model3.IsInCdImage && model3.Request(3000))
			{
				Vehicle vehicle = World.CreateVehicle(model3, Slots[i], SlotHeading[i]);
				model3.MarkAsNoLongerNeeded();
				if (!(vehicle == null))
				{
					vehicle.Mods.LicensePlate = VehicleCargoCore.Plates[model][plate];
					vehicle.IsPositionFrozen = true;
					vehicle.LockStatus = VehicleLockStatus.CannotEnter;
					parked.Add(vehicle);
				}
			}
		}
	}

	private void Despawn()
	{
		deskSeat.Remove();
		if (garageBlip != null && garageBlip.Exists())
		{
			garageBlip.Delete();
		}
		garageBlip = null;
		foreach (Vehicle item in parked)
		{
			if (item != null && item.Exists())
			{
				item.Delete();
			}
		}
		parked.Clear();
		foreach (Prop cover in covers)
		{
			if (cover != null && cover.Exists())
			{
				cover.Delete();
			}
		}
		covers.Clear();
	}

	private Ped StealPed(Model m, Vector3 at, float heading, bool hostile, WeaponHash gun)
	{
		Ped ped = World.CreatePed(m, at, heading);
		if (ped == null)
		{
			return null;
		}
		if (hostile)
		{
			ped.Weapons.Give(gun, 300, equipNow: true, isAmmoLoaded: true);
			ped.RelationshipGroup = Game.GenerateHash("HATES_PLAYER");
			ped.Task.GuardCurrentPosition();
			Blip blip = ped.AddBlip();
			if (blip != null)
			{
				blip.Color = BlipColor.Red;
				blip.Scale = 0.7f;
			}
		}
		else
		{
			ped.Task.StartScenarioInPlace("WORLD_HUMAN_STAND_MOBILE");
		}
		targetGuards.Add(ped);
		return ped;
	}

	private void StealCrowd(string hostileModel, string civilModel, int hostileEach, int max)
	{
		Vector3[] array = VehicleCargoData.Peds[stealLoc];
		float[] array2 = VehicleCargoData.PedHeading[stealLoc];
		Model model = new Model(hostileModel);
		Model model2 = ((civilModel == null) ? model : new Model(civilModel));
		if (!model.Request(3000) || !model2.Request(3000))
		{
			return;
		}
		for (int i = 0; i < array.Length && i < max; i++)
		{
			if (!(array[i].DistanceTo(stealCarPos) > 150f))
			{
				bool flag = hostileEach > 0 && i % hostileEach == 0;
				StealPed(flag ? model : model2, array[i], (i < array2.Length) ? array2[i] : 0f, flag, (i % 2 == 0) ? WeaponHash.MicroSMG : WeaponHash.Pistol);
			}
		}
		model.MarkAsNoLongerNeeded();
		model2.MarkAsNoLongerNeeded();
	}

	private Ped StealDriver(string model, float speed, DrivingStyle style)
	{
		Model model2 = new Model(model);
		if (!model2.Request(3000))
		{
			return null;
		}
		Ped ped = target.CreatePedOnSeat(VehicleSeat.Driver, model2);
		model2.MarkAsNoLongerNeeded();
		if (ped == null)
		{
			return null;
		}
		ped.IsPersistent = true;
		Function.Call(Hash.SET_DRIVER_ABILITY, ped, 1f);
		Function.Call(Hash.TASK_VEHICLE_MISSION, ped.Handle, target.Handle, 0, 1, 10f, 22713, -1f, -1f, false);
		targetGuards.Add(ped);
		return ped;
	}

	private void StartSource()
	{
		List<int> list = new List<int>();
		foreach (string item in Cars())
		{
			VehicleCargoCore.Decode(item, out var model, out var _);
			list.Add(model);
		}
		targetModel = VehicleCargoCore.PickModel(list, rng);
		targetPlate = rng.Next(3);
		Model model2 = new Model(VehicleCargoCore.Models[targetModel]);
		if (!model2.IsInCdImage || !model2.Request(4000))
		{
			GssiLog.Write("vcargo: model missing " + VehicleCargoCore.Models[targetModel]);
			targetModel = -1;
			return;
		}
		state.Data.TryGetValue("vcargo.steal.hist", out var value);
		sourceVariant = VehicleCargoCore.PickStealVariant(value, rng);
		bool flag = false;
		foreach (BusinessState value2 in state.Businesses.Values)
		{
			if (value2.Owned && value2.Category == "ceo_office")
			{
				flag = value2.Staff == 1;
			}
		}
		McCalls.QueueCall(flag ? "EXECPA_MALE" : "EXECPA_FEMALE", "IMPAAUD", flag ? 3 : 2, VehicleCargoCore.StealCall(sourceVariant, rng.Next(100), rng.Next(100), flag), 1500);
		state.Data["vcargo.steal.hist"] = CargoCore.PushSaleHistory(value, sourceVariant);
		stealLoc = VehicleCargoCore.PickStealLocation(sourceVariant, rng);
		stealCarPos = VehicleCargoData.Anchor[stealLoc];
		float heading = VehicleCargoData.Heading[stealLoc];
		if (sourceVariant == 12)
		{
			Vector3[] array = VehicleCargoData.EyeSpots[stealLoc];
			stealCarPos = array[rng.Next(array.Length)];
			heading = rng.Next(360);
		}
		if (sourceVariant == 10)
		{
			Vector3[] array2 = VehicleCargoData.MeetCars[stealLoc];
			stealCarPos = array2[rng.Next(array2.Length)];
		}
		if (sourceVariant == 1 || sourceVariant == 3 || sourceVariant == 11)
		{
			stealCarPos = World.GetNextPositionOnStreet(stealCarPos);
		}
		target = World.CreateVehicle(model2, stealCarPos, heading);
		MissionCar.Mark(target);
		model2.MarkAsNoLongerNeeded();
		if (target == null)
		{
			targetModel = -1;
			return;
		}
		target.IsPersistent = true;
		target.Mods.LicensePlate = VehicleCargoCore.Plates[targetModel][targetPlate];
		target.LockStatus = VehicleLockStatus.Unlocked;
		target.IsPositionFrozen = true;
		targetTaken = false;
		bombArmed = false;
		bombDefused = false;
		bombSlowSince = 0;
		bombHeldMs = 0;
		thief = null;
		stealStage = 0;
		stealTimer = 0;
		stealSeenMs = 0;
		stealCheckpoint = 0;
		stealPedsSpawned = false;
		stealSpooked = false;
		stealDeadline = ((sourceVariant == 1) ? (Game.GameTime + 900000) : (Game.GameTime + 1200000));
		if (sourceVariant == 5 || sourceVariant == 12 || sourceVariant == 10)
		{
			Vector3 position = ((sourceVariant == 12) ? VehicleCargoData.EyeSpots[stealLoc][0] : (stealCarPos + new Vector3((float)(rng.NextDouble() * 200.0 - 100.0), (float)(rng.NextDouble() * 200.0 - 100.0), 0f)));
			stealAreaBlip = BlipReg.Make(position, (sourceVariant == 5) ? 400f : ((sourceVariant == 12) ? 1500f : 60f));
			stealAreaBlip.Color = BlipColor.Blue;
			stealAreaBlip.Alpha = 90;
			stealAreaBlip.Name = "Район поиска";
			Function.Call(Hash.SET_NEW_WAYPOINT, position.X, position.Y);
		}
		else
		{
			targetBlip = target.AddBlip();
			targetBlip.Color = BlipColor.Blue;
			targetBlip.ShowRoute = true;
			targetBlip.Name = "Груз: " + VehicleCargoCore.Labels[targetModel];
		}
		if (sourceVariant == 2 || sourceVariant == 12)
		{
			Model model3 = new Model((sourceVariant == 2) ? "cargobob" : "polmav");
			if (model3.Request(4000))
			{
				Vector3 position2 = ((sourceVariant == 2) ? VehicleCargoData.Cargobob[stealLoc][0] : World.GetNextPositionOnStreet(Game.Player.Character.Position + Game.Player.Character.ForwardVector * 25f));
				stealHeli = World.CreateVehicle(model3, position2);
				MissionCar.Mark(stealHeli);
				model3.MarkAsNoLongerNeeded();
				if (stealHeli != null)
				{
					stealHeli.IsPersistent = true;
					Blip blip = stealHeli.AddBlip();
					if (blip != null)
					{
						blip.Sprite = BlipSprite.Helicopter;
						blip.Color = BlipColor.Blue;
						blip.Name = ((sourceVariant == 2) ? "Cargobob" : "Вертолёт");
					}
				}
			}
		}
		CargoScreen.Add(state, "vStealTries", 1L);
		GssiLog.Write("vcargo: source " + VehicleCargoCore.Models[targetModel] + " plate " + targetPlate + " variant " + sourceVariant + " loc " + stealLoc + " at " + stealCarPos);
		Notification.PostTicker("~b~СекьюроСерв~s~: цель — " + VehicleCargoCore.Labels[targetModel] + " (" + VehicleCargoCore.RangeNames[VehicleCargoCore.RangeOf(targetModel)] + "), номер " + VehicleCargoCore.Plates[targetModel][targetPlate] + ". Берегите машину — ремонт за ваш счёт.", isImportant: true);
		Notification.PostTicker("~b~" + StealName[sourceVariant] + "~s~: " + StealInfo[sourceVariant], isImportant: true);
	}

	private void SpawnStealScene()
	{
		stealPedsSpawned = true;
		target.IsPositionFrozen = false;
		if (!target.Model.IsBoat && sourceVariant != 2)
		{
			target.PlaceOnGround();
		}
		switch (sourceVariant)
		{
		case 1:
			StealDriver("A_M_Y_Business_02", 20f, DrivingStyle.Normal);
			break;
		case 3:
			StealDriver("A_M_Y_Hipster_01", 14f, DrivingStyle.Rushed);
			if (targetGuards.Count > 0)
			{
				Function.Call(Hash.SET_PED_IS_DRUNK, targetGuards[0].Handle, true);
			}
			break;
		case 11:
			thief = StealDriver("G_M_Y_Korean_01", 32f, DrivingStyle.Rushed);
			if (thief != null)
			{
				Function.Call(Hash.TASK_VEHICLE_MISSION_PED_TARGET, thief.Handle, target.Handle, Game.Player.Character.Handle, 8, 18f, 786468, 1000f, 1000f, true);
			}
			break;
		case 17:
		{
			Ped ped = StealDriver("G_M_M_ArmBoss_01", 14f, DrivingStyle.Normal);
			Vector3[] array2 = VehicleCargoData.RaceCheckpoints[6 + (stealLoc - 124)];
			if (ped != null)
			{
				Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE, ped.Handle, target.Handle, array2[0].X, array2[0].Y, array2[0].Z, 14f, 786603, 6f);
			}
			break;
		}
		case 2:
			StealCrowd("G_M_M_MexBoss_01", null, 1, 6);
			break;
		case 4:
			StealCrowd("S_M_M_HighSec_01", "A_F_Y_Hipster_02", 4, 12);
			break;
		case 6:
			StealCrowd("S_M_Y_Cop_01", null, 1, 8);
			break;
		case 7:
			StealCrowd("G_M_Y_Korean_01", null, 1, 6);
			break;
		case 9:
			StealCrowd("G_M_M_ArmGoon_01", null, 1, 14);
			break;
		case 15:
			StealCrowd("S_M_M_HighSec_01", "A_M_Y_Hipster_02", 3, 12);
			break;
		case 16:
			StealCrowd("S_M_M_HighSec_01", "A_M_Y_Business_01", 3, 11);
			break;
		case 10:
		{
			Model model = new Model(VehicleCargoCore.Models[targetModel]);
			if (model.Request(4000))
			{
				int num = 0;
				Vector3[] array = VehicleCargoData.MeetCars[stealLoc];
				for (int i = 0; i < array.Length; i++)
				{
					Vector3 position = array[i];
					if (!(position.DistanceTo(stealCarPos) < 1.5f))
					{
						Vehicle vehicle = World.CreateVehicle(model, position, VehicleCargoData.Heading[stealLoc]);
						if (!(vehicle == null))
						{
							vehicle.Mods.LicensePlate = "M33T" + num++.ToString("000") + "X";
							vehicle.LockStatus = VehicleLockStatus.CannotEnter;
							stealExtras.Add(vehicle);
						}
					}
				}
				model.MarkAsNoLongerNeeded();
			}
			StealCrowd("A_M_Y_Hipster_01", "A_M_Y_Hipster_01", 0, 10);
			break;
		}
		case 5:
		case 8:
		case 12:
		case 13:
		case 14:
			break;
		}
	}

	private void StealCarTaken(BusinessState wh)
	{
		targetTaken = true;
		if (sourceVariant == 6)
		{
			Game.Player.WantedLevel = 3;
		}
		else if (sourceVariant == 11)
		{
			Game.Player.WantedLevel = 3;
		}
		else if (sourceVariant == 5 && rng.Next(100) < 50)
		{
			Game.Player.WantedLevel = 2;
		}
		if (sourceVariant == 13)
		{
			stealTimer = Game.GameTime + 20000;
		}
		if (stealAreaBlip != null && stealAreaBlip.Exists())
		{
			stealAreaBlip.Delete();
		}
		stealAreaBlip = null;
		if (targetBlip != null && targetBlip.Exists())
		{
			targetBlip.Delete();
		}
		if (sourceVariant == 14)
		{
			stealCheckpoint = 0;
			int[] array = new int[3] { 232503, 183071, 179418 };
			stealTimer = Game.GameTime + array[stealLoc - 118];
			Notification.PostTicker("Пройдите все точки трассы вовремя — тогда машина ваша.", isImportant: true);
		}
		else
		{
			targetBlip = BlipReg.Make(Entrances[wh.Location]);
			targetBlip.Color = BlipColor.Yellow;
			targetBlip.ShowRoute = true;
			targetBlip.Name = "Склад автомобилей";
			Notification.PostTicker("Машина у вас. Доставьте её на склад" + ((Game.Player.WantedLevel > 0) ? ", сначала оторвитесь от полиции." : "."), isImportant: true);
		}
	}

	private void UpdateSource(BusinessState wh)
	{
		if (target == null)
		{
			return;
		}
		Ped character = Game.Player.Character;
		if (!target.Exists() || target.IsDead || wh == null)
		{
			EndSource(ok: false, "машина уничтожена");
			return;
		}
		if (!targetTaken && Game.GameTime > stealDeadline)
		{
			EndSource(ok: false, "время вышло");
			return;
		}
		float num = character.Position.DistanceTo(target.Position);
		if (!stealPedsSpawned && num < 250f)
		{
			SpawnStealScene();
		}
		if (!targetTaken)
		{
			if (stealAreaBlip != null && targetBlip == null && num < ((sourceVariant == 12) ? 180f : ((sourceVariant == 10) ? 6f : 40f)) && (sourceVariant != 12 || (stealHeli != null && character.IsInVehicle(stealHeli))))
			{
				targetBlip = target.AddBlip();
				targetBlip.Color = BlipColor.Blue;
				targetBlip.Name = "Груз: " + VehicleCargoCore.Labels[targetModel];
				Notification.PostTicker("Машина найдена.", isImportant: true);
			}
			if (sourceVariant == 12 && stealHeli != null && character.IsInVehicle(stealHeli) && targetBlip == null)
			{
				GTA.UI.Screen.ShowSubtitle("Сканирование района… ищите " + VehicleCargoCore.Labels[targetModel], 100);
			}
			if (sourceVariant == 11 && thief != null && thief.Exists() && !thief.IsDead && Game.Player.WantedLevel == 0 && num < 120f)
			{
				Game.Player.WantedLevel = 1;
			}
			if (sourceVariant == 17 && !stealSpooked && stealStage == 0 && stealPedsSpawned)
			{
				if (num < 25f)
				{
					stealSeenMs += (int)(Game.LastFrameTime * 1000f);
				}
				else
				{
					stealSeenMs = Math.Max(0, stealSeenMs - (int)(Game.LastFrameTime * 500f));
				}
				GTA.UI.Screen.ShowSubtitle("Держитесь на расстоянии. Вас заметили: " + Math.Min(100, stealSeenMs / 100) + "%", 100);
				Vector3 position = VehicleCargoData.RaceCheckpoints[6 + (stealLoc - 124)][0];
				if (stealSeenMs >= 10000)
				{
					stealSpooked = true;
					Ped driver = target.Driver;
					if (driver != null && driver.Exists())
					{
						Function.Call(Hash.TASK_VEHICLE_MISSION_PED_TARGET, driver.Handle, target.Handle, Game.Player.Character.Handle, 8, 18f, 786468, 1000f, 1000f, true);
					}
					Notification.PostTicker("~r~Вас заметили.~s~ Водитель уходит — догоните и заберите машину.", isImportant: true);
				}
				else if (target.Position.DistanceTo(position) < 15f)
				{
					stealStage = 1;
					Ped driver = target.Driver;
					if (driver != null && driver.Exists())
					{
						driver.Task.LeaveVehicle(target, closeDoor: true);
						driver.Weapons.Give(WeaponHash.Pistol, 100, equipNow: false, isAmmoLoaded: true);
						driver.RelationshipGroup = Game.GenerateHash("HATES_PLAYER");
					}
					Model m = new Model("G_M_M_ArmGoon_01");
					if (m.Request(3000))
					{
						for (int i = 0; i < 3; i++)
						{
							StealPed(m, target.Position + new Vector3(3f + (float)i, 2f, 0f), 0f, hostile: true, WeaponHash.MicroSMG);
						}
						m.MarkAsNoLongerNeeded();
					}
					Notification.PostTicker("Машина на месте стоянки. Заберите её.", isImportant: true);
				}
			}
			if (sourceVariant == 10)
			{
				foreach (Vehicle stealExtra in stealExtras)
				{
					if (stealExtra != null && stealExtra.Exists() && character.Position.DistanceTo(stealExtra.Position) < 3f && !character.IsInVehicle())
					{
						GTA.UI.Screen.ShowSubtitle("Номер " + stealExtra.Mods.LicensePlate + " — не та машина. Нужен " + VehicleCargoCore.Plates[targetModel][targetPlate] + ".", 100);
					}
				}
			}
			bool flag = sourceVariant == 2 && stealHeli != null && stealHeli.Exists() && Function.Call<int>(Hash.GET_VEHICLE_ATTACHED_TO_CARGOBOB, stealHeli.Handle) == target.Handle;
			if (sourceVariant == 2 && stealHeli != null && stealHeli.Exists() && character.IsInVehicle(stealHeli) && !Function.Call<bool>(Hash.DOES_CARGOBOB_HAVE_PICK_UP_ROPE, stealHeli.Handle))
			{
				Function.Call(Hash.CREATE_PICK_UP_ROPE_FOR_CARGOBOB, stealHeli.Handle, 0);
			}
			if (character.IsInVehicle(target) || flag)
			{
				StealCarTaken(wh);
			}
			return;
		}
		bool flag2 = sourceVariant == 2 && stealHeli != null && stealHeli.Exists() && character.IsInVehicle(stealHeli);
		if (sourceVariant == 13 && character.IsInVehicle(target) && !bombDefused)
		{
			float num2 = target.Speed * 3.6f;
			if (!bombArmed && Game.GameTime > stealTimer)
			{
				bombArmed = true;
				bombLastTick = Game.GameTime;
				Notification.PostTicker("~r~Бомба активирована!~s~ Держите скорость выше 90 км/ч, пока её не обезвредят.", isImportant: true);
			}
			if (bombArmed)
			{
				int num3 = Game.GameTime - bombLastTick;
				bombLastTick = Game.GameTime;
				if (num2 >= 90f)
				{
					bombHeldMs += num3;
					bombSlowSince = 0;
				}
				else if (bombSlowSince == 0)
				{
					bombSlowSince = Game.GameTime;
				}
				else if (Game.GameTime - bombSlowSince > 10000)
				{
					target.Explode();
					EndSource(ok: false, "бомба взорвалась");
					return;
				}
				GTA.UI.Screen.ShowSubtitle("Скорость: " + (int)num2 + " / 90 км/ч  ·  обезвреживание " + Math.Min(100, bombHeldMs * 100 / 120000) + "%" + ((bombSlowSince != 0) ? ("  ·  ~r~взрыв через " + Math.Max(0, 10 - (Game.GameTime - bombSlowSince) / 1000) + " c") : ""), 100);
				if (bombHeldMs >= 120000)
				{
					bombDefused = true;
					Notification.PostTicker("~g~Бомба обезврежена.~s~ Везите машину на склад.", isImportant: true);
				}
			}
		}
		if (sourceVariant == 14 && stealTimer != 0)
		{
			Vector3[] array = VehicleCargoData.RaceCheckpoints[3 + (stealLoc - 118)];
			Vector3 vector = array[stealCheckpoint];
			int num4 = stealTimer - Game.GameTime;
			if (num4 <= 0)
			{
				EndSource(ok: false, "вы не уложились во время трассы");
				return;
			}
			World.DrawMarker(MarkerType.Cylinder, vector - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(9f, 9f, 4f), Color.FromArgb(110, 240, 200, 80));
			GTA.UI.Screen.ShowSubtitle("Точка " + (stealCheckpoint + 1) + "/" + array.Length + "  ·  " + num4 / 60000 + ":" + (num4 / 1000 % 60).ToString("00"), 100);
			if (targetBlip == null || !targetBlip.Exists())
			{
				targetBlip = BlipReg.Make(vector);
				targetBlip.Color = BlipColor.Yellow;
				targetBlip.ShowRoute = true;
				targetBlip.Name = "Трасса";
			}
			if (target.Position.DistanceTo(vector) < 12f)
			{
				stealCheckpoint++;
				targetBlip.Delete();
				targetBlip = null;
				if (stealCheckpoint >= array.Length)
				{
					stealTimer = 0;
					targetBlip = BlipReg.Make(Entrances[wh.Location]);
					targetBlip.Color = BlipColor.Yellow;
					targetBlip.ShowRoute = true;
					targetBlip.Name = "Склад автомобилей";
					Notification.PostTicker("~g~Трасса пройдена.~s~ Машина ваша — везите на склад.", isImportant: true);
				}
			}
		}
		else
		{
			if (!(target.Position.DistanceTo(Entrances[wh.Location]) < (flag2 ? 14f : 8f)) || !(target.Speed < 3f) || (!character.IsInVehicle(target) && !flag2 && sourceVariant != 2))
			{
				return;
			}
			if (sourceVariant == 13 && !bombDefused && bombArmed)
			{
				GTA.UI.Screen.ShowSubtitle("Сначала обезвредьте бомбу.", 100);
				return;
			}
			if (Game.Player.WantedLevel > 0)
			{
				GTA.UI.Screen.ShowSubtitle("Сначала оторвитесь от полиции.", 100);
				return;
			}
			long num5 = VehicleCargoCore.RepairCost(VehicleCargoCore.RangeOf(targetModel), HealthPct(target), DamagedDoors(target));
			Game.Player.Money = Math.Max(0, Game.Player.Money - (int)num5);
			List<string> list = Cars();
			list.Add(VehicleCargoCore.Encode(targetModel, targetPlate));
			SetCars(list);
			GssiLog.Write("vcargo: stored " + VehicleCargoCore.Models[targetModel] + " repair " + num5);
			int num6 = SpecialVehicleCatalog.Steals(state) + 1;
			state.Data["vcargo.stat.steals"] = num6.ToString();
			CargoCore.JobDone(state);
			try
			{
				save();
			}
			catch (Exception ex)
			{
				GssiLog.Write("vcargo steals save: " + ex.Message);
			}
			Notification.PostTicker("~g~Машина на складе.~s~ " + ((num5 > 0) ? ("Ремонт: $" + num5.ToString("N0") + ". ") : "") + "Всего машин: " + list.Count, isImportant: true);
			if (character.IsInVehicle(target))
			{
				character.Task.LeaveVehicle(target, closeDoor: false);
				Script.Wait(1500);
			}
			if (flag2)
			{
				Function.Call(Hash.DETACH_VEHICLE_FROM_ANY_CARGOBOB, target.Handle);
			}
			target.Delete();
			EndSource(ok: true, null);
		}
	}

	private void EndSource(bool ok, string why)
	{
		if (!ok)
		{
			Notification.PostTicker("~r~Угон провален:~s~ " + why + ".", isImportant: true);
		}
		if (targetBlip != null && targetBlip.Exists())
		{
			targetBlip.Delete();
		}
		if (stealAreaBlip != null && stealAreaBlip.Exists())
		{
			stealAreaBlip.Delete();
		}
		if (target != null && target.Exists() && !ok)
		{
			target.IsPositionFrozen = false;
			target.IsPersistent = false;
			target.MarkAsNoLongerNeeded();
		}
		foreach (Ped targetGuard in targetGuards)
		{
			if (targetGuard != null && targetGuard.Exists())
			{
				if (targetGuard.AttachedBlip != null)
				{
					targetGuard.AttachedBlip.Delete();
				}
				targetGuard.MarkAsNoLongerNeeded();
			}
		}
		targetGuards.Clear();
		foreach (Vehicle stealExtra in stealExtras)
		{
			if (stealExtra != null && stealExtra.Exists())
			{
				stealExtra.IsPersistent = false;
				stealExtra.MarkAsNoLongerNeeded();
			}
		}
		stealExtras.Clear();
		if (stealHeli != null && stealHeli.Exists())
		{
			if (stealHeli.AttachedBlip != null)
			{
				stealHeli.AttachedBlip.Delete();
			}
			stealHeli.IsPersistent = false;
			stealHeli.MarkAsNoLongerNeeded();
		}
		stealHeli = null;
		stealAreaBlip = null;
		thief = null;
		target = null;
		targetBlip = null;
		targetModel = -1;
		nextSourceAt = Game.GameTime + 180000;
	}

	internal bool HasWarehouse(PlayerState s)
	{
		state = s;
		return Wh() != null;
	}

	internal bool OpenRemote(Action closed)
	{
		BusinessState businessState = Wh();
		if (businessState == null || screen.Active)
		{
			return false;
		}
		OpenScreen(businessState);
		remoteScreen = screen.Active;
		return remoteScreen;
	}

	private void OpenScreen(BusinessState wh)
	{
		if (saleCar != null || target != null)
		{
			Notification.PostTicker("~r~Сначала закончите текущую операцию.", isImportant: true);
			return;
		}
		List<string> cars = Cars();
		if (cars.Count == 0)
		{
			Notification.PostTicker("На складе нет машин. Найти машину можно с компьютера офиса.", isImportant: true);
			return;
		}
		Ped me = Game.Player.Character;
		if (!deskSeat.Seated)
		{
			me.Task.StandStill(-1);
		}
		screen.Open(cars, 0, delegate(List<int> indexes, int buyer)
		{
			if (indexes == null || indexes.Count == 0)
			{
				return false;
			}
			exportQueue.Clear();
			foreach (int index in indexes)
			{
				if (index >= 0 && index < cars.Count)
				{
					exportQueue.Add(cars[index]);
				}
			}
			if (exportQueue.Count == 0)
			{
				return false;
			}
			exportBuyer = buyer;
			collection = screen.CollectionChosen;
			collectionOk = true;
			exportSold = 0;
			if (collection >= 0 && exportQueue.Count != VehicleCargoScreen.Collections[collection].Length)
			{
				collection = -1;
			}
			if (collection >= 0)
			{
				GssiLog.Write("vcargo: collection " + (2001 + collection) + " export");
			}

			return StaffExport(wh);
		}, delegate
		{
			if (me.Exists() && !deskSeat.Seated)
			{
				me.Task.ClearAll();
			}
		});
	}

	private void KeepCar(BusinessState wh, int index, int model, int plate, long price)
	{
		if (Game.Player.Money < price) { Notification.PostTicker("~r~Не хватает денег.", isImportant: true); return; }
		List<string> list = Cars();
		index = list.IndexOf(VehicleCargoCore.Encode(model, plate));
		if (index < 0) return;
		list.RemoveAt(index);
		Game.Player.Money -= (int)price;
		state.Bank = Game.Player.Money;
		GssiLedger.Expense("vehicle_wh", price, "Купил себе машину со склада: " + VehicleCargoCore.Labels[model]);
		SetCars(list);
		laptop.Visible = false;
		Model m = new Model(VehicleCargoCore.Models[model]);
		if (m.IsInCdImage && m.Request(5000))
		{
			Vehicle v = World.CreateVehicle(m, Entrances[wh.Location], EntranceHeading[wh.Location]);
			MissionCar.Mark(v);
			m.MarkAsNoLongerNeeded();
			if (v != null)
			{
				v.Mods.LicensePlate = VehicleCargoCore.Plates[model][plate];
				v.IsPersistent = true;
				v.PlaceOnGround();
				Function.Call(Hash.SET_VEHICLE_HAS_BEEN_OWNED_BY_PLAYER, v, true);
				Blip b = v.AddBlip();
				b.Sprite = BlipSprite.PersonalVehicleCar;
				b.Name = VehicleCargoCore.Labels[model];
			}
		}
		GssiLog.Write("vcargo: kept " + VehicleCargoCore.Models[model] + " for " + price);
		Notification.PostTicker("~g~" + VehicleCargoCore.Labels[model] + "~s~ теперь ваша — стоит у входа склада. Можно поставить в гараж (офис, аркада).", isImportant: true);
		if (inside) SpawnParked();
	}

	private void OpenLaptop(BusinessState wh)
	{
		laptop.Clear();
		List<string> list = Cars();
		laptop.Add(new NativeItem("Машин на складе: " + list.Count + "/" + 40, "Найти новую машину можно с компьютера офиса")
		{
			Enabled = false
		});
		for (int i = 0; i < list.Count; i++)
		{
			VehicleCargoCore.Decode(list[i], out var model2, out var plate2);
			int num = VehicleCargoCore.RangeOf(model2);
			int index = i;
			int model = model2;
			int plate = plate2;
			object[] array = new object[3];
			for (int j = 0; j < 3; j++)
			{
				array[j] = VehicleCargoCore.BuyerNames[j] + ": $" + VehicleCargoCore.Gross[num, j].ToString("N0") + ((VehicleCargoCore.Commission[num, j] > 0) ? (" (тюнинг −$" + VehicleCargoCore.Commission[num, j].ToString("N0") + ")") : "");
			}
			NativeListItem<object> it = new NativeListItem<object>(VehicleCargoCore.Labels[model2] + " [" + VehicleCargoCore.Plates[model2][plate2] + "] " + VehicleCargoCore.RangeNames[num], "Выберите покупателя и нажмите Enter. 15 минут на доставку, будут гонщики.", array);
			it.Enabled = saleCar == null && target == null;
			it.Activated += delegate
			{
				StartSale(wh, index, model, plate, it.SelectedIndex);
			};
			laptop.Add(it);

			long keep = VehicleCargoCore.KeepPrice(model);
			NativeItem keepIt = new NativeItem("   Купить себе: " + VehicleCargoCore.Labels[model], "Рыночная стоимость $" + VehicleCargoCore.MarketValue[model].ToString("N0") + ". Ваша цена $" + keep.ToString("N0") + ". Машина будет ждать у входа склада.", "$" + keep.ToString("N0"));
			keepIt.Enabled = saleCar == null && target == null;
			keepIt.Activated += delegate
			{
				KeepCar(wh, index, model, plate, keep);
			};
			laptop.Add(keepIt);
		}
		laptop.Visible = true;
	}

	private void FinishCollection()
	{
		int num = collection;
		collection = -1;
		if (num < 0)
		{
			return;
		}
		if (!collectionOk)
		{
			Notification.PostTicker("~r~Коллекция не доставлена полностью~s~ — бонус не выплачен.", isImportant: true);
			return;
		}
		long num2 = VehicleCargoScreen.CollectionBonus(num);
		long num3 = Math.Min(2147483647L, Game.Player.Money + num2);
		state.Bank = num3;
		Game.Player.Money = (int)num3;
		try
		{
			save();
		}
		catch (Exception ex)
		{
			GssiLog.Write("vcargo collection save: " + ex.Message);
		}
		string localizedString = Game.GetLocalizedString("ASSOC_COL_DEL");
		Notification.PostTicker("~g~Коллекция доставлена:~s~ бонус $" + num2.ToString("N0"), isImportant: true);
		GssiLog.Write("vcargo: collection " + (2001 + num) + " bonus " + num2);
	}

	private bool StaffExport(BusinessState wh)
	{
		List<string> list = Cars();

		long bonus = (collection >= 0 && exportQueue.Count == VehicleCargoScreen.Collections[collection].Length) ? VehicleCargoScreen.CollectionBonus(collection) : 0;
		int sent = 0;
		foreach (string text in exportQueue.ToList())
		{
			int idx = list.IndexOf(text);
			if (idx < 0) continue;
			VehicleCargoCore.Decode(text, out int model, out int plate);
			long pay = VehicleCargoCore.Net(VehicleCargoCore.RangeOf(model), exportBuyer) + (sent == 0 ? bonus : 0);
			string err = NpcDelivery.Instance.Start(state, "vehicle_wh", "экспорт " + VehicleCargoCore.Labels[model] + " [" + VehicleCargoCore.Plates[model][plate] + "]", Entrances[wh.Location], pay, VehicleCargoCore.Models[model]);
			if (err != null) { Notification.PostTicker("~r~" + err, isImportant: true); break; }
			list.RemoveAt(idx);
			sent++;
			GssiLog.Write("vcargo: staff export " + VehicleCargoCore.Models[model] + " buyer " + exportBuyer + " for " + pay);
		}
		exportQueue.Clear();
		collection = -1;
		collectionOk = false;
		if (sent == 0) return false;
		SetCars(list);
		if (inside) SpawnParked();
		GssiNotify.Job("Рабочие · Склад машин", "повезли на экспорт " + sent + " маш.");
		return true;
	}

	private bool StartNextExport(BusinessState wh)
	{
		while (exportQueue.Count > 0)
		{
			string text = exportQueue[0];
			exportQueue.RemoveAt(0);
			int num = Cars().IndexOf(text);
			if (num < 0)
			{
				continue;
			}
			VehicleCargoCore.Decode(text, out var model, out var plate);
			nextSaleAt = 0;
			if (StartSale(wh, num, model, plate, exportBuyer))
			{
				if (exportQueue.Count > 0)
				{
					Notification.PostTicker("После этой машины ещё " + exportQueue.Count + " — они ждут у склада.", isImportant: true);
				}
				return true;
			}
			exportQueue.Clear();
			return false;
		}
		return false;
	}

	private bool StartSale(BusinessState wh, int index, int model, int plate, int buyer)
	{
		if (wh != Wh() || saleCar != null || target != null || buyer < 0 || buyer > 2)
		{
			return false;
		}
		int num = nextSaleAt - Game.GameTime;
		if (num > 0)
		{
			Notification.PostTicker("~r~Следующий экспорт через " + num / 60000 + ":" + (num / 1000 % 60).ToString("00") + ".", isImportant: true);
			return false;
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists() || character.IsDead)
		{
			return false;
		}
		int num2 = VehicleCargoCore.RangeOf(model);
		long num3 = VehicleCargoCore.Commission[num2, buyer];
		if (Game.Player.Money < num3)
		{
			Notification.PostTicker("~r~Не хватает денег на тюнинг для покупателя.", isImportant: true);
			return false;
		}
		Model model2 = new Model(VehicleCargoCore.Models[model]);
		if (!model2.Request(4000))
		{
			return false;
		}
		Vehicle vehicle;
		try
		{
			vehicle = World.CreateVehicle(model2, Entrances[wh.Location], EntranceHeading[wh.Location]);
			MissionCar.Mark(vehicle);
		}
		finally
		{
			model2.MarkAsNoLongerNeeded();
		}
		if (vehicle == null || !vehicle.Exists())
		{
			return false;
		}
		state.Bank = Game.Player.Money;
		bool flag = false;
		try
		{
			flag = VehicleCargoCore.TryReserveExport(state, index, VehicleCargoCore.Encode(model, plate), num3, save);
		}
		catch (Exception ex)
		{
			GssiLog.Write("vcargo export reservation: " + ex.Message);
		}
		finally
		{
			if (!flag)
			{
				vehicle.Delete();
			}
		}
		if (!flag)
		{
			Notification.PostTicker("~r~Не удалось оформить экспорт автомобиля.", isImportant: true);
			return false;
		}
		Game.Player.Money = (int)state.Bank;
		laptop.Visible = false;
		GTA.UI.Screen.FadeOut(400);
		Script.Wait(500);
		Despawn();
		saleCar = vehicle;
		saleCar.IsPersistent = true;
		saleCar.Mods.LicensePlate = VehicleCargoCore.Plates[model][plate];
		if (buyer > 0)
		{
			saleCar.Mods.InstallModKit();
			saleCar.Mods[VehicleModType.Engine].Index = Math.Min(buyer + 1, saleCar.Mods[VehicleModType.Engine].Count - 1);
			saleCar.Mods[VehicleToggleModType.Turbo].IsInstalled = buyer == 2;
			saleCar.Mods.PrimaryColor = ((buyer == 2) ? VehicleColor.Chrome : VehicleColor.MetallicBlack);
		}
		character.SetIntoVehicle(saleCar, VehicleSeat.Driver);
		Script.Wait(300);
		GTA.UI.Screen.FadeIn(500);
		saleModel = model;
		saleBuyer = buyer;
		saleDrop = VehicleCargoData.SellDrop[VehicleCargoCore.PickSellDrop(buyer, (int i) => VehicleCargoData.SellDrop[i].DistanceTo(Entrances[wh.Location]) >= 1200f, rng)];
		saleBlip = BlipReg.Make(saleDrop);
		saleBlip.Color = BlipColor.Yellow;
		saleBlip.ShowRoute = true;
		saleBlip.Name = "Покупатель";
		saleDeadline = Game.GameTime + 900000;
		salePayoutRetryAt = 0;
		racersAt = Game.GameTime + 20000;
		GssiLog.Write("vcargo: sale " + VehicleCargoCore.Models[model] + " to buyer " + buyer + " fee " + num3);
		CargoScreen.Add(state, "vSaleTries", 1L);
		Notification.PostTicker("~b~Ad-Hawk~s~: доставьте " + VehicleCargoCore.Labels[model] + " покупателю за 15 минут. Ожидайте уличных гонщиков.", isImportant: true);
		return true;
	}

	private void SpawnRacers()
	{
		Model model = new Model("sultanrs");
		Model model2 = new Model(PedHash.Korean02GMY);
		if (!model.Request(3000) || !model2.Request(3000))
		{
			return;
		}
		int num = VehicleCargoCore.RacerPairs[saleBuyer];
		for (int i = 0; i < num * 2; i++)
		{
			Vector3 nextPositionOnStreet = World.GetNextPositionOnStreet(saleCar.Position - saleCar.ForwardVector * (120f + 25f * (float)i));
			Vehicle vehicle = World.CreateVehicle(model, nextPositionOnStreet, saleCar.Heading);
			if (vehicle == null)
			{
				continue;
			}
			vehicle.Mods.PrimaryColor = VehicleColor.MetallicBlue;
			racerCars.Add(vehicle);
			for (int j = -1; j <= 0; j++)
			{
				Ped ped = vehicle.CreatePedOnSeat((VehicleSeat)j, model2);
				if (!(ped == null))
				{
					ped.Weapons.Give((i % 2 == 0) ? WeaponHash.Pistol : WeaponHash.MicroSMG, 300, equipNow: true, isAmmoLoaded: true);
					ped.RelationshipGroup = Game.GenerateHash("HATES_PLAYER");
					ped.Task.Combat(Game.Player.Character);
					racers.Add(ped);
				}
			}
		}
		model.MarkAsNoLongerNeeded();
		model2.MarkAsNoLongerNeeded();
	}

	private void UpdateSale(BusinessState wh)
	{
		if (saleCar == null)
		{
			return;
		}
		if (!saleCar.Exists() || saleCar.IsDead || Game.GameTime > saleDeadline)
		{
			EndSale(ok: false);
			return;
		}
		if (racersAt > 0 && Game.GameTime > racersAt)
		{
			racersAt = 0;
			SpawnRacers();
		}
		int num = saleDeadline - Game.GameTime;
		if (num < 300000)
		{
			GTA.UI.Screen.ShowSubtitle("Доставка: " + num / 60000 + ":" + (num / 1000 % 60).ToString("00"), 100);
		}
		if (saleCar.Position.DistanceTo(saleDrop) < 40f)
		{
			World.DrawMarker(MarkerType.Cylinder, saleDrop - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(5f, 5f, 1f), Color.FromArgb(120, 240, 200, 80));
		}
		if (Game.GameTime >= salePayoutRetryAt && saleCar.Position.DistanceTo(saleDrop) < 7f && saleCar.Speed < 2f)
		{
			EndSale(ok: true);
		}
	}

	private static float HealthPct(Vehicle v)
	{
		return Function.Call<float>(Hash.GET_VEHICLE_HEALTH_PERCENTAGE, v.Handle, 1000f, 1000f, 1000f, 1000f, 1000f, 1000f);
	}

	private static int DamagedDoors(Vehicle v)
	{
		int num = 0;
		for (int i = 0; i < 6; i++)
		{
			if (Function.Call<bool>(Hash.IS_VEHICLE_DOOR_DAMAGED, v.Handle, i))
			{
				num++;
			}
		}
		return num;
	}

	private void EndSale(bool ok)
	{
		if (ok)
		{
			long num = VehicleCargoCore.Gross[VehicleCargoCore.RangeOf(saleModel), saleBuyer];
			long num2 = VehicleCargoCore.DamagedPayout(VehicleCargoCore.RangeOf(saleModel), saleBuyer, HealthPct(saleCar), DamagedDoors(saleCar));
			long num3 = Game.Player.Money + num2;
			if (num3 > int.MaxValue)
			{
				salePayoutRetryAt = Game.GameTime + 5000;
				Notification.PostTicker("~r~Освободите место для выплаты в денежном балансе.", isImportant: true);
				return;
			}
			long bank = state.Bank;
			state.Bank = num3;
			CargoScreen.Add(state, "vSold", 1L);
			CargoScreen.Add(state, "vEarned", num2);
			try
			{
				save();
			}
			catch (Exception ex)
			{
				state.Bank = bank;
				salePayoutRetryAt = Game.GameTime + 5000;
				GssiLog.Write("vcargo payout save: " + ex.Message);
				return;
			}
			Game.Player.Money = (int)num3;
			CargoCore.JobDone(state);
			Notification.PostTicker("~g~Машина продана:~s~ $" + num2.ToString("N0") + ((num2 < num) ? (" (вычет за повреждения $" + (num - num2).ToString("N0") + ")") : ""), isImportant: true);
			GssiLog.Write("vcargo: sold " + VehicleCargoCore.Models[saleModel] + " for " + num2);
			exportSold++;
			Ped character = Game.Player.Character;
			if (character.IsInVehicle(saleCar))
			{
				character.Task.LeaveVehicle(saleCar, closeDoor: false);
			}
		}
		else
		{
			collectionOk = false;
			Notification.PostTicker("~r~Продажа провалена~s~ — машина потеряна.", isImportant: true);
			GssiLog.Write("vcargo: sale failed");
		}
		if (saleBlip != null && saleBlip.Exists())
		{
			saleBlip.Delete();
		}
		if (saleCar != null && saleCar.Exists())
		{
			saleCar.IsPersistent = false;
			saleCar.MarkAsNoLongerNeeded();
		}
		foreach (Ped racer in racers)
		{
			if (racer != null && racer.Exists())
			{
				racer.MarkAsNoLongerNeeded();
			}
		}
		foreach (Vehicle racerCar in racerCars)
		{
			if (racerCar != null && racerCar.Exists())
			{
				racerCar.MarkAsNoLongerNeeded();
			}
		}
		racers.Clear();
		racerCars.Clear();
		saleCar = null;
		saleBlip = null;
		saleModel = -1;
		nextSaleAt = Game.GameTime + VehicleCargoCore.SellCooldownMs(exportSold);
		if (exportQueue.Count > 0)
		{
			BusinessState businessState = Wh();
			if (businessState != null)
			{
				Script.Wait(1500);
				if (!StartNextExport(businessState))
				{
					collectionOk = false;
					FinishCollection();
				}
			}
			else
			{
				exportQueue.Clear();
				collectionOk = false;
				FinishCollection();
			}
		}
		else
		{
			FinishCollection();
		}
	}

	public string Summary(PlayerState s)
	{
		state = s;
		BusinessState businessState = Wh();
		return (businessState == null) ? null : ("Склад автомобилей " + VehicleCargoCore.WarehouseNames[businessState.Location] + ": " + Cars().Count + "/" + 40);
	}

	public void Cleanup()
	{
		if (screen.Active)
		{
			screen.Close();
		}
		Despawn();
		if (blip != null && blip.Exists())
		{
			blip.Delete();
		}
		if (target != null)
		{
			EndSource(ok: false, "скрипт перезагружен");
		}
		if (saleCar != null)
		{
			EndSale(ok: false);
		}
	}
}
