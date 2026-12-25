using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using GTA.Native;
using GSSI.Core;

namespace GSSI.Ui;

public static class Ui
{
	public static float MX;

	public static float MY;

	public static bool MouseClicked;

	public static bool MouseHeld;

	public static int Wheel;

	public static float Time;

	public static string FocusId;

	public static bool KeyboardMoved;

	public static string EditingId;

	public static bool Blocked;

	public static readonly StringBuilder EditBuffer = new StringBuilder();

	private static bool editCommit;

	private static string dragId;

	private static bool mouseLatch;

	private static float lastMX = -1f;

	private static float lastMY = -1f;

	private static bool mouseMoved;

	private static bool enter;

	private static bool left;

	private static bool right;

	private static bool horizontalUsed;

	private static readonly List<string> order = new List<string>();

	private static readonly Dictionary<string, (float x, float y, float w, float h)> rects = new Dictionary<string, (float, float, float, float)>();

	private static readonly Queue<Nav> navQueue = new Queue<Nav>();

	private static readonly Dictionary<string, float> anims = new Dictionary<string, float>();

	public static string Tooltip;

	public static bool Passive;

	private static readonly Col PadA = new Col(96, 176, 64);

	private static readonly Col PadB = new Col(220, 70, 60);

	private static readonly Col PadX = new Col(60, 130, 230);

	private static readonly Col PadY = new Col(235, 190, 40);

	public static float LastDt = 0.016f;

	[DllImport("user32.dll")]
	private static extern short GetAsyncKeyState(int vk);

	public static void PushNav(Nav n)
	{
		navQueue.Enqueue(n);
	}

	public static void Tick(float dt)
	{
		Time += dt;
		LastDt = dt;
	}

	private static int liveFrame = -1;

	public static bool Live => liveFrame == GTA.Game.FrameCount;

