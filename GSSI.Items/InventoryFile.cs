using System.Collections.Generic;
using System.Runtime.Serialization;

namespace GSSI.Items;

[DataContract]
public class InventoryFile
{
	[DataMember(Order = 0)]
	public List<InventoryEntry> Items = new List<InventoryEntry>();
}
