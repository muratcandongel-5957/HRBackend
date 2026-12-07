using System.Text.Json;
using Confluent.Kafka;
using HR.Infrastructure;
using HR.Infrastructure.Messaging;
using HR.Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<HRDbContext>().Database.MigrateAsync();
}

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = registration => registration.Tags.Contains("ready"),
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        await JsonSerializer.SerializeAsync(context.Response.Body, new
        {
            status = report.Status.ToString(),
            checks = report.Entries.ToDictionary(x => x.Key, x => x.Value.Status.ToString())
        }, cancellationToken: context.RequestAborted);
    }
});

// İş modülleri tanımlanana kadar yalnızca geliştirme ortamında altyapı testi.
if (app.Environment.IsDevelopment())
{
    var diagnostics = app.MapGroup("/api/diagnostics/messages").WithTags("Infrastructure diagnostics");

    diagnostics.MapPost("/", async (PublishProbeRequest request, ProbePublisher publisher, CancellationToken cancellationToken) =>
    {
        var content = request.Content?.Trim();
        if (string.IsNullOrEmpty(content) || content.Length > 500)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["content"] = ["Mesaj 1–500 karakter içermeli."]
            });
        }

        var message = new ProbeMessage(Guid.NewGuid(), content, DateTimeOffset.UtcNow);
        try
        {
            await publisher.PublishAsync(message, cancellationToken);
            return Results.Accepted($"/api/diagnostics/messages/{message.Id}", message);
        }
        catch (ProduceException<string, string>)
        {
            return Results.Problem("Kafka mesajı kabul edemedi. Tekrar deneyin.", statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    });

    diagnostics.MapGet("/", async (HRDbContext db, CancellationToken cancellationToken) =>
        await db.ReceivedMessages.AsNoTracking()
            .OrderByDescending(x => x.ReceivedAt).Take(20).ToListAsync(cancellationToken));

    diagnostics.MapGet("/{id:guid}", async (Guid id, HRDbContext db, CancellationToken cancellationToken) =>
        await db.ReceivedMessages.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            is { } message ? Results.Ok(message) : Results.NotFound());
}

app.Run();

internal sealed record PublishProbeRequest(string? Content);
