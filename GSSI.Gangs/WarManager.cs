using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Gangs;

public class WarManager
{
	private const int SkullSprite = 303;

	private const float SettingsSaveEvery = 30f;

	private readonly GangWar gw;

	private readonly Random rnd = new Random();

	private readonly Dictionary<WarState, int> skulls = new Dictionary<WarState, int>();

	private readonly Dictionary<WarState, Squad> raids = new Dictionary<WarState, Squad>();

	private readonly HashSet<WarState> intervened = new HashSet<WarState>();

	private Dictionary<string, int> lastCounts = new Dictionary<string, int>();

	private float nextSave;

	private float nextRespawnCheck;

	private Settings S => gw.S;

	private Territory Map => gw.Map;

	private List<WarState> Wars => Map.Wars;

	public WarState Engaged { get; private set; }

	public WarManager(GangWar gw)
	{
		this.gw = gw;
	}

	public WarState WarIn(int district)
	{
		return Wars.FirstOrDefault((WarState w) => w.District == district);
	}

	public Squad RaidOf(WarState w)
	{
		if (w == null || !raids.TryGetValue(w, out var value))
		{
			return null;
		}
		return value;
	}

	public void OnLoaded()
	{
		lastCounts = S.Gangs.ToDictionary((Gang g) => g.Id, (Gang g) => Map.AllDistrictsOf(g.Id).Count);
		if (S.NextWarRoll <= 0f)
		{
			S.NextWarRoll = S.PlayTime + S.WarIntervalMinutes * 60f;
		}
		RefreshSkulls();
	}

	public void Tick(float dt, Ped player, Zone zone)
	{
		S.PlayTime += dt;
		if (S.PlayTime >= nextSave)
		{
			nextSave = S.PlayTime + 30f;
			gw.SaveSettings();
		}
		if (S.PlayTime >= S.NextWarRoll && !gw.Endgame)
		{
			S.NextWarRoll = S.PlayTime + S.WarIntervalMinutes * 60f;
			if (rnd.NextDouble() < (double)(S.WarChance * Difficulty.WarChance))
			{
				StartPoliticalWar();
			}
		}
		float num = S.ExpansionIntervalMinutes * Difficulty.ExpansionInterval * 60f;
		if (S.NextExpansionRoll <= 0f)
		{
			S.NextExpansionRoll = S.PlayTime + num;
		}
		if (S.PlayTime >= S.NextExpansionRoll && !gw.Endgame)
		{
			S.NextExpansionRoll = S.PlayTime + num;
			if (rnd.NextDouble() < (double)(S.ExpansionChance * Difficulty.ExpansionChance))
			{
				Expand();
			}
		}
		if (S.PlayTime >= nextRespawnCheck && !gw.Endgame)
		{
			nextRespawnCheck = S.PlayTime + 30f;
			Respawns(player);
		}
		bool flag = player != null && player.Exists() && !player.IsDead;
		Engaged = null;
		foreach (WarState item in Wars.ToList())
		{
			if (Map.DistrictOwner(item.District) != item.Defender)
			{
				Finish(item, null, autonomous: false);
			}
			else if (flag && zone != null && zone.District == item.District)
			{
				Engaged = item;
				Fight(item, player);
			}
			else if (S.PlayTime >= item.EndsAt)
			{
				Finish(item, (rnd.NextDouble() < (double)AttackerOdds(item)) ? item.Attacker : item.Defender, autonomous: true);
			}
		}
	}

	private void Fight(WarState w, Ped player)
	{
		w.EndsAt = Math.Max(w.EndsAt, S.PlayTime + 30f);
		string myGangId = S.MyGangId;
		if (!raids.TryGetValue(w, out var value) || !gw.Ai.IsSquadActive(value))
		{
			int num = Difficulty.RaidCount(rnd);
			int num2 = Map.DistrictsOf(w.Attacker, S).Sum((int d) => Map.Fighters(d));
			if (num2 > 0)
			{
				num = Math.Min(num, num2);
			}
			if (gw.SpecOps.IsSpec(w))
			{
				num = Math.Max(6, gw.SpecOps.Size);
			}
			bool hostileToPlayer = !string.IsNullOrEmpty(myGangId) && w.Defender == myGangId;
			value = gw.Ai.StartSquad(w.Attacker, Map.DistrictZones(w.District), num, hostileToPlayer, w.Defender);
			raids[w] = value;
			gw.Ai.EngageDefenders(w.District);
			if (w.Attacker == myGangId)
			{
				gw.Ai.MakeHostile(w.District);
			}
		}
		Session session = gw.Ai.SessionFor(w.District);
		if (session == null)
		{
			return;
		}
		int num3 = value.Alive + value.ToSpawn;
		int num4 = session.Alive + session.Pending.Count;
		if ((session.Alert == Alert.Hostile && w.Defender != myGangId) || (value.HostileToPlayer && w.Attacker != myGangId))
		{
			intervened.Add(w);
		}
		bool flag = intervened.Contains(w) && !string.IsNullOrEmpty(myGangId) && w.Attacker != myGangId && w.Defender != myGangId;
		if (num3 == 0 && num4 == 0)
		{
			Finish(w, flag ? myGangId : w.Defender, autonomous: false);
		}
		else if (num3 == 0)
		{
			if (!flag || session.Alert != Alert.Hostile)
			{
				Finish(w, w.Defender, autonomous: false);
			}
		}
		else if (num4 == 0 && session.Members.Count > 0 && (!flag || !value.HostileToPlayer))
		{
			Finish(w, w.Attacker, autonomous: false);
		}
	}

