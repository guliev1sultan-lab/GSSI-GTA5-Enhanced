using System.Runtime.Serialization;

namespace GSSI.Gangs;

[DataContract]
public class PendingEvent
{
	[DataMember(Order = 0)]
	public string Id;

	[DataMember(Order = 1)]
	public string Gang;

	[DataMember(Order = 2)]
	public string Gang2;

	[DataMember(Order = 3)]
	public int District;

	[DataMember(Order = 4)]
	public string Councillor;

	[DataMember(Order = 5)]
	public float At;
}
