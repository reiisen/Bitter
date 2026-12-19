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

public enum MetadataBlockFlag
{
    Follow,
    Last,
}

public class FlacDecoder
{
    private BitStreamer _stream;
    private byte[] _buffer;
    public string Path => _stream.Path;

    internal BitStreamer ReadBits(uint n) => _stream.ReadBits(n); 
    internal BitStreamer Next() => _stream.Next(); 
    internal BitStreamer NextPreserve() => _stream.NextPreserve(); 
    internal BitStreamer SetPosition(uint position) => _stream.SetPosition(position); 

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

    // Get the whole metadata size in bytes
    internal int GetMetadataSize()
    {
        //          
    }

    // Positions the reader exactly at the
    // first bit of data block
    internal void SkipMetadata()
    {
        // assuming the position is 0 (start of file)
        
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
}
