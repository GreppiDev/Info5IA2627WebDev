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

                // Caso in cui non è stato specificato prodottoId nella query string:
                // restituisce tutti gli sviluppatori dell'azienda
                if (prodottoId is null)
                {
                    var sviluppatori = await db.Sviluppatori
                        .AsNoTracking()
                        .Where(s => s.AziendaId == id)
                        .Select(s => new SviluppatoreDTO(s))
                        .ToListAsync();

                    return Results.Ok(sviluppatori);
                }

                // Caso in cui è stato specificato anche prodottoId:
                // verifica che il prodotto esista e appartenga all'azienda indicata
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
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        app.MapDelete("/sviluppatori/{id}", async (AziendaDbContext db, int id) =>
        {
            Sviluppatore? sviluppatore = await db.Sviluppatori.FindAsync(id);
            if (sviluppatore is null)
            {
                return Results.NotFound();
            }

            // Elimina prima le righe in SviluppaProdotti:
            // necessario perché è stato configurato [DeleteBehavior(DeleteBehavior.Restrict)] sulla navigation property verso Sviluppatore.
            // Si materializza la query con ToListAsync() prima di RemoveRange per evitare una SELECT sincrona bloccante.
            var righeDaEliminareInSviluppaProdotti = await db.SviluppaProdotti
                .Where(sp => sp.SviluppatoreId == id)
                .ToListAsync();
            db.SviluppaProdotti.RemoveRange(righeDaEliminareInSviluppaProdotti);

            // Poi elimina lo sviluppatore (tutto nella stessa transazione di SaveChangesAsync)
            db.Sviluppatori.Remove(sviluppatore);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
    }
}
