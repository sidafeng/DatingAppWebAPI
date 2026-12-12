namespace DatingWebAPI.Contracts
{
    public class AdminAuditResponse
    {
        public Guid ActorAccountId { get; set; }
        public Guid TargetAccountId { get; set; }
        public string Action { get; set; } = string.Empty;
        public DateTimeOffset CreatedAtUtc { get; set; }
    }
}
