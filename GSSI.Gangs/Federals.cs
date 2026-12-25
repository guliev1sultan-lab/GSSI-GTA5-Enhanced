using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Gangs;

public class Federals
{
	private class Assault
	{
		public int District;

		public bool Retake;

		public float EndsAt;

		public int Pool;

		public bool Engaged;

		public float AwaySince = -1f;

		public Squad Wave;

		public int Blip;
	}

	public const string Id = "feds";

	public static readonly Gang Gang = new Gang
	{
		Id = "feds",
		Name = "FIB / NOOSE",
		Color = 1713216,
		Skins = new List<string> { "s_m_y_swat_01", "s_m_m_fibsec_01", "s_m_m_ciasec_01" },
		Vehicles = new List<string> { "fbi", "fbi2", "riot", "police4" }
	};

	private static readonly WeaponHash[] Guns = new WeaponHash[5]
	{
		WeaponHash.CarbineRifle,
		WeaponHash.SpecialCarbine,
		WeaponHash.AssaultSMG,
		WeaponHash.PumpShotgun,
		WeaponHash.CombatMG
	};

	private readonly GangWar gw;

	private readonly Random rnd = new Random();

	private Assault cur;

	private readonly List<int> areaBlips = new List<int>();

	private bool blipRed;

	private float nextFlash;

	private Settings S => gw.S;

	private Territory Map => gw.Map;

	public bool Active
	{
		get
		{
			if (gw.Politics.D.FinaleShown)
			{
				return !string.IsNullOrEmpty(S.MyGangId);
			}
			return false;
		}
	}

	public bool ForceWanted
	{
		get
		{
			if (cur != null)
			{
				return cur.Engaged;
			}
			return false;
		}
	}

	public int DefendingDistrict
	{
		get
		{
			if (cur == null || cur.Retake)
			{
				return 0;
			}
			return cur.District;
		}
	}

	public string Objective { get; private set; }

	public Col FlashColour
	{
		get
		{
			if (!blipRed)
			{
				return new Col(32, 80, 224, 150);
			}
			return new Col(216, 32, 32, 150);
		}
	}

	public static void Arm(Ped ped, Random rnd)
	{
		ped.Weapons.Give(Guns[rnd.Next(Guns.Length)], 500, equipNow: true, isAmmoLoaded: true);
		ped.Weapons.Give(WeaponHash.CombatPistol, 120, equipNow: false, isAmmoLoaded: false);
		ped.Armor = 100;
		ped.Accuracy = rnd.Next(35, 60);
	}

	public Federals(GangWar gw)
	{
		this.gw = gw;
	}

	public bool IsFed(int district)
	{
		return S.FedDistricts.Contains(district);
	}

	public void Tick(Ped player, Zone zone)
	{
		Objective = null;
		if (!Active)
		{
			if (cur != null)
			{
				End();
			}
			HideBlips();
			return;
		}
		FlashBlips();
		if (player == null || !player.Exists())
		{
			return;
		}
		if (!S.FedIntroShown)
		{
			S.FedIntroShown = true;
			gw.SaveSettings();
			Toast.Show(Loc.T("fed.intro"), Loc.T("fed.intro.body"), new Col(60, 110, 240), Loc.T("fed.intro.note"));
		}
		if (S.NextFedRoll <= 0f)
		{
			S.NextFedRoll = S.PlayTime + (float)S.FedIntervalMinutes * 60f;
		}
		if (cur == null && S.PlayTime >= S.NextFedRoll)
		{
			S.NextFedRoll = S.PlayTime + (float)S.FedIntervalMinutes * 60f;
			if (rnd.Next(100) < S.FedChance)
			{
				StartAttack();
			}
		}
		if (cur == null)
		{
			WatchRetake(player, zone);
		}
		else if (cur.Retake)
		{
			TickRetake(player, zone);
		}
		else
		{
			TickDefence(player, zone);
		}
	}

	public bool StartAttack()
	{
		if (!Active || cur != null)
		{
			return false;
		}
		List<int> list = (from d in Map.DistrictsOf(S.MyGangId, S)
			where gw.Wars.WarIn(d) == null
			select d).ToList();
		if (list.Count == 0)
		{
			return false;
		}
		int num = list[rnd.Next(list.Count)];
		cur = new Assault
		{
			District = num,
			EndsAt = S.PlayTime + (float)S.FedDefendMinutes * 60f,
			Pool = Math.Max(3, Map.Fighters(num))
		};
		cur.Blip = Skull(num);
		Toast.Show(Loc.T("fed.attack"), Map.AreaName(num), Theme.Accent, string.Format("{0} {1} {2}", Loc.T("fed.attack.note"), S.FedDefendMinutes, Loc.T("set.min")));
		Gfx.Sound("Mission_Failed", "DLC_HEISTS_GENERAL_FRONTEND_SOUNDS");
		Log.Write($"Federals storm district {num} (fighters {cur.Pool}).");
		return true;
	}

