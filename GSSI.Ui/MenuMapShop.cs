using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;
using GssiLife;
using GSSI.Core;
using GSSI.Property;

namespace GSSI.Ui;

public partial class Menu
{
	private sealed class MsItem
	{
		public string Id, Name, District, Desc, CatLabel;
		public int Kind;
		public long Price, Daily;
		public Vector3 Pos;
		public Func<bool> Owned;
		public Func<bool> StoryOwn;
		public Func<string> Buy;
		public Func<long> SellValue;
		public Func<string> Sell;
		public List<(string, string)> Pics;
		public Col Color;
		public string Glyph;
	}

	private static readonly Col MsGreen = new Col(63, 209, 122);

	private List<MsItem> msItems;

	internal static List<(string Id, string Name, long Price, Vector3 Pos, int Kind)> ForSale()
	{
		var r = new List<(string, string, long, Vector3, int)>();
		Menu m = Current;
		var az = GssiLife.GssiLifeScript.Instance;
		if (m == null || az == null) return r;
		m.MsBuild(az);
		foreach (MsItem it in m.msItems)
		{
			bool own = false;
			try { own = (it.Owned != null && it.Owned()) || (it.StoryOwn != null && it.StoryOwn()); } catch { }
			if (!own && it.Pos != Vector3.Zero) r.Add((it.Id, it.Name, it.Price, it.Pos, it.Kind));
		}
		return r;
	}

	internal sealed class MapPlace
	{
		public string Id, Name;
		public long Price;
		public Vector3 Pos;
		public int Kind;
		public bool Owned;
		public Func<string> Buy, Sell;
		public Func<long> SellValue;
	}

	internal static List<MapPlace> MapPlaces()
	{
		var r = new List<MapPlace>();
		Menu m = Current;
		var az = GssiLife.GssiLifeScript.Instance;
		if (m == null || az == null) return r;
		m.MsBuild(az);
		foreach (MsItem it in m.msItems)
		{
			if (it.Pos == Vector3.Zero) continue;
			r.Add(new MapPlace { Id = it.Id, Name = it.Name, Price = it.Price, Pos = it.Pos, Kind = it.Kind, Owned = MsOwned(it), Buy = it.Buy, Sell = it.Sell, SellValue = it.SellValue });
		}
		return r;
	}

	internal static void MapSaveRequest() { MsRequestSave(); }
	private float msBuiltAt = -100f;
	private int msFilter;
	private string msSelId;
	private float msCamX, msCamY, msScale;
	private bool msFitted;
	private bool msPress, msDrag;
	private float msPressX, msPressY, msPressCamX, msPressCamY;
	private string msConfirmId;
	private float msConfirmUntil;
	private bool msSelfTested;
	private bool netFromMap;

	private static readonly string[] MsFilterNames = { "Все", "Бизнесы", "Сюжетные", "Дома" };

	private static string MsZone(Vector3 p)
	{
		try
		{
			string z = World.GetZoneLocalizedName(p);
			return string.IsNullOrEmpty(z) || z == "NULL" ? "" : z;
		}
		catch { return ""; }
	}

	private static string MsMoney(long v) => "$" + v.ToString("N0", CultureInfo.InvariantCulture);

	private static string MsStoryCat(string id, string cat)
	{
		if (id.StartsWith("story_")) return id == "story_pitchers" ? "Бар" : "Прочее";
		if (id.Contains("lsc") || id == "paleto_beekers" || cat == "Automotive") return "Автосервис";
		if (id.Contains("doppler") || id.Contains("ten_cent") || id.Contains("tivoli")) return "Кинотеатр";
		if (id.Contains("tequila") || id.Contains("hen_house") || id.Contains("hookies") || id.Contains("unicorn")) return "Бар или клуб";
		if ((id.Contains("cab") && !id.Contains("scab")) || id.Contains("taxi")) return "Такси";
		if (id.Contains("barber") || id.Contains("beachcombover") || id.Contains("herr_kutz") || id.Contains("tattoo") || id.Contains("bob_mullet")) return "Салон";
		if (cat == "Retail") return "Магазин";
		return "Прочее";
	}

	private static List<(string, string)> MsStoryPics(string id, string cat)
	{
		var l = new List<(string, string)>();
		int h = 0;
		foreach (char ch in id) h = h * 31 + ch;
		h = Math.Abs(h);
		void Add(params string[] n) { foreach (string s in n) l.Add((s, s)); }
		switch (cat)
		{
			case "Магазин":
				if (id.Contains("liquor")) Add(new[] { "shopui_title_liqourstore", "shopui_title_liqourstore2", "shopui_title_liqourstore3" }[h % 3], "shopui_title_liqourstore");
				else if (id.Contains("ltd")) Add("shopui_title_gasstation", "shopui_title_conveniencestore");
				else Add("shopui_title_conveniencestore");
				break;
			case "Салон":
				if (id.Contains("tattoo")) Add(new[] { "shopui_title_tattoos", "shopui_title_tattoos2", "shopui_title_tattoos3", "shopui_title_tattoos4", "shopui_title_tattoos5" }[h % 5], "shopui_title_tattoos");
				else Add(new[] { "shopui_title_barber", "shopui_title_barber2", "shopui_title_barber3", "shopui_title_barber4" }[h % 4], "shopui_title_barber");
				break;
			case "Автосервис": Add("shopui_title_carmod", "shopui_title_ie_modgarage"); break;
			case "Кинотеатр": Add("shopui_title_movie", "shopui_title_cinema"); break;
			case "Бар или клуб": case "Бар": Add("shopui_title_nightclub", "shopui_title_stripclub", "shopui_title_bar"); break;
			case "Такси": Add("shopui_title_taxi", "shopui_title_cab"); break;
			case "Прочее":
				if (id.Contains("golf")) Add("shopui_title_golf", "shopui_title_golfshop");
				else if (id.Contains("scrap")) Add("shopui_title_ie_modgarage");
				break;
		}
		return l;
	}

