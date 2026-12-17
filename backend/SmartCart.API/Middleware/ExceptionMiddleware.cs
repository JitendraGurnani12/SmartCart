public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    // public async Task Invoke(HttpContext context)
    // {
    //     try
    //     {
    //         await _next(context);
    //     }
    //     catch (Exception ex)
    //     {
    //         _logger.LogError(ex, ex.Message);

    //         context.Response.ContentType = "application/json";

    //         switch (ex)
    //         {
    //             case KeyNotFoundException:
    //                 context.Response.StatusCode = StatusCodes.Status404NotFound;
    //                 break;

    //             case ArgumentException:
    //                 context.Response.StatusCode = StatusCodes.Status400BadRequest;
    //                 break;

    //             default:
    //                 context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    //                 break;
    //         }

    //         await context.Response.WriteAsJsonAsync(new ApiResponse<object>
    //         {
    //             Success = false,
    //             Message = ex.Message,
    //             Data = null
    //         });
    //     }
    // }
    public async Task Invoke(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            _logger.LogInformation("Request cancelled by client: {Path}", context.Request.Path);
        }
        catch (Exception ex)
        {
            if (context.Response.HasStarted)
            {
                _logger.LogError(ex, "Exception after response started: {Path}", context.Request.Path);
                throw;
            }

            var (status, message) = ex switch
            {
                NotFoundException or KeyNotFoundException
                    => (StatusCodes.Status404NotFound, ex.Message),
                BadRequestException or ArgumentException
                    => (StatusCodes.Status400BadRequest, ex.Message),
                ConflictException
                    => (StatusCodes.Status409Conflict, ex.Message),    
                UnauthorizedAccessException
                    => (StatusCodes.Status403Forbidden, "You are not allowed to perform this action."),
                _ => (StatusCodes.Status500InternalServerError,
                      "Something went wrong. Please try again later.")
            };

            if (status == StatusCodes.Status500InternalServerError)
                _logger.LogError(ex, "Unhandled exception on {Method} {Path}",
                    context.Request.Method, context.Request.Path);
            else
                _logger.LogWarning("{ExceptionType} on {Method} {Path}: {Message}",
                    ex.GetType().Name, context.Request.Method, context.Request.Path, ex.Message);

            context.Response.StatusCode = status;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new ApiResponse<object>
            {
                Success = false,
                Message = message,
                Data = null
            });
        }
    }
}