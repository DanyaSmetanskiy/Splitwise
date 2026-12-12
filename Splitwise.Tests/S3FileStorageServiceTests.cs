using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using Moq;
using Splitwise.BLL.Exceptions;
using Splitwise.BLL.Services;

namespace Splitwise.Tests;

public class S3FileStorageServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private static StorageOptions Configured() => new()
    {
        ServiceUrl = "https://s3.example.test",
        Region = "eu-central-1",
        BucketName = "receipts-bucket",
        AccessKeyId = "key",
        SecretAccessKey = "secret",
        PresignedUrlMinutes = 15
    };

    private static S3FileStorageService Create(Mock<IAmazonS3> s3, StorageOptions options) =>
        new(new Lazy<IAmazonS3>(() => s3.Object), Options.Create(options), new FixedTimeProvider(Now));

    [Fact]
    public async Task Upload_BuildsPutRequest()
    {
        var s3 = new Mock<IAmazonS3>();
        PutObjectRequest? captured = null;
        s3.Setup(x => x.PutObjectAsync(It.IsAny<PutObjectRequest>(), It.IsAny<CancellationToken>()))
            .Callback<PutObjectRequest, CancellationToken>((r, _) => captured = r)
            .ReturnsAsync(new PutObjectResponse());
        using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

        await Create(s3, Configured()).UploadAsync("receipts/1/a.jpg", stream, "image/jpeg");

        Assert.NotNull(captured);
        Assert.Equal("receipts-bucket", captured!.BucketName);
        Assert.Equal("receipts/1/a.jpg", captured.Key);
        Assert.Equal("image/jpeg", captured.ContentType);
        Assert.Same(stream, captured.InputStream);
    }

    [Fact]
    public async Task Delete_BuildsDeleteRequest()
    {
        var s3 = new Mock<IAmazonS3>();
        DeleteObjectRequest? captured = null;
        s3.Setup(x => x.DeleteObjectAsync(It.IsAny<DeleteObjectRequest>(), It.IsAny<CancellationToken>()))
            .Callback<DeleteObjectRequest, CancellationToken>((r, _) => captured = r)
            .ReturnsAsync(new DeleteObjectResponse());

        await Create(s3, Configured()).DeleteAsync("receipts/1/a.jpg");

        Assert.Equal("receipts-bucket", captured!.BucketName);
        Assert.Equal("receipts/1/a.jpg", captured.Key);
    }

    [Fact]
    public async Task PresignedUrl_UsesTestTimeAndConfiguredLifetime()
    {
        var s3 = new Mock<IAmazonS3>();
        GetPreSignedUrlRequest? captured = null;
        s3.Setup(x => x.GetPreSignedURL(It.IsAny<GetPreSignedUrlRequest>()))
            .Callback<GetPreSignedUrlRequest>(r => captured = r)
            .Returns("https://s3.example.test/receipts-bucket/receipts/1/a.jpg?X-Amz-Signature=abc");

        var result = await Create(s3, Configured()).GetDownloadUrlAsync("receipts/1/a.jpg");

        Assert.Equal(Now.AddMinutes(15), result.ExpiresAt);
        Assert.Equal(Now.AddMinutes(15).UtcDateTime, captured!.Expires);
        Assert.Equal(HttpVerb.GET, captured.Verb);
        Assert.Equal("receipts-bucket", captured.BucketName);
        Assert.Equal("receipts/1/a.jpg", captured.Key);
        Assert.Contains("X-Amz-Signature", result.Url);
    }

    [Fact]
    public async Task S3Error_IsTranslatedTo503()
    {
        var s3 = new Mock<IAmazonS3>();
        s3.Setup(x => x.PutObjectAsync(It.IsAny<PutObjectRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new AmazonS3Exception("boom"));
        s3.Setup(x => x.DeleteObjectAsync(It.IsAny<DeleteObjectRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new AmazonS3Exception("boom"));
        var service = Create(s3, Configured());

        var up = await Assert.ThrowsAsync<StorageUnavailableException>(() =>
            service.UploadAsync("k", new MemoryStream(new byte[] { 1 }), "image/png"));
        await Assert.ThrowsAsync<StorageUnavailableException>(() => service.DeleteAsync("k"));

        Assert.Equal(503, up.StatusCode);
    }

    [Fact]
    public async Task EmptyConfiguration_Gives503_AndNeverCreatesClient()
    {
        var created = false;
        var service = new S3FileStorageService(
            new Lazy<IAmazonS3>(() => { created = true; return new Mock<IAmazonS3>().Object; }),
            Options.Create(new StorageOptions()),
            new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<StorageUnavailableException>(() =>
            service.UploadAsync("k", new MemoryStream(new byte[] { 1 }), "image/png"));
        await Assert.ThrowsAsync<StorageUnavailableException>(() => service.DeleteAsync("k"));
        await Assert.ThrowsAsync<StorageUnavailableException>(() => service.GetDownloadUrlAsync("k"));

        Assert.False(created);
    }
}
