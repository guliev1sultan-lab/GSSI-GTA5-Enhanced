using System.Collections.Generic;
using System.Runtime.Serialization;

namespace GSSI.Gangs;

[DataContract]
public class TerritoryFile
{
	public const int CurrentVersion = 4;

	[DataMember(Order = 0)]
	public int Version;

	[DataMember(Order = 1)]
	public int Seed;

	[DataMember(Order = 2)]
	public List<Zone> Zones = new List<Zone>();

	[DataMember(Order = 3)]
	public List<WarState> Wars = new List<WarState>();

	[DataMember(Order = 4)]
	public List<DistrictData> Districts = new List<DistrictData>();

	[DataMember(Order = 5)]
	public bool WaterPruned;

	[DataMember(Order = 6)]
	public int WaterPass;
}
