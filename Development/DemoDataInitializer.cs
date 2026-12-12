using DatingWebAPI.Data;
using Microsoft.AspNetCore.Identity;
using DatingWebAPI.Models;
using NetTopologySuite.Geometries;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DatingWebAPI.Development
{
    public static class DemoDataInitializer
    {
        public static async Task InitializeAsync(
            AccountContext context,
            IPasswordHasher<Account> passwordHasher,
            CancellationToken cancellationToken = default)
        {
            var connection = new SqlConnectionStringBuilder(
                context.Database.GetConnectionString());

            if (!string.Equals(
                    connection.DataSource,
                    "(localdb)\\MSSQLLocalDB",
                    StringComparison.OrdinalIgnoreCase)
                || !string.Equals(
                    connection.InitialCatalog,
                    "DatingApiDemo",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Demo data can only be created in the local DatingApiDemo database.");
            }

            if (await context.Accounts.AnyAsync(cancellationToken))
            {
                throw new InvalidOperationException(
                    "Demo initialization requires an empty account table.");
            }

            await InterestInitializer.InitializeAsync(context, cancellationToken);

            var users = new[]
            {
                (AccountId: DemoUsers.AlexAccountId,
                    Identity: DemoUsers.AlexIdentity,
                    Name: "Alex", Gender: Gender.Male),
                (AccountId: DemoUsers.SamAccountId,
                    Identity: DemoUsers.SamIdentity,
                    Name: "Sam", Gender: Gender.Female),
                (AccountId: DemoUsers.JordanAccountId,
                    Identity: DemoUsers.JordanIdentity,
                    Name: "Jordan", Gender: Gender.Female)
            };

            foreach (var user in users)
            {
                var account = new Account
                {
                    AccountId = user.AccountId,
                    IdentityProviderUserId = user.Identity,
                    FirstName = user.Name == "Alex" ? "Alexis" : user.Name,
                    LastName = user.Name switch { "Alex" => "Morgan", "Sam" => "Bennett", "Jordan" => "Reyes", _ => "Taylor" },
                    Email = $"{user.Name.ToLowerInvariant()}@example.com",
                    NormalizedEmail = $"{user.Name.ToUpperInvariant()}@EXAMPLE.COM",
                    DateOfBirth = new DateOnly(1995, 6, 15)
                };

                account.PasswordHash = passwordHasher.HashPassword(account, "pass123");

                var profile = new Profile
                {
                    AccountId = user.AccountId,
                    Account = account,
                    Bio = "Fictional profile for local testing.",
                    Gender = user.Gender,
                    PreferredMinAge = 18,
                    PreferredMaxAge = 60,
                    MaxDistanceKm = 100,
                    Latitude = 29.4241,
                    Longitude = -98.4936,
                    Location = new Point(-98.4936, 29.4241) { SRID = 4326 },
                    IsDiscoveryPaused = false
                };

                profile.GenderPreferences.Add(new ProfileGenderPreference
                {
                    AccountId = user.AccountId,
                    Gender = Gender.Male
                });

                profile.GenderPreferences.Add(new ProfileGenderPreference
                {
                    AccountId = user.AccountId,
                    Gender = Gender.Female
                });

                profile.Photos.Add(new ProfilePhoto
                {
                    AccountId = user.AccountId,
                    StorageKey = $"demo/{user.Name.ToLowerInvariant()}.jpg",
                    SortOrder = 0,
                    IsPrimary = true
                });

                context.Accounts.Add(account);
                context.Profiles.Add(profile);
            }

            await context.SaveChangesAsync(cancellationToken);
            await DemoAdminInitializer.InitializeAsync(context, passwordHasher, cancellationToken);
        }
    }
}
