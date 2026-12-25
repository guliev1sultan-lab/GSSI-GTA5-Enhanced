using System.Collections.Generic;
using System.Runtime.Serialization;

namespace GSSI.Gangs;

[DataContract]
public class PoliticsData
{
	public const int CurrentVersion = 1;

	[DataMember(Order = 0)]
	public int Version = 1;

	[DataMember(Order = 1)]
	public Dictionary<string, Leader> Leaders = new Dictionary<string, Leader>();

	[DataMember(Order = 2)]
	public List<OpinionMod> Opinions = new List<OpinionMod>();

	[DataMember(Order = 3)]
	public List<Pact> Pacts = new List<Pact>();

	[DataMember(Order = 4)]
	public float Authority;

	[DataMember(Order = 5)]
	public List<Councillor> Council = new List<Councillor>();

	[DataMember(Order = 6)]
	public List<Councillor> Candidates = new List<Councillor>();

	[DataMember(Order = 7)]
	public float NextCandidates;

	[DataMember(Order = 8)]
	public List<Scheme> Schemes = new List<Scheme>();

	[DataMember(Order = 9)]
	public List<Effect> Effects = new List<Effect>();

	[DataMember(Order = 10)]
	public List<Prisoner> Prisoners = new List<Prisoner>();

	[DataMember(Order = 11)]
	public List<PendingEvent> Pending = new List<PendingEvent>();

	[DataMember(Order = 12)]
	public List<Chronicle> Log = new List<Chronicle>();

	[DataMember(Order = 13)]
	public Dictionary<string, float> EventLast = new Dictionary<string, float>();

	[DataMember(Order = 14)]
	public float NextEvent;

	[DataMember(Order = 15)]
	public float NextTenMinutes;

	[DataMember(Order = 16)]
	public Dictionary<string, float> DiploLast = new Dictionary<string, float>();

	[DataMember(Order = 17)]
	public bool Seeded;

	[DataMember(Order = 18)]
	public float NextNews;

	[DataMember(Order = 19)]
	public List<string> LeaderKills = new List<string>();

	[DataMember(Order = 20)]
	public int NextId = 1;

	[DataMember(Order = 21)]
	public Dictionary<string, float> PowerLast = new Dictionary<string, float>();

	[DataMember(Order = 22)]
	public List<string> PowersAnnounced = new List<string>();

	[DataMember(Order = 23)]
	public float UnlockLevel;

	[DataMember(Order = 24)]
	public int LossStreak;

	[DataMember(Order = 25)]
	public int Rank;

	[DataMember(Order = 26)]
	public bool FinaleShown;
}
