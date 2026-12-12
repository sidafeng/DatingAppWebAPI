using DatingWebAPI.Models;
namespace DatingWebAPI.Security
{
    public static class AdminIdentity
    {
        public static readonly Guid AccountId = Guid.Parse("20000000-0000-0000-0000-000000000099");
        public const string ProviderId = "demo-admin";
        public static bool IsAdministrator(Account account) => IsAdministrator(account.AccountId, account.IdentityProviderUserId, account.IsAdmin);
        public static bool IsAdministrator(Guid accountId, string providerId, bool isAdmin) => isAdmin && accountId == AccountId && providerId == ProviderId;
    }
}
