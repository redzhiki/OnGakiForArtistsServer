namespace OnGaki_Server.Helper;

/// <summary>Checks extension, size and container headers, not complete audio decoding.</summary>
public static class AudioUploadValidator
{
    public const long MaxBytes = 100 * 1024 * 1024;

    public static async Task<string?> ValidateAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        if (file.Length == 0 || file.Length > MaxBytes)
        {
            return "Choose a non-empty audio file up to 100 MB.";
        }
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension is not (".mp3" or ".flac"))
        {
            return "Only MP3 and FLAC files are allowed.";
        }
        await using var stream = file.OpenReadStream();
        var header = new byte[42];
        var length = await ReadAsync(stream, header, cancellationToken);
        if (extension == ".flac")
        {
            // Native FLAC marker followed by the mandatory 34-byte STREAMINFO block.
            if (length < 42 || !header.AsSpan(0, 4).SequenceEqual("fLaC"u8) ||
                (header[4] & 0x7f) != 0 || header[5] != 0 || header[6] != 0 || header[7] != 34 || file.Length <= 42)
                return "The file does not have a valid FLAC header.";
            var sampleRate = (header[18] << 12) | (header[19] << 4) | (header[20] >> 4);
            return sampleRate > 0 ? null : "The FLAC sample rate is invalid.";
        }
        if (length >= 10 && header.AsSpan(0, 3).SequenceEqual("ID3"u8))
        {
            if (header[3] is < 2 or > 4 || header.AsSpan(6, 4).ToArray().Any(b => b >= 128))
            {
                return "The MP3 metadata header is invalid.";
            }
            var size = (header[6] << 21) | (header[7] << 14) | (header[8] << 7) | header[9];
            var offset = 10L + size + (header[3] == 4 && (header[5] & 0x10) != 0 ? 10 : 0);
            if (offset + 4 > file.Length)
            {
                return "The MP3 file contains no audio frames.";
            }
            // Reopen because the buffered header may already contain part of the first frame.
            await using var audio = file.OpenReadStream();
            var buffer = new byte[8192];
            while (offset > 0)
            {
                var read = await audio.ReadAsync(buffer.AsMemory(0, (int)Math.Min(offset, buffer.Length)), cancellationToken);
                if (read == 0)
                {
                    return "The MP3 file is incomplete.";
                }
                offset -= read;
            }
            length = await ReadAsync(audio, header.AsMemory(0, 4), cancellationToken);
        }
        // MPEG audio sync, a valid version, Layer III, bitrate and sample-rate indices.
        return length >= 4 && header[0] == 0xff && (header[1] & 0xe0) == 0xe0 &&
            ((header[1] >> 3) & 3) != 1 && ((header[1] >> 1) & 3) == 1 &&
            (header[2] >> 4) is > 0 and < 15 && ((header[2] >> 2) & 3) != 3 && file.Length > 42
            ? null : "The file does not have a valid MP3 audio header.";
    }

    private static async Task<int> ReadAsync(Stream stream, Memory<byte> buffer, CancellationToken token)
    {
        var total = 0;
        while (total < buffer.Length)
        {
            var count = await stream.ReadAsync(buffer[total..], token);
            if (count == 0)
            {
                break;
            }
            total += count;
        }
        return total;
    }
}
