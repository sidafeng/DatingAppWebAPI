using DatingWebAPI.Data;
using DatingWebAPI.Models;
using DatingWebAPI.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
namespace DatingWebAPI.Development
{
    public static class DemoAdminInitializer
    {
        public static async Task InitializeAsync(AccountContext context, IPasswordHasher<Account> hasher, CancellationToken ct = default)
        {
            var connection = new SqlConnectionStringBuilder(context.Database.GetConnectionString());
            if (!string.Equals(connection.DataSource, "(localdb)\\MSSQLLocalDB", StringComparison.OrdinalIgnoreCase) || connection.InitialCatalog != "DatingApiDemo")
                throw new InvalidOperationException("The predefined demo administrator can only be initialized in local DatingApiDemo.");
            var existing = await context.Accounts.SingleOrDefaultAsync(a => a.AccountId == AdminIdentity.AccountId || a.NormalizedEmail == "ADMIN@EXAMPLE.COM" || a.IdentityProviderUserId == AdminIdentity.ProviderId, ct);
            if (existing is not null)
            {
                if (!AdminIdentity.IsAdministrator(existing)) throw new InvalidOperationException("The administrator identity conflicts with another account.");
                return;
            }
            if (await context.Accounts.AnyAsync(a => a.IsAdmin, ct)) throw new InvalidOperationException("An administrator already exists.");
            var account = new Account { AccountId = AdminIdentity.AccountId, IdentityProviderUserId = AdminIdentity.ProviderId, FirstName = "Admin", LastName = "Admin", Email = "admin@example.com", NormalizedEmail = "ADMIN@EXAMPLE.COM", DateOfBirth = new DateOnly(1990, 1, 1), IsAdmin = true };
            account.PasswordHash = hasher.HashPassword(account, "pass123");
            context.Accounts.Add(account);
            await context.SaveChangesAsync(ct);
        }
    }
}