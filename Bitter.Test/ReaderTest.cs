using Bitter.Core.Utils;
using FluentAssertions;

public class BitStreamerTest
{
    private static readonly byte[] TestBytes =
    [
        0b_10110110,
        0b_01101001,
        0b_11000011,
        0b_11110000
    ];

    private static int BufferLength => new BitStreamer().TestingBuffer.Length;

    private static BitStreamer CreateStreamer()
    {
        var streamer = new BitStreamer();
        TestBytes.CopyTo(streamer.TestingBuffer);
        return streamer;
    }

    private static byte[] CreatePattern(int length)
    {
        var data = new byte[length];
        for (int i = 0; i < length; i++)
            data[i] = (byte)(i % 251);
        return data;
    }

    private static string CreateTempFile(byte[] content)
    {
        string path = Path.GetTempFileName();
        File.WriteAllBytes(path, content);
        return path;
    }

    [Fact]
    public void ReadBits_ZeroBits()
    {
        var streamer = CreateStreamer();

        streamer.ReadBits(0);

        streamer.Res.Should().Be(0);
        streamer.Pos.Should().Be(0);
    }

    [Fact]
    public void ReadBits_OneBit()
    {
        var streamer = CreateStreamer();

        streamer.ReadBits(1);

        streamer.Res.Should().Be(1);
        streamer.Pos.Should().Be(1);
    }

    [Fact]
    public void ReadBits_FullByte()
    {
        var streamer = CreateStreamer();

        streamer.ReadBits(8);

        streamer.Res.Should().Be(0b10110110);
        streamer.Pos.Should().Be(8);
    }

    [Fact]
    public void ReadBits_HalfByte()
    {
        var streamer = CreateStreamer();

        streamer.ReadBits(4);

        streamer.Res.Should().Be(0b1011);
        streamer.Pos.Should().Be(4);
    }

    [Fact]
    public void ReadBits_SecondHalfByte()
    {
        var streamer = CreateStreamer();

        streamer.Pos = 4;
        streamer.ReadBits(4);

        streamer.Res.Should().Be(0b0110);
        streamer.Pos.Should().Be(8);
    }

    [Fact]
    public void ReadBits_CrossByteBoundary()
    {
        var streamer = CreateStreamer();

        streamer.Pos = 6;
        streamer.ReadBits(4);

        streamer.Res.Should().Be(0b1001);
        streamer.Pos.Should().Be(10);
    }

    [Fact]
    public void ReadBits_MultipleBytes()
    {
        var streamer = CreateStreamer();

        streamer.ReadBits(16);

        streamer.Res.Should().Be(0xB669);
        streamer.Pos.Should().Be(16);
    }

    [Fact]
    public void ReadBits_UnalignedMultipleBytes()
    {
        var streamer = CreateStreamer();

        streamer.Pos = 4;
        streamer.ReadBits(16);

        streamer.Res.Should().Be(0x669C);
        streamer.Pos.Should().Be(20);
    }

    [Fact]
    public void ReadBits_32Bits()
    {
        var streamer = CreateStreamer();

        streamer.ReadBits(32);

        streamer.Res.Should().Be(0xB669C3F0);
        streamer.Pos.Should().Be(32);
    }

    [Fact]
    public void ReadBits_PastEnd()
    {
        var streamer = CreateStreamer();
        uint end = (uint)(streamer.TestingBuffer.Length * 8);

        streamer.Pos = end;
        streamer.ReadBits(8);

        streamer.Res.Should().Be(0);
        streamer.Pos.Should().Be(end + 8);
    }

    [Fact]
    public void ReadBits_PartiallyPastEnd()
    {
        var streamer = CreateStreamer();

        streamer.TestingBuffer.Span[^1] = 0b00001111;
        streamer.Pos = (uint)(streamer.TestingBuffer.Length * 8 - 4);

        streamer.ReadBits(16);

        streamer.Res.Should().Be(0b1111000000000000);
        streamer.Pos.Should().Be((uint)(streamer.TestingBuffer.Length * 8 + 12));
    }

    [Fact]
    public void ReadBits_MultipleReadsPastEnd()
    {
        var streamer = CreateStreamer();
        uint end = (uint)(streamer.TestingBuffer.Length * 8);

        streamer.Pos = end;

        streamer.ReadBits(8);
        streamer.Res.Should().Be(0);

        streamer.ReadBits(16);
        streamer.Res.Should().Be(0);

        streamer.Pos.Should().Be(end + 24);
    }

