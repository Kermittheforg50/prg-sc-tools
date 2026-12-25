using System;

namespace ScTools.Core;

public static class TelemetryProtoDecoder
{
	public static TelemetryFrame DecodeResponse(ReadOnlySpan<byte> payload)
	{
		if (payload.Length == 0)
		{
			return null;
		}
		TelemetryFrame telemetryFrame = new TelemetryFrame
		{
			ReceivedUtc = DateTime.UtcNow
		};
		ProtoReader protoReader = new ProtoReader(payload);
		bool flag = false;
		int fieldNumber;
		int wireType;
		while (protoReader.TryReadTag(out fieldNumber, out wireType))
		{
			flag = true;
			switch (fieldNumber)
			{
			case 1:
			{
				if (wireType == 2 && protoReader.TryReadBytes(out var slice3))
				{
					DecodeHeader(slice3, telemetryFrame);
					continue;
				}
				break;
			}
			case 3:
			{
				if (wireType == 2 && protoReader.TryReadBytes(out var slice2))
				{
					telemetryFrame.Vehicle = DecodeVehicleFrame(slice2);
					continue;
				}
				break;
			}
			case 6:
			{
				if (wireType == 2 && protoReader.TryReadBytes(out var slice4))
				{
					telemetryFrame.Actor = DecodeActorFrame(slice4);
					continue;
				}
				break;
			}
			case 9:
			{
				if (wireType == 2 && protoReader.TryReadBytes(out var slice))
				{
					DecodeGameFrame(slice, telemetryFrame);
					continue;
				}
				break;
			}
			}
			if (!protoReader.SkipField(wireType))
			{
				if (!flag)
				{
					return null;
				}
				return telemetryFrame;
			}
		}
		if (!flag)
		{
			return null;
		}
		return telemetryFrame;
	}

	private static void DecodeHeader(ReadOnlySpan<byte> data, TelemetryFrame frame)
	{
		ProtoReader protoReader = new ProtoReader(data);
		int fieldNumber;
		int wireType;
		while (protoReader.TryReadTag(out fieldNumber, out wireType))
		{
			ulong value2;
			if (fieldNumber == 1 && wireType == 0 && protoReader.TryReadVarint(out var value))
			{
				frame.Sequence = value;
			}
			else if (fieldNumber == 2 && wireType == 0 && protoReader.TryReadVarint(out value2))
			{
				frame.GameTimeUnixMs = (long)value2;
			}
			else if (!protoReader.SkipField(wireType))
			{
				break;
			}
		}
	}

	private static void DecodeGameFrame(ReadOnlySpan<byte> data, TelemetryFrame frame)
	{
		ProtoReader protoReader = new ProtoReader(data);
		int fieldNumber;
		int wireType;
		while (protoReader.TryReadTag(out fieldNumber, out wireType))
		{
			ulong value2;
			string value3;
			ReadOnlySpan<byte> slice;
			if (fieldNumber == 1 && wireType == 0 && protoReader.TryReadVarint(out var value))
			{
				frame.GameState = (ScGameState)value;
			}
			else if (fieldNumber == 2 && wireType == 0 && protoReader.TryReadVarint(out value2))
			{
				frame.MenuOpen = value2 != 0;
			}
			else if (fieldNumber == 3 && wireType == 2 && protoReader.TryReadString(out value3))
			{
				frame.GameMode = value3;
			}
			else if (fieldNumber == 5 && wireType == 2 && protoReader.TryReadBytes(out slice))
			{
				ProtoReader protoReader2 = new ProtoReader(slice);
				int fieldNumber2;
				int wireType2;
				while (protoReader2.TryReadTag(out fieldNumber2, out wireType2))
				{
					if (fieldNumber2 == 1 && wireType2 == 5 && protoReader2.TryReadFloat(out var value4))
					{
						frame.Fps = value4;
					}
					else if (!protoReader2.SkipField(wireType2))
					{
						break;
					}
				}
			}
			else if (!protoReader.SkipField(wireType))
			{
				break;
			}
		}
	}

	private static TelemetryVehicle DecodeVehicleFrame(ReadOnlySpan<byte> data)
	{
		ProtoReader protoReader = new ProtoReader(data);
		int fieldNumber;
		int wireType;
		while (protoReader.TryReadTag(out fieldNumber, out wireType))
		{
			if (fieldNumber == 2 && wireType == 2 && protoReader.TryReadBytes(out var slice))
			{
				return DecodeVehicleState(slice);
			}
			if (!protoReader.SkipField(wireType))
			{
				break;
			}
		}
		return null;
	}

