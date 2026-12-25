using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GSSI.Core;
using GSSI.Gangs;
using GSSI.Items;
using GSSI.Jobs;
using GSSI.Property;
using GSSI.Ui;

namespace GSSI;

public class Main : Script
{
	private readonly GangWar gangWar = new GangWar();

	private ItemsFeature items;

	private GangPowers powers;

	private Shipments ships;

	private SideJobs jobs;

	private RealEstate estate;

	private GSSI.Guards.Guards guards;

	private GSSI.Guards.PlayerTools tools;

	private GSSI.Ui.Menu menu;

	private Keys menuKey = Keys.F3;

	private Keys inventoryKey = Keys.I;

	private Keys unloadKey = Keys.G;

	private Keys possessKey = Keys.J;

	private Keys graffitiKey = Keys.K;

	private bool ready;

	private float pauseGuardUntil;

	private bool d8Was;

	private float fireGuardUntil;

	private const string InstanceKey = "GSSI.SinglePlayerOverhaul.Instance";

	private int errors;

	private float nextCounters;

	private static void ResetMapIfAsked()
	{
		try
		{
			string flag = Storage.PathOf("reset_map.flag");
			if (!System.IO.File.Exists(flag)) return;
			string bak = Storage.PathOf("reset_backup_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
			System.IO.Directory.CreateDirectory(bak);
			foreach (string f in new[] { "territories.json", "politics.json", "graffiti.json", "settings.json" })
			{
				string src = Storage.PathOf(f);
				if (System.IO.File.Exists(src)) System.IO.File.Move(src, System.IO.Path.Combine(bak, f));
			}
			System.IO.File.Delete(flag);
			Log.Write("GSSI: gang map reset, backup in " + bak);
		}
		catch (Exception ex)
		{
			Log.Write("GSSI: reset failed: " + ex.Message);
		}
	}

	public Main()
	{
		ResetMapIfAsked();
		base.Interval = 0;
		string self = typeof(Main).Assembly.Location;
		if (AppDomain.CurrentDomain.GetData("GSSI.SinglePlayerOverhaul.Instance") is string text && !string.Equals(text, self, StringComparison.OrdinalIgnoreCase))
		{
			Log.Write("A second copy of GSSI was found and stays off: " + self + " (the running copy is " + text + "). Delete one of them.");
			bool told = false;
			base.Tick += delegate
			{
				if (!told && !(Game.Player.Character == null) && Game.Player.Character.Exists())
				{
					told = true;
					Notification.Show("~r~GSSI~s~: " + Loc.T("dup.copy") + "~n~" + Path.GetFileName(Path.GetDirectoryName(self)) + "/" + Path.GetFileName(self));
				}
			};
			return;
		}
		AppDomain.CurrentDomain.SetData("GSSI.SinglePlayerOverhaul.Instance", self);
		base.Tick += OnTick;
		base.KeyDown += OnKeyDown;
		base.Aborted += delegate
		{
			if (ready)
			{
				Safe(delegate { LiveStream.Stop(quiet: true); }, "LiveStream.Stop");
				Safe(delegate { StreamCamera.Stop(); }, "StreamCamera.Stop");
				Safe(delegate { jobs.Shutdown(); }, "jobs.Shutdown");
				Safe(delegate { guards?.Shutdown(); }, "guards.Shutdown");
				Safe(delegate { estate.Shutdown(); }, "estate.Shutdown");
				Safe(delegate { powers.Shutdown(); }, "powers.Shutdown");
				Safe(delegate { ships.Shutdown(); }, "ships.Shutdown");
				Safe(delegate { gangWar.Shutdown(); }, "gangWar.Shutdown");
				Safe(delegate { items.Shutdown(); }, "items.Shutdown");
				Safe(delegate { Stats.Save(); }, "Stats.Save");
			}
		};
	}

	private readonly System.Collections.Generic.Dictionary<string, int> safeErrors = new System.Collections.Generic.Dictionary<string, int>();

	private void Safe(Action a, string name)
	{
		try
		{
			a();
		}
		catch (Exception ex)
		{
			safeErrors.TryGetValue(name, out var n);
			safeErrors[name] = n + 1;
			if (n % 100 == 0)
			{
				Log.Write("Error in " + name + " (kept running, x" + (n + 1) + "): " + ex);
			}
		}
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			TickBody();
		}
		catch (Exception ex)
		{
			Log.Write("Error (kept running): " + ex);
			if (errors++ % 50 == 0)
			{
				Toast.Show("GSSI", Loc.T("err.title"), Theme.Accent, ex.GetType().Name + ": " + ex.Message);
			}
			GSSI.Ui.Ui.Blocked = false;
			Gfx.Opacity = 1f;
		}
	}

