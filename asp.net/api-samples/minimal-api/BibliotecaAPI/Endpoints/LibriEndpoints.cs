using BibliotecaAPI.Data;
using BibliotecaAPI.Model;
using BibliotecaAPI.ModelDTO;
using Microsoft.EntityFrameworkCore;

namespace BibliotecaAPI.Endpoints;

public static class LibriEndpoints
{
    public static void MapLibriEndpoints(this WebApplication app)
    {
        app.MapGet("/libri", async (AppDbContext db) =>
            Results.Ok(await db.Libri
                .AsNoTracking()
                .OrderBy(l => l.Id)
                .Select(l => new LibroDTO(l))
                .ToListAsync()));

        app.MapGet("/libri/{id:int}", async (AppDbContext db, int id) =>
            await db.Libri
                .AsNoTracking()
                .FirstOrDefaultAsync(l => l.Id == id) is Libro libro
                ? Results.Ok(new LibroDTO(libro))
                : Results.NotFound());

        app.MapPost("/libri", async (AppDbContext db, LibroInputDTO input) =>
        {
            if (string.IsNullOrWhiteSpace(input.Titolo) || input.Titolo.Length > 150
                || string.IsNullOrWhiteSpace(input.Autore) || input.Autore.Length > 100
                || input.CopieDisponibili < 0)
            {
                return Results.BadRequest("Titolo, autore e copie disponibili (>= 0) sono obbligatori.");
            }

            var libro = new Libro
            {
                Titolo = input.Titolo,
                Autore = input.Autore,
                CopieDisponibili = input.CopieDisponibili
            };

            db.Libri.Add(libro);
            await db.SaveChangesAsync();

            return Results.Created($"/libri/{libro.Id}", new LibroDTO(libro));
        });
    }
}
