using DatingWebAPI.Contracts;
using DatingWebAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DatingWebAPI.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class InterestsController : ControllerBase
    {
        private readonly InterestService _interestService;

        public InterestsController(InterestService interestService)
        {
            _interestService = interestService;
        }

        [HttpGet]
        public async Task<ActionResult<List<InterestResponse>>> GetInterests(CancellationToken cancellationToken)
        {
            var interests = await _interestService.GetInterestsAsync(cancellationToken);
            return Ok(interests);
        }

    }
}
