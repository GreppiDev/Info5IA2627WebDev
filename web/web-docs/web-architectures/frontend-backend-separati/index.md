# Architettura Disaccoppiata: Frontend e Backend Separati (`FilmAPIWeb2s`)

- [Architettura Disaccoppiata: Frontend e Backend Separati (`FilmAPIWeb2s`)](#architettura-disaccoppiata-frontend-e-backend-separati-filmapiweb2s)
  - [1. Perché separare Frontend e Backend](#1-perché-separare-frontend-e-backend)
  - [2. Anatomia della solution `FilmAPIWeb2s`](#2-anatomia-della-solution-filmapiweb2s)
  - [3. Il Backend (`backend/FilmAPI`): API pura e configurazione CORS](#3-il-backend-backendfilmapi-api-pura-e-configurazione-cors)
  - [4. Il Frontend (`frontend/FilmAPI.Web`): Host statico e Configurazione Runtime](#4-il-frontend-frontendfilmapiweb-host-statico-e-configurazione-runtime)
    - [4.1 Il problema dell'URL del backend](#41-il-problema-dellurl-del-backend)
    - [4.2 L'endpoint `/api-config` in `FilmAPI.Web/Program.cs`](#42-lendpoint-api-config-in-filmapiwebprogramcs)
    - [4.3 Il client API centralizzato `wwwroot/js/api.js`](#43-il-client-api-centralizzato-wwwrootjsapijs)
    - [4.4 Impatto minimo sulle pagine HTML](#44-impatto-minimo-sulle-pagine-html)
  - [5. Sequenza completa delle richieste HTTP](#5-sequenza-completa-delle-richieste-http)
  - [6. Esecuzione in locale (HTTP e HTTPS) e problema del Mixed Content](#6-esecuzione-in-locale-http-e-https-e-problema-del-mixed-content)
    - [6.1 Avvio in HTTP (due terminali)](#61-avvio-in-http-due-terminali)
    - [6.2 Avvio in HTTPS e Mixed Content](#62-avvio-in-https-e-mixed-content)
  - [7. Confronto sintetico: `FilmAPIWeb1` vs `FilmAPIWeb2` vs `FilmAPIWeb2s`](#7-confronto-sintetico-filmapiweb1-vs-filmapiweb2-vs-filmapiweb2s)
  - [Navigazione nel percorso](#navigazione-nel-percorso)

## 1. Perché separare Frontend e Backend

Nel progetto [`FilmAPIWeb2s`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb2s/FilmAPI/) compiamo il salto architetturale più importante verso i sistemi reali: **dividiamo l'applicazione in due processi indipendenti** — un server dedicato al **frontend** e un server dedicato alle **API (backend)**.

Questa scelta porta quattro vantaggi concreti:

1. **Separazione netta delle responsabilità (Separation of Concerns):** il progetto frontend non contiene modelli dati, né `DbContext`, né stringhe di connessione al database; serve esclusivamente file statici e la configurazione necessaria al browser per trovare l'API.
2. **Indipendenza di sviluppo e deploy:** si può aggiornare l'interfaccia grafica senza toccare o riavviare le API (e viceversa), oppure sostituire il frontend con una Single Page Application (React, Angular, Vue) o un'app mobile mantenendo intatto il backend.
3. **Scalabilità differenziata:** il traffico statico (HTML, CSS, JS, immagini) e il traffico computazionale/database (API) possono essere scalati o ospitati su infrastrutture diverse (ad esempio CDN/edge per il frontend e container dedicati per il backend).
4. **Sicurezza e isolamento:** solo il backend possiede le credenziali del database e le regole di validazione/autorizzazione.

---

## 2. Anatomia della solution `FilmAPIWeb2s`

La solution `FilmAPI.sln` contiene due progetti ASP.NET Core (`.NET 11`) distinti in due cartelle separate:

```text
FilmAPI/
├── FilmAPI.sln
├── README.md
├── backend/
│   └── FilmAPI/                  (Minimal API, EF Core, MariaDB, CORS, OpenAPI/Scalar)
│       ├── Data/
│       ├── Endpoints/
│       ├── Model/
│       ├── ModelDTO/
│       ├── Program.cs
│       ├── appsettings.json
│       └── Properties/launchSettings.json
├── frontend/
│   └── FilmAPI.Web/              (Host minimale per file statici + /api-config)
│       ├── wwwroot/              (assets, components, css, js/api.js, pages)
│       ├── Program.cs
│       ├── appsettings.json
│       └── Properties/launchSettings.json
└── scripts/
```

A runtime, il sistema è composto da **due web server attivi su porte diverse**:

```mermaid
flowchart LR
    B["Browser<br/>(HTML + JS + CSS)"]

    subgraph FE["Frontend: FilmAPI.Web<br/>http://localhost:5001 | https://localhost:7005"]
        direction TB
        FEP["Program.cs<br/>UseDefaultFiles + UseStaticFiles<br/>+ GET /api-config"]
        WWW["wwwroot/<br/>pages/, components/, js/api.js, css/"]
        FEP --> WWW
    end

    subgraph BE["Backend: FilmAPI<br/>http://localhost:5000 | https://localhost:7004"]
        direction TB
        CORS["Middleware CORS<br/>(AllowedOrigins)"]
        API["Minimal API<br/>/api/registi, /api/films,<br/>/api/cinemas, /api/proiezioni"]
        CORS --> API
    end

    DB[("MariaDB<br/>localhost:3306")]

    B -->|"1. Scarica HTML/CSS/JS<br/>2. GET /api-config (Same-Origin)"| FEP
    B -->|"3. apiFetch('/api/...')<br/>(Cross-Origin con CORS)"| CORS
    API <-->|"EF Core"| DB
```

Poiché `FilmAPI.Web` (`:5001`) e `FilmAPI` (`:5000`) hanno **porte diverse**, il browser li considera **due origini distinte** (*Cross-Origin*), anche se girano entrambi su `localhost`. Per far dialogare i due progetti servono quindi due meccanismi nuovi: **CORS** sul backend e **configurazione runtime + `apiFetch`** sul frontend.

---

## 3. Il Backend (`backend/FilmAPI`): API pura e configurazione CORS

Rispetto a `FilmAPIWeb2`, dal progetto [`backend/FilmAPI`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb2s/FilmAPI/backend/FilmAPI/) scompaiono completamente `wwwroot/`, `UseDefaultFiles()` e `UseStaticFiles()`.

In [`backend/FilmAPI/Program.cs`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb2s/FilmAPI/backend/FilmAPI/Program.cs) viene invece introdotta la configurazione **CORS** (*Cross-Origin Resource Sharing*), leggendo l'elenco delle origini frontend autorizzate da `appsettings.json` (o da variabili d'ambiente):

```json
"Cors": {
  "AllowedOrigins": [ "http://localhost:5001", "https://localhost:7005" ]
}
```

Nel codice di avvio viene applicato un controllo *fail-fast* (se manca la configurazione il server rifiuta di avviarsi) e viene registrata e attivata la policy `"Frontend"`:

```csharp
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? throw new InvalidOperationException("Configure at least one frontend origin in Cors:AllowedOrigins.");
if (allowedOrigins.Length == 0)
{
    throw new InvalidOperationException("Configure at least one frontend origin in Cors:AllowedOrigins.");
}
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
    policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();
...
app.UseCors("Frontend");

app.MapGroup("/api")
    .MapRegistaEndpoints()
    ...
```

> **Perché servono `.AllowAnyHeader()` e `.AllowAnyMethod()`?** Quando il frontend esegue una `POST` o `PUT` inviando `Content-Type: application/json`, oppure una `DELETE`, il browser non invia una "richiesta semplice", ma esegue prima una richiesta **preflight `OPTIONS`** per chiedere al backend il permesso di usare quel metodo e quell'header. Per approfondire il funzionamento di Same-Origin Policy, header `Origin` e preflight, consulta la guida dedicata: [Meccanismo CORS (Cross-Origin Resource Sharing)](../../security/cors/index.md).

---

## 4. Il Frontend (`frontend/FilmAPI.Web`): Host statico e Configurazione Runtime

Il progetto [`frontend/FilmAPI.Web`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb2s/FilmAPI/frontend/FilmAPI.Web/) ha un file [`.csproj`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb2s/FilmAPI/frontend/FilmAPI.Web/FilmAPI.Web.csproj) completamente privo di pacchetti NuGet esterni: usa il solo SDK `Microsoft.NET.Sdk.Web`.

### 4.1 Il problema dell'URL del backend

In `FilmAPIWeb2` le chiamate usavano URL relativi come `fetch('/api/registi')`. In `FilmAPIWeb2s`, se il frontend chiamasse `/api/registi`, la richiesta finirebbe sul server frontend (`localhost:5001`), che non possiede alcuna API e risponderebbe `404 Not Found`!

D'altra parte, **scrivere `http://localhost:5000` direttamente nei file JavaScript sarebbe un errore grave**: l'indirizzo cambia passando da HTTP a HTTPS (`https://localhost:7004`), oppure quando l'app viene pubblicata su Docker o sul cloud (`https://api.miodominio.it`).

### 4.2 L'endpoint `/api-config` in `FilmAPI.Web/Program.cs`

La soluzione adottata da `FilmAPIWeb2s` (e poi ripresa in grande scala in CineBase) è la **configurazione runtime**: il server frontend legge l'URL del backend dalla propria configurazione (`appsettings.json` o variabili d'ambiente) e lo espone al browser tramite un piccolo endpoint `/api-config`.

Ecco l'intero [`frontend/FilmAPI.Web/Program.cs`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb2s/FilmAPI/frontend/FilmAPI.Web/Program.cs):

```csharp
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

var apiBaseUrl = builder.Configuration["Api:BaseUrl"];
if (!Uri.TryCreate(apiBaseUrl, UriKind.Absolute, out var apiUri) ||
    (apiUri.Scheme != Uri.UriSchemeHttp && apiUri.Scheme != Uri.UriSchemeHttps) ||
    apiUri.AbsolutePath != "/" || !string.IsNullOrEmpty(apiUri.Query) ||
    !string.IsNullOrEmpty(apiUri.Fragment) || !string.IsNullOrEmpty(apiUri.UserInfo))
{
    throw new InvalidOperationException("Api:BaseUrl must be an HTTP(S) origin, for example http://localhost:5000.");
}

var app = builder.Build();

app.MapGet("/api-config", (HttpContext context) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return Results.Ok(new { baseUrl = apiUri.GetLeftPart(UriPartial.Authority) });
});

var pages = new PhysicalFileProvider(Path.Combine(app.Environment.WebRootPath, "pages"));
app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = pages });
app.UseStaticFiles();
app.UseStaticFiles(new StaticFileOptions { FileProvider = pages });

app.Run();
```

Da notare tre dettagli progettuali molto curati:

- **Validazione rigorosa all'avvio:** verifica che `Api:BaseUrl` sia una vera origine HTTP/HTTPS senza path, query o credenziali.
- **`Cache-Control: no-store`:** impedisce al browser di memorizzare in cache una vecchia configurazione se l'URL dell'API cambia tra un deploy e l'altro.
- **Override per profilo/ambiente:** in [`appsettings.json`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb2s/FilmAPI/frontend/FilmAPI.Web/appsettings.json) `Api:BaseUrl` vale `http://localhost:5000`, mentre nel profilo `https` di [`launchSettings.json`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb2s/FilmAPI/frontend/FilmAPI.Web/Properties/launchSettings.json) viene sovrascritto con `"Api__BaseUrl": "https://localhost:7004"`.

### 4.3 Il client API centralizzato `wwwroot/js/api.js`

Lato browser, [`wwwroot/js/api.js`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb2s/FilmAPI/frontend/FilmAPI.Web/wwwroot/js/api.js) fornisce la funzione `apiFetch(path, options)`, che incapsula il recupero della configurazione e la costruzione dell'URL completo:

```javascript
let apiConfigPromise;

async function apiFetch(path, options) {
    if (!apiConfigPromise) {
        apiConfigPromise = fetch('/api-config').then(response => {
            if (!response.ok) {
                throw new Error(`Configurazione API non disponibile (HTTP ${response.status})`);
            }
            return response.json();
        }).catch(error => {
            apiConfigPromise = undefined;
            throw error;
        });
    }
    const config = await apiConfigPromise;
    return fetch(new URL(path, config.baseUrl), options);
}
```

Perché questo pattern è elegante:

- **Caricamento *lazy* e deduplicato:** `/api-config` viene richiesto **una sola volta** per pagina (anche se la pagina lancia più `apiFetch` in parallelo con `Promise.all`, perché tutte condividono la stessa `apiConfigPromise`).
- **Auto-ripristino su errore:** se la chiamata a `/api-config` fallisce, `apiConfigPromise` viene azzerata nel `.catch(...)`, consentendo un nuovo tentativo al click successivo.
- **Composizione sicura dell'URL:** `new URL(path, config.baseUrl)` evita bug dovuti a slash doppi o mancanti.

### 4.4 Impatto minimo sulle pagine HTML

Grazie a `apiFetch`, la migrazione delle pagine HTML da `FilmAPIWeb2` a `FilmAPIWeb2s` richiede modifiche minime:

1. includere `<script src="/js/api.js"></script>` nella pagina;
2. sostituire `fetch('/api/...')` con `apiFetch('/api/...')`.

> **Attenzione:** `TemplateLoader` (`template-loader.js`) continua invece a usare il normale `fetch('/components/header.html')` e `fetch('/components/footer.html')` perché quei frammenti HTML fanno parte degli asset statici serviti dallo stesso server `FilmAPI.Web` (*Same-Origin*).

---

## 5. Sequenza completa delle richieste HTTP

Il diagramma seguente riassume lo scambio di messaggi tra Browser, `FilmAPI.Web` (Frontend) e `FilmAPI` (Backend) quando l'utente apre l'elenco dei registi e ne inserisce uno nuovo:

```mermaid
sequenceDiagram
    autonumber
    actor U as Browser
    participant FE as "FilmAPI.Web (:5001)"
    participant BE as "FilmAPI (:5000)"

    U->>FE: GET /registi/index.html
    FE-->>U: 200 OK (HTML statico)

    par Caricamento asset Same-Origin
        U->>FE: GET /components/header.html e footer.html
        FE-->>U: 200 OK (frammenti HTML)
        U->>FE: GET /js/api.js
        FE-->>U: 200 OK (script apiFetch)
    end

    U->>FE: GET /api-config
    FE-->>U: 200 OK {"baseUrl": "http://localhost:5000"}

    Note over U,BE: Chiamata Cross-Origin (Origin: http://localhost:5001)
    U->>BE: GET http://localhost:5000/api/registi
    BE-->>U: 200 OK JSON + Access-Control-Allow-Origin: http://localhost:5001

    Note over U,BE: Richiesta non-semplice (POST JSON) -> Preflight CORS
    U->>BE: OPTIONS http://localhost:5000/api/registi
    BE-->>U: 204 No Content (Allow-Origin, Allow-Methods, Allow-Headers)
    U->>BE: POST http://localhost:5000/api/registi (JSON)
    BE-->>U: 201 Created (RegistaDTO)
```

---

## 6. Esecuzione in locale (HTTP e HTTPS) e problema del Mixed Content

### 6.1 Avvio in HTTP (due terminali)

Come indicato nel [`README.md`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb2s/FilmAPI/README.md) del progetto, i due server vanno avviati separatamente in due terminali distinti. La stringa di connessione al database viene passata come variabile d'ambiente nel solo terminale del backend (senza salvare password nei file tracciati da Git):

**Terminale 1 — Backend (`http://localhost:5000`, Scalar su `http://localhost:5000/scalar/v1`):**

```powershell
cd backend\FilmAPI
$env:ConnectionStrings__FilmAPIConnection = "Server=localhost;Port=3306;Database=film-api-db;User ID=UTENTE;Password=PASSWORD"
dotnet run --launch-profile http
```

**Terminale 2 — Frontend (`http://localhost:5001`):**

```powershell
cd frontend\FilmAPI.Web
dotnet run --launch-profile http
```

### 6.2 Avvio in HTTPS e Mixed Content

Per avviare l'applicazione in HTTPS occorre usare `--launch-profile https` su entrambi i progetti (`https://localhost:7004` per il backend, `https://localhost:7005` per il frontend, dopo aver reso attendibile il certificato di sviluppo .NET).

> **Regola fondamentale — Mixed Content:** se il frontend è servito in `HTTPS` (`https://localhost:7005`), anche l'API deve essere servita in `HTTPS` (`https://localhost:7004`). I browser moderni bloccano per sicurezza qualsiasi chiamata `fetch()` verso un endpoint `http://` originata da una pagina caricata in `https://` (*Mixed Content Blocking*). Per questo motivo il profilo `https` di `FilmAPI.Web` imposta `Api__BaseUrl = https://localhost:7004` e `Cors:AllowedOrigins` sul backend autorizza esplicitamente `https://localhost:7005`.

---

## 7. Confronto sintetico: `FilmAPIWeb1` vs `FilmAPIWeb2` vs `FilmAPIWeb2s`

| Caratteristica | `FilmAPIWeb1` | `FilmAPIWeb2` | `FilmAPIWeb2s` |
|---|---|---|---|
| **Numero di progetti** | 1 (`FilmAPI`) | 1 (`FilmAPI`) | 2 (`backend/FilmAPI` + `frontend/FilmAPI.Web`) |
| **Origine HTTP (Origin)** | Same-Origin | Same-Origin | **Cross-Origin** |
| **Organizzazione `wwwroot/`** | Piatta (solo `index` + `registi*` funzionanti) | Modulare (`pages/`, `components/`, `js/`, `css/`) | Modulare su progetto `FilmAPI.Web` dedicato |
| **Middleware file statici** | `UseDefaultFiles()` + `UseStaticFiles()` | `PhysicalFileProvider` su `wwwroot/pages` + `wwwroot` | Solo su `FilmAPI.Web` (nessun file statico sul backend) |
| **Header e Footer** | Copiati in ogni HTML | `TemplateLoader` (`/components/*.html`) | `TemplateLoader` (`/components/*.html`) |
| **Chiamate API dal client** | `fetch('/api/...')` | `fetch('/api/...')` + `form-utils.js` + anti-XSS/race | `apiFetch('/api/...')` via `/js/api.js` |
| **Configurazione URL API** | Non necessaria | Non necessaria | Endpoint `/api-config` (`Api:BaseUrl`) |
| **CORS** | Non necessario | Non necessario | Obbligatorio su backend (`Cors:AllowedOrigins`) |
| **Porte locali (HTTP / HTTPS)** | `5291` / `7003` | `5291` / `7003` | Backend `5000`/`7004` · Frontend `5001`/`7005` |

---

## Navigazione nel percorso

- Torna alla Tappa 1 e 2: [Architettura Same-Origin: Pagine Statiche in ASP.NET Core e Fetch API (`FilmAPIWeb1` e `FilmAPIWeb2`)](../monolite-statico-fetch/index.md)
- Prosegui alla Tappa 4: [Verso un'architettura reale da produzione: il caso di studio `CineBase`](../verso-produzione-cinebase/index.md)
