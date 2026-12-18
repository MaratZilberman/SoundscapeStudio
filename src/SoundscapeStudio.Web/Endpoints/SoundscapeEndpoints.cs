using SoundscapeStudio.Web.Domain;
using SoundscapeStudio.Web.Services;

namespace SoundscapeStudio.Web.Endpoints;

public static class SoundscapeEndpoints
{
    public static IEndpointRouteBuilder MapSoundscapeEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/presets")
            .WithTags("Soundscape Presets");

        group.MapGet("/", GetAllPresetsAsync)
            .WithName("GetAllPresets");

        group.MapGet("/{id}", GetPresetByIdAsync)
            .WithName("GetPresetById");

        group.MapPost("/", CreatePresetAsync)
            .WithName("CreatePreset");

        group.MapPut("/{id}", UpdatePresetAsync)
            .WithName("UpdatePreset");

        group.MapDelete("/{id}", DeletePresetAsync)
            .WithName("DeletePreset");

        return app;
    }

    private static async Task<IResult> GetAllPresetsAsync(
        IPresetService service,
        CancellationToken cancellationToken)
    {
        var presets = await service.GetAllAsync(cancellationToken);
        return TypedResults.Ok(presets);
    }

    private static async Task<IResult> GetPresetByIdAsync(
        string id,
        IPresetService service,
        CancellationToken cancellationToken)
    {
        var result = await service.GetByIdAsync(id, cancellationToken);
        return result.IsSuccess
            ? TypedResults.Ok(result.Value)
            : ToErrorResult(result);
    }

    private static async Task<IResult> CreatePresetAsync(
        CreatePresetRequest request,
        IPresetService service,
        CancellationToken cancellationToken)
    {
        var result = await service.CreateAsync(request, cancellationToken);
        return result.IsSuccess && result.Value is not null
            ? TypedResults.Created($"/api/presets/{Uri.EscapeDataString(result.Value.Id)}", result.Value)
            : ToErrorResult(result);
    }

    private static async Task<IResult> UpdatePresetAsync(
        string id,
        UpdatePresetRequest request,
        IPresetService service,
        CancellationToken cancellationToken)
    {
        var result = await service.UpdateAsync(id, request, cancellationToken);
        return result.IsSuccess
            ? TypedResults.Ok(result.Value)
            : ToErrorResult(result);
    }

    private static async Task<IResult> DeletePresetAsync(
        string id,
        IPresetService service,
        CancellationToken cancellationToken)
    {
        var result = await service.DeleteAsync(id, cancellationToken);
        return result.IsSuccess
            ? TypedResults.NoContent()
            : ToErrorResult(result);
    }

    private static IResult ToErrorResult<T>(ServiceResult<T> result) =>
        result.ErrorKind switch
        {
            ServiceErrorKind.NotFound => TypedResults.Problem(
                title: "Not Found",
                detail: result.ErrorMessage,
                statusCode: StatusCodes.Status404NotFound),
            ServiceErrorKind.Conflict => TypedResults.Problem(
                title: "Conflict",
                detail: result.ErrorMessage,
                statusCode: StatusCodes.Status409Conflict),
            ServiceErrorKind.Validation when result.ValidationErrors is { Count: > 0 } =>
                TypedResults.ValidationProblem(
                    result.ValidationErrors.ToDictionary(kvp => kvp.Key, kvp => kvp.Value),
                    detail: result.ErrorMessage),
            ServiceErrorKind.Validation => TypedResults.Problem(
                title: "Validation Error",
                detail: result.ErrorMessage,
                statusCode: StatusCodes.Status400BadRequest),
            _ => TypedResults.Problem(
                title: "Unexpected Error",
                statusCode: StatusCodes.Status500InternalServerError)
        };
}
