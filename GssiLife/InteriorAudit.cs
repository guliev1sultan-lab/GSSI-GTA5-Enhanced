using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public class InteriorAuditScript : Script
{
	private int checkAt;
	private static readonly CultureInfo Ci = CultureInfo.InvariantCulture;

	public InteriorAuditScript() { Tick += OnTick; Interval = 500; }

	private static string FilePath => GssiLog.Dir == null ? null : Path.Combine(GssiLog.Dir, "interior-audit.txt");

	private static float F(string s) => float.Parse(s.Replace(',', '.'), NumberStyles.Float, Ci);

	private static string P(Vector3 v) => v.X.ToString("0.0", Ci) + ", " + v.Y.ToString("0.0", Ci) + ", " + v.Z.ToString("0.0", Ci);

	private static readonly HashSet<string> ourIpls = new HashSet<string>();

	private void OnTick(object sender, EventArgs e)
	{
		bool inv = false;
		try
		{
			if (Game.GameTime < checkAt) return;
			checkAt = Game.GameTime + 1500;
			string f = FilePath;
			if (f == null || !File.Exists(f) || Game.IsLoading || !Game.Player.CanControlCharacter) return;
			string[] lines = File.ReadAllLines(f).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("#")).ToArray();
			try { File.Delete(f); } catch { }

			bool defEnter = false;
			var pts = new List<string>();
			foreach (string l in lines)
			{
				if (l.StartsWith("@enter", StringComparison.OrdinalIgnoreCase)) { defEnter = true; continue; }
				if (l.StartsWith("@place", StringComparison.OrdinalIgnoreCase)) { defEnter = false; continue; }
				pts.Add((defEnter ? "@E " : "@P ") + l);
			}
			bool anyEnter = pts.Any(p => p.StartsWith("@E ") || p.Contains(" enter "));
			GssiLog.Write("audit: НАЧАТ, точек " + pts.Count + (anyEnter ? " (режим «через вход» — итоги audit2:)" : ""));
			if (anyEnter) GssiLog.Write("audit2: НАЧАТ, точек " + pts.Count);
			inv = Game.Player.IsInvincible;
			Vector3 home = Game.Player.Character.Position;
			int bad = 0, done = 0, badE = 0, doneE = 0;
			for (int i = 0; i < pts.Count; i++)
			{
				bool viaEnter = pts[i].StartsWith("@E ");
				string line = pts[i].Substring(3);
				try
				{
					bool b = Audit(line, (i + 1) + "/" + pts.Count, viaEnter);
					if (viaEnter) { if (b) badE++; doneE++; } else { if (b) bad++; done++; }
				}
				catch (Exception ex) { GssiLog.Write((viaEnter ? "audit2" : "audit") + ": ошибка на «" + line + "»: " + ex.Message); }
			}
			if (doneE > 0) FinishEnter(home);
			GssiLog.Write("audit: ЗАКОНЧЕН, точек " + done + ", ПЛОХО " + bad);
			if (doneE > 0) GssiLog.Write("audit2: ЗАКОНЧЕН, точек " + doneE + ", ПЛОХО " + badE);
			GTA.UI.Notification.PostTicker("Аудит помещений закончен: точек " + (done + doneE) + ", плохих " + (bad + badE) + ". Смотри журнал: " + (doneE > 0 ? "audit2:" : "audit:"), true);
		}
		catch (Exception ex) { GssiLog.Write("audit: ошибка " + ex.Message); }
		finally { try { Game.Player.IsInvincible = inv; } catch { } }
	}

	private static void FinishEnter(Vector3 home)
	{
		try
		{
			Ped me = Game.Player.Character;
			if (me != null && me.Exists() && home != Vector3.Zero && me.Position.DistanceTo(home) > 30f)
			{
				bool back = BusinessKit.MoveSafe(me, home);
				GssiLog.Write("audit2: игрок возвращён на место до аудита " + P(home) + " — " + (back ? "да" : "НЕТ (помещение не готово, остался где был)"));
			}
			int n = 0;
			foreach (string ipl in ourIpls)
				if (Function.Call<bool>(Hash.IS_IPL_ACTIVE, ipl)) { Function.Call(Hash.REMOVE_IPL, ipl); n++; }
			if (ourIpls.Count > 0) GssiLog.Write("audit2: IPL, запрошенные аудитом, сняты: " + n + " из " + ourIpls.Count);
			ourIpls.Clear();
		}
		catch (Exception ex) { GssiLog.Write("audit2: возврат/снятие IPL: " + ex.Message); }
	}

	private sealed class Seen
	{
		public int Hits;
		public float MinDist = 999f;
		public bool OnPoint;
	}

	private static string Survey(float x, float y, float z, out bool pointBad, out bool anyOff)
	{
		var seen = new Dictionary<int, Seen>();
		foreach (float dz in new[] { -3f, 0f, 3f })
			for (float dx = -15f; dx <= 15.01f; dx += 2.5f)
				for (float dy = -15f; dy <= 15.01f; dy += 2.5f)
				{
					int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, x + dx, y + dy, z + dz);
					if (id == 0) continue;
					if (!seen.TryGetValue(id, out Seen s)) { s = new Seen(); seen[id] = s; }
					s.Hits++;
					float d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
					if (d < s.MinDist) s.MinDist = d;
					if (dx == 0f && dy == 0f && dz == 0f) s.OnPoint = true;
				}
		int idPoint = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, x, y, z);
		var parts = new List<string>();
		pointBad = false; anyOff = false;
		foreach (var kv in seen.OrderBy(k => k.Value.MinDist))
		{
			int id = kv.Key;
			bool dis = Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, id);
			bool cap = Function.Call<bool>(Hash.IS_INTERIOR_CAPPED, id);
			bool ready = Function.Call<bool>(Hash.IS_INTERIOR_READY, id);
			var fl = new List<string>();
			if (dis) fl.Add("выкл");
			if (cap) fl.Add("cap");
			if (!ready) fl.Add("не готов");
			if (fl.Count > 0) anyOff = true;
			if ((id == idPoint) && fl.Count > 0) pointBad = true;
			parts.Add(id + (id == idPoint ? "*" : "") + (fl.Count > 0 ? "[" + string.Join("/", fl) + "]" : "[ок]") + "~" + kv.Value.MinDist.ToString("0", Ci) + "м");
		}
		return parts.Count == 0 ? "нет" : string.Join(" ", parts);
	}

	private static bool Audit(string line, string num, bool viaEnter)
	{
		string[] w = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
		if (w.Length < 3) { GssiLog.Write("audit: нет координат: " + line); return false; }
		float x = F(w[0]), y = F(w[1]), z = F(w[2]);

		int at = 3;
		string[] ipls = new string[0];
		while (at < w.Length)
		{
			string t = w[at];
			if (t.Equals("enter", StringComparison.OrdinalIgnoreCase)) { viaEnter = true; at++; }
			else if (t.Equals("place", StringComparison.OrdinalIgnoreCase)) { viaEnter = false; at++; }
			else if (t.StartsWith("ipl=", StringComparison.OrdinalIgnoreCase)) { ipls = t.Substring(4).Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries); at++; }
			else break;
		}
		string name = num + " " + (w.Length > at ? string.Join(" ", w, at, w.Length - at) : "");
		return viaEnter ? AuditEnter(x, y, z, ipls, name) : AuditPlace(x, y, z, name);
	}

	private static bool AuditPlace(float x, float y, float z, string name)
	{
		Ped me = Game.Player.Character;
		if (me.IsInVehicle()) { me.Task.WarpOutOfVehicle(me.CurrentVehicle); Script.Wait(500); }
		Game.Player.IsInvincible = true;
		Vector3 pt = new Vector3(x, y, z);
		GotoFileScript.Place(me, pt);
		GTA.UI.Screen.ShowSubtitle("~y~Аудит:~s~ " + name, 5000);
		Vector3 start = me.Position;
		float minZ = start.Z;

		int waitUntil = Game.GameTime + 12000;
		int minUntil = Game.GameTime + 2000;
		int fallEnd = Game.GameTime + 10000;
		while (Game.GameTime < fallEnd || Game.GameTime < waitUntil)
		{
			Script.Wait(500);
			if (me.Position.Z < minZ) minZ = me.Position.Z;
			if (Game.Player.WantedLevel > 0) Game.Player.WantedLevel = 0;
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, x, y, z);
			if (Game.GameTime >= fallEnd)
			{
				int id0 = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, x, y, z);
				if (Game.GameTime >= minUntil && (id0 == 0 || Function.Call<bool>(Hash.IS_INTERIOR_READY, id0))) break;
			}
		}
		Vector3 end = me.Position;
		bool fell = minZ < start.Z - 3f;

		var ga = new OutputArgument();
		bool gotGround = Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x, y, z + 1.5f, ga, false, false);
		float gz = gotGround ? ga.GetResult<float>() : 0f;
		bool groundOk = gotGround && Math.Abs(gz - z) < 4f;

		string sv = Survey(x, y, z, out bool pointBad, out bool anyOff);
		bool bad = fell || !groundOk || pointBad;
		GssiLog.Write("audit: " + (bad ? "ПЛОХО" : "ок") + " | " + name.Trim() + " | точка " + P(pt) + " стало " + P(end)
			+ " | помещения (* = в самой точке): " + sv
			+ (anyOff && !pointBad ? " | ВНИМАНИЕ: рядом есть выкл/не готовые" : "")
			+ " | земля " + (gotGround ? gz.ToString("0.0", Ci) : "нет") + (groundOk ? "" : " НЕТ ПОД ТОЧКОЙ")
			+ (fell ? " | ПАДАЛ до z=" + minZ.ToString("0.0", Ci) : "")
			+ " | коллизия " + (Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me) ? "да" : "НЕТ")
			+ " | розыск " + Game.Player.WantedLevel);
		return bad;
	}

	private static bool AuditEnter(float x, float y, float z, string[] ipls, string name)
	{
		Ped me = Game.Player.Character;
		if (me.IsInVehicle()) { me.Task.WarpOutOfVehicle(me.CurrentVehicle); Script.Wait(500); }
		Game.Player.IsInvincible = true;
		Vector3 pt = new Vector3(x, y, z);
		global::TeleGuard.Until = Game.GameTime + 30000;
		GTA.UI.Screen.ShowSubtitle("~y~Аудит (вход):~s~ " + name, 5000);

		var asked = new List<string>();
		foreach (string ipl in ipls)
		{
			if (Function.Call<bool>(Hash.IS_IPL_ACTIVE, ipl)) continue;
			Function.Call(Hash.REQUEST_IPL, ipl);
			ourIpls.Add(ipl);
			asked.Add(ipl);
		}

		string iplNote = ipls.Length == 0 ? "IPL нет в записи" : "IPL " + string.Join(",", ipls) + (asked.Count == 0 ? " (уже были включены)" : " (запрошено " + asked.Count + ")");
		int idWait = 0;
		if (ipls.Length > 0)
		{
			int until = Game.GameTime + 8000;
			while (Game.GameTime < until)
			{
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, x, y, z);
				idWait = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, x, y, z);
				if (idWait != 0) break;
				Script.Wait(100);
			}
			iplNote += idWait != 0 ? "; помещение появилось " + idWait : "; помещение НЕ появилось за 8 с";
		}

		bool moved = BusinessKit.MoveSafe(me, pt);
		float minZ = me.Position.Z;
		Vector3 end = me.Position;
		if (moved)
		{
			int fallEnd = Game.GameTime + 6000;
			while (Game.GameTime < fallEnd)
			{
				Script.Wait(500);
				if (me.Position.Z < minZ) minZ = me.Position.Z;
				if (Game.Player.WantedLevel > 0) Game.Player.WantedLevel = 0;
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, x, y, z);
			}
			end = me.Position;
		}

		bool fell = moved && (minZ < z - 3f || end.Z < z - 3f);
		string sv = Survey(x, y, z, out bool pointBad, out bool anyOff);
		bool col = Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me);
		bool bad = !moved || fell || (moved && pointBad) || (moved && !col);
		string verdict = bad ? (moved ? "ПЛОХО" : "ПЛОХО-не-перенесён") : "ок";
		GssiLog.Write("audit2: " + verdict + " | " + name.Trim() + " | точка " + P(pt) + " стало " + P(end)
			+ " | вход MoveSafe: " + (moved ? "перенёс" : "НЕ перенёс (помещение не готово/пола нет — игрок остался где был, как в игре)")
			+ " | " + iplNote
			+ " | помещения (* = в самой точке): " + sv
			+ (anyOff && !pointBad ? " | ВНИМАНИЕ: рядом есть выкл/не готовые" : "")
			+ (fell ? " | ПАДАЛ до z=" + minZ.ToString("0.0", Ci) + " (точка " + z.ToString("0.0", Ci) + ")" : "")
			+ " | коллизия " + (col ? "да" : "НЕТ")
			+ " | розыск " + Game.Player.WantedLevel);
		return bad;
	}
}
