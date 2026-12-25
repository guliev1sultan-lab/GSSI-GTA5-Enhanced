using System;
using System.Globalization;
using GTA;
using GTA.Math;

namespace GssiLife;

internal sealed class PropertyDef
{
	internal sealed class Option
	{
		public string Label;

		public string[] Names;

		public long[] Prices;

		public bool Hidden;
	}

	internal sealed class Site
	{
		public string Name;

		public long Price;

		public Vector3 Entrance;

		public Vector3 Inside;

		public string ExteriorIpl;
	}

	public string Category;

	public string Title;

	public string Brand;

	public string InteriorIpl;

	public bool Exclusive = true;

	public Site[] Sites;

	public Vector3 Probe;

	public Vector3 SafePoint;

	public int SafeDoorModel;

	public Vector3 SafeDoor;

	public float SafeDoorHeading;

	public bool SafeSceneAtDoor;

	public string SafeOfficeDictionary;

	public int SafeCashTable;

	public Action<PropertyDef, BusinessState> SafeDoorFor;

	public Option[] Options = new Option[0];

	public int SafeCap;

	public Func<PlayerState, BusinessState, int> DailyIncome;

	public Action<BusinessState, Action<string, bool>, Func<int, int>> Sets;

	public Func<PlayerState, BusinessState, Ped, Action, bool> Inside;

	public Action<PlayerState, BusinessState, Action> Tick;

	public Action<PlayerState, BusinessState> OnPurchased;

	public Action<int, BusinessState> Tints;

	public int Blip = 374;

	internal int Choice(BusinessState b, int option)
	{
		return (b.Decor >>> option * 4) & 0xF;
	}

	internal static int Pack(int[] choices)
	{
		int num = 0;
		for (int i = 0; i < choices.Length && i < 8; i++)
		{
			num |= (choices[i] & 0xF) << i * 4;
		}
		return num;
	}

	internal PropertyPurchaseOption[] PurchaseOptionsList()
	{
		PropertyPurchaseOption[] array = new PropertyPurchaseOption[Options.Length];
		for (int i = 0; i < array.Length; i++)
		{
			int shift = i * 4;
			Option option = Options[i];
			array[i] = new PropertyPurchaseOption(option.Label, "", option.Names, option.Prices, delegate(PurchaseOptions o, int index)
			{
				o.Decor = (o.Decor & ~(15 << shift)) | ((index & 0xF) << shift);
			});
			array[i].Hidden = option.Hidden;
		}
		return array;
	}

	internal long OptionsPrice(PurchaseOptions o)
	{
		long num = 0L;
		for (int i = 0; i < Options.Length; i++)
		{
			int num2 = (o.Decor >>> i * 4) & 0xF;
			if (num2 < Options[i].Prices.Length)
			{
				num += Options[i].Prices[num2];
			}
		}
		return num;
	}

	internal PropertyOffer Offer(int location)
	{
		PropertyOffer propertyOffer = new PropertyOffer();
		propertyOffer.Id = Category + "_" + location.ToString(CultureInfo.InvariantCulture);
		propertyOffer.Category = Category;
		propertyOffer.Name = Brand + " " + Sites[location].Name;
		propertyOffer.Location = location;
		propertyOffer.BasePrice = Sites[location].Price;
		propertyOffer.Exclusive = Exclusive;
		return propertyOffer;
	}
}
