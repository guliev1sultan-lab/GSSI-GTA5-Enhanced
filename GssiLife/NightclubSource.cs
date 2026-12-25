using System;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class NightclubSource
{
	private const int TimeLimitMs = 20 * 60 * 1000;

	private bool active, spawned;
	private string bizId;
	private int good, units, stage, startedAt, nextCheck;
	private Vector3 pickup, drop;
	private Vehicle van;
	private Blip blip;
	private readonly Random rng = new Random();

	internal bool Active => active;

	internal bool Manages(Vehicle v) => v != null && van != null && v == van;

	internal string Start(PlayerState s, BusinessState b, int g, Action save)
	{
		if (active) return "Задание на груз уже идёт";
		if (NightclubCore.ReadJob(s) != null) return "Уже идёт задание клуба";
		if (NightclubCore.RaidActive(s)) return "Сначала отбейте налёт на клуб";
		int pick = NightclubCore.FetchGood(s, b, g, out int n);
		if (pick < 0) return "Сейчас не нужно (нет источника товара или склад полон)";
		string cd = DispatchCooldown.Wait(s, b);
		if (cd != null) return cd;
		NightclubCatalog.Site site = NightclubCatalog.Sites[b.Location];
		bizId = b.Id;
		good = pick;
		units = n;
		pickup = McMissionKit.Street(McMissionKit.Pick(false, rng, site.Entrance, 800f));
		drop = McMissionKit.Street(site.Entrance);
		stage = 0;
		spawned = false;
		active = true;
		startedAt = Game.GameTime;
		blip = BlipReg.Make(pickup);
		blip.Color = BlipColor.Yellow;
		blip.ShowRoute = true;
		blip.Name = "Груз для клуба";
		McMissionKit.Lester("Йохан", "Груз для склада клуба (" + NightclubCatalog.GoodsRu[pick] + ", " + n + " ед.) ждёт в городе. Заберите фургон и привезите к клубу.");
		GssiLog.Write("club source: самому — " + NightclubCatalog.GoodsRu[pick] + " +" + n + " из " + pickup.X.ToString("0") + "," + pickup.Y.ToString("0"));
		return null;
	}

	internal void Tick(PlayerState s, Action save)
	{
		if (!active) return;
		int now = Game.GameTime;
		if (now < nextCheck) return;
		nextCheck = now + 250;
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;
		if (!s.Businesses.TryGetValue(bizId, out BusinessState b) || !b.Owned) { End(false, "клуб не найден"); return; }
		if (now - startedAt > TimeLimitMs) { End(false, "время вышло"); return; }
		if (me.IsDead) { End(false, "вы погибли"); return; }
		if (!spawned)
		{
			Screen.ShowSubtitle("Заберите фургон с грузом для клуба.", 300);
			if (me.Position.DistanceTo(pickup) < 220f) SpawnVan();
			return;
		}
		if (van == null || !van.Exists() || van.IsDead) { End(false, "фургон уничтожен"); return; }
		if (stage == 0)
		{
			if (me.IsInVehicle(van))
			{
				stage = 1;
				if (blip != null && blip.Exists()) blip.Delete();
				blip = BlipReg.Make(drop);
				blip.Color = BlipColor.Yellow;
				blip.ShowRoute = true;
				blip.Name = "Клуб";
				GssiNotify.Job("Клуб", "груз в фургоне — везите к клубу");
			}
			else Screen.ShowSubtitle("Сядьте в фургон с грузом.", 300);
			return;
		}
		if (!me.IsInVehicle(van)) { Screen.ShowSubtitle("Вернитесь в фургон с грузом.", 300); return; }
		float d = van.Position.DistanceTo(drop);
		if (d < 60f) World.DrawMarker(MarkerType.Cylinder, drop - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(5f, 5f, 1f), Color.FromArgb(110, 240, 200, 80));
		Screen.ShowSubtitle("Привезите груз к клубу: " + (int)d + " м", 300);
		if (d < 9f && van.Speed < 3f) Deliver(s, b, save);
	}

	private void SpawnVan()
	{
		string model = good == 0 || good == 1 ? "mule" : "speedo";
		Model m = new Model(model);
		if (!m.IsInCdImage || !m.Request(3000)) m = new Model("speedo");
		m.Request(3000);
		van = World.CreateVehicle(m, pickup, rng.Next(360));
		m.MarkAsNoLongerNeeded();
		if (van == null) { End(false, "не удалось создать фургон"); return; }
		van.IsPersistent = true;
		spawned = true;
		stage = 0;
		if (blip != null && blip.Exists()) blip.Delete();
		blip = van.AddBlip();
		blip.Color = BlipColor.Yellow;
		blip.Name = "Груз для клуба";
	}

	private void Deliver(PlayerState s, BusinessState b, Action save)
	{
		int added = 0;
		try
		{
			added = NightclubCore.AddGoods(s, b, good, units);
			DispatchCooldown.Mark(s, b);
			Game.Player.Character.Task.LeaveVehicle();
			save();
		}
		catch (Exception ex) { GssiLog.Write("club source deliver: " + ex.Message); }
		GssiNotify.Job("Клуб", "груз привезён: +" + added + " ед. (" + NightclubCatalog.GoodsRu[good] + "), " + NightclubCore.Stock(s, b)[good] + "/" + NightclubCore.Capacity(b, good));
		GssiLog.Write("club source: привезли сами +" + added + " " + NightclubCatalog.GoodsRu[good]);
		End(true, null);
	}

	private void End(bool ok, string why)
	{
		if (!ok) GssiNotify.Job("Клуб", "груз сорван" + (why != null ? " — " + why : ""));
		if (!ok) GssiLog.Write("club source: сорвано — " + why);
		Cleanup();
	}

	internal void Cleanup()
	{
		active = false;
		spawned = false;
		stage = 0;
		if (blip != null && blip.Exists()) blip.Delete();
		blip = null;
		if (van != null && van.Exists())
		{
			if (van.AttachedBlip != null && van.AttachedBlip.Exists()) van.AttachedBlip.Delete();
			van.IsPersistent = false;
			van.MarkAsNoLongerNeeded();
		}
		van = null;
	}
}