	private static TelemetryVehicle DecodeVehicleState(ReadOnlySpan<byte> data)
	{
		TelemetryVehicle telemetryVehicle = new TelemetryVehicle();
		ProtoReader protoReader = new ProtoReader(data);
		int fieldNumber;
		int wireType;
		while (protoReader.TryReadTag(out fieldNumber, out wireType))
		{
			switch (fieldNumber)
			{
			case 1:
			{
				if (wireType == 2 && protoReader.TryReadString(out var value5))
				{
					telemetryVehicle.Name = value5;
					continue;
				}
				break;
			}
			case 2:
			{
				if (wireType == 2 && protoReader.TryReadString(out var value2))
				{
					telemetryVehicle.ClassName = value2;
					continue;
				}
				break;
			}
			case 3:
			{
				if (wireType == 2 && protoReader.TryReadString(out var value6))
				{
					telemetryVehicle.Manufacturer = value6;
					continue;
				}
				break;
			}
			case 4:
			{
				if (wireType == 0 && protoReader.TryReadVarint(out var value))
				{
					telemetryVehicle.VehicleType = (int)value;
					continue;
				}
				break;
			}
			case 5:
			{
				if (wireType == 0 && protoReader.TryReadVarint(out var value4))
				{
					telemetryVehicle.LightsEnabled = value4 != 0;
					continue;
				}
				break;
			}
			case 6:
			{
				if (wireType == 2 && protoReader.TryReadBytes(out var slice2))
				{
					DecodeVehicleDoors(slice2, telemetryVehicle);
					continue;
				}
				break;
			}
			case 7:
			{
				if (wireType == 2 && protoReader.TryReadBytes(out var slice5))
				{
					DecodeVehicleAnnunciators(slice5, telemetryVehicle);
					continue;
				}
				break;
			}
			case 8:
			{
				if (wireType == 2 && protoReader.TryReadBytes(out var slice4))
				{
					DecodeVehicleFlight(slice4, telemetryVehicle);
					continue;
				}
				break;
			}
			case 9:
			{
				if (wireType == 2 && protoReader.TryReadBytes(out var slice7))
				{
					DecodeVehiclePower(slice7, telemetryVehicle);
					continue;
				}
				break;
			}
			case 10:
			{
				if (wireType == 2 && protoReader.TryReadBytes(out var slice6))
				{
					DecodeVehicleShields(slice6, telemetryVehicle);
					continue;
				}
				break;
			}
			case 11:
			{
				if (wireType == 5 && protoReader.TryReadFloat(out var value3))
				{
					telemetryVehicle.Health = value3;
					continue;
				}
				break;
			}
			case 12:
			{
				if (wireType == 2 && protoReader.TryReadBytes(out var slice3))
				{
					DecodeMasterMode(slice3, telemetryVehicle);
					continue;
				}
				break;
			}
			case 13:
			{
				if (wireType == 2 && protoReader.TryReadBytes(out var slice))
				{
					DecodeQuantumTravel(slice, telemetryVehicle);
					continue;
				}
				break;
			}
			}
			if (!protoReader.SkipField(wireType))
			{
				return telemetryVehicle;
			}
		}
		return telemetryVehicle;
	}

