namespace GssiLife;

public sealed class BusinessState
{
	public string Id = "";

	public string Category = "";

	public bool Owned;

	public bool Active;

	public int Location = -1;

	public long Safe;

	public int Supplies;

	public int Stock;

	public int Staff;

	public int EquipmentLevel;

	public int SecurityLevel;

	public int InteriorStyle;

	public int Decor;

	public int GarageLevel;

	public bool PersonalQuarters;

	public long PaidPrice;

	public long ProgressMs;

	internal BusinessState Copy()
	{
		return (BusinessState)MemberwiseClone();
	}
}
