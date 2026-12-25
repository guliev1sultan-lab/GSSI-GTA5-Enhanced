using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class McKenzieCatalog
{
	internal const string Category = "field_hangar";

	private static readonly Vector3 Probe = new Vector3(2150f, 4787f, -47.377f);
	private static readonly Vector3 DoorMain = new Vector3(2150.57f, 4790.3f, 39.99f);

	private static readonly Vector3 SpawnInside = new Vector3(2151.8164f, 4785.1973f, -47.3749f);
	private static readonly Vector3 Laptop = new Vector3(2147.74f, 4785.293f, -47.37495f);
	private const float LaptopHeading = 270f;
	private static readonly Vector3 Bed = new Vector3(2153.5027f, 4788.4087f, -46.9049f);
	private static readonly Vector3 BedStand = new Vector3(2152.3952f, 4788.6665f, -47.3749f);
	private static readonly Vector3 Sofa = new Vector3(2150.3336f, 4789.504f, -47.375f);

	private static readonly string[] JobNames = { "Cargobob", "Угон самолёта (Plane Steal)", "Ratel Run", "Разгром конвоя (Rival Destroy)" };
	private static readonly string[] JobText =
	{
		"угнать DH-7 Iron Mule, подцепить оружие и доставить в ангар",
		"угнать Duster 300-H и сбросить оружие покупателям",
		"сигнальная ракета, груз на Ratel, доставка покупателям",
		"уничтожить конвой соперников на Dune FAV"
	};
	private static readonly long[] JobPay = { 35000L, 40000L, 40000L, 30000L };
	private const int JobCooldownSec = 300;

	private static readonly string[] OscarNames = { "Up and Running", "Подготовка: Mogul", "Подготовка: Intel", "Подготовка: Iron Mule", "Подготовка: Ammunition", "Финал: The Titan Job" };
	private const int OscarCooldownSec = 3600;

	private const long TitanPay = 500000L;

	private static int menu = -1;
	private static int row;
	private static bool sitting;
	private static int sitAt;

	internal static PropertyDef Def()
	{
		PropertyDef d = new PropertyDef
		{
			Category = Category,
			Title = "Ангар McKenzie Field",
			Brand = "Ангар McKenzie",
			Exclusive = true,
			Blip = 903,
			SafeCap = 0,
			Probe = Probe
		};
		d.Sites = new PropertyDef.Site[1]
		{
			new PropertyDef.Site
			{
				Name = "McKenzie Field (Grapeseed)",
				Price = 1475000L,
				Entrance = DoorMain,
				Inside = SpawnInside
			}
		};
		d.Sets = delegate(BusinessState b, Action<string, bool> set, Func<int, int> ch)
		{
			set("SET_BED", arg2: true);
			set("SET_LAPTOP", arg2: true);
			set("SET_24_2", arg2: true);
		};
		d.Inside = (PlayerState s, BusinessState b, Ped me, Action save) => Inside(s, b, me, save);
		return d;
	}

	internal const int CarWashBonus = 1500;

	private static bool Inside(PlayerState s, BusinessState b, Ped me, Action save)
	{
		if (menu >= 0)
		{
			MenuTick(s, b, me, save);
			return true;
		}
		if (sitting)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ Встать");
			if (Game.IsControlJustPressed(Control.Context) && Game.GameTime - sitAt > 800)
			{
				me.Task.ClearAll();
				sitting = false;
			}
			return true;
		}
		Vector3 p = me.Position;
		if (p.DistanceTo(Laptop) <= 1.2f)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ Ноутбук ангара McKenzie Field");
			if (Game.IsControlJustPressed(Control.Context))
			{
				me.Task.ClearAll();
				me.Heading = LaptopHeading;
				Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, me, "PROP_HUMAN_STAND_IMPATIENT", 0, true);
				menu = 0;
				row = 0;
			}
			return true;
		}
		if (p.DistanceTo(BedStand) <= 1.3f)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ Поспать (8 часов, сохранить)");
			if (Game.IsControlJustPressed(Control.Context))
			{
				Sleep(me, save);
			}
			return true;
		}
		if (p.DistanceTo(Sofa) <= 1.4f)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ Сесть");
			if (Game.IsControlJustPressed(Control.Context))
			{
				Function.Call(Hash.TASK_START_SCENARIO_AT_POSITION, me, "PROP_HUMAN_SEAT_ARMCHAIR", Sofa.X, Sofa.Y, Sofa.Z + 0.5f, 180f, 0, true, true);
				sitting = true;
				sitAt = Game.GameTime;
			}
			return true;
		}
		return false;
	}

	internal static void Sleep(Ped me, Action save) => Sleep(me, save, BedStand);

	internal static void Sleep(Ped me, Action save, Vector3 at)
	{
		Screen.FadeOut(800);
		Script.Wait(900);
		me.Position = at;
		Function.Call(Hash.ADD_TO_CLOCK_TIME, 8, 0, 0);
		me.Health = me.MaxHealth;
		try { save?.Invoke(); } catch { }
		Script.Wait(300);
		Screen.FadeIn(800);
		Notification.PostTicker("Вы выспались. Игра сохранена.", isImportant: false);
	}

	private static void Close(Ped me)
	{
		menu = -1;
		me.Task.ClearAll();
	}

	private static long Now => DateTime.UtcNow.Ticks / TimeSpan.TicksPerSecond;

	private static long Get(PlayerState s, string key)
	{
		return s.Data.TryGetValue(key, out string v) && long.TryParse(v, out long n) ? n : 0L;
	}

	private static void Set(PlayerState s, string key, long v) => s.Data[key] = v.ToString();

	private static string Wait(long until)
	{
		long left = until - Now;
		return left <= 0 ? "" : (left / 60 + ":" + (left % 60).ToString("00"));
	}

	private static void MenuTick(PlayerState s, BusinessState b, Ped me, Action save)
	{
		Game.DisableControlThisFrame(Control.Phone);
		Game.DisableControlThisFrame(Control.Attack);
		Game.DisableControlThisFrame(Control.Aim);
		int step = (int)Get(s, "mfm.step");
		string text;
		int count;
		if (menu == 0)
		{
			string[] items = { "Oscar Guzman Flies Again", step >= 1 ? "Запросить работу (Arms Trafficking)" : "Запросить работу — после «Up and Running»" };
			count = items.Length;
			text = "МАККЕНЗИ ФИЛД — АНГАР~n~" + Rows(items) + "~n~Enter — выбрать, Backspace — выйти";
		}
		else if (menu == 1)
		{
			long until = Get(s, "mfm.next");
			string w = Wait(until);
			string[] items = new string[OscarNames.Length];
			for (int i = 0; i < OscarNames.Length; i++)
			{
				string mark = i < step ? " ~g~(готово)~s~" : (i == step ? (w.Length > 0 ? " — пауза " + w : " ~y~(доступно)~s~") : " (закрыто)");
				items[i] = OscarNames[i] + mark;
			}
			count = items.Length;
			text = "OSCAR GUZMAN FLIES AGAIN~n~" + Rows(items) + "~n~Сотрудники выполняют бесплатно (зарплата и премия)~n~Enter — отправить, Backspace — назад";
		}
		else
		{
			string w = Wait(Get(s, "mfm.job"));
			string[] items = new string[JobNames.Length];
			for (int i = 0; i < JobNames.Length; i++)
			{
				items[i] = JobNames[i] + " — $" + JobPay[i].ToString("N0");
			}
			count = items.Length;
			text = "ЗАПРОСИТЬ РАБОТУ — ОСКАР~n~" + Rows(items) + "~n~" + JobText[Math.Min(row, JobText.Length - 1)]
				+ (w.Length > 0 ? "~n~~r~Следующий заказ через " + w + "~s~" : "") + "~n~Enter — отправить сотрудников, Backspace — назад";
		}
		GssiHint.Menu(text);
		if (Game.IsControlJustPressed(Control.FrontendUp)) row = (row + count - 1) % count;
		else if (Game.IsControlJustPressed(Control.FrontendDown)) row = (row + 1) % count;
		else if (Game.IsControlJustPressed(Control.FrontendCancel) || Game.IsControlJustPressed(Control.FrontendPause))
		{
			if (menu == 0) Close(me); else { menu = 0; row = 0; }
		}
		else if (Game.IsControlJustPressed(Control.FrontendAccept))
		{
			Accept(s, b, me, save, step);
		}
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

	private static void Accept(PlayerState s, BusinessState b, Ped me, Action save, int step)
	{
		if (menu == 0)
		{
			if (row == 0) { menu = 1; row = Math.Min(step, OscarNames.Length - 1); }
			else if (step >= 1) { menu = 2; row = 0; }
			else Notification.PostTicker("Сначала пройдите «Up and Running» в «Oscar Guzman Flies Again».", isImportant: false);
			return;
		}
		if (menu == 1)
		{
			if (row != step || step >= OscarNames.Length)
			{
				Notification.PostTicker(step >= OscarNames.Length ? "Серия Оскара пройдена. Работа — через «Запросить работу»." : "Сейчас доступно: " + OscarNames[step] + ".", isImportant: false);
				return;
			}
			if (Get(s, "mfm.next") > Now)
			{
				Notification.PostTicker("Оскар готовит следующий этап. Подождите " + Wait(Get(s, "mfm.next")) + ".", isImportant: false);
				return;
			}
			string label = "Оскар: " + OscarNames[step];
			if (CrewJobs.Busy(label)) return;
			bool final = step == OscarNames.Length - 1;

			CrewJobs.Send(Category, label, final ? TitanPay : 0L, 100, final ? 12 : 5, Away(me.Position));
			Set(s, "mfm.step", step + 1);
			Set(s, "mfm.next", step + 1 < OscarNames.Length ? Now + OscarCooldownSec : 0L);
			try { save?.Invoke(); } catch { }
			Close(me);
			return;
		}
		long next = Get(s, "mfm.job");
		if (next > Now)
		{
			Notification.PostTicker("У Оскара пока нет работы. Подождите " + Wait(next) + ".", isImportant: false);
			return;
		}
		string jl = "оружие: " + JobNames[row];
		if (CrewJobs.Busy(jl)) return;
		CrewJobs.Send(Category, jl, JobPay[row], 90, 6, Away(me.Position));
		Set(s, "mfm.job", Now + JobCooldownSec);
		try { save?.Invoke(); } catch { }
		Close(me);
	}

	private static Vector3 Away(Vector3 _)
	{
		Random r = new Random();
		double a = r.NextDouble() * Math.PI * 2.0;
		float dist = 1500f + (float)r.NextDouble() * 2500f;
		Vector3 p = DoorMain + new Vector3((float)Math.Cos(a) * dist, (float)Math.Sin(a) * dist, 0f);
		return World.GetNextPositionOnStreet(p);
	}

	internal static void Reset()
	{
		menu = -1;
		sitting = false;
	}
}
