using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal sealed class AgencyWorld
{
	private sealed class Person
	{
		internal string Model;

		internal string Dict;

		internal string Clip;

		internal string Voice;

		internal Vector3 Off;

		internal float Rel;

		internal string[] Idles;

		internal Ped Ped;

		internal bool Near;

		internal int NextIdle;
	}

	private const string ChopPet = "anim@scripted@player@fix_chop_petting@heeled@";

	private const string ChopKennel = "creatures@rottweiler@amb@sleep_in_kennel@";

	private const string ChopRest = "anim@scripted@player@fix_chop_resting@heeled@";

	private static readonly Vector3[] Base = new Vector3[4]
	{
		new Vector3(-589.4757f, -716.52594f, 112.00506f),
		new Vector3(-1003.911f, -759.604f, 60.89419f),
		new Vector3(-1020.2864f, -427.30176f, 62.861137f),
		new Vector3(384.814f, -60.727f, 102.363f)
	};

	private static readonly float[] Head = new float[4] { 89.85f, 0f, -63.05f, -110f };

	private readonly List<Person> people = new List<Person>();

	private readonly List<Blip> blips = new List<Blip>();

	private readonly Random rng = new Random();

	private readonly ChairSeat chair = new ChairSeat("ex_prop_offchair_exec_04", "anim@scripted@player@fix_agy_ig6_office_chair_entry@male@");

	private readonly AgencyScreen screen = new AgencyScreen();

	private readonly GunLocker locker;

	private readonly Cctv cctv = new Cctv();

	private readonly InteriorLife life = new InteriorLife();

	private readonly LoungeSeats officeSeats = new LoungeSeats();

	private readonly LoungeSeats clubSeats = new LoungeSeats();

	private static readonly float[][] SeatRow = new float[25][]
	{
		new float[5] { 6.82983f, -6.11058f, 0f, 325f, 1f },
		new float[5] { 6.76825f, -8.49972f, 0f, 216.92f, 2f },
		new float[5] { 2.18689f, 2.62849f, 0f, 41f, 1f },
		new float[5] { 2.99902f, -0.187584f, 0f, 134f, 2f },
		new float[5] { 2.54896f, 0.35308f, 0f, 134f, 1f },
		new float[5] { 2.00586f, 0.859912f, 0f, 134f, 1f },
		new float[5] { 2.29356f, 10.3028f, 3.799f, 266.24f, 1f },
		new float[5] { 2.31938f, 9.64707f, 3.799f, 267.24f, 1f },
		new float[5] { 2.32215f, 8.9436f, 3.799f, 265.52002f, 2f },
		new float[5] { 1.06633f, 7.51704f, 3.799f, 210f, 1f },
		new float[5] { 2.63443f, 0.211807f, 3.799f, 138f, 2f },
		new float[5] { 1.58678f, 1.22775f, 3.799f, 134f, 2f },
		new float[5] { 2.09373f, 0.747148f, 3.799f, 135f, 1f },
		new float[5] { 4.57492f, 0.546689f, 3.799f, 210f, 1f },
		new float[5] { 3.43708f, -4.35296f, 3.799f, 0.8f, 2f },
		null,
		new float[5] { 4.91477f, -4.31954f, 3.799f, 0.8f, 1f },
		new float[5] { 6.35365f, -5.65603f, 3.799f, 300f, 1f },
		null,
		null,
		null,
		null,
		null,
		null,
		new float[5] { -0.509708f, 10.7127f, 3.799f, 318f, 1f }
	};

	private static readonly Vector3[] CamOff = new Vector3[7]
	{
		new Vector3(-17.8413f, 3.5906f, 3.4447f),
		new Vector3(26.4649f, 13.695f, 3.3607f),
		new Vector3(-7.9805f, -17.5058f, 3.4f),
		new Vector3(13.3532f, -23.2288f, -0.9718f),
		new Vector3(43.0048f, -9.8186f, 3.2387f),
		new Vector3(17.1453f, 1.4168f, -12.2117f),
		new Vector3(18.2462f, 10.5168f, -12.1095f)
	};

	private static readonly Vector2[] CamRot = new Vector2[7]
	{
		new Vector2(-15.3855f, 22.0905f),
		new Vector2(-17.0566f, 126.1757f),
		new Vector2(-14.7148f, 273.5651f),
		new Vector2(-16.4379f, 120.2207f),
		new Vector2(-19.5355f, 190.2631f),
		new Vector2(-17.4765f, 15.262f),
		new Vector2(-22.3494f, 4.569f)
	};

	private static readonly string[] CamDetail = new string[7] { "MS_CCTV_D", "MS_CCTV_D2", "MS_CCTV_D3", "MS_CCTV_D4", "MS_CCTV_D5", "MS_CCTV_D6", "MS_CCTV_D7" };

	private bool hasArmory;

	private readonly NativeMenu services;

	internal bool LeaveForSuv;

	internal bool LeaveForGarage;

	private readonly NativeItem pv;

	private static readonly Vector3 LockerA = new Vector3(-8.70875f, -10.168f, 8.59995f);

	private static readonly Vector3 LockerB = new Vector3(-7.3276f, -10.1929f, 10.34995f);

	private Ped chop;

	private int chopSpot;

	private bool chopAwake;

	private int chopPet;

	private int loc = -1;

	private int layout;

	private int nextLook;

	private int fadeAt;

	private bool seated;

	private static readonly string[] PaIdle = new string[5] { "pa_base", "pa_idle_a", "pa_idle_b", "pa_idle_c", "pa_idle_d" };

	private static readonly string[] ImaniIdle = new string[8] { "BASE_IMANI", "IDLE_01_IMANI", "IDLE_02_IMANI", "IDLE_03_IMANI", "IDLE_04_IMANI", "IDLE_05_IMANI", "IDLE_06_IMANI", "IDLE_07_IMANI" };

	private static readonly Vector3[] ChopOff = new Vector3[9]
	{
		Vector3.Zero,
		Vector3.Zero,
		new Vector3(-4.0129f, 12.8278f, 4.236f),
		new Vector3(0.23f, 6.8558f, 4.236f),
		new Vector3(-5.4298f, 8.0539f, 9.036f),
		new Vector3(-6.969f, -1.2519f, 8.8058f),
		new Vector3(6.371f, 4.3681f, 8.84f),
		new Vector3(8.97f, -8.2719f, 9.1058f),
		new Vector3(-4.55f, 7.2713f, 4.185f)
	};

	private static readonly float[] ChopRel = new float[9] { 0f, 0f, 247.68f, 50f, 18.75f, 270f, 106.1f, 330f, 286.68f };

	internal bool ScreenOpen => screen.Active || seated;

	internal static Vector3 At(int loc, float x, float y, float z)
	{
		return Function.Call<Vector3>(Hash.GET_OFFSET_FROM_COORD_AND_HEADING_IN_WORLD_COORDS, Base[loc].X, Base[loc].Y, Base[loc].Z, Head[loc], x, y, z);
	}

	internal static float H(int loc, float rel)
	{
		float num;
		for (num = Head[loc] + rel; num < 0f; num += 360f)
		{
		}
		while (num >= 360f)
		{
			num -= 360f;
		}
		return num;
	}

	internal AgencyWorld(ObjectPool pool)
	{
		locker = new GunLocker(pool);
		services = new NativeMenu("", L("FIX_REC_MENU_T", "УСЛУГИ АГЕНТСТВА"));
		pool.Add(services);
		pv = new NativeItem(L("FIX_REC_MENU_0", "Выехать на своей машине"), L("FIX_REC_MENU_0_D", "Выехать из агентства на своей машине."));
		NativeItem nativeItem = pv;
		EventHandler value = delegate
		{
			services.Visible = false;
			LeaveForGarage = true;
		};
		nativeItem.Activated += value;
		NativeItem item = new NativeItem(L("FIX_REC_MENU_1", "Улететь на вертолёте"), L("FIX_REC_MENU_1_D", "Покинуть агентство на вертолёте."))
		{
			Enabled = false
		};
		NativeItem nativeItem2 = new NativeItem(L("FIX_REC_MENU_2", "Служба SUV"), L("FIX_REC_MENU_2_D", "Поехать на машине агентства."));
		nativeItem2.Activated += delegate
		{
			services.Visible = false;
			LeaveForSuv = true;
		};
		services.Add(pv);
		services.Add(item);
		services.Add(nativeItem2);
	}

	private static string L(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private static void DeskSpot(int who, int lay, out Vector3 off, out float rel, out bool lean)
	{
		Vector3[] array = new Vector3[7]
		{
			new Vector3(-6.4989f, 2.0799f, 9.09f),
			new Vector3(-6.417f, 4.1655f, 9.1f),
			new Vector3(-8.4519f, 4.1221f, 9.09f),
			new Vector3(-8.536f, -2.5734f, 9.09f),
			new Vector3(-6.492f, -2.591f, 9.09f),
			new Vector3(-0.5727f, 5.2458f, 9.58f),
			new Vector3(-4.474f, -4.375f, 9.58f)
		};
		float[] array2 = new float[7] { 352.15f, 177.95f, 177.95f, 5f, 356.45f, 90.98f, 274.65f };
		int[] array3 = new int[16]
		{
			0, 0, 1, 1, 2, 2, 3, 3, 4, 4,
			5, 5, 5, 6, 6, 6
		};
		int[] array4 = new int[16]
		{
			5, 5, 6, 6, 0, 0, 1, 1, 2, 2,
			3, 3, 3, 4, 4, 4
		};
		int num = ((who == 0) ? array3 : array4)[Math.Max(0, Math.Min(15, lay))];
		off = array[num];
		rel = array2[num];
		lean = num >= 5;
	}

	private void Add(string model, Vector3 off, float rel, string dict, string clip, string[] idles, string voice)
	{
		people.Add(new Person
		{
			Model = model,
			Off = off,
			Rel = rel,
			Dict = dict,
			Clip = clip,
			Idles = idles,
			Voice = voice,
			NextIdle = Game.GameTime + 20000 + rng.Next(20000)
		});
	}

	private void Build(PlayerState s, BusinessState b, bool quarters)
	{
		people.Clear();
		layout = rng.Next(16);
		int num = AgencyCore.Completed(s, b);
		if (num > 0)
		{
			Add("A_F_Y_Business_04", new Vector3(5.859f, 5.9914f, 0.585f), 15.095f, "anim@amb@office@pa@female@", "pa_base", PaIdle, null);
			DeskSpot(0, layout, out var off, out var rel, out var lean);
			Add("A_F_Y_SouCent_02", off, rel, lean ? "amb@world_human_leaning@female@wall@back@mobile@base" : "anim@amb@prop_human_seat_computer@female@base", lean ? "BASE" : "BASE", null, null);
			DeskSpot(1, layout, out off, out rel, out lean);
			Add("S_M_M_StudioAssist_02", off, rel, lean ? "amb@world_human_leaning@male@wall@back@mobile@base" : "anim@amb@prop_human_seat_computer@male@base", "BASE", null, null);
		}
		Add("IG_Imani", new Vector3(-7.3487f, -0.3719f, 8.6058f), 0f, "anim@scripted@freemode_npc@fix_agy_ig3_imani@", "BASE_IMANI", ImaniIdle, "FIX_IMANI");
		Add("IG_Security_A", new Vector3(9.119f, 2.6278f, 0.615f), 317.205f, "anim@amb@office@pa@male@", "pa_base", PaIdle, "FIX_SECURE1");
		if (num > 4)
		{
			bool flag = layout % 2 == 0;
			Add("S_M_M_HighSec_05", flag ? new Vector3(2.263f, 4.1013f, 4.805f) : new Vector3(3.073f, -1.3787f, 0.9948f), flag ? 318.08f : 228.38f, "amb@world_human_leaning@male@wall@back@texting@base", "BASE", null, null);
		}
		if (num > 9)
		{
			bool flag2 = layout % 4 < 2;
			Add("S_M_M_HighSec_05", flag2 ? new Vector3(10.803f, -7.2787f, 0.995f) : new Vector3(-1.457f, -16.2687f, 4.785f), flag2 ? 268.28f : 207.18f, "amb@world_human_stand_mobile@male@standing@call@idle_a", "idle_a", null, null);
		}
		if (num > 24)
		{
			bool flag3 = layout % 8 < 4;
			Add("S_M_M_HighSec_05", flag3 ? new Vector3(2.923f, 8.2713f, 0.175f) : new Vector3(9.093f, -5.9987f, 3.795f), flag3 ? 263.68f : 92.18f, flag3 ? "amb@world_human_leaning@male@wall@back@mobile@base" : "anim@amb@yacht@rail@standing@male@variant_01@", flag3 ? "BASE" : "base", null, null);
		}
		if (num > 49)
		{
			bool flag3 = layout < 8;
			Add("S_M_M_HighSec_05", flag3 ? new Vector3(0.353f, 0.0113f, 4.795f) : new Vector3(1.703f, -1.1887f, 4.795f), flag3 ? 311.98f : 160f, "amb@world_human_drinking@coffee@male@idle_a", "idle_a", null, null);
		}
		chopSpot = 0;
		if (rng.Next(100) < ((num > 0) ? 40 : 100))
		{
			if (quarters)
			{
				chopSpot = ((layout <= 3) ? 2 : ((layout <= 6) ? 5 : ((layout <= 9) ? 6 : ((layout <= 12) ? 7 : 8))));
			}
			else
			{
				chopSpot = ((layout <= 5) ? 2 : ((layout <= 10) ? 5 : 8));
			}
		}
	}

	private static Ped Spawn(string model, Vector3 at, float h)
	{
		Model model2 = new Model(model);
		if (!model2.IsInCdImage || !model2.Request(3000))
		{
			GssiLog.Write("agency ped model missing " + model);
			return null;
		}
		Ped ped = World.CreatePed(model2, at, h);
		model2.MarkAsNoLongerNeeded();
		if (ped == null)
		{
			return null;
		}
		ped.IsPersistent = true;
		ped.BlockPermanentEvents = true;
		ped.IsInvincible = true;
		ped.CanRagdoll = false;
		ped.PositionNoOffset = at;
		ped.Heading = h;
		ped.IsPositionFrozen = true;
		return ped;
	}

	private static void Play(Ped p, string dict, string clip, bool loop)
	{
		Function.Call(Hash.REQUEST_ANIM_DICT, dict);
		int num = Game.GameTime + 1500;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict) && Game.GameTime < num)
		{
			Script.Yield();
		}
		p.Task.PlayAnimation(dict, clip, 8f, -8f, -1, loop ? AnimationFlags.Loop : AnimationFlags.None, 0f);
	}

	private void Blip(Vector3 at, int sprite, string label, string fallback, BlipColor color)
	{
		Blip blip = BlipReg.Make(at);
		blip.Sprite = (BlipSprite)sprite;
		blip.Color = color;
		blip.Scale = 0.8f;
		blip.IsShortRange = true;
		blip.Name = L(label, fallback);
		blips.Add(blip);
	}

	internal void Enter(PlayerState s, BusinessState b, bool armory, bool quarters)
	{
		Clear();
		loc = Math.Max(0, Math.Min(3, b.Location));
		hasArmory = armory;
		Build(s, b, quarters);
		BusinessKit.PurgeModelNear(new string[2] { "IG_Imani", "IG_Security_A" }, At(loc, 0f, 0f, 0f), 60f);
		foreach (Person person in people)
		{
			person.Ped = Spawn(person.Model, At(loc, person.Off.X, person.Off.Y, person.Off.Z), H(loc, person.Rel));
			if (person.Ped != null)
			{
				Play(person.Ped, person.Dict, person.Clip, loop: true);
			}
		}
		if (chopSpot > 0)
		{
			Model model = new Model("A_C_Chop_02");
			if (!model.IsInCdImage)
			{
				model = new Model("A_C_Chop");
			}
			if (model.IsInCdImage && model.Request(3000))
			{
				Vector3 vector = ChopOff[chopSpot] + new Vector3(-0.4f, 0f, 0f);
				chop = World.CreatePed(model, At(loc, vector.X, vector.Y, vector.Z), H(loc, ChopRel[chopSpot]));
				model.MarkAsNoLongerNeeded();
				if (chop != null)
				{
					chop.IsPersistent = true;
					chop.BlockPermanentEvents = true;
					chop.IsInvincible = true;
					chop.IsPositionFrozen = true;
					Function.Call(Hash.SET_ENTITY_COLLISION, chop.Handle, false, false);
					Function.Call(Hash.SET_PED_COMPONENT_VARIATION, chop.Handle, 3, 0, 1, 0);
					if (chopSpot >= 5 && chopSpot <= 7)
					{
						Play(chop, "creatures@rottweiler@amb@sleep_in_kennel@", "sleep_in_kennel", loop: true);
					}
					else if (chopSpot == 8)
					{
						Play(chop, "anim@scripted@player@fix_chop_resting@heeled@", "base_sleeping_idle_chop", loop: true);
					}
					else
					{
						Play(chop, "anim@scripted@player@fix_chop_petting@heeled@", "base_chop", loop: true);
					}
				}
			}
		}
		Blip(At(loc, 8.6699f, 1.812f, 1.7951f), 682, "FIX_REC_BLIP", "Услуги агентства", BlipColor.White);
		Blip(At(loc, 3.7436f, -9.1654f, 5.592f), 521, "FHQ_PC_BLP", "Сеть агентства", BlipColor.White);
		Blip(At(loc, 1.45f, -11.534f, 4.8638f), 814, "FHQ_SAFE", "Сейф", (BusinessBank.SafeOf(b.Id) > 0) ? BlipColor.Green : BlipColor.White);
		if (armory)
		{
			Blip(At(loc, -5.1663f, -7.5814f, 9.0001f), 110, "FHQ_BLP_ARMORY", "Офицер снабжения", BlipColor.White);
		}
		List<Vector3> list = new List<Vector3>();
		List<float> list2 = new List<float>();
		List<int> list3 = new List<int>();
		List<Vector3> list4 = new List<Vector3>();
		List<float> list5 = new List<float>();
		List<int> list6 = new List<int>();
		for (int i = 0; i < SeatRow.Length; i++)
		{
			float[] array = SeatRow[i];
			if (array != null)
			{
				Vector3 item = At(loc, array[0], array[1], array[2]);
				if (array[4] == 2f)
				{
					list4.Add(item);
					list5.Add(H(loc, array[3]));
					list6.Add(100 + i);
				}
				else
				{
					list.Add(item);
					list2.Add(H(loc, array[3]));
					list3.Add(100 + i);
				}
			}
		}
		officeSeats.PlaceAs(clubhouse: false, list, list2, list3);
		clubSeats.PlaceAs(clubhouse: true, list4, list5, list6);
		InteriorLifeSpots.StartAgency(life, loc, layout, AgencyCore.Completed(s, b), list, list2, list4, list5);
		Vector3 at = At(loc, 3.8328f, -10.2243f, 4.4118f);
		Function.Call(Hash.CREATE_MODEL_HIDE, at.X, at.Y, at.Z, 1.5f, Game.GenerateHash("ex_prop_offchair_exec_04"), true);
		chair.PlaceExact(at, H(loc, 138.1f));
		GssiLog.Write("agency inside loc " + loc + " layout " + layout + " people " + people.Count + " chop " + chopSpot);
	}

	private void Speak(Person p, string line)
	{
		if (p.Ped != null && p.Ped.Exists() && p.Voice != null)
		{
			Function.Call(Hash.PLAY_PED_AMBIENT_SPEECH_WITH_VOICE_NATIVE, p.Ped.Handle, line, p.Voice, "SPEECH_PARAMS_FORCE_NORMAL", false);
		}
	}

	internal bool Tick(PlayerState s, BusinessState b, Ped me, Action save, Func<int, bool> startContract)
	{
		if (loc < 0)
		{
			return false;
		}
		life.Tick(me);
		int gameTime = Game.GameTime;
		if (locker.Visible || services.Visible)
		{
			return true;
		}
		if (cctv.Active)
		{
			cctv.Tick();
			return true;
		}
		if (officeSeats.Tick(me, menuOpen: false) || clubSeats.Tick(me, menuOpen: false))
		{
			return true;
		}
		if (screen.Active)
		{
			screen.Tick();
			if (!screen.Active)
			{
				chair.StandUp(me);
				seated = false;
			}
			return true;
		}
		foreach (Person person in people)
		{
			if (person.Ped == null || !person.Ped.Exists())
			{
				continue;
			}
			float num = me.Position.DistanceTo(person.Ped.Position);
			if (!person.Near && num < 4f)
			{
				person.Near = true;
				Speak(person, (rng.Next(2) == 0) ? "GREET_OWNER" : "HOWSITGOING_OWNER");
				person.NextIdle = gameTime + 20000 + rng.Next(20000);
			}
			else if (person.Near && num > 8f)
			{
				person.Near = false;
				Speak(person, "BYE_OWNER");
			}
			else if (person.Near && gameTime >= person.NextIdle)
			{
				person.NextIdle = gameTime + 25000 + rng.Next(20000);
				int num2 = rng.Next(3);
				Speak(person, (num2 == 1 && chop != null) ? "COMMENT_CHOP" : ((num2 == 2 && person.Voice == "FIX_SECURE1") ? "COMMENT_IMANI" : "IDLE_OWNER"));
				if (person.Idles != null)
				{
					Play(person.Ped, person.Dict, person.Idles[rng.Next(person.Idles.Length)], loop: false);
				}
			}
			if (person.Idles != null && !Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM, person.Ped.Handle, person.Dict, person.Clip, 3) && !IsPlayingIdle(person))
			{
				Play(person.Ped, person.Dict, person.Clip, loop: true);
			}
		}
		TickChop(me);
		if (me.IsInVehicle())
		{
			return false;
		}
		if (hasArmory && Function.Call<bool>(Hash.IS_ENTITY_IN_ANGLED_AREA, me.Handle, At(loc, LockerA.X, LockerA.Y, LockerA.Z).X, At(loc, LockerA.X, LockerA.Y, LockerA.Z).Y, At(loc, LockerA.X, LockerA.Y, LockerA.Z).Z, At(loc, LockerB.X, LockerB.Y, LockerB.Z).X, At(loc, LockerB.X, LockerB.Y, LockerB.Z).Y, At(loc, LockerB.X, LockerB.Y, LockerB.Z).Z, 1f, false, true, 0))
		{
			GssiHint.Frame(L("OF_VAULT_MENU", "~INPUT_CONTEXT~ Настроить набор оружия"));
			if (Game.IsControlJustPressed(Control.Context))
			{
				me.Task.AchieveHeading(H(loc, 180f));
				locker.Open(s, save);
				return true;
			}
		}
		if (cctv.Prompt(me, At(loc, -9.12275f, 1.80637f, 8.60001f), At(loc, -7.47049f, 1.80492f, 10.6f), 1.25f))
		{
			Cctv.Point[] array = new Cctv.Point[7];
			for (int i = 0; i < 7; i++)
			{
				ref Cctv.Point reference = ref array[i];
				reference = new Cctv.Point(At(loc, CamOff[i].X, CamOff[i].Y, CamOff[i].Z), new Vector3(CamRot[i].X, 0f, H(loc, CamRot[i].Y)), "FHQ_CCTV_" + (i + 1), CamDetail[i]);
			}
			cctv.Start(array);
			return true;
		}
		if (me.Position.DistanceTo(At(loc, 8.6699f, 1.812f, 1.7951f)) < 2f)
		{
			GssiHint.Frame(L("FIX_REC_MENU_PR", "~INPUT_CONTEXT~ Услуги агентства"));
			if (Game.IsControlJustPressed(Control.Context))
			{
				bool flag = AgencyGarage.Count(s, b) > 0;
				pv.Enabled = flag;
				pv.Description = (flag ? L("FIX_REC_MENU_0_D", "Выехать из агентства на своей машине.") : L("FIX_REC_NO_PV", "В гараже агентства нет машин."));
				services.Visible = true;
				return true;
			}
		}
		Vector3 position = At(loc, 3.8328f, -10.2243f, 4.4118f);
		if (me.Position.DistanceTo(position) < 1.4f)
		{
			GssiHint.Frame(L("MPJAC_SIT", "~INPUT_CONTEXT~ Сесть"));
			if (Game.IsControlJustPressed(Control.Context))
			{
				seated = chair.Sit(me);
				screen.Open(s, b, save, startContract);
				if (!screen.Active)
				{
					chair.StandUp(me);
					seated = false;
				}
				return true;
			}
		}
		return false;
	}

	private static bool IsPlayingIdle(Person p)
	{
		string[] idles = p.Idles;
		foreach (string text in idles)
		{
			if (Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM, p.Ped.Handle, p.Dict, text, 3))
			{
				return true;
			}
		}
		return false;
	}

	private void TickChop(Ped me)
	{
		if (chop == null || !chop.Exists())
		{
			return;
		}
		float num = me.Position.DistanceTo(chop.Position);
		if (chopSpot == 8)
		{
			if (!chopAwake && num < 3.5f)
			{
				chopAwake = true;
				Play(chop, "anim@scripted@player@fix_chop_resting@heeled@", "sleep_to_awake_chop", loop: false);
			}
			else if (chopAwake && num > 6f)
			{
				chopAwake = false;
				Play(chop, "anim@scripted@player@fix_chop_resting@heeled@", "back_to_sleep_chop", loop: false);
			}
			if (chopAwake && !Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM, chop.Handle, "anim@scripted@player@fix_chop_resting@heeled@", "sleep_to_awake_chop", 3) && !Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM, chop.Handle, "anim@scripted@player@fix_chop_resting@heeled@", "panting_chop", 3))
			{
				Play(chop, "anim@scripted@player@fix_chop_resting@heeled@", "panting_chop", loop: true);
			}
			if (!chopAwake && !Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM, chop.Handle, "anim@scripted@player@fix_chop_resting@heeled@", "back_to_sleep_chop", 3) && !Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM, chop.Handle, "anim@scripted@player@fix_chop_resting@heeled@", "base_sleeping_idle_chop", 3))
			{
				Play(chop, "anim@scripted@player@fix_chop_resting@heeled@", "base_sleeping_idle_chop", loop: true);
			}
		}
		else
		{
			if (chopSpot < 2 || chopSpot > 4 || me.IsInVehicle())
			{
				return;
			}
			if (num < 1.8f && Game.GameTime >= chopPet)
			{
				GssiHint.Frame(L("FIX_CHOP_INT", "~INPUT_SCRIPT_RUP~ Погладить Чопа"));
				if (Game.IsControlJustPressed(Control.ScriptRUp))
				{
					chopPet = Game.GameTime + 6000;
					Play(chop, "anim@scripted@player@fix_chop_petting@heeled@", "enter_chop", loop: false);
					me.Task.TurnTo(chop, 800);
				}
			}
			if (Game.GameTime > chopPet - 1000 && !Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM, chop.Handle, "anim@scripted@player@fix_chop_petting@heeled@", "base_chop", 3) && !Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM, chop.Handle, "anim@scripted@player@fix_chop_petting@heeled@", "enter_chop", 3))
			{
				Play(chop, "anim@scripted@player@fix_chop_petting@heeled@", "base_chop", loop: true);
			}
		}
	}

	internal void Clear()
	{
		screen.Close();
		locker.Close();
		life.Stop();
		officeSeats.Remove();
		clubSeats.Remove();
		services.Visible = false;
		if (cctv.Active)
		{
			cctv.Stop();
		}
		if (seated)
		{
			chair.Abort();
			seated = false;
		}
		chair.Remove();
		foreach (Person person in people)
		{
			if (person.Ped != null && person.Ped.Exists())
			{
				person.Ped.Delete();
			}
		}
		people.Clear();
		if (chop != null && chop.Exists())
		{
			chop.Delete();
		}
		chop = null;
		chopAwake = false;
		foreach (Blip blip in blips)
		{
			if (blip != null && blip.Exists())
			{
				blip.Delete();
			}
		}
		blips.Clear();
		if (loc >= 0)
		{
			Vector3 vector = At(loc, 3.8328f, -10.2243f, 4.4118f);
			Function.Call(Hash.REMOVE_MODEL_HIDE, vector.X, vector.Y, vector.Z, 1.5f, Game.GenerateHash("ex_prop_offchair_exec_04"), false);
		}
		loc = -1;
	}
}