	private static void DecodeVehicleFlight(ReadOnlySpan<byte> data, TelemetryVehicle v)
	{
		ProtoReader protoReader = new ProtoReader(data);
		int fieldNumber;
		int wireType;
		while (protoReader.TryReadTag(out fieldNumber, out wireType))
		{
			ReadOnlySpan<byte> slice2;
			ReadOnlySpan<byte> slice5;
			if (fieldNumber == 1 && wireType == 2 && protoReader.TryReadBytes(out var slice))
			{
				ProtoReader protoReader2 = new ProtoReader(slice);
				int fieldNumber2;
				int wireType2;
				while (protoReader2.TryReadTag(out fieldNumber2, out wireType2))
				{
					ulong value2;
					ulong value3;
					if (fieldNumber2 == 1 && wireType2 == 0 && protoReader2.TryReadVarint(out var value))
					{
						v.IsLanded = value != 0;
					}
					else if (fieldNumber2 == 2 && wireType2 == 0 && protoReader2.TryReadVarint(out value2))
					{
						v.Gear = (ScDeploymentState)value2;
					}
					else if (fieldNumber2 == 3 && wireType2 == 0 && protoReader2.TryReadVarint(out value3))
					{
						v.Vtol = (ScDeploymentState)value3;
					}
					else if (!protoReader2.SkipField(wireType2))
					{
						break;
					}
				}
			}
			else if (fieldNumber == 2 && wireType == 2 && protoReader.TryReadBytes(out slice2))
			{
				ProtoReader protoReader3 = new ProtoReader(slice2);
				int fieldNumber3;
				int wireType3;
				while (protoReader3.TryReadTag(out fieldNumber3, out wireType3))
				{
					ReadOnlySpan<byte> slice4;
					if (fieldNumber3 == 1 && wireType3 == 2 && protoReader3.TryReadBytes(out var slice3))
					{
						v.Coupled = DecodeAvailabilityActive(slice3);
					}
					else if (fieldNumber3 == 5 && wireType3 == 2 && protoReader3.TryReadBytes(out slice4))
					{
						v.CruiseControl = DecodeAvailabilityActive(slice4);
					}
					else if (!protoReader3.SkipField(wireType3))
					{
						break;
					}
				}
			}
			else if (fieldNumber == 3 && wireType == 2 && protoReader.TryReadBytes(out slice5))
			{
				ProtoReader protoReader4 = new ProtoReader(slice5);
				int fieldNumber4;
				int wireType4;
				while (protoReader4.TryReadTag(out fieldNumber4, out wireType4))
				{
					float value5;
					float value6;
					ReadOnlySpan<byte> slice6;
					float value11;
					float value12;
					float value13;
					float value14;
					float value15;
					if (fieldNumber4 == 1 && wireType4 == 5 && protoReader4.TryReadFloat(out var value4))
					{
						v.Speed = value4;
					}
					else if (fieldNumber4 == 2 && wireType4 == 5 && protoReader4.TryReadFloat(out value5))
					{
						v.HydrogenFuel = value5;
					}
					else if (fieldNumber4 == 3 && wireType4 == 5 && protoReader4.TryReadFloat(out value6))
					{
						v.QuantumFuel = value6;
					}
					else if (fieldNumber4 == 5 && wireType4 == 2 && protoReader4.TryReadBytes(out slice6))
					{
						ProtoReader protoReader5 = new ProtoReader(slice6);
						int fieldNumber5;
						int wireType5;
						while (protoReader5.TryReadTag(out fieldNumber5, out wireType5))
						{
							float value8;
							float value9;
							ulong value10;
							if (fieldNumber5 == 1 && wireType5 == 0 && protoReader5.TryReadVarint(out var value7))
							{
								v.BoostEngaged = value7 != 0;
							}
							else if (fieldNumber5 == 2 && wireType5 == 5 && protoReader5.TryReadFloat(out value8))
							{
								v.BoostOutput = value8;
							}
							else if (fieldNumber5 == 3 && wireType5 == 5 && protoReader5.TryReadFloat(out value9))
							{
								v.BoostReserves = value9;
							}
							else if (fieldNumber5 == 4 && wireType5 == 0 && protoReader5.TryReadVarint(out value10))
							{
								v.BoostCritical = value10 != 0;
							}
							else if (!protoReader5.SkipField(wireType5))
							{
								break;
							}
						}
					}
					else if (fieldNumber4 == 6 && wireType4 == 5 && protoReader4.TryReadFloat(out value11))
					{
						v.Altitude = value11;
					}
					else if (fieldNumber4 == 7 && wireType4 == 5 && protoReader4.TryReadFloat(out value12))
					{
						v.RadarAltitude = value12;
						v.HasRadarAltitude = true;
					}
					else if (fieldNumber4 == 8 && wireType4 == 5 && protoReader4.TryReadFloat(out value13))
					{
						v.VerticalSpeed = value13;
						v.HasVerticalSpeed = true;
					}
					else if (fieldNumber4 == 9 && wireType4 == 5 && protoReader4.TryReadFloat(out value14))
					{
						v.AtmosphericDensity = value14;
						v.HasAtmosphericDensity = true;
					}
					else if (fieldNumber4 == 10 && wireType4 == 5 && protoReader4.TryReadFloat(out value15))
					{
						v.Heading = value15;
					}
					else if (!protoReader4.SkipField(wireType4))
					{
						break;
					}
				}
			}
			else if (!protoReader.SkipField(wireType))
			{
				break;
			}
		}
	}

