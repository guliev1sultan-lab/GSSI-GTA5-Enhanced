using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace GssiLife;

public static class StateStore
{
	private static string Escape(string value)
	{
		return Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? ""));
	}

	private static string Unescape(string value)
	{
		return Encoding.UTF8.GetString(Convert.FromBase64String(value));
	}

	public static void SaveAtomic(string path, PlayerState state)
	{
		string directoryName = Path.GetDirectoryName(path);
		if (!string.IsNullOrEmpty(directoryName))
		{
			Directory.CreateDirectory(directoryName);
		}
		string text = path + ".tmp";
		string destinationBackupFileName = path + ".bak";
		using (StreamWriter streamWriter = new StreamWriter(text, append: false, Encoding.UTF8))
		{
			streamWriter.WriteLine("version=" + 1.ToString(CultureInfo.InvariantCulture));
			streamWriter.WriteLine("protagonist=" + Escape(state.Protagonist));
			streamWriter.WriteLine("cash=" + state.Cash.ToString(CultureInfo.InvariantCulture));
			streamWriter.WriteLine("bank=" + state.Bank.ToString(CultureInfo.InvariantCulture));
			foreach (BusinessState value in state.Businesses.Values)
			{
				streamWriter.WriteLine(string.Join("|", "business", Escape(value.Id), Escape(value.Category), value.Owned ? "1" : "0", value.Active ? "1" : "0", value.Location.ToString(CultureInfo.InvariantCulture), value.Safe.ToString(CultureInfo.InvariantCulture), value.Supplies.ToString(CultureInfo.InvariantCulture), value.Stock.ToString(CultureInfo.InvariantCulture), value.Staff.ToString(CultureInfo.InvariantCulture), value.EquipmentLevel.ToString(CultureInfo.InvariantCulture), value.SecurityLevel.ToString(CultureInfo.InvariantCulture), value.InteriorStyle.ToString(CultureInfo.InvariantCulture), value.Decor.ToString(CultureInfo.InvariantCulture), value.GarageLevel.ToString(CultureInfo.InvariantCulture), value.PersonalQuarters ? "1" : "0", value.PaidPrice.ToString(CultureInfo.InvariantCulture)));
			}
			foreach (KeyValuePair<string, string> datum in state.Data)
			{
				streamWriter.WriteLine("data|" + Escape(datum.Key) + "|" + Escape(datum.Value));
			}
		}
		if (File.Exists(path))
		{
			File.Replace(text, path, destinationBackupFileName, ignoreMetadataErrors: true);
		}
		else
		{
			File.Move(text, path);
		}
	}

	public static PlayerState LoadSafe(string path)
	{
		try
		{
			return Load(path);
		}
		catch (Exception ex)
		{
			GssiLog.Write("state.azl is broken (" + ex.Message + "): trying state.azl.bak");
		}
		try
		{
			if (File.Exists(path))
			{
				File.Move(path, path + ".broken-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture));
			}
		}
		catch (Exception ex2)
		{
			GssiLog.Write("state.azl rename failed: " + ex2.Message);
		}
		foreach (string suffix in new string[2] { ".bak", ".tmp" })
		{
			string alt = path + suffix;
			if (!File.Exists(alt))
			{
				continue;
			}
			try
			{
				PlayerState restored = Load(alt);
				GssiLog.Write("state restored from state.azl" + suffix);
				return restored;
			}
			catch (Exception ex3)
			{
				GssiLog.Write("state.azl" + suffix + " is broken too: " + ex3.Message);
			}
		}
		GssiLog.Write("state.azl unusable: starting with a clean state");
		return new PlayerState();
	}

	public static PlayerState Load(string path)
	{
		PlayerState playerState = new PlayerState();
		if (!File.Exists(path))
		{
			return playerState;
		}
		string[] array = File.ReadAllLines(path);
		foreach (string text in array)
		{
			if (text.StartsWith("protagonist="))
			{
				playerState.Protagonist = Unescape(text.Substring(12));
			}
			else if (text.StartsWith("cash="))
			{
				playerState.Cash = long.Parse(text.Substring(5), CultureInfo.InvariantCulture);
			}
			else if (text.StartsWith("bank="))
			{
				playerState.SetBankFromFile(long.Parse(text.Substring(5), CultureInfo.InvariantCulture));
			}
			else if (text.StartsWith("data|"))
			{
				string[] array2 = text.Split('|');
				if (array2.Length == 3)
				{
					playerState.Data[Unescape(array2[1])] = Unescape(array2[2]);
				}
			}
			else if (text.StartsWith("business|"))
			{
				string[] array3 = text.Split('|');
				if (array3.Length != 16 && array3.Length != 17)
				{
					throw new InvalidDataException("Invalid business row");
				}
				BusinessState businessState = playerState.Business(Unescape(array3[1]));
				businessState.Category = Unescape(array3[2]);
				businessState.Owned = array3[3] == "1";
				businessState.Active = array3[4] == "1";
				businessState.Location = int.Parse(array3[5], CultureInfo.InvariantCulture);
				businessState.Safe = long.Parse(array3[6], CultureInfo.InvariantCulture);
				businessState.Supplies = int.Parse(array3[7], CultureInfo.InvariantCulture);
				businessState.Stock = int.Parse(array3[8], CultureInfo.InvariantCulture);
				businessState.Staff = int.Parse(array3[9], CultureInfo.InvariantCulture);
				businessState.EquipmentLevel = int.Parse(array3[10], CultureInfo.InvariantCulture);
				businessState.SecurityLevel = int.Parse(array3[11], CultureInfo.InvariantCulture);
				businessState.InteriorStyle = int.Parse(array3[12], CultureInfo.InvariantCulture);
				businessState.Decor = int.Parse(array3[13], CultureInfo.InvariantCulture);
				businessState.GarageLevel = int.Parse(array3[14], CultureInfo.InvariantCulture);
				businessState.PersonalQuarters = array3[15] == "1";
				businessState.PaidPrice = ((array3.Length > 16) ? long.Parse(array3[16], CultureInfo.InvariantCulture) : 0);
			}
		}
		return playerState;
	}
}
