using System.Drawing;
using GssiMenus;
using GssiMenus.Menus;
using GssiMenus.Elements;

namespace GssiLife;

internal static class HelperStyle
{
	internal static readonly Color Gold = Color.FromArgb(255, 242, 179, 76);
	internal const float MenuWidth = 520f;

	internal static void Apply(NativeMenu m, string name)
	{
		m.Width = MenuWidth;
		m.Banner = new ScaledRectangle(PointF.Empty, new SizeF(0, 96)) { Color = Gold };
		m.BannerText.Color = Color.FromArgb(255, 24, 18, 6);
		m.Name = name;

	}

	internal static string Cut(string s, int max)
	{
		if (string.IsNullOrEmpty(s) || s.Length <= max) return s ?? "";
		return s.Substring(0, max - 2).TrimEnd() + "..";
	}
}