	private void TickDefence(Ped player, Zone zone)
	{
		Assault assault = cur;
		if (Map.DistrictOwner(assault.District) != S.MyGangId)
		{
			End();
			return;
		}
		bool flag = (gw.Possession.Active && gw.Possession.District == assault.District) || (zone != null && zone.District == assault.District);
		float num = assault.EndsAt - S.PlayTime;
		Objective = string.Format("{0} {1}: {2}   {3}: {4}", Loc.T("fed.defend"), Map.AreaName(assault.District), Clock(num), Loc.T("fed.fighters"), assault.Pool);
		if (flag)
		{
			assault.Engaged = true;
			FiveStars();
			KeepWave(assault, player);
			if (player.IsDead)
			{
				Lose();
				return;
			}
		}
		if (!(num > 0f))
		{
			if (assault.Engaged)
			{
				Win();
			}
			else
			{
				Lose();
			}
		}
	}

	public bool OnBodyLost()
	{
		if (cur == null || cur.Retake)
		{
			return false;
		}
		cur.Pool = Math.Max(0, cur.Pool - 1);
		if (cur.Pool > 0)
		{
			return true;
		}
		Lose();
		return false;
	}

	private void Win()
	{
		int district = cur.District;
		End();
		Stats.Add("fedsrepelled", 1L);
		Gang gang = S.Find(S.MyGangId);
		Toast.Show(Loc.T("fed.won"), Map.AreaName(district), Col.Rgb(gang?.Color ?? 16777215), Loc.T("fed.won.note"));
		Gfx.Sound("Mission_Pass_Notify", "DLC_HEISTS_GENERAL_FRONTEND_SOUNDS");
		Log.Write($"Federals repelled in district {district}.");
	}

	private void Lose()
	{
		int district = cur.District;
		End();
		if (gw.Possession.Active && gw.Possession.District == district)
		{
			gw.Possession.Return(lost: false);
		}
		gw.Ai.ReleaseDistrict(district);
		Map.SetDistrictOwner(district, "");
		Map.AdjustResources(district, -Map.Resources(district), save: false);
		if (!S.FedDistricts.Contains(district))
		{
			S.FedDistricts.Add(district);
		}
		gw.SaveSettings();
		gw.OnTerritoryChanged();
		ShowBlips();
		Stats.Add("fedlost", 1L);
		Toast.Show(Loc.T("fed.lost"), Map.AreaName(district), Theme.Accent, Loc.T("fed.lost.note"));
		Log.Write($"Federals took district {district}.");
	}

	private void WatchRetake(Ped player, Zone zone)
	{
		if (zone != null && IsFed(zone.District) && !gw.Possession.Active)
		{
			int num = gw.Ai.CompanionsNear(player);
			if (num < 2)
			{
				Objective = string.Format("{0}: {1} {2}/2", Loc.T("fed.zone"), Loc.T("fed.zone.need"), num);
				return;
			}
			cur = new Assault
			{
				District = zone.District,
				Retake = true,
				EndsAt = S.PlayTime + (float)S.FedRetakeMinutes * 60f
			};
			cur.Blip = Skull(zone.District);
			Toast.Show(Loc.T("fed.retake"), Map.AreaName(zone.District), Theme.Accent, string.Format("{0} {1} {2}", Loc.T("fed.retake.note"), S.FedRetakeMinutes, Loc.T("set.min")));
			Log.Write($"Retake of federal district {zone.District} started.");
		}
	}

	private void TickRetake(Ped player, Zone zone)
	{
		Assault assault = cur;
		if (player.IsDead)
		{
			FailRetake();
			return;
		}
		bool num = zone != null && zone.District == assault.District;
		float num2 = assault.EndsAt - S.PlayTime;
		if (!num)
		{
			if (assault.AwaySince < 0f)
			{
				assault.AwaySince = GSSI.Ui.Ui.Time;
			}
			float num3 = S.ReturnSeconds - (GSSI.Ui.Ui.Time - assault.AwaySince);
			Objective = string.Format("{0} {1} {2}", Loc.T("fed.back"), Math.Ceiling(Math.Max(0f, num3)), Loc.T("hud.sec"));
			if (num3 <= 0f)
			{
				FailRetake();
			}
			return;
		}
		assault.AwaySince = -1f;
		assault.Engaged = true;
		Objective = Loc.T("fed.retaking") + " " + Map.AreaName(assault.District) + ": " + Clock(num2);
		FiveStars();
		KeepWave(assault, player);
		if (!(num2 > 0f))
		{
			int district = assault.District;
			End();
			S.FedDistricts.Remove(district);
			Map.SetDistrictOwner(district, S.MyGangId);
			Map.AdjustResources(district, 30 - Map.Resources(district), save: false);
			gw.SaveSettings();
			gw.OnTerritoryChanged();
			ShowBlips();
			Stats.Add("fedretaken", 1L);
			Gang gang = S.Find(S.MyGangId);
			Toast.Show(Loc.T("fed.retaken"), Map.AreaName(district), Col.Rgb(gang?.Color ?? 16777215));
			Gfx.Sound("Mission_Pass_Notify", "DLC_HEISTS_GENERAL_FRONTEND_SOUNDS");
			Log.Write($"Federal district {district} retaken.");
		}
	}

