using System.Globalization;
using System.Security.Claims;

namespace bugtracker.Security;

public static class UserClaimsExtensions
{
    public static int GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (value is null)
        {
            throw new InvalidOperationException("В токене нет идентификатора пользователя.");
        }

        return int.Parse(value, CultureInfo.InvariantCulture);
    }
}