namespace DatingWebAPI.Contracts
{
    public class LikeProfileResponse
    {
        public Guid LikedAccountId { get; set; }

        public bool IsMatch { get; set; }

        public Guid? MatchId { get; set; }
    }
}
