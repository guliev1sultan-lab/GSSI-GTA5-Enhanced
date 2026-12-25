using System;

namespace GssiLife;

internal static class McWorkerData
{
	internal delegate void AddScene(int activity, float x, float y, float z, float heading);

	internal static void Place(int factory, int stage, bool idle, bool equipment, bool staff, bool security, Random r, AddScene add)
	{
		if (stage > 1)
		{
			switch (factory)
			{
			case 0:
				Meth(stage, idle, equipment, staff, security, r, add);
				break;
			case 1:
				Cocaine(stage, idle, equipment, staff, security, r, add);
				break;
			case 2:
				Weed(stage, idle, equipment, staff, security, r, add);
				break;
			case 3:
				Cash(stage, idle, equipment, staff, security, r, add);
				break;
			case 4:
				Documents(stage, idle, equipment, staff, security, r, add);
				break;
			}
		}
	}

	private static void Meth(int stage, bool idle, bool equipment, bool staff, bool security, Random r, AddScene add)
	{
		if (!idle)
		{
			add(112, 1010.656f, -3198.445f, -38.925f, 0f);
		}
		else
		{
			add(128, 1005.773f, -3200.402f, -38.524f, -181.84f);
		}
		if (!idle)
		{
			if (!staff)
			{
				add(113, 1010.803f, -3198.487f, -38.929f, 0f);
			}
			else
			{
				add(116, 1007.734f, -3195.436f, -38.999f, 0f);
				add(113, 1010.803f, -3198.487f, -38.929f, 0f);
				add(113, 1011.705f, -3198.429f, -38.926f, 180f);
			}
		}
		if (!idle)
		{
			add(118, 1008.734f, -3196.646f, -39.995f, 1.08f);
		}
		else
		{
			add(120, 999.231f, -3201.781f, -38.985f, 90f);
		}
		if (security)
		{
			if (r.Next(2) == 0)
			{
				add(125, 999.255f, -3201.588f, -36.394f, 71.28f);
			}
			else
			{
				add(125, 996.835f, -3199.49f, -36.388f, -91.08f);
			}
		}
		if (!staff)
		{
			return;
		}
		if (!idle)
		{
			add(117, 1011.628f, -3196.619f, -39.989f, 1f);
			if (!equipment)
			{
				add(116, 997.938f, -3200.01f, -38.999f, 92.16f);
			}
			else if (!staff)
			{
				add(113, 1010.532f, -3198.541f, -38.919f, -180f);
			}
		}
		else
		{
			add(121, 997.855f, -3198.641f, -38.985f, -99f);
		}
	}

	private static void Cocaine(int stage, bool idle, bool equipment, bool staff, bool security, Random r, AddScene add)
	{
		if (equipment && staff && !idle)
		{
			add(95, 1098.995f, -3192.544f, -39.632f, -82.44f);
			add(95, 1103.669f, -3193.341f, -39.632f, -180f);
		}
		if (!idle)
		{
			add(96, 1088.868f, -3195.228f, -39.632f, 0f);
			add(95, 1088.868f, -3195.228f, -39.632f, 0f);
			add(95, 1091.193f, -3195.23f, -39.632f, 0f);
			add(95, 1096.975f, -3196.228f, -39.632f, 180f);
		}
		else
		{
			add(121, 1095.822f, -3199.838f, -39f, 6.12f);
			add(120, 1096.627f, -3200.013f, -39f, 85.68f);
		}
		if (!idle)
		{
			if (equipment)
			{
				add(126, 1093.615f, -3196.614f, -39.995f, 0f);
			}
			else
			{
				add(97, 1102.087f, -3198.646f, -39.524f, 0f);
			}
		}
		else
		{
			add(121, 1086.226f, -3193.067f, -39f, -101.16f);
			add(120, 1087.24f, -3200.012f, -38.984f, 88.92f);
		}
		if (security)
		{
			if (r.Next(2) == 0)
			{
				add(124, 1086.639f, -3191.125f, -39.986f, 117.36f);
			}
			else
			{
				add(125, 1089.739f, -3191.45f, -38.986f, 12.6f);
			}
		}
		if (staff && !idle)
		{
			add(95, 1094.797f, -3196.241f, -39.632f, 180f);
			add(96, 1096.975f, -3196.228f, -39.632f, 180f);
			add(116, 1089.087f, -3194.461f, -38.98f, -140.4f);
		}
	}

