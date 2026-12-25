using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public sealed class HuntingScript : Script
{
	private sealed class Game1
	{
		public string Name; public string[] Models; public string Meat; public int GoodMin, GoodMax, PoorMin, PoorMax; public string Hide;
	}

	private static readonly Game1[] Animals =
	{
		new Game1 { Name = "олень", Models = new[] { "a_c_deer" }, Meat = "meat_venison", GoodMin = 3, GoodMax = 4, PoorMin = 1, PoorMax = 2, Hide = "hide_deer" },
		new Game1 { Name = "кабан", Models = new[] { "a_c_boar" }, Meat = "meat_boar", GoodMin = 2, GoodMax = 3, PoorMin = 1, PoorMax = 2, Hide = "hide_boar" },
		new Game1 { Name = "пума", Models = new[] { "a_c_mtlion" }, Meat = "meat_puma", GoodMin = 1, GoodMax = 2, PoorMin = 1, PoorMax = 1, Hide = "hide_puma" },
		new Game1 { Name = "койот", Models = new[] { "a_c_coyote" }, Meat = "meat_coyote", GoodMin = 1, GoodMax = 1, PoorMin = 1, PoorMax = 1, Hide = "hide_coyote" },
		new Game1 { Name = "кролик", Models = new[] { "a_c_rabbit_01", "a_c_rabbit_02" }, Meat = "meat_rabbit", GoodMin = 1, GoodMax = 1, PoorMin = 1, PoorMax = 1, Hide = "hide_rabbit" }
	};

	private sealed class Zone { public string Id, Name; public int Cells; public double Sx, Sy; public Blip Area, Icon; }

	private static readonly Zone[] Zones =
	{
		new Zone { Id = "MTCHIL", Name = "Чилиад" },
		new Zone { Id = "PALFOR", Name = "Палето-Форест" },
		new Zone { Id = "RATON", Name = "Ратон-Каньон" }
	};

	private static readonly string[] AllowedZones = { "MTCHIL", "CMSW", "PALFOR", "RATON" };
	private static readonly string[] KnifeNames = { "Knife", "SwitchBlade", "Dagger", "Machete", "Hatchet", "StoneHatchet" };
	private static readonly uint[] PoorCauses = { 2741846334u, 133987706u, 539292904u };
	private static readonly WeaponHash[] AutoWeapons =
	{
		WeaponHash.AssaultRifle, WeaponHash.CarbineRifle, WeaponHash.AdvancedRifle, WeaponHash.SpecialCarbine, WeaponHash.BullpupRifle, WeaponHash.CompactRifle,
		WeaponHash.CombatMG, WeaponHash.MicroSMG, WeaponHash.CombatPDW
	};

	private readonly Random rnd = new Random();
	private int nextSlow, nextScan, nextBlips = 4000;
	private bool zonesDone, wasIn;
	private string wasZone = "";
	private int zoneChangeAt;

	private Ped target;
	private Game1 targetKind;
	private bool targetPoor;
	private string targetWhy;

	private bool skinning;
	private int skinStart, skinEnd;
	private Ped skinTarget;
	private Game1 skinKind;
	private bool skinPoor;

	public HuntingScript()
	{
		Tick += (s, e) => { try { Step(); } catch (Exception ex) { GssiLog.Write("hunting: " + ex.Message); try { StopSkin(true); } catch { } } };
		Aborted += (s, e) => { try { StopSkin(true); } catch { } try { DeleteBlips(); } catch { } };
		Interval = 0;
	}

	private void DeleteBlips()
	{
		foreach (Zone z in Zones)
		{
			try { if (z.Area != null && z.Area.Exists()) z.Area.Delete(); } catch { }
			try { if (z.Icon != null && z.Icon.Exists()) z.Icon.Delete(); } catch { }
			z.Area = null; z.Icon = null;
		}
	}

	private void BuildZones()
	{
		zonesDone = true;
		for (float x = -2200f; x <= 2400f; x += 150f)
			for (float y = 3000f; y <= 7000f; y += 150f)
			{
				string zn = Function.Call<string>(Hash.GET_NAME_OF_ZONE, x, y, 100f);
				foreach (Zone z in Zones)
					if (zn == z.Id) { z.Cells++; z.Sx += x; z.Sy += y; }
			}
		foreach (Zone z in Zones)
		{
			if (z.Cells < 2) { GssiLog.Write("hunting: зона " + z.Id + " не найдена на сетке"); continue; }
			Vector3 c = new Vector3((float)(z.Sx / z.Cells), (float)(z.Sy / z.Cells), 0f);
			float r = (float)Math.Sqrt(z.Cells * 150.0 * 150.0 / Math.PI);
			try
			{
				z.Area = BlipReg.Make(c, r);
				if (z.Area != null) { z.Area.Color = BlipColor.Green; z.Area.Alpha = 70; z.Area.Name = "Зона охоты: " + z.Name; }
				z.Icon = BlipReg.Make(c);
				if (z.Icon != null)
				{
					z.Icon.Sprite = BlipSprite.Hunting;
					z.Icon.Color = BlipColor.Green;
					z.Icon.Scale = 0.9f;
					z.Icon.IsShortRange = true;
					z.Icon.Name = "Зона охоты: " + z.Name;
				}
			}
			catch (Exception ex) { GssiLog.Write("hunting: blip " + ex.Message); }
			GssiLog.Write("hunting: зона " + z.Name + " центр " + c.X.ToString("0") + "," + c.Y.ToString("0") + " радиус " + r.ToString("0") + " м (клеток " + z.Cells + ")");
		}
	}

	private static bool InZone(Vector3 p, out string zone)
	{
		zone = RpLoot.Zone(p);
		return Array.IndexOf(AllowedZones, zone) >= 0;
	}

	private void Step()
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;
		int now = Game.GameTime;
		if (!zonesDone && now > nextBlips) BuildZones();

		if (skinning) { SkinTick(me, now); return; }

		if (now >= nextSlow)
		{
			nextSlow = now + 600;
			ZoneMessages(me, now);
		}
		if (now >= nextScan)
		{
			nextScan = now + 300;
			Scan(me);
		}
		if (target != null && target.Exists() && RpLoot.Free(me))
		{
			bool knife = FindKnife(me, out WeaponHash kh);
			string head = "~INPUT_CONTEXT~ Разделать: " + targetKind.Name;
			if (!knife) GssiHint.Frame("Чтобы разделать " + targetKind.Name + ", нужен нож в оружии");
			else GssiHint.Frame(head + (targetPoor ? "~n~~o~Качество хуже: " + targetWhy + "~s~" : ""));
			if (knife && Game.IsControlJustPressed(Control.Context)) StartSkin(me, target, targetKind, targetPoor, kh);
		}
	}

	private void ZoneMessages(Ped me, int now)
	{
		bool inZ = InZone(me.Position, out string z) && !RpLoot.Indoors(me);
		if (inZ != wasIn || z != wasZone)
		{
			if (now - zoneChangeAt > 4000)
			{
				if (inZ && !wasIn) GTA.UI.Notification.PostTicker("~g~Охота:~s~ вы в зоне охоты. Олень, кабан, пума, койот, кролик. Разделывать — E рядом с тушей, нужен нож.", false);
				else if (!inZ && wasIn) GTA.UI.Notification.PostTicker("~g~Охота:~s~ вы вышли из зоны охоты.", false);
				zoneChangeAt = now;
			}
			wasIn = inZ;
			wasZone = z;
		}
	}

	private static bool FindKnife(Ped me, out WeaponHash hash)
	{
		hash = WeaponHash.Unarmed;
		try
		{
			foreach (string n in KnifeNames)
			{
				if (!Enum.TryParse(n, out WeaponHash w)) continue;
				if (me.Weapons.HasWeapon(w)) { hash = w; return true; }
			}
		}
		catch { }
		return false;
	}

	private Game1 KindOf(Ped p)
	{
		int h = p.Model.Hash;
		foreach (Game1 a in Animals)
			foreach (string m in a.Models)
				if (new Model(m).Hash == h) return a;
		return null;
	}

	private void Scan(Ped me)
	{
		target = null;
		if (!RpLoot.Free(me) || RpLoot.Indoors(me)) return;
		if (!InZone(me.Position, out string z)) return;
		Ped best = null; float bd = 2.6f; Game1 bk = null;
		foreach (Ped p in World.GetNearbyPeds(me.Position, 2.6f))
		{
			if (p == null || !p.Exists() || p.Handle == me.Handle || !p.IsDead || p.IsHuman) continue;
			Game1 k = KindOf(p);
			if (k == null) continue;
			float d = p.Position.DistanceTo(me.Position);
			if (d < bd) { bd = d; best = p; bk = k; }
		}
		if (best == null) return;
		target = best;
		targetKind = bk;
		targetPoor = IsPoor(best, me, out targetWhy);
	}

	private static bool IsPoor(Ped animal, Ped me, out string why)
	{
		why = null;
		uint cause = 0;
		try { cause = (uint)animal.CauseOfDeath; } catch { }
		Entity killer = null;
		try { killer = animal.Killer; } catch { }
		bool mine = killer != null && killer.Exists() && (killer.Handle == me.Handle || (killer is Vehicle && me.LastVehicle != null && killer.Handle == me.LastVehicle.Handle));
		if (killer is Vehicle) { why = "сбит машиной"; return true; }
		if (Array.IndexOf(PoorCauses, cause) >= 0) { why = "взрыв или удар машины"; return true; }
		foreach (WeaponHash w in AutoWeapons)
			if ((uint)w == cause) { why = "убит из автомата"; return true; }
		if (cause != 0)
		{
			uint grp = Function.Call<uint>(Hash.GET_WEAPONTYPE_GROUP, cause);
			if (grp == (uint)Game.GenerateHash("GROUP_SMG") || grp == (uint)Game.GenerateHash("GROUP_MG")) { why = "убит из автоматического оружия"; return true; }
			if (grp == (uint)Game.GenerateHash("GROUP_HEAVY") || grp == (uint)Game.GenerateHash("GROUP_THROWN")) { why = "убит взрывчаткой"; return true; }
		}
		if (!mine && killer != null) { why = "убит не вами"; return true; }
		return false;
	}

	private void StartSkin(Ped me, Ped animal, Game1 kind, bool poor, WeaponHash knife)
	{
		try { me.Weapons.Select(knife); } catch { }
		me.Heading = (animal.Position - me.Position).ToHeading();
		Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, me.Handle, "CODE_HUMAN_MEDIC_KNEEL", 0, true);
		skinning = true;
		skinStart = Game.GameTime;
		skinEnd = skinStart + 4000 + rnd.Next(2001);
		skinTarget = animal;
		skinKind = kind;
		skinPoor = poor;
		GssiLog.Write("hunting: разделка " + kind.Name + (poor ? " (качество хуже: " + targetWhy + ")" : ""));
	}

	private void SkinTick(Ped me, int now)
	{
		if (me.IsDead || me.IsInVehicle() || me.IsRagdoll || me.IsInCombat || skinTarget == null || !skinTarget.Exists())
		{
			StopSkin(true);
			GTA.UI.Notification.PostTicker("~g~Охота:~s~ разделка прервана.", false);
			return;
		}
		if (RpLoot.Interrupted(now - skinStart))
		{
			StopSkin(true);
			GTA.UI.Notification.PostTicker("~g~Охота:~s~ разделка прервана — туша осталась.", false);
			return;
		}
		float t = (float)(now - skinStart) / (skinEnd - skinStart);
		const float cx = 0.5f, cy = 0.88f, w = 0.22f, h = 0.018f;
		RpLoot.Rect(cx, cy, w + 0.004f, h + 0.006f, 0, 0, 0, 200);
		RpLoot.Rect(cx - w / 2f + Math.Min(1f, t) * w / 2f, cy, Math.Min(1f, t) * w, h, 242, 179, 76, 240);
		RpLoot.Text("Разделываете: " + skinKind.Name, cx, cy - 0.045f, 0.4f, 255, 255, 255);
		if (now >= skinEnd) FinishSkin();
	}

	private void FinishSkin()
	{
		Game1 k = skinKind;
		int meat = skinPoor ? rnd.Next(k.PoorMin, k.PoorMax + 1) : rnd.Next(k.GoodMin, k.GoodMax + 1);
		RpLoot.Give(k.Meat, meat);
		string hide;
		if (!skinPoor) { RpLoot.Give(k.Hide); hide = RpLoot.Name(k.Hide); }
		else if (rnd.Next(100) < 50) { RpLoot.Give("hide_torn"); hide = RpLoot.Name("hide_torn"); }
		else hide = null;
		try { if (skinTarget != null && skinTarget.Exists()) { skinTarget.IsPersistent = false; skinTarget.Delete(); } } catch { }
		string line = "~g~Охота:~s~ " + RpLoot.Name(k.Meat) + " ×" + meat + (hide != null ? ", " + hide : "") + (skinPoor ? " (качество хуже)" : "") + ". Сдайте скупщику.";
		GTA.UI.Notification.PostTicker(line, false);
		GssiLog.Write("hunting: добыча " + k.Meat + " x" + meat + (hide != null ? " + " + hide : "") + (skinPoor ? " [poor]" : ""));
		StopSkin(true);
	}

	private void StopSkin(bool clear)
	{
		if (skinning && clear)
		{
			try
			{
				Ped me = Game.Player.Character;
				if (me != null && me.Exists() && !me.IsDead) Function.Call(Hash.CLEAR_PED_TASKS, me.Handle);
			}
			catch { }
		}
		skinning = false;
		skinTarget = null;
		target = null;
	}
}
