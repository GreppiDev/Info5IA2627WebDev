# Verso un'architettura reale da produzione: il caso di studio `CineBase`

- [Verso un'architettura reale da produzione: il caso di studio `CineBase`](#verso-unarchitettura-reale-da-produzione-il-caso-di-studio-cinebase)
  - [1. Dal laboratorio didattico alla produzione](#1-dal-laboratorio-didattico-alla-produzione)
  - [2. Componenti dell'architettura di CineBase](#2-componenti-dellarchitettura-di-cinebase)
    - [2.1 Frontend `CineBase.Web`: evoluzione di `FilmAPI.Web`](#21-frontend-cinebaseweb-evoluzione-di-filmapiweb)
    - [2.2 Backend `FilmAPI`: evoluzione dell'API](#22-backend-filmapi-evoluzione-dellapi)
    - [2.3 Database `MariaDB 10.11` e `FilmApiSeeder`](#23-database-mariadb-1011-e-filmapiseeder)
  - [3. Le due topologie di deployment: `direct-backend` ed `edge-rewrite`](#3-le-due-topologie-di-deployment-direct-backend-ed-edge-rewrite)
    - [3.1 Topologia `direct-backend` (Produzione su Azure Container Apps)](#31-topologia-direct-backend-produzione-su-azure-container-apps)
    - [3.2 Topologia `edge-rewrite` (Preview / Vercel / Cloudflare Workers)](#32-topologia-edge-rewrite-preview--vercel--cloudflare-workers)
  - [4. Mappa completa di evoluzione nel corso](#4-mappa-completa-di-evoluzione-nel-corso)
  - [5. Approfondimenti e collegamenti al progetto CineBase](#5-approfondimenti-e-collegamenti-al-progetto-cinebase)
  - [Navigazione nel percorso](#navigazione-nel-percorso)

## 1. Dal laboratorio didattico alla produzione

Il progetto [`FilmAPIWeb2s`](../frontend-backend-separati/index.md) ha introdotto la separazione fisica tra frontend statico (`FilmAPI.Web`) e backend REST (`FilmAPI`). La quarta e ultima tappa del percorso mostra come quella stessa impostazione architetturale scali fino a un'applicazione reale in produzione: **[CineBase](https://github.com/malafronte/cinebase/tree/main)** (piattaforma completa di ticketing cinematografico multisala, pubblicata su `www.cinebase.it`).

CineBase non abbandona il paradigma visto nei progetti `FilmAPI`: al contrario, lo porta a maturità conservando esattamente la stessa filosofia **API-first**:

- il **backend** (`FilmAPI`, ASP.NET Core 10 Minimal API) espone una REST API completa su MariaDB;
- il **frontend** (`CineBase.Web`, host ASP.NET Core minimale) serve pagine HTML quasi statiche e codice JavaScript vanilla che interroga le API tramite `fetch`, risultando inoltre deployabile anche su *edge nodes* come Vercel o Cloudflare Workers.

---

## 2. Componenti dell'architettura di CineBase

Secondo la documentazione ufficiale [`docs/dev_notes/architecture.md`](https://github.com/malafronte/cinebase/blob/main/docs/dev_notes/architecture.md), il sistema è suddiviso in quattro componenti principali:

```mermaid
flowchart TB
    subgraph FE["CineBase.Web (Frontend ASP.NET Core)<br/>Porta: 8080 (container) / 5001 (host)"]
        direction TB
        HTML["wwwroot/*.html (~30 pagine statiche)"]
        JS["wwwroot/js/<br/>runtime-config.js, routes.js, auth.js,<br/>api.js, route-guard.js, navbar.js, pages/*.js"]
        CSS["wwwroot/css/ (Tailwind CSS 3.4)"]
        FEMW["Middleware: SecurityHeaders, OpenGraphUrlResolver"]
    end

    subgraph BE["FilmAPI (Backend ASP.NET Core Minimal API)<br/>Porta: 8080 (container) / 5000 (host)"]
        direction TB
        BEMW["JWT Bearer Auth + Policy Authorization (RBAC)<br/>CORS (AllowCredentials, origini da env)<br/>Rate Limiting (login, forgot-password)"]
        SVC["Servizi scoped (~30) + Hosted Services (3)"]
        EP["Endpoints sotto /api/* (20+ gruppi)<br/>+ /auth/external/* + /stripe/webhook"]
        BEMW --> SVC --> EP
    end

    DB[("MariaDB 10.11<br/>27 tabelle (EF Core + Pomelo)<br/>MigrateAsync() + DataSeeder.SeedAsync()")]
    SEED["FilmApiSeeder<br/>(Console App .NET - Job one-shot)<br/>modalità snapshot o live TMDB"]

    FE -->|"HTTPS (CORS con credenziali)"| BE
    BE <-->|"SQL"| DB
    SEED -->|"Popola catalogo, cinema, sale, spettacoli"| DB
```

### 2.1 Frontend `CineBase.Web`: evoluzione di `FilmAPI.Web`

Confrontando `FilmAPI.Web` (di `FilmAPIWeb2s`) con `CineBase.Web`, si riconosce la crescita ordinata di ogni singolo meccanismo già studiato:

| Meccanismo in `FilmAPIWeb2s` | Evoluzione in `CineBase.Web` |
|---|---|
| Endpoint `/api-config` + `api.js` | `runtime-config.js` (configurazione runtime dinamica) + `api.js` (client API centralizzato con gestione token e refresh) |
| Script `<script>` inline nelle singole pagine HTML | Moduli dedicati `js/pages/*.js` separati dal markup HTML |
| `TemplateLoader` per `header.html` e `footer.html` | `navbar.js` + `routes.js` (routing client-side) + `route-guard.js` (controllo accessi per ruoli) |
| Nessuna autenticazione | `auth.js` (access token JWT in memoria, refresh token in cookie HTTP-only) |
| Bootstrap via CDN | Tailwind CSS 3.4 compilato in `wwwroot/css/` |
| Host statico base | Middleware dedicati per sicurezza e metadati: `SecurityHeaders`, `OpenGraphUrlResolver` |

### 2.2 Backend `FilmAPI`: evoluzione dell'API

Nel passaggio da progetto didattico a produzione, il backend `FilmAPI` evolve su tre direttrici fondamentali:

1. **Separazione tra Endpoint e Logica di Business:** gli endpoint Minimal API non interrogano più direttamente `DbContext` per ogni operazione complessa, ma delegano a circa **30 servizi *scoped*** e **3 Hosted Services** in background.
2. **Sicurezza e controllo accessi:**
   - autenticazione **JWT Bearer** (HMAC-SHA256) + **Refresh Token** in cookie HTTP-only `SameSite=Strict` + social login OAuth (`/auth/external/*`);
   - autorizzazione basata su policy e ruoli (**RBAC** a 4 ruoli: `User`, `CinemaStaff`, `PowerUser`, `Admin`);
   - **CORS con credenziali** (`AllowCredentials`), con elenco delle origini ammesse letto da variabili d'ambiente;
   - **Rate Limiting** sugli endpoint critici (login, recupero password).
3. **Estensione del dominio:** oltre 20 gruppi di endpoint sotto `/api/*` (`/api/auth/*`, `/api/films/*`, `/api/cinemas/*`, `/api/shows/*`, `/api/checkout/*`, `/api/admin/*`, `/api/tmdb/*`) più il webhook Stripe (`/stripe/webhook`).

### 2.3 Database `MariaDB 10.11` e `FilmApiSeeder`

Il database cresce fino a **27 tabelle** gestite con EF Core e provider Pomelo MySQL. All'avvio, il backend esegue il bootstrap automatico (`MigrateAsync()` → `DataSeeder.SeedAsync()`), mentre il popolamento massivo di film, cinema, sale e programmazione è affidato a un **job one-shot separato** (`FilmApiSeeder`, applicazione console .NET eseguibile in modalità `snapshot` oppure `live TMDB`).

---

## 3. Le due topologie di deployment: `direct-backend` ed `edge-rewrite`

Uno degli aspetti architetturali più interessanti documentati in [`architecture.md`](https://github.com/malafronte/cinebase/blob/main/docs/dev_notes/architecture.md) è che lo **stesso frontend statico** può essere distribuito secondo due topologie differenti.

### 3.1 Topologia `direct-backend` (Produzione su Azure Container Apps)

È la trasposizione diretta in produzione dell'architettura di `FilmAPIWeb2s`: frontend e backend sono ospitati su due domini distinti (`www.cinebase.it` e `api.cinebase.it`).

```mermaid
flowchart LR
    B["Browser"] -->|"HTML, CSS, JS"| FE["https://www.cinebase.it<br/>(CineBase.Web)"]
    B -->|"HTTPS + CORS + credenziali<br/>https://api.cinebase.it/api/*"| BE["https://api.cinebase.it<br/>(FilmAPI)"]
```

- Il frontend effettua chiamate `fetch` verso l'URL assoluto del backend (`https://api.cinebase.it/api`).
- Il backend abilita **CORS con credenziali** autorizzando esplicitamente `https://www.cinebase.it`.

### 3.2 Topologia `edge-rewrite` (Preview / Vercel / Cloudflare Workers)

Per ambienti di anteprima o hosting su nodi *edge* (Vercel, Cloudflare), il frontend usa invece URL **relativi** (`/api/*`) e un **edge worker** intercetta e riscrive le chiamate verso il backend:

```mermaid
flowchart LR
    B["Browser"] -->|"Tutte le richieste sono Same-Origin<br/>su https://preview.cinebase.it"| EDGE["Edge Worker<br/>(Vercel / Cloudflare)"]
    EDGE -->|"/*.html, /js/*<br/>(asset statici)"| STATIC["Static Assets"]
    EDGE -->|"/api/* (rewrite / proxy)"| BE["https://api.cinebase.it/api/*<br/>(FilmAPI)"]
```

> **Osservazione chiave:** dal punto di vista del browser, nella topologia `edge-rewrite` tutte le richieste ritornano a essere **Same-Origin** (proprio come in `FilmAPIWeb2`!), eliminando la necessità del CORS cross-origin e dei relativi preflight `OPTIONS`, pur mantenendo fisicamente separati il deploy del frontend e quello del backend. È lo stesso principio del **Reverse Proxy** studiato con [Nginx](../../distributed-systems/reverse-proxy/nginx/intro/index.md).

---

## 4. Mappa completa di evoluzione nel corso

| Dimensione | `FilmAPIWeb1` | `FilmAPIWeb2` | `FilmAPIWeb2s` | `CineBase` |
|---|---|---|---|---|
| **Architettura** | Monolite Same-Origin | Monolite Same-Origin strutturato | Frontend + Backend separati (Cross-Origin) | API-first distribuita (`direct-backend` / `edge-rewrite`) |
| **Struttura Frontend** | `wwwroot/` piatta, header/footer duplicati | `pages/`, `components/`, `js/`, `TemplateLoader`, `form-utils.js` | Progetto `FilmAPI.Web` dedicato + `api.js` | `CineBase.Web` con moduli `runtime-config.js`, `auth.js`, `routes.js`, `route-guard.js`, `pages/*.js` |
| **URL delle API** | Relativo `/api/...` | Relativo `/api/...` | Dinamico via `/api-config` (`Api:BaseUrl`) | Dinamico via `runtime-config.js` (assoluto o relativo in base alla topologia) |
| **CORS e Sicurezza** | Nessun CORS | Anti-XSS (`esc`), anti-race-condition, `AddValidation()` | Policy CORS `Frontend`, `AllowAnyHeader/Method` | CORS con `AllowCredentials`, JWT + Refresh Cookie HTTP-only, RBAC, Rate Limiting, `SecurityHeaders` |
| **Struttura Backend** | Minimal API + `FilmDbContext` diretto | Endpoint completati + `.AsNoTracking()` | `backend/FilmAPI` solo API (no `wwwroot`) | ~30 servizi *scoped*, 3 Hosted Services, 20+ gruppi `/api/*`, Stripe, MailKit, OAuth |
| **Database e Seeding** | MariaDB (4 tabelle) + script SQL | MariaDB (4 tabelle) + script SQL | MariaDB (4 tabelle) + script SQL | MariaDB 10.11 (27 tabelle) + bootstrap automatico + job `FilmApiSeeder` |
| **Deployment e Test** | Avvio locale (`dotnet run`) | Avvio locale (`dotnet run`) | 2 processi locali (HTTP / HTTPS) | Docker / Docker Compose, Azure Container Apps, xUnit + Playwright |

---

## 5. Approfondimenti e collegamenti al progetto CineBase

Per esplorare direttamente l'implementazione completa e le scelte progettuali di CineBase:

- **Repository ufficiale:** [malafronte/cinebase (`main`)](https://github.com/malafronte/cinebase/tree/main)
- **Documento di architettura:** [`docs/dev_notes/architecture.md`](https://github.com/malafronte/cinebase/blob/main/docs/dev_notes/architecture.md)
- **Altre note tecniche utili nel repository CineBase:** [`frontend.md`](https://github.com/malafronte/cinebase/blob/main/docs/dev_notes/frontend.md), [`backend.md`](https://github.com/malafronte/cinebase/blob/main/docs/dev_notes/backend.md), [`authentication.md`](https://github.com/malafronte/cinebase/blob/main/docs/dev_notes/authentication.md), [`deployment-aca.md`](https://github.com/malafronte/cinebase/blob/main/docs/dev_notes/deployment-aca.md) e [`tests.md`](https://github.com/malafronte/cinebase/blob/main/docs/dev_notes/tests.md).

---

## Navigazione nel percorso

- Torna alla Tappa 3: [Architettura Disaccoppiata: Frontend e Backend Separati (`FilmAPIWeb2s`)](../frontend-backend-separati/index.md)
- Torna alla [Panoramica del percorso](../panoramica/index.md)
- Torna all'[Indice principale del corso](../../../../README.md)
