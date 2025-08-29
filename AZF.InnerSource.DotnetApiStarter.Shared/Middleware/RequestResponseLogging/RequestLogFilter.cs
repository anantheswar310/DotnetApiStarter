using System.Text;
using System.Text.Json;
using AZF.InnerSource.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;

namespace AZF.InnerSource.DotnetApiStarter.Shared.Middleware.RequestResponse
{
    public class RequestResponseLogFilter : IAsyncActionFilter
    {
        private readonly ILogger<RequestResponseLogFilter> _logger;
        private readonly ILoggingService _loggingService;

        public RequestResponseLogFilter(ILogger<RequestResponseLogFilter> logger, ILoggingService loggingService)
        {
            _logger = logger;
            _loggingService = loggingService;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var correlationId = Guid.NewGuid().ToString();

            // Log the request
            await LogRequest(context, correlationId);
            //await LogRequest(context.HttpContext, correlationId);

            // Execute the action
            var resultContext = await next();

            // Log the response
            if (resultContext.Result != null && resultContext.Result is Microsoft.AspNetCore.Mvc.ObjectResult)
            {
                await LogResponse(context.HttpContext, resultContext, correlationId);
            }
        }

        private async Task LogRequest(HttpContext context, string correlationId)
        {
            var request = context.Request;

            // Read request body
            string requestBody = string.Empty;
            if (request.Body.CanRead && request.ContentLength.GetValueOrDefault() > 0)
            {
                request.EnableBuffering();
                request.Body.Position = 0; // Ensure we're at the beginning

                using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
                requestBody = await reader.ReadToEndAsync();
                request.Body.Position = 0; // Reset for the next middleware
            }

            var requestLog = new
            {
                CorrelationId = correlationId,
                Method = request.Method,
                Path = request.Path.Value,
                QueryString = request.QueryString.Value,
                Headers = request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString()),
                Body = requestBody,
                ContentType = request.ContentType,
                ContentLength = request.ContentLength,
                Timestamp = DateTime.UtcNow
            };
            _loggingService.LogInfo($"Request Log - {correlationId}: {JsonSerializer.Serialize(requestLog, new JsonSerializerOptions { WriteIndented = true })}");
            _logger.LogInformation("HTTP Request: {RequestLog}", JsonSerializer.Serialize(requestLog, new JsonSerializerOptions { WriteIndented = true }));
            await Task.CompletedTask; // Ensure async method signature

        }

        private async Task LogRequest(ActionExecutingContext context, string correlationId)
        {
            var request = context.HttpContext.Request;

            // Get request body from action arguments if available
            var requestBody = GetRequestBodyFromActionArguments(context.ActionArguments);

            var requestLog = new
            {
                CorrelationId = correlationId,
                Method = request.Method,
                Path = request.Path.Value,
                QueryString = request.QueryString.Value,
                Headers = request.Headers
                    .Where(h => !IsSecuritySensitiveHeader(h.Key))
                    .ToDictionary(h => h.Key, h => h.Value.ToString()),
                Body = requestBody,
                ContentType = request.ContentType,
                ContentLength = request.ContentLength,
                ActionArguments = context.ActionArguments.Keys.ToList(),
                Timestamp = DateTime.UtcNow
            };

            _loggingService.LogInfo($"Request Log - {correlationId}: {JsonSerializer.Serialize(requestLog, new JsonSerializerOptions { WriteIndented = true })}");
            _logger.LogInformation("HTTP Request: {RequestLog}", JsonSerializer.Serialize(requestLog, new JsonSerializerOptions { WriteIndented = true }));
            await Task.CompletedTask; // Ensure async method signature
        }

        private object GetRequestBodyFromActionArguments(IDictionary<string, object?> actionArguments)
        {
            try
            {
                // Look for model/dto objects in action arguments (skip primitive types)
                var bodyObject = actionArguments.Values
                    .FirstOrDefault(arg => arg != null && !IsPrimitiveType(arg.GetType()));
                return bodyObject ?? string.Empty;
            }
            catch (Exception ex)
            {
                // If serialization fails, return error message instead of throwing
                return $"[Serialization Error: {ex.Message}]";
            }
        }

        private async Task<string> TryReadRequestBody(HttpRequest request)
        {
            try
            {
                if (request.ContentLength.GetValueOrDefault() > 0 && request.Body.CanSeek)
                {
                    var originalPosition = request.Body.Position;
                    request.Body.Seek(0, SeekOrigin.Begin);

                    using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
                    var body = await reader.ReadToEndAsync();

                    request.Body.Seek(originalPosition, SeekOrigin.Begin);
                    return body;
                }
            }
            catch (Exception ex)
            {
                return $"[Body Read Error: {ex.Message}]";
            }

            return string.Empty;
        }

        private static bool IsPrimitiveType(Type type)
        {
            return type.IsPrimitive || type == typeof(string) || type == typeof(decimal) ||
                   type == typeof(DateTime) || type == typeof(Guid) ||
                   (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>));
        }

        private static bool IsSecuritySensitiveHeader(string headerName)
        {
            var sensitiveHeaders = new[] { "authorization", "cookie", "x-api-key", "x-auth-token" };
            return sensitiveHeaders.Contains(headerName.ToLowerInvariant());
        }
        private async Task LogResponse(HttpContext context, ActionExecutedContext resultContext, string correlationId)
        {
            var response = context.Response;

            // Capture response body if possible
            string responseBody = string.Empty;
            if (resultContext == null || resultContext.Result == null)
            {
                // If resultContext is null, log a warning and return
                _logger.LogWarning("Response Log - {CorrelationId}: ResultContext is null", correlationId);
                return;
            }

            object bodyObject = resultContext.Result;

            if (resultContext.Result is ObjectResult objectResult)
            {
                bodyObject = objectResult.Value ?? string.Empty;
                responseBody = JsonSerializer.Serialize(objectResult.Value ?? string.Empty);
            }
            else if (resultContext.Result is ContentResult contentResult)
            {
                bodyObject = contentResult.Content ?? string.Empty;
                responseBody = contentResult.Content ?? string.Empty;
            }
            else if (resultContext.Result is JsonResult jsonResult)
            {
                bodyObject = jsonResult.Value ?? string.Empty;
                responseBody = JsonSerializer.Serialize(jsonResult.Value ?? string.Empty);
            }

            var responseLog = new
            {
                CorrelationId = correlationId,
                StatusCode = response.StatusCode,
                Headers = response.Headers.ToDictionary(h => h.Key, h => h.Value.ToString()),
                Body = bodyObject,
                ContentType = response.ContentType,
                ContentLength = response.ContentLength,
                Timestamp = DateTime.Now,
                Exception = resultContext.Exception?.Message,
                ExecutionTime = DateTime.Now - (context.Items["RequestStartTime"] as DateTime?) // Calculate actual execution time
            };

            var logLevel = response.StatusCode >= 400 ? LogLevel.Warning : LogLevel.Information;
            _loggingService.LogInfo($"Response Log - {correlationId}: {JsonSerializer.Serialize(responseLog, new JsonSerializerOptions { WriteIndented = true })}");
            _logger.Log(logLevel, "HTTP Response: {ResponseLog}", JsonSerializer.Serialize(responseLog, new JsonSerializerOptions { WriteIndented = true }));
            await Task.CompletedTask; // Ensure async method signature
        }
    }
}