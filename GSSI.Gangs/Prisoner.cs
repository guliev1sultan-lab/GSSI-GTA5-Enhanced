using System.Runtime.Serialization;

namespace GSSI.Gangs;

[DataContract]
public class Prisoner
{
	[DataMember(Order = 0)]
	public string Gang;

	[DataMember(Order = 1)]
	public string Name;
}
