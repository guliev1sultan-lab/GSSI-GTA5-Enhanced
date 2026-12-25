using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal sealed class MocInterior : IDisposable
{
	private sealed class Door
	{
		public Prop P;

		public float Y;

		public float T;

		public bool Open;
	}

	internal const string Ipl = "gr_grdlc_interior_placement_interior_0_grdlc_int_01_milo_";

	internal static readonly Vector3 Probe = new Vector3(1103.5122f, -3000.188f, -39.92914f);

	internal static readonly Vector3 StandardArrival = new Vector3(1103.617f, -3009.279f, -39.92f);

	internal static readonly Vector3 CombinedArrival = new Vector3(1103.548f, -3012.562f, -39.92f);

	internal static readonly Vector3 FrontExit = new Vector3(1103.577f, -2990.219f, -39.92f);

	internal static readonly Vector3 VehicleBay = new Vector3(1103.498f, -2996.4f, -39.92f);

	private readonly OfficeGarageInterior loader = new OfficeGarageInterior();

	private readonly List<Prop> props = new List<Prop>();

	private Prop anchor;

	internal readonly MocCommandCenter Command = new MocCommandCenter();

	private static readonly string[] Scheme = new string[15]
	{
		"w_ol", "w_lg", "w_mu", "w_ol", "w_br", "g_dg", "g_aq", "g_re", "g_mu", "g_ol",
		"g_bl", "b_bk", "b_bl", "b_ol", "b_re"
	};

	private int colour;

	private readonly List<Door> doors = new List<Door>();

	private int moduleCount;

	internal bool Load(PlayerState state)
	{
		Dispose();
		colour = MocCore.Color(state);
		moduleCount = 0;
		doors.Clear();
		if (!loader.Load("gr_grdlc_interior_placement_interior_0_grdlc_int_01_milo_", Probe))
		{
			return false;
		}
		bool flag = MocCore.Bay2(state) == 4;
		Vector3 at = (flag ? new Vector3(1103.5122f, -3009.538f, -39.92914f) : Probe);
		anchor = Spawn("gr_prop_inttruck_anchor", at, collision: true);
		if (anchor == null)
		{
			Dispose();
			return false;
		}
		if (flag)
		{
			if (!AddModule((MocCore.Bay1(state) == 1) ? "gr_prop_inttruck_command_01" : "gr_prop_inttruck_living_01", (MocCore.Bay1(state) == 1) ? "gr_prop_inttruck_light_co_w_ol" : "gr_prop_inttruck_light_li_w_ol", -4f) || !AddModule("gr_prop_inttruck_carmod_01", "gr_prop_inttruck_light_ca_w_ol", 4f))
			{
				Dispose();
				return false;
			}
		}
		else if (!AddModule((MocCore.Bay1(state) == 1) ? "gr_prop_inttruck_command_01" : "gr_prop_inttruck_living_01", (MocCore.Bay1(state) == 1) ? "gr_prop_inttruck_light_co_w_ol" : "gr_prop_inttruck_light_li_w_ol", -10f) || !AddModule(Bay2Model(MocCore.Bay2(state)), Bay2Light(MocCore.Bay2(state)), -2f) || !AddModule(Bay3Model(MocCore.Bay3(state)), Bay3Light(MocCore.Bay3(state)), 6f))
		{
			Dispose();
			return false;
		}
		Command.Place(state);
		GssiLog.Write("moc interior: built bays=" + MocCore.Bay1(state) + "/" + MocCore.Bay2(state) + "/" + MocCore.Bay3(state) + " props=" + props.Count);
		return true;
	}

	internal Vector3 Arrival(PlayerState state)
	{
		return (MocCore.Bay2(state) == 4) ? CombinedArrival : StandardArrival;
	}

	internal static string LightFor(string light, int colour)
	{
		if (!light.EndsWith("_w_ol"))
		{
			return light;
		}
		return light.Substring(0, light.Length - 4) + Scheme[Math.Max(0, Math.Min(14, colour))];
	}

	private void AddDoor(float y)
	{
		Prop prop = Spawn((moduleCount == 0) ? "gr_prop_inttruck_doorblocker" : "gr_prop_inttruck_door_01", anchor.Position, collision: true);
		if (!(prop == null))
		{
			if (moduleCount == 0)
			{
				Function.Call(Hash.ATTACH_ENTITY_TO_ENTITY, prop, anchor, 0, -0.012f, y, -0.071f, 0f, 0f, 0f, false, true, false, false, 2, true);
				return;
			}
			Door door = new Door();
			door.P = prop;
			door.Y = y + 0.015f;
			Door door2 = door;
			doors.Add(door2);
			PlaceDoor(door2);
		}
	}

	private void PlaceDoor(Door d)
	{
		float num = 1.658f + -1.115f * d.T;
		Function.Call(Hash.ATTACH_ENTITY_TO_ENTITY, d.P, anchor, 0, num, d.Y, -0.071f, 0f, 0f, 0f, false, true, false, false, 2, true);
	}

	internal void TickDoors(Ped me)
	{
		if (anchor == null || !anchor.Exists())
		{
			return;
		}
		foreach (Door door in doors)
		{
			if (!(door.P == null) && door.P.Exists())
			{
				Vector3 offsetPosition = anchor.GetOffsetPosition(new Vector3(1.1f, door.Y, 1f));
				bool flag = me.Position.DistanceTo(offsetPosition) < 2.5f;
				if (flag != door.Open)
				{
					door.Open = flag;
					Function.Call(Hash.PLAY_SOUND_FROM_ENTITY, -1, flag ? "Open" : "Close", door.P.Handle, "DLC_GR_Sliding_Door_Sounds", false, 0);
				}
				float num = (door.Open ? 1f : 0f);
				if (Math.Abs(door.T - num) > 0.001f)
				{
					float num2 = 1.7040359f * Game.LastFrameTime;
					door.T = ((door.T < num) ? Math.Min(num, door.T + num2) : Math.Max(num, door.T - num2));
					PlaceDoor(door);
				}
			}
		}
	}

	private bool AddModule(string model, string light, float y)
	{
		AddDoor(y);
		moduleCount++;
		light = LightFor(light, colour);
		Prop prop = Spawn(model, anchor.Position, collision: true);
		if (prop == null)
		{
			return false;
		}
		Attach(prop, y);
		if (!string.IsNullOrEmpty(light))
		{
			Prop prop2 = Spawn(light, anchor.Position, collision: true);
			if (prop2 != null)
			{
				Attach(prop2, y);
			}
		}
		string[] array = ((model == "gr_prop_inttruck_command_01") ? new string[4] { "gr_prop_gr_trailer_monitor_01", "gr_prop_gr_trailer_monitor_02", "gr_prop_gr_trailer_monitor_03", "gr_prop_gr_trailer_tv_02" } : ((model == "gr_prop_inttruck_living_01") ? new string[1] { "gr_prop_gr_trailer_tv" } : new string[0]));
		string[] array2 = array;
		foreach (string name in array2)
		{
			Prop prop3 = Spawn(name, anchor.Position, collision: true);
			if (prop3 != null)
			{
				Attach(prop3, y);
			}
		}
		return true;
	}

	private void Attach(Prop child, float y)
	{
		Function.Call(Hash.ATTACH_ENTITY_TO_ENTITY, child, anchor, 0, 0f, y, 0f, 0f, 0f, 0f, false, true, false, false, 2, true);
	}

	private Prop Spawn(string name, Vector3 at, bool collision)
	{
		Model model = new Model(name);
		if (!model.IsInCdImage || !model.Request(5000))
		{
			GssiLog.Write("moc interior: model unavailable " + name);
			return null;
		}
		try
		{
			Prop prop = World.CreateProp(model, at, Vector3.Zero, dynamic: false, placeOnGround: false);
			if (prop == null || !prop.Exists())
			{
				return null;
			}
			prop.IsPersistent = true;
			prop.IsPositionFrozen = true;
			Function.Call(Hash.SET_ENTITY_COLLISION, prop, collision, true);
			props.Add(prop);
			return prop;
		}
		finally
		{
			model.MarkAsNoLongerNeeded();
		}
	}

	private static string Bay2Model(int bay)
	{
		return bay switch
		{
			0 => "gr_prop_inttruck_living_01",
			3 => "gr_prop_inttruck_gunmod_01",
			_ => "gr_prop_inttruck_empty_02",
		};
	}

	private static string Bay2Light(int bay)
	{
		return bay switch
		{
			0 => "gr_prop_inttruck_light_li_w_ol",
			3 => "gr_prop_inttruck_light_gu_w_ol",
			_ => "gr_prop_inttruck_light_e2",
		};
	}

	private static string Bay3Model(int bay)
	{
		return bay switch
		{
			0 => "gr_prop_inttruck_living_01",
			5 => "gr_prop_inttruck_vehicle_01",
			_ => "gr_prop_inttruck_empty_03",
		};
	}

	private static string Bay3Light(int bay)
	{
		return bay switch
		{
			0 => "gr_prop_inttruck_light_li_w_ol",
			5 => "gr_prop_inttruck_light_ve_w_ol",
			_ => "gr_prop_inttruck_light_e1",
		};
	}

	public void Dispose()
	{
		Command.Remove();
		for (int num = props.Count - 1; num >= 0; num--)
		{
			if (props[num] != null && props[num].Exists())
			{
				props[num].Delete();
			}
		}
		props.Clear();
		anchor = null;
		loader.Dispose();
	}
}
