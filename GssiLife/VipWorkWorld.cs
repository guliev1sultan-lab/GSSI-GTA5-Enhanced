using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

public sealed class VipWorkWorld
{
	private const int CooldownMs = 300000;

	private static readonly int[] PayOf = new int[4] { 20000, 20000, 15000, 10000 };

	private static readonly int[] LimitOf = new int[4] { 900000, 900000, 1800000, 1200000 };

	private static readonly int[] JobCooldownOf = new int[4] { 600000, 600000, 1200000, 600000 };

	private readonly int[] jobNext = new int[4];

	private static readonly string[] Labels = new string[4] { "GB_DPAD_HEAD", "PIM_MAGM210", "PIM_MAGM206", "PIM_MAGM207" };

	private static readonly string[] Fallback = new string[4] { "Headhunter", "Sightseer", "Hostile Takeover", "Asset Recovery" };

	private static readonly string[] Info = new string[4] { "Устраните 4 цели, отмеченные на карте.", "Найдите 3 посылки: телефон пищит чаще, когда вы ближе.", "Отбейте груз у охраны и доставьте покупателю.", "Угоните машину со стоянки полиции и доставьте, оторвавшись от погони." };

	private static readonly Vector3[] RecoverySpot = new Vector3[6]
	{
		new Vector3(-1039.6226f, -855.3737f, 3.8758f),
		new Vector3(861.2779f, -1357.7346f, 25.0962f),
		new Vector3(471.1763f, -1024.2334f, 27.1807f),
		new Vector3(530.3759f, -29.6076f, 69.6295f),
		new Vector3(1854.0391f, 11547f / (float)Math.PI, 32.7389f),
		new Vector3(-451.4124f, 5998.274f, 30.3405f)
	};

	private static readonly float[] RecoveryHeading = new float[6] { 237.632f, 269.772f, 95.7556f, 31.0119f, 30.2891f, 267.2382f };

	private static readonly string[] RecoveryModel = new string[6] { "pigalle", "comet2", "dominator", "feltzer3", "blazer", "lectro" };

	private static readonly Vector3[] DropCountry = new Vector3[3]
	{
		new Vector3(1685.7369f, 6435.9717f, 31.3601f),
		new Vector3(-1576.5239f, 5159.825f, 18.7791f),
		new Vector3(756.7225f, 4179.839f, 39.6685f)
	};

	private static readonly Vector3[] DropCity = new Vector3[3]
	{
		new Vector3(255.4336f, -3057.4062f, 4.7974f),
		new Vector3(-965.0558f, -2072.7173f, 8.4059f),
		new Vector3(-1209.3175f, -1305.5566f, 3.7185f)
	};

	private int recovery = -1;

	private bool wantedDropped;

	private readonly ObjectPool pool;

	private readonly NativeMenu menu = new NativeMenu("", "VIP Work");

	private readonly Random rng = new Random();

	private int job = -1;

	private int deadline;

	private int nextAt;

	private int stage;

	private int found;

	private Vector3 point;

	private Vector3 drop;

	private Blip goal;

	private Prop item;

	private Vehicle car;

	private readonly List<Ped> peds = new List<Ped>();

	private readonly List<Ped> targets = new List<Ped>();

	private PlayerState state;

	private static bool RecoveryBike(int v)
	{
		return v >= 4;
	}

	public VipWorkWorld(ObjectPool pool)
	{
		this.pool = pool;
		pool.Add(menu);
	}

	internal bool ManagesVehicle(Vehicle v)
	{
		return v != null && car != null && v == car;
	}

	private static string Name(int i)
	{
		string localizedString = Game.GetLocalizedString(Labels[i]);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? Fallback[i] : localizedString;
	}

	public void Open()
	{
		menu.Clear();
		int num = nextAt - Game.GameTime;
		for (int j = 0; j < Labels.Length; j++)
		{
			int i = j;
			NativeItem nativeItem = new NativeItem(Name(j), Info[j]);
			nativeItem.AltTitle = "$" + PayOf[j].ToString("N0");
			nativeItem.Enabled = job < 0 && num <= 0 && Game.GameTime >= jobNext[j];
			nativeItem.Activated += delegate
			{
				menu.Visible = false;
				Start(i);
			};
			menu.Add(nativeItem);
		}
		if (num > 0)
		{
			menu.Add(new NativeItem("Следующая работа через " + num / 60000 + ":" + (num / 1000 % 60).ToString("00"))
			{
				Enabled = false
			});
		}
		menu.Visible = true;
	}

	private Vector3 Around(Vector3 c, float r)
	{
		return McMissionKit.Street(c + new Vector3((float)(rng.NextDouble() * 2.0 * (double)r - (double)r), (float)(rng.NextDouble() * 2.0 * (double)r - (double)r), 0f));
	}

