using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Gangs;

public class Graffiti
{
	private const string FileName = "graffiti.json";

	private const float TagRange = 45f;

	private const float MinOwnGap = 12f;

	private const float OverpaintRange = 3f;

	private const float TagScale = 1.6f;

	private const float TextWidthPerScale = 0.7f;

	private const float WallHalfWidth = 0.8f;

	private const int MaxDrawn = 6;

	private const int MaxPerDistrict = 6;

	private const int RivalTagsPerDistrict = 3;

	private const string Dict = "switch@franklin@lamar_tagging_wall";

	private const string Anim = "lamar_tagging_wall_loop_lamar";

	private readonly GangWar gw;

	private readonly Random rnd = new Random();

	private GraffitiFile data = new GraffitiFile();

	private List<Tag> near = new List<Tag>();

	private readonly Dictionary<Tag, (int movie, bool set)> movies = new Dictionary<Tag, (int, bool)>();

	private float nextScan;

	private float paintUntil;

	private Vector3 wallHit;

	private Vector3 wallNormal;

	private Tag overTag;

	private bool canPaint;

	private static readonly Dictionary<string, int> gangFonts = new Dictionary<string, int>
	{
		["families"] = 5,
		["ballas"] = 7,
		["vagos"] = 11,
		["aztecas"] = 11,
		["marabunta"] = 11,
		["lost"] = 4,
		["kkangpae"] = 1,
		["oneil"] = 0,
		["madrazo"] = 11,
		["cult"] = 10
	};

	private static readonly int[] spareFonts = new int[7] { 1, 5, 7, 0, 4, 10, 11 };

	private Settings S => gw.S;

	public int Cans => data.Cans;

	public string Prompt { get; private set; }

	public Graffiti(GangWar gw)
	{
		this.gw = gw;
	}

	public void Load()
	{
		data = Storage.Load<GraffitiFile>("graffiti.json") ?? new GraffitiFile();
		if (data.Tags == null)
		{
			data.Tags = new List<Tag>();
		}
		if (data.Seeded == null)
		{
			data.Seeded = new List<int>();
		}
	}

	public void Save()
	{
		Storage.Save("graffiti.json", data);
	}

	public void Reset()
	{
		ClearDecals();
		data = new GraffitiFile();
		Storage.Delete("graffiti.json");
	}

	public void AddCans(int n)
	{
		data.Cans = Math.Max(0, data.Cans + n);
		Save();
		if (n > 0)
		{
			Toast.Show(Loc.T("gr.cans"), $"+{n}", new Col(242, 197, 17), string.Format("{0}: {1}", Loc.T("gr.have"), data.Cans), "cans");
		}
	}

	public void OnEnemyDown(Ped victim)
	{
		if (rnd.Next(100) < S.CanDropChance)
		{
			AddCans(1);
		}
	}

	private static int FontFor(Gang g)
	{
		if (!g.Name.Any((char ch) => ch > '\u007f'))
		{
			return 5;
		}
		return -1;
	}

