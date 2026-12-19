using System.Buffers.Binary;
using System.Text;
using System.Runtime.CompilerServices;
using Bitter.Core.Utils;

[assembly: InternalsVisibleTo("Bitter.Test")]

namespace Bitter.Core.Impl;

public enum MetadataType
{
    Streaminfo = 0,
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

public enum MetadataFlag
{
    Follow,
    Last,
}

public class FlacDecoder
{
    private BitStreamer Streamer;
    private byte[] Buffer;
    public string Path => Streamer.Path;

    public FlacDecoder(string path) 
    {
        Streamer = new BitStreamer(path);      
        Buffer = new byte[1024];  
        Streamer.Next();
    }

    // check if the fLaC
    internal bool CheckSign() 
    {
        ReadOnlySpan<byte> flacSign = Encoding.UTF8.GetBytes("fLaC");
        Streamer.ReadBits(4 * 8);

        long raw = BinaryPrimitives.ReadInt32BigEndian(flacSign);

        if (Streamer.Result == raw)  
        {
            return true;
        }

        return false;
    }

    internal MetadataType GetMetadataType()
    {
        Streamer.ReadBits(3 * 8);

        if ((Streamer.Result >= 0 && Streamer.Result <= 6) || Streamer.Result == 127)
        {
            return (MetadataType)Streamer.Result;
        }
        
        return (MetadataType)255;
    }


    internal MetadataFlag GetMetadataFlag()
    {
        Streamer.ReadBits(1);
        
        if (Streamer.Result == 0)
        {
            return MetadataFlag.Follow;
        }
        
        return MetadataFlag.Last;
    }


    internal int GetMetadataSize()
    {
        return (int)Streamer.ReadBits(7).Result; 
    }
}