	public float AttackerOdds(WarState w)
	{
		List<int> list = Map.DistrictsOf(w.Attacker, S);
		float num = ((list.Count == 0) ? 0f : ((float)((IEnumerable<int>)list).Average((Func<int, int>)Map.Resources)));
		float num2 = Map.Resources(w.District);
		float num3 = ((num + num2 <= 0f) ? 0.5f : (num / (num + num2)));
		return Math.Max(0.1f, Math.Min(0.95f, num3 + gw.Politics.OddsShift(w) + gw.SpecOps.OddsBonus(w)));
	}

	public void OnPlayerDied()
	{
		WarState engaged = Engaged;
		string myGangId = S.MyGangId;
		if (engaged != null && !string.IsNullOrEmpty(myGangId))
		{
			if (engaged.Defender == myGangId)
			{
				Finish(engaged, engaged.Attacker, autonomous: false);
			}
			else if (engaged.Attacker == myGangId)
			{
				Finish(engaged, engaged.Defender, autonomous: false);
			}
		}
	}

	public void Forfeit(int district)
	{
		WarState warState = WarIn(district);
		string myGangId = S.MyGangId;
		if (warState != null && !string.IsNullOrEmpty(myGangId))
		{
			if (warState.Defender == myGangId)
			{
				Finish(warState, warState.Attacker, autonomous: false);
			}
			else if (warState.Attacker == myGangId)
			{
				Finish(warState, warState.Defender, autonomous: false);
			}
		}
	}

	public void Cancel(int district)
	{
		WarState warState = WarIn(district);
		if (warState != null)
		{
			Finish(warState, null, autonomous: false);
		}
	}

	public bool Expand()
	{
		foreach (Gang item in (from g in S.Gangs
			where g.Id != S.MyGangId && !g.Eliminated && Map.TotalResources(g.Id, S) >= S.NeutralCost
			orderby rnd.NextDouble() * (double)gw.Politics.ExpansionWeight(g.Id) descending
			select g).ToList())
		{
			List<int> list = (from d in Map.DistrictsOf(item.Id, S).SelectMany(Map.Neighbours).Distinct()
				where Map.DistrictOwner(d) == "" && Map.DistrictActive(d, S) && WarIn(d) == null
				select d).ToList();
			if (list.Count != 0)
			{
				int num = list[rnd.Next(list.Count)];
				if (StateTerritory.Enabled)
				{

					if (StateTerritory.AiBegin(gw, item, num))
					{
						return true;
					}
					continue;
				}
				if (Map.SpendResources(item.Id, S.NeutralCost, S))
				{
					Map.SetDistrictOwner(num, item.Id);
					Map.AdjustResources(num, S.NeutralCost - Map.Resources(num));
					gw.OnTerritoryChanged();
					Toast.Show(Loc.T("exp.taken"), item.Name, Col.Rgb(item.Color), Map.AreaName(num));
					Log.Write($"Expansion: {item.Id} took neutral district {num} for {S.NeutralCost}.");
					return true;
				}
			}
		}
		return false;
	}

	private bool StartPoliticalWar()
	{
		HashSet<string> busy = new HashSet<string>(Wars.Select((WarState w) => w.Attacker));
		List<(string, string, float)> list = new List<(string, string, float)>();
		foreach (Gang a in S.Gangs.Where((Gang g) => !g.Eliminated && !busy.Contains(g.Id) && g.Id != S.MyGangId))
		{
			if (Map.TotalResources(a.Id, S) < S.AttackCost || Map.DistrictsOf(a.Id, S).Count == 0)
			{
				continue;
			}
			foreach (Gang item in S.Gangs.Where((Gang g) => g != a && !g.Eliminated && Map.DistrictsOf(g.Id, S).Count > 0))
			{
				float num = gw.Politics.WarWeight(a.Id, item.Id);
				if (num > 0f)
				{
					list.Add((a.Id, item.Id, gw.Politics.Borders(a.Id, item.Id) ? num : (num * 0.2f)));
				}
			}
		}
		float num2 = list.Sum<(string, string, float)>(((string a, string d, float w) p) => p.w);
		if (num2 <= 0f)
		{
			return false;
		}
		double num3 = rnd.NextDouble() * (double)num2;
		foreach (var item2 in list)
		{
			num3 -= (double)item2.Item3;
			if (num3 <= 0.0)
			{
				return StartWar(item2.Item1, item2.Item2);
			}
		}
		return false;
	}

