using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Gangs;
using GSSI.Ui;

namespace GSSI.Jobs;

public class SkinChanger
{
	private const string FileName = "skins.json";

	private SkinFile data = new SkinFile();

	private float nextCheck;

	private bool switching;

	private float resumeAt;

	private bool respawning;

	private static SkinChanger instance;

	public Func<bool> Busy = () => false;

	private static readonly uint[] StoryModels = new uint[3] { 225514697u, 2602752943u, 2608926626u };

	private static readonly string[] StoryKeys = new string[3] { "michael", "franklin", "trevor" };

	private static readonly string[] StoryModelNames = new string[3] { "player_zero", "player_one", "player_two" };

	private float startAt;

	private static readonly bool IsLegacy = DetectLegacy();

	private float lastOnAt = -1000f;

	private int quickRepeats;

	private bool tookOff = true;

	private static readonly string[] ShopScripts = new string[5] { "gunclub_shop", "clothes_shop_sp", "hairdo_shop_sp", "tattoo_shop", "carmod_shop" };

	private float nextFallCheck;

	private int fallChecks;

	private static float lastSwap = -1000f;

	public const int Components = 12;

	public bool Enabled => data.Enabled;

	public string Model => data.Model;

	public IReadOnlyList<string> Recent => data.Recent;

	public static string ProxyCharacter
	{
		get
		{
			if (instance == null || string.IsNullOrEmpty(instance.data.Base))
			{
				return null;
			}
			if (StoryKeyOf(Game.Player.Character) != null)
			{
				return null;
			}
			return instance.data.Base;
		}
	}

	public bool CanEditLook
	{
		get
		{
			if (data.Enabled)
			{
				return Wearing(Game.Player.Character);
			}
			return false;
		}
	}

	public SkinChanger()
	{
		instance = this;
	}

	private static string StoryKeyOf(Ped p)
	{
		if (p == null || !p.Exists())
		{
			return null;
		}
		int num = Array.IndexOf(StoryModels, (uint)p.Model.Hash);
		if (num >= 0)
		{
			return StoryKeys[num];
		}
		return null;
	}

	public void Load()
	{
		data = Storage.Load<SkinFile>("skins.json") ?? new SkinFile();
		if (data.Recent == null)
		{
			data.Recent = new List<string>();
		}
		if (data.Looks == null)
		{
			data.Looks = new Dictionary<string, int[]>();
		}
		lastSwap = GSSI.Ui.Ui.Time;
		startAt = (IsLegacy ? (GSSI.Ui.Ui.Time + 8f) : 0f);
	}

	private static bool DetectLegacy()
	{
		try
		{
			return !Path.GetFileNameWithoutExtension(Process.GetCurrentProcess().MainModule.FileName).EndsWith("_Enhanced", StringComparison.OrdinalIgnoreCase);
		}
		catch
		{
			return false;
		}
	}

	public void Save()
	{
		Storage.Save("skins.json", data);
	}

	public void Reset()
	{
		if (data.Enabled)
		{
			TakeOff();
		}
		data = new SkinFile();
		Storage.Delete("skins.json");
	}

	public void Choose(string model)
	{
		data.Model = model;
		data.Recent.Remove(model);
		data.Recent.Insert(0, model);
		if (data.Recent.Count > 12)
		{
			data.Recent.RemoveRange(12, data.Recent.Count - 12);
		}
		data.Enabled = true;
		Save();
		PutOn();
	}

	public void SetEnabled(bool on)
	{
		if (!on || !string.IsNullOrEmpty(data.Model))
		{
			data.Enabled = on;
			Save();
			if (on)
			{
				PutOn();
			}
			else
			{
				TakeOff();
			}
		}
	}

