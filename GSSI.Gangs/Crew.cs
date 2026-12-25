using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Items;
using GSSI.Ui;

namespace GSSI.Gangs;

public class Crew
{
	private class Call
	{
		public Friend Friend;

		public Ped Ped;

		public float Since;
	}

	public const int MaxLevel = 10;

	public const int XpPerLevel = 100;

	public const int MaxLives = 3;

	public const int MaxRoster = 40;

	private const string FileName = "crew.json";

	public static readonly string[] Perks = new string[25]
	{
		"sharp", "tough", "runner", "vest", "shotgun", "uzi", "deagle", "carbine", "machete", "brawler",
		"molotov", "grenades", "chatty", "silent", "smoker", "dancer", "lucky", "medic", "driver", "trophy",
		"tagger", "student", "nightowl", "cheerful", "heavy"
	};

	private static readonly string[] MaleFirst = new string[16]
	{
		"Andre", "Marcus", "Luis", "Tony", "Darius", "Rico", "Jamal", "Eddie", "Victor", "Sal",
		"Kenny", "Omar", "Trey", "Manny", "Jay", "Dre"
	};

	private static readonly string[] FemaleFirst = new string[14]
	{
		"Keisha", "Maria", "Tanya", "Rosa", "Jasmine", "Lena", "Carmen", "Destiny", "Nikki", "Ana",
		"Brianna", "Gloria", "Monique", "Selena"
	};

	private static readonly string[] Lasts = new string[16]
	{
		"Johnson", "Ortiz", "Brooks", "Reyes", "Turner", "Vega", "Carter", "Lopez", "Price", "Mendez",
		"Hayes", "Romero", "Gibbs", "Santos", "Flynn", "Duarte"
	};

	private static readonly string[] Nicks = new string[18]
	{
		"Smoke", "Lil", "Tiny", "Ghost", "Chino", "Spider", "Dice", "Ace", "Bones", "Slim",
		"Loca", "Jinx", "Cash", "Sparky", "Scar", "Red", "Blaze", "Ice"
	};

	private readonly GangWar gw;

	private readonly Random rnd = new Random();

	private CrewFile data = new CrewFile();

	private bool dirty;

	private float nextSave;

	private float nextMinute;

	public Action<string> GiveItem = delegate
	{
	};

	private readonly List<Call> calls = new List<Call>();

	private float idleSince = -1f;

	private float nextChat;

	private float nextMedic;

	private float nextTag;

	private Settings S => gw.S;

	private float Now => S.PlayTime;

	public IReadOnlyList<Friend> Friends => data.Friends;

	public int MaxActive => S.MaxCompanions + Math.Min(S.CrewExtraMax, (S.CrewAuthorityStep > 0) ? ((int)(gw.Politics.D.UnlockLevel / (float)S.CrewAuthorityStep)) : 0) + GssiLife.Reputation.ExtraCompanions();

	public IEnumerable<Friend> CouncilCandidates => data.Friends.Where((Friend f) => !f.Dead && !f.Councillor && f.Level >= 3 && f.Gang == S.MyGangId);

	public Crew(GangWar gw)
	{
		this.gw = gw;
	}

	public Friend Get(string id)
	{
		if (id != null)
		{
			return data.Friends.FirstOrDefault((Friend f) => f.Id == id);
		}
		return null;
	}

	public void Load()
	{
		data = Storage.Load<CrewFile>("crew.json") ?? new CrewFile();
		if (data.Friends == null)
		{
			data.Friends = new List<Friend>();
		}
		if (data.NextId <= 0)
		{
			data.NextId = 1;
		}
	}

	public void Save()
	{
		Storage.Save("crew.json", data);
		dirty = false;
	}

	public void Reset()
	{
		data = new CrewFile();
		Storage.Delete("crew.json");
	}

