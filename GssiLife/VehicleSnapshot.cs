using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text;
using GTA;
using GTA.Math;

namespace GssiLife;

public sealed class VehicleSnapshot
{
	public int ModelHash;

	public string Plate = "";

	public int Primary;

	public int Secondary;

	public int Pearl;

	public int WheelColor;

	public int WheelType = -1;

	public int WindowTint = -1;

	public int Livery = -1;

	public bool Turbo;

	public bool Xenon;

	public bool NeonL;

	public bool NeonR;

	public bool NeonF;

	public bool NeonB;

	public int NeonR8;

	public int NeonG8;

	public int NeonB8;

	public readonly Dictionary<int, int> Mods = new Dictionary<int, int>();

	private static readonly VehicleModType[] AllMods = (VehicleModType[])Enum.GetValues(typeof(VehicleModType));

	public static VehicleSnapshot Capture(Vehicle v)
	{
		VehicleSnapshot vehicleSnapshot = new VehicleSnapshot();
		vehicleSnapshot.ModelHash = v.Model.Hash;
		vehicleSnapshot.Plate = v.Mods.LicensePlate ?? "";
		vehicleSnapshot.Primary = (int)v.Mods.PrimaryColor;
		vehicleSnapshot.Secondary = (int)v.Mods.SecondaryColor;
		vehicleSnapshot.Pearl = (int)v.Mods.PearlescentColor;
		vehicleSnapshot.WheelColor = (int)v.Mods.RimColor;
		vehicleSnapshot.WheelType = (int)v.Mods.WheelType;
		vehicleSnapshot.WindowTint = (int)v.Mods.WindowTint;
		vehicleSnapshot.Livery = v.Mods.Livery;
		vehicleSnapshot.Turbo = v.Mods[VehicleToggleModType.Turbo].IsInstalled;
		vehicleSnapshot.Xenon = v.Mods[VehicleToggleModType.XenonHeadlights].IsInstalled;
		vehicleSnapshot.NeonL = v.Mods.IsNeonLightsOn(VehicleNeonLight.Left);
		vehicleSnapshot.NeonR = v.Mods.IsNeonLightsOn(VehicleNeonLight.Right);
		vehicleSnapshot.NeonF = v.Mods.IsNeonLightsOn(VehicleNeonLight.Front);
		vehicleSnapshot.NeonB = v.Mods.IsNeonLightsOn(VehicleNeonLight.Back);
		Color neonLightsColor = v.Mods.NeonLightsColor;
		vehicleSnapshot.NeonR8 = neonLightsColor.R;
		vehicleSnapshot.NeonG8 = neonLightsColor.G;
		vehicleSnapshot.NeonB8 = neonLightsColor.B;
		VehicleModType[] allMods = AllMods;
		foreach (VehicleModType vehicleModType in allMods)
		{
			int index = v.Mods[vehicleModType].Index;
			if (index >= 0)
			{
				vehicleSnapshot.Mods[(int)vehicleModType] = index;
			}
		}
		return vehicleSnapshot;
	}

	public void Apply(Vehicle v)
	{
		v.Mods.InstallModKit();
		if (WheelType >= 0)
		{
			v.Mods.WheelType = (VehicleWheelType)WheelType;
		}
		foreach (KeyValuePair<int, int> mod in Mods)
		{
			VehicleMod vehicleMod = v.Mods[(VehicleModType)mod.Key];
			if (vehicleMod.Count > 0)
			{
				vehicleMod.Index = Math.Min(mod.Value, vehicleMod.Count - 1);
			}
		}
		v.Mods.PrimaryColor = (VehicleColor)Primary;
		v.Mods.SecondaryColor = (VehicleColor)Secondary;
		v.Mods.PearlescentColor = (VehicleColor)Pearl;
		v.Mods.RimColor = (VehicleColor)WheelColor;
		if (WindowTint >= 0)
		{
			v.Mods.WindowTint = (VehicleWindowTint)WindowTint;
		}
		if (Livery >= 0)
		{
			v.Mods.Livery = Livery;
		}
		v.Mods[VehicleToggleModType.Turbo].IsInstalled = Turbo;
		v.Mods[VehicleToggleModType.XenonHeadlights].IsInstalled = Xenon;
		v.Mods.SetNeonLightsOn(VehicleNeonLight.Left, NeonL);
		v.Mods.SetNeonLightsOn(VehicleNeonLight.Right, NeonR);
		v.Mods.SetNeonLightsOn(VehicleNeonLight.Front, NeonF);
		v.Mods.SetNeonLightsOn(VehicleNeonLight.Back, NeonB);
		v.Mods.NeonLightsColor = Color.FromArgb(255, NeonR8, NeonG8, NeonB8);
		if (!string.IsNullOrEmpty(Plate))
		{
			v.Mods.LicensePlate = Plate;
		}
	}

