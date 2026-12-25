using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Gangs;

public class Politics
{
	public class AssassinationState
	{
		public string Gang;

		public int District;

		public bool Exposed;

		public float EndsAt;

		public Vector3 Spot;

		public int Blip;

		public Ped Leader;

		public readonly List<Ped> Guards = new List<Ped>();
	}

	private const string FileName = "politics.json";

	private const int ChronicleMax = 80;

	private readonly GangWar gw;

	private readonly Random rnd = new Random();

	private bool dirty;

	private float nextSave;

	private float nextHousekeeping;

	private float lastDecayAt = -1f;

	private bool quietOwnership;

	private static readonly (string a, string b, int v)[] Rivalries = new(string, string, int)[10]
	{
		("families", "ballas", -45),
		("vagos", "aztecas", -45),
		("ballas", "vagos", -20),
		("families", "vagos", -15),
		("lost", "oneil", -25),
		("lost", "madrazo", -20),
		("marabunta", "vagos", -15),
		("kkangpae", "marabunta", -10),
		("cult", "lost", -15),
		("madrazo", "aztecas", -10)
	};

	private int bordersRevision = -1;

	private readonly HashSet<string> borderPairs = new HashSet<string>();

	public const int LossesToDrop = 2;

	private bool alliesAnswering;

	private float vendettaCarry;

	private bool coalitionChecked;

	private float nextCoalitionCheck;

	public static readonly string[] Roles = new string[7] { "enforcer", "treasurer", "envoy", "spymaster", "recruiter", "mechanic", "lawyer" };

	private const int CandidatePool = 4;

	public static readonly string[] DiploActions = new string[17]
	{
		"truce", "nap", "alliance", "joint", "borrow", "demand", "pay", "vassal", "liege", "bribe",
		"swap", "business", "sellinfo", "ransom", "vendetta", "betray", "cancel"
	};

	public const int MaxPending = 3;

	private static readonly List<EventDef> Events = new List<EventDef>();

	public static readonly int[] RankShares = new int[10] { 0, 2, 5, 10, 15, 22, 30, 45, 65, 85 };

	public const int MaxPlayerSchemes = 3;

	public static readonly SchemeDef[] SchemeDefs = new SchemeDef[13]
	{
		new SchemeDef
		{
			Id = "assassinate",
			Cost = 25,
			Minutes = 8,
			Success = 45,
			Discovery = 35
		},
		new SchemeDef
		{
			Id = "frame",
			Cost = 15,
			Minutes = 6,
			Success = 50,
			Discovery = 30,
			Social = true
		},
		new SchemeDef
		{
			Id = "informant",
			Cost = 10,
			Minutes = 5,
			Success = 60,
			Discovery = 20,
			Social = true
		},
		new SchemeDef
		{
			Id = "spy",
			Cost = 8,
			Minutes = 4,
			Success = 70,
			Discovery = 15
		},
		new SchemeDef
		{
			Id = "sabotage",
			Cost = 10,
			Minutes = 5,
			Success = 60,
			Discovery = 25
		},
		new SchemeDef
		{
			Id = "arson",
			Cost = 12,
			Minutes = 5,
			Success = 55,
			Discovery = 30
		},
		new SchemeDef
		{
			Id = "cops",
			Cost = 8,
			Minutes = 4,
			Success = 65,
			Discovery = 20
		},
		new SchemeDef
		{
			Id = "blackmail",
			Cost = 15,
			Minutes = 7,
			Success = 45,
			Discovery = 30,
			Social = true
		},
		new SchemeDef
		{
			Id = "poison",
			Cost = 12,
			Minutes = 6,
			Success = 50,
			Discovery = 30
		},
		new SchemeDef
		{
			Id = "mutiny",
			Cost = 30,
			Minutes = 10,
			Success = 35,
			Discovery = 35,
			Social = true
		},
		new SchemeDef
		{
			Id = "rob",
			Cost = 15,
			Minutes = 6,
			Success = 45,
			Discovery = 35
		},
		new SchemeDef
		{
			Id = "discord",
			Cost = 12,
			Minutes = 6,
			Success = 50,
			Discovery = 25,
			Social = true
		},
		new SchemeDef
		{
			Id = "bribecouncil",
			Cost = 15,
			Minutes = 6,
			Success = 55,
			Discovery = 20,
			Social = true
		}
	};

	private static readonly string[] AiKinds = new string[4] { "sabotage", "rob", "arson", "cops" };

	public PoliticsData D { get; private set; } = new PoliticsData();

	private Settings S => gw.S;

	private Territory Map => gw.Map;

	private string Mine => S.MyGangId;

	private bool HasGang
	{
		get
		{
			if (!string.IsNullOrEmpty(S.MyGangId))
			{
				return S.Find(S.MyGangId) != null;
			}
			return false;
		}
	}

	private float Now => S.PlayTime;

	public float Authority => D.Authority;

	public int NegotiationBonus => (int)(D.Authority / 10f + CouncilSkill("envoy") * 2f);

	public string CoalitionTarget { get; private set; }

	public int CoalitionShare { get; private set; }

	public static int EventCount => Events.Count;

	public float TerritoryShare
	{
		get
		{
			if (!HasGang || !Map.Loaded)
			{
				return 0f;
			}
			int num = Map.DistrictIds.Count((int d) => Map.DistrictActive(d, S));
			if (num != 0)
			{
				return 100f * (float)Map.DistrictsOf(Mine, S).Count / (float)num;
			}
			return 0f;
		}
	}

	public int Rank
	{
		get
		{
			float territoryShare = TerritoryShare;
			int result = 0;
			for (int i = 0; i < RankShares.Length; i++)
			{
				if (territoryShare >= (float)RankShares[i])
				{
					result = i;
				}
			}
			return result;
		}
	}

	public IEnumerable<Scheme> PlayerSchemes => D.Schemes.Where((Scheme s) => s.Owner == Mine);

	public AssassinationState Assassination { get; private set; }

	public string Objective
	{
		get
		{
			AssassinationState assassination = Assassination;
			if (assassination == null)
			{
				return null;
			}
			int num = (int)Math.Max(0f, assassination.EndsAt - GSSI.Ui.Ui.Time);
			return string.Format("{0} — {1}  {2}:{3:00}", Loc.T((assassination.Leader == null) ? "sch.hit.go" : "sch.hit.kill"), LeaderOf(assassination.Gang)?.Name, num / 60, num % 60);
		}
	}

	public event Action FinaleReached;

	public Politics(GangWar gw)
	{
		this.gw = gw;
		gw.Map.OwnerChanged += OnOwnerChanged;
	}

	public void Load()
	{
		D = Storage.Load<PoliticsData>("politics.json") ?? new PoliticsData();
		Normalize();
		LoadEvents();
	}

	private void Normalize()
	{
		if (D.Leaders == null)
		{
			D.Leaders = new Dictionary<string, Leader>();
		}
		if (D.Opinions == null)
		{
			D.Opinions = new List<OpinionMod>();
		}
		if (D.Pacts == null)
		{
			D.Pacts = new List<Pact>();
		}
		if (D.Council == null)
		{
			D.Council = new List<Councillor>();
		}
		if (D.Candidates == null)
		{
			D.Candidates = new List<Councillor>();
		}
		if (D.Schemes == null)
		{
			D.Schemes = new List<Scheme>();
		}
		if (D.Effects == null)
		{
			D.Effects = new List<Effect>();
		}
		if (D.Prisoners == null)
		{
			D.Prisoners = new List<Prisoner>();
		}
		if (D.Pending == null)
		{
			D.Pending = new List<PendingEvent>();
		}
		if (D.Log == null)
		{
			D.Log = new List<Chronicle>();
		}
		if (D.EventLast == null)
		{
			D.EventLast = new Dictionary<string, float>();
		}
		if (D.DiploLast == null)
		{
			D.DiploLast = new Dictionary<string, float>();
		}
		if (D.LeaderKills == null)
		{
			D.LeaderKills = new List<string>();
		}
		if (D.PowerLast == null)
		{
			D.PowerLast = new Dictionary<string, float>();
		}
		if (D.PowersAnnounced == null)
		{
			D.PowersAnnounced = new List<string>();
		}
		foreach (Leader value in D.Leaders.Values)
		{
			if (value.Traits == null)
			{
				value.Traits = new List<string>();
			}
		}
		foreach (Councillor item in D.Council.Concat(D.Candidates))
		{
			if (item.Traits == null)
			{
				item.Traits = new List<string>();
			}
		}
		if (D.NextId <= 0)
		{
			D.NextId = 1;
		}
		if (D.Version <= 0)
		{
			D.Version = 1;
		}
		D.UnlockLevel = Math.Max(D.UnlockLevel, D.Authority);
	}

	public void Save()
	{
		Storage.Save("politics.json", D);
		dirty = false;
	}

	public void Quietly(Action a)
	{
		quietOwnership = true;
		try
		{
			a();
		}
		finally
		{
			quietOwnership = false;
		}
	}

	private void Dirty()
	{
		dirty = true;
	}

	public void Reset()
	{
		AbortMission();
		Storage.Delete("politics.json");
		D = new PoliticsData();
		Normalize();
	}

	public void Shutdown()
	{
		AbortMission();
		if (dirty)
		{
			Save();
		}
	}

	public void OnActivated()
	{
		EnsureLeaders();
		if (!D.Seeded)
		{
			D.Seeded = true;
			(string, string, int)[] rivalries = Rivalries;
			for (int i = 0; i < rivalries.Length; i++)
			{
				var (text, text2, num) = rivalries[i];
				if (S.Find(text) != null && S.Find(text2) != null)
				{
					AddOpinion(text, text2, "op.rivals", num, 0f);
					AddOpinion(text2, text, "op.rivals", num, 0f);
				}
			}
			Dirty();
		}
		if (D.NextEvent <= 0f)
		{
			D.NextEvent = Now + S.EventIntervalMinutes * 60f;
		}
		if (D.NextTenMinutes <= 0f)
		{
			D.NextTenMinutes = Now + 600f;
		}
	}

	public void Tick(Ped player)
	{
		if (!Map.Loaded)
		{
			return;
		}
		TickMission(player);
		if (GSSI.Ui.Ui.Time >= nextHousekeeping)
		{
			nextHousekeeping = GSSI.Ui.Ui.Time + 2f;
			EnsureLeaders();
			Expire();
			CheckCoalition();
			Decay();
			TickSchemes();
			TickEvents();
			TickRank();
			if (Now >= D.NextTenMinutes)
			{
				D.NextTenMinutes = Now + 600f;
				CoalitionPressure();
				AiDiplomacy();
				AiSchemes();
				CouncilTick();
				LeaderFate();
				Dirty();
			}
		}
		if (GSSI.Ui.Ui.Time >= nextSave)
		{
			nextSave = GSSI.Ui.Ui.Time + 30f;
			if (dirty)
			{
				Save();
			}
		}
	}

	public Leader LeaderOf(string gang)
	{
		if (gang == null || !D.Leaders.TryGetValue(gang, out var value))
		{
			return null;
		}
		return value;
	}

	public bool HasTrait(string gang, string trait)
	{
		Leader leader = LeaderOf(gang);
		if (leader != null && gang != Mine)
		{
			return leader.Traits.Contains(trait);
		}
		return false;
	}

	private void EnsureLeaders()
	{
		foreach (Gang gang in S.Gangs)
		{
			if (!D.Leaders.ContainsKey(gang.Id))
			{
				NewLeader(gang.Id, null);
			}
		}
		foreach (string item in D.Leaders.Keys.ToList())
		{
			if (S.Find(item) == null)
			{
				D.Leaders.Remove(item);
			}
		}
	}

	public void NewLeader(string gang, string reason)
	{
		Gang gang2 = S.Find(gang);
		if (gang2 == null)
		{
			return;
		}
		Leader leader = LeaderOf(gang);
		Leader leader2 = new Leader
		{
			Name = Traits.Name(rnd, gang),
			Model = Traits.LeaderModel(gang2, rnd),
			Traits = Traits.Roll(rnd, (rnd.NextDouble() < 0.4) ? 3 : 2, null, (gang == "cult") ? "pious" : null),
			Since = Now
		};
		D.Leaders[gang] = leader2;
		if (reason != null && leader != null)
		{
			foreach (OpinionMod item in D.Opinions.Where((OpinionMod m) => m.From == gang && m.Decay > 0f))
			{
				item.Value /= 2f;
			}
			D.Effects.RemoveAll((Effect e) => e.Gang == gang && (e.Kind == "intel" || e.Kind == "hook"));
			News(Loc.T(reason), gang2.Name, gang2.Color, Loc.T("pol.newleader") + ": " + leader2.Name, gang == Mine);
		}
		Dirty();
	}

	private void LeaderFate()
	{
		foreach (Gang item in S.Gangs.Where((Gang g) => g.Id != Mine && !g.Eliminated))
		{
			Leader leader = LeaderOf(item.Id);
			if (leader != null && !(Now - leader.Since < 10800f) && rnd.Next(100) < ((!HasTrait(item.Id, "drunk") && !HasTrait(item.Id, "addict")) ? 1 : 3))
			{
				NewLeader(item.Id, "pol.leaderdied");
			}
		}
	}

	public void AddOpinion(string from, string to, string reason, float value, float decayPerHour)
	{
		if (!string.IsNullOrEmpty(from) && !string.IsNullOrEmpty(to) && !(from == to) && value != 0f)
		{
			OpinionMod opinionMod = D.Opinions.FirstOrDefault((OpinionMod o) => o.From == from && o.To == to && o.Reason == reason);
			if (opinionMod == null)
			{
				List<OpinionMod> opinions = D.Opinions;
				OpinionMod obj = new OpinionMod
				{
					From = from,
					To = to,
					Reason = reason,
					Decay = decayPerHour
				};
				opinionMod = obj;
				opinions.Add(obj);
			}
			opinionMod.Value = Math.Max(-100f, Math.Min(100f, opinionMod.Value + value));
			opinionMod.Decay = Math.Max(opinionMod.Decay, decayPerHour);
			Dirty();
		}
	}

	public void AddOpinionAll(string to, string reason, float value, float decayPerHour)
	{
		foreach (Gang gang in S.Gangs)
		{
			if (gang.Id != to)
			{
				AddOpinion(gang.Id, to, reason, value, decayPerHour);
			}
		}
	}

