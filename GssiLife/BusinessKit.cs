using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal static class BusinessKit
{
	private static readonly HashSet<int> enabled = new HashSet<int>();

	private static readonly Dictionary<int, string> appliedSig = new Dictionary<int, string>();
	internal static bool SetsChanged(int interior, string sig)
	{
		if (interior == 0) return false;
		if (appliedSig.TryGetValue(interior, out string was) && was == sig) return false;
		appliedSig[interior] = sig;
		return true;
	}

	internal static void EnableOnce(int id) { EnableOnce(id, Vector3.Zero); }
	internal static void EnableOnce(int id, Vector3 at)
	{
		if (id == 0) return;
		if (enabled.Contains(id)) { Pin(id, at, null); return; }
		enabled.Add(id);
		bool disabled = Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, id);
		if (disabled) Function.Call(Hash.DISABLE_INTERIOR, id, false);
		Function.Call(Hash.CAP_INTERIOR, id, false);
		Pin(id, at, null);
		if (disabled) GssiLog.Write("interior " + id + " was disabled in story mode - enabled once");
	}

	private sealed class PinInfo
	{
		public Vector3 Pos;
		public string Tag;
		public int Touched;
	}
	private static readonly Dictionary<int, PinInfo> pins = new Dictionary<int, PinInfo>();
	internal const float UnpinDistance = 300f;
	private const int PinGraceMs = 30000;

	internal static int PinnedCount => pins.Count;
	internal static bool IsPinned(int id) => id != 0 && pins.ContainsKey(id);

	internal static void Pin(int id, Vector3 at, string tag, bool again = false)
	{
		if (id == 0) return;
		if (pins.TryGetValue(id, out PinInfo p))
		{
			if (again) Function.Call(Hash.PIN_INTERIOR_IN_MEMORY, id);
			p.Touched = Game.GameTime;
			if (at != Vector3.Zero) p.Pos = at;
			if (tag != null) p.Tag = tag;
			return;
		}
		if (at == Vector3.Zero) at = Origin(id);
		Function.Call(Hash.PIN_INTERIOR_IN_MEMORY, id);
		pins[id] = new PinInfo { Pos = at, Tag = tag ?? "interior", Touched = Game.GameTime };
	}

	internal static void Unpin(int id)
	{
		if (id == 0) return;
		Function.Call(Hash.UNPIN_INTERIOR, id);
		pins.Remove(id);
		enabled.Remove(id);
	}

	private static Vector3 Origin(int id)
	{
		try
		{
			OutputArgument p = new OutputArgument();
			OutputArgument n = new OutputArgument();
			Function.Call(Hash.GET_INTERIOR_LOCATION_AND_NAMEHASH, id, p, n);
			return p.GetResult<Vector3>();
		}
		catch { return Vector3.Zero; }
	}

	private sealed class IplSet
	{
		public string[] Ipls;
		public bool On;
		public readonly HashSet<string> Ours = new HashSet<string>();
	}
	private static readonly Dictionary<string, IplSet> iplSets = new Dictionary<string, IplSet>();
	internal const float IplOn = 1300f;
	internal const float IplOff = 1500f;

	internal static void NearIpls(string key, string[] ipls, Vector3 at, float dist = -1f)
	{
		if (key == null || ipls == null) return;
		if (iplSets.TryGetValue(key, out IplSet s) && !ReferenceEquals(s.Ipls, ipls) && string.Join("|", s.Ipls) != string.Join("|", ipls))
		{
			ForgetIpls(key, true);
			s = null;
		}
		if (s == null)
		{
			s = new IplSet { Ipls = ipls };
			iplSets[key] = s;
		}
		if (dist < 0f)
		{
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists()) return;
			dist = me.Position.DistanceTo(at);
		}
		if (!s.On && dist <= IplOn)
		{
			foreach (string ipl in ipls)
			{
				if (Function.Call<bool>(Hash.IS_IPL_ACTIVE, ipl)) continue;
				Function.Call(Hash.REQUEST_IPL, ipl);
				s.Ours.Add(ipl);
			}
			s.On = true;
			GssiLog.Write("mem: ipl " + key + " on (" + s.Ours.Count + " requested, dist " + (int)dist + ")");
		}
		else if (s.On && dist > IplOff)
		{
			int removed = 0;
			foreach (string ipl in s.Ours)
			{
				if (HandOver(s, ipl)) continue;
				Function.Call(Hash.REMOVE_IPL, ipl);
				removed++;
			}
			GssiLog.Write("mem: ipl " + key + " off (" + removed + " removed, dist " + (int)dist + ")");
			s.Ours.Clear();
			s.On = false;
		}
	}

	private static bool HandOver(IplSet from, string ipl)
	{
		foreach (IplSet o in iplSets.Values)
		{
			if (o == from || !o.On || Array.IndexOf(o.Ipls, ipl) < 0) continue;
			o.Ours.Add(ipl);
			return true;
		}
		return false;
	}

	internal static void ForgetIpls(string key, bool remove)
	{
		if (key == null || !iplSets.TryGetValue(key, out IplSet s)) return;
		if (remove) foreach (string ipl in s.Ours) if (!HandOver(s, ipl) && Function.Call<bool>(Hash.IS_IPL_ACTIVE, ipl)) Function.Call(Hash.REMOVE_IPL, ipl);
		iplSets.Remove(key);
	}

	internal static int NearIplsOn
	{
		get
		{
			int n = 0;
			foreach (IplSet s in iplSets.Values) n += s.Ours.Count;
			return n;
		}
	}

	internal static void ReleaseFarPins()
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists() || pins.Count == 0) return;
		if (Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT) || Function.Call<bool>(Hash.IS_SCREEN_FADING_OUT)) return;
		int myInterior = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle);
		Vector3 pos = me.Position;
		List<int> drop = null;
		foreach (KeyValuePair<int, PinInfo> kv in pins)
		{
			if (kv.Key == myInterior) { kv.Value.Touched = Game.GameTime; continue; }
			if (Game.GameTime - kv.Value.Touched < PinGraceMs) continue;
			if (kv.Value.Pos != Vector3.Zero && kv.Value.Pos.DistanceTo(pos) <= UnpinDistance) continue;
			if (kv.Value.Pos == Vector3.Zero) continue;
			(drop ??= new List<int>()).Add(kv.Key);
		}
		if (drop == null) return;
		foreach (int id in drop)
		{
			string tag = pins[id].Tag;
			Unpin(id);
			GssiLog.Write("mem: unpinned interior " + id + " (" + tag + ") - player far");
		}
	}

	internal static bool RefreshIfLoaded(int id, string tag)
	{
		if (id == 0) return false;
		if (!Function.Call<bool>(Hash.IS_INTERIOR_READY, id))
		{
			GssiLog.Write(tag + ": sets set before load (no refresh)");
			return false;
		}
		Function.Call(Hash.REFRESH_INTERIOR, id);
		return true;
	}

	internal static bool ReadyAt(Vector3 at, int ms = 10000)
	{

		int until = Game.GameTime + ms;
		int id = 0;
		bool focused = false;
		bool retried = false;
		BuildingLoader.Request(at);
		try
		{
			Ped me = Game.Player.Character;

			bool inInterior = me != null && me.Exists() && Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle) != 0;
			if (me != null && me.Exists() && me.Position.DistanceTo(at) > (inInterior ? 600f : 100f))
			{
				Function.Call(Hash.SET_FOCUS_POS_AND_VEL, at.X, at.Y, at.Z, 0f, 0f, 0f);
				focused = true;

				Function.Call(Hash.BEGIN_TEXT_COMMAND_BUSYSPINNER_ON, "STRING");
				Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, "Загрузка помещения…");
				Function.Call(Hash.END_TEXT_COMMAND_BUSYSPINNER_ON, 4);
			}
			while (Game.GameTime < until)
			{
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, at.X, at.Y, at.Z);
				id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, at.X, at.Y, at.Z);
				if (id == 0)
				{
					if (BuildingLoader.StillLoading(at)) { Script.Wait(100); continue; }
					return true;
				}
				EnableOnce(id, at);
				if (Function.Call<bool>(Hash.IS_INTERIOR_READY, id)) { NeighborsReady(at, id, until); BuildingLoader.ReadyAround(at, until); return true; }

				if (!retried && Game.GameTime > until - ms / 2)
				{
					retried = true;
					if (Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, id)) Function.Call(Hash.DISABLE_INTERIOR, id, false);
					Function.Call(Hash.CAP_INTERIOR, id, false);
					Function.Call(Hash.PIN_INTERIOR_IN_MEMORY, id);
				}
				Script.Wait(50);
			}
		}
		finally
		{
			if (focused) { Function.Call(Hash.CLEAR_FOCUS); Function.Call(Hash.BUSYSPINNER_OFF); }
		}
		string diag = "";
		if (id != 0)
		{
			try
			{
				diag = " [disabled=" + Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, id) + " capped=" + Function.Call<bool>(Hash.IS_INTERIOR_CAPPED, id)
					+ " pinned=" + IsPinned(id) + " ready=" + Function.Call<bool>(Hash.IS_INTERIOR_READY, id) + "]";
			}
			catch { }
		}
		GssiLog.Write("interior " + id + " at " + at + " not ready - player not moved" + diag);
		return false;
	}

	internal static bool HoldUntilFloor(Vector3 at, string who, bool strict = false, int limitMs = 15000)
	{
		int start = Game.GameTime, limit = start + limitMs;
		bool covered = BuildingLoader.Covers(at);
		bool focused = false, spin = false, partsDone = false;
		int readySince = 0, id = 0;
		bool floor = false, ready = false;
		string how = null;
		try
		{
			BuildingLoader.Request(at);
			Ped me = Game.Player.Character;
			bool inInterior = me != null && me.Exists() && Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle) != 0;
			if (me != null && me.Exists() && me.Position.DistanceTo(at) > (inInterior ? 600f : 100f))
			{
				Function.Call(Hash.SET_FOCUS_POS_AND_VEL, at.X, at.Y, at.Z, 0f, 0f, 0f);
				focused = true;
			}
			while (Game.GameTime < limit)
			{
				if (!spin && Game.GameTime - start > 400)
				{
					spin = true;
					Function.Call(Hash.BEGIN_TEXT_COMMAND_BUSYSPINNER_ON, "STRING");
					Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, "Загрузка…");
					Function.Call(Hash.END_TEXT_COMMAND_BUSYSPINNER_ON, 4);
				}
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, at.X, at.Y, at.Z);
				id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, at.X, at.Y, at.Z);
				ready = false;
				if (id != 0)
				{
					EnableOnce(id, at);
					ready = Function.Call<bool>(Hash.IS_INTERIOR_READY, id);
					if (ready && !partsDone) { partsDone = true; NeighborsReady(at, id, limit); BuildingLoader.ReadyAround(at, limit); }
				}
				readySince = ready ? (readySince == 0 ? Game.GameTime : readySince) : 0;
				var ga = new OutputArgument();
				floor = Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, at.X, at.Y, at.Z + 1.5f, ga, false, false) && ga.GetResult<float>() >= at.Z - 3f;
				bool loading = BuildingLoader.StillLoading(at);
				if (floor && !loading && (id == 0 || ready)) { how = "пол найден"; break; }
				if (!strict && id != 0 && ready && Game.GameTime - readySince >= 1000) { how = "помещение готово"; break; }
				if (!strict && id == 0 && !covered && !loading && Game.GameTime - start > 3000) { how = "улица, пола не нашли — как раньше"; break; }
				Script.Wait(60);
			}
		}
		finally
		{
			if (focused) Function.Call(Hash.CLEAR_FOCUS);
			if (spin) Function.Call(Hash.BUSYSPINNER_OFF);
		}
		if (how != null)
		{
			if (Game.GameTime - start > 1500) GssiLog.Write("hold: " + who + " " + at + ": " + how + " за " + (Game.GameTime - start) + " мс (помещение " + id + ")");
			return true;
		}
		GssiLog.Write("hold: " + who + " " + at + " НЕ загрузилось за " + limitMs + " мс — перенос отменён: помещение " + id + (id != 0 ? (ready ? " готово" : " НЕ готово") : " не найдено")
			+ ", пол " + (floor ? "есть" : "НЕТ") + ", здание таблицы " + (covered ? "да" : "нет") + (BuildingLoader.StillLoading(at) ? ", IPL ещё грузится" : ""));
		return false;
	}

	private static void NeighborsReady(Vector3 at, int mainId, int until)
	{
		try
		{
			var ids = new System.Collections.Generic.List<int>();
			for (int dz = -1; dz <= 1; dz++)
				for (int a = 0; a < 8; a++)
					foreach (float r in new[] { 4f, 8f })
					{
						double ang = a * Math.PI / 4.0;
						float x = at.X + (float)Math.Cos(ang) * r, y = at.Y + (float)Math.Sin(ang) * r, z = at.Z + dz * 3f;
						int nid = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, x, y, z);
						if (nid == 0 || nid == mainId || ids.Contains(nid)) continue;
						bool off = Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, nid) || Function.Call<bool>(Hash.IS_INTERIOR_CAPPED, nid);
						bool ready = Function.Call<bool>(Hash.IS_INTERIOR_READY, nid);
						if (!off && ready) continue;
						ids.Add(nid);
						EnableOnce(nid, new Vector3(x, y, z));
					}
			if (ids.Count == 0) return;
			int stop = Math.Min(until, Game.GameTime + 4000);
			while (Game.GameTime < stop && ids.Exists(n => !Function.Call<bool>(Hash.IS_INTERIOR_READY, n))) Script.Wait(50);
			GssiLog.Write("interior " + mainId + " at " + at + ": соседние помещения включены " + string.Join(",", ids)
				+ (ids.Exists(n => !Function.Call<bool>(Hash.IS_INTERIOR_READY, n)) ? " (не все готовы)" : " (готовы)"));
		}
		catch (Exception ex) { GssiLog.Write("interior neighbors: " + ex.Message); }
	}

	internal static string LastAction = "none";
	internal static int LastActionAt;

	internal static bool MoveSafe(Ped me, Vector3 to, float heading = -1f, bool fade = true)
	{
		LastAction = "MoveSafe to " + to;
		LastActionAt = Game.GameTime;
		if (me == null || !me.Exists() || me.IsDead) return false;
		bool wasOut = Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT);
		if (fade && !wasOut)
		{
			GTA.UI.Screen.FadeOut(350);
			Script.Wait(400);
		}
		bool ok = ReadyAt(to);
		if (ok)
		{
			Vector3 from = me.Position;
			float fromHeading = me.Heading;
			try
			{
				me.IsPositionFrozen = true;

				if (!HoldUntilFloor(to, "MoveSafe"))
				{
					if (fade && !wasOut) GTA.UI.Notification.PostTicker("~r~Место не загрузилось~s~ — попробуйте ещё раз.", true);
					return false;
				}
				me.Position = to;
				if (heading >= 0f) me.Heading = heading;
				int until = Game.GameTime + 6000;
				bool loaded = false;
				while (Game.GameTime < until)
				{
					Function.Call(Hash.REQUEST_COLLISION_AT_COORD, to.X, to.Y, to.Z);
					if (Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me)) { loaded = true; break; }
					Script.Wait(50);
				}
				if (!loaded)
				{

					me.Position = from;
					me.Heading = fromHeading;
					GssiLog.Write("MoveSafe: collision not loaded at " + to + " - player returned");
					ok = false;
				}
			}
			finally
			{
				me.IsPositionFrozen = false;
				if (fade && !wasOut) GTA.UI.Screen.FadeIn(500);
			}
			return ok;
		}
		if (fade && !wasOut) GTA.UI.Screen.FadeIn(500);
		return ok;
	}

	internal static void ReloadInPlace(string who, Ped me, Vector3 outside, Func<int> apply)
	{
		if (me == null || !me.Exists() || me.IsDead) return;
		Vector3 at = me.Position;
		float h = me.Heading;
		GTA.UI.Screen.FadeOut(400);
		Script.Wait(450);
		try
		{
			me.IsPositionFrozen = true;
			me.PositionNoOffset = outside;
			Script.Wait(1500);
			int id = apply();
			if (id != 0) Function.Call(Hash.REFRESH_INTERIOR, id);
			if (ReadyAt(at, 8000))
			{
				me.PositionNoOffset = at;
				me.Heading = h;
				int until = Game.GameTime + 5000;
				while (Game.GameTime < until && !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me)) Script.Wait(50);
			}
			else
			{
				GssiLog.Write(who + ": reload - interior not ready, left outside");
			}
		}
		finally
		{
			me.IsPositionFrozen = false;
			Script.Wait(300);
			GTA.UI.Screen.FadeIn(500);
		}
		GssiLog.Write(who + ": style reloaded now");
	}

	internal static string Sig(BusinessState b, params object[] more)
	{
		if (b == null) return "";
		string s = b.Id + "|" + b.InteriorStyle + "|" + b.Decor + "|" + b.EquipmentLevel + "|" + b.SecurityLevel + "|" + b.GarageLevel + "|" + b.PersonalQuarters;
		foreach (object o in more) s += "|" + o;
		return s;
	}

	private static readonly Dictionary<string, string> current = new Dictionary<string, string>();

	internal static void Use(BusinessState b)
	{
		if (b == null) return;
		if (!current.TryGetValue(b.Category, out string was) || was != b.Id)
		{
			current[b.Category] = b.Id;
			GssiLog.Write(b.Category + ": current location " + b.Location + " (" + b.Id + ")");
		}
	}

	internal static void Release(string category)
	{
		current.Remove(category);
	}

	internal static List<BusinessState> All(PlayerState s, string category, int sites)
	{
		List<BusinessState> list = new List<BusinessState>();
		if (s == null) return list;
		foreach (BusinessState v in s.Businesses.Values)
		{
			if (v.Owned && v.Category == category && v.Location >= 0 && v.Location < sites) list.Add(v);
		}
		return list;
	}

	internal static BusinessState Owned(PlayerState s, string category, int sites, Func<int, Vector3> entrance)
	{
		List<BusinessState> list = All(s, category, sites);
		if (list.Count == 0) return null;
		if (list.Count == 1) return list[0];
		if (current.TryGetValue(category, out string id))
		{
			BusinessState c = list.Find(x => x.Id == id);
			if (c != null) return c;
		}
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists() || entrance == null) return list[0];
		Vector3 p = me.Position;
		BusinessState best = list[0];
		float bd = float.MaxValue;
		foreach (BusinessState b in list)
		{
			float d = entrance(b.Location).DistanceTo(p);
			if (d < bd) { bd = d; best = b; }
		}
		return best;
	}

	private static readonly Dictionary<string, Blip> extra = new Dictionary<string, Blip>();

	internal static void OtherBlips(PlayerState s, string category, int sites, Func<int, Vector3> entrance, BusinessState primary, int sprite, string name)
	{
		List<BusinessState> list = All(s, category, sites);
		HashSet<string> keep = new HashSet<string>();
		foreach (BusinessState b in list)
		{
			if (primary != null && b.Id == primary.Id) continue;
			string key = category + "#" + b.Location;
			keep.Add(key);
			if (extra.TryGetValue(key, out Blip bl) && bl != null && bl.Exists()) continue;
			bl = BlipReg.Make(entrance(b.Location));
			bl.Sprite = (BlipSprite)sprite;
			OwnBlip.Style(bl);
			bl.IsShortRange = true;
			bl.Name = name;
			extra[key] = bl;
		}
		foreach (string key in new List<string>(extra.Keys))
		{
			if (!key.StartsWith(category + "#") || keep.Contains(key)) continue;
			if (extra[key] != null && extra[key].Exists()) extra[key].Delete();
			extra.Remove(key);
		}
	}

	internal static int PurgeModelNear(string[] models, Vector3 pos, float radius, params Ped[] keep)
	{
		int n = 0;
		try
		{
			Ped me = Game.Player.Character;
			int[] hashes = new int[models.Length];
			for (int i = 0; i < models.Length; i++)
			{
				hashes[i] = Game.GenerateHash(models[i]);
			}
			foreach (Ped p in World.GetNearbyPeds(pos, radius))
			{
				if (p == null || !p.Exists() || p == me || p.IsPlayer || Array.IndexOf(hashes, p.Model.Hash) < 0)
				{
					continue;
				}
				if (keep != null && Array.IndexOf(keep, p) >= 0)
				{
					continue;
				}
				p.Delete();
				n++;
			}
			if (n > 0)
			{
				GssiLog.Write("purge: removed " + n + " leftover ped(s) " + string.Join(",", models) + " near " + pos);
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("purge: " + ex.Message);
		}
		return n;
	}

	internal static int PurgeModelNear(string model, Vector3 pos, float radius, params Ped[] keep)
	{
		return PurgeModelNear(new string[1] { model }, pos, radius, keep);
	}

	internal static void Cleanup()
	{
		foreach (Blip bl in extra.Values) if (bl != null && bl.Exists()) bl.Delete();
		extra.Clear();
		current.Clear();
	}
}
