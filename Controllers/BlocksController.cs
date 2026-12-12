using System.ComponentModel.DataAnnotations;
using DatingWebAPI.Services;
using DatingWebAPI.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DatingWebAPI.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class BlocksController : ControllerBase
    {
        private readonly BlockService _blockService;

        public BlocksController(BlockService blockService)
        {
            _blockService = blockService;
        }

        [HttpPut("{blockedAccountId:guid}")]
        public async Task<IActionResult> BlockAccount(
            Guid blockedAccountId,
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
                await _blockService.BlockAccountAsync(
                    identityProviderUserId,
                    blockedAccountId,
                    cancellationToken);

                return NoContent();
            }
            catch (ValidationException exception)
            {
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid block request.",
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

        [HttpDelete("{blockedAccountId:guid}")]
        public async Task<IActionResult> UnblockAccount(
            Guid blockedAccountId,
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
                await _blockService.UnblockAccountAsync(
                    identityProviderUserId,
                    blockedAccountId,
                    cancellationToken);

                return NoContent();
            }
            catch (ValidationException exception)
            {
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid unblock request.",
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

        [HttpGet]
        public async Task<ActionResult<List<BlockedAccountResponse>>> GetBlockedAccounts(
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
                var accounts = await _blockService.GetBlockedAccountsAsync(
                    identityProviderUserId,
                    page,
                    pageSize,
                    cancellationToken);

                return Ok(accounts);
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
    }
}
