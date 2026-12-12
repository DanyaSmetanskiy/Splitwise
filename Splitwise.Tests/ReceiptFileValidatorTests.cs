using Splitwise.BLL.Exceptions;
using Splitwise.BLL.Services;

namespace Splitwise.Tests;

public class ReceiptFileValidatorTests
{
    private const long Max = 5 * 1024 * 1024;

    public static byte[] Jpeg() => new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46, 0, 1, 1, 1 };

    public static byte[] Png() => new byte[]
        { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D, 0x49, 0x48, 0x44, 0x52 };

    public static byte[] WebP() => new byte[]
        { 0x52, 0x49, 0x46, 0x46, 0x24, 0, 0, 0, 0x57, 0x45, 0x42, 0x50, 0x56, 0x50, 0x38, 0x20 };

    private static Task<ValidatedReceipt> Validate(byte[] data, string? name, long? length = null)
    {
        var stream = new MemoryStream(data);
        return ReceiptFileValidator.ValidateAsync(stream, length ?? data.Length, name, Max);
    }

    [Fact]
    public async Task Jpeg_IsAccepted()
    {
        var r = await Validate(Jpeg(), "check.jpg");
        Assert.Equal("image/jpeg", r.ContentType);
        Assert.Equal("jpg", r.Extension);
    }

    [Fact]
    public async Task Png_IsAccepted()
    {
        var r = await Validate(Png(), "check.png");
        Assert.Equal("image/png", r.ContentType);
        Assert.Equal("png", r.Extension);
    }

    [Fact]
    public async Task WebP_IsAccepted()
    {
        var r = await Validate(WebP(), "check.webp");
        Assert.Equal("image/webp", r.ContentType);
        Assert.Equal("webp", r.Extension);
    }

    [Fact]
    public async Task ValidFile_RewindsStream()
    {
        var stream = new MemoryStream(Jpeg());

        await ReceiptFileValidator.ValidateAsync(stream, stream.Length, "a.jpg", Max);

        Assert.Equal(0, stream.Position);
    }

    [Fact]
    public async Task NullStream_Rejected() =>
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            ReceiptFileValidator.ValidateAsync(null, 0, "a.jpg", Max));

    [Fact]
    public async Task EmptyFile_Rejected() =>
        await Assert.ThrowsAsync<BusinessRuleException>(() => Validate(Array.Empty<byte>(), "a.jpg"));

    [Fact]
    public async Task TooLargeFile_Rejected() =>
        await Assert.ThrowsAsync<BusinessRuleException>(() => Validate(Jpeg(), "a.jpg", Max + 1));

    [Fact]
    public async Task TextFileRenamedToJpg_Rejected() =>
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Validate("hello, this is plain text"u8.ToArray(), "evil.jpg"));

    [Fact]
    public async Task ExeRenamedToJpg_Rejected() =>
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Validate(new byte[] { 0x4D, 0x5A, 0x90, 0, 3, 0, 0, 0, 4, 0, 0, 0, 0xFF, 0xFF }, "evil.jpg"));

    [Fact]
    public async Task TooShortFile_Rejected() =>
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Validate(new byte[] { 0xFF, 0xD8, 0xFF }, "a.jpg"));

    [Theory]
    [InlineData("../../etc/passwd.jpg", "passwd.jpg")]
    [InlineData("C:\\Users\\me\\check.jpg", "check.jpg")]
    [InlineData("folder/check.jpg", "check.jpg")]
    [InlineData("", "receipt.jpg")]
    [InlineData(null, "receipt.jpg")]
    public void SanitizeFileName_StripsPath(string? input, string expected) =>
        Assert.Equal(expected, ReceiptFileValidator.SanitizeFileName(input, "jpg"));

    [Fact]
    public void SanitizeFileName_LimitsLength() =>
        Assert.Equal(100, ReceiptFileValidator.SanitizeFileName(new string('a', 300) + ".jpg", "jpg").Length);
}