	private int MovieFor(Tag t)
	{
		Gang gang = S.Find(t.Gang);
		if (gang == null)
		{
			return 0;
		}
		if (!movies.TryGetValue(t, out (int, bool) value))
		{
			value = (Function.Call<int>(Hash.REQUEST_SCALEFORM_MOVIE_INSTANCE, "CLUBHOUSE_NAME"), false);
			movies[t] = value;
		}
		if (value.Item1 == 0 || !Function.Call<bool>(Hash.HAS_SCALEFORM_MOVIE_LOADED, value.Item1))
		{
			return 0;
		}
		if (!value.Item2)
		{
			string arg = SecurityElement.Escape(gang.Name);
			Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, value.Item1, "SET_CLUBHOUSE_NAME");
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_LITERAL_STRING, $"<font color='#{gang.Color & 0xFFFFFF:X6}'>{arg}</font>");
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 2);
			Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, FontFor(gang));
			Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
			movies[t] = (value.Item1, true);
		}
		return value.Item1;
	}

	private void Draw(Tag t)
	{
		int num = MovieFor(t);
		if (num != 0)
		{
			Vector3 normal = t.Normal;
			Random random = new Random(t.Seed);
			float num2 = (float)(random.NextDouble() - 0.5) * 12f;
			float num3 = 0.85f + (float)random.NextDouble() * 0.3f;
			float num4 = (float)(Math.Atan2(0f - normal.X, normal.Y) * 180.0 / Math.PI) + 180f;
			Vector3 vector = new Vector3(0f - normal.Y, normal.X, 0f);
			if (vector.Length() > 0.01f)
			{
				vector.Normalize();
			}
			Vector3 vector2 = t.Pos + normal * 0.04f - vector * (1.12f * num3 / 2f);
			Function.Call(Hash.DRAW_SCALEFORM_MOVIE_3D_SOLID, num, vector2.X, vector2.Y, vector2.Z, 0f, num2, num4, 1f, 1f, 1f, 1.6f * num3, 1.6f * num3, 1f, 2);
		}
	}

	private void Erase(Tag t)
	{
		near.Remove(t);
		if (movies.TryGetValue(t, out (int, bool) value))
		{
			ReleaseMovie(value.Item1);
			movies.Remove(t);
		}
	}

	private static void ReleaseMovie(int movie)
	{
		if (movie == 0)
		{
			return;
		}
		IntPtr intPtr = Marshal.AllocHGlobal(8);
		try
		{
			Marshal.WriteInt64(intPtr, movie);
			Function.Call(Hash.SET_SCALEFORM_MOVIE_AS_NO_LONGER_NEEDED, intPtr);
		}
		finally
		{
			Marshal.FreeHGlobal(intPtr);
		}
	}

	private void ReleaseFar()
	{
		foreach (Tag item in movies.Keys.Where((Tag t) => !near.Contains(t)).ToList())
		{
			ReleaseMovie(movies[item].movie);
			movies.Remove(item);
		}
	}

	private void ClearDecals()
	{
		near.Clear();
		foreach (var value in movies.Values)
		{
			ReleaseMovie(value.movie);
		}
		movies.Clear();
	}

	private void SeedRivalTags(Zone zone, Ped p)
	{
		if (zone == null || zone.Gang == "" || zone.Gang == S.MyGangId || data.Seeded.Contains(zone.District))
		{
			return;
		}
		data.Seeded.Add(zone.District);
		int num = 0;
		for (int i = 0; i < 25; i++)
		{
			if (num >= 3)
			{
				break;
			}
			double num2 = rnd.NextDouble() * Math.PI * 2.0;
			float num3 = 40f + (float)rnd.NextDouble() * 80f;
			Vector3 vector = p.Position + new Vector3((float)Math.Cos(num2) * num3, (float)Math.Sin(num2) * num3, 0f);
			Vector3 vector2 = GangAi.FindGround(new Vector2(vector.X, vector.Y), p.Position.Z);
			if (!(vector2 == Vector3.Zero) && zone.Contains(vector2.X, vector2.Y))
			{
				double num4 = rnd.NextDouble() * Math.PI * 2.0;
				RaycastResult raycastResult = World.Raycast(direction: new Vector3((float)Math.Cos(num4), (float)Math.Sin(num4), 0f), source: vector2 + new Vector3(0f, 0f, 1.4f), maxDistance: 12f, options: IntersectFlags.Map);
				if (raycastResult.DidHit && !(Math.Abs(raycastResult.SurfaceNormal.Z) > 0.3f))
				{
					data.Tags.Add(new Tag
					{
						X = raycastResult.HitPosition.X,
						Y = raycastResult.HitPosition.Y,
						Z = raycastResult.HitPosition.Z,
						NX = raycastResult.SurfaceNormal.X,
						NY = raycastResult.SurfaceNormal.Y,
						NZ = raycastResult.SurfaceNormal.Z,
						Gang = zone.Gang,
						District = zone.District,
						Seed = rnd.Next()
					});
					num++;
				}
			}
		}
		Save();
	}

	public void Tick(Ped p, Zone zone)
	{
		Prompt = null;
		if (p == null || !p.Exists())
		{
			return;
		}
		foreach (Tag item in near)
		{
			Draw(item);
		}
		if (paintUntil > 0f)
		{
			Prompt = Loc.T("gr.painting");
			if (!(GSSI.Ui.Ui.Time < paintUntil))
			{
				paintUntil = 0f;
				Function.Call(Hash.CLEAR_PED_TASKS, p);
				FinishPaint(zone);
			}
			return;
		}
		if (GSSI.Ui.Ui.Time >= nextScan)
		{
			nextScan = GSSI.Ui.Ui.Time + 0.5f;
			SeedRivalTags(zone, p);
			Vector3 pos = p.Position;
			near = (from t in data.Tags
				where t.Pos.DistanceTo(pos) < 45f
				orderby t.Pos.DistanceTo(pos)
				select t).Take(6).ToList();
			ReleaseFar();
		}
		canPaint = false;
		if (p.IsInVehicle() || p.IsDead || p.IsInCombat || zone == null || string.IsNullOrEmpty(S.MyGangId) || S.Find(S.MyGangId) == null)
		{
			return;
		}
		RaycastResult raycastResult = World.Raycast(p.Position + new Vector3(0f, 0f, 0.6f), p.ForwardVector, 1.6f, IntersectFlags.Map, p);
		if (!raycastResult.DidHit || Math.Abs(raycastResult.SurfaceNormal.Z) > 0.3f)
		{
			return;
		}
		Vector3 vector = new Vector3(0f - raycastResult.SurfaceNormal.Y, raycastResult.SurfaceNormal.X, 0f);
		if (vector.Length() > 0.01f)
		{
			vector.Normalize();
		}
		float[] array = new float[2] { -1f, 1f };
		foreach (float num in array)
		{
			RaycastResult raycastResult2 = World.Raycast(raycastResult.HitPosition + raycastResult.SurfaceNormal * 0.5f + vector * (num * 0.8f), -raycastResult.SurfaceNormal, 1f, IntersectFlags.Map, p);
			if (!raycastResult2.DidHit || Math.Abs(raycastResult2.SurfaceNormal.Z) > 0.3f || Vector3.Dot(raycastResult2.SurfaceNormal, raycastResult.SurfaceNormal) < 0.9f)
			{
				return;
			}
		}
		wallHit = raycastResult.HitPosition;
		wallNormal = raycastResult.SurfaceNormal;
		overTag = (from t in data.Tags
			where t.Gang != S.MyGangId && t.Pos.DistanceTo(wallHit) < 3f
			orderby t.Pos.DistanceTo(wallHit)
			select t).FirstOrDefault();
		bool flag = data.Tags.Any((Tag t) => t.Gang == S.MyGangId && t.Pos.DistanceTo(wallHit) < 12f);
		bool flag2 = data.Tags.Count((Tag t) => t.District == zone.District && t.Gang == S.MyGangId) >= 6;
		if (overTag != null || !(flag || flag2))
		{
			canPaint = true;
			string text = ((overTag != null) ? Loc.T("gr.over") : Loc.T("gr.paint"));
			Prompt = ((data.Cans > 0) ? string.Format("{0}  ({1}: {2})", text, Loc.T("gr.cans"), data.Cans) : (text + "  (" + Loc.T("gr.nocans") + ")"));
		}
	}

	public void TryPaint()
	{
		Ped character = Game.Player.Character;
		if (!canPaint || paintUntil > 0f || character == null)
		{
			return;
		}
		if (data.Cans <= 0)
		{
			Toast.Show(Loc.T("gr.cans"), Loc.T("gr.nocans"), Theme.Accent, Loc.T("gr.where"));
			return;
		}
		Function.Call(Hash.REQUEST_ANIM_DICT, "switch@franklin@lamar_tagging_wall");
		if (Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, "switch@franklin@lamar_tagging_wall"))
		{
			Function.Call(Hash.TASK_PLAY_ANIM, character, "switch@franklin@lamar_tagging_wall", "lamar_tagging_wall_loop_lamar", 4f, -4f, -1, 1, 0f, false, false, false);
		}
		else
		{
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, character, "WORLD_HUMAN_MAID_CLEAN", 0, true);
		}
		paintUntil = GSSI.Ui.Ui.Time + 4f;
	}

	private void FinishPaint(Zone zone)
	{
		if (zone == null)
		{
			return;
		}
		data.Cans--;
		string myGangId = S.MyGangId;
		if (overTag != null)
		{
			Erase(overTag);
			data.Tags.Remove(overTag);
			gw.Politics.AddOpinion(overTag.Gang, myGangId, "op.graffiti", -1f, 2f);
			Stats.Add("graffitiover", 1L);
		}
		Tag item = new Tag
		{
			X = wallHit.X,
			Y = wallHit.Y,
			Z = wallHit.Z,
			NX = wallNormal.X,
			NY = wallNormal.Y,
			NZ = wallNormal.Z,
			Gang = myGangId,
			District = zone.District,
			Seed = rnd.Next()
		};
		data.Tags.Add(item);
		near.Add(item);
		Stats.Add("graffiti", 1L);
		if (overTag != null)
		{
			int num = (int)(S.PlayTime / 3600f);
			if (data.AuthHour != num)
			{
				data.AuthHour = num;
				data.AuthGiven = 0f;
			}
			float authority = gw.Politics.Authority;
			float num2 = (float)S.GraffitiAuthCapX10 / 10f - data.AuthGiven;
			float val = (float)S.GraffitiAuthorityX10 / 10f;
			float num3 = (float)S.AuthorityGain / 100f * Difficulty.Authority;
			if (num2 > 0f && num3 > 0f)
			{
				gw.Politics.AddAuthority(Math.Min(val, num2 / num3));
			}
			data.AuthGiven += gw.Politics.Authority - authority;
		}
		overTag = null;
		Save();
		Toast.Show(Loc.T("gr.done"), S.Find(myGangId)?.Name ?? "", Col.Rgb(S.Find(myGangId)?.Color ?? 16777215), string.Format("{0}: {1}", Loc.T("gr.cans"), data.Cans), "graffiti");
	}

	public void Shutdown()
	{
		ClearDecals();
		Save();
	}
}
