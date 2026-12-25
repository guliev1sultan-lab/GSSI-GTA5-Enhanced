using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using Control = GTA.Control;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public static class IslandMansion
{
	public const string Key = "island_mansion.owned";
	public const long Price = 25000000L;
	public const int RepGain = 300;

	internal static readonly Vector3 Gate = new Vector3(4986.5f, -5712.5f, 20.8f);
	internal static readonly Vector3 Centre = new Vector3(5010f, -5752f, 16f);
	internal static readonly Vector3 OfficeSpot = new Vector3(5010.1f, -5753.5f, 28.4f);

	internal static readonly Vector3 SafeSpot = new Vector3(5011.31f, -5757.68f, 15.3f);
	public const string SafeKey = "island_mansion.safe";

	public static bool Owned
	{
		get
		{
			try
			{
				PlayerState s = GssiLifeScript.Instance?.StateForMenu;
				return s != null && s.Data.TryGetValue(Key, out string v) && v == "1";
			}
			catch { return false; }
		}
	}

	internal static string Buy(PlayerState st)
	{
		if (st == null) return "Мод ещё загружается";
		if (Owned) return "Особняк уже ваш";
		if (st.Bank < Price) return "Не хватает денег: нужно " + Money(Price) + ", на личном счёте " + Money(st.Bank);
		st.Bank -= Price;
		st.Data[Key] = "1";
		GssiLog.Write("island mansion: bought for " + Price.ToString(CultureInfo.InvariantCulture));
		try { Reputation.Add(RepGain, "особняк Дона на Кайо-Перико"); } catch { }
		Persist();
		GssiLog.Write("island mansion: saved");
		return null;
	}

	internal static void Persist()
	{
		try { GssiLifeScript.Instance?.SaveNow(); } catch { }
		try { File.WriteAllText(Path.Combine(Path.GetDirectoryName(typeof(IslandMansion).Assembly.Location), "GssiLife", "do_save.txt"), "1"); } catch { }
	}

	internal static long SafeBalance(PlayerState st)
	{
		try { return st != null && st.Data.TryGetValue(SafeKey, out string v) && long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out long n) && n > 0 ? n : 0; }
		catch { return 0; }
	}

	internal static long SafePut(PlayerState st, long amount)
	{
		if (st == null || amount <= 0) return 0;
		amount = Math.Min(amount, Math.Max(0L, st.Bank));
		if (amount <= 0) return 0;
		st.Bank -= amount;
		st.Data[SafeKey] = (SafeBalance(st) + amount).ToString(CultureInfo.InvariantCulture);
		GssiLog.Write("island mansion: safe put " + amount);
		Persist();
		return amount;
	}

	internal static long SafeTake(PlayerState st, long amount)
	{
		if (st == null) return 0;
		long have = SafeBalance(st);
		long want = amount <= 0 ? have : Math.Min(amount, have);
		want = Math.Min(want, Math.Max(0L, (long)int.MaxValue - Math.Max(0L, st.Bank)));
		if (want <= 0) return 0;
		st.Data[SafeKey] = (have - want).ToString(CultureInfo.InvariantCulture);
		st.Bank += want;
		GssiLog.Write("island mansion: safe take " + want);
		Persist();
		return want;
	}

	public static string BuyFromMap() => Buy(GssiLifeScript.Instance?.StateForMenu);

	internal static string Money(long v) => "$" + v.ToString("N0", CultureInfo.InvariantCulture);
}

public sealed class IslandMansionScript : Script
{
	private static readonly string[] SignModels = { "prop_forsale_lrg_01", "prop_forsale_lrg_02", "prop_forsale_sign_01", "prop_forsale_dyn_02" };

	private static readonly Vector3[] Posts =
	{
		new Vector3(5081.7f, -5754.6f, 15.8f), new Vector3(5082.9f, -5758.4f, 15.8f),
		new Vector3(5029.3f, -5733.9f, 17.8f), new Vector3(5029.8f, -5737.7f, 17.8f),
		new Vector3(5012.0f, -5788.3f, 17.8f), new Vector3(5006.2f, -5785.8f, 17.8f),
		new Vector3(4998.1f, -5752.4f, 14.8f), new Vector3(5003.9f, -5748.8f, 14.8f)
	};
	private static readonly string[] Skins = { "g_m_m_armlieut_01", "g_m_m_armboss_01", "s_m_m_highsec_01", "s_m_m_highsec_02" };
	private readonly List<Ped> guards = new List<Ped>();
	private Prop sign;
	private Vector3 circle, signAt;
	private float signHeading;
	private bool grounded, modelChosen, windowOpen, fadeBusy;
	private Model signModel;
	private int nextResolve, nextWorld, nextGuards, nextBlip, nextProbe, menuAt;
	private bool menuOpen, probed, doorLogged, gateLogged, wasOwned, safeMenu, doorsLogged, hangarDone;
	private int nextIntr, circleTries;
	private readonly HashSet<int> seenIds = new HashSet<int>();
	private readonly HashSet<string> extraDone = new HashSet<string>();
	private Blip blip;
	private RelationshipGroup mine;
	private bool mineSet;
	private Wardrobe ward;
	private readonly bool[] keyPrev = new bool[8];
	private bool cancelPrev;

	public IslandMansionScript()
	{
		Interval = 0;
		Tick += OnTick;
		Aborted += (o, e) => Cleanup();

		Vector3 outw = new Vector3(1f, 0f, 0f);
		Vector3 side = new Vector3(0f, -1f, 0f);
		circle = IslandMansion.Gate + outw * 4f;
		signAt = circle + side * 1.6f;
		signHeading = (float)(Math.Atan2(-outw.X, outw.Y) * 180.0 / Math.PI) + 180f;
	}

	private bool hidesMade, saleCancelPrev;