	private void MsBuild(GssiLifeScript az)
	{
		PlayerState st = az.StateForMenu;
		var list = new List<MsItem>();

		try
		{
			foreach (MapMarket.Item it0 in MapMarket.Items())
			{
				if (StoryBiz.Is(it0.Category)) continue;
				MapMarket.Item it = it0;
				PropertyOffer o = null;
				try { o = MapMarket.Offer(it.Category, it.Location); } catch { }
				if (o == null) continue;
				string offerId = o.Id;
				string bn = BizName(it.Category);
				list.Add(new MsItem
				{
					Id = "on:" + offerId, Kind = 1, Name = it.Name, CatLabel = bn, Price = it.Price, Daily = -1, Pos = it.Pos, District = MsZone(it.Pos),
					Desc = bn + ": онлайн-бизнес с интерьером, рабочими и доходом. Цена с вашей отделкой из конфигуратора.",
					Pics = it.Category == "bunker" ? null : SitePictures.Listing(it.Category, it.Location, null, null, false),
					Color = BizColor(it.Category), Glyph = BizAbbr(it.Category),
					Owned = () => st.Businesses.TryGetValue(offerId, out BusinessState b) && b.Owned,
					SellValue = () => st.Businesses.TryGetValue(offerId, out BusinessState sb) && sb.Owned && OwnerPicks.Mech(it.Category, "resale") ? GssiEconomy.Value(st, sb) : -1L,
					Sell = () => { string r = st.Businesses.TryGetValue(offerId, out BusinessState sb) ? GssiEconomy.Sell(st, sb) : "Бизнес уже не ваш"; az.SaveNow(); return r; },
					Buy = () =>
					{
						var item = new MapMarket.Item { Category = it.Category, Location = it.Location, Name = it.Name, Price = it.Price, Owned = false, Pos = it.Pos };
						string m = MapMarket.Buy(item);
						bool ok = st.Businesses.TryGetValue(offerId, out BusinessState b2) && b2.Owned;
						if (ok) return null;
						return m ?? "Не куплено (деньги или условия) — см. сообщение игры";
					}
				});
			}
		}
		catch (Exception ex) { GssiLog.Write("f3 mapshop: online list failed " + ex.Message); }

		try
		{
			foreach (GssiBiz.Core.GssiBizShop.Info b in GssiBiz.Core.GssiBizShop.List())
			{
				string id = b.Id;
				var pos = new Vector3(b.X, b.Y, b.Z);
				string cl = MsStoryCat(id, b.Category);
				list.Add(new MsItem
				{
					Id = "sb:" + id, Kind = 2, Name = b.Name, CatLabel = cl, Price = b.Price, Daily = b.Daily, Pos = pos, District = MsZone(pos),
					Desc = cl + " из сюжета GTA V: приносит доход каждые игровые сутки на счёт бизнесов.",
					Pics = MsStoryPics(id, cl), Color = new Col(90, 160, 230), Glyph = "С",
					Owned = () => GssiBiz.Core.GssiBizShop.IsOwned(id),
					SellValue = () => GssiBiz.Core.GssiBizShop.SellValue(id),
					Sell = () => { string r = GssiBiz.Core.GssiBizShop.Sell(id); az.SaveNow(); return r; },
					Buy = () => GssiBiz.Core.GssiBizShop.Buy(id, out string err) ? null : (err ?? "не удалось")
				});
			}
		}
		catch (Exception ex) { GssiLog.Write("f3 mapshop: story list failed " + ex.Message); }

		try
		{
			foreach (StoryBiz.Item si0 in StoryBiz.Items)
			{
				if (!StoryBiz.Is(si0.Cat)) continue;
				StoryBiz.Item si = si0;
				PropertyOffer o = null;
				try { o = MapMarket.Offer(si.Cat, 0); } catch { }
				if (o == null) continue;
				long price = si.Price;
				try
				{
					var opts = new PurchaseOptions();
					OwnerPicks.ApplyTo(si.Cat, opts);
					price = Market.Quote(st, o, opts, null).Total;
				}
				catch { }
				string offerId = o.Id;
				long pr = price;
				string cl = si.House ? "Дом героя" : MsStoryCat(si.Cat, "");
				list.Add(new MsItem
				{
					Id = "st:" + si.Cat, Kind = si.House ? 3 : 2, Name = si.Name, CatLabel = cl, Price = pr, Daily = si.House ? -1 : si.Weekly / 7, Pos = si.Pos,
					District = string.IsNullOrEmpty(si.District) ? MsZone(si.Pos) : si.District,
					Desc = si.House ? "Дом героя GTA V: можно возродиться здесь и хранить машины." : (cl + " из сюжета GTA V: доход, улучшения, охрана."),
					Pics = si.House ? null : MsStoryPics(si.Cat, cl), Color = si.House ? new Col(210, 120, 90) : new Col(90, 160, 230), Glyph = si.House ? "Д" : "С",
					Owned = () => st.Businesses.TryGetValue(offerId, out BusinessState bs) && bs.Owned,
					StoryOwn = () => StoryBiz.StoryOwned(si.Cat),
					SellValue = () => si.House ? SaleKit.HomeValue(st, si.Cat, offerId, pr) : (st.Businesses.TryGetValue(offerId, out BusinessState sb) && sb.Owned && OwnerPicks.Mech(si.Cat, "resale") ? GssiEconomy.Value(st, sb) : -1L),
					Sell = () => { string r = si.House ? SaleKit.HomeSell(st, si.Cat, offerId, pr) : (st.Businesses.TryGetValue(offerId, out BusinessState sb) ? GssiEconomy.Sell(st, sb) : "Бизнес уже не ваш"); az.SaveNow(); return r; },
					Buy = () =>
					{
						var item = new MapMarket.Item { Category = si.Cat, Location = 0, Name = si.Name, Price = pr, Owned = false, Pos = si.Pos };
						string m = MapMarket.Buy(item);
						bool ok = st.Businesses.TryGetValue(offerId, out BusinessState bs2) && bs2.Owned;
						if (ok) return null;
						return m ?? "Не куплено (деньги или условия) — см. сообщение игры";
					}
				});
			}
		}
		catch (Exception ex) { GssiLog.Write("f3 mapshop: storybiz list failed " + ex.Message); }

		try
		{
			RealEstate re = Estate;
			if (re != null)
			{
				foreach (GSSI.Property.PropertyDef p in GSSI.Property.Catalog.All)
				{
					GSSI.Property.PropertyDef cur = p;
					string name;
					try { name = cur.Name; } catch { name = cur.Label; }
					var pics = new List<(string, string)>();
					if (cur.Picture != null) { pics.Add((cur.Picture, cur.Picture)); pics.Add((cur.Picture, cur.Picture + "_EXT")); }
					list.Add(new MsItem
					{
						Id = "d8:" + cur.Id, Kind = 3, Name = name, CatLabel = cur.GarageOnly ? "Гараж" : "Квартира", Price = re.PriceOf(cur), Daily = -1, Pos = cur.Door, District = MsZone(cur.Door),
						Desc = (cur.GarageOnly ? "Гараж" : "Квартира или дом") + " Dynasty 8: возрождение, хранение машин, как в онлайне.",
						Pics = pics, Color = new Col(180, 140, 90), Glyph = cur.GarageOnly ? "Г" : "К",
						Owned = () => Estate != null && Estate.Owns(cur.Id),
						SellValue = () => Estate != null && Estate.Owns(cur.Id) ? Estate.SellValueOf(cur) : -1L,
						Sell = () => { RealEstate r0 = Estate; string r = r0 == null ? "Недвижимость ещё загружается" : r0.Sell(cur); az.SaveNow(); return r; },
						Buy = () =>
						{
							RealEstate r = Estate;
							if (r == null) return "Недвижимость ещё загружается";
							if (!r.Enabled) return "Включите «Недвижимость» в F3 → «Дополнительно»";
							return r.Buy(cur, out string reason) ? null : (reason ?? "не удалось");
						}
					});
				}
			}
		}
		catch (Exception ex) { GssiLog.Write("f3 mapshop: estate list failed " + ex.Message); }

		try
		{
			list.Add(new MsItem
			{
				Id = "island:mansion", Kind = 3, Name = "Особняк Эль Рубио (Кайо-Перико)", CatLabel = "Особняк Дона", Price = IslandMansion.Price, Daily = -1,
				Pos = IslandMansion.Gate, District = "Кайо-Перико",
				Desc = "Остров и особняк Эль Рубио: территория, кабинет, хранилище, своя охрана. Дом владельца — Дона мафии.",
				Pics = null, Color = new Col(201, 162, 39), Glyph = "О",
				Owned = () => IslandMansion.Owned,
					SellValue = () => SaleKit.IslandValue(),
					Sell = () => SaleKit.IslandSell(),
				Buy = () => IslandMansion.BuyFromMap()
			});
		}
		catch (Exception ex) { GssiLog.Write("f3 mapshop: island mansion item failed " + ex.Message); }

		try
		{
			foreach (var s0 in CityPlaces.ForSale())
			{
				var s = s0;
				list.Add(new MsItem { Id = "cp:" + s.Id, Kind = s.Kind, Name = s.Name, CatLabel = s.CatLabel, Price = s.Price, Daily = s.Daily, Pos = s.Anchor, District = MsZone(s.Anchor), Desc = s.Desc, Pics = null, Color = new Col(s.ColR, s.ColG, s.ColB), Glyph = s.Glyph, Owned = () => CityPlaces.Owned(s.Id), SellValue = () => SaleKit.CityValue(s.Id), Sell = () => SaleKit.CitySell(s.Id), Buy = () => CityPlaces.BuyFromMap(s.Id) });
			}

			try { list.Add(new MsItem { Id = "sw:sawmill", Kind = Sawmill.Kind, Name = Sawmill.Name, CatLabel = Sawmill.CatLabel, Price = Sawmill.Price, Daily = Sawmill.Daily, Pos = Sawmill.Anchor, District = MsZone(Sawmill.Anchor), Desc = Sawmill.Desc, Pics = null, Color = new Col(Sawmill.ColR, Sawmill.ColG, Sawmill.ColB), Glyph = Sawmill.Glyph, Owned = () => Sawmill.Owned(), SellValue = () => SaleKit.SawmillValue(), Sell = () => SaleKit.SawmillSell(), Buy = () => Sawmill.BuyFromMap() }); } catch { }
			try { list.Add(new MsItem { Id = "sw:oilwell", Kind = OilWell.Kind, Name = OilWell.Name, CatLabel = OilWell.CatLabel, Price = OilWell.Price, Daily = OilWell.Daily, Pos = OilWell.Anchor, District = MsZone(OilWell.Anchor), Desc = OilWell.Desc, Pics = null, Color = new Col(OilWell.ColR, OilWell.ColG, OilWell.ColB), Glyph = OilWell.Glyph, Owned = () => OilWell.Owned(), SellValue = () => OilWell.SellValue(), Sell = () => OilWell.Sell(), Buy = () => OilWell.BuyFromMap() }); } catch { }
			try { list.Add(new MsItem { Id = "sw:showroom", Kind = Showroom.Kind, Name = Showroom.Name, CatLabel = Showroom.CatLabel, Price = Showroom.Price, Daily = Showroom.Daily, Pos = Showroom.Anchor, District = MsZone(Showroom.Anchor), Desc = Showroom.Desc, Pics = null, Color = new Col(Showroom.ColR, Showroom.ColG, Showroom.ColB), Glyph = Showroom.Glyph, Owned = () => Showroom.Owned(), SellValue = () => SaleKit.ShowroomValue(), Sell = () => SaleKit.ShowroomSell(), Buy = () => Showroom.BuyFromMap() }); } catch { }
		}
		catch (Exception ex) { GssiLog.Write("f3 mapshop: city places failed " + ex.Message); }
		msItems = list;
		msBuiltAt = Ui.Time;
		GssiLog.Write("f3 mapshop: items " + list.Count);
	}

