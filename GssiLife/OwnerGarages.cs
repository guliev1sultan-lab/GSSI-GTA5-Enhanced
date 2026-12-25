using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class GarageCar
{
	internal string Snap;
	internal string Label;
	internal string Plate;
	internal int Model;
	internal int Index;
	internal object Tag;
	internal Func<Vector3, float, Vehicle> Spawner;

	internal Vehicle Spawn(Vector3 pos, float heading)
	{
		if (Spawner != null) return Spawner(pos, heading);
		VehicleSnapshot sn = VehicleSnapshot.Deserialize(Snap);
		return sn?.Spawn(pos, heading);
	}
}

internal abstract class OwnerGarage
{
	internal string Id, Name;
	internal int Cap;
	internal bool CanAdd = true;

	internal virtual bool Accepts(int modelHash)
	{
		Model m = new Model(modelHash);
		return m.IsCar || m.IsBike || m.IsQuadBike;
	}

	internal abstract List<GarageCar> Cars(bool includeOut);
	internal abstract bool Remove(GarageCar c);

	internal abstract string Add(Vehicle live);

	internal virtual int Used() => Cars(true).Count;
	internal int Free() => Math.Max(0, Cap - Used());

	internal bool RemoveMatching(string plate, int model)
	{
		string p = OwnerGarages.Norm(plate);
		foreach (GarageCar c in Cars(true))
			if (c.Model == model && OwnerGarages.Norm(c.Plate) == p) return Remove(c);
		return false;
	}

	protected static GarageCar FromSnap(string raw, int index)
	{
		VehicleSnapshot sn;
		try { sn = VehicleSnapshot.Deserialize(raw); } catch { return null; }
		if (sn == null || sn.ModelHash == 0) return null;
		return new GarageCar { Snap = raw, Label = OwnerGarages.Label(sn.ModelHash), Plate = sn.Plate ?? "", Model = sn.ModelHash, Index = index };
	}
}

internal sealed class KeyedGarage : OwnerGarage
{
	private readonly PlayerState s;
	private readonly Func<int, string> key;
	private readonly Action before;
	private readonly Func<int, bool> accepts;

	internal KeyedGarage(string id, string name, int cap, PlayerState s, Func<int, string> key, Action before, Func<int, bool> accepts)
	{
		Id = id; Name = name; Cap = cap; this.s = s; this.key = key; this.before = before; this.accepts = accepts;
	}

	internal override bool Accepts(int modelHash) => accepts != null ? accepts(modelHash) : base.Accepts(modelHash);

	internal override List<GarageCar> Cars(bool includeOut)
	{
		var res = new List<GarageCar>();
		for (int i = 0; i < Cap; i++)
		{
			if (!s.Data.TryGetValue(key(i), out string v) || string.IsNullOrEmpty(v)) continue;
			GarageCar c = FromSnap(v, i);
			if (c != null) res.Add(c);
		}
		return res;
	}

	internal override int Used()
	{
		int n = 0;
		for (int i = 0; i < Cap; i++) if (s.Data.ContainsKey(key(i))) n++;
		return n;
	}

	internal override bool Remove(GarageCar c)
	{
		string k = key(c.Index);
		if (!s.Data.TryGetValue(k, out string cur) || cur != c.Snap) return false;
		s.Data.Remove(k);
		return true;
	}

	internal override string Add(Vehicle live)
	{
		for (int i = 0; i < Cap; i++)
		{
			string k = key(i);
			if (s.Data.ContainsKey(k)) continue;
			before?.Invoke();
			s.Data[k] = VehicleSnapshot.Capture(live).Serialize();
			return Name + ", место " + (i + 1);
		}
		return null;
	}
}

internal sealed class OfficeGarage : OwnerGarage
{
	private readonly PlayerState s;
	private readonly int loc;

	internal OfficeGarage(PlayerState s, int loc)
	{
		this.s = s; this.loc = loc;
		Id = "office:" + loc;
		Name = "Офис: " + OfficeCatalog.Names[loc] + " (гараж)";
		var g = new OfficeGarageState(s, loc);
		for (int m = 0; m < 3; m++) if (g.OwnsModule(m)) Cap += 20;
	}

	internal override List<GarageCar> Cars(bool includeOut)
	{
		var res = new List<GarageCar>();
		var g = new OfficeGarageState(s, loc);
		for (int m = 0; m < 3; m++)
		{
			if (!g.OwnsModule(m)) continue;
			for (int sl = 0; sl < 20; sl++)
			{
				if (!g.TryReadVehicle(m, sl, out VehicleSnapshot vs) || vs == null) continue;
				res.Add(new GarageCar { Snap = vs.Serialize(), Label = OwnerGarages.Label(vs.ModelHash), Plate = vs.Plate ?? "", Model = vs.ModelHash, Index = m * 20 + sl });
			}
		}
		return res;
	}

