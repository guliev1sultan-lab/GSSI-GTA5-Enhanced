using System;
using System.Globalization;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife.Heists;

internal static class HeistMenu
{
	private static readonly ObjectPool pool = new ObjectPool();
	private static readonly NativeMenu main = new NativeMenu("Ограбления", "GSSI");
	private static readonly NativeMenu heistMenu = new NativeMenu("Ограбления", "");
	private static PlayerState state;
	private static Action save;
	private static Heist sel;
	private static bool built;
	private static Blip[] startBlips;

	internal static bool BoardPoint = false;

	internal const bool Enabled = false;
	private static readonly Vector3 Board = new Vector3(2712.729f, -369.3823f, -55.7f);

	internal static bool Visible => pool.AreAnyVisible;

	internal static void Open()
	{
		if (!Enabled) { GTA.UI.Notification.PostTicker(CityRobbery.MissionsOffText, false); return; }
		Build();
		Fill();
		main.Visible = true;
		GssiLog.Write("heist menu: open");
	}

	internal static void Tick(PlayerState s, Action saveAction, bool otherMenuOpen)
	{
		if (!Enabled) return;
		state = s;
		save = saveAction;
		if (s == null) return;
		Build();
		pool.Process();
		HeistRun.Tick();
		HeistCrew.Tick(s, CrewDone);
		if (startBlips == null) MakeStartBlips();
		if (otherMenuOpen || pool.AreAnyVisible || HeistRun.Active) return;
		StartPoints();
	}

	internal static void Cleanup()
	{
		try { HeistRun.Shutdown(); } catch (Exception ex) { GssiLog.Write("heist cleanup run: " + ex.Message); }
		try { HeistCrew.Cleanup(); } catch (Exception ex) { GssiLog.Write("heist cleanup crew: " + ex.Message); }
		if (startBlips != null)
			foreach (Blip b in startBlips)
				try { if (b != null && b.Exists()) b.Delete(); } catch { }
		startBlips = null;
		try { main.Visible = false; heistMenu.Visible = false; } catch { }
	}

	private static void MakeStartBlips()
	{

		startBlips = new Blip[0];
		if (startBlips != null) return;
		var list = new System.Collections.Generic.List<Blip>();
		foreach (Heist h in HeistData.All)
		{
			if (h.Starts.Length == 0 || h.Id == "job247" || h.Id == "silthouse" || h.Id == "cayo") continue;
			foreach (Vector3 st in h.Starts)
			{
				Blip bl = BlipReg.Make(st);
				bl.Sprite = BlipSprite.Heist;
				bl.Color = BlipColor.Green;
				bl.IsShortRange = true;
				bl.Name = "Ограбление: " + h.Name;
				list.Add(bl);
			}
		}
		startBlips = list.ToArray();
		GssiLog.Write("heist: blips H created " + startBlips.Length + " (E at the marker starts the robbery)");
	}

