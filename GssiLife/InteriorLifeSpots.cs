using System;
using System.Collections.Generic;
using GTA.Math;

namespace GssiLife;

internal static class InteriorLifeSpots
{
	private static readonly string[] StandScenes = new string[4] { "WORLD_HUMAN_STAND_MOBILE", "WORLD_HUMAN_AA_COFFEE", "WORLD_HUMAN_CLIPBOARD", "WORLD_HUMAN_HANG_OUT_STREET" };

	private static readonly float[][] Desk = new float[7][]
	{
		new float[4] { -6.4989f, 2.0799f, 9.09f, 352.15f },
		new float[4] { -6.417f, 4.1655f, 9.1f, 177.95f },
		new float[4] { -8.4519f, 4.1221f, 9.09f, 177.95f },
		new float[4] { -8.536f, -2.5734f, 9.09f, 5f },
		new float[4] { -6.492f, -2.591f, 9.09f, 356.45f },
		new float[4] { -0.5727f, 5.2458f, 9.58f, 90.98f },
		new float[4] { -4.474f, -4.375f, 9.58f, 274.65f }
	};

	private static readonly int[] DeskWho0 = new int[16]
	{
		0, 0, 1, 1, 2, 2, 3, 3, 4, 4,
		5, 5, 5, 6, 6, 6
	};

	private static readonly int[] DeskWho1 = new int[16]
	{
		5, 5, 6, 6, 0, 0, 1, 1, 2, 2,
		3, 3, 3, 4, 4, 4
	};

	private static readonly float[][] Stand = new float[8][]
	{
		new float[4] { 2.263f, 4.1013f, 4.805f, 318.08f },
		new float[4] { 3.073f, -1.3787f, 0.9948f, 228.38f },
		new float[4] { 10.803f, -7.2787f, 0.995f, 268.28f },
		new float[4] { -1.457f, -16.2687f, 4.785f, 207.18f },
		new float[4] { 2.923f, 8.2713f, 0.175f, 263.68f },
		new float[4] { 9.093f, -5.9987f, 3.795f, 92.18f },
		new float[4] { 0.353f, 0.0113f, 4.795f, 311.98f },
		new float[4] { 1.703f, -1.1887f, 4.795f, 160f }
	};

	private static InteriorLife.Def Male(string[] models, InteriorLife.Kind[] start, bool near)
	{
		return new InteriorLife.Def
		{
			Models = models,
			Female = false,
			Start = start,
			Near = near
		};
	}

	private static InteriorLife.Def Female(string[] models, InteriorLife.Kind[] start)
	{
		return new InteriorLife.Def
		{
			Models = models,
			Female = true,
			Start = start,
			Near = false
		};
	}

	private static bool Busy(List<Vector3> busy, Vector3 p)
	{
		foreach (Vector3 item in busy)
		{
			if (Math.Abs(item.X - p.X) < 1.3f && Math.Abs(item.Y - p.Y) < 1.3f && Math.Abs(item.Z - p.Z) < 2f)
			{
				return true;
			}
		}
		return false;
	}