	internal override bool Remove(GarageCar c)
	{
		var g = new OfficeGarageState(s, loc);
		int m = c.Index / 20, sl = c.Index % 20;
		if (!g.TryReadVehicle(m, sl, out VehicleSnapshot vs) || vs == null || vs.Serialize() != c.Snap) return false;
		return g.RemoveVehicle(m, sl);
	}

	internal override string Add(Vehicle live)
	{
		var g = new OfficeGarageState(s, loc);
		for (int m = 0; m < 3; m++)
		{
			int sl = g.FirstFreeSlot(m);
			if (sl >= 0 && g.TryPark(m, sl, VehicleSnapshot.Capture(live))) return Name + " (этаж " + (m + 1) + ", место " + (sl + 1) + ")";
		}
		return null;
	}
}

internal sealed class DynastyGarage : OwnerGarage
{
	private readonly GSSI.Property.RealEstate re;
	private readonly GSSI.Property.OwnedProperty op;
	private readonly string label;

	internal DynastyGarage(GSSI.Property.RealEstate re, GSSI.Property.OwnedProperty op, GSSI.Property.PropertyDef pd)
	{
		this.re = re; this.op = op; label = pd.Name;
		Id = "dynasty:" + pd.Id;
		Name = "Dynasty 8: " + pd.Name + " (гараж)";
		Cap = GSSI.Property.Catalog.Garage(pd.GarageSize).Slots.Length;
	}

	internal override List<GarageCar> Cars(bool includeOut)
	{
		var res = new List<GarageCar>();
		foreach (GSSI.Property.StoredCar rec0 in op.Cars)
		{
			GSSI.Property.StoredCar rec = rec0;
			if (rec == null || rec.Car == null) continue;
			if (rec.Out && !includeOut) continue;
			string snap = null;
			try { snap = SaleKit.SnapOf(rec.Car); } catch { }
			if (snap == null) continue;
			res.Add(new GarageCar
			{
				Snap = snap, Label = string.IsNullOrEmpty(rec.Car.Name) ? OwnerGarages.Label(rec.Car.Model) : rec.Car.Name,
				Plate = rec.Car.Plate ?? "", Model = rec.Car.Model, Index = rec.Slot, Tag = rec,
				Spawner = (p, h) => rec.Car.Spawn(p, h)
			});
		}
		return res;
	}

	internal override int Used()
	{
		int n = 0;
		foreach (GSSI.Property.StoredCar c in op.Cars) if (c != null && c.Car != null) n++;
		return n;
	}

	internal override bool Remove(GarageCar c)
	{
		var rec = c.Tag as GSSI.Property.StoredCar;
		if (rec == null || !op.Cars.Remove(rec)) return false;
		re.Save();
		return true;
	}

	internal override string Add(Vehicle live)
	{
		string plate = OwnerGarages.Norm(live.Mods.LicensePlate);

		bool changed = false;
		for (int i = op.Cars.Count - 1; i >= 0; i--)
		{
			var c = op.Cars[i];
			if (c != null && c.Car != null && c.Out && c.Car.Model == live.Model.Hash && OwnerGarages.Norm(c.Car.Plate) == plate) { op.Cars.RemoveAt(i); changed = true; }
		}
		var used = new HashSet<int>();
		foreach (GSSI.Property.StoredCar c in op.Cars) if (c != null && c.Car != null) used.Add(c.Slot);
		for (int i = 0; i < Cap; i++)
		{
			if (used.Contains(i)) continue;
			op.Cars.RemoveAll(c => c != null && c.Slot == i);
			op.Cars.Add(new GSSI.Property.StoredCar { Slot = i, Car = GSSI.Property.VehicleData.From(live), Out = false });
			re.Save();
			return Name + ", место " + (i + 1);
		}
		if (changed) re.Save();
		return null;
	}
}

internal sealed class LineGarage : OwnerGarage
{
	private readonly PlayerState s;
	private readonly string key;
	private readonly Vector3[] spots;
	private readonly Action reload;

	internal LineGarage(string id, string name, int cap, PlayerState s, string key, Vector3[] spots, Action reload)
	{
		Id = id; Name = name; Cap = cap; this.s = s; this.key = key; this.spots = spots; this.reload = reload;
		CanAdd = spots != null;
	}

	private List<string> Lines()
	{
		var l = new List<string>();
		if (s.Data.TryGetValue(key, out string raw) && !string.IsNullOrEmpty(raw))
			foreach (string line in raw.Split('\n')) if (line.Length > 0) l.Add(line);
		return l;
	}

	private void Write(List<string> l)
	{
		if (l.Count == 0) s.Data.Remove(key); else s.Data[key] = string.Join("\n", l.ToArray());
		try { reload?.Invoke(); } catch { }
	}

