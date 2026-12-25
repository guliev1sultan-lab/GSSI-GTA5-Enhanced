using System;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.UI;

namespace GssiLife;

internal static class AgencyContractRun
{
	private static readonly FmContentRun run = new FmContentRun();

	private static BusinessState running;

	private static int stage;

	private static int type;

	private static Blip home;

	private static int lastTick;

	private static readonly Random rng = new Random();

	private static readonly string[] Hint = new string[6] { "Верните ценности клиента.", "Верните машину клиента.", "Уберите главарей банды.", "Спасите клиента.", "Защитите имущество клиента.", "Найдите и уничтожьте оборудование." };

	private static string L(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	internal static bool ManagesVehicle(Vehicle v)
	{
		return (running != null && run.ManagesVehicle(v)) || PayphoneHits.ManagesVehicle(v) || AgencySuv.ManagesVehicle(v);
	}

	private static BusinessState Agency(PlayerState s)
	{
		foreach (BusinessState value in s.Businesses.Values)
		{
			if (value.Owned && value.Category == "agency")
			{
				return value;
			}
		}
		return null;
	}

	internal static void Tick(PlayerState s, Action save)
	{
		BusinessState businessState = Agency(s);
		int gameTime = Game.GameTime;
		if (businessState != null && gameTime - lastTick >= 1000)
		{
			if (lastTick > 0)
			{
				AgencyCore.Tick(s, businessState, gameTime - lastTick, rng);
			}
			lastTick = gameTime;
		}
		AgencySuv.Tick();
		PayphoneHits.Tick(s, businessState, businessState != null && AgencyCore.Active(s, businessState, out var _, out var _, out var _, out var _), save);
		if (businessState == null || !AgencyCore.Active(s, businessState, out var num2, out var difficulty2, out var reward2, out var file2))
		{
			if (running != null)
			{
				Stop();
			}
			return;
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return;
		}
		if (running == null)
		{
			object obj = FmContentRun.Load(file2);
			if (obj == null || !run.Setup(obj, L("FXR_STSTART_" + (new string[6] { "RP", "RV", "AS", "RE", "PR", "TD" })[num2], "Контракт"), Hint[num2], "~INPUT_CONTEXT~ Забрать"))
			{
				AgencyCore.Finish(s, businessState, success: false, save);
				Notification.PostTicker("~r~Контракт недоступен~s~: " + ((obj == null) ? "данные миссии ещё не прочитаны из игры (зайдите в игру, мод прочитает их сам)" : run.FailText), isImportant: true);
				run.Cleanup();
				return;
			}
			running = businessState;
			stage = 0;
			type = num2;
			GssiLog.Write("agency contract " + file2 + " type " + num2 + " difficulty " + difficulty2 + " reward " + reward2);
		}
		if (character.IsDead)
		{
			End(s, ok: false, save, "вы погибли");
			return;
		}
		if (stage == 0)
		{
			int num3 = run.Tick(character);
			if (num3 < 0)
			{
				End(s, ok: false, save, run.FailText);
				return;
			}
			if (num3 == 0)
			{
				return;
			}
			if (type != 0 && type != 1 && type != 3)
			{
				End(s, ok: true, save, null);
				return;
			}
			stage = 1;
			Vector3 position = Door(businessState);
			home = BlipReg.Make(position);
			home.Sprite = BlipSprite.Agency;
			home.Color = BlipColor.Yellow;
			home.ShowRoute = true;
			home.Name = L("FHQ_EXT_T", "Агентство");
		}
		Vector3 vector = Door(businessState);
		Vector3 vector2 = (character.IsInVehicle() ? character.CurrentVehicle.Position : character.Position);
		Screen.ShowSubtitle(L("FXR_GOTO", "Езжайте в ~y~агентство~s~.").Replace("~a~", L("FHQ_EXT_T", "Агентство")), 1100);
		if (vector2.DistanceTo(vector) < 60f)
		{
			World.DrawMarker(MarkerType.Cylinder, vector - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(6f, 6f, 1.2f), Color.FromArgb(110, 240, 200, 80));
		}
		if (!(vector2.DistanceTo(vector) > 8f))
		{
			if (Game.Player.WantedLevel > 0)
			{
				GssiHint.Frame("Сначала оторвитесь от полиции.");
			}
			else
			{
				End(s, ok: true, save, null);
			}
		}
	}

	private static Vector3 Door(BusinessState b)
	{
		int num = Math.Max(0, Math.Min(3, b.Location));
		return SmallBusinesses.AgencyGarage[num];
	}

	private static void End(PlayerState s, bool ok, Action save, string why)
	{
		BusinessState b = running;
		Stop();
		s.Bank = Game.Player.Money;
		long num = 0L;
		try
		{
			num = AgencyCore.Finish(s, b, ok, save);
		}
		catch (Exception ex)
		{
			GssiLog.Write("agency contract finish: " + ex.Message);
		}
		Game.Player.Money = (int)Math.Min(2147483647L, Math.Max(0L, s.Bank));
		if (ok)
		{
			BigMessage.ShowMessage(L("FXR_PASS", "КОНТРАКТ ВЫПОЛНЕН"), "$" + num.ToString("N0"), 6000);
		}
		else
		{
			Notification.PostTicker("~r~Контракт провален~s~" + ((why != null) ? (": " + why) : ""), isImportant: true);
		}
	}

	private static void Stop()
	{
		run.Cleanup();
		if (home != null && home.Exists())
		{
			home.Delete();
		}
		home = null;
		running = null;
		stage = 0;
	}

	internal static void Cleanup()
	{
		Stop();
		PayphoneHits.Cleanup();
		AgencySuv.Stop(delete: true);
	}
}
