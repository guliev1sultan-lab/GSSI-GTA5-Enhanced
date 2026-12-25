using System;
using System.Collections.Generic;
using System.Windows.Forms;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class ImaniTech
{
	internal const int ModSlot = 44;
	internal const int ModRemote = 0;
	internal const int ModJammer = 1;
	private const float RcRange = 1000f;

	private static readonly string[] ModelNames = new string[20]
	{
		"DEITY", "GRANGER2", "BUFFALO4", "JUBILEE", "PATRIOT3", "CHAMPION", "GREENWOOD", "OMNISEGT", "VIRTUE", "R300",
		"STINGERTT", "BUFFALO5", "COUREUR", "MONSTROCITI", "ALEUTIAN", "TURISMO3", "BALLER8", "TERMINUS", "ENVISAGE", "PARAGON3"
	};

	private static HashSet<int> models;

	internal static bool IsImaniModel(int hash)
	{
		if (models == null)
		{
			models = new HashSet<int>();
			foreach (string n in ModelNames) models.Add(Game.GenerateHash(n));
		}
		return models.Contains(hash);
	}

	internal static string ModName(int idx)
	{
		return idx == ModJammer ? "Глушилка ракет с наведением" : "Блок дистанционного управления";
	}

	internal static long Price(int idx)
	{
		if (idx < 0) return 0L;
		return idx == ModJammer ? 400000L : 235000L;
	}

	internal static string Describe(int idx)
	{
		if (idx == ModRemote) return "блок ДУ";
		if (idx == ModJammer) return "глушилка";
		return "нет";
	}

	internal static string HowTo(int idx)
	{
		if (idx == ModRemote) return "Блок ДУ: выйдите из машины и нажмите ~b~Ctrl+R~s~ — управлять ею на расстоянии, ~b~F~s~ — выйти.";
		if (idx == ModJammer) return "Глушилка: пока вы в этой машине, ракеты с самонаведением её не захватывают.";
		return "Технологии Имани сняты.";
	}

	internal static int Installed(Vehicle v)
	{
		if (v == null || !v.Exists() || !IsImaniModel(v.Model.Hash)) return -1;
		try
		{
			return Function.Call<int>(Hash.GET_VEHICLE_MOD, v.Handle, ModSlot);
		}
		catch
		{
			return -1;
		}
	}

	private static Vehicle jammed;
	private static Vehicle rcCar;
	private static bool wasInRcCar;
	private static bool hintShown;
	private static bool jamHintShown;
	private static int nextCheck;
	private static bool keyWas;

	private static bool rc;
	private static Vehicle rcDriving;
	private static Ped body;
	private static Vector3 bodyPos;
	private static float bodyHeading;
	private static float bodyHp;
	private static bool wasInvincible;
	private static int oldCamMode = -1;
	private static int rcStarted;

	internal static bool RemoteActive => rc;

	internal static void Tick()
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;
		bool key = Game.IsKeyPressed(Keys.ControlKey) && Game.IsKeyPressed(Keys.R);
		bool keyDown = key && !keyWas;
		keyWas = key;
		if (rc)
		{
			RcTick(me, keyDown);
			return;
		}
		if (Game.GameTime >= nextCheck)
		{
			nextCheck = Game.GameTime + 250;
			JammerCheck(me);
			TrackRcCar(me);
		}
		if (keyDown && !me.IsDead && !me.IsInVehicle()) TryStartRc(me);
	}

	private static void JammerCheck(Ped me)
	{
		Vehicle v = (!me.IsDead && me.IsInVehicle()) ? me.CurrentVehicle : null;
		bool want = v != null && Installed(v) == ModJammer;
		if (jammed != null && (!want || jammed != v))
		{
			if (jammed.Exists()) SetLockable(jammed, true);
			GssiLog.Write("imani: jammer off");
			jammed = null;
		}
		if (want && jammed == null)
		{
			SetLockable(v, false);
			jammed = v;
			GssiLog.Write("imani: jammer on model=" + v.Model.Hash);
			if (!jamHintShown)
			{
				jamHintShown = true;
				Notification.PostTicker("~g~Глушилка ракет включена~s~ — пока вы в машине, ракеты с наведением её не захватят.", isImportant: false);
			}
		}
	}

	private static void SetLockable(Vehicle v, bool on)
	{
		try
		{

			Function.Call(Hash.SET_VEHICLE_ALLOW_HOMING_MISSLE_LOCKON, v.Handle, on, false);
		}
		catch (Exception ex)
		{
			GssiLog.Write("imani: lockon " + ex.Message);
		}
	}

	private static void TrackRcCar(Ped me)
	{
		Vehicle v = me.IsInVehicle() ? me.CurrentVehicle : null;
		bool inRc = v != null && v.Driver == me && Installed(v) == ModRemote;
		if (inRc)
		{
			rcCar = v;
		}
		else if (wasInRcCar && !me.IsDead && !me.IsInVehicle() && rcCar != null && rcCar.Exists() && !hintShown)
		{
			hintShown = true;
			Notification.PostTicker("Блок ДУ: ~b~Ctrl+R~s~ — управлять машиной на расстоянии, ~b~F~s~ — выйти.", isImportant: false);
		}
		wasInRcCar = inRc;
		if (rcCar != null && (!rcCar.Exists() || rcCar.IsDead)) rcCar = null;
	}

	private static void TryStartRc(Ped me)
	{
		Vehicle v = rcCar;
		if (v == null || !v.Exists() || v.IsDead || Installed(v) != ModRemote)
		{
			Vehicle last = Game.Player.LastVehicle;
			v = (last != null && last.Exists() && !last.IsDead && Installed(last) == ModRemote) ? last : null;
		}
		if (v == null) return;
		if (VehicleWorkshop.Visible || AgencyGarage.ManagesVehicle(v) || VehicleWorkshop.ManagesVehicle(v))
		{
			Notification.PostTicker("Машина стоит в гараже — дистанционное управление только на улице.", isImportant: false);
			return;
		}
		if (v.Position.DistanceTo(me.Position) > RcRange)
		{
			Notification.PostTicker("~r~Машина слишком далеко~s~ для блока ДУ (дальше 1 км).", isImportant: false);
			return;
		}
		Ped drv = v.Driver;
		if (drv != null && drv.Exists() && drv != me)
		{
			Notification.PostTicker("~r~За рулём кто-то есть.", isImportant: false);
			return;
		}
		if (me.IsRagdoll || me.IsFalling || me.IsSwimming || me.IsGettingIntoVehicle || me.IsClimbing)
		{
			return;
		}
		StartRc(me, v);
	}

	private static void StartRc(Ped me, Vehicle v)
	{
		Ped clone = null;
		try
		{
			bodyPos = me.Position;
			bodyHeading = me.Heading;
			clone = me.Clone(true);
			if (clone == null || !clone.Exists())
			{
				GssiLog.Write("imani: rc clone failed");
				return;
			}
			clone.IsPersistent = true;
			clone.Position = bodyPos;
			clone.Heading = bodyHeading;
			clone.BlockPermanentEvents = true;
			clone.Health = me.Health;
			clone.Armor = me.Armor;
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, clone.Handle, "WORLD_HUMAN_STAND_MOBILE", 0, true);
			try
			{
				Blip b = clone.AddBlip();
				b.Name = "Вы (блок ДУ)";
				b.Scale = 0.7f;
			}
			catch
			{
			}
			body = clone;
			bodyHp = clone.HealthFloat;
			wasInvincible = me.IsInvincible;
			me.IsInvincible = true;
			me.IsVisible = false;
			me.SetIntoVehicle(v, VehicleSeat.Driver);
			v.IsEngineRunning = true;
			oldCamMode = Function.Call<int>(Hash.GET_FOLLOW_VEHICLE_CAM_VIEW_MODE);
			if (oldCamMode == 4) Function.Call(Hash.SET_FOLLOW_VEHICLE_CAM_VIEW_MODE, 1);
			rcDriving = v;
			rc = true;
			rcStarted = Game.GameTime;
			Audio.PlaySoundFrontend("Remote_Control_Open", "PI_Menu_Sounds");
			Notification.PostTicker("~b~Дистанционное управление~s~. ~b~F~s~ (или Ctrl+R) — выйти.", isImportant: false);
			GssiLog.Write("imani: rc start model=" + v.Model.Hash + " dist=" + v.Position.DistanceTo(bodyPos).ToString("0"));
		}
		catch (Exception ex)
		{
			GssiLog.Write("imani: rc start " + ex.Message);
			if (rc)
			{
				EndRc("error", false);
			}
			else
			{
				me.IsVisible = true;
				me.IsInvincible = wasInvincible;
				if (clone != null && clone.Exists()) clone.Delete();
				body = null;
			}
		}
	}

	private static void RcTick(Ped me, bool keyDown)
	{
		Game.DisableControlThisFrame(GTA.Control.VehicleExit);
		if (me.IsDead)
		{
			EndRc("player dead", false);
			return;
		}
		if (rcDriving == null || !rcDriving.Exists() || rcDriving.IsDead)
		{
			Notification.PostTicker("~r~Машина уничтожена~s~ — связь с блоком ДУ потеряна.", isImportant: true);
			EndRc("car destroyed", true);
			return;
		}
		if (!me.IsInVehicle(rcDriving))
		{
			EndRc("player left car", true);
			return;
		}
		if (body == null || !body.Exists() || body.IsDead || body.HealthFloat < bodyHp - 1f)
		{
			Notification.PostTicker("~r~На вас напали~s~ — управление прервано.", isImportant: true);
			EndRc("body attacked", true);
			return;
		}
		if (rcDriving.Position.DistanceTo(bodyPos) > RcRange)
		{
			Notification.PostTicker("~r~Сигнал потерян~s~ — машина дальше 1 км.", isImportant: true);
			EndRc("out of range", true);
			return;
		}
		bool exitPressed = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)GTA.Control.VehicleExit);
		if ((exitPressed || keyDown) && Game.GameTime - rcStarted > 500)
		{
			EndRc("exit key", true);
		}
	}

	private static void EndRc(string why, bool fade)
	{
		rc = false;
		Ped me = Game.Player.Character;
		Ped b = body;
		Vehicle v = rcDriving;
		body = null;
		rcDriving = null;
		bool bodyDead = b == null || !b.Exists() || b.IsDead;
		int hp = (!bodyDead) ? b.Health : 0;
		int armor = (b != null && b.Exists()) ? b.Armor : 0;
		try
		{
			if (fade)
			{
				GTA.UI.Screen.FadeOut(250);
				Script.Wait(300);
			}
			if (v != null && v.Exists() && !v.IsDead)
			{
				Function.Call(Hash.BRING_VEHICLE_TO_HALT, v.Handle, 2f, 1, false);
			}
			if (me != null && me.Exists())
			{
				Function.Call(Hash.CLEAR_PED_TASKS_IMMEDIATELY, me.Handle);
				DeleteBody(b);
				me.Position = bodyPos;
				me.Heading = bodyHeading;
				me.IsVisible = true;
				me.IsInvincible = wasInvincible;
				if (!me.IsDead && b != null)
				{
					if (bodyDead) me.Kill();
					else
					{
						me.Health = hp;
						me.Armor = armor;
					}
				}
			}
			if (v != null && v.Exists() && !v.IsDead && !v.IsInAir)
			{
				v.Velocity = Vector3.Zero;
			}
			if (oldCamMode >= 0) Function.Call(Hash.SET_FOLLOW_VEHICLE_CAM_VIEW_MODE, oldCamMode);
			oldCamMode = -1;
		}
		catch (Exception ex)
		{
			GssiLog.Write("imani: rc end " + ex.Message);
		}
		finally
		{
			DeleteBody(b);
			if (fade) GTA.UI.Screen.FadeIn(400);
		}
		try
		{
			Audio.PlaySoundFrontend("Remote_Control_Close", "PI_Menu_Sounds");
		}
		catch
		{
		}
		GssiLog.Write("imani: rc end (" + why + ")");
	}

	private static void DeleteBody(Ped b)
	{
		try
		{
			if (b != null && b.Exists())
			{
				if (b.AttachedBlip != null) b.AttachedBlip.Delete();
				b.Delete();
			}
		}
		catch
		{
		}
	}

	internal static void Shutdown()
	{
		if (rc) EndRc("script stop", false);
		if (jammed != null && jammed.Exists()) SetLockable(jammed, true);
		jammed = null;
	}
}

public sealed class ImaniTechScript : Script
{
	public ImaniTechScript()
	{
		Interval = 0;
		Tick += delegate
		{
			try
			{
				ImaniTech.Tick();
			}
			catch (Exception ex)
			{
				GssiLog.Write("imani tick: " + ex.Message);
			}
		};
		Aborted += delegate
		{
			try
			{
				ImaniTech.Shutdown();
			}
			catch
			{
			}
		};
	}
}