	private void Decay()
	{
		if (lastDecayAt < 0f || Now < lastDecayAt)
		{
			lastDecayAt = Now;
			return;
		}
		float num = (Now - lastDecayAt) / 3600f;
		if (num < 1f / 60f)
		{
			return;
		}
		lastDecayAt = Now;
		float num2 = (float)S.OpinionDecay / 100f;
		foreach (OpinionMod opinion in D.Opinions)
		{
			if (!(opinion.Decay <= 0f))
			{
				float num3 = opinion.Decay * num * num2 * ((opinion.Value < 0f && HasTrait(opinion.From, "vengeful")) ? 0.5f : 1f);
				opinion.Value = ((opinion.Value > 0f) ? Math.Max(0f, opinion.Value - num3) : Math.Min(0f, opinion.Value + num3));
			}
		}
		D.Opinions.RemoveAll((OpinionMod m) => Math.Abs(m.Value) < 0.5f);
	}

	private float ModSum(string from, string to)
	{
		return D.Opinions.Where((OpinionMod m) => m.From == from && m.To == to).Sum((OpinionMod m) => m.Value);
	}

	public int Opinion(string from, string to)
	{
		if (from == to)
		{
			return 100;
		}
		float val = ModSum(from, to) + (float)Static(from, to).Sum(((string key, int value) r) => r.value);
		return (int)Math.Round(Math.Max(-100f, Math.Min(100f, val)));
	}

	public List<(string text, int value)> Reasons(string from, string to)
	{
		List<(string, int)> list = (from r in Static(@from, to)
			select (Loc.T(r.key), value: r.value)).ToList();
		foreach (IGrouping<string, OpinionMod> item in from m in D.Opinions
			where m.From == @from && m.To == to
			group m by m.Reason)
		{
			int num = (int)Math.Round(item.Sum((OpinionMod m) => m.Value));
			if (num != 0)
			{
				list.Add((item.Key.StartsWith("op.") ? Loc.T(item.Key) : item.Key, num));
			}
		}
		return list.OrderByDescending<(string, int), int>(((string, int value) r) => Math.Abs(r.value)).ToList();
	}

	private List<(string key, int value)> Static(string from, string to)
	{
		List<(string, int)> list = new List<(string, int)>();
		if (Borders(from, to))
		{
			list.Add(("op.border", -5));
			if (HasTrait(from, "bold"))
			{
				list.Add(("op.bold", -10));
			}
		}
		if (HasTrait(from, "diplomat"))
		{
			list.Add(("op.diplomat", 10));
		}
		if (HasTrait(from, "pious") && to == "cult")
		{
			list.Add(("op.faith", 15));
		}
		foreach (Pact item in D.Pacts.Where((Pact p) => p.Has(from) && p.Has(to)))
		{
			switch (item.Kind)
			{
			case "alliance":
				list.Add(("op.ally", 25));
				if (HasTrait(from, "paranoid"))
				{
					list.Add(("op.paranoid", -10));
				}
				break;
			case "truce":
				list.Add(("op.truce", 5));
				break;
			case "nap":
				list.Add(("op.nap", 5));
				break;
			case "business":
				list.Add(("op.business", 10));
				break;
			case "tribute":
				if (item.B == from)
				{
					list.Add(("op.tribute", 20));
				}
				else
				{
					list.Add(("op.paystribute", -10));
				}
				break;
			case "vassal":
				list.Add((item.B == from) ? ("op.vassal", 10) : ("op.lord", 5));
				break;
			case "vendetta":
				list.Add(("op.vendetta", -50));
				break;
			}
		}
		foreach (Gang gang in S.Gangs)
		{
			if (!(gang.Id == from) && !(gang.Id == to) && !gang.Eliminated && ModSum(from, gang.Id) <= (float)S.WarOpinion && ModSum(to, gang.Id) <= (float)S.WarOpinion)
			{
				list.Add(("op.commonenemy", 15));
				break;
			}
		}
		return list;
	}

	public bool Borders(string a, string b)
	{
		if (!Map.Loaded || a == b)
		{
			return false;
		}
		if (bordersRevision != Map.Revision)
		{
			bordersRevision = Map.Revision;
			borderPairs.Clear();
			foreach (var item in Map.DistrictBorders())
			{
				if (Map.DistrictActive(item.d1, S) && Map.DistrictActive(item.d2, S))
				{
					string text = Map.DistrictOwner(item.d1);
					string text2 = Map.DistrictOwner(item.d2);
					if (!(text == "") && !(text2 == "") && !(text == text2))
					{
						borderPairs.Add(text + "|" + text2);
						borderPairs.Add(text2 + "|" + text);
					}
				}
			}
		}
		return borderPairs.Contains(a + "|" + b);
	}

	public void AddAuthority(float v)
	{
		if (v > 0f)
		{
			v *= Difficulty.Authority;
		}
		D.Authority = Math.Max(0f, Math.Min(100f, D.Authority + v * (float)S.AuthorityGain / 100f));
		D.UnlockLevel = Math.Max(D.UnlockLevel, D.Authority);
		Stats.Max("authority", (long)D.Authority);
		Dirty();
	}

	private void OnLostDistrict()
	{
		if (++D.LossStreak >= 2)
		{
			D.LossStreak = 0;
			if (!(D.UnlockLevel <= D.Authority + 0.5f))
			{
				D.UnlockLevel = D.Authority;
				Dirty();
				Toast.Show(Loc.T("pw.respect.lost"), string.Format("{0}: {1:0}", Loc.T("pol.authority"), D.Authority), Theme.Accent, Loc.T("pw.respect.lost.note"));
				Chronicle(string.Format("{0}: {1} {2:0}", Loc.T("pw.respect.lost"), Loc.T("pol.authority"), D.Authority), 16729685);
			}
		}
	}

	public Pact PactOf(string a, string b, string kind)
	{
		return D.Pacts.FirstOrDefault((Pact p) => p.Kind == kind && p.Has(a) && p.Has(b) && a != b);
	}

	public IEnumerable<Pact> PactsOf(string g)
	{
		return D.Pacts.Where((Pact p) => p.Has(g));
	}

