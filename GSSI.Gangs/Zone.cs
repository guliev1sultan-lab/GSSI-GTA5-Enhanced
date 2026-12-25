using System.Runtime.Serialization;
using GTA.Math;

namespace GSSI.Gangs;

[DataContract]
public class Zone
{
	[DataMember(Order = 0)]
	public int Id;

	[DataMember(Order = 1)]
	public float X1;

	[DataMember(Order = 2)]
	public float Y1;

	[DataMember(Order = 3)]
	public float X2;

	[DataMember(Order = 4)]
	public float Y2;

	[DataMember(Order = 5)]
	public string Gang = "";

	[DataMember(Order = 6)]
	public bool World;

	[DataMember(Order = 7)]
	public int District;

	[DataMember(Order = 8)]
	public string Code = "";

	public float Area => (X2 - X1) * (Y2 - Y1);

	public Vector2 Center => new Vector2((X1 + X2) / 2f, (Y1 + Y2) / 2f);

	public bool Contains(float x, float y)
	{
		if (x >= X1 && x < X2 && y >= Y1)
		{
			return y < Y2;
		}
		return false;
	}
}
