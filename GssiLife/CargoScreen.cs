using System;
using GTA;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class CargoScreen
{
	private static readonly string[] BuyerNames = new string[3] { "East Carraway Holdings", "Chiliad International", "Tsetse Import Exports" };

	private static readonly int[] Percent = new int[3] { 100, 50, 20 };

	private Scaleform movie;

	private Func<int, long, bool> sell;

	private Action onClose;

	private int stock;

	private int pending = -1;

	private int eventSel = -1;

	private int resultExpires;

	private string whName;

	internal bool Active => movie != null;

	internal static int Crates(int stock, int buyer)
	{
		return (buyer == 0) ? stock : ((int)Math.Round((double)(stock * Percent[buyer]) / 100.0));
	}

	internal static bool Offered(int stock, int buyer)
	{
		return stock > 0 && (buyer == 0 || (stock >= 2 && buyer == 1) || (stock > 2 && buyer == 2)) && Crates(stock, buyer) > 0;
	}

	internal static long Pay(int stock, int buyer)
	{
		return Offered(stock, buyer) ? CargoCore.SellTotal(Crates(stock, buyer)) : 0;
	}

	internal void Open(string name, string area, int size, int capacity, int crates, PlayerState s, Func<int, long, bool> sale, Action closed)
	{
		whName = name;
		stock = crates;
		sell = sale;
		onClose = closed;
		pending = -1;
		eventSel = -1;
		movie = new Scaleform("warehouse");
		int num = Game.GameTime + 3000;
		while (!movie.IsLoaded && Game.GameTime < num)
		{
			Script.Yield();
		}
		if (!movie.IsLoaded)
		{
			GssiLog.Write("cargo: warehouse movie did not load");
			Close();
			return;
		}
		long val = Stat(s, "earned");
		long num2 = Stat(s, "sales");
		long tries = Math.Max(num2, Stat(s, "saleTries"));
		movie.CallFunction("SET_PLAYER_DATA", "Franklin", OrgNameOf(s), (float)Pct(num2, tries), (int)num2, (int)Math.Min(2147483647L, val));
		object[] array = new object[12];
		for (int i = 0; i < 3; i++)
		{
			bool flag = Offered(crates, i);
			array[i * 3] = (flag ? BuyerNames[i] : "");
			array[i * 3 + 1] = (flag ? (Crates(crates, i) + ((Crates(crates, i) == 1) ? " ящик" : " ящ.")) : "");
			array[i * 3 + 2] = (int)(flag ? Pay(crates, i) : (-1));
		}
		array[9] = "";
		array[10] = "";
		array[11] = -1;
		movie.CallFunction("SET_BUYER_DATA", array);
		movie.CallFunction("SET_WAREHOUSE_DATA", name, area, "", size, capacity, crates, -1, 0, 0);
	}

	internal static string OrgNameOf(PlayerState s)
	{
		string value;
		return (s != null && s.Data.TryGetValue("office.orgname", out value) && value.Length > 0) ? value : "Franklin";
	}

	internal static void Add(PlayerState s, string k, long n)
	{
		if (s != null)
		{
			s.Data["cargo.stat." + k] = (Stat(s, k) + n).ToString();
		}
	}

	private static int Pct(long done, long tries)
	{
		return (tries > 0) ? ((int)Math.Max(0.0, Math.Min(100.0, Math.Floor((double)done * 100.0 / (double)tries)))) : 0;
	}

	private static bool AllSv(PlayerState s)
	{
		for (int i = 0; i < SpecialVehicleCatalog.Price.Length; i++)
		{
			if (!SpecialVehicleCatalog.Unlocked(s, i))
			{
				return false;
			}
		}
		return true;
	}

	internal static object[] OfficePlayerData(PlayerState s, string org, float officeX, float officeY)
	{
		long num = Stat(s, "buys");
		long tries = Stat(s, "buyTries");
		long num2 = Stat(s, "sales");
		long tries2 = Math.Max(num2, Stat(s, "saleTries"));
		long num3 = SpecialVehicleCatalog.Steals(s);
		long tries3 = Math.Max(num3, Stat(s, "vStealTries"));
		long num4 = Stat(s, "vSold");
		long tries4 = Math.Max(num4, Stat(s, "vSaleTries"));
		return new object[18]
		{
			"Franklin",
			true,
			(float)Math.Min(2147483647L, Stat(s, "earned")),
			(int)num,
			(float)Pct(num, tries),
			(int)num2,
			(float)Pct(num2, tries2),
			org,
			(int)num3,
			(float)Pct(num3, tries3),
			(int)num4,
			(float)Pct(num4, tries4),
			(int)Math.Min(2147483647L, Stat(s, "vEarned")),
			AllSv(s),
			officeX,
			officeY,
			true,
			true
		};
	}

	internal static long Stat(PlayerState s, string k)
	{
		string value;
		long result;
		return (s.Data.TryGetValue("cargo.stat." + k, out value) && long.TryParse(value, out result)) ? result : 0;
	}

	private static bool Pressed(int c)
	{
		return Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, c) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, c);
	}

	internal void Tick()
	{

		if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_RELEASED, 2, 237) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_RELEASED, 2, 201))
		{
			movie?.CallFunction("SET_INPUT_RELEASE_EVENT", 201f, -1f, -1f, -1f, -1f);
		}
		if (!Active)
		{
			return;
		}
		Game.DisableAllControlsThisFrame();
		Function.Call(Hash.SET_MOUSE_CURSOR_THIS_FRAME);
		Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
		movie.CallFunction("SET_MOUSE_INPUT", Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 239), Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 240));
		ScreenFade.Draw(movie);
		ScreenInput.Wheel(movie);
		if (Pressed(202) || Pressed(200) || Pressed(177))
		{
			eventSel = -1;
			if (pending >= 0)
			{
				Hide();
			}
			else
			{
				Close();
			}
		}
		else if (eventSel >= 0)
		{
			if (!Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, eventSel))
			{
				if (Game.GameTime >= resultExpires)
				{
					eventSel = -1;
				}
			}
			else
			{
				int id = Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, eventSel);
				eventSel = -1;
				Handle(id);
			}
		}
		else if (Pressed(237) || Pressed(201))
		{
			Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "Mouse_Click", "GTAO_Exec_СекьюроСерв_Warehouse_PC_Sounds", true);
			movie.CallFunction("SET_INPUT_EVENT", 201f, -1f, -1f, -1f, -1f);
			if (Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie.Handle, "GET_CURRENT_SELECTION"))
			{
				eventSel = Function.Call<int>(Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE);
				resultExpires = Game.GameTime + 800;
			}
		}
	}

	private void Handle(int id)
	{
		GssiLog.Write("cargo screen: selection " + id);
		if (pending >= 0 && id != 5 && id != 6)
		{
			return;
		}
		if (id >= 1 && id <= 3)
		{
			int num = id - 1;
			if (Offered(stock, num))
			{
				pending = num;
				Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "Sell", "GTAO_Exec_СекьюроСерв_Warehouse_PC_Sounds", true);
				movie.CallFunction("SHOW_OVERLAY", whName, "Продать " + Crates(stock, num) + " ящ. покупателю " + BuyerNames[num] + " за $" + Pay(stock, num).ToString("N0") + "?", "Подтвердить", "Отмена", true, false);
			}
		}
		else if (id == 5 && pending >= 0)
		{
			Confirm();
		}
		else if (id == 6)
		{
			Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "Cancel", "GTAO_Exec_СекьюроСерв_Warehouse_PC_Sounds", true);
			Hide();
		}
	}

	private void Confirm()
	{
		int buyer = pending;
		Hide();
		Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "Confirm", "GTAO_Exec_СекьюроСерв_Warehouse_PC_Sounds", true);
		try
		{
			if (sell(Crates(stock, buyer), Pay(stock, buyer)))
			{
				Close();
				return;
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("cargo sale failed: " + ex.Message);
		}
		Notification.PostTicker("~r~Продажа сейчас недоступна.", isImportant: true);
	}

	private void Hide()
	{
		pending = -1;
		if (movie != null)
		{
			movie.CallFunction("HIDE_OVERLAY");
		}
	}

	internal void Close()
	{
		LaptopExtras.Clear();
		if (movie != null)
		{
			movie.Dispose();
		}
		movie = null;
		pending = -1;
		eventSel = -1;
		Action action = onClose;
		onClose = null;
		action?.Invoke();
	}
}