	public bool Friendly(string a, string b)
	{
		if (!string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b) && a != b)
		{
			if (!AtPeace(a, b))
			{
				return Opinion(a, b) >= S.FriendOpinion;
			}
			return true;
		}
		return false;
	}

	public bool AtPeace(string a, string b)
	{
		foreach (Pact pact in D.Pacts)
		{
			if (pact.Has(a) && pact.Has(b) && !(a == b))
			{
				if (pact.Kind == "truce" || pact.Kind == "nap" || pact.Kind == "alliance" || pact.Kind == "vassal")
				{
					return true;
				}
				if (pact.Kind == "tribute" && pact.B == a)
				{
					return true;
				}
			}
		}
		return false;
	}

	public Pact AddPact(string kind, string a, string b, float minutes, int amount = 0)
	{
		Pact pact = new Pact
		{
			Kind = kind,
			A = a,
			B = b,
			Until = ((minutes > 0f) ? (Now + minutes * 60f) : 0f),
			Amount = amount,
			Since = Now
		};
		D.Pacts.Add(pact);
		if (kind != "business" && kind != "vendetta")
		{
			foreach (WarState item in Map.Wars.Where((WarState w) => (w.Attacker == a && w.Defender == b) || (w.Attacker == b && w.Defender == a)).ToList())
			{
				gw.Wars.Cancel(item.District);
			}
		}
		Dirty();
		return pact;
	}

	public void RemovePact(Pact p)
	{
		D.Pacts.Remove(p);
		Dirty();
	}

	public bool HasEffect(string gang, string kind)
	{
		return D.Effects.Any((Effect e) => e.Gang == gang && e.Kind == kind && e.Until > Now);
	}

	public Effect EffectOf(string gang, string kind)
	{
		return D.Effects.FirstOrDefault((Effect e) => e.Gang == gang && e.Kind == kind && e.Until > Now);
	}

	public void AddEffect(string gang, string kind, float minutes, int value = 0)
	{
		Effect effect = D.Effects.FirstOrDefault((Effect x) => x.Gang == gang && x.Kind == kind);
		if (effect == null)
		{
			List<Effect> effects = D.Effects;
			Effect obj = new Effect
			{
				Gang = gang,
				Kind = kind
			};
			effect = obj;
			effects.Add(obj);
		}
		effect.Until = Math.Max(effect.Until, Now) + minutes * 60f;
		effect.Value = Math.Max(effect.Value, value);
		Dirty();
	}

	public bool Intel(string gang)
	{
		if (!(gang == Mine) && !HasEffect(gang, "intel"))
		{
			return HasEffect(gang, "informant");
		}
		return true;
	}

	private void Expire()
	{
		foreach (Pact item in D.Pacts.Where((Pact p) => p.Until > 0f && p.Until <= Now).ToList())
		{
			D.Pacts.Remove(item);
			Dirty();
			if (HasGang && item.Has(Mine))
			{
				Gang gang = S.Find(item.Other(Mine));
				if (gang != null && (item.Kind == "truce" || item.Kind == "nap"))
				{
					AddOpinion(gang.Id, Mine, "op.keptword", 10f, 2f);
					AddAuthority(2f);
					Toast.Show(Loc.T((item.Kind == "truce") ? "pol.truce.over" : "pol.nap.over"), gang.Name, Col.Rgb(gang.Color), Loc.T("pol.keptword"));
					Chronicle(Loc.T((item.Kind == "truce") ? "pol.truce.over" : "pol.nap.over") + ": " + gang.Name, gang.Color);
				}
			}
		}
		foreach (Pact p2 in D.Pacts.Where((Pact p) => p.Kind == "business").ToList())
		{
			if (Map.DistrictOwner(p2.DistrictA) != p2.A || Map.DistrictOwner(p2.DistrictB) != p2.B || Map.Wars.Any((WarState w) => p2.Has(w.Attacker) && p2.Has(w.Defender)))
			{
				D.Pacts.Remove(p2);
				if (p2.Has(Mine))
				{
					Toast.Show(Loc.T("pol.business.closed"), S.Find(p2.Other(Mine))?.Name ?? "", Theme.Accent);
				}
				Dirty();
			}
		}
		D.Pacts.RemoveAll((Pact p) => S.Find(p.A) == null || S.Find(p.B) == null || S.Find(p.A).Eliminated || S.Find(p.B).Eliminated);
		if (D.Effects.RemoveAll((Effect e) => e.Until <= Now) > 0)
		{
			Dirty();
		}
	}

	public void BreakWord(string breaker, string victim)
	{
		List<Pact> list = D.Pacts.Where((Pact p) => p.Has(breaker) && p.Has(victim) && p.Kind != "vendetta").ToList();
		if (list.Count == 0)
		{
			return;
		}
		foreach (Pact item in list)
		{
			D.Pacts.Remove(item);
		}
		AddOpinionAll(breaker, "op.brokeword", -40f, 2f);
		AddOpinion(victim, breaker, "op.betrayed", -20f, 1f);
		Gang gang = S.Find(breaker);
		Gang gang2 = S.Find(victim);
		if (breaker == Mine)
		{
			AddAuthority(-15f);
			Stats.Add("betrayals", 1L);
		}
		if (gang != null && gang2 != null)
		{
			News(Loc.T("pol.brokeword"), gang.Name, gang.Color, Loc.T("pol.against") + " " + gang2.Name, breaker == Mine || victim == Mine);
		}
		Dirty();
	}

	public void Chronicle(string text, int color)
	{
		D.Log.Insert(0, new Chronicle
		{
			At = Now,
			Text = text,
			Color = color
		});
		if (D.Log.Count > 80)
		{
			D.Log.RemoveRange(80, D.Log.Count - 80);
		}
		Dirty();
	}

	private void News(string caption, string title, int color, string note, bool personal)
	{
		Chronicle(caption + ": " + title + ((note != null) ? (" — " + note) : ""), color);
		if (personal || !(Now < D.NextNews))
		{
			if (!personal)
			{
				D.NextNews = Now + S.NewsGapMinutes * 60f;
			}
			Toast.Show(caption, title, Col.Rgb(color), note);
		}
	}

	private void OnOwnerChanged(int district, string from, string to)
	{
		if (quietOwnership || from == to)
		{
			return;
		}
		if (!string.IsNullOrEmpty(from) && !string.IsNullOrEmpty(to))
		{
			AddOpinion(from, to, "op.tookdistrict", HasTrait(from, "proud") ? (-40) : (-30), 5f);
			if (HasTrait(to, "sadist"))
			{
				AddOpinionAll(to, "op.cruel", -5f, 2f);
			}
		}
		if (!HasGang)
		{
			return;
		}
		if (to == Mine)
		{
			Stats.Add("captured", 1L);
			if (from == "")
			{
				Stats.Add("neutral", 1L);
			}
			D.LossStreak = 0;
			AddAuthority((from == "") ? 1f : (HasEffect(from, "cb") ? 6f : 3f));
			if (from != "" && AtPeace(Mine, from))
			{
				BreakWord(Mine, from);
			}
		}
		else if (from == Mine && to != "")
		{
			Stats.Add("districtslost", 1L);
			AddAuthority(-3f);
			OnLostDistrict();
		}
	}

	public void OnWarStarted(WarState w)
	{
		AddOpinion(w.Defender, w.Attacker, "op.attacked", -20f, 4f);
		if (w.Attacker == Mine && AtPeace(Mine, w.Defender))
		{
			BreakWord(Mine, w.Defender);
		}
		if (w.Defender == Mine && HasEffect(w.Attacker, "informant"))
		{
			w.EndsAt += S.WarMinutes * 30f;
			Toast.Show(Loc.T("pol.informant"), S.Find(w.Attacker)?.Name ?? "", Theme.Accent, Loc.T("pol.informant.note"));
		}
		if (w.Defender == Mine && gw.Holdings.Has(w.District, "lookout") && !HasEffect(w.Attacker, "informant"))
		{
			w.EndsAt += S.WarMinutes * 30f;
			Toast.Show(Loc.T("bld.lookout.warn"), Map.AreaName(w.District), Theme.Accent, Loc.T("pol.informant.note"));
		}
		if (alliesAnswering)
		{
			return;
		}
		alliesAnswering = true;
		try
		{
			foreach (Pact item in D.Pacts.ToList())
			{
				string text = null;
				if (item.Kind == "alliance" && item.Has(w.Defender))
				{
					text = item.Other(w.Defender);
				}
				else if (item.Kind == "vassal" && item.A == w.Defender)
				{
					text = item.B;
				}
				if (text != null && !(text == Mine) && !(text == w.Attacker) && !AtPeace(text, w.Attacker))
				{
					int num = ((item.Kind == "vassal") ? 50 : 35);
					if (HasTrait(text, "hothead") || HasTrait(text, "honest"))
					{
						num += 20;
					}
					if (HasTrait(text, "coward") || HasTrait(text, "lazy"))
					{
						num -= 20;
					}
					if (rnd.Next(100) < num && gw.Wars.StartWar(text, w.Attacker))
					{
						News(Loc.T("pol.allyjoins"), S.Find(text)?.Name ?? text, S.Find(text)?.Color ?? 16777215, Loc.T("pol.helps") + " " + S.Find(w.Defender)?.Name, w.Defender == Mine);
					}
				}
			}
		}
		finally
		{
			alliesAnswering = false;
		}
	}

	public void OnWarFinished(WarState w, string winner)
	{
		if (HasGang && winner != null)
		{
			if ((w.Attacker == Mine || w.Defender == Mine) && winner == Mine)
			{
				Stats.Add("warswon", 1L);
			}
			if (w.Defender == Mine && winner == Mine)
			{
				AddAuthority(3f);
			}
			if (w.Attacker == Mine && winner != Mine)
			{
				AddAuthority(-2f);
			}
			GssiLife.Reputation.OnGangWar(w.Attacker == Mine || w.Defender == Mine, winner == Mine, w.Defender == Mine);
			string text = ((winner == w.Attacker) ? w.Defender : w.Attacker);
			if (text != Mine && winner != Mine && HasTrait(text, "coward") && PactOf(text, winner, "truce") == null)
			{
				AddPact("truce", text, winner, 30f);
			}
		}
	}

	public float WarWeight(string a, string d)
	{
		if (a == d || AtPeace(a, d))
		{
			return 0f;
		}
		int num = Opinion(a, d);
		if (num >= S.FriendOpinion)
		{
			return 0f;
		}
		float num2 = (float)Math.Max(0, -num) + 10f;
		if (num <= S.WarOpinion)
		{
			num2 *= 3f;
		}
		if (PactOf(a, d, "vendetta") != null)
		{
			num2 *= 2f;
		}
		if (HasTrait(a, "hothead"))
		{
			num2 *= 1.8f;
		}
		if (HasTrait(a, "bold"))
		{
			num2 *= 1.4f;
		}
		if (HasTrait(a, "ambitious"))
		{
			num2 *= 1.3f;
		}
		if (HasTrait(a, "mad"))
		{
			num2 *= 0.5f + (float)rnd.NextDouble() * 2f;
		}
		if (HasTrait(a, "coward"))
		{
			num2 *= 0.5f;
		}
		if (HasTrait(a, "lazy"))
		{
			num2 *= 0.6f;
		}
		if (HasTrait(a, "merciful"))
		{
			num2 *= 0.8f;
		}
		if (HasTrait(a, "honest") && PactOf(a, d, "business") != null)
		{
			return 0f;
		}
		List<int> list = Map.DistrictsOf(a, S);
		List<int> list2 = Map.DistrictsOf(d, S);
		if (list.Count == 0 || list2.Count == 0)
		{
			return 0f;
		}
		float num3 = (float)(((IEnumerable<int>)list).Average((Func<int, int>)Map.Resources) + 1.0) / (float)(((IEnumerable<int>)list2).Average((Func<int, int>)Map.Resources) + 1.0);
		if (HasTrait(a, "calculating") && num3 < 1.5f)
		{
			return 0f;
		}
		if (d == CoalitionTarget && a != d)
		{
			num2 *= 1f + 1.5f * (float)S.CoalitionStrength / 100f;
		}
		return num2 * Math.Max(0.3f, Math.Min(2f, num3)) * ((HasGang && d == Mine) ? GssiLife.Reputation.WarFactorVsMe() : 1f) * AiMafia.WarMul(a, d);
	}

	public float ExpansionWeight(string g)
	{
		if (!HasTrait(g, "ambitious"))
		{
			if (!HasTrait(g, "lazy"))
			{
				if (!HasTrait(g, "diligent"))
				{
					return 1f;
				}
				return 1.4f;
			}
			return 0.4f;
		}
		return 2f;
	}

	public float OddsShift(WarState w)
	{
		float num = 0f;
		if (HasTrait(w.Defender, "drunk"))
		{
			num += 0.1f;
		}
		if (HasTrait(w.Attacker, "charismatic"))
		{
			num += 0.05f;
		}
		if (HasTrait(w.Defender, "charismatic"))
		{
			num -= 0.05f;
		}
		if (w.Defender == Mine && HasEffect(w.Attacker, "bribed"))
		{
			num -= 0.15f;
		}
		if (w.Attacker == Mine && HasEffect(w.Defender, "bribed"))
		{
			num += 0.15f;
		}
		if (HasEffect(w.Defender, "poison"))
		{
			num += 0.1f;
		}
		if (w.Defender == Mine && gw.Holdings.Has(w.District, "lookout"))
		{
			num -= (float)S.LookoutBonus / 100f;
		}
		if (HasEffect(w.Attacker, "poison"))
		{
			num -= 0.1f;
		}
		return num;
	}

	public int AdjustDrift(int district, string owner, int delta)
	{
		if (owner == Mine)
		{
			float num = CouncilSkill("treasurer");
			if (num > 0f && delta > 0)
			{
				delta += (int)Math.Round((double)((float)delta * num * 0.1f) + rnd.NextDouble() * 0.5);
			}
			float num2 = CouncilSkill("recruiter");
			if (num2 > 0f && Map.Resources(district) < 50)
			{
				delta += Math.Max(1, (int)Math.Round(num2 / 2f));
			}
			if (delta > 0) delta += GssiLife.Reputation.RecruitBonus();
			if (HasEffect(Mine, "fame"))
			{
				delta++;
			}
			if (HasEffect(Mine, "medic") && Map.Resources(district) < 50)
			{
				delta++;
			}
			if (HasEffect(Mine, "cops"))
			{
				delta -= 2;
			}
			return delta;
		}
		if (HasTrait(owner, "diligent"))
		{
			delta += 2;
		}
		if (HasTrait(owner, "lazy"))
		{
			delta -= 2;
		}
		if (HasTrait(owner, "addict"))
		{
			delta--;
		}
		if (HasTrait(owner, "charismatic") && Map.Resources(district) < 30)
		{
			delta += 2;
		}
		if (HasEffect(owner, "cops"))
		{
			delta = Math.Min(delta, 0) - 2;
		}
		return delta;
	}

	public void OnResourceTick()
	{
		foreach (Pact item in D.Pacts.ToList())
		{
			switch (item.Kind)
			{
			case "tribute":
				Transfer(item, item.A, item.B, (item.Amount > 0) ? item.Amount : S.TributeAmount);
				break;
			case "vassal":
			{
				int count = Map.DistrictsOf(item.A, S).Count;
				Transfer(item, item.A, item.B, Math.Max(1, (int)Math.Round((float)(count * 3 * S.VassalShare) / 100f)));
				break;
			}
			case "business":
				Map.AdjustResources(item.DistrictA, S.BusinessIncome, save: false);
				Map.AdjustResources(item.DistrictB, S.BusinessIncome, save: false);
				break;
			}
		}
		Effect effect = EffectOf(Mine, "debt");
		if (HasGang && effect != null)
		{
			int amount = Map.DrainResources(Mine, Math.Max(1, effect.Value), S);
			if (S.Find("madrazo") != null)
			{
				Map.GiveResources("madrazo", amount, S);
			}
		}
		Map.Save();
		Dirty();
	}

	private void Transfer(Pact p, string from, string to, int amount)
	{
		if (Map.TotalResources(from, S) < amount)
		{
			D.Pacts.Remove(p);
			AddOpinion(to, from, "op.stoppedpaying", -25f, 3f);
			if (from == Mine)
			{
				Toast.Show(Loc.T("pol.cantpay"), S.Find(to)?.Name ?? "", Theme.Accent, Loc.T("pol.cantpay.note"));
			}
		}
		else
		{
			int amount2 = Map.DrainResources(from, amount, S);
			Map.GiveResources(to, amount2, S);
		}
	}

	public float FighterHealthMul(string gang)
	{
		float num = 1f;
		if (HasTrait(gang, "charismatic"))
		{
			num += 0.15f;
		}
		if (gang == Mine)
		{
			num += CouncilSkill("enforcer") * 0.05f;
		}
		if (HasEffect(gang, "poison"))
		{
			num -= 0.3f;
		}
		return Math.Max(0.4f, num);
	}

	public float VehicleHealthMul(string gang)
	{
		if (!(gang == Mine))
		{
			return 1f;
		}
		return 1f + CouncilSkill("mechanic") * 0.15f;
	}

	public bool CarsBurned(string gang)
	{
		return HasEffect(gang, "cars");
	}

	public float WantedDelay(float baseDelay)
	{
		float num = 1f - CouncilSkill("lawyer") * 0.12f;
		if (HasEffect(Mine, "cops"))
		{
			num += 0.5f;
		}
		return Math.Max(5f, baseDelay * num);
	}

	public void OnPlayerKilledFighter(string gang)
	{
		if (gang != Mine)
		{
			Stats.Add("kills", 1L);
		}
		if (HasGang && !(gang == Mine) && PactOf(Mine, gang, "vendetta") != null)
		{
			vendettaCarry += (float)S.VendettaKillX100 / 100f;
			int num = (int)vendettaCarry;
			if (num > 0)
			{
				vendettaCarry -= num;
				Map.GiveResources(Mine, num, S);
			}
		}
	}

	public void OnPlayerAggression(string gang)
	{
		if (HasGang && gang != Mine && AtPeace(Mine, gang))
		{
			BreakWord(Mine, gang);
		}
	}

	private int AllianceCount(string g)
	{
		return D.Pacts.Count((Pact p) => p.Kind == "alliance" && p.Has(g) && p.Other(g) != Mine);
	}

	private void CheckCoalition()
	{
		if (GSSI.Ui.Ui.Time < nextCoalitionCheck)
		{
			return;
		}
		nextCoalitionCheck = GSSI.Ui.Ui.Time + 10f;
		string target = null;
		int num = 0;
		if (S.CoalitionPct > 0)
		{
			List<int> list = Map.DistrictIds.Where((int d) => Map.DistrictActive(d, S)).ToList();
			if (list.Count > 0)
			{
				(string gang, int n) top = (from d in list
					group d by Map.DistrictOwner(d) into g
					where g.Key != ""
					select (gang: g.Key, n: g.Count()) into g
					orderby g.n descending
					select g).FirstOrDefault();
				num = ((top.gang != null) ? (top.n * 100 / list.Count) : 0);
				int num2 = ((CoalitionTarget != null && top.gang == CoalitionTarget) ? (S.CoalitionPct - 5) : S.CoalitionPct);
				if (top.gang != null && num >= num2 && S.Gangs.Count((Gang g) => !g.Eliminated && g.Id != top.gang && Map.DistrictsOf(g.Id, S).Count > 0) >= 2)
				{
					target = top.gang;
				}
			}
		}
		CoalitionShare = num;
		if (target == CoalitionTarget)
		{
			coalitionChecked = true;
			return;
		}
		string coalitionTarget = CoalitionTarget;
		CoalitionTarget = target;
		if (!coalitionChecked)
		{
			coalitionChecked = true;
			return;
		}
		if (target != null)
		{
			Gang gang = S.Find(target);
			foreach (Pact item in D.Pacts.Where((Pact p) => p.Kind == "alliance" && p.Has(target) && p.Other(target) != Mine).ToList())
			{
				D.Pacts.Remove(item);
			}
			News(Loc.T("pol.coalition"), gang?.Name ?? target, gang?.Color ?? 16777215, (target == Mine) ? Loc.T("pol.coalition.you") : string.Format("{0} {1}% {2}", Loc.T("pol.coalition.holds"), num, Loc.T("pol.coalition.ofmap")), target == Mine);
			Log.Write($"Coalition against {target} ({num}% of districts).");
		}
		else if (coalitionTarget != null)
		{
			Gang gang2 = S.Find(coalitionTarget);
			News(Loc.T("pol.coalition.over"), gang2?.Name ?? coalitionTarget, gang2?.Color ?? 16777215, null, coalitionTarget == Mine);
			Log.Write("Coalition against " + coalitionTarget + " is over.");
		}
		Dirty();
	}

	private void CoalitionPressure()
	{
		if (CoalitionTarget == null)
		{
			return;
		}
		float num = (float)S.CoalitionStrength / 100f;
		if (num <= 0f)
		{
			return;
		}
		foreach (Gang g2 in S.Gangs.Where((Gang g) => g.Id != CoalitionTarget && g.Id != Mine && !g.Eliminated))
		{
			OpinionMod opinionMod = D.Opinions.FirstOrDefault((OpinionMod o) => o.From == g2.Id && o.To == CoalitionTarget && o.Reason == "op.coalition");
			if (opinionMod == null)
			{
				List<OpinionMod> opinions = D.Opinions;
				OpinionMod obj = new OpinionMod
				{
					From = g2.Id,
					To = CoalitionTarget,
					Reason = "op.coalition",
					Decay = 6f
				};
				opinionMod = obj;
				opinions.Add(obj);
			}
			opinionMod.Value = Math.Max(-40f * num, opinionMod.Value - 10f * num);
		}
	}

	private void AiDiplomacy()
	{
		if (rnd.Next(100) >= S.AiDiplomacyChance)
		{
			return;
		}
		List<Gang> list = S.Gangs.Where((Gang g) => g.Id != Mine && !g.Eliminated && Map.DistrictsOf(g.Id, S).Count > 0).ToList();
		if (list.Count < 2)
		{
			return;
		}
		Gang a = list[rnd.Next(list.Count)];
		Gang b = (from g in list
			where g != a
			select g into _
			orderby rnd.Next()
			select _).First();
		Pact pact = PactOf(a.Id, b.Id, "alliance");
		int num = Opinion(a.Id, b.Id);
		int num2 = Opinion(b.Id, a.Id);
		bool num3 = CoalitionTarget != null && a.Id != CoalitionTarget && b.Id != CoalitionTarget;
		bool flag = CoalitionTarget != null && (a.Id == CoalitionTarget || b.Id == CoalitionTarget);
		int num4 = (num3 ? 40 : 60);
		if (pact == null && !flag && num >= num4 && num2 >= num4 && PactOf(a.Id, b.Id, "vendetta") == null && AllianceCount(a.Id) < Math.Max(1, S.AiAllianceMax) && AllianceCount(b.Id) < Math.Max(1, S.AiAllianceMax))
		{
			AddPact("alliance", a.Id, b.Id, 0f);
			News(Loc.T("pol.news.alliance"), a.Name + "  +  " + b.Name, a.Color, null, personal: false);
		}
		else if (pact != null && Math.Min(num, num2) < 0)
		{
			string text = ((num < num2) ? a.Id : b.Id);
			BreakWord(text, (text == a.Id) ? b.Id : a.Id);
		}
		else if (pact == null && PactOf(a.Id, b.Id, "truce") == null && Map.Wars.Any((WarState w) => (w.Attacker == a.Id && w.Defender == b.Id) || (w.Attacker == b.Id && w.Defender == a.Id)) && (HasTrait(a.Id, "diplomat") || HasTrait(b.Id, "coward")))
		{
			AddPact("truce", a.Id, b.Id, 45f);
			News(Loc.T("pol.news.truce"), a.Name + "  /  " + b.Name, a.Color, null, personal: false);
		}
		if (!HasGang)
		{
			return;
		}
		foreach (Pact item in D.Pacts.Where((Pact p) => (p.Kind == "truce" || p.Kind == "nap") && p.Has(Mine)).ToList())
		{
			string text2 = item.Other(Mine);
			if (HasTrait(text2, "liar") && !HasTrait(text2, "honest") && rnd.Next(100) < 15)
			{
				BreakWord(text2, Mine);
				gw.Wars.StartWar(text2, Mine);
				break;
			}
		}
	}

	public Councillor Seat(string role)
	{
		return D.Council.FirstOrDefault((Councillor c) => c.Role == role);
	}

	public Councillor CouncillorById(string id)
	{
		return D.Council.FirstOrDefault((Councillor c) => c.Id == id);
	}

	public float CouncilSkill(string role)
	{
		if (!HasGang)
		{
			return 0f;
		}
		Councillor councillor = Seat(role);
		if (councillor == null)
		{
			return 0f;
		}
		float num = ((councillor.Loyalty < 25f) ? 0.5f : 1f);
		if (councillor.Traits.Contains("diligent"))
		{
			num += 0.2f;
		}
		if (councillor.Traits.Contains("lazy") || councillor.Traits.Contains("drunk"))
		{
			num -= 0.2f;
		}
		if (role == "envoy" && councillor.Traits.Contains("diplomat"))
		{
			num += 0.3f;
		}
		return Math.Max(0f, (float)councillor.Skill * num * (float)S.CouncilEffect / 100f);
	}

	private Councillor NewCandidate()
	{
		Gang gang = S.Find(Mine);
		List<string> list = ((gang != null && gang.Skins.Count > 0) ? Lore.RankSkins(gang.Skins) : new List<string> { "g_m_y_famca_01" });
		int num = rnd.Next(100);
		return new Councillor
		{
			Id = "c" + D.NextId++,
			Name = Traits.Name(rnd, Mine ?? ""),
			Model = list[rnd.Next(list.Count)],
			Traits = Traits.Roll(rnd, (rnd.NextDouble() < 0.5) ? 1 : 2, Traits.CouncilTraits),
			Skill = ((num < 35) ? 1 : ((num < 65) ? 2 : ((num < 85) ? 3 : ((num < 96) ? 4 : 5)))),
			Loyalty = rnd.Next(45, 81)
		};
	}

	private Councillor FromFriend(Friend f)
	{
		return new Councillor
		{
			Id = "f:" + f.Id,
			Name = f.Name,
			Model = (f.Model.StartsWith("0x") ? "g_m_y_famca_01" : f.Model),
			Traits = Traits.Roll(rnd, 1, Traits.CouncilTraits),
			Skill = Math.Min(5, 1 + f.Level / 3),
			Loyalty = 75f
		};
	}

	private void Seated(Councillor c, bool on)
	{
		if (c != null && c.Id != null && c.Id.StartsWith("f:"))
		{
			gw.Crew.SetCouncillor(c.Id.Substring(2), on);
		}
	}

	public void AddCandidate()
	{
		D.Candidates.Add(NewCandidate());
		while (D.Candidates.Count > 6)
		{
			D.Candidates.RemoveAt(0);
		}
		Dirty();
	}

	public string Appoint(string role, string candidateId)
	{
		Councillor councillor = D.Candidates.FirstOrDefault((Councillor x) => x.Id == candidateId);
		if (councillor == null || !Roles.Contains(role))
		{
			return null;
		}
		if (!HasGang)
		{
			return Loc.T("gw.pickgang");
		}
		if (TotalOf(Mine) < S.CouncilCost)
		{
			return Loc.T("dip.nores");
		}
		Map.SpendResources(Mine, S.CouncilCost, S);
		Councillor councillor2 = Seat(role);
		if (councillor2 != null)
		{
			D.Council.Remove(councillor2);
			councillor2.Role = null;
			D.Candidates.Add(councillor2);
			Seated(councillor2, on: false);
		}
		D.Candidates.Remove(councillor);
		councillor.Role = role;
		D.Council.Add(councillor);
		Seated(councillor, on: true);
		Stats.Max("councillors", D.Council.Count);
		Dirty();
		Toast.Show(Loc.T("cr." + role), councillor.Name, Theme.Accent, Loc.T("cr.appointed"));
		Chronicle(Loc.T("cr." + role) + ": " + councillor.Name, 16729685);
		return null;
	}

	public string Reward(string role)
	{
		Councillor councillor = Seat(role);
		if (councillor == null)
		{
			return null;
		}
		if (TotalOf(Mine) < S.RewardCost)
		{
			return Loc.T("dip.nores");
		}
		Map.SpendResources(Mine, S.RewardCost, S);
		councillor.Loyalty = Math.Min(100f, councillor.Loyalty + (councillor.Traits.Contains("greedy") ? 25f : 15f));
		Dirty();
		return null;
	}

	public int TrainPrice(Councillor c)
	{
		return S.CouncilTrainPrice * Math.Max(1, c.Skill);
	}

	public string Train(string role)
	{
		Councillor councillor = Seat(role);
		if (councillor == null)
		{
			return null;
		}
		if (councillor.Skill >= 5)
		{
			return Loc.T("cr.maxskill");
		}
		int num = TrainPrice(councillor);
		if (Wallet.Money < num)
		{
			return Loc.T("trade.nomoney");
		}
		Wallet.Money -= num;
		councillor.Skill++;
		councillor.Loyalty = Math.Min(100f, councillor.Loyalty + 5f);
		Stats.Add("trainings", 1L);
		Gfx.Sound("PURCHASE", "HUD_LIQUOR_STORE_SOUNDSET");
		Dirty();
		return null;
	}

	public void Dismiss(string role)
	{
		Councillor councillor = Seat(role);
		if (councillor == null)
		{
			return;
		}
		D.Council.Remove(councillor);
		Seated(councillor, on: false);
		if (councillor.Loyalty < 50f && rnd.Next(100) < 40)
		{
			Gang gang = (from g in S.Gangs
				where g.Id != Mine && !g.Eliminated
				orderby Opinion(g.Id, Mine)
				select g).FirstOrDefault();
			if (gang != null)
			{
				Toast.Show(Loc.T("cr.leaked"), councillor.Name, Theme.Accent, gang.Name);
			}
		}
		Dirty();
	}

	private void CouncilTick()
	{
		if (!HasGang)
		{
			return;
		}
		if (Now >= D.NextCandidates || D.Candidates.Count == 0)
		{
			D.NextCandidates = Now + 1800f;
			D.Candidates.Clear();
			foreach (Friend item in gw.Crew.CouncilCandidates.OrderByDescending((Friend f) => f.Level).Take(2))
			{
				D.Candidates.Add(FromFriend(item));
			}
			while (D.Candidates.Count < 4)
			{
				D.Candidates.Add(NewCandidate());
			}
		}
		float num = (float)S.LoyaltyDrift / 6f;
		foreach (Councillor item2 in D.Council.ToList())
		{
			float num2 = 0f;
			if (item2.Traits.Contains("greedy"))
			{
				num2 -= num;
			}
			if (item2.Traits.Contains("liar") || item2.Traits.Contains("ambitious"))
			{
				num2 -= num / 2f;
			}
			if (item2.Traits.Contains("honest"))
			{
				num2 += 0.3f;
			}
			if (D.Authority >= 50f)
			{
				num2 += 0.3f;
			}
			if (D.Authority < 15f)
			{
				num2 -= 0.3f;
			}
			item2.Loyalty = Math.Max(0f, Math.Min(100f, item2.Loyalty + num2));
			if (item2.Loyalty >= 25f || rnd.Next(100) >= 20)
			{
				continue;
			}
			Gang gang = (from g in S.Gangs
				where g.Id != Mine && !g.Eliminated && Map.DistrictsOf(g.Id, S).Count > 0
				orderby Opinion(g.Id, Mine)
				select g).FirstOrDefault();
			int num3 = rnd.Next(3);
			if (item2.Loyalty < 10f && num3 == 0 && gang != null)
			{
				D.Council.Remove(item2);
				Seated(item2, on: false);
				if (item2.Id.StartsWith("f:"))
				{
					Friend friend = gw.Crew.Get(item2.Id.Substring(2));
					if (friend != null)
					{
						gw.Crew.Forget(friend);
					}
				}
				Toast.Show(Loc.T("cr.defected"), item2.Name, Theme.Accent, Loc.T("cr." + item2.Role) + " > " + gang.Name);
				Chronicle(Loc.T("cr.defected") + ": " + item2.Name + " > " + gang.Name, gang.Color);
			}
			else if (num3 == 1)
			{
				int num4 = Map.DrainResources(Mine, 5, S);
				Toast.Show(Loc.T("cr.stole"), item2.Name, Theme.Accent, string.Format("-{0} {1}", num4, Loc.T("eco.res")));
				Chronicle(string.Format("{0}: {1} -{2}", Loc.T("cr.stole"), item2.Name, num4), 16729685);
			}
			else if (gang != null)
			{
				AddEffect(gang.Id, "leak", 30f);
				Toast.Show(Loc.T("cr.leaked"), item2.Name, Theme.Accent, gang.Name);
				Chronicle(Loc.T("cr.leaked") + ": " + item2.Name + " > " + gang.Name, gang.Color);
			}
		}
	}

	private int TotalOf(string g)
	{
		return Map.TotalResources(g, S);
	}

	private int StrengthEdge(string g)
	{
		int num = TotalOf(Mine);
		int num2 = TotalOf(g);
		if (num + num2 <= 0)
		{
			return 0;
		}
		return Math.Max(-40, Math.Min(40, (int)((float)(num - num2) * 50f / (float)(num + num2))));
	}

	private int Discount(int cost)
	{
		return Math.Max(0, (int)Math.Round((float)cost * (1f - D.Authority / 200f)));
	}

	private float DiploCooldownLeft(string g, string action)
	{
		if (!D.DiploLast.TryGetValue(g + "|" + action, out var value))
		{
			return 0f;
		}
		return Math.Max(0f, value + S.DiploCooldownMinutes * 60f - Now);
	}

	private (int mine, int theirs) SwapPair(string g)
	{
		List<int> list = Map.DistrictsOf(Mine, S);
		List<int> list2 = (from d in Map.DistrictsOf(g, S)
			where Map.Neighbours(d).Any((int n) => Map.DistrictOwner(n) == Mine)
			orderby Map.Neighbours(d).Count((int n) => Map.DistrictOwner(n) == Mine) descending
			select d).ToList();
		List<int> list3 = (from d in list
			where Map.Neighbours(d).Any((int n) => Map.DistrictOwner(n) == g)
			orderby Map.Neighbours(d).Count((int n) => Map.DistrictOwner(n) == g) descending
			select d).ThenBy(Map.Resources).ToList();
		if (list2.Count == 0 || list3.Count == 0 || list.Count < 2)
		{
			return (mine: 0, theirs: 0);
		}
		return (mine: list3[0], theirs: list2[0]);
	}

	private string JointTarget(string ally)
	{
		return (from x in S.Gangs
			where x.Id != ally && x.Id != Mine && !x.Eliminated && Map.DistrictsOf(x.Id, S).Count > 0 && !AtPeace(ally, x.Id)
			orderby Opinion(ally, x.Id) + Opinion(Mine, x.Id)
			select x.Id).FirstOrDefault();
	}

	private string InfoToSell(string g)
	{
		return (from x in S.Gangs
			where x.Id != g && x.Id != Mine && !x.Eliminated && HasEffect(x.Id, "intel")
			select x.Id).FirstOrDefault();
	}

	private int Accept(string g, string action)
	{
		if (HasEffect(g, "hook"))
		{
			return 100;
		}
		int num = Opinion(g, Mine);
		int num2 = StrengthEdge(g);
		float num3 = D.Authority / 4f;
		float num4 = CouncilSkill("envoy") * 3f;
		float num5;
		switch (action)
		{
		case "truce":
			num5 = 25f + (float)num / 2f + (float)num2 * 0.6f + num3 + num4;
			if (HasTrait(g, "coward"))
			{
				num5 += 25f;
			}
			if (HasTrait(g, "hothead"))
			{
				num5 -= 30f;
			}
			if (HasTrait(g, "merciful"))
			{
				num5 += 15f;
			}
			if (HasTrait(g, "diplomat"))
			{
				num5 += 15f;
			}
			if (HasTrait(g, "proud") || HasTrait(g, "bold"))
			{
				num5 -= 10f;
			}
			break;
		case "nap":
			num5 = 35f + (float)num / 2f + (float)num2 * 0.3f + num3 + num4;
			if (HasTrait(g, "coward") || HasTrait(g, "diplomat"))
			{
				num5 += 12f;
			}
			if (HasTrait(g, "hothead") || HasTrait(g, "ambitious"))
			{
				num5 -= 15f;
			}
			if (HasTrait(g, "oldschool"))
			{
				num5 += 10f;
			}
			break;
		case "alliance":
			num5 = (float)(20 + (num - S.AllianceOpinion)) + num3 + num4;
			if (HasTrait(g, "diplomat"))
			{
				num5 += 15f;
			}
			if (HasTrait(g, "honest"))
			{
				num5 += 10f;
			}
			if (HasTrait(g, "paranoid"))
			{
				num5 -= 25f;
			}
			break;
		case "joint":
			num5 = 30f + (float)num / 2f + num4;
			if (HasTrait(g, "hothead"))
			{
				num5 += 20f;
			}
			if (HasTrait(g, "bold"))
			{
				num5 += 15f;
			}
			if (HasTrait(g, "coward"))
			{
				num5 -= 25f;
			}
			if (HasTrait(g, "lazy"))
			{
				num5 -= 15f;
			}
			break;
		case "borrow":
			num5 = 45f + (float)num / 2f + num4;
			if (HasTrait(g, "generous"))
			{
				num5 += 20f;
			}
			if (HasTrait(g, "greedy"))
			{
				num5 -= 10f;
			}
			if (HasTrait(g, "coward"))
			{
				num5 -= 15f;
			}
			break;
		case "demand":
			num5 = (float)num2 * 1.5f + num3 / 2f;
			if (HasTrait(g, "coward"))
			{
				num5 += 25f;
			}
			if (HasTrait(g, "calculating") && num2 > 0)
			{
				num5 += 10f;
			}
			if (HasTrait(g, "proud"))
			{
				num5 -= 35f;
			}
			if (HasTrait(g, "hothead"))
			{
				num5 -= 20f;
			}
			break;
		case "vassal":
			num5 = (float)(40 - num2) + (float)num / 3f;
			if (HasTrait(g, "greedy"))
			{
				num5 += 10f;
			}
			if (HasTrait(g, "ambitious"))
			{
				num5 += 10f;
			}
			break;
		case "liege":
			num5 = -15f + (float)num2 * 1.5f + (float)num / 3f + num3 / 2f;
			if (HasTrait(g, "coward"))
			{
				num5 += 25f;
			}
			if (HasTrait(g, "proud"))
			{
				num5 -= 40f;
			}
			if (HasTrait(g, "ambitious"))
			{
				num5 -= 20f;
			}
			break;
		case "swap":
		{
			(int mine, int theirs) tuple = SwapPair(g);
			int item = tuple.mine;
			int item2 = tuple.theirs;
			num5 = 15f + (float)num / 2f + num4 - (float)Math.Max(0, Map.Resources(item2) - Map.Resources(item)) / 2f;
			if (HasTrait(g, "diplomat"))
			{
				num5 += 10f;
			}
			if (HasTrait(g, "proud"))
			{
				num5 -= 10f;
			}
			break;
		}
		case "business":
			num5 = 15f + (float)num / 2f + num4;
			if (HasTrait(g, "greedy"))
			{
				num5 += 20f;
			}
			if (HasTrait(g, "generous"))
			{
				num5 += 10f;
			}
			if (HasTrait(g, "paranoid"))
			{
				num5 -= 15f;
			}
			break;
		case "sellinfo":
			num5 = 40f + (float)num / 3f;
			if (HasTrait(g, "paranoid") || HasTrait(g, "schemer"))
			{
				num5 += 15f;
			}
			if (HasTrait(g, "oldschool"))
			{
				num5 -= 20f;
			}
			break;
		default:
			return -1;
		}
		num5 += GssiLife.Reputation.DiploBonus(action);
		return Math.Max(5, Math.Min(95, (int)Math.Round(num5)));
	}

	public List<DiploOption> Options(string g)
	{
		List<DiploOption> list = new List<DiploOption>();
		Gang gang = S.Find(g);
		if (gang == null || g == Mine)
		{
			return list;
		}
		string common = ((!HasGang) ? Loc.T("gw.pickgang") : ((gang.Eliminated || Map.DistrictsOf(g, S).Count == 0) ? Loc.T("dip.gone") : null));
		int myRes = (HasGang ? TotalOf(Mine) : 0);
		bool flag = PactOf(Mine, g, "vendetta") != null;
		bool flag2 = PactOf(Mine, g, "alliance") != null;
		bool flag3 = AtPeace(Mine, g) || AtPeace(g, Mine);
		Add("truce", Discount(S.TruceCost), flag ? Loc.T("dip.vendetta") : ((PactOf(Mine, g, "truce") != null || flag2) ? Loc.T("dip.already") : null));
		Add("nap", Discount(S.PactCost), flag ? Loc.T("dip.vendetta") : ((!Borders(Mine, g)) ? Loc.T("dip.noborder") : ((PactOf(Mine, g, "nap") != null || flag2) ? Loc.T("dip.already") : null)));
		Add("alliance", 0, flag2 ? Loc.T("dip.already") : (flag ? Loc.T("dip.vendetta") : ((Opinion(g, Mine) < S.AllianceOpinion) ? string.Format("{0} {1}", Loc.T("dip.needop"), S.AllianceOpinion) : ((D.Authority < (float)S.AllianceAuthority) ? string.Format("{0} {1}", Loc.T("dip.needauth"), S.AllianceAuthority) : null))));
		string text = (flag2 ? JointTarget(g) : null);
		Add("joint", Discount(10), (!flag2) ? Loc.T("dip.allyonly") : ((text == null) ? Loc.T("dip.notarget") : null), hostile: false, (text != null) ? ("— " + S.Find(text)?.Name) : null);
		WarState engaged = gw.Wars.Engaged;
		bool flag4 = engaged != null && (engaged.Attacker == Mine || engaged.Defender == Mine);
		Add("borrow", Discount(5), (!flag2) ? Loc.T("dip.allyonly") : ((!flag4) ? Loc.T("dip.inwaronly") : null));
		bool flag5 = D.Pacts.Any((Pact p) => p.Kind == "tribute" && p.A == g && p.B == Mine);
		bool flag6 = D.Pacts.Any((Pact p) => p.Kind == "tribute" && p.A == Mine && p.B == g);
		bool flag7 = PactOf(Mine, g, "vassal") != null;
		Add("demand", 0, flag5 ? Loc.T("dip.already") : ((StrengthEdge(g) <= 0) ? Loc.T("dip.weaker") : null), hostile: true);
		Add("pay", 0, flag6 ? Loc.T("dip.already") : (flag ? Loc.T("dip.vendetta") : null));
		Add("vassal", 0, flag7 ? Loc.T("dip.already") : ((StrengthEdge(g) >= 0) ? Loc.T("dip.notstronger") : (flag ? Loc.T("dip.vendetta") : null)));
		Add("liege", 0, flag7 ? Loc.T("dip.already") : ((StrengthEdge(g) <= 10) ? Loc.T("dip.weaker") : (flag ? Loc.T("dip.vendetta") : null)));
		Add("bribe", S.BribeCost, null);
		(int, int) tuple = (HasGang ? SwapPair(g) : (0, 0));
		Add("swap", 0, (tuple.Item1 == 0) ? Loc.T("dip.noswap") : null, hostile: false, (tuple.Item1 != 0) ? ("(" + Map.AreaName(tuple.Item1) + " > " + Map.AreaName(tuple.Item2) + ")") : null);
		Add("business", Discount(5), (PactOf(Mine, g, "business") != null) ? Loc.T("dip.already") : (flag ? Loc.T("dip.vendetta") : null));
		string text2 = InfoToSell(g);
		Add("sellinfo", 0, (text2 == null) ? Loc.T("dip.noinfo") : null, hostile: false, (text2 != null) ? ("— " + S.Find(text2)?.Name) : null);
		Add("ransom", 0, (!D.Prisoners.Any((Prisoner p) => p.Gang == g)) ? Loc.T("dip.noprisoner") : null);
		Add("vendetta", 0, flag ? Loc.T("dip.already") : (flag3 ? Loc.T("dip.peacefirst") : null), hostile: true);
		Add("betray", 0, (!flag2) ? Loc.T("dip.allyonly") : null, hostile: true);
		Add("cancel", 0, (!flag6 && !flag7) ? Loc.T("dip.nothingtocancel") : null, hostile: true);
		return list;
		DiploOption Add(string id, int cost, string why, bool hostile = false, string extra = null)
		{
			DiploOption diploOption = new DiploOption
			{
				Id = id,
				Cost = cost,
				Hostile = hostile
			};
			diploOption.Chance = Accept(g, id);
			diploOption.Why = common ?? why;
			if (diploOption.Why == null && cost > 0 && myRes < cost)
			{
				diploOption.Why = Loc.T("dip.nores");
			}
			if (diploOption.Why == null)
			{
				float num = DiploCooldownLeft(g, id);
				if (num > 0f)
				{
					diploOption.Why = string.Format("{0} {1} {2}", Loc.T("act.cooldown"), Math.Ceiling(num / 60f), Loc.T("set.min"));
				}
			}
			diploOption.Label = Loc.T("dip." + id) + ((extra != null) ? (" " + extra) : "");
			list.Add(diploOption);
			return diploOption;
		}
	}

	public string Act(string g, string action)
	{
		DiploOption diploOption = Options(g).FirstOrDefault((DiploOption x) => x.Id == action);
		Gang gang = S.Find(g);
		if (diploOption == null || gang == null || diploOption.Why != null)
		{
			return diploOption?.Why;
		}
		D.DiploLast[g + "|" + action] = Now;
		if (diploOption.Cost > 0)
		{
			Map.SpendResources(Mine, diploOption.Cost, S);
		}
		bool flag = diploOption.Chance < 0 || rnd.Next(100) < diploOption.Chance;
		bool flag2 = HasEffect(g, "hook") && diploOption.Chance >= 0;
		if (flag2)
		{
			D.Effects.RemoveAll((Effect e) => e.Gang == g && e.Kind == "hook");
		}
		string text;
		switch (action)
		{
		case "truce":
			if (!flag)
			{
				text = Loc.T("dip.refused");
				break;
			}
			AddPact("truce", Mine, g, S.TruceMinutes);
			Stats.Add("pacts", 1L);
			text = string.Format("{0} {1:0} {2}", Loc.T("dip.truce.ok"), S.TruceMinutes, Loc.T("set.min"));
			break;
		case "nap":
			if (!flag)
			{
				text = Loc.T("dip.refused");
				break;
			}
			AddPact("nap", Mine, g, S.PactMinutes);
			Stats.Add("pacts", 1L);
			text = string.Format("{0} {1:0} {2}", Loc.T("dip.nap.ok"), S.PactMinutes, Loc.T("set.min"));
			break;
		case "alliance":
			if (!flag)
			{
				text = Loc.T("dip.refused");
				AddOpinion(g, Mine, "op.refusedally", -5f, 5f);
				break;
			}
			AddPact("alliance", Mine, g, 0f);
			AddAuthority(3f);
			Stats.Add("pacts", 1L);
			Stats.Add("alliances", 1L);
			text = Loc.T("dip.alliance.ok");
			break;
		case "joint":
		{
			string text2 = JointTarget(g);
			text = ((flag && text2 != null) ? (gw.Wars.StartWar(g, text2) ? (Loc.T("dip.joint.ok") + " " + S.Find(text2)?.Name) : Loc.T("dip.joint.fail")) : Loc.T("dip.refused"));
			break;
		}
		case "borrow":
		{
			WarState engaged = gw.Wars.Engaged;
			if (!flag || engaged == null)
			{
				text = Loc.T("dip.refused");
				break;
			}
			string targetGang = ((engaged.Attacker == Mine) ? engaged.Defender : engaged.Attacker);
			gw.Ai.StartSquad(g, Map.DistrictZones(engaged.District), 6, hostileToPlayer: false, targetGang);
			text = Loc.T("dip.borrow.ok");
			break;
		}
		case "demand":
			if (!flag)
			{
				AddOpinion(g, Mine, "op.demanded", -15f, 3f);
				AddEffect(g, "cb", 60f);
				text = Loc.T("dip.demand.no");
			}
			else
			{
				AddPact("tribute", g, Mine, 0f, S.TributeAmount);
				AddAuthority(4f);
				text = string.Format("{0} {1}", Loc.T("dip.demand.ok"), S.TributeAmount);
			}
			break;
		case "pay":
			AddPact("tribute", Mine, g, 0f, S.TributeAmount);
			text = string.Format("{0} {1}", Loc.T("dip.pay.ok"), S.TributeAmount);
			break;
		case "vassal":
			if (!flag)
			{
				text = Loc.T("dip.refused");
				break;
			}
			AddPact("vassal", Mine, g, 0f);
			AddAuthority(-5f);
			text = string.Format("{0} {1}%", Loc.T("dip.vassal.ok"), S.VassalShare);
			break;
		case "liege":
			if (!flag)
			{
				text = Loc.T("dip.refused");
				AddOpinion(g, Mine, "op.demanded", -10f, 3f);
			}
			else
			{
				AddPact("vassal", g, Mine, 0f);
				AddAuthority(6f);
				text = Loc.T("dip.liege.ok");
			}
			break;
		case "bribe":
		{
			float num5 = (float)S.BribeOpinion * (HasTrait(g, "greedy") ? 1.5f : ((HasTrait(g, "honest") || HasTrait(g, "oldschool")) ? 0.5f : 1f));
			AddOpinion(g, Mine, "op.gifts", num5, 3f);
			text = string.Format("{0} +{1:0}", Loc.T("dip.bribe.ok"), num5);
			break;
		}
		case "swap":
			var (num, num2) = SwapPair(g);
			if (!flag || num == 0)
			{
				text = Loc.T("dip.refused");
				break;
			}
			quietOwnership = true;
			try
			{
				gw.Ai.ReleaseDistrict(num);
				gw.Ai.ReleaseDistrict(num2);
				Map.SetDistrictOwner(num, g);
				Map.SetDistrictOwner(num2, Mine);
			}
			finally
			{
				quietOwnership = false;
			}
			gw.OnTerritoryChanged();
			text = Loc.T("dip.swap.ok") + " " + Map.AreaName(num2);
			break;
		case "business":
		{
			if (!flag)
			{
				text = Loc.T("dip.refused");
				break;
			}
			var (num6, districtB) = SwapPair(g);
			if (num6 == 0)
			{
				num6 = Map.DistrictsOf(Mine, S).FirstOrDefault();
				districtB = Map.DistrictsOf(g, S).FirstOrDefault();
			}
			Pact pact = AddPact("business", Mine, g, 0f);
			pact.DistrictA = num6;
			pact.DistrictB = districtB;
			text = string.Format("{0} +{1}", Loc.T("dip.business.ok"), S.BusinessIncome);
			break;
		}
		case "sellinfo":
		{
			string about = InfoToSell(g);
			if (!flag || about == null)
			{
				text = Loc.T("dip.refused");
				break;
			}
			int num4 = Map.GiveResources(Mine, 10, S);
			AddOpinion(g, Mine, "op.usefulinfo", 5f, 3f);
			AddEffect(g, "intel", 30f);
			D.Effects.RemoveAll((Effect e) => e.Gang == about && e.Kind == "intel");
			if (rnd.Next(100) < 30)
			{
				AddOpinion(about, Mine, "op.soldout", -20f, 3f);
			}
			text = string.Format("+{0} {1}", num4, Loc.T("eco.res"));
			break;
		}
		case "ransom":
		{
			Prisoner prisoner = D.Prisoners.First((Prisoner p) => p.Gang == g);
			D.Prisoners.Remove(prisoner);
			int num3 = Map.DrainResources(g, 12, S);
			Map.GiveResources(Mine, num3, S);
			AddOpinion(g, Mine, "op.ransom", 10f, 3f);
			text = string.Format("{0}: +{1} {2}", prisoner.Name, num3, Loc.T("eco.res"));
			break;
		}
		case "vendetta":
			AddPact("vendetta", Mine, g, 0f);
			Stats.Add("vendettas", 1L);
			AddAuthority(2f);
			AddOpinion(g, Mine, "op.vendetta", -20f, 1f);
			text = Loc.T("dip.vendetta.ok");
			break;
		case "betray":
			BreakWord(Mine, g);
			text = (gw.Wars.StartWar(Mine, g) ? Loc.T("dip.betray.ok") : Loc.T("dip.betray.nowar"));
			break;
		case "cancel":
			foreach (Pact item in D.Pacts.Where((Pact p) => p.A == Mine && p.B == g && (p.Kind == "tribute" || p.Kind == "vassal")).ToList())
			{
				D.Pacts.Remove(item);
			}
			AddOpinion(g, Mine, "op.stoppedpaying", -25f, 3f);
			text = Loc.T("dip.cancel.ok");
			break;
		default:
			return null;
		}
		if (flag2)
		{
			text = text + "  (" + Loc.T("dip.hookused") + ")";
		}
		Chronicle(Loc.T("dip." + action) + ": " + gang.Name + " — " + text, gang.Color);
		Dirty();
		Toast.Show(Loc.T("dip." + action), gang.Name, Col.Rgb(gang.Color), text);
		return text;
	}

	public EventDef EventById(string id)
	{
		return Events.FirstOrDefault((EventDef e) => e.Id == id);
	}

	private static void LoadEvents()
	{
		if (Events.Count > 0)
		{
			return;
		}
		try
		{
			using (Stream stream = typeof(Politics).Assembly.GetManifestResourceStream("events.txt"))
			{
				using StreamReader streamReader = new StreamReader(stream, Encoding.UTF8);
				EventDef eventDef = null;
				string text;
				while ((text = streamReader.ReadLine()) != null)
				{
					text = text.Trim();
					if (text.Length == 0 || text.StartsWith("#"))
					{
						continue;
					}
					string[] array = (from x in text.Split('|')
						select x.Trim()).ToArray();
					switch (array[0])
					{
					case "@":
					{
						eventDef = new EventDef
						{
							Id = array[1],
							Weight = ((array.Length > 2 && int.TryParse(array[2], out var result)) ? result : 10)
						};
						if (array.Length > 3)
						{
							eventDef.Conds = array[3].Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries).ToList();
						}
						Events.Add(eventDef);
						break;
					}
					case "T":
						if (eventDef != null)
						{
							eventDef.TitleEn = array[1];
							eventDef.TitleRu = array[2];
						}
						break;
					case "X":
						if (eventDef != null)
						{
							eventDef.TextEn = array[1];
							eventDef.TextRu = array[2];
						}
						break;
					case "O":
						eventDef?.Options.Add(new EventOption
						{
							En = array[1],
							Ru = array[2],
							Effects = ((array.Length > 3) ? array[3] : "")
						});
						break;
					}
				}
			}
			Events.RemoveAll((EventDef e) => e.Options.Count == 0 || e.TitleEn == null || e.TextEn == null);
			Log.Write($"Politics events: {Events.Count}.");
		}
		catch (Exception ex)
		{
			Log.Write("Politics events failed to load: " + ex.Message);
		}
	}

	private void TickEvents()
	{
		if (!HasGang)
		{
			return;
		}
		foreach (PendingEvent item in D.Pending.Where((PendingEvent p) => Now - p.At > S.EventExpireMinutes * 60f).ToList())
		{
			EventDef eventDef = EventById(item.Id);
			if (eventDef != null)
			{
				Resolve(item, eventDef.Options.Count - 1, timedOut: true);
			}
			else
			{
				D.Pending.Remove(item);
			}
		}
		if (D.NextEvent <= 0f)
		{
			D.NextEvent = Now + S.EventIntervalMinutes * 60f;
		}
		if (!(Now < D.NextEvent))
		{
			D.NextEvent = Now + S.EventIntervalMinutes * 60f * (0.8f + 0.4f * (float)rnd.NextDouble());
			if (D.Pending.Count < 3 && rnd.Next(100) < S.EventChance)
			{
				FireEvent(null);
			}
		}
	}

	public bool FireEvent(string id)
	{
		if (!HasGang || D.Pending.Count >= 3)
		{
			return false;
		}
		List<string> list = (from g in S.Gangs
			where g.Id != Mine && !g.Eliminated && Map.DistrictsOf(g.Id, S).Count > 0
			select g.Id).ToList();
		if (list.Count == 0)
		{
			return false;
		}
		List<EventDef> list2 = (from e in Events.Where(delegate(EventDef e)
			{
				if (id != null)
				{
					if (!(id == "*"))
					{
						return e.Id == id;
					}
					return true;
				}
				float value;
				return !D.EventLast.TryGetValue(e.Id, out value) || Now - value > 3600f;
			})
			where D.Pending.All((PendingEvent p) => p.Id != e.Id)
			select e).ToList();
		while (list2.Count > 0)
		{
			int val = list2.Sum((EventDef e) => e.Weight);
			int num = rnd.Next(Math.Max(1, val));
			EventDef eventDef = list2.First();
			foreach (EventDef item in list2)
			{
				num -= item.Weight;
				if (num < 0)
				{
					eventDef = item;
					break;
				}
			}
			list2.Remove(eventDef);
			PendingEvent pendingEvent = Build(eventDef, list);
			if (pendingEvent != null)
			{
				D.Pending.Add(pendingEvent);
				D.EventLast[eventDef.Id] = Now;
				Dirty();
				Gang gang = S.Find(pendingEvent.Gang);
				Toast.Show(Loc.T("ev.new"), Format(eventDef.Title, pendingEvent), Col.Rgb(gang?.Color ?? 16729685), Loc.T("ev.new.note"), "event");
				return true;
			}
		}
		return false;
	}

	public bool FireEventFor(string id, string gang)
	{
		if (!HasGang || D.Pending.Count >= 3 || gang == Mine) return false;
		Gang gg = S.Find(gang);
		if (gg == null || gg.Eliminated || Map.DistrictsOf(gang, S).Count == 0) return false;
		EventDef def = EventById(id);
		if (def == null || D.Pending.Any((PendingEvent p) => p.Id == id)) return false;
		if (D.EventLast.TryGetValue(id, out float last) && Now - last < 1200f) return false;
		List<string> list = (from g in S.Gangs
			where g.Id != Mine && !g.Eliminated && Map.DistrictsOf(g.Id, S).Count > 0
			select g.Id).ToList();
		PendingEvent pe = Build(def, list, gang);
		if (pe == null) return false;
		D.Pending.Add(pe);
		D.EventLast[id] = Now;
		Dirty();
		Toast.Show(Loc.T("ev.new"), Format(def.Title, pe), Col.Rgb(gg.Color), Loc.T("ev.new.note"), "event");
		return true;
	}

	private PendingEvent Build(EventDef def, List<string> gangs, string only = null)
	{
		List<int> list = Map.DistrictsOf(Mine, S);
		foreach (string g in gangs.Where((string x) => only == null || x == only).OrderBy((string _) => rnd.Next()))
		{
			PendingEvent pe = new PendingEvent
			{
				Id = def.Id,
				Gang = g,
				At = Now
			};
			if (list.Count > 0)
			{
				pe.District = list[rnd.Next(list.Count)];
			}
			if (D.Council.Count > 0)
			{
				pe.Councillor = D.Council[rnd.Next(D.Council.Count)].Id;
			}
			if (def.Conds.Contains("g2") || def.Conds.Contains("g2neighbor") || (def.TextEn + def.TitleEn).Contains("{g2}"))
			{
				List<string> list2 = gangs.Where((string x) => x != g && (!def.Conds.Contains("g2neighbor") || Borders(x, g))).ToList();
				if (list2.Count == 0)
				{
					continue;
				}
				pe.Gang2 = list2[rnd.Next(list2.Count)];
			}
			if (def.Conds.All((string c) => Cond(c, pe)))
			{
				return pe;
			}
		}
		return null;
	}

	private bool Cond(string c, PendingEvent pe)
	{
		string g = pe.Gang;
		string[] array = c.Split(':');
		int result;
		int num = ((array.Length > 1 && int.TryParse(array[array.Length - 1], out result)) ? result : 0);
		switch (array[0])
		{
		case "neighbor":
			return Borders(Mine, g);
		case "notneighbor":
			return !Borders(Mine, g);
		case "strong":
			return TotalOf(g) > TotalOf(Mine);
		case "weak":
			return TotalOf(g) < TotalOf(Mine);
		case "gang":
			return g == array[1];
		case "ally":
			return PactOf(Mine, g, "alliance") != null;
		case "peace":
			return AtPeace(Mine, g);
		case "nopeace":
			return !AtPeace(Mine, g);
		case "truce":
			return PactOf(Mine, g, "truce") != null;
		case "tributepay":
			return D.Pacts.Any((Pact p) => p.Kind == "tribute" && p.A == Mine && p.B == g);
		case "council":
			return pe.Councillor != null;
		case "world":
			return S.WorldTerritories;
		case "prisoner":
			return D.Prisoners.Any((Prisoner p) => p.Gang == g);
		case "g2neighbor":
		case "g2":
			return pe.Gang2 != null;
		case "mydistricts":
			return Map.DistrictsOf(Mine, S).Count >= num;
		case "auth":
			return D.Authority >= (float)num;
		case "noauth":
			return D.Authority < (float)num;
		case "trait":
			return HasTrait(g, array[1]);
		case "money":
			return Wallet.Money >= num;
		case "res":
			return TotalOf(Mine) >= num;
		case "ophi":
			return Opinion(g, Mine) >= num;
		case "oplo":
			return Opinion(g, Mine) <= -num;
		case "war":
			return Map.Wars.Any((WarState w) => w.Attacker == g || w.Defender == g);
		case "myallyexists":
			return D.Pacts.Any((Pact p) => p.Kind == "alliance" && p.Has(Mine));
		case "aimafia":
			return AiMafia.Is(g);
		case "mymafia":
			return GssiLife.Reputation.IsMafiaOrDon();
		case "smallgang":
			return AiMafia.IsSmall(g);
		default:
			return true;
		}
	}

	public string Format(string text, PendingEvent pe)
	{
		if (text == null)
		{
			return "";
		}
		Gang gang = S.Find(pe.Gang);
		Gang gang2 = ((pe.Gang2 != null) ? S.Find(pe.Gang2) : null);
		Councillor councillor = ((pe.Councillor != null) ? CouncillorById(pe.Councillor) : null);
		Prisoner prisoner = D.Prisoners.FirstOrDefault((Prisoner p) => p.Gang == pe.Gang);
		return text.Replace("{g}", gang?.Name ?? "?").Replace("{g2}", gang2?.Name ?? "?").Replace("{l}", LeaderOf(pe.Gang)?.Name ?? "?")
			.Replace("{l2}", LeaderOf(pe.Gang2)?.Name ?? "?")
			.Replace("{d}", (pe.District != 0) ? Map.AreaName(pe.District) : "?")
			.Replace("{c}", councillor?.Name ?? "?")
			.Replace("{cr}", (councillor != null) ? Loc.T("cr." + councillor.Role) : "?")
			.Replace("{p}", prisoner?.Name ?? "?");
	}

	public string OptionBlocked(EventOption o)
	{
		string[] array = o.Effects.Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
		foreach (string text in array)
		{
			if (text.StartsWith("need:"))
			{
				string[] array2 = text.Split(':');
				int result;
				int num = ((array2.Length > 2 && int.TryParse(array2[2], out result)) ? result : 0);
				if (array2[1] == "res" && TotalOf(Mine) < num)
				{
					return Loc.T("dip.nores");
				}
				if (array2[1] == "money" && Wallet.Money < num)
				{
					return Loc.T("trade.nomoney");
				}
			}
		}
		return null;
	}

	public string Describe(string fx, PendingEvent pe)
	{
		List<string> list = new List<string>();
		Walk(fx, pe, apply: false, list);
		return string.Join(",  ", list.Where((string p) => p.Length > 0));
	}

	public void Resolve(PendingEvent pe, int option, bool timedOut = false)
	{
		EventDef eventDef = EventById(pe.Id);
		D.Pending.Remove(pe);
		Dirty();
		if (eventDef == null || option < 0 || option >= eventDef.Options.Count)
		{
			return;
		}
		EventOption eventOption = eventDef.Options[option];
		if (!timedOut && OptionBlocked(eventOption) != null)
		{
			D.Pending.Add(pe);
			return;
		}
		List<string> list = new List<string>();
		Walk(eventOption.Effects, pe, apply: true, list);
		if (!timedOut)
		{
			Stats.Add("events", 1L);
		}
		string text = string.Join(",  ", list.Where((string p) => p.Length > 0));
		Gang gang = S.Find(pe.Gang);
		Chronicle(Format(eventDef.Title, pe) + ": " + Format(eventOption.Text, pe) + (timedOut ? (" (" + Loc.T("ev.timeout") + ")") : ""), gang?.Color ?? 16729685);
		Toast.Show(Format(eventDef.Title, pe), Format(eventOption.Text, pe), Col.Rgb(gang?.Color ?? 16729685), (text.Length > 0) ? text : null);
	}

	private void Walk(string fx, PendingEvent pe, bool apply, List<string> parts)
	{
		int num = 0;
		while (num < fx.Length)
		{
			if (fx[num] == ' ')
			{
				num++;
			}
			else if (fx[num] == '?')
			{
				int i;
				for (i = num + 1; i < fx.Length && char.IsDigit(fx[i]); i++)
				{
				}
				int result;
				int num2 = (int.TryParse(fx.Substring(num + 1, i - num - 1), out result) ? result : 50);
				string text = Group(fx, ref i);
				string text2 = ((i < fx.Length && fx[i] == '(') ? Group(fx, ref i) : "");
				if (apply)
				{
					Walk((rnd.Next(100) < num2) ? text : text2, pe, apply: true, parts);
				}
				else
				{
					List<string> list = new List<string>();
					Walk(text, pe, apply: false, list);
					List<string> list2 = new List<string>();
					Walk(text2, pe, apply: false, list2);
					parts.Add(string.Format("{0}%: {1}", num2, string.Join(", ", list)) + ((list2.Count > 0) ? ("  /  " + Loc.T("fx.else") + ": " + string.Join(", ", list2)) : ""));
				}
				num = i;
			}
			else
			{
				int num3 = fx.IndexOf(' ', num);
				if (num3 < 0)
				{
					num3 = fx.Length;
				}
				parts.Add(Token(fx.Substring(num, num3 - num), pe, apply));
				num = num3;
			}
		}
	}

	private static string Group(string s, ref int j)
	{
		while (j < s.Length && s[j] == ' ')
		{
			j++;
		}
		if (j >= s.Length || s[j] != '(')
		{
			return "";
		}
		int num = 0;
		int num2 = j + 1;
		while (j < s.Length)
		{
			if (s[j] == '(')
			{
				num++;
			}
			else if (s[j] == ')' && --num == 0)
			{
				j++;
				return s.Substring(num2, j - num2 - 1);
			}
			j++;
		}
		return s.Substring(num2);
	}

	private string Signed(int v)
	{
		if (v <= 0)
		{
			return v.ToString();
		}
		return "+" + v;
	}

	private string Token(string t, PendingEvent pe, bool apply)
	{
		string g = pe.Gang;
		string gang = pe.Gang2;
		string text = S.Find(g)?.Name ?? "?";
		string text2 = ((gang == null) ? "?" : (S.Find(gang)?.Name ?? "?"));
		string reason = Format(EventById(pe.Id)?.Title ?? "event", pe);
		int num = t.IndexOfAny(new char[2] { '+', '-' });
		if (num > 0 && !t.Contains(":") && int.TryParse(t.Substring(num), out var result))
		{
			switch (t.Substring(0, num))
			{
			case "res":
				if (apply)
				{
					if (result > 0)
					{
						Map.GiveResources(Mine, result, S);
					}
					else
					{
						Map.DrainResources(Mine, -result, S);
					}
				}
				return Loc.T("fx.res") + " " + Signed(result);
			case "gres":
				if (apply)
				{
					if (result > 0)
					{
						Map.GiveResources(g, result, S);
					}
					else
					{
						Map.DrainResources(g, -result, S);
					}
				}
				return Loc.T("fx.res") + " " + text + " " + Signed(result);
			case "dist":
				if (apply && pe.District != 0)
				{
					Map.AdjustResources(pe.District, result);
				}
				return ((pe.District != 0) ? Map.AreaName(pe.District) : "?") + " " + Signed(result);
			case "op":
				if (apply)
				{
					AddOpinion(g, Mine, reason, result, 3f);
				}
				return Loc.T("fx.op") + " " + text + " " + Signed(result);
			case "op2":
				if (apply && gang != null)
				{
					AddOpinion(gang, Mine, reason, result, 3f);
				}
				return Loc.T("fx.op") + " " + text2 + " " + Signed(result);
			case "opall":
				if (apply)
				{
					AddOpinionAll(Mine, reason, result, 3f);
				}
				return Loc.T("fx.opall") + " " + Signed(result);
			case "opgg2":
				if (apply && gang != null)
				{
					AddOpinion(g, gang, reason, result, 3f);
					AddOpinion(gang, g, reason, result, 3f);
				}
				return text + " / " + text2 + " " + Signed(result);
			case "auth":
				if (apply)
				{
					AddAuthority(result);
				}
				return Loc.T("fx.auth") + " " + Signed(result);
			case "loy":
			{
				Councillor councillor2 = ((pe.Councillor != null) ? CouncillorById(pe.Councillor) : null);
				if (apply && councillor2 != null)
				{
					councillor2.Loyalty = Math.Max(0f, Math.Min(100f, councillor2.Loyalty + (float)result));
				}
				return Loc.T("fx.loy") + " " + councillor2?.Name + " " + Signed(result);
			}
			case "loyall":
				if (apply)
				{
					foreach (Councillor item in D.Council)
					{
						item.Loyalty = Math.Max(0f, Math.Min(100f, item.Loyalty + (float)result));
					}
				}
				return Loc.T("fx.loyall") + " " + Signed(result);
			case "skill":
			{
				Councillor councillor = ((pe.Councillor != null) ? CouncillorById(pe.Councillor) : null);
				if (apply && councillor != null)
				{
					councillor.Skill = Math.Max(1, Math.Min(5, councillor.Skill + result));
				}
				return Loc.T("fx.skill") + " " + councillor?.Name + " " + Signed(result);
			}
			case "money":
				if (apply)
				{
					Wallet.Money = Math.Max(0, Wallet.Money + result);
				}
				return "$" + Signed(result);
			default:
				return "";
			}
		}
		string[] p = t.Split(':');
		int result2;
		int num2 = ((p.Length > 1 && int.TryParse(p[1], out result2)) ? result2 : 0);
		switch (p[0])
		{
		case "need":
			return "";
		case "war":
			if (apply)
			{
				gw.Wars.StartWar(g, Mine);
			}
			return Loc.T("fx.war") + " " + text;
		case "war2":
			if (apply && gang != null)
			{
				gw.Wars.StartWar(gang, g);
			}
			return text2 + " > " + text;
		case "attack":
			if (apply)
			{
				gw.Wars.StartWar(Mine, g);
			}
			return Loc.T("fx.attack") + " " + text;
		case "truce":
			if (apply && PactOf(Mine, g, "truce") == null)
			{
				AddPact("truce", Mine, g, num2);
			}
			return string.Format("{0} {1} {2}", Loc.T("dip.truce"), num2, Loc.T("set.min"));
		case "nap":
			if (apply && PactOf(Mine, g, "nap") == null)
			{
				AddPact("nap", Mine, g, num2);
			}
			return string.Format("{0} {1} {2}", Loc.T("dip.nap"), num2, Loc.T("set.min"));
		case "tribpay":
			if (apply)
			{
				AddPact("tribute", Mine, g, 0f, num2);
			}
			return string.Format("{0} {1}", Loc.T("fx.tribpay"), num2);
		case "tribget":
			if (apply)
			{
				AddPact("tribute", g, Mine, 0f, num2);
			}
			return string.Format("{0} {1}", Loc.T("fx.tribget"), num2);
		case "ally":
			if (apply && PactOf(Mine, g, "alliance") == null)
			{
				AddPact("alliance", Mine, g, 0f);
				AddAuthority(2f);
				Stats.Add("pacts", 1L);
				Stats.Add("alliances", 1L);
			}
			return "союз: " + text;
		case "liege":
			if (apply && !D.Pacts.Any((Pact x) => x.Kind == "vassal" && x.A == g && x.B == Mine))
			{
				AddPact("vassal", g, Mine, 0f);
				AddAuthority(3f);
			}
			return text + " — ваш вассал";
		case "split":
		{
			if (apply)
			{
				var (splitMine, splitTheirs) = SwapPair(g);
				if (splitMine != 0)
				{
					quietOwnership = true;
					try
					{
						gw.Ai.ReleaseDistrict(splitMine);
						gw.Ai.ReleaseDistrict(splitTheirs);
						Map.SetDistrictOwner(splitMine, g);
						Map.SetDistrictOwner(splitTheirs, Mine);
					}
					finally
					{
						quietOwnership = false;
					}
					gw.OnTerritoryChanged();
				}
			}
			return "раздел районов";
		}
		case "trait":
		{
			Leader leader = LeaderOf(g);
			if (apply && leader != null && p.Length > 1)
			{
				leader.Traits.RemoveAll((string x) => Traits.Clashes(x, p[1]));
				leader.Traits.Add(p[1]);
			}
			return text + ": " + Loc.T("tr." + ((p.Length > 1) ? p[1] : ""));
		}
		case "newleader":
			if (apply)
			{
				NewLeader(g, "pol.newleader.event");
			}
			return Loc.T("fx.newleader") + " " + text;
		case "newleader2":
			if (apply && gang != null)
			{
				NewLeader(gang, "pol.newleader.event");
			}
			return Loc.T("fx.newleader") + " " + text2;
		case "peff":
		{
			int result4;
			int num4 = ((p.Length > 2 && int.TryParse(p[2], out result4)) ? result4 : 30);
			int result5;
			int value = ((p.Length > 3 && int.TryParse(p[3], out result5)) ? result5 : 0);
			if (apply)
			{
				AddEffect(Mine, p[1], num4, value);
			}
			return string.Format("{0} {1} {2}", Loc.T("eff." + p[1]), num4, Loc.T("set.min"));
		}
		case "geff":
		{
			int result3;
			int num3 = ((p.Length > 2 && int.TryParse(p[2], out result3)) ? result3 : 30);
			if (apply)
			{
				AddEffect(g, p[1], num3);
			}
			return text + ": " + Loc.T("eff." + p[1]);
		}
		case "prisoner":
			if (apply)
			{
				D.Prisoners.Add(new Prisoner
				{
					Gang = g,
					Name = Traits.Name(rnd, g)
				});
			}
			return Loc.T("fx.prisoner") + " (" + text + ")";
		case "freeprisoner":
		{
			Prisoner prisoner = D.Prisoners.FirstOrDefault((Prisoner x) => x.Gang == g);
			if (apply && prisoner != null)
			{
				D.Prisoners.Remove(prisoner);
			}
			return Loc.T("fx.freeprisoner");
		}
		case "cand":
			if (apply)
			{
				AddCandidate();
			}
			return Loc.T("fx.cand");
		case "fire":
		{
			Councillor councillor3 = ((pe.Councillor != null) ? CouncillorById(pe.Councillor) : null);
			if (apply && councillor3 != null)
			{
				D.Council.Remove(councillor3);
			}
			return Loc.T("fx.fire") + " " + councillor3?.Name;
		}
		case "hitmen":
			if (apply && !gw.Hitmen.Active)
			{
				gw.Hitmen.Start();
			}
			return Loc.T("fx.hitmen");
		default:
			return "";
		}
	}

	public static string RankName(int r)
	{
		r = Math.Max(0, Math.Min(9, r));
		string family = GssiLife.Reputation.MafiaRankName(r);
		if (family != null) return family;
		return Loc.T((r == 9 && Difficulty.S != null && Difficulty.S.WorldTerritories) ? "rank.9w" : ("rank." + r));
	}

	private void TickRank()
	{
		if (HasGang)
		{
			int rank = Rank;
			if (rank > D.Rank)
			{
				Gang gang = S.Find(Mine);
				Toast.Show(Loc.T("rank.up"), RankName(rank), new Col(242, 197, 17), gang?.Name);
				Chronicle(Loc.T("rank.up") + ": " + RankName(rank), 15910161);
			}
			if (rank != D.Rank)
			{
				D.Rank = rank;
				Dirty();
			}
			Stats.Max("rank", rank + 1);
			if (!D.FinaleShown && TerritoryShare >= 99.999f)
			{
				D.FinaleShown = true;
				Stats.Add("finale", 1L);
				Stats.Add("finale." + Difficulty.Current, 1L);
				Chronicle(Loc.T("fin.title"), 15910161);
				Save();
				this.FinaleReached?.Invoke();
			}
		}
	}

	public List<SchemeOption> SchemeOptions(string target)
	{
		List<SchemeOption> list = new List<SchemeOption>();
		Gang gang = S.Find(target);
		if (gang == null || target == Mine)
		{
			return list;
		}
		int num = (HasGang ? TotalOf(Mine) : 0);
		SchemeDef[] schemeDefs = SchemeDefs;
		foreach (SchemeDef def in schemeDefs)
		{
			SchemeOption schemeOption = new SchemeOption
			{
				Def = def,
				Cost = def.Cost,
				Minutes = Math.Max(1, def.Minutes * S.SchemeTime / 100)
			};
			schemeOption.Success = Math.Max(5, Math.Min(95, def.Success + SuccessBonus(def, target)));
			schemeOption.Discovery = Math.Max(5, Math.Min(95, def.Discovery + DiscoveryBonus(target)));
			if (!HasGang)
			{
				schemeOption.Why = Loc.T("gw.pickgang");
			}
			else if (gang.Eliminated || Map.DistrictsOf(target, S).Count == 0)
			{
				schemeOption.Why = Loc.T("dip.gone");
			}
			else if (PlayerSchemes.Count() >= 3)
			{
				schemeOption.Why = Loc.T("sch.max");
			}
			else if (PlayerSchemes.Any((Scheme s) => s.Target == target && s.Kind == def.Id))
			{
				schemeOption.Why = Loc.T("sch.running");
			}
			else if (def.Id == "assassinate" && Assassination != null)
			{
				schemeOption.Why = Loc.T("sch.running");
			}
			else if (def.Id == "frame" && FrameVictim(target) == null)
			{
				schemeOption.Why = Loc.T("sch.noneighbour");
			}
			else if (def.Id == "discord" && !D.Pacts.Any((Pact p) => p.Has(target) && !p.Has(Mine) && p.Kind != "vendetta"))
			{
				schemeOption.Why = Loc.T("sch.nopacts");
			}
			else if (num < schemeOption.Cost)
			{
				schemeOption.Why = Loc.T("dip.nores");
			}
			list.Add(schemeOption);
		}
		return list;
	}

	private int SuccessBonus(SchemeDef def, string target)
	{
		float num = CouncilSkill("spymaster") * 3f + (float)S.SchemeSuccessBonus;
		if (def.Social)
		{
			num += CouncilSkill("envoy") * 2f;
		}
		if (HasTrait(target, "paranoid"))
		{
			num -= 15f;
		}
		if (HasTrait(target, "schemer"))
		{
			num -= 5f;
		}
		if (HasTrait(target, "drunk") || HasTrait(target, "addict"))
		{
			num += 10f;
		}
		if (HasEffect(target, "informant"))
		{
			num += 10f;
		}
		return (int)Math.Round(num);
	}

	private int DiscoveryBonus(string target)
	{
		float num = (float)S.SchemeDiscoveryBonus - CouncilSkill("spymaster") * 3f;
		if (HasTrait(target, "paranoid"))
		{
			num += 20f;
		}
		if (HasTrait(target, "lazy") || HasTrait(target, "drunk"))
		{
			num -= 10f;
		}
		return (int)Math.Round(num);
	}

	private string FrameVictim(string target)
	{
		return (from x in S.Gangs
			where x.Id != target && x.Id != Mine && !x.Eliminated && Borders(x.Id, target)
			select x.Id).FirstOrDefault();
	}

	public string StartScheme(string target, string kind)
	{
		SchemeOption schemeOption = SchemeOptions(target).FirstOrDefault((SchemeOption x) => x.Def.Id == kind);
		if (schemeOption == null || schemeOption.Why != null)
		{
			return schemeOption?.Why;
		}
		Map.SpendResources(Mine, schemeOption.Cost, S);
		D.Schemes.Add(new Scheme
		{
			Kind = kind,
			Owner = Mine,
			Target = target,
			Target2 = ((kind == "frame") ? FrameVictim(target) : null),
			Start = Now,
			End = Now + (float)schemeOption.Minutes * 60f,
			Success = schemeOption.Success,
			Discovery = schemeOption.Discovery
		});
		Dirty();
		Gang gang = S.Find(target);
		Toast.Show(Loc.T("sch.started"), Loc.T("sch." + kind), Col.Rgb(gang?.Color ?? 16777215), string.Format("{0} — {1} {2}", gang?.Name, schemeOption.Minutes, Loc.T("set.min")));
		return null;
	}

	public void CancelScheme(Scheme s)
	{
		D.Schemes.Remove(s);
		Dirty();
	}

	private void TickSchemes()
	{
		foreach (Scheme item in D.Schemes.Where((Scheme s) => Now >= s.End).ToList())
		{
			D.Schemes.Remove(item);
			Dirty();
			if (S.Find(item.Target) != null)
			{
				if (item.Owner == Mine)
				{
					FinishPlayerScheme(item);
				}
				else
				{
					FinishAiScheme(item);
				}
			}
		}
	}

	private void FinishPlayerScheme(Scheme s)
	{
		Gang gang = S.Find(s.Target);
		bool num = rnd.Next(100) < s.Success;
		bool flag = rnd.Next(100) < s.Discovery;
		string text = Loc.T("sch." + s.Kind);
		string text2;
		if (!num)
		{
			text2 = Loc.T("sch.failed");
			if (flag)
			{
				text2 = text2 + ". " + Discovered(s);
			}
			Toast.Show(text, gang.Name, Theme.Accent, text2);
			Chronicle(text + ": " + gang.Name + " — " + text2, gang.Color);
			return;
		}
		switch (s.Kind)
		{
		case "assassinate":
			StartAssassination(s.Target, flag);
			return;
		case "frame":
			if (s.Target2 != null && S.Find(s.Target2) != null)
			{
				AddOpinion(s.Target2, s.Target, "op.framed", -40f, 3f);
				gw.Wars.StartWar(s.Target2, s.Target);
				text2 = S.Find(s.Target2).Name + " > " + gang.Name;
			}
			else
			{
				text2 = Loc.T("sch.fizzled");
			}
			break;
		case "informant":
			AddEffect(s.Target, "informant", 60f);
			text2 = Loc.T("sch.informant.ok");
			break;
		case "spy":
			AddEffect(s.Target, "intel", 60f);
			text2 = Loc.T("sch.spy.ok");
			break;
		case "sabotage":
		{
			List<int> list = Map.DistrictsOf(s.Target, S);
			if (list.Count == 0)
			{
				text2 = Loc.T("sch.fizzled");
				break;
			}
			int d = list.OrderByDescending(Map.Resources).First();
			Map.AdjustResources(d, -15);
			text2 = Map.AreaName(d) + " -15";
			break;
		}
		case "arson":
			AddEffect(s.Target, "cars", 60f);
			text2 = Loc.T("sch.arson.ok");
			break;
		case "cops":
			AddEffect(s.Target, "cops", 60f);
			Map.DrainResources(s.Target, 5, S);
			text2 = Loc.T("sch.cops.ok");
			break;
		case "blackmail":
			AddEffect(s.Target, "hook", 120f);
			text2 = Loc.T("sch.blackmail.ok");
			break;
		case "poison":
			AddEffect(s.Target, "poison", 30f);
			text2 = Loc.T("sch.poison.ok");
			break;
		case "mutiny":
			NewLeader(s.Target, "pol.coup");
			if (!flag)
			{
				AddOpinion(s.Target, Mine, "op.helpedcoup", 15f, 1f);
			}
			text2 = Loc.T("pol.newleader") + ": " + LeaderOf(s.Target)?.Name;
			break;
		case "rob":
		{
			int amount = Map.DrainResources(s.Target, 20, S);
			int num2 = Map.GiveResources(Mine, amount, S);
			text2 = string.Format("+{0} {1}", num2, Loc.T("eco.res"));
			break;
		}
		case "discord":
		{
			Pact pact = D.Pacts.FirstOrDefault((Pact x) => x.Has(s.Target) && !x.Has(Mine) && x.Kind != "vendetta");
			if (pact == null)
			{
				text2 = Loc.T("sch.fizzled");
				break;
			}
			D.Pacts.Remove(pact);
			string text3 = pact.Other(s.Target);
			AddOpinion(s.Target, text3, "op.discord", -30f, 3f);
			AddOpinion(text3, s.Target, "op.discord", -30f, 3f);
			text2 = gang.Name + " / " + S.Find(text3)?.Name;
			break;
		}
		case "bribecouncil":
			AddEffect(s.Target, "bribed", 60f);
			AddEffect(s.Target, "intel", 60f);
			text2 = Loc.T("sch.bribecouncil.ok");
			break;
		default:
			text2 = "";
			break;
		}
		Stats.Add("schemesok", 1L);
		if (flag)
		{
			text2 = text2 + ". " + Discovered(s);
		}
		else
		{
			AddAuthority(1f);
		}
		Toast.Show(text, gang.Name, Col.Rgb(gang.Color), text2);
		Chronicle(text + ": " + gang.Name + " — " + text2, gang.Color);
	}

	private string Discovered(Scheme s)
	{
		float value = (HasTrait(s.Target, "oldschool") ? (-45) : (-30));
		AddOpinion(s.Target, Mine, "op.scheme", value, 3f);
		AddAuthority(-5f);
		Stats.Add("schemesfound", 1L);
		return Loc.T("sch.discovered");
	}

	private void AiSchemes()
	{
		if (!HasGang)
		{
			return;
		}
		foreach (Gang g2 in S.Gangs.Where((Gang g) => g.Id != Mine && !g.Eliminated && Map.DistrictsOf(g.Id, S).Count > 0))
		{
			if (D.Schemes.Any((Scheme s) => s.Owner == g2.Id))
			{
				continue;
			}
			bool flag = HasEffect(g2.Id, "leak");
			if ((flag || (HasTrait(g2.Id, "schemer") && Opinion(g2.Id, Mine) < 0) || Opinion(g2.Id, Mine) <= -60) && !HasTrait(g2.Id, "oldschool") && (!AtPeace(g2.Id, Mine) || !HasTrait(g2.Id, "honest")) && rnd.Next(100) < S.AiSchemeChance)
			{
				string text = AiKinds[rnd.Next(AiKinds.Length)];
				D.Schemes.Add(new Scheme
				{
					Kind = text,
					Owner = g2.Id,
					Target = Mine,
					Start = Now,
					End = Now + (float)(4 + rnd.Next(4)) * 60f,
					Success = (flag ? 75 : 55)
				});
				Dirty();
				if ((float)rnd.Next(100) < CouncilSkill("spymaster") * 10f)
				{
					Toast.Show(Loc.T("sch.ai.rumour"), g2.Name, Col.Rgb(g2.Color), Loc.T("sch." + text));
				}
				break;
			}
		}
	}

	private void FinishAiScheme(Scheme s)
	{
		Gang gang = S.Find(s.Owner);
		if (gang == null || !HasGang || s.Target != Mine)
		{
			return;
		}
		string text = Loc.T("sch." + s.Kind);
		if ((float)rnd.Next(100) < 15f + CouncilSkill("spymaster") * 12f)
		{
			AddAuthority(2f);
			AddOpinion(Mine, gang.Id, "op.scheme", -20f, 3f);
			Toast.Show(Loc.T("sch.ai.foiled"), gang.Name, Col.Rgb(gang.Color), text);
			Chronicle(Loc.T("sch.ai.foiled") + ": " + gang.Name + " — " + text, gang.Color);
		}
		else
		{
			if (rnd.Next(100) >= s.Success)
			{
				return;
			}
			string text2;
			switch (s.Kind)
			{
			case "sabotage":
			{
				List<int> list = Map.DistrictsOf(Mine, S);
				if (list.Count == 0)
				{
					return;
				}
				int d = list.OrderByDescending(Map.Resources).First();
				Map.AdjustResources(d, -10);
				text2 = Map.AreaName(d) + " -10";
				break;
			}
			case "rob":
			{
				int num = Map.DrainResources(Mine, 12, S);
				Map.GiveResources(gang.Id, num, S);
				text2 = string.Format("-{0} {1}", num, Loc.T("eco.res"));
				break;
			}
			case "arson":
				AddEffect(Mine, "cars", 30f);
				text2 = Loc.T("sch.ai.arson");
				break;
			default:
				AddEffect(Mine, "cops", 30f);
				text2 = Loc.T("sch.ai.cops");
				break;
			}
			Toast.Show(Loc.T("sch.ai.hit"), gang.Name, Col.Rgb(gang.Color), text + ": " + text2);
			Chronicle(Loc.T("sch.ai.hit") + ": " + gang.Name + " — " + text + ": " + text2, gang.Color);
		}
	}

	private void StartAssassination(string gang, bool exposed)
	{
		List<int> list = Map.DistrictsOf(gang, S);
		if (list.Count != 0)
		{
			int num = list.OrderByDescending(Map.Resources).First();
			Vector2 vector = Map.DistrictCenter(num);
			AssassinationState assassinationState = new AssassinationState
			{
				Gang = gang,
				District = num,
				Exposed = exposed,
				EndsAt = GSSI.Ui.Ui.Time + S.AssassinMinutes * 60f,
				Spot = new Vector3(vector.X, vector.Y, 0f)
			};
			assassinationState.Blip = BlipReg.Add(Function.Call<int>(Hash.ADD_BLIP_FOR_COORD, vector.X, vector.Y, 0f));
			Function.Call(Hash.SET_BLIP_SPRITE, assassinationState.Blip, 303);
			Function.Call(Hash.SET_BLIP_COLOUR, assassinationState.Blip, 1);
			Function.Call(Hash.SET_BLIP_ROUTE, assassinationState.Blip, true);
			new Blip(assassinationState.Blip).Name = Loc.T("sch.assassinate");
			Assassination = assassinationState;
			Gang gang2 = S.Find(gang);
			Toast.Show(Loc.T("sch.hit.found"), LeaderOf(gang)?.Name ?? gang2.Name, Col.Rgb(gang2.Color), string.Format("{0} — {1:0} {2}", Map.AreaName(num), S.AssassinMinutes, Loc.T("set.min")));
		}
	}

	private void TickMission(Ped player)
	{
		AssassinationState assassination = Assassination;
		if (assassination == null || player == null || !player.Exists())
		{
			return;
		}
		if (player.IsDead)
		{
			EndAssassination(killed: false, Loc.T("act.dead"));
		}
		else if (S.Find(assassination.Gang) == null || Map.DistrictsOf(assassination.Gang, S).Count == 0)
		{
			EndAssassination(killed: false, Loc.T("sch.fizzled"));
		}
		else if (GSSI.Ui.Ui.Time > assassination.EndsAt)
		{
			EndAssassination(killed: false, Loc.T("sch.hit.gone"));
		}
		else if (assassination.Leader == null)
		{
			if (player.Position.DistanceTo2D(assassination.Spot) > 120f)
			{
				return;
			}
			Gang gang = S.Find(assassination.Gang);
			Leader leader = LeaderOf(assassination.Gang);
			assassination.Spot = GangAi.FindGround(new Vector2(assassination.Spot.X, assassination.Spot.Y), player.Position.Z);
			if (assassination.Spot == Vector3.Zero)
			{
				assassination.Spot = player.Position + player.ForwardVector * 40f;
			}
			Model m = ModelCatalog.ToModel(leader?.Model ?? "g_m_m_chiboss_01");
			if (!Spawn.Known(m) || !Spawn.Load(m))
			{
				m = new Model("g_m_m_chiboss_01");
			}
			if (!Spawn.Load(m))
			{
				EndAssassination(killed: false, Loc.T("sch.fizzled"));
				return;
			}
			assassination.Leader = Spawn.Ped(m, assassination.Spot);
			m.MarkAsNoLongerNeeded();
			if (assassination.Leader == null || !assassination.Leader.Exists())
			{
				EndAssassination(killed: false, Loc.T("sch.fizzled"));
				return;
			}
			gw.Ai.SetupGangPed(assassination.Leader, gang);
			Function.Call(Hash.SET_PED_MAX_HEALTH, assassination.Leader, 400);
			Function.Call(Hash.SET_ENTITY_HEALTH, assassination.Leader, 400);
			assassination.Leader.Armor = 100;
			assassination.Leader.AddBlip();
			if (assassination.Leader.AttachedBlip != null)
			{
				assassination.Leader.AttachedBlip.Color = BlipColor.Red;
				assassination.Leader.AttachedBlip.Name = leader?.Name ?? "Leader";
			}
			for (int i = 0; i < 4; i++)
			{
				float num = (float)i * (float)Math.PI / 2f;
				Ped ped = gw.Ai.SpawnGangPed(gang, assassination.Spot + new Vector3((float)Math.Cos(num) * 2.5f, (float)Math.Sin(num) * 2.5f, 0f));
				if (!(ped == null))
				{
					assassination.Guards.Add(ped);
					Function.Call(Hash.TASK_GUARD_CURRENT_POSITION, ped, 6f, 6f, true);
				}
			}
			if (assassination.Exposed)
			{
				foreach (Ped guard in assassination.Guards)
				{
					guard.Task.Combat(player);
				}
			}
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, assassination.Leader, "WORLD_HUMAN_SMOKING", 0, true);
			new Blip(assassination.Blip).Delete();
			assassination.Blip = 0;
		}
		else if (!assassination.Leader.Exists() || assassination.Leader.IsDead)
		{
			EndAssassination(killed: true, null);
		}
		else
		{
			if (!(assassination.Leader.Position.DistanceTo(player.Position) < 40f) || !Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, assassination.Leader, player, true))
			{
				return;
			}
			foreach (Ped item in assassination.Guards.Where((Ped x) => x.Exists() && !x.IsDead))
			{
				item.Task.Combat(player);
			}
		}
	}

	private void EndAssassination(bool killed, string why)
	{
		AssassinationState assassination = Assassination;
		if (assassination == null)
		{
			return;
		}
		Assassination = null;
		if (assassination.Blip != 0)
		{
			new Blip(assassination.Blip).Delete();
		}
		if (assassination.Leader != null && assassination.Leader.Exists())
		{
			assassination.Leader.AttachedBlip?.Delete();
			assassination.Leader.MarkAsNoLongerNeeded();
		}
		foreach (Ped guard in assassination.Guards)
		{
			if (guard.Exists())
			{
				guard.MarkAsNoLongerNeeded();
			}
		}
		Gang gang = S.Find(assassination.Gang);
		if (gang == null)
		{
			return;
		}
		if (!killed)
		{
			Toast.Show(Loc.T("sch.assassinate"), gang.Name, Theme.Accent, why);
			Chronicle(Loc.T("sch.assassinate") + ": " + gang.Name + " — " + why, gang.Color);
			return;
		}
		string obj = LeaderOf(assassination.Gang)?.Name;
		D.LeaderKills.Add(assassination.Gang);
		Stats.Add("leaderskilled", 1L);
		NewLeader(assassination.Gang, "pol.leaderkilled");
		gw.Hitmen.QueueRevenge(assassination.Gang);
		AddAuthority(8f);
		string text = obj + " †";
		if (assassination.Exposed || rnd.Next(100) < 30)
		{
			AddOpinion(assassination.Gang, Mine, "op.killedleader", -60f, 1f);
			AddOpinionAll(Mine, "op.killer", -15f, 1f);
			gw.Wars.StartWar(assassination.Gang, Mine);
			text = text + ". " + Loc.T("sch.discovered");
		}
		Toast.Show(Loc.T("sch.hit.done"), gang.Name, Col.Rgb(gang.Color), text);
		Chronicle(Loc.T("sch.hit.done") + ": " + gang.Name + " — " + text, gang.Color);
	}

	public void AbortMission()
	{
		if (Assassination != null)
		{
			EndAssassination(killed: false, Loc.T("act.cancelled"));
		}
	}
}
