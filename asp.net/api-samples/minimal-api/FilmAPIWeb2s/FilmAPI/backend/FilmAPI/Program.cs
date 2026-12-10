using FilmAPI.Data;
using FilmAPI.Endpoints;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddValidation();
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddDatabaseDeveloperPageExceptionFilter();
}

var connectionString = builder.Configuration.GetConnectionString("FilmAPIConnection")
    ?? throw new InvalidOperationException("Connection string 'FilmAPIConnection' not found.");
var serverVersion = new MariaDbServerVersion(new Version(12, 3, 3));
builder.Services.AddDbContext<FilmDbContext>(options => options.UseMySql(connectionString, serverVersion));

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? throw new InvalidOperationException("Configure at least one frontend origin in Cors:AllowedOrigins.");
if (allowedOrigins.Length == 0)
{
    throw new InvalidOperationException("Configure at least one frontend origin in Cors:AllowedOrigins.");
}
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
    policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
    app.UseDeveloperExceptionPage();
}

app.UseCors("Frontend");

app.MapGroup("/api")
    .MapRegistaEndpoints()
    .MapFilmEndpoints()
    .MapProiezioniEndpoints()
    .MapCinemaEndpoints()
    .WithTags("Public API");

app.Run();
