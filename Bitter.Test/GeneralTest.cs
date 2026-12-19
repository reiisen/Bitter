using Bitter.Core.Impl;
using FluentAssertions;

namespace Bitter.Test;

public class FlacDecoderTest {
    static string filePath = "/home/bak/Projects/cs/Bitter/Bitter.Test/Files/test.flac";
    
    [Fact]
    public void CheckSign_ValidFlacSign_ReturnsTrue() 
    {
        FlacDecoder decoder = new FlacDecoder(filePath);
        decoder.CheckSign().Should().Be(true);  
    }

    [Fact]
    public void CheckSign_MissingOrInvalidFlacSign_ReturnsFalse() 
    {
        FlacDecoder decoder = new FlacDecoder(filePath);
        decoder.Next();
        decoder.CheckSign().Should().Be(false);  
    }

    [Fact]
    public void GetMetadataType_StreamInfo_ReturnsZero() 
    {
        FlacDecoder decoder = new FlacDecoder(filePath);
        decoder.ReadBits(4 * 8);

        decoder.GetMetadataType().Should().Be(MetadataType.StreamInfo);
    }

    [Fact]
    public void GetMetadataType_StreamInfo_ReturnsZero() 
    {
        FlacDecoder decoder = new FlacDecoder(filePath);
        decoder.ReadBits(4 * 8);

        decoder.GetMetadataType().Should().Be(MetadataType.StreamInfo);
    }
}
