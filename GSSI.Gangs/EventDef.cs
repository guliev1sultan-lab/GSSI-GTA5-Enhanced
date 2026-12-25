using System.Collections.Generic;
using GSSI.Core;

namespace GSSI.Gangs;

public class EventDef
{
	public string Id;

	public int Weight = 10;

	public List<string> Conds = new List<string>();

	public string TitleEn;

	public string TitleRu;

	public string TextEn;

	public string TextRu;

	public readonly List<EventOption> Options = new List<EventOption>();

	public string Title
	{
		get
		{
			if (!Loc.IsRussian)
			{
				return TitleEn;
			}
			return TitleRu;
		}
	}

	public string Body
	{
		get
		{
			if (!Loc.IsRussian)
			{
				return TextEn;
			}
			return TextRu;
		}
	}
}