	private static bool MsOwned(MsItem it)
	{
		try { if (it.Owned()) return true; } catch { }
		try { if (it.StoryOwn != null && it.StoryOwn()) return true; } catch { }
		return false;
	}

	private static void MsRequestSave()
	{
		try
		{
			string dir = Path.Combine(Path.GetDirectoryName(Storage.Dir), "GssiLife");
			Directory.CreateDirectory(dir);
			File.WriteAllText(Path.Combine(dir, "do_save.txt"), "1");
		}
		catch (Exception ex) { GssiLog.Write("f3 mapshop: do_save failed " + ex.Message); }
	}

	private void MsTryBuy(MsItem it)
	{
		if (!ClickGuard.Allow("f3map-buy|" + it.Id, 1500)) return;
		string err;
		try { err = it.Buy(); }
		catch (Exception ex) { err = "ошибка: " + ex.Message; }
		if (err == null)
		{
			GssiLog.Write("f3 mapshop: buy " + it.Id + " ok");
			MsRequestSave();
			Toast.Show("Купить на карте", "Куплено: " + it.Name, MsGreen);
			Gfx.Sound("PURCHASE", "HUD_LIQUOR_STORE_SOUNDSET");
		}
		else
		{
			GssiLog.Write("f3 mapshop: buy " + it.Id + " fail: " + err);
			Toast.Show("Купить на карте", err, Theme.Accent);
			Gfx.Sound("ERROR");
		}
	}

