using System.IO;
using GTA;
using GTA.Native;

namespace GssiLife;

internal sealed class OnlineScriptProbe
{
	private static readonly string[] Names = new string[4] { "appbunkerbusiness", "appsecuroserv", "apparcadebusinesshub", "appbikerbusiness" };

	private readonly string flag;

	private int index = -1;

	private int phaseUntil;

	private int aliveSince;

	private int thread;

	private bool active;

	private bool done;

	internal OnlineScriptProbe(string dir)
	{
		flag = Path.Combine(dir, "online_probe.txt");
	}

	internal void Tick()
	{
		if (done)
		{
			return;
		}
		if (!active)
		{
			if (Game.GameTime >= 25000)
			{
				if (!File.Exists(flag))
				{
					done = true;
					return;
				}
				active = true;
				index = -1;
				Next();
			}
		}
		else if (Game.GameTime < phaseUntil)
		{
			int num = Game.GenerateHash(Names[index]);
			if (Function.Call<int>(Hash.GET_NUMBER_OF_THREADS_RUNNING_THE_SCRIPT_WITH_THIS_HASH, num) <= 0)
			{
				GssiLog.Write("online probe: " + Names[index] + " STOPPED ITSELF after " + (Game.GameTime - aliveSince) + " ms");
				Next();
			}
		}
		else
		{
			GssiLog.Write("online probe: " + Names[index] + " still running after 10 s — stopping it");
			Function.Call(Hash.TERMINATE_ALL_SCRIPTS_WITH_THIS_NAME, Names[index]);
			Next();
		}
	}

	private void Next()
	{
		index++;
		if (index >= Names.Length)
		{
			active = false;
			done = true;
			try
			{
				File.Delete(flag);
			}
			catch
			{
			}
			GssiLog.Write("online probe: finished");
			return;
		}
		string text = Names[index];
		Function.Call(Hash.REQUEST_SCRIPT, text);
		int num = Game.GameTime + 5000;
		while (!Function.Call<bool>(Hash.HAS_SCRIPT_LOADED, text) && Game.GameTime < num)
		{
			Script.Yield();
		}
		if (!Function.Call<bool>(Hash.HAS_SCRIPT_LOADED, text))
		{
			GssiLog.Write("online probe: " + text + " did not load");
			Next();
			return;
		}
		thread = Function.Call<int>(Hash.START_NEW_SCRIPT, text, 4592);
		Function.Call(Hash.SET_SCRIPT_AS_NO_LONGER_NEEDED, text);
		aliveSince = Game.GameTime;
		phaseUntil = Game.GameTime + 10000;
		GssiLog.Write("online probe: started " + text + " thread " + thread);
	}
}
