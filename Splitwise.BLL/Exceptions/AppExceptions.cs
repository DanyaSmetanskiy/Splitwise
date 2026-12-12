namespace Splitwise.BLL.Exceptions;

// Базовий клас кастомних винятків: кожен знає свій HTTP-статус
public abstract class AppException : Exception
{
    public int StatusCode { get; }

    protected AppException(string message, int statusCode) : base(message)
    {
        StatusCode = statusCode;
    }
}

public class NotFoundException(string message) : AppException(message, 404);

public class ForbiddenException(string message) : AppException(message, 403);

public class ConflictException(string message) : AppException(message, 409);

public class BusinessRuleException(string message) : AppException(message, 400);

// НБУ (зовнішній API) не відповідає -> 503
public class ExchangeRateUnavailableException(string message) : AppException(message, 503);

// Файлове сховище (S3) не налаштоване або не відповідає -> 503
public class StorageUnavailableException(string message) : AppException(message, 503);

public class RequestValidationException : AppException
{
    public IDictionary<string, string[]> Errors { get; }

    public RequestValidationException(IDictionary<string, string[]> errors)
        : base("One or more validation errors occurred.", 400)
    {
        Errors = errors;
    }
}
