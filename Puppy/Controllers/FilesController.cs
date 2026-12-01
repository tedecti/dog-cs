using Microsoft.AspNetCore.Mvc;
using Puppy.Repositories.Interfaces;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace Puppy.Controllers;

[Route("api/[controller]/{fileName}")]
[ApiController]
public class FilesController : ControllerBase
{
    private readonly IWebHostEnvironment _environment;
    private readonly IFileRepository _fileRepo;

    public FilesController(IWebHostEnvironment environment, IFileRepository fileRepo)
    {
        _environment = environment;
        _fileRepo = fileRepo;
    }

    // GET
    [HttpGet]
    [ResponseCache(Duration = 604800)]
    public Task<IActionResult> Index(string fileName) => Resized(fileName, new Size(1080, 1440));

    [HttpGet("small")]
    [ResponseCache(Duration = 604800)]
    public Task<IActionResult> Small(string fileName) => Resized(fileName, new Size(150, 200));

    private async Task<IActionResult> Resized(string fileName, Size maxSize)
    {
        await using var imageStream = await _fileRepo.GetFile(fileName);
        if (imageStream is null)
            return NotFound();

        var original = new MemoryStream();
        await imageStream.CopyToAsync(original);
        original.Seek(0, SeekOrigin.Begin);

        try
        {
            using var image = Image.Load(original);
            image.Mutate(x => x.Resize(new ResizeOptions { Size = maxSize, Mode = ResizeMode.Max }));

            var compressed = new MemoryStream();
            image.Save(compressed, new WebpEncoder { Quality = 85 });
            compressed.Seek(0, SeekOrigin.Begin);
            return File(compressed, "image/webp");
        }
        catch (UnknownImageFormatException)
        {
            // ImageSharp can't decode some formats (e.g. HEIC from iPhones);
            // serve the file as is so clients that support it can still show it.
            original.Seek(0, SeekOrigin.Begin);
            return File(original, ContentTypeFor(fileName));
        }
    }

    private static string ContentTypeFor(string fileName) =>
        Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".heic" => "image/heic",
            ".heif" => "image/heif",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".gif" => "image/gif",
            _ => "application/octet-stream",
        };
}