	public WarState StartWarOn(string attacker, int district, float minutes)
	{
		if (WarIn(district) != null) return null;
		string def = Map.DistrictOwner(district);
		if (def == "" || def == attacker) return null;
		WarState w = new WarState { Attacker = attacker, Defender = def, District = district, EndsAt = S.PlayTime + minutes * 60f };
		Wars.Add(w);
		Map.Save();
		gw.OnTerritoryChanged();
		RefreshSkulls();
		AnnounceStart(w);
		gw.Politics.OnWarStarted(w);
		Log.Write($"War (spec ops): {attacker} attacks {def} in district {district}.");
		return w;
	}

	public bool StartWar(string attacker, string defender)
	{
		HashSet<string> busy = new HashSet<string>(Wars.Select((WarState w) => w.Attacker));
		HashSet<int> contested = new HashSet<int>(Wars.Select((WarState w) => w.District));
		foreach (Gang a in (from g in S.Gangs
			where !g.Eliminated && !busy.Contains(g.Id) && g.Id != defender && (attacker == null || g.Id == attacker) && Map.DistrictsOf(g.Id, S).Count > 0
			select g into _
			orderby rnd.Next()
			select _).ToList())
		{
			if (Map.TotalResources(a.Id, S) < S.AttackCost)
			{
				continue;
			}
			List<int> list = Map.DistrictsOf(a.Id, S);
			List<int> list2 = (from d in list.SelectMany(Map.Neighbours).Distinct()
				where Map.DistrictActive(d, S) && !contested.Contains(d)
				select d).Where(delegate(int d)
			{
				string text2 = Map.DistrictOwner(d);
				return text2 != "" && text2 != a.Id && (defender == null || text2 == defender) && !gw.Politics.AtPeace(a.Id, text2);
			}).ToList();
			if (list2.Count == 0)
			{
				Vector2 home = Map.DistrictCenter(list[0]);
				list2 = (from d in Map.DistrictIds.Where((int d) => Map.DistrictActive(d, S) && !contested.Contains(d) && Territory.SameRegion(d, list[0])).Where(delegate(int d)
					{
						string text = Map.DistrictOwner(d);
						return text != "" && text != a.Id && (defender == null || text == defender) && !gw.Politics.AtPeace(a.Id, text);
					})
					orderby Map.DistrictCenter(d).DistanceTo(home)
					select d).Take(1).ToList();
			}
			if (list2.Count != 0)
			{
				int num = list2[rnd.Next(list2.Count)];
				Map.SpendResources(a.Id, S.AttackCost, S);
				WarState warState = new WarState
				{
					Attacker = a.Id,
					Defender = Map.DistrictOwner(num),
					District = num,
					EndsAt = S.PlayTime + S.WarMinutes * 60f
				};
				Wars.Add(warState);
				Map.Save();
				gw.OnTerritoryChanged();
				RefreshSkulls();
				AnnounceStart(warState);
				gw.Politics.OnWarStarted(warState);
				Log.Write($"War: {warState.Attacker} attacks {warState.Defender} in district {warState.District}.");
				return true;
			}
		}
		return false;
	}

	private void Finish(WarState w, string winner, bool autonomous)
	{
		Wars.Remove(w);
		gw.Streaks.EndFight(w.District);
		if (raids.TryGetValue(w, out var value))
		{
			gw.Ai.EndSquad(value);
			raids.Remove(w);
		}
		intervened.Remove(w);
		if (skulls.TryGetValue(w, out var value2))
		{
			new Blip(value2).Delete();
			skulls.Remove(w);
		}
		if (winner != null && winner != Map.DistrictOwner(w.District))
		{
			gw.Ai.ReleaseDistrict(w.District);
			Map.SetDistrictOwner(w.District, winner);
		}
		else
		{
			Map.Save();
		}
		if (winner != null)
		{
			AnnounceResult(w, winner, autonomous);
		}
		gw.Politics.OnWarFinished(w, winner);
		Log.Write(string.Format("War over in district {0}: winner {1}{2}.", w.District, winner ?? "none", autonomous ? " (coin flip)" : ""));
		gw.OnTerritoryChanged();
	}

