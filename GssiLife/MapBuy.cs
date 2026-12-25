using System;
using System.Collections.Generic;
using System.Windows.Forms;
using GTA;
using GTA.Math;
using GTA.Native;
using Menu = GSSI.Ui.Menu;

namespace GssiLife;

public class MapBuyScript : Script
{
	private const string Tag = "map buy: ";
	private Dictionary<string, Menu.MapPlace> places = new Dictionary<string, Menu.MapPlace>();
	private readonly Dictionary<int, string> blipPlace = new Dictionary<int, string>();
	private readonly HashSet<int> flagged = new HashSet<int>();
	private int placesAt = -100000, flagAt, ownedScanAt;
	private string lastId;
	private int lastClickAt, clicks;
	private bool mouseWas, enterWas, wasPause, loggedFirst;

	private Menu.MapPlace dlg;
	private bool dlgSell, dlgArmed;
	private int dlgAt, dlgClosedAt = -100000;
	private string dlgResult;
	private Menu.MapPlace pending;
	private int pendingAt;

	public MapBuyScript()
	{
		Tick += OnTick;
		Aborted += (s, e) => { try { blipPlace.Clear(); } catch { } };
		Interval = 0;
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			bool pause = Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE);
			if (dlg != null || Game.GameTime - dlgClosedAt < 600)
			{
				Game.DisableControlThisFrame(GTA.Control.FrontendPause);
				Game.DisableControlThisFrame(GTA.Control.FrontendPauseAlternate);
			}
			if (pause && !wasPause) { clicks = 0; lastId = null; if (dlg != null) CloseDlg(); }
			wasPause = pause;
			if (Game.IsLoading) return;
			if (Game.GameTime - flagAt > (pause ? 1500 : 3000)) { flagAt = Game.GameTime; Flag(pause); }
			if (pause) { OnMap(); return; }
			if (pending != null)
			{
				if (Game.GameTime - pendingAt > 150) { dlg = pending; pending = null; OpenDlg(); }
			}
			if (dlg != null) OnDialog();
		}
		catch (Exception ex) { GssiLog.Write(Tag + "ошибка " + ex.Message); }
	}

	private void Refresh(bool force)
	{
		if (!force && Game.GameTime - placesAt < 20000) return;
		placesAt = Game.GameTime;
		var d = new Dictionary<string, Menu.MapPlace>();
		foreach (var p in Menu.MapPlaces()) d[p.Id] = p;
		places = d;
		flagAt = 0; ownedScanAt = 0;
	}

	private void Flag(bool pause)
	{
		if (!pause && Game.GameTime - placesAt > 25000 && Game.GameTime - placesAt < 30000) {   }
		Refresh(false);
		blipPlace.Clear();

		foreach (var kv in ForSaleBlipsScript.mine) Add(kv.Value, kv.Key);
		foreach (var kv in IslandLink.sale) Add(kv.Value, kv.Key);

		if (Game.GameTime >= ownedScanAt)
		{
			ownedScanAt = Game.GameTime + 5000;
			ownedBlips.Clear();
			List<Menu.MapPlace> own = new List<Menu.MapPlace>();
			foreach (var p in places.Values) if (p.Owned) own.Add(p);
			if (own.Count > 0)
			{
				foreach (Blip b in World.GetAllBlips())
				{
					if (b == null || !b.Exists()) continue;
					if (Function.Call<int>(Hash.GET_BLIP_COLOUR, b.Handle) != OwnBlip.Black) continue;
					Vector3 bp = b.Position;
					Menu.MapPlace best = null; float bd = 40f;
					foreach (var p in own)
					{
						float dd = new Vector2(bp.X - p.Pos.X, bp.Y - p.Pos.Y).Length();
						if (dd < bd) { bd = dd; best = p; }
					}
					if (best != null) ownedBlips[b.Handle] = best.Id;
				}
			}
		}
		foreach (var kv in ownedBlips) if (!blipPlace.ContainsKey(kv.Key)) blipPlace[kv.Key] = kv.Value;
		foreach (int h in blipPlace.Keys)
			if (flagged.Add(h)) Function.Call(Hash.SET_BLIP_AS_MISSION_CREATOR_BLIP, h, true);
		if (!loggedFirst && blipPlace.Count > 0) { loggedFirst = true; GssiLog.Write(Tag + "значков для покупки/продажи с карты: " + blipPlace.Count); }
		if (flagged.Count > 400) flagged.Clear();
	}
	private readonly Dictionary<int, string> ownedBlips = new Dictionary<int, string>();

	private void Add(Blip b, string id)
	{
		if (b == null || !b.Exists()) return;
		blipPlace[b.Handle] = id;
	}

	private void OnMap()
	{
		bool mouse = Game.IsKeyPressed(Keys.LButton);
		bool enter = Game.IsKeyPressed(Keys.Return);
		bool click = (mouse && !mouseWas) || (enter && !enterWas);
		mouseWas = mouse; enterWas = enter;
		if (!click) return;
		int hb = Function.Call<int>(Hash.GET_NEW_SELECTED_MISSION_CREATOR_BLIP);
		bool hov = Function.Call<bool>(Hash.IS_HOVERING_OVER_MISSION_CREATOR_BLIP);
		if (!hov || hb == 0 || !blipPlace.TryGetValue(hb, out string id) || !places.TryGetValue(id, out Menu.MapPlace p)) { clicks = 0; lastId = null; return; }

		try { if (!p.Owned && Function.Call<int>(Hash.GET_BLIP_ALPHA, hb) == 0) return; } catch { }
		if (id == lastId && Game.GameTime - lastClickAt <= 2000) clicks++; else clicks = 1;
		lastId = id; lastClickAt = Game.GameTime;
		if (clicks < 3) return;
		clicks = 0; lastId = null;
		GssiLog.Write(Tag + "3 нажатия: " + id + (p.Owned ? " (своё)" : " (продаётся)"));
		pending = p; pendingAt = Game.GameTime;
		Function.Call(Hash.SET_FRONTEND_ACTIVE, false);
	}

	private void OpenDlg()
	{
		Refresh(true);
		if (places.TryGetValue(dlg.Id, out Menu.MapPlace fresh)) dlg = fresh;
		dlgSell = dlg.Owned;
		dlgArmed = false; dlgAt = Game.GameTime; dlgResult = null;
	}

	private void CloseDlg()
	{
		dlg = null; dlgClosedAt = Game.GameTime;
	}

	private static string Money(long v) => "$" + v.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

	private void OnDialog()
	{
		Game.DisableControlThisFrame(GTA.Control.Attack);
		Game.DisableControlThisFrame(GTA.Control.Attack2);
		Game.DisableControlThisFrame(GTA.Control.Aim);
		Game.DisableControlThisFrame(GTA.Control.Phone);
		bool enter = Game.IsKeyPressed(Keys.Return) || Game.IsKeyPressed(Keys.LButton);
		bool back = Game.IsKeyPressed(Keys.RButton) || Game.IsKeyPressed(Keys.Back);

		if (!dlgArmed) { if (!enter && !back) dlgArmed = true; }
		if (Game.GameTime - dlgAt > 90000) { CloseDlg(); return; }
		string text;
		bool canAct = false;
		if (dlgResult != null) text = "~b~" + dlg.Name + "~s~~n~" + dlgResult + "~n~ПКМ / Backspace — закрыть";
		else if (!dlgSell) { text = "~b~Купить " + dlg.Name + " за " + Money(dlg.Price) + "?~s~~n~Enter или ЛКМ — купить~n~ПКМ / Backspace — назад"; canAct = true; }
		else
		{
			long v = -1;
			try { if (dlg.Sell != null && dlg.SellValue != null) v = dlg.SellValue(); } catch { }
			if (v >= 0) { text = "~b~Продать " + dlg.Name + " за " + Money(v) + "?~s~~n~Enter или ЛКМ — продать~n~ПКМ / Backspace — назад"; canAct = true; }
			else text = "~b~" + dlg.Name + "~s~~n~Это место не продаётся (сюжетное или продажи нет)~n~ПКМ / Backspace — закрыть";
		}
		GssiHint.Menu(text);
		if (!dlgArmed) return;
		if (back) { GssiLog.Write(Tag + "отмена " + dlg.Id); CloseDlg(); return; }
		if (!enter || !canAct) return;
		if (!ClickGuard.Allow("mapbuy|" + dlg.Id, 1500)) return;
		string err;
		if (!dlgSell)
		{
			try { err = dlg.Buy(); } catch (Exception ex) { err = "ошибка: " + ex.Message; }
			if (err == null)
			{
				GssiLog.Write(Tag + "куплено " + dlg.Id + " за " + dlg.Price);
				Menu.MapSaveRequest();
				GssiNotify.Purchase("Куплено: " + dlg.Name);
				dlgResult = "Куплено!";
			}
			else { GssiLog.Write(Tag + "не куплено " + dlg.Id + ": " + err); dlgResult = "~r~" + err; }
		}
		else
		{
			string r;
			try { r = dlg.Sell(); } catch (Exception ex) { r = "ошибка: " + ex.Message; }
			GssiLog.Write(Tag + "продажа " + dlg.Id + ": " + r);
			Menu.MapSaveRequest();
			dlgResult = r;
		}
		ForSaleBlipsScript.Soon = true;
		Refresh(true);
	}
}
