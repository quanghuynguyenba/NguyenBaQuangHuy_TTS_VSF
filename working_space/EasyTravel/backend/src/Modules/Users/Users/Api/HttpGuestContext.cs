using Microsoft.AspNetCore.Http;
using Users.Contracts;

namespace Users.Api;

internal sealed class HttpGuestContext(IHttpContextAccessor httpContextAccessor) : IGuestContext
{
    public Guid? GuestId
    {
        get
        {
            var raw = httpContextAccessor.HttpContext?.User.FindFirst(UsersAuthentication.GuestIdClaimType)?.Value;
            return Guid.TryParse(raw, out var id) ? id : null;
        }
    }
}
