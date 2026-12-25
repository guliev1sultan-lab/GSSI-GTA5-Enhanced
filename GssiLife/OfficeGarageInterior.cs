using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class OfficeGarageInterior : IDisposable
{
	private string ipl;

	private bool requestedIpl;

	private int interior;

	private bool ready;

	private Prop liftBase;

	private Prop liftPlatform;

	internal int InteriorId => ready ? interior : 0;

	public bool LoadGarage(int office, int module)
	{
		if (!Load(OfficeGarageCatalog.GarageIpl(office, module), OfficeGarageCatalog.GarageProbe(office, module)))
		{
			return false;
		}
		if (liftBase != null && liftBase.Exists() && liftPlatform != null && liftPlatform.Exists())
		{
			return true;
		}
		DeleteLift();
		Vector3 anchor = OfficeGarageCatalog.LiftAnchor(office, module);
		liftBase = CreateLiftPart("imp_prop_ie_carelev01", anchor);
		liftPlatform = CreateLiftPart("imp_prop_ie_carelev02", anchor);
		if (liftBase != null && liftPlatform != null)
		{
			return true;
		}
		GssiLog.Write("office garage lift unavailable: " + ipl);
		Dispose();
		return false;
	}

	public void ApplyStyle(int module, int decor, int lighting, int numbering)
	{
		if (!ready || interior == 0)
		{
			return;
		}
		changed = false;
		for (int i = 1; i <= 4; i++)
		{
			SetEntitySet("Garage_Decor_0" + i, i == decor);
		}
		for (int i = 1; i <= 9; i++)
		{
			SetEntitySet("Lighting_Option0" + i, i == lighting);
		}
		for (int i = 1; i <= 9; i++)
		{
			for (int j = 1; j <= 3; j++)
			{
				SetEntitySet("Numbering_Style0" + i + "_N" + j, i == numbering && j == module + 1);
			}
		}

		if (changed) BusinessKit.RefreshIfLoaded(interior, "office garage");
		GssiLog.Write("office garage style decor " + decor + " lighting " + lighting + " numbering " + numbering + " floor " + (module + 1));
	}

	public void DressClubhouse(int layout, int mural, bool gunLocker, bool bikeShop)
	{
		DressClubhouse(layout, mural, gunLocker, bikeShop, 0, 0);
	}

	public void DressClubhouse(int layout, int mural, bool gunLocker, bool bikeShop, int walls, int hanging)
	{
		DressClubhouse(layout, mural, gunLocker, bikeShop, walls, hanging, 1);
	}

	public void DressClubhouse(int layout, int mural, bool gunLocker, bool bikeShop, int walls, int hanging, int furniture)
	{
		if (!ready || interior == 0)
		{
			return;
		}
		changed = false;
		foreach (string[] item in ClubhouseSets(layout, mural, gunLocker, bikeShop, walls, hanging, furniture))
		{
			SetEntitySet(item[0], item[1] == "1");
		}
		string[] array = new string[7] { "Walls_01", "Walls_02", "Furnishings_01", "Furnishings_02", "Decorative_01", "Decorative_02", "lower_walls_default" };
		foreach (string text in array)
		{
			if (layout == 1 || text != "lower_walls_default")
			{
				Function.Call(Hash.SET_INTERIOR_ENTITY_SET_TINT_INDEX, interior, text, mural + 1);
			}
		}

		string sig = layout + "|" + mural + "|" + gunLocker + "|" + bikeShop + "|" + walls + "|" + hanging + "|" + furniture;
		if (sig != dressed) changed = true;
		dressed = sig;
		LastRefreshed = changed;
		if (changed)
		{
			BusinessKit.RefreshIfLoaded(interior, "clubhouse");
			GssiLog.Write("clubhouse dressed layout " + layout + " mural " + (mural + 1) + " locker " + gunLocker + " shop " + bikeShop + " (refresh)");
		}
	}

	internal static List<string[]> ClubhouseSets(int layout, int mural, bool gunLocker, bool bikeShop)
	{
		return ClubhouseSets(layout, mural, gunLocker, bikeShop, 0, 0);
	}

	internal static List<string[]> ClubhouseSets(int layout, int mural, bool gunLocker, bool bikeShop, int walls, int hanging)
	{
		return ClubhouseSets(layout, mural, gunLocker, bikeShop, walls, hanging, 1);
	}

	internal static List<string[]> ClubhouseSets(int layout, int mural, bool gunLocker, bool bikeShop, int walls, int hanging, int furniture)
	{
		List<string[]> sets = new List<string[]>();
		Action<string, bool> action = delegate(string name, bool on)
		{
			sets.Add(new string[2]
			{
				name,
				on ? "1" : "0"
			});
		};
		action("Walls_02", walls == 1);
		action("Walls_01", walls != 1);
		action("Furnishings_01", furniture != 1);
		action("Furnishings_02", furniture == 1);
		action("Decorative_02", hanging == 1);
		action("Decorative_01", hanging != 1);
		for (int i = 0; i < 9; i++)
		{
			action("Mural_0" + (i + 1), i == mural);
		}
		if (layout == 1)
		{
			action("lower_walls_default", arg2: true);
		}
		action("NO_Gun_Locker", !gunLocker);
		action("Gun_Locker", gunLocker);
		action("NO_MOD_BOOTH", !bikeShop);
		action("Mod_Booth", bikeShop);
		return sets;
	}

	private bool changed;

	private string dressed;

	internal bool LastRefreshed;

	internal bool KeepIpl;

	private void SetEntitySet(string name, bool on)
	{
		bool flag = Function.Call<bool>(Hash.IS_INTERIOR_ENTITY_SET_ACTIVE, interior, name);
		if (on && !flag)
		{
			Function.Call(Hash.ACTIVATE_INTERIOR_ENTITY_SET, interior, name);
			changed = true;
		}
		else if (!on && flag)
		{
			Function.Call(Hash.DEACTIVATE_INTERIOR_ENTITY_SET, interior, name);
			changed = true;
		}
	}

	internal bool Sets(Action<Action<string, bool>> fill)
	{
		if (!ready || interior == 0) return false;
		changed = false;
		fill(SetEntitySet);
		return changed;
	}

	public bool LoadWorkshop(int office)
	{
		return Load(OfficeGarageCatalog.WorkshopIpl(office), OfficeGarageCatalog.WorkshopProbe(office));
	}

	internal bool Load(string name, Vector3 probe)
	{
		if (ready && ipl == name && Function.Call<bool>(Hash.IS_INTERIOR_READY, interior))
		{
			return true;
		}
		Dispose();
		ipl = name;
		requestedIpl = !Function.Call<bool>(Hash.IS_IPL_ACTIVE, name);
		if (requestedIpl)
		{
			Function.Call(Hash.REQUEST_IPL, name);
		}
		if (WaitInterior(probe, 3000))
		{
			return true;
		}
		Ped character = Game.Player.Character;
		if (character != null && character.Exists() && !character.IsDead && !character.IsInVehicle())
		{
			bool flag = Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT);
			if (!flag)
			{
				Screen.FadeOut(300);
				Script.Wait(350);
			}
			Vector3 position = character.Position;
			character.IsPositionFrozen = true;
			character.Position = probe;
			bool flag2 = WaitInterior(probe, 5000);
			if (!flag2)
			{
				character.Position = position;
			}
			character.IsPositionFrozen = false;
			if (!flag)
			{
				Screen.FadeIn(400);
			}
			GssiLog.Write("interior " + name + (flag2 ? " loaded after moving the player to it" : " still unavailable after moving the player to it"));
			if (flag2)
			{
				return true;
			}
		}
		GssiLog.Write("interior unavailable: " + name);
		Dispose();
		return false;
	}

	private bool WaitInterior(Vector3 probe, int ms)
	{
		int gameTime = Game.GameTime;
		while (Game.GameTime - gameTime < ms)
		{
			if (interior == 0)
			{
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, probe.X, probe.Y, probe.Z);
				interior = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, probe.X, probe.Y, probe.Z);
				if (interior != 0)
				{
					BusinessKit.EnableOnce(interior, probe);
				}
			}
			if (interior != 0 && Function.Call<bool>(Hash.IS_INTERIOR_READY, interior))
			{
				ready = true;
				return true;
			}
			Script.Wait(50);
		}
		return false;
	}

	public bool TryGetArrival(Vector3 marker, out Vector3 arrival)
	{
		arrival = Vector3.Zero;
		if (!ready)
		{
			return false;
		}
		int gameTime = Game.GameTime;
		while (Game.GameTime - gameTime < 2000)
		{
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, marker.X, marker.Y, marker.Z);
			using (OutputArgument outputArgument = new OutputArgument())
			{
				if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, marker.X, marker.Y, marker.Z + 1.7f, outputArgument, false, false))
				{
					float result = outputArgument.GetResult<float>();
					if (Math.Abs(result - marker.Z) <= 1.5f)
					{
						arrival = new Vector3(marker.X, marker.Y, result + 0.1f);
						return true;
					}
				}
			}
			Script.Wait(50);
		}
		return false;
	}

	public void Dispose()
	{
		DeleteLift();
		if (interior != 0)
		{
			BusinessKit.Unpin(interior);
		}

		Ped who = Game.Player.Character;
		bool underPlayer = interior != 0 && who != null && who.Exists() && Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, who) == interior;
		if (requestedIpl && ipl != null && !KeepIpl && !underPlayer)
		{
			Function.Call(Hash.REMOVE_IPL, ipl);
		}
		interior = 0;
		ipl = null;
		requestedIpl = false;
		ready = false;
	}

	private static Prop CreateLiftPart(string name, Vector3 anchor)
	{
		Model model = new Model(name);
		if (!model.IsInCdImage || !model.Request(3000))
		{
			return null;
		}
		try
		{
			Prop prop = World.CreateProp(model, anchor, dynamic: true, placeOnGround: false);
			if (prop == null || !prop.Exists())
			{
				return null;
			}
			prop.IsPositionFrozen = true;
			return prop;
		}
		finally
		{
			model.MarkAsNoLongerNeeded();
		}
	}

	private void DeleteLift()
	{
		if (liftPlatform != null && liftPlatform.Exists())
		{
			liftPlatform.Delete();
		}
		if (liftBase != null && liftBase.Exists())
		{
			liftBase.Delete();
		}
		liftPlatform = null;
		liftBase = null;
	}
}
