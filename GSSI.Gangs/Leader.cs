using System.Collections.Generic;
using System.Runtime.Serialization;

namespace GSSI.Gangs;

[DataContract]
public class Leader
{
	[DataMember(Order = 0)]
	public string Name;

	[DataMember(Order = 1)]
	public string Model;

	[DataMember(Order = 2)]
	public List<string> Traits = new List<string>();

	[DataMember(Order = 3)]
	public float Since;
}
