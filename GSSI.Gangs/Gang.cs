using System.Collections.Generic;
using System.Runtime.Serialization;

namespace GSSI.Gangs;

[DataContract]
public class Gang
{
	[DataMember(Order = 0)]
	public string Id;

	[DataMember(Order = 1)]
	public string Name;

	[DataMember(Order = 2)]
	public int Color;

	[DataMember(Order = 3)]
	public bool Custom;

	[DataMember(Order = 4)]
	public List<string> Skins = new List<string>();

	[DataMember(Order = 5)]
	public List<string> HomeZones = new List<string>();

	[DataMember(Order = 6)]
	public List<string> WorldZones = new List<string>();

	[DataMember(Order = 7)]
	public List<string> Vehicles = new List<string>();

	[DataMember(Order = 8)]
	public bool Eliminated;

	[DataMember(Order = 9)]
	public float EliminatedAt;

	[DataMember(Order = 10)]
	public bool Mafia;

	[DataMember(Order = 11)]
	public string MafiaOrig;

	[DataMember(Order = 12)]
	public float MafiaSince;

	[DataMember(Order = 13)]
	public float MafiaLow;

	public const int MaxVehicles = 10;

	public int R => (Color >> 16) & 0xFF;

	public int G => (Color >> 8) & 0xFF;

	public int B => Color & 0xFF;
}
