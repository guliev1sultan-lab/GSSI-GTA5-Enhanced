using GSSI.Core;

namespace GSSI.Items;

public class ItemDef
{
	public string Id;

	public ItemCategory Category;

	public Rarity Rarity;

	public int Price;

	public string Use;

	public string NameEn;

	public string NameRu;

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

	public bool Usable => RpActions.Has(UseKey);

	public string UseKey
	{
		get
		{
			if (!string.IsNullOrEmpty(Use))
			{
				return Use.Split('@')[0];
			}
			return null;
		}
	}

	public string UseProp
	{
		get
		{
			if (Use == null || !Use.Contains("@"))
			{
				return null;
			}
			return Use.Substring(Use.IndexOf('@') + 1);
		}
	}
}
