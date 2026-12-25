using System;
using System.Collections.Generic;
using System.Windows.Forms;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public class ForSaleBlipsScript : Script
{
	internal static readonly Dictionary<string, Blip> mine = new Dictionary<string, Blip>();
	private static bool hidden, ctrlWas, loaded;
	private int buildAt;
	internal static bool Soon;

	public ForSaleBlipsScript()
	{
		Tick += OnTick;
		Aborted += (s, e) => { foreach (Blip b in mine.Values) try { if (b != null && b.Exists()) b.Delete(); } catch { } mine.Clear(); };
		Interval = 0;
	}

	private static string HidePath => GssiLog.Dir == null ? null : System.IO.Path.Combine(GssiLog.Dir, "for-sale-hidden.txt");

	private static bool OnIsland(Vector3 p) => p.X > 3300f && p.Y < -3500f;

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			if (!loaded) { loaded = true; try { hidden = HidePath != null && System.IO.File.Exists(HidePath); } catch { } }

			bool ctrl = Game.IsKeyPressed(Keys.ControlKey) || Game.IsKeyPressed(Keys.LControlKey) || Game.IsKeyPressed(Keys.RControlKey);
			if (ctrl && !ctrlWas && Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE))
			{
				hidden = !hidden;
				try { if (hidden) System.IO.File.WriteAllText(HidePath, "1"); else System.IO.File.Delete(HidePath); } catch { }
				Apply();
				GssiLog.Write("for sale: значки «Продаётся» " + (hidden ? "спрятаны" : "показаны") + " (Ctrl на карте)");
			}
			ctrlWas = ctrl;
			if (Soon) { Soon = false; buildAt = 0; }
			if (Game.GameTime < buildAt || Game.IsLoading) return;
			buildAt = Game.GameTime + 20000;
			Rebuild();
		}
		catch (Exception ex) { GssiLog.Write("for sale: " + ex.Message); buildAt = Game.GameTime + 60000; }
	}

	private static void Rebuild()
	{
		var want = new Dictionary<string, (string Name, long Price, Vector3 Pos, int Kind)>();
		foreach (var it in GSSI.Ui.Menu.ForSale())
			if (!OnIsland(it.Pos) && !want.ContainsKey(it.Id)) want[it.Id] = (it.Name, it.Price, it.Pos, it.Kind);
		foreach (string k in new List<string>(mine.Keys))
			if (!want.ContainsKey(k)) { try { if (mine[k] != null && mine[k].Exists()) mine[k].Delete(); } catch { } mine.Remove(k); }
		int added = 0;
		foreach (var w in want)
		{
			if (mine.TryGetValue(w.Key, out Blip b) && b != null && b.Exists()) continue;
			b = BlipReg.Make(w.Value.Pos);
			b.Sprite = w.Value.Kind == 3 ? BlipSprite.SafehouseForSale : BlipSprite.BusinessForSale;
			b.Color = BlipColor.White;
			b.Scale = 0.8f;
			b.IsShortRange = false;
			b.Name = "Продаётся: " + w.Value.Name + " — $" + w.Value.Price.ToString("N0");
			Function.Call(Hash.SET_BLIP_DISPLAY, b.Handle, 3);
			mine[w.Key] = b;
			added++;
		}
		Apply();
		if (added > 0) GssiLog.Write("for sale: значков «Продаётся» " + mine.Count + " (новых " + added + ")" + (hidden ? ", спрятаны" : ""));
	}

	private static void Apply()
	{
		int a = hidden ? 0 : 255;
		foreach (Blip b in mine.Values) try { if (b != null && b.Exists()) b.Alpha = a; } catch { }
		foreach (Blip b in IslandLink.sale.Values) try { if (b != null && b.Exists()) b.Alpha = a; } catch { }
	}
}
