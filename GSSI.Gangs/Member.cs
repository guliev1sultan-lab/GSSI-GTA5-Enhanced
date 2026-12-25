using GTA;

namespace GSSI.Gangs;

public class Member
{
	public Ped Ped;

	public Blip Blip;

	public bool Flashing;

	public bool ShownBlue;

	public string FriendId;

	public bool Provoker;

	public float NextTargetCheck;

	public bool Dead;

	public float NextAct;

	public float RouseAt;

	public int Rgb = -1;

	public bool Escort;

	public float EscortOrderAt;

	public Ride Ride;

	public float StuckSince = -1f;
}
