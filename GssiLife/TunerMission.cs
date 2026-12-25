using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class TunerMission
{
	internal static readonly string[] PrepFile = new string[16]
	{
		"Elevator_Pass", "Key_Codes", "Scope_Transporter", "Virus", "Thermal_Charges", "Signal_Jammers", "Container_Manifest", "Train_Schedule", "Inside_Man", "Stunt_Ramp",
		"Sewer_Schematics", "IAA_Pass", "Meth_Labs", "Meth_Tanker", "Locate_Bunker", "Warehouse_Defences"
	};

	private static readonly bool[] Bring = new bool[16]
	{
		true, false, false, true, true, false, true, true, false, true,
		false, true, false, true, false, true
	};

	private static readonly string[] Objective = new string[16]
	{
		"TR_HT_EP_LT", "TR_HT_VKC3", "TR_HT_PLNTTRKR", "TR_HT_INTVIR", "TR_HT_INTAG", "TR_HT_PLCSIGJAM", "TR_HT_MTTAR", "TR_HT_INTTS", "TR_HT_IM1", "TR_HT_LEAVERAMP",
		"TR_HT_SCPENT", "TR_HT_IAA2", "TR_HT_DOC", "TR_HT_MTCAB", "TR_HT_LB_CB", "TR_HT_OPNTRNK"
	};

	private readonly McMissionKit kit = new McMissionKit();

	private readonly List<Blip> blips = new List<Blip>();

	private readonly List<Vector3> points = new List<Vector3>();

	private readonly List<bool> used = new List<bool>();

	private Vehicle target;

	private Vector3 area;

	private Vector3 shop;

	private bool spawned;

	private bool finale;

	private bool bring;

	private int stage;

	private int prep;

	private int contract;

	private int wanted;

	private object data;

	internal string FailText;

	private static readonly Dictionary<int, string> OpeningCall = new Dictionary<int, string>
	{
		{ 6, "TNRP_UV_1A" },
		{ 7, "TNRP_UV_1B" },
		{ 8, "TNRP_CS_1B" },
		{ 9, "TNRP_CS_1B" },
		{ 10, "TNRP_CC_1A" },
		{ 11, "TNRP_CC_1B" },
		{ 13, "TNRP_FT_1B" },
		{ 14, "TNRP_FS_1A" },
		{ 15, "TNRP_FS_1B" },
		{ 20, "TNRP_BI_1A" },
		{ 21, "TNRP_BI_1B" },
		{ 22, "TNRP_BS_1A" },
		{ 23, "TNRP_BS_1B" },
		{ 25, "TNRP_II_1B" },
		{ 29, "TNRP_ML_1B" },
		{ 30, "TNRP_MT_1A" },
		{ 31, "TNRP_MT_1B" },
		{ 36, "TNRP_KW_1A" },
		{ 37, "TNRP_KW_1B" }
	};

	internal bool ManagesVehicle(Vehicle v)
	{
		return v != null && (v == target || kit.Vehicles.Contains(v));
	}

	private static string L(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private static object Load(string file)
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
			GssiLog.Write("tuner data " + file + ": " + ex.Message);
			return null;
		}
	}

	internal static object LoadPrep(int k, Random r)
	{
		string name;
		return LoadPrep(k, r, out name);
	}

	internal static object LoadPrep(int k, Random r, out string name)
	{
		List<object> list = new List<object>();
		List<string> list2 = new List<string>();
		for (int i = 1; i <= 4; i++)
		{
			string text = "Tuner_Prep_" + PrepFile[k] + "_" + i;
			object obj = Load(text);
			if (obj != null)
			{
				list.Add(obj);
				list2.Add(text);
			}
		}
		name = null;
		if (list.Count == 0)
		{
			return null;
		}
		int index = r.Next(list.Count);
		name = list2[index];
		return list[index];
	}

	private static Vector3 V(object o)
	{
		return (o is List<object> { Count: >=3 } list) ? new Vector3((float)(double)list[0], (float)(double)list[1], (float)(double)list[2]) : Vector3.Zero;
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

	internal bool Setup(int c, int k, Vector3 shopDoor, int seed)
	{
		contract = c;
		prep = k;
		finale = k < 0;
		shop = shopDoor;
		Random r = new Random(seed);
		if (!finale)
		{
			data = LoadPrep(k, r, out var name);
			if (data == null)
			{
				FailText = "данные подготовки ещё не прочитаны из игры: зайдите в игру, мод прочитает их сам";
				return false;
			}
			bring = Bring[k];
			if (OpeningCall.TryGetValue(Array.IndexOf(UgcDump.Files, name), out var value))
			{
				McCalls.QueueCall("TUN_SESSANTA", "TNRPAUD", 2, value, 1500);
			}
		}
		else
		{
			data = LoadPrep(c * 2 + 1, r) ?? LoadPrep(c * 2, r);
			if (data == null)
			{
				FailText = "данные контракта ещё не прочитаны из игры";
				return false;
			}
			bring = true;
		}
		object obj = MiniJson.Get(data, "mission");
		List<object> list = MiniJson.List(obj, "me", "ents", "pos");
		for (int i = 0; i < list.Count && i < Num(obj, "me"); i++)
		{
			Vector3 vector = V(list[i]);
			if (!(vector == Vector3.Zero))
			{
				points.Add(vector);
				used.Add(item: false);
			}
		}
		List<object> list2 = MiniJson.List(obj, "gt", "loc", "pos");
		area = ((list2.Count > 0 && Num(obj, "gt") > 0) ? V(list2[0]) : Vector3.Zero);
		if (area == Vector3.Zero && points.Count > 0)
		{
			area = points[0];
		}
		object obj2 = MiniJson.Get(obj, "want", "wnum");
		wanted = ((obj2 is double) ? ((int)(double)obj2) : 0);
		List<object> list3 = MiniJson.List(obj, "vh", "veh", "pos");
		if (area == Vector3.Zero && list3.Count > 0)
		{
			area = V(list3[0]);
		}
		List<object> list4 = MiniJson.List(obj, "pd", "pds", "pos");
		if (area == Vector3.Zero && list4.Count > 0)
		{
			area = V(list4[0]);
		}
		if (area == Vector3.Zero)
		{
			FailText = "в данных нет мест";
			return false;
		}
		Goal(area, finale ? L("TUNPLAN_FINN" + c, "Финал") : L("TUNPLAN_PNAM" + k, "Подготовка"));
		GssiLog.Write(string.Concat("tuner ", finale ? ("finale " + c) : ("prep " + k), " area ", area, " points ", points.Count));
		return true;
	}

	private void Goal(Vector3 at, string name)
	{
		foreach (Blip blip2 in blips)
		{
			if (blip2 != null && blip2.Exists())
			{
				blip2.Delete();
			}
		}
		blips.Clear();
		Blip blip = BlipReg.Make(at);
		blip.Color = BlipColor.Yellow;
		blip.ShowRoute = true;
		blip.Name = name;
		blips.Add(blip);
	}

	private void Spawn()
	{
		spawned = true;
		object obj = MiniJson.Get(data, "mission");
		List<object> list = MiniJson.List(obj, "vh", "veh", "mn");
		List<object> list2 = MiniJson.List(obj, "vh", "veh", "pos");
		List<object> l = MiniJson.List(obj, "vh", "veh", "head");
		List<Vehicle> list3 = new List<Vehicle>();
		for (int i = 0; i < list.Count && i < Num(obj, "vh"); i++)
		{
			Vector3 vector = V((list2.Count > i) ? list2[i] : null);
			if (vector == Vector3.Zero)
			{
				list3.Add(null);
				continue;
			}
			Model model = new Model(I(list, i, 0));
			Vehicle vehicle = ((model.IsInCdImage && model.Request(4000)) ? World.CreateVehicle(model, vector, F(l, i)) : null);
			MissionCar.Mark(vehicle);
			model.MarkAsNoLongerNeeded();
			if (vehicle != null)
			{
				vehicle.IsPersistent = true;
				kit.Vehicles.Add(vehicle);
			}
			list3.Add(vehicle);
		}
		if (points.Count == 0 && list3.Count > 0 && list3[0] != null)
		{
			target = list3[0];
			kit.Vehicles.Remove(target);
			Blip blip = target.AddBlip();
			blip.Color = BlipColor.Blue;
			blips.Add(blip);
		}
		List<object> list4 = MiniJson.List(obj, "pd", "pds", "mn");
		List<object> list5 = MiniJson.List(obj, "pd", "pds", "pos");
		List<object> l2 = MiniJson.List(obj, "pd", "pds", "head");
		List<object> l3 = MiniJson.List(obj, "pd", "pds", "wpn");
		List<object> l4 = MiniJson.List(obj, "pd", "pds", "veh");
		for (int i = 0; i < list4.Count && i < Num(obj, "pd"); i++)
		{
			Model model = new Model(I(list4, i, 0));
			if (model.IsInCdImage && model.Request(3000))
			{
				int num = I(l4, i, -1);
				Vehicle vehicle2 = ((num >= 0 && num < list3.Count) ? list3[num] : null);
				Ped ped = ((vehicle2 != null && vehicle2.Exists()) ? vehicle2.CreatePedOnSeat(vehicle2.IsSeatFree(VehicleSeat.Driver) ? VehicleSeat.Driver : VehicleSeat.Any, model) : World.CreatePed(model, V((list5.Count > i) ? list5[i] : null), F(l2, i)));
				model.MarkAsNoLongerNeeded();
				if (!(ped == null))
				{
					int num2 = I(l3, i, 0);
					kit.Arm(ped, (num2 != 0 && num2 != Game.GenerateHash("WEAPON_UNARMED")) ? ((WeaponHash)num2) : WeaponHash.Pistol, blip: true);
					ped.Task.ClearAll();
					Function.Call(Hash.TASK_GUARD_CURRENT_POSITION, ped.Handle, 10f, 10f, true);
				}
			}
		}
		List<object> list6 = MiniJson.List(obj, "pp", "prps", "mn");
		List<object> list7 = MiniJson.List(obj, "pp", "prps", "pos");
		for (int i = 0; i < list6.Count && i < Num(obj, "pp"); i++)
		{
			Model model = new Model(I(list6, i, 0));
			if (model.IsInCdImage && model.Request(2000))
			{
				Vector3 vector = V((list7.Count > i) ? list7[i] : null);
				Prop prop = World.CreateProp(model, vector, dynamic: false, placeOnGround: false);
				model.MarkAsNoLongerNeeded();
				if (!(prop == null))
				{
					prop.PositionNoOffset = vector;
					List<object> list8 = MiniJson.List(obj, "pp", "prps", "rot");
					Vector3 vector2 = V((list8.Count > i) ? list8[i] : null);
					Function.Call(Hash.SET_ENTITY_ROTATION, prop.Handle, vector2.X, vector2.Y, vector2.Z, 2, true);
					prop.IsPositionFrozen = true;
					kit.Props.Add(prop);
				}
			}
		}
		for (int i = 0; i < points.Count; i++)
		{
			Blip blip = BlipReg.Make(points[i]);
			blip.Color = BlipColor.Green;
			blip.Scale = 0.8f;
			blips.Add(blip);
		}
	}

	internal int Tick(Ped me)
	{
		if (me.IsDead)
		{
			FailText = "вы погибли";
			return -1;
		}
		if (!spawned && (me.Position.DistanceTo(area) < 250f || (points.Count > 0 && me.Position.DistanceTo(points[0]) < 150f)))
		{
			Spawn();
		}
		if (!spawned)
		{
			Screen.ShowSubtitle(L(finale ? ("TUNPLAN_FIND" + contract) : ("TUNPLAN_PDES" + prep), "Езжайте на место."), 1100);
			return 0;
		}
		if (stage == 0)
		{
			int num = 0;
			for (int i = 0; i < points.Count; i++)
			{
				if (used[i])
				{
					continue;
				}
				num++;
				if (me.Position.DistanceTo(points[i]) > 2.5f)
				{
					continue;
				}
				GssiHint.Frame(L(finale ? "TR_HT_DOC" : Objective[prep], "~INPUT_CONTEXT~ Взять"));
				if (Game.IsControlJustPressed(Control.Context))
				{
					used[i] = true;
					num--;
					if (i + 1 < blips.Count && blips[i + 1].Exists())
					{
						blips[i + 1].Delete();
					}
				}
			}
			if (points.Count > 0 && num > 0)
			{
				Screen.ShowSubtitle(L(finale ? ("TUNPLAN_FIND" + contract) : ("TUNPLAN_PDES" + prep), "Выполните задачу.") + " " + (points.Count - num) + "/" + points.Count, 1100);
				return 0;
			}
			if (points.Count == 0 && target != null)
			{
				if (!target.Exists() || target.IsDead)
				{
					FailText = "транспорт уничтожен";
					return -1;
				}
				if (!me.IsInVehicle(target))
				{
					Screen.ShowSubtitle(L("TUNPLAN_PDES" + Math.Max(0, prep), "Угоните транспорт."), 1100);
					return 0;
				}
			}
			if (!bring)
			{
				return 1;
			}
			stage = 1;
			Goal(shop, L("AUT_SHP_EXT_T", "Автомастерская"));
			Game.Player.WantedLevel = Math.Max(Game.Player.WantedLevel, finale ? Math.Max(3, wanted) : wanted);
		}
		Screen.ShowSubtitle(L("TR_GOTO_THE", "Вернитесь в автомастерскую.").Replace("~a~", L("AUT_SHP_EXT_T", "Auto Shop")), 1100);
		Vector3 vector = ((target != null && target.Exists() && me.IsInVehicle(target)) ? target.Position : me.Position);
		if (vector.DistanceTo(shop) < 60f)
		{
			World.DrawMarker(MarkerType.Cylinder, shop - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(5f, 5f, 1.5f), Color.FromArgb(120, 240, 200, 60));
		}
		if (vector.DistanceTo(shop) > 8f)
		{
			return 0;
		}
		if (Game.Player.WantedLevel > 0)
		{
			GssiHint.Frame("Сначала оторвитесь от полиции.");
			return 0;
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
		if (target != null && target.Exists())
		{
			if (target.AttachedBlip != null)
			{
				target.AttachedBlip.Delete();
			}
			target.MarkAsNoLongerNeeded();
		}
		kit.Clear(deleteVehicles: true);
	}
}