	private void TickBody()
	{
		if (!ready)
		{
			if (!Game.Player.Character.Exists())
			{
				return;
			}
			Startup();
		}
		GSSI.Ui.Ui.Tick(Game.LastFrameTime);
		Stats.Tick(Game.LastFrameTime);
		Gfx.BeginFrame();
		PadTick();
		Gfx.HudHidden = gangWar.S.HideHud && !menu.Visible;
		GSSI.Core.Resume.Tick(!gangWar.S.ResumeOff);
		Safe(delegate { gangWar.Tick(Game.LastFrameTime); }, "gangWar.Tick");
		if (!menu.IsOpen)
		{
			Safe(delegate { gangWar.CheckFromZero(); }, "gangWar.CheckFromZero");
		}
		Safe(delegate { items.Tick(); }, "items.Tick");
		Safe(delegate { LogCounters(); }, "LogCounters");
		Safe(delegate { powers.Tick(); }, "powers.Tick");
		Safe(delegate { ships.Tick(); }, "ships.Tick");
		Safe(delegate { jobs.Tick(); }, "jobs.Tick");
		Safe(delegate { estate.Tick(); }, "estate.Tick");
		Safe(delegate { guards.Tick(); }, "guards.Tick");
		Safe(delegate { tools.Tick(); }, "tools.Tick");
		Safe(delegate { Tutorial.Tick(gangWar, menu.IsOpen); }, "Tutorial.Tick");
		Safe(delegate { StreamCamera.Tick(gangWar.S); }, "StreamCamera.Tick");
		LiveStream.Key = gangWar.S.PossessKey ?? "J";
		Safe(delegate { LiveStream.Tick(gangWar); }, "LiveStream.Tick");
		if (Dynasty8Site.Active)
		{
			d8Was = true;
			Dynasty8Site.Tick();
			BlockPause();
			return;
		}
		if (d8Was)
		{

			d8Was = false;
			pauseGuardUntil = GSSI.Ui.Ui.Time + 0.6f;
		}
		if (menu.Visible)
		{
			fireGuardUntil = GSSI.Ui.Ui.Time + 0.5f;
		}
		if (GSSI.Ui.Ui.Time < fireGuardUntil)
		{
			BlockAttack();
		}
		if (menu.Visible)
		{
			BlockGameInput();
			RightClickBack();
			menu.Draw();
			return;
		}
		if (gangWar.S.HideHud)
		{
			if (GSSI.Ui.Ui.Time < pauseGuardUntil)
			{
				BlockPause();
			}
			Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
			Function.Call(Hash.THEFEED_HIDE_THIS_FRAME);
			StreamCamera.Draw();
			LiveStream.Draw();
			return;
		}
		StreamCamera.Draw();
		LiveStream.Draw();
		if (GSSI.Ui.Ui.Time < pauseGuardUntil)
		{
			BlockPause();
		}
		if (gangWar.Enabled && !estate.Inside)
		{
			GangHud.Draw(gangWar);
		}
		if (estate.Hint != null)
		{
			GangHud.HintLine(estate.Hint);
		}
		else if (guards.Hint != null)
		{
			GangHud.HintLine(guards.Hint);
		}
		else if (powers.Hint != null)
		{
			GangHud.HintLine(powers.Hint);
		}
		else if (ships.Hint != null)
		{
			GangHud.HintLine(ships.Hint);
		}
		else if (gangWar.Street.Hint != null)
		{
			GangHud.HintLine(gangWar.Street.Hint);
		}
		if (gangWar.Street.Subtitle != null)
		{
			Gfx.Text(gangWar.Street.Subtitle, Gfx.VW / 2f, 940f, 0.42f, Theme.Text, Align.Center, 0, shadow: true);
		}
		if (estate.Prompt != null)
		{
			GangHud.KeyPrompt(estate.PromptKey, estate.Prompt);
		}
		else if (powers.Prompt != null)
		{
			GangHud.KeyPrompt("E", powers.Prompt);
		}
		else if (false && gangWar.Enabled && !estate.Inside && gangWar.Graffiti.Prompt != null)
		{
			GangHud.KeyPrompt(gangWar.S.GraffitiKey, gangWar.Graffiti.Prompt);
		}
		jobs.Draw();
		if (jobs.Prompt != null)
		{
			GangHud.KeyPrompt("TAB", jobs.Prompt);
		}
		else if (jobs.RecruitPrompt != null)
		{
			GangHud.KeyPrompt("E", jobs.RecruitPrompt);
		}
		if (jobs.NitroText != null)
		{
			Gfx.Text(jobs.NitroText, Gfx.VW - 40f, 750f, 0.3f, new Col(80, 200, 255), Align.Right, 0, shadow: true);
		}
		Toast.Draw();
		Tutorial.Draw(gangWar);
		PickupLog.Draw();
		if (items.Traders.PromptVisible)
		{
			GangHud.KeyPrompt("E", Loc.T("trade.prompt"));
		}
		else if (gangWar.Enabled && gangWar.Ai.MarketPrompt && !menu.IsOpen)
		{
			GangHud.KeyPrompt("E", Loc.T("mk.prompt"));
		}
		else if (gangWar.Enabled && gangWar.Ai.KeeperPrompt && !menu.IsOpen)
		{
			GangHud.KeyPrompt("E", Loc.T("keep.prompt"));
		}
		items.Guitar.DrawHud();
		string buffText = items.Rp.BuffText;
		if (buffText != null)
		{
			Gfx.Text(buffText, Gfx.VW - 40f, 148f, 0.34f, new Col(120, 200, 255), Align.Right, 0, shadow: true);
		}
	}

