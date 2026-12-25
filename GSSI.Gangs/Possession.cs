using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Gangs;

public class Possession
{
	private const float FatalShare = 0.3f;

	private readonly GangWar gw;

	private readonly Random rnd = new Random();

	private Ped original;

	private Ped body;

	private RelationshipGroup playerGroup;

	private bool originalFrozen;

	private Settings S => gw.S;

	public bool Active { get; private set; }

	public int District { get; private set; }

	public Possession(GangWar gw)
	{
		this.gw = gw;
	}

	public int Available(Zone zone)
	{
		if (Active || string.IsNullOrEmpty(S.MyGangId))
		{
			return 0;
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists() || character.IsDead || Function.Call<bool>(Hash.GET_MISSION_FLAG))
		{
			return 0;
		}
		int defendingDistrict = gw.Feds.DefendingDistrict;
		if (defendingDistrict != 0 && (zone == null || zone.District != defendingDistrict))
		{
			return defendingDistrict;
		}
		return gw.Map.Wars.FirstOrDefault((WarState w) => (w.Defender == S.MyGangId || w.Attacker == S.MyGangId) && gw.Map.DistrictActive(w.District, S) && (zone == null || zone.District != w.District))?.District ?? 0;
	}

	public void Toggle(Zone zone)
	{
		if (Active)
		{
			Return(lost: false);
			return;
		}
		int num = Available(zone);
		if (num == 0)
		{
			Toast.Show(Loc.T("pos.title"), Loc.T("pos.none"), Theme.Accent);
		}
		else
		{
			Start(num);
		}
	}

