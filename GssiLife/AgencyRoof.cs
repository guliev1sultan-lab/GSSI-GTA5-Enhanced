using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal static class AgencyRoof
{
	private static readonly Vector3[] Spawn = new Vector3[4]
	{
		new Vector3(-580.3527f, -716.7365f, 128.8879f),
		new Vector3(-1018.6049f, -766.3321f, 75.5368f),
		new Vector3(-1023.7141f, -432.9633f, 76.3691f),
		new Vector3(383.3511f, -51.5242f, 121.5352f)
	};

	private static readonly float[] SpawnH = new float[4] { 89.595f, 94.9699f, 117.245f, 240.11f };

	private static readonly Vector3[] Door = new Vector3[4]
	{
		new Vector3(-579.71f, -717.74f, 128.89f),
		new Vector3(-1017.83f, -767.05f, 75.54f),
		new Vector3(-1022.8f, -434.35f, 76.37f),
		new Vector3(383.43f, -50.34f, 121.54f)
	};

	internal static readonly Vector3[] Helipad = new Vector3[4]
	{
		new Vector3(-597.309f, -717.4868f, 130.0455f),
		new Vector3(-1012.9604f, -757.0606f, 80.7534f),
		new Vector3(-1007.6817f, -415.8003f, 79.1788f),
		new Vector3(394.2626f, -64.7225f, 123.3813f)
	};

	private static ObjectPool poolField;

	private static NativeMenu menu;

	private static int requestLoc = -1;

	private static int nextPrompt;

	private static bool armed = true;

	private static Blip padBlip;

	private static int padBlipLoc = -1;

	private static ObjectPool pool => poolField ?? (poolField = new ObjectPool());

	internal static bool MenuOpen => menu != null && menu.Visible;

	private static string L(string label, string fallback)
	{
		string s = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(s) || s == "NULL") ? fallback : s;
	}

	internal static void Request(int loc)
	{
		if (loc >= 0 && loc < 4)
		{
			requestLoc = loc;
		}
	}

	private static Vector3 Ground(int loc)
	{
		PropertyDef def = PropertyRegistry.Find("agency");
		if (def != null && loc >= 0 && loc < def.Sites.Length && def.Sites[loc].Entrance != Vector3.Zero)
		{
			return def.Sites[loc].Entrance;
		}

		Vector3[] street = new Vector3[4]
		{
			new Vector3(-591.11f, -707.96f, 35.28f),
			new Vector3(-1038.72f, -758.01f, 18.84f),
			new Vector3(-1019.17f, -414.74f, 38.62f),
			new Vector3(391.31f, -75.76f, 67.18f)
		};
		return street[Math.Max(0, Math.Min(3, loc))];
	}

	private static void LoadExterior(int loc)
	{
		PropertyDef def = PropertyRegistry.Find("agency");
		if (def != null && loc >= 0 && loc < def.Sites.Length && !string.IsNullOrEmpty(def.Sites[loc].ExteriorIpl))
		{
			Function.Call(Hash.REQUEST_IPL, def.Sites[loc].ExteriorIpl);
		}
	}

	private static BusinessState Owned(PlayerState s, int loc)
	{
		foreach (BusinessState b in BusinessKit.All(s, "agency", 4))
		{
			if (b.Location == loc)
			{
				return b;
			}
		}
		return null;
	}

	private static void GoRoof(Ped me, int loc)
	{
		LoadExterior(loc);
		GTA.UI.Screen.FadeOut(400);
		Script.Wait(450);
		try
		{
			if (BusinessKit.MoveSafe(me, Spawn[loc], SpawnH[loc], fade: false))
			{
				armed = false;
				nextPrompt = Game.GameTime + 1500;
				int id = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle);
				GssiLog.Write("agency roof: arrived " + loc + " interior " + id + " at " + me.Position);
			}
			else
			{
				GssiLog.Write("agency roof: not ready at " + loc + " - stay");
			}
		}
		finally
		{
			GTA.UI.Screen.FadeIn(600);
		}
	}

	internal static bool Tick(PlayerState s, Action toOffice)
	{
		if (menu != null && menu.Visible)
		{
			pool.Process();
			MenuWheel.Tick(pool);
			return true;
		}
		Ped me = Game.Player.Character;
		if (s == null || me == null || !me.Exists())
		{
			return false;
		}
		if (requestLoc >= 0)
		{
			int loc = requestLoc;
			requestLoc = -1;
			if (!me.IsDead && Owned(s, loc) != null)
			{
				GoRoof(me, loc);
			}
			return true;
		}
		UpdatePadBlip(s, me);
		if (me.IsDead || me.IsInVehicle() || AgencyGarage.Inside)
		{
			return false;
		}
		for (int loc = 0; loc < 4; loc++)
		{
			float d = me.Position.DistanceTo(Door[loc]);
			if (d > 6f)
			{
				continue;
			}
			if (Owned(s, loc) == null)
			{
				return false;
			}
			if (!armed)
			{
				if (d > 2.5f)
				{
					armed = true;
				}
				return false;
			}
			if (d > 1.3f || Game.GameTime < nextPrompt)
			{
				return false;
			}
			GssiHint.Frame("~INPUT_CONTEXT~ " + L("FHQ_EXT_T", "Агентство"));
			if (Game.IsControlJustPressed(Control.Context))
			{
				OpenMenu(me, loc, toOffice);
				return true;
			}
			return false;
		}
		return false;
	}

	private static void OpenMenu(Ped me, int loc, Action toOffice)
	{
		if (menu == null)
		{
			menu = new NativeMenu("", L("FHQ_EXT_T", "АГЕНТСТВО"));
			pool.Add(menu);
		}
		menu.Clear();
		NativeItem office = new NativeItem(L("FHQ_E_O_3", "Агентство"));
		office.Activated += delegate
		{
			menu.Visible = false;
			GssiLog.Write("agency roof: -> office");
			toOffice?.Invoke();
		};
		NativeItem ground = new NativeItem(L("FHQ_E_O_0", "Выйти на землю"));
		ground.Activated += delegate
		{
			menu.Visible = false;
			GssiLog.Write("agency roof: -> ground");
			BusinessKit.MoveSafe(Game.Player.Character, Ground(loc));
		};
		NativeItem garage = new NativeItem(L("FHQ_E_O_2", "Гараж"));
		garage.Activated += delegate
		{
			menu.Visible = false;
			GssiLog.Write("agency roof: -> garage");
			AgencyGarage.RequestFromOffice = true;
		};
		menu.Add(office);
		menu.Add(ground);
		menu.Add(garage);
		menu.Visible = true;
		nextPrompt = Game.GameTime + 800;
	}

	private static void UpdatePadBlip(PlayerState s, Ped me)
	{
		int want = -1;
		if (me.IsInVehicle() && me.CurrentVehicle != null && me.CurrentVehicle.Model.IsHelicopter)
		{
			float best = float.MaxValue;
			foreach (BusinessState b in BusinessKit.All(s, "agency", 4))
			{
				if (b.Location >= 0 && b.Location < 4)
				{
					float d = me.Position.DistanceTo(Helipad[b.Location]);
					if (d < best)
					{
						best = d;
						want = b.Location;
					}
				}
			}
		}
		if (want == padBlipLoc)
		{
			return;
		}
		if (padBlip != null && padBlip.Exists())
		{
			padBlip.Delete();
		}
		padBlip = null;
		padBlipLoc = want;
		if (want >= 0)
		{
			LoadExterior(want);
			padBlip = BlipReg.Make(Helipad[want]);
			padBlip.Sprite = BlipSprite.Helicopter;
			padBlip.Color = BlipColor.White;
			padBlip.Name = "Площадка агентства";
			padBlip.IsShortRange = false;
		}
	}

	internal static void Clear()
	{
		if (menu != null)
		{
			menu.Visible = false;
		}
		if (padBlip != null && padBlip.Exists())
		{
			padBlip.Delete();
		}
		padBlip = null;
		padBlipLoc = -1;
	}
}
