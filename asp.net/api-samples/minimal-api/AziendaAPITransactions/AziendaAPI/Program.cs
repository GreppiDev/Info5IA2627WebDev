using AziendaAPI.Data;
using AziendaAPI.Endpoints;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

if (builder.Environment.IsDevelopment())
{
    // Il servizio AddDatabaseDeveloperPageExceptionFilter va usato solo in sviluppo/testing e non in produzione.
    builder.Services.AddDatabaseDeveloperPageExceptionFilter();
}

var connectionString = builder.Configuration.GetConnectionString("AziendaAPIConnection")
    ?? throw new InvalidOperationException("Connection string 'AziendaAPIConnection' not found.");

// Versione esplicita del server MariaDB (es. immagine Docker mariadb:lts 12.3.3).
// Si preferisce a ServerVersion.AutoDetect(connectionString) perché AutoDetect apre una connessione
// al DB già all'avvio/build dell'app, facendo fallire comandi offline come `dotnet ef` se il container è spento.
var serverVersion = new MariaDbServerVersion(new Version(12, 3, 3));

builder.Services.AddDbContext<AziendaDbContext>(opt =>
{
    opt.UseMySql(connectionString, serverVersion);
    // In produzione si può abilitare la resilienza ai guasti transitori di rete:
    // opt.UseMySql(connectionString, serverVersion, mySqlOptions =>
    //     mySqlOptions.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null));
    // Nota: con EnableRetryOnFailure attivo, qualsiasi transazione esplicita deve usare
    // db.Database.CreateExecutionStrategy().ExecuteAsync(...).

    if (builder.Environment.IsDevelopment())
    {
        // Utile in sviluppo per osservare in console START TRANSACTION, SAVEPOINT, COMMIT e ROLLBACK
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

using (var serviceScope = app.Services.CreateScope())
{
    var context = serviceScope.ServiceProvider.GetRequiredService<AziendaDbContext>();
    context.Database.Migrate();
}

app.MapAziendaEndpoints();
app.MapProdottoEndpoints();
app.MapSviluppatoreEndpoints();
app.MapSviluppaProdottoEndpoints();

app.Run();
