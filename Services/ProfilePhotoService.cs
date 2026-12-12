using System.ComponentModel.DataAnnotations;
using System.Data;
using DatingWebAPI.Contracts;
using DatingWebAPI.Data;
using DatingWebAPI.Models;
using DatingWebAPI.Security;
using Microsoft.EntityFrameworkCore;
namespace DatingWebAPI.Services
{
    public class ProfilePhotoService
    {
        public const int MaxBytes = 5 * 1024 * 1024;
        public const int MaxPhotos = 6;
        private readonly AccountContext _context;
        public ProfilePhotoService(AccountContext context) { _context = context; }
        private async Task WriteAsync(string identity, Func<Guid, Task> action, CancellationToken ct)
        {
            await _context.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
                var owner = await _context.Accounts.Where(a => a.IdentityProviderUserId == identity).Select(a => new { a.AccountId, a.IsAdmin }).SingleOrDefaultAsync(ct)
                    ?? throw new KeyNotFoundException("Your account was not found.");
                if (owner.IsAdmin) throw new ValidationException("The administrator does not have a dating profile.");
                await action(owner.AccountId);
                await _context.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            });
        }
        private sealed class PhotoMetadata
        {
            public Guid PhotoId { get; set; }
            public bool IsPrimary { get; set; }
            public int SortOrder { get; set; }
            public bool HasUploadedImage { get; set; }
            public string StorageKey { get; set; } = string.Empty;
        }
        private Task<List<PhotoMetadata>> MetadataAsync(Guid accountId, CancellationToken ct) => _context.ProfilePhotos.AsNoTracking().Where(p => p.AccountId == accountId).OrderBy(p => p.SortOrder).ThenBy(p => p.ProfilePhotoId)
            .Select(p => new PhotoMetadata { PhotoId = p.ProfilePhotoId, IsPrimary = p.IsPrimary, SortOrder = p.SortOrder, HasUploadedImage = p.ImageData != null, StorageKey = p.StorageKey }).ToListAsync(ct);
        public async Task UploadAsync(string identity, IFormFile file, CancellationToken ct)
        {
            if (file.Length <= 0 || file.Length > MaxBytes) throw new ValidationException("Choose a JPG or PNG photo up to 5 MB.");
            await using var input = file.OpenReadStream();
            using var buffer = new MemoryStream();
            await input.CopyToAsync(buffer, ct);
            if (buffer.Length > MaxBytes) throw new ValidationException("Choose a photo up to 5 MB.");
            byte[] normalized = PhotoImageNormalizer.Normalize(buffer.ToArray());
            if (normalized.Length > MaxBytes) throw new ValidationException("This photo is too large. Choose a smaller photo.");
            Guid operationPhotoId = Guid.NewGuid();
            await WriteAsync(identity, async accountId =>
            {
                var profile = await _context.Profiles.SingleOrDefaultAsync(p => p.AccountId == accountId, ct);
                if (profile is null) { profile = new Profile { AccountId = accountId, IsDiscoveryPaused = true }; _context.Profiles.Add(profile); }
                var photos = await MetadataAsync(accountId, ct);
                if (photos.Any(p => p.PhotoId == operationPhotoId && p.HasUploadedImage)) return;
                var placeholder = photos.Count == 1 && !photos[0].HasUploadedImage && photos[0].StorageKey.StartsWith("demo/") ? photos[0] : null;
                if (placeholder is null && photos.Count >= MaxPhotos) throw new ValidationException("You can upload up to six photos. Remove a photo before adding another.");
                var photo = new ProfilePhoto { ProfilePhotoId = placeholder?.PhotoId ?? operationPhotoId, AccountId = accountId, Profile = profile, IsPrimary = placeholder?.IsPrimary ?? photos.Count == 0, SortOrder = placeholder?.SortOrder ?? (photos.Count == 0 ? 0 : photos.Max(p => p.SortOrder) + 1), StorageKey = placeholder?.StorageKey ?? string.Empty };
                if (placeholder is null) _context.ProfilePhotos.Add(photo);
                else { operationPhotoId = placeholder.PhotoId; _context.ProfilePhotos.Attach(photo); }
                photo.ImageData = normalized; photo.ContentType = "image/jpeg";
                photo.StorageKey = $"uploads/{photo.ProfilePhotoId:N}.jpg";
            }, ct);
        }
        public Task SetPrimaryAsync(string identity, Guid photoId, CancellationToken ct) => WriteAsync(identity, async accountId =>
        {
            var photos = await MetadataAsync(accountId, ct);
            var target = photos.SingleOrDefault(p => p.PhotoId == photoId) ?? throw new KeyNotFoundException("Photo not found.");
            if (target.IsPrimary) return;
            await _context.ProfilePhotos.Where(p => p.AccountId == accountId && p.IsPrimary).ExecuteUpdateAsync(set => set.SetProperty(p => p.IsPrimary, false), ct);
            await _context.ProfilePhotos.Where(p => p.AccountId == accountId && p.ProfilePhotoId == photoId).ExecuteUpdateAsync(set => set.SetProperty(p => p.IsPrimary, true), ct);
        }, ct);
        public Task DeleteAsync(string identity, Guid photoId, CancellationToken ct) => WriteAsync(identity, async accountId =>
        {
            var photos = await MetadataAsync(accountId, ct);
            var target = photos.SingleOrDefault(p => p.PhotoId == photoId);
            if (target is null) return;
            await _context.ProfilePhotos.Where(p => p.AccountId == accountId && p.ProfilePhotoId == photoId).ExecuteDeleteAsync(ct);
            photos.Remove(target);
            if (photos.Count == 0)
                await _context.Profiles.Where(p => p.AccountId == accountId).ExecuteUpdateAsync(set => set.SetProperty(p => p.IsDiscoveryPaused, true), ct);
            else if (target.IsPrimary)
            {
                Guid next = photos[0].PhotoId;
                await _context.ProfilePhotos.Where(p => p.AccountId == accountId && p.ProfilePhotoId == next).ExecuteUpdateAsync(set => set.SetProperty(p => p.IsPrimary, true), ct);
            }
        }, ct);
        public Task ReorderAsync(string identity, PhotoOrderRequest request, CancellationToken ct) => WriteAsync(identity, async accountId =>
        {
            var photos = await MetadataAsync(accountId, ct);
            if (request.PhotoIds is null || request.PhotoIds.Count != photos.Count || request.PhotoIds.Distinct().Count() != photos.Count || request.PhotoIds.Any(id => photos.All(p => p.PhotoId != id)))
                throw new ValidationException("Send each of your photo IDs exactly once.");
            for (int index = 0; index < request.PhotoIds.Count; index++)
            {
                Guid id = request.PhotoIds[index];
                await _context.ProfilePhotos.Where(p => p.AccountId == accountId && p.ProfilePhotoId == id).ExecuteUpdateAsync(set => set.SetProperty(p => p.SortOrder, index), ct);
            }
        }, ct);
        public async Task<bool> CanViewAsync(string identity, Guid targetId, CancellationToken ct)
        {
            var viewer = await _context.Accounts.AsNoTracking().Where(a => a.IdentityProviderUserId == identity)
                .Select(a => new { a.AccountId, a.IdentityProviderUserId, a.IsAdmin }).SingleOrDefaultAsync(ct);
            if (viewer is null) return false;
            if (viewer.AccountId == targetId || AdminIdentity.IsAdministrator(viewer.AccountId, viewer.IdentityProviderUserId, viewer.IsAdmin)) return true;
            if (await _context.AccountBlocks.AnyAsync(b => (b.BlockerAccountId == viewer.AccountId && b.BlockedAccountId == targetId) || (b.BlockerAccountId == targetId && b.BlockedAccountId == viewer.AccountId), ct)) return false;
            return await _context.Profiles.AnyAsync(p => p.AccountId == targetId && !p.IsDiscoveryPaused && !p.Account.IsAdmin, ct)
                || await _context.Matches.AnyAsync(m => !m.EndedAtUtc.HasValue && ((m.Account1Id == viewer.AccountId && m.Account2Id == targetId) || (m.Account2Id == viewer.AccountId && m.Account1Id == targetId)), ct);
        }
        public async Task<List<ProfilePhotoSummary>?> GetGalleryAsync(string identity, Guid targetId, CancellationToken ct)
        {
            if (!await CanViewAsync(identity, targetId, ct)) return null;
            return await _context.ProfilePhotos.AsNoTracking().Where(p => p.AccountId == targetId).OrderBy(p => p.SortOrder).ThenBy(p => p.ProfilePhotoId)
                .Select(p => new ProfilePhotoSummary { PhotoId = p.ProfilePhotoId, IsPrimary = p.IsPrimary, SortOrder = p.SortOrder, HasUploadedImage = p.ImageData != null }).ToListAsync(ct);
        }
        public async Task<byte[]?> ReadAsync(string identity, Guid targetId, CancellationToken ct, Guid? photoId = null)
        {
            if (!await CanViewAsync(identity, targetId, ct)) return null;
            return await _context.ProfilePhotos.AsNoTracking().Where(p => p.AccountId == targetId && (photoId.HasValue ? p.ProfilePhotoId == photoId.Value : p.IsPrimary)).Select(p => p.ImageData).SingleOrDefaultAsync(ct);
        }
    }
}
