using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GssiLife;

internal sealed class McProductProps
{
	private readonly List<Prop> props = new List<Prop>();

	private int shownType = -1;

	private int shownStock = -1;

	internal void Refresh(int type, BusinessState business)
	{
		int num = ((business != null && business.Owned && business.Active) ? Math.Max(0, business.Stock) : 0);
		if (type == shownType && num == shownStock)
		{
			return;
		}
		Clear();
		shownType = type;
		shownStock = num;
		if (num == 0)
		{
			return;
		}
		Model model = new Model(McProductData.Model[type]);
		if (!model.IsInCdImage || !model.Request(3000))
		{
			GssiLog.Write("mc product model missing " + McProductData.Model[type]);
			return;
		}
		int num2 = ((type == 3) ? 40 : McProductData.Position[type].Length);
		for (int i = 0; i < num && i < num2; i++)
		{
			Vector3 rotation = Vector3.Zero;
			Vector3 vector;
			if (type == 3)
			{
				vector = McProductData.CashStack[i / 10];
				vector.Z += (float)(i % 10) * 0.0728f;
			}
			else
			{
				vector = McProductData.Position[type][i];
				rotation = McProductData.Rotation[type][i];
			}
			Prop prop = World.CreateProp(model, vector, dynamic: false, placeOnGround: false);
			if (!(prop == null))
			{
				prop.PositionNoOffset = vector;
				prop.Rotation = rotation;
				prop.IsPositionFrozen = true;
				props.Add(prop);
			}
		}
		model.MarkAsNoLongerNeeded();
	}

	internal void Clear()
	{
		foreach (Prop prop in props)
		{
			if (prop != null && prop.Exists())
			{
				prop.Delete();
			}
		}
		props.Clear();
		shownType = -1;
		shownStock = -1;
	}
}