	internal static void StartAgency(InteriorLife life, int loc, int layout, int completed, IList<Vector3> officePos, IList<float> officeHead, IList<Vector3> clubPos, IList<float> clubHead)
	{
		layout = Math.Max(0, Math.Min(15, layout));
		List<Vector3> list = new List<Vector3>();
		list.Add(AgencyWorld.At(loc, -7.3487f, -0.3719f, 8.6058f));
		list.Add(AgencyWorld.At(loc, 9.119f, 2.6278f, 0.615f));
		if (completed > 0)
		{
			list.Add(AgencyWorld.At(loc, 5.859f, 5.9914f, 0.585f));
			float[] array = Desk[DeskWho0[layout]];
			list.Add(AgencyWorld.At(loc, array[0], array[1], array[2]));
			array = Desk[DeskWho1[layout]];
			list.Add(AgencyWorld.At(loc, array[0], array[1], array[2]));
		}
		if (completed > 4)
		{
			list.Add((layout % 2 == 0) ? AgencyWorld.At(loc, 2.263f, 4.1013f, 4.805f) : AgencyWorld.At(loc, 3.073f, -1.3787f, 0.9948f));
		}
		if (completed > 9)
		{
			list.Add((layout % 4 < 2) ? AgencyWorld.At(loc, 10.803f, -7.2787f, 0.995f) : AgencyWorld.At(loc, -1.457f, -16.2687f, 4.785f));
		}
		if (completed > 24)
		{
			list.Add((layout % 8 < 4) ? AgencyWorld.At(loc, 2.923f, 8.2713f, 0.175f) : AgencyWorld.At(loc, 9.093f, -5.9987f, 3.795f));
		}
		if (completed > 49)
		{
			list.Add((layout < 8) ? AgencyWorld.At(loc, 0.353f, 0.0113f, 4.795f) : AgencyWorld.At(loc, 1.703f, -1.1887f, 4.795f));
		}
		List<InteriorLife.Spot> list2 = new List<InteriorLife.Spot>();
		for (int i = 0; i < Desk.Length; i++)
		{
			float[] array2 = Desk[i];
			Vector3 vector = AgencyWorld.At(loc, array2[0], array2[1], array2[2]);
			if (!Busy(list, vector))
			{
				bool flag = i >= 5;
				list2.Add(new InteriorLife.Spot
				{
					Pos = vector,
					Head = AgencyWorld.H(loc, array2[3]),
					Kind = (flag ? InteriorLife.Kind.Lean : InteriorLife.Kind.Computer),
					Dict = (flag ? "amb@world_human_leaning@male@wall@back@mobile@base" : "anim@amb@prop_human_seat_computer@male@base"),
					DictF = (flag ? "amb@world_human_leaning@female@wall@back@mobile@base" : "anim@amb@prop_human_seat_computer@female@base"),
					Clip = "BASE"
				});
			}
		}
		for (int j = 0; j < Stand.Length; j++)
		{
			float[] array3 = Stand[j];
			Vector3 vector2 = AgencyWorld.At(loc, array3[0], array3[1], array3[2]);
			if (!Busy(list, vector2))
			{
				list2.Add(new InteriorLife.Spot
				{
					Pos = vector2,
					Head = AgencyWorld.H(loc, array3[3]),
					Kind = InteriorLife.Kind.Stand,
					Scenarios = StandScenes
				});
			}
		}
		AddSofas(list2, officePos, officeHead, club: false, -1);
		AddSofas(list2, clubPos, clubHead, club: true, -1);
		InteriorLife.Kind[] start = new InteriorLife.Kind[1] { InteriorLife.Kind.Sofa };
		List<InteriorLife.Def> list3 = new List<InteriorLife.Def>();
		list3.Add(Male(new string[2] { "A_M_Y_Business_01", "A_M_M_Business_01" }, start, near: false));

		list3.Add(Male(new string[2] { "A_M_Y_Business_03", "A_M_M_Business_01" }, start, near: true));
		list3.Add(Female(new string[2] { "A_F_Y_Business_01", "A_F_Y_Business_02" }, new InteriorLife.Kind[1] { InteriorLife.Kind.Computer }));
		list3.Add(Male(new string[2] { "A_M_M_Business_01", "A_M_Y_Business_01" }, new InteriorLife.Kind[1] { InteriorLife.Kind.Stand }, near: false));
		list3.Add(Female(new string[2] { "A_F_Y_Business_03", "A_F_Y_Business_02" }, new InteriorLife.Kind[2]
		{
			InteriorLife.Kind.Computer,
			InteriorLife.Kind.Stand
		}));

		life.Begin("agency", list2, list3);
	}

	private static void AddDispatcher(List<InteriorLife.Def> defs, InteriorLife.Spot spot, string place, int seat)
	{
		spot.DispatchSeat = seat;
		spot.DispatchPlace = place;
		defs.Add(new InteriorLife.Def
		{
			Models = new string[1] { "A_M_Y_Business_02" },
			Female = false,
			Start = null,
			Near = false,
			DispatchSeat = seat,
			DispatchPlace = place,
			Seat = spot
		});
	}

	private static void AddSofas(List<InteriorLife.Spot> to, IList<Vector3> pos, IList<float> head, bool club, int onlyIndex)
	{
		if (pos == null)
		{
			return;
		}
		for (int i = 0; i < pos.Count; i++)
		{
			to.Add(new InteriorLife.Spot
			{
				Pos = pos[i],
				Head = head[i],
				Kind = InteriorLife.Kind.Sofa,
				Dict = LoungeSeats.Dict(club, club ? 0 : 3)
			});
		}
	}

