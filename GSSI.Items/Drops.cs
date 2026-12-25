using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Gangs;
using GSSI.Ui;

namespace GSSI.Items;

public class Drops
{
	private class Drop
	{
		public ItemDef Item;

		public Vector3 Pos;

		public float Expires;

		public Prop Prop;

		public int Blip;
	}

	private const float ScanRadius = 120f;

	private const float ScanEvery = 0.5f;

	private const float DropChance = 0.25f;

	private const float CivilianDropChance = 0.15f;

	private const float Lifetime = 180f;

	private const float PickupRange = 1.6f;

	private const float MarkerRange = 60f;

	private const int RollsPerPed = 2;

	private const int MaxDrops = 40;

	private const float BodyLifetime = 480f;

	private static readonly string[] Props = new string[3] { "prop_ld_wallet_01", "prop_cs_package_01", "prop_paper_bag_small" };

	private readonly Inventory inv;

	private readonly Func<Settings> settings;

	private readonly Random rnd = new Random();

	private readonly List<Drop> drops = new List<Drop>();

	private readonly Dictionary<int, float> seen = new Dictionary<int, float>();

	private readonly Dictionary<int, float> bodies = new Dictionary<int, float>();

	public Func<Ped, bool> IsEnemyFighter;

	private HashSet<int> gangModels = new HashSet<int>();

	private int gangModelsFor = -1;

	private float nextScan;

	private static readonly (string id, int w)[] CombatLoot = new(string, int)[5]
	{
		("armor_plate", 45),
		("ammo_box", 25),
		("painkillers", 15),
		("energy_drink", 10),
		("bandage", 5)
	};

	public static readonly HashSet<string> CombatIds = new HashSet<string> { "armor_plate", "ammo_box", "painkillers", "energy_drink" };

	public int DropCount => drops.Count;

	public int BodyCount => bodies.Count;

	public Drops(Inventory inv, Func<Settings> settings)
	{
		this.inv = inv;
		this.settings = settings;
	}

	public void Tick(Ped player)
	{
		if (!(player == null) && player.Exists())
		{
			if (GSSI.Ui.Ui.Time >= nextScan)
			{
				nextScan = GSSI.Ui.Ui.Time + 0.5f;
				ScanDeaths(player);
			}
			UpdateDrops(player);
		}
	}

	private void ScanDeaths(Ped player)
	{
		RefreshGangModels();
		Ped[] nearbyPeds = World.GetNearbyPeds(player.Position, 120f);
		foreach (Ped ped in nearbyPeds)
		{
			if (ped == null || !ped.Exists() || !ped.IsDead || ped.Handle == player.Handle)
			{
				continue;
			}
			if (!bodies.ContainsKey(ped.Handle))
			{
				bodies[ped.Handle] = GSSI.Ui.Ui.Time;
			}
			if (seen.ContainsKey(ped.Handle) || !ped.IsHuman)
			{
				continue;
			}
			seen[ped.Handle] = GSSI.Ui.Ui.Time;
			bool flag = gangModels.Contains(ped.Model.Hash);
			int num = ((!flag) ? 1 : 2);
			double num2 = (flag ? 0.25f : 0.15f);
			for (int j = 0; j < num; j++)
			{
				if (rnd.NextDouble() < num2)
				{
					SpawnDrop(RollItem(flag), ped.Position);
				}
			}
			if (((IsEnemyFighter != null) ? IsEnemyFighter(ped) : flag) && rnd.Next(100) < settings().CombatDropPct)
			{
				SpawnDrop(ItemCatalog.Get(RollCombat()), ped.Position);
			}
		}
		foreach (int item in (from kv in seen
			where GSSI.Ui.Ui.Time - kv.Value > 300f
			select kv.Key).ToList())
		{
			seen.Remove(item);
		}
		SweepBodies();
	}

	private string RollCombat()
	{
		int num = rnd.Next(CombatLoot.Sum(((string id, int w) c) => c.w));
		(string, int)[] combatLoot = CombatLoot;
		for (int i = 0; i < combatLoot.Length; i++)
		{
			var (result, num2) = combatLoot[i];
			if (num < num2)
			{
				return result;
			}
			num -= num2;
		}
		return CombatLoot[0].id;
	}

	private void SweepBodies()
	{
		foreach (KeyValuePair<int, float> item in bodies.ToList())
		{
			Ped ped = Entity.FromHandle(item.Key) as Ped;
			if (ped == null || !ped.Exists() || !ped.IsDead)
			{
				bodies.Remove(item.Key);
			}
			else if (!(GSSI.Ui.Ui.Time - item.Value < 480f))
			{
				if (Function.Call<bool>(Hash.IS_ENTITY_A_MISSION_ENTITY, ped) && !Function.Call<bool>(Hash.DOES_ENTITY_BELONG_TO_THIS_SCRIPT, ped, false))
				{
					bodies.Remove(item.Key);
					continue;
				}
				Function.Call(Hash.SET_ENTITY_AS_MISSION_ENTITY, ped, false, true);
				ped.Delete();
				bodies.Remove(item.Key);
			}
		}
	}

	private void RefreshGangModels()
	{
		Settings settings = this.settings();
		int num = settings.Gangs.Sum((Gang g) => g.Skins.Count);
		if (num != gangModelsFor)
		{
			gangModelsFor = num;
			gangModels = new HashSet<int>(from m in settings.Gangs.SelectMany((Gang g) => g.Skins)
				select (int)ModelCatalog.HashOf(m));
		}
	}

