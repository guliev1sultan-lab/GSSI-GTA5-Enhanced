using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;
using GssiPhone;

namespace GssiLife;

public sealed class GssiLifeScript : Script
{

	public static GssiLifeScript Instance;

	public void OpenMarketMenu() { market.Visible = true; }

	public void OpenSite() { OpenAllSites(); }

	public PlayerState StateForMenu => state;

	public void SaveNow() { try { Save(); } catch (Exception ex) { GssiLog.Write("save: " + ex.Message); } }

	public void OpenManagerMenu() { manager.Visible = true; }

	public void OpenTerminal() { if (mct != null && !mct.Active) mct.Open(state, Save); }

	public void OpenMazeBankSite() { if (state != null) OpenPropertySite(); }

	public void OpenInternet()
	{
		if (state == null) return;
		mazeBank.OpenOwnSite = () => propertySite.Open(state, QuotePropertySite, BuyPropertySite);
		mazeBank.OpenStoryInternet = () => GameInternet.Open();
		mazeBank.Save = Save;
		OnlineShopSites.OpenKosatka = () => { mazeBank.Close(); KosatkaShop.OpenFromWarstock(state, Save); };
		OnlineShopSites.Save = Save;
		mazeBank.Open(state, QuotePropertySite, BuyPropertySite, () => GameInternet.Open(), "WWW_EYEFIND_INFO");
	}

	public void OpenCeoServices() { if (state != null) ceoServices.Open(state); }

	public void OpenConcierge() { }

	public void OpenWarstock() { if (state != null) specialVehicles.Open(state, Save); }

	public void OpenMocShop() { mocMenu.Visible = true; }

	public void OpenTerrorbyteShop() { if (state != null) TerrorbyteShop.Open(state, Save); }
	public void GoYacht() { if (state != null) YachtWorld.GoAboard(state); }
	public void OpenKosatka() { if (state != null) KosatkaShop.Open(state, Save); }

	public bool AnyMenuOpen => pool.AreAnyVisible || (mct != null && mct.Active) || propertySite.Active || mazeBank.Active;

	public System.Collections.Generic.List<(string category, string id, int location)> OwnedBusinesses()
	{
		var list = new System.Collections.Generic.List<(string, string, int)>();
		foreach (BusinessState b in state.Businesses.Values)
			if (b.Owned) list.Add((b.Category ?? "", b.Id ?? "", b.Location));
		return list;
	}

	private readonly ObjectPool pool = new ObjectPool();

	private readonly NativeMenu market = new NativeMenu("Недвижимость", "Недвижимость и бизнесы");

	private readonly NativeMenu autoShops = new NativeMenu("Недвижимость", "Автомастерские");

	private readonly NativeMenu offices = new NativeMenu("Недвижимость", "Офисы CEO (Династия 8)");

	private readonly NativeMenu clubhouses = new NativeMenu("Мэйз Банк: недвижимость", "Клубхаусы MC");

	private readonly NativeMenu bunkers = new NativeMenu("Мэйз Банк: недвижимость", "Бункеры");

	private readonly NativeMenu mocMenu = new NativeMenu("Ворсток", "Мобильный командный центр");

	private readonly PropertySite propertySite = new PropertySite();

	private readonly MazeBankSite mazeBank = new MazeBankSite();

	private readonly StoryLock storyLock = new StoryLock();

	private OnlineScriptProbe probe;

	private MoneyOverride moneyOverride;

	private readonly BunkerWorld bunkerWorld;

	private readonly NativeMenu hangars = new NativeMenu("Мэйз Банк: недвижимость", "Ангары");

	private readonly HangarWorld hangarWorld = new HangarWorld();

	private readonly NativeMenu clubs = new NativeMenu("Мэйз Банк: недвижимость", "Ночные клубы");

	private readonly NightclubWorld clubWorld = new NightclubWorld();

	private readonly TerrorbyteWorld terrorbyte = new TerrorbyteWorld();

	private readonly TerrorbyteJobs terrorbyteJobs = new TerrorbyteJobs();

	private readonly NativeMenu mansions = new NativeMenu("Прикс Люкс", "Особняки");

	private MansionWorld mansionWorld;

	private GssiPhoneContact conciergeContact;

	private readonly List<PropertyWorld> propertyWorlds = new List<PropertyWorld>();

	private readonly SalvageTowWorld towWorld = new SalvageTowWorld();

	private AcidLabWorld acidWorld;

	private readonly NativeMenu others = new NativeMenu("Недвижимость", "Агентство, аркада, свалка, офис поручителя и другие");

	private readonly NativeMenu configure = new NativeMenu("Недвижимость", "Настройка покупки");

	private readonly NativeMenu manager = new NativeMenu("Мои предприятия", "Мои предприятия");

	private readonly Dictionary<string, long> paidPrices = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

	private readonly string statePath;

	private PlayerState state;

	private CustomGssiPhone phone;

	private GssiPhoneContact marketContact;

	private GssiPhoneContact managerContact;

	private int startTime = -1;

	private bool franklinChecked;

	private PropertyOffer selectedOffer;

	private PurchaseOptions selectedOptions = new PurchaseOptions();

	private NativeItem totalItem;

	private readonly AutoShopWorld autoShopWorld;

	private readonly ExportsWorld exportsWorld;

	private readonly OfficeWorld officeWorld;

	private readonly WarehouseHeat warehouseHeat = new WarehouseHeat();

	private readonly NpcDelivery npcDelivery = new NpcDelivery();

	private readonly CeoServices ceoServices;

	private readonly SpecialVehicleWorld specialVehicles;

	private readonly VipWorkWorld vipWork;

	private GssiPhoneContact ceoContact;

	private readonly CargoWorld cargoWorld;

	private readonly VehicleCargoWorld vcargoWorld;

	private readonly ClubhouseWorld clubhouseWorld = new ClubhouseWorld();

	private readonly ClubhouseContracts clubhouseContracts;

	private readonly McFactoryWorld mcFactoryWorld = new McFactoryWorld();

	private MctScreen mct;

	private static readonly Control[] SwitchControls = new Control[5]
	{
		Control.CharacterWheel,
		Control.SelectCharacterMichael,
		Control.SelectCharacterFranklin,
		Control.SelectCharacterTrevor,
		Control.SelectCharacterMultiplayer
	};

	private int fixedStylesAt = -100000;

	private bool franklinWasLoading = true;

	private int franklinArmAt = -1;

