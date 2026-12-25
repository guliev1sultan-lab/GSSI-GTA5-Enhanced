using System;
using GTA;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class HangarScreen
{
	private enum Dialog
	{
		None,
		Source,
		SaleMode,
		LandSale,
		AirSale
	}

	private Scaleform movie;

	private PlayerState state;

	private BusinessState hangar;

	private Func<int, bool> startSource;

	private Func<int, bool, bool> startSale;

	private Action onClose;

	private int screen;

	private int pendingType;

	private int eventResult = -1;

	private Dialog dialog;

	private readonly Random rng = new Random();

	internal bool Active => movie != null;

	internal void Open(PlayerState s, BusinessState b, Func<int, bool> source, Func<int, bool, bool> sale, Action closed)
	{
		LaptopExtras.Set(s, b);
		state = s;
		hangar = b;
		startSource = source;
		startSale = sale;
		onClose = closed;
		movie = new Scaleform("HANGAR_CARGO");
		int num = Game.GameTime + 3000;
		while (!movie.IsLoaded && Game.GameTime < num)
		{
			Script.Yield();
		}
		if (!movie.IsLoaded)
		{
			GssiLog.Write("hangar: HANGAR_CARGO did not load");
			Notification.PostTicker("~r~Компьютер ангара не загрузился.", isImportant: true);
			Close();
		}
		else
		{
			Fill();
			Show(0);
		}
	}

	private void Show(int s)
	{
		screen = s;
		movie.CallFunction("SHOW_SCREEN", s);
	}

	private static long Stat(PlayerState s, string k)
	{
		string value;
		long result;
		return (s.Data.TryGetValue("hangar.stat." + k, out value) && long.TryParse(value, out result)) ? result : 0;
	}

	private void Fill()
	{
		int[] array = HangarCore.Cargo(state, hangar);
		for (int i = 0; i < 8; i++)
		{
			movie.CallFunction("ADD_CARGO", i + 1, array[i], 50, (float)HangarCore.BonusPercent(i, array[i]), (int)HangarCore.Value(i, array[i]));
		}
		object[] array2 = new object[8];
		for (int i = 0; i < 8; i++)
		{
			array2[i] = HangarCore.Cooldown(state, i) / 1000;
		}
		movie.CallFunction("UPDATE_STEAL_COOLDOWN", array2);
		movie.CallFunction("UPDATE_SELL_COOLDOWN", 0, 0);
		long num = Stat(state, "steals");
		long num2 = Math.Max(num, Stat(state, "stealTries"));
		long num3 = Stat(state, "sales");
		long num4 = Math.Max(num3, Stat(state, "saleTries"));
		movie.CallFunction("SET_STATS", "Franklin", 0, (int)num, (num2 > 0) ? ((float)Math.Min(100.0, (double)num * 100.0 / (double)num2)) : 0f, (int)num3, (num4 > 0) ? ((float)Math.Min(100.0, (double)num3 * 100.0 / (double)num4)) : 0f, 0, (int)Math.Min(2147483647L, Stat(state, "earned")), 0, HangarCore.Total(array), 50, (int)Math.Min(2147483647L, HangarCore.SaleValue(array, -1)));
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

		Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
		movie.CallFunction("SET_MOUSE_INPUT", Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 239), Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 240));
		ScreenFade.Draw(movie);
		ScreenInput.Wheel(movie);
		if (Pressed(200) || Pressed(202) || Pressed(177))
		{
			eventResult = -1;
			if (dialog != 0)
			{
				Hide();
			}
			else
			{
				Close();
			}
		}
		else if (eventResult >= 0)
		{
			if (Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, eventResult))
			{
				int sel = Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, eventResult);
				eventResult = -1;
				Handle(sel);
			}
		}
		else if (Pressed(237) || Pressed(201))
		{
			movie.CallFunction("SET_INPUT_EVENT", 201f, -1f, -1f, -1f, -1f);
			if (Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie.Handle, "GET_CURRENT_SELECTION"))
			{
				eventResult = Function.Call<int>(Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE);
			}
		}
	}

	private void Handle(int sel)
	{
		GssiLog.Write("hangar screen: selection " + sel);
		if (dialog != 0)
		{
			switch (sel)
			{
			case 1:
				Answer(1);
				break;
			case 38:
				Answer(38);
				break;
			case 0:
				Hide();
				break;
			}
		}
		else if (sel >= 35 && sel <= 37)
		{
			screen = sel - 35;
			Fill();
		}
		else if (sel == 2)
		{
			AskSource(rng.Next(8));
		}
		else if (sel >= 3 && sel <= 10)
		{
			AskSource(sel - 3);
		}
		else if (sel == 13)
		{
			AskSale(-1);
		}
		else if (sel >= 14 && sel <= 21)
		{
			AskSale(sel - 14);
		}
		else if (sel >= 22 && sel <= 29)
		{
			AskSale(sel - 22);
		}
	}

	private void Play(string sound)
	{
		Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, sound, "GTAO_SMG_Hangar_Computer_Sounds", true);
	}

	private void AskSource(int type)
	{
		int num = HangarCore.Cooldown(state, type);
		if (num > 0)
		{
			Play("Click_Fail");
			Notification.PostTicker("Этот тип груза снова доступен через " + (num / 60000 + 1) + " мин.", isImportant: true);
			return;
		}
		dialog = Dialog.Source;
		pendingType = type;
		Play("Click_Link");
		movie.CallFunction("SHOW_OVERLAY", "Добыча груза", "Добыть: " + HangarCatalog.CargoNames[type] + "?", "Подтвердить", "Отмена");
	}

	private void AskSale(int type)
	{
		long num = HangarCore.SaleValue(HangarCore.Cargo(state, hangar), type);
		if (num <= 0)
		{
			Play("Click_Fail");
			Notification.PostTicker("Нечего продавать.", isImportant: true);
			return;
		}
		dialog = Dialog.SaleMode;
		pendingType = type;
		Play("Click_Link");
		movie.CallFunction("SHOW_OVERLAY", "Продажа груза", ((type < 0) ? "Весь груз" : HangarCatalog.CargoNames[type]) + " за $" + num.ToString("N0") + ". Способ доставки:", "По воздуху", "Отмена", "По земле");
	}

	private void Answer(int button)
	{
		Dialog dialog = this.dialog;
		int num = pendingType;
		Hide();
		try
		{
			if (dialog == Dialog.Source && button == 1)
			{
				Play("Click_Special");
				if (startSource(num))
				{
					Close();
					return;
				}
				Notification.PostTicker("~r~Добыча сейчас недоступна.", isImportant: true);
			}
			else if (dialog == Dialog.SaleMode)
			{
				Play("Click_Special");
				if (startSale(num, button == 1))
				{
					Close();
					return;
				}
				Notification.PostTicker("~r~Продажа сейчас недоступна.", isImportant: true);
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("hangar action failed: " + ex.Message);
			Notification.PostTicker("~r~Не удалось выполнить операцию ангара.", isImportant: true);
		}
		Fill();
	}

	private void Hide()
	{
		dialog = Dialog.None;
		if (movie != null)
		{
			movie.CallFunction("HIDE_OVERLAY");
		}
	}

	internal void Close(bool animate = true)
	{
		LaptopExtras.Clear();
		Scaleform scaleform = movie;
		movie = null;
		dialog = Dialog.None;
		eventResult = -1;
		Action action = onClose;
		onClose = null;
		try
		{
			scaleform?.Dispose();
		}
		finally
		{
			if (animate)
			{
				action?.Invoke();
			}
		}
	}
}
