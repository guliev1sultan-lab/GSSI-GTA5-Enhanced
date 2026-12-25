using System.Runtime.Serialization;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;

namespace GSSI.Property;

[DataContract]
public class VehicleData
{
	[DataMember(Order = 0)]
	public int Model;

	[DataMember(Order = 1)]
	public int Primary;

	[DataMember(Order = 1)]
	public int Secondary;

	[DataMember(Order = 1)]
	public int Pearl;

	[DataMember(Order = 1)]
	public int WheelColor;

	[DataMember(Order = 1)]
	public int Interior;

	[DataMember(Order = 1)]
	public int Dashboard;

	[DataMember(Order = 2)]
	public bool CustomPrimary;

	[DataMember(Order = 2)]
	public bool CustomSecondary;

	[DataMember(Order = 3)]
	public int[] PrimaryRgb = new int[3];

	[DataMember(Order = 3)]
	public int[] SecondaryRgb = new int[3];

	[DataMember(Order = 4)]
	public int WheelType;

	[DataMember(Order = 4)]
	public int Livery = -1;

	[DataMember(Order = 4)]
	public int WindowTint;

	[DataMember(Order = 4)]
	public int PlateIndex;

	[DataMember(Order = 5)]
	public string Plate;

	[DataMember(Order = 6)]
	public int[] Mods = new int[50];

	[DataMember(Order = 7)]
	public bool[] Toggles = new bool[6];

	[DataMember(Order = 8)]
	public bool CustomTyres;

	[DataMember(Order = 8)]
	public bool CustomTyresRear;

	[DataMember(Order = 9)]
	public bool[] Neon = new bool[4];

	[DataMember(Order = 10)]
	public int[] NeonRgb = new int[3];

	[DataMember(Order = 10)]
	public int[] SmokeRgb = new int[3];

	[DataMember(Order = 11)]
	public bool[] Extras = new bool[15];

	[DataMember(Order = 12)]
	public int XenonColor = 255;

	[DataMember(Order = 13)]
	public string Name;

	public static VehicleData From(Vehicle v)
	{
		VehicleData vehicleData = new VehicleData
		{
			Model = v.Model.Hash,
			Name = v.DisplayName
		};
		OutputArgument outputArgument = new OutputArgument();
		OutputArgument outputArgument2 = new OutputArgument();
		Function.Call(Hash.GET_VEHICLE_COLOURS, v, outputArgument, outputArgument2);
		vehicleData.Primary = outputArgument.GetResult<int>();
		vehicleData.Secondary = outputArgument2.GetResult<int>();
		outputArgument = new OutputArgument();
		outputArgument2 = new OutputArgument();
		Function.Call(Hash.GET_VEHICLE_EXTRA_COLOURS, v, outputArgument, outputArgument2);
		vehicleData.Pearl = outputArgument.GetResult<int>();
		vehicleData.WheelColor = outputArgument2.GetResult<int>();
		outputArgument = new OutputArgument();
		Function.Call(Hash.GET_VEHICLE_EXTRA_COLOUR_5, v, outputArgument);
		vehicleData.Interior = outputArgument.GetResult<int>();
		outputArgument = new OutputArgument();
		Function.Call(Hash.GET_VEHICLE_EXTRA_COLOUR_6, v, outputArgument);
		vehicleData.Dashboard = outputArgument.GetResult<int>();
		vehicleData.CustomPrimary = Function.Call<bool>(Hash.GET_IS_VEHICLE_PRIMARY_COLOUR_CUSTOM, v);
		vehicleData.CustomSecondary = Function.Call<bool>(Hash.GET_IS_VEHICLE_SECONDARY_COLOUR_CUSTOM, v);
		if (vehicleData.CustomPrimary)
		{
			vehicleData.PrimaryRgb = Rgb(Hash.GET_VEHICLE_CUSTOM_PRIMARY_COLOUR, v);
		}
		if (vehicleData.CustomSecondary)
		{
			vehicleData.SecondaryRgb = Rgb(Hash.GET_VEHICLE_CUSTOM_SECONDARY_COLOUR, v);
		}
		vehicleData.WheelType = Function.Call<int>(Hash.GET_VEHICLE_WHEEL_TYPE, v);
		vehicleData.Livery = Function.Call<int>(Hash.GET_VEHICLE_LIVERY, v);
		vehicleData.WindowTint = Function.Call<int>(Hash.GET_VEHICLE_WINDOW_TINT, v);
		vehicleData.PlateIndex = Function.Call<int>(Hash.GET_VEHICLE_NUMBER_PLATE_TEXT_INDEX, v);
		vehicleData.Plate = Function.Call<string>(Hash.GET_VEHICLE_NUMBER_PLATE_TEXT, v);
		Function.Call(Hash.SET_VEHICLE_MOD_KIT, v, 0);
		for (int i = 0; i < 50; i++)
		{
			vehicleData.Mods[i] = Function.Call<int>(Hash.GET_VEHICLE_MOD, v, i);
		}
		for (int j = 0; j < 6; j++)
		{
			vehicleData.Toggles[j] = Function.Call<bool>(Hash.IS_TOGGLE_MOD_ON, v, 17 + j);
		}
		vehicleData.CustomTyres = Function.Call<bool>(Hash.GET_VEHICLE_MOD_VARIATION, v, 23);
		vehicleData.CustomTyresRear = Function.Call<bool>(Hash.GET_VEHICLE_MOD_VARIATION, v, 24);
		for (int k = 0; k < 4; k++)
		{
			vehicleData.Neon[k] = Function.Call<bool>(Hash.GET_VEHICLE_NEON_ENABLED, v, k);
		}
		vehicleData.NeonRgb = Rgb(Hash.GET_VEHICLE_NEON_COLOUR, v);
		vehicleData.SmokeRgb = Rgb(Hash.GET_VEHICLE_TYRE_SMOKE_COLOR, v);
		for (int l = 1; l < 15; l++)
		{
			vehicleData.Extras[l] = Function.Call<bool>(Hash.DOES_EXTRA_EXIST, v, l) && Function.Call<bool>(Hash.IS_VEHICLE_EXTRA_TURNED_ON, v, l);
		}
		vehicleData.XenonColor = Function.Call<int>(Hash.GET_VEHICLE_XENON_LIGHT_COLOR_INDEX, v);
		return vehicleData;
	}

