using BibliotecaAPI.Data;
using BibliotecaAPI.Model;
using BibliotecaAPI.ModelDTO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BibliotecaAPI.Endpoints;

public static class PrestitiEndpoints
{
    public static void MapPrestitiEndpoints(this WebApplication app)
    {
        app.MapGet("/utenti/{id:int}/prestiti",
            async (AppDbContext db, int id, [FromQuery(Name = "soloAttivi")] bool? soloAttivi) =>
        {
            if (!await db.Utenti.AnyAsync(u => u.Id == id))
            {
                return Results.NotFound();
            }

            var query = db.Prestiti
                .AsNoTracking()
                .Where(p => p.UtenteId == id);

            if (soloAttivi == true)
            {
                query = query.Where(p => !p.Restituito);
            }

            var prestiti = await query
                .OrderBy(p => p.DataPrestito)
                .ThenBy(p => p.Id)
                .Select(p => new PrestitoDTO(p))
                .ToListAsync();

            return Results.Ok(prestiti);
        });

        app.MapPost("/utenti/{id:int}/prestiti", async (AppDbContext db, int id, PrestitoInputDTO input) =>
        {
            if (!await db.Utenti.AnyAsync(u => u.Id == id))
            {
                return Results.NotFound();
            }

            if (input.DataPrestito is not DateOnly dataPrestito
                || input.DataScadenza is not DateOnly dataScadenza
                || dataScadenza < dataPrestito)
            {
                return Results.BadRequest("Date del prestito non valide (DataScadenza deve essere >= DataPrestito).");
            }

            var prestito = new Prestito
            {
                UtenteId = id,
                DataPrestito = dataPrestito,
                DataScadenza = dataScadenza,
                Restituito = input.Restituito
            };

            db.Prestiti.Add(prestito);
            await db.SaveChangesAsync();

            return Results.Created($"/prestiti/{prestito.Id}", new PrestitoDTO(prestito));
        });

        app.MapGet("/prestiti/{id:int}", async (AppDbContext db, int id) =>
            await db.Prestiti
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id) is Prestito prestito
                ? Results.Ok(new PrestitoDTO(prestito))
                : Results.NotFound());

        app.MapPut("/prestiti/{id:int}", async (AppDbContext db, int id, PrestitoInputDTO input) =>
        {
            var prestito = await db.Prestiti.FindAsync(id);
            if (prestito is null)
            {
                return Results.NotFound();
            }

            if (input.DataPrestito is not DateOnly dataPrestito
                || input.DataScadenza is not DateOnly dataScadenza
                || dataScadenza < dataPrestito)
            {
                return Results.BadRequest("Date del prestito non valide (DataScadenza deve essere >= DataPrestito).");
            }

            prestito.DataPrestito = dataPrestito;
            prestito.DataScadenza = dataScadenza;
            prestito.Restituito = input.Restituito;
            await db.SaveChangesAsync();

            return Results.NoContent();
        });

        app.MapDelete("/prestiti/{id:int}", async (AppDbContext db, int id) =>
        {
            var prestito = await db.Prestiti.FindAsync(id);
            if (prestito is null)
            {
                return Results.NotFound();
            }

            db.Prestiti.Remove(prestito);
            await db.SaveChangesAsync();

            return Results.NoContent();
        });
    }
}
