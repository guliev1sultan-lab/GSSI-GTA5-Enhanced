using System;
using System.Collections.Generic;
using System.Windows.Forms;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public sealed class PedChatScript : Script
{
	private static readonly string[] Rumors =
	{
		"В порту опять пропал целый контейнер. Говорят, никто ничего не видел.",
		"Слышал, у одного парня с Вайнвуда пёс лучше разбирается в акциях, чем он сам.",
		"Полиция на Вайнвуде что-то ищет по ночам. Сам не видел, но соседка клянётся.",
		"Говорят, в пятницу на пирсе дают бесплатный лимонад. Правда, ведро одно.",
		"Кто-то всю неделю рисует на стенах, а утром краска уже новая. Мистика.",
		"Мой двоюродный брат видел вертолёт без пилота. Или пилот был очень маленький.",
		"Бензин опять подорожал, а зарплата как была, так и осталась.",
		"На холмах у казино видели чёрный внедорожник, который никогда не паркуется.",
		"В кафе на углу кофе теперь с корицей. Берите, пока не поздно.",
		"Слух такой: в порту ночью разгружают то, чего нет в накладных.",
		"Одна бабушка на пляже вчера обогнала всех на роликах. Все в шоке.",
		"Говорят, за гаражами кто-то прячет клад. Я копал — нашёл только носок.",
		"Мэрия опять обещает новые дороги. Третий год обещает.",
		"Видел здесь утром богатого типа с охраной. Охрана ела хот-доги.",
		"Один таксист рассказывал, что вчера возил человека, который заплатил золотом.",
		"На окраине открыли новую мойку. Говорят, машины выезжают чище, чем заезжали.",
		"Если пойдёшь на север, не пей воду из колонки. Просто совет.",
		"Дорожные знаки у нас рисуют, как будто пьяные. Не знаю, кто это делает.",
		"Тут рядом снимали кино. Актёр уронил кофе и ушёл — так и не вернулся.",
		"Слышал, ночью на пустыре виден странный свет. Может, дроны, а может, подростки.",
	};

	private static readonly string[] PlayerHello = { "Привет!", "Добрый день!", "Здорово!", "Как дела?" };
	private static readonly string[] HelloBack = { "Привет!", "Здравствуйте!", "О, привет!", "И вам не хворать." };
	private static readonly string[] Ignore = { "(прохожий сделал вид, что не слышит)", "(прохожий отвернулся)" };
	private static readonly string[] Snap = { "Отвали!", "Чего надо?!", "Не лезь ко мне!" };
	private static readonly string[] Talk = { "Да так, живём потихоньку.", "Жарко сегодня, правда?", "Город не спит, и мы тоже.", "Всё как обычно, держимся." };

	private const int HoldMs = 600;
	private const float Range = 3f;

	private readonly Random rnd = new Random();
	private readonly int civMale, civFemale;
	private readonly Dictionary<int, int> cooldown = new Dictionary<int, int>();
	private bool yWas;
	private int pressAt = -1;
	private Ped pressTarget;
	private Ped chatPed;
	private int chatUntil;
	private int nextClean;
	private int greets, chats;
	private bool errorLogged;

	public PedChatScript()
	{
		civMale = Function.Call<int>(Hash.GET_HASH_KEY, "CIVMALE");
		civFemale = Function.Call<int>(Hash.GET_HASH_KEY, "CIVFEMALE");
		Interval = 0;
		Tick += OnTick;
		Aborted += (s, e) => EndChat(false);
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			Ped me = Game.Player.Character;
			if (me == null || !me.Exists() || me.IsDead || Game.IsPaused || Game.IsCutsceneActive)
			{
				if (chatPed != null) EndChat(false);
				yWas = false;
				return;
			}
			int now = Game.GameTime;
			bool y = Game.IsKeyPressed(Keys.Y) && !Assistants.AskOpen;
			bool edge = y && !yWas;
			bool release = !y && yWas;
			yWas = y;

			if (chatPed != null) ChatTick(me, now);

			if (edge)
			{
				pressAt = -1;
				pressTarget = null;
				if (chatPed == null && CanChat(me))
				{
					Ped t = FindTarget(me, now);
					if (t != null) { pressTarget = t; pressAt = now; }
				}
			}
			else if (y && pressAt >= 0 && now - pressAt >= HoldMs)
			{
				Ped t = pressTarget;
				pressAt = -1;
				pressTarget = null;
				if (t != null && t.Exists() && !t.IsDead) StartChat(me, t, now);
			}
			else if (release && pressAt >= 0)
			{
				Ped t = pressTarget;
				pressAt = -1;
				pressTarget = null;
				if (t != null && t.Exists() && !t.IsDead && chatPed == null) Greet(me, t, now);
			}

			if (now >= nextClean)
			{
				nextClean = now + 60000;
				List<int> old = new List<int>();
				foreach (KeyValuePair<int, int> kv in cooldown) if (kv.Value < now) old.Add(kv.Key);
				foreach (int k in old) cooldown.Remove(k);
			}
		}
		catch (Exception ex)
		{
			if (!errorLogged) { errorLogged = true; GssiLog.Write("ped chat error: " + ex); }
		}
	}

	private static bool CanChat(Ped me)
	{
		return !me.IsInVehicle() && !me.IsInCombat && !me.IsRagdoll && !me.IsJumping && !me.IsFalling
			&& !Function.Call<bool>(Hash.IS_PLAYER_FREE_AIMING, Game.Player.Handle)
			&& !Function.Call<bool>(Hash.IS_PED_SHOOTING, me.Handle);
	}

	private bool IsCivilian(Ped p)
	{
		if (p == null || !p.Exists() || p.IsDead || !p.IsHuman || p == Game.Player.Character) return false;
		if (p.IsInVehicle() || p.IsRagdoll || p.IsInCombat || p.IsFleeing) return false;
		if (Function.Call<bool>(Hash.IS_ENTITY_A_MISSION_ENTITY, p.Handle)) return false;
		int type = Function.Call<int>(Hash.GET_PED_TYPE, p.Handle);
		if (type != 4 && type != 5) return false;
		int group = Function.Call<int>(Hash.GET_PED_RELATIONSHIP_GROUP_HASH, p.Handle);
		if (group != civMale && group != civFemale) return false;
		int rel = Function.Call<int>(Hash.GET_RELATIONSHIP_BETWEEN_PEDS, p.Handle, Game.Player.Character.Handle);
		return rel < 4 || rel > 5;
	}

	private Ped FindTarget(Ped me, int now)
	{
		Vector3 pos = me.Position;
		Vector3 look = GameplayCamera.Direction;
		look.Z = 0f;
		if (look.Length() < 0.01f) return null;
		look.Normalize();
		Ped best = null;
		float bestD = Range + 1f;
		foreach (Ped p in World.GetNearbyPeds(me, Range))
		{
			if (!IsCivilian(p)) continue;
			if (cooldown.TryGetValue(p.Handle, out int until) && until > now) continue;
			Vector3 d = p.Position - pos;
			float dist = d.Length();
			if (dist > Range || Math.Abs(d.Z) > 2f) continue;
			d.Z = 0f;
			if (dist > 0.05f) { d.Normalize(); if (Vector3.Dot(d, look) < 0.8f) continue; }
			if (dist < bestD) { bestD = dist; best = p; }
		}
		return best;
	}

	private static void Say(Ped p, string speech)
	{
		Function.Call(Hash.PLAY_PED_AMBIENT_SPEECH_NATIVE, p.Handle, speech, "SPEECH_PARAMS_FORCE_NORMAL");
	}

	private static void Gesture(Ped p, string anim, int ms)
	{
		bool male = Function.Call<bool>(Hash.IS_PED_MALE, p.Handle);
		string dict = male ? "gestures@m@standing@casual" : "gestures@f@standing@casual";
		Function.Call(Hash.REQUEST_ANIM_DICT, dict);
		if (Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict))
			Function.Call(Hash.TASK_PLAY_ANIM, p.Handle, dict, anim, 4f, -4f, ms, 49, 0f, false, false, false);
	}

	private static void Face(Ped who, Entity to, int ms)
	{
		Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, who.Handle, to.Handle, ms);
	}

	private string Pick(string[] a) => a[rnd.Next(a.Length)];

	private static void Line(string who, string text, int ms = 3500)
	{
		GTA.UI.Screen.ShowSubtitle("~y~" + who + ":~s~ " + text, ms);
	}

	private void Greet(Ped me, Ped p, int now)
	{
		cooldown[p.Handle] = now + 20000;
		greets++;
		Say(me, "GENERIC_HI");
		Gesture(me, "gesture_hello", 1500);
		Line("Вы", Pick(PlayerHello), 2000);
		int roll = rnd.Next(100);
		string res;
		if (roll < 50)
		{
			res = "hi";
			Face(p, me, 1200);
			Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, p.Handle, true);
			Script.Wait(0);
			Say(p, "GENERIC_HI");
			Gesture(p, "gesture_hello", 1500);
			Line("Прохожий", Pick(HelloBack), 2500);
			Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, p.Handle, false);
		}
		else if (roll < 72)
		{
			res = "ignore";
			Line("Прохожий", Pick(Ignore), 2500);
		}
		else if (roll < 92)
		{
			res = "snap";
			Face(p, me, 800);
			Say(p, "GENERIC_INSULT_MED");
			Line("Прохожий", Pick(Snap), 2500);
		}
		else if (roll < 98)
		{
			res = "flee";
			Say(p, "GENERIC_FRIGHTENED_MED");
			Function.Call(Hash.TASK_SMART_FLEE_PED, p.Handle, me.Handle, 60f, 8000, false, false);
			Line("Прохожий", "Ой! Держитесь от меня подальше!", 2500);
		}
		else
		{
			res = "fight";
			Say(p, "GENERIC_INSULT_HIGH");
			Function.Call(Hash.TASK_COMBAT_PED, p.Handle, me.Handle, 0, 16);
			Line("Прохожий", "Ты сам напросился!", 2500);
		}
		GssiLog.Write("ped chat: greet -> " + res + " (greets " + greets + ")");
	}

	private void StartChat(Ped me, Ped p, int now)
	{
		cooldown[p.Handle] = now + 60000;
		chatPed = p;
		chatUntil = now + 6500;
		chats++;
		Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, p.Handle, true);
		Function.Call(Hash.TASK_STAND_STILL, p.Handle, 7000);
		Face(p, me, 1500);
		Face(me, p, 1500);
		Say(me, "GENERIC_HOWS_IT_GOING");
		Line("Вы", "Как жизнь?", 2200);
		GssiLog.Write("ped chat: talk started (chats " + chats + ")");
		chatStage = 0;
	}

	private int chatStage;

	private void ChatTick(Ped me, int now)
	{
		Ped p = chatPed;
		if (p == null || !p.Exists() || p.IsDead || p.IsInCombat || me.IsInVehicle() || me.IsInCombat
			|| p.Position.DistanceTo(me.Position) > 5f || now >= chatUntil)
		{
			EndChat(true);
			return;
		}
		int left = chatUntil - now;
		if (chatStage == 0 && left < 4700)
		{
			chatStage = 1;
			Gesture(p, "gesture_pleased", 2500);
			Say(p, "CHAT_STATE");
			Line("Прохожий", Pick(Talk), 2500);
		}
		else if (chatStage == 1 && left < 2700)
		{
			chatStage = 2;
			Gesture(me, "gesture_pleased", 2000);
			if (rnd.Next(100) < 55)
			{
				Say(p, "CHAT_RESP");
				Line("Слух", Rumors[rnd.Next(Rumors.Length)], 5000);
				GssiLog.Write("ped chat: rumor told");
			}
			else
			{
				Line("Прохожий", "Ладно, мне пора. Бывай!", 2000);
			}
		}
	}

	private void EndChat(bool release)
	{
		Ped p = chatPed;
		chatPed = null;
		if (p == null || !p.Exists()) return;
		try
		{
			Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, p.Handle, false);
			if (release && !p.IsDead)
			{
				Function.Call(Hash.CLEAR_PED_TASKS, p.Handle);
				Function.Call(Hash.TASK_WANDER_STANDARD, p.Handle, 10f, 10);
			}
		}
		catch { }
	}
}
