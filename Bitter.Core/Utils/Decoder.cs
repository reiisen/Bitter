using System.IO;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Bitter.Test")]

namespace Bitter.Core.Utils;

public class BitStreamer
{
    private Memory<byte> _bytes;
    private FileStream _stream;
    public string Path => _stream.Name;
    public uint Position;
    public long Result;

    internal Memory<byte> TestingBuffer => _bytes;
    

    public BitStreamer()
    {
        byte[] buf = new byte[1028];
        _bytes = buf;
        Position = 0;
        Result = 0;
    }

    public BitStreamer(string path)
    {
        Open(path);
        byte[] buf = new byte[1028];
        _bytes = buf;
        Position = 0;
        Result = 0;
    }

    public BitStreamer Next()
    {
        if (_stream is null) return this

        _bytes.Span.Clear();
        _stream.ReadAtLeast(_bytes.Span, _bytes.Length, false);
        Position = 0;

        return this;
    }

    public BitStreamer NextPreserve()
    {
        if (_stream is null) return this;

        int consumedBytes = (int)(Position / 8);

        byte[] newBytes = new byte[consumedBytes];
        _stream.ReadAtLeast(_bytes.Span, _bytes.Length, false);

        byte[] swap =
        [
            .. _bytes.Span[consumedBytes..],
            .. newBytes
        ];
        _bytes = swap;
        Position %= 8;
        return this;
    }

    public BitStreamer SetPosition(uint position)
    {
        Position = position;
        return this;
    }

    public BitStreamer Open(string path)
    {
        _stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return this;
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
    private int ReadBit(uint bitPosition)
    {
        if (bitPosition < _bytes.Length * 8)
        {
            int i = (int)bitPosition / 8;
            byte shift = (byte)(7 - (bitPosition % 8));
            int result = _bytes.Span[i] >> shift;
            return result & 1;
        }
        return 0;
    }

    // Reads n bits and store the resulting bits as uint
    public BitStreamer ReadBits(uint n)
    {
        long remaining = _bytes.Length * 8 - Position;

        if (remaining == 0)
        {
            Next();
        }
        else if (n > remaining)
        {
            NextPreserve();
        }

        long value = 0;
        for (uint i = 0; i < n; i++)
        {
            long bit = (long)ReadBit(Position + i);
            value <<= 1;
            value |= bit;
        }
        Position += n;
        Result = value;
        return this;
    }
}
