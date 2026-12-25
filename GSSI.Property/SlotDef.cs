using GTA.Math;

namespace GSSI.Property;

public sealed class SlotDef
{
	public readonly Vector3 Pos;

	public readonly float Heading;

	public SlotDef(Vector3 pos, float heading)
	{
		Pos = pos;
		Heading = heading;
	}
}
