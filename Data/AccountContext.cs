
using Microsoft.EntityFrameworkCore;
using DatingWebAPI.Models;

namespace DatingWebAPI.Data
{
    public class AccountContext : DbContext
    {
        public DbSet<ActivityEntry> ActivityEntries { get; set; }
        public DbSet<Account> Accounts { get; set; }
        public DbSet<AdminAuditLog> AdminAuditLogs { get; set; }
        public DbSet<Profile> Profiles { get; set; }
        public DbSet<Interest> Interests { get; set; }
        public DbSet<ProfileInterest> ProfileInterests { get; set; }
        public DbSet<ProfilePrompt> ProfilePrompts { get; set; }
        public DbSet<ProfilePhoto> ProfilePhotos { get; set; }
        public DbSet<ProfileLike> ProfileLikes { get; set; }
        public DbSet<Match> Matches { get; set; }
        public DbSet<AccountBlock> AccountBlocks { get; set; }
        public DbSet<Conversation> Conversations { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<ProfileGenderPreference> ProfileGenderPreferences { get; set; }
        public AccountContext(DbContextOptions<AccountContext> options) : base(options)
        {

        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<ActivityEntry>().HasOne(entry => entry.Account).WithMany().HasForeignKey(entry => entry.AccountId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<ActivityEntry>().HasOne(entry => entry.RelatedAccount).WithMany().HasForeignKey(entry => entry.RelatedAccountId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<ActivityEntry>().HasIndex(entry => new { entry.AccountId, entry.OccurredAtUtc, entry.ActivityEntryId });
            modelBuilder.Entity<ActivityEntry>().HasIndex(entry => new { entry.AccountId, entry.Kind, entry.SourceId, entry.RelatedAccountId }).IsUnique();
            modelBuilder.Entity<ProfilePrompt>().HasKey(prompt => new { prompt.AccountId, prompt.Question });
            modelBuilder.Entity<ProfilePrompt>().HasOne(prompt => prompt.Profile).WithMany(profile => profile.Prompts).HasForeignKey(prompt => prompt.AccountId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<Account>().HasIndex(account => account.IsAdmin).IsUnique().HasFilter("[IsAdmin] = 1");
            modelBuilder.Entity<AdminAuditLog>().HasIndex(log => new { log.CreatedAtUtc, log.AdminAuditLogId });

            modelBuilder.Entity<Account>().HasIndex(account => account.NormalizedEmail).IsUnique();
            modelBuilder.Entity<Account>().Property(account => account.CreatedAtUtc).HasDefaultValueSql("TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00')");
            modelBuilder.Entity<Profile>().HasOne(profile => profile.Account).WithOne().HasForeignKey<Profile>(profile => profile.AccountId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<Profile>().Property(profile => profile.IsDiscoveryPaused).HasDefaultValue(true);
            modelBuilder.Entity<Profile>().Property(profile => profile.Location).HasColumnType("geography");
            modelBuilder.Entity<Interest>().HasIndex(interest => interest.Name).IsUnique();
            modelBuilder.Entity<ProfileInterest>().HasKey(selection => new { selection.AccountId, selection.InterestId });
            modelBuilder.Entity<ProfileInterest>().HasOne(selection => selection.Profile).WithMany(profile => profile.ProfileInterests).HasForeignKey(selection => selection.AccountId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<ProfileInterest>().HasOne(selection => selection.Interest).WithMany(interest => interest.ProfileInterests).HasForeignKey(selection => selection.InterestId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<ProfilePhoto>().HasOne(photo => photo.Profile).WithMany(profile => profile.Photos).HasForeignKey(photo => photo.AccountId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<ProfilePhoto>().HasIndex(photo => photo.AccountId).IsUnique().HasFilter("[IsPrimary] = 1");
            modelBuilder.Entity<ProfileGenderPreference>().HasKey(preference => new {preference.AccountId, preference.Gender });
            modelBuilder.Entity<ProfileGenderPreference>().HasOne(preference => preference.Profile).WithMany(profile => profile.GenderPreferences).HasForeignKey(preference => preference.AccountId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<ProfileLike>().HasKey(like => new { like.FromAccountId, like.ToAccountId});
            modelBuilder.Entity<ProfileLike>().HasOne(like => like.FromAccount).WithMany().HasForeignKey(like => like.FromAccountId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<ProfileLike>().HasOne(like => like.ToAccount).WithMany().HasForeignKey(like => like.ToAccountId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Match>().HasOne(match => match.Account1).WithMany().HasForeignKey(match => match.Account1Id).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Match>().HasOne(match => match.Account2).WithMany().HasForeignKey(match => match.Account2Id).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Match>().HasIndex(match => new { match.Account1Id, match.Account2Id }).IsUnique();
            modelBuilder.Entity<ProfileLike>().ToTable(table => table.HasCheckConstraint("CK_ProfileLikes_DifferentAccounts", "[FromAccountId] <> [ToAccountId]"));
            modelBuilder.Entity<Match>().ToTable(table => table.HasCheckConstraint("CK_Matches_DifferentAccounts", "[Account1Id] <> [Account2Id]"));
            modelBuilder.Entity<AccountBlock>().HasKey(block => new { block.BlockerAccountId, block.BlockedAccountId });
            modelBuilder.Entity<AccountBlock>().HasOne(block => block.BlockerAccount).WithMany().HasForeignKey(block => block.BlockerAccountId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<AccountBlock>().HasOne(block => block.BlockedAccount).WithMany().HasForeignKey(block => block.BlockedAccountId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<AccountBlock>().ToTable(table => table.HasCheckConstraint("CK_AccountBlocks_DifferentAccounts", "[BlockerAccountId] <> [BlockedAccountId]"));
            modelBuilder.Entity<Conversation>().HasOne(conversation => conversation.Match).WithOne().HasForeignKey<Conversation>(conversation => conversation.MatchId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Conversation>().HasOne(conversation => conversation.Account1).WithMany().HasForeignKey(conversation => conversation.Account1Id).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Conversation>().HasOne(conversation => conversation.Account2).WithMany().HasForeignKey(conversation => conversation.Account2Id).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Conversation>().HasIndex(conversation => new { conversation.Account1Id, conversation.Account2Id }).IsUnique().HasFilter("[Account1Id] IS NOT NULL AND [Account2Id] IS NOT NULL");
            modelBuilder.Entity<Conversation>().ToTable(table => table.HasCheckConstraint("CK_Conversations_DifferentAccounts", "[Account1Id] IS NULL OR [Account2Id] IS NULL OR [Account1Id] <> [Account2Id]"));
            modelBuilder.Entity<Message>().HasOne(message => message.Conversation).WithMany().HasForeignKey(message => message.ConversationId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Message>().HasOne(message => message.SenderAccount).WithMany().HasForeignKey(message => message.SenderAccountId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Message>().HasIndex(message => new { message.ConversationId, message.SentAtUtc, message.MessageId });

        }

    }
}
