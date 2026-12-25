using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal static class SirenKit
{
	internal const long Price = 40000;
	internal const string Sound = "VEHICLES_HORNS_SIREN_1";
	internal static readonly string[] Models = { "", "longlightbar", "longlightbarred", "lightbartwosticks" };
	internal static readonly string[] Names = { "", "Балка красно-синяя", "Балка красная", "Две стойки" };

	private static readonly Dictionary<string, int> kits = new Dictionary<string, int>();
	private static bool loaded;

	internal static int PreviewUntil, PreviewVariant;
	internal static Vehicle PreviewCar;
	internal static int Rev;

	private static string FilePath => GssiLog.Dir == null ? null : Path.Combine(GssiLog.Dir, "sirens.txt");

	private static string Key(Vehicle v)
	{
		string plate = "";
		try { plate = (Function.Call<string>(Hash.GET_VEHICLE_NUMBER_PLATE_TEXT, v.Handle) ?? "").Trim().ToUpperInvariant(); } catch { }
		return plate + "#" + v.Model.Hash;
	}

	private static void Load()
	{
		if (loaded) return;
		loaded = true;
		try
		{
			string p = FilePath;
			if (p == null || !File.Exists(p)) return;
			foreach (string line in File.ReadAllLines(p))
			{
				string[] f = line.Split('|');
				if (f.Length < 2) continue;
				int l;
				if (!int.TryParse(f[1], out l) || l <= 0) continue;

				bool modern = f.Length >= 3 && f[2] == "m";
				kits[f[0]] = modern && l < Models.Length ? l : 1;
			}
		}
		catch (Exception ex) { GssiLog.Write("siren kit: не прочитан sirens.txt — " + ex.Message); }
	}

	private static void Save()
	{
		try
		{
			string p = FilePath;
			if (p == null) return;
			var lines = new List<string>();
			foreach (var kv in kits) lines.Add(kv.Key + "|" + kv.Value + "|m");
			string tmp = p + ".tmp";
			File.WriteAllLines(tmp, lines.ToArray());
			File.Copy(tmp, p, true);
			File.Delete(tmp);
		}
		catch (Exception ex) { GssiLog.Write("siren kit: не записан sirens.txt — " + ex.Message); }
	}

	internal static int Variant(Vehicle v)
	{
		Load();
		int k;
		return v != null && v.Exists() && kits.TryGetValue(Key(v), out k) ? k : 0;
	}

	internal static bool Has(Vehicle v) => Variant(v) > 0;

	internal static void Set(Vehicle v, int variant)
	{
		Load();
		if (v == null || !v.Exists()) return;
		string key = Key(v);
		if (variant > 0 && variant < Models.Length) kits[key] = variant; else kits.Remove(key);
		Save();
		Rev++;
		GssiLog.Write("siren kit: " + key + (variant > 0 ? " — поставлена «" + Names[variant] + "»" : " — сняты"));
	}

	internal static void Preview(Vehicle v, int variant)
	{
		PreviewCar = v; PreviewVariant = variant; PreviewUntil = variant > 0 ? Game.GameTime + 8000 : 0;
		Rev++;
	}
}

public class SirenKitScript : Script
{
	private Vehicle car;
	private Vehicle bar;
	private int barOn, barVariant, barRev = -1;
	private bool lightsOn, soundOn, held;
	private int soundId = -1, holdId = -1, hintedFor, checkAt, hornAt, errAt, modelAskAt, variant, sirenAt, missLog;

	public SirenKitScript()
	{
		Tick += OnTick;
		Aborted += (s, e) => { StopSound(); HoldSound(false); DropBar(); };
		Interval = 0;
	}

	private void StopSound()
	{
		if (soundId >= 0)
		{
			try { Function.Call(Hash.STOP_SOUND, soundId); Function.Call(Hash.RELEASE_SOUND_ID, soundId); } catch { }
			soundId = -1;
		}
	}

	private void StartSound()
	{
		StopSound();
		if (car == null || !car.Exists()) return;
		soundId = Function.Call<int>(Hash.GET_SOUND_ID);
		Function.Call(Hash.PLAY_SOUND_FROM_ENTITY, soundId, SirenKit.Sound, car.Handle, 0, false, 0);
	}

	private void HoldSound(bool on)
	{
		if (on)
		{
			if (holdId >= 0 || car == null || !car.Exists()) return;
			holdId = Function.Call<int>(Hash.GET_SOUND_ID);
			if (holdId < 0) return;
			Function.Call(Hash.PLAY_SOUND_FROM_ENTITY, holdId, "VEHICLES_HORNS_POLICE_WARNING", car.Handle, 0, false, 0);
		}
		else if (holdId >= 0)
		{
			try { Function.Call(Hash.STOP_SOUND, holdId); Function.Call(Hash.RELEASE_SOUND_ID, holdId); } catch { }
			holdId = -1;
		}
	}

