using GSSI.Core;

namespace GSSI.Items;

public class TraderDef
{
	public string Id;

	public string NameEn;

	public string NameRu;

	public string Model;

	public string Name
	{
		get
		{
			if (!Loc.IsRussian)
			{
				return NameEn;
			}
			return NameRu;
		}
	}
}
