using DeliveryApp.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace DeliveryApp.API.ExceptionHandlers
{
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;   

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            // 1. Определяем HTTP-статус, заголовок и безопасное сообщение для клиента
            var(statusCode, title, detail) = exception switch
            {
                KeyNotFoundException => (
                    StatusCodes.Status404NotFound,
                    "Not Found",
                    exception.Message),

                UnauthorizedAccessException => (
                    StatusCodes.Status403Forbidden,
                    "Forbidden",
                    exception.Message),

                ConcurrencyException => (
                    StatusCodes.Status409Conflict,
                    "Conflict",
                    exception.Message),

                InvalidOperationException or ArgumentException => (
                    StatusCodes.Status400BadRequest,
                    "Bad Request",
                    exception.Message),

                // Для всех неизвестных ошибок (500) НИКОГДА не отдаём exception.Message наружу!
                _ => (
                    StatusCodes.Status500InternalServerError,
                    "Internal Server Error",
                    "An unexpected error occurred. Please try again later.")
            };

            // 2. Логируем: 500 — как Error (со stack trace), ожидаемые бизнес-ошибки — как Warning
            if (statusCode == StatusCodes.Status500InternalServerError)
            {
                _logger.LogError(exception, "Unhandled exception on {Method} {Path}",
                    httpContext.Request.Method, httpContext.Request.Path);
            }
            else
            {
                _logger.LogWarning("Handled {ExceptionType} ({StatusCode}) on {Method} {Path}: {Message}",
                    exception.GetType().Name, statusCode,
                    httpContext.Request.Method, httpContext.Request.Path, exception.Message);
            }

            // 3. Формируем стандартный ответ RFC 7807 (ProblemDetails)
            var problemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = httpContext.Request.Path
            };

            httpContext.Response.StatusCode = statusCode;
            await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

            // 4. true = ошибка полностью обработана
            return true;
        }
    }
}
