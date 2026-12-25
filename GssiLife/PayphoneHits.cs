using System;
using System.Globalization;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class PayphoneHits
{
	private const int Reward = 15000;

	private static readonly Vector3[] Phones = new Vector3[32]
	{
		new Vector3(-500.745f, -688.264f, 32.215f),
		new Vector3(-817.452f, -1108.984f, 10.179f),
		new Vector3(-1275.15f, -1382.53f, 3.342f),
		new Vector3(-1139.034f, -1971.844f, 12.163f),
		new Vector3(-11.887f, -1478.417f, 29.503f),
		new Vector3(-46.48f, -1760.771f, 28.47f),
		new Vector3(461.144f, -1852.454f, 26.844f),
		new Vector3(819.335f, -2989.663f, 5.023f),
		new Vector3(1318.303f, -1652.426f, 51.153f),
		new Vector3(1163.372f, -1472.293f, 33.866f),
		new Vector3(1086.39f, -776.638f, 57.271f),
		new Vector3(439.799f, -604.455f, 27.716f),
		new Vector3(-53.535f, -210.859f, 44.81f),
		new Vector3(-1331.744f, -404.851f, 35.621f),
		new Vector3(-548.694f, 282.75f, 82.023f),
		new Vector3(644.468f, 263.836f, 102.297f),
		new Vector3(1167.219f, -324.307f, 68.257f),
		new Vector3(2558.971f, 367.762f, 107.624f),
		new Vector3(-1819.115f, 796.446f, 137.126f),
		new Vector3(-2521.314f, 2312.653f, 32.219f),
		new Vector3(-1092.246f, 2714.735f, 18.079f),
		new Vector3(538.647f, 2672.482f, 41.177f),
		new Vector3(1052.804f, 2658.326f, 38.554f),
		new Vector3(2562.796f, 2587.696f, 37.086f),
		new Vector3(2001.298f, 3050.104f, 46.217f),
		new Vector3(1769.703f, 3336.996f, 40.436f),
		new Vector3(1352.56f, 3608.704f, 33.907f),
		new Vector3(1989.874f, 3781.915f, 31.175f),
		new Vector3(2506.284f, 4201.888f, 38.947f),
		new Vector3(1697.755f, 4918.81f, 41.081f),
		new Vector3(-756.948f, 5587.421f, 35.714f),
		new Vector3(-82.02f, 6417.125f, 30.643f)
	};

	internal static readonly string[] Types = new string[8] { "Taxi", "Golfing", "Motel", "List", "Attack", "Construction", "Joyrider", "Vehicles" };

	private static readonly Random rng = new Random();

	private static readonly FmContentRun run = new FmContentRun();

	private static int state;

	private static int waitUntil = -1;

	private static int phone = -1;

	private static int sound = -1;

	private static int tutorials;

	private static int hitType = -1;

	private static Blip blip;

	internal static bool Running => hitType >= 0;

	private static string L(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	internal static bool ManagesVehicle(Vehicle v)
	{
		return hitType >= 0 && run.ManagesVehicle(v);
	}

	private static int Nearest(Vector3 p, out float dist)
	{
		int result = 0;
		dist = float.MaxValue;
		for (int i = 0; i < Phones.Length; i++)
		{
			float num = p.DistanceTo(Phones[i]);
			if (num < dist)
			{
				dist = num;
				result = i;
			}
		}
		return result;
	}

	private static void Ring(bool on)
	{
		if (on)
		{
			if (blip == null || !blip.Exists())
			{
				blip = BlipReg.Make(Phones[phone]);
				blip.Sprite = BlipSprite.Payphone;
				blip.Color = BlipColor.NetPlayer4;
				blip.Name = L("PPF_BLIP", "Таксофон");
				Function.Call(Hash.SET_BLIP_FLASHES, blip.Handle, true);
				Function.Call(Hash.SET_BLIP_FLASH_INTERVAL, blip.Handle, 250);
				Function.Call(Hash.SET_BLIP_FLASH_TIMER, blip.Handle, 7000);
				Function.Call(Hash.FLASH_MINIMAP_DISPLAY);
			}
			if (sound == -1 && Function.Call<bool>(Hash.REQUEST_SCRIPT_AUDIO_BANK, "ASSASSINATION_MULTI", false, -1))
			{
				sound = Function.Call<int>(Hash.GET_SOUND_ID);
				Function.Call(Hash.PLAY_SOUND_FROM_COORD, sound, "Phone_Ring_Loop", Phones[phone].X, Phones[phone].Y, Phones[phone].Z, "DLC_Security_Payphone_Hits_General_Sounds", false, 0, false);
				if (tutorials < 3)
				{
					tutorials++;
					Screen.ShowHelpText(L("PPF_HELP_TUT", "Ответьте на звонок таксофона."), 9000);
				}
			}
		}
		else
		{
			if (blip != null && blip.Exists())
			{
				blip.Delete();
			}
			blip = null;
			if (sound != -1)
			{
				Function.Call(Hash.STOP_SOUND, sound);
				Function.Call(Hash.RELEASE_SOUND_ID, sound);
				Function.Call(Hash.RELEASE_NAMED_SCRIPT_AUDIO_BANK, "ASSASSINATION_MULTI");
				sound = -1;
			}
		}
	}

	private static void Reset()
	{
		Ring(on: false);
		state = 0;
		waitUntil = -1;
		phone = -1;
	}

	internal static void Tick(PlayerState s, BusinessState agency, bool busy, Action save)
	{
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return;
		}
		int gameTime = Game.GameTime;
		if (hitType >= 0)
		{
			TickHit(s, agency, character, save);
			return;
		}
		if (agency == null || character.IsDead)
		{
			Reset();
			return;
		}
		float dist;
		switch (state)
		{
		case 0:
			if (waitUntil < 0)
			{
				waitUntil = gameTime + 1200000 + rng.Next(1200000);
			}
			else if (gameTime >= waitUntil && !busy)
			{
				phone = Nearest(character.Position, out dist);
				state = ((!(dist <= 150f)) ? 1 : 2);
				waitUntil = gameTime + ((state == 1) ? 300000 : 120000);
			}
			break;
		case 1:
			if (gameTime >= waitUntil)
			{
				Reset();
				break;
			}
			phone = Nearest(character.Position, out dist);
			if (dist <= 150f && !busy)
			{
				state = 2;
				waitUntil = gameTime + 120000;
			}
			break;
		case 2:
			if (gameTime >= waitUntil || character.Position.DistanceTo(Phones[phone]) > 250f || busy)
			{
				Reset();
				break;
			}
			Ring(on: true);
			if (!character.IsInVehicle() && Function.Call<bool>(Hash.IS_ENTITY_AT_COORD, character.Handle, Phones[phone].X, Phones[phone].Y, Phones[phone].Z, 1.5f, 1.5f, 1.5f, false, true, 0))
			{
				GssiHint.Frame(L("PPF_TRIGGER", "~INPUT_CONTEXT~ Ответить на звонок"));
				if (Game.IsControlJustPressed(Control.Context))
				{
					Ring(on: false);
					state = 0;
					waitUntil = -1;
					Start(s, agency, character);
				}
			}
			break;
		}
	}

	private static void Start(PlayerState s, BusinessState agency, Ped me)
	{
		int num = rng.Next(Types.Length);
		string text = "Fixer_Hit_" + Types[num] + "_" + (1 + rng.Next(3));
		object obj = FmContentRun.Load(text);
		if (obj == null || !run.Setup(obj, "Цель", "Уберите цель.", "~INPUT_CONTEXT~ Взять"))
		{
			Notification.PostTicker("~r~Заказ недоступен~s~: " + ((obj == null) ? "данные миссии ещё не прочитаны из игры" : run.FailText), isImportant: true);
			run.Cleanup();
		}
		else
		{
			hitType = num;
			me.Task.PlayAnimation("cellphone@", "cellphone_call_listen_base", 4f, -4f, 3000, AnimationFlags.UpperBodyOnly, 0f);
			GssiLog.Write("payphone hit " + text);
		}
	}

	private static void TickHit(PlayerState s, BusinessState agency, Ped me, Action save)
	{
		if (me.IsDead)
		{
			EndHit(s, agency, ok: false, save, "вы погибли");
			return;
		}
		int num = run.Tick(me);
		if (num < 0)
		{
			EndHit(s, agency, ok: false, save, run.FailText);
		}
		else if (num > 0)
		{
			EndHit(s, agency, ok: true, save, null);
		}
	}

	private static void EndHit(PlayerState s, BusinessState agency, bool ok, Action save, string why)
	{
		int num = hitType;
		run.Cleanup();
		hitType = -1;
		if (!ok)
		{
			Notification.PostTicker("~r~Заказ провален~s~" + ((why != null) ? (": " + why) : ""), isImportant: true);
			return;
		}
		GssiLedger.Income("agency", 15000, "Заказ по телефону-автомату");
		Game.Player.Money = (int)Math.Min(2147483647L, s.Bank);
		if (agency != null)
		{
			s.Data[agency.Id + ".hits"] = (SmallBusinesses.AgencyHits(s, agency) | (1 << num)).ToString(CultureInfo.InvariantCulture);
		}
		try
		{
			save();
		}
		catch (Exception ex)
		{
			GssiLog.Write("payphone save: " + ex.Message);
		}
		BigMessage.ShowMessage(L("FXR_PASS", "ЗАКАЗ ВЫПОЛНЕН"), "$" + 15000.ToString("N0"), 6000);
	}

	internal static void Cleanup()
	{
		Reset();
		run.Cleanup();
		hitType = -1;
	}
}
