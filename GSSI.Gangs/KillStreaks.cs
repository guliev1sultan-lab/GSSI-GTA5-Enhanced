using System;
using System.IO;
using System.Linq;
using GTA;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Gangs;

public class KillStreaks
{
	private const float MultiWindow = 4f;

	private static readonly (int count, string id, float auth)[] Multi = new(int, string, float)[5]
	{
		(2, "double", 0.1f),
		(3, "multi", 0.2f),
		(4, "mega", 0.3f),
		(5, "ultra", 0.4f),
		(6, "monster", 0.5f)
	};

	private static readonly (int count, string id, float auth)[] Sprees = new(int, string, float)[6]
	{
		(5, "spree", 0.1f),
		(10, "rampage", 0.2f),
		(15, "dominating", 0.3f),
		(20, "unstoppable", 0.4f),
		(25, "godlike", 0.5f),
		(30, "wickedsick", 0.5f)
	};

	private readonly GangWar gw;

	private int chain;

	private int spree;

	private int fight = -1;

	private float lastKill = -100f;

	private bool wasDead;

	public string Banner { get; private set; }

	public float BannerUntil { get; private set; }

	public int Spree => spree;

	public KillStreaks(GangWar gw)
	{
		this.gw = gw;
	}

	public void OnKill(string gang, int district)
	{
		if (string.IsNullOrEmpty(gang) || gang == gw.S.MyGangId)
		{
			return;
		}
		if (district != fight)
		{
			Reset();
			fight = district;
		}
		float time = GSSI.Ui.Ui.Time;
		chain = ((!(time - lastKill <= 4f)) ? 1 : (chain + 1));
		lastKill = time;
		spree++;
		Stats.Max("bestchain", chain);
		Stats.Max("bestspree", spree);
		(int, string, float)[] sprees = Sprees;
		for (int i = 0; i < sprees.Length; i++)
		{
			(int, string, float) tuple = sprees[i];
			if (tuple.Item1 == spree)
			{
				Announce(tuple.Item2, tuple.Item3);
				return;
			}
		}
		if (spree > 30 && spree % 5 == 0)
		{
			Announce("wickedsick", 0.5f);
		}
		else if (chain >= 2)
		{
			(int, string, float) tuple2 = Multi[Math.Min(chain, 6) - 2];
			if (chain >= 6)
			{
				chain = 0;
			}
			Announce(tuple2.Item2, tuple2.Item3);
		}
	}

	public void Tick(Ped player)
	{
		bool flag = player != null && player.Exists() && player.IsDead;
		if (flag && !wasDead)
		{
			Reset();
		}
		wasDead = flag;
	}

	public void EndFight(int district)
	{
		if (district == fight)
		{
			Reset();
		}
	}

	private void Reset()
	{
		spree = 0;
		chain = 0;
		fight = -1;
	}

	private void Announce(string id, float authority)
	{
		Banner = Loc.T("ks." + id);
		BannerUntil = GSSI.Ui.Ui.Time + 2.5f;
		Stats.Add("ks." + id, 1L);
		Stats.Add("streaks", 1L);
		gw.Politics.AddAuthority(authority * Difficulty.StreakAuthority);
		if (!gw.S.StreakVoiceOn || !Play(gw.S.StreakVoice, id))
		{
			Gfx.Sound("CHECKPOINT_PERFECT", "HUD_MINI_GAME_SOUNDSET");
		}
		Log.Write($"Streak: {id} (chain {chain}, spree {spree}).");
	}

	private static bool Play(string voice, string id)
	{
		string text = "streak_" + id;
		string text2 = new string[4]
		{
			Path.Combine("sounds", "streaks", voice, text + ".mp3"),
			Path.Combine("sounds", "streaks", voice, text + ".wav"),
			Path.Combine("sounds", text + ".mp3"),
			Path.Combine("sounds", text + ".wav")
		}.Select(Storage.PathOf).FirstOrDefault(File.Exists);
		if (text2 == null)
		{
			return false;
		}
		GSSI.Core.Audio.Send("close streak");
		GSSI.Core.Audio.Send("open \"" + text2 + "\" type mpegvideo alias streak");
		GSSI.Core.Audio.Send("setaudio streak volume to 1000");
		GSSI.Core.Audio.Send("play streak from 0");
		return true;
	}
}
