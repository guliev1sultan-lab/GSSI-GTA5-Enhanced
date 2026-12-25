using GTA.Math;

namespace GssiLife;

internal struct WorkScene
{
	public int Activity;

	public Vector3 Origin;

	public float Heading;

	public WorkScene(int activity, Vector3 origin, float heading)
	{
		Activity = activity;
		Origin = origin;
		Heading = heading;
	}
}