	private long MsSellValue(MsItem it)
	{
		try { return it.Sell != null && it.SellValue != null ? it.SellValue() : -1L; } catch { return -1L; }
	}

	private void MsTrySell(MsItem it)
	{
		if (!ClickGuard.Allow("f3map-sell|" + it.Id, 1500)) return;
		string r;
		try { r = it.Sell(); }
		catch (Exception ex) { r = "ошибка: " + ex.Message; }
		GssiLog.Write("f3 mapshop: sell " + it.Id + ": " + r);
		MsRequestSave();
		ForSaleBlipsScript.Soon = true;
		msBuiltAt = -100f;
		bool ok = r != null && r.IndexOf("продан", StringComparison.OrdinalIgnoreCase) >= 0;
		Toast.Show("Купить на карте", r ?? "Готово", ok ? MsGreen : Theme.Accent);
		if (ok) Gfx.Sound("PURCHASE", "HUD_LIQUOR_STORE_SOUNDSET"); else Gfx.Sound("ERROR");
	}

	private bool MsShown(MsItem it) => msFilter == 0 || it.Kind == msFilter;

	private void DrawMapShop(float slide)
	{
		float PW = Math.Min(Gfx.VW - 80f, 1720f), PH = 960f;
		float x0 = (Gfx.VW - PW) / 2f;
		float y0 = (1080f - PH) / 2f + slide;
		Panel(x0, y0, PW, PH);
		if (BackButton(x0 + 34f, y0 + 28f)) return;
		Header(x0 + 94f, y0 + 28f, PW - 128f, "Купить на карте", "Золотая точка — продаётся · зелёная — куплено · колесо — масштаб · тянуть — двигать", Loc.T("hint.back"));
		GssiLifeScript az = GssiLifeScript.Instance;
		float top = y0 + 140f;
		float h = y0 + PH - 32f - top;
		float lx = x0 + 32f;
		float rw = 460f;
		float mw = PW - 64f - rw - 24f;
		if (az == null || az.StateForMenu == null)
		{
			Gfx.Paragraph("Бизнесы ещё загружаются. Откройте окно через несколько секунд.", lx + 22f, top + 60f, mw - 44f, 0.32f, Theme.Muted);
			return;
		}
		if (msItems == null || Ui.Time - msBuiltAt > 45f) MsBuild(az);
		if (!msSelfTested) { msSelfTested = true; MapCalib.SelfTest(); }

		float fy = y0 + 88f, fh = 40f, fx = lx;
		for (int f = 0; f < MsFilterNames.Length; f++)
		{
			int n = 0;
			foreach (MsItem it in msItems) if (f == 0 || it.Kind == f) n++;
			string label = MsFilterNames[f] + " · " + n;
			float fw = Math.Max(150f, Gfx.TextWidth(label, 0.3f) + 40f);
			if (Ui.Button("ms.f" + f, fx, fy, fw, fh, label, msFilter == f ? BtnStyle.Primary : BtnStyle.Normal, true, 0.3f))
			{
				msFilter = f;
				msConfirmId = null;
			}
			fx += fw + 10f;
		}
		if (Ui.Button("ms.sites", x0 + PW - 32f - 260f, fy, 260f, fh, "Сайты (старый вид)", BtnStyle.Ghost, true, 0.3f))
		{
			netFromMap = true;
			Go(Page.Internet);
			return;
		}

		MsItem sel = null;
		foreach (MsItem it in msItems) if (it.Id == msSelId && MsShown(it)) { sel = it; break; }

		float mx = lx;
		float savedX = camX, savedY = camY, savedS = mapScale;
		bool savedFit = mapFitted;
		try
		{
			if (gw.Map.Loaded) RebuildMapCache();
			else if (boundsX2 <= boundsX1) { boundsX1 = -3800f; boundsX2 = 4300f; boundsY1 = -4000f; boundsY2 = 7800f; }
			camX = msCamX; camY = msCamY; mapScale = msScale;
			if (!msFitted || mapScale <= 0f)
			{
				FitMap(mw, h, all: true);
				msFitted = true;
			}
			MsMapInput(mx, top, mw, h);
			bool png = MapCalib.Ready;
			if (png)
			{
				Gfx.Rect(mx, top, mw, h, Water);
				MapCalib.Draw(mx, top, mw, h, camX, camY, mapScale);
				MsCover(mx, top, mw, h);
				MsMeMarker(mx, top, mw, h);
				Gfx.Frame(mx, top, mw, h, 1f, Theme.Border);
			}
			else
			{
				cleanMap = true;
				DrawMap(mx, top, mw, h);
				cleanMap = false;
			}
			MapControls(mx, top, mw, h);
			MsMarkers(mx, top, mw, h, ref sel);
			msCamX = camX; msCamY = camY; msScale = mapScale;
		}
		finally
		{
			cleanMap = false;
			camX = savedX; camY = savedY; mapScale = savedS; mapFitted = savedFit;
		}

		float ly = top + 14f;
		Gfx.Rect(mx + 14f, ly, mw > 700f ? 330f : 250f, 34f, new Col(8, 10, 14, 200));
		Gfx.Rect(mx + 24f, ly + 11f, 12f, 12f, Theme.Accent);
		Gfx.Text("продаётся", mx + 44f, ly + 4f, 0.28f, Theme.Text);
		Gfx.Rect(mx + 154f, ly + 11f, 12f, 12f, MsGreen);
		Gfx.Text("куплено", mx + 174f, ly + 4f, 0.28f, Theme.Text);

		float rx = mx + mw + 24f;
		Gfx.Rect(rx, top, rw, h, Theme.Surface);
		Gfx.Rect(rx, top, rw, 4f, Theme.Accent);
		DrawMsCard(sel, rx, top, rw, h);
	}

