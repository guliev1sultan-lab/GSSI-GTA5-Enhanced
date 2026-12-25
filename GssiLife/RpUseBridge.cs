using System;
using System.Windows.Forms;
using Control = GTA.Control;
using GTA;
using GTA.Math;
using GSSI.Items;

namespace GssiLife;

public static class RpUse
{

	public static bool Handle(string itemId, out string msg)
	{
		msg = null;
		try
		{
			switch (itemId)
			{
				case "fishing_rod": msg = FishingScript.UseRod(); return true;
				case "metal_detector": msg = FindsScript.ToggleDetector(); return true;
				case "treasure_map": msg = FindsScript.UseMap(); return true;
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("finds: use " + itemId + ": " + ex.Message);
			msg = "Не получилось.";
			return true;
		}
		return false;
	}
}

internal static class RpLoot
{
	public static Inventory Inv { get { ItemsFeature f = ItemsFeature.Current; return f == null ? null : f.Inv; } }

	public static string Name(string id)
	{
		ItemDef d = ItemCatalog.Get(id);
		return d == null ? id : d.Name;
	}

	public static bool Give(string id, int n = 1)
	{
		Inventory inv = Inv;
		if (inv == null || n <= 0 || ItemCatalog.Get(id) == null) return false;
		inv.Add(id, n);
		return true;
	}

	public static int Count(string id)
	{
		Inventory inv = Inv;
		return inv == null ? 0 : inv.Count(id);
	}

	public static bool Take(string id, int n = 1)
	{
		Inventory inv = Inv;
		return inv != null && inv.Remove(id, n);
	}

	public static void Money(long amount)
	{
		if (amount <= 0) return;
		GssiEconomy.Money += amount;
	}

	public static bool Free(Ped me)
	{
		if (me == null || !me.Exists() || me.IsDead) return false;
		if (me.IsInVehicle() || me.IsRagdoll || me.IsFalling || me.IsSwimming || me.IsInCombat) return false;
		if (GssiHint.ModWindowOpen) return false;
		return true;
	}

	public static bool Pressed(Control c) { return Game.IsControlJustPressed(c); }

	public static bool Interrupted(int sinceMs)
	{
		if (sinceMs < 800) return false;
		return Math.Abs(Game.GetControlValueNormalized(Control.MoveLeftRight)) > 0.3f
			|| Math.Abs(Game.GetControlValueNormalized(Control.MoveUpDown)) > 0.3f
			|| Game.IsControlJustPressed(Control.Jump)
			|| Game.IsControlPressed(Control.Aim);
	}

	public static bool Indoors(Entity e)
	{
		return GTA.Native.Function.Call<int>(GTA.Native.Hash.GET_INTERIOR_FROM_ENTITY, e.Handle) != 0;
	}

	public static string Zone(Vector3 p)
	{
		return GTA.Native.Function.Call<string>(GTA.Native.Hash.GET_NAME_OF_ZONE, p.X, p.Y, p.Z);
	}

	public sealed class DigitKeys
	{
		private readonly bool[] prev = new bool[10];
		private bool cancelPrev;

		public int Poll()
		{
			for (int n = 1; n <= 6; n++)
			{
				bool d = Game.IsKeyPressed((Keys)((int)Keys.D1 + n - 1)) || Game.IsKeyPressed((Keys)((int)Keys.NumPad1 + n - 1));
				bool jp = d && !prev[n];
				prev[n] = d;
				if (jp) return n;
			}
			return 0;
		}

		public bool Cancel()
		{
			bool c = Game.IsKeyPressed(Keys.RButton) || Game.IsKeyPressed(Keys.Back);
			bool jp = c && !cancelPrev;
			cancelPrev = c;
			return jp;
		}

		public void Reset()
		{
			for (int i = 0; i < prev.Length; i++) prev[i] = true;
			cancelPrev = true;
		}
	}

	public static void Text(string s, float x, float y, float scale, int r, int g, int b, int a = 255, bool center = true)
	{
		GTA.Native.Function.Call(GTA.Native.Hash.SET_TEXT_FONT, 0);
		GTA.Native.Function.Call(GTA.Native.Hash.SET_TEXT_SCALE, 0.0f, scale);
		GTA.Native.Function.Call(GTA.Native.Hash.SET_TEXT_COLOUR, r, g, b, a);
		GTA.Native.Function.Call(GTA.Native.Hash.SET_TEXT_OUTLINE);
		GTA.Native.Function.Call(GTA.Native.Hash.SET_TEXT_CENTRE, center);
		GTA.Native.Function.Call(GTA.Native.Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, "STRING");
		GTA.Native.Function.Call(GTA.Native.Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, s);
		GTA.Native.Function.Call(GTA.Native.Hash.END_TEXT_COMMAND_DISPLAY_TEXT, x, y, 0);
	}

	public static void Rect(float cx, float cy, float w, float h, int r, int g, int b, int a)
	{
		GTA.Native.Function.Call(GTA.Native.Hash.DRAW_RECT, cx, cy, w, h, r, g, b, a);
	}

	public static void Note(string text)
	{
		try { GTA.UI.Notification.PostTicker(text, false); } catch { }
	}
}
