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
    public class MatchesController : ControllerBase
    {
        private readonly MatchService _matchService;

        public MatchesController(MatchService matchService)
        {
            _matchService = matchService;
        }

        [HttpGet]
        public async Task<ActionResult<List<MatchResponse>>> GetMyMatches(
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
                var matches = await _matchService.GetMyMatchesAsync(
                    identityProviderUserId,
                    page,
                    pageSize,
                    cancellationToken);

                return Ok(matches);
            }
            catch (ValidationException exception)
            {
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid page request.",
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

        [HttpGet("notifications")]
        public async Task<ActionResult<MatchNotificationResponse>> GetNotifications(CancellationToken cancellationToken)
        {
            string? identity = User.FindFirst("oid")?.Value;
            if (string.IsNullOrWhiteSpace(identity)) return Forbid();
            try { return Ok(await _matchService.GetNotificationsAsync(identity, cancellationToken)); }
            catch (KeyNotFoundException exception) { return Problem(statusCode: 404, title: "Account not found.", detail: exception.Message); }
        }

        [HttpPut("seen")]
        public async Task<IActionResult> MarkSeen([FromBody] SeenMatchesRequest request, CancellationToken cancellationToken)
        {
            string? identity = User.FindFirst("oid")?.Value;
            if (string.IsNullOrWhiteSpace(identity)) return Forbid();
            try
            {
                await _matchService.MarkSeenAsync(identity, request, cancellationToken);
                return NoContent();
            }
            catch (ValidationException exception) { return Problem(statusCode: 400, title: "Invalid match selection.", detail: exception.Message); }
            catch (KeyNotFoundException exception) { return Problem(statusCode: 404, title: "Account not found.", detail: exception.Message); }
        }

        [HttpDelete("{matchId:guid}")]
        public async Task<IActionResult> Unmatch(
            Guid matchId,
            CancellationToken cancellationToken)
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
                await _matchService.UnmatchAsync(
                    identityProviderUserId,
                    matchId,
                    cancellationToken);

                return NoContent();
            }
            catch (ValidationException exception)
            {
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid unmatch request.",
                    detail: exception.Message);
            }
            catch (KeyNotFoundException exception)
            {
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Account or match not found.",
                    detail: exception.Message);
            }
        }
    }
}
