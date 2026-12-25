using System;
using System.Globalization;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class NightclubManager
{
	internal const int WagePerHour = NpcDelivery.WagePerHour;

	private const int HourMs = 120000;

	private const int PromoMs = 300000;

	private static readonly Random rnd = new Random();

	internal static readonly Vector3 Spot = new Vector3(-1616.7236f, -3007.7703f, -76.2051f);

	private const float SpotHeading = 140f;

	internal static readonly Vector3 Desk = new Vector3(-1617.45f, -3008.65f, -76.2f);

	private static string K(BusinessState b, string k) => b.Id + "." + k;

	private static long L(PlayerState s, string k) => s.Data.TryGetValue(k, out var v) && long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out long r) ? r : 0L;

	private static string F(long v) => v.ToString(CultureInfo.InvariantCulture);

	internal static bool Hired(PlayerState s, BusinessState b) => L(s, K(b, "manager")) == 1;

	internal static void SetHired(PlayerState s, BusinessState b, bool on)
	{
		s.Data[K(b, "manager")] = on ? "1" : "0";
		if (!on) s.Data[K(b, "managerPromo")] = "0";
		GssiLog.Write("club manager: " + b.Id + (on ? " hired" : " fired"));
	}

	internal static int PromoLeftMs(PlayerState s, BusinessState b) => (int)L(s, K(b, "managerPromo"));

	internal static bool Tick(PlayerState s, BusinessState b, int elapsed)
	{
		if (!Hired(s, b) || elapsed <= 0) return false;
		bool changed = false;
		long worked = L(s, K(b, "managerMs")) + elapsed;
		int hours = (int)(worked / HourMs);
		if (hours > 0)
		{
			worked -= (long)hours * HourMs;
			Pay((long)WagePerHour * hours, "Менеджер клуба: зарплата " + hours + " ч");
			changed = true;
		}
		s.Data[K(b, "managerMs")] = F(worked);
		long left = L(s, K(b, "managerPromo"));
		if (left > 0)
		{
			left -= elapsed;
			if (left <= 0)
			{
				left = 0;
				bool ok = rnd.Next(100) < 90;
				if (ok)
				{
					NightclubCore.SetPopularity(s, b, 1000);
					s.Data["club.stat.promos"] = F(L(s, "club.stat.promos") + 1);
					long bonus = rnd.Next(NpcDelivery.BonusMin, NpcDelivery.BonusMax + 1);
					Pay(bonus, "Менеджер клуба: премия за рекламу");
					GssiNotify.Job("Менеджер клуба", "реклама прошла, популярность 100%"); GssiNotify.Auto("Менеджер клуба: премия $" + bonus);
				}
				else
				{
					GssiNotify.Job("Менеджер клуба", "реклама не удалась, попробует ещё");
				}
				GssiLog.Write("club manager: promo done " + b.Id + " ok=" + ok + " pop " + NightclubCore.Popularity(s, b));
				changed = true;
			}
			s.Data[K(b, "managerPromo")] = F(left);
		}
		else if (NightclubCore.Popularity(s, b) < 900)
		{
			s.Data[K(b, "managerPromo")] = F(PromoMs);
			GssiLog.Write("club manager: promo start " + b.Id + " pop " + NightclubCore.Popularity(s, b));
			GssiNotify.Job("Менеджер клуба", "начал рекламу (~5 мин)");
			changed = true;
		}
		return changed;
	}

	private static void Pay(long sum, string text)
	{
		GssiLedger.Expense("nightclub", sum, text);
	}

	private Ped ped;

	private int nextSpawn;

	internal bool IsOurs(Ped p) => p != null && p == ped;

	internal void TickOffice(PlayerState s, BusinessState b, Ped me, int interiorId)
	{
		bool want = Hired(s, b);
		if (!want)
		{
			Remove();
			return;
		}
		if (ped != null && ped.Exists() && !ped.IsDead) return;
		if (Game.GameTime < nextSpawn) return;
		nextSpawn = Game.GameTime + 2000;
		if (interiorId == 0 || !Function.Call<bool>(Hash.IS_INTERIOR_READY, interiorId) || !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me)) return;
		if (me.Position.DistanceTo(Spot) < 1.2f) return;

		Function.Call(Hash.REQUEST_COLLISION_AT_COORD, Spot.X, Spot.Y, Spot.Z);
		Vector3 at = Spot;
		using (OutputArgument o = new OutputArgument())
		{
			if (!Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, Spot.X, Spot.Y, Spot.Z + 0.5f, o, false, false)) return;
			float g = o.GetResult<float>();
			if (Spot.Z - g < -0.3f || Spot.Z - g > 2.2f) return;
			at = new Vector3(Spot.X, Spot.Y, g + 1f);
		}
		Remove();
		Model m = new Model("a_m_y_business_03");
		if (!m.IsInCdImage || !m.Request(2000)) return;
		ped = World.CreatePed(m, at, SpotHeading);
		m.MarkAsNoLongerNeeded();
		if (ped == null || !ped.Exists()) return;
		ped.IsPersistent = true;
		ped.BlockPermanentEvents = true;
		ped.CanRagdoll = false;
		Function.Call(Hash.SET_PED_KEEP_TASK, ped, true);
		Function.Call(Hash.TASK_START_SCENARIO_AT_POSITION, ped, "WORLD_HUMAN_CLIPBOARD", at.X, at.Y, at.Z, SpotHeading, -1, false, true);
		GssiLog.Write("club manager: in office at " + at);
	}

	internal void Remove()
	{
		if (ped != null && ped.Exists()) ped.Delete();
		ped = null;
	}

	private bool open;

	private int row;

	internal bool Open => open;

	internal bool TickPanel(PlayerState s, BusinessState b, Ped me, bool menuOpen, Action save)
	{
		if (!open)
		{
			if (menuOpen || me.IsInVehicle() || me.Position.DistanceTo(Desk) > 1.3f) return false;
			GssiHint.Frame("~INPUT_CONTEXT~ Управление клубом (менеджер, цена входа)");
			if (Game.IsControlJustPressed(Control.Context))
			{
				open = true;
				row = 0;
			}
			return open;
		}
		if (me.Position.DistanceTo(Desk) > 3f || me.IsDead)
		{
			open = false;
			return false;
		}
		Game.DisableControlThisFrame(Control.Phone);
		Game.DisableControlThisFrame(Control.Attack);
		Game.DisableControlThisFrame(Control.Aim);
		bool hired = Hired(s, b);
		int fl = NightclubCore.FeeLevel(s, b);
		int promo = PromoLeftMs(s, b);
		string[] items = new string[2]
		{
			hired ? ("Менеджер: работает" + (promo > 0 ? (" (реклама, " + (promo / 60000) + ":" + (promo / 1000 % 60).ToString("00") + ")") : "") + " — уволить") : "Менеджер: нанять ($" + WagePerHour + "/игр. час + премия)",
			"Цена входа: < " + (NightclubCore.Fees[fl] == 0 ? "бесплатно" : ("$" + NightclubCore.Fees[fl])) + " >"
		};
		string text = "УПРАВЛЕНИЕ КЛУБОМ~n~";
		for (int i = 0; i < items.Length; i++)
		{
			text += (i == row ? "~y~> " : "   ") + items[i] + (i == row ? "~s~" : "") + "~n~";
		}
		text += "Популярность " + (NightclubCore.Popularity(s, b) / 10) + "% · гостей в день ~" + NightclubCore.GuestsPerDay(s, b) + " · со входа $" + NightclubCore.FeeIncomePerDay(s, b).ToString("N0") + "/день~n~";
		text += "Дороже вход — клуб элитнее: популярность держится лучше, гостей меньше~n~";
		text += "Стрелки — выбор/цена, Enter — да, Backspace — выйти";
		GssiHint.Menu(text);
		if (Game.IsControlJustPressed(Control.FrontendUp) || Game.IsControlJustPressed(Control.FrontendDown))
		{
			row = 1 - row;
		}
		else if (Game.IsControlJustPressed(Control.FrontendCancel) || Game.IsControlJustPressed(Control.FrontendPause))
		{
			open = false;
		}
		else if (row == 1 && (Game.IsControlJustPressed(Control.FrontendLeft) || Game.IsControlJustPressed(Control.FrontendRight) || Game.IsControlJustPressed(Control.FrontendAccept)))
		{
			int step = Game.IsControlJustPressed(Control.FrontendLeft) ? -1 : 1;
			int n = NightclubCore.Fees.Length;
			NightclubCore.SetFeeLevel(s, b, (fl + step + n) % n);
			GssiLog.Write("club fee: " + b.Id + " -> $" + NightclubCore.Fees[NightclubCore.FeeLevel(s, b)]);
			try { save?.Invoke(); } catch { }
		}
		else if (row == 0 && Game.IsControlJustPressed(Control.FrontendAccept))
		{
			SetHired(s, b, !hired);
			Notification.PostTicker(hired ? "~y~Менеджер клуба уволен." : "~g~Менеджер клуба нанят~s~: держит популярность выше 90%. Зарплата $" + WagePerHour + "/игровой час + премия за рекламу.", isImportant: true);
			try { save?.Invoke(); } catch { }
		}
		return true;
	}

	internal void Close()
	{
		open = false;
	}
}
