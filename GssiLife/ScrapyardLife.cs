using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public sealed class ScrapyardLifeScript
{
	private static readonly Vector3 Center = new Vector3(1524.33f, -2108.27f, 75.72f);
	private const string BizId = "el_burro_scrapyard";
	private const string LedgerCat = "story_scrapyard";

	private const float NearDist = 150f;
	private const float FarDist = 250f;
	private const int WorkersWanted = 5;
	private const int CooldownMs = 12 * 60 * 1000;
	private const int JobTimeoutMs = 20 * 60 * 1000;

	private static readonly string[] WorkerModels = { "s_m_y_construct_01", "s_m_y_construct_02", "s_m_m_gardener_01", "s_m_y_dockwork_01", "s_m_y_construct_01" };
	private static readonly string[] Scenarios = { "WORLD_HUMAN_WELDING", "WORLD_HUMAN_HAMMERING", "WORLD_HUMAN_CLIPBOARD", "WORLD_HUMAN_SMOKING", "WORLD_HUMAN_STAND_IMPATIENT" };

	private static readonly int LotFlags = unchecked((int)(
		VehicleDrivingFlags.StopForVehicles |
		VehicleDrivingFlags.StopForPeds |
		VehicleDrivingFlags.SteerAroundPeds |
		VehicleDrivingFlags.SteerAroundObjects |
		VehicleDrivingFlags.SteerAroundStationaryVehicles));

	private readonly Random rnd = new Random();

	private readonly List<Vector3> pts = new List<Vector3>();
	private bool scanDone, scanRunning;
	private int scanIdx, scanAttempt, nextScanAt;
	private float refZ;
	private Vector3 jobPoint;
	private bool haveJobPoint;
	private bool waitLogged;

	private bool active;
	private readonly List<Ped> workers = new List<Ped>();
	private readonly List<Vector3> workerPos = new List<Vector3>();
	private readonly List<int> workerScn = new List<int>();
	private Ped lifter;
	private Vehicle forklift;
	private readonly List<Vector3> route = new List<Vector3>();
	private int routeIdx, nextMoveAt, stuckSince, lastCmdAt;
	private Vector3 lastLiftPos;
	private int nextCheckAt, nextRespawnAt;

	private enum JobState { Idle, Fetch, Deliver, Dropping }
	private JobState job = JobState.Idle;
	private Vehicle jobCar;
	private Blip carBlip, dropBlip;
	private int jobStartedAt, cooldownUntil, dropAt, nextOwnAt, jobPay;
	private bool owned, carFrozen;
	private string jobModel;
	private int lastCooldownHint;

	private const bool LifeEnabled = false;

	private void OnAborted(object sender, EventArgs e)
	{
		try { Remove("script aborted"); } catch { }
		try { CleanJob(); } catch { }
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{

			if (!LifeEnabled)
			{

				return;
			}
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists()) return;
			float d = me.Position.DistanceTo(Center);
			int now = Game.GameTime;

			if (!active && d < NearDist) Begin();
			else if (active && d > FarDist) Remove("player left (" + ((int)d) + " m)");

			if (active) Life(now, d);

			if (job == JobState.Idle && d > 400f) return;
			if (now >= nextOwnAt)
			{
				nextOwnAt = now + 5000;
				bool was = owned;
				owned = ReadOwned();
				if (owned != was) GssiLog.Write("scrapyard job: yard " + (owned ? "owned" : "not owned"));
			}
			Job(now, d, me);
		}
		catch (Exception ex)
		{
			GssiLog.Write("scrapyard life: tick " + ex.Message);
		}
	}

	private void Begin()
	{
		active = true;
		waitLogged = false;
		nextCheckAt = 0;
		GssiLog.Write("scrapyard life: near, start");
	}

	private void Life(int now, float d)
	{
		if (!scanDone)
		{
			if (now >= nextScanAt) ScanStep();
			return;
		}
		if (workers.Count == 0 && forklift == null)
		{
			if (now >= nextRespawnAt) SpawnAll();
			return;
		}
		if (now < nextCheckAt) { ForkliftTick(now); return; }
		nextCheckAt = now + 1000;

		bool lost = false;
		for (int i = workers.Count - 1; i >= 0; i--)
		{
			Ped p = workers[i];
			if (p == null || !p.Exists() || p.IsDead || p.Position.DistanceTo(workerPos[i]) > 40f || p.Position.Z < Center.Z - 12f)
			{
				if (p != null && p.Exists()) p.Delete();
				workers.RemoveAt(i); workerPos.RemoveAt(i); workerScn.RemoveAt(i);
				lost = true;
			}
		}
		if (forklift != null && (!forklift.Exists() || forklift.IsDead || lifter == null || !lifter.Exists() || lifter.IsDead))
		{
			if (lifter != null && lifter.Exists()) lifter.Delete();
			if (forklift != null && forklift.Exists() && Game.Player.Character.CurrentVehicle != forklift) forklift.Delete();
			forklift = null; lifter = null; lost = true;
		}
		if (lost) { nextRespawnAt = now + 90000; GssiLog.Write("scrapyard life: lost someone, refill in 90 s"); }
		if (now >= nextRespawnAt && (workers.Count < 3 || forklift == null)) Refill();
	}

	private static float Ground(float x, float y, float from)
	{
		OutputArgument gz = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x, y, from, gz, false, false)) return float.NaN;
		return gz.GetResult<float>();
	}

	private List<Vector3> cand;
	private void ScanStep()
	{
		if (!scanRunning)
		{
			float c = Ground(Center.X, Center.Y, Center.Z + 4f);
			if (float.IsNaN(c))
			{
				if (!waitLogged) { GssiLog.Write("scrapyard life: ground not loaded yet, waiting"); waitLogged = true; }
				nextScanAt = Game.GameTime + 1500;
				return;
			}
			refZ = scanAttempt == 0 ? c : Center.Z - 1f;
			cand = new List<Vector3>();
			for (float dx = -24f; dx <= 24.01f; dx += 3.5f)
				for (float dy = -24f; dy <= 24.01f; dy += 3.5f)
					if (dx * dx + dy * dy <= 24f * 24f) cand.Add(new Vector3(Center.X + dx, Center.Y + dy, 0f));
			cand = cand.OrderBy(v => v.DistanceTo2D(Center)).ToList();
			pts.Clear();
			scanIdx = 0;
			scanRunning = true;
		}
		for (int k = 0; k < 14 && scanIdx < cand.Count; k++, scanIdx++)
		{
			Vector3 q = cand[scanIdx];
			float gz = Ground(q.X, q.Y, refZ + 3.2f);
			if (float.IsNaN(gz) || Math.Abs(gz - refZ) > 1.0f) continue;
			bool ok = true;
			float[] ox = { 2f, -2f, 0f, 0f }, oy = { 0f, 0f, 2f, -2f };
			for (int j = 0; j < 4 && ok; j++)
			{
				float g2 = Ground(q.X + ox[j], q.Y + oy[j], refZ + 3.2f);
				if (float.IsNaN(g2) || Math.Abs(g2 - gz) > 0.6f) ok = false;
			}
			if (ok) pts.Add(new Vector3(q.X, q.Y, gz));
		}
		if (scanIdx < cand.Count) return;
		scanRunning = false;
		GssiLog.Write("scrapyard life: scan " + (scanAttempt + 1) + " ground " + refZ.ToString("0.0") + " flat points " + pts.Count);
		if (pts.Count < 4)
		{
			scanAttempt++;
			nextScanAt = Game.GameTime + 5000;
			if (scanAttempt > 3) { scanAttempt = 0; nextScanAt = Game.GameTime + 30000; GssiLog.Write("scrapyard life: too few flat points, retry in 30 s"); }
			return;
		}
		scanDone = true;

		haveJobPoint = false;
		foreach (Vector3 p in pts)
		{
			float dd = p.DistanceTo2D(Center);
			if (dd >= 6.5f && dd <= 15f) { jobPoint = p; haveJobPoint = true; break; }
		}
		GssiLog.Write("scrapyard job: order point " + (haveJobPoint ? jobPoint.X.ToString("0.0") + " " + jobPoint.Y.ToString("0.0") + " " + jobPoint.Z.ToString("0.0") : "none (no flat spot 6.5-15 m)"));
	}

	private bool Far(Vector3 p, IEnumerable<Vector3> others, float min) => others.All(o => o.DistanceTo2D(p) >= min);

	private void SpawnAll()
	{
		nextRespawnAt = Game.GameTime + 90000;
		Refill();
	}

	private void Refill()
	{
		nextRespawnAt = Game.GameTime + 90000;

		var taken = new List<Vector3>(workerPos);
		if (haveJobPoint) taken.Add(jobPoint);
		taken.AddRange(route);
		if (forklift != null && forklift.Exists()) taken.Add(forklift.Position);
		int made = 0;
		var used = new HashSet<int>(workerScn);
		for (int i = 0; i < pts.Count && workers.Count < WorkersWanted; i++)
		{
			Vector3 p = pts[i];
			if (p.DistanceTo2D(Center) < 3f || !Far(p, taken, 5f)) continue;
			int scn = 0;
			while (scn < Scenarios.Length && used.Contains(scn)) scn++;
			if (scn >= Scenarios.Length) scn = Scenarios.Length - 1;
			Ped w = MakePed(WorkerModels[scn % WorkerModels.Length], p, (float)(rnd.NextDouble() * 360.0));
			if (w == null) continue;
			Function.Call(Hash.TASK_START_SCENARIO_AT_POSITION, w.Handle, Scenarios[scn], p.X, p.Y, p.Z, w.Heading, -1, false, true);
			workers.Add(w); workerPos.Add(p); workerScn.Add(scn); used.Add(scn); taken.Add(p);
			made++;
		}
		int forks = 0;
		if (forklift == null)
		{

			var spots = new List<Vector3>();
			foreach (Vector3 p in pts)
			{
				if (p.DistanceTo2D(Center) < 3f || !Far(p, taken, 6f) || !Far(p, spots, 8f)) continue;
				spots.Add(p);
				if (spots.Count == 3) break;
			}
			if (spots.Count >= 2)
			{
				Model fm = new Model("forklift");
				if (fm.IsInCdImage && fm.Request(3000))
				{
					Vector3 s0 = spots[0];
					Vector3 look = spots[1] - s0;
					float head = (float)(Math.Atan2(-look.X, look.Y) * 180.0 / Math.PI);
					Vehicle f = World.CreateVehicle(fm, s0, head);
					fm.MarkAsNoLongerNeeded();
					Ped drv = f == null ? null : MakePed("s_m_y_dockwork_01", s0, head);
					if (f != null && drv != null)
					{
						f.IsPersistent = true;
						f.PlaceOnGround();
						f.LockStatus = VehicleLockStatus.Unlocked;
						drv.SetIntoVehicle(f, VehicleSeat.Driver);
						f.IsEngineRunning = true;
						forklift = f; lifter = drv;
						route.Clear(); route.AddRange(spots);
						routeIdx = 0;
						nextMoveAt = Game.GameTime + 8000;
						lastLiftPos = f.Position; stuckSince = Game.GameTime;
						forks = 1; made++;
					}
					else
					{
						if (f != null && f.Exists()) f.Delete();
						if (drv != null && drv.Exists()) drv.Delete();
					}
				}
			}
		}
		if (made > 0) GssiLog.Write("scrapyard life: spawned " + made + " (workers " + workers.Count + ", forklift " + (forklift != null ? 1 : 0) + ")");
		else if (workers.Count == 0) GssiLog.Write("scrapyard life: spawned 0 (no free flat points or models)");
	}

	private Ped MakePed(string model, Vector3 pos, float heading)
	{
		Model m = new Model(model);
		if (!m.IsInCdImage || !m.Request(3000)) return null;
		Ped p = World.CreatePed(m, pos, heading);
		m.MarkAsNoLongerNeeded();
		if (p == null) return null;
		p.IsPersistent = true;
		p.KeepTaskWhenMarkedAsNoLongerNeeded = true;
		p.RelationshipGroup = Game.Player.Character.RelationshipGroup;
		Function.Call(Hash.SET_PED_CAN_BE_DRAGGED_OUT, p.Handle, false);
		return p;
	}

	private void ForkliftTick(int now)
	{
		if (forklift == null || !forklift.Exists() || lifter == null || !lifter.Exists()) return;
		if (Game.Player.Character.CurrentVehicle == forklift) return;
		if (route.Count < 2) return;

		if (forklift.Position.DistanceTo(lastLiftPos) > 0.8f) { lastLiftPos = forklift.Position; stuckSince = now; }
		else if (now - stuckSince > 12000 && now - lastCmdAt < 40000 && forklift.Position.DistanceTo2D(route[routeIdx]) > 4f)
		{
			stuckSince = now;
			GoNext(now, "stuck");
			return;
		}
		if (now >= nextMoveAt) GoNext(now, "move");
	}

	private void GoNext(int now, string why)
	{
		routeIdx = (routeIdx + 1) % route.Count;
		Vector3 t = route[routeIdx];
		Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD, lifter.Handle, forklift.Handle, t.X, t.Y, t.Z, 3f, 0, forklift.Model.Hash, LotFlags, 1.5f, 1f);
		nextMoveAt = now + 25000 + rnd.Next(0, 20000);
		stuckSince = now;
		lastCmdAt = now;
		if (why == "stuck") GssiLog.Write("scrapyard life: forklift stuck, next point " + routeIdx);
	}

	private void Remove(string why)
	{
		if (!active) return;
		active = false;
		int n = workers.Count + (forklift != null ? 1 : 0);
		foreach (Ped p in workers) if (p != null && p.Exists()) p.Delete();
		workers.Clear(); workerPos.Clear(); workerScn.Clear();
		if (lifter != null && lifter.Exists()) lifter.Delete();
		if (forklift != null && forklift.Exists() && Game.Player.Character.CurrentVehicle != forklift) forklift.Delete();
		lifter = null; forklift = null;
		route.Clear();
		GssiLog.Write("scrapyard life: removed " + n + " (" + why + ")");
	}

	private static string savePath;
	private static bool ReadOwned()
	{
		try
		{
			if (savePath == null)
				savePath = Path.Combine(Path.GetDirectoryName(typeof(ScrapyardLifeScript).Assembly.Location), "GssiBiz", "GssiBiz.save.json");
			if (!File.Exists(savePath)) return false;
			string t;
			using (var fs = new FileStream(savePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
			using (var sr = new StreamReader(fs)) t = sr.ReadToEnd();
			int a = t.IndexOf("\"OwnedBusinesses\"", StringComparison.Ordinal);
			if (a < 0) return false;
			int b = t.IndexOf(']', a);
			if (b < 0) return false;
			return t.Substring(a, b - a).IndexOf("\"" + BizId + "\"", StringComparison.OrdinalIgnoreCase) >= 0;
		}
		catch { return false; }
	}

	private void Job(int now, float d, Ped me)
	{
		switch (job)
		{
		case JobState.Idle:
			if (!owned || !scanDone || !haveJobPoint || d > 80f) return;
			float dj = me.Position.DistanceTo2D(jobPoint);
			if (dj > 40f) return;
			if (now < cooldownUntil)
			{
				if (dj < 3f && now - lastCooldownHint > 4000)
				{
					lastCooldownHint = now;
					GssiHint.Frame("Следующий заказ на разборку через " + ((cooldownUntil - now + 59999) / 60000) + " мин");
				}
				return;
			}
			World.DrawMarker(MarkerType.Cylinder, new Vector3(jobPoint.X, jobPoint.Y, jobPoint.Z - 0.9f), Vector3.Zero, Vector3.Zero, new Vector3(1.6f, 1.6f, 1.2f), Color.FromArgb(120, 240, 200, 80));
			if (dj < 2f && !me.IsInVehicle())
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Взять заказ на разборку");
				if (Game.IsControlJustPressed(Control.Context)) StartJob(now);
			}
			break;

		case JobState.Fetch:
		case JobState.Deliver:
			if (jobCar == null || !jobCar.Exists() || jobCar.IsDead || !jobCar.IsDriveable)
			{
				Fail("машина потеряна");
				return;
			}
			if (now - jobStartedAt > JobTimeoutMs)
			{
				Fail("время вышло");
				return;
			}

			if (carFrozen && jobCar.Position.DistanceTo(me.Position) < 90f)
			{
				jobCar.IsPositionFrozen = false;
				carFrozen = false;
			}
			if (job == JobState.Fetch && me.CurrentVehicle == jobCar)
			{
				job = JobState.Deliver;
				if (carBlip != null && carBlip.Exists()) { carBlip.Delete(); carBlip = null; }
				dropBlip = BlipReg.Make(Center);
				dropBlip.Sprite = BlipSprite.Garage;
				dropBlip.Color = BlipColor.Yellow;
				dropBlip.Name = "Разборка Роджерса";
				dropBlip.ShowRoute = true;
				GssiNotify.Job("Разборка", "везите машину на свалку");
				GssiLog.Write("scrapyard job: car taken, deliver to yard");
			}
			else if (job == JobState.Deliver && me.CurrentVehicle != jobCar && me.Position.DistanceTo(jobCar.Position) > 40f)
			{

				job = JobState.Fetch;
				if (dropBlip != null && dropBlip.Exists()) { dropBlip.Delete(); dropBlip = null; }
				carBlip = jobCar.AddBlip();
				carBlip.Color = BlipColor.Yellow; carBlip.Name = "Машина на разборку"; carBlip.ShowRoute = true;
			}
			if (job == JobState.Deliver)
			{
				if (d < 60f) World.DrawMarker(MarkerType.Cylinder, new Vector3(Center.X, Center.Y, Center.Z - 0.9f), Vector3.Zero, Vector3.Zero, new Vector3(9f, 9f, 1.2f), Color.FromArgb(90, 240, 200, 80));
				if (me.CurrentVehicle == jobCar && jobCar.Position.DistanceTo2D(Center) < 9f && jobCar.Speed < 5f) Deliver(now, me);
			}
			break;

		case JobState.Dropping:
			if ((!me.IsInVehicle(jobCar) && now >= dropAt - 3500) || now >= dropAt)
			{
				CleanJob();
				job = JobState.Idle;
				cooldownUntil = now + CooldownMs;
				GssiLog.Write("scrapyard job: car dismantled, next order in 12 min");
			}
			break;
		}
	}

	private void StartJob(int now)
	{
		string[] chop = null;
		try { PlayerState s = GssiLifeScript.Instance?.StateForMenu; if (s != null) chop = SalvageChop.ChopList(s); } catch { }
		bool fromList = chop != null && chop.Length > 0 && rnd.Next(100) < 25;
		string model = fromList ? chop[rnd.Next(chop.Length)] : SalvageChop.CommonModels[rnd.Next(SalvageChop.CommonModels.Length)];
		Model m = new Model(model);
		if (!m.IsInCdImage || !m.Request(3000))
		{
			model = SalvageChop.CommonModels[0];
			m = new Model(model);
			if (!m.IsInCdImage || !m.Request(3000)) { GssiNotify.Job("Разборка", "заказов пока нет"); cooldownUntil = now + 60000; return; }
		}

		Vector3 at = Vector3.Zero; float head = 0f; bool found = false;
		for (int t = 0; t < 14 && !found; t++)
		{
			double a = rnd.NextDouble() * Math.PI * 2;
			float r = 100f + (float)rnd.NextDouble() * 100f;
			Vector3 q = new Vector3(Center.X + (float)Math.Cos(a) * r, Center.Y + (float)Math.Sin(a) * r, Center.Z);
			OutputArgument op = new OutputArgument(), oh = new OutputArgument();
			if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, q.X, q.Y, q.Z, op, oh, 0, 3f, 0)) continue;
			Vector3 p = op.GetResult<Vector3>();
			float dc = p.DistanceTo2D(Center);
			if (dc < 90f || dc > 230f) continue;
			at = p; head = oh.GetResult<float>(); found = true;
		}
		if (!found) { m.MarkAsNoLongerNeeded(); GssiNotify.Job("Разборка", "заказов пока нет"); cooldownUntil = now + 60000; GssiLog.Write("scrapyard job: no road node for car"); return; }
		Vehicle v = World.CreateVehicle(m, at, head);
		m.MarkAsNoLongerNeeded();
		if (v == null) { GssiNotify.Job("Разборка", "заказов пока нет"); cooldownUntil = now + 60000; return; }
		v.IsPersistent = true;
		v.PlaceOnGround();
		MissionCar.Mark(v, model);
		v.IsPositionFrozen = true;
		carFrozen = true;
		jobCar = v;
		jobModel = model;
		int cls = Function.Call<int>(Hash.GET_VEHICLE_CLASS_FROM_NAME, Game.GenerateHash(model));
		int pay = SalvageChop.ClassPay(cls) * 45 / 100 * (fromList ? 2 : 1);
		jobPay = Math.Max(800, pay / 50 * 50);
		carBlip = v.AddBlip();
		carBlip.Color = BlipColor.Yellow;
		carBlip.Name = "Машина на разборку";
		carBlip.ShowRoute = true;
		job = JobState.Fetch;
		jobStartedAt = now;
		string nice = SalvageChop.Nice(model);
		GssiNotify.Job("Разборка", "заказ: " + nice + " (метка на карте), $" + jobPay.ToString("N0"));
		GssiLog.Write("scrapyard job: started " + model + (fromList ? " (из списка заказов)" : "") + " pay $" + jobPay + " car at " + at.X.ToString("0") + " " + at.Y.ToString("0") + " (" + ((int)at.DistanceTo2D(Center)) + " m)");
	}

	private void Deliver(int now, Ped me)
	{
		try { PlayerState s = GssiLifeScript.Instance?.StateForMenu; if (s != null) s.Bank = Game.Player.Money; } catch { }
		GssiLedger.Income(LedgerCat, jobPay, "Разборка на свалке: " + SalvageChop.Nice(jobModel));
		GssiNotify.Job("Разборка", "машину приняли, +$" + jobPay.ToString("N0"));
		GssiLog.Write("scrapyard job: delivered " + jobModel + " $" + jobPay);
		if (dropBlip != null && dropBlip.Exists()) { dropBlip.Delete(); dropBlip = null; }
		if (carBlip != null && carBlip.Exists()) { carBlip.Delete(); carBlip = null; }
		me.Task.LeaveVehicle(jobCar, false);
		job = JobState.Dropping;
		dropAt = now + 5000;
	}

	private void Fail(string why)
	{
		GssiNotify.Job("Разборка", "заказ сорван — " + why);
		GssiLog.Write("scrapyard job: failed (" + why + "), next order in 12 min");
		CleanJob();
		job = JobState.Idle;
		cooldownUntil = Game.GameTime + CooldownMs;
	}

	private void CleanJob()
	{
		if (carBlip != null && carBlip.Exists()) carBlip.Delete();
		if (dropBlip != null && dropBlip.Exists()) dropBlip.Delete();
		carBlip = null; dropBlip = null;
		if (jobCar != null && jobCar.Exists())
		{
			if (Game.Player.Character.CurrentVehicle == jobCar) Game.Player.Character.Task.LeaveVehicle(jobCar, true);
			jobCar.IsPositionFrozen = false;
			jobCar.Delete();
		}
		jobCar = null;
		carFrozen = false;
	}
}
