using LoadSheddingApi.Models;
using LoadSheddingApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Load Shedding Schedule API 🇿🇦",
        Version = "v1",
        Description =
            "Illustrative load shedding schedule API for South African areas. " +
            "Uses a deterministic synthetic algorithm — NOT real Eskom data. " +
            "See README for how to swap in a real data source (e.g. EskomSePush)."
    });
});

builder.Services.AddSingleton<IScheduleCalculator, DeterministicScheduleCalculator>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Load Shedding API v1");
    c.RoutePrefix = string.Empty; // Swagger UI at the root — convenient for a demo
});

var api = app.MapGroup("/api/loadshedding").WithTags("Load Shedding");

// ─── GET /api/loadshedding/areas ────────────────────────────────────────
api.MapGet("/areas", () => Results.Ok(AreaData.Areas))
   .WithName("GetAreas")
   .WithSummary("List all known suburb/group mappings.")
   .Produces<IReadOnlyList<LoadSheddingArea>>(StatusCodes.Status200OK);

// ─── GET /api/loadshedding/areas/{name} ─────────────────────────────────
api.MapGet("/areas/{name}", (string name) =>
{
    var area = AreaData.FindByName(name);
    return area is not null
        ? Results.Ok(area)
        : Results.NotFound(new { message = $"No area found matching '{name}'." });
})
   .WithName("GetAreaByName")
   .WithSummary("Look up a suburb's group number by name.")
   .Produces<LoadSheddingArea>(StatusCodes.Status200OK)
   .Produces(StatusCodes.Status404NotFound);

// ─── GET /api/loadshedding/schedule ─────────────────────────────────────
api.MapGet("/schedule", (int group, int stage, DateOnly? date, IScheduleCalculator calculator) =>
{
    try
    {
        var targetDate = date ?? DateOnly.FromDateTime(DateTime.Now);
        var schedule = calculator.GetSchedule(group, stage, targetDate);
        return Results.Ok(schedule);
    }
    catch (ArgumentOutOfRangeException ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
})
   .WithName("GetSchedule")
   .WithSummary("Get outage slots for a group/stage on a given date (defaults to today).")
   .Produces<DaySchedule>(StatusCodes.Status200OK)
   .Produces(StatusCodes.Status400BadRequest);

// ─── GET /api/loadshedding/current ──────────────────────────────────────
api.MapGet("/current", (int group, int stage, IScheduleCalculator calculator) =>
{
    try
    {
        var status = calculator.GetCurrentStatus(group, stage, DateTime.Now);
        return Results.Ok(status);
    }
    catch (ArgumentOutOfRangeException ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
})
   .WithName("GetCurrentStatus")
   .WithSummary("Is this group currently in an outage right now?")
   .Produces<CurrentStatus>(StatusCodes.Status200OK)
   .Produces(StatusCodes.Status400BadRequest);

// ─── GET /api/loadshedding/current-by-area/{name} ───────────────────────
api.MapGet("/current-by-area/{name}", (string name, int stage, IScheduleCalculator calculator) =>
{
    var area = AreaData.FindByName(name);
    if (area is null)
        return Results.NotFound(new { message = $"No area found matching '{name}'." });

    try
    {
        var status = calculator.GetCurrentStatus(area.GroupNumber, stage, DateTime.Now);
        return Results.Ok(new { area, status });
    }
    catch (ArgumentOutOfRangeException ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
})
   .WithName("GetCurrentStatusByArea")
   .WithSummary("Convenience endpoint: is my suburb currently off? (looks up group automatically)")
   .Produces(StatusCodes.Status200OK)
   .Produces(StatusCodes.Status404NotFound)
   .Produces(StatusCodes.Status400BadRequest);

app.Run();

// Needed for WebApplicationFactory-based integration tests, if added later.
public partial class Program { }
