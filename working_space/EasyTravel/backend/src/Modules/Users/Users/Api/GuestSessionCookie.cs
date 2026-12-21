using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;

namespace Users.Api;

internal static class GuestSessionCookie
{
    public const string Name = "et_guest";

    public static void Append(
        HttpResponse response,
        string token,
        IHostEnvironment environment,
        TimeSpan lifetime)
    {
        response.Cookies.Append(
            Name,
            token,
            new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Lax,
                Path = "/api",
                Secure = !environment.IsDevelopment(),
                MaxAge = lifetime,
            });
    }
}