	private void Cleanup()
	{
		try { DeleteSign(); } catch { }

		try
		{
			if (hidesMade)
			{
				for (int i = 0; i < DoorModels.Length; i++)
					Function.Call(Hash.REMOVE_MODEL_HIDE, DoorPos[i, 0], DoorPos[i, 1], DoorPos[i, 2], 2.5f, Game.GenerateHash(DoorModels[i]), false);
				for (int i = 0; i < ExtraModels.Length; i++)
					Function.Call(Hash.REMOVE_MODEL_HIDE, ExtraPos[i, 0], ExtraPos[i, 1], ExtraPos[i, 2], ExtraPos[i, 3] + 2f, Game.GenerateHash(ExtraModels[i]), false);
			}
			if (liftHidden)
			{
				Function.Call(Hash.REMOVE_MODEL_HIDE, 5012.8f, -5746.5f, 15.48f, 5f, Game.GenerateHash("v_ilev_garageliftdoor"), false);
				Function.Call(Hash.REMOVE_MODEL_HIDE, ElevTop.X, ElevTop.Y, ElevTop.Z, 6f, Game.GenerateHash("h4_prop_office_elevator_door_01"), false);
			}
		}
		catch { }
		try { foreach (Ped p in guards) { if (p != null && p.Exists()) { Blip b = p.AttachedBlip; if (b != null && b.Exists()) b.Delete(); p.IsPersistent = false; p.Delete(); } } } catch { }
		guards.Clear();
		try { if (blip != null && blip.Exists()) blip.Delete(); } catch { }
	}

	private void DeleteSign()
	{
		try { if (sign != null && sign.Exists()) { sign.IsPersistent = false; sign.Delete(); } } catch { }
		sign = null;
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			PlayerState st = GssiLifeScript.Instance?.StateForMenu;
			if (st == null) return;
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || me.IsDead) { windowOpen = false; menuOpen = false; return; }
			int now = Game.GameTime;
			bool owned = IslandMansion.Owned;
			if (owned != wasOwned) { wasOwned = owned; GssiLog.Write("island mansion: owned=" + owned); }
			if (now >= nextBlip) { nextBlip = now + 3000; Blips(owned); }
			float d = me.Position.DistanceTo2D(IslandMansion.Gate);