	internal override List<GarageCar> Cars(bool includeOut)
	{
		var res = new List<GarageCar>();
		List<string> l = Lines();
		for (int i = 0; i < l.Count; i++)
		{
			string[] f = l[i].Split('|');
			if (f.Length < 5) continue;
			GarageCar c = FromSnap(f[4], i);
			if (c != null) res.Add(c);
		}
		return res;
	}

	internal override bool Remove(GarageCar c)
	{
		List<string> l = Lines();
		if (c.Index < 0 || c.Index >= l.Count) return false;
		string[] f = l[c.Index].Split('|');
		if (f.Length < 5 || f[4] != c.Snap) return false;
		l.RemoveAt(c.Index);
		Write(l);
		return true;
	}

	internal override string Add(Vehicle live)
	{
		if (spots == null) return null;
		List<string> l = Lines();
		if (l.Count >= Cap) return null;
		var taken = new List<Vector3>();
		foreach (string line in l)
		{
			string[] f = line.Split('|');
			if (f.Length < 5) continue;
			try { taken.Add(new Vector3(float.Parse(f[0], CultureInfo.InvariantCulture), float.Parse(f[1], CultureInfo.InvariantCulture), float.Parse(f[2], CultureInfo.InvariantCulture))); } catch { }
		}
		foreach (Vector3 sp in spots)
		{
			bool busy = false;
			foreach (Vector3 t in taken) if (t.DistanceTo(sp) < 3f) { busy = true; break; }
			if (busy) continue;
			l.Add(sp.X.ToString("0.###", CultureInfo.InvariantCulture) + "|" + sp.Y.ToString("0.###", CultureInfo.InvariantCulture) + "|" + sp.Z.ToString("0.###", CultureInfo.InvariantCulture) + "|0|" + VehicleSnapshot.Capture(live).Serialize());
			Write(l);
			return Name + ", место " + l.Count;
		}
		return null;
	}
}

internal static class OwnerGarages
{
	private static PlayerState St => GssiLifeScript.Instance?.StateForMenu;

	internal static string Norm(string plate) => (plate ?? "").Trim().ToUpperInvariant();

	internal static string Label(int hash)
	{
		try
		{
			string nm = Function.Call<string>(Hash.GET_DISPLAY_NAME_FROM_VEHICLE_MODEL, hash);
			if (!string.IsNullOrEmpty(nm) && nm != "NULL")
			{
				string loc = Game.GetLocalizedString(nm);
				return string.IsNullOrEmpty(loc) || loc == "NULL" ? nm : loc;
			}
		}
		catch { }
		return "Машина";
	}

	private static string SiteName(string category, int loc)
	{
		try
		{
			PropertyDef def = PropertyRegistry.Find(category);
			if (def != null && def.Sites != null && loc >= 0 && loc < def.Sites.Length) return def.Sites[loc].Name;
		}
		catch { }
		return "№" + (loc + 1);
	}

