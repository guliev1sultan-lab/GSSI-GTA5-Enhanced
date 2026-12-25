using System;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public class CarLineup : Script
{
	private static string[] Cars = { "24x6m", "abtrs7", "amg63s", "bentgt", "luse", "m5g90", "mgls600", "mmsc", "mrrc", "recoil", "300vxr", "avent", "strade" };
	private static readonly Vector3 Start = new Vector3(-1340f, -3040f, 13.95f);
	private const float Heading = 330f;
	private int step = -2, nextAt, waitUntil, checkAt;
	private Model cur;

	public CarLineup() { Tick += OnTick; Interval = 200; }

	private static string FilePath => GssiLog.Dir == null ? null : Path.Combine(GssiLog.Dir, "car-lineup.txt");

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			int now = Game.GameTime;
			if (step == -2)
			{
				if (now < checkAt) return;
				checkAt = now + 3000;
				string f = FilePath;
				if (f == null || !File.Exists(f) || Game.IsLoading || !Game.Player.CanControlCharacter) return;
				try { string[] w = File.ReadAllText(f).Split(new[] { ' ', ',', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries); if (w.Length > 0 && w[0] != "go") Cars = w; } catch { }
				try { File.Delete(f); } catch { }
				Ped me = Game.Player.Character;
				if (me.IsInVehicle()) me.Task.WarpOutOfVehicle(me.CurrentVehicle);
				me.Position = Start + new Vector3(-6f, -10f, 0.5f);
				me.Heading = Heading;
				foreach (string l in SirenKit.Models)
					if (l.Length > 0) GssiLog.Write("car lineup: балка " + l + " — " + (new Model(l).IsInCdImage ? "есть в игре" : "НЕТ в игре"));
				GssiLog.Write("car lineup: начало, машин " + Cars.Length);
				step = -1; nextAt = now + 4000;
				return;
			}
			if (now < nextAt) return;
			if (step == -1) { step = 0; }
			if (step >= Cars.Length) { GssiLog.Write("car lineup: ГОТОВО, все " + Cars.Length + " поставлены"); GTA.UI.Notification.PostTicker("Проверка машин: все " + Cars.Length + " стоят в ряд.", true); step = -2; checkAt = now + 3000; return; }
			string name = Cars[step];
			if (waitUntil == 0)
			{
				cur = new Model(name);
				if (!cur.IsInCdImage || !cur.IsVehicle) { GssiLog.Write("car lineup: " + name + " — НЕТ в игре"); step++; nextAt = now + 300; return; }
				GssiLog.Write("car lineup: " + name + " — гружу модель");
				cur.Request();
				waitUntil = now + 20000;
				return;
			}
			if (!cur.IsLoaded)
			{
				if (now > waitUntil) { GssiLog.Write("car lineup: " + name + " — модель НЕ загрузилась за 20 с"); waitUntil = 0; step++; }
				return;
			}
			double a = Heading * Math.PI / 180.0;
			Vector3 right = new Vector3((float)Math.Cos(a), (float)Math.Sin(a), 0f);
			Vector3 pos = Start + right * (step * 4.2f);
			Vehicle v = World.CreateVehicle(cur, pos, Heading);
			cur.MarkAsNoLongerNeeded();
			waitUntil = 0;
			if (v == null || !v.Exists()) GssiLog.Write("car lineup: " + name + " — не создана");
			else { v.PlaceOnGround(); v.IsPersistent = true; GssiLog.Write("car lineup: " + name + " — стоит (" + (step + 1) + "/" + Cars.Length + ")"); }
			step++; nextAt = now + 2500;
		}
		catch (Exception ex) { GssiLog.Write("car lineup: ошибка " + ex.Message); step = -2; }
	}
}
