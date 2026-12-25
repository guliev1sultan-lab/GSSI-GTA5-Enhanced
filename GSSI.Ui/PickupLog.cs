using System.Collections.Generic;
using GSSI.Items;

namespace GSSI.Ui;

public static class PickupLog
{
	private class Entry
	{
		public ItemDef Item;

		public int Count;

		public float At;
	}

	private const float Life = 4f;

	private static readonly List<Entry> entries = new List<Entry>();

	public static void Add(ItemDef item)
	{
		Entry entry = ((entries.Count > 0) ? entries[entries.Count - 1] : null);
		if (entry != null && entry.Item == item && Ui.Time - entry.At < 2f)
		{
			entry.Count++;
			entry.At = Ui.Time;
			return;
		}
		entries.Add(new Entry
		{
			Item = item,
			Count = 1,
			At = Ui.Time
		});
		if (entries.Count > 6)
		{
			entries.RemoveAt(0);
		}
	}

	public static void Draw()
	{
		entries.RemoveAll((Entry e) => Ui.Time - e.At > 4f);
		float num = 648f;
		for (int num2 = entries.Count - 1; num2 >= 0; num2--)
		{
			Entry entry = entries[num2];
			float num3 = Ui.Time - entry.At;
			float num4 = ((num3 < 0.2f) ? (num3 / 0.2f) : ((num3 > 3.2f) ? ((4f - num3) / 0.8f) : 1f));
			Col col = ItemCatalog.Color(entry.Item.Rarity);
			string s = entry.Item.Name + ((entry.Count > 1) ? $"  x{entry.Count}" : "");
			float num5 = Gfx.TextWidth(s, 0.4f) + 30f + 56f;
			float num6 = 44f;
			float num7 = (Gfx.VW - num5) / 2f;
			Gfx.Rect(num7, num, num5, num6, Theme.Panel.WithAlpha((int)(190f * num4)));
			Gfx.Rect(num7, num + num6 - 3f, num5, 3f, col.WithAlpha((int)(255f * num4)));
			Gfx.TextMid("+", num7 + 52f, num + num6 / 2f - 1f, 0.42f, Theme.Text.WithAlpha((int)(255f * num4)));
			Gfx.TextMid(s, num7 + 72f, num + num6 / 2f - 1f, 0.4f, col.WithAlpha((int)(255f * num4)));
			Icons.Draw(entry.Item.Id, num7 + 8f, num + 4f, 36f, num4);
			num -= num6 + 6f;
		}
	}
}