	private static bool DecodeAvailabilityActive(ReadOnlySpan<byte> data)
	{
		bool result = false;
		ProtoReader protoReader = new ProtoReader(data);
		int fieldNumber;
		int wireType;
		while (protoReader.TryReadTag(out fieldNumber, out wireType))
		{
			if (fieldNumber == 2 && wireType == 0 && protoReader.TryReadVarint(out var value))
			{
				result = value != 0;
			}
			else if (!protoReader.SkipField(wireType))
			{
				break;
			}
		}
		return result;
	}

	private static void DecodeVehicleDoors(ReadOnlySpan<byte> data, TelemetryVehicle v)
	{
		v.HasDoorState = true;
		ProtoReader protoReader = new ProtoReader(data);
		int fieldNumber;
		int wireType;
		while (protoReader.TryReadTag(out fieldNumber, out wireType))
		{
			ulong value2;
			if (fieldNumber == 1 && wireType == 0 && protoReader.TryReadVarint(out var value))
			{
				v.DoorOpenState = (ScDoorOpenState)value;
			}
			else if (fieldNumber == 2 && wireType == 0 && protoReader.TryReadVarint(out value2))
			{
				v.DoorLockState = (ScDoorLockState)value2;
			}
			else if (!protoReader.SkipField(wireType))
			{
				break;
			}
		}
	}

	private static void DecodeVehicleAnnunciators(ReadOnlySpan<byte> data, TelemetryVehicle v)
	{
		TelemetryVehicleAnnunciators telemetryVehicleAnnunciators = v.Annunciators ?? new TelemetryVehicleAnnunciators();
		ProtoReader protoReader = new ProtoReader(data);
		int fieldNumber;
		int wireType;
		while (protoReader.TryReadTag(out fieldNumber, out wireType))
		{
			if (wireType == 0 && protoReader.TryReadVarint(out var value))
			{
				ScAnnunciatorState scAnnunciatorState = (ScAnnunciatorState)value;
				switch (fieldNumber)
				{
				case 1:
					telemetryVehicleAnnunciators.Pwr = scAnnunciatorState;
					break;
				case 2:
					telemetryVehicleAnnunciators.Wpn = scAnnunciatorState;
					break;
				case 3:
					telemetryVehicleAnnunciators.Thr = scAnnunciatorState;
					break;
				case 4:
					telemetryVehicleAnnunciators.Shld = scAnnunciatorState;
					break;
				case 5:
					telemetryVehicleAnnunciators.Cool = scAnnunciatorState;
					break;
				case 6:
					telemetryVehicleAnnunciators.Qdrv = scAnnunciatorState;
					break;
				case 7:
					telemetryVehicleAnnunciators.Radr = scAnnunciatorState;
					break;
				case 8:
					telemetryVehicleAnnunciators.Prox = scAnnunciatorState;
					break;
				case 9:
					telemetryVehicleAnnunciators.Hit = scAnnunciatorState;
					break;
				case 10:
					telemetryVehicleAnnunciators.Misl = scAnnunciatorState;
					break;
				}
			}
			else if (!protoReader.SkipField(wireType))
			{
				break;
			}
		}
		v.Annunciators = telemetryVehicleAnnunciators;
	}

	private static void DecodeVehiclePower(ReadOnlySpan<byte> data, TelemetryVehicle v)
	{
		TelemetryVehiclePower telemetryVehiclePower = new TelemetryVehiclePower
		{
			HasPower = true
		};
		ProtoReader protoReader = new ProtoReader(data);
		int fieldNumber;
		int wireType;
		while (protoReader.TryReadTag(out fieldNumber, out wireType))
		{
			if (wireType == 0 && protoReader.TryReadVarint(out var value))
			{
				bool flag = value != 0;
				switch (fieldNumber)
				{
				case 1:
					telemetryVehiclePower.Powerplants = flag;
					break;
				case 2:
					telemetryVehiclePower.Engines = flag;
					break;
				case 3:
					telemetryVehiclePower.Weapons = flag;
					break;
				case 4:
					telemetryVehiclePower.Coolers = flag;
					break;
				case 5:
					telemetryVehiclePower.LifeSupport = flag;
					break;
				case 6:
					telemetryVehiclePower.GravityGenerators = flag;
					break;
				case 7:
					telemetryVehiclePower.Sensors = flag;
					break;
				case 8:
					telemetryVehiclePower.ShieldGenerators = flag;
					break;
				case 9:
					telemetryVehiclePower.ShieldEmitters = flag;
					break;
				}
			}
			else if (!protoReader.SkipField(wireType))
			{
				break;
			}
		}
		v.Power = telemetryVehiclePower;
		v.ShieldGeneratorsOn = telemetryVehiclePower.ShieldGenerators;
	}