	private Friend NewFriend(string model, bool female, bool unique)
	{
		Friend f = new Friend
		{
			Id = "f" + data.NextId++,
			First = (female ? FemaleFirst[rnd.Next(FemaleFirst.Length)] : MaleFirst[rnd.Next(MaleFirst.Length)]),
			Nick = ((rnd.NextDouble() < 0.6) ? Nicks[rnd.Next(Nicks.Length)] : null),
			Last = Lasts[rnd.Next(Lasts.Length)],
			Model = model,
			Female = female,
			Perk = Perks[rnd.Next(Perks.Length)],
			Unique = unique,
			Gang = S.MyGangId
		};
		data.Friends.Add(f);
		if (data.Friends.Count > 40)
		{
			Friend friend = data.Friends.FirstOrDefault((Friend x) => !x.Unique && !x.Councillor && !IsActive(x.Id) && x != f);
			if (friend != null)
			{
				data.Friends.Remove(friend);
			}
		}
		dirty = true;
		Stats.Add("companions", 1L);
		if (unique)
		{
			Stats.Add("uniquefriends", 1L);
		}
		return f;
	}

	public Friend NewUnique(string model, bool female, string first, string nick, string last, string perk, int[] look = null)
	{
		Friend friend = NewFriend(model, female, unique: true);
		friend.First = first;
		friend.Nick = nick;
		friend.Last = last;
		if (perk != null)
		{
			friend.Perk = perk;
		}
		friend.Look = look;
		return friend;
	}

	public static int[] LookOf(Ped ped)
	{
		if (ped == null || !ped.Exists())
		{
			return null;
		}
		int[] array = new int[24];
		for (int i = 0; i < 12; i++)
		{
			array[i] = Function.Call<int>(Hash.GET_PED_DRAWABLE_VARIATION, ped, i);
			array[12 + i] = Function.Call<int>(Hash.GET_PED_TEXTURE_VARIATION, ped, i);
		}
		return array;
	}

