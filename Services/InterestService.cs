using DatingWebAPI.Contracts;
using DatingWebAPI.Data;
using Microsoft.EntityFrameworkCore;

namespace DatingWebAPI.Services
{
    public class InterestService
    {
        private readonly AccountContext _context;

        public InterestService(AccountContext context)
        {
            _context = context;
        }

        public async Task<List<InterestResponse>> GetInterestsAsync(CancellationToken cancellationToken = default)

        {
            return await _context.Interests.AsNoTracking().OrderBy(interest => interest.Name).Select(interest => new InterestResponse
            {
                InterestId = interest.InterestId,
                Name = interest.Name
            }).ToListAsync(cancellationToken);

        }
    }
}
