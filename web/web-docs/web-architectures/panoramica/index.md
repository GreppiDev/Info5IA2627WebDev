# Architetture delle Applicazioni Web: panoramica del percorso

- [Architetture delle Applicazioni Web: panoramica del percorso](#architetture-delle-applicazioni-web-panoramica-del-percorso)
  - [1. Perché studiare le architetture web in modo evolutivo](#1-perché-studiare-le-architetture-web-in-modo-evolutivo)
  - [2. Il modello scelto nel corso: API-first + Frontend statico con Fetch API](#2-il-modello-scelto-nel-corso-api-first--frontend-statico-con-fetch-api)
  - [3. Le quattro tappe del percorso](#3-le-quattro-tappe-del-percorso)
  - [4. Prerequisiti e collegamenti con il resto del corso](#4-prerequisiti-e-collegamenti-con-il-resto-del-corso)
  - [Navigazione nel percorso](#navigazione-nel-percorso)

## 1. Perché studiare le architetture web in modo evolutivo

Progettare un'applicazione web moderna non significa soltanto scrivere pagine HTML o interrogare un database: significa decidere **come distribuire le responsabilità** tra browser, server web, backend applicativo e base di dati.

Per comprendere davvero i motivi di ogni scelta architetturale, in questo percorso non partiamo da esempi astratti e scollegati, ma seguiamo **un unico dominio applicativo** che cresce di complessità tappa dopo tappa: la gestione di **Registi**, **Film**, **Cinema** e **Proiezioni** su database MariaDB, sviluppata con **ASP.NET Core Minimal API**, **Entity Framework Core**, **HTML/CSS/Bootstrap** e **JavaScript (Fetch API)**.

Partire da una prima applicazione semplice e osservarne i limiti concreti permette di capire *perché* a un certo punto diventa necessario:

1. separare i componenti grafici ripetuti (header e footer) e organizzare il codice frontend;
2. proteggere il client da vulnerabilità come XSS e race condition;
3. disaccoppiare fisicamente il server che serve i file statici dal server che espone le API (introducendo **CORS** e configurazione runtime);
4. arrivare a un'architettura reale da produzione con autenticazione, rate limiting, containerizzazione e deploy su cloud.

## 2. Il modello scelto nel corso: API-first + Frontend statico con Fetch API

Nel corso adottiamo un approccio **API-first** abbinato a un frontend basato su **pagine statiche e JavaScript (Fetch API)**, anziché il tradizionale *Server-Side Rendering* (SSR) in cui il server genera l'HTML già compilato con i dati a ogni richiesta (come avviene in Razor Pages, MVC tradizionale o PHP classico).

| Aspetto | Server-Side Rendering (SSR) tradizionale | API-first + Frontend statico con Fetch API |
|---|---|---|
| **Cosa restituisce il backend** | Pagine HTML complete con dati già inseriti | Dati strutturati in formato **JSON** tramite endpoint REST (`/api/...`) |
| **Chi costruisce la pagina finale** | Il server, a ogni richiesta HTTP | Il **browser**, eseguendo JavaScript (`fetch`) che aggiorna il DOM |
| **Riusabilità del backend** | Bassa: le risposte HTML servono solo al browser | Alta: le stesse API possono servire browser, app mobile, CLI o test automatici |
| **Separazione dei ruoli** | Grafica e logica di business convivono nello stesso progetto | Netta separazione tra presentazione (HTML/CSS/JS) e dati/regole di business (API) |
| **Evoluzione verso il cloud** | Richiede server applicativi per ogni pagina | Il frontend è statico (spostabile su host dedicati, CDN o edge) e il backend scala in modo indipendente |

> **Nota:** Questo modello è particolarmente efficace dal punto di vista didattico perché consente di usare gli stessi strumenti di base del Web (HTML, CSS, JavaScript standard senza build step obbligatori nei primi progetti) pur costruendo architetture del tutto coerenti con le applicazioni professionali moderne.

## 3. Le quattro tappe del percorso

Il percorso si articola in **quattro tappe progressive**, ciascuna rappresentata da un progetto reale del corso:

```mermaid
flowchart LR
    T1["1. FilmAPIWeb1<br/>Monolite Same-Origin<br/>wwwroot piatta + prime fetch"] --> T2["2. FilmAPIWeb2<br/>Monolite Same-Origin strutturato<br/>PhysicalFileProvider + TemplateLoader<br/>+ CRUD completo"]
    T2 --> T3["3. FilmAPIWeb2s<br/>Frontend e Backend separati<br/>2 progetti ASP.NET Core<br/>CORS + /api-config + apiFetch"]
    T3 --> T4["4. CineBase<br/>Architettura da produzione<br/>JWT, RBAC, Docker, Azure<br/>direct-backend / edge-rewrite"]
```

| Tappa | Progetto di riferimento | Architettura | Caratteristiche principali |
|---|---|---|---|
| **1** | [`FilmAPIWeb1`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb1/FilmAPI/FilmAPI/) | **Same-Origin (Monolite)** | Unico processo ASP.NET Core (`.NET 11`) che serve pagine HTML "piatte" in `wwwroot/` ed espone Minimal API sotto `/api`. CRUD frontend completo solo per `Registi`. |
| **2** | [`FilmAPIWeb2`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb2/FilmAPI/FilmAPI/) | **Same-Origin (Monolite strutturato)** | Frontend organizzato in `pages/`, `components/`, `js/` e `css/`. Routing pulito con `PhysicalFileProvider`, caricamento modulare di header/footer (`TemplateLoader`), utility condivise (`form-utils.js`), protezione XSS, gestione race condition e CRUD su tutte e 4 le entità. |
| **3** | [`FilmAPIWeb2s`](../../../../asp.net/api-samples/minimal-api/FilmAPIWeb2s/FilmAPI/) | **Disaccoppiata (Frontend e Backend separati)** | Due progetti indipendenti nella stessa solution: `backend/FilmAPI` (solo API + **CORS**) e `frontend/FilmAPI.Web` (solo asset statici + endpoint `/api-config` + wrapper `apiFetch`). Comunicazione **Cross-Origin** su porte distinte. |
| **4** | [`CineBase`](https://github.com/malafronte/cinebase/tree/main) | **Produzione API-first distribuita** | Applicazione reale di ticketing cinematografico (`.NET 10`, `www.cinebase.it`): JS modulare (`runtime-config.js`, `auth.js`, `route-guard.js`, `pages/*.js`), JWT + Refresh Cookie, RBAC, Rate Limiting, Docker, Azure Container Apps e due topologie di deploy (`direct-backend` ed `edge-rewrite`). |

## 4. Prerequisiti e collegamenti con il resto del corso

Per trarre il massimo beneficio da queste guide, è utile conoscere (o consultare all'occorrenza) i seguenti argomenti già presenti nel repository:

- **Minimal API in ASP.NET Core:** [Introduzione alle Minimal API in ASP.NET Core](../../../../asp.net/api-docs/minimal-api/getting-started/index.md)
- **JavaScript e richieste di rete:** [JavaScript Web API (Network requests)](../../js-web-api/index.md)
- **Sicurezza Cross-Origin:** [Meccanismo CORS (Cross-Origin Resource Sharing)](../../security/cors/index.md)
- **Sicurezza lato client:** [Sicurezza nelle pagine web: CSRF e XSS](../../security/csrf-xss/index.md)
- **Reverse Proxy e scalabilità:** [Scalabilità nelle Applicazioni Web Distribuite — Nginx](../../distributed-systems/reverse-proxy/nginx/intro/index.md)
- **Autenticazione con token:** [JWT Token Based Authentication and Authorization](../../user-identity/jwt-token-based-authentication-authorization/index.md)

---

## Navigazione nel percorso

- Torna all'[Indice principale del corso](../../../../README.md)
- Prosegui alla Tappa 1 e 2: [Architettura Same-Origin: Pagine Statiche in ASP.NET Core e Fetch API (`FilmAPIWeb1` e `FilmAPIWeb2`)](../monolite-statico-fetch/index.md)