	private void LogCounters()
	{
		if (!(GSSI.Ui.Ui.Time < nextCounters))
		{
			nextCounters = GSSI.Ui.Ui.Time + 120f;
			int num = World.GetAllPeds().Length;
			int num2 = World.GetAllPeds().Count((Ped p) => p.IsDead);
			Log.Write($"Counters: peds {num} (dead {num2}), vehicles {World.GetAllVehicles().Length}, props {World.GetAllProps().Length}, " + $"blips {World.GetAllBlips().Length}, drops {items.Drops.DropCount}, bodies tracked {items.Drops.BodyCount}, " + $"memory {GC.GetTotalMemory(forceFullCollection: false) / 1048576} MB.");
		}
	}

	private void Startup()
	{
		ready = true;
		try
		{
			Loc.Refresh();
			Stats.Load();
			gangWar.Init();
			Loc.Choice = (string.IsNullOrEmpty(gangWar.S.Language) ? "auto" : gangWar.S.Language);
			Loc.Refresh();
			if (!Enum.TryParse<Keys>(gangWar.S.MenuKey, ignoreCase: true, out menuKey))
			{
				menuKey = Keys.F3;
			}
			if (!Enum.TryParse<Keys>(gangWar.S.InventoryKey, ignoreCase: true, out inventoryKey))
			{
				inventoryKey = Keys.I;
			}
			if (!Enum.TryParse<Keys>(gangWar.S.UnloadKey, ignoreCase: true, out unloadKey))
			{
				unloadKey = Keys.G;
			}
			if (!Enum.TryParse<Keys>(gangWar.S.PossessKey, ignoreCase: true, out possessKey))
			{
				possessKey = Keys.J;
			}
			if (!Enum.TryParse<Keys>(gangWar.S.GraffitiKey, ignoreCase: true, out graffitiKey))
			{
				graffitiKey = Keys.K;
			}
			items = new ItemsFeature(() => gangWar.S);
			GssiLife.HostageScript.GiveItem = (id, n) => items.Inv.Add(id, n);
			items.Init();
			items.Drops.IsEnemyFighter = (Ped ped) => gangWar.Enabled && gangWar.Ai.IsEnemyFighter(ped);
			powers = new GangPowers(gangWar, items);
			jobs = new SideJobs();
			jobs.Load();
			jobs.Skins.Busy = () => gangWar.Possession.Active;
			estate = new RealEstate();
			estate.Load();
			menu = new GSSI.Ui.Menu(gangWar, items)
			{
				Powers = powers,
				Jobs = jobs,
				Estate = estate
			};
			GssiLife.GangLink.Active = () => gangWar.Enabled && gangWar.Map.Loaded;
			GssiLife.GangLink.OwnerAt = (Vector3 p) => gangWar.Map.OwnerAt(p, gangWar.S);
			GssiLife.GangLink.MyGang = () => gangWar.S.MyGangId;
			GssiLife.GangLink.GangName = (string id) => gangWar.S.Find(id)?.Name ?? id;
			GssiLife.GangLink.Notify = (string title, string text) => Toast.Show(title, text, Theme.Accent);
			GssiLife.GssiEconomy.NameOf = GSSI.Ui.Menu.BizName;
			GssiLife.GssiEconomy.Notify = (string title, string text) => Toast.Show(title, text.Replace("~r~", "").Replace("~g~", "").Replace("~s~", ""), Theme.Accent);
			guards = new GSSI.Guards.Guards();
			guards.Load();
			guards.MenuOpen = () => menu.IsOpen;
			guards.MyGang = () => gangWar.S.Find(gangWar.S.MyGangId);
			GSSI.Gangs.GangAi.BossEscort = guards.EscortNear;
			menu.GuardsFeature = guards;
			tools = new GSSI.Guards.PlayerTools();
			tools.Load();
			tools.MenuOpen = () => menu.IsOpen;
			menu.Tools = tools;
			jobs.MenuOpen = () => menu.IsOpen;
			powers.MenuOpen = () => menu.IsOpen;
			gangWar.Politics.FinaleReached += delegate
			{
				menu.OpenFinale();
			};
			items.Traders.TradeRequested += delegate
			{
				if (!menu.IsOpen)
				{
					menu.OpenTrade();
				}
			};
			gangWar.Ai.MarketRequested += delegate
			{
				if (!menu.IsOpen)
				{
					menu.OpenMarket();
				}
			};
			gangWar.Ai.KeeperRequested += delegate
			{
				if (!menu.IsOpen)
				{
					menu.OpenStash();
				}
			};
			ships = new Shipments(gangWar, items);
			menu.Ships = ships;
			items.Traders.SpotAllowed = delegate(Vector3 pos)
			{
				if (!gangWar.Enabled || !gangWar.Map.Loaded)
				{
					return true;
				}
				string text = gangWar.Map.OwnerAt(pos, gangWar.S);
				return string.IsNullOrEmpty(text) || text == gangWar.S.MyGangId;
			};
			Frame.DuringWait = DuringWait;
			Log.Write(string.Format("GSSI {0} started. Menu key {1}, Russian UI: {2}, Gang War: {3}.", "Beta 0.7.0", menuKey, Loc.IsRussian, gangWar.Enabled));
		}
		catch (Exception ex)
		{
			Log.Write("Startup failed: " + ex);
			throw;
		}
	}

