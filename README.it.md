# IdentityRbacVue

[English](README.md) | **Italiano**

Base per applicazioni con accesso basato sui ruoli (RBAC), divisa in due parti:

- **`Api`**: API JSON in ASP.NET Core su .NET 10, senza MVC (minimal API), con ASP.NET Core Identity ed Entity Framework Core su SQL Server;
- **`ClientApp`**: interfaccia in Vue 3.5 (Vite 8, Vue Router 5) con Bootstrap 5.3.9.

È la versione con client Vue di [IdentityRbacCore](https://github.com/gianjey/IdentityRbacCore) (ASP.NET Core MVC), che a sua volta deriva da [Identity2Rbac](https://github.com/gianjey/Identity2Rbac) (ASP.NET MVC 5). Lo stesso progetto esiste con client [Angular](https://github.com/gianjey/IdentityRbacAngular) e [React](https://github.com/gianjey/IdentityRbacReact): le API sono identiche, cambia solo `ClientApp`.

L'applicazione ha le pagine di accesso e registrazione, il profilo dell'utente, le pagine di amministrazione di privilegi, gruppi e utenti, e una tabella di esempio (`Articolo`) le cui operazioni sono protette dai privilegi. Il repository contiene anche uno script che prova le API del sito in esecuzione e i test unitari del client.

Un utente appartiene a uno o più **ruoli** (qui chiamati *gruppi*); ogni ruolo raccoglie dei **privilegi**; ogni chiamata alle API dichiara quale privilegio serve per eseguirla.

![Pagina iniziale](docs/img/home.png)

Il cuore del progetto è la pagina in cui si scelgono i privilegi concessi da un gruppo:

![Modifica di un gruppo: si scelgono i privilegi che il gruppo concede](docs/img/gruppo-modifica.png)

## Le versioni di questo progetto

La stessa applicazione esiste in cinque repository.

| Repository | Server | Interfaccia |
| --- | --- | --- |
| [Identity2Rbac](https://github.com/gianjey/Identity2Rbac) | ASP.NET MVC 5, .NET Framework 4.8 | Viste Razor, Bootstrap 3 |
| [IdentityRbacCore](https://github.com/gianjey/IdentityRbacCore) | ASP.NET Core MVC, .NET 10 | Viste Razor, Bootstrap 5 |
| [IdentityRbacAngular](https://github.com/gianjey/IdentityRbacAngular) | Minimal API ASP.NET Core, .NET 10 | Client Angular, Bootstrap 5 |
| [IdentityRbacReact](https://github.com/gianjey/IdentityRbacReact) | Minimal API ASP.NET Core, .NET 10 | Client React, Bootstrap 5 |
| **IdentityRbacVue** (questo) | Minimal API ASP.NET Core, .NET 10 | Client Vue, Bootstrap 5 |

## Come sono chiamate le cose

Identity conosce solo utenti e "role". Il progetto usa i role di Identity come privilegi e aggiunge sopra il livello dei gruppi:

| Concetto | Nel codice e nel database | Esempio |
| --- | --- | --- |
| Privilegio | Role di Identity, tabella `AspNetRoles` | `Articolo_Edit` |
| Ruolo | Gruppo, tabella `ApplicationGroups` | `Redattori` |
| Privilegi di un ruolo | `ApplicationGroupRoles` | `Redattori` → `Articolo_Read`, `Articolo_Create`, `Articolo_Edit` |
| Ruoli di un utente | `ApplicationUserGroups` | Mario → `Redattori` |
| Privilegi effettivi di un utente | `AspNetUserRoles`, calcolata dal programma | Mario → i tre privilegi sopra |

Le due tabelle di collegamento hanno la chiave esterna con cancellazione a cascata sia verso il gruppo sia verso il privilegio o l'utente: cancellando uno di questi il database toglie da solo i collegamenti.

## Come funziona

```mermaid
flowchart LR
    B[Browser<br>client Vue] -- "chiamate /api<br>cookie di accesso + token anti-CSRF" --> A[API ASP.NET Core<br>minimal API]
    A -- "JSON, oppure 401 / 403" --> B
    A --> I[ASP.NET Core Identity<br>ApplicationGroupManager]
    I --> D[(SQL Server)]
```

### Sul server

1. L'amministratore crea i privilegi, li raggruppa in gruppi e assegna i gruppi agli utenti.
2. A ogni modifica `ApplicationGroupManager` ricalcola i privilegi dell'utente come unione dei privilegi di tutti i suoi gruppi. I privilegi non si assegnano mai direttamente a un utente.
3. Ogni endpoint dichiara il privilegio richiesto con `RequireRoles`:

```csharp
var group = app.MapGroup("/api/articoli").RequireAuthorization();

group.MapGet("/", ...).RequireRoles("Admin", "Articolo_Read");   // basta uno dei due privilegi
group.MapPut("/{id:int}", ...).RequireRoles("Articolo_Edit");
```

4. Chi non ha fatto l'accesso riceve **401**; chi l'ha fatto ma non ha il privilegio riceve **403**.
5. A ogni richiesta l'utente collegato e i suoi privilegi vengono riletti dal database. Un privilegio tolto smette di valere subito, anche per chi è già collegato; un utente cancellato o che ha cambiato password viene scollegato dalle altre sessioni. L'intervallo si regola con `Identity:RefreshSeconds` (0 = a ogni richiesta, costa qualche query in più per chiamata).

### Tra client e server

- **Accesso**: dopo il login il server consegna un cookie `HttpOnly`, che JavaScript non può leggere. Nel browser non viene salvato nessun token.
- **Chi sono**: all'avvio, e a ogni cambio di pagina protetta, il client chiama `GET /api/account/me` e riceve l'utente collegato con i suoi gruppi e privilegi.
- **Anti-CSRF**: la stessa chiamata consegna il cookie `XSRF-TOKEN`. `core/api.ts` ne rimanda il valore nell'intestazione `X-XSRF-TOKEN` di ogni chiamata che modifica qualcosa; senza, l'API risponde 400.
- **Errori**: le operazioni rifiutate rispondono 400 con `{ "errors": ["..."] }`, che il client mostra sopra il form.

### Nel client

L'elenco dei privilegi serve solo a decidere cosa mostrare: i dati restano protetti dal server.

- Il **menu** mostra solo le voci permesse (`auth.hasAny('Admin', 'Articolo_Read')`).
- Le **rotte** dichiarano cosa serve in `meta` (`auth: true` oppure `roles: ['Admin']`) e un controllo unico in `router.beforeEach` lo applica: chi non ha fatto l'accesso va alla pagina di login e poi torna dove voleva andare, chi non ha il privilegio vede la pagina 403.
- `core/api.ts` avvisa l'applicazione, che porta al login o alla pagina 403 anche quando è una chiamata alle API a rispondere 401 o 403, per esempio perché il privilegio è stato appena tolto.

Qui un utente del gruppo `Redattori`: vede gli articoli, può crearli e modificarli ma non cancellarli, e non ha le voci di amministrazione.

![Elenco degli articoli visto da un redattore](docs/img/articoli-redattore.png)

![Modifica di un articolo](docs/img/articolo-modifica.png)

Se prova ad aprire una pagina di amministrazione:

![Pagina 403 per chi non ha il privilegio](docs/img/accesso-negato.png)

Ogni utente vede nel proprio profilo i gruppi a cui appartiene e i privilegi che ne derivano:

![Profilo dell'utente con gruppi e privilegi](docs/img/profilo.png)

### Proteggere una nuova funzione

1. Scegliere i nomi dei privilegi, ad esempio `Fattura_Read` e `Fattura_Edit`, e metterli in `RequireRoles(...)` sugli endpoint.
2. Nel client, usare gli stessi nomi in `meta: { roles: [...] }` sulle rotte (`router.ts`) e in `auth.hasAny(...)` per menu e pulsanti.
3. Creare i privilegi dalla pagina `RolesAdmin` e aggiungerli a uno o più gruppi dalla pagina `GroupsAdmin`.

## Le pagine di amministrazione

Sono riservate a chi ha il privilegio `Admin`.

| Privilegi | Gruppi |
| --- | --- |
| ![Elenco dei privilegi](docs/img/privilegi.png) | ![Elenco dei gruppi](docs/img/gruppi.png) |

| Utenti | Dettaglio di un gruppo |
| --- | --- |
| ![Elenco degli utenti](docs/img/utenti.png) | ![Dettaglio di un gruppo con privilegi e utenti](docs/img/gruppo-dettaglio.png) |

L'utente si modifica scegliendo i gruppi a cui appartiene:

![Modifica di un utente](docs/img/utente-modifica.png)

Tutti gli elenchi hanno ricerca, ordinamento per colonna e paginazione, eseguiti dal server (`PageSize`).

Le pagine si adattano agli schermi stretti: sul telefono il menu si chiude in un pulsante.

<img src="docs/img/telefono.png" alt="Elenco dei gruppi su uno schermo stretto" width="320">

## Le API

| Indirizzo | Metodi | Chi può |
| --- | --- | --- |
| `/api/account/me` | GET | tutti |
| `/api/account/login`, `register`, `confirm-email`, `forgot-password`, `reset-password` | POST | tutti |
| `/api/account/logout`, `change-password` | POST | chi ha fatto l'accesso |
| `/api/roles`, `/api/roles/{id}`, `/api/roles/all` | GET, POST, PUT, DELETE | `Admin` |
| `/api/groups`, `/api/groups/{id}`, `/api/groups/all` | GET, POST, PUT, DELETE | `Admin` |
| `/api/users`, `/api/users/{id}` | GET, POST, PUT, DELETE | `Admin` |
| `/api/articoli`, `/api/articoli/{id}` | GET | `Admin` o `Articolo_Read` |
| `/api/articoli` | POST | `Articolo_Create` |
| `/api/articoli/{id}` | PUT | `Articolo_Edit` |
| `/api/articoli/{id}` | DELETE | `Articolo_Delete` |

Gli elenchi accettano `sort` (ad esempio `name`, `name_desc`), `search` e `page`, e rispondono con `items`, `total`, `page`, `pageSize`, `pageCount`.

Ogni altro indirizzo che non inizia con `/api` restituisce il client Vue, che decide quale pagina mostrare.

## Struttura del progetto

| Percorso | Contenuto |
| --- | --- |
| `IdentityRbacVue.slnx` | Soluzione con il progetto `Api/IdentityRbacVue.csproj` |
| `Api/Program.cs` | Configurazione: Identity, cookie, regole delle password, blocco, anti-CSRF, file del client |
| `Api/Endpoints/` | Le API, un file per argomento, e `RequireRoles` |
| `Api/Models/` | Utente, privilegio, gruppo, articolo (`IdentityModels.cs`) e oggetti JSON (`Dtos.cs`) |
| `Api/Data/` | `ApplicationDbContext`, migrazioni e dati iniziali (`DbInitializer`) |
| `Api/Services/ApplicationGroupManager.cs` | Tutta la logica di gruppi e privilegi |
| `Api/Services/EmailService.cs` | Invio delle email di conferma e cambio password |
| `ClientApp/src/core/` | Chiamate alle API (`api.ts`), utente collegato (`auth.ts`), caricamento di elenchi e schede (`composables.ts`) |
| `ClientApp/src/pages/` | Le pagine: account, amministrazione, articoli |
| `ClientApp/src/shared/` | Messaggi di errore, casella di ricerca, intestazioni ordinabili, numeri di pagina, campi dei form |
| `ClientApp/src/router.ts` | Rotte, privilegio richiesto da ciascuna e controllo prima di ogni cambio di pagina |
| `ClientApp/src/App.vue` | Menu e cornice delle pagine |
| `dotnet-tools.json`, `nuget.config` | Lo strumento `dotnet-ef` per le migrazioni; nuget.org come unica sorgente dei pacchetti |
| `docs/img/` | Le immagini di questa pagina |
| `Test/prova_rbac.py` | Prove funzionali delle API |

Il progetto delle API punta a `net10.0` e usa la versione 10.0.16 di `Microsoft.AspNetCore.Identity.EntityFrameworkCore` e `Microsoft.EntityFrameworkCore.SqlServer`. `ClientApp/package.json` chiede Vue `^3.5.48`, Vue Router `^5.7.7`, Vite `^8.4.6`, TypeScript `~6.0.2` e, per i test unitari, Vitest `^5.1.2`. I commenti nel codice e i messaggi dello script di prova sono in italiano.

## Installazione

Servono l'SDK .NET 10, Node.js 22.22 o successivi, e SQL Server (anche LocalDB o Express).

### Sviluppo

In due terminali:

```
dotnet run --project Api
```

```
cd ClientApp
npm install
npm start
```

Il client è su `http://localhost:5173` e gira le chiamate `/api` all'API su `http://localhost:5055` (`ClientApp/vite.config.ts`), quindi per il browser è un unico sito.

Al primo avvio l'API crea il database indicato in `ConnectionStrings:DefaultConnection` (predefinito: `(localdb)\MSSQLLocalDB`, database `IdentityRbacVue`) e inserisce:

- i privilegi `Admin`, `Articolo_Create`, `Articolo_Read`, `Articolo_Edit`, `Articolo_Delete`;
- il gruppo `SuperAdmins` con il privilegio `Admin` e il gruppo `Users` con i quattro privilegi degli articoli;
- l'utente amministratore, nel gruppo `SuperAdmins`, se `Seed:AdminEmail` e `Seed:AdminPassword` sono configurati.

In sviluppo le credenziali dell'amministratore sono in `Api/appsettings.Development.json`. In produzione non c'è nessuna password predefinita: vanno passate con le variabili d'ambiente `Seed__AdminEmail` e `Seed__AdminPassword` al primo avvio.

| Accesso | Registrazione |
| --- | --- |
| ![Pagina di accesso](docs/img/login.png) | ![Pagina di registrazione](docs/img/registrazione.png) |

### Pubblicazione

Il client compilato finisce in `Api/wwwroot` e viene servito dall'API: in produzione c'è un solo sito.

```
cd ClientApp
npm ci
npm run build
cd ..
dotnet publish Api -c Release -o pubblicato
```

Il client va compilato prima di `dotnet publish`. `Api/wwwroot` non è nel repository.

### Configurazione

| Chiave | Significato | Predefinito |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | Database SQL Server | LocalDB |
| `PageSize` | Righe per pagina negli elenchi | 5 |
| `PublicUrl` | Indirizzo del sito scritto nei link delle email | vuoto |
| `Identity:RefreshSeconds` | Ogni quanti secondi rileggere utente e privilegi | 0 |
| `Seed:AdminEmail`, `Seed:AdminPassword` | Amministratore creato su un database vuoto | vuoti |
| `Smtp:Host`, `Port`, `EnableSsl`, `UserName`, `Password`, `From` | Server di posta | vuoti |

In produzione `PublicUrl` va impostato (ad esempio `https://rbac.example.com`). Se è vuoto i link vengono costruiti con l'indirizzo della richiesta, che chi chiama può falsificare.

### Posta

La conferma dell'email e il cambio password inviano un link per posta. Finché `Smtp:Host` e `Smtp:From` sono vuoti non parte nessuna email. Solo nell'ambiente `Development`, e solo per le richieste fatte dal computer locale, il link viene restituito al client che lo mostra nella pagina: serve per provare l'applicazione. La password SMTP va messa nei user-secrets o nella variabile d'ambiente `Smtp__Password`, non in `appsettings.json`.

### Modificare il database

Le tabelle sono create dalle migrazioni di Entity Framework Core. Dopo una modifica ai modelli:

```
dotnet tool restore
dotnet ef migrations add NomeDellaModifica --project Api -o Data/Migrations
```

La migrazione viene applicata al successivo avvio dell'API.

## Regole da conoscere

- Password: almeno 8 caratteri con maiuscola, minuscola, cifra e simbolo.
- Dopo 5 password sbagliate l'utente resta bloccato 5 minuti (risposta 423). L'amministratore iniziale ha il blocco disattivato.
- Il privilegio `Admin` non si può rinominare né cancellare, e un amministratore non può cancellare il proprio utente.
- Nessuna operazione su gruppi e utenti può lasciare l'applicazione senza un utente con il privilegio `Admin`: viene annullata e segnalata.
- L'amministratore con il solo privilegio `Admin` legge gli articoli ma non li crea né li modifica: per farlo deve stare anche nel gruppo `Users`.
- Chi si registra da solo non ha gruppi, quindi nessun privilegio, finché un amministratore non glieli assegna.
- La richiesta di cambio password risponde allo stesso modo anche se l'email non è registrata o non è confermata.

## Differenze rispetto a IdentityRbacCore

| | IdentityRbacCore | IdentityRbacVue |
| --- | --- | --- |
| Interfaccia | Pagine Razor generate dal server (MVC) | Client Vue nel browser |
| Server | Controller MVC con viste | Minimal API che rispondono solo JSON |
| Senza accesso / senza privilegio | Rimando al login / pagina 403 | Risposte 401 / 403; al login e alla pagina 403 porta il client |
| Anti-CSRF | Campo nascosto nei form | Cookie `XSRF-TOKEN` e intestazione `X-XSRF-TOKEN` |
| Elenchi | Una pagina HTML per richiesta | Dati JSON, ricerca e ordinamento senza ricaricare la pagina |
| Link nelle email | Indirizzo della richiesta | `PublicUrl`, se impostato |

Tabelle del database, regole e logica dei gruppi sono le stesse.

## Prove

**API.** `Test/prova_rbac.py` esegue 157 controlli contro il sito in esecuzione, chiamando le API come fa il client, e verifica il risultato direttamente nel database con `sqlcmd`: 401 e 403 per ogni combinazione di privilegi, ricalcolo dei privilegi quando cambiano gruppi e utenti, effetto immediato sulle sessioni aperte, cancellazioni senza righe orfane, protezione dell'ultimo amministratore, registrazione, cambio password, blocco dell'utente, token anti-CSRF, cookie `HttpOnly`. Crea e cancella da solo i propri dati, tutti con nome che inizia per `zz`.

```
cd ClientApp && npm run build && cd ..
set RBAC_ADMIN_USER=<email dell'amministratore>
set RBAC_ADMIN_PW=<password dell'amministratore>
dotnet run --project Api --urls http://localhost:5992
python Test\prova_rbac.py http://localhost:5992 "(localdb)\MSSQLLocalDB" IdentityRbacVue
```

Servono Python 3 e `sqlcmd`. Lo script modifica il database indicato: va usato solo su un database di sviluppo.

**Client.** `npm test` in `ClientApp` esegue 10 test unitari sulle chiamate alle API: token anti-CSRF, errori, 401 e 403, indirizzo di ritorno dopo l'accesso.

![Output dei test unitari del client: 10 superati su 10](docs/img/test-client.png)

L'immagine è l'esecuzione del 30 dicembre 2026 su una copia del repository, con Node.js 26.1 e i pacchetti di `package-lock.json`: `npm test -- --reporter=verbose`, 10 test superati su 10 (la riga con la cartella locale è tagliata). I nomi dei test sono in italiano.

Esito del 26 dicembre 2026, con .NET 10.0.16, Vue 3.5, Vite 8.4, Node.js 24.17 e SQL Server 2019 LocalDB su un database creato da zero:

- 157 controlli delle API superati su 157;
- 10 test unitari del client superati su 10;
- interfaccia provata a mano in Chrome: accesso con ritorno alla pagina richiesta, errore mostrato nel form, creazione, ordinamento, modifica e cancellazione di un gruppo, uscita;
- il server di sviluppo di Vite (`npm start`) raggiunge l'API attraverso il proxy: accesso e lettura funzionano;
- la versione pubblicata, in modalità `Production`, non restituisce i link di conferma e di cambio password.

Non provati: SQL Server in edizione completa o Express, l'invio reale delle email, la pubblicazione su IIS o dietro un proxy, browser diversi da Chrome.

## Riferimenti

L'idea dei gruppi sopra i role di Identity viene da questi articoli di John Atten:

- [ASP.NET Identity 2.0: Implementing Group-Based Permissions Management](http://johnatten.com/2014/08/10/asp-net-identity-2-0-implementing-group-based-permissions-management/)
- [ASP.NET Identity 2.0: Extending Identity Models and Using Integer Keys Instead of Strings](http://johnatten.com/2014/07/13/asp-net-identity-2-0-extending-identity-models-and-using-integer-keys-instead-of-strings/)
