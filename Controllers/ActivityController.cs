using DatingWebAPI.Contracts;
using DatingWebAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
namespace DatingWebAPI.Controllers
{
    [Authorize, ApiController, Route("api/activity")]
    public class ActivityController : ControllerBase
    {
        private readonly ActivityService _service;
        public ActivityController(ActivityService service) { _service = service; }
        [HttpGet]
        public async Task<ActionResult<List<ActivityResponse>>> Get([FromQuery] int page = 1, CancellationToken cancellationToken = default)
        {
            string? identity = User.FindFirst("oid")?.Value;
            if (string.IsNullOrWhiteSpace(identity)) return Forbid();
            try { return Ok(await _service.GetAsync(identity, page, cancellationToken)); }
            catch (ValidationException exception) { return Problem(statusCode: 400, title: "Invalid page request.", detail: exception.Message); }
            catch (KeyNotFoundException exception) { return Problem(statusCode: 404, title: "Account not found.", detail: exception.Message); }
        }
    }
}
