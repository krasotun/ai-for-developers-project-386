using Backend;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(o => o.AddPolicy("dev", p => p
    .WithOrigins("http://localhost:4200")
    .AllowAnyHeader()
    .AllowAnyMethod()));

builder.Services.AddSingleton(sp => NpgsqlDataSource.Create(
    sp.GetRequiredService<IConfiguration>().GetConnectionString("Calendar")
        ?? throw new InvalidOperationException("Connection string 'Calendar' is not configured.")));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseCors("dev");
}

await Database.MigrateAsync(
    app.Services.GetRequiredService<NpgsqlDataSource>(),
    app.Lifetime.ApplicationStopping);

app.MapPost("/api/meeting-types", MeetingTypes.CreateAsync);

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();

// Required by WebApplicationFactory<Program>.
public partial class Program { }
