using System;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Jobs;

public class Trucker : SideJob
{
	private enum Kind
	{
		Standard,
		Fragile,
		Perishable,
		Illegal
	}

	private class Cargo
	{
		public string Key;

		public string Trailer;

		public Kind Kind;
	}

	private static readonly string[] Trucks = new string[5] { "phantom", "hauler", "packer", "phantom3", "hauler2" };

	private static readonly Cargo[] Cargos = new Cargo[18]
	{
		new Cargo
		{
			Key = "furniture",
			Trailer = "trailers",
			Kind = Kind.Fragile
		},
		new Cargo
		{
			Key = "appliances",
			Trailer = "trailers3",
			Kind = Kind.Fragile
		},
		new Cargo
		{
			Key = "electronics",
			Trailer = "trailers2",
			Kind = Kind.Fragile
		},
		new Cargo
		{
			Key = "clothes",
			Trailer = "trailers",
			Kind = Kind.Standard
		},
		new Cargo
		{
			Key = "meat",
			Trailer = "trailers2",
			Kind = Kind.Perishable
		},
		new Cargo
		{
			Key = "dairy",
			Trailer = "trailers2",
			Kind = Kind.Perishable
		},
		new Cargo
		{
			Key = "fruit",
			Trailer = "trailers3",
			Kind = Kind.Perishable
		},
		new Cargo
		{
			Key = "flowers",
			Trailer = "trailers",
			Kind = Kind.Perishable
		},
		new Cargo
		{
			Key = "seafood",
			Trailer = "trailers2",
			Kind = Kind.Perishable
		},
		new Cargo
		{
			Key = "fuel",
			Trailer = "tanker",
			Kind = Kind.Fragile
		},
		new Cargo
		{
			Key = "chemicals",
			Trailer = "tanker2",
			Kind = Kind.Fragile
		},
		new Cargo
		{
			Key = "logs",
			Trailer = "trailerlogs",
			Kind = Kind.Standard
		},
		new Cargo
		{
			Key = "cars",
			Trailer = "tr4",
			Kind = Kind.Fragile
		},
		new Cargo
		{
			Key = "film",
			Trailer = "tvtrailer",
			Kind = Kind.Fragile
		},
		new Cargo
		{
			Key = "contraband",
			Trailer = "docktrailer",
			Kind = Kind.Illegal
		},
		new Cargo
		{
			Key = "weapons",
			Trailer = "trailers4",
			Kind = Kind.Illegal
		},
		new Cargo
		{
			Key = "cigarettes",
			Trailer = "trailers",
			Kind = Kind.Illegal
		},
		new Cargo
		{
			Key = "bricks",
			Trailer = "trflat",
			Kind = Kind.Standard
		}
	};

	private int stage;

	private int blip;

	private Cargo cargo;

	private Vehicle trailer;

	private Vector3 dest;

	private float dist;

	public override string Id => "trucker";

	public override int BonusGoal => int.MaxValue;

	protected override string LevelWord => "job.deliveries";

	public override string[] OwnVehicles => Trucks.Take(3).ToArray();

	private string CargoName => Loc.T("job.cargo." + cargo.Key);

	protected override bool AllowOnFoot => true;

	public Trucker(SideJobs m)
		: base(m)
	{
	}

	public override bool Eligible(Vehicle v)
	{
		return SideJob.ModelIs(v, Trucks);
	}

	protected override void OnStart()
	{
		NewJob();
	}

	private void NewJob()
	{
		Ped character = Game.Player.Character;
		cargo = Cargos[Rnd.Next(Cargos.Length)];
		if (!TruckSpot(character.Position, 200f, 700f, out var pos, out var heading))
		{
			Stop(Loc.T("pw.noroad"), fail: true);
			return;
		}
		trailer = SpawnVehicle(cargo.Trailer, pos, heading) ?? SpawnVehicle("trailers", pos, heading);
		if (trailer == null)
		{
			Stop(Loc.T("pw.fail"), fail: true);
			return;
		}
		blip = Blip(trailer, 5, Loc.T("job.trucker.trailer"), route: true);
		stage = 0;
		base.EndsAt = 0f;
		Toast.Show(base.Title, CargoName, new Col(80, 160, 255), Loc.T("job.trucker.kind." + cargo.Kind.ToString().ToLowerInvariant()) ?? "");
	}

