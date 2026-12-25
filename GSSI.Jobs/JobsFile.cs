using System.Collections.Generic;
using System.Runtime.Serialization;

namespace GSSI.Jobs;

[DataContract]
public class JobsFile
{
	[DataMember(Order = 0)]
	public Dictionary<string, bool> Enabled = new Dictionary<string, bool>();

	[DataMember(Order = 1)]
	public Dictionary<string, bool> Bonus = new Dictionary<string, bool>();

	[DataMember(Order = 2)]
	public Dictionary<string, int> Best = new Dictionary<string, int>();

	[DataMember(Order = 3)]
	public int TrafficShare = 30;

	[DataMember(Order = 4)]
	public List<int> OnlineDriven = new List<int>();

	[DataMember(Order = 5)]
	public int? PedDensity;

	[DataMember(Order = 6)]
	public int? TrafficDensity;

	[DataMember(Order = 7)]
	public List<int> TrafficBlocked;
}
