using BibliotecaAPI.Data;
using BibliotecaAPI.Endpoints;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("BibliotecaAPIConnection")
    ?? throw new InvalidOperationException("Connection string 'BibliotecaAPIConnection' not found.");

builder.Services.AddOpenApi();

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddDatabaseDeveloperPageExceptionFilter();
}

// Versione esplicita del server MariaDB (es. immagine Docker mariadb:lts 12.3.3).
// Si preferisce a ServerVersion.AutoDetect(connectionString) perché AutoDetect apre una connessione
// al DB durante builder.Build(), facendo fallire `dotnet ef` se il container è spento.
var serverVersion = new MariaDbServerVersion(new Version(12, 3, 3));

builder.Services.AddDbContext<AppDbContext>(opt =>
{
    opt.UseMySql(connectionString, serverVersion);
    if (builder.Environment.IsDevelopment())
    {
        opt.LogTo(Console.WriteLine, LogLevel.Information)
            .EnableSensitiveDataLogging()
            .EnableDetailedErrors();
    }
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapUtentiEndpoints();
app.MapPrestitiEndpoints();
app.MapLibriEndpoints();
app.MapPrestitiLibriEndpoints();

app.Run();