	internal static List<OwnerGarage> All(PlayerState s)
	{
		var list = new List<OwnerGarage>();
		if (s == null) return list;
		foreach (BusinessState b0 in new List<BusinessState>(s.Businesses.Values))
		{
			BusinessState b = b0;
			if (!b.Owned || b.Location < 0) continue;
			try
			{
				if (b.Category == "ceo_office" && b.Location < 4)
				{
					var og = new OfficeGarage(s, b.Location);
					if (og.Cap > 0) list.Add(og);
				}
				else if (b.Category == "arcade")
				{
					PropertyDef def = PropertyRegistry.Find("arcade");
					if (def == null || b.Location >= def.Sites.Length || def.Choice(b, 6) != 1 || !ArcadeBridge.HasBasement(s, b)) continue;
					list.Add(new KeyedGarage("arcade:" + b.Id, "Аркада: " + SiteName("arcade", b.Location) + " (подвал)", 10, s, i => b.Id + ".garage" + i, null, null));
				}
				else if (b.Category == "agency" && b.Location < 4)
				{
					list.Add(new KeyedGarage("agency:" + b.Id, "Агентство: " + SiteName("agency", b.Location) + " (гараж)", 20, s, i => b.Id + ".agarage" + i, null, null));
				}
				else if (b.Category == "auto_shop" && b.Location < 5)
				{
					s.Data.TryGetValue("autoshop.primary", out string prim);
					bool first = string.IsNullOrEmpty(prim) || prim == b.Id;
					string bid = b.Id;
					list.Add(new KeyedGarage("autoshop:" + b.Id, "Автомастерская: " + AutoShopWorld.NameFor(b.Location) + " (гараж)", 10, s,
						i => first ? "autoshop.garage" + i : "autoshop." + bid + ".garage" + i,
						() => { if (first && (!s.Data.TryGetValue("autoshop.primary", out string pr) || string.IsNullOrEmpty(pr))) s.Data["autoshop.primary"] = bid; }, null));
				}
				else if (b.Category == "mc_clubhouse")
				{
					list.Add(new KeyedGarage("clubhouse", "Клубхаус байкеров (гараж мотоциклов)", 10, s, i => "clubhouse.bike" + i, null,
						h => { Model m = new Model(h); return m.IsBike || m.IsQuadBike; }));
				}
				else if (b.Category == FacilityCatalog.Category)
				{
					list.Add(new KeyedGarage("facility", "Объект Судного дня (гараж)", 10, s, i => "facility.garage." + i, null, null));
				}
			}
			catch (Exception ex) { GssiLog.Write("mechanic: гараж «" + b.Category + "» не прочитан — " + ex.Message); }
		}
		try
		{
			GSSI.Property.RealEstate re = GSSI.Property.RealEstate.Current;
			if (re != null && re.Enabled)
			{
				foreach (GSSI.Property.OwnedProperty op in re.Mine().ToArray())
				{
					GSSI.Property.PropertyDef pd = GSSI.Property.Catalog.Get(op.Id);
					if (pd == null || pd.GarageSize <= 0) continue;
					list.Add(new DynastyGarage(re, op, pd));
				}
			}
		}
		catch (Exception ex) { GssiLog.Write("mechanic: гаражи Dynasty 8 не прочитаны — " + ex.Message); }
		try
		{
			if (CityPlaces.Owned("highlife")) list.Add(new LineGarage("highlife", "Гараж High Life", 10, s, CityPlaces.Pfx + "highlife.cars", null, CityPlacesScript.ReloadGarageFromState));
		}
		catch (Exception ex) { GssiLog.Write("mechanic: гаражи города не прочитаны — " + ex.Message); }

		var names = new HashSet<string>();
		list.RemoveAll(g => !names.Add(g.Id));
		return list;
	}

	internal static OwnerGarage Find(PlayerState s, string id)
	{
		foreach (OwnerGarage g in All(s)) if (g.Id == id) return g;
		return null;
	}

	internal static bool IsStored(PlayerState st, string plate, int model)
	{
		try
		{
			if (st == null || string.IsNullOrEmpty(plate) || plate.Trim().Length < 4) return false;
			string b64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(plate));
			foreach (KeyValuePair<string, string> kv in st.Data)
			{
				if (string.IsNullOrEmpty(kv.Value) || kv.Key.StartsWith("showroom.") || kv.Key.StartsWith("mechanic.")) continue;
				if (kv.Value.IndexOf(b64, StringComparison.Ordinal) >= 0) return true;
			}
			GSSI.Property.RealEstate re = GSSI.Property.RealEstate.Current;
			if (re != null)
			{
				string p = Norm(plate);
				foreach (GSSI.Property.OwnedProperty op in re.Mine().ToArray())
					foreach (GSSI.Property.StoredCar c in op.Cars)
						if (c != null && c.Car != null && !c.Out && c.Car.Model == model && Norm(c.Car.Plate) == p) return true;
			}
		}
		catch { }
		return false;
	}

	internal static bool IsDynastyOut(Vehicle v)
	{
		try
		{
			GSSI.Property.RealEstate re = GSSI.Property.RealEstate.Current;
			if (re == null || v == null || !v.Exists()) return false;
			string p = Norm(v.Mods.LicensePlate);
			if (p.Length < 4) return false;
			int model = v.Model.Hash;
			foreach (GSSI.Property.OwnedProperty op in re.Mine().ToArray())
				foreach (GSSI.Property.StoredCar c in op.Cars)
					if (c != null && c.Car != null && c.Out && c.Car.Model == model && Norm(c.Car.Plate) == p) return true;
		}
		catch { }
		return false;
	}

	internal static int PurgeStored(PlayerState st, string plate, int model, string exceptId)
	{
		int n = 0;
		try
		{
			if (st == null || Norm(plate).Length < 4) return 0;
			foreach (OwnerGarage g in All(st))
			{
				if (g.Id == exceptId) continue;
				while (g.RemoveMatching(plate, model)) { n++; if (n > 20) break; }
			}
			if (n > 0) GssiLog.Write("mechanic: запись машины " + Norm(plate) + " убрана из гаражей (" + n + "), чтобы не было двойника");
		}
		catch (Exception ex) { GssiLog.Write("mechanic: purge — " + ex.Message); }
		return n;
	}

	internal static int PurgeSnap(string snap)
	{
		try
		{
			VehicleSnapshot sn = VehicleSnapshot.Deserialize(snap);
			return sn == null ? 0 : PurgeStored(St, sn.Plate, sn.ModelHash, null);
		}
		catch { return 0; }
	}
}
