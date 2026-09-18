using System.Text;
using SixLabors.ImageSharp;

namespace OnGaki_Server.Helper;

public static class Imagehelper
{
    public static async Task<Result<IFormFile>> CheckImage(IFormFile file)
    {
        StringBuilder errors = new StringBuilder();

        if (file.Length == 0 || file.Length > 5 * 1024 * 1024)
        {
            errors.AppendLine("The image cannot exceed 5 MB in size.");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        if (extension is not (".jpg" or ".jpeg" or ".png"))
        {
            errors.AppendLine("Only .jpg and .png files are allowed.");
        }

        if (errors.Length > 0)
            return Result<IFormFile>.Failure(400, errors.ToString());

        try
        {
            // Проверяем размеры до полного декодирования.
            await using (var probe = file.OpenReadStream())
            {
                var info = await Image.IdentifyAsync(probe);

                if (info.Width > 5000 || info.Height > 5000)
                {
                    errors.AppendLine("The image resolution cannot exceed 5000x5000.");
                }
                if (info.Width != info.Height)
                {
                    errors.AppendLine("The image aspect ratio must be 1:1 (square).");
                }
            }
        }
        catch (UnknownImageFormatException)
        {
            errors.AppendLine("The file is not a supported image.");
            return Result<IFormFile>.Failure(501, errors.ToString());
        }
        catch (InvalidImageContentException)
        {
            errors.AppendLine("The image is damaged.");
            return Result<IFormFile>.Failure(501, errors.ToString());
        }

        if (errors.Length > 0)
        {
            return Result<IFormFile>.Failure(501, errors.ToString());
        }
        else
        {
            return Result<IFormFile>.Success(file);
        }
    }
}