	private void MsCover(float mx, float my, float mw, float mh)
	{

		Col c = new Col(14, 16, 22, 255);
		Gfx.Rect(0f, 0f, Gfx.VW, my, c);
		Gfx.Rect(0f, my + mh, Gfx.VW, 1080f - my - mh, c);
		Gfx.Rect(0f, my, mx, mh, c);
		Gfx.Rect(mx + mw, my, Gfx.VW - mx - mw, mh, c);
	}

	private void MsMeMarker(float mx, float my, float mw, float mh)
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;
		float x = mx + mw / 2f + (me.Position.X - camX) * mapScale;
		float y = my + mh / 2f - (me.Position.Y - camY) * mapScale;
		if (x < mx + 8f || x > mx + mw - 8f || y < my + 8f || y > my + mh - 8f) return;
		Gfx.Rect(x - 6f, y - 6f, 12f, 12f, Theme.Text);
		Gfx.Frame(x - 8f, y - 8f, 16f, 16f, 2f, Theme.Accent);
	}

	private void MsMapInput(float mx, float my, float mw, float mh)
	{
		bool over = Ui.Hover(mx, my, mw, mh) && !Ui.Blocked && !Pad.Active;
		float cx = mx + mw / 2f, cy = my + mh / 2f;
		if (over && Ui.Wheel != 0)
		{
			float wx = camX + (Ui.MX - cx) / mapScale;
			float wy = camY - (Ui.MY - cy) / mapScale;
			mapScale = Math.Max(MinScale(mw, mh), Math.Min(1.2f, mapScale * (float)Math.Pow(1.25, Ui.Wheel)));
			camX = wx - (Ui.MX - cx) / mapScale;
			camY = wy + (Ui.MY - cy) / mapScale;
		}

		if (Pad.Active && !Ui.Blocked && !Ui.Passive) PadMap(mw, mh);
		if (over && Ui.MouseClicked)
		{
			msPress = true; msDrag = false;
			msPressX = Ui.MX; msPressY = Ui.MY; msPressCamX = camX; msPressCamY = camY;
		}
		if (msPress && Ui.MouseHeld)
		{
			float dx = Ui.MX - msPressX, dy = Ui.MY - msPressY;
			if (!msDrag && dx * dx + dy * dy > 25f) msDrag = true;
			if (msDrag)
			{
				camX = msPressCamX - dx / mapScale;
				camY = msPressCamY + dy / mapScale;
			}
		}
		camX = Math.Max(boundsX1, Math.Min(boundsX2, camX));
		camY = Math.Max(boundsY1, Math.Min(boundsY2, camY));
	}

	private void MsMarkers(float mx, float my, float mw, float mh, ref MsItem sel)
	{
		float cx = mx + mw / 2f, cy = my + mh / 2f;
		MsItem hover = null;
		float best = 16f * 16f;
		bool allowHover = !msDrag && Ui.Hover(mx, my, mw, mh) && !Ui.Blocked && !Pad.Active;

		bool onControls = Ui.Hover(mx + 8f, my + mh - 62f, 420f, 60f);
		foreach (MsItem it in msItems)
		{
			if (!MsShown(it)) continue;
			float sx = cx + (it.Pos.X - camX) * mapScale;
			float sy = cy - (it.Pos.Y - camY) * mapScale;
			if (sx < mx + 8f || sx > mx + mw - 8f || sy < my + 8f || sy > my + mh - 8f) continue;
			bool owned = MsOwned(it);
			bool isSel = sel == it;
			if (allowHover && !onControls)
			{
				float d = (Ui.MX - sx) * (Ui.MX - sx) + (Ui.MY - sy) * (Ui.MY - sy);
				if (d <= best) { best = d; hover = it; }
			}
			float r = isSel ? 11f : 8f;
			Col fill = owned ? MsGreen : Theme.Accent;
			if (isSel) Gfx.Rect(sx - r - 4f, sy - r - 4f, (r + 4f) * 2f, (r + 4f) * 2f, Theme.Text);
			Gfx.Rect(sx - r - 2f, sy - r - 2f, (r + 2f) * 2f, (r + 2f) * 2f, new Col(10, 12, 16, 235));
			Gfx.Rect(sx - r, sy - r, r * 2f, r * 2f, fill);
		}
		if (hover != null)
		{
			float sx = cx + (hover.Pos.X - camX) * mapScale;
			float sy = cy - (hover.Pos.Y - camY) * mapScale;
			Gfx.Frame(sx - 14f, sy - 14f, 28f, 28f, 2f, Theme.Text);
			Ui.Tooltip = hover.Name + " · " + (MsOwned(hover) ? "куплено" : MsMoney(hover.Price));
		}

		if (sel != null)
		{
			float sx = cx + (sel.Pos.X - camX) * mapScale;
			float sy = cy - (sel.Pos.Y - camY) * mapScale;
			if (sx > mx + 8f && sx < mx + mw - 8f && sy > my + 8f && sy < my + mh - 8f)
			{
				string t = Gfx.Fit(sel.Name, 260f, 0.28f);
				float tw = Gfx.TextWidth(t, 0.28f) + 16f;
				float tx = Math.Max(mx + 4f, Math.Min(mx + mw - tw - 4f, sx - tw / 2f));
				Gfx.Rect(tx, sy + 18f, tw, 26f, new Col(8, 10, 14, 230));
				Gfx.Text(t, tx + 8f, sy + 21f, 0.28f, Theme.Text);
			}
		}

		if (msPress && !Ui.MouseHeld)
		{
			if (!msDrag && !onControls)
			{
				sel = hover;
				msSelId = hover?.Id;
				msConfirmId = null;
				Gfx.Sound(hover != null ? "SELECT" : "BACK");
			}
			msPress = msDrag = false;
		}
	}

	private void DrawMsCard(MsItem sel, float rx, float top, float rw, float h)
	{
		float by = top + 22f;
		if (sel == null)
		{
			Label("Ничего не выбрано", rx + 22f, by);
			by += 36f;
			Gfx.Paragraph("Нажмите на точку на карте: справа появятся фото, цена и кнопка «Купить». Наведите мышь — увидите название.", rx + 22f, by, rw - 44f, 0.3f, Theme.Muted);
			by += 120f;
			Label("Ваш счёт", rx + 22f, by);
			Gfx.Text(MsMoney(GssiEconomy.Money), rx + 22f, by + 26f, 0.6f, Theme.Accent, Align.Left, 4);
			return;
		}
		bool owned = MsOwned(sel);
		bool storyOwn = false;
		try { storyOwn = sel.StoryOwn != null && sel.StoryOwn(); } catch { }

		float px = rx + 22f, pw = rw - 44f, ph = 220f;
		Gfx.Rect(px, by, pw, ph, new Col(12, 14, 18));
		bool drawn = sel.Pics != null && sel.Pics.Count > 0 && SitePictures.Draw(sel.Pics, px / Gfx.VW, by / 1080f, pw / Gfx.VW, ph / 1080f);
		if (!drawn)
		{
			Gfx.Rect(px, by, pw, ph, Col.Lerp(new Col(24, 27, 35), sel.Color, 0.35f));
			Gfx.Frame(px, by, pw, ph, 1f, sel.Color.WithAlpha(140));
			Gfx.Text(sel.Glyph, px + pw / 2f, by + ph / 2f - 40f, 1.2f, Theme.Text.WithAlpha(210), Align.Center, 4);
			Gfx.TextFit(sel.CatLabel, px + pw / 2f, by + ph - 40f, pw - 24f, 0.3f, Theme.Text.WithAlpha(200), Align.Center);
		}
		by += ph + 14f;
		Label(sel.CatLabel, rx + 22f, by);
		by += 26f;
		by += Gfx.ParagraphMax(sel.Name, rx + 22f, by, rw - 44f, 0.46f, Theme.Text, 2, 4) + 6f;
		Gfx.TextFit(string.IsNullOrEmpty(sel.District) ? "Лос-Сантос / округ Блейн" : "Район: " + sel.District, rx + 22f, by, rw - 44f, 0.3f, Theme.Muted);
		by += 34f;
		if (owned)
		{
			Gfx.Text(storyOwn && !MsOwnedReal(sel) ? "Ваш (сюжет)" : "Куплено", rx + 22f, by, 0.6f, MsGreen, Align.Left, 4);
		}
		else
		{
			Gfx.Text(MsMoney(sel.Price), rx + 22f, by, 0.6f, Theme.Accent, Align.Left, 4);
		}
		if (sel.Daily >= 0) Gfx.TextFit("доход " + MsMoney(sel.Daily) + " в сутки", rx + rw - 22f - 200f, by + 14f, 200f, 0.28f, MsGreen, Align.Left);
		by += 60f;
		by += Gfx.ParagraphMax(sel.Desc, rx + 22f, by, rw - 44f, 0.28f, Theme.Muted, 4) + 10f;
		Gfx.TextFit("На счёте: " + MsMoney(GssiEconomy.Money), rx + 22f, by, rw - 44f, 0.28f, Theme.Dim);

		float bh = 50f;
		float yb = top + h - 22f - bh * 2f - 10f;
		bool conf = msConfirmId == sel.Id && Ui.Time < msConfirmUntil;
		long sellV = owned ? MsSellValue(sel) : -1L;
		bool confSell = msConfirmId == "sell|" + sel.Id && Ui.Time < msConfirmUntil;
		string buyLabel = owned ? (storyOwn && !MsOwnedReal(sel) ? "Ваш (сюжет)" : "Уже куплено") : (conf ? "Точно купить? Нажмите ещё раз" : "Купить за " + MsMoney(sel.Price));
		if (sellV >= 0)
		{

			string sellLabel = confSell ? "Точно продать? Нажмите ещё раз" : "Продать за " + MsMoney(sellV);
			if (Ui.Button("ms.sell", rx + 22f, yb, rw - 44f, bh, sellLabel, confSell ? BtnStyle.Danger : BtnStyle.Normal, true, 0.32f))
			{
				if (confSell) { msConfirmId = null; MsTrySell(sel); }
				else { msConfirmId = "sell|" + sel.Id; msConfirmUntil = Ui.Time + 3f; }
			}
		}
		else if (Ui.Button("ms.buy", rx + 22f, yb, rw - 44f, bh, buyLabel, conf ? BtnStyle.Danger : BtnStyle.Primary, !owned, 0.32f))
		{
			if (conf) { msConfirmId = null; MsTryBuy(sel); }
			else { msConfirmId = sel.Id; msConfirmUntil = Ui.Time + 3f; }
		}
		if (Ui.Button("ms.way", rx + 22f, yb + bh + 10f, rw - 44f, bh, "Метка на карте", BtnStyle.Normal, true, 0.32f))
		{
			World.WaypointPosition = sel.Pos;
			Toast.Show("Купить на карте", "Метка поставлена: " + sel.Name, Theme.Accent);
		}
	}

	private static bool MsOwnedReal(MsItem it)
	{
		try { return it.Owned(); } catch { return false; }
	}
}

