using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.UI;

namespace GssiLife;

internal sealed class McFactoryWorld
{
	private readonly OfficeGarageInterior interior = new OfficeGarageInterior();

	private readonly OpenRoadScreen terminal = new OpenRoadScreen();

	private readonly McSaleWorld sales = new McSaleWorld();

	private readonly McRaidWorld raids = new McRaidWorld();

	private readonly McWorkers workers = new McWorkers();

	private readonly McProductProps product = new McProductProps();

	private readonly McFactoryExtras extras = new McFactoryExtras();

	private readonly ChairSeat seat = new ChairSeat();

	private readonly Random random = new Random();

	private static readonly float[] DeskHeadings = new float[5] { -30f, 45f, -135f, -60f, 130f };

	private readonly Dictionary<string, Blip> blips = new Dictionary<string, Blip>();

	private readonly List<BusinessState>[] locations = new List<BusinessState>[McFactoryCatalog.Factories.Length];

	private PlayerState stateRef;

	private BusinessState activeBusiness;

	private int activeType = -1;

	private int nextDoor;

	private int lastSupplyTick = -1;

	private int supplyCheckpointMs;

	private bool remoteTerminal;

	internal bool RemoteActive => remoteTerminal && terminal.Active;

	private readonly OpenRoadScreen netScreen = new OpenRoadScreen();

	private Action saveRef;

	private static readonly Vector3[] OnlineDoor = new Vector3[5]
	{
		new Vector3(997.9982f, -3200.371f, -37.3932f),
		new Vector3(1088.7948f, -3188.2827f, -39.9935f),
		new Vector3(1065.473f, -3183.2925f, -40.1635f),
		new Vector3(1137.0619f, -3197.2986f, -40.6607f),
		new Vector3(1173.1375f, -3196.559f, -40.308f)
	};

	private static readonly float[] OnlineDoorHeading = new float[5] { 0f, 180f, 90f, 90f, 90f };

	private static Vector3 SpawnPoint(int type)
	{
		float h = OnlineDoorHeading[type] * (float)Math.PI / 180f;
		return OnlineDoor[type] + new Vector3(-(float)Math.Sin(h) * 2f, (float)Math.Cos(h) * 2f, 0f);
	}

	private float exitGroundZ;

	private bool exitGroundKnown;

	private void DrawExitRing(Ped player)
	{
		Vector3 door = OnlineDoor[activeType];
		if (!exitGroundKnown)
		{
			GTA.Native.OutputArgument z = new GTA.Native.OutputArgument();
			if (GTA.Native.Function.Call<bool>(GTA.Native.Hash.GET_GROUND_Z_FOR_3D_COORD, door.X, door.Y, door.Z + 1.5f, z, false, false))
			{
				exitGroundZ = z.GetResult<float>();
				exitGroundKnown = Math.Abs(exitGroundZ - door.Z) < 2.5f;
			}
			if (!exitGroundKnown)
			{
				exitGroundZ = door.Z - 1f;
				exitGroundKnown = true;
			}
		}
		if (player.Position.DistanceTo(door) < 25f)
		{
			World.DrawMarker(MarkerType.Cylinder, new Vector3(door.X, door.Y, exitGroundZ + 0.02f), Vector3.Zero, Vector3.Zero, new Vector3(0.9f, 0.9f, 0.6f), System.Drawing.Color.FromArgb(150, 240, 200, 80));
		}
	}

	internal static string OpenRoadFromInternet()
	{
		McFactoryWorld w = Instance;
		PlayerState s = w?.stateRef;
		if (w == null || s == null || w.saveRef == null)
		{
			return "Бизнесы ещё загружаются";
		}
		if (McPurchases.Owned(s, "mc_clubhouse") == null)
		{
			GssiLog.Write("mc internet: no clubhouse");
			return "Нужен клубхаус МК: купите его на сайте Maze Bank Foreclosures (F3 → «Интернет»).";
		}
		if (w.netScreen.Active || w.terminal.Active)
		{
			return null;
		}
		w.netScreen.Open(s, w.saveRef);
		GssiLog.Write("mc internet: open road " + (w.netScreen.Active ? "opened" : "failed"));
		return w.netScreen.Active ? null : "The Open Road не загрузился";
	}

