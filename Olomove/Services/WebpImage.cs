using System.Buffers.Binary;

namespace Olomove.Services;

public static class WebpImage
{
    public const string DataUrlPrefix = "data:image/webp;base64,";

    public static bool IsValid(ReadOnlySpan<byte> bytes, int width, int height)
    {
        if (bytes.Length < 20 || !bytes[..4].SequenceEqual("RIFF"u8)
            || !bytes.Slice(8, 4).SequenceEqual("WEBP"u8)
            || BinaryPrimitives.ReadUInt32LittleEndian(bytes.Slice(4, 4)) != bytes.Length - 8)
            return false;

        var hasImage = false;
        for (var offset = 12; offset < bytes.Length;)
        {
            if (bytes.Length - offset < 8) return false;
            var chunk = bytes.Slice(offset, 4);
            var size = BinaryPrimitives.ReadUInt32LittleEndian(bytes.Slice(offset + 4, 4));
            var paddedSize = (long)size + (size & 1);
            if (paddedSize > bytes.Length - offset - 8) return false;
            var data = bytes.Slice(offset + 8, (int)size);

            if (chunk.SequenceEqual("VP8X"u8))
            {
                // Only static images with a matching canvas are accepted.
                if (size != 10 || (data[0] & 2) != 0
                    || ReadUInt24(data[4..]) + 1 != width
                    || ReadUInt24(data[7..]) + 1 != height) return false;
            }
            else if (chunk.SequenceEqual("VP8 "u8))
            {
                if (hasImage || size < 10 || (data[0] & 1) != 0
                    || !data.Slice(3, 3).SequenceEqual(new byte[] { 0x9d, 0x01, 0x2a })
                    || (BinaryPrimitives.ReadUInt16LittleEndian(data[6..]) & 0x3fff) != width
                    || (BinaryPrimitives.ReadUInt16LittleEndian(data[8..]) & 0x3fff) != height) return false;
                hasImage = true;
            }
            else if (chunk.SequenceEqual("VP8L"u8))
            {
                if (hasImage || size < 5 || data[0] != 0x2f) return false;
                var dimensions = BinaryPrimitives.ReadUInt32LittleEndian(data[1..]);
                if ((dimensions & 0x3fff) + 1 != width
                    || ((dimensions >> 14) & 0x3fff) + 1 != height
                    || (dimensions >> 29) != 0) return false;
                hasImage = true;
            }
            else if (chunk.SequenceEqual("ANIM"u8) || chunk.SequenceEqual("ANMF"u8))
                return false;

            offset += 8 + (int)paddedSize;
        }

        return hasImage;
    }

    private static int ReadUInt24(ReadOnlySpan<byte> bytes) =>
        bytes[0] | (bytes[1] << 8) | (bytes[2] << 16);
}
