using GTA.Math;

namespace GssiLife;

internal struct ClubPed
{
	public bool Female;

	public int Activity;

	public Vector3 Position;

	public float Heading;

	public ClubPed(bool female, int activity, Vector3 position, float heading)
	{
		Female = female;
		Activity = activity;
		Position = position;
		Heading = heading;
	}
}
