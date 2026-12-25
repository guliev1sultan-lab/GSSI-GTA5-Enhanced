using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GssiLife;

internal static class MiniJson
{
	internal static object Parse(string s)
	{
		int i = 0;
		return Value(s, ref i);
	}

	private static void Ws(string s, ref int i)
	{
		while (i < s.Length && char.IsWhiteSpace(s[i]))
		{
			i++;
		}
	}

	private static object Value(string s, ref int i)
	{
		Ws(s, ref i);
		if (i >= s.Length)
		{
			return null;
		}
		switch (s[i])
		{
		case '{':
		{
			Dictionary<string, object> dictionary = new Dictionary<string, object>();
			i++;
			while (true)
			{
				bool flag = true;
				Ws(s, ref i);
				if (s[i] == '}')
				{
					i++;
					return dictionary;
				}
				string key = Str(s, ref i);
				Ws(s, ref i);
				i++;
				dictionary[key] = Value(s, ref i);
				Ws(s, ref i);
				if (s[i] != ',')
				{
					break;
				}
				i++;
			}
			i++;
			return dictionary;
		}
		case '[':
		{
			List<object> list = new List<object>();
			i++;
			while (true)
			{
				bool flag = true;
				Ws(s, ref i);
				if (s[i] == ']')
				{
					i++;
					return list;
				}
				list.Add(Value(s, ref i));
				Ws(s, ref i);
				if (s[i] != ',')
				{
					break;
				}
				i++;
			}
			i++;
			return list;
		}
		case '"':
			return Str(s, ref i);
		default:
		{
			if (s.Substring(i).StartsWith("true"))
			{
				i += 4;
				return true;
			}
			if (s.Substring(i).StartsWith("false"))
			{
				i += 5;
				return false;
			}
			if (s.Substring(i).StartsWith("null"))
			{
				i += 4;
				return null;
			}
			int num = i;
			while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0)
			{
				i++;
			}
			double.TryParse(s.Substring(num, i - num), NumberStyles.Float, CultureInfo.InvariantCulture, out var result);
			return result;
		}
		}
	}

	private static string Str(string s, ref int i)
	{
		StringBuilder stringBuilder = new StringBuilder();
		i++;
		while (i < s.Length && s[i] != '"')
		{
			if (s[i] == '\\' && i + 1 < s.Length)
			{
				i++;
				stringBuilder.Append((s[i] == 'n') ? '\n' : s[i]);
			}
			else
			{
				stringBuilder.Append(s[i]);
			}
			i++;
		}
		i++;
		return stringBuilder.ToString();
	}

	internal static object Get(object o, params string[] path)
	{
		foreach (string key in path)
		{
			if (!(o is Dictionary<string, object> dictionary) || !dictionary.TryGetValue(key, out o))
			{
				return null;
			}
		}
		return o;
	}

	internal static List<object> List(object o, params string[] path)
	{
		return (Get(o, path) as List<object>) ?? new List<object>();
	}
}
