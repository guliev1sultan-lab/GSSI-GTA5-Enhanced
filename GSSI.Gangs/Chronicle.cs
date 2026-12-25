using System.Runtime.Serialization;

namespace GSSI.Gangs;

[DataContract]
public class Chronicle
{
	[DataMember(Order = 0)]
	public float At;

	[DataMember(Order = 1)]
	public string Text;

	[DataMember(Order = 2)]
	public int Color;
}