	private static void Weed(int stage, bool idle, bool equipment, bool staff, bool security, Random r, AddScene add)
	{
		if (stage <= 1)
		{
			return;
		}
		if (security)
		{
			if (r.Next(2) == 0)
			{
				add(124, 1059.413f, -3183.752f, -40.136f, 88.92f);
			}
			else
			{
				add(125, 1066.363f, -3184.629f, -39.161f, 88.92f);
			}
		}
		add(133, 1033.307f, -3207.555f, -38.1f, -21.24f);
		if (stage < 9)
		{
			add(130, 1031.296f, -3203.296f, -39.16f, 54.72f);
			if (r.Next(2) == 0)
			{
				add(120, 1048.75f, -3190.869f, -39.142f, 0f);
			}
			else
			{
				add(120, 1033.97f, -3208.46f, -38.157f, 90f);
			}
			if (staff)
			{
				add(121, 1034.738f, -3206.117f, -38.138f, 96.12f);
				add(121, 1032.657f, -3206.121f, -38.138f, -92.16f);
			}
		}
		switch (stage)
		{
		case 0:
			break;
		case 1:
			break;
		case 2:
		case 3:
		case 4:
		case 5:
			if (!idle)
			{
				switch (r.Next(4))
				{
				case 0:
					add((r.Next(2) == 0) ? 105 : 122, 1053.105f, -3200.6f, -40.145f, -121.32f);
					break;
				case 1:
					add((r.Next(2) == 0) ? 105 : 122, 1051.4089f, -3192.9429f, -40.145f, 108.488f);
					break;
				case 2:
					add((r.Next(2) == 0) ? 105 : 122, 1062.756f, -3198.61f, -40.145f, -2.16f);
					break;
				case 3:
					add((r.Next(2) == 0) ? 105 : 122, 1061.936f, -3203.156f, -40.164f, -64.8f);
					break;
				}
				switch (r.Next(4))
				{
				case 0:
					add((r.Next(2) == 0) ? 105 : 122, 1057.864f, -3191.533f, -40.145f, 48.24f);
					break;
				case 1:
					add((r.Next(2) == 0) ? 105 : 122, 1063.141f, -3193.715f, -40.164f, -18.72f);
					break;
				case 2:
					add((r.Next(2) == 0) ? 105 : 122, 1056.52f, -3205.902f, -40.177f, -6.12f);
					break;
				case 3:
					add((r.Next(2) == 0) ? 105 : 122, 1049.907f, -3195.979f, -40.177f, 98.28f);
					break;
				}
				if (staff)
				{
					switch (r.Next(4))
					{
					case 0:
						add((r.Next(2) == 0) ? 105 : 122, 1051.146f, -3196.013f, -40.177f, 41.76f);
						break;
					case 1:
						add((r.Next(2) == 0) ? 105 : 122, 1056.041f, -3198.862f, -40.177f, -25.2f);
						break;
					case 2:
						add((r.Next(2) == 0) ? 105 : 122, 1049.854f, -3205.498f, -40.177f, 127.8f);
						break;
					case 3:
						add((r.Next(2) == 0) ? 105 : 122, 1051.578f, -3189.556f, -40.177f, 58.68f);
						break;
					}
				}
			}
			else
			{
				add(120, 1030.416f, -3205.496f, -38.177f, 2.16f);
				add(121, 1033.446f, -3203.768f, -38.152f, 2.16f);
				if (staff)
				{
					add(120, 1037.917f, -3202.559f, -38.152f, -95.04f);
				}
			}
			break;
		case 6:
		case 7:
		case 8:
			if (!idle)
			{
				if (r.Next(2) == 0)
				{
					add((r.Next(2) == 0) ? 123 : 104, 1060.178f, -3204.67f, -40.16f, 87.84f);
				}
				else
				{
					add((r.Next(2) == 0) ? 123 : 104, 1055.344f, -3204.386f, -40.164f, 123.48f);
				}
				if (r.Next(2) == 0)
				{
					add((r.Next(2) == 0) ? 123 : 104, 1052.781f, -3194.473f, -40.164f, 2.16f);
				}
				else
				{
					add((r.Next(2) == 0) ? 123 : 104, 1052.781f, -3197.514f, -40.164f, 2.16f);
				}
				if (staff)
				{
					switch (r.Next(3))
					{
					case 0:
						add((r.Next(2) == 0) ? 123 : 104, 1061.356f, -3194.954f, -40.155f, -98.28f);
						break;
					case 1:
						add((r.Next(2) == 0) ? 123 : 104, 1061.275f, -3191.808f, -40.162f, -154.8f);
						break;
					case 2:
						add((r.Next(2) == 0) ? 123 : 104, 1058.666f, -3201.882f, -40.153f, -10.44f);
						break;
					}
				}
			}
			else
			{
				add(120, 1030.416f, -3205.496f, -38.177f, 2.16f);
				add(121, 1033.446f, -3203.768f, -38.152f, 2.16f);
				if (staff)
				{
					add(120, 1037.917f, -3202.559f, -38.152f, -95.04f);
				}
			}
			break;
		case 9:
		case 10:
			if (!idle)
			{
				if (r.Next(2) == 0)
				{
					add((r.Next(2) == 0) ? 123 : 104, 1060.178f, -3204.67f, -40.16f, 87.84f);
				}
				else
				{
					add((r.Next(2) == 0) ? 123 : 104, 1055.344f, -3204.386f, -40.164f, 123.48f);
				}
				if (r.Next(2) == 0)
				{
					add((r.Next(2) == 0) ? 123 : 104, 1052.781f, -3194.473f, -40.164f, 2.16f);
				}
				else
				{
					add((r.Next(2) == 0) ? 123 : 104, 1052.781f, -3197.514f, -40.164f, 2.16f);
				}
				if (staff)
				{
					switch (r.Next(3))
					{
					case 0:
						add((r.Next(2) == 0) ? 123 : 104, 1061.356f, -3194.954f, -40.155f, -98.28f);
						break;
					case 1:
						add((r.Next(2) == 0) ? 123 : 104, 1061.275f, -3191.808f, -40.162f, -154.8f);
						break;
					case 2:
						add((r.Next(2) == 0) ? 123 : 104, 1058.666f, -3201.882f, -40.153f, -10.44f);
						break;
					}
				}
			}
			else
			{
				add(120, 1030.416f, -3205.496f, -38.177f, 2.16f);
				add(121, 1033.446f, -3203.768f, -38.152f, 2.16f);
				if (staff)
				{
					add(120, 1037.917f, -3202.559f, -38.152f, -95.04f);
				}
			}
			if (!idle)
			{
				if (r.Next(2) == 0)
				{
					add(103, 1040.395f, -3202.394f, -38.175f, 98.28f);
				}
				else
				{
					add(111, 1038.495f, -3205.843f, -39.125f, 90f);
				}
				if (r.Next(2) == 0)
				{
					add(103, 1035.809f, -3207.61f, -38.175f, 102.6f);
				}
				else
				{
					add(110, 1038.495f, -3205.843f, -39.125f, 90f);
				}
			}
			else
			{
				add(130, 1031.296f, -3203.296f, -39.16f, 54.72f);
				if (r.Next(2) == 0)
				{
					add(120, 1048.75f, -3190.869f, -39.142f, 0f);
				}
				else
				{
					add(120, 1033.97f, -3208.46f, -38.157f, 90f);
				}
			}
			if (staff)
			{
				if (!idle)
				{
					add(111, 1033.898f, -3205.99f, -39.125f, 87.84f);
					add(110, 1033.898f, -3205.99f, -39.125f, 87.84f);
				}
				else
				{
					add(121, 1034.738f, -3206.117f, -38.138f, 96.12f);
					add(121, 1032.657f, -3206.121f, -38.138f, -92.16f);
				}
			}
			break;
		case 11:
		case 12:
		case 13:
		case 14:
		case 15:
			if (!idle)
			{
				if (r.Next(2) == 0)
				{
					add((r.Next(2) == 0) ? 123 : 104, 1060.178f, -3204.67f, -40.16f, 87.84f);
				}
				else
				{
					add((r.Next(2) == 0) ? 123 : 104, 1055.344f, -3204.386f, -40.164f, 123.48f);
				}
				if (r.Next(2) == 0)
				{
					add((r.Next(2) == 0) ? 123 : 104, 1052.781f, -3194.473f, -40.164f, 2.16f);
				}
				else
				{
					add((r.Next(2) == 0) ? 123 : 104, 1052.781f, -3197.514f, -40.164f, 2.16f);
				}
				if (staff)
				{
					switch (r.Next(3))
					{
					case 0:
						add((r.Next(2) == 0) ? 123 : 104, 1061.356f, -3194.954f, -40.155f, -98.28f);
						break;
					case 1:
						add((r.Next(2) == 0) ? 123 : 104, 1061.275f, -3191.808f, -40.162f, -154.8f);
						break;
					case 2:
						add((r.Next(2) == 0) ? 123 : 104, 1058.666f, -3201.882f, -40.153f, -10.44f);
						break;
					}
				}
			}
			else
			{
				add(120, 1030.416f, -3205.496f, -38.177f, 2.16f);
				add(121, 1033.446f, -3203.768f, -38.152f, 2.16f);
				if (staff)
				{
					add(120, 1037.917f, -3202.559f, -38.152f, -95.04f);
				}
			}
			if (!idle)
			{
				if (r.Next(2) == 0)
				{
					add(103, 1040.395f, -3202.394f, -38.175f, 98.28f);
				}
				else
				{
					add(111, 1038.495f, -3205.843f, -39.125f, 90f);
				}
				if (r.Next(2) == 0)
				{
					add(103, 1035.809f, -3207.61f, -38.175f, 102.6f);
				}
				else
				{
					add(110, 1038.495f, -3205.843f, -39.125f, 90f);
				}
			}
			else
			{
				add(130, 1031.296f, -3203.296f, -39.16f, 54.72f);
				if (r.Next(2) == 0)
				{
					add(120, 1048.75f, -3190.869f, -39.142f, 0f);
				}
				else
				{
					add(120, 1033.97f, -3208.46f, -38.157f, 90f);
				}
			}
			if (staff)
			{
				if (!idle)
				{
					add(111, 1033.898f, -3205.99f, -39.125f, 87.84f);
					add(110, 1033.898f, -3205.99f, -39.125f, 87.84f);
				}
				else
				{
					add(121, 1034.738f, -3206.117f, -38.138f, 96.12f);
					add(121, 1032.657f, -3206.121f, -38.138f, -92.16f);
				}
			}
			break;
		}
	}