	private static void DecodeVehicleShields(ReadOnlySpan<byte> data, TelemetryVehicle v)
	{
		ProtoReader protoReader = new ProtoReader(data);
		int fieldNumber;
		int wireType;
		while (protoReader.TryReadTag(out fieldNumber, out wireType))
		{
			ReadOnlySpan<byte> slice;
			float value3;
			if (fieldNumber == 1 && wireType == 5 && protoReader.TryReadFloat(out var value))
			{
				v.ShieldLevel = value;
			}
			else if (fieldNumber == 2 && wireType == 2 && protoReader.TryReadBytes(out slice))
			{
				ProtoReader protoReader2 = new ProtoReader(slice);
				float value2;
				while (protoReader2.HasMore && protoReader2.TryReadFloat(out value2))
				{
					v.ShieldFaces.Add(value2);
				}
			}
			else if (fieldNumber == 2 && wireType == 5 && protoReader.TryReadFloat(out value3))
			{
				v.ShieldFaces.Add(value3);
			}
			else if (!protoReader.SkipField(wireType))
			{
				break;
			}
		}
	}

	private static void DecodeMasterMode(ReadOnlySpan<byte> data, TelemetryVehicle v)
	{
		ProtoReader protoReader = new ProtoReader(data);
		int fieldNumber;
		int wireType;
		while (protoReader.TryReadTag(out fieldNumber, out wireType))
		{
			ulong value2;
			if (fieldNumber == 1 && wireType == 0 && protoReader.TryReadVarint(out var value))
			{
				v.MasterMode = (ScMasterMode)value;
			}
			else if (fieldNumber == 2 && wireType == 0 && protoReader.TryReadVarint(out value2))
			{
				v.MasterModeSpooled = value2 != 0;
			}
			else if (!protoReader.SkipField(wireType))
			{
				break;
			}
		}
	}

	private static void DecodeQuantumTravel(ReadOnlySpan<byte> data, TelemetryVehicle v)
	{
		ProtoReader protoReader = new ProtoReader(data);
		int fieldNumber;
		int wireType;
		while (protoReader.TryReadTag(out fieldNumber, out wireType))
		{
			float value2;
			ReadOnlySpan<byte> slice;
			float value3;
			if (fieldNumber == 1 && wireType == 0 && protoReader.TryReadVarint(out var value))
			{
				v.QuantumState = (ScQuantumState)value;
			}
			else if (fieldNumber == 2 && wireType == 5 && protoReader.TryReadFloat(out value2))
			{
				v.QuantumSpoolRatio = value2;
			}
			else if (fieldNumber == 4 && wireType == 2 && protoReader.TryReadBytes(out slice))
			{
				v.QuantumDestination = DecodeLocationName(slice);
			}
			else if (fieldNumber == 5 && wireType == 5 && protoReader.TryReadFloat(out value3))
			{
				v.QuantumEtaSeconds = value3;
			}
			else if (!protoReader.SkipField(wireType))
			{
				break;
			}
		}
	}

	private static void DecodeLocationNameParts(ReadOnlySpan<byte> data, out string id, out string display)
	{
		id = "";
		display = "";
		ProtoReader protoReader = new ProtoReader(data);
		int fieldNumber;
		int wireType;
		while (protoReader.TryReadTag(out fieldNumber, out wireType))
		{
			string value2;
			if (fieldNumber == 1 && wireType == 2 && protoReader.TryReadString(out var value))
			{
				id = value;
			}
			else if (fieldNumber == 2 && wireType == 2 && protoReader.TryReadString(out value2))
			{
				display = value2;
			}
			else if (!protoReader.SkipField(wireType))
			{
				break;
			}
		}
	}

