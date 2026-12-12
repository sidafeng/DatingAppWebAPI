using DatingWebAPI.Contracts;
using DatingWebAPI.Security;
using System.Globalization;
using DatingWebAPI.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.Extensions.Options;
using System.Security.Claims;

namespace DatingWebAPI.Services
{
    public class TokenService
    {
        private readonly IOptionsMonitor<BearerTokenOptions> _options;

        public TokenService(IOptionsMonitor<BearerTokenOptions> options)
        {
            _options = options;
        }

        public LoginResponse CreateToken(Account account)
        {
            const string scheme = BearerTokenDefaults.AuthenticationScheme;

            var options = _options.Get(scheme);
            var expiresAtUtc = DateTimeOffset.UtcNow
                .Add(options.BearerTokenExpiration);

            var identity = new ClaimsIdentity(
                new[]
                {
                    new Claim("oid", account.IdentityProviderUserId),
                    new Claim("token_version", account.TokenVersion.ToString(CultureInfo.InvariantCulture)),
                    new Claim(
                        ClaimTypes.NameIdentifier,
                        account.AccountId.ToString())
                },
                scheme);

            if (AdminIdentity.IsAdministrator(account))
            {
                identity.AddClaim(new Claim(ClaimTypes.Role, "Admin"));
            }

            var properties = new AuthenticationProperties
            {
                ExpiresUtc = expiresAtUtc
            };

            var ticket = new AuthenticationTicket(
                new ClaimsPrincipal(identity),
                properties,
                scheme);

            return new LoginResponse
            {
                AccountId = account.AccountId,
                IsAdmin = AdminIdentity.IsAdministrator(account),
                AccessToken = options.BearerTokenProtector.Protect(ticket),
                ExpiresAtUtc = expiresAtUtc
            };
        }
    }
}
