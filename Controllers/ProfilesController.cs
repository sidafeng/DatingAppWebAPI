using System.ComponentModel.DataAnnotations;
using DatingWebAPI.Contracts;
using DatingWebAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DatingWebAPI.Controllers
{

    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ProfilesController : ControllerBase
    {
        private readonly ProfileService _profileService;

        public ProfilesController(ProfileService profileService)
        {
            _profileService = profileService;
        }

        [HttpGet("me")]
        public async Task<ActionResult<MyProfileResponse>> GetMyProfile(CancellationToken cancellationToken)
        {
            string? identityProviderUserId = GetIdentityProviderUserId();

            if (string.IsNullOrWhiteSpace(identityProviderUserId))
            {
                return Forbid();
            }

            var profile = await _profileService.GetMyProfileAsync(identityProviderUserId, cancellationToken);
            if (profile is null)
            {
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Profile not found.",
                    detail: "Create your account and save your profile first.");
            }

            return Ok(profile);
        }

        [HttpPut("me")]
        public async Task<ActionResult<MyProfileResponse>> UpdateMyProfile([FromBody] UpdateProfileRequest request, CancellationToken cancellationToken)
        {
            string? identityProviderUserId = GetIdentityProviderUserId();

            if (string.IsNullOrWhiteSpace(identityProviderUserId))
            {
                return Forbid();
            }

            try
            {
                var profile = await _profileService.UpdateMyProfileAsync(identityProviderUserId, request, cancellationToken);
                if (profile is null)
                {
                    return Problem(
                        statusCode: StatusCodes.Status404NotFound,
                        title: "Account or profile not found.",
                        detail: "An account is required to save a profile. "
                            + "Refresh your account state and try again.");
                }

                return Ok(profile);
            }
            catch (ValidationException exception)
            {
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Profile validation failed.",
                    detail: exception.Message);
            }
            catch (DbUpdateConcurrencyException)
            {
                return ProfileConflict();
            }
            catch (DbUpdateException exception)
                when (exception.InnerException is SqlException sqlException && (sqlException.Number == 2601 || sqlException.Number == 2627 || sqlException.Number == 547))
            {
                return ProfileConflict();
            }
        }

        [HttpPut("me/demo-photo")]
        public async Task<IActionResult> UseDemoPhoto(
            [FromServices] IHostEnvironment environment,
            [FromServices] IConfiguration configuration,
            CancellationToken cancellationToken)
        {
            if (!environment.IsDevelopment() || !configuration.GetValue<bool>("DemoAuthentication:Enabled")) return NotFound();
            string? identity = User.FindFirst("oid")?.Value;
            if (string.IsNullOrWhiteSpace(identity)) return Forbid();
            try
            {
                await _profileService.UseDemoPhotoAsync(identity, cancellationToken);
                return NoContent();
            }
            catch (KeyNotFoundException exception)
            {
                return Problem(statusCode: 404, title: "Account not found.", detail: exception.Message);
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException sql && (sql.Number == 2601 || sql.Number == 2627))
            {
                return ProfileConflict();
            }
        }

        private string? GetIdentityProviderUserId()
        {
            return User.FindFirst("oid")?.Value ?? User.FindFirst("http://schemas.microsoft.com/identity/claims/objectidentifier")?.Value;
        }

        private ObjectResult ProfileConflict()
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Profile could not be saved.",
                detail: "Related data changed or another save conflicted "
                    + "with this request. Reload your profile and try again.");
        }
    }
}
