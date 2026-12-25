using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal sealed class AcidLabWorld
{
	private readonly NativeMenu menu = new NativeMenu("Кислотная лаборатория", "Mutt");

	private readonly McMissionKit kit = new McMissionKit();

	private PlayerState state;

	private Action save;

	private Vehicle truck;

	private Vehicle bike;

	private Blip blip;

	private Blip goal;

	private Ped mutt;

	private bool inside;

	private int interior;

	private int lastTick = -1;

	private int nextDoor;

	private int checkpoint;

	private int muttMode = -1;

	private Vector3 insidePoint;

	private Vector3 freakshop;

	private bool selling;

	private int dropsDone;

	private int saleEnd;

	private int soldUnits;

	private long salePay;

	private Vector3[] drops = new Vector3[0];

	private bool finishingSale;

	private int nextPayout;

	private string saleEndReason;

	internal static AcidLabWorld Instance;

	internal string PhoneSale(PlayerState s)
	{
		BusinessState b = AcidCore.Owned(s);
		if (b == null) return "Нет лаборатории";
		if (b.Stock <= 0) return "Нечего продавать";
		if (selling) return "Продажа уже идёт";
		if (state == null) state = s;
		StartSale(b);
		return selling ? null : "Сейчас нельзя начать продажу";
	}

	internal AcidLabWorld(ObjectPool pool)
	{
		Instance = this;
		pool.Add(menu);
		NativeMenu nativeMenu = menu;
		EventHandler value = delegate
		{
			Build();
		};
		nativeMenu.Shown += value;
	}

	internal bool ManagesVehicle(Vehicle v)
	{
		return v != null && (v == truck || v == bike);
	}

	private Vector3 Freakshop()
	{
		if (freakshop != Vector3.Zero)
		{
			return freakshop;
		}
		bool ok;
		Vector3 result = McMissionKit.WalkwayNear(606f, -412.2f, out ok);
		if (!ok)
		{
			return result;
		}
		freakshop = result;
		return freakshop;
	}

	private void Build()
	{
		menu.Clear();
		BusinessState b = AcidCore.Owned(state);
		if (b == null)
		{
			return;
		}
		menu.Add(new NativeItem("Продукт: " + b.Stock + "/" + 160 + " ($" + AcidCore.SaleValue(b).ToString("N0") + ")", "")
		{
			Enabled = false
		});
		menu.Add(new NativeItem("Сырьё: " + b.Supplies + "/" + 100, "")
		{
			Enabled = false
		});
		int num = 100 - b.Supplies;
		Add((num >= 20) ? ("Купить сырьё — $" + AcidCore.SupplyPrice(num).ToString("N0")) : "Сырья достаточно", "$600 за единицу, минимум 20", delegate
		{
			Purchase(() => AcidCore.TryBuySupplies(state, b, save), "Сырьё куплено.", "~r~Не хватает денег или сырьё уже есть.");
		});
		if (b.EquipmentLevel == 0)
		{
			Add("Улучшить оборудование — $" + 250000L.ToString("N0"), "1 сырьё на 1 продукт, $2,095 за единицу, быстрее", delegate
			{
				Purchase(() => AcidCore.TryUpgrade(state, b, save), "Оборудование улучшено.", "~r~Не хватает денег или оборудование уже куплено.");
			});
		}
		if (b.Decor == 0)
		{
			Add("Своё название продукта (+5%)", "", delegate
			{
				b.Decor = 1;
				save();
				Notification.PostTicker("Название продукта задано: цена +5%.", isImportant: true);
				menu.Visible = false;
			});
		}
		Add(AcidCore.BoostReady(state, b, DateTime.UtcNow) ? "Ускорить производство (×2 до 80 ед.)" : "Ускорение уже использовано сегодня", "Раз в 24 часа", delegate
		{
			if (AcidCore.BoostReady(state, b, DateTime.UtcNow))
			{
				AcidCore.StartBoost(state, b, DateTime.UtcNow);
				save();
				Notification.PostTicker("Производство ускорено.", isImportant: true);
			}
			menu.Visible = false;
		});
		Add((b.Stock > 0) ? ("Продать продукт — $" + AcidCore.SaleValue(b).ToString("N0")) : "Нечего продавать", "На мотоцикле Manchez Scout C, 5 точек", delegate
		{
			StartSale(b);
		});

		bool fetchOk = LaptopExtras.FetchInfo(state, b, out _, out string flabel, out int fcost);
		Add(fetchOk ? ("Сырьё: отправить сотрудников — $" + fcost.ToString("N0")) : "Сырьё: сотрудники — не нужно", fetchOk ? "Водитель и охранник привезут " + flabel : "", delegate
		{
			if (!LaptopExtras.FetchInfo(state, b, out _, out _, out _)) return;
			GssiNotify.Result(null, LaptopExtras.DoFetch(state, b, save), null);
			menu.Visible = false;
		});
		bool courierOk = LaptopExtras.CourierInfo(state, b, out long cpay, out _, out _, out _);
		Add(courierOk ? ("Продать: сотрудники (курьер) — +$" + (cpay * (100 - NpcDelivery.FeePercent) / 100).ToString("N0")) : "Продать: сотрудники — нечего везти", "Курьер и 2 машины охраны, деньги по прибытии", delegate
		{
			if (!LaptopExtras.CourierInfo(state, b, out _, out _, out _, out _)) return;
			GssiNotify.Result(null, LaptopExtras.DoCourier(state, b, save), null);
			menu.Visible = false;
		});
	}

	private void Purchase(Func<bool> buy, string success, string unavailable)
	{
		state.Bank = Game.Player.Money;
		try
		{
			if (!buy())
			{
				Notification.PostTicker(unavailable, isImportant: true);
				return;
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("acid purchase save: " + ex.Message);
			Notification.PostTicker("~r~Не удалось сохранить покупку.", isImportant: true);
			return;
		}
		Game.Player.Money = (int)state.Bank;
		menu.Visible = false;
		Notification.PostTicker(success, isImportant: true);
	}

	private void Add(string t, string d, Action a)
	{
		NativeItem nativeItem = new NativeItem(t, d);
		nativeItem.Activated += delegate
		{
			a();
		};
		menu.Add(nativeItem);
	}

	internal void Tick(PlayerState s, bool menuOpen, Action saveState)
	{
		state = s;
		save = saveState;
		BusinessState businessState = AcidCore.Owned(s);
		if (businessState == null)
		{
			Cleanup();
			return;
		}
		int gameTime = Game.GameTime;
		if (lastTick < 0)
		{
			lastTick = gameTime;
		}
		int num = gameTime - lastTick;
		if (num >= 1000)
		{
			lastTick = gameTime;
			try
			{
				int num2 = AcidCore.Advance(s, businessState, num, MansionCore.BoostFactor(s, businessState, DateTime.UtcNow));
				ProductionLog.Note("кислотная лаборатория", businessState, AcidCore.ProductCap, businessState.Staff);
				checkpoint += num;
				if (num2 > 0 || checkpoint >= 30000)
				{
					checkpoint = 0;
					save();
				}
			}
			catch (Exception ex)
			{
				GssiLog.Write("acid tick failed: " + ex.Message);
			}
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return;
		}
		Vector3 vector = Freakshop();
		if (this.blip == null || !this.blip.Exists())
		{
			this.blip = BlipReg.Make(vector);
			OwnBlip.Style(this.blip);
			this.blip.Sprite = BlipSprite.AcidLab;
			this.blip.IsShortRange = true;
			this.blip.Name = "Кислотная лаборатория";
		}
		if (selling)
		{
			TickSale(character);
		}

		if (!inside && ReloadResume.Check("acid lab", AcidCore.LabProbe))
		{
			interior = ReloadResume.PlayerInterior();
			BusinessKit.Pin(interior, AcidCore.LabProbe, "acid lab");
			insidePoint = McMissionKit.Foot(AcidCore.LabProbe);
			inside = true;
			nextDoor = Game.GameTime + 800;
			ReloadResume.Log("acid lab", "");
		}
		if (inside)
		{
			if (character.IsDead || character.Position.DistanceTo(AcidCore.LabProbe) > 60f)
			{
				Leave();
				return;
			}
			UpdateMutt(businessState);
			if (Prompt(character, insidePoint + new Vector3(1.5f, 0f, 0f), 1.8f, "~INPUT_CONTEXT~ Управление лабораторией", menuOpen))
			{
				menu.Visible = true;
			}
			else if (Prompt(character, insidePoint, 1.6f, "~INPUT_CONTEXT~ Выйти из лаборатории", menuOpen))
			{
				Vector3 to = ((truck != null && truck.Exists()) ? truck.GetOffsetPosition(new Vector3(0f, -6f, 0f)) : vector);
				if (Move(character, to))
				{
					Leave();
				}
				else
				{
					Notification.PostTicker("~r~Не удалось выйти, попробуйте ещё раз.", isImportant: true);
				}
			}
			return;
		}
		if ((truck == null || !truck.Exists()) && freakshop != Vector3.Zero && character.Position.DistanceTo(vector) < 150f)
		{
			truck = kit.Car("brickade2", McMissionKit.Street(vector + new Vector3(8f, 0f, 0f)), 0f, persistent: true);
			if (truck != null)
			{
				kit.Vehicles.Remove(truck);
				truck.LockStatus = VehicleLockStatus.CannotEnter;
				Blip blip = truck.AddBlip();
				blip.Sprite = BlipSprite.AcidLab;
				blip.Color = BlipColor.Green;
				blip.Name = "Кислотная лаборатория";
			}
		}
		if (truck != null && truck.Exists() && Prompt(character, truck.GetOffsetPosition(new Vector3(0f, -5.5f, 0f)), 2.2f, "~INPUT_CONTEXT~ Войти в лабораторию", menuOpen))
		{
			Enter(businessState, character);
		}
	}

	private bool Prompt(Ped me, Vector3 at, float r, string text, bool menuOpen)
	{
		if (menuOpen || me.IsDead || me.IsInVehicle() || Game.GameTime < nextDoor || me.Position.DistanceTo(at) > r)
		{
			return false;
		}
		GssiHint.Frame(text);
		if (!Game.IsControlJustPressed(Control.Context))
		{
			return false;
		}
		nextDoor = Game.GameTime + 700;
		return true;
	}

	private bool Move(Ped me, Vector3 to)
	{
		bool ok = false;
		try
		{
			ok = me.Exists() && !me.IsDead && BusinessKit.MoveSafe(me, to);
		}
		finally
		{
			nextDoor = Game.GameTime + 800;
		}
		return ok;
	}

	private void Enter(BusinessState b, Ped me)
	{
		interior = Interiors.Wait(AcidCore.LabProbe);
		if (interior != 0)
		{
			BusinessKit.Pin(interior, AcidCore.LabProbe, "acid lab");
			int num = Game.GameTime + 5000;
			while (!Function.Call<bool>(Hash.IS_INTERIOR_READY, interior) && Game.GameTime < num)
			{
				Script.Yield();
			}
			if (!Function.Call<bool>(Hash.IS_INTERIOR_READY, interior))
			{
				Leave();
				Notification.PostTicker("~r~Лаборатория не загрузилась, попробуйте ещё раз.", isImportant: true);
				return;
			}
			int num2 = b.Stock * 5 / 160;
			int num3 = b.Supplies * 5 / 100;
			for (int i = 1; i <= 5; i++)
			{
				Function.Call((i <= num2) ? Hash.ACTIVATE_INTERIOR_ENTITY_SET : Hash.DEACTIVATE_INTERIOR_ENTITY_SET, interior, "set_product_0" + i);
				Function.Call((i <= num3) ? Hash.ACTIVATE_INTERIOR_ENTITY_SET : Hash.DEACTIVATE_INTERIOR_ENTITY_SET, interior, "set_supplies_0" + i);
			}
			Function.Call((b.EquipmentLevel > 0) ? Hash.ACTIVATE_INTERIOR_ENTITY_SET : Hash.DEACTIVATE_INTERIOR_ENTITY_SET, interior, "set_equipment_upgrade");

			if (BusinessKit.SetsChanged(interior, "acid|" + num2 + "|" + num3 + "|" + (b.EquipmentLevel > 0)))
			{
				BusinessKit.RefreshIfLoaded(interior, "acid lab");
			}
			insidePoint = McMissionKit.Foot(AcidCore.LabProbe);
			Vector3 position = me.Position;
			if (!Move(me, insidePoint))
			{

				Leave();
				Notification.PostTicker("~r~Лаборатория не прогрузилась, вы остались снаружи.", isImportant: true);
				return;
			}
			inside = true;
			Script.Wait(300);
			if (me.Exists() && me.Position.Z < insidePoint.Z - 4f)
			{
				Move(me, position);
				Leave();
				Notification.PostTicker("~r~Лаборатория не прогрузилась, вы возвращены наружу.", isImportant: true);
			}
			else
			{
				UpdateMutt(b);
			}
		}
		else
		{
			Notification.PostTicker("~r~Лаборатория не загрузилась, попробуйте ещё раз.", isImportant: true);
		}
	}

	private void UpdateMutt(BusinessState b)
	{
		NpcBusinessMode npcBusinessMode = NpcLife.ProductionMode(b.Active, b.Supplies, b.Stock, 160, AcidCore.SupplyPerUnit(b));
		if (mutt != null && mutt.Exists() && !mutt.IsDead && muttMode == (int)npcBusinessMode)
		{
			return;
		}
		ClearMutt();
		BusinessKit.PurgeModelNear(new string[2] { "ig_mutt", "s_m_y_waretech_01" }, new Vector3(484.6013f, -2625.7563f, -49.66f), 40f);
		Model model = new Model("ig_mutt");
		if (!model.IsInCdImage)
		{
			model = new Model("s_m_y_waretech_01");
		}
		if (model.IsInCdImage && model.Request(3000))
		{
			Vector3 position = McMissionKit.Foot(new Vector3(484.6013f, -2625.7563f, -49.66f));
			mutt = World.CreatePed(model, position, 80f);
			model.MarkAsNoLongerNeeded();
			if (!(mutt == null))
			{
				mutt.IsPersistent = true;
				mutt.BlockPermanentEvents = true;
				mutt.CanRagdoll = false;
				string text = ((npcBusinessMode == NpcBusinessMode.Working) ? "WORLD_HUMAN_CLIPBOARD" : "WORLD_HUMAN_STAND_MOBILE");
				Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, mutt, text, -1, false);
				muttMode = (int)npcBusinessMode;
				GssiLog.Write("acid Mutt mode " + npcBusinessMode);
			}
		}
	}

	private void ClearMutt()
	{
		if (mutt != null && mutt.Exists())
		{
			mutt.Delete();
		}
		mutt = null;
		muttMode = -1;
	}

	private void Leave()
	{
		menu.Visible = false;
		ClearMutt();
		if (interior != 0)
		{
			BusinessKit.Unpin(interior);
		}
		interior = 0;
		inside = false;
	}

	private void StartSale(BusinessState b)
	{
		if (b.Stock <= 0 || selling)
		{
			return;
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists() || character.IsDead)
		{
			return;
		}
		Vector3 vector = ((!inside) ? character.Position : ((truck != null && truck.Exists()) ? truck.GetOffsetPosition(new Vector3(0f, -6f, 0f)) : Freakshop()));
		drops = new Vector3[5];
		Random random = new Random();
		for (int i = 0; i < drops.Length; i++)
		{
			ref Vector3 reference = ref drops[i];
			reference = McMissionKit.Street(McMissionKit.Pick(blaine: false, random, Freakshop(), 300f));
		}
		Vector3 at = McMissionKit.Street(vector + new Vector3(3f, 3f, 0f));
		Vehicle vehicle = kit.Car("manchez3", at, character.Heading, persistent: true) ?? kit.Car("manchez", at, character.Heading, persistent: true);
		if (vehicle == null || !vehicle.Exists())
		{
			Notification.PostTicker("~r~Не удалось подготовить мотоцикл доставки.", isImportant: true);
			return;
		}
		kit.Vehicles.Remove(vehicle);
		soldUnits = b.Stock;
		salePay = (long)(AcidCore.SaleValue(b) * McExtras.PriceMul(state, b));
		bool flag = false;
		try
		{
			flag = AcidCore.ReserveSale(b, soldUnits, save);
		}
		catch (Exception ex)
		{
			GssiLog.Write("acid sale reservation: " + ex.Message);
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
			Notification.PostTicker("~r~Не удалось сохранить продажу.", isImportant: true);
			return;
		}
		bike = vehicle;
		menu.Visible = false;
		finishingSale = false;
		nextPayout = 0;
		dropsDone = 0;
		saleEnd = Game.GameTime + 1200000;
		selling = true;
		if (inside)
		{
			if (Move(character, vector))
			{
				Leave();
			}
		}
		McMissionKit.Lester("Mutt", "Продукт на байке. Разбрось его по " + drops.Length + " точкам за 20 минут (E рядом с меткой).");
	}

	private void TickSale(Ped me)
	{
		if (finishingSale)
		{
			if (Game.GameTime >= nextPayout)
			{
				EndSale(saleEndReason);
			}
			return;
		}
		int num = Math.Max(0, saleEnd - Game.GameTime) / 1000;
		GTA.UI.Screen.ShowSubtitle("Продажа кислоты: " + num / 60 + ":" + (num % 60).ToString("00"), 1100);
		if (bike == null || !bike.Exists() || bike.IsDead || num <= 0)
		{
			EndSale((bike == null || !bike.Exists() || bike.IsDead) ? "мотоцикл уничтожен" : "время вышло");
			return;
		}
		Vector3 position = drops[dropsDone];
		if (goal == null || !goal.Exists())
		{
			goal = BlipReg.Make(position);
			goal.Color = BlipColor.Yellow;
			goal.ShowRoute = true;
			goal.Name = "Точка " + (dropsDone + 1) + "/" + drops.Length;
		}
		if (!(me.Position.DistanceTo(position) < 14f))
		{
			return;
		}
		GssiHint.Frame("~INPUT_CONTEXT~ Бросить пакет");
		if (Game.IsControlJustPressed(Control.Context))
		{
			dropsDone++;
			goal.Delete();
			goal = null;
			if (dropsDone >= drops.Length)
			{
				EndSale(null);
			}
		}
	}

	private void EndSale(string why)
	{
		finishingSale = true;
		saleEndReason = why;
		nextPayout = Game.GameTime + 5000;
		long num = salePay * dropsDone / 5;
		long num2 = Game.Player.Money + num;
		if (num2 <= int.MaxValue)
		{
			long bank = state.Bank;
			state.Bank = num2;
			try
			{
				save();
			}
			catch (Exception ex)
			{
				state.Bank = bank;
				GssiLog.Write("acid sale payout: " + ex.Message);
				return;
			}
			Game.Player.Money = (int)num2;
			Notification.PostTicker(((num > 0) ? "~g~" : "~r~") + "Продажа кислоты~s~: $" + num.ToString("N0") + ((why != null) ? (" (" + why + ")") : ""), isImportant: true);
			if (goal != null && goal.Exists())
			{
				goal.Delete();
			}
			if (bike != null && bike.Exists())
			{
				bike.IsPersistent = false;
				bike.MarkAsNoLongerNeeded();
			}
			goal = null;
			bike = null;
			selling = false;
		}
	}

	internal void Cleanup()
	{
		BusinessState businessState = ((state != null) ? AcidCore.Owned(state) : null);
		if (selling && businessState != null)
		{
			businessState.Stock += soldUnits - soldUnits * dropsDone / 5;
			try
			{
				save();
			}
			catch
			{
			}
		}
		Leave();
		if (blip != null && blip.Exists())
		{
			blip.Delete();
		}
		if (goal != null && goal.Exists())
		{
			goal.Delete();
		}
		kit.Clear(deleteVehicles: true);
		if (truck != null && truck.Exists())
		{
			truck.Delete();
		}
		blip = null;
		goal = null;
		truck = null;
		selling = false;
	}
}
