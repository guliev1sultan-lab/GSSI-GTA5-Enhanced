using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Jobs;

public class SideJobs
{
	private const string FileName = "jobs.json";

	private JobsFile data = new JobsFile();

	public readonly List<SideJob> All = new List<SideJob>();

	public Func<bool> MenuOpen = () => false;

	private readonly Random rnd = new Random();

	public readonly OnlineTraffic Traffic;

	public readonly Density Density;

	public readonly SkinChanger Skins = new SkinChanger();

	private float nextBonus;

	private float lastArmor = -1f;

	private float nitro = 100f;

	private readonly List<Ped> girls = new List<Ped>();

	private static readonly string[] HookerModels = new string[3] { "s_f_y_hooker_01", "s_f_y_hooker_02", "s_f_y_hooker_03" };

	public SideJob ActiveJob => All.FirstOrDefault((SideJob j) => j.Active);

	public string Prompt { get; private set; }

	public int TrafficShare
	{
		get
		{
			return data.TrafficShare;
		}
		set
		{
			data.TrafficShare = value;
			Save();
		}
	}

	public int OnlineDrivenCount => data.OnlineDriven.Count;

	public HashSet<int> TrafficBlocked
	{
		get
		{
			if (data.TrafficBlocked == null)
			{
				data.TrafficBlocked = OnlineTraffic.DefaultBlocked().ToList();
			}
			return new HashSet<int>(data.TrafficBlocked);
		}
	}

	public int PedDensity
	{
		get
		{
			return Math.Min(500, data.PedDensity.GetValueOrDefault(100));
		}
		set
		{
			data.PedDensity = value;
			Save();
		}
	}

	public int TrafficDensity
	{
		get
		{
			return Math.Min(500, data.TrafficDensity.GetValueOrDefault(100));
		}
		set
		{
			data.TrafficDensity = value;
			Save();
		}
	}

	public string NitroText { get; private set; }

	public string RecruitPrompt { get; private set; }

	public SideJobs()
	{
		Traffic = new OnlineTraffic(this);
		Density = new Density(this);
		All.Add(new Vigilante(this));
		All.Add(new Paramedic(this));
		All.Add(new Firefighter(this));
		All.Add(new Taxi(this));
		All.Add(new Pimp(this));
		All.Add(new Trucker(this));
	}

	public void Load()
	{
		data = Storage.Load<JobsFile>("jobs.json") ?? new JobsFile();
		if (data.Enabled == null)
		{
			data.Enabled = new Dictionary<string, bool>();
		}
		if (data.Bonus == null)
		{
			data.Bonus = new Dictionary<string, bool>();
		}
		if (data.Best == null)
		{
			data.Best = new Dictionary<string, int>();
		}
		if (data.OnlineDriven == null)
		{
			data.OnlineDriven = new List<int>();
		}
		if (data.TrafficShare <= 0)
		{
			data.TrafficShare = 30;
		}
		Skins.Load();
	}

	public void Save()
	{
		Storage.Save("jobs.json", data);
	}

	public void Reset()
	{
		foreach (SideJob item in All)
		{
			if (item.Active)
			{
				item.ForceStop();
			}
		}
		ResetBonusEffects();
		Density.DropAll();
		Skins.Reset();
		data = new JobsFile();
		Storage.Delete("jobs.json");
	}

	public bool IsEnabled(string id)
	{
		bool value;
		return data.Enabled.TryGetValue(id, out value) && value;
	}

	public bool HasBonus(string id)
	{
		bool value;
		return data.Bonus.TryGetValue(id, out value) && value;
	}

	public int Best(string id)
	{
		if (!data.Best.TryGetValue(id, out var value))
		{
			return 0;
		}
		return value;
	}

