using Microsoft.EntityFrameworkCore;
using DatingWebAPI.Data;
using DatingWebAPI.Security;
using DatingWebAPI.Models;
using Microsoft.AspNetCore.Identity;
using DatingWebAPI.Services;
using DatingWebAPI.Development;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;

namespace DatingWebAPI

{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            bool useDemoAuthentication =
                builder.Configuration.GetValue<bool>("DemoAuthentication:Enabled");

            if (useDemoAuthentication && !builder.Environment.IsDevelopment())
            {
                throw new InvalidOperationException(
                    "Demo authentication is only allowed in Development.");
            }

            var connectionString = useDemoAuthentication
                ? "Server=(localdb)\\MSSQLLocalDB;Database=DatingApiDemo;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;"
                : builder.Configuration.GetConnectionString("AccountContext")
                    ?? throw new InvalidOperationException(
                        "Connection string 'AccountContext' not found.");

            if (useDemoAuthentication)
            {
                builder.WebHost.UseUrls("https://localhost:7289");
            }

            // Add services to the container.

            builder.Services.AddControllers();
            builder.Services.AddScoped<AccountService>();
            builder.Services.AddScoped<ActivityService>();
            builder.Services.AddScoped<AdminService>();
            builder.Services.AddTransient<IClaimsTransformation, CurrentAccountClaimsTransformation>();
            builder.Services.AddScoped<IPasswordHasher<Account>, PasswordHasher<Account>>();
			builder.Services.AddScoped<ProfileService>();
            builder.Services.AddScoped<ProfilePhotoService>();
            builder.Services.AddScoped<MemberProfileService>();
			builder.Services.AddScoped<InterestService>();
			builder.Services.AddScoped<LikeService>();
			builder.Services.AddScoped<BlockService>();
			builder.Services.AddScoped<MatchService>();
			builder.Services.AddScoped<DiscoveryService>();
			builder.Services.AddScoped<MessageService>();
            builder.Services.AddScoped<TokenService>();
			builder.Services.AddDbContext<AccountContext>(options => options.UseSqlServer(connectionString, sqlOptions => sqlOptions.EnableRetryOnFailure().UseNetTopologySuite()));
            builder.Services.AddProblemDetails();
            

            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi();

            builder.Services.AddAuthorization();

            builder.Services
                .AddAuthentication(BearerTokenDefaults.AuthenticationScheme)
                .AddBearerToken(options =>
                {
                    options.BearerTokenExpiration = TimeSpan.FromHours(1);
                });

            var app = builder.Build();

            if (args.Contains("--seed-admin"))
            {
                if (!useDemoAuthentication) throw new InvalidOperationException("Local demo mode is required to initialize the demo admin.");
                using var scope = app.Services.CreateScope();
                await DemoAdminInitializer.InitializeAsync(scope.ServiceProvider.GetRequiredService<AccountContext>(), scope.ServiceProvider.GetRequiredService<IPasswordHasher<Account>>());
                return;
            }

            if (args.Contains("--seed-demo"))
            {
                if (!useDemoAuthentication)
                {
                    throw new InvalidOperationException(
                        "Demo authentication must be enabled to initialize demo data.");
                }

                using var scope = app.Services.CreateScope();

                var context = scope.ServiceProvider
                    .GetRequiredService<AccountContext>();

                await DemoDataInitializer.InitializeAsync(
                    context, scope.ServiceProvider.GetRequiredService<IPasswordHasher<Account>>());

                app.Logger.LogInformation("Local demo data initialization completed.");

                return;
            }
            

			if (args.Contains("--seed-interests"))
			{
				using var scope = app.Services.CreateScope();

				var context = scope.ServiceProvider
					.GetRequiredService<AccountContext>();

				await InterestInitializer.InitializeAsync(context);

				app.Logger.LogInformation("Interest initialization completed.");

				return;
			}

			app.UseExceptionHandler();

			// Configure the HTTP request pipeline.
			if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            app.UseHttpsRedirection();

            app.UseAuthentication();

            // A revoked/deleted account is unauthenticated even if its token can still be decrypted.
            app.Use(async (context, next) =>
            {
                if (context.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                    && context.User.Identity?.IsAuthenticated != true)
                {
                    await context.ChallengeAsync(BearerTokenDefaults.AuthenticationScheme);
                    return;
                }
                await next(context);
            });

            app.UseAuthorization();


            app.MapControllers();

			await app.RunAsync();
		}
    }
}
