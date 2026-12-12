using System.ComponentModel.DataAnnotations;
using DatingWebAPI.Services;
using DatingWebAPI.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace DatingWebAPI.Controllers
{
    [ApiController, Authorize, Route("api/profile-photos")]
    public class ProfilePhotosController : ControllerBase
    {
        private readonly ProfilePhotoService _photos;
        public ProfilePhotosController(ProfilePhotoService photos) { _photos = photos; }
        [HttpPost("me"), RequestSizeLimit(6 * 1024 * 1024), RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
        public async Task<IActionResult> Upload([FromForm] IFormFile file, CancellationToken ct)
        {
            try { await _photos.UploadAsync(User.FindFirst("oid")?.Value ?? string.Empty, file, ct); return NoContent(); }
            catch (ValidationException ex) { return Problem(statusCode: 400, title: "Photo could not be uploaded.", detail: ex.Message); }
            catch (KeyNotFoundException) { return NotFound(); }
            catch (DbUpdateException) { return Problem(statusCode: 409, title: "Photo changed.", detail: "Please retry your upload."); }
        }
        [HttpPut("me/{photoId:guid}/primary")]
        public Task<IActionResult> SetPrimary(Guid photoId, CancellationToken ct) => Edit(() => _photos.SetPrimaryAsync(User.FindFirst("oid")?.Value ?? string.Empty, photoId, ct));
        [HttpDelete("me/{photoId:guid}")]
        public Task<IActionResult> Delete(Guid photoId, CancellationToken ct) => Edit(() => _photos.DeleteAsync(User.FindFirst("oid")?.Value ?? string.Empty, photoId, ct));
        [HttpPut("me/order")]
        public Task<IActionResult> Reorder([FromBody] PhotoOrderRequest request, CancellationToken ct) => Edit(() => _photos.ReorderAsync(User.FindFirst("oid")?.Value ?? string.Empty, request, ct));
        private async Task<IActionResult> Edit(Func<Task> action)
        {
            try { await action(); return NoContent(); }
            catch (ValidationException ex) { return Problem(statusCode: 400, title: "Photo could not be changed.", detail: ex.Message); }
            catch (KeyNotFoundException) { return NotFound(); }
            catch (DbUpdateException) { return Problem(statusCode: 409, title: "Photos changed.", detail: "Reload your photos and try again."); }
        }
        [HttpGet("{accountId:guid}/gallery")]
        public async Task<IActionResult> Gallery(Guid accountId, CancellationToken ct)
        {
            var photos = await _photos.GetGalleryAsync(User.FindFirst("oid")?.Value ?? string.Empty, accountId, ct);
            return photos is null ? NotFound() : Ok(photos);
        }
        [HttpGet("{accountId:guid}/photos/{photoId:guid}")]
        public async Task<IActionResult> Photo(Guid accountId, Guid photoId, CancellationToken ct)
        {
            var data = await _photos.ReadAsync(User.FindFirst("oid")?.Value ?? string.Empty, accountId, ct, photoId);
            if (data is null) return NotFound();
            Response.Headers.CacheControl = "no-store"; Response.Headers.XContentTypeOptions = "nosniff";
            return File(data, "image/jpeg");
        }
        [HttpGet("{accountId:guid}")]
        public async Task<IActionResult> Get(Guid accountId, CancellationToken ct)
        {
            var data = await _photos.ReadAsync(User.FindFirst("oid")?.Value ?? string.Empty, accountId, ct);
            if (data is null) return NotFound();
            Response.Headers.CacheControl = "no-store";
            Response.Headers.XContentTypeOptions = "nosniff";
            return File(data, "image/jpeg");
        }
    }
}
