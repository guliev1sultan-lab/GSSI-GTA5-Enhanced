using System.Collections.Generic;
using System.Linq;
using GTA;

namespace GSSI.Gangs;

public class Session
{
	public int District;

	public string GangId;

	public List<Zone> Zones;

	public int Total;

	public readonly List<Member> Members = new List<Member>();

	public readonly List<PendingSpawn> Pending = new List<PendingSpawn>();

	public readonly List<Vehicle> Vehicles = new List<Vehicle>();

	public int VehiclesToPark;

	public readonly List<Ride> Rides = new List<Ride>();

	public int PatrolsToSpawn;

	public bool WarMode;

	public Alert Alert;

	public float Idle;

	public float FireAt;

	public float LeftAt = -1f;

	public int KilledByPlayer;

	public bool NoGangHintShown;

	public bool NoFundsHintShown;

	public float DeathDrain;

	public float EmptySince = -1f;

	public int Alive => Members.Count((Member m) => !m.Dead);

	public int Dead => Members.Count((Member m) => m.Dead);
}