	internal static McFactoryWorld Instance;

	internal string PhoneSale(PlayerState state, BusinessState business, Action save)
	{
		int type = McExtras.TypeOf(business.Category);
		if (type < 0 || business.Stock <= 0) return "Нечего продавать";
		return sales.Start(state, type, business, false, save) ? null : "Сейчас нельзя начать продажу";
	}

	internal string PhoneResupply(PlayerState state, BusinessState business, Action save)
	{
		int type = McExtras.TypeOf(business.Category);
		if (type < 0) return "Не цех";
		if (business.Supplies >= 100) return "Сырьё сейчас не нужно";
		return sales.StartResupply(state, type, business, save) ? null : "Сейчас нельзя начать задание";
	}

	internal McFactoryWorld()
	{
		Instance = this;

		OpenRoadScreen.ManageHook = delegate(OpenRoadScreen screen, PlayerState state, Action save, int type, BusinessState business)
		{
			screen.OpenFactory(state, save, type, business, delegate
			{
				ApplyIfNoRenovation(type, business);
			}, (bool distant) => sales.Start(state, type, business, distant, save), () => sales.StartResupply(state, type, business, save));
			screen.startSetup = () => sales.StartSetup(state, type, business, save);
		};
	}

	private void ApplyIfNoRenovation(int type, BusinessState business)
	{
		if (activeBusiness != business)
		{
			return;
		}
		if (renoSig != null && renoSig != BusinessKit.Sig(business))
		{
			GssiLog.Write("mc factory: upgrade bought inside - interior will reload after the laptop closes");
			return;
		}
		McFactoryInterior.Apply(type, interior.InteriorId, business);
	}

	internal bool OpenRemote(PlayerState state, Action save, int type)
	{
		if (type < 0 || type >= McFactoryCatalog.Factories.Length || activeType >= 0 || terminal.Active)
		{
			return false;
		}
		BusinessState business = McPurchases.Remote(state, McFactoryCatalog.Factories[type].Category);
		if (business == null)
		{
			return false;
		}
		terminal.OpenFactory(state, save, type, business, delegate
		{
		}, (bool distant) => sales.Start(state, type, business, distant, save), () => sales.StartResupply(state, type, business, save));
		terminal.startSetup = () => sales.StartSetup(state, type, business, save);
		remoteTerminal = terminal.Active;
		return remoteTerminal;
	}

