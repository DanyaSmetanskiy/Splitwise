using Splitwise.BLL.Exceptions;

namespace Splitwise.BLL.Services;

public record ValidatedReceipt(string ContentType, string Extension, string FileName);

// Перевірка файлу чека: розмір, справжній тип за magic bytes, очищення імені
public static class ReceiptFileValidator
{
    private const int HeaderLength = 12;

    public static async Task<ValidatedReceipt> ValidateAsync(
        Stream? content, long length, string? fileName, long maxBytes, CancellationToken ct = default)
    {
        if (content is null || length <= 0)
            throw new BusinessRuleException("File is required and must not be empty.");

        if (length > maxBytes)
            throw new BusinessRuleException(
                $"File is too large. Maximum size is {maxBytes / (1024 * 1024)} MB.");

        if (!content.CanSeek)
            throw new BusinessRuleException("File stream must be seekable.");

        content.Position = 0;
        var header = new byte[HeaderLength];
        var read = 0;
        while (read < HeaderLength)
        {
            var n = await content.ReadAsync(header.AsMemory(read, HeaderLength - read), ct);
            if (n == 0) break;
            read += n;
        }

        // ВАЖЛИВО: перемотуємо потік, інакше в сховище піде обрізаний файл
        content.Position = 0;

        if (read < HeaderLength)
            throw new BusinessRuleException("File is too short to be a valid image.");

        var (contentType, extension) = Detect(header)
            ?? throw new BusinessRuleException("Only JPEG, PNG and WebP images are allowed.");

        return new ValidatedReceipt(contentType, extension, SanitizeFileName(fileName, extension));
    }

    private static (string ContentType, string Extension)? Detect(byte[] h)
    {
        // JPEG: FF D8 FF
        if (h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF)
            return ("image/jpeg", "jpg");

        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47
            && h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A)
            return ("image/png", "png");

        // WebP: "RIFF" .... "WEBP"
        if (h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46
            && h[8] == 0x57 && h[9] == 0x45 && h[10] == 0x42 && h[11] == 0x50)
            return ("image/webp", "webp");

        return null;
    }

    // Прибираємо шлях і керівні символи, обмежуємо довжину
    public static string SanitizeFileName(string? name, string extension)
    {
        var n = (name ?? "").Replace('\\', '/');
        n = n[(n.LastIndexOf('/') + 1)..];
        n = new string(n.Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (n.Length > 100) n = n[..100];
        return n.Length == 0 ? $"receipt.{extension}" : n;
    }
}
