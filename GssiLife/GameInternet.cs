using GTA;
using GTA.Native;

namespace GssiLife;

public static class GameInternet
{
	private const string ScriptName = "appinternet";

	public static string Open()
	{
		int hash = Game.GenerateHash(ScriptName);
		if (Function.Call<int>(Hash.GET_NUMBER_OF_THREADS_RUNNING_THE_SCRIPT_WITH_THIS_HASH, hash) > 0)
		{
			return "Интернет уже открыт";
		}
		Function.Call(Hash.REQUEST_SCRIPT, ScriptName);
		int until = Game.GameTime + 3000;
		while (!Function.Call<bool>(Hash.HAS_SCRIPT_LOADED, ScriptName) && Game.GameTime < until)
		{
			Script.Yield();
		}
		if (!Function.Call<bool>(Hash.HAS_SCRIPT_LOADED, ScriptName))
		{
			GssiLog.Write("f3 biz: net appinternet not loaded");
			return "Интернет игры не загрузился";
		}
		int id = Function.Call<int>(Hash.START_NEW_SCRIPT, ScriptName, 4592);
		Function.Call(Hash.SET_SCRIPT_AS_NO_LONGER_NEEDED, ScriptName);
		GssiLog.Write("f3 biz: net appinternet started id=" + id);
		return id > 0 ? null : "Интернет игры не запустился";
	}
}
