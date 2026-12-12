namespace DatingWebAPI.Contracts
{
    public class AdminAccountListResponse
    {
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; } = 10;
        public List<AdminAccountResponse> Items { get; set; } = new();
    }
}
