using System.Collections.Generic;
using System.Linq;

namespace GSSI.Gangs;

public class Squad
{
	public string GangId;

	public string TargetGang;

	public List<Zone> Zones;

	public int Total;

	public int ToSpawn;

	public bool HostileToPlayer;

	public int KilledByPlayer;

	public float NextSpawn;

	public readonly List<Member> Members = new List<Member>();

	public readonly List<Ride> Rides = new List<Ride>();

	public int Alive => Members.Count((Member m) => !m.Dead);

	public bool Wiped
	{
		get
		{
			if (ToSpawn == 0)
			{
				return Alive == 0;
			}
			return false;
		}
	}
}
