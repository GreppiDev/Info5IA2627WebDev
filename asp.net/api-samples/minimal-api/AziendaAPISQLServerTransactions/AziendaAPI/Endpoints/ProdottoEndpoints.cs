using AziendaAPI.Data;
using AziendaAPI.Model;
using AziendaAPI.ModelDTO;
using Microsoft.EntityFrameworkCore;

namespace AziendaAPI.Endpoints;

public static class ProdottoEndpoints
{
    public static void MapProdottoEndpoints(this WebApplication app)
    {
        app.MapGet("/aziende/{id}/prodotti", async (AziendaDbContext db, int id) =>
        {
            if (!await db.Aziende.AnyAsync(a => a.Id == id))
            {
                return Results.NotFound();
            }

            var prodotti = await db.Prodotti
                .AsNoTracking()
                .Where(p => p.AziendaId == id)
                .Select(p => new ProdottoDTO(p))
                .ToListAsync();

            return Results.Ok(prodotti);
        });

        app.MapPost("/aziende/{id}/prodotti", async (AziendaDbContext db, int id, ProdottoDTO prodottoDTO) =>
        {
            if (!await db.Aziende.AnyAsync(a => a.Id == id))
            {
                return Results.NotFound();
            }

            Prodotto prodotto = new()
            {
                Nome = prodottoDTO.Nome,
                Descrizione = prodottoDTO.Descrizione,
                AziendaId = id
            };
            db.Prodotti.Add(prodotto);
            await db.SaveChangesAsync();
            return Results.Created($"/prodotti/{prodotto.Id}", new ProdottoDTO(prodotto));
        });

        app.MapGet("/prodotti", async (AziendaDbContext db) =>
            Results.Ok(await db.Prodotti
                .AsNoTracking()
                .Select(p => new ProdottoDTO(p))
                .ToListAsync()));

        app.MapGet("/prodotti/{id}", async (AziendaDbContext db, int id) =>
            await db.Prodotti
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id)
            is Prodotto prodotto
                ? Results.Ok(new ProdottoDTO(prodotto))
                : Results.NotFound());

        app.MapPut("/prodotti/{id}", async (AziendaDbContext db, ProdottoDTO updateProdotto, int id) =>
        {
            Prodotto? prodotto = await db.Prodotti.FindAsync(id);
            if (prodotto is null) return Results.NotFound();

            prodotto.Nome = updateProdotto.Nome;
            prodotto.Descrizione = updateProdotto.Descrizione;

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
                if (!await db.Prodotti.AnyAsync(p => p.Id == id))
                {
                    return Results.NotFound();
                }

                return Results.Conflict("Conflitto di concorrenza durante l'aggiornamento del prodotto.");
            }
        });

        // Transazione esplicita con ExecuteDeleteAsync(): elimina prima le associazioni in SviluppaProdotti
        // (richiesto da DeleteBehavior.Restrict) e poi il prodotto in modo atomico senza caricare righe in memoria.
        app.MapDelete("/prodotti/{id}", async (AziendaDbContext db, int id) =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            try
            {
                if (!await db.Prodotti.AnyAsync(p => p.Id == id))
                {
                    await transaction.RollbackAsync();
                    return Results.NotFound();
                }

                await db.SviluppaProdotti
                    .Where(sp => sp.ProdottoId == id)
                    .ExecuteDeleteAsync();

                await db.Prodotti
                    .Where(p => p.Id == id)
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
