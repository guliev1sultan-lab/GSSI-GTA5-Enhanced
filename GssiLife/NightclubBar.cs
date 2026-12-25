using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal sealed class NightclubBar
{
	internal const float WendyHeading = 92.75f;

	internal const string WendyDict = "anim@amb@nightclub@mini@drinking@bar@drink@idle_a";

	private const string ChampDict = "ANIM@AMB@NIGHTCLUB@MINI@DRINKING@CHAMPAGNE_DRINKING@BASE@";

	private static readonly Vector3[,] ClubSpot = new Vector3[3, 2]
	{
		{
			new Vector3(-1586.9233f, -3011.684f, -77.005005f),
			new Vector3(-1586.9287f, -3013.8984f, -75.005005f)
		},
		{
			new Vector3(-1586.245f, -3016.4172f, -77.005005f),
			new Vector3(-1585.1587f, -3017.2258f, -75.005005f)
		},
		{
			new Vector3(-1575.7935f, -3014.9688f, -80.00592f),
			new Vector3(-1579.3512f, -3014.9224f, -78.00592f)
		}
	};

	private static readonly long[] OwnerPrice = new long[10] { 0L, 0L, 0L, 0L, 0L, 30000L, 50000L, 150000L, 0L, 0L };

	private static readonly string[] Fallback = new string[10] { "Pisswasser", "Водка", "The Mount", "Richard's", "Macbeth", "Шампанское Silver", "Шампанское Gold", "Шампанское Diamond", "", "Cazafortunas" };

	internal static readonly Vector3[,] ArcadeSpot = new Vector3[2, 2]
	{
		{
			new Vector3(2726.2642f, -388.9405f, -49.99991f),
			new Vector3(2727.4976f, -388.9332f, -47.99991f)
		},
		{
			new Vector3(2727.5918f, -387.60245f, -49.99991f),
			new Vector3(2726.2214f, -387.6064f, -47.999912f)
		}
	};

	private readonly Vector3[,] Spot;

	private readonly bool arcade;

	private Vector3[] origins = NightclubWorld.Bars;

	private float[] heads = NightclubWorld.BarHeadings;

	private string[] dicts = NightclubWorld.BarDict;

	private int[] spotMap = new int[3] { 1, 3, 0 };

	private string[] voices = new string[4] { "WFSTEWARDESS", "BTL_CONNIE", "WFSTEWARDESS", "BTL_CONNIE" };

	internal static readonly Vector3 WendyOrigin = new Vector3(2724.525f, -385.669f, -48.7479f);

	private bool greeted;

	private static readonly string[] ShotDict = new string[4] { "anim@amb@nightclub@mini@drinking@bar@drink@one", "anim@amb@nightclub@mini@drinking@bar@drink@two", "anim@amb@nightclub@mini@drinking@bar@drink@three", "anim@amb@nightclub@mini@drinking@bar@drink@four" };

	private static readonly string[] ShotClip = new string[4] { "one", "two", "three", "four" };

	private static readonly string[] ChampProp = new string[3] { "ba_prop_battle_champ_open", "ba_prop_battle_champ_open_02", "ba_prop_battle_champ_open_03" };

	private readonly ObjectPool pool = new ObjectPool();

	private readonly NativeMenu menu = new NativeMenu("BAR MENU");

	private int drinks;

	private int beers;

	private int busyUntil;

	private Prop held;

	private static readonly int[] SpotBartender = new int[3] { 1, 3, 0 };

	private int spot;

	private int servedBy = -1;

	private Ped[] staff;

	internal bool Busy => menu.Visible || Game.GameTime < busyUntil;

	internal NightclubBar(Vector3[,] spots, bool isArcade)
		: this()
	{
		Spot = spots;
		arcade = isArcade;
		if (isArcade)
		{
			origins = new Vector3[1] { WendyOrigin };
			heads = new float[1] { 92.75f };
			dicts = new string[1] { "anim@amb@nightclub@mini@drinking@bar@drink@idle_a" };
			int[] array = new int[2];
			spotMap = array;
			voices = new string[1] { "HS3_WENDY" };
		}
	}

	private void Say(Ped p, int idx, string line)
	{
		if (!(p == null) && p.Exists() && !p.IsDead && idx >= 0 && idx < voices.Length)
		{
			Function.Call(Hash.PLAY_PED_AMBIENT_SPEECH_WITH_VOICE_NATIVE, p.Handle, line, voices[idx], "SPEECH_PARAMS_FORCE_NORMAL", false);
		}
	}

	private static string L(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	internal NightclubBar()
	{
		pool.Add(menu);
		Spot = ClubSpot;
	}

	internal bool Tick(Ped me, PlayerState state, int popularityPercent, Ped[] bartenders, Action save)
	{
		if (menu.Visible)
		{
			pool.Process();
			MenuWheel.Tick(pool);
			return true;
		}
		if (Game.GameTime < busyUntil)
		{
			return true;
		}
		if (held != null && held.Exists())
		{
			held.Delete();
			held = null;
		}
		if (servedBy >= 0 && staff != null && servedBy < staff.Length && staff[servedBy] != null && staff[servedBy].Exists())
		{
			staff[servedBy].Task.PlayAnimation(dicts[servedBy], "idle_a_bartender", 4f, -1, AnimationFlags.Loop);
			staff[servedBy].IsPositionFrozen = true;
		}
		servedBy = -1;
		if (me.IsInVehicle())
		{
			return false;
		}
		bool flag = false;
		for (int i = 0; i < Spot.GetLength(0); i++)
		{
			if (flag)
			{
				break;
			}
			flag = Function.Call<bool>(Hash.IS_ENTITY_IN_ANGLED_AREA, me.Handle, Spot[i, 0].X, Spot[i, 0].Y, Spot[i, 0].Z, Spot[i, 1].X, Spot[i, 1].Y, Spot[i, 1].Z, 2f, false, true, 0);
			if (flag)
			{
				spot = i;
			}
		}
		staff = bartenders;
		Ped ped = ((bartenders != null && spotMap[Math.Min(spot, spotMap.Length - 1)] < bartenders.Length) ? bartenders[spotMap[Math.Min(spot, spotMap.Length - 1)]] : null);
		if (!flag)
		{
			greeted = false;
			return false;
		}
		if (!greeted)
		{
			greeted = true;
			Say(ped, spotMap[Math.Min(spot, spotMap.Length - 1)], "BARTENDER_GREET");
		}
		Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, "CLU_BAR_PROMPT");
		Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, false, -1);
		if (!Game.IsControlJustPressed(Control.Context))
		{
			return true;
		}
		Say(ped, spotMap[Math.Min(spot, spotMap.Length - 1)], "CHOOSE_DRINK");
		Open(me, state, popularityPercent, ped, save);
		return true;
	}

	private void Open(Ped me, PlayerState state, int pop, Ped bartender, Action save)
	{
		menu.Clear();
		menu.BannerText.Text = L("BAR_MENU_TITLE", "BAR MENU");
		int num = Stored(state);
		for (int j = 0; j < (arcade ? 10 : 8); j++)
		{
			if (j != 8)
			{
				string text = null;
				if (Game.Player.Money < OwnerPrice[j])
				{
					text = "BAR_DESC_2";
				}
				if (j >= 5 && drinks >= 3)
				{
					text = "BAR_DESC_3";
				}
				if (!arcade && (j == 3 || j == 6) && pop < 31)
				{
					text = "NO_STOCK_5";
				}
				if (!arcade && (j == 4 || j == 7) && pop < 61)
				{
					text = "NO_STOCK_5";
				}
				if (j == 0 && num >= 10)
				{
					text = "BAR_DESC_4";
				}
				NativeItem nativeItem = new NativeItem(L("BAR_DRINK_" + (j + 1), Fallback[j]), L(text ?? ((j == 0) ? "BAR_DESC_5" : "BAR_DESC_1"), ""), (OwnerPrice[j] > 0) ? ("$" + OwnerPrice[j].ToString("N0")) : L("STORE_FREE_PRICE", "БЕСПЛАТНО"));
				nativeItem.Enabled = text == null;
				int i = j;
				nativeItem.Activated += delegate
				{
					menu.Visible = false;
					Serve(me, state, i, bartender, save);
				};
				menu.Add(nativeItem);
			}
		}
		menu.Visible = true;
	}

	private static int Stored(PlayerState s)
	{
		string value;
		int result;
		return (s.Data.TryGetValue("club.bar.beers", out value) && int.TryParse(value, out result)) ? result : 0;
	}

	private void Serve(Ped me, PlayerState state, int drink, Ped bartender, Action save)
	{
		if (OwnerPrice[drink] > 0)
		{
			Game.Player.Money -= (int)OwnerPrice[drink];
		}
		if (drink == 0)
		{
			Say(bartender, spotMap[Math.Min(spot, spotMap.Length - 1)], "SERVE_DRINK_BEER");
			state.Data["club.bar.beers"] = (Stored(state) + 1).ToString();
			try
			{
				save();
			}
			catch
			{
			}
			Notification.PostTicker(L("BAR_DRINK_1", "Pisswasser") + " +1 (" + Stored(state) + "/10)", isImportant: true);
			return;
		}
		string text;
		string text2;
		string name;
		if (drink >= 5 && drink <= 7)
		{
			text = "ANIM@AMB@NIGHTCLUB@MINI@DRINKING@CHAMPAGNE_DRINKING@BASE@";
			text2 = "base";
			name = ChampProp[drink - 5];
		}
		else
		{
			int num = Math.Min(3, drinks);
			text = ShotDict[num];
			text2 = ShotClip[num];
			name = "ba_prop_battle_shot_glass_01";
		}
		Function.Call(Hash.REQUEST_ANIM_DICT, text);
		int num2 = Game.GameTime + 2000;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, text) && Game.GameTime < num2)
		{
			Script.Yield();
		}
		string text3 = (Has(text, text2 + "_player") ? (text2 + "_player") : text2);
		float num3 = Function.Call<float>(Hash.GET_ANIM_DURATION, text, text3);
		if (num3 <= 0f)
		{
			num3 = 5f;
		}
		Model model = new Model(name);
		if (model.Request(2000))
		{
			held = World.CreateProp(model, me.Position, dynamic: false, placeOnGround: false);
			model.MarkAsNoLongerNeeded();
			if (held != null)
			{
				Function.Call(Hash.ATTACH_ENTITY_TO_ENTITY, held.Handle, me.Handle, Function.Call<int>(Hash.GET_PED_BONE_INDEX, me.Handle, 28422), 0f, 0f, 0f, 0f, 0f, 0f, true, true, false, false, 2, true);
			}
		}
		int num4 = spotMap[Math.Min(spot, spotMap.Length - 1)];
		Say(bartender, num4, (drink >= 5 && drink <= 7) ? "SERVE_DRINK_CHAMP" : ((drink == 0) ? "SERVE_DRINK_BEER" : "SERVE_DRINK_SHOT"));
		if ((drink < 5 || drink == 9) && bartender != null && bartender.Exists() && Has(text, text2 + "_bartender"))
		{
			Vector3 vector = origins[num4];
			int num5 = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, vector.X, vector.Y, vector.Z, 0f, 0f, heads[num4], 2);
			bartender.IsPositionFrozen = false;
			servedBy = num4;
			Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, me.Handle, num5, text, text3, 4f, -4f, 0, 0, 1000f, 0);
			Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, bartender.Handle, num5, text, text2 + "_bartender", 4f, -4f, 0, 0, 1000f, 0);
		}
		else
		{
			me.Task.PlayAnimation(text, text3, 4f, (int)(num3 * 1000f), AnimationFlags.None);
		}
		busyUntil = Game.GameTime + (int)(num3 * 1000f) + 300;
		drinks++;
		if (drinks >= 3)
		{
			Function.Call(Hash.REQUEST_CLIP_SET, "move_m@drunk@moderatedrunk");
			Function.Call(Hash.SET_PED_MOVEMENT_CLIPSET, me.Handle, "move_m@drunk@moderatedrunk", 1f);
			Function.Call(Hash.SHAKE_GAMEPLAY_CAM, "DRUNK_SHAKE", Math.Min(1f, 0.3f * (float)(drinks - 2)));
		}
		GssiLog.Write("club bar: drink " + drink + " (" + drinks + " this visit)");
	}

	private static bool Has(string dict, string clip)
	{
		return Function.Call<float>(Hash.GET_ANIM_DURATION, dict, clip) > 0f;
	}

	internal void Reset(Ped me)
	{
		menu.Visible = false;
		if (held != null && held.Exists())
		{
			held.Delete();
		}
		held = null;
		if (drinks >= 3 && me != null && me.Exists())
		{
			Function.Call(Hash.RESET_PED_MOVEMENT_CLIPSET, me.Handle, 1f);
			Function.Call(Hash.STOP_GAMEPLAY_CAM_SHAKING, false);
		}
		drinks = 0;
	}
}