	private static string DecodeLocationName(ReadOnlySpan<byte> data)
	{
		string result = "";
		string text = "";
		ProtoReader protoReader = new ProtoReader(data);
		int fieldNumber;
		int wireType;
		while (protoReader.TryReadTag(out fieldNumber, out wireType))
		{
			string value2;
			if (fieldNumber == 1 && wireType == 2 && protoReader.TryReadString(out var value))
			{
				result = value;
			}
			else if (fieldNumber == 2 && wireType == 2 && protoReader.TryReadString(out value2))
			{
				text = value2;
			}
			else if (!protoReader.SkipField(wireType))
			{
				break;
			}
		}
		if (string.IsNullOrWhiteSpace(text))
		{
			return result;
		}
		return text;
	}

	private static TelemetryActor DecodeActorFrame(ReadOnlySpan<byte> data)
	{
		TelemetryActor telemetryActor = new TelemetryActor();
		ProtoReader protoReader = new ProtoReader(data);
		int fieldNumber;
		int wireType;
		while (protoReader.TryReadTag(out fieldNumber, out wireType))
		{
			switch (fieldNumber)
			{
			case 1:
			{
				if (wireType == 2 && protoReader.TryReadBytes(out var slice3))
				{
					DecodeActorVitals(slice3, telemetryActor);
					continue;
				}
				break;
			}
			case 2:
			{
				if (wireType == 2 && protoReader.TryReadBytes(out var slice2))
				{
					DecodeActorState(slice2, telemetryActor);
					continue;
				}
				break;
			}
			case 3:
			{
				if (wireType == 2 && protoReader.TryReadBytes(out var slice))
				{
					DecodeActorEnvironment(slice, telemetryActor);
					continue;
				}
				break;
			}
			}
			if (!protoReader.SkipField(wireType))
			{
				return telemetryActor;
			}
		}
		return telemetryActor;
	}

	private static TelemetryGauge DecodeGauge(ReadOnlySpan<byte> data)
	{
		TelemetryGauge telemetryGauge = default(TelemetryGauge);
		telemetryGauge.HasValue = true;
		TelemetryGauge result = telemetryGauge;
		ProtoReader protoReader = new ProtoReader(data);
		int fieldNumber;
		int wireType;
		while (protoReader.TryReadTag(out fieldNumber, out wireType))
		{
			float value2;
			if (fieldNumber == 1 && wireType == 5 && protoReader.TryReadFloat(out var value))
			{
				result.Current = value;
			}
			else if (fieldNumber == 2 && wireType == 5 && protoReader.TryReadFloat(out value2))
			{
				result.Max = value2;
			}
			else if (!protoReader.SkipField(wireType))
			{
				break;
			}
		}
		return result;
	}

	private static void DecodeActorVitals(ReadOnlySpan<byte> data, TelemetryActor a)
	{
		ProtoReader protoReader = new ProtoReader(data);
		int fieldNumber;
		int wireType;
		while (protoReader.TryReadTag(out fieldNumber, out wireType))
		{
			switch (fieldNumber)
			{
			case 1:
			{
				if (wireType == 2 && protoReader.TryReadBytes(out var slice3))
				{
					a.Health = DecodeGauge(slice3);
					continue;
				}
				break;
			}
			case 2:
			{
				if (wireType == 2 && protoReader.TryReadBytes(out var slice))
				{
					a.Oxygen = DecodeGauge(slice);
					continue;
				}
				break;
			}
			case 3:
			{
				if (wireType == 2 && protoReader.TryReadBytes(out var slice4))
				{
					a.Hunger = DecodeGauge(slice4);
					continue;
				}
				break;
			}
			case 4:
			{
				if (wireType == 2 && protoReader.TryReadBytes(out var slice5))
				{
					a.Thirst = DecodeGauge(slice5);
					continue;
				}
				break;
			}
			case 5:
			{
				if (wireType == 2 && protoReader.TryReadBytes(out var slice2))
				{
					a.BodyTemp = DecodeGauge(slice2);
					continue;
				}
				break;
			}
			case 7:
			{
				if (wireType == 5 && protoReader.TryReadFloat(out var value3))
				{
					a.HeartRate = value3;
					continue;
				}
				break;
			}
			case 8:
			{
				if (wireType == 5 && protoReader.TryReadFloat(out var value2))
				{
					a.Gravity = value2;
					continue;
				}
				break;
			}
			case 9:
			{
				if (wireType == 5 && protoReader.TryReadFloat(out var value))
				{
					a.Pressure = value;
					continue;
				}
				break;
			}
			}
			if (!protoReader.SkipField(wireType))
			{
				break;
			}
		}
	}

