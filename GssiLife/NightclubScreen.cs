using System;
using GTA;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class NightclubScreen
{
	private static readonly int[] DjFromCode = new int[4] { 1, 3, 0, 2 };

	private static readonly int[] DjSlot = new int[4] { 2, 0, 3, 1 };

	private static readonly string[] DjTex = new string[4] { "DJ1", "DJ3", "DJ2", "DJ4" };

	private Scaleform movie;

	private PlayerState state;

	private BusinessState club;

	private Action save;

	private Func<bool> startPromotion;

	private Func<int, bool> startSale;

	private Action onClose;

	private int screen;

	private int eventResult = -1;

	private int resultExpires;

	private int pending;

	private int pendingArg;

	private int tech;

	private int nextCooldown;

	private int previewSlot = -1;

	private static readonly string[] Preview = new string[4] { "DLC_Battle_DJ_Club_Mix_Preview_01_Stream", "DLC_Battle_DJ_Club_Mix_Preview_03_Stream", "DLC_Battle_DJ_Club_Mix_Preview_02_Stream", "DLC_Battle_DJ_Club_Mix_Preview_04_Stream" };

	private float clickX;

	private float clickY;

	internal bool Active => movie != null;

	private static string Lb(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	internal void Open(PlayerState s, BusinessState b, Action saveState, Func<bool> promote, Func<int, bool> sale, Action closed)
	{
		LaptopExtras.Set(s, b);
		state = s;
		club = b;
		save = saveState;
		startPromotion = promote;
		startSale = sale;
		onClose = closed;
		movie = new Scaleform("NIGHTCLUB");
		int num = Game.GameTime + 3000;
		while (!movie.IsLoaded && Game.GameTime < num)
		{
			Script.Yield();
		}
		if (!movie.IsLoaded)
		{
			GssiLog.Write("club: NIGHTCLUB movie did not load");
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
		return (s.Data.TryGetValue("club.stat." + k, out value) && long.TryParse(value, out result)) ? result : 0;
	}

	private static int I(long v)
	{
		return (int)Math.Max(-2147483648L, Math.Min(2147483647L, v));
	}

	private void Fill()
	{
		NightclubCatalog.Site site = NightclubCatalog.Sites[club.Location];
		int num = NightclubCore.Popularity(state, club);
		float num2 = (float)num / 10f;
		int[] array = NightclubCore.Stock(state, club);
		int num3 = 0;
		int[] array2 = array;
		foreach (int num4 in array2)
		{
			num3 += num4;
		}
		movie.CallFunction("SET_GENERAL_STATS", "Franklin", site.Image, "CLUB_EXT", Math.Max(0, club.InteriorStyle), site.Name, "Ночной клуб", NightclubCatalog.Name(club), num2, 0, "");
		movie.CallFunction("SET_HOMEPAGE_STATS", I(Stat(state, "promos")), I(Stat(state, "clubEarned")), I(Stat(state, "sales")), I(Stat(state, "goodsEarned")), I(Stat(state, "goodsEarned") + Stat(state, "clubEarned")));
		movie.CallFunction("SET_NIGHTCLUB_STATS", 0, (float)(num * 40 / 1000), I(NightclubCore.DailyIncome(num)), I(Stat(state, "promos")), I(250000L), I(Math.Max(0L, Math.Min(250000L, club.Safe))), (float)array[0], (float)array[1], (float)array[2], (float)array[3], (float)array[4], (float)array[5], (float)array[6], 100f);
		movie.CallFunction("SET_WAREHOUSE_STATS", I(Stat(state, "goodsMade")), I(Stat(state, "goodsSold")), num3);
		for (int j = 0; j < 7; j++)
		{
			movie.CallFunction("UPDATE_STOCK", j, array[j], I(NightclubCore.Capacity(club, j)), I((long)array[j] * (long)NightclubCatalog.GoodsValue[j]));
			movie.CallFunction("UPDATE_ASSIGNMENT", j, NightclubCore.SourceOwned(state, j), false);
		}
		int[] array3 = NightclubCore.Technicians(state, club);
		for (int k = 0; k < 5; k++)
		{
			bool flag = array3[k] != -2;
			bool flag2 = !flag && (k == 0 || array3[k - 1] != -2);
			movie.CallFunction("UPDATE_TECHNICIAN", k, (flag && array3[k] >= 0) ? array3[k] : (-1), flag, flag2);
		}
		movie.CallFunction("SELECT_TECHNICIAN", tech);
		long[] array4 = new long[3] { 1425000L, 475000L, 695000L };
		int[] array5 = new int[3] { club.EquipmentLevel, club.Staff, club.SecurityLevel };
		for (int k = 0; k < 3; k++)
		{
			movie.CallFunction("UPDATE_UPGRADE", k, I(array4[k]), -1, (array5[k] <= 0) ? 1 : 2);
		}
		int num5 = NightclubCore.Dj(state, club);
		for (int l = 0; l < 4; l++)
		{
			long num6 = NightclubCore.DjPrice(state, club, l);
			int num7 = ((l == num5) ? 4 : ((num6 >= 100000) ? 1 : 3));
			movie.CallFunction("UPDATE_DJ", DjSlot[l], num7, l == num5, NightclubCatalog.DjNames[l], "", I(num6), -1, "NIGHTCLUB_DJ", DjTex[l], true, true);
		}
		NightclubCore.Buyer[] array6 = NightclubCore.Buyers(state, club);
		for (int k = 0; k < 3; k++)
		{
			NightclubCore.Buyer buyer = array6[k];
			movie.CallFunction("UPDATE_BUYER", k, Lb("CONTRA_BUYER" + buyer.Id, "Покупатель"), I(NightclubCore.BuyerValue(buyer)), buyer.Type[0], buyer.Amount[0], buyer.Type[1], buyer.Amount[1], buyer.Type[2], buyer.Amount[2]);
		}
		Cooldowns();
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
		float num = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 239);
		float num2 = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 240);
		movie.CallFunction("SET_MOUSE_INPUT", num, num2);
		if (Game.GameTime >= nextCooldown)
		{
			nextCooldown = Game.GameTime + 500;
			Cooldowns();
		}
		ScreenFade.Draw(movie);
		ScreenInput.Wheel(movie);
		if (Pressed(200) || Pressed(202) || Pressed(177))
		{
			eventResult = -1;
			if (pending != 0)
			{
				pending = 0;
				movie.CallFunction("HIDE_OVERLAY");
			}
			else if (previewSlot >= 0 && Pressed(202))
			{
				StopPreview();
			}
			else if (screen != 0 && !Pressed(200))
			{
				Show(0);
			}
			else
			{
				Close();
			}
			return;
		}
		if (eventResult < 0 && (Pressed(237) || Pressed(201)))
		{
			clickX = num;
			clickY = num2;
			movie.CallFunction("SET_INPUT_EVENT", 201f, -1f, -1f, -1f, -1f);
			if (Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie.Handle, "GET_CURRENT_SELECTION"))
			{
				eventResult = Function.Call<int>(Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE);
				resultExpires = Game.GameTime + 800;
			}
		}
		if (eventResult >= 0 && Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, eventResult))
		{
			int sel = Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, eventResult);
			eventResult = -1;
			Handle(sel);
		}
		else if (eventResult >= 0 && Game.GameTime >= resultExpires)
		{
			eventResult = -1;
		}
	}

	private void Cooldowns()
	{
		movie.CallFunction("UPDATE_SELL_COOLDOWN", NightclubCore.SellCooldownLeft(state, club));
		movie.CallFunction("UPDATE_MANAGEMENT_COOLDOWN", NightclubCore.ManagementCooldownLeft(state, club));
	}

	private void Info(string title, string text)
	{
		movie.CallFunction("SHOW_OVERLAY", Lb(title, "Ночной клуб"), text, Lb("OR_OVRLY_OK", "OK"), "");
		pending = -1;
	}

	private void TogglePreview(int slot)
	{
		int num = DjFromCode[slot];
		bool flag = previewSlot == slot;
		StopPreview();
		if (!flag)
		{
			if (!Function.Call<bool>(Hash.IS_AUDIO_SCENE_ACTIVE, "DLC_Ba_NightClub_Website_DJ_Preview_Mute_Radio"))
			{
				Function.Call(Hash.START_AUDIO_SCENE, "DLC_Ba_NightClub_Website_DJ_Preview_Mute_Radio");
			}
			int num2 = Game.GameTime + 2000;
			while (!Function.Call<bool>(Hash.LOAD_STREAM, Preview[num], "") && Game.GameTime < num2)
			{
				Script.Yield();
			}
			Function.Call(Hash.PLAY_STREAM_FRONTEND);
			movie.CallFunction("SET_AUDIO_BUTTON", slot, true);
			previewSlot = slot;
		}
	}

	private void StopPreview()
	{
		if (previewSlot >= 0 && movie != null)
		{
			movie.CallFunction("SET_AUDIO_BUTTON", previewSlot, false);
		}
		previewSlot = -1;
		Function.Call(Hash.STOP_STREAM);
		if (Function.Call<bool>(Hash.IS_AUDIO_SCENE_ACTIVE, "DLC_Ba_NightClub_Website_DJ_Preview_Mute_Radio"))
		{
			Function.Call(Hash.STOP_AUDIO_SCENE, "DLC_Ba_NightClub_Website_DJ_Preview_Mute_Radio");
		}
	}

	private void Ask(int what, int arg, string text)
	{
		pending = what;
		pendingArg = arg;
		movie.CallFunction("SHOW_OVERLAY", "Управление клубом", text, "Подтвердить", "Отмена");
	}

	private void Handle(int sel)
	{
		if (pending == -1)
		{
			if (sel == 0 || sel == 1)
			{
				pending = 0;
				movie.CallFunction("HIDE_OVERLAY");
			}
			return;
		}
		if (pending != 0)
		{
			int what = pending;
			int arg = pendingArg;
			if (sel == 0 || sel == 1)
			{
				pending = 0;
				movie.CallFunction("HIDE_OVERLAY");
			}
			if (sel == 1)
			{
				Confirm(what, arg);
			}
			return;
		}
		switch (sel)
		{
		case 2:
			Fill();
			Show(0);
			return;
		case 3:
			Fill();
			Show(1);
			return;
		case 38:
			Fill();
			Show(2);
			return;
		case 4:
			Fill();
			Show(3);
			return;
		case 5:
			Fill();
			Show(4);
			return;
		case 6:
			Fill();
			Show(5);
			return;
		}
		if (sel == 7)
		{
			int num = NightclubCore.ManagementCooldownLeft(state, club);
			if (num > 0)
			{
				Info("HAPP_CLB_MAN_T", "Новая задача будет через " + (num / 60000 + 1) + " мин.");
			}
			else
			{
				Ask(7, 0, Lb("HAPP_CLB_MAN_1", "Начать рекламу клуба?"));
			}
		}
		else if (sel >= 50 && sel <= 53)
		{
			TogglePreview(sel - 50);
		}
		else if (sel >= 35 && sel <= 37)
		{
			int num2 = sel - 35;
			NightclubCore.Buyer buyer = NightclubCore.Buyers(state, club)[num2];
			int num3 = NightclubCatalog.StorageFloors(club);
			int num = NightclubCore.SellCooldownLeft(state, club);
			if (num > 0)
			{
				Info("HAPP_CLB_SEL_T", "Следующая продажа будет через " + (num / 60000 + 1) + " мин.");
				return;
			}
			if ((buyer.Tier == 1 && num3 == 1) || (buyer.Tier == 2 && num3 < 5))
			{
				Info("HAPP_CLB_SEL_T", Lb("HAPP_CLB_SEL_5", "Не хватает товара для этого заказа."));
				return;
			}
			if (!NightclubCore.BuyerHasGoods(state, club, buyer))
			{
				Info("HAPP_CLB_SEL_T", Lb("HAPP_CLB_SEL_4", "Не хватает товара для этого заказа."));
				return;
			}
			long num4 = NightclubCore.BuyerValue(buyer);
			Ask(35, num2, Lb("CONTRA_BUYER" + buyer.Id, "Покупатель") + ": продать за $" + (num4 - NightclubCore.TonyCut(num4)).ToString("N0") + " (Тони берёт $" + NightclubCore.TonyCut(num4).ToString("N0") + ")?");
		}
		else if (sel >= 60 && sel <= 63)
		{
			int num5 = DjFromCode[sel - 60];
			if (NightclubCore.Dj(state, club) != num5)
			{
				Ask(60, num5, "Пригласить " + NightclubCatalog.DjNames[num5] + " за $" + NightclubCore.DjPrice(state, club, num5).ToString("N0") + "?");
			}
		}
		else if (sel >= 8 && sel <= 12)
		{
			int num6 = sel - 8;
			int[] array = NightclubCore.Technicians(state, club);
			if (array[num6] == -2)
			{
				if (num6 > 0 && array[num6 - 1] != -2)
				{
					Ask(8, num6, "Нанять техника за $" + NightclubCatalog.TechPrices[num6].ToString("N0") + "?");
				}
			}
			else
			{
				tech = num6;
				movie.CallFunction("SELECT_TECHNICIAN", tech);
			}
		}
		else if (sel >= 13 && sel <= 19)
		{
			int num7 = sel - 13;
			if (!NightclubCore.SourceOwned(state, num7))
			{
				Notification.PostTicker("Нужен соответствующий бизнес.", isImportant: true);
				return;
			}
			try
			{
				if (!NightclubCore.Assign(state, club, tech, num7, save))
				{
					Notification.PostTicker("~r~Выберите нанятого техника.", isImportant: true);
					return;
				}
			}
			catch (Exception ex)
			{
				GssiLog.Write("club assign save: " + ex.Message);
				Notification.PostTicker("~r~Не удалось сохранить назначение техника.", isImportant: true);
				return;
			}
			Notification.PostTicker("Техник назначен: " + NightclubCatalog.GoodsNames[num7], isImportant: true);
			Fill();
			Show(3);
		}
		else if (sel >= 20 && sel <= 22)
		{
			int num8 = 22 - sel;
			int[] array2 = new int[3] { club.EquipmentLevel, club.Staff, club.SecurityLevel };
			long[] array3 = new long[3] { 1425000L, 475000L, 695000L };
			string[] array4 = new string[3] { "оборудование", "персонал", "охрану" };
			if (array2[num8] == 0)
			{
				Ask(20, num8, "Улучшить " + array4[num8] + " за $" + array3[num8].ToString("N0") + "?");
			}
		}
		else if (sel >= 27 && sel <= 34)
		{
			int num7 = ((sel == 34) ? (-1) : (sel - 27));
			int num = NightclubCore.SellCooldownLeft(state, club);
			if (num > 0)
			{
				Info("HAPP_CLB_SEL_T", "Следующая продажа будет через " + (num / 60000 + 1) + " мин.");
				return;
			}
			int[] st = NightclubCore.Stock(state, club);
			long num4 = NightclubCore.GoodsValue(st, num7);
			if (num4 <= 0)
			{
				Notification.PostTicker("Нечего продавать.", isImportant: true);
				return;
			}
			Ask(27, num7, "Продать за $" + (num4 - NightclubCore.TonyCut(num4)).ToString("N0") + " (Тони берёт $" + NightclubCore.TonyCut(num4).ToString("N0") + ")?");
		}
		else if (sel >= 0)
		{
			GssiLog.Write("club screen " + screen + ": selection " + sel);
		}
	}

	private void Confirm(int what, int arg)
	{
		state.Bank = Game.Player.Money;
		bool flag = true;
		try
		{
			switch (what)
			{
			case 7:
				if (startPromotion())
				{
					Close();
					return;
				}
				flag = false;
				break;
			case 60:
				flag = NightclubCore.TrySetDj(state, club, arg, save);
				break;
			case 8:
				flag = NightclubCore.TryHireTech(state, club, arg, save);
				break;
			case 20:
				flag = NightclubCore.TryUpgrade(state, club, arg, save);
				break;
			case 27:
				if (startSale(arg))
				{
					Close();
					return;
				}
				flag = false;
				break;
			case 35:
				if (startSale(100 + arg))
				{
					Close();
					return;
				}
				flag = false;
				break;
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("club action failed: " + ex.Message);
			flag = false;
		}
		Game.Player.Money = (int)Math.Min(2147483647L, Math.Max(0L, state.Bank));
		if (!flag)
		{
			Notification.PostTicker("~r~Операция недоступна или не хватает денег.", isImportant: true);
		}
		Fill();
		Show(screen);
	}

	internal void Close(bool animate = true)
	{
		LaptopExtras.Clear();
		StopPreview();
		if (movie != null)
		{
			movie.Dispose();
		}
		movie = null;
		pending = 0;
		eventResult = -1;
		Action action = onClose;
		onClose = null;
		if (animate)
		{
			action?.Invoke();
		}
	}
}
