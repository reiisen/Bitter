namespace Bitter.Core.Utils;

public class BitReader
{
    private readonly ReadOnlyMemory<Byte> _bytes;
    public uint Pos;
    public ulong Res;

    public BitReader(ReadOnlyMemory<Byte> bytes)
    {
        _bytes = bytes;
        Pos = 0;
        Res = 0;
    }

    // Reads bit from slice and returns the resulting bit
    // Never fails and have defined behavior
    // Undefined behaviour will always return 0
    public int ReadBit(uint bitPos)
    {
        if (bitPos < _bytes.Length * 8)
        {
            int i = (int)bitPos / 8;
            byte shift = (byte)(7 - (bitPos % 8));
            int result = _bytes.Span[i] >> shift;
            return result & 1;
        }
        return 0;
    }

    // Reads n bits and store the resulting bits as uint
    public void ReadBits(uint n)
    {
        ulong value = 0;
        for (uint i = 0; i < n; i++)
        {
            ulong bit = (ulong)ReadBit(Pos + i);
            value <<= 1;
            value |= bit;
        }
        Pos += n;
        Res = value;
    }
}