	private void AnnounceStart(WarState w)
	{
		if (string.IsNullOrEmpty(S.MyGangId)) return;
		Gang gang = S.Find(w.Attacker);
		Gang gang2 = S.Find(w.Defender);
		if (gang != null && gang2 != null)
		{
			string myGangId = S.MyGangId;
			if (w.Defender == myGangId)
			{
				Toast.Show(Loc.T("war.onyou"), gang.Name, Col.Rgb(gang.Color), Loc.T("war.onyou.note"));
			}
			else if (w.Attacker == myGangId)
			{
				Toast.Show(Loc.T("war.yours"), gang2.Name, Col.Rgb(gang2.Color), Loc.T("war.yours.note"));
			}
			else
			{
				Toast.Show(Loc.T("war.started"), gang.Name + "  vs  " + gang2.Name, Col.Rgb(gang.Color), Loc.T("war.started.note"));
			}
		}
	}

	private void AnnounceResult(WarState w, string winner, bool autonomous)
	{
		if (string.IsNullOrEmpty(S.MyGangId)) return;
		Gang gang = S.Find(winner);
		if (gang != null)
		{
			bool flag = winner == w.Attacker;
			string myGangId = S.MyGangId;
			string captionText = ((winner == myGangId && winner != w.Attacker && winner != w.Defender) ? Loc.T("war.taken") : (flag ? Loc.T("war.won.attacker") : Loc.T("war.won.defender")));
			string text = ((winner == myGangId) ? Loc.T("war.note.youwon") : ((w.Attacker == myGangId || w.Defender == myGangId) ? Loc.T("war.note.youlost") : null));
			if (autonomous && text == null)
			{
				text = Loc.T("war.note.auto");
			}
			Toast.Show(captionText, gang.Name, Col.Rgb(gang.Color), text);
		}
	}

	public void RefreshSkulls()
	{
		foreach (int value in skulls.Values)
		{
			new Blip(value).Delete();
		}
		skulls.Clear();
		if (!S.GangWarEnabled)
		{
			return;
		}
		foreach (WarState war in Wars)
		{
			if (Map.DistrictActive(war.District, S))
			{
				Vector2 vector = Map.DistrictCenter(war.District);
				int num = BlipReg.Add(Function.Call<int>(Hash.ADD_BLIP_FOR_COORD, vector.X, vector.Y, 0f));
				Function.Call(Hash.SET_BLIP_SPRITE, num, 303);
				Function.Call(Hash.SET_BLIP_COLOUR, num, 1);
				Function.Call(Hash.SET_BLIP_SCALE, num, 1f);
				Function.Call(Hash.SET_BLIP_AS_SHORT_RANGE, num, false);
				Function.Call(Hash.SET_BLIP_FLASHES, num, true);
				Function.Call(Hash.SET_BLIP_FLASH_INTERVAL, num, 500);
				new Blip(num).Name = Loc.T("war.blip");
				skulls[war] = num;
			}
		}
	}

	public void HideSkulls()
	{
		foreach (int value in skulls.Values)
		{
			new Blip(value).Delete();
		}
		skulls.Clear();
		foreach (Squad value2 in raids.Values)
		{
			gw.Ai.EndSquad(value2);
		}
		raids.Clear();
	}

	public void CheckEliminations()
	{
		foreach (Gang gang in S.Gangs)
		{
			int count = Map.AllDistrictsOf(gang.Id).Count;
			lastCounts.TryGetValue(gang.Id, out var value);
			lastCounts[gang.Id] = count;
			if (value > 0 && count == 0 && !gang.Eliminated)
			{
				gang.Eliminated = true;
				gang.EliminatedAt = S.PlayTime;
				gw.SaveSettings();
				Toast.Show(Loc.T("gang.eliminated"), gang.Name, Col.Rgb(gang.Color), Loc.T("gang.eliminated.note"));
				Log.Write("Gang " + gang.Id + " eliminated.");
			}
		}
	}

	private void Respawns(Ped player)
	{
		foreach (Gang item in S.Gangs.Where((Gang g) => g.Eliminated && S.PlayTime - g.EliminatedAt >= S.RespawnMinutes * 60f))
		{
			bool flag = item.HomeZones.Count == 0;
			if (!flag || S.WorldTerritories || IslandGangs.IsIslandGang(item.Id))
			{
				Vector2? awayFrom = ((player != null && player.Exists()) ? new Vector2?(new Vector2(player.Position.X, player.Position.Y)) : null);
				int num = IslandGangs.IsIslandGang(item.Id) ? Map.IslandNeutral(rnd) : Map.RandomNeutral(rnd, flag, awayFrom, 400f);
				if (num != 0)
				{
					item.Eliminated = false;
					gw.Politics.NewLeader(item.Id, "pol.comeback");
					Map.SetDistrictOwner(num, item.Id);
					gw.SaveSettings();
					gw.OnTerritoryChanged();
					Toast.Show(Loc.T("gang.back"), item.Name, Col.Rgb(item.Color), Loc.T("gang.back.note"));
					Log.Write($"Gang {item.Id} is back in district {num}.");
				}
			}
		}
	}
}