	internal void Tick(PlayerState state, bool menuOpen, Action save)
	{
		stateRef = state;
		saveRef = save;
		for (int i = 0; i < locations.Length; i++)
		{
			McFactoryCatalog.Factory factory = McFactoryCatalog.Factories[i];
			locations[i] = BusinessKit.All(state, factory.Category, factory.Sites.Length);
		}
		UpdateBlips();
		TickOperations(state, save);
		sales.Tick(state, save);
		raids.Tick(state, save);
		if (remoteTerminal)
		{
			if (terminal.Active)
			{
				terminal.Tick();
				return;
			}
			remoteTerminal = false;
		}
		if (netScreen.Active)
		{
			Ped me = Game.Player.Character;
			if (menuOpen || me == null || !me.Exists() || me.IsDead)
			{
				netScreen.Close();
			}
			else
			{
				netScreen.Tick();
			}
			return;
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			terminal.Close();
		}
		else if (activeType >= 0)
		{
			UpdateInterior(character, menuOpen, state, save);
		}
		else
		{
			if (ReloadResume.Pending("mc factory") && ResumeAfterReload(state))
			{
				return;
			}
			if (!CanUseDoor(character, menuOpen))
			{
				return;
			}
			bool entered = false;
			for (int i = 0; i < locations.Length && !entered; i++)
			{
				foreach (BusinessState businessState in locations[i])
				{
				McFactoryCatalog.Factory factory = McFactoryCatalog.Factories[i];
				McFactoryCatalog.Site site = factory.Sites[businessState.Location];
				if (!UseDoor(character, site.Entrance, "~INPUT_CONTEXT~ " + factory.Name))
				{
					continue;
				}
				if (!interior.Load(factory.Ipl, factory.Probe))
				{
					Notification.PostTicker("~r~Интерьер производства не загрузился.", isImportant: true);
					break;
				}

				bool movedInside = character.Exists() && character.Position.DistanceTo(factory.Probe) < 60f;
				if (!character.Exists() || character.IsDead || character.IsInVehicle() || (!movedInside && character.Position.DistanceTo(site.Entrance) > 3f))
				{
					if (movedInside)
					{
						MovePlayer(character, site.Entrance);
					}
					interior.Dispose();
					break;
				}
				McFactoryInterior.NewVisit();
				McFactoryInterior.Apply(i, interior.InteriorId, businessState);
				workers.Refresh(i, businessState);
				product.Refresh(i, businessState);
				extras.Refresh(i, businessState, state);
				seat.Place(McFactoryCatalog.Desks[i], DeskHeadings[i]);
				if (!BusinessKit.MoveSafe(character, SpawnPoint(i), OnlineDoorHeading[i]) || character.Position.DistanceTo(SpawnPoint(i)) > 2f)
				{
					nextDoor = Game.GameTime + 700;
					GssiLog.Write("mc factory: enter failed - player not moved, state unchanged");
					workers.Clear();
					product.Clear();
					extras.Clear();
					seat.Remove();
					interior.Dispose();
					if (movedInside && character.Exists() && !character.IsDead)
					{
						MovePlayer(character, site.Entrance);
					}
					break;
				}
				nextDoor = Game.GameTime + 700;
				exitGroundKnown = false;
				activeBusiness = businessState;
				activeType = i;
				BusinessKit.Use(businessState);
				renoSig = BusinessKit.Sig(businessState);
				InteriorMapFix.Resume(site.Entrance);
				GssiLog.Write("mc factory: enter " + factory.Category + " at " + businessState.Location + " (" + businessState.Id + ")");
				entered = true;
				break;
				}
			}
		}
	}

	private bool ResumeAfterReload(PlayerState state)
	{
		int cur = ReloadResume.PlayerInterior();
		if (cur == 0)
		{
			return false;
		}
		for (int i = 0; i < locations.Length; i++)
		{
			McFactoryCatalog.Factory factory = McFactoryCatalog.Factories[i];
			if (locations[i] == null || locations[i].Count == 0 || cur != ReloadResume.InteriorAt(factory.Probe) || !ReloadResume.Claim("mc factory"))
			{
				continue;
			}
			BusinessState b = locations[i][0];
			if (!interior.Load(factory.Ipl, factory.Probe))
			{
				GssiLog.Write("mc factory: resume after reload - interior not ready, nothing changed");
				return false;
			}
			workers.Refresh(i, b);
			product.Refresh(i, b);
			extras.Refresh(i, b, state);
			seat.Place(McFactoryCatalog.Desks[i], DeskHeadings[i]);
			nextDoor = Game.GameTime + 700;
			exitGroundKnown = false;
			activeBusiness = b;
			activeType = i;
			BusinessKit.Use(b);
			renoSig = BusinessKit.Sig(b);
			InteriorMapFix.Resume(factory.Sites[b.Location].Entrance);
			ReloadResume.Log("mc factory", factory.Category + " at " + b.Location + " (" + b.Id + ")");
			return true;
		}
		return false;
	}

