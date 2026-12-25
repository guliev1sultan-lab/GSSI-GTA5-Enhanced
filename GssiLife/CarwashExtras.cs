using System;
using System.Linq;
using GTA;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class CarwashExtras
{
	private static int nextUse;

	internal static float IncomeMul(BusinessState b) => SimpleBiz.Is("carwash") ? 1f : OwnerPicks.Mech("carwash", "supply") && b.Supplies <= 0 ? 0.5f : 1f;

	internal static void Tick(PlayerState s, Action save)
	{
		if (s == null || SimpleBiz.Is("carwash")) return;
		BusinessState wash = s.Businesses.Values.FirstOrDefault(b => b.Owned && b.Category == "carwash");
		if (wash == null) return;
		if (Game.GameTime >= nextUse)
		{
			nextUse = Game.GameTime + 300000;
			if (OwnerPicks.Mech("carwash", "supply") && wash.Supplies > 0)
			{
				wash.Supplies--;
				if (wash.Supplies == 10) Notification.PostTicker("~y~Автомойка:~s~ моющие средства заканчиваются — закупите (F3 → Бизнесы).", isImportant: true);
			}
		}
		if (!OwnerPicks.Mech("carwash", "wash")) return;
		Ped me = Game.Player.Character;
		if (!me.IsInVehicle() || me.CurrentVehicle.Driver != me || me.CurrentVehicle.Speed > 2f) return;
		if (!GangLink.PositionOf("carwash", wash.Location, out var pos) || pos.DistanceTo(me.Position) > 25f) return;
		Vehicle v = me.CurrentVehicle;
		GssiHint.Frame("~INPUT_CONTEXT~ Помыть машину (своя мойка — бесплатно)");
		if (!Game.IsControlJustPressed(Control.Context)) return;
		Function.Call(Hash.DO_SCREEN_FADE_OUT, 500);
		Script.Wait(600);
		v.DirtLevel = 0f;
		Function.Call(Hash.REMOVE_DECALS_FROM_VEHICLE, v);
		Script.Wait(1500);
		Function.Call(Hash.DO_SCREEN_FADE_IN, 500);
		Notification.PostTicker("~g~Машина чистая.~s~", isImportant: true);
	}

	internal static string BuySupplies(BusinessState b)
	{
		if (b.Supplies >= 100) return "Склад полон";
		if (!BusinessBank.Need("carwash", 5000)) return "Нужно $5 000";
		GssiLedger.Expense("carwash", 5000, "Моющие средства");
		b.Supplies = Math.Min(100, b.Supplies + 50);
		return "Моющие средства: " + b.Supplies + "/100";
	}
}
