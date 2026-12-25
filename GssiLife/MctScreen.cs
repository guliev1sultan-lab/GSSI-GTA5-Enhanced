using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class MctScreen
{
	private enum Dialog
	{
		None,
		Info,
		CargoMode,
		CargoList
	}

	internal static MctScreen Current;

	private readonly BunkerWorld bunker;

	private readonly HangarWorld hangar;

	private readonly NightclubWorld club;

	private readonly CargoWorld cargo;

	private readonly VehicleCargoWorld vcargo;

	private readonly McFactoryWorld mc;

	private Scaleform movie;

	private PlayerState state;

	private Action save;

	private int eventResult = -1;

	private int stickY = 127;

	private Dialog dialog;

	private bool cargoSell;

	private List<int> cargoList = new List<int>();

	private Func<bool> child;

	internal bool Active => movie != null || child != null;

	private static int McType(int tile)
	{
		return tile switch
		{
			3 => 1,
			4 => 0,
			5 => 2,
			6 => 3,
			7 => 4,
			_ => -1,
		};
	}

	internal MctScreen(BunkerWorld bunker, HangarWorld hangar, NightclubWorld club, CargoWorld cargo, VehicleCargoWorld vcargo, McFactoryWorld mc)
	{
		this.bunker = bunker;
		this.hangar = hangar;
		this.club = club;
		this.cargo = cargo;
		this.vcargo = vcargo;
		this.mc = mc;
	}

	internal void Open(PlayerState s, Action saveState)
	{
		if (Active)
		{
			return;
		}
		state = s;
		save = saveState;
		if (OpenMovie())
		{
			Ped character = Game.Player.Character;
			if (character != null && character.Exists())
			{
				character.Task.StandStill(-1);
			}
			GssiLog.Write("mct: opened");
		}
	}

	private bool OpenMovie()
	{
		movie = new Scaleform("ARCADE_BUSINESS_HUB");
		int num = Game.GameTime + 3000;
		while (!movie.IsLoaded && Game.GameTime < num)
		{
			Script.Yield();
		}
		if (!movie.IsLoaded)
		{
			GssiLog.Write("mct: ARCADE_BUSINESS_HUB did not load");
			Notification.PostTicker("~r~Master Control Terminal не загрузился.", isImportant: true);
			movie.Dispose();
			movie = null;
			return false;
		}
		Fill();
		return true;
	}

	private void Fill()
	{
		movie.CallFunction("SET_PLAYER", "Franklin", "");
		for (int i = 1; i <= 10; i++)
		{
			bool flag = Owned(i);
			float num = (flag ? Stock(i) : (-1f));
			float num2 = (flag ? Supplies(i) : (-1f));
			if (flag && i != 8 && i != 9 && i != 10)
			{
				if (num < 0f)
				{
					num = 0f;
				}
				if (num2 < 0f)
				{
					num2 = 0f;
				}
			}
			movie.CallFunction("ADD_BUSINESS", i, Title(i), Texture(i), Description(i), num, "", num2, true, !flag);
		}
		movie.CallFunction("SHOW_SCREEN");
	}

	private static string Title(int id)
	{
		return id switch
		{
			1 => "Ночной клуб",
			2 => "Бункер",
			3 => "Кокаиновый склад",
			4 => "Лаборатория мета",
			5 => "Ферма каннабиса",
			6 => "Фальшивые деньги",
			7 => "Подделка документов",
			8 => "Машины на заказ",
			9 => "Особый груз",
			10 => "Авиагруз",
			_ => "",
		};
	}

	private static string Texture(int id)
	{
		return id switch
		{
			1 => "NIGHTCLUB",
			2 => "GUNRUNNING",
			3 => "COCAINE_LOCKUP",
			4 => "METH_LAB",
			5 => "WEED_FARM",
			6 => "FAKE_CASH",
			7 => "DOC_FORGERY",
			8 => "VEHICLE_CARGO",
			9 => "SPECIAL_CARGO",
			10 => "AIR_FREIGHT",
			_ => "",
		};
	}

	private static string Description(int id)
	{
		if (id >= 2 && id <= 7)
		{
			return "Товар и сырьё";
		}
		if (id == 1 || id == 10)
		{
			return "Товар";
		}
		if (id == 8)
		{
			return "Машины";
		}
		return "Управление";
	}

	private BusinessState Factory(int id)
	{
		int num = McType(id);
		return (num < 0) ? null : McPurchases.Remote(state, McFactoryCatalog.Factories[num].Category);
	}

	private bool Owned(int id)
	{
		return id switch
		{
			1 => NightclubCore.Owned(state) != null,
			2 => BunkerCore.Owned(state) != null,
			8 => vcargo.HasWarehouse(state),
			9 => cargo.OwnedIndices(state).Count > 0,
			10 => HangarCore.Owned(state) != null,
			_ => Factory(id) != null,
		};
	}

	private float Stock(int id)
	{
		switch (id)
		{
		case 1:
			return (float)NightclubCore.Popularity(state, NightclubCore.Owned(state)) / 1000f;
		case 2:
			return (float)BunkerCore.Owned(state).Stock / 100f;
		case 8:
			return (float)vcargo.CarCount(state) / 40f;
		case 9:
			return -1f;
		case 10:
		{
			BusinessState b = HangarCore.Owned(state);
			return (float)HangarCore.Total(HangarCore.Cargo(state, b)) / 50f;
		}
		default:
		{
			BusinessState businessState = Factory(id);
			return (businessState == null) ? (-1f) : ((float)businessState.Stock / (float)McProduction.Table[McType(id)].Capacity);
		}
		}
	}

	private float Supplies(int id)
	{
		switch (id)
		{
		case 1:
		{
			BusinessState b = NightclubCore.Owned(state);
			int num = 0;
			int num2 = NightclubCore.TotalCapacity(b);
			int[] array = NightclubCore.Stock(state, b);
			foreach (int num3 in array)
			{
				num += num3;
			}
			return (num2 > 0) ? ((float)num / (float)num2) : 0f;
		}
		case 2:
			return (float)BunkerCore.Owned(state).Supplies / 100f;
		case 8:
		case 9:
		case 10:
			return -1f;
		default:
		{
			BusinessState businessState = Factory(id);
			return (businessState == null) ? (-1f) : ((float)businessState.Supplies / 100f);
		}
		}
	}

	private static bool Pressed(int c)
	{
		return Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, c) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, c);
	}

	internal void Tick()
	{
		if (child != null)
		{
			bool flag;
			try
			{
				flag = child();
			}
			catch (Exception ex)
			{
				GssiLog.Write("mct child: " + ex.Message);
				flag = false;
			}
			if (!flag)
			{
				child = null;
				if (!OpenMovie())
				{
					Close();
				}
			}
		}
		else if (movie != null)
		{
			try
			{
				TickMovie();
			}
			catch (Exception ex)
			{
				GssiLog.Write("mct tick: " + ex.Message);
				Notification.PostTicker("~r~Ошибка Master Control Terminal.", isImportant: true);
				Close();
			}
		}
	}

	private void TickMovie()
	{
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists() || character.IsDead)
		{
			Close();
			return;
		}
		Game.DisableAllControlsThisFrame();

		Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
		movie.CallFunction("SET_MOUSE_INPUT", Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 239), Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 240));
		ScreenFade.Draw(movie);
		Scroll();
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

	private static bool Held(int c)
	{
		return Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 2, c) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, c);
	}

	private static bool Released(int c)
	{
		return Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_RELEASED, 2, c) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_RELEASED, 0, c);
	}

	private void Scroll()
	{
		bool flag = Held(242);
		bool flag2 = Held(241);
		int num = (flag ? 254 : ((!flag2) ? 127 : 0));
		if (num != 127 || stickY != 127)
		{
			movie.CallFunction("SET_ANALOG_STICK_INPUT", false, 127, num, flag || flag2);
			stickY = num;
		}
		if (Pressed(172))
		{
			movie.CallFunction("SET_INPUT_EVENT", 301f, -1f, -1f, -1f, -1f);
		}
		if (Pressed(173))
		{
			movie.CallFunction("SET_INPUT_EVENT", 300f, -1f, -1f, -1f, -1f);
		}
		if (Released(172))
		{
			movie.CallFunction("SET_INPUT_RELEASE_EVENT", 301f, -1f, -1f, -1f, -1f);
		}
		if (Released(173))
		{
			movie.CallFunction("SET_INPUT_RELEASE_EVENT", 300f, -1f, -1f, -1f, -1f);
		}
	}

	private void Play(string sound)
	{
		Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, sound, "GTAO_SMG_Hangar_Computer_Sounds", true);
	}

	private void Info(string title, string text)
	{
		dialog = Dialog.Info;
		Play("Click_Fail");
		movie.CallFunction("SHOW_OVERLAY", title, text, "OK", "");
	}

	private void Hide()
	{
		dialog = Dialog.None;
		if (movie != null)
		{
			movie.CallFunction("HIDE_OVERLAY");
		}
	}

	private void Handle(int sel)
	{
		if (sel >= 0)
		{
			GssiLog.Write("mct: selection " + sel);
		}
		if (dialog == Dialog.Info)
		{
			Hide();
		}
		else if (dialog == Dialog.CargoMode)
		{
			if (sel == 100 || sel == 101)
			{
				Hide();
				CargoStart(sel == 101);
			}
		}
		else if (dialog == Dialog.CargoList)
		{
			int num = sel - 102;
			if (num >= 0 && num < cargoList.Count)
			{
				Hide();
				CargoOpen(cargoList[num]);
			}
		}
		else
		{
			if (sel < 1 || sel > 10)
			{
				return;
			}
			if (!Owned(sel))
			{
				Info(Title(sel), Requirement(sel));
				return;
			}
			Play("Click_Link");
			if (sel == 9)
			{
				dialog = Dialog.CargoMode;
				movie.CallFunction("SHOW_OVERLAY", "Особый груз", "Выберите, чем управлять:", "Добыть груз", "Продать груз");
			}
			else
			{
				OpenBusiness(sel);
			}
		}
	}

	private static string Requirement(int id)
	{
		return id switch
		{
			1 => "Купите ночной клуб на сайте Мэйз Банк: недвижимость, чтобы управлять им с Master Control Terminal.",
			2 => "Купите бункер на сайте Мэйз Банк: недвижимость, чтобы управлять им с Master Control Terminal.",
			8 => "Купите склад машин через СекьюроСерв в офисе, чтобы управлять им с Master Control Terminal.",
			9 => "Купите склад через СекьюроСерв в офисе, чтобы управлять складами с Master Control Terminal.",
			10 => "Купите ангар на сайте Мэйз Банк: недвижимость, чтобы управлять им с Master Control Terminal.",
			_ => "Купите клубхаус на сайте Мэйз Банк: недвижимость и это предприятие через The Open Road, чтобы управлять им с Master Control Terminal.",
		};
	}

	private void OpenBusiness(int id)
	{
		bool flag = false;
		Action closed = delegate
		{
		};
		CloseMovie();
		try
		{
			switch (id)
			{
			case 1:
				flag = club.OpenRemote(state, save, closed);
				if (flag)
				{
					child = () => club.RemoteActive;
				}
				break;
			case 2:
				flag = bunker.OpenRemote(state, save, closed);
				if (flag)
				{
					child = () => bunker.RemoteActive;
				}
				break;
			case 10:
				flag = hangar.OpenRemote(state, save, closed);
				if (flag)
				{
					child = () => hangar.RemoteActive;
				}
				break;
			case 8:
				flag = vcargo.OpenRemote(closed);
				if (flag)
				{
					child = () => vcargo.RemoteActive;
				}
				break;
			default:
				{
					int mt = McType(id);
					string mcat = McFactoryCatalog.Factories[mt].Category;
					BusinessState opened = McPurchases.Remote(state, mcat);
					flag = mc.OpenRemote(state, save, mt);
					if (flag && opened != null && BusinessKit.All(state, mcat, McFactoryCatalog.Factories[mt].Sites.Length).Count > 1)
					{

						Notification.PostTicker("~b~" + McFactoryCatalog.Factories[mt].Name + ":~s~ " + McFactoryCatalog.Factories[mt].Sites[opened.Location].Area + " (следующее открытие — другая точка).", isImportant: false);
						McPurchases.NextRemote(state, mcat);
					}
				}
				if (flag)
				{
					child = () => mc.RemoteActive;
				}
				break;
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("mct open " + id + ": " + ex.Message);
			flag = false;
		}
		GssiLog.Write("mct: business " + id + (flag ? " opened" : " unavailable"));
		if (!flag)
		{
			child = null;
			if (!OpenMovie())
			{
				Close();
			}
			else
			{
				Info(Title(id), (id == 8 && vcargo.CarCount(state) == 0) ? "На складе нет машин. Найти машину можно через СекьюроСерв в офисе." : "Сейчас недоступно: сначала закончите текущую операцию этого бизнеса.");
			}
		}
	}

	private void CargoStart(bool sell)
	{
		cargoSell = sell;
		cargoList = cargo.OwnedIndices(state);
		if (cargoList.Count == 1)
		{
			CargoOpen(cargoList[0]);
			return;
		}
		dialog = Dialog.CargoList;
		List<object> list = new List<object>();
		list.Add("Особый груз");
		list.Add("Выберите склад");
		List<object> list2 = list;
		for (int i = 0; i < cargoList.Count && i < 5; i++)
		{
			list2.Add(CargoCore.Names[cargoList[i]]);
		}
		movie.CallFunction("SHOW_SPECIAL_CARGO_OVERLAY", list2.ToArray());
	}

	private void CargoOpen(int idx)
	{
		CloseMovie();
		bool flag = false;
		try
		{
			flag = cargo.OpenRemote(idx, cargoSell);
		}
		catch (Exception ex)
		{
			GssiLog.Write("mct cargo " + idx + ": " + ex.Message);
		}
		GssiLog.Write("mct: cargo " + idx + (cargoSell ? " sell" : " source") + (flag ? " opened" : " unavailable"));
		if (flag)
		{
			if (cargoSell)
			{
				child = () => cargo.RemoteActive;
			}
			else
			{
				Close();
			}
		}
		else if (!OpenMovie())
		{
			Close();
		}
		else
		{
			Info("Особый груз", "Сейчас недоступно: сначала закончите текущую операцию с грузом.");
		}
	}

	private void CloseMovie()
	{
		Scaleform scaleform = movie;
		movie = null;
		dialog = Dialog.None;
		eventResult = -1;
		scaleform?.Dispose();
	}

	internal void Close()
	{
		CloseMovie();
		child = null;
		Ped character = Game.Player.Character;
		if (character != null && character.Exists())
		{
			character.Task.ClearAll();
		}
		GssiLog.Write("mct: closed");
	}
}
