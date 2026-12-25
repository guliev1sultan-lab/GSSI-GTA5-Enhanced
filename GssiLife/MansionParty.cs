using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class MansionParty
{
	private static readonly string[] Rooms = new string[11]
	{
		"Mansion_Lobby", "Mansion_Kitchen", "Mansion_Gallery", "Mansion_Arcade", "Mansion_Trophy_Room", "Mansion_Exterior_Central", "Mansion_Exterior_Pool_Bar", "Mansion_Exterior_Terrace", "Basement_Club_01", "Basement_Club_02", "Basement_Lobby_02"
	};

	private static readonly int[] LocSuffix = new int[3] { 1, 3, 2 };

	internal static readonly string[] Stations = new string[3] { "RADIO_07_DANCE_01", "RADIO_03_HIPHOP_NEW", "RADIO_02_POP" };

	internal static readonly string[] StationNames = new string[3] { "Танцевальная", "Хип-хоп", "Поп" };

	private static readonly string[] Models = new string[8] { "a_f_y_bevhills_04", "a_f_y_genhot_01", "a_f_y_scdressy_01", "a_f_y_bevhills_01", "a_m_y_bevhills_02", "a_m_y_vinewood_01", "a_m_y_hipster_01", "a_m_y_business_02" };

	private static readonly string[] Scenarios = new string[4] { "WORLD_HUMAN_PARTYING", "WORLD_HUMAN_DRINKING", "WORLD_HUMAN_PARTYING", "WORLD_HUMAN_HANG_OUT_STREET" };

	private const int GuestCount = 14;

	private readonly List<Ped> guests = new List<Ped>();

	private readonly Random rng = new Random();

	private int site = -1;

	private int station;

	internal bool Active => site >= 0;

	internal int Site => site;

	private static string Emitter(int loc, string room)
	{
		return "SE_DLC25-2_" + room + "_loc_" + LocSuffix[loc];
	}

	internal bool Start(MansionWorld owner, int loc, int stationIndex)
	{
		if (site >= 0)
		{
			Stop(owner, quiet: true);
		}
		MansionCatalog.Site s = MansionCatalog.Sites[loc];
		Ped me = Game.Player.Character;
		if (me.Position.DistanceTo(s.Probe) > 90f)
		{
			Notification.PostTicker("Вечеринку можно устроить, только когда вы в особняке.", isImportant: true);
			return false;
		}
		site = loc;
		station = Math.Max(0, Math.Min(Stations.Length - 1, stationIndex));
		Music(true);
		owner.Say("XM25_THROW_PARTY");
		Vector3[] anchors = new Vector3[5] { s.Bar, s.Probe, s.Panels[3], s.Panels[4], s.Panels[0] };
		int made = 0;
		for (int i = 0; i < GuestCount; i++)
		{
			Vector3 a = anchors[i % anchors.Length];
			Vector3 at = Spot(a);
			Model model = new Model(Models[rng.Next(Models.Length)]);
			if (!model.IsInCdImage || !model.Request(3000))
			{
				continue;
			}
			Ped p = World.CreatePed(model, at, (float)rng.Next(360));
			model.MarkAsNoLongerNeeded();
			if (p == null)
			{
				continue;
			}
			p.IsPersistent = true;
			p.BlockPermanentEvents = true;
			p.RelationshipGroup = me.RelationshipGroup;
			Function.Call(Hash.SET_PED_CAN_BE_TARGETTED, p, false);
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, p, Scenarios[rng.Next(Scenarios.Length)], 0, true);
			guests.Add(p);
			made++;
		}
		Script.Wait(800);
		owner.Say("XM25_GUEST_AT_DOOR");
		GssiLog.Write("mansion party: start site " + loc + ", guests " + made + ", station " + Stations[station]);
		Notification.PostTicker("~b~AI-консьерж~s~: вечеринка началась — " + made + " гостей, музыка: " + StationNames[station] + ".", isImportant: true);
		return true;
	}

	private Vector3 Spot(Vector3 a)
	{
		for (int k = 0; k < 4; k++)
		{
			double ang = rng.NextDouble() * Math.PI * 2.0;
			float r = 1.5f + (float)rng.NextDouble() * 2.5f;
			Vector3 p = a + new Vector3((float)Math.Cos(ang) * r, (float)Math.Sin(ang) * r, 0.5f);
			OutputArgument outPos = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_SAFE_COORD_FOR_PED, p.X, p.Y, p.Z, true, outPos, 0))
			{
				Vector3 safe = outPos.GetResult<Vector3>();
				if (safe.DistanceTo(a) < 6f && Math.Abs(safe.Z - a.Z) < 1.2f)
				{
					return safe;
				}
			}
		}
		return a + new Vector3((float)(rng.NextDouble() - 0.5), (float)(rng.NextDouble() - 0.5), 0.5f);
	}

	private void Music(bool on)
	{
		if (site < 0)
		{
			return;
		}
		foreach (string room in Rooms)
		{
			string e = Emitter(site, room);
			if (on)
			{
				Function.Call(Hash.SET_EMITTER_RADIO_STATION, e, Stations[station]);
			}
			Function.Call(Hash.SET_STATIC_EMITTER_ENABLED, e, on);
		}
	}

	internal void NextStation(MansionWorld owner)
	{
		if (site < 0)
		{
			return;
		}
		station = (station + 1) % Stations.Length;
		Music(true);
		Notification.PostTicker("Музыка: " + StationNames[station], isImportant: false);
	}

	internal void Stop(MansionWorld owner, bool quiet = false)
	{
		if (site < 0)
		{
			return;
		}
		Music(false);
		foreach (Ped p in guests)
		{
			if (p != null && p.Exists())
			{
				p.Delete();
			}
		}
		guests.Clear();
		GssiLog.Write("mansion party: stop site " + site);
		site = -1;
		if (!quiet)
		{
			owner.Say("XM25_CLEAN_PARTY");
			Notification.PostTicker("~b~AI-консьерж~s~: вечеринка окончена, гости разъехались.", isImportant: true);
		}
	}

	internal void Tick(MansionWorld owner)
	{
		if (site < 0)
		{
			return;
		}
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists() || me.IsDead || me.Position.DistanceTo(MansionCatalog.Sites[site].Probe) > 250f)
		{
			Stop(owner, quiet: true);
		}
	}
}
