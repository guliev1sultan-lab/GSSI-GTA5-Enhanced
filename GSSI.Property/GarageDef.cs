using GTA.Math;

namespace GSSI.Property;

public sealed class GarageDef
{
	public readonly int Size;

	public readonly Vector3 Spawn;

	public readonly Vector3 WalkExit;

	public readonly Vector3 CarExitA;

	public readonly Vector3 CarExitB;

	public readonly float SpawnHeading;

	public readonly SlotDef[] Slots;

	public Vector3 CarExit => (CarExitA + CarExitB) / 2f;

	public GarageDef(int size, Vector3 spawn, float spawnHeading, Vector3 walkExit, Vector3 carExitA, Vector3 carExitB, SlotDef[] slots)
	{
		Size = size;
		Spawn = spawn;
		SpawnHeading = spawnHeading;
		WalkExit = walkExit;
		CarExitA = carExitA;
		CarExitB = carExitB;
		Slots = slots;
	}
}