	public void Tick()
	{
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return;
		}
		Rescue();
		if (Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS))
		{
			switching = true;
		}
		else if (switching)
		{
			switching = false;
			string text = StoryKeyOf(character);
			if (data.Enabled && text != null)
			{
				data.Enabled = false;
				data.Base = text;
				Save();
				Toast.Show(Loc.T("skin.title"), Loc.T("skin.off.switch"), Theme.Accent);
			}
		}
		else
		{
			if (string.IsNullOrEmpty(data.Base) || Busy())
			{
				return;
			}
			bool isDead = character.IsDead;
			bool flag = Function.Call<bool>(Hash.IS_PLAYER_BEING_ARRESTED, Game.Player, true);
			if ((isDead || flag) && StoryKeyOf(character) == null)
			{
				TakeOff(log: false);
				if (isDead)
				{
					Function.Call(Hash.SET_ENTITY_HEALTH, Game.Player.Character, 0, 0);
				}
				Log.Write("Skin: " + (isDead ? "died" : "busted") + " as " + data.Model + ", back to " + data.Base + " for the respawn.");
				respawning = true;
				nextCheck = GSSI.Ui.Ui.Time + 3f;
				return;
			}
			if (isDead || flag)
			{
				respawning = true;
				return;
			}
			if (respawning)
			{
				if (Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT) || Function.Call<bool>(Hash.IS_SCREEN_FADING_IN) || !Function.Call<bool>(Hash.IS_PLAYER_CONTROL_ON, Game.Player) || !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, character))
				{
					resumeAt = GSSI.Ui.Ui.Time + 2f;
					return;
				}
				if (GSSI.Ui.Ui.Time < resumeAt)
				{
					return;
				}
				respawning = false;
			}
			if (!data.Enabled || string.IsNullOrEmpty(data.Model) || GSSI.Ui.Ui.Time < nextCheck || GSSI.Ui.Ui.Time < startAt)
			{
				return;
			}
			nextCheck = GSSI.Ui.Ui.Time + 0.3f;
			if (isDead || flag || Game.IsLoading || Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT))
			{
				return;
			}
			bool flag2 = Function.Call<bool>(Hash.GET_MISSION_FLAG);
			bool isCutsceneActive = Game.IsCutsceneActive;
			bool flag3 = InShop(character);
			bool num = flag2 || isCutsceneActive || flag3;
			Model model = ModelCatalog.ToModel(data.Model);
			bool flag4 = character.Model.Hash == model.Hash;
			if (num)
			{
				if (flag4)
				{
					TakeOff(log: false);
					Log.Write($"Skin: off for now (mission {flag2}, cutscene {isCutsceneActive}, shop {flag3}).");
				}
				tookOff = true;
				return;
			}
			if (flag4)
			{
				tookOff = false;
				return;
			}
			if (!tookOff && GSSI.Ui.Ui.Time - lastOnAt < 5f)
			{
				quickRepeats++;
				float num2 = ((quickRepeats == 1) ? 4f : 15f);
				Log.Write(string.Format("Skin: model changed by something else (now {0}), retry in {1:0} s.", StoryKeyOf(character) ?? ((uint)character.Model.Hash).ToString("X8"), num2));
				nextCheck = GSSI.Ui.Ui.Time + num2;
				lastOnAt = -1000f;
				return;
			}
			if (GSSI.Ui.Ui.Time - lastOnAt > 60f)
			{
				quickRepeats = 0;
			}
			tookOff = false;
			PutOn();
			lastOnAt = GSSI.Ui.Ui.Time;
		}
	}

	private static bool InShop(Ped p)
	{
		if (Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, p) == 0)
		{
			return false;
		}
		string[] shopScripts = ShopScripts;
		foreach (string input in shopScripts)
		{
			if (Function.Call<int>(Hash.GET_NUMBER_OF_THREADS_RUNNING_THE_SCRIPT_WITH_THIS_HASH, Game.GenerateHash(input)) > 0)
			{
				return true;
			}
		}
		return false;
	}

	public void DrawHud()
	{
		if (ProxyCharacter != null && !Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE))
		{
			Gfx.Text($"${Wallet.Money:N0}", Gfx.VW - 40f, 112f, 0.46f, new Col(114, 204, 114), Align.Right, 0, shadow: true);
		}
	}

	private void PutOn()
	{
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return;
		}
		Model m = ModelCatalog.ToModel(data.Model);
		if (!Spawn.Known(m) || !m.IsPed)
		{
			Toast.Show(Loc.T("skin.title"), data.Model, Theme.Accent, Loc.T("skin.bad"));
			data.Enabled = false;
			Save();
		}
		else if (character.Model.Hash != m.Hash && Spawn.Load(m, 3000))
		{
			string text = StoryKeyOf(character);
			if (text != null)
			{
				data.Base = text;
				SaveOutfit(character);
			}
			Swap(m);
			m.MarkAsNoLongerNeeded();
			ApplyLook(Game.Player.Character);
			Save();
			Log.Write("Skin: " + data.Model + " on over " + data.Base + ".");
		}
	}

	private void TakeOff(bool log = true)
	{
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists() || StoryKeyOf(character) != null)
		{
			return;
		}
		int num = Array.IndexOf(StoryKeys, data.Base ?? "");
		if (num < 0)
		{
			num = 1;
		}
		Model m = new Model(StoryModelNames[num]);
		if (Spawn.Load(m, 3000))
		{
			Swap(m);
			m.MarkAsNoLongerNeeded();
			if (data.HasOutfit)
			{
				LoadOutfit(Game.Player.Character);
			}
			if (log)
			{
				Log.Write("Skin off: back to " + StoryKeys[num] + ".");
			}
		}
	}

	private static void Swap(Model m)
	{
		Ped character = Game.Player.Character;
		List<(uint, int)> list = new List<(uint, int)>();
		uint current = (uint)character.Weapons.Current.Hash;
		foreach (WeaponHash value in Enum.GetValues(typeof(WeaponHash)))
		{
			if (value != WeaponHash.Unarmed && Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, character, (uint)value, false))
			{
				list.Add(((uint)value, Function.Call<int>(Hash.GET_AMMO_IN_PED_WEAPON, character, (uint)value)));
			}
		}
		float num = ((character.MaxHealth > 0) ? ((float)character.Health / (float)character.MaxHealth) : 1f);
		int armor = character.Armor;
		Vehicle currentVehicle = character.CurrentVehicle;
		int num2 = (int)((currentVehicle != null && currentVehicle.Exists()) ? character.SeatIndex : VehicleSeat.None);
		Function.Call(Hash.SET_PLAYER_MODEL, Game.Player, m.Hash);
		lastSwap = GSSI.Ui.Ui.Time;
		character = Game.Player.Character;
		if (num2 != -3 && currentVehicle.Exists() && !character.IsInVehicle(currentVehicle))
		{
			Function.Call(Hash.SET_PED_INTO_VEHICLE, character, currentVehicle, num2);
		}
		Function.Call(Hash.SET_PED_DEFAULT_COMPONENT_VARIATION, character);
		foreach (var (num3, val) in list)
		{
			Function.Call(Hash.GIVE_WEAPON_TO_PED, character, num3, Math.Max(val, 1), false, false);
		}
		if (list.Any<(uint, int)>(((uint hash, int ammo) w) => w.hash == current))
		{
			Function.Call(Hash.SET_CURRENT_PED_WEAPON, character, current, true);
		}
		character.Health = Math.Max(1, (int)((float)character.MaxHealth * num));
		character.Armor = armor;
		Function.Call(Hash.SET_ENTITY_COLLISION, character, true, true);
		Function.Call(Hash.FREEZE_ENTITY_POSITION, character, false);
		Function.Call(Hash.SET_ENTITY_VISIBLE, character, true, false);
	}

	private static bool UnderMap(Ped p)
	{
		Vector3 position = p.Position;
		OutputArgument outputArgument = new OutputArgument();
		if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, position.X, position.Y, position.Z + 1f, outputArgument, false, false))
		{
			return false;
		}
		return p.Velocity.Z < -6f;
	}

	private static bool LiftOut(Ped p)
	{
		Vector3 position = p.Position;
		OutputArgument outputArgument = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, position.X, position.Y, 1000f, outputArgument, false, false))
		{
			return false;
		}
		Function.Call(Hash.SET_ENTITY_COLLISION, p, true, true);
		Function.Call(Hash.FREEZE_ENTITY_POSITION, p, false);
		Function.Call(Hash.SET_ENTITY_COORDS, p, position.X, position.Y, outputArgument.GetResult<float>() + 1f, false, false, false, false);
		return true;
	}

	public void Rescue()
	{
		if (GSSI.Ui.Ui.Time < nextFallCheck)
		{
			return;
		}
		nextFallCheck = GSSI.Ui.Ui.Time + 1f;
		if (Game.GameTime < global::TeleGuard.Until) { fallChecks = 0; return; }
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists() || character.IsDead || character.IsInVehicle() || Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, character) != 0 || string.IsNullOrEmpty(data.Base) || GSSI.Ui.Ui.Time - lastSwap > 60f)
		{
			return;
		}
		if (!UnderMap(character))
		{
			fallChecks = 0;
		}
		else if (++fallChecks >= 2)
		{
			fallChecks = 0;
			Vector3 position = character.Position;
			if (LiftOut(character))
			{
				Log.Write($"Skin: player under the map at {position} (no ground below, falling), lifted out.");
			}
		}
	}

	private void SaveOutfit(Ped p)
	{
		for (int i = 0; i < 12; i++)
		{
			data.Drawable[i] = Function.Call<int>(Hash.GET_PED_DRAWABLE_VARIATION, p, i);
			data.Texture[i] = Function.Call<int>(Hash.GET_PED_TEXTURE_VARIATION, p, i);
			data.Palette[i] = Function.Call<int>(Hash.GET_PED_PALETTE_VARIATION, p, i);
		}
		for (int j = 0; j < 8; j++)
		{
			data.Prop[j] = Function.Call<int>(Hash.GET_PED_PROP_INDEX, p, j);
			data.PropTexture[j] = Function.Call<int>(Hash.GET_PED_PROP_TEXTURE_INDEX, p, j);
		}
		data.HasOutfit = true;
	}

	private void LoadOutfit(Ped p)
	{
		for (int i = 0; i < 12; i++)
		{
			Function.Call(Hash.SET_PED_COMPONENT_VARIATION, p, i, data.Drawable[i], data.Texture[i], data.Palette[i]);
		}
		for (int j = 0; j < 8; j++)
		{
			if (data.Prop[j] < 0)
			{
				Function.Call(Hash.CLEAR_PED_PROP, p, j);
			}
			else
			{
				Function.Call(Hash.SET_PED_PROP_INDEX, p, j, data.Prop[j], data.PropTexture[j], true);
			}
		}
	}

	private bool Wearing(Ped p)
	{
		if (p != null && p.Exists() && !string.IsNullOrEmpty(data.Model))
		{
			return p.Model.Hash == ModelCatalog.ToModel(data.Model).Hash;
		}
		return false;
	}

	public int Drawables(int c)
	{
		return Function.Call<int>(Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, Game.Player.Character, c);
	}

	public int Textures(int c, int d)
	{
		return Function.Call<int>(Hash.GET_NUMBER_OF_PED_TEXTURE_VARIATIONS, Game.Player.Character, c, d);
	}

	public int Drawable(int c)
	{
		return Function.Call<int>(Hash.GET_PED_DRAWABLE_VARIATION, Game.Player.Character, c);
	}

	public int Texture(int c)
	{
		return Function.Call<int>(Hash.GET_PED_TEXTURE_VARIATION, Game.Player.Character, c);
	}

	public void SetPart(int c, int d, int t)
	{
		Ped character = Game.Player.Character;
		if (CanEditLook)
		{
			if (!Function.Call<bool>(Hash.IS_PED_COMPONENT_VARIATION_VALID, character, c, d, t))
			{
				t = 0;
			}
			Function.Call(Hash.SET_PED_COMPONENT_VARIATION, character, c, d, t, 0);
			RememberLook(character);
		}
	}

	public void RandomLook()
	{
		Ped character = Game.Player.Character;
		if (CanEditLook)
		{
			Function.Call(Hash.SET_PED_RANDOM_COMPONENT_VARIATION, character, 0);
			RememberLook(character);
		}
	}

	public void DefaultLook()
	{
		Ped character = Game.Player.Character;
		if (CanEditLook)
		{
			Function.Call(Hash.SET_PED_DEFAULT_COMPONENT_VARIATION, character);
			data.Looks.Remove(data.Model);
			Save();
		}
	}

	public int[] LookFor(string model)
	{
		if (model == null || data.Looks == null || !data.Looks.TryGetValue(model, out var value))
		{
			return null;
		}
		return value;
	}

	private void RememberLook(Ped p)
	{
		int[] array = new int[24];
		for (int i = 0; i < 12; i++)
		{
			array[i] = Function.Call<int>(Hash.GET_PED_DRAWABLE_VARIATION, p, i);
			array[12 + i] = Function.Call<int>(Hash.GET_PED_TEXTURE_VARIATION, p, i);
		}
		data.Looks[data.Model] = array;
		Save();
	}

	private void ApplyLook(Ped p)
	{
		if (!data.Looks.TryGetValue(data.Model, out var value) || value == null || value.Length < 24)
		{
			return;
		}
		for (int i = 0; i < 12; i++)
		{
			if (Function.Call<bool>(Hash.IS_PED_COMPONENT_VARIATION_VALID, p, i, value[i], value[12 + i]))
			{
				Function.Call(Hash.SET_PED_COMPONENT_VARIATION, p, i, value[i], value[12 + i], 0);
			}
		}
	}

	public void Shutdown()
	{
		Save();
	}
}
