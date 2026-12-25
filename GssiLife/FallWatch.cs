using System;
using GTA;
using GTA.Math;
using GTA.Native;
using System.IO;
using System.Windows.Forms;
using GssiLife;

public sealed class FallWatchScript : Script
{
	private Vector3 solid, prev;
	private int solidInt, lastInt, fallSince, nextLog, rescuedAt;
	private bool have, plusWas;
	private Vector3 lastHole;
	private int lastHoleAt, unfreezeAt, solidAt;

	private Vector3 topPos; private int topItr, skyLogAt, nextDiag, lastSkyAt;
	private bool topHave, topVeh;
	private static readonly Vector3 HarmonyC = new Vector3(1187.2f, 2646.2f, 37.75f);
	private static readonly Vector3 HarmonyLsc = new Vector3(1174.76f, 2640.03f, 37.75f);
	private static readonly Vector3 HarmonyMotel = new Vector3(1120.548f, 2637.229f, 37.15f);
	private static readonly Vector3 HarmonyFleeca = new Vector3(1175.5f, 2711f, 38.1f);

	public FallWatchScript()
	{
		Tick += (s, e) => { try { Step(); } catch (Exception ex) { GssiLog.Write("fall watch: " + ex.Message); } };
		Interval = 250;
	}

	private static string P(Vector3 v) { return v.X.ToString("0.0") + ", " + v.Y.ToString("0.0") + ", " + v.Z.ToString("0.0"); }

