using System;
using GTA;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal static class KosatkaShop
{
	private static readonly ObjectPool pool = new ObjectPool();
	private static readonly NativeMenu manage = new NativeMenu("Kosatka", "Подводная лодка");
	private static readonly NativeMenu places = new NativeMenu("Kosatka", "Перегнать лодку");
	private static bool built;
	private static PlayerState state;
	private static Action save;

	internal static bool Visible => (built && pool.AreAnyVisible) || WarstockWindow.Visible;

	private static void Build()
	{
		if (built) return;
		built = true;
		pool.Add(manage);
		pool.Add(places);
	}

	internal static void Tick()
	{
		if (!built) return;
		pool.Process();
		if (pool.AreAnyVisible) MenuWheel.Tick(pool);
	}

	internal static void Cleanup()
	{
		if (built) pool.HideAll();
	}

	internal static void Open(PlayerState s, Action saveState)
	{
		if (s == null) return;
		if (built) pool.HideAll();
		WarstockWindow.Open(WarstockWindow.Page.Kosatka, s, saveState, false);
	}

	internal static void OpenFromWarstock(PlayerState s, Action saveState)
	{
		GssiLog.Write("kosatka: opened from Warstock -> window");
		if (built) pool.HideAll();
		WarstockWindow.OpenFromBrowser(WarstockWindow.Page.Kosatka, s, saveState);
	}

	internal static void OpenManage(PlayerState s, Action saveState)
	{
		if (s == null || !KosatkaCore.Owned(s)) return;
		state = s;
		save = saveState;
		Build();
		pool.HideAll();
		FillManage();
	}

	private static void FillManage()
	{
		manage.Clear();
		bool out_ = KosatkaWorld.Sub != null && KosatkaWorld.Sub.Exists();
		NativeItem request = new NativeItem(out_ ? "Вызвать к ближайшему месту ещё раз" : "Вызвать Kosatka", "Лодка всплывёт у ближайшего из 12 мест у берега (как «Запросить Kosatka» в онлайне)");
		request.Activated += delegate
		{
			manage.Visible = false;
			KosatkaWorld.Request(state, save);
		};
		manage.Add(request);
		NativeItem move = new NativeItem("Перегнать в место…", "12 мест у берега, перегон $" + KosatkaWorld.FastTravelPrice.ToString("N0"));
		move.Activated += delegate { FillPlaces(); manage.Visible = false; places.Visible = true; };
		manage.Add(move);
		if (out_)
		{
			NativeItem gps = new NativeItem("Метка на лодку", "Поставить путевую точку к Kosatka");
			gps.Activated += delegate
			{
				Vehicle v = KosatkaWorld.Sub;
				if (v != null && v.Exists()) World.WaypointPosition = v.Position;
			};
			manage.Add(gps);
			NativeItem ret = new NativeItem("Отправить лодку на базу", "Убрать Kosatka с карты");
			ret.Activated += delegate { manage.Visible = false; KosatkaWorld.Return(state, save); };
			manage.Add(ret);
		}
		NativeItem up = new NativeItem("Улучшения и окраска (Warstock)", "Ракеты, сонар, мастерская, Sparrow, Avisa, окраска, флаг");
		up.Activated += delegate
		{
			pool.HideAll();
			WarstockWindow.Open(WarstockWindow.Page.Kosatka, state, save, false);
		};
		manage.Add(up);
		manage.Visible = true;
	}

	private static void FillPlaces()
	{
		places.Clear();
		for (int i = 0; i < 12; i++)
		{
			int k = i;
			NativeItem it = new NativeItem(KosatkaWorld.PlaceName(i), "", "$" + KosatkaWorld.FastTravelPrice.ToString("N0"));
			it.Activated += delegate
			{
				places.Visible = false;
				KosatkaWorld.SendTo(state, k, save, true);
			};
			places.Add(it);
		}
	}
}
