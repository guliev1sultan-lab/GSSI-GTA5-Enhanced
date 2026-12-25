using System.Collections.Generic;
using System.Runtime.Serialization;

namespace GSSI.Jobs;

[DataContract]
public class SkinFile
{
	[DataMember(Order = 0)]
	public bool Enabled;

	[DataMember(Order = 1)]
	public string Model;

	[DataMember(Order = 2)]
	public string Base;

	[DataMember(Order = 3)]
	public int[] Drawable = new int[12];

	[DataMember(Order = 3)]
	public int[] Texture = new int[12];

	[DataMember(Order = 3)]
	public int[] Palette = new int[12];

	[DataMember(Order = 4)]
	public int[] Prop = new int[8];

	[DataMember(Order = 4)]
	public int[] PropTexture = new int[8];

	[DataMember(Order = 5)]
	public bool HasOutfit;

	[DataMember(Order = 6)]
	public List<string> Recent = new List<string>();

	[DataMember(Order = 7)]
	public Dictionary<string, int[]> Looks = new Dictionary<string, int[]>();
}