	private void TickOperations(PlayerState state, Action save)
	{
		int gameTime = Game.GameTime;
		if (lastSupplyTick < 0 || gameTime < lastSupplyTick)
		{
			lastSupplyTick = gameTime;
			return;
		}
		int num = gameTime - lastSupplyTick;
		if (num < 1000)
		{
			return;
		}
		lastSupplyTick = gameTime;
		bool flag = false;
		McSales.Job job = McSales.Read(state);
		for (int i = 0; i < locations.Length; i++)
		{
			if (locations[i] == null)
			{
				continue;
			}
			foreach (BusinessState businessState in locations[i])
			{
			if (!businessState.Active)
			{
				continue;
			}
			try
			{
				ProductionLog.Note(McFactoryCatalog.Factories[i].Name, businessState, McProduction.Table[i].Capacity, businessState.Staff);
				int num2 = McSupplies.Remaining(state, businessState);
				int num3 = ((num2 == 0) ? num : Math.Min(num, num2));
				int num4 = MansionCore.BoostFactor(state, businessState, DateTime.UtcNow);
				bool flag2 = false;
				int num5 = ((!flag2) ? McProduction.Advance(state, businessState, McProduction.Table[i], num3 * num4, save) : 0);
				bool flag3 = num2 > 0 && McSupplies.Advance(state, businessState, num, save);
				if (flag3)
				{
					if (!flag2)
					{
						num5 += McProduction.Advance(state, businessState, McProduction.Table[i], (num - num3) * num4, save);
					}
					GssiNotify.Job(McFactoryCatalog.Factories[i].Name, "сырьё доставлено");
				}
				if ((flag3 || num5 > 0) && activeBusiness == businessState)
				{
					McFactoryInterior.Apply(i, interior.InteriorId, businessState);
					terminal.RefreshFactory();
				}
				if (activeBusiness == businessState)
				{
					workers.Refresh(i, businessState);
					product.Refresh(i, businessState);
					extras.Refresh(i, businessState, state);
				}
				flag |= McSupplies.Remaining(state, businessState) > 0 || McProduction.Progress(state, businessState) > 0;
				flag |= McRaids.HasRaidableStock(i, businessState);
				if (!MansionCore.NegatesRaids(state, businessState) && McRaids.Accumulate(state, i, businessState, num) && !McRaids.Active(state, null) && (job == null || job.BusinessId != businessState.Id) && McRaids.TryStart(state, i, businessState, random.Next(2), save))
				{
					raids.Announce(McRaids.Read(state));
				}
			}
			catch (Exception ex)
			{
				GssiLog.Write("MC factory tick failed: " + businessState.Id + " " + ex.Message);
			}
			}
		}
		supplyCheckpointMs = (flag ? (supplyCheckpointMs + num) : 0);
		if (supplyCheckpointMs < 30000)
		{
			return;
		}
		supplyCheckpointMs = 0;
		try
		{
			save();
		}
		catch (Exception ex)
		{
			GssiLog.Write("MC operation checkpoint failed: " + ex.Message);
		}
	}

	private void UpdateInterior(Ped player, bool menuOpen, PlayerState state, Action save)
	{
		McFactoryCatalog.Factory factory = McFactoryCatalog.Factories[activeType];
		if (player.IsDead || player.Position.DistanceTo(factory.Probe) > 45f)
		{
			CloseInterior();
			return;
		}
		extras.DrawLaptop();
		extras.Refresh(activeType, activeBusiness, state);

		if (!menuOpen && !terminal.Active && !TextInput.Active && renoSig != null && renoSig != BusinessKit.Sig(activeBusiness))
		{
			int type = activeType;
			BusinessState b = activeBusiness;
			GssiLog.Write("mc factory: renovation while inside - reload");
			BusinessKit.ReloadInPlace("mc factory", player, factory.Sites[b.Location].Entrance, delegate
			{
				McFactoryInterior.Apply(type, interior.InteriorId, b);
				workers.Refresh(type, b);
				product.Refresh(type, b);
				return 0;
			});
			renoSig = BusinessKit.Sig(b);
			return;
		}
		DrawExitRing(player);

		bool atExit = CanUseDoor(player, menuOpen) && player.Position.DistanceTo(OnlineDoor[activeType]) <= 1.2f && GssiHintFrameAndPress("~INPUT_CONTEXT~ Выйти из производства");
		if (!McPurchases.Mine(stateRef, activeBusiness) || atExit)
		{
			terminal.Close();

			float inH = EntranceBook.Heading(factory.Category, activeBusiness.Location);
			float outH = float.IsNaN(inH) ? -1f : (inH + 180f) % 360f;
			bool moved = BusinessKit.MoveSafe(player, factory.Sites[activeBusiness.Location].Entrance, outH);
			nextDoor = Game.GameTime + 700;
			if (moved && player.Position.DistanceTo(factory.Sites[activeBusiness.Location].Entrance) < 2f)
			{
				GssiLog.Write("mc factory: exit " + activeBusiness.Id + " heading " + outH.ToString("0"));
				CloseInterior();
			}
			else
			{
				GssiLog.Write("mc factory: exit failed - street not ready, stay inside");
			}
			return;
		}
		Vector3 vector = McFactoryCatalog.Desks[activeType];
		if (terminal.Active)
		{
			if (menuOpen || player.IsInVehicle() || player.Position.DistanceTo(vector) > 4f)
			{
				terminal.Close();
			}
			else
			{
				terminal.Tick();
			}
			if (!terminal.Active)
			{
				seat.StandUp(player);
			}
			return;
		}
		if (seat.Seated)
		{
			seat.StandUp(player);
		}
		if (CanUseDoor(player, menuOpen) && UseDoor(player, vector, "~INPUT_CONTEXT~ Сесть за ноутбук"))
		{
			if (!seat.Sit(player))
			{
				GssiLog.Write("mc laptop: seat unavailable, opening standing");
			}
			terminal.OpenFactory(state, save, activeType, activeBusiness, delegate
			{
				ApplyIfNoRenovation(activeType, activeBusiness);
			}, (bool distant) => sales.Start(state, activeType, activeBusiness, distant, save), () => sales.StartResupply(state, activeType, activeBusiness, save));
			terminal.startSetup = () => sales.StartSetup(state, activeType, activeBusiness, save);
			if (!terminal.Active)
			{
				seat.Abort();
			}
		}
	}

