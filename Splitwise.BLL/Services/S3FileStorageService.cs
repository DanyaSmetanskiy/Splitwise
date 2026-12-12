using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using Splitwise.BLL.Exceptions;
using Splitwise.BLL.Interfaces;

namespace Splitwise.BLL.Services;

internal static class S3ClientFactory
{
    public static IAmazonS3 Create(StorageOptions o)
    {
        if (!o.IsConfigured)
            throw new StorageUnavailableException("File storage is not configured.");

        var config = new AmazonS3Config
        {
            ServiceURL = o.ServiceUrl,
            ForcePathStyle = true,
            AuthenticationRegion = o.Region,
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
        };
        return new AmazonS3Client(new BasicAWSCredentials(o.AccessKeyId, o.SecretAccessKey), config);
    }
}

// Клієнт створюється ліниво: без S3-ключів застосунок стартує, а виклик сховища дає 503.
public class S3FileStorageService(Lazy<IAmazonS3> client, IOptions<StorageOptions> options, TimeProvider time)
    : IFileStorageService
{
    public async Task UploadAsync(string key, Stream content, string contentType, CancellationToken ct = default)
    {
        var bucket = RequireBucket();
        try
        {
            await client.Value.PutObjectAsync(new PutObjectRequest
            {
                BucketName = bucket,
                Key = key,
                InputStream = content,
                ContentType = contentType,
                AutoCloseStream = false
            }, ct);
        }
        catch (Exception ex) when (ex is not StorageUnavailableException && !ct.IsCancellationRequested)
        {
            throw Unavailable();
        }
    }

    public async Task DeleteAsync(string key, CancellationToken ct = default)
    {
        var bucket = RequireBucket();
        try
        {
            await client.Value.DeleteObjectAsync(new DeleteObjectRequest { BucketName = bucket, Key = key }, ct);
        }
        catch (Exception ex) when (ex is not StorageUnavailableException && !ct.IsCancellationRequested)
        {
            throw Unavailable();
        }
    }

    public Task<PresignedUrl> GetDownloadUrlAsync(string key, CancellationToken ct = default)
    {
        var bucket = RequireBucket();
        try
        {
            var expiresAt = time.GetUtcNow().AddMinutes(options.Value.PresignedUrlMinutes);
            var url = client.Value.GetPreSignedURL(new GetPreSignedUrlRequest
            {
                BucketName = bucket,
                Key = key,
                Verb = HttpVerb.GET,
                Expires = expiresAt.UtcDateTime
            });
            return Task.FromResult(new PresignedUrl(url, expiresAt));
        }
        catch (Exception ex) when (ex is not StorageUnavailableException)
        {
            throw Unavailable();
        }
    }

    private string RequireBucket()
    {
        if (!options.Value.IsConfigured)
            throw new StorageUnavailableException("File storage is not configured.");
        return options.Value.BucketName;
    }

    private static StorageUnavailableException Unavailable() =>
        new("The file storage is unavailable. Please try again later.");
}
