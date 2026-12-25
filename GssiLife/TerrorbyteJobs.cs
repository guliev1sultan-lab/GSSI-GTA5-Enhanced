using System;
using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.UI;

namespace GssiLife;

internal sealed class TerrorbyteJobs
{
	internal const int Cooldown = 300000;

	private static readonly int[] Reward = new int[4] { 30000, 30000, 30000, 20000 };

	private static readonly Vector3 Lifeinvader = new Vector3(-1081.6547f, -245.0639f, 36.7633f);

	private static readonly Vector3 Vangelico = new Vector3(-631.0463f, -227.6696f, 38.4782f);

	private static readonly Vector3 Alarm = new Vector3(-621.35614f, -230.3442f, 37.058857f);

	private static readonly Vector3 TruckSpot = new Vector3(-675.968f, -213.6275f, 36.0902f);

	private static readonly Vector3 DiamondDrop = new Vector3(-1553.1226f, 2141.3086f, 55.0777f);

	private readonly McMissionKit kit = new McMissionKit();

	private readonly Random rng = new Random();

	private readonly List<Blip> blips = new List<Blip>();

	private int job = -1;

	private int stage;

	private int place;

	private int timer;

	private int readyAt;

	private int hackIndex = -1;

	private int carrier;

	private Ped target;

	private Vehicle loot;

	private Prop item;

	private bool[] hacked = new bool[0];

	private Vector3 drop;

	internal bool ManagesVehicle(Vehicle v)
	{
		return v != null && (v == loot || kit.Vehicles.Contains(v));
	}

