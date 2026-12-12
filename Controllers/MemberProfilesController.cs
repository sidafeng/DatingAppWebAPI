using DatingWebAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace DatingWebAPI.Controllers
{
    [ApiController, Authorize, Route("api/member-profiles")]
    public class MemberProfilesController : ControllerBase
    {
        private readonly MemberProfileService _profiles;
        public MemberProfilesController(MemberProfileService profiles) { _profiles = profiles; }
        [HttpGet("me")]
        public Task<IActionResult> Me(CancellationToken ct) => Read(null, ct);
        [HttpGet("{accountId:guid}")]
        public Task<IActionResult> Get(Guid accountId, CancellationToken ct) => Read(accountId, ct);
        private async Task<IActionResult> Read(Guid? accountId, CancellationToken ct)
        {
            var profile = await _profiles.GetAsync(User.FindFirst("oid")?.Value ?? string.Empty, accountId, ct);
            return profile is null ? NotFound() : Ok(profile);
        }
    }
}
