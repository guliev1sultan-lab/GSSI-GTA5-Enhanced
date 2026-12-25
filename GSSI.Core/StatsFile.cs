using System.Collections.Generic;
using System.Runtime.Serialization;

namespace GSSI.Core;

[DataContract]
public class StatsFile
{
	[DataMember(Order = 0)]
	public Dictionary<string, long> Counters = new Dictionary<string, long>();

	[DataMember(Order = 1)]
	public Dictionary<string, string> Earned = new Dictionary<string, string>();
}
