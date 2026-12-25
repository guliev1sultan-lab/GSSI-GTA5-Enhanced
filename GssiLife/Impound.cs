using System;
using System.Collections.Generic;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal static class Impound
{
	internal static readonly Vector3 Gate = new Vector3(409.2f, -1623.1f, 29.29f);
	internal const int Fee = 1500;
	internal const float FarDist = 200f;
	internal const int FarMs = 90000;
	internal const int MaxLot = 30;
	internal static readonly HashSet<string> Special = new HashSet<string>
	{
		"terbyte", "hauler2", "phantom3", "trailerlarge", "trailersmall2", "avenger", "avenger2", "kosatka", "brickade", "brickade2",
		"speedo4", "mule4", "pounder2", "boxville4", "boxville5", "boxville6", "youga3", "youga4", "rcbandito", "minitank",
		"oppressor2", "deluxo", "stromberg", "vigilante", "ruiner2", "scramjet", "toreador", "technical", "technical2", "technical3",
		"insurgent", "insurgent2", "insurgent3", "halftrack", "apc", "dune3", "dune4", "dune5", "phantom2", "wastelander", "ramptruck",
		"voltic2", "blazer5", "boxville3", "caddy", "caddy2", "caddy3", "forklift", "tractor", "mower", "airtug", "taxi"
	};
}

public class ImpoundScript : Script
{
	private sealed class Track { public Vehicle V; public string Snap, Label, Plate; public int FarSince, SnapAt; public float LastDist; }

	private readonly List<Track> tracked = new List<Track>();
	private readonly List<string[]> lot = new List<string[]>();
	private Blip blip;
	private int nextAt, pick, errAt, outSavedAt;
	private bool eDown, lDown, rDown, started, outDirty;
	private int skipNoted, purgeGiveUp;
	private readonly List<string> purgeLater = new List<string>();

	public ImpoundScript()
	{
		Inst = this;
		Tick += OnTick;
		Aborted += (s, e) => { if (Inst == this) Inst = null; SaveOut(); try { if (blip != null && blip.Exists()) blip.Delete(); } catch { } };
		Interval = 0;
	}

	internal static ImpoundScript Inst;

	internal static int LotFree => Inst == null || !Inst.started ? -1 : Math.Max(0, Impound.MaxLot - Inst.lot.Count);

	internal static bool Deposit(List<string[]> cars)
	{
		ImpoundScript s = Inst;
		if (s == null || !s.started || cars == null) return false;
		if (Impound.MaxLot - s.lot.Count < cars.Count) return false;
		foreach (string[] c in cars) s.AddToLot(c[0], (c[1] ?? "Машина").Replace("\t", " "), false);
		s.SaveLot();
		GssiLog.Write("impound: из проданного гаража принято машин " + cars.Count + ", на площадке " + s.lot.Count);
		return true;
	}

	internal sealed class Info { internal Vehicle V; internal string Snap, Label, Plate; }

	internal static List<Info> TrackedList()
	{
		var res = new List<Info>();
		ImpoundScript s = Inst;
		if (s == null || !s.started) return res;
		foreach (Track t in s.tracked)
			if (t.V != null && t.V.Exists() && !t.V.IsDead) res.Add(new Info { V = t.V, Snap = t.Snap, Label = t.Label, Plate = t.Plate });
		return res;
	}

	internal static bool Adopt(Vehicle v, string label)
	{
		ImpoundScript s = Inst;
		if (s == null || !s.started || v == null || !v.Exists()) return false;
		if (s.tracked.Exists(t => t.V != null && t.V.Handle == v.Handle)) return true;
		string snap;
		try { snap = VehicleSnapshot.Capture(v).Serialize(); } catch { return false; }
		v.IsPersistent = true;
		s.tracked.Add(new Track { V = v, Snap = snap, Label = (string.IsNullOrEmpty(label) ? "Машина" : label).Replace("\t", " "), Plate = PlateOf(v), SnapAt = Game.GameTime });
		s.outDirty = true;
		s.SaveOut();
		return true;
	}