	public void SetTrafficBlocked(int model, bool blocked)
	{
		HashSet<int> trafficBlocked = TrafficBlocked;
		if (blocked)
		{
			trafficBlocked.Add(model);
		}
		else
		{
			trafficBlocked.Remove(model);
		}
		data.TrafficBlocked = trafficBlocked.ToList();
		Save();
		Traffic.ListChanged();
	}

	public void ResetTrafficBlocked()
	{
		data.TrafficBlocked = null;
		Save();
		Traffic.ListChanged();
	}

	public void SetTrafficEnabled(bool on)
	{
		data.Enabled["onlinetraffic"] = on;
		Save();
	}

	public void OnlineCarDriven(int model)
	{
		if (!data.OnlineDriven.Contains(model))
		{
			data.OnlineDriven.Add(model);
			Stats.Max("onlinecars", data.OnlineDriven.Count);
			Save();
		}
	}

	public void SetEnabled(SideJob job, bool on)
	{
		data.Enabled[job.Id] = on;
		if (!on && job.Active)
		{
			job.ForceStop();
		}
		if (on && job.OwnVehicles != null)
		{
			SpawnOwnVehicle(job);
		}
		Save();
	}

	public void Progress(SideJob job, int value)
	{
		if (value > Best(job.Id))
		{
			data.Best[job.Id] = value;
		}
		Stats.Max("job." + job.Id, Best(job.Id));
		if (!HasBonus(job.Id) && Best(job.Id) >= job.BonusGoal && job.Id != "trucker")
		{
			data.Bonus[job.Id] = true;
			Toast.Show(Loc.T("job.bonus"), job.Title, new Col(242, 197, 17), Loc.T("job." + job.Id + ".bonus"));
		}
		Save();
	}

	public void AddCount(SideJob job)
	{
		data.Best[job.Id] = Best(job.Id) + 1;
		Progress(job, Best(job.Id));
	}

	public void UnlockAllBonuses()
	{
		foreach (SideJob item in All)
		{
			if (item.Id != "trucker")
			{
				data.Bonus[item.Id] = true;
			}
		}
		Save();
	}

