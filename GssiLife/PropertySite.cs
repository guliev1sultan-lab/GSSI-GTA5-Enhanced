using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class PropertySite
{
	private sealed class PictureRequest
	{
		internal int StartedAt;

		internal float Aspect;

		internal bool ReportedMissing;
	}

	private enum Category
	{
		Bunkers,
		Hangars,
		Offices,
		Mansions,
		Nightclubs,
		Clubhouses,
		AutoShops,
		Other
	}

	private const int PageSize = 6;

	private const uint Background = 1382681u;

	private const uint Panel = 2437170u;

	private const uint Accent = 1535575u;

	private readonly Dictionary<string, PictureRequest> textures = new Dictionary<string, PictureRequest>();

	private PlayerState state;

	private Action<PropertyOffer, PurchaseOptions> purchase;

	private Func<PropertyOffer, PurchaseOptions, PurchaseQuote> quote;

	private int page;

	private int selected = -1;

	private Category category;

	private int[] choices;

	private PropertyPurchaseOption[] selectedRows;

	private readonly List<PropertyOffer> otherOffers = new List<PropertyOffer>();

	private PurchaseOptions options;

	private PurchaseQuote confirmation;

	private bool priceChanged;

	private float mouseX;

	private float mouseY;

	private bool clicked;

	private int lastRow = -1;

	private int view;

	private static readonly string[] BunkerPictures = new string[11]
	{
		"MP_BNKR9", "MP_BNKR10", "MP_BNKR11", "MP_BNKR8", "MP_BNKR7", "MP_BNKR3", "MP_BNKR1", "MP_BNKR2", "MP_BNKR5", "MP_BNKR6",
		"MP_BNKR4"
	};

	private static readonly PropertyPurchaseOption[] NoOptions = new PropertyPurchaseOption[0];

	internal Action OpenMazeBank;

	internal bool Active => state != null;

	private int Count => category switch
	{
		Category.Hangars => HangarCatalog.Sites.Length,
		Category.Offices => OfficeCatalog.Names.Length,
		Category.Mansions => MansionCatalog.Sites.Length,
		Category.Nightclubs => NightclubCatalog.Sites.Length,
		Category.Clubhouses => ClubhouseCatalog.Addresses.Length,
		Category.AutoShops => AutoShopCatalog.Offers.Length,
		Category.Other => otherOffers.Count,
		_ => BunkerCatalog.Sites.Length,
	};

	internal void Open(PlayerState player, Func<PropertyOffer, PurchaseOptions, PurchaseQuote> pricing, Action<PropertyOffer, PurchaseOptions> buy)
	{
		state = player;
		quote = pricing;
		purchase = buy;
		selected = -1;
		confirmation = null;
		priceChanged = false;
		page = 0;
		category = Category.Bunkers;
		otherOffers.Clear();
		foreach (PropertyDef item in PropertyRegistry.All)
		{
			if (!SmokeOnlineRemoved.Enabled && item.Category == SmokeOnlineRemoved.Category) continue;
			for (int i = 0; i < item.Sites.Length; i++)
			{
				otherOffers.Add(item.Offer(i));
			}
		}
		otherOffers.Add(AcidCore.Offer());
	}

	internal void Tick()
	{
		if (!Active)
		{
			return;
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists() || character.IsDead)
		{
			Close();
			return;
		}
		Game.DisableAllControlsThisFrame();
		Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
		Function.Call(Hash.SET_MOUSE_CURSOR_THIS_FRAME);
		if (Pressed(200) || Pressed(202) || Pressed(238))
		{
			if (confirmation != null)
			{
				confirmation = null;
			}
			else if (selected >= 0)
			{
				selected = -1;
			}
			else
			{
				Close();
			}
			return;
		}
		mouseX = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 239);
		mouseY = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 240);
		clicked = Pressed(237) || Pressed(201);
		Rect(0f, 0f, 1f, 1f, 1382681u);
		uint color = ((category == Category.Mansions) ? 6047024u : ((category == Category.Offices) ? 1457766u : 1535575u));
		string text = ((category == Category.Mansions) ? "PRIX LUXURY" : ((category == Category.Offices) ? "DYNASTY 8 EXECUTIVE" : "MAZE BANK FORECLOSURES"));
		Rect(0f, 0f, 1f, 0.13f, color);
		Label(text, 0.06f, 0.035f, 0.58f);
		if (GroupBar()) return;
		if (Button("Закрыть", 0.84f, 0.033f, 0.1f, 0.06f))
		{
			Close();
		}

		else if (OpenMazeBank != null && selected < 0 && Button("Сайт как в онлайне", 0.64f, 0.033f, 0.19f, 0.06f))
		{
			GssiLog.Write("property site: open real maze bank site");
			Action open = OpenMazeBank;
			Close();
			open();
		}
		else if (selected < 0)
		{
			DrawCatalog();
		}
		else if (confirmation != null)
		{
			DrawConfirmation();
		}
		else
		{
			DrawProperty();
		}
	}

	private bool GroupBar()
	{
		string[] titles = { "Онлайн-бизнесы", "Сюжетные бизнесы", "Недвижимость (сюжет)" };
		for (int g = 0; g < 3; g++)
		{
			float x = 0.06f + g * 0.155f, y = 0.094f, w = 0.15f, h = 0.032f;
			Rect(x, y, w, h, g == 0 ? 1535575u : (Hover(x, y, w, h) ? 3424836u : 2437170u));
			Label(titles[g], x + 0.006f, y + 0.004f, 0.26f);
			if (g > 0 && Hit(x, y, w, h))
			{
				PlayerState st = state;
				GssiLog.Write("property site: group " + titles[g]);
				Close();
				MazeBankAllWindow.Open(g, st);
				return true;
			}
		}
		return false;
	}

	private void DrawCatalog()
	{
		CategoryTab("Бункеры", Category.Bunkers);
		CategoryTab("Ангары", Category.Hangars);
		CategoryTab("Офисы CEO", Category.Offices);
		CategoryTab("Клубы", Category.Nightclubs);
		CategoryTab("Клубхаусы", Category.Clubhouses);
		CategoryTab("Автосервисы", Category.AutoShops);
		CategoryTab("Другие", Category.Other);
		List<int> visible = Visible();
		for (int i = 0; i < 6; i++)
		{
			int vi = page * 6 + i;
			if (vi >= visible.Count)
			{
				break;
			}
			int num = visible[vi];
			PropertyOffer propertyOffer = Offer(num);
			float num2 = 0.07f + (float)(i % 3) * 0.295f;
			float num3 = 0.225f + (float)(i / 3) * 0.31f;
			Rect(num2, num3, 0.27f, 0.27f, 2437170u);
			Picture(num, num2, num3, 0.27f, 0.16f);
			Label(propertyOffer.Name, num2 + 0.012f, num3 + 0.168f, 0.32f);
			Label(Owned(num) ? "В собственности" : ("$" + propertyOffer.BasePrice.ToString("N0")), num2 + 0.012f, num3 + 0.216f, 0.3f);
			if (Hit(num2, num3, 0.27f, 0.27f))
			{
				selected = num;
				priceChanged = false;
				options = new PurchaseOptions();
				selectedRows = RowsFor(propertyOffer);
				choices = new int[selectedRows.Length];

				OwnerPicks.ApplyTo(propertyOffer.Category, options);
				for (int r = 0; r < selectedRows.Length; r++)
				{
					int c = OwnerPicks.Choice(propertyOffer.Category, selectedRows[r].Title);
					if (c >= 0 && c < selectedRows[r].Names.Length) choices[r] = c;
				}
				lastRow = -1;
				view = 0;
				return;
			}
		}
		if (page > 0 && Button("← Назад", 0.07f, 0.89f, 0.13f, 0.06f))
		{
			page--;
		}
		else if ((page + 1) * 6 < visible.Count && Button("Далее →", 0.8f, 0.89f, 0.13f, 0.06f))
		{
			page++;
		}
	}

	private void DrawProperty()
	{
		PropertyOffer propertyOffer = Offer(selected);
		if (Button("К списку", 0.07f, 0.15f, 0.13f, 0.055f))
		{
			selected = -1;
			return;
		}
		Label(propertyOffer.Name, 0.07f, 0.215f, 0.47f);
		if (Button("Снаружи", 0.07f, 0.268f, 0.09f, 0.035f)) view = 0;
		if (Button("Интерьер", 0.165f, 0.268f, 0.09f, 0.035f)) view = 1;
		if (lastRow >= 0 && Button("Вариант", 0.26f, 0.268f, 0.09f, 0.035f)) view = 2;
		Rect(0.07f, 0.31f, 0.42f, 0.39f, 3424836u);
		bool drawn = false;
		if (view == 2 && lastRow >= 0 && lastRow < selectedRows.Length)
		{
			drawn = SitePictures.Draw(SitePictures.Option(propertyOffer.Category, propertyOffer.Location, selectedRows[lastRow].Title, choices[lastRow], ChoiceOf), 0.07f, 0.31f, 0.42f, 0.39f);
			if (drawn) Label(selectedRows[lastRow].Title + ": " + selectedRows[lastRow].Names[choices[lastRow]], 0.075f, 0.665f, 0.28f);
		}
		if (!drawn && view >= 1) drawn = SitePictures.Draw(ListingPictures(selected, inside: true), 0.07f, 0.31f, 0.42f, 0.39f);
		if (!drawn) Picture(selected, 0.07f, 0.31f, 0.42f, 0.39f);
		Label("Цена объекта $" + propertyOffer.BasePrice.ToString("N0"), 0.07f, 0.72f, 0.35f);
		if (category == Category.Clubhouses)
		{
			Label(ClubhouseCatalog.Addresses[selected].Street, 0.07f, 0.765f, 0.31f);
		}
		if (Owned(selected))
		{
			Label("В собственности", 0.55f, 0.31f, 0.43f);
			return;
		}
		if (!SmallBusinesses.CanBuy(state, propertyOffer.Category))
		{
			Label("Сначала купите Hands On Car Wash", 0.55f, 0.31f, 0.35f);
			return;
		}
		PropertyPurchaseOption[] array = selectedRows;
		for (int i = 0; i < array.Length; i++)
		{
			bool flag = array.Length > 6;
			float num = 0.27f + (float)i * (flag ? 0.057f : 0.075f);
			float y = num + (flag ? 0.024f : 0.033f);
			int num2 = choices[i];
			Label(array[i].Title, 0.55f, num, 0.31f);
			string text = array[i].Names[num2];
			if (array[i].Prices[num2] > 0)
			{
				text = text + "  +$" + array[i].Prices[num2].ToString("N0");
			}
			bool flag2 = Button("<", 0.55f, y, 0.037f, flag ? 0.03f : 0.04f);
			bool flag3 = Button(">", 0.89f, y, 0.037f, flag ? 0.03f : 0.04f);
			Label(text, 0.6f, y, 0.29f);
			if (flag2 || flag3)
			{
				num2 = (num2 + array[i].Names.Length + ((!flag2) ? 1 : (-1))) % array[i].Names.Length;
				choices[i] = num2;
				array[i].Apply(options, num2);
				lastRow = i;
				view = 2;
			}
		}
		PurchaseQuote purchaseQuote = quote(propertyOffer, options);
		Label("Итого $" + purchaseQuote.Total.ToString("N0"), 0.55f, 0.76f, 0.48f);
		if (purchaseQuote.TradeInCredit > 0)
		{
			Label("Обмен −$" + purchaseQuote.TradeInCredit.ToString("N0"), 0.55f, 0.825f, 0.32f);
		}
		if (priceChanged)
		{
			Label("Цена обновилась. Проверьте сумму.", 0.55f, 0.9f, 0.31f);
		}
		if (Button("Купить", 0.78f, 0.79f, 0.15f, 0.08f))
		{
			priceChanged = false;
			confirmation = purchaseQuote;
		}
	}

	private void DrawConfirmation()
	{
		PropertyOffer propertyOffer = Offer(selected);
		Rect(0.24f, 0.29f, 0.52f, 0.39f, 2437170u);
		Label("Подтверждение покупки", 0.27f, 0.32f, 0.45f);
		Label(propertyOffer.Name, 0.27f, 0.39f, 0.38f);
		Label("К оплате $" + confirmation.Total.ToString("N0"), 0.27f, 0.45f, 0.43f);
		if (confirmation.TradeInCredit > 0)
		{
			Label("Текущий объект будет обменян", 0.27f, 0.51f, 0.32f);
		}
		if (Button("Отмена", 0.27f, 0.58f, 0.16f, 0.06f))
		{
			confirmation = null;
		}
		else if (Button("Подтвердить", 0.54f, 0.58f, 0.19f, 0.06f))
		{
			PurchaseQuote purchaseQuote = confirmation;
			confirmation = null;
			PurchaseQuote purchaseQuote2 = quote(propertyOffer, options);
			if (purchaseQuote.Total != purchaseQuote2.Total || purchaseQuote.TradeInCredit != purchaseQuote2.TradeInCredit || !string.Equals(purchaseQuote.ReplacedBusinessId, purchaseQuote2.ReplacedBusinessId, StringComparison.Ordinal))
			{
				priceChanged = true;
			}
			else if (!Owned(selected) && SmallBusinesses.CanBuy(state, propertyOffer.Category))
			{
				purchase(propertyOffer, options);
			}
		}
	}

	private bool Owned(int index)
	{
		BusinessState value;
		return state.Businesses.TryGetValue(Offer(index).Id, out value) && value.Owned;
	}

	private List<int> Visible()
	{
		var list = new List<int>();
		for (int i = 0; i < Count; i++)
		{
			PropertyOffer o = Offer(i);
			if (OwnerPicks.Listed(o.Category, o.Location)) list.Add(i);
		}
		return list;
	}

	private bool TabHasAny(Category tab)
	{
		Category keep = category;
		category = tab;
		bool any = Visible().Count > 0;
		category = keep;
		return any;
	}

	private void CategoryTab(string name, Category tab)
	{
		if (!TabHasAny(tab)) return;
		float x = 0.06f + (float)tab * 0.111f;
		if (Button(name, x, 0.15f, 0.106f, 0.055f) && category != tab)
		{
			category = tab;
			page = 0;
		}
	}

	private PropertyPurchaseOption[] RowsFor(PropertyOffer offer)
	{
		PropertyPurchaseOption[] array = AllRowsFor(offer);
		List<PropertyPurchaseOption> list = new List<PropertyPurchaseOption>();
		PropertyPurchaseOption[] array2 = array;
		foreach (PropertyPurchaseOption propertyPurchaseOption in array2)
		{
			if (!propertyPurchaseOption.Hidden)
			{
				list.Add(propertyPurchaseOption);
			}
		}
		return list.ToArray();
	}

	private PropertyPurchaseOption[] AllRowsFor(PropertyOffer offer)
	{
		switch (category)
		{
		case Category.Hangars:
			return HangarCatalog.PurchaseOptionsList;
		case Category.Offices:
			return OfficeCatalog.PurchaseOptionsList;
		case Category.Mansions:
			return MansionCatalog.PurchaseOptionsList;
		case Category.Nightclubs:
			return NightclubCatalog.PurchaseOptionsList;
		case Category.Clubhouses:
			return ClubhouseCatalog.PurchaseOptionsList;
		case Category.AutoShops:
			return AutoShopCatalog.PurchaseOptionsList;
		case Category.Other:
		{
			PropertyDef propertyDef = PropertyRegistry.Find(offer.Category);
			return (propertyDef == null) ? NoOptions : propertyDef.PurchaseOptionsList();
		}
		default:
			return BunkerCatalog.PurchaseOptionsList;
		}
	}

	private PropertyOffer Offer(int index)
	{
		return category switch
		{
			Category.Hangars => HangarCatalog.Offer(index),
			Category.Offices => OfficeCatalog.Offer(index),
			Category.Mansions => MansionCatalog.Offer(index),
			Category.Nightclubs => NightclubCatalog.Offer(index),
			Category.Clubhouses => ClubhouseCatalog.Offer(index),
			Category.AutoShops => AutoShopCatalog.Offers[index],
			Category.Other => otherOffers[index],
			_ => BunkerCatalog.Offer(index),
		};
	}

	private int ChoiceOf(string titlePart)
	{
		if (selectedRows == null) return -1;
		for (int i = 0; i < selectedRows.Length; i++)
		{
			if ((selectedRows[i].Title ?? "").ToLowerInvariant().Contains(titlePart)) return choices[i];
		}
		return -1;
	}

	private List<(string, string)> ListingPictures(int index, bool inside)
	{
		PropertyOffer o = Offer(index);
		string bunker = (category == Category.Bunkers && index < BunkerPictures.Length) ? BunkerPictures[index] : null;
		string club = (category == Category.Nightclubs) ? NightclubCatalog.Sites[index].Image : null;
		return SitePictures.Listing(o.Category, o.Location, bunker, club, inside);
	}

	private void Picture(int index, float x, float y, float width, float height)
	{
		Rect(x, y, width, height, 3424836u);
		if (!SitePictures.Draw(ListingPictures(index, inside: false), x, y, width, height))
		{
			Label("фото загружается…", x + 0.01f, y + height / 2f - 0.015f, 0.28f);
		}
	}

	private bool Hit(float x, float y, float w, float h)
	{
		return clicked && Hover(x, y, w, h);
	}

	private bool Hover(float x, float y, float w, float h)
	{
		return mouseX >= x && mouseX < x + w && mouseY >= y && mouseY < y + h;
	}

	private bool Button(string title, float x, float y, float w, float h)
	{
		Rect(x, y, w, h, Hover(x, y, w, h) ? 1535575u : 2437170u);
		Label(title, x + 0.01f, y + 0.008f, 0.33f);
		return Hit(x, y, w, h);
	}

	private static bool Pressed(int key)
	{
		return Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, key);
	}

	internal static void Rect(float x, float y, float w, float h, uint color)
	{
		Function.Call(Hash.DRAW_RECT, x + w / 2f, y + h / 2f, w, h, (int)(color >> 16), (int)((color >> 8) & 0xFF), (int)(color & 0xFF), 255);
	}

	internal static void Label(string text, float x, float y, float scale)
	{
		Function.Call(Hash.SET_TEXT_FONT, 0);
		Function.Call(Hash.SET_TEXT_SCALE, 0f, scale);
		Function.Call(Hash.SET_TEXT_COLOUR, 242, 245, 245, 255);
		Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, "STRING");
		Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, text);
		Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT, x, y);
	}

	internal void Close()
	{
		state = null;
		confirmation = null;
		purchase = null;
		quote = null;
		foreach (string key in textures.Keys)
		{
			Function.Call(Hash.SET_STREAMED_TEXTURE_DICT_AS_NO_LONGER_NEEDED, key);
		}
		textures.Clear();
		SitePictures.Release();
	}
}
