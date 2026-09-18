namespace OnGaki_Server.Context;

public interface ICurrentArtist
{
    public Guid Id {get;}
}

public class CurrentArtist : ICurrentArtist
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentArtist (IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid Id
    {
        get
        {
            var http = _httpContextAccessor
                .HttpContext;

            if (http == null)
                return Guid.Empty;

            var value = http.Request.RouteValues["artistId"]?.ToString()
                ?? http.Request.Query["artistId"].FirstOrDefault()
                ?? http.Request.Headers["X-Artist-Id"].FirstOrDefault();

            if (!Guid.TryParse(value, out var artistId))
            {
                return Guid.Empty;
            }

            return artistId;
        }
    }
}
