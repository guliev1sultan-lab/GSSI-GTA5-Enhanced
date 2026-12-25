using GTA.Math;

namespace GSSI.Property;

public sealed class InteriorDef
{
	public readonly int Type;

	public readonly int Base;

	public readonly int Meta;

	public readonly Vector3 Origin;

	public readonly Vector3 BaseOrigin;

	public readonly float Heading;

	public readonly float BaseHeading;

	public InteriorDef(int type, Vector3 origin, float heading, int baseType, Vector3 baseOrigin, float baseHeading, int meta)
	{
		Type = type;
		Origin = origin;
		Heading = heading;
		Base = baseType;
		BaseOrigin = baseOrigin;
		BaseHeading = baseHeading;
		Meta = meta;
	}
}
