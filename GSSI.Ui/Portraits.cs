using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Gangs;

namespace GSSI.Ui;

public static class Portraits
{
	private class Shot
	{
		public string Model;

		public Ped Ped;

		public int Handle;

		public string Txd;

		public float Since;

		public float Used;

		public int Tries;

		public bool GaveUp;

		public int[] Look;

		public string LookSig = "";
	}

	private const int MaxKept = 14;

	private const int MaxPending = 2;

	private const float Timeout = 5f;

	private const int MaxTries = 6;

	private static readonly Hash HiresHeadshot = Hash.REGISTER_PEDHEADSHOT_HIRES;

	private static readonly Dictionary<string, Shot> shots = new Dictionary<string, Shot>();

	private static bool taking;

	public static string Get(string key, string model, int[] look = null)
	{
		float time = Ui.Time;
		if (!shots.TryGetValue(key, out var value))
		{
			Dictionary<string, Shot> dictionary = shots;
			Shot obj = new Shot
			{
				Model = model,
				Since = -10f
			};
			value = obj;
			dictionary[key] = obj;
		}
		value.Used = time;
		string text = ((look == null) ? "" : string.Join(",", look));
		if (value.Model != model || value.LookSig != text)
		{
			if (value.Handle != 0)
			{
				Function.Call(Hash.UNREGISTER_PEDHEADSHOT, value.Handle);
			}
			if (value.Model != model)
			{
				DeletePed(value);
			}
			value.Handle = 0;
			value.Txd = null;
			value.Tries = 0;
			value.GaveUp = false;
			value.Since = -10f;
			value.Model = model;
			value.Look = look;
			value.LookSig = text;
			Dress(value);
		}
		if (value.Txd != null || value.GaveUp)
		{
			return value.Txd;
		}
		if (value.Handle != 0)
		{
			if (Function.Call<bool>(Hash.IS_PEDHEADSHOT_READY, value.Handle))
			{
				if (Function.Call<bool>(Hash.IS_PEDHEADSHOT_VALID, value.Handle))
				{
					value.Txd = Function.Call<string>(Hash.GET_PEDHEADSHOT_TXD_STRING, value.Handle);
					if (!string.IsNullOrEmpty(value.Txd))
					{
						return value.Txd;
					}
					value.Txd = null;
				}
				Fail(value, time);
			}
			else if (time - value.Since > 5f)
			{
				Fail(value, time);
			}
			return null;
		}
		foreach (Shot value2 in shots.Values)
		{
			if (value2 != value && value2.Handle != 0 && value2.Txd == null && time - value2.Since > 5f)
			{
				Function.Call(Hash.UNREGISTER_PEDHEADSHOT, value2.Handle);
				value2.Handle = 0;
				value2.Since = time;
			}
		}
		if (taking || time - value.Since < 0.5f || shots.Values.Count((Shot x) => x.Handle != 0 && x.Txd == null) >= 2)
		{
			return null;
		}
		taking = true;
		try
		{
			Take(value, time);
		}
		finally
		{
			taking = false;
		}
		return null;
	}

	private static void Take(Shot s, float now)
	{
		s.Since = now;
		Ped character = Game.Player.Character;
		Model m = ModelCatalog.ToModel(s.Model);
		if (character == null || !Spawn.Known(m))
		{
			s.GaveUp = true;
			return;
		}
		if (!Spawn.Load(m))
		{
			s.Tries++;
			s.GaveUp = s.Tries >= 6;
			return;
		}
		MakeRoom();
		if (s.Ped == null || !s.Ped.Exists())
		{
			s.Ped = Spawn.Ped(m, character.Position - new Vector3(0f, 0f, 25f));
			if (s.Ped == null || !s.Ped.Exists())
			{
				m.MarkAsNoLongerNeeded();
				s.Ped = null;
				s.Tries++;
				s.GaveUp = s.Tries >= 6;
				return;
			}
			s.Ped.IsVisible = false;
			s.Ped.IsCollisionEnabled = false;
			Function.Call(Hash.FREEZE_ENTITY_POSITION, s.Ped, true);
			Function.Call(Hash.SET_ENTITY_INVINCIBLE, s.Ped, true);
		}
		Dress(s);
		m.MarkAsNoLongerNeeded();
		Hash hash = ((s.Tries < 2) ? HiresHeadshot : ((s.Tries < 4) ? Hash.REGISTER_PEDHEADSHOT_TRANSPARENT : Hash.REGISTER_PEDHEADSHOT));
		s.Handle = Function.Call<int>(hash, s.Ped);
		if (s.Handle == 0)
		{
			s.Tries++;
			s.GaveUp = s.Tries >= 6;
		}
	}

	private static void Dress(Shot s)
	{
		Ped ped = s.Ped;
		if (ped == null || !ped.Exists())
		{
			return;
		}
		Function.Call(Hash.SET_PED_DEFAULT_COMPONENT_VARIATION, ped);
		int[] look = s.Look;
		if (look == null || look.Length < 24)
		{
			return;
		}
		for (int i = 0; i < 12; i++)
		{
			if (Function.Call<bool>(Hash.IS_PED_COMPONENT_VARIATION_VALID, ped, i, look[i], look[12 + i]))
			{
				Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped, i, look[i], look[12 + i], 0);
			}
		}
	}

	private static void Fail(Shot s, float now)
	{
		if (s.Handle != 0)
		{
			Function.Call(Hash.UNREGISTER_PEDHEADSHOT, s.Handle);
		}
		s.Handle = 0;
		s.Since = now;
		s.Tries++;
		if (s.Tries >= 6)
		{
			s.GaveUp = true;
			DeletePed(s);
			Log.Write($"Portrait of {s.Model} failed {6} times, given up.");
		}
	}

	public static bool Failed(string key)
	{
		if (shots.TryGetValue(key, out var value))
		{
			return value.GaveUp;
		}
		return false;
	}

	private static void MakeRoom()
	{
		float now = Ui.Time;
		while (shots.Values.Count((Shot x) => x.Handle != 0) >= 14)
		{
			Shot shot = (from x in shots.Values
				where x.Handle != 0 && x.Txd != null && now - x.Used > 0.5f
				orderby x.Used
				select x).FirstOrDefault();
			if (shot == null)
			{
				break;
			}
			Function.Call(Hash.UNREGISTER_PEDHEADSHOT, shot.Handle);
			DeletePed(shot);
			shot.Handle = 0;
			shot.Txd = null;
			shot.Tries = 0;
			shot.Since = now;
		}
	}

	private static void DeletePed(Shot s)
	{
		if (s.Ped != null && s.Ped.Exists())
		{
			s.Ped.Delete();
		}
		s.Ped = null;
	}

	public static void ReleaseAll()
	{
		foreach (Shot value in shots.Values)
		{
			if (value.Handle != 0)
			{
				Function.Call(Hash.UNREGISTER_PEDHEADSHOT, value.Handle);
			}
			DeletePed(value);
		}
		shots.Clear();
	}
}
