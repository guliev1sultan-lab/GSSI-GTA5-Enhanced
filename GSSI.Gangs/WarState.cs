using System.Runtime.Serialization;

namespace GSSI.Gangs;

[DataContract]
public class WarState
{
	[DataMember(Order = 0)]
	public string Attacker;

	[DataMember(Order = 1)]
	public string Defender;

	[DataMember(Order = 2)]
	public int District;

	[DataMember(Order = 3)]
	public float EndsAt;

	[DataMember(Order = 4)]
	public bool Abandoned;
}
