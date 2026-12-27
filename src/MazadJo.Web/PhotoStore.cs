namespace MazadJo.Web;

public static class PhotoStore
{
    const int MaxBytes = 5 * 1024 * 1024;

    // Trust the file's first bytes, not its name or declared content type.
    static string? Extension(IFormFile file)
    {
        var h = new byte[12];
        using var s = file.OpenReadStream();
        if (s.ReadAtLeast(h, 12, false) < 12) return null;
        if (h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF) return ".jpg";
        if (h.AsSpan(0, 4).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47 })) return ".png";
        return h.AsSpan(0, 4).SequenceEqual("RIFF"u8) && h.AsSpan(8, 4).SequenceEqual("WEBP"u8) ? ".webp" : null;
    }

    public static string? Validate(List<IFormFile> files) =>
        files.Count > 8 ? "Upload up to 8 photos."
        : files.Any(f => f.Length > MaxBytes || Extension(f) is null) ? "Each photo must be a JPG, PNG or WebP of 5 MB or less."
        : null;

    public static async Task<List<string>> SaveAsync(List<IFormFile> files, string webRoot)
    {
        Directory.CreateDirectory(Path.Combine(webRoot, "uploads"));
        var urls = new List<string>();
        foreach (var file in files)
        {
            var url = $"/uploads/{Guid.NewGuid():N}{Extension(file)}";
            await using var target = File.Create(Path.Combine(webRoot, url.TrimStart('/')));
            await file.CopyToAsync(target);
            urls.Add(url);
        }
        return urls;
    }

    public static void Delete(IEnumerable<string> urls, string webRoot)
    {
        foreach (var url in urls) File.Delete(Path.Combine(webRoot, url.TrimStart('/')));
    }
}