			if ((IslandLink.IsOn || d < 1500f) && now >= nextWorld) { nextWorld = now + 1500; OpenWorld(me); }
			if (d < 350f && now >= nextIntr) { nextIntr = now + 4000; InteriorTick(me); }
			if (d < 260f && !windowOpen) ElevTick(me, now);
			if (!owned) { OwnedOff(); SaleTick(st, me, d, now); return; }
			DeleteSign(); windowOpen = false;
			if (d > 900f) { if (guards.Count > 0) DespawnGuards(); return; }
			if (d < 260f && now >= nextGuards) { nextGuards = now + 2500; Guards(me); }
			else if (d > 450f && guards.Count > 0) DespawnGuards();
			HomeTick(st, me, now);
		}
		catch (Exception ex) { GssiLog.Write("island mansion: tick " + ex.Message); }
	}

	private void OwnedOff()
	{
		if (guards.Count > 0) DespawnGuards();
	}

	private void Blips(bool owned)
	{
		if (!owned) { if (blip != null && blip.Exists()) blip.Delete(); blip = null; return; }
		if (blip != null && blip.Exists()) return;
		blip = BlipReg.Make(IslandMansion.Centre);
		blip.Sprite = (BlipSprite)40;
		blip.Scale = 0.9f;
		blip.IsShortRange = false;
		blip.Name = "Особняк Дона";
		OwnBlip.Style(blip);
	}

	private void SaleTick(PlayerState st, Ped me, float d, int now)
	{
		if (d > 175f || Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me) != 0) { DeleteSign(); windowOpen = false; return; }
		if (d > 150f && sign == null) return;
		if (!grounded && now >= nextResolve)
		{

			nextResolve = now + 1000;
			circleTries++;
			float[,] cand = { { 3, 0 }, { 3, 2 }, { 3, -2 }, { 5, 0 }, { 5, 2 }, { 5, -2 }, { 7, 0 }, { 10, 0 }, { -3, 0 }, { -3, 2 }, { -3, -2 }, { -5, 0 } };
			for (int i = 0; i < cand.GetLength(0) && !grounded; i++)
			{
				float cx = IslandMansion.Gate.X + cand[i, 0], cy = IslandMansion.Gate.Y + cand[i, 1];
				OutputArgument o = new OutputArgument();
				if (!Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, cx, cy, IslandMansion.Gate.Z + 3f, o, false, false)) continue;
				float g = o.GetResult<float>();
				if (g < IslandMansion.Gate.Z - 2.0f || g > IslandMansion.Gate.Z + 1.0f) continue;
				circle = new Vector3(cx, cy, g);
				float sz = g;
				OutputArgument o2 = new OutputArgument();
				Vector3 sp = new Vector3(cx, cy - 1.8f, g);
				if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, sp.X, sp.Y, g + 3f, o2, false, false)) { float g2 = o2.GetResult<float>(); if (Math.Abs(g2 - g) < 1.0f) sz = g2; }
				signAt = new Vector3(sp.X, sp.Y, sz);
				grounded = true;
				GssiLog.Write("island mansion: sale spot ground z=" + g.ToString("0.0", CultureInfo.InvariantCulture) + " at " + cx.ToString("0.0", CultureInfo.InvariantCulture) + ", " + cy.ToString("0.0", CultureInfo.InvariantCulture) + " (gate z " + IslandMansion.Gate.Z.ToString("0.0", CultureInfo.InvariantCulture) + ")");
			}
			if (!grounded && circleTries >= 10)
			{

				circle = new Vector3(IslandMansion.Gate.X + 4f, IslandMansion.Gate.Y, IslandMansion.Gate.Z - 0.15f);
				signAt = new Vector3(circle.X, circle.Y - 1.8f, circle.Z);
				grounded = true;
				GssiLog.Write("island mansion: sale spot — земля на уровне ворот не найдена за " + circleTries + " проб, ставлю на высоте площадки z=" + circle.Z.ToString("0.0", CultureInfo.InvariantCulture));
			}
		}
		if (!grounded) return;
		if (sign == null || !sign.Exists()) CreateSign();

		bool near = !me.IsInVehicle() && new Vector2(me.Position.X - circle.X, me.Position.Y - circle.Y).Length() <= 1.9f && Math.Abs(me.Position.Z - circle.Z) < 3f;
		if (!near) { windowOpen = false; return; }
		if (!windowOpen)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ Продаётся: Особняк Эль Рубио (Кайо-Перико) — " + IslandMansion.Money(IslandMansion.Price));
			if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("island-mansion-open", 800)) windowOpen = true;
			return;
		}
		Game.DisableControlThisFrame(Control.Phone);
		Game.DisableControlThisFrame(Control.Attack);
		Game.DisableControlThisFrame(Control.Aim);
		Game.DisableControlThisFrame(Control.Context);
		Game.DisableControlThisFrame(Control.FrontendPause);
		Game.DisableControlThisFrame(Control.FrontendPauseAlternate);
		long bank = st.Bank;
		GssiHint.Menu("ПРОДАЁТСЯ~n~Особняк Эль Рубио — дом Дона~n~Кайо-Перико: территория, кабинет, хранилище, охрана~n~Цена: " + IslandMansion.Money(IslandMansion.Price) + "~n~Ваши деньги: " + IslandMansion.Money(bank) + (bank < IslandMansion.Price ? " ~r~(не хватает)~s~" : "") + "~n~Enter — купить, Backspace — отмена");

		bool saleCancel = Game.IsKeyPressed(Keys.RButton);
		bool saleCancelNow = (saleCancel && !saleCancelPrev) || Game.IsControlJustPressed(Control.FrontendCancel);
		saleCancelPrev = saleCancel;
		if (saleCancelNow) { windowOpen = false; return; }
		if (!Game.IsControlJustPressed(Control.FrontendAccept) || !ClickGuard.Allow("island-mansion-buy", 2000)) return;
		string err = IslandMansion.Buy(st);
		if (err == null)
		{
			windowOpen = false;
			GssiNotify.Purchase("~g~Особняк Эль Рубио куплен!~s~ Теперь это дом Дона. Списано " + IslandMansion.Money(IslandMansion.Price));
		}
		else GssiNotify.Purchase("~r~" + err);
	}

	private void CreateSign()
	{
		if (!modelChosen)
		{
			foreach (string name in SignModels)
			{
				Model m = new Model(name);
				if (m.IsInCdImage && m.IsValid) { signModel = m; GssiLog.Write("island mansion: sign model " + name); break; }
			}
			modelChosen = true;
		}
		if (!signModel.IsValid) return;
		if (!signModel.IsLoaded) { signModel.Request(); return; }
		Prop p = World.CreateProp(signModel, signAt, new Vector3(0f, 0f, signHeading), false, true);
		if (p == null || !p.Exists()) return;
		p.IsPositionFrozen = true;
		p.IsPersistent = true;
		sign = p;
		GssiLog.Write("island mansion: sign placed at " + signAt.X.ToString("0.0", CultureInfo.InvariantCulture) + ", " + signAt.Y.ToString("0.0", CultureInfo.InvariantCulture));
	}

	private static readonly string[] DoorModels =
	{
		"H4_PROP_H4_LRGGATE_01_R", "H4_PROP_H4_LRGGATE_01_L", "H4_PROP_H4_LRGGATE_01_R", "H4_PROP_H4_LRGGATE_01_L",
		"PROP_FNCLINK_02GATE6_R", "PROP_FNCLINK_02GATE6_L", "PROP_FNCLINK_02GATE6_L", "PROP_FNCLINK_02GATE6_R",
		"H4_PROP_H4_GARAGE_DOOR_01A",
		"PROP_FNCLINK_02GATE6_R", "PROP_FNCLINK_02GATE6_L", "PROP_FNCLINK_02GATE6_R", "PROP_FNCLINK_02GATE6_L", "PROP_FNCLINK_02GATE6_L", "PROP_FNCLINK_02GATE6_R",
		"PROP_FNCLINK_02GATE6_L", "PROP_FNCLINK_02GATE6_R", "PROP_FNCLINK_02GATE6_R", "PROP_FNCLINK_02GATE6_L", "PROP_FNCLINK_02GATE6_L", "PROP_FNCLINK_02GATE6_R",
		"H4_PROP_H4_GARAGE_DOOR_01A", "PROP_FNCLINK_02GATE6_L", "PROP_FNCLINK_02GATE6_R",
		"PROP_CONTROL_RM_DOOR_01", "PROP_CONTROL_RM_DOOR_01",
		"PROP_FNCLINK_02GATE6_R", "PROP_FNCLINK_02GATE6_L",
		"H4_PROP_H4_GATE_04A"
	};
	private static readonly float[,] DoorPos =
	{
		{ 4964.22f, -4830.154f, 5.564f }, { 4958.748f, -4830.153f, 5.567f }, { 5005.271f, -4930.745f, 9.405f }, { 5002.537f, -4926.006f, 9.408f },
		{ 5133.267f, -4608.918f, 2.827f }, { 5137.141f, -4609.957f, 2.827f }, { 5066.755f, -4594.331f, 3.121f }, { 5062.986f, -4592.959f, 3.121f },
		{ 5089.299f, -4682.213f, 2.91f },
		{ 4444.229f, -4447.096f, 7.597f }, { 4442.859f, -4443.335f, 7.597f }, { 4440.252f, -4449.222f, 4.612f }, { 4436.492f, -4450.592f, 4.612f }, { 4501.271f, -4552.021f, 4.427f }, { 4505.042f, -4550.657f, 4.427f },
		{ 5191.21f, -5136.068f, 3.615f }, { 5192.086f, -5132.154f, 3.615f }, { 5330.65f, -5267.531f, 33.46f }, { 5333.221f, -5270.608f, 33.46f }, { 4920.819f, -5242.448f, 2.793f }, { 4924.108f, -5240.154f, 2.793f },
		{ 4960.956f, -5110.368f, 3.477f }, { 4998.253f, -5167.775f, 3.033f }, { 4996.526f, -5164.155f, 3.033f },
		{ 4432.843f, -4451.901f, 7.491f }, { 4436.04f, -4449.896f, 7.491f },
		{ 5272.607f, -5422.261f, 65.883f }, { 5269.323f, -5419.944f, 65.883f },
		{ 4977.377f, -5765.718f, 21.083f }
	};

	private static readonly string[] ExtraModels = { "h4_prop_h4_gate_l_01a", "h4_prop_h4_gate_02a", "h4_prop_h4_gate_02a", "h4_prop_h4_gate_02a" };
	private static readonly float[,] ExtraPos = { { 5000.268f, -5731.229f, 20.27f, 3f }, { 4998.603f, -5733.071f, 20.27f, 3f }, { 5006.064f, -5734.027f, 16f, 6f }, { 4992.511f, -5756.209f, 16f, 6f } };

	private static string DoorName(int i) => i >= DoorModels.Length - 1 ? "HEIST_ISLAND_GATE_PANTHER" : "HEIST_ISLAND_GATE_" + (i + 1).ToString("00");

	private void OpenWorld(Ped me)
	{
		try
		{

			foreach (string ipl in new[] { "h4_mansion_gate_closed", "h4_Underwater_Gate_Closed", "h4_islandairstrip_doorsclosed", "h4_island_padlock_props", "h4_BoatBlockers" })
			{
				if (!Function.Call<bool>(Hash.IS_IPL_ACTIVE, ipl)) continue;
				Function.Call(Hash.REMOVE_IPL, ipl);
				GssiLog.Write("island mansion: IPL «" + ipl + "» снят (проход открыт)");
				gateLogged = true;
			}

			if (Function.Call<bool>(Hash.IS_IPL_ACTIVE, "h4_islandairstrip") && !Function.Call<bool>(Hash.IS_IPL_ACTIVE, "h4_islandairstrip_doorsopen"))
				Function.Call(Hash.REQUEST_IPL, "h4_islandairstrip_doorsopen");
		}
		catch (Exception ex) { GssiLog.Write("island mansion: gate ipl " + ex.Message); }
		try { KeepInteriors(me); }
		catch (Exception ex) { GssiLog.Write("island mansion: keep interiors " + ex.Message); }
		try { HideLiftDoors(); }
		catch (Exception ex) { GssiLog.Write("island mansion: lift doors " + ex.Message); }
		try { SweepGates(me); }
		catch (Exception ex) { GssiLog.Write("island mansion: sweep " + ex.Message); }
		try { OpenDoors(me); }
		catch (Exception ex) { if (!doorLogged) { doorLogged = true; GssiLog.Write("island mansion: door " + ex.Message); } }
		try { HangarSet(me); }
		catch (Exception ex) { hangarDone = true; GssiLog.Write("island mansion: hangar " + ex.Message); }
	}

	private static readonly string[] GateModelNames =
	{
		"h4_prop_h4_gate_l_01a", "h4_prop_h4_gate_r_01a", "h4_prop_h4_gate_02a", "h4_prop_h4_gate_03a", "h4_prop_h4_gate_04a", "h4_prop_h4_gate_05a",
		"h4_prop_h4_gate_l_03a", "h4_prop_h4_gate_r_03a", "h4_prop_h4_lrggate_01_l", "h4_prop_h4_lrggate_01_r", "h4_prop_h4_lrggate_01_pst",
		"h4_prop_h4_garage_door_01a", "prop_fnclink_02gate6_l", "prop_fnclink_02gate6_r", "prop_control_rm_door_01",
		"h4_prop_h4_door_01a", "h4_prop_h4_door_03a", "h4_prop_office_elevator_door_01", "h4_prop_h4_elecbox_01a", "h4_prop_h4_chain_lock_01a",
		"h4_prop_h4_gate_l_02a", "h4_prop_h4_gate_r_02a", "h4_prop_h4_mansion_gate_l", "h4_prop_h4_mansion_gate_r"
	};
	private static HashSet<int> gateHashes;
	private readonly HashSet<int> sweptModels = new HashSet<int>();
	private int sweepAt;
	private readonly HashSet<int> nearLogged = new HashSet<int>();

	private void SweepGates(Ped me)
	{
		if (Game.GameTime < sweepAt) return;
		sweepAt = Game.GameTime + 1500;
		if (gateHashes == null)
		{
			gateHashes = new HashSet<int>();
			foreach (string n in GateModelNames) gateHashes.Add(Game.GenerateHash(n));
			foreach (string n in DoorModels) gateHashes.Add(Game.GenerateHash(n));
			foreach (string n in ExtraModels) gateHashes.Add(Game.GenerateHash(n));
		}

		if (!hidesMade)
		{
			hidesMade = true;
			for (int i = 0; i < DoorModels.Length; i++)
				Function.Call(Hash.CREATE_MODEL_HIDE, DoorPos[i, 0], DoorPos[i, 1], DoorPos[i, 2], 2.5f, Game.GenerateHash(DoorModels[i]), true);
			for (int i = 0; i < ExtraModels.Length; i++)
				Function.Call(Hash.CREATE_MODEL_HIDE, ExtraPos[i, 0], ExtraPos[i, 1], ExtraPos[i, 2], ExtraPos[i, 3] + 2f, Game.GenerateHash(ExtraModels[i]), true);
		}
		Vector3 pos = me.Position;
		foreach (Prop pr in World.GetNearbyProps(pos, 150f))
		{
			if (pr == null || !pr.Exists()) continue;
			int h = pr.Model.Hash;
			if (!gateHashes.Contains(h))
			{

				if (nearLogged.Count < 80 && pr.Position.DistanceTo(pos) < 7f && pos.DistanceTo2D(IslandMansion.Centre) < 160f && nearLogged.Add(h))
					GssiLog.Write("island mansion: рядом объект модель " + h + " (0x" + ((uint)h).ToString("X8") + ") в " + pr.Position.X.ToString("0.0", CultureInfo.InvariantCulture) + ", " + pr.Position.Y.ToString("0.0", CultureInfo.InvariantCulture) + ", " + pr.Position.Z.ToString("0.0", CultureInfo.InvariantCulture));
				continue;
			}
			Function.Call(Hash.SET_ENTITY_COLLISION, pr.Handle, false, false);
			Function.Call(Hash.SET_ENTITY_VISIBLE, pr.Handle, false, false);
			if (sweptModels.Add(h))
			{
				Vector3 c = pr.Position;
				GssiLog.Write("island mansion: створка убрана (модель " + h + ") в " + c.X.ToString("0.0", CultureInfo.InvariantCulture) + ", " + c.Y.ToString("0.0", CultureInfo.InvariantCulture) + ", " + c.Z.ToString("0.0", CultureInfo.InvariantCulture));
			}
		}
	}

	private void OpenDoors(Ped me)
	{
		int registered = 0, open = 0, total = DoorModels.Length;
		for (int i = 0; i < DoorModels.Length; i++)
		{
			int hash = Game.GenerateHash(DoorName(i));
			if (!Function.Call<bool>(Hash.IS_DOOR_REGISTERED_WITH_SYSTEM, hash))
				Function.Call(Hash.ADD_DOOR_TO_SYSTEM, hash, Game.GenerateHash(DoorModels[i]), DoorPos[i, 0], DoorPos[i, 1], DoorPos[i, 2], true, false, false, false);
			if (!Function.Call<bool>(Hash.IS_DOOR_REGISTERED_WITH_SYSTEM, hash)) continue;
			registered++;
			if (Function.Call<int>(Hash.DOOR_SYSTEM_GET_DOOR_STATE, hash) != 5)
			{
				Function.Call(Hash.DOOR_SYSTEM_SET_DOOR_STATE, hash, 5, false, false);
				Function.Call(Hash.DOOR_SYSTEM_SET_OPEN_RATIO, hash, 1f, false, false);
			}
			if (Function.Call<int>(Hash.DOOR_SYSTEM_GET_DOOR_STATE, hash) == 5) open++;
		}

		for (int i = 0; i < ExtraModels.Length; i++)
		{
			Vector3 at = new Vector3(ExtraPos[i, 0], ExtraPos[i, 1], ExtraPos[i, 2]);
			if (me.Position.DistanceTo(at) > 160f) continue;
			string name = "GSSI_ISLAND_INNER_GATE_" + i;
			int hash = Game.GenerateHash(name);
			total++;
			if (!Function.Call<bool>(Hash.IS_DOOR_REGISTERED_WITH_SYSTEM, hash))
			{
				int model = Game.GenerateHash(ExtraModels[i]);
				int obj = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, at.X, at.Y, at.Z, ExtraPos[i, 3], model, false, false, false);
				if (obj == 0) continue;
				Vector3 p = Function.Call<Vector3>(Hash.GET_ENTITY_COORDS, obj, true);
				Function.Call(Hash.ADD_DOOR_TO_SYSTEM, hash, model, p.X, p.Y, p.Z, true, false, false, false);
				if (extraDone.Add(name)) GssiLog.Write("island mansion: внутренние ворота " + ExtraModels[i] + " найдены в " + p.X.ToString("0.0", CultureInfo.InvariantCulture) + ", " + p.Y.ToString("0.0", CultureInfo.InvariantCulture) + ", " + p.Z.ToString("0.0", CultureInfo.InvariantCulture));
			}
			if (!Function.Call<bool>(Hash.IS_DOOR_REGISTERED_WITH_SYSTEM, hash)) continue;
			registered++;
			if (Function.Call<int>(Hash.DOOR_SYSTEM_GET_DOOR_STATE, hash) != 5)
			{
				Function.Call(Hash.DOOR_SYSTEM_SET_DOOR_STATE, hash, 5, false, false);
				Function.Call(Hash.DOOR_SYSTEM_SET_OPEN_RATIO, hash, 1f, false, false);
			}
			if (Function.Call<int>(Hash.DOOR_SYSTEM_GET_DOOR_STATE, hash) == 5) open++;
		}
		if (!doorsLogged && registered > 0)
		{
			doorsLogged = true;
			GssiLog.Write("island mansion: ворота острова открыты через дверную систему: " + open + " из " + registered + " зарегистрированных (в списке " + total + ")");
		}
	}

	private static readonly Vector3 HangarAt = new Vector3(4439.823f, -4461.717f, 4.7f);
	private readonly HashSet<int> keptLogged = new HashSet<int>();
	private bool hangarFresh;
	private int hangarNext;
	private int hangarOff, hangarOffLog, hangarRefresh;

	private void KeepInteriors(Ped me)
	{
		Vector3 pos = me.Position;
		var ids = new List<int>();
		if (pos.DistanceTo(HangarAt) >= 350f) IslandLink.ReleaseHopper("далеко от ангара");
		if (pos.DistanceTo(HangarAt) < 350f)
		{
			int h = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS_WITH_TYPE, HangarAt.X, HangarAt.Y, HangarAt.Z, "h4_airstrip_hanger");
			if (h == 0) h = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, HangarAt.X, HangarAt.Y, HangarAt.Z);
			if (h != 0)
			{
				ids.Add(h);

				float hd = pos.DistanceTo(HangarAt);

				if (hd < 250f && Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, h))
				{
					Function.Call(Hash.DISABLE_INTERIOR, h, false);
					hangarOff++;
					bool still = Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, h);
					if (still) IslandLink.UseHopper("ангар не включается");
					if (Game.GameTime > hangarOffLog) { hangarOffLog = Game.GameTime + 15000; GssiLog.Write("island mansion: ангар был выключен, включаю (раз: " + hangarOff + "), сразу после включения выключен=" + still); }
				}
				if (hd < 250f) IslandLink.UseHopper("подход к ангару");
				if (hd > 300f) { hangarFresh = false; hangarRefresh = 0; IslandLink.ReleaseHopper("игрок отошёл от ангара"); }
				else if (hd < 160f && hangarRefresh < 2 && (!hangarFresh || (Game.GameTime > hangarNext && !Function.Call<bool>(Hash.IS_INTERIOR_READY, h))))
				{

					bool dis = Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, h), cap = Function.Call<bool>(Hash.IS_INTERIOR_CAPPED, h), rdy = Function.Call<bool>(Hash.IS_INTERIOR_READY, h);
					bool ipl = Function.Call<bool>(Hash.IS_IPL_ACTIVE, "h4_islandairstrip_hangar_props");
					if (dis) Function.Call(Hash.DISABLE_INTERIOR, h, false);
					if (cap) Function.Call(Hash.CAP_INTERIOR, h, false);
					if (!ipl) Function.Call(Hash.REQUEST_IPL, "h4_islandairstrip_hangar_props");
					Function.Call(Hash.PIN_INTERIOR_IN_MEMORY, h);
					Function.Call(Hash.REFRESH_INTERIOR, h);
					hangarFresh = true;
					hangarRefresh++;
					hangarNext = Game.GameTime + 20000;
					GssiLog.Write("island mansion: ангар id=" + h + " перезагружен: выключен=" + dis + " закрыт=" + cap + " готов=" + rdy + " IPL пропов=" + ipl + ", до него " + hd.ToString("0") + " м");
				}
			}
		}
		if (pos.DistanceTo2D(IslandMansion.Centre) < 300f)
			foreach (Vector3 p in IntrPoints)
			{
				int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, p.X, p.Y, p.Z);
				if (id != 0 && !ids.Contains(id)) ids.Add(id);
			}
		int cur = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle);
		if (cur != 0 && IslandLink.IsOn && !ids.Contains(cur)) ids.Add(cur);
		foreach (int id in ids)
		{
			if (Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, id)) Function.Call(Hash.DISABLE_INTERIOR, id, false);
			if (Function.Call<bool>(Hash.IS_INTERIOR_CAPPED, id)) Function.Call(Hash.CAP_INTERIOR, id, false);
			if (!Function.Call<bool>(Hash.IS_INTERIOR_READY, id))
			{
				Function.Call(Hash.PIN_INTERIOR_IN_MEMORY, id);
				if (keptLogged.Add(id)) GssiLog.Write("island mansion: помещение id=" + id + " загружается заново (было снято)");
			}
		}
	}

	internal static readonly Vector3 ElevTop = new Vector3(5012.59f, -5748.679f, 28.4f);
	internal static readonly Vector3 ElevBottom = new Vector3(5013.455f, -5744.874f, 15.48f);
	private int elevBusyAt;
	private bool liftHidden;

	private void ElevTick(Ped me, int now)
	{
		if (me.IsInVehicle() || menuOpen || fadeBusy || now < elevBusyAt) return;
		bool top = new Vector2(me.Position.X - ElevTop.X, me.Position.Y - ElevTop.Y).Length() <= 1.8f && Math.Abs(me.Position.Z - ElevTop.Z) < 2.5f;
		bool bot = new Vector2(me.Position.X - ElevBottom.X, me.Position.Y - ElevBottom.Y).Length() <= 1.8f && Math.Abs(me.Position.Z - ElevBottom.Z) < 2.5f;
		if (!top && !bot) return;
		GssiHint.Frame(top ? "~INPUT_CONTEXT~ Лифт: спуститься в подвал-хранилище" : "~INPUT_CONTEXT~ Лифт: подняться в кабинет");
		if (!Game.IsControlJustPressed(Control.Context) || !ClickGuard.Allow("island-elevator", 1500)) return;
		elevBusyAt = now + 2500;
		Vector3 to = top ? ElevBottom : ElevTop;

		bool ok = BusinessKit.MoveSafe(me, to, top ? 330f : 150f);
		GssiLog.Write("island mansion: лифт " + (top ? "вниз" : "вверх") + (ok ? " — ок" : " — НЕ удалось (помещение не готово), игрок остался на месте"));
		if (!ok) GTA.UI.Notification.PostTicker("~r~Лифт:~s~ подвал ещё не прогрузился, попробуйте через пару секунд", false);
	}

	private void HideLiftDoors()
	{
		if (!liftHidden)
		{
			liftHidden = true;
			Function.Call(Hash.CREATE_MODEL_HIDE, 5012.8f, -5746.5f, 15.48f, 5f, Game.GenerateHash("v_ilev_garageliftdoor"), true);
			Function.Call(Hash.CREATE_MODEL_HIDE, ElevTop.X, ElevTop.Y, ElevTop.Z, 6f, Game.GenerateHash("h4_prop_office_elevator_door_01"), true);
		}
		foreach (string n in new[] { "v_ilev_garageliftdoor", "h4_prop_office_elevator_door_01" })
		{
			int model = Game.GenerateHash(n);
			Vector3 at = n[0] == 'v' ? new Vector3(5012.801f, -5746.535f, 15.48f) : ElevTop;
			int obj = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, at.X, at.Y, at.Z, 6f, model, false, false, false);
			if (obj == 0) continue;
			Function.Call(Hash.SET_ENTITY_COLLISION, obj, false, false);
			Function.Call(Hash.SET_ENTITY_VISIBLE, obj, false, false);
		}
	}

	private void HangarSet(Ped me)
	{
		if (hangarDone) return;
		Vector3 hang = new Vector3(4439.823f, -4461.717f, 4.7f);
		if (me.Position.DistanceTo(hang) > 400f) return;
		hangarDone = true;
		int itr = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS_WITH_TYPE, hang.X, hang.Y, hang.Z, "h4_airstrip_hanger");
		if (itr == 0) { GssiLog.Write("island mansion: ангар h4_airstrip_hanger — интерьер не найден (двери открыты через ворота 25/26, 09, 22)"); return; }
		BusinessKit.EnableOnce(itr, hang);
		if (Function.Call<bool>(Hash.IS_INTERIOR_ENTITY_SET_ACTIVE, itr, "island_hanger_padlock_props"))
		{
			Function.Call(Hash.DEACTIVATE_INTERIOR_ENTITY_SET, itr, "island_hanger_padlock_props");
			Function.Call(Hash.REFRESH_INTERIOR, itr);
			GssiLog.Write("island mansion: ангар — набор «висячие замки» выключен, id=" + itr);
		}
		else GssiLog.Write("island mansion: ангар id=" + itr + " без замков (набор island_hanger_padlock_props выключен)");
	}

	private static readonly Vector3[] IntrPoints =
	{
		new Vector3(5006.3f, -5756.8f, 16.85f),
		new Vector3(5011.31f, -5757.68f, 15.3f),
		new Vector3(5027.1f, -5736.0f, 17.0f),
		new Vector3(5010.0f, -5787.0f, 18.5f),
		new Vector3(5010.5f, -5749.8f, 29.76f),
		new Vector3(5013.455f, -5744.874f, 15.0f),
		new Vector3(5006.3f, -5756.8f, 15.2f),
		new Vector3(5012.59f, -5748.68f, 28.4f),
		new Vector3(5013.455f, -5744.874f, 15.48f)
	};
	private static readonly string[] IntrNames = { "кабинет", "сейф/хранилище", "главный дом", "склады lockup", "верхний этаж", "подвал у лифта", "подвал: витрина", "лифт: верх", "лифт: низ" };

	private void InteriorTick(Ped me)
	{
		for (int i = 0; i < IntrPoints.Length; i++)
		{
			Vector3 p = IntrPoints[i];
			float dist = me.Position.DistanceTo(p);
			if (dist > 170f) continue;
			if (dist < 70f) Function.Call(Hash.REQUEST_COLLISION_AT_COORD, p.X, p.Y, p.Z);
			int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, p.X, p.Y, p.Z);
			if (id == 0) continue;
			BusinessKit.EnableOnce(id, p);
			if (seenIds.Add(id))
				GssiLog.Write("island mansion: интерьер " + IntrNames[i] + " id=" + id + " готов=" + Function.Call<bool>(Hash.IS_INTERIOR_READY, id) + " (точка " + p.X.ToString("0.0", CultureInfo.InvariantCulture) + ", " + p.Y.ToString("0.0", CultureInfo.InvariantCulture) + ", " + p.Z.ToString("0.0", CultureInfo.InvariantCulture) + ")");
		}
	}

	private void Guards(Ped me)
	{
		if (!mineSet)
		{
			mineSet = true;
			mine = World.AddRelationshipGroup("GSSI_MANSION");
			try
			{
				mine.SetRelationshipBetweenGroups(Game.Player.Character.RelationshipGroup, Relationship.Companion, true);
			}
			catch (Exception ex) { GssiLog.Write("island mansion: group " + ex.Message); }
		}
		guards.RemoveAll(p => p == null || !p.Exists() || p.IsDead);
		if (guards.Count >= Posts.Length) return;
		for (int i = 0; i < Posts.Length; i++)
		{
			bool taken = false;
			foreach (Ped g in guards) if (g.Position.DistanceTo(Posts[i]) < 8f) { taken = true; break; }
			if (taken) continue;
			if (me.Position.DistanceTo(Posts[i]) < 25f) continue;
			Model m = new Model(Skins[i % Skins.Length]);
			if (!m.IsInCdImage || !m.IsValid) continue;
			if (!m.IsLoaded) { m.Request(); return; }
			Vector3 p = Posts[i];
			OutputArgument o = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, p.X, p.Y, p.Z + 3f, o, false, false)) p.Z = o.GetResult<float>();
			Ped ped = World.CreatePed(m, p);
			if (ped == null || !ped.Exists()) continue;
			ped.Heading = (float)(Math.Atan2(IslandMansion.Centre.Y - p.Y, IslandMansion.Centre.X - p.X) * 180.0 / Math.PI) - 90f;
			ped.IsPersistent = true;
			ped.RelationshipGroup = mine;
			ped.Weapons.Give(WeaponHash.CombatPistol, 200, true, true);
			ped.Weapons.Give(WeaponHash.MicroSMG, 300, false, true);
			ped.Accuracy = 55;
			Function.Call(Hash.SET_PED_COMBAT_ABILITY, ped.Handle, 2);
			Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped.Handle, 0, false);
			Function.Call(Hash.SET_PED_CAN_RAGDOLL, ped.Handle, true);
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, ped.Handle, "WORLD_HUMAN_GUARD_STAND", 0, true);
			Blip b = ped.AddBlip();
			b.Sprite = BlipSprite.Standard;
			b.Scale = 0.55f;
			b.IsShortRange = true;
			b.Name = "Охрана особняка";
			OwnBlip.People(b);
			guards.Add(ped);
			GssiLog.Write("island mansion: guard " + i + " " + Skins[i % Skins.Length]);
			return;
		}
	}

	private void DespawnGuards()
	{
		foreach (Ped p in guards)
		{
			try { if (p != null && p.Exists()) { Blip b = p.AttachedBlip; if (b != null && b.Exists()) b.Delete(); p.IsPersistent = false; p.Delete(); } } catch { }
		}
		guards.Clear();
		GssiLog.Write("island mansion: охрана убрана (далеко)");
	}

	private void HomeTick(PlayerState st, Ped me, int now)
	{
		if (me.IsInVehicle()) { menuOpen = false; return; }
		if (!probed && me.Position.DistanceTo(IslandMansion.OfficeSpot) < 30f && now >= nextProbe)
		{
			nextProbe = now + 3000;
			int itr = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, IslandMansion.OfficeSpot.X, IslandMansion.OfficeSpot.Y, IslandMansion.OfficeSpot.Z);
			probed = true;
			GssiLog.Write("island mansion: интерьер у кабинета id=" + itr + " (игрок в интерьере: " + (Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle) != 0) + ")");
		}
		if (fadeBusy || (ward != null && ward.Visible)) return;
		float dist = me.Position.DistanceTo(IslandMansion.OfficeSpot);
		float safeDist = new Vector2(me.Position.X - IslandMansion.SafeSpot.X, me.Position.Y - IslandMansion.SafeSpot.Y).Length();
		bool nearSafe = safeDist <= 2.0f && Math.Abs(me.Position.Z - IslandMansion.SafeSpot.Z) < 3.0f;
		if (menuOpen)
		{
			if (safeMenu ? !nearSafe : dist > 3f) { menuOpen = false; return; }
			if (now - menuAt > 60000) { menuOpen = false; return; }
			Game.DisableControlThisFrame(Control.FrontendPause);
			Game.DisableControlThisFrame(Control.FrontendPauseAlternate);
			bool cancel = Game.IsKeyPressed(Keys.RButton) || Game.IsKeyPressed(Keys.Back);
			if (cancel && !cancelPrev) { cancelPrev = cancel; menuOpen = false; return; }
			cancelPrev = cancel;
			if (safeMenu) { SafeMenu(st, me); return; }
			GssiHint.Menu("КАБИНЕТ ДОНА~n~1 — Лечь спать (8 часов, здоровье, сохранение)~n~2 — Гардероб~n~~c~ПКМ / Backspace — закрыть");
			if (Edge(Keys.D1, Keys.NumPad1, 0)) { menuOpen = false; Sleep(me); return; }
			if (Edge(Keys.D2, Keys.NumPad2, 1))
			{
				menuOpen = false;
				if (ward == null) ward = new Wardrobe(InteriorProps.pool);
				ward.Open(st, () => { try { GssiLifeScript.Instance?.SaveNow(); } catch { } });
			}
			return;
		}

		bool atPrize = new Vector2(me.Position.X - 5006.3f, me.Position.Y - -5756.835f).Length() < 1.9f && Math.Abs(me.Position.Z - 15.45f) < 1.6f;
		if (dist <= 1.9f && Math.Abs(me.Position.Z - IslandMansion.OfficeSpot.Z) < 2.5f && !atPrize && !nearSafe)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ Кабинет Дона: сон, гардероб");
			if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("island-mansion-home", 700)) { menuOpen = true; safeMenu = false; menuAt = now; cancelPrev = true; }
		}
		else if (nearSafe)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ Сейф Дона: деньги, патроны (в сейфе " + IslandMansion.Money(IslandMansion.SafeBalance(st)) + ")");
			if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow("island-mansion-safe", 700)) { menuOpen = true; safeMenu = true; menuAt = now; cancelPrev = true; for (int i = 0; i < keyPrev.Length; i++) keyPrev[i] = true; }
		}
	}

	private void SafeMenu(PlayerState st, Ped me)
	{
		long inSafe = IslandMansion.SafeBalance(st);
		GssiHint.Menu("СЕЙФ ДОНА~n~В сейфе: " + IslandMansion.Money(inSafe) + "   Ваши деньги: " + IslandMansion.Money(st.Bank)
			+ "~n~1 — положить $100 000~n~2 — положить $1 000 000~n~3 — положить $10 000 000"
			+ "~n~4 — взять $100 000~n~5 — взять $1 000 000~n~6 — взять всё~n~7 — пополнить патроны и броню~n~~c~ПКМ / Backspace — закрыть");
		long[] amounts = { 100000L, 1000000L, 10000000L };
		for (int i = 0; i < 7; i++)
		{
			if (!Edge((Keys)((int)Keys.D1 + i), (Keys)((int)Keys.NumPad1 + i), i)) continue;
			if (!ClickGuard.Allow("island-safe-" + i, 500)) return;
			if (i < 3)
			{
				long moved = IslandMansion.SafePut(st, amounts[i]);
				if (moved > 0) GssiNotify.Purchase("~g~Сейф Дона:~s~ положили " + IslandMansion.Money(moved));
				else GssiNotify.Purchase("~r~Нет денег на личном счёте");
			}
			else if (i < 6)
			{
				long moved = IslandMansion.SafeTake(st, i == 3 ? 100000L : i == 4 ? 1000000L : 0L);
				if (moved > 0) GssiNotify.Purchase("~g~Сейф Дона:~s~ взяли " + IslandMansion.Money(moved));
				else GssiNotify.Purchase("~r~В сейфе нет столько денег");
			}
			else
			{
				int n = 0;
				foreach (WeaponHash h in Enum.GetValues(typeof(WeaponHash)))
				{
					if (h == WeaponHash.Unarmed || !me.Weapons.HasWeapon(h)) continue;
					Weapon w = me.Weapons[h];
					if (w.MaxAmmo > 0 && w.Ammo < w.MaxAmmo) { w.Ammo = w.MaxAmmo; n++; }
				}
				me.Armor = 100;
				GTA.UI.Notification.PostTicker("~g~Сейф Дона:~s~ патроны пополнены" + (n > 0 ? " (" + n + ")" : "") + ", броня полная", false);
			}
			return;
		}
	}

	private bool Edge(Keys a, Keys b, int i)
	{
		bool down = Game.IsKeyPressed(a) || Game.IsKeyPressed(b);
		bool fresh = down && !keyPrev[i];
		keyPrev[i] = down;
		return fresh;
	}

	private void Sleep(Ped me)
	{
		fadeBusy = true;
		try
		{
			Game.Player.CanControlCharacter = false;
			Function.Call(Hash.DO_SCREEN_FADE_OUT, 800);
			int t = Game.GameTime;
			while (!Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT) && Game.GameTime - t < 3000) Script.Wait(50);
			PropActions.SleepCore(me);
			Script.Wait(1500);
			Function.Call(Hash.DO_SCREEN_FADE_IN, 800);
			t = Game.GameTime;
			while (!Function.Call<bool>(Hash.IS_SCREEN_FADED_IN) && Game.GameTime - t < 3000) Script.Wait(50);
			GTA.UI.Notification.PostTicker("~g~Особняк Дона:~s~ выспались, прошло 8 часов, мод сохранён", false);
			GssiLog.Write("island mansion: sleep");
		}
		finally
		{
			Game.Player.CanControlCharacter = true;
			fadeBusy = false;
		}
	}
}
