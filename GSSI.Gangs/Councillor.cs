using System.Collections.Generic;
using System.Runtime.Serialization;

namespace GSSI.Gangs;

[DataContract]
public class Councillor
{
	[DataMember(Order = 0)]
	public string Role;

	[DataMember(Order = 1)]
	public string Name;

	[DataMember(Order = 2)]
	public string Model;

	[DataMember(Order = 3)]
	public List<string> Traits = new List<string>();

	[DataMember(Order = 4)]
	public int Skill;

	[DataMember(Order = 5)]
	public float Loyalty;

	[DataMember(Order = 6)]
	public string Id;
}