	public void Start(int district)
	{
		Gang gang = S.Find(S.MyGangId);
		original = Game.Player.Character;
		if (gang == null || original == null || !original.Exists())
		{
			return;
		}
		Stats.Add("possessions", 1L);
		List<Zone> list = gw.Map.DistrictZones(district);
		if (list == null || list.Count == 0)
		{
			return;
		}
		Vector2 vector = gw.Map.DistrictCenter(district);
		Fade(@out: true);
		Function.Call(Hash.SET_FOCUS_POS_AND_VEL, vector.X, vector.Y, 50f, 0f, 0f, 0f);
		Function.Call(Hash.NEW_LOAD_SCENE_START_SPHERE, vector.X, vector.Y, 50f, 250f, 0);
		for (int i = 0; i < 150; i++)
		{
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, vector.X, vector.Y, 50f);
			Function.Call(Hash.REQUEST_PATH_NODES_IN_AREA_THIS_FRAME, vector.X - 300f, vector.Y - 300f, vector.X + 300f, vector.Y + 300f);
			if (i > 20 && Function.Call<bool>(Hash.IS_NEW_LOAD_SCENE_LOADED) && Function.Call<bool>(Hash.ARE_NODES_LOADED_FOR_AREA, vector.X - 300f, vector.Y - 300f, vector.X + 300f, vector.Y + 300f))
			{
				break;
			}
			Frame.Wait(40);
		}
		Vector3 vector2 = Vector3.Zero;
		for (int j = 0; j < 12; j++)
		{
			if (!(vector2 == Vector3.Zero))
			{
				break;
			}
			Zone zone = list[rnd.Next(list.Count)];
			Vector3 vector3 = GangAi.FindGround(new Vector2(zone.X1 + (float)rnd.NextDouble() * (zone.X2 - zone.X1), zone.Y1 + (float)rnd.NextDouble() * (zone.Y2 - zone.Y1)), 50f);
			if (vector3 != Vector3.Zero && GangAi.InZones(list, vector3))
			{
				vector2 = vector3;
			}
		}
		Function.Call(Hash.NEW_LOAD_SCENE_STOP);
		if (vector2 == Vector3.Zero || (body = gw.Ai.SpawnGangPed(gang, vector2)) == null)
		{
			Function.Call(Hash.CLEAR_FOCUS);
			Fade(@out: false);
			Toast.Show(Loc.T("pos.title"), Loc.T("pos.fail"), Theme.Accent);
			return;
		}
		Toughen(body);
		playerGroup = original.RelationshipGroup;
		gw.Ai.SuspendCompanions(original);
		Function.Call(Hash.SET_ENTITY_INVINCIBLE, original, true);
		Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, original, true);
		original.IsPersistent = true;
		originalFrozen = !original.IsInVehicle();
		if (originalFrozen)
		{
			Function.Call(Hash.FREEZE_ENTITY_POSITION, original, true);
		}
		Function.Call(Hash.CHANGE_PLAYER_PED, Game.Player, body, true, true);
		body.RelationshipGroup = playerGroup;
		Function.Call(Hash.CLEAR_FOCUS);
		Active = true;
		District = district;
		Fade(@out: false);
		Toast.Show(Loc.T("pos.title"), gw.Map.AreaName(district), Col.Rgb(gang.Color), Loc.T("pos.start.note"));
		Log.Write($"Possession: fighter in district {district}.");
	}

	private void Toughen(Ped ped)
	{
		Function.Call(Hash.SET_PED_MAX_HEALTH, ped, S.PossessHealth);
		Function.Call(Hash.SET_ENTITY_HEALTH, ped, S.PossessHealth);
		Function.Call(Hash.SET_PED_SUFFERS_CRITICAL_HITS, ped, false);
		ped.Armor = 100;
		ped.Weapons.Give(WeaponHash.MicroSMG, 600, equipNow: true, isAmmoLoaded: true);
		ped.Weapons.Give(WeaponHash.Pistol, 200, equipNow: false, isAmmoLoaded: true);
	}

	public void Tick()
	{
		if (!Active)
		{
			return;
		}
		bool flag = gw.Feds.DefendingDistrict == District;
		if (body == null || !body.Exists() || body.IsDead || (float)body.Health < (float)body.MaxHealth * 0.3f)
		{
			if (flag)
			{
				if (gw.Feds.OnBodyLost())
				{
					Rebody();
				}
				else if (Active)
				{
					Return(lost: false);
				}
			}
			else
			{
				Return(lost: true);
			}
		}
		else if (gw.Wars.WarIn(District) == null && !flag)
		{
			Return(lost: false);
		}
	}

	private void Rebody()
	{
		Gang gang = S.Find(S.MyGangId);
		Ped ped = body;
		Vector3 vector = ((ped != null && ped.Exists()) ? ped.Position : Vector3.Zero);
		List<Zone> list = gw.Map.DistrictZones(District);
		if (list == null || list.Count == 0)
		{
			Return(lost: false);
			return;
		}
		Vector3 vector2 = Vector3.Zero;
		for (int i = 0; i < 12; i++)
		{
			if (!(vector2 == Vector3.Zero))
			{
				break;
			}
			Zone zone = list[rnd.Next(list.Count)];
			Vector3 vector3 = GangAi.FindGround((i < 6 && vector != Vector3.Zero) ? new Vector2(vector.X + (float)(rnd.NextDouble() - 0.5) * 80f, vector.Y + (float)(rnd.NextDouble() - 0.5) * 80f) : new Vector2(zone.X1 + (float)rnd.NextDouble() * (zone.X2 - zone.X1), zone.Y1 + (float)rnd.NextDouble() * (zone.Y2 - zone.Y1)), (vector != Vector3.Zero) ? vector.Z : 50f);
			if (vector3 != Vector3.Zero && GangAi.InZones(list, vector3))
			{
				vector2 = vector3;
			}
		}
		Ped ped2 = ((gang == null || vector2 == Vector3.Zero) ? null : gw.Ai.SpawnGangPed(gang, vector2));
		if (ped2 == null)
		{
			Return(lost: false);
			return;
		}
		Toughen(ped2);
		Fade(@out: true);
		Function.Call(Hash.CHANGE_PLAYER_PED, Game.Player, ped2, true, true);
		ped2.RelationshipGroup = playerGroup;
		body = ped2;
		if (ped != null && ped.Exists())
		{
			Function.Call(Hash.SET_ENTITY_HEALTH, ped, 0);
			ped.MarkAsNoLongerNeeded();
		}
		Fade(@out: false);
		Stats.Add("possessions", 1L);
		Toast.Show(Loc.T("pos.title"), Loc.T("fed.nextbody"), new Col(60, 110, 240));
	}

	public void Return(bool lost)
	{
		if (!Active)
		{
			return;
		}
		Active = false;
		Fade(@out: true);
		if (original != null && original.Exists())
		{
			Function.Call(Hash.CHANGE_PLAYER_PED, Game.Player, original, true, true);
			if (originalFrozen)
			{
				Function.Call(Hash.FREEZE_ENTITY_POSITION, original, false);
			}
			Function.Call(Hash.SET_ENTITY_INVINCIBLE, original, false);
			Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, original, false);
			gw.Ai.ResumeCompanions(original);
		}
		if (body != null && body.Exists())
		{
			if (lost)
			{
				Function.Call(Hash.SET_ENTITY_HEALTH, body, 0);
			}
			body.MarkAsNoLongerNeeded();
		}
		body = null;
		Fade(@out: false);
		if (lost)
		{
			gw.Wars.Forfeit(District);
			Toast.Show(Loc.T("pos.title"), Loc.T("pos.lost"), Theme.Accent, Loc.T("pos.lost.note"));
		}
		Log.Write($"Possession over (lost: {lost}).");
	}

	private static void Fade(bool @out)
	{
		Function.Call(@out ? Hash.DO_SCREEN_FADE_OUT : Hash.DO_SCREEN_FADE_IN, 400);
		if (!@out)
		{
			return;
		}
		for (int i = 0; i < 30; i++)
		{
			if (Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT))
			{
				break;
			}
			Frame.Wait(20);
		}
	}

	public void Shutdown()
	{
		if (Active)
		{
			Return(lost: false);
		}
	}
}
