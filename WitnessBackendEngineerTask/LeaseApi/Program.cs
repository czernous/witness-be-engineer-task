using Infrastructure.Extensions;
using Persistence.Extensions;
using System.Text.Json.Serialization;
using LeaseApi.Interfaces;
using LeaseApi.Implementation;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Lease Schedule API",
        Version = "v1",
        Description = "API for retrieving parsed lease schedule data with async processing"
    });
});

// Configure JSON serialization to ignore null values
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});

// Register SQLite cache (shared with Function via file)
// Use solution root directory for database file
var solutionRoot = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), ".."));
var dbPath = Path.Combine(solutionRoot, "leasecache.db");
builder.Logging.AddConsole();
builder.Services.AddSqliteLeaseCache($"Data Source={dbPath}");
Console.WriteLine($"[LeaseApi] Using database at: {dbPath}");
builder.Services.AddScoped<IGetOrProcessScheduleNoticeOfLeaseService, GetOrProcessScheduleNoticeOfLeaseService>();

// Register Function client
builder.Services.AddParseScheduleFunctionClient(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Lease Schedule API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseHttpsRedirection();

// Main endpoint: GET /{titleNumber}
app.MapGet("/{titleNumber}", (IGetOrProcessScheduleNoticeOfLeaseService service, string titleNumber) =>
  service.GetOrInitiateProcessing(titleNumber))
.WithName("GetLeaseByTitleNumber")
.WithOpenApi()
.WithDescription("Retrieves lease schedule data or initiates batch processing if not cached");

// Status endpoint: GET /status/{titleNumber}
app.MapGet("/status/{titleNumber}", (IGetOrProcessScheduleNoticeOfLeaseService service, string titleNumber) =>
  service.GetStatus(titleNumber))
.WithName("GetStatus")
.WithOpenApi()
.WithDescription("Gets processing status for a title number without initiating new processing");

app.Run();
