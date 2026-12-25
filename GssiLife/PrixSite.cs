using System;
using GTA;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class PrixSite
{
	internal const int WebsiteId = 31;

	private const string Url = "WWW_PRIXLUXURYREALESTATE_COM";

	internal static Action Save;

	private static int lastPage = -1;

	internal static bool Handles(int websiteId)
	{
		return websiteId == WebsiteId;
	}

	internal static void Fill(int movie, int site, int page, PlayerState state, Action save)
	{
		if (!MansionsRemoved.Enabled) return;
		if (save != null)
		{
			Save = save;
		}
		if (!Handles(site) || state == null)
		{
			return;
		}
		int prev = lastPage;
		lastPage = page;
		if (page <= 2)
		{

			SendListings(movie, state);
		}
		if (page == 8 && prev != 8)
		{
			Purchase(movie, state);
		}
	}

	internal static bool OnSelection(int movie, int site, int page, int selection, PlayerState state, Action save)
	{
		if (!MansionsRemoved.Enabled) return false;
		if (save != null)
		{
			Save = save;
		}
		if (!Handles(site) || page != 6 || selection < 0 || selection > 2)
		{
			return false;
		}
		Ped me = Game.Player.Character;
		GTA.Math.Vector3 p = me.Position;

		Function.Call((Hash)0xED640017ED337E45uL, "XM25_GENERIC_HI", MansionCatalog.PersonaVoices[selection], p.X, p.Y, p.Z, "SPEECH_PARAMS_FORCE_FRONTEND");
		GssiLog.Write("prix: persona preview " + selection);
		return true;
	}

	internal static void SendListings(int movie, PlayerState state)
	{
		if (!Begin(movie, "SET_DATA_SLOT_EMPTY"))
		{
			return;
		}
		End();
		bool anyOwned = MansionCore.OwnsAny(state);
		bool security = MansionCore.SecurityTeam(state);
		bool ownsArcade = OwnsCategory(state, "arcade");
		bool ownsAgency = OwnsCategory(state, "agency");
		for (int slot = 0; slot < 3; slot++)
		{
			int loc = MansionCatalog.SiteOfSlot[slot];
			MansionCatalog.Site site = MansionCatalog.Sites[loc];
			BusinessState b = Owned(state, loc);
			bool own = b != null;
			if (Begin(movie, "SET_DATA_SLOT"))
			{
				I(10 + slot);
				I(slot);
				Text(MansionCatalog.NameLabels[loc], site.Name);
				Text(MansionCatalog.AreaLabels[loc], site.Area);
				Text(MansionCatalog.DescLabels[loc], site.Name + " — " + site.Area);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_LITERAL_STRING, MansionCatalog.Pictures[loc]);
				End();
			}

			if (Begin(movie, "APPEND_OFFICE_DATA_SLOT"))
			{
				I(10 + slot);
				for (int k = 0; k < 4; k++)
				{
					Pair(own ? MansionCatalog.TintRenovationPrices[k] : MansionCatalog.TintPrices[k]);
				}
				for (int k = 0; k < 6; k++)
				{
					Pair(own ? MansionCatalog.PatternRenovationPrices[k] : MansionCatalog.PatternPrices[k]);
				}
				End();
			}

			if (Begin(movie, "APPEND_OFFICE_DATA_SLOT"))
			{
				I(10 + slot);
				for (int k = 0; k < 3; k++)
				{
					Pair(own ? MansionCatalog.ThemeRenovationPrices[k] : MansionCatalog.ThemePrices[k]);
				}
				for (int k = 0; k < 6; k++)
				{
					I(0);
				}
				End();
			}

			if (Begin(movie, "APPEND_OFFICE_DATA_SLOT"))
			{
				I(10 + slot);
				Pair(MansionCatalog.ArmoryPrice);
				Pair(MansionCatalog.ArcadePrice);
				Pair(MansionCatalog.PodiumPrice);
				Pair(MansionCatalog.WorkshopPrice);
				if (!security)
				{
					Pair(MansionCatalog.SecurityTeamPrice);
				}
				else
				{
					I(0);
					I(0);
				}

				long credit = own ? 0L : Market.Quote(state, MansionCatalog.Offer(loc), new PurchaseOptions(), null).TradeInCredit;
				if (credit > 0)
				{
					I((int)Math.Max(0L, site.Price - credit));
					I((int)site.Price);
				}
				else
				{
					Pair(site.Price);
				}
				End();
			}

			if (Begin(movie, "APPEND_OFFICE_DATA_SLOT"))
			{
				I(10 + slot);
				I(own ? (b.Decor & 3) : -1);
				I(own ? Math.Min(5, b.Decor >> 2) : -1);
				I(own ? Math.Max(0, Math.Min(2, b.InteriorStyle)) : -1);
				I(anyOwned ? MansionCore.Persona(state) : -1);
				I(own ? (b.GarageLevel & 1) : -1);
				I(own ? ((b.GarageLevel >> 1) & 1) : -1);
				I(own ? ((b.GarageLevel >> 2) & 1) : -1);
				I(own ? ((b.GarageLevel >> 3) & 1) : -1);
				I(anyOwned ? (security ? 1 : 0) : -1);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, ownsArcade);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, ownsAgency);
				End();
			}
		}
		if (Begin(movie, "UPDATE_TEXT"))
		{
			End();
		}
		GssiLog.Write("prix: listings sent, owned " + MansionCore.Owned(state).Count + ", security " + security);
	}

	private static void Purchase(int movie, PlayerState state)
	{
		int flag = Function.Call<int>(Hash.GET_GLOBAL_ACTIONSCRIPT_FLAG, 13);
		int slot = Math.Max(0, Math.Min(2, Bits(flag, 0, 2)));
		int loc = MansionCatalog.SiteOfSlot[slot];
		int tint = Bits(flag, 2, 2);
		int pattern = Math.Min(5, Bits(flag, 4, 3));
		int style = Math.Min(2, Bits(flag, 7, 2));
		int persona = Math.Min(2, Bits(flag, 9, 2));
		int rooms = Bits(flag, 11, 4);
		bool wantSecurity = ((flag >> 15) & 1) != 0 && !MansionCore.SecurityTeam(state);
		if ((rooms & 2) != 0 && !OwnsCategory(state, "arcade"))
		{

			rooms &= ~2;
			GssiLog.Write("prix: arcade room skipped — no arcade owned");
		}
		PurchaseOptions opts = new PurchaseOptions
		{
			InteriorStyle = style,
			Decor = tint | (pattern << 2),
			GarageLevel = rooms,
			Staff = persona
		};
		string pre = MansionCatalog.ResultPrefix[loc];
		string name = MansionCatalog.Sites[loc].Name;
		GssiLog.Write("prix: buy page flag " + flag + " -> mansion " + loc + " style " + style + " tint " + tint + " pattern " + pattern + " persona " + persona + " rooms " + rooms + " security " + wantSecurity);

		state.Bank = Game.Player.Money;
		BusinessState b = Owned(state, loc);
		try
		{
			if (b == null)
			{
				BuyNew(movie, state, loc, opts, wantSecurity, pre, name);
			}
			else
			{
				Renovate(movie, state, b, opts, wantSecurity, pre, name);
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("prix: purchase failed: " + ex.Message);
			Result(movie, false, pre + "_F_BUY_6", "Сейчас купить " + name + " нельзя.");
		}
		Game.Player.Money = (int)Math.Max(0L, Math.Min(2147483647L, state.Bank));
		SendListings(movie, state);
	}

	private static void BuyNew(int movie, PlayerState state, int loc, PurchaseOptions opts, bool wantSecurity, string pre, string name)
	{
		PropertyOffer offer = MansionCatalog.Offer(loc);
		PurchaseQuote quote = Market.Quote(state, offer, opts, null);
		long extra = wantSecurity ? MansionCatalog.SecurityTeamPrice : 0L;
		long total = quote.Total + extra;
		if (state.Bank < total)
		{
			GssiLog.Write("prix: not enough money for " + offer.Id + ": need " + total + ", have " + state.Bank);
			Result(movie, false, pre + "_F_BUY_2", "Не хватает денег на " + name + ": нужно $" + total.ToString("N0") + ".");
			return;
		}
		string oldId = quote.ReplacedBusinessId;
		BusinessState bought = Market.CommitPurchase(state, offer, opts, quote, delegate(BusinessState nb)
		{

			MansionCore.MoveGarage(state, oldId, nb.Id);
			MansionCore.SetPersona(state, opts.Staff);
			if (wantSecurity)
			{
				state.Bank -= MansionCatalog.SecurityTeamPrice;
				MansionCore.SetSecurity(state, true);
			}
		}, Save ?? (Action)delegate { });
		if (bought == null)
		{
			GssiLog.Write("prix: purchase refused " + offer.Id);
			Result(movie, false, pre + "_F_BUY_6", "Сейчас купить " + name + " нельзя.");
			return;
		}
		GssiLog.Write("prix: bought " + offer.Id + " for $" + total + (string.IsNullOrEmpty(oldId) ? "" : " (moved from " + oldId + ", trade-in $" + quote.TradeInCredit + ")"));
		Notification.PostTicker("~g~Prix Luxury:~s~ " + name + " куплен за $" + total.ToString("N0") + (string.IsNullOrEmpty(oldId) ? "" : " (зачёт старого особняка $" + quote.TradeInCredit.ToString("N0") + ", машины переехали в новый гараж)") + ". ИИ-помощник уже ждёт вас.", isImportant: true);
		Speak(opts.Staff);
		Result(movie, true, pre + "_S_BUY", "Поздравляем с покупкой: " + name + "!");
	}

	private static void Renovate(int movie, PlayerState state, BusinessState b, PurchaseOptions opts, bool wantSecurity, string pre, string name)
	{

		int curTint = b.Decor & 3, curPattern = Math.Min(5, b.Decor >> 2), curStyle = Math.Max(0, Math.Min(2, b.InteriorStyle)), curPersona = MansionCore.Persona(state), curRooms = b.GarageLevel & 15;
		int inTint = opts.Decor & 3, inPattern = opts.Decor >> 2;
		bool kept = (curRooms != 0 && (opts.GarageLevel & curRooms) == curRooms) || (curTint != 0 && inTint == curTint) || (curPattern != 0 && inPattern == curPattern) || (curStyle != 0 && opts.InteriorStyle == curStyle) || (curPersona != 0 && opts.Staff == curPersona);
		if (!kept && (curTint != 0 || curPattern != 0 || curStyle != 0 || curPersona != 0 || curRooms != 0))
		{
			if (inTint == 0) inTint = curTint;
			if (inPattern == 0) inPattern = curPattern;
			opts.Decor = inTint | (inPattern << 2);
			if (opts.InteriorStyle == 0) opts.InteriorStyle = curStyle;
			if (opts.Staff == 0) opts.Staff = curPersona;
			GssiLog.Write("prix: site did not return current options — zero groups of " + b.Id + " kept as they are");
		}

		opts.GarageLevel |= b.GarageLevel & 15;
		long cost = MansionCatalog.RenovationPrice(b, opts) + (wantSecurity ? MansionCatalog.SecurityTeamPrice : 0L);
		bool personaChanged = opts.Staff != MansionCore.Persona(state);
		bool roomChanged = opts.InteriorStyle != b.InteriorStyle || opts.Decor != b.Decor || opts.GarageLevel != b.GarageLevel;
		if (state.Bank < cost)
		{
			GssiLog.Write("prix: not enough money to renovate " + b.Id + ": need " + cost + ", have " + state.Bank);
			Result(movie, false, pre + "_F_BUY_2", "Не хватает денег на переделку: нужно $" + cost.ToString("N0") + ".");
			return;
		}
		BusinessState old = b.Copy();
		string oldPersona = state.Data.TryGetValue("concierge.persona", out string v) ? v : null;
		bool oldSecurity = MansionCore.SecurityTeam(state);
		long oldBank = state.Bank;
		b.InteriorStyle = opts.InteriorStyle;
		b.Decor = opts.Decor;
		b.GarageLevel = opts.GarageLevel;
		b.PaidPrice += cost;
		MansionCore.SetPersona(state, opts.Staff);
		if (wantSecurity)
		{
			MansionCore.SetSecurity(state, true);
		}
		state.Bank -= cost;
		try
		{
			Save?.Invoke();
		}
		catch
		{

			b.InteriorStyle = old.InteriorStyle;
			b.Decor = old.Decor;
			b.GarageLevel = old.GarageLevel;
			b.PaidPrice = old.PaidPrice;
			if (oldPersona == null)
			{
				state.Data.Remove("concierge.persona");
			}
			else
			{
				state.Data["concierge.persona"] = oldPersona;
			}
			MansionCore.SetSecurity(state, oldSecurity);
			state.Bank = oldBank;
			throw;
		}
		if (roomChanged || personaChanged)
		{

			MansionCore.PendingReload = b.Location;
		}
		GssiLog.Write("prix: renovated " + b.Id + " for $" + cost + " style " + b.InteriorStyle + " decor " + b.Decor + " rooms " + b.GarageLevel + " persona " + opts.Staff);
		Notification.PostTicker("~g~Prix Luxury:~s~ " + name + " переделан за $" + cost.ToString("N0") + ".", isImportant: true);
		if (personaChanged)
		{
			Speak(opts.Staff);
		}
		Result(movie, true, pre + "_S_REN", "Наслаждайтесь обновлённым особняком: " + name + "!");
	}

	private static void Result(int movie, bool ok, string label, string fallback)
	{
		if (Begin(movie, "SET_DATA_SLOT"))
		{
			I(1);
			Text(ok ? "MP_OFF_S_BUY_T" : "MP_OFF_F_BUY_T", ok ? "ПОКУПКА ЗАВЕРШЕНА" : "ПОКУПКА НЕ УДАЛАСЬ");
			End();
		}
		if (Begin(movie, "SET_DATA_SLOT"))
		{
			I(2);
			Text(label, fallback);
			End();
		}
		Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, ok ? "Click_Special" : "Click_Fail", "WEB_NAVIGATION_SOUNDS_PHONE", true);
		string page = Url + (ok ? "_S_PURCHASE_D_SUCCESS" : "_S_PURCHASE_D_ERROR");
		if (Begin(movie, "GO_TO_WEBPAGE"))
		{
			Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "STRING");
			Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_WEBSITE, page);
			Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
			End();
		}
		lastPage = -1;
		if (!ok)
		{
			Notification.PostTicker("~r~Prix Luxury:~s~ " + fallback, isImportant: true);
		}
		GssiLog.Write("prix: result " + (ok ? "success" : "failed") + " " + label + " -> " + page);
	}

	private static void Speak(int persona)
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists())
		{
			return;
		}
		GTA.Math.Vector3 p = me.Position;
		Function.Call((Hash)0xED640017ED337E45uL, "XM25_GENERIC_HI", MansionCatalog.PersonaVoices[Math.Max(0, Math.Min(2, persona))], p.X, p.Y, p.Z, "SPEECH_PARAMS_FORCE_FRONTEND");
	}

	private static BusinessState Owned(PlayerState state, int loc)
	{
		return state.Businesses.TryGetValue("mansion_" + loc, out BusinessState b) && b.Owned && b.Category == MansionCatalog.Category ? b : null;
	}

	private static bool OwnsCategory(PlayerState state, string category)
	{
		foreach (BusinessState b in state.Businesses.Values)
		{
			if (b.Owned && string.Equals(b.Category, category, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	private static int Bits(int v, int start, int len)
	{
		return (v >> start) & ((1 << len) - 1);
	}

	private static bool Begin(int movie, string method)
	{
		return Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie, method);
	}

	private static void End()
	{
		Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
	}

	private static void I(int v)
	{
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, v);
	}

	private static void Pair(long price)
	{
		if (price <= 0)
		{

			I(0);
			I(0);
			return;
		}
		I((int)Math.Min(2147483647L, price));
		I(-1);
	}

	private static void Text(string label, string fallbackText)
	{
		if (!string.IsNullOrEmpty(label) && Function.Call<bool>(Hash.DOES_TEXT_LABEL_EXIST, label))
		{
			Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, label);
			Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
			return;
		}
		Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "STRING");
		Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, fallbackText ?? "");
		Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
	}
}
