using GTA;
using GTA.Native;

namespace GssiLife;

internal static class Dialogue
{
	private const int Slot = 14;

	internal static void Preload(string block)
	{
		if (!Function.Call<bool>(Hash.HAS_THIS_ADDITIONAL_TEXT_LOADED, block, 14))
		{
			Function.Call(Hash.REQUEST_ADDITIONAL_TEXT_FOR_DLC, block, 14);
		}
	}

	private static bool Ensure(string block)
	{
		if (Function.Call<bool>(Hash.HAS_THIS_ADDITIONAL_TEXT_LOADED, block, 14))
		{
			return true;
		}
		Function.Call(Hash.CLEAR_ADDITIONAL_TEXT, 14, false);
		Function.Call(Hash.REQUEST_ADDITIONAL_TEXT_FOR_DLC, block, 14);
		int num = Game.GameTime + 500;
		while (Game.GameTime < num && !Function.Call<bool>(Hash.HAS_THIS_ADDITIONAL_TEXT_LOADED, block, 14))
		{
			Script.Wait(0);
		}
		return Function.Call<bool>(Hash.HAS_THIS_ADDITIONAL_TEXT_LOADED, block, 14);
	}

	private static int Digit(string s, int i, int fallback)
	{
		if (string.IsNullOrEmpty(s) || s.Length <= i)
		{
			return fallback;
		}
		char c = s[i];
		if (c >= '0' && c <= '9')
		{
			return c - 48;
		}
		if (c >= 'A' && c <= 'Z')
		{
			return 10 + c - 65;
		}
		return fallback;
	}

	internal static bool Phone(int speaker, string voice, string block, string root)
	{
		if (Function.Call<bool>(Hash.IS_SCRIPTED_CONVERSATION_ONGOING))
		{
			return false;
		}
		if (!Ensure(block))
		{
			return false;
		}
		if (!Function.Call<bool>(Hash.DOES_TEXT_LABEL_EXIST, root + "A"))
		{
			return false;
		}
		string text = Function.Call<string>(Hash.GET_FILENAME_FOR_AUDIO_CONVERSATION, root + "A");
		string s = (Function.Call<bool>(Hash.DOES_TEXT_LABEL_EXIST, root + "SL") ? Function.Call<string>(Hash.GET_FILENAME_FOR_AUDIO_CONVERSATION, root + "SL") : null);
		int num = Digit(s, 0, speaker);
		int num2 = Digit(s, 1, 0);
		int num3 = Digit(s, 2, 0);
		Function.Call(Hash.CREATE_NEW_SCRIPTED_CONVERSATION);
		Function.Call(Hash.ADD_PED_TO_CONVERSATION, num, 0, voice);
		Function.Call(Hash.ADD_LINE_TO_CONVERSATION, num, text, root, num2, num3, true, false, false, false, 0, false, false, false);
		Function.Call(Hash.START_SCRIPT_PHONE_CONVERSATION, true, false);
		return true;
	}

	internal static bool Announce(int speaker, string voice, string block, string root)
	{
		if (Function.Call<bool>(Hash.IS_SCRIPTED_CONVERSATION_ONGOING))
		{
			return false;
		}
		if (!Ensure(block))
		{
			return false;
		}
		if (!Function.Call<bool>(Hash.DOES_TEXT_LABEL_EXIST, root + "A"))
		{
			return false;
		}
		string text = Function.Call<string>(Hash.GET_FILENAME_FOR_AUDIO_CONVERSATION, root + "A");
		Function.Call(Hash.CREATE_NEW_SCRIPTED_CONVERSATION);
		Function.Call(Hash.ADD_PED_TO_CONVERSATION, speaker, 0, voice);
		Function.Call(Hash.ADD_LINE_TO_CONVERSATION, speaker, text, root, 0, 0, true, false, false, false, 0, false, false, false);
		Function.Call(Hash.START_SCRIPT_CONVERSATION, true, true, false, false);
		return true;
	}

	internal static bool Say(Ped ped, int speaker, string voice, string block, string root)
	{
		if (ped == null || !ped.Exists() || ped.IsDead)
		{
			return false;
		}
		if (Function.Call<bool>(Hash.IS_SCRIPTED_CONVERSATION_ONGOING))
		{
			return false;
		}
		if (!Ensure(block))
		{
			return false;
		}
		if (!Function.Call<bool>(Hash.DOES_TEXT_LABEL_EXIST, root + "A"))
		{
			return false;
		}
		string text = Function.Call<string>(Hash.GET_FILENAME_FOR_AUDIO_CONVERSATION, root + "A");
		string s = (Function.Call<bool>(Hash.DOES_TEXT_LABEL_EXIST, root + "SL") ? Function.Call<string>(Hash.GET_FILENAME_FOR_AUDIO_CONVERSATION, root + "SL") : null);
		int num = Digit(s, 0, speaker);
		int num2 = Digit(s, 1, 0);
		int num3 = Digit(s, 2, 0);
		Function.Call(Hash.CREATE_NEW_SCRIPTED_CONVERSATION);
		Function.Call(Hash.ADD_PED_TO_CONVERSATION, num, ped.Handle, voice);
		Function.Call(Hash.ADD_LINE_TO_CONVERSATION, num, text, root, num2, num3, true, false, false, false, 0, false, false, false);
		Function.Call(Hash.START_SCRIPT_CONVERSATION, true, true, false, false);
		return true;
	}
}