    [Fact]
    public void ReadBits_ConsecutiveReads()
    {
        var streamer = CreateStreamer();

        streamer.ReadBits(4);
        streamer.Res.Should().Be(0b1011);

        streamer.ReadBits(4);
        streamer.Res.Should().Be(0b0110);

        streamer.ReadBits(8);
        streamer.Res.Should().Be(0b01101001);

        streamer.Pos.Should().Be(16);
    }

    [Fact]
    public void NextPreserve_NullStream_DoesNothing()
    {
        var streamer = CreateStreamer();
        streamer.Pos = 20;

        streamer.NextPreserve();

        streamer.Pos.Should().Be(20);
        streamer.TestingBuffer.Span[..TestBytes.Length].ToArray().Should().Equal(TestBytes);
    }

    [Fact]
    public void NextPreserve_StillInFirstByte_DoesNothing()
    {
        int bufLen = BufferLength;
        var data = CreatePattern(bufLen * 2);
        string path = CreateTempFile(data);
        var streamer = new BitStreamer(path);
        streamer.Next();

        streamer.Pos = 5;
        streamer.NextPreserve();

        streamer.Pos.Should().Be(5);
        streamer.TestingBuffer.ToArray().Should().Equal(data[..bufLen]);

        // Verify the stream cursor did not advance
        streamer.Pos = (uint)(bufLen * 8);
        streamer.NextPreserve();

        streamer.Pos.Should().Be(0);
        streamer.TestingBuffer.ToArray().Should().Equal(data[bufLen..(bufLen * 2)]);

        streamer.Close();
        File.Delete(path);
    }

    [Fact]
    public void NextPreserve_PreservesPartialByteAndRefillsBuffer()
    {
        int bufLen = BufferLength;
        var data = CreatePattern(bufLen * 2);
        int consumed = bufLen - 51; // 50 full bytes + 1 partial byte remaining
        data[consumed] = 0b_10110_101;
        data[consumed + 1] = 0b_11001010;

        string path = CreateTempFile(data);
        var streamer = new BitStreamer(path);
        streamer.Next();

        streamer.Pos = (uint)(consumed * 8 + 5);
        streamer.NextPreserve();

        streamer.Pos.Should().Be(5);
        streamer.TestingBuffer.Length.Should().Be(bufLen);
        streamer.TestingBuffer.ToArray().Should().Equal(data[consumed..(consumed + bufLen)]);

        // Remaining 3 bits of byte 0 (101) + all 8 bits of byte 1 (11001010)
        streamer.ReadBits(11);
        streamer.Res.Should().Be(0b_101_11001010);
        streamer.Pos.Should().Be(16);

        streamer.Close();
        File.Delete(path);
    }

    [Fact]
    public void NextPreserve_OnExactByteBoundary()
    {
        int bufLen = BufferLength;
        var data = CreatePattern(bufLen * 2);
        const int consumed = 100;

        string path = CreateTempFile(data);
        var streamer = new BitStreamer(path);
        streamer.Next();

        streamer.Pos = consumed * 8;
        streamer.NextPreserve();

        streamer.Pos.Should().Be(0);
        streamer.TestingBuffer.Length.Should().Be(bufLen);
        streamer.TestingBuffer.ToArray().Should().Equal(data[consumed..(consumed + bufLen)]);

        streamer.Close();
        File.Delete(path);
    }

    [Fact]
    public void NextPreserve_ConsecutiveCalls_StayAligned()
    {
        int bufLen = BufferLength;
        var data = CreatePattern(bufLen * 2);

        string path = CreateTempFile(data);
        var streamer = new BitStreamer(path);
        streamer.Next();

        streamer.Pos = 500 * 8 + 3;
        streamer.NextPreserve();
        streamer.Pos.Should().Be(3);

        streamer.Pos += 400 * 8 + 3; // lands on bit 6 of byte 400 (offset 900 in file)
        streamer.NextPreserve();

        streamer.Pos.Should().Be(6);
        streamer.TestingBuffer.ToArray().Should().Equal(data[900..(900 + bufLen)]);

        streamer.Close();
        File.Delete(path);
    }
}
