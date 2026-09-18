using System.Security.Claims;

namespace OnGaki_Server.Context;

public interface ICurrentUser
{
    Guid Id {get;}
    bool IsAuthenticated {get;}
}

public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public bool IsAuthenticated => _httpContextAccessor
        .HttpContext?
        .User
        .Identity?
        .IsAuthenticated == true;

    public Guid Id
    {
        get
        {
            var value = _httpContextAccessor
                .HttpContext?
                .User
                .FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(value, out var id))
                throw new InvalidOperationException("Current user id was not found.");

                return id;
        }
    }
}