	private void SetGoal(Vector3 at, string name, float radius = 0f)
	{
		if (goal != null && goal.Exists())
		{
			goal.Delete();
		}
		goal = ((radius > 0f) ? BlipReg.Make(at, radius) : BlipReg.Make(at));
		goal.Color = BlipColor.Yellow;
		goal.Name = name;
		if (radius > 0f)
		{
			goal.Alpha = 110;
		}
		else
		{
			goal.ShowRoute = true;
		}
	}

	private Ped Enemy(Vector3 at, bool target)
	{
		Model model = new Model(target ? PedHash.Business01AMY : PedHash.MexGoon02GMY);
		if (!model.Request(3000))
		{
			return null;
		}
		Ped ped = World.CreatePed(model, at);
		model.MarkAsNoLongerNeeded();
		if (ped == null)
		{
			return null;
		}
		ped.Weapons.Give(target ? WeaponHash.Pistol : WeaponHash.MicroSMG, 300, equipNow: true, isAmmoLoaded: true);
		ped.RelationshipGroup = Game.GenerateHash("HATES_PLAYER");
		Blip blip = ped.AddBlip();
		blip.Color = BlipColor.Red;
		blip.Name = (target ? "Цель" : "Охрана");
		(target ? targets : peds).Add(ped);
		return ped;
	}

	private void Start(int i)
	{
		Vector3 position = Game.Player.Character.Position;
		job = i;
		stage = 0;
		found = 0;
		deadline = Game.GameTime + LimitOf[i];
		switch (i)
		{
		case 0:
		{
			for (int j = 0; j < 4; j++)
			{
				Ped ped = Enemy(Around(position, 1200f), target: true);
				if (!(ped != null))
				{
					continue;
				}
				ped.Task.WanderAround();
				for (int k = 0; k < 2; k++)
				{
					Ped ped2 = Enemy(ped.Position + new Vector3(2f, k, 0f), target: false);
					if (ped2 != null)
					{
						ped2.Task.FollowToOffsetFromEntity(ped, new Vector3(1.5f, -1f - (float)k, 0f), 1f);
					}
				}
			}
			break;
		}
		case 1:
			point = Around(position, 900f);
			SetGoal(point, "Район поиска", 120f);
			break;
		case 2:
			point = Around(position, 1000f);
			SetGoal(point, "Груз");
			break;
		case 3:
			recovery = rng.Next(RecoverySpot.Length);
			wantedDropped = false;
			point = RecoverySpot[recovery];
			SetGoal(point, RecoveryBike(recovery) ? "Мотоцикл" : "Машина");
			break;
		}
		Notification.PostTicker("~b~СекьюроСерв — " + Name(i) + "~s~: " + Info[i], isImportant: true);
		GssiLog.Write("vip: start " + Fallback[i]);
	}