	public void SpawnOwnVehicle(SideJob job)
	{
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return;
		}
		new OutputArgument();
		Vector3 vector = character.Position + character.ForwardVector * 8f;
		Vector3 vector2 = vector;
		OutputArgument outputArgument = new OutputArgument();
		OutputArgument outputArgument2 = new OutputArgument();
		float heading = character.Heading;
		if (Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, vector.X, vector.Y, vector.Z, outputArgument, outputArgument2, 1, 3f, 0f))
		{
			Vector3 result = outputArgument.GetResult<Vector3>();
			if (result.DistanceTo(character.Position) < 60f)
			{
				vector2 = result;
				heading = outputArgument2.GetResult<float>();
			}
		}
		Vehicle vehicle = null;
		foreach (string item in job.OwnVehicles.OrderBy((string _) => rnd.Next()))
		{
			Model m = new Model(item);
			if (Spawn.Known(m) && Spawn.Load(m, 2000))
			{
				vehicle = Spawn.Vehicle(m, vector2 + new Vector3(0f, 0f, 0.5f), heading);
				m.MarkAsNoLongerNeeded();
				if (vehicle != null && vehicle.Exists())
				{
					break;
				}
			}
		}
		if (!(vehicle == null))
		{
			Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, vehicle, 5f);
			if (job.Id == "pimp")
			{
				Function.Call(Hash.SET_VEHICLE_CUSTOM_PRIMARY_COLOUR, vehicle, 120, 30, 160);
			}
			vehicle.AddBlip();
			if (vehicle.AttachedBlip != null)
			{
				vehicle.AttachedBlip.Color = BlipColor.Blue;
				vehicle.AttachedBlip.Name = job.Title;
			}
			vehicle.MarkAsNoLongerNeeded();
			Toast.Show(job.Title, vehicle.DisplayName ?? "", new Col(80, 160, 255), Loc.T("job.ownvehicle"));
		}
	}

	public void TabPressed()
	{
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists() || MenuOpen())
		{
			return;
		}
		SideJob activeJob = ActiveJob;
		if (activeJob != null)
		{
			activeJob.Stop(Loc.T("job.stopped"), fail: false);
			return;
		}
		Vehicle v = character.CurrentVehicle;
		if (!(v == null) && v.Exists())
		{
			SideJob sideJob = All.FirstOrDefault((SideJob j) => IsEnabled(j.Id) && j.Eligible(v));
			if (sideJob != null && character.SeatIndex == VehicleSeat.Driver)
			{
				sideJob.Start();
			}
		}
	}

	public void Tick()
	{
		Prompt = null;
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return;
		}
		foreach (SideJob item in All)
		{
			item.Tick(character);
		}
		Traffic.Tick(character);
		Density.Tick(character);
		Skins.Tick();
		BonusEffects(character);
		if (ActiveJob != null)
		{
			return;
		}
		Vehicle v = character.CurrentVehicle;
		if (!(v == null) && v.Exists() && character.SeatIndex == VehicleSeat.Driver)
		{
			SideJob sideJob = All.FirstOrDefault((SideJob j) => IsEnabled(j.Id) && j.Eligible(v));
			if (sideJob != null)
			{
				Prompt = Loc.T("job.start") + ": " + sideJob.Title;
			}
		}
	}

	private void BonusEffects(Ped p)
	{
		RecruitPrompt = null;
		NitroText = null;
		if (GSSI.Ui.Ui.Time >= nextBonus)
		{
			nextBonus = GSSI.Ui.Ui.Time + 2f;
			if (HasBonus("vigilante"))
			{
				Function.Call(Hash.SET_PLAYER_MAX_ARMOUR, Game.Player, 150);
			}
			if (HasBonus("paramedic") && p.MaxHealth < 250)
			{
				Function.Call(Hash.SET_PED_MAX_HEALTH, p, 250);
			}
			if (HasBonus("firefighter"))
			{
				Function.Call(Hash.SET_ENTITY_PROOFS, p, false, true, false, false, false, false, false, false);
			}
		}
		if (HasBonus("vigilante"))
		{
			float num = p.Armor;
			if (lastArmor >= 0f && num > lastArmor + 4f)
			{
				p.Armor = (int)Math.Min(150f, lastArmor + (num - lastArmor) * 1.5f);
				num = p.Armor;
			}
			lastArmor = num;
		}
		if (HasBonus("taxi") && p.CurrentVehicle != null && All.OfType<Taxi>().First().Eligible(p.CurrentVehicle) && p.SeatIndex == VehicleSeat.Driver)
		{
			Vehicle currentVehicle = p.CurrentVehicle;
			if (Game.IsKeyPressed(Keys.ShiftKey) && nitro > 0f)
			{
				Function.Call(Hash.SET_VEHICLE_CHEAT_POWER_INCREASE, currentVehicle, 3f);
				Function.Call(Hash.APPLY_FORCE_TO_ENTITY_CENTER_OF_MASS, currentVehicle, 1, 0f, 0.35f, 0f, false, true, true, false);
				nitro = Math.Max(0f, nitro - 30f * GSSI.Ui.Ui.LastDt);
			}
			else
			{
				nitro = Math.Min(100f, nitro + 8f * GSSI.Ui.Ui.LastDt);
			}
			NitroText = string.Format("{0}: {1:0}%   (Shift)", Loc.T("job.nitro"), nitro);
		}
		girls.RemoveAll((Ped g) => !g.Exists() || g.IsDead);
		if (!HasBonus("pimp") || !Game.Player.IsAiming || girls.Count >= 2)
		{
			return;
		}
		Entity targetedEntity = Game.Player.TargetedEntity;
		Ped t = targetedEntity as Ped;
		if ((object)t == null || !t.Exists() || t.IsDead || girls.Contains(t) || !HookerModels.Any((string m) => StringHash.AtStringHash(m) == (uint)t.Model.Hash))
		{
			return;
		}
		RecruitPrompt = Loc.T("job.pimp.recruit");
		if (Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, 51))
		{
			Function.Call(Hash.CLEAR_PED_TASKS, t);
			t.IsPersistent = true;
			p.PedGroup.Add(t, leader: false);
			t.NeverLeavesGroup = true;
			t.Weapons.Give(WeaponHash.Pistol, 120, equipNow: false, isAmmoLoaded: true);
			t.AddBlip();
			if (t.AttachedBlip != null)
			{
				t.AttachedBlip.Color = BlipColor.Pink;
				t.AttachedBlip.Scale = 0.7f;
			}
			girls.Add(t);
			Wallet.Money += 1000;
			Toast.Show(Loc.T("job.pimp"), "+$1,000", new Col(230, 90, 200), Loc.T("job.pimp.joined"));
		}
	}

	private void ResetBonusEffects()
	{
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return;
		}
		Function.Call(Hash.SET_PLAYER_MAX_ARMOUR, Game.Player, 100);
		if (character.MaxHealth > 200)
		{
			Function.Call(Hash.SET_PED_MAX_HEALTH, character, 200);
			if (character.Health > 200)
			{
				character.Health = 200;
			}
		}
		if (HasBonus("firefighter"))
		{
			Function.Call(Hash.SET_ENTITY_PROOFS, character, false, false, false, false, false, false, false, false);
		}
		foreach (Ped girl in girls)
		{
			if (girl.Exists())
			{
				if (character.PedGroup.Contains(girl))
				{
					character.PedGroup.Remove(girl);
				}
				girl.AttachedBlip?.Delete();
				girl.MarkAsNoLongerNeeded();
			}
		}
		girls.Clear();
	}

	public void Shutdown()
	{
		foreach (SideJob item in All)
		{
			if (item.Active)
			{
				item.ForceStop();
			}
		}
		Density.DropAll();
		Traffic.DropAll();
		Skins.Shutdown();
		Save();
	}

	public void Draw()
	{
		Skins.DrawHud();
		SideJob activeJob = ActiveJob;
		if (activeJob != null && !Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE))
		{
			float num = Gfx.VW - 380f - 40f;
			float num2 = ((activeJob.Detail != null) ? 128f : 100f);
			float num3 = 780f - num2;
			Gfx.Rect(num, num3, 380f, num2, Theme.Panel);
			Gfx.Rect(num, num3, 3f, num2, new Col(80, 160, 255));
			Gfx.Text((activeJob.Id == "taxi" || activeJob.Id == "trucker") ? activeJob.Title : string.Format("{0}  -  {1} {2}", activeJob.Title, Loc.T("job.level"), activeJob.Level), num + 16f, num3 + 10f, 0.3f, new Col(80, 160, 255));
			if (activeJob.EndsAt > 0f)
			{
				int num4 = (int)Math.Max(0f, activeJob.EndsAt - GSSI.Ui.Ui.Time);
				Gfx.Text($"{num4 / 60}:{num4 % 60:00}", num + 380f - 16f, num3 + 8f, 0.4f, (num4 < 15) ? Theme.Accent : Theme.Text, Align.Right);
			}
			Gfx.Text(Gfx.Fit(activeJob.Objective, 348f, 0.3f), num + 16f, num3 + 40f, 0.3f, Theme.Text);
			if (activeJob.Detail != null)
			{
				Gfx.Text(Gfx.Fit(activeJob.Detail, 348f, 0.26f), num + 16f, num3 + 70f, 0.26f, Theme.Muted);
			}
			Gfx.Text(string.Format("{0}: ${1:N0}", Loc.T("job.earned"), activeJob.Earned), num + 16f, num3 + num2 - 30f, 0.26f, new Col(110, 210, 120));
		}
	}
}
