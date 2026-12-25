using System.Runtime.Serialization;

namespace GSSI.Gangs;

[DataContract]
public class OpinionMod
{
	[DataMember(Order = 0)]
	public string From;

	[DataMember(Order = 1)]
	public string To;

	[DataMember(Order = 2)]
	public string Reason;

	[DataMember(Order = 3)]
	public float Value;

	[DataMember(Order = 4)]
	public float Decay;
}