	internal static void Release(Vehicle v)
	{
		ImpoundScript s = Inst;
		if (s == null || v == null) return;
		int h = v.Handle;
		if (s.tracked.RemoveAll(t => t.V != null && t.V.Handle == h) > 0) { s.outDirty = true; s.SaveOut(); }
	}

	internal static List<string[]> LotCopy()
	{
		var res = new List<string[]>();
		ImpoundScript s = Inst;
		if (s == null || !s.started) return res;
		foreach (string[] c in s.lot) res.Add(new[] { c[0], c[1] });
		return res;
	}

	internal static bool TakeFromLot(string snap)
	{
		ImpoundScript s = Inst;
		if (s == null || !s.started) return false;
		int i = s.lot.FindIndex(c => c[0] == snap);
		if (i < 0) return false;
		s.lot.RemoveAt(i);
		if (s.pick >= s.lot.Count) s.pick = 0;
		s.SaveLot();
		return true;
	}

	internal static void PutBack(string snap, string label)
	{
		ImpoundScript s = Inst;
		if (s == null || !s.started) return;
		s.AddToLot(snap, label, false);
		s.SaveLot();
	}

	private static string F(string name) => GssiLog.Dir == null ? null : Path.Combine(GssiLog.Dir, name);

	private static void WriteSafe(string name, List<string> lines)
	{
		string f = F(name);
		if (f == null) return;
		try
		{
			string tmp = f + ".tmp";
			File.WriteAllLines(tmp, lines.ToArray());
			if (File.Exists(f)) File.Copy(f, f + ".bak", true);
			File.Copy(tmp, f, true);
			File.Delete(tmp);
		}
		catch (Exception ex) { GssiLog.Write("impound: не записан " + name + " — " + ex.Message); }
	}

	private static List<string[]> ReadList(string name)
	{
		var res = new List<string[]>();
		try
		{
			string f = F(name);
			if (f == null) return res;
			if (!File.Exists(f) && File.Exists(f + ".bak")) f = f + ".bak";
			if (!File.Exists(f)) return res;
			foreach (string line in File.ReadAllLines(f))
			{
				int i = line.LastIndexOf('\t');
				if (i <= 0) continue;
				res.Add(new[] { line.Substring(0, i), line.Substring(i + 1) });
			}
		}
		catch (Exception ex) { GssiLog.Write("impound: не прочитан " + name + " — " + ex.Message); }
		return res;
	}

	private void SaveLot()
	{
		var lines = new List<string>();
		foreach (string[] c in lot) lines.Add(c[0] + "\t" + c[1]);
		WriteSafe("impound.txt", lines);
	}

	private void SaveOut()
	{
		var lines = new List<string>();
		foreach (Track t in tracked) if (t.Snap != null) lines.Add(t.Snap + "\t" + t.Label);
		WriteSafe("impound-out.txt", lines);
		outDirty = false;
	}

	private static string PlateOf(Vehicle v)
	{
		try { return (Function.Call<string>(Hash.GET_VEHICLE_NUMBER_PLATE_TEXT, v.Handle) ?? "").Trim().ToUpperInvariant(); } catch { return ""; }
	}