internal static class MapCalib
{
	private static bool loaded, ready;
	private static float ax, bx, ay, by, imgW, imgH;

	private static readonly (string name, float x, float y)[] Landmarks =
	{
		("LSIA", -1336f, -3044f), ("Paleto Bay", -150f, 6350f), ("Mount Chiliad", 501f, 5604f), ("Sandy Shores", 1850f, 3700f)
	};

	internal static bool Ready { get { Load(); return ready; } }

	internal static void WorldToMap(float wx, float wy, out float px, out float py)
	{
		px = ax * wx + bx;
		py = ay * wy + by;
	}

	internal static void MapToWorld(float px, float py, out float wx, out float wy)
	{
		wx = (px - bx) / ax;
		wy = (py - by) / ay;
	}

	private static void Fit(List<float[]> pts, int wi, int pi, out float a, out float b)
	{
		double n = pts.Count, sx = 0, sy = 0, sxx = 0, sxy = 0;
		foreach (float[] p in pts) { sx += p[wi]; sy += p[pi]; sxx += p[wi] * p[wi]; sxy += p[wi] * p[pi]; }
		double den = n * sxx - sx * sx;
		a = (float)((n * sxy - sx * sy) / den);
		b = (float)((sy - a * sx) / n);
	}

	private static void Load()
	{
		if (loaded) return;
		loaded = true;
		try
		{
			string png = Storage.PathOf(Path.Combine("icons", "gta_map.png"));
			string txt = Storage.PathOf(Path.Combine("icons", "gta_map.txt"));
			if (!File.Exists(png)) return;
			if (!File.Exists(txt)) { GssiLog.Write("f3 mapshop: gta_map.png есть, но нет gta_map.txt (калибровка) — рисую карту районов"); return; }
			byte[] hd = new byte[24];
			using (FileStream fs = File.OpenRead(png)) { if (fs.Read(hd, 0, 24) < 24) return; }
			imgW = (hd[16] << 24) | (hd[17] << 16) | (hd[18] << 8) | hd[19];
			imgH = (hd[20] << 24) | (hd[21] << 16) | (hd[22] << 8) | hd[23];
			var pts = new List<float[]>();
			foreach (string line in File.ReadAllLines(txt))
			{
				string l = line.Trim();
				if (l.Length == 0 || l[0] == '#') continue;
				string[] t = l.Split(new[] { ' ', '\t', ';', ',' }, StringSplitOptions.RemoveEmptyEntries);
				if (t.Length < 4) continue;
				var p = new float[4];
				bool ok = true;
				for (int i = 0; i < 4; i++) ok &= float.TryParse(t[i], NumberStyles.Float, CultureInfo.InvariantCulture, out p[i]);
				if (ok) pts.Add(p);
			}
			if (pts.Count < 2 || imgW < 16 || imgH < 16) { GssiLog.Write("f3 mapshop: gta_map.txt — нужно минимум 2 точки"); return; }
			Fit(pts, 0, 2, out ax, out bx);
			Fit(pts, 1, 3, out ay, out by);
			if (Math.Abs(ax) < 1e-6f || Math.Abs(ay) < 1e-6f || float.IsNaN(ax) || float.IsNaN(ay)) return;
			ready = true;
			double worst = 0;
			foreach (float[] p in pts)
			{
				WorldToMap(p[0], p[1], out float qx, out float qy);
				worst = Math.Max(worst, Math.Max(Math.Abs(qx - p[2]), Math.Abs(qy - p[3])));
			}
			GssiLog.Write("f3 mapshop: gta_map " + imgW + "x" + imgH + " points " + pts.Count + " max error px " + worst.ToString("0.0", CultureInfo.InvariantCulture));
		}
		catch (Exception ex) { GssiLog.Write("f3 mapshop: gta_map load " + ex.Message); }
	}

