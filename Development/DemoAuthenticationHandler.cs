using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace DatingWebAPI.Development
{
    public class DemoAuthenticationHandler
        : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "Demo";

        private readonly IWebHostEnvironment _environment;
        private readonly IConfiguration _configuration;

        public DemoAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            IWebHostEnvironment environment,
            IConfiguration configuration)
            : base(options, logger, encoder)
        {
            _environment = environment;
            _configuration = configuration;
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!_environment.IsDevelopment()
                || !_configuration.GetValue<bool>("DemoAuthentication:Enabled"))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var remoteAddress = Context.Connection.RemoteIpAddress;

            if (remoteAddress is null || !IPAddress.IsLoopback(remoteAddress))
            {
                return Task.FromResult(
                    AuthenticateResult.Fail(
                        "Demo authentication requires a local connection."));
            }

            if (!Request.Headers.TryGetValue("X-Demo-User", out var values))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            if (values.Count != 1)
            {
                return Task.FromResult(
                    AuthenticateResult.Fail("Select one demo user."));
            }

            string? identity = values[0] switch
            {
                "alex" => DemoUsers.AlexIdentity,
                "sam" => DemoUsers.SamIdentity,
                "jordan" => DemoUsers.JordanIdentity,
                _ => null
            };

            if (identity is null)
            {
                return Task.FromResult(
                    AuthenticateResult.Fail("Unknown demo user."));
            }

            var claims = new[]
            {
                new Claim("oid", identity),
                new Claim(ClaimTypes.NameIdentifier, identity)
            };

            var principal = new ClaimsPrincipal(
                new ClaimsIdentity(claims, SchemeName));

            var ticket = new AuthenticationTicket(principal, SchemeName);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
