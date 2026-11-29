using AziendaAPI.Data;
using AziendaAPI.Model;
using AziendaAPI.ModelDTO;
using Microsoft.EntityFrameworkCore;

namespace AziendaAPI.Endpoints;

// Gestione aziende
public static class AziendaEndpoints
{
    public static void MapAziendaEndpoints(this WebApplication app)
    {
        app.MapGet("/aziende", async (AziendaDbContext db) =>
            Results.Ok(await db.Aziende
                .AsNoTracking()
                .Select(a => new AziendaDTO(a))
                .ToListAsync()));

        app.MapPost("/aziende", async (AziendaDbContext db, AziendaDTO aziendaDTO) =>
        {
            var azienda = new Azienda { Nome = aziendaDTO.Nome, Indirizzo = aziendaDTO.Indirizzo };
            db.Aziende.Add(azienda);
            await db.SaveChangesAsync();
            return Results.Created($"/aziende/{azienda.Id}", new AziendaDTO(azienda));
        });

        app.MapGet("/aziende/{id}", async (AziendaDbContext db, int id) =>
            await db.Aziende
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == id)
            is Azienda azienda
                ? Results.Ok(new AziendaDTO(azienda))
                : Results.NotFound());

        app.MapPut("/aziende/{id}", async (AziendaDbContext db, AziendaDTO updateAzienda, int id) =>
        {
            var azienda = await db.Aziende.FindAsync(id);
            if (azienda is null) return Results.NotFound();
            azienda.Nome = updateAzienda.Nome;
            azienda.Indirizzo = updateAzienda.Indirizzo;
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        app.MapDelete("/aziende/{id}", async (AziendaDbContext db, int id) =>
        {
            var azienda = await db.Aziende.FindAsync(id);
            if (azienda is null)
            {
                return Results.NotFound();
            }

            // Elimina prima le associazioni in SviluppaProdotti collegate ai prodotti o agli sviluppatori dell'azienda:
            // necessario perché le FK di SviluppaProdotti hanno DeleteBehavior.Restrict e bloccherebbero la cascade delete.
            var righeDaEliminare = await db.SviluppaProdotti
                .Where(sp => sp.Prodotto.AziendaId == id || sp.Sviluppatore.AziendaId == id)
                .ToListAsync();
            db.SviluppaProdotti.RemoveRange(righeDaEliminare);

            db.Aziende.Remove(azienda);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
    }
}
