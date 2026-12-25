using System.Runtime.Serialization;

namespace GSSI.Property;

[DataContract]
public class StoredCar
{
	[DataMember(Order = 0)]
	public int Slot;

	[DataMember(Order = 1)]
	public VehicleData Car;

	[DataMember(Order = 2)]
	public bool Out;
}
