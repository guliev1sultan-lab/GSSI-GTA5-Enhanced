namespace GssiLife;

internal struct CashPile
{
	public readonly float X;

	public readonly float Y;

	public readonly float Z;

	public readonly float Rot;

	public readonly int Model;

	public CashPile(float x, float y, float z, float rot, int model)
	{
		X = x;
		Y = y;
		Z = z;
		Rot = rot;
		Model = model;
	}
}
