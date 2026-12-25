using System.Collections.Generic;
using System.Runtime.Serialization;

namespace GSSI.Gangs;

[DataContract]
public class CrewFile
{
	[DataMember(Order = 0)]
	public List<Friend> Friends = new List<Friend>();

	[DataMember(Order = 1)]
	public int NextId = 1;
}
