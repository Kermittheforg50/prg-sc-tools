using System;
using System.Collections.Generic;

namespace ScTools.Core;

public sealed class TelemetryDemoGenerator
{
	public const double CycleSeconds = 48.0;

	private ulong seq;

	private long baseUec = 1245000L;

	private DateTime startedUtc = DateTime.UtcNow;

	public void Reset()
	{
		seq = 0uL;
		startedUtc = DateTime.UtcNow;
	}

	private static List<string> Hier(params string[] parts)
	{
		return new List<string>(parts);
	}

	public TelemetryFrame NextFrame(DateTime? nowUtc = null)
	{
		DateTime dateTime = nowUtc ?? DateTime.UtcNow;
		double totalSeconds = (dateTime - startedUtc).TotalSeconds;
		double num = totalSeconds % 48.0;
		seq++;
		long num2 = (long)(totalSeconds * 1850.0);
		long uecBalance = baseUec + num2;
		TelemetryFrame telemetryFrame;
		if (num < 18.0)
		{
			bool flag = num >= 5.0 && num < 7.0;
			bool flag2 = num >= 7.0 && num < 16.0;
			float value = ((num >= 12.0 && num < 15.0) ? 0.84f : 0.96f);
			float? quantumEtaSeconds = (flag2 ? new float?((float)Math.Max(0.0, (16.0 - num) * 4.666666666666667)) : null);
			telemetryFrame = new TelemetryFrame();
			telemetryFrame.Sequence = seq;
			telemetryFrame.ReceivedUtc = dateTime;
			telemetryFrame.GameState = ScGameState.InGame;
			telemetryFrame.GameMode = "SC_Default";
			telemetryFrame.Fps = 62.4f;
			telemetryFrame.Vehicle = new TelemetryVehicle
			{
				Name = "Vulture",
				ClassName = "DRAK_Vulture",
				Manufacturer = "Drake Interplanetary",
				Speed = (float)(flag2 ? 240000000.0 : (flag ? (420.0 + Math.Sin(totalSeconds * 2.0) * 35.0) : (165.0 + Math.Sin(totalSeconds * 2.5) * 22.0))),
				HydrogenFuel = (float)Math.Max(0.15, 0.86 - num / 18.0 * 0.04),
				QuantumFuel = 0.74f,
				Altitude = 1420f,
				Heading = (float)((142.0 + totalSeconds * 4.0) % 360.0),
				ShieldLevel = value,
				ShieldGeneratorsOn = true,
				Health = 0.99f,
				Gear = ScDeploymentState.Retracted,
				Vtol = ScDeploymentState.Retracted,
				Coupled = true,
				MasterMode = ((flag || flag2) ? ScMasterMode.Navigation : ScMasterMode.Scm),
				MasterModeSpooled = (flag || flag2),
				QuantumState = (flag2 ? ScQuantumState.Traveling : ((!flag) ? ScQuantumState.Off : ScQuantumState.Aligning)),
				QuantumDestination = ((flag || flag2) ? "Port Tressler" : ""),
				QuantumEtaSeconds = quantumEtaSeconds,
				LightsEnabled = (num < 5.0),
				CruiseControl = flag,
				BoostReserves = 0.84f,
				BoostEngaged = (num >= 2.0 && num < 4.0),
				HasRadarAltitude = (num < 5.0),
				RadarAltitude = ((num < 5.0) ? 420f : 0f),
				HasVerticalSpeed = (num < 5.0),
				VerticalSpeed = ((num < 5.0) ? (-8.5f) : 0f),
				HasAtmosphericDensity = true,
				AtmosphericDensity = ((num < 5.0) ? 0.65f : 0f),
				HasDoorState = true,
				DoorOpenState = ((num >= 16.5 && num < 18.0) ? ScDoorOpenState.Opened : ScDoorOpenState.Closed),
				DoorLockState = ScDoorLockState.Locked,
				ShieldFaces = ((num >= 12.0 && num < 15.0) ? new List<float> { 0.96f, 0.14f } : new List<float> { 0.96f, 0.96f }),
				Annunciators = ((num >= 13.0 && num < 15.0) ? new TelemetryVehicleAnnunciators
				{
					Cool = ScAnnunciatorState.MajorFlashing
				} : null),
				Power = new TelemetryVehiclePower
				{
					HasPower = true,
					Powerplants = true,
					Engines = true,
					Weapons = true,
					Coolers = true,
					LifeSupport = true,
					GravityGenerators = true,
					Sensors = true,
					ShieldGenerators = true,
					ShieldEmitters = true
				}
			};
			telemetryFrame.Actor = new TelemetryActor
			{
				Health = new TelemetryGauge
				{
					Current = 100f,
					Max = 100f,
					HasValue = true
				},
				Oxygen = new TelemetryGauge
				{
					Current = 100f,
					Max = 100f,
					HasValue = true
				},
				Hunger = new TelemetryGauge
				{
					Current = 78f,
					Max = 100f,
					HasValue = true
				},
				Thirst = new TelemetryGauge
				{
					Current = 72f,
					Max = 100f,
					HasValue = true
				},
				BodyTemp = new TelemetryGauge
				{
					Current = 37f,
					Max = 100f,
					HasValue = true
				},
				HasEnvironment = true,
				BreathableAtmosphere = true,
				Locomotion = ScLocomotion.Seated,
				OperatorMode = (flag2 ? 8 : ((num < 5.0) ? 11 : 2)),
				UecBalance = uecBalance,
				HasUecBalance = true,
				HasLocation = true,
				LocationName = ((num < 16.0) ? "Yela" : "Port Tressler"),
				LocationHierarchy = ((num < 16.0) ? Hier("Stanton", "Crusader", "Yela") : Hier("Stanton", "microTech", "Port Tressler"))
			};
			return telemetryFrame;
		}
		if (num < 21.0)
		{
			telemetryFrame = new TelemetryFrame();
			telemetryFrame.Sequence = seq;
			telemetryFrame.ReceivedUtc = dateTime;
			telemetryFrame.GameState = ScGameState.InGame;
			telemetryFrame.MenuOpen = true;
			telemetryFrame.GameMode = "SC_Default";
			telemetryFrame.Fps = 60f;
			telemetryFrame.Actor = new TelemetryActor
			{
				Health = new TelemetryGauge
				{
					Current = 100f,
					Max = 100f,
					HasValue = true
				},
				Oxygen = new TelemetryGauge
				{
					Current = 100f,
					Max = 100f,
					HasValue = true
				},
				Hunger = new TelemetryGauge
				{
					Current = 72f,
					Max = 100f,
					HasValue = true
				},
				Thirst = new TelemetryGauge
				{
					Current = 66f,
					Max = 100f,
					HasValue = true
				},
				HasEnvironment = true,
				BreathableAtmosphere = true,
				ExternalTemp = 21f,
				Locomotion = ScLocomotion.OnFoot,
				UecBalance = uecBalance,
				HasUecBalance = true,
				HasLocation = true,
				LocationName = "Port Tressler",
				LocationHierarchy = Hier("Stanton", "microTech", "Port Tressler"),
				ArmisticeZone = true
			};
			return telemetryFrame;
		}
		if (num < 30.0)
		{
			telemetryFrame = new TelemetryFrame();
			telemetryFrame.Sequence = seq;
			telemetryFrame.ReceivedUtc = dateTime;
			telemetryFrame.GameState = ScGameState.InGame;
			telemetryFrame.GameMode = "SC_Default";
			telemetryFrame.Fps = 58.1f;
			telemetryFrame.Actor = new TelemetryActor
			{
				Health = new TelemetryGauge
				{
					Current = 100f,
					Max = 100f,
					HasValue = true
				},
				Oxygen = new TelemetryGauge
				{
					Current = 99f,
					Max = 100f,
					HasValue = true
				},
				Hunger = new TelemetryGauge
				{
					Current = 68f,
					Max = 100f,
					HasValue = true
				},
				Thirst = new TelemetryGauge
				{
					Current = 61f,
					Max = 100f,
					HasValue = true
				},
				BodyTemp = new TelemetryGauge
				{
					Current = 37.1f,
					Max = 100f,
					HasValue = true
				},
				HasEnvironment = true,
				BreathableAtmosphere = true,
				ExternalTemp = 21.5f,
				Locomotion = ScLocomotion.OnFoot,
				UecBalance = uecBalance,
				HasUecBalance = true,
				HasLocation = true,
				LocationName = "Port Tressler",
				LocationHierarchy = Hier("Stanton", "microTech", "Port Tressler"),
				ArmisticeZone = true
			};
			return telemetryFrame;
		}
		bool flag3 = num < 33.5;
		bool flag4 = num >= 37.0;
		float num3 = (float)((num - 33.5) * 9.0);
		telemetryFrame = new TelemetryFrame();
		telemetryFrame.Sequence = seq;
		telemetryFrame.ReceivedUtc = dateTime;
		telemetryFrame.GameState = ScGameState.InGame;
		telemetryFrame.GameMode = "SC_Default";
		telemetryFrame.Fps = 64f;
		telemetryFrame.Actor = new TelemetryActor
		{
			Health = new TelemetryGauge
			{
				Current = 88f,
				Max = 100f,
				HasValue = true
			},
			Oxygen = new TelemetryGauge
			{
				Current = (flag3 ? 100f : (flag4 ? 98f : Math.Max(45f, 99f - num3))),
				Max = 100f,
				HasValue = true
			},
			Hunger = new TelemetryGauge
			{
				Current = 19f,
				Max = 100f,
				HasValue = true
			},
			Thirst = new TelemetryGauge
			{
				Current = 14f,
				Max = 100f,
				HasValue = true
			},
			BodyTemp = new TelemetryGauge
			{
				Current = (num >= 44.0 ? 39.6f : (num >= 40.0 ? 33.4f : 36.2f)),
				Max = 100f,
				HasValue = true
			},
			HasEnvironment = true,
			BreathableAtmosphere = false,
			DirectHelmetEquipped = ((flag3 || flag4) ? new bool?(true) : new bool?(false)),
			ExternalTemp = -64f,
			Locomotion = ScLocomotion.Eva,
			UecBalance = uecBalance,
			HasUecBalance = true,
			HasLocation = true,
			LocationName = "Daymar",
			LocationHierarchy = Hier("Stanton", "Crusader", "Daymar"),
			ArmisticeZone = false
		};
		return telemetryFrame;
	}
}
