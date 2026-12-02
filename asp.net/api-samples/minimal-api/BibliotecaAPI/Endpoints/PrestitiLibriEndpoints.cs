using BibliotecaAPI.Data;
using BibliotecaAPI.Model;
using BibliotecaAPI.ModelDTO;
using Microsoft.EntityFrameworkCore;

namespace BibliotecaAPI.Endpoints;

public static class PrestitiLibriEndpoints
{
    public static void MapPrestitiLibriEndpoints(this WebApplication app)
    {
        app.MapGet("/prestiti/{id:int}/libri", async (AppDbContext db, int id) =>
        {
            if (!await db.Prestiti.AnyAsync(p => p.Id == id))
            {
                return Results.NotFound();
            }

            var libriPrestito = await db.PrestitiLibri
                .AsNoTracking()
                .Where(pl => pl.PrestitoId == id)
                .OrderBy(pl => pl.LibroId)
                .Select(pl => new PrestitoLibroDTO
                {
                    LibroId = pl.LibroId,
                    Titolo = pl.Libro.Titolo,
                    Autore = pl.Libro.Autore,
                    Quantita = pl.Quantita
                })
                .ToListAsync();

            return Results.Ok(libriPrestito);
        });

        app.MapPost("/prestito-libro/{prestitoId:int}/{libroId:int}",
            async (AppDbContext db, int prestitoId, int libroId, PrestitoLibroInputDTO input) =>
        {
            var prestitoEsiste = await db.Prestiti.AnyAsync(p => p.Id == prestitoId);
            var libro = await db.Libri.FindAsync(libroId);

            if (!prestitoEsiste || libro is null)
            {
                return Results.NotFound();
            }

            if (input.Quantita <= 0)
            {
                return Results.BadRequest("La quantità deve essere maggiore di zero.");
            }

            var associazioneEsistente = await db.PrestitiLibri
                .AnyAsync(pl => pl.PrestitoId == prestitoId && pl.LibroId == libroId);

            if (associazioneEsistente)
            {
                return Results.BadRequest("Il libro è già associato a questo prestito.");
            }

            if (libro.CopieDisponibili < input.Quantita)
            {
                return Results.BadRequest("Copie disponibili insufficienti.");
            }

            var associazione = new PrestitoLibro
            {
                PrestitoId = prestitoId,
                LibroId = libroId,
                Quantita = input.Quantita
            };

            libro.CopieDisponibili -= input.Quantita;
            db.PrestitiLibri.Add(associazione);
            await db.SaveChangesAsync();

            return Results.NoContent();
        });

        app.MapDelete("/prestito-libro/{prestitoId:int}/{libroId:int}",
            async (AppDbContext db, int prestitoId, int libroId) =>
        {
            var associazione = await db.PrestitiLibri
                .Include(pl => pl.Libro)
                .FirstOrDefaultAsync(pl => pl.PrestitoId == prestitoId && pl.LibroId == libroId);

            if (associazione is null)
            {
                return Results.NotFound();
            }

            associazione.Libro.CopieDisponibili += associazione.Quantita;
            db.PrestitiLibri.Remove(associazione);
            await db.SaveChangesAsync();

            return Results.NoContent();
        });
    }
}
