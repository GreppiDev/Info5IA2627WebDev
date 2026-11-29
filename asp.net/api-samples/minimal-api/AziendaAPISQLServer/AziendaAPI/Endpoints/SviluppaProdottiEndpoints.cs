using AziendaAPI.Data;
using AziendaAPI.Model;
using Microsoft.EntityFrameworkCore;

namespace AziendaAPI.Endpoints;

public static class SviluppaProdottiEndpoints
{
    public static void MapSviluppaProdottoEndpoints(this WebApplication app)
    {
        app.MapPost("/sviluppa-prodotto/{sviluppatoreId}/{prodottoId}",
            async (AziendaDbContext db, int sviluppatoreId, int prodottoId) =>
            {
                Prodotto? prodotto = await db.Prodotti
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id == prodottoId);
                Sviluppatore? sviluppatore = await db.Sviluppatori
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.Id == sviluppatoreId);

                // Almeno uno dei due id non è stato trovato
                if (prodotto is null || sviluppatore is null)
                {
                    return Results.NotFound();
                }

                // Controlla che sviluppatore e prodotto appartengano alla stessa azienda
                if (prodotto.AziendaId != sviluppatore.AziendaId)
                {
                    return Results.BadRequest("Sviluppatore e prodotto non appartengono alla stessa azienda");
                }

                // Controlla che l'associazione non sia già stata creata
                bool associazioneEsistente = await db.SviluppaProdotti
                    .AnyAsync(sp => sp.SviluppatoreId == sviluppatoreId && sp.ProdottoId == prodottoId);
                if (associazioneEsistente)
                {
                    return Results.NoContent();
                }

                var rigaDaCreare = new SviluppaProdotto { ProdottoId = prodottoId, SviluppatoreId = sviluppatoreId };
                db.SviluppaProdotti.Add(rigaDaCreare);
                await db.SaveChangesAsync();
                return Results.NoContent();
            });

        app.MapDelete("/sviluppa-prodotto/{sviluppatoreId}/{prodottoId}",
            async (AziendaDbContext db, int sviluppatoreId, int prodottoId) =>
            {
                // Per integrità referenziale, se la riga esiste in SviluppaProdotti esistono anche sviluppatore e prodotto.
                // ExecuteDeleteAsync esegue direttamente la DELETE sul DB in un solo round-trip senza caricare l'entità.
                int righeEliminate = await db.SviluppaProdotti
                    .Where(sp => sp.SviluppatoreId == sviluppatoreId && sp.ProdottoId == prodottoId)
                    .ExecuteDeleteAsync();

                return righeEliminate > 0 ? Results.NoContent() : Results.NotFound();
            });
    }
}
