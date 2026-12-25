using System;
using GTA;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class YachtSite
{
	internal const int Site = 13;
	internal const int Index = 245;
	private const int Slot = 18;

	private static string pendingName;
	private static int nameMovie = -1;

	internal static bool IsYachtPage(int page) => page >= 19 && page <= 28;

	internal static void SendPrices(int movie, int page, PlayerState state)
	{
		try
		{
			if (page == 19) pendingName = null;
			bool owned = YachtCore.Owned(state);
			int shown = owned ? 0 : YachtData.ModelPrice[0];
			for (int p = 19; p <= 28; p++)
			{
				if (!Begin(movie, "SET_PRICES")) continue;
				Int(p);
				Int(shown); Int(0); Int(0); Int(-1); Int(-1); Int(-1);
				Bool(false); Bool(false);
				End();
			}
			SendData(movie, state);
			if (Begin(movie, "UPDATE_TEXT")) End();
		}
		catch (Exception ex)
		{
			GssiLog.Write("yacht site: prices " + ex.Message);
		}
	}

	private static void SendData(int movie, PlayerState state)
	{
		bool owned = YachtCore.Owned(state);
		YachtConfig c = owned ? YachtCore.Config(state) : null;
		string name = pendingName ?? (owned ? c.Name : "Galaxy Super Yacht");
		if (Begin(movie, "SET_DATA_SLOT"))
		{
			Int(Slot);
			if (!owned) { Int(-1); Int(-1); Int(-1); Int(-1); Int(-1); Str(""); }
			else { Int(c.Colour); Int(c.Light); Int(c.Flag); Int(c.Model); Int(c.Fitting); Str(c.Name); }
			Str(name);
			End();
		}
		int[] mp = owned ? YachtData.ModelModPrice : YachtData.ModelPrice;
		if (Begin(movie, "APPEND_YACHT_DATA_SLOT"))
		{
			Int(Slot);
			Int(owned ? 0 : YachtData.ModelPrice[0]);
			Int(mp[0]); Int(mp[1]); Int(mp[2]);
			Int(owned ? YachtData.FittingPrice[0] : 0); Int(YachtData.FittingPrice[1]);
			for (int i = 0; i < 4; i++) Int(!owned && i == YachtData.FreeLight ? 0 : YachtData.LightPrice[i]);
			for (int i = 4; i < 8; i++) Int(YachtData.LightPrice[i]);
			Int(-1); Int(-1); Int(-1); Int(-1);
			End();
		}
		if (Begin(movie, "APPEND_YACHT_DATA_SLOT"))
		{
			Int(Slot);
			for (int i = 0; i < 16; i++) Int(!owned && i == 0 ? 0 : YachtData.ColourPrice[i]);
			Int(owned ? YachtData.FlagPrice : 0);
			Int(owned ? YachtData.NamePrice : 0);
			End();
		}
		if (Begin(movie, "APPEND_YACHT_DATA_SLOT"))
		{
			Int(Slot);
			for (int i = 0; i < 13; i++) Int(-1);
			End();
		}
		if (Begin(movie, "APPEND_YACHT_DATA_SLOT"))
		{
			Int(Slot);
			for (int i = 0; i < 18; i++) Int(-1);
			End();
		}
		if (Begin(movie, "APPEND_YACHT_DATA_SLOT"))
		{
			Int(Slot);
			for (int i = 0; i < 7; i++) Bool(false);
			End();
		}
	}

	internal static bool OnSelection(int movie, int page, int selection, PlayerState state)
	{
		if (!IsYachtPage(page)) return false;
		if (page == 24 && selection == 0 && !TextInput.Active)
		{
			nameMovie = movie;
			string now = pendingName ?? (YachtCore.Owned(state) ? YachtCore.Config(state).Name : "Galaxy Super Yacht");
			TextInput.Ask(now, 20, delegate (string res)
			{
				if (res != null) pendingName = res.Length > 20 ? res.Substring(0, 20) : res;
				GssiLog.Write("yacht site: name '" + pendingName + "'");
				try { if (nameMovie >= 0) SendData(nameMovie, state); } catch (Exception ex) { GssiLog.Write("yacht site: name slot " + ex.Message); }
			});
			return true;
		}
		return true;
	}

	internal static bool Buy(int movie, PlayerState state, Action save)
	{
		int flag = Function.Call<int>(Hash.GET_GLOBAL_ACTIONSCRIPT_FLAG, 11);
		YachtConfig c = new YachtConfig
		{
			Colour = Bits(flag, 6, 6),
			Light = Bits(flag, 12, 6),
			Flag = Bits(flag, 18, 6),
			Model = Bits(flag, 24, 2),
			Fitting = Bits(flag, 26, 2)
		};
		c.Name = pendingName ?? (YachtCore.Owned(state) ? YachtCore.Config(state).Name : "Galaxy Super Yacht");
		if (YachtCore.Owned(state))
		{

			YachtConfig cur = YachtCore.Config(state);
			bool kept = (cur.Colour != 0 && c.Colour == cur.Colour) || (cur.Light != 0 && c.Light == cur.Light) || (cur.Flag != 0 && c.Flag == cur.Flag) || (cur.Model != 0 && c.Model == cur.Model) || (cur.Fitting != 0 && c.Fitting == cur.Fitting);
			bool any = cur.Colour != 0 || cur.Light != 0 || cur.Flag != 0 || cur.Model != 0 || cur.Fitting != 0;
			if (any && !kept)
			{
				if (c.Colour == 0) c.Colour = cur.Colour;
				if (c.Light == 0) c.Light = cur.Light;
				if (c.Flag == 0) c.Flag = cur.Flag;
				if (c.Model == 0) c.Model = cur.Model;
				if (c.Fitting == 0) c.Fitting = cur.Fitting;
				GssiLog.Write("yacht site: site did not return current options (flag11=" + flag + ") — zero groups kept as they are");
			}
		}
		GssiLog.Write("yacht site: buy flag11=" + flag + " -> " + c + " price " + YachtCore.Price(state, c));
		string err = YachtCore.Buy(state, c, save);
		if (err != null)
		{
			Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "Click_Fail", "WEB_NAVIGATION_SOUNDS_PHONE", true);
			GoTo(movie, "WWW_DOCKTEASE_COM_S_YACHT_D_PURCHASE_FAILED");
			Notification.PostTicker("~r~Яхта:~s~ " + err, isImportant: true);
			GssiLog.Write("yacht site: fail " + err);
			return true;
		}
		pendingName = null;
		GoTo(movie, "WWW_DOCKTEASE_COM_S_YACHT_D_PURCHASE_SUCCESS");
		Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "Click_Special", "WEB_NAVIGATION_SOUNDS_PHONE", true);
		return true;
	}

	private static int Bits(int v, int start, int len) => (int)(((uint)v >> start) & ((1u << len) - 1));

	private static void GoTo(int movie, string alias)
	{
		if (!Begin(movie, "GO_TO_WEBPAGE")) return;
		Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "STRING");
		Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_WEBSITE, alias);
		Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
		End();
		GssiLog.Write("yacht site: go to " + alias);
	}

	private static bool Begin(int movie, string method) => Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie, method);
	private static void End() => Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
	private static void Int(int v) => Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, v);
	private static void Bool(bool v) => Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, v);
	private static void Str(string v) => Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_PLAYER_NAME_STRING, v ?? "");
}
