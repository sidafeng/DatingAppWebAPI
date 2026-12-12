using System.ComponentModel.DataAnnotations;
using DatingWebAPI.Contracts;
using DatingWebAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
namespace DatingWebAPI.Controllers
{
    [ApiController]
    [Authorize(Roles = "Admin")]
    [Route("api/admin")]
    public class AdminController : ControllerBase
    {
        private readonly AdminService _service;
        public AdminController(AdminService service) { _service = service; }
        private string Identity => User.FindFirst("oid")?.Value ?? string.Empty;
        [HttpGet("accounts")]
        public Task<IActionResult> GetAccounts([FromQuery] string? search, CancellationToken ct, [FromQuery] int page = 1, [FromQuery] int pageSize = 10) => ExecuteAsync(async () => Ok(await _service.GetAccountsAsync(Identity, search, page, pageSize, ct)));
        [HttpGet("accounts/{id:guid}")]
        public Task<IActionResult> GetAccount(Guid id, CancellationToken ct) => ExecuteAsync(async () => Ok(await _service.GetAccountAsync(Identity, id, ct)));
        [HttpPut("accounts/{id:guid}")]
        public Task<IActionResult> UpdateAccount(Guid id, [FromBody] AdminUpdateAccountRequest request, CancellationToken ct) => ExecuteAsync(async () => Ok(await _service.UpdateAccountAsync(Identity, id, request, ct)));
        [HttpPut("accounts/{id:guid}/profile")]
        public Task<IActionResult> UpdateProfile(Guid id, [FromBody] UpdateProfileRequest request, CancellationToken ct) => ExecuteAsync(async () => Ok(await _service.UpdateProfileAsync(Identity, id, request, ct)));
        [HttpPost("accounts/{id:guid}/reset-password")]
        public Task<IActionResult> ResetPassword(Guid id, [FromBody] AdminResetPasswordRequest request, CancellationToken ct) => ExecuteAsync(async () => { await _service.ResetPasswordAsync(Identity, id, request, ct); return NoContent(); });
        [HttpDelete("accounts/{id:guid}")]
        public Task<IActionResult> DeleteAccount(Guid id, CancellationToken ct) => ExecuteAsync(async () => { await _service.DeleteAccountAsync(Identity, id, ct); return NoContent(); });
        [HttpGet("audit")]
        public Task<IActionResult> GetAudit(CancellationToken ct) => ExecuteAsync(async () => Ok(await _service.GetAuditAsync(Identity, ct)));
        private async Task<IActionResult> ExecuteAsync(Func<Task<IActionResult>> action)
        {
            try { return await action(); }
            catch (UnauthorizedAccessException) { return Forbid(); }
            catch (ValidationException exception) { return Problem(statusCode: 400, title: "Admin request could not be completed.", detail: exception.Message); }
            catch (KeyNotFoundException exception) { return Problem(statusCode: 404, title: "Account not found.", detail: exception.Message); }
            catch (DbUpdateConcurrencyException) { return Problem(statusCode: 409, title: "Data changed.", detail: "Reload this account and try again."); }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException sql && (sql.Number == 2601 || sql.Number == 2627 || sql.Number == 547))
            { return Problem(statusCode: 409, title: "Account update conflict.", detail: "Another account or related record conflicts with this change. Reload and try again."); }
        }
    }
}