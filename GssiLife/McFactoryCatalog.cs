using System;
using System.Globalization;
using GTA.Math;

namespace GssiLife;

internal static class McFactoryCatalog
{
	internal sealed class Site
	{
		public readonly string Area;

		public readonly int Price;

		public readonly Vector3 Entrance;

		public readonly Vector3 DeliverySpawn;

		public readonly float DeliveryHeading;

		public Site(string area, int price, Vector3 entrance, Vector3 deliverySpawn, float deliveryHeading)
		{
			Area = area;
			Price = price;
			Entrance = entrance;
			DeliverySpawn = deliverySpawn;
			DeliveryHeading = deliveryHeading;
		}
	}

	internal sealed class Factory
	{
		public readonly string Category;

		public readonly string Name;

		public readonly string Ipl;

		public readonly Vector3 Probe;

		public readonly int EquipmentPrice;

		public readonly int StaffPrice;

		public readonly int SecurityPrice;

		public readonly Site[] Sites;

		public Factory(string category, string name, string ipl, Vector3 probe, int equipmentPrice, int staffPrice, int securityPrice, Site[] sites)
		{
			Category = category;
			Name = name;
			Ipl = ipl;
			Probe = probe;
			EquipmentPrice = equipmentPrice;
			StaffPrice = staffPrice;
			SecurityPrice = securityPrice;
			Sites = sites;
		}

		public PropertyOffer Offer(int location)
		{
			if (location < 0 || location >= Sites.Length)
			{
				throw new ArgumentOutOfRangeException("location");
			}
			PropertyOffer propertyOffer = new PropertyOffer();
			propertyOffer.Id = Category + "_" + location.ToString(CultureInfo.InvariantCulture);
			propertyOffer.Category = Category;
			propertyOffer.Name = Name + " — " + Sites[location].Area;
			propertyOffer.Location = location;
			propertyOffer.BasePrice = Sites[location].Price;
			return propertyOffer;
		}
	}

	internal static readonly Vector3[] InteriorDoors = new Vector3[5]
	{
		new Vector3(997.17f, -3200.7f, -37.3f),
		new Vector3(1088.69f, -3188.02f, -39.8f),
		new Vector3(1065.95f, -3183.58f, -40.5f),
		new Vector3(1138.06f, -3198.819f, -40.7f),
		new Vector3(1173.056f, -3196.576f, -40f)
	};

	internal static readonly Vector3[] Desks = new Vector3[5]
	{
		new Vector3(1001.993f, -3195.327f, -39.95f),
		new Vector3(1087.581f, -3194.409f, -39.95f),
		new Vector3(1044.225f, -3194.555f, -39.1f),
		new Vector3(1129.197f, -3194.384f, -41.4f),
		new Vector3(1160.49f, -3192.012f, -39.95f)
	};

