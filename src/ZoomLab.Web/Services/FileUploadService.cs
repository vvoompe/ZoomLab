using ZoomLab.Web.Models;

namespace ZoomLab.Web.Services;

public class FileUploadService(IWebHostEnvironment env)
{
    private static readonly long MaxSize = 20 * 1024 * 1024; // 20 MB

    public async Task<FileAttachment?> UploadAsync(IFormFile file)
    {
        if (file.Length == 0 || file.Length > MaxSize) return null;

        var uploads = Path.Combine(env.WebRootPath, "uploads");
        Directory.CreateDirectory(uploads);

        var ext = Path.GetExtension(file.FileName);
        var stored = $"{Guid.NewGuid():N}{ext}";
        var path = Path.Combine(uploads, stored);

        await using var stream = new FileStream(path, FileMode.Create);
        await file.CopyToAsync(stream);

        return new FileAttachment
        {
            FileName = file.FileName,
            StoredFileName = stored,
            ContentType = file.ContentType,
            FileSize = file.Length
        };
    }
}
