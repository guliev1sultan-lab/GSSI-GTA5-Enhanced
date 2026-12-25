using System.Runtime.Serialization;

namespace GSSI.Guards;

[DataContract]
public class GuardsFile
{
	[DataMember(Order = 0)] public int Version = 4;
	[DataMember(Order = 1)] public int Count = 3;
	[DataMember(Order = 2)] public int Preset = 0;
	[DataMember(Order = 3)] public string Skin = "";
	[DataMember(Order = 4)] public int Primary = -1;
	[DataMember(Order = 5)] public int Secondary = -1;
	[DataMember(Order = 6)] public int Mode = 0;
	[DataMember(Order = 7)] public int Car = 0;
	[DataMember(Order = 8)] public int Roe = 0;
	[DataMember(Order = 9)] public int Accuracy = 60;
	[DataMember(Order = 10)] public bool Armor = true;
	[DataMember(Order = 11)] public bool Paid = true;
	[DataMember(Order = 12)] public int HealthBonus = 0;
	[DataMember(Order = 13)] public bool NoHeadshot = true;

	[DataMember(Order = 20)] public int ConvoyCars = 2;
	[DataMember(Order = 21)] public int PerCar = 3;
	[DataMember(Order = 22)] public int Sirens = 1;
	[DataMember(Order = 23)] public bool CarArmor = true;
	[DataMember(Order = 24)] public bool CarGod = false;
	[DataMember(Order = 25)] public bool GuardGod = false;
	[DataMember(Order = 26)] public int Spacing = 12;
	[DataMember(Order = 27)] public int MaxSpeed = 140;
	[DataMember(Order = 28)] public int DriveStyle = 1;
	[DataMember(Order = 29)] public int Formation = 0;
	[DataMember(Order = 30)] public bool Dismount = true;
	[DataMember(Order = 31)] public bool BlackCars = true;
	[DataMember(Order = 32)] public bool Vip = true;
	[DataMember(Order = 33)] public int VipCar = 5;
}
