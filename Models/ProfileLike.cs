namespace DatingWebAPI.Models
{
    public class ProfileLike
    {
        public Guid FromAccountId { get; set; }

        public Account FromAccount { get; set; } = null!;

        public Guid ToAccountId { get; set; }

        public Account ToAccount { get; set; } = null!;

        public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    }
}
