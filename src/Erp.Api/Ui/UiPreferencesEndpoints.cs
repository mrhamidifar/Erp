using System.Security.Claims;
using Erp.Api.Security;
using Erp.Application.Ui;
using Erp.Contracts.Ui;

namespace Erp.Api.Ui;

public static class UiPreferencesEndpoints
{
    public static void MapUiPreferencesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/ui").WithTags("UiPreferences");
        group.RequireAuthorization();

        var views = group.MapGroup("/grid-views");
        views.MapGet("", async (ClaimsPrincipal principal, IUiPreferencesStore store, CancellationToken ct, string? gridKey = null) =>
            principal.UserId() is { } userId
                ? Results.Ok(await store.ListGridViewsAsync(userId, gridKey, ct))
                : Results.Unauthorized());
        views.MapPost("", async (ClaimsPrincipal principal, SaveUiGridViewRequest request, IUiPreferencesStore store, CancellationToken ct) =>
        {
            if (principal.UserId() is not { } userId) return Results.Unauthorized();
            try { return Results.Ok(await store.SaveGridViewAsync(userId, request, ct)); }
            catch (UiPreferenceValidationException e) { return Error(e.Message); }
        });
        views.MapDelete("/{id:int}", async (ClaimsPrincipal principal, int id, IUiPreferencesStore store, CancellationToken ct) =>
        {
            if (principal.UserId() is not { } userId) return Results.Unauthorized();
            return await store.DeleteGridViewAsync(userId, id, ct) ? Results.NoContent() : Results.NotFound();
        });

        var pins = group.MapGroup("/pins");
        pins.MapGet("", async (ClaimsPrincipal principal, IUiPreferencesStore store, CancellationToken ct) =>
            principal.UserId() is { } userId
                ? Results.Ok(await store.ListPinsAsync(userId, ct))
                : Results.Unauthorized());
        pins.MapPost("", async (ClaimsPrincipal principal, PinUiRecordRequest request, IUiPreferencesStore store, CancellationToken ct) =>
        {
            if (principal.UserId() is not { } userId) return Results.Unauthorized();
            try { return Results.Ok(await store.PinAsync(userId, request, ct)); }
            catch (UiPreferenceValidationException e) { return Error(e.Message); }
        });
        pins.MapDelete("/{id:int}", async (ClaimsPrincipal principal, int id, IUiPreferencesStore store, CancellationToken ct) =>
        {
            if (principal.UserId() is not { } userId) return Results.Unauthorized();
            return await store.UnpinAsync(userId, id, ct) ? Results.NoContent() : Results.NotFound();
        });
    }

    private static IResult Error(string message) =>
        Results.Json(new { code = "ui_preference_validation", message }, statusCode: StatusCodes.Status400BadRequest);
}
