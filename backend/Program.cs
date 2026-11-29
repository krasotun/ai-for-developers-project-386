var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(o => o.AddPolicy("dev", p => p
    .WithOrigins("http://localhost:4200")
    .AllowAnyHeader()
    .AllowAnyMethod()));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseCors("dev");
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();

// Required by WebApplicationFactory<Program>.
public partial class Program { }
