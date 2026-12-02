using AziendaAPI.Data;
using AziendaAPI.Model;
using AziendaAPI.ModelDTO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AziendaAPI.Endpoints;

public static class SviluppatoreEndpoints
{
    public static void MapSviluppatoreEndpoints(this WebApplication app)
    {
        app.MapGet("/sviluppatori", async (AziendaDbContext db) =>
            Results.Ok(await db.Sviluppatori
                .AsNoTracking()
                .Select(s => new SviluppatoreDTO(s))
                .ToListAsync()));

        app.MapPost("/aziende/{id}/sviluppatori", async (AziendaDbContext db, int id, SviluppatoreDTO sviluppatoreDTO) =>
        {
            if (!await db.Aziende.AnyAsync(a => a.Id == id))
            {
                return Results.NotFound();
            }

            Sviluppatore sviluppatore = new()
            {
                Nome = sviluppatoreDTO.Nome,
                Cognome = sviluppatoreDTO.Cognome,
                AziendaId = id
            };
            db.Sviluppatori.Add(sviluppatore);
            await db.SaveChangesAsync();
            return Results.Created($"/sviluppatori/{sviluppatore.Id}", new SviluppatoreDTO(sviluppatore));
        });

        app.MapGet("/prodotti/{id}/sviluppatori", async (AziendaDbContext db, int id) =>
        {
            if (!await db.Prodotti.AnyAsync(p => p.Id == id))
            {
                return Results.NotFound();
            }

            var sviluppatori = await db.Sviluppatori
                .AsNoTracking()
                .Where(s => s.Prodotti.Any(p => p.Id == id))
                .Select(s => new SviluppatoreDTO(s))
                .ToListAsync();

            return Results.Ok(sviluppatori);
        });

        app.MapGet("/aziende/{id}/sviluppatori",
            async (AziendaDbContext db, int id, [FromQuery(Name = "prodottoId")] int? prodottoId) =>
            {
                if (!await db.Aziende.AnyAsync(a => a.Id == id))
                {
                    return Results.NotFound();
                }

                if (prodottoId is null)
                {
                    var sviluppatori = await db.Sviluppatori
                        .AsNoTracking()
                        .Where(s => s.AziendaId == id)
                        .Select(s => new SviluppatoreDTO(s))
                        .ToListAsync();

                    return Results.Ok(sviluppatori);
                }

                Prodotto? prodotto = await db.Prodotti
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id == prodottoId);

                if (prodotto is null)
                {
                    return Results.NotFound();
                }

                if (prodotto.AziendaId != id)
                {
                    return Results.BadRequest($"Il prodotto con prodottoId={prodottoId} non appartiene all'azienda con id={id}");
                }

                var sviluppatoriProdotto = await db.Sviluppatori
                    .AsNoTracking()
                    .Where(s => s.AziendaId == id && s.Prodotti.Any(p => p.Id == prodottoId))
                    .Select(s => new SviluppatoreDTO(s))
                    .ToListAsync();

                return Results.Ok(sviluppatoriProdotto);
            });

        app.MapGet("/sviluppatori/{id}", async (AziendaDbContext db, int id) =>
            await db.Sviluppatori
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id)
            is Sviluppatore sviluppatore
                ? Results.Ok(new SviluppatoreDTO(sviluppatore))
                : Results.NotFound());

        app.MapPut("/sviluppatori/{id}", async (AziendaDbContext db, SviluppatoreDTO updateSviluppatore, int id) =>
        {
            Sviluppatore? sviluppatore = await db.Sviluppatori.FindAsync(id);
            if (sviluppatore is null) return Results.NotFound();

            sviluppatore.Nome = updateSviluppatore.Nome;
            sviluppatore.Cognome = updateSviluppatore.Cognome;

            try
            {
                // SaveChangesAsync() usa una transazione implicita solo per l'UPDATE (non include la FindAsync precedente):
                // - se un'altra connessione ha modificato la riga nel frattempo -> Last-Write-Wins (per evitarlo serve concorrenza ottimistica con [ConcurrencyCheck]/[Timestamp]);
                // - se un'altra connessione ha eliminato la riga nel frattempo -> EF Core lancia DbUpdateConcurrencyException (0 righe aggiornate).
                await db.SaveChangesAsync();
                return Results.NoContent();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await db.Sviluppatori.AnyAsync(s => s.Id == id))
                {
                    return Results.NotFound();
                }

                return Results.Conflict("Conflitto di concorrenza durante l'aggiornamento dello sviluppatore.");
            }
        });

        // Transazione esplicita con ExecuteDeleteAsync(): elimina prima le associazioni in SviluppaProdotti
        // (richiesto da DeleteBehavior.Restrict) e poi lo sviluppatore in modo atomico senza caricare righe in memoria.
        app.MapDelete("/sviluppatori/{id}", async (AziendaDbContext db, int id) =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            try
            {
                if (!await db.Sviluppatori.AnyAsync(s => s.Id == id))
                {
                    await transaction.RollbackAsync();
                    return Results.NotFound();
                }

                await db.SviluppaProdotti
                    .Where(sp => sp.SviluppatoreId == id)
                    .ExecuteDeleteAsync();

                await db.Sviluppatori
                    .Where(s => s.Id == id)
                    .ExecuteDeleteAsync();

                await transaction.CommitAsync();
                return Results.NoContent();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        });
    }
}
