using System.Collections.Generic;
using System.Runtime.Serialization;

namespace GSSI.Property;

[DataContract]
public class RealEstateFile
{
	[DataMember(Order = 0)]
	public Dictionary<string, List<OwnedProperty>> Owned = new Dictionary<string, List<OwnedProperty>>();

	[DataMember(Order = 1)]
	public int? PricePercent;

	[DataMember(Order = 2)]
	public bool? Enabled;
}