	private static string I(int x)
	{
		return x.ToString(CultureInfo.InvariantCulture);
	}

	public string Serialize()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("m=").Append(I(ModelHash)).Append(";p=")
			.Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(Plate)))
			.Append(";c=")
			.Append(I(Primary))
			.Append(',')
			.Append(I(Secondary))
			.Append(',')
			.Append(I(Pearl))
			.Append(',')
			.Append(I(WheelColor))
			.Append(";w=")
			.Append(I(WheelType))
			.Append(";t=")
			.Append(I(WindowTint))
			.Append(";l=")
			.Append(I(Livery))
			.Append(";f=")
			.Append(Turbo ? '1' : '0')
			.Append(Xenon ? '1' : '0')
			.Append(NeonL ? '1' : '0')
			.Append(NeonR ? '1' : '0')
			.Append(NeonF ? '1' : '0')
			.Append(NeonB ? '1' : '0')
			.Append(";n=")
			.Append(I(NeonR8))
			.Append(',')
			.Append(I(NeonG8))
			.Append(',')
			.Append(I(NeonB8));
		foreach (KeyValuePair<int, int> mod in Mods)
		{
			stringBuilder.Append(";o").Append(I(mod.Key)).Append('=')
				.Append(I(mod.Value));
		}
		return stringBuilder.ToString();
	}

	public static VehicleSnapshot Deserialize(string text)
	{
		VehicleSnapshot vehicleSnapshot = new VehicleSnapshot();
		string[] array = text.Split(';');
		foreach (string text2 in array)
		{
			int num = text2.IndexOf('=');
			if (num <= 0)
			{
				continue;
			}
			string text3 = text2.Substring(0, num);
			string text4 = text2.Substring(num + 1);
			switch (text3)
			{
			case "m":
				vehicleSnapshot.ModelHash = int.Parse(text4, CultureInfo.InvariantCulture);
				break;
			case "p":
				vehicleSnapshot.Plate = Encoding.UTF8.GetString(Convert.FromBase64String(text4));
				break;
			case "c":
			{
				string[] array3 = text4.Split(',');
				vehicleSnapshot.Primary = int.Parse(array3[0]);
				vehicleSnapshot.Secondary = int.Parse(array3[1]);
				vehicleSnapshot.Pearl = int.Parse(array3[2]);
				vehicleSnapshot.WheelColor = int.Parse(array3[3]);
				break;
			}
			case "w":
				vehicleSnapshot.WheelType = int.Parse(text4);
				break;
			case "t":
				vehicleSnapshot.WindowTint = int.Parse(text4);
				break;
			case "l":
				vehicleSnapshot.Livery = int.Parse(text4);
				break;
			case "f":
				vehicleSnapshot.Turbo = text4[0] == '1';
				vehicleSnapshot.Xenon = text4[1] == '1';
				vehicleSnapshot.NeonL = text4[2] == '1';
				vehicleSnapshot.NeonR = text4[3] == '1';
				vehicleSnapshot.NeonF = text4[4] == '1';
				vehicleSnapshot.NeonB = text4[5] == '1';
				break;
			case "n":
			{
				string[] array2 = text4.Split(',');
				vehicleSnapshot.NeonR8 = int.Parse(array2[0]);
				vehicleSnapshot.NeonG8 = int.Parse(array2[1]);
				vehicleSnapshot.NeonB8 = int.Parse(array2[2]);
				break;
			}
			default:
				if (text3.StartsWith("o"))
				{
					vehicleSnapshot.Mods[int.Parse(text3.Substring(1))] = int.Parse(text4);
				}
				break;
			}
		}
		return vehicleSnapshot;
	}

	public Vehicle Spawn(Vector3 pos, float heading)
	{
		Model model = new Model(ModelHash);
		if (!model.IsInCdImage || !model.Request(4000))
		{
			return null;
		}
		Vehicle vehicle = World.CreateVehicle(model, pos, heading);
		model.MarkAsNoLongerNeeded();
		if (vehicle == null)
		{
			return null;
		}
		Apply(vehicle);
		return vehicle;
	}
}
