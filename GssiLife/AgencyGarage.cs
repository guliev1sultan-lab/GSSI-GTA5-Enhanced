using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal static class AgencyGarage
{
	private const string Ipl = "sf_int_placement_sec_interior_2_dlc_garage_sec_milo_";

	internal const int Slots = 20;

	private static readonly Vector3 Probe = new Vector3(-1071.83f, -77.96f, -95f);

	private static readonly Vector3 FootExit = new Vector3(-1072.187f, -72.2913f, -91.2f);

	private static readonly Vector3[] AreaA = new Vector3[4]
	{
		new Vector3(-614.9235f, -736.2521f, 26.88276f),
		new Vector3(-991.0212f, -763.97107f, 14.772817f),
		new Vector3(-1028.9136f, -410.96973f, 32.287163f),
		new Vector3(356.52747f, -79.62252f, 66.108696f)
	};

	private static readonly Vector3[] AreaB = new Vector3[4]
	{
		new Vector3(-614.9235f, -740.2846f, 30.055063f),
		new Vector3(-983.22906f, -763.99115f, 17.870977f),
		new Vector3(-1032.7822f, -412.94595f, 35.47135f),
		new Vector3(360.318f, -68.95592f, 69.321915f)
	};

	private static readonly float[] AreaW = new float[4] { 1.75f, 1.75f, 1.625f, 2.6875f };

	private static readonly Vector3[] Out = new Vector3[4]
	{
		new Vector3(-608.4036f, -737.7643f, 27.9711f),
		new Vector3(-986.098f, -756.233f, 15.0415f),
		new Vector3(-1028.6725f, -416.8604f, 32.2732f),
		new Vector3(354.3929f, -72.7361f, 66.1927f)
	};

	private static readonly float[] OutH = new float[4] { 271.1021f, 359.9032f, 206.9174f, 71.2684f };

	private static readonly Vector3[] Spot = new Vector3[20]
	{
		new Vector3(-1078.5613f, -80.9407f, -91.2f),
		new Vector3(-1078.5613f, -84.6651f, -95.5998f),
		new Vector3(-1078.5613f, -80.9984f, -95.5998f),
		new Vector3(-1078.5613f, -76.6328f, -95.5998f),
		new Vector3(-1078.5613f, -72.7904f, -95.5998f),
		new Vector3(-1078.5613f, -68.2388f, -95.5998f),
		new Vector3(-1066.6024f, -64.7284f, -95.5998f),
		new Vector3(-1066.6024f, -68.5334f, -95.5998f),
		new Vector3(-1066.6024f, -72.8862f, -95.5998f),
		new Vector3(-1066.6024f, -76.5473f, -95.5998f),
		new Vector3(-1066.6024f, -81.0381f, -95.5998f),
		new Vector3(-1078.5613f, -84.6651f, -99.9998f),
		new Vector3(-1078.5613f, -80.9984f, -99.9998f),
		new Vector3(-1078.5613f, -76.6328f, -99.9998f),
		new Vector3(-1078.5613f, -72.7904f, -99.9998f),
		new Vector3(-1078.5613f, -68.2388f, -99.9998f),
		new Vector3(-1066.6024f, -64.7284f, -99.9998f),
		new Vector3(-1066.6024f, -68.5334f, -99.9998f),
		new Vector3(-1066.6024f, -72.8862f, -99.9998f),
		new Vector3(-1066.6024f, -76.5473f, -99.9998f)
	};

	private static ObjectPool poolField;

	private static NativeMenu exitMenu;

	private static readonly Vehicle[] cars = new Vehicle[20];

	private static BusinessState inside;

	private static int nextPrompt;

	private static int interior;

	internal static bool RequestFromOffice;

	private static readonly Vector3 WorkshopSpot = new Vector3(-1079.1069f, -76.6635f, -91.2f);

	internal static Action<Vehicle, Func<Vehicle, bool>> OpenWorkshop;

	private static ObjectPool pool => poolField ?? (poolField = new ObjectPool());

	internal static bool Inside => inside != null;

	private static float SpotH(int i)
	{
		return (i <= 5 || (i >= 11 && i <= 15)) ? 270f : 90f;
	}

	internal static bool ManagesVehicle(Vehicle v)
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
		return false;
	}

	private static string L(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private static string Key(BusinessState b, int i)
	{
		return b.Id + ".agarage" + i;
	}

	internal static int Count(PlayerState s, BusinessState b)
	{
		int num = 0;
		for (int i = 0; i < 20; i++)
		{
			if (s.Data.ContainsKey(Key(b, i)))
			{
				num++;
			}
		}
		return num;
	}

	private static BusinessState Agency(PlayerState s)
	{
		if (inside != null)
		{
			return inside;
		}
		return BusinessKit.Owned(s, "agency", 4, (int i) => Out[i]);
	}

	internal static void Tick(PlayerState s, Action save, Action toOffice)
	{
		if (exitMenu != null && exitMenu.Visible)
		{
			pool.Process();
			MenuWheel.Tick(pool);
			return;
		}

		if (AgencyRoof.Tick(s, toOffice))
		{
			return;
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return;
		}
		BusinessState businessState = Agency(s);
		if (inside != null)
		{
			TickInside(s, character, save, toOffice);
		}
		else
		{
			if (businessState == null || Game.GameTime < nextPrompt)
			{
				return;
			}
			if (RequestFromOffice)
			{
				RequestFromOffice = false;
				Enter(s, businessState, character, null, save);
			}
			else
			{
				if (!character.IsInVehicle())
				{
					return;
				}
				Vehicle currentVehicle = character.CurrentVehicle;
				int location = businessState.Location;
				if (currentVehicle == null || currentVehicle.Driver != character || !Function.Call<bool>(Hash.IS_ENTITY_IN_ANGLED_AREA, currentVehicle.Handle, AreaA[location].X, AreaA[location].Y, AreaA[location].Z, AreaB[location].X, AreaB[location].Y, AreaB[location].Z, AreaW[location] * 2f, false, true, 0) || (!currentVehicle.Model.IsCar && !currentVehicle.Model.IsBike && !currentVehicle.Model.IsQuadBike))
				{
					return;
				}
				int num = -1;
				for (int i = 0; i < 20; i++)
				{
					if (!s.Data.ContainsKey(Key(businessState, i)))
					{
						num = i;
						break;
					}
				}
				GssiHint.Frame((num < 0) ? "Гараж агентства заполнен (20/20)." : ("~INPUT_CONTEXT~ " + L("FHQ_EXT_T_G", "Гараж агентства")));
				if (num >= 0 && Game.IsControlJustPressed(Control.Context))
				{
					s.Data[Key(businessState, num)] = VehicleSnapshot.Capture(currentVehicle).Serialize();
					try
					{
						save();
					}
					catch
					{
						s.Data.Remove(Key(businessState, num));
						throw;
					}
					Enter(s, businessState, character, currentVehicle, save, num);
				}
			}
		}
	}

	private static ExteriorScenes.GarageSite Site(int loc)
	{
		return (loc >= 0 && loc < ExteriorData1.AgencyGarages.Length) ? ExteriorData1.AgencyGarages[loc] : null;
	}

	private static void Enter(PlayerState s, BusinessState b, Ped me, Vehicle drove, Action save, int seatSlot = -1)
	{
		if (drove != null)
		{
			ExteriorScenes.CarIn(Site(b.Location), drove);
		}
		GTA.UI.Screen.FadeOut(500);
		Script.Wait(550);
		try
		{
			Function.Call(Hash.REQUEST_IPL, "sf_int_placement_sec_interior_2_dlc_garage_sec_milo_");
			interior = Interiors.Wait(Probe);
			if (interior != 0)
			{
				BusinessKit.EnableOnce(interior);
				BusinessKit.Pin(interior, Probe, "agency garage");
				int num = Game.GameTime + 5000;
				while (!Function.Call<bool>(Hash.IS_INTERIOR_READY, interior) && Game.GameTime < num)
				{
					Script.Yield();
				}
				Sets(s, b);
			}
			if (interior == 0 || !Function.Call<bool>(Hash.IS_INTERIOR_READY, interior))
			{
				Notification.PostTicker("~r~Гараж агентства не загрузился.", isImportant: true);
				GssiLog.Write("agency garage interior missing");

				if (drove != null && seatSlot >= 0)
				{
					s.Data.Remove(Key(b, seatSlot));
					try { save(); } catch { }
				}
				return;
			}
			if (drove != null)
			{
				me.Task.WarpOutOfVehicle(drove);
				drove.Delete();
			}
			inside = b;
			for (int i = 0; i < 20; i++)
			{
				SpawnSlot(s, b, i);
			}
			if (seatSlot >= 0 && cars[seatSlot] != null)
			{
				me.SetIntoVehicle(cars[seatSlot], VehicleSeat.Driver);
			}
			else if (!BusinessKit.MoveSafe(me, FootExit, -1f, fade: false))
			{
				GssiLog.Write("agency garage: enter - player not moved, state kept outside");
				inside = b;
				Clear();
				if (drove != null && seatSlot >= 0 && drove.Exists())
				{
					s.Data.Remove(Key(b, seatSlot));
					try { save(); } catch { }
				}
				Notification.PostTicker("~r~Гараж агентства не загрузился.", isImportant: true);
				return;
			}
			nextPrompt = Game.GameTime + 1500;
			InteriorMapFix.Resume(Out[b.Location]);
			GssiLog.Write("agency garage enter " + b.Location + ", cars " + Count(s, b));
		}
		finally
		{
			GTA.UI.Screen.FadeIn(700);
		}
	}

	private static void Sets(PlayerState s, BusinessState b)
	{
		PropertyDef propertyDef = PropertyRegistry.Find("agency");
		int num = propertyDef?.Choice(b, 4) ?? 0;
		int num2 = propertyDef?.Choice(b, 3) ?? 0;
		bool flag = propertyDef != null && propertyDef.Choice(b, 2) == 1;

		bool changed = false;
		Action<string, bool> action = delegate(string n, bool on)
		{
			if (Function.Call<bool>(Hash.IS_INTERIOR_ENTITY_SET_ACTIVE, interior, n) != on)
			{
				Function.Call(on ? Hash.ACTIVATE_INTERIOR_ENTITY_SET : Hash.DEACTIVATE_INTERIOR_ENTITY_SET, interior, n);
				changed = true;
			}
		};
		for (int i = 1; i <= 3; i++)
		{
			action("Entity_Set_Art_" + i, i == num + 1);
			action("Entity_Set_Art_" + i + "_NoMod", !flag && i == num + 1);
		}
		for (int i = 1; i <= 9; i++)
		{
			action("Entity_Set_Wallpaper_0" + i, i == num2 + 1);
		}
		action("Entity_Set_Tints", arg2: true);
		Function.Call(Hash.SET_INTERIOR_ENTITY_SET_TINT_INDEX, interior, "Entity_Set_Tints", 3);
		action("Entity_Set_Workshop_Wall", !flag);
		action("Entity_Set_Workshop_Lights", flag);
		if (changed)
		{
			BusinessKit.RefreshIfLoaded(interior, "agency garage");
			GssiLog.Write("agency garage: sets changed - refresh");
		}
	}

	private static void SpawnSlot(PlayerState s, BusinessState b, int i)
	{
		if (s.Data.TryGetValue(Key(b, i), out var value))
		{
			try
			{
				cars[i] = VehicleSnapshot.Deserialize(value).Spawn(Spot[i], SpotH(i));
			}
			catch (Exception ex)
			{
				GssiLog.Write("agency garage slot " + i + ": " + ex.Message);
			}
			if (cars[i] != null)
			{
				cars[i].IsPersistent = true;
				cars[i].PlaceOnGround();
			}
		}
	}

	private static void TickInside(PlayerState s, Ped me, Action save, Action toOffice)
	{
		BusinessState b = inside;
		if (me.IsDead || me.Position.DistanceTo(Probe) > 80f)
		{
			Clear();
		}
		else
		{
			if (me.IsInVehicle())
			{
				Vehicle currentVehicle = me.CurrentVehicle;
				int num = Array.IndexOf(cars, currentVehicle);
				if (num < 0 || currentVehicle.Driver != me)
				{
					return;
				}
				VehicleWorkshop.EnsureDrivable(currentVehicle, "agency garage");
				PropertyDef propertyDef = PropertyRegistry.Find("agency");
				if (VehicleWorkshop.Visible)
				{
					return;
				}
				if (propertyDef != null && propertyDef.Choice(b, 2) == 1 && currentVehicle.Position.DistanceTo(WorkshopSpot) < 3.5f)
				{
					GssiHint.Frame("~INPUT_CONTEXT_SECONDARY~ Мастерская агентства");
					if (Game.IsControlJustPressed(Control.ContextSecondary))
					{
						int sl = num;
						BusinessState bb = b;

						VehicleWorkshop.Open(currentVehicle, "Мастерская агентства", delegate(Vehicle car)
						{
							s.Data[Key(bb, sl)] = VehicleSnapshot.Capture(car).Serialize();
							try
							{
								save();
							}
							catch (Exception ex)
							{
								GssiLog.Write("agency workshop save: " + ex.Message);
							}
							return true;
						}, agency: true);
						return;
					}
				}
				GssiHint.Frame("~INPUT_CONTEXT~ " + L("FHQ_E_O_5", "Выехать на машине"));
				if (!Game.IsControlJustPressed(Control.Context))
				{
					return;
				}
				string text = VehicleSnapshot.Capture(currentVehicle).Serialize();
				s.Data[Key(b, num)] = text;
				GTA.UI.Screen.FadeOut(500);
				Script.Wait(550);
				try
				{
					Clear();
					ExteriorScenes.GarageSite outSite = Site(b.Location);
					Vehicle vehicle = (outSite != null)
						? VehicleSnapshot.Deserialize(text).Spawn(outSite.CarStart + outSite.Outward * 2f, outSite.OutHeading)
						: VehicleSnapshot.Deserialize(text).Spawn(Out[b.Location], OutH[b.Location]);
					if (!(vehicle == null))
					{
						s.Data.Remove(Key(b, num));
						try
						{
							save();
						}
						catch
						{
							s.Data[Key(b, num)] = text;
							vehicle.Delete();
							throw;
						}
						me.SetIntoVehicle(vehicle, VehicleSeat.Driver);
						if (outSite != null)
						{
							ExteriorScenes.CarOut(outSite, vehicle);
						}
					}
					return;
				}
				finally
				{
					GTA.UI.Screen.FadeIn(700);
					nextPrompt = Game.GameTime + 3000;
				}
			}
			if (me.Position.DistanceTo(FootExit) > 1.6f || Game.GameTime < nextPrompt)
			{
				return;
			}
			GssiHint.Frame("~INPUT_CONTEXT~ " + L("FHQ_EXT_T_G", "Гараж агентства"));
			if (!Game.IsControlJustPressed(Control.Context))
			{
				return;
			}
			if (exitMenu == null)
			{
				exitMenu = new NativeMenu("", L("FHQ_EXT_T_G", "ГАРАЖ АГЕНТСТВА"));
				pool.Add(exitMenu);
			}
			exitMenu.Clear();
			NativeItem nativeItem = new NativeItem(L("FHQ_E_O_3", "Агентство"));
			nativeItem.Activated += delegate
			{
				exitMenu.Visible = false;
				GTA.UI.Screen.FadeOut(400);
				Script.Wait(450);
				try
				{
					Clear();
					if (toOffice != null)
					{
						toOffice();
					}
				}
				finally
				{
					GTA.UI.Screen.FadeIn(600);
				}
			};
			NativeItem nativeItem2 = new NativeItem(L("FHQ_E_O_0", "Выйти на улицу"));
			nativeItem2.Activated += delegate
			{
				exitMenu.Visible = false;
				int location = b.Location;
				GTA.UI.Screen.FadeOut(400);
				Script.Wait(450);
				try
				{
					Clear();

					ExteriorScenes.GarageSite footSite = Site(location);
					if (footSite != null)
					{
						BusinessKit.MoveSafe(me, footSite.CarStart + footSite.Outward * 1.5f + new Vector3(0f, 0f, 1f), footSite.OutHeading, fade: false);
					}
					else
					{
						BusinessKit.MoveSafe(me, Out[location], OutH[location], fade: false);
					}
				}
				finally
				{
					GTA.UI.Screen.FadeIn(600);
				}
			};
			exitMenu.Add(nativeItem);
			exitMenu.Add(nativeItem2);
			exitMenu.Visible = true;
		}
	}

	internal static void Clear()
	{
		Ped character = Game.Player.Character;
		for (int i = 0; i < 20; i++)
		{
			if (cars[i] != null && cars[i].Exists())
			{
				if (character != null && character.IsInVehicle(cars[i]))
				{
					character.Task.WarpOutOfVehicle(cars[i]);
				}
				cars[i].Delete();
			}
			cars[i] = null;
		}
		if (interior != 0)
		{
			BusinessKit.Unpin(interior);
		}
		interior = 0;
		if (inside == null)
		{
			AgencyRoof.Clear();
		}
		inside = null;
		if (exitMenu != null)
		{
			exitMenu.Visible = false;
		}
	}
}
