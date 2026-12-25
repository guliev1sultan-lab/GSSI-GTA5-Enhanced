using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class MoneyFrontStaff
{
	private readonly string category;

	private readonly Ped[] staff = new Ped[2];

	private int nextCheck;

	private bool purged;

	internal MoneyFrontStaff(string businessCategory)
	{
		category = businessCategory;
	}

	private Vector3 Spot(int i)
	{
		if (category == "carwash")
		{
			return (i == 0) ? new Vector3(23.7195f, -1397.5841f, -74.395f) : new Vector3(15.15f, -1392.778f, -73.9875f);
		}
		if (category == "smoke_on_the_water")
		{
			return (i == 0) ? new Vector3(-1158.035f, -1539.609f, -49.98915f) : new Vector3(-1162.75f, -1543.295f, -49.5f);
		}
		return (i == 0) ? new Vector3(-1162.475f, -1538.334f, -48.98915f) : new Vector3(-1158.132f, -1541.413f, -49.62f);
	}

	private float Heading(int i)
	{
		if (category == "carwash")
		{
			return (i == 0) ? 0f : 180f;
		}
		if (category == "smoke_on_the_water")
		{
			return (i == 0) ? 110f : (-14.75f);
		}
		return (i == 0) ? (-90f) : 90f;
	}

	private string Scenario(int i)
	{
		if (category == "carwash")
		{
			return (i == 0) ? "WORLD_HUMAN_CLIPBOARD" : "WORLD_HUMAN_STAND_MOBILE";
		}
		if (category == "smoke_on_the_water")
		{
			return (i == 0) ? "WORLD_HUMAN_STAND_MOBILE" : "PROP_HUMAN_SEAT_CHAIR_MP_PLAYER";
		}
		return (i == 0) ? "WORLD_HUMAN_STAND_MOBILE" : "WORLD_HUMAN_DRINKING";
	}

	internal void Tick(int interior)
	{
		if (SimpleBiz.Is(category)) return;
		int gameTime = Game.GameTime;
		if (gameTime < nextCheck)
		{
			return;
		}
		nextCheck = gameTime + 2000;
		for (int i = 0; i < staff.Length; i++)
		{
			if (!(staff[i] != null) || !staff[i].Exists() || staff[i].IsDead)
			{
				PropertyStaff.Delete(ref staff[i]);
				Vector3 point = Spot(i);
				if (!purged && Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, point.X, point.Y, point.Z + 1f) == interior)
				{
					purged = true;
					BusinessKit.PurgeModelNear("ig_raf", Spot(0), 60f, staff);
				}
				if (Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, point.X, point.Y, point.Z + 1f) == interior)
				{
					string name = ((i == 0) ? "ig_raf" : ((category == "smoke_on_the_water") ? "s_m_y_weed_01" : "s_m_y_busboy_01"));
					string fallback = ((i == 0) ? "s_m_m_highsec_01" : ((category == "carwash") ? "s_m_y_xmech_02" : "s_m_y_busboy_01"));
					staff[i] = PropertyStaff.Spawn(name, fallback, point, Heading(i), Scenario(i));
				}
			}
		}
	}

	internal void Clear()
	{
		for (int i = 0; i < staff.Length; i++)
		{
			PropertyStaff.Delete(ref staff[i]);
		}
		nextCheck = 0;
		purged = false;
	}
}
