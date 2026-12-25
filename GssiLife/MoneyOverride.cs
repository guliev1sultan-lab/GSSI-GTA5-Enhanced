using System.Globalization;
using System.IO;
using GTA;

namespace GssiLife;

internal sealed class MoneyOverride
{
	private readonly string file;

	private bool done;

	private int readyAt;

	private int nextCheck;
	private int nextSaveCheck;

	internal MoneyOverride(string dir)
	{
		file = Path.Combine(dir, "set_money.txt");
	}

	internal void Tick(PlayerState state)
	{

		if (Game.GameTime > nextSaveCheck)
		{
			nextSaveCheck = Game.GameTime + 2000;
			string sf = Path.Combine(Path.GetDirectoryName(file), "do_save.txt");
			if (File.Exists(sf))
			{
				try { File.Delete(sf); } catch { }
				try { GssiLifeScript.Instance?.SaveNow(); } catch { }
				GTA.Native.Function.Call(GTA.Native.Hash.DO_AUTO_SAVE);
				GssiLog.Write("save: game autosave requested by file");
			}
		}
		if (done || Game.GameTime < 10000 || Game.GameTime < nextCheck)
		{
			return;
		}
		nextCheck = Game.GameTime + 2000;

		bool loading = Game.IsLoading || GTA.Native.Function.Call<bool>(GTA.Native.Hash.GET_IS_LOADING_SCREEN_ACTIVE) || GTA.Native.Function.Call<bool>(GTA.Native.Hash.IS_SCREEN_FADED_OUT);
		if (loading) { readyAt = 0; return; }
		if (readyAt == 0) readyAt = Game.GameTime + 12000;
		if (Game.GameTime < readyAt || Game.Player.Character.Model.Hash != new Model(PedHash.Franklin).Hash) return;
		if (!File.Exists(file))
		{
			return;
		}
		done = true;
		string text = "";
		try
		{
			text = File.ReadAllText(file).Trim();
		}
		catch
		{
			return;
		}

		if (text.Contains("="))
		{
			string[] stats = { "SP0_TOTAL_CASH", "SP1_TOTAL_CASH", "SP2_TOTAL_CASH" };
			string[] names = { "michael", "franklin", "trevor" };
			foreach (string raw in text.Split('\n'))
			{
				string line = raw.Trim();
				int eq = line.IndexOf('=');
				if (eq <= 0) continue;
				string key = line.Substring(0, eq).Trim().ToLowerInvariant();
				if (!long.TryParse(line.Substring(eq + 1).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out long val) || val < 0) continue;
				int v = (int)System.Math.Min(int.MaxValue, val);
				if (key == "restore100m")
				{
					for (int i = 0; i < 3; i++)
					{
						if (i == 1) continue;
						GTA.Native.OutputArgument o = new GTA.Native.OutputArgument();
						GTA.Native.Function.Call(GTA.Native.Hash.STAT_GET_INT, Game.GenerateHash(stats[i]), o, -1);
						if (o.GetResult<int>() == 100000000)
						{
							GTA.Native.Function.Call(GTA.Native.Hash.STAT_SET_INT, Game.GenerateHash(stats[i]), v, true);
							GssiLog.Write("money override: " + names[i] + " restored to " + v);
						}
					}
					continue;
				}
				bool add = key.EndsWith("+");
				if (add) key = key.TrimEnd('+');
				int idx = System.Array.IndexOf(names, key);
				if (idx < 0) continue;
				if (add)
				{
					GTA.Native.OutputArgument cur = new GTA.Native.OutputArgument();
					GTA.Native.Function.Call(GTA.Native.Hash.STAT_GET_INT, Game.GenerateHash(stats[idx]), cur, -1);
					v = (int)System.Math.Min(int.MaxValue, (long)cur.GetResult<int>() + v);
				}
				GTA.Native.Function.Call(GTA.Native.Hash.STAT_SET_INT, Game.GenerateHash(stats[idx]), v, true);
				GssiLog.Write("money override: " + key + " = " + v);
			}
			state.Bank = Game.Player.Money;
			try { File.Delete(file); } catch { }
			RequestSave();
			done = File.Exists(file);
			return;
		}
		if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) || result < 0)
		{
			GssiLog.Write("money override: bad value '" + text + "'");
			return;
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			done = false;
			return;
		}
		int money = Game.Player.Money;
		Game.Player.Money = result;
		state.Bank = result;
		try
		{
			File.Delete(file);
		}
		catch
		{
		}
		GssiLog.Write("money override: " + money + " -> " + result);
		RequestSave();
	}

	private void RequestSave()
	{
		try { File.WriteAllText(Path.Combine(Path.GetDirectoryName(file), "do_save.txt"), "1"); } catch { }
	}
}
