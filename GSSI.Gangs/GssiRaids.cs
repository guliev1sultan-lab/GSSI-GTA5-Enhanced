using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Gangs;

public class GssiRaids
{
	private readonly GangWar gw;
	private readonly Random rnd = new Random();
	private float nextAt = -1f;
	private float endAt;
	private int target = int.MinValue;
	private int from;
	private int group;
	private Blip blip;

	public GssiRaids(GangWar gw)
	{
		this.gw = gw;
	}

	public void Tick()
	{
		float now = GSSI.Ui.Ui.Time;
		if (nextAt < 0f) nextAt = now + 180f + rnd.Next(180);
		if (target != int.MinValue)
		{
			if (now >= endAt) Resolve();
			return;
		}
		if (now < nextAt) return;
		nextAt = now + 240f + rnd.Next(300);
		if (!gw.Holdings.Merged) return;
		Start();
	}

	private void Start()
	{
		string me = gw.S.MyGangId;
		var options = new List<(int from, int to)>();
		foreach (int d in gw.Map.DistrictsOf(me, gw.S))
		{
			foreach (int n in gw.Map.Neighbours(d))
			{
				string owner = gw.Map.DistrictOwner(n);
				if (owner == "" || owner == me || gw.Ai.FriendlyToPlayer(owner) || gw.Wars.WarIn(n) != null) continue;
				options.Add((d, n));
			}
		}
		if (options.Count == 0) return;
		var pick = options[rnd.Next(options.Count)];
		from = pick.from;
		target = pick.to;
		group = rnd.Next(5, 11);
		endAt = GSSI.Ui.Ui.Time + 60f + rnd.Next(60);
		Vector2 c = gw.Map.DistrictCenter(target);
		try
		{
			blip = BlipReg.Make(new Vector3(c.X, c.Y, 0f), 180f);
			blip.Color = BlipColor.Red;
			blip.Alpha = 110;
			blip.IsFlashing = true;
			blip.Name = "Налёт вашей банды";
		}
		catch { blip = null; }
		Gang g = gw.S.Find(gw.Map.DistrictOwner(target));
		Toast.Show("Налёт", group + " ваших бойцов пошли грабить: " + gw.Map.AreaName(target) + (g != null ? " (" + g.Name + ")" : ""), Theme.Accent);
		Log.Write($"Gssi raid: {group} from {from} to {target}");
	}

	private void Resolve()
	{
		if (blip != null && blip.Exists()) blip.Delete();
		blip = null;
		int t = target;
		target = int.MinValue;
		if (gw.Map.DistrictOwner(t) == gw.S.MyGangId || gw.Map.DistrictOwner(from) != gw.S.MyGangId) return;
		int defenders = gw.Map.Fighters(t);
		float p = group / (group + defenders * 0.4f + 1f);
		p = Math.Max(0.25f, Math.Min(0.85f, p));
		string area = gw.Map.AreaName(t);
		if (rnd.NextDouble() < p)
		{
			int money = group * rnd.Next(3000, 8001);
			int lost = rnd.Next(0, 3);
			gw.Map.AdjustStash(from, 0, money, save: false);
			gw.Map.AdjustResources(t, -rnd.Next(3, 9), save: false);
			if (lost > 0) gw.Map.AdjustResources(from, -lost, save: false);
			gw.Map.Save();
			Toast.Show("Налёт удался", area + ": +$" + money.ToString("N0") + " в общак" + (lost > 0 ? ", потеряли " + lost : ""), new Col(90, 200, 120));
			Log.Write($"Gssi raid on {t} ok: +{money}, lost {lost}");
		}
		else
		{
			int lost = rnd.Next(2, Math.Max(3, group / 2 + 1));
			gw.Map.AdjustResources(from, -lost, save: true);
			Toast.Show("Налёт сорвался", area + ": отбились, потеряли " + lost + " бойцов", Theme.Accent);
			Log.Write($"Gssi raid on {t} failed: lost {lost}");
		}
	}

	public void Cleanup()
	{
		if (blip != null && blip.Exists()) blip.Delete();
		blip = null;
	}
}
