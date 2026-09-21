using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Processing;

namespace OnGaki_Server.Helper;

public static class ArtistImageUpload
{
    public const long MaxBytes = 5 * 1024 * 1024;

    // Decode and re-encode instead of publishing the original, untrusted file.
    public static async Task<byte[]> PrepareAsync(IFormFile file, int? ratioWidth = null, int? ratioHeight = null)
    {
        if (file.Length == 0 || file.Length > MaxBytes)
        {
            throw new InvalidDataException("Choose a non-empty image up to 5 MB.");
        }
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension is not (".jpg" or ".jpeg" or ".png"))
        {
            throw new InvalidDataException("Only JPG and PNG images are allowed.");
        }

        try
        {
            await using var stream = file.OpenReadStream();
            var info = await Image.IdentifyAsync(stream);
            if (info.Metadata.DecodedImageFormat?.Name is not ("JPEG" or "PNG"))
            {
                throw new InvalidDataException("Only JPG and PNG images are allowed.");
            }
            if (info.Width > 5000 || info.Height > 5000)
            {
                throw new InvalidDataException("Image dimensions cannot exceed 5000 x 5000 pixels.");
            }
            await using var source = file.OpenReadStream();
            using var image = await Image.LoadAsync(new DecoderOptions { MaxFrames = 1 }, source);
            image.Mutate(x => x.AutoOrient());
            if (ratioWidth.HasValue && ratioHeight.HasValue &&
                (long)image.Width * ratioHeight.Value != (long)image.Height * ratioWidth.Value)
            {
                throw new InvalidDataException($"The image aspect ratio must be {ratioWidth}:{ratioHeight}.");
            }
            image.Metadata.ExifProfile = null;
            image.Metadata.XmpProfile = null;
            using var output = new MemoryStream();
            await image.SaveAsPngAsync(output);
            return output.ToArray();
        }
        catch (Exception ex) when (ex is UnknownImageFormatException or InvalidImageContentException or NotSupportedException)
        {
            throw new InvalidDataException("The image is damaged or unsupported.", ex);
        }
    }
}
