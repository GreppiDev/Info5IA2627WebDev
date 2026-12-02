using System.Data;
using AziendaAPI.Data;
using AziendaAPI.Model;
using AziendaAPI.ModelDTO;
using Microsoft.AspNetCore.Mvc;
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

        // Un singolo SaveChangesAsync() usa già una transazione implicita gestita da EF Core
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
                if (!await db.Aziende.AnyAsync(a => a.Id == id))
                {
                    return Results.NotFound();
                }

                return Results.Conflict("Conflitto di concorrenza durante l'aggiornamento dell'azienda.");
            }
        });

        // Transazione esplicita necessaria perché ExecuteDeleteAsync() esegue subito sul DB
        // senza passare da SaveChangesAsync(): le due cancellazioni devono essere atomiche.
        app.MapDelete("/aziende/{id}", async (AziendaDbContext db, int id) =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            try
            {
                if (!await db.Aziende.AnyAsync(a => a.Id == id))
                {
                    await transaction.RollbackAsync();
                    return Results.NotFound();
                }

                // Elimina prima le associazioni in SviluppaProdotti collegate ai prodotti o agli sviluppatori dell'azienda:
                // necessario perché le FK di SviluppaProdotti hanno DeleteBehavior.Restrict e bloccherebbero la cascade delete.
                await db.SviluppaProdotti
                    .Where(sp => db.Prodotti.Any(p => p.Id == sp.ProdottoId && p.AziendaId == id)
                              || db.Sviluppatori.Any(s => s.Id == sp.SviluppatoreId && s.AziendaId == id))
                    .ExecuteDeleteAsync();

                await db.Aziende
                    .Where(a => a.Id == id)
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

        // Transazione esplicita multi-step con più SaveChangesAsync():
        // se un passaggio successivo fallisce (es. lunghezza colonna superata), anche l'azienda già inserita viene annullata.
        app.MapPost("/aziende/completa", async (AziendaDbContext db, CreaAziendaCompletaDTO dto) =>
        {
            if (string.IsNullOrWhiteSpace(dto.Nome))
            {
                return Results.BadRequest("Il nome dell'azienda è obbligatorio.");
            }

            await using var transaction = await db.Database.BeginTransactionAsync();
            try
            {
                // Step 1: crea l'azienda per ottenere l'Id generato dal DBMS
                var azienda = new Azienda
                {
                    Nome = dto.Nome,
                    Indirizzo = dto.Indirizzo
                };
                db.Aziende.Add(azienda);
                await db.SaveChangesAsync();

                // Step 2: crea prodotti e sviluppatori collegati alla nuova azienda
                var prodotti = dto.Prodotti
                    .Select(p => new Prodotto
                    {
                        Nome = p.Nome,
                        Descrizione = p.Descrizione,
                        AziendaId = azienda.Id
                    })
                    .ToList();

                var sviluppatori = dto.Sviluppatori
                    .Select(s => new Sviluppatore
                    {
                        Nome = s.Nome,
                        Cognome = s.Cognome,
                        AziendaId = azienda.Id
                    })
                    .ToList();

                if (prodotti.Count > 0)
                {
                    db.Prodotti.AddRange(prodotti);
                }
                if (sviluppatori.Count > 0)
                {
                    db.Sviluppatori.AddRange(sviluppatori);
                }

                if (prodotti.Count > 0 || sviluppatori.Count > 0)
                {
                    await db.SaveChangesAsync();
                }

                // Step 3 (opzionale): associa tutti gli sviluppatori creati a tutti i prodotti creati
                int associazioniCreate = 0;
                if (dto.AssociaTuttiGliSviluppatoriAiProdotti && prodotti.Count > 0 && sviluppatori.Count > 0)
                {
                    var associazioni = new List<SviluppaProdotto>();
                    foreach (var s in sviluppatori)
                    {
                        foreach (var p in prodotti)
                        {
                            associazioni.Add(new SviluppaProdotto
                            {
                                SviluppatoreId = s.Id,
                                ProdottoId = p.Id
                            });
                        }
                    }

                    db.SviluppaProdotti.AddRange(associazioni);
                    await db.SaveChangesAsync();
                    associazioniCreate = associazioni.Count;
                }

                await transaction.CommitAsync();

                var result = new AziendaCompletaResultDTO
                {
                    Azienda = new AziendaDTO(azienda),
                    Prodotti = prodotti.Select(p => new ProdottoDTO(p)).ToList(),
                    Sviluppatori = sviluppatori.Select(s => new SviluppatoreDTO(s)).ToList(),
                    AssociazioniCreate = associazioniCreate
                };

                return Results.Created($"/aziende/{azienda.Id}", result);
            }
            catch (DbUpdateException ex)
            {
                await transaction.RollbackAsync();
                return Results.Problem(
                    title: "Errore durante la creazione dell'azienda completa",
                    detail: $"Transazione annullata: {ex.InnerException?.Message ?? ex.Message}",
                    statusCode: StatusCodes.Status400BadRequest);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        });

        // Transazione resiliente (compatibile anche con EnableRetryOnFailure), IsolationLevel.RepeatableRead
        // e più operazioni massive ExecuteUpdateAsync() / ExecuteDeleteAsync() in un'unica unità atomica.
        app.MapPost("/aziende/{sourceId}/trasferisci-a/{targetId}",
            async (AziendaDbContext db, int sourceId, int targetId, [FromQuery] bool eliminaOrigine = false) =>
            {
                if (sourceId == targetId)
                {
                    return Results.BadRequest("L'azienda di origine e quella di destinazione devono essere diverse.");
                }

                var strategy = db.Database.CreateExecutionStrategy();
                return await strategy.ExecuteAsync(async () =>
                {
                    await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead);
                    try
                    {
                        if (!await db.Aziende.AnyAsync(a => a.Id == sourceId))
                        {
                            await transaction.RollbackAsync();
                            return Results.NotFound($"Azienda origine con id={sourceId} non trovata.");
                        }

                        if (!await db.Aziende.AnyAsync(a => a.Id == targetId))
                        {
                            await transaction.RollbackAsync();
                            return Results.NotFound($"Azienda destinazione con id={targetId} non trovata.");
                        }

                        // Trasferisce in blocco prodotti e sviluppatori: le associazioni in SviluppaProdotti restano valide
                        // perché sia gli sviluppatori che i prodotti si spostano insieme sulla stessa azienda target.
                        int prodottiTrasferiti = await db.Prodotti
                            .Where(p => p.AziendaId == sourceId)
                            .ExecuteUpdateAsync(s => s.SetProperty(p => p.AziendaId, targetId));

                        int sviluppatoriTrasferiti = await db.Sviluppatori
                            .Where(dev => dev.AziendaId == sourceId)
                            .ExecuteUpdateAsync(s => s.SetProperty(dev => dev.AziendaId, targetId));

                        bool aziendaOrigineEliminata = false;
                        if (eliminaOrigine)
                        {
                            int eliminate = await db.Aziende
                                .Where(a => a.Id == sourceId)
                                .ExecuteDeleteAsync();
                            aziendaOrigineEliminata = eliminate > 0;
                        }

                        await transaction.CommitAsync();

                        return Results.Ok(new TrasferimentoAziendaResultDTO
                        {
                            AziendaOrigineId = sourceId,
                            AziendaDestinazioneId = targetId,
                            ProdottiTrasferiti = prodottiTrasferiti,
                            SviluppatoriTrasferiti = sviluppatoriTrasferiti,
                            AziendaOrigineEliminata = aziendaOrigineEliminata
                        });
                    }
                    catch
                    {
                        await transaction.RollbackAsync();
                        throw;
                    }
                });
            });
    }
}