	private void AlwaysFranklin()
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists() || me.IsDead) return;
		int h = me.Model.Hash;
		bool story = h == new Model(PedHash.Michael).Hash || h == new Model(PedHash.Trevor).Hash;
		if (!story)
		{
			GssiLog.Write("startup: player model " + h + " — not Michael/Trevor, no switch");
			return;
		}
		Model model = new Model(PedHash.Franklin);
		if (!model.Request(5000)) { GssiLog.Write("startup: Franklin model not loaded"); return; }
		bool ok = Game.Player.ChangeModel(model);
		model.MarkAsNoLongerNeeded();
		if (ok)
		{
			Function.Call(Hash.SET_PED_DEFAULT_COMPONENT_VARIATION, Game.Player.Character);
			Notification.PostTicker("Игра за Франклина.", isImportant: true);
		}
		GssiLog.Write("startup: player model " + h + " -> Franklin " + (ok ? "ok" : "failed"));
	}

	private void EnsureFranklinOnce()
	{
		if (franklinChecked || startTime < 0 || Game.GameTime - startTime < 6000 || Game.IsLoading || Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT))
		{
			return;
		}
		franklinChecked = true;
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return;
		}
		if (character.Model.Hash == new Model(PedHash.Franklin).Hash)
		{
			GssiLog.Write("startup: player is Franklin");
			return;
		}
		int hash = character.Model.Hash;
		Model model = new Model(PedHash.Franklin);
		if (!model.Request(5000))
		{
			GssiLog.Write("startup: Franklin model not loaded");
			return;
		}
		bool flag = Game.Player.ChangeModel(model);
		model.MarkAsNoLongerNeeded();
		if (flag)
		{
			Function.Call(Hash.SET_PED_DEFAULT_COMPONENT_VARIATION, Game.Player.Character);
		}
		GssiLog.Write("startup: player model " + hash + " -> Franklin " + (flag ? "ok" : "failed"));
		if (flag)
		{
			Notification.PostTicker("GssiLife: игра продолжается за Франклина.", isImportant: true);
		}
	}

	public GssiLifeScript()
	{
		string text = Path.Combine(base.BaseDirectory, "GssiLife");
		Directory.CreateDirectory(text);
		Instance = this;
		statePath = Path.Combine(text, "state.azl");
		state = StateStore.LoadSafe(statePath);
		GssiLedger.State = state;
		BusinessBank.SaveHook = Save;
		MapMarket.State = state;
		MapMarket.BuySite = BuyPropertySite;
		MapMarket.QuoteSite = QuotePropertySite;
		MapMarket.SaveState = Save;
		bunkerWorld = new BunkerWorld(pool);
		pool.Add(market);
		pool.Add(autoShops);
		pool.Add(configure);
		pool.Add(manager);
		GssiLog.Init(text);
		OwnerPicks.Load(text);
		UgcDump.Base = text;
		probe = new OnlineScriptProbe(text);
		moneyOverride = new MoneyOverride(text);
		autoShopWorld = new AutoShopWorld(pool, Save, text);
		BunkerWorld obj = bunkerWorld;
		Action<Vehicle> openMocWorkshop = delegate(Vehicle vehicle)
		{
			VehicleWorkshop.Open(vehicle, "Мастерская");
		};
		obj.OpenMocWorkshop = openMocWorkshop;
		hangarWorld.OpenWorkshop = delegate(Vehicle vehicle)
		{
			VehicleWorkshop.Open(vehicle, "Мастерская");
		};
		exportsWorld = new ExportsWorld(Save);
		officeWorld = new OfficeWorld(pool, Save);
		ceoServices = new CeoServices(pool);
		specialVehicles = new SpecialVehicleWorld(pool);

		specialVehicles.OpenWorkshopTuning = delegate(Vehicle car, Func<Vehicle, bool> commit) { VehicleWorkshop.Open(car, "Мастерская", commit); };
		clubhouseWorld.Life = new ClubhouseLife(pool);
		clubhouseWorld.Customer = new CustomerBikes(pool);
		clubhouseContracts = new ClubhouseContracts(pool);
		clubhouseWorld.Life.OpenBikeShop = delegate(Vehicle bike)
		{
			VehicleWorkshop.Open(bike, "Мастерская клубхауса");
		};
		clubhouseWorld.Life.OpenContracts = delegate(PlayerState ps, Action sv)
		{
			clubhouseContracts.Open(ps, sv);
		};
		vipWork = new VipWorkWorld(pool);
		ceoServices.OpenVipWork = delegate
		{
			vipWork.Open();
		};
		ceoServices.OpenSpecialVehicles = delegate
		{
			specialVehicles.Open(state, Save);
		};
		officeWorld.OpenCeoServices = delegate
		{
			ceoServices.Open(state);
		};
		cargoWorld = new CargoWorld(pool, Save);
		officeWorld.OpenCargo = delegate
		{
			cargoWorld.OpenCatalog(state);
		};
		officeWorld.MixedGoodsStatus = () => cargoWorld.MixedGoodsStatus(state);
		officeWorld.StartMixedGoods = () => cargoWorld.StartMixedGoods(state);
		vcargoWorld = new VehicleCargoWorld(pool, Save);
		vcargoWorld.OpenBasement = delegate
		{
			specialVehicles.EnterBasement(state, Save);
		};
		mct = new MctScreen(bunkerWorld, hangarWorld, clubWorld, cargoWorld, vcargoWorld, mcFactoryWorld);
		MctScreen.Current = mct;
		officeWorld.CanParkPersonalVehicle = (Vehicle car) => !autoShopWorld.ManagesVehicle(car) && !exportsWorld.ManagesVehicle(car) && !cargoWorld.ManagesVehicle(car) && !vcargoWorld.ManagesVehicle(car) && !ceoServices.ManagesVehicle(car) && !specialVehicles.ManagesVehicle(car) && !clubhouseContracts.ManagesVehicle(car) && !vipWork.ManagesVehicle(car) && !mcFactoryWorld.ManagesVehicle(car) && !bunkerWorld.ManagesVehicle(car) && !hangarWorld.ManagesVehicle(car) && !clubWorld.ManagesVehicle(car) && !terrorbyte.ManagesVehicle(car) && !AutoShopContracts.ManagesVehicle(car) && !terrorbyteJobs.ManagesVehicle(car) && (mansionWorld == null || !mansionWorld.ManagesVehicle(car)) && !towWorld.ManagesVehicle(car) && !AgencyContractRun.ManagesVehicle(car) && !AgencyGarage.ManagesVehicle(car) && !FacilityGarage.ManagesVehicle(car) && (acidWorld == null || !acidWorld.ManagesVehicle(car));
		officeWorld.OpenWorkshopTuning = delegate(Vehicle car, Func<Vehicle, bool> commit)
		{
			VehicleWorkshop.Open(car, "Мастерская офиса CEO", commit);
		};
		officeWorld.Securo = new SecuroServScreen(cargoWorld, vcargoWorld);
		officeWorld.Securo.OpenPropertySite = OpenPropertySite;
		officeWorld.OpenVehicleCargo = delegate
		{
			vcargoWorld.OpenCatalog(state);
		};
		pool.Add(offices);
		pool.Add(clubhouses);
		market.AddSubMenu(autoShops).Title = "Автомастерские";
		market.AddSubMenu(offices).Title = "Офисы CEO";
		market.AddSubMenu(clubhouses).Title = "Клубхаусы MC";
		clubhouses.Shown += delegate
		{
			BuildClubhouses();
		};
		pool.Add(bunkers);
		market.AddSubMenu(bunkers).Title = "Бункеры";
		bunkers.Shown += delegate
		{
			BuildBunkers();
		};
		pool.Add(mocMenu);
		market.AddSubMenu(mocMenu).Title = "Мобильный командный центр";
		mocMenu.Shown += delegate
		{
			BuildMocMenu();
		};
		pool.Add(hangars);
		market.AddSubMenu(hangars).Title = "Ангары";
		hangars.Shown += delegate
		{
			BuildHangars();
		};
		pool.Add(clubs);
		market.AddSubMenu(clubs).Title = "Ночные клубы";
		clubs.Shown += delegate
		{
			BuildClubs();
		};
		NativeItem tbItem = new NativeItem("Терробайт", "Benefactor Terrorbyte: покупка, отделка, улучшения, вызов");
		tbItem.Activated += delegate
		{
			market.Visible = false;
			OpenTerrorbyteShop();
		};
		market.Add(tbItem);
		OnlineShopSites.OpenTerrorbyte = () => { mazeBank.Close(); if (state != null) TerrorbyteShop.OpenFromWarstock(state, Save); };
		clubWorld.HasTerrorbyte = () => TerrorbyteCore.Owned(state);
		clubWorld.DriveTerrorbyte = delegate
		{
			BusinessState businessState = NightclubCore.Owned(state);
			if (businessState != null)
			{
				terrorbyte.Deliver(state, NightclubCatalog.Sites[businessState.Location].CarSpawn, Save);
			}
		};
		terrorbyte.OpenVehicleWorkshop = delegate(Vehicle vehicle)
		{
			VehicleWorkshop.Open(vehicle, "Мастерская");
		};
		AgencyGarage.OpenWorkshop = delegate(Vehicle car, Func<Vehicle, bool> commit)
		{
			VehicleWorkshop.Open(car, "Мастерская", commit);
		};
		FacilityGarage.OpenWorkshop = delegate(Vehicle car, Func<Vehicle, bool> commit)
		{
			VehicleWorkshop.Open(car, "Мастерская", commit);
		};
		FacilityGarage.CanStore = (Vehicle car) => officeWorld.CanParkPersonalVehicle(car);
		terrorbyte.StartJob = delegate(int code)
		{
			Action closed = delegate
			{
			};
			try
			{
				switch (code)
				{
				case 4:
					return (!hangarWorld.OpenRemote(state, Save, closed)) ? 1 : 0;
				case 5:
				{
					List<int> list = cargoWorld.OwnedIndices(state);
					return (list.Count <= 0 || !cargoWorld.OpenRemote(list[0], sell: false)) ? 1 : 0;
				}
				case 6:
					return (!vcargoWorld.OpenRemote(closed)) ? 1 : 0;
				case 7:
					return (!bunkerWorld.OpenRemote(state, Save, closed)) ? 1 : 0;
				case 8:
				{
					for (int i = 0; i < McFactoryCatalog.Factories.Length; i++)
					{
						if (McPurchases.Owned(state, McFactoryCatalog.Factories[i].Category) != null && mcFactoryWorld.OpenRemote(state, Save, i))
						{
							return 0;
						}
					}
					return 1;
				}
				default:
					return terrorbyteJobs.Start(state, code - 9, Save);
				}
			}
			catch (Exception ex)
			{
				GssiLog.Write("terrorbyte job " + code + ": " + ex.Message);
				return 1;
			}
		};

		KosatkaWorld.OpenPlanning = () => Heists.HeistMenu.OpenHeist("cayo");
		SmallBusinesses.Register();
		FixedStyles.HideChoices();
		acidWorld = new AcidLabWorld(pool);
		foreach (PropertyDef item in PropertyRegistry.All)
		{
			propertyWorlds.Add(new PropertyWorld(item, pool));
		}
		pool.Add(others);
		market.AddSubMenu(others).Title = "Агентство, аркада, свалка, офис поручителя и другие";
		others.Shown += delegate
		{
			BuildOthers();
		};
		McSales.BonusPercent = (int t) => SmallBusinesses.SaleBonusPercent(state, McFactoryCatalog.Factories[t].Category);
		HangarCore.FrontBonus = () => SmallBusinesses.SaleBonusPercent(state, "hangar");
		NativeItem nativeItem = new NativeItem("Мой офис: ремонт и улучшения", "Династия 8: интерьер, помощник, сейф, шкафчик, жильё");
		nativeItem.Activated += delegate
		{
			market.Visible = false;
			officeWorld.OpenRenovation(state);
		};
		market.Add(nativeItem);
		NativeItem nativeItem2 = new NativeItem("Сайты недвижимости", "Мэйз Банк: недвижимость, Династия 8 и Прикс Люкс");
		nativeItem2.Activated += delegate
		{
			market.Visible = false;
			OpenAllSites();
		};
		market.Add(nativeItem2);
		offices.Shown += delegate
		{
			BuildOffices();
		};
		market.Add(new NativeItem("Другие категории добавляются по этапам")
		{
			Enabled = false
		});
		autoShops.Shown += delegate
		{
			BuildAutoShops();
		};
		manager.Shown += delegate
		{
			BuildManager();
		};
		base.Tick += OnTick;
		base.Aborted += delegate
		{
			var swAll = System.Diagnostics.Stopwatch.StartNew();
			GssiLog.Write("abort: start");
			Action<string, Action> step = delegate(string n, Action a)
			{
				var sw = System.Diagnostics.Stopwatch.StartNew();
				try { a(); } catch (Exception exA) { GssiLog.Write("abort " + n + ": " + exA.Message); }
				if (sw.ElapsedMilliseconds > 30) GssiLog.Write("abort " + n + " " + sw.ElapsedMilliseconds + " ms");
			};
			step("ifmctnullmct.Active", delegate
			{
				if (mct != null && mct.Active)
				{
					mct.Close();
				}
			});
			step("ifclubhouseContractsnull", delegate
			{
				if (clubhouseContracts != null)
				{
					clubhouseContracts.Cleanup();
				}
			});
			step("autoShopWorld.Cleanup", delegate
			{
				autoShopWorld.Cleanup();
			});
			step("exportsWorld.Cleanup", delegate
			{
				exportsWorld.Cleanup();
			});
			step("officeWorld.Cleanup", delegate
			{
				officeWorld.Cleanup();
			});
			step("warehouseHeat.Cleanup", delegate
			{
				warehouseHeat.Cleanup();
			});
			step("npcDelivery.Cleanup", delegate
			{
				npcDelivery.Cleanup();
			});
			step("LaptopApps.Cleanup", delegate
			{
				LaptopApps.Cleanup();
			});
			step("BountyBoard.Cleanup", delegate
			{
				BountyBoard.Cleanup();
			});
			step("CrewJobs.Cleanup", delegate
			{
				CrewJobs.Cleanup();
			});
			step("tryHeists.HeistMenu.Cleanupcatc", delegate
			{
				try { Heists.HeistMenu.Cleanup(); } catch (Exception exHeist) { GssiLog.Write("heists cleanup: " + exHeist.Message); }
				try { CityRobbery.Cleanup(); } catch { }
				try { IslandFreeRoam.Cleanup(); } catch { }
				try { CityInteriors.Cleanup(); } catch { }
				try { WeedFields.Cleanup(); } catch { }
				try { IslandLife.Cleanup(); } catch { }
				try { IslandLink.Cleanup(); } catch { }
			});
			step("GarmentMission.Cleanup", delegate
			{
				GarmentMission.Cleanup();
			});
			step("GarmentFiles.Cleanup", delegate
			{
				GarmentFiles.Cleanup();
			});
			step("SiteGuards.Cleanup", delegate
			{
				SiteGuards.Cleanup();
			});
			step("EntranceGuards.Cleanup", delegate
			{
				EntranceGuards.Cleanup();
			});
			step("BusinessPatrols.Cleanup", delegate
			{
				BusinessPatrols.Cleanup();
			});
			step("InteriorMapFix.Cleanup", delegate
			{
				InteriorMapFix.Cleanup();
			});
			step("ceoServices.Cleanup", delegate
			{
				ceoServices.Cleanup();
			});
			step("specialVehicles.Cleanup", delegate
			{
				specialVehicles.Cleanup();
			});
			step("vipWork.Cleanup", delegate
			{
				vipWork.Cleanup();
			});
			step("cargoWorld.Cleanup", delegate
			{
				cargoWorld.Cleanup();
			});
			step("vcargoWorld.Cleanup", delegate
			{
				vcargoWorld.Cleanup();
			});
			step("clubhouseWorld.Cleanup", delegate
			{
				clubhouseWorld.Cleanup();
			});
			step("mcFactoryWorld.Cleanup", delegate
			{
				mcFactoryWorld.Cleanup();
			});
			step("bunkerWorld.Cleanup", delegate
			{
				bunkerWorld.Cleanup();
			});
			step("hangarWorld.Cleanup", delegate
			{
				hangarWorld.Cleanup();
			});
			step("clubWorld.Cleanup", delegate
			{
				clubWorld.Cleanup();
			});
			step("terrorbyte.Cleanup", delegate
			{
				terrorbyte.Cleanup();
			});
			step("terrorbyteJobs.Cleanup", delegate
			{
				terrorbyteJobs.Cleanup();
			});
			step("AutoShopContracts.Cleanup", delegate
			{
				AutoShopContracts.Cleanup();
			});
			step("mansionWorld.Cleanup", delegate
			{

			});
			step("tryYachtWorld.CleanupcatchExc", delegate
			{
				try { YachtWorld.Cleanup(); } catch (Exception exY) { GssiLog.Write("yacht cleanup: " + exY.Message); }
			});
			step("tryKosatkaWorld.CleanupcatchE", delegate
			{
				try { KosatkaWorld.Cleanup(); } catch (Exception exKos) { GssiLog.Write("kosatka cleanup: " + exKos.Message); }
			});
			step("foreachPropertyWorldpropertyWorldin", delegate
			{
				foreach (PropertyWorld propertyWorld in propertyWorlds)
				{
					try { propertyWorld.Cleanup(); } catch (Exception exPw) { GssiLog.Write("property cleanup: " + exPw.Message); }
				}
			});
			step("towWorld.Cleanup", delegate
			{
				towWorld.Cleanup();
			});
			step("AgencyContractRun.Cleanup", delegate
			{
				AgencyContractRun.Cleanup();
			});
			step("AgencyGarage.Clear", delegate
			{
				AgencyGarage.Clear();
			});
			step("FacilityGarage.Clear", delegate
			{
				FacilityGarage.Clear();
			});
			step("acidWorld.Cleanup", delegate
			{
				acidWorld.Cleanup();
			});
			step("propertySite.Close", delegate
			{
				propertySite.Close();
			});
			step("mazeBank.Close", delegate
			{
				mazeBank.Close();
			});
			step("Save", delegate
			{
				Save();
			});
			step("Assistants", delegate { Assistants.Cleanup(); });
			step("EntranceBook", delegate { EntranceBook.Cleanup(); });
			GssiLog.Write("abort: done " + swAll.ElapsedMilliseconds + " ms");
		};
	}

	private void EnsurePhone()
	{
		if (phone != null)
		{
			return;
		}
		if (startTime < 0)
		{
			startTime = Game.GameTime;
		}
		else if (Game.GameTime - startTime >= 4500)
		{
			phone = new CustomGssiPhone();

			PhoneBusiness.OpenRealEstate = OpenAllSites;
			PhoneBusiness.OpenAllBusinesses = delegate { manager.Visible = true; };
			PhoneBusiness.OpenCeo = delegate { ceoServices.Open(state); };
			PhoneBusiness.OpenConcierge = null;
			managerContact = new GssiPhoneContact("GSSI · Помощник");
			managerContact.Icon = ContactIcon.MP_ProfBoss;
			managerContact.DialTimeout = 900;
			managerContact.Answered += delegate
			{
				phone.Close(800);
				PhoneBusiness.Open(state, Save);
			};
			phone.Contacts.Add(managerContact);
		}
	}

	private static bool mpMapsOn;

	private bool entranceGuardsCleaned;

	private void OnTick(object sender, EventArgs e)
	{

		if (!mpMapsOn && !Game.IsLoading && Game.GameTime > 5000)
		{
			mpMapsOn = true;
			Function.Call((Hash)0x0888C3502DBBEEF5UL);
			GssiLog.Write("startup: MP DLC maps loaded");
		}

		if (state != null && Game.GameTime > 15000 && MazeBankSite.FixClub20261204(state)) { try { Save(); } catch { } }
		if (state != null && Game.GameTime > 15000 && MazeBankSite.FixClubDancers20261204(state)) { try { Save(); } catch { } }
		if (state != null && Game.GameTime > 15000 && !state.Data.ContainsKey("fix.salvage.1203"))
		{
			state.Data["fix.salvage.1203"] = "1";
			BusinessState sy = state.Businesses.Values.FirstOrDefault(x => x.Owned && x.Category == "salvage_yard");
			if (sy != null)
			{
				int d = sy.Decor;
				d = (d & ~(15 << 4)) | (1 << 4);
				d = (d & ~(15 << 8)) | (2 << 8);
				d = (d & ~(15 << 16)) | (1 << 16);
				sy.Decor = d;
				GssiEconomy.Money += 1100000;
				GssiLog.Write("fix salvage: decor=" + d + " refund 1100000");
				Notification.PostTicker("~g~Свалка:~s~ новый эвакуатор и персонал стоят, переплата $1 100 000 возвращена.", isImportant: true);
			}
			try { Save(); } catch { }
		}
		InteriorMapFix.Tick();

		DeadBlips.Tick();

		if (moneyOverride != null)
		{
			moneyOverride.Tick(state);
		}
		EnsurePhone();
		TextInput.Tick();
		if (GssiEconomy.Tick(state))
		{
			try { Save(); } catch (Exception exEco) { GssiLog.Write("economy save: " + exEco.Message); }
		}
		Reputation.Tick(state);
		if (GangLink.Tick(state))
		{
			try { Save(); } catch (Exception exGang) { GssiLog.Write("gang link save: " + exGang.Message); }
		}

		bool loadingNow = Game.IsLoading || Function.Call<bool>(Hash.GET_IS_LOADING_SCREEN_ACTIVE);
		if (franklinWasLoading && !loadingNow) franklinArmAt = Game.GameTime + 4000;
		franklinWasLoading = loadingNow;
		if (franklinArmAt > 0 && Game.GameTime > franklinArmAt && !loadingNow && !Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT) && !Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS))
		{
			franklinArmAt = -1;
			AlwaysFranklin();
		}
		if (Game.GameTime - fixedStylesAt > 1000)
		{
			fixedStylesAt = Game.GameTime;
			if (FixedStyles.ApplyAll(state))
			{
				try
				{
					Save();
				}
				catch (Exception ex)
				{
					GssiLog.Write("fixed styles save: " + ex.Message);
				}
			}
		}
		if (phone != null)
		{
			phone.Update();
		}
		pool.Process();
		MenuWheel.Tick(pool);
		bool flag = pool.AreAnyVisible || VaultMenu.Visible || propertySite.Active || mazeBank.Active || mct.Active || KosatkaShop.Visible || TerrorbyteShop.Visible || VehicleWorkshop.Visible;
		EntranceBook.Tick(state);
		autoShopWorld.Tick(state, flag);
		exportsWorld.Tick(state, OwnsAutoShop());
		officeWorld.Tick(state, flag);
		warehouseHeat.Tick(state, Save);
		npcDelivery.Tick(state, Save);
		McExtras.Tick(state);
		DirtyMoney.Tick(state, Save);
		BusinessBank.Tick();
		VaultMenu.Tick();
		VehicleWear.Tick(state);
		LaptopExtras.Tick(Save);
		LaptopApps.Tick(state, Save);
		PhoneBusiness.Tick();
		SalvageChop.Tick(state, Save);
		ArcadeGames.Tick();
		SalvageComputer.Tick();
		InteriorProps.Tick();
		BountyBoard.Tick();
		CrewJobs.Tick(state, Save);
		try { Assistants.Tick(state, Save); } catch (Exception exDisp) { GssiLog.Write("assistant tick: " + exDisp.Message); }
		CarwashExtras.Tick(state, Save);
		GarmentExtras.Tick(state, Save);
		try { Heists.HeistMenu.Tick(state, Save, flag); } catch (Exception exHeist) { GssiLog.Write("heists tick: " + exHeist.Message); }
		IslandLink.Tick();
		try { CityRobbery.Tick(state, Save); } catch (Exception exCr) { GssiLog.Write("city robbery tick: " + exCr.Message); }
		try { CityInteriors.Tick(); } catch (Exception exCi) { GssiLog.Write("city interiors tick: " + exCi.Message); }
		try { ClubhouseHarmony.Tick(); } catch { }
		try { WeedFields.Tick(); } catch (Exception exWf) { GssiLog.Write("weed fields tick: " + exWf.Message); }
		try { IslandLife.Tick(); } catch (Exception exIl) { GssiLog.Write("island life tick: " + exIl.Message); }
		try { IslandFreeRoam.Tick(state, Save); } catch (Exception exIsl) { GssiLog.Write("island theft tick: " + exIsl.Message); }

		if (!entranceGuardsCleaned) { entranceGuardsCleaned = true; EntranceGuards.Cleanup(); }
		BusinessPatrols.Tick(state);
		ceoServices.Tick(state);
		specialVehicles.Tick(state, Save);
		vipWork.Tick(state);
		cargoWorld.Tick(state, flag);
		vcargoWorld.Tick(state, flag);
		clubhouseWorld.Tick(state, flag, Save);
		clubhouseContracts.Tick(state, Save);
		mcFactoryWorld.Tick(state, flag, Save);
		bunkerWorld.Tick(state, flag, Save);
		hangarWorld.Tick(state, flag, Save);
		clubWorld.Tick(state, flag, Save);
		terrorbyteJobs.Tick(state, Save);
		BusinessState businessState = NightclubCore.Owned(state);
		terrorbyte.Tick(state, flag, Save, (businessState != null) ? NightclubCatalog.Sites[businessState.Location].CarSpawn : Vector3.Zero);
		OnlineBuildings.Tick(state);
		MansionsRemoved.Tick(state, Save);
		SmokeOnlineRemoved.Tick(state, Save);
		try { YachtWorld.Tick(state, flag, Save); } catch (Exception exY) { GssiLog.Write("yacht tick: " + exY.Message); }
		try { KosatkaWorld.Tick(state, flag, Save); } catch (Exception exKos) { GssiLog.Write("kosatka tick: " + exKos.Message); }
		foreach (PropertyWorld propertyWorld in propertyWorlds)
		{
			propertyWorld.Tick(state, flag, Save);
		}
		try { FacilityGarage.Tick(state, flag, Save); } catch (Exception exFg) { GssiLog.Write("facility garage: " + exFg.Message); }
		if (!flag)
		{
			SmallBusinesses.Garage.TickOutside(state, Save);
		}
		towWorld.Tick(state, Save);
		try
		{
			AgencyGarage.Tick(state, Save, delegate
			{
				foreach (PropertyWorld propertyWorld2 in propertyWorlds)
				{
					if (propertyWorld2.Category == "agency")
					{
						propertyWorld2.EnterOwned(state);
					}
				}
			});
		}
		catch (Exception ex2)
		{
			GssiLog.Write("agency garage: " + ex2.Message);
		}
		try
		{
			AgencyContractRun.Tick(state, Save);
		}
		catch (Exception ex3)
		{
			GssiLog.Write("agency contract: " + ex3.Message);
		}
		acidWorld.Tick(state, flag, Save);
		mct.Tick();
		propertySite.Tick();
		mazeBank.Tick();
	}

	private void BuildOthers()
	{
		others.Clear();
		BusinessState businessState = AcidCore.Owned(state);
		NativeItem nativeItem = new NativeItem("Кислотная лаборатория (Brickade 6x6) — $" + 750000L.ToString("N0"), (businessState != null) ? "Ваша" : "Стоит у Freakshop; оборудование покупается внутри");
		nativeItem.Enabled = businessState == null;
		nativeItem.Activated += delegate
		{
			selectedOffer = AcidCore.Offer();
			selectedOptions = new PurchaseOptions();
			ConfirmPurchase();
			others.Visible = false;
		};
		others.Add(nativeItem);
		foreach (PropertyDef item in PropertyRegistry.All)
		{
			if (!SmokeOnlineRemoved.Enabled && item.Category == SmokeOnlineRemoved.Category) continue;
			for (int i = 0; i < item.Sites.Length; i++)
			{
				PropertyOffer offer = item.Offer(i);
				BusinessState value;
				bool flag = state.Businesses.TryGetValue(offer.Id, out value) && value.Owned;
				bool flag2 = SmallBusinesses.CanBuy(state, item.Category);
				NativeItem nativeItem2 = new NativeItem(offer.Name + " — $" + offer.BasePrice.ToString("N0"), flag ? "Ваше" : ((!flag2) ? "Сначала купите автомойку Hands On Car Wash" : item.Title));
				nativeItem2.Enabled = !flag && flag2;
				PropertyDef def = item;
				nativeItem2.Activated += delegate
				{
					OpenGenericConfiguration(def, offer);
				};
				others.Add(nativeItem2);
			}
		}
	}

	private void OpenGenericConfiguration(PropertyDef d, PropertyOffer offer)
	{
		selectedOffer = offer;
		selectedOptions = new PurchaseOptions();
		configure.Clear();
		PropertyPurchaseOption[] array = d.PurchaseOptionsList();
		foreach (PropertyPurchaseOption option in array)
		{
			if (!option.Hidden)
			{
				NativeListItem<object> li = new NativeListItem<object>(option.Title, option.Description, Values(Priced(option.Names, option.Prices)));
				li.ItemChanged += delegate
				{
					option.Apply(selectedOptions, li.SelectedIndex);
					UpdateTotal();
				};
				configure.Add(li);
			}
		}
		totalItem = new NativeItem("Итого")
		{
			Enabled = false
		};
		configure.Add(totalItem);
		NativeItem nativeItem = new NativeItem("Купить", "Работает сразу после покупки");
		nativeItem.Activated += delegate
		{
			ConfirmGenericPurchase(d);
		};
		configure.Add(nativeItem);
		UpdateTotal();
		others.Visible = false;
		configure.Visible = true;
	}

	private void BuildMansions()
	{
		mansions.Clear();
		for (int i = 0; i < MansionCatalog.Sites.Length; i++)
		{
			PropertyOffer offer = MansionCatalog.Offer(i);
			BusinessState value;
			bool flag = state.Businesses.TryGetValue(offer.Id, out value) && value.Owned;
			NativeItem nativeItem = new NativeItem(MansionCatalog.Sites[i].Name + " — $" + offer.BasePrice.ToString("N0"), MansionCatalog.Sites[i].Area + (flag ? " (ваш)" : ""));
			nativeItem.Enabled = !flag;
			nativeItem.Activated += delegate
			{
				OpenMansionConfiguration(offer);
			};
			mansions.Add(nativeItem);
		}
	}

	private void OpenMansionConfiguration(PropertyOffer offer)
	{
		selectedOffer = offer;
		selectedOptions = new PurchaseOptions();
		configure.Clear();
		PropertyPurchaseOption[] purchaseOptionsList = MansionCatalog.PurchaseOptionsList;
		foreach (PropertyPurchaseOption option in purchaseOptionsList)
		{
			if (!option.Hidden)
			{
				NativeListItem<object> item = new NativeListItem<object>(option.Title, option.Description, Values(Priced(option.Names, option.Prices)));
				item.ItemChanged += delegate
				{
					option.Apply(selectedOptions, item.SelectedIndex);
					UpdateTotal();
				};
				configure.Add(item);
			}
		}
		totalItem = new NativeItem("Итого")
		{
			Enabled = false
		};
		configure.Add(totalItem);
		NativeItem nativeItem = new NativeItem("Купить", "Гараж на 20 машин, вертолётная площадка, AI-консьерж");
		nativeItem.Activated += delegate
		{
			ConfirmMansionPurchase();
		};
		configure.Add(nativeItem);
		UpdateTotal();
		mansions.Visible = false;
		configure.Visible = true;
	}

	private void ConfirmMansionPurchase()
	{
		if (ConfirmPurchase(delegate(BusinessState bought)
		{
			MansionCore.SetPersona(state, bought.Staff);
		}))
		{

		}
	}

	private void BuildClubs()
	{
		clubs.Clear();
		for (int i = 0; i < NightclubCatalog.Sites.Length; i++)
		{
			PropertyOffer offer = NightclubCatalog.Offer(i);
			BusinessState value;
			bool flag = state.Businesses.TryGetValue(offer.Id, out value) && value.Owned;
			NativeItem nativeItem = new NativeItem(NightclubCatalog.Sites[i].Name + " — $" + offer.BasePrice.ToString("N0"), flag ? "Ваш клуб" : "Выбрать опции");
			nativeItem.Enabled = !flag;
			nativeItem.Activated += delegate
			{
				OpenClubConfiguration(offer);
			};
			clubs.Add(nativeItem);
		}
	}

	private void OpenClubConfiguration(PropertyOffer offer)
	{
		selectedOffer = offer;
		selectedOptions = new PurchaseOptions();
		configure.Clear();
		PropertyPurchaseOption[] purchaseOptionsList = NightclubCatalog.PurchaseOptionsList;
		foreach (PropertyPurchaseOption option in purchaseOptionsList)
		{
			if (!option.Hidden)
			{
				NativeListItem<object> item = new NativeListItem<object>(option.Title, option.Description, Values(Priced(option.Names, option.Prices)));
				item.ItemChanged += delegate
				{
					option.Apply(selectedOptions, item.SelectedIndex);
					UpdateTotal();
				};
				configure.Add(item);
			}
		}
		totalItem = new NativeItem("Итого")
		{
			Enabled = false
		};
		configure.Add(totalItem);
		NativeItem nativeItem = new NativeItem("Купить", "Клуб работает сразу: Solomun за пультом, техник Yohan на складе");
		nativeItem.Activated += delegate
		{
			ConfirmClubPurchase();
		};
		configure.Add(nativeItem);
		UpdateTotal();
		clubs.Visible = false;
		configure.Visible = true;
	}

	private void ConfirmClubPurchase()
	{
		BusinessState businessState = PropertyRegistry.SingleOwner("nightclub") ? NightclubCore.Owned(state) : null;
		if (businessState != null && (NightclubCore.ReadJob(state) != null || NightclubCore.RaidActive(state)))
		{
			Notification.PostTicker("~r~Сначала завершите задание клуба.", isImportant: true);
			return;
		}
		ConfirmPurchase(delegate(BusinessState bought)
		{
			bought.PaidPrice = selectedOffer.BasePrice;
		});
	}

	private static string[] Priced(string[] names, long[] prices)
	{
		string[] array = new string[names.Length];
		for (int i = 0; i < names.Length; i++)
		{
			array[i] = names[i] + ((prices[i] == 0) ? " (бесплатно)" : (" — $" + prices[i].ToString("N0")));
		}
		return array;
	}

	private void BuildHangars()
	{
		hangars.Clear();
		for (int i = 0; i < HangarCatalog.Sites.Length; i++)
		{
			PropertyOffer offer = HangarCatalog.Offer(i);
			BusinessState value;
			bool flag = state.Businesses.TryGetValue(offer.Id, out value) && value.Owned;
			NativeItem nativeItem = new NativeItem(offer.Name + " — $" + offer.BasePrice.ToString("N0"), flag ? "Ваш ангар" : "Выбрать опции");
			nativeItem.Enabled = !flag;
			nativeItem.Activated += delegate
			{
				OpenHangarConfiguration(offer);
			};
			hangars.Add(nativeItem);
		}
	}

	private void OpenHangarConfiguration(PropertyOffer offer)
	{
		selectedOffer = offer;
		selectedOptions = new PurchaseOptions();
		configure.Clear();
		PropertyPurchaseOption[] purchaseOptionsList = HangarCatalog.PurchaseOptionsList;
		foreach (PropertyPurchaseOption option in purchaseOptionsList)
		{
			if (!option.Hidden)
			{
				NativeListItem<object> item = new NativeListItem<object>(option.Title, option.Description, Values(Priced(option.Names, option.Prices)));
				item.ItemChanged += delegate
				{
					option.Apply(selectedOptions, item.SelectedIndex);
					UpdateTotal();
				};
				configure.Add(item);
			}
		}
		totalItem = new NativeItem("Итого")
		{
			Enabled = false
		};
		configure.Add(totalItem);
		NativeItem nativeItem = new NativeItem("Купить", "Ангар работает сразу, без подготовительной миссии");
		nativeItem.Activated += delegate
		{
			ConfirmHangarPurchase();
		};
		configure.Add(nativeItem);
		UpdateTotal();
		hangars.Visible = false;
		configure.Visible = true;
	}

	private void ConfirmHangarPurchase()
	{
		BusinessState businessState = HangarCore.Owned(state);
		if (businessState != null && HangarCore.ReadJob(state) != null)
		{
			Notification.PostTicker("~r~Сначала завершите задание ангара.", isImportant: true);
			return;
		}
		SyncMoneyFromGame();
		try
		{
			if (!HangarCore.TryPurchase(state, selectedOffer, selectedOptions, Save))
			{
				Notification.PostTicker("~r~Покупка ангара недоступна. Проверьте баланс и выбранный адрес.", isImportant: true);
				return;
			}
			Game.Player.Money = (int)state.Bank;
			configure.Visible = false;
			Notification.PostTicker("~g~Ангар куплен: " + selectedOffer.Name, isImportant: true);
		}
		catch (Exception ex)
		{
			GssiLog.Write("hangar purchase failed: " + ex.Message);
			Notification.PostTicker("~r~Не удалось сохранить покупку ангара.", isImportant: true);
		}
	}

	private void BuildBunkers()
	{
		bunkers.Clear();
		for (int i = 0; i < BunkerCatalog.Sites.Length; i++)
		{
			if (IslandBiz.Hidden("bunker", i)) continue;
			PropertyOffer offer = BunkerCatalog.Offer(i);
			BusinessState value;
			bool flag = state.Businesses.TryGetValue(offer.Id, out value) && value.Owned;
			NativeItem nativeItem = new NativeItem(BunkerCatalog.Sites[i].Name + " — $" + offer.BasePrice.ToString("N0"), flag ? "Ваш бункер" : "Выбрать опции");
			nativeItem.Enabled = !flag;
			nativeItem.Activated += delegate
			{
				OpenBunkerConfiguration(offer);
			};
			bunkers.Add(nativeItem);
		}
	}

	private void OpenBunkerConfiguration(PropertyOffer offer)
	{
		selectedOffer = offer;
		selectedOptions = new PurchaseOptions();
		configure.Clear();
		PropertyPurchaseOption[] purchaseOptionsList = BunkerCatalog.PurchaseOptionsList;
		foreach (PropertyPurchaseOption option in purchaseOptionsList)
		{
			if (!option.Hidden)
			{
				NativeListItem<object> item = new NativeListItem<object>(option.Title, option.Description, Values(Priced(option.Names, option.Prices)));
				item.ItemChanged += delegate
				{
					option.Apply(selectedOptions, item.SelectedIndex);
					UpdateTotal();
				};
				configure.Add(item);
			}
		}
		totalItem = new NativeItem("Итого")
		{
			Enabled = false
		};
		configure.Add(totalItem);
		NativeItem nativeItem = new NativeItem("Купить", "Бункер работает сразу, без подготовительной миссии");
		nativeItem.Activated += delegate
		{
			ConfirmBunkerPurchase();
		};
		configure.Add(nativeItem);
		UpdateTotal();
		bunkers.Visible = false;
		configure.Visible = true;
	}

	private void ConfirmBunkerPurchase()
	{

		BusinessState old = PropertyRegistry.SingleOwner("bunker") ? BunkerCore.Owned(state) : null;
		if (old != null && (BunkerCore.ReadJob(state) != null || BunkerCore.RaidActive(state, null)))
		{
			Notification.PostTicker("~r~Сначала завершите продажу, добычу сырья или налёт.", isImportant: true);
			return;
		}
		ConfirmPurchase(delegate(BusinessState bought)
		{
			bought.PaidPrice = selectedOffer.BasePrice;
			bought.Staff = 0;
			bought.EquipmentLevel = 0;
			bought.SecurityLevel = 0;
			bought.Supplies = 0;
			if (old != null)
			{
				BunkerCore.Relocate(state, old, bought);
			}
		});
	}

	private void BuildMocMenu()
	{
		mocMenu.Clear();
		if (MocCore.Owned(state))
		{
			mocMenu.Add(new NativeItem("MOC уже куплен", "Конфигурация хранится в общем состоянии GssiLife")
			{
				Enabled = false
			});
			mocMenu.Add(new NativeItem((MocCore.Hauler(state) ? "Hauler Custom" : "Phantom Custom") + "; отсеки " + MocCore.Bay1(state) + "/" + MocCore.Bay2(state) + "/" + MocCore.Bay3(state))
			{
				Enabled = false
			});
			if (MocCore.HasRearTurrets(state))
			{
				mocMenu.Add(new NativeItem("Прицеп: передняя и задние турели", "Управление — из кресел командного центра")
				{
					Enabled = false
				});
			}
			else
			{
				NativeItem nativeItem = new NativeItem("Передние и задние турели прицепа — $210,000", (MocCore.Bay1(state) == 1) ? "Передняя турель уже входит в командный центр; добавляет задние турели" : "Турелями управляют из кресел командного центра (отсек 1)");
				nativeItem.Activated += delegate
				{
					try
					{
						SyncMoneyFromGame();
						MocCore.PurchaseRearTurrets(state, Save);
						Game.Player.Money = (int)Math.Min(2147483647L, Math.Max(0L, state.Bank));
						bunkerWorld.RefreshMocTurrets(state);
						Notification.PostTicker("~g~Турели MOC установлены.", isImportant: true);
						BuildMocMenu();
					}
					catch (Exception ex3)
					{
						Notification.PostTicker("~r~Турели не куплены:~s~ " + ex3.Message, isImportant: true);
					}
				};
				mocMenu.Add(nativeItem);
			}
			if (MocCore.Deployed(state))
			{
				NativeItem nativeItem2 = new NativeItem("Показать MOC на карте", "Поставить маршрут к сохранённой позиции");
				nativeItem2.Activated += delegate
				{
					World.WaypointPosition = MocCore.Position(state);
				};
				mocMenu.Add(nativeItem2);
				NativeItem nativeItem3 = new NativeItem("Вернуть MOC в бункер", "Кабина и прицеп будут убраны с карты");
				nativeItem3.Activated += delegate
				{
					try
					{
						bunkerWorld.ReturnMoc(state, Save);
						BuildMocMenu();
					}
					catch (Exception ex2)
					{
						Notification.PostTicker("~r~Не удалось вернуть MOC:~s~ " + ex2.Message, isImportant: true);
					}
				};
				mocMenu.Add(nativeItem3);
			}
			else
			{
				mocMenu.Add(new NativeItem("MOC хранится в бункере", "Сядьте в кабину внутри бункера и нажмите Q, чтобы выехать")
				{
					Enabled = false
				});
			}
			return;
		}
		if (BunkerCore.Owned(state) == null)
		{
			mocMenu.Add(new NativeItem("Сначала купите бункер", "MOC хранится только в принадлежащем Франклину бункере")
			{
				Enabled = false
			});
			return;
		}
		MocCore.Configuration config = new MocCore.Configuration();
		NativeListItem<object> cab = new NativeListItem<object>("Кабина", "Базовая цена включает MOC", "Phantom Custom — $1,225,000", "Hauler Custom — $1,400,000");
		NativeListItem<object> bay1 = new NativeListItem<object>("Отсек 1", "Жилой модуль включён; Command Center запускает Mobile Operations", "Жилой модуль", "Командный центр — +$320,000");
		NativeListItem<object> bay2 = new NativeListItem<object>("Отсек 2", "Объединённая мастерская занимает также отсек 3", "Пусто", "Жилой модуль — +$145,000", "Оружейная мастерская — +$245,000", "Оружейно-транспортная мастерская — +$955,000");
		NativeListItem<object> bay3 = new NativeListItem<object>("Отсек 3", "Недоступен при объединённой мастерской", "Пусто", "Жилой модуль — +$145,000", "Хранилище личного транспорта — +$195,000");
		NativeListItem<object> color = new NativeListItem<object>("Цветовая схема", "Первая схема включена", "Стандартная", "Дополнительная — +$115,000");
		NativeItem total = new NativeItem("Итого")
		{
			Enabled = false
		};
		Action refresh = delegate
		{
			config.Hauler = cab.SelectedIndex == 1;
			config.Bay1 = ((bay1.SelectedIndex == 1) ? 1 : 0);
			config.Bay2 = ((bay2.SelectedIndex != 1) ? ((bay2.SelectedIndex == 2) ? 3 : ((bay2.SelectedIndex == 3) ? 4 : 2)) : 0);
			config.Bay3 = ((bay3.SelectedIndex != 1) ? ((bay3.SelectedIndex == 2) ? 5 : 2) : 0);
			config.Color = color.SelectedIndex;
			string text = MocCore.Validate(config);
			total.Title = ((text == null) ? ("Итого: $" + MocCore.Price(config).ToString("N0")) : ("~r~" + text));
		};
		cab.ItemChanged += delegate
		{
			refresh();
		};
		bay1.ItemChanged += delegate
		{
			refresh();
		};
		bay2.ItemChanged += delegate
		{
			refresh();
		};
		bay3.ItemChanged += delegate
		{
			refresh();
		};
		color.ItemChanged += delegate
		{
			refresh();
		};
		mocMenu.Add(cab);
		mocMenu.Add(bay1);
		mocMenu.Add(bay2);
		mocMenu.Add(bay3);
		mocMenu.Add(color);
		mocMenu.Add(total);
		NativeItem nativeItem4 = new NativeItem("Купить MOC", "Покупка и конфигурация сохраняются атомарно");
		nativeItem4.Activated += delegate
		{
			try
			{
				SyncMoneyFromGame();
				MocCore.Purchase(state, config, Save);
				Game.Player.Money = (int)Math.Min(2147483647L, Math.Max(0L, state.Bank));
				Notification.PostTicker("~g~MOC куплен.~s~ Кабина и прицеп будут размещены в бункере.", isImportant: true);
				BuildMocMenu();
			}
			catch (Exception ex)
			{
				Notification.PostTicker("~r~Покупка MOC не выполнена:~s~ " + ex.Message, isImportant: true);
			}
		};
		mocMenu.Add(nativeItem4);
		refresh();
	}

	private void OpenAllSites()
	{
		propertySite.OpenMazeBank = () => { mazeBank.Save = Save; mazeBank.Open(state, QuotePropertySite, BuyPropertySite, null); };
		propertySite.Open(state, QuotePropertySite, BuyPropertySite);
	}

	private void OpenPropertySite()
	{

		propertySite.OpenMazeBank = () => { mazeBank.Save = Save; mazeBank.Open(state, QuotePropertySite, BuyPropertySite, null); };
		mazeBank.Save = Save;
		mazeBank.Open(state, QuotePropertySite, BuyPropertySite, () => propertySite.Open(state, QuotePropertySite, BuyPropertySite));
	}

	private PurchaseQuote QuotePropertySite(PropertyOffer offer, PurchaseOptions options)
	{
		selectedOffer = offer;
		selectedOptions = options;
		return CurrentQuote();
	}

	private void ConfirmGenericPurchase(PropertyDef definition)
	{
		if (!SmallBusinesses.CanBuy(state, definition.Category))
		{
			Notification.PostTicker("Сначала купите автомойку Hands On Car Wash.", isImportant: true);
			return;
		}
		ConfirmPurchase(delegate(BusinessState bought)
		{
			bought.PaidPrice = selectedOffer.BasePrice;
			if (definition.OnPurchased != null)
			{
				definition.OnPurchased(state, bought);
			}
		});
	}

	private void BuyPropertySite(PropertyOffer offer, PurchaseOptions options)
	{
		selectedOffer = offer;
		selectedOptions = options;
		if (offer.Category == "hangar")
		{
			ConfirmHangarPurchase();
			return;
		}
		if (offer.Category == "bunker")
		{
			ConfirmBunkerPurchase();
			return;
		}
		if (offer.Category == "ceo_office" || offer.Category == "mc_clubhouse" || offer.Category == "auto_shop")
		{
			ConfirmPurchase();
			return;
		}
		if (offer.Category == "mansion")
		{
			return;
		}
		if (offer.Category == "nightclub")
		{
			ConfirmClubPurchase();
			return;
		}
		if (offer.Category == "acid_lab")
		{
			ConfirmPurchase();
			return;
		}
		PropertyDef propertyDef = PropertyRegistry.Find(offer.Category);
		if (propertyDef != null)
		{
			ConfirmGenericPurchase(propertyDef);
		}
	}

	private void BuildClubhouses()
	{
		clubhouses.Clear();
		for (int i = 0; i < ClubhouseCatalog.Addresses.Length; i++)
		{
			if (IslandBiz.Hidden("mc_clubhouse", i)) continue;
			PropertyOffer offer = ClubhouseCatalog.Offer(i);
			ClubhouseCatalog.Address address = ClubhouseCatalog.Addresses[i];
			BusinessState value;
			bool flag = state.Businesses.TryGetValue(offer.Id, out value) && value.Owned;
			NativeItem nativeItem = new NativeItem(offer.Name + " — $" + offer.BasePrice.ToString("N0"), address.Street + (flag ? " (куплен)" : ""));
			nativeItem.Enabled = !flag;
			nativeItem.Activated += delegate
			{
				selectedOffer = offer;
				selectedOptions = new PurchaseOptions();
				configure.Clear();
				totalItem = new NativeItem("Итого")
				{
					Enabled = false
				};
				configure.Add(totalItem);
				NativeItem nativeItem2 = new NativeItem("Купить клубхаус", address.Street);
				nativeItem2.Activated += delegate
				{
					if (!state.Businesses.TryGetValue(offer.Id, out var value2) || !value2.Owned)
					{
						ConfirmPurchase();
					}
				};
				configure.Add(nativeItem2);
				UpdateTotal();
				clubhouses.Visible = false;
				configure.Visible = true;
			};
			clubhouses.Add(nativeItem);
		}
	}

	private void BuildOffices()
	{
		offices.Clear();
		for (int i = 0; i < OfficeCatalog.Names.Length; i++)
		{
			PropertyOffer offer = OfficeCatalog.Offer(i);
			NativeItem nativeItem = new NativeItem(offer.Name + " (" + OfficeCatalog.Areas[i] + ") — $" + offer.BasePrice.ToString("N0"), "Один офис; при переезде возвращается 50% цены и улучшений");
			nativeItem.Activated += delegate
			{
				OpenOfficeConfiguration(offer);
			};
			offices.Add(nativeItem);
		}
	}

	private void OpenOfficeConfiguration(PropertyOffer offer)
	{
		selectedOffer = offer;
		selectedOptions = new PurchaseOptions();
		configure.Clear();
		PropertyPurchaseOption[] purchaseOptionsList = OfficeCatalog.PurchaseOptionsList;
		foreach (PropertyPurchaseOption option in purchaseOptionsList)
		{
			if (!option.Hidden)
			{
				NativeListItem<object> item = new NativeListItem<object>(option.Title, option.Description, Values(Priced(option.Names, option.Prices)));
				item.ItemChanged += delegate
				{
					option.Apply(selectedOptions, item.SelectedIndex);
					UpdateTotal();
				};
				configure.Add(item);
			}
		}
		totalItem = new NativeItem("Итого")
		{
			Enabled = false
		};
		configure.Add(totalItem);
		NativeItem nativeItem = new NativeItem("Купить", "Офис станет доступен сразу");
		nativeItem.Activated += delegate
		{
			ConfirmPurchase();
		};
		configure.Add(nativeItem);
		UpdateTotal();
		offices.Visible = false;
		configure.Visible = true;
	}

	private void BuildAutoShops()
	{
		autoShops.Clear();
		PropertyOffer[] offers = AutoShopCatalog.Offers;
		foreach (PropertyOffer offer in offers)
		{
			NativeItem nativeItem = new NativeItem(offer.Name + " — $" + offer.BasePrice.ToString("N0"), "Выбрать адрес и улучшения");
			EventHandler value = delegate
			{
				OpenConfiguration(offer);
			};
			nativeItem.Activated += value;
			autoShops.Add(nativeItem);
		}
	}

	private static object[] Values(params string[] values)
	{
		object[] array = new object[values.Length];
		for (int i = 0; i < values.Length; i++)
		{
			array[i] = values[i];
		}
		return array;
	}

	private void OpenConfiguration(PropertyOffer offer)
	{
		selectedOffer = offer;
		selectedOptions = new PurchaseOptions();
		configure.Clear();
		PropertyPurchaseOption[] purchaseOptionsList = AutoShopCatalog.PurchaseOptionsList;
		foreach (PropertyPurchaseOption option in purchaseOptionsList)
		{
			if (!option.Hidden)
			{
				NativeListItem<object> item = new NativeListItem<object>(option.Title, option.Description, Values(Priced(option.Names, option.Prices)));
				item.ItemChanged += delegate
				{
					option.Apply(selectedOptions, item.SelectedIndex);
					UpdateTotal();
				};
				configure.Add(item);
			}
		}
		totalItem = new NativeItem("Итого")
		{
			Enabled = false
		};
		configure.Add(totalItem);
		NativeItem nativeItem = new NativeItem("Купить", "Бизнес станет активен сразу, без подготовительной миссии");
		nativeItem.Activated += delegate
		{
			ConfirmPurchase();
		};
		configure.Add(nativeItem);
		UpdateTotal();
		autoShops.Visible = false;
		configure.Visible = true;
	}

	private void SyncMoneyFromGame()
	{
		state.Bank = Game.Player.Money;
	}

	private PurchaseQuote CurrentQuote()
	{
		SyncMoneyFromGame();
		paidPrices.Clear();
		foreach (BusinessState value in state.Businesses.Values)
		{
			if (value.Owned && !(value.Category != selectedOffer.Category))
			{
				if (value.Category == "bunker" && value.Location >= 0 && value.Location < BunkerCatalog.Sites.Length)
				{
					paidPrices[value.Id] = BunkerCatalog.Sites[value.Location].Price;
				}
				if (value.Category == "nightclub" && value.Location >= 0 && value.Location < NightclubCatalog.Sites.Length)
				{
					paidPrices[value.Id] = NightclubCatalog.Sites[value.Location].Price;
				}
				if (value.Category == "hangar" && value.Location >= 0 && value.Location < HangarCatalog.Sites.Length)
				{
					paidPrices[value.Id] = HangarCatalog.Sites[value.Location].Price;
				}
			}
		}
		return Market.Quote(state, selectedOffer, selectedOptions, paidPrices);
	}

	private void UpdateTotal()
	{
		if (totalItem != null && selectedOffer != null)
		{
			PurchaseQuote purchaseQuote = CurrentQuote();
			totalItem.Title = "Итого: $" + purchaseQuote.Total.ToString("N0");
			totalItem.Description = ((purchaseQuote.TradeInCredit > 0) ? ("Включён обмен: −$" + purchaseQuote.TradeInCredit.ToString("N0")) : ("Деньги Франклина: $" + state.Bank.ToString("N0")));
		}
	}

	private bool ConfirmPurchase(Action<BusinessState> prepare = null)
	{
		try
		{
			PurchaseQuote purchaseQuote = CurrentQuote();
			if (state.Bank < purchaseQuote.Total)
			{
				Notification.PostTicker("~r~Не хватает денег:~s~ нужно $" + purchaseQuote.Total.ToString("N0") + ", у Франклина $" + state.Bank.ToString("N0"), isImportant: true);
				return false;
			}
			if (Market.CommitPurchase(state, selectedOffer, selectedOptions, purchaseQuote, prepare, Save) == null)
			{
				return false;
			}
			Game.Player.Money = (int)Math.Min(2147483647L, Math.Max(0L, state.Bank));
			configure.Visible = false;
			Notification.PostTicker("~g~Недвижимость~s~: " + selectedOffer.Name + " куплен и активирован", isImportant: true);
			return true;
		}
		catch (Exception ex)
		{
			Notification.PostTicker("~r~Покупка не выполнена:~s~ " + ex.Message, isImportant: true);
			return false;
		}
	}

	private void BuildManager()
	{
		manager.Clear();
		SyncMoneyFromGame();
		manager.Add(new NativeItem("Деньги Франклина: $" + state.Bank.ToString("N0"))
		{
			Enabled = false
		});
		int num = 0;
		foreach (BusinessState value in state.Businesses.Values)
		{
			if (!value.Owned || value.Category == "cargo_wh" || value.Category == "vehicle_wh")
			{
				continue;
			}
			num++;
			BusinessState b = value;
			string title = ((b.Category == "auto_shop") ? ("Автомастерская " + AutoShopWorld.NameFor(b.Location)) : ((b.Category == "ceo_office") ? ("Офис: " + OfficeCatalog.Names[Math.Max(0, Math.Min(3, b.Location))]) : b.Id));
			if (b.Category == "ceo_office")
			{
				manager.Add(new NativeItem(title, officeWorld.Summary(b))
				{
					Enabled = false
				});
				string[] array = cargoWorld.SummaryLines(state);
				foreach (string text in array)
				{
					manager.Add(new NativeItem("   Склад " + text)
					{
						Enabled = false
					});
				}
				string text2 = vcargoWorld.Summary(state);
				if (text2 != null)
				{
					manager.Add(new NativeItem("   " + text2)
					{
						Enabled = false
					});
				}
				continue;
			}
			if (b.Category == "bunker")
			{
				string[] array = bunkerWorld.Summary(state);
				foreach (string text in array)
				{
					manager.Add(new NativeItem(text)
					{
						Enabled = false
					});
				}
				if (BunkerCore.RaidActive(state, b.Id))
				{
					manager.Add(new NativeItem("   ~r~Идёт налёт!")
					{
						Enabled = false
					});
				}
				continue;
			}
			PropertyDef propertyDef = PropertyRegistry.Find(b.Category);
			if (propertyDef != null)
			{
				manager.Add(new NativeItem(propertyDef.Brand + " " + propertyDef.Sites[Math.Max(0, Math.Min(propertyDef.Sites.Length - 1, b.Location))].Name + ((propertyDef.SafeCap > 0) ? (": сейф $" + BusinessBank.SafeOf(b.Id).ToString("N0")) : ""))
				{
					Enabled = false
				});
				continue;
			}
			if (b.Category == "mansion")
			{
				continue;
			}
			if (b.Category == "nightclub")
			{
				string text4 = clubWorld.Summary(state);
				if (text4 != null)
				{
					manager.Add(new NativeItem(text4)
					{
						Enabled = false
					});
				}
				continue;
			}
			if (b.Category == "hangar")
			{
				string text5 = hangarWorld.Summary(state);
				if (text5 != null)
				{
					manager.Add(new NativeItem(text5)
					{
						Enabled = false
					});
				}
				continue;
			}
			if (b.Category == "mc_clubhouse")
			{
				manager.Add(new NativeItem("Клубхаус: " + ClubhouseCatalog.Addresses[Math.Max(0, Math.Min(ClubhouseCatalog.Addresses.Length - 1, b.Location))].Area)
				{
					Enabled = false
				});
				continue;
			}
			if (b.Category.StartsWith("mc_"))
			{
				int num2 = Array.FindIndex(McFactoryCatalog.Factories, (McFactoryCatalog.Factory f) => f.Category == b.Category);
				if (num2 >= 0)
				{
					manager.Add(new NativeItem(McFactoryCatalog.Factories[num2].Name + ": товар " + b.Stock + "/" + McProduction.Table[num2].Capacity + ", сырьё " + b.Supplies + "%" + (McRaids.Active(state, b.Id) ? " — ~r~налёт!" : ""))
					{
						Enabled = false
					});
					continue;
				}
			}
			manager.Add(new NativeItem(title, (b.Active ? "Активна" : "Отключена") + ", сотрудников: " + AutoShopCatalog.StaffCount(b.Staff) + ((b.Category == "auto_shop") ? (". " + autoShopWorld.ClientSummary()) : ""))
			{
				Enabled = false
			});
			if (b.Category == "auto_shop")
			{
				manager.Add(new NativeItem("   Гараж: " + autoShopWorld.GarageCount() + "/10")
				{
					Enabled = false
				});
				manager.Add(new NativeItem("   Экзотический экспорт сегодня:", "$20,000 за машину, $100,000 за все 10. Сдавать в доках.")
				{
					Enabled = false
				});
				string[] array = exportsWorld.TodayLines(state);
				foreach (string text in array)
				{
					manager.Add(new NativeItem("      " + text)
					{
						Enabled = false
					});
				}
			}
			else
			{
				NativeItem nativeItem = new NativeItem("   Сейф: $" + BusinessBank.SafeOf(b.Id).ToString("N0"), "Сюда идёт оплата за машины, которые доставили сотрудники. Нажмите, чтобы забрать");
				nativeItem.Activated += delegate
				{
					SyncMoneyFromGame();
					long num3 = BusinessIncome.Collect(state, b);
					Game.Player.Money = (int)Math.Min(2147483647L, Math.Max(0L, state.Bank));
					Save();
					Notification.PostTicker("~g~GssiLife~s~: забрано из сейфа $" + num3.ToString("N0"), isImportant: true);
					BuildManager();
				};
				manager.Add(nativeItem);
			}
		}
		if (num == 0)
		{
			manager.Add(new NativeItem("Нет купленных предприятий")
			{
				Enabled = false
			});
		}
	}

	private bool OwnsAutoShop()
	{
		foreach (BusinessState value in state.Businesses.Values)
		{
			if (value.Owned && value.Category == "auto_shop")
			{
				return true;
			}
		}
		return false;
	}

	private void Save()
	{
		StateStore.SaveAtomic(statePath, state);
	}
}
