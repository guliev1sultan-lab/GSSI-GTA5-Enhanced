using GTA.Math;

namespace GSSI.Property;

public sealed class PropertyDef
{
	public readonly int Id;

	public readonly int Building;

	public readonly int Type;

	public readonly int GarageSize;

	public readonly int Category;

	public readonly int Price;

	public readonly int SiteSize;

	public readonly string Label;

	public readonly string DescLabel;

	public readonly string Badge;

	public readonly string Picture;

	public readonly Vector3 Door;

	public readonly Vector3 CarDoor;

	public bool GarageOnly => Category == 1;

	public string Name => Catalog.Text(Label);

	public PropertyDef(int id, string label, string desc, int building, int type, int garageSize, int category, int price, int siteSize, string badge, Vector3 door, Vector3 carDoor, string picture)
	{
		Picture = picture;
		Id = id;
		Label = label;
		DescLabel = desc;
		Building = building;
		Type = type;
		GarageSize = garageSize;
		Category = category;
		Price = price;
		SiteSize = siteSize;
		Badge = badge;
		Door = door;
		CarDoor = carDoor;
	}
}