	public static void ApplyLook(Ped ped, int[] look)
	{
		if (ped == null || !ped.Exists() || look == null || look.Length < 24)
		{
			return;
		}
		for (int i = 0; i < 12; i++)
		{
			if (Function.Call<bool>(Hash.IS_PED_COMPONENT_VARIATION_VALID, ped, i, look[i], look[12 + i]))
			{
				Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped, i, look[i], look[12 + i], 0);
			}
		}
	}

	public string OnJoined(Ped ped, string friendId)
	{
		Friend friend = Get(friendId);
		if (friend != null && friend.Look == null)
		{
			friend.Look = LookOf(ped);
		}
		if (friend == null)
		{
			bool female = !Function.Call<bool>(Hash.IS_PED_MALE, ped);
			string model = ModelName(ped);
			friend = NewFriend(model, female, unique: false);
		}
		Dress(ped, friend);
		Toast.Show(Loc.T("crew.joined"), friend.Name, new Col(80, 160, 255), string.Format("{0}  /  {1} {2}", Loc.T("perk." + friend.Perk), Loc.T("crew.level"), friend.Level));
		return friend.Id;
	}

	private static string ModelName(Ped ped)
	{
		uint hash = (uint)ped.Model.Hash;
		(string, string)[] pedCatalog = Lore.PedCatalog;
		for (int i = 0; i < pedCatalog.Length; i++)
		{
			(string, string) tuple = pedCatalog[i];
			if (StringHash.AtStringHash(tuple.Item1) == hash)
			{
				return tuple.Item1;
			}
		}
		return "0x" + hash.ToString("X8");
	}

	public static Model ModelOf(Friend f)
	{
		if (!f.Model.StartsWith("0x") || !uint.TryParse(f.Model.Substring(2), NumberStyles.HexNumber, null, out var result))
		{
			return new Model(f.Model);
		}
		return new Model((int)result);
	}

	public bool IsActive(string id)
	{
		return gw.Ai.Companions.Any((Member m) => m.FriendId == id && m.Ped.Exists() && !m.Ped.IsDead);
	}

	private void ArmWithGun(Ped ped)
	{
		Weapon bestWeapon = ped.Weapons.BestWeapon;
		if (bestWeapon == null || bestWeapon.Hash == WeaponHash.Unarmed || bestWeapon.Group == WeaponGroup.Melee || bestWeapon.Group == WeaponGroup.Thrown)
		{
			WeaponHash[] value;
			WeaponHash[] array = (Lore.Loadouts.TryGetValue(S.MyGangId ?? "", out value) ? value : Lore.DefaultLoadout).Where((WeaponHash w) => Function.Call<int>(Hash.GET_WEAPONTYPE_GROUP, w) != (int)StringHash.AtStringHash("GROUP_MELEE")).ToArray();
			WeaponHash weaponHash = ((array.Length != 0) ? array[rnd.Next(array.Length)] : WeaponHash.Pistol);
			ped.Weapons.Give(weaponHash, 250, equipNow: true, isAmmoLoaded: true);
		}
		else
		{
			ped.Weapons.Select(bestWeapon);
		}
	}

	private void Dress(Ped ped, Friend f)
	{
		int level = f.Level;
		int num = (int)((float)ped.MaxHealth * (1f + 0.03f * (float)(level - 1)));
		ped.Accuracy = Math.Min(100, ped.Accuracy + 3 * (level - 1));
		if (f.Perk != "brawler" && f.Perk != "machete")
		{
			ArmWithGun(ped);
		}
		switch (f.Perk)
		{
		case "sharp":
			ped.Accuracy = Math.Min(100, ped.Accuracy + 12);
			break;
		case "tough":
			num = (int)((float)num * 1.15f);
			break;
		case "vest":
			ped.Armor = 40;
			break;
		case "heavy":
			ped.Armor = 60;
			num = (int)((float)num * 1.1f);
			break;
		case "shotgun":
			ped.Weapons.Give(WeaponHash.PumpShotgun, 80, equipNow: true, isAmmoLoaded: true);
			break;
		case "uzi":
			ped.Weapons.Give(WeaponHash.MicroSMG, 300, equipNow: true, isAmmoLoaded: true);
			break;
		case "deagle":
			ped.Weapons.Give(WeaponHash.Pistol50, 120, equipNow: true, isAmmoLoaded: true);
			break;
		case "carbine":
			ped.Weapons.Give(WeaponHash.CarbineRifle, 300, equipNow: true, isAmmoLoaded: true);
			break;
		case "machete":
			ped.Weapons.Give(WeaponHash.Machete, 1, equipNow: true, isAmmoLoaded: true);
			break;
		case "brawler":
			ped.Weapons.RemoveAll();
			num = (int)((float)num * 1.25f);
			break;
		case "molotov":
			ped.Weapons.Give(WeaponHash.Molotov, 3, equipNow: false, isAmmoLoaded: false);
			break;
		case "grenades":
			ped.Weapons.Give(WeaponHash.Grenade, 2, equipNow: false, isAmmoLoaded: false);
			break;
		case "silent":
			Function.Call(Hash.STOP_PED_SPEAKING, ped, true);
			break;
		case "driver":
			Function.Call(Hash.SET_DRIVER_ABILITY, ped, 1f);
			Function.Call(Hash.SET_DRIVER_AGGRESSIVENESS, ped, 0.8f);
			break;
		}
		Function.Call(Hash.SET_PED_MAX_HEALTH, ped, Math.Max(110, num));
		Function.Call(Hash.SET_ENTITY_HEALTH, ped, Math.Max(110, num));
	}

	public void OnDied(string id)
	{
		Friend friend = Get(id);
		if (friend != null && !friend.Dead)
		{
			friend.Lives--;
			dirty = true;
			if (friend.Lives <= 0)
			{
				friend.Dead = true;
				Stats.Add("companionsdead", 1L);
				Toast.Show(Loc.T("crew.diedforever"), friend.Name, Theme.Accent, Loc.T("crew.diedforever.note"));
				gw.Politics.Chronicle(Loc.T("crew.diedforever") + ": " + friend.Name, 16729685);
			}
			else
			{
				friend.HospitalUntil = Now + (float)S.CrewHospitalMinutes * 60f;
				Toast.Show(Loc.T("crew.hospital"), friend.Name, Theme.Accent, string.Format("{0} {1} {2}  /  {3}: {4}", Loc.T("crew.back"), S.CrewHospitalMinutes, Loc.T("set.min"), Loc.T("crew.lives"), friend.Lives));
			}
		}
	}

	public void OnKill(string id, Ped who)
	{
		Friend friend = Get(id);
		if (friend == null)
		{
			return;
		}
		friend.Kills++;
		AddXp(friend, (friend.Perk == "student") ? 15 : 10);
		switch (friend.Perk)
		{
		case "lucky":
			if (rnd.Next(100) < 15)
			{
				int num = rnd.Next(100, 401);
				Wallet.Money += num;
				Toast.Show(friend.Name, $"+${num}", new Col(110, 210, 120), Loc.T("perk.lucky"));
			}
			break;
		case "trophy":
			if (rnd.Next(100) < 10)
			{
				ItemDef itemDef = (from i in ItemCatalog.All
					where i.Category == ItemCategory.Everyday
					select i into _
					orderby rnd.Next()
					select _).FirstOrDefault();
				if (itemDef != null)
				{
					GiveItem(itemDef.Id);
					Toast.Show(friend.Name, itemDef.Name, new Col(80, 160, 255), Loc.T("perk.trophy"));
				}
			}
			break;
		case "cheerful":
			if (who != null && who.Exists())
			{
				who.PlayAmbientSpeech("GENERIC_CHEER");
			}
			break;
		}
	}

	private void AddXp(Friend f, int xp)
	{
		int level = f.Level;
		f.Xp += xp;
		dirty = true;
		if (f.Level > level)
		{
			Toast.Show(Loc.T("crew.levelup"), f.Name, new Col(80, 160, 255), string.Format("{0} {1}", Loc.T("crew.level"), f.Level));
			Stats.Max("companionlevel", f.Level);
		}
	}

	public string CantCall(Friend f)
	{
		if (!gw.Enabled)
		{
			return Loc.T("gw.offhint");
		}
		if (f.Dead)
		{
			return Loc.T("crew.dead");
		}
		if (f.Councillor)
		{
			return Loc.T("crew.oncouncil");
		}
		if (f.HospitalUntil > Now)
		{
			return string.Format("{0} {1} {2}", Loc.T("crew.inhospital"), Math.Ceiling((f.HospitalUntil - Now) / 60f), Loc.T("set.min"));
		}
		if (IsActive(f.Id) || calls.Any((Call c) => c.Friend == f))
		{
			return Loc.T("crew.withyou");
		}
		if (gw.Ai.CompanionCount + calls.Count >= MaxActive)
		{
			return string.Format("{0} {1}/{2}", Loc.T("gw.crewfull"), gw.Ai.CompanionCount, MaxActive);
		}
		if (gw.Possession.Active)
		{
			return Loc.T("act.busy");
		}
		return null;
	}

	public string CallOver(Friend f)
	{
		string text = CantCall(f);
		if (text != null)
		{
			return text;
		}
		Gang gang = S.Find(S.MyGangId);
		Ped character = Game.Player.Character;
		if (gang == null || character == null)
		{
			return Loc.T("gw.pickgang");
		}
		Vector3 vector = character.Position - character.ForwardVector * 35f;
		Vector3 vector2 = GangAi.FindGround(new Vector2(vector.X, vector.Y), character.Position.Z);
		Model m = ModelOf(f);
		if (!Spawn.Known(m) || !Spawn.Load(m, 1500))
		{
			return Loc.T("pw.fail");
		}
		Ped ped = Spawn.Ped(m, (vector2 == Vector3.Zero) ? vector : vector2);
		m.MarkAsNoLongerNeeded();
		if (ped == null || !ped.Exists())
		{
			return Loc.T("pw.fail");
		}
		gw.Ai.SetupGangPed(ped, gang, f.Look != null);
		ApplyLook(ped, f.Look);
		ped.AddBlip();
		if (ped.AttachedBlip != null)
		{
			GssiLife.OwnBlip.People(ped.AttachedBlip);
			ped.AttachedBlip.Name = f.Name;
		}
		Function.Call(Hash.TASK_GO_TO_ENTITY, ped, character, -1, 2.5f, 3f, 0f, 0);
		calls.Add(new Call
		{
			Friend = f,
			Ped = ped,
			Since = GSSI.Ui.Ui.Time
		});
		Toast.Show(Loc.T("crew.coming"), f.Name, new Col(80, 160, 255));
		return null;
	}

	public void Recall(Friend f)
	{
		gw.Ai.DismissFriend(f.Id);
	}

	public string BuyLife(Friend f)
	{
		if (f.Dead)
		{
			return Loc.T("crew.dead");
		}
		if (f.Lives >= 3)
		{
			return Loc.T("crew.fulllives");
		}
		if (Wallet.Money < S.CrewLifePrice)
		{
			return Loc.T("trade.nomoney");
		}
		Wallet.Money -= S.CrewLifePrice;
		f.Lives++;
		dirty = true;
		return null;
	}

	public int TrainPrice(Friend f)
	{
		return (int)(S.CrewTrainPrice * Math.Max(1, f.Level) * GssiLife.Reputation.PriceFactor());
	}

	public string Train(Friend f)
	{
		if (f.Dead)
		{
			return Loc.T("crew.dead");
		}
		if (f.Level >= 10)
		{
			return Loc.T("crew.maxlevel");
		}
		int num = TrainPrice(f);
		if (Wallet.Money < num)
		{
			return Loc.T("trade.nomoney");
		}
		Wallet.Money -= num;
		AddXp(f, 100 - f.Xp % 100);
		Stats.Add("trainings", 1L);
		Gfx.Sound("PURCHASE", "HUD_LIQUOR_STORE_SOUNDSET");
		return null;
	}

	public void Forget(Friend f)
	{
		if (IsActive(f.Id))
		{
			Recall(f);
		}
		data.Friends.Remove(f);
		dirty = true;
	}

	public void SetCouncillor(string id, bool on)
	{
		Friend friend = Get(id);
		if (friend != null)
		{
			friend.Councillor = on;
			if (on && IsActive(id))
			{
				Recall(friend);
			}
			dirty = true;
		}
	}

	public void Tick()
	{
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return;
		}
		foreach (Call item in calls.ToList())
		{
			if (!item.Ped.Exists() || item.Ped.IsDead || GSSI.Ui.Ui.Time - item.Since > 90f)
			{
				if (item.Ped.Exists())
				{
					item.Ped.AttachedBlip?.Delete();
					item.Ped.MarkAsNoLongerNeeded();
				}
				calls.Remove(item);
			}
			else if (!(item.Ped.Position.DistanceTo(character.Position) > 5f) || !(GSSI.Ui.Ui.Time - item.Since < 60f))
			{
				item.Ped.AttachedBlip?.Delete();
				calls.Remove(item);
				if (!gw.Ai.AddCompanion(item.Ped, character, item.Friend.Id))
				{
					item.Ped.MarkAsNoLongerNeeded();
				}
			}
		}
		foreach (Friend item2 in data.Friends.Where((Friend f) => f.HospitalUntil > 0f && f.HospitalUntil <= Now).ToList())
		{
			item2.HospitalUntil = 0f;
			dirty = true;
			Toast.Show(Loc.T("crew.healed"), item2.Name, new Col(80, 160, 255), Loc.T("crew.healed.note"));
		}
		List<Member> list = gw.Ai.Companions.Where((Member m) => m.FriendId != null && m.Ped.Exists() && !m.Ped.IsDead).ToList();
		if (GSSI.Ui.Ui.Time >= nextMinute)
		{
			nextMinute = GSSI.Ui.Ui.Time + 60f;
			foreach (Member item3 in list)
			{
				Friend friend = Get(item3.FriendId);
				if (friend != null)
				{
					AddXp(friend, (!(friend.Perk == "student")) ? 1 : 2);
				}
			}
			bool flag = World.CurrentTimeOfDay.Hours >= 21 || World.CurrentTimeOfDay.Hours < 6;
			foreach (Member item4 in list.Where((Member m) => Get(m.FriendId)?.Perk == "nightowl"))
			{
				item4.Ped.Accuracy = (flag ? 70 : 45);
			}
		}
		if (!(character.Speed < 0.2f) || character.IsInVehicle() || character.IsInCombat || Function.Call<bool>(Hash.IS_PED_SHOOTING, character))
		{
			idleSince = -1f;
		}
		else if (idleSince < 0f)
		{
			idleSince = GSSI.Ui.Ui.Time;
		}
		bool flag2 = idleSince > 0f && GSSI.Ui.Ui.Time - idleSince > 8f;
		foreach (Member item5 in list)
		{
			Friend friend2 = Get(item5.FriendId);
			if (friend2 == null)
			{
				continue;
			}
			switch (friend2.Perk)
			{
			case "runner":
				Function.Call(Hash.SET_PED_MOVE_RATE_OVERRIDE, item5.Ped, 1.15f);
				break;
			case "smoker":
			case "dancer":
			{
				bool flag3 = Function.Call<bool>(Hash.IS_PED_USING_ANY_SCENARIO, item5.Ped) || Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM, item5.Ped, "rcmnigel1bnmt_1b", "dance_loop_tyler", 3);
				if (flag2 && !flag3 && !item5.Ped.IsInCombat && !item5.Ped.IsInVehicle())
				{
					if (friend2.Perk == "smoker")
					{
						Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, item5.Ped, "WORLD_HUMAN_SMOKING", 0, true);
						break;
					}
					Function.Call(Hash.REQUEST_ANIM_DICT, "rcmnigel1bnmt_1b");
					if (Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, "rcmnigel1bnmt_1b"))
					{
						Function.Call(Hash.TASK_PLAY_ANIM, item5.Ped, "rcmnigel1bnmt_1b", "dance_loop_tyler", 4f, -4f, -1, 1, 0f, false, false, false);
					}
				}
				else if (!flag2 && flag3)
				{
					Function.Call(Hash.CLEAR_PED_TASKS, item5.Ped);
				}
				break;
			}
			case "chatty":
				if (GSSI.Ui.Ui.Time >= nextChat)
				{
					nextChat = GSSI.Ui.Ui.Time + 40f + (float)rnd.Next(30);
					item5.Ped.PlayAmbientSpeech("GENERIC_HOWS_IT_GOING");
				}
				break;
			case "medic":
				if (GSSI.Ui.Ui.Time >= nextMedic && (float)character.Health < (float)character.MaxHealth * 0.7f && item5.Ped.Position.DistanceTo(character.Position) < 10f)
				{
					nextMedic = GSSI.Ui.Ui.Time + 30f;
					character.Health = Math.Min(character.MaxHealth, character.Health + 10);
				}
				break;
			case "tagger":
				if (GSSI.Ui.Ui.Time >= nextTag)
				{
					if (nextTag > 0f)
					{
						gw.Graffiti.AddCans(1);
					}
					nextTag = GSSI.Ui.Ui.Time + 1800f;
				}
				break;
			}
		}
		if (GSSI.Ui.Ui.Time >= nextSave)
		{
			nextSave = GSSI.Ui.Ui.Time + 30f;
			if (dirty)
			{
				Save();
			}
		}
	}

	public void Shutdown()
	{
		foreach (Call call in calls)
		{
			if (call.Ped.Exists())
			{
				call.Ped.AttachedBlip?.Delete();
				call.Ped.MarkAsNoLongerNeeded();
			}
		}
		calls.Clear();
		if (dirty)
		{
			Save();
		}
	}
}
