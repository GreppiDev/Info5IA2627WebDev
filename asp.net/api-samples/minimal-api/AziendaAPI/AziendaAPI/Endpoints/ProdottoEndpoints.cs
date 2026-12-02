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
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        app.MapDelete("/prodotti/{id}", async (AziendaDbContext db, int id) =>
        {
            Prodotto? prodotto = await db.Prodotti.FindAsync(id);
            if (prodotto is null)
            {
                return Results.NotFound();
            }

            // Elimina prima le righe in SviluppaProdotti:
            // necessario perché è stato configurato [DeleteBehavior(DeleteBehavior.Restrict)] sulla navigation property verso Prodotto.
            // Si materializza la query con ToListAsync() prima di RemoveRange per evitare una SELECT sincrona bloccante.
            var righeDaEliminareInSviluppaProdotti = await db.SviluppaProdotti
                .Where(sp => sp.ProdottoId == id)
                .ToListAsync();
            db.SviluppaProdotti.RemoveRange(righeDaEliminareInSviluppaProdotti);

            // Poi elimina il prodotto (tutto nella stessa transazione di SaveChangesAsync)
            db.Prodotti.Remove(prodotto);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
    }
}
