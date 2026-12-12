using DatingWebAPI.Contracts;
using DatingWebAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace DatingWebAPI.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly AccountService _accountService;
        private readonly TokenService _tokenService;

        public AuthController(
            AccountService accountService,
            TokenService tokenService)
        {
            _accountService = accountService;
            _tokenService = tokenService;
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<ActionResult<LoginResponse>> Login(
            [FromBody] LoginRequest request,
            CancellationToken cancellationToken)
        {
            try
            {
                var account = await _accountService.VerifyLoginAsync(
                    request, cancellationToken);

                if (account is null)
                {
                    return Problem(
                        statusCode: StatusCodes.Status401Unauthorized,
                        title: "Login failed.",
                        detail: "Invalid email or password.");
                }

                return Ok(_tokenService.CreateToken(account));
            }
            catch (ValidationException exception)
            {
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid login request.",
                    detail: exception.Message);
            }
        }
    }
}