	internal static void SelfTest()
	{
		if (!Ready) return;
		foreach (var lm in Landmarks)
		{
			WorldToMap(lm.x, lm.y, out float px, out float py);
			MapToWorld(px, py, out float wx, out float wy);
			bool inside = px >= 0 && py >= 0 && px <= imgW && py <= imgH;
			GssiLog.Write("f3 mapshop: calib " + lm.name + " world " + lm.x.ToString("0", CultureInfo.InvariantCulture) + "," + lm.y.ToString("0", CultureInfo.InvariantCulture)
				+ " -> px " + px.ToString("0", CultureInfo.InvariantCulture) + "," + py.ToString("0", CultureInfo.InvariantCulture)
				+ (inside ? " (в картинке)" : " (ВНЕ картинки!)") + " back err " + Math.Max(Math.Abs(wx - lm.x), Math.Abs(wy - lm.y)).ToString("0.00", CultureInfo.InvariantCulture));
		}
	}

	internal static void Draw(float mx, float my, float mw, float mh, float camX, float camY, float scale)
	{
		if (!ready) return;
		MapToWorld(0f, 0f, out float wx0, out float wy0);
		MapToWorld(imgW, imgH, out float wx1, out float wy1);
		float cx = mx + mw / 2f, cy = my + mh / 2f;
		float x = cx + (wx0 - camX) * scale;
		float y = cy - (wy0 - camY) * scale;
		float w = (wx1 - wx0) * scale;
		float h = (wy0 - wy1) * scale;
		if (w <= 0f || h <= 0f) return;
		Icons.Draw("gta_map", x, y, w, h, 1f);
	}
}
