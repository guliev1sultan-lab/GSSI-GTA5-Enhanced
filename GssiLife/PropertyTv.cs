using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class PropertyTv
{
	private const float Volume = -4f;

	internal static readonly string[] Playlists = new string[2] { "PL_STD_CNT", "PL_STD_WZL" };

	private Prop screen;

	private int rt = -1;

	private int channel = -1;

	private string rtName;

	private string key;

	private PlayerState state;

	private Action save;

	internal bool On => channel >= 0;

	internal bool Start(Vector3 centre, float radius, string tvModel, string screenModel, string renderTarget, PlayerState s, Action saveState, string saveKey)
	{
		Stop();
		state = s;
		save = saveState;
		key = saveKey;
		int num = Function.Call<int>(Hash.GET_HASH_KEY, tvModel);
		int num2 = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, centre.X, centre.Y, centre.Z, radius, num, false, false, false);
		Prop prop = ((num2 != 0) ? (Entity.FromHandle(num2) as Prop) : null);
		if (prop == null || !prop.Exists())
		{
			GssiLog.Write("tv: " + tvModel + " not found");
			return false;
		}
		Model model = new Model(screenModel);
		if (!model.IsInCdImage || !model.Request(3000))
		{
			GssiLog.Write("tv: screen model missing " + screenModel);
			return false;
		}
		Vector3 position = prop.Position;
		Vector3 rotation = prop.Rotation;
		screen = World.CreateProp(model, position, dynamic: false, placeOnGround: false);
		model.MarkAsNoLongerNeeded();
		if (screen == null)
		{
			return false;
		}
		screen.Rotation = rotation;
		screen.Position = position;
		screen.IsPositionFrozen = true;
		Function.Call(Hash.SET_ENTITY_LOD_DIST, screen.Handle, 200);
		rtName = renderTarget;
		if (Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_REGISTERED, rtName))
		{
			Function.Call(Hash.RELEASE_NAMED_RENDERTARGET, rtName);
		}
		Function.Call(Hash.REGISTER_NAMED_RENDERTARGET, rtName, false);
		if (!Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_LINKED, model.Hash))
		{
			Function.Call(Hash.LINK_NAMED_RENDERTARGET, model.Hash);
		}
		rt = Function.Call<int>(Hash.GET_NAMED_RENDERTARGET_RENDER_ID, rtName);
		Function.Call(Hash.SET_TV_CHANNEL_PLAYLIST, 0, Playlists[0], false);
		Function.Call(Hash.SET_TV_CHANNEL_PLAYLIST, 1, Playlists[1], false);
		Function.Call(Hash.SET_TV_AUDIO_FRONTEND, false);
		Function.Call(Hash.ATTACH_TV_AUDIO_TO_ENTITY, screen.Handle);
		Function.Call(Hash.ENABLE_MOVIE_SUBTITLES, false);
		if (state != null && state.Data.TryGetValue(key, out var value) && int.TryParse(value, out var result) && result >= 0 && result < Playlists.Length)
		{
			TurnOn(result);
		}
		else
		{
			channel = -1;
			Function.Call(Hash.SET_TV_CHANNEL, -1);
			screen.IsVisible = false;
		}
		GssiLog.Write("tv: " + ((channel >= 0) ? ("on " + Playlists[channel]) : "off") + " screen " + screenModel + " rt " + rtName + "=" + rt);
		return true;
	}

	private void TurnOn(int ch)
	{
		channel = ch;
		screen.IsVisible = true;
		Function.Call(Hash.ATTACH_TV_AUDIO_TO_ENTITY, screen.Handle);
		Function.Call(Hash.SET_TV_CHANNEL, channel);
		Function.Call(Hash.SET_TV_VOLUME, -4f);
	}

	private void DrawChannel()
	{
		Function.Call(Hash.SET_TEXT_RENDER_ID, rt);
		Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 4);
		Function.Call(Hash.SET_SCRIPT_GFX_DRAW_BEHIND_PAUSEMENU, true);
		Function.Call(Hash.DRAW_TV_CHANNEL, 0.5f, 0.5f, 1f, 1f, 0f, 255, 255, 255, 255);
		Function.Call(Hash.SET_TEXT_RENDER_ID, Function.Call<int>(Hash.GET_DEFAULT_SCRIPT_RENDERTARGET_RENDER_ID));
		if (Function.Call<int>(Hash.GET_TV_CHANNEL) != channel)
		{
			Function.Call(Hash.SET_TV_CHANNEL, channel);
		}
	}

	private void Remember()
	{
		if (state == null)
		{
			return;
		}
		if (channel >= 0)
		{
			state.Data[key] = channel.ToString();
		}
		else
		{
			state.Data.Remove(key);
		}
		try
		{
			if (save != null)
			{
				save();
			}
		}
		catch (Exception ex)
		{
			GssiLog.Write("tv save: " + ex.Message);
		}
	}

	internal bool Tick(Ped me, bool menuOpen)
	{
		return Tick(me, menuOpen, remoteControl: false);
	}

	internal bool Tick(Ped me, bool menuOpen, bool remoteControl)
	{
		if (screen == null || !screen.Exists())
		{
			return false;
		}
		if (remoteControl)
		{
			if (channel >= 0)
			{
				DrawChannel();
			}
			if (Game.IsControlJustPressed(Control.Context))
			{
				if (channel < 0)
				{
					TurnOn(new Random().Next(2));
					Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "MICHAEL_SOFA_TV_ON_MASTER", 0, true);
				}
				else
				{
					Function.Call(Hash.SET_TV_CHANNEL, -1);
					channel = -1;
					screen.IsVisible = false;
				}
				Remember();
			}
			else if (channel >= 0 && Game.IsControlJustPressed(Control.PhoneRight))
			{
				channel = (channel + 1) % Playlists.Length;
				Function.Call(Hash.SET_TV_CHANNEL, channel);
				Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "MICHAEL_SOFA_TV_CHANGE_CHANNEL_MASTER", 0, true);
				Remember();
			}
			return false;
		}
		if (channel < 0)
		{
			if (menuOpen || me.IsInVehicle() || me.Position.DistanceTo(screen.Position) > 3f)
			{
				return false;
			}
			string localizedString = Game.GetLocalizedString("TV_HLP1");
			GssiHint.Frame((string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? "Нажмите ~INPUT_CONTEXT~, чтобы включить телевизор." : localizedString);
			if (Game.IsControlJustPressed(Control.Context))
			{
				TurnOn(new Random().Next(2));
				Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "MICHAEL_SOFA_TV_ON_MASTER", 0, true);
				Remember();
			}
			return true;
		}
		DrawChannel();
		if (menuOpen || me.IsInVehicle() || me.Position.DistanceTo(screen.Position) > 3f)
		{
			return false;
		}
		GssiHint.Frame("~INPUT_CONTEXT~ Выключить телевизор~n~~INPUT_CELLPHONE_RIGHT~ Сменить канал");
		if (Game.IsControlJustPressed(Control.Context))
		{
			Function.Call(Hash.SET_TV_CHANNEL, -1);
			channel = -1;
			screen.IsVisible = false;
			Remember();
		}
		else if (Game.IsControlJustPressed(Control.PhoneRight))
		{
			channel = (channel + 1) % Playlists.Length;
			Function.Call(Hash.SET_TV_CHANNEL, channel);
			Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "MICHAEL_SOFA_TV_CHANGE_CHANNEL_MASTER", 0, true);
			Remember();
		}
		return true;
	}

	internal void Stop()
	{
		if (channel >= 0)
		{
			Function.Call(Hash.SET_TV_CHANNEL, -1);
		}
		channel = -1;
		if (rtName != null && Function.Call<bool>(Hash.IS_NAMED_RENDERTARGET_REGISTERED, rtName))
		{
			Function.Call(Hash.RELEASE_NAMED_RENDERTARGET, rtName);
		}
		rtName = null;
		rt = -1;
		if (screen != null && screen.Exists())
		{
			screen.Delete();
		}
		screen = null;
	}
}