	protected override void OnTick(Ped p)
	{
		Vehicle vehicle = p.CurrentVehicle ?? p.LastVehicle;
		if (trailer == null || !trailer.Exists() || trailer.IsDead)
		{
			Stop(Loc.T("job.trucker.lost"), fail: true);
			return;
		}
		string text = ((cargo.Kind == Kind.Fragile) ? string.Format("   {0}: {1:0}%", Loc.T("job.trucker.condition"), Math.Max(0f, trailer.BodyHealth / 10f)) : "");
		base.Detail = CargoName + " (" + Loc.T("job.trucker.kind." + cargo.Kind.ToString().ToLowerInvariant()) + ")" + text;
		bool flag = false;
		if (vehicle != null && vehicle.Exists() && Function.Call<bool>(Hash.IS_VEHICLE_ATTACHED_TO_TRAILER, vehicle))
		{
			OutputArgument outputArgument = new OutputArgument();
			flag = Function.Call<bool>(Hash.GET_VEHICLE_TRAILER_VEHICLE, vehicle, outputArgument) && outputArgument.GetResult<int>() == trailer.Handle;
		}
		switch (stage)
		{
		case 0:
		{
			base.Objective = Loc.T("job.trucker.hitch");
			if (!flag)
			{
				break;
			}
			if (!TruckSpot(trailer.Position, 1500f, 4000f, out dest, out var _, hidden: false))
			{
				Stop(Loc.T("pw.noroad"), fail: true);
				break;
			}
			Unblip(blip);
			blip = Blip(dest, 5, Loc.T("job.trucker.dest"));
			dist = dest.DistanceTo(trailer.Position);
			base.EndsAt = GSSI.Ui.Ui.Time + ((cargo.Kind == Kind.Perishable) ? (30f + dist / 15f) : (60f + dist / 9f));
			if (cargo.Kind == Kind.Illegal && Rnd.Next(100) < 35)
			{
				Game.Player.WantedLevel = 2;
			}
			stage = 1;
			break;
		}
		case 1:
			base.Objective = (flag ? string.Format("{0}: {1:0.0} km", Loc.T("job.trucker.drive"), dest.DistanceTo(trailer.Position) / 1000f) : Loc.T("job.trucker.rehitch"));
			if (cargo.Kind == Kind.Fragile && trailer.BodyHealth < 300f)
			{
				Stop(Loc.T("job.trucker.broken"), fail: true);
				break;
			}
			SideJob.StopMarker(dest);
			if (flag && !(trailer.Position.DistanceTo2D(dest) > 25f) && SideJob.Stopped(vehicle))
			{
				float num = 300f + dist * 1.3f;
				if (cargo.Kind == Kind.Fragile)
				{
					num *= Math.Max(0.3f, trailer.BodyHealth / 1000f) * 1.2f;
				}
				if (cargo.Kind == Kind.Perishable)
				{
					num *= 1.15f + Math.Max(0f, base.EndsAt - GSSI.Ui.Ui.Time) / 300f;
				}
				if (cargo.Kind == Kind.Illegal)
				{
					num *= 2f;
				}
				Function.Call(Hash.DETACH_VEHICLE_FROM_TRAILER, vehicle);
				Pay((int)num);
				Toast.Show(base.Title, $"{CargoName}: +${(int)num:N0}", new Col(80, 200, 100), Loc.T("job.trucker.delivered"));
				Unblip(blip);
				Untrack(trailer);
				trailer.MarkAsNoLongerNeeded();
				trailer = null;
				base.Level++;
				Mgr.AddCount(this);
				NewJob();
			}
			break;
		}
	}
}