	private static void Cash(int stage, bool idle, bool equipment, bool staff, bool security, Random r, AddScene add)
	{
		if (security)
		{
			if (r.Next(2) == 0)
			{
				add(125, 1138.111f, -3196.228f, -39.661f, 146.52f);
			}
			else
			{
				add(125, 1136.792f, -3193.189f, -40.388f, -180f);
			}
		}
		if (!idle)
		{
			add(101, 1115.77f, -3195.17f, -40.993f, 90f);
		}
		else
		{
			add(121, 1116.544f, -3194.899f, -40.34f, 90f);
		}
		if (!idle)
		{
			switch (r.Next(4))
			{
			case 0:
				add(114, 1122.605f, -3194.5f, -40.375f, 90f);
				break;
			case 1:
				add(114, 1124.009f, -3194.5f, -40.375f, 90f);
				break;
			case 2:
				add(114, 1125.832f, -3194.5f, -40.375f, 90f);
				break;
			case 3:
				add(114, 1127.369f, -3194.5f, -40.375f, 90f);
				break;
			}
		}
		else
		{
			add(120, 1121.45f, -3193.722f, -40.412f, 180f);
		}
		if (!staff)
		{
			if (!idle)
			{
				if (r.Next(2) == 0)
				{
					add(102, 1120.123f, -3198.541f, -40.975f, 180f);
				}
				else
				{
					add(98, 1129.434f, -3198.268f, -40.662f, 180f);
					add(131, 1120.123f, -3198.541f, -40.975f, 180f);
				}
			}
			else
			{
				add(129, 1128.522f, -3197.19f, -39.662f, 0f);
			}
		}
		else if (!idle)
		{
			add(102, 1120.123f, -3198.541f, -40.975f, 180f);
		}
		if (!staff)
		{
			return;
		}
		if (!idle)
		{
			add(116, 1116.599f, -3193.877f, -40.421f, 137.16f);
		}
		if (!idle)
		{
			add(101, 1115.77f, -3196.514f, -40.993f, 90f);
		}
		else
		{
			add(121, 1116.6f, -3196.319f, -40.35f, 90f);
		}
		if (!idle)
		{
			if (equipment)
			{
				switch (r.Next(4))
				{
				case 0:
					add(98, 1133.856f, -3198.268f, -40.662f, 180f);
					break;
				case 1:
					add(98, 1135.335f, -3198.268f, -40.662f, 180f);
					break;
				case 2:
					add(98, 1130.903f, -3198.268f, -40.662f, 180f);
					break;
				case 3:
					add(98, 1132.388f, -3198.268f, -40.662f, 180f);
					break;
				}
			}
			else if (r.Next(2) == 0)
			{
				add(98, 1130.903f, -3198.268f, -40.662f, 180f);
			}
			else
			{
				add(98, 1132.388f, -3198.268f, -40.662f, 180f);
			}
		}
		else
		{
			add(129, 1128.522f, -3197.19f, -39.662f, 0f);
		}
	}

