# FilmAPI: frontend e backend separati

La soluzione contiene due applicazioni ASP.NET Core indipendenti:

- `backend/FilmAPI`: API minimal, modello, EF Core e migrazioni MariaDB.
- `frontend/FilmAPI.Web`: pagine statiche, CSS e JavaScript; non accede al database.

Il browser scarica le pagine dal frontend e chiama direttamente il backend con
`fetch`. Il frontend espone `/api-config` per comunicare al browser l'origine
dell'API configurata in `Api:BaseUrl`. Il backend autorizza solo le origini
frontend elencate in `Cors:AllowedOrigins`. Non sono previste copertine o video.

## Avvio in HTTP

Serve l'SDK .NET 11 e un database MariaDB con lo schema di FilmAPIWeb2.
Impostare la connessione nel terminale del backend, senza inserire password
nei file del progetto:

```powershell
cd backend\FilmAPI
$env:ConnectionStrings__FilmAPIConnection = "Server=localhost;Port=3306;Database=film-api-db;User ID=UTENTE;Password=PASSWORD"
dotnet run --launch-profile http
```

In un secondo terminale, dalla cartella della soluzione:

```powershell
cd frontend\FilmAPI.Web
dotnet run --launch-profile http
```

Aprire `http://localhost:5001`. L'API è su `http://localhost:5000` e la
documentazione Scalar su `http://localhost:5000/scalar/v1` in Development.
Per vedere Scalar con l'avvio senza profilo impostare
`$env:ASPNETCORE_ENVIRONMENT = "Development"` prima di avviare il backend.

Il profilo HTTP usa `Api:BaseUrl` da `appsettings.json` e l'origine frontend
autorizzata dal backend.

## Avvio in HTTPS

Configurare e considerare attendibile il certificato di sviluppo .NET, quindi
avviare il backend con `dotnet run --launch-profile https` dopo aver impostato
la connessione. In un secondo terminale avviare il frontend con:

```powershell
cd frontend\FilmAPI.Web
dotnet run --launch-profile https
```

Aprire `https://localhost:7005`. Se si cambiano indirizzi o porte, aggiornare
`Api:BaseUrl` sul frontend e `Cors:AllowedOrigins` sul backend. Un frontend
HTTPS richiede un'API HTTPS per evitare il blocco mixed content del browser.

## Database

Il progetto conserva la migrazione e gli script del progetto originale.
La stringa di connessione deve indicare il database effettivamente usato.
Lo script `scripts/01-crea-database.sql` **elimina e ricrea**
`film-api-db-malafronte`: verificare e adattare il nome prima di eseguirlo.
Lo script `scripts/02-inserimento-valori.sql` inserisce dati di esempio;
verificare anche lì il database selezionato. Non eseguire questi script su
un database contenente dati da conservare.
