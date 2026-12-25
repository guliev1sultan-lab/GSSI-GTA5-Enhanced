using System.Collections.Generic;
using System.Runtime.Serialization;

namespace GSSI.Property;

[DataContract]
public class OwnedProperty
{
	[DataMember(Order = 0)]
	public int Id;

	[DataMember(Order = 1)]
	public List<StoredCar> Cars = new List<StoredCar>();
}