	internal static void StartOffice(InteriorLife life, IList<Vector3> boardPos, IList<float> boardHead, LoungeSeats lounge)
	{
		List<InteriorLife.Spot> list = new List<InteriorLife.Spot>();
		for (int i = 0; i < boardPos.Count && i < 6; i++)
		{
			list.Add(new InteriorLife.Spot
			{
				Pos = boardPos[i],
				Head = boardHead[i],
				Kind = InteriorLife.Kind.Board,
				Dict = BoardroomSeats.Dict(office: true, i),
				ChairModel = BoardroomSeats.ChairModel(office: true)
			});
		}
		AddLounge(list, lounge, club: false);

		List<InteriorLife.Def> disp = new List<InteriorLife.Def>();
		int want = Assistants.SeatsWanted();
		if (boardPos.Count >= BoardroomSeats.Count(office: true))
		{
			int seat = 0;
			for (int k = 7; k < 10 && seat < want; k++)
			{
				if (!BoardroomSeats.Laptop(office: true, k))
				{
					continue;
				}
				InteriorLife.Spot spot = new InteriorLife.Spot
				{
					Pos = boardPos[k],
					Head = boardHead[k],
					Kind = InteriorLife.Kind.Board,
					Dict = BoardroomSeats.Dict(office: true, k),
					ChairModel = BoardroomSeats.ChairModel(office: true)
				};
				list.Add(spot);
				AddDispatcher(disp, spot, "office", seat++);
			}
		}
		else if (want > 0)
		{
			GssiLog.Write("assistant: office board seats " + boardPos.Count + " — места с ноутбуками не найдены");
		}
		InteriorLife.Kind[] start = new InteriorLife.Kind[1] { InteriorLife.Kind.Board };
		List<InteriorLife.Def> list2 = new List<InteriorLife.Def>();
		list2.Add(Male(new string[2] { "A_M_M_Business_01", "A_M_Y_Business_01" }, start, near: false));
		list2.Add(Male(new string[2] { "A_M_Y_Business_01", "A_M_Y_Business_03" }, start, near: true));
		list2.Add(Male(new string[2] { "A_M_Y_Business_03", "A_M_M_Business_01" }, new InteriorLife.Kind[1] { InteriorLife.Kind.Sofa }, near: false));
		list2.Add(Male(new string[2] { "S_M_M_StudioAssist_02", "A_M_Y_Business_01" }, new InteriorLife.Kind[2]
		{
			InteriorLife.Kind.Board,
			InteriorLife.Kind.Sofa
		}, near: false));
		list2.AddRange(disp);
		life.Begin("office", list, list2);
	}

	internal static void StartClubhouse(InteriorLife life, IList<Vector3> boardPos, IList<float> boardHead, LoungeSeats lounge)
	{
		List<InteriorLife.Spot> list = new List<InteriorLife.Spot>();
		for (int i = 1; i < boardPos.Count && i < 8; i++)
		{
			list.Add(new InteriorLife.Spot
			{
				Pos = boardPos[i],
				Head = boardHead[i],
				Kind = InteriorLife.Kind.Board,
				Dict = BoardroomSeats.Dict(office: false, i),
				ChairModel = BoardroomSeats.ChairModel(office: false)
			});
		}
		AddLounge(list, lounge, club: true);
		string[] models = new string[3] { "G_M_Y_Lost_01", "G_M_Y_Lost_02", "G_M_Y_Lost_03" };
		InteriorLife.Kind[] start = new InteriorLife.Kind[1] { InteriorLife.Kind.Board };
		List<InteriorLife.Def> list2 = new List<InteriorLife.Def>();
		list2.Add(Male(models, start, near: false));
		list2.Add(Male(new string[3] { "G_M_Y_Lost_02", "G_M_Y_Lost_03", "G_M_Y_Lost_01" }, start, near: true));
		list2.Add(Male(new string[3] { "G_M_Y_Lost_03", "G_M_Y_Lost_01", "G_M_Y_Lost_02" }, new InteriorLife.Kind[1] { InteriorLife.Kind.Sofa }, near: false));
		life.Begin("clubhouse", list, list2);
	}

	private static void AddLounge(List<InteriorLife.Spot> to, LoungeSeats lounge, bool club)
	{
		for (int i = 0; i < lounge.SeatCount; i++)
		{
			lounge.SeatAt(i, out var p, out var h, out var idx);
			to.Add(new InteriorLife.Spot
			{
				Pos = p,
				Head = h,
				Kind = InteriorLife.Kind.Sofa,
				Dict = LoungeSeats.Dict(club, club ? 0 : LoungeSeats.StartPose(idx))
			});
		}
	}
}
