using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal static class ArcadeGames
{
	private static readonly ObjectPool pool = new ObjectPool();
	private static readonly NativeMenu menu = new NativeMenu("Аркада", "Игровые автоматы");
	private static readonly NativeMenu hl = new NativeMenu("Выше или ниже", "");
	private static readonly NativeMenu mines = new NativeMenu("Мины", "Поле 5×5, 3 мины");
	private static readonly Random rnd = new Random();
	private static readonly int[] Bets = { 1000, 5000, 10000, 25000, 50000 };
	private static int betIdx = 1;
	private static bool built;

	private static bool crashOn;
	private static float crashMul, crashAt;
	private static int crashBet, crashNext;

	private static int card, hlBet;
	private static float hlMul;

	private static bool[] mine = new bool[25];
	private static bool[] open = new bool[25];
	private static int minesBet;
	private static float minesMul;

	internal static bool Visible => pool.AreAnyVisible || crashOn;

	internal static void Open(NativeMenu parent = null)
	{
		if (!built) { built = true; pool.Add(menu); pool.Add(hl); pool.Add(mines); hl.Parent = menu; mines.Parent = menu; }
		menu.Parent = parent;
		menu.Clear();
		var bet = new NativeListItem<string>("Ставка", "", Bets.Select(b => "$" + b.ToString("N0")).ToArray());
		bet.SelectedIndex = betIdx;
		bet.ItemChanged += (o, e) => betIdx = bet.SelectedIndex;
		menu.Add(bet);
		Add(menu, "Краш", "Множитель растёт — нажмите E, чтобы забрать, пока не лопнуло", StartCrash);
		Add(menu, "Выше или ниже", "Угадайте следующую карту: каждый верный ответ ×1,9", StartHL);
		Add(menu, "Мины", "Открывайте клетки, избегая 3 мин. Забрать можно в любой момент", StartMines);
		menu.Visible = true;
	}

	private static void Add(NativeMenu m, string t, string d, Action a)
	{
		var it = new NativeItem(t, d);
		it.Activated += (o, e) => a();
		m.Add(it);
	}

	private static bool Take(int bet)
	{
		if (Game.Player.Money < bet) { Notification.PostTicker("~r~Не хватает денег на ставку", isImportant: true); return false; }
		GssiEconomy.Money -= bet;
		return true;
	}

	private static void Win(long amount, string game)
	{
		if (amount <= 0) return;
		GssiEconomy.Money += amount;
		Notification.PostTicker("~g~" + game + ":~s~ выигрыш $" + amount.ToString("N0"), isImportant: true);
	}

	private static void StartCrash()
	{
		int bet = Bets[betIdx];
		if (!Take(bet)) return;
		menu.Visible = false;
		crashBet = bet;
		crashMul = 1f;
		crashAt = Math.Max(1f, 0.96f / (float)(1 - rnd.NextDouble()));
		crashOn = true;
		crashNext = Game.GameTime;
	}

	private static string Card(int c) => new[] { "2", "3", "4", "5", "6", "7", "8", "9", "10", "В", "Д", "К", "Т" }[c];

	private static void StartHL()
	{
		int bet = Bets[betIdx];
		if (!Take(bet)) return;
		hlBet = bet; hlMul = 1f; card = rnd.Next(13);
		FillHL();
		menu.Visible = false; hl.Visible = true;
	}

	private static void FillHL()
	{
		hl.Clear();
		hl.Name = "Карта: " + Card(card) + " · выигрыш $" + ((long)(hlBet * hlMul)).ToString("N0");
		Add(hl, "Выше", "", () => Guess(true));
		Add(hl, "Ниже", "", () => Guess(false));
		Add(hl, "Забрать $" + ((long)(hlBet * hlMul)).ToString("N0"), "", () => { if (hlMul > 1f) Win((long)(hlBet * hlMul), "Выше/ниже"); else GssiEconomy.Money += hlBet; hl.Visible = false; menu.Visible = true; });
	}

	private static void Guess(bool up)
	{
		int next = rnd.Next(13);
		bool ok = next != card && (up ? next > card : next < card);
		if (!ok) { Notification.PostTicker("~r~Выше/ниже:~s~ выпала " + Card(next) + " — ставка проиграна", isImportant: true); hl.Visible = false; menu.Visible = true; return; }
		card = next; hlMul *= 1.9f;
		FillHL();
	}

	private static void StartMines()
	{
		int bet = Bets[betIdx];
		if (!Take(bet)) return;
		minesBet = bet; minesMul = 1f;
		mine = new bool[25]; open = new bool[25];
		foreach (int i in Enumerable.Range(0, 25).OrderBy(_ => rnd.Next()).Take(3)) mine[i] = true;
		FillMines();
		menu.Visible = false; mines.Visible = true;
	}

	private static void FillMines()
	{
		mines.Clear();
		mines.Name = "Выигрыш сейчас: $" + ((long)(minesBet * minesMul)).ToString("N0");
		Add(mines, "Забрать выигрыш", "", () => { Win((long)(minesBet * minesMul), "Мины"); mines.Visible = false; menu.Visible = true; });
		for (int i = 0; i < 25; i++)
		{
			int k = i;
			string t = "Клетка " + (i / 5 + 1) + "-" + (i % 5 + 1) + (open[i] ? "  ✓" : "");
			var it = new NativeItem(t, "") { Enabled = !open[i] };
			it.Activated += (o, e) => Reveal(k);
			mines.Add(it);
		}
	}

	private static void Reveal(int k)
	{
		if (mine[k]) { Notification.PostTicker("~r~Мины:~s~ мина! Ставка проиграна", isImportant: true); mines.Visible = false; menu.Visible = true; return; }
		open[k] = true;
		int safeLeft = 22 - open.Count(x => x);
		int total = 25 - open.Count(x => x) + 1;
		minesMul *= 0.96f * total / (safeLeft + 1);
		FillMines();
	}

	internal static void Tick()
	{
		pool.Process();
		MenuWheel.Tick(pool);
		if (!crashOn) return;
		if (Game.GameTime >= crashNext)
		{
			crashNext = Game.GameTime + 150;
			crashMul += 0.01f + crashMul * 0.012f;
		}
		if (crashMul >= crashAt)
		{
			crashOn = false;
			Notification.PostTicker("~r~Краш:~s~ лопнуло на ×" + crashAt.ToString("0.00") + " — ставка проиграна", isImportant: true);
			menu.Visible = true;
			return;
		}
		GTA.UI.Screen.ShowSubtitle("КРАШ  ×" + crashMul.ToString("0.00") + "   выигрыш $" + ((long)(crashBet * crashMul)).ToString("N0") + "   ~INPUT_CONTEXT~ забрать", 200);
		if (Game.IsControlJustPressed(Control.Context))
		{
			crashOn = false;
			Win((long)(crashBet * crashMul), "Краш");
			menu.Visible = true;
		}
	}
}
