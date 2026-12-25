using System.Runtime.Serialization;

namespace GSSI.Gangs;

[DataContract]
public class Scheme
{
	[DataMember(Order = 0)]
	public string Kind;

	[DataMember(Order = 1)]
	public string Owner;

	[DataMember(Order = 2)]
	public string Target;

	[DataMember(Order = 3)]
	public string Target2;

	[DataMember(Order = 4)]
	public float Start;

	[DataMember(Order = 5)]
	public float End;

	[DataMember(Order = 6)]
	public int Success;

	[DataMember(Order = 7)]
	public int Discovery;
}
