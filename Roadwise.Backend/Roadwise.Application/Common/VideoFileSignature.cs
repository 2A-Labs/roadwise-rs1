namespace Roadwise.Application.Common;

/// <summary>
/// Recognizes MP4 and WEBM videos by their first bytes, like <see cref="ImageFileSignature"/> does for images.
/// The file name and Content-Type come from the client, so they are not trusted.
/// </summary>
public static class VideoFileSignature
{
    /// <summary>How many bytes from the start of the file are needed.</summary>
    public const int HeaderLength = 8;

    private static readonly byte[] Mp4Signature = "ftyp"u8.ToArray();
    private static readonly byte[] WebmSignature = [0x1A, 0x45, 0xDF, 0xA3];

    /// <summary>Returns the extension (with the dot) for the detected type, or null when it is not MP4 or WEBM.</summary>
    public static string? DetectExtension(ReadOnlySpan<byte> header)
    {
        // MP4: 4 bytes of box size + "ftyp"
        if (header.Length >= HeaderLength && header.Slice(4, 4).SequenceEqual(Mp4Signature))
            return ".mp4";

        if (header.StartsWith(WebmSignature))
            return ".webm";

        return null;
    }
}
