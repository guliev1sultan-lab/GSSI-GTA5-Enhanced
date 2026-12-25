using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal sealed class CustomerBikes
{
	internal const int CooldownSec = 600;

	private const string JobKey = "clubhouse.custbike";

	private const string NextKey = "clubhouse.custbike.next";

	internal static readonly string[] Models = new string[19]
	{
		"reever", "shinobi", "stryder", "fcr2", "diablous2", "esskey", "vortex", "daemon2", "zombiea", "zombieb",
		"wolfsbane", "nightblade", "manchez", "hakuchou2", "faggio3", "defiler", "chimera", "avarus", "blazer4"
	};

	private static readonly string[] Names = new string[19]
	{
		"Reever", "Shinobi", "Stryder", "FCR", "Diabolus", "Esskey", "Vortex", "Daemon", "Zombie Bobber", "Zombie Chopper",
		"Wolfsbane", "Nightblade", "Manchez", "Hakuchou", "Faggio", "Defiler", "Chimera", "Avarus", "Blazer"
	};

	private static readonly Vector3[] Spot = new Vector3[2]
	{
		new Vector3(1109.677f, -3151.859f, -38.5186f),
		new Vector3(1013.0816f, -3158.4941f, -39.378f)
	};

	private static readonly float[] SpotHeading = new float[2] { 131.8386f, 38.5786f };

	private readonly NativeMenu menu = new NativeMenu("Мастерская", "Мотоцикл клиента");

	private readonly Random rng = new Random();

	private PlayerState state;

	private Action save;

	private ClientJob job;

	private Vehicle bike;

	private int layout = -1;

	private bool delivering;

	private Vector3 dropAt;

	private Blip dropBlip;

	private int deadline;

	internal bool Delivering => delivering;

	internal static int ModelIndex(string model)
	{
		return Array.IndexOf(Models, model);
	}

	internal static string Label(string model)
	{
		int num = ModelIndex(model);
		if (num < 0)
		{
			return model;
		}
		string localizedString = Game.GetLocalizedString(Models[num].ToUpperInvariant() + "_BSD");
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? Names[num] : localizedString;
	}

	internal static ClientJob NewJob(Random r)
	{
		ClientJob clientJob = ClientJobs.Create(r, 0);
		int num = r.Next(Models.Length);
		clientJob.Model = Models[num];
		clientJob.Label = Names[num];
		return clientJob;
	}

	internal CustomerBikes(ObjectPool pool)
	{
		pool.Add(menu);
	}

	private static string T(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private void Load()
	{
		job = ((state != null && state.Data.TryGetValue("clubhouse.custbike", out var value)) ? ClientJobs.Deserialize(value) : null);
	}

	private void Store()
	{
		if (job == null)
		{
			state.Data.Remove("clubhouse.custbike");
		}
		else
		{
			state.Data["clubhouse.custbike"] = ClientJobs.Serialize(job);
		}
		save();
	}

	internal void Enter(int interiorLayout, PlayerState s, Action saveState, bool bikeShop)
	{
		state = s;
		save = saveState;
		layout = interiorLayout;
		if (!bikeShop)
		{
			return;
		}
		Load();
		if (job == null && !delivering)
		{
			long result = 0L;
			if (state.Data.TryGetValue("clubhouse.custbike.next", out var value))
			{
				long.TryParse(value, out result);
			}
			if (DateTime.UtcNow.Ticks >= result)
			{
				job = NewJob(rng);
				try
				{
					Store();
				}
				catch (Exception ex)
				{
					GssiLog.Write("customer bike save: " + ex.Message);
					job = null;
					return;
				}
				Notification.PostTicker(T("BKR_CNT_CS1", "Клиент оставил мотоцикл для обслуживания."), isImportant: true);
				GssiLog.Write("customer bike arrived " + job.Model);
			}
		}
		if (job != null && !delivering)
		{
			SpawnParked();
		}
	}

	private void SpawnParked()
	{
		if (bike != null && bike.Exists())
		{
			return;
		}
		Model model = new Model(job.Model);
		if (!model.IsInCdImage || !model.Request(3000))
		{
			GssiLog.Write("customer bike model missing " + job.Model);
			return;
		}
		bike = World.CreateVehicle(model, Spot[layout], SpotHeading[layout]);
		model.MarkAsNoLongerNeeded();
		if (bike == null)
		{
			return;
		}
		bike.PlaceOnGround();
		bike.DirtLevel = 15f;
		if (!job.Tasks.Exists((ClientTask t) => t.Kind == "repair" && t.Done))
		{
			Function.Call(Hash.SET_VEHICLE_DAMAGE, bike.Handle, 0f, 0f, 0f, 500f, 10000f, false);
		}
		foreach (ClientTask task in job.Tasks)
		{
			if (task.Done)
			{
				AutoShopWorld.ApplyTask(bike, task);
			}
		}
		if (!string.IsNullOrEmpty(job.ExtraDone))
		{
			AutoShopWorld.ApplyExtra(bike, job.ExtraDone);
		}
		bike.IsInvincible = true;
		bike.LockStatus = VehicleLockStatus.CannotEnter;
		bike.IsPositionFrozen = true;
	}

	internal bool TickInside(Ped me, bool menuOpen, Action<Vehicle> rideOut)
	{
		if (menu.Visible)
		{
			return true;
		}
		if (bike == null || !bike.Exists() || job == null)
		{
			return false;
		}
		if (me.IsInVehicle(bike))
		{
			GssiHint.Frame(T("BSD_OT_EXIT", "Выезжайте из клубхауса.") + "~n~~INPUT_CONTEXT~");
			if (Game.IsControlJustPressed(Control.Context))
			{
				StartDelivery();
				rideOut(bike);
			}
			return true;
		}
		if (menuOpen || me.IsInVehicle() || me.Position.DistanceTo(bike.Position) > 2.2f)
		{
			return false;
		}
		GssiHint.Frame("~INPUT_CONTEXT~ Заказ клиента: " + Label(job.Model));
		if (Game.IsControlJustPressed(Control.Context))
		{
			OpenMenu();
		}
		return true;
	}

	private void OpenMenu()
	{
		menu.Clear();
		menu.Name = Label(job.Model) + " (" + ClientJobs.ClassNames[job.VehicleClass] + " класс)";
		foreach (ClientTask task in job.Tasks)
		{
			ClientTask t = task;
			NativeItem nativeItem = new NativeItem((t.Done ? "[готово] " : "") + t.Title, t.Done ? "Уже сделано" : "Стоимость работы, клиент вернёт её при доставке");
			nativeItem.AltTitle = (t.Done ? "" : ("$" + t.Cost.ToString("N0")));
			nativeItem.Enabled = !t.Done;
			nativeItem.Activated += delegate
			{
				DoTask(t);
			};
			menu.Add(nativeItem);
		}
		for (int i = 0; i < ClientJobs.ExtraKinds.Length; i++)
		{
			string kind = ClientJobs.ExtraKinds[i];
			NativeItem nativeItem2 = new NativeItem("Доп.: " + ClientJobs.ExtraTitles[i] + ((job.ExtraDone == kind) ? " [установлено]" : ""), "Не входит в заказ. Если клиенту понравится — бонус, если нет — штраф. Можно одно.");
			nativeItem2.Enabled = job.Ready && string.IsNullOrEmpty(job.ExtraDone);
			nativeItem2.Activated += delegate
			{
				job.ExtraDone = kind;
				if (bike != null && bike.Exists())
				{
					AutoShopWorld.ApplyExtra(bike, kind);
				}
				try
				{
					Store();
				}
				catch (Exception ex)
				{
					GssiLog.Write("customer bike save: " + ex.Message);
				}
				OpenMenu();
			};
			menu.Add(nativeItem2);
		}
		long num = ClientJobs.Payout(job, 100);
		NativeItem nativeItem3 = new NativeItem("Доставить клиенту", job.Ready ? (T("BSD_HT_BSDEL", "Клиент оплатит всю работу, но бонус уменьшится, если мотоцикл будет повреждён.") + " Без повреждений: $" + num.ToString("N0")) : "Сначала выполните весь заказ");
		nativeItem3.Enabled = job.Ready;
		nativeItem3.Activated += delegate
		{
			menu.Visible = false;
			bike.IsPositionFrozen = false;
			bike.LockStatus = VehicleLockStatus.Unlocked;
			Notification.PostTicker(T("BSD_OT_GET", "Садитесь на ~a~.").Replace("~a~", Label(job.Model)), isImportant: true);
		};
		menu.Add(nativeItem3);
		menu.Visible = true;
	}

	private void DoTask(ClientTask t)
	{
		if (t.Done)
		{
			return;
		}
		if (Game.Player.Money < t.Cost)
		{
			Notification.PostTicker("~r~Не хватает денег на работу.", isImportant: true);
			return;
		}
		int money = Game.Player.Money;
		Game.Player.Money = money - (int)t.Cost;
		t.Done = true;
		try
		{
			Store();
		}
		catch (Exception ex)
		{
			Game.Player.Money = money;
			t.Done = false;
			GssiLog.Write("customer bike task save: " + ex.Message);
			return;
		}
		if (bike != null && bike.Exists())
		{
			AutoShopWorld.ApplyTask(bike, t);
			if (t.Kind == "repair")
			{
				bike.Repair();
				bike.DirtLevel = 0f;
			}
		}
		OpenMenu();
		if (job.Ready)
		{
			Notification.PostTicker("~g~Заказ выполнен.~s~ Мотоцикл можно доставлять.", isImportant: true);
		}
	}

	private void StartDelivery()
	{
		delivering = true;
		bike.IsInvincible = false;
		bike.IsPersistent = true;
		dropAt = McMissionKit.Street(AutoShopWorld.Customers[rng.Next(AutoShopWorld.Customers.Length)]);
		if (dropBlip != null && dropBlip.Exists())
		{
			dropBlip.Delete();
		}
		dropBlip = BlipReg.Make(dropAt);
		dropBlip.Color = BlipColor.Yellow;
		dropBlip.ShowRoute = true;
		dropBlip.Name = T("BSD_BLIP_CBIK", "Мотоцикл клиента");
		deadline = Game.GameTime + 1800000;
		Notification.PostTicker(T("BSD_OT_DELI", "Доставьте ~a~ ~y~клиенту~s~.").Replace("~a~", Label(job.Model)), isImportant: true);
		GssiLog.Write("customer bike delivery " + job.Model + " to " + dropAt);
	}

	internal void TickOutside(Ped me)
	{
		if (!delivering)
		{
			return;
		}
		if (bike == null || !bike.Exists() || bike.IsDead || Game.GameTime > deadline)
		{
			Finish(ok: false);
			return;
		}
		if (Game.GameTime > deadline - 300000)
		{
			GTA.UI.Screen.ShowSubtitle("Доставка: " + (deadline - Game.GameTime) / 60000 + ":" + ((deadline - Game.GameTime) / 1000 % 60).ToString("00"), 100);
		}
		if (bike.Position.DistanceTo(dropAt) < 6f && bike.Speed < 1f && !me.IsInVehicle(bike) && me.Position.DistanceTo(dropAt) < 15f)
		{
			Finish(ok: true);
		}
		else if (bike.Position.DistanceTo(dropAt) < 6f && bike.Speed < 1f && me.IsInVehicle(bike))
		{
			GTA.UI.Screen.ShowSubtitle("Слезьте с мотоцикла, чтобы отдать его клиенту.", 100);
		}
	}

	private void Finish(bool ok)
	{
		delivering = false;
		if (dropBlip != null && dropBlip.Exists())
		{
			dropBlip.Delete();
		}
		dropBlip = null;
		int num = ((bike != null && bike.Exists() && !bike.IsDead) ? ((int)Math.Max(0f, Math.Min(100f, (bike.BodyHealth + bike.EngineHealth) / 20f))) : 0);
		if (ok)
		{
			long num2 = ClientJobs.Payout(job, num);
			GssiLedger.Income("mc_clubhouse", num2, "Доставка мотоцикла клиента");
			CargoCore.JobDone(state);
			Notification.PostTicker(T("BSD_TIC_DELL", "Вы доставили мотоцикл клиента.") + " $" + num2.ToString("N0"), isImportant: true);
		}
		else
		{
			Notification.PostTicker(T("BSD_BM_FAIL", "~a~ не доставлен.").Replace("~a~", Label(job.Model)), isImportant: true);
		}
		GssiLog.Write("customer bike end ok=" + ok + " health=" + num);
		if (bike != null && bike.Exists())
		{
			bike.IsPersistent = false;
			if (ok)
			{
				bike.Delete();
			}
		}
		bike = null;
		job = null;
		state.Data["clubhouse.custbike.next"] = DateTime.UtcNow.AddSeconds(600.0).Ticks.ToString();
		try
		{
			Store();
		}
		catch (Exception ex)
		{
			GssiLog.Write("customer bike save: " + ex.Message);
		}
	}

	internal void Leave()
	{
		menu.Visible = false;
		if (!delivering && bike != null && bike.Exists())
		{
			bike.Delete();
		}
		if (!delivering)
		{
			bike = null;
		}
	}
}
