using System.Collections.Generic;
using System.Runtime.Serialization;

namespace GSSI.Gangs;

[DataContract]
public class GraffitiFile
{
	[DataMember(Order = 0)]
	public int Cans;

	[DataMember(Order = 1)]
	public List<Tag> Tags = new List<Tag>();

	[DataMember(Order = 2)]
	public List<int> Seeded = new List<int>();

	[DataMember(Order = 3)]
	public int AuthHour = -1;

	[DataMember(Order = 4)]
	public float AuthGiven;
}