	private static void DecodeActorState(ReadOnlySpan<byte> data, TelemetryActor a)
	{
		ProtoReader protoReader = new ProtoReader(data);
		int fieldNumber;
		int wireType;
		while (protoReader.TryReadTag(out fieldNumber, out wireType))
		{
			switch (fieldNumber)
			{
			case 1:
			{
				if (wireType == 0 && protoReader.TryReadVarint(out var value5))
				{
					a.Locomotion = (ScLocomotion)value5;
					continue;
				}
				break;
			}
			case 2:
			{
				if (wireType == 0 && protoReader.TryReadVarint(out var value2))
				{
					a.CrewRole = (int)value2;
					continue;
				}
				break;
			}
			case 3:
			{
				if (wireType == 2 && protoReader.TryReadString(out var value6))
				{
					a.SeatName = value6;
					continue;
				}
				break;
			}
			case 4:
			{
				if (wireType == 0 && protoReader.TryReadVarint(out var value7))
				{
					a.UecBalance = (long)value7;
					a.HasUecBalance = true;
					continue;
				}
				break;
			}
			case 5:
			{
				if (wireType == 0 && protoReader.TryReadVarint(out var value3))
				{
					a.OperatorMode = (int)value3;
					continue;
				}
				break;
			}
			case 6:
			{
				if (wireType == 2 && protoReader.TryReadBytes(out var slice))
				{
					DecodeActorLocation(slice, a);
					continue;
				}
				break;
			}
			case 8:
			{
				if (wireType == 0 && protoReader.TryReadVarint(out var value4))
				{
					a.CrimeStat = (uint)value4;
					continue;
				}
				break;
			}
			case 9:
			{
				if (wireType == 2 && protoReader.TryReadString(out var value))
				{
					a.PlayerName = value;
					continue;
				}
				break;
			}
			}
			if (!protoReader.SkipField(wireType))
			{
				break;
			}
		}
	}

	private static void DecodeActorLocation(ReadOnlySpan<byte> data, TelemetryActor a)
	{
		string text = "";
		a.HasLocation = true;
		a.LocationHierarchy.Clear();
		a.LocationIds.Clear();
		ProtoReader protoReader = new ProtoReader(data);
		int fieldNumber;
		int wireType;
		while (protoReader.TryReadTag(out fieldNumber, out wireType))
		{
			ulong value;
			if (fieldNumber == 1 && wireType == 2 && protoReader.TryReadBytes(out var slice))
			{
				DecodeLocationNameParts(slice, out var id, out var display);
				string text2 = ((!string.IsNullOrWhiteSpace(display)) ? display : id);
				if (text2 != "")
				{
					text = text2;
					a.LocationHierarchy.Add(text2);
					a.LocationIds.Add(id);
				}
			}
			else if (fieldNumber == 3 && wireType == 0 && protoReader.TryReadVarint(out value))
			{
				a.ArmisticeZone = value != 0;
			}
			else if (!protoReader.SkipField(wireType))
			{
				break;
			}
		}
		if (text != "")
		{
			a.LocationName = text;
		}
	}

	private static void DecodeActorEnvironment(ReadOnlySpan<byte> data, TelemetryActor a)
	{
		a.HasEnvironment = true;
		a.BreathableAtmosphere = false;
		ProtoReader protoReader = new ProtoReader(data);
		int fieldNumber;
		int wireType;
		while (protoReader.TryReadTag(out fieldNumber, out wireType))
		{
			float value2;
			ulong value3;
			if (fieldNumber == 1 && wireType == 5 && protoReader.TryReadFloat(out var value))
			{
				a.ExternalTemp = value;
			}
			else if (fieldNumber == 2 && wireType == 5 && protoReader.TryReadFloat(out value2))
			{
				a.AmbientRadiation = value2;
			}
			else if (fieldNumber == 3 && wireType == 0 && protoReader.TryReadVarint(out value3))
			{
				a.BreathableAtmosphere = value3 != 0;
			}
			else if (!protoReader.SkipField(wireType))
			{
				break;
			}
		}
	}
}
