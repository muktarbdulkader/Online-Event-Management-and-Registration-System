namespace EventSystem.Api.Exceptions;

public abstract class AppException : Exception
{
    public int StatusCode { get; }
    public Dictionary<string, string[]> Errors { get; }

    protected AppException(string message, int statusCode, Dictionary<string, string[]>? errors = null)
        : base(message)
    {
        StatusCode = statusCode;
        Errors = errors ?? new Dictionary<string, string[]>();
    }
}

public class NotFoundException : AppException
{
    public NotFoundException(string message) : base(message, StatusCodes.Status404NotFound) { }
}

public class ValidationException : AppException
{
    public ValidationException(string message, Dictionary<string, string[]>? errors = null)
        : base(message, StatusCodes.Status400BadRequest, errors) { }

    public ValidationException(string field, string errorMessage)
        : base(errorMessage, StatusCodes.Status400BadRequest, new Dictionary<string, string[]> { [field] = new[] { errorMessage } }) { }
}

public class UnauthorizedException : AppException
{
    public UnauthorizedException(string message) : base(message, StatusCodes.Status401Unauthorized) { }
}

public class ForbiddenException : AppException
{
    public ForbiddenException(string message) : base(message, StatusCodes.Status403Forbidden) { }
}

public class ConflictException : AppException
{
    public ConflictException(string message, Dictionary<string, string[]>? errors = null)
        : base(message, StatusCodes.Status409Conflict, errors) { }
}

public class BusinessRuleException : AppException
{
    public BusinessRuleException(string message, int statusCode = StatusCodes.Status400BadRequest, Dictionary<string, string[]>? errors = null)
        : base(message, statusCode, errors) { }
}
