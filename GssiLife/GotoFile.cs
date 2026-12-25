using System;
using System.Globalization;
using System.IO;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public class GotoFileScript : Script
{
	private int checkAt;
	private static readonly CultureInfo Ci = CultureInfo.InvariantCulture;

	public GotoFileScript() { Tick += OnTick; Interval = 500; }

	private static string FilePath => GssiLog.Dir == null ? null : Path.Combine(GssiLog.Dir, "goto.txt");

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			if (Game.GameTime < checkAt) return;
			checkAt = Game.GameTime + 1500;
			string f = FilePath;
			if (f == null || !File.Exists(f) || Game.IsLoading || !Game.Player.CanControlCharacter) return;
			string[] lines = File.ReadAllLines(f).Where(l => l.Trim().Length > 0).ToArray();
			try { File.Delete(f); } catch { }
			bool tour = lines.Length > 1;
			if (tour) GssiLog.Write("check: ОБХОД начат, мест " + lines.Length);
			for (int i = 0; i < lines.Length; i++)
			{
				if (lines[i].TrimStart().StartsWith("probe")) { Probe(lines[i]); continue; }
				if (!Go(lines[i], out string name)) continue;
				if (!tour) continue;
				Check((i + 1) + "/" + lines.Length + " " + name);
			}
			if (tour) { GssiLog.Write("check: ОБХОД закончен"); GTA.UI.Notification.PostTicker("Проверка мест закончена.", true); }
		}
		catch (Exception ex) { GssiLog.Write("goto: ошибка " + ex.Message); }
	}

	private static float F(string s) => float.Parse(s.Replace(',', '.'), NumberStyles.Float, Ci);

	private bool Go(string line, out string name)
	{
		name = "";
		string[] w = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
		if (w.Length < 3) { GssiLog.Write("goto: нет координат: " + line); return false; }
		float x = F(w[0]), y = F(w[1]), z = F(w[2]);
		float h = -1f; int nameAt = 3;
		if (w.Length > 3 && float.TryParse(w[3].Replace(',', '.'), NumberStyles.Float, Ci, out float hh)) { h = hh; nameAt = 4; }
		name = w.Length > nameAt ? string.Join(" ", w, nameAt, w.Length - nameAt) : "";
		Ped me = Game.Player.Character;
		if (me.IsInVehicle()) { me.Task.WarpOutOfVehicle(me.CurrentVehicle); Script.Wait(500); }
		Place(me, new Vector3(x, y, z));
		if (h >= 0f) me.Heading = h;
		GssiLog.Write("goto: " + name + " -> " + P(me.Position));
		if (name.Length > 0) GTA.UI.Screen.ShowSubtitle("~y~Проверка:~s~ " + name, 5000);
		return true;
	}

	internal static void Place(Ped me, Vector3 pos)
	{
		global::TeleGuard.Until = Game.GameTime + 30000;
		BuildingLoader.Request(pos);
		Function.Call(Hash.DO_SCREEN_FADE_OUT, 250);
		Script.Wait(300);
		Function.Call(Hash.FREEZE_ENTITY_POSITION, me, true);
		Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, me, pos.X, pos.Y, pos.Z + 1f, false, false, false);
		Function.Call(Hash.SET_FOCUS_POS_AND_VEL, pos.X, pos.Y, pos.Z, 0f, 0f, 0f);
		Function.Call(Hash.NEW_LOAD_SCENE_START_SPHERE, pos.X, pos.Y, pos.Z, 80f, 0);
		float z = pos.Z; bool got = false; int enabledAt = 0;
		int until = Game.GameTime + 14000;
		while (Game.GameTime < until)
		{
			Script.Wait(250);
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, pos.X, pos.Y, pos.Z);
			var ga = new OutputArgument();
			bool g = Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, pos.X, pos.Y, pos.Z + 3f, ga, false, false);
			float gz = g ? ga.GetResult<float>() : 0f;
			int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, pos.X, pos.Y, pos.Z);

			bool intOk = (id == 0 && Game.GameTime > until - 4000) || (id != 0 && !Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, id) && Function.Call<bool>(Hash.IS_INTERIOR_READY, id) && enabledAt > 0 && Game.GameTime - enabledAt > 1500);
			if (id != 0 && !Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, id) && enabledAt == 0) enabledAt = Game.GameTime;
			if (id != 0 && Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, id)) enabledAt = 0;
			bool col = Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me);
			if (g && gz > pos.Z - 6f) { z = gz; got = true; }
			if (got && col && intOk && Game.GameTime > until - 8000) break;
			if (!got && intOk && id != 0 && col) { z = pos.Z - 1f; got = true; }
		}
		Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, me, pos.X, pos.Y, z + 1f, false, false, false);
		try { Function.Call(Hash.NEW_LOAD_SCENE_STOP); Function.Call(Hash.CLEAR_FOCUS); } catch { }
		Script.Wait(300);
		Function.Call(Hash.FREEZE_ENTITY_POSITION, me, false);
		global::TeleGuard.Until = Game.GameTime + 4000;
		Function.Call(Hash.DO_SCREEN_FADE_IN, 400);
		GssiLog.Write("goto: поставлен на z=" + z.ToString("0.0", Ci) + (got ? "" : " (землю под точкой не нашёл)"));
	}

	private static void Probe(string line)
	{
		string[] w = line.Split(new[] { ' ', '	' }, StringSplitOptions.RemoveEmptyEntries);
		float x1 = F(w[1]), y1 = F(w[2]), x2 = F(w[3]), y2 = F(w[4]), z = F(w[5]);
		float len = (float)Math.Sqrt((x2 - x1) * (x2 - x1) + (y2 - y1) * (y2 - y1));
		int n = Math.Max(1, (int)(len / 1.5f));
		for (int i = 0; i <= n; i++)
		{
			float x = x1 + (x2 - x1) * i / n, y = y1 + (y2 - y1) * i / n;
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, x, y, z);
			int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, x, y, z);
			var ga = new OutputArgument();
			bool g = Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x, y, z + 2f, ga, false, false);
			GssiLog.Write("probe: " + x.ToString("0.0", Ci) + " " + y.ToString("0.0", Ci) + " int " + id
				+ (id != 0 ? (Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, id) ? " выкл" : "") + (Function.Call<bool>(Hash.IS_INTERIOR_READY, id) ? " готово" : " не готово") : "")
				+ " земля " + (g ? ga.GetResult<float>().ToString("0.0", Ci) : "нет"));
		}
	}

	private static string P(Vector3 v) => v.X.ToString("0.0", Ci) + ", " + v.Y.ToString("0.0", Ci) + ", " + v.Z.ToString("0.0", Ci);

	private void Check(string name)
	{
		Ped me = Game.Player.Character;
		Game.Player.IsInvincible = true;
		Vector3 start = me.Position;
		float minZ = start.Z;
		for (int t = 0; t < 20; t++) { Script.Wait(500); if (me.Position.Z < minZ) minZ = me.Position.Z; }
		Game.Player.IsInvincible = false;
		Vector3 end = me.Position;
		int intId = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me);
		bool intReady = intId != 0 && Function.Call<bool>(Hash.IS_INTERIOR_READY, intId);
		bool col = Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me);
		var ga = new OutputArgument();
		bool gotGround = Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, end.X, end.Y, end.Z + 2f, ga, false, false);
		float gz = gotGround ? ga.GetResult<float>() : 0f;
		var blips = World.GetAllBlips().Where(b => b.Exists() && b.Position.DistanceTo(end) < 80f).ToArray();
		string bl = string.Join(",", blips.Take(8).Select(b => ((int)b.Sprite).ToString(Ci) + (string.IsNullOrEmpty(b.Name) ? "" : ":" + b.Name)));
		int peds = World.GetNearbyPeds(me, 40f).Count(p => p.Exists() && !p.IsDead);
		int vehs = World.GetNearbyVehicles(me, 40f).Length;
		bool fell = minZ < start.Z - 3f;
		string verdict = fell || me.IsInWater || !col || (gotGround && end.Z - gz > 4f) ? "ПЛОХО" : "ок";
		GssiLog.Write("check: " + verdict + " | " + name + " | было " + P(start) + " стало " + P(end) + (fell ? " ПАДЕНИЕ до z=" + minZ.ToString("0.0", Ci) : "")
			+ " | земля " + (gotGround ? gz.ToString("0.0", Ci) : "нет") + " | коллизия " + (col ? "да" : "НЕТ") + (me.IsInWater ? " | В ВОДЕ" : "")
			+ " | помещение " + (intId == 0 ? "нет" : intId + (intReady ? " готово" : " НЕ готово"))
			+ " | значков " + blips.Length + (bl.Length > 0 ? " [" + bl + "]" : "") + " | людей " + peds + " машин " + vehs + " | розыск " + Game.Player.WantedLevel);
		if (Game.Player.WantedLevel > 0) Game.Player.WantedLevel = 0;
	}
}
