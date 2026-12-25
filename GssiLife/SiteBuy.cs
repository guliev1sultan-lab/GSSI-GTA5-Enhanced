using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public sealed class SiteBuyScript : Script
{
	private sealed class Site
	{
		public string Cat, Name;
		public long Price;
		public Vector3 Pos;
		public Vector3 At;
		public bool Grounded;
		public int Sprite;
		public bool Owned, Listed;
		public bool StoryOwn;
		public Blip Blip;
		public int NextResolve;
		public bool Water;
	}

	private readonly List<Site> sites = new List<Site>();
	private bool built;
	private int nextState;
	private int nextBuy;

	private Site card;
	private int cardRow;
	private int sellUntil;

	private static readonly Color Yellow = Color.FromArgb(110, 240, 200, 80);

	public SiteBuyScript()
	{
		Interval = 0;
		Tick += OnTick;
		Aborted += (o, e) => Cleanup();
	}

	private void Cleanup()
	{
		foreach (Site s in sites) { try { if (s.Blip != null && s.Blip.Exists()) s.Blip.Delete(); } catch { } s.Blip = null; }
	}

	private void Build()
	{
		if (PropertyRegistry.Find(McKenzieCatalog.Category) == null) return;
		foreach (StoryBiz.Item it in StoryBiz.Items)
		{
			if (!StoryBiz.Is(it.Cat)) continue;
			sites.Add(new Site { Cat = it.Cat, Name = it.Name, Price = it.Price, Pos = it.Pos, At = new Vector3(it.Pos.X, it.Pos.Y, it.Pos.Z - 0.9f), Sprite = it.Blip, Water = it.Cat == "story_sonar" });
		}
		PropertyDef d = PropertyRegistry.Find(McKenzieCatalog.Category);
		Vector3 door = d.Sites[0].Entrance;
		sites.Add(new Site { Cat = d.Category, Name = d.Brand, Price = d.Sites[0].Price, Pos = door, At = new Vector3(door.X, door.Y, door.Z - 0.9f), Sprite = d.Blip });
		built = true;
		GssiLog.Write("site buy: " + sites.Count + " sites ready");
	}

	private static string Money(long v) => "$" + v.ToString("N0", CultureInfo.InvariantCulture);

	private static string Prefix(string cat) => cat == McKenzieCatalog.Category ? "mckenzie" : "story biz";

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			PlayerState st = GssiLifeScript.Instance?.StateForMenu;
			if (st == null) return;
			if (!built) { Build(); if (!built) return; }
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || me.IsDead) { CloseCard(); return; }
			int now = Game.GameTime;
			if (now >= nextState)
			{
				nextState = now + 500;
				RefreshState(st);
			}
			bool inside = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me) != 0;
			Vector3 p = me.Position;
			foreach (Site s in sites)
			{
				if (!s.Listed) continue;
				float d2 = (float)Math.Sqrt((p.X - s.Pos.X) * (p.X - s.Pos.X) + (p.Y - s.Pos.Y) * (p.Y - s.Pos.Y));
				if (d2 > 120f) continue;
				if (!s.Grounded && now >= s.NextResolve) { s.NextResolve = now + 1000; Resolve(s); }
				if (inside || d2 > 60f) continue;
				if (s.Owned && s.Cat == McKenzieCatalog.Category) continue;
				if (s.StoryOwn && !s.Owned) continue;
				if (!s.Owned) continue;
				World.DrawMarker(MarkerType.Cylinder, new Vector3(s.At.X, s.At.Y, s.At.Z - 0.05f), Vector3.Zero, Vector3.Zero, new Vector3(1.5f, 1.5f, 0.6f), Yellow);
				bool near = !me.IsInVehicle() && new Vector2(p.X - s.At.X, p.Y - s.At.Y).Length() <= 1.6f && Math.Abs(p.Z - s.At.Z) < 3f;
				if (!near) { if (card == s) CloseCard(); continue; }
				if (!s.Owned) NearForSale(st, s);
				else NearOwned(st, s);
			}
			if (card != null && card.Owned == false) CloseCard();
		}
		catch (Exception ex) { GssiLog.Write("site buy: tick " + ex.Message); }
	}

	private void RefreshState(PlayerState st)
	{
		foreach (Site s in sites)
		{
			bool owned = st.Businesses.TryGetValue(s.Cat + "_0", out BusinessState b) && b.Owned;
			s.Owned = owned;
			s.StoryOwn = StoryBiz.StoryOwned(s.Cat);
			s.Listed = OwnerPicks.Listed(s.Cat, 0);

			bool want = false;
			if (want)
			{
				if (s.Blip == null || !s.Blip.Exists())
				{
					s.Blip = BlipReg.Make(new Vector3(s.At.X, s.At.Y, s.At.Z));
					s.Blip.Sprite = (BlipSprite)s.Sprite;
					s.Blip.Color = BlipColor.Yellow;
					s.Blip.IsShortRange = true;
					s.Blip.Name = "Купить: " + s.Name;
				}
				else if (s.Grounded) s.Blip.Position = s.At;
			}
			else if (s.Blip != null)
			{
				try { if (s.Blip.Exists()) s.Blip.Delete(); } catch { }
				s.Blip = null;
			}
		}
	}

	private void Resolve(Site s)
	{
		Vector3 pos = s.Pos;
		if (Ground(pos.X, pos.Y, pos.Z, s.Water, out float gz))
		{
			s.At = new Vector3(pos.X, pos.Y, gz);
			s.Grounded = true;
			GssiLog.Write("site buy: " + s.Cat + " circle at " + s.At.X.ToString("0.0", CultureInfo.InvariantCulture) + ", " + s.At.Y.ToString("0.0", CultureInfo.InvariantCulture) + ", " + gz.ToString("0.00", CultureInfo.InvariantCulture) + " (ground)");
			return;
		}
		if (!s.Water) return;
		for (float r = 2f; r <= 40f; r += 2f)
		{
			int steps = (int)(r * 1.5f) + 8;
			for (int i = 0; i < steps; i++)
			{
				double a = i * Math.PI * 2.0 / steps;
				float x = pos.X + (float)Math.Cos(a) * r, y = pos.Y + (float)Math.Sin(a) * r;
				if (Ground(x, y, pos.Z, true, out float z2))
				{
					s.At = new Vector3(x, y, z2);
					s.Grounded = true;
					GssiLog.Write("site buy: " + s.Cat + " point was in water, moved " + r.ToString("0", CultureInfo.InvariantCulture) + " m to " + x.ToString("0.0", CultureInfo.InvariantCulture) + ", " + y.ToString("0.0", CultureInfo.InvariantCulture) + ", " + z2.ToString("0.00", CultureInfo.InvariantCulture));
					return;
				}
			}
		}
	}

	private static bool Ground(float x, float y, float z, bool dry, out float gz)
	{
		gz = 0f;
		OutputArgument o = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x, y, z + 1.5f, o, false, false)) return false;
		float g = o.GetResult<float>();
		if (Math.Abs(g - z) > (dry ? 6f : 3f)) return false;
		if (dry)
		{
			OutputArgument w = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_WATER_HEIGHT, x, y, g + 1f, w) && w.GetResult<float>() > g - 0.25f) return false;
		}
		gz = g;
		return true;
	}

	private void NearForSale(PlayerState st, Site s)
	{
		GssiHint.Frame("~INPUT_CONTEXT~ Купить " + s.Name + " за " + Money(s.Price));
		if (!Game.IsControlJustPressed(Control.Context)) return;
		if (!ClickGuard.Allow("site-buy|" + s.Cat, 2000)) return;
		Buy(st, s);
	}

	private void Buy(PlayerState st, Site s)
	{
		string pre = Prefix(s.Cat) + ": buy at site " + s.Cat + " " + Money(s.Price).Replace(",", "");
		try
		{
			if (StoryBiz.StoryOwned(s.Cat)) { GssiLog.Write(pre + " skip: дом текущего героя (сюжет)"); return; }
			if (st.Bank < s.Price)
			{
				GssiLog.Write(pre + " fail: не хватает денег (есть " + Money(st.Bank).Replace(",", "") + ")");
				GssiNotify.Purchase("~r~Не хватает денег:~s~ нужно " + Money(s.Price) + ", на личном счёте " + Money(st.Bank));
				return;
			}
			PropertyOffer o = MapMarket.Offer(s.Cat, 0);
			if (o == null) { GssiLog.Write(pre + " fail: нет предложения"); return; }

			string msg = MapMarket.Buy(new MapMarket.Item { Category = s.Cat, Location = 0, Name = o.Name, Price = s.Price, Owned = false, Pos = s.Pos });
			bool ok = st.Businesses.TryGetValue(s.Cat + "_0", out BusinessState b) && b.Owned;
			if (ok) { s.Owned = true; GssiLog.Write(pre + " ok"); }
			else
			{
				GssiLog.Write(pre + " fail: " + (msg ?? "покупка не прошла (район банды, одно владение или отказ игры)"));
				if (msg != null) GssiNotify.Purchase("~r~" + msg);
			}
		}
		catch (Exception ex) { GssiLog.Write(pre + " fail: " + ex.Message); }
	}

	private void NearOwned(PlayerState st, Site s)
	{
		if (!StoryBiz.Is(s.Cat)) return;
		if (!st.Businesses.TryGetValue(s.Cat + "_0", out BusinessState b) || !b.Owned) { CloseCard(); return; }
		if (StoryBiz.IsHouse(s.Cat)) { NearOwnedHouse(st, s, b); return; }
		if (card != s)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ " + s.Name + " — управление");
			if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("site-card|" + s.Cat, 800)) { card = s; cardRow = 0; sellUntil = 0; }
			return;
		}
		Game.DisableControlThisFrame(Control.Phone);
		Game.DisableControlThisFrame(Control.Attack);
		Game.DisableControlThisFrame(Control.Aim);
		Game.DisableControlThisFrame(Control.Context);
		Game.DisableControlThisFrame(Control.FrontendPause);
		Game.DisableControlThisFrame(Control.FrontendPauseAlternate);
		int now = Game.GameTime;
		long val = GssiEconomy.Value(st, b);
		bool canSell = OwnerPicks.Mech(s.Cat, "resale");
		int rows = 4 + (canSell ? 1 : 0);
		string t = s.Name.ToUpperInvariant() + "~n~Доход: " + Money(StoryBiz.Daily(b)) + " в игровые сутки (на счёт бизнесов)~n~";
		for (int k = 0; k < 3; k++) t += Row(cardRow == k, StoryBiz.Label(b, k)) + "~n~";
		int sellRow = 3, closeRow = canSell ? 4 : 3;
		if (canSell) t += Row(cardRow == sellRow, now < sellUntil ? "~r~Точно продать за " + Money(val) + "? Enter ещё раз" : "Продать за " + Money(val)) + "~n~";
		t += Row(cardRow == closeRow, "Закрыть") + "~n~Enter — выбрать, Backspace — выйти";
		GssiHint.Menu(t);
		if (Game.IsControlJustPressed(Control.FrontendUp)) { cardRow = (cardRow + rows - 1) % rows; sellUntil = 0; }
		else if (Game.IsControlJustPressed(Control.FrontendDown)) { cardRow = (cardRow + 1) % rows; sellUntil = 0; }
		else if (Game.IsControlJustPressed(Control.FrontendCancel)) CloseCard();
		else if (Game.IsControlJustPressed(Control.FrontendAccept))
		{
			if (!ClickGuard.Allow("site-card-act|" + s.Cat + "|" + cardRow, 1000)) return;
			if (cardRow < 3)
			{
				string err = StoryBiz.Upgrade(st, b, cardRow, null);
				GssiNotify.Result(s.Name, err, StoryBiz.KindTitle(cardRow) + ": улучшено");
				Save();
			}
			else if (canSell && cardRow == sellRow)
			{
				if (now < sellUntil)
				{
					string msg = GssiEconomy.Sell(st, b);
					GssiLog.Write(Prefix(s.Cat) + ": sell at site " + s.Cat + " — " + msg);
					GssiNotify.Purchase(msg);
					Save();
					CloseCard();
				}
				else sellUntil = now + 3000;
			}
			else CloseCard();
		}
	}

	private void NearOwnedHouse(PlayerState st, Site s, BusinessState b)
	{
		if (card != s)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ " + s.Name + " — ваш дом");
			if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("site-card|" + s.Cat, 800)) { card = s; cardRow = 0; sellUntil = 0; }
			return;
		}
		Game.DisableControlThisFrame(Control.Phone);
		Game.DisableControlThisFrame(Control.Attack);
		Game.DisableControlThisFrame(Control.Aim);
		Game.DisableControlThisFrame(Control.Context);
		Game.DisableControlThisFrame(Control.FrontendPause);
		Game.DisableControlThisFrame(Control.FrontendPauseAlternate);
		int now = Game.GameTime;
		long val = GssiEconomy.Value(st, b);
		bool canSell = OwnerPicks.Mech(s.Cat, "resale");
		bool resp = HeroHomes.RespawnHere(st, s.Cat);
		int rows = 2 + (canSell ? 1 : 0);
		int sellRow = 1, closeRow = canSell ? 2 : 1;
		string t = s.Name.ToUpperInvariant() + "~n~Ваш дом: вход свободный, кровать, душ, гардероб, ТВ работают~n~";
		t += Row(cardRow == 0, "После больницы/ареста возрождаться здесь: " + (resp ? "ВКЛ" : "ВЫКЛ")) + "~n~";
		if (canSell) t += Row(cardRow == sellRow, now < sellUntil ? "~r~Точно продать за " + Money(val) + "? Enter ещё раз" : "Продать за " + Money(val)) + "~n~";
		t += Row(cardRow == closeRow, "Закрыть") + "~n~Enter — выбрать, Backspace — выйти";
		GssiHint.Menu(t);
		if (Game.IsControlJustPressed(Control.FrontendUp)) { cardRow = (cardRow + rows - 1) % rows; sellUntil = 0; }
		else if (Game.IsControlJustPressed(Control.FrontendDown)) { cardRow = (cardRow + 1) % rows; sellUntil = 0; }
		else if (Game.IsControlJustPressed(Control.FrontendCancel)) CloseCard();
		else if (Game.IsControlJustPressed(Control.FrontendAccept))
		{
			if (!ClickGuard.Allow("site-card-act|" + s.Cat + "|" + cardRow, 1000)) return;
			if (cardRow == 0)
			{
				HeroHomes.SetRespawn(st, s.Cat, !resp);
				GssiNotify.Result(s.Name, null, !resp ? "после больницы и ареста вы появитесь у этого дома" : "возрождение у дома выключено");
				Save();
			}
			else if (canSell && cardRow == sellRow)
			{
				if (now < sellUntil)
				{
					HeroHomes.SetRespawn(st, s.Cat, false);
					string msg = GssiEconomy.Sell(st, b);
					GssiLog.Write("hero homes: sell at site " + s.Cat + " — " + msg);
					GssiNotify.Purchase(msg);
					Save();
					CloseCard();
				}
				else sellUntil = now + 3000;
			}
			else CloseCard();
		}
	}

	private static string Row(bool sel, string text) => sel ? "~y~> " + text + "~s~" : "   " + text;

	private static void Save() { try { GssiLifeScript.Instance?.SaveNow(); } catch { } }

	private void CloseCard() { card = null; sellUntil = 0; }
}
