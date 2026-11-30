using Backend;
using Backend.Generated;
using Microsoft.AspNetCore.Mvc.Controllers;
using Npgsql;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(o => o.AddPolicy("dev", p => p
    .WithOrigins("http://localhost:4200")
    .WithExposedHeaders(CalendarResponse.RefreshHeader)
    .AllowAnyHeader()
    .AllowAnyMethod()));

builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        // Names are matched exactly as documented in the contract, so unknown casing is invalid data.
        o.JsonSerializerOptions.PropertyNameCaseInsensitive = false;
        // The contract types durationMinutes as an integer, so a JSON string is invalid data.
        o.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict;
    });
builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(o =>
    o.InvalidModelStateResponseFactory = context => context.ActionDescriptor is ControllerActionDescriptor action
        && action.ControllerTypeInfo.AsType() == typeof(BookingsController)
        ? ApiErrors.InvalidData(ApiErrors.InvalidBookingDataMessage)
        : ApiErrors.InvalidData());

builder.Services.AddSingleton(sp => NpgsqlDataSource.Create(
    sp.GetRequiredService<IConfiguration>().GetConnectionString("Calendar")
        ?? throw new InvalidOperationException("Connection string 'Calendar' is not configured.")));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IMeetingTypesController, MeetingTypesOperations>();
builder.Services.AddScoped<IBookingsController, BookingsOperations>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseCors("dev");
}

await Database.MigrateAsync(
    app.Services.GetRequiredService<NpgsqlDataSource>(),
    app.Lifetime.ApplicationStopping);

app.MapControllers();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();

// Required by WebApplicationFactory<Program>.
public partial class Program { }
