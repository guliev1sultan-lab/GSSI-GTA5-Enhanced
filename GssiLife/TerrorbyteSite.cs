using System;
using GTA;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class TerrorbyteSite
{
	internal const int Site = 12;
	internal const int Index = 402;
	internal const int FirstPage = 101;
	internal const int LastPage = 110;
	private const int Slot = 18;

	internal static bool IsPage(int page) => page >= FirstPage && page <= LastPage;

	internal static void SendPrices(int movie, int page, PlayerState state)
	{
		if (!IsPage(page) || state == null) return;
		try
		{
			bool owned = TerrorbyteCore.Owned(state);
			int shown = owned ? 0 : (int)TerrorbyteCore.Price;
			for (int p = FirstPage; p <= LastPage; p++)
			{
				if (!Begin(movie, "SET_PRICES")) continue;
				Int(p);
				Int(shown); Int(0); Int(0); Int(-1); Int(-1); Int(-1);
				Bool(false); Bool(false);
				End();
			}
			if (page == FirstPage) SendData(movie, state);
			if (Begin(movie, "UPDATE_TEXT")) End();
		}
		catch (Exception ex)
		{
			GssiLog.Write("terrorbyte site: prices " + ex.Message);
		}
	}

	private static void SendData(int movie, PlayerState state)
	{
		bool owned = TerrorbyteCore.Owned(state);
		bool noClub = TerrorbyteCore.ClubId(state) == null;
		if (Begin(movie, "SET_DATA_SLOT"))
		{
			Int(Slot);
			if (owned)
			{
				Int(TerrorbyteCore.Tint(state)); Int(TerrorbyteCore.Decal(state));
				for (int i = 0; i < 4; i++) Int(TerrorbyteCore.Has(state, i) ? 1 : 0);
			}
			else
			{
				for (int i = 0; i < 6; i++) Int(-1);
			}
			Bool(noClub);
			End();
		}
		if (Begin(movie, "SET_DATA_SLOT"))
		{
			Int(19);
			Int(owned ? 0 : (int)TerrorbyteCore.Price);
			Int(FromPrice(state, owned));
			for (int i = 0; i < 4; i++) Int((int)TerrorbyteCore.AddOnPrices[i]);
			Int(owned ? (int)TerrorbyteCore.TintRenovationPrice : 0);
			for (int i = 1; i < 9; i++) Int((int)TerrorbyteCore.TintPrices[i]);
			End();
		}
		if (Begin(movie, "SET_DATA_SLOT"))
		{
			Int(20);
			for (int i = 0; i < 15; i++) Int(-1);
			End();
		}
		if (Begin(movie, "SET_DATA_SLOT"))
		{
			Int(21);
			Int(owned ? (int)TerrorbyteCore.DecalRenovationPrice : 0);
			for (int i = 1; i < 12; i++) Int((int)TerrorbyteCore.DecalPrices[i]);
			End();
		}
		if (Begin(movie, "SET_DATA_SLOT"))
		{
			Int(22);
			for (int i = 12; i < 25; i++) Int((int)TerrorbyteCore.DecalPrices[i]);
			End();
		}
		if (Begin(movie, "SET_DATA_SLOT"))
		{
			Int(23);
			for (int i = 0; i < 12; i++) Int(-1);
			End();
		}
		if (Begin(movie, "SET_DATA_SLOT"))
		{
			Int(24);
			for (int i = 0; i < 13; i++) Int(-1);
			End();
		}
		GssiLog.Write("terrorbyte site: data sent owned " + owned + " noClub " + noClub);
	}

	private static int FromPrice(PlayerState s, bool owned)
	{
		if (!owned) return (int)TerrorbyteCore.Price;
		long min = long.MaxValue;
		for (int d = 0; d < 25; d++)
			if (d != TerrorbyteCore.Decal(s)) min = Math.Min(min, d == 0 ? TerrorbyteCore.DecalRenovationPrice : TerrorbyteCore.DecalPrices[d]);
		for (int t = 0; t < 9; t++)
			if (t != TerrorbyteCore.Tint(s)) min = Math.Min(min, t == 0 ? TerrorbyteCore.TintRenovationPrice : TerrorbyteCore.TintPrices[t]);
		for (int i = 0; i < 4; i++)
			if (!TerrorbyteCore.Has(s, i)) min = Math.Min(min, TerrorbyteCore.AddOnPrices[i]);
		return min == long.MaxValue ? 0 : (int)min;
	}

	internal static void Buy(int movie, PlayerState state, Action save)
	{
		int flag = Function.Call<int>(Hash.GET_GLOBAL_ACTIONSCRIPT_FLAG, 18);
		int tint = Bits(flag, 0, 4);
		int decal = Bits(flag, 4, 5);
		int addOns = Bits(flag, 9, 4);
		bool had = TerrorbyteCore.Owned(state);
		if (had && state != null)
		{

			int curTint = TerrorbyteCore.Tint(state), curDecal = TerrorbyteCore.Decal(state), curAdd = TerrorbyteCore.AddOns(state) & 15;
			bool kept = (curAdd != 0 && (addOns & curAdd) == curAdd) || (curTint != 0 && tint == curTint) || (curDecal != 0 && decal == curDecal);
			if (!kept && (curTint != 0 || curDecal != 0 || curAdd != 0))
			{
				if (tint == 0) tint = curTint;
				if (decal == 0) decal = curDecal;
				GssiLog.Write("terrorbyte site: site did not return current options — zero tint/decal kept as they are");
			}
			addOns |= curAdd;
		}
		GssiLog.Write("terrorbyte site: buy flag18=" + flag + " tint " + tint + " decal " + decal + " addons " + addOns + " owned " + had);
		string err;
		if (state == null) err = "Нет данных игры.";
		else if (tint > 8 || decal > 24) err = "Неверный выбор на сайте.";
		else if (!had && TerrorbyteCore.ClubId(state) == null) err = "Сначала купите ночной клуб — Терробайт стоит в его гараже (этаж B5).";
		else
		{
			long price = TerrorbyteCore.Quote(state, tint, decal, addOns);
			long money = Game.Player.Money;
			if (money < price) err = "Не хватает денег: нужно $" + price.ToString("N0") + ", есть $" + money.ToString("N0") + ".";
			else
			{
				state.Bank = money;
				err = TerrorbyteCore.Configure(state, tint, decal, addOns, save);
				if (err == null)
				{
					Game.Player.Money = (int)Math.Min(int.MaxValue, Math.Max(0L, state.Bank));
					GoTo(movie, "WWW_WARSTOCK_D_CACHE_D_AND_D_CARRY_COM_S_HACKERTRUCK_D_SOLD");
					Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "Click_Special", "WEB_NAVIGATION_SOUNDS_PHONE", true);
					if (!had)
					{
						BusinessState club = TerrorbyteCore.Club(state);
						string where = club != null && club.Location >= 0 && club.Location < NightclubCatalog.Sites.Length ? NightclubCatalog.Sites[club.Location].Name : "ваш клуб";
						Notification.PostTicker("~g~Терробайт куплен~s~ за $" + price.ToString("N0") + ". Он стоит в гараже ночного клуба «" + where + "» — этаж B5 (лифт склада).", isImportant: true);
					}
					else
					{
						Notification.PostTicker("~g~Терробайт переделан~s~ за $" + price.ToString("N0") + ".", isImportant: true);
					}
					return;
				}
			}
		}
		Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "Click_Fail", "WEB_NAVIGATION_SOUNDS_PHONE", true);
		if (Begin(movie, "UPDATE_TEXT")) End();
		GoTo(movie, "WWW_WARSTOCK_D_CACHE_D_AND_D_CARRY_COM_S_HACKERTRUCK_D_NOSALE");
		Notification.PostTicker("~r~Терробайт:~s~ " + err, isImportant: true);
		GssiLog.Write("terrorbyte site: fail " + err);
	}

	private static int Bits(int v, int start, int len) => (int)(((uint)v >> start) & ((1u << len) - 1));

	private static void GoTo(int movie, string alias)
	{
		if (!Begin(movie, "GO_TO_WEBPAGE")) return;
		Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "STRING");
		Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_WEBSITE, alias);
		Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
		End();
		GssiLog.Write("terrorbyte site: go to " + alias);
	}

	private static bool Begin(int movie, string method) => Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie, method);
	private static void End() => Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
	private static void Int(int v) => Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, v);
	private static void Bool(bool v) => Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, v);
}
