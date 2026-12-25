using System.Runtime.Serialization;
using GTA.Math;

namespace GSSI.Gangs;

[DataContract]
public class Tag
{
	[DataMember(Order = 0)]
	public float X;

	[DataMember(Order = 0)]
	public float Y;

	[DataMember(Order = 0)]
	public float Z;

	[DataMember(Order = 1)]
	public float NX;

	[DataMember(Order = 1)]
	public float NY;

	[DataMember(Order = 1)]
	public float NZ;

	[DataMember(Order = 2)]
	public string Gang;

	[DataMember(Order = 3)]
	public int District;

	[DataMember(Order = 4)]
	public int Seed;

	public Vector3 Pos => new Vector3(X, Y, Z);

	public Vector3 Normal => new Vector3(NX, NY, NZ);
}
