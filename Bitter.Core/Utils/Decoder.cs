using System.IO;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Bitter.Test")]

namespace Bitter.Core.Utils;

public class BitStreamer
{
    private Memory<byte> _bytes;
    private FileStream _stream;
    public uint Pos;
    public ulong Res;

    internal Memory<byte> TestingBuffer => _bytes;

    public BitStreamer()
    {
        byte[] buf = new byte[1028];
        _bytes = buf;
        Pos = 0;
        Res = 0;
    }

    public BitStreamer(string path)
    {
        Open(path);
        byte[] buf = new byte[1028];
        _bytes = buf;
        Pos = 0;
        Res = 0;
    }

    public void Next()
    {
        if (_stream is not null)
        {
            _stream.ReadExactly(_bytes.Span);
            Pos = 0;
        }
    }

    public void NextPreserve()
    {
        if (_stream is null) return;

        int consumedBytes = (int)(Pos / 8);
        if (consumedBytes == 0) return;

        byte[] newBytes = new byte[consumedBytes];
        _stream.ReadExactly(newBytes);

        byte[] swap =
        [
            .. _bytes.Span[consumedBytes..],
            .. newBytes
        ];
        _bytes = swap;
        Pos %= 8;
    }

    public void Open(string path)
    {
        _stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
    }


    public void Close()
    {
        if (_stream is not null)
        {
            _stream.Close();
        }
    }

    // Reads n-th bit from slice and returns the resulting bit
    // Never fails and have defined behavior
    // Undefined behaviour will always return 0
    private int ReadBit(uint bitPos)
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
        long remaining = _bytes.Length * 8 - Pos;

        if (remaining == 0)
        {
            Next();
        }
        else if (n > remaining)
        {
            NextPreserve();
        }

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
