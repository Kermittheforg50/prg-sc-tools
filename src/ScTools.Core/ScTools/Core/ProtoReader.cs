using System;
using System.Buffers.Binary;
using System.Text;

namespace ScTools.Core;

internal ref struct ProtoReader
{
	private readonly ReadOnlySpan<byte> buf;

	private int pos;

	public bool HasMore => pos < buf.Length;

	public ProtoReader(ReadOnlySpan<byte> data)
	{
		buf = data;
		pos = 0;
	}

	public bool TryReadTag(out int fieldNumber, out int wireType)
	{
		fieldNumber = 0;
		wireType = 0;
		if (!TryReadVarint(out var value) || value == 0L)
		{
			return false;
		}
		fieldNumber = (int)(value >> 3);
		wireType = (int)(value & 7);
		return fieldNumber > 0;
	}

	public bool TryReadVarint(out ulong value)
	{
		value = 0uL;
		int num = 0;
		while (pos < buf.Length && num < 64)
		{
			byte b = buf[pos++];
			value |= (ulong)((long)(b & 0x7F) << num);
			if ((b & 0x80) == 0)
			{
				return true;
			}
			num += 7;
		}
		return false;
	}

	public bool TryReadFixed32(out uint value)
	{
		value = 0u;
		if (pos + 4 > buf.Length)
		{
			pos = buf.Length;
			return false;
		}
		value = BinaryPrimitives.ReadUInt32LittleEndian(buf.Slice(pos, 4));
		pos += 4;
		return true;
	}

	public bool TryReadFloat(out float value)
	{
		value = 0f;
		if (!TryReadFixed32(out var value2))
		{
			return false;
		}
		value = BitConverter.Int32BitsToSingle((int)value2);
		return true;
	}

	public bool TryReadFixed64(out ulong value)
	{
		value = 0uL;
		if (pos + 8 > buf.Length)
		{
			pos = buf.Length;
			return false;
		}
		value = BinaryPrimitives.ReadUInt64LittleEndian(buf.Slice(pos, 8));
		pos += 8;
		return true;
	}

	public bool TryReadDouble(out double value)
	{
		value = 0.0;
		if (!TryReadFixed64(out var value2))
		{
			return false;
		}
		value = BitConverter.Int64BitsToDouble((long)value2);
		return true;
	}

	public bool TryReadBytes(out ReadOnlySpan<byte> slice)
	{
		slice = default(ReadOnlySpan<byte>);
		if (!TryReadVarint(out var value))
		{
			return false;
		}
		if (value > (ulong)(buf.Length - pos))
		{
			pos = buf.Length;
			return false;
		}
		int num = (int)value;
		slice = buf.Slice(pos, num);
		pos += num;
		return true;
	}

	public bool TryReadString(out string value)
	{
		value = "";
		if (!TryReadBytes(out var slice))
		{
			return false;
		}
		value = Encoding.UTF8.GetString(slice);
		return true;
	}

	public bool SkipField(int wireType)
	{
		ulong value2;
		switch (wireType)
		{
		case 0:
			return TryReadVarint(out value2);
		case 1:
			return TryReadFixed64(out value2);
		case 2:
		{
			ReadOnlySpan<byte> slice;
			return TryReadBytes(out slice);
		}
		case 5:
		{
			uint value;
			return TryReadFixed32(out value);
		}
		default:
			pos = buf.Length;
			return false;
		}
	}
}
