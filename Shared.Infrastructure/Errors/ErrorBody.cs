using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using DomainError = Shared.Domain.Primitives.Error;

namespace Shared.Infrastructure.Errors;

/// <summary>
/// The body of an error answer. Every error has <c>error</c> (English text) and <c>code</c>, which never
/// changes: apps translate the code, not the text.
/// </summary>
public sealed record ErrorBody(string Error, string Code)
{
    public const string ValidationCode = "Validation.Failed";

    public static ErrorBody From(DomainError error) => new(error.Description, error.Code);

    /// <summary>For answers the framework produces itself (401, 403, unknown address, 429 and so on).</summary>
    public static ErrorBody ForStatus(int status) => status switch
    {
        400 => new("The request is not valid.", "Request.Invalid"),
        401 => new("Sign in again.", "Auth.Unauthorized"),
        403 => new("You do not have permission to do that.", "Auth.Forbidden"),
        404 => new("Not found.", "Request.NotFound"),
        405 => new("That method is not allowed here.", "Request.MethodNotAllowed"),
        415 => new("The content type is not supported.", "Request.UnsupportedContent"),
        429 => new("Too many attempts. Wait a minute and try again.", "Request.TooMany"),
        >= 500 => new("Something went wrong.", "Server.Error"),
        _ => new("The request failed.", "Request.Failed")
    };
}

public static class ErrorFormatExtensions
{
    /// <summary>Field validation answers keep their shape and gain <c>error</c> and <c>code</c>.</summary>
    public static IServiceCollection AddApiErrorFormat(this IServiceCollection services)
        => services.Configure<ApiBehaviorOptions>(options =>
        {
            // Empty NotFound() / Unauthorized() results get their body from UseApiErrorBodies instead.
            options.SuppressMapClientErrors = true;
            options.InvalidModelStateResponseFactory = context =>
            {
                var problem = context.HttpContext.RequestServices
                    .GetRequiredService<ProblemDetailsFactory>()
                    .CreateValidationProblemDetails(context.HttpContext, context.ModelState, StatusCodes.Status400BadRequest);

                problem.Extensions["error"] = problem.Errors.SelectMany(e => e.Value).FirstOrDefault() ?? problem.Title;
                problem.Extensions["code"]  = ErrorBody.ValidationCode;

                return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
            };
        });

    /// <summary>Gives a body to every error answer that would otherwise be empty.</summary>
    public static IApplicationBuilder UseApiErrorBodies(this IApplicationBuilder app)
        => app.UseStatusCodePages(context =>
        {
            var response = context.HttpContext.Response;
            var body     = ErrorBody.ForStatus(response.StatusCode);

            return response.WriteAsJsonAsync(new { status = response.StatusCode, error = body.Error, code = body.Code });
        });
}
