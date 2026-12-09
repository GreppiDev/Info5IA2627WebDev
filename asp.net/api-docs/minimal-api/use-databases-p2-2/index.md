# Minimal API con EF Core: Gestione delle Transazioni nel Progetto [`AziendaAPI`](../../../api-samples/minimal-api/AziendaAPITransactions/) (MariaDB e SQL Server)

- [Minimal API con EF Core: Gestione delle Transazioni nel Progetto `AziendaAPI` (MariaDB e SQL Server)](#minimal-api-con-ef-core-gestione-delle-transazioni-nel-progetto-aziendaapi-mariadb-e-sql-server)
  - [Introduzione e raccordo con le transazioni SQL](#introduzione-e-raccordo-con-le-transazioni-sql)
    - [Corrispondenza tra SQL (MariaDB / SQL Server) ed EF Core](#corrispondenza-tra-sql-mariadb--sql-server-ed-ef-core)
  - [Livello 1: Le transazioni implicite in EF Core (`SaveChangesAsync`)](#livello-1-le-transazioni-implicite-in-ef-core-savechangesasync)
    - [Il problema della `PUT` concorrente: cosa succede tra `FindAsync` e `SaveChangesAsync`?](#il-problema-della-put-concorrente-cosa-succede-tra-findasync-e-savechangesasync)
  - [Quando serve una transazione esplicita nel backend](#quando-serve-una-transazione-esplicita-nel-backend)
  - [Architettura della versione transazionale di `AziendaAPI`](#architettura-della-versione-transazionale-di-aziendaapi)
    - [Riepilogo degli endpoint modificati e dei nuovi endpoint](#riepilogo-degli-endpoint-modificati-e-dei-nuovi-endpoint)
    - [Nuovi DTO introdotti per le operazioni transazionali](#nuovi-dto-introdotti-per-le-operazioni-transazionali)
  - [Livello 2: Cancellazioni atomiche con `BeginTransactionAsync` ed `ExecuteDeleteAsync`](#livello-2-cancellazioni-atomiche-con-begintransactionasync-ed-executedeleteasync)
    - [Eliminazione di un prodotto e di uno sviluppatore](#eliminazione-di-un-prodotto-e-di-uno-sviluppatore)
    - [Eliminazione di un'azienda](#eliminazione-di-unazienda)
  - [Livello 3: Operazioni composite multi-step con più `SaveChangesAsync`](#livello-3-operazioni-composite-multi-step-con-più-savechangesasync)
  - [Livello 4: Livelli di isolamento e prevenzione delle race condition (*check-then-act*)](#livello-4-livelli-di-isolamento-e-prevenzione-delle-race-condition-check-then-act)
  - [Livello 5: Rollback parziali con i Savepoint](#livello-5-rollback-parziali-con-i-savepoint)
    - [Il problema nascosto con il `ChangeTracker` di EF Core](#il-problema-nascosto-con-il-changetracker-di-ef-core)
  - [Livello 6: Operazioni massive (`ExecuteUpdateAsync`) e resilienza della connessione](#livello-6-operazioni-massive-executeupdateasync-e-resilienza-della-connessione)
    - [Il ruolo di `EnableRetryOnFailure` e `CreateExecutionStrategy`](#il-ruolo-di-enableretryonfailure-e-createexecutionstrategy)
  - [Confronto tra MariaDB e Microsoft SQL Server nelle transazioni con EF Core](#confronto-tra-mariadb-e-microsoft-sql-server-nelle-transazioni-con-ef-core)
    - [Configurazione in `Program.cs`: MariaDB vs SQL Server](#configurazione-in-programcs-mariadb-vs-sql-server)
    - [Differenze operative e gestione degli errori](#differenze-operative-e-gestione-degli-errori)
  - [Concorrenza ottimistica, concorrenza pessimistica e prenotazioni temporizzate (*Soft Lock*)](#concorrenza-ottimistica-concorrenza-pessimistica-e-prenotazioni-temporizzate-soft-lock)
    - [Concorrenza pessimistica: bloccare prima di modificare](#concorrenza-pessimistica-bloccare-prima-di-modificare)
    - [Concorrenza ottimistica: verificare al momento del salvataggio](#concorrenza-ottimistica-verificare-al-momento-del-salvataggio)
    - [Confronto diretto: Concorrenza Ottimistica vs Concorrenza Pessimistica](#confronto-diretto-concorrenza-ottimistica-vs-concorrenza-pessimistica)
    - [Prenotazione temporizzata (*Soft Lock* / *Hold* con TTL): il caso reale `CineBase`](#prenotazione-temporizzata-soft-lock--hold-con-ttl-il-caso-reale-cinebase)
  - [Altri scenari avanzati: `TransactionScope` e buone pratiche](#altri-scenari-avanzati-transactionscope-e-buone-pratiche)
    - [Transazioni ambientali e distribuite con `TransactionScope`](#transazioni-ambientali-e-distribuite-con-transactionscope)
    - [Buone pratiche e anti-pattern da evitare](#buone-pratiche-e-anti-pattern-da-evitare)
  - [Guida pratica per gli studenti: scegliere la soluzione giusta senza complicarsi la vita](#guida-pratica-per-gli-studenti-scegliere-la-soluzione-giusta-senza-complicarsi-la-vita)
  - [Come testare i progetti (`AziendaAPI.http` e Scalar)](#come-testare-i-progetti-aziendaapihttp-e-scalar)

---

## Introduzione e raccordo con le transazioni SQL

Nella guida [Argomenti avanzati SQL: Transactions, Triggers, Stored Routines](../../../../sql/sql-docs/sql-p9/index.md#transazioni-e-controllo-della-concorrenza-acid) sono stati illustrati i concetti fondamentali delle transazioni direttamente lato database relazionale: le proprietà **ACID** (*Atomicità, Consistenza, Isolamento, Durabilità*), il funzionamento predefinito in modalità `autocommit`, la gestione esplicita tramite `START TRANSACTION` / `COMMIT` / `ROLLBACK`, i punti di salvataggio intermedi (`SAVEPOINT`), le letture bloccanti (`FOR UPDATE`, `LOCK IN SHARE MODE`, `NOWAIT`, `SKIP LOCKED`) e i livelli di isolamento (`READ UNCOMMITTED`, `READ COMMITTED`, `REPEATABLE READ`, `SERIALIZABLE`).

Nel progetto base [`AziendaAPI`](../use-databases-p2/index.md) (disponibile sia per [MariaDB](../../../api-samples/minimal-api/AziendaAPI/) sia per [Microsoft SQL Server](../../../api-samples/minimal-api/AziendaAPISQLServer/)) gli endpoint CRUD sono stati sviluppati con **Entity Framework Core (EF Core)**. In questa estensione si mostra come i concetti teorici sulle transazioni SQL si traducano concretamente nel codice backend ASP.NET Core Minimal API, con due progetti completi e compilabili pronti per l'uso:

- **Versione MariaDB:** [`AziendaAPITransactions`](../../../api-samples/minimal-api/AziendaAPITransactions/) (con `Microting.EntityFrameworkCore.MySql`)
- **Versione Microsoft SQL Server:** [`AziendaAPISQLServerTransactions`](../../../api-samples/minimal-api/AziendaAPISQLServerTransactions/) (con `Microsoft.EntityFrameworkCore.SqlServer`)

Un aspetto didattico fondamentale è che **il codice degli endpoint e dei DTO è identico in entrambi i progetti**: cambia soltanto la configurazione del provider in `Program.cs` (e i file delle migration per i rispettivi DBMS). EF Core traduce infatti le stesse chiamate C# nei comandi transazionali nativi di MariaDB o di SQL Server.

### Corrispondenza tra SQL (MariaDB / SQL Server) ed EF Core

| Concetto / Operazione | SQL in MariaDB | T-SQL in Microsoft SQL Server | API in EF Core (`C#`) |
|---|---|---|---|
| **Transazione automatica su singola modifica** | `autocommit = 1` per singolo statement | *Autocommit* per singolo statement | `await db.SaveChangesAsync()` (avvolge tutte le modifiche tracciate) |
| **Avvio esplicito** | `START TRANSACTION;` | `BEGIN TRANSACTION;` | `await db.Database.BeginTransactionAsync()` |
| **Avvio con livello di isolamento** | `SET TRANSACTION ISOLATION LEVEL ...; START TRANSACTION;` | `SET TRANSACTION ISOLATION LEVEL ...; BEGIN TRANSACTION;` | `await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead)` |
| **Conferma definitiva** | `COMMIT;` | `COMMIT TRANSACTION;` | `await transaction.CommitAsync()` |
| **Annullamento completo** | `ROLLBACK;` | `ROLLBACK TRANSACTION;` | `await transaction.RollbackAsync()` |
| **Creazione di un punto di salvataggio** | `SAVEPOINT nome;` | `SAVE TRANSACTION nome;` | `await transaction.CreateSavepointAsync("nome")` |
| **Annullamento parziale fino al savepoint** | `ROLLBACK TO SAVEPOINT nome;` | `ROLLBACK TRANSACTION nome;` | `await transaction.RollbackToSavepointAsync("nome")` |
| **Gestione resiliente con retry** | Gestione applicativa | Gestione applicativa | `db.Database.CreateExecutionStrategy().ExecuteAsync(...)` |

---

## Livello 1: Le transazioni implicite in EF Core (`SaveChangesAsync`)

Prima di scrivere `BeginTransactionAsync()` ovunque, è importante capire una regola d'oro di Entity Framework Core — ma anche i suoi **limiti precisi**:

> **Ogni chiamata a `SaveChangesAsync()` esegue in una transazione implicita solo la fase di scrittura (i comandi `INSERT` / `UPDATE` / `DELETE` generati dal `ChangeTracker`), NON le letture (`SELECT`) eseguite in precedenza.**

Se nel `ChangeTracker` sono presenti più modifiche in memoria (ad esempio un `Add` su una tabella e un `Remove` su un'altra) e vengono confermate con un'unica chiamata `await db.SaveChangesAsync()`, EF Core apre una transazione, invia tutti i comandi DML al DBMS e chiama `COMMIT`. Se uno qualsiasi dei comandi fallisce (per esempio per una violazione di chiave esterna o di `NOT NULL`), il DBMS e EF Core eseguono il `ROLLBACK` automatico: nessuna modifica viene salvata parzialmente.

Nel progetto `AziendaAPI`, le operazioni che eseguono una **sola scrittura** senza dipendere da un valore letto e ricalcolato prima ricadono in questo caso e **non richiedono** una transazione esplicita:

- `POST /aziende`: inserisce una sola riga con `db.Aziende.Add(...)` + `await db.SaveChangesAsync()`.
- `POST /aziende/{id}/prodotti` e `POST /aziende/{id}/sviluppatori`: verificano l'esistenza dell'azienda padre con `AnyAsync` e salvano la nuova riga con `await db.SaveChangesAsync()`. *(Se nel frattempo l'azienda venisse eliminata, il DBMS rifiuterebbe la `INSERT` per violazione di Foreign Key senza lasciare dati parziali.)*
- `DELETE /sviluppa-prodotto/{sviluppatoreId}/{prodottoId}`: esegue un unico `ExecuteDeleteAsync()`, ovvero una singola istruzione `DELETE` SQL già atomica per definizione in MariaDB e SQL Server.

```cs
// Un singolo SaveChangesAsync() è già atomico grazie alla transazione implicita di EF Core
app.MapPost("/aziende", async (AziendaDbContext db, AziendaInputDTO input) =>
{
    var azienda = new Azienda { Nome = input.Nome, Indirizzo = input.Indirizzo };
    db.Aziende.Add(azienda);
    await db.SaveChangesAsync();
    return Results.Created($"/aziende/{azienda.Id}", new AziendaDTO(azienda));
});
```

### Il problema della `PUT` concorrente: cosa succede tra `FindAsync` e `SaveChangesAsync`?

Diverso e molto più delicato è il caso delle operazioni di aggiornamento (`PUT /aziende/{id}`, `PUT /prodotti/{id}`, `PUT /sviluppatori/{id}`), che seguono sempre lo schema **leggi → modifica in memoria → salva**:

```cs
app.MapPut("/aziende/{id}", async (AziendaDbContext db, AziendaInputDTO input, int id) =>
{
    var azienda = await db.Aziende.FindAsync(id);   // (1) SELECT: avviene FUORI dalla transazione di SaveChangesAsync!
    if (azienda is null) return Results.NotFound();

    azienda.Nome = input.Nome;              // (2) Modifica in memoria nell'app
    azienda.Indirizzo = input.Indirizzo;

    await db.SaveChangesAsync();                    // (3) START TRANSACTION; UPDATE Aziende SET ... WHERE Id = @id; COMMIT;
    return Results.NoContent();
});
```

La domanda sorge spontanea: **cosa succede se, tra la lettura al punto (1) e il salvataggio al punto (3), un'altra connessione modifica o elimina la stessa riga?** La risposta è che **si verifica davvero un problema di concorrenza**, di due tipi diversi:

1. **L'altra connessione ha eliminato la riga (`DELETE`) tra (1) e (3):**
   al punto (3) l'istruzione `UPDATE Aziende SET ... WHERE Id = @id` aggiorna `0` righe. EF Core rileva l'anomalia e solleva **`DbUpdateConcurrencyException`**: se l'eccezione non viene gestita, l'API risponde con un `500 Internal Server Error` invece di `404 NotFound` o `409 Conflict`.
2. **L'altra connessione ha modificato la riga (`UPDATE`) tra (1) e (3):**
   poiché la clausola `WHERE` controlla soltanto `Id = @id`, l'`UPDATE` del punto (3) sovrascrive silenziosamente le modifiche appena salvate dall'altra connessione. Questo fenomeno si chiama **Lost Update** (*aggiornamento perduto*, politica **Last-Write-Wins**: vince chi scrive per ultimo).

#### Perché avvolgere `FindAsync` + `SaveChangesAsync` in `BeginTransactionAsync()` NON basta a risolvere il Lost Update?

Un'intuizione comune è pensare: *"Basta aprire `await db.Database.BeginTransactionAsync()` prima di `FindAsync(id)` e chiudere con `CommitAsync()` dopo `SaveChangesAsync()`"*. In realtà questo accorgimento **non risolve il problema** per due motivi fondamentali:

1. **Comportamento reale dei DBMS nella finestra `FindAsync → SaveChangesAsync` (Finestra A):**
   - **In MariaDB / InnoDB** (livello di default `REPEATABLE READ`): una `SELECT` normale è una *non-locking consistent read* (basata su snapshot MVCC) e **non mette alcun lock sulla riga**. Due richieste parallele `R1` e `R2` leggono entrambe lo snapshot iniziale e poi eseguono entrambe `UPDATE`: `R2` sovrascrive comunque `R1` (*Lost Update* identico a prima!). Per impedire a `R2` di leggere prima del commit di `R1` occorrerebbe una lettura con lock esplicito (`SELECT ... FOR UPDATE`).
   - **In Microsoft SQL Server** (livello di default `READ COMMITTED`): lo *shared lock* della `SELECT` viene rilasciato subito dopo la lettura, quindi il *Lost Update* avviene ugualmente. Se si alza la transazione a `IsolationLevel.RepeatableRead`, entrambe le transazioni tengono uno *shared lock* sulla stessa riga e poi chiedono di promuoverlo a *exclusive lock* per l'`UPDATE`, causando facilmente un **deadlock** (`SqlException 1205`)! Per evitarlo in SQL Server servirebbe `WITH (UPDLOCK, ROWLOCK)`.
2. **La finestra `GET → PUT` tra client diversi nelle Web API REST (Finestra B):**
   nelle applicazioni reali il conflitto nasce già **prima** che parta la `PUT`:
   - Alle `10:00:00` l'Utente A chiama `GET /aziende/1` e apre il form di modifica (`Nome = "Microsoft"`, `Indirizzo = "Redmond"`).
   - Alle `10:00:05` l'Utente B chiama `GET /aziende/1`, cambia `Indirizzo` in `"Seattle"` e invia `PUT /aziende/1`.
   - Alle `10:00:20` l'Utente A cambia `Nome` in `"Microsoft Corp."` e invia `PUT /aziende/1` con ancora il vecchio `Indirizzo = "Redmond"`.

   Anche se la `PUT` avesse una transazione `SERIALIZABLE` con `SELECT ... FOR UPDATE`, quella transazione durerebbe solo i 2 millisecondi dell'esecuzione di `PUT`, **non** i 20 secondi in cui l'Utente A ha compilato il form! L'Utente A sovrascriverebbe comunque `"Seattle"` con `"Redmond"`.

#### Quale strumento usare in ciascuno scenario reale?

| Scenario di modifica | Problema se non protetto | Strumento corretto |
|---|---|---|
| **`PUT` di una risorsa letta prima dal client** (`PUT /aziende/{id}`, `PUT /prodotti/{id}`, `PUT /sviluppatori/{id}`) | *Lost Update* tra `GET` e `PUT` (Finestra B) o tra `FindAsync` e `SaveChangesAsync` (Finestra A), oppure `DbUpdateConcurrencyException` su `DELETE` concorrente | **Concorrenza ottimistica** (`[ConcurrencyCheck]` / `[Timestamp]` / colonna `Version` → `409 Conflict`). Una transazione esplicita da sola non basta. |
| **Aggiornamento *read-modify-write* calcolato lato server** (es. `saldo = saldo - importo`, `giacenza = giacenza - qta`) | Due richieste parallele leggono lo stesso valore e una sovrascrive l'altra | **`ExecuteUpdateAsync` atomico SQL** (`SET Giacenza = Giacenza - @qta WHERE Giacenza >= @qta`), oppure concorrenza ottimistica con retry, oppure **transazione + lock pessimistico** (`SELECT ... FOR UPDATE` / `WITH (UPDLOCK, ROWLOCK)`). |
| **Operazioni multi-comando o multi-tabella** (`DELETE /aziende/{id}`, `POST /aziende/completa`, trasferimento azienda, batch con savepoint) | Stato parziale/inconsistente nel DB se fallisce un comando intermedio, o anomalie tra lettura su una tabella e scrittura su un'altra | **Transazione esplicita** (`BeginTransactionAsync()` + `CommitAsync()` / `RollbackAsync()`, con `IsolationLevel` o `Savepoint`). |

#### Come si comporta quindi `AziendaAPI`?

Nel modello base di `AziendaAPI` non è stata introdotta una colonna `Version`/`RowVersion` sullo schema del database, quindi le `PUT` adottano consapevolmente la politica **Last-Write-Wins**, ma catturano **`DbUpdateConcurrencyException`** per gestire correttamente il caso in cui la riga venga eliminata da un'altra connessione tra `FindAsync` e `SaveChangesAsync` (restituendo `404 NotFound` invece di `500`):

```cs
// In AziendaEndpoints.cs (lo stesso schema è applicato in ProdottoEndpoints.cs e SviluppatoreEndpoints.cs)
app.MapPut("/aziende/{id}", async (AziendaDbContext db, AziendaInputDTO input, int id) =>
{
    var azienda = await db.Aziende.FindAsync(id);
    if (azienda is null) return Results.NotFound();

    azienda.Nome = input.Nome;
    azienda.Indirizzo = input.Indirizzo;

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
```

> Nella sezione [Concorrenza ottimistica, concorrenza pessimistica e prenotazioni temporizzate (*Soft Lock*)](#concorrenza-ottimistica-concorrenza-pessimistica-e-prenotazioni-temporizzate-soft-lock) è riportata la trattazione completa, con il confronto e gli esempi pratici (incluso il caso reale della prenotazione posti temporizzata).

---

## Quando serve una transazione esplicita nel backend

La transazione implicita di `SaveChangesAsync()` **non basta più** in cinque situazioni tipiche delle applicazioni reali:

1. **Più chiamate a `SaveChangesAsync()` nella stessa operazione:** ad esempio quando si deve prima salvare un'entità padre per leggere la chiave primaria generata dal DBMS (`AUTO_INCREMENT` / `IDENTITY`) e usarla in passaggi successivi indipendenti o condizionati.
2. **Combinazione di `ExecuteDeleteAsync()` / `ExecuteUpdateAsync()` (o SQL raw) tra loro o con `SaveChangesAsync()`:** i metodi *bulk* introdotti in EF Core 7+ (`ExecuteDeleteAsync` e `ExecuteUpdateAsync`) **non passano dal `ChangeTracker`** e vengono inviati subito al database. Senza una transazione esplicita, due `ExecuteDeleteAsync()` consecutivi avvengono in due transazioni separate (con rischio di cancellazione parziale in caso di errore sul secondo comando).
3. **Operazioni composite multi-entità con logica intermedia:** creazione o trasferimento di interi grafi di oggetti in cui, se un passaggio di business fallisce dopo salvataggi precedenti, bisogna annullare tutto.
4. **Controllo esplicito del livello di isolamento (`IsolationLevel`):** necessario per evitare *race condition* del tipo *check-then-act* tra richieste HTTP concorrenti.
5. **Operazioni batch che richiedono rollback parziali (`Savepoint`):** quando un errore su un singolo elemento di un elenco non deve necessariamente annullare gli elementi già elaborati con successo.

---

## Architettura della versione transazionale di `AziendaAPI`

Lo schema del database (`Aziende`, `Prodotti`, `Sviluppatori`, `SviluppaProdotti`) e i modelli (`Model/*`) restano identici a quelli del progetto base in [use-databases-p2](../use-databases-p2/index.md), mantenendo i vincoli `DeleteBehavior.Restrict` verso `SviluppaProdotti` e i costruttori dei DTO esistenti (`AziendaDTO`, `ProdottoDTO`, `SviluppatoreDTO`).

### Riepilogo degli endpoint modificati e dei nuovi endpoint

| Livello | Endpoint | Tecnica introdotta | Caso reale rappresentato |
|---|---|---|---|
| **Livello 2** | `DELETE /prodotti/{id}`<br>`DELETE /sviluppatori/{id}`<br>`DELETE /aziende/{id}` | `BeginTransactionAsync()` + più `ExecuteDeleteAsync()` | Cancellazione atomica di dipendenze senza caricare righe in memoria (`DeleteBehavior.Restrict`) |
| **Livello 3** | `POST /aziende/completa` | `BeginTransactionAsync()` + più `SaveChangesAsync()` | Creazione atomica di un'entità composta (azienda + prodotti + sviluppatori + associazioni) |
| **Livello 4** | `POST /sviluppa-prodotto/{sviluppatoreId}/{prodottoId}` | `BeginTransactionAsync(IsolationLevel.RepeatableRead)` + gestione `409 Conflict` | Prevenzione di *race condition* nel pattern *check-then-act* |
| **Livello 5** | `POST /prodotti/{prodottoId}/assegna-sviluppatori` | `CreateSavepointAsync()` / `RollbackToSavepointAsync()` + `EntityState.Detached` | Elaborazione batch con scelta tra modalità atomica e best-effort |
| **Livello 6** | `POST /aziende/{sourceId}/trasferisci-a/{targetId}` | `CreateExecutionStrategy().ExecuteAsync(...)` + `ExecuteUpdateAsync()` + `ExecuteDeleteAsync()` | Migrazione/fusione aziendale resiliente anche con `EnableRetryOnFailure` |

### Nuovi DTO introdotti per le operazioni transazionali

I DTO delle operazioni transazionali adottano gli stessi contratti degli endpoint CRUD. In `POST /aziende/completa`, le liste della richiesta contengono `ProdottoInputDTO` e `SviluppatoreInputDTO`. Il server assegna ai nuovi elementi l’ID dell’azienda appena salvata e restituisce i DTO di output con gli ID effettivi dopo il commit.

L’assegnazione in blocco riceve invece `sviluppatoreIds` perché la richiesta si riferisce a sviluppatori già esistenti. L’endpoint usa questi ID per verificare e creare le associazioni con il prodotto indicato nella route.

```cs
//file ModelDTO/CreaAziendaCompletaDTO.cs
namespace AziendaAPI.ModelDTO;

public class CreaAziendaCompletaDTO
{
    public string Nome { get; set; } = null!;
    public string? Indirizzo { get; set; }
    public List<ProdottoInputDTO> Prodotti { get; set; } = [];
    public List<SviluppatoreInputDTO> Sviluppatori { get; set; } = [];
    public bool AssociaTuttiGliSviluppatoriAiProdotti { get; set; }
}

public class AziendaCompletaResultDTO
{
    public AziendaDTO Azienda { get; set; } = null!;
    public List<ProdottoDTO> Prodotti { get; set; } = [];
    public List<SviluppatoreDTO> Sviluppatori { get; set; } = [];
    public int AssociazioniCreate { get; set; }
}
```

```cs
//file ModelDTO/TrasferimentoAziendaResultDTO.cs
namespace AziendaAPI.ModelDTO;

public class TrasferimentoAziendaResultDTO
{
    public int AziendaOrigineId { get; set; }
    public int AziendaDestinazioneId { get; set; }
    public int ProdottiTrasferiti { get; set; }
    public int SviluppatoriTrasferiti { get; set; }
    public bool AziendaOrigineEliminata { get; set; }
}
```

```cs
//file ModelDTO/AssegnaSviluppatoriDTO.cs
namespace AziendaAPI.ModelDTO;

public class AssegnaSviluppatoriDTO
{
    public List<int> SviluppatoreIds { get; set; } = [];
    public bool Atomico { get; set; } = true;
}

public class AssegnaSviluppatoriResultDTO
{
    public int ProdottoId { get; set; }
    public List<int> SviluppatoriAssegnati { get; set; } = [];
    public List<string> SviluppatoriSaltati { get; set; } = [];
}
```

---

## Livello 2: Cancellazioni atomiche con `BeginTransactionAsync` ed `ExecuteDeleteAsync`

Nel progetto base (`use-databases-p2`), per rispettare `.OnDelete(DeleteBehavior.Restrict)` su `SviluppaProdotti`, le `DELETE` materializzavano le righe ponte con `ToListAsync()` per poi chiamare `RemoveRange(...)` e `SaveChangesAsync()`. Questo approccio sfrutta la transazione implicita di `SaveChangesAsync()`, ma carica inutilmente tutte le righe figlie nella memoria del server web.

Con `ExecuteDeleteAsync()` è possibile inviare direttamente una `DELETE ... WHERE ...` al database in un unico comando SQL per ciascuna tabella. Poiché però ogni `ExecuteDeleteAsync()` viene eseguito **immediatamente** senza passare da `SaveChangesAsync()`, occorre avvolgere le operazioni in una transazione esplicita tramite `await using var transaction = await db.Database.BeginTransactionAsync();`:

- `await using` garantisce che, se l'handler termina anticipatamente o solleva un'eccezione, la transazione non confermata venga chiusa ed eliminata con rollback automatico al `DisposeAsync()`.
- Chiamare esplicitamente `await transaction.RollbackAsync()` nei rami di errore e nel blocco `catch` rende comunque il flusso chiaro e deterministico.

### Eliminazione di un prodotto e di uno sviluppatore

```cs
// In ProdottoEndpoints.cs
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
```

Lo stesso identico schema si applica in `SviluppatoreEndpoints.cs` per `DELETE /sviluppatori/{id}` filtrando su `sp.SviluppatoreId == id` e `s.Id == id`.

### Eliminazione di un'azienda

Nel caso di `DELETE /aziende/{id}`, la cancellazione di un'azienda deve eliminare preventivamente le associazioni in `SviluppaProdotti` legate a **qualsiasi prodotto o sviluppatore** di quell'azienda (altrimenti la cascade delete verso `Prodotti`/`Sviluppatori` verrebbe bloccata da `DeleteBehavior.Restrict`).

Per generare SQL standard portabile sia su MariaDB sia su SQL Server (entrambi non consentono facilmente `DELETE` con `JOIN` espressi in modo identico via LINQ senza sottoquery), si utilizzano due predicati `Any(...)` che EF Core traduce in clausole `EXISTS`:

```cs
// In AziendaEndpoints.cs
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
```

---

## Livello 3: Operazioni composite multi-step con più `SaveChangesAsync`

Si consideri un endpoint `POST /aziende/completa` che in una sola chiamata HTTP crea:

1. una nuova `Azienda` (`SaveChangesAsync()` #1 → ottiene `azienda.Id`);
2. l'elenco dei suoi `Prodotti` e dei suoi `Sviluppatori` (`SaveChangesAsync()` #2 → ottiene gli `Id` generati dal DBMS);
3. opzionalmente, tutte le righe nella tabella di join `SviluppaProdotti` tra gli sviluppatori e i prodotti appena creati (`SaveChangesAsync()` #3).

**Cosa succederebbe senza transazione esplicita?** Se il primo `SaveChangesAsync()` andasse a buon fine e il secondo fallisse (ad esempio perché uno dei prodotti ha `Nome = null` o supera i 100 caratteri), nel database resterebbe comunque salvata l'`Azienda` vuota (un dato parziale "orfano"). Avvolgendo i tre salvataggi dentro `BeginTransactionAsync()` / `CommitAsync()`, il `RollbackAsync()` nel blocco `catch (DbUpdateException)` annulla **anche l'inserimento dell'azienda** eseguito nello Step 1.

```cs
// In AziendaEndpoints.cs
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

        if (prodotti.Count > 0) db.Prodotti.AddRange(prodotti);
        if (sviluppatori.Count > 0) db.Sviluppatori.AddRange(sviluppatori);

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
```

---

## Livello 4: Livelli di isolamento e prevenzione delle race condition (*check-then-act*)

Si consideri l'endpoint `POST /sviluppa-prodotto/{sviluppatoreId}/{prodottoId}` che deve garantire la regola di dominio di `AziendaAPI`: *uno sviluppatore può lavorare solo a prodotti della propria azienda*. Il flusso esegue:

1. lettura di `Prodotto` e `Sviluppatore` (per verificare esistenza e uguaglianza di `AziendaId`);
2. verifica che la coppia non sia già presente in `SviluppaProdotti`;
3. inserimento della nuova riga.

Questo è un classico schema **check-then-act**: tra la lettura (step 1-2) e la scrittura (step 3), una richiesta concorrente potrebbe modificare o inserire la stessa associazione, oppure trasferire lo sviluppatore o il prodotto a un'altra azienda (fenomeni di *Non-Repeatable Read* o *Phantom Read* illustrati in [`sql-p9`](../../../../sql/sql-docs/sql-p9/index.md#transazioni-e-controllo-della-concorrenza-acid)).

Per proteggere l'operazione in modo portabile:

- La transazione viene aperta con `IsolationLevel.RepeatableRead`:
  - Su **MariaDB (InnoDB)** è già il livello predefinito (`REPEATABLE READ`), che garantisce uno *snapshot* coerente per tutte le letture all'interno della transazione.
  - Su **Microsoft SQL Server**, il livello predefinito è invece `READ COMMITTED`, che rilascia i lock condivisi subito dopo ogni `SELECT`; passando esplicitamente `IsolationLevel.RepeatableRead`, SQL Server mantiene i lock condivisi sulle righe lette (`Prodotto` e `Sviluppatore`) fino al termine della transazione, impedendo che un'altra transazione ne alteri l'`AziendaId` prima del `COMMIT`.
- Si gestisce inoltre l'eventuale `DbUpdateException` (ad esempio se due richieste identiche e simultanee arrivano entrambe dopo `AnyAsync == false` e una delle due collide sulla chiave primaria composta di `SviluppaProdotti`), eseguendo il rollback e restituendo `409 Conflict` anziché un `500 Internal Server Error` non gestito.

```cs
// In SviluppaProdottiEndpoints.cs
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
```

---

## Livello 5: Rollback parziali con i Savepoint

In [`sql-p9`](../../../../sql/sql-docs/sql-p9/index.md#transazioni-e-controllo-della-concorrenza-acid) è stato introdotto il costrutto `SAVEPOINT` in SQL, che permette di annullare **solo una parte** di una transazione in corso senza perdere il lavoro già svolto prima di quel punto.

Si consideri un caso reale in `AziendaAPI`: assegnare in blocco una lista di sviluppatori a un prodotto tramite `POST /prodotti/{prodottoId}/assegna-sviluppatori` passando un flag booleano `atomico`:

- Se `atomico == true` (*tutto o niente*): basta che uno sviluppatore non esista, appartenga a un'altra azienda o sia già assegnato al prodotto per annullare l'intera transazione con `RollbackAsync()`.
- Se `atomico == false` (*best-effort transazionale*): prima di tentare ogni singolo inserimento si crea un **savepoint** (`CreateSavepointAsync`). Se l'inserimento sul database fallisce (es. chiave primaria duplicata perché già assegnato), si torna indietro solo fino a quel savepoint (`RollbackToSavepointAsync`), si registra il motivo nella lista `SviluppatoriSaltati` e si prosegue con gli sviluppatori successivi, confermando alla fine tutti quelli validi con un unico `CommitAsync()`.

### Il problema nascosto con il `ChangeTracker` di EF Core

:memo: :warning: :fire: **Dettaglio pratico fondamentale:** `RollbackToSavepointAsync()` annulla il comando **sul database**, ma **non ripulisce il `ChangeTracker` in memoria** di EF Core! L'entità `riga` aggiunta con `db.SviluppaProdotti.Add(riga)` resterebbe quindi in stato `Added`: al ciclo successivo, quando viene richiamato `await db.SaveChangesAsync()`, EF Core proverebbe a eseguire di nuovo la stessa `INSERT` già fallita! Per evitarlo, subito dopo `RollbackToSavepointAsync(...)` è indispensabile impostare:

```cs
db.Entry(riga).State = EntityState.Detached;
```

Ecco l'implementazione completa in `SviluppaProdottiEndpoints.cs`:

```cs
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
```

> **Sotto il cofano:** su MariaDB EF Core genera `SAVEPOINT sp_dev_1` e `ROLLBACK TO SAVEPOINT sp_dev_1`; su SQL Server genera `SAVE TRANSACTION sp_dev_1` e `ROLLBACK TRANSACTION sp_dev_1`. Il codice C# dell'applicazione resta invariato.

---

## Livello 6: Operazioni massive (`ExecuteUpdateAsync`) e resilienza della connessione

Si consideri infine un'operazione tipica di ristrutturazione aziendale: `POST /aziende/{sourceId}/trasferisci-a/{targetId}?eliminaOrigine=true|false`. Deve spostare tutti i prodotti e tutti gli sviluppatori dall'azienda `sourceId` all'azienda `targetId` (mantenendo intatte le associazioni in `SviluppaProdotti`, perché entrambi i lati si spostano sulla stessa azienda) ed eventualmente eliminare l'azienda di origine.

Poiché si combinano due `ExecuteUpdateAsync()` e un `ExecuteDeleteAsync()` opzionale, serve una transazione esplicita atomica con `IsolationLevel.RepeatableRead`.

### Il ruolo di `EnableRetryOnFailure` e `CreateExecutionStrategy`

Negli ambienti reali (soprattutto in cloud o su container), è buona norma configurare EF Core affinché ritenti automaticamente le operazioni in caso di guasti transitori di rete o deadlock (`EnableRetryOnFailure(...)`).

Tuttavia, **se è attiva una retry execution strategy e si chiama direttamente `db.Database.BeginTransactionAsync()`**, EF Core lancia un'eccezione a runtime:

```text
InvalidOperationException: The configured execution strategy 'MySqlRetryingExecutionStrategy' (o 'SqlServerRetryingExecutionStrategy') does not support user-initiated transactions.
```

Il motivo è semplice: se cadesse la connessione nel bel mezzo di una transazione gestita manualmente dall'utente, EF Core non potrebbe ripetere da sola solo l'ultimo comando SQL senza ripetere dall'inizio l'intera unità di lavoro. La soluzione ufficiale consiste nell'avvolgere l'intera transazione dentro `db.Database.CreateExecutionStrategy().ExecuteAsync(...)`: in caso di errore transitorio, EF Core riesegue automaticamente tutto il blocco lambda dall'inizio.

```cs
// In AziendaEndpoints.cs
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
```

:memo: `CreateExecutionStrategy()` funziona **sempre**: anche quando `EnableRetryOnFailure` non è ancora attivo (usa la `NonRetryingExecutionStrategy` di default ed esegue il delegato una volta sola), rendendo così il codice già pronto per la produzione.

---

## Confronto tra MariaDB e Microsoft SQL Server nelle transazioni con EF Core

### Configurazione in `Program.cs`: MariaDB vs SQL Server

In entrambi i progetti di esempio è attivo in sviluppo il logging delle query (`LogTo`), così da poter vedere direttamente in console i comandi transazionali emessi da EF Core, ed è presente il commento con la configurazione per `EnableRetryOnFailure`:

```cs
// AziendaAPITransactions/Program.cs (MariaDB)
var serverVersion = new MariaDbServerVersion(new Version(12, 3, 3));
builder.Services.AddDbContext<AziendaDbContext>(opt =>
{
    opt.UseMySql(connectionString, serverVersion);
    // Per abilitare il retry automatico sui guasti transitori:
    // opt.UseMySql(connectionString, serverVersion, mySqlOptions =>
    //     mySqlOptions.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null));

    if (builder.Environment.IsDevelopment())
    {
        opt.LogTo(Console.WriteLine, LogLevel.Information)
            .EnableSensitiveDataLogging()
            .EnableDetailedErrors();
    }
});
```

```cs
// AziendaAPISQLServerTransactions/Program.cs (Microsoft SQL Server)
builder.Services.AddDbContext<AziendaDbContext>(opt =>
{
    opt.UseSqlServer(connectionString);
    // Per abilitare il retry automatico sui guasti transitori:
    // opt.UseSqlServer(connectionString, sqlOptions =>
    //     sqlOptions.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null));

    if (builder.Environment.IsDevelopment())
    {
        opt.LogTo(Console.WriteLine, LogLevel.Information)
            .EnableSensitiveDataLogging()
            .EnableDetailedErrors();
    }
});
```

### Differenze operative e gestione degli errori

| Aspetto | MariaDB (InnoDB) | Microsoft SQL Server |
|---|---|---|
| **Livello di isolamento predefinito** | `REPEATABLE READ` (con letture snapshot MVCC; le `SELECT` normali non bloccano gli scrittori) | `READ COMMITTED` (con lock condivisi; in alternativa su Azure SQL / DB configurati ad hoc è disponibile `READ_COMMITTED_SNAPSHOT`) |
| **Comandi SQL per Savepoint** | `SAVEPOINT nome;` / `ROLLBACK TO SAVEPOINT nome;` | `SAVE TRANSACTION nome;` / `ROLLBACK TRANSACTION nome;` |
| **Vincoli di integrità e cascade** | Verifica immediata dei vincoli; supporta più percorsi cascade sulla stessa tabella | Verifica immediata; vieta cicli o percorsi cascade multipli (*multiple cascade paths*, motivo di `DeleteBehavior.Restrict`) |
| **Eccezione su violazione vincoli (`DbUpdateException.InnerException`)** | `MySqlConnector.MySqlException` (es. `1062` chiave duplicata, `1213` deadlock, `1451`/`1452` FK) | `Microsoft.Data.SqlClient.SqlException` (es. `2627`/`2601` chiave duplicata, `1205` deadlock, `547` FK) |
| **Implicazioni con `IsolationLevel.RepeatableRead`** | Coerente via MVCC per le letture semplici; lock di riga sugli aggiornamenti | Mantiene lock condivisi fino a `COMMIT`/`ROLLBACK`: riduce le anomalie ma aumenta la probabilità di attese/deadlock se le transazioni durano troppo |

---

## Concorrenza ottimistica, concorrenza pessimistica e prenotazioni temporizzate (*Soft Lock*)

Quando più utenti o più richieste HTTP cercano di leggere e modificare gli stessi dati nello stesso momento, una transazione SQL di base spesso non basta da sola a decidere *chi vince* o *come evitare che uno sovrascriva l'altro*. In base alla frequenza dei conflitti, alla durata dell'operazione e al fatto che l'interazione avvenga in **una sola richiesta HTTP** oppure attraverso **più richieste dell'utente**, si sceglie tra tre grandi strategie: **concorrenza pessimistica**, **concorrenza ottimistica** e **prenotazione temporizzata (*Soft Lock* / *Hold* con TTL)**.

### Concorrenza pessimistica: bloccare prima di modificare

**Idea di base:** parte dall'ipotesi *pessimistica* che un conflitto sia probabile e quindi **lo previene** bloccando la risorsa fin dal momento della lettura. Finché la transazione non termina (`COMMIT` o `ROLLBACK`), nessun'altra transazione può modificare (e, a seconda del lock, neppure leggere per modificare) la stessa riga.

- **Come funziona sul DBMS** (si veda anche la sezione sulle [Letture Bloccanti in `sql-p9`](../../../../sql/sql-docs/sql-p9/index.md#letture-bloccanti-locking-reads-for-update-lock-in-share-mode-nowait-e-skip-locked)):
  - Su **MariaDB / MySQL (InnoDB)** si utilizza `SELECT ... FOR UPDATE`: acquisisce un lock esclusivo sulle righe lette, costringendo eventuali altri scrittori ad attendere in coda (eventualmente combinabile con `NOWAIT` o `SKIP LOCKED`).
  - Su **Microsoft SQL Server** si utilizza `SELECT ... WITH (UPDLOCK, ROWLOCK)`: acquisisce un *update lock* a livello di riga che evita il tipico deadlock da promozione `S → X` di `RepeatableRead`.
- **Quando usarla:** in operazioni **esclusivamente server-side e molto brevi** (pochi millisecondi) ad **alta contesa**, in cui leggere un valore, applicare calcoli complessi in C# e riscriverlo non può fallire per conflitto (ad esempio assegnazione di un numero di protocollo progressivo, addebito su un portafoglio con controlli multi-condizione).

```cs
// Esempio di concorrenza pessimistica (operazione server-side breve ad alta contesa)
await using var transaction = await db.Database.BeginTransactionAsync();
try
{
    // Lettura bloccante fino a CommitAsync/RollbackAsync:
    // - MariaDB: SELECT * FROM Prodotti WHERE Id = {id} FOR UPDATE
    // - SQL Server: SELECT * FROM Prodotti WITH (UPDLOCK, ROWLOCK) WHERE Id = {id}
    var prodotto = await db.Prodotti
        .FromSqlInterpolated($"SELECT * FROM Prodotti WHERE Id = {id} FOR UPDATE")
        .SingleOrDefaultAsync();

    if (prodotto is null)
    {
        await transaction.RollbackAsync();
        return Results.NotFound();
    }

    // Logica C# protetta dal lock esclusivo sulla riga: nessuna altra richiesta può modificarla fino alla conferma della transazione
    prodotto.Descrizione = $"{prodotto.Descrizione} [verificato]";
    await db.SaveChangesAsync();

    await transaction.CommitAsync();
    return Results.NoContent();
}
catch
{
    await transaction.RollbackAsync();
    throw;
}
```

- **Limiti:**
  - Riduce il parallelismo (le richieste in attesa restano bloccate sulla connessione DB).
  - Aumenta il rischio di **deadlock** se due transazioni bloccano righe in ordine inverso, oppure di *lock wait timeout*.
  - **Non funziona tra richieste HTTP separate (`GET` → `PUT`):** non si può tenere una transazione e un lock di database aperti mentre un utente compila un form web per minuti.

### Concorrenza ottimistica: verificare al momento del salvataggio

**Idea di base:** parte dall'ipotesi *ottimistica* che i conflitti siano rari. **Non mette alcun lock durante la lettura** (neppure se passano minuti tra una `GET` e una `PUT`), ma al momento della scrittura verifica che il record sul database **non sia cambiato** rispetto alla versione letta all'inizio.

- **Come funziona in EF Core:** si aggiunge all'entità un *concurrency token* (ad esempio `[ConcurrencyCheck] public int Version { get; set; } = 1;` portabile tra MariaDB e SQL Server, oppure `[Timestamp] public byte[] RowVersion` su SQL Server). EF Core include automaticamente il controllo della vecchia versione nella clausola `WHERE` dell'`UPDATE`. Se nel frattempo un altro utente ha modificato o eliminato la riga, l'`UPDATE` aggiorna `0` righe e EF Core lancia **`DbUpdateConcurrencyException`**.

#### Esempio 1 (`AziendaAPI` — modifica da form `GET` → `PUT`)

Protegge **sia la Finestra A (`FindAsync → SaveChangesAsync`) sia la Finestra B (`GET → PUT`)**:

```cs
// Nel modello Azienda.cs (portabile tra MariaDB e SQL Server)
[ConcurrencyCheck]
public int Version { get; set; } = 1;
```

In questa variante, esponi `Version` nel DTO di risposta `AziendaDTO` e valorizzala nel mapping dall’entità. Per la PUT usa il DTO dedicato qui sotto. Il client rimanda la versione letta nella GET come valore atteso. Il server calcola quella successiva.

```cs
public sealed record AggiornaAziendaConVersioneDTO(string Nome, string? Indirizzo, int Version);
```

```cs
app.MapPut("/aziende/{id}", async (AziendaDbContext db, AggiornaAziendaConVersioneDTO input, int id) =>
{
    var azienda = await db.Aziende.FindAsync(id);
    if (azienda is null) return Results.NotFound();

    // Dice a EF Core quale versione aveva letto il client nella GET iniziale (Finestra B)
    db.Entry(azienda).Property(a => a.Version).OriginalValue = input.Version;

    azienda.Nome = input.Nome;
    azienda.Indirizzo = input.Indirizzo;
    azienda.Version = input.Version + 1;

    try
    {
        // EF Core genera:
        // UPDATE Aziende SET Nome = @p0, Indirizzo = @p1, Version = @p2
        // WHERE Id = @id AND Version = @oldVersion
        await db.SaveChangesAsync();
        return Results.NoContent();
    }
    catch (DbUpdateConcurrencyException)
    {
        if (!await db.Aziende.AnyAsync(a => a.Id == id))
        {
            return Results.NotFound();
        }

        // Un'altra richiesta ha già modificato il record: 0 righe aggiornate
        return Results.Conflict("Il record è stato modificato da un altro utente. Ricaricare i dati e riprovare.");
    }
});
```

#### Esempio 2 (E-commerce / magazzino — aggiornamento condizionato con `ExecuteUpdateAsync`)

Quando l'operazione deve soltanto scalare o incrementare una quantità (senza dover rileggere tutto in C#), la forma più snella e veloce di controllo ottimistico/condizionato è un unico comando `ExecuteUpdateAsync()` con la condizione direttamente nel `.Where(...)`:

```cs
// Esempio ipotetico su una colonna Giacenza di Prodotti: nessun Lost Update, 1 solo comando SQL
int righeAggiornate = await db.Prodotti
    .Where(p => p.Id == id && p.Giacenza >= quantitaRichiesta)
    .ExecuteUpdateAsync(s => s.SetProperty(p => p.Giacenza, p => p.Giacenza - quantitaRichiesta));

if (righeAggiornate == 0)
{
    return Results.Conflict("Prodotto inesistente o giacenza insufficiente.");
}
```

### Confronto diretto: Concorrenza Ottimistica vs Concorrenza Pessimistica

| Criterio | Concorrenza Ottimistica | Concorrenza Pessimistica |
|---|---|---|
| **Ipotesi di partenza** | I conflitti sono rari | I conflitti sono frequenti o critici |
| **Meccanismo tecnico** | Token di versione (`[ConcurrencyCheck]`, `[Timestamp]`) o `WHERE` condizionato | Lock di database dentro una transazione (`FOR UPDATE` / `WITH (UPDLOCK, ROWLOCK)`) |
| **Quando si rileva il conflitto** | **Alla fine**, al momento dell'`UPDATE` (`DbUpdateConcurrencyException`) | **All'inizio**, durante la lettura bloccante (il secondo utente attende) |
| **Comportamento in caso di contesa** | La seconda scrittura fallisce (`409 Conflict`) e va riprovata | La seconda richiesta resta in coda finché la prima non fa `COMMIT`/`ROLLBACK` |
| **Scalabilità sotto carico** | Molto alta (zero lock tenuti durante l'elaborazione) | Più bassa (connessioni e righe restano bloccate) |
| **Rischio di deadlock** | Praticamente nullo | Presente se si bloccano più righe in ordine diverso |
| **Adatta tra `GET` e `PUT` (HTTP stateless)?** | **Sì** | **No** (mai tenere lock DB aperti tra richieste HTTP) |
| **Casi d'uso tipici** | Modifica schede/profili/articoli da UI, carrelli, update condizionati | Operazioni server-side brevissime ad alta contesa sulla stessa riga |

### Prenotazione temporizzata (*Soft Lock* / *Hold* con TTL): il caso reale [`CineBase`](https://github.com/malafronte/cinebase)

Esiste però un terzo scenario molto comune nelle applicazioni reali in cui **nessuna delle due strategie precedenti, da sola, è sufficiente**: si pensi a una piattaforma di **vendita biglietti per il cinema**, per concerti o per voli aerei.

1. L'utente sceglie in mappa i posti `B4` e `B5` per uno spettacolo.
2. Poi impiega **5–10 minuti** per controllare il riepilogo, scegliere se usare credito o carta e completare il checkout su un gateway esterno (es. Stripe).

Perché non bastano le soluzioni classiche?
- **Concorrenza pessimistica del DBMS? Impossibile:** non è possibile lasciare aperta una transazione con `SELECT ... FOR UPDATE` per 10 minuti. Si esaurirebbe in pochi secondi il pool delle connessioni al DB, si bloccherebbe la tabella per tutti gli altri utenti e, se il cliente chiudesse il browser, il lock resterebbe appeso.
- **Sola concorrenza ottimistica? Pessima esperienza utente:** l'utente selezionerebbe i posti `B4` e `B5`, inserirebbe i dati della carta su Stripe e dopo 4 minuti scoprirebbe al click finale che qualcun altro ha acquistato quei posti 10 secondi prima.

La soluzione usata nei sistemi reali — implementata concretamente nel progetto didattico [`CineBase`](https://github.com/malafronte/cinebase) (vedi [`ShowPostoStato.cs`](https://github.com/malafronte/cinebase/blob/main/backend/FilmAPI/Model/ShowPostoStato.cs), [`SeatHoldService.cs`](https://github.com/malafronte/cinebase/blob/main/backend/FilmAPI/Services/SeatHoldService.cs) e [`CheckoutService.cs`](https://github.com/malafronte/cinebase/blob/main/backend/FilmAPI/Services/CheckoutService.cs)) — è la **prenotazione temporizzata (*Soft Lock* / *Hold* con scadenza TTL)**:

> Si sposta il "blocco" di lunga durata (10 minuti) dai lock interni del DBMS a **uno stato applicativo persistito in una tabella del database** (`Stato = Hold` + `ScadeAtUtc`), acquisito tramite **transazioni DB brevissime** (pochi millisecondi) e protetto da un **vincolo `UNIQUE`**.

```mermaid
sequenceDiagram
    actor A as "Utente A"
    actor B as "Utente B"
    participant API as "Backend API"
    participant DB as "MariaDB / SQL Server"

    A->>API: POST /checkout/holds (posti B4, B5)
    API->>DB: Transazione breve: pulisce hold scaduti + verifica + INSERT/UPDATE Stato=Hold, ScadeAtUtc=+10min
    DB-->>API: COMMIT (HoldToken)
    API-->>A: 200 OK (posti bloccati per 10 min)

    B->>API: POST /checkout/holds (posto B4)
    API->>DB: Transazione breve: trova B4 in Hold con ScadeAtUtc > now
    DB-->>API: ROLLBACK
    API-->>B: 409 Conflict (posto occupato)

    Note over A,DB: Se Utente A paga entro 10 min: Stato passa da Hold a Sold (altrimenti l'hold scade)
```

#### Come è progettato il meccanismo passo per passo (ispirato a `CineBase`)

1. **Tabella di stato con chiave univoca `(ShowId, SalaPostoId)`:**
   nel modello di `CineBase` (`ShowPostoStato`), ogni riga rappresenta lo stato di un posto in un determinato spettacolo (`Available` equivale a riga assente o hold scaduto, `Hold` equivale a prenotazione temporanea con `HoldToken` e `ScadeAtUtc`, `Sold` equivale a biglietto venduto). Nel `DbContext` è definito un **indice `UNIQUE` composto** su `(ShowId, SalaPostoId)`: anche se due utenti cliccassero esattamente nello stesso millisecondo superando i controlli in parallelo, **il database impedirà fisicamente di inserire due righe per lo stesso posto** sollevando una violazione di chiave univoca (`DbUpdateException`).

   ```cs
   // Modello semplificato ispirato a ShowPostoStato.cs di CineBase
   public enum ShowPostoState { Hold = 1, Sold = 2 }

   public class ShowPostoStato
   {
       public int Id { get; set; }
       public int ShowId { get; set; }
       public int SalaPostoId { get; set; }
       public int UserId { get; set; }
       public ShowPostoState Stato { get; set; }
       public string? HoldToken { get; set; }
       public DateTime? ScadeAtUtc { get; set; }
       public DateTime UpdatedAtUtc { get; set; }
   }

   // In OnModelCreating: garanzia fisica lato DBMS contro doppie assegnazioni dello stesso posto
   modelBuilder.Entity<ShowPostoStato>()
       .HasIndex(e => new { e.ShowId, e.SalaPostoId })
       .IsUnique();
   ```

2. **Acquisizione atomica dell'hold (`POST /checkout/holds`):**
   all'interno di una transazione **brevissima** (`BeginTransactionAsync`), il backend:
   - elimina eventuali hold ormai scaduti per quello show (`ScadeAtUtc <= now`);
   - verifica lo stato di tutti i posti richiesti (`requestedSeatIds`): se anche uno solo è `Sold` oppure è in `Hold` valido (`ScadeAtUtc > now`) di un altro utente, esegue `RollbackAsync()` e restituisce `409 Conflict` con l'elenco dei conflitti;
   - se tutti sono liberi (o erano già tenuti dallo stesso utente), li inserisce/aggiorna in `Hold` con un `HoldToken` univoco e `ScadeAtUtc = now.AddMinutes(10)` e conferma con `CommitAsync()`.

   ```cs
   // Logica essenziale ispirata a SeatHoldService.CreateHoldAsync di CineBase
   var now = DateTime.UtcNow;
   var expiresAt = now.AddMinutes(10);

   await using var transaction = await db.Database.BeginTransactionAsync();
   try
   {
       // 1. Pulizia on-demand degli hold scaduti per questo spettacolo
       await db.ShowPostiStato
           .Where(sps => sps.ShowId == showId && sps.Stato == ShowPostoState.Hold && sps.ScadeAtUtc <= now)
           .ExecuteDeleteAsync();

       // 2. Verifica i posti richiesti
       var statiEsistenti = await db.ShowPostiStato
           .Where(sps => sps.ShowId == showId && requestedSeatIds.Contains(sps.SalaPostoId))
           .ToListAsync();

       var conflitti = statiEsistenti
           .Where(s => s.Stato == ShowPostoState.Sold || (s.Stato == ShowPostoState.Hold && s.UserId != userId))
           .Select(s => $"Posto {s.SalaPostoId} già occupato.")
           .ToList();

       if (conflitti.Count > 0)
       {
           await transaction.RollbackAsync();
           return Results.Conflict(conflitti);
       }

       // 3. Registra o aggiorna i posti in Hold per 10 minuti
       var holdToken = $"{userId}_{showId}_{Guid.NewGuid():N}";
       foreach (var postoId in requestedSeatIds)
       {
           var stato = statiEsistenti.FirstOrDefault(s => s.SalaPostoId == postoId);
           if (stato is null)
           {
               db.ShowPostiStato.Add(new ShowPostoStato
               {
                   ShowId = showId,
                   SalaPostoId = postoId,
                   UserId = userId,
                   Stato = ShowPostoState.Hold,
                   HoldToken = holdToken,
                   ScadeAtUtc = expiresAt,
                   UpdatedAtUtc = now
               });
           }
           else
           {
               stato.ScadeAtUtc = expiresAt;
               stato.HoldToken = holdToken;
               stato.UpdatedAtUtc = now;
           }
       }

       await db.SaveChangesAsync();
       await transaction.CommitAsync();
       return Results.Ok(new { holdToken, scadeAtUtc = expiresAt });
   }
   catch (DbUpdateException)
   {
       // Ultima barriera: due richieste simultanee al millisecondo sull'indice UNIQUE (ShowId, SalaPostoId)
       await transaction.RollbackAsync();
       return Results.Conflict("Uno dei posti è stato appena selezionato da un altro utente.");
   }
   ```

3. **Durante i 10 minuti (HTTP stateless, zero lock DB aperti):**
   - La mappa della sala (`GET /checkout/shows/{showId}/seat-map`) mostra i posti come `Available`, `HeldByMe` (già bloccati dall'utente corrente), `HeldByOther` (occupati temporaneamente da altri) o `Sold`.
   - Il frontend può rinnovare il timer (`POST /checkout/holds/{holdToken}/refresh`) o liberare subito i posti se l'utente annulla (`DELETE /checkout/holds/{holdToken}`).

4. **Creazione ordine, pagamento e passaggio atomico `Hold` → `Sold`:**
   quando l'utente procede al checkout (`POST /checkout/orders`), un'altra transazione breve verifica che l'hold appartenga all'utente e non sia scaduto (`ScadeAtUtc > now`) e crea l'ordine associandolo a `HoldToken` e a una `IdempotencyKey` univoca (per evitare ordini o pagamenti duplicati su doppio click o retry di rete). A pagamento confermato, lo stato dei posti passa da `Hold` a `Sold` e vengono emessi i biglietti (protetti a loro volta da `UNIQUE(ShowId, SalaPostoId)`).

5. **Scadenza automatica senza blocchi permanenti:**
   se l'utente abbandona il browser senza pagare, dopo 10 minuti `ScadeAtUtc <= now`: sia la pulizia *on-demand* (alla chiamata di `GetSeatMapAsync` / `CreateHoldAsync`) sia un eventuale task di pulizia periodica in background rimuovono gli hold scaduti, rendendo i posti di nuovo acquistabili da chiunque.

#### Altri esempi reali dello stesso pattern (*Soft Lock* temporizzato)

- **Prenotazione di biglietti aerei / treni / concerti:** blocco temporaneo del posto o della tariffa per 10–15 minuti mentre il passeggero inserisce i documenti e paga.
- **Prenotazione di camere d'albergo o slot orari (visite mediche, campi sportivi):** riserva dello slot con stato `Reserved` + `ExpiresAtUtc` prima della conferma finale.
- **E-commerce con scorte molto limitate (*flash sale* / edizioni limitate):** creazione di un record di riserva temporanea (`CarrelloRiserva` con `ScadeAtUtc`) invece di scalare subito in modo definitivo il magazzino prima del pagamento.

---

## Altri scenari avanzati: `TransactionScope` e buone pratiche

### Transazioni ambientali e distribuite con `TransactionScope`

In applicazioni più articolate può capitare di dover coordinare operazioni svolte da **due servizi distinti** (ciascuno con la propria istanza di `DbContext` o persino un misto di EF Core e ADO.NET/Dapper) che condividono la stessa connessione o lo stesso server DB. In questo scenario .NET mette a disposizione `System.Transactions.TransactionScope`:

```cs
using System.Transactions;

using var scope = new TransactionScope(
    TransactionScopeOption.Required,
    new TransactionOptions { IsolationLevel = System.Transactions.IsolationLevel.ReadCommitted },
    TransactionScopeAsyncFlowOption.Enabled); // obbligatorio con async/await!

// Operazioni su servizio A / DbContext 1 ...
// Operazioni su servizio B / DbContext 2 ...

scope.Complete(); // equivale al COMMIT; senza Complete() avviene il ROLLBACK alla Dispose
```

:memo: **Attenzione:** `TransactionScope` con `TransactionScopeAsyncFlowOption.Enabled` funziona bene su un singolo database, ma se coinvolge **due database/server diversi** tenta di promuovere la transazione a **transazione distribuita (MSDTC/XA)**, che in cloud o con container Linux spesso non è supportata o introduce forte latenza. Nei sistemi distribuiti moderni si preferiscono invece pattern asincroni come l'**Outbox Pattern** o le **Saga**.

### Buone pratiche e anti-pattern da evitare

- **Tenere le transazioni più brevi possibile:** più a lungo resta aperta una transazione, più a lungo restano occupati i lock e le risorse di rollback sul DBMS. Eseguire validazioni dell'input e calcoli preparatori **prima** di `BeginTransactionAsync()`.
- **Mai eseguire chiamate HTTP esterne, invio email o attese di I/O esterne dentro una transazione DB aperta:** se un servizio esterno impiega 10 secondi o va in timeout, si bloccano le tabelle del database per tutta l'applicazione.
- **Usare sempre `await using` sulle transazioni:** impedisce connessioni appese e transazioni mai chiuse in caso di eccezioni o `return` anticipati.
- **Ridurre il rischio di deadlock:** quando più endpoint aggiornano insiemi di righe (ad esempio più prodotti o sviluppatori), accedervi sempre in un **ordine deterministico** (es. ordinando per `Id` crescente, oppure usando `.Distinct().Order()` nel batch).
- **Non ignorare il `ChangeTracker` dopo un `RollbackToSavepointAsync()`:** staccare sempre le entità fallite con `EntityState.Detached` prima di chiamare di nuovo `SaveChangesAsync()`.

---

## Guida pratica per gli studenti: scegliere la soluzione giusta senza complicarsi la vita

Dopo aver esaminato tutti i meccanismi possibili (transazioni implicite, esplicite, livelli di isolamento, savepoint, retry strategy, concorrenza ottimistica, lock pessimistici e soft lock temporizzati), è legittimo chiedersi: *"In un'applicazione reale o durante una prova pratica occorre utilizzare sempre tutti questi meccanismi?"*

La risposta è **no**: nella stragrande maggioranza delle API scolastiche e professionali bastano **5 schemi semplici e ripetibili**. La regola d'oro è **non aggiungere complessità finché l'operazione non la richiede davvero**.

### Albero decisionale rapido

```mermaid
flowchart TD
    D1{"Solo lettura (GET)?"} -- "Sì" --> A1["Usare .AsNoTracking() - Nessuna transazione"]
    D1 -- "No" --> D2{"Una sola INSERT o singolo ExecuteDeleteAsync?"}
    D2 -- "Sì" --> A2["SaveChangesAsync() o ExecuteDeleteAsync() - Già atomico"]
    D2 -- "No" --> D3{"Scalare saldo, giacenza o contatore?"}
    D3 -- "Sì" --> A3["Singolo ExecuteUpdateAsync() con controllo nel Where"]
    D3 -- "No" --> D4{"Singola PUT (FindAsync + SaveChangesAsync)?"}
    D4 -- "Sì" --> A4["try/catch DbUpdateConcurrencyException (+ ConcurrencyCheck se necessario)"]
    D4 -- "No" --> D5{"Prenotare una risorsa per alcuni minuti (es. posti, camere)?"}
    D5 -- "Sì" --> A5["Soft Lock: Stato=Hold + ScadeAtUtc + vincolo UNIQUE + transazione breve"]
    D5 -- "No (più scritture)" --> A6["BeginTransactionAsync() + CommitAsync / RollbackAsync"]
```

### Le 5 regole pratiche "pronte all'uso"

1. **Endpoint semplici (`POST` singola / `DELETE` singola): nessuna transazione esplicita**
   Quando si esegue **un solo** `SaveChangesAsync()` o **un solo** `ExecuteDeleteAsync()`, EF Core e il DBMS garantiscono già l'atomicità. Non occorre aprire `BeginTransactionAsync()`.

   ```cs
   db.Aziende.Add(azienda);
   await db.SaveChangesAsync(); // già atomico
   ```

2. **Endpoint `PUT` (`FindAsync` → modifica → `SaveChangesAsync`): gestire sempre `DbUpdateConcurrencyException`**
   Anche senza aggiungere colonne di versioning, conviene avvolgere `await db.SaveChangesAsync()` in un `try/catch (DbUpdateConcurrencyException)`: ciò mette l'API al riparo da crash `500` se un'altra richiesta elimina o modifica il record nel frattempo.

   ```cs
   try
   {
       await db.SaveChangesAsync();
       return Results.NoContent();
   }
   catch (DbUpdateConcurrencyException)
   {
       return await db.Prodotti.AnyAsync(p => p.Id == id)
           ? Results.Conflict("Conflitto di concorrenza durante l'aggiornamento.")
           : Results.NotFound();
   }
   ```

   *Quando aggiungere `[ConcurrencyCheck] public int Version { get; set; } = 1;`?* Solo quando il dominio **non può** accettare che l'ultima `PUT` sovrascriva la precedente (es. ordini, prenotazioni, schede condivise tra più operatori). In un semplice CRUD didattico si può anche omettere, purché sia chiaro che vige il *Last-Write-Wins*.

3. **Contatori, saldi, giacenze o posti disponibili: preferire un solo `ExecuteUpdateAsync()`**
   Conviene evitare di leggere il valore in C#, sottrarre in memoria e salvare: è preferibile scrivere un solo comando atomico con la condizione nel `.Where(...)`. Risulta più corto, più veloce e immune al *Lost Update* senza dover gestire lock manuali.

   ```cs
   int aggiornati = await db.Prodotti
       .Where(p => p.Id == id && p.Giacenza >= qta)
       .ExecuteUpdateAsync(s => s.SetProperty(p => p.Giacenza, p => p.Giacenza - qta));

   if (aggiornati == 0) return Results.Conflict("Prodotto non trovato o giacenza insufficiente.");
   ```

4. **Più operazioni legate tra loro (`DELETE` con tabelle ponte, creazioni multi-tabella, trasferimenti): utilizzare lo schema standard a transazione esplicita**
   Ogni volta che si combinano più `SaveChangesAsync()` oppure più `ExecuteDeleteAsync()` / `ExecuteUpdateAsync()`, si utilizza sempre questo scheletro fisso:

   ```cs
   await using var transaction = await db.Database.BeginTransactionAsync();
   try
   {
       // ... operazioni su più tabelle (SaveChangesAsync / ExecuteDeleteAsync / ExecuteUpdateAsync) ...
       await transaction.CommitAsync();
       return Results.NoContent();
   }
   catch
   {
       await transaction.RollbackAsync();
       throw;
   }
   ```

   A questo schema base vanno aggiunti i componenti avanzati **solo se realmente necessari**:
   - `IsolationLevel.RepeatableRead` → solo in presenza di controlli incrociati tra tabelle prima di inserire (*check-then-act*);
   - `CreateSavepointAsync` + `EntityState.Detached` → solo nei cicli batch in cui occorre saltare gli elementi errati invece di annullare tutto;
   - `CreateExecutionStrategy().ExecuteAsync(...)` → solo quando in `Program.cs` è stato abilitato `EnableRetryOnFailure(...)`.

5. **Prenotazione temporizzata prima di una conferma/pagamento (posti cinema, biglietti, slot): utilizzare il *Soft Lock* (Hold con TTL)**
   Non si deve mai tenere aperta una transazione DB mentre l'utente sceglie o paga. Si registra invece in una tabella uno stato `Hold` con `ScadeAtUtc = DateTime.UtcNow.AddMinutes(10)` dentro una transazione brevissima protetta da un indice `UNIQUE` (es. `(ShowId, SalaPostoId)`), si ripuliscono gli hold scaduti (`ScadeAtUtc <= now`) prima delle letture/acquisizioni e si converte lo stato in `Sold` al momento del pagamento.

---

## Come testare i progetti (`AziendaAPI.http` e Scalar)

1. Avviare il container del DBMS desiderato (MariaDB sulla porta `3306` per [`AziendaAPITransactions`](../../../api-samples/minimal-api/AziendaAPITransactions/), oppure SQL Server sulla porta `1433` per [`AziendaAPISQLServerTransactions`](../../../api-samples/minimal-api/AziendaAPISQLServerTransactions/)).
2. Verificare la stringa di connessione in `appsettings.json` ed eseguire l'applicazione dalla cartella del progetto (`AziendaAPI`):

   ```ps1
   dotnet run
   ```

3. Aprire l'interfaccia interattiva Scalar su `/scalar` oppure utilizzare direttamente il file [`AziendaAPI.http`](../../../api-samples/minimal-api/AziendaAPITransactions/AziendaAPI/AziendaAPI.http) incluso in entrambi i progetti, che contiene già le chiamate pronte per:
   - creazione completa riuscita (`POST /aziende/completa`) e creazione fallita con `nome: null` su un prodotto (per verificare nella tabella `Aziende` che **non** sia rimasta salvata alcuna azienda orfana dopo il rollback);
   - assegnazione batch con savepoint (`POST /prodotti/2/assegna-sviluppatori`) sia con `"atomico": false` sia con `"atomico": true`;
   - trasferimento massivo (`POST /aziende/1/trasferisci-a/3?eliminaOrigine=false`);
   - eliminazioni atomiche (`DELETE /prodotti/1`, `DELETE /aziende/2`).
4. Osservare nel terminale dell'applicazione i log generati da `LogTo(Console.WriteLine)`: si vedranno chiaramente i blocchi `START TRANSACTION` / `BEGIN TRANSACTION`, `SAVEPOINT` / `SAVE TRANSACTION`, `COMMIT` e `ROLLBACK`.
