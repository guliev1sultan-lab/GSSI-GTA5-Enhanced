using System.Collections.Generic;
using GTA;

namespace GSSI.Gangs;

public class Ride
{
	public Vehicle Vehicle;

	public readonly List<Member> Crew = new List<Member>();

	public bool Patrol;

	public bool Unloaded;

	public float Since;

	public float NextOrder;

	public float FightAt = float.MaxValue;

	public float StillSince = -1f;

	public Member Driver
	{
		get
		{
			if (Crew.Count <= 0)
			{
				return null;
			}
			return Crew[0];
		}
	}
}
