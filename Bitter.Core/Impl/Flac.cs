using System.Buffers.Binary;
using System.Text;
using System.Runtime.CompilerServices;
using Bitter.Core.Utils;

[assembly: InternalsVisibleTo("Bitter.Test")]

namespace Bitter.Core.Impl;

public enum MetadataBlockType
{
    StreamInfo = 0,
    Padding = 1,
    Application = 2,
    SeekTable = 3,
    VorbisComment = 4,
    Cuesheet = 5,
    Picture = 6,
    Forbidden = 127,
    // other u7 values are marked as "reserved"
    // assign 255 insteaed
    Reserved = 255,
}

public enum MetadataBlockFlag : byte
{
    Follow,
    Last,
}

public enum BlockingType
{
    Fixed,
    Variable,
}

public struct StreamInfo
{
    public int MinBlockSize;
    public int MaxBlockSize;
    public int MinFrameSize;
    public int MaxFrameSize;
    public int SampleRate;
    public int ChannelCount;
    public int BitDepth;
    public long TotalSamples;
    public byte[] Checksum;
}

public class FlacDecoder
{
    private BitStreamer _stream;
    private byte[] _buffer;
    public string Path => _stream.Path;

    internal BitStreamer GetStream() => _stream;
    internal BitStreamer ReadBits(uint n) => _stream.ReadBits(n); 
    internal BitStreamer Next() => _stream.Next(); 
    internal BitStreamer NextPreserve() => _stream.NextPreserve(); 
    internal BitStreamer Forward(uint n) => _stream.Forward(n); 

    // size in bytes
    const int StreamInfoSize = 34 * 8;

    public FlacDecoder(string path) 
    {
        _stream = new BitStreamer(path);      
        _buffer = new byte[1024];  
        _stream.Next();
    }

    // check if the fLaC
    internal bool CheckSign() 
    {
        ReadOnlySpan<byte> flacSign = Encoding.UTF8.GetBytes("fLaC");
        _stream.ReadBits(4 * 8);

        long raw = BinaryPrimitives.ReadInt32BigEndian(flacSign);

        if (_stream.Result == raw)  
        {
            return true;
        }

        return false;
    }


    internal MetadataBlockType GetMetadataBlockType()
    {
        _stream.ReadBits(3 * 8);

        if ((_stream.Result >= 0 && _stream.Result <= 6) || _stream.Result == 127)
        {
            return (MetadataBlockType)_stream.Result;
        }
        
        return (MetadataBlockType)255;
    }

    internal MetadataBlockFlag GetMetadataBlockFlag()
    {
        _stream.ReadBits(1);
        
        if (_stream.Result == 0)
        {
            return MetadataBlockFlag.Follow;
        }
        
        return MetadataBlockFlag.Last;
    }

    internal int GetMetadataBlockSize()
    {
        return (int)_stream.ReadBits(7).Result; 
    }

    internal StreamInfo ParseStreamInfo()
    {
        // assumes position is at the start of the first metadata block's data section
        StreamInfo info = default; 

        uint posBefore = _stream.Position;

        info.MinBlockSize = (int)_stream.ReadValue64(16);
        info.MaxBlockSize = (int)_stream.ReadValue64(16);
        info.MinFrameSize = (int)_stream.ReadValue64(24);
        info.MaxFrameSize = (int)_stream.ReadValue64(24);
        info.SampleRate = (int)_stream.ReadValue64(20);
        info.ChannelCount = (int)_stream.ReadValue64(3);
        info.BitDepth = (int)_stream.ReadValue64(5);
        info.TotalSamples = _stream.ReadValue64(36);

        Int128 checksum = _stream.ReadValueExactly128();

        byte[] bytes = BitConverter.GetBytes(checksum);
        if (BitConverter.IsLittleEndian)
            Array.Reverse(bytes);
        byte[] resultBytes = bytes;

        if (resultBytes.Length != 16)
        {
            throw new Exception("Error parsing song checksum");
        }

        info.Checksum = resultBytes;

        if (_stream.Position - posBefore != StreamInfoSize) 
        {
            throw new Exception("Malformed STREAMINFO");
        }

        return info;
    }

    // Positions the reader exactly at the
    // first bit of data block
    internal void SkipMetadata()
    {
        MetadataBlockFlag flag = MetadataBlockFlag.Follow;
        uint size = 0;

        _stream.Forward(4 * 8);

        while (flag == MetadataBlockFlag.Follow)
        {
            flag = (MetadataBlockFlag)_stream.ReadValueBit(); 

            _stream.ReadBits(7);
            size = (uint)_stream.ReadValue64(3 * 8); 

            _stream.Forward(size * 8);
        }

        _stream.Forward(1);
    }

    internal bool CheckSyncCode()
    {
        _stream.ReadBits(15);

        if (_stream.Result == 0b111111111111100)
        {
            return true;
        }

        return false;
    }

    internal BlockingType GetBlockingType()
    {
        _stream.ReadBits(1);

        return (BlockingType)_stream.Result;
    }
}
