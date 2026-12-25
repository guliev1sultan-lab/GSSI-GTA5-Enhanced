using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal sealed class Wardrobe
{
	private const int Outfits = 10;

	private static readonly int[] Comps = new int[12] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 };

	private static readonly string[] CompNames = new string[12]
	{
		"Голова", "Маска / борода", "Причёска", "Руки / торс", "Низ", "Кисти / сумка", "Обувь", "Украшения", "Аксессуары", "Бронежилет / доп.", "Наклейки", "Верх"
	};

	private static readonly int[] Props = new int[5] { 0, 1, 2, 6, 7 };

	private static readonly string[] PropNames = new string[5] { "Головные уборы", "Очки", "Серьги", "Часы", "Браслеты" };

	private static readonly float[] CompFocus = new float[12] { 0.62f, 0.6f, 0.62f, 0.2f, -0.35f, 0.05f, -0.65f, 0.35f, 0.25f, 0.25f, 0.2f, 0.2f };

	private static readonly float[] PropFocus = new float[5] { 0.62f, 0.6f, 0.6f, 0.05f, 0.05f };

	private static Wardrobe current;

	private static int closedAt = -100000;

	private readonly ObjectPool pool;

	private readonly NativeMenu menu = new NativeMenu("", "Гардероб");

	private readonly NativeMenu slots = new NativeMenu("", "Слоты нарядов");

	private readonly List<NativeMenu> subs = new List<NativeMenu>();

	private Camera cam;

	private Vector3 camBase;

	private PlayerState state;

	private Action save;

	private string snapshot;

	private bool active;

	private bool kept;

	internal bool Visible => menu.Visible || slots.Visible || AnySubVisible();

	internal Wardrobe(ObjectPool pool)
	{
		this.pool = pool;
		pool.Add(menu);
		pool.Add(slots);
		slots.Shown += delegate { Focus(0.15f); };
		menu.Shown += delegate { Focus(0.15f); };
	}

	private bool AnySubVisible()
	{
		for (int i = 0; i < subs.Count; i++)
		{
			if (subs[i].Visible)
			{
				return true;
			}
		}
		return false;
	}

	internal void Open(PlayerState s, Action saveState)
	{
		state = s;
		save = saveState;
		Ped character = Game.Player.Character;
		character.Task.ClearAll();
		snapshot = Capture();
		kept = false;
		Vector3 position = character.Position + character.ForwardVector * 1.9f + new Vector3(0f, 0f, 0.35f);
		camBase = position;
		cam = World.CreateCamera(position, Vector3.Zero, 45f);
		cam.PointAt(character.Position + new Vector3(0f, 0f, 0.15f));
		World.RenderingCamera = cam;
		int items = Build();
		GssiLog.Write("wardrobe: open, items " + items);
		current = this;
		active = true;
		menu.Visible = true;
	}

	internal void Close()
	{
		menu.Visible = false;
		slots.Visible = false;
		for (int i = 0; i < subs.Count; i++)
		{
			subs[i].Visible = false;
		}
		Finish();
	}

	internal static void TickAll()
	{
		Wardrobe w = current;
		bool recent = Game.GameTime - closedAt < 700;
		if (w != null && w.active)
		{
			Game.DisableControlThisFrame(Control.FrontendPause);
			Game.DisableControlThisFrame(Control.FrontendPauseAlternate);
			if (!w.Visible)
			{
				w.Finish();
				return;
			}
			w.Wheel();
		}
		else if (recent)
		{
			Game.DisableControlThisFrame(Control.FrontendPause);
			Game.DisableControlThisFrame(Control.FrontendPauseAlternate);
		}
	}

	private void Wheel()
	{
		bool up = Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, 241) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 241);
		bool down = Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, 242) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 242);
		if (!up && !down)
		{
			return;
		}
		NativeMenu shown = null;
		for (int i = 0; i < subs.Count; i++)
		{
			if (subs[i].Visible)
			{
				shown = subs[i];
			}
		}
		if (shown == null)
		{
			return;
		}
		NativeSlidableItem item = shown.SelectedItem as NativeSlidableItem;
		if (item == null)
		{
			return;
		}
		if (up)
		{
			item.GoLeft();
		}
		else
		{
			item.GoRight();
		}
	}

	private void Focus(float dz)
	{
		if (cam == null)
		{
			return;
		}
		Ped character = Game.Player.Character;
		cam.Position = camBase + new Vector3(0f, 0f, dz - 0.15f);
		cam.PointAt(character.Position + new Vector3(0f, 0f, dz));
	}

	private void Finish()
	{
		if (!active)
		{
			return;
		}
		active = false;
		if (!kept && snapshot != null)
		{
			Apply(snapshot);
		}
		if (cam != null)
		{
			World.RenderingCamera = null;
			cam.Delete();
			cam = null;
		}
		closedAt = Game.GameTime;
		if (current == this)
		{
			current = null;
		}
	}

	private static string ComponentKey(int c, int d, int t)
	{
		return "c" + c + ":" + d + ":" + t;
	}

	private static string LookKey()
	{
		return "wardrobe.look." + Game.Player.Character.Model.Hash;
	}

	private void ClearSubs()
	{
		for (int i = 0; i < subs.Count; i++)
		{
			pool.Remove(subs[i]);
		}
		subs.Clear();
		menu.Clear();
	}

	private int Build()
	{
		ClearSubs();
		Ped character = Game.Player.Character;
		int total = 0;
		for (int i = 0; i < Comps.Length; i++)
		{
			int comp = Comps[i];
			List<int> models = new List<int>();
			int count = Function.Call<int>(Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, character, comp);
			for (int j = 0; j < count; j++)
			{
				int tex = Math.Max(1, Function.Call<int>(Hash.GET_NUMBER_OF_PED_TEXTURE_VARIATIONS, character, comp, j));
				int valid = 0;
				for (int k = 0; k < tex; k++)
				{
					if (Function.Call<bool>(Hash.IS_PED_COMPONENT_VARIATION_VALID, character, comp, j, k))
					{
						valid++;
					}
				}
				if (valid > 0)
				{
					models.Add(j);
					total += valid;
				}
			}
			if (models.Count < 2)
			{
				continue;
			}
			AddComponentSection(CompNames[i], comp, models, CompFocus[i]);
		}
		for (int i = 0; i < Props.Length; i++)
		{
			int prop = Props[i];
			int count = Function.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_DRAWABLE_VARIATIONS, character, prop);
			if (count < 1)
			{
				continue;
			}
			List<int> models = new List<int>();
			for (int j = 0; j < count; j++)
			{
				models.Add(j);
				total += Math.Max(1, Function.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_TEXTURE_VARIATIONS, character, prop, j));
			}
			AddPropSection(PropNames[i], prop, models, PropFocus[i]);
		}
		NativeSubmenuItem slotItem = menu.AddSubMenu(slots);
		slotItem.Title = "Сохранённые наряды";
		slotItem.Description = "Надеть или сохранить комплект в один из " + Outfits + " слотов.";
		BuildSlots();
		NativeItem saveItem = new NativeItem("Сохранить и выйти", "Оставить этот вид: он запомнится и после перезагрузки.");
		saveItem.Activated += delegate
		{
			KeepLook();
			Close();
		};
		menu.Add(saveItem);
		NativeItem resetItem = new NativeItem("Вернуть как было", "Отменить примерку и выйти.");
		resetItem.Activated += delegate { Close(); };
		menu.Add(resetItem);
		return total;
	}

	private NativeMenu NewSub(string title, float focus)
	{
		NativeMenu sub = new NativeMenu("", title);
		pool.Add(sub);
		subs.Add(sub);
		sub.Shown += delegate { Focus(focus); };
		NativeSubmenuItem it = menu.AddSubMenu(sub);
		it.Title = title;
		it.Description = "Листайте стрелками или колесом мыши. ПКМ — назад.";
		return sub;
	}

	private static List<int> ValidTextures(Ped ped, int comp, int drawable)
	{
		List<int> list = new List<int>();
		int tex = Math.Max(1, Function.Call<int>(Hash.GET_NUMBER_OF_PED_TEXTURE_VARIATIONS, ped, comp, drawable));
		for (int k = 0; k < tex; k++)
		{
			if (Function.Call<bool>(Hash.IS_PED_COMPONENT_VARIATION_VALID, ped, comp, drawable, k))
			{
				list.Add(k);
			}
		}
		return list;
	}

	private static void FillColors(NativeListItem<string> colorItem, List<int> textures, int pick)
	{
		colorItem.Clear();
		for (int i = 0; i < textures.Count; i++)
		{
			colorItem.Add("цвет " + (textures[i] + 1) + " (" + (i + 1) + "/" + textures.Count + ")");
		}
		if (pick >= 0 && pick < textures.Count)
		{
			colorItem.SelectedIndex = pick;
		}
	}

	private void AddComponentSection(string title, int comp, List<int> models, float focus)
	{
		NativeMenu sub = NewSub(title, focus);
		Ped ped = Game.Player.Character;
		List<string> names = new List<string>();
		for (int i = 0; i < models.Count; i++)
		{
			names.Add(title + " " + (models[i] + 1) + "  (" + (i + 1) + "/" + models.Count + ")");
		}
		NativeListItem<string> modelItem = new NativeListItem<string>("Модель", names.ToArray());
		NativeListItem<string> colorItem = new NativeListItem<string>("Цвет", "цвет 1");
		int curD = Function.Call<int>(Hash.GET_PED_DRAWABLE_VARIATION, ped, comp);
		int curT = Function.Call<int>(Hash.GET_PED_TEXTURE_VARIATION, ped, comp);
		int mi = models.IndexOf(curD);
		List<int> texNow = new List<int>();
		if (mi >= 0)
		{
			modelItem.SelectedIndex = mi;
			texNow = ValidTextures(ped, comp, curD);
		}
		else
		{
			texNow = ValidTextures(ped, comp, models[0]);
		}
		FillColors(colorItem, texNow, texNow.IndexOf(curT));
		List<int> textures = texNow;
		bool busy = false;
		modelItem.ItemChanged += delegate
		{
			if (busy)
			{
				return;
			}
			busy = true;
			try
			{
				int d = models[modelItem.SelectedIndex];
				textures = ValidTextures(Game.Player.Character, comp, d);
				FillColors(colorItem, textures, 0);
				if (textures.Count > 0)
				{
					Function.Call(Hash.SET_PED_COMPONENT_VARIATION, Game.Player.Character, comp, d, textures[0], 0);
				}
			}
			finally
			{
				busy = false;
			}
		};
		colorItem.ItemChanged += delegate
		{
			if (busy || textures.Count == 0)
			{
				return;
			}
			int d = models[modelItem.SelectedIndex];
			int t = textures[Math.Min(colorItem.SelectedIndex, textures.Count - 1)];
			Function.Call(Hash.SET_PED_COMPONENT_VARIATION, Game.Player.Character, comp, d, t, 0);
		};
		sub.Add(modelItem);
		sub.Add(colorItem);
	}

	private void AddPropSection(string title, int prop, List<int> models, float focus)
	{
		NativeMenu sub = NewSub(title, focus);
		Ped ped = Game.Player.Character;
		List<string> names = new List<string>();
		names.Add("Нет");
		for (int i = 0; i < models.Count; i++)
		{
			names.Add(title + " " + (models[i] + 1) + "  (" + (i + 1) + "/" + models.Count + ")");
		}
		NativeListItem<string> modelItem = new NativeListItem<string>("Модель", names.ToArray());
		NativeListItem<string> colorItem = new NativeListItem<string>("Цвет", "цвет 1");
		int curD = Function.Call<int>(Hash.GET_PED_PROP_INDEX, ped, prop);
		int curT = Function.Call<int>(Hash.GET_PED_PROP_TEXTURE_INDEX, ped, prop);
		if (curD >= 0 && models.IndexOf(curD) >= 0)
		{
			modelItem.SelectedIndex = models.IndexOf(curD) + 1;
		}
		int tc = curD >= 0 ? Math.Max(1, Function.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_TEXTURE_VARIATIONS, ped, prop, curD)) : 1;
		List<int> textures = new List<int>();
		for (int k = 0; k < tc; k++)
		{
			textures.Add(k);
		}
		FillColors(colorItem, textures, curT);
		bool busy = false;
		modelItem.ItemChanged += delegate
		{
			if (busy)
			{
				return;
			}
			busy = true;
			try
			{
				Ped p = Game.Player.Character;
				if (modelItem.SelectedIndex == 0)
				{
					Function.Call(Hash.CLEAR_PED_PROP, p, prop, 0);
					textures = new List<int> { 0 };
					FillColors(colorItem, textures, 0);
					return;
				}
				int d = models[modelItem.SelectedIndex - 1];
				int n = Math.Max(1, Function.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_TEXTURE_VARIATIONS, p, prop, d));
				textures = new List<int>();
				for (int k = 0; k < n; k++)
				{
					textures.Add(k);
				}
				FillColors(colorItem, textures, 0);
				Function.Call(Hash.SET_PED_PROP_INDEX, p, prop, d, 0, true, 0);
			}
			finally
			{
				busy = false;
			}
		};
		colorItem.ItemChanged += delegate
		{
			if (busy || modelItem.SelectedIndex == 0)
			{
				return;
			}
			int d = models[modelItem.SelectedIndex - 1];
			int t = textures[Math.Min(colorItem.SelectedIndex, textures.Count - 1)];
			Function.Call(Hash.SET_PED_PROP_INDEX, Game.Player.Character, prop, d, t, true, 0);
		};
		sub.Add(modelItem);
		sub.Add(colorItem);
	}

	private void WriteState()
	{
		try
		{
			if (save != null)
			{
				save();
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("wardrobe save: " + ex.Message);
		}
	}

	private void KeepLook()
	{
		kept = true;
		state.Data[LookKey()] = Capture();
		WriteState();
		GssiLog.Write("wardrobe: save look");
		Notification.PostTicker("Одежда сохранена.", isImportant: true);
	}

	private void BuildSlots()
	{
		slots.Clear();
		for (int i = 1; i <= Outfits; i++)
		{
			string key = "wardrobe.outfit." + i;
			string value;
			bool has = state.Data.TryGetValue(key, out value) && !string.IsNullOrEmpty(value);
			int n = i;
			NativeItem wear = new NativeItem("Надеть наряд " + i, has ? "Надеть и оставить этот наряд." : "Пусто.");
			wear.Enabled = has;
			wear.Activated += delegate
			{
				Apply(state.Data[key]);
				KeepLook();
				GssiLog.Write("wardrobe: wear slot " + n);
			};
			slots.Add(wear);
		}
		for (int i = 1; i <= Outfits; i++)
		{
			int n = i;
			string key = "wardrobe.outfit." + i;
			NativeItem put = new NativeItem("Сохранить текущий в слот " + i);
			put.Activated += delegate
			{
				state.Data[key] = Capture();
				WriteState();
				GssiLog.Write("wardrobe: save slot " + n);
				Notification.PostTicker("Наряд сохранён в слот " + n + ".", isImportant: true);
				BuildSlots();
			};
			slots.Add(put);
		}
	}

	internal static string Capture()
	{
		Ped character = Game.Player.Character;
		List<string> list = new List<string>();
		for (int i = 0; i < Comps.Length; i++)
		{
			int c = Comps[i];
			list.Add(ComponentKey(c, Function.Call<int>(Hash.GET_PED_DRAWABLE_VARIATION, character, c), Function.Call<int>(Hash.GET_PED_TEXTURE_VARIATION, character, c)));
		}
		for (int i = 0; i < Props.Length; i++)
		{
			int p = Props[i];
			list.Add("p" + p + ":" + Function.Call<int>(Hash.GET_PED_PROP_INDEX, character, p) + ":" + Function.Call<int>(Hash.GET_PED_PROP_TEXTURE_INDEX, character, p));
		}
		return string.Join(";", list.ToArray());
	}

	internal static void Apply(string outfit)
	{
		Ped character = Game.Player.Character;
		string[] array = outfit.Split(';');
		foreach (string text in array)
		{
			string[] array2 = text.Split(':');
			if (array2.Length != 3 || array2[0].Length < 2 || !int.TryParse(array2[0].Substring(1), out var result) || !int.TryParse(array2[1], out var result2) || !int.TryParse(array2[2], out var result3))
			{
				continue;
			}
			if (array2[0][0] == 'c')
			{
				if (Function.Call<bool>(Hash.IS_PED_COMPONENT_VARIATION_VALID, character, result, result2, result3))
				{
					Function.Call(Hash.SET_PED_COMPONENT_VARIATION, character, result, result2, result3, 0);
				}
			}
			else if (result2 < 0)
			{
				Function.Call(Hash.CLEAR_PED_PROP, character, result, 0);
			}
			else
			{
				Function.Call(Hash.SET_PED_PROP_INDEX, character, result, result2, result3, true, 0);
			}
		}
	}

	internal static bool ApplySavedLook(PlayerState s)
	{
		string v;
		if (s == null || !s.Data.TryGetValue(LookKey(), out v) || string.IsNullOrEmpty(v))
		{
			return false;
		}
		Apply(v);
		return true;
	}
}

public sealed class WardrobeScript : Script
{
	private int lastModel;

	private int applyAt = -1;

	private int tries;

	public WardrobeScript()
	{
		Tick += OnTick;
		Interval = 0;
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			Wardrobe.TickAll();
			Ped p = Game.Player.Character;
			if (p == null || !p.Exists())
			{
				return;
			}
			int model = p.Model.Hash;
			if (model != lastModel)
			{
				lastModel = model;
				applyAt = Game.GameTime + 2500;
				tries = 0;
			}
			if (applyAt > 0 && Game.GameTime >= applyAt)
			{
				PlayerState st = GssiLifeScript.Instance == null ? null : GssiLifeScript.Instance.StateForMenu;
				if (st == null || Game.IsLoading || GTA.UI.Screen.IsFadedOut)
				{
					if (++tries < 200)
					{
						applyAt = Game.GameTime + 500;
					}
					else
					{
						applyAt = -1;
					}
					return;
				}
				applyAt = -1;
				if (Wardrobe.ApplySavedLook(st))
				{
					GssiLog.Write("wardrobe: look applied");
				}
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("wardrobe tick: " + ex.Message);
		}
	}
}
