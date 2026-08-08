using Booknova.Application.Import;
using Booknova.Application.Import.Commands.ConfirmImport;
using Booknova.Application.Import.Commands.CreateImportSession;
using Booknova.Application.Import.Commands.RollbackImport;
using Booknova.Application.Import.Queries.GetImportSession;
using MediatR;

namespace Booknova.Api.Endpoints;

public static class ImportMigrationEndpoints
{
    public static WebApplication MapImportMigrationEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/import")
            .WithTags("Import")
            .RequireAuthorization();

        // Upload a CSV or JSON file for parsing/validation
        group.MapPost("/sessions", async (HttpRequest httpRequest, ISender sender) =>
        {
            if (!httpRequest.HasFormContentType)
                return Results.BadRequest("Multipart form data required.");

            var form = await httpRequest.ReadFormAsync();
            var file = form.Files.GetFile("file");
            if (file is null || file.Length == 0)
                return Results.BadRequest("No file uploaded.");

            using var reader = new StreamReader(file.OpenReadStream());
            var content  = await reader.ReadToEndAsync();
            var fileName = file.FileName ?? "import.csv";

            var result = await sender.Send(new CreateImportSessionCommand(fileName, content));
            return result.ToHttpResult();
        })
        .WithName("CreateImportSession")
        .DisableAntiforgery();

        // Get session details (rows, errors, warnings)
        group.MapGet("/sessions/{sessionId:guid}", async (Guid sessionId, ISender sender) =>
        {
            var result = await sender.Send(new GetImportSessionQuery(sessionId));
            return result.ToHttpResult();
        })
        .WithName("GetImportSession");

        // Confirm import — creates clients from valid rows
        group.MapPost("/sessions/{sessionId:guid}/confirm", async (Guid sessionId, ISender sender) =>
        {
            var result = await sender.Send(new ConfirmImportCommand(sessionId));
            return result.ToHttpResult();
        })
        .WithName("ConfirmImport");

        // Rollback import — deletes clients created in this session
        group.MapPost("/sessions/{sessionId:guid}/rollback", async (Guid sessionId, ISender sender) =>
        {
            var result = await sender.Send(new RollbackImportCommand(sessionId));
            return result.ToHttpResult();
        })
        .WithName("RollbackImport");

        return app;
    }
}
