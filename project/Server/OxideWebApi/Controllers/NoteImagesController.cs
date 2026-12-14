using Microsoft.AspNetCore.Mvc;

namespace OxideWebApi.Controllers
{
    [Route("api/[controller]")]
    [IgnoreAntiforgeryToken]
    [ApiController]
    public class NoteImagesController(IWebHostEnvironment hostEnvironment) : ControllerBase
    {
        private readonly string _allowExtension = ".webp";
        private readonly string _contentType = "image/webp";
        private readonly string _serverWebDir = Path.Combine(hostEnvironment.WebRootPath, "noteImages");

        //[Authorize]
        [HttpPost("userid={userId}&imageId={imageId}")]
        public async Task<IActionResult> LoadImage(IFormFile image, Guid userId, Guid imageId)
        {
            if (image.Length == 0)
                return BadRequest("Файл пустой");

            var fileExtension = Path.GetExtension(image.FileName).ToLowerInvariant();

            if (!(fileExtension == _allowExtension))
                return BadRequest("Недопустимый формат");

            var safeName = $"{imageId}{fileExtension}";
            var userDir = Path.Combine(_serverWebDir, userId.ToString());
            Directory.CreateDirectory(userDir);

            var filePath = Path.Combine(userDir, safeName);
            await using var stream = System.IO.File.Create(filePath);
            await image.CopyToAsync(stream);

            return Ok(new
            {
                Messages = "Image Load Success",
                Url = $"/uploads/{safeName}",
                Statuscode = "OK 200"
            });
        }

        //[Authorize]
        [HttpGet("userid={userId}&imageId={imageId}")]
        public async Task<IActionResult> GetImage(Guid userId, Guid imageId)
        {
            var noteImageName = Path.GetFileName($"{imageId}{_allowExtension}");
            var filePath = Path.Combine(_serverWebDir, userId.ToString(), noteImageName);

            if (!System.IO.File.Exists(filePath))
                return NotFound();

            var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
            return File(stream, _contentType);
        }
    }
}
