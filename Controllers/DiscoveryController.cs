using System.ComponentModel.DataAnnotations;
using DatingWebAPI.Contracts;
using DatingWebAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DatingWebAPI.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class DiscoveryController : ControllerBase
    {
        private readonly DiscoveryService _discoveryService;

        public DiscoveryController(DiscoveryService discoveryService)
        {
            _discoveryService = discoveryService;
        }

        [HttpGet]
        public async Task<ActionResult<List<DiscoveryProfileResponse>>> GetProfiles(
            CancellationToken cancellationToken,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            string? identityProviderUserId =
                User.FindFirst("oid")?.Value
                ?? User.FindFirst(
                    "http://schemas.microsoft.com/identity/claims/objectidentifier")
                    ?.Value;

            if (string.IsNullOrWhiteSpace(identityProviderUserId))
            {
                return Forbid();
            }

            try
            {
                var profiles = await _discoveryService.GetProfilesAsync(
                    identityProviderUserId,
                    page,
                    pageSize,
                    cancellationToken);

                return Ok(profiles);
            }
            catch (ValidationException exception)
            {
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Discovery request could not be completed.",
                    detail: exception.Message);
            }
            catch (KeyNotFoundException exception)
            {
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Account not found.",
                    detail: exception.Message);
            }
        }
    }
}
