using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class NightclubTrouble
{
	internal const int CashReward = 10000;

	internal const int PopularityReward = 250;

	private static readonly Vector3[] Place = new Vector3[7]
	{
		new Vector3(-1633.309f, -2996.884f, -79.1125f),
		new Vector3(-1609.05f, -3015.371f, -80.6875f),
		new Vector3(-1587.359f, -3007.812f, -78f),
		new Vector3(-1580.7953f, -3016.358f, -80.0059f),
		new Vector3(-1601.631f, -3002.895f, -75.25f),
		new Vector3(-1615.653f, -3019.959f, -74.2125f),
		new Vector3(-1581.498f, -3006.177f, -75.025f)
	};

	private readonly Random rng = new Random();

	private int job = -1;

	private int nextAt;

	private Ped guest;

	private Blip blip;

	private static string L(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	internal void Enter()
	{
		if (nextAt == 0)
		{
			nextAt = Game.GameTime + 120000 + rng.Next(180000);
		}
	}

	internal int Tick(Ped me)
	{
		if (job < 0)
		{
			if (nextAt == 0 || Game.GameTime < nextAt)
			{
				return 0;
			}
			Start();
			return 0;
		}
		if (guest == null || !guest.Exists() || guest.IsDead)
		{
			End();
			return 0;
		}
		if (me.IsInVehicle() || me.Position.DistanceTo(Place[job]) > 2.5f)
		{
			return 0;
		}
		Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, (job < 4) ? "NC_TRBL_EJECT" : "NC_TRBL_VIP");
		Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, false, -1);
		if (!Game.IsControlJustPressed(Control.Context))
		{
			return 0;
		}
		Screen.FadeOut(500);
		Script.Wait(600);
		End();
		GssiLedger.Income("nightclub", 10000, "Проблема в клубе решена");
		Screen.FadeIn(600);
		Notification.PostTicker("~g~$" + 10000.ToString("N0"), isImportant: true);
		GssiLog.Write("club trouble " + job + " handled");
		nextAt = Game.GameTime + 1200000 + rng.Next(1200000);
		return 250;
	}

	private void Start()
	{
		job = rng.Next(Place.Length);
		Model model = new Model((job < 4) ? "a_m_y_clubcust_01" : "a_f_y_clubcust_02");
		if (!model.Request(3000))
		{
			job = -1;
			nextAt = Game.GameTime + 60000;
			return;
		}
		guest = World.CreatePed(model, Place[job] + new Vector3(0f, 0f, 0.5f), rng.Next(360));
		model.MarkAsNoLongerNeeded();
		if (guest == null)
		{
			job = -1;
			return;
		}
		guest.IsPersistent = true;
		guest.BlockPermanentEvents = true;
		if (job < 4)
		{
			Function.Call(Hash.REQUEST_CLIP_SET, "move_m@drunk@verydrunk");
			Function.Call(Hash.SET_PED_MOVEMENT_CLIPSET, guest.Handle, "move_m@drunk@verydrunk", 1f);
			Function.Call(Hash.TASK_WANDER_IN_AREA, guest.Handle, Place[job].X, Place[job].Y, Place[job].Z, 1.5f, 2f, 3f);
		}
		else
		{
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, guest.Handle, "WORLD_HUMAN_BUM_SLUMPED", 0, true);
		}
		blip = BlipReg.Make(Place[job]);
		blip.Sprite = ((job < 4) ? BlipSprite.Standard : BlipSprite.VIP);
		blip.Color = BlipColor.Blue;
		blip.Scale = ((job < 4) ? 0.5f : 1f);
		blip.Name = L((job < 4) ? "NC_TRBL_BL1" : "NC_TRBL_BL2", (job < 4) ? "Нарушитель" : "VIP");
		Notification.PostTicker("~b~Tony~s~: " + L("NC_TRBL_TXT" + job, "Босс, в клубе проблемный гость."), isImportant: true);
		GssiLog.Write("club trouble " + job + " started");
	}

	private void End()
	{
		if (guest != null && guest.Exists())
		{
			guest.Delete();
		}
		if (blip != null && blip.Exists())
		{
			blip.Delete();
		}
		guest = null;
		blip = null;
		int num = job;
		job = -1;
		if (num >= 0 && nextAt <= Game.GameTime)
		{
			nextAt = Game.GameTime + 600000;
		}
	}

	internal void Leave()
	{
		End();
		nextAt = 0;
	}
}