	private bool CanUseDoor(Ped player, bool menuOpen)
	{
		return !menuOpen && !player.IsDead && !player.IsInVehicle() && Game.GameTime >= nextDoor;
	}

	private static bool GssiHintFrameAndPress(string prompt)
	{
		GssiHint.Frame(prompt);
		return Game.IsControlJustPressed(Control.Context);
	}

	private static bool UseDoor(Ped player, Vector3 marker, string prompt)
	{
		if (player.Position.DistanceTo(marker) > 2.5f)
		{
			return false;
		}
		GssiHint.Frame(prompt);
		return Game.IsControlJustPressed(Control.Context);
	}

	private string renoSig;

	private bool MovePlayer(Ped player, Vector3 position)
	{
		bool ok = BusinessKit.MoveSafe(player, position);
		nextDoor = Game.GameTime + 700;
		return ok && player.Position.DistanceTo(position) < 2f;
	}

	private void UpdateBlips()
	{
		HashSet<string> keep = new HashSet<string>();
		int[] sprites = new int[5] { 499, 497, 496, 500, 498 };
		for (int type = 0; type < locations.Length; type++)
		{
			if (locations[type] == null)
			{
				continue;
			}
			McFactoryCatalog.Factory factory = McFactoryCatalog.Factories[type];
			foreach (BusinessState owned in locations[type])
			{
				keep.Add(owned.Id);
				if (blips.TryGetValue(owned.Id, out var old) && old != null && old.Exists())
				{
					continue;
				}
				Blip blip = BlipReg.Make(factory.Sites[owned.Location].Entrance);
				OwnBlip.Style(blip);
				blip.Sprite = ((type >= 0 && type < sprites.Length) ? ((BlipSprite)sprites[type]) : BlipSprite.BikerClubhouse);
				blip.IsShortRange = true;
				blip.Name = factory.Name;
				blips[owned.Id] = blip;
			}
		}
		foreach (string id in new List<string>(blips.Keys))
		{
			if (keep.Contains(id))
			{
				continue;
			}
			if (blips[id] != null && blips[id].Exists())
			{
				blips[id].Delete();
			}
			blips.Remove(id);
		}
	}

	private void CloseInterior()
	{
		terminal.Close();
		workers.Clear();
		product.Clear();
		extras.Clear();
		seat.Remove();
		interior.Dispose();
		if (activeBusiness != null)
		{
			BusinessKit.Release(activeBusiness.Category);
		}
		activeBusiness = null;
		activeType = -1;
		renoSig = null;
	}

	internal void Cleanup()
	{
		sales.Cleanup();
		raids.Cleanup();
		CloseInterior();
		foreach (Blip b in blips.Values)
		{
			if (b != null && b.Exists())
			{
				b.Delete();
			}
		}
		blips.Clear();
	}

	internal bool ManagesVehicle(Vehicle car)
	{
		return sales.ManagesVehicle(car) || raids.ManagesVehicle(car);
	}
}