	public static void BeginFrame()
	{
		liveFrame = GTA.Game.FrameCount;
		Tooltip = null;
		Function.Call(Hash.SET_MOUSE_CURSOR_THIS_FRAME);
		Function.Call(Hash.SET_MOUSE_CURSOR_STYLE, 1);
		MX = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 239) * Gfx.VW;
		MY = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 240) * 1080f;
		mouseMoved = Math.Abs(MX - lastMX) > 0.5f || Math.Abs(MY - lastMY) > 0.5f;
		lastMX = MX;
		lastMY = MY;
		MouseClicked = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 237);
		bool num = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_RELEASED, 0, 237);
		bool flag = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, 237);
		bool flag2 = (GetAsyncKeyState(1) & 0x8000) != 0;
		if (MouseClicked)
		{
			mouseLatch = true;
		}
		if (num)
		{
			mouseLatch = false;
		}
		MouseHeld = mouseLatch || flag || flag2;
		Wheel = 0;
		if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 241))
		{
			Wheel++;
		}
		if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 242))
		{
			Wheel--;
		}
		if (!MouseHeld || MouseClicked)
		{
			dragId = null;
		}
		enter = (left = (right = (horizontalUsed = (KeyboardMoved = false))));
		while (!Passive && navQueue.Count > 0)
		{
			switch (navQueue.Dequeue())
			{
			case Nav.Up:
				MoveDir(0, -1);
				break;
			case Nav.Down:
				MoveDir(0, 1);
				break;
			case Nav.Left:
				left = true;
				break;
			case Nav.Right:
				right = true;
				break;
			case Nav.Enter:
				enter = true;
				break;
			}
		}
		order.Clear();
		rects.Clear();
		if (Passive)
		{
			MouseClicked = (MouseHeld = (enter = (left = (right = false))));
			Wheel = 0;
		}
	}

	public static void EndFrame()
	{
		if (left && !horizontalUsed)
		{
			MoveDir(-1, 0);
		}
		if (right && !horizontalUsed)
		{
			MoveDir(1, 0);
		}
		if (order.Count <= 0 || (FocusId != null && order.Contains(FocusId)))
		{
			return;
		}
		FocusId = order[0];
		foreach (string item in order)
		{
			if (item != "page.back")
			{
				FocusId = item;
				break;
			}
		}
	}

	public static void ResetFocus()
	{
		FocusId = null;
		EditingId = null;
		dragId = null;
		mouseLatch = false;
		navQueue.Clear();
		MouseClicked = (MouseHeld = (enter = (left = (right = false))));
	}

	private static void MoveDir(int dx, int dy)
	{
		if (order.Count == 0)
		{
			return;
		}
		if (FocusId == null || !rects.TryGetValue(FocusId, out (float, float, float, float) value))
		{
			if (dy != 0)
			{
				MoveFocus(dy);
			}
			return;
		}
		float num = value.Item1 + value.Item3 / 2f;
		float num2 = value.Item2 + value.Item4 / 2f;
		string text = null;
		float num3 = float.MaxValue;
		foreach (string item in order)
		{
			if (item == FocusId || !rects.TryGetValue(item, out (float, float, float, float) value2))
			{
				continue;
			}
			float num4 = value2.Item1 + value2.Item3 / 2f - num;
			float num5 = value2.Item2 + value2.Item4 / 2f - num2;
			float num6 = num4 * (float)dx + num5 * (float)dy;
			float num7 = ((dx > 0) ? (value2.Item1 - (value.Item1 + value.Item3)) : ((dx < 0) ? (value.Item1 - (value2.Item1 + value2.Item3)) : ((dy > 0) ? (value2.Item2 - (value.Item2 + value.Item4)) : (value.Item2 - (value2.Item2 + value2.Item4)))));
			if (!(num6 <= 4f) && !(num7 < (0f - Math.Min(value.Item3, value.Item4)) * 0.5f))
			{
				float num8 = ((dx != 0) ? Math.Abs(num5) : Math.Abs(num4));
				float num9 = Math.Max(0f, num7) + num8 * 2f;
				if (num9 < num3)
				{
					num3 = num9;
					text = item;
				}
			}
		}
		if (text != null)
		{
			FocusId = text;
			KeyboardMoved = true;
			Gfx.Sound("NAV_UP_DOWN");
		}
		else
		{
			if (dy == 0)
			{
				return;
			}
			foreach (string item2 in order)
			{
				if (!rects.ContainsKey(item2))
				{
					MoveFocus(dy);
					break;
				}
			}
		}
	}

	private static void MoveFocus(int d)
	{
		if (order.Count != 0)
		{
			int num = ((FocusId == null) ? (-1) : order.IndexOf(FocusId));
			num = ((num >= 0) ? ((num + d + order.Count) % order.Count) : 0);
			FocusId = order[num];
			KeyboardMoved = true;
			Gfx.Sound("NAV_UP_DOWN");
		}
	}

	public static bool Hover(float x, float y, float w, float h)
	{
		if (MX >= x && MX <= x + w && MY >= y)
		{
			return MY <= y + h;
		}
		return false;
	}

	public static float PadIconsWidth(string spec, float h = 24f)
	{
		float num = 0f;
		string[] array = (spec ?? "").Split('+');
		for (int i = 0; i < array.Length; i++)
		{
			num += PadIconWidth(array[i], h) + ((i > 0) ? (h * 0.75f) : 0f);
		}
		return num;
	}

	private static float PadIconWidth(string p, float h)
	{
		switch (p)
		{
		default:
			return h;
		case "LB":
		case "RB":
		case "LT":
		case "RT":
			return h * 1.5f;
		}
	}

	public static float PadIcons(string spec, float x, float cy, float h = 24f)
	{
		string[] array = (spec ?? "").Split('+');
		float num = x;
		for (int i = 0; i < array.Length; i++)
		{
			if (i > 0)
			{
				Gfx.TextMid("+", num + h * 0.37f, cy, h / 80f, Theme.Muted, Align.Center);
				num += h * 0.75f;
			}
			num += PadIcon(array[i], num, cy, h);
		}
		return num - x;
	}

	private static float PadIcon(string p, float x, float cy, float h)
	{
		float num = cy - h / 2f;
		if (p != null)
		{
			float num4;
			Col c3;
			Col text;
			switch (p.Length)
			{
			case 1:
				switch (p[0])
				{
				case 'A':
				case 'B':
				case 'X':
				case 'Y':
				{
					Col c2 = p switch
					{
						"X" => PadX,
						"B" => PadB,
						"A" => PadA,
						_ => PadY,
					};
					float num3 = h * 0.18f;
					Gfx.Rect(x + num3, num, h - 2f * num3, h, c2);
					Gfx.Rect(x, num + num3, h, h - 2f * num3, c2);
					Gfx.TextMid(p, x + h / 2f, cy, h / 75f, new Col(255, 255, 255), Align.Center, 4);
					return h;
				}
				}
				break;
			case 2:
			{
				char c = p[0];
				if (c != 'L')
				{
					if (c != 'R')
					{
						if (c != 'U' || !(p == "UP"))
						{
							break;
						}
						goto IL_0276;
					}
					if (!(p == "RB") && !(p == "RT"))
					{
						break;
					}
				}
				else if (!(p == "LB") && !(p == "LT"))
				{
					break;
				}
				float num2 = h * 1.5f;
				Gfx.Rect(x, num + h * 0.1f, num2, h * 0.8f, new Col(70, 74, 84));
				Gfx.Frame(x, num + h * 0.1f, num2, h * 0.8f, 1f, new Col(150, 155, 165));
				Gfx.TextMid(p, x + num2 / 2f, cy, h / 85f, Theme.Text, Align.Center);
				return num2;
			}
			case 4:
			{
				char c = p[0];
				if (c != 'D')
				{
					if (c != 'L' || !(p == "LEFT"))
					{
						break;
					}
				}
				else if (!(p == "DOWN"))
				{
					break;
				}
				goto IL_0276;
			}
			case 5:
				{
					if (!(p == "RIGHT"))
					{
						break;
					}
					goto IL_0276;
				}
				IL_0276:
				num4 = h / 3f;
				c3 = new Col(70, 74, 84);
				Gfx.Rect(x + num4, num, num4, h, c3);
				Gfx.Rect(x, num + num4, h, num4, c3);
				text = Theme.Text;
				switch (p)
				{
				case "UP":
					Gfx.Rect(x + num4, num, num4, num4, text);
					break;
				case "DOWN":
					Gfx.Rect(x + num4, num + 2f * num4, num4, num4, text);
					break;
				case "LEFT":
					Gfx.Rect(x, num + num4, num4, num4, text);
					break;
				default:
					Gfx.Rect(x + 2f * num4, num + num4, num4, num4, text);
					break;
				}
				return h;
			}
		}
		Gfx.Rect(x, num, h, h, Theme.Text);
		Gfx.TextMid(p, x + h / 2f, cy, h / 85f, new Col(15, 15, 18), Align.Center);
		return Math.Max(h, Gfx.TextWidth(p, h / 85f) + 10f);
	}

	public static bool Reg(string id, float x, float y, float w, float h)
	{
		if (Blocked || Passive)
		{
			return false;
		}
		order.Add(id);
		rects[id] = (x, y, w, h);
		bool num = Hover(x, y, w, h);
		if (num && mouseMoved && EditingId == null)
		{
			FocusId = id;
		}
		return num;
	}

	public static void Ghost(string id)
	{
		if (!Blocked)
		{
			order.Add(id);
		}
	}

	public static bool Focused(string id)
	{
		return FocusId == id;
	}

	public static bool Activated(string id, bool hov)
	{
		if (Blocked || Passive || !Live)
		{
			return false;
		}
		int num;
		if (!hov || !MouseClicked)
		{
			if (FocusId == id)
			{
				num = (enter ? 1 : 0);
				if (num != 0)
				{
					goto IL_0035;
				}
			}
			else
			{
				num = 0;
			}
			goto IL_003b;
		}
		num = 1;
		goto IL_0035;
		IL_0035:
		enter = false;
		goto IL_003b;
		IL_003b:
		return (byte)num != 0;
	}

	public static float Anim(string key, float target, float speed = 14f)
	{
		anims.TryGetValue(key, out var value);
		value += (target - value) * Math.Min(1f, speed * LastDt);
		anims[key] = value;
		return value;
	}

	public static bool Button(string id, float x, float y, float w, float h, string label, BtnStyle style = BtnStyle.Normal, bool enabled = true, float textScale = 0.32f)
	{
		bool flag = enabled && Reg(id, x, y, w, h);
		float num = Anim(id, (enabled && (Focused(id) || flag)) ? 1f : 0f);
		Col c = (enabled ? ((style == BtnStyle.Primary) ? Theme.OnAccent : Theme.Text) : Theme.Dim);
		Gfx.Rect(x, y, w, h, style switch
		{
			BtnStyle.Primary => Col.Lerp(Theme.AccentDim, Theme.Accent, 0.55f + 0.45f * num),
			BtnStyle.Danger => Col.Lerp(new Col(70, 28, 32), new Col(190, 45, 55), num),
			BtnStyle.Ghost => Col.Lerp(Theme.Surface.WithAlpha(0), Theme.SurfaceHi, num),
			_ => Col.Lerp(Theme.Surface, Theme.SurfaceHi, num),
		});
		if (style == BtnStyle.Normal || style == BtnStyle.Ghost)
		{
			Gfx.Frame(x, y, w, h, 1f, Col.Lerp(Theme.Border, Theme.Accent, num));
		}
		string s = label;
		if (Gfx.TextWidth(label, textScale) > w - 14f)
		{
			s = Gfx.Fit(label, w - 14f, textScale);
			if (Hover(x, y, w, h) || Focused(id))
			{
				Tooltip = label;
			}
		}
		Gfx.TextMid(s, x + w / 2f, y + h / 2f, textScale, c, Align.Center);
		int num2;
		if (enabled)
		{
			num2 = (Activated(id, flag) ? 1 : 0);
			if (num2 != 0)
			{
				Gfx.Sound("SELECT");
			}
		}
		else
		{
			num2 = 0;
		}
		return (byte)num2 != 0;
	}

	public static bool Toggle(string id, float x, float y, float w, float h, ref bool value)
	{
		bool flag = Reg(id, x, y, w, h);
		bool num = Activated(id, flag);
		if (num)
		{
			value = !value;
			Gfx.Sound(value ? "SELECT" : "BACK");
		}
		DrawSwitch(id, x, y, w, h, value, Focused(id) || flag);
		return num;
	}

	public static void DrawSwitch(string id, float x, float y, float w, float h, bool value, bool focus)
	{
		float num = Anim(id + "#sw", value ? 1f : 0f, 16f);
		Gfx.Rect(x, y, w, h, Col.Lerp(Theme.Off, Theme.Accent, num));
		if (focus)
		{
			Gfx.Frame(x - 3f, y - 3f, w + 6f, h + 6f, 2f, Theme.Text.WithAlpha(180));
		}
		float num2 = h - 8f;
		Gfx.Rect(x + 4f + (w - 8f - num2) * num, y + 4f, num2, num2, Theme.Text);
	}

	public static bool Slider(string id, float x, float y, float w, float h, ref int value, int min, int max, Col fill)
	{
		bool flag = Reg(id, x, y, w, h);
		int num = value;
		if (flag && MouseClicked && !Blocked)
		{
			dragId = id;
		}
		if (dragId == id && MouseHeld)
		{
			value = min + (int)Math.Round((float)(max - min) * Math.Max(0f, Math.Min(1f, (MX - x) / w)));
		}
		if (Focused(id))
		{
			int num2 = Math.Max(1, (max - min) / 32);
			if (left)
			{
				value -= num2;
				horizontalUsed = true;
			}
			if (right)
			{
				value += num2;
				horizontalUsed = true;
			}
		}
		value = Math.Max(min, Math.Min(max, value));
		float num3 = (float)(value - min) / (float)(max - min);
		float num4 = 8f;
		float y2 = y + (h - num4) / 2f;
		Gfx.Rect(x, y2, w, num4, Theme.Off);
		Gfx.Rect(x, y2, w * num3, num4, fill);
		float num5 = ((Focused(id) || flag || dragId == id) ? 14f : 10f);
		Gfx.Rect(x + w * num3 - num5 / 2f, y + (h - num5 * 1.6f) / 2f, num5, num5 * 1.6f, Theme.Text);
		return value != num;
	}

	public static int Selector(string id, float x, float y, float w, float h, string value)
	{
		bool flag = Reg(id, x, y, w, h);
		float t = Anim(id, (Focused(id) || flag) ? 1f : 0f);
		Gfx.Rect(x, y, w, h, Col.Lerp(Theme.Surface, Theme.SurfaceHi, t));
		Gfx.Frame(x, y, w, h, 1f, Col.Lerp(Theme.Border, Theme.Accent, t));
		bool flag2 = Hover(x, y, h, h);
		bool flag3 = Hover(x + w - h, y, h, h);
		Gfx.TextMid("<", x + h / 2f, y + h / 2f, 0.4f, flag2 ? Theme.Accent : Theme.Muted, Align.Center);
		Gfx.TextMid(">", x + w - h / 2f, y + h / 2f, 0.4f, flag3 ? Theme.Accent : Theme.Muted, Align.Center);
		Gfx.TextMid(Gfx.Fit(value, w - 2f * h - 8f, 0.32f), x + w / 2f, y + h / 2f, 0.32f, Theme.Text, Align.Center);
		int num = 0;
		if (Blocked)
		{
			return 0;
		}
		if (MouseClicked && flag2)
		{
			num = -1;
		}
		else if (MouseClicked && (flag3 || (flag && !flag2)))
		{
			num = 1;
		}
		if (Focused(id))
		{
			if (left)
			{
				num = -1;
				horizontalUsed = true;
			}
			if (right)
			{
				num = 1;
				horizontalUsed = true;
			}
			if (enter)
			{
				num = 1;
				enter = false;
			}
		}
		if (num != 0)
		{
			Gfx.Sound("NAV_LEFT_RIGHT");
		}
		return num;
	}

	public static bool TextField(string id, float x, float y, float w, float h, ref string value, string placeholder = "", bool allowEmpty = false)
	{
		bool flag = EditingId == id;
		bool flag2 = Reg(id, x, y, w, h);
		float num = x + w - 40f - 6f;
		if (flag && MouseClicked && Hover(num, y + 6f, 40f, h - 12f))
		{
			TextInput.Toggle();
			MouseClicked = false;
		}
		bool flag3 = false;
		if (Pad.Typing(id))
		{
			if (Pad.KeyboardDone(id, out var text))
			{
				text = (text ?? "").Trim();
				if (text != (value ?? ""))
				{
					value = text;
					flag3 = true;
				}
			}
		}
		else if (!flag && Activated(id, flag2))
		{
			if (Pad.Active)
			{
				Pad.OpenKeyboard(id, value);
			}
			else
			{
				EditingId = id;
				EditBuffer.Clear().Append(value ?? "");
				flag = true;
			}
			Gfx.Sound("SELECT");
		}
		else if (flag && MouseClicked && !flag2)
		{
			editCommit = true;
		}
		bool result = flag3;
		if (flag && editCommit)
		{
			editCommit = false;
			EditingId = null;
			flag = false;
			string text2 = EditBuffer.ToString().Trim();
			if ((text2.Length > 0 || allowEmpty) && text2 != value)
			{
				value = text2;
				result = true;
			}
		}
		float t = Anim(id, (flag || Focused(id) || flag2) ? 1f : 0f);
		Gfx.Rect(x, y, w, h, flag ? Theme.SurfaceHi : Col.Lerp(Theme.Surface, Theme.SurfaceHi, t));
		Gfx.Frame(x, y, w, h, flag ? 2f : 1f, flag ? Theme.Accent : Col.Lerp(Theme.Border, Theme.Accent, t));
		string text3 = (flag ? EditBuffer.ToString() : value);
		bool flag4 = string.IsNullOrEmpty(text3);
		string s = (flag4 ? placeholder : text3);
		s = Gfx.Fit(s, w - 28f - (flag ? 46f : 0f), 0.32f);
		if (flag)
		{
			bool flag5 = Hover(num, y + 6f, 40f, h - 12f);
			Gfx.Rect(num, y + 6f, 40f, h - 12f, flag5 ? Theme.Accent : Theme.Surface);
			Gfx.TextMid(TextInput.TypesRussian ? "RU" : "EN", num + 20f, y + h / 2f, 0.28f, flag5 ? Theme.OnAccent : Theme.Text, Align.Center);
			if (flag5)
			{
				Tooltip = "Alt+Shift / Ctrl+Shift";
			}
		}
		Gfx.TextMid(s, x + 12f, y + h / 2f, 0.32f, flag4 ? Theme.Dim : Theme.Text);
		if (flag && (int)(Time * 2f) % 2 == 0)
		{
			Gfx.Rect(x + 12f + (flag4 ? 0f : Gfx.TextWidth(s, 0.32f)) + 2f, y + h * 0.25f, 2f, h * 0.5f, Theme.Accent);
		}
		return result;
	}

	public static bool FeedEdit(KeyEventArgs e, int maxLen = 32)
	{
		if (EditingId == null)
		{
			return false;
		}
		if (TextInput.IsSwitch(e))
		{
			TextInput.Toggle();
			return true;
		}
		switch (e.KeyCode)
		{
		case Keys.Return:
			editCommit = true;
			return true;
		case Keys.Escape:
			EditingId = null;
			Gfx.Sound("BACK");
			return true;
		case Keys.Back:
			if (EditBuffer.Length > 0)
			{
				EditBuffer.Length--;
			}
			return true;
		default:
		{
			string text = TextInput.ToText(e);
			if (text != null && EditBuffer.Length + text.Length <= maxLen)
			{
				EditBuffer.Append(text);
			}
			return true;
		}
		}
	}

	public static void Scroll(ref int first, int count, int visible, Func<int, string> idOf, float x, float y, float w, float h)
	{
		if (Hover(x, y, w, h) && Wheel != 0)
		{
			first -= Wheel;
		}
		if (KeyboardMoved)
		{
			for (int i = 0; i < count; i++)
			{
				if (idOf(i) == FocusId)
				{
					if (i < first)
					{
						first = i;
					}
					if (i >= first + visible)
					{
						first = i - visible + 1;
					}
				}
			}
		}
		first = Math.Max(0, Math.Min(Math.Max(0, count - visible), first));
		if (count <= visible)
		{
			return;
		}
		string text = "scroll#" + idOf(0);
		float num = Math.Max(24f, h * (float)visible / (float)count);
		float x2 = x + w + 2f;
		float w2 = 14f;
		int num2;
		if (Hover(x2, y, w2, h))
		{
			num2 = ((!Blocked) ? 1 : 0);
			if (num2 != 0 && MouseClicked)
			{
				dragId = text;
			}
		}
		else
		{
			num2 = 0;
		}
		if (dragId == text && MouseHeld)
		{
			float num3 = Math.Max(0f, Math.Min(1f, (MY - y - num / 2f) / Math.Max(1f, h - num)));
			first = (int)Math.Round(num3 * (float)(count - visible));
		}
		first = Math.Max(0, Math.Min(count - visible, first));
		float y2 = y + (h - num) * (float)first / (float)(count - visible);
		bool flag = num2 != 0 || dragId == text;
		Gfx.Rect(x + w + 6f, y, flag ? 5 : 3, h, Theme.Surface);
		Gfx.Rect(x + w + 6f, y2, flag ? 5 : 3, num, flag ? Theme.Text : Theme.Muted);
	}
}
