using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using DatingWebAPI.Services;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using DatingWebAPI.Contracts;
using DatingWebAPI.Exceptions;


namespace DatingWebAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AccountsController : ControllerBase
    {
        private readonly AccountService _accountService;

        public AccountsController (AccountService accountService)
        {
            _accountService = accountService;
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<ActionResult<CreateAccountResponse>> CreateAccount(
            [FromBody] CreateAccountRequest request,
            CancellationToken cancellationToken)
        {
            try
            {
                Guid accountId = await _accountService.CreateAccountAsync(
                    request, cancellationToken);

                return StatusCode(
                    StatusCodes.Status201Created,
                    new CreateAccountResponse { AccountId = accountId });
            }
            catch (DuplicateEmailException exception)
            {
                return Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Account creation conflict.",
                    detail: exception.Message);
            }
            catch (ValidationException exception)
            {
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Account validation failed.",
                    detail: exception.Message);
            }
            catch (DbUpdateException exception) when (
                exception.InnerException is SqlException sqlException
                && (sqlException.Number == 2601 || sqlException.Number == 2627))
            {
                return Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Account creation conflict.",
                    detail: "An account with the same unique information already exists.");
            }
        }

        [Authorize]
        [HttpDelete("me")]
        public async Task<IActionResult> DeleteMyAccount(
            CancellationToken cancellationToken)
        {
            string? identityProviderUserId = User.FindFirst("oid")?.Value;

            if (string.IsNullOrWhiteSpace(identityProviderUserId))
            {
                return Forbid();
            }

            try
            {
                await _accountService.DeleteMyAccountAsync(identityProviderUserId, cancellationToken);
                return NoContent();
            }
            catch (ValidationException exception)
            {
                return Problem(statusCode: 400, title: "Account could not be deleted.", detail: exception.Message);
            }
        }
    }
}