	private ItemDef RollItem(bool gangMember)
	{
		int num = rnd.Next(100);
		return ItemCatalog.Roll((!gangMember) ? ((num >= 70) ? ((num >= 95) ? ItemCategory.Gang : ItemCategory.Rp) : ItemCategory.Everyday) : ((num < 55) ? ItemCategory.Gang : ((num >= 85) ? ItemCategory.Rp : ItemCategory.Everyday)), rnd);
	}

	public void SpawnDrop(ItemDef item, Vector3 near, bool exact = false)
	{
		if (item != null)
		{
			if (drops.Count >= 40)
			{
				Remove(drops[0]);
			}
			float num = (float)(rnd.NextDouble() * Math.PI * 2.0);
			float num2 = (exact ? 0f : (0.6f + (float)rnd.NextDouble() * 0.8f));
			Vector3 pos = near + new Vector3((float)Math.Cos(num) * num2, (float)Math.Sin(num) * num2, 0f);
			OutputArgument outputArgument = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, pos.X, pos.Y, pos.Z + 1.5f, outputArgument, false, false))
			{
				pos.Z = outputArgument.GetResult<float>();
			}
			Drop drop = new Drop
			{
				Item = item,
				Pos = pos,
				Expires = GSSI.Ui.Ui.Time + 180f
			};
			Function.Call(Hash.REQUEST_MODEL, PropModel(item));
			MakeProp(drop);
			Col col = ItemCatalog.Color(item.Rarity);
			drop.Blip = BlipReg.Add(Function.Call<int>(Hash.ADD_BLIP_FOR_COORD, pos.X, pos.Y, pos.Z));
			Function.Call(Hash.SET_BLIP_SCALE, drop.Blip, (item.Rarity >= Rarity.Epic) ? 0.65f : 0.5f);
			Function.Call(Hash.SET_BLIP_COLOUR, drop.Blip, (col.R << 24) | (col.G << 16) | (col.B << 8) | 0xFF);
			Function.Call(Hash.SET_BLIP_AS_SHORT_RANGE, drop.Blip, true);
			new Blip(drop.Blip).Name = Loc.T("drop.blip");
			drops.Add(drop);
		}
	}

	private static int PropModel(ItemDef item)
	{
		return Game.GenerateHash(Props[Math.Min((int)item.Category, Props.Length - 1)]);
	}

	private static void MakeProp(Drop d)
	{
		if (d.Prop != null && d.Prop.Exists())
		{
			return;
		}
		int num = PropModel(d.Item);
		if (!Function.Call<bool>(Hash.HAS_MODEL_LOADED, num))
		{
			Function.Call(Hash.REQUEST_MODEL, num);
			return;
		}
		d.Prop = Spawn.Prop(new Model(num), d.Pos, dynamic: false, placeOnGround: true);
		if (d.Prop == null || !d.Prop.Exists())
		{
			d.Prop = null;
			return;
		}
		Function.Call(Hash.SET_ENTITY_COLLISION, d.Prop, false, false);
		Function.Call(Hash.FREEZE_ENTITY_POSITION, d.Prop, true);
	}

	private void UpdateDrops(Ped player)
	{
		float num = 0.5f + 0.5f * (float)Math.Sin(GSSI.Ui.Ui.Time * 4f);
		foreach (Drop item in drops.ToList())
		{
			if (GSSI.Ui.Ui.Time >= item.Expires)
			{
				Remove(item);
				continue;
			}
			if (item.Prop == null || !item.Prop.Exists())
			{
				MakeProp(item);
			}
			float num2 = player.Position.DistanceTo(item.Pos);
			if (num2 <= 1.6f && !player.IsInVehicle() && !player.IsDead)
			{
				inv.Add(item.Item.Id);
				PickupLog.Add(item.Item);
				Stats.Add("picked", 1L);
				if (item.Item.Rarity == Rarity.Legendary)
				{
					Stats.Add("legendary", 1L);
				}
				Gfx.Sound("PICK_UP");
				Remove(item);
			}
			else if (!(num2 > 60f))
			{
				Col col = ItemCatalog.Color(item.Item.Rarity);
				bool flag = item.Item.Rarity == Rarity.Legendary;
				Function.Call(Hash.DRAW_MARKER, 0, item.Pos.X, item.Pos.Y, item.Pos.Z + 0.75f, 0f, 0f, 0f, 180f, 0f, 0f, 0.22f, 0.22f, 0.22f, (int)col.R, (int)col.G, (int)col.B, 210, true, true, 2, false, null, null, false);
				if (item.Item.Rarity >= Rarity.Rare)
				{
					Function.Call(Hash.DRAW_MARKER, 25, item.Pos.X, item.Pos.Y, item.Pos.Z + 0.03f, 0f, 0f, 0f, 0f, 0f, 0f, flag ? (1.2f + 0.3f * num) : 0.8f, flag ? (1.2f + 0.3f * num) : 0.8f, 1f, (int)col.R, (int)col.G, (int)col.B, (int)(flag ? (120f + 100f * num) : 110f), false, false, 2, false, null, null, false);
				}
			}
		}
	}

	private void Remove(Drop d)
	{
		if (d.Prop != null && d.Prop.Exists())
		{
			d.Prop.Delete();
		}
		new Blip(d.Blip).Delete();
		drops.Remove(d);
	}

	public void Clear()
	{
		foreach (Drop item in drops.ToList())
		{
			Remove(item);
		}
	}
}
