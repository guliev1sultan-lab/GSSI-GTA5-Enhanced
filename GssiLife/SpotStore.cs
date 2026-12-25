using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace GssiLife;

public static class SpotStore
{
	public static Dictionary<string, float[]> Load(string file)
	{
		Dictionary<string, float[]> dictionary = new Dictionary<string, float[]>(StringComparer.OrdinalIgnoreCase);
		if (!File.Exists(file))
		{
			return dictionary;
		}
		string[] array = File.ReadAllLines(file);
		foreach (string text in array)
		{
			int num = text.IndexOf('=');
			if (num <= 0)
			{
				continue;
			}
			string[] array2 = text.Substring(num + 1).Split(',');
			if (array2.Length == 4)
			{
				float[] array3 = new float[4];
				bool flag = true;
				for (int j = 0; j < 4; j++)
				{
					flag &= float.TryParse(array2[j].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out array3[j]);
				}
				if (flag)
				{
					dictionary[text.Substring(0, num).Trim()] = array3;
				}
			}
		}
		return dictionary;
	}

	public static void Save(string file, Dictionary<string, float[]> spots)
	{
		List<string> list = new List<string>();
		foreach (KeyValuePair<string, float[]> spot in spots)
		{
			list.Add(spot.Key + "=" + string.Join(",", Array.ConvertAll(spot.Value, (float x) => x.ToString("0.00", CultureInfo.InvariantCulture))));
		}
		File.WriteAllLines(file, list.ToArray());
	}
}
