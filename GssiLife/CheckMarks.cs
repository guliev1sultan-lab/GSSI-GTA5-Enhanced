using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GssiLife;

public sealed class CheckMarksScript : Script
{
	public static readonly bool On = false;
	private readonly List<Blip> blips = new List<Blip>();
	private bool made;
	private int next;

	public CheckMarksScript()
	{
		Tick += (s, e) => { try { Step(); } catch (Exception ex) { GssiLog.Write("check marks: " + ex.Message); } };
		Aborted += (s, e) => Clear();
		Interval = 1000;
	}

	private void Step()
	{
		if (!Game.IsLoading) ApplySaved();
		if (!On || made || Game.IsLoading) return;
		if (Game.GameTime < next) return;
		next = Game.GameTime + 5000;
		if (Game.Player.Character == null || !Game.Player.Character.Exists()) return;
		int n = 0;

		Add(new Vector3(4986.5f, -5712.5f, 20.8f), "особняк Кайо: покупка у ворот", ref n);
		Add(new Vector3(5012.59f, -5748.68f, 28.4f), "особняк Кайо: лифт в подвал (кабинет)", ref n);
		Add(new Vector3(5006.3f, -5756.8f, 14.5f), "особняк Кайо: подвал, витрина", ref n);
		Add(new Vector3(4439.8f, -4461.7f, 4.7f), "Кайо: ангар", ref n);

		try
		{
			foreach (var p in CityInteriors.Places)
				if (p != null && p.Source != "none" && p.Entrance != Vector3.Zero) Add(p.Entrance, "вход: " + p.Name, ref n);
		}
		catch (Exception ex) { GssiLog.Write("check marks: interiors " + ex.Message); }

		try { foreach (var s in CityPlaces.Spots) if (!CityPlaces.IsOff(s.Id)) Add(s.Anchor, "покупка: " + s.Name, ref n); }
		catch (Exception ex) { GssiLog.Write("check marks: places " + ex.Message); }

		Add(new Vector3(257.4f, 220.2f, 106.45f), "Pacific: решётка и лестница в хранилище", ref n);
		Add(new Vector3(253f, 228f, 100.7f), "Pacific: хранилище", ref n);
		Add(new Vector3(23.9f, -669.8f, 31.5f), "Union Depository: въезд в гараж", ref n);
		Add(new Vector3(-14.65f, -604.36f, 25.18f), "Union Depository: пролом в тоннеле", ref n);
		Add(new Vector3(-1.7f, -686.5f, 16.7f), "Union Depository: дверь хранилища", ref n);
		Add(new Vector3(3628f, 3747f, 28f), "Humane: ворота-жалюзи", ref n);
		Add(new Vector3(3531.7f, 3662.8f, 27.5f), "Humane: добыча", ref n);
		Add(new Vector3(-104.81f, 6473.65f, 31.95f), "Палето: решётки хранилища", ref n);
		made = true;
		GssiLog.Write("check marks: поставлено меток " + n);
	}

	private sealed class MarkRec { public Blip B; public string Name; public Vector3 Pos; }
	private static readonly System.Collections.Generic.List<MarkRec> recs = new System.Collections.Generic.List<MarkRec>();
	private static string DoneFile => System.IO.Path.Combine("scripts", "GssiLife", "checked-marks.txt");
	private static System.Collections.Generic.HashSet<string> done;
	private static void LoadDone()
	{
		if (done != null) return;
		done = new System.Collections.Generic.HashSet<string>();
		try { if (System.IO.File.Exists(DoneFile)) foreach (string l in System.IO.File.ReadAllLines(DoneFile)) { string t = l.Split('|')[0].Trim(); if (t != "") done.Add(t); } } catch { }
	}

	private static bool applied;
	private static void Apply(string name, Vector3 pos)
	{
		if (name.StartsWith("покупка: "))
		{
			string n = name.Substring(9);
			foreach (var s in CityPlaces.Spots)
				if (s.Name == n) { s.Anchor = pos; s.SearchMin = 0f; s.SearchMax = 1.5f; s.Circle = pos; s.Grounded = true; GssiLog.Write("check marks: покупка «" + n + "» перенесена в " + pos); }
		}
		else if (name.StartsWith("вход: "))
		{
			string n = name.Substring(6);
			foreach (var p in CityInteriors.Places)
				if (p != null && p.Name == n) { p.Entrance = pos; GssiLog.Write("check marks: вход «" + n + "» перенесён в " + pos); }
		}
	}
	private static void ApplySaved()
	{
		if (applied) return;
		applied = true;
		try
		{
			if (!System.IO.File.Exists(DoneFile)) return;
			var ci = System.Globalization.CultureInfo.InvariantCulture;
			foreach (string l in System.IO.File.ReadAllLines(DoneFile))
			{
				string[] t = l.Split('|');
				if (t.Length < 2) continue;
				string[] c = t[1].Trim().Split(' ');
				if (c.Length < 3) continue;
				Apply(t[0].Trim(), new Vector3(float.Parse(c[0], ci), float.Parse(c[1], ci), float.Parse(c[2], ci)));
			}
		}
		catch (Exception ex) { GssiLog.Write("check marks: saved " + ex.Message); }
	}

	internal static string Take(Vector3 pos, float max)
	{
		MarkRec best = null; float bd = max;
		foreach (MarkRec r in recs) { float d = r.Pos.DistanceTo(pos); if (d < bd) { bd = d; best = r; } }
		if (best == null) return null;
		try { if (best.B != null && best.B.Exists()) best.B.Delete(); } catch { }
		recs.Remove(best);
		LoadDone(); done.Add(best.Name);
		try { Apply(best.Name, pos); } catch (Exception ex) { GssiLog.Write("check marks: apply " + ex.Message); }
		try { System.IO.File.AppendAllText(DoneFile, best.Name + " | " + pos.X.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " " + pos.Y.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " " + pos.Z.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + Environment.NewLine); } catch { }
		return best.Name + " (метка была в " + bd.ToString("0") + " м)";
	}

	private void Add(Vector3 pos, string name, ref int n)
	{
		LoadDone();
		if (done.Contains(name)) return;
		var b = BlipReg.Make(pos);
		if (b == null) return;
		n++;
		b.Sprite = BlipSprite.Standard;
		b.Color = BlipColor.Green;
		b.Scale = 0.8f;
		b.IsShortRange = false;
		b.Name = "ПРОВЕРКА: " + name;
		blips.Add(b);
		recs.Add(new MarkRec { B = b, Name = name, Pos = pos });
	}

	private void Clear()
	{
		foreach (var b in blips) { try { if (b != null && b.Exists()) b.Delete(); } catch { } }
		blips.Clear();
		recs.Clear();
	}
}
