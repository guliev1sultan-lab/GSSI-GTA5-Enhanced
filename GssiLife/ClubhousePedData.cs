using GTA.Math;

namespace GssiLife;

internal static class ClubhousePedData
{
	internal static readonly ClubPed[][][] Sets = new ClubPed[2][][]
	{
		new ClubPed[3][]
		{
			new ClubPed[3]
			{
				new ClubPed(female: false, 411, new Vector3(1122.76f, -3143.686f, -37.275f), 85.14f),
				new ClubPed(female: true, 415, new Vector3(1125.535f, -3149.074f, -37.546f), 98.89f),
				new ClubPed(female: false, 414, new Vector3(1124.467f, -3148.53f, -37.0375f), 236f)
			},
			new ClubPed[3]
			{
				new ClubPed(female: false, 414, new Vector3(1120.2314f, -3148.8044f, -37.05f), 32.865f),
				new ClubPed(female: true, 5, new Vector3(1119.8665f, -3148.2266f, -37.068f), 180f),
				new ClubPed(female: false, 413, new Vector3(1125.354f, -3146.43f, -37.546f), 90f)
			},
			new ClubPed[3]
			{
				new ClubPed(female: false, 416, new Vector3(1123.041f, -3142.595f, -37.05f), 180f),
				new ClubPed(female: true, 420, new Vector3(1124.62f, -3147.976f, -37.05f), 114.5f),
				new ClubPed(female: true, 418, new Vector3(1123.876f, -3147.965f, -37.05f), 279.25f)
			}
		},
		new ClubPed[3][]
		{
			new ClubPed[3]
			{
				new ClubPed(female: false, 417, new Vector3(999.875f, -3167.542f, -34.076f), -65.65f),
				new ClubPed(female: true, 418, new Vector3(1000.7605f, -3167.488f, -34.05f), 117f),
				new ClubPed(female: true, 419, new Vector3(997.4065f, -3164.083f, -34.05f), -90f)
			},
			new ClubPed[3]
			{
				new ClubPed(female: true, 420, new Vector3(997.919f, -3166.064f, -34.05f), -162.36f),
				new ClubPed(female: true, 418, new Vector3(997.6565f, -3166.819f, -34.05f), 29.16f),
				new ClubPed(female: false, 412, new Vector3(999.9925f, -3169.012f, -34.3f), 117.25f)
			},
			new ClubPed[3]
			{
				new ClubPed(female: true, 421, new Vector3(997.5905f, -3166.324f, -34.075f), -75.12f),
				new ClubPed(female: false, 414, new Vector3(999.8905f, -3165.08f, -34.075f), 176.75f),
				new ClubPed(female: false, 417, new Vector3(999.8905f, -3165.783f, -34.075f), 8.64f)
			}
		}
	};

	internal static bool Anim(int activity, out string dict, out string clip)
	{
		switch (activity)
		{
		case 5:
			dict = "ANIM@AMB@NIGHTCLUB@PEDS@";
			clip = "AMB_WORLD_HUMAN_LEANING_MALE_WALL_BACK_SMOKING_IDLE_A";
			return true;
		case 411:
			dict = "amb@prop_human_seat_bar@male@elbows_on_bar@base";
			clip = "base";
			return true;
		case 412:
			dict = "amb@prop_human_seat_bar@male@elbows_on_bar@base";
			clip = "base";
			return true;
		case 413:
			dict = "amb@prop_human_seat_chair_drink_beer@male@base";
			clip = "base";
			return true;
		case 414:
			dict = "amb@world_human_drinking@beer@male@base";
			clip = "base";
			return true;
		case 415:
			dict = "amb@prop_human_seat_chair_drink_beer@female@base";
			clip = "base";
			return true;
		case 416:
			dict = "amb@world_human_leaning@male@wall@back@beer@base";
			clip = "base";
			return true;
		case 417:
			dict = "AMB@WORLD_HUMAN_SMOKING@MALE@MALE_A@BASE";
			clip = "BASE";
			return true;
		case 418:
			dict = "amb@world_human_drinking@beer@female@base";
			clip = "base";
			return true;
		case 419:
			dict = "amb@world_human_leaning@female@wall@back@mobile@base";
			clip = "base";
			return true;
		case 420:
			dict = "amb@world_human_smoking@female@base";
			clip = "base";
			return true;
		case 421:
			dict = "AMB@WORLD_HUMAN_STAND_MOBILE@FEMALE@TEXT@BASE";
			clip = "BASE";
			return true;
		default:
			dict = null;
			clip = null;
			return false;
		}
	}
}
