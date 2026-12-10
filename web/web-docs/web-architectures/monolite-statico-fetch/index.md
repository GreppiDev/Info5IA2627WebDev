# Architettura Same-Origin: Pagine Statiche in ASP.NET Core e Fetch API (`FilmAPIWeb1` e `FilmAPIWeb2`)

- [Architettura Same-Origin: Pagine Statiche in ASP.NET Core e Fetch API (`FilmAPIWeb1` e `FilmAPIWeb2`)](#architettura-same-origin-pagine-statiche-in-aspnet-core-e-fetch-api-filmapiweb1-e-filmapiweb2)
  - [1. L'architettura Same-Origin (Monolitica)](#1-larchitettura-same-origin-monolitica)
    - [1.1 Il dominio dati e gli endpoint condivisi](#11-il-dominio-dati-e-gli-endpoint-condivisi)
  - [2. Parte 1 — Il punto di partenza: `FilmAPIWeb1`](#2-parte-1--il-punto-di-partenza-filmapiweb1)
    - [2.1 Come ASP.NET Core serve i file statici](#21-come-aspnet-core-serve-i-file-statici)
    - [2.2 Struttura piatta di `wwwroot/`](#22-struttura-piatta-di-wwwroot)
    - [2.3 Prime chiamate dinamiche con Fetch API](#23-prime-chiamate-dinamiche-con-fetch-api)
    - [2.4 Analisi critica dei limiti di `FilmAPIWeb1`](#24-analisi-critica-dei-limiti-di-filmapiweb1)
  - [3. Parte 2 — L'evoluzione strutturata: `FilmAPIWeb2`](#3-parte-2--levoluzione-strutturata-filmapiweb2)
    - [3.1 Riorganizzazione modulare di `wwwroot/`](#31-riorganizzazione-modulare-di-wwwroot)
    - [3.2 Servire `wwwroot/pages` come radice pulita con `PhysicalFileProvider`](#32-servire-wwwrootpages-come-radice-pulita-con-physicalfileprovider)
    - [3.3 Composizione di componenti HTML riutilizzabili (`TemplateLoader`)](#33-composizione-di-componenti-html-riutilizzabili-templateloader)
    - [3.4 Rendere dinamico il contenuto con JavaScript e Fetch API](#34-rendere-dinamico-il-contenuto-con-javascript-e-fetch-api)
      - [Pattern 1 — Elenco e ricerca sicura (`pages/registi/index.html`)](#pattern-1--elenco-e-ricerca-sicura-pagesregistiindexhtml)
      - [Pattern 2 — Dati relazionali e chiamate parallele (`Promise.all`)](#pattern-2--dati-relazionali-e-chiamate-parallele-promiseall)
      - [Pattern 3 — Scrittura CRUD (`POST`, `PUT`, `DELETE`) e gestione strutturata degli errori](#pattern-3--scrittura-crud-post-put-delete-e-gestione-strutturata-degli-errori)
    - [3.5 Miglioramenti sul backend tra `FilmAPIWeb1` e `FilmAPIWeb2`](#35-miglioramenti-sul-backend-tra-filmapiweb1-e-filmapiweb2)
  - [4. Bilancio dell'architettura Same-Origin](#4-bilancio-dellarchitettura-same-origin)
  - [Navigazione nel percorso](#navigazione-nel-percorso)

## 1. L'architettura Same-Origin (Monolitica)

Nella prima architettura del percorso, **frontend** e **backend** convivono all'interno di **un'unica applicazione ASP.NET Core** (un solo processo, una sola porta di ascolto: `http://localhost:5291` oppure `https://localhost:7003` secondo `Properties/launchSettings.json`).

```mermaid
flowchart LR
    B["Browser<br/>(HTML + CSS + JS Fetch API)"]
    subgraph App["Unico processo ASP.NET Core (.NET 11)<br/>http://localhost:5291 | https://localhost:7003"]
        direction TB
        MW["Pipeline HTTP<br/>UseDefaultFiles + UseStaticFiles"]
        WWW["wwwroot/<br/>(HTML, CSS, JS, immagini)"]
        API["Minimal API<br/>/api/registi, /api/films,<br/>/api/cinemas, /api/proiezioni"]
        SC["OpenAPI + Scalar<br/>(/scalar)"]
        MW --> WWW
        MW --> API
        MW --> SC
    end
    DB[("MariaDB<br/>EF Core (FilmDbContext)")]

    B -->|"GET /index.html, /css/..., /js/..."| MW
    B -->|"fetch('/api/...')<br/>(Same-Origin: nessuna configurazione CORS)"| MW
    API <-->|"SQL via Pomelo/Microting EF Core"| DB
```

Il punto chiave di questa architettura è il principio di **Same-Origin**:

- Il browser scarica la pagina HTML da `https://localhost:7003`.
- Quando il codice JavaScript della pagina chiama `fetch('/api/registi')`, la richiesta viene inviata automaticamente verso `https://localhost:7003/api/registi` — cioè **stesso protocollo**, **stesso host** e **stessa porta**.
- Poiché l'origine coincide (*Same-Origin*), la **Same-Origin Policy (SOP)** del browser non applica alcun blocco e non è necessario configurare header CORS sul server.

### 1.1 Il dominio dati e gli endpoint condivisi

Entrambi i progetti [`FilmAPIWeb1`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb1/FilmAPI/FilmAPI/) e [`FilmAPIWeb2`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb2/FilmAPI/FilmAPI/) condividono lo stesso modello dati in [`Data/FilmDbContext.cs`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb2/FilmAPI/FilmAPI/Data/FilmDbContext.cs):

- `Regista` ↔ `Film` (associazione **1:N**: un regista dirige più film);
- `Film` ↔ `Cinema` (associazione **N:M** tramite l'entità di collegamento `Proiezione`, configurata con chiave primaria surrogata `Id` per consentire più proiezioni dello stesso film nello stesso cinema in date e orari diversi).

Tutte le API sono raggruppate sotto il prefisso `/api` in `Program.cs`:

```csharp
app
    .MapGroup("/api")
    .MapRegistaEndpoints()
    .MapFilmEndpoints()
    .MapProiezioniEndpoints()
    .MapCinemaEndpoints()
    .WithTags("Public API");
```

In ambiente `Development`, sono inoltre attivi `app.MapOpenApi()` e `app.MapScalarApiReference()` (raggiungibile su `/scalar`) per ispezionare e testare gli endpoint prima ancora di costruire il frontend.

---

## 2. Parte 1 — Il punto di partenza: `FilmAPIWeb1`

`FilmAPIWeb1` rappresenta il primo passo: aggiungere pagine HTML statiche a un progetto ASP.NET Core Minimal API esistente e renderle interattive tramite JavaScript.

### 2.1 Come ASP.NET Core serve i file statici

Per impostazione predefinita, un progetto ASP.NET Core Minimal API risponde solo alle route definite con `MapGet`, `MapPost`, ecc. Per servire file HTML, CSS, JavaScript e immagini dalla cartella `wwwroot/`, nel file [`Program.cs`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb1/FilmAPI/FilmAPI/Program.cs) vengono attivati due middleware:

```csharp
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
    app.UseDeveloperExceptionPage();
}
app.UseHttpsRedirection();

// 1. Riscrive la richiesta verso "/" in "/index.html" (non serve il file direttamente)
app.UseDefaultFiles();

// 2. Serve fisicamente i file statici presenti in wwwroot/ (HTML, CSS, JS, immagini)
app.UseStaticFiles();

// 3. Routing per le API
app.MapGroup("/api")
    .MapRegistaEndpoints()
    ...
```

> **Nota sull'ordine dei middleware:** `UseDefaultFiles()` deve **sempre** precedere `UseStaticFiles()`. `UseDefaultFiles()` non invia il file al client: si limita a riscrivere internamente l'URL `/` in `/index.html`, lasciando poi a `UseStaticFiles()` il compito di leggerlo da `wwwroot/` e restituirlo nella risposta HTTP. Inoltre, entrambi vanno collocati dopo la configurazione di OpenAPI/Scalar e prima della mappatura delle route dinamiche.

### 2.2 Struttura piatta di `wwwroot/`

In `FilmAPIWeb1`, tutti i file HTML e il foglio di stile si trovano direttamente nella radice di `wwwroot/`:

```text
wwwroot/
├── index.html
├── registi.html
├── aggiungi-regista.html
├── modifica-regista.html
├── cancella-regista.html
├── film.html          (segnaposto vuoto)
├── cinema.html        (segnaposto vuoto)
├── proiezioni.html    (segnaposto vuoto)
├── styles.css
└── assets/
    ├── cinema.png, film.png, proiezioni.png, registi.png
    ├── film1.jpg, film2.jpeg, film3.jpg
    └── favicon.ico, favicon.webp
```

Solo la gestione dei **Registi** è implementata; le pagine `film.html`, `cinema.html` e `proiezioni.html` contengono solo la barra di navigazione, un contenitore vuoto e il footer.

### 2.3 Prime chiamate dinamiche con Fetch API

Il meccanismo che trasforma una pagina HTML statica in un'interfaccia dinamica si basa su tre elementi:

1. **Caricamento dei dati all'apertura della pagina (`GET`)**: in [`wwwroot/registi.html`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb1/FilmAPI/FilmAPI/wwwroot/registi.html), all'evento `DOMContentLoaded` viene invocata `loadRegistiTable()`. La funzione esegue `fetch('/api/registi')` (o `fetch('/api/registi/?cognome=' + searchValue)` durante la digitazione nel campo di ricerca), converte il JSON ricevuto e costruisce le righe `<tr>` dentro `<tbody id="registi-table-body">`.
2. **Passaggio dell'identificativo tra pagine tramite Query String**: ogni riga della tabella genera i collegamenti alle pagine di dettaglio usando l'ID del record:
   ```html
   <a href="modifica-regista.html?id=${regista.id}" class="btn btn-primary btn-sm">Modifica</a>
   <a href="cancella-regista.html?id=${regista.id}" class="btn btn-danger btn-sm">Cancella</a>
   ```
3. **Invio di dati dal form (`POST`)**: in [`wwwroot/aggiungi-regista.html`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb1/FilmAPI/FilmAPI/wwwroot/aggiungi-regista.html), l'invio tradizionale del form HTML viene bloccato con `event.preventDefault()`, i valori dei campi vengono raccolti in un oggetto JavaScript e inviati come JSON:
   ```javascript
   fetch('/api/registi', {
       method: 'POST',
       headers: { 'Content-Type': 'application/json' },
       body: JSON.stringify({ nome: nome, cognome: cognome, nazionalità: nazionalità })
   })
       .then(response => response.json())
       .then(data => {
           alert('Regista aggiunto con successo!');
           document.getElementById('registaForm').reset();
       });
   ```

### 2.4 Analisi critica dei limiti di `FilmAPIWeb1`

Osservando il codice di `FilmAPIWeb1`, emergono subito quattro problemi strutturali che rendono il progetto difficile da scalare su tutte le entità:

1. **Duplicazione massiccia di HTML (Copy-Paste):** ogni pagina ripete l'intero blocco `<header>` con la `<nav>` e il `<footer>`. Ne è prova concreta un refuso presente in [`wwwroot/index.html`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb1/FilmAPI/FilmAPI/wwwroot/index.html): il tag `<title>` riporta ancora `Modifica regista` invece di `Index`, e nella navbar manca il link a `proiezioni.html`. Se si aggiunge una voce al menu, occorre modificare tutti i file HTML uno per uno.
2. **Cartella `wwwroot/` piatta e disordinata:** con 4 entità e 4 operazioni CRUD ciascuna si avrebbero 16 file HTML mescolati nella stessa directory.
3. **Mancanza di controllo sugli errori HTTP e sulla validazione:** in `aggiungi-regista.html`, la catena `.then(response => response.json())` entra nel ramo di successo anche se il server risponde `400 Bad Request` o `500 Internal Server Error` (perché `fetch()` rigetta la Promise solo su errori di rete, non su codici HTTP 4xx/5xx).
4. **Vulnerabilità XSS e bug asincroni nella ricerca:**
   - In `registi.html`, i valori provenienti dal database (`regista.nome`, `regista.cognome`, `regista.nazionalità`) vengono interpolati direttamente in `row.innerHTML = ...` senza escaping HTML: un testo contenente tag `<script>` o attributi malevoli verrebbe interpretato dal browser (**Cross-Site Scripting**).
   - Il parametro `?cognome=${searchValue}` non usa `encodeURIComponent`, rischiando query malformate con spazi o caratteri speciali.
   - Digitando velocemente nel campo di ricerca partono più `fetch` concorrenti: se una risposta più vecchia arriva dopo una più recente, sovrascrive la tabella con risultati obsoleti (*race condition*).

---

## 3. Parte 2 — L'evoluzione strutturata: `FilmAPIWeb2`

`FilmAPIWeb2` mantiene la stessa architettura **Same-Origin**, ma risolve sistematicamente tutti i limiti di `FilmAPIWeb1` e completa le operazioni CRUD per **Registi**, **Film**, **Cinema** e **Proiezioni**.

### 3.1 Riorganizzazione modulare di `wwwroot/`

La cartella `wwwroot/` viene suddivisa per responsabilità e per area funzionale:

```text
wwwroot/
├── assets/                  (immagini e favicon)
├── components/
│   ├── header.html          (navbar condivisa)
│   └── footer.html          (footer condiviso)
├── css/
│   └── styles.css
├── js/
│   ├── template-loader.js   (caricamento dinamico di header e footer)
│   └── form-utils.js        (escaping, parsing errori API, riempimento <select>)
└── pages/
    ├── index.html
    ├── registi/             (index.html, aggiungi.html, modifica.html, cancella.html)
    ├── film/                (index.html, aggiungi.html, modifica.html, cancella.html)
    ├── cinema/              (index.html, aggiungi.html, modifica.html, cancella.html)
    └── proiezioni/          (index.html, aggiungi.html, modifica.html, cancella.html)
```

### 3.2 Servire `wwwroot/pages` come radice pulita con `PhysicalFileProvider`

Spostare le pagine dentro `wwwroot/pages/` migliora l'organizzazione su disco, ma senza interventi sugli URL costringerebbe l'utente a visitare `/pages/registi/index.html`. Per mantenere URL puliti (`/`, `/registi/index.html`, `/film/aggiungi.html`) continuando a servire CSS, JS e componenti da `/css/...`, `/js/...` e `/components/...`, in [`Program.cs`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb2/FilmAPI/FilmAPI/Program.cs) si configura un doppio `StaticFileOptions` con `PhysicalFileProvider`:

```csharp
// 1. Configura il middleware per servire index.html dalla cartella pages alla root
app.UseDefaultFiles(new DefaultFilesOptions
{
    FileProvider = new PhysicalFileProvider(
        Path.Combine(builder.Environment.WebRootPath, "pages")
    ),
    RequestPath = ""
});

// 2. Middleware per file statici in wwwroot (CSS, JS, components, assets)
app.UseStaticFiles();

// 3. Middleware di fallback per cercare file in wwwroot/pages
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(
        Path.Combine(builder.Environment.WebRootPath, "pages")
    )
});
```

Il flusso di risoluzione di una richiesta HTTP attraverso questa pipeline segue esattamente questo percorso:

```mermaid
flowchart TD
    R["Richiesta HTTP in ingresso"] --> D{"1. UseDefaultFiles<br/>(wwwroot/pages)"}
    D -->|"GET / → riscrive in /index.html<br/>GET /registi/ → riscrive in /registi/index.html"| S1
    D -->|"Altro path"| S1{"2. UseStaticFiles()<br/>(wwwroot)"}
    S1 -->|"Trovato in wwwroot<br/>(es. /css/styles.css, /js/form-utils.js)"| OK1["200 OK (file da wwwroot)"]
    S1 -->|"Non trovato in wwwroot"| S2{"3. UseStaticFiles<br/>(wwwroot/pages)"}
    S2 -->|"Trovato in wwwroot/pages<br/>(es. /index.html, /registi/index.html)"| OK2["200 OK (file da wwwroot/pages)"]
    S2 -->|"Non trovato"| API{"4. MapGroup('/api')"}
    API -->|"Match endpoint (es. GET /api/registi)"| OK3["Risposta JSON API"]
    API -->|"Nessun match"| NF["404 Not Found"]
```

### 3.3 Composizione di componenti HTML riutilizzabili (`TemplateLoader`)

Per eliminare la duplicazione di `<header>` e `<footer>`, ogni pagina HTML contiene soltanto due segnaposto vuoti:

```html
<div id="header-container"></div>
<main>
    <!-- contenuto specifico della pagina -->
</main>
<div id="footer-container"></div>
```

La classe [`TemplateLoader`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb2/FilmAPI/FilmAPI/wwwroot/js/template-loader.js) scarica entrambi i frammenti in parallelo con `Promise.all` tramite `fetch()` e li inietta nel DOM:

```javascript
class TemplateLoader {
  static async loadTemplate(elementId, templatePath) {
    try {
      const response = await fetch(templatePath);
      if (!response.ok)
        throw new Error(`HTTP error! status: ${response.status}`);
      const content = await response.text();
      document.getElementById(elementId).innerHTML = content;
    } catch (error) {
      console.error(`Error loading template ${templatePath}:`, error);
    }
  }

  static async initializeTemplates() {
    await Promise.all([
      this.loadTemplate("header-container", "/components/header.html"),
      this.loadTemplate("footer-container", "/components/footer.html"),
    ]);
  }
}
```

### 3.4 Rendere dinamico il contenuto con JavaScript e Fetch API

Analizzando le pagine di `FilmAPIWeb2`, si riconoscono **tre pattern fondamentali** per costruire interfacce dinamiche sopra pagine statiche.

#### Pattern 1 — Elenco e ricerca sicura (`pages/registi/index.html`)

In [`pages/registi/index.html`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb2/FilmAPI/FilmAPI/wwwroot/pages/registi/index.html) la tabella viene popolata con `async/await` risolvendo tutti i problemi visti in `FilmAPIWeb1`:

1. **Controllo dello stato HTTP:** `if (!response.ok) throw new Error(...)` intercetta errori 4xx e 5xx.
2. **Codifica della query string:** `encodeURIComponent(searchValue)` protegge da spazi e caratteri speciali.
3. **Mitigazione XSS:** ogni campo testuale passa attraverso `esc(...)`, che converte `&`, `<`, `>`, `"` e `'` nelle rispettive entità HTML prima di costruire la stringa per `innerHTML`.
4. **Protezione dalle *race condition*:** un contatore incrementale `richiestaCorrente` scarta le risposte arrivate in ritardo rispetto a una ricerca più recente:

```javascript
let richiestaCorrente = 0;

async function loadRegistiTable(searchValue = '') {
    const richiesta = ++richiestaCorrente;
    const url = searchValue
        ? `/api/registi/?cognome=${encodeURIComponent(searchValue)}`
        : '/api/registi';
    try {
        const response = await fetch(url);
        if (!response.ok) {
            throw new Error(`HTTP ${response.status}`);
        }
        const data = await response.json();
        // ignora risposte superate da una ricerca più recente
        if (richiesta !== richiestaCorrente) {
            return;
        }
        document.getElementById('registi-table-body').innerHTML = data.map(regista => `
            <tr>
                <td>${regista.id}</td>
                <td>${esc(regista.nome)}</td>
                <td>${esc(regista.cognome)}</td>
                <td>${esc(regista.nazionalità)}</td>
                ...
            </tr>`).join('');
    } catch (error) {
        console.error('Error fetching registi:', error);
    }
}
```

#### Pattern 2 — Dati relazionali e chiamate parallele (`Promise.all`)

Le API REST restituiscono spesso identificativi numerici per le chiavi esterne (es. `ProiezioneDTO` contiene `filmId` e `cinemaId`, non i rispettivi nomi). In [`pages/proiezioni/index.html`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb2/FilmAPI/FilmAPI/wwwroot/pages/proiezioni/index.html) il frontend risolve il problema eseguendo **tre chiamate in parallelo** con `Promise.all` e creando due `Map` di lookup:

```javascript
const [proiezioni, films, cinemas] = await Promise.all([
    fetch('/api/proiezioni').then(r => r.json()),
    fetch('/api/films').then(r => r.json()),
    fetch('/api/cinemas').then(r => r.json())
]);
const titoloPerId = new Map(films.map(f => [f.id, f.titolo]));
const cinemaPerId = new Map(cinemas.map(c => [c.id, `${c.nome} (${c.citta})`]));
```

Lo stesso principio viene applicato nei form con chiavi esterne, come [`pages/film/aggiungi.html`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb2/FilmAPI/FilmAPI/wwwroot/pages/film/aggiungi.html) e [`pages/proiezioni/aggiungi.html`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb2/FilmAPI/FilmAPI/wwwroot/pages/proiezioni/aggiungi.html), utilizzando l'helper `riempiSelect(select, items, selectedValue)` definito in [`js/form-utils.js`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb2/FilmAPI/FilmAPI/wwwroot/js/form-utils.js) per popolare dinamicamente i menu a tendina `<select>`.

#### Pattern 3 — Scrittura CRUD (`POST`, `PUT`, `DELETE`) e gestione strutturata degli errori

Nelle pagine di modifica e cancellazione (`modifica.html`, `cancella.html`), il parametro viene estratto dall'URL con `new URLSearchParams(window.location.search).get('id')`: prima si esegue una `GET /api/<risorsa>/{id}` per precompilare il form o mostrare il riepilogo, poi alla conferma si invia una `PUT` o una `DELETE`.

Per mostrare messaggi d'errore significativi all'utente (inclusi gli errori di validazione generati automaticamente dal backend grazie a `builder.Services.AddValidation()`), `js/form-utils.js` centralizza la funzione `messaggioErrore(response, fallback)`:

```javascript
async function messaggioErrore(response, fallback) {
    try {
        if (response.headers.get('Content-Type')?.includes('json')) {
            const data = await response.json();
            if (data.errors) {
                return Object.values(data.errors).flat().join('\n');
            }
            if (data.message || data.title) {
                return data.message || data.title;
            }
        }
    } catch {
        // si usa il messaggio di default
    }
    return `${fallback} (HTTP ${response.status})`;
}
```

### 3.5 Miglioramenti sul backend tra `FilmAPIWeb1` e `FilmAPIWeb2`

Oltre alla parte frontend, `FilmAPIWeb2` rifinisce anche il backend:

- in `ProiezioniEndpoints.cs` vengono aggiunti gli endpoint `PUT /api/proiezioni/{id}` e `DELETE /api/proiezioni/{id}` con verifica dell'integrità referenziale su `FilmId` e `CinemaId`;
- nelle query di sola lettura viene aggiunto `.AsNoTracking()` di Entity Framework Core per evitare il tracciamento inutile delle entità in memoria.

---

## 4. Bilancio dell'architettura Same-Origin

| Vantaggi | Limiti (che portano a `FilmAPIWeb2s`) |
|---|---|
| **Semplicità di avvio:** un solo comando `dotnet run` avvia sia frontend sia backend. | **Accoppiamento forte:** modificare una pagina HTML o un CSS richiede di distribuire e riavviare l'intero progetto backend (con accesso al DB). |
| **Nessun CORS:** tutte le chiamate `/api/...` sono sulla stessa origin. | **Scalabilità non indipendente:** non è possibile scalare separatamente il traffico statico dal carico sulle API o spostare il frontend su CDN/edge. |
| **URL relativi immediati:** nessuna configurazione di base URL sul client. | **Un solo stack di hosting:** il frontend dipende dal processo .NET che ospita il backend e condivide la stessa superficie di deploy. |

---

## Navigazione nel percorso

- Torna alla [Panoramica del percorso](../panoramica/index.md)
- Prosegui alla Tappa 3: [Architettura Disaccoppiata: Frontend e Backend Separati (`FilmAPIWeb2s`)](../frontend-backend-separati/index.md)
