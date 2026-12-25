using System.Collections.Generic;
using System.Runtime.Serialization;

namespace GSSI.Gangs;

[DataContract]
public class DistrictData
{
	[DataMember(Order = 0)]
	public int Id;

	[DataMember(Order = 1)]
	public int Resources;

	[DataMember(Order = 2)]
	public List<string> Buildings;

	[DataMember(Order = 3)]
	public int StashRes;

	[DataMember(Order = 4)]
	public int StashMoney;
}
