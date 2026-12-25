using GSSI.Core;

namespace GSSI.Gangs;

public class EventOption
{
	public string En;

	public string Ru;

	public string Effects;

	public string Text
	{
		get
		{
			if (!Loc.IsRussian)
			{
				return En;
			}
			return Ru;
		}
	}
}
