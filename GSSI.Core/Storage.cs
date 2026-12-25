using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;

namespace GSSI.Core;

public static class Storage
{
	public static string Dir { get; } = Path.Combine(Path.GetDirectoryName(Process.GetCurrentProcess().MainModule.FileName), "scripts", "GSSI");

	public static string PathOf(string file)
	{
		return Path.Combine(Dir, file);
	}

	public static T Load<T>(string file) where T : class
	{
		string text = PathOf(file);
		bool hasMain = File.Exists(text);
		if (hasMain)
		{
			try
			{
				using FileStream stream = File.OpenRead(text);
				return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(stream);
			}
			catch (Exception ex)
			{
				Log.Write("Failed to read " + file + ": " + ex.Message + ". Backing it up and trying the .bak copy.");
				try
				{
					File.Copy(text, text + ".broken", overwrite: true);
				}
				catch
				{
				}
			}
		}

		foreach (string suffix in new string[2] { ".bak", ".tmp" })
		{
			string alt = text + suffix;
			if (!File.Exists(alt))
			{
				continue;
			}
			try
			{
				using FileStream stream2 = File.OpenRead(alt);
				T val = (T)new DataContractJsonSerializer(typeof(T)).ReadObject(stream2);
				if (val != null)
				{
					Log.Write("Restored " + file + " from " + suffix);
					return val;
				}
			}
			catch (Exception ex2)
			{
				Log.Write("Failed to read " + file + suffix + ": " + ex2.Message);
			}
		}
		return null;
	}

	public static void Delete(string file)
	{
		try
		{
			string path = PathOf(file);
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Failed to delete " + file + ": " + ex.Message);
		}
	}

	public static void Save<T>(string file, T data)
	{
		try
		{
			Directory.CreateDirectory(Dir);
			string text = PathOf(file);
			string text2 = text + ".tmp";
			using (FileStream stream = File.Create(text2))
			{
				using XmlDictionaryWriter xmlDictionaryWriter = JsonReaderWriterFactory.CreateJsonWriter(stream, Encoding.UTF8, ownsStream: false, indent: true, "  ");
				new DataContractJsonSerializer(typeof(T)).WriteObject(xmlDictionaryWriter, data);
				xmlDictionaryWriter.Flush();
			}
			if (File.Exists(text))
			{
				File.Replace(text2, text, text + ".bak", ignoreMetadataErrors: true);
			}
			else
			{
				File.Move(text2, text);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Failed to save " + file + ": " + ex.Message);
		}
	}
}
