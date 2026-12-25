using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class VehicleCargoScreen
{
	private static readonly string[] GameOrder = new string[32]
	{
		"prototipo", "tyrus", "bestiagts", "t20", "sheava", "osiris", "fmj", "reaper", "pfister811", "alpha",
		"mamba", "tampa", "btype3", "feltzer3", "ztype", "tropos", "entityxf", "sultanrs", "zentorno", "omnis",
		"coquette3", "seven70", "verlierer2", "feltzer2", "coquette2", "cheetah", "nightshade", "banshee2", "turismor", "massacro",
		"sabregt2", "jester"
	};

	internal static readonly int[][] Collections = new int[10][]
	{
		new int[4] { 28, 23, 90, 55 },
		new int[4] { 76, 4, 19, 50 },
		new int[4] { 82, 42, 65, 87 },
		new int[4] { 59, 48, 96, 52 },
		new int[3] { 73, 67, 15 },
		new int[3] { 93, 34, 32 },
		new int[3] { 2, 12, 18 },
		new int[3] { 70, 27, 7 },
		new int[2] { 61, 80 },
		new int[2] { 43, 38 }
	};

	internal static readonly long[] CollectionPerCar = new long[10] { 50000L, 50000L, 50000L, 50000L, 35000L, 35000L, 35000L, 35000L, 20000L, 20000L };

	internal int CollectionChosen = -1;

	private int collectionAsk = -1;

	private Scaleform movie;

	private readonly Dictionary<int, int> idToCar = new Dictionary<int, int>();

	private List<string> cars;

	private Func<List<int>, int, bool> sell;

	private readonly List<int> picked = new List<int>();

	private Action onClose;

	private int selected;

	private int buyer = -1;

	private int eventSel = -1;

	private int resultExpires;

	private bool overlay;

	internal bool Active => movie != null;

	internal static int GameId(int model, int plate)
	{
		int num = Array.IndexOf(GameOrder, VehicleCargoCore.Models[model]);
		return (num < 0) ? (-1) : (num * 3 + Math.Max(0, Math.Min(2, plate)) + 1);
	}

	internal static long CollectionBonus(int c)
	{
		return CollectionPerCar[c] * Collections[c].Length;
	}

	private static string GameText(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private int Owned(int c)
	{
		int num = 0;
		int[] array = Collections[c];
		foreach (int key in array)
		{
			if (idToCar.ContainsKey(key))
			{
				num++;
			}
		}
		return num;
	}

	internal void Open(List<string> list, int cooldownMs, Func<List<int>, int, bool> sale, Action closed)
	{
		cars = list;
		sell = sale;
		onClose = closed;
		selected = 0;
		buyer = -1;
		overlay = false;
		picked.Clear();
		CollectionChosen = -1;
		collectionAsk = -1;
		movie = new Scaleform("IMPORT_EXPORT_WAREHOUSE");
		int num = Game.GameTime + 3000;
		while (!movie.IsLoaded && Game.GameTime < num)
		{
			Script.Yield();
		}
		if (!movie.IsLoaded)
		{
			GssiLog.Write("vcargo: IMPORT_EXPORT_WAREHOUSE did not load");
			Close();
			return;
		}
		idToCar.Clear();
		for (int i = 0; i < cars.Count; i++)
		{
			VehicleCargoCore.Decode(cars[i], out var model, out var plate);
			int num2 = GameId(model, plate);
			if (num2 >= 0 && !idToCar.ContainsKey(num2))
			{
				idToCar[num2] = i;
				int num3 = VehicleCargoCore.RangeOf(model);

				movie.CallFunction("UPDATE_VEHICLE", num2, (int)VehicleCargoCore.Gross[num3, 0], (int)VehicleCargoCore.Gross[num3, 2], false, true, 2 - num3, (int)VehicleCargoCore.MarketValue[model]);
			}
		}
		for (int j = 0; j < Collections.Length; j++)
		{
			movie.CallFunction("UPDATE_COLLECTION", 2001 + j, (int)CollectionPerCar[j], false);
		}
		if (cooldownMs > 0)
		{
			movie.CallFunction("SET_COOLDOWN", cooldownMs / 1000);
		}
		movie.CallFunction("SHOW_EXPORT_SCREEN");
	}

	private static bool Pressed(int c)
	{
		return Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, c) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, c);
	}

	private void Echo(int id)
	{
		movie.CallFunction("SET_INPUT_EVENT", (float)id, -1f, -1f, -1f, -1f);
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
			if (overlay)
			{
				HideOverlay();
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
		GssiLog.Write("vcargo screen: selection " + id);
		if (overlay && id != 101 && id != 102)
		{
			return;
		}
		if (id > 10000 && id < 10097)
		{
			id -= 10000;
		}
		if (id > 0 && id < 97)
		{
			if (idToCar.ContainsKey(id))
			{
				if (picked.Contains(id))
				{
					picked.Remove(id);
					Echo(id);
				}
				else if (picked.Count < 4)
				{
					picked.Add(id);
					Echo(id);
				}
				selected = ((picked.Count > 0) ? picked[0] : 0);
			}
			return;
		}
		if (id >= 2001 && id <= 2010)
		{
			int num = id - 2001;
			if (Owned(num) < Collections[num].Length)
			{
				int num2 = Collections[num].Length;
				Overlay(GameText("AH_BUYER_T", "EXPORT VEHICLES"), GameText(num2 switch
				{
					3 => "AH_COL_3VEH",
					2 => "AH_COL_2VEH",
					_ => "AH_COL_4VEH",
				}, "Соберите все машины коллекции, чтобы продать её."), GameText("OR_OVRLY_OK", "OK"), "");
			}
			else
			{
				collectionAsk = num;
				Overlay(GameText("AH_BUYER_T", "EXPORT VEHICLES"), GameText("AH_BUYER_D3", "Продать эту коллекцию машин?") + " Бонус $" + CollectionBonus(num).ToString("N0") + ".", GameText("WHOUSE_CONF", "Confirm"), GameText("WHOUSE_CANC", "Cancel"));
			}
			return;
		}
		switch (id)
		{
		case 1000:
		case 1001:
			Echo(id);
			break;
		case 1002:
			if (picked.Count == 0)
			{
				Overlay("Экспорт", "Сначала выберите машину (до 4).", "OK", "");
				buyer = -1;
			}
			else
			{
				ShowBuyers();
			}
			break;
		case 1007:
		case 1008:
		case 1009:
		{
			if (picked.Count == 0)
			{
				break;
			}
			int arg = id - 1007;
			long num3 = 0L;
			long num4 = 0L;
			List<string> list2 = new List<string>();
			foreach (int item2 in picked)
			{
				VehicleCargoCore.Decode(cars[idToCar[item2]], out var model, out var _);
				int num5 = VehicleCargoCore.RangeOf(model);
				num3 += VehicleCargoCore.Commission[num5, arg];
				num4 += VehicleCargoCore.Gross[num5, arg];
				list2.Add(VehicleCargoCore.Labels[model]);
			}
			buyer = arg;
			Overlay("Экспорт", "Продать " + string.Join(", ", list2.ToArray()) + " за $" + num4.ToString("N0") + ((num3 > 0) ? (" (доработка $" + num3.ToString("N0") + ")") : "") + ((picked.Count > 1) ? ". Машины отвозятся по очереди." : "") + "?", "Да", "Нет");
			break;
		}
		case 101:
			if (collectionAsk >= 0)
			{
				int num = collectionAsk;
				HideOverlay();
				picked.Clear();
				int[] array = Collections[num];
				foreach (int item in array)
				{
					picked.Add(item);
				}
				CollectionChosen = num;
				ShowBuyers();
			}
			else if (buyer >= 0 && picked.Count > 0)
			{
				List<int> list = new List<int>();
				foreach (int item3 in picked)
				{
					list.Add(idToCar[item3]);
				}
				int arg = buyer;
				HideOverlay();
				try
				{
					if (sell(list, arg))
					{
						Close();
						break;
					}
				}
				catch (Exception ex)
				{
					GssiLog.Write("vcargo sale failed: " + ex.Message);
				}
				Notification.PostTicker("~r~Экспорт сейчас недоступен.", isImportant: true);
			}
			else
			{
				HideOverlay();
			}
			break;
		case 102:
			HideOverlay();
			break;
		}
	}

	private void ShowBuyers()
	{
		long[] array = new long[3];
		long[] array2 = new long[3];
		foreach (int item in picked)
		{
			VehicleCargoCore.Decode(cars[idToCar[item]], out var model, out var _);
			int num = VehicleCargoCore.RangeOf(model);
			for (int i = 0; i < 3; i++)
			{
				array[i] += VehicleCargoCore.Commission[num, i];
				array2[i] += VehicleCargoCore.Gross[num, i];
			}
		}
		long num2 = Game.Player.Money;
		movie.CallFunction("SHOW_BUYERS", (int)array[0], (int)array[1], (int)array[2], (int)array2[0], (int)array2[1], (int)array2[2], num2 >= array[0], num2 >= array[1], num2 >= array[2]);
	}

	private void Overlay(string title, string text, string yes, string no)
	{
		overlay = true;
		movie.CallFunction("SHOW_OVERLAY", title, text, yes, no);
	}

	private void HideOverlay()
	{
		overlay = false;
		buyer = -1;
		collectionAsk = -1;
		if (movie != null)
		{
			movie.CallFunction("HIDE_OVERLAY");
		}
	}

	internal void Close()
	{
		if (movie != null)
		{
			movie.Dispose();
		}
		movie = null;
		eventSel = -1;
		overlay = false;
		Action action = onClose;
		onClose = null;
		action?.Invoke();
	}
}
