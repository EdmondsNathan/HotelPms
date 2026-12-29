using System.Text.Json;
using Microsoft.AspNetCore.Http.HttpResults;

namespace HotelPms.Api.Endpoints;

internal static class ApiProblems
{
    public static ValidationProblem Validation(IDictionary<string, string[]> errors) =>
        TypedResults.ValidationProblem(
            errors.ToDictionary(
                pair => string.Join('.', pair.Key.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName)),
                pair => pair.Value),
            title: "Validation failed",
            extensions: new Dictionary<string, object?> { ["code"] = "validation_failed" });

    public static ProblemHttpResult NotFound(string code, string detail) =>
        TypedResults.Problem(
            statusCode: StatusCodes.Status404NotFound,
            detail: detail,
            extensions: new Dictionary<string, object?> { ["code"] = code });

    public static ProblemHttpResult Conflict(string code, string detail) =>
        TypedResults.Problem(
            statusCode: StatusCodes.Status409Conflict,
            detail: detail,
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
