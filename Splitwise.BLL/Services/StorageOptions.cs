namespace Splitwise.BLL.Services;

// Секція "Storage": секрети лише в user-secrets / змінних середовища Render
public class StorageOptions
{
    public string ServiceUrl { get; set; } = "";
    public string Region { get; set; } = "";
    public string BucketName { get; set; } = "";
    public string AccessKeyId { get; set; } = "";
    public string SecretAccessKey { get; set; } = "";

    public long MaxFileSizeBytes { get; set; } = 5 * 1024 * 1024;
    public int PresignedUrlMinutes { get; set; } = 15;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ServiceUrl)
        && !string.IsNullOrWhiteSpace(Region)
        && !string.IsNullOrWhiteSpace(BucketName)
        && !string.IsNullOrWhiteSpace(AccessKeyId)
        && !string.IsNullOrWhiteSpace(SecretAccessKey);
}