	private void OnKeyDown(object sender, KeyEventArgs e)
	{
		if (!ready)
		{
			return;
		}
		if (Dynasty8Site.Active)
		{
			if (e.KeyCode == Keys.Back)
			{

				Dynasty8Site.Back();
				pauseGuardUntil = GSSI.Ui.Ui.Time + 0.6f;
			}
		}
		else
		{
			if ((!menu.IsOpen && !GssiHint.ModWindowOpen && estate.KeyDown(e.KeyCode)) || (menu.IsOpen && GSSI.Ui.Ui.FeedEdit(e)))
			{
				return;
			}
			if (Enum.TryParse<Keys>(gangWar.S.MenuKey, ignoreCase: true, out var result))
			{
				menuKey = result;
			}
			if (e.KeyCode == menuKey)
			{
				if (menu.IsOpen)
				{
					CloseMenu();
				}
				else if (!Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE))
				{
					menu.Open();
				}
				return;
			}
			if (!menu.IsOpen && items.Guitar.Active)
			{
				int num = (int)((e.KeyCode >= Keys.D1 && e.KeyCode <= Keys.D8) ? (e.KeyCode - 49) : ((e.KeyCode >= Keys.NumPad1 && e.KeyCode <= Keys.NumPad8) ? (e.KeyCode - 97) : (Keys.Modifiers | Keys.KeyCode)));
				if (num >= 0)
				{
					items.Guitar.SelectChord(num);
					return;
				}
			}
			if (!menu.IsOpen && gangWar.Enabled && !GssiHint.ModWindowOpen)
			{
				if (e.KeyCode == unloadKey && gangWar.Economy.TryUnload())
				{
					return;
				}
				if (e.KeyCode == graffitiKey && !estate.Inside)
				{
					gangWar.Graffiti.TryPaint();
					return;
				}
				if (e.KeyCode == possessKey && (gangWar.Possession.Active || gangWar.Possession.Available(gangWar.CurrentZone) != 0))
				{
					gangWar.Possession.Toggle(gangWar.CurrentZone);
					return;
				}
			}
			if (!menu.IsOpen && e.KeyCode == possessKey && LiveStream.Live)
			{
				LiveStream.Stop();
				return;
			}
			if (!menu.IsOpen && e.KeyCode == Keys.Tab)
			{
				jobs.TabPressed();
			}
			if (e.KeyCode == inventoryKey)
			{
				if (menu.OnInventory)
				{
					CloseMenu();
				}
				else if (!menu.IsOpen && !Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE))
				{
					menu.OpenInventory();
				}
			}
			else
			{
				if (!menu.IsOpen)
				{
					return;
				}
				switch (e.KeyCode)
				{

				case Keys.Back:
					MenuBack();
					break;
				case Keys.Up:
					GSSI.Ui.Ui.PushNav(Nav.Up);
					break;
				case Keys.Down:
					GSSI.Ui.Ui.PushNav(Nav.Down);
					break;
				case Keys.Left:
					GSSI.Ui.Ui.PushNav(Nav.Left);
					break;
				case Keys.Right:
					GSSI.Ui.Ui.PushNav(Nav.Right);
					break;
				case Keys.Return:
				case Keys.Space:
					GSSI.Ui.Ui.PushNav(Nav.Enter);
					break;
				}
			}
		}
	}

	private void PadTick()
	{
		if (!ready || !Pad.Active || Dynasty8Site.Active || Pad.AnyTyping)
		{
			return;
		}
		Settings s = gangWar.S;
		Pad.MenuKey = s.MenuKey;
		Pad.InventoryKey = s.InventoryKey;
		Pad.UnloadKey = s.UnloadKey;
		Pad.GraffitiKey = s.GraffitiKey;
		Pad.PossessKey = s.PossessKey;
		if (menu.IsOpen)
		{
			if (GSSI.Ui.Ui.EditingId != null)
			{
				return;
			}
			if (Pad.Modifier)
			{
				Pad.BlockShadowed();
				if (Pad.JustPressed(187))
				{
					Key(menuKey);
				}
				else if (Pad.JustPressed(188))
				{
					Key(inventoryKey);
				}
				return;
			}
			if (Pad.Repeat(188))
			{
				Key(Keys.Up);
			}
			if (Pad.Repeat(187))
			{
				Key(Keys.Down);
			}
			if (Pad.Repeat(189))
			{
				Key(Keys.Left);
			}
			if (Pad.Repeat(190))
			{
				Key(Keys.Right);
			}
			if (Pad.JustPressed(201))
			{
				Key(Keys.Return);
			}
			if (Pad.JustPressed(202))
			{
				Key(Keys.Back);
			}
		}
		else
		{
			if (Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE))
			{
				return;
			}
			if (GssiHint.ModWindowOpen)
			{
				return;
			}
			Keys keys = Pad.Combo(menuKey, inventoryKey, unloadKey, graffitiKey, possessKey);
			switch (keys)
			{
			case Keys.H:
				estate.KeyDown(Keys.H);
				break;
			default:
				Key(keys);
				break;
			case Keys.None:
				if (Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, 51))
				{
					estate.KeyDown(Keys.E);
				}
				break;
			}
		}
	}

	private void Key(Keys k)
	{
		OnKeyDown(this, new KeyEventArgs(k));
	}

	private void CloseMenu()
	{
		menu.Close();
		pauseGuardUntil = GSSI.Ui.Ui.Time + 0.6f;
	}

	private void MenuBack()
	{
		bool onHome = menu.OnHome;
		menu.Back();
		if (onHome || !menu.IsOpen)
		{
			pauseGuardUntil = GSSI.Ui.Ui.Time + 0.6f;
		}
	}

	private void RightClickBack()
	{
		if (!menu.IsOpen)
		{
			return;
		}
		bool rmb = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 238) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 25);
		if (!rmb)
		{
			return;
		}
		if (GSSI.Ui.Ui.EditingId != null)
		{
			GSSI.Ui.Ui.EditingId = null;
			Gfx.Sound("BACK");
			return;
		}
		MenuBack();
	}

	private void DuringWait()
	{
		if (!ready || menu == null || (!menu.Visible && GSSI.Ui.Ui.Time >= fireGuardUntil))
		{
			return;
		}
		BlockAttack();
		if (!menu.Visible)
		{
			return;
		}
		BlockGameInput();
		GSSI.Ui.Ui.Passive = true;
		try
		{
			menu.Draw();
		}
		finally
		{
			GSSI.Ui.Ui.Passive = false;
		}
	}

	private static void BlockAttack()
	{
		Function.Call(Hash.DISABLE_PLAYER_FIRING, Game.Player, true);
		int[] array = new int[14]
		{
			24, 25, 69, 70, 92, 114, 140, 141, 142, 143,
			257, 263, 264, 331
		};
		foreach (int num in array)
		{
			Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, num, true);
		}
	}

	private static void BlockGameInput()
	{
		Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
		BlockPause();
	}

	private static void BlockPause()
	{
		Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 199, true);
		Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 200, true);
		Function.Call(Hash.DISABLE_CONTROL_ACTION, 2, 199, true);
		Function.Call(Hash.DISABLE_CONTROL_ACTION, 2, 200, true);
	}
}
