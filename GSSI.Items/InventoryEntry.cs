using System.Runtime.Serialization;

namespace GSSI.Items;

[DataContract]
public class InventoryEntry
{
	[DataMember(Order = 0)]
	public string Id;

	[DataMember(Order = 1)]
	public int Count;
}
