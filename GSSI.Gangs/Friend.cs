using System;
using System.Runtime.Serialization;

namespace GSSI.Gangs;

[DataContract]
public class Friend
{
	[DataMember(Order = 0)]
	public string Id;

	[DataMember(Order = 1)]
	public string First;

	[DataMember(Order = 2)]
	public string Nick;

	[DataMember(Order = 3)]
	public string Last;

	[DataMember(Order = 4)]
	public string Model;

	[DataMember(Order = 5)]
	public bool Female;

	[DataMember(Order = 6)]
	public string Perk;

	[DataMember(Order = 7)]
	public int Xp;

	[DataMember(Order = 8)]
	public int Lives = 3;

	[DataMember(Order = 9)]
	public float HospitalUntil;

	[DataMember(Order = 10)]
	public bool Dead;

	[DataMember(Order = 11)]
	public bool Unique;

	[DataMember(Order = 12)]
	public bool Councillor;

	[DataMember(Order = 13)]
	public int Kills;

	[DataMember(Order = 14)]
	public string Gang;

	[DataMember(Order = 15)]
	public int[] Look;

	public string Name
	{
		get
		{
			if (!string.IsNullOrEmpty(Nick))
			{
				return First + " \"" + Nick + "\" " + Last;
			}
			return First + " " + Last;
		}
	}

	public int Level => Math.Min(10, 1 + Xp / 100);
}
