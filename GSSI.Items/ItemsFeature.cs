using System;
using GTA;
using GSSI.Core;
using GSSI.Gangs;
using GSSI.Ui;

namespace GSSI.Items;

public class ItemsFeature
{
	private readonly Func<Settings> settings;

	private bool wasDead;

	private bool stripWeapons;

	public static ItemsFeature Current { get; private set; }

	public Inventory Inv { get; } = new Inventory();

	public Stash Stash { get; } = new Stash();

	public Drops Drops { get; }

	public RpRunner Rp { get; } = new RpRunner();

	public GuitarPlayer Guitar { get; } = new GuitarPlayer();

	public Traders Traders { get; }

	public ItemsFeature(Func<Settings> settings)
	{
		this.settings = settings;
		Current = this;
		Drops = new Drops(Inv, settings);
		Traders = new Traders(Inv, settings);
	}

	public void Init()
	{
		ItemCatalog.Load();
		Inv.Load();
		Stash.Load();
	}

	public void Tick()
	{
		Ped character = Game.Player.Character;
		LoseOnDeath(character);
		Drops.Tick(character);
		Guitar.Tick(Rp.PlayingInstrument);
		Rp.Tick();
		Traders.Tick();
	}

	private void LoseOnDeath(Ped player)
	{
		bool flag = player != null && player.Exists() && player.IsDead;
		if (flag && !wasDead)
		{
			Settings obj = settings();
			if (obj != null && obj.LoseWeaponsOnDeath)
			{
				stripWeapons = true;
			}
		}
		if (!flag && stripWeapons && player != null && player.Exists())
		{
			stripWeapons = false;
			player.Weapons.RemoveAll();
			Toast.Show(Loc.T("set.loseweapons"), Loc.T("inv.weaponslost"), Theme.Accent);
			Log.Write("Died: weapons lost (setting on).");
		}
		if (flag && !wasDead && Difficulty.LoseInventoryOnDeath && Inv.TotalItems > 0)
		{
			int totalItems = Inv.TotalItems;
			Inv.Clear();
			Stats.Add("inventorylost", 1L);
			Toast.Show(Loc.T("inv.lost"), string.Format("{0} {1}", totalItems, Loc.T("inv.lost.items")), Theme.Accent, Loc.T("inv.lost.note"));
			Log.Write($"Died: {totalItems} inventory items lost ({Difficulty.Current}).");
		}
		wasDead = flag;
	}

	public void Reset()
	{
		Traders.Dismiss(announce: false);
		Portraits.ReleaseAll();
		Guitar.Shutdown();
		Rp.Shutdown();
		Drops.Clear();
		Inv.Clear();
		Stash.Clear();
	}

	public void Shutdown()
	{
		Traders.Dismiss(announce: false);
		Portraits.ReleaseAll();
		Guitar.Shutdown();
		Rp.Shutdown();
		Drops.Clear();
	}
}