	private void DropBar()
	{
		try { if (bar != null && bar.Exists()) { Function.Call(Hash.SET_VEHICLE_SIREN, bar.Handle, false); bar.IsPersistent = true; bar.Delete(); } } catch { }
		bar = null; barOn = 0; barVariant = 0;
	}

	private static void ReadOffset(out float dy, out float dz)
	{
		dy = 0f; dz = 0f;
		try
		{
			string f = GssiLog.Dir == null ? null : Path.Combine(GssiLog.Dir, "siren-offset.txt");
			if (f == null || !File.Exists(f)) return;
			string[] p = File.ReadAllText(f).Trim().Replace(',', '.').Split(new[] { ' ', '\t', ';' }, StringSplitOptions.RemoveEmptyEntries);
			if (p.Length > 0) float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out dy);
			if (p.Length > 1) float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out dz);
		}
		catch { }
	}

	private static Vector3 RoofPoint(Vehicle v)
	{
		Vector3 mn, mx;
		(mn, mx) = v.Model.Dimensions;
		float y = -0.25f;
		try
		{
			int a = Function.Call<int>(Hash.GET_ENTITY_BONE_INDEX_BY_NAME, v.Handle, "windscreen");
			int b = Function.Call<int>(Hash.GET_ENTITY_BONE_INDEX_BY_NAME, v.Handle, "windscreen_r");
			if (a >= 0 && b >= 0)
			{
				Vector3 wa = Function.Call<Vector3>(Hash.GET_WORLD_POSITION_OF_ENTITY_BONE, v.Handle, a);
				Vector3 wb = Function.Call<Vector3>(Hash.GET_WORLD_POSITION_OF_ENTITY_BONE, v.Handle, b);
				Vector3 la = Function.Call<Vector3>(Hash.GET_OFFSET_FROM_ENTITY_GIVEN_WORLD_COORDS, v.Handle, wa.X, wa.Y, wa.Z);
				Vector3 lb = Function.Call<Vector3>(Hash.GET_OFFSET_FROM_ENTITY_GIVEN_WORLD_COORDS, v.Handle, wb.X, wb.Y, wb.Z);
				if (Math.Abs(la.Y - lb.Y) > 0.4f) y = la.Y * 0.62f + lb.Y * 0.38f;
			}
		}
		catch { }
		float z = mx.Z - 0.03f;
		try
		{
			Vector3 top = Function.Call<Vector3>(Hash.GET_OFFSET_FROM_ENTITY_IN_WORLD_COORDS, v.Handle, 0f, y, mx.Z + 1.2f);
			Vector3 bot = Function.Call<Vector3>(Hash.GET_OFFSET_FROM_ENTITY_IN_WORLD_COORDS, v.Handle, 0f, y, mn.Z);
			RaycastResult r = World.Raycast(top, bot, IntersectFlags.Vehicles, null);
			if (r.DidHit && r.HitEntity != null && r.HitEntity.Handle == v.Handle)
			{
				Vector3 l = Function.Call<Vector3>(Hash.GET_OFFSET_FROM_ENTITY_GIVEN_WORLD_COORDS, v.Handle, r.HitPosition.X, r.HitPosition.Y, r.HitPosition.Z);
				if (l.Z > mn.Z + 0.5f) z = l.Z;
			}
		}
		catch { }
		return new Vector3(0f, y, z);
	}

	private bool EnsureBar(Vehicle target, int kind)
	{
		if (bar != null && bar.Exists() && barOn == target.Handle && barVariant == kind && barRev == SirenKit.Rev) return true;
		DropBar();
		barRev = SirenKit.Rev;
		if (kind <= 0 || kind >= SirenKit.Models.Length) return false;
		Model m = new Model(SirenKit.Models[kind]);
		if (!m.IsInCdImage || !m.IsValid)
		{
			if (Game.GameTime >= missLog) { missLog = Game.GameTime + 60000; GssiLog.Write("siren kit: модели «" + SirenKit.Models[kind] + "» нет в игре (пакет gssilights не загружен)"); }
			return false;
		}
		if (!m.IsLoaded) { if (Game.GameTime >= modelAskAt) { modelAskAt = Game.GameTime + 400; m.Request(); } barRev = -1; return false; }
		Vector3 pos = target.Position;
		Vehicle g = World.CreateVehicle(m, new Vector3(pos.X, pos.Y, pos.Z + 25f), target.Heading);
		m.MarkAsNoLongerNeeded();
		if (g == null || !g.Exists()) { barRev = -1; return false; }
		g.IsPersistent = true;
		g.IsInvincible = true;
		g.LockStatus = VehicleLockStatus.CannotEnter;
		Function.Call(Hash.SET_ENTITY_COLLISION, g.Handle, false, false);
		Function.Call(Hash.SET_VEHICLE_ENGINE_ON, g.Handle, false, true, true);
		Function.Call(Hash.SET_VEHICLE_HAS_MUTED_SIRENS, g.Handle, true);
		Function.Call(Hash.SET_VEHICLE_DOORS_LOCKED_FOR_ALL_PLAYERS, g.Handle, true);
		Function.Call(Hash.SET_VEHICLE_UNDRIVEABLE, g.Handle, true);
		Vector3 roof = RoofPoint(target);
		Vector3 gmn, gmx;
		(gmn, gmx) = g.Model.Dimensions;
		float dy, dz;
		ReadOffset(out dy, out dz);
		float y = roof.Y + dy, z = roof.Z - gmn.Z + dz;
		Function.Call(Hash.ATTACH_ENTITY_TO_ENTITY, g.Handle, target.Handle, 0, 0f, y, z, 0f, 0f, 0f, false, false, false, false, 2, true);
		bar = g; barOn = target.Handle; barVariant = kind;
		GssiLog.Write("siren kit: балка «" + SirenKit.Names[kind] + "» на крыше (вперёд " + y.ToString("0.00") + ", вверх " + z.ToString("0.00") + "; крыша " + roof.Z.ToString("0.00") + ", низ балки " + gmn.Z.ToString("0.00") + ", размер " + (gmx.X - gmn.X).ToString("0.00") + "x" + (gmx.Y - gmn.Y).ToString("0.00") + "x" + (gmx.Z - gmn.Z).ToString("0.00") + ")");
		return true;
	}

	private void Lights(bool on)
	{
		if (bar == null || !bar.Exists()) return;
		Function.Call(Hash.SET_VEHICLE_SIREN, bar.Handle, on);
		if (on) Function.Call(Hash.SET_VEHICLE_HAS_MUTED_SIRENS, bar.Handle, true);
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			int now = Game.GameTime;
			if (Game.IsLoading) return;
			Ped me = Game.Player.Character;
			Vehicle v = me != null && me.Exists() && me.IsInVehicle() ? me.CurrentVehicle : null;
			bool driver = v != null && v.Exists() && v.Driver == me;

			bool preview = SirenKit.PreviewCar != null && SirenKit.PreviewCar.Exists() && now < SirenKit.PreviewUntil && SirenKit.PreviewVariant > 0;
			if (preview)
			{
				if (EnsureBar(SirenKit.PreviewCar, SirenKit.PreviewVariant) && now >= sirenAt) { sirenAt = now + 500; Lights(true); }
				return;
			}
			if (SirenKit.PreviewUntil != 0) { SirenKit.PreviewUntil = 0; SirenKit.Rev++; }

			if (driver && (car == null || car.Handle != v.Handle || now >= checkAt))
			{
				if (car == null || car.Handle != v.Handle) { StopSound(); HoldSound(false); DropBar(); lightsOn = false; soundOn = false; car = v; }
				checkAt = now + 2000;
				variant = SirenKit.Variant(v);
				if (variant > 0 && hintedFor != v.Handle && !VehicleWorkshop.Active)
				{
					hintedFor = v.Handle;
					GTA.UI.Screen.ShowHelpText("Мигалки и сирена: коротко E — вкл/выкл, держать E — сирена-предупреждение.", 6000, true, false);
				}
				if (variant == 0 && (lightsOn || soundOn)) { lightsOn = false; soundOn = false; StopSound(); }
			}

			if (driver && variant > 0 && car != null && car.Handle == v.Handle && !VehicleWorkshop.Active && !FuelSystem.Busy && !GssiHint.ModWindowOpen && !Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE))
			{

				Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 86, true);
				bool horn = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, 86);
				if (horn)
				{
					if (hornAt == 0) hornAt = now;
					if (now - hornAt > 300 && !held) { held = true; HoldSound(true); GssiLog.Write("siren kit: E зажата — сирена-предупреждение"); }
				}
				else if (hornAt != 0)
				{
					HoldSound(false);
					if (!held)
					{
						lightsOn = !lightsOn;
						if (lightsOn != soundOn) { soundOn = lightsOn; if (soundOn) StartSound(); else StopSound(); }
						sirenAt = 0;
						GssiLog.Write("siren kit: E — мигалки и сирена " + (lightsOn ? "вкл" : "выкл"));
					}
					hornAt = 0; held = false;
				}
			}
			else if (hornAt != 0 || holdId >= 0) { HoldSound(false); hornAt = 0; held = false; }

			if (car != null)
			{
				if (!car.Exists() || car.IsDead) { StopSound(); HoldSound(false); DropBar(); lightsOn = false; soundOn = false; car = null; return; }
				if (!driver && soundOn) { soundOn = false; StopSound(); }
				if (variant == 0) { if (bar != null) DropBar(); return; }
				bool far = me != null && me.Exists() && car.Position.DistanceTo(me.Position) > 150f;
				if (far) { lightsOn = false; DropBar(); return; }

				if (EnsureBar(car, variant) && now >= sirenAt) { sirenAt = now + 700; Lights(lightsOn); }
			}
		}
		catch (Exception ex)
		{
			if (Game.GameTime > errAt) { errAt = Game.GameTime + 30000; GssiLog.Write("siren kit: ошибка " + ex.Message); }
		}
	}
}
