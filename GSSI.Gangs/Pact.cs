using System.Runtime.Serialization;

namespace GSSI.Gangs;

[DataContract]
public class Pact
{
	[DataMember(Order = 0)]
	public string Kind;

	[DataMember(Order = 1)]
	public string A;

	[DataMember(Order = 2)]
	public string B;

	[DataMember(Order = 3)]
	public float Until;

	[DataMember(Order = 4)]
	public int Amount;

	[DataMember(Order = 5)]
	public int DistrictA;

	[DataMember(Order = 6)]
	public int DistrictB;

	[DataMember(Order = 7)]
	public float Since;

	public bool Has(string g)
	{
		if (!(A == g))
		{
			return B == g;
		}
		return true;
	}

	public string Other(string g)
	{
		if (!(A == g))
		{
			return A;
		}
		return B;
	}
}
