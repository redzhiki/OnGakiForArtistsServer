using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using OnGaki_Server.Contracts;
using OnGaki_Server.Helper;
using OnGaki_Server.Infrastructure.Persistence;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace OnGaki_Server.Services;

public sealed record AlbumCoverResult(
    Stream Content,
    string ContentType
);

public interface IAlbumService
{
    Task<Result<AlbumModel>> GetAlbumAsync(
        Guid albumId, 
        Guid userId,
        CancellationToken cancellationToken = default
    );
    
    Task<Result<List<AlbumListItemModel>>> SearchAlbumsAsync(
        string searhcTerm,
        Guid userId,
        CancellationToken cancellationToken = default
    );

    Task<Result<AlbumCoverResult>> GetCoverAsync(
        Guid albumId,
        int? size = null,
        CancellationToken cancellationToken = default
    );
}

public class AlbumService : IAlbumService
{
    private readonly OnGakiDbContext _db;
    private readonly IWebHostEnvironment _env;

    public AlbumService(
        OnGakiDbContext db,
        IWebHostEnvironment env
    )
    {
        _db = db;
        _env = env;
    }

    public async Task<Result<AlbumModel>> GetAlbumAsync(Guid albumId, Guid userId, CancellationToken cancellationToken = default)
    {
        var albumDb = await _db.Albums
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == albumId, cancellationToken);

        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        var album = await _db.Albums
            .AsNoTracking()
            .Where(a => a.Id == albumId)
            .Select(a => new AlbumModel
            {
                Id = a.Id,
                Title = a.Title,
                Slug = a.Slug,
                AlbumType = a.AlbumType,
                PublishedAt = a.PublishedAt ?? a.RealeseAt ?? a.CreatedAt,
                CoverPath = $"/api/albums/{a.Id}/cover" ?? string.Empty,
                Description = a.Decription,
                Artists = a.AlbumArtists
                    .OrderBy(a => a.Position)
                    .Select(art => new AlbumArtistModel
                    {
                        Id = art.ArtistId,
                        Name = art.Artist.Name,
                        Slug = art.Artist.Slug,
                        AvatarPath = art.Artist.AvatarPath,
                        ArtistRole = art.ArtistRole,
                        Position = art.Position
                    })
                    .ToList(),
                Tracks = a.AlbumTrackSlots
                    .Where(t => t.AlbumId == a.Id)
                    .OrderBy(t => t.DiscNumber)
                    .ThenBy(t => t.TrackNumber)
                    .Select(t => new AlbumTrackModel
                    {
                        Track = new TrackListItemModel
                        {
                            Id = t.Track != null ? t.Track.Id : Guid.Empty,
                            Title = t.Track != null ? t.Track.Title : t.PlaceholderTitle ?? string.Empty,
                            Slug = t.Track != null ? t.Track.Slug : string.Empty,
                            IsExlicit = t.Track != null ? t.Track.IsExlicit : false,
                            Artists = string.Join(", ", t.Track != null ? t.Track.TrackArtists.Select(art => art.Artist.Name) : Enumerable.Empty<string>())
                        },
                        DisckNumber = t.DiscNumber,
                        TrackNumber = t.TrackNumber
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (album == null)
            return Result<AlbumModel>.Failure(
                404, "Album didn't found"
            );

        if (user == null)
            return Result<AlbumModel>.Failure(
                404, "User didn't found"
            );
        
        if (albumDb.Status != "published")
        {
            if (user.RoleId == 1 || user.RoleId == 2 || user.RoleId == 3)
                return Result<AlbumModel>.Failure(
                    404, "Album didn't found"
                );
        }

        if (albumDb.RealeseAt > DateTime.UtcNow)
            return Result<AlbumModel>.Failure(
                    404, "Album didn't found"
                );

        return Result<AlbumModel>
            .Success(album);
    }

    public async Task<Result<List<AlbumListItemModel>>> SearchAlbumsAsync(
        string searhcTerm, 
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var albums = await _db.Albums
            .AsNoTracking()
            .Where(a => a.Title.ToLower().Contains(searhcTerm.ToLower()) 
                || a.Slug.ToLower().Contains(searhcTerm.ToLower()))
            .ToListAsync();

        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
            return Result<List<AlbumListItemModel>>
                .Failure(404, "User didn't found");

        foreach (var album in albums)
        {
            if (album.Status != "published")
            {
                if (user.RoleId == 1 || user.RoleId == 2 || user.RoleId == 3)
                {
                    albums.Remove(album);
                }
            }

            if (album.RealeseAt > DateTime.UtcNow)
            {
                albums.Remove(album);
            }
        }

        var albumModel = albums.Select(a => new AlbumListItemModel
        {
            Id = a.Id,
            Title = a.Title,
            Slug = a.Slug,
            AlbumType = a.AlbumType,
            CoverPath = $"/api/albums/{a.Id}/cover?size=320" ?? string.Empty
        }).ToList();

        return Result<List<AlbumListItemModel>>
            .Success(albumModel);
    }

    public async Task<Result<AlbumCoverResult>> GetCoverAsync(
        Guid albumId,
        int? size = null,
        CancellationToken cancellationToken = default
    )
    {
        if (size.HasValue && (size.Value < 1 || size.Value > 2048))
        {
            return Result<AlbumCoverResult>.Failure(
                400,
                "Size must be 1-2048 px."
            );
        }

        var album = await _db.Albums
            .AsNoTracking()
            .Where(a => a.Id == albumId)
            .Select(x => new {x.CoverPath})
            .FirstOrDefaultAsync(cancellationToken);

        if (album == null)
            return Result<AlbumCoverResult>
                .Failure(404,
                "Album wasn't found");

        if (string.IsNullOrWhiteSpace(album.CoverPath))
            return Result<AlbumCoverResult>
                .Failure(404,
                "The release haven't cover");

        var webRoot = _env.WebRootPath
            ?? Path.Combine(_env.ContentRootPath, "wwwwroot");

        var albumDirectory = Path.GetFullPath(
            Path.Combine(webRoot, "uploads", "albums", albumId.ToString()))
            + Path.DirectorySeparatorChar;

        var relativePath = album.CoverPath
            .TrimStart('/')
            .Replace('/', Path.DirectorySeparatorChar);

        var fullPath = Path.GetFullPath(
            Path.Combine(webRoot, relativePath)
        );

        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        if (!fullPath.StartsWith(albumDirectory, comparison))
        {
            return Result<AlbumCoverResult>.Failure(
                404, "The cover didn't found"
            );
        }

        FileStream source;

        try
        {
            source = new FileStream(
                fullPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 65536,
                options: FileOptions.Asynchronous | FileOptions.SequentialScan
            );
        }
        catch (FileNotFoundException)
        {
            return Result<AlbumCoverResult>.Failure(
                404, "File didn't found"
            );
        }
        catch (DirectoryNotFoundException)
        {
            return Result<AlbumCoverResult>.Failure(
                404, "File didn't found"
            );
        }

        if (!size.HasValue)
        {
            var provider = new FileExtensionContentTypeProvider();

            if (!provider.TryGetContentType(fullPath, out var contentType))
                contentType = "aplication/octet-stream";

            return Result<AlbumCoverResult>.Success(
                new AlbumCoverResult(source, contentType)
            );
        }

        await using var sourceToDispose = source;

        using var image = await Image.LoadAsync(
            source,
            cancellationToken
        );

        image.Mutate(context => context.AutoOrient());

        if (image.Width > size.Value || image.Height > size.Value)
        {
            image.Mutate(context => context.Resize(new ResizeOptions
            {
                Size = new Size(size.Value, size.Value),
                Mode = ResizeMode.Max
            }));
        }

        var output = new MemoryStream();

        try
        {
            await image.SaveAsWebpAsync(
                output,
                new WebpEncoder
                {
                    FileFormat = WebpFileFormatType.Lossy,
                    Quality = 80
                },
                cancellationToken
            );

            output.Position = 0;

            return Result<AlbumCoverResult>.Success(
                new AlbumCoverResult(output, "image/webp")
            );
        }
        catch
        {
            await output.DisposeAsync();
            throw;
        }
    }
}