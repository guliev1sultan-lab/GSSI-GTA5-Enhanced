using System;
using System.Text;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class AutoShopExtras
{
	private static readonly Cctv cctv = new Cctv();

	private static readonly Cctv.Point[] Inside = new Cctv.Point[4]
	{
		new Cctv.Point(new Vector3(-1357.1044f, 136.7786f, -93.3085f), new Vector3(-21.737f, 0f, -73.71313f), "AS_CCTV_1", "AS_CCTV_D"),
		new Cctv.Point(new Vector3(-1345.368f, 136.7298f, -95.7131f), new Vector3(-19.7992f, 0f, -71.292f), "AS_CCTV_2", "AS_CCTV_D"),
		new Cctv.Point(new Vector3(-1355.315f, 168.4263f, -94.6094f), new Vector3(-25.1322f, 0f, 172.7889f), "AS_CCTV_3", "AS_CCTV_D"),
		new Cctv.Point(new Vector3(-1361.3556f, 165.6528f, -95.8796f), new Vector3(-30.915f, 0f, 115.826f), "AS_CCTV_4", "AS_CCTV_D")
	};

	private static readonly Vector3[] OutPos = new Vector3[5]
	{
		new Vector3(758.9403f, -675.1568f, 31.3249f),
		new Vector3(-150.0963f, -1341.0437f, 32.9251f),
		new Vector3(-165.0954f, -26.4049f, 54.4457f),
		new Vector3(235.6586f, -1870.5111f, 28.7865f),
		new Vector3(488.7841f, -892.4971f, 28.0695f)
	};

	private static readonly Vector3[] OutRot = new Vector3[5]
	{
		new Vector3(-27.0887f, 0f, -152.6683f),
		new Vector3(-26.664f, 0f, -120.4227f),
		new Vector3(-16.5064f, 0f, 99.5003f),
		new Vector3(-28.6045f, 0f, 162.977f),
		new Vector3(-21.5103f, 0f, -158.6043f)
	};

	private static readonly Vector3 BoardSpot = new Vector3(-1348.8f, 137.7f, -95.1f);

	private static readonly Vector3 ChalkSpot = new Vector3(-1356.75f, 143.5f, -94.6f);

	private static Blip boardBlip;

	private static Blip chalkBlip;

	private static bool helpShown;

	private static readonly string[] StaffVoice = new string[2] { "S_M_M_GENERICMECHANIC_01_BLACK_MINI_01", "A_F_Y_Vinewood_03_Chinese_MINI_01" };

	private static readonly bool[] near = new bool[2];

	private static readonly Random rng = new Random();

	private static Ped sessanta;

	private static Prop[] sessProps = new Prop[2];

	private static bool sessNear;

	private static string L(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	internal static bool Tick(PlayerState s, BusinessState b, Ped me, bool inside, Vector3 entrance)
	{
		if (!inside)
		{
			Leave();
			return false;
		}
		if (cctv.Active)
		{
			cctv.Tick();
			return true;
		}
		SpawnSessanta();
		SessantaSpeech(me);
		if (boardBlip == null || !boardBlip.Exists())
		{
			boardBlip = BlipReg.Make(BoardSpot);
			boardBlip.Sprite = BlipSprite.JobBoard;
			boardBlip.Scale = 0.8f;
			boardBlip.Name = L("BLIP_783", "Доска заказов");
		}
		if (chalkBlip == null || !chalkBlip.Exists())
		{
			chalkBlip = BlipReg.Make(ChalkSpot);
			chalkBlip.Sprite = BlipSprite.VehicleList;
			chalkBlip.Scale = 0.8f;
			chalkBlip.Name = L("BLIP_793", "Список машин");
		}
		if (!helpShown)
		{
			helpShown = true;
			string key = b.Id + ".chalkHelp";
			if (!s.Data.ContainsKey(key))
			{
				s.Data[key] = "1";
				Screen.ShowHelpText(L("AUTO_CHBRD_0", "Список Экзотический экспорт — на верхнем этаже мастерской."), 7000);
			}
		}
		if (me.IsInVehicle())
		{
			return false;
		}
		if (cctv.Prompt(me, new Vector3(-1358.9948f, 141.71274f, -96.10934f), new Vector3(-1359.0099f, 143.27798f, -95.10934f), 1f))
		{
			int num = 0;
			for (int i = 1; i < OutPos.Length; i++)
			{
				if (OutPos[i].DistanceTo(entrance) < OutPos[num].DistanceTo(entrance))
				{
					num = i;
				}
			}
			Cctv.Point[] array = new Cctv.Point[Inside.Length + 1];
			Array.Copy(Inside, array, Inside.Length);
			ref Cctv.Point reference = ref array[Inside.Length];
			reference = new Cctv.Point(OutPos[num], OutRot[num], "AS_CCTV_5", "AS_CCTV_D2");
			cctv.Start(array);
			return true;
		}
		if (Function.Call<bool>(Hash.IS_ENTITY_IN_ANGLED_AREA, me.Handle, -1356.7482f, 142.5259f, -96.1217f, -1356.7482f, 144.5158f, -93.1217f, 0.8f, false, true, 0) && Math.Abs(((me.Heading - 90f) % 360f + 540f) % 360f - 180f) <= 45f)
		{
			GssiHint.Frame(L("TUN_INT_CHALK", "~INPUT_CONTEXT~ Список Экзотический экспорт"));
			if (Game.IsControlJustPressed(Control.Context))
			{
				ShowList(s);
			}
			return true;
		}
		return false;
	}

	private static void ShowList(PlayerState s)
	{
		int day = ExportsCore.DayNumber(DateTime.UtcNow);
		int[] array = ExportsCore.ListForDay(day);
		int result = 0;
		if (s.Data.TryGetValue("exports.day", out var value) && value == day.ToString() && s.Data.TryGetValue("exports.mask", out var value2))
		{
			int.TryParse(value2, out result);
		}
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < array.Length; i++)
		{
			stringBuilder.Append(((result & (1 << i)) != 0) ? "~g~" : "~s~").Append(i + 1).Append(". ")
				.Append(ExportsCore.Labels[array[i]])
				.Append("~n~");
		}
		Notification.PostTicker("~b~Экзотический экспорт~s~~n~" + stringBuilder, isImportant: true);
		Screen.ShowHelpText(L("AUTO_CHBRD_2", "Список обновляется каждый день."), 5000);
	}

	internal static void Greet(Ped[] staff, Ped me)
	{
		for (int i = 0; i < staff.Length && i < 2; i++)
		{
			Ped ped = staff[i];
			if (ped == null || !ped.Exists() || ped.IsDead)
			{
				near[i] = false;
				continue;
			}
			float num = ped.Position.DistanceTo(me.Position);
			if (!near[i] && num < 4f)
			{
				near[i] = true;
				Say(ped, i, (rng.Next(2) == 0) ? "GENERIC_HI" : "GENERIC_HOWSITGOING");
			}
			else if (near[i] && num > 9f)
			{
				near[i] = false;
				Say(ped, i, "GENERIC_BYE");
			}
		}
	}

	private static void Say(Ped p, int i, string line)
	{
		Function.Call(Hash.PLAY_PED_AMBIENT_SPEECH_WITH_VOICE_NATIVE, p.Handle, line, StaffVoice[i], "SPEECH_PARAMS_FORCE_NORMAL", false);
	}

	private static int sessRetryAt;

	internal static bool IsOurs(Entity e)
	{
		if (e == null)
		{
			return false;
		}
		if (sessanta != null && sessanta == e)
		{
			return true;
		}
		for (int i = 0; i < sessProps.Length; i++)
		{
			if (sessProps[i] != null && sessProps[i] == e)
			{
				return true;
			}
		}
		return false;
	}

	private static void SpawnSessanta()
	{
		if (sessanta != null && sessanta.Exists())
		{
			return;
		}
		if (Game.GameTime < sessRetryAt)
		{
			return;
		}
		sessRetryAt = Game.GameTime + 10000;
		Vector3 vector;
		float heading;
		if (rng.Next(2) == 0)
		{
			vector = new Vector3(-1347.511f, 143.653f, -95.12327f);
			heading = 90f;
		}
		else
		{
			vector = new Vector3(-1356.55f, 151.8067f, -95.13281f);
			heading = 180f;
		}
		Model model = new Model("IG_Sessanta");
		if (!model.IsInCdImage || !model.Request(3000))
		{
			GssiLog.Write("auto shop: IG_Sessanta not loaded");
			return;
		}
		sessanta = World.CreatePed(model, vector, heading);
		model.MarkAsNoLongerNeeded();
		if (sessanta == null)
		{
			return;
		}
		sessanta.IsPersistent = true;
		sessanta.BlockPermanentEvents = true;
		sessanta.IsPositionFrozen = true;
		sessanta.PositionNoOffset = vector;
		sessanta.Heading = heading;
		sessanta.Task.PlayAnimation("amb@world_human_leaning@female@wall@back@texting@idle_a", "idle_a", 8f, -1, AnimationFlags.Loop);
		Model model2 = new Model("prop_amb_phone");
		if (model2.Request(2000))
		{
			sessProps[0] = World.CreateProp(model2, vector, dynamic: false, placeOnGround: false);
			model2.MarkAsNoLongerNeeded();
			if (sessProps[0] != null)
			{
				Function.Call(Hash.ATTACH_ENTITY_TO_ENTITY, sessProps[0].Handle, sessanta.Handle, Function.Call<int>(Hash.GET_PED_BONE_INDEX, sessanta.Handle, 28422), 0f, 0f, 0f, 0f, 0f, 0f, true, true, false, false, 2, true);
			}
		}
		GssiLog.Write("auto shop: Sessanta at " + vector + " (online activity 169)");
	}

	private static Prop Prop(string model, Vector3 at, float heading)
	{
		Model model2 = new Model(model);
		if (!model2.IsInCdImage || !model2.Request(2000))
		{
			return null;
		}
		Prop prop = World.CreateProp(model2, at, dynamic: false, placeOnGround: false);
		model2.MarkAsNoLongerNeeded();
		if (prop != null)
		{
			prop.PositionNoOffset = at;
			prop.Heading = heading;
			prop.IsPositionFrozen = true;
		}
		return prop;
	}

	private static void SessantaSpeech(Ped me)
	{
		if (!(sessanta == null) && sessanta.Exists())
		{
			float num = sessanta.Position.DistanceTo(me.Position);
			if (!sessNear && num < 4f)
			{
				sessNear = true;
				Function.Call(Hash.PLAY_PED_AMBIENT_SPEECH_WITH_VOICE_NATIVE, sessanta.Handle, "GENERIC_HI", "TUN_SESSANTA", "SPEECH_PARAMS_FORCE_NORMAL", false);
			}
			else if (sessNear && num > 9f)
			{
				sessNear = false;
				Function.Call(Hash.PLAY_PED_AMBIENT_SPEECH_WITH_VOICE_NATIVE, sessanta.Handle, "GENERIC_BYE", "TUN_SESSANTA", "SPEECH_PARAMS_FORCE_NORMAL", false);
			}
		}
	}

	internal static void Leave()
	{
		if (sessanta != null && sessanta.Exists())
		{
			sessanta.Delete();
		}
		sessanta = null;
		sessNear = false;
		sessRetryAt = 0;
		for (int i = 0; i < sessProps.Length; i++)
		{
			if (sessProps[i] != null && sessProps[i].Exists())
			{
				sessProps[i].Delete();
			}
			sessProps[i] = null;
		}
		if (cctv.Active)
		{
			cctv.Stop();
		}
		if (boardBlip != null && boardBlip.Exists())
		{
			boardBlip.Delete();
		}
		if (chalkBlip != null && chalkBlip.Exists())
		{
			chalkBlip.Delete();
		}
		boardBlip = (chalkBlip = null);
		helpShown = false;
	}
}