	private static void Documents(int stage, bool idle, bool equipment, bool staff, bool security, Random r, AddScene add)
	{
		if (!idle)
		{
			add(108, 1169.308f, -3195.525f, -39.195f, 90f);
		}
		else
		{
			add(121, 1170.091f, -3196.462f, -39.013f, 90f);
		}
		if (!idle)
		{
			add(106, 1168.473f, -3196.648f, -39.195f, -90f);
		}
		else
		{
			add(121, 1167.12f, -3196.45f, -39.013f, -90f);
		}
		if (!idle)
		{
			add(106, 1164.277f, -3197.024f, -39.195f, 100.608f);
		}
		else
		{
			add(121, 1165.612f, -3196.869f, -39.013f, 90f);
		}
		if (!idle)
		{
			if (r.Next(2) == 0)
			{
				add(106, 1158.965f, -3197.123f, -39.195f, 180f);
			}
			else
			{
				add(107, 1164.827f, -3196.268f, -40.015f, 0f);
			}
		}
		if (security)
		{
			if (r.Next(2) == 0)
			{
				add(124, 1173.682f, -3198.277f, -39.998f, -104.76f);
			}
			else
			{
				add(125, 1173.606f, -3195.493f, -39.013f, 101.16f);
			}
		}
		if (staff && !idle)
		{
			add(108, 1163.492f, -3197.869f, -39.2f, -97.92f);
			add(108, 1160.124f, -3197.627f, -39.2f, 85.68f);
			add(106, 1159.25f, -3198.761f, -39.2f, -90f);
		}
	}

	internal static string[][] Clips(int activity)
	{
		return activity switch
		{
			95 => new string[1][] { new string[2] { "anim@amb@business@coc@coc_unpack_cut_left@", "coke_cut_coccutter" } },
			96 => new string[2][]
			{
				new string[2] { "anim@amb@business@coc@coc_unpack_cut@", "fullcut_cycle_cokecutter" },
				new string[2] { "anim@amb@business@coc@coc_unpack_cut@", "fullcut_cycle_cokepacker" }
			},
			97 => new string[1][] { new string[2] { "anim@amb@business@coc@coc_packing@", "full_cycle_basicmould_v1_pressoperator" } },
			98 => new string[1][] { new string[2] { "anim@amb@business@cfm@cfm_machine_oversee@", "watch_production_operator" } },
			101 => new string[1][] { new string[2] { "anim@amb@business@cfm@cfm_counting_notes@", "note_counting_v2_counter" } },
			102 => new string[1][] { new string[2] { "anim@amb@business@cfm@cfm_cut_sheets@", "cut_guilotine_v1_billcutter" } },
			103 => new string[1][] { new string[2] { "anim@amb@business@weed@weed_inspecting_high_dry@", "weed_inspecting_high_base_inspector" } },
			104 => new string[1][] { new string[2] { "anim@amb@business@weed@weed_inspecting_lo_med_hi@", "weed_stand_base_inspector" } },
			105 => new string[1][] { new string[2] { "anim@amb@business@weed@weed_inspecting_lo_med_hi@", "weed_spraybottle_crouch_base_inspector" } },
			106 => new string[1][] { new string[2] { "anim@amb@business@cfid@cfid_desk_id@", "close_inspection_idcounterfiter" } },
			107 => new string[2][]
			{
				new string[2] { "anim@amb@business@cfid@cfid_photograph@", "base_photographer" },
				new string[2] { "anim@amb@business@cfid@cfid_photograph@", "base_model" }
			},
			108 => new string[1][] { new string[2] { "anim@amb@business@cfid@cfid_desk_docs@", "close_inspection_idartist" } },
			110 => new string[1][] { new string[2] { "anim@amb@business@weed@weed_sorting_seated@", "sorter_right_sort_v1_sorter02" } },
			111 => new string[1][] { new string[2] { "anim@amb@business@weed@weed_sorting_seated@", "sorter_left_sort_v1_sorter01" } },
			112 => new string[1][] { new string[2] { "anim@amb@business@meth@meth_monitoring_cooking@cooking@", "chemical_pour_long_cooker" } },
			113 => new string[1][] { new string[2] { "anim@amb@business@meth@meth_monitoring_cooking@monitoring@", "base_idle_guage_monitor" } },
			114 => new string[1][] { new string[2] { "anim@amb@business@cfm@cfm_drying_notes@", "base_worker" } },
			116 => new string[1][] { new string[2] { "anim@amb@business@bgen@bgen_inspecting@", "inspecting_med_counting_01_inspector" } },
			117 => new string[1][] { new string[2] { "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_char01" } },
			118 => new string[2][]
			{
				new string[2] { "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_char02" },
				new string[2] { "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_char01" }
			},
			120 => new string[1][] { new string[2] { "anim@amb@business@bgen@bgen_no_work@", "stand_phone_idle_01_nowork" } },
			121 => new string[1][] { new string[2] { "anim@amb@business@cfid@cfid_desk_no_work_bgen_chair_no_work@", "look_around_lazyworker" } },
			122 => new string[1][] { new string[2] { "anim@amb@business@weed@weed_inspecting_lo_med_hi@", "weed_crouch_checkingleaves_idle_01_inspector" } },
			123 => new string[1][] { new string[2] { "anim@amb@business@weed@weed_inspecting_lo_med_hi@", "weed_spraybottle_stand_base_inspector" } },
			124 => new string[1][] { new string[2] { "anim@amb@office@seating@male@var_a@base@", "base" } },
			125 => new string[1][] { new string[2] { "missfbi_s4mop", "guard_idle_a" } },
			126 => new string[1][] { new string[2] { "anim@amb@business@coc@coc_packing_hi@", "full_cycle_v1_pressoperator" } },
			128 => new string[1][] { new string[2] { "anim@amb@business@meth@meth_monitoring_no_work@", "base_lazycook" } },
			129 => new string[1][] { new string[2] { "anim@amb@business@cfm@cfm_machine_no_work@", "hanging_out_operator" } },
			130 => new string[1][] { new string[2] { "anim@amb@clubhouse@seating@male@var_a@base@", "anim@amb@clubhouse@seating@female@var_a@base@" } },
			131 => new string[1][] { new string[2] { "anim@amb@business@cfm@cfm_cut_sheets@", "cut_guilotine_v1_billcutter" } },
			133 => new string[1][] { new string[2] { "amb@world_human_smoking_pot@male@base", "base" } },
			_ => null,
		};
	}

