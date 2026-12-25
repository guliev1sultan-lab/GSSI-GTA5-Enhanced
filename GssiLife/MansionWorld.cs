using System;
using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal sealed class MansionWorld
{
	private readonly NativeMenu menu = new NativeMenu("ИИ-консьерж", "Прикс Люкс");

	private readonly NativeMenu travel = new NativeMenu("ИИ-консьерж", "Быстрое перемещение");

	private readonly NativeMenu cars = new NativeMenu("ИИ-консьерж", "Люксовые автомобили");

	private readonly NativeMenu boost = new NativeMenu("ИИ-консьерж", "Ускорение производства");

	private readonly NativeMenu floors = new NativeMenu("Лифт", "Этажи особняка");

	private readonly NativeMenu garage = new NativeMenu("Гараж особняка", "20 мест");

	private readonly Random rng = new Random();

	private readonly int[] nextInteriorCheck = new int[MansionCatalog.Sites.Length];

	private readonly int[] appliedSig = new int[MansionCatalog.Sites.Length];

	private readonly HashSet<int> enabledInteriors = new HashSet<int>();

	private readonly Dictionary<int, Blip> blips = new Dictionary<int, Blip>();

	private PlayerState state;

	private Action save;

	private Ped speaker;

	private int nextDoor;

	private Vehicle limo;

	private Vehicle luxury;

	private Ped limoDriver;

	private bool limoRiding;

	private Chauffeur limoChauffeur;

	private readonly NativeMenu pvMenu = new NativeMenu("ИИ-консьерж", "Выезд на личной машине");

	private readonly NativeMenu partyMenu = new NativeMenu("ИИ-консьерж", "Вечеринка");

	private readonly MansionGarage garageWorld;

	private readonly MansionParty party = new MansionParty();

	private Vehicle volatus;

	internal MansionWorld(ObjectPool pool)
	{
		pool.Add(menu);
		pool.Add(travel);
		pool.Add(cars);
		pool.Add(boost);
		pool.Add(floors);
		pool.Add(garage);
		pool.Add(pvMenu);
		pool.Add(partyMenu);
		garageWorld = new MansionGarage(pool, this);
		NativeMenu nativeMenu = menu;
		EventHandler value = delegate
		{
			BuildMenu();
		};
		nativeMenu.Shown += value;
		travel.Shown += delegate
		{
			BuildTravel();
		};
		boost.Shown += delegate
		{
			BuildBoost();
		};
	}

	internal bool ManagesVehicle(Vehicle v)
	{
		return v != null && (v == limo || v == luxury || v == volatus || garageWorld.Manages(v));
	}

	internal void Say(string line)
	{
		if (state == null || MansionCore.Muted(state))
		{
			return;
		}
		Ped character = Game.Player.Character;
		if (speaker == null || !speaker.Exists())
		{
			Model model = new Model("a_f_y_business_01");
			if (!model.Request(2000))
			{
				return;
			}
			speaker = World.CreatePed(model, character.Position + new Vector3(0f, 0f, -3f));
			model.MarkAsNoLongerNeeded();
			if (speaker == null)
			{
				return;
			}
			speaker.IsVisible = false;
			speaker.IsInvincible = true;
			speaker.IsPositionFrozen = true;
			speaker.IsCollisionEnabled = false;
			speaker.BlockPermanentEvents = true;
			speaker.IsPersistent = true;
		}
		speaker.Position = character.Position + new Vector3(0f, 0f, 0.5f);
		Function.Call(Hash.PLAY_PED_AMBIENT_SPEECH_WITH_VOICE_NATIVE, speaker, line, MansionCatalog.PersonaVoices[MansionCore.Persona(state)], "SPEECH_PARAMS_FORCE", false);
	}

	internal void OpenConcierge(PlayerState s, Action saveState)
	{
		state = s;
		save = saveState;
		if (!MansionCore.OwnsAny(s))
		{
			Notification.PostTicker("AI-консьерж доступен владельцам особняков Прикс Люкс.", isImportant: true);
			return;
		}
		Say("XM25_GENERIC_HI");
		menu.Visible = true;
	}

	private void Item(NativeMenu m, string title, string desc, Action act)
	{
		NativeItem nativeItem = new NativeItem(title, desc);
		nativeItem.Activated += delegate
		{
			act();
		};
		m.Add(nativeItem);
	}

	private void BuildMenu()
	{
		menu.Clear();
		menu.AddSubMenu(travel).Title = "Быстрое перемещение";
		Item(menu, "Лимузин", "Лимузин без водителя приедет к вам и отвезёт в особняк или к метке на карте", CallLimo);
		menu.AddSubMenu(cars).Title = "Люксовый автомобиль";
		cars.Clear();
		for (int j = 0; j < MansionCatalog.LuxuryCars.Length; j++)
		{
			int i = j;
			Item(cars, MansionCatalog.LuxuryNames[j], "Бесплатно", delegate
			{
				CallLuxury(i);
			});
		}
		menu.AddSubMenu(boost).Title = "Ускорение производства";

		menu.AddSubMenu(pvMenu).Title = "Выезд на личной машине";
		BuildPv();
		Item(menu, "Выезд на вертолёте", "Volatus над особняком, вы за штурвалом (как в онлайне)", delegate
		{
			CallVolatus(fromPad: false);
		});
		menu.AddSubMenu(partyMenu).Title = party.Active ? "Вечеринка (идёт)" : "Устроить вечеринку";
		BuildParty();
		Item(menu, "Шампанское", "Бутылка Blêuter'd в бар", delegate
		{
			Say("XM25_CHAMPAGNE_ORDERED");
			Notification.PostTicker("~b~AI-консьерж~s~: шампанское будет в баре.", isImportant: true);
		});
		if (!MansionCore.SecurityTeam(state))
		{
			Item(menu, "Охрана особняков — $" + 1750000L.ToString("N0"), "С улучшением охраны бизнеса полностью отменяет его налёты", delegate
			{
				state.Bank = Game.Player.Money;
				bool flag = false;
				try
				{
					flag = MansionCore.TryBuySecurity(state, save);
				}
				catch
				{
				}
				Game.Player.Money = (int)Math.Min(2147483647L, state.Bank);
				Notification.PostTicker(flag ? "~g~Охрана особняков нанята." : "~r~Не хватает денег.", isImportant: true);
				menu.Visible = false;
			});
		}
		NativeListItem<object> persona = new NativeListItem<object>("Характер помощника", "", MansionCatalog.Personas[0], MansionCatalog.Personas[1], MansionCatalog.Personas[2]);
		persona.SelectedIndex = MansionCore.Persona(state);
		persona.ItemChanged += delegate
		{
			MansionCore.SetPersona(state, persona.SelectedIndex);
			save();
			Say("XM25_GENERIC_HI");
		};
		menu.Add(persona);
		NativeCheckboxItem mute = new NativeCheckboxItem("Голос помощника", "", !MansionCore.Muted(state));
		mute.CheckboxChanged += delegate
		{
			MansionCore.SetMuted(state, !mute.Checked);
			save();
		};
		menu.Add(mute);
	}

	private bool NearMansion(out BusinessState m, out int loc, float radius = 120f)
	{
		m = null;
		loc = -1;
		if (state == null)
		{
			return false;
		}
		Vector3 me = Game.Player.Character.Position;
		foreach (BusinessState b in MansionCore.Owned(state))
		{
			if (me.DistanceTo(MansionCatalog.Sites[b.Location].Probe) < radius)
			{
				m = b;
				loc = b.Location;
				return true;
			}
		}
		return false;
	}

	private void BuildPv()
	{
		pvMenu.Clear();
		int num = 0;
		foreach (BusinessState m in MansionCore.Owned(state))
		{
			for (int i = 0; i < 20; i++)
			{
				if (!state.Data.TryGetValue(MansionCore.GarageKey(m, i), out var v))
				{
					continue;
				}
				VehicleSnapshot snap;
				try
				{
					snap = VehicleSnapshot.Deserialize(v);
				}
				catch
				{
					continue;
				}
				num++;
				int slot = i;
				BusinessState mm = m;
				string name = Game.GetLocalizedString(Function.Call<string>(Hash.GET_DISPLAY_NAME_FROM_VEHICLE_MODEL, snap.ModelHash));
				Item(pvMenu, (slot >= 10 ? "B2 · " : "B1 · ") + (slot + 1) + ". " + (string.IsNullOrEmpty(name) ? "Машина" : name), snap.Plate, delegate
				{
					pvMenu.Visible = false;
					menu.Visible = false;
					if (!NearMansion(out var here, out var loc) || here != mm)
					{
						Notification.PostTicker("Выезд на личной машине — из особняка, где стоит машина.", isImportant: true);
						return;
					}
					if (garageWorld.ExitWithCar(state, mm, loc, slot, save))
					{
						Say("XM25_GENERIC_POSITIVE");
					}
					else
					{
						Notification.PostTicker("~r~Машина не выехала — она осталась в гараже.", isImportant: true);
					}
				});
			}
		}
		if (num == 0)
		{
			pvMenu.Add(new NativeItem("Гараж особняка пуст", "Заезжайте на машине через ворота особняка")
			{
				Enabled = false
			});
		}
	}

	private void BuildParty()
	{
		partyMenu.Clear();
		if (party.Active)
		{
			Item(partyMenu, "Сменить музыку", "", delegate
			{
				party.NextStation(this);
			});
			Item(partyMenu, "Закончить вечеринку", "Гости уедут", delegate
			{
				partyMenu.Visible = false;
				menu.Visible = false;
				party.Stop(this);
			});
			return;
		}
		for (int j = 0; j < MansionParty.Stations.Length; j++)
		{
			int st = j;
			Item(partyMenu, "Музыка: " + MansionParty.StationNames[j], "Гости, музыка во всех залах", delegate
			{
				partyMenu.Visible = false;
				menu.Visible = false;
				if (!NearMansion(out var m, out var loc, 90f))
				{
					Notification.PostTicker("Вечеринку можно устроить, только когда вы в особняке.", isImportant: true);
					return;
				}
				party.Start(this, loc, st);
			});
		}
	}

	private void CallVolatus(bool fromPad)
	{
		menu.Visible = false;
		if (!NearMansion(out var m, out var loc))
		{
			Notification.PostTicker("Выезд на вертолёте — из особняка.", isImportant: true);
			return;
		}
		MansionCatalog.Site site = MansionCatalog.Sites[loc];
		Ped me = Game.Player.Character;
		Model model = new Model("volatus");
		if (!model.IsInCdImage || !model.Request(5000))
		{
			Notification.PostTicker("Вертолёт сейчас недоступен.", isImportant: true);
			return;
		}
		Vector3 pad = site.Helipad;
		Vector3 at = pad + new Vector3(0f, 0f, 75f);
		bool onPad = false;
		if (fromPad)
		{
			OutputArgument gz = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, pad.X, pad.Y, pad.Z + 2f, gz, false, false))
			{
				float z = gz.GetResult<float>();
				if (Math.Abs(z - pad.Z) < 1.5f)
				{
					at = new Vector3(pad.X, pad.Y, z + 0.6f);
					onPad = true;
				}
			}
		}
		GTA.UI.Screen.FadeOut(500);
		Script.Wait(550);
		try
		{
			if (volatus != null && volatus.Exists() && !me.IsInVehicle(volatus))
			{
				if (volatus.AttachedBlip != null)
				{
					volatus.AttachedBlip.Delete();
				}
				volatus.Delete();
			}
			if (me.IsInVehicle())
			{
				me.Task.WarpOutOfVehicle(me.CurrentVehicle);
			}
			if (onPad)
			{
				Function.Call(Hash.CLEAR_AREA_OF_VEHICLES, at.X, at.Y, at.Z, 8f, false, false, false, false, false, false, 0);
			}
			volatus = World.CreateVehicle(model, at, MansionGarage.Heading[loc] + 180f);
			model.MarkAsNoLongerNeeded();
			if (volatus == null)
			{
				return;
			}
			volatus.IsPersistent = true;
			me.SetIntoVehicle(volatus, VehicleSeat.Driver);
			Function.Call(Hash.SET_VEHICLE_ENGINE_ON, volatus, true, true, false);
			if (!onPad)
			{
				Function.Call(Hash.SET_HELI_BLADES_FULL_SPEED, volatus);
			}
			Blip blip = volatus.AddBlip();
			blip.Sprite = BlipSprite.Helicopter;
			blip.Color = BlipColor.Blue;
			blip.Name = "Volatus особняка";
			Say("XM25_GENERIC_POSITIVE");
			GssiLog.Write("mansion: volatus " + (onPad ? "on pad" : "above pad") + " site " + loc + " at " + at);
		}
		finally
		{
			GTA.UI.Screen.FadeIn(700);
		}
	}

	private void TickVolatus()
	{
		if (volatus == null)
		{
			return;
		}
		Ped me = Game.Player.Character;
		if (!volatus.Exists() || volatus.IsDead)
		{
			volatus = null;
			return;
		}
		if (!me.IsInVehicle(volatus) && me.Position.DistanceTo(volatus.Position) > 300f)
		{
			if (volatus.AttachedBlip != null)
			{
				volatus.AttachedBlip.Delete();
			}
			volatus.Delete();
			volatus = null;
		}
	}

	private void BuildTravel()
	{
		travel.Clear();
		foreach (BusinessState value in state.Businesses.Values)
		{
			if (value.Owned && Destination(value, out var to, out var name))
			{
				Vector3 dest = to;
				Item(travel, name, "", delegate
				{
					travel.Visible = false;
					menu.Visible = false;
					Say("XM25_GENERIC_POSITIVE");
					FastTravel(dest);
				});
			}
		}
	}

	private static bool Destination(BusinessState b, out Vector3 to, out string name)
	{
		to = Vector3.Zero;
		name = null;
		int location = b.Location;
		try
		{
			switch (b.Category)
			{
			case "auto_shop":
				to = AutoShopWorld.Entrances[location];
				name = "Автомастерская";
				break;
			case "ceo_office":
				to = OfficeWorld.Street[location];
				name = "Офис CEO";
				break;
			case "mc_clubhouse":
				to = ClubhouseCatalog.Addresses[location].Entrance;
				name = "Клубхаус";
				break;
			case "bunker":
				to = BunkerCatalog.Sites[location].Entrance;
				name = "Бункер";
				break;
			case "hangar":
				to = HangarCatalog.Sites[location].Entrance;
				name = "Ангар";
				break;
			case "nightclub":
				to = NightclubCatalog.Sites[location].Entrance;
				name = "Ночной клуб";
				break;
			case "mansion":
				to = MansionCatalog.Sites[location].Sign;
				name = MansionCatalog.Sites[location].Name;
				break;
			default:
			{
				McFactoryCatalog.Factory[] factories = McFactoryCatalog.Factories;
				foreach (McFactoryCatalog.Factory factory in factories)
				{
					if (factory.Category == b.Category)
					{
						to = factory.Sites[location].Entrance;
						name = factory.Name;
					}
				}
				break;
			}
			}
		}
		catch (IndexOutOfRangeException)
		{
			return false;
		}
		return name != null;
	}

	private void FastTravel(Vector3 to, bool interiorFloor = false)
	{
		Ped character = Game.Player.Character;
		GTA.UI.Screen.FadeOut(500);
		Script.Wait(600);
		try
		{
			if (character == null || !character.Exists() || character.IsDead)
			{
				return;
			}
			if (interiorFloor)
			{
				int num = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, to.X, to.Y, to.Z);
				if (num == 0 || !Function.Call<bool>(Hash.IS_INTERIOR_READY, num))
				{
					Notification.PostTicker("~r~Этаж ещё не загрузился.", isImportant: true);
					return;
				}
			}
			if (character.IsInVehicle())
			{
				character.Task.WarpOutOfVehicle(character.CurrentVehicle);
			}

			if (!BusinessKit.MoveSafe(character, to, -1f, false))
			{
				Notification.PostTicker("~r~Место ещё не загрузилось — вернул обратно. Попробуйте ещё раз.", isImportant: true);
				return;
			}
			if (!interiorFloor)
			{
				Vector3 foot = McMissionKit.Foot(character.Position);
				if (foot != Vector3.Zero && foot.DistanceTo(character.Position) < 20f) { character.IsPositionFrozen = true; character.Position = foot; character.IsPositionFrozen = false; }
			}
			Script.Wait(500);
		}
		finally
		{
			GTA.UI.Screen.FadeIn(700);
		}
	}

	private void BuildBoost()
	{
		boost.Clear();
		DateTime utcNow = DateTime.UtcNow;
		string text = MansionCore.ActiveBoost(state, utcNow);
		if (text != null)
		{
			TimeSpan timeSpan = MansionCore.BoostLeft(state, utcNow);
			boost.Add(new NativeItem("Ускорение уже работает", "Осталось " + (int)timeSpan.TotalHours + " ч " + timeSpan.Minutes + " мин")
			{
				Enabled = false
			});
			return;
		}
		int num = 0;
		foreach (BusinessState value in state.Businesses.Values)
		{
			if (!MansionCore.Eligible(value))
			{
				continue;
			}
			num++;
			BusinessState target = value;
			NativeItem nativeItem = new NativeItem(BusinessName(value), MansionCore.CanBoost(state, value, utcNow) ? "Производство ×3 на 24 часа" : "Нельзя ускорять один бизнес два раза подряд");
			nativeItem.Enabled = MansionCore.CanBoost(state, value, utcNow);
			nativeItem.Activated += delegate
			{
				bool flag = false;
				try
				{
					flag = MansionCore.TryBoost(state, target, DateTime.UtcNow, save);
				}
				catch
				{
				}
				boost.Visible = false;
				menu.Visible = false;
				if (flag)
				{
					Say("XM25_GENERIC_POSITIVE");
					Notification.PostTicker("~b~AI-консьерж~s~: производство ускорено ×3 на 24 часа — " + BusinessName(target), isImportant: true);
				}
			};
			boost.Add(nativeItem);
		}
		if (num == 0)
		{
			boost.Add(new NativeItem("Нет подходящих бизнесов", "Заводы MC, бункер, кислотная лаборатория")
			{
				Enabled = false
			});
		}
	}

	private static string BusinessName(BusinessState b)
	{
		if (b.Category == "bunker")
		{
			return "Бункер";
		}
		if (b.Category == "acid_lab")
		{
			return "Кислотная лаборатория";
		}
		McFactoryCatalog.Factory[] factories = McFactoryCatalog.Factories;
		foreach (McFactoryCatalog.Factory factory in factories)
		{
			if (factory.Category == b.Category)
			{
				return factory.Name;
			}
		}
		return b.Id;
	}

	private void CallLuxury(int k)
	{
		menu.Visible = false;
		cars.Visible = false;
		if (luxury != null && luxury.Exists() && !Game.Player.Character.IsInVehicle(luxury))
		{
			luxury.Delete();
		}
		Model model = new Model(MansionCatalog.LuxuryCars[k]);
		if (!model.IsInCdImage || !model.Request(5000))
		{
			Notification.PostTicker("Машина сейчас недоступна.", isImportant: true);
			return;
		}
		Ped character = Game.Player.Character;
		float heading;
		Vector3 position = SpawnSpots.Car(character.Position, out heading);
		luxury = World.CreateVehicle(model, position, heading);
		model.MarkAsNoLongerNeeded();
		if (!(luxury == null))
		{
			luxury.IsPersistent = true;
			Blip blip = luxury.AddBlip();
			blip.Sprite = BlipSprite.PersonalVehicleCar;
			blip.Color = BlipColor.Blue;
			blip.Name = MansionCatalog.LuxuryNames[k];
			Say("XM25_REQUEST_LUXURY_VEH");
			Notification.PostTicker("~b~AI-консьерж~s~: " + MansionCatalog.LuxuryNames[k] + " ждёт рядом.", isImportant: true);
		}
	}

	private void CallLimo()
	{
		menu.Visible = false;
		CleanupLimo();
		Model model = new Model("deity");
		if (!model.IsInCdImage)
		{
			model = new Model("stretch");
		}
		if (!model.Request(5000))
		{
			return;
		}
		Ped character = Game.Player.Character;
		Vector3 position = McMissionKit.Street(character.Position + character.ForwardVector * 60f);
		limo = World.CreateVehicle(model, position, character.Heading);
		model.MarkAsNoLongerNeeded();
		if (!(limo == null))
		{
			limo.IsPersistent = true;
			limo.Mods.PrimaryColor = VehicleColor.MetallicBlack;
			limoChauffeur = Chauffeur.Create(limo, visibleDriver: false, NearestMansion);
			limoDriver = ((limoChauffeur != null) ? limoChauffeur.Driver : null);
			if (limoDriver != null)
			{
				limoDriver.IsInvincible = true;
				limoDriver.Task.DriveTo(limo, McMissionKit.Street(character.Position), 8f, 15f);
			}
			Blip blip = limo.AddBlip();
			blip.Color = BlipColor.Blue;
			blip.Name = "Лимузин";
			Say("XM25_GENERIC_POSITIVE");
			Notification.PostTicker("~b~AI-консьерж~s~: лимузин едет к вам. Садитесь назад (F рядом с дверью).", isImportant: true);
		}
	}

	private void TickLimo()
	{
		if (limo == null)
		{
			return;
		}
		Ped character = Game.Player.Character;
		if (!limo.Exists() || limo.IsDead || limoDriver == null || !limoDriver.Exists())
		{
			CleanupLimo();
			return;
		}
		if (!character.IsInVehicle() && character.Position.DistanceTo(limo.Position) < 6f && Game.IsControlJustPressed(Control.Enter))
		{
			character.Task.EnterVehicle(limo, VehicleSeat.LeftRear);
		}
		if (character.IsInVehicle(limo) && !limoRiding)
		{
			limoRiding = true;
		}
		if (limoChauffeur != null)
		{
			limoChauffeur.Tick(character);
		}
		if (limoRiding && !character.IsInVehicle(limo))
		{
			CleanupLimo();
		}
	}

	private Vector3 NearestMansion()
	{
		Vector3 result = Vector3.Zero;
		float num = float.MaxValue;
		Vector3 position = Game.Player.Character.Position;
		foreach (BusinessState item in MansionCore.Owned(state))
		{
			Vector3 sign = MansionCatalog.Sites[item.Location].Sign;
			float num2 = sign.DistanceTo(position);
			if (num2 < num)
			{
				num = num2;
				result = sign;
			}
		}
		return result;
	}

	private static Vector3 Waypoint()
	{
		if (!Function.Call<bool>(Hash.IS_WAYPOINT_ACTIVE))
		{
			return Vector3.Zero;
		}
		Blip waypointBlip = World.WaypointBlip;
		if (waypointBlip == null)
		{
			return Vector3.Zero;
		}
		Vector3 position = waypointBlip.Position;
		return McMissionKit.Street(new Vector3(position.X, position.Y, World.GetGroundHeight(new Vector3(position.X, position.Y, 1000f))));
	}

	private void CleanupLimo()
	{
		if (limo != null && limo.Exists())
		{
			if (limo.AttachedBlip != null)
			{
				limo.AttachedBlip.Delete();
			}
			if (!Game.Player.Character.IsInVehicle(limo))
			{
				limo.Delete();
			}
			else
			{
				limo.MarkAsNoLongerNeeded();
			}
		}
		if (limoDriver != null && limoDriver.Exists())
		{
			limoDriver.Delete();
		}
		limo = null;
		limoDriver = null;
		limoRiding = false;
		limoChauffeur = null;
	}

	internal void Tick(PlayerState s, bool menuOpen, Action saveState)
	{
		state = s;
		save = saveState;
		TickLimo();
		TickVolatus();
		party.Tick(this);
		List<BusinessState> list = MansionCore.Owned(s);
		UpdateBlips(list);
		OnlineBuildings.Tick(s);

		for (int k = 0; k < storySwapped.Length; k++)
		{
			if (!storySwapped[k])
			{
				continue;
			}
			bool still = false;
			foreach (BusinessState b in list)
			{
				if (b.Location == k)
				{
					still = true;
				}
			}
			if (!still)
			{
				RestoreStory(k, "not owned");
			}
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists() || character.IsDead)
		{
			return;
		}
		int gameTime = Game.GameTime;
		foreach (BusinessState item in list)
		{
			int location = item.Location;
			MansionCatalog.Site site = MansionCatalog.Sites[location];
			float num2 = character.Position.DistanceTo(site.Probe);
			StoryBuilding(location, site, num2);
			BusinessKit.NearIpls("mansion" + location, site.Ipls, site.Probe, num2);
			if (num2 >= 400f)
			{
				nextInteriorCheck[location] = 0;
				appliedSig[location] = 0;
				continue;
			}
			int num = Signature(item, s);

			if (appliedSig[location] == 0 && ReloadResume.Pending("mansion") && PlayerInside(site, character) && ReloadResume.Claim("mansion"))
			{
				appliedSig[location] = num;
				InteriorMapFix.Resume(site.Sign);
				ReloadResume.Log("mansion", site.Name);
			}
			if (appliedSig[location] != num && gameTime >= nextInteriorCheck[location])
			{
				nextInteriorCheck[location] = gameTime + 1500;
				string[] ipls = site.Ipls;
				foreach (string text in ipls)
				{
					Function.Call(Hash.REQUEST_IPL, text);
				}
				if (PlayerInside(site, character))
				{

					if (!menuOpen && !TextInput.Active)
					{
						ReloadInside(item, site, character, num);
					}
				}
				else if (ApplySets(item, site, s))
				{
					appliedSig[location] = num;
				}
			}
			if (MansionCore.PendingReload == location)
			{
				MansionCore.PendingReload = -1;
			}
			garageWorld.Tick(s, item, location, character, menuOpen, saveState);

			if (num2 < 150f && gameTime >= nextInsideLog)
			{
				nextInsideLog = gameTime + 1000;
				bool inside = PlayerInside(site, character);
				if (inside != wasInside[location])
				{
					wasInside[location] = inside;
					GssiLog.Write("mansion: " + (inside ? "entered " : "left ") + site.Name + " interior " + Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, character) + " pos " + character.Position);
				}
			}
			EntranceTick(location, site, character, num2, menuOpen, appliedSig[location] != 0);
			if (num2 < 60f && appliedSig[location] != 0)
			{
				Interactions(item, site, character, menuOpen);
			}
		}
	}

	private static readonly Vector3[][] GatePos = new Vector3[3][]
	{
		new Vector3[2] { new Vector3(-2556.654f, 1915.729f, 169.076f), new Vector3(-2559.187f, 1910.86f, 169.076f) },
		new Vector3[2] { new Vector3(536.9908f, 777.0703f, 202.3633f), new Vector3(540.3844f, 772.7703f, 202.3633f) },
		new Vector3[2] { new Vector3(-1693.4988f, 486.2354f, 129.2232f), new Vector3(-1688.2344f, 487.7502f, 129.2232f) }
	};

	private static readonly float[][] GateHeading = new float[3][]
	{
		new float[2] { 62.8581f, 61.8654f },
		new float[2] { 128.2786f, 128.2768f },
		new float[2] { -163.95f, -163.95f }
	};

	private static readonly Vector3[] GateZone = new Vector3[3]
	{
		new Vector3(-2556.65f, 1913.2f, 169.0f), new Vector3(540.2f, 776.0f, 202.3f), new Vector3(-1691.7f, 488.0f, 129.2f)
	};

	private static readonly Vector3[] DoorSpot = new Vector3[3]
	{
		new Vector3(-2563.26f, 1916.57f, 168.8f), new Vector3(532.77f, 770.09f, 202.25f), new Vector3(-1688.79f, 480.63f, 129.1f)
	};

	private readonly Prop[][] gateProps = new Prop[3][] { new Prop[2], new Prop[2], new Prop[2] };

	private readonly bool[] gateHidden = new bool[3];

	private readonly bool[] gateOpen = new bool[3];

	private readonly bool[] gateNear = new bool[3];

	private static readonly int GateModelR = Game.GenerateHash("PROP_LRGGATE_01C_R");

	private static readonly int GateModelL = Game.GenerateHash("PROP_LRGGATE_01C_L");

	private void EntranceTick(int loc, MansionCatalog.Site site, Ped me, float distToProbe, bool menuOpen, bool ready)
	{
		if (distToProbe > 150f)
		{
			if (gateHidden[loc] && distToProbe > 300f)
			{
				GateCleanup(loc, "far " + (int)distToProbe + " m");
			}
			return;
		}
		if (!gateHidden[loc])
		{
			GateCreate(loc);
		}
		Vector3 mid = (GatePos[loc][0] + GatePos[loc][1]) * 0.5f;
		float dGate = me.Position.DistanceTo(mid);
		bool near = dGate < 14f || me.IsInVehicle() && dGate < 25f;
		if (near != gateNear[loc])
		{
			gateNear[loc] = near;
			GssiLog.Write("mansion gate: " + (near ? "approached " : "walked away from ") + site.Name + " gate (" + (int)dGate + " m), on foot " + !me.IsInVehicle());
		}
		if (!ready || menuOpen || me.IsInVehicle() || me.IsDead)
		{
			return;
		}

		Vector3 zone = GateZone[loc];
		Vector3 door = DoorSpot[loc];
		Vector3 inner = InnerSpot(site);
		float toZone = me.Position.DistanceTo(zone);
		float toDoor = me.Position.DistanceTo(door);
		float toExit = me.Position.DistanceTo(site.Probe);
		if (toZone < 8f)
		{
			World.DrawMarker(MarkerType.Cylinder, zone - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(1.6f, 1.6f, 0.8f), Color.FromArgb(120, 240, 200, 0));
		}
		if (toDoor < 8f)
		{
			World.DrawMarker(MarkerType.Cylinder, door - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(1.6f, 1.6f, 0.8f), Color.FromArgb(120, 240, 200, 0));
		}
		bool inside = PlayerInside(site, me);
		if (inside && toExit < 8f)
		{
			World.DrawMarker(MarkerType.Cylinder, site.Probe - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(1.6f, 1.6f, 0.8f), Color.FromArgb(120, 240, 200, 0));
		}
		if (inside && toExit < 1.6f && Prompt(me, site.Probe, 1.6f, "~INPUT_CONTEXT~ Выйти", menuOpen))
		{
			GssiLog.Write("mansion gate: pressed exit inside, " + site.Name);
			GateMove(me, site, door, (door - site.Probe).ToHeading(), "out to the door, facing out", false);
		}
		else if (!inside && toDoor < 1.6f && Prompt(me, door, 1.6f, "~INPUT_CONTEXT~ Войти", menuOpen))
		{
			GssiLog.Write("mansion gate: pressed at door, " + site.Name);
			GateMove(me, site, inner, (site.Probe - inner).ToHeading(), "inside", false);
		}
		else if (!inside && toZone < 1.6f && Prompt(me, zone, 1.6f, "~INPUT_CONTEXT~ Пройти к дому", menuOpen))
		{
			GssiLog.Write("mansion gate: pressed at gate zone, " + site.Name);
			GateMove(me, site, door, (site.Probe - door).ToHeading(), "to the door", true);
		}
	}

	private static Vector3 InnerSpot(MansionCatalog.Site site)
	{
		Vector3 p = site.Panels[0];
		Vector3 d = site.Probe - p;
		d.Z = 0f;
		d.Normalize();
		return new Vector3(p.X + d.X * 2.5f, p.Y + d.Y * 2.5f, site.Probe.Z + 0.1f);
	}

	private void GateMove(Ped me, MansionCatalog.Site site, Vector3 to, float heading, string what, bool snap)
	{
		Vector3 foot = McMissionKit.Foot(to);
		GssiLog.Write("mansion gate: transfer " + what + " " + site.Name + " -> " + foot);
		if (BusinessKit.MoveSafe(me, foot, heading))
		{
			me.Heading = heading;
			GssiLog.Write("mansion gate: done " + what + " " + site.Name);
		}
		else
		{
			GssiLog.Write("mansion gate: refused " + what + " " + site.Name + " - area not ready, player not moved");
			Notification.PostTicker("Особняк ещё загружается — попробуйте через минуту.", isImportant: true);
		}
	}

	private void GateCreate(int loc)
	{
		gateHidden[loc] = true;
		try
		{
			Vector3 a = GatePos[loc][0];
			Vector3 b = GatePos[loc][1];
			Function.Call(Hash.CREATE_MODEL_HIDE, a.X, a.Y, a.Z, 1f, GateModelR, true);
			Function.Call(Hash.CREATE_MODEL_HIDE, b.X, b.Y, b.Z, 1f, GateModelL, true);

			string left = "";
			for (int i = 0; i < 2; i++)
			{
				int model = (i == 0) ? GateModelR : GateModelL;
				int h = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, GatePos[loc][i].X, GatePos[loc][i].Y, GatePos[loc][i].Z, 4f, model, false, false, false);
				if (h != 0)
				{
					Vector3 op = Function.Call<Vector3>(Hash.GET_ENTITY_COORDS, h, true);
					left += " [" + (i == 0 ? "R" : "L") + " still visible at " + op + " heading " + Function.Call<float>(Hash.GET_ENTITY_HEADING, h) + "]";
				}
			}
			GssiLog.Write("mansion gate: map gates hidden " + MansionCatalog.Sites[loc].Name + " at " + GatePos[loc][0] + " / " + GatePos[loc][1] + " model R " + GateModelR + " L " + GateModelL + "; objects of those models left nearby:" + (left == "" ? " none" : left));
		}
		catch (Exception ex)
		{
			GssiLog.Write("mansion gate: create failed " + ex.Message);
		}
	}

	private void GateCleanup(int loc, string why)
	{
		if (!gateHidden[loc])
		{
			return;
		}
		gateHidden[loc] = false;
		gateOpen[loc] = false;
		gateNear[loc] = false;
		for (int i = 0; i < 2; i++)
		{
			if (gateProps[loc][i] != null && gateProps[loc][i].Exists())
			{
				gateProps[loc][i].Delete();
			}
			gateProps[loc][i] = null;
		}
		try
		{
			Vector3 a = GatePos[loc][0];
			Vector3 b = GatePos[loc][1];
			Function.Call(Hash.REMOVE_MODEL_HIDE, a.X, a.Y, a.Z, 1f, GateModelR, false);
			Function.Call(Hash.REMOVE_MODEL_HIDE, b.X, b.Y, b.Z, 1f, GateModelL, false);
		}
		catch (Exception ex)
		{
			GssiLog.Write("mansion gate: unhide failed " + ex.Message);
		}
		GssiLog.Write("mansion gate: removed " + MansionCatalog.Sites[loc].Name + " (" + why + ")");
	}

	private static readonly Dictionary<string, int> storyOff = new Dictionary<string, int>();

	private readonly bool[] storySwapped = new bool[MansionCatalog.Sites.Length];

	private readonly List<string>[] storyRemoved = new List<string>[MansionCatalog.Sites.Length];

	private readonly bool[] wasInside = new bool[MansionCatalog.Sites.Length];

	private int nextInsideLog;

	private void StoryBuilding(int loc, MansionCatalog.Site site, float dist)
	{
		if (site.StoryIpls == null)
		{
			return;
		}
		if (!storySwapped[loc] && dist <= BusinessKit.IplOn)
		{
			List<string> removed = new List<string>();
			List<string> wasOn = new List<string>();
			foreach (string ipl in site.StoryIpls)
			{
				if (storyOff.TryGetValue(ipl, out int n) && n > 0)
				{
					storyOff[ipl] = n + 1;
					removed.Add(ipl);
					continue;
				}
				if (!Function.Call<bool>(Hash.IS_IPL_ACTIVE, ipl))
				{
					continue;
				}
				Function.Call(Hash.REMOVE_IPL, ipl);
				storyOff[ipl] = 1;
				removed.Add(ipl);
				wasOn.Add(ipl);
			}
			storyRemoved[loc] = removed;
			storySwapped[loc] = true;

			MinimapMansions(true);
			string bounds = "";
			foreach (string b in new string[3] { "hei_ch1_09_mansion_player_bounds", "hei_ch1_06e_mansion_player_bounds", "apa_Ch2_04_Mansion_Player_Bounds" })
			{
				bounds += " " + b + "=" + Function.Call<bool>(Hash.IS_IPL_ACTIVE, b);
			}
			GssiLog.Write("mansion: story building off " + site.Name + " (" + (int)dist + " m): removed [" + string.Join(", ", wasOn) + "]" + (wasOn.Count == 0 ? " - none was active" : "") + "; bounds:" + bounds);
		}
		else if (storySwapped[loc] && dist > BusinessKit.IplOff)
		{
			RestoreStory(loc, "far " + (int)dist + " m");
		}
	}

	private void RestoreStory(int loc, string why)
	{
		if (!storySwapped[loc])
		{
			return;
		}
		storySwapped[loc] = false;
		List<string> back = new List<string>();
		if (storyRemoved[loc] != null)
		{
			foreach (string ipl in storyRemoved[loc])
			{
				if (!storyOff.TryGetValue(ipl, out int n))
				{
					continue;
				}
				if (n > 1)
				{
					storyOff[ipl] = n - 1;
					continue;
				}
				storyOff.Remove(ipl);
				if (!Function.Call<bool>(Hash.IS_IPL_ACTIVE, ipl))
				{
					Function.Call(Hash.REQUEST_IPL, ipl);
				}
				back.Add(ipl);
			}
		}
		storyRemoved[loc] = null;
		bool any = false;
		foreach (bool b in storySwapped)
		{
			any |= b;
		}
		if (!any)
		{
			MinimapMansions(false);
		}
		GssiLog.Write("mansion: story building back " + MansionCatalog.Sites[loc].Name + " (" + why + "): [" + string.Join(", ", back) + "]");
	}

	private static void MinimapMansions(bool on)
	{
		try
		{
			Function.Call(Hash.SET_MINIMAP_COMPONENT, 20, on, -1);
			Function.Call(Hash.SET_MINIMAP_COMPONENT, 22, on, -1);
			Function.Call(Hash.SET_MINIMAP_COMPONENT, 21, on, -1);
		}
		catch (Exception ex)
		{
			GssiLog.Write("mansion: minimap component " + ex.Message);
		}
	}

	private static int Signature(BusinessState m, PlayerState s)
	{
		return 1 + Math.Max(0, Math.Min(2, m.InteriorStyle)) + 3 * ((m.Decor & 31) + 32 * ((m.GarageLevel & 15) + 16 * MansionCore.Persona(s)));
	}

	private static int MainInterior(MansionCatalog.Site site)
	{
		return Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, site.Probe.X, site.Probe.Y, site.Probe.Z);
	}

	private static int BaseInterior(MansionCatalog.Site site, int main)
	{
		int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, site.Vault.X, site.Vault.Y, site.Vault.Z);
		return id != 0 ? id : main;
	}

	private static bool PlayerInside(MansionCatalog.Site site, Ped me)
	{
		int cur = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me);
		if (cur == 0)
		{
			return false;
		}
		int main = MainInterior(site);
		return cur == main || cur == BaseInterior(site, main);
	}

	private void EnableOnce(int id)
	{
		if (id == 0)
		{
			return;
		}

		BusinessKit.EnableOnce(id);
		if (enabledInteriors.Contains(id))
		{
			return;
		}
		enabledInteriors.Add(id);
		GssiLog.Write("mansion: interior " + id + " enabled");
	}

	private bool ApplySets(BusinessState m, MansionCatalog.Site site, PlayerState s)
	{
		int id = MainInterior(site);
		if (id == 0 || !Function.Call<bool>(Hash.IS_INTERIOR_READY, id))
		{
			return false;
		}
		int bas = BaseInterior(site, id);
		EnableOnce(id);
		EnableOnce(bas);
		Action<int, string, bool> set = delegate(int interior, string nm, bool on)
		{
			bool active = Function.Call<bool>(Hash.IS_INTERIOR_ENTITY_SET_ACTIVE, interior, nm);
			if (on && !active)
			{
				Function.Call(Hash.ACTIVATE_INTERIOR_ENTITY_SET, interior, nm);
			}
			else if (!on && active)
			{
				Function.Call(Hash.DEACTIVATE_INTERIOR_ENTITY_SET, interior, nm);
			}
		};
		int style = Math.Max(0, Math.Min(2, m.InteriorStyle));
		int tint = m.Decor & 3;
		int pattern = Math.Max(0, Math.Min(5, m.Decor >> 2));
		bool armory = (m.GarageLevel & 1) != 0;
		bool arcade = (m.GarageLevel & 2) != 0;
		bool podium = (m.GarageLevel & 4) != 0;
		bool workshop = (m.GarageLevel & 8) != 0;

		int tablet = 3 - MansionCore.Persona(s);
		for (int i = 1; i <= 3; i++)
		{
			set(id, "SET_AI_TABLETS_0" + i, i == tablet);
			set(bas, "SET_BASE_AI_TABLETS_0" + i, i == tablet);
		}
		set(id, "SET_MICHAEL_CARD", true);
		set(id, "SET_STEP_COLLISION", true);
		for (int i = 0; i < 3; i++)
		{
			set(id, MansionCatalog.ThemeSets[i], i == style);
			set(id, MansionCatalog.StyleTintSets[i], i == style);
			set(id, MansionCatalog.ShelvingSets[i], i == style);
			set(id, MansionCatalog.TrophySets[i], false);
			set(id, MansionCatalog.ArcadeBlockers[i], i == style && !arcade);
			set(id, MansionCatalog.PodiumBlockers[i], i == style && !podium);
		}
		Function.Call(Hash.SET_INTERIOR_ENTITY_SET_TINT_INDEX, id, MansionCatalog.StyleTintSets[style], tint);
		for (int i = 0; i < 6; i++)
		{
			set(id, MansionCatalog.PatternSets[i], i == pattern);
		}
		Function.Call(Hash.SET_INTERIOR_ENTITY_SET_TINT_INDEX, id, MansionCatalog.PatternSets[pattern], tint);
		foreach (string nm in MansionCatalog.AlwaysOff)
		{
			set(id, nm, false);
		}
		foreach (string nm in MansionCatalog.ElevSets)
		{
			set(id, nm, false);
			set(bas, nm, false);
		}
		set(bas, "SET_ARMORY_BLOCKER", !armory);
		set(bas, "SET_MOD_BLOCKER", !workshop);
		set(bas, "SET_VAULT_DOOR_OPEN", true);
		set(bas, "SET_ACCESS_BLOCKER", true);
		set(bas, "SET_BASE_XMAS", false);
		set(bas, "SET_BASE_NEW_YEAR", false);
		set(bas, "SET_BASE_HALLOWEEN", false);

		int level = VaultLevel(Game.Player.Money);
		for (int i = 0; i < 10; i++)
		{
			bool on = (level == 9) ? (i == 9) : ((level == 8) ? (i <= 6 || i == 8) : (i <= level));
			set(bas, "SET_BASE_VAULT_0" + i, on);
		}

		BusinessKit.RefreshIfLoaded(id, "mansion");
		if (bas != id)
		{
			BusinessKit.RefreshIfLoaded(bas, "mansion base");
		}
		GssiLog.Write("mansion: sets applied " + site.Name + " interior " + id + "/" + bas + " style " + style + " tint " + tint + " pattern " + pattern + " rooms " + m.GarageLevel + " persona " + MansionCore.Persona(s) + " vault " + level);
		return true;
	}

	private static int VaultLevel(long money)
	{
		if (money <= 0)
		{
			return 0;
		}
		if (money == 1)
		{
			return 1;
		}
		if (money < 100000)
		{
			return 2;
		}
		if (money < 500000)
		{
			return 3;
		}
		if (money < 1000000)
		{
			return 4;
		}
		if (money < 5000000)
		{
			return 5;
		}
		if (money < 20000000)
		{
			return 6;
		}
		if (money < 50000000)
		{
			return 7;
		}
		return (money < 999999999) ? 8 : 9;
	}

	private void ReloadInside(BusinessState m, MansionCatalog.Site site, Ped me, int sig)
	{
		Vector3 at = me.Position;
		float heading = me.Heading;
		GssiLog.Write("mansion: reload inside " + site.Name + " at " + at);
		GTA.UI.Screen.FadeOut(400);
		Script.Wait(450);
		try
		{
			if (me.IsInVehicle())
			{
				me.Task.WarpOutOfVehicle(me.CurrentVehicle);
			}
			me.PositionNoOffset = McMissionKit.Foot(site.Sign);
			Script.Wait(1000);
			if (!ApplySets(m, site, state))
			{
				GssiLog.Write("mansion: reload — interior not ready, staying outside");
				Notification.PostTicker("Особняк обновляется — войдите снова через минуту.", isImportant: true);
				return;
			}
			appliedSig[m.Location] = sig;
			Script.Wait(500);
			int id = MainInterior(site);
			int until = Game.GameTime + 8000;
			while (Game.GameTime < until && (id == 0 || !Function.Call<bool>(Hash.IS_INTERIOR_READY, id)))
			{
				Script.Wait(100);
				id = MainInterior(site);
			}
			if (id == 0 || !Function.Call<bool>(Hash.IS_INTERIOR_READY, id))
			{
				GssiLog.Write("mansion: reload — interior did not load, staying outside");
				Notification.PostTicker("Особняк ещё загружается — войдите снова.", isImportant: true);
				return;
			}
			me.IsPositionFrozen = true;
			me.PositionNoOffset = at;
			me.Heading = heading;
			until = Game.GameTime + 4000;
			while (Game.GameTime < until && !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me))
			{
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, at.X, at.Y, at.Z);
				Script.Wait(100);
			}
			if (!Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me))
			{

				me.PositionNoOffset = McMissionKit.Foot(site.Sign);
				GssiLog.Write("mansion: reload — no collision, back to gate");
			}
			else
			{
				InteriorMapFix.Resume(site.Sign);
				GssiLog.Write("mansion: reload done " + site.Name);
			}
		}
		finally
		{
			me.IsPositionFrozen = false;
			GTA.UI.Screen.FadeIn(500);
		}
	}

	private bool Prompt(Ped me, Vector3 at, float r, string text, bool menuOpen)
	{
		if (menuOpen || me.IsInVehicle() || Game.GameTime < nextDoor || me.Position.DistanceTo(at) > r)
		{
			return false;
		}
		GssiHint.Frame(text);
		if (!Game.IsControlJustPressed(Control.Context))
		{
			return false;
		}
		nextDoor = Game.GameTime + 600;
		return true;
	}

	private void Interactions(BusinessState m, MansionCatalog.Site site, Ped me, bool menuOpen)
	{
		Vector3[] panels = site.Panels;
		foreach (Vector3 at in panels)
		{
			if (Prompt(me, at, 1.6f, "~INPUT_CONTEXT~ AI-консьерж", menuOpen))
			{
				Say("XM25_WALL_PANEL");
				OpenConcierge(state, save);
				return;
			}
		}
		panels = site.Elevator;
		foreach (Vector3 at in panels)
		{
			if (Prompt(me, at, 1.6f, "~INPUT_CONTEXT~ Лифт", menuOpen))
			{
				OpenFloors(m, site);
				return;
			}
		}
		if (Prompt(me, site.Helipad, 2.5f, "~INPUT_CONTEXT~ Volatus — вылет с площадки", menuOpen))
		{
			CallVolatus(fromPad: true);
			return;
		}
		if (Prompt(me, site.Gym, 2f, "~INPUT_CONTEXT~ Тренировка", menuOpen))
		{
			Say("XM25_GYM");
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, me, "WORLD_HUMAN_MUSCLE_FREE_WEIGHTS", 0, true);
			return;
		}
		if (Prompt(me, site.Bar, 2f, "~INPUT_CONTEXT~ Выпить шампанского", menuOpen))
		{
			Say("XM25_CHAMPAGNE_ARRIVED");
			me.Task.StartScenario("WORLD_HUMAN_DRINKING", 0f);
			return;
		}
		if (Prompt(me, site.Vault, 2f, "~INPUT_CONTEXT~ Хранилище", menuOpen))
		{
			long num = Game.Player.Money;
			Say((num > 50000000) ? "XM25_VAULT_IDLE_BILLIONAIRE" : ((num > 5000000) ? "XM25_VAULT_IDLE_MONEY_HIGH" : "XM25_VAULT_IDLE_MONEY_LOW"));
			Notification.PostTicker("Хранилище: на счету Франклина $" + num.ToString("N0"), isImportant: true);
			return;
		}
		if (((uint)m.GarageLevel & (true ? 1u : 0u)) != 0 && Prompt(me, site.Armory, 2f, "~INPUT_CONTEXT~ Оружейная", menuOpen))
		{
			Say("XM25_ARMORY");
			WeaponHash[] array = new WeaponHash[4]
			{
				WeaponHash.CarbineRifle,
				WeaponHash.Pistol,
				WeaponHash.PumpShotgun,
				WeaponHash.SMG
			};
			foreach (WeaponHash weaponHash in array)
			{
				me.Weapons.Give(weaponHash, 250, equipNow: false, isAmmoLoaded: true);
			}
			me.Armor = 100;
			Notification.PostTicker("Оружейная: боеприпасы и броня пополнены.", isImportant: true);
			return;
		}
		Vector3 vector = site.Garage;
		if (me.IsInVehicle() && me.Position.DistanceTo(vector) < 6f && me.CurrentVehicle.Driver == me && !menuOpen)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ Поставить машину в гараж особняка");
			if (Game.IsControlJustPressed(Control.Context))
			{
				StoreCar(m, me.CurrentVehicle);
			}
		}
		else if (Prompt(me, vector, 3f, "~INPUT_CONTEXT~ Гараж особняка", menuOpen))
		{
			OpenGarage(m, site);
		}
	}

	private void OpenFloors(BusinessState m, MansionCatalog.Site site)
	{
		floors.Clear();
		for (int i = 0; i < site.Elevator.Length; i++)
		{
			Vector3 to = site.Elevator[i];
			Item(floors, MansionCatalog.FloorNames[i], "", delegate
			{
				floors.Visible = false;
				FastTravel(to, interiorFloor: true);
			});
		}

		for (int lv = 0; lv < 2; lv++)
		{
			int level = lv;
			Item(floors, MansionGarage.LevelNames[lv], "20 мест, выезд — автолифт", delegate
			{
				floors.Visible = false;
				garageWorld.EnterOnFoot(state, m, m.Location, level);
			});
		}
		floors.Visible = true;
	}

	private void StoreCar(BusinessState m, Vehicle car)
	{
		int num = MansionCore.FreeSlot(state, m);
		if (num < 0)
		{
			Notification.PostTicker("~r~Гараж особняка полон (20).", isImportant: true);
			return;
		}
		if (ManagesVehicle(car))
		{
			Notification.PostTicker("Эту машину нельзя поставить в гараж.", isImportant: true);
			return;
		}
		state.Data[MansionCore.GarageKey(m, num)] = VehicleSnapshot.Capture(car).Serialize();
		try
		{
			save();
		}
		catch (Exception ex)
		{
			state.Data.Remove(MansionCore.GarageKey(m, num));
			GssiLog.Write("mansion garage save: " + ex.Message);
			Notification.PostTicker("~r~Не удалось сохранить машину в гараже.", isImportant: true);
			return;
		}
		Ped character = Game.Player.Character;
		GTA.UI.Screen.FadeOut(300);
		Script.Wait(350);
		character.Task.WarpOutOfVehicle(car);
		car.Delete();
		GTA.UI.Screen.FadeIn(400);
		Notification.PostTicker("Машина поставлена в гараж особняка (место " + (num + 1) + ").", isImportant: true);
	}

	private void OpenGarage(BusinessState m, MansionCatalog.Site site)
	{
		garage.Clear();
		int num = 0;
		for (int i = 0; i < 20; i++)
		{
			if (!state.Data.TryGetValue(MansionCore.GarageKey(m, i), out var v))
			{
				continue;
			}
			VehicleSnapshot snap;
			try
			{
				snap = VehicleSnapshot.Deserialize(v);
			}
			catch
			{
				continue;
			}
			num++;
			int slot = i;
			string localizedString = Game.GetLocalizedString(Function.Call<string>(Hash.GET_DISPLAY_NAME_FROM_VEHICLE_MODEL, snap.ModelHash));
			Item(garage, slot + 1 + ". " + (string.IsNullOrEmpty(localizedString) ? "Машина" : localizedString), snap.Plate, delegate
			{
				string key = MansionCore.GarageKey(m, slot);
				if (state.Data.TryGetValue(key, out var value) && !(value != v))
				{
					Vehicle vehicle = snap.Spawn(McMissionKit.Street(site.Garage), site.GarageHeading);
					if (!(vehicle == null) && vehicle.Exists())
					{
						state.Data.Remove(key);
						try
						{
							save();
						}
						catch (Exception ex)
						{
							state.Data[key] = value;
							vehicle.Delete();
							GssiLog.Write("mansion garage retrieval: " + ex.Message);
							Notification.PostTicker("~r~Не удалось выдать машину из гаража.", isImportant: true);
							return;
						}
						garage.Visible = false;
						Game.Player.Character.SetIntoVehicle(vehicle, VehicleSeat.Driver);
						vehicle.IsPersistent = false;
					}
				}
			});
		}
		if (num == 0)
		{
			garage.Add(new NativeItem("Гараж пуст", "Подъезжайте на машине к воротам гаража")
			{
				Enabled = false
			});
		}
		garage.Visible = true;
	}

	private void UpdateBlips(List<BusinessState> owned)
	{
		HashSet<int> hashSet = new HashSet<int>();
		foreach (BusinessState item in owned)
		{
			hashSet.Add(item.Location);
		}
		foreach (int item2 in new List<int>(blips.Keys))
		{
			if (!hashSet.Contains(item2))
			{
				if (blips[item2] != null && blips[item2].Exists())
				{
					blips[item2].Delete();
				}
				blips.Remove(item2);
			}
		}
		foreach (int item3 in hashSet)
		{
			if (!blips.TryGetValue(item3, out var value) || !(value != null) || !value.Exists())
			{
				value = BlipReg.Make(MansionCatalog.Sites[item3].Sign);
				OwnBlip.Style(value);
				value.Sprite = BlipSprite.Safehouse;
				value.IsShortRange = true;
				value.Name = MansionCatalog.Sites[item3].Name;
				blips[item3] = value;
			}
		}
	}

	internal string Summary(PlayerState s)
	{
		List<BusinessState> list = MansionCore.Owned(s);
		if (list.Count == 0)
		{
			return null;
		}
		string text = ((MansionCore.ActiveBoost(s, DateTime.UtcNow) != null) ? ", ускорение производства активно" : "");
		return "Особняк " + MansionCatalog.Sites[list[0].Location].Name + ", помощник " + MansionCatalog.Personas[MansionCore.Persona(s)] + (MansionCore.SecurityTeam(s) ? ", охрана нанята" : "") + text;
	}

	internal void Cleanup()
	{
		CleanupLimo();
		for (int g = 0; g < 3; g++)
		{
			GateCleanup(g, "cleanup");
		}

		for (int k = 0; k < storySwapped.Length; k++)
		{
			if (storySwapped[k] && Game.Player.Character.Position.DistanceTo(MansionCatalog.Sites[k].Probe) > BusinessKit.IplOff)
			{
				RestoreStory(k, "cleanup");
			}
		}
		MinimapMansions(false);
		garageWorld.Cleanup();
		party.Stop(this, quiet: true);
		if (volatus != null && volatus.Exists() && !Game.Player.Character.IsInVehicle(volatus))
		{
			volatus.Delete();
		}
		volatus = null;
		if (speaker != null && speaker.Exists())
		{
			speaker.Delete();
		}
		foreach (Blip value in blips.Values)
		{
			if (value != null && value.Exists())
			{
				value.Delete();
			}
		}
		blips.Clear();
	}
}