	private void Start(Ped me)
	{
		started = true;
		lot.AddRange(ReadList("impound.txt"));

		Vehicle cur = me.IsInVehicle() ? me.CurrentVehicle : null;
		string curPlate = cur != null && cur.Exists() ? PlateOf(cur) : null;
		int moved = 0;
		foreach (string[] c in ReadList("impound-out.txt"))
		{
			VehicleSnapshot sn = null;
			try { sn = VehicleSnapshot.Deserialize(c[0]); } catch { }
			if (sn == null) continue;
			string plate = (sn.Plate ?? "").Trim().ToUpperInvariant();
			if (cur != null && curPlate == plate && cur.Model.Hash == sn.ModelHash)
			{
				cur.IsPersistent = true;
				tracked.Add(new Track { V = cur, Snap = c[0], Label = c[1], Plate = plate });
				continue;
			}

			foreach (Vehicle v in World.GetAllVehicles())
			{
				if (v != null && v.Exists() && v.Model.Hash == sn.ModelHash && PlateOf(v) == plate && Function.Call<bool>(Hash.IS_VEHICLE_SEAT_FREE, v.Handle, -1, false)
					&& Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, v.Handle) == 0) { v.IsPersistent = true; v.Delete(); }
			}
			AddToLot(c[0], c[1], false);
			moved++;
		}
		SaveOut();
		if (moved > 0) SaveLot();
		GssiLog.Write("impound: включено, на штрафплощадке " + lot.Count + ", под присмотром " + tracked.Count + (moved > 0 ? ", перенесено после перезапуска " + moved : ""));
	}

	private void AddToLot(string snap, string label, bool tell)
	{

		try
		{
			VehicleSnapshot a = VehicleSnapshot.Deserialize(snap);
			for (int i = lot.Count - 1; i >= 0; i--)
			{
				VehicleSnapshot b = VehicleSnapshot.Deserialize(lot[i][0]);
				if (b != null && a != null && b.ModelHash == a.ModelHash && (b.Plate ?? "") == (a.Plate ?? "")) lot.RemoveAt(i);
			}
		}
		catch { }

		try { if (GssiLifeScript.Instance?.StateForMenu == null || GSSI.Property.RealEstate.Current == null) purgeLater.Add(snap); else OwnerGarages.PurgeSnap(snap); } catch { }
		if (lot.Count >= Impound.MaxLot) { GssiLog.Write("impound: площадка полна, самая старая машина списана: " + lot[0][1]); lot.RemoveAt(0); }
		lot.Add(new[] { snap, label });
		if (tell) GTA.UI.Notification.PostTicker("Машину «" + label + "» увезли на штрафплощадку (Дэвис).", true);
	}

	private void ToImpound(Track t, string why)
	{
		try { if (t.V != null && t.V.Exists()) { t.V.AttachedBlip?.Delete(); t.V.IsPersistent = true; t.V.Delete(); } } catch { }
		AddToLot(t.Snap, t.Label, true);
		SaveLot();
		GssiLog.Write("impound: «" + t.Label + "» → штрафплощадка (" + why + "), на площадке " + lot.Count);
	}

	private void OnTick(object sender, EventArgs e)
	{
		int now = Game.GameTime;
		try
		{
			if (Game.IsLoading) return;
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists()) return;
			if (!started) Start(me);

			if (lot.Count > 0) LotUi(me, now);

			if (now < nextAt) return;
			nextAt = now + 1000;
			if (purgeLater.Count > 0)
			{
				if (purgeGiveUp == 0) purgeGiveUp = now + 90000;
				if ((GssiLifeScript.Instance?.StateForMenu != null && GSSI.Property.RealEstate.Current != null) || now > purgeGiveUp)
				{
					foreach (string sn in purgeLater) { try { OwnerGarages.PurgeSnap(sn); } catch { } }
					purgeLater.Clear();
				}
			}

			if (lot.Count > 0 && (blip == null || !blip.Exists()))
			{
				blip = BlipReg.Make(Impound.Gate);
				if (blip != null) { Function.Call(Hash.SET_BLIP_SPRITE, blip.Handle, 68); Function.Call(Hash.SET_BLIP_COLOUR, blip.Handle, 0); Function.Call(Hash.SET_BLIP_SCALE, blip.Handle, 0.8f); blip.Name = "Штрафплощадка"; blip.IsShortRange = false; }
			}
			else if (lot.Count == 0 && blip != null) { try { if (blip.Exists()) blip.Delete(); } catch { } blip = null; }

			Vehicle cur = me.IsInVehicle() ? me.CurrentVehicle : null;
			if (cur != null && (!cur.Exists() || cur.Driver != me)) cur = null;

			if (cur != null && !tracked.Exists(t => t.V != null && t.V.Handle == cur.Handle)
				&& ((Function.Call<bool>(Hash.IS_ENTITY_A_MISSION_ENTITY, cur.Handle) && Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, cur.Handle) != 0)
					|| OwnerGarages.IsDynastyOut(cur))
				&& !OrderedCars.Cars.Contains(cur)
				&& !TestDriveScript.IsTest(cur))
			{
				VehicleClass c = cur.ClassType;

				string mn = "";
				try { mn = (Function.Call<string>(Hash.GET_DISPLAY_NAME_FROM_VEHICLE_MODEL, cur.Model.Hash) ?? "").ToLowerInvariant(); } catch { }
				bool work = c == VehicleClass.Commercial || c == VehicleClass.Industrial || c == VehicleClass.Utility || c == VehicleClass.Service
					|| c == VehicleClass.Emergency || c == VehicleClass.Military || c == VehicleClass.Vans || Impound.Special.Contains(mn);
				if (work) { if (skipNoted != cur.Handle) { skipNoted = cur.Handle; GssiLog.Write("impound: «" + mn + "» — рабочая/спецмашина, под присмотр не берётся"); } }
				else if (c != VehicleClass.Planes && c != VehicleClass.Helicopters && c != VehicleClass.Boats && c != VehicleClass.Trains)
				{
					string label = "";
					try { label = cur.LocalizedName; } catch { }
					if (string.IsNullOrEmpty(label)) label = "Машина";
					tracked.Add(new Track { V = cur, Snap = VehicleSnapshot.Capture(cur).Serialize(), Label = label.Replace("\t", " "), Plate = PlateOf(cur), SnapAt = now });
					outDirty = true;
					GssiLog.Write("impound: «" + label + "» взята под присмотр (выезд из гаража)");
				}
			}

			Vector3 mp = me.Position;
			for (int i = tracked.Count - 1; i >= 0; i--)
			{
				Track t = tracked[i];
				if (t.V == null || !t.V.Exists())
				{
					tracked.RemoveAt(i); outDirty = true;
					if (t.LastDist < 90f) GssiLog.Write("impound: «" + t.Label + "» убрана рядом с игроком (гараж забрал) — присмотр снят");
					else ToImpound(t, "пропала вдали");
					continue;
				}
				bool mine = cur != null && cur.Handle == t.V.Handle;
				bool inside = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, t.V.Handle) != 0;
				float d = t.V.Position.DistanceTo(mp);
				t.LastDist = d;
				if (mine)
				{
					t.FarSince = 0;
					if (!inside) t.V.IsPersistent = true;
					if (now - t.SnapAt > 20000) { t.SnapAt = now; try { string sn = VehicleSnapshot.Capture(t.V).Serialize(); if (sn != t.Snap) { t.Snap = sn; outDirty = true; } } catch { } }
					continue;
				}
				if (inside) { tracked.RemoveAt(i); outDirty = true; GssiLog.Write("impound: «" + t.Label + "» стоит в гараже — присмотр снят"); continue; }
				t.V.IsPersistent = true;
				if (t.V.IsDead) { if (d > 60f) { tracked.RemoveAt(i); outDirty = true; ToImpound(t, "разбита"); } continue; }
				if (d > Impound.FarDist)
				{
					if (t.FarSince == 0) t.FarSince = now;
					else if (now - t.FarSince > Impound.FarMs) { tracked.RemoveAt(i); outDirty = true; ToImpound(t, "брошена, " + d.ToString("0") + " м"); }
				}
				else t.FarSince = 0;
			}
			if (outDirty && now >= outSavedAt) { outSavedAt = now + 5000; SaveOut(); }
		}
		catch (Exception ex)
		{
			if (now >= errAt) { errAt = now + 30000; GssiLog.Write("impound: ошибка " + ex.Message); }
		}
	}

	private void LotUi(Ped me, int now)
	{
		if (me.IsInVehicle() || me.IsDead || GssiHint.ModWindowOpen) return;
		Vector3 p = me.Position;
		float d2 = p.DistanceToSquared(Impound.Gate);
		if (d2 > 40f * 40f) return;
		Function.Call(Hash.DRAW_MARKER, 1, Impound.Gate.X, Impound.Gate.Y, Impound.Gate.Z - 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1.6f, 1.6f, 0.5f, 255, 255, 255, 110, false, false, 2, false, 0, 0, false);
		if (d2 > 2.2f * 2.2f) return;
		if (pick >= lot.Count) pick = 0;
		bool l = Game.IsKeyPressed(System.Windows.Forms.Keys.Left), r = Game.IsKeyPressed(System.Windows.Forms.Keys.Right), ek = Game.IsKeyPressed(System.Windows.Forms.Keys.E);
		if (l && !lDown) pick = (pick + lot.Count - 1) % lot.Count;
		if (r && !rDown) pick = (pick + 1) % lot.Count;
		bool press = ek && !eDown;
		lDown = l; rDown = r; eDown = ek;
		GssiHint.Frame("Штрафплощадка: «" + lot[pick][1] + "» (" + (pick + 1) + " из " + lot.Count + "). E — забрать за $" + Impound.Fee + (lot.Count > 1 ? ", стрелки ← → — другая машина" : ""), false);
		if (!press) return;
		long money = GssiEconomy.Money;
		if (money < Impound.Fee) { GTA.UI.Notification.PostTicker("~r~Не хватает денег на выкуп машины.", true); return; }
		VehicleSnapshot sn = null;
		try { sn = VehicleSnapshot.Deserialize(lot[pick][0]); } catch { }
		if (sn == null) { GssiLog.Write("impound: запись машины испорчена — убрана"); lot.RemoveAt(pick); SaveLot(); return; }
		Model m = new Model(sn.ModelHash);
		if (!m.IsInCdImage) { GTA.UI.Notification.PostTicker("~r~Модель этой машины не найдена в игре.", true); return; }
		if (!m.IsLoaded) { m.Request(); GssiHint.Frame("Машину выгоняют…", false); eDown = false; return; }

		Vector3 pos = Impound.Gate + new Vector3(6f, 4f, 0.5f);
		float head = 50f;
		try
		{
			OutputArgument op = new OutputArgument(), oh = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, Impound.Gate.X, Impound.Gate.Y, Impound.Gate.Z, op, oh, 1, 3f, 0))
			{
				Vector3 n = op.GetResult<Vector3>();
				if (n.DistanceTo(Impound.Gate) < 60f) { pos = n; head = oh.GetResult<float>(); }
			}
		}
		catch { }
		Vehicle v = null;
		try { v = sn.Spawn(pos, head); } catch (Exception ex) { GssiLog.Write("impound: выдача не удалась — " + ex.Message); }
		if (v == null || !v.Exists()) { GTA.UI.Notification.PostTicker("~r~Не удалось выгнать машину. Деньги не списаны.", true); return; }
		v.IsPersistent = true;
		Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v.Handle, 5f);
		GssiEconomy.Money = money - Impound.Fee;
		string label = lot[pick][1];
		tracked.Add(new Track { V = v, Snap = lot[pick][0], Label = label, Plate = PlateOf(v), SnapAt = now, LastDist = 0f });
		lot.RemoveAt(pick);
		SaveLot(); SaveOut();
		GssiLog.Write("impound: «" + label + "» выдана за $" + Impound.Fee + ", на площадке осталось " + lot.Count);
		GTA.UI.Notification.PostTicker("Машина «" + label + "» ждёт у ворот. -$" + Impound.Fee, false);
	}
}
