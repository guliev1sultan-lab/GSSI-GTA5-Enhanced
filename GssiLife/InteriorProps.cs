using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal static class InteriorProps
{
	private static readonly string[] Computers =
	{
		"prop_laptop_01a", "prop_laptop_02_closed", "prop_laptop_lester", "prop_laptop_lester2", "prop_laptop_jimmy", "p_laptop_02_s",
		"hei_prop_hst_laptop", "xm_prop_x17_laptop_avon", "xm_prop_x17_laptop_lester_01", "xm_prop_x17_laptop_mrsr", "ba_prop_club_laptop_dj",
		"ba_prop_club_laptop_dj_02", "bkr_prop_clubhouse_laptop_01a", "bkr_prop_clubhouse_laptop_01b", "ex_prop_ex_laptop_01a",
		"gr_prop_gr_laptop_01a", "gr_prop_gr_laptop_01b", "gr_prop_gr_laptop_01c", "sf_prop_sf_laptop_01a", "sf_prop_sf_laptop_01b",
		"tr_prop_tr_laptop_01a", "h4_prop_h4_laptop_01a", "m23_2_prop_m32_laptop_01a", "m23_1_prop_m31_laptop_01a", "m24_1_prop_m41_laptop_01a",
		"m24_2_prop_m42_laptop_01a", "m25_1_prop_m51_laptop_01a", "ch_prop_laptop_01a", "xm3_prop_xm3_laptop_01a", "reh_prop_reh_laptop_01a",
		"prop_pc_01a", "prop_pc_02a", "prop_dyn_pc", "prop_dyn_pc_02", "prop_monitor_01a", "prop_monitor_01b", "prop_monitor_01c",
		"prop_monitor_01d", "prop_monitor_02", "prop_monitor_03b", "prop_monitor_li", "prop_monitor_w_large", "ex_prop_monitor_01_ex",
		"v_res_monitorwidescreen", "v_corp_monitor", "imp_prop_impexp_laptop_01a", "bkr_prop_biker_laptop_01a", "xm_prop_x17_computer_01",
		"xm_prop_x17_computer_02", "ba_prop_battle_laptop_dj", "sf_prop_sf_desk_laptop_01a", "m23_2_prop_m32_desk_comp_01a"
	};

	internal static readonly string[] Safes =
	{
		"p_v_43_safe_s", "prop_ld_int_safe_01", "v_ilev_gangsafe", "v_ilev_gangsafedoor", "bkr_prop_biker_safebody_01a", "bkr_prop_biker_safedoor_01a",
		"h4_prop_h4_safe_01a", "h4_prop_h4_safe_01b", "ba_prop_door_safe", "ba_prop_door_safe_02", "sf_prop_sf_safe_01a", "tr_prop_tr_safe_01a",
		"m23_2_prop_m32_safe_01a", "m23_1_prop_m31_safe_01a", "m24_1_prop_m41_safe_01a", "m24_2_prop_m42_safe_01a", "m25_1_prop_m51_safe_01a",
		"ch_prop_ch_safe_door_01a", "xm3_prop_xm3_safe_01a", "prop_safe_door"
	};

	private sealed class Spot { public Vector3 Pos; public bool Safe; }
	private static readonly List<Spot> spots = new List<Spot>();
	private static int scannedInterior, nextScan;
	private static BusinessState biz;
	private static PlayerState state;
	private static Action save;
	internal static readonly ObjectPool pool = new ObjectPool();
	private static readonly NativeMenu menu = new NativeMenu("Компьютер", "Бизнес");
	private static bool built;

	internal static bool Visible => pool.AreAnyVisible || PropActions.Busy;

	internal static bool Inside(PlayerState s, BusinessState b, Ped me, Action sv)
	{
		state = s; biz = b; save = sv;
		PropActions.BizAt = Game.GameTime;
		int interior = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me);
		if (interior != 0 && (interior != scannedInterior || (spots.Count == 0 && Game.GameTime > nextScan))) Scan(me, interior);
		if (Visible || VaultMenu.Visible) return true;
		foreach (Spot sp in spots)
		{
			if (me.Position.DistanceTo(sp.Pos) > 1.8f) continue;
			if (sp.Safe)
			{
				long vault = BusinessBank.SafeOf(b.Id);
				GssiHint.Frame(vault > 0 ? "~INPUT_CONTEXT~ Сейф: $" + vault.ToString("N0") : "Сейф пуст — доход копится сюда каждый день.");
				if (vault > 0 && Game.IsControlJustPressed(Control.Context)) TakeSafe();
			}
			else
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Компьютер");
				if (Game.IsControlJustPressed(Control.Context)) OpenComputer();
			}
			return true;
		}
		return false;
	}

	private static void Scan(Ped me, int interior)
	{
		scannedInterior = interior;
		nextScan = Game.GameTime + 5000;
		spots.Clear();
		var found = new List<string>();
		foreach (var (list, safe) in new[] { (Computers, false), (Safes, true) })
		{
			foreach (string name in list)
			{
				int h = Game.GenerateHash(name);
				Vector3 p = me.Position;
				int obj = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, p.X, p.Y, p.Z, 45f, h, false, false, false);
				if (obj == 0) continue;
				Vector3 at = Function.Call<Vector3>(Hash.GET_ENTITY_COORDS, obj, false);
				if (spots.Any(x => x.Pos.DistanceTo(at) < 1.2f)) continue;
				spots.Add(new Spot { Pos = at, Safe = safe });
				found.Add(name + " " + at);
			}
		}
		GssiLog.Write("interior props int=" + interior + ": " + (found.Count == 0 ? "ничего" : string.Join("; ", found)));
	}

	private static void TakeSafe()
	{
		VaultMenu.Open(biz.Id, GSSI.Ui.Menu.BizName(biz.Category), save);
	}

	private static void OpenComputer()
	{
		if (!built) { built = true; pool.Add(menu); }
		menu.Clear();
		menu.Name = GSSI.Ui.Menu.BizName(biz.Category);
		bool f = LaptopExtras.FetchInfo(state, biz, out _, out _, out int cost);
		bool c = LaptopExtras.CourierInfo(state, biz, out long pay, out _, out _, out _);
		var it1 = new NativeItem("Отправить рабочих за грузом", f ? "$" + cost.ToString("N0") + ", водитель и охранник" : "Сейчас не нужно") { Enabled = f };
		it1.Activated += (o, e) => { GssiNotify.Result(null, LaptopExtras.DoFetch(state, biz, save), null); menu.Visible = false; };
		menu.Add(it1);
		var it2 = new NativeItem("Доставить курьером", c ? "+$" + (pay * (100 - NpcDelivery.FeePercent) / 100).ToString("N0") + ", охрана спереди и сзади" : "Нечего везти") { Enabled = c };
		it2.Activated += (o, e) => { GssiNotify.Result(null, LaptopExtras.DoCourier(state, biz, save), null); menu.Visible = false; };
		menu.Add(it2);
		var it3 = new NativeItem("Сейф: $" + BusinessBank.SafeOf(biz.Id).ToString("N0"), "Открыть сейф бизнеса") { Enabled = BusinessBank.SafeOf(biz.Id) > 0 };
		it3.Activated += (o, e) => { TakeSafe(); menu.Visible = false; };
		menu.Add(it3);
		var it4 = new NativeItem("Приложения: угон, даркнет, Benny's, сотрудники", "");
		it4.Activated += (o, e) => { menu.Visible = false; LaptopApps.Open(state, biz, save, menu); };
		menu.Add(it4);
		var it5 = new NativeItem("Закрыть", "");
		it5.Activated += (o, e) => menu.Visible = false;
		menu.Add(it5);
		menu.Visible = true;
	}

	internal static void Tick() { pool.Process(); MenuWheel.Tick(pool); try { PropActions.Tick(); } catch (Exception ex) { PropActions.Fail(ex); } }

	internal static void Leave() { spots.Clear(); scannedInterior = 0; PropActions.Leave(); }
}
