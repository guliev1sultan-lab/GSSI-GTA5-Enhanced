using System.Runtime.Serialization;

namespace GSSI.Gangs;

[DataContract]
public class Effect
{
	[DataMember(Order = 0)]
	public string Kind;

	[DataMember(Order = 1)]
	public string Gang;

	[DataMember(Order = 2)]
	public float Until;

	[DataMember(Order = 3)]
	public int Value;
}