	private static int[] Rgb(Hash h, Vehicle v)
	{
		OutputArgument outputArgument = new OutputArgument();
		OutputArgument outputArgument2 = new OutputArgument();
		OutputArgument outputArgument3 = new OutputArgument();
		Function.Call(h, v, outputArgument, outputArgument2, outputArgument3);
		return new int[3]
		{
			outputArgument.GetResult<int>(),
			outputArgument2.GetResult<int>(),
			outputArgument3.GetResult<int>()
		};
	}

	public Vehicle Spawn(Vector3 pos, float heading)
	{
		Model m = new Model(Model);
		if (!GSSI.Core.Spawn.Known(m) || !m.IsVehicle || !GSSI.Core.Spawn.Load(m, 3000))
		{
			return null;
		}
		Vehicle vehicle = GSSI.Core.Spawn.Vehicle(m, pos, heading);
		m.MarkAsNoLongerNeeded();
		if (vehicle == null || !vehicle.Exists())
		{
			return null;
		}
		Apply(vehicle);
		return vehicle;
	}

	public void Apply(Vehicle v)
	{
		Function.Call(Hash.SET_VEHICLE_MOD_KIT, v, 0);
		Function.Call(Hash.SET_VEHICLE_WHEEL_TYPE, v, WheelType);
		for (int i = 0; i < 50; i++)
		{
			if (Mods == null)
			{
				break;
			}
			if (i >= Mods.Length)
			{
				break;
			}
			if (i < 17 || i > 22)
			{
				bool flag = i switch
				{
					24 => CustomTyresRear,
					23 => CustomTyres,
					_ => false,
				};
				if (Mods[i] >= 0)
				{
					Function.Call(Hash.SET_VEHICLE_MOD, v, i, Mods[i], flag);
				}
				else
				{
					Function.Call(Hash.REMOVE_VEHICLE_MOD, v, i);
				}
			}
		}
		for (int j = 0; j < 6; j++)
		{
			if (Toggles == null)
			{
				break;
			}
			if (j >= Toggles.Length)
			{
				break;
			}
			Function.Call(Hash.TOGGLE_VEHICLE_MOD, v, 17 + j, Toggles[j]);
		}
		Function.Call(Hash.SET_VEHICLE_COLOURS, v, Primary, Secondary);
		Function.Call(Hash.SET_VEHICLE_EXTRA_COLOURS, v, Pearl, WheelColor);
		Function.Call(Hash.SET_VEHICLE_EXTRA_COLOUR_5, v, Interior);
		Function.Call(Hash.SET_VEHICLE_EXTRA_COLOUR_6, v, Dashboard);
		if (CustomPrimary && PrimaryRgb != null)
		{
			Function.Call(Hash.SET_VEHICLE_CUSTOM_PRIMARY_COLOUR, v, PrimaryRgb[0], PrimaryRgb[1], PrimaryRgb[2]);
		}
		if (CustomSecondary && SecondaryRgb != null)
		{
			Function.Call(Hash.SET_VEHICLE_CUSTOM_SECONDARY_COLOUR, v, SecondaryRgb[0], SecondaryRgb[1], SecondaryRgb[2]);
		}
		if (Livery >= 0)
		{
			Function.Call(Hash.SET_VEHICLE_LIVERY, v, Livery);
		}
		Function.Call(Hash.SET_VEHICLE_WINDOW_TINT, v, WindowTint);
		Function.Call(Hash.SET_VEHICLE_NUMBER_PLATE_TEXT_INDEX, v, PlateIndex);
		if (!string.IsNullOrEmpty(Plate))
		{
			Function.Call(Hash.SET_VEHICLE_NUMBER_PLATE_TEXT, v, Plate);
		}
		for (int k = 0; k < 4; k++)
		{
			if (Neon == null)
			{
				break;
			}
			if (k >= Neon.Length)
			{
				break;
			}
			Function.Call(Hash.SET_VEHICLE_NEON_ENABLED, v, k, Neon[k]);
		}
		if (NeonRgb != null)
		{
			Function.Call(Hash.SET_VEHICLE_NEON_COLOUR, v, NeonRgb[0], NeonRgb[1], NeonRgb[2]);
		}
		if (SmokeRgb != null)
		{
			Function.Call(Hash.SET_VEHICLE_TYRE_SMOKE_COLOR, v, SmokeRgb[0], SmokeRgb[1], SmokeRgb[2]);
		}
		for (int l = 1; l < 15; l++)
		{
			if (Extras == null)
			{
				break;
			}
			if (l >= Extras.Length)
			{
				break;
			}
			if (Function.Call<bool>(Hash.DOES_EXTRA_EXIST, v, l))
			{
				Function.Call(Hash.SET_VEHICLE_EXTRA, v, l, !Extras[l]);
			}
		}
		if (XenonColor != 255)
		{
			Function.Call(Hash.SET_VEHICLE_XENON_LIGHT_COLOR_INDEX, v, XenonColor);
		}
		Function.Call(Hash.SET_VEHICLE_DIRT_LEVEL, v, 0f);
	}
}
