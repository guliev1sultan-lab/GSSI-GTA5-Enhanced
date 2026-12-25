using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public sealed class SaleSignsScript : Script
{
	private sealed class Spot
	{
		public string Key, Name, Cat, BizId, OfferId;
		public int Loc;
		public long Price;
		public Vector3 Door;
		public float Heading = float.NaN;
		public bool Biz;
		public bool Water;
		public bool Owned;
		public bool Listed = true;
		public Vector3 Circle, SignAt;
		public float SignHeading;
		public bool Grounded;
		public int NextResolve;
		public Prop Sign;
	}

	private const float Near = 150f, Far = 175f;
	private const int MaxSigns = 12;
	private const float ArcadeGate = 4.5f;
	private static readonly string[] SignModels = { "prop_forsale_lrg_01", "prop_forsale_lrg_02", "prop_forsale_sign_01", "prop_forsale_dyn_02" };
	private static readonly Color Yellow = Color.FromArgb(110, 240, 200, 80);
	private static readonly int[] ShopSprites = { 52, 71, 72, 73, 75, 93, 110, 121, 402 };

	private readonly List<Spot> spots = new List<Spot>();
	private readonly Dictionary<string, bool> lastOwned = new Dictionary<string, bool>();
	private bool ownedInit;
	private int nextBuild, nextOwned, nextShops, nextSave;
	private bool shopsLogged;
	private Model signModel;
	private bool modelChosen;
	private Spot window;
	private int nextArcadeNote;
	private readonly string dir = Path.Combine(Path.GetDirectoryName(typeof(SaleSignsScript).Assembly.Location), "GssiLife");

	public SaleSignsScript()
	{
		Interval = 0;
		Tick += OnTick;
		Aborted += (o, e) => Cleanup();
	}

	private void Cleanup()
	{
		foreach (Spot s in spots) DeleteSign(s);
	}

	private static void DeleteSign(Spot s)
	{
		try { if (s.Sign != null && s.Sign.Exists()) { s.Sign.IsPersistent = false; s.Sign.Delete(); } } catch { }
		s.Sign = null;
	}

	private void Build(PlayerState st)
	{
		Dictionary<string, Spot> old = new Dictionary<string, Spot>();
		foreach (Spot s in spots) old[s.Key] = s;
		List<Spot> list = new List<Spot>();
		foreach (MapMarket.Item it in MapMarket.Items())
		{
			PropertyOffer o;
			try { o = MapMarket.Offer(it.Category, it.Location); } catch { continue; }
			if (o == null) continue;
			string key = "m|" + o.Id;
			if (!old.TryGetValue(key, out Spot s)) s = new Spot { Key = key };
			s.Name = it.Name; s.Cat = it.Category; s.Loc = it.Location; s.Price = it.Price; s.OfferId = o.Id; s.Biz = false;
			Vector3 pos = EntranceBook.Pos(it.Category, it.Location, it.Pos);
			float h = EntranceBook.Heading(it.Category, it.Location);

			if (s.Grounded && new Vector2(s.Door.X - pos.X, s.Door.Y - pos.Y).Length() > 1.5f) { DeleteSign(s); s.Grounded = false; }
			if (!s.Grounded) { s.Door = pos; s.Heading = h; Layout(s); }
			s.Water = it.Category == "story_sonar";
			list.Add(s);
		}
		if (GssiBiz.Core.GssiBizShop.Ready)
		{
			foreach (GssiBiz.Core.GssiBizShop.Info b in GssiBiz.Core.GssiBizShop.List())
			{
				string key = "b|" + b.Id;
				if (!old.TryGetValue(key, out Spot s)) s = new Spot { Key = key, Biz = true, BizId = b.Id };
				s.Name = b.Name; s.Cat = b.Category; s.Price = b.Price;
				if (!s.Grounded) { s.Door = new Vector3(b.X, b.Y, b.Z); s.Heading = float.NaN; Layout(s); }
				list.Add(s);
			}
		}
		foreach (Spot s in spots) if (!list.Contains(s)) DeleteSign(s);
		spots.Clear();
		spots.AddRange(list);
	}

	private static void Layout(Spot s)
	{
		float h = float.IsNaN(s.Heading) ? 0f : s.Heading;
		double r = h * Math.PI / 180.0;
		Vector3 f = new Vector3((float)-Math.Sin(r), (float)Math.Cos(r), 0f);
		Vector3 right = new Vector3(f.Y, -f.X, 0f);
		float side = s.Cat == "arcade" ? 6f : (s.Biz ? 1.2f : 2f);
		float outw = s.Cat == "arcade" ? 2f : (s.Biz ? 0.8f : 1.5f);
		s.Circle = s.Door + right * side - f * outw;
		s.SignAt = s.Circle + right * 1.3f;
		s.SignHeading = h + 180f;
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			PlayerState st = GssiLifeScript.Instance?.StateForMenu;
			if (st == null || MapMarket.State == null) return;
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || me.IsDead) { CloseWindow(); return; }
			int now = Game.GameTime;
			if (now >= nextBuild) { nextBuild = now + 60000; Build(st); }
			if (now >= nextOwned) { nextOwned = now + 1000; RefreshOwned(st); }
			ArcadeGate_Tick(st, me);
			if (now >= nextShops) { nextShops = now + 10000; ShopBlips(); }
			bool inside = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me) != 0;
			Vector3 p = me.Position;
			int signs = 0;
			foreach (Spot s in spots) if (s.Sign != null) signs++;
			foreach (Spot s in spots)
			{
				float d = (float)Math.Sqrt((p.X - s.Door.X) * (p.X - s.Door.X) + (p.Y - s.Door.Y) * (p.Y - s.Door.Y));
				bool want = !s.Owned && s.Listed && d < Near && !inside;
				if (!want)
				{
					if (s.Sign != null && (s.Owned || d > Far || inside)) { DeleteSign(s); signs--; }
					if (window == s && s.Owned) CloseWindow();
					continue;
				}
				if (!s.Grounded && now >= s.NextResolve && d < Near) { s.NextResolve = now + 1000; Resolve(s); }
				if (!s.Grounded) continue;
				if (s.Sign == null || !s.Sign.Exists())
				{
					if (signs < MaxSigns && now >= s.NextResolve - 500) { if (CreateSign(s)) signs++; }
				}
				if (s.Biz || d > 60f) continue;

				World.DrawMarker(MarkerType.Cylinder, new Vector3(s.Circle.X, s.Circle.Y, s.Circle.Z - 0.05f), Vector3.Zero, Vector3.Zero, new Vector3(1.5f, 1.5f, 0.6f), Yellow);
				bool near = !me.IsInVehicle() && new Vector2(p.X - s.Circle.X, p.Y - s.Circle.Y).Length() <= 1.7f && Math.Abs(p.Z - s.Circle.Z) < 3f;
				if (!near) { if (window == s) CloseWindow(); continue; }
				Near_(st, s);
			}
		}
		catch (Exception ex) { GssiLog.Write("sale sign: tick " + ex.Message); }
	}

	private void RefreshOwned(PlayerState st)
	{
		bool changed = false;
		foreach (Spot s in spots)
		{
			bool owned = s.Biz ? GssiBiz.Core.GssiBizShop.IsOwned(s.BizId) : (st.Businesses.TryGetValue(s.OfferId, out BusinessState b) && b.Owned);
			s.Owned = owned;
			s.Listed = s.Biz || OwnerPicks.Listed(s.Cat, s.Loc);
			if (lastOwned.TryGetValue(s.Key, out bool was) && !was && owned) changed = true;
			lastOwned[s.Key] = owned;
		}
		if (!ownedInit) { ownedInit = spots.Count > 0; return; }
		if (changed && Game.GameTime >= nextSave)
		{
			nextSave = Game.GameTime + 3000;
			SaveAll("новая покупка");
		}
	}

	private void SaveAll(string why)
	{
		try { GssiLifeScript.Instance?.SaveNow(); } catch { }
		try { File.WriteAllText(Path.Combine(dir, "do_save.txt"), "1"); } catch { }
		GssiLog.Write("sale sign: saved (" + why + ")");
	}

	private bool CreateSign(Spot s)
	{
		if (!modelChosen)
		{
			foreach (string name in SignModels)
			{
				Model m = new Model(name);
				if (m.IsInCdImage && m.IsValid) { signModel = m; GssiLog.Write("sale sign: model " + name); break; }
			}
			modelChosen = true;
		}
		if (!signModel.IsValid) return false;
		if (!signModel.IsLoaded) { signModel.Request(); return false; }
		Prop p = World.CreateProp(signModel, s.SignAt, new Vector3(0f, 0f, s.SignHeading), false, true);
		if (p == null || !p.Exists()) return false;
		p.IsPositionFrozen = true;
		p.IsPersistent = true;
		s.Sign = p;
		GssiLog.Write("sale sign: placed " + s.Key + " (" + s.Name + ") at " + s.SignAt.X.ToString("0.0", CultureInfo.InvariantCulture) + ", " + s.SignAt.Y.ToString("0.0", CultureInfo.InvariantCulture));
		return true;
	}

	private void Resolve(Spot s)
	{
		if (Ground(s.Circle.X, s.Circle.Y, s.Door.Z, s.Water, out float gz)) { Fix(s, s.Circle.X, s.Circle.Y, gz); return; }
		if (!s.Water) return;
		for (float r = 2f; r <= 40f; r += 2f)
		{
			int steps = (int)(r * 1.5f) + 8;
			for (int i = 0; i < steps; i++)
			{
				double a = i * Math.PI * 2.0 / steps;
				float x = s.Door.X + (float)Math.Cos(a) * r, y = s.Door.Y + (float)Math.Sin(a) * r;
				if (Ground(x, y, s.Door.Z, true, out float z2)) { Fix(s, x, y, z2); return; }
			}
		}
	}

	private static void Fix(Spot s, float x, float y, float z)
	{
		Vector3 old = s.Circle;
		s.Circle = new Vector3(x, y, z);
		s.SignAt = new Vector3(s.SignAt.X + (x - old.X), s.SignAt.Y + (y - old.Y), z);
		s.Grounded = true;
	}

	private static bool Ground(float x, float y, float z, bool dry, out float gz)
	{
		gz = 0f;
		OutputArgument o = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x, y, z + 1.5f, o, false, false)) return false;
		float g = o.GetResult<float>();
		if (Math.Abs(g - z) > (dry ? 6f : 4f)) return false;
		OutputArgument w = new OutputArgument();
		if (Function.Call<bool>(Hash.GET_WATER_HEIGHT, x, y, g + 1f, w) && w.GetResult<float>() > g - 0.25f) return false;
		gz = g;
		return true;
	}

	private void Near_(PlayerState st, Spot s)
	{
		if (window != s)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ Продаётся: " + s.Name + " — " + Money(s.Price));
			if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("sale-open|" + s.Key, 800)) window = s;
			return;
		}
		Game.DisableControlThisFrame(Control.Phone);
		Game.DisableControlThisFrame(Control.Attack);
		Game.DisableControlThisFrame(Control.Aim);
		Game.DisableControlThisFrame(Control.Context);
		Game.DisableControlThisFrame(Control.FrontendPause);
		Game.DisableControlThisFrame(Control.FrontendPauseAlternate);
		long bank = st.Bank;
		string t = "ПРОДАЁТСЯ~n~" + s.Name + "~n~Цена: " + Money(s.Price) + "~n~Ваши деньги: " + Money(bank) + (bank < s.Price ? " ~r~(не хватает)~s~" : "") + "~n~Enter — купить, Backspace — отмена";
		GssiHint.Menu(t);
		if (Game.IsControlJustPressed(Control.FrontendCancel)) { CloseWindow(); return; }
		if (!Game.IsControlJustPressed(Control.FrontendAccept)) return;
		if (!ClickGuard.Allow("sale-buy|" + s.Key, 2000)) return;
		Buy(st, s);
	}

	private void Buy(PlayerState st, Spot s)
	{
		string pre = "sale sign: buy " + s.Key + " " + s.Price.ToString(CultureInfo.InvariantCulture);
		try
		{
			if (st.Bank < s.Price)
			{
				GssiLog.Write(pre + " fail: не хватает денег");
				GssiNotify.Purchase("~r~Не хватает денег:~s~ нужно " + Money(s.Price) + ", на личном счёте " + Money(st.Bank));
				return;
			}
			string msg = MapMarket.Buy(new MapMarket.Item { Category = s.Cat, Location = s.Loc, Name = s.Name, Price = s.Price, Owned = false, Pos = s.Door });
			bool ok = st.Businesses.TryGetValue(s.OfferId, out BusinessState b) && b.Owned;
			if (ok)
			{
				s.Owned = true;
				GssiLog.Write(pre + " ok");
				lastOwned[s.Key] = true;
				SaveAll("покупка у таблички");
				CloseWindow();
			}
			else
			{
				GssiLog.Write(pre + " fail: " + (msg ?? "покупка не прошла"));
				if (msg != null) GssiNotify.Purchase("~r~" + msg);
			}
		}
		catch (Exception ex) { GssiLog.Write(pre + " fail: " + ex.Message); }
	}

	private void CloseWindow() { window = null; }

	private static string Money(long v) => "$" + v.ToString("N0", CultureInfo.InvariantCulture);

	private void ArcadeGate_Tick(PlayerState st, Ped me)
	{
		if (me.IsInVehicle() || Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me) != 0) return;
		for (int i = 0; i < 6; i++)
		{
			if (st.Businesses.TryGetValue("arcade_" + i, out BusinessState b) && b.Owned) continue;
			EntranceBook.Entry en = EntranceBook.Find("arcade", i);
			if (en == null) continue;
			Vector3 door = en.Pos;
			if (me.Position.DistanceTo2D(door) > ArcadeGate || Math.Abs(me.Position.Z - door.Z) > 4f) continue;
			double r = (float.IsNaN(en.Heading) ? 0f : en.Heading) * Math.PI / 180.0;
			Vector3 dir;
			if (float.IsNaN(en.Heading))
			{
				dir = me.Position - door; dir.Z = 0f;
				if (dir.Length() < 0.1f) dir = new Vector3(0f, -1f, 0f);
				dir.Normalize();
			}
			else dir = new Vector3((float)Math.Sin(r), (float)-Math.Cos(r), 0f);
			float x = door.X + dir.X * 6.2f, y = door.Y + dir.Y * 6.2f;
			float z = door.Z;
			OutputArgument o = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x, y, door.Z + 2f, o, false, false)) z = o.GetResult<float>() + 0.05f;
			me.PositionNoOffset = new Vector3(x, y, z);
			if (Game.GameTime >= nextArcadeNote)
			{
				nextArcadeNote = Game.GameTime + 4000;
				GssiLog.Write("arcade gate: arcade " + i + " not bought - player moved out of the door zone");
				GTA.UI.Notification.PostTicker("~y~Аркада продаётся.~s~ Подойдите к табличке рядом с дверью и купите её.", false);
			}
			return;
		}
	}

	private void ShopBlips()
	{
		int shown = 0, hidden = 0, restored = 0;
		foreach (int sprite in ShopSprites)
		{
			int b = Function.Call<int>(Hash.GET_FIRST_BLIP_INFO_ID, sprite);
			while (Function.Call<bool>(Hash.DOES_BLIP_EXIST, b))
			{
				int disp = Function.Call<int>(Hash.GET_BLIP_INFO_ID_DISPLAY, b);
				if (disp == 0)
				{
					hidden++;

					Function.Call(Hash.SET_BLIP_DISPLAY, b, 2);
					restored++;
				}
				else shown++;
				b = Function.Call<int>(Hash.GET_NEXT_BLIP_INFO_ID, sprite);
			}
		}
		if (!shopsLogged && Game.GameTime > 40000)
		{
			shopsLogged = true;
			int t1 = Function.Call<int>(Hash.GET_NUMBER_OF_THREADS_RUNNING_THE_SCRIPT_WITH_THIS_HASH, Game.GenerateHash("shop_controller"));
			int t2 = Function.Call<int>(Hash.GET_NUMBER_OF_THREADS_RUNNING_THE_SCRIPT_WITH_THIS_HASH, Game.GenerateHash("blip_controller"));
			GssiLog.Write("shop blips: visible " + shown + ", were hidden " + hidden + " (restored " + restored + "); threads shop_controller=" + t1 + " blip_controller=" + t2);
		}
		else if (restored > 0) GssiLog.Write("shop blips: restored " + restored + " hidden shop blips");
	}
}
