using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BuildingBlocks.Domain;

namespace CoreApi.Extensions;

internal static class ClaimsPrincipalExtensions
{
    public static Guid GetRequiredUserId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return Guid.TryParse(raw, out var userId)
            ? userId
            : throw new DomainException("Invalid user token.", ErrorCodes.Unauthorized, 401);
    }
}
