using System;
using System.Collections.Generic;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class FmContentRun
{
	private sealed class Item
	{
		internal Vector3 Pos;

		internal float Head;

		internal int Model;

		internal int Weapon;

		internal int Veh;

		internal bool Done;

		internal bool Skip;

		internal bool Tried;

		internal Entity E;

		internal Blip B;
	}

	private readonly McMissionKit kit = new McMissionKit();

	private readonly List<Item> peds = new List<Item>();

	private readonly List<Item> cars = new List<Item>();

	private readonly List<Item> props = new List<Item>();

	private readonly List<Item> ents = new List<Item>();

	private readonly List<int> targets = new List<int>();

	private readonly List<Blip> blips = new List<Blip>();

	private Vehicle steal;

	private Vector3 area;

	private int wanted;

	private bool wantedSet;

	private string hint;

	private string pickText;

	internal string FailText;

	internal string Name;

	internal Vehicle Stolen => steal;

	internal static object Load(string file)
	{
		string path = Path.Combine(UgcDump.Dir, file + ".json");
		if (!File.Exists(path))
		{
			return null;
		}
		try
		{
			return MiniJson.Parse(File.ReadAllText(path));
		}
		catch (Exception ex)
		{
			GssiLog.Write("fm data " + file + ": " + ex.Message);
			return null;
		}
	}

	internal static bool Has(string file)
	{
		return File.Exists(Path.Combine(UgcDump.Dir, file + ".json"));
	}

	private static Vector3 V(object o)
	{
		return (o is List<object> { Count: >=3 } list && list[0] is double) ? new Vector3((float)(double)list[0], (float)(double)list[1], (float)(double)list[2]) : Vector3.Zero;
	}

	private static int Num(object m, string section)
	{
		object obj = MiniJson.Get(m, section, "num");
		return (obj is double) ? ((int)(double)obj) : 0;
	}

	private static int I(List<object> l, int i, int d)
	{
		return (int)((i < l.Count && l[i] is double) ? ((long)(double)l[i]) : d);
	}

	private static float F(List<object> l, int i)
	{
		return (i < l.Count && l[i] is double) ? ((float)(double)l[i]) : 0f;
	}

	internal bool ManagesVehicle(Vehicle v)
	{
		if (v == null)
		{
			return false;
		}
		if (v == steal)
		{
			return true;
		}
		foreach (Item car in cars)
		{
			if (car.E != null && car.E == v)
			{
				return true;
			}
		}
		return false;
	}

	private static void Read(object m, string sec, string arr, List<Item> into, bool weapons)
	{
		List<object> list = MiniJson.List(m, sec, arr, "mn");
		List<object> list2 = MiniJson.List(m, sec, arr, "pos");
		List<object> l = MiniJson.List(m, sec, arr, "head");
		List<object> l2 = MiniJson.List(m, sec, arr, "wpn");
		List<object> l3 = MiniJson.List(m, sec, arr, "veh");
		int num = Math.Min(list.Count, Num(m, sec));
		for (int i = 0; i < num; i++)
		{
			Vector3 vector = V((i < list2.Count) ? list2[i] : null);
			Item item = new Item();
			item.Pos = vector;
			item.Head = F(l, i);
			item.Model = I(list, i, 0);
			item.Weapon = (weapons ? I(l2, i, 0) : 0);
			item.Veh = (weapons ? I(l3, i, -1) : (-1));
			Item item2 = item;
			if (vector == Vector3.Zero || vector.Z < -30f || item2.Model == 0)
			{
				item2.Skip = (item2.Done = true);
			}
			into.Add(item2);
		}
	}

	internal bool Setup(object data, string name, string hintText, string pick)
	{
		Name = name;
		hint = hintText;
		pickText = pick;
		object obj = MiniJson.Get(data, "mission");
		if (obj == null)
		{
			FailText = "в данных нет миссии";
			return false;
		}
		Read(obj, "pd", "pds", peds, weapons: true);
		Read(obj, "vh", "veh", cars, weapons: false);
		Read(obj, "pp", "prps", props, weapons: false);
		Read(obj, "me", "ents", ents, weapons: false);
		object obj2 = MiniJson.Get(obj, "want", "wnum");
		wanted = ((obj2 is double) ? ((int)(double)obj2) : 0);
		List<object> list = MiniJson.List(obj, "tags", "tag", "id");
		List<object> list2 = MiniJson.List(obj, "tags", "tag", "name");
		List<object> l = MiniJson.List(obj, "tags", "tag", "typ");
		int num = Num(obj, "tags");
		for (int i = 0; i < num && i < list.Count; i++)
		{
			string text = ((i < list2.Count) ? ((list2[i] as string) ?? "") : "");
			int num2 = I(list, i, -1);
			if (I(l, i, -1) == 0 && num2 >= 0 && num2 < peds.Count && !peds[num2].Done && (text.StartsWith("Dealer") || text.StartsWith("Target")))
			{
				targets.Add(num2);
			}
		}
		int num3 = 0;
		foreach (Item ent in ents)
		{
			if (!ent.Done)
			{
				num3++;
			}
		}
		List<object> list3 = MiniJson.List(obj, "gt", "loc", "pos");
		Vector3 vector = Vector3.Zero;
		foreach (Item ent2 in ents)
		{
			if (!ent2.Done)
			{
				vector = ent2.Pos;
				break;
			}
		}
		if (vector == Vector3.Zero && targets.Count > 0)
		{
			vector = peds[targets[0]].Pos;
		}
		if (vector == Vector3.Zero)
		{
			foreach (Item car in cars)
			{
				if (!car.Done)
				{
					vector = car.Pos;
					break;
				}
			}
		}
		area = vector;
		if (area == Vector3.Zero)
		{
			FailText = "в данных нет мест";
			return false;
		}
		Mark();
		GssiLog.Write("fm run " + name + ": peds " + peds.Count + " cars " + cars.Count + " props " + props.Count + " ents " + num3 + " targets " + targets.Count + " gt " + Math.Min(list3.Count, Num(obj, "gt")) + " want " + wanted);
		return true;
	}

	private void Mark()
	{
		foreach (Blip blip in blips)
		{
			if (blip != null && blip.Exists())
			{
				blip.Delete();
			}
		}
		blips.Clear();
		bool flag = false;
		foreach (Item ent in ents)
		{
			if (!ent.Done)
			{
				Blip current = BlipReg.Make(ent.Pos);
				current.Color = BlipColor.Green;
				current.Name = Name;
				if (!flag)
				{
					current.ShowRoute = true;
				}
				flag = true;
				ent.B = current;
				blips.Add(current);
			}
		}
		foreach (int target in targets)
		{
			Item item = peds[target];
			if (!item.Done)
			{
				Blip current = BlipReg.Make(item.Pos);
				current.Color = BlipColor.Red;
				current.Name = "Цель";
				if (!flag)
				{
					current.ShowRoute = true;
				}
				flag = true;
				item.B = current;
				blips.Add(current);
			}
		}
		if (!flag)
		{
			Blip current = BlipReg.Make(area);
			current.Color = BlipColor.Blue;
			current.ShowRoute = true;
			current.Name = Name;
			blips.Add(current);
		}
	}

	private static Model Req(int hash, int ms)
	{
		Model model = new Model(hash);
		return (model.IsInCdImage && model.Request(ms)) ? model : ((Model)null);
	}

	private void Stream(Vector3 me)
	{
		for (int i = 0; i < cars.Count; i++)
		{
			Item item = cars[i];
			if (item.E != null || item.Done || me.DistanceTo(item.Pos) > 220f)
			{
				continue;
			}
			Model model = Req(item.Model, 4000);
			if (model == null)
			{
				item.Done = true;
				continue;
			}
			Vehicle vehicle = World.CreateVehicle(model, item.Pos, item.Head);
			MissionCar.Mark(vehicle);
			model.MarkAsNoLongerNeeded();
			if (vehicle == null)
			{
				item.Done = true;
				continue;
			}
			vehicle.IsPersistent = true;
			item.E = vehicle;
			if (i == 0 && ents.TrueForAll((Item e) => e.Done) && targets.Count == 0)
			{
				steal = vehicle;
				foreach (Blip blip2 in blips)
				{
					if (blip2 != null && blip2.Exists())
					{
						blip2.Delete();
					}
				}
				blips.Clear();
				Blip blip = vehicle.AddBlip();
				blip.Color = BlipColor.Blue;
				blip.Name = Name;
				blips.Add(blip);
			}
			else
			{
				kit.Vehicles.Add(vehicle);
			}
		}
		for (int i = 0; i < peds.Count; i++)
		{
			Item item2 = peds[i];
			if (item2.E != null || item2.Done)
			{
				continue;
			}
			Vehicle vehicle2 = ((item2.Veh >= 0 && item2.Veh < cars.Count) ? (cars[item2.Veh].E as Vehicle) : null);
			if ((vehicle2 == null && me.DistanceTo(item2.Pos) > 200f) || (item2.Veh >= 0 && item2.Veh < cars.Count && vehicle2 == null && !cars[item2.Veh].Done))
			{
				continue;
			}
			Model model = Req(item2.Model, 3000);
			if (model == null)
			{
				item2.Done = true;
				continue;
			}
			Ped ped = ((vehicle2 != null && vehicle2.Exists() && vehicle2 != steal) ? vehicle2.CreatePedOnSeat(vehicle2.IsSeatFree(VehicleSeat.Driver) ? VehicleSeat.Driver : VehicleSeat.Any, model) : World.CreatePed(model, item2.Pos, item2.Head));
			model.MarkAsNoLongerNeeded();
			if (ped == null)
			{
				item2.Done = true;
				continue;
			}
			item2.E = ped;
			int weapon = item2.Weapon;
			kit.Arm(ped, (weapon != 0 && weapon != Game.GenerateHash("WEAPON_UNARMED")) ? ((WeaponHash)weapon) : WeaponHash.Pistol, blip: true);
			ped.Task.ClearAll();
			if (vehicle2 == null)
			{
				Function.Call(Hash.TASK_GUARD_CURRENT_POSITION, ped.Handle, 10f, 10f, true);
			}
			if (item2.B != null && item2.B.Exists())
			{
				item2.B.Delete();
				item2.B = null;
				Blip current = ped.AttachedBlip;
				if (current != null)
				{
					current.Scale = 1f;
					current.Name = "Цель";
				}
			}
		}
		foreach (Item prop in props)
		{
			Place(prop, me, ent: false);
		}
		foreach (Item ent in ents)
		{
			Place(ent, me, ent: true);
		}
	}

	private void Place(Item o, Vector3 me, bool ent)
	{
		if (o.Tried || o.Done || me.DistanceTo(o.Pos) > 220f)
		{
			return;
		}
		o.Tried = true;
		Model model = Req(o.Model, 2000);
		if (model == null)
		{
			return;
		}
		if (model.IsVehicle || model.IsPed)
		{
			model.MarkAsNoLongerNeeded();
			return;
		}
		Prop prop = World.CreateProp(model, o.Pos, dynamic: false, placeOnGround: false);
		model.MarkAsNoLongerNeeded();
		if (!(prop == null))
		{
			prop.PositionNoOffset = o.Pos;
			prop.Heading = o.Head;
			prop.IsPositionFrozen = true;
			o.E = prop;
			kit.Props.Add(prop);
		}
	}

	internal int Tick(Ped me)
	{
		if (me.IsDead)
		{
			FailText = "вы погибли";
			return -1;
		}
		Stream(me.Position);
		int num = 0;
		int num2 = 0;
		foreach (Item ent in ents)
		{
			if (ent.Skip)
			{
				continue;
			}
			num2++;
			if (ent.Done)
			{
				continue;
			}
			num++;
			if (me.IsInVehicle() || me.Position.DistanceTo(ent.Pos) > 2.6f)
			{
				continue;
			}
			GssiHint.Frame(pickText);
			if (Game.IsControlJustPressed(Control.Context))
			{
				ent.Done = true;
				num--;
				if (ent.E != null && ent.E.Exists())
				{
					ent.E.Delete();
				}
				if (ent.B != null && ent.B.Exists())
				{
					ent.B.Delete();
				}
				if (!wantedSet && wanted > 0)
				{
					wantedSet = true;
					Game.Player.WantedLevel = Math.Max(Game.Player.WantedLevel, wanted);
				}
			}
		}
		if (num > 0)
		{
			Screen.ShowSubtitle(hint + " " + (num2 - num) + "/" + num2, 1100);
			return 0;
		}
		if (targets.Count > 0)
		{
			int num3 = 0;
			foreach (int target in targets)
			{
				Item item = peds[target];
				Ped ped = item.E as Ped;
				if (ped == null)
				{
					if (!item.Done)
					{
						num3++;
					}
				}
				else if (!ped.Exists() || ped.IsDead)
				{
					if (item.B != null && item.B.Exists())
					{
						item.B.Delete();
					}
				}
				else
				{
					num3++;
				}
			}
			if (num3 > 0)
			{
				Screen.ShowSubtitle(hint + " " + (targets.Count - num3) + "/" + targets.Count, 1100);
				return 0;
			}
			if (!wantedSet && wanted > 0)
			{
				wantedSet = true;
				Game.Player.WantedLevel = Math.Max(Game.Player.WantedLevel, wanted);
			}
			return 1;
		}
		if (num2 > 0)
		{
			return 1;
		}
		if (steal == null)
		{
			Screen.ShowSubtitle(hint, 1100);
			return 0;
		}
		if (!steal.Exists() || steal.IsDead)
		{
			FailText = "транспорт уничтожен";
			return -1;
		}
		if (!me.IsInVehicle(steal))
		{
			Screen.ShowSubtitle(hint, 1100);
			return 0;
		}
		if (!wantedSet && wanted > 0)
		{
			wantedSet = true;
			Game.Player.WantedLevel = Math.Max(Game.Player.WantedLevel, wanted);
		}
		return 1;
	}

	internal void Cleanup()
	{
		foreach (Blip blip in blips)
		{
			if (blip != null && blip.Exists())
			{
				blip.Delete();
			}
		}
		blips.Clear();
		if (steal != null && steal.Exists())
		{
			if (steal.AttachedBlip != null)
			{
				steal.AttachedBlip.Delete();
			}
			steal.MarkAsNoLongerNeeded();
		}
		foreach (Item ped2 in peds)
		{
			Ped ped = ped2.E as Ped;
			if (ped != null && ped.Exists())
			{
				ped.MarkAsNoLongerNeeded();
			}
		}
		kit.Clear(deleteVehicles: true);
		peds.Clear();
		cars.Clear();
		props.Clear();
		ents.Clear();
		targets.Clear();
		steal = null;
	}
}
