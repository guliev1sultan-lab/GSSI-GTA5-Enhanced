using System;
using System.Globalization;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal static class SimpleBiz
{
	internal const bool Enabled = true;

	internal const int DayMs = 2880000;
	internal const int SmokeDailyIncome = 1000;

	internal static bool Is(string category) => Enabled && (category == "carwash" || category == "smoke_on_the_water" || StoryBiz.Is(category));

	internal static string Name(string category) => StoryBiz.Is(category) ? StoryBiz.Name(category) : category == "carwash" ? "Автомойка" : "Smoke on the Water";

	internal static int Daily(PlayerState s, BusinessState b)
	{
		if (b.Category == "smoke_on_the_water") return SmokeDailyIncome;
		PropertyDef d = PropertyRegistry.Find(b.Category);
		return d != null && d.DailyIncome != null ? Math.Max(0, d.DailyIncome(s, b)) : 0;
	}

	internal static int Tick(PlayerState s, BusinessState b, int elapsed)
	{
		MigrateOld(s, b);
		string key = b.Id + ".dayMs";
		long acc = 0L;
		if (s.Data.TryGetValue(key, out string v)) long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out acc);
		acc += Math.Min(Math.Max(elapsed, 0), 120000);
		int paid = 0;
		while (acc >= DayMs)
		{
			acc -= DayMs;
			int amount = Daily(s, b);
			if (amount <= 0) continue;
			Pay(b, amount, "Доход за сутки");
			paid += amount;
		}
		s.Data[key] = acc.ToString(CultureInfo.InvariantCulture);
		return paid;
	}

	private static void Pay(BusinessState b, long amount, string text)
	{
		GssiLedger.Income(b.Category, amount, text);
		GssiLog.Write("simple biz: " + b.Id + " income $" + amount.ToString(CultureInfo.InvariantCulture));
		GssiNotify.Job(Name(b.Category), "доход $" + amount.ToString("N0", CultureInfo.InvariantCulture));
	}

	private static void MigrateOld(PlayerState s, BusinessState b)
	{
		try
		{
			if (b.Safe > 0)
			{
				long safe = b.Safe;
				b.Safe = 0;
				Pay(b, safe, "Сейф: остаток при переходе на простой режим");
			}
			string wk = b.Category + ".wash";
			if (b.Category == "carwash" && s.Data.TryGetValue(wk, out string w))
			{
				string[] p = w.Split('|');
				s.Data.Remove(wk);
				if (p.Length >= 2 && long.TryParse(p[0], out long amt) && amt > 0)
				{
					long clean = amt * 85 / 100;
					Pay(b, clean, "Отмывание денег (возврат при переходе на простой режим)");
				}
			}
		}
		catch (Exception ex) { GssiLog.Write("simple biz: migrate " + b.Id + ": " + ex.Message); }
	}

	private static int nextRescue;

	internal static void Rescue(PlayerState s, PropertyDef d)
	{
		int now = Game.GameTime;
		if (now < nextRescue) return;
		nextRescue = now + 1000;
		try
		{
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || me.IsDead || d.Sites == null || d.Sites.Length == 0) return;
			Vector3 pos = me.Position;
			Vector3 probe = d.Probe;
			if (pos.Z > -20f || Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me) == 0) return;
			if (new Vector2(pos.X - probe.X, pos.Y - probe.Y).Length() > 150f) return;

			if (d.Category == "smoke_on_the_water" && OwnsCategory(s, "higgins_helitours")) return;
			int loc = 0;
			foreach (BusinessState b in s.Businesses.Values)
			{
				if (b.Category == d.Category && b.Owned && b.Location >= 0 && b.Location < d.Sites.Length) { loc = b.Location; break; }
			}
			Vector3 door = d.Sites[loc].Entrance;
			float h = EntranceBook.Heading(d.Category, loc);
			h = float.IsNaN(h) ? 0f : (h + 180f) % 360f;
			GssiLog.Write("simple biz: " + d.Category + " player inside old interior at " + pos + ", moving to street " + door);
			GTA.UI.Screen.FadeOut(350);
			Script.Wait(400);
			me.IsPositionFrozen = true;
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, door.X, door.Y, door.Z);
			me.PositionNoOffset = door;
			me.Heading = h;
			int until = Game.GameTime + 5000;
			while (Game.GameTime < until && !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me))
			{
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, door.X, door.Y, door.Z);
				Script.Wait(50);
			}
			me.IsPositionFrozen = false;
			GTA.UI.Screen.FadeIn(500);
			InteriorMapFix.Cleanup();
			GssiNotify.Job(Name(d.Category), "вы на улице у здания");
		}
		catch (Exception ex) { GssiLog.Write("simple biz: rescue: " + ex.Message); }
	}

	private static bool OwnsCategory(PlayerState s, string category)
	{
		foreach (BusinessState b in s.Businesses.Values)
		{
			if (b.Owned && b.Category == category) return true;
		}
		return false;
	}
}