	public void Tick(PlayerState s)
	{
		state = s;
		if (job < 0)
		{
			return;
		}
		Ped character = Game.Player.Character;
		if (character.IsDead || Game.GameTime > deadline)
		{
			End(ok: false);
			return;
		}
		int num = deadline - Game.GameTime;
		GTA.UI.Screen.ShowSubtitle(Name(job) + ": " + num / 60000 + ":" + (num / 1000 % 60).ToString("00"), 100);
		switch (job)
		{
		case 0:
			foreach (Ped target in targets)
			{
				if (target != null && target.Exists() && !target.IsDead)
				{
					return;
				}
			}
			End(ok: true);
			break;
		case 1:
		{
			if (item == null && character.Position.DistanceTo(point) < 150f)
			{
				Vector3 vector = Around(point, 80f);
				Model model = new Model("prop_box_ammo04a");
				if (model.Request(2000))
				{
					item = World.CreateProp(model, vector + new Vector3(0f, 0f, 0.2f), dynamic: false, placeOnGround: true);
					model.MarkAsNoLongerNeeded();
				}
			}
			if (item == null)
			{
				break;
			}
			float num2 = character.Position.DistanceTo(item.Position);
			if (Game.GameTime % 1500 < 30)
			{
				GTA.UI.Screen.ShowSubtitle("Сигнал: " + ((num2 < 15f) ? "очень сильный" : ((num2 < 40f) ? "сильный" : ((num2 < 80f) ? "средний" : "слабый"))), 1400);
			}
			if (!(num2 < 2.5f) || character.IsInVehicle())
			{
				break;
			}
			GssiHint.Frame("~INPUT_CONTEXT~ Забрать посылку");
			if (Game.IsControlJustPressed(Control.Context))
			{
				item.Delete();
				item = null;
				found++;
				if (found >= 3)
				{
					End(ok: true);
					break;
				}
				point = Around(character.Position, 900f);
				SetGoal(point, "Район поиска", 120f);
				Notification.PostTicker("Посылка " + found + "/3. Следующий сигнал отмечен.", isImportant: true);
			}
			break;
		}
		case 2:
			if (stage == 0)
			{
				if (item == null && character.Position.DistanceTo(point) < 200f)
				{
					Model model = new Model("prop_ld_case_01");
					if (model.Request(2000))
					{
						item = World.CreateProp(model, point + new Vector3(0f, 0f, 0.3f), dynamic: false, placeOnGround: true);
						model.MarkAsNoLongerNeeded();
					}
					for (int i = 0; i < 6; i++)
					{
						Ped ped = Enemy(Around(point, 12f), target: false);
						if (ped != null)
						{
							ped.Task.Combat(character);
						}
					}
				}
				if (item != null && character.Position.DistanceTo(item.Position) < 2.5f && !character.IsInVehicle())
				{
					GssiHint.Frame("~INPUT_CONTEXT~ Забрать груз");
					if (Game.IsControlJustPressed(Control.Context))
					{
						item.Delete();
						item = null;
						stage = 1;
						drop = Around(character.Position, 1500f);
						SetGoal(drop, "Покупатель");
					}
				}
			}
			else if (character.Position.DistanceTo(drop) < 8f)
			{
				End(ok: true);
			}
			break;
		case 3:
			if (stage == 0)
			{
				bool flag = RecoveryBike(recovery);
				if (car == null && character.Position.DistanceTo(point) < 200f)
				{
					Model model = new Model(RecoveryModel[recovery]);
					if (model.Request(3000))
					{
						car = World.CreateVehicle(model, point, RecoveryHeading[recovery]);
						MissionCar.Mark(car);
						model.MarkAsNoLongerNeeded();
					}
					if (car != null)
					{
						car.IsPersistent = true;
						car.PlaceOnGround();
						Blip blip = car.AddBlip();
						blip.Color = BlipColor.Blue;
						blip.Name = (flag ? "Мотоцикл" : "Машина");
					}
				}
				if (car != null && (!car.Exists() || car.IsDead))
				{
					End(ok: false);
					break;
				}
				if (car != null && character.Position.DistanceTo(car.Position) < 100f)
				{
					Game.Player.WantedLevel = Math.Max(Game.Player.WantedLevel, flag ? 3 : 4);
				}
				if (car != null && character.IsInVehicle(car))
				{
					stage = 1;
					drop = (flag ? DropCity : DropCountry)[rng.Next(3)];
					SetGoal(drop, "Доставка");
					Notification.PostTicker("Доставьте " + (flag ? "мотоцикл" : "машину") + ". Перед доставкой оторвитесь от полиции.", isImportant: true);
				}
				break;
			}
			if (car == null || !car.Exists() || car.IsDead)
			{
				End(ok: false);
				break;
			}
			if (!wantedDropped && car.Position.DistanceTo(point) > 1500f)
			{
				wantedDropped = true;
				if (Game.Player.WantedLevel > 2)
				{
					Game.Player.WantedLevel = 2;
				}
			}
			if (car.Position.DistanceTo(drop) < 8f && car.Speed < 2f)
			{
				if (Game.Player.WantedLevel > 0)
				{
					GTA.UI.Screen.ShowSubtitle("Сначала оторвитесь от полиции.", 200);
					break;
				}
				character.Task.LeaveVehicle(car, closeDoor: false);
				End(ok: true);
			}
			break;
		}
	}

	private void End(bool ok)
	{
		int num = job;
		job = -1;
		nextAt = Game.GameTime + 300000;
		if (num >= 0)
		{
			jobNext[num] = Game.GameTime + JobCooldownOf[num];
		}
		if (ok)
		{
			int num2 = ((num == 3 && RecoveryBike(recovery)) ? 5000 : PayOf[num]);
			GssiLedger.Income("ceo_office", num2, "VIP-работа CEO");
			CargoCore.JobDone(state);
			Notification.PostTicker("~g~" + Name(num) + " выполнено:~s~ $" + num2.ToString("N0"), isImportant: true);
		}
		else
		{
			Notification.PostTicker("~r~" + Name(num) + " провалено.~s~", isImportant: true);
		}
		GssiLog.Write("vip: end " + Fallback[Math.Max(0, num)] + " ok=" + ok);
		if (goal != null && goal.Exists())
		{
			goal.Delete();
		}
		if (item != null && item.Exists())
		{
			item.Delete();
		}
		foreach (Ped ped in peds)
		{
			if (ped != null && ped.Exists())
			{
				if (ped.AttachedBlip != null)
				{
					ped.AttachedBlip.Delete();
				}
				ped.MarkAsNoLongerNeeded();
			}
		}
		foreach (Ped target in targets)
		{
			if (target != null && target.Exists())
			{
				if (target.AttachedBlip != null)
				{
					target.AttachedBlip.Delete();
				}
				target.MarkAsNoLongerNeeded();
			}
		}
		if (car != null && car.Exists())
		{
			if (car.AttachedBlip != null)
			{
				car.AttachedBlip.Delete();
			}
			car.IsPersistent = false;
			car.MarkAsNoLongerNeeded();
		}
		peds.Clear();
		targets.Clear();
		goal = null;
		item = null;
		car = null;
	}

	public void Cleanup()
	{
		if (job >= 0)
		{
			End(ok: false);
		}
	}
}