	private static void StartPoints()
	{
		Ped me = Game.Player.Character;
		if (me == null || me.IsDead) return;
		bool inCar = me.IsInVehicle();
		Vector3 pos = me.Position;
		if (!inCar && BoardPoint && pos.DistanceTo(Board) < 1.5f)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ — доска ограблений");
			if (Game.IsControlJustPressed(GTA.Control.Context)) Open();
			return;
		}
		foreach (Heist h in HeistData.All)
			foreach (Vector3 st in h.Starts)
			{
				float flat = new Vector2(pos.X - st.X, pos.Y - st.Y).Length(); if (flat >= 0f) continue;
				if (flat > 40f || Math.Abs(pos.Z - st.Z) > 12f) continue;
				World.DrawMarker(MarkerType.VerticalCylinder, st - new Vector3(0, 0, 0.9f), Vector3.Zero, Vector3.Zero, new Vector3(1.6f, 1.6f, 0.5f), System.Drawing.Color.FromArgb(140, 93, 229, 120));
				if (flat < 2.2f && Math.Abs(pos.Z - st.Z) < 3.5f)
				{
					if (inCar)
					{
						GssiHint.Frame("Выйдите из машины — ограбление: " + h.Name);
						return;
					}
					GssiHint.Frame("~INPUT_CONTEXT~ — ограбление: " + h.Name);
					if (Game.IsControlJustPressed(GTA.Control.Context)) { GssiLog.Write("heist: start point E " + h.Id); Build(); ShowHeist(h); }
					return;
				}
			}
	}

	private static void Build()
	{
		if (built) return;
		built = true;
		pool.Add(main);
		pool.Add(heistMenu);
		main.Shown += (s, e) => Fill();
	}

	private static void Fill()
	{
		main.Clear();
		if (HeistRun.Active)
		{
			var cur = new NativeItem("Отменить: " + HeistRun.Title, "Остановить текущее ограбление (добыча не засчитается)");
			cur.Activated += (s, e) => { HeistRun.Abort("по вашему решению"); main.Visible = false; };
			main.Add(cur);
		}
		foreach (HeistKind k in new[] { HeistKind.HitNRun, HeistKind.FullSetup, HeistKind.Freeform })
		{
			var head = new NativeItem("— " + new Heist { Kind = k }.Category + " —", "") { Enabled = false };
			main.Add(head);
			foreach (Heist h in HeistData.All.Where(x => x.Kind == k))
			{
				Heist hh = h;
				string st = HeistCrew.Status(h.Id) ?? (HeistRun.Active && HeistRun.Current == h ? "идёт" : Ready(h) ? "готово к финалу" : PrepsDone(h) + "/" + h.Preps.Length);
				var it = new NativeItem(h.Name, h.Desc + "~n~Выплата $" + h.MinPay.ToString("N0") + "–$" + h.MaxPay.ToString("N0") + ", сложность " + h.Diff + "/5, пройдено " + Done(h) + " раз.", h.Kind == HeistKind.HitNRun ? (HeistCrew.Status(h.Id) ?? "") : st);
				it.Activated += (s, e) => ShowHeist(hh);
				main.Add(it);
			}
		}
	}

	internal static void OpenHeist(string id) { if (!Enabled) { GTA.UI.Notification.PostTicker(CityRobbery.MissionsOffText, false); return; } Build(); Heist h = HeistData.ById(id); if (h != null) ShowHeist(h); else Open(); }

	private static void ShowHeist(Heist h)
	{
		sel = h;
		heistMenu.Clear();
		heistMenu.Name = h.Name;
		bool busy = HeistCrew.Busy(h.Id) || HeistRun.Active;
		string busyWhy = HeistRun.Active ? "Сейчас идёт: " + HeistRun.Title : HeistCrew.Status(h.Id);
		heistMenu.Add(new NativeItem("Сложность " + h.Diff + "/5 · $" + h.MinPay.ToString("N0") + "–$" + h.MaxPay.ToString("N0"), h.Desc) { Enabled = false });
		var route = new NativeItem("Маршрут к месту", "Метка и маршрут к началу ограбления");
		route.Activated += (s, e) =>
		{
			if (h.Starts.Length == 0)
			{
				Notification.PostTicker("Подойдите к любому банкомату на улице (до " + (int)HeistRun.AtmRadius + " м) и выберите «Финал — сам».", true);
				heistMenu.Visible = false;
				return;
			}
			Vector3 p = h.Starts.OrderBy(x => x.DistanceTo(Game.Player.Character.Position)).First();
			Function.Call(Hash.SET_NEW_WAYPOINT, p.X, p.Y);
			heistMenu.Visible = false;
		};
		heistMenu.Add(route);
		int mask = Mask(h);
		for (int i = 0; i < h.Preps.Length; i++)
		{
			int idx = i;
			HeistPrep p = h.Preps[i];
			bool done = (mask & (1 << i)) != 0;
			string tag = done ? "готово" : h.Kind == HeistKind.Freeform ? "по желанию" : "нужно";
			var self = new NativeItem("Подготовка: " + p.Name + " — сам", PrepText(p), tag) { Enabled = !busy };
			self.Activated += (s, e) => StartSelf(h, idx);
			var crew = new NativeItem("Подготовка: " + p.Name + " — рабочие", "Рабочие сделают сами: ~" + HeistCrew.Minutes(h, idx) + " мин, удача " + HeistCrew.Chance(h, idx, 0) + "%. Зарплата $" + NpcDelivery.WagePerHour + "/игровой час и премия $" + NpcDelivery.BonusMin + "–" + NpcDelivery.BonusMax + ".", tag) { Enabled = !busy };
			crew.Activated += (s, e) => SendCrew(h, idx);
			heistMenu.Add(self);
			heistMenu.Add(crew);
		}
		bool ready = Ready(h);
		string fin = ready ? (h.Kind == HeistKind.Freeform && h.Preps.Length > 0 ? "подготовок: " + PrepsDone(h) + " (+" + (int)((Mul(h) - 1f) * 100) + "% добычи)" : "") : "сначала подготовки";
		var fself = new NativeItem("Финал — сам", "Вы идёте сами: метка на карте, взлом, добыча, уход от погони.", fin) { Enabled = ready && !busy };
		fself.Activated += (s, e) => StartSelf(h, -1);
		var fcrew = new NativeItem("Финал — отправить рабочих", "Рабочие идут без вас: ~" + HeistCrew.Minutes(h, -1) + " мин, удача " + HeistCrew.Chance(h, -1, PrepsDone(h)) + "%. Вся добыча ваша, им — зарплата и премия.", fin) { Enabled = ready && !busy };
		fcrew.Activated += (s, e) => SendCrew(h, -1);
		heistMenu.Add(fself);
		heistMenu.Add(fcrew);
		if (busy && busyWhy != null) heistMenu.Add(new NativeItem(busyWhy, "") { Enabled = false });
		main.Visible = false;
		heistMenu.Visible = true;
	}

	private static string PrepText(HeistPrep p) =>
		p.Kind == PrepKind.Steal ? "Угнать «" + p.Name + "» и пригнать к метке." : p.Kind == PrepKind.Collect ? "Забрать «" + p.Name + "» (возможна охрана) и привезти." : "Съездить и осмотреть место.";

	private static void StartSelf(Heist h, int prep)
	{
		heistMenu.Visible = false;
		HeistRun.Start(h, prep, Mul(h), (ok, take) => SelfDone(h, prep, ok, take));
	}

	private static void SendCrew(Heist h, int prep)
	{
		heistMenu.Visible = false;
		HeistCrew.Send(state, h, prep, HeistCrew.Chance(h, prep, PrepsDone(h)), Mul(h));
		Save();
	}

	private static void SelfDone(Heist h, int prep, bool ok, long take) => Result(h, prep, ok, take, "сами");

	private static void CrewDone(string id, int prep, bool ok, long pay)
	{
		Heist h = HeistData.ById(id);
		if (h != null) Result(h, prep, ok, pay, "рабочие");
	}

	private static void Result(Heist h, int prep, bool ok, long take, string who)
	{
		if (state == null) return;
		if (ok && prep >= 0)
		{
			SetMask(h, Mask(h) | (1 << prep));
			Notification.PostTicker("~g~Подготовка готова:~s~ " + h.Preps[prep].Name + (Ready(h) && h.Kind == HeistKind.FullSetup ? ". ~y~Финал открыт!" : "."), true);
		}
		else if (ok)
		{
			if (take > 0)
			{
				GssiLedger.Income("heists", take, "Ограбление: " + h.Name + " (" + who + ")");
			}
			state.Data["heist.done." + h.Id] = (Done(h) + 1).ToString(CultureInfo.InvariantCulture);
			if (h.Preps.Length > 0) SetMask(h, 0);
			BigMessageShow("ОГРАБЛЕНИЕ УДАЛОСЬ", h.Name + " — $" + take.ToString("N0"));
		}
		Save();
	}

	private static void BigMessageShow(string title, string text)
	{
		try { Notification.PostTicker("~g~" + title + "~s~ " + text, true); }
		catch { }
	}

	private static int Mask(Heist h) => state != null && state.Data.TryGetValue("heist.prep." + h.Id, out string v) && int.TryParse(v, out int m) ? m : 0;

	private static void SetMask(Heist h, int m) => state.Data["heist.prep." + h.Id] = m.ToString(CultureInfo.InvariantCulture);

	private static int Done(Heist h) => state != null && state.Data.TryGetValue("heist.done." + h.Id, out string v) && int.TryParse(v, out int n) ? n : 0;

	private static int PrepsDone(Heist h)
	{
		int m = Mask(h), n = 0;
		for (int i = 0; i < h.Preps.Length; i++) if ((m & (1 << i)) != 0) n++;
		return n;
	}

	private static bool Ready(Heist h) => h.Kind != HeistKind.FullSetup || PrepsDone(h) == h.Preps.Length;

	private static float Mul(Heist h) => h.Kind == HeistKind.Freeform ? 1f + 0.05f * PrepsDone(h) : 1f;

	private static void Save()
	{
		try { save?.Invoke(); } catch (Exception ex) { GssiLog.Write("heist save: " + ex.Message); }
	}
}
