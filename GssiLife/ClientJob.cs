using System.Collections.Generic;

namespace GssiLife;

public sealed class ClientJob
{
	public string Model = "";

	public string Label = "";

	public int VehicleClass;

	public int Lift;

	public string LikedExtra = "";

	public string DislikedExtra = "";

	public string ExtraDone = "";

	public readonly List<ClientTask> Tasks = new List<ClientTask>();

	public bool Ready
	{
		get
		{
			foreach (ClientTask task in Tasks)
			{
				if (!task.Done)
				{
					return false;
				}
			}
			return Tasks.Count > 0;
		}
	}
}
