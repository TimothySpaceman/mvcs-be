using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Lib.Shared.Exceptions;
using Microsoft.AspNetCore.Http;

namespace Lib.Shared.Identity;

public class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid Id => IdOrNull ?? throw new UnauthorizedException("Unable to identify the user");

    public Guid? IdOrNull
    {
        get
        {
            var user = httpContextAccessor.HttpContext?.User;
            var claim = user?.FindFirst(ClaimTypes.NameIdentifier) ?? user?.FindFirst(JwtRegisteredClaimNames.Sub);
            return claim is null ? null : Guid.Parse(claim.Value);
        }
    }
}
