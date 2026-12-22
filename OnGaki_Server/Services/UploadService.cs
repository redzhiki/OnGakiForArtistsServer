using System;

namespace OnGaki_Server.Services;

public class UploadService
{
    private readonly string _mediaRoot;

    public string MediaRoot => _mediaRoot;

    public UploadService(IConfiguration configuration)
    {
        _mediaRoot = configuration["MediaStorage:RootPath"]
            ?? throw new InvalidOperationException(
                "Не задан MediaStorage:RootPath");

        if (!Path.IsPathFullyQualified(_mediaRoot))
        {
            throw new InvalidOperationException(
                "MediaStorage:RootPath должен быть абсолютным путём");
        }
    }
}
