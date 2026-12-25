using System;
using System.Collections.Generic;
using System.Globalization;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal static class MansionsRemoved
{
	internal const bool Enabled = false;

	private const string RefundKey = "mansions_refunded";
	private static bool worldDone;
	private static int nextTry;

	private static readonly Vector3[][] Gates =
	{
		new[] { new Vector3(-2556.654f, 1915.729f, 169.076f), new Vector3(-2559.187f, 1910.86f, 169.076f) },
		new[] { new Vector3(536.9908f, 777.0703f, 202.3633f), new Vector3(540.3844f, 772.7703f, 202.3633f) },
		new[] { new Vector3(-1693.4988f, 486.2354f, 129.2232f), new Vector3(-1688.2344f, 487.7502f, 129.2232f) }
	};

	internal static void Tick(PlayerState s, Action save)
	{
		if (s == null || Game.GameTime < 15000 || Game.GameTime < nextTry) return;
		nextTry = Game.GameTime + 2000;
		if (!worldDone)
		{
			worldDone = true;
			RestoreWorld();
		}
		if (!s.Data.ContainsKey(RefundKey))
		{
			try { Refund(s, save); }
			catch (Exception ex) { GssiLog.Write("mansions removed: refund failed " + ex.Message); }
		}
	}

	private static void RestoreWorld()
	{
		try
		{
			int on = 0, off = 0;
			foreach (MansionCatalog.Site site in MansionCatalog.Sites)
			{
				if (site.StoryIpls != null)
				{
					foreach (string ipl in site.StoryIpls)
					{
						if (!Function.Call<bool>(Hash.IS_IPL_ACTIVE, ipl)) { Function.Call(Hash.REQUEST_IPL, ipl); on++; }
					}
				}
				if (site.Ipls != null)
				{
					foreach (string ipl in site.Ipls)
					{
						if (Function.Call<bool>(Hash.IS_IPL_ACTIVE, ipl)) { Function.Call(Hash.REMOVE_IPL, ipl); off++; }
					}
				}
			}
			int hr = Game.GenerateHash("PROP_LRGGATE_01C_R"), hl = Game.GenerateHash("PROP_LRGGATE_01C_L");
			foreach (Vector3[] g in Gates)
			{
				Function.Call(Hash.REMOVE_MODEL_HIDE, g[0].X, g[0].Y, g[0].Z, 1f, hr, false);
				Function.Call(Hash.REMOVE_MODEL_HIDE, g[1].X, g[1].Y, g[1].Z, 1f, hl, false);
			}
			for (int c = 20; c <= 22; c++) Function.Call(Hash.SET_MINIMAP_COMPONENT, c, false, -1);
			GssiLog.Write("mansions removed: story buildings restored (story ipl requested " + on + ", online ipl removed " + off + ", gates unhidden)");
		}
		catch (Exception ex) { GssiLog.Write("mansions removed: world restore failed " + ex.Message); }
	}

	private static void Refund(PlayerState s, Action save)
	{
		long total = 0;
		int count = 0;
		var ids = new List<string>();
		foreach (BusinessState b in s.Businesses.Values)
		{
			if (b.Category != "mansion") continue;
			ids.Add(b.Id);
			if (!b.Owned) continue;
			long paid = b.PaidPrice;
			if (paid <= 0 && b.Location >= 0 && b.Location < MansionCatalog.Sites.Length) paid = MansionCatalog.Offer(b.Location).BasePrice;
			total += paid;
			count++;
		}
		bool security = s.Data.ContainsKey("mansion.security");
		if (count > 0 && security) total += MansionCatalog.SecurityTeamPrice;

		int moved = 0, kept = 0;
		BusinessState arcade = null;
		foreach (BusinessState b in s.Businesses.Values) if (b.Owned && b.Category == "arcade") { arcade = b; break; }
		foreach (string id in ids)
		{
			for (int i = 0; i < MansionCore.GarageSlots; i++)
			{
				string key = id + ".car" + i.ToString(CultureInfo.InvariantCulture);
				if (!s.Data.TryGetValue(key, out string car)) continue;
				s.Data.Remove(key);
				string target = null;
				if (arcade != null)
				{
					for (int g = 0; g < 10; g++)
					{
						string k = arcade.Id + ".garage" + g;
						if (!s.Data.ContainsKey(k)) { target = k; break; }
					}
				}
				if (target != null) { s.Data[target] = car; moved++; }
				else
				{
					int n = 0;
					while (s.Data.ContainsKey("mansions_removed.car" + n)) n++;
					s.Data["mansions_removed.car" + n] = car;
					kept++;
				}
			}
		}
		foreach (string id in ids)
		{
			s.Businesses.Remove(id);
			s.Data.Remove("econ.value." + id);
		}
		s.Data.Remove("mansion.security");
		s.Data.Remove("concierge.persona");
		s.Data.Remove("concierge.mute");
		s.Data.Remove("concierge.boost");
		s.Data.Remove("concierge.lastBoost");
		s.Bank += total;
		s.Data[RefundKey] = "1";
		try { save(); }
		catch (Exception ex) { GssiLog.Write("mansions removed: save failed " + ex.Message); }
		GssiLog.Write("mansions removed: refunded " + count + " ($" + total + "), cars moved to arcade " + moved + ", cars kept in save " + kept);
		if (count > 0) GssiNotify.Purchase("Особняки убраны из мода, возвращено $" + total.ToString("N0"));
	}
}