	internal static readonly Factory[] Factories = new Factory[5]
	{
		new Factory("mc_meth", "Лаборатория метамфетамина", "bkr_biker_interior_placement_interior_2_biker_dlc_int_ware01_milo", new Vector3(1009.5f, -3196.6f, -38.99682f), 1100000, 331500, 513000, new Site[5]
		{
			new Site("Grand Senora Desert", 910000, new Vector3(201.931f, 2461.831f, 54.7f), new Vector3(212.0342f, 2469.23f, 55.88f), 8f),
			new Site("Paleto Bay", 1024800, new Vector3(48.67f, 6305.617f, 30.6f), new Vector3(39.9f, 6295.227f, 31f), 118f),
			new Site("Terminal", 1365000, new Vector3(1181.139f, -3113.849f, 5.5f), new Vector3(1189.169f, -3104.305f, 6f), 0f),
			new Site("El Burro Heights", 1729000, new Vector3(1440.672f, -1669.23f, 65.5f), new Vector3(1452.362f, -1687.526f, 66f), 148f),
			new Site("Cayo Perico North Dock", 1900000, IslandBiz.MethDoor, IslandBiz.MethVan, 0f)
		}),
		new Factory("mc_cocaine", "Кокаиновый склад", "bkr_biker_interior_placement_interior_4_biker_dlc_int_ware03_milo", new Vector3(1093.6f, -3196.6f, -38.99841f), 935000, 390000, 570000, new Site[5]
		{
			new Site("Alamo Sea", 975000, new Vector3(387.5449f, 3585.162f, 32.5f), new Vector3(379.3169f, 3592.716f, 33.5f), -73f),
			new Site("Paleto Bay", 1098000, new Vector3(52.163f, 6486.41f, 30.5f), new Vector3(61.58f, 6474.956f, 31f), 134f),
			new Site("Elysian Island", 1462500, new Vector3(-253.4037f, -2591.267f, 5f), new Vector3(-256.4055f, -2578.896f, 6f), -4f),
			new Site("Morningwood", 1852500, new Vector3(-1462.221f, -382.029f, 37.5f), new Vector3(-1468.424f, -390.9298f, 38.8f), 139f),
			new Site("Cayo Perico Main Dock", 2030000, IslandBiz.CocaineDoor, IslandBiz.CocaineVan, 90f)
		}),
		new Factory("mc_weed", "Ферма каннабиса", "bkr_biker_interior_placement_interior_3_biker_dlc_int_ware02_milo", new Vector3(1051.491f, -3196.536f, -39.14842f), 990000, 273000, 313500, new Site[11]
		{
			new Site("San Chianski Mountain Range", 715000, new Vector3(2848.095f, 4450.078f, 48f), new Vector3(2882.437f, 4462.606f, 48f), -40f),
			new Site("Mount Chiliad", 805200, new Vector3(416.8681f, 6520.77f, 27.2f), new Vector3(408.06f, 6492.118f, 29f), 179f),
			new Site("Elysian Island", 1072500, new Vector3(134.326f, -2476.311f, 5f), new Vector3(136.3743f, -2480.311f, 6.2f), -36f),
			new Site("Downtown Vinewood", 1358500, new Vector3(115.4127f, 170.6449f, 111.5f), new Vector3(122.78f, 163.2095f, 104.8f), 70f),
			new Site("Cayo Perico Plantation", 1490000, IslandBiz.WeedDoor, IslandBiz.WeedVan, 150f),

			new Site("Braddock Farm, Mount Chiliad", 1250000, WeedFields.Anchors[0], WeedFields.Vans[0], 90f),
			new Site("O'Neil Ranch, Grand Senora", 1100000, WeedFields.Anchors[1], WeedFields.Vans[1], 180f),
			new Site("Grapeseed Fields", 1350000, WeedFields.Anchors[2], WeedFields.Vans[2], 0f),
			new Site("Sandy Shores Farm (rival)", 900000, WeedFields.Anchors[3], WeedFields.Vans[3], 270f),
			new Site("Paleto Forest Clearing (rival)", 950000, WeedFields.Anchors[4], WeedFields.Vans[4], 45f),
			new Site("Raton Canyon Grow (rival)", 1000000, WeedFields.Anchors[5], WeedFields.Vans[5], 135f)
		}),
		new Factory("mc_cash", "Фабрика фальшивых денег", "bkr_biker_interior_placement_interior_5_biker_dlc_int_ware04_milo", new Vector3(1121.897f, -3195.338f, -40.4025f), 880000, 273000, 456000, new Site[5]
		{
			new Site("Grand Senora Desert", 845000, new Vector3(636.8149f, 2784.972f, 41.1f), new Vector3(647.5464f, 2757.564f, 42f), -175f),
			new Site("Paleto Bay", 951600, new Vector3(-413.6141f, 6171.856f, 30.5f), new Vector3(-420.3352f, 6173.263f, 31f), -44f),
			new Site("Cypress Flats", 1267500, new Vector3(671.34f, -2667.699f, 5.4f), new Vector3(665.9106f, -2676.63f, 6f), 88f),
			new Site("Vespucci Canals", 1605500, new Vector3(-1154.091f, -1391.368f, 4.2f), new Vector3(-1173.426f, -1388.985f, 5f), 33f),
			new Site("Cayo Perico South Dock", 1760000, IslandBiz.CashDoor, IslandBiz.CashVan, 270f)
		}),
		new Factory("mc_documents", "Подделка документов", "bkr_biker_interior_placement_interior_6_biker_dlc_int_ware05_milo", new Vector3(1165f, -3196.6f, -39.01306f), 550000, 195000, 285000, new Site[5]
		{
			new Site("Grapeseed", 650000, new Vector3(1658.18f, 4851.34f, 41f), new Vector3(1637.37f, 4847.85f, 42f), -171f),
			new Site("Paleto Bay", 732000, new Vector3(-163.4019f, 6334.985f, 30.5f), new Vector3(-170.1115f, 6311.16f, 31f), -132f),
			new Site("Elysian Island", 975000, new Vector3(-331.6698f, -2779.057f, 4.5f), new Vector3(-327.4135f, -2764.174f, 5f), 90f),
			new Site("Textile City", 1235000, new Vector3(300.1986f, -759.1166f, 28.5f), new Vector3(305.54f, -696.8333f, 29f), -113f),
			new Site("Cayo Perico South Pier", 1350000, IslandBiz.DocsDoor, IslandBiz.DocsVan, 0f)
		})
	};
}
