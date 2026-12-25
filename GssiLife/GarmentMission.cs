using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class GarmentMission
{
	internal enum K { Go, Fight, Take, Car, Hack, Kill, Air, Follow, Scan, Bring }

	internal sealed class Step
	{
		public K Kind;
		public Vector3 P;
		public string T;
		public string M;
		public int N = 1;
		public float R;
	}

	private static Step S(K k, Vector3 p, string t, string m = null, int n = 1, float r = 0f) => new Step { Kind = k, P = p, T = t, M = m, N = n, R = r };

	internal static readonly Vector3 Factory = new Vector3(718.12f, -975.91f, 23.91f);
	private static readonly Vector3 FactoryLot = new Vector3(707.5f, -985.5f, 24.1f);
	private static readonly Vector3 Tower = new Vector3(-1275.82f, -2453.88f, 72.049f);
	private static readonly Vector3 LsiaStash = new Vector3(-1271f, -3380f, 13.94f);
	private static readonly Vector3[] Buyers =
	{
		new Vector3(1700.1f, 3290.5f, 41.1f),
		new Vector3(-170.3f, 6385.8f, 31.5f),
		new Vector3(-3150f, 1090f, 20.7f)
	};

	private static readonly Random rnd = new Random();

	internal static Vector3 FirstPoint(int f, int op)
	{
		Step[] st = Build(f, op, 0, out _);
		foreach (Step x in st) if (x.P != Vector3.Zero) return x.P;
		return Factory;
	}

	internal static Step[] Build(int f, int op, int v, out string variantName)
	{
		variantName = "";
		Vector3 buyer = Buyers[v % Buyers.Length];
		switch (f * 4 + op)
		{

			case 0:
			{

				Vector3[] h = { new Vector3(-1082.96f, -1254.86f, 5.42f), new Vector3(900.03f, -1029.76f, 33.97f), new Vector3(247.74f, -1950.66f, 22.08f) };
				Vector3 p = h[v % 3];
				return new[]
				{
					S(K.Go, p, "Езжайте к ~y~укрытию~s~.", r: 40f),
					S(K.Fight, p, "Разберитесь с ~r~охраной укрытия~s~.", "g_m_y_mexgoon_02", 4),
					S(K.Take, p, "Украдите ~g~устройство взлома~s~.", "prop_ld_case_01"),
					S(K.Go, new Vector3(-1260f, -2470f, 13.95f), "Езжайте в ~y~LSIA~s~, к диспетчерской вышке.", r: 40f),
					S(K.Hack, Tower, "Поднимитесь по лестнице на ~y~вышку~s~ и ~g~установите устройство~s~.")
				};
			}
			case 1:
			{

				Vector3[] d = { new Vector3(1015.68f, -3341.76f, 5.1f), new Vector3(142.73f, -2383.97f, 5.0f), new Vector3(-456.29f, -2751.0f, 5.0f) };
				Vector3 p = d[v % 3];
				return new[]
				{
					S(K.Go, p, "Обыщите ~y~доки~s~: найдите буксир спасателей.", r: 50f),
					S(K.Fight, p, "Разберитесь с ~r~командой буксира~s~.", "s_m_y_dockwork_01", 4),
					S(K.Take, p, "Откройте ящик и украдите ~g~сонар~s~.", "prop_ld_case_01"),
					S(K.Bring, Factory, "Доставьте сонар на ~y~швейную фабрику~s~.")
				};
			}
			case 2:
			{

				Vector3[] b = { new Vector3(-3627.573f, 627.837f, 1.15f), new Vector3(3320.343f, -477.831f, 1.68f), new Vector3(1981.084f, -2935.621f, 1.5f) };
				Vector3 p = b[v % 3];
				return new[]
				{
					S(K.Go, p, "Доберитесь до ~y~баржи Merryweather~s~ (лодка или вертолёт).", r: 120f),
					S(K.Car, p + new Vector3(0f, 0f, 2f), "Угоните ~b~Tula~s~.", "tula"),
					S(K.Air, Vector3.Zero, "Собейте ~r~вертолёты Merryweather~s~.", "buzzard", 2),
					S(K.Bring, LsiaStash, "Спрячьте Tula в ~y~отмеченном месте~s~ в LSIA.", r: 20f)
				};
			}
			case 3:

				return new[]
				{
					S(K.Go, new Vector3(-1260f, -2470f, 13.95f), "Езжайте к ~y~диспетчерской вышке LSIA~s~.", r: 40f),
					S(K.Hack, Tower, "Взломайте ~g~управление воздушным движением~s~ (на крыше вышки)."),
					S(K.Car, LsiaStash, "Сядьте в ~b~Tula~s~.", "tula"),
					S(K.Air, Vector3.Zero, "Догоните ~b~самолёт~s~ и стреляйте по ~r~двигателям~s~.", "titan", 1),
					S(K.Follow, Vector3.Zero, "Следуйте за ~b~самолётом~s~ к месту падения."),
					S(K.Take, Vector3.Zero, "Обыщите ~y~место падения~s~ и заберите ~g~чёрный ящик~s~.", "prop_ld_case_01"),
					S(K.Bring, buyer, "Доставьте чёрный ящик ~y~покупателю~s~.")
				};

			case 4:
			{

				Vector3[] l = { new Vector3(-338.111f, -2444.269f, 7.702f), new Vector3(2503.4392f, -427.72f, 91.9928f), new Vector3(3454.5427f, 3745.123f, 29.619f) };
				Vector3 p = l[v % 3];
				return new[]
				{
					S(K.Go, p, "Езжайте к ~y~складу Merryweather~s~.", r: 40f),
					S(K.Fight, p, "Уберите ~r~агентов Merryweather~s~.", "s_m_y_blackops_01", 5),
					S(K.Take, p, "Украдите ~g~броню~s~.", "prop_bodyarmour_03"),
					S(K.Bring, Factory, "Доставьте броню на ~y~швейную фабрику~s~.")
				};
			}
			case 5:
			{

				Vector3[] l = { new Vector3(144.1f, -3006.101f, 6.02f), new Vector3(146.888f, 6366.485f, 30.52f), new Vector3(2885.35f, 4387.05f, 49.73f) };
				Vector3 p = l[v % 3];
				return new[]
				{
					S(K.Go, p, "Проникните на ~y~военный склад~s~.", r: 40f),
					S(K.Kill, p, "Уберите ~r~унтер-офицера~s~.", "s_m_y_marine_01"),
					S(K.Take, Vector3.Zero, "Украдите ~g~военный пропуск~s~.", "prop_ld_wallet_01"),
					S(K.Car, p + new Vector3(8f, 6f, 0f), "Угоните ~b~военную машину~s~.", "crusader"),
					S(K.Bring, FactoryLot, "Спрячьте снаряжение в ~y~отмеченном месте~s~ у фабрики.", r: 12f)
				};
			}
			case 6:
			{

				Vector3[] l = { new Vector3(486.4f, -3155.7f, 6.07f), new Vector3(-2177f, 4282f, 49f), new Vector3(1390f, 3605f, 35f) };
				Vector3 p = l[v % 3];
				return new[]
				{
					S(K.Go, p, "Езжайте за ~y~ключом обхода~s~.", r: 40f),
					S(K.Fight, p, "Разберитесь с ~r~охраной~s~.", "s_m_y_blackops_01", 3),
					S(K.Take, p, "Заберите ~g~ключ обхода~s~.", "prop_ld_case_01"),
					S(K.Bring, Factory, "Доставьте ключ на ~y~швейную фабрику~s~.")
				};
			}
			case 7:

				return new[]
				{
					S(K.Car, FactoryLot, "Сядьте в ~b~Crusader~s~.", "crusader"),
					S(K.Go, new Vector3(-1588f, 2794f, 16.9f), "Езжайте в ~y~Форт-Занкудо~s~.", r: 30f),
					S(K.Go, new Vector3(-2140f, 3255f, 32.8f), "Припаркуйтесь у ~y~ангара~s~.", r: 25f),
					S(K.Hack, new Vector3(-2147f, 3260f, 32.8f), "Взломайте ~g~кодовый замок~s~."),
					S(K.Fight, new Vector3(-2147f, 3260f, 32.8f), "Уберите ~r~охрану базы~s~.", "s_m_y_marine_03", 6),
					S(K.Car, new Vector3(-2160f, 3272f, 32.8f), "Угоните ~b~Scarab~s~.", "scarab"),
					S(K.Bring, buyer, "Доставьте Scarab ~y~покупателю~s~.", r: 15f)
				};

			case 8:
			{

				Vector3[] l = { new Vector3(2788.775f, 1408.752f, 24.6f), new Vector3(872.9325f, 2344.8296f, 51.86552f), new Vector3(-1237.5496f, -2096.152f, 14.1f) };
				string[] n = { "электростанции Палмер-Тейлор", "трассе Redwood Lights", "Ла-Пуэрте" };
				Vector3 p = l[v % 3];
				variantName = n[v % 3];
				return new[]
				{
					S(K.Go, p, "Езжайте к ~y~" + n[v % 3] + "~s~.", r: 40f),
					S(K.Fight, p, "Уберите ~r~охрану~s~.", "s_m_m_security_01", 4),
					S(K.Take, p, "Откройте контейнер и украдите ~g~EMP-заряды~s~.", "prop_ld_case_01"),
					S(K.Bring, Factory, "Доставьте EMP-заряды на ~y~швейную фабрику~s~.")
				};
			}
			case 9:
			{

				Vector3[] l = { new Vector3(-1134.85f, -2854.26f, 13.95f), new Vector3(-1078.09f, -2890.25f, 13.95f), new Vector3(-1509.62f, -3235.53f, 13.95f) };
				Vector3 p = l[v % 3];
				return new[]
				{
					S(K.Go, p, "Езжайте в ~y~LSIA~s~, к ангару.", r: 40f),
					S(K.Fight, p, "Уберите ~r~охрану ангара~s~.", "s_m_m_security_01", 4),
					S(K.Car, p + new Vector3(6f, 0f, 0f), "Угоните ~b~вертолёт~s~.", "volatus"),
					S(K.Bring, FactoryLot, "Спрячьте вертолёт в ~y~отмеченном месте~s~ у фабрики.", r: 25f)
				};
			}
			case 10:
			{

				Vector3[] l = { new Vector3(-1150f, -1520f, 4.4f), new Vector3(-270f, -960f, 31.2f), new Vector3(100f, -1620f, 29.3f) };
				string[] n = { "Веспуччи", "Альту", "Дэвис" };
				Vector3 p = l[v % 3];
				return new[]
				{
					S(K.Go, p, "Езжайте в ~y~" + n[v % 3] + "~s~.", r: 60f),
					S(K.Scan, p, "Отсканируйте лицо ~b~цели~s~ (держитесь ближе 8 м).", "a_m_y_business_02"),
					S(K.Take, Vector3.Zero, "Вскройте багажник Felon и украдите ~g~дрон наблюдения~s~.", "prop_ld_case_01"),
					S(K.Bring, Factory, "Доставьте дрон на ~y~швейную фабрику~s~.")
				};
			}
			case 11:
			{

				string[] item = { "статуэтку тики", "декоративное яйцо", "бронзового идола" };
				variantName = item[v % 3];
				return new[]
				{
					S(K.Car, FactoryLot, "Сядьте в ~b~вертолёт~s~.", "volatus"),
					S(K.Go, new Vector3(-1379f, -477f, 72f), "Летите на крышу ~y~Maze Bank West~s~ и сядьте.", r: 35f),
					S(K.Fight, Vector3.Zero, "Уберите ~r~охрану пентхауса~s~.", "s_m_m_highsec_01", 4),
					S(K.Take, Vector3.Zero, "Украдите ~g~" + item[v % 3] + "~s~.", "prop_idol_case_01"),
					S(K.Bring, buyer, "Доставьте добычу ~y~покупателю~s~.")
				};
			}

			case 12:
			{

				Vector3[] l = { new Vector3(-720f, -150f, 37.2f), new Vector3(-800f, -1300f, 5.0f), new Vector3(780f, -1180f, 26.2f) };
				string[] n = { "Рокфорд-Хиллз", "Ла-Пуэрту", "Ла-Месу" };
				Vector3 p = l[v % 3];
				return new[]
				{
					S(K.Go, p, "Езжайте в ~y~" + n[v % 3] + "~s~ и найдите фургон.", r: 60f),
					S(K.Hack, p, "Взломайте ~b~фургон~s~."),
					S(K.Take, Vector3.Zero, "Заберите ~g~RC Bandito~s~ из фургона.", "prop_ld_case_01"),
					S(K.Bring, Factory, "Доставьте RC Bandito на ~y~швейную фабрику~s~.")
				};
			}
			case 13:
			{

				Vector3[] l = { new Vector3(998.801f, -1505.267f, 30.385f), new Vector3(-596.422f, -2376.362f, 12.938f), new Vector3(2682.239f, 3513.793f, 52.303f) };
				Vector3[] w = { new Vector3(1088f, -2290f, 30.2f), new Vector3(-424f, -2788f, 6.0f), new Vector3(2552f, 4180f, 39.3f) };
				Vector3 p = l[v % 3], q = w[v % 3];
				return new[]
				{
					S(K.Go, p, "Езжайте в ~y~депо Post OP~s~.", r: 40f),
					S(K.Hack, p, "Найдите и сфотографируйте ~g~список доставки~s~."),
					S(K.Go, q, "Езжайте к ~y~складу SecuroServ~s~.", r: 40f),
					S(K.Fight, q, "Уберите ~r~охрану склада~s~.", "mp_m_securoguard_01", 4),
					S(K.Take, q, "Украдите ~g~термозаряды~s~.", "prop_ld_case_01"),
					S(K.Bring, Factory, "Доставьте заряды на ~y~швейную фабрику~s~.")
				};
			}
			case 14:
			{

				Vector3[] l = { new Vector3(370f, 250f, 103.0f), new Vector3(-1050f, -1000f, 2.15f), new Vector3(-450f, 280f, 83.0f) };
				Vector3 p = l[v % 3];
				return new[]
				{
					S(K.Go, p, "Езжайте к ~y~квартире~s~ агента.", r: 50f),
					S(K.Kill, p, "Устраните ~r~агента~s~.", "s_m_m_ciasec_01"),
					S(K.Hack, Vector3.Zero, "Сфотографируйте ~b~тело агента~s~ и отправьте фото Джоди."),
					S(K.Take, Vector3.Zero, "Заберите ~g~вредоносную программу~s~.", "prop_ld_case_01"),
					S(K.Bring, Factory, "Доставьте программу на ~y~швейную фабрику~s~.")
				};
			}
			case 15:
			{

				string[] item = { "чёрные книги", "жёсткие диски", "серверные блейды" };
				variantName = item[v % 3];
				Vector3 p = new Vector3(1566.51f, -2137.78f, 77.5f);
				return new[]
				{
					S(K.Go, p, "Найдите ~y~Project Breakaway~s~ (метка Trackify).", r: 50f),
					S(K.Fight, p, "Уберите ~r~охрану~s~.", "mp_m_securoguard_01", 6),
					S(K.Hack, p, "Взломайте ~g~терминал~s~ и подключите вредоносный накопитель."),
					S(K.Take, p, "Украдите ~g~" + item[v % 3] + "~s~.", "prop_ld_case_01"),
					S(K.Bring, buyer, "Доставьте добычу ~y~покупателю~s~.")
				};
			}
		}
		return new Step[0];
	}

	private static Step[] steps;
	private static int at = -1, file, op;
	private static string title;
	private static readonly List<Ped> peds = new List<Ped>();
	private static readonly List<Vehicle> air = new List<Vehicle>();
	private static Prop prop;
	private static Vehicle stolen;
	private static Ped target;
	private static Blip blip;
	private static Vector3 last;
	private static bool spawned;
	private static int hackStart, nextSub, nextStep, stepStart;
	private static float scan;
	private static bool stepDone;

	internal static bool Running => at >= 0;
	internal static string Title => title;

	internal static void Start(int f, int o)
	{
		if (Running) return;
		int v = rnd.Next(3);
		steps = Build(f, o, v, out string vn);
		if (steps.Length == 0) return;
		file = f; op = o; at = 0;
		title = GarmentFiles.OpName[f, o] + (vn.Length > 0 ? " (" + vn + ")" : "");
		last = Vector3.Zero;
		Enter();
		Notification.PostTicker("~y~Darnell Inc.:~s~ " + title + ". Джоди прислала задание. Прервать — у компьютера на фабрике.", isImportant: true);
		GssiLog.Write("garment: self start f=" + f + " op=" + o + " v=" + v);
	}

	private static void Enter()
	{
		spawned = false; hackStart = 0; scan = 0f; stepDone = false; stepStart = Game.GameTime;
		if (blip != null && blip.Exists()) blip.Delete();
		blip = null;
		Step st = steps[at];

		if (st.Kind == K.Car) ReleaseStolen();
		Vector3 p = Point(st);
		if (st.Kind == K.Go || st.Kind == K.Bring || st.Kind == K.Hack || (st.Kind == K.Fight && p != Vector3.Zero))
		{
			if (p == Vector3.Zero) return;
			blip = BlipReg.Make(p);
			blip.Color = st.Kind == K.Hack ? BlipColor.Green : (st.Kind == K.Fight ? BlipColor.Red : BlipColor.Yellow);
			blip.ShowRoute = st.Kind != K.Hack && st.Kind != K.Fight;
			blip.Name = "Darnell Inc.";
		}
		GssiLog.Write("garment: step " + at + " " + st.Kind);
	}

	private static Vector3 Point(Step st) => st.P != Vector3.Zero ? st.P : last;

	internal static void Cancel(string why)
	{
		if (!Running) return;
		GssiLog.Write("garment: self cancel " + why);
		Notification.PostTicker("~r~Darnell Inc.:~s~ " + title + " — " + why + ".", isImportant: true);
		Cleanup(false);
	}

	internal static void Cleanup(bool delete = true)
	{
		at = -1;
		if (blip != null && blip.Exists()) blip.Delete();
		blip = null;
		foreach (Ped p in peds) if (p != null && p.Exists()) { if (p.AttachedBlip != null && p.AttachedBlip.Exists()) p.AttachedBlip.Delete(); if (delete) p.Delete(); else p.MarkAsNoLongerNeeded(); }
		peds.Clear();
		foreach (Vehicle a in air) if (a != null && a.Exists()) { if (a.AttachedBlip != null && a.AttachedBlip.Exists()) a.AttachedBlip.Delete(); if (delete) a.Delete(); else a.MarkAsNoLongerNeeded(); }
		air.Clear();
		if (prop != null && prop.Exists()) prop.Delete();
		prop = null;
		if (target != null && target.Exists()) { if (target.AttachedBlip != null && target.AttachedBlip.Exists()) target.AttachedBlip.Delete(); if (delete) target.Delete(); else target.MarkAsNoLongerNeeded(); }
		target = null;
		if (stolen != null && stolen.Exists())
		{
			if (stolen.AttachedBlip != null && stolen.AttachedBlip.Exists()) stolen.AttachedBlip.Delete();
			if (delete) stolen.Delete(); else stolen.MarkAsNoLongerNeeded();
		}
		stolen = null;
	}

	internal static void Tick(PlayerState s, Action save)
	{
		if (!Running) return;
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;
		if (me.IsDead) { Cancel("вы погибли, миссия провалена"); return; }
		if (stolen != null && stolen.Exists() && stolen.IsDead) { Cancel("транспорт уничтожен, миссия провалена"); return; }
		Step st = steps[at];
		if (Game.GameTime >= nextSub)
		{
			nextSub = Game.GameTime + 1000;
			Screen.ShowSubtitle(st.T, 1100);
		}
		bool done = stepDone;
		if (!done)
		{
			try { done = Run(st, me); }
			catch (Exception ex) { GssiLog.Write("garment: step error " + ex.Message); done = true; }
			stepDone = done;
		}
		if (!done || Game.GameTime < nextStep) return;
		nextStep = Game.GameTime + 300;
		at++;
		if (at >= steps.Length)
		{
			int f = file, o = op;
			Cleanup(false);
			GarmentFiles.Complete(s, f, o, save, false);
			return;
		}
		Enter();
	}

	private static bool Run(Step st, Ped me)
	{
		Vector3 p = Point(st);
		float d = p == Vector3.Zero ? 0f : me.Position.DistanceTo(p);
		switch (st.Kind)
		{
			case K.Go:
				if (st.P.Z > 50f && st.R >= 30f && st.P.X < -1300f)
					return me.Position.DistanceTo2D(p) < st.R && me.Position.Z > 60f && (!me.IsInVehicle() || me.CurrentVehicle.Speed < 1.5f);
				return d < (st.R > 0f ? st.R : 30f);

			case K.Fight:
				if (!spawned)
				{
					if (p == Vector3.Zero) p = me.Position + me.ForwardVector * 15f;
					if (me.Position.DistanceTo(p) > 170f) return false;
					spawned = true;
					for (int i = 0; i < st.N; i++)
					{
						Vector3 at2 = p + new Vector3((float)(rnd.NextDouble() * 16 - 8), (float)(rnd.NextDouble() * 16 - 8), 0f);
						Ped e = Enemy(st.M, me.Position.Z > 60f ? at2 : McMissionKit.Foot(at2), WeaponHash.CarbineRifle);
						if (e != null) peds.Add(e);
					}
					if (blip != null && blip.Exists()) blip.Delete();
					last = p;
					return peds.Count == 0;
				}
				foreach (Ped e in peds) if (e.Exists() && !e.IsDead && e.Position.DistanceTo(me.Position) < 250f) return false;
				return true;

			case K.Kill:
				if (target == null)
				{
					if (d > 150f) return false;
					target = Enemy(st.M, McMissionKit.Foot(p), WeaponHash.Pistol);
					if (target == null) return true;
					if (blip != null && blip.Exists()) blip.Delete();
					return false;
				}
				if (target.Exists() && !target.IsDead) return false;
				if (target.Exists()) last = target.Position;
				return true;

			case K.Take:
				if (prop == null)
				{
					if (p == Vector3.Zero) p = me.Position + me.ForwardVector * 2f;
					if (me.Position.DistanceTo(p) > 150f) return false;
					Vector3 g = p + new Vector3(1.5f, 1.5f, 0f);
					float gz = World.GetGroundHeight(new Vector3(g.X, g.Y, g.Z + 3f));
					if (gz > 0f && Math.Abs(gz - g.Z) < 6f) g.Z = gz;
					Model m = new Model(st.M ?? "prop_ld_case_01");
					if (!m.IsInCdImage) m = new Model("prop_ld_case_01");
					m.Request(3000);
					prop = World.CreateProp(m, g, false, true);
					m.MarkAsNoLongerNeeded();
					if (prop == null) return true;
					prop.IsPersistent = true;
					Blip b = prop.AddBlip();
					b.Color = BlipColor.Green;
					b.Scale = 0.8f;
					return false;
				}
				if (!prop.Exists()) return true;
				if (me.Position.DistanceTo(prop.Position) < 2f && !me.IsInVehicle())
				{
					GssiHint.Frame("~INPUT_CONTEXT~ Взять");
					if (Game.IsControlJustPressed(Control.Context))
					{
						last = prop.Position;
						if (prop.AttachedBlip != null && prop.AttachedBlip.Exists()) prop.AttachedBlip.Delete();
						prop.Delete();
						prop = null;
						Audio.PlaySoundFrontend("PICK_UP", "HUD_FRONTEND_DEFAULT_SOUNDSET");
						ReleaseStolen();
						return true;
					}
				}
				return false;

			case K.Hack:
				if (p == Vector3.Zero) return true;
				if (hackStart > 0)
				{
					if (me.Position.DistanceTo(p) > 4f) { hackStart = 0; return false; }
					int pct = Math.Min(100, (Game.GameTime - hackStart) / 30);
					Screen.ShowSubtitle("~g~Взлом…~s~ " + pct + "%", 300);
					return pct >= 100;
				}
				if (me.Position.DistanceTo(p) < 2.5f && !me.IsInVehicle())
				{
					GssiHint.Frame("~INPUT_CONTEXT~ Начать");
					if (Game.IsControlJustPressed(Control.Context)) hackStart = Game.GameTime;
				}
				return false;

			case K.Car:
				if (stolen == null || !stolen.Exists())
				{
					if (d > 250f) return false;
					stolen = Car(st.M, p);
					if (stolen == null) return true;
					if (blip != null && blip.Exists()) blip.Delete();
					Blip b = stolen.AddBlip();
					b.Color = BlipColor.Blue;
					return false;
				}
				if (me.IsInVehicle(stolen))
				{
					if (stolen.AttachedBlip != null && stolen.AttachedBlip.Exists()) stolen.AttachedBlip.Delete();
					return true;
				}
				return false;

			case K.Air:
				if (!spawned)
				{
					spawned = true;
					Vector3 from = me.Position + new Vector3((float)(rnd.NextDouble() * 2 - 1) * 400f, 450f, 150f);
					for (int i = 0; i < st.N; i++)
					{
						Vehicle a = Car(st.M, from + new Vector3(i * 30f, 0f, 0f));
						if (a == null) continue;
						a.IsEngineRunning = true;
						Ped pilot = Enemy(st.M == "titan" ? "s_m_m_pilot_01" : "s_m_y_blackops_01", a.Position + new Vector3(0f, 0f, 3f), WeaponHash.Pistol);
						if (pilot == null) continue;
						pilot.SetIntoVehicle(a, VehicleSeat.Driver);
						peds.Add(pilot);
						Blip b = a.AddBlip();
						b.Color = st.M == "titan" ? BlipColor.Blue : BlipColor.Red;
						if (st.M == "titan")
						{

							Function.Call(Hash.SET_PED_RELATIONSHIP_GROUP_HASH, pilot, Game.GenerateHash("CIVMALE"));
							Function.Call(Hash.TASK_PLANE_MISSION, pilot, a, 0, 0, 1700f, 3290f, 600f, 4, 60f, 0f, -1f, 600f, 250f, false);
						}
						else Function.Call(Hash.TASK_COMBAT_PED, pilot, me, 0, 16);
						Function.Call(Hash.SET_VEHICLE_FORWARD_SPEED, a, 50f);
						Function.Call(Hash.CONTROL_LANDING_GEAR, a, 3);
						air.Add(a);
					}
					return air.Count == 0;
				}
				foreach (Vehicle a in air)
				{
					if (!a.Exists()) continue;
					if (st.M == "titan")
					{
						if (a.IsDead || a.EngineHealth < 300f)
						{
							a.EngineHealth = -1f;
							last = a.Position;
							return true;
						}
						return false;
					}
					if (!a.IsDead && a.Driver != null && a.Driver.Exists() && !a.Driver.IsDead) return false;
				}
				return true;

			case K.Follow:
			{
				Vehicle a = air.Count > 0 ? air[0] : null;
				if (a == null || !a.Exists()) return true;
				last = a.Position;
				if (blip != null && blip.Exists()) blip.Delete();

				if (Game.GameTime - stepStart > 120000) return me.Position.DistanceTo(a.Position) < 250f;
				bool down = a.HeightAboveGround < 4f && a.Speed < 3f;
				return down && me.Position.DistanceTo(a.Position) < 120f;
			}

			case K.Scan:
				if (target == null)
				{
					if (d > 150f) return false;
					target = Ped(st.M, McMissionKit.Foot(p));
					if (target == null) return true;
					Function.Call(Hash.TASK_WANDER_STANDARD, target, 10f, 10);
					Blip b = target.AddBlip();
					b.Color = BlipColor.Blue;
					if (blip != null && blip.Exists()) blip.Delete();
					return false;
				}
				if (!target.Exists() || target.IsDead) { last = target.Exists() ? target.Position : p; return true; }
				if (me.Position.DistanceTo(target.Position) < 8f)
				{
					scan += Game.LastFrameTime;
					Screen.ShowSubtitle("~b~Сканирование лица…~s~ " + Math.Min(100, (int)(scan * 25f)) + "%", 300);
					if (scan >= 4f)
					{
						last = target.Position + target.RightVector * 3f;
						if (target.AttachedBlip != null && target.AttachedBlip.Exists()) target.AttachedBlip.Delete();
						target.MarkAsNoLongerNeeded();
						target = null;
						Notification.PostTicker("~y~Джоди:~s~ цель опознана. Дрон — в багажнике Felon рядом.", isImportant: false);
						return true;
					}
				}
				return false;

			case K.Bring:
			{
				float r = st.R > 0f ? st.R : (stolen != null ? 14f : 8f);
				if (d > r) return false;
				if (stolen != null && stolen.Exists() && !me.IsInVehicle(stolen)) { Screen.ShowSubtitle("Нужно приехать на угнанном транспорте.", 1000); return false; }
				if (stolen != null && stolen.Exists())
				{
					if (stolen.AttachedBlip != null && stolen.AttachedBlip.Exists()) stolen.AttachedBlip.Delete();
					stolen.MarkAsNoLongerNeeded();
				}
				stolen = null;
				return true;
			}
		}
		return true;
	}

	private static void ReleaseStolen()
	{
		if (stolen == null) return;
		if (stolen.Exists())
		{
			if (stolen.AttachedBlip != null && stolen.AttachedBlip.Exists()) stolen.AttachedBlip.Delete();
			stolen.MarkAsNoLongerNeeded();
		}
		stolen = null;
	}

	private static Ped Ped(string model, Vector3 at)
	{
		Model m = new Model(model ?? "s_m_y_blackops_01");
		if (!m.IsInCdImage) m = new Model("s_m_y_blackops_01");
		if (!m.Request(3000)) return null;
		Ped p = World.CreatePed(m, at);
		m.MarkAsNoLongerNeeded();
		if (p == null) return null;
		p.IsPersistent = true;
		return p;
	}

	private static Ped Enemy(string model, Vector3 at, WeaponHash w)
	{
		Ped p = Ped(model, at);
		if (p == null) return null;
		p.Weapons.Give(w, 300, true, true);
		p.Armor = 50;
		Function.Call(Hash.SET_PED_RELATIONSHIP_GROUP_HASH, p, Game.GenerateHash("HATES_PLAYER"));
		Function.Call(Hash.SET_PED_COMBAT_ABILITY, p, 1);
		p.Task.Combat(Game.Player.Character);
		Blip b = p.AddBlip();
		b.Color = BlipColor.Red;
		b.Scale = 0.6f;
		return p;
	}

	private static Vehicle Car(string model, Vector3 at)
	{
		Model m = new Model(model);
		if (!m.IsInCdImage) m = new Model(model == "scarab" ? "barrage" : (model == "volatus" ? "frogger" : (model == "tula" ? "nokota" : "mesa3")));
		if (!m.Request(5000)) return null;
		Vehicle v = World.CreateVehicle(m, at, (float)rnd.Next(360));
		MissionCar.Mark(v);
		m.MarkAsNoLongerNeeded();
		if (v == null) return null;
		v.IsPersistent = true;
		return v;
	}
}