	internal static string[][] Props(int activity)
	{
		return activity switch
		{
			95 => new string[3][]
			{
				new string[3] { "bkr_prop_coke_bakingsoda_o", "anim@amb@business@coc@coc_unpack_cut_left@", "coke_cut_bakingsoda" },
				new string[3] { "prop_cs_credit_card", "anim@amb@business@coc@coc_unpack_cut_left@", "coke_cut_creditcard" },
				new string[3] { "prop_cs_credit_card", "anim@amb@business@coc@coc_unpack_cut_left@", "coke_cut_creditcard^1" }
			},
			96 => new string[10][]
			{
				new string[3] { "bkr_prop_coke_bakingsoda_o", "anim@amb@business@coc@coc_unpack_cut@", "fullcut_cycle_bakingsoda" },
				new string[3] { "prop_cs_credit_card", "anim@amb@business@coc@coc_unpack_cut@", "fullcut_cycle_creditcard" },
				new string[3] { "prop_cs_credit_card", "anim@amb@business@coc@coc_unpack_cut@", "fullcut_cycle_creditcard^1" },
				new string[3] { "bkr_prop_coke_fullscoop_01a", "anim@amb@business@coc@coc_unpack_cut@", "fullcut_cycle_cokescoop" },
				new string[3] { "bkr_prop_coke_fullscoop_01a", "anim@amb@business@coc@coc_unpack_cut@", "fullcut_cycle_cokescoop^1" },
				new string[3] { "bkr_prop_coke_fullmetalbowl_02", "anim@amb@business@coc@coc_unpack_cut@", "fullcut_cycle_cokebowl" },
				new string[3] { "bkr_prop_coke_box_01a", "anim@amb@business@coc@coc_unpack_cut@", "fullcut_cycle_cokebox" },
				new string[3] { "bkr_prop_coke_box_01a", "anim@amb@business@coc@coc_unpack_cut@", "fullcut_cycle_cokebox^1" },
				new string[3] { "bkr_prop_coke_box_01a", "anim@amb@business@coc@coc_unpack_cut@", "fullcut_cycle_cokebox^2" },
				new string[3] { "bkr_prop_coke_box_01a", "anim@amb@business@coc@coc_unpack_cut@", "fullcut_cycle_cokebox^3" }
			},
			97 => new string[5][]
			{
				new string[3] { "bkr_prop_coke_fullmetalbowl_02", "anim@amb@business@coc@coc_packing@", "full_cycle_basicmould_v1_cocbowl" },
				new string[3] { "bkr_prop_coke_mold_01a", "anim@amb@business@coc@coc_packing@", "full_cycle_basicmould_v1_cocmold" },
				new string[3] { "bkr_prop_coke_press_01aa", "anim@amb@business@coc@coc_packing@", "full_cycle_basicmould_v1_cocpress" },
				new string[3] { "bkr_prop_coke_fullscoop_01a", "anim@amb@business@coc@coc_packing@", "full_cycle_basicmould_v1_Scoop" },
				new string[3] { "bkr_prop_coke_cutblock_01", "anim@amb@business@coc@coc_packing@", "full_cycle_basicmould_v1_CocBlock" }
			},
			98 => new string[6][]
			{
				new string[3] { "bkr_prop_scrunched_moneypage", "anim@amb@business@cfm@cfm_machine_oversee@", "watch_production_ScrunchedMoney" },
				new string[3] { "bkr_prop_scrunched_moneypage", "anim@amb@business@cfm@cfm_machine_oversee@", "watch_production_ScrunchedMoney^1" },
				new string[3] { "bkr_prop_scrunched_moneypage", "anim@amb@business@cfm@cfm_machine_oversee@", "watch_production_ScrunchedMoney^2" },
				new string[3] { "bkr_prop_scrunched_moneypage", "anim@amb@business@cfm@cfm_machine_oversee@", "watch_production_ScrunchedMoney^3" },
				new string[3] { "bkr_prop_scrunched_moneypage", "anim@amb@business@cfm@cfm_machine_oversee@", "watch_production_ScrunchedMoney^4" },
				new string[3] { "bkr_prop_scrunched_moneypage", "anim@amb@business@cfm@cfm_machine_oversee@", "watch_production_ScrunchedMoney^5" }
			},
			101 => new string[7][]
			{
				new string[3] { "bkr_prop_clubhouse_chair_01", "anim@amb@business@cfm@cfm_counting_notes@", "note_counting_v2_chair" },
				new string[3] { "bkr_prop_money_wrapped_01", "anim@amb@business@cfm@cfm_counting_notes@", "note_counting_v2_moneyWrap" },
				new string[3] { "bkr_prop_money_unsorted_01", "anim@amb@business@cfm@cfm_counting_notes@", "note_counting_v2_moneyUnsorted" },
				new string[3] { "bkr_prop_coke_tin_01", "anim@amb@business@cfm@cfm_counting_notes@", "note_counting_v2_moneyBin" },
				new string[3] { "bkr_prop_money_wrapped_01", "anim@amb@business@cfm@cfm_counting_notes@", "note_counting_v2_MoneyWrap^1" },
				new string[3] { "bkr_prop_money_unsorted_01", "anim@amb@business@cfm@cfm_counting_notes@", "note_counting_v2_moneyUnsorted^1" },
				new string[3] { "bkr_prop_tin_cash_01a", "anim@amb@business@cfm@cfm_counting_notes@", "note_counting_v2_BinMoney" }
			},
			102 => new string[12][]
			{
				new string[3] { "bkr_prop_fakeid_papercutter", "anim@amb@business@cfm@cfm_cut_sheets@", "cut_guilotine_v1_papercutter" },
				new string[3] { "bkr_prop_cutter_moneypage", "anim@amb@business@cfm@cfm_cut_sheets@", "cut_guilotine_v1_singlemoneypage" },
				new string[3] { "bkr_prop_cutter_moneypage", "anim@amb@business@cfm@cfm_cut_sheets@", "cut_guilotine_v1_singlemoneypage^1" },
				new string[3] { "bkr_prop_cutter_moneypage", "anim@amb@business@cfm@cfm_cut_sheets@", "cut_guilotine_v1_singlemoneypage^2" },
				new string[3] { "bkr_prop_fakeid_table", "anim@amb@business@cfm@cfm_cut_sheets@", "cut_guilotine_v1_table" },
				new string[3] { "bkr_prop_cutter_moneystack_01a", "anim@amb@business@cfm@cfm_cut_sheets@", "cut_guilotine_v1_moneyStack" },
				new string[3] { "bkr_prop_cutter_moneystrip", "anim@amb@business@cfm@cfm_cut_sheets@", "cut_guilotine_v1_SingleMoneyStrip^4" },
				new string[3] { "bkr_prop_cutter_moneystrip", "anim@amb@business@cfm@cfm_cut_sheets@", "cut_guilotine_v1_SingleMoneyStrip^3" },
				new string[3] { "bkr_prop_cutter_moneystrip", "anim@amb@business@cfm@cfm_cut_sheets@", "cut_guilotine_v1_SingleMoneyStrip^2" },
				new string[3] { "bkr_prop_cutter_moneystrip", "anim@amb@business@cfm@cfm_cut_sheets@", "cut_guilotine_v1_SingleMoneyStrip^1" },
				new string[3] { "bkr_prop_cutter_moneystrip", "anim@amb@business@cfm@cfm_cut_sheets@", "cut_guilotine_v1_SingleMoneyStrip" },
				new string[3] { "bkr_prop_cutter_singlestack_01a", "anim@amb@business@cfm@cfm_cut_sheets@", "cut_guilotine_v1_SingleStack" }
			},
			103 => new string[2][]
			{
				new string[3] { "bkr_prop_fakeid_clipboard_01a", "anim@amb@business@weed@weed_inspecting_high_dry@", "weed_inspecting_high_base_clipboard" },
				new string[3] { "bkr_prop_fakeid_penclipboard", "anim@amb@business@weed@weed_inspecting_high_dry@", "weed_inspecting_high_base_pen" }
			},
			105 => new string[1][] { new string[3] { "bkr_prop_weed_spray_01a", "anim@amb@business@weed@weed_inspecting_lo_med_hi@", "weed_spraybottle_crouch_base_spraybottle" } },
			106 => new string[10][]
			{
				new string[3] { "close_inspection_ruler", "anim@amb@business@cfid@cfid_desk_id@", "close_inspection_ruler" },
				new string[3] { "bkr_prop_fakeid_scalpel_02a", "anim@amb@business@cfid@cfid_desk_id@", "close_inspection_scalpel" },
				new string[3] { "bkr_prop_fakeid_singledriverl", "anim@amb@business@cfid@cfid_desk_id@", "close_inspection_driverslicense" },
				new string[3] { "bkr_prop_fakeid_singledriverl", "anim@amb@business@cfid@cfid_desk_id@", "close_inspection_driverslicense^1" },
				new string[3] { "bkr_prop_fakeid_singledriverl", "anim@amb@business@cfid@cfid_desk_id@", "close_inspection_driverslicense^2" },
				new string[3] { "bkr_prop_fakeid_singledriverl", "anim@amb@business@cfid@cfid_desk_id@", "close_inspection_driverslicense^3" },
				new string[3] { "bkr_prop_fakeid_singledriverl", "anim@amb@business@cfid@cfid_desk_id@", "close_inspection_driverslicense^3" },
				new string[3] { "prop_off_chair_04_s", "anim@amb@business@cfid@cfid_desk_id@", "close_inspection_chair" },
				new string[3] { "bkr_prop_fakeid_foiltipper", "anim@amb@business@cfid@cfid_desk_id@", "close_inspection_foilTipper" },
				new string[3] { "bkr_prop_fakeid_ruler_01a", "anim@amb@business@cfid@cfid_desk_id@", "close_inspection_ruler" }
			},
			107 => new string[1][] { new string[3] { "prop_ing_camera_01", "anim@amb@business@cfid@cfid_photograph@", "base_camera" } },
			108 => new string[5][]
			{
				new string[3] { "bkr_prop_fakeid_openpassport", "anim@amb@business@cfid@cfid_desk_docs@", "close_inspection_openpassport" },
				new string[3] { "bkr_prop_fakeid_bundlepassports", "anim@amb@business@cfid@cfid_desk_docs@", "close_inspection_bundlepassport" },
				new string[3] { "bkr_prop_fakeid_singlepassport", "anim@amb@business@cfid@cfid_desk_docs@", "close_inspection_singlepassport" },
				new string[3] { "bkr_prop_fakeid_magnifyingglass", "anim@amb@business@cfid@cfid_desk_docs@", "close_inspection_magnifyingglass" },
				new string[3] { "prop_off_chair_04_s", "anim@amb@business@cfid@cfid_desk_docs@", "close_inspection_chair" }
			},
			110 => new string[10][]
			{
				new string[3] { "bkr_prop_weed_dry_01a", "anim@amb@business@weed@weed_sorting_seated@", "sorter_right_sort_v1_weeddry01a" },
				new string[3] { "bkr_prop_weed_dry_01a", "anim@amb@business@weed@weed_sorting_seated@", "sorter_right_sort_v1_weeddry01a^1" },
				new string[3] { "bkr_prop_weed_leaf_01a", "anim@amb@business@weed@weed_sorting_seated@", "sorter_right_sort_v1_weedleaf01a" },
				new string[3] { "bkr_prop_weed_bag_01a", "anim@amb@business@weed@weed_sorting_seated@", "sorter_right_sort_v1_weedbag01a" },
				new string[3] { "bkr_prop_weed_bud_02b", "anim@amb@business@weed@weed_sorting_seated@", "sorter_right_sort_v1_weedbud02b" },
				new string[3] { "bkr_prop_weed_bud_02a", "anim@amb@business@weed@weed_sorting_seated@", "sorter_right_sort_v1_weedbud02a" },
				new string[3] { "bkr_prop_weed_bag_pile_01a", "anim@amb@business@weed@weed_sorting_seated@", "sorter_right_sort_v1_weedbagpile01a" },
				new string[3] { "bkr_prop_weed_chair_01a", "anim@amb@business@weed@weed_sorting_seated@", "sorter_right_sort_v1_chair01" },
				new string[3] { "bkr_prop_weed_bucket_open_01a", "anim@amb@business@weed@weed_sorting_seated@", "sorter_right_sort_v1_bucket01a^1" },
				new string[3] { "bkr_prop_weed_bud_02b", "anim@amb@business@weed@weed_sorting_seated@", "sorter_right_sort_v1_weedbud02b^4" }
			},
			111 => new string[10][]
			{
				new string[3] { "bkr_prop_weed_dry_01a", "anim@amb@business@weed@weed_sorting_seated@", "sorter_left_sort_v1_weeddry01a" },
				new string[3] { "bkr_prop_weed_dry_01a", "anim@amb@business@weed@weed_sorting_seated@", "sorter_left_sort_v1_weeddry01a^1" },
				new string[3] { "bkr_prop_weed_leaf_01a", "anim@amb@business@weed@weed_sorting_seated@", "sorter_left_sort_v1_weedleaf01a" },
				new string[3] { "bkr_prop_weed_bag_01a", "anim@amb@business@weed@weed_sorting_seated@", "sorter_left_sort_v1_weedbag01a" },
				new string[3] { "bkr_prop_weed_bud_02b", "anim@amb@business@weed@weed_sorting_seated@", "sorter_left_sort_v1_weedbud02b" },
				new string[3] { "bkr_prop_weed_bud_02a", "anim@amb@business@weed@weed_sorting_seated@", "sorter_left_sort_v1_weedbud02a" },
				new string[3] { "bkr_prop_weed_bag_pile_01a", "anim@amb@business@weed@weed_sorting_seated@", "sorter_left_sort_v1_weedbagpile01a" },
				new string[3] { "bkr_prop_weed_chair_01a", "anim@amb@business@weed@weed_sorting_seated@", "sorter_left_sort_v1_chair02" },
				new string[3] { "bkr_prop_weed_bucket_open_01a", "anim@amb@business@weed@weed_sorting_seated@", "sorter_left_sort_v1_bucket01a" },
				new string[3] { "bkr_prop_weed_bud_02b", "anim@amb@business@weed@weed_sorting_seated@", "sorter_left_sort_v1_weedbud02b^3" }
			},
			112 => new string[4][]
			{
				new string[3] { "bkr_prop_meth_sacid", "anim@amb@business@meth@meth_monitoring_cooking@cooking@", "chemical_pour_long_sacid" },
				new string[3] { "bkr_prop_meth_ammonia", "anim@amb@business@meth@meth_monitoring_cooking@cooking@", "chemical_pour_long_ammonia" },
				new string[3] { "bkr_prop_fakeid_clipboard_01a", "anim@amb@business@meth@meth_monitoring_cooking@cooking@", "chemical_pour_long_clipboard" },
				new string[3] { "prop_pencil_01", "anim@amb@business@meth@meth_monitoring_cooking@cooking@", "chemical_pour_long_pencil" }
			},
			113 => new string[2][]
			{
				new string[3] { "bkr_prop_fakeid_clipboard_01a", "anim@amb@business@meth@meth_monitoring_cooking@monitoring@", "base_idle_guage_clipboard^1" },
				new string[3] { "prop_pencil_01", "anim@amb@business@meth@meth_monitoring_cooking@monitoring@", "base_idle_guage_pencil^1" }
			},
			114 => new string[3][]
			{
				new string[3] { "bkr_prop_money_pokerbucket", "anim@amb@business@cfm@cfm_drying_notes@", "base_bucket" },
				new string[3] { "bkr_prop_money_unsorted_01", "anim@amb@business@cfm@cfm_drying_notes@", "base_money01" },
				new string[3] { "bkr_prop_money_unsorted_01", "anim@amb@business@cfm@cfm_drying_notes@", "base_money01^1" }
			},
			116 => new string[2][]
			{
				new string[3] { "prop_pencil_01", "anim@amb@business@bgen@bgen_inspecting@", "inspecting_med_counting_01_pencil" },
				new string[3] { "bkr_prop_fakeid_clipboard_01a", "anim@amb@business@bgen@bgen_inspecting@", "inspecting_med_counting_01_clipboard" }
			},
			117 => new string[13][]
			{
				new string[3] { "bkr_prop_meth_scoop_01a", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_scoop" },
				new string[3] { "bkr_prop_coke_scale_01", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_scale" },
				new string[3] { "bkr_prop_fakeid_penclipboard", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_pen" },
				new string[3] { "bkr_prop_fakeid_clipboard_01a", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_clipboard" },
				new string[3] { "bkr_prop_meth_bigbag_04a", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_box01" },
				new string[3] { "bkr_prop_meth_bigbag_03a", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_box01^1" },
				new string[3] { "bkr_prop_meth_openbag_02", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_methbag01" },
				new string[3] { "bkr_prop_meth_openbag_02", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_methbag01^1" },
				new string[3] { "bkr_prop_meth_openbag_02", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_methbag01^2" },
				new string[3] { "bkr_prop_meth_openbag_02", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_methbag01^3" },
				new string[3] { "bkr_prop_meth_openbag_02", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_methbag01^4" },
				new string[3] { "bkr_prop_meth_openbag_02", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_methbag01^5" },
				new string[3] { "bkr_prop_meth_openbag_02", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_methbag01^6" }
			},
			118 => new string[20][]
			{
				new string[3] { "w_me_hammer", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_hammer" },
				new string[3] { "bkr_prop_meth_smashedtray_01_frag_", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_tray01" },
				new string[3] { "bkr_prop_meth_tray_02a", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_tray01^1" },
				new string[3] { "bkr_prop_meth_tray_02a", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_tray01^2" },
				new string[3] { "bkr_prop_meth_smashedtray_01_frag_", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_tray01^3" },
				new string[3] { "bkr_prop_meth_smashedtray_01_frag_", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_tray01^4" },
				new string[3] { "bkr_prop_meth_bigbag_04a", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_box01" },
				new string[3] { "bkr_prop_meth_bigbag_03a", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_box01^1" },
				new string[3] { "bkr_prop_meth_openbag_02", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_methbag01" },
				new string[3] { "bkr_prop_meth_openbag_02", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_methbag01^1" },
				new string[3] { "bkr_prop_meth_openbag_02", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_methbag01^2" },
				new string[3] { "bkr_prop_meth_openbag_02", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_methbag01^3" },
				new string[3] { "bkr_prop_meth_openbag_02", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_methbag01^4" },
				new string[3] { "bkr_prop_meth_openbag_02", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_methbag01^5" },
				new string[3] { "bkr_prop_meth_openbag_02", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_methbag01^6" },
				new string[3] { "bkr_prop_meth_scoop_01a", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_scoop" },
				new string[3] { "bkr_prop_coke_scale_01", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_scale" },
				new string[3] { "bkr_prop_fakeid_penclipboard", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_pen" },
				new string[3] { "bkr_prop_fakeid_clipboard_01a", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_clipboard" },
				new string[3] { "bkr_prop_meth_tray_02a", "anim@amb@business@meth@meth_smash_weight_check@", "break_weigh_tray01^5" }
			},
			120 => new string[1][] { new string[3] { "prop_npc_phone", "anim@amb@business@bgen@bgen_no_work@", "stand_phone_idle_01_phone01" } },
			121 => new string[1][] { new string[3] { "prop_npc_phone", "anim@amb@business@cfid@cfid_desk_no_work_bgen_chair_no_work@", "look_around_phone" } },
			123 => new string[1][] { new string[3] { "bkr_prop_weed_spray_01a", "anim@amb@business@weed@weed_inspecting_lo_med_hi@", "weed_spraybottle_stand_base_spraybottle" } },
			126 => new string[13][]
			{
				new string[3] { "bkr_prop_coke_fullscoop_01a", "anim@amb@business@coc@coc_packing_hi@", "full_cycle_v1_scoop" },
				new string[3] { "bkr_prop_coke_doll", "anim@amb@business@coc@coc_packing_hi@", "full_cycle_v1_cocdoll" },
				new string[3] { "bkr_prop_coke_boxeddoll", "anim@amb@business@coc@coc_packing_hi@", "full_cycle_v1_boxedDoll" },
				new string[3] { "bkr_prop_coke_dollcast", "anim@amb@business@coc@coc_packing_hi@", "full_cycle_v1_dollcast" },
				new string[3] { "bkr_prop_coke_dollmould", "anim@amb@business@coc@coc_packing_hi@", "full_cycle_v1_dollmould" },
				new string[3] { "bkr_prop_coke_fullmetalbowl_02", "anim@amb@business@coc@coc_packing_hi@", "full_cycle_v1_cocbowl" },
				new string[3] { "bkr_prop_coke_dollcast", "anim@amb@business@coc@coc_packing_hi@", "full_cycle_v1_dollCast^1" },
				new string[3] { "bkr_prop_coke_dollcast", "anim@amb@business@coc@coc_packing_hi@", "full_cycle_v1_dollCast^2" },
				new string[3] { "bkr_prop_coke_dollcast", "anim@amb@business@coc@coc_packing_hi@", "full_cycle_v1_dollCast^3" },
				new string[3] { "bkr_prop_coke_press_01b", "anim@amb@business@coc@coc_packing_hi@", "full_cycle_v1_cokePress" },
				new string[3] { "bkr_prop_coke_dollboxfolded", "anim@amb@business@coc@coc_packing_hi@", "full_cycle_v1_FoldedBox" },
				new string[3] { "bkr_prop_coke_dollboxfolded", "anim@amb@business@coc@coc_packing_hi@", "full_cycle_v1_FoldedBox^1" },
				new string[3] { "bkr_prop_coke_dollboxfolded", "anim@amb@business@coc@coc_packing_hi@", "full_cycle_v1_FoldedBox^2" }
			},
			128 => new string[2][]
			{
				new string[3] { "p_loose_rag_01_s", "anim@amb@business@meth@meth_monitoring_no_work@", "base_rag" },
				new string[3] { "bkr_prop_biker_tool_broom", "anim@amb@business@meth@meth_monitoring_no_work@", "base_broom" }
			},
			131 => new string[3][]
			{
				new string[3] { "bkr_prop_fakeid_papercutter", "anim@amb@business@cfm@cfm_cut_sheets@", "cut_guilotine_v1_papercutter" },
				new string[3] { "bkr_prop_fakeid_table", "anim@amb@business@cfm@cfm_cut_sheets@", "cut_guilotine_v1_table" },
				new string[3] { "bkr_prop_cutter_moneystack_01a", "anim@amb@business@cfm@cfm_cut_sheets@", "cut_guilotine_v1_moneyStack" }
			},
			_ => null,
		};
	}
}
