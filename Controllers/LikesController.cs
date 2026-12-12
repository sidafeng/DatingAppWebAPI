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
    public class LikesController : ControllerBase
    {
        private readonly LikeService _likeService;

        public LikesController(LikeService likeService)
        {
            _likeService = likeService;
        }

        [HttpGet("sent")]
        public async Task<ActionResult<List<SentLikeResponse>>> GetSentLikes([FromQuery] int page = 1, CancellationToken cancellationToken = default)
        {
            string? identity = User.FindFirst("oid")?.Value;
            if (string.IsNullOrWhiteSpace(identity)) return Forbid();
            try { return Ok(await _likeService.GetSentLikesAsync(identity, page, cancellationToken)); }
            catch (ValidationException exception) { return Problem(statusCode: 400, title: "Invalid page request.", detail: exception.Message); }
            catch (KeyNotFoundException exception) { return Problem(statusCode: 404, title: "Account not found.", detail: exception.Message); }
        }
        [HttpPut("{toAccountId:guid}")]
        public async Task<ActionResult<LikeProfileResponse>> LikeProfile(
            Guid toAccountId,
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
                var result = await _likeService.LikeProfileAsync(
                    identityProviderUserId,
                    toAccountId,
                    cancellationToken);

                return Ok(result);
            }
            catch (ValidationException exception)
            {
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Like request could not be completed.",
                    detail: exception.Message);
            }
            catch (KeyNotFoundException exception)
            {
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Account or profile unavailable.",
                    detail: exception.Message);
            }
            catch (DbUpdateException exception)
                when (exception.InnerException is SqlException sqlException
                    && (sqlException.Number == 2601
                        || sqlException.Number == 2627
                        || sqlException.Number == 547))
            {
                return Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Like request conflicted with another change.",
                    detail: "Refresh the profile and try again.");
            }
        }
    }
}
