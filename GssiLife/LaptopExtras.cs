using System;
using System.Linq;
using System.Windows.Forms;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class LaptopExtras
{
	private static PlayerState state;
	private static BusinessState biz;
	private static bool gWas, hWas, jWas;
	private static int nextAction;

	internal static void Set(PlayerState s, BusinessState b) { state = s; biz = b; }

	internal static void Clear() { biz = null; }

	internal static bool WindowOpen => biz != null;

	internal static bool FetchInfo(PlayerState s, BusinessState b, out string effect, out string label, out int cost, int good = -1)
	{
		effect = null; label = null; cost = 0;
		if (b == null || !b.Owned) return false;
		string c = b.Category;
		if (c == "salvage_yard")
		{ effect = "lift:" + b.Id + ":1"; label = "машина на разборку"; cost = 5000; return SalvageTow.FreeLift(s, b) >= 0; }
		if (c == "garment_factory" && OwnerPicks.Mech("garment_factory", "supply"))
		{ effect = "sup:" + b.Id + ":40"; label = "ткань (+40)"; cost = 6000; return b.Supplies < 100; }
		if (c == "carwash" && OwnerPicks.Mech("carwash", "supply"))
		{ effect = "sup:" + b.Id + ":50"; label = "моющие средства (+50)"; cost = 5000; return b.Supplies < 100; }
		if (c == "bunker" || c == "acid_lab" || McExtras.TypeOf(c) >= 0)
		{ effect = "sup:" + b.Id + ":40"; label = "сырьё (+40)"; cost = 30000; return b.Supplies < 100; }
		if (c == "nightclub")
		{

			int cg = NightclubCore.FetchGood(s, b, good, out int cn);
			if (cg < 0) return false;
			effect = "club:" + b.Id + ":" + cn + ":" + cg; label = "груз клуба: " + NightclubCatalog.GoodsRu[cg] + " (+" + cn + ")"; cost = 0;
			return true;
		}
		if (c == "hangar")
		{ effect = "hangar:" + b.Id + ":2"; label = "груз для ангара (2 ящ.)"; cost = 10000; return HangarCore.Total(HangarCore.Cargo(s, b)) < 50; }
		if (c == "vehicle_wh")
		{

			int have = 0;
			if (s.Data.TryGetValue("vcargo.cars", out string cars) && cars.Length > 0) have = cars.Split(',').Length;
			effect = "vcar:" + b.Id + ":1"; label = "угнанная машина для склада"; cost = 0;
			return have < VehicleCargoCore.Capacity;
		}
		if (c == "cargo_wh")
		{ effect = "cargo:" + b.Id + ":3"; label = "спецгруз (3 ящ.)"; cost = (int)CargoCore.SourceCost[2]; return b.Stock + 3 <= CargoCore.Capacity[CargoCore.SizeOf(b.Location)]; }
		return false;
	}

	private static T Scaled<T>(BusinessState b, int take, Func<T> f)
	{
		int keep = b.Stock;
		b.Stock = take;
		try { return f(); } finally { b.Stock = keep; }
	}

	private static int Take(int have, float share) => share >= 0.999f ? have : Math.Max(1, Math.Min(have, (int)Math.Round(have * share)));

	internal static bool CourierInfo(PlayerState s, BusinessState b, out long pay, out string label, out string truck, out Action clear, float share = 1f)
	{
		pay = 0; label = null; truck = "mule"; clear = null;
		if (b == null || !b.Owned) return false;
		string c = b.Category;
		int mc = McExtras.TypeOf(c);
		if (mc >= 0 || c == "acid_lab")
		{
			if (b.Stock <= 0 || s.Data.ContainsKey("mc.mission")) return false;
			int take = Take(b.Stock, share);
			pay = Scaled(b, take, () => (long)((c == "acid_lab" ? AcidCore.SaleValue(b) : McSales.Quote(mc, b, false)) * McExtras.PriceMul(s, b)));
			label = "товар — " + take + " ед."; truck = "speedo"; clear = () => b.Stock = Math.Max(0, b.Stock - take); return true;
		}
		if (c == "bunker")
		{
			if (b.Stock <= 0 || BunkerCore.RaidActive(s, null)) return false;
			int take = Take(b.Stock, share);
			pay = Scaled(b, take, () => (long)(BunkerCore.SalePrice(b, false) * WarehouseHeat.Market(s, "bunker", "bunker")));
			label = "оружие из бункера" + (take < b.Stock ? " (" + take + " ед.)" : ""); truck = "mule3"; clear = () => b.Stock = Math.Max(0, b.Stock - take); return true;
		}
		if (c == "hangar")
		{
			int[] hc = HangarCore.Cargo(s, b);
			int tot = HangarCore.Total(hc);
			if (tot <= 0) return false;
			float sh = share >= 0.999f ? 1f : Math.Max(1f / tot, share);
			pay = (long)(HangarCore.SaleValue(hc, -1) * WarehouseHeat.Market(s, "hangar", "hangar") * sh);
			label = "груз ангара (" + Math.Max(1, (int)Math.Round(tot * sh)) + " ящ.)"; truck = "pounder"; clear = () => HangarCore.RemoveShare(s, b, sh); return true;
		}
		if (c == "nightclub")
		{
			int[] g = NightclubCore.Stock(s, b);
			long gross = NightclubCore.GoodsValue(g, -1);
			if (gross <= 0 || s.Data.ContainsKey("club.mission")) return false;
			pay = gross - NightclubCore.TonyCut(gross);
			label = "товар клуба"; truck = "mule4"; clear = () => NightclubCore.ClearGoods(s, b); return true;
		}
		if (c == "garment_factory")
		{
			if (b.Stock <= 0) return false;
			int take = Take(b.Stock, share);
			pay = (long)take * GarmentExtras.UnitPrice;
			label = "одежда — " + take + " партий"; truck = "mule"; clear = () => b.Stock = Math.Max(0, b.Stock - take); return true;
		}
		if (c == "cargo_wh")
		{
			if (b.Stock <= 0) return false;
			int take = Take(b.Stock, share);
			pay = (long)(CargoScreen.Pay(take, 0) * WarehouseHeat.Market(s));
			label = "спецгруз " + take + " ящ."; truck = "mule"; clear = () => { try { CargoCore.CommitStockChange(b, -take, () => { }); } catch { } }; return true;
		}
		return false;
	}

	internal static Vector3 PosOf(BusinessState b)
	{
		if (b.Category == "cargo_wh" && b.Location >= 0 && b.Location < CargoWorld.Entrances.Length) return CargoWorld.Entrances[b.Location];
		return GangLink.PositionOf(b.Category, b.Location, out Vector3 p) ? p : Game.Player.Character.Position;
	}

	internal static string DoFetch(PlayerState s, BusinessState b, Action save, int good = -1)
	{
		if (!FetchInfo(s, b, out string fx, out string label, out int cost, good)) return b.Category == "nightclub" ? "Сейчас не нужно (нет источника товара или склад полон)" : "Сейчас не нужно (склад полон)";
		string cd = DispatchCooldown.Wait(s, b);
		if (cd != null) return cd;
		if (!ClickGuard.Allow("fetch|" + b.Id)) return "Рабочие уже отправлены";
		if (!BusinessBank.Need(b.Category == "cargo_wh" ? "ceo_office" : GssiLedger.KeyOf(b), cost)) return "Нужно $" + cost.ToString("N0");
		string truck = b.Category == "salvage_yard" ? "flatbed" : "speedo";
		if (b.Category == "vehicle_wh")
		{

			var stored = new System.Collections.Generic.HashSet<int>();
			if (s.Data.TryGetValue("vcargo.cars", out string cars) && cars.Length > 0)
				foreach (string e in cars.Split(',')) { VehicleCargoCore.Decode(e, out int m, out _); stored.Add(m); }
			int model = VehicleCargoCore.PickModel(stored, new System.Random());
			fx = "vcar:" + b.Id + ":" + model;
			truck = VehicleCargoCore.Models[model];
			label = "угнанная " + truck;
		}
		string err = NpcDelivery.Instance.Fetch(s, b.Category == "cargo_wh" ? "ceo_office" : GssiLedger.KeyOf(b), label, PosOf(b), fx, truck);
		if (err != null) return err;
		DispatchCooldown.Mark(s, b);
		GssiLedger.Expense(b.Category == "cargo_wh" ? "ceo_office" : GssiLedger.KeyOf(b), cost, "Рабочие за грузом");
		try { save(); } catch { }
		return null;
	}

	internal static string DoCourier(PlayerState s, BusinessState b, Action save, float share = 1f)
	{
		if (!CourierInfo(s, b, out long pay, out string label, out string truck, out Action clear, share)) return "Нечего везти";
		if (!ClickGuard.Allow("courier|" + b.Id)) return "Курьер уже отправлен";
		string err = NpcDelivery.Instance.Start(s, b.Category == "cargo_wh" ? "ceo_office" : GssiLedger.KeyOf(b), label, PosOf(b), pay, truck);
		if (err != null) return err;
		clear();
		try { save(); } catch { }
		return null;
	}

	internal static void Tick(Action save)
	{
		if (biz == null || state == null || LaptopApps.Visible) { gWas = hWas = jWas = false; return; }
		bool f = FetchInfo(state, biz, out _, out _, out int cost);
		bool c = CourierInfo(state, biz, out long pay, out _, out _, out _);
		bool club = biz.Category == "nightclub";
		float x = 0.015f, y = club ? 0.755f : 0.80f, w = 0.25f, rowH = 0.045f;
		float h = 0.04f + rowH * (club ? 4 : 3) + 0.01f;
		Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 9);
		Rect(x, y, w, h, 12, 14, 18, 235);
		Rect(x, y, w, 0.004f, 63, 209, 122, 255);
		Text("ДОПОЛНИТЕЛЬНО", x + 0.008f, y + 0.008f, 0.32f, 160, 170, 185);
		float cx = Function.Call<float>(Hash.GET_CONTROL_NORMAL, 2, 239), cy = Function.Call<float>(Hash.GET_CONTROL_NORMAL, 2, 240);
		bool click = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, 237) || Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 2, 237);
		bool b1 = Button(x + 0.006f, y + 0.038f, w - 0.012f, rowH - 0.006f, "G  Отправить рабочих за грузом" + (f ? (cost > 0 ? "  ($" + cost.ToString("N0") + ")" : "") : "  — не нужно"), f, cx, cy, click);
		bool b2 = Button(x + 0.006f, y + 0.038f + rowH, w - 0.012f, rowH - 0.006f, "H  Доставить курьером" + (c ? "  (+$" + (pay * (100 - NpcDelivery.FeePercent) / 100).ToString("N0") + ")" : "  — нечего везти"), c, cx, cy, click);
		bool bj = false;
		if (club) bj = Button(x + 0.006f, y + 0.038f + rowH * 2, w - 0.012f, rowH - 0.006f, "J  Добыть груз: сам (миссия)" + (f ? "" : "  — не нужно"), f, cx, cy, click);
		bool b3 = Button(x + 0.006f, y + 0.038f + rowH * (club ? 3 : 2), w - 0.012f, rowH - 0.006f, "Приложения: угон, даркнет, Бенниз, сотрудники", true, cx, cy, click);
		Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 4);
		if (b3) LaptopApps.Open(state, biz, save);
		bool g = Game.IsKeyPressed(Keys.G), hk = Game.IsKeyPressed(Keys.H), jk = Game.IsKeyPressed(Keys.J);

		bool ready = Game.GameTime > nextAction;
		if (ready && f && (b1 || (g && !gWas))) { nextAction = Game.GameTime + 1500; GssiNotify.Result(null, DoFetch(state, biz, save), null); }
		if (ready && c && (b2 || (hk && !hWas))) { nextAction = Game.GameTime + 1500; GssiNotify.Result(null, DoCourier(state, biz, save), null); }
		if (ready && club && f && (bj || (jk && !jWas)))
		{
			nextAction = Game.GameTime + 1500;
			NightclubWorld nw = NightclubWorld.Instance;
			GssiNotify.Result(null, nw == null ? "Не готово" : nw.PhoneSource(state, -1, save), null);
		}
		gWas = g; hWas = hk; jWas = jk;
	}

	private static bool Button(float x, float y, float w, float h, string label, bool enabled, float cx, float cy, bool click)
	{
		bool hover = enabled && cx >= x && cx <= x + w && cy >= y && cy <= y + h;
		if (!enabled) Rect(x, y, w, h, 30, 33, 40, 230);
		else if (hover) Rect(x, y, w, h, 63, 209, 122, 255);
		else Rect(x, y, w, h, 38, 44, 54, 245);
		if (hover) Text(label, x + 0.008f, y + 0.008f, 0.3f, 10, 12, 16);
		else Text(label, x + 0.008f, y + 0.008f, 0.3f, enabled ? 235 : 110, enabled ? 238 : 115, enabled ? 242 : 125);
		return hover && click;
	}

	private static void Rect(float x, float y, float w, float h, int r, int g, int b, int a)
	{
		Function.Call(Hash.DRAW_RECT, x + w / 2f, y + h / 2f, w, h, r, g, b, a, false);
	}

	private static void Text(string t, float x, float y, float scale, int r, int g, int b)
	{
		Function.Call(Hash.SET_TEXT_FONT, 4);
		Function.Call(Hash.SET_TEXT_SCALE, scale, scale);
		Function.Call(Hash.SET_TEXT_COLOUR, r, g, b, 255);
		Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, "STRING");
		Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, t);
		Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT, x, y, 0);
	}
}
