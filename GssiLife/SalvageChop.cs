using System;
using System.Globalization;
using System.Linq;
using GTA;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class SalvageChop
{
	private static readonly int[] ClassValue = { 3000, 4000, 6000, 5000, 7000, 6000, 12000, 25000, 2500, 5000, 4000, 4000, 4000, 0, 0, 0, 0, 3000, 5000, 6000, 8000, 0 };
	private static readonly string[] Wanted = { "sultan", "buffalo", "felon", "dominator", "elegy2", "banshee", "comet2", "baller", "granger", "schafter2", "oracle", "tailgater", "jackal", "f620", "zion", "sentinel", "rapidgt", "massacro" };

	internal static readonly string[] CommonModels = { "emperor", "asea", "premier", "ingot", "stanier", "washington", "tailgater", "oracle", "fugitive", "primo", "intruder", "glendale" };
	internal static int ClassPay(int cls) => cls >= 0 && cls < ClassValue.Length ? ClassValue[cls] : 3000;

	internal static string[] ChopList(PlayerState s)
	{
		long now = DateTime.UtcNow.Ticks / TimeSpan.TicksPerMinute;
		long at = s.Data.TryGetValue("chop.at", out string a) && long.TryParse(a, out long x) ? x : 0;
		if (now - at >= 48 || !s.Data.ContainsKey("chop.list"))
		{
			var r = new Random();
			s.Data["chop.list"] = string.Join(",", Wanted.OrderBy(_ => r.Next()).Take(3));
			s.Data["chop.at"] = now.ToString(CultureInfo.InvariantCulture);
		}
		return s.Data["chop.list"].Split(',');
	}

	internal static string Delivered(PlayerState s, BusinessState yard, Action save)
	{
		int lift = SalvageTow.FreeLift(s, yard);
		if (lift < 0) return "подъёмники заняты — машина оставлена у ворот";
		var r = new Random();
		string[] common = CommonModels;
		string model = r.Next(100) < 25 ? ChopList(s)[r.Next(3)] : common[r.Next(common.Length)];
		int cls = Function.Call<int>(Hash.GET_VEHICLE_CLASS_FROM_NAME, Game.GenerateHash(model));
		int pay = (cls >= 0 && cls < ClassValue.Length ? ClassValue[cls] : 3000) * (ChopList(s).Contains(model) ? 2 : 1) * (70 + r.Next(31)) / 100;
		PropertyDef d = PropertyRegistry.Find("salvage_yard");
		bool staff = d != null && d.Choice(yard, 4) == 1;
		if (!SalvageTow.StartLift(s, yard, lift, pay, staff, save)) return "не удалось поставить на подъёмник";
		SalvageLiftCars.SetModel(s, yard, lift, Game.GenerateHash(model));
		return Nice(model) + " на подъёмнике " + (lift + 1) + ", выручка после разборки $" + pay.ToString("N0");
	}

	internal static string Nice(string model) => Game.GetLocalizedString(Function.Call<string>(Hash.GET_DISPLAY_NAME_FROM_VEHICLE_MODEL, Game.GenerateHash(model)));

	private static int Value(PlayerState s, Vehicle v)
	{
		int cls = Function.Call<int>(Hash.GET_VEHICLE_CLASS, v);
		int baseV = cls >= 0 && cls < ClassValue.Length ? ClassValue[cls] : 3000;
		float hp = Math.Max(0.3f, Math.Min(1f, v.BodyHealth / 1000f));
		bool wanted = ChopList(s).Any(m => Game.GenerateHash(m) == v.Model.Hash);
		return (int)(baseV * hp * (wanted ? 2 : 1));
	}

	internal static void Tick(PlayerState s, Action save)
	{
		if (s == null || !OwnerPicks.Mech("salvage_yard", "dismantle")) return;
		Ped me = Game.Player.Character;
		if (!me.IsInVehicle() || me.CurrentVehicle.Driver != me) return;
		Vehicle v = me.CurrentVehicle;
		if (PropertyWorld.SalvageCarZone(me.Position)) return;
		if (!(v.Model.IsCar || v.Model.IsBike) || v.Speed > 3f) return;
		BusinessState yard = s.Businesses.Values.FirstOrDefault(b => b.Owned && b.Category == "salvage_yard" && GangLink.PositionOf(b.Category, b.Location, out var p) && p.DistanceTo(me.Position) < 30f);
		if (yard == null) return;
		int lift = SalvageTow.FreeLift(s, yard);
		int pay = Value(s, v);
		if (lift < 0) { GssiHint.Frame("Подъёмники заняты — дождитесь разборки"); return; }
		GssiHint.Frame("~INPUT_CONTEXT~ Сдать машину на разборку ($" + pay.ToString("N0") + ")");
		if (!Game.IsControlJustPressed(Control.Context)) return;
		PropertyDef d = PropertyRegistry.Find("salvage_yard");
		bool staff = d != null && d.Choice(yard, 4) == 1;
		if (!SalvageTow.StartLift(s, yard, lift, pay, staff, save)) return;
		SalvageLiftCars.SetModel(s, yard, lift, v.Model.Hash);
		me.Task.LeaveVehicle(v, false);
		Script.Wait(1500);
		if (v.Exists()) v.Delete();
		Notification.PostTicker("~g~Свалка:~s~ машина на подъёмнике, после разборки — $" + pay.ToString("N0") + (staff ? " (персонал разберёт быстрее)" : ""), isImportant: true);
	}
}
