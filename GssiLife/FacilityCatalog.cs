using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class FacilityCatalog
{
	internal const string Category = "facility";

	private const int OptStyle = 0, OptGraphic = 1, OptSleep = 2, OptCannon = 3, OptSecurity = 4, OptLounge = 5, OptGlass = 6;

	internal static readonly Vector3 OnlineProbe = new Vector3(345.0041f, 4842.001f, -59.9997f);
	private static readonly Vector3 Probe = new Vector3(430.9214f, 4819.8022f, -59.2f);

	private static readonly Vector3 LiftPanel = new Vector3(486.7887f, 4819.826f, -59.3828f);
	private static readonly Vector3 Planning = new Vector3(352.3f, 4874.5f, -60.7974f);
	private static readonly Vector3 Cannon = new Vector3(331.0342f, 4830.498f, -59.3721f);
	private const float CannonHeading = 124.95f;
	private static readonly Vector3 Bed1 = new Vector3(364.43f, 4824.688f, -58.96f);
	private static readonly Vector3 Bed2 = new Vector3(364.267f, 4825.15f, -58.985f);
	private static readonly Vector3 BoundsMin = new Vector3(275f, 4700f, -72f);
	private static readonly Vector3 BoundsMax = new Vector3(550f, 4945f, -32f);

	private static readonly string[] Acts = { "Акт I: Утечка данных", "Акт II: Проект «Богдан»", "Акт III: Сценарий судного дня" };

	private static readonly long[] ActPay = { 975000L, 1185000L, 1425000L };
	private const int ActCooldownSec = 3600;

	private const long CannonPrice = 750000L;
	private const int CannonCooldownSec = 2880;

	private static int menu = -1;
	private static int row;
	private static bool timecycle;

	internal static PropertyDef Def()
	{
		PropertyDef d = new PropertyDef
		{
			Category = Category,
			Title = "Объект Судного дня",
			Brand = "Объект",
			Exclusive = true,
			Blip = 590,
			SafeCap = 0,
			Probe = Probe
		};
		MazeBankData.Listing[] l = MazeBankData.Facilities;
		d.Sites = new PropertyDef.Site[l.Length];
		for (int i = 0; i < l.Length; i++)
		{
			d.Sites[i] = new PropertyDef.Site
			{
				Name = SiteName(i),
				Price = l[i].Price,
				Entrance = new Vector3(l[i].X, l[i].Y, l[i].Z),
				Inside = LiftPanel
			};
		}
		string[] nine = { "1", "2", "3", "4", "5", "6", "7", "8", "9" };
		d.Options = new PropertyDef.Option[7]
		{
			Opt("Стиль", Prefix("Стиль ", nine), new long[9] { 150000L, 187500L, 225000L, 262500L, 300000L, 337500L, 375000L, 412500L, 450000L }),
			Opt("Рисунок", Prefix("Рисунок ", nine), new long[9] { 65000L, 77000L, 90500L, 106500L, 124000L, 134000L, 145500L, 159500L, 175000L }),
			Opt("Спальные комнаты", new string[4] { "Нет", "Комнаты 1", "Комнаты 2", "Комнаты 3" }, new long[4] { 0L, 150000L, 235000L, 290000L }),
			Opt("Орбитальная пушка", new string[2] { "Нет", "Да" }, new long[2] { 0L, 900000L }),
			Opt("Комната охраны", new string[2] { "Нет", "Да" }, new long[2] { 0L, 775000L }),
			Opt("Лаунж", new string[3] { "Лаунж 1", "Лаунж 2", "Лаунж 3" }, new long[3] { 50000L, 185500L, 245000L }),
			Opt("Тонировка стёкол", new string[2] { "Нет", "Да" }, new long[2] { 0L, 95000L })
		};
		d.Sets = delegate(BusinessState b, Action<string, bool> set, Func<int, int> ch)
		{
			set("set_int_02_shell", arg2: true);
			int lounge = Clamp(ch(OptLounge), 0, 2);
			for (int i = 0; i < 3; i++) set("set_int_02_lounge" + (i + 1), i == lounge);
			int sleep = Clamp(ch(OptSleep), 0, 3);
			set("set_int_02_no_sleep", sleep == 0);
			set("set_int_02_sleep", sleep == 1);
			set("set_int_02_sleep2", sleep == 2);
			set("set_int_02_sleep3", sleep == 3);
			bool sec = ch(OptSecurity) == 1;
			set("set_int_02_security", sec);
			set("set_int_02_no_security", !sec);
			bool cannon = ch(OptCannon) == 1;
			set("set_int_02_cannon", cannon);
			set("set_int_02_no_cannon", !cannon);
			int graphic = Clamp(ch(OptGraphic), 0, 8);
			for (int i = 0; i < 9; i++) set("set_int_02_decal_0" + (i + 1), i == graphic);
		};
		d.Tints = delegate(int id, BusinessState b)
		{
			int tint = Clamp(d.Choice(b, OptStyle), 0, 8) + 1;
			string[] tinted =
			{
				"set_int_02_shell", "set_int_02_lounge1", "set_int_02_lounge2", "set_int_02_lounge3",
				"set_int_02_no_sleep", "set_int_02_sleep", "set_int_02_sleep2", "set_int_02_sleep3",
				"set_int_02_security", "set_int_02_no_security", "set_int_02_cannon", "set_int_02_no_cannon"
			};
			foreach (string n in tinted)
			{
				Function.Call(Hash.SET_INTERIOR_ENTITY_SET_TINT_INDEX, id, n, tint);
			}
		};
		d.Inside = (PlayerState s, BusinessState b, Ped me, Action save) => Inside(d, s, b, me, save);
		d.Tick = delegate(PlayerState s, BusinessState b, Action save)
		{

			if (timecycle && !InBounds(Game.Player.Character.Position))
			{
				Function.Call(Hash.CLEAR_TIMECYCLE_MODIFIER);
				timecycle = false;
				menu = -1;
			}
		};
		return d;
	}

	private static string SiteName(int i)
	{
		string[] n = { "Grand Senora Desert", "Route 68", "Sandy Shores", "Mount Gordo", "Paleto Bay", "Lago Zancudo", "Zancudo River", "Ron Alternates Wind Farm", "Land Act Reservoir" };
		return i < n.Length ? n[i] : MazeBankData.Facilities[i].NameEn;
	}

	private static PropertyDef.Option Opt(string label, string[] names, long[] prices)
	{
		return new PropertyDef.Option { Label = label, Names = names, Prices = prices };
	}

	private static string[] Prefix(string p, string[] a)
	{
		string[] r = new string[a.Length];
		for (int i = 0; i < a.Length; i++) r[i] = p + a[i];
		return r;
	}

	private static int Clamp(int v, int lo, int hi) => v < lo ? lo : (v > hi ? hi : v);

	private static bool InBounds(Vector3 p)
	{
		return p.X > BoundsMin.X && p.X < BoundsMax.X && p.Y > BoundsMin.Y && p.Y < BoundsMax.Y && p.Z > BoundsMin.Z && p.Z < BoundsMax.Z;
	}

	private static bool Inside(PropertyDef d, PlayerState s, BusinessState b, Ped me, Action save)
	{
		if (!timecycle)
		{
			Function.Call(Hash.SET_TIMECYCLE_MODIFIER, "mp_x17dlc_int_02_tint" + (Clamp(d.Choice(b, OptStyle), 0, 8) + 1));
			timecycle = true;
		}
		if (menu >= 0)
		{
			MenuTick(d, s, b, me, save);
			return true;
		}
		Vector3 p = me.Position;
		if (p.DistanceTo(Planning) <= 1.5f)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ Экран планирования ограбления");
			if (Game.IsControlJustPressed(Control.Context)) { menu = 0; row = 0; }
			return true;
		}
		if (d.Choice(b, OptCannon) == 1 && p.DistanceTo(Cannon) <= 1.3f)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ Орбитальная пушка");
			if (Game.IsControlJustPressed(Control.Context))
			{
				me.Heading = CannonHeading;
				menu = 1;
				row = 0;
			}
			return true;
		}
		if (d.Choice(b, OptSleep) > 0 && (p.DistanceTo(Bed1) <= 1.6f || p.DistanceTo(Bed2) <= 1.6f))
		{
			GssiHint.Frame("~INPUT_CONTEXT~ Поспать (8 часов, сохранить)");
			if (Game.IsControlJustPressed(Control.Context))
			{
				McKenzieCatalog.Sleep(me, save, p);
			}
			return true;
		}
		return false;
	}

	private static long Now => DateTime.UtcNow.Ticks / TimeSpan.TicksPerSecond;

	private static long Get(PlayerState s, string key) => s.Data.TryGetValue(key, out string v) && long.TryParse(v, out long n) ? n : 0L;

	private static void Set(PlayerState s, string key, long v) => s.Data[key] = v.ToString();

	private static string Left(long until)
	{
		long left = until - Now;
		return left <= 0 ? "" : (left / 60 + ":" + (left % 60).ToString("00"));
	}

	private static string Rows(string[] items)
	{
		string r = "";
		for (int i = 0; i < items.Length; i++)
		{
			r += (i == row ? "~y~> " : "   ") + items[i] + (i == row ? "~s~" : "") + (i < items.Length - 1 ? "~n~" : "");
		}
		return r;
	}

	private static void MenuTick(PropertyDef d, PlayerState s, BusinessState b, Ped me, Action save)
	{
		Game.DisableControlThisFrame(Control.Phone);
		Game.DisableControlThisFrame(Control.Attack);
		Game.DisableControlThisFrame(Control.Aim);
		int count;
		if (menu == 0)
		{
			int act = (int)Get(s, "dday.act");
			string w = Left(Get(s, "dday.next"));
			string[] items = new string[Acts.Length];
			for (int i = 0; i < Acts.Length; i++)
			{
				string mark = i < act ? " ~g~(пройден)~s~" : (i == act ? (w.Length > 0 ? " — пауза " + w : " ~y~(доступно)~s~") : " (закрыто)");
				items[i] = Acts[i] + " — $" + ActPay[i].ToString("N0") + mark;
			}
			count = items.Length;
			GssiHint.Menu("ОГРАБЛЕНИЕ «СУДНЫЙ ДЕНЬ»~n~" + Rows(items) + "~n~Подготовку и финал делают ваши сотрудники (зарплата и премия)~n~Enter — отправить, Backspace — выйти");
		}
		else
		{
			string w = Left(Get(s, "dday.cannon"));
			string[] items = { "Удар по метке на карте — $" + CannonPrice.ToString("N0") };
			count = items.Length;
			GssiHint.Menu("ОРБИТАЛЬНАЯ ПУШКА~n~" + Rows(items) + (w.Length > 0 ? "~n~~r~Перезарядка: " + w + "~s~" : "") + "~n~Поставьте метку на карте. Enter — удар, Backspace — выйти");
		}
		if (Game.IsControlJustPressed(Control.FrontendUp)) row = (row + count - 1) % count;
		else if (Game.IsControlJustPressed(Control.FrontendDown)) row = (row + 1) % count;
		else if (Game.IsControlJustPressed(Control.FrontendCancel) || Game.IsControlJustPressed(Control.FrontendPause)) menu = -1;
		else if (Game.IsControlJustPressed(Control.FrontendAccept))
		{
			if (menu == 0) StartAct(s, me, save); else Strike(s, save);
		}
	}

	private static void StartAct(PlayerState s, Ped me, Action save)
	{
		int act = (int)Get(s, "dday.act");
		if (act >= Acts.Length) { Notification.PostTicker("Ограбление «Судный день» пройдено.", isImportant: false); return; }
		if (row != act) { Notification.PostTicker("Сейчас доступно: " + Acts[act] + ".", isImportant: false); return; }
		long next = Get(s, "dday.next");
		if (next > Now) { Notification.PostTicker("Агент 14 готовит следующий акт. Подождите " + Left(next) + ".", isImportant: false); return; }
		string label = "Судный день: " + Acts[act];
		if (CrewJobs.Busy(label)) return;
		CrewJobs.Send(Category, label, ActPay[act], 100, 10 + act * 4, Away());
		Set(s, "dday.act", act + 1);
		Set(s, "dday.next", act + 1 < Acts.Length ? Now + ActCooldownSec : 0L);
		try { save?.Invoke(); } catch { }
		menu = -1;
	}

	private static void Strike(PlayerState s, Action save)
	{
		long next = Get(s, "dday.cannon");
		if (next > Now) { Notification.PostTicker("Пушка перезаряжается: " + Left(next) + ".", isImportant: false); return; }
		if (!Game.IsWaypointActive) { Notification.PostTicker("Поставьте метку на карте — туда ударит пушка.", isImportant: false); return; }
		if (!BusinessBank.Need(Category, CannonPrice)) { Notification.PostTicker("Не хватает денег: нужно $" + CannonPrice.ToString("N0") + ".", isImportant: false); return; }
		Vector3 w = World.WaypointPosition;
		float z = World.GetGroundHeight(new Vector2(w.X, w.Y));
		if (z == 0f) z = w.Z;
		GssiLedger.Expense(Category, CannonPrice, "Орбитальная пушка: удар");
		Function.Call(Hash.ADD_EXPLOSION, w.X, w.Y, z, 59, 1f, true, false, 1f, false);
		Set(s, "dday.cannon", Now + CannonCooldownSec);
		try { save?.Invoke(); } catch { }
		Notification.PostTicker("~r~Орбитальный удар нанесён.~s~ Перезарядка 48 минут.", isImportant: true);
		menu = -1;
	}

	private static Vector3 Away()
	{
		Random r = new Random();
		double a = r.NextDouble() * Math.PI * 2.0;
		float dist = 1500f + (float)r.NextDouble() * 2500f;
		Vector3 from = Game.Player.Character.Position;
		return World.GetNextPositionOnStreet(new Vector3(from.X + (float)Math.Cos(a) * dist, from.Y + (float)Math.Sin(a) * dist, 0f));
	}
}
