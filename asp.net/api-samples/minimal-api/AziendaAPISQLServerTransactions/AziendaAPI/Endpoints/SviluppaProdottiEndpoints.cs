using System.Data;
using AziendaAPI.Data;
using AziendaAPI.Model;
using AziendaAPI.ModelDTO;
using Microsoft.EntityFrameworkCore;

namespace AziendaAPI.Endpoints;

public static class SviluppaProdottiEndpoints
{
    public static void MapSviluppaProdottoEndpoints(this WebApplication app)
    {
        // Transazione con IsolationLevel.RepeatableRead per proteggere il pattern check-then-act
        // (verifica stessa azienda + verifica associazione non esistente + inserimento).
        app.MapPost("/sviluppa-prodotto/{sviluppatoreId}/{prodottoId}",
            async (AziendaDbContext db, int sviluppatoreId, int prodottoId) =>
            {
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead);
                try
                {
                    Prodotto? prodotto = await db.Prodotti
                        .AsNoTracking()
                        .FirstOrDefaultAsync(p => p.Id == prodottoId);
                    Sviluppatore? sviluppatore = await db.Sviluppatori
                        .AsNoTracking()
                        .FirstOrDefaultAsync(s => s.Id == sviluppatoreId);

                    if (prodotto is null || sviluppatore is null)
                    {
                        await transaction.RollbackAsync();
                        return Results.NotFound();
                    }

                    if (prodotto.AziendaId != sviluppatore.AziendaId)
                    {
                        await transaction.RollbackAsync();
                        return Results.BadRequest("Sviluppatore e prodotto non appartengono alla stessa azienda");
                    }

                    bool associazioneEsistente = await db.SviluppaProdotti
                        .AnyAsync(sp => sp.SviluppatoreId == sviluppatoreId && sp.ProdottoId == prodottoId);
                    if (associazioneEsistente)
                    {
                        await transaction.CommitAsync();
                        return Results.NoContent();
                    }

                    var rigaDaCreare = new SviluppaProdotto { ProdottoId = prodottoId, SviluppatoreId = sviluppatoreId };
                    db.SviluppaProdotti.Add(rigaDaCreare);
                    await db.SaveChangesAsync();

                    await transaction.CommitAsync();
                    return Results.NoContent();
                }
                catch (DbUpdateException)
                {
                    await transaction.RollbackAsync();
                    return Results.Conflict("Impossibile completare l'associazione (possibile inserimento concorrente duplicato o vincolo violato).");
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            });

        // Per una singola istruzione DML (DELETE), il DBMS garantisce già l'atomicità:
        // non serve aprire una transazione esplicita.
        app.MapDelete("/sviluppa-prodotto/{sviluppatoreId}/{prodottoId}",
            async (AziendaDbContext db, int sviluppatoreId, int prodottoId) =>
            {
                int righeEliminate = await db.SviluppaProdotti
                    .Where(sp => sp.SviluppatoreId == sviluppatoreId && sp.ProdottoId == prodottoId)
                    .ExecuteDeleteAsync();

                return righeEliminate > 0 ? Results.NoContent() : Results.NotFound();
            });

        // Assegnazione batch di più sviluppatori a un prodotto con uso di Savepoint:
        // - se Atomico == true: un solo errore annulla l'intera transazione;
        // - se Atomico == false: annulla solo l'inserimento fallito tramite RollbackToSavepointAsync
        //   e prosegue con gli sviluppatori successivi.
        app.MapPost("/prodotti/{prodottoId}/assegna-sviluppatori",
            async (AziendaDbContext db, int prodottoId, AssegnaSviluppatoriDTO dto) =>
            {
                if (dto.SviluppatoreIds.Count == 0)
                {
                    return Results.BadRequest("Specificare almeno uno sviluppatore.");
                }

                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead);
                try
                {
                    Prodotto? prodotto = await db.Prodotti
                        .AsNoTracking()
                        .FirstOrDefaultAsync(p => p.Id == prodottoId);

                    if (prodotto is null)
                    {
                        await transaction.RollbackAsync();
                        return Results.NotFound($"Prodotto con id={prodottoId} non trovato.");
                    }

                    List<int> assegnati = [];
                    List<string> saltati = [];

                    foreach (int sviluppatoreId in dto.SviluppatoreIds.Distinct())
                    {
                        Sviluppatore? sviluppatore = await db.Sviluppatori
                            .AsNoTracking()
                            .FirstOrDefaultAsync(s => s.Id == sviluppatoreId);

                        if (sviluppatore is null)
                        {
                            if (dto.Atomico)
                            {
                                await transaction.RollbackAsync();
                                return Results.NotFound($"Sviluppatore con id={sviluppatoreId} non trovato. Transazione annullata.");
                            }

                            saltati.Add($"Sviluppatore {sviluppatoreId}: non trovato");
                            continue;
                        }

                        if (sviluppatore.AziendaId != prodotto.AziendaId)
                        {
                            if (dto.Atomico)
                            {
                                await transaction.RollbackAsync();
                                return Results.BadRequest($"Lo sviluppatore {sviluppatoreId} non appartiene all'azienda del prodotto {prodottoId}. Transazione annullata.");
                            }

                            saltati.Add($"Sviluppatore {sviluppatoreId}: appartiene a un'altra azienda");
                            continue;
                        }

                        string savepointName = $"sp_dev_{sviluppatoreId}";
                        await transaction.CreateSavepointAsync(savepointName);

                        var riga = new SviluppaProdotto
                        {
                            ProdottoId = prodottoId,
                            SviluppatoreId = sviluppatoreId
                        };

                        try
                        {
                            db.SviluppaProdotti.Add(riga);
                            await db.SaveChangesAsync();
                            assegnati.Add(sviluppatoreId);
                        }
                        catch (DbUpdateException)
                        {
                            await transaction.RollbackToSavepointAsync(savepointName);
                            // Fondamentale: rimuove dal ChangeTracker l'entità fallita,
                            // altrimenti il SaveChangesAsync() successivo ritenterebbe l'INSERT.
                            db.Entry(riga).State = EntityState.Detached;

                            if (dto.Atomico)
                            {
                                await transaction.RollbackAsync();
                                return Results.Conflict($"Associazione tra sviluppatore {sviluppatoreId} e prodotto {prodottoId} già esistente o non valida. Transazione annullata.");
                            }

                            saltati.Add($"Sviluppatore {sviluppatoreId}: associazione già esistente o vincolo violato");
                        }
                    }

                    await transaction.CommitAsync();

                    return Results.Ok(new AssegnaSviluppatoriResultDTO
                    {
                        ProdottoId = prodottoId,
                        SviluppatoriAssegnati = assegnati,
                        SviluppatoriSaltati = saltati
                    });
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            });
    }
}
