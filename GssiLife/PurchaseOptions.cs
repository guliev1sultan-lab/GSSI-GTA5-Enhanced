using System.Collections.Generic;

namespace GssiLife;

public sealed class PurchaseOptions
{
	public int InteriorStyle;

	public int Decor;

	public int GarageLevel;

	public int Staff;

	public int EquipmentLevel;

	public int SecurityLevel;

	public bool PersonalQuarters;

	public readonly Dictionary<string, string> Data = new Dictionary<string, string>();
}