	private static string L(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private static void Obj(string label, string fallback)
	{
		Screen.ShowSubtitle(L(label, fallback), 1100);
	}

	internal int Start(PlayerState state, int which, Action save)
	{
		if (job >= 0 || which < 0 || which > 3)
		{
			return 1;
		}
		if (Game.GameTime < readyAt)
		{
			return 2;
		}
		job = which;
		stage = 0;
		timer = 0;
		hackIndex = -1;
		place = which switch
		{
			2 => rng.Next(TerrorbyteJobData.Targets.Length),
			1 => rng.Next(TerrorbyteJobData.DataSweep.Length),
			0 => rng.Next(TerrorbyteJobData.Banks.Length),
			_ => 0,
		};
		McMissionKit.Lester("Paige", L(which switch
		{
			3 => "JSG_BM_START",
			0 => "MBBJ_BMT_START",
			_ => "HACK_WORK_END",
		}, "Задание клиента"));
		GssiLog.Write("terrorbyte job " + which + " place " + place);
		return 0;
	}

	private void Goal(Vector3 at, string name, BlipColor c = BlipColor.Yellow)
	{
		ClearBlips();
		Blip blip = BlipReg.Make(at);
		blip.Color = c;
		blip.ShowRoute = true;
		blip.Name = name;
		blips.Add(blip);
	}

	private void ClearBlips()
	{
		foreach (Blip blip in blips)
		{
			if (blip != null && blip.Exists())
			{
				blip.Delete();
			}
		}
		blips.Clear();
	}

	private Ped Spawn(TbPed p, bool hostile)
	{
		Model model = new Model(p.Model);
		if (!model.IsInCdImage || !model.Request(3000))
		{
			return null;
		}
		Ped ped = World.CreatePed(model, p.Pos, p.Heading);
		model.MarkAsNoLongerNeeded();
		if (ped == null)
		{
			return null;
		}
		ped.IsPersistent = true;
		if (hostile)
		{
			kit.Arm(ped, (p.Weapon != null && p.Weapon != "WEAPON_UNARMED") ? ((WeaponHash)Game.GenerateHash(p.Weapon)) : WeaponHash.Pistol, blip: true);
		}
		else
		{
			ped.BlockPermanentEvents = false;
			kit.Enemies.Remove(ped);
		}
		return ped;
	}

	internal void Tick(PlayerState state, Action save)
	{
		if (job < 0)
		{
			return;
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return;
		}
		if (character.IsDead)
		{
			End(state, ok: false, save, "вы погибли");
			return;
		}
		int num = ((job == 0) ? Bank(character) : ((job == 1) ? DataSweep(character) : ((job == 2) ? Targeted(character) : Diamonds(character))));
		if (num != 0)
		{
			End(state, num > 0, save, (num < 0) ? "задание провалено" : null);
		}
	}

	private int Deliver(Ped me, Vector3 at, bool needVehicle)
	{
		if (stage < 90)
		{
			stage = 90;
			Goal(at, L("BB_DROP", "Точка сдачи"));
		}
		float num = ((needVehicle && loot != null && loot.Exists()) ? loot.Position : me.Position).DistanceTo(at);
		if (num < 60f)
		{
			World.DrawMarker(MarkerType.Cylinder, at - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(5f, 5f, 1.5f), Color.FromArgb(120, 240, 200, 60));
		}
		if (num > 6f)
		{
			return 0;
		}
		if (Game.Player.WantedLevel > 0)
		{
			Obj("MBBJ_LOSECOPS", "Оторвитесь от полиции.");
			return 0;
		}
		return 1;
	}

	private int Bank(Ped me)
	{
		TbPlace tbPlace = TerrorbyteJobData.Banks[place];
		switch (stage)
		{
		case 0:
			Goal(tbPlace.A, "Банк");
			stage = 1;
			return 0;
		case 1:
			Obj((place == 0) ? "MBBJ_GOTO_PS" : "MBBJ_GOTO_FB", "Езжайте к банку.");
			if (me.Position.DistanceTo(tbPlace.A) < 150f)
			{
				stage = 2;
				timer = Game.GameTime + 10000;
			}
			return 0;
		case 2:
		{
			Obj((Game.GameTime < timer - 5000) ? "MBBJ_HACKWAIT" : "MBBJ_LOCATECAM", "Пейдж взламывает камеры банка.");
			if (Game.GameTime < timer)
			{
				return 0;
			}
			List<Ped> list = new List<Ped>();
			for (int i = 0; i < tbPlace.Peds.Length; i++)
			{
				bool flag = tbPlace.Peds[i].Model == "HC_Gunman" || tbPlace.Peds[i].Model == "U_M_Y_GunVend_01";
				bool flag2 = tbPlace.Peds[i].Model.StartsWith("S_M_Y_Cop") || tbPlace.Peds[i].Model.StartsWith("S_M_Y_Sheriff");
				Ped ped = Spawn(tbPlace.Peds[i], flag);
				if (ped != null && flag)
				{
					list.Add(ped);
				}
				if (ped != null && flag2)
				{
					ped.Weapons.Give(WeaponHash.Pistol, 200, equipNow: true, isAmmoLoaded: true);
					ped.Task.Combat((list.Count > 0) ? list[0] : me);
				}
			}
			for (int i = 0; i < tbPlace.Vehicles.Length; i++)
			{
				Vehicle vehicle = kit.Car(tbPlace.Vehicles[i].Model, tbPlace.Vehicles[i].Pos, tbPlace.Vehicles[i].Heading, persistent: true);
				if (i == 0)
				{
					loot = vehicle;
				}
			}
			if (loot != null)
			{
				kit.Vehicles.Remove(loot);
				Blip blip2 = loot.AddBlip();
				blip2.Color = BlipColor.Red;
				blip2.Name = "Фургон грабителей";
				blips.Add(blip2);
			}
			ClearBlips();
			stage = 3;
			return 0;
		}
		case 3:
		{
			Obj("MBBJ_TAKEOUT", "Уничтожьте грабителей.");
			if (kit.AliveEnemies() > 0)
			{
				return 0;
			}
			Model model = new Model("prop_gold_bar");
			if (model.Request(2000))
			{
				item = World.CreateProp(model, ((loot != null && loot.Exists()) ? loot.Position : tbPlace.B) + new Vector3(0f, 0f, 0.5f), dynamic: true, placeOnGround: true);
				model.MarkAsNoLongerNeeded();
			}
			if (item != null)
			{
				Blip blip = item.AddBlip();
				blip.Color = BlipColor.Green;
				blip.Name = "Золото";
				blips.Add(blip);
			}
			stage = 4;
			return 0;
		}
		case 4:
			Obj("MBBJ_COLLECT", "Заберите золото.");
			if (item == null || !item.Exists() || me.Position.DistanceTo(item.Position) < 2f)
			{
				if (item != null && item.Exists())
				{
					item.Delete();
				}
				item = null;
				Game.Player.WantedLevel = Math.Max(Game.Player.WantedLevel, 2);
				stage = 5;
			}
			return 0;
		default:
			Obj("MBBJ_DELIVER", "Доставьте золото на точку.");
			return Deliver(me, tbPlace.C, needVehicle: false);
		}
	}

	private int DataSweep(Ped me)
	{
		TbPlace tbPlace = TerrorbyteJobData.DataSweep[place];
		if (stage == 0)
		{
			TbPed[] peds = tbPlace.Peds;
			foreach (TbPed p in peds)
			{
				Spawn(p, hostile: true);
			}
			hacked = new bool[tbPlace.Vehicles.Length];
			carrier = rng.Next(tbPlace.Vehicles.Length);
			for (int j = 0; j < tbPlace.Vehicles.Length; j++)
			{
				Vehicle vehicle = kit.Car(tbPlace.Vehicles[j].Model, tbPlace.Vehicles[j].Pos, tbPlace.Vehicles[j].Heading, persistent: true);
				if (!(vehicle == null))
				{
					Blip blip = vehicle.AddBlip();
					blip.Color = BlipColor.Blue;
					blip.Name = "Цель взлома";
					blips.Add(blip);
				}
			}
			McMissionKit.Lester("Paige", L("BB_DH_HMT_02", "Взломай цели, чтобы найти диски с данными."));
			stage = 1;
		}
		if (stage == 1)
		{
			Obj("BB_DH_OBJ_000", "Взломайте цели.");
			for (int j = 0; j < hacked.Length && j < kit.Vehicles.Count; j++)
			{
				Vehicle vehicle = kit.Vehicles[j];
				if (hacked[j] || vehicle == null || !vehicle.Exists())
				{
					continue;
				}
				if (me.Position.DistanceTo(vehicle.Position) > 30f)
				{
					if (hackIndex == j)
					{
						hackIndex = -1;
					}
					continue;
				}
				if (hackIndex != j)
				{
					hackIndex = j;
					timer = Game.GameTime + 8000;
				}
				Screen.ShowSubtitle(L("BB_DH_HMT_01", "Оставайтесь рядом, пока идёт взлом.") + " " + Math.Max(0, (timer - Game.GameTime) / 1000), 1100);
				if (Game.GameTime < timer)
				{
					return 0;
				}
				hacked[j] = true;
				hackIndex = -1;
				if (vehicle.AttachedBlip != null)
				{
					vehicle.AttachedBlip.Delete();
				}
				if (j == carrier)
				{
					loot = vehicle;
					kit.Vehicles.Remove(vehicle);
					Blip blip2 = vehicle.AddBlip();
					blip2.Color = BlipColor.Blue;
					blip2.Name = "Диски с данными";
					blips.Add(blip2);
					McMissionKit.Lester("Paige", L("BB_DH_HMT_04", "Диски в этой машине. Угоняй и вези на точку."));
					stage = 2;
				}
				return 0;
			}
			return 0;
		}
		if (loot == null || !loot.Exists() || loot.IsDead)
		{
			return -1;
		}
		if (!me.IsInVehicle(loot))
		{
			Obj("BB_DH_OBJ_022", "Угоните машину с дисками.");
			return 0;
		}
		Obj("BB_DH_OBJ_020", "Доставьте диски на точку.");
		return Deliver(me, tbPlace.A, needVehicle: true);
	}

	private int Targeted(Ped me)
	{
		TbPlace tbPlace = TerrorbyteJobData.Targets[place];
		switch (stage)
		{
		case 0:
			Goal(Lifeinvader, "Lifeinvader");
			stage = 1;
			return 0;
		case 1:
		{
			Obj("BB_IN_OBJ_000", "Езжайте в офис Lifeinvader.");
			if (me.Position.DistanceTo(Lifeinvader) > 120f)
			{
				return 0;
			}
			TbPed[] lifeinvaderSecurity = TerrorbyteJobData.LifeinvaderSecurity;
			foreach (TbPed p in lifeinvaderSecurity)
			{
				Ped ped = Spawn(p, hostile: false);
				if (ped != null)
				{
					ped.Weapons.Give(WeaponHash.Pistol, 100, equipNow: false, isAmmoLoaded: true);
				}
			}
			McMissionKit.Lester("Paige", L("BB_IN_HMT_03", "Взломай ноутбук наверху, чтобы найти цель."));
			Goal(TerrorbyteJobData.LifeinvaderSecurity[TerrorbyteJobData.LifeinvaderSecurity.Length - 2].Pos, "Ноутбук", BlipColor.Green);
			stage = 2;
			return 0;
		}
		case 2:
		{
			Vector3 pos = TerrorbyteJobData.LifeinvaderSecurity[TerrorbyteJobData.LifeinvaderSecurity.Length - 2].Pos;
			Obj("BB_IN_OBJ_02", "Взломайте ноутбук.");
			if (me.Position.DistanceTo(pos) > 2.5f)
			{
				return 0;
			}
			GssiHint.Frame(L("BB_IN_HMT_00", "~INPUT_CONTEXT~ Взломать ноутбук"));
			if (!Game.IsControlJustPressed(Control.Context))
			{
				return 0;
			}
			for (int j = 0; j < tbPlace.Peds.Length; j++)
			{
				Ped ped2 = Spawn(tbPlace.Peds[j], j > 0);
				if (j == 0)
				{
					target = ped2;
				}
			}
			if (target != null)
			{
				target.BlockPermanentEvents = false;
				Blip blip = target.AddBlip();
				blip.Color = BlipColor.Red;
				blip.Name = "Цель";
				blips.Add(blip);
				kit.Enemies.Add(target);
			}
			if (tbPlace.Vehicles.Length > 0)
			{
				kit.Car(tbPlace.Vehicles[0].Model, tbPlace.Vehicles[0].Pos, tbPlace.Vehicles[0].Heading, persistent: true);
			}
			Goal(tbPlace.Peds[0].Pos, "Цель", BlipColor.Red);
			stage = 3;
			return 0;
		}
		default:
			Obj("BB_IN_OBJ_030", "Уничтожьте цель.");
			if (target == null || !target.Exists())
			{
				return -1;
			}
			if (target.IsDead)
			{
				return 1;
			}
			if (me.Position.DistanceTo(target.Position) < 60f && stage == 3)
			{
				stage = 4;
				target.Task.FleeFrom(me);
			}
			return 0;
		}
	}

	private int Diamonds(Ped me)
	{
		switch (stage)
		{
		case 0:
			Goal(TruckSpot, "Vangelico");
			stage = 1;
			return 0;
		case 1:
			Obj("JSG_OBJ_GOTO", "Езжайте к Vangelico.");
			if (me.Position.DistanceTo(TruckSpot) > 40f)
			{
				return 0;
			}
			Goal(Alarm, L("JSG_BLIP_AL", "Сигнализация"), BlipColor.Green);
			McMissionKit.Lester("Paige", L("JSG_H_ACCESS2", "Возьми дрон в Nerve Center и отключи сигнализацию в Vangelico."));
			stage = 2;
			return 0;
		case 2:
			Obj("JSG_OBJ_DSBL", "Отключите сигнализацию в Vangelico.");
			if (TerrorbyteDrone.LastShockAt > 0 && Game.GameTime - TerrorbyteDrone.LastShockAt < 1000 && TerrorbyteDrone.LastShock.DistanceTo(Alarm) < 4f)
			{
				TbPed tbPed = new TbPed();
				tbPed.Model = "S_M_M_HighSec_01";
				tbPed.Pos = new Vector3(-626.722f, -238.376f, 37.057f);
				tbPed.Heading = 0f;
				tbPed.Weapon = "WEAPON_PISTOL";
				TbPed p = tbPed;
				target = Spawn(p, hostile: true);
				if (target != null)
				{
					Blip blip = target.AddBlip();
					blip.Color = BlipColor.Red;
					blip.Name = L("JSG_OBJ_GUARD", "Охранник");
					blips.Add(blip);
				}
				stage = 3;
			}
			return 0;
		case 3:
		{
			Obj("JSG_OBJ_ELIM", "Уничтожьте охранника с алмазами.");
			if (target != null && target.Exists() && !target.IsDead)
			{
				return 0;
			}
			Model model = new Model("ch_prop_vault_dimaondbox_01a");
			if (!model.IsInCdImage)
			{
				model = new Model("prop_box_wood02a");
			}
			if (model.Request(2000))
			{
				item = World.CreateProp(model, ((target != null && target.Exists()) ? target.Position : Vangelico) + new Vector3(0f, 0f, 0.3f), dynamic: true, placeOnGround: true);
				model.MarkAsNoLongerNeeded();
			}
			stage = 4;
			return 0;
		}
		case 4:
			Obj("JSG_OBJ_RCVR", "Заберите алмазы.");
			if (item == null || !item.Exists() || me.Position.DistanceTo(item.Position) < 2f)
			{
				if (item != null && item.Exists())
				{
					item.Delete();
				}
				item = null;
				Game.Player.WantedLevel = Math.Max(Game.Player.WantedLevel, 2);
				stage = 5;
			}
			return 0;
		default:
			Obj("JSG_OBJ_DEL", "Доставьте алмазы на точку.");
			return Deliver(me, DiamondDrop, needVehicle: false);
		}
	}

	private void End(PlayerState state, bool ok, Action save, string why)
	{
		int num = job;
		if (ok)
		{
			GssiLedger.Income("nightclub", Reward[num], "Задание Терробайт");
			state.Bank = Game.Player.Money;
			BigMessage.ShowMessage(L("MBBJ_BMS_PASS", "ЗАДАНИЕ ВЫПОЛНЕНО"), "$" + Reward[num].ToString("N0"), 5000);
			try
			{
				save();
			}
			catch
			{
			}
		}
		else
		{
			Notification.PostTicker("~r~Задание клиента провалено~s~" + ((why != null) ? (": " + why) : ""), isImportant: true);
		}
		GssiLog.Write("terrorbyte job " + num + (ok ? " passed" : " failed"));
		Cleanup();
		readyAt = Game.GameTime + 300000;
	}

	internal void Cleanup()
	{
		ClearBlips();
		if (item != null && item.Exists())
		{
			item.Delete();
		}
		if (loot != null && loot.Exists())
		{
			if (loot.AttachedBlip != null)
			{
				loot.AttachedBlip.Delete();
			}
			loot.MarkAsNoLongerNeeded();
		}
		if (target != null && target.Exists())
		{
			if (target.AttachedBlip != null)
			{
				target.AttachedBlip.Delete();
			}
			target.MarkAsNoLongerNeeded();
		}
		item = null;
		loot = null;
		target = null;
		kit.Clear(deleteVehicles: true);
		job = -1;
	}
}