	private int holdInt, holdUntil; private Vector3 holdPos;
	private static void Heal(Vector3 at)
	{
		if (at == Vector3.Zero) return;
		try
		{
			string seen = "";
			for (int k = 0; k < 4; k++)
			{
				float z = at.Z + (k == 0 ? 0f : k == 1 ? 1.0f : k == 2 ? -1.0f : 2.5f);
				int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, at.X, at.Y, z);
				if (id == 0 || seen.Contains("|" + id + "|")) continue;
				seen += "|" + id + "|";
				bool dis = Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, id), cap = Function.Call<bool>(Hash.IS_INTERIOR_CAPPED, id), rdy = Function.Call<bool>(Hash.IS_INTERIOR_READY, id);
				if (dis) Function.Call(Hash.DISABLE_INTERIOR, id, false);
				if (cap) Function.Call(Hash.CAP_INTERIOR, id, false);
				BusinessKit.Pin(id, at, "fallwatch", true);
				if (dis || cap || !rdy) Function.Call(Hash.REFRESH_INTERIOR, id);
				GssiLog.Write("fall watch: под местом провала помещение id=" + id + " выключено=" + dis + " закрыто=" + cap + " готово=" + rdy + ((dis || cap || !rdy) ? " — включил и перезагрузил" : " — оно в порядке, дыра в самой карте"));
			}
			if (seen == "") GssiLog.Write("fall watch: под местом провала помещения нет — дыра в земле карты");
		}
		catch (Exception ex) { GssiLog.Write("fall watch: лечение " + ex.Message); }
	}

	private static void Mark(Ped me, Vector3 pos, int itr)
	{
		float h = me.Heading;
		string what = "";
		string green = null;
		try { green = CheckMarksScript.Take(pos, 120f); } catch { }
		if (green != null)
		{
			string ln = "ОТМЕТКА владельца: " + P(pos) + " h" + h.ToString("0") + " помещение " + itr + " — ТОЧКА ДЛЯ ЗЕЛЁНОЙ МЕТКИ «" + green + "»: вход/покупка должны быть здесь; метка снята";
			GssiLog.Write("fall watch: " + ln);
			try { File.AppendAllText(Path.Combine("scripts", "GssiLife", "owner-marks.txt"), DateTime.Now.ToString("HH:mm:ss") + " " + ln + Environment.NewLine); } catch { }
			GTA.UI.Notification.PostTicker("~g~Точка записана:~s~ " + green + ". Зелёная метка снята.", true);
			return;
		}
		EntranceBook.Entry e = itr == 0 ? EntranceBook.Nearest(pos, 60f) : null;
		if (e != null)
		{
			Vector3 was = e.Pos;
			EntranceBook.Move(e, pos, h);
			what = "вход «" + e.Label + "» (" + e.Key + ") перенесён сюда, был в " + P(was);
			GTA.UI.Notification.PostTicker("~g~Вход перенесён сюда:~s~ " + e.Label + ". Сохранено.", true);
		}
		else
		{
			string near = "";
			float bd = 150f;
			try { foreach (var s in CityPlaces.Spots) { float d = s.Anchor.DistanceTo(pos); if (d < bd) { bd = d; near = "покупка " + s.Name; } } } catch { }
			try { foreach (var pl in CityInteriors.Places) { float d = pl.Entrance.DistanceTo(pos); if (d < bd) { bd = d; near = "вход " + pl.Name; } } } catch { }
			what = "место отмечено" + (near != "" ? " (рядом: " + near + ", " + bd.ToString("0") + " м)" : " (рядом нет известных точек)");
			GTA.UI.Notification.PostTicker("~y~Место отмечено и записано.~s~ " + (near != "" ? "Рядом: " + near + "." : "") + " Исправлю точку здесь.", true);
		}
		string line = "ОТМЕТКА владельца: " + P(pos) + " h" + h.ToString("0") + " помещение " + itr + " — " + what;
		GssiLog.Write("fall watch: " + line);
		try { File.AppendAllText(Path.Combine("scripts", "GssiLife", "owner-marks.txt"), DateTime.Now.ToString("HH:mm:ss") + " " + line + Environment.NewLine); } catch { }
	}

	private static string IntState(int id)
	{
		if (id == 0) return "нет";
		try
		{
			return id + "[выкл=" + Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, id) + " закрыто=" + Function.Call<bool>(Hash.IS_INTERIOR_CAPPED, id)
				+ " готово=" + Function.Call<bool>(Hash.IS_INTERIOR_READY, id) + " закреплено=" + BusinessKit.IsPinned(id) + "]";
		}
		catch { return id + "[?]"; }
	}

	private void HarmonyDiag(Ped me, Vector3 pos, int itr, int now)
	{
		if (now < nextDiag || pos.DistanceTo2D(HarmonyC) > 150f) return;
		nextDiag = now + 2000;
		OutputArgument gz = new OutputArgument();
		bool ground = Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, pos.X, pos.Y, pos.Z + 1f, gz, false, false);
		string g = ground ? gz.GetResult<float>().ToString("0.0") : "НЕТ";
		bool col = Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me.Handle);
		int under = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, pos.X, pos.Y, pos.Z - 1f);
		int lsc = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, HarmonyLsc.X, HarmonyLsc.Y, HarmonyLsc.Z);
		int motel = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, HarmonyMotel.X, HarmonyMotel.Y, HarmonyMotel.Z);
		int fleeca = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, HarmonyFleeca.X, HarmonyFleeca.Y, HarmonyFleeca.Z);
		string act = BusinessKit.LastAction + " (" + ((now - BusinessKit.LastActionAt) / 1000) + " с назад)";
		GssiLog.Write("harmony diag: " + P(pos) + " в " + pos.DistanceTo2D(HarmonyC).ToString("0") + " м от круга LSC; земля z=" + g + " (над землёй " + (ground ? (pos.Z - gz.GetResult<float>()).ToString("0.0") : "?") + ")"
			+ " коллизия вокруг=" + col + " падает=" + (Function.Call<bool>(Hash.IS_PED_FALLING, me.Handle) || me.IsInAir) + " vz=" + me.Velocity.Z.ToString("0.0") + " заморожен=" + me.IsPositionFrozen
			+ " парашют=" + me.ParachuteState + " в машине=" + me.IsInVehicle()
			+ " | помещение игрока " + IntState(itr) + "; под ногами " + IntState(under) + "; у LSC " + IntState(lsc) + "; комната мотеля " + IntState(motel) + "; Fleeca " + IntState(fleeca)
			+ " | мотель убран=" + SafeOff("motel") + " | последнее действие мода: " + act);
	}

	private static bool SafeOff(string key) { try { return CityPlaces.IsOff(key); } catch { return false; } }

	private void SkyRescue(Ped me, Vector3 from, int fromItr, Vector3 sky, int now)
	{
		string act = BusinessKit.LastAction + " (" + ((now - BusinessKit.LastActionAt) / 1000) + " с назад)";
		GssiLog.Write("fall watch: ПЕРЕНОС В НЕБО: было " + P(from) + " (помещение " + IntState(fromItr) + ") -> стало " + P(sky) + ", последнее действие мода: " + act
			+ ", заморожен=" + me.IsPositionFrozen + ", парашют=" + me.ParachuteState);
		me.IsPositionFrozen = true;
		me.Velocity = Vector3.Zero;
		bool ok = false; string how = "";
		if (fromItr != 0 && from != Vector3.Zero)
		{
			ok = BusinessKit.MoveSafe(me, from, -1f, false);
			how = ok ? "обратно в помещение " + P(from) : "";
		}
		if (!ok)
		{

			Function.Call(Hash.NEW_LOAD_SCENE_START_SPHERE, sky.X, sky.Y, 60f, 300f, 0);
			int until = Game.GameTime + 4000; float gzv = 0f; bool found = false;
			while (Game.GameTime < until)
			{
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, sky.X, sky.Y, 60f);
				OutputArgument gz = new OutputArgument();
				if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, sky.X, sky.Y, 700f, gz, false, false)) { gzv = gz.GetResult<float>(); found = true; if (Function.Call<bool>(Hash.IS_NEW_LOAD_SCENE_LOADED)) break; }
				Script.Wait(100);
			}
			Function.Call(Hash.NEW_LOAD_SCENE_STOP);
			if (found) { me.PositionNoOffset = new Vector3(sky.X, sky.Y, gzv + 1f); how = "на землю под этим местом z=" + gzv.ToString("0.0"); ok = true; }
			else if (from != Vector3.Zero) { me.PositionNoOffset = from; how = "земля под небом не загрузилась — вернул на прежнее место " + P(from); ok = true; }
		}
		GssiLog.Write("fall watch: из неба — " + (ok ? how : "вернуть не вышло"));
		me.Velocity = Vector3.Zero;
		unfreezeAt = now + 800;
		solid = me.Position; solidInt = 0; rescuedAt = now; fallSince = 0;
		GTA.UI.Screen.ShowSubtitle("~y~Выбросило в небо — вернул. Записано в журнал.", 3000);
	}

	private void Step()
	{
		if (Game.IsLoading) return;
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists() || me.IsDead) { have = false; return; }
		int now = Game.GameTime;
		Vector3 pos = me.Position;
		int itr = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle);
		if (unfreezeAt != 0 && now >= unfreezeAt) { unfreezeAt = 0; me.IsPositionFrozen = false; }
		bool foot = !me.IsInVehicle() && !me.IsSwimming && me.ParachuteState == ParachuteState.None;
		try { HarmonyDiag(me, pos, itr, now); } catch (Exception ex) { GssiLog.Write("harmony diag: " + ex.Message); }
		if (now < TeleGuard.Until) { solid = Vector3.Zero; prev = pos; have = true; lastInt = itr; topPos = pos; topItr = itr; topVeh = me.IsInVehicle(); topHave = true; return; }

		bool inVehNow = me.IsInVehicle();
		if (topHave && !inVehNow && !topVeh && itr == 0 && pos.Z > 300f && pos.Z - topPos.Z > 200f && now - lastSkyAt > 3000)
		{
			lastSkyAt = now;
			Vector3 fromP = topPos; int fromI = topItr;
			topPos = pos; topItr = itr; topVeh = inVehNow; topHave = true;
			if (Game.GameTime < TeleGuard.Until) { prev = pos; have = true; return; }
			try { SkyRescue(me, fromP, fromI, pos, now); } catch (Exception ex) { GssiLog.Write("fall watch: из неба " + ex.Message); me.IsPositionFrozen = false; }
			return;
		}
		topPos = pos; topItr = itr; topVeh = inVehNow; topHave = true;

		bool plus = Game.IsKeyPressed(Keys.Add);

		plusWas = plus;
		if (itr != lastInt)
		{
			if (itr != 0) GssiLog.Write("fall watch: вошёл в помещение id=" + itr + " готово=" + Function.Call<bool>(Hash.IS_INTERIOR_READY, itr) + " в " + P(pos) + " (было помещение " + lastInt + ")");
			else GssiLog.Write("fall watch: вышел из помещения id=" + lastInt + " в " + P(pos));

			if (itr != 0 && foot && holdInt == 0 && !Function.Call<bool>(Hash.IS_INTERIOR_READY, itr))
			{
				holdInt = itr; holdUntil = now + 4000; holdPos = (have && prev.DistanceTo(pos) < 6f && prev.Z >= pos.Z) ? prev : pos;
				me.Position = holdPos; me.IsPositionFrozen = true; unfreezeAt = 0;
				Heal(holdPos);
				GssiLog.Write("fall watch: помещение id=" + itr + " не готово — держу на месте " + P(holdPos));
			}
			lastInt = itr;
		}
		if (holdInt != 0)
		{
			bool rdy = Function.Call<bool>(Hash.IS_INTERIOR_READY, holdInt);
			if (rdy || now >= holdUntil)
			{
				GssiLog.Write("fall watch: помещение id=" + holdInt + (rdy ? " готово — отпускаю" : " так и не готово за 4 с — отпускаю"));
				holdInt = 0; unfreezeAt = now + 300;
			}
			else { prev = holdPos; have = true; return; }
		}
		if (have && foot && new Vector2(pos.X - prev.X, pos.Y - prev.Y).Length() > 30f && pos.Z < 300f && prev.Z < 300f)
			GssiLog.Write("fall watch: перенос " + P(prev) + " -> " + P(pos) + ", помещение " + itr + (itr != 0 ? " готово=" + Function.Call<bool>(Hash.IS_INTERIOR_READY, itr) : ""));
		prev = pos; have = true;

		if (!foot && !inVehNow && !me.IsSwimming && itr == 0 && pos.Z < -60f && solid != Vector3.Zero && now >= nextLog)
		{
			nextLog = now + 2500;
			Heal(solid);
			GssiLog.Write("fall watch: ПРОВАЛ глубже -60 м (не в воде, парашют=" + me.ParachuteState + "): сейчас " + P(pos) + ", возвращаю на твёрдое место " + P(solid));
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, solid.X, solid.Y, solid.Z);
			me.Velocity = Vector3.Zero;
			me.PositionNoOffset = new Vector3(solid.X, solid.Y, solid.Z + 0.4f);
			me.IsPositionFrozen = true; unfreezeAt = now + 900; rescuedAt = now; fallSince = 0;
			return;
		}
		if (!foot) { fallSince = 0; return; }

		bool falling = Function.Call<bool>(Hash.IS_PED_FALLING, me.Handle) || me.IsInAir;
		OutputArgument gz = new OutputArgument();
		bool ground = Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, pos.X, pos.Y, pos.Z + 0.5f, gz, false, false);
		float under = ground ? pos.Z - gz.GetResult<float>() : 999f;

		if (!falling && !me.IsRagdoll && (itr != 0 || under < 2.5f))
		{
			if (now - rescuedAt > 1500 && Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me.Handle) && (itr != 0 || under < 1.2f)) { solid = pos; solidInt = itr; solidAt = now; }
			fallSince = 0;
			return;
		}
		if (!falling) { fallSince = 0; return; }
		if (fallSince == 0) fallSince = now;
		float drop = solid.Z - pos.Z;

		bool deep = itr == 0 && pos.Z < -40f;
		bool hole = solid != Vector3.Zero && now - fallSince > 700 && drop > 5f && !ground;

		float side = new Vector2(pos.X - solid.X, pos.Y - solid.Y).Length();
		bool through = solid != Vector3.Zero && now - fallSince > 350 && drop > 3f && side < 2.2f && now - solidAt < 6000;
		if (through)
		{

			OutputArgument sz = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, solid.X, solid.Y, solid.Z + 0.5f, sz, false, false) && solid.Z - sz.GetResult<float>() < 2.5f) through = false;
		}
		hole = hole || through;
		if ((hole || deep) && now >= nextLog)
		{
			nextLog = now + 2500;
			Vector3 to = solid;
			string how = "на твёрдое место";

			bool again = solid != Vector3.Zero && lastHole != Vector3.Zero && solid.DistanceTo(lastHole) < 45f && now - lastHoleAt < 60000;
			if (solid == Vector3.Zero || again)
			{
				Vector3 from = solid != Vector3.Zero ? solid : new Vector3(pos.X, pos.Y, 60f);
				OutputArgument safe = new OutputArgument();
				if (Function.Call<bool>(Hash.GET_SAFE_COORD_FOR_PED, from.X, from.Y, from.Z, true, safe, 16) && safe.GetResult<Vector3>().DistanceTo2D(from) > 3f) { to = safe.GetResult<Vector3>(); how = "на ближайший тротуар (место дырявое)"; }
				else
				{
					OutputArgument node = new OutputArgument();
					if (Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE, from.X, from.Y, from.Z, node, 1, 3f, 0f)) { to = node.GetResult<Vector3>(); how = "на ближайшую дорогу (место дырявое)"; }
				}
			}
			Heal(solid);
			GssiLog.Write("fall watch: ПРОВАЛ сквозь мир: стоял в " + P(solid) + " (помещение " + solidInt + "), сейчас " + P(pos) + " (помещение " + itr + "), ниже на " + drop.ToString("0") + " м — возвращаю " + how + " " + P(to));
			lastHole = solid; lastHoleAt = now;
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, to.X, to.Y, to.Z);
			me.Velocity = Vector3.Zero;
			me.PositionNoOffset = new Vector3(to.X, to.Y, to.Z + 0.4f);
			me.IsPositionFrozen = true;
			unfreezeAt = now + 900;
			solid = to; solidInt = 0;
			rescuedAt = now;
			fallSince = 0;
			GTA.UI.Screen.ShowSubtitle("~y~Провал в текстуры — возвращаю " + how + ". Записано в журнал.", 3500);
		}
	}
}

public static class TeleGuard { public static int Until; }
