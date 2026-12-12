using System.Globalization;
using System.Security.Claims;
using DatingWebAPI.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
namespace DatingWebAPI.Security
{
    public class CurrentAccountClaimsTransformation : IClaimsTransformation
    {
        private readonly AccountContext _context;
        public CurrentAccountClaimsTransformation(AccountContext context) { _context = context; }
        public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
        {
            if (principal.Identity?.IsAuthenticated != true) return principal;
            string? identity = principal.FindFirst("oid")?.Value;
            var account = await _context.Accounts.AsNoTracking().SingleOrDefaultAsync(a => a.IdentityProviderUserId == identity);
            string? versionText = principal.FindFirst("token_version")?.Value;
            // Tokens issued before versioning are version zero.
            int version = 0;
            if (versionText is not null && !int.TryParse(versionText, NumberStyles.None, CultureInfo.InvariantCulture, out version))
                return new ClaimsPrincipal(new ClaimsIdentity());
            if (account is null || version != account.TokenVersion || principal.FindFirst(ClaimTypes.NameIdentifier)?.Value != account.AccountId.ToString())
                return new ClaimsPrincipal(new ClaimsIdentity());
            if (!AdminIdentity.IsAdministrator(account))
            {
                principal = principal.Clone();
                foreach (var claimsIdentity in principal.Identities)
                    foreach (var claim in claimsIdentity.FindAll(ClaimTypes.Role).Where(c => c.Value == "Admin").ToList()) claimsIdentity.RemoveClaim(claim);
            }
            return principal;
        }
    }
}