	private void FailRetake()
	{
		int district = cur.District;
		End();
		Toast.Show(Loc.T("fed.retake.fail"), Map.AreaName(district), Theme.Accent);
		Log.Write($"Retake of district {district} failed.");
	}

	private void KeepWave(Assault a, Ped player)
	{
		if (a.Wave == null || !gw.Ai.IsSquadActive(a.Wave) || a.Wave.Wiped)
		{
			if (a.Wave != null)
			{
				gw.Ai.EndSquad(a.Wave);
			}
			int count = (Difficulty.IsHard ? 12 : (Difficulty.IsEasy ? 6 : 9));
			a.Wave = gw.Ai.StartSquad("feds", Map.DistrictZones(a.District), count, hostileToPlayer: true, S.MyGangId);
			gw.Ai.EngageDefenders(a.District);
		}
	}

	private static void FiveStars()
	{
		Game.MaxWantedLevel = 5;
		if (Function.Call<int>(Hash.GET_PLAYER_WANTED_LEVEL, Game.Player) < 5)
		{
			Function.Call(Hash.SET_PLAYER_WANTED_LEVEL, Game.Player, 5, false);
			Function.Call(Hash.SET_PLAYER_WANTED_LEVEL_NOW, Game.Player, false);
		}
	}

	private void End()
	{
		if (cur != null)
		{
			if (cur.Wave != null)
			{
				gw.Ai.EndSquad(cur.Wave);
			}
			if (cur.Blip != 0)
			{
				new Blip(cur.Blip).Delete();
			}
			bool engaged = cur.Engaged;
			cur = null;
			Objective = null;
			if (engaged)
			{
				Function.Call(Hash.SET_PLAYER_WANTED_LEVEL, Game.Player, 0, false);
				Function.Call(Hash.SET_PLAYER_WANTED_LEVEL_NOW, Game.Player, false);
			}
		}
	}

	private static string Clock(float seconds)
	{
		int num = Math.Max(0, (int)Math.Ceiling(seconds));
		return $"{num / 60}:{num % 60:00}";
	}

	private int Skull(int d)
	{
		Vector2 vector = Map.DistrictCenter(d);
		int num = BlipReg.Add(Function.Call<int>(Hash.ADD_BLIP_FOR_COORD, vector.X, vector.Y, 0f));
		Function.Call(Hash.SET_BLIP_SPRITE, num, 303);
		Function.Call(Hash.SET_BLIP_COLOUR, num, 3);
		Function.Call(Hash.SET_BLIP_FLASHES, num, true);
		Function.Call(Hash.SET_BLIP_AS_SHORT_RANGE, num, false);
		Function.Call(Hash.SET_BLIP_ROUTE, num, true);
		new Blip(num).Name = Loc.T("fed.blip");
		return num;
	}

	public void ShowBlips()
	{
		HideBlips();
		if (!S.GangWarEnabled)
		{
			return;
		}
		foreach (int fedDistrict in S.FedDistricts)
		{
			foreach (Zone item in Map.DistrictZones(fedDistrict))
			{
				float num = item.X2 - item.X1;
				float num2 = item.Y2 - item.Y1;
				int num3 = BlipReg.Add(Function.Call<int>(Hash.ADD_BLIP_FOR_AREA, item.X1 + num / 2f, item.Y1 + num2 / 2f, 0f, num, num2));
				Function.Call(Hash.SET_BLIP_ROTATION, num3, 0);
				Function.Call(Hash.SET_BLIP_ALPHA, num3, Math.Min(255, S.MapAlpha + 40));
				Function.Call(Hash.SET_BLIP_DISPLAY, num3, 3);
				Function.Call(Hash.SET_BLIP_AS_SHORT_RANGE, num3, true);
				Function.Call(Hash.SET_BLIP_HIDDEN_ON_LEGEND, num3, true);
				areaBlips.Add(num3);
			}
		}
		nextFlash = 0f;
	}

	public void HideBlips()
	{
		foreach (int areaBlip in areaBlips)
		{
			new Blip(areaBlip).Delete();
		}
		areaBlips.Clear();
	}

	private void FlashBlips()
	{
		if (areaBlips.Count == 0 && S.FedDistricts.Count > 0 && S.GangWarEnabled)
		{
			ShowBlips();
		}
		if (GSSI.Ui.Ui.Time < nextFlash)
		{
			return;
		}
		nextFlash = GSSI.Ui.Ui.Time + 0.5f;
		blipRed = !blipRed;
		int num = (blipRed ? (-668983041) : 542171391);
		foreach (int areaBlip in areaBlips)
		{
			Function.Call(Hash.SET_BLIP_COLOUR, areaBlip, num);
		}
	}

	public void Shutdown()
	{
		End();
		HideBlips();
	}

	public void Reset()
	{
		Shutdown();
	}
